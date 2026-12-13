using UnityEngine;

namespace GpuInstancing
{
	public class InstancingExample : MonoBehaviour
	{
		public int numInstances = 100000;
		public Mesh mesh;
		public Shader instanceShader;
		public ComputeShader animateCompute;
		public float maxRadius = 30;
		public float instanceScale = 0.4f;

		Material material;
		ComputeBuffer particleBuffer;
		ComputeBuffer argsBuffer;
		Bounds bounds;


		void Start()
		{
			material = new Material(instanceShader);
			material.enableInstancing = true;
			bounds = new Bounds(transform.position, Vector3.one * maxRadius * 2.5f);

			// Create args buffer
			uint[] args = { mesh.GetIndexCount(0), (uint)numInstances, mesh.GetIndexStart(0), mesh.GetBaseVertex(0), 0 };
			argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
			argsBuffer.SetData(args);

			Particle[] particles = new Particle[numInstances];
			for (int i = 0; i < numInstances; i++)
			{
				Particle p = new Particle();
				p.position = Random.insideUnitSphere * 10;
				p.colour = Vector3.one;
				particles[i] = p;
			}

			particleBuffer = new ComputeBuffer(numInstances, System.Runtime.InteropServices.Marshal.SizeOf<Particle>());
			particleBuffer.SetData(particles);
			material.SetBuffer("Particles", particleBuffer);

			animateCompute.SetBuffer(0, "Particles", particleBuffer);
			animateCompute.SetInt("numParticles", particleBuffer.count);
		}

		void Update()
		{
			animateCompute.SetFloat("deltaTime", Time.deltaTime);
			animateCompute.SetFloat("maxRadius", maxRadius);

			Light sun = RenderSettings.sun;
			material.SetVector("_SunDir", sun != null ? -sun.transform.forward : Vector3.up);
			material.SetFloat("_Scale", instanceScale);
			animateCompute.Dispatch(0, Mathf.CeilToInt(particleBuffer.count / 64f), 1, 1);

			Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, argsBuffer);
		}

		void OnDestroy()
		{
			particleBuffer?.Release();
			argsBuffer?.Release();
		}

		public struct Particle
		{
			public Vector3 position;
			public Vector3 colour;
		}
	}
}