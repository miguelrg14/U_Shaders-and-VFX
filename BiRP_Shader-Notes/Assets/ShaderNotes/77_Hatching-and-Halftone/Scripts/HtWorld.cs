using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// A lighthouse on its rock in a storm, a steam launch, the sea and the sky, built in code. Every vertex carries two
    /// coordinates along its surface, in world units: the lines of the print run where the first one is constant and cross
    /// lines follow the second, so they bend with the form and stay on it
    /// </summary>
    public sealed class HtWorld
    {
        public Mesh mesh, card;
        public int Triangles { get; private set; }

        public static readonly Vector3 Lamp = new Vector3(8.2f, 14.55f, 0);
        /// <summary> The mouth of the funnel, in the space of the launch </summary>
        public static readonly Vector3 Funnel = new Vector3(-0.4f, 3.75f, 0);

        public const int Solid = 0, Sky = 1, Water = 2, Launch = 3, Smoke = 4, Glow = 5, Gull = 6, Flat = 7;
        // Ids tell which outlines are drawn: firm below 100, light up to 199, none above
        const int LightLines = 101, NoLines = 201;

        readonly System.Random random = new System.Random(77);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector4> info = new List<Vector4>(), extra = new List<Vector4>();
        readonly List<int> index = new List<int>();

        Color colour;
        int kind, id, firm;
        Vector4 more;

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1);

        void Use(Color c, int k = Solid, int lines = 0)
        {
            colour = c; kind = k; more = Vector4.zero;
            id = lines != 0 ? lines : (firm = firm % 99 + 1);
        }

        void Vertex(Vector3 p, Vector3 n, Vector2 ab, float open = 1)
        {
            index.Add(points.Count); points.Add(p); normals.Add(n);
            var c = colour; c.a = open;
            colours.Add(c);
            info.Add(new Vector4(ab.x, ab.y, id, kind));
            extra.Add(more);
        }

        // A flat triangle: its lines lie level on it (or run down the slope), its cross lines the other way
        void Tri(Vector3 a, Vector3 b, Vector3 c, bool down = false, float oa = 1, float ob = 1, float oc = 1)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            var up = Vector3.up - n * n.y;
            up = up.sqrMagnitude < 0.02f ? Vector3.forward : up.normalized;
            var side = Vector3.Cross(n, up);
            Vector2 At(Vector3 p) => down ? new Vector2(Vector3.Dot(p, side), Vector3.Dot(p, up)) : new Vector2(Vector3.Dot(p, up), Vector3.Dot(p, side));
            Vertex(a, n, At(a), oa); Vertex(b, n, At(b), ob); Vertex(c, n, At(c), oc);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool down = false) { Tri(a, b, c, down); Tri(a, c, d, down); }

        /// <summary> A surface of revolution: rings of the print go round it and climb with its profile </summary>
        void Revolve(Vector3 foot, (float r, float y)[] profile, int sides = 40, float open = 1)
        {
            float run = 0, widest = 0;
            foreach (var p in profile) widest = Mathf.Max(widest, p.r);
            for (int k = 0; k + 1 < profile.Length; k++)
            {
                var (r0, y0) = profile[k]; var (r1, y1) = profile[k + 1];
                float step = new Vector2(r1 - r0, y1 - y0).magnitude;
                var slope = new Vector2(y1 - y0, r0 - r1).normalized;
                for (int s = 0; s < sides; s++)
                {
                    // The seam is at the back
                    float a0 = Mathf.PI * (2f * s / sides - 1), a1 = Mathf.PI * (2f * (s + 1) / sides - 1);
                    Vector3 D(float a) => new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * -1;
                    Vector3 N(float a) => D(a) * slope.x + Vector3.up * slope.y;
                    void V(float a, float r, float y, float along) => Vertex(foot + D(a) * r + Vector3.up * y, N(a), new Vector2(foot.y + along, a * widest), open);
                    V(a0, r0, y0, run); V(a1, r0, y0, run); V(a1, r1, y1, run + step);
                    V(a0, r0, y0, run); V(a1, r1, y1, run + step); V(a0, r1, y1, run + step);
                }
                run += step;
            }
        }

        void Rod(Vector3 a, Vector3 b, float r, int sides = 5)
        {
            var along = (b - a).normalized;
            var side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var up = Vector3.Cross(along, side);
            float length = Vector3.Distance(a, b);
            for (int k = 0; k < sides; k++)
            {
                float t0 = k * Mathf.PI * 2 / sides, t1 = (k + 1) * Mathf.PI * 2 / sides;
                Vector3 d0 = side * Mathf.Cos(t0) + up * Mathf.Sin(t0), d1 = side * Mathf.Cos(t1) + up * Mathf.Sin(t1);
                void V(Vector3 p, Vector3 d, float u, float t) => Vertex(p + d * r, d, new Vector2(u, t * r));
                V(a, d0, 0, t0); V(a, d1, 0, t1); V(b, d1, length, t1);
                V(a, d0, 0, t0); V(b, d1, length, t1); V(b, d0, length, t0);
            }
        }

        void Box(Vector3 m, Vector3 s, float yaw = 0)
        {
            var turn = Matrix4x4.TRS(m, Quaternion.Euler(0, yaw, 0), Vector3.one);
            Vector3 h = s * 0.5f;
            Vector3 P(int i) => turn.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
            Quad(P(0), P(2), P(3), P(1)); Quad(P(5), P(7), P(6), P(4));
            Quad(P(4), P(6), P(2), P(0)); Quad(P(1), P(3), P(7), P(5));
            Quad(P(2), P(6), P(7), P(3)); Quad(P(4), P(0), P(1), P(5));
        }

        /// <summary> A rock: a lumpy ball of flat facets, darker in its hollows </summary>
        void Rock(Vector3 middle, Vector3 radii, int around = 11, int rings = 8)
        {
            float seed = R(0, 100);
            var p = new Vector3[around, rings + 1];
            var open = new float[around, rings + 1];
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i < around; i++)
                {
                    float a = (i + (j % 2) * 0.5f + R(-0.25f, 0.25f)) * Mathf.PI * 2 / around, t = (j + (j > 0 && j < rings ? R(-0.3f, 0.3f) : 0)) * Mathf.PI / rings;
                    var d = new Vector3(Mathf.Sin(t) * Mathf.Cos(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(a));
                    float bump = R(0.78f, 1.18f) + (Mathf.PerlinNoise(seed + d.x * 2 + d.y, seed + d.z * 2) - 0.5f) * 0.5f;
                    p[i, j] = middle + Vector3.Scale(d, radii) * bump;
                    open[i, j] = Mathf.Clamp(bump * 0.9f + 0.1f, 0.65f, 1);
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                {
                    int k = (i + 1) % around;
                    if (j > 0) Tri(p[i, j], p[k, j + 1], p[k, j], false, open[i, j], open[k, j + 1], open[k, j]);
                    if (j < rings - 1) Tri(p[i, j], p[i, j + 1], p[k, j + 1], false, open[i, j], open[i, j + 1], open[k, j + 1]);
                }
        }

        public HtWorld()
        {
            Rocks();
            Tower();
            House();
            LaunchBoat();
            Smoke_();
            Gulls();
            Sea_();
            Heavens(); // last, so that what is in front has already hidden most of it
            mesh = new Mesh { name = "Lighthouse in a storm", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetUVs(0, info); mesh.SetUVs(1, extra);
            mesh.SetTriangles(index, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
            Triangles = index.Count / 3;

            // A card one unit from the eye's point of view, for the grey ramp of the checks: it fills the view at distance 1
            card = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            var v = new[] { new Vector3(-1, -0.6f, 0), new Vector3(1, -0.6f, 0), new Vector3(1, 0.6f, 0), new Vector3(-1, 0.6f, 0) };
            card.vertices = v;
            card.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            card.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            var on = new List<Vector4>(); foreach (var q in v) on.Add(new Vector4(q.y * 36, q.x * 36, 1, Flat));
            card.SetUVs(0, on); card.SetUVs(1, new List<Vector4> { default, default, default, default });
            card.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        }

        public void Release() { Object.DestroyImmediate(mesh); Object.DestroyImmediate(card); }

        // ---------------------------------------------------------------- the rock and what stands on it

        void Rocks()
        {
            var dark = C(122, 108, 100); var warm = C(146, 124, 106);
            Use(warm); Rock(new Vector3(9.2f, -0.2f, 0.8f), new Vector3(5.6f, 3.1f, 3.8f), 15, 9);
            Use(dark); Rock(new Vector3(13.6f, -0.3f, 1.4f), new Vector3(3.6f, 3.0f, 3.2f), 12, 8);
            Use(dark); Rock(new Vector3(5.0f, -0.4f, -0.8f), new Vector3(2.6f, 2.1f, 2.3f));
            Use(warm); Rock(new Vector3(7.6f, 0.2f, -2.5f), new Vector3(2.2f, 1.6f, 1.6f));
            Use(dark); Rock(new Vector3(11.8f, -0.2f, -2.4f), new Vector3(2.5f, 1.9f, 1.8f));
            Use(dark); Rock(new Vector3(16.8f, -0.4f, -1.2f), new Vector3(2.8f, 2.3f, 2.4f));
            Use(warm); Rock(new Vector3(3.0f, -0.4f, -2.6f), new Vector3(1.2f, 1.1f, 1.0f), 9, 6);
            Use(dark); Rock(new Vector3(1.6f, -0.3f, -0.6f), new Vector3(0.7f, 0.8f, 0.7f), 8, 6);
            // Teeth of rock near the eye, to frame the picture
            Use(C(84, 72, 72)); Rock(new Vector3(15.4f, -0.7f, -13.5f), new Vector3(2.8f, 2.2f, 2.2f));
            Use(C(84, 72, 72)); Rock(new Vector3(18.2f, -0.5f, -11.5f), new Vector3(2.4f, 3.2f, 2.2f));
            // Far off to the left, a headland
            Use(C(122, 124, 138), Solid, LightLines);
            Rock(new Vector3(-66, -2, 110), new Vector3(20, 7, 9), 22, 12);
            Rock(new Vector3(-86, -2, 112), new Vector3(22, 12, 9), 22, 12);
            Rock(new Vector3(-48, -1, 108), new Vector3(9, 3, 5), 16, 10);
        }

        void Tower()
        {
            var white = C(238, 232, 218); var red = C(196, 62, 46); var iron = C(58, 52, 60);
            var foot = new Vector3(Lamp.x, 0, Lamp.z);
            float Radius(float y) => Mathf.Lerp(2.15f, 1.42f, Mathf.InverseLerp(2.4f, 12.3f, y));
            Use(C(176, 164, 148)); Revolve(foot, new[] { (2.75f, 1.6f), (2.65f, 2.9f), (2.3f, 3.0f), (2.2f, 3.15f) });
            float[] bands = { 3.15f, 5.4f, 7.7f, 10f, 12.3f };
            for (int b = 0; b < 4; b++)
            {
                Use(b % 2 == 0 ? white : red);
                var profile = new (float, float)[5];
                for (int k = 0; k < 5; k++) { float y = Mathf.Lerp(bands[b], bands[b + 1], k / 4f); profile[k] = (Radius(y), y); }
                Revolve(foot, profile);
            }
            // Door and windows, a little proud of the wall, towards the eye and a bit to the left
            Vector3 On(float y, float turn, float out_) => foot + Quaternion.Euler(0, turn, 0) * Vector3.back * (Radius(y) + out_) + Vector3.up * y;
            Use(C(70, 46, 40)); Box(On(3.85f, 18, -0.04f), new Vector3(0.8f, 1.4f, 0.2f), 18);
            foreach (var (y, turn) in new[] { (6.4f, -22f), (8.8f, 12f), (11.0f, -14f) })
            {
                Use(C(232, 224, 208)); Box(On(y, turn, -0.03f), new Vector3(0.62f, 0.86f, 0.14f), turn);
                Use(iron); Box(On(y, turn, 0.02f), new Vector3(0.4f, 0.62f, 0.14f), turn);
            }
            // The gallery and its rail
            Use(iron); Revolve(foot, new[] { (1.45f, 12.0f), (2.05f, 12.35f), (2.08f, 12.62f), (1.2f, 12.66f) });
            Use(iron);
            for (int k = 0; k < 22; k++)
            {
                float a = k * Mathf.PI * 2 / 22, b = (k + 1) * Mathf.PI * 2 / 22;
                Vector3 p = foot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.96f, q = foot + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 1.96f;
                Rod(p + Vector3.up * 12.6f, p + Vector3.up * 13.45f, 0.045f, 4);
                Rod(p + Vector3.up * 13.45f, q + Vector3.up * 13.45f, 0.06f, 4);
            }
            // Lantern: glass lit from inside, in an iron frame
            Use(iron); Revolve(foot, new[] { (1.22f, 12.66f), (1.22f, 13.55f) }, 24);
            Use(C(255, 224, 134), Glow); Revolve(foot, new[] { (1.08f, 13.55f), (1.08f, 15.35f) }, 24);
            Use(iron);
            for (int k = 0; k < 9; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2 / 9;
                var p = foot + new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)) * 1.12f;
                Rod(p + Vector3.up * 13.5f, p + Vector3.up * 15.4f, 0.055f, 4);
            }
            Use(red); Revolve(foot, new[] { (1.5f, 15.35f), (1.46f, 15.52f), (1.2f, 16.0f), (0.82f, 16.4f), (0.35f, 16.65f), (0.12f, 16.72f) });
            Use(iron); Revolve(foot, new[] { (0.22f, 16.7f), (0.26f, 17.0f), (0.05f, 17.15f) }, 12);
            Rod(foot + Vector3.up * 17.1f, foot + Vector3.up * 18.1f, 0.04f);
        }

        void Gable(Vector3 m, float w, float h, float d, float rise, Color wall, Color roof)
        {
            Use(wall); Box(m + Vector3.up * h / 2, new Vector3(w, h, d));
            float x = w / 2 + 0.25f, z = d / 2 + 0.25f;
            Vector3 a = m + new Vector3(-x, h - 0.12f, -z), b = m + new Vector3(x, h - 0.12f, -z), c = m + new Vector3(x, h - 0.12f, z), e = m + new Vector3(-x, h - 0.12f, z);
            Vector3 r0 = m + new Vector3(-x, h + rise, 0), r1 = m + new Vector3(x, h + rise, 0);
            Use(roof); Quad(a, r0, r1, b, true); Quad(c, r1, r0, e, true);
            Use(wall); Tri(m + new Vector3(-w / 2, h, -d / 2), m + new Vector3(-w / 2, h, d / 2), m + new Vector3(-w / 2, h + rise - 0.15f, 0));
            Tri(m + new Vector3(w / 2, h, d / 2), m + new Vector3(w / 2, h, -d / 2), m + new Vector3(w / 2, h + rise - 0.15f, 0));
        }

        void House()
        {
            var wall = C(226, 214, 192); var roof = C(132, 62, 52);
            var at = new Vector3(13.1f, 2.1f, 0.3f);
            Gable(at, 4.6f, 2.5f, 2.9f, 1.5f, wall, roof);
            Gable(at + new Vector3(2.9f, -0.2f, 0.4f), 1.8f, 1.8f, 2.1f, 0.9f, wall, roof);
            Use(C(150, 108, 92)); Box(at + new Vector3(1.2f, 3.9f, 0), new Vector3(0.55f, 1.3f, 0.55f));
            foreach (float x in new[] { -1.35f, 0.05f, 1.45f })
            {
                Use(C(255, 214, 116), Glow); Box(at + new Vector3(x, 1.35f, -1.47f), new Vector3(0.52f, 0.72f, 0.06f));
                Use(C(70, 50, 48)); Box(at + new Vector3(x, 1.35f, -1.52f), new Vector3(0.07f, 0.72f, 0.04f)); Box(at + new Vector3(x, 1.35f, -1.52f), new Vector3(0.52f, 0.07f, 0.04f));
            }
            // A post and rail fence down to the landing
            Use(C(96, 72, 58));
            var path = new[] { new Vector3(11.2f, 2.6f, -1.8f), new Vector3(9.7f, 2.4f, -2.7f), new Vector3(8.0f, 1.75f, -3.6f), new Vector3(6.2f, 1.3f, -3.4f) };
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Rod(path[i] + Vector3.down * 0.8f, path[i] + Vector3.up * 0.7f, 0.09f);
                Rod(path[i] + Vector3.up * 0.6f, path[i + 1] + Vector3.up * 0.6f, 0.055f);
            }
            Rod(path[3] + Vector3.down * 0.8f, path[3] + Vector3.up * 0.7f, 0.09f);
        }

        // ---------------------------------------------------------------- the launch

        /// <summary> Height of the sea, as in HtScene.shader but without the slow noise in the phase </summary>
        public static float Sea(Vector2 p, float time)
        {
            var w = new[] { new Vector4(0.93f, -0.37f, 0.42f, 0.62f), new Vector4(0.55f, -0.83f, 0.71f, 0.30f) };
            float h = 0;
            for (int i = 0; i < w.Length; i++)
            {
                float phase = (w[i].x * p.x + w[i].y * p.y) * w[i].z - time * Mathf.Sqrt(9.8f * w[i].z) * 0.55f + i * 1.7f + 1.75f;
                h += w[i].w * (Mathf.Pow(Mathf.Sin(phase) * 0.5f + 0.5f, 1.7f) * 2 - 0.75f);
            }
            return h;
        }

        /// <summary> Where the launch rides at a time: up and down, and pitching with the waves under bow and stern </summary>
        public Matrix4x4 Boat(float time)
        {
            var at = new Vector3(-8.2f, 0, -6.5f);
            var turn = Quaternion.Euler(0, -14, 0);
            var bow = turn * Vector3.right * 3;
            float f = Sea(new Vector2(at.x + bow.x, at.z + bow.z), time), b = Sea(new Vector2(at.x - bow.x, at.z - bow.z), time);
            at.y = (f + b) * 0.25f + 0.22f;
            float pitch = Mathf.Atan2(f - b, 6) * Mathf.Rad2Deg * 0.55f;
            return Matrix4x4.TRS(at, turn * Quaternion.Euler(Mathf.Sin(time * 0.9f) * 3.5f, 0, pitch), Vector3.one * 1.08f);
        }

        void LaunchBoat()
        {
            var black = C(52, 44, 54); var red = C(190, 58, 44); var white = C(232, 226, 212); var wood = C(160, 112, 72);
            const int N = 22;
            // Stations from stern (x = -4) to bow: half beam at the deck, height of the deck, depth of the keel
            Vector3 S(int k, float side, float level)
            {
                float t = k / (float)N, x = -4 + 8.6f * t;
                float beam = 1.3f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t * 0.82f + 0.15f) * Mathf.PI), 0.62f) * (t > 0.99f ? 0 : 1);
                float deck = 0.85f + 0.75f * Mathf.Pow(t, 3) + 0.25f * Mathf.Pow(1 - t, 3);
                float wide = level >= 1 ? 1 : level > 0.6f ? 0.97f : level > 0.2f ? 0.8f : 0;
                float y = level >= 1 ? deck : level > 0.6f ? deck - 0.28f : level > 0.2f ? 0.05f : -0.75f;
                return new Vector3(x + (level >= 1 && t > 0.9f ? (t - 0.9f) * 3 : 0), y, side * beam * wide);
            }
            for (int k = 0; k < N; k++)
                foreach (float side in new[] { -1f, 1f })
                {
                    Use(red, Launch, 40); Quad(S(k, side, 0), S(k + 1, side, 0), S(k + 1, side, 0.4f), S(k, side, 0.4f));
                    Use(black, Launch, 41); Quad(S(k, side, 0.4f), S(k + 1, side, 0.4f), S(k + 1, side, 0.7f), S(k, side, 0.7f));
                    Use(white, Launch, 42); Quad(S(k, side, 0.7f), S(k + 1, side, 0.7f), S(k + 1, side, 1), S(k, side, 1));
                    Use(wood, Launch, 43); Tri(S(k, side, 1), S(k + 1, side, 1), new Vector3(S(k, side, 1).x, S(k, side, 1).y, 0));
                    Tri(S(k + 1, side, 1), new Vector3(S(k + 1, side, 1).x, S(k + 1, side, 1).y, 0), new Vector3(S(k, side, 1).x, S(k, side, 1).y, 0));
                    // Bulwark
                    Use(black, Launch, 44); Rod(S(k, side, 1) + Vector3.up * 0.34f, S(k + 1, side, 1) + Vector3.up * 0.34f, 0.06f, 4);
                    if (k % 3 == 0) Rod(S(k, side, 1), S(k, side, 1) + Vector3.up * 0.34f, 0.04f, 4);
                }
            Use(white, Launch, 45); Box(new Vector3(0.7f, 1.45f, 0), new Vector3(2.5f, 1.15f, 1.5f));
            Use(red, Launch, 46); Box(new Vector3(0.7f, 2.1f, 0), new Vector3(2.8f, 0.18f, 1.75f));
            Use(black, Launch, 47);
            foreach (float x in new[] { -0.05f, 0.7f, 1.45f }) Box(new Vector3(x, 1.6f, -0.76f), new Vector3(0.46f, 0.42f, 0.05f));
            Box(new Vector3(1.96f, 1.6f, 0), new Vector3(0.05f, 0.42f, 1.1f));
            var funnel = new Vector3(Funnel.x, 0, 0);
            Use(red, Launch, 48); Revolve(funnel, new[] { (0.46f, 2.1f), (0.43f, 3.2f) }, 20);
            Use(black, Launch, 49); Revolve(funnel, new[] { (0.47f, 3.2f), (0.46f, 3.72f), (0.3f, 3.74f) }, 20);
            // Revolve takes its first coordinate from the foot: the launch keeps it, the bobbing does not move the lines
            Use(wood, Launch, 50); Rod(new Vector3(2.7f, 1, 0), new Vector3(2.55f, 5.1f, 0), 0.07f);
            Rod(new Vector3(-3.2f, 1, 0), new Vector3(-3.35f, 3.4f, 0), 0.055f);
            Use(black, Launch, 51); Rod(new Vector3(2.55f, 5.05f, 0), new Vector3(4.6f, 1.75f, 0), 0.02f, 3); Rod(new Vector3(2.55f, 5.05f, 0), new Vector3(-3.35f, 3.4f, 0), 0.02f, 3);
            Use(red, Launch, 52); Tri(new Vector3(2.55f, 5.1f, 0), new Vector3(1.35f, 4.85f, 0.15f), new Vector3(2.57f, 4.6f, 0));
            // A lantern at the masthead and a lifebuoy
            Use(C(255, 214, 110), Launch, 53); Box(new Vector3(2.57f, 4.35f, 0), new Vector3(0.2f, 0.26f, 0.2f));
        }

        void Smoke_()
        {
            const int Puffs = 16;
            for (int k = 0; k < Puffs; k++)
            {
                Use(C(196, 184, 176), Smoke, LightLines + 4);
                float phase = k / (float)Puffs, seed = R(0, 50);
                const int Around = 14, Rings = 9;
                Vector3 P(int i, int j)
                {
                    float a = (i % Around) * Mathf.PI * 2 / Around, t = j * Mathf.PI / Rings;
                    var d = new Vector3(Mathf.Sin(t) * Mathf.Cos(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(a));
                    return d * (0.62f + Mathf.PerlinNoise(seed + d.x * 3.4f + d.y * 1.6f, seed + d.z * 3.4f - d.y * 1.6f) * 0.85f);
                }
                void V(int i, int j)
                {
                    var p = P(i, j);
                    more = new Vector4(p.x, p.y * 0.85f, p.z, phase);
                    Vertex(Vector3.zero, p.normalized, new Vector2(p.y + seed, i * Mathf.PI * 2 / Around - Mathf.PI));
                }
                for (int j = 0; j < Rings; j++)
                    for (int i = 0; i < Around; i++)
                    {
                        V(i, j); V(i + 1, j + 1); V(i + 1, j);
                        V(i, j); V(i, j + 1); V(i + 1, j + 1);
                    }
            }
        }

        void Gulls()
        {
            var places = new[] { new Vector3(-0.5f, 14.6f, -3), new Vector3(2.2f, 16.2f, 1), new Vector3(1.2f, 12.3f, -5), new Vector3(13.4f, 13.6f, -2), new Vector3(-4.5f, 11.6f, 4), new Vector3(15.6f, 10.4f, 3) };
            foreach (var at in places)
            {
                Use(C(244, 240, 232), Gull);
                float s = R(0.55f, 0.95f), seed = R(0, 1);
                void V(float x, float y, float z, float wing) { more = new Vector4(wing, 0, 0, seed); Vertex(at + new Vector3(x, y, z) * s, new Vector3(-0.2f, 0.7f, -0.7f).normalized, new Vector2(y * s, x * s)); }
                foreach (float side in new[] { -1f, 1f })
                {
                    V(0, 0.16f, 0, 0); V(side * 0.75f, 0.42f, 0, 0.6f * s); V(0, -0.14f, 0, 0);
                    V(side * 0.75f, 0.42f, 0, 0.6f * s); V(side * 1.7f, 0.12f, 0, 1.3f * s); V(side * 0.68f, 0.18f, 0, 0.6f * s);
                    V(side * 0.75f, 0.42f, 0, 0.6f * s); V(side * 0.68f, 0.18f, 0, 0.6f * s); V(0, -0.14f, 0, 0);
                }
            }
        }

        // ---------------------------------------------------------------- the sea and the sky

        void Sea_()
        {
            Use(C(46, 92, 112), Water, LightLines);
            var x = new List<float>(); for (float v = 0; v < 260; v += Mathf.Max(0.32f, v * 0.028f)) x.Add(v);
            var across = new List<float>(); for (int i = x.Count - 1; i > 0; i--) across.Add(-x[i]); across.AddRange(x);
            var deep = new List<float>(); for (float z = -30; z < 290; z += Mathf.Max(0.3f, (z + 25) * 0.014f)) deep.Add(z);
            int w = across.Count;
            for (int j = 0; j + 1 < deep.Count; j++)
                for (int i = 0; i + 1 < w; i++)
                {
                    Vector3 a = new Vector3(across[i], 0, deep[j]), b = new Vector3(across[i + 1], 0, deep[j]), c = new Vector3(across[i + 1], 0, deep[j + 1]), d = new Vector3(across[i], 0, deep[j + 1]);
                    foreach (var p in new[] { a, c, b, a, d, c }) Vertex(p, Vector3.up, new Vector2(p.z, p.x));
                }
        }

        void Heavens()
        {
            Use(C(112, 150, 190), Sky, NoLines);
            const int Around = 96, Up = 28; const float Radius = 420;
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / Around, e = Mathf.Lerp(-0.08f, 1.5f, j / (float)Up);
                return new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)) * Radius;
            }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Around; i++)
                    foreach (var p in new[] { P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i, j), P(i + 1, j + 1), P(i + 1, j) })
                        Vertex(p, -p.normalized, Vector2.zero);
        }
    }
}
