using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Bakes what the surfaces look up (the room blurred for each roughness, the light on matt surfaces and how much is
    /// sent back in all) and says which part of the sum is shown.
    /// </summary>
    [ExecuteAlways]
    public class PhysicallyBased : MonoBehaviour
    {
        public enum View { Full, LightsOnly, ReflectionsOnly, Fresnel, BlinnPhong, Furnace }

        public Shader bake;
        public View view = View.Full;
        [Tooltip("Gives back the light lost between the tiny mirrors of a rough surface.")]
        public bool repay = true;

        private const int Size = 128, Levels = 6;
        private static RenderTexture room, matt, sum;

        private void OnEnable()
        {
            if (room == null || !room.IsCreated()) Bake();
            Show();
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled) Show();
        }

        private void Update()
        {
            // The graphics device can lose them, for example when a browser tab sleeps
            if (room != null && room.IsCreated() && sum.IsCreated()) return;
            Bake();
            Show();
        }

        private void Show()
        {
            Shader.SetGlobalFloat("_PbrView", (float)view);
            Shader.SetGlobalFloat("_PbrRepay", repay ? 1f : 0f);
            Shader.SetGlobalFloat("_PbrLevels", Levels - 1);
            Shader.SetGlobalTexture("_PbrRoom", room);
            Shader.SetGlobalTexture("_PbrMatt", matt);
            Shader.SetGlobalTexture("_PbrSum", sum);
        }

        private static RenderTexture Cube(int size, bool mips)
        {
            var t = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                dimension = TextureDimension.Cube, useMipMap = mips, autoGenerateMips = false,
                filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
            };
            t.Create();
            return t;
        }

        private void Bake()
        {
            if (bake == null) return;
            if (room != null) { DestroyImmediate(room); DestroyImmediate(matt); DestroyImmediate(sum); }
            var material = new Material(bake) { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture before = RenderTexture.active;
            room = Cube(Size, true);
            matt = Cube(32, false);
            sum = new RenderTexture(64, 64, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            sum.Create();
            for (int face = 0; face < 6; face++)
            {
                for (int level = 0; level < Levels; level++) Draw(material, room, level, face, 0, level / (Levels - 1f));
                Draw(material, matt, 0, face, 1, 0f);
            }
            Graphics.SetRenderTarget(sum);
            Quad(material, 2);
            RenderTexture.active = before;
            DestroyImmediate(material);
        }

        private static void Draw(Material material, RenderTexture target, int level, int face, int pass, float roughness)
        {
            Graphics.SetRenderTarget(target, level, (CubemapFace)face);
            material.SetVector("_Face", new Vector4(face, roughness));
            Quad(material, pass);
        }

        private static void Quad(Material material, int pass)
        {
            material.SetPass(pass);
            GL.Begin(GL.QUADS);
            GL.TexCoord2(0, 0); GL.Vertex3(0, 0, 0);
            GL.TexCoord2(1, 0); GL.Vertex3(1, 0, 0);
            GL.TexCoord2(1, 1); GL.Vertex3(1, 1, 0);
            GL.TexCoord2(0, 1); GL.Vertex3(0, 1, 0);
            GL.End();
        }
    }
}
