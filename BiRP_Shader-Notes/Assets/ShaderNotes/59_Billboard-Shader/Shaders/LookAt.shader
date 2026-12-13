Shader "Unlit/LookAt"
{
	Properties
	{
		_Color ("Color", Color) = (1, 0.6, 0.2, 1)
		_RingColor ("Ring Color", Color) = (1, 1, 1, 1)
	}
	SubShader
	{
		// The pivot comes from unity_ObjectToWorld, so batched (pre-transformed) meshes would break it
		Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
		LOD 100

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f
			{
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
			};

			float4 _Color;
			float4 _RingColor;

			v2f vert (appdata v)
			{
				v2f o;
				// Object pivot (translation column) and per-axis scale of the model matrix
				float3 pivotWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
				float2 scale = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));

				// Move the pivot to view space and add the local offset there: the quad is always parallel to the screen
				float4 viewPos = mul(UNITY_MATRIX_V, float4(pivotWS, 1));
				viewPos.xy += v.vertex.xy * scale;

				o.vertex = mul(UNITY_MATRIX_P, viewPos);
				o.uv = v.uv;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				// Procedural disc: shows the quad is facing the camera from every angle
				float2 p = i.uv * 2 - 1;
				float r = length(p);
				clip(1 - r);

				float ring = smoothstep(0.78, 0.82, r);
				float shade = lerp(1.0, 0.55, r * r);
				return lerp(_Color * shade, _RingColor, ring);
			}
			ENDCG
		}
	}
}
