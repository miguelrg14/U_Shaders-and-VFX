using UnityEngine;

namespace ShaderStudy
{
    /// <summary> A ball of snow that grows as it rolls: it keeps the snow that it presses </summary>
    public class SnowBall
    {
        public const float Sink = 0.06f, Biggest = 0.36f;
        public Vector3 position;
        public float radius;
        public Quaternion turn = Quaternion.identity;
        /// <summary> Snow it has picked up, in cubic metres, worked out from the way it has rolled </summary>
        public float gathered;
        public readonly Mesh mesh;

        public SnowBall()
        {
            var pen = new SnowPen();
            pen.Lump(Vector3.zero, Vector3.one, Quaternion.identity, new Color(0.86f, 0.88f, 0.92f), SnowPen.Snow, 0, 0.065f, 48);
            mesh = pen.Build("Snow ball");
        }

        public void Reset(Vector2 at, float r)
        {
            radius = r; turn = Quaternion.identity; gathered = 0;
            position = new Vector3(at.x, 0, at.y);
            Settle();
        }

        void Settle() => position.y = SnowPlace.Land(position.x, position.z) + radius - Sink;

        public void Roll(Vector2 to, float dt)
        {
            var d = new Vector3(to.x - position.x, 0, to.y - position.z);
            float far = Mathf.Min(d.magnitude, 0.7f * dt);
            if (far < 0.0005f) return;
            var dir = d.normalized;
            position += dir * far;
            turn = Quaternion.AngleAxis(far / radius * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, dir)) * turn;
            if (radius < Biggest)
            {
                // The part below the snow is a slice of a circle: two thirds of the rectangle round it
                float half = Mathf.Sqrt(Mathf.Max(0, 2 * radius * Sink - Sink * Sink));
                float volume = 4f / 3f * half * Sink * far;
                gathered += volume;
                radius = Mathf.Pow(radius * radius * radius + 3 * volume / (4 * Mathf.PI), 1f / 3f);
            }
            Settle();
        }

        public Matrix4x4 Matrix => Matrix4x4.TRS(position, turn, Vector3.one * radius);
    }

    /// <summary> A wooden sledge pulled by its rope. The back follows the front, as a trailer does </summary>
    public class SnowSledge
    {
        const float Half = 0.42f, Rope = 0.45f, Sink = 0.055f;
        public Vector3 position;
        public float yaw;
        public readonly Mesh mesh;

        public SnowSledge()
        {
            var pen = new SnowPen();
            var wood = new Color(0.34f, 0.17f, 0.06f); var red = new Color(0.42f, 0.035f, 0.02f); var iron = new Color(0.06f, 0.06f, 0.07f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.19f;
                Vector3 last = new Vector3(x, 0.022f, -Half);
                for (int k = 1; k <= 16; k++)
                {
                    float z = -Half + k * 0.06f, rise = Mathf.Max(0, z - 0.3f);
                    var next = new Vector3(x, 0.022f + rise * rise * 1.9f, z);
                    pen.Bar(last, next, 0.022f, 0.022f, 8, iron, SnowPen.Plain);
                    pen.Bar(last + Vector3.up * 0.03f, next + Vector3.up * 0.03f, 0.019f, 0.019f, 6, red, SnowPen.Wood);
                    last = next;
                }
                foreach (float z in new[] { -0.3f, 0f, 0.28f }) pen.Box(new Vector3(x, 0.12f, z), new Vector3(0.035f, 0.14f, 0.045f), Quaternion.identity, red, SnowPen.Wood);
                pen.Bar(new Vector3(x, 0.2f, -0.4f), new Vector3(x, 0.2f, 0.36f), 0.02f, 0.02f, 8, red, SnowPen.Wood, 0.8f);
                pen.Bar(new Vector3(x, 0.022f, 0.5f), new Vector3(0, 0.075f, 0.62f), 0.006f, 0.006f, 5, new Color(0.45f, 0.32f, 0.14f), SnowPen.Plain);
            }
            for (int k = 0; k < 5; k++)
                pen.Box(new Vector3(-0.14f + k * 0.07f, 0.22f, -0.03f), new Vector3(0.056f, 0.018f, 0.74f), Quaternion.identity, wood * (0.85f + 0.3f * (k % 2)), SnowPen.Wood, 0.35f);
            pen.Bar(new Vector3(-0.21f, 0.215f, 0.33f), new Vector3(0.21f, 0.215f, 0.33f), 0.018f, 0.018f, 8, red, SnowPen.Wood);
            pen.Bar(new Vector3(-0.21f, 0.215f, -0.37f), new Vector3(0.21f, 0.215f, -0.37f), 0.018f, 0.018f, 8, red, SnowPen.Wood);
            pen.Bar(new Vector3(0, 0.075f, 0.62f), new Vector3(0.03f, 0.05f, 0.82f), 0.006f, 0.006f, 5, new Color(0.45f, 0.32f, 0.14f), SnowPen.Plain);
            mesh = pen.Build("Sledge");
        }

        public void Reset(Vector2 at, float heading)
        {
            yaw = heading;
            position = new Vector3(at.x, SnowPlace.Land(at.x, at.y) - Sink, at.y);
        }

        public void Pull(Vector2 hand, float dt)
        {
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var f = new Vector2(forward.x, forward.z);
            var mid = new Vector2(position.x, position.z);
            Vector2 front = mid + f * Half, back = mid - f * Half;
            var to = hand - front;
            float slack = to.magnitude - Rope;
            if (slack <= 0) return;
            front += to.normalized * Mathf.Min(slack, 0.8f * dt);
            f = (front - back).normalized;
            mid = front - f * Half;
            yaw = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg;
            position = new Vector3(mid.x, SnowPlace.Land(mid.x, mid.y) - Sink, mid.y);
        }

        public Matrix4x4 Matrix => Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
    }
}
