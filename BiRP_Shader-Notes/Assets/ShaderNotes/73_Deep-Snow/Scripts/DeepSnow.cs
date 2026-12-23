using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Runs the snow: moves the fox, the sledge and the ball, steps the height field thirty times a second, draws the
    /// shadow of the sun, the grid of the ground and the falling flakes, and takes the mouse
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class DeepSnow : MonoBehaviour
    {
        public Shader sim, ground, things, fur, sky, flakes, post;
        public bool rim = true, slide = true, inner = true, heightMap, heavy, decal;
        [Range(30, 70)] public float restAngle = SnowField.Rest;
        [Range(0, 4)] public float snowfall = 1;

        public static readonly Vector3 SunDirection = new Vector3(-0.80f, 0.27f, 0.43f).normalized;
        public const float Tick = 1f / 30, FillRate = 0.0007f, HeavyRate = 0.0030f, Push = 0.65f;
        public const int History = 600;
        const int Shells = 22, Tiles = 16, ShadowWide = 4096, ShadowTall = 2048;
        const float TileSize = 3;

        Camera cam;
        Material groundMat, thingsMat, skyMat, flakeMat, postMat;
        readonly List<Material> shellMats = new List<Material>();
        readonly List<Object> made = new List<Object>();
        readonly List<Vector3> obstacles = new List<Vector3>();
        SnowField field;
        SnowFox fox;
        SnowBall ball;
        SnowSledge sledge;
        Mesh place, flakeFew, flakeMany;
        Texture2D noise;
        RenderTexture shadow;
        CommandBuffer sunPass;
        MaterialPropertyBlock skinned;
        MeshRenderer[] tiles;
        readonly Mesh[] grids = new Mesh[4];
        Transform ballThing, sledgeThing;

        int step;               // steps since the snow was fresh
        float owed, filled, clock;
        (bool, bool, bool) made1;
        int held;               // 0 nothing, 1 the ball, 2 the sledge
        Vector2 hand;
        Rect panel;

        public SnowField Field => field;
        public SnowFox Fox => fox;
        public SnowBall BallToy => ball;
        public SnowSledge SledgeToy => sledge;
        public void LetGo() => held = 0;
        public bool Replaying => step < History;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Material M(Shader s) { var m = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; made.Add(m); return m; }
            groundMat = M(ground); thingsMat = M(things); skyMat = M(sky); flakeMat = M(flakes); postMat = M(post);
            shellMats.Clear();
            for (int i = 1; i <= Shells; i++) { var m = M(fur); m.SetFloat("_Shell", (float)i / Shells); shellMats.Add(m); }
            noise = Noise(); made.Add(noise);
            Shader.SetGlobalTexture("_SnowNoise", noise);

            place = SnowPlace.Build(obstacles); made.Add(place);
            // The last two circles are the ball and the sledge, wherever they are
            obstacles.Add(Vector3.zero); obstacles.Add(Vector3.zero);
            fox = new SnowFox(obstacles); made.Add(fox.mesh);
            ball = new SnowBall(); made.Add(ball.mesh);
            sledge = new SnowSledge(); made.Add(sledge.mesh);
            Show("Place", place, thingsMat, transform: null);
            var foxMat = M(things); foxMat.SetFloat("_Skinned", 1);
            Show("Fox", fox.mesh, foxMat, null);
            foreach (var m in shellMats) Show("Fur", fox.mesh, m, null);
            ballThing = Show("Ball", ball.mesh, thingsMat, null).transform;
            sledgeThing = Show("Sledge", sledge.mesh, thingsMat, null).transform;

            for (int i = 0; i < grids.Length; i++) { grids[i] = Grid(new[] { 192, 96, 48, 16 }[i]); made.Add(grids[i]); }
            tiles = new MeshRenderer[Tiles * Tiles];
            for (int k = 0; k < tiles.Length; k++)
            {
                var r = Show("Ground", grids[3], groundMat, null);
                r.transform.position = new Vector3((k % Tiles - Tiles / 2) * TileSize, 0, (k / Tiles - Tiles / 2) * TileSize);
                tiles[k] = r;
            }
            flakeFew = Flakes(3500, 1); flakeMany = Flakes(15000, 2); made.Add(flakeFew); made.Add(flakeMany);

            int res = Application.platform == RuntimePlatform.WebGLPlayer || Application.isMobilePlatform ? 768 : 1024;
            field = new SnowField(sim, thingsMat, res);
            shadow = new RenderTexture(ShadowWide, ShadowTall, 24, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat) ? RenderTextureFormat.RFloat : RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            sunPass = new CommandBuffer { name = "Snow shadow" };
            skinned = new MaterialPropertyBlock();
            RenderSettings.skybox = skyMat;
            cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = true;
            if (Application.isPlaying) QualitySettings.antiAliasing = 4;
            Fresh();
            if (!Application.isPlaying) Run(History);
        }

        void OnDisable()
        {
            field?.Release(); field = null;
            if (shadow != null) { shadow.Release(); DestroyImmediate(shadow); }
            sunPass?.Release();
            foreach (var o in made) if (o != null) DestroyImmediate(o);
            made.Clear();
        }

        MeshRenderer Show(string name, Mesh mesh, Material m, Transform transform)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.HideAndDontSave };
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            made.Add(g);
            return r;
        }

        // A square of the ground, with a skirt round it
        static Mesh Grid(int n)
        {
            var at = new List<Vector3>(); var skirt = new List<Vector2>(); var order = new List<int>();
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) { at.Add(new Vector3(x, 0, z) * (TileSize / n)); skirt.Add(Vector2.zero); }
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int k = z * (n + 1) + x;
                order.AddRange(new[] { k, k + n + 1, k + n + 2, k, k + n + 2, k + 1 });
            }
            for (int side = 0; side < 4; side++)
            {
                int last = -1;
                for (int i = 0; i <= n; i++)
                {
                    int k = side == 0 ? i : side == 1 ? n * (n + 1) + i : side == 2 ? i * (n + 1) : i * (n + 1) + n;
                    int low = at.Count; at.Add(at[k]); skirt.Add(Vector2.right);
                    if (last >= 0) { int before = side < 2 ? k - 1 : k - n - 1; order.AddRange(new[] { before, k, low, before, low, last }); }
                    last = low;
                }
            }
            var m = new Mesh { name = "Snow grid " + n, hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at); m.SetUVs(0, skirt); m.SetTriangles(order, 0);
            m.bounds = new Bounds(new Vector3(TileSize / 2, 1.5f, TileSize / 2), new Vector3(TileSize, 5, TileSize));
            return m;
        }

        static Mesh Flakes(int count, int seed)
        {
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            var at = new Vector3[count * 4]; var corner = new Vector2[count * 4]; var own = new Vector2[count * 4]; var order = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(R(), R(), R()); var w = new Vector2(R(), R() * R());
                for (int k = 0; k < 4; k++) { at[i * 4 + k] = p; own[i * 4 + k] = w; corner[i * 4 + k] = new Vector2(k == 1 || k == 2 ? 1 : -1, k >= 2 ? 1 : -1); }
                int[] q = { 0, 1, 2, 0, 2, 3 };
                for (int k = 0; k < 6; k++) order[i * 6 + k] = i * 4 + q[k];
            }
            var m = new Mesh { name = "Flakes", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            m.vertices = at; m.uv = corner; m.uv2 = own; m.triangles = order;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            return m;
        }

        // A surface of fine lumps that tiles: its slopes in red and green, two other noises in blue and alpha
        static Texture2D Noise()
        {
            const int n = 256;
            var random = new System.Random(11);
            var lattice = new float[64 * 64];
            for (int i = 0; i < lattice.Length; i++) lattice[i] = (float)random.NextDouble();
            float Value(float x, float y, int cells)
            {
                int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                float At(int a, int b) => lattice[(b % cells * 61 + a % cells * 7 + cells * 3) % lattice.Length];
                return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
            }
            float Fbm(int x, int y, int first) { float s = 0, a = 0.5f; for (int c = first; c <= 64; c *= 2) { s += a * Value(x * (float)c / n, y * (float)c / n, c); a *= 0.62f; } return s; }
            var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = Fbm(x, y, 16);
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n], dy = h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x];
                pixels[y * n + x] = new Color(0.5f + dx * 3, 0.5f + dy * 3, Fbm(x, y, 8) * 0.8f, Fbm((x + 77) % n, (y + 31) % n, 4) * 0.8f);
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels(pixels); t.Apply();
            return t;
        }

        // ------------------------------------------------------------------------------------------------ the snow

        /// <summary> Fresh snow, everything back to where it began </summary>
        public void Fresh()
        {
            made1 = (rim, slide, heavy);
            step = 0; owed = 0; filled = 0; held = 0;
            field.Clear();
            fox.Reset(new Vector2(-4.0f, 0.9f), 130);
            ball.Reset(new Vector2(4.0f, 0.0f), 0.11f);
            sledge.Reset(new Vector2(3.6f, 3.0f), 250);
        }

        // What happens before anyone touches anything, so that there are prints to look at
        static readonly Vector2[] Walk = { new Vector2(-2.3f, -0.55f), new Vector2(-0.9f, -1.7f), new Vector2(0.7f, -1.75f), new Vector2(1.45f, -0.85f), new Vector2(0.75f, 0.15f), new Vector2(-0.35f, 0.35f) };
        static readonly Vector2[] Rolled = { new Vector2(3.4f, -1.1f), new Vector2(2.5f, -1.65f) };
        static readonly Vector2[] Pulled = { new Vector2(2.2f, 2.3f), new Vector2(0.9f, 1.5f), new Vector2(-0.7f, 1.75f), new Vector2(-2.3f, 2.2f) };
        int walking, rolling, pulling;

        void Move(float dt)
        {
            clock += dt;
            if (step < History)
            {
                if (step == 0) walking = rolling = pulling = 0;
                if (!fox.target.HasValue && walking < Walk.Length) fox.target = Walk[walking++];
                var b = Rolled[rolling];
                ball.Roll(b, dt * 0.55f);
                if (Vector2.Distance(b, new Vector2(ball.position.x, ball.position.z)) < 0.05f && rolling + 1 < Rolled.Length) rolling++;
                var h = Pulled[pulling];
                sledge.Pull(h, dt * 0.45f);
                if (Vector2.Distance(h, new Vector2(sledge.position.x, sledge.position.z)) < 0.95f && pulling + 1 < Pulled.Length) pulling++;
            }
            else if (held == 1) ball.Roll(hand, dt);
            else if (held == 2) sledge.Pull(hand, dt);
            bool free = step >= History;
            obstacles[obstacles.Count - 2] = new Vector3(ball.position.x, ball.position.z, free ? ball.radius + 0.1f : -9);
            obstacles[obstacles.Count - 1] = new Vector3(sledge.position.x, sledge.position.z, free ? 0.45f : -9);
            fox.Step(dt, free);
        }

        /// <summary> One step of the whole thing </summary>
        public void Advance(float dt)
        {
            Move(dt);
            fox.Build();
            ballThing.SetPositionAndRotation(ball.position, ball.turn); ballThing.localScale = Vector3.one * ball.radius;
            sledgeThing.SetPositionAndRotation(sledge.position, Quaternion.Euler(0, sledge.yaw, 0));
            field.RestAngle = restAngle;
            field.Look(new[] { fox.mesh, ball.mesh, sledge.mesh }, new[] { Matrix4x4.identity, ball.Matrix, sledge.Matrix }, new[] { false, true, false }, 0);
            field.Step(rim ? Push : 0, slide);
            // New snow, laid a millimetre at a time: less than that is lost in a half float
            filled += dt * (heavy ? HeavyRate : FillRate) * snowfall;
            if (filled >= 0.001f) { field.Fill(filled); filled = 0; }
            step++;
        }

        public void Run(int steps) { for (int i = 0; i < steps; i++) Advance(Tick); }

        // ------------------------------------------------------------------------------------------------ frame

        void Update()
        {
            if (!Application.isPlaying) return;
            Mouse();
        }

        void LateUpdate()
        {
            if (field == null) return;
            if (made1 != (rim, slide, heavy)) { Fresh(); if (!Application.isPlaying) Run(History); }
            if (field.Lost) Fresh();
            if (Application.isPlaying)
            {
                // The history is run fast, a few steps each frame
                if (step < History) Run(Mathf.Min(12, History - step));
                else
                {
                    owed = Mathf.Min(owed + Time.deltaTime, Tick * 3);
                    while (owed >= Tick) { Advance(Tick); owed -= Tick; }
                }
            }
            // In the editor the snow stands as the history left it
            Ready();
        }

        /// <summary> Everything the picture needs from this frame. Public so that pictures can be taken without playing </summary>
        public void Ready()
        {
            Shader.SetGlobalVector("_SunDir", SunDirection);
            Shader.SetGlobalVector("_SnowFlags", new Vector4(inner ? 1 : 0, heightMap ? 1 : 0, decal ? 1 : 0, restAngle));
            Shader.SetGlobalVector("_WindowAt", SnowPlace.WindowAt);
            Shader.SetGlobalVector("_WindowOut", SnowPlace.WindowOut);
            var eye = cam.transform.position;
            for (int k = 0; k < tiles.Length; k++)
            {
                var o = tiles[k].transform.position;
                float dx = Mathf.Max(0, Mathf.Max(o.x - eye.x, eye.x - o.x - TileSize)), dz = Mathf.Max(0, Mathf.Max(o.z - eye.z, eye.z - o.z - TileSize));
                float d = Mathf.Sqrt(dx * dx + dz * dz + eye.y * eye.y);
                bool inField = o.x < SnowField.Half && o.x + TileSize > -SnowField.Half && o.z < SnowField.Half && o.z + TileSize > -SnowField.Half;
                int level = !inField ? (d < 14 ? 2 : 3) : d < 6.5f ? 0 : d < 11 ? 1 : 2;
                tiles[k].GetComponent<MeshFilter>().sharedMesh = grids[level];
            }
        }

        void OnPreRender()
        {
            if (field == null) return;
            fox.Build();
            DrawShadow();
        }

        void DrawShadow()
        {
            var middle = new Vector3(0, 0, 3);
            var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(middle + SunDirection * 40, Quaternion.LookRotation(-SunDirection), Vector3.one).inverse;
            var lens = Matrix4x4.Ortho(-11, 11, -6, 6, 1, 90);
            sunPass.Clear();
            sunPass.SetRenderTarget(shadow);
            sunPass.ClearRenderTarget(true, true, new Color(1000, 0, 0, 0));
            sunPass.SetViewProjectionMatrices(view, lens);
            sunPass.DrawMesh(place, Matrix4x4.identity, thingsMat, 0, 1);
            skinned.SetFloat("_Skinned", 1);
            sunPass.DrawMesh(fox.mesh, Matrix4x4.identity, thingsMat, 0, 1, skinned);
            sunPass.DrawMesh(ball.mesh, ball.Matrix, thingsMat, 0, 1);
            sunPass.DrawMesh(sledge.mesh, sledge.Matrix, thingsMat, 0, 1);
            Graphics.ExecuteCommandBuffer(sunPass);
            Shader.SetGlobalTexture("_SnowShadow", shadow);
            Shader.SetGlobalMatrix("_SnowShadowAt", lens * view);
        }

        void OnRenderObject()
        {
            if (Camera.current != cam || field == null) return;
            var ahead = cam.transform.position + cam.transform.forward * 5;
            flakeMat.SetVector("_Box", new Vector4(14, 6, 14, Application.isPlaying ? Time.time : 3));
            flakeMat.SetVector("_BoxAt", new Vector4(ahead.x, Mathf.Max(2.6f, ahead.y), ahead.z, 0.0085f));
            if (!heightMap && flakeMat.SetPass(0)) Graphics.DrawMeshNow(heavy ? flakeMany : flakeFew, Matrix4x4.identity);
        }

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            var chain = new List<RenderTexture>();
            var last = from;
            for (int i = 0; i < 5; i++)
            {
                var next = RenderTexture.GetTemporary(Mathf.Max(1, from.width >> (i + 1)), Mathf.Max(1, from.height >> (i + 1)), 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(last, next, postMat, 0);
                chain.Add(next); last = next;
            }
            for (int i = chain.Count - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], postMat, 1);
            postMat.SetTexture("_Glow", chain[0]);
            postMat.SetFloat("_Map", heightMap ? 1 : 0);
            Graphics.Blit(from, to, postMat, 2);
            foreach (var t in chain) RenderTexture.ReleaseTemporary(t);
        }

        // ------------------------------------------------------------------------------------------------ hands

        bool OnLand(Ray ray, out Vector3 point)
        {
            point = Vector3.zero;
            if (ray.direction.y > -0.02f) return false;
            float t = -ray.origin.y / ray.direction.y;
            for (int i = 0; i < 4; i++) { point = ray.GetPoint(t); t += (SnowPlace.Land(point.x, point.z) - point.y) / ray.direction.y; }
            point = ray.GetPoint(t);
            return true;
        }

        void Mouse()
        {
            if (Input.GetMouseButtonDown(0)) Press(Input.mousePosition);
            if (Input.GetMouseButtonUp(0)) held = 0;
            if (held != 0) Drag(Input.mousePosition);
        }

        /// <summary> Whether a panel is under this point of the screen, in pixels from its bottom left </summary>
        public bool OnPanel(Vector2 pixel)
        {
            float scale = Mathf.Max(1f, Screen.height / 1000f);
            var m = new Vector2(pixel.x, Screen.height - pixel.y) / scale;
            var info = FindFirstObjectByType<DemoInfo>();
            var variants = FindFirstObjectByType<DemoVariantSwitcher>();
            return panel.Contains(m) || (info != null && (info.PanelRect.Contains(m) || info.NavigationRect.Contains(m))) || (variants != null && variants.PanelRect.Contains(m));
        }

        /// <summary> The button goes down: on the ball or the sledge it takes hold of it, on the snow it calls the fox </summary>
        public void Press(Vector2 pixel)
        {
            if (Replaying || OnPanel(pixel)) return;
            var ray = cam.ScreenPointToRay(pixel);
            bool hit = OnLand(ray, out var at);
            float along = Vector3.Dot(ball.position - ray.origin, ray.direction);
            if (along > 0 && Vector3.Distance(ray.GetPoint(along), ball.position) < ball.radius + 0.07f) held = 1;
            else if (hit && Vector2.Distance(new Vector2(at.x, at.z), new Vector2(sledge.position.x, sledge.position.z)) < 0.55f) held = 2;
            else if (hit) fox.target = Vector2.ClampMagnitude(new Vector2(at.x, at.z), 5);
            if (held == 1) hand = new Vector2(ball.position.x, ball.position.z);
            if (held == 2) hand = new Vector2(sledge.position.x, sledge.position.z);
        }

        /// <summary> What is held goes towards the point of the snow under the pointer </summary>
        public void Drag(Vector2 pixel)
        {
            if (held != 0 && OnLand(cam.ScreenPointToRay(pixel), out var p)) hand = Vector2.ClampMagnitude(new Vector2(p.x, p.z), 5.3f);
        }

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            Vector2 screen = DemoUI.BeginScaled();
            panel = new Rect(screen.x - 314, 14, 300, 190);
            GUILayout.BeginArea(panel, DemoUI.PanelStyle);
            GUILayout.Label(Replaying ? "Walking the snow in..." : "The snow", DemoUI.H2);
            GUILayout.Space(8);
            snowfall = Slider("Snowfall", snowfall, 0, 4, "×" + snowfall.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            restAngle = Slider("Rest angle", restAngle, 30, 70, restAngle.ToString("0") + "°");
            GUILayout.Space(6);
            GUILayout.Label("Click the snow: the fox walks there\nDrag the ball or the sledge", DemoUI.Small);
            GUILayout.Space(8);
            if (GUILayout.Button("Fresh snow", DemoUI.ButtonStyle, GUILayout.Height(28))) Fresh();
            GUILayout.EndArea();
        }

        static float Slider(string name, float value, float min, float max, string shown)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(22));
            GUILayout.Label(name, DemoUI.Small, GUILayout.Width(70));
            var r = GUILayoutUtility.GetRect(140, 18, GUILayout.ExpandWidth(true));
            r.y += 3;
            value = GUI.HorizontalSlider(r, value, min, max);
            GUILayout.Label(shown, DemoUI.Small, GUILayout.Width(36));
            GUILayout.EndHorizontal();
            return value;
        }
    }
}
