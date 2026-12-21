using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderStudy
{
    /// <summary>
    /// Main menu: every scene in the Build Settings (except this one, index 0) as a card in a grid.
    /// A card shows the thumbnail Resources/MenuThumbs/&lt;scene file name&gt; when there is one.
    /// Type to filter, Enter opens the first match, Esc clears the filter.
    /// Scroll with the wheel, PageUp / PageDown, the bar on the right or by dragging the grid.
    /// </summary>
    public class DemoMenu : MonoBehaviour
    {
        public string title = "Shaders & VFX study";
        [TextArea(2, 6)] public string subtitle = "";
        [Tooltip("Smallest card width (virtual pixels); the number of columns follows the window width.")]
        public float minCardWidth = 220f;

        private class Entry
        {
            public int buildIndex;
            public string number;
            public string name;
            public string search;
            public bool desktopOnly;
            public Texture2D thumbnail;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Entry> visible = new List<Entry>();
        private string filter = "";
        private string appliedFilter = null;
        private float scroll;          // what is drawn
        private float scrollTarget;    // what it eases to (wheel, keys, fling)
        private float maxScroll;
        private bool pressed;          // mouse went down on the grid, not a drag yet
        private bool dragging;
        private bool draggingBar;
        private float grabOffset;
        private float pressY, lastDragY, lastDragTime, dragSpeed;
        private float contentHeight;
        private bool focusSearch = true;

        private const float Gap = 16f;
        private const float MaxWidth = 1500f;
        private const float WheelStep = 90f;
        private const float DragThreshold = 8f;

#if UNITY_WEBGL
        // WebGL has no geometry/tessellation shaders (45-48) and no compute shaders or
        // structured buffers (53-58, 60, 61): these demos only work in the desktop build.
        private static readonly string[] desktopOnlyPrefixes = { "45_", "46_", "47_", "48_", "53_", "54_", "55_", "56_", "57_", "58_", "60_", "61_" };
#endif

        /// <summary>True in a web build for the scenes that need features WebGL does not have.</summary>
        public static bool IsDesktopOnly(string sceneName)
        {
#if UNITY_WEBGL
            foreach (string prefix in desktopOnlyPrefixes)
                if (sceneName.StartsWith(prefix)) return true;
#endif
            return false;
        }

        private void Awake()
        {
            for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string file = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                int split = file.IndexOf('_');
                var e = new Entry
                {
                    buildIndex = i,
                    number = split > 0 ? file.Substring(0, split) : i.ToString("00"),
                    name = (split > 0 ? file.Substring(split + 1) : file).Replace('_', ' ').Replace('-', ' '),
                    thumbnail = Resources.Load<Texture2D>("MenuThumbs/" + file),
                };
                e.desktopOnly = IsDesktopOnly(file);
                e.search = (e.number + " " + e.name).ToLowerInvariant();
                entries.Add(e);
            }
        }

        private void RefreshFilter()
        {
            if (appliedFilter == filter) return;
            appliedFilter = filter;
            visible.Clear();
            string[] words = filter.ToLowerInvariant().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (Entry e in entries)
            {
                bool match = true;
                foreach (string w in words)
                    if (!e.search.Contains(w)) { match = false; break; }
                if (match) visible.Add(e);
            }
            scroll = scrollTarget = 0f;
        }

        private void OnGUI()
        {
            Vector2 screen = DemoUI.BeginScaled();
            DemoUI.DrawBackground(new Rect(0, 0, screen.x, screen.y));

            float width = Mathf.Min(MaxWidth, screen.x - 64f);
            float left = (screen.x - width) * 0.5f;
            float y = 36f;

            HandleKeys(screen.y);

            // Header: title and subtitle on the left, search on the right
            float searchWidth = Mathf.Min(320f, width * 0.4f);
            float textWidth = width - searchWidth - 24f;
            GUI.Label(new Rect(left, y, textWidth, 40), title, DemoUI.H1);
            float subHeight = 0f;
            if (!string.IsNullOrEmpty(subtitle))
            {
                var sub = new GUIContent(subtitle);
                subHeight = DemoUI.Small.CalcHeight(sub, textWidth);
                GUI.Label(new Rect(left, y + 46, textWidth, subHeight), sub, DemoUI.Small);
            }

            Rect searchRect = new Rect(left + width - searchWidth, y + 4, searchWidth, 38);
            GUI.SetNextControlName("search");
            filter = GUI.TextField(searchRect, filter, 60, DemoUI.FieldStyle);
            if (string.IsNullOrEmpty(filter))
                GUI.Label(new Rect(searchRect.x + 13, searchRect.y + 10, searchRect.width, 20), "Search demos...", DemoUI.Small);
            if (focusSearch && Event.current.type == EventType.Repaint) { GUI.FocusControl("search"); focusSearch = false; }
            RefreshFilter();

            string count = visible.Count == entries.Count ? entries.Count + " demos" : visible.Count + " of " + entries.Count;
            GUI.Label(new Rect(searchRect.x, searchRect.yMax + 6, searchRect.width, 18), count, new GUIStyle(DemoUI.Small) { alignment = TextAnchor.UpperRight });

            y += Mathf.Max(70f, 52f + subHeight) + 20f;
            DemoUI.DrawRect(new Rect(left, y, width, 1), DemoUI.Line);
            y += 1f;

            // Card grid in a clipped, scrollable area
            float footer = 34f;
            Rect view = new Rect(left - 8f, y, width + 16f, screen.y - y - footer);
            int columns = Mathf.Max(1, Mathf.FloorToInt((width + Gap) / (minCardWidth + Gap)));
            float cardW = (width - Gap * (columns - 1)) / columns;
            bool anyThumb = false;
            foreach (Entry e in entries) if (e.thumbnail != null) { anyThumb = true; break; }
            float cardH = anyThumb ? cardW * 9f / 16f + 52f : 64f;
            int rows = Mathf.CeilToInt(visible.Count / (float) columns);
            contentHeight = Gap + rows * (cardH + Gap);

            maxScroll = Mathf.Max(0f, contentHeight - view.height);
            Rect track = new Rect(view.xMax, view.y, 24f, view.height);
            float barH = maxScroll > 0f ? Mathf.Max(48f, view.height * view.height / contentHeight) : view.height;
            HandleScroll(view, track, barH);

            GUI.BeginGroup(view);
            for (int i = 0; i < visible.Count; i++)
            {
                int col = i % columns, row = i / columns;
                Rect card = new Rect(8f + col * (cardW + Gap), Gap + row * (cardH + Gap) - scroll, cardW, cardH);
                if (card.yMax < 0 || card.y > view.height) continue;
                DrawCard(card, visible[i], anyThumb);
            }
            if (visible.Count == 0)
            {
                string msg = entries.Count == 0 ? "No demos in the Build Settings yet." : "No demo matches \"" + filter + "\".";
                GUI.Label(new Rect(8, 40, width, 24), msg, new GUIStyle(DemoUI.Body) { alignment = TextAnchor.MiddleCenter });
            }
            GUI.EndGroup();

            if (maxScroll > 0f)
            {
                bool hot = draggingBar || (!dragging && track.Contains(Event.current.mousePosition));
                float barW = hot ? 12f : 8f;
                float barX = track.center.x - barW * 0.5f;
                float barY = track.y + (track.height - barH) * (scroll / maxScroll);
                DrawBar(new Rect(barX, track.y, barW, track.height), new Color(1f, 1f, 1f, 0.05f));
                DrawBar(new Rect(barX, barY, barW, barH), draggingBar ? DemoUI.Accent : new Color(1f, 1f, 1f, hot ? 0.45f : 0.25f));
            }

            GUI.Label(new Rect(left, screen.y - footer + 8f, width, 20),
                "Click a demo  ·  drag or wheel to scroll  ·  type to filter, Enter opens the first match  ·  inside a demo: N / B next / previous, M menu, H hide the panel",
                new GUIStyle(DemoUI.Small) { alignment = TextAnchor.MiddleCenter, wordWrap = false });
        }

        private static void DrawBar(Rect r, Color color)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, r.width * 0.5f);
        }

        /// <summary>Wheel, scroll bar and grid dragging. Runs before the cards so a drag can cancel their click.</summary>
        private void HandleScroll(Rect view, Rect track, float barH)
        {
            Event ev = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            float travel = Mathf.Max(1f, track.height - barH);

            switch (ev.rawType)
            {
                case EventType.ScrollWheel:
                    if (!view.Contains(ev.mousePosition) && !track.Contains(ev.mousePosition)) break;
                    scrollTarget += ev.delta.y * WheelStep;
                    ev.Use();
                    break;

                case EventType.MouseDown:
                    if (ev.button != 0 || maxScroll <= 0f) break;
                    if (track.Contains(ev.mousePosition))
                    {
                        // On the bar: keep the grab point. On the track: centre the bar on the pointer.
                        float barY = track.y + travel * (scroll / maxScroll);
                        bool onBar = ev.mousePosition.y >= barY && ev.mousePosition.y <= barY + barH;
                        grabOffset = onBar ? ev.mousePosition.y - barY : barH * 0.5f;
                        draggingBar = true;
                        GUIUtility.hotControl = id;
                        MoveBar(ev.mousePosition.y, track.y, travel);
                        ev.Use();
                    }
                    else if (view.Contains(ev.mousePosition))
                    {
                        // Not used: a press without movement is still a click on the card
                        pressed = true;
                        pressY = ev.mousePosition.y;
                        scrollTarget = scroll;
                    }
                    break;

                case EventType.MouseDrag:
                    if (draggingBar)
                    {
                        MoveBar(ev.mousePosition.y, track.y, travel);
                        ev.Use();
                        break;
                    }
                    if (pressed && Mathf.Abs(ev.mousePosition.y - pressY) > DragThreshold)
                    {
                        pressed = false;
                        dragging = true;
                        dragSpeed = 0f;
                        lastDragY = ev.mousePosition.y;
                        lastDragTime = Time.unscaledTime;
                        GUIUtility.hotControl = id;    // takes the press away from the card
                    }
                    if (dragging)
                    {
                        float move = lastDragY - ev.mousePosition.y;
                        float dt = Time.unscaledTime - lastDragTime;
                        if (dt > 0f)
                        {
                            dragSpeed = Mathf.Lerp(dragSpeed, move / dt, 0.5f);
                            lastDragTime = Time.unscaledTime;
                        }
                        lastDragY = ev.mousePosition.y;
                        scroll = scrollTarget = Mathf.Clamp(scroll + move, 0f, maxScroll);
                        ev.Use();
                    }
                    break;

                case EventType.MouseUp:
                    pressed = false;
                    if (!dragging && !draggingBar) break;
                    // Fling, unless the pointer was held still before the release
                    if (dragging && Time.unscaledTime - lastDragTime < 0.08f) scrollTarget = scroll + dragSpeed * 0.3f;
                    dragging = draggingBar = false;
                    GUIUtility.hotControl = 0;
                    ev.Use();
                    break;
            }

            scrollTarget = Mathf.Clamp(scrollTarget, 0f, maxScroll);
            if (ev.type == EventType.Repaint)
                scroll = Mathf.Lerp(scroll, scrollTarget, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);
        }

        private void MoveBar(float mouseY, float trackY, float travel)
        {
            scroll = scrollTarget = Mathf.Clamp01((mouseY - grabOffset - trackY) / travel) * maxScroll;
        }

        private void DrawCard(Rect r, Entry e, bool withThumb)
        {
            if (GUI.Button(r, GUIContent.none, DemoUI.CardStyle))
                SceneManager.LoadScene(e.buildIndex);

            bool hover = !dragging && !draggingBar && r.Contains(Event.current.mousePosition);
            float textY = r.y + (r.height - 20f) * 0.5f;
            if (withThumb)
            {
                Rect img = new Rect(r.x + 6, r.y + 6, r.width - 12, (r.width - 12) * 9f / 16f);
                if (e.thumbnail != null)
                {
                    Color old = GUI.color;
                    GUI.color = e.desktopOnly ? new Color(1, 1, 1, 0.45f) : (hover ? Color.white : new Color(0.88f, 0.88f, 0.88f, 1f));
                    GUI.DrawTexture(img, e.thumbnail, ScaleMode.ScaleAndCrop);
                    GUI.color = old;
                }
                else
                {
                    DemoUI.DrawRect(img, DemoUI.Hex(0x121620));
                }
                textY = img.yMax + 10f;
            }

            Vector2 numSize = DemoUI.Number.CalcSize(new GUIContent(e.number));
            GUI.Label(new Rect(r.x + 14, textY + 1, numSize.x, 20), e.number, DemoUI.Number);
            GUI.Label(new Rect(r.x + 22 + numSize.x, textY, r.width - numSize.x - 36, 20), e.name, DemoUI.CardTitle);

            if (e.desktopOnly)
            {
                var pill = new GUIContent("DESKTOP ONLY");
                Vector2 s = DemoUI.PillStyle.CalcSize(pill);
                GUI.Label(new Rect(r.xMax - s.x - 12, r.y + 12, s.x, s.y), pill, DemoUI.PillStyle);
            }
        }

        private void HandleKeys(float screenHeight)
        {
            Event ev = Event.current;
            if (ev.type != EventType.KeyDown) return;
            switch (ev.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (visible.Count > 0) SceneManager.LoadScene(visible[0].buildIndex);
                    ev.Use();
                    break;
                case KeyCode.Escape:
                    filter = "";
                    ev.Use();
                    break;
                case KeyCode.PageDown:
                    scrollTarget += screenHeight * 0.6f;
                    ev.Use();
                    break;
                case KeyCode.PageUp:
                    scrollTarget -= screenHeight * 0.6f;
                    ev.Use();
                    break;
            }
        }
    }
}
