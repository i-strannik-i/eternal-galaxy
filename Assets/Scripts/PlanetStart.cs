using UnityEngine;

namespace EternalGalaxy
{
    public sealed class PlanetStart : MonoBehaviour
    {
        private static readonly Color Metal = new Color(0.35f, 0.48f, 0.51f);
        private static readonly Color Signal = new Color(1f, 0.71f, 0.26f);
        private static readonly Vector3 Arrival = new Vector3(0, 0, -13);
        private static readonly Vector3 Relay = new Vector3(0, 0, 14);
        private static readonly Rect[] Directions = {
            new Rect(100, 301, 72, 72), new Rect(100, 384, 72, 72),
            new Rect(17, 384, 72, 72), new Rect(183, 384, 72, 72)
        };
        private static readonly string[] Arrows = { "▲", "▼", "◀", "▶" };

        private readonly CharacterCreator creator = new CharacterCreator();
        private Material surface;
        private Material sky;
        private Shader colonyShader;
        private Texture2D groundTexture;
        private Texture2D concreteTexture;
        private ColonistAppearance preview;
        private ColonistAppearance appearance;
        private Transform previewAnchor;
        private bool previewFemale;
        private Camera view;
        private CharacterController walker;
        private float fallSpeed;
        private float gait;
        private bool arrived;
        private GUIStyle label;
        private GUIStyle button;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
            colonyShader = Resources.Load<Shader>("Colony/ColonySurface");
            surface = new Material(colonyShader);
            groundTexture = Resources.Load<Texture2D>("Colony/Ground");
            concreteTexture = Resources.Load<Texture2D>("Colony/Concrete");
            sky = new Material(Resources.Load<Shader>("Colony/ColonySky"));
            sky.mainTexture = Resources.Load<Texture2D>("Colony/DaySky");
            RenderSettings.skybox = sky;
            view = new GameObject("Survey camera").AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.Skybox;
            view.backgroundColor = new Color(0.49f, 0.68f, 0.74f);
            view.fieldOfView = 54f;
            BuildOutpost();
            previewAnchor = new GameObject("Character preview").transform;
            previewAnchor.position = Arrival + Vector3.up * 0.08f;
            view.transform.position = previewAnchor.position + new Vector3(-1.48f, 1.24f, -2.95f);
            view.transform.LookAt(previewAnchor.position + new Vector3(-1.48f, 0.94f, 0));
            RefreshPreview();
        }

        private void BuildOutpost()
        {
            var outpost = new GameObject("New Eden · Arrival Outpost").transform;
            Part(outpost, PrimitiveType.Cube, new Vector3(0, -0.5f, 3), new Vector3(155, 1, 145),
                new Color(0.94f, 0.91f, 0.82f), true, groundTexture, 0.33f);
            var gravel = new Color(0.65f, 0.61f, 0.46f);
            Part(outpost, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(5, 0.04f, 35), gravel, false, concreteTexture, 0.60f);
            Part(outpost, PrimitiveType.Cylinder, Arrival, new Vector3(5, 0.06f, 5), Metal);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -10; z < 14; z += 5)
                    Part(outpost, PrimitiveType.Cube, new Vector3(side * 2.8f, 0.35f, z),
                        new Vector3(0.17f, 0.7f, 0.17f), Signal, false);

