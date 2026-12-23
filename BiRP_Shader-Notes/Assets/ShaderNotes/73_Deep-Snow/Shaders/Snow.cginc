// Shared by the shaders of note 73: the shape of the land, the height field of the snow, sun, sky, window and shadows
#ifndef SNOW_INCLUDED
#define SNOW_INCLUDED
#include "UnityCG.cginc"

sampler2D _SnowState;           // r: surface above fresh snow (m), g: snow on its way, b: packed (m), a: touched
sampler2D _SnowShadow;          // distance along the sun of what is nearest to it
sampler2D _SnowNoise;           // rg: slope of a fine bumpy surface, b and a: noise
float4x4 _SnowShadowAt;
float4 _SnowField;              // half size (m), size (m), one texel in uv, one texel (m)
float4 _SnowFlags;              // light inside, height map, decal, angle of rest
float4 _SunDir, _WindowAt, _WindowOut;
float4 _ShadowSize;
float _SnowFast;                // fewer points for the soft edge of shadows

#define SUN (float3(1.0, 0.52, 0.22) * 3.4)

// The fox is sculpted standing still; its bones take it from there to where it is
float4x4 _FoxBones[23];
float _Skinned;

void Skin(inout float3 p, inout float3 n, float3 bone, float3 weight)
{
    float4x4 m = _FoxBones[(int)(bone.x + 0.5)] * weight.x + _FoxBones[(int)(bone.y + 0.5)] * weight.y + _FoxBones[(int)(bone.z + 0.5)] * weight.z;
    p = mul(m, float4(p, 1)).xyz;
    n = normalize(mul((float3x3)m, n));
}

// The same formula is in SnowPlace.Land, in C#
float Land(float2 p)
{
    float h = 0.035 * sin(0.83 * p.x + 1.3) * sin(0.71 * p.y + 0.4) + 0.028 * sin(0.37 * p.x - 0.53 * p.y + 2.0);
    float2 q = p - float2(0, 1);
    float far = max(0.0, length(q) - 10.0);
    return h + min(far * far * 0.022, 2.2) + min(far, 6.0) * 0.06 * sin(0.45 * p.x) * sin(0.38 * p.y);
}

float2 FieldUV(float2 p) { return (p + _SnowField.x) / _SnowField.y; }

float4 State(float2 p)
{
    float2 uv = FieldUV(p);
    float2 in2 = step(0.0, uv) * step(uv, 1.0);
    return tex2Dlod(_SnowState, float4(uv, 0, 0)) * (in2.x * in2.y);
}

// Height of the snow surface. With a decal the snow stays flat
float Surface(float2 p) { return Land(p) + State(p).r * (1.0 - _SnowFlags.z); }

float3 Sky(float3 d)
{
    float up = saturate(d.y);
    float toward = saturate(dot(normalize(d.xz + 1e-5), normalize(_SunDir.xz)) * 0.5 + 0.5);
    float3 low = lerp(float3(0.42, 0.46, 0.72), float3(1.05, 0.62, 0.40), toward * toward);
    float3 mid = lerp(float3(0.30, 0.44, 0.78), float3(0.66, 0.58, 0.68), toward);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.22, up));
    c = lerp(c, float3(0.09, 0.19, 0.48), smoothstep(0.12, 0.75, up));
    float s = saturate(dot(d, _SunDir.xyz));
    return c + float3(1.0, 0.52, 0.2) * (pow(s, 10.0) * 0.55 + pow(s, 300.0) * 2.5);
}

// Light of the sky and of the lit snow around, for a face turned to n
float3 Ambient(float3 n)
{
    float3 c = lerp(float3(0.34, 0.34, 0.44), float3(0.27, 0.37, 0.58), n.y * 0.5 + 0.5);
    float s = saturate(dot(n.xz, normalize(_SunDir.xz)));
    return c + float3(0.16, 0.07, 0.02) * s * (1.0 - abs(n.y));
}

// The lit window: a warm lamp that only shines outwards
float3 WindowLight(float3 wp, float3 n)
{
    float3 to = _WindowAt.xyz - wp;
    float d2 = dot(to, to);
    float3 l = to * rsqrt(d2);
    float out1 = saturate(dot(-l, _WindowOut.xyz) * 1.6 - 0.1);
    float face = saturate(dot(n, l) * 0.8 + 0.2);
    return float3(1.0, 0.46, 0.12) * (out1 * face * 5.0 / (1.0 + d2 * 1.4));
}

