using UnityEngine;

namespace EternalGalaxy
{
    public sealed class FlightPrototype : MonoBehaviour
    {
        private const float ScanRange = 12f;
        private const float ScanSpeed = 4f;
        private static readonly Vector3 BeaconPosition = new Vector3(22f, 0f, 70f);
        private static readonly Rect Left = new Rect(24, 390, 105, 86);
        private static readonly Rect Right = new Rect(141, 390, 105, 86);
        private static readonly Rect Brake = new Rect(639, 390, 105, 86);
        private static readonly Rect Thrust = new Rect(756, 390, 105, 86);
        private static readonly Rect Scan = new Rect(873, 390, 103, 86);
        private static readonly Rect Retry = new Rect(406, 307, 188, 58);

        private Transform ship;
        private Transform beacon;
        private Camera flightCamera;
        private float yaw;
        private float speed;
        private bool scanned;
        private string notice = "";
        private GUIStyle buttonStyle;
        private GUIStyle hudStyle;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
            Input.simulateMouseWithTouches = false;

            ship = new GameObject("Ship").transform;
            Part(ship, PrimitiveType.Cube, Vector3.zero, new Vector3(1.7f, 0.6f, 3f),
                new Color(0.24f, 0.67f, 0.91f));
            Part(ship, PrimitiveType.Cube, new Vector3(0f, 0f, -0.5f),
                new Vector3(3.2f, 0.22f, 0.85f), new Color(0.12f, 0.35f, 0.56f));
            Part(ship, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0.7f),
                new Vector3(0.65f, 0.58f, 1.15f), Color.white);

            beacon = new GameObject("Orbital beacon").transform;
            beacon.position = BeaconPosition;
            Part(beacon, PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(2f, 1.35f, 2f), new Color(0.87f, 0.59f, 0.18f));
            Part(beacon, PrimitiveType.Sphere, new Vector3(0f, 2f, 0f),
                Vector3.one * 1.5f, new Color(1f, 0.86f, 0.42f));

            var random = new System.Random(81);
            var markers = new GameObject("Background reference points").transform;
            for (int i = 0; i < 50; i++)
            {
                var point = new Vector3(random.Next(-100, 101), random.Next(-18, -5),
                    random.Next(-60, 141));
                Part(markers, PrimitiveType.Cube, point, Vector3.one * 0.35f,
                    new Color(0.28f, 0.39f, 0.58f));
            }

            var light = new GameObject("Key light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            flightCamera = new GameObject("Flight camera").AddComponent<Camera>();
            flightCamera.clearFlags = CameraClearFlags.SolidColor;
            flightCamera.backgroundColor = new Color(0.025f, 0.045f, 0.085f);
            UpdateCamera();
        }

        private void Update()
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool thrust = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool scan = Input.GetKeyDown(KeyCode.Space);
            bool retry = Input.GetKeyDown(KeyCode.R);

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    continue;

                ReadPointer(touch.position, touch.phase == TouchPhase.Began,
                    ref left, ref right, ref thrust, ref brake, ref scan, ref retry);
            }

            if (Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                ReadPointer(Input.mousePosition, Input.GetMouseButtonDown(0),
                    ref left, ref right, ref thrust, ref brake, ref scan, ref retry);
            }

            if (scanned)
            {
                if (retry)
                    ResetFlight();
                return;
            }

            float dt = Time.deltaTime;
            yaw += ((right ? 1f : 0f) - (left ? 1f : 0f)) * 85f * dt;
            ship.rotation = Quaternion.Euler(0f, yaw, 0f);
            float targetSpeed = thrust && !brake ? 24f : 0f;
            speed = Mathf.MoveTowards(speed, targetSpeed, (brake ? 24f : thrust ? 9f : 2f) * dt);
            ship.position += ship.forward * (speed * dt);

            if (scan)
                TryScan();
        }

        private void LateUpdate()
        {
            UpdateCamera();
        }

        private void ReadPointer(Vector2 screenPoint, bool began, ref bool left, ref bool right,
            ref bool thrust, ref bool brake, ref bool scan, ref bool retry)
        {
            Rect area = InterfaceArea(out float scale);
            var point = new Vector2((screenPoint.x - area.x) / scale,
                (Screen.height - screenPoint.y - area.y) / scale);

            left |= Left.Contains(point);
            right |= Right.Contains(point);
            thrust |= Thrust.Contains(point);
            brake |= Brake.Contains(point);
            scan |= began && Scan.Contains(point);
            retry |= began && Retry.Contains(point);
        }

        private void TryScan()
        {
            if (Vector3.Distance(ship.position, beacon.position) > ScanRange)
            {
                notice = "Подлетите ближе к маяку.";
                return;
            }

            if (speed > ScanSpeed)
            {
                notice = "Сбавьте скорость для сканирования.";
                return;
            }

            speed = 0f;
            scanned = true;
            notice = "";
        }

        private void ResetFlight()
        {
            ship.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            yaw = 0f;
            speed = 0f;
            scanned = false;
            notice = "";
        }

        private void UpdateCamera()
        {
            flightCamera.transform.position = ship.position - ship.forward * 13f + Vector3.up * 9f;
            flightCamera.transform.LookAt(ship.position + ship.forward * 12f);
        }

        private void OnGUI()
        {
            buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 21, wordWrap = true };
            hudStyle ??= new GUIStyle(GUI.skin.box) { fontSize = 21, alignment = TextAnchor.MiddleCenter };

            Rect area = InterfaceArea(out float scale);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.x, area.y, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            Vector3 offset = beacon.position - ship.position;
            float bearing = Vector3.SignedAngle(ship.forward, offset, Vector3.up);
            string direction = offset.sqrMagnitude < 0.01f || Mathf.Abs(bearing) < 6f
                ? "прямо"
                : $"{(bearing < 0 ? "влево" : "вправо")} {Mathf.Abs(bearing):0}°";

            GUI.Box(new Rect(224, 18, 552, 68),
                $"Маяк: {offset.magnitude:0.0} м · {direction}\nСкорость: {speed:0.0} м/с", hudStyle);

            if (scanned)
            {
                GUI.Box(new Rect(254, 211, 492, 78), "Сканирование завершено\nДанные маяка получены", hudStyle);
                GUI.Box(Retry, "Новый вылет", buttonStyle);
            }
            else
            {
                if (notice.Length > 0)
                    GUI.Box(new Rect(252, 96, 496, 40), notice, hudStyle);

                GUI.Box(Left, "◀", buttonStyle);
                GUI.Box(Right, "▶", buttonStyle);
                GUI.Box(Brake, "Тормоз", buttonStyle);
                GUI.Box(Thrust, "Тяга", buttonStyle);
                GUI.Box(Scan, "Скан", buttonStyle);
            }

            GUI.matrix = previous;
        }

        private static Rect InterfaceArea(out float scale)
        {
            Rect safe = Screen.safeArea;
            scale = Mathf.Min(safe.width / 1000f, safe.height / 500f);
            return new Rect(safe.center.x - 500f * scale,
                Screen.height - safe.center.y - 250f * scale, 1000f * scale, 500f * scale);
        }

        private static void Part(Transform parent, PrimitiveType shape, Vector3 position,
            Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            part.GetComponent<Renderer>().SetPropertyBlock(properties);
            Destroy(part.GetComponent<Collider>());
        }
    }
}
