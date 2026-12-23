using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary> The little island: a windmill village on a cliff, a stream that falls into the sea, a boat and a walker </summary>
    public class PixelWorld
    {
        public const float Top = 2.6f, SeaRadius = 12.2f;
        const float A = 7.4f, B = 5.4f;

        public struct Piece
        {
            public Mesh mesh;
            public Matrix4x4 at;
            public bool mirrored, shadow;
        }

        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Vector4> Lamps = new List<Vector4>(); // place and reach

        readonly List<Mesh> made = new List<Mesh>();
        Mesh island, sea, water, sails, body, leg, boat, bird, wing, puff;
        static readonly Vector3 Mill = new Vector3(-3.7f, Top, 0.9f);
        static readonly Vector3[] Chimneys = { new Vector3(3.15f, Top + 2.35f, 2.55f), new Vector3(3.95f, Top + 1.85f, -3.1f) };
        static readonly Vector2[] Walk = { new Vector2(-3.5f, -0.35f), new Vector2(-2.3f, -1.5f), new Vector2(-0.6f, -1.55f), new Vector2(1.3f, -1.5f), new Vector2(2.9f, -1.9f), new Vector2(4.4f, -1.4f), new Vector2(4.7f, -0.55f) };
        static readonly Vector2[] Stream = { new Vector2(0.2f, 4.4f), new Vector2(0.75f, 3.1f), new Vector2(0.3f, 1.5f), new Vector2(0.55f, 0f), new Vector2(0.3f, -1.5f), new Vector2(1.05f, -3f), new Vector2(0.8f, -4.2f) };

        /// <summary> Where the cliff is in each direction. The shader of the sea does the same sum to draw its foam </summary>
        public static float Shore(float angle) => 1 + 0.07f * Mathf.Sin(3 * angle + 1) + 0.05f * Mathf.Sin(5 * angle + 4) + 0.03f * Mathf.Sin(11 * angle);
        static Vector3 Rim(float angle, float scale, float y) => new Vector3(Mathf.Cos(angle) * A * Shore(angle) * scale, y, Mathf.Sin(angle) * B * Shore(angle) * scale);

        public PixelWorld()
        {
            var s = new PixelShapes();
            Land(s); Water(); Village(s); Green(s);
            island = Keep(s, "Island");
            Moving();
        }

        Mesh Keep(PixelShapes s, string name) { var m = s.Mesh(name); made.Add(m); return m; }
        public void Release() { foreach (var m in made) Object.DestroyImmediate(m); made.Clear(); }

        static float Hash(int i) { float v = Mathf.Sin(i * 127.1f + 3.7f) * 43758.5453f; return v - Mathf.Floor(v); }

        void Land(PixelShapes s)
        {
            const int N = 56;
            float[] y = { -0.4f, 0.75f, 1.65f, Top - 0.25f }, wide = { 1.03f, 0.985f, 0.995f, 0.97f };
            var ring = new Vector3[y.Length, N];
            for (int l = 0; l < y.Length; l++)
                for (int i = 0; i < N; i++)
                {
                    float a = (i + (l % 2) * 0.5f) * Mathf.PI * 2 / N;
                    ring[l, i] = Rim(a, wide[l] + (Hash(i * 7 + l * 113) - 0.5f) * 0.09f, y[l] + (l == 1 || l == 2 ? (Hash(i + l * 57) - 0.5f) * 0.45f : 0));
                }
            s.Object = 2;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                for (int l = 0; l + 1 < y.Length; l++) s.Quad(ring[l, i], ring[l + 1, i], ring[l + 1, j], ring[l, j], PixelMat.Rock);
                // A lip of grass that hangs over the rock, and the flat top
                float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N;
                Vector3 p = Rim(a, 1.0f, Top), q = Rim(b, 1.0f, Top);
                s.Quad(ring[y.Length - 1, i], p, q, ring[y.Length - 1, j], PixelMat.Grass);
                s.Triangle(new Vector3(0, Top, 0), q, p, PixelMat.Grass);
                if (Hash(i * 31) > 0.45f) s.Triangle(p + Vector3.down * 0.05f, Vector3.Lerp(p, q, 0.5f) * 1.004f + Vector3.down * (0.35f + Hash(i) * 0.3f), q + Vector3.down * 0.05f, PixelMat.Grass);
            }
            // Fallen rocks at the foot
            for (int i = 0; i < 26; i++)
            {
                float a = Hash(i + 300) * Mathf.PI * 2, size = 0.22f + Hash(i + 400) * 0.45f;
                if (a > 4.55f && a < 5.05f) continue; // where the water falls
                s.Object = 3 + i % 4;
                s.Blob(Rim(a, 1.05f + Hash(i + 500) * 0.08f, 0), new Vector3(size, size * 0.8f, size), PixelMat.Rock, 0.35f, i, 0);
            }
        }

        // Sea, stream and fall go in their own mesh: they are not mirrored and cast no shadow
        void Water()
        {
            var s = new PixelShapes { Object = 9 };
            const int N = 72;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * SeaRadius, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * SeaRadius;
                s.Triangle(Vector3.zero, q, p, PixelMat.Sea);
            }
            for (int i = 0; i + 1 < Stream.Length; i++)
            {
                float w = 0.36f;
                Vector3 p = new Vector3(Stream[i].x, Top + 0.012f, Stream[i].y), q = new Vector3(Stream[i + 1].x, Top + 0.012f, Stream[i + 1].y);
                s.Quad(p + Vector3.left * w, p + Vector3.right * w, q + Vector3.right * w, q + Vector3.left * w, PixelMat.Stream);
            }
            // The fall: from the lip out and down
            var lip = Stream[Stream.Length - 1];
            float edge = -B * Shore(Mathf.PI * 1.5f);
            Vector3[] fall = { new Vector3(lip.x, Top + 0.012f, lip.y), new Vector3(lip.x, Top + 0.012f, edge - 0.25f), new Vector3(lip.x, Top - 0.55f, edge - 0.55f), new Vector3(lip.x, 0.02f, edge - 0.75f) };
            for (int i = 0; i + 1 < fall.Length; i++)
            {
                float w = i == 0 ? 0.36f : 0.34f + i * 0.07f, v = i == 0 ? 0.36f : 0.34f + (i - 1) * 0.07f;
                s.Quad(fall[i] + Vector3.left * v, fall[i] + Vector3.right * v, fall[i + 1] + Vector3.right * w, fall[i + 1] + Vector3.left * w, i == 0 ? PixelMat.Stream : PixelMat.Fall);
            }
            water = Keep(s, "Water");
            // The side of the block of sea
            var side = new PixelShapes { Object = 10 };
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * SeaRadius, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * SeaRadius;
                side.Quad(p + Vector3.down * 0.35f, p, q, q + Vector3.down * 0.35f, PixelMat.Shallow);
                float m = 1.15f + 0.35f * Hash(i), n = 1.15f + 0.35f * Hash((i + 1) % N);
                side.Quad(p + Vector3.down * m, p + Vector3.down * 0.35f, q + Vector3.down * 0.35f, q + Vector3.down * n, PixelMat.Sea);
                side.Quad(p * 0.94f + Vector3.down * (m + 0.7f), p + Vector3.down * m, q + Vector3.down * n, q * 0.94f + Vector3.down * (n + 0.7f), PixelMat.Rock);
            }
            sea = Keep(side, "Sea side");
        }

        void House(PixelShapes s, Vector2 at, float yaw, float w, float d, float h, PixelMat wall, PixelMat roof, int id, bool chimney)
        {
            s.At = Matrix4x4.TRS(new Vector3(at.x, Top, at.y), Quaternion.Euler(0, yaw, 0), Vector3.one);
            s.Object = id;
            s.Box(new Vector3(0, 0.09f, 0), new Vector3(w + 0.14f, 0.18f, d + 0.14f), PixelMat.Stone);
            s.Box(new Vector3(0, h / 2, 0), new Vector3(w, h, d), wall);
            float x = w / 2, z = d / 2, peak = h + d * 0.55f, o = 0.24f;
            // Gables, then two roof slopes with thickness
            s.Triangle(new Vector3(-x, h, -z), new Vector3(-x, peak - 0.08f, 0), new Vector3(-x, h, z), wall);
            s.Triangle(new Vector3(x, h, z), new Vector3(x, peak - 0.08f, 0), new Vector3(x, h, -z), wall);
            s.Object = id + 1;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 e0 = new Vector3(-x - o, h - 0.14f, side * (z + o)), e1 = new Vector3(x + o, h - 0.14f, side * (z + o));
                Vector3 r0 = new Vector3(-x - o, peak, 0), r1 = new Vector3(x + o, peak, 0), up = Vector3.up * 0.16f;
                if (side < 0) { s.Quad(e0 + up, r0 + up, r1 + up, e1 + up, roof); s.Quad(e0, e0 + up, e1 + up, e1, roof); s.Quad(e0, r0, r0 + up, e0 + up, roof); s.Quad(e1, e1 + up, r1 + up, r1, roof); }
                else { s.Quad(e1 + up, r1 + up, r0 + up, e0 + up, roof); s.Quad(e1, e1 + up, e0 + up, e0, roof); s.Quad(e1, r1, r1 + up, e1 + up, roof); s.Quad(e0, e0 + up, r0 + up, r0, roof); }
            }
            s.Box(new Vector3(0, peak + 0.17f, 0), new Vector3(w + o * 2, 0.09f, 0.16f), PixelMat.Timber);
            if (chimney) { s.Object = id + 2; s.Box(new Vector3(x * 0.55f, peak - 0.05f, z * 0.3f), new Vector3(0.3f, 0.8f, 0.3f), PixelMat.Stone); }
            s.Object = id + 3;
            s.Box(new Vector3(-w * 0.22f, 0.42f, -z - 0.02f), new Vector3(0.42f, 0.84f, 0.06f), PixelMat.Timber);
            for (int k = 0; k < 2; k++)
            {
                var p = k == 0 ? new Vector3(w * 0.22f, h * 0.55f, -z - 0.02f) : new Vector3(x + 0.02f, h * 0.55f, 0);
                var size = k == 0 ? new Vector3(0.38f, 0.38f, 0.05f) : new Vector3(0.05f, 0.38f, 0.38f);
                s.Box(p, size, PixelMat.Window);
                s.Box(p + Vector3.down * 0.25f, Vector3.Scale(size, new Vector3(1.3f, 0.2f, 1.3f)), PixelMat.Timber);
            }
            // And one at the back, for who walks round
            s.Box(new Vector3(-w * 0.18f, h * 0.55f, z + 0.02f), new Vector3(0.38f, 0.38f, 0.05f), PixelMat.Window);
            s.Box(new Vector3(-w * 0.18f, h * 0.55f - 0.25f, z + 0.03f), new Vector3(0.5f, 0.08f, 0.07f), PixelMat.Timber);
            s.At = Matrix4x4.identity;
        }

        void Village(PixelShapes s)
        {
            House(s, new Vector2(2.7f, 2.35f), -8, 1.9f, 1.45f, 1.25f, PixelMat.Wall, PixelMat.RoofRed, 20, true);
            House(s, new Vector2(4.75f, 0.45f), 24, 1.45f, 1.25f, 1.05f, PixelMat.Wall2, PixelMat.RoofBlue, 26, false);
            House(s, new Vector2(3.55f, -3.3f), 14, 1.3f, 1.15f, 0.95f, PixelMat.Wall, PixelMat.RoofBlue, 32, true);

            // The mill: stone foot, white tower, wooden gallery and a pointed cap
            s.At = Matrix4x4.Translate(Mill);
            s.Object = 40; s.Tube(Vector3.zero, 0.6f, 1.25f, 1.15f, 8, PixelMat.Stone, true, 0.5f);
            s.Object = 41; s.Tube(new Vector3(0, 0.6f, 0), 2.7f, 1.05f, 0.72f, 8, PixelMat.Wall, true, 0.5f);
            s.Object = 42; s.Tube(new Vector3(0, 3.3f, 0), 0.14f, 0.92f, 0.92f, 8, PixelMat.Timber, true, 0.5f);
            s.Object = 43; s.Tube(new Vector3(0, 3.44f, 0), 1.15f, 0.9f, 0, 8, PixelMat.RoofRed, false, 0.5f);
            s.Object = 44;
            s.Box(new Vector3(0, 0.48f, -1.17f), new Vector3(0.46f, 0.96f, 0.1f), PixelMat.Timber);
            s.Box(new Vector3(0, 1.75f, -0.9f), new Vector3(0.34f, 0.42f, 0.14f), PixelMat.Window);
            s.Box(new Vector3(0.66f, 2.3f, -0.55f), new Vector3(0.14f, 0.38f, 0.3f), PixelMat.Window, -40);
            s.Box(new Vector3(0, 1.6f, 0.92f), new Vector3(0.34f, 0.42f, 0.14f), PixelMat.Window);
            s.Box(new Vector3(0, 1.3f, 0.99f), new Vector3(0.5f, 0.08f, 0.1f), PixelMat.Timber);
            s.Box(new Vector3(0.9f, 0.9f, 0.35f), new Vector3(0.14f, 0.36f, 0.3f), PixelMat.Window, 22);
            s.Box(new Vector3(0, 3.02f, -0.85f), new Vector3(0.22f, 0.22f, 0.6f), PixelMat.Timber);
            s.At = Matrix4x4.identity;

            // The path: dirt under the feet of the walker, and from it to each door
            s.Object = 2;
            void Road(Vector2 a, Vector2 b, float w, float lift)
            {
                var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * w;
                Vector3 V(Vector2 p) => new Vector3(p.x, Top + lift, p.y);
                s.Quad(V(a - n - d * 0.15f), V(a + n - d * 0.15f), V(b + n + d * 0.15f), V(b - n + d * 0.15f), PixelMat.Path);
            }
            for (int i = 0; i + 1 < Walk.Length; i++) Road(Walk[i], Walk[i + 1], 0.3f, 0.02f + i * 0.0004f);
            Road(new Vector2(-3.7f, -0.1f), Walk[0], 0.25f, 0.03f);
            Road(new Vector2(3.2f, 1.6f), new Vector2(3.6f, -1.6f), 0.2f, 0.016f);

            // A wooden bridge over the stream
            s.Object = 50;
            for (int i = 0; i < 6; i++)
            {
                float x = -0.2f + i * 0.24f, lift = 0.1f + 0.16f * Mathf.Sin((i + 0.5f) / 6 * Mathf.PI);
                s.Box(new Vector3(x, Top + lift, -1.52f), new Vector3(0.22f, 0.09f, 0.85f), PixelMat.Path);
                foreach (float z in new[] { -1.95f, -1.09f }) s.Box(new Vector3(x, Top + lift + 0.34f, z), new Vector3(0.25f, 0.08f, 0.08f), PixelMat.Timber);
            }
            foreach (float x in new[] { -0.28f, 1.1f })
                foreach (float z in new[] { -1.95f, -1.09f }) s.Box(new Vector3(x, Top + 0.27f, z), new Vector3(0.1f, 0.55f, 0.1f), PixelMat.Timber);
            // Stones along the banks
            for (int i = 0; i + 1 < Stream.Length; i++)
                for (int k = 0; k < 4; k++)
                {
                    var p = Vector2.Lerp(Stream[i], Stream[i + 1], (k + 0.3f) / 4);
                    float side = (k + i) % 2 == 0 ? 0.46f : -0.46f, size = 0.1f + Hash(i * 9 + k) * 0.09f;
                    if (Mathf.Abs(p.y + 1.52f) < 0.55f) continue;
                    s.Object = 51 + k; s.Blob(new Vector3(p.x + side, Top + 0.04f, p.y), new Vector3(size, size * 0.7f, size), PixelMat.Stone, 0.3f, i + k, 0);
                }

            // Lamps along the way
            int id = 60;
            foreach (var p in new[] { new Vector2(-2.6f, -0.75f), new Vector2(-0.55f, -2.2f), new Vector2(2.2f, -1.05f), new Vector2(3.85f, 1.25f), new Vector2(-4.5f, -0.6f) })
            {
                s.Object = id++;
                s.Box(new Vector3(p.x, Top + 0.48f, p.y), new Vector3(0.08f, 0.96f, 0.08f), PixelMat.Iron);
                s.Box(new Vector3(p.x, Top + 1.07f, p.y), new Vector3(0.22f, 0.24f, 0.22f), PixelMat.Lamp);
                s.Tube(new Vector3(p.x, Top + 1.19f, p.y), 0.13f, 0.17f, 0, 4, PixelMat.Iron, false, 0.5f);
                Lamps.Add(new Vector4(p.x, Top + 1.05f, p.y, 2.6f));
            }
            Lamps.Add(new Vector4(2.4f, Top + 0.8f, 1.2f, 1.8f)); // the windows
            Lamps.Add(new Vector4(-3.7f, Top + 0.9f, -0.5f, 1.8f));

            // Hay, barrels, a well and a small jetty
            s.Object = 70;
            s.At = Matrix4x4.TRS(new Vector3(-5.5f, Top, 0.1f), Quaternion.Euler(0, 20, 0), Vector3.one);
            s.Tube(Vector3.zero, 0.42f, 0.42f, 0.36f, 9, PixelMat.Hay); s.Tube(new Vector3(0.7f, 0, 0.35f), 0.34f, 0.34f, 0.28f, 9, PixelMat.Hay);
            s.At = Matrix4x4.identity; s.Object = 71;
            s.Tube(new Vector3(1.75f, Top, 1.35f), 0.42f, 0.2f, 0.2f, 8, PixelMat.Timber);
            s.Tube(new Vector3(2.1f, Top, 1.2f), 0.32f, 0.16f, 0.16f, 8, PixelMat.Timber);
            s.Object = 72;
            var well = new Vector3(-1.9f, Top, 0.75f);
            s.Tube(well, 0.45f, 0.48f, 0.48f, 8, PixelMat.Stone);
            s.Tube(well + Vector3.up * 0.451f, 0.01f, 0.32f, 0.32f, 8, PixelMat.Iron);
            foreach (float x in new[] { -0.42f, 0.42f }) s.Box(well + new Vector3(x, 0.75f, 0), new Vector3(0.09f, 1f, 0.09f), PixelMat.Timber);
            s.Object = 73; s.Tube(well + Vector3.up * 1.2f, 0.45f, 0.68f, 0, 4, PixelMat.RoofRed, false, 0.5f);
            s.Object = 74;
            var jetty = Rim(5.55f, 1.0f, 0.22f);
            for (int i = 0; i < 9; i++)
            {
                var p = jetty + new Vector3(0.18f, 0, -0.2f) * i * 1.15f;
                s.Box(p, new Vector3(0.75f, 0.08f, 0.22f), PixelMat.Path, -42);
                if (i % 3 == 2) foreach (float side in new[] { -0.36f, 0.36f }) s.Box(p + Quaternion.Euler(0, -42, 0) * new Vector3(side, -0.08f, 0), new Vector3(0.12f, 0.55f, 0.12f), PixelMat.Timber);
            }
        }

        static bool Free(Vector2 p, float room)
        {
            foreach (var path in new[] { Walk, Stream })
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    Vector2 d = path[i + 1] - path[i];
                    float t = Mathf.Clamp01(Vector2.Dot(p - path[i], d) / d.sqrMagnitude);
                    if ((p - path[i] - d * t).magnitude < room) return false;
                }
            foreach (var h in new[] { new Vector3(2.7f, 2.35f, 1.4f), new Vector3(4.75f, 0.45f, 1.1f), new Vector3(3.55f, -3.3f, 1.15f), new Vector3(Mill.x, Mill.z, 1.7f), new Vector3(-1.9f, 0.75f, 0.7f) })
                if ((p - new Vector2(h.x, h.y)).magnitude < h.z) return false;
            return true;
        }

        void Green(PixelShapes s)
        {
            int id = 80;
            void Pine(float x, float z, float size)
            {
                s.Object = id++;
                s.At = Matrix4x4.TRS(new Vector3(x, Top, z), Quaternion.Euler(0, x * 37, 0), Vector3.one * size);
                s.Tube(Vector3.zero, 0.5f, 0.14f, 0.12f, 5, PixelMat.Trunk, false);
                for (int k = 0; k < 3; k++)
                {
                    s.Sway = k * 0.14f;
                    s.Tube(new Vector3(0, 0.35f + k * 0.55f, 0), 0.95f - k * 0.08f, 0.82f - k * 0.2f, 0, 7, PixelMat.Pine, false, k * 0.4f);
                }
                s.Sway = 0;
            }
            void Round(float x, float z, float size, PixelMat leaf)
            {
                s.Object = id++;
                s.At = Matrix4x4.TRS(new Vector3(x, Top, z), Quaternion.identity, Vector3.one * size);
                s.Tube(Vector3.zero, 0.85f, 0.16f, 0.1f, 5, PixelMat.Trunk, false);
                s.Sway = 0.28f; s.Blob(new Vector3(0, 1.25f, 0), new Vector3(0.75f, 0.66f, 0.75f), leaf, 0.22f, id);
                s.Sway = 0.45f; s.Blob(new Vector3(0.18f, 1.75f, -0.1f), new Vector3(0.5f, 0.44f, 0.5f), leaf, 0.22f, id + 1);
                s.Sway = 0.2f; s.Blob(new Vector3(-0.45f, 1.0f, -0.18f), new Vector3(0.42f, 0.36f, 0.42f), leaf, 0.2f, id + 2);
                s.Sway = 0;
            }
            Pine(-5.9f, 2.2f, 1.05f); Pine(-5.1f, 3.3f, 1.25f); Pine(-3.9f, 3.7f, 0.9f); Pine(4.6f, 2.9f, 1.15f); Pine(5.7f, 1.8f, 0.85f); Pine(1.5f, 4.2f, 0.95f); Pine(-6.5f, 0.9f, 0.75f); Pine(3.6f, 3.7f, 0.8f);
            Round(-1.6f, 3.6f, 1.0f, PixelMat.Leaf2); Round(-0.8f, 2.8f, 0.7f, PixelMat.Leaf); Round(6.1f, -0.7f, 0.9f, PixelMat.Leaf2); Round(-6.0f, -1.3f, 0.9f, PixelMat.Leaf); Round(-5.0f, -2.8f, 0.6f, PixelMat.Leaf2); Round(5.5f, -2.3f, 0.6f, PixelMat.Leaf);
            s.At = Matrix4x4.identity;
            // Tufts, bushes and flowers where nothing else stands
            var random = new System.Random(11);
            float R() => (float)random.NextDouble();
            for (int i = 0; i < 520; i++)
            {
                var p = new Vector2((R() - 0.5f) * 2 * A, (R() - 0.5f) * 2 * B);
                float a = Mathf.Atan2(p.y / B, p.x / A), k = new Vector2(p.x / A, p.y / B).magnitude;
                if (k > Shore(a) * 0.94f || !Free(p, 0.55f)) continue;
                var at = new Vector3(p.x, Top, p.y);
                s.Object = 2;
                float kind = R();
                if (i % 23 == 0) { s.Sway = 0.06f; s.Object = 130 + i % 30; s.Blob(at + Vector3.up * 0.12f, new Vector3(0.3f, 0.24f, 0.3f), PixelMat.Leaf, 0.3f, i, 0); s.Sway = 0; }
                else if (Mathf.PerlinNoise(p.x * 0.8f + 5, p.y * 0.8f) > 0.55f && kind < 0.55f)
                {
                    var m = kind < 0.2f ? PixelMat.FlowerWhite : kind < 0.38f ? PixelMat.FlowerYellow : PixelMat.FlowerRed;
                    s.Box(at + Vector3.up * 0.1f, new Vector3(0.11f, 0.08f, 0.11f), m);
                }
                else if (kind > 0.8f)
                    for (int t = -1; t <= 1; t++) s.Triangle(at + new Vector3(t * 0.12f - 0.06f, 0, 0), at + new Vector3(t * 0.17f, 0.2f + R() * 0.1f, 0), at + new Vector3(t * 0.12f + 0.06f, 0, 0), PixelMat.Grass, 0, 0.25f, 0);
            }
            // A fence along the front left
            s.Object = 160;
            Vector3 last = default;
            for (int i = 0; i <= 9; i++)
            {
                var p = Rim(3.62f + i * 0.09f, 0.91f, Top);
                s.Box(p + Vector3.up * 0.25f, new Vector3(0.11f, 0.5f, 0.11f), PixelMat.Timber);
                if (i > 0) { var d = p - last; s.Box((p + last) / 2 + Vector3.up * 0.34f, new Vector3(0.05f, 0.07f, d.magnitude), PixelMat.Timber, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); }
                last = p;
            }
        }

        void Moving()
        {
            var s = new PixelShapes { Object = 170 };
            // Four sails of wooden lattice with cloth
            for (int k = 0; k < 4; k++)
            {
                s.At = Matrix4x4.Rotate(Quaternion.Euler(0, 0, k * 90));
                s.Object = 170 + k;
                s.Box(new Vector3(0, 1.15f, 0), new Vector3(0.1f, 2.3f, 0.08f), PixelMat.Timber);
                s.Box(new Vector3(0.32f, 1.38f, 0.02f), new Vector3(0.52f, 1.75f, 0.04f), PixelMat.Sail);
                for (int i = 0; i < 4; i++) s.Box(new Vector3(0.3f, 0.55f + i * 0.55f, -0.02f), new Vector3(0.62f, 0.07f, 0.04f), PixelMat.Timber);
            }
            s.At = Matrix4x4.identity; s.Object = 175; s.Box(Vector3.zero, new Vector3(0.3f, 0.3f, 0.2f), PixelMat.Iron, 0);
            sails = Keep(s, "Sails");

            // The walker: cape, pack, wide hat, red scarf and a stick. No face: at this size the hat says enough
            s = new PixelShapes { Object = 180 };
            s.Tube(new Vector3(0, 0.3f, 0), 0.55f, 0.28f, 0.14f, 7, PixelMat.Cape);
            s.Object = 181; s.Box(new Vector3(0, 0.6f, -0.24f), new Vector3(0.3f, 0.34f, 0.2f), PixelMat.Timber);
            s.Box(new Vector3(0, 0.81f, -0.24f), new Vector3(0.36f, 0.11f, 0.17f), PixelMat.Sail);
            s.Object = 182; s.Blob(new Vector3(0, 0.99f, 0.02f), new Vector3(0.16f, 0.16f, 0.16f), PixelMat.Skin);
            s.Object = 183; s.Tube(new Vector3(0, 0.84f, 0), 0.09f, 0.17f, 0.15f, 7, PixelMat.Scarf);
            s.Box(new Vector3(0.08f, 0.77f, -0.2f), new Vector3(0.11f, 0.09f, 0.34f), PixelMat.Scarf, -18);
            s.Object = 184; s.Tube(new Vector3(0, 1.07f, 0), 0.07f, 0.37f, 0.3f, 9, PixelMat.Hat);
            s.Tube(new Vector3(0, 1.14f, 0), 0.22f, 0.18f, 0.08f, 9, PixelMat.Hat);
            s.Object = 185; s.Box(new Vector3(0.31f, 0.52f, 0.1f), new Vector3(0.07f, 1.04f, 0.07f), PixelMat.Trunk);
            body = Keep(s, "Walker");
            s = new PixelShapes { Object = 186 };
            s.Box(new Vector3(0, -0.17f, 0), new Vector3(0.13f, 0.34f, 0.13f), PixelMat.Legs);
            s.Box(new Vector3(0, -0.31f, 0.05f), new Vector3(0.14f, 0.09f, 0.22f), PixelMat.Legs);
            leg = Keep(s, "Leg");

            // A small sailing boat, its bow along +z
            s = new PixelShapes { Object = 190 };
            Vector3[] deck = { new Vector3(0, 0.4f, 1.15f), new Vector3(0.5f, 0.34f, 0.35f), new Vector3(0.45f, 0.34f, -0.8f), new Vector3(-0.45f, 0.34f, -0.8f), new Vector3(-0.5f, 0.34f, 0.35f) };
            var keel = new Vector3[5];
            for (int i = 0; i < 5; i++) keel[i] = Vector3.Scale(deck[i], new Vector3(0.6f, 0, 0.82f)) + Vector3.down * 0.05f;
            for (int i = 0; i < 5; i++) { int j = (i + 1) % 5; s.Quad(keel[i], deck[i], deck[j], keel[j], PixelMat.Hull); }
            for (int i = 1; i < 4; i++) s.Triangle(deck[0] + Vector3.down * 0.07f, deck[i] + Vector3.down * 0.07f, deck[i + 1] + Vector3.down * 0.07f, PixelMat.Hay);
            s.Object = 191; s.Box(new Vector3(0, 1.45f, 0.12f), new Vector3(0.08f, 2.2f, 0.08f), PixelMat.Trunk);
            s.Object = 192;
            Vector3 foot = new Vector3(0, 0.75f, 0.08f), head = new Vector3(0, 2.45f, 0.1f), end = new Vector3(0.18f, 0.75f, -0.95f), belly = new Vector3(0.34f, 1.3f, -0.35f);
            foreach (bool back in new[] { false, true })
            {
                s.Triangle(foot, back ? belly : head, back ? head : belly, PixelMat.BoatSail);
                s.Triangle(foot, back ? end : belly, back ? belly : end, PixelMat.BoatSail);
                s.Triangle(belly, back ? end : head, back ? head : end, PixelMat.BoatSail);
                s.Triangle(new Vector3(0, 0.65f, 1.05f), back ? new Vector3(0, 2.2f, 0.18f) : new Vector3(0.15f, 0.65f, 0.22f), back ? new Vector3(0.15f, 0.65f, 0.22f) : new Vector3(0, 2.2f, 0.18f), PixelMat.BoatSail);
            }
            s.Object = 193; s.Box(new Vector3(0.07f, 2.62f, 0.12f), new Vector3(0.03f, 0.13f, 0.3f), PixelMat.Scarf);
            // The sailor at the tiller
            s.Object = 194; s.Tube(new Vector3(-0.05f, 0.3f, -0.55f), 0.34f, 0.16f, 0.1f, 6, PixelMat.RoofBlue);
            s.Blob(new Vector3(-0.05f, 0.74f, -0.55f), Vector3.one * 0.11f, PixelMat.Skin);
            s.Tube(new Vector3(-0.05f, 0.8f, -0.55f), 0.13f, 0.17f, 0.06f, 7, PixelMat.RoofRed);
            boat = Keep(s, "Boat");

            s = new PixelShapes { Object = 200 };
            s.Box(Vector3.zero, new Vector3(0.14f, 0.14f, 0.36f), PixelMat.Bird);
            bird = Keep(s, "Bird");
            s = new PixelShapes { Object = 201 };
            s.Triangle(new Vector3(0, 0, 0.09f), new Vector3(0.56f, 0, -0.12f), new Vector3(0, 0, -0.12f), PixelMat.Bird);
            wing = Keep(s, "Wing");
            s = new PixelShapes { Object = 210 };
            s.Blob(Vector3.zero, Vector3.one, PixelMat.Smoke, 0.15f, 3);
            puff = Keep(s, "Puff");
        }

        /// <summary>
        /// Puts everything where it is at time t. snap moves a point to the grid of pixels, so that a small thing keeps its
        /// shape while it moves
        /// </summary>
        public void Pose(float t, System.Func<Vector3, Vector3> snap)
        {
            Pieces.Clear();
            void Add(Mesh m, Matrix4x4 at, bool shadow = true, bool mirrored = true) => Pieces.Add(new Piece { mesh = m, at = at, shadow = shadow, mirrored = mirrored });
            Add(island, Matrix4x4.identity);
            Add(water, Matrix4x4.identity, false, false);
            Add(sea, Matrix4x4.identity, false, false);
            Add(sails, Matrix4x4.TRS(Mill + new Vector3(0, 3.02f, -1.22f), Quaternion.Euler(0, 0, t * 32), Vector3.one));

            // There and back along the path, resting at each end
            float length = 0;
            for (int i = 0; i + 1 < Walk.Length; i++) length += Vector2.Distance(Walk[i], Walk[i + 1]);
            const float speed = 0.75f, rest = 2.5f;
            float leg_ = length / speed + rest, c = Mathf.Repeat(t + 4, leg_ * 2);
            bool back = c >= leg_;
            float walked = Mathf.Clamp(((back ? c - leg_ : c) - rest) * speed, 0, length);
            bool moving = walked > 0 && walked < length;
            float left = back ? length - walked : walked;
            Vector2 p = Walk[0], dir = Vector2.right;
            for (int i = 0; i + 1 < Walk.Length; i++)
            {
                float d = Vector2.Distance(Walk[i], Walk[i + 1]);
                dir = (Walk[i + 1] - Walk[i]) / d;
                p = Walk[i] + dir * Mathf.Min(left, d);
                if (left <= d) break;
                left -= d;
            }
            if (back) dir = -dir;
            float lift = p.x > -0.3f && p.x < 1.2f ? 0.14f + 0.16f * Mathf.Sin((p.x + 0.3f) / 1.5f * Mathf.PI) : 0.02f;
            float step = moving ? Mathf.Sin(walked * 8.5f) : 0;
            var turn = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            var here = snap(new Vector3(p.x, Top + lift + Mathf.Abs(step) * 0.06f, p.y));
            var man = Matrix4x4.TRS(here, turn, Vector3.one * 1.45f);
            Add(body, man);
            for (int side = -1; side <= 1; side += 2) Add(leg, man * Matrix4x4.TRS(new Vector3(side * 0.1f, 0.36f, 0), Quaternion.Euler(step * side * 36, 0, 0), Vector3.one));

            // The boat goes round in front of the island
            float a = 4.75f + Mathf.Sin(t * 0.055f) * 0.75f, heading = Mathf.Cos(t * 0.055f) >= 0 ? 1 : -1;
            var sail = new Vector3(Mathf.Cos(a) * 9.3f, 0.03f * Mathf.Sin(t * 1.9f), Mathf.Sin(a) * 8.4f);
            var course = new Vector3(-Mathf.Sin(a) * 9.3f, 0, Mathf.Cos(a) * 8.4f) * heading;
            Add(boat, Matrix4x4.TRS(snap(sail), Quaternion.LookRotation(course) * Quaternion.Euler(0, 0, 5 + 3 * Mathf.Sin(t * 1.3f)), Vector3.one));

            for (int i = 0; i < 5; i++)
            {
                float w = t * (0.34f + i * 0.011f) + i * 0.42f + (i % 2) * 0.2f, r = 3.4f + i * 0.45f;
                var at = snap(new Vector3(-1.5f + Mathf.Cos(w) * r, Top + 4.6f + 0.35f * Mathf.Sin(t * 0.7f + i * 2), 1 + Mathf.Sin(w) * r * 0.65f));
                var face = Matrix4x4.TRS(at, Quaternion.LookRotation(new Vector3(-Mathf.Sin(w), 0, Mathf.Cos(w) * 0.65f)), Vector3.one);
                float flap = Mathf.Sin(t * 9 + i * 1.7f) * 38;
                Add(bird, face, false, false);
                Add(wing, face * Matrix4x4.Rotate(Quaternion.Euler(0, 0, flap)), false, false);
                Add(wing, face * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, -flap), new Vector3(-1, 1, 1)), false, false);
            }

            for (int c_ = 0; c_ < Chimneys.Length; c_++)
                for (int i = 0; i < 5; i++)
                {
                    float age = Mathf.Repeat(t * 0.22f + i / 5f + c_ * 0.37f, 1);
                    var at = Chimneys[c_] + new Vector3(age * age * 1.7f + 0.08f * Mathf.Sin(age * 9 + i), age * 1.9f, age * 0.3f);
                    float size = (0.14f + age * 0.26f) * Mathf.Clamp01((1 - age) * 3.5f);
                    Add(puff, Matrix4x4.TRS(snap(at), Quaternion.identity, Vector3.one * size), false, false);
                }
        }
    }
}
