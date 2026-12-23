using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary> The clearing, built in code: firs, a log cabin with a lit window, a fence, rocks, dry grass </summary>
    public static class SnowPlace
    {
        /// <summary> Height of the land, the same as Land() in Snow.cginc </summary>
        public static float Land(float x, float z)
        {
            float h = 0.035f * Mathf.Sin(0.83f * x + 1.3f) * Mathf.Sin(0.71f * z + 0.4f) + 0.028f * Mathf.Sin(0.37f * x - 0.53f * z + 2.0f);
            float far = Mathf.Max(0, new Vector2(x, z - 1).magnitude - 10);
            return h + Mathf.Min(far * far * 0.022f, 2.2f) + Mathf.Min(far, 6) * 0.06f * Mathf.Sin(0.45f * x) * Mathf.Sin(0.38f * z);
        }

        static Vector3 On(float x, float z, float y = 0) => new Vector3(x, Land(x, z) + y, z);

        public static readonly Vector3 CabinAt = new Vector3(2.5f, 0, 5.4f);
        public const float CabinTurn = -24;
        public static readonly Vector3 WindowLocal = new Vector3(-0.62f, 0.95f, -1.22f);
        public static Vector3 WindowAt => CabinAt + Quaternion.Euler(0, CabinTurn, 0) * (WindowLocal + new Vector3(0, 0, -0.12f));
        public static Vector3 WindowOut => Quaternion.Euler(0, CabinTurn, 0) * Vector3.back;

        static Color Wood1 => new Color(0.30f, 0.14f, 0.055f);
        static Color Wood2 => new Color(0.09f, 0.05f, 0.03f);
        static Color Snowy => new Color(0.86f, 0.88f, 0.92f);
        static System.Random random;
        static float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        /// <summary> Circles (x, z, radius) that the fox walks round </summary>
        public static Mesh Build(List<Vector3> obstacles)
        {
            var pen = new SnowPen();
            random = new System.Random(73);
            obstacles.Clear();

            // Firs round the clearing: the near ones one by one, the far ones in a wood on the hills
            float[,] near = { { -6.2f, 3.6f, 4.3f }, { -4.6f, 6.6f, 3.3f }, { -2.4f, 8.4f, 4.6f }, { 0.1f, 9.6f, 3.6f }, { 6.0f, 7.4f, 4.4f }, { 7.4f, 4.2f, 3.0f },
                              { -8.6f, 0.4f, 3.8f }, { -7.6f, 8.8f, 5.0f }, { 8.6f, 9.8f, 4.8f }, { 8.2f, 0.6f, 3.6f }, { -3.6f, 4.4f, 1.25f }, { 5.4f, 3.2f, 1.0f } };
            for (int i = 0; i < near.GetLength(0); i++)
            {
                Fir(pen, On(near[i, 0], near[i, 1], -0.15f), near[i, 2], true);
                obstacles.Add(new Vector3(near[i, 0], near[i, 1], near[i, 2] * 0.17f + 0.15f));
            }
            for (int i = 0; i < 520; i++)
            {
                float a = R(-Mathf.PI, Mathf.PI), d = R(11.5f, 30);
                float x = Mathf.Sin(a) * d, z = 1 + Mathf.Cos(a) * d;
                if (z < -3 && Mathf.Abs(x) < 9) continue;
                // The wood opens towards the sun, or nothing of the clearing would see it
                if (x < 0 && Vector2.Angle(new Vector2(x, z), new Vector2(-0.88f, 0.47f)) < 17) continue;
                FarFir(pen, On(x, z, -0.25f), R(1.8f, 4.6f));
            }

            Cabin(pen);
            foreach (var o in new[] { new Vector3(1.6f, 5.2f, 1.5f), new Vector3(3.4f, 5.7f, 1.5f) }) obstacles.Add(o);

            Fence(pen, obstacles, new[] { new Vector2(-8.2f, 1.2f), new Vector2(-5.2f, 2.6f), new Vector2(-2.6f, 3.5f), new Vector2(-0.4f, 4.2f) });
            Fence(pen, obstacles, new[] { new Vector2(4.6f, 4.1f), new Vector2(5.6f, 2.0f), new Vector2(6.0f, -0.6f), new Vector2(5.8f, -3.0f) });

            // Rocks under snow and tufts of dry grass along the edges
            float[,] rocks = { { -4.6f, 0.9f, 0.42f }, { -4.1f, 0.6f, 0.2f }, { 4.7f, -0.2f, 0.3f }, { -3.0f, -3.6f, 0.26f } };
            for (int i = 0; i < rocks.GetLength(0); i++)
            {
                float x = rocks[i, 0], z = rocks[i, 1], s = rocks[i, 2];
                pen.Lump(On(x, z, s * 0.15f), new Vector3(s, s * 0.6f, s * 0.8f), Quaternion.Euler(0, R(0, 360), 0), new Color(0.07f, 0.07f, 0.08f), SnowPen.Plain, 1, 0.12f);
                pen.Lump(On(x, z, s * 0.55f), new Vector3(s * 0.8f, s * 0.3f, s * 0.65f), Quaternion.identity, Snowy, SnowPen.Snow, 0, 0.08f);
                obstacles.Add(new Vector3(x, z, s));
            }
            foreach (var t in new[] { new Vector2(-4.4f, 1.5f), new Vector2(-3.7f, -0.9f), new Vector2(-2.7f, 3.0f), new Vector2(-1.2f, 3.5f), new Vector2(4.6f, 1.2f), new Vector2(3.9f, -2.9f), new Vector2(-5.2f, -1.8f), new Vector2(5.0f, 2.8f), new Vector2(-2.1f, -3.2f), new Vector2(-6.4f, 1.6f) })
                for (int i = 0; i < 26; i++)
                {
                    var foot = On(t.x + R(-0.12f, 0.12f), t.y + R(-0.12f, 0.12f), -0.03f);
                    var tip = foot + new Vector3(R(-0.14f, 0.14f), R(0.1f, 0.34f), R(-0.14f, 0.14f));
                    var w = new Vector3(R(-1, 1), 0, R(-1, 1)).normalized * 0.006f;
                    pen.Tri(foot - w, foot + w, tip, new Color(0.32f, 0.2f, 0.08f), SnowPen.Needles);
                }
            return pen.Build("Snow place");
        }

        // Far off a fir is a stack of ragged skirts, each white on top
        static void FarFir(SnowPen pen, Vector3 foot, float tall)
        {
            var green = new Color(0.02f, 0.05f, 0.04f) * R(0.7f, 1.3f); green.a = 1;
            float turn = R(0, 6);
            for (int k = 0; k < 6; k++)
            {
                float f = k / 6f, reach = tall * (0.26f * (1 - f) + 0.05f), low = tall * (0.08f + 0.8f * f);
                var top = foot + Vector3.up * (low + reach * 0.95f);
                const int points = 14;
                Vector3 Rim(int i)
                {
                    float a = turn + k + i * Mathf.PI * 2 / points, r = reach * (i % 2 == 0 ? 1.15f : 0.7f);
                    return foot + new Vector3(Mathf.Cos(a) * r, low - (i % 2 == 0 ? reach * 0.12f : 0), Mathf.Sin(a) * r);
                }
                for (int i = 0; i < points; i++)
                {
                    Vector3 a = Rim(i), b = Rim((i + 1) % points);
                    var mid = Vector3.Lerp((a + b) / 2, top, 0.3f);
                    pen.Tri(a, mid, b, green, SnowPen.Needles, -0.02f);
                    pen.Tri(a, top, mid, green, SnowPen.Needles, -0.28f);
                    pen.Tri(mid, top, b, green, SnowPen.Needles, -0.16f);
                }
            }
        }

        static void Fir(SnowPen pen, Vector3 foot, float tall, bool near)
        {
            var green = new Color(0.022f, 0.062f, 0.042f) * R(0.75f, 1.3f); green.a = 1;
            pen.Bar(foot, foot + Vector3.up * tall * 0.93f, tall * 0.035f, 0.008f, near ? 8 : 4, Wood2, SnowPen.Wood);
            int tiers = near ? Mathf.RoundToInt(6 + tall * 2.2f) : 6;
            float turn = R(0, 6);
            for (int k = 0; k < tiers; k++)
            {
                float f = (float)k / tiers;
                float y = tall * (0.15f + 0.82f * f), reach = tall * 0.27f * Mathf.Pow(1 - f, 0.85f) + tall * 0.035f;
                int branches = near ? Mathf.RoundToInt(11 - f * 4) : 7;
                turn += 0.6f;
                for (int b = 0; b < branches; b++)
                {
                    float a = turn + b * Mathf.PI * 2 / branches + R(-0.2f, 0.2f);
                    var out1 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Branch(pen, foot + Vector3.up * (y + R(-0.04f, 0.04f) * tall * 0.3f), out1, reach * R(0.8f, 1.15f), green, near);
                }
            }
            // The leading shoot, with its cap of snow
            var top = foot + Vector3.up * tall * 0.9f;
            pen.Bar(top, top + Vector3.up * tall * 0.13f, tall * 0.04f, 0, near ? 8 : 5, green, SnowPen.Needles, -0.22f);
            if (near) pen.Lump(top + Vector3.up * tall * 0.05f, new Vector3(0.03f, 0.05f, 0.03f) * tall * 0.6f, Quaternion.identity, Snowy, SnowPen.Snow);
        }

        // A flat bough that droops and lifts again at the tip, with a ragged edge; near ones carry a pad of snow
        static void Branch(SnowPen pen, Vector3 root, Vector3 out1, float reach, Color green, bool near)
        {
            var side = Vector3.Cross(Vector3.up, out1);
            int parts = near ? 6 : 2;
            Vector3 Spine(float t) => root + out1 * (reach * t) + Vector3.up * (reach * (-0.55f * t + 0.3f * t * t * t));
            float Half(float t) => reach * 0.30f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.82f + 0.16f));
            for (int i = 0; i < parts; i++)
            {
                float a = (float)i / parts, b = (i + 1f) / parts;
                float jag = near && i % 2 == 0 ? 1.25f : 0.8f;
                Vector3 p = Spine(a), q = Spine(b), tooth = Spine(Mathf.Min(1, b + 0.04f)) - Vector3.up * reach * 0.05f;
                float w = Half((a + b) * 0.5f) * jag;
                pen.Tri(p, tooth + side * w, q, green, SnowPen.Needles, 0.25f);
                pen.Tri(p, q, tooth - side * w, green, SnowPen.Needles, 0.25f);
            }
            if (!near) { pen.Tri(Spine(0.15f) + Vector3.up * 0.03f, Spine(0.8f) + side * Half(0.6f) * 0.5f, Spine(0.8f) - side * Half(0.6f) * 0.5f, Snowy, SnowPen.Snow); return; }
            if (random.NextDouble() < 0.15) return;
            int first = pen.Count, along = 7;
            float heap = reach * R(0.08f, 0.13f), start = R(0.12f, 0.25f), end = R(0.72f, 0.9f);
            for (int i = 0; i <= along; i++)
            {
                float t = (float)i / along, u = Mathf.Lerp(start, end, t), swell = Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.PI * (t * 0.96f + 0.02f))));
                var c = Spine(u);
                float w = Half(u) * 0.66f * swell;
                for (int j = 0; j <= 6; j++)
                {
                    float s = j / 3f - 1, up = Mathf.Sqrt(Mathf.Max(0, 1 - s * s));
                    var p = c + side * (s * w) + Vector3.up * (up * heap * swell + 0.004f);
                    var n = (Vector3.up * (0.35f + up) + side * (s * 1.2f) + out1 * (t - 0.5f) * 1.2f).normalized;
                    pen.Vertex(p, n, Snowy, SnowPen.Snow);
                }
            }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < 6; j++)
                {
                    int k = first + i * 7 + j;
                    pen.Triangle(k, k + 1, k + 8); pen.Triangle(k, k + 8, k + 7);
                }
        }

        static void Cabin(SnowPen pen)
        {
            var turn = Quaternion.Euler(0, CabinTurn, 0);
            var at = new Vector3(CabinAt.x, Land(CabinAt.x, CabinAt.z) - 0.08f, CabinAt.z);
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            const float W = 1.55f, D = 1.15f, H = 1.65f, rad = 0.095f, ridge = 2.55f;
            // Walls of logs that cross at the corners
            for (float y = rad; y < H; y += rad * 1.82f)
            {
                var c = Wood1 * R(0.75f, 1.2f); c.a = 1;
                pen.Bar(P(-W - 0.16f, y, -D), P(W + 0.16f, y, -D), rad, rad, 10, c, SnowPen.Wood);
                pen.Bar(P(-W - 0.16f, y, D), P(W + 0.16f, y, D), rad, rad, 10, c, SnowPen.Wood);
                pen.Bar(P(-W, y + rad * 0.9f, -D - 0.16f), P(-W, y + rad * 0.9f, D + 0.16f), rad, rad, 10, c, SnowPen.Wood);
                pen.Bar(P(W, y + rad * 0.9f, -D - 0.16f), P(W, y + rad * 0.9f, D + 0.16f), rad, rad, 10, c, SnowPen.Wood);
            }
            // Gables of upright boards
            for (int side = -1; side <= 1; side += 2)
                for (float z = -D; z < D - 0.01f; z += 0.23f)
                {
                    float Top(float q) => H + (ridge - H) * Mathf.Clamp01(1 - Mathf.Abs(q) / D) - 0.02f;
                    var c = Wood1 * R(0.6f, 1.0f); c.a = 1;
                    pen.Quad(P(side * W, H, z), P(side * W, H, z + 0.215f), P(side * W, Top(z + 0.215f), z + 0.215f), P(side * W, Top(z), z), c, SnowPen.Wood);
                }
            // Roof: boards, and on them a thick bed of snow with round edges
            const float over = 0.34f, ex = W + 0.34f;
            float slope = (ridge - H) / D;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Roof(float x, float v, float lift) => P(x, ridge - slope * v * (D + over) + lift, side * v * (D + over));
                pen.Box(Roof(0, 0.5f, 0), new Vector3(ex * 2, 0.08f, (D + over) * Mathf.Sqrt(1 + slope * slope)), turn * Quaternion.Euler(Mathf.Atan(slope) * Mathf.Rad2Deg * side, 0, 0), Wood2, SnowPen.Wood);
                const int nx = 34, nv = 14;
                Vector3 Bed(int i, int j)
                {
                    float x = Mathf.Lerp(-ex - 0.03f, ex + 0.03f, (float)i / nx), v = (float)j / nv * 1.04f;
                    float edge = Mathf.Min(Mathf.Min(i, nx - i) / 4f, (nv - j) / 2.5f);
                    float thick = 0.19f * Mathf.Sqrt(Mathf.Clamp01(edge)) * (1 + 0.12f * Mathf.Sin(x * 5 + side) * Mathf.Sin(v * 7));
                    return Roof(x, v, 0.06f + thick + (j == nv ? -0.05f : 0));
                }
                int first = pen.Count;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        var a = Bed(Mathf.Min(i + 1, nx), j) - Bed(Mathf.Max(i - 1, 0), j);
                        var b = Bed(i, Mathf.Min(j + 1, nv)) - Bed(i, Mathf.Max(j - 1, 0));
                        var n = Vector3.Cross(a, b).normalized; if (n.y < 0) n = -n;
                        pen.Vertex(Bed(i, j), n, Snowy, SnowPen.Snow);
                    }
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int k = first + j * (nx + 1) + i;
                        pen.Triangle(k, k + 1, k + nx + 2); pen.Triangle(k, k + nx + 2, k + nx + 1);
                    }
                // Icicles under the eave
                for (float x = -ex + 0.1f; x < ex - 0.1f; x += R(0.07f, 0.19f))
                {
                    var top = Roof(x, 1.01f, 0.01f);
                    pen.Bar(top, top + Vector3.down * R(0.05f, 0.24f), R(0.01f, 0.022f), 0, 5, new Color(0.55f, 0.7f, 0.85f), SnowPen.Eye);
                }
            }
            pen.Bar(P(-ex, ridge + 0.17f, 0), P(ex, ridge + 0.17f, 0), 0.12f, 0.12f, 10, Snowy, SnowPen.Snow);
            // Chimney of stones
            for (int k = 0; k < 7; k++)
                pen.Box(P(0.85f, 2.0f + k * 0.17f, 0.45f), new Vector3(0.36f, 0.155f, 0.36f), turn * Quaternion.Euler(0, R(-5, 5), 0), new Color(0.12f, 0.11f, 0.11f) * R(0.7f, 1.3f), SnowPen.Plain, 0.4f);
            pen.Lump(P(0.85f, 3.13f, 0.45f), new Vector3(0.23f, 0.09f, 0.23f), turn, Snowy, SnowPen.Snow, 0, 0.1f);

            // The lit window, its frame and bars
            Window(pen, P, turn, WindowLocal.x, WindowLocal.y, -D - 0.1f);
            // Door and step
            for (int k = 0; k < 5; k++) pen.Box(P(0.55f + k * 0.14f - 0.0f, 0.72f, -D - 0.09f), new Vector3(0.132f, 1.34f, 0.05f), turn, Wood2 * R(0.8f, 1.3f), SnowPen.Wood);
            pen.Lump(P(0.66f, 0.75f, -D - 0.13f), Vector3.one * 0.028f, turn, new Color(0.35f, 0.25f, 0.08f), SnowPen.Eye);
            pen.Box(P(0.83f, 1.43f, -D - 0.1f), new Vector3(0.86f, 0.08f, 0.09f), turn, Wood1, SnowPen.Wood, 1);
            // Snow drifted against the walls
            for (float x = -W; x < W + 0.1f; x += 0.42f)
            {
                if (x > 0.3f && x < 1.3f) continue;
                pen.Lump(P(x, 0.02f, -D - 0.12f), new Vector3(0.38f, R(0.12f, 0.2f), 0.26f), turn, Snowy, SnowPen.Snow, 0, 0.08f);
            }
            for (float z = -D; z < D + 0.1f; z += 0.45f)
                pen.Lump(P(-W - 0.1f, 0.02f, z), new Vector3(0.26f, R(0.14f, 0.24f), 0.4f), turn, Snowy, SnowPen.Snow, 0, 0.08f);
            // A stack of fire wood by the door
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 5 - row; k++)
                {
                    float x = -1.5f + k * 0.15f + row * 0.075f;
                    pen.Bar(P(x, 0.2f + row * 0.13f, -D - 0.5f), P(x, 0.2f + row * 0.13f, -D - 0.12f), 0.07f, 0.07f, 8, new Color(0.3f, 0.18f, 0.08f) * R(0.7f, 1.1f), SnowPen.Wood);
                }
            pen.Lump(P(-1.2f, 0.56f, -D - 0.32f), new Vector3(0.3f, 0.09f, 0.22f), turn, Snowy, SnowPen.Snow, 0, 0.1f);
        }

        static void Window(SnowPen pen, System.Func<float, float, float, Vector3> P, Quaternion turn, float x, float y, float z)
        {
            const float w = 0.34f, h = 0.3f;
            pen.Quad(P(x - w, y - h, z), P(x + w, y - h, z), P(x + w, y + h, z), P(x - w, y + h, z), Color.white, SnowPen.Window);
            var frame = new Color(0.2f, 0.11f, 0.05f);
            pen.Box(P(x, y - h - 0.035f, z - 0.02f), new Vector3(w * 2 + 0.16f, 0.07f, 0.13f), turn, frame, SnowPen.Wood);
            pen.Box(P(x, y + h + 0.035f, z - 0.01f), new Vector3(w * 2 + 0.14f, 0.07f, 0.09f), turn, frame, SnowPen.Wood);
            for (int s = -1; s <= 1; s += 2) pen.Box(P(x + s * (w + 0.035f), y, z - 0.01f), new Vector3(0.07f, h * 2, 0.09f), turn, frame, SnowPen.Wood);
            pen.Box(P(x, y, z - 0.012f), new Vector3(0.035f, h * 2, 0.03f), turn, frame, SnowPen.Wood);
            pen.Box(P(x, y, z - 0.012f), new Vector3(w * 2, 0.035f, 0.03f), turn, frame, SnowPen.Wood);
            pen.Lump(P(x, y - h + 0.02f, z - 0.05f), new Vector3(w + 0.06f, 0.045f, 0.08f), turn, Snowy, SnowPen.Snow, 0, 0.12f);
        }

        static void Fence(SnowPen pen, List<Vector3> obstacles, Vector2[] line)
        {
            var posts = new List<Vector2>();
            for (int i = 0; i + 1 < line.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(line[i], line[i + 1]) / 0.95f));
                for (int k = 0; k < n; k++) posts.Add(Vector2.Lerp(line[i], line[i + 1], (float)k / n));
            }
            posts.Add(line[line.Length - 1]);
            for (int i = 0; i < posts.Count; i++)
            {
                var p = posts[i];
                var top = On(p.x, p.y, R(0.62f, 0.72f));
                pen.Bar(On(p.x, p.y, -0.2f), top, 0.062f, 0.055f, 9, Wood1 * R(0.7f, 1.1f), SnowPen.Wood);
                pen.Lump(top + Vector3.up * 0.03f, new Vector3(0.085f, 0.065f, 0.085f), Quaternion.identity, Snowy, SnowPen.Snow, 0, 0.06f);
                obstacles.Add(new Vector3(p.x, p.y, 0.2f));
                if (i + 1 >= posts.Count) continue;
                var q = posts[i + 1];
                obstacles.Add(new Vector3((p.x + q.x) / 2, (p.y + q.y) / 2, 0.3f));
                foreach (float h in new[] { 0.27f, 0.52f })
                {
                    Vector3 a = On(p.x, p.y, h + R(-0.03f, 0.03f)), b = On(q.x, q.y, h + R(-0.03f, 0.03f));
                    pen.Bar(a, b, 0.032f, 0.032f, 7, Wood1 * R(0.8f, 1.2f), SnowPen.Wood);
                    pen.Bar(Vector3.Lerp(a, b, 0.06f) + Vector3.up * 0.033f, Vector3.Lerp(a, b, 0.94f) + Vector3.up * 0.033f, 0.026f, 0.022f, 7, Snowy, SnowPen.Snow);
                }
            }
        }
    }
}
