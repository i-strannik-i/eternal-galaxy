using UnityEngine;

namespace EternalGalaxy.World.Topology
{
    [DisallowMultipleComponent]
    public sealed class NewEdenMacroFrameRateDisplay : MonoBehaviour
    {
        private const double SamplePeriod = 0.25;
        private readonly GUIContent fpsLabel = new GUIContent("FPS —");
        private readonly GUIContent frameTimeLabel = new GUIContent("Frame Time —");
        private GUIStyle labelStyle;
        private Vector2 lineSize;
        private bool sizeDirty = true;
        private double measuredSeconds;
        private int measuredFrames;

        private void Update()
        {
            measuredSeconds += Time.unscaledDeltaTime;
            measuredFrames++;
            if (measuredSeconds < SamplePeriod)
                return;

            fpsLabel.text = $"FPS {measuredFrames / measuredSeconds:F1}";
            frameTimeLabel.text = $"Frame Time {measuredSeconds * 1000 / measuredFrames:F2} ms";
            sizeDirty = true;
            measuredSeconds = 0;
            measuredFrames = 0;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                return;

            labelStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                normal = { textColor = Color.white },
                padding = new RectOffset(8, 8, 0, 0)
            };

            int fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(safe.width, safe.height) / 42), 13, 20);
            if (sizeDirty || labelStyle.fontSize != fontSize)
            {
                labelStyle.fontSize = fontSize;
                Vector2 fpsSize = labelStyle.CalcSize(fpsLabel);
                Vector2 timeSize = labelStyle.CalcSize(frameTimeLabel);
                lineSize = new Vector2(Mathf.Max(fpsSize.x, timeSize.x) + 10f,
                    Mathf.Max(fpsSize.y, timeSize.y, fontSize * 1.5f));
                sizeDirty = false;
            }

            float margin = Mathf.Min(12f, Mathf.Min(safe.width, safe.height) * 0.025f);
            float width = Mathf.Min(lineSize.x, safe.width - margin * 2f);
            float height = Mathf.Min(lineSize.y, (safe.height - margin * 2f) * 0.5f);
            float x = safe.xMin + margin;
            float y = Screen.height - safe.yMax + margin;
            GUI.Box(new Rect(x, y, width, height * 2f), GUIContent.none);
            GUI.Label(new Rect(x, y, width, height), fpsLabel, labelStyle);
            GUI.Label(new Rect(x, y + height, width, height), frameTimeLabel, labelStyle);
        }
    }
}
