using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Turns the picture into brush strokes with a Kuwahara filter: each pixel looks at sectors of its surroundings and takes
    /// the colour of the calmest one, so areas go flat and edges stay sharp. The anisotropic version first finds which way
    /// the edges run and stretches the brush along them.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class PainterlyFilter : MonoBehaviour
    {
        public enum Mode { Squares, Strokes, Directions }

        public Shader shader;
        public Mode mode = Mode.Strokes;
        [Tooltip("Size of the brush in pixels of a picture 1080 pixels high.")]
        [Range(2f, 20f)] public float radius = 9f;
        [Range(0f, 1f)] public float stretch = 1f;
        [Range(1f, 18f)] public float sharpness = 8f;
        [Range(0f, 1f)] public float canvas = 0f;

        private Material material;

        private void OnDestroy()
        {
            if (material != null) DestroyImmediate(material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (shader == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            // At most 720 rows, 540 on the web: the brush hides the difference, and the cost stops growing with the screen
            int h = Mathf.Min(source.height, Application.platform == RuntimePlatform.WebGLPlayer ? 540 : 720), w = Mathf.RoundToInt(source.width * (h / (float)source.height));
            material.SetFloat("_Radius", radius * h / 1080f);
            material.SetFloat("_Stretch", stretch);
            material.SetFloat("_Sharpness", sharpness);
            material.SetFloat("_Canvas", canvas);
            material.SetVector("_Texel", new Vector4(1f / w, 1f / h, w, h));

            RenderTexture small = RenderTexture.GetTemporary(w, h, 0, source.format);
            RenderTexture painted = RenderTexture.GetTemporary(w, h, 0, source.format);
            Graphics.Blit(source, small);
            if (mode == Mode.Squares) Graphics.Blit(small, painted, material, 0);
            else
            {
                RenderTexture a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                RenderTexture b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(small, a, material, 1);
                material.SetVector("_Direction", new Vector4(1f / w, 0f));
                Graphics.Blit(a, b, material, 2);
                material.SetVector("_Direction", new Vector4(0f, 1f / h));
                Graphics.Blit(b, a, material, 2);
                material.SetTexture("_Tensor", a);
                Graphics.Blit(small, painted, material, mode == Mode.Strokes ? 3 : 5);
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
            Graphics.Blit(painted, destination, material, 4);
            RenderTexture.ReleaseTemporary(small);
            RenderTexture.ReleaseTemporary(painted);
        }
    }
}
