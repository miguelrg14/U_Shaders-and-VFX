// Shells of fur over the skin of the fox
Shader "Hidden/ShaderStudy/SnowFur"
{
    SubShader
    {
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Snow.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float3 flow : TEXCOORD1; float3 bone : TEXCOORD2; float3 weight : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 colour : COLOR; float3 rest : TEXCOORD2; float3 along : TEXCOORD3; float shadow : TEXCOORD4; };

            float _Shell;      // 0 at the skin, 1 at the tips

            v2f vert(appdata v)
            {
                v2f o;
                float len = v.colour.a;
                // Hair stands out from the skin and lies over the way it is combed
                float3 wp = v.vertex.xyz + (v.normal * (0.75 - 0.2 * _Shell) + v.flow * (0.85 * _Shell)) * (len * _Shell);
                wp.y -= len * _Shell * _Shell * 0.25;
                float3 n = v.normal;
                Skin(wp, n, v.bone, v.weight);
                o.wp = wp; o.n = n; o.colour = v.colour; o.rest = v.vertex.xyz; o.along = v.normal;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.shadow = ObjectShadowOne(wp, n);
                return o;
            }

            // Hairs live in small cubes of the body at rest, each with a length of its own. A shell shows the hairs that
            // reach it, thinner towards the tip; the coverage of the samples smooths them, so the outline has no steps
            float4 frag(v2f i) : SV_Target
            {
                clip(i.colour.a - 0.0012);
                float3 g = i.rest * 420.0;
                float3 along = normalize(i.along);
                float3 id = floor(g);
                float3 off = frac(g) - 0.5;
                off -= along * dot(off, along);
                float len = 0.45 + 0.55 * Hash21(id.xy + id.z * 17.13);
                float thick = 0.62 * (1.0 - 0.75 * _Shell / len);
                float wide = max(length(fwidth(g)), 0.05);
                float hair = saturate((thick - length(off)) / wide + 0.5) * step(_Shell, len);
                // Far off a hair is smaller than a pixel: what is left is how much of the skin the hairs cover
                // Tufts a centimetre wide, so that the outline is ragged and not a pale band
                float tuft = tex2D(_SnowNoise, float2(i.rest.z * 9.0 + i.rest.x * 4.0, i.rest.y * 11.0 - i.rest.x * 7.0)).a;
                float cover = lerp(hair, saturate((tuft * 1.9 - 0.25 - _Shell) * 3.0), saturate(wide - 0.7));
                cover *= 1.0 - _Shell * _Shell * 0.55;
                // Seen edge on, the outer shells would pile into a rim
                cover *= lerp(1.0, saturate(abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.wp))) * 3.0 + 0.25), _Shell);
                clip(cover - 0.02);

                float3 n = normalize(i.n);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 l = _SunDir.xyz;
                float shadow = i.shadow;
                float tone = tex2D(_SnowNoise, float2(i.rest.z * 3.0, (i.rest.y + i.rest.x) * 13.0)).b;
                float3 base = i.colour.rgb * lerp(0.82, 1.2, _Shell) * (0.9 + 0.12 * Hash21(id.xz + id.y * 5.7) + 0.34 * tone);
                float wrap = saturate((dot(n, l) + 0.55) / 1.55);
                float3 c = base * (SUN * 0.5 * wrap * shadow + Ambient(n) * (0.75 + 0.35 * _Shell) + WindowLight(i.wp, n));
                float rim = pow(1.0 - saturate(dot(n, v)), 2.0) * saturate(dot(-v, l) * 0.6 + 0.6);
                c += SUN * base * rim * _Shell * 0.3 * lerp(0.3, 1.0, shadow);
                return float4(Haze(c, i.wp), cover);
            }
            ENDCG
        }
    }
}
