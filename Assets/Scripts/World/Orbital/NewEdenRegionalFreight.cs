using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenRegionalFreight : IDisposable
    {
        private readonly Transform terminal;
        private readonly Transform ship;
        private readonly Transform pallet;
        private readonly Camera camera;
        private readonly Material deck, paint, cargo, chassis;
        private readonly Quaternion orientation;
        private readonly Vector3 pad, runway, apron;
        private readonly float hullOffset;

        internal NewEdenRegionalFreight(Transform owner, int layer, NewEdenRegionalTerrain terrain,
            NewEdenRegionalStructures settlement, Camera camera)
        {
            this.camera = camera;
            terminal = new GameObject("Settlement freight terminal").transform;
            terminal.SetParent(owner, false);
            terminal.gameObject.layer = layer;
            Vector2 point = settlement.FreightPad;
            Vector2 heading = settlement.FreightHeading;
            runway = new Vector3(heading.x, 0f, heading.y).normalized;
            apron = Vector3.Cross(Vector3.up, runway);
            orientation = Quaternion.LookRotation(runway);

            float elevation = terrain.Height(point.x, point.y);
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                var sample = new Vector3(point.x, 0f, point.y) + (apron * x + runway * z) * .044f;
                elevation = Mathf.Max(elevation, terrain.Height(sample.x, sample.z));
            }
            pad = new Vector3(point.x, elevation + .006f, point.y);
            deck = Material(new Color(.19f, .27f, .32f));
            paint = Material(new Color(.95f, .68f, .20f));
            cargo = Material(new Color(.93f, .42f, .12f));
            chassis = Material(new Color(.29f, .50f, .61f));
            Block("Landing deck", terminal, pad - Vector3.up * .01f, new Vector3(.089f, .02f, .089f), deck);
            foreach (float side in new[] { -.038f, .038f })
                Block("Approach marking", terminal, pad + apron * side + Vector3.up * .00035f,
                    new Vector3(.003f, .0007f, .074f), paint);
            foreach (float end in new[] { -.038f, .038f })
                Block("Pad threshold", terminal, pad + runway * end + Vector3.up * .00035f,
                    new Vector3(.071f, .0007f, .003f), paint);

            ship = KernVisual.Create(terminal, pad, .051f, survey: true);
            foreach (var child in ship.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
            float bottom = ship.position.y;
            foreach (var renderer in ship.GetComponentsInChildren<MeshRenderer>())
                bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            hullOffset = ship.position.y - bottom;

            pallet = new GameObject("Cargo pallet and transfer trolley").transform;
            pallet.SetParent(terminal, false);
            Block("Transfer trolley", pallet, Vector3.up * .0017f, new Vector3(.015f, .0034f, .019f), chassis);
            Block("Freight container", pallet, Vector3.up * .008f, new Vector3(.0125f, .0105f, .015f), cargo);
            foreach (float side in new[] { -.004f, .004f })
                Block("Container straps", pallet, apron * side + Vector3.up * .0136f,
                    new Vector3(.001f, .0008f, .016f), paint);
        }

        internal void Update(KernJourney journey)
        {
            float progress = Mathf.SmoothStep(0f, 1f, journey.Progress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * .001d));
            bool landing = journey.status == "LANDING";
            float approach = landing ? 1f - progress : 0f;
            ship.localPosition = pad + Vector3.up * (hullOffset + approach * .087f)
                - runway * (approach * .093f);
            ship.localRotation = orientation;

            pallet.gameObject.SetActive(!landing);
            Vector3 bay = pad - runway * .020f + apron * .008f;
            Vector3 staging = pad - runway * .032f + apron * .030f;
            pallet.localPosition = journey.status switch
            {
                "LOADING" => Vector3.Lerp(staging, bay, progress),
                "UNLOADING" => Vector3.Lerp(bay, staging, progress),
                _ => staging
            };

            Vector3 target = Vector3.Lerp(pad, ship.localPosition, landing ? .6f : .22f);
            Vector3 eye = terminal.TransformPoint(target - runway * .126f + apron * .102f + Vector3.up * .067f);
            camera.nearClipPlane = .002f;
            camera.fieldOfView = 44f;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(terminal.TransformPoint(target) - eye));
        }

        private Transform Block(string label, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.layer = terminal.gameObject.layer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = orientation;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Material Material(Color color)
        {
            var material = new Material(Resources.Load<Shader>("Colony/ColonySurface")) { color = color };
            material.SetFloat("_SurveyLight", 1f);
            return material;
        }

        public void Dispose()
        {
            Object.Destroy(terminal.gameObject);
            Object.Destroy(deck);
            Object.Destroy(paint);
            Object.Destroy(cargo);
            Object.Destroy(chassis);
        }
    }
}
