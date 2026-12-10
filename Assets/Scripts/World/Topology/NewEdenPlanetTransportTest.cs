using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy.World.Topology
{
    /// <summary>
    /// Offline mobile inspection controls and simple ground/air vehicle prototypes.
    /// The 0.5-degree mask is a macro-topology layer, not a local driving surface.
    /// </summary>
    public sealed class NewEdenPlanetTransportTest : MonoBehaviour
    {
        private enum VehicleMode { Ground, Air }

        public TextAsset topologyMaskJson;
        public float planetRadius = 100f;
        public float groundAltitude = 0.12f;
        public float airAltitude = 1.8f;

        private NewEdenTopologyMaskData mask;
        private readonly List<Material> generatedMaterials = new List<Material>();
        private Camera viewCamera;
        private Transform vehicle;
        private VehicleMode mode = VehicleMode.Ground;
        private float longitude = 13.5f;
        private float latitude = 38.5f;
        private float cameraDistance = 320f;
        private bool forward, backward, left, right, up, down;
        private Vector2 lastTouch;
        private bool dragging;
        private float pinchDistance;

        private void Start()
        {
            if (topologyMaskJson == null)
                topologyMaskJson = Resources.Load<TextAsset>("World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1");
            if (topologyMaskJson == null)
            {
                Debug.LogError("[New Eden test] Offline topology mask is missing.");
                enabled = false;
                return;
            }

            mask = JsonUtility.FromJson<NewEdenTopologyMaskData>(topologyMaskJson.text);
            if (mask == null || !mask.IsValid)
            {
                Debug.LogError("[New Eden test] Offline topology mask is invalid.");
                enabled = false;
                return;
            }

            Invoke(nameof(ConfigureCamera), 0.1f);
            CreateVehicle();
            UpdateVehiclePose();
        }

        private void ConfigureCamera()
        {
            viewCamera = Camera.main;
            if (viewCamera == null)
                return;
            viewCamera.transform.position = new Vector3(0f, 0f, -cameraDistance);
            viewCamera.transform.rotation = Quaternion.identity;
            viewCamera.fieldOfView = 42f;
            viewCamera.farClipPlane = 1000f;
        }

        private void Update()
        {
            if (viewCamera == null)
                viewCamera = Camera.main;

            HandleTouch();
            float direction = (forward ? 1f : 0f) - (backward ? 1f : 0f);
            float turn = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (Application.isEditor)
            {
                direction += (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                turn += (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                if (Input.GetKey(KeyCode.Space)) up = true;
                if (Input.GetKey(KeyCode.LeftControl)) down = true;
            }

            float speed = mode == VehicleMode.Ground ? 0.025f : 0.075f;
            longitude += turn * speed * 1.6f * Time.deltaTime;
            float nextLatitude = Mathf.Clamp(latitude + direction * speed * Time.deltaTime, -89f, 89f);

            if (mode == VehicleMode.Air || SurfaceCode(longitude, nextLatitude) == 'L')
                latitude = nextLatitude;

            if (mode == VehicleMode.Air)
            {
                float vertical = (up ? 1f : 0f) - (down ? 1f : 0f);
                airAltitude = Mathf.Clamp(airAltitude + vertical * Time.deltaTime * 0.8f, 0.4f, 8f);
            }

            if (Application.isEditor && !Input.GetKey(KeyCode.Space)) up = false;
            if (Application.isEditor && !Input.GetKey(KeyCode.LeftControl)) down = false;

            if (vehicle != null)
                UpdateVehiclePose();
        }

        private void HandleTouch()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    lastTouch = touch.position;
                    dragging = touch.position.y > Screen.height * 0.28f;
                }
                else if (touch.phase == TouchPhase.Moved && dragging)
                {
                    Vector2 delta = touch.position - lastTouch;
                    transform.Rotate(Vector3.up, -delta.x * 0.18f, Space.World);
                    transform.Rotate(Vector3.right, delta.y * 0.12f, Space.Self);
                    lastTouch = touch.position;
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    dragging = false;
            }
            else if (Input.touchCount >= 2)
            {
                dragging = false;
                Touch a = Input.GetTouch(0);
                Touch b = Input.GetTouch(1);
                float current = Vector2.Distance(a.position, b.position);
                if (pinchDistance > 0f && viewCamera != null)
                {
                    cameraDistance = Mathf.Clamp(cameraDistance - (current - pinchDistance) * 0.12f, 125f, 620f);
                    viewCamera.transform.position = new Vector3(0f, 0f, -cameraDistance);
                }
                pinchDistance = current;
            }
            else
                pinchDistance = 0f;
        }

        private char SurfaceCode(float lon, float lat)
        {
            float normalizedLon = lon % 360f;
            if (normalizedLon < -180f) normalizedLon += 360f;
            if (normalizedLon >= 180f) normalizedLon -= 360f;
            int x = Mathf.RoundToInt((normalizedLon - mask.longitude_center_start) / mask.resolution_degrees);
            int y = Mathf.RoundToInt((lat - mask.latitude_center_start) / mask.resolution_degrees);
            x = (x % mask.width + mask.width) % mask.width;
            y = Mathf.Clamp(y, 0, mask.height - 1);
            return mask.rows[y][x];
        }

        private Vector3 GeoDirection(float lon, float lat)
        {
            float lonRad = lon * Mathf.Deg2Rad;
            float latRad = lat * Mathf.Deg2Rad;
            float cosLat = Mathf.Cos(latRad);
            return new Vector3(cosLat * Mathf.Cos(lonRad), Mathf.Sin(latRad), cosLat * Mathf.Sin(lonRad)).normalized;
        }

        private void CreateVehicle()
        {
            GameObject root = new GameObject("Offline Vehicle Prototype");
            vehicle = root.transform;
            if (mode == VehicleMode.Ground)
            {
                CreatePart("Rover chassis", PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.9f, 0.25f, 1.35f), new Color(0.78f, 0.58f, 0.18f));
                CreatePart("Rover cabin", PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.12f), new Vector3(0.62f, 0.36f, 0.62f), new Color(0.16f, 0.22f, 0.25f));
                for (int side = -1; side <= 1; side += 2)
                    for (int axle = -1; axle <= 1; axle += 2)
                    {
                        GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        wheel.name = "Rover wheel";
                        wheel.transform.SetParent(vehicle, false);
                        wheel.transform.localPosition = new Vector3(side * 0.48f, 0.02f, axle * 0.43f);
                        wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                        wheel.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);
                        SetColor(wheel, Color.black);
                    }
            }
            else
            {
                CreatePart("Aircraft fuselage", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.28f, 0.75f, 0.28f), new Color(0.82f, 0.84f, 0.86f));
                CreatePart("Aircraft wings", PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(2.2f, 0.07f, 0.42f), new Color(0.22f, 0.48f, 0.72f));
                CreatePart("Aircraft tail", PrimitiveType.Cube, new Vector3(0f, 0.03f, -0.62f), new Vector3(0.8f, 0.06f, 0.25f), new Color(0.22f, 0.48f, 0.72f));
            }
        }

        private void CreatePart(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(vehicle, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            SetColor(part, color);
        }

        private void SetColor(GameObject part, Color color)
        {
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader != null)
            {
                Material material = new Material(shader);
                material.color = color;
                renderer.sharedMaterial = material;
                generatedMaterials.Add(material);
            }
        }

        private void UpdateVehiclePose()
        {
            Vector3 normal = GeoDirection(longitude, latitude);
            float altitude = mode == VehicleMode.Ground ? groundAltitude : airAltitude;
            Vector3 localPosition = normal * (planetRadius + altitude);
            Vector3 north = new Vector3(-Mathf.Sin(latitude * Mathf.Deg2Rad) * Mathf.Cos(longitude * Mathf.Deg2Rad),
                Mathf.Cos(latitude * Mathf.Deg2Rad),
                -Mathf.Sin(latitude * Mathf.Deg2Rad) * Mathf.Sin(longitude * Mathf.Deg2Rad)).normalized;
            vehicle.position = transform.TransformPoint(localPosition);
            vehicle.rotation = transform.rotation * Quaternion.LookRotation(north, normal);
        }

        private void SwitchMode(VehicleMode newMode)
        {
            if (mode == newMode) return;
            mode = newMode;
            DestroyVehicle();
            CreateVehicle();
            UpdateVehiclePose();
        }

        private void OnGUI()
        {
            GUIStyle title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.width / 42), normal = { textColor = Color.white } };
            GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(13, Screen.width /  sixty()), normal = { textColor = Color.white } };
            GUI.Box(new Rect(12, 12, Screen.width - 24, 92), "");
            GUI.Label(new Rect(24, 18, Screen.width - 48, 34), "ETERNAL GALAXY · НОВАЯ ЭДЕМ", title);
            GUI.Label(new Rect(24, 52, Screen.width - 48, 24), "ОФЛАЙН • Кандидатная карта • Без сервера", small);
            GUI.Label(new Rect(24, 78, Screen.width - 48, 20),
                (mode == VehicleMode.Ground ? "Наземный вездеход" : "Воздушный аппарат")
                + "  |  " + longitude.ToString("F1") + "°E  " + latitude.ToString("F1") + "°N"
                + "  |  поверхность: " + SurfaceCode(longitude, latitude), small);

            float pad = Mathf.Clamp(Mathf.Min(Screen.width * 0.12f, Screen.height * 0.12f), 40f, 120f);
            float x0 = Screen.width - pad * 3.2f;
            float buttonW = Mathf.Min(190f, Screen.width * 0.25f, (x0 - 36f) * 0.5f);
            float buttonH = Mathf.Max(48f, Screen.height * 0.065f);
            float y = Screen.height - buttonH - 18f;
            if (buttonW >= 32f)
            {
                if (GUI.Button(new Rect(12, y, buttonW, buttonH), "НАЗЕМНЫЙ"))
                    SwitchMode(VehicleMode.Ground);
                if (GUI.Button(new Rect(24 + buttonW, y, buttonW, buttonH), "ВОЗДУШНЫЙ"))
                    SwitchMode(VehicleMode.Air);
            }
            // Keep the two-row touch pad inside the screen on landscape phones and tablets.
            float y0 = Screen.height - pad * 2f - 18f;
            forward = GUI.RepeatButton(new Rect(x0 + pad, y0, pad, pad), "▲");
            left = GUI.RepeatButton(new Rect(x0, y0 + pad, pad, pad), "◀");
            backward = GUI.RepeatButton(new Rect(x0 + pad, y0 + pad, pad, pad), "▼");
            right = GUI.RepeatButton(new Rect(x0 + pad * 2f, y0 + pad, pad, pad), "▶");
            up = false;
            down = false;
            if (mode == VehicleMode.Air)
            {
                // Place altitude controls above the mode selectors and left of the D-pad.
                float availableHeight = y - 126f;
                float availableWidth = (x0 - 36f) * 0.5f;
                float altitudePad = Mathf.Min(pad, Mathf.Min(availableHeight, availableWidth));
                if (altitudePad >= 32f)
                {
                    float altitudeY = y - altitudePad - 18f;
                    up = GUI.RepeatButton(new Rect(12, altitudeY, altitudePad, altitudePad), "+");
                    down = GUI.RepeatButton(new Rect(24 + altitudePad, altitudeY, altitudePad, altitudePad), "−");
                }
            }
        }

        private void DestroyVehicle()
        {
            if (vehicle != null)
            {
                Destroy(vehicle.gameObject);
                vehicle = null;
            }

            for (int i = 0; i < generatedMaterials.Count; i++)
                if (generatedMaterials[i] != null)
                    Destroy(generatedMaterials[i]);
            generatedMaterials.Clear();
        }

        private void OnDestroy()
        {
            DestroyVehicle();
        }

        private static int sixty() { return 60; }
    }
}
