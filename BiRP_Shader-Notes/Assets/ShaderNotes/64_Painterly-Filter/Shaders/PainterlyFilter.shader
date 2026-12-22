Shader "Hidden/ShaderStudy/PainterlyFilter"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0

    sampler2D _MainTex, _Tensor;
    float4 _Texel, _Direction;
    float _Radius, _Stretch, _Sharpness, _Canvas;

    #define PIXEL(p) tex2Dlod(_MainTex, float4(p, 0, 0)).rgb

    // Along the edge in xy, and how strongly the surroundings agree on it (0 to 1) in z
    float3 EdgeDirection(float2 uv)
    {
        float3 g = tex2D(_Tensor, uv).xyz; // E, F, G of the structure tensor
        float root = sqrt(max(0, (g.x - g.z) * (g.x - g.z) + 4 * g.y * g.y));
        float big = 0.5 * (g.x + g.z + root), small = 0.5 * (g.x + g.z - root);
        float2 t = float2(big - g.x, -g.y);
        t = dot(t, t) > 1e-12 ? normalize(t) : float2(0, 1);
        return float3(t, big + small > 1e-7 ? (big - small) / (big + small) : 0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: the original filter of 1976: four squares that share the pixel as a corner
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 best = 0;
                float calm = 1e9;
                for (int s = 0; s < 4; s++)
                {
                    float2 way = float2(s % 2, s / 2) * 2 - 1;
                    float3 sum = 0, square = 0;
                    [loop] for (int y = 0; y <= 5; y++)
                        [loop] for (int x = 0; x <= 5; x++)
                        {
                            float3 c = PIXEL(i.uv + way * float2(x, y) / 5 * _Radius * _Texel.xy);
                            sum += c;
                            square += c * c;
                        }
                    sum /= 36;
                    float spread = dot(abs(square / 36 - sum * sum), 1);
                    if (spread < calm) { calm = spread; best = sum; }
                }
                return fixed4(best, 1);
            }
            ENDCG
        }

        // 1: structure tensor from Sobel differences: which way colour changes, in a form that can be averaged
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target
            {
                float2 d = _Texel.xy;
                float3 a = PIXEL(i.uv + d * float2(-1, 1)), b = PIXEL(i.uv + d * float2(0, 1)), c = PIXEL(i.uv + d * float2(1, 1));
                float3 l = PIXEL(i.uv + d * float2(-1, 0)), r = PIXEL(i.uv + d * float2(1, 0));
                float3 e = PIXEL(i.uv + d * float2(-1, -1)), f = PIXEL(i.uv + d * float2(0, -1)), g = PIXEL(i.uv + d * float2(1, -1));
                float3 x = (c + 2 * r + g - a - 2 * l - e) / 4, y = (a + 2 * b + c - e - 2 * f - g) / 4;
                return float4(dot(x, x), dot(x, y), dot(y, y), 1);
            }
            ENDCG
        }

        // 2: blur of the tensor along _Direction
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target
            {
                float4 sum = 0;
                float total = 0;
                [loop] for (int k = -6; k <= 6; k++)
                {
                    float w = exp(-k * k / 14.0);
                    sum += tex2Dlod(_MainTex, float4(i.uv + _Direction.xy * k, 0, 0)) * w;
                    total += w;
                }
                return sum / total;
            }
            ENDCG
        }

        // 3: anisotropic Kuwahara: eight soft sectors of an ellipse laid along the edge, mixed by how calm each one is
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            // 80 samples, or 28 on the web: past some 40, integrated graphics run out of registers and cost jumps a hundredfold
            #if defined(SHADER_API_GLES3)
            #define RINGS 3
            #else
            #define RINGS 5
            #endif

            // How much a point counts in each sector, by polynomials instead of angles: 0, 2, 4, 6 and 1, 3, 5, 7
            float4 Sectors(float2 v)
            {
                const float zeta = 0.33, eta = 3.9; // width of the sectors, and how they narrow away from the middle
                float2 n = zeta - eta * v * v;
                float4 w = max(0, float4(v.y + n.x, -v.x + n.y, -v.y + n.x, v.x + n.y));
                return w * w;
            }

            float4 Calmest(float4 mean, float3 square)
            {
                float3 m = mean.rgb / max(mean.w, 1e-5);
                float spread = dot(abs(square / max(mean.w, 1e-5) - m * m), 1);
                float w = 1 / (1 + pow(1000 * spread, 0.5 * _Sharpness));
                return float4(m * w, w);
            }

            // A colour into four sectors at once. Written out: arrays reached by index are slow on the web
            #define ADD(COLOUR, SHARE, MEAN, SQUARE) \
                MEAN##0 += float4(COLOUR, 1) * SHARE.x; MEAN##1 += float4(COLOUR, 1) * SHARE.y; \
                MEAN##2 += float4(COLOUR, 1) * SHARE.z; MEAN##3 += float4(COLOUR, 1) * SHARE.w; \
                SQUARE##0 += COLOUR * COLOUR * SHARE.x; SQUARE##1 += COLOUR * COLOUR * SHARE.y; \
                SQUARE##2 += COLOUR * COLOUR * SHARE.z; SQUARE##3 += COLOUR * COLOUR * SHARE.w;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 edge = EdgeDirection(i.uv);
                float longer = 1 + edge.z * _Stretch;
                float2 along = edge.xy * _Radius * longer, across = float2(-edge.y, edge.x) * _Radius / longer;

                // The pixel itself counts the same in all eight
                float3 c = saturate(PIXEL(i.uv));
                float4 a0 = float4(c, 1) / 8, a1 = a0, a2 = a0, a3 = a0, b0 = a0, b1 = a0, b2 = a0, b3 = a0;
                float3 p0 = c * c / 8, p1 = p0, p2 = p0, p3 = p0, q0 = p0, q1 = p0, q2 = p0, q3 = p0;

                // Half of the brush: the point opposite counts the same in the opposite sectors, so its weights are free.
                // Unrolled, the weights depend on nothing but the loop, so the compiler works them all out once
                [unroll] for (int y = 0; y <= RINGS; y++)
                    [unroll] for (int x = -RINGS; x <= RINGS; x++)
                    {
                        float2 v = float2(x, y) / RINGS;
                        float far = dot(v, v);
                        if (far <= 1 && (y > 0 || x > 0))
                        {
                            float2 reach = (along * v.x + across * v.y) * _Texel.xy;
                            float4 even = Sectors(v), odd = Sectors(0.70710678 * float2(v.x - v.y, v.x + v.y));
                            float fade = exp(-3.125 * far) / max(dot(even + odd, 1), 1e-5);
                            even *= fade;
                            odd *= fade;
                            c = saturate(PIXEL(i.uv + reach));
                            ADD(c, even, a, p)
                            ADD(c, odd, b, q)
                            c = saturate(PIXEL(i.uv - reach));
                            even = even.zwxy;
                            odd = odd.zwxy;
                            ADD(c, even, a, p)
                            ADD(c, odd, b, q)
                        }
                    }

                float4 result = Calmest(a0, p0) + Calmest(a1, p1) + Calmest(a2, p2) + Calmest(a3, p3)
                              + Calmest(b0, q0) + Calmest(b1, q1) + Calmest(b2, q2) + Calmest(b3, q3);
                return fixed4(result.rgb / max(result.w, 1e-9), 1);
            }
            ENDCG
        }

        // 4: canvas: the weave, and light over the thickness of the paint
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                if (_Canvas <= 0) return c;
                float2 d = _Texel.xy * 1.2;
                float relief = dot(PIXEL(i.uv + d * float2(-1, 1)) - PIXEL(i.uv + d * float2(1, -1)), float3(0.3, 0.59, 0.11));
                float2 p = i.uv * _Texel.zw * 1.6;
                float weave = sin(p.x) * sin(p.y) * 0.5 + sin(p.x * 0.5 + p.y * 0.5) * 0.12;
                c.rgb *= 1 + _Canvas * (relief * 1.4 + weave * 0.09);
                return c;
            }
            ENDCG
        }

        // 5: the direction found at each pixel, as a colour, for looking at it
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 e = EdgeDirection(i.uv);
                float turn = atan2(e.y, e.x) / UNITY_PI; // the same way round both ends of a line
                float3 hue = saturate(abs(frac(turn + float3(0, 0.6667, 0.3333)) * 6 - 3) - 1);
                return fixed4(lerp(0.08, hue, e.z), 1);
            }
            ENDCG
        }
    }
}
