using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Grows hair on a head: a strand from each place of the scalp, that falls, is combed from a parting and never goes
    /// into the head, whose shape it measures first. All of them are one mesh of ribbons.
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

        /// <summary>
        /// How far above the line where hair begins: a gentle arc over the forehead with a small point in the middle, soft
        /// temples, down in front of the ears and round to the nape. In measures of the head: 1 is its surface.
        /// The skin shader has the same formula.
        /// </summary>
        private static float Scalp(Vector3 q)
        {
            float ax = Mathf.Min(Mathf.Abs(q.x), 1f);
            float front = 0.47f - 0.035f * Mathf.Exp(-q.x * q.x / 0.012f) - 0.3f * ax * ax * ax + 0.012f * Mathf.Sin(q.x * 23f) + 0.008f * Mathf.Sin(q.x * 57f);
            float side = Mathf.Lerp(-0.62f, -0.05f, Mathf.InverseLerp(-0.6f, 0.1f, q.z));
            float t = Mathf.InverseLerp(0.15f, 0.75f, q.z);
            return q.y - Mathf.Lerp(side, front, t * t * (3f - 2f * t));
        }

        // How far the head reaches from its middle: all round above it, and level by level below, so that hair lies on
        // the skull, goes over the ears and rests on the shoulders
        private const int Around = 72, Up = 24, Down = 48;
        private const float Deep = 2.4f;
        private float[,] shape;

        private void Measure(Vector3[] points)
        {
            shape = new float[Around, Down + Up];
            foreach (var point in points)
            {
                Vector3 q = point - middle;
                Where(q, out float a, out float v);
                int i = Mathf.RoundToInt(a) % Around, j = Mathf.Clamp(Mathf.RoundToInt(v), 0, Down + Up - 1);
                float r = q.y >= 0f ? q.magnitude : new Vector2(q.x, q.z).magnitude;
                shape[i, j] = Mathf.Max(shape[i, j], r);
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var soft = (float[,])shape.Clone();
                for (int i = 0; i < Around; i++)
                    for (int j = 0; j < Down + Up; j++)
                    {
                        float sum = 0f, count = 0f;
                        for (int x = -1; x <= 1; x++)
                            for (int y = -1; y <= 1; y++)
                            {
                                float n = shape[(i + x + Around) % Around, Mathf.Clamp(j + y, 0, Down + Up - 1)];
                                if (n > 0f) { sum += n; count++; }
                            }
                        if (count > 0f) soft[i, j] = Mathf.Max(shape[i, j], sum / count);
                    }
                shape = soft;
            }
        }

        private static void Where(Vector3 q, out float a, out float v)
        {
            a = Mathf.Repeat(Mathf.Atan2(q.x, q.z) / (2f * Mathf.PI), 1f) * Around;
            v = q.y >= 0f ? Down + Mathf.Atan2(q.y, new Vector2(q.x, q.z).magnitude) / (0.5f * Mathf.PI) * (Up - 1) : Down * (1f + q.y / Deep);
        }

        private float Reach(Vector3 q)
        {
            Where(q, out float a, out float v);
            v = Mathf.Clamp(v, 0f, Down + Up - 1.001f);
            int i = (int)a % Around, j = (int)v, k = (i + 1) % Around;
            float x = a - (int)a, y = v - j;
            return Mathf.Lerp(Mathf.Lerp(shape[i, j], shape[k, j], x), Mathf.Lerp(shape[i, j + 1], shape[k, j + 1], x), y);
        }

        /// <summary> Keeps a point so far out of the head; with hold, brings it back down onto it too </summary>
        private Vector3 Out(Vector3 p, float lift, float hold)
        {
            Vector3 q = p - middle;
            bool above = q.y >= 0f;
            float r = above ? q.magnitude : new Vector2(q.x, q.z).magnitude, need = Reach(q) + lift;
            if (r < 0.001f) return p;
            float to = r < need ? need : Mathf.Lerp(r, need, hold);
            float grow = to / r;
            return middle + new Vector3(q.x * grow, above ? q.y * grow : q.y, q.z * grow);
        }

        /// <summary> Hair does not hang over the face: how far to the side it must be at that height </summary>
        private Vector3 OffFace(Vector3 p, float side)
        {
            Vector3 q = p - middle;
            if (q.z < 0.25f || p.y > 0.8f) return p;
            float wide = p.y > 0.2f ? Mathf.Lerp(0.66f, 0.12f, Mathf.InverseLerp(0.3f, 0.8f, p.y)) : Mathf.Lerp(0.67f, 0.6f, Mathf.InverseLerp(-0.8f, -1.6f, p.y));
            wide *= Mathf.InverseLerp(0.25f, 0.55f, q.z) * 0.35f + 0.65f;
            if (Mathf.Abs(p.x) < wide) p.x = side * Mathf.Lerp(Mathf.Abs(p.x), wide, 0.85f);
            return p;
        }

        private Mesh Grow()
        {
            var random = new System.Random(seed);
            float Dice() => (float)random.NextDouble();
            var points = head.vertices;
            var faces = head.triangles;
            Measure(points);
            // Every place of the scalp as likely as any other, by area; the places by its edge, for the short hairs
            var where = new List<int>(); var sums = new List<float>(); var edge = new List<int>(); var edges = new List<float>();
            float sum = 0f, rim = 0f;
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = points[faces[f]], b = points[faces[f + 1]], c = points[faces[f + 2]], q = (a + b + c) / 3f - middle;
                q = new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z);
                // (not the ears, which stand out of the head)
                float above = Scalp(q);
                if (above < 0f || q.magnitude > 1.2f || (Mathf.Abs(q.x) > 1f && q.y < 0.25f)) continue;
                float area = Vector3.Cross(b - a, c - a).magnitude;
                // Thinner at the very edge, so that it does not begin all at once
                sum += area * Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(above / 0.1f));
                where.Add(f);
                sums.Add(sum);
                if (above < 0.05f && q.z > 0f) { rim += area; edge.Add(f); edges.Add(rim); }
            }
            Vector3 Root(List<int> from, List<float> upTo)
            {
                int i = upTo.BinarySearch(Dice() * upTo[upTo.Count - 1]);
                int f = from[Mathf.Min(i < 0 ? ~i : i, from.Count - 1)];
                float u = Dice(), v = Dice();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                return points[faces[f]] * (1f - u - v) + points[faces[f + 1]] * u + points[faces[f + 2]] * v;
            }
            var lockAt = new Vector3[locks];
            var lockTurn = new Vector4[locks];
            for (int k = 0; k < locks; k++) { lockAt[k] = Root(where, sums); lockTurn[k] = new Vector4(Dice() * 6.28f, 0.75f + 0.5f * Dice(), Dice(), Dice()); }

            var at = new List<Vector3>(); var along = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var tris = new List<int>();
            var path = new Vector3[pieces + 1];
            for (int s = 0; s < strands; s++)
            {
                // A few of them are short and fine, along the line where the hair begins
                bool fine = s % 14 == 0 && edge.Count > 0;
                Vector3 p = fine ? Root(edge, edges) : Root(where, sums), q = p - middle;
                int own = 0;
                float best = float.MaxValue;
                for (int k = 0; k < locks; k++) { float d = (lockAt[k] - p).sqrMagnitude; if (d < best) { best = d; own = k; } }
                Vector4 turn = lockTurn[own];
                // Which lies over which: those from the top lie outside
                float high = Mathf.Clamp01(q.y / radii.y), outer = Mathf.Clamp01(0.25f + 0.55f * high + 0.35f * (Dice() - 0.5f)), chance = Dice();
                float lift = 0.008f + 0.075f * outer * outer;
                float side = q.x > part * radii.x ? 1f : -1f, long_ = length * (0.72f + 0.4f * turn.y * 0.6f + 0.1f * Dice()) * Mathf.Lerp(0.82f, 1.05f, high);
                if (fine) { long_ = 0.05f + 0.1f * Dice(); lift = 0.004f + 0.008f * Dice(); outer = 0.6f; }
                // In front it is swept well to the side, behind it goes back and down
                float ahead = Mathf.InverseLerp(0f, 0.7f, q.z);
                // At the back there is no parting: the two sides fall together and cover the neck
                float behind = Mathf.InverseLerp(-0.6f, 0f, q.z);
                Vector3 comb = new Vector3(side * Mathf.Lerp(0.55f, 1f, ahead) * behind + (Dice() - 0.5f) * (1f - behind) * 0.7f, -0.25f, Mathf.Lerp(-0.6f, -0.3f, ahead)), dir = comb.normalized;
                if (fine) dir = new Vector3(side * 0.4f + 0.3f * (Dice() - 0.5f), 0.05f, -0.8f).normalized;
                path[0] = p;
                float gone = 0f;
                for (int k = 1; k <= pieces; k++)
                {
                    // Shorter pieces near the root, where it turns with the skull
                    float t = (float)k / pieces, step = long_ / pieces * Mathf.Lerp(0.6f, 1.4f, t);
                    gone += step;
                    if (!fine) dir = Vector3.Slerp(dir, (Vector3.down * 1.1f + comb * Mathf.Max(0f, 0.8f - gone * 0.75f)).normalized, 0.45f).normalized;
                    Vector3 next = path[k - 1] + dir * step;
                    // Flat on the upper half of the skull, free below it
                    next = Out(next, lift * Mathf.Min(1f, gone * 2.5f), fine ? 1f : 0.85f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(middle.y - 0.5f + 0.45f * chance, middle.y + 0.45f * chance, next.y)));
                    if (next.y < middle.y - 0.4f && next.z > middle.z - 0.15f)
                    {
                        // Lower down it draws in a little, towards the neck and the shoulders
                        next.x = Mathf.Lerp(next.x, side * (0.6f + 0.2f * outer), 0.07f);
                        next = Out(next, lift, 0f);
                    }
                    if (!fine) next = OffFace(next, side);
                    // Once it rests on the shoulders, or is as long as the bust, it stops: it would run off sideways
                    if (next.y < -2.05f + 0.25f * chance || (next.y < -1.2f && path[k - 1].y - next.y < 0.3f * step)) next = path[k - 1] + Vector3.down * 0.005f;
                    if (next != path[k - 1]) dir = (next - path[k - 1]).normalized;
                    path[k] = next;
                }
                // Locks come together towards the tip, and wave as one
                Vector3 toLock = lockAt[own] - p;
                if (!fine)
                    for (int k = 1; k <= pieces; k++)
                    {
                        float t = (float)k / pieces, free = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, -1.2f, path[k].y)), w = wave * 0.55f * free * (0.6f + 0.8f * turn.y), a = path[k].y * 4.2f + turn.x * 0.5f;
                        Vector3 move = toLock * (0.36f * t * t) + new Vector3(Mathf.Sin(a) * w, 0f, Mathf.Cos(a) * w) + new Vector3(chance - 0.5f, 0f, Mathf.Repeat(chance * 7f, 1f) - 0.5f) * (0.08f * t);
                        move.y *= 0.3f;
                        path[k] = OffFace(Out(path[k] + move * Mathf.Min(1f, t * 2f), lift * 0.6f, 0f), side);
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
