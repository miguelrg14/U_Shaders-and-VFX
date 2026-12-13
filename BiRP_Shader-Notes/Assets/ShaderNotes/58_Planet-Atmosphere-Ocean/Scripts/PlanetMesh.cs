using UnityEngine;

/// <summary>
/// Cube-sphere planet: six subdivided faces pushed onto a sphere and displaced with
/// fractal 3D value noise. Heights below the ocean radius become sea floor.
/// Vertex colours follow the height so the surface shader needs no textures.
/// </summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlanetMesh : MonoBehaviour
{
    public float radius = 10f;
    [Range(8, 128)] public int resolution = 96;
    public int seed = 3;
    public float noiseScale = 1.4f;
    [Range(1, 8)] public int octaves = 5;
    public float amplitude = 0.08f;
    [Tooltip("Shifts the noise so part of the surface sits below the ocean")]
    public float heightOffset = -0.01f;
    public Gradient colours = DefaultGradient();

    bool dirty = true;

    void OnEnable() => dirty = true;
    void OnValidate() => dirty = true;

    void Update()
    {
        if (!dirty) return;
        dirty = false;
        GetComponent<MeshFilter>().sharedMesh = Build();
    }

    Mesh Build()
    {
        Vector3[] ups = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        int n = resolution;
        var verts = new Vector3[6 * n * n];
        var cols = new Color[verts.Length];
        var tris = new int[6 * (n - 1) * (n - 1) * 6];
        int t = 0;
        for (int f = 0; f < 6; f++)
        {
            Vector3 up = ups[f];
            Vector3 a = new Vector3(up.y, up.z, up.x);
            Vector3 b = Vector3.Cross(up, a);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int i = f * n * n + y * n + x;
                Vector2 p = new Vector2(x, y) / (n - 1);
                Vector3 dir = (up + (p.x - 0.5f) * 2 * a + (p.y - 0.5f) * 2 * b).normalized;
                float h = Fractal(dir * noiseScale) * amplitude + heightOffset;
                verts[i] = dir * radius * (1 + Mathf.Max(h, -amplitude));
                cols[i] = colours.Evaluate(Mathf.InverseLerp(-amplitude, amplitude, h));
                if (x < n - 1 && y < n - 1)
                {
                    tris[t++] = i; tris[t++] = i + n + 1; tris[t++] = i + n;
                    tris[t++] = i; tris[t++] = i + 1; tris[t++] = i + n + 1;
                }
            }
        }
        var mesh = new Mesh { name = "Planet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = verts;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    float Fractal(Vector3 p)
    {
        float sum = 0, amp = 1, freq = 1, norm = 0;
        Vector3 offset = new Vector3(seed * 17.1f, seed * 31.7f, seed * 7.3f);
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * ValueNoise(p * freq + offset);
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        return sum / norm; // -1..1
    }

    // Trilinear value noise with a smoothstep fade, in -1..1.
    static float ValueNoise(Vector3 p)
    {
        Vector3 i = new Vector3(Mathf.Floor(p.x), Mathf.Floor(p.y), Mathf.Floor(p.z));
        Vector3 f = p - i;
        f = new Vector3(f.x * f.x * (3 - 2 * f.x), f.y * f.y * (3 - 2 * f.y), f.z * f.z * (3 - 2 * f.z));
        float Corner(int x, int y, int z) => Hash(i.x + x, i.y + y, i.z + z);
        float x00 = Mathf.Lerp(Corner(0, 0, 0), Corner(1, 0, 0), f.x);
        float x10 = Mathf.Lerp(Corner(0, 1, 0), Corner(1, 1, 0), f.x);
        float x01 = Mathf.Lerp(Corner(0, 0, 1), Corner(1, 0, 1), f.x);
        float x11 = Mathf.Lerp(Corner(0, 1, 1), Corner(1, 1, 1), f.x);
        return Mathf.Lerp(Mathf.Lerp(x00, x10, f.y), Mathf.Lerp(x01, x11, f.y), f.z) * 2 - 1;
    }

    static float Hash(float x, float y, float z)
    {
        float h = Mathf.Sin(x * 127.1f + y * 311.7f + z * 74.7f) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    static Gradient DefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.55f, 0.50f, 0.38f), 0f),
                new GradientColorKey(new Color(0.85f, 0.78f, 0.55f), 0.48f),
                new GradientColorKey(new Color(0.30f, 0.55f, 0.22f), 0.55f),
                new GradientColorKey(new Color(0.40f, 0.33f, 0.24f), 0.8f),
                new GradientColorKey(new Color(0.95f, 0.95f, 0.97f), 1f)
            },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        return g;
    }
}
