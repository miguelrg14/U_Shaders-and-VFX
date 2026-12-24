// What all the passes of the watercolour share: a noise read from a small texture, and pigment as absorbance
#ifndef WC_COMMON
#define WC_COMMON
#include "UnityCG.cginc"

sampler2D _WcNoise; // 256 x 256: two noises, each with the slice above it
float _WcTime, _WcNight, _WcMono;

float4 _WcRes;    // width, height
float4 _WcPen;    // line weight, wobble, redraw seed, reveal
float4 _WcWater;  // wetness, edge darkening, granulation, progress of the painting (2 = done)
sampler2D _WcShift;

// How far off its shape the brush runs at a place of the page, as a step in uv. Washes, outlines and pen strokes all
// move by this same smooth field, so that a line stays whole and lies on the edge of its wash, with no white between
float2 Shift(float2 uv)
{
    float3 f = tex2Dlod(_WcShift, float4(uv, 0, 0)).rgb;
    return (f.rg - 0.5) * (4.0 + 1.5 * _WcPen.y + 6.0 * f.b * _WcWater.x) * (_WcRes.y / 720.0) / _WcRes.xy;
}

// Two independent value noises in 0..1, one fetch
float2 Noise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float2 uv = i.xy + float2(37, 17) * i.z + f.xy + 0.5;
    float4 t = tex2Dlod(_WcNoise, float4(uv / 256.0, 0, 0));
    return lerp(t.rb, t.ga, f.z);
}

float2 Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return tex2Dlod(_WcNoise, float4((i + f + 0.5) / 256.0, 0, 0)).rb;
}

// How much light a wash takes away. Washes add up, so glazes multiply
float3 Absorb(float3 colour, float density)
{
    float3 a = -log(max(colour, 0.05)) * density;
    // Sumi: one ink, warm black
    if (_WcMono > 0.5) a = dot(a, float3(0.3, 0.45, 0.25)) * float3(0.98, 1.0, 0.96) * 1.12;
    return a;
}
#endif
