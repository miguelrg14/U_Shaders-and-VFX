using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderStudy
{
    /// <summary>
    /// Main menu: lists every scene in the Build Settings (except itself) as a button.
    /// </summary>
    public class DemoMenu : MonoBehaviour
    {
        public string title = "Shaders & VFX study";
        [TextArea(2, 6)] public string subtitle = "";
        public int columns = 3;

        private Vector2 scroll;
        private string[] sceneNames;

        private void Awake()
        {
            int count = SceneManager.sceneCountInBuildSettings;
            sceneNames = new string[count];
            for (int i = 0; i < count; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string sceneName = Path.GetFileNameWithoutExtension(path);
                sceneNames[i] = sceneName.Replace('_', ' ').Replace('-', ' ');
#if UNITY_WEBGL
                if (IsDesktopOnly(sceneName))
                    sceneNames[i] += "  (desktop only)";
#endif
            }
        }

        // WebGL has no geometry/tessellation shaders (45-48) and no compute shaders or
        // structured buffers (53-58, 60, 61): these demos only work in the desktop build.
        private static readonly string[] desktopOnly = { "45_", "46_", "47_", "48_", "53_", "54_", "55_", "56_", "57_", "58_", "60_", "61_" };

        private static bool IsDesktopOnly(string sceneName)
        {
            foreach (string prefix in desktopOnly)
                if (sceneName.StartsWith(prefix)) return true;
            return false;
        }

        private void OnGUI()
        {
            if (sceneNames == null) return;
            float scale = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            var subStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, alignment = TextAnchor.MiddleLeft };

            GUILayout.BeginArea(new Rect(40, 20, w - 80, h - 40));
            GUILayout.Label(title, titleStyle, GUILayout.Height(44));
            if (!string.IsNullOrEmpty(subtitle)) GUILayout.Label(subtitle, subStyle);
            GUILayout.Space(10);

            scroll = GUILayout.BeginScrollView(scroll);
            int col = 0;
            GUILayout.BeginHorizontal();
            for (int i = 1; i < sceneNames.Length; i++)
            {
                if (GUILayout.Button(sceneNames[i], buttonStyle, GUILayout.Height(34), GUILayout.Width((w - 120) / columns)))
                {
                    SceneManager.LoadScene(i);
                }
                col++;
                if (col >= columns)
                {
                    col = 0;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
