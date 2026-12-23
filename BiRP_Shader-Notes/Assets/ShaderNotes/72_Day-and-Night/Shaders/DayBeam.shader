// The light of the lighthouse in damp air: a cone that adds, brightest seen across its middle
Shader "Hidden/ShaderStudy/DayBeam"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _DayBeacon;
            float _DayClip;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float along : TEXCOORD2; };

            v2f vert(float4 v : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.world = mul(unity_ObjectToWorld, v).xyz;
                o.normal = UnityObjectToWorldNormal(n);
                o.along = uv.x;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.world - _WorldSpaceCameraPos);
                float soft = pow(abs(dot(normalize(i.normal), v)), 2.0);
                float fade = (1.0 - i.along) * (1.0 - i.along);
                return float4(float3(1.0, 0.86, 0.6) * (soft * fade * _DayBeacon.w * 0.012), 0);
            }
            ENDCG
        }
    }
}
