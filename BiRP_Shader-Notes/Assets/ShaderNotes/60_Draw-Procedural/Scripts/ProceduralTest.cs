using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralTest : MonoBehaviour
{

	public ComputeShader compute;
	public Shader drawShader;
	ComputeBuffer vertBuffer;
	Material testMat;

	void Start()
	{
		vertBuffer = new ComputeBuffer(6, sizeof(float) * 3);
		compute.SetBuffer(0, "VertexBuffer", vertBuffer);
		compute.Dispatch(0, 1, 1, 1);

		testMat = new Material(drawShader);
		testMat.SetBuffer("VertexBuffer", vertBuffer);
	}
	
	void Update()
	{
		testMat.SetPass(0);
		Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 100);
		Graphics.DrawProcedural(testMat, bounds, MeshTopology.Triangles, 6, 1, null);
	}

	void OnDestroy()
	{
		vertBuffer?.Release();
	}
}
