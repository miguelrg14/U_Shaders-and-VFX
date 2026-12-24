using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// A temple garden in the mountains, built in code: a pond with koi and lilies, a red arched bridge, a crag with a
    /// temple, pines, a maple, a stone lantern and three ranges of hills standing in mist. Besides the surfaces (which
    /// become washes of colour) it lays the pen strokes of the drawing: edges, needles, ripples, hatching and pencil
    /// </summary>
    public sealed class WcWorld
    {
        public Mesh washes, ink, pencil;
        public int Triangles { get; private set; }
        public int Strokes { get; private set; }

        /// <summary> What the next surface takes </summary>
        struct Paint { public Color colour; public float density, wet, mistFrom, mistTo, sway; public int kind, id; }

        public const int Plain = 0, Sky = 1, Koi = 2, Glow = 3, Pad = 5;
        // Ids tell the pen which outlines to draw: firm below 100, light up to 199, none above
        const int Firm = 1, Light = 101, None = 201;

        readonly System.Random random = new System.Random(76);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector4> info = new List<Vector4>(), extra = new List<Vector4>();
        readonly List<int> index = new List<int>();

        sealed class Pen
        {
            public readonly List<Vector3> a = new List<Vector3>(), b = new List<Vector3>();
            public readonly List<Vector4> at = new List<Vector4>(), more = new List<Vector4>();
            public readonly List<int> index = new List<int>();
        }
        readonly Pen inkPen = new Pen(), pencilPen = new Pen();

        Paint paint;
        int firm = Firm, light = Light, none = None;

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1);

        /// <summary> A new object in one pigment </summary>
        void Use(Color colour, float density = 1, int outline = Firm, int kind = Plain, float wet = 0.15f)
        {
            int id = outline == Firm ? firm = firm % 99 + 1 : outline == Light ? light = 101 + (light - 100) % 98 : none = 201 + (none - 200) % 50;
            paint = new Paint { colour = colour, density = density, wet = wet, kind = kind, id = id, mistFrom = -100, mistTo = -99 };
        }

        void Vertex(Vector3 p, Vector3 n, float density)
        {
            index.Add(points.Count); points.Add(p); normals.Add(n);
            var c = paint.colour; c.a = density * 0.5f;
            colours.Add(c);
            info.Add(new Vector4(paint.id, paint.kind, paint.wet, paint.sway));
            extra.Add(new Vector4(paint.mistFrom, paint.mistTo, 0, 0));
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
        {
            Vertex(a, na, paint.density); Vertex(b, nb, paint.density); Vertex(c, nc, paint.density);
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            Tri(a, b, c, n, n, n);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        // ---------------------------------------------------------------- shapes

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

        /// <summary> A tube along a list of points, with a radius at each end </summary>
        void Tube(IList<Vector3> path, float r0, float r1, int sides = 7, float knots = 0)
        {
            var rings = new Vector3[path.Count][]; var out_ = new Vector3[path.Count][];
            for (int i = 0; i < path.Count; i++)
            {
                var along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var side = Vector3.Cross(along, Mathf.Abs(along.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
                var up = Vector3.Cross(along, side);
                float r = Mathf.Lerp(r0, r1, i / (path.Count - 1f));
                rings[i] = new Vector3[sides]; out_[i] = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2 / sides;
                    var d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    out_[i][k] = d;
                    rings[i][k] = path[i] + d * r * (1 + knots * (Mathf.PerlinNoise(i * 0.9f, k * 1.7f) - 0.5f));
                }
            }
            for (int i = 0; i + 1 < path.Count; i++)
                for (int k = 0; k < sides; k++)
                {
                    int j = (k + 1) % sides;
                    Tri(rings[i][k], rings[i + 1][k], rings[i + 1][j], out_[i][k], out_[i + 1][k], out_[i + 1][j]);
                    Tri(rings[i][k], rings[i + 1][j], rings[i][j], out_[i][k], out_[i + 1][j], out_[i][j]);
                }
        }

        void Rod(Vector3 a, Vector3 b, float r, int sides = 6) => Tube(new[] { a, b }, r, r, sides);

        /// <summary> A lumpy ball, for rocks and leaves. Returns nothing: the outline comes from its id </summary>
        void Lump(Vector3 middle, Vector3 radii, float lumps, int around = 14, int rings = 9, float flatBelow = 1)
        {
            float seed = R(0, 100);
            (Vector3, Vector3) P(int i, int j)
            {
                float a = (i % around) * Mathf.PI * 2 / around, t = j * Mathf.PI / rings;
                var d = new Vector3(Mathf.Sin(t) * Mathf.Cos(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(a));
                float bump = 1 + (Mathf.PerlinNoise(seed + d.x * 2.4f + d.y * 1.7f, seed + d.z * 2.4f + d.y) - 0.5f) * lumps * 2;
                var p = new Vector3(d.x * radii.x, d.y * radii.y * (d.y < 0 ? flatBelow : 1), d.z * radii.z) * bump;
                return (middle + p, new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized);
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                {
                    var (a, na) = P(i, j); var (b, nb) = P(i + 1, j); var (c, nc) = P(i + 1, j + 1); var (d, nd) = P(i, j + 1);
                    if (j > 0) Tri(a, c, b, na, nc, nb);
                    if (j < rings - 1) Tri(a, d, c, na, nd, nc);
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

        /// <summary> A flat round leaf, pad or ripple lying level, with a notch </summary>
        void Disc(Vector3 m, float rx, float rz, float notch = 0, float turn = 0, int sides = 16)
        {
            for (int k = 0; k < sides; k++)
            {
                float a = turn + notch * 0.5f + (Mathf.PI * 2 - notch) * k / sides, b = turn + notch * 0.5f + (Mathf.PI * 2 - notch) * (k + 1) / sides;
                Tri(m, m + new Vector3(Mathf.Cos(b) * rx, 0, Mathf.Sin(b) * rz), m + new Vector3(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz), Vector3.up, Vector3.up, Vector3.up);
            }
        }

        // ---------------------------------------------------------------- the pen

        /// <summary>
        /// A stroke through a list of points. Width in pixels of a 720 high page; order (0..1) is when it is drawn in the
        /// painting that builds up. It wobbles, presses unevenly and runs past its ends
        /// </summary>
        void Stroke(IList<Vector3> path, float width, float order, float wobble = 0.03f, float over = 0.04f, bool graphite = false)
        {
            var pen = graphite ? pencilPen : inkPen;
            var p = new List<Vector3>();
            float length = 0;
            for (int i = 1; i < path.Count; i++) length += Vector3.Distance(path[i - 1], path[i]);
            if (length < 1e-4f) return;
            float step = Mathf.Max(0.35f, length / 24);
            for (int i = 1; i < path.Count; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(path[i - 1], path[i]) / step));
                for (int k = i == 1 ? 0 : 1; k <= n; k++) p.Add(Vector3.Lerp(path[i - 1], path[i], k / (float)n));
            }
            float past = Mathf.Min(0.45f, length * over) * R(0.4f, 1.6f);
            p[0] += (p[0] - p[1]).normalized * past * R(0, 1);
            p[p.Count - 1] += (p[p.Count - 1] - p[p.Count - 2]).normalized * past;
            float seed = R(0, 100);
            for (int i = 0; i < p.Count; i++)
                p[i] += new Vector3(Mathf.PerlinNoise(seed + i * 0.45f, 0.3f) - 0.5f, Mathf.PerlinNoise(seed, i * 0.45f + 7) - 0.5f, 0) * wobble * 2;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                int first = pen.a.Count;
                for (int v = 0; v < 4; v++)
                {
                    bool end = v >= 2;
                    pen.a.Add(p[i]); pen.b.Add(p[i + 1]);
                    pen.at.Add(new Vector4((v & 1) == 0 ? -1 : 1, end ? 1 : 0, width, order));
                    pen.more.Add(new Vector4((i + (end ? 1 : 0)) / (p.Count - 1f), seed, 0, 0));
                }
                pen.index.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
            }
            if (!graphite) Strokes++;
        }

        void Line(Vector3 a, Vector3 b, float width, float order, float wobble = 0.025f) => Stroke(new[] { a, b }, width, order, wobble);
        void Guide(Vector3 a, Vector3 b) => Stroke(new[] { a, b }, 1.1f, R(0, 1), 0.02f, 0.12f, true);

        List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, int n = 12)
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= n; i++) p.Add(Bezier(a, b, c, i / (float)n));
            return p;
        }

        /// <summary> Short parallel strokes: kept for where shade is deepest </summary>
        void Hatch(Vector3 from, Vector3 across, Vector3 down, int count, float width = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                var at = from + across * ((i + R(-0.25f, 0.25f)) / count);
                Stroke(new[] { at, at + down * R(0.6f, 1.15f) }, width, R(0.6f, 1), 0.012f, 0.02f);
            }
        }

        // ---------------------------------------------------------------- sky and mountains

        void Heavens()
        {
            Use(C(112, 168, 230), 0.68f, None, Sky, 0.9f);
            const int Around = 64, Up = 20; const float Radius = 220;
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / Around, e = Mathf.Lerp(-0.1f, 1.45f, j / (float)Up);
                return new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a)) * Radius;
            }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Around; i++)
                {
                    Vector3 a = P(i, j), b = P(i, j + 1), c = P(i + 1, j + 1), d = P(i + 1, j);
                    Tri(a, b, c, -a.normalized, -b.normalized, -c.normalized);
                    Tri(a, c, d, -a.normalized, -c.normalized, -d.normalized);
                }
        }

        /// <summary> A range of hills as one standing sheet: full colour at the crest, nothing left where the mist lies </summary>
        void Range(float z, float height, float rough, Color colour, float density, float mistFrom, float mistTo, int seed, Func<float, float> shape, float line)
        {
            Use(colour, density, Light, Plain, 0.2f);
            paint.mistFrom = mistFrom; paint.mistTo = mistTo;
            float H(float x) => height * shape(x) + (Mathf.PerlinNoise(x * 0.07f + seed, 0.5f) - 0.5f) * rough * 2 + (Mathf.PerlinNoise(x * 0.23f + seed, 3.5f) - 0.5f) * rough * 0.7f;
            var crest = new List<Vector3>();
            const float Step = 1.4f;
            for (float x = -110; x < 110; x += Step)
            {
                float a = H(x), b = H(x + Step);
                Vector3 n = new Vector3(a - b, Step * 0.6f, -1.2f).normalized;
                Tri(new Vector3(x, -2, z), new Vector3(x, a, z), new Vector3(x + Step, b, z), n, n, n);
                Tri(new Vector3(x, -2, z), new Vector3(x + Step, b, z), new Vector3(x + Step, -2, z), n, n, n);
                crest.Add(new Vector3(x, a, z - 0.3f));
            }
            // The pen follows parts of the crest and leaves the rest to the wash
            for (int i = 0; i + 6 < crest.Count; i += 6)
                if (R(0, 1) < line) Stroke(crest.GetRange(i, R(0, 1) < 0.5f ? 7 : 5), 1.3f, R(0, 0.4f), 0.15f, 0.02f);
            // Ribs running down from the peaks
            for (int i = 3; i + 3 < crest.Count; i++)
                if (crest[i].y > crest[i - 3].y + 0.5f && crest[i].y > crest[i + 3].y + 0.5f && crest[i].y >= crest[i - 1].y && crest[i].y >= crest[i + 1].y && crest[i].y > mistTo + 2)
                {
                    float fall = (crest[i].y - mistTo) * R(0.45f, 0.75f);
                    var top = crest[i] + Vector3.down * 0.3f;
                    if (line > 0.3f) Stroke(Curve(top, top + new Vector3(fall * 0.1f, -fall * 0.6f, 0), top + new Vector3(fall * R(0.25f, 0.55f), -fall, 0), 8), 1.1f, R(0.1f, 0.5f), 0.14f);
                }
        }

        // ---------------------------------------------------------------- land

        /// <summary> Height of the ground; below zero is the pond </summary>
        public static float Ground(float x, float z)
        {
            float near = -12.6f + Mathf.Sin(x * 0.21f) * 0.9f + Mathf.PerlinNoise(x * 0.16f + 4, 1) * 1.8f + Mathf.Max(0, Mathf.Abs(x) - 8) * 0.55f;
            float far = 8.6f + Mathf.Sin(x * 0.17f + 2) * 1.2f + Mathf.PerlinNoise(x * 0.13f + 9, 2) * 2 - Mathf.Max(0, Mathf.Abs(x + 3) - 11) * 0.45f;
            float land = Mathf.Max(near - z, z - far);
            float h = Mathf.Clamp(land * 0.45f, -0.6f, 1.1f) + (Mathf.PerlinNoise(x * 0.18f, z * 0.18f) - 0.5f) * 0.5f * Mathf.Clamp01(land);
            return h + Mathf.Clamp(z - 16, 0, 20) * 0.06f;
        }

        void Land()
        {
            Use(C(150, 158, 98), 0.62f, Light, Plain, 0.45f);
            const float Step = 0.9f;
            for (float z = -24; z < 36; z += Step)
                for (float x = -40; x < 40; x += Step)
                {
                    Vector3 V(float px, float pz) => new Vector3(px, Ground(px, pz), pz);
                    Vector3 N(float px, float pz) => new Vector3(Ground(px - 0.5f, pz) - Ground(px + 0.5f, pz), 1, Ground(px, pz - 0.5f) - Ground(px, pz + 0.5f)).normalized;
                    var a = V(x, z); var b = V(x, z + Step); var c = V(x + Step, z + Step); var d = V(x + Step, z);
                    if (Mathf.Max(a.y, Mathf.Max(b.y, Mathf.Max(c.y, d.y))) < -0.05f) continue;
                    // Earth near the water, grass behind it, in loose patches
                    bool earth = Mathf.Max(a.y, c.y) < 0.35f || Mathf.PerlinNoise(x * 0.14f + 5, z * 0.2f) > 0.6f;
                    paint.colour = earth ? C(206, 156, 92) : C(132, 164, 78);
                    Tri(a, b, c, N(x, z), N(x, z + Step), N(x + Step, z + Step));
                    Tri(a, c, d, N(x, z), N(x + Step, z + Step), N(x + Step, z));
                }
            // Rocks along both banks, and the line where the water meets them
            var near = new List<Vector3>(); var far = new List<Vector3>();
            for (float x = -20; x <= 20; x += 0.5f)
            {
                float z = -16; while (z < 0 && Ground(x, z) > 0.02f) z += 0.15f;
                near.Add(new Vector3(x, 0.03f, z));
                float w = 16; while (w > 0 && Ground(x, w) > 0.02f) w -= 0.15f;
                far.Add(new Vector3(x, 0.03f, w));
            }
            foreach (var shore in new[] { near, far })
                for (int i = 0; i + 5 < shore.Count; i += 5)
                    if (R(0, 1) < 0.8f) Stroke(shore.GetRange(i, 4 + random.Next(2)), shore == near ? 1.7f : 1.2f, R(0.1f, 0.6f), 0.06f);
            foreach (var (x, z, s) in new[] { (-9.6f, -11.3f, 1.25f), (-8.1f, -11.7f, 0.65f), (-11.3f, -10.6f, 0.8f), (8.9f, -10.6f, 1.5f), (10.7f, -10.1f, 0.95f), (7.4f, -11.4f, 0.55f),
                                              (-13.5f, 8.2f, 1.4f), (-11.7f, 8.8f, 0.8f), (2.9f, 9.4f, 1.1f), (4.3f, 9.9f, 0.65f), (-2.2f, 9.9f, 0.5f), (15.5f, 6.5f, 1.3f), (-17f, -3f, 1.5f), (16.5f, -4f, 1.2f) })
                Rock(new Vector3(x, Mathf.Max(0, Ground(x, z)) + s * 0.2f, z), new Vector3(s * 1.2f, s * 0.8f, s));
            // Clipped azaleas
            foreach (var (x, z, r, pink) in new[] { (-10.4f, 10.4f, 1.1f, true), (-8.8f, 10.9f, 0.8f, false), (-12.4f, 11.2f, 1.3f, false), (0.8f, 11f, 0.9f, false), (-0.6f, 11.5f, 0.65f, true), (5.6f, 11.3f, 1f, true), (-15.6f, 9.5f, 1.2f, true), (-5.5f, 12.4f, 1.2f, false), (13.8f, 8.6f, 1f, false), (-6.9f, 11.7f, 0.7f, true) })
            {
                Use(pink ? C(214, 122, 128) : C(108, 134, 92), pink ? 0.8f : 0.85f, Light, Plain, pink ? 0.45f : 0.2f);
                Lump(new Vector3(x, Ground(x, z) + r * 0.45f, z), new Vector3(r * 1.25f, r * 0.8f, r), 0.18f);
            }
            // Grass tufts and reeds in ink
            for (int i = 0; i < 150; i++)
            {
                float x = R(-18, 18), z = i < 100 ? R(-16, -9) : R(8, 13);
                float y = Ground(x, z);
                if (y < 0.02f || y > 0.9f) continue;
                for (int k = 0; k < 3; k++)
                {
                    var foot = new Vector3(x + R(-0.15f, 0.15f), y, z);
                    Stroke(Curve(foot, foot + new Vector3(R(-0.1f, 0.1f), 0.3f, 0), foot + new Vector3(R(-0.35f, 0.35f), R(0.25f, 0.55f), 0), 4), 1.2f, R(0.5f, 1), 0.01f, 0);
                }
            }
        }

        void Rock(Vector3 at, Vector3 r)
        {
            Use(C(140, 130, 124), 0.75f, Firm, Plain, 0.3f);
            Lump(at, r, 0.32f, 12, 7, 0.6f);
            // A few creases, and dots of moss brushed on the top
            for (int k = 0; k < 2; k++)
            {
                var top = at + new Vector3(R(-0.5f, 0.5f) * r.x, r.y * R(0.3f, 0.7f), -r.z * 0.95f);
                Stroke(new[] { top, top + new Vector3(R(-0.15f, 0.15f), -r.y * R(0.3f, 0.6f), 0), top + new Vector3(R(-0.4f, 0.4f), -r.y * R(0.7f, 1), 0) }, 1.2f, R(0.4f, 0.8f), 0.04f);
            }
            for (int k = 0; k < 6; k++)
            {
                var d = at + new Vector3(R(-0.7f, 0.7f) * r.x, r.y * R(0.75f, 1.0f), -r.z * 0.8f);
                Stroke(new[] { d, d + new Vector3(0.07f, 0.01f, 0) }, R(2.5f, 4.5f), R(0.7f, 1), 0.01f, 0);
            }
            Hatch(at + new Vector3(r.x * 0.25f, -r.y * 0.05f, -r.z * 1.05f), new Vector3(r.x * 0.6f, 0, 0), new Vector3(-0.2f, -r.y * 0.4f, 0), 5, 0.9f);
        }

        // ---------------------------------------------------------------- the crag and its temple

        void Crag()
        {
            // Stacked rocks: the temple stands on top
            foreach (var (x, y, z, rx, ry, rz) in new[] {
                (11.5f, 0.6f, 18f, 5.6f, 3.6f, 4f), (9.6f, 3.2f, 18.6f, 3.4f, 3.2f, 3f), (13.4f, 3.6f, 18.4f, 3.9f, 3.4f, 3.2f), (11.6f, 5.4f, 18.8f, 4.2f, 1.7f, 3f),
                (16.8f, 1.2f, 17f, 3.2f, 2.6f, 2.6f), (7.2f, 0.6f, 16.5f, 2.2f, 1.9f, 2f) })
            {
                Use(C(176, 142, 112), 0.66f, Light, Plain, 0.35f);
                paint.mistFrom = 0.2f; paint.mistTo = 3.2f;
                Lump(new Vector3(x, y, z), new Vector3(rx, ry, rz), 0.36f, 18, 11);
                // Cracks running down the face, as in old landscape drawing
                for (int k = 0; k < 4; k++)
                {
                    var p = new Vector3(x + R(-0.7f, 0.7f) * rx, y + R(0.1f, 0.75f) * ry, z - rz * R(0.95f, 1.1f));
                    if (p.y < 2.2f) continue;
                    var q = p + new Vector3(R(-0.3f, 0.3f), -R(0.5f, 1.1f), 0);
                    Stroke(new[] { p, q, q + new Vector3(R(-0.5f, 0.1f), -R(0.5f, 1.2f), 0) }, 1.25f, R(0.3f, 0.7f), 0.08f);
                    if (k == 0) Hatch(p + new Vector3(0.15f, -0.2f, 0), new Vector3(0.9f, 0.2f, 0), new Vector3(-0.3f, -0.75f, 0), 5, 0.9f);
                }
            }
            Temple(new Vector3(11.2f, 6.7f, 17.2f));
            Pine(new Vector3(15.4f, 5.6f, 17f), new Vector3(16.8f, 7.4f, 16.6f), new Vector3(16.4f, 9.6f, 16.5f), 0.28f, 1.25f, 4);
            Pine(new Vector3(7.8f, 4.6f, 16.6f), new Vector3(6.2f, 5.8f, 16f), new Vector3(6.3f, 7.6f, 16f), 0.22f, 0.95f, 3);
            // Steps climbing from the bank
            var foot = new Vector3(3.6f, 0.5f, 11.2f);
            var mid = new Vector3(7.4f, 2.2f, 13.4f);
            var head = new Vector3(9.4f, 6.3f, 15.2f);
            Use(C(190, 176, 156), 0.45f);
            for (int i = 0; i < 22; i++)
            {
                var p = Bezier(foot, mid, head, i / 21f);
                Box(p, new Vector3(1.3f - i * 0.02f, 0.22f, 0.6f), 20 - i);
                if (i % 2 == 0) Line(p + new Vector3(-0.65f, 0.13f, -0.32f), p + new Vector3(0.65f, 0.13f, -0.32f), 1.1f, R(0.3f, 0.7f));
            }
        }

        // A roof with sagging slopes and corners that lift
        void Roof(Vector3 at, float w, float d, float rise, float lift, float top, float order)
        {
            const int Along = 12, Down = 5;
            Vector3 Eave(int side, float u)
            {
                float e = u * 2 - 1, up = lift * Mathf.Pow(Mathf.Abs(e), 3);
                Vector3 p = side == 0 ? new Vector3(e * w / 2, up, -d / 2) : side == 1 ? new Vector3(w / 2, up, e * d / 2) : side == 2 ? new Vector3(-e * w / 2, up, d / 2) : new Vector3(-w / 2, up, -e * d / 2);
                return at + p;
            }
            Vector3 Crown(int side, float u) => Vector3.Scale(Eave(side, u) - at, new Vector3(top, 0, top)) + at + Vector3.up * rise;
            Vector3 P(int side, float u, float v) => Vector3.Lerp(Eave(side, u), Crown(side, u), v) + Vector3.down * Mathf.Sin(v * Mathf.PI) * rise * 0.16f;
            for (int s = 0; s < 4; s++)
            {
                Use(C(78, 92, 112), 1.0f);
                for (int i = 0; i < Along; i++)
                    for (int j = 0; j < Down; j++)
                        Quad(P(s, i / (float)Along, j / (float)Down), P(s, i / (float)Along, (j + 1f) / Down), P(s, (i + 1f) / Along, (j + 1f) / Down), P(s, (i + 1f) / Along, j / (float)Down));
                if (s == 2) continue;
                var edge = new List<Vector3>(); var hip = new List<Vector3>();
                for (int i = 0; i <= Along; i++) edge.Add(P(s, i / (float)Along, 0) + Vector3.back * 0.03f);
                Stroke(edge, 2.2f, order, 0.015f);
                for (int j = 0; j <= Down; j++) hip.Add(P(s, 0, j / (float)Down) + Vector3.back * 0.03f);
                Stroke(hip, 1.7f, order + 0.03f, 0.015f);
                if (s == 0)
                    for (int i = 1; i < 9; i++)
                        Stroke(new[] { P(s, i / 9f, 0.05f), P(s, i / 9f, 0.5f), P(s, i / 9f, 0.93f) }, 0.9f, order + 0.1f, 0.008f, 0);
            }
            var a = Crown(0, 0); var b = Crown(0, 1);
            Stroke(new[] { a + new Vector3(-0.15f, 0.14f, 0), (a + b) / 2, b + new Vector3(0.15f, 0.14f, 0) }, 2.4f, order + 0.05f, 0.01f);
        }

        void Temple(Vector3 at)
        {
            Use(C(196, 184, 162), 0.55f);
            Box(at + new Vector3(0, 0.15f, 0), new Vector3(5.2f, 0.5f, 3.6f));
            float y = 0.4f;
            foreach (var (w, d, h, roof, rise, order) in new[] { (3.6f, 2.4f, 1.6f, 5.6f, 1.0f, 0.1f), (2.4f, 1.7f, 0.95f, 3.9f, 0.85f, 0.2f), (1.4f, 1.1f, 0.8f, 2.6f, 1.05f, 0.3f) })
            {
                Use(C(232, 196, 138), 0.45f);
                Box(at + new Vector3(0, y + h / 2, 0), new Vector3(w, h, d));
                Use(C(176, 62, 42), 1.05f);
                int posts = w > 3 ? 5 : w > 2 ? 4 : 2;
                for (int i = 0; i < posts; i++)
                {
                    var p = at + new Vector3(Mathf.Lerp(-w / 2, w / 2, i / (posts - 1f)), y, -d / 2 - 0.07f);
                    Rod(p, p + Vector3.up * h, 0.085f);
                    Line(p + new Vector3(0.1f, 0, -0.1f), p + new Vector3(0.1f, h, -0.1f), 1.1f, order + 0.15f);
                }
                if (w > 3)
                {
                    Use(C(96, 62, 52), 1.1f);
                    Box(at + new Vector3(0, y + 0.55f, -d / 2 - 0.02f), new Vector3(0.95f, 1.1f, 0.08f));
                    Line(at + new Vector3(0, y, -d / 2 - 0.09f), at + new Vector3(0, y + 1.1f, -d / 2 - 0.09f), 1.2f, order + 0.2f);
                }
                Hatch(at + new Vector3(-w / 2, y + h - 0.02f, -d / 2 - 0.2f), new Vector3(w, 0, 0), new Vector3(-0.12f, -0.34f, 0), (int)(w * 5), 0.85f);
                y += h - 0.12f;
                Roof(at + Vector3.up * y, roof, roof * 0.72f, rise, roof * 0.075f, order < 0.25f ? 0.42f : 0.12f, order);
                Guide(at + new Vector3(-roof * 0.65f, y, -roof * 0.36f), at + new Vector3(roof * 0.65f, y, -roof * 0.36f));
                y += rise - 0.1f;
            }
            Use(C(96, 88, 78), 1.1f);
            Rod(at + Vector3.up * (y - 0.1f), at + Vector3.up * (y + 1f), 0.06f);
            for (int i = 0; i < 3; i++) Lump(at + Vector3.up * (y + 0.2f + i * 0.24f), new Vector3(0.22f - i * 0.04f, 0.07f, 0.22f - i * 0.04f), 0, 8, 5);
            Line(at + Vector3.up * y, at + Vector3.up * (y + 1.15f), 1.4f, 0.4f);
            Guide(at + new Vector3(0, -1.5f, -1.4f), at + new Vector3(0, y + 1.3f, -1.4f));
            Guide(at + new Vector3(-3.4f, -0.1f, -1.9f), at + new Vector3(-0.2f, y + 0.5f, -1.9f));
            Guide(at + new Vector3(3.4f, -0.1f, -1.9f), at + new Vector3(0.2f, y + 0.5f, -1.9f));
        }

        // ---------------------------------------------------------------- trees

        /// <summary> A leaning pine: a knotted trunk, level pads of needles, each with fans drawn over it </summary>
        void Pine(Vector3 foot, Vector3 bend, Vector3 top, float thick, float pad, int pads)
        {
            var trunk = Curve(foot, bend, top, 14);
            Use(C(128, 96, 80), 1.05f, Firm, Plain, 0.2f);
            Tube(trunk, thick, thick * 0.35f, 8, 0.45f);
            // Both sides of the trunk, and its scales
            for (int s = -1; s <= 1; s += 2)
            {
                var side = new List<Vector3>();
                for (int i = 0; i < trunk.Count; i++)
                {
                    var along = (trunk[Mathf.Min(i + 1, trunk.Count - 1)] - trunk[Mathf.Max(0, i - 1)]).normalized;
                    var across = Vector3.Cross(along, Vector3.forward).normalized;
                    side.Add(trunk[i] + across * s * Mathf.Lerp(thick, thick * 0.35f, i / 14f) * 1.02f + Vector3.back * thick * 0.4f);
                }
                Stroke(side, s < 0 ? 1.4f : 2.6f, 0.15f, thick * 0.06f);
            }
            for (int i = 0; i < 26; i++)
            {
                float t = R(0.03f, 0.85f);
                var p = Bezier(foot, bend, top, t) + new Vector3(R(-0.5f, 0.5f) * thick, R(-0.1f, 0.1f), -thick * 1.1f * (1 - t * 0.5f));
                Stroke(Curve(p, p + new Vector3(0.1f, 0.09f, 0) * thick * 3, p + new Vector3(0.24f, 0, 0) * thick * 3, 4), 1.2f, R(0.4f, 0.8f), 0.01f, 0);
            }
            for (int k = 0; k < pads; k++)
            {
                float t = k == pads - 1 ? 1 : Mathf.Lerp(0.42f, 0.95f, (k + 0.3f) / pads);
                var from = Bezier(foot, bend, top, t);
                float side = k % 2 == 0 ? -1 : 1;
                var to = k == pads - 1 ? from + Vector3.up * pad * 0.3f : from + new Vector3(side * pad * R(1.3f, 2.2f), R(-0.1f, 0.5f), R(-0.4f, 0.4f));
                var limb = Curve(from, (from + to) / 2 + Vector3.up * pad * 0.45f, to, 8);
                Use(C(128, 96, 80), 1.05f, Firm);
                Tube(limb, thick * 0.3f, thick * 0.12f, 6, 0.3f);
                Stroke(limb, 2.0f, 0.2f, 0.03f);
                Needles(to + Vector3.up * pad * 0.15f, pad * (k == pads - 1 ? 1.15f : R(0.85f, 1.2f)));
            }
        }

        void Needles(Vector3 at, float r)
        {
            Use(C(70, 132, 104), 0.9f, Light, Plain, 0.5f);
            Lump(at, new Vector3(r * 1.25f, r * 0.34f, r * 0.8f), 0.45f, 16, 8, 0.45f);
            Lump(at + new Vector3(R(-0.6f, 0.6f) * r, r * 0.22f, 0), new Vector3(r * 0.75f, r * 0.3f, r * 0.6f), 0.45f, 12, 7, 0.45f);
            int fans = (int)(9 + r * 5);
            for (int i = 0; i < fans; i++)
            {
                float u = R(-1, 1), v = R(-0.8f, 1);
                var c = at + new Vector3(u * r * 1.2f, v * r * 0.3f * (1 - u * u * 0.5f), -r * 0.82f);
                float length = r * R(0.22f, 0.36f);
                for (int k = 0; k < 7; k++)
                {
                    float a = Mathf.Lerp(0.15f, Mathf.PI - 0.15f, k / 6f) + R(-0.1f, 0.1f);
                    Stroke(new[] { c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.62f, 0) * length }, 1.05f, R(0.35f, 0.95f), 0.008f, 0);
                }
            }
        }

        /// <summary> A branch of maple coming into the page, its leaves small stars of colour </summary>
        void Maple(Vector3 foot, Vector3 bend, Vector3 tip, int leaves)
        {
            Use(C(122, 92, 82), 1.05f);
            var limb = Curve(foot, bend, tip, 12);
            Tube(limb, 0.24f, 0.04f, 6, 0.4f);
            Stroke(limb, 2.2f, 0.2f, 0.04f);
            var places = new List<Vector3>();
            for (int k = 0; k < 7; k++)
            {
                var from = Bezier(foot, bend, tip, 0.3f + k * 0.11f);
                var to = from + new Vector3(R(-1.4f, 0.6f), R(-1.1f, 1.2f), R(-0.4f, 0.4f));
                Use(C(122, 92, 82), 1.05f);
                var twig = Curve(from, (from + to) / 2 + Vector3.up * 0.3f, to, 6);
                Tube(twig, 0.05f, 0.015f, 5);
                Stroke(twig, 1.3f, 0.3f, 0.02f);
                places.Add(to); places.Add(Vector3.Lerp(from, to, 0.6f));
            }
            Color[] tone = { C(212, 74, 40), C(232, 122, 44), C(190, 50, 46), C(236, 152, 56) };
            for (int i = 0; i < leaves; i++)
            {
                if (i % 6 == 0) Use(tone[random.Next(tone.Length)], R(0.75f, 1.05f), None, Plain, R(0, 1) < 0.3f ? 0.8f : 0.1f);
                var p = places[random.Next(places.Count)] + new Vector3(R(-0.65f, 0.65f), R(-0.4f, 0.35f), R(-0.4f, 0.4f));
                Leaf(p, R(0.15f, 0.28f), R(0, 6.28f));
            }
        }

        void Leaf(Vector3 m, float r, float turn)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = turn + k * Mathf.PI * 0.4f;
                var tip = m + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0) * r;
                var l = m + new Vector3(Mathf.Cos(a - 0.75f), Mathf.Sin(a - 0.75f) * 0.8f, 0) * r * 0.45f;
                var h = m + new Vector3(Mathf.Cos(a + 0.75f), Mathf.Sin(a + 0.75f) * 0.8f, 0) * r * 0.45f;
                Tri(m, l, tip, Vector3.back, Vector3.back, Vector3.back); Tri(m, tip, h, Vector3.back, Vector3.back, Vector3.back);
            }
        }

        // A distant tree: one or two soft blots on a thin trunk
        void Blot(float x, float z, float r, Color colour, float mist)
        {
            float y = Ground(x, z);
            Use(colour, 0.75f, None, Plain, 0.7f);
            paint.mistFrom = y - 0.5f; paint.mistTo = y + mist;
            Lump(new Vector3(x, y + r * 1.25f, z), new Vector3(r * 0.85f, r * 1.3f, r * 0.8f), 0.45f, 12, 9);
            Lump(new Vector3(x + r * 0.45f, y + r * 0.7f, z - 0.2f), new Vector3(r * 0.65f, r * 0.75f, r * 0.6f), 0.45f, 10, 7);
        }

        // ---------------------------------------------------------------- the bridge and who crosses it

        public static Vector3 Deck(float u, float side) => new Vector3(-3.6f + u * 6.6f, 0.35f + 2.5f * (1 - u * u), 0.4f + u * 0.9f + side * 1.05f);

        void Bridge()
        {
            const int N = 30;
            var red = C(196, 66, 40);
            Use(C(170, 118, 86), 0.75f);
            for (int i = 0; i < N; i++)
            {
                float u = i * 2f / N - 1, v = (i + 1) * 2f / N - 1;
                Quad(Deck(u, -1), Deck(u, 1), Deck(v, 1), Deck(v, -1));
                if (i % 2 == 0) Line(Deck(u, -1) + Vector3.up * 0.02f, Deck(u, 1) + Vector3.up * 0.02f, 0.9f, 0.5f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Use(red, 1.1f);
                // The deep edge of the arch, then the rails
                for (int i = 0; i < N; i++)
                {
                    float u = i * 2f / N - 1, v = (i + 1) * 2f / N - 1;
                    Quad(Deck(u, s) + Vector3.down * 0.45f, Deck(u, s), Deck(v, s), Deck(v, s) + Vector3.down * 0.45f);
                }
                foreach (float h in new[] { 1.05f, 0.62f })
                {
                    var rail = new List<Vector3>();
                    for (int i = 0; i <= N; i++) rail.Add(Deck(i * 2f / N - 1, s) + Vector3.up * h);
                    Tube(rail, h > 1 ? 0.11f : 0.065f, h > 1 ? 0.11f : 0.065f, 6);
                    var lineAt = rail.ConvertAll(p => p + new Vector3(0, h > 1 ? 0.11f : 0.06f, -0.1f));
                    if (h > 1 || s < 0) Stroke(lineAt, h > 1 ? 1.8f : 0.9f, h > 1 ? 0.12f : 0.3f, 0.012f);
                    if (h > 1 && s < 0) Stroke(rail.ConvertAll(p => p + new Vector3(0, -0.11f, -0.1f)), 1.1f, 0.22f, 0.012f);
                }
                var low = new List<Vector3>(); var lower = new List<Vector3>();
                for (int i = 0; i <= N; i++) { var p = Deck(i * 2f / N - 1, s) + Vector3.back * 0.02f; low.Add(p); lower.Add(p + Vector3.down * 0.45f); }
                if (s < 0) { Stroke(low, 1.3f, 0.15f, 0.012f); Stroke(lower, 2.6f, 0.18f, 0.015f); }
                for (int i = 0; i <= 8; i++)
                {
                    var p = Deck(i / 4f - 1, s);
                    Use(red, 1.15f);
                    Rod(p + Vector3.down * 0.2f, p + Vector3.up * 1.25f, 0.11f);
                    Line(p + new Vector3(0.12f, -0.1f, -0.12f), p + new Vector3(0.12f, 1.25f, -0.12f), 1.3f, 0.25f + i * 0.02f);
                    Use(C(84, 70, 66), 1.2f);
                    Lump(p + Vector3.up * 1.37f, new Vector3(0.16f, 0.17f, 0.16f), 0, 8, 6);
                }
                // Legs in the water
                foreach (float u in new[] { -0.55f, 0.05f, 0.62f })
                {
                    var p = Deck(u, s * 0.8f) + Vector3.down * 0.4f;
                    Use(C(150, 68, 52), 1.15f);
                    Rod(new Vector3(p.x, -0.4f, p.z), p, 0.16f);
                    if (s < 0) { Line(new Vector3(p.x + 0.17f, 0, p.z - 0.17f), p + new Vector3(0.17f, 0, -0.17f), 1.6f, 0.3f); Hatch(p + new Vector3(-0.55f, -0.05f, -0.15f), new Vector3(1.1f, 0, 0), new Vector3(-0.1f, -0.4f, 0), 8, 0.9f); }
                }
                Guide(Deck(-1.25f, s), Deck(-0.3f, s) + Vector3.up * 1.4f);
                Guide(Deck(1.25f, s), Deck(0.3f, s) + Vector3.up * 1.4f);
            }
            Guide(new Vector3(-12, 0, -0.6f), new Vector3(5, 0, 1.1f));
            Traveller(Deck(0.18f, -0.15f));
        }

        // Seen from behind, the head hidden by the umbrella
        void Traveller(Vector3 at)
        {
            Use(C(70, 92, 132), 1.15f);
            var robe = new List<Vector3> { at + Vector3.up * 0.15f, at + new Vector3(0.02f, 0.75f, 0), at + new Vector3(0.05f, 1.35f, 0), at + new Vector3(0.07f, 1.75f, 0) };
            Tube(robe, 0.34f, 0.2f, 10);
            foreach (float s in new[] { -1f, 1f }) Stroke(new[] { at + new Vector3(s * 0.35f, 0.15f, -0.2f), at + new Vector3(s * 0.29f + 0.03f, 0.85f, -0.2f), at + new Vector3(s * 0.22f + 0.07f, 1.7f, -0.2f) }, 1.6f, 0.5f, 0.01f);
            Use(C(214, 160, 78), 1.0f);
            Box(at + new Vector3(0.03f, 1.0f, -0.3f), new Vector3(0.62f, 0.22f, 0.12f));
            Use(C(40, 34, 34), 1.2f);
            foreach (float s in new[] { -0.15f, 0.15f }) Rod(at + new Vector3(s, -0.02f, 0), at + new Vector3(s, 0.22f, 0), 0.07f);
            // The umbrella of oiled paper
            var top = at + new Vector3(0.14f, 2.65f, 0);
            Use(C(226, 122, 52), 0.95f);
            const int Ribs = 16;
            Vector3 Rim(int k) { float a = k * Mathf.PI * 2 / Ribs; return top + new Vector3(Mathf.Cos(a) * 1.05f, -0.45f + 0.12f * Mathf.Cos(a), Mathf.Sin(a) * 1.05f); }
            for (int k = 0; k < Ribs; k++) Tri(top, Rim(k + 1), Rim(k));
            var rim = new List<Vector3>(); for (int k = Ribs / 2; k <= Ribs; k++) rim.Add(Rim(k));
            Stroke(rim, 1.8f, 0.55f, 0.008f);
            for (int k = Ribs / 2; k <= Ribs; k += 2) Line(top, Rim(k), 0.9f, 0.6f, 0.005f);
            Stroke(new[] { Rim(Ribs / 2), top + Vector3.up * 0.02f, Rim(Ribs) }, 1.7f, 0.55f, 0.008f);
            Use(C(80, 60, 50), 1.2f);
            Rod(at + new Vector3(0.14f, 1.3f, 0), top + Vector3.up * 0.14f, 0.035f);
        }

        // ---------------------------------------------------------------- pond and small things

        void Lantern(Vector3 at)
        {
            var stone = C(158, 154, 140);
            void Part(Vector3 m, Vector3 s) { Use(stone, 0.7f); Box(at + m, s, 12); }
            Part(new Vector3(0, 0.12f, 0), new Vector3(1.05f, 0.24f, 1.05f));
            Use(stone, 0.7f); Rod(at + Vector3.up * 0.2f, at + Vector3.up * 1.35f, 0.2f, 8);
            Part(new Vector3(0, 1.45f, 0), new Vector3(0.95f, 0.22f, 0.95f));
            Use(C(250, 206, 112), 0.6f, Firm, Glow); Box(at + new Vector3(0, 1.87f, 0), new Vector3(0.56f, 0.62f, 0.56f), 12);
            foreach (var (x, z) in new[] { (-0.29f, -0.29f), (0.29f, -0.29f), (0.29f, 0.29f), (0f, -0.3f) })
            {
                var p = at + Quaternion.Euler(0, 12, 0) * new Vector3(x, 1.56f, z);
                Use(stone, 0.8f); Rod(p, p + Vector3.up * 0.62f, 0.045f);
            }
            Roof(at + Vector3.up * 2.2f, 1.55f, 1.55f, 0.48f, 0.14f, 0.12f, 0.45f);
            Use(stone, 0.8f); Lump(at + Vector3.up * 2.85f, new Vector3(0.17f, 0.21f, 0.17f), 0, 8, 6);
            foreach (float s in new[] { -1f, 1f }) Line(at + new Vector3(s * 0.21f, 0.25f, -0.2f), at + new Vector3(s * 0.2f, 1.33f, -0.2f), 1.3f, 0.5f);
            Line(at + new Vector3(-0.5f, 1.34f, -0.55f), at + new Vector3(0.5f, 1.34f, -0.55f), 1.5f, 0.45f);
            Line(at + new Vector3(-0.55f, 0.0f, -0.6f), at + new Vector3(0.55f, 0.0f, -0.6f), 1.8f, 0.45f);
        }

        void KoiFish(Vector3 at, float heading, float size, bool white)
        {
            // The body in slices along x from the nose, turned to the heading; the shader makes it swim
            var turn = Quaternion.Euler(0, heading, 0);
            Vector3 P(float t, float w) => at + turn * new Vector3((0.5f - t) * size, 0, w * size);
            float Width(float t) => Mathf.Sin(Mathf.Pow(Mathf.Clamp01(t / 0.82f), 0.7f) * Mathf.PI * 0.93f + 0.12f) * 0.14f * (t < 0.82f ? 1 : 0.2f);
            float phase = R(0.1f, 6);
            void Same() => paint.sway = phase;
            var body = white ? C(236, 224, 214) : C(236, 124, 40);
            var mark = white ? C(222, 76, 40) : C(206, 62, 36);
            Use(body, white ? 0.35f : 0.95f, Light, Koi, 0.1f); Same();
            for (float t = 0; t < 0.83f; t += 0.08f)
            {
                float u = t + 0.08f;
                Quad(P(t, -Width(t)), P(t, Width(t)), P(u, Width(u)), P(u, -Width(u)));
            }
            // Tail and fins, pale and wet
            Use(body, white ? 0.3f : 0.6f, Light, Koi, 0.6f); Same();
            Tri(P(0.84f, 0), P(1.14f, 0.16f), P(1.02f, 0)); Tri(P(0.84f, 0), P(1.02f, 0), P(1.14f, -0.16f));
            foreach (float s in new[] { -1f, 1f }) Tri(P(0.28f, s * Width(0.28f) * 0.8f), P(0.46f, s * 0.27f), P(0.4f, s * Width(0.4f) * 0.8f));
            Use(mark, 1.05f, None, Koi, 0.2f); Same();
            var lift = Vector3.up * 0.015f;
            foreach (var (a, b, side) in new[] { (0.12f, 0.3f, 0.02f), (0.46f, 0.66f, -0.03f) })
                for (int k = 0; k < 4; k++)
                {
                    float t = Mathf.Lerp(a, b, k / 4f), u = Mathf.Lerp(a, b, (k + 1) / 4f);
                    float Half(float s) => 0.085f * Mathf.Sin(Mathf.Clamp01((s - a) / (b - a)) * 2.6f + 0.27f);
                    Quad(P(t, side - Half(t)) + lift, P(t, side + Half(t)) + lift, P(u, side + Half(u)) + lift, P(u, side - Half(u)) + lift);
                }
        }

        void Ripple(Vector3 at, float r, float from, float to, float width)
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.Lerp(from, to, i / 10f);
                p.Add(at + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.75f));
            }
            Stroke(p, width, R(0.7f, 1), 0.02f, 0);
        }

        void Pond()
        {
            foreach (var (x, z, h, s, white) in new[] { (2.2f, -8.3f, 25f, 1.9f, false), (3.9f, -7.1f, 48f, 1.55f, true), (1.4f, -6f, -8f, 1.25f, false), (-1.6f, -9.4f, 165f, 1.15f, false), (5.2f, -9.3f, 205f, 1.0f, true) })
            {
                KoiFish(new Vector3(x, 0.02f, z), h, s, white);
                var tail = new Vector3(x, 0.03f, z) - Quaternion.Euler(0, h, 0) * Vector3.right * s * 0.8f;
                Ripple(tail, s * 0.45f, -1.2f, 1.1f, 1.0f); Ripple(tail, s * 0.75f, 2.2f, 4.3f, 0.9f);
            }
            // Broken lines where the water lies flat
            for (int i = 0; i < 46; i++)
            {
                float x = R(-12, 12), z = R(-10, 7);
                if (Ground(x, z) > -0.3f || (z < -5 && x > 0 && x < 6)) continue;
                var a = new Vector3(x, 0.02f, z);
                Stroke(new[] { a, a + new Vector3(R(0.5f, 1.8f), 0, 0) }, 0.8f, R(0.7f, 1), 0.006f, 0);
            }
            // Lily pads, in two drifts, and some flowers
            foreach (var (cx, cz, n, spread) in new[] { (-6.6f, -8.6f, 11, 2.2f), (7.4f, -4.4f, 8, 1.9f), (-9.5f, 4.2f, 7, 1.8f) })
                for (int i = 0; i < n; i++)
                {
                    float x = cx + R(-spread, spread), z = cz + R(-spread, spread) * 0.8f, r = R(0.3f, 0.66f);
                    if (Ground(x, z) > -0.1f) continue;
                    Use(i % 3 == 0 ? C(146, 162, 86) : C(96, 142, 108), R(0.6f, 0.95f), Light, Pad, 0.3f);
                    float turn = R(0, 6.28f);
                    Disc(new Vector3(x, 0.03f + i * 0.001f, z), r, r * 0.82f, 0.6f, turn);
                    if (i % 2 == 0) Ripple(new Vector3(x, 0.04f, z), r * 1.02f, 3.4f, 5.8f, 1.2f);
                    if (i % 4 == 1)
                    {
                        Use(C(232, 134, 150), 0.8f, Firm, Plain, 0.2f);
                        var m = new Vector3(x, 0.14f, z);
                        for (int k = 0; k < 7; k++)
                        {
                            float a = k * 0.898f;
                            var tip = m + new Vector3(Mathf.Cos(a) * 0.3f, 0.2f, Mathf.Sin(a) * 0.22f);
                            var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.11f;
                            Tri(m, Vector3.Lerp(m, tip, 0.55f) + side, tip); Tri(m, tip, Vector3.Lerp(m, tip, 0.55f) - side);
                        }
                    }
                }
        }

        void Birds()
        {
            foreach (var (p, s) in new[] { (new Vector3(-6.5f, 13.4f, 20), 1.0f), (new Vector3(-4.2f, 14.4f, 21), 0.8f), (new Vector3(-8.4f, 14.8f, 22), 0.65f) })
            {
                Stroke(Curve(p + new Vector3(-s, 0.1f * s, 0), p + new Vector3(-s * 0.45f, 0.55f * s, 0), p, 6), 1.8f, 0.9f, 0.02f, 0);
                Stroke(Curve(p, p + new Vector3(s * 0.45f, 0.5f * s, 0), p + new Vector3(s * 0.95f, -0.05f * s, 0), 6), 1.8f, 0.9f, 0.02f, 0);
            }
        }

        void Woods()
        {
            Color[] tone = { C(86, 148, 120), C(142, 164, 82), C(76, 130, 156), C(206, 138, 72), C(214, 108, 112) };
            // A belt of trees behind the pond, thinning towards the middle where the mist opens
            for (int i = 0; i < 90; i++)
            {
                float x = R(-34, 34), z = R(17, 32);
                if (x > 4.5f && x < 19 && z < 25) continue;
                if (Mathf.Abs(x + 1) < 6 && R(0, 1) < 0.75f) continue;
                Blot(x, z, R(0.7f, 1.5f), tone[i % 9 == 0 ? 4 : i % 7 == 0 ? 3 : i % 3], R(1.2f, 2.6f));
            }
        }

        public WcWorld()
        {
            Heavens();
            Range(95, 23, 4, C(120, 146, 208), 0.62f, 6, 19, 3, x => Mathf.Max(0.4f, 1 - Mathf.Abs(x + 16) / 40f) * 1.05f, 0.25f);
            Range(68, 14, 3, C(80, 138, 180), 0.78f, 4, 12.5f, 11, x => 0.45f + 0.75f * Mathf.Max(0, 1 - Mathf.Abs(x - 27) / 24f) + 0.35f * Mathf.Max(0, 1 - Mathf.Abs(x + 36) / 22f), 0.55f);
            Range(46, 7, 1.8f, C(68, 142, 118), 0.85f, 2, 7.5f, 23, x => 0.4f + 0.8f * Mathf.Max(0, Mathf.Abs(x + 3) - 8) / 30f, 0.4f);
            Woods();
            Land();
            Crag();
            Bridge();
            Pond();
            // The old pine that frames the left, and a smaller one behind the bridge
            Pine(new Vector3(-13.6f, 0.3f, -7.5f), new Vector3(-14.6f, 6.5f, -7.5f), new Vector3(-9.6f, 10.3f, -7.5f), 0.72f, 1.55f, 5);
            Pine(new Vector3(-13.2f, 0.5f, 11.5f), new Vector3(-11.8f, 4f, 11.5f), new Vector3(-13f, 7f, 11.5f), 0.3f, 1.3f, 4);
            Maple(new Vector3(18.5f, 9.6f, -8.4f), new Vector3(13f, 11.2f, -8.4f), new Vector3(9.2f, 9.7f, -8.4f), 300);
            Lantern(new Vector3(9.0f, 1.45f, -10.5f));
            Birds();

            washes = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            washes.SetVertices(points); washes.SetNormals(normals); washes.SetColors(colours); washes.SetUVs(0, info); washes.SetUVs(1, extra);
            // What was built last is nearest: drawn first, it spares the shading of what lies behind it
            var order = new int[index.Count];
            for (int i = 0; i < order.Length; i++) order[i] = index[order.Length - 3 - i / 3 * 3 + i % 3];
            washes.SetTriangles(order, 0);
            Triangles = index.Count / 3;
            ink = Build(inkPen); pencil = Build(pencilPen);
        }

        static Mesh Build(Pen pen)
        {
            var m = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(pen.a); m.SetNormals(pen.b); m.SetUVs(0, pen.at); m.SetUVs(1, pen.more);
            m.SetTriangles(pen.index, 0);
            return m;
        }
    }
}
