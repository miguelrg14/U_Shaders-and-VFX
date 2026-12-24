using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Paints the river town live: the toned ground, then thousands of brush strokes stuck to the surfaces of the world,
    /// then a last pass that lights the height of the paint. Draws everything with one command buffer
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class OilStage : MonoBehaviour
    {
        public enum View { Painting, Plain, Split, Glass }
        public enum Motion { Drifts, Turns, Still }

        public Shader plain, stroke, glass, finish;

        [Header("What is shown")]
        public View view = View.Painting;
        public bool bigOnly, reliefOnly, directions, blueHour;

        [Header("Paint")]
        [Range(0.6f, 2)] public float strokeSize = 1;
        [Range(0.3f, 1.3f)] public float amount = 1;
        [Range(0, 2)] public float relief = 1;
        [Range(0, 2)] public float colourShift = 1;
        [Tooltip("Pictures per second when repainting; 0 = every frame")] public int rate;

        [Header("View")]
        public float yaw, pitch = 9.5f, distance = 44, fov = 39;
        public Vector3 target = new Vector3(0.6f, 7.4f, 3);
        public Motion motion = Motion.Drifts;
        [Range(0.05f, 0.95f)] public float splitAt = 0.5f;

        const int ShadowSize = 2048, ProbeWidth = 1024;
        const float PaintSeconds = 7;

        Camera cam;
        OilWorld world;
        OilStrokes strokes;
        Mesh onGlass;
        int glassCount;
        Material plainMat, strokeMat, glassMat, finishMat;
        CommandBuffer commands;
        Texture2D brush;
        RenderTexture shadow, reflection, painted, picture, probe, weave;
        readonly Plane[] frustum = new Plane[6];
        bool shadowDirty = true, dragging, wasBlue;
        float clock, drift, paintedFrom = -100;
        OilPalette sunset, blue;

        public OilStrokes Strokes => strokes;
        public OilWorld World => world;
        public int GlassCount => glassCount;
        public RenderTexture Painted => painted;
        public RenderTexture Probe => probe;
        /// <summary> Set by the checks: 0 the picture, 1 ids of the strokes, 2 a table of strokes, 3 world positions of the surfaces </summary>
        public int Probing { get; set; }
        public float Progress { get; set; } = -1;
        public int Drawn { get; private set; }

        void OnEnable()
        {
            if (plain == null || stroke == null || glass == null || finish == null) return; // added in the editor, not wired yet
            cam = GetComponent<Camera>();
            cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowMSAA = false; cam.allowHDR = false;
            plainMat = new Material(plain) { hideFlags = HideFlags.HideAndDontSave };
            strokeMat = new Material(stroke) { hideFlags = HideFlags.HideAndDontSave };
            glassMat = new Material(glass) { hideFlags = HideFlags.HideAndDontSave };
            finishMat = new Material(finish) { hideFlags = HideFlags.HideAndDontSave };
            sunset = OilPalette.Sunset(); blue = OilPalette.BlueHour();
            world = new OilWorld();
            strokes = new OilStrokes(world, Eye(0));
            onGlass = OilStrokes.OnGlass(out glassCount);
            brush = OilStrokes.Brushes();
            commands = new CommandBuffer { name = "Oil strokes" };
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat) ? RenderTextureFormat.RFloat : RenderTextureFormat.ARGBHalf;
            shadow = Target(ShadowSize, ShadowSize, 16, format);
            shadow.filterMode = FilterMode.Point;
            shadowDirty = true;
        }

        void OnDisable()
        {
            strokes?.Release(); strokes = null;
            if (world != null) DestroyImmediate(world.mesh);
            world = null;
            commands?.Release(); commands = null;
            foreach (var t in new[] { shadow, reflection, painted, picture, probe, weave }) if (t != null) { t.Release(); DestroyImmediate(t); }
            shadow = reflection = painted = picture = probe = weave = null;
            foreach (var o in new Object[] { plainMat, strokeMat, glassMat, finishMat, brush, onGlass }) DestroyImmediate(o);
        }

        static RenderTexture Target(int w, int h, int depth, RenderTextureFormat format) =>
            new RenderTexture(w, h, depth, format, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, hideFlags = HideFlags.HideAndDontSave };

        static void Size(ref RenderTexture t, int w, int h, int depth, RenderTextureFormat format)
        {
            if (t != null && t.width == w && t.height == h && t.format == format && t.IsCreated()) return;
            if (t != null) { t.Release(); DestroyImmediate(t); }
            t = Target(w, h, depth, format);
            t.Create();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            clock += Time.deltaTime;
            if (motion == Motion.Drifts) drift += Time.deltaTime;
            if (motion == Motion.Turns && !Input.GetMouseButton(1)) yaw += Time.deltaTime * 4;
            if (Input.GetMouseButton(1))
            {
                yaw = Mathf.Repeat(yaw + MouseLook.X * 3 + 180, 360) - 180;
                pitch = Mathf.Clamp(pitch - MouseLook.Y * 2, 4, 48);
            }
            if (Input.GetMouseButton(2))
            {
                var turn = Quaternion.Euler(pitch, yaw, 0);
                target -= turn * new Vector3(MouseLook.X, MouseLook.Y, 0) * distance * 0.018f;
                target = new Vector3(Mathf.Clamp(target.x, -18, 18), Mathf.Clamp(target.y, 0.5f, 9), Mathf.Clamp(target.z, -10, 18));
            }
            distance = Mathf.Clamp(distance * Mathf.Pow(0.92f, Input.mouseScrollDelta.y), 24, 58);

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

        /// <summary> Where the camera is at time of drift d </summary>
        public Vector3 Eye(float d) => target - Turn(d) * Vector3.forward * distance;

        Quaternion Turn(float d) => Quaternion.Euler(pitch + Mathf.Sin(d * 0.09f) * 0.7f, yaw + (motion == Motion.Drifts ? Mathf.Sin(d * 0.085f) * 9 : 0), 0);

        /// <summary> Where the world falls on a screen of that size at time of drift d, for measuring </summary>
        public Matrix4x4 Seen(int width, int height, float d) =>
            Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 400) * Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(Eye(d), Turn(d), Vector3.one).inverse;

        /// <summary> Starts the picture again from the bare canvas </summary>
        public void PaintAgain() => paintedFrom = clock;

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            if (world == null) { Graphics.Blit(from, to); return; }
            Show(to, to != null ? to.width : Screen.width, to != null ? to.height : Screen.height, clock, drift);
        }

        /// <summary> Draws the whole picture for a screen of that size. Public so that it can be measured without playing </summary>
        public void Show(RenderTexture to, int width, int height, float time, float drifted)
        {
            float t = time, d = drifted, repaint = 0;
            if (rate > 0)
            {
                float n = Mathf.Floor(time * rate + 1e-3f);
                t = n / rate; d = drifted - (time - t);
                repaint = 1 + n % 64;
            }
            bool wantPaint = view == View.Painting || view == View.Split, wantGlass = view == View.Glass;
            bool wantPicture = view == View.Plain || view == View.Split || wantGlass;
            float progress = Progress >= 0 ? Progress : (time - paintedFrom) / PaintSeconds;
            progress = progress >= 1 ? 2 : progress;

            var palette = blueHour ? blue : sunset;
            if (wasBlue != blueHour) { shadowDirty = true; wasBlue = blueHour; }
            var turn = Turn(d);
            Vector3 eye = target - turn * Vector3.forward * distance;
            var seen = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, turn, Vector3.one).inverse;
            var lens = Matrix4x4.Perspective(fov, (float)width / height, 0.5f, 400);
            var matrix = GL.GetGPUProjectionMatrix(lens, true) * seen;

            commands.Clear();
            Globals(palette, t, width, height, eye, turn);

            if (shadowDirty || !shadow.IsCreated())
            {
                shadow.Create();
                Vector3 sun = palette.sun;
                var sunView = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(new Vector3(0, 0, 10) + sun * 100, Quaternion.LookRotation(-sun), Vector3.one).inverse;
                var sunLens = Matrix4x4.Ortho(-50, 50, -44, 44, 20, 220);
                commands.SetGlobalMatrix("_OilShadowMatrix", sunLens * sunView);
                commands.SetGlobalMatrix("_OilViewProj", GL.GetGPUProjectionMatrix(sunLens, true) * sunView);
                commands.SetRenderTarget(shadow);
                commands.ClearRenderTarget(true, true, Color.white);
                commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 1);
                shadowDirty = false;
            }
            commands.SetGlobalTexture("_OilShadow", shadow);
            commands.SetGlobalMatrix("_OilViewProj", matrix);
            commands.SetGlobalTexture("_OilBrush", brush);

            // What the water mirrors
            Size(ref reflection, Mathf.Max(64, width / 3), Mathf.Max(36, height / 3), 24, RenderTextureFormat.ARGB32);
            commands.SetRenderTarget(reflection);
            commands.ClearRenderTarget(true, true, palette.skyMid);
            commands.SetGlobalFloat("_OilMirror", 1);
            commands.SetGlobalFloat("_OilSkyPerPixel", 0);
            commands.SetGlobalFloat("_OilUnder", 0);
            commands.SetGlobalFloat("_OilProbe", 0);
            commands.SetGlobalTexture("_OilReflect", Texture2D.blackTexture);
            commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 0);
            commands.SetGlobalFloat("_OilMirror", 0);
            commands.SetGlobalTexture("_OilReflect", reflection);

            if (wantPicture)
            {
                // The glass strokes only look at it: half the size is plenty
                int div = wantGlass ? 2 : 1;
                Size(ref picture, width / div, height / div, 24, RenderTextureFormat.ARGB32);
                commands.SetRenderTarget(picture);
                commands.ClearRenderTarget(true, true, palette.skyMid);
                commands.SetGlobalFloat("_OilSkyPerPixel", 1);
                commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 0);
                commands.SetGlobalFloat("_OilSkyPerPixel", 0);
            }

            // World positions, asked by the checks, need more than 8 bits
            Size(ref painted, width, height, 24, Probing == 3 ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32);
            commands.SetRenderTarget(painted);
            var ground = palette.ground; ground.a = 0;
            commands.ClearRenderTarget(true, true, Probing > 0 ? Color.clear : ground);
            Drawn = 0;
            commands.SetGlobalVector("_OilPaint", new Vector4(strokeSize, amount, colourShift, progress >= 2 ? 2 : progress * 1.08f));
            commands.SetGlobalFloat("_OilRepaint", repaint);
            commands.SetGlobalFloat("_OilDirections", directions ? 1 : 0);
            commands.SetGlobalFloat("_OilOnly", bigOnly ? 1 : 0);
            if (wantPaint && Probing != 2)
            {
                commands.SetGlobalFloat("_OilUnder", Probing == 3 ? 0 : 1);
                commands.SetGlobalFloat("_OilReveal", progress);
                commands.SetGlobalFloat("_OilProbe", Probing == 3 ? 1 : 0);
                if (Probing != 1) commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 0);
                else
                {
                    // Ids only: the surfaces still hide what is behind them
                    commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 0);
                    commands.ClearRenderTarget(false, true, Color.clear);
                }
                commands.SetGlobalFloat("_OilProbe", Probing);
                if (Probing != 3) DrawStrokes(matrix);
            }
            else if (wantGlass)
            {
                commands.SetGlobalFloat("_OilProbe", Probing == 1 ? 1 : 0);
                commands.SetGlobalTexture("_OilPicture", picture);
                if (Probing != 3) commands.DrawMesh(onGlass, Matrix4x4.identity, glassMat);
                else
                {
                    commands.SetGlobalFloat("_OilProbe", 1);
                    commands.DrawMesh(world.mesh, Matrix4x4.identity, plainMat, 0, 0);
                }
                Drawn = glassCount;
            }
            if (Probing == 2)
            {
                Size(ref probe, ProbeWidth, strokes.Count / ProbeWidth + 1, 24, RenderTextureFormat.ARGBFloat);
                probe.filterMode = FilterMode.Point;
                commands.SetRenderTarget(probe);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetGlobalFloat("_OilProbe", 2);
                commands.SetGlobalVector("_OilProbeSize", new Vector4(probe.width, probe.height));
                foreach (var c in strokes.chunks) commands.DrawMesh(c.mesh, Matrix4x4.identity, strokeMat);
            }
            Graphics.ExecuteCommandBuffer(commands);
            if (Probing > 0) return;

            // The cloth of the canvas never changes: woven once for each size of screen
            if (weave == null || weave.width != width || weave.height != height || !weave.IsCreated())
            {
                Size(ref weave, width, height, 0, RenderTextureFormat.ARGB32);
                weave.filterMode = FilterMode.Point;
                finishMat.SetVector("_OilSize", new Vector4(width, height));
                Graphics.Blit(null, weave, finishMat, 1);
            }
            finishMat.SetTexture("_OilWeave", weave);
            finishMat.SetTexture("_OilPainted", painted);
            finishMat.SetTexture("_OilPlainPicture", picture != null ? picture : painted);
            finishMat.SetVector("_OilFinish", new Vector4(relief, view == View.Split ? Mathf.Round(splitAt * width) : -10, view == View.Plain ? 1 : 0, reliefOnly ? 1 : 0));
            finishMat.SetVector("_OilSize", new Vector4(width, height));
            Graphics.Blit(null, to, finishMat, 0);
        }

        void Globals(OilPalette p, float time, int width, int height, Vector3 eye, Quaternion turn)
        {
            var lit = new Vector4[p.lit.Length]; var shade = new Vector4[p.lit.Length];
            for (int i = 0; i < lit.Length; i++) { lit[i] = p.lit[i]; shade[i] = p.shade[i]; }
            commands.SetGlobalVectorArray("_OilLit", lit);
            commands.SetGlobalVectorArray("_OilShade", shade);
            commands.SetGlobalVector("_OilSkyLow", p.skyLow);
            commands.SetGlobalVector("_OilSkyMid", p.skyMid);
            commands.SetGlobalVector("_OilSkyHigh", p.skyHigh);
            commands.SetGlobalVector("_OilGlow", p.glow);
            commands.SetGlobalVector("_OilCloudLit", p.cloudLit);
            commands.SetGlobalVector("_OilCloudShade", p.cloudShade);
            commands.SetGlobalVector("_OilHaze", p.haze);
            commands.SetGlobalVector("_OilGround", p.ground);
            commands.SetGlobalVector("_OilSun", p.sun);
            commands.SetGlobalVector("_OilGlowDir", p.glowWay);
            commands.SetGlobalVector("_OilEye", eye);
            commands.SetGlobalVector("_OilRight", turn * Vector3.right);
            commands.SetGlobalVector("_OilUp", turn * Vector3.up);
            commands.SetGlobalVector("_OilForward", turn * Vector3.forward);
            float focal = height * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            commands.SetGlobalVector("_OilScreen", new Vector4(width, height, focal, 0));
            // Strokes keep their size against the screen, whatever its resolution
            commands.SetGlobalVector("_OilK", OilStrokes.K);
            commands.SetGlobalFloat("_OilTime", time);
            float a = time * 0.0035f;
            commands.SetGlobalVector("_OilSkyTurn", new Vector4(Mathf.Cos(a), Mathf.Sin(a)));
        }

        void DrawStrokes(Matrix4x4 matrix)
        {
            GeometryUtility.CalculateFrustumPlanes(matrix, frustum);
            float a = clock * 0.0035f;
            foreach (var c in strokes.chunks)
            {
                if (bigOnly && c.layer != 1) continue;
                // The planes of a matrix made for a texture: only the four sides are asked
                if (!c.sky && Outside(c.bounds)) continue;
                commands.DrawMesh(c.mesh, Matrix4x4.identity, strokeMat);
                Drawn += c.mesh.vertexCount / 4;
            }
        }

        bool Outside(Bounds b)
        {
            for (int i = 0; i < 4; i++)
            {
                var n = frustum[i].normal;
                if (frustum[i].GetDistanceToPoint(b.center) < -(Mathf.Abs(n.x) * b.extents.x + Mathf.Abs(n.y) * b.extents.y + Mathf.Abs(n.z) * b.extents.z)) return true;
            }
            return false;
        }

        static Rect PanelRect => new Rect(Screen.width / Mathf.Max(1f, Screen.height / 1000f) - 264, 14, 250, 250);

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            var screen = DemoUI.BeginScaled();
            var info = FindFirstObjectByType<DemoInfo>();
            if (info != null && !info.showPanel) return;
            GUILayout.BeginArea(PanelRect, DemoUI.PanelStyle);
            GUILayout.Label($"{strokes.Count:n0} strokes in the world", DemoUI.Small);
            GUILayout.Space(4);
            strokeSize = Slider("Stroke size", strokeSize, 0.6f, 2);
            amount = Slider("Number", amount, 0.3f, 1.3f);
            relief = Slider("Relief", relief, 0, 2);
            colourShift = Slider("Colour shift", colourShift, 0, 2);
            if (Row("Pictures / s", rate > 0 ? rate.ToString() : "every frame")) rate = rate == 0 ? 8 : rate == 8 ? 12 : 0;
            if (Row("Camera", motion.ToString().ToLowerInvariant())) motion = (Motion)(((int)motion + 1) % 3);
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
