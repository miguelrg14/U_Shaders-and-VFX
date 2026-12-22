using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Grows hair on a head: a strand from each place of the scalp, that falls, is combed from a parting and never goes
    /// into the head. All of them are one mesh of ribbons.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public class HairStrands : MonoBehaviour
    {
        public Mesh head;
        [Tooltip("Middle of the head and its radii, in the units of its mesh.")] public Vector3 middle, radii = Vector3.one;
        public int strands = 7000, pieces = 14, locks = 260;
        public float length = 3.4f, wave = 0.09f, part = 0.18f;
        public int seed = 3;

        private Mesh mesh;

        private void OnEnable()
        {
            if (head == null) return;
            mesh = Grow();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnDisable()
        {
            if (mesh != null) DestroyImmediate(mesh);
        }

        /// <summary> Above the forehead, over the ears and down to the nape. In measures of the head: 1 is its surface </summary>
        private static bool Scalp(Vector3 q)
        {
            float line = q.z > 0.1f ? Mathf.Lerp(0.12f, 0.62f, Mathf.InverseLerp(0.1f, 0.62f, q.z)) : Mathf.Lerp(-0.62f, 0.12f, Mathf.InverseLerp(-0.55f, 0.1f, q.z));
            return q.y > line;
        }

        private Vector3 Out(Vector3 p, float layer)
        {
            Vector3 q = p - middle;
            // Under the ears an egg would close; the neck does not
            if (q.y < 0f) q.y *= 0.6f;
            float r = new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z).magnitude;
            if (r >= layer) return p;
            Vector3 flat = new Vector3(q.x, q.y > 0f ? q.y : 0f, q.z);
            return p + flat * (layer / Mathf.Max(r, 0.2f) - 1f);
        }

        private Mesh Grow()
        {
            var random = new System.Random(seed);
            float Dice() => (float)random.NextDouble();
            var points = head.vertices;
            var faces = head.triangles;
            // Every place of the scalp as likely as any other, by area
            var where = new List<int>();
            var sums = new List<float>();
            float sum = 0f;
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = points[faces[f]], b = points[faces[f + 1]], c = points[faces[f + 2]], q = (a + b + c) / 3f - middle;
                if (!Scalp(new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z))) continue;
                sum += Vector3.Cross(b - a, c - a).magnitude;
                where.Add(f);
                sums.Add(sum);
            }
            Vector3 Root()
            {
                int i = sums.BinarySearch(Dice() * sum);
                int f = where[Mathf.Min(i < 0 ? ~i : i, where.Count - 1)];
                float u = Dice(), v = Dice();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                return points[faces[f]] * (1f - u - v) + points[faces[f + 1]] * u + points[faces[f + 2]] * v;
            }
            var lockAt = new Vector3[locks];
            var lockTurn = new Vector4[locks];
            for (int k = 0; k < locks; k++) { lockAt[k] = Root(); lockTurn[k] = new Vector4(Dice() * 6.28f, 0.75f + 0.5f * Dice(), Dice(), Dice()); }

            var at = new List<Vector3>(); var along = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var tris = new List<int>();
            var path = new Vector3[pieces + 1];
            for (int s = 0; s < strands; s++)
            {
                Vector3 p = Root(), q = p - middle;
                int own = 0;
                float best = float.MaxValue;
                for (int k = 0; k < locks; k++) { float d = (lockAt[k] - p).sqrMagnitude; if (d < best) { best = d; own = k; } }
                Vector4 turn = lockTurn[own];
                // Which lies over which: those from the top lie outside
                float high = Mathf.Clamp01(q.y / radii.y), outer = Mathf.Clamp01(0.25f + 0.55f * high + 0.35f * (Dice() - 0.5f)), layer = 1.02f + 0.13f * outer, chance = Dice();
                float side = q.x > part * radii.x ? 1f : -1f, long_ = length * (0.72f + 0.4f * turn.y * 0.6f + 0.1f * Dice()) * Mathf.Lerp(0.82f, 1.05f, high), step = long_ / pieces;
                Vector3 normal = new Vector3(q.x / (radii.x * radii.x), q.y / (radii.y * radii.y), q.z / (radii.z * radii.z)).normalized;
                Vector3 comb = new Vector3(side * 0.9f, -0.2f, q.z > 0.3f * radii.z ? -0.12f : -0.45f), dir = (normal * 0.35f + comb).normalized;
                path[0] = p;
                for (int k = 1; k <= pieces; k++)
                {
                    float t = (float)k / pieces;
                    dir = Vector3.Slerp(dir, (Vector3.down + comb * Mathf.Max(0f, 0.75f - t * 2.2f)).normalized, 0.3f).normalized;
                    Vector3 next = Out(path[k - 1] + dir * step, layer);
                    // In front, hair is taken off the face
                    float face = (next.z - middle.z) / radii.z;
                    if (face > 0.35f && Mathf.Abs(next.x - middle.x) < radii.x * 0.93f && next.y < middle.y + radii.y * 0.5f) next.x = middle.x + side * Mathf.Lerp(Mathf.Abs(next.x - middle.x), radii.x * 0.93f, 0.6f);
                    dir = (next - path[k - 1]).normalized;
                    path[k] = path[k - 1] + dir * step;
                }
                // Locks come together towards the tip, and wave as one
                Vector3 toLock = lockAt[own] - p;
                for (int k = 0; k <= pieces; k++)
                {
                    float t = (float)k / pieces, w = wave * t * (0.6f + 0.8f * turn.y), a = t * long_ * 2.6f * turn.y + turn.x;
                    path[k] += toLock * (0.62f * t * t) + new Vector3(Mathf.Sin(a) * w, 0f, Mathf.Cos(a) * w) + new Vector3(chance - 0.5f, 0f, Mathf.Repeat(chance * 7f, 1f) - 0.5f) * (0.09f * t);
                }
                for (int k = 0; k <= pieces; k++)
                {
                    Vector3 d = (path[Mathf.Min(pieces, k + 1)] - path[Mathf.Max(0, k - 1)]).normalized;
                    for (int e = -1; e <= 1; e += 2) { at.Add(path[k]); along.Add(d); uv.Add(new Vector2((float)k / pieces, e)); uv2.Add(new Vector2(0.6f * chance + 0.4f * turn.z, outer)); }
                    if (k == 0) continue;
                    int i = at.Count - 4;
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i + 3);
                }
            }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(at); m.SetNormals(along); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
