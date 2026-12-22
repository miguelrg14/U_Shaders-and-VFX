using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Screen-space ambient occlusion: how much of the hemisphere over each pixel is blocked by what the depth texture shows.
    /// Raw occlusion, two bilateral blur passes that stop at depth edges, and a multiply over the picture.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class AmbientOcclusion : MonoBehaviour
    {
        public enum View { Combined, OcclusionOnly, Raw }

        public Shader shader;
        public View view = View.Combined;
        [Range(0.05f, 3f)] public float radius = 0.7f;
        [Range(0f, 4f)] public float intensity = 1.6f;
        [Range(0f, 0.2f)] public float bias = 0.03f;
        [Tooltip("Half the pixels in each direction: a quarter of the work, hidden by the blur.")]
        public bool halfResolution = true;

        private Material material;
        private Camera cam;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
        }

        private void OnDestroy()
        {
            if (material != null) DestroyImmediate(material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (shader == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            Matrix4x4 p = cam.projectionMatrix;
            material.SetVector("_Unproject", new Vector4(1f / p.m00, 1f / p.m11, p.m00, p.m11));
            material.SetFloat("_Radius", radius);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_Bias", bias);
            material.SetFloat("_OnlyOcclusion", view == View.Combined ? 0f : 1f);

            int shrink = halfResolution ? 2 : 1, w = source.width / shrink, h = source.height / shrink;
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(source, a, material, 0);
            if (view != View.Raw)
            {
                RenderTexture b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                material.SetVector("_Direction", new Vector4(1f / w, 0f));
                Graphics.Blit(a, b, material, 1);
                material.SetVector("_Direction", new Vector4(0f, 1f / h));
                Graphics.Blit(b, a, material, 1);
                RenderTexture.ReleaseTemporary(b);
            }
            material.SetTexture("_Occlusion", a);
            Graphics.Blit(source, destination, material, 2);
            RenderTexture.ReleaseTemporary(a);
        }
    }
}
