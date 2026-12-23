using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// The coast, built in code: a hill with a village and a church, a point with a lighthouse, trees, rocks, a pier with
    /// boats and lamps along the water. Vertex colour is the paint; uv says what each thing is and when it lights
    /// </summary>
    [ExecuteAlways]
    public class DayPlace : MonoBehaviour
    {
        public Shader land, beam;

        // What a vertex is, in uv.x
        const float Plain = 0, Window = 1, Leaf = 2, Glass = 3, Lantern = 4, Ground = 5;
        const int Lamps = 24;

        static readonly Vector2 Hill = new Vector2(-62, 98), Point = new Vector2(-104, 26);
        public static readonly Vector3 Beacon = new Vector3(-104, 25.2f, 26);

        Material material, beamMaterial;
        readonly List<Renderer> solid = new List<Renderer>();
        readonly List<GameObject> made = new List<GameObject>();
        readonly Vector4[] lamps = new Vector4[Lamps], lampColours = new Vector4[Lamps];
        readonly List<Vector3> posts = new List<Vector3>(), houses = new List<Vector3>();
        GameObject beams;
        Pen pen;
        System.Random random;

        public IReadOnlyList<Renderer> Solid => solid;
        public Material Material => material;

        void OnEnable()
        {
            material = new Material(land) { hideFlags = HideFlags.HideAndDontSave };
            beamMaterial = new Material(beam) { hideFlags = HideFlags.HideAndDontSave };
            random = new System.Random(72);
            posts.Clear(); houses.Clear();
            Make("Ground", Terrain);
            Make("Village", Village);
            Make("Lighthouse", Lighthouse);
            Make("Nature", Nature);
            Make("Harbour", Harbour);
            var b = new Pen();
            for (int side = 0; side < 2; side++) Beam(b, side == 0 ? 1 : -1);
            beams = Show("Beams", b.Build(), beamMaterial, Beacon);
            beams.layer = 4;
        }

        void OnDisable()
        {
            foreach (var g in made) if (g != null) { DestroyImmediate(g.GetComponent<MeshFilter>().sharedMesh); DestroyImmediate(g); }
            made.Clear(); solid.Clear();
            DestroyImmediate(material); DestroyImmediate(beamMaterial);
        }

        void Make(string name, System.Action build)
        {
            pen = new Pen(); build();
            solid.Add(Show(name, pen.Build(), material, Vector3.zero).GetComponent<Renderer>());
        }

        GameObject Show(string name, Mesh mesh, Material m, Vector3 at)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.HideAndDontSave };
            g.transform.position = at; g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            made.Add(g);
            return g;
        }

        /// <summary> Lamps come on one after another at dusk. The lighthouse turns </summary>
        public void Tick(float hour, float sunHeight, float time)
        {
            for (int i = 0; i < Lamps; i++)
            {
                if (i >= posts.Count) { lamps[i] = new Vector4(0, -999, 0, 0); continue; }
                float when = Mathf.Lerp(1.5f, -5f, Hash(i * 7.3f));
                float on = Mathf.Clamp01((when - sunHeight) * 2.5f);
                lamps[i] = new Vector4(posts[i].x, posts[i].y, posts[i].z, on);
                // Warm, each a little dimmer or whiter than the next
                lampColours[i] = Vector4.Lerp(new Vector4(1f, 0.36f, 0.085f, 0), new Vector4(1f, 0.5f, 0.18f, 0), Hash(i * 3.7f)) * Mathf.Lerp(0.7f, 1.1f, Hash(i * 5.1f));
            }
            Shader.SetGlobalVectorArray("_DayLamp", lamps);
            Shader.SetGlobalVectorArray("_DayLampColour", lampColours);
            float lit = Mathf.Clamp01((1 - sunHeight) * 0.4f), angle = time * 0.7f;
            Shader.SetGlobalVector("_DayBeacon", new Vector4(Beacon.x, Beacon.y, Beacon.z, lit));
            Shader.SetGlobalVector("_DayBeaconDir", new Vector4(Mathf.Sin(angle), 0, Mathf.Cos(angle), 0));
            if (beams != null) { beams.transform.rotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0); beams.SetActive(lit > 0.001f); }
        }

        static float Hash(float x) { float v = Mathf.Sin(x * 12.9898f) * 43758.547f; return v - Mathf.Floor(v); }
        float Roll(float a = 0, float b = 1) => a + (float)random.NextDouble() * (b - a);

        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 37.1f, y + 11.7f) - 0.5f;

        static float Mound(float x, float z, Vector2 at, float rx, float rz, float turn)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn), dx = x - at.x, dz = z - at.y;
            float u = (dx * c - dz * s) / rx, v = (dx * s + dz * c) / rz, d = u * u + v * v;
            return Mathf.Exp(-d * d);
        }

        public static float Height(float x, float z)
        {
            float rough = Noise(x * 0.045f, z * 0.045f) * 4 + Noise(x * 0.13f, z * 0.13f) * 1.3f;
            float h = -5;
            h += 29 * Mound(x, z, Hill, 46, 40, 0.5f) * (1 + Noise(x * 0.03f, z * 0.03f) * 0.35f);
            h += 9 * Mound(x, z, new Vector2(-90, 68), 26, 40, 0.3f);
            h += 11 * Mound(x, z, Point, 17, 13, 0.4f);
            h += 6 * Mound(x, z, new Vector2(-101, 45), 10, 25, 0.1f);
            h += 16 * Mound(x, z, new Vector2(-64, 150), 60, 45, 0);
            float land = Mathf.Clamp01((h + 5) / 5);
            return h + rough * land;
        }

        static Color Paint(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f).linear;

        void Terrain()
        {
            const float step = 1.6f, x0 = -175, z0 = -5; const int nx = 140, nz = 130;
            var grass = Paint(92, 116, 52); var dry = Paint(146, 132, 76); var rock = Paint(132, 118, 104); var sand = Paint(196, 172, 128);
            int first = pen.Count;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                float x = x0 + i * step, z = z0 + j * step, y = Height(x, z);
                var n = new Vector3(Height(x - 0.8f, z) - Height(x + 0.8f, z), 1.6f, Height(x, z - 0.8f) - Height(x, z + 0.8f)).normalized;
                var c = Color.Lerp(grass, dry, Mathf.Clamp01(Noise(x * 0.07f, z * 0.07f) * 3 + 0.4f));
                c = Color.Lerp(c, rock, Mathf.Clamp01((0.84f - n.y) * 9 + (1.8f - y) * 0.7f));
                c = Color.Lerp(c, sand, Mathf.Clamp01(1.2f - Mathf.Abs(y - 0.4f) * 1.5f) * Mathf.Clamp01((n.y - 0.85f) * 10));
                pen.Vertex(new Vector3(x, y, z), n, c, Ground, 0);
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                int a = first + j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                if (Mathf.Max(Height(x0 + i * step, z0 + j * step), Height(x0 + (i + 1) * step, z0 + (j + 1) * step)) < -4.2f) continue;
                pen.Triangle(a, c, b); pen.Triangle(b, c, d);
            }
            Ridge(new Vector2(-640, 290), new Vector2(-230, 640), 60, Paint(70, 82, 66));
            Ridge(new Vector2(520, 420), new Vector2(760, -80), 75, Paint(76, 84, 72));
        }

        // A line of hills far away, only there to fade into the air
        void Ridge(Vector2 from, Vector2 to, float height, Color colour)
        {
            const int n = 90; const float wide = 90;
            var along = (to - from).normalized; var across = new Vector3(-along.y, 0, along.x);
            if (Vector3.Dot(across, new Vector3(from.x, 0, from.y)) > 0) across = -across; // towards us
            int first = pen.Count;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n; var p = Vector2.Lerp(from, to, t);
                float h = height * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.PI)), 0.6f) * (0.65f + Noise(t * 7, height) * 0.9f + Noise(t * 23, 3) * 0.25f);
                var top = new Vector3(p.x, h, p.y);
                var slope = (Vector3.up * wide + across * h).normalized;
                pen.Vertex(top + across * wide - Vector3.up * (h + 3), slope, colour, Ground, 0);
                pen.Vertex(top, slope, colour, Ground, 0);
                if (i == 0) continue;
                int a = first + (i - 1) * 2;
                pen.Triangle(a, a + 1, a + 2); pen.Triangle(a + 2, a + 1, a + 3);
            }
        }

        bool Free(Vector3 p, float room)
        {
            foreach (var h in houses) if ((h - p).sqrMagnitude < room * room) return false;
            return true;
        }

        void Village()
        {
            var walls = new[] { Paint(234, 228, 214), Paint(230, 200, 150), Paint(222, 164, 130), Paint(236, 236, 232), Paint(168, 190, 206), Paint(232, 214, 176) };
            var roofs = new[] { Paint(168, 80, 52), Paint(150, 66, 46), Paint(184, 98, 62), Paint(86, 92, 104) };
            // The church stands on top and faces the water
            var top = new Vector3(Hill.x + 4, 0, Hill.y - 8); top.y = Height(top.x, top.z) - 0.6f;
            houses.Add(top); houses.Add(top + new Vector3(5, 0, -2));
            House(top, 154, new Vector3(6.5f, 6, 10), walls[0], roofs[1], true);
            var tower = top + Quaternion.Euler(0, 154, 0) * new Vector3(4.8f, 0, 3.4f);
            var turn = Quaternion.Euler(0, 154, 0);
            pen.Box(tower + Vector3.up * 7, new Vector3(3.4f, 14, 3.4f), turn, walls[0]);
            pen.Box(tower + Vector3.up * 14.2f, new Vector3(3.9f, 0.4f, 3.9f), turn, walls[5]);
            pen.Cone(tower + Vector3.up * 14.4f, 2.5f, 0, 6, 4, roofs[3], Plain, 0, 199);
            for (int side = 0; side < 4; side++) Opening(tower + Vector3.up * 11.8f, turn * Quaternion.Euler(0, side * 90, 0), 1.72f, 0, 0.9f, 1.7f);

            // Rows of houses on the slope that looks at the water
            var toSea = new Vector2(0.62f, -0.78f).normalized; var across = new Vector2(-toSea.y, toSea.x);
            for (int row = 0; row < 7; row++)
                for (int k = -6; k <= 6; k++)
                {
                    float out_ = 13 + row * 6.3f + Roll(-1.5f, 1.5f), side = k * 7.4f + Roll(-2, 2) + (row % 2) * 3.5f;
                    var p2 = Hill + toSea * out_ + across * side;
                    float y = Height(p2.x, p2.y);
                    var p = new Vector3(p2.x, y, p2.y);
                    if (y < 2.1f || y > 24 || Roll() < 0.18f || !Free(p, 6)) continue;
                    var size = new Vector3(Roll(3.6f, 5.6f), Roll(3, 4.6f) + (Roll() < 0.2f ? 2 : 0), Roll(3.4f, 4.4f));
                    float low = Mathf.Min(y, Mathf.Min(Height(p.x - 2, p.z - 2), Height(p.x + 2, p.z - 2)));
                    size.y += y - low;
                    p.y = low - 0.2f;
                    houses.Add(new Vector3(p2.x, y, p2.y));
                    House(p, 142 + Roll(-18, 18), size, walls[random.Next(walls.Length)], roofs[random.Next(roofs.Length)], false);
                }
        }

        // A house whose front, with the door, looks along +z before turning
        void House(Vector3 at, float yaw, Vector3 size, Color wall, Color roof, bool church)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            float w = size.x, h = size.y, d = size.z, rise = church ? 3 : Mathf.Min(w, d) * 0.36f;
            pen.Box(at + Vector3.up * h / 2, size, turn, wall);
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            float e = 0.35f;
            if (!church)
            {
                // Ridge across the front
                pen.Quad(P(-w / 2 - e, h - 0.1f, d / 2 + e), P(w / 2 + e, h - 0.1f, d / 2 + e), P(w / 2 + e, h + rise, 0), P(-w / 2 - e, h + rise, 0), roof);
                pen.Quad(P(w / 2 + e, h - 0.1f, -d / 2 - e), P(-w / 2 - e, h - 0.1f, -d / 2 - e), P(-w / 2 - e, h + rise, 0), P(w / 2 + e, h + rise, 0), roof);
                pen.Tri(P(w / 2, h, d / 2), P(w / 2, h, -d / 2), P(w / 2, h + rise, 0), wall);
                pen.Tri(P(-w / 2, h, -d / 2), P(-w / 2, h, d / 2), P(-w / 2, h + rise, 0), wall);
                if (Roll() < 0.6f) pen.Box(P(Roll(-0.3f, 0.3f) * w, h + rise * 0.75f, -0.2f * d), new Vector3(0.5f, rise, 0.5f), turn, wall * 0.8f);
            }
            else
            {
                pen.Quad(P(w / 2 + e, h - 0.1f, d / 2 + e), P(w / 2 + e, h - 0.1f, -d / 2 - e), P(0, h + rise, -d / 2 - e), P(0, h + rise, d / 2 + e), roof);
                pen.Quad(P(-w / 2 - e, h - 0.1f, -d / 2 - e), P(-w / 2 - e, h - 0.1f, d / 2 + e), P(0, h + rise, d / 2 + e), P(0, h + rise, -d / 2 - e), roof);
                pen.Tri(P(-w / 2, h, d / 2), P(w / 2, h, d / 2), P(0, h + rise, d / 2), wall);
                pen.Tri(P(w / 2, h, -d / 2), P(-w / 2, h, -d / 2), P(0, h + rise, -d / 2), wall);
            }
            int floors = church ? 1 : h > 4.8f ? 3 : 2;
            for (int side = 0; side < 4; side++)
            {
                bool front = side % 2 == 0;
                float half = (front ? d : w) / 2, width = front ? w : d;
                var face = turn * Quaternion.Euler(0, side * 90, 0);
                int across = church ? (front ? 1 : 3) : Mathf.Max(1, Mathf.RoundToInt(width / 1.8f));
                for (int f = 0; f < floors; f++) for (int k = 0; k < across; k++)
                {
                    float x = (k - (across - 1) * 0.5f) * (width / across), y = church ? (front ? 4 : 3) : h - 1.15f - f * 1.7f;
                    if (!church && side == 0 && f == floors - 1 && k == 0) { pen.Box(at + face * new Vector3(x, 0.95f + (h - 3.6f) * 0.2f, half + 0.03f), new Vector3(0.85f, 1.9f, 0.08f), face, Paint(96, 70, 52)); continue; }
                    if (!church && Roll() < 0.12f) continue;
                    Opening(at + Vector3.up * y, face, half, x, church ? 0.8f : 0.72f, church ? (front ? 1.6f : 2.2f) : 0.95f);
                }
            }
        }

        // A window on a wall that is at distance "out" from "at"
        void Opening(Vector3 at, Quaternion face, float out_, float x, float w, float h)
        {
            float id = random.Next(1, 997);
            pen.Box(at + face * new Vector3(x, 0, out_ + 0.02f), new Vector3(w + 0.16f, h + 0.16f, 0.06f), face, Paint(120, 104, 88));
            pen.Box(at + face * new Vector3(x, 0, out_ + 0.05f), new Vector3(w, h, 0.05f), face, Paint(46, 58, 70), Window, id);
        }

        void Lighthouse()
        {
            float ground = Height(Point.x, Point.y) - 0.5f;
            var at = new Vector3(Point.x, ground, Point.y);
            var white = Paint(238, 236, 230); var red = Paint(176, 52, 44); var dark = Paint(52, 54, 60);
            float top = Beacon.y - 1.3f, h = top - ground;
            float Radius(float t) => Mathf.Lerp(2.7f, 1.7f, t);
            for (int i = 0; i < 5; i++)
                pen.Cone(at + Vector3.up * h * i / 5, Radius(i / 5f), Radius((i + 1) / 5f), h / 5, 20, i % 2 == 0 ? white : red, Plain, 0, 0);
            pen.Cone(at + Vector3.up * h, 2.5f, 2.5f, 0.35f, 20, dark, Plain, 0, 0);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; pen.Box(at + new Vector3(Mathf.Cos(a) * 2.35f, h + 0.8f, Mathf.Sin(a) * 2.35f), new Vector3(0.09f, 0.9f, 0.09f), Quaternion.identity, dark); }
            pen.Cone(at + Vector3.up * (h + 1.2f), 2.42f, 2.42f, 0.09f, 20, dark, Plain, 0, 0);
            pen.Cone(at + Vector3.up * (h + 0.35f), 1.25f, 1.25f, 1.85f, 12, Paint(250, 226, 170), Lantern, 0, 0);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; pen.Box(at + new Vector3(Mathf.Cos(a) * 1.27f, h + 1.27f, Mathf.Sin(a) * 1.27f), new Vector3(0.1f, 1.85f, 0.1f), Quaternion.identity, dark); }
            pen.Cone(at + Vector3.up * (h + 2.2f), 1.6f, 0, 1.3f, 16, red, Plain, 0, 0);
            var side = at + new Vector3(3, 0, 4); side.y = Height(side.x, side.z) - 0.4f;
            houses.Add(side); houses.Add(at);
            House(side, 115, new Vector3(5, 3.4f, 3.6f), white, red, false);
        }

        void Nature()
        {
            var pine = new[] { Paint(46, 82, 50), Paint(58, 94, 52), Paint(40, 70, 48) };
            var broad = new[] { Paint(96, 126, 50), Paint(118, 134, 52), Paint(72, 108, 48) };
            var trunk = Paint(92, 68, 48);
            for (int i = 0; i < 2600; i++)
            {
                float x = Roll(-150, -5), z = Roll(20, 185), y = Height(x, z);
                if (y < 2.4f || Noise(x * 0.06f, z * 0.06f) < -0.08f) continue;
                var p = new Vector3(x, y, z);
                if (!Free(p, 4.6f) || (new Vector2(x, z) - Point).magnitude < 7) continue;
                float s = Roll(0.7f, 1.35f);
                if (Roll() < 0.72f)
                {
                    var c = pine[random.Next(3)];
                    pen.Cone(p - Vector3.up * 0.3f, 0.2f * s, 0.14f * s, 1.3f * s, 5, trunk, Plain, 0, 0);
                    for (int k = 0; k < 3; k++) pen.Cone(p + Vector3.up * (0.8f + k * 0.95f) * s, (1.45f - k * 0.36f) * s, 0, (1.9f - k * 0.25f) * s, 7, c, Leaf, 0, Roll(0, 60));
                }
                else
                {
                    pen.Cone(p - Vector3.up * 0.3f, 0.22f * s, 0.16f * s, 1.5f * s, 5, trunk, Plain, 0, 0);
                    pen.Blob(p + Vector3.up * 2.2f * s, new Vector3(1.4f, 1.25f, 1.4f) * s, broad[random.Next(3)], Leaf, 0, 0.3f, random);
                }
            }
            // Rocks along the shore and a few alone in the water
            var stone = Paint(116, 106, 96);
            for (int i = 0; i < 2500; i++)
            {
                float x = Roll(-150, -5), z = Roll(5, 185), y = Height(x, z);
                if (y < -0.9f || y > 0.9f) continue;
                float s = Roll(0.35f, 1.5f);
                pen.Blob(new Vector3(x, y - s * 0.15f, z), new Vector3(s, s * Roll(0.5f, 0.9f), s * Roll(0.7f, 1.2f)), stone * Roll(0.75f, 1.15f), Plain, 0, 0.45f, random);
            }
            foreach (var r in new[] { new Vector4(-13, 32, 2.6f, 1.6f), new Vector4(-9.5f, 34, 1.4f, 0.9f), new Vector4(-17, 30, 1.1f, 0.7f), new Vector4(-78, 14, 3, 2.2f), new Vector4(-72, 11, 1.7f, 1), new Vector4(-118, 9, 3.6f, 3.4f) })
                pen.Blob(new Vector3(r.x, -0.2f, r.y), new Vector3(r.z, r.w, r.z * 0.8f), stone * 0.85f, Plain, 0, 0.5f, random);
        }

        void Harbour()
        {
            var stone = Paint(150, 140, 124); var wood = Paint(116, 88, 62); var dark = Paint(46, 48, 54);
            // A quay round the foot of the village: each piece goes where the ground meets the water
            var shore = new List<Vector3>();
            for (int i = 0; i <= 22; i++)
            {
                float a = Mathf.Lerp(88, 190, i / 22f) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                float r = 15;
                while (r < 75 && Height(Hill.x + dir.x * r, Hill.y + dir.y * r) > 1.1f) r += 0.4f;
                shore.Add(new Vector3(Hill.x + dir.x * r, 0, Hill.y + dir.y * r));
            }
            for (int pass = 0; pass < 3; pass++) for (int i = 1; i < shore.Count - 1; i++) shore[i] = (shore[i - 1] + shore[i] * 2 + shore[i + 1]) / 4;
            for (int i = 0; i + 1 < shore.Count; i++)
            {
                Vector3 a = shore[i], b = shore[i + 1];
                var turn = Quaternion.LookRotation(b - a);
                var mid = (a + b) / 2;
                pen.Box(mid + Vector3.up * 0.25f, new Vector3(3, 1.9f, (b - a).magnitude + 0.5f), turn, stone * (i % 2 == 0 ? 1 : 0.9f));
                if (i % 2 == 0 && posts.Count < 20)
                {
                    var p = mid + turn * new Vector3(-1.1f, 1.2f, 0);
                    pen.Cone(p, 0.11f, 0.08f, 2.7f, 6, dark, Plain, 0, 0);
                    pen.Cone(p + Vector3.up * 2.7f, 0.17f, 0.27f, 0.42f, 6, Paint(255, 214, 140), Glass, posts.Count, 0);
                    pen.Cone(p + Vector3.up * 3.12f, 0.36f, 0, 0.26f, 6, dark, Plain, 0, 0);
                    posts.Add(p + Vector3.up * 2.9f);
                }
            }
            // The pier, from the middle of the quay into the water, with a lamp at its end
            var from = shore[11]; var out_ = (from - new Vector3(Hill.x, 0, Hill.y)).normalized; var along = Quaternion.LookRotation(out_);
            pen.Box(from + out_ * 9 + Vector3.up * 0.8f, new Vector3(2.4f, 0.25f, 18), along, wood);
            for (int i = 0; i < 6; i++) for (int s = -1; s <= 1; s += 2)
                pen.Box(from + along * new Vector3(s * 1.1f, -0.1f, 1.5f + i * 3.3f), new Vector3(0.3f, 2.2f, 0.3f), along, wood * 0.7f);
            var end = from + out_ * 17.4f + Vector3.up * 0.9f;
            pen.Cone(end, 0.1f, 0.08f, 2.3f, 6, dark, Plain, 0, 0);
            pen.Cone(end + Vector3.up * 2.3f, 0.15f, 0.25f, 0.4f, 6, Paint(255, 214, 140), Glass, posts.Count, 0);
            pen.Cone(end + Vector3.up * 2.7f, 0.32f, 0, 0.24f, 6, dark, Plain, 0, 0);
            posts.Add(end + Vector3.up * 2.5f);
            var side = along * Vector3.right;
            Boat(from + out_ * 7 + side * 3.2f, along.eulerAngles.y + 8, Paint(186, 66, 50), true);
            Boat(from + out_ * 13 - side * 3.4f, along.eulerAngles.y - 14, Paint(52, 96, 140), false);
            Boat(from + out_ * 24 + side * 7, along.eulerAngles.y + 70, Paint(226, 222, 206), true);
            Boat(new Vector3(-27, 0, 66), 250, Paint(64, 120, 104), true);
        }

        void Boat(Vector3 at, float yaw, Color paint, bool mast)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            var deck = Paint(180, 150, 110);
            float[] z = { -2.2f, -0.8f, 0.8f, 2.6f }, w = { 0.75f, 1.05f, 0.9f, 0.02f }, y = { 0.65f, 0.6f, 0.7f, 0.9f };
            for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = P(s * w[i], y[i], z[i]), b = P(s * w[i + 1], y[i + 1], z[i + 1]), c = P(s * w[i + 1] * 0.55f, -0.1f, z[i + 1] * 0.9f), d = P(s * w[i] * 0.55f, -0.1f, z[i] * 0.9f);
                if (s > 0) pen.Quad(d, c, b, a, paint); else pen.Quad(c, d, a, b, paint);
                if (s > 0) pen.Quad(a, b, P(0, y[i + 1], z[i + 1]), P(0, y[i], z[i]), deck); else pen.Quad(b, a, P(0, y[i], z[i]), P(0, y[i + 1], z[i + 1]), deck);
            }
            pen.Quad(P(-w[0], y[0], z[0]), P(w[0], y[0], z[0]), P(w[0] * 0.55f, -0.1f, z[0] * 0.9f), P(-w[0] * 0.55f, -0.1f, z[0] * 0.9f), paint);
            if (!mast) return;
            pen.Cone(P(0, 0.6f, 0.4f), 0.07f, 0.04f, 4.2f, 5, Paint(200, 190, 170), Plain, 0, 0);
            pen.Box(P(0, 1.3f, -0.6f), new Vector3(0.08f, 0.08f, 2), turn, Paint(200, 190, 170));
        }

        static void Beam(Pen p, float way)
        {
            const int sides = 20; const float length = 75, wide = 3.6f;
            int first = p.Count;
            for (int ring = 0; ring <= 8; ring++)
            {
                float t = ring / 8f, r = Mathf.Lerp(0.6f, wide, t);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    var n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    p.Vertex(new Vector3(n.x * r, n.y * r, way * (1.2f + t * length)), n, Color.white, t, 0);
                    if (ring == 0 || i == 0) continue;
                    int q = p.Count - 1, u = q - sides - 1;
                    p.Triangle(q, u, u - 1); p.Triangle(q, u - 1, q - 1);
                }
            }
        }

        /// <summary> Rings round the viewer, closer together near him </summary>
        public static Mesh SeaMesh()
        {
            var p = new Pen();
            const int sides = 96, rings = 48;
            for (int r = 0; r <= rings; r++)
            {
                float d = r == 0 ? 0 : 3 * Mathf.Pow(1000, (r - 1f) / (rings - 1));
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    p.Vertex(new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d), Vector3.up, Color.white, 0, 0);
                    if (r == 0 || i == 0) continue;
                    int q = p.Count - 1, u = q - sides - 1;
                    p.Triangle(q - 1, q, u); p.Triangle(q - 1, u, u - 1);
                }
            }
            return p.Build();
        }

        /// <summary> Gathers triangles. Faces are flat unless the vertices are given one by one </summary>
        class Pen
        {
            readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>();
            readonly List<Color> colour = new List<Color>();
            readonly List<Vector2> what = new List<Vector2>();
            readonly List<int> order = new List<int>();

            public int Count => at.Count;

            public void Vertex(Vector3 p, Vector3 n, Color c, float kind, float id)
            {
                at.Add(p); normal.Add(n); c.a = 1; colour.Add(c); what.Add(new Vector2(kind, id));
            }

            public void Triangle(int a, int b, int c) { order.Add(a); order.Add(b); order.Add(c); }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, float kind = 0, float id = 0)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                Vertex(a, n, col, kind, id); Vertex(b, n, col, kind, id); Vertex(c, n, col, kind, id);
                Triangle(Count - 3, Count - 2, Count - 1);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float kind = 0, float id = 0)
            {
                var n = Vector3.Cross(b - a, d - a).normalized;
                Vertex(a, n, col, kind, id); Vertex(b, n, col, kind, id); Vertex(c, n, col, kind, id); Vertex(d, n, col, kind, id);
                Triangle(Count - 4, Count - 3, Count - 2); Triangle(Count - 4, Count - 2, Count - 1);
            }

            public void Box(Vector3 middle, Vector3 size, Quaternion turn, Color col, float kind = 0, float id = 0)
            {
                Vector3 C(float x, float y, float z) => middle + turn * Vector3.Scale(size, new Vector3(x, y, z) * 0.5f);
                Quad(C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), col, kind, id);
                Quad(C(1, -1, -1), C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), col, kind, id);
                Quad(C(1, -1, 1), C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), col, kind, id);
                Quad(C(-1, -1, -1), C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), col, kind, id);
                Quad(C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1), C(-1, 1, -1), col, kind, id);
            }

            public void Cone(Vector3 foot, float r0, float r1, float height, int sides, Color col, float kind, float id, float turn)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = (i * 360f / sides + turn) * Mathf.Deg2Rad, b = ((i + 1) * 360f / sides + turn) * Mathf.Deg2Rad;
                    Vector3 u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), v = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), up = Vector3.up * height;
                    int first = Count;
                    float lean = (r0 - r1) / height;
                    var nu = (u + Vector3.up * lean).normalized; var nv = (v + Vector3.up * lean).normalized;
                    if (sides < 6) nu = nv = (u + v + Vector3.up * lean * 2).normalized;
                    Vertex(foot + u * r0, nu, col, kind, id); Vertex(foot + up + u * r1, nu, col, kind, id);
                    Vertex(foot + up + v * r1, nv, col, kind, id); Vertex(foot + v * r0, nv, col, kind, id);
                    Triangle(first, first + 1, first + 2); Triangle(first, first + 2, first + 3);
                    if (r1 > 0) Tri(foot + up, foot + up + v * r1, foot + up + u * r1, col, kind, id);
                }
            }

            static readonly float Gold = (1 + Mathf.Sqrt(5)) / 2;

            // An icosahedron split once, each corner pushed in or out
            public void Blob(Vector3 middle, Vector3 size, Color col, float kind, float id, float rough, System.Random random)
            {
                float g = Gold;
                var p = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
                for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
                int[] t = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                var tris = new List<int>();
                var mids = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = Mathf.Min(a, b) * 1000L + Mathf.Max(a, b);
                    if (!mids.TryGetValue(key, out int m)) { m = p.Count; p.Add((p[a] + p[b]).normalized); mids[key] = m; }
                    return m;
                }
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    tris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                var q = new Vector3[p.Count];
                for (int i = 0; i < q.Length; i++) q[i] = middle + Vector3.Scale(p[i], size) * (1 + ((float)random.NextDouble() - 0.5f) * rough * 2);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = q[tris[i]], b = q[tris[i + 1]], c = q[tris[i + 2]];
                    if (kind != Leaf) { Tri(a, b, c, col, kind, id); continue; }
                    // Leaves are lit as one round crown, not face by face
                    int first = Count;
                    Vertex(a, p[tris[i]], col, kind, id); Vertex(b, p[tris[i + 1]], col, kind, id); Vertex(c, p[tris[i + 2]], col, kind, id);
                    Triangle(first, first + 1, first + 2);
                }
            }

            public Mesh Build()
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
                m.SetVertices(at); m.SetNormals(normal); m.SetColors(colour); m.SetUVs(0, what); m.SetTriangles(order, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
