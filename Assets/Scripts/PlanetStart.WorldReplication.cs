using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private sealed class RemoteColonist
        {
            public Transform anchor;
            public ColonistAppearance model;
            public TextMesh label;
            public Vector3 target;
            public float yaw;
        }

        private readonly Dictionary<string, RemoteColonist> remoteColonists = new Dictionary<string, RemoteColonist>();
        private readonly Dictionary<string, TextMesh> remoteShipLabels = new Dictionary<string, TextMesh>();
        private readonly HashSet<string> remoteIds = new HashSet<string>();
        private readonly List<string> missingRemoteIds = new List<string>();
        private float lastWorldFrame;
        private string worldEpoch;
        private long worldTick;

        private bool InReplicatedArrivalArea => walker != null && !surveySceneOpen && !kernPanel
            && kernRideTerrain == null && !hangarPreview && !inAcademyFlight && walker.gameObject.activeInHierarchy;

        private IEnumerator ReplicateArrivalWorld()
        {
            var pending = new ArrivalServer.WorldInput { stream = Guid.NewGuid().ToString("D") };
            var cadence = new WaitForSecondsRealtime(0.25f);
            while (ArrivalServer.SignedIn && walker != null)
            {
                Vector3 position = walker.transform.position;
                pending.sequence++;
                pending.x = position.x;
                pending.z = position.z;
                pending.yaw = actorYaw;
                pending.visible = InReplicatedArrivalArea;
                yield return ArrivalServer.ExchangeWorld(worldCharacterId, pending, frame =>
                {
                    if (frame?.self == null || frame.area != "NEW_EDEN_ARRIVAL" || frame.sequence != pending.sequence
                        || frame.epoch == worldEpoch && frame.tick <= worldTick)
                        return;
                    if (frame.epoch != worldEpoch)
                        ClearReplicatedWorld();
                    worldEpoch = frame.epoch;
                    worldTick = frame.tick;
                    lastWorldFrame = Time.unscaledTime;
                    if (pending.visible && InReplicatedArrivalArea)
                    {
                        Vector3 correction = new Vector3(frame.self.x - position.x, 0, frame.self.z - position.z);
                        if (correction.sqrMagnitude > 0.75f * 0.75f)
                            walker.Move(correction);
                    }
                    ApplyRemotePlayers(frame.players ?? Array.Empty<ArrivalServer.WorldAvatar>());
                    ApplyRemoteShips(frame.ships ?? Array.Empty<ArrivalServer.WorldShip>());
                });
                yield return cadence;
            }
            ClearReplicatedWorld();
        }

        private void ApplyRemotePlayers(ArrivalServer.WorldAvatar[] players)
        {
            remoteIds.Clear();
            foreach (var player in players)
            {
                remoteIds.Add(player.id);
                Vector3 position = new Vector3(player.x, GroundHeight(player.x, player.z), player.z);
                if (!remoteColonists.TryGetValue(player.id, out var remote))
                {
                    var anchor = new GameObject("Remote colonist").transform;
                    anchor.SetParent(transform, true);
                    anchor.position = position;
                    var style = new CharacterCreator();
                    style.Apply(new ArrivalServer.Character
                    {
                        name = player.name, female = player.female, complexion = player.complexion, uniform = player.uniform
                    });
                    remote = new RemoteColonist
                    {
                        anchor = anchor,
                        model = new ColonistAppearance(anchor, player.female, style.Outfit, style.Skin, colonyShader),
                        label = WorldLabel(anchor, player.name)
                    };
                    remote.model.Root.rotation = Quaternion.Euler(0, player.yaw, 0);
                    remoteColonists.Add(player.id, remote);
                }
                remote.target = position;
                remote.yaw = player.yaw;
            }
            missingRemoteIds.Clear();
            foreach (var id in remoteColonists.Keys)
                if (!remoteIds.Contains(id))
                    missingRemoteIds.Add(id);
            foreach (var id in missingRemoteIds)
            {
                remoteColonists[id].model.Dispose();
                Destroy(remoteColonists[id].anchor.gameObject);
                remoteColonists.Remove(id);
            }
        }

        private void ApplyRemoteShips(ArrivalServer.WorldShip[] ships)
        {
            remoteIds.Clear();
            foreach (var ship in ships)
            {
                remoteIds.Add(ship.id);
                if (!remoteShipLabels.TryGetValue(ship.id, out var label))
                    remoteShipLabels.Add(ship.id, label = WorldLabel(transform, ""));
                string state = ship.operationalStatus == "DESTROYED" ? "утрачен" : ship.stationPresence switch
                {
                    "DOCKED" => "у причала",
                    "APPROACHING" => "заходит на причал",
                    "DEPARTING" => "отходит от причала",
                    _ => ship.locationKind == "TRANSIT" ? "в рейсе" : ship.locationId
                };
                label.text = ship.pilotName + " · Керн · " + state;
                label.transform.position = new Vector3(ship.x, GroundHeight(ship.x, ship.z) + 2.45f, ship.z);
            }
            missingRemoteIds.Clear();
            foreach (var id in remoteShipLabels.Keys)
                if (!remoteIds.Contains(id))
                    missingRemoteIds.Add(id);
            foreach (var id in missingRemoteIds)
            {
                Destroy(remoteShipLabels[id].gameObject);
                remoteShipLabels.Remove(id);
            }
        }

        private static TextMesh WorldLabel(Transform parent, string text)
        {
            var label = new GameObject("World entity label").AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = Vector3.up * 2.05f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 36;
            label.characterSize = 0.08f;
            label.text = text;
            return label;
        }

        private void DrawReplicatedWorld(float delta)
        {
            if (Time.unscaledTime - lastWorldFrame >= 8f)
            {
                if (remoteColonists.Count > 0 || remoteShipLabels.Count > 0)
                    ClearReplicatedWorld();
                return;
            }
            bool visible = InReplicatedArrivalArea && view != null;
            foreach (var remote in remoteColonists.Values)
            {
                remote.anchor.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                float blend = 1f - Mathf.Exp(-10f * delta);
                Vector3 previous = remote.anchor.position;
                remote.anchor.position = Vector3.Lerp(previous, remote.target, blend);
                remote.model.Root.rotation = Quaternion.Slerp(remote.model.Root.rotation,
                    Quaternion.Euler(0, remote.yaw, 0), blend);
                float travelled = Vector3.Distance(previous, remote.anchor.position);
                float speed = delta > 0 ? travelled / (WalkSpeed * delta) : 0;
                remote.model.Animate(remote.anchor.position.y, speed, travelled, delta);
                remote.label.transform.rotation = view.transform.rotation;
            }
            foreach (var label in remoteShipLabels.Values)
            {
                label.gameObject.SetActive(visible);
                if (visible)
                    label.transform.rotation = view.transform.rotation;
            }
        }

        private void ClearReplicatedWorld()
        {
            ApplyRemotePlayers(Array.Empty<ArrivalServer.WorldAvatar>());
            ApplyRemoteShips(Array.Empty<ArrivalServer.WorldShip>());
        }
    }
}
