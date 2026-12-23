// Shells of fur over the skin of the fox
Shader "Hidden/ShaderStudy/SnowFur"
{
    SubShader
    {
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Snow.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float2 fur : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 colour : COLOR; float2 fur : TEXCOORD2; };

            float _Shell;      // 0 at the skin, 1 at the tips

            v2f vert(appdata v)
            {
                v2f o;
                float3 n = UnityObjectToWorldNormal(v.normal);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz + n * (v.colour.a * _Shell);
                wp.y -= v.colour.a * _Shell * _Shell * 0.5;
                o.wp = wp; o.n = n; o.colour = v.colour; o.fur = v.fur;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                return o;
            }

            // Cells of the skin, each with a hair of its own length. A shell shows only the hairs that reach it
            float4 frag(v2f i) : SV_Target
            {
                // Cells longer than wide: they read as hairs lying along the body
                float2 g = i.fur * float2(150.0, 340.0);
                g.x += Hash21(floor(g.yy)) * 7.0;
                float2 id = floor(g);
                float2 off = frac(g) - 0.5;
                float len = 0.3 + 0.7 * Hash21(id);
                clip(len - _Shell - off.y * off.y * 2.0 * _Shell);
                clip(i.colour.a - 0.003);
                float3 n = normalize(i.n);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 l = _SunDir.xyz;
                float shadow = ObjectShadow(i.wp, n);
                float3 base = i.colour.rgb * lerp(0.8, 1.22, _Shell) * (0.55 + 1.15 * tex2D(_SnowNoise, i.fur * float2(5.0, 19.0)).b);
                float wrap = saturate((dot(n, l) + 0.55) / 1.55);
                float3 c = base * (SUN * 0.5 * wrap * shadow + Ambient(n) * (0.75 + 0.35 * _Shell) + WindowLight(i.wp, n));
                float rim = pow(1.0 - saturate(dot(n, v)), 2.0) * saturate(dot(-v, l) * 0.6 + 0.6);
                c += SUN * (base + 0.05) * rim * _Shell * 0.8 * lerp(0.3, 1.0, shadow);
                return float4(Haze(c, i.wp), 1);
            }
            ENDCG
        }
    }
}
