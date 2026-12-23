using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Builds flat shaded meshes out of simple solids. Each vertex carries in its colour the material (red), the
    /// object it belongs to (green) and how much the wind moves it (blue)
    /// </summary>
    public class PixelShapes
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colours = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        public Matrix4x4 At = Matrix4x4.identity;
        public int Object = 1;
        public float Sway;

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, PixelMat m, float swayA = 0, float swayB = 0, float swayC = 0)
        {
            a = At.MultiplyPoint3x4(a); b = At.MultiplyPoint3x4(b); c = At.MultiplyPoint3x4(c);
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            for (int k = 0; k < 3; k++) { normals.Add(n); triangles.Add(i + k); }
            foreach (float s in new[] { swayA, swayB, swayC }) colours.Add(new Color32((byte)m, (byte)Object, (byte)(Mathf.Clamp01(Sway + s) * 255), 255));
        }

        // Corners in order round the face, clockwise seen from the side it looks to
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, PixelMat m)
        {
            Triangle(a, b, c, m);
            Triangle(a, c, d, m);
        }

        public void Box(Vector3 middle, Vector3 size, PixelMat m, float yaw = 0)
        {
            var before = At;
            At = before * Matrix4x4.TRS(middle, Quaternion.Euler(0, yaw, 0), size);
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, ((i >> 2) & 1) - 0.5f);
            Quad(p[0], p[2], p[3], p[1], m); Quad(p[5], p[7], p[6], p[4], m);
            Quad(p[4], p[6], p[2], p[0], m); Quad(p[1], p[3], p[7], p[5], m);
            Quad(p[2], p[6], p[7], p[3], m); Quad(p[4], p[0], p[1], p[5], m);
            At = before;
        }

        /// <summary> A prism, frustum or cone standing on base </summary>
        public void Tube(Vector3 bottom, float height, float r0, float r1, int sides, PixelMat m, bool cap = true, float turn = 0)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = (i + turn) * Mathf.PI * 2 / sides, b = (i + 1 + turn) * Mathf.PI * 2 / sides;
                Vector3 da = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), up = Vector3.up * height;
                Vector3 p = bottom + da * r0, q = bottom + db * r0, pt = bottom + up + da * r1, qt = bottom + up + db * r1;
                if (r1 <= 0) Triangle(p, pt, q, m);
                else
                {
                    Quad(p, pt, qt, q, m);
                    if (cap) Triangle(bottom + up, qt, pt, m);
                }
            }
        }

        /// <summary> A rough ball: an icosahedron split once, each point pushed in or out a little </summary>
        public void Blob(Vector3 middle, Vector3 radius, PixelMat m, float rough = 0, int seed = 0, int split = 1)
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var v = new[] { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            Vector3 P(Vector3 d)
            {
                d.Normalize();
                float k = 1 + rough * (Mathf.PerlinNoise(d.x * 2.3f + d.y * 1.7f + seed * 3.1f, d.z * 2.3f - d.y + seed) - 0.5f) * 2;
                return middle + Vector3.Scale(d, radius) * k;
            }
            void Face(Vector3 a, Vector3 b, Vector3 c, int depth)
            {
                if (depth == 0) { Triangle(P(a), P(b), P(c), m); return; }
                Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                Face(a.normalized, ab, ca, depth - 1); Face(b.normalized, bc, ab, depth - 1); Face(c.normalized, ca, bc, depth - 1); Face(ab, bc, ca, depth - 1);
            }
            for (int i = 0; i < f.Length; i += 3) Face(v[f[i]].normalized, v[f[i + 1]].normalized, v[f[i + 2]].normalized, split);
        }

        public Mesh Mesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
