using System.Collections.Generic;
using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// The fox walks: each paw, once it has landed, stays where it is in the world until it is lifted again. Its body
    /// (SnowFoxShape) is sculpted once and moved by bones in the vertex shader
    /// </summary>
    public class SnowFox
    {
        public const float Size = 1.35f, Sink = 0.065f, Speed = 0.55f;
        const float Cycle = 0.9f, Stance = 0.7f;

        public Vector3 position;
        public float yaw;
        public Vector2? target;
        public readonly Mesh mesh;
        /// <summary> The same body with fewer points, for the shells of fur and for its shadow </summary>
        public readonly Mesh coarse;
        readonly List<Vector3> obstacles;
        System.Random random;

        float phase, speed, pause, clock, headYaw, headPitch;

        class Paw { public Vector3 at, from, to; public Vector2 rest; public float offset; public bool lifted; }
        readonly Paw[] paws = new Paw[4];

        /// <summary> For the checks: the furthest any paw has moved while standing, and how many steps landed </summary>
        public float Slid;
        public int Landed;

        public SnowFox(List<Vector3> obstacles)
        {
            this.obstacles = obstacles;
            mesh = SnowFoxShape.Build(0.0055f, true);
            coarse = SnowFoxShape.Build(0.0105f, false);
            // Rear left, fore left, rear right, fore right: the order of a walk
            for (int i = 0; i < 4; i++)
            {
                var sole = SnowFoxShape.Leg(i)[4];
                paws[i] = new Paw { offset = -i * 0.25f, rest = new Vector2(sole.x, sole.z) };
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

        // ------------------------------------------------------------------------------------------------ pose

        /// <summary> Where each bone takes the body from where it was sculpted to where it is now </summary>
        public readonly Matrix4x4[] bones = new Matrix4x4[SnowFoxShape.Bones];
        /// <summary> The head, for whoever wants to look at its face </summary>
        public Vector3 HeadAt => bones[SnowFoxShape.Head].MultiplyPoint3x4(new Vector3(0, 0.545f, 0.40f));

        static Matrix4x4 About(Vector3 pivot, Quaternion turn) => Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-pivot);

        // Takes the bone from a0-b0 to a-b, stretched if the leg has to reach further than it is long
        static Matrix4x4 Reach(Vector3 a0, Vector3 b0, Vector3 a, Vector3 b)
        {
            Vector3 d0 = b0 - a0, d = b - a;
            var along = d0.normalized;
            float stretch = d.magnitude / d0.magnitude - 1;
            var scale = Matrix4x4.identity;
            for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) scale[r, c] += stretch * along[r] * along[c];
            return Matrix4x4.Translate(a) * Matrix4x4.Rotate(Quaternion.FromToRotation(d0, d)) * scale * Matrix4x4.Translate(-a0);
        }

        public void Build()
        {
            float pace = Mathf.Clamp01(speed / Speed);
            float bob = Mathf.Sin(phase * Mathf.PI * 4) * 0.008f * pace;
            var body = Matrix4x4.TRS(position + Vector3.up * (-Sink * 0.8f + bob * Size), Quaternion.Euler(0, yaw, 0), Vector3.one * Size);
            bones[SnowFoxShape.Body] = body;

            // Neck and head turn one on the other
            var neck = About(SnowFoxShape.NeckPivot, Quaternion.Euler(headPitch * 0.55f, headYaw * 0.45f, 0));
            bones[SnowFoxShape.Neck] = body * neck;
            bones[SnowFoxShape.Head] = body * neck * About(SnowFoxShape.HeadPivot, Quaternion.Euler(headPitch * 0.45f, headYaw * 0.55f, 0));

            // Brush: it lags behind a little and sways with the walk
            float sway = Mathf.Sin(phase * Mathf.PI * 2) * 6 * pace + Mathf.Sin(clock * 1.3f) * 3;
            var chain = Matrix4x4.identity;
            for (int i = 0; i < 4; i++)
            {
                chain = chain * About(SnowFoxShape.TailJoints[i], Quaternion.Euler(Mathf.Sin(clock * 0.8f - i * 0.6f) * 1.5f, sway * (0.5f + i * 0.35f), 0));
                bones[SnowFoxShape.Tail + i] = body * chain;
            }

            // Legs: hind ones with knee and hock, fore ones with elbow
            var inverse = body.inverse;
            for (int l = 0; l < 4; l++)
            {
                var p = paws[l]; var j = SnowFoxShape.Leg(l); bool fore = l % 2 == 1;
                var sole = inverse.MultiplyPoint3x4(p.at);
                var shift = sole - j[4];
                Vector3 wrist = j[3] + shift, ankle = j[2] + shift + (p.lifted ? new Vector3(0, 0, fore ? -0.025f : -0.01f) : Vector3.zero);
                var knee = Joint(j[0], ankle, (j[1] - j[0]).magnitude, (j[2] - j[1]).magnitude, fore ? Vector3.back : Vector3.forward);
                int b = SnowFoxShape.Legs + l * 4;
                bones[b] = body * Reach(j[0], j[1], j[0], knee);
                bones[b + 1] = body * Reach(j[1], j[2], knee, ankle);
                bones[b + 2] = body * Reach(j[2], j[3], ankle, wrist);
                bones[b + 3] = body * Matrix4x4.Translate(shift);
            }
            Shader.SetGlobalMatrixArray("_FoxBones", bones);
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
