using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// A sea by its spectrum: each frame every wave is put where it is, a Fourier transform adds them all on the graphics
    /// card, and a mesh of rings around the camera takes the result.
    /// </summary>
    public class Ocean : MonoBehaviour
    {
        public enum View { Full, Height, Squeeze, OneLayer, FoamOff, Flat }

        public Shader waves;
        public Material surface;
        public Texture2D noise;
        public View view = View.Full;
        [Tooltip("Side of the patch that repeats, in metres.")] public float side = 130f;
        [Tooltip("Metres per second, ten metres above the water.")] public float wind = 10f;
        public float windAngle = 35f;
        [Range(0f, 1.5f), Tooltip("Points move sideways towards the crests. 0: round waves.")] public float sharp = 1f;
        [Tooltip("Foam appears where the surface keeps less than this of its area.")] public float foamFrom = 0.8f;
        public float foamSeconds = 5f;
        public Light sun;

        private const int Size = 256;
        private RenderTexture start, a, b, shift, slope, slopeBefore;
        private Material material;
        private Mesh rings;

        public RenderTexture Shift => shift;

        private RenderTexture Make(RenderTextureFormat format, bool smooth)
        {
            var t = new RenderTexture(Size, Size, 0, format, RenderTextureReadWrite.Linear)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = smooth ? FilterMode.Trilinear : FilterMode.Point,
                useMipMap = smooth, autoGenerateMips = false, anisoLevel = smooth ? 8 : 0, hideFlags = HideFlags.HideAndDontSave
            };
            t.Create();
            return t;
        }

        private void OnEnable()
        {
            material = new Material(waves) { hideFlags = HideFlags.HideAndDontSave };
            start = Make(RenderTextureFormat.ARGBFloat, false);
            a = Make(RenderTextureFormat.ARGBFloat, false);
            b = Make(RenderTextureFormat.ARGBFloat, false);
            shift = Make(RenderTextureFormat.ARGBHalf, true);
            slope = Make(RenderTextureFormat.ARGBHalf, true);
            slopeBefore = Make(RenderTextureFormat.ARGBHalf, true);
            Graphics.SetRenderTarget(slopeBefore);
            GL.Clear(false, true, Color.clear);
            Graphics.SetRenderTarget(null);
            rings = Rings();
            Begin();
        }

        private void OnDisable()
        {
            foreach (var t in new[] { start, a, b, shift, slope, slopeBefore }) if (t != null) DestroyImmediate(t);
            DestroyImmediate(material);
            DestroyImmediate(rings);
        }

        private void Begin()
        {
            material.SetVector("_Sea", new Vector4(side, wind, windAngle * Mathf.Deg2Rad, 0f));
            Draw(null, start, 0);
        }

        private void Draw(RenderTexture from, RenderTexture to, int pass)
        {
            if (from != null) material.SetTexture("_Source", from);
            Graphics.SetRenderTarget(to);
            material.SetPass(pass);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0, 0); GL.Vertex3(0, 0, 0);
            GL.TexCoord2(1, 0); GL.Vertex3(1, 0, 0);
            GL.TexCoord2(1, 1); GL.Vertex3(1, 1, 0);
            GL.TexCoord2(0, 1); GL.Vertex3(0, 1, 0);
            GL.End();
        }

        private void Update()
        {
            if (!start.IsCreated()) { OnDisable(); OnEnable(); }
            Work(Time.time + 40f, Time.deltaTime);
            Shader.SetGlobalTexture("_OceanShift", shift);
            Shader.SetGlobalTexture("_OceanSlope", slope);
            Shader.SetGlobalTexture("_OceanNoise", noise);
            Shader.SetGlobalFloat("_OceanSide", side);
            Shader.SetGlobalFloat("_OceanView", (float)view);
            Shader.SetGlobalFloat("_OceanFoam", view == View.FoamOff ? 0f : 1f);
            Shader.SetGlobalVector("_OceanSun", -sun.transform.forward);
            Shader.SetGlobalVector("_OceanSunColor", (Vector4)(sun.color.linear * sun.intensity));
            Graphics.DrawMesh(rings, Matrix4x4.identity, surface, 0);
        }

        /// <summary> Everything for one moment: 16 steps of the transform for 65,536 waves </summary>
        public void Work(float time, float passed)
        {
            RenderTexture before = RenderTexture.active;
            material.SetVector("_Sea", new Vector4(side, wind, windAngle * Mathf.Deg2Rad, time));
            material.SetVector("_Crest", new Vector4(sharp, foamFrom, foamSeconds, passed));
            material.SetTexture("_Start", start);
            Draw(null, a, 1);
            for (int along = 1; along >= 0; along--)
                for (int size = 2; size <= Size; size *= 2)
                {
                    material.SetVector("_Pass", new Vector4(size, along));
                    Draw(a, b, 2);
                    (a, b) = (b, a);
                }
            Draw(a, shift, 3);
            shift.GenerateMips();
            (slope, slopeBefore) = (slopeBefore, slope);
            material.SetTexture("_Before", slopeBefore);
            Draw(a, slope, 4);
            slope.GenerateMips();
            RenderTexture.active = before;
        }

        /// <summary> Height keeps the gap between rings, to choose how blurred the sea is read </summary>
        private static Mesh Rings()
        {
            const int around = 320, many = 230;
            var points = new List<Vector3>();
            var faces = new List<int>();
            float r = 0.4f;
            for (int k = 0; k < many; k++)
            {
                float gap = Mathf.Max(0.35f, r * 2f * Mathf.PI / around);
                for (int j = 0; j < around; j++)
                {
                    float t = (j + (k % 2) * 0.5f) * 2f * Mathf.PI / around;
                    points.Add(new Vector3(r * Mathf.Cos(t), gap, r * Mathf.Sin(t)));
                    if (k == 0) continue;
                    int p = points.Count - 1, q = p - around, next = j == around - 1 ? 1 - around : 1;
                    faces.Add(q); faces.Add(p); faces.Add(q + next); faces.Add(q + next); faces.Add(p); faces.Add(p + next);
                }
                r += gap * (k > many - 12 ? 4f : 1f);
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            return mesh;
        }
    }
}
