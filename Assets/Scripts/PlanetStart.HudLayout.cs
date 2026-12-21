using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private readonly HudPlacement mapPlacement = new HudPlacement("colony-districts", new Rect(24, 105, 300, 233));
        private readonly HudPlacement eskinPlacement = new HudPlacement("eskin-corner-large", new Rect(2, 2, 70, 70), insetFromTopLeft: true);
        private readonly HudPlacement chatPlacement = new HudPlacement("dialogue-dock", new Rect(9, 9, ChatWidth, ChatHeight), insetFromBottomLeft: true);

        private void UpdateHudPlacementBounds(Rect layout, float scale)
        {
            Rect bounds = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
            mapPlacement.SetBounds(bounds);
            eskinPlacement.SetBounds(bounds);
            chatSafeBounds = bounds;
            chatPlacement.SetBounds(bounds, new Vector2(
                Mathf.Min(ChatWidth, bounds.width), Mathf.Min(ChatHeight, bounds.height)));
        }

        private static Rect HudDragBounds(Rect safeArea, float screenHeight, Rect layout, float scale)
        {
            const float edgePadding = 3f;
            return Rect.MinMaxRect(
                (safeArea.xMin - layout.x) / scale + edgePadding,
                (screenHeight - safeArea.yMax - layout.y) / scale + edgePadding,
                (safeArea.xMax - layout.x) / scale - edgePadding,
                (screenHeight - safeArea.yMin - layout.y) / scale - edgePadding);
        }

        private sealed class HudPlacement
        {
            private readonly string key;
            private readonly int controlHint;
            private Rect bounds;
            private Vector2 preferredPosition;
            private readonly bool insetFromTopLeft;
            private readonly bool insetFromBottomLeft;
            private bool hasSavedPosition;
            private Vector2 RestingPosition => hasSavedPosition ? preferredPosition : insetFromBottomLeft
                ? new Vector2(bounds.xMin + preferredPosition.x, bounds.yMax - Area.height - preferredPosition.y)
                : insetFromTopLeft ? bounds.min + preferredPosition : preferredPosition;
            private Vector2 grab;
            private Vector2 pressPosition;
            private bool dragging;
            private bool moved;
            public Rect Area { get; private set; }

            public HudPlacement(string name, Rect initial, bool insetFromTopLeft = false, bool insetFromBottomLeft = false)
            {
                this.insetFromTopLeft = insetFromTopLeft;
                this.insetFromBottomLeft = insetFromBottomLeft;
                key = "new-eden.hud." + name;
                controlHint = key.GetHashCode();
                preferredPosition = initial.position;
                Area = initial;
            }

            public void Load()
            {
                hasSavedPosition = PlayerPrefs.HasKey(key + ".x");
                preferredPosition = new Vector2(PlayerPrefs.GetFloat(key + ".x", preferredPosition.x),
                    PlayerPrefs.GetFloat(key + ".y", preferredPosition.y));
                Move(RestingPosition);
            }

            public void SetBounds(Rect value, Vector2? size = null)
            {
                if (bounds.Equals(value) && (!size.HasValue || Area.size == size.Value))
                    return;
                bounds = value;
                if (size.HasValue)
                    Area = new Rect(Area.position, size.Value);
                Move(dragging ? Area.position : RestingPosition);
            }

            public bool Drag(Rect handle)
            {
                int control = GUIUtility.GetControlID(controlHint, FocusType.Passive);
                Event input = Event.current;
                if (input.type == EventType.MouseDown && input.button == 0 && handle.Contains(input.mousePosition))
                {
                    dragging = true;
                    moved = false;
                    pressPosition = input.mousePosition;
                    grab = input.mousePosition - Area.position;
                    GUIUtility.hotControl = control;
                    input.Use();
                }
                else if (dragging && GUIUtility.hotControl == control)
                {
                    if (input.type == EventType.MouseDrag)
                    {
                        UpdatePosition(input.mousePosition);
                        input.Use();
                    }
                    else if (input.type == EventType.MouseUp)
                    {
                        UpdatePosition(input.mousePosition);
                        bool tapped = !moved && handle.Contains(input.mousePosition);
                        Save();
                        GUIUtility.hotControl = 0;
                        input.Use();
                        return tapped;
                    }
                }
                return false;
            }

            private void UpdatePosition(Vector2 mouse)
            {
                Vector2 target = mouse - grab;
                moved |= (mouse - pressPosition).sqrMagnitude >= 25f;
                if (moved)
                    Move(target);
            }

            private void Move(Vector2 position)
            {
                var area = Area;
                area.position = new Vector2(Mathf.Clamp(position.x, bounds.xMin, bounds.xMax - area.width),
                    Mathf.Clamp(position.y, bounds.yMin, bounds.yMax - area.height));
                Area = area;
            }

            public void Save()
            {
                if (!dragging)
                    return;
                dragging = false;
                if (!moved)
                    return;
                hasSavedPosition = true;
                preferredPosition = Area.position;
                PlayerPrefs.SetFloat(key + ".x", preferredPosition.x);
                PlayerPrefs.SetFloat(key + ".y", preferredPosition.y);
                PlayerPrefs.Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
                return;
            mapPlacement.Save();
            eskinPlacement.Save();
            chatPlacement.Save();
        }
    }
}
