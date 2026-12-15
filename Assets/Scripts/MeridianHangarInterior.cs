using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EternalGalaxy
{
    internal sealed class MeridianHangarInterior : IDisposable
    {
        internal const int RenderLayer = 29;
        internal static readonly Vector3 Cradle = new Vector3(0, .05f, 0);
        private const float Deck = -2.35f;
        private static readonly Color32 Structural = new(80, 95, 105, 255);
        private static readonly Color32 Bulkhead = new(50, 67, 78, 255);
        private static readonly Color32 Dark = new(24, 36, 44, 255);
        private static readonly Color32 Silver = new(126, 145, 153, 255);
        private static readonly Color32 Safety = new(212, 150, 68, 255);
        private static readonly Color32 ColdLight = new(144, 217, 231, 255);
        private static readonly Color32 AmberLight = new(255, 202, 131, 255);

        private readonly GameObject room;
        private readonly Material material;
        private readonly Mesh geometry;
        private float angle = -33f;

        internal Camera Camera { get; }
        internal Transform Root => room.transform;

        internal MeridianHangarInterior(Transform owner)
        {
            room = new GameObject("Meridian · internal service bay") { layer = RenderLayer };
            room.transform.SetParent(owner, false);
            room.transform.localPosition = new Vector3(0, -1800f, 0);
            material = new Material(Resources.Load<Shader>("Colony/MeridianHangar")) { name = "Hangar metal and illumination" };
            geometry = BuildRoom();
            room.AddComponent<MeshFilter>().sharedMesh = geometry;
            var renderer = room.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var cameraObject = new GameObject("Docked ship camera") { layer = RenderLayer };
            cameraObject.transform.SetParent(room.transform, false);
            Camera = cameraObject.AddComponent<Camera>();
            Camera.cullingMask = 1 << RenderLayer;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(.028f, .059f, .072f);
            Camera.nearClipPlane = .06f;
            Camera.farClipPlane = 78f;
            Camera.fieldOfView = 50f;
            Camera.allowHDR = false;
            Aim();
        }

        internal static void SetShipLayer(Transform node)
        {
            node.gameObject.layer = RenderLayer;
            foreach (Transform child in node)
                SetShipLayer(child);
        }

        internal void Rotate(float change)
        {
            angle += change;
            Aim();
        }

        private void Aim()
        {
            Vector3 position = Quaternion.Euler(0, angle, 0) * new Vector3(0, 2.85f, -9.45f);
            Camera.transform.localPosition = position;
            Camera.transform.localRotation = Quaternion.LookRotation(new Vector3(0, .34f, 0) - position, Vector3.up);
        }

        private static Mesh BuildRoom()
        {
            var mesh = new MeridianVisualMesh();
            mesh.Box(new Vector3(0, Deck - .33f, 0), Quaternion.identity, new Vector3(32, .66f, 57), Dark, 0, .55f);
            mesh.Box(new Vector3(0, 14.4f, 0), Quaternion.identity, new Vector3(32, 1.2f, 57), Dark, 0, .41f);
            for (int side = -1; side <= 1; side += 2)
            {
                BuildWall(mesh, side);
                BuildGate(mesh, side);
            }
            BuildCradle(mesh);
            BuildGantry(mesh);
            BuildServiceEquipment(mesh);
            return mesh.Build("Batched hangar interior, service cradle and equipment");
        }

        private static void BuildWall(MeridianVisualMesh mesh, int side)
        {
            Quaternion wall = Quaternion.LookRotation(Vector3.right * -side, Vector3.up);
            float x = side * 15.4f;
            mesh.Box(new Vector3(x, 6f, 0), wall, new Vector3(56, 16.7f, 1.10f), Dark, .25f);
            for (int bay = -3; bay <= 3; bay++)
            {
                float z = bay * 7.7f;
                mesh.Box(new Vector3(x - side * .76f, 3.5f, z), wall, new Vector3(6.7f, 10.1f, 1.12f), Bulkhead, .84f);
                mesh.Box(new Vector3(x - side * 1.27f, 2.85f, z), wall, new Vector3(5.15f, 7.7f, .50f), Structural, .70f);
                mesh.Box(new Vector3(x - side * 1.53f, 1.22f, z), wall, new Vector3(4.67f, 3.1f, .27f), Dark, .43f);
                mesh.Box(new Vector3(x - side * 1.80f, 4.93f, z), wall, new Vector3(4.4f, .62f, .44f), Silver, .20f);
                mesh.Box(new Vector3(x - side * 2.02f, 4.93f, z), wall, new Vector3(4.06f, .19f, .10f), ColdLight, .07f, .21f, .91f);
                for (int detail = -2; detail <= 2; detail++)
                {
                    mesh.Box(new Vector3(x - side * 1.75f, 1.16f, z + detail * .74f), wall,
                        new Vector3(.35f, 2.11f, .46f), Bulkhead, .1f);
                    mesh.Box(new Vector3(x - side * 1.46f, 9.02f, z + detail * .79f), wall,
                        new Vector3(.26f, .16f, .21f), detail == 2 ? AmberLight : ColdLight, .035f, .33f, .7f);
                }

                float frame = z - 3.72f;
                mesh.Beam(new Vector3(x - side * 1.45f, Deck, frame), new Vector3(x - side * 1.45f, 9.7f, frame),
                    .71f, 1.25f, Structural);
                mesh.Beam(new Vector3(x - side * 1.45f, 9.7f, frame), new Vector3(x - side * 6.26f, 13.10f, frame),
                    .71f, 1.20f, Structural);
                if (bay % 2 == 0)
                    AddServiceRack(mesh, x - side * 2.75f, z + 1.8f, wall, side);
            }

            mesh.Beam(new Vector3(x - side * 1.12f, 9.4f, -27), new Vector3(x - side * 1.12f, 9.4f, 27), .81f, .56f, Structural);
            mesh.Beam(new Vector3(x - side * 1.77f, 9.13f, -27), new Vector3(x - side * 1.77f, 9.13f, 27), .29f, .22f, Safety);
            mesh.Beam(new Vector3(x - side * 3.62f, -.55f, -27), new Vector3(x - side * 3.62f, -.55f, 27), .12f, .14f, Silver);
            for (int bay = -7; bay <= 7; bay++)
                mesh.Box(new Vector3(x - side * 3.62f, -1.32f, bay * 3.55f), wall, new Vector3(.12f, 1.51f, .12f), Silver, 0);
        }

        private static void AddServiceRack(MeridianVisualMesh mesh, float x, float z, Quaternion wall, int side)
        {
            mesh.Box(new Vector3(x, Deck + .83f, z), wall, new Vector3(2.46f, 1.63f, 1.31f), Structural, .20f);
            mesh.Box(new Vector3(x - side * .69f, Deck + 1.15f, z), wall, new Vector3(2.17f, .68f, .23f), Dark, .11f);
            mesh.Box(new Vector3(x - side * .83f, Deck + 1.27f, z + .59f), wall,
                new Vector3(.46f, .17f, .09f), ColdLight, .04f, .3f, .9f);
            mesh.Beam(new Vector3(x + side * .13f, Deck + 1.51f, z - .63f),
                new Vector3(x + side * .13f, Deck + 3.24f, z - .63f), .22f, .22f, Safety);
        }

        private static void BuildGate(MeridianVisualMesh mesh, int side)
        {
            Quaternion door = Quaternion.LookRotation(Vector3.forward * -side, Vector3.up);
            float z = side * 27.1f;
            mesh.Box(new Vector3(0, 6f, z), door, new Vector3(31.3f, 16.65f, 1.25f), Bulkhead, 1.2f);
            mesh.Box(new Vector3(0, 3.15f, z - side * .78f), door, new Vector3(21.3f, 10.9f, 1.46f), Silver, 1.40f);
            mesh.Box(new Vector3(0, 3.05f, z - side * 1.68f), door, new Vector3(19.2f, 9.9f, .52f), Dark, 1.2f);
            for (int i = -4; i <= 4; i++)
            {
                mesh.Box(new Vector3(i * 1.87f, 3.07f, z - side * 2f), door, new Vector3(1.76f, 8.53f, .35f), Bulkhead, .52f);
                mesh.Box(new Vector3(i * 1.87f, 7.91f, z - side * 1.62f), door, new Vector3(.82f, .18f, .38f),
                    AmberLight, .05f, .24f, .87f);
            }
            mesh.Box(new Vector3(0, 10.9f, z - side * .88f), door, new Vector3(10.0f, .43f, .35f), ColdLight, .1f, .31f, .83f);
        }

        private static void BuildCradle(MeridianVisualMesh mesh)
        {
            Quaternion surface = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            mesh.Box(new Vector3(0, Deck + .14f, 0), surface, new Vector3(8.15f, 9.75f, .49f), Structural, 1.34f, .69f);
            mesh.Box(new Vector3(0, Deck + .43f, 0), surface, new Vector3(7.50f, 8.96f, .28f), Bulkhead, 1.11f, .69f);
            for (int side = -1; side <= 1; side += 2)
            {
                mesh.Box(new Vector3(side * 2.94f, Deck + .64f, 0), surface, new Vector3(.53f, 8.35f, .27f), Silver, .25f);
                for (int mark = -4; mark <= 4; mark++)
                {
                    mesh.Box(new Vector3(side * 3.4f, Deck + .602f, mark * .84f), surface, new Vector3(.18f, .42f, .081f),
                        AmberLight, 0, .39f, .83f);
                    mesh.Box(new Vector3(side * 4.85f, Deck + .016f, mark * 1.13f), surface, new Vector3(.20f, .68f, .028f),
                        Safety, .03f, .26f);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 dockingTool = new(side * 3.57f, Deck + .80f, i * 3.43f);
                    mesh.Box(dockingTool, surface, new Vector3(.66f,.94f,.65f), Dark, .22f);
                    mesh.Beam(dockingTool + Vector3.up * .32f, dockingTool + new Vector3(-side * .64f, .92f, -.16f),
                        .23f, .27f, Safety);
                }
            }

            // Floor joints are recessed by dark strips; service lanes lead towards the closure gates.
            for (int z = -6; z <= 6; z++)
            {
                if (z == 0)
                    continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    mesh.Box(new Vector3(side * 8.85f, Deck + .013f, z * 4.05f), surface,
                        new Vector3(6.24f,.071f,.023f), Structural, 0, .54f);
                    mesh.Box(new Vector3(side * 5.29f, Deck + .015f, z * 4.05f), surface,
                        new Vector3(.10f,1.66f,.026f), AmberLight, 0, .32f, .67f);
                }
            }
        }

        private static void BuildServiceEquipment(MeridianVisualMesh mesh)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float sideOffset = side * 8.3f;
                float z = side < 0 ? 6.4f : -7.2f;
                var basePoint = new Vector3(sideOffset, Deck + .15f, z);
                var turntable = basePoint + new Vector3(0, .79f, 0);
                var elbow = turntable + new Vector3(-side * 1.17f, 3.08f, .31f);
                var wrist = elbow + new Vector3(-side * 1.43f, -.47f, 1.33f);
                mesh.Box(basePoint, Quaternion.Euler(0, side * 11f, 0), new Vector3(2.35f,.48f,3.01f), Dark, .23f);
                mesh.Box(turntable, Quaternion.Euler(0, side * 11f, 0), new Vector3(1.37f,1.10f,1.59f), Structural, .28f);
                mesh.Beam(turntable, elbow, .52f, .57f, Safety);
                mesh.Beam(turntable + Vector3.forward * .36f, elbow + Vector3.forward * .36f, .19f, .25f, Silver);
                mesh.Beam(elbow, wrist, .49f, .35f, Structural);
                mesh.Box(elbow, Quaternion.identity, new Vector3(.84f,.77f,.78f), Dark, .22f);
                mesh.Box(wrist, Quaternion.identity, new Vector3(.58f,.39f,.64f), Silver, .11f);
                mesh.Box(wrist + Vector3.down * .22f, Quaternion.identity, new Vector3(.4f,.12f,.43f), AmberLight, .07f, .2f, .86f);

                for (int column = 0; column < 3; column++)
                {
                    Vector3 cargo = new Vector3(side * (10.3f + column * 1.38f), Deck + .43f,
                        z + (side < 0 ? 5.2f : -4.1f));
                    mesh.Box(cargo, Quaternion.identity, new Vector3(1.23f,.86f,1.6f), column == 2 ? Safety : Structural, .11f);
                    mesh.Box(cargo + Vector3.up * .39f, Quaternion.identity, new Vector3(1.26f,.15f,1.64f), Dark, .07f);
                    mesh.Box(cargo + Vector3.back * .81f, Quaternion.identity, new Vector3(.43f,.16f,.12f), Silver, .02f);
                }
            }
        }

        private static void BuildGantry(MeridianVisualMesh mesh)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                mesh.Beam(new Vector3(side * 7, 11.6f, -26), new Vector3(side * 7, 11.6f, 26), .52f, .59f, Silver);
                mesh.Beam(new Vector3(side * 5.8f, 13.3f, -26), new Vector3(side * 5.8f, 13.3f, 26), .63f, .44f, Structural);
            }
            for (int bridge = -1; bridge <= 1; bridge++)
            {
                float z = bridge * 14f + 4f;
                mesh.Beam(new Vector3(-8.1f, 11.2f, z), new Vector3(8.1f, 11.2f, z), .91f, .78f, Safety);
                mesh.Beam(new Vector3(-8.1f, 12.62f, z), new Vector3(8.1f, 12.62f, z), .51f, .56f, Structural);
                for (int truss = -3; truss < 4; truss++)
                {
                    float x = truss * 2.05f;
                    mesh.Beam(new Vector3(x - 1f, 11.49f, z), new Vector3(x + .80f, 12.5f, z), .22f, .27f, Silver);
                }
                mesh.Box(new Vector3(3.2f, 10.8f, z), Quaternion.identity, new Vector3(2.3f,.62f,1.03f), Dark, .2f);
                mesh.Box(new Vector3(3.2f, 10.47f, z), Quaternion.identity, new Vector3(1.68f,.13f,.64f), ColdLight, .10f, .29f, .94f);
            }
        }

        public void Dispose()
        {
            Camera.enabled = false;
            Object.Destroy(room);
            Object.Destroy(geometry);
            Object.Destroy(material);
        }
    }
}
