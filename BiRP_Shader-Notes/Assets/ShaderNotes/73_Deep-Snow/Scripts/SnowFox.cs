using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// A fox built in code, its skin lofted anew every frame round a spine and four legs. It walks: each paw, once it
    /// has landed, stays where it is in the world until it is lifted again
    /// </summary>
    public class SnowFox
    {
        public const float Size = 1.35f, Sink = 0.065f, Speed = 0.55f;
        const float Cycle = 0.9f, Stance = 0.7f, Sides = 24;

        public Vector3 position;
        public float yaw;
        public Vector2? target;
        public readonly Mesh mesh;
        readonly SnowPen pen = new SnowPen();
        readonly List<Vector3> obstacles;
        System.Random random;

        float phase, speed, pause, clock, headYaw, headPitch;

        class Paw { public Vector3 at, from, to; public Vector2 rest; public float offset; public bool front, lifted; }
        readonly Paw[] paws = new Paw[4];

        /// <summary> For the checks: the furthest any paw has moved while standing, and how many steps landed </summary>
        public float Slid;
        public int Landed;

        public SnowFox(List<Vector3> obstacles)
        {
            this.obstacles = obstacles;
            mesh = new Mesh { name = "Fox", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            // Rear left, fore left, rear right, fore right: the order of a walk
            for (int i = 0; i < 4; i++)
            {
                bool front = i % 2 == 1, left = i < 2;
                paws[i] = new Paw { front = front, offset = -i * 0.25f, rest = new Vector2((left ? -1 : 1) * (front ? 0.062f : 0.07f), front ? 0.19f : -0.19f) };
            }
        }

        public void Reset(Vector2 at, float heading)
        {
            position = new Vector3(at.x, SnowPlace.Land(at.x, at.y), at.y); yaw = heading; target = null;
            phase = 0; speed = 0; pause = 0; clock = 0; headYaw = headPitch = 0; Slid = 0; Landed = 0;
            random = new System.Random(5);
            foreach (var p in paws) { p.at = p.from = p.to = Ground(position, yaw, p.rest); p.lifted = false; }
            Build();
        }

        static Vector3 Ground(Vector3 body, float heading, Vector2 local)
        {
            var w = body + Quaternion.Euler(0, heading, 0) * new Vector3(local.x, 0, local.y) * Size;
            w.y = SnowPlace.Land(w.x, w.z) - Sink;
            return w;
        }

        public void Step(float dt, bool wander)
        {
            clock += dt;
            var here = new Vector2(position.x, position.z);
            float want = 0, turn = 0;
            if (target.HasValue)
            {
                var to = target.Value - here;
                if (to.magnitude < 0.22f) { target = null; pause = 2.5f + (float)random.NextDouble() * 2; }
                else
                {
                    var dir = to.normalized;
                    foreach (var o in obstacles)
                    {
                        var away = here - new Vector2(o.x, o.y);
                        float room = away.magnitude - o.z;
                        if (room < 0.5f) dir += away.normalized * (0.5f - room) * 2.5f;
                    }
                    float goal = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    float off = Mathf.DeltaAngle(yaw, goal);
                    turn = Mathf.Clamp(off * 3, -90, 90);
                    want = Speed * Mathf.Clamp(1.15f - Mathf.Abs(off) / 110, 0.25f, 1) * Mathf.Clamp(to.magnitude * 2, 0.4f, 1);
                }
            }
            else if (wander && (pause -= dt) <= 0)
            {
                for (int tries = 0; tries < 20; tries++)
                {
                    var p = new Vector2(Mathf.Lerp(-3.6f, 3.8f, (float)random.NextDouble()), Mathf.Lerp(-2.8f, 2.8f, (float)random.NextDouble()));
                    if ((p - here).magnitude > 2 && !obstacles.Exists(o => (p - new Vector2(o.x, o.y)).magnitude < o.z + 0.5f)) { target = p; break; }
                }
                pause = 1;
            }
            speed = Mathf.MoveTowards(speed, want, dt * 1.2f);
            yaw += turn * dt * Mathf.Clamp01(speed / 0.2f + 0.3f);
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            position += forward * (speed * dt);
            position.y = SnowPlace.Land(position.x, position.z);

            // Standing, it looks about, and now and then puts its nose to the snow
            float idle = Mathf.Clamp01(1 - speed * 4);
            float look = Mathf.Sin(clock * 0.9f) * 45 * idle + Mathf.Clamp(turn * 0.35f, -30, 30);
            float nose = idle * 34 * Mathf.Clamp01(Mathf.Sin(clock * 0.55f) * 3 - 1.6f) + Mathf.Sin(phase * Mathf.PI * 4) * 2 * (1 - idle);
            headYaw = Mathf.MoveTowards(headYaw, look, dt * 80);
            headPitch = Mathf.MoveTowards(headPitch, nose, dt * 70);

            bool busy = speed > 0.02f;
            foreach (var p in paws) busy |= p.lifted || Flat(p.at - Ground(position, yaw, p.rest)) > 0.11f;
            if (busy) phase = Mathf.Repeat(phase + dt / Cycle, 1);
            foreach (var p in paws)
            {
                float f = Mathf.Repeat(phase + p.offset, 1);
                bool lifted = busy && f >= Stance;
                if (lifted)
                {
                    if (!p.lifted) p.from = p.at;
                    float u = (f - Stance) / (1 - Stance);
                    // Where the body will be half way through the coming stance
                    float ahead = (1 - f + Stance * 0.5f) * Cycle;
                    p.to = Ground(position + forward * (speed * ahead), yaw + turn * ahead * 0.5f, p.rest);
                    // Up first, then along, then down: a paw that left the snow sideways would plough a furrow
                    var at = Vector3.Lerp(p.from, p.to, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.18f, 0.82f, u)));
                    at.y += Mathf.Sqrt(Mathf.Sin(Mathf.PI * u)) * 0.2f;
                    p.at = at;
                }
                else if (p.lifted) { p.at = p.to; p.from = p.to; Landed++; }
                else Slid = Mathf.Max(Slid, Flat(p.at - p.from) * (p.from == Vector3.zero ? 0 : 1));
                p.lifted = lifted;
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        public float PawSpread
        {
            get { float m = 0; foreach (var p in paws) m = Mathf.Max(m, Flat(p.at - Ground(position, yaw, p.rest))); return m; }
        }

        // ------------------------------------------------------------------------------------------------ shape

        struct Ring
        {
            public Vector3 c; public float rx, ry, fur;
            public Ring(float x, float y, float z, float rx, float ry, float fur) { c = new Vector3(x, y, z); this.rx = rx; this.ry = ry; this.fur = fur; }
            public Ring(Vector3 c, float rx, float ry, float fur) { this.c = c; this.rx = rx; this.ry = ry; this.fur = fur; }
        }

        static readonly Color Orange = new Color(0.56f, 0.17f, 0.028f), Deep = new Color(0.36f, 0.085f, 0.018f), White = new Color(0.82f, 0.77f, 0.70f), Black = new Color(0.025f, 0.016f, 0.012f);

        static readonly Ring[] Trunk =
        {
            new Ring(0, 0.355f, -0.300f, 0.012f, 0.012f, 0.014f), new Ring(0, 0.355f, -0.270f, 0.070f, 0.076f, 0.020f),
            new Ring(0, 0.350f, -0.190f, 0.096f, 0.106f, 0.021f), new Ring(0, 0.340f, -0.065f, 0.088f, 0.095f, 0.020f),
            new Ring(0, 0.345f, 0.065f, 0.100f, 0.116f, 0.022f), new Ring(0, 0.368f, 0.165f, 0.098f, 0.120f, 0.030f),
            new Ring(0, 0.430f, 0.232f, 0.068f, 0.082f, 0.028f), new Ring(0, 0.492f, 0.282f, 0.058f, 0.062f, 0.020f),
            // The head: wide at the cheeks, then a fine muzzle
            new Ring(0, 0.532f, 0.315f, 0.080f, 0.070f, 0.020f), new Ring(0, 0.536f, 0.358f, 0.096f, 0.068f, 0.022f),
            new Ring(0, 0.530f, 0.398f, 0.072f, 0.055f, 0.009f), new Ring(0, 0.511f, 0.432f, 0.043f, 0.040f, 0.003f),
            new Ring(0, 0.503f, 0.470f, 0.029f, 0.029f, 0.002f), new Ring(0, 0.501f, 0.504f, 0.019f, 0.019f, 0.001f),
            new Ring(0, 0.501f, 0.518f, 0.002f, 0.002f, 0f)
        };

        Matrix4x4 body;
        readonly List<Color> paints = new List<Color>();
        int painted;
        static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        // Skin drawn round a chain of rings. The colour is asked for each point: how far along, and how far round
        void Loft(IList<Ring> rings, int per, Vector3 side, System.Func<float, float, Color> paint, int kind = SnowPen.Fur, float spacing = 0.07f, int sides = (int)Sides)
        {
            int n = (rings.Count - 1) * per + 1, first = pen.Count;
            var mid = new Vector3[n]; var rx = new float[n]; var ry = new float[n]; var fur = new float[n];
            for (int i = 0; i < n; i++)
            {
                int k = Mathf.Min(i / per, rings.Count - 2); float t = (i - k * per) / (float)per;
                Ring a = rings[Mathf.Max(0, k - 1)], b = rings[k], c = rings[k + 1], d = rings[Mathf.Min(rings.Count - 1, k + 2)];
                mid[i] = Spline(a.c, b.c, c.c, d.c, t);
                rx[i] = Mathf.Lerp(b.rx, c.rx, t); ry[i] = Mathf.Lerp(b.ry, c.ry, t); fur[i] = Mathf.Lerp(b.fur, c.fur, t);
            }
            int width = sides + 1;
            var at = new Vector3[n * width];
            for (int i = 0; i < n; i++)
            {
                var t = (mid[Mathf.Min(i + 1, n - 1)] - mid[Mathf.Max(i - 1, 0)]).normalized;
                var x = (side - t * Vector3.Dot(side, t)).normalized;
                var y = Vector3.Cross(t, x);
                for (int j = 0; j <= sides; j++)
                {
                    float q = (j % sides) * Mathf.PI * 2 / sides;
                    at[i * width + j] = mid[i] + x * (Mathf.Cos(q) * rx[i]) + y * (Mathf.Sin(q) * ry[i]);
                }
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j <= sides; j++)
                {
                    int here = i * width + j;
                    var along = at[i + 1 < n ? here + width : here] - at[i > 0 ? here - width : here];
                    var round = at[i * width + (j + 1) % sides] - at[i * width + (j + sides - 1) % sides];
                    var normal = Vector3.Cross(round, along);
                    if (Vector3.Dot(normal, at[here] - mid[i]) < 0) normal = -normal;
                    if (normal.sqrMagnitude < 1e-12f) normal = at[here] - mid[i];
                    // The paint does not move with the fox: it is asked for once and remembered
                    if (painted >= paints.Count)
                    {
                        var fresh = paint(i / (float)per, (j % sides) * Mathf.PI * 2 / sides);
                        paints.Add(fresh);
                    }
                    var c = paints[painted++];
                    c.a = fur[i] * Size * c.a;
                    pen.Vertex(body.MultiplyPoint3x4(at[here]), body.MultiplyVector(normal).normalized, c, kind, 0, new Vector2(i * spacing / per, j * Mathf.PI * 2 / sides * 0.065f));
                }
            for (int i = 0; i + 1 < n; i++)
                for (int j = 0; j < sides; j++)
                {
                    int k = first + i * (sides + 1) + j;
                    pen.Triangle(k, k + sides + 1, k + sides + 2); pen.Triangle(k, k + sides + 2, k + 1);
                }
        }

        void Ball(Vector3 p, Vector3 radii, Quaternion turn, Color c, float fur, int kind, int around = 14)
        {
            c.a = fur * Size;
            pen.Lump(body.MultiplyPoint3x4(p), radii * Size, body.rotation * turn, c, kind, 0, 0, around);
        }

        static float Band(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        public void Build()
        {
            pen.Clear(); painted = 0;
            float bob = Mathf.Sin(phase * Mathf.PI * 4) * 0.008f * Mathf.Clamp01(speed / Speed);
            body = Matrix4x4.TRS(position + Vector3.up * (-Sink * 0.8f + bob * Size), Quaternion.Euler(0, yaw, 0), Vector3.one * Size);

            // Neck and head turn about the base of the neck
            var pivot = new Vector3(0, 0.42f, 0.2f);
            var turn = Quaternion.Euler(headPitch, headYaw, 0);
            Vector3 Head(Vector3 p, float w) => pivot + Quaternion.Slerp(Quaternion.identity, turn, w) * (p - pivot);
            var trunk = new Ring[Trunk.Length];
            for (int i = 0; i < trunk.Length; i++) { trunk[i] = Trunk[i]; trunk[i].c = Head(trunk[i].c, i < 6 ? 0 : i == 6 ? 0.35f : i == 7 ? 0.7f : 1); }
            Loft(trunk, 4, Vector3.right, (s, a) =>
            {
                // Ragged, as where two coats of fur meet
                float up = Mathf.Sin(a) + 0.07f * Mathf.Sin(a * 23 + s * 7) * Mathf.Sin(a * 9 - s * 13);
                var c = Color.Lerp(Orange, Deep, Band(0.55f, 1, up));
                // White bib, throat and lower half of the face
                float line = s < 5 ? Mathf.Lerp(-1.1f, -0.75f, Band(2, 4.5f, s)) : s < 8 ? Mathf.Lerp(-0.45f, -0.15f, s - 7) : Mathf.Lerp(-0.12f, -0.02f, Band(9, 11, s));
                c = Color.Lerp(c, White, Band(line + 0.12f, line - 0.12f, up));
                // Dark streak from the eye towards the nose
                float streak = Band(9.6f, 10.2f, s) * Band(11.6f, 10.8f, s) * Band(0.22f, 0.38f, up) * Band(0.62f, 0.45f, up) * Band(0.6f, 0.8f, Mathf.Abs(Mathf.Cos(a)));
                c = Color.Lerp(c, new Color(0.1f, 0.035f, 0.012f), streak * 0.75f);
                // A ruff of long hair on the cheeks
                c.a = 1 + 0.8f * Band(7.6f, 8.6f, s) * Band(10.3f, 9.4f, s) * Band(0.35f, -0.15f, up) * Band(-0.9f, -0.5f, up);
                return c;
            });

            // Nose, eyes, ears
            var nose = Head(new Vector3(0, 0.508f, 0.511f), 1);
            Ball(nose, new Vector3(0.018f, 0.014f, 0.012f), turn, Black, 0, SnowPen.Eye);
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = new Vector3(side * 0.049f, 0.551f, 0.409f);
                var face = turn * Quaternion.Euler(-6, side * 38, side * 16);
                var front = Quaternion.Inverse(turn) * (face * Vector3.forward);
                // A dark rim, the amber iris and an upright pupil
                Ball(Head(eye, 1), new Vector3(0.0175f, 0.0115f, 0.0095f), face, Black, 0, SnowPen.Plain);
                Ball(Head(eye + front * 0.0030f, 1), new Vector3(0.0125f, 0.0092f, 0.0082f), face, new Color(0.78f, 0.36f, 0.02f), 0, SnowPen.Eye);
                Ball(Head(eye + front * 0.0100f, 1), new Vector3(0.0030f, 0.0072f, 0.0022f), face, Black, 0, SnowPen.Eye);

                var foot = new Vector3(side * 0.050f, 0.572f, 0.340f);
                var tip = new Vector3(side * 0.086f, 0.678f, 0.322f);
                var ear = new[]
                {
                    new Ring(Head(foot, 1), 0.043f, 0.024f, 0.006f), new Ring(Head(Vector3.Lerp(foot, tip, 0.35f), 1), 0.036f, 0.016f, 0.008f),
                    new Ring(Head(Vector3.Lerp(foot, tip, 0.75f), 1), 0.019f, 0.009f, 0.007f), new Ring(Head(tip, 1), 0.002f, 0.002f, 0.004f)
                };
                Loft(ear, 3, turn * Quaternion.Euler(0, side * 22, 0) * Vector3.right, (s, a) =>
                {
                    float front = -Mathf.Sin(a);       // the flat side that looks forward
                    var back = Color.Lerp(Orange, Black, Band(1.1f, 2.1f, s));
                    var inside = Color.Lerp(new Color(0.55f, 0.36f, 0.25f), new Color(0.09f, 0.04f, 0.025f), Band(0.6f, 2.4f, s));
                    return Color.Lerp(back, inside, Band(0.35f, 0.7f, front) * Band(2.8f, 2.2f, s));
                }, SnowPen.Fur, 0.05f, 16);
            }

            // Brush: it lags behind a little and sways with the walk
            float sway = Mathf.Sin(phase * Mathf.PI * 2) * 0.05f * Mathf.Clamp01(speed / Speed) + Mathf.Sin(clock * 1.3f) * 0.025f;
            var tail = new[]
            {
                new Ring(0, 0.362f, -0.265f, 0.040f, 0.040f, 0.018f), new Ring(sway * 0.3f, 0.345f, -0.35f, 0.064f, 0.068f, 0.030f),
                new Ring(sway * 0.8f, 0.305f, -0.45f, 0.084f, 0.088f, 0.034f), new Ring(sway * 1.3f, 0.290f, -0.55f, 0.078f, 0.080f, 0.032f),
                new Ring(sway * 1.7f, 0.305f, -0.64f, 0.050f, 0.052f, 0.028f), new Ring(sway * 2.0f, 0.335f, -0.72f, 0.003f, 0.003f, 0.016f)
            };
            Loft(tail, 5, Vector3.right, (s, a) => Color.Lerp(Color.Lerp(Orange, Deep, Band(0.2f, 1, Mathf.Sin(a))), White, Band(3.45f, 3.85f, s + 0.2f * Mathf.Sin(a * 5))));

            // Legs: hind ones with knee and hock, fore ones with elbow
            var inverse = body.inverse;
            foreach (var p in paws)
            {
                var paw = inverse.MultiplyPoint3x4(p.at);
                float x = p.rest.x > 0 ? 1 : -1;
                var hip = p.front ? new Vector3(x * 0.058f, 0.335f, 0.15f) : new Vector3(x * 0.062f, 0.34f, -0.20f);
                var ankle = paw + (p.front ? new Vector3(0, 0.07f, -0.004f) : new Vector3(0, 0.12f, -0.055f));
                var knee = Joint(hip, ankle, p.front ? 0.14f : 0.15f, p.front ? 0.14f : 0.13f, p.front ? Vector3.back : Vector3.forward);
                var wrist = paw + new Vector3(0, 0.035f, 0);
                var leg = new[]
                {
                    new Ring(hip + new Vector3(-x * 0.018f, 0.02f, 0), 0.030f, p.front ? 0.040f : 0.058f, 0.010f),
                    new Ring(Vector3.Lerp(hip, knee, 0.55f), 0.028f, p.front ? 0.031f : 0.046f, 0.010f),
                    new Ring(knee, 0.022f, 0.027f, 0.008f), new Ring(ankle, 0.0165f, 0.018f, 0.005f),
                    new Ring(wrist, 0.0165f, 0.018f, 0.004f), new Ring(paw + Vector3.up * 0.015f, 0.019f, 0.022f, 0.004f)
                };
                Loft(leg, 3, Vector3.right, (s, a) => Color.Lerp(Orange, Black, Band(2.1f, 3.0f, s)), SnowPen.Fur, 0.08f, 14);
                Ball(paw + new Vector3(0, 0.021f, -0.006f), new Vector3(0.026f, 0.021f, 0.027f), Quaternion.identity, Black, 0.004f, SnowPen.Fur, 10);
                // Four toes, so that the print is that of a paw
                for (int toe = 0; toe < 4; toe++)
                {
                    bool middle = toe == 1 || toe == 2;
                    var at = new Vector3((toe - 1.5f) * 0.0215f, 0.012f, middle ? 0.052f : 0.033f);
                    Ball(paw + at, new Vector3(0.0092f, 0.012f, 0.015f), Quaternion.Euler(0, (toe - 1.5f) * 9, 0), Black, 0, SnowPen.Fur, 8);
                }
            }
            pen.Fill(mesh);
        }

        static Vector3 Joint(Vector3 a, Vector3 c, float l1, float l2, Vector3 bend)
        {
            var d = c - a;
            float len = Mathf.Clamp(d.magnitude, 0.01f, l1 + l2 - 0.001f);
            var n = d.normalized;
            float x = (l1 * l1 - l2 * l2 + len * len) / (2 * len), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var side = (bend - n * Vector3.Dot(bend, n)).normalized;
            return a + n * (x * d.magnitude / len) + side * h;
        }
    }
}
