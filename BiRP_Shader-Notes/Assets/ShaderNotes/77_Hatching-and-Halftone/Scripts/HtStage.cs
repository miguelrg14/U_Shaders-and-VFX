using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// A lighthouse in a storm, drawn live as a print. One pass of the 3D scene writes the ink of the looks that belong
    /// to the surfaces, the colour and tone, and the shapes; one full screen pass prints them on paper
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class HtStage : MonoBehaviour
    {
        public enum Look { Hatching, Engraving, Linocut, Comic, Riso, Stipple, Plain, Split, Newspaper }

        public static readonly string[] Names = { "Pen hatching", "Engraving", "Linocut", "Comic", "Riso", "Stipple", "Plain 3D", "Split", "Newspaper" };

        public Shader scene, press;

        [Header("What is shown")]
        public Look look = Look.Hatching;
        public Look left = Look.Plain, right = Look.Engraving;
        [Range(0.05f, 0.95f)] public float splitAt = 0.5f;

        [Header("Print")]
        [Tooltip("Pixels between lines or dots on a 720 high page")][Range(4, 12)] public float spacing = 6;
        [Tooltip("Turns the lines on the surfaces and the dot screens, degrees")][Range(-90, 90)] public float angle;
        [Range(0.5f, 1.8f)] public float contrast = 1.12f;
        [Range(0, 4)] public float misregistration = 0.8f;
        public int inks, paper;
        [Tooltip("Pictures per second; 0 = every frame")] public int rate;

        [Header("View")]
        public float yaw;
        public float pitch = -4.6f, distance = 36, fov = 37;
        public Vector3 target = new Vector3(0, 7.6f, 0);
        public bool drifts = true;

        /// <summary> Each pair: the ink of the drawing and the second ink </summary>
        static readonly (string name, Color a, Color b)[] Pairs =
        {
            ("of the print", default, default), ("sepia and red", C(34, 26, 24), C(214, 84, 52)), ("blue and red", C(30, 56, 120), C(236, 88, 74)),
            ("teal and pink", C(0, 92, 108), C(255, 96, 140)), ("navy and orange", C(28, 36, 78), C(244, 134, 40)),
            ("black and ochre", C(20, 19, 22), C(218, 160, 52))
        };
        static readonly (string name, Color c)[] Papers = { ("cream", C(242, 233, 212)), ("white", C(248, 247, 242)), ("kraft", C(206, 176, 134)), ("blue laid", C(204, 215, 219)), ("newsprint", C(221, 215, 199)) };
        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        /// <summary>
        /// The tone to ask of each look so that it prints the tone wanted, at 0, 1/16 ... 1. Measured by the editor check
        /// (Shader Notes > 77) over a grey ramp and written here
        /// </summary>
        public static readonly float[][] Curves = BuildCurves();

        static float[] Even() { var c = new float[17]; for (int i = 0; i < 17; i++) c[i] = i / 16f; return c; }
        static float[][] BuildCurves() => new[]
        {
            new float[] { 0.000f, 0.069f, 0.138f, 0.203f, 0.264f, 0.322f, 0.378f, 0.438f, 0.503f, 0.569f, 0.629f, 0.687f, 0.750f, 0.812f, 0.875f, 0.937f, 1.000f }, // Hatching
            new float[] { 0.000f, 0.068f, 0.135f, 0.198f, 0.250f, 0.313f, 0.375f, 0.438f, 0.500f, 0.563f, 0.625f, 0.688f, 0.750f, 0.812f, 0.875f, 0.939f, 1.000f }, // Engraving
            new float[] { 0.000f, 0.000f, 0.110f, 0.180f, 0.244f, 0.307f, 0.370f, 0.433f, 0.496f, 0.558f, 0.621f, 0.685f, 0.748f, 0.811f, 0.874f, 0.937f, 1.000f }, // Linocut
            new float[] { 0.000f, 0.057f, 0.119f, 0.182f, 0.244f, 0.306f, 0.370f, 0.431f, 0.498f, 0.560f, 0.622f, 0.690f, 0.763f, 0.833f, 0.892f, 0.948f, 1.000f }, // Comic
            new float[] { 0.000f, 0.211f, 0.280f, 0.330f, 0.371f, 0.405f, 0.438f, 0.470f, 0.502f, 0.532f, 0.562f, 0.596f, 0.629f, 0.670f, 0.719f, 0.789f, 1.000f }, // Riso
            new float[] { 0.000f, 0.049f, 0.108f, 0.171f, 0.233f, 0.297f, 0.361f, 0.427f, 0.495f, 0.565f, 0.635f, 0.706f, 0.774f, 0.839f, 0.899f, 0.958f, 1.000f }, // Stipple
            Even(), // Plain
            Even(), // Split
            new float[] { 0.000f, 0.057f, 0.119f, 0.182f, 0.244f, 0.307f, 0.370f, 0.432f, 0.499f, 0.561f, 0.623f, 0.690f, 0.762f, 0.832f, 0.891f, 0.947f, 1.000f }, // Newspaper
        };

        Camera cam;
        HtWorld world;
        Material sceneMat, printMat;
        CommandBuffer commands;
        Texture2D noise, points, quantile, blue;
        RenderTexture ink, colour, shape;
        float clock, drift;
        bool dragging;
        int choosing;

        public HtWorld World => world;
        public RenderTexture Ink => ink;
        public RenderTexture Colour => colour;
        public RenderTexture Shape => shape;
        /// <summary> Set by the checks: below 0 the scene; else a flat grey card of this tone fills the view </summary>
        public float Ramp { get; set; } = -1;
        public float RampDistance { get; set; } = 36;
        /// <summary> Set by the checks: the page shows only how much ink </summary>
        public bool Probe { get; set; }
        /// <summary> Set by the checks: where each pixel is in the world goes into Shape </summary>
        public bool Where { get; set; }

        void OnEnable()
        {
            if (scene == null || press == null) return; // added in the editor, not wired yet
            cam = GetComponent<Camera>();
            cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowMSAA = false; cam.allowHDR = false;
            sceneMat = new Material(scene) { hideFlags = HideFlags.HideAndDontSave };
            printMat = new Material(press) { hideFlags = HideFlags.HideAndDontSave };
            world = new HtWorld();
            noise = HtTextures.Noise();
            points = HtTextures.Points(out var places);
            quantile = HtTextures.Quantiles(places);
            blue = HtTextures.BlueNoise();
            commands = new CommandBuffer { name = "Hatching and halftone" };
        }

        void OnDisable()
        {
            world?.Release(); world = null;
            commands?.Release(); commands = null;
            foreach (var t in new[] { ink, colour, shape }) if (t != null) { t.Release(); DestroyImmediate(t); }
            ink = colour = shape = null;
            foreach (var o in new Object[] { sceneMat, printMat, noise, points, quantile, blue }) if (o != null) DestroyImmediate(o);
        }

        static void Size(ref RenderTexture t, int w, int h, int depth, RenderTextureFormat format, FilterMode filter)
        {
            if (t != null && t.width == w && t.height == h && t.format == format && t.IsCreated()) return;
            if (t != null) { t.Release(); DestroyImmediate(t); }
            t = new RenderTexture(w, h, depth, format, RenderTextureReadWrite.Linear) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            clock += Time.deltaTime;
            if (drifts) drift += Time.deltaTime;
            if (Input.GetMouseButton(1))
            {
                yaw = Mathf.Clamp(yaw + MouseLook.X * 3, -30, 30);
                pitch = Mathf.Clamp(pitch - MouseLook.Y * 2, -7, 16);
            }
            distance = Mathf.Clamp(distance * Mathf.Pow(0.92f, Input.mouseScrollDelta.y), 24, 46);

            // The line between the two looks is dragged with the left button, anywhere off the panels
            if (Input.GetMouseButtonDown(0) && look == Look.Split)
            {
                float scale = Mathf.Max(1f, Screen.height / 1000f);
                var at = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / scale;
                var info = FindAnyObjectByType<DemoInfo>();
                var variants = FindAnyObjectByType<DemoVariantSwitcher>();
                dragging = !PanelRect.Contains(at) && !(info != null && (info.PanelRect.Contains(at) || info.NavigationRect.Contains(at))) && !(variants != null && variants.PanelRect.Contains(at));
            }
            if (!Input.GetMouseButton(0)) dragging = false;
            if (dragging) splitAt = Mathf.Clamp(Input.mousePosition.x / Screen.width, 0.02f, 0.98f);
        }

        Quaternion Turn(float d) => Quaternion.Euler(pitch + Mathf.Sin(d * 0.13f) * 0.35f, yaw + Mathf.Sin(d * 0.085f) * 5f, 0);

        public Vector3 Eye(float d) => target - Turn(d) * Vector3.forward * distance;

        Matrix4x4 ViewMatrix(float d) => Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(Eye(d), Turn(d), Vector3.one).inverse;

        /// <summary> Where the world falls on a screen of that size at time of drift d, for measuring </summary>
        public Matrix4x4 Seen(int width, int height, float d) => Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 900) * ViewMatrix(d);

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            if (world == null) { Graphics.Blit(from, to); return; }
            Show(to, to != null ? to.width : Screen.width, to != null ? to.height : Screen.height, clock, drift);
        }

        /// <summary> Draws the whole picture for a screen of that size. Public so that it can be measured without playing </summary>
        public void Show(RenderTexture to, int width, int height, float time, float drifted)
        {
            float t = time, d = drifted;
            if (rate > 0)
            {
                t = Mathf.Floor(time * rate + 1e-3f) / rate;
                // The camera holds still for the length of a picture too
                if (drifts) d = drifted - (time - t);
            }
            Size(ref ink, width, height, 24, RenderTextureFormat.ARGB32, FilterMode.Bilinear);
            Size(ref colour, width, height, 0, RenderTextureFormat.ARGB32, FilterMode.Bilinear);
            Size(ref shape, width, height, 0, Where ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGBHalf, FilterMode.Point);

            float scale = height / 720f;
            var turn = Turn(d);
            var seen = ViewMatrix(d);
            var matrix = GL.GetGPUProjectionMatrix(Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 900), true) * seen;
            var eye = Eye(d);

            commands.Clear();
            commands.SetGlobalTexture("_HtNoise", noise);
            commands.SetGlobalTexture("_HtPoints", points);
            commands.SetGlobalTexture("_HtQuantile", quantile);
            commands.SetGlobalTexture("_HtBlue", blue);
            commands.SetGlobalFloat("_HtTime", t);
            commands.SetGlobalFloat("_HtSpacing", spacing);
            commands.SetGlobalFloat("_HtAngle", angle * Mathf.Deg2Rad);
            commands.SetGlobalFloat("_HtContrast", contrast);
            commands.SetGlobalVector("_HtRes", new Vector4(width, height, scale));
            commands.SetGlobalMatrix("_HtViewProj", matrix);
            commands.SetGlobalMatrix("_HtView", seen);
            commands.SetGlobalVector("_HtEye", eye);
            commands.SetGlobalVector("_HtLight", new Vector3(-0.62f, 0.55f, -0.56f).normalized);
            // The lamp sweeps over the sea to the left
            float swing = 3.14f + Mathf.Sin(t * 0.23f) * 0.55f - 0.12f;
            commands.SetGlobalVector("_HtLamp", HtWorld.Lamp);
            commands.SetGlobalVector("_HtBeam", new Vector3(Mathf.Cos(swing), 0.11f, Mathf.Sin(swing)).normalized);
            var boat = world.Boat(t);
            commands.SetGlobalMatrix("_HtBoat", boat);
            commands.SetGlobalVector("_HtBoatAt", boat.MultiplyPoint3x4(Vector3.zero));
            commands.SetGlobalVector("_HtFunnel", boat.MultiplyPoint3x4(HtWorld.Funnel));
            commands.SetGlobalFloat("_HtRamp", Ramp);
            commands.SetGlobalFloat("_HtWhere", Where ? 1 : 0);

            var targets = new RenderTargetIdentifier[] { ink, colour, shape };
            commands.SetRenderTarget(targets, ink);
            commands.ClearRenderTarget(true, true, Color.clear);
            bool split = look == Look.Split;
            float line = Mathf.Round(splitAt * width);
            for (int side = 0; side < (split ? 2 : 1); side++)
            {
                var drawn = split ? side == 0 ? left : right : look;
                if (split) commands.EnableScissorRect(side == 0 ? new Rect(0, 0, line + 8, height) : new Rect(Mathf.Max(0, line - 8), 0, width - line + 8, height));
                // Each side must keep its own margin from the other, or the outlines near the line would read the wrong one
                if (split && side == 1) commands.EnableScissorRect(new Rect(line, 0, width - line, height));
                if (split && side == 0) commands.EnableScissorRect(new Rect(0, 0, line, height));
                commands.SetGlobalFloat("_HtLook", (int)drawn);
                commands.SetGlobalFloatArray("_HtCurve", Curves[(int)drawn]);
                if (Ramp >= 0) commands.DrawMesh(world.card, Matrix4x4.TRS(eye + turn * Vector3.forward * RampDistance, turn, Vector3.one * RampDistance), sceneMat, 0, 0);
                else commands.DrawMesh(world.mesh, Matrix4x4.identity, sceneMat, 0, 0);
            }
            if (split) commands.DisableScissorRect();

            var a = split ? left : look;
            var b = split ? right : look;
            commands.SetGlobalFloatArray("_HtCurve", Curves[(int)a]);
            commands.SetGlobalFloatArray("_HtCurveB", Curves[(int)b]);
            commands.SetGlobalVector("_HtPage", new Vector4((int)a, (int)b, split ? line : -1, Probe ? 1 : 0));
            // Left to itself each print takes the inks it is known by: pen and burin in sepia, riso in blue and red
            var own = split && (b == Look.Riso || b == Look.Linocut) ? b : a;
            var pair = Pairs[inks % Pairs.Length > 0 ? inks % Pairs.Length : own == Look.Riso ? 2 : own == Look.Linocut ? 5 : 1];
            bool news = a == Look.Newspaper && !split;
            commands.SetGlobalVector("_HtInkA", Probe ? Color.black : pair.a);
            commands.SetGlobalVector("_HtInkB", pair.b);
            commands.SetGlobalVector("_HtPaper", Probe ? Color.white : Papers[news && paper == 0 ? 4 : paper % Papers.Length].c);
            commands.SetGlobalFloat("_HtSlip", Probe ? 0 : misregistration);
            commands.SetGlobalTexture("_HtInk", ink);
            commands.SetGlobalTexture("_HtColour", colour);
            commands.SetGlobalTexture("_HtShape", shape);
            Graphics.ExecuteCommandBuffer(commands);
            // The page goes straight to what was asked for; with none, that is the screen
            Graphics.Blit(Texture2D.blackTexture, to, printMat, 0);
        }

        static Rect PanelRect => new Rect(Screen.width / Mathf.Max(1f, Screen.height / 1000f) - 264, 14, 250, 344);

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            var screen = DemoUI.BeginScaled();
            var info = FindAnyObjectByType<DemoInfo>();
            if (info != null && !info.showPanel) return;
            GUILayout.BeginArea(PanelRect, DemoUI.PanelStyle);
            GUILayout.Label(Names[(int)look], DemoUI.Small);
            GUILayout.Space(4);
            spacing = Slider("Spacing", spacing, 4, 12);
            angle = Slider("Angle", angle, -90, 90);
            contrast = Slider("Contrast", contrast, 0.5f, 1.8f);
            misregistration = Slider("Off register", misregistration, 0, 4);
            if (Row("Inks", Pairs[inks % Pairs.Length].name)) inks = (inks + 1) % Pairs.Length;
            if (Row("Paper", look == Look.Newspaper && paper == 0 ? "newsprint" : Papers[paper % Papers.Length].name)) paper = (paper + 1) % Papers.Length;
            if (Row("Pictures / s", rate > 0 ? rate.ToString() : "every frame")) rate = rate == 0 ? 8 : rate == 8 ? 12 : 0;
            if (Row("Camera", drifts ? "drifts" : "still")) drifts = !drifts;
            if (look == Look.Split)
            {
                if (Row("Left", Names[(int)left])) left = Next(left);
                if (Row("Right", Names[(int)right])) right = Next(right);
            }
            GUILayout.EndArea();
            if (look != Look.Split) return;
            float scale = Mathf.Max(1f, Screen.height / 1000f), x = splitAt * Screen.width / scale;
            GUI.Box(new Rect(x - 128, screen.y * 0.5f, 120, 30), Names[(int)left], DemoUI.ChipStyle);
            GUI.Box(new Rect(x + 8, screen.y * 0.5f, 120, 30), Names[(int)right], DemoUI.ChipOnStyle);
        }

        static Look Next(Look l)
        {
            var n = (Look)(((int)l + 1) % Names.Length);
            return n == Look.Split ? Look.Newspaper : n;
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
