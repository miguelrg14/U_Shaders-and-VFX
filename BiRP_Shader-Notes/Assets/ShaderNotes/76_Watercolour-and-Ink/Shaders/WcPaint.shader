// The full screen passes: 0 the paper (once for each size), 1 pigment at half size, 2 blur, 3 outlines in ink,
// 4 the page itself: washes, edges, grain, gaps, ink, the loose border; 5 the field the brush and the pen move by
Shader "Hidden/ShaderStudy/WcPaint"
{
    CGINCLUDE
    #include "WcCommon.cginc"

    sampler2D _WcFrom, _WcPigment, _WcShape, _WcFeel, _WcSoft, _WcWide, _WcInk, _WcPaper, _WcPlain;
    float4 _WcPage;   // mode, split line in pixels, probe, -

    struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    V Vert(appdata_img v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    // When the first wash reaches a pixel: the far things first, each in its own time
    float Arrives(float depth, float noise) { return 0.19 + 0.27 * (1 - saturate((log2(max(depth, 1)) - 3.5) / 4.0)) + (noise - 0.5) * 0.2; }

    // The pigment of the two washes under a point
    float3 Wash(float2 uv)
    {
        float4 p = tex2Dlod(_WcPigment, float4(uv, 0, 0));
        float4 f = tex2Dlod(_WcFeel, float4(uv, 0, 0));
        float density = p.a * 2;
        // The glaze: a second, cooler wash over what is in shade, with a hard edge of its own
        float glaze = smoothstep(0.52, 0.44, f.a);
        float first = 1, second = glaze;
        float progress = _WcWater.w;
        if (progress < 1.5)
        {
            float arrive = Arrives(tex2Dlod(_WcShape, float4(uv, 0, 0)).y, f.r);
            first = saturate((progress - arrive) * 18) * lerp(0.62, 1, smoothstep(arrive + 0.2, arrive + 0.34, progress));
            second = glaze * smoothstep(arrive + 0.26, arrive + 0.32, progress);
        }
        return (Absorb(p.rgb, density) * first + Absorb(float3(0.62, 0.64, 0.8), density * 0.75) * second);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: the paper. r: grain height, g: the light on it, b: how far inside the painted border, a: the seal
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            float Grain(float2 p)
            {
                // Cold pressed paper: round dimples of a few pixels, and fibres
                float h = Noise2(p / 5.2).x * 0.56 + Noise2(p / 2.7 + 31).y * 0.2 + Noise2(p / 12.0 + 77).x * 0.24;
                float2 q = float2(p.x * 0.87 + p.y * 0.5, p.y * 0.87 - p.x * 0.5);
                h += (Noise2(q * float2(0.09, 0.55) + 5).x - 0.5) * 0.16;
                return h;
            }

            float4 Frag(V i) : SV_Target
            {
                float scale = _WcRes.y / 720.0;
                float2 p = i.uv * _WcRes.xy / scale; // pixels of a 720 high page
                float2 size = _WcRes.xy / scale;
                float h = Grain(p);
                float relief = 0.5 + (h - Grain(p + float2(-1.2, 1.2))) * 1.4;

                // The wash ends before the page does, loosely: broad swells, then ragged bristles
                float2 n1 = Noise2(p / 90.0 + 3), n2 = Noise2(p / 27.0 + 11), n3 = Noise2(p / 7.0 + 19);
                float2 edge = min(p - float2(50, 46), size - float2(50, 44) - p);
                float corner = length(max(float2(150, 130) - edge, 0)) - 150;
                corner = max(corner, -min(edge.x, edge.y));
                float inside = -corner + (n1.x - 0.5) * 80 + (n2.y - 0.5) * 34 + (n3.x - 0.5) * 8;
                // Long strokes of a flat brush at the sides
                float streak = Noise2(float2(p.x / 150.0, p.y / 6.0)).y;
                inside += (streak - 0.55) * 52 * smoothstep(90, 10, min(p.x, size.x - p.x));
                float page = saturate(inside / 18.0 + 0.5);

                // The seal: a small red square with its strokes left in the paper
                float2 s = (p - float2(size.x - 64, 122)) / 13.0;
                float box = max(abs(s.x), abs(s.y)) + (n3.y - 0.5) * 0.12;
                float2 c = floor((s + 1) * 3.5);
                float cut = step(abs(frac((s.x + 1) * 3.5) - 0.5), 0.2) * step(0.45, Noise2(float2(c.x * 3.7, c.y * 1.3 + 2)).x);
                cut = max(cut, step(abs(frac((s.y + 1) * 3.5) - 0.5), 0.2) * step(0.45, Noise2(float2(c.y * 5.1 + 9, c.x * 2.9)).y));
                cut *= step(box, 0.74);
                float seal = saturate((1 - box) * 9) * (1 - cut * 0.92);
                return float4(h, relief, page, seal);
            }
            ENDCG
        }

        Pass // 1: the pigment at half size, as absorbance
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            float4 Frag(V i) : SV_Target
            {
                float2 t = 0.5 / _WcRes.xy;
                // A quarter of the absorbance, so that eight bits can hold it
                return float4((Wash(i.uv - t) + Wash(i.uv + t)) * 0.125, 1);
            }
            ENDCG
        }

        Pass // 2: blur along _WcStep, given in pixels of the source
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            float4 _WcStep;
            float4 Frag(V i) : SV_Target
            {
                float2 d = _WcStep.xy;
                float3 c = tex2D(_WcFrom, i.uv).rgb * 0.227;
                c += (tex2D(_WcFrom, i.uv + d * 1.385).rgb + tex2D(_WcFrom, i.uv - d * 1.385).rgb) * 0.316;
                c += (tex2D(_WcFrom, i.uv + d * 3.231).rgb + tex2D(_WcFrom, i.uv - d * 3.231).rgb) * 0.0702;
                return float4(c, 1);
            }
            ENDCG
        }

        Pass // 3: outlines, where the object, the distance or the facing changes
        {
            Blend One One BlendOp Max
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            float Differs(float4 c, float4 s, out float near_)
            {
                bool other = abs(c.x - s.x) > 0.5;
                float jump = abs(c.y - s.y) / min(c.y, s.y);
                float crease = length(c.zw - s.zw);
                near_ = s.y < c.y ? s.x : c.x;
                bool edge = (other && (jump > 0.004 || (c.x < 99.5 && s.x < 99.5) || crease > 0.45)) || jump > 0.05 || (!other && c.x < 99.5 && crease > 0.75);
                return edge ? 1 : 0;
            }

            float4 Frag(V i) : SV_Target
            {
                float scale = _WcRes.y / 720.0;
                float2 px = scale / _WcRes.xy;
                // The pen does not run exactly where the brush did: the unevenness of another part of the same object
                float2 uv = i.uv + Shift(i.uv);
                // Redrawn: the line lands a little elsewhere each picture
                if (_WcPen.z > 0.5) uv += (Noise2(i.uv * _WcRes.xy / scale / 23.0 + _WcPen.z * 17.3) - 0.5) * 2.5 * _WcPen.y * px;
                float4 c = tex2D(_WcShape, uv);
                // Most of the page has no outline near: four looks around at the widest a line can be settle that
                float2 wide = 2.2 * _WcPen.x * scale / _WcRes.xy;
                float unused;
                float any_ = Differs(c, tex2Dlod(_WcShape, float4(uv + wide, 0, 0)), unused) + Differs(c, tex2Dlod(_WcShape, float4(uv - wide, 0, 0)), unused)
                           + Differs(c, tex2Dlod(_WcShape, float4(uv + wide * float2(1, -1), 0, 0)), unused) + Differs(c, tex2Dlod(_WcShape, float4(uv - wide * float2(1, -1), 0, 0)), unused);
                if (any_ < 0.5) return 0;
                float4 feel = tex2D(_WcFeel, uv);
                // The hand presses and lifts slowly: a width that jumped from pixel to pixel would bead the line
                float2 hand = tex2Dlod(_WcShift, float4(i.uv + float2(-61, 37) * px, 0, 0)).rg;
                float press = saturate((hand.x - 0.5) * 2.4 + 0.5);
                float radius = _WcPen.x * scale * (0.3 + 1.1 * press) * lerp(1.35, 0.85, saturate(feel.a * 2 - 0.6));
                float ink = 0;
                const float2 around[8] = { float2(1, 0), float2(0.71, 0.71), float2(0, 1), float2(-0.71, 0.71), float2(-1, 0), float2(-0.71, -0.71), float2(0, -1), float2(0.71, -0.71) };
                // Two looks in each pixel, so that a slanting edge does not come out in steps
                for (int m = 0; m < 2; m++)
                {
                    float2 at = uv + (m == 0 ? 0.3 : -0.3) * float2(1, -0.6) / _WcRes.xy;
                    float4 mid = tex2Dlod(_WcShape, float4(at, 0, 0));
                    float found = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        // Every other way looks half as far: fully inked there, fainter at the rim
                        float reach = fmod(k, 2.0) < 0.5 ? 1.0 : 0.55;
                        float near_;
                        float a = Differs(mid, tex2Dlod(_WcShape, float4(at + around[k] * radius * reach / _WcRes.xy, 0, 0)), near_);
                        found = max(found, a * (near_ < 99.5 ? 1 : near_ < 199.5 ? 0.5 : 0) * (reach < 0.9 ? 1 : 0.75));
                    }
                    ink += found * 0.5;
                }
                // Broken where light falls, fainter far away
                if (feel.a > 0.66) ink *= smoothstep(0.36, 0.48, hand.y);
                ink *= lerp(1, 0.42, saturate((c.y - 36) / 45));
                if (_WcWater.w < 1.5) ink *= smoothstep(0, 0.02, _WcPen.w * 1.15 - (hand.y * 0.7 + 0.15));
                return float4(0, 0, ink, 0);
            }
            ENDCG
        }

        Pass // 4: the page
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            float4 Frag(V i) : SV_Target
            {
                int mode = (int)_WcPage.x;
                int probe = (int)_WcPage.z;
                float2 frag = i.uv * _WcRes.xy;
                if (mode == 1 || (mode == 2 && frag.x < _WcPage.y))
                {
                    if (mode == 2 && frag.x > _WcPage.y - 2) return 1;
                    return tex2D(_WcPlain, i.uv);
                }
                if (mode == 2 && frag.x < _WcPage.y + 2) return 1;

                float scale = _WcRes.y / 720.0;
                float2 px = scale / _WcRes.xy;
                float4 paper = tex2D(_WcPaper, i.uv);
                // Ink here: the outlines softened over the pixel, and the strokes of the pen
                float3 ink = tex2D(_WcInk, i.uv).rgb;
                float2 r1 = float2(0.5, 0.2) / _WcRes.xy, r2 = float2(-0.2, 0.5) / _WcRes.xy;
                float outline = (tex2D(_WcInk, i.uv + r1).b + tex2D(_WcInk, i.uv - r1).b + tex2D(_WcInk, i.uv + r2).b + tex2D(_WcInk, i.uv - r2).b) * 0.25;
                float drawn = max(ink.r, smoothstep(0.08, 0.72, outline));
                float4 feel = tex2D(_WcFeel, i.uv);
                float progress = _WcWater.w;
                bool settling = mode == 8;

                // Ragged edges: the brush does not follow the shape exactly
                float2 q = i.uv + Shift(i.uv);
                float4 shape = tex2D(_WcShape, q);
                float2 h = float2(0.42, 0.3) / _WcRes.xy;
                float3 a = (Wash(q + h) + Wash(q - h)) * 0.5;
                float3 soft = tex2D(_WcSoft, q).rgb * 4, wide = tex2D(_WcWide, q).rgb * 4;

                float wet = saturate(tex2D(_WcFeel, q).b * _WcWater.x);
                if (mode == 5) wet = 0.92;
                if (progress < 1.5)
                {
                    // Fresh washes are wet and spread; then they dry and their edges darken
                    float arrive = Arrives(shape.y, tex2D(_WcFeel, q).r);
                    wet = max(wet, 1 - smoothstep(arrive + 0.04, arrive + 0.3, progress));
                }
                if (!settling)
                {
                    // Pigment pushed to the edge as the wash dries
                    a += max(a - soft, 0) * 1.5 * _WcWater.y * (1 - wet);
                    // Wet in wet: colours run into each other
                    float3 run = mode == 5 ? tex2D(_WcWide, i.uv + (feel.rg - 0.5) * 34 * px).rgb * 4 : wide;
                    a = lerp(a, run, saturate(wet * 1.15));
                }
                else
                {
                    // Only what the paper does: one even wash wherever there is paint
                    float amount = smoothstep(0.03, 0.16, dot(a, 0.33)) * 0.3 + smoothstep(0.25, 0.4, dot(a, 0.33)) * 0.3 + smoothstep(0.55, 0.75, dot(a, 0.33)) * 0.4;
                    a = amount * float3(0.85, 0.62, 0.38);
                }

                // Small gaps of white between shapes, on the farther side, where the brush was dry
                if (!settling && shape.x < 199.5 && wet < 0.45)
                {
                    float gap = 0;
                    const float2 side[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
                    for (int k = 0; k < 4; k++)
                    {
                        float4 s = tex2D(_WcShape, q + side[k] * 2.1 * px);
                        if (abs(s.x - shape.x) > 0.5 && s.y < shape.y * 0.965) gap = 1;
                    }
                    // Not beside a line: there a sliver of white only looks like a fault
                    float2 n = 2.5 * px;
                    float4 near_ = max(float4(tex2D(_WcInk, i.uv + float2(n.x, 0)).rb, tex2D(_WcInk, i.uv - float2(n.x, 0)).rb),
                                       float4(tex2D(_WcInk, i.uv + float2(0, n.y)).rb, tex2D(_WcInk, i.uv - float2(0, n.y)).rb));
                    gap *= 1 - smoothstep(0.0, 0.3, max(max(near_.x, near_.y), max(drawn, max(near_.z, near_.w))));
                    a *= 1 - gap * smoothstep(0.5, 0.62, tex2D(_WcFeel, i.uv + float2(41, -17) * px).g) * 0.92;
                }

                // Pigment settles in the hollows of the paper
                float grain = paper.r - 0.5;
                // Blue pigments are the heavy ones: they granulate most
                float heavy = 0.7 + 0.6 * saturate((a.r - a.b) * 2);
                a *= max(1 - grain * _WcWater.z * (settling ? 1.7 : 0.85) * heavy / (0.75 + 0.45 * dot(a, 0.33)), 0);
                // Where the brush was nearly dry the paper shows through the edge of the border
                float page = smoothstep(0.36, 0.64, paper.b + grain * 0.5 * smoothstep(1.0, 0.5, paper.b));
                a *= page * (1 + smoothstep(0.82, 0.55, paper.b) * 0.5 * _WcWater.y * (1 - wet * 0.5));

                float inside = smoothstep(0.05, 0.55, paper.b);
                float line_ = drawn * inside * lerp(1, smoothstep(0.28, 0.5, paper.r + drawn * 0.22), 0.3);
                if (mode == 3 || settling) line_ = 0;
                if (mode == 4) a = 0;
                // Graphite catches the tops of the grain; it stays visible where no wash covers it
                float lead = ink.g * smoothstep(0.34, 0.66, paper.r) * (progress < 1.5 ? 1 : 0.55) * saturate(1.15 - dot(a, 0.6));
                if (mode == 3 || settling) lead = 0;
                if (probe == 2) return float4(line_, lead, 0, 1);

                float3 inkColour = _WcMono > 0.5 ? float3(2.1, 2.15, 2.05) : _WcNight > 0.5 ? float3(2.0, 1.9, 1.35) : float3(1.45, 1.6, 1.5);
                float3 total = a + inkColour * line_ + float3(0.62, 0.6, 0.55) * (progress < 1.5 ? 1.5 : 1) * lead;
                float seal = paper.a * (progress < 1.5 ? smoothstep(0.93, 0.97, progress) : 1) * smoothstep(0.3, 0.6, paper.r + 0.15);
                total = lerp(total, float3(0.22, 1.7, 1.9), seal * 0.92);
                // No colour is darker than the pigments allow, however many washes lie on each other
                total = min(total, float3(2.25, 2.35, 2.05));
                if (probe == 1) return float4(total / 4, 1);

                float3 white = float3(0.962, 0.945, 0.902) * (1 + (paper.g - 0.5) * 0.085);
                float2 v = i.uv - 0.5;
                white *= 1 - dot(v, v) * 0.07;
                return float4(white * exp(-total), 1);
            }
            ENDCG
        }

        Pass // 5: the field of Shift. Nine looks around, at a quarter of the size: it crosses from one object to the next
        {    // without a jump
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            float4 Frag(V i) : SV_Target
            {
                float2 step_ = 4.0 * (_WcRes.y / 720.0) / _WcRes.xy;
                float3 sum = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        sum += tex2Dlod(_WcFeel, float4(i.uv + float2(x, y) * step_, 0, 0)).rgb;
                sum /= 9;
                // Averaging calms the unevenness: give some of it back
                return float4(saturate((sum.rg - 0.5) * 1.5 + 0.5), sum.b, 1);
            }
            ENDCG
        }
    }
}
