Shader "Hidden/ShaderStudy/AmbientOcclusion"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _Occlusion;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    sampler2D _CameraDepthNormalsTexture;
    float4 _Unproject; // 1/P00, 1/P11, P00, P11
    float4 _Direction;
    float _Radius, _Intensity, _Bias, _OnlyOcclusion;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
        float2 uvDepth : TEXCOORD1; // the depth textures can be upside down next to the picture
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

    // View space with z pointing into the screen
    float3 ViewPosition(float2 uv)
    {
        return float3((uv * 2 - 1) * _Unproject.xy, 1) * EyeDepth(uv);
    }

    // Jimenez's interleaved gradient noise: neighbours differ a lot, so a small blur averages it away
    float GradientNoise(float2 pixel)
    {
        return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: raw occlusion in r, eye depth packed in gba for the blur
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #define SAMPLES 16

            fixed4 frag(v2f i) : SV_Target
            {
                float3 p = ViewPosition(i.uvDepth);
                float far = p.z * _ProjectionParams.w;
                if (far > 0.999) return fixed4(1, EncodeFloatRGBA(0.999).rgb);

                float depth01;
                float3 n;
                DecodeDepthNormal(tex2Dlod(_CameraDepthNormalsTexture, float4(i.uvDepth, 0, 0)), depth01, n);
                n = normalize(float3(n.xy, -n.z));

                float turn = GradientNoise(i.pos.xy) * UNITY_TWO_PI;
                float3 side = normalize(abs(n.y) < 0.9 ? cross(n, float3(0, 1, 0)) : cross(n, float3(1, 0, 0)));
                float3 up = cross(n, side);

                float blocked = 0;
                [loop] for (int k = 0; k < SAMPLES; k++)
                {
                    // Points spread over the hemisphere by the golden angle, more of them near the pixel
                    float t = (k + 0.5) / SAMPLES;
                    float angle = k * 2.39996 + turn, height = 1 - t * 0.92, flat = sqrt(1 - height * height);
                    float3 dir = side * cos(angle) * flat + up * sin(angle) * flat + n * height;
                    float reach = _Radius * lerp(0.08, 1, frac(k * 0.618 + turn * 0.159) * frac(k * 0.618 + turn * 0.159));
                    float3 q = p + n * _Bias + dir * reach;
                    float2 uv = q.xy / q.z * _Unproject.zw * 0.5 + 0.5;
                    float scene = EyeDepth(uv);
                    // Something in front of the point blocks it, unless it is so far in front that it is another object
                    float near = smoothstep(0, 1, _Radius / max(abs(p.z - scene), 1e-4));
                    blocked += step(scene, q.z - 0.002 * p.z) * near;
                }
                float open = pow(saturate(1 - blocked / SAMPLES), _Intensity);
                return fixed4(open, EncodeFloatRGBA(far).rgb);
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

            float Far(float4 c) { return DecodeFloatRGBA(float4(c.gba, 0)); }

            fixed4 frag(v2f i) : SV_Target
            {
                float4 middle = tex2D(_MainTex, i.uv);
                float here = Far(middle), sum = middle.r, total = 1;
                [loop] for (int k = -4; k <= 4; k++)
                {
                    if (k == 0) continue;
                    float4 c = tex2Dlod(_MainTex, float4(i.uv + _Direction.xy * k, 0, 0));
                    float w = exp(-k * k / 10.0) * saturate(1 - abs(Far(c) - here) / (0.01 * here + 1e-4) * 0.5);
                    sum += c.r * w;
                    total += w;
                }
                return fixed4(sum / total, middle.gba);
            }
            ENDCG
        }

        // 2: over the picture
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                fixed open = tex2D(_Occlusion, i.uvDepth).r;
                c.rgb = lerp(c.rgb * open, open.xxx, _OnlyOcclusion);
                return c;
            }
            ENDCG
        }
    }
}
