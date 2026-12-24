using System;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary> The small tables the print is made with: random values, blue noise and the sizes of dots </summary>
    public static class HtTextures
    {
        static Texture2D Make(int w, int h, TextureFormat format, FilterMode filter, Color[] c)
        {
            var t = new Texture2D(w, h, format, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = filter, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels(c); t.Apply(false, true);
            return t;
        }

        public static Texture2D Noise()
        {
            var r = new System.Random(77);
            var c = new Color[65536];
            for (int i = 0; i < c.Length; i++) c[i] = new Color((float)r.NextDouble(), 0, 0, 1);
            return Make(256, 256, TextureFormat.RGBA32, FilterMode.Bilinear, c);
        }

        public const int Cells = 32;

        /// <summary> One point in each cell of a tile that repeats, pushed apart until they are evenly uneven </summary>
        public static Texture2D Points(out Vector2[] places)
        {
            var r = new System.Random(5);
            var p = new Vector2[Cells * Cells];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2((float)r.NextDouble(), (float)r.NextDouble());
            for (int round = 0; round < 3; round++)
                for (int y = 0; y < Cells; y++)
                    for (int x = 0; x < Cells; x++)
                    {
                        int i = y * Cells + x;
                        var push = Vector2.zero;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                var q = p[((y + dy + Cells) % Cells) * Cells + (x + dx + Cells) % Cells] + new Vector2(dx, dy);
                                var away = p[i] - q;
                                float far = away.magnitude;
                                if (far < 1.1f) push += away / Mathf.Max(far, 0.05f) * (1.1f - far);
                            }
                        p[i] += push * 0.15f;
                        p[i] = new Vector2(Mathf.Clamp(p[i].x, 0.02f, 0.98f), Mathf.Clamp(p[i].y, 0.02f, 0.98f));
                    }
            var c = new Color[p.Length];
            for (int i = 0; i < p.Length; i++) c[i] = new Color(p[i].x, p[i].y, 0, 1);
            places = p;
            return Make(Cells, Cells, TextureFormat.RGBAHalf, FilterMode.Point, c);
        }

        /// <summary>
        /// The radius, in cells, that dots must have to cover a share t of the page: the share of places nearer than r to a
        /// dot, turned round. Row 0 for the regular screen, row 1 for the stipple points
        /// </summary>
        public static Texture2D Quantiles(Vector2[] places)
        {
            const int Samples = 120000;
            var r = new System.Random(3);
            var grid = new float[Samples];
            var loose = new float[Samples];
            for (int s = 0; s < Samples; s++)
            {
                float x = (float)r.NextDouble() * Cells, y = (float)r.NextDouble() * Cells;
                int cx = (int)x, cy = (int)y;
                grid[s] = new Vector2(x - cx - 0.5f, y - cy - 0.5f).magnitude;
                float near = 9;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var p = places[((cy + dy + Cells) % Cells) * Cells + (cx + dx + Cells) % Cells];
                        float ex = cx + dx + p.x - x, ey = cy + dy + p.y - y;
                        near = Mathf.Min(near, ex * ex + ey * ey);
                    }
                loose[s] = Mathf.Sqrt(near);
            }
            Array.Sort(grid); Array.Sort(loose);
            var c = new Color[512];
            for (int i = 0; i < 256; i++)
            {
                int at = Mathf.Min(Samples - 1, (int)(i / 255f * Samples));
                c[i] = new Color(i == 0 ? 0 : grid[at], 0, 0, 1);
                c[256 + i] = new Color(i == 0 ? 0 : loose[at], 0, 0, 1);
            }
            var t = Make(256, 2, TextureFormat.RGBAHalf, FilterMode.Bilinear, c);
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary> Blue noise: each next rank goes where the earlier ones are thinnest </summary>
        public static Texture2D BlueNoise()
        {
            const int N = 64;
            var energy = new float[N * N];
            var taken = new bool[N * N];
            var c = new Color[N * N];
            var r = new System.Random(9);
            for (int i = 0; i < energy.Length; i++) energy[i] = (float)r.NextDouble() * 0.01f;
            var kernel = new float[13 * 13];
            for (int y = -6; y <= 6; y++)
                for (int x = -6; x <= 6; x++) kernel[(y + 6) * 13 + x + 6] = Mathf.Exp(-(x * x + y * y) / 4.5f);
            for (int rank = 0; rank < N * N; rank++)
            {
                int best = 0; float least = float.MaxValue;
                for (int i = 0; i < energy.Length; i++)
                    if (!taken[i] && energy[i] < least) { least = energy[i]; best = i; }
                taken[best] = true;
                float v = (rank + 0.5f) / (N * N);
                c[best] = new Color(v, v, v, 1);
                for (int y = -6; y <= 6; y++)
                    for (int x = -6; x <= 6; x++)
                        energy[((best / N + y + N) % N) * N + (best % N + x + N) % N] += kernel[(y + 6) * 13 + x + 6];
            }
            return Make(N, N, TextureFormat.RGBA32, FilterMode.Bilinear, c);
        }
    }
}
