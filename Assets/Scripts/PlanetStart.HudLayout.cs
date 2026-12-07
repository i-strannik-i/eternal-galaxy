using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private readonly HudPlacement compassPlacement = new HudPlacement("compass", new Rect(746, 21, 230, 76));
        private readonly HudPlacement mapPlacement = new HudPlacement("colony-map", new Rect(676, 110, 300, 333));
        private readonly HudPlacement eskinPlacement = new HudPlacement("eskin", new Rect(24, 208, 64, 64));

        private sealed class HudPlacement
        {
            private readonly string key;
            private Vector2 grab;
            private bool dragging;
            private bool moved;
            public Rect Area { get; private set; }

            public HudPlacement(string name, Rect initial)
            {
                key = "new-eden.hud." + name;
                Area = initial;
            }

            public void Load() => Move(new Vector2(PlayerPrefs.GetFloat(key + ".x", Area.x),
                PlayerPrefs.GetFloat(key + ".y", Area.y)));

            public bool Drag(Rect handle)
            {
                int control = GUIUtility.GetControlID(FocusType.Passive);
                Event input = Event.current;
                if (input.type == EventType.MouseDown && input.button == 0 && handle.Contains(input.mousePosition))
                {
                    dragging = true;
                    moved = false;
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
                moved |= (target - Area.position).sqrMagnitude >= 25f;
                if (moved)
                    Move(target);
            }

            private void Move(Vector2 position)
            {
                var area = Area;
                area.position = new Vector2(Mathf.Clamp(position.x, 8, 992 - area.width),
                    Mathf.Clamp(position.y, 8, 472 - area.height));
                Area = area;
            }

            public void Save()
            {
                if (!dragging)
                    return;
                dragging = false;
                if (!moved)
                    return;
                PlayerPrefs.SetFloat(key + ".x", Area.x);
                PlayerPrefs.SetFloat(key + ".y", Area.y);
                PlayerPrefs.Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
                return;
            compassPlacement.Save();
            mapPlacement.Save();
            eskinPlacement.Save();
        }
    }
}
