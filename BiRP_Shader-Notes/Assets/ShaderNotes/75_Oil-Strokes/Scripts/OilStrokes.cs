using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Scatters the strokes over the surfaces of the world, evenly by area and always the same, and keeps them in still
    /// meshes: four corners a stroke, grouped by layer and place so that what is out of sight is not drawn
    /// </summary>
    public sealed class OilStrokes
    {
        /// <summary> Wanted strokes of the big, middle and accent layers: this much over distance squared, per unit of area </summary>
        public static readonly Vector3 K = new Vector3(1500, 9500, 14000);

        public struct Chunk { public Mesh mesh; public Bounds bounds; public int layer; public bool sky; }

        public readonly List<Chunk> chunks = new List<Chunk>();
        /// <summary> Where each stroke is anchored, by id </summary>
        public readonly List<Vector3> anchors = new List<Vector3>();
        public readonly List<byte> layers = new List<byte>(), kinds = new List<byte>();
        public int Count => anchors.Count;

        class Group
        {
            public readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Vector4> tangents = new List<Vector4>(), data = new List<Vector4>(), size = new List<Vector4>();
            public readonly List<Color32> colours = new List<Color32>();
            public readonly List<int> index = new List<int>();
            public Bounds bounds; public int layer; public bool sky;
        }

        readonly Dictionary<int, Group> groups = new Dictionary<int, Group>();
        readonly System.Random random = new System.Random(7575);
        float Next() => (float)random.NextDouble();

        void Add(int layer, OilKind kind, Vector3 p, Vector3 n, Vector3 along, OilMat mat, float sway, float bob, float generated, float length, float width)
        {
            int sector;
            if (kind == OilKind.Sky) sector = 100000 + Mathf.FloorToInt((Mathf.Atan2(p.z, p.x) + Mathf.PI) * 2.546f) * 2 + (p.y > 45 ? 1 : 0);
            else sector = Mathf.FloorToInt((p.x + 500) / 24) * 100 + Mathf.FloorToInt((p.z + 500) / 24);
            int key = sector * 4 + layer;
            if (!groups.TryGetValue(key, out var g)) groups[key] = g = new Group { bounds = new Bounds(p, Vector3.one * 3), layer = layer, sky = kind == OilKind.Sky };
            g.bounds.Encapsulate(p + Vector3.one * 2.5f); g.bounds.Encapsulate(p - Vector3.one * 2.5f);
            int id = anchors.Count, first = g.points.Count;
            anchors.Add(p); layers.Add((byte)layer); kinds.Add((byte)kind);
            float rank = Next(), own = Next();
            var colour = new Color32((byte)mat, (byte)(sway * 255), (byte)(bob * 255), (byte)random.Next(8));
            for (int c = 0; c < 4; c++)
            {
                g.points.Add(p); g.normals.Add(n);
                g.tangents.Add(new Vector4(along.x, along.y, along.z, (int)kind + 10 * layer));
                g.data.Add(new Vector4(c == 1 || c == 2 ? 1 : -1, c > 1 ? 1 : -1, rank, id));
                g.size.Add(new Vector4(generated, length, width, own));
                g.colours.Add(colour);
            }
            foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) g.index.Add(first + k);
        }

        public OilStrokes(OilWorld world, Vector3 eye)
        {
            foreach (var f in world.faces) Scatter(f, eye);
            foreach (var l in world.lines) Along(l, eye);
            foreach (var top in world.chimneys)
                for (int i = 0; i < 48; i++)
                    Add(i < 16 ? 1 : 2, OilKind.Smoke, top, Vector3.up, new Vector3(1, 0.5f, 0), OilMat.Smoke, 0, 0, 1, i < 16 ? 0.55f : 0.36f, i < 16 ? 0.34f : 0.2f);
            foreach (var g in groups.Values)
            {
                var mesh = new Mesh { indexFormat = g.points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(g.points); mesh.SetNormals(g.normals); mesh.SetTangents(g.tangents);
                mesh.SetUVs(0, g.data); mesh.SetUVs(1, g.size); mesh.SetColors(g.colours); mesh.SetTriangles(g.index, 0);
                mesh.bounds = g.bounds;
                chunks.Add(new Chunk { mesh = mesh, bounds = g.bounds, layer = g.layer, sky = g.sky });
            }
            // Small strokes first: what they cover is not shaded again
            chunks.Sort((a, b) => a.layer != b.layer ? b.layer - a.layer : a.sky.CompareTo(b.sky));
            groups.Clear();
        }

        void Scatter(OilFace f, Vector3 eye)
        {
            Vector3 cross = Vector3.Cross(f.b.p - f.a.p, f.c.p - f.a.p);
            float area = cross.magnitude * 0.5f;
            if (area < 1e-5f) return;
            Vector3 middle = (f.a.p + f.b.p + f.c.p) / 3;
            Vector3 mean = (f.a.n + f.b.n + f.c.n).normalized;
            for (int layer = 1; layer <= 2; layer++)
            {
                float generated, length = layer == 1 ? 2.55f : 2.9f, width = layer == 1 ? 1.2f : 1.12f;
                float expected;
                if (f.kind == OilKind.Sky)
                {
                    // By solid angle, the same wherever one stands
                    float radius = middle.magnitude;
                    float each = (layer == 1 ? 1000f : 4600f);
                    expected = area / (radius * radius) * each;
                    generated = each / (radius * radius);
                    length = layer == 1 ? 2.5f : 2.5f; width = 1.35f;
                    if (middle.y < -4) return;
                }
                else
                {
                    float distance = Vector3.Distance(eye, middle);
                    float near = Mathf.Clamp(distance * 0.72f, 11, 80);
                    float cosine = Mathf.Clamp(Mathf.Abs(Vector3.Dot(mean, (eye - middle) / distance)) * 1.25f, 0.34f, 1);
                    generated = (layer == 1 ? K.x : K.y) * cosine / (near * near) * f.density;
                    // Out of the way of the first view: still painted, more coarsely
                    if (middle.z < -34 || Mathf.Abs(middle.x) > 45) generated *= 0.55f;
                    expected = area * generated;
                }
                int count = (int)expected + (Next() < expected - (int)expected ? 1 : 0);
                float u = Next(), v = Next();
                for (int i = 0; i < count; i++)
                {
                    // Low discrepancy: even, without clumps or rows
                    u = Mathf.Repeat(u + 0.7548777f, 1); v = Mathf.Repeat(v + 0.5698403f, 1);
                    float a = u, b = v;
                    if (a + b > 1) { a = 1 - a; b = 1 - b; }
                    float c = 1 - a - b;
                    Vector3 p = f.a.p * c + f.b.p * a + f.c.p * b;
                    Vector3 n = (f.a.n * c + f.b.n * a + f.c.n * b).normalized;
                    var kind = f.kind;
                    Add(layer, kind, p, n, Way(f, p, n), f.mat, f.a.sway * c + f.b.sway * a + f.c.sway * b, f.a.bob, generated, length * f.size, width * f.size);
                }
            }
        }

        // Which way the brush goes at a point
        Vector3 Way(OilFace f, Vector3 p, Vector3 n)
        {
            float a = Mathf.PerlinNoise(p.x * 0.19f + 31, p.z * 0.19f + p.y * 0.23f) - 0.5f;
            if (f.kind == OilKind.Sky)
            {
                // Round the clouds: across the dome, curling with a slow noise
                var d = p.normalized;
                var level = Vector3.Cross(Vector3.up, d).normalized;
                var rise = Vector3.Cross(d, level);
                float turn = (Mathf.PerlinNoise(d.x * 4.3f + 11, d.y * 7 + d.z * 4.3f) - 0.5f) * 3.4f;
                return level * Mathf.Cos(turn) + rise * Mathf.Sin(turn);
            }
            Vector3 way = f.flow;
            if (f.mat == OilMat.Tree || f.mat == OilMat.Willow && f.kind == OilKind.Surface)
            {
                way = Quaternion.AngleAxis(a * 340, n) * Vector3.Cross(n, Vector3.up);
                if (f.mat == OilMat.Willow) way = Vector3.down + way * 0.4f;
            }
            if (way == Vector3.zero) way = Vector3.Cross(Vector3.up, n);
            if (way.sqrMagnitude < 1e-4f) way = Vector3.right;
            var jitter = f.mat == OilMat.Wheat || f.mat == OilMat.Grass || f.mat == OilMat.Hill || f.mat == OilMat.FarHill ? 0.9f : 0.18f;
            way = Vector3.ProjectOnPlane(way.normalized, n).normalized;
            return Quaternion.AngleAxis(a * jitter * 60, n) * way;
        }

        // Strokes along a thin thing, one after another, each a little longer than its share
        void Along(OilLine l, Vector3 eye)
        {
            var along = l.b - l.a;
            float length = along.magnitude;
            if (length < 1e-4f) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / Mathf.Max(0.5f, l.width * 7)));
            float piece = length / count;
            var toEye = (eye - l.a).normalized;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                var p = l.a + along * t;
                Add(3, l.kind == OilKind.Upright ? OilKind.Line : l.kind, p, toEye, along / length, l.mat, l.sway * t, l.bob, 1, piece * (count > 1 ? 1.45f : 1.2f), l.width * 1.25f);
            }
        }

        public void Release()
        {
            foreach (var c in chunks) Object.DestroyImmediate(c.mesh);
            chunks.Clear();
        }

        /// <summary> Eight brush strokes, one above another: alpha says where the paint is, green its height, red its streaks </summary>
        public static Texture2D Brushes()
        {
            const int W = 256, H = 64;
            var pixels = new Color32[W * H * 8];
            var r = new System.Random(19);
            for (int b = 0; b < 8; b++)
            {
                float seed = (float)r.NextDouble() * 100;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W, v = (y + 0.5f) / H * 2 - 1;
                        float bristle = Mathf.PerlinNoise(seed + v * 9, u * 1.4f) * 0.65f + Mathf.PerlinNoise(seed + v * 27, u * 3) * 0.35f;
                        // Round where the brush lands, thinner and split where it leaves
                        float half = 0.80f + (Mathf.PerlinNoise(seed + 7, u * 5) - 0.5f) * 0.34f - Mathf.Pow(u, 3) * 0.2f;
                        float start = Mathf.Clamp01(u / 0.14f);
                        half *= Mathf.Sqrt(Mathf.Max(0, 1 - (1 - start) * (1 - start)));
                        float end = 0.97f - Mathf.PerlinNoise(seed + v * 7, 3.3f) * 0.24f;
                        float bent = v - Mathf.Sin(u * Mathf.PI) * (Mathf.PerlinNoise(seed, 9) - 0.5f) * 0.3f;
                        bool paint = Mathf.Abs(bent) < half && u < end && bristle > Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1, u)) * 0.52f - 0.02f;
                        float edge = Mathf.Clamp01(Mathf.Abs(bent) / Mathf.Max(half, 0.01f));
                        float height = 0.38f + (bristle - 0.5f) * 1.3f + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.95f, edge)) * 0.24f + Mathf.Clamp01(1 - Mathf.Abs(u - 0.1f) * 9) * 0.25f - u * 0.14f;
                        float streak = Mathf.PerlinNoise(seed + 40 + v * 6, u * 0.9f) * 0.75f + Mathf.PerlinNoise(seed + v * 19, u * 2) * 0.25f;
                        pixels[(b * H + y) * W + x] = new Color32((byte)(Mathf.Clamp01((streak - 0.5f) * 1.6f + 0.5f) * 255), (byte)(Mathf.Clamp01(height) * 255), 0, (byte)(paint ? 255 : 0));
                    }
            }
            var t = new Texture2D(W, H * 8, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave, mipMapBias = -0.6f };
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// <summary> The strokes of the comparison: fixed places on the glass, in two layers </summary>
        public static Mesh OnGlass(out int count)
        {
            var points = new List<Vector3>(); var data = new List<Vector4>(); var size = new List<Vector4>(); var index = new List<int>();
            var r = new System.Random(3);
            int id = 0;
            for (int layer = 2; layer >= 1; layer--)
            {
                float spacing = layer == 1 ? 20 : 7.6f;
                int nx = Mathf.CeilToInt(1280 / spacing) + 1, ny = Mathf.CeilToInt(720 / spacing) + 1;
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++, id++)
                    {
                        var at = new Vector3((x + (float)r.NextDouble() - 0.5f) / (nx - 1), (y + (float)r.NextDouble() - 0.5f) / (ny - 1), layer);
                        float angle = (Mathf.PerlinNoise(x * spacing * 0.006f + 4, y * spacing * 0.006f) - 0.5f) * 5 + ((float)r.NextDouble() - 0.5f) * 0.4f;
                        float own = (float)r.NextDouble(); int brush = r.Next(8), first = points.Count;
                        for (int c = 0; c < 4; c++)
                        {
                            points.Add(at);
                            data.Add(new Vector4(c == 1 || c == 2 ? 1 : -1, c > 1 ? 1 : -1, own, id));
                            size.Add(new Vector4(spacing * 2.8f, spacing * 1.15f, angle, brush));
                        }
                        foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) index.Add(first + k);
                    }
            }
            count = id;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points); mesh.SetUVs(0, data); mesh.SetUVs(1, size); mesh.SetTriangles(index, 0);
            return mesh;
        }
    }
}
