Shader "Hidden/ShaderStudy/VolumetricLight"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _SunMap, _Shafts;
    float4 _MainTex_TexelSize, _Shafts_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4x4 _EyeToWorld, _WorldToSun;
    float4 _Unproject, _SunMapSize, _SunWay, _SunColor, _Direction;
    float _Jitter, _Density, _Scatter, _Dust, _Only;
    int _Steps;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
        float2 uvDepth : TEXCOORD1;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = o.uvDepth = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) o.uvDepth.y = 1 - o.uvDepth.y;
        #endif
        return o;
    }

    float EyeDepth(float2 uv)
    {
        return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: walk the ray. Light in rgb, depth in a for the blur
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // Drifting dust: value noise, smooth between the points of a grid
            float Noise(float3 p)
            {
                float3 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float4 low = float4(Hash(c), Hash(c + float3(1, 0, 0)), Hash(c + float3(0, 1, 0)), Hash(c + float3(1, 1, 0)));
                float4 high = float4(Hash(c + float3(0, 0, 1)), Hash(c + float3(1, 0, 1)), Hash(c + float3(0, 1, 1)), Hash(c + float3(1, 1, 1)));
                float4 z = lerp(low, high, f.z);
                float2 y = lerp(z.xy, z.zw, f.y);
                return lerp(y.x, y.y, f.x);
            }

            float Lit(float3 world)
            {
                float3 s = mul(_WorldToSun, float4(world, 1)).xyz;
                float2 uv = s.xy / (2 * _SunMapSize.x) + 0.5;
                if (any(uv < 0) || any(uv > 1)) return 1;
                return step(s.z / _SunMapSize.y, tex2Dlod(_SunMap, float4(uv, 0, 0)).r + 0.002);
            }

            float4 frag(v2f i) : SV_Target
            {
                float depth = EyeDepth(i.uvDepth);
                float3 ray = float3((i.uvDepth * 2 - 1) * _Unproject.xy, 1);
                float far = min(depth, _SunMapSize.z);
                float3 from = _EyeToWorld._m03_m13_m23, way = mul((float3x3)_EyeToWorld, ray);
                float len = length(way);

                float start = _Jitter > 0.5 ? frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) : 0.5;
                float each = far / _Steps, sum = 0, left = 1;
                float thin = exp(-_Density * each * len);
                [loop] for (int k = 0; k < 64; k++)
                {
                    if (k >= _Steps) break;
                    float3 p = from + way * each * (k + start);
                    float dusty = 1;
                    if (_Dust > 0)
                    {
                        float3 q = p * 0.9 + _Time.y * float3(0.12, -0.07, 0.05);
                        dusty = lerp(1, (Noise(q) * 0.65 + Noise(q * 2.7) * 0.35) * 2, _Dust);
                    }
                    // What this stretch sends to the eye, dimmed by the air in between
                    sum += Lit(p) * dusty * (1 - thin) * left;
                    left *= thin;
                }
                // Henyey-Greenstein: dust sends most light onwards, so shafts are brighter looking towards the sun
                float g = _Scatter, c = dot(way / len, _SunWay.xyz);
                float phase = (1 - g * g) / (4 * UNITY_PI * pow(1 + g * g + 2 * g * c, 1.5));
                return float4(_SunColor.rgb * sum * phase * UNITY_PI * 2, depth);
            }
            ENDCG
        }

        // 1: blur along _Direction, leaving out pixels at another depth
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            float4 frag(v2f i) : SV_Target
            {
                float4 middle = tex2D(_MainTex, i.uv);
                float3 sum = middle.rgb;
                float total = 1;
                [loop] for (int k = -5; k <= 5; k++)
                {
                    if (k == 0) continue;
                    float4 c = tex2Dlod(_MainTex, float4(i.uv + _Direction.xy * k, 0, 0));
                    float w = exp(-k * k / 14.0) * saturate(1 - abs(c.a - middle.a) / (0.06 * middle.a));
                    sum += c.rgb * w;
                    total += w;
                }
                return float4(sum / total, middle.a);
            }
            ENDCG
        }

        // 2: add to the picture, taking from the four half-size pixels around the one nearest in depth
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            fixed4 frag(v2f i) : SV_Target
            {
                float depth = EyeDepth(i.uvDepth);
                float3 sum = 0;
                float total = 1e-4;
                for (int k = 0; k < 4; k++)
                {
                    float2 at = i.uvDepth + (float2(k % 2, k / 2) - 0.5) * _Shafts_TexelSize.xy;
                    float4 s = tex2Dlod(_Shafts, float4(at, 0, 0));
                    float w = 1 / (0.02 + abs(s.a - depth) / depth);
                    sum += s.rgb * w;
                    total += w;
                }
                fixed4 c = tex2D(_MainTex, i.uv);
                // Screen blend: bright shafts go to white without cutting off
                float3 add = 1 - exp(-sum / total);
                c.rgb = 1 - (1 - saturate(c.rgb * (1 - _Only))) * (1 - add);
                return c;
            }
            ENDCG
        }
    }
}
