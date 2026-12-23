// Chooses the colour of each low resolution pixel: step of light, dithering between steps, lamp light and halos, the
// sky with its clouds, and lines one pixel wide from depth and normals
Shader "Hidden/ShaderStudy/PixelCompose"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _G0, _G1, _Colours, _Thresholds;
            float4 _PixLow;        // width, height, view yaw, unit of depth per pixel
            float4 _PixOrigin;     // whole pixels the camera has moved: dithering goes with the world
            float4 _PixSlide;      // the same, counted from the place it rests: the sky goes with it
            float4 _PixHalo[8];    // place in pixels, radius, on
            float4 _Four[4];
            float _PixTime, _PixDusk, _Dither, _DitherSize, _Smooth, _Lines, _FourTones, _ShowLines;

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float4 Table(float column, float material, float mood)
            {
                return tex2Dlod(_Colours, float4((column + 0.5) / 8.0, (mood * 64 + material + 0.5) / 192.0, 0, 0));
            }

            // A value between two steps: near a step it stays flat, half way it is mixed by the threshold
            float Quantise(float s, float threshold, float dither)
            {
                if (dither < 0.5) return floor(s + 0.5);
                float f = frac(s);
                return floor(s) + step(threshold, saturate((f - 0.5) * 2.2 + 0.5));
            }

            float3 Colour(float material, float step_, float mood, float threshold)
            {
                float4 c = Table(clamp(step_, 0, 4), material, mood);
                if (_FourTones < 0.5) return c.rgb;
                float tone = Quantise(c.a * 3, threshold, _Dither);
                return _Four[(int)clamp(tone, 0, 3)].rgb;
            }

            float3 Smooth(float material, float s, float lamp, float mood)
            {
                float3 base = GammaToLinearSpace(Table(6, material, mood).rgb);
                float3 c = base * (0.16 + 0.3 * s);
                if (lamp > 0) c = lerp(c, GammaToLinearSpace(Table(6, material, 2).rgb) * (0.3 + 0.28 * s), saturate(lamp * 1.4));
                return LinearToGammaSpace(c);
            }

            float3 Sky(float2 px, float threshold, float mood)
            {
                px += _PixSlide.xy;
                float y = px.y / _PixLow.y;
                float2 wide = px / _PixLow.y; // in heights of the picture, so that it is the same at any resolution
                wide.x += _PixLow.z * 0.9;
                float s = saturate(y * 1.15 - 0.05) * 4;
                float3 c;
                if (_Smooth > 0.5)
                {
                    float k = floor(min(s, 3.999));
                    c = lerp(Table(k, 0, mood).rgb, Table(k + 1, 0, mood).rgb, s - k);
                }
                else c = Colour(0, Quantise(s, threshold, _Dither), mood, threshold);

                if (_PixDusk > 0.5 && y > 0.55)
                {
                    float2 cell = floor(float2(wide.x, wide.y) * 90);
                    if (Hash(cell) > 0.9965 && frac(_PixTime * 0.4 + Hash(cell + 7)) > 0.12) c = Colour(1, 4, 0, threshold);
                }
                // The sun by day, a thin moon by night
                float2 sun = float2(_PixLow.x / _PixLow.y * 0.8, 0.82);
                float2 d = px / _PixLow.y - sun;
                if (_PixDusk > 0.5)
                {
                    if (length(d) < 0.05 && length(d - float2(0.028, 0.018)) > 0.047) c = Colour(1, 4, 0, threshold);
                }
                else
                {
                    if (length(d) < 0.062) c = Colour(22, 4, 1, threshold);
                    else if (length(d) < 0.085 && threshold < 0.5) c = Colour(21, 3, 1, threshold);
                }
                // Clouds in two hard tones
                float2 at = wide * float2(2.1, 5.2) + float2(_PixTime * 0.06, 0);
                float shape = Noise(at) * 0.65 + Noise(at * 2.3 + 11) * 0.35 - abs(frac(wide.y * 2.6) - 0.5) * 0.25;
                if (shape > 0.66 && y > 0.2)
                {
                    float2 up = at + float2(-0.15, 0.3);
                    float above = Noise(up) * 0.65 + Noise(up * 2.3 + 11) * 0.35;
                    c = Colour(1, above > 0.66 ? 3 : 2, mood, threshold);
                    if (shape < 0.7 && above < 0.66) c = Colour(1, 4, mood, threshold);
                }
                return c;
            }

            // How much farther a pixel is than its neighbour, over what the slope of each surface would explain.
            // Gives the material of the nearer thing whose outline falls here, or -1
            float Behind(float2 uv)
            {
                float2 texel = 1.0 / _PixLow.xy;
                float m = floor(tex2Dlod(_G0, float4(uv, 0, 0)).r * 255 + 0.5);
                float4 b = tex2Dlod(_G1, float4(uv, 0, 0));
                for (int k = 0; k < 4; k++)
                {
                    float2 o = k == 0 ? float2(1, 0) : k == 1 ? float2(-1, 0) : k == 2 ? float2(0, 1) : float2(0, -1);
                    float4 at = float4(uv + o * texel, 0, 0);
                    float nm = floor(tex2Dlod(_G0, at).r * 255 + 0.5);
                    if (nm < 0.5 || Table(5, nm, 0).b < 0.5) continue;
                    float4 nb = tex2Dlod(_G1, at);
                    float mine = dot(b.xy, o) / max(b.z, 0.25) * _PixLow.w;
                    float theirs = dot(nb.xy, -o) / max(nb.z, 0.25) * _PixLow.w;
                    if (m < 0.5 || (b.w - nb.w > 0.42 && b.w - (nb.w + theirs) > 0.3 && (b.w + mine) - nb.w > 0.3)) return nm;
                }
                return -1;
            }

            // A convex edge of one object: light on one of its two sides only
            float Convex(float2 uv)
            {
                float2 texel = 1.0 / _PixLow.xy;
                float4 a = tex2Dlod(_G0, float4(uv, 0, 0)), b = tex2Dlod(_G1, float4(uv, 0, 0));
                for (int k = 0; k < 4; k++)
                {
                    float2 o = k == 0 ? float2(1, 0) : k == 1 ? float2(-1, 0) : k == 2 ? float2(0, 1) : float2(0, -1);
                    float4 at = float4(uv + o * texel, 0, 0);
                    float4 na = tex2Dlod(_G0, at), nb = tex2Dlod(_G1, at);
                    float mine = dot(b.xy, o) / max(b.z, 0.25) * _PixLow.w;
                    if (na.r > 0.001 && abs(na.a - a.a) < 0.002 && abs(b.w + mine - nb.w) < 0.12 && dot(b.xyz, nb.xyz) < 0.8
                        && dot(nb.xy - b.xy, o) > 0.15 && dot(b.xyz - nb.xyz, float3(-0.35, 0.8, 0.2)) > 0.08) return 1;
                }
                return 0;
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 texel = 1.0 / _PixLow.xy;
                float2 px = floor(i.uv * _PixLow.xy);
                float4 a = tex2Dlod(_G0, float4(i.uv, 0, 0)), b = tex2Dlod(_G1, float4(i.uv, 0, 0));
                float m = floor(a.r * 255 + 0.5), s = a.g * 4, lamp = a.b;
                float threshold = tex2Dlod(_Thresholds, float4((px + _PixOrigin.xy + 0.5) / _DitherSize, 0, 0)).r;
                float mood = _PixDusk > 0.5 ? 1 : 0;
                float line_ = 0;

                // Air halos round the lamps
                float halo = 0;
                if (_PixDusk > 0.5)
                    for (int k = 0; k < 8; k++)
                        if (_PixHalo[k].w > 0.5)
                        {
                            float near = saturate(1 - distance(px + 0.5, _PixHalo[k].xy) / _PixHalo[k].z);
                            halo = max(halo, near);
                        }

                if (_Smooth > 0.5)
                {
                    float3 c = m < 0.5 ? Sky(px, 0.5, mood) : Smooth(m, s, lamp, mood);
                    if (halo > 0) c += float3(1, 0.6, 0.25) * halo * halo * 0.5;
                    return float4(c, 1);
                }

                float edgeMaterial = -1, light = 0;
                if (_Lines > 0.5)
                {
                    edgeMaterial = Behind(i.uv);
                    // A line is one pixel wide: of a solid square of four, one gives way
                    if (edgeMaterial >= 0 && Behind(i.uv + float2(texel.x, 0)) >= 0 && Behind(i.uv + float2(0, texel.y)) >= 0 && Behind(i.uv + texel) >= 0)
                        edgeMaterial = -1;
                    if (edgeMaterial < 0 && m > 0.5 && Table(5, m, 0).g > 0.5) light = Convex(i.uv);
                }

                if (m < 0.5 && edgeMaterial < 0)
                {
                    float3 sky = Sky(px, threshold, mood);
                    if (halo * halo > threshold * 0.9 + 0.08) sky = Colour(24, 2, 2, threshold);
                    return float4(sky, 1);
                }

                float3 colour;
                if (edgeMaterial >= 0)
                {
                    float warm = lamp > 0.45 ? 2 : mood;
                    colour = Colour(edgeMaterial, 0, warm, 0.5);
                    line_ = 1;
                }
                else
                {
                    float dither = _Dither > 0.5 && Table(5, m, 0).r > 0.5 ? 1 : 0;
                    float q = Quantise(s, threshold, dither);
                    if (light > 0.5) { q += 1; line_ = 0.5; }
                    if (_PixDusk > 0.5 && m != 21 && m != 22)
                    {
                        float reach = max(saturate((lamp - 0.12) * 2.3), halo * halo * 1.3 - 0.2);
                        if (reach > (_Dither > 0.5 ? threshold * 0.75 + 0.15 : 0.5)) { mood = 2; q = max(q, 2) + (lamp > 0.62 ? 1 : 0); }
                    }
                    colour = Colour(m, q, mood, threshold);
                }
                if (_ShowLines > 0.5) colour = line_ > 0.75 ? float3(0, 0, 0) : line_ > 0.25 ? float3(1, 0, 0) : float3(1, 1, 1);
                return float4(colour, 1);
            }
            ENDCG
        }
    }
}