                var module = new Vector3(side * 8, 1.4f, side == -1 ? 2 : 7);
                Part(outpost, PrimitiveType.Cube, module, new Vector3(5, 2.8f, 6), Metal);
                Part(outpost, PrimitiveType.Cube, module + Vector3.up * 1.55f,
                    new Vector3(5.5f, 0.34f, 6.3f), gravel, false, concreteTexture, 0.60f);
                var seam = new Color(0.13f, 0.19f, 0.25f);
                Part(outpost, PrimitiveType.Cube, module + new Vector3(0, -0.96f, -3.11f),
                    new Vector3(5.15f, 0.5f, 0.34f), seam, false);
                Part(outpost, PrimitiveType.Cube, module + new Vector3(1.71f, -0.35f, -3.2f),
                    new Vector3(1.04f, 2.10f, 0.22f), seam, false);
                Part(outpost, PrimitiveType.Cube, module + new Vector3(1.71f, 0.64f, -3.34f),
                    new Vector3(0.86f, 0.10f, 0.12f), Signal, false);
                for (int vent = 0; vent < 4; vent++)
                    Part(outpost, PrimitiveType.Cube, module + new Vector3(-1.75f, -0.57f + vent * 0.13f, -3.12f),
                        new Vector3(0.84f, 0.05f, 0.2f), seam, false);
                GameObject solar = Part(outpost, PrimitiveType.Cube, module + new Vector3(-0.65f, 1.97f, 0.4f),
                    new Vector3(2.9f, 0.08f, 1.95f), new Color(0.12f, 0.31f, 0.43f), false);
                solar.transform.rotation = Quaternion.Euler(-14, 0, 0);
                for (int stripe = -2; stripe <= 2; stripe++)
                    Part(solar.transform, PrimitiveType.Cube, new Vector3(stripe * 0.19f, 0.57f, 0),
                        new Vector3(0.012f, 0.06f, 0.91f), Metal, false);
                Part(outpost, PrimitiveType.Cube, module + new Vector3(0, 0.3f, -3.03f),
                    new Vector3(3.2f, 0.58f, 0.14f), new Color(0.29f, 0.84f, 0.83f), false);
            }

            Part(outpost, PrimitiveType.Cylinder, Relay, new Vector3(4, 0.16f, 4), Metal);
            Part(outpost, PrimitiveType.Cylinder, Relay + Vector3.up * 2, new Vector3(0.65f, 2, 0.65f), Metal);
            Part(outpost, PrimitiveType.Sphere, Relay + Vector3.up * 4.2f, Vector3.one * 1.25f, Signal, false);

            var random = new System.Random(47);
            for (int i = 0; i < 32; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float height = random.Next(3, 12) * 0.35f;
                var position = new Vector3(side * random.Next(14, 30), height * 0.22f, random.Next(-23, 32));
                GameObject stone = Part(outpost, PrimitiveType.Sphere, position,
                    new Vector3(height * 1.5f, height, height * 1.3f), new Color(0.4f, 0.49f, 0.48f));
                stone.transform.rotation = Quaternion.Euler(0, random.Next(360), 14);
            }

            for (int i = -3; i <= 3; i++)
                Part(outpost, PrimitiveType.Sphere, new Vector3(i * 16, -3, 47 + i * i),
                    new Vector3(23, 15 + Mathf.Abs(i * 2), 20), new Color(0.41f, 0.54f, 0.57f), false);
        }

        private void Spawn()
        {
            var actor = new GameObject("Arrival character");
            actor.transform.position = Arrival + Vector3.up * 0.15f;
            walker = actor.AddComponent<CharacterController>();
            walker.height = 1.8f;
            walker.radius = 0.31f;
            walker.center = Vector3.up * 0.9f;
            preview.Dispose();
            preview = null;
            Destroy(previewAnchor.gameObject);
            appearance = new ColonistAppearance(actor.transform, creator.Female, creator.Outfit, creator.Skin, colonyShader);
            appearance.Root.localRotation = Quaternion.Euler(0, 180f, 0);
            Follow(true);
        }

        private void Update()
        {
            if (walker == null)
            {
                RefreshPreview();
                return;
            }

            var input = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                    input += TouchDirection(touch.position);
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
                input += TouchDirection(Input.mousePosition);
            input = Vector2.ClampMagnitude(input, 1);

            float dt = Time.deltaTime;
            var direction = new Vector3(input.x, 0, input.y);
            fallSpeed = walker.isGrounded ? -2 : fallSpeed - 19f * dt;
            Vector3 position = walker.transform.position;
            Vector3 destination = position + direction * (5.4f * dt);
            destination.x = Mathf.Clamp(destination.x, -29, 29);
            destination.z = Mathf.Clamp(destination.z, -28, 34);
            walker.Move(destination - position + Vector3.up * (fallSpeed * dt));
            if (direction.sqrMagnitude > 0.01f)
                appearance.Root.rotation = Quaternion.RotateTowards(appearance.Root.rotation, Quaternion.LookRotation(-direction), 720 * dt);

            gait += dt * 13f * input.magnitude;
            float swing = Mathf.Sin(gait) * 29f * input.magnitude;
            appearance.UpdatePose(walker.transform.position.y, swing);
            arrived |= Vector3.Distance(walker.transform.position, Relay) < 3f;
        }

        private Vector2 TouchDirection(Vector2 screen)
        {
            Rect area = InterfaceArea(out float scale);
            var point = new Vector2((screen.x - area.x) / scale,
                (Screen.height - screen.y - area.y) / scale);
            return new Vector2((Directions[3].Contains(point) ? 1 : 0) - (Directions[2].Contains(point) ? 1 : 0),
                (Directions[0].Contains(point) ? 1 : 0) - (Directions[1].Contains(point) ? 1 : 0));
        }

        private void LateUpdate()
        {
            if (walker != null)
                Follow(false);
        }

        private void Follow(bool instant)
        {
            Vector3 target = walker.transform.position;
            Vector3 desired = target + new Vector3(0, 7.5f, -9);
            view.transform.position = instant ? desired : Vector3.Lerp(view.transform.position, desired,
                1 - Mathf.Exp(-8f * Time.deltaTime));
            view.transform.LookAt(target + new Vector3(0, 1.1f, 3.8f));
        }

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.box) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            button ??= new GUIStyle(GUI.skin.button) { fontSize = 22 };
            Rect area = InterfaceArea(out float scale);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.x, area.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));

            if (walker == null)
            {
                if (creator.Draw())
                    Spawn();
            }
            else
            {
                string message = arrived ? "EGO: связь с поселением установлена."
                    : $"EGO: идите к ретранслятору · {Vector3.Distance(walker.transform.position, Relay):0} м";
                GUI.Box(new Rect(236, 16, 528, 72), $"{creator.Nickname} · {creator.Background}\n{message}", label);
                for (int i = 0; i < Directions.Length; i++)
                    GUI.Box(Directions[i], Arrows[i], button);
            }

            GUI.matrix = previous;
        }

        private static Rect InterfaceArea(out float scale)
        {
            Rect safe = Screen.safeArea;
            scale = Mathf.Min(safe.width / 1000, safe.height / 480);
            return new Rect(safe.center.x - 500 * scale, Screen.height - safe.center.y - 240 * scale,
                1000 * scale, 480 * scale);
        }

        private GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 size,
            Color color, bool solid = true, Texture2D texture = null, float tiling = 0f)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            if (texture != null)
            {
                properties.SetTexture("_MainTex", texture);
                properties.SetFloat("_WorldTile", tiling);
            }
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = surface;
            renderer.SetPropertyBlock(properties);
            if (!solid)
                part.GetComponent<Collider>().enabled = false;
            return part;
        }

        private void RefreshPreview()
        {
            if (preview == null || previewFemale != creator.Female)
            {
                preview?.Dispose();
                previewFemale = creator.Female;
                preview = new ColonistAppearance(previewAnchor, previewFemale, creator.Outfit, creator.Skin, colonyShader);
            }
            preview.SetColors(creator.Outfit, creator.Skin);
            preview.Root.localRotation = Quaternion.Euler(0, creator.Angle, 0);
            preview.UpdatePose(previewAnchor.position.y, 0f);
        }

        private void OnDestroy()
        {
            preview?.Dispose();
            appearance?.Dispose();
            if (RenderSettings.skybox == sky)
                RenderSettings.skybox = null;
            Destroy(sky);
            Destroy(surface);
        }
    }
}
