using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderStudy
{
    /// <summary>
    /// On-screen panel shown in every demo scene (Play mode): title, notes and controls on the left,
    /// navigation between the demo scenes of the Build Settings at the bottom right.
    /// Keys: N / PageDown = next scene, B / PageUp = previous scene, M = menu, H = hide panel.
    /// "controls" is plain text: one line per row, items split by " · ", "Key: action" items are drawn as key + action.
    /// </summary>
    public class DemoInfo : MonoBehaviour
    {
        public string title = "Demo";
        [TextArea(3, 12)] public string description = "";
        [TextArea(2, 8)] public string controls = "";
        public bool showPanel = true;

        private Vector2 scroll;
        private List<KeyValuePair<string, string>> parsedControls;
        private string parsedFrom;

        private const float PanelWidth = 400f;
        private const float Margin = 14f;
        private const float NavHeight = 48f;

        // Navigation keys are already on the navigation bar
        private static readonly string[] navigationKeys = { "N / B", "M", "H" };

        /// <summary>Space a bottom-left panel (e.g. the variant switcher) takes; the info panel stays above it.</summary>
        public static float BottomLeftReserved;

        private void OnDisable()
        {
            BottomLeftReserved = 0f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H)) showPanel = !showPanel;
            if (Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.PageDown)) LoadRelative(+1);
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.PageUp)) LoadRelative(-1);
            if (Input.GetKeyDown(KeyCode.M)) LoadMenu();
        }

        public static void LoadMenu()
        {
            if (SceneManager.sceneCountInBuildSettings > 0) SceneManager.LoadScene(0);
        }

        public static void LoadRelative(int direction)
        {
            int count = SceneManager.sceneCountInBuildSettings;
            int current = SceneManager.GetActiveScene().buildIndex;
            if (count <= 1 || current < 0) return;
            int next = current + direction;
            // Index 0 is the menu: wrap around the demo scenes only.
            if (next < 1) next = count - 1;
            if (next >= count) next = 1;
            SceneManager.LoadScene(next);
        }

        private void OnGUI()
        {
            Vector2 screen = DemoUI.BeginScaled();
            DrawNavigation(screen);

            if (!showPanel)
            {
                if (GUI.Button(new Rect(Margin, Margin, 120, 32), "Info  <color=" + DemoUI.MutedHex + ">H</color>", DemoUI.ButtonStyle))
                    showPanel = true;
                return;
            }

            float width = Mathf.Min(PanelWidth, screen.x - Margin * 2f);
            float maxHeight = screen.y - Margin * 2f - BottomLeftReserved;
            float inner = width - DemoUI.PanelStyle.padding.horizontal;
            float height = Mathf.Min(maxHeight, DemoUI.PanelStyle.padding.vertical + ContentHeight(inner));

            GUILayout.BeginArea(new Rect(Margin, Margin, width, height), DemoUI.PanelStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label(title, new GUIStyle(DemoUI.H2) { wordWrap = true }, GUILayout.Width(inner - 34));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(new GUIContent("–", "Hide (H)"), DemoUI.ButtonStyle, GUILayout.Width(28), GUILayout.Height(26)))
                showPanel = false;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUIStyle.none);
            if (!string.IsNullOrEmpty(description))
                GUILayout.Label(description, DemoUI.Body);
            DrawControls(inner);
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private float ContentHeight(float inner)
        {
            var titleStyle = new GUIStyle(DemoUI.H2) { wordWrap = true };
            float h = Mathf.Max(26f, titleStyle.CalcHeight(new GUIContent(title), inner - 34)) + 8f;
            if (!string.IsNullOrEmpty(description)) h += DemoUI.Body.CalcHeight(new GUIContent(description), inner);
            ParseControls();
            if (parsedControls.Count > 0) h += 36f;
            foreach (var c in parsedControls) h += RowHeight(c, inner);
            return h + 6f;
        }

        private static float KeyWidth(string key)
        {
            return key.Length > 0 ? DemoUI.KeyStyle.CalcSize(new GUIContent(key)).x + DemoUI.KeyStyle.margin.right : 0f;
        }

        private static GUIStyle ActionStyle => new GUIStyle(DemoUI.Body) { padding = new RectOffset(0, 0, 4, 0) };

        private static float RowHeight(KeyValuePair<string, string> c, float inner)
        {
            return Mathf.Max(24f, ActionStyle.CalcHeight(new GUIContent(c.Value), inner - KeyWidth(c.Key))) + 4f;
        }

        private void ParseControls()
        {
            if (parsedControls != null && parsedFrom == controls) return;
            parsedFrom = controls;
            parsedControls = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrEmpty(controls)) return;
            foreach (string line in controls.Split('\n'))
            foreach (string raw in line.Split('·'))
            {
                string item = raw.Trim();
                if (item.Length == 0) continue;
                int colon = item.IndexOf(':');
                string key = colon > 0 ? item.Substring(0, colon).Trim() : "";
                string action = colon > 0 ? item.Substring(colon + 1).Trim() : item;
                if (System.Array.IndexOf(navigationKeys, key) >= 0) continue;
                parsedControls.Add(new KeyValuePair<string, string>(key, action));
            }
        }

        private void DrawControls(float inner)
        {
            ParseControls();
            if (parsedControls.Count == 0) return;
            GUILayout.Space(14);
            GUILayout.Label("CONTROLS", DemoUI.Caption);
            GUILayout.Space(6);
            foreach (var c in parsedControls)
            {
                GUILayout.BeginHorizontal(GUILayout.Height(RowHeight(c, inner)));
                if (c.Key.Length > 0) GUILayout.Label(c.Key, DemoUI.KeyStyle, GUILayout.ExpandWidth(false));
                GUILayout.Label(c.Value, ActionStyle, GUILayout.Width(inner - KeyWidth(c.Key) - 2f));
                GUILayout.EndHorizontal();
            }
        }

        private void DrawNavigation(Vector2 screen)
        {
            int count = SceneManager.sceneCountInBuildSettings;
            int current = SceneManager.GetActiveScene().buildIndex;
            string position = current > 0 && count > 1 ? current + " / " + (count - 1) : "";

            const float buttonW = 92f, menuW = 86f, labelW = 62f, pad = 7f;
            float width = buttonW * 2 + menuW + labelW + pad * 2 + 8f;
            Rect bar = new Rect(screen.x - width - Margin, screen.y - NavHeight - Margin, width, NavHeight);
            GUI.Box(bar, GUIContent.none, DemoUI.PanelStyle);

            float x = bar.x + pad, y = bar.y + pad, h = NavHeight - pad * 2;
            string m = "<color=" + DemoUI.MutedHex + ">";
            if (GUI.Button(new Rect(x, y, buttonW, h), "‹  Prev " + m + "B</color>", DemoUI.ButtonStyle)) LoadRelative(-1);
            x += buttonW + 4f;
            GUI.Label(new Rect(x, y, labelW, h), position, new GUIStyle(DemoUI.Small) { alignment = TextAnchor.MiddleCenter });
            x += labelW + 4f;
            if (GUI.Button(new Rect(x, y, buttonW, h), "Next " + m + "N</color>  ›", DemoUI.ButtonStyle)) LoadRelative(+1);
            x += buttonW + 4f;
            if (GUI.Button(new Rect(x, y, menuW - 4f, h), "Menu " + m + "M</color>", DemoUI.ButtonStyle)) LoadMenu();
        }
    }
}
