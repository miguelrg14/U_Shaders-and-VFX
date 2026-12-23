// The sky at a low sun, with two ranges of mountains far behind
Shader "Hidden/ShaderStudy/SnowSky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Snow.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.d = v.vertex.xyz;
                return o;
            }

            float Ridge(float a, float seed)
            {
                return 0.5 * sin(a * 3.0 + seed) + 0.27 * sin(a * 7.0 + seed * 2.3) + 0.14 * abs(sin(a * 17.0 + seed)) + 0.07 * abs(sin(a * 41.0 + seed * 1.7));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = Sky(d);
                float a = atan2(d.x, d.z), up = d.y;
                // Thin streaks of cloud, lit from below
                float2 q = d.xz / max(d.y + 0.08, 0.05);
                float cloud = tex2D(_SnowNoise, q * float2(0.035, 0.11)).b * tex2D(_SnowNoise, q * float2(0.09, 0.3) + 0.4).a;
                cloud = smoothstep(0.22, 0.5, cloud) * smoothstep(0.02, 0.2, up) * smoothstep(0.7, 0.3, up);
                float toward = saturate(dot(d, _SunDir.xyz));
                c = lerp(c, lerp(float3(0.55, 0.4, 0.55), float3(1.6, 0.75, 0.38), toward), cloud * 0.7);
                for (int k = 0; k < 2; k++)
                {
                    float h = 0.075 - k * 0.025 + Ridge(a, 2.0 + k * 3.7) * (0.06 - k * 0.012);
                    float in1 = saturate((h - up) / max(fwidth(up), 1e-4));
                    float snow = smoothstep(-0.045, 0.0, up - h + Ridge(a * 4.0, 1.0 + k) * 0.02);
                    float lit = saturate(Ridge(a * 2.3 + 0.4, 9.0 + k) * 2.0 + toward * 0.4);
                    float3 rock = lerp(float3(0.13, 0.17, 0.33), float3(0.50, 0.38, 0.46), snow * lit);
                    float3 m = lerp(rock, Sky(normalize(float3(d.x, 0.03, d.z))), k == 0 ? 0.55 : 0.3);
                    c = lerp(c, m, in1);
                }
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
