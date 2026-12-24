// The 3D scene. It writes three things: the ink of the looks that live on the surfaces (hatching, engraving, linocut,
// stipple), the colour and tone for the looks that are screened afterwards, and what the outlines are found from
Shader "Hidden/ShaderStudy/HtScene"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "HtCommon.cginc"

            float4x4 _HtViewProj, _HtView, _HtBoat;
            float4 _HtEye, _HtLight, _HtLamp, _HtBeam, _HtFunnel, _HtBoatAt;
            float _HtLook, _HtRamp, _HtWhere;
            sampler2D _HtPoints, _HtQuantile;

            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 info : TEXCOORD0; float4 extra : TEXCOORD1; };
            struct V
            {
                float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 colour : TEXCOORD2;
                float2 ab : TEXCOORD3; nointerpolation float2 thing : TEXCOORD4; float3 rest : TEXCOORD5;
            };

            // Height of the sea: four trains of waves with sharpened crests. HtWorld.Sea is the same in C#
            float Sea(float2 p)
            {
                const float4 w[4] = { float4(0.93, -0.37, 0.42, 0.62), float4(0.55, -0.83, 0.71, 0.30), float4(0.99, 0.12, 1.27, 0.14), float4(0.20, -0.98, 2.30, 0.06) };
                float h = 0;
                for (int i = 0; i < 4; i++)
                {
                    float phase = dot(w[i].xy, p) * w[i].z - _HtTime * sqrt(9.8 * w[i].z) * 0.55 + i * 1.7 + Noise(p * 0.07 + i * 31) * 3.5;
                    float s = sin(phase) * 0.5 + 0.5;
                    h += w[i].w * (pow(s, 1.7) * 2 - 0.75);
                }
                return h;
            }

            V Vert(Attributes v)
            {
                V o;
                float3 p = v.vertex.xyz, n = v.normal;
                float kind = v.info.w;
                o.ab = v.info.xy;
                o.rest = p;
                if (kind == 7) p = mul(unity_ObjectToWorld, float4(p, 1)).xyz; // the grey card of the checks
                else if (kind == 2) // sea
                {
                    float h = Sea(p.xz), e = 0.25;
                    n = normalize(float3(h - Sea(p.xz + float2(e, 0)), e, h - Sea(p.xz + float2(0, e))));
                    p.y = h;
                    // Lines of the sea run along the waves and bend over them
                    o.ab = float2(p.z + h * 1.9, p.x);
                    o.rest.y = h;
                }
                else if (kind == 3) // the launch
                {
                    p = mul(_HtBoat, float4(p, 1)).xyz;
                    n = mul((float3x3)_HtBoat, n);
                }
                else if (kind == 4) // smoke: puffs that leave the funnel, grow and drift
                {
                    float age = frac(v.extra.w + _HtTime * 0.075);
                    float size = (0.3 + age * 1.15) * saturate((1 - age) * 3) * saturate(age * 12);
                    size *= step(0.32, size); // no crumbs at either end
                    float3 mid = _HtFunnel.xyz + float3(-age * 7 - age * age * 4, sqrt(age) * 4.4 + sin(age * 9 + v.extra.w * 40) * 0.3, age * 3);
                    p = mid + v.extra.xyz * size;
                    o.ab *= 1 + age;
                }
                else if (kind == 6) // gulls
                {
                    float a = _HtTime * 0.22 + v.extra.w * 40;
                    p.x += sin(a) * 1.3; p.y += sin(a * 2) * 0.35 + abs(v.extra.x) * sin(_HtTime * 4.2 + v.extra.w * 30) * 0.55; p.z += cos(a) * 1.3;
                }
                o.world = p;
                o.normal = n;
                o.colour = v.color;
                o.thing = v.info.zw;
                o.pos = mul(_HtViewProj, float4(p, 1));
                return o;
            }

            // ---------------------------------------------------------------- the lines

            // A family of lines where c is constant, spaced 'spacing' pixels on screen at any distance. The period is a power
            // of two in the units of c; between one power and the next every other line thins to nothing and the rest swell,
            // so the share covered is the tone at every distance and nothing pops.
            // taper: length in periods of the strokes cut along b, 0 = unbroken. light: how broken in the light
            // per: how much c changes from one pixel to the next, found by the caller, so that a family with no tone costs nothing
            float Family(float c, float b, float per, float t, float spacing, float wobble, float taper, float broken)
            {
                [branch] if (t < 0.001) return 0;
                per = max(per, 1e-6);
                float level = log2(spacing * per);
                float low = floor(level), f = level - low, period = exp2(low), scale = period / per;
                float x = c / period;
                // A hand does not rule its lines
                float2 where_ = float2(b, c) / period;
                x += wobble * (1 + f) * lerp(Noise(where_ * float2(0.11, 0.37)), Noise(where_ * float2(0.055, 0.185)), f) - wobble * (1 + f) * 0.5;
                float k0 = floor(x), ink = 0;
                for (int j = 0; j < 2; j++)
                {
                    float k = k0 + j;
                    bool odd = frac(k * 0.5) > 0.25;
                    float w = t * (odd ? 1 - f : 1 + f);
                    // A line is known by where it lies, so it keeps its wave and pressure when the level changes
                    float seed = frac(sin(k * period * 12.9898) * 43758.5453);
                    float m[2];
                    for (int o = 0; o < 2; o++)
                    {
                        float along = b / (period * (1 + o)) + seed * 57;
                        if (taper > 0)
                        {
                            float u = frac(along / taper + Noise(float2(along * 0.07, seed * 91)) * 1.8);
                            float s = abs(u * 2 - 1);
                            m[o] = 1.17 * (1 - s * s * s * s * s * s);
                        }
                        else m[o] = 0.86 + 0.28 * Noise(float2(along * 0.21, seed * 173));
                        if (broken > 0)
                        {
                            float gap = Noise(float2(along * 0.16, seed * 119 + 7));
                            m[o] *= lerp(1, smoothstep(0.34, 0.5, gap) * 1.45, broken * saturate(1.6 - t * 4));
                        }
                    }
                    w *= lerp(m[0], m[1], f);
                    if (taper > 0) w = min(w, (0.93 + max(t - 0.75, 0) * 6) * (odd ? 1 - f : 1 + f)); // the cap is in periods of this level
                    ink += Box1(abs(x - k) * scale, min(w, odd ? 1 : 2) * scale * 0.5);
                }
                return saturate(ink);
            }

            // Pen hatching: up to three families, one after another as it gets darker
            float Hatching(float2 ab, float t, float open)
            {
                t = min(t, 0.975);
                float m = -log(1 - t);
                float a = _HtAngle;
                float2 one = float2(cos(a), sin(a)), two = float2(cos(a + 1.22 * open), sin(a + 1.22 * open)), three = float2(cos(a - 0.75 * open), sin(a - 0.75 * open));
                float s = _HtSpacing * _HtRes.z;
                float m1 = min(m, 0.62), m2 = min(m - m1, 0.8), m3 = m - m1 - m2;
                float w1 = 1 - exp(-m1), w2 = 1 - exp(-m2), w3 = 1 - exp(-m3);
                float2 dx = ddx(ab), dy = ddy(ab);
                float c1 = Family(dot(ab, one), dot(ab, float2(-one.y, one.x)), length(float2(dot(dx, one), dot(dy, one))), w1, s, 0.3, 0, 1);
                float c2 = Family(dot(ab, two), dot(ab, float2(-two.y, two.x)), length(float2(dot(dx, two), dot(dy, two))), w2, s * 1.07, 0.3, 0, 1);
                float c3 = Family(dot(ab, three), dot(ab, float2(-three.y, three.x)), length(float2(dot(dx, three), dot(dy, three))), w3, s * 0.93, 0.3, 0, 0);
                return 1 - (1 - c1) * (1 - c2) * (1 - c3);
            }

            // One layer of stipple: round dots on screen, at places fixed to the surface
            float Dots(float2 ab, float2 dx, float2 dy, float det, float cell, float t)
            {
                if (t <= 0.001) return 0;
                float2 q = ab / cell, home = floor(q) - 1;
                float r = tex2Dlod(_HtQuantile, float4((t * 255 + 0.5) / 256.0, 0.75, 0, 0)).r * cell / sqrt(abs(det));
                float nearest = 1e6;
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        float2 at = home + float2(i, j);
                        float2 d = (at + tex2Dlod(_HtPoints, float4((at + 0.5) / 32.0, 0, 0)).rg - q) * cell;
                        float2 px = float2(dy.y * d.x - dy.x * d.y, dx.x * d.y - dx.y * d.x) / det;
                        nearest = min(nearest, dot(px, px));
                    }
                return saturate(r - sqrt(nearest) + 0.5) * saturate(r * 2.5);
            }

            float Stipple(float2 ab, float t)
            {
                float2 dx = ddx(ab), dy = ddy(ab);      // dx = (da/dx, db/dx)
                float det = dx.x * dy.y - dy.x * dx.y;
                det = abs(det) < 1e-12 ? 1e-12 : det;
                float level = log2(_HtSpacing * 0.62 * _HtRes.z * sqrt(abs(det)));
                float low = floor(level), f = smoothstep(0, 1, level - low), cell = exp2(low);
                t = min(t, 0.99);
                // Two independent sets, together covering t
                float a = Dots(ab + cell * 11.37, dx, dy, det, cell, 1 - pow(1 - t, 1 - f));
                float b = Dots(ab + cell * 22.74, dx, dy, det, cell * 2, 1 - pow(1 - t, f));
                return 1 - (1 - a) * (1 - b);
            }

            // ---------------------------------------------------------------- the surfaces

            float Lum(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

            // How much of the lamp's beam lies between the eye and a point
            float2 Beam(float3 world)
            {
                float3 ray = world - _HtEye.xyz;
                float far = length(ray);
                ray /= far;
                float3 w = _HtEye.xyz - _HtLamp.xyz;
                float b = dot(ray, _HtBeam.xyz), d = dot(ray, w), e = dot(_HtBeam.xyz, w);
                float along = max((e - b * d) / max(1 - b * b, 1e-3), 0);
                float depth = clamp(b * along - d, 0, far);
                float gap = length(_HtEye.xyz + ray * depth - _HtLamp.xyz - _HtBeam.xyz * along);
                float width = 0.25 + along * 0.085;
                // and the darker air just beside it, so that it reads on a pale sky
                return float2(smoothstep(width, width * 0.7, gap), smoothstep(width * 2.6, width, gap)) * smoothstep(1.2, 2.6, along) * exp(-along / 70);
            }

            struct Out { float4 ink : SV_Target0; float4 colour : SV_Target1; float4 shape : SV_Target2; };

            Out Frag(V i)
            {
                float kind = i.thing.y, id = i.thing.x;
                float3 n = normalize(i.normal);
                float3 view = normalize(_HtEye.xyz - i.world);
                if (dot(n, view) < 0 && kind != 1 && kind != 2) n = -n;
                float3 albedo = i.colour.rgb;
                float2 ab = i.ab;
                float ndl = dot(n, _HtLight.xyz);
                float light = saturate(ndl * 0.85 + 0.15);
                float lit = (0.34 + 0.86 * light + 0.08 * n.y) * i.colour.a;
                float cel = (ndl > 0.42 ? 1.08 : ndl > -0.05 ? 0.83 : 0.56) * lerp(1, i.colour.a, 0.6);
                float spot = 0, tone;

                if (kind == 1) // sky
                {
                    float3 d = normalize(i.rest);
                    float e = asin(clamp(d.y, -1, 1)), a = atan2(d.x, d.z);
                    float2 q = float2(a * 3.1 + _HtTime * 0.006, e * 9.5);
                    float warp = Fbm(q * 1.3 + 3.1);
                    float cloud = Fbm(q + float2(warp * 0.9, warp * 1.3 - a * 1.2));
                    float heavy = smoothstep(0.46, 0.7, cloud + e * 0.38 - 0.04);
                    float rim = smoothstep(0.36, 0.47, cloud + e * 0.38 - 0.04) * (1 - heavy);
                    tone = lerp(0.18, 0.58, smoothstep(0.02, 0.46, e)) + heavy * 0.27 - rim * 0.2;
                    // The one break in the clouds, low on the left, where the light comes from
                    float2 gap = float2((a + 0.3) * 1.6, (e - 0.1) * 4.6);
                    float open = exp(-dot(gap, gap) * 1.6) * (1 - heavy * 0.75);
                    tone = lerp(tone, 0.015, open);
                    // Shafts of rain under the heaviest cloud
                    float rain = smoothstep(0.5, 0.75, Noise(float2((a - e * 0.55) * 23, 3.5))) * smoothstep(0.02, 0.07, e) * smoothstep(0.32, 0.12, e) * saturate((a - 0.02) * 4);
                    tone += rain * 0.2;
                    ab = float2((e + (warp - 0.5) * 0.09 + heavy * 0.012) * 300, a * 300);
                    albedo = lerp(float3(0.98, 0.83, 0.5), float3(0.42, 0.6, 0.72), smoothstep(0.02, 0.2, e));
                    albedo = lerp(albedo, float3(0.22, 0.25, 0.45), saturate(heavy + smoothstep(0.2, 0.5, e) * 0.7));
                    albedo = lerp(albedo, float3(0.99, 0.93, 0.66), open);
                    albedo = lerp(albedo, float3(0.93, 0.62, 0.52), rim * 0.7);
                    albedo *= 1 - rain * 0.2;
                    spot = saturate(open * 1.6 - 0.25);
                    cel = 1; lit = 1;
                }
                else if (kind == 2) // sea
                {
                    float h = i.rest.y;
                    float toSun = saturate(dot(n, normalize(float3(-0.75, 0.45, -0.3))));
                    float mirror = pow(1 - saturate(dot(n, view)), 3);
                    tone = 0.9 - toSun * 0.5 - mirror * 0.3 - saturate(h) * 0.12;
                    // Foam: crests, the breakers round the rocks and the wake of the launch
                    float2 p = i.world.xz;
                    float churn = Fbm(p * float2(0.9, 1.5) + float2(_HtTime * 0.3, 0));
                    float lace = Noise(p * 3.1 - _HtTime * 0.4);
                    float foam = smoothstep(0.56, 0.72, h * 0.55 + churn * 0.55 - 0.02);
                    float2 rock = (p - float2(9.6, 0.6)) / float2(8.2, 5.2);
                    float shore = length(rock) + (churn - 0.5) * 0.55;
                    foam = max(foam, smoothstep(1.32, 1.08, shore) * smoothstep(0.3, 0.55, lace + (1.15 - shore)));
                    float2 wake = p - _HtBoatAt.xz;
                    float back = -wake.x - 2.5;
                    float side = abs(abs(wake.y) - 0.8 - max(back, 0) * 0.17);
                    foam = max(foam, smoothstep(0.8, 0.2, side + (churn - 0.5) * 1.5) * smoothstep(-6.5, -5, -wake.x + 0) * smoothstep(15, 4, back));
                    float hull = length(wake / float2(5.3, 1.7)) + (churn - 0.5) * 0.5;
                    foam = max(foam, smoothstep(1.2, 0.95, hull));
                    tone = lerp(tone, 0.02 + lace * 0.1, foam);
                    albedo = lerp(lerp(float3(0.07, 0.24, 0.36), float3(0.2, 0.52, 0.52), saturate(toSun * 0.9 + h * 0.4)), float3(0.93, 0.96, 0.92), foam);
                    float far = smoothstep(35, 190, distance(i.world, _HtEye.xyz));
                    tone = lerp(tone, 0.34, far);
                    albedo = lerp(albedo, float3(0.5, 0.63, 0.68), far);
                    cel = 1; lit = 1;
                }
                else
                {
                    tone = 1 - saturate(Lum(albedo) * lit * 1.08);
                    spot = step(albedo.g * 1.55, albedo.r);
                    if (kind == 4) { tone = 0.62 - light * 0.55; cel = ndl > 0.2 ? 1 : 0.72; lit = 0.6 + 0.45 * light; }
                    if (kind == 5) { tone = 0.02; cel = 1; lit = 1; spot = 1; }
                    if (kind == 7) { cel = 1; lit = 1; tone = 1 - Lum(albedo); }
                    // Water keeps the foot of the rocks dark
                    if (kind == 0) { float wet = smoothstep(1.3, 0.2, i.world.y); tone = lerp(tone, 0.9, wet * 0.6); albedo *= 1 - wet * 0.35; }
                }

                float2 rays = kind == 5 ? 0 : Beam(i.world);
                float beam = rays.x;
                if (kind == 1) tone = saturate(tone + max(rays.y - beam * 2, 0) * 0.13);
                tone = lerp(tone, tone * 0.12 + 0.02, beam);
                albedo = lerp(albedo, float3(1, 0.93, 0.66), beam * 0.75);
                spot = max(spot, step(0.5, beam));

                if (_HtRamp >= 0) { tone = _HtRamp; ab = i.world.yx; albedo = 1 - _HtRamp; cel = 1; lit = 1; spot = 0; }
                else
                {
                    // A print from a block is all or nothing: its middle tones are pushed apart
                    tone = saturate((tone - 0.5) * _HtContrast * ((int)_HtLook == 2 ? 1.3 : 1) + 0.5);
                }

                float ink = 0;
                float s = _HtSpacing * _HtRes.z;
                int look = (int)_HtLook;
                float2 turn = float2(cos(_HtAngle), sin(_HtAngle));
                float c1 = dot(ab, turn), c2 = dot(ab, float2(-turn.y, turn.x));
                float per = length(float2(ddx(c1), ddy(c1)));
                if (look == 0) ink = Hatching(ab, Corrected(tone), kind == 2 ? 0.42 : 1);
                else if (look == 1)
                {
                    float t = Corrected(tone);
                    ink = Family(c1, c2, per, t, s * 1.1, 0.06, 0, t < 0.2 ? 0.8 : 0);
                }
                else if (look == 2)
                {
                    float t = Corrected(tone);
                    // Black left standing, white cut away
                    float cut = Family(c1, c2, per, saturate(1 - t), s * 1.6, 0.18, 44, 0);
                    ink = 1 - cut;
                }
                else if (look == 5) ink = Stipple(kind == 2 ? ab * float2(0.33, 1) : ab, Corrected(tone));

                Out o;
                o.ink = float4(ink, spot, 0, 1);
                float3 flat_ = albedo * cel, smooth_ = albedo * lit;
                o.colour = float4(saturate(look == 6 ? smooth_ : flat_), tone);
                float3 nv = mul((float3x3)_HtView, n);
                o.shape = float4(_HtRamp >= 0 ? 0 : id, -mul(_HtView, float4(i.world, 1)).z, nv.x, nv.y);
                if (_HtWhere > 0.5) o.shape = float4(i.world, kind == 1 ? 2 : 1);
                return o;
            }
            ENDCG
        }
    }
}
