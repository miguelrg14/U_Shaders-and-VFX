Shader "ShaderStudy/PbrSurface"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Metal ("Metal", Range(0, 1)) = 0
        _Rough ("Roughness", Range(0, 1)) = 0.5
        _Checks ("Checks on the floor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "PbrCommon.cginc"

            float4 _Color;
            float _Metal, _Rough, _Checks;
            float _PbrView, _PbrLevels, _PbrRepay;
            samplerCUBE _PbrRoom, _PbrMatt;
            sampler2D _PbrSum;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float3 Filmic(float3 c) // Narkowicz's fit of the ACES curve
            {
                return saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
            }

            float3 Light(float3 n, float3 v, float3 l, float3 colour, float3 matt, float3 f0, float a, float3 repay)
            {
                float nl = saturate(dot(n, l)), nv = max(dot(n, v), 1e-3);
                float3 h = normalize(l + v);
                float3 f = Fresnel(f0, saturate(dot(v, h)));
                float shine = Distribution(saturate(dot(n, h)), a) * Visibility(nl, nv, a);
                return ((1 - f) * matt / PI + f * shine * repay) * colour * nl * PI;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float rough = _Rough, nv = saturate(dot(n, v));
                // The project works in gamma space: light can only be added once colours are decoded
                float3 albedo = GammaToLinearSpace(_Color.rgb);
                if (_Checks > 0)
                {
                    float2 q = i.world.xz * 0.5, w = fwidth(q) * 1.5, t = abs(frac(q) - 0.5) * 2;
                    float2 s = saturate((t - 0.5) / max(w * 2, 1e-4) + 0.5);
                    float check = abs(s.x - s.y);
                    albedo *= lerp(0.55, 1, check);
                    rough = lerp(0.18, 0.5, check);
                }
                bool furnace = _PbrView > 4.5;
                if (furnace) albedo = _Checks > 0 ? 0 : 1;
                float metal = furnace ? 1 : _Metal;
                if (furnace && _Checks > 0) return float4(LinearToGammaSpace((0.5).xxx), 1);

                // A metal has no colour of its own under the shine: all it sends back is reflection, and that is tinted
                float3 f0 = lerp(0.04, albedo, metal), matt = albedo * (1 - metal);
                float a = max(rough * rough, 0.002);
                float2 sum = tex2Dlod(_PbrSum, float4(nv, rough, 0, 0)).xy;
                // One bounce between tiny mirrors is all the formula counts. What is lost is given back (Fdez-Aguera, Turquin)
                float3 repay = 1 + _PbrRepay * f0 * (1 / max(sum.x + sum.y, 1e-3) - 1);

                float3 r = reflect(-v, n);
                float3 room = furnace ? 1 : texCUBElod(_PbrRoom, float4(r, rough * _PbrLevels)).rgb;
                float3 around = furnace ? 1 : texCUBElod(_PbrMatt, float4(n, 0)).rgb;
                float3 part = f0 * sum.x + sum.y;
                float3 shine = room * part * repay, soft = around * matt * (1 - part);
                // Nothing is seen in the room below the floor, and spheres shade each other a little
                float open = _Checks > 0 || furnace ? 1 : lerp(0.55, 1, smoothstep(-1, 0.4, n.y));
                float3 lights = furnace ? 0 : Light(n, v, normalize(float3(-0.6, 0.75, -0.65)), float3(1.5, 1.4, 1.25), matt, f0, a, repay)
                                            + Light(n, v, normalize(float3(0.85, 0.3, 0.1)), float3(0.25, 0.4, 0.65), matt, f0, a, repay);

                float3 c = (shine + soft) * open + lights;
                if (_PbrView > 0.5 && _PbrView < 1.5) c = lights;
                else if (_PbrView > 1.5 && _PbrView < 2.5) c = shine * open;
                else if (_PbrView > 2.5 && _PbrView < 3.5) c = Fresnel(f0, nv);
                else if (_PbrView > 3.5 && _PbrView < 4.5)
                {
                    // What came before: a highlight as wide as asked, as bright however wide, and the same shine for all
                    float3 l = normalize(float3(-0.6, 0.75, -0.65)), h = normalize(l + v);
                    c = albedo * (around * 0.6 + saturate(dot(n, l)) * 1.2) + pow(saturate(dot(n, h)), max(2 / (a * a) - 2, 1)) * 0.8;
                }
                if (furnace) return float4(LinearToGammaSpace(c * 0.5), 1);
                if (_PbrView > 2.5 && _PbrView < 3.5) return float4(LinearToGammaSpace(c), 1);
                return float4(LinearToGammaSpace(Filmic(c * 0.55)), 1);
            }
            ENDCG
        }
    }
}
