using System;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class ObjectEdgeMenu
    {
        internal enum Kind { Star, Planet, Moon, Station, Belt, Tracer, City, Settlement, Outpost }

        internal readonly struct Entry
        {
            internal readonly string Id, Name;
            internal readonly Kind Category;

            internal Entry(string id, string name, Kind category)
            {
                Id = id;
                Name = name;
                Category = category;
            }
        }

        private const float RailWidth = 40f;
        private const float RowHeight = 34f;
        private const float ListWidth = 218f;
        private const float ActionWidth = 156f;
        private static readonly Color Ink = new(.055f, .103f, .15f, .96f);
        private static readonly Color RailInk = new(.07f, .132f, .18f, .97f);
        private static readonly Color Accent = new(.42f, .89f, .83f);
        private static readonly Color Muted = new(.67f, .77f, .83f);
        private static readonly (SpaceTargetActions Action, string Label)[] Commands =
        {
            (SpaceTargetActions.Approach, "Приблизиться"),
            (SpaceTargetActions.Orbit, "Орбита"),
            (SpaceTargetActions.Dock, "Стыковка"),
            (SpaceTargetActions.Fly, "Перелёт"),
            (SpaceTargetActions.Land, "Посадка"),
            (SpaceTargetActions.Focus, "К объекту")
        };
        internal static System.ReadOnlySpan<(SpaceTargetActions Action, string Label)> CommandLabels => Commands;

        private readonly List<Kind> categories = new();
        private IReadOnlyList<Entry> entries;
        private Kind? category;
        private Entry? selected;
        private Vector2 scroll;
        private float listOpened, actionsOpened, rowY;
        private Rect railHit, listHit, actionHit;
        private GUIStyle label, title, objectName;
        private static readonly Dictionary<int, Texture2D> Icons = new();

        internal bool Contains(Vector2 point) =>
            railHit.Contains(point) || listHit.Contains(point) || actionHit.Contains(point);

        internal void Reset()
        {
            category = null;
            selected = null;
            railHit = listHit = actionHit = Rect.zero;
        }

        internal void Select(Entry entry)
        {
            if (category != entry.Category)
                scroll = Vector2.zero;
            if (category == null || category != entry.Category)
                listOpened = Time.unscaledTime;
            category = entry.Category;
            selected = entry;
            actionsOpened = Time.unscaledTime;
            rowY = -1;
        }

        internal void Draw(Rect safe, IReadOnlyList<Entry> items, Func<Entry, SpaceTargetActions> available,
            Action<Entry, SpaceTargetActions> execute, Func<Entry, SpaceTargetActions> unavailable = null)
        {
            if (!ReferenceEquals(entries, items))
            {
                entries = items;
                Reset();
                categories.Clear();
                foreach (Entry entry in items)
                    if (!categories.Contains(entry.Category))
                        categories.Add(entry.Category);
                categories.Sort();
            }
            if (categories.Count == 0)
                return;

            label ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 14, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip,
                normal = { textColor = new Color(.86f, .91f, .95f) }
            };
            title ??= new GUIStyle(label) { fontStyle = FontStyle.Bold, normal = { textColor = Accent } };
            objectName ??= new GUIStyle(label) { wordWrap = true };

            float height = categories.Count * RailWidth + 6f;
            railHit = new Rect(safe.xMax - RailWidth, safe.center.y - height * .5f, RailWidth, height);
            listHit = actionHit = Rect.zero;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && category != null)
            {
                category = null;
                selected = null;
                Event.current.Use();
            }

            Fill(railHit, RailInk);
            Fill(new Rect(railHit.x, railHit.y, 1, railHit.height), new Color(.27f, .45f, .51f));
            for (int i = 0; i < categories.Count; i++)
            {
                Kind kind = categories[i];
                Rect button = new(railHit.x + 2, railHit.y + 3 + i * RailWidth, RailWidth - 3, RailWidth - 1);
                bool active = category == kind;
                if (active || button.Contains(Event.current.mousePosition))
                    Fill(button, new Color(.14f, .31f, .38f, .93f));
                if (active)
                    Fill(new Rect(button.x, button.y + 8, 2, button.height - 16), Accent);
                Icon(button.center, (int)kind, active ? Accent : Muted, 25f);
                if (GUI.Button(button, new GUIContent("", CategoryName(kind)), GUIStyle.none))
                {
                    category = active ? null : kind;
                    selected = null;
                    scroll = Vector2.zero;
                    listOpened = Time.unscaledTime;
                }
            }

            if (category is not Kind group)
                return;
            int count = 0;
            foreach (Entry entry in entries)
                if (entry.Category == group)
                    count++;
            float listHeight = Mathf.Min(308f, 35f + count * RowHeight, safe.height - 14f);
            float listY = Mathf.Clamp(safe.center.y - listHeight * .5f, safe.yMin + 7, safe.yMax - listHeight - 7);
            float slide = Slide(listOpened, ListWidth);
            Rect clip = new(railHit.x - ListWidth, listY, ListWidth, listHeight);
            listHit = new Rect(clip.x + slide, clip.y, clip.width - slide, clip.height);
            GUI.BeginGroup(clip);
            Fill(new Rect(slide, 0, ListWidth, listHeight), Ink);
            Fill(new Rect(slide, 0, ListWidth, 2), Accent);
            GUI.Label(new Rect(slide + 11, 3, ListWidth - 17, 26), CategoryName(group), title);
            Rect viewport = new(slide + 4, 33, ListWidth - 8, listHeight - 34);
            int visible = 0;
            scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, viewport.width - 17, count * RowHeight));
            foreach (Entry entry in entries)
            {
                if (entry.Category != group)
                    continue;
                Rect row = new(0, visible * RowHeight, viewport.width - 17, RowHeight - 1);
                bool active = selected?.Id == entry.Id;
                if (active || row.Contains(Event.current.mousePosition))
                    Fill(row, new Color(.14f, .31f, .38f, .91f));
                if (active)
                    Fill(new Rect(0, row.y + 4, 2, row.height - 8), Accent);
                Icon(new Vector2(17, row.center.y), (int)group, active ? Accent : Muted, 21f);
                GUI.Label(new Rect(31, row.y, row.width - 42, row.height), entry.Name, objectName);
                GUI.Label(new Rect(row.xMax - 12, row.y, 12, row.height), "‹", title);
                if (GUI.Button(row, new GUIContent("", entry.Name), GUIStyle.none))
                {
                    selected = active ? null : entry;
                    actionsOpened = Time.unscaledTime;
                }
                if (selected?.Id == entry.Id)
                    rowY = viewport.y + row.y - scroll.y;
                visible++;
            }
            GUI.EndScrollView();
            GUI.EndGroup();

            if (selected is not Entry target)
                return;
            SpaceTargetActions actions = available(target);
            SpaceTargetActions disabled = unavailable?.Invoke(target) ?? SpaceTargetActions.None;
            SpaceTargetActions visibleActions = actions | disabled;
            int actionCount = 0;
            foreach (var command in Commands)
                if ((visibleActions & command.Action) != 0)
                    actionCount++;
            float actionHeight = 38 + Mathf.Max(1, actionCount) * RowHeight + (disabled != 0 ? 37 : 0);
            float y = Mathf.Clamp(listY + Mathf.Clamp(rowY, 20, listHeight - RowHeight),
                safe.yMin + 7, safe.yMax - actionHeight - 7);
            float actionSlide = Slide(actionsOpened, ActionWidth);
            Rect actionClip = new(clip.x - ActionWidth - 3, y, ActionWidth, actionHeight);
            actionHit = new Rect(actionClip.x + actionSlide, y, ActionWidth - actionSlide, actionHeight);
            GUI.BeginGroup(actionClip);
            Fill(new Rect(actionSlide, 0, ActionWidth, actionHeight), RailInk);
            Fill(new Rect(actionSlide, 0, ActionWidth, 2), Accent);
            GUI.Label(new Rect(actionSlide + 9, 3, ActionWidth - 18, 32), target.Name, objectName);
            SpaceTargetActions chosen = SpaceTargetActions.None;
            int index = 0;
            foreach (var command in Commands)
            {
                if ((visibleActions & command.Action) == 0)
                    continue;
                Rect button = new(actionSlide + 5, 37 + index++ * RowHeight, ActionWidth - 10, RowHeight - 3);
                bool enabled = (actions & command.Action) != 0;
                Fill(button, enabled && button.Contains(Event.current.mousePosition)
                    ? new Color(.21f, .40f, .43f) : new Color(.105f, .21f, .27f));
                Icon(new Vector2(button.x + 17, button.center.y), 100 + (int)command.Action, enabled ? Accent : Muted, 22f);
                Color originalColor = GUI.color;
                if (!enabled)
                    GUI.color = new Color(originalColor.r, originalColor.g, originalColor.b, originalColor.a * .55f);
                GUI.Label(new Rect(button.x + 33, button.y, button.width - 34, button.height), command.Label, label);
                GUI.color = originalColor;
                if (enabled && GUI.Button(button, GUIContent.none, GUIStyle.none))
                    chosen = command.Action;
            }
            if (actionCount == 0)
                GUI.Label(new Rect(actionSlide + 9, 33, ActionWidth - 15, RowHeight), "Манёвров нет", label);
            if (disabled != 0)
                GUI.Label(new Rect(actionSlide + 9, 37 + index * RowHeight, ActionWidth - 18, 35),
                    "Доступно в свободном полёте", objectName);
            GUI.EndGroup();
            if (chosen != SpaceTargetActions.None)
            {
                Reset();
                execute(target, chosen);
            }
        }

        private static float Slide(float began, float width) =>
            width * (1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - began) / .16f));

        private static string CategoryName(Kind kind) => kind switch
        {
            Kind.Star => "Звёзды",
            Kind.Planet => "Планеты",
            Kind.Moon => "Спутники",
            Kind.Station => "Станции",
            Kind.Belt => "Пояса",
            Kind.Tracer => "Малые тела",
            Kind.City => "Города",
            Kind.Settlement => "Поселения",
            _ => "Форпосты"
        };

        private static void Fill(Rect area, Color color)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }

        private static void Icon(Vector2 centre, int key, Color tint, float size)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (!Icons.TryGetValue(key, out Texture2D texture))
            {
                texture = CreateIcon(key);
                Icons.Add(key, texture);
            }
            GUI.DrawTexture(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size),
                texture, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
        }

        private static Texture2D CreateIcon(int key)
        {
            const int size = 40;
            var segments = new List<(Vector2 A, Vector2 B)>();
            void Path(params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++)
                    segments.Add((points[i - 1], points[i]));
            }
            void Ring(Vector2 c, float radius)
            {
                Vector2 v = c + Vector2.right * radius;
                for (int i = 1; i <= 24; i++)
                {
                    float angle = i * Mathf.PI / 12;
                    Vector2 next = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    segments.Add((v, next));
                    v = next;
                }
            }

            switch (key)
            {
                case (int)Kind.Star:
                    Ring(Vector2.zero, 4.7f);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 d = new(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f));
                        Path(d * 7f, d * 9.8f);
                    }
                    break;
                case (int)Kind.Planet:
                    Ring(Vector2.zero, 6f);
                    Path(new(-10, -5), new(-6, -5), new(6, 5), new(10, 5));
                    break;
                case (int)Kind.Moon:
                    Ring(new(-2, -1), 5.7f);
                    Ring(new(7, 5), 2f);
                    break;
                case (int)Kind.Station:
                    Path(new(-8, -8), new(-8, 8), new(8, 8), new(8, -8), new(-8, -8));
                    Path(new(-8, 0), new(-3, 0));
                    Path(new(3, 0), new(8, 0));
                    break;
                case (int)Kind.Belt:
                    Ring(new(-5, -4), 2.8f);
                    Ring(new(6, -1), 2.3f);
                    Ring(new(-1, 6), 3.1f);
                    break;
                case (int)Kind.City:
                    Path(new(-9, -8), new(-9, 5), new(-4, 5), new(-4, 9), new(3, 9), new(3, 1),
                        new(9, 1), new(9, -8), new(-9, -8));
                    Path(new(-1, 4), new(0, 4));
                    Path(new(-6, 0), new(0, 0));
                    Path(new(-6, -4), new(6, -4));
                    break;
                case (int)Kind.Settlement:
                    Path(new(-10, 0), new(0, 8), new(10, 0));
                    Path(new(-7, 2), new(-7, -8), new(7, -8), new(7, 2));
                    Path(new(-1, -8), new(-1, -2), new(2, -2), new(2, -8));
                    break;
                case (int)Kind.Outpost:
                    Path(new(-6, -9), new(6, -9), new(0, 6), new(-6, -9));
                    Path(new(-3, -2), new(3, -2));
                    Ring(new(0, 7), 2f);
                    break;
                case 100 + (int)SpaceTargetActions.Orbit:
                    Ring(Vector2.zero, 7.5f);
                    Ring(Vector2.zero, 2.2f);
                    break;
                case 100 + (int)SpaceTargetActions.Dock:
                    Path(new(-7, -7), new(7, -7), new(7, 7), new(-7, 7));
                    Path(new(-9, 0), new(3, 0), new(-1, 4));
                    Path(new(3, 0), new(-1, -4));
                    break;
                case 100 + (int)SpaceTargetActions.Land:
                    Path(new(0, 9), new(0, -4), new(-4, 0));
                    Path(new(0, -4), new(4, 0));
                    Path(new(-8, -8), new(8, -8));
                    break;
                case 100 + (int)SpaceTargetActions.Fly:
                case 100 + (int)SpaceTargetActions.Approach:
                    Path(new(-9, 0), new(8, 0), new(2, 6));
                    Path(new(8, 0), new(2, -6));
                    break;
                case 100 + (int)SpaceTargetActions.Focus:
                    Ring(Vector2.zero, 5.5f);
                    Path(new(0, 4), new(0, 9));
                    Path(new(0, -4), new(0, -9));
                    Path(new(4, 0), new(9, 0));
                    Path(new(-4, 0), new(-9, 0));
                    break;
                default:
                    Path(new(0, 8), new(8, 0), new(0, -8), new(-8, 0), new(0, 8));
                    Ring(Vector2.zero, 2f);
                    break;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Object navigation icon", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new((x + .5f) * .55f - 11, (y + .5f) * .55f - 11);
                float best = float.PositiveInfinity;
                foreach (var segment in segments)
                {
                    Vector2 delta = segment.B - segment.A;
                    float t = Mathf.Clamp01(Vector2.Dot(p - segment.A, delta) / delta.sqrMagnitude);
                    best = Mathf.Min(best, (p - segment.A - t * delta).sqrMagnitude);
                }
                byte alpha = (byte)Mathf.RoundToInt(255f * (1f - Mathf.InverseLerp(.46f, .95f, Mathf.Sqrt(best))));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
