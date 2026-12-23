using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Builds the meshes of the winter place. Vertex colour is the paint (alpha: length of the fur), uv says what a thing
    /// is and how much snow lies on it, uv2 are coordinates of its own (fur, window)
    /// </summary>
    public class SnowPen
    {
        // What a vertex is, in uv.x
        public const int Plain = 0, Wood = 1, Needles = 2, Snow = 3, Window = 4, Fur = 5, Eye = 6;

        readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>();
        readonly List<Color> colour = new List<Color>();
        readonly List<Vector2> what = new List<Vector2>(), own = new List<Vector2>();
        readonly List<int> order = new List<int>();

        public int Count => at.Count;

        public void Clear() { at.Clear(); normal.Clear(); colour.Clear(); what.Clear(); own.Clear(); order.Clear(); }

        public int Vertex(Vector3 p, Vector3 n, Color c, int kind, float snow = 0, Vector2 uv = default)
        {
            at.Add(p); normal.Add(n); colour.Add(c); what.Add(new Vector2(kind, snow)); own.Add(uv);
            return at.Count - 1;
        }

        public void Triangle(int a, int b, int c) { order.Add(a); order.Add(b); order.Add(c); }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, int kind, float snow = 0)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            Triangle(Vertex(a, n, col, kind, snow), Vertex(b, n, col, kind, snow), Vertex(c, n, col, kind, snow));
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, int kind, float snow = 0)
        {
            var n = Vector3.Cross(b - a, d - a).normalized;
            int i = Vertex(a, n, col, kind, snow, new Vector2(0, 0)); Vertex(b, n, col, kind, snow, new Vector2(1, 0));
            Vertex(c, n, col, kind, snow, new Vector2(1, 1)); Vertex(d, n, col, kind, snow, new Vector2(0, 1));
            Triangle(i, i + 1, i + 2); Triangle(i, i + 2, i + 3);
        }

        public void Box(Vector3 middle, Vector3 size, Quaternion turn, Color col, int kind, float snow = 0)
        {
            Vector3 C(float x, float y, float z) => middle + turn * Vector3.Scale(size, new Vector3(x, y, z) * 0.5f);
            Quad(C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), col, kind, snow);
            Quad(C(1, -1, -1), C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), col, kind, snow);
            Quad(C(1, -1, 1), C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), col, kind, snow);
            Quad(C(-1, -1, -1), C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), col, kind, snow);
            Quad(C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1), C(-1, 1, -1), col, kind, snow);
            Quad(C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1), col, kind, snow);
        }

        /// <summary> A round bar from a to b, closed at both ends </summary>
        public void Bar(Vector3 a, Vector3 b, float ra, float rb, int sides, Color col, int kind, float snow = 0)
        {
            var t = (b - a).normalized;
            var x = Vector3.Cross(t, Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(x, t);
            int first = Count;
            for (int i = 0; i <= sides; i++)
            {
                float q = i * Mathf.PI * 2 / sides;
                var d = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                Vertex(a + d * ra, d, col, kind, snow, new Vector2(0, q * ra));
                Vertex(b + d * rb, d, col, kind, snow, new Vector2((b - a).magnitude, q * rb));
            }
            for (int i = 0; i < sides; i++)
            {
                int k = first + i * 2;
                Triangle(k, k + 1, k + 3); Triangle(k, k + 3, k + 2);
                float q = i * Mathf.PI * 2 / sides, r = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d = x * Mathf.Cos(q) + y * Mathf.Sin(q), e = x * Mathf.Cos(r) + y * Mathf.Sin(r);
                if (ra > 0.001f) Tri(a, a + d * ra, a + e * ra, col, kind, snow);
                if (rb > 0.001f) Tri(b, b + e * rb, b + d * rb, col, kind, snow);
            }
        }

        /// <summary> A ball, squashed by its three radii and made lumpy </summary>
        public void Lump(Vector3 middle, Vector3 radii, Quaternion turn, Color col, int kind, float snow = 0, float rough = 0, int around = 16)
        {
            int down = around / 2, first = Count;
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= around; i++)
                {
                    float lat = Mathf.PI * ((float)j / down - 0.5f), lon = Mathf.PI * 2 * (i % around) / around;
                    var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float bump = 1 + rough * (Mathf.Sin(d.x * 5.3f + d.y * 3.1f) * Mathf.Sin(d.z * 4.7f - d.y * 2.3f) + 0.5f * Mathf.Sin(d.x * 11 + d.z * 9 + d.y * 13));
                    var p = middle + turn * (Vector3.Scale(d, radii) * bump);
                    var n = turn * new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized;
                    Vertex(p, n, col, kind, snow, new Vector2(lat * radii.y, lon * radii.x));
                }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < around; i++)
                {
                    int k = first + j * (around + 1) + i;
                    Triangle(k, k + around + 1, k + around + 2); Triangle(k, k + around + 2, k + 1);
                }
        }

        public Mesh Fill(Mesh m)
        {
            m.Clear();
            m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(at); m.SetNormals(normal); m.SetColors(colour); m.SetUVs(0, what); m.SetUVs(1, own);
            m.SetTriangles(order, 0);
            m.RecalculateBounds();
            return m;
        }

        public Mesh Build(string name) => Fill(new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave });
    }
}
