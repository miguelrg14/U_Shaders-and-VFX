using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Draws the island in a small picture and enlarges it by a whole number. The camera looks flat (orthographic) and
    /// only moves by whole pixels of the small picture; what is left over moves the enlarged picture on the screen, so it
    /// glides without its pixels crawling
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class PixelStage : MonoBehaviour
    {
        public enum Motion { Drifts, Turns, Still }
        public enum Dithering { None, Bayer4, Bayer8, BlueNoise }

        public Shader thing, compose, present;

        [Header("Picture")]
        public int lines = 180;
        public bool before, smooth, stable = true, outlines = true, dusk, split, screenFilter, showLines;
        public PixelColours colours = PixelColours.Original;
        public Dithering dithering = Dithering.Bayer4;
        [Tooltip("Pictures per second of characters, water and clouds; 0 = every frame")] public int rate = 10;

        [Header("View")]
        public float yaw = 24, pitch = 31, span = 17f;
        public Vector3 target = new Vector3(0, 1.55f, -0.7f);
        public Motion motion = Motion.Drifts;
        [Range(0.05f, 0.95f)] public float splitAt = 0.5f;

        public static readonly int[] Sizes = { 180, 135, 90 };
        static readonly int[] Rates = { 8, 10, 12, 0 };
        const int ShadowSize = 1024;

        class Picture
        {
            public RenderTexture g0, g1, mirror0, mirror1, colour;
            public Vector2 rest; // part of a pixel the camera did not move
            public Vector2Int origin;
            public int width, height;
        }

        Camera cam;
        PixelWorld world;
        Material thingMat, composeMat, presentMat;
        CommandBuffer commands;
        RenderTexture shadow;
        Texture2D colourTable;
        Texture2D[] thresholds;
        readonly Picture art = new Picture(), plain = new Picture();
        readonly RenderTargetIdentifier[] both = new RenderTargetIdentifier[2];
        Vector3[] fromPicture;
        PixelColours filled = (PixelColours)(-1);
        float clock, drift;
        bool dragging;

        public PixelWorld World => world;
        public RenderTexture Art => art.colour;
        public RenderTexture Plain => plain.colour;
        public Vector2Int ArtOrigin => art.origin;
        public Vector3[] PaletteFromPicture => fromPicture;
        public int Zoom(int screenHeight) => Mathf.Max(1, Mathf.RoundToInt((float)screenHeight / lines));

        void OnEnable()
        {
            if (thing == null || compose == null || present == null) return; // added in the editor, not wired yet
            cam = GetComponent<Camera>();
            cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowMSAA = false; cam.allowHDR = false;
            thingMat = new Material(thing) { hideFlags = HideFlags.HideAndDontSave };
            composeMat = new Material(compose) { hideFlags = HideFlags.HideAndDontSave };
            presentMat = new Material(present) { hideFlags = HideFlags.HideAndDontSave };
            world = new PixelWorld();
            commands = new CommandBuffer { name = "Pixel art" };
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat) ? RenderTextureFormat.RFloat : RenderTextureFormat.ARGBHalf;
            shadow = new RenderTexture(ShadowSize, ShadowSize, 16, format, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            colourTable = new Texture2D(8, PixelPalette.Rows * PixelPalette.Moods, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            thresholds = new[] { PixelPalette.Thresholds(0), PixelPalette.Thresholds(1), PixelPalette.Thresholds(2) };
            filled = (PixelColours)(-1); fromPicture = null;
        }

        void OnDisable()
        {
            world?.Release(); world = null;
            commands?.Release(); commands = null;
            foreach (var p in new[] { art, plain }) Free(p);
            if (shadow != null) { shadow.Release(); DestroyImmediate(shadow); }
            foreach (var o in new Object[] { thingMat, composeMat, presentMat, colourTable }) DestroyImmediate(o);
            if (thresholds != null) foreach (var t in thresholds) DestroyImmediate(t);
        }

        static void Free(Picture p)
        {
            foreach (var t in new[] { p.g0, p.g1, p.mirror0, p.mirror1, p.colour })
                if (t != null) { t.Release(); DestroyImmediate(t); }
            p.g0 = p.g1 = p.mirror0 = p.mirror1 = p.colour = null;
        }

        static RenderTexture Target(int w, int h, int depth, RenderTextureFormat format) =>
            new RenderTexture(w, h, depth, format, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, hideFlags = HideFlags.HideAndDontSave };

        void Size(Picture p, int width, int height)
        {
            if (p.colour != null && p.width == width && p.height == height && p.colour.IsCreated()) return;
            Free(p);
            p.width = width; p.height = height;
            p.g0 = Target(width, height, 24, RenderTextureFormat.ARGB32);
            p.g1 = Target(width, height, 0, RenderTextureFormat.ARGBHalf);
            p.mirror0 = Target(width, height, 24, RenderTextureFormat.ARGB32);
            p.mirror1 = Target(width, height, 0, RenderTextureFormat.ARGBHalf);
            p.colour = Target(width, height, 0, RenderTextureFormat.ARGB32);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            clock += Time.deltaTime;
            if (motion == Motion.Drifts) drift += Time.deltaTime;
            if (motion == Motion.Turns && !Input.GetMouseButton(1)) yaw += Time.deltaTime * 4;
            if (Input.GetMouseButton(1))
            {
                yaw = Mathf.Repeat(yaw + MouseLook.X * 3, 360);
                pitch = Mathf.Clamp(pitch - MouseLook.Y * 2, 18, 62);
            }
            if (Input.GetMouseButton(2))
            {
                var turn = Quaternion.Euler(pitch, yaw, 0);
                target -= turn * new Vector3(MouseLook.X, MouseLook.Y, 0) * span * 0.025f;
            }
            span = Mathf.Clamp(span * Mathf.Pow(0.92f, Input.mouseScrollDelta.y), 6, 26);

            // The line between before and after is dragged with the left button, anywhere off the panels
            if (Input.GetMouseButtonDown(0) && split)
            {
                float scale = Mathf.Max(1f, Screen.height / 1000f);
                var at = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / scale;
                var info = FindFirstObjectByType<DemoInfo>();
                var variants = FindFirstObjectByType<DemoVariantSwitcher>();
                dragging = !PanelRect.Contains(at) && !(info != null && (info.PanelRect.Contains(at) || info.NavigationRect.Contains(at))) && !(variants != null && variants.PanelRect.Contains(at));
            }
            if (!Input.GetMouseButton(0)) dragging = false;
            if (dragging) splitAt = Mathf.Clamp(Input.mousePosition.x / Screen.width, 0.02f, 0.98f);
        }

        /// <summary> Where the camera looks at time of drift d </summary>
        public Vector3 LookAt(float d) => target + Quaternion.Euler(0, yaw, 0) * new Vector3(Mathf.Sin(d * 0.21f) * 1.1f, 0, 0) + Vector3.up * (Mathf.Sin(d * 0.34f) * 0.25f);

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            if (world == null) { Graphics.Blit(from, to); return; }
            Show(to, to != null ? to.width : Screen.width, to != null ? to.height : Screen.height, clock, LookAt(drift));
        }

        /// <summary> Draws the whole picture for a screen of that size. Public so that it can be measured without playing </summary>
        public void Show(RenderTexture to, int screenWidth, int screenHeight, float time, Vector3 look)
        {
            int zoom = Zoom(screenHeight);
            int width = Mathf.CeilToInt((float)screenWidth / zoom / 2) * 2 + 2, height = Mathf.CeilToInt((float)screenHeight / zoom / 2) * 2 + 2;
            float texel = span / ((float)screenHeight / zoom);
            Refill(width, height, texel, time, look);

            bool drawPlain = split || before;
            if (drawPlain) Draw(plain, width, height, texel, time, look, false);
            if (split || !before) Draw(art, width, height, texel, time, look, true);

            // The part of a pixel left over, given back in whole screen pixels
            Vector2 Rest(Picture p) => new Vector2(Mathf.Round(p.rest.x * zoom) / zoom, Mathf.Round(p.rest.y * zoom) / zoom);
            var left = before && !split ? plain : art;
            presentMat.SetTexture("_Art", left.colour);
            presentMat.SetVector("_ArtSize", new Vector4(width, height, Rest(left).x, Rest(left).y));
            presentMat.SetTexture("_Plain", drawPlain ? plain.colour : left.colour);
            presentMat.SetVector("_PlainSize", new Vector4(width, height, drawPlain ? Rest(plain).x : 0, drawPlain ? Rest(plain).y : 0));
            presentMat.SetVector("_Screen", new Vector4(screenWidth, screenHeight, zoom, split ? Mathf.Round(splitAt * screenWidth) : -1));
            presentMat.SetFloat("_Filter", screenFilter ? 1 : 0);
            Graphics.Blit(null, to, presentMat);
        }

        // The table of colours only changes with the palette. The one from the picture first looks at the picture
        void Refill(int width, int height, float texel, float time, Vector3 look)
        {
            if (colours == filled && colourTable != null) return;
            if (colours == PixelColours.FromPicture && fromPicture == null)
            {
                Draw(art, width, height, texel, time, look, true);
                fromPicture = PixelPalette.FromPicture(Count(art), 24);
            }
            PixelPalette.Fill(colourTable, colours, fromPicture);
            filled = colours;
        }

        // How many pixels ask for each material, mood and step of light, read back from the small picture
        float[] Count(Picture p)
        {
            var read = new Texture2D(p.width, p.height, TextureFormat.RGBA32, false, true);
            var before = RenderTexture.active;
            RenderTexture.active = p.g0;
            read.ReadPixels(new Rect(0, 0, p.width, p.height), 0, 0);
            RenderTexture.active = before;
            var seen = new float[(int)PixelMat.Count * PixelPalette.Moods * PixelPalette.Steps];
            foreach (var c in read.GetPixels32())
            {
                if (c.r >= (int)PixelMat.Count) continue;
                for (int mood = 0; mood < 2; mood++)
                {
                    int step = c.r == 0 ? 2 : Mathf.Clamp(Mathf.RoundToInt(c.g / 255f * 4), 0, 4);
                    seen[(c.r * PixelPalette.Moods + mood) * PixelPalette.Steps + step] += 1;
                    if (c.r != 0) seen[(c.r * PixelPalette.Moods + mood) * PixelPalette.Steps] += 0.05f; // its outline
                }
            }
            DestroyImmediate(read);
            // The sky, clouds and lamps are painted later: give them their say
            foreach (var m in new[] { PixelMat.Sky, PixelMat.Cloud })
                for (int s = 0; s < 5; s++) for (int mood = 0; mood < 2; mood++) seen[((int)m * PixelPalette.Moods + mood) * PixelPalette.Steps + s] += 300;
            return seen;
        }

        void Draw(Picture p, int width, int height, float texel, float time, Vector3 look, bool isArt)
        {
            Size(p, width, height);
            if (!shadow.IsCreated()) shadow.Create();

            var turn = Quaternion.Euler(pitch, yaw, 0);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up, forward = turn * Vector3.forward;
            bool snap = isArt && stable;
            float cx = Vector3.Dot(look, right), cy = Vector3.Dot(look, up);
            p.rest = Vector2.zero; p.origin = Vector2Int.zero;
            Vector3 middle = look;
            if (snap)
            {
                p.origin = new Vector2Int(Mathf.RoundToInt(cx / texel), Mathf.RoundToInt(cy / texel));
                p.rest = new Vector2(cx / texel - p.origin.x, cy / texel - p.origin.y);
                middle -= (right * p.rest.x + up * p.rest.y) * texel;
            }
            var eye = middle - forward * 45;
            var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, turn, Vector3.one).inverse;
            float halfW = width * texel / 2, halfH = height * texel / 2;
            var lens = Matrix4x4.Ortho(-halfW, halfW, -halfH, halfH, 1, 100);

            // Small moving things sit on the same grid as the camera, a quarter off the edges of the pixels
            Vector3 Grid(Vector3 at)
            {
                if (!snap) return at;
                float x = Vector3.Dot(at, right) / texel, y = Vector3.Dot(at, up) / texel;
                return at + (right * (Mathf.Round(x) - x) + up * (Mathf.Round(y) - y)) * texel;
            }
            float t = isArt && rate > 0 ? Mathf.Floor(time * rate + 1e-3f) / rate : time;
            world.Pose(t, Grid);

            var sun = dusk ? new Vector3(-0.75f, 0.42f, -0.3f).normalized : new Vector3(-0.55f, 0.72f, -0.42f).normalized;
            var sunX = Vector3.Cross(Vector3.up, sun).normalized;
            var sunY = Vector3.Cross(sun, sunX);
            commands.Clear();
            commands.SetGlobalVector("_PixSun", sun);
            commands.SetGlobalVector("_PixSunX", new Vector4(sunX.x, sunX.y, sunX.z, 27));
            commands.SetGlobalVector("_PixSunY", new Vector4(sunY.x, sunY.y, sunY.z, 27));
            commands.SetGlobalVector("_PixRight", right);
            commands.SetGlobalVector("_PixUp", up);
            commands.SetGlobalVector("_PixForward", forward);
            commands.SetGlobalVector("_PixEye", eye);
            commands.SetGlobalVector("_PixLow", new Vector4(width, height, yaw * Mathf.Deg2Rad, texel));
            commands.SetGlobalFloat("_PixTime", t);
            commands.SetGlobalFloat("_PixDusk", dusk ? 1 : 0);
            var lamps = new Vector4[8];
            for (int i = 0; i < world.Lamps.Count; i++) lamps[i] = world.Lamps[i];
            commands.SetGlobalVectorArray("_PixLamps", lamps);

            commands.SetRenderTarget(shadow);
            commands.ClearRenderTarget(true, true, Color.white);
            foreach (var piece in world.Pieces) if (piece.shadow) commands.DrawMesh(piece.mesh, piece.at, thingMat, 0, 1);
            commands.SetGlobalTexture("_PixShadow", shadow);
            commands.SetViewProjectionMatrices(view, lens);

            void Pass(RenderTexture g0, RenderTexture g1, bool mirrored)
            {
                both[0] = g0; both[1] = g1;
                commands.SetRenderTarget(both, g0.depthBuffer);
                // The sky is material 0, at a depth far beyond everything
                commands.ClearRenderTarget(true, false, Color.clear);
                commands.SetRenderTarget(g1); commands.ClearRenderTarget(false, true, new Color(0, 0, 1, 1000));
                commands.SetRenderTarget(g0); commands.ClearRenderTarget(false, true, Color.clear);
                commands.SetRenderTarget(both, g0.depthBuffer);
                commands.SetGlobalFloat("_PixMirror", mirrored ? 1 : 0);
                foreach (var piece in world.Pieces) if (!mirrored || piece.mirrored) commands.DrawMesh(piece.mesh, piece.at, thingMat, 0, 0);
            }
            commands.SetGlobalTexture("_PixReflect0", Texture2D.blackTexture);
            Pass(p.mirror0, p.mirror1, true);
            commands.SetGlobalTexture("_PixReflect0", p.mirror0);
            Pass(p.g0, p.g1, false);
            Graphics.ExecuteCommandBuffer(commands);

            // Halos: where each lamp falls in the small picture
            var halo = new Vector4[8];
            for (int i = 0; i < 5 && i < world.Lamps.Count; i++)
            {
                Vector3 d = (Vector3)world.Lamps[i] - middle;
                halo[i] = new Vector4(Vector3.Dot(d, right) / texel + width / 2f, Vector3.Dot(d, up) / texel + height / 2f, 0.85f / texel, 1);
            }
            composeMat.SetTexture("_G0", p.g0);
            composeMat.SetTexture("_G1", p.g1);
            composeMat.SetTexture("_Colours", colourTable);
            var pattern = thresholds[Mathf.Max(0, (int)dithering - 1)];
            composeMat.SetTexture("_Thresholds", pattern);
            composeMat.SetFloat("_DitherSize", pattern.width);
            composeMat.SetFloat("_Dither", isArt && dithering != Dithering.None ? 1 : 0);
            composeMat.SetFloat("_Smooth", !isArt || smooth ? 1 : 0);
            composeMat.SetFloat("_Lines", isArt && outlines ? 1 : 0);
            composeMat.SetFloat("_FourTones", isArt && colours == PixelColours.FourTones ? 1 : 0);
            composeMat.SetFloat("_ShowLines", showLines ? 1 : 0);
            var four = new Vector4[4];
            for (int i = 0; i < 4; i++) four[i] = PixelPalette.Hex(PixelPalette.Tones[i]);
            composeMat.SetVectorArray("_Four", four);
            composeMat.SetVector("_PixLow", new Vector4(width, height, yaw * Mathf.Deg2Rad, texel));
            composeMat.SetVector("_PixOrigin", new Vector4(((p.origin.x % 32) + 32) % 32, ((p.origin.y % 32) + 32) % 32));
            composeMat.SetVectorArray("_PixHalo", halo);
            // The sky slides with the grid too, or the part of a pixel given back would shake it
            var slide = snap ? p.origin - new Vector2Int(Mathf.RoundToInt(Vector3.Dot(target, right) / texel), Mathf.RoundToInt(Vector3.Dot(target, up) / texel)) : Vector2Int.zero;
            composeMat.SetVector("_PixSlide", new Vector4(slide.x, slide.y));
            composeMat.SetFloat("_PixTime", t);
            composeMat.SetFloat("_PixDusk", dusk ? 1 : 0);
            Graphics.Blit(null, p.colour, composeMat);
        }

        static Rect PanelRect => new Rect(Screen.width / Mathf.Max(1f, Screen.height / 1000f) - 264, 14, 250, 280);

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            var screen = DemoUI.BeginScaled();
            var info = FindFirstObjectByType<DemoInfo>();
            if (info != null && !info.showPanel) return;
            GUILayout.BeginArea(PanelRect, DemoUI.PanelStyle);
            int zoom = Zoom(Screen.height);
            GUILayout.Label($"{Mathf.CeilToInt((float)Screen.width / zoom)} × {Mathf.CeilToInt((float)Screen.height / zoom)}, each pixel × {zoom}", DemoUI.Small);
            GUILayout.Space(4);
            int size = System.Array.IndexOf(Sizes, lines);
            if (Row("Resolution", new[] { "320×180", "240×135", "160×90" }[Mathf.Max(0, size)])) lines = Sizes[(size + 1) % Sizes.Length];
            if (Row("Palette", colours == PixelColours.Original ? "32 colours" : colours == PixelColours.FromPicture ? "from picture" : colours == PixelColours.FourTones ? "4 tones" : "none")) colours = (PixelColours)(((int)colours + 1) % 4);
            if (Row("Dithering", new[] { "none", "Bayer 4×4", "Bayer 8×8", "blue noise" }[(int)dithering])) dithering = (Dithering)(((int)dithering + 1) % 4);
            if (Row("Lines", outlines ? "on" : "off")) outlines = !outlines;
            if (Row("Pictures / s", rate > 0 ? rate.ToString() : "every frame")) rate = Rates[(System.Array.IndexOf(Rates, rate) + 1) % Rates.Length];
            if (Row("Light", dusk ? "dusk" : "day")) dusk = !dusk;
            if (Row("Camera", motion.ToString().ToLowerInvariant())) motion = (Motion)(((int)motion + 1) % 3);
            if (Row("Old screen", screenFilter ? "on" : "off")) screenFilter = !screenFilter;
            GUILayout.EndArea();
            if (!split) return;
            float scale = Mathf.Max(1f, Screen.height / 1000f), x = splitAt * Screen.width / scale;
            GUI.Box(new Rect(x - 130, 14, 122, 30), "Just pixelated", DemoUI.ChipStyle);
            GUI.Box(new Rect(x + 8, 14, 90, 30), "Pixel art", DemoUI.ChipOnStyle);
        }

        static bool Row(string name, string value)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(27));
            GUILayout.Label(name, new GUIStyle(DemoUI.Small) { alignment = TextAnchor.MiddleLeft }, GUILayout.Width(84), GUILayout.Height(26));
            bool clicked = GUILayout.Button(value, DemoUI.ChipStyle, GUILayout.Height(26));
            GUILayout.EndHorizontal();
            return clicked;
        }
    }
}
