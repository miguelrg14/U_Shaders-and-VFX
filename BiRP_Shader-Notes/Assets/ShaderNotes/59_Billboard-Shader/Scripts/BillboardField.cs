using UnityEngine;

/// <summary>
/// Spawns a field of quads using the billboard material, on top of a ground plane,
/// and bobs them up and down so the pivot read in the shader keeps changing.
/// </summary>
public class BillboardField : MonoBehaviour
{
    public Material billboardMaterial;
    public int count = 80;
    public float radius = 9f;
    public Vector2 sizeRange = new Vector2(0.4f, 1.2f);
    public float bobAmplitude = 0.3f;

    Transform[] quads;
    float[] baseHeights;
    float[] phases;

    void Start()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(transform, false);
        ground.transform.localScale = Vector3.one * (radius / 4f);

        var rng = new System.Random(7);
        var block = new MaterialPropertyBlock();
        quads = new Transform[count];
        baseHeights = new float[count];
        phases = new float[count];

        for (int i = 0; i < count; i++)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "Billboard " + i;
            quad.transform.SetParent(transform, false);

            float size = Mathf.Lerp(sizeRange.x, sizeRange.y, (float)rng.NextDouble());
            float angle = (float)rng.NextDouble() * Mathf.PI * 2;
            float dist = Mathf.Sqrt((float)rng.NextDouble()) * radius;
            baseHeights[i] = size * 0.5f + (float)rng.NextDouble() * 1.5f;
            phases[i] = (float)rng.NextDouble() * Mathf.PI * 2;

            quad.transform.localPosition = new Vector3(Mathf.Cos(angle) * dist, baseHeights[i], Mathf.Sin(angle) * dist);
            quad.transform.localScale = Vector3.one * size;

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = billboardMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            block.SetColor("_Color", Color.HSVToRGB((float)rng.NextDouble(), 0.65f, 1f));
            renderer.SetPropertyBlock(block);

            quads[i] = quad.transform;
        }
    }

    void Update()
    {
        for (int i = 0; i < quads.Length; i++)
        {
            Vector3 p = quads[i].localPosition;
            p.y = baseHeights[i] + Mathf.Sin(Time.time * 1.5f + phases[i]) * bobAmplitude;
            quads[i].localPosition = p;
        }
    }
}
