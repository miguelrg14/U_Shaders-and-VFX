Shader "Instanced/InstancedUnlit" {
	Properties {
		_Scale ("Instance Scale", Float) = 0.4
	}
	SubShader {
		Tags { "Queue"="Geometry" }

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 4.5

			#include "UnityCG.cginc"

			struct Particle {
				float3 position;
				float3 colour;
			};

			StructuredBuffer<Particle> Particles;
			float _Scale;
			float3 _SunDir;

			struct v2f
			{
				float4 pos : SV_POSITION;
				float3 colour : TEXCOORD0;
			};

			// No per-instance matrices: the instance position comes from the buffer and the mesh is scaled around it
			v2f vert (appdata_base v, uint instanceID : SV_InstanceID)
			{
				Particle particle = Particles[instanceID];
				float3 worldPos = particle.position + v.vertex.xyz * _Scale;

				v2f o;
				o.pos = UnityWorldToClipPos(worldPos);
				float diffuse = saturate(dot(v.normal, normalize(_SunDir))) * 0.7 + 0.3;
				o.colour = particle.colour * diffuse;
				return o;
			}

			float4 frag (v2f i) : SV_Target
			{
				return float4(i.colour, 1);
			}
			ENDCG
		}
	}
}
