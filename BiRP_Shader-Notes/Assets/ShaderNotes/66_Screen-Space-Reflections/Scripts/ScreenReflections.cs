using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Screen-space reflections: the reflected ray of each pixel of the ground is walked through the depth texture until
    /// it goes behind something, and that pixel of the picture is what it reflects.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class ScreenReflections : MonoBehaviour
    {
        public enum View { Combined, ReflectionOnly, StepsTaken }

        public Shader shader;
        public View view = View.Combined;
        [Range(4, 64)] public int steps = 48;
        [Range(1f, 60f)] public float reach = 32f;
        [Tooltip("How deep things are taken to be: the depth texture only knows their front.")]
        [Range(0.02f, 3f)] public float thickness = 0.35f;
        [Tooltip("Halves the last step until it lands on the surface.")]
        public bool refine = true;
        [Tooltip("Lets go of a reflection before it reaches the edge of the picture.")]
        public bool fadeEdges = true;
        public bool blur = true;
        [Range(0f, 1f)] public float rain = 1f;

        private Material material;
        private Camera cam;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth;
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
            material.SetMatrix("_ToWorld", cam.cameraToWorldMatrix);
            material.SetMatrix("_ToView", cam.worldToCameraMatrix);
            material.SetFloat("_Steps", steps);
            material.SetFloat("_Reach", reach);
            material.SetFloat("_Thickness", thickness);
            material.SetFloat("_Refine", refine ? 1f : 0f);
            material.SetFloat("_Fade", fadeEdges ? 1f : 0f);
            material.SetFloat("_Rain", rain);
            material.SetFloat("_Show", (float)view);

            int w = source.width, h = source.height;
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
            Graphics.Blit(source, a, material, 0);
            if (blur && view != View.StepsTaken)
            {
                RenderTexture b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                material.SetVector("_Direction", new Vector4(1f / w, 0f));
                Graphics.Blit(a, b, material, 1);
                material.SetVector("_Direction", new Vector4(0f, 1f / h));
                Graphics.Blit(b, a, material, 1);
                RenderTexture.ReleaseTemporary(b);
            }
            material.SetTexture("_Reflection", a);
            Graphics.Blit(source, destination, material, 2);
            RenderTexture.ReleaseTemporary(a);
        }
    }
}
