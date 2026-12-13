Shader "Unlit/DrawMat"
{
	Properties
	{
		_DeepColor ("Deep Color", Color) = (0.05, 0.2, 0.45, 1)
		_HighColor ("High Color", Color) = (0.3, 0.9, 0.85, 1)
		_LineColor ("Grid Line Color", Color) = (1, 1, 1, 1)
	}
	SubShader
	{
		Tags { "RenderType"="Opaque" }
		Cull Off

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 4.5

			#include "UnityCG.cginc"

			struct Vertex
			{
				float3 position;
				float3 normal;
			};

			StructuredBuffer<Vertex> VertexBuffer;
			// DrawProcedural has no renderer, so the object matrix is passed by hand
			float4x4 _LocalToWorld;
			float3 _SunDir;
			float _CellSize;
			float4 _DeepColor, _HighColor, _LineColor;

			struct v2f
			{
				float4 vertex : SV_POSITION;
				float3 normal : TEXCOORD0;
				float3 localPos : TEXCOORD1;
			};

			// No vertex attributes: everything is fetched from the buffer with SV_VertexID
			v2f vert (uint vertexID : SV_VertexID)
			{
				Vertex v = VertexBuffer[vertexID];
				v2f o;
				float3 worldPos = mul(_LocalToWorld, float4(v.position, 1)).xyz;
				o.vertex = UnityWorldToClipPos(worldPos);
				o.normal = normalize(mul((float3x3)_LocalToWorld, v.normal));
				o.localPos = v.position;
				return o;
			}

			float4 frag (v2f i, bool frontFace : SV_IsFrontFace) : SV_Target
			{
				float3 n = normalize(i.normal) * (frontFace ? 1 : -1);
				float diffuse = saturate(dot(n, normalize(_SunDir)));
				float3 baseCol = lerp(_DeepColor.rgb, _HighColor.rgb, saturate(i.localPos.y + 0.5));
				float3 col = baseCol * (0.25 + 0.75 * diffuse);

				// Grid lines on the cell borders, to show the generated quads
				float2 g = abs(frac(i.localPos.xz / _CellSize + 0.5) - 0.5) / fwidth(i.localPos.xz / _CellSize);
				float gridLine = 1 - saturate(min(g.x, g.y));
				col = lerp(col, _LineColor.rgb, gridLine * 0.25);
				return float4(col, 1);
			}
			ENDCG
		}
	}
}