float ObjectShadow(float3 wp, float3 n)
{
    wp += n * 0.02;
    float4 p = mul(_SnowShadowAt, float4(wp, 1));
    float2 uv = p.xy * 0.5 + 0.5;
    if (any(uv < 0.0) || any(uv > 1.0)) return 1.0;
    float mine = -dot(wp, _SunDir.xyz) - 0.03;
    float lit = 0;
    // Nine points (four when fast), each comparing its four texels and mixing the answers: a soft edge without steps
    float2 size = _ShadowSize.xy;
    // A map of half the size has texels twice as big: the points are placed by what they cover
    float spread = 1.7 * size.x / 4096.0;
    int n1 = _SnowFast > 0.5 ? 2 : 3;
    float wide = _SnowFast > 0.5 ? spread * 1.6 : spread;
    [loop] for (int y = 0; y < n1; y++) [loop] for (int x = 0; x < n1; x++)
    {
        float2 q = uv * size + (float2(x, y) - (n1 - 1) * 0.5) * wide - 0.5;
        float2 f = frac(q), c = (floor(q) + 0.5) / size, t = 1.0 / size;
        float4 d = float4(tex2Dlod(_SnowShadow, float4(c, 0, 0)).r, tex2Dlod(_SnowShadow, float4(c + float2(t.x, 0), 0, 0)).r,
                          tex2Dlod(_SnowShadow, float4(c + float2(0, t.y), 0, 0)).r, tex2Dlod(_SnowShadow, float4(c + t, 0, 0)).r);
        float4 s = step(mine, d);
        lit += lerp(lerp(s.x, s.y, f.x), lerp(s.z, s.w, f.x), f.y);
    }
    return lit / (n1 * n1);
}

// One point of the same, for what is soft already: the fur, asked at its vertices
float ObjectShadowOne(float3 wp, float3 n)
{
    wp += n * 0.02;
    float2 uv = mul(_SnowShadowAt, float4(wp, 1)).xy * 0.5 + 0.5;
    if (any(uv < 0.0) || any(uv > 1.0)) return 1.0;
    float mine = -dot(wp, _SunDir.xyz) - 0.03;
    float lit = 0;
    float2 t = 3.0 / 4096.0 * float2(1, 2);
    for (int k = 0; k < 4; k++) lit += step(mine, tex2Dlod(_SnowShadow, float4(uv + float2(k & 1 ? t.x : -t.x, k > 1 ? t.y : -t.y), 0, 0)).r);
    return lit * 0.25;
}

float3 Haze(float3 c, float3 wp)
{
    float3 v = wp - _WorldSpaceCameraPos;
    float d = length(v);
    float3 dir = v / d;
    // Nearer than 11 m there is none
    [branch] if (d > 11.0) c = lerp(c, Sky(normalize(float3(dir.x, 0.04, dir.z))), (1.0 - exp((11.0 - d) * 0.015)) * 0.85);
    return c;
}

float Hash21(float2 p)
{
    float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// Tiny mirrors lying on the snow: each cell of a grid fixed to the world has one, turned by chance
float Glints(float2 p, float3 h, float cell, float seed)
{
    float2 g = p / cell;
    float2 id = floor(g);
    float a = Hash21(id + seed), b = Hash21(id + seed + 17.7), c = Hash21(id + seed + 41.3);
    float3 m = normalize(float3((a - 0.5) * 1.5, 0.75, (b - 0.5) * 1.5));
    float2 at = id + 0.3 + 0.4 * float2(c, a);
    float dot1 = saturate(1.6 - length(g - at) * 4.2);
    return dot1 * smoothstep(0.985, 0.9985, dot(m, h));
}

// Sizes in powers of two, so that a glint stays about a pixel wide and does not flicker far away
float Sparkle(float3 wp, float3 h)
{
    float2 fw = fwidth(wp.xz);
    float level = max(0.0, log2(max(length(fw), 1e-5) * 3.2 / 0.008));
    // When fast, one size of cell instead of two mixed
    if (_SnowFast > 0.5) { float one = floor(level + 0.5); return Glints(wp.xz, h, 0.008 * exp2(one), one); }
    float lo = floor(level), t = level - lo;
    float cell = 0.008 * exp2(lo);
    return lerp(Glints(wp.xz, h, cell, lo), Glints(wp.xz, h, cell * 2.0, lo + 1.0), t);
}

// Snow that needs no height field: on branches, roofs and posts
float3 SnowColour(float3 wp, float3 n, float shadow, float cavity)
{
    float3 v = normalize(_WorldSpaceCameraPos - wp);
    float3 l = _SunDir.xyz;
    float wrap = saturate((dot(n, l) + 0.25) / 1.25);
    float3 c = float3(0.86, 0.88, 0.92) * (SUN * 0.55 * wrap * shadow + Ambient(n) * (1.0 - cavity * 0.4));
    c += float3(0.07, 0.11, 0.19) * (1.0 - shadow * wrap) * _SnowFlags.x * 0.55;
    c += SUN * Sparkle(float3(wp.x + wp.y, wp.y, wp.z + wp.y * 0.7), normalize(l + v)) * shadow * 3.0;
    return c + WindowLight(wp, n) * 0.6;
}
#endif
