using UnityEngine;

/// <summary>
/// Builds an animated grid surface on the GPU every frame and draws it without a Mesh:
/// the compute shader fills a vertex buffer, Graphics.DrawProcedural draws it by vertex ID.
/// </summary>
public class ProceduralTest : MonoBehaviour
{
	public ComputeShader compute;
	public Shader drawShader;
	[Range(8, 256)] public int resolution = 96;
	public float size = 12f;

	ComputeBuffer vertBuffer;
	Material drawMat;
	int vertexCount;

	void Start()
	{
		drawMat = new Material(drawShader);
		CreateBuffer();
	}

	void CreateBuffer()
	{
		vertBuffer?.Release();
		vertexCount = resolution * resolution * 6;
		// position + normal = 6 floats
		vertBuffer = new ComputeBuffer(vertexCount, sizeof(float) * 6);
		compute.SetBuffer(0, "VertexBuffer", vertBuffer);
		drawMat.SetBuffer("VertexBuffer", vertBuffer);
	}

	void Update()
	{
		if (vertBuffer == null || vertexCount != resolution * resolution * 6)
		{
			CreateBuffer();
		}

		compute.SetInt("resolution", resolution);
		compute.SetFloat("size", size);
		compute.SetFloat("time", Time.time);
		int groups = Mathf.CeilToInt(resolution / 8f);
		compute.Dispatch(0, groups, groups, 1);

		Light sun = RenderSettings.sun;
		drawMat.SetMatrix("_LocalToWorld", transform.localToWorldMatrix);
		drawMat.SetVector("_SunDir", sun != null ? -sun.transform.forward : Vector3.up);
		drawMat.SetFloat("_CellSize", size / resolution);

		// Bounds are only used for culling
		var bounds = new Bounds(transform.position, new Vector3(size, 4f, size));
		Graphics.DrawProcedural(drawMat, bounds, MeshTopology.Triangles, vertexCount);
	}

	void OnDestroy()
	{
		vertBuffer?.Release();
	}
}
