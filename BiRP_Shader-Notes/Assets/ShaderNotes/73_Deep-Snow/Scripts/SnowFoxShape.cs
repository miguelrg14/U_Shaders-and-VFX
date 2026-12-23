using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// The body of the fox, sculpted as a distance field: rounded solids melted into one another, meshed once by surface
    /// nets, painted and bound to bones. Eyes, lids, nose and whiskers are added as small meshes of their own.
    /// Metres at size 1: the ground at y = 0, the nose towards +z
    /// </summary>
    public static class SnowFoxShape
    {
        // Bones: body, neck, head, four of the tail, then for each leg upper, lower, cannon and paw
        public const int Body = 0, Neck = 1, Head = 2, Tail = 3, Legs = 7, Bones = 23;

        public static readonly Vector3 NeckPivot = new Vector3(0, 0.41f, 0.19f), HeadPivot = new Vector3(0, 0.52f, 0.31f);
        public static readonly Vector3[] TailJoints = { new Vector3(0, 0.385f, -0.25f), new Vector3(0, 0.352f, -0.36f), new Vector3(0, 0.308f, -0.48f), new Vector3(0, 0.300f, -0.60f), new Vector3(0, 0.335f, -0.74f) };
        static readonly float[] TailThick = { 0.034f, 0.050f, 0.068f, 0.060f, 0.008f };

        /// <summary> Joints of a leg at rest, from hip or shoulder to the sole. Legs: rear left, fore left, rear right, fore right </summary>
        public static Vector3[] Leg(int leg)
        {
            float x = leg < 2 ? -1 : 1;
            return leg % 2 == 1
                ? new[] { new Vector3(x * 0.052f, 0.335f, 0.150f), new Vector3(x * 0.058f, 0.222f, 0.122f), new Vector3(x * 0.058f, 0.085f, 0.158f), new Vector3(x * 0.058f, 0.028f, 0.170f), new Vector3(x * 0.058f, 0, 0.170f) }
                : new[] { new Vector3(x * 0.055f, 0.345f, -0.180f), new Vector3(x * 0.066f, 0.232f, -0.122f), new Vector3(x * 0.064f, 0.122f, -0.238f), new Vector3(x * 0.064f, 0.028f, -0.198f), new Vector3(x * 0.064f, 0, -0.190f) };
        }

        // ------------------------------------------------------------------------------------------------ solids

        struct Solid
        {
            public Vector3 a, b, radii;
            public float ra, rb, melt;
            public Quaternion back;
            public int kind, bone;          // 0 round cone, 1 ellipsoid, 2 ear, 3 hollow (taken away)

            public float At(Vector3 p)
            {
                if (kind == 0)
                {
                    var d = b - a;
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-8f));
                    return (p - a - d * t).magnitude - Mathf.Lerp(ra, rb, t);
                }
                if (kind == 2)
                {
                    // A flat pointed cone with its front scooped out: a = root, b = tip, radii = width, thickness
                    var q = back * (p - a);
                    float len = (b - a).magnitude, t = Mathf.Clamp01(q.y / len);
                    float wide = radii.x * (1 - t * t * 0.55f - t * 0.42f) + 0.002f, thick = radii.y * (1 - t * 0.6f);
                    var flat = new Vector2(q.x, q.z * wide / thick);
                    float shell = (new Vector2(flat.magnitude, q.y - len * t).magnitude - wide) * thick / wide;
                    var front = new Vector2(q.x / (wide * 0.72f), (q.z - thick * 1.25f) / (thick * 1.05f));
                    float scoop = (front.magnitude - 1) * thick * 0.9f;
                    scoop = Mathf.Max(scoop, Mathf.Max(0.012f - q.y, q.y - len * 0.88f));
                    return Mathf.Max(shell, -scoop);
                }
                var e = back * (p - a);
                float k0 = new Vector3(e.x / radii.x, e.y / radii.y, e.z / radii.z).magnitude;
                float k1 = new Vector3(e.x / (radii.x * radii.x), e.y / (radii.y * radii.y), e.z / (radii.z * radii.z)).magnitude;
                return k0 * (k0 - 1) / Mathf.Max(k1, 1e-6f);
            }
        }

        static List<Solid> solids;

        static void Cone(Vector3 a, Vector3 b, float ra, float rb, int bone, float melt = 0.022f) => solids.Add(new Solid { a = a, b = b, ra = ra, rb = rb, bone = bone, melt = melt });
        static void Egg(Vector3 at, float rx, float ry, float rz, int bone, float melt = 0.025f, Vector3 turn = default, int kind = 1) =>
            solids.Add(new Solid { kind = kind, a = at, radii = new Vector3(rx, ry, rz), back = Quaternion.Inverse(Quaternion.Euler(turn)), bone = bone, melt = melt });

        static void Sculpt()
        {
            solids = new List<Solid>();
            // Trunk: deep ribs, a waist drawn up, round hips
            Egg(new Vector3(0, 0.352f, 0.070f), 0.083f, 0.106f, 0.135f, Body);
            Egg(new Vector3(0, 0.335f, 0.150f), 0.062f, 0.078f, 0.064f, Body);
            Cone(new Vector3(0, 0.382f, -0.020f), new Vector3(0, 0.383f, -0.150f), 0.064f, 0.060f, Body, 0.045f);
            Egg(new Vector3(0, 0.370f, -0.185f), 0.070f, 0.078f, 0.090f, Body, 0.035f);
            Cone(new Vector3(0, 0.412f, 0.100f), new Vector3(0, 0.405f, -0.190f), 0.042f, 0.040f, Body, 0.035f);
            for (int s = -1; s <= 1; s += 2)
            {
                Egg(new Vector3(s * 0.052f, 0.362f, 0.125f), 0.036f, 0.092f, 0.050f, Body, 0.018f, new Vector3(-24, 0, s * 6));      // shoulder blade
                Egg(new Vector3(s * 0.052f, 0.338f, -0.172f), 0.040f, 0.086f, 0.068f, Body, 0.018f, new Vector3(32, 0, s * 4));      // haunch
            }
            // Neck and its ruff
            Cone(new Vector3(0, 0.385f, 0.165f), new Vector3(0, 0.515f, 0.310f), 0.072f, 0.047f, Neck, 0.035f);
            Egg(new Vector3(0, 0.412f, 0.215f), 0.072f, 0.090f, 0.062f, Neck, 0.030f, new Vector3(-38, 0, 0));
            // Head
            Egg(new Vector3(0, 0.545f, 0.345f), 0.061f, 0.053f, 0.062f, Head, 0.022f);
            Cone(new Vector3(0, 0.524f, 0.380f), new Vector3(0, 0.508f, 0.502f), 0.032f, 0.0150f, Head, 0.020f);
            Cone(new Vector3(0, 0.549f, 0.385f), new Vector3(0, 0.518f, 0.470f), 0.022f, 0.0125f, Head, 0.014f);
            Cone(new Vector3(0, 0.500f, 0.368f), new Vector3(0, 0.493f, 0.481f), 0.022f, 0.0095f, Head, 0.012f);
            for (int s = -1; s <= 1; s += 2)
            {
                Egg(new Vector3(s * 0.038f, 0.518f, 0.362f), 0.033f, 0.030f, 0.040f, Head, 0.016f);                                  // cheek
                Cone(new Vector3(s * 0.045f, 0.515f, 0.345f), new Vector3(s * 0.088f, 0.492f, 0.318f), 0.024f, 0.004f, Head, 0.016f); // its tuft
                Egg(new Vector3(s * 0.030f, 0.575f, 0.385f), 0.020f, 0.010f, 0.018f, Head, 0.014f);                                  // brow
                Vector3 root = new Vector3(s * 0.038f, 0.570f, 0.340f), tip = new Vector3(s * 0.072f, 0.662f, 0.324f);
                var turn = Quaternion.FromToRotation(Vector3.up, tip - root) * Quaternion.Euler(0, s * 24, 0);
                solids.Add(new Solid { kind = 2, a = root, b = tip, radii = new Vector3(0.036f, 0.016f, 0), back = Quaternion.Inverse(turn), bone = Head, melt = 0.008f });
                Egg(Eye(s), 0.0135f, 0.0105f, 0.012f, Head, 0.006f, new Vector3(0, s * 36, s * -14), 3);                            // socket
            }
            // Brush
            for (int i = 0; i < 4; i++) Cone(TailJoints[i], TailJoints[i + 1], TailThick[i], TailThick[i + 1], Tail + i, 0.030f);
            // Legs: thin below, with elbow and hock standing out
            for (int l = 0; l < 4; l++)
            {
                var j = Leg(l); int bone = Legs + l * 4; bool fore = l % 2 == 1;
                Cone(j[0], j[1], fore ? 0.033f : 0.040f, fore ? 0.0200f : 0.0235f, bone, 0.022f);
                Cone(j[1], j[2], fore ? 0.0195f : 0.0225f, fore ? 0.0118f : 0.0135f, bone + 1, 0.010f);
                Cone(j[2], j[3], fore ? 0.0118f : 0.0135f, 0.0125f, bone + 2, 0.008f);
                Egg(j[3] + new Vector3(0, -0.008f, 0.004f), 0.022f, 0.019f, 0.028f, bone + 3, 0.010f);
                for (int toe = 0; toe < 4; toe++)
                {
                    bool middle = toe == 1 || toe == 2;
                    Egg(j[4] + new Vector3((toe - 1.5f) * 0.0125f, 0.010f, middle ? 0.033f : 0.022f), 0.0078f, 0.010f, 0.014f, bone + 3, 0.004f);
                }
            }
        }

        public static Vector3 Eye(int side) => new Vector3(side * 0.035f, 0.553f, 0.400f);

        static float Melt(float a, float b, float k)
        {
            float h = Mathf.Max(0, k - Mathf.Abs(a - b)) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float Field(Vector3 p, List<int> near)
        {
            float d = 1;
            foreach (int i in near)
            {
                var s = solids[i];
                if (s.kind == 3) d = -Melt(-d, s.At(p), s.melt);
                else d = Melt(d, s.At(p), s.melt);
            }
            return d;
        }

        // ------------------------------------------------------------------------------------------------ mesh

        const int Block = 4;

        class Parts
        {
            public readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>(), flow = new List<Vector3>(), bones = new List<Vector3>(), weights = new List<Vector3>();
            public readonly List<Color> colour = new List<Color>();
            public readonly List<Vector2> what = new List<Vector2>();
            public readonly List<int> order = new List<int>();

            public int Add(Vector3 p, Vector3 n, Color c, int kind, Vector3 extra, Vector3 bone, Vector3 weight)
            {
                at.Add(p); normal.Add(n); colour.Add(c); what.Add(new Vector2(kind, 0)); flow.Add(extra); bones.Add(bone); weights.Add(weight);
                return at.Count - 1;
            }
        }

        /// <summary> cell is the size of the grid it is meshed on; face adds eyes, lids, whiskers and nose </summary>
        public static Mesh Build(float Cell, bool face)
        {
            Sculpt();
            var low = new Vector3(-0.13f, -0.015f, -0.80f); var high = new Vector3(0.13f, 0.75f, 0.54f);
            int nx = Mathf.CeilToInt((high.x - low.x) / Cell / Block) * Block, ny = Mathf.CeilToInt((high.y - low.y) / Cell / Block) * Block, nz = Mathf.CeilToInt((high.z - low.z) / Cell / Block) * Block;
            low.x = -nx * Cell / 2;
            int sx = nx + 1, sy = ny + 1;
            var value = new float[sx * sy * (nz + 1)];
            var near = new List<int>();
            float reach = Cell * Block * 0.87f;
            // Block by block: only the solids close to a block are asked, and blocks far from the skin only for their side
            for (int bz = 0; bz < nz; bz += Block)
                for (int by = 0; by < ny; by += Block)
                    for (int bx = 0; bx < nx; bx += Block)
                    {
                        var mid = low + new Vector3(bx + Block / 2, by + Block / 2, bz + Block / 2) * Cell;
                        near.Clear();
                        for (int i = 0; i < solids.Count; i++) if (solids[i].At(mid) < reach * 1.6f + solids[i].melt) near.Add(i);
                        float d = near.Count > 0 ? Field(mid, near) : 1;
                        bool skin = Mathf.Abs(d) < reach * 1.6f;
                        for (int z = bz; z <= bz + Block; z++)
                            for (int y = by; y <= by + Block; y++)
                                for (int x = bx; x <= bx + Block; x++)
                                    value[(z * sy + y) * sx + x] = skin ? Field(low + new Vector3(x, y, z) * Cell, near) : d;
                    }

            // Surface nets: a vertex in every cell that the skin crosses, a quad round every edge that it crosses
            var verts = new List<Vector3>(); var order = new List<int>();
            var cell = new int[nx * ny * nz];
            float V(int x, int y, int z) => value[(z * sy + y) * sx + x];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        int inside = 0;
                        for (int c = 0; c < 8; c++) if (V(x + (c & 1), y + ((c >> 1) & 1), z + (c >> 2)) < 0) inside++;
                        cell[(z * ny + y) * nx + x] = -1;
                        if (inside == 0 || inside == 8) continue;
                        var sum = Vector3.zero; int n = 0;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 1; axis <= 4; axis <<= 1)
                            {
                                if ((c & axis) != 0) continue;
                                int e = c | axis;
                                float a = V(x + (c & 1), y + ((c >> 1) & 1), z + (c >> 2)), b = V(x + (e & 1), y + ((e >> 1) & 1), z + (e >> 2));
                                if (a < 0 == b < 0) continue;
                                float t = a / (a - b);
                                sum += Vector3.Lerp(new Vector3(c & 1, (c >> 1) & 1, c >> 2), new Vector3(e & 1, (e >> 1) & 1, e >> 2), t); n++;
                            }
                        cell[(z * ny + y) * nx + x] = verts.Count;
                        verts.Add(low + (new Vector3(x, y, z) + sum / n) * Cell);
                    }
            int C(int x, int y, int z) => cell[(z * ny + y) * nx + x];
            void Quad(int a, int b, int c, int d, bool flip)
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                if (flip) { order.Add(a); order.Add(c); order.Add(b); order.Add(a); order.Add(d); order.Add(c); }
                else { order.Add(a); order.Add(b); order.Add(c); order.Add(a); order.Add(c); order.Add(d); }
            }
            for (int z = 1; z < nz; z++)
                for (int y = 1; y < ny; y++)
                    for (int x = 1; x < nx; x++)
                    {
                        bool here = V(x, y, z) < 0;
                        if (here != (V(x + 1, y, z) < 0)) Quad(C(x, y - 1, z - 1), C(x, y, z - 1), C(x, y, z), C(x, y - 1, z), !here);
                        if (here != (V(x, y + 1, z) < 0)) Quad(C(x - 1, y, z - 1), C(x - 1, y, z), C(x, y, z), C(x, y, z - 1), !here);
                        if (here != (V(x, y, z + 1) < 0)) Quad(C(x - 1, y - 1, z), C(x, y - 1, z), C(x, y, z), C(x - 1, y, z), !here);
                    }

            // Smoothed a little, then drawn back on to the field
            var sumOf = new Vector3[verts.Count]; var many = new int[verts.Count];
            for (int pass = 0; pass < 2; pass++)
            {
                System.Array.Clear(sumOf, 0, sumOf.Length); System.Array.Clear(many, 0, many.Length);
                for (int i = 0; i < order.Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = order[i + k], b = order[i + (k + 1) % 3];
                        sumOf[a] += verts[b]; many[a]++; sumOf[b] += verts[a]; many[b]++;
                    }
                for (int i = 0; i < verts.Count; i++) if (many[i] > 0) verts[i] = Vector3.Lerp(verts[i], sumOf[i] / many[i], 0.6f);
            }

            var parts = new Parts();
            var share = new float[Bones];
            var close = new float[solids.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var p = verts[i];
                near.Clear();
                for (int s = 0; s < solids.Count; s++) { close[s] = solids[s].At(p); if (close[s] < 0.04f) near.Add(s); }
                const float h = 0.0015f;
                var n = Vector3.zero;
                for (int k = 0; k < 2; k++)
                {
                    n = new Vector3(Field(p + Vector3.right * h, near) - Field(p - Vector3.right * h, near), Field(p + Vector3.up * h, near) - Field(p - Vector3.up * h, near), Field(p + Vector3.forward * h, near) - Field(p - Vector3.forward * h, near)).normalized;
                    p -= n * Field(p, near);
                }
                // Bones: each solid near the point pulls for its own, the nearer the more
                System.Array.Clear(share, 0, share.Length);
                float best = 1;
                foreach (int s in near) if (solids[s].kind != 3) best = Mathf.Min(best, close[s]);
                foreach (int s in near)
                    if (solids[s].kind != 3) share[solids[s].bone] = Mathf.Max(share[solids[s].bone], Mathf.Exp((best - close[s]) / 0.011f));
                Vector3 bone = Vector3.zero, weight = Vector3.zero;
                for (int k = 0; k < 3; k++)
                {
                    int top = 0;
                    for (int b = 1; b < Bones; b++) if (share[b] > share[top]) top = b;
                    bone[k] = top; weight[k] = share[top]; share[top] = 0;
                }
                weight /= Mathf.Max(weight.x + weight.y + weight.z, 1e-6f);
                Paint(p, n, (int)bone.x, out var colour, out var flow);
                parts.Add(p, n, colour, SnowPen.Fur, flow, bone, weight);
            }
            // Outward is where the field grows
            for (int i = 0; i < order.Count; i += 3)
            {
                Vector3 a = parts.at[order[i]], b = parts.at[order[i + 1]], c = parts.at[order[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), parts.normal[order[i]] + parts.normal[order[i + 1]] + parts.normal[order[i + 2]]) < 0) { (order[i + 1], order[i + 2]) = (order[i + 2], order[i + 1]); }
            }
            parts.order.AddRange(order);
            if (face) Face(parts);

            var mesh = new Mesh { name = "Fox", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(parts.at); mesh.SetNormals(parts.normal); mesh.SetColors(parts.colour);
            mesh.SetUVs(0, parts.what); mesh.SetUVs(1, parts.flow); mesh.SetUVs(2, parts.bones); mesh.SetUVs(3, parts.weights);
            mesh.SetTriangles(parts.order, 0);
            // The bones move it anywhere in the clearing
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            solids = null;
            return mesh;
        }

        // ------------------------------------------------------------------------------------------------ paint

        static readonly Color Orange = new Color(0.55f, 0.165f, 0.026f), Deep = new Color(0.34f, 0.080f, 0.016f), Gold = new Color(0.66f, 0.27f, 0.055f),
            White = new Color(0.80f, 0.76f, 0.69f), Black = new Color(0.022f, 0.014f, 0.011f), Cream = new Color(0.50f, 0.29f, 0.17f);

        static float Band(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Ragged(Vector3 p) => Mathf.Sin(p.x * 310 + p.z * 90) * Mathf.Sin(p.y * 270 - p.z * 210) * 0.6f + Mathf.Sin(p.x * 140 - p.y * 120 + p.z * 160) * 0.4f;

        // Colour, length of the fur (alpha) and the way it lies
        static void Paint(Vector3 p, Vector3 n, int bone, out Color c, out Vector3 flow)
        {
            float rag = Ragged(p), ax = Mathf.Abs(p.x);
            float fur = 0.017f;
            flow = new Vector3(0, -0.25f, -1);
            c = Color.Lerp(Orange, Deep, Band(0.415f, 0.455f, p.y + rag * 0.008f) * Band(0.45f, 0.9f, n.y));
            c = Color.Lerp(c, Gold, Band(0.35f, 0.27f, p.y) * 0.6f);

            if (bone >= SnowFoxShape.Legs)
            {
                int leg = (bone - Legs) / 4;
                float black = Band(leg % 2 == 1 ? 0.175f : 0.140f, leg % 2 == 1 ? 0.115f : 0.085f, p.y + rag * 0.018f);
                // The front of the foreleg is dark higher up
                if (leg % 2 == 1) black = Mathf.Max(black, Band(0.4f, 0.8f, n.z) * Band(0.245f, 0.17f, p.y) * 0.8f);
                c = Color.Lerp(c, Black, black);
                fur = Mathf.Lerp(0.004f, 0.013f, Band(0.14f, 0.31f, p.y));
                flow = new Vector3(0, -1, -0.2f);
            }
            else if (bone >= Tail)
            {
                float along = -p.z;
                c = Color.Lerp(Orange, Deep, Band(0.3f, 1, n.y) * 0.8f);
                c = Color.Lerp(c, Gold, Band(-0.2f, -0.8f, n.y) * 0.7f);
                c = Color.Lerp(c, White, Band(0.615f, 0.645f, along + rag * 0.016f));
                fur = Mathf.Lerp(0.022f, 0.046f, Band(0.27f, 0.45f, along)) * Mathf.Lerp(1, 0.45f, Band(0.66f, 0.76f, along));
                flow = new Vector3(0, -0.1f, -1);
            }
            // The white bib: under the chin, down the throat and over the chest; a pale belly
            float bib = Band(0.10f, 0.20f, p.z) * Band(0.15f, -0.35f, n.y - n.z * 0.62f) * Band(0.070f, 0.040f, ax - Band(0.45f, 0.36f, p.y) * 0.012f + rag * 0.006f) * Band(0.50f, 0.47f, p.y);
            bib = Mathf.Max(bib, Band(0.34f, 0.40f, p.z - n.z * 0.02f) * Band(0.515f, 0.500f, p.y + rag * 0.004f) * (bone <= Head ? 1 : 0) * Band(0.30f, 0.33f, p.z));
            float belly = bone == Body ? Band(-0.45f, -0.85f, n.y) * Band(0.33f, 0.30f, p.y) : 0;
            if (bone >= Legs) bib = 0;
            c = Color.Lerp(c, White, Mathf.Max(bib, belly * 0.85f));
            if (bib > 0.4f && p.z < 0.30f) { fur = 0.030f; flow = new Vector3(0, -1, -0.45f); }
            // Ruff round the neck and shoulders
            else if (bone == Neck || (bone == Body && p.z > 0.12f && p.y > 0.38f)) { fur = 0.026f; flow = new Vector3(0, -0.55f, -1); }

            if (bone == Head)
            {
                flow = new Vector3(p.x * 6, -0.25f, -1);
                // Cheeks: white and long haired, below a line from the nose past the eye
                float line = Mathf.Lerp(0.530f, 0.506f, Band(0.36f, 0.48f, p.z));
                float cheek = Band(line + 0.006f, line - 0.008f, p.y + rag * 0.005f) * Band(0.300f, 0.335f, p.z);
                c = Color.Lerp(c, White, cheek);
                fur = Mathf.Lerp(0.010f, 0.0022f, Band(0.385f, 0.45f, p.z));
                if (cheek > 0.3f && ax > 0.035f && p.z < 0.40f) { fur = 0.026f; flow = new Vector3(Mathf.Sign(p.x) * 0.9f, -0.5f, -0.8f); }
                // Dark tear line from the eye to the muzzle, and the corner of the mouth
                Vector3 a = new Vector3(0.028f, 0.542f, 0.412f), b = new Vector3(0.019f, 0.518f, 0.462f), q = new Vector3(ax, p.y, p.z);
                float t = Mathf.Clamp01(Vector3.Dot(q - a, b - a) / (b - a).sqrMagnitude);
                c = Color.Lerp(c, new Color(0.075f, 0.028f, 0.012f), Band(0.012f, 0.003f, (q - a - (b - a) * t).magnitude) * 0.6f);
                float mouth = Band(0.0045f, 0.0015f, Mathf.Abs(p.y - (0.4975f - Band(0.47f, 0.41f, p.z) * 0.004f + Band(0.42f, 0.37f, p.z) * 0.008f))) * Band(0.385f, 0.40f, p.z);
                c = Color.Lerp(c, Black, mouth * 0.9f);
                // Ears: black behind towards the tip, cream and hairy inside
                if (p.y > 0.590f && ax > 0.028f)
                {
                    var front = Quaternion.Euler(0, Mathf.Sign(p.x) * 24, 0) * Vector3.forward;
                    float facing = Vector3.Dot(n, front);
                    var behind = Color.Lerp(Orange, Black, Band(0.612f, 0.650f, p.y + rag * 0.006f));
                    var within = Color.Lerp(Cream, new Color(0.12f, 0.055f, 0.035f), Band(0.605f, 0.66f, p.y));
                    c = Color.Lerp(behind, within, Band(0.25f, 0.6f, facing));
                    fur = facing > 0.4f ? 0.008f : 0.0035f;
                    flow = new Vector3(0, 1, facing > 0.4f ? 0.4f : -0.3f);
                }
                // No hair over the eyes
                float eye = (new Vector3(ax, p.y, p.z) - Eye(1)).magnitude;
                fur *= Band(0.012f, 0.028f, eye);
                c = Color.Lerp(c, new Color(0.11f, 0.040f, 0.016f), Band(0.019f, 0.013f, eye) * 0.7f);
            }
            c.a = fur;
            flow.Normalize();
            flow -= n * Vector3.Dot(flow, n);
        }

        // ------------------------------------------------------------------------------------------------ face

        // A ball of its own, rigid on a bone, with its own coordinates for the shader
        static void Bead(Parts parts, Vector3 at, Vector3 radii, Quaternion turn, Color c, int kind, int around = 24)
        {
            int down = around / 2, first = parts.at.Count;
            c.a = 0;
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= around; i++)
                {
                    float lat = Mathf.PI * ((float)j / down - 0.5f), lon = Mathf.PI * 2 * (i % around) / around;
                    var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    parts.Add(at + turn * Vector3.Scale(d, radii), turn * new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized, c, kind, d, new Vector3(Head, 0, 0), new Vector3(1, 0, 0));
                }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < around; i++)
                {
                    int k = first + j * (around + 1) + i;
                    parts.order.AddRange(new[] { k, k + around + 1, k + around + 2, k, k + around + 2, k + 1 });
                }
        }

        // A tapering thread along a line of points
        static void Thread(Parts parts, Vector3[] line, float[] thick, Color c, int kind, int sides = 7)
        {
            int first = parts.at.Count;
            c.a = 0;
            for (int i = 0; i < line.Length; i++)
            {
                var t = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var x = Vector3.Cross(t, Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var y = Vector3.Cross(x, t);
                for (int k = 0; k <= sides; k++)
                {
                    float q = k * Mathf.PI * 2 / sides;
                    var d = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                    parts.Add(line[i] + d * thick[i], d, c, kind, Vector3.zero, new Vector3(Head, 0, 0), new Vector3(1, 0, 0));
                }
            }
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    int q = first + i * (sides + 1) + k;
                    parts.order.AddRange(new[] { q, q + sides + 1, q + sides + 2, q, q + sides + 2, q + 1 });
                }
        }

        static void Face(Parts parts)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // The eye looks forward and a little out; its outer corner is higher
                var turn = Quaternion.Euler(-4, s * 34, s * 11);
                var at = Eye(s) + turn * new Vector3(0, 0, -0.0005f);
                const float w = 0.0128f, h = 0.0095f, bulge = 0.0062f;
                Bead(parts, at, new Vector3(w, h * 1.08f, bulge), turn, new Color(0.80f, 0.40f, 0.025f), SnowPen.Eye, 32);
                // Lids: an almond round the eye, the upper one heavier
                for (int lid = 0; lid < 2; lid++)
                {
                    var line = new Vector3[17]; var thick = new float[17];
                    for (int i = 0; i < 17; i++)
                    {
                        float u = i / 8f - 1, arch = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.75f);
                        float x = u * w * 1.02f, y = (lid == 0 ? 0.82f : -0.74f) * h * arch;
                        float z = bulge * Mathf.Sqrt(Mathf.Max(0, 1 - (x / w) * (x / w) * 0.85f - (y / h) * (y / h) * 0.85f));
                        line[i] = at + turn * new Vector3(x, y, z + 0.0003f);
                        thick[i] = (lid == 0 ? 0.0021f : 0.0014f) * (0.45f + 0.55f * arch);
                    }
                    Thread(parts, line, thick, new Color(0.035f, 0.015f, 0.008f), SnowPen.Plain);
                }
                // The streak at the inner corner
                Thread(parts, new[] { at + turn * new Vector3(-s * w, 0, 0.001f), at + turn * new Vector3(-s * w * 1.45f, -0.004f, 0.0015f) }, new[] { 0.0017f, 0.0004f }, new Color(0.035f, 0.015f, 0.008f), SnowPen.Plain);
                // Whiskers
                for (int i = 0; i < 4; i++)
                {
                    var from = new Vector3(s * 0.015f, 0.503f - i * 0.0035f, 0.481f - i * 0.006f);
                    var dir = new Vector3(s * 0.8f, -0.12f - i * 0.1f, 0.25f - i * 0.2f).normalized;
                    var line = new Vector3[6]; var thick = new float[6];
                    for (int k = 0; k < 6; k++) { float t = k / 5f; line[k] = from + dir * (0.052f * t) + Vector3.down * (0.016f * t * t); thick[k] = 0.00065f * (1 - t) + 0.00012f; }
                    Thread(parts, line, thick, i % 2 == 0 ? new Color(0.05f, 0.04f, 0.035f) : new Color(0.7f, 0.66f, 0.6f), SnowPen.Plain, 4);
                }
            }
            // The nose
            Bead(parts, new Vector3(0, 0.5105f, 0.5118f), new Vector3(0.0138f, 0.0105f, 0.0105f), Quaternion.Euler(12, 0, 0), new Color(0.012f, 0.008f, 0.008f), SnowPen.Eye, 20);
        }
    }
}
