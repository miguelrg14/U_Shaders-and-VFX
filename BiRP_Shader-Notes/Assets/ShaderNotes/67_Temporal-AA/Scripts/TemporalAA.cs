using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Temporal antialiasing: the camera moves by less than a pixel every frame, and each frame is mixed with all the ones
    /// before, looked up where every surface was. Old colours that no longer fit are pulled back to what is around.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TemporalAA : MonoBehaviour
    {
        public Shader shader;
        [Tooltip("Without it, only the lens is drawn: the picture as it comes.")]
        public bool accumulate = true;
        [Range(0f, 0.98f)] public float keep = 0.92f;
        [Tooltip("Pulls old colours towards what is around the pixel now.")]
        public bool clampHistory = true;
        [Tooltip("Looks for the past where the surface was, not where the pixel is.")]
        public bool reproject = true;
        public bool showMotion;
        [Tooltip("Centre of the lens and of what it magnifies, from 0 to 1.")]
        public Vector4 lens = new Vector4(0.5f, 0.2f, 0.5f, 0.6f);

        private const int Offsets = 8;
        private Material material;
        private Camera cam;
        private RenderTexture history;
        private int frame;
        private bool first = true;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
            first = true;
        }

        private void OnDisable()
        {
            cam.ResetProjectionMatrix();
            Forget();
        }

        private void OnDestroy()
        {
            if (material != null) DestroyImmediate(material);
        }

        private void Forget()
        {
            if (history == null) return;
            history.Release();
            DestroyImmediate(history);
            history = null;
        }

        /// <summary> The same number read backwards after the point: 1, 2, 3, 4 give 1/2, 1/4, 3/4, 1/8 (Halton) </summary>
        private static float Halton(int i, int b)
        {
            float f = 1f, r = 0f;
            for (; i > 0; i /= b)
            {
                f /= b;
                r += f * (i % b);
            }
            return r;
        }

        private void OnPreCull()
        {
            cam.ResetProjectionMatrix();
            if (!accumulate) return;
            frame = frame % Offsets + 1;
            Matrix4x4 p = cam.projectionMatrix;
            cam.nonJitteredProjectionMatrix = p;
            p.m02 += (Halton(frame, 2) - 0.5f) * 2f / cam.pixelWidth;
            p.m12 += (Halton(frame, 3) - 0.5f) * 2f / cam.pixelHeight;
            cam.projectionMatrix = p;
        }

        private void OnPostRender()
        {
            cam.ResetProjectionMatrix();
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (shader == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetVector("_Lens", lens);
            material.SetFloat("_ShowMotion", showMotion ? 1f : 0f);
            if (!accumulate) { Graphics.Blit(source, destination, material, 1); return; }

            if (history != null && (history.width != source.width || history.height != source.height)) Forget();
            if (history == null)
            {
                history = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGBHalf) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                first = true;
            }
            material.SetTexture("_History", history);
            material.SetFloat("_Keep", keep);
            material.SetFloat("_Clamp", clampHistory ? 1f : 0f);
            material.SetFloat("_Reproject", reproject ? 1f : 0f);
            material.SetFloat("_First", first ? 1f : 0f);
            RenderTexture now = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGBHalf);
            Graphics.Blit(source, now, material, 0);
            Graphics.Blit(now, history);
            Graphics.Blit(now, destination, material, 1);
            RenderTexture.ReleaseTemporary(now);
            first = false;
        }
    }
}
