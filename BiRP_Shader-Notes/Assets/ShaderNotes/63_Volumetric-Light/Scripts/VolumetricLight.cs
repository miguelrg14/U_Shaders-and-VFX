using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Shafts of sunlight in dusty air. An orthographic camera placed at the sun draws how far its light gets, and for each
    /// pixel a ray is walked from the eye to the scene adding light wherever the sun reaches. Walked at half size with a
    /// jittered start, blurred without crossing depth edges, and added to the picture.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class VolumetricLight : MonoBehaviour
    {
        public enum View { Combined, ShaftsOnly }

        public Shader shader, depthShader;
        public Light sun;
        public View view = View.Combined;
        [Range(4, 64)] public int steps = 32;
        [Tooltip("Starts each pixel's ray at a different point, which turns bands into noise that the blur removes.")]
        public bool jitter = true;
        public bool blur = true;
        [Range(0f, 0.3f)] public float density = 0.09f;
        [Range(-0.9f, 0.9f)] public float forwardScatter = 0.55f;
        [Range(0f, 1f)] public float dust = 0.7f;
        [Range(0f, 8f)] public float strength = 7f;
        [Tooltip("The ray stops here, so that open windows do not add up light for ever.")]
        public float farthest = 18f;
        [Header("What the sun's map covers")]
        public Vector3 centre = new Vector3(0f, 2f, 0f);
        public float size = 12f, reach = 40f;
        public int resolution = 1024;

        private Material material;
        private Camera cam, eye;
        private RenderTexture map;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.depthTextureMode |= DepthTextureMode.Depth;
        }

        private void OnDisable()
        {
            if (eye != null) DestroyImmediate(eye.gameObject);
            if (map != null) { map.Release(); DestroyImmediate(map); }
            if (material != null) DestroyImmediate(material);
        }

        private void LateUpdate()
        {
            DrawSunMap();
        }

        /// <summary>Distance from the sun to the first thing its light meets, as a share of the reach.</summary>
        public void DrawSunMap()
        {
            if (sun == null || depthShader == null) return;
            if (eye == null)
            {
                eye = new GameObject("Sun map") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
                eye.enabled = false;
                eye.orthographic = true;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = Color.white;
                eye.allowMSAA = eye.allowHDR = false;
                eye.renderingPath = RenderingPath.Forward;
            }
            if (map == null)
            {
                bool full = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat);
                map = new RenderTexture(resolution, resolution, 24, full ? RenderTextureFormat.RFloat : RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
            }
            Vector3 way = sun.transform.forward;
            eye.transform.SetPositionAndRotation(centre - way * reach * 0.5f, sun.transform.rotation);
            eye.orthographicSize = size;
            eye.nearClipPlane = 0.01f;
            eye.farClipPlane = reach;
            eye.targetTexture = map;
            eye.RenderWithShader(depthShader, "RenderType");
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (shader == null || sun == null || map == null) { Graphics.Blit(source, destination); return; }
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            Matrix4x4 p = cam.projectionMatrix;
            material.SetVector("_Unproject", new Vector4(1f / p.m00, 1f / p.m11));
            material.SetMatrix("_EyeToWorld", Matrix4x4.TRS(cam.transform.position, cam.transform.rotation, Vector3.one));
            material.SetMatrix("_WorldToSun", Matrix4x4.TRS(eye.transform.position, eye.transform.rotation, Vector3.one).inverse);
            material.SetVector("_SunMapSize", new Vector4(size, reach, farthest));
            material.SetVector("_SunWay", sun.transform.forward);
            material.SetColor("_SunColor", sun.color * sun.intensity * strength);
            material.SetTexture("_SunMap", map);
            material.SetInt("_Steps", steps);
            material.SetFloat("_Jitter", jitter ? 1f : 0f);
            material.SetFloat("_Density", density);
            material.SetFloat("_Scatter", forwardScatter);
            material.SetFloat("_Dust", dust);
            material.SetFloat("_Only", view == View.ShaftsOnly ? 1f : 0f);

            int w = source.width / 2, h = source.height / 2;
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
            Graphics.Blit(source, a, material, 0);
            if (blur)
            {
                RenderTexture b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                material.SetVector("_Direction", new Vector4(1f / w, 0f));
                Graphics.Blit(a, b, material, 1);
                material.SetVector("_Direction", new Vector4(0f, 1f / h));
                Graphics.Blit(b, a, material, 1);
                RenderTexture.ReleaseTemporary(b);
            }
            material.SetTexture("_Shafts", a);
            Graphics.Blit(source, destination, material, 2);
            RenderTexture.ReleaseTemporary(a);
        }
    }
}
