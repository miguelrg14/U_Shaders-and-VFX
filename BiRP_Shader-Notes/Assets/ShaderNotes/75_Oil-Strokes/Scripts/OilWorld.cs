using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary> How the strokes of a surface lie on it and behave </summary>
    public enum OilKind { Surface, Upright, Line, Water, Sky, Smoke }

    public struct OilCorner
    {
        public Vector3 p, n;
        public float sway, bob;
    }

    public struct OilFace
    {
        public OilCorner a, b, c;
        public OilMat mat;
        public OilKind kind;
        public Vector3 flow;  // direction of the strokes; zero: along the contour
        public float density, size; // how many strokes it takes and how large, against the usual
    }

    /// <summary> A thin thing (mast, rope, edge of a roof, a mark of accent): painted by strokes along a segment </summary>
    public struct OilLine
    {
        public Vector3 a, b;
        public float width, bob, sway;
        public OilMat mat;
        public OilKind kind;
    }

    /// <summary>
    /// A river town at sunset, built in code: a field with a path and a painter in front, the river with boats, a stone
    /// bridge, houses and a church on the other bank, poplars, hills and a dome of sky
    /// </summary>
    public sealed class OilWorld
    {
        public readonly List<OilFace> faces = new List<OilFace>();
        public readonly List<OilLine> lines = new List<OilLine>();
        public readonly List<Vector3> chimneys = new List<Vector3>();
        public Mesh mesh;

        System.Random random = new System.Random(75);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        // What the next faces take
        Matrix4x4 at = Matrix4x4.identity;
        OilMat mat;
        OilKind kind;
        Vector3 flow;
        float density = 1, size = 1, bob, swayBase, swayTop, swayFrom, swayTo = 1;

        void Use(OilMat m, OilKind k = OilKind.Surface, Vector3 f = default, float d = 1, float s = 1) { mat = m; kind = k; flow = f; density = d; size = s; }

        OilCorner Corner(Vector3 p, Vector3 n)
        {
            var w = at.MultiplyPoint3x4(p);
            float sway = swayTop > 0 ? Mathf.Lerp(swayBase, swayTop, Mathf.InverseLerp(swayFrom, swayTo, w.y)) : 0;
            return new OilCorner { p = w, n = at.MultiplyVector(n).normalized, sway = sway, bob = bob };
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc) =>
            faces.Add(new OilFace { a = Corner(a, na), b = Corner(b, nb), c = Corner(c, nc), mat = mat, kind = kind, flow = flow == Vector3.zero ? flow : at.MultiplyVector(flow), density = density, size = size });

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            Tri(a, b, c, n, n, n);
        }

        // Corners in order round the face, clockwise seen from the side it looks to
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        void Line(Vector3 a, Vector3 b, float width, OilMat m, OilKind k = OilKind.Line) =>
            lines.Add(new OilLine { a = at.MultiplyPoint3x4(a), b = at.MultiplyPoint3x4(b), width = width, mat = m, bob = bob, kind = k });

        void Box(Vector3 middle, Vector3 s, float yaw = 0)
        {
            var before = at;
            at = before * Matrix4x4.TRS(middle, Quaternion.Euler(0, yaw, 0), Vector3.one);
            Vector3 h = s * 0.5f;
            Vector3 P(int i) => new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            Quad(P(0), P(2), P(3), P(1)); Quad(P(5), P(7), P(6), P(4));
            Quad(P(4), P(6), P(2), P(0)); Quad(P(1), P(3), P(7), P(5));
            Quad(P(2), P(6), P(7), P(3)); Quad(P(4), P(0), P(1), P(5));
            at = before;
        }

        void Tube(Vector3 bottom, float height, float r0, float r1, int sides, float turn = 0)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = (i + turn) * Mathf.PI * 2 / sides, b = (i + 1 + turn) * Mathf.PI * 2 / sides;
                Vector3 da = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Vector3 up = Vector3.up * height;
                Tri(bottom + da * r0, bottom + up + da * r1, bottom + up + db * r1);
                if (r0 > 0) Tri(bottom + da * r0, bottom + up + db * r1, bottom + db * r0);
            }
        }

        // A lumpy spindle or ball, smooth, for leaves
        void Lump(Vector3 middle, Vector3 radii, float lumps, int around = 10, int rings = 8, float taper = 0)
        {
            float seed = R(0, 100);
            (Vector3, Vector3) P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / around, t = j * Mathf.PI / rings;
                var d = new Vector3(Mathf.Sin(t) * Mathf.Cos(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(a));
                float bump = 1 + (Mathf.PerlinNoise(seed + d.x * 2.6f + d.y * 1.9f, seed + d.z * 2.6f + d.y) - 0.5f) * lumps * 2;
                float narrow = 1 - taper * Mathf.Max(0, d.y);
                var p = middle + new Vector3(d.x * radii.x * narrow, d.y * radii.y, d.z * radii.z * narrow) * bump;
                return (p, new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized);
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                {
                    var (a, na) = P(i, j); var (b, nb) = P(i + 1, j); var (c, nc) = P(i + 1, j + 1); var (d, nd) = P(i, j + 1);
                    if (j > 0) Tri(a, c, b, na, nc, nb);
                    if (j < rings - 1) Tri(a, d, c, na, nd, nc);
                }
        }

        // ---------------------------------------------------------------- land and water

        public const float NearBank = -5.5f, FarBank = 13.5f;

        public static float Shore(float x) => NearBank + Mathf.Sin(x * 0.13f) * 1.4f + Mathf.Sin(x * 0.047f + 2) * 1.8f;

        public static float Height(float x, float z)
        {
            float shore = Shore(x);
            if (z < shore) return Mathf.Min(1.5f, (shore - z) * 0.42f - 0.05f) + (Mathf.PerlinNoise(x * 0.09f + 3, z * 0.09f) - 0.5f) * Mathf.Clamp01((shore - z) * 0.2f) * 1.1f;
            if (z < FarBank) return -0.7f;
            float h = 1.15f + Mathf.Clamp(z - 19, 0, 14) * 0.13f;
            float hill = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(33, 58, z));
            h += hill * (2.2f + Mathf.PerlinNoise(x * 0.035f + 7, z * 0.035f) * 5.5f);
            float far = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(62, 92, z));
            return h + far * (1.2f + Mathf.PerlinNoise(x * 0.025f + 1, 5) * 9 - Mathf.Max(0, 1 - Mathf.Abs(x - 6) / 30) * 3);
        }

        static float PathAt(float z) => -3.5f + Mathf.Sin(z * 0.17f) * 4.5f + (z + 20) * 0.12f;

        void Land()
        {
            float[] xs = Steps(-95, 95, 1.6f), zs = Steps(-48, 100, 1.5f);
            for (int j = 0; j < zs.Length - 1; j++)
                for (int i = 0; i < xs.Length - 1; i++)
                {
                    float x = xs[i], x1 = xs[i + 1], z = zs[j], z1 = zs[j + 1];
                    float mx = (x + x1) / 2, mz = (z + z1) / 2;
                    bool river = mz > Shore(mx) + 1 && mz < FarBank - 0.7f;
                    if (river) continue;
                    OilMat m; var k = OilKind.Surface; var f = Vector3.zero; float d = 1, s = 1;
                    float n = Mathf.PerlinNoise(mx * 0.11f + 9, mz * 0.11f + 4);
                    if (mz < 4)
                    {
                        bool path = mz < Shore(mx) - 1 && Mathf.Abs(mx - PathAt(mz)) < 1.3f;
                        if (path) { m = OilMat.Earth; f = new Vector3(0.45f, 0, 1); }
                        else if (mz < Shore(mx) - 2.6f && (n > 0.43f || mx > 9)) { m = OilMat.Wheat; f = new Vector3(0.2f, 0.15f, 1); }
                        else { m = OilMat.Grass; f = new Vector3(1, 0, 0.25f); }
                    }
                    else if (mz < 33) { m = mz < 17 ? OilMat.Earth : n > 0.52f ? OilMat.Wheat : OilMat.Grass; f = new Vector3(1, 0, 0); }
                    else if (mz < 62)
                    {
                        // Fields up the hill, in patches
                        float patch = Mathf.PerlinNoise(mx * 0.065f + 20, mz * 0.12f);
                        m = patch > 0.60f ? OilMat.Wheat : patch > 0.50f ? OilMat.Grass : OilMat.Hill;
                    }
                    else m = OilMat.FarHill;
                    Use(m, k, f, d, s);
                    Vector3 V(float px, float pz) => new Vector3(px, Height(px, pz), pz);
                    Vector3 N(float px, float pz) => new Vector3(Height(px - 0.8f, pz) - Height(px + 0.8f, pz), 1.6f, Height(px, pz - 0.8f) - Height(px, pz + 0.8f)).normalized;
                    Tri(V(x, z), V(x, z1), V(x1, z1), N(x, z), N(x, z1), N(x1, z1));
                    Tri(V(x, z), V(x1, z1), V(x1, z), N(x, z), N(x1, z1), N(x1, z));
                }

            // The quay on the far side, with its steps
            Use(OilMat.Stone, OilKind.Surface, Vector3.right);
            for (float x = -95; x < 95; x += 5) Box(new Vector3(x + 2.5f, 0.35f, FarBank), new Vector3(5.05f, 1.7f, 0.9f));
            for (int k = 0; k < 5; k++) Box(new Vector3(5.5f + k * 0.55f, 0.12f + k * 0.2f, FarBank - 0.75f), new Vector3(0.6f, 0.24f + k * 0.4f, 0.8f));
            for (float x = -40; x < 40; x += 1.9f) Line(new Vector3(x, 1.22f, FarBank - 0.47f), new Vector3(x + 1.7f, 1.22f, FarBank - 0.47f), 0.13f, OilMat.Cream);

            // Water, flat
            Use(OilMat.Water, OilKind.Water, Vector3.right, 1.9f, 0.72f);
            for (float z = -9; z < 14; z += 1.5f)
                for (float x = -95; x < 95; x += 2.5f)
                {
                    if (z + 1.5f < Shore(x + 1.25f) - 0.5f) continue;
                    Vector3 a = new Vector3(x, 0, z), b = new Vector3(x, 0, z + 1.5f), c = new Vector3(x + 2.5f, 0, z + 1.5f), d = new Vector3(x + 2.5f, 0, z);
                    Quad(a, b, c, d);
                }
        }

        static float[] Steps(float from, float to, float fine)
        {
            var list = new List<float>();
            for (float v = from; v < to; v += fine * (1 + Mathf.Max(0, Mathf.Abs(v) - 30) / 30)) list.Add(v);
            list.Add(to);
            return list.ToArray();
        }

        // ---------------------------------------------------------------- town

        void Window(Vector3 on, Vector3 across, float w, float h, bool lit)
        {
            Use(lit ? OilMat.LitWindow : OilMat.DarkWindow, OilKind.Surface, Vector3.up, 1.4f, 0.55f);
            Vector3 a = on - across * w / 2, b = a + Vector3.up * h, c = b + across * w, d = a + across * w;
            Quad(a, b, c, d);
            Line(on + Vector3.up * 0.02f, on + Vector3.up * h, w * 0.75f, lit ? OilMat.LitWindow : OilMat.DarkWindow);
        }

        void House(float x, float z, float w, float h, float d, float yaw, OilMat wall, OilMat roof, bool chimney, float y = -1)
        {
            if (y < 0) y = Height(x, z) - 0.1f;
            var before = at;
            at = before * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one);
            Use(wall, OilKind.Surface, Vector3.up, 1.9f, 0.72f);
            Box(new Vector3(0, h / 2, 0), new Vector3(w, h, d));
            float rise = d * 0.42f, over = 0.28f;
            float hw = w / 2, hd = d / 2;
            // Gables
            Tri(new Vector3(-hw, h, -hd), new Vector3(-hw, h, hd), new Vector3(-hw, h + rise, 0), Vector3.left, Vector3.left, Vector3.left);
            Tri(new Vector3(hw, h, -hd), new Vector3(hw, h + rise, 0), new Vector3(hw, h, hd), Vector3.right, Vector3.right, Vector3.right);
            Vector3 r0 = new Vector3(-hw - over, h + rise + 0.05f, 0), r1 = new Vector3(hw + over, h + rise + 0.05f, 0);
            Vector3 e0 = new Vector3(-hw - over, h - 0.12f, -hd - over), e1 = new Vector3(hw + over, h - 0.12f, -hd - over);
            Vector3 f0 = new Vector3(-hw - over, h - 0.12f, hd + over), f1 = new Vector3(hw + over, h - 0.12f, hd + over);
            Use(roof, OilKind.Surface, new Vector3(0, -rise, -hd), 2.1f, 0.68f);
            Quad(e0, r0, r1, e1);
            flow = at.MultiplyVector(new Vector3(0, -rise, hd)); // the other slope runs the other way
            flow = new Vector3(0, -rise, hd);
            Quad(f1, r1, r0, f0);
            // Found edges: ridge, eaves and the lit corner
            Line(r0, r1, 0.17f, OilMat.Ochre);
            Line(new Vector3(-hw, 0.1f, -hd - 0.02f), new Vector3(-hw, h - 0.2f, -hd - 0.02f), 0.11f, OilMat.RoofSlate);
            Line(new Vector3(-hw, 0.08f, -hd - 0.05f), new Vector3(hw, 0.08f, -hd - 0.05f), 0.12f, OilMat.RoofSlate);
            Line(e0, r0, 0.11f, OilMat.Cream);
            Line(e0 + Vector3.down * 0.05f, e1 + Vector3.down * 0.05f, 0.15f, OilMat.RoofSlate);
            Line(new Vector3(hw, 0.3f, -hd), new Vector3(hw, h - 0.2f, -hd), 0.13f, OilMat.Sail);
            int floors = Mathf.Max(1, Mathf.FloorToInt(h / 1.25f)), across = Mathf.Max(1, Mathf.FloorToInt(w / 1.15f));
            for (int f = 0; f < floors; f++)
                for (int k = 0; k < across; k++)
                {
                    float wx = -hw + (k + 0.5f) * w / across;
                    if (f == 0 && k == across / 2) { Use(OilMat.BluePaint, OilKind.Surface, Vector3.up, 1.4f, 0.55f); Quad(new Vector3(wx - 0.26f, 0, -hd - 0.03f), new Vector3(wx - 0.26f, 0.9f, -hd - 0.03f), new Vector3(wx + 0.26f, 0.9f, -hd - 0.03f), new Vector3(wx + 0.26f, 0, -hd - 0.03f)); continue; }
                    Window(new Vector3(wx, 0.35f + f * 1.2f, -hd - 0.03f), Vector3.right, 0.36f, 0.55f, R(0, 1) < 0.28f);
                }
            Window(new Vector3(hw + 0.03f, 0.5f, 0), Vector3.forward, 0.4f, 0.6f, R(0, 1) < 0.35f);
            if (chimney)
            {
                Use(OilMat.RoofRed, OilKind.Surface, Vector3.up, 1.2f, 0.6f);
                Box(new Vector3(w * 0.25f, h + rise * 0.85f, d * 0.12f), new Vector3(0.36f, 0.9f, 0.36f));
                chimneys.Add(at.MultiplyPoint3x4(new Vector3(w * 0.25f, h + rise * 0.85f + 0.55f, d * 0.12f)));
            }
            at = before;
        }

        void Town()
        {
            var walls = new[] { OilMat.Cream, OilMat.Ochre, OilMat.Rose, OilMat.Cream, OilMat.White };
            // Front row along the quay: x, width, height
            float[,] row = { { -15, 3.2f, 2.5f }, { -11.4f, 2.6f, 3.4f }, { -8.2f, 3.0f, 2.3f }, { 0.6f, 3.4f, 2.8f }, { 4.4f, 2.5f, 3.6f }, { 9.6f, 3.6f, 2.4f }, { 13.6f, 2.6f, 3.0f }, { -26, 3.4f, 2.4f }, { -31, 3, 3 }, { 31, 3.4f, 2.6f } };
            for (int i = 0; i < row.GetLength(0); i++)
                House(row[i, 0], 17.6f + R(-0.5f, 0.8f), row[i, 1], row[i, 2], R(2.4f, 3), R(-9, 9) + (i % 3 == 0 ? 24 : 0), walls[(i * 2 + 1) % walls.Length], i % 4 == 2 ? OilMat.RoofSlate : OilMat.RoofRed, i % 3 != 1);
            // Second and third rows, up the rise
            float[,] back = { { -13, 22.5f }, { -7.6f, 23.5f }, { 1.8f, 22.5f }, { 7, 23.8f }, { 11.8f, 22 }, { -18.5f, 24 }, { -10.5f, 28.5f }, { -2, 29 }, { 4.5f, 29.5f }, { 15.5f, 27 }, { -24, 29 }, { 23, 30 } };
            for (int i = 0; i < back.GetLength(0); i++)
                House(back[i, 0], back[i, 1], R(2.6f, 3.6f), R(2.2f, 3.2f), R(2.4f, 3), R(-28, 28), walls[(i + 2) % walls.Length], i % 5 == 3 ? OilMat.RoofSlate : OilMat.RoofRed, i % 2 == 0);

            // The church
            float cx = -3.8f, cz = 21.5f, y = Height(cx, cz) - 0.2f;
            House(cx + 0.4f, cz + 3.6f, 3.6f, 3.6f, 5.2f, 0, OilMat.Cream, OilMat.RoofSlate, false, y);
            var before = at;
            at = Matrix4x4.TRS(new Vector3(cx, y, cz), Quaternion.Euler(0, 16, 0), Vector3.one);
            Use(OilMat.Cream, OilKind.Surface, Vector3.up, 2.2f, 0.65f);
            Box(new Vector3(0, 3.6f, 0), new Vector3(2.3f, 7.2f, 2.3f));
            Use(OilMat.Stone, OilKind.Surface, Vector3.right, 1.1f, 0.7f);
            Box(new Vector3(0, 7.35f, 0), new Vector3(2.65f, 0.34f, 2.65f));
            Box(new Vector3(0, 4.9f, 0), new Vector3(2.45f, 0.2f, 2.45f));
            Use(OilMat.RoofSlate, OilKind.Surface, new Vector3(0, -1, 0), 2.4f, 0.65f);
            Tube(new Vector3(0, 7.5f, 0), 4.6f, 1.72f, 0, 4, 0.5f);
            foreach (var s in new[] { new Vector3(-1.2f, 7.5f, -1.2f), new Vector3(1.2f, 7.5f, -1.2f), new Vector3(1.2f, 7.5f, 1.2f) }) Line(s, new Vector3(0, 12.1f, 0), 0.17f, OilMat.RoofSlate);
            Line(new Vector3(0, 12, 0), new Vector3(0, 12.9f, 0), 0.1f, OilMat.LitWindow);
            Line(new Vector3(-0.28f, 12.55f, 0), new Vector3(0.28f, 12.55f, 0), 0.1f, OilMat.LitWindow);
            Window(new Vector3(0, 5.45f, -1.18f), Vector3.right, 0.6f, 1.25f, false);
            Window(new Vector3(1.18f, 5.45f, 0), Vector3.forward, 0.6f, 1.25f, false);
            Window(new Vector3(0, 2.4f, -1.18f), Vector3.right, 0.45f, 0.9f, true);
            Line(new Vector3(1.16f, 0.2f, -1.16f), new Vector3(1.16f, 7.1f, -1.16f), 0.16f, OilMat.Sail);
            at = before;
        }

        // ---------------------------------------------------------------- bridge

        void Bridge()
        {
            Vector3 from = new Vector3(-23.5f, 0, -9), to = new Vector3(-15.5f, 0, 14.6f);
            Vector3 along = (to - from).normalized, side = Vector3.Cross(Vector3.up, along).normalized;
            float length = Vector3.Distance(from, to), half = 1.35f;
            float Under(float t)
            {
                foreach (var (mid, wide, high) in new[] { (0.22f, 0.11f, 1.35f), (0.5f, 0.14f, 1.75f), (0.79f, 0.11f, 1.35f) })
                {
                    float u = (t - mid) / wide;
                    if (Mathf.Abs(u) < 1) return Mathf.Sqrt(1 - u * u) * high;
                }
                return -0.6f;
            }
            float Deck(float t) => 1.65f + Mathf.Sin(t * Mathf.PI) * 0.85f;
            const int N = 64;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)N, u = (i + 1) / (float)N;
                Vector3 a = from + along * (t * length), b = from + along * (u * length);
                foreach (float s in new[] { -1f, 1f })
                {
                    var o = side * half * s;
                    Use(OilMat.Stone, OilKind.Surface, along, 1.1f, 0.85f);
                    Vector3 p0 = a + o + Vector3.up * Under(t), p1 = a + o + Vector3.up * Deck(t), p2 = b + o + Vector3.up * Deck(u), p3 = b + o + Vector3.up * Under(u);
                    if (s < 0) Quad(p3, p2, p1, p0); else Quad(p0, p1, p2, p3);
                    Line(a + o + Vector3.up * (Deck(t) + 0.5f), b + o + Vector3.up * (Deck(u) + 0.5f), 0.24f, OilMat.Cream);
                    if (i % 4 == 0) Line(a + o + Vector3.up * Deck(t), a + o + Vector3.up * (Deck(t) + 0.5f), 0.2f, OilMat.Stone);
                    float m = Under((t + u) / 2);
                    if (m > 0) Line(a + o * 1.03f + Vector3.up * (Under(t) + 0.1f), b + o * 1.03f + Vector3.up * (Under(u) + 0.1f), 0.2f, s > 0 ? OilMat.Ochre : OilMat.Cream);
                }
                Use(OilMat.Earth, OilKind.Surface, along);
                Quad(a - side * half + Vector3.up * Deck(t), b - side * half + Vector3.up * Deck(u), b + side * half + Vector3.up * Deck(u), a + side * half + Vector3.up * Deck(t));
                if (Under((t + u) / 2) > 0)
                {
                    Use(OilMat.RoofSlate, OilKind.Surface, side);
                    Quad(a - side * half + Vector3.up * Under(t), a + side * half + Vector3.up * Under(t), b + side * half + Vector3.up * Under(u), b - side * half + Vector3.up * Under(u));
                }
            }
            // Two walkers on the bridge
            Figure(from + along * length * 0.55f + Vector3.up * (Deck(0.55f)) + side * 0.4f, 0.75f, OilMat.RedPaint, 30);
            Figure(from + along * length * 0.61f + Vector3.up * (Deck(0.61f)) + side * 0.3f, 0.65f, OilMat.Cloth, -20);
        }

        // ---------------------------------------------------------------- boats and people

        void Figure(Vector3 foot, float scale, OilMat coat, float yaw)
        {
            var before = at;
            at = before * Matrix4x4.TRS(foot, Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
            Use(OilMat.Wood, OilKind.Upright, Vector3.up, 1, 0.5f);
            Line(new Vector3(-0.12f, 0, 0), new Vector3(-0.08f, 0.62f, 0), 0.16f * scale, OilMat.RoofSlate);
            Line(new Vector3(0.14f, 0, 0), new Vector3(0.06f, 0.62f, 0), 0.16f * scale, OilMat.RoofSlate);
            Use(coat, OilKind.Surface, Vector3.up, 2, 0.45f);
            Tube(new Vector3(0, 0.55f, 0), 0.72f, 0.27f, 0.17f, 8);
            Line(new Vector3(0, 0.6f, -0.2f), new Vector3(0, 1.28f, -0.15f), 0.3f * scale, coat);
            Use(OilMat.Skin, OilKind.Surface, default, 2, 0.4f);
            Lump(new Vector3(0, 1.45f, 0), Vector3.one * 0.15f, 0, 7, 5);
            Line(new Vector3(-0.07f, 1.44f, -0.15f), new Vector3(0.09f, 1.44f, -0.15f), 0.19f * scale, OilMat.Skin);
            // A straw hat
            Line(new Vector3(-0.3f, 1.57f, -0.02f), new Vector3(0.3f, 1.57f, -0.02f), 0.11f * scale, OilMat.Wheat);
            Line(new Vector3(-0.13f, 1.66f, -0.02f), new Vector3(0.13f, 1.66f, -0.02f), 0.14f * scale, OilMat.Wheat);
            at = before;
        }

        void Painter()
        {
            float x = 6.6f, z = -15f, y = Height(x, z);
            Figure(new Vector3(x, y - 0.05f, z), 1.35f, OilMat.Cloth, 20);
            var foot = new Vector3(x + 1.15f, y, z + 0.35f);
            foreach (var leg in new[] { new Vector3(-0.45f, 0, -0.1f), new Vector3(0.45f, 0, -0.1f), new Vector3(0, 0, 0.5f) }) Line(foot + leg, foot + Vector3.up * 1.75f, 0.09f, OilMat.Wood);
            Use(OilMat.White, OilKind.Surface, Vector3.right, 2.5f, 0.45f);
            Vector3 a = foot + new Vector3(-0.48f, 0.85f, -0.1f), b = a + Vector3.up * 0.75f, c = b + Vector3.right * 0.96f, d = a + Vector3.right * 0.96f;
            Quad(a, b, c, d);
            Line(a + new Vector3(0.1f, 0.2f, -0.03f), d + new Vector3(-0.1f, 0.22f, -0.03f), 0.18f, OilMat.BluePaint);
            Line(a + new Vector3(0.2f, 0.45f, -0.03f), d + new Vector3(-0.3f, 0.5f, -0.03f), 0.16f, OilMat.Ochre);
            Line(new Vector3(x + 0.25f, y + 1.45f, z), a + new Vector3(0.15f, 0.4f, -0.05f), 0.11f, OilMat.Cloth);
        }

        // A hull loft from a few sections; a mast with sails or a person at the oars
        void Boat(Vector3 place, float yaw, float length, OilMat paint, int sails, OilMat cloth, float phase)
        {
            var before = at;
            at = Matrix4x4.TRS(place, Quaternion.Euler(0, yaw, 0), Vector3.one);
            bob = phase;
            float beam = length * 0.17f;
            const int N = 10;
            Vector3 Rail(float t, float s) => new Vector3((t - 0.5f) * length, 0.34f + length * 0.06f * Mathf.Pow(Mathf.Abs(t - 0.45f) * 2, 2.2f), s * beam * Mathf.Pow(Mathf.Sin(Mathf.Clamp(t * 0.93f + 0.035f, 0, 1) * Mathf.PI), 0.7f));
            Vector3 Keel(float t, float s) { var r = Rail(t, s); return new Vector3(r.x * 0.86f, -0.05f, r.z * 0.45f); }
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)N, u = (i + 1f) / N;
                foreach (float s in new[] { -1f, 1f })
                {
                    Use(paint, OilKind.Surface, Vector3.right, 1.5f, 0.7f);
                    if (s > 0) Quad(Keel(u, s), Rail(u, s), Rail(t, s), Keel(t, s)); else Quad(Keel(t, s), Rail(t, s), Rail(u, s), Keel(u, s));
                    Line(Rail(t, s), Rail(u, s), 0.13f, OilMat.White);
                    Line(Keel(t, s) + Vector3.up * 0.09f, Keel(u, s) + Vector3.up * 0.09f, 0.1f, OilMat.RoofSlate);
                }
                Use(OilMat.Wood, OilKind.Surface, Vector3.right, 1.4f, 0.7f);
                Quad(Rail(t, -1) + Vector3.down * 0.1f, Rail(t, 1) + Vector3.down * 0.1f, Rail(u, 1) + Vector3.down * 0.1f, Rail(u, -1) + Vector3.down * 0.1f);
            }
            if (sails > 0)
            {
                float mast = length * 1.05f, mx = length * 0.06f;
                Line(new Vector3(mx, 0.3f, 0), new Vector3(mx, mast + 0.3f, 0), 0.11f, OilMat.Wood);
                Line(new Vector3(mx, 0.85f, 0), new Vector3(mx - length * 0.52f, 0.8f, 0.2f), 0.09f, OilMat.Wood);
                Sail(new Vector3(mx, mast + 0.15f, 0), new Vector3(mx - 0.05f, 0.95f, 0), new Vector3(mx - length * 0.52f, 0.95f, 0.25f), cloth, 0.42f);
                if (sails > 1) Sail(new Vector3(mx + 0.05f, mast * 0.88f, 0), new Vector3(length * 0.47f, 0.65f, 0.05f), new Vector3(mx + 0.1f, 0.95f, 0.3f), OilMat.Sail, 0.25f);
                Line(new Vector3(mx, mast + 0.3f, 0), new Vector3(mx - 0.55f, mast + 0.2f, 0.05f), 0.15f, OilMat.RedPaint);
                Line(new Vector3(mx, mast + 0.25f, 0), new Vector3(length * 0.48f, 0.55f, 0), 0.04f, OilMat.Wood);
            }
            Figure(new Vector3(-length * 0.28f, 0.1f, 0), 0.6f, sails > 0 ? OilMat.RedPaint : OilMat.White, 90);
            if (sails == 0)
                foreach (float s in new[] { -1f, 1f }) Line(new Vector3(-length * 0.2f, 0.75f, s * beam * 0.6f), new Vector3(-length * 0.05f, 0.02f, s * beam * 2.8f), 0.08f, OilMat.Wood);
            bob = 0;
            at = before;
        }

        // A sail filled by the wind: a triangle that bellies out
        void Sail(Vector3 top, Vector3 tack, Vector3 clew, OilMat cloth, float belly)
        {
            var out_ = Vector3.Cross(clew - tack, top - tack).normalized;
            if (out_.z < 0) out_ = -out_;
            const int N = 6;
            Vector3 P(int i, int j)
            {
                float v = i / (float)N, u = j / (float)N;
                var a = Vector3.Lerp(tack, top, v); var b = Vector3.Lerp(clew, top, v);
                return Vector3.Lerp(a, b, u) + out_ * (Mathf.Sin(u * Mathf.PI) * Mathf.Sin(Mathf.Clamp01(v * 0.85f + 0.12f) * Mathf.PI) * belly);
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    Use(i == 2 && cloth == OilMat.RedPaint ? OilMat.Ochre : cloth, OilKind.Surface, top - tack, 1.6f, 0.75f);
                    if (i == N - 1) Tri(P(i, j), P(i + 1, j), P(i, j + 1));
                    else Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
                }
            for (int i = 0; i < N; i++) Line(P(i, N), P(i + 1, N), 0.09f, OilMat.Sail);
        }

        // ---------------------------------------------------------------- trees and small things

        void Poplar(float x, float z, float h)
        {
            float y = Height(x, z);
            swayBase = 0; swayTop = 0.34f; swayFrom = y + 1; swayTo = y + h;
            Use(OilMat.Wood, OilKind.Surface, Vector3.up, 1, 0.6f);
            Tube(new Vector3(x, y - 0.1f, z), 1.2f, 0.18f, 0.12f, 6);
            Use(OilMat.Poplar, OilKind.Upright, Vector3.up, 1.15f, 0.95f);
            Lump(new Vector3(x, y + h * 0.54f, z), new Vector3(h * 0.105f, h * 0.48f, h * 0.105f), 0.2f, 10, 10, 0.55f);
            swayTop = 0;
        }

        void Tree(float x, float z, float r, OilMat leaves, float y = -100)
        {
            if (y < -50) y = Height(x, z);
            swayBase = 0; swayTop = 0.2f; swayFrom = y + r * 0.5f; swayTo = y + r * 2.5f;
            Use(OilMat.Wood, OilKind.Surface, Vector3.up, 1, 0.6f);
            Tube(new Vector3(x, y - 0.2f, z), r * 1.1f, r * 0.14f, r * 0.08f, 6);
            Use(leaves, OilKind.Surface, default, 1.05f, 0.95f);
            Lump(new Vector3(x, y + r * 1.55f, z), new Vector3(r, r * 0.82f, r), 0.28f);
            for (int k = 0; k < 3; k++)
            {
                float a = R(0, 6.28f);
                Lump(new Vector3(x + Mathf.Cos(a) * r * 0.75f, y + r * R(1.05f, 1.9f), z + Mathf.Sin(a) * r * 0.75f), Vector3.one * r * R(0.45f, 0.62f), 0.3f, 8, 6);
            }
            swayTop = 0;
        }

        void Planting()
        {
            // The poplars on the right, the upright rhythm of the picture
            float[] px = { 16.8f, 18.4f, 20.3f, 21.6f, 23.7f, 25.6f, 28.4f }, ph = { 7.2f, 9.6f, 8.4f, 10.6f, 9, 7.6f, 6.4f };
            for (int i = 0; i < px.Length; i++) Poplar(px[i], 16.2f + (i % 3) * 0.9f, ph[i]);
            Poplar(-21, 20, 7); Poplar(-19.3f, 21, 8.2f);
            // Round trees among the houses and up the hill
            float[,] trees = { { -5.8f, 17, 1.1f }, { 7.1f, 16.4f, 0.9f }, { -19, 18, 1.6f }, { -34, 20, 2 }, { -40, 24, 2.3f }, { 36, 19, 2.2f }, { 40, 28, 2 }, { 18, 31, 1.7f }, { -15, 33, 1.5f }, { 10, 33, 1.6f }, { -30, 37, 2 }, { 27, 39, 2.1f }, { -6, 36, 1.3f }, { 2, 37, 1.4f }, { -45, 33, 2.4f }, { 47, 22, 2.5f }, { -55, 18, 2.6f }, { 56, 17, 2.4f } };
            for (int i = 0; i < trees.GetLength(0); i++) Tree(trees[i, 0], trees[i, 1], trees[i, 2], i % 3 == 0 ? OilMat.Willow : OilMat.Tree);
            for (int i = 0; i < 38; i++) { float x = R(-55, 55), z = R(40, 58); Tree(x, z, R(0.8f, 1.5f), OilMat.Tree); }
            // A willow and bushes framing the near bank on the left, a tree at the right edge
            Tree(-14.5f, -12, 1.9f, OilMat.Willow);
            Tree(-18, -15, 2.4f, OilMat.Tree);
            Tree(17.5f, -10.5f, 1.2f, OilMat.Willow);
            foreach (var (x, z, r) in new[] { (-11.5f, -9.5f, 0.6f), (-12.8f, -14f, 0.7f), (15.5f, -12f, 0.55f), (12.5f, -8f, 0.45f), (-40f, -14f, 2f), (38f, -16f, 2.2f), (30f, -30f, 2.5f), (-30f, -32f, 2.5f) })
            {
                Use(OilMat.Tree, OilKind.Surface, default, 1.1f, 0.85f);
                Lump(new Vector3(x, Height(x, z) + r * 0.6f, z), new Vector3(r * 1.2f, r, r), 0.35f, 8, 6);
            }

            // Reeds at the water
            for (int i = 0; i < 520; i++)
            {
                float x = R(-30, 30);
                if (Mathf.PerlinNoise(x * 0.23f + 2, 3) < 0.52f) continue;
                float z = Shore(x) + R(-0.5f, 0.7f), y = Mathf.Max(0, Height(x, z));
                var foot = new Vector3(x, y, z);
                lines.Add(new OilLine { a = foot, b = foot + new Vector3(R(-0.15f, 0.25f), R(0.45f, 1.05f), 0), width = 0.085f, mat = R(0, 1) < 0.65f ? OilMat.Reed : OilMat.Willow, sway = 0.16f, kind = OilKind.Line });
            }
            // Ears of wheat and blades of grass that stand up and bend in the wind
            for (int i = 0; i < 9000; i++)
            {
                float x = R(-26, 26), z = R(-34, -6);
                float shore = Shore(x);
                if (z > shore - 1.2f || Mathf.Abs(x - PathAt(z)) < 1.5f) continue;
                bool wheat = z < shore - 2.6f && (Mathf.PerlinNoise(x * 0.11f + 9, z * 0.11f + 4) > 0.43f || x > 9);
                if (!wheat && i % 3 != 0) continue;
                var foot = new Vector3(x, Height(x, z), z);
                float tall = wheat ? R(0.4f, 0.75f) : R(0.22f, 0.45f);
                lines.Add(new OilLine { a = foot, b = foot + new Vector3(R(-0.12f, 0.16f), tall, R(-0.1f, 0.1f)), width = 0.075f, mat = wheat ? (R(0, 1) < 0.12f ? OilMat.Cream : OilMat.Wheat) : OilMat.Grass, sway = wheat ? 0.3f : 0.14f, kind = OilKind.Upright });
            }
            // Poppies, in drifts beside the path and near the painter
            foreach (var (cx, cz, n, spread) in new[] { (-6.5f, -17f, 70, 2.6f), (-8.5f, -13f, 40, 2f), (3.5f, -19f, 35, 1.8f), (10.5f, -13.5f, 28, 2f), (-1f, -11f, 16, 1.2f) })
                for (int i = 0; i < n; i++)
                {
                    float x = cx + R(-1, 1) * R(0, spread * 1.6f), z = cz + R(-1, 1) * R(0, spread);
                    if (z > Shore(x) - 1) continue;
                    var p = new Vector3(x, Height(x, z) + R(0.28f, 0.62f), z);
                    lines.Add(new OilLine { a = p, b = p + new Vector3(R(0.1f, 0.19f), R(-0.04f, 0.04f), 0), width = R(0.11f, 0.17f), mat = OilMat.Poppy, sway = 0.24f, kind = OilKind.Upright });
                }
            // Birds
            foreach (var p in new[] { new Vector3(-13, 17, 32), new Vector3(-11, 18.2f, 34), new Vector3(-15.5f, 18.6f, 33), new Vector3(9, 15.5f, 27) })
            {
                Line(p, p + new Vector3(-0.55f, 0.24f, 0), 0.1f, OilMat.RoofSlate);
                Line(p, p + new Vector3(0.55f, 0.2f, 0), 0.1f, OilMat.RoofSlate);
            }
        }

        void Sky()
        {
            Use(OilMat.Sky, OilKind.Sky);
            const int Around = 90, Up = 26; const float Radius = 150;
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / Around, e = Mathf.Lerp(-0.08f, Mathf.PI / 2, Mathf.Pow(j / (float)Up, 1.3f));
                return new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a)) * Radius;
            }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Around; i++)
                {
                    Vector3 a = P(i, j), b = P(i, j + 1), c = P(i + 1, j + 1), d = P(i + 1, j);
                    Tri(a, b, c, -a.normalized, -b.normalized, -c.normalized);
                    if (j < Up - 1) Tri(a, c, d, -a.normalized, -c.normalized, -d.normalized);
                }
        }

        public OilWorld()
        {
            Land();
            Town();
            Bridge();
            Painter();
            Boat(new Vector3(4.2f, 0, 1.5f), -12, 5.2f, OilMat.BluePaint, 2, OilMat.RedPaint, 0.31f);
            Boat(new Vector3(-7.8f, 0, 9.3f), 8, 3.8f, OilMat.RedPaint, 1, OilMat.Sail, 0.62f);
            Boat(new Vector3(11.5f, 0, 8.5f), 188, 3.2f, OilMat.Wood, 1, OilMat.Ochre, 0.13f);
            Boat(new Vector3(-4.2f, 0, -2.2f), 17, 2.7f, OilMat.Ochre, 0, OilMat.Sail, 0.83f);
            Planting();
            Sky();
            mesh = Build();
        }

        Mesh Build()
        {
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color32>(); var index = new List<int>();
            void Add(OilCorner c, OilMat m)
            {
                index.Add(points.Count); points.Add(c.p); normals.Add(c.n);
                colours.Add(new Color32((byte)m, (byte)(c.sway * 255), (byte)(c.bob * 255), 255));
            }
            foreach (var f in faces) { Add(f.a, f.mat); Add(f.b, f.mat); Add(f.c, f.mat); }
            // Thin things, as flat ribbons for the plain picture
            foreach (var l in lines)
            {
                var along = l.b - l.a;
                var side = Vector3.Cross(along, Mathf.Abs(along.normalized.z) < 0.9f ? Vector3.forward : Vector3.up).normalized * l.width * 0.4f;
                OilCorner C(Vector3 p, float s) => new OilCorner { p = p, n = Vector3.back, sway = s, bob = l.bob };
                Add(C(l.a - side, 0), l.mat); Add(C(l.b - side, l.sway), l.mat); Add(C(l.b + side, l.sway), l.mat);
                Add(C(l.a - side, 0), l.mat); Add(C(l.b + side, l.sway), l.mat); Add(C(l.a + side, 0), l.mat);
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(index, 0);
            return mesh;
        }
    }
}
