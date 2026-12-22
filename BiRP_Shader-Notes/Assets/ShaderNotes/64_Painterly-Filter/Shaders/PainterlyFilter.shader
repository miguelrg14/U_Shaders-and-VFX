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
            #define RINGS 6

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 edge = EdgeDirection(i.uv);
                float longer = 1 + edge.z * _Stretch;
                float2 along = edge.xy * _Radius * longer, across = float2(-edge.y, edge.x) * _Radius / longer;

                float4 mean[8];
                float3 square[8];
                int k;
                for (k = 0; k < 8; k++) { mean[k] = 0; square[k] = 0; }

                const float zeta = 0.33, eta = 3.9; // width of the sectors, and how they narrow away from the middle
                [loop] for (int y = -RINGS; y <= RINGS; y++)
                    [loop] for (int x = -RINGS; x <= RINGS; x++)
                    {
                        float2 v = float2(x, y) / RINGS;
                        float far = dot(v, v);
                        if (far > 1) continue;
                        float3 c = saturate(PIXEL(i.uv + (along * v.x + across * v.y) * _Texel.xy));

                        // Weight of the point in each sector, by polynomials instead of angles
                        float w[8];
                        float vx = zeta - eta * v.x * v.x, vy = zeta - eta * v.y * v.y, sum = 0;
                        w[0] = max(0, v.y + vx); w[2] = max(0, -v.x + vy); w[4] = max(0, -v.y + vx); w[6] = max(0, v.x + vy);
                        float2 d = 0.70710678 * float2(v.x - v.y, v.x + v.y);
                        vx = zeta - eta * d.x * d.x; vy = zeta - eta * d.y * d.y;
                        w[1] = max(0, d.y + vx); w[3] = max(0, -d.x + vy); w[5] = max(0, -d.y + vx); w[7] = max(0, d.x + vy);
                        for (k = 0; k < 8; k++) { w[k] *= w[k]; sum += w[k]; }
                        float fade = exp(-3.125 * far) / max(sum, 1e-5);
                        for (k = 0; k < 8; k++)
                        {
                            float share = w[k] * fade;
                            mean[k] += float4(c * share, share);
                            square[k] += c * c * share;
                        }
                    }

                float4 result = 0;
                for (k = 0; k < 8; k++)
                {
                    float3 m = mean[k].rgb / max(mean[k].w, 1e-5);
                    float spread = dot(abs(square[k] / max(mean[k].w, 1e-5) - m * m), 1);
                    float w = 1 / (1 + pow(1000 * spread, 0.5 * _Sharpness));
                    result += float4(m * w, w);
                }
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
