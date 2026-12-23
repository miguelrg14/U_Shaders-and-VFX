using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Works out once how light spreads under the skin, says which part is shown and carries a lamp behind the heads.
    /// </summary>
    [ExecuteAlways]
    public class SkinLight : MonoBehaviour
    {
        public enum View { Full, Diffuse, Curvature, Shine, Through }

        public Shader bake;
        public View view = View.Full;
        [Tooltip("Uses the table; without it, light stops where it touches.")]
        public bool spread = true;
        public bool through = true;
        [Tooltip("The lamp behind: colour, and how fast it goes from side to side.")]
        public Color lamp = new Color(1f, 0.86f, 0.7f);
        public float strength = 3.2f, turnsPerMinute = 5f;
        [Tooltip("A broad light from the side of the camera.")]
        public Color fill = Color.black;

        private static RenderTexture table;

        private void OnEnable() => Show();
        private void OnDisable() => GetComponent<Camera>().ResetProjectionMatrix();

        // With the info panel open, the middle of the view moves to the middle of the screen that the panels leave free:
        // right of the info panel and above the one of variants
        private void OnPreCull()
        {
            var cam = GetComponent<Camera>();
            cam.ResetProjectionMatrix();
            var info = FindFirstObjectByType<DemoInfo>();
            if (!Application.isPlaying || info == null || !info.showPanel) return;
            var shifted = cam.projectionMatrix;
            float scale = Mathf.Max(1f, Screen.height / 1000f);
            shifted[0, 2] -= info.PanelRect.xMax * scale / Screen.width;
            shifted[1, 2] -= DemoInfo.BottomLeftReserved * scale / Screen.height;
            cam.projectionMatrix = shifted;
        }
        private void OnValidate() { if (isActiveAndEnabled) Show(); }

        private void Update()
        {
            if (table == null || !table.IsCreated()) Show();
            float a = Mathf.Sin((Application.isPlaying ? Time.time : 3f) * turnsPerMinute * Mathf.PI / 30f) * 1.1f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0.22f, -Mathf.Cos(a)).normalized;
            Shader.SetGlobalVector("_SkinBack", d);
            Shader.SetGlobalVector("_SkinBackColor", (Vector4)(lamp.linear * strength));
        }

        private void Show()
        {
            if (table == null || !table.IsCreated()) Bake();
            Shader.SetGlobalTexture("_SkinTable", table);
            Shader.SetGlobalFloat("_SkinView", (float)view);
            Shader.SetGlobalFloat("_SkinLut", spread ? 1f : 0f);
            Shader.SetGlobalFloat("_SkinThrough", through ? 1f : 0f);
            Shader.SetGlobalVector("_SkinFill", (Vector4)fill.linear);
        }

        private void Bake()
        {
            if (bake == null) return;
            if (table != null) DestroyImmediate(table);
            table = new RenderTexture(128, 64, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            table.Create();
            var material = new Material(bake) { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture before = RenderTexture.active;
            Graphics.SetRenderTarget(table);
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0, 0); GL.Vertex3(0, 0, 0);
            GL.TexCoord2(1, 0); GL.Vertex3(1, 0, 0);
            GL.TexCoord2(1, 1); GL.Vertex3(1, 1, 0);
            GL.TexCoord2(0, 1); GL.Vertex3(0, 1, 0);
            GL.End();
            RenderTexture.active = before;
            DestroyImmediate(material);
        }
    }
}
