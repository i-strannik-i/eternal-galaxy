using System;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy.World.Topology
{
    [DisallowMultipleComponent]
    public sealed class NewEdenMacroOrbitControls : MonoBehaviour
    {
        private const int NoFinger = -1;
        private const float DragDegreesPerScreen = 150f;
        private const float StickDegreesPerSecond = 90f;
        private const float StickDeadZone = 0.12f;

        [SerializeField] private Transform orbitTarget;
        [SerializeField, Min(1f)] private float minimumDistance = 110f;
        [SerializeField, Min(1f)] private float maximumDistance = 650f;

        private int stickFinger = NoFinger;
        private int firstLookFinger = NoFinger;
        private int secondLookFinger = NoFinger;
        private Vector2 lastLookPosition;
        private float lastPinchDistance;
        private Vector2 stickInput;
        private bool mouseOnStick;
        private readonly HashSet<int> fingersOnUi = new HashSet<int>();
        private bool mouseOnUi;
        private bool queuedMouseDrag;
        private bool draggingView;
        private float targetDistance;
        private float targetYaw;
        private float targetPitch;
        private float zoomResponse;
        private float poleLimit = 85f;
        private Func<Vector2, bool> isOverUi;
        private bool hideStickOnDesktop;

        public float Distance => distance;

        internal void RefreshTargetPosition() => ApplyOrbit();

        internal void SetTarget(Transform target, float minimum, float maximum)
        {
            orbitTarget = target;
            minimumDistance = minimum;
            maximumDistance = maximum;
        }

        public void Configure(float zoomSpeed, float pitchLimit, Func<Vector2, bool> blockInput,
            bool touchOnlyStick)
        {
            zoomResponse = zoomSpeed;
            poleLimit = pitchLimit;
            isOverUi = blockInput;
            hideStickOnDesktop = touchOnlyStick;
            queuedMouseDrag = true;
        }

        public void SetView(float longitude, float latitude, float radius, bool immediate = false)
        {
            targetYaw = Mathf.Repeat(90f - longitude, 360f);
            targetPitch = Mathf.Clamp(latitude, -poleLimit, poleLimit);
            targetDistance = Mathf.Clamp(radius, minimumDistance, MaxDistance);
            if (immediate || zoomResponse <= 0f)
            {
                distance = targetDistance;
                yaw = targetYaw;
                pitch = targetPitch;
                ApplyOrbit();
            }
        }

        private float yaw;
        private float pitch;
        private float distance;
        private Texture2D stickDisc;

        private void Awake()
        {
            if (orbitTarget == null)
            {
                enabled = false;
                return;
            }

            Vector3 offset = transform.position - orbitTarget.position;
            distance = targetDistance = Mathf.Clamp(offset.magnitude, minimumDistance, MaxDistance);
            yaw = targetYaw = Mathf.Repeat(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, 360f);
            pitch = targetPitch = Mathf.Asin(Mathf.Clamp(offset.y / distance, -1f, 1f)) * Mathf.Rad2Deg;
            stickDisc = CreateDisc();
        }

        private float MaxDistance => Mathf.Max(minimumDistance, maximumDistance);

        private void Update()
        {
            Rect safe = Screen.safeArea;
            Rect control = StickRect(safe);
            int touches = Input.touchCount;
            if (touches > 0)
                ReadTouches(touches, control, safe);
            else
            {
                ResetTouches();
                fingersOnUi.Clear();
                ReadMouse(control, safe);
            }

            if (stickInput.sqrMagnitude > 0)
                Rotate(stickInput * (StickDegreesPerSecond * Time.unscaledDeltaTime));

            AdvanceOrbit(Time.unscaledDeltaTime);
        }

        private void AdvanceOrbit(float seconds)
        {
            if (zoomResponse <= 0f || (distance == targetDistance && yaw == targetYaw && pitch == targetPitch))
                return;

            // Limit one animation step when the window resumes after a stalled frame.
            float step = 1f - Mathf.Exp(-Mathf.Min(seconds, 1f / 15f) * zoomResponse);
            distance = Mathf.Lerp(distance, targetDistance, step);
            yaw = Mathf.Repeat(Mathf.LerpAngle(yaw, targetYaw, step), 360f);
            pitch = Mathf.Lerp(pitch, targetPitch, step);
            if (Mathf.Abs(targetDistance - distance) < 0.001f)
                distance = targetDistance;
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, targetYaw)) < 0.001f)
                yaw = targetYaw;
            if (Mathf.Abs(targetPitch - pitch) < 0.001f)
                pitch = targetPitch;
            ApplyOrbit();
        }

        private void ReadTouches(int count, Rect control, Rect safe)
        {
            Touch first = default;
            Touch second = default;
            int lookTouches = 0;
            bool stickPresent = false;

            for (int i = 0; i < count; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && isOverUi?.Invoke(touch.position) == true)
                    fingersOnUi.Add(touch.fingerId);
                if (fingersOnUi.Contains(touch.fingerId))
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        fingersOnUi.Remove(touch.fingerId);
                    continue;
                }
                if (touch.phase == TouchPhase.Ended && touch.fingerId == firstLookFinger
                    && secondLookFinger == NoFinger && stickFinger == NoFinger)
                    RotateDrag(touch.position - lastLookPosition, safe);

                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    continue;

                if (touch.fingerId == stickFinger ||
                    (stickFinger == NoFinger && touch.phase == TouchPhase.Began && InsideStick(touch.position, control)))
                {
                    stickFinger = touch.fingerId;
                    stickPresent = true;
                    MoveStick(touch.position, control);
                    continue;
                }

                if (lookTouches == 0)
                    first = touch;
                else if (lookTouches == 1)
                    second = touch;
                lookTouches++;
            }

            if (!stickPresent)
            {
                stickFinger = NoFinger;
                stickInput = Vector2.zero;
            }

            if (lookTouches >= 2)
            {
                ReadPinch(first, second);
                return;
            }

            if (lookTouches == 1 && !stickPresent)
            {
                Vector2 position = first.position;
                if (first.fingerId == firstLookFinger && secondLookFinger == NoFinger)
                    RotateDrag(position - lastLookPosition, safe);

                firstLookFinger = first.fingerId;
                lastLookPosition = position;
            }
            else
                firstLookFinger = NoFinger;
            secondLookFinger = NoFinger;
        }

        private void ReadPinch(Touch first, Touch second)
        {
            int lowId = Mathf.Min(first.fingerId, second.fingerId);
            int highId = Mathf.Max(first.fingerId, second.fingerId);
            float separation = Vector2.Distance(first.position, second.position);
            if (lowId == firstLookFinger && highId == secondLookFinger && lastPinchDistance > 1f && separation > 1f)
                Zoom(lastPinchDistance / separation);

            firstLookFinger = lowId;
            secondLookFinger = highId;
            lastPinchDistance = separation;
        }

        private void ResetTouches()
        {
            stickFinger = NoFinger;
            firstLookFinger = NoFinger;
            secondLookFinger = NoFinger;
            stickInput = Vector2.zero;
        }

        private void ReadMouse(Rect control, Rect safe)
        {
            Vector2 position = Input.mousePosition;
            if (!queuedMouseDrag && Input.GetMouseButtonDown(0))
            {
                mouseOnUi = isOverUi?.Invoke(position) == true;
                mouseOnStick = (!hideStickOnDesktop || Input.touchSupported) && InsideStick(position, control);
                lastLookPosition = position;
            }

            if (!queuedMouseDrag && !mouseOnUi && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
            {
                if (mouseOnStick && !Input.GetMouseButtonUp(0))
                    MoveStick(position, control);
                else if (!mouseOnStick)
                    RotateDrag(position - lastLookPosition, safe);
                lastLookPosition = position;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (!Mathf.Approximately(scroll, 0f) && isOverUi?.Invoke(position) != true)
                Zoom(Mathf.Pow(0.84f, scroll));
        }

        private void MoveStick(Vector2 position, Rect control)
        {
            if (control.width <= 0f)
                return;
            Vector2 direction = (position - control.center) / (control.width * 0.5f);
            float magnitude = Mathf.Min(direction.magnitude, 1f);
            stickInput = direction.normalized * Mathf.InverseLerp(StickDeadZone, 1f, magnitude);
        }

        private void RotateDrag(Vector2 delta, Rect safe)
        {
            float shortSide = Mathf.Min(safe.width, safe.height);
            if (shortSide > 0f && delta.sqrMagnitude > 0f)
                Rotate(-delta * (DragDegreesPerScreen / shortSide));
        }

        private void Rotate(Vector2 degrees)
        {
            yaw = targetYaw = Mathf.Repeat(yaw + degrees.x, 360f);
            pitch = targetPitch = Mathf.Clamp(pitch + degrees.y, -poleLimit, poleLimit);
            ApplyOrbit();
        }

        private void Zoom(float factor)
        {
            targetDistance = Mathf.Clamp(targetDistance * factor, minimumDistance, MaxDistance);
            if (zoomResponse <= 0f)
            {
                distance = targetDistance;
                ApplyOrbit();
            }
        }

        private void ApplyOrbit()
        {
            Vector3 offset = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * distance;
            transform.SetPositionAndRotation(orbitTarget.position + offset,
                Quaternion.LookRotation(-offset, Vector3.up));
        }

        private static Rect StickRect(Rect safe)
        {
            float shortSide = Mathf.Min(safe.width, safe.height);
            float size = Mathf.Min(Mathf.Clamp(shortSide * 0.22f, 74f, 160f), shortSide * 0.75f);
            float margin = shortSide * 0.025f;
            return new Rect(safe.xMax - size - margin, safe.yMin + margin, size, size);
        }

        private static bool InsideStick(Vector2 position, Rect control) =>
            (position - control.center).sqrMagnitude <= control.width * control.width * 0.25f;

        private void ReadQueuedMouse(Event input, Rect safe)
        {
            if (input.button != 0)
                return;
            Vector2 position = new Vector2(input.mousePosition.x, Screen.height - input.mousePosition.y);
            switch (input.rawType)
            {
                case EventType.MouseDown:
                    draggingView = isOverUi?.Invoke(position) != true;
                    lastLookPosition = position;
                    break;
                case EventType.MouseDrag:
                case EventType.MouseUp:
                    if (draggingView)
                        RotateDrag(position - lastLookPosition, safe);
                    lastLookPosition = position;
                    if (input.rawType == EventType.MouseUp)
                        draggingView = false;
                    break;
            }
        }

        private void OnGUI()
        {
            if (queuedMouseDrag && Input.touchCount == 0)
                ReadQueuedMouse(Event.current, Screen.safeArea);
            if (Event.current.type != EventType.Repaint || stickDisc == null || (hideStickOnDesktop && !Input.touchSupported))
                return;

            Rect bounds = StickRect(Screen.safeArea);
            bounds.y = Screen.height - bounds.yMax;
            float radius = bounds.width * 0.5f;
            Vector2 offset = new Vector2(stickInput.x, -stickInput.y) * radius * 0.48f;
            Vector2 center = bounds.center + offset;
            float knobRadius = radius * 0.34f;
            Color previous = GUI.color;
            GUI.color = new Color(0.53f, 0.72f, 0.92f, 0.72f);
            GUI.DrawTexture(bounds, stickDisc);
            GUI.color = new Color(0.77f, 0.89f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(center.x - knobRadius, center.y - knobRadius,
                knobRadius * 2f, knobRadius * 2f), stickDisc);
            GUI.color = previous;
        }

        private static Texture2D CreateDisc()
        {
            const int size = 64;
            const float radius = size * 0.5f - 1f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x - radius, y - radius).magnitude;
                    float alpha = Mathf.Clamp01(radius - d) * (d >= radius - 3f ? 0.95f : 0.24f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (stickDisc != null)
                Destroy(stickDisc);
        }
    }
}
