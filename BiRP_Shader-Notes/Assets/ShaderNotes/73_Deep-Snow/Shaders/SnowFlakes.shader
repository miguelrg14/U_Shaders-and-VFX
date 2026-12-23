// Falling snow: every flake is a square that the vertex shader moves. It falls, drifts and comes back in from the
// other side of a box in front of the camera
Shader "Hidden/ShaderStudy/SnowFlakes"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Snow.cginc"

            float4 _Box, _BoxAt;    // size of the box, time; its middle, size of a flake

            struct v2f { float4 pos : SV_POSITION; float2 q : TEXCOORD0; float3 c : TEXCOORD1; float a : TEXCOORD2; };

            v2f vert(appdata_full v)
            {
                v2f o;
                float3 seed = v.vertex.xyz;
                float t = _Box.w, fall = 0.28 + 0.3 * v.texcoord1.x;
                float3 p = seed * _Box.xyz;
                p.y -= t * fall;
                p.x += t * 0.12 + 0.12 * sin(t * (0.7 + v.texcoord1.y) + seed.z * 40.0);
                p.z += 0.10 * cos(t * (0.5 + v.texcoord1.x) + seed.x * 40.0);
                float3 lo = _BoxAt.xyz - _Box.xyz * 0.5;
                p = lo + frac((p - lo) / _Box.xyz) * _Box.xyz;
                float size = _BoxAt.w * (0.5 + v.texcoord1.y);
                float3 view = mul(UNITY_MATRIX_V, float4(p, 1)).xyz;
                float away = -view.z;
                // Never thinner than a pixel: it fades instead. Very near ones are out of focus
                float pixel = away * 2.0 / (UNITY_MATRIX_P._m11 * _ScreenParams.y);
                float wide = max(size, abs(pixel)) + max(0.0, 2.2 - away) * 0.006;
                view.xy += v.texcoord.xy * wide;
                o.pos = mul(UNITY_MATRIX_P, float4(view, 1));
                o.q = v.texcoord.xy;
                o.a = saturate(size * size / (wide * wide) + 0.08) * smoothstep(0.35, 1.2, away) * step(Land(p.xz), p.y);
                float back = pow(saturate(dot(normalize(p - _WorldSpaceCameraPos), _SunDir.xyz)), 4.0);
                o.c = float3(0.55, 0.62, 0.78) + SUN * (0.08 + back * 0.5) + WindowLight(p, float3(0, 0, -1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float a = saturate(1.0 - dot(i.q, i.q));
                return float4(i.c, a * i.a * 0.85);
            }
            ENDCG
        }
    }
}
