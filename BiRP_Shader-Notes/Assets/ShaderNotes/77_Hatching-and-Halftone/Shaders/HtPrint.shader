// The printing: outlines found in what the scene wrote, the dot screens of the comic, riso and newspaper, and the paper
Shader "Hidden/ShaderStudy/HtPrint"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "HtCommon.cginc"

            sampler2D _HtInk, _HtColour, _HtShape, _HtBlue, _HtQuantile;
            float4 _HtPage;          // left look, right look, split line in pixels (-1: none), probe
            float _HtCurveB[17];     // tone curve of the other side of a split
            float4 _HtPaper, _HtInkA, _HtInkB;
            float _HtSlip;           // misregistration in pixels of a 720 high page

            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(appdata_img v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

            float Curve(float t, bool other)
            {
                float x = saturate(t) * 16;
                int i = min(15, (int)x);
                float left = Corrected(t), right = lerp(_HtCurveB[i], _HtCurveB[i + 1], x - i);
                return other ? right : left;
            }

            float4 Colour(float2 uv) { return tex2Dlod(_HtColour, float4(uv, 0, 0)); }
            float4 Shape(float2 uv) { return tex2Dlod(_HtShape, float4(uv, 0, 0)); }

            // A round dot in each cell of a turned screen, of the radius that covers the tone
            float Screen_(float2 px, float angle, float cell, float t)
            {
                float2 r = float2(cos(angle), sin(angle));
                float2 q = float2(dot(px, r), dot(px, float2(-r.y, r.x))) / cell;
                float d = length(frac(q) - 0.5) * cell;
                float radius = tex2Dlod(_HtQuantile, float4((saturate(t) * 255 + 0.5) / 256.0, 0.25, 0, 0)).r * cell;
                return t > 0.995 ? 1 : saturate(radius - d + 0.5) * saturate(radius * 2.5);
            }

            // Where two things meet: 1 for a firm line, less for a light one
            float Differs(float4 a, float4 b)
            {
                float strength = 0;
                float ia = a.r, ib = b.r;
                bool other = abs(ia - ib) > 0.5;
                float near_ = a.g < b.g ? ia : ib;
                if (other) strength = near_ < 99.5 ? 1 : near_ < 199.5 ? 0.45 : 0;
                else if (ia < 99.5 && (abs(a.g - b.g) > 0.06 * min(a.g, b.g) || distance(a.ba, b.ba) > 0.85)) strength = 0.8;
                // Sea against sky and the like
                if (other && min(ia, ib) < 99.5) strength = 1;
                return strength;
            }

            float Outline(float2 uv, float radius)
            {
                float4 c = Shape(uv);
                float2 px = 1 / _HtRes.xy;
                float2 wide = (radius + 0.7) * px;
                float any_ = Differs(c, Shape(uv + wide)) + Differs(c, Shape(uv - wide)) + Differs(c, Shape(uv + wide * float2(1, -1))) + Differs(c, Shape(uv - wide * float2(1, -1)));
                if (any_ == 0) return 0;
                const float2 around[8] = { float2(1, 0), float2(0.71, 0.71), float2(0, 1), float2(-0.71, 0.71), float2(-1, 0), float2(-0.71, -0.71), float2(0, -1), float2(0.71, -0.71) };
                float ink = 0;
                for (int m = 0; m < 2; m++)
                {
                    float2 at = uv + (m == 0 ? 0.28 : -0.28) * float2(1, -0.6) * px;
                    float4 mid = Shape(at);
                    float found = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        float reach = fmod(k, 2.0) < 0.5 ? 1.0 : 0.55;
                        found = max(found, Differs(mid, Shape(at + around[k] * radius * reach * px)) * (reach < 0.9 ? 1 : 0.75));
                    }
                    ink += found * 0.62;
                }
                return saturate(ink);
            }

            float3 Over(float3 page, float3 ink, float cover) { return page * lerp(1, ink, cover); }

            float4 Frag(V i) : SV_Target
            {
                bool other = _HtPage.z >= 0 && i.uv.x * _HtRes.x >= _HtPage.z;
                int look = (int)(other ? _HtPage.y : _HtPage.x);
                float scale = _HtRes.z;
                float2 px = i.uv * _HtRes.xy;
                float2 slip = _HtSlip * scale / _HtRes.xy;
                float4 ink = tex2Dlod(_HtInk, float4(i.uv, 0, 0));
                float4 colour = Colour(i.uv);
                bool probe = _HtPage.w > 0.5;

                if (look == 6) // before
                {
                    return float4(colour.rgb, 1);
                }

                // Paper: tooth, fibres and a little age towards the edges
                float2 page = px / scale;
                float tooth = Noise(page * 0.7) * 0.6 + Noise(page * 0.23 + 9) * 0.4;
                float fibre = smoothstep(0.62, 0.85, Noise(float2(page.x * 0.09 + Noise(page * 0.02) * 6, page.y * 0.8)));
                float blot = Fbm(page * 0.012);
                float3 paper = _HtPaper.rgb;
                float grainy = look == 8 ? 2.2 : look == 4 ? 1.5 : 1;
                paper *= 1 + grainy * ((tooth - 0.5) * 0.07 - fibre * 0.035 + (blot - 0.5) * 0.05);
                float2 edge = i.uv * 2 - 1;
                paper *= 1 - 0.07 * pow(saturate(dot(edge, edge) * 0.55), 2);

                float3 result = paper;
                float cover = 0;

                if (look == 0 || look == 1 || look == 5) // one black ink on the surfaces
                {
                    float line_ = Outline(i.uv, (look == 0 ? 1.15 : look == 1 ? 0.95 : 0.8) * scale);
                    if (look == 5) line_ *= 0.55;
                    cover = probe ? ink.r : max(ink.r, line_);
                    // Ink sits unevenly in the tooth of the paper
                    float body = probe ? 1 : 0.93 + tooth * 0.1;
                    result = Over(paper, _HtInkA.rgb, saturate(cover * body));
                }
                else if (look == 2) // linocut: black, and a second colour that does not quite fit
                {
                    float2 at = i.uv + slip * float2(1.6, -1.0);
                    float second = tex2Dlod(_HtInk, float4(at, 0, 0)).g;
                    result = Over(paper, _HtInkB.rgb, second * (0.86 + 0.14 * Noise(page * 0.9)));
                    float line_ = Outline(i.uv, 1.5 * scale);
                    cover = ink.r;
                    // A white cut beside the black edges keeps dark shapes apart
                    if (!probe)
                    {
                        float wide = Outline(i.uv + float2(1.9, 1.9) * scale / _HtRes.xy, 1.3 * scale);
                        if (colour.a > 0.62) cover = lerp(cover, 0, wide * (1 - line_) * 0.9);
                        cover = max(cover, line_);
                    }
                    float body = probe ? 1 : 0.9 + 0.1 * smoothstep(0.3, 0.55, Noise(page * 0.55) * 0.7 + tooth * 0.3);
                    result = Over(result, _HtInkA.rgb, cover * body);
                }
                else if (look == 3) // comic: four plates, dots, multiplied
                {
                    float cell = _HtSpacing * 1.15 * scale;
                    // Cyan, magenta, yellow and black, each at its classic angle
                    for (int k = probe ? 3 : 0; k < 4; k++)
                    {
                        float angle = k == 0 ? 0.2618 : k == 1 ? 1.309 : k == 2 ? 0 : 0.7854;
                        float3 plate = k == 0 ? float3(0.05, 0.66, 0.9) : k == 1 ? float3(0.92, 0.1, 0.52) : k == 2 ? float3(1, 0.9, 0.08) : float3(0.09, 0.07, 0.09);
                        float2 off = k == 0 ? float2(-1, 0.35) : k == 1 ? float2(0.8, 0.6) : k == 2 ? float2(0.15, -1) : float2(0, 0);
                        float4 c = Colour(i.uv + off * slip);
                        // Flat, strong colours, as a comic is coloured
                        float grey = dot(c.rgb, float3(0.3, 0.59, 0.11));
                        float3 cmy = 1 - pow(saturate(lerp(grey.xxx, c.rgb, 1.3)), 0.82);
                        float black = saturate((min(cmy.r, min(cmy.g, cmy.b)) - 0.4) * 1.4);
                        float3 coloured = saturate((cmy - black * 0.75) * 1.08 - 0.03);
                        float t = k == 0 ? coloured.r : k == 1 ? coloured.g : k == 2 ? coloured.b : black;
                        if (probe) t = c.a;
                        float d = Screen_(px + off * slip * _HtRes.xy, angle + _HtAngle, cell, Curve(t, other));
                        if (k == 3) cover = d;
                        result = Over(result, plate, d * 0.95);
                    }
                    if (!probe)
                    {
                        float line_ = Outline(i.uv, 2.0 * scale);
                        result = Over(result, float3(0.09, 0.07, 0.09), line_);
                        cover = max(cover, line_);
                    }
                }
                else // riso (4) and newspaper (8): two inks
                {
                    bool news = look == 8;
                    for (int k = 0; k < 2; k++)
                    {
                        float2 at = i.uv + (k == 0 ? float2(0, 0) : float2(1.5, -0.9) * slip);
                        float4 c = Colour(at);
                        float warm = saturate((c.r - c.b) * 1.6);
                        // The dark ink follows the tone, less where the colour is warm; the second takes the warmth
                        float t = k == 0 ? saturate(c.a * 1.08 - warm * 0.4)
                                         : saturate(warm * 0.95 + saturate(c.r - c.g) * 0.5 - 0.04 + saturate(c.a - 0.55) * 0.35);
                        if (news && k == 1) t = saturate((c.r - c.g) * 2.2 - 0.1);
                        if (probe) { t = c.a; if (k == 1) continue; }
                        t = Curve(t, other);
                        float d;
                        float2 where_ = px + (at - i.uv) * _HtRes.xy;
                        if (news) d = Screen_(where_, (k == 0 ? 0.7854 : 0.2618) + _HtAngle, _HtSpacing * 1.2 * scale, t);
                        else
                        {
                            float rank = tex2Dlod(_HtBlue, float4((where_ / (1.35 * scale) + k * 29) / 64.0, 0, 0)).r;
                            d = saturate((t - rank) * 3.2 + 0.5);
                            d = t < 0.004 ? 0 : t > 0.996 ? 1 : d;
                        }
                        float body = probe ? 1 : 0.8 + 0.25 * Noise(where_ / scale * 0.16 + k * 13) + (tooth - 0.5) * 0.15;
                        if (k == 0) cover = d;
                        result = Over(result, k == 0 ? _HtInkA.rgb : _HtInkB.rgb, saturate(d * body));
                    }
                    if (!probe)
                    {
                        float line_ = Outline(i.uv, (news ? 1.2 : 0.9) * scale);
                        result = Over(result, _HtInkA.rgb, line_ * (news ? 1 : 0.8));
                    }
                }

                if (probe) return float4(cover, cover, cover, 1);
                if (_HtPage.z >= 0 && abs(px.x - _HtPage.z) < 1.5 * scale) result = 0.1;
                return float4(result, 1);
            }
            ENDCG
        }
    }
}
