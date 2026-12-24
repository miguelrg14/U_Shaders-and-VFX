using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Paints the temple garden live as a page of a sketchbook: the scene writes which pigment lies where, a few full
    /// screen passes turn that into washes on paper and a pen draws over them. Everything is one command buffer
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class WcStage : MonoBehaviour
    {
        public enum View { Painting, Plain, Split, Washes, Ink, Wet, Sumi, Night, Paper }

        public Shader scene, pen, paint;

        [Header("What is shown")]
        public View view = View.Painting;

        [Header("Paint")]
        [Range(0, 2)] public float wetness = 1;
        [Range(0, 2)] public float edgeDarkening = 1;
        [Range(0, 2)] public float granulation = 1;

        [Header("Pen")]
        [Range(0.4f, 2)] public float lineWeight = 1;
        [Range(0, 2.5f)] public float wobble = 1;
        [Tooltip("Pictures per second, the pen drawing anew each one; 0 = every frame, nothing redrawn")] public int rate;

        [Header("View")]
        public float yaw, pitch = 7.5f, distance = 32.5f, fov = 39;
        public Vector3 target = new Vector3(0, 4.9f, 0);
        public bool drifts = true;
        [Range(0.05f, 0.95f)] public float splitAt = 0.5f;

        public const float PaintSeconds = 12;

        Camera cam;
        WcWorld world;
        Material sceneMat, penMat, paintMat;
        CommandBuffer commands;
        Texture2D noise;
        RenderTexture pigment, shape, feel, half, halfTemp, quarter, quarterTemp, ink, paper, plain, shift;
        float clock, drift, paintedFrom = -100;
        bool dragging;

        public WcWorld World => world;
        public RenderTexture Pigment => pigment;
        public RenderTexture Shape => shape;
        /// <summary> Set by the checks: 0 the page, 1 how much pigment, 2 the lines, 3 where each pixel is in the world </summary>
        public int Probe { get; set; }
        /// <summary> 0..1 while the painting builds up; below zero: by the clock </summary>
        public float Progress { get; set; } = -1;

        void OnEnable()
        {
            if (scene == null || pen == null || paint == null) return; // added in the editor, not wired yet
            cam = GetComponent<Camera>();
            cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowMSAA = false; cam.allowHDR = false;
            sceneMat = new Material(scene) { hideFlags = HideFlags.HideAndDontSave };
            penMat = new Material(pen) { hideFlags = HideFlags.HideAndDontSave };
            paintMat = new Material(paint) { hideFlags = HideFlags.HideAndDontSave };
            world = new WcWorld();
            noise = NoiseTexture();
            commands = new CommandBuffer { name = "Watercolour and ink" };
        }

        void OnDisable()
        {
            if (world != null) { DestroyImmediate(world.washes); DestroyImmediate(world.ink); DestroyImmediate(world.pencil); }
            world = null;
            commands?.Release(); commands = null;
            foreach (var t in new[] { pigment, shape, feel, half, halfTemp, quarter, quarterTemp, ink, paper, plain, shift }) if (t != null) { t.Release(); DestroyImmediate(t); }
            pigment = shape = feel = half = halfTemp = quarter = quarterTemp = ink = paper = plain = shift = null;
            foreach (var o in new Object[] { sceneMat, penMat, paintMat, noise }) if (o != null) DestroyImmediate(o);
        }

        // Value noise for the shaders: two sets of random values, each also shifted by (37, 17), which is the next slice of a volume
        static Texture2D NoiseTexture()
        {
            var r = new System.Random(76);
            var a = new byte[65536]; var b = new byte[65536];
            r.NextBytes(a); r.NextBytes(b);
            var c = new Color32[65536];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    int i = y * 256 + x, j = ((y + 17) & 255) * 256 + ((x + 37) & 255);
                    c[i] = new Color32(a[i], a[j], b[i], b[j]);
                }
            var t = new Texture2D(256, 256, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(c); t.Apply(false, true);
            return t;
        }

        static void Size(ref RenderTexture t, int w, int h, int depth, RenderTextureFormat format)
        {
            if (t != null && t.width == w && t.height == h && t.format == format && t.IsCreated()) return;
            if (t != null) { t.Release(); DestroyImmediate(t); }
            t = new RenderTexture(w, h, depth, format, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            clock += Time.deltaTime;
            if (drifts) drift += Time.deltaTime;
            if (Input.GetMouseButton(1))
            {
                yaw = Mathf.Clamp(yaw + MouseLook.X * 3, -28, 28);
                pitch = Mathf.Clamp(pitch - MouseLook.Y * 2, 2, 24);
            }
            distance = Mathf.Clamp(distance * Mathf.Pow(0.92f, Input.mouseScrollDelta.y), 23, 40);

            // The line between before and after is dragged with the left button, anywhere off the panels
            if (Input.GetMouseButtonDown(0) && view == View.Split)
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

        Quaternion Turn(float d) => Quaternion.Euler(pitch + Mathf.Sin(d * 0.11f) * 0.6f, yaw + Mathf.Sin(d * 0.09f) * 4.5f, 0);

        public Vector3 Eye(float d) => target - Turn(d) * Vector3.forward * distance;

        Matrix4x4 View_(float d) => Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(Eye(d), Turn(d), Vector3.one).inverse;

        /// <summary> Where the world falls on a screen of that size at time of drift d, for measuring </summary>
        public Matrix4x4 Seen(int width, int height, float d) => Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 500) * View_(d);

        /// <summary> Starts the picture again from the bare page </summary>
        public void PaintAgain() => paintedFrom = clock;

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            if (world == null) { Graphics.Blit(from, to); return; }
            Show(to, to != null ? to.width : Screen.width, to != null ? to.height : Screen.height, clock, drift);
        }

        /// <summary> Draws the whole picture for a screen of that size. Public so that it can be measured without playing </summary>
        public void Show(RenderTexture to, int width, int height, float time, float drifted)
        {
            float t = time, d = drifted, redraw = 0;
            if (rate > 0)
            {
                float n = Mathf.Floor(time * rate + 1e-3f);
                t = n / rate;
                // The camera holds still for the length of a picture too
                if (drifts) d = drifted - (time - t);
                redraw = 1 + n % 61;
            }
            float progress = Progress >= 0 ? Progress : (time - paintedFrom) / PaintSeconds;
            progress = progress >= 1 ? 2 : progress;
            bool wantPlain = view == View.Plain || view == View.Split, wantPaint = view != View.Plain;

            Size(ref pigment, width, height, 24, Probe == 3 ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32);
            Size(ref shape, width, height, 0, RenderTextureFormat.ARGBHalf);
            Size(ref feel, width, height, 0, RenderTextureFormat.ARGB32);
            Size(ref ink, width, height, 0, RenderTextureFormat.ARGB32);
            Size(ref half, width / 2, height / 2, 0, RenderTextureFormat.ARGB32);
            Size(ref halfTemp, width / 2, height / 2, 0, RenderTextureFormat.ARGB32);
            Size(ref quarter, width / 4, height / 4, 0, RenderTextureFormat.ARGB32);
            Size(ref quarterTemp, width / 4, height / 4, 0, RenderTextureFormat.ARGB32);
            Size(ref shift, width / 4, height / 4, 0, RenderTextureFormat.ARGB32);
            shape.filterMode = FilterMode.Point;

            commands.Clear();
            var turn = Turn(d);
            var seen = View_(d);
            var matrix = GL.GetGPUProjectionMatrix(Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 500), true) * seen;
            float night = view == View.Night ? 1 : 0;
            // While the painting builds up, the ink comes last
            var pens = new Vector4(lineWeight, wobble, redraw, progress >= 2 ? 2 : Mathf.Clamp01((progress - 0.7f) / 0.28f));
            commands.SetGlobalTexture("_WcNoise", noise);
            commands.SetGlobalFloat("_WcTime", t);
            commands.SetGlobalFloat("_WcMist", drifts ? 1 : 0);
            commands.SetGlobalFloat("_WcNight", night);
            commands.SetGlobalFloat("_WcMono", view == View.Sumi ? 1 : 0);
            commands.SetGlobalMatrix("_WcViewProj", matrix);
            commands.SetGlobalMatrix("_WcView", seen);
            commands.SetGlobalVector("_WcEye", Eye(d));
            commands.SetGlobalVector("_WcSun", new Vector3(-0.5f, 0.7f, -0.5f).normalized);
            commands.SetGlobalFloat("_WcFocal", 360 / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
            commands.SetGlobalVector("_WcRes", new Vector4(width, height));
            commands.SetGlobalVector("_WcPen", pens);
            commands.SetGlobalVector("_WcWater", new Vector4(wetness, edgeDarkening, granulation, progress));

            // The paper never changes: made once for each size of screen
            if (paper == null || paper.width != width || paper.height != height || !paper.IsCreated())
            {
                Size(ref paper, width, height, 0, RenderTextureFormat.ARGB32);
                commands.Blit(Texture2D.blackTexture, paper, paintMat, 0);
            }

            if (wantPlain)
            {
                Size(ref plain, width, height, 24, RenderTextureFormat.ARGB32);
                commands.SetRenderTarget(plain);
                commands.ClearRenderTarget(true, true, Color.gray);
                if (view == View.Split) commands.EnableScissorRect(new Rect(0, 0, Mathf.Round(splitAt * width) + 2, height));
                commands.SetGlobalFloat("_WcMirror", 0);
                commands.DrawMesh(world.washes, Matrix4x4.identity, sceneMat, 0, 1);
                commands.SetGlobalFloat("_WcMirror", 1);
                commands.DrawMesh(world.washes, Matrix4x4.identity, sceneMat, 0, 1);
                commands.DisableScissorRect();
            }

            if (wantPaint)
            {
                // What lies where, and the same again under the water
                commands.SetRenderTarget(new RenderTargetIdentifier[] { pigment, shape, feel }, pigment);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetGlobalFloat("_WcProbe", Probe == 3 ? 1 : 0);
                for (int m = 0; m < 2; m++)
                {
                    commands.SetGlobalFloat("_WcMirror", m);
                    commands.DrawMesh(world.washes, Matrix4x4.identity, sceneMat, 0, 0);
                }
                if (Probe == 3) { Graphics.ExecuteCommandBuffer(commands); return; }
                commands.SetGlobalTexture("_WcPigment", pigment);
                commands.SetGlobalTexture("_WcShape", shape);
                commands.SetGlobalTexture("_WcFeel", feel);

                // The field the brush and the pen move by
                commands.Blit(Texture2D.blackTexture, shift, paintMat, 5);
                commands.SetGlobalTexture("_WcShift", shift);

                // Two blurs of the pigment: a narrow one for the dried edges, a wide one for wet in wet
                commands.Blit(Texture2D.blackTexture, half, paintMat, 1);
                Blur(half, halfTemp, half, 1);
                Blur(half, quarterTemp, quarter, 1.2f);
                Blur(quarter, quarterTemp, quarter, 2);

                commands.SetRenderTarget(ink);
                commands.ClearRenderTarget(false, true, Color.clear);
                if (view != View.Washes && view != View.Paper)
                {
                    commands.Blit(Texture2D.blackTexture, ink, paintMat, 3);
                    commands.SetRenderTarget(ink);
                    commands.DrawMesh(world.ink, Matrix4x4.identity, penMat, 0, 0);
                    // The pencil: everything drawn first, and the construction lines, which stay
                    if (progress < 1.5f) commands.DrawMesh(world.ink, Matrix4x4.identity, penMat, 0, 1);
                    commands.SetGlobalVector("_WcPen", new Vector4(lineWeight, wobble, 0, progress >= 2 ? 2 : progress * 4.5f));
                    commands.DrawMesh(world.pencil, Matrix4x4.identity, penMat, 0, 2);
                    if (progress < 1.5f) commands.DrawMesh(world.ink, Matrix4x4.identity, penMat, 0, 1);
                    commands.SetGlobalVector("_WcPen", pens);
                }
                commands.SetGlobalTexture("_WcSoft", half);
                commands.SetGlobalTexture("_WcWide", quarter);
                commands.SetGlobalTexture("_WcInk", ink);
            }

            commands.SetGlobalTexture("_WcPaper", paper);
            commands.SetGlobalTexture("_WcPlain", plain != null ? (Texture)plain : Texture2D.grayTexture);
            commands.SetGlobalVector("_WcPage", new Vector4((int)view, Mathf.Round(splitAt * width), Probe));
            Graphics.ExecuteCommandBuffer(commands);
            // The page goes straight to what was asked for; with none, that is the screen
            Graphics.Blit(Texture2D.blackTexture, to, paintMat, 4);
        }

        // Along then across; the first step may also make the picture smaller
        void Blur(RenderTexture from, RenderTexture by, RenderTexture to, float step)
        {
            commands.SetGlobalTexture("_WcFrom", from);
            commands.SetGlobalVector("_WcStep", new Vector4(step / from.width, 0));
            commands.Blit(Texture2D.blackTexture, by, paintMat, 2);
            commands.SetGlobalTexture("_WcFrom", by);
            commands.SetGlobalVector("_WcStep", new Vector4(0, step / by.height));
            commands.Blit(Texture2D.blackTexture, to, paintMat, 2);
        }

        static Rect PanelRect => new Rect(Screen.width / Mathf.Max(1f, Screen.height / 1000f) - 264, 14, 250, 250);

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            var screen = DemoUI.BeginScaled();
            var info = FindFirstObjectByType<DemoInfo>();
            if (info != null && !info.showPanel) return;
            GUILayout.BeginArea(PanelRect, DemoUI.PanelStyle);
            GUILayout.Label($"{world.Strokes:n0} pen strokes in the world", DemoUI.Small);
            GUILayout.Space(4);
            wetness = Slider("Wetness", wetness, 0, 2);
            edgeDarkening = Slider("Dark edges", edgeDarkening, 0, 2);
            granulation = Slider("Granulation", granulation, 0, 2);
            lineWeight = Slider("Line weight", lineWeight, 0.4f, 2);
            wobble = Slider("Wobble", wobble, 0, 2.5f);
            if (Row("Pictures / s", rate > 0 ? rate.ToString() : "every frame")) rate = rate == 0 ? 8 : rate == 8 ? 12 : 0;
            if (Row("Camera", drifts ? "drifts" : "still")) drifts = !drifts;
            if (GUILayout.Button("Watch it being painted", DemoUI.ChipStyle, GUILayout.Height(28))) PaintAgain();
            GUILayout.EndArea();
            if (view != View.Split) return;
            float scale = Mathf.Max(1f, Screen.height / 1000f), x = splitAt * Screen.width / scale;
            GUI.Box(new Rect(x - 70, screen.y * 0.5f, 62, 30), "3D", DemoUI.ChipStyle);
            GUI.Box(new Rect(x + 8, screen.y * 0.5f, 80, 30), "Painted", DemoUI.ChipOnStyle);
        }

        static float Slider(string name, float value, float from, float to)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(22));
            GUILayout.Label(name, DemoUI.Small, GUILayout.Width(84));
            value = GUILayout.HorizontalSlider(value, from, to);
            GUILayout.EndHorizontal();
            return value;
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
