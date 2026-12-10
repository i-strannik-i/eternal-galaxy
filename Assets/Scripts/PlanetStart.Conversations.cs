using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const int PortraitLayer = 31;
        private static readonly Color DialogueBrass = new Color32(218, 172, 107, 255);
        private static readonly Color PortraitPlate = new Color32(28, 50, 64, 255);

        private Transform dialogueSpeaker;
        private ResidentMotion portraitResident;
        private ColonistAppearance portraitModel;
        private Transform portraitStage;
        private Camera portraitCamera;
        private RenderTexture portraitTexture;

        private sealed class ResidentMotion
        {
            public readonly ColonistAppearance Model;
            private readonly Transform anchor;
            private readonly Vector3 home;
            private readonly Vector3 patrolOffset;
            private readonly float homeYaw;
            private float yaw;
            private float turnVelocity;
            private float pace;
            private float wait = 3.5f;
            private bool toEnd = true;
            private bool workshopRole;
            private Vector3 workshopPosition;
            private Vector3 breakPosition;
            private string workshopStatus;

            public ResidentMotion(Transform anchor, ColonistAppearance model, float heading, Vector3 patrolOffset)
            {
                this.anchor = anchor;
                Model = model;
                home = anchor.position;
                this.patrolOffset = patrolOffset;
                homeYaw = yaw = heading;
                model.Root.rotation = Quaternion.Euler(0, yaw, 0);
                model.Animate(anchor.position.y, 0f, 0f, 0f);
            }

            public void SetWorkshopStations(Vector3 work, Vector3 rest)
            {
                workshopRole = true;
                workshopPosition = work;
                breakPosition = rest;
            }

            public void SetWorkshopStatus(string status)
            {
                if (status is "UNSTAFFED" or "OFF_SHIFT" or "BREAK" or "WAITING_FOR_ORE"
                    or "OUTPUT_STORAGE_FULL" or "WORKSTATION_UNAVAILABLE" or "PRODUCING")
                    workshopStatus = status;
            }

            public void Tick(Transform player, bool speaking, float dt)
            {
                Vector3 toPlayer = player != null ? player.position - anchor.position : Vector3.zero;
                toPlayer.y = 0f;
                bool attentive = player != null && toPlayer.sqrMagnitude is > 0.01f and < 18f;
                float targetYaw = attentive ? Facing(toPlayer) : homeYaw;
                float distance = 0f;
                // Lev follows the server's UTC workshop state. Other residents retain their local ambient duty loops.
                bool serverDirected = workshopRole && !string.IsNullOrEmpty(workshopStatus);
                if (!attentive && !speaking && player != null &&
                    (serverDirected || patrolOffset.sqrMagnitude > 0f))
                {
                    if (serverDirected)
                    {
                        Vector3 target = workshopStatus switch
                        {
                            "PRODUCING" or "WAITING_FOR_ORE" or "OUTPUT_STORAGE_FULL" or "WORKSTATION_UNAVAILABLE" => workshopPosition,
                            "BREAK" => breakPosition,
                            _ => home
                        };
                        Vector3 remaining = target - anchor.position;
                        if (remaining.sqrMagnitude < 0.012f)
                        {
                            pace = 0f;
                        }
                        else
                        {
                            targetYaw = Facing(remaining);
                            float speed = Mathf.Min(0.85f, remaining.magnitude * 2.4f);
                            pace = Mathf.MoveTowards(pace, speed, 2.2f * dt);
                            Vector3 last = anchor.position;
                            anchor.position = Vector3.MoveTowards(last, target, pace * dt);
                            distance = Vector3.Distance(last, anchor.position);
                        }
                    }
                    else if (wait > 0f)
                        wait -= dt;
                    else
                    {
                        Vector3 target = toEnd ? home + patrolOffset : home;
                        Vector3 remaining = target - anchor.position;
                        if (remaining.sqrMagnitude < 0.003f)
                        {
                            pace = 0f;
                            toEnd = !toEnd;
                            // Pause at the duty point before returning to the resident's home position.
                            wait = 5.5f;
                        }
                        else
                        {
                            targetYaw = Facing(remaining);
                            float speed = Mathf.Min(0.95f, remaining.magnitude * 2.8f);
                            pace = Mathf.MoveTowards(pace, speed, 2.5f * dt);
                            Vector3 last = anchor.position;
                            anchor.position = Vector3.MoveTowards(last, target, pace * dt);
                            distance = Vector3.Distance(last, anchor.position);
                        }
                    }
                }
                else
                    pace = 0f;

                yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref turnVelocity, 0.27f, 255f, dt);
                Model.Root.rotation = Quaternion.Euler(0, yaw, 0);
                float glance = attentive ? Mathf.DeltaAngle(yaw, targetYaw) * 0.72f : 0f;
                bool working = serverDirected && workshopStatus == "PRODUCING" &&
                    !speaking && (anchor.position - workshopPosition).sqrMagnitude < 0.012f;
                Model.Animate(anchor.position.y, distance > 0f && dt > 0f ? distance / (dt * 2.1f) : 0f,
                    distance, dt, glance, turnVelocity, speaking, cycleLength: 1.6f, working: working);
            }

            private static float Facing(Vector3 direction) =>
                Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
        }

        private IEnumerator WatchWorkshopSchedule()
        {
            while (walker != null && !string.IsNullOrEmpty(worldCharacterId) && ArrivalServer.SignedIn)
            {
                yield return ArrivalServer.Eden(worldCharacterId, null, (state, _) => ApplyWorkshopSchedule(state));
                yield return new WaitForSecondsRealtime(30f);
            }
        }

        private void ApplyWorkshopSchedule(ArrivalServer.EdenState state)
        {
            if (state == null || string.IsNullOrEmpty(state.workshopTaskStatus))
                return;
            string status = state.workshopLeadNpcId == "NPC-NE-002"
                ? state.workshopTaskStatus : "UNSTAFFED";
            foreach (var resident in residents)
            {
                if (resident.Key != null && resident.Key.name == "Лев")
                    resident.Value.SetWorkshopStatus(status);
            }
        }

        private void TickResidentsAndPortrait()
        {
            Transform speaker = edenOpen != null ? edenOpen.Anchor : activeDialogue != null ? dialogueSpeaker : null;
            Transform player = walker != null ? walker.transform : null;
            foreach (var resident in residents)
                resident.Value.Tick(player, resident.Key == speaker, Time.deltaTime);

            if (speaker == null || !residents.TryGetValue(speaker, out ResidentMotion residentSpeaker))
            {
                if (portraitCamera != null)
                    portraitCamera.enabled = false;
                return;
            }

            if (portraitResident != residentSpeaker)
                PreparePortrait(residentSpeaker);
            portraitCamera.enabled = true;
            portraitModel.Animate(portraitStage.position.y, 0f, 0f,
                Time.deltaTime, look: 3f, speaking: true);
        }

        private void PreparePortrait(ResidentMotion resident)
        {
            DisposePortrait();
            portraitResident = resident;
            portraitStage = Building(transform, "Conversation portrait stage", new Vector3(0, -180f, 0));
            Vector3 stage = portraitStage.position;
            portraitCamera = new GameObject("Conversation portrait camera").AddComponent<Camera>();
            portraitCamera.enabled = false;
            portraitCamera.transform.SetParent(transform, true);
            portraitCamera.transform.position = stage + new Vector3(0.15f, 1.55f, -1.65f);
            portraitCamera.transform.LookAt(stage + new Vector3(0, 1.46f, 0));
            portraitCamera.clearFlags = CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor = PortraitPlate;
            portraitCamera.orthographic = true;
            portraitCamera.orthographicSize = 0.32f;
            portraitCamera.cullingMask = 1 << PortraitLayer;
            portraitCamera.allowHDR = false;
            portraitCamera.nearClipPlane = 0.1f;
            portraitCamera.farClipPlane = 3.5f;
            portraitCamera.useOcclusionCulling = false;
            portraitCamera.depth = view.depth - 1;
            portraitTexture = new RenderTexture(256, 256, 16) { name = "Conversation portrait" };
            portraitCamera.targetTexture = portraitTexture;
            var source = resident.Model;
            portraitModel = new ColonistAppearance(portraitStage, source.Female,
                source.Outfit, source.Complexion, colonyShader);
            foreach (Transform item in portraitModel.Root.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer = PortraitLayer;
        }

        private void DrawPortraitFrame(Rect area)
        {
            FillPanel(area, DialogueBrass);
            var inner = new Rect(area.x + 2, area.y + 2, area.width - 4, area.height - 4);
            FillPanel(inner, PortraitPlate);
            if (portraitTexture != null && portraitCamera.enabled)
                GUI.DrawTexture(inner, portraitTexture, ScaleMode.ScaleToFit, false);
        }

        private void DisposePortrait()
        {
            portraitModel?.Dispose();
            portraitModel = null;
            if (portraitStage != null)
            {
                Destroy(portraitStage.gameObject);
                portraitStage = null;
            }
            if (portraitCamera != null)
            {
                portraitCamera.enabled = false;
                portraitCamera.targetTexture = null;
                Destroy(portraitCamera.gameObject);
                portraitCamera = null;
            }
            if (portraitTexture != null)
            {
                portraitTexture.Release();
                Destroy(portraitTexture);
                portraitTexture = null;
            }
        }
    }
}
