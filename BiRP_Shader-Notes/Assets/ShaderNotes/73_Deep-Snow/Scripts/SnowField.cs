using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// The height field of the snow in two half float textures that take turns. Each step looks from below at whatever
    /// moves, presses the snow down to it, walks the snow pushed out to the rim and lets steep walls slide
    /// </summary>
    public class SnowField
    {
        public const float Half = 6, Rest = 52, Hold = 76;
        const int SpreadSteps = 4, SlideSteps = 5;

        public int size { get; private set; }
        RenderTexture now, next, under;
        readonly Material sim, look;
        readonly CommandBuffer below = new CommandBuffer { name = "Snow from below" };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public float Texel => Half * 2 / size;
        public RenderTexture State => now;

        public SnowField(Shader simShader, Material things, int size)
        {
            this.size = size;
            sim = new Material(simShader) { hideFlags = HideFlags.HideAndDontSave };
            look = things;
            now = Make(FilterMode.Bilinear, 0); next = Make(FilterMode.Bilinear, 0);
            under = Make(FilterMode.Point, 24);
            Clear();
        }

        RenderTexture Make(FilterMode filter, int depth) => new RenderTexture(size, size, depth, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

        public void Release()
        {
            foreach (var t in new[] { now, next, under }) { t.Release(); Object.DestroyImmediate(t); }
            Object.DestroyImmediate(sim);
            below.Release();
        }

        /// <summary> The same snow in textures of another size </summary>
        public void Resize(int to)
        {
            if (to == size) return;
            size = to;
            var old = now;
            var before = RenderTexture.active;
            now = Make(FilterMode.Bilinear, 0); now.Create();
            Graphics.Blit(old, now);
            RenderTexture.active = before;
            foreach (var t in new[] { old, next, under }) { t.Release(); Object.DestroyImmediate(t); }
            next = Make(FilterMode.Bilinear, 0); under = Make(FilterMode.Point, 24);
            next.Create();
            Publish();
        }

        public bool Lost => !now.IsCreated();

        public void Clear()
        {
            var before = RenderTexture.active;
            foreach (var t in new[] { now, next }) { t.Create(); RenderTexture.active = t; GL.Clear(false, true, Color.clear); }
            RenderTexture.active = before;
            Publish();
        }

        void Publish()
        {
            Shader.SetGlobalTexture("_SnowState", now);
            Shader.SetGlobalVector("_SnowField", new Vector4(Half, Half * 2, 1f / size, Texel));
        }

        void Pass(int pass)
        {
            Graphics.Blit(now, next, sim, pass);
            (now, next) = (next, now);
        }

        /// <summary> What is in the way, seen from under the ground: the depth test keeps the lowest point </summary>
        public void Look(Mesh[] meshes, Matrix4x4[] places, bool[] keeps, int skinned = -1)
        {
            var view = new Matrix4x4(new Vector4(1, 0, 0, 0), new Vector4(0, 0, -1, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, -2, 1));
            below.Clear();
            below.SetRenderTarget(under);
            below.ClearRenderTarget(true, true, new Color(10, 0, 0, 0));
            below.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-Half, Half, -Half, Half, 0.1f, 12));
            int passIndex = look.FindPass("SnowUnder");
            if (passIndex < 0) passIndex = 2;
            for (int i = 0; i < meshes.Length; i++)
            {
                block.SetFloat("_Taker", keeps[i] ? 1 : 0);
                block.SetFloat("_Skinned", i == skinned ? 1 : 0);
                below.DrawMesh(meshes[i], places[i], look, 0, passIndex, block);
            }
            Graphics.ExecuteCommandBuffer(below);
        }

        public void Step(float push, bool slide)
        {
            sim.SetTexture("_Under", under);
            sim.SetFloat("_Texel", Texel);
            sim.SetFloat("_Clod", Clods);
            sim.SetFloat("_Push", push);
            sim.SetFloat("_Rest", Mathf.Tan(RestAngle * Mathf.Deg2Rad));
            sim.SetFloat("_Hold", Mathf.Tan(Hold * Mathf.Deg2Rad));
            Pass(0);
            float scale = size / 1024f;
            for (int i = 0; i < SpreadSteps; i++)
            {
                sim.SetFloat("_Reach", Mathf.Max(1, (SpreadSteps - i) * 2.2f * scale));
                Pass(1);
            }
            if (slide) for (int i = 0; i < SlideSteps; i++) Pass(2);
            Publish();
        }

        public float RestAngle = Rest;
        /// <summary> How unevenly snow holds: the slope that stands is multiplied by 1 ± half of this </summary>
        public float Clods = 0.9f;

        public void Fill(float metres)
        {
            sim.SetFloat("_Fill", metres);
            Pass(3);
            Publish();
        }

        /// <summary> Reads the whole field back, for the checks </summary>
        public Color[] Read()
        {
            var t = new Texture2D(size, size, TextureFormat.RGBAFloat, false, true);
            var before = RenderTexture.active;
            RenderTexture.active = now;
            t.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = before;
            var p = t.GetPixels();
            Object.DestroyImmediate(t);
            return p;
        }
    }
}
