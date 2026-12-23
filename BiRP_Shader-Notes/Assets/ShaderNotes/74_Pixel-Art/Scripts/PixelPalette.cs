using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    public enum PixelMat
    {
        Sky, Cloud, Grass, Rock, Path, Sea, Shallow, Foam, Stream, Fall, Wall, Wall2, Timber, RoofRed, RoofBlue, Stone, Leaf, Pine, Leaf2,
        Trunk, Sail, Window, Lamp, Iron, Cape, Skin, Hat, Legs, Hull, BoatSail, Bird, Smoke, Hay, FlowerRed, FlowerYellow, FlowerWhite, Scarf, Count
    }

    public enum PixelColours { Original, FromPicture, FourTones, Free }

    /// <summary>
    /// Every colour of the picture. Each material has five steps of light: the shadows lean to blue violet and the lights
    /// to yellow, worked out in OKLab, and each step is then the nearest colour of a small palette
    /// </summary>
    public static class PixelPalette
    {
        public const int Steps = 5, Moods = 3, Rows = 64; // moods: day, dusk, lamp light

        public static readonly int[] Original =
        {
            0x1b1830, 0x2d2648, 0x45325c, 0x6e4a70, 0x243a5e, 0x2f5f8c, 0x3d8da6, 0x66bcb4,
            0xabdfcb, 0xf4f1de, 0x1e3d40, 0x2e5e48, 0x4a8a48, 0x82b34c, 0xbfce5c, 0x4a2c3a,
            0x74453c, 0xa56244, 0xcc8c58, 0xe8bb78, 0xf6e1a8, 0x80304a, 0xb84a4c, 0xe0784a,
            0xf2ac4e, 0xffd872, 0x3c4260, 0x5d6786, 0x8992aa, 0xbac3d0, 0x6f9fd8, 0xdc9a8c
        };

        public static readonly int[] Tones = { 0x221c38, 0x4d5478, 0x8fa890, 0xf0ebc8 };

        // Day and dusk colour of each material, and what may be done to it: 1 dithered, 2 light edges, 4 dark outline
        struct Entry { public int day, dusk, flags; public Entry(int d, int k, int f) { day = d; dusk = k; flags = f; } }
        const int D = 1, E = 2, O = 4;

        static readonly Entry[] Table =
        {
            new Entry(0x8cc4ea, 0x6e4a70, D), new Entry(0xf4f1de, 0xdc9a8c, 0), new Entry(0x74a84a, 0x46705a, D | O), new Entry(0x9c705c, 0x6c5468, O),
            new Entry(0xd9ac70, 0x9c7266, O), new Entry(0x34749c, 0x363a68, D), new Entry(0x49a0ac, 0x3c5a82, D), new Entry(0xe4f4e4, 0xb8b0cc, 0),
            new Entry(0x66bcb4, 0x45628c, 0), new Entry(0x78c4c4, 0x6478a4, O), new Entry(0xf0dcae, 0xb89090, E | O), new Entry(0xe0a878, 0xa87078, E | O),
            new Entry(0x84503e, 0x5c3848, O), new Entry(0xc4544a, 0x8c3c54, E | O), new Entry(0x4f74a4, 0x48487c, E | O), new Entry(0xa8a4b0, 0x746c88, E | O),
            new Entry(0x5c9a46, 0x3a625a, O), new Entry(0x35705a, 0x2a4a58, O), new Entry(0x9cac44, 0x6c7454, O), new Entry(0x7c4e3c, 0x523444, O),
            new Entry(0xf0e8d0, 0xb8a0ac, E | O), new Entry(0x44506e, 0xffd872, O), new Entry(0xf6e1a8, 0xffe89a, O), new Entry(0x3c4260, 0x2d2648, O),
            new Entry(0xd0504a, 0x9c3c50, O), new Entry(0xf0c090, 0xc08880, O), new Entry(0xf8d458, 0x986c58, E | O), new Entry(0x45425c, 0x2d2648, O),
            new Entry(0xa85c44, 0x6c3c4c, E | O), new Entry(0xf6efd8, 0xc4a4b0, E | O), new Entry(0x34304c, 0x1b1830, 0), new Entry(0xd4d8e0, 0x9890ac, 0),
            new Entry(0xe0bc58, 0x9c7c5c, E | O), new Entry(0xe86458, 0xa04860, 0), new Entry(0xf8d458, 0xb89460, 0), new Entry(0xf8f4e8, 0xb4accc, 0),
            new Entry(0x3d8da6, 0x3c5a82, O)
        };

        public static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        public static Vector3 ToOklab(Color c)
        {
            float r = Mathf.GammaToLinearSpace(c.r), g = Mathf.GammaToLinearSpace(c.g), b = Mathf.GammaToLinearSpace(c.b);
            float l = Mathf.Pow(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b, 1 / 3f);
            float m = Mathf.Pow(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b, 1 / 3f);
            float s = Mathf.Pow(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b, 1 / 3f);
            return new Vector3(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s, 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s, 0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
        }

        public static Color FromOklab(Vector3 c)
        {
            float l = c.x + 0.3963377774f * c.y + 0.2158037573f * c.z, m = c.x - 0.1055613458f * c.y - 0.0638541728f * c.z, s = c.x - 0.0894841775f * c.y - 1.2914855480f * c.z;
            l = l * l * l; m = m * m * m; s = s * s * s;
            float r = 4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s, g = -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s, b = -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s;
            return new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(g)), Mathf.LinearToGammaSpace(Mathf.Clamp01(b)), 1);
        }

        static Color Base(int m, int mood)
        {
            if (mood == 0) return Hex(Table[m].day);
            if (mood == 1) return Hex(Table[m].dusk);
            if (m == (int)PixelMat.Window || m == (int)PixelMat.Lamp) return Hex(Table[m].dusk);
            // Lamp light: the colour of the day under an orange flame
            var d = Hex(Table[m].day);
            return new Color(Mathf.Min(1, d.r * 1.08f + 0.08f), d.g * 0.86f + 0.04f, d.b * 0.6f);
        }

        /// <summary> The colour a step of light should have, before any palette </summary>
        public static Vector3 Ideal(int m, int mood, int step)
        {
            // The sky is a gradient, not a lit thing: its steps run from the horizon up
            if (m == (int)PixelMat.Sky)
            {
                int[][] sky = { new[] { 0xf6e1a8, 0xabdfcb, 0x9ccce8, 0x8cbce6, 0x6f9fd8 }, new[] { 0xf2ac4e, 0xdc9a8c, 0x6e4a70, 0x45325c, 0x2d2648 } };
                return ToOklab(Hex(sky[mood == 0 ? 0 : 1][step]));
            }
            var lab = ToOklab(Base(m, mood));
            float[] light = { -0.29f, -0.17f, -0.075f, 0, 0.09f };
            float[] cool = { 1, 0.75f, 0.4f, 0, 0 }, warm = { 0, 0, 0, 0.1f, 1 };
            float soft = m == (int)PixelMat.Foam || m == (int)PixelMat.Cloud || m == (int)PixelMat.Smoke ? 0.45f : 1;
            lab.x = Mathf.Clamp(lab.x + light[step] * soft * (mood == 1 ? 0.85f : 1), 0.18f, 0.97f);
            lab.y += cool[step] * 0.012f * soft + warm[step] * 0.004f;
            lab.z += -cool[step] * 0.055f * soft + warm[step] * 0.038f;
            return lab;
        }

        public static int Nearest(Vector3 lab, Vector3[] palette)
        {
            int best = 0; float least = float.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                var d = palette[i] - lab;
                float e = d.x * d.x * 1.4f + d.y * d.y + d.z * d.z;
                if (e < least) { least = e; best = i; }
            }
            return best;
        }

        public static Vector3[] Labs(int[] colours)
        {
            var r = new Vector3[colours.Length];
            for (int i = 0; i < r.Length; i++) r[i] = ToOklab(Hex(colours[i]));
            return r;
        }

        /// <summary>
        /// A palette of n colours for one picture, by k-means in OKLab. seen[material, mood, step] is how many pixels of
        /// the picture ask for that colour. It starts from the most used one and then from the worst served, so it needs no dice
        /// </summary>
        public static Vector3[] FromPicture(float[] seen, int n)
        {
            var at = new List<Vector3>(); var weight = new List<float>();
            for (int i = 0; i < seen.Length; i++)
                if (seen[i] > 0) { at.Add(Ideal(i / Steps / Moods, i / Steps % Moods, i % Steps)); weight.Add(Mathf.Sqrt(seen[i])); }
            n = Mathf.Min(n, at.Count);
            var means = new List<Vector3>();
            int first = 0;
            for (int i = 1; i < at.Count; i++) if (weight[i] > weight[first]) first = i;
            means.Add(at[first]);
            while (means.Count < n)
            {
                int far = 0; float most = -1;
                for (int i = 0; i < at.Count; i++)
                {
                    float d = float.MaxValue;
                    foreach (var m in means) d = Mathf.Min(d, (at[i] - m).sqrMagnitude);
                    if (d * weight[i] > most) { most = d * weight[i]; far = i; }
                }
                means.Add(at[far]);
            }
            var result = means.ToArray();
            for (int turn = 0; turn < 12; turn++)
            {
                var sum = new Vector3[n]; var total = new float[n];
                for (int i = 0; i < at.Count; i++) { int k = Nearest(at[i], result); sum[k] += at[i] * weight[i]; total[k] += weight[i]; }
                for (int k = 0; k < n; k++) if (total[k] > 0) result[k] = sum[k] / total[k];
            }
            return result;
        }

        /// <summary>
        /// The table the shader reads: one row for each material and mood; columns 0 to 4 are the steps of light (in alpha,
        /// the tone for the four tone mode), 5 says what may be done to it and 6 is its plain colour
        /// </summary>
        public static void Fill(Texture2D table, PixelColours colours, Vector3[] fromPicture)
        {
            var palette = colours == PixelColours.FromPicture && fromPicture != null ? fromPicture : Labs(Original);
            var texels = new Color32[table.width * table.height];
            for (int mood = 0; mood < Moods; mood++)
            for (int m = 0; m < (int)PixelMat.Count; m++)
            {
                int row = mood * Rows + m, before = -1;
                for (int s = 0; s < Steps; s++)
                {
                    var want = Ideal(m, mood, s);
                    int k = Nearest(want, palette);
                    // Two steps that fall on the same colour flatten a form: take another near one if there is a lighter one
                    if (k == before && s >= 2 && s <= 3 && colours != PixelColours.Free)
                    {
                        float least = 0.012f;
                        for (int i = 0; i < palette.Length; i++)
                        {
                            float e = (palette[i] - want).sqrMagnitude;
                            if (i != before && palette[i].x > palette[before].x && e < least) { least = e; k = i; }
                        }
                    }
                    before = k;
                    Color c = colours == PixelColours.Free ? FromOklab(want) : FromOklab(palette[k]);
                    c.a = Mathf.Clamp01((want.x - 0.3f) / 0.55f);
                    texels[row * table.width + s] = c;
                }
                int f = Table[m].flags;
                texels[row * table.width + 5] = new Color32((byte)((f & D) != 0 ? 255 : 0), (byte)((f & E) != 0 ? 255 : 0), (byte)((f & O) != 0 ? 255 : 0), 255);
                texels[row * table.width + 6] = Base(m, mood);
            }
            table.SetPixels32(texels);
            table.Apply(false);
        }

        /// <summary> Thresholds in 0..1: an ordered matrix of 4 or 8, or blue noise of 32 made by void and cluster </summary>
        public static Texture2D Thresholds(int kind)
        {
            int n = kind == 0 ? 4 : kind == 1 ? 8 : 32;
            var rank = new int[n * n];
            if (kind < 2)
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int v = 0;
                        for (int bit = 1; bit < n; bit *= 2) v = v * 4 + (((x & bit) != 0) ^ ((y & bit) != 0) ? 2 : 0) + ((y & bit) != 0 ? 1 : 0);
                        rank[y * n + x] = v;
                    }
            }
            else BlueNoise(rank, n);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            var texels = new Color32[n * n];
            for (int i = 0; i < texels.Length; i++) { byte v = (byte)Mathf.RoundToInt((rank[i] + 0.5f) / (n * n) * 255); texels[i] = new Color32(v, v, v, 255); }
            t.SetPixels32(texels); t.Apply(false);
            return t;
        }

        // Each new point goes into the emptiest place of those already set: the order of arrival is the threshold
        static void BlueNoise(int[] rank, int n)
        {
            var crowd = new float[n * n];
            var taken = new bool[n * n];
            var random = new System.Random(7);
            for (int i = 0; i < crowd.Length; i++) crowd[i] = (float)random.NextDouble() * 1e-4f;
            for (int order = 0; order < n * n; order++)
            {
                int best = -1;
                for (int i = 0; i < n * n; i++) if (!taken[i] && (best < 0 || crowd[i] < crowd[best])) best = i;
                taken[best] = true; rank[best] = order;
                for (int i = 0; i < n * n; i++)
                {
                    int dx = Mathf.Abs(i % n - best % n), dy = Mathf.Abs(i / n - best / n);
                    dx = Mathf.Min(dx, n - dx); dy = Mathf.Min(dy, n - dy);
                    crowd[i] += Mathf.Exp(-(dx * dx + dy * dy) / 4.5f);
                }
            }
        }
    }
}
