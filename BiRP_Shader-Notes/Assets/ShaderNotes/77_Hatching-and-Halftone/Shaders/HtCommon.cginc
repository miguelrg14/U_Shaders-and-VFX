// What the two shaders of the printed looks share: noise from a small texture, the tone curve and the box filter of a line
#ifndef HT_COMMON
#define HT_COMMON
#include "UnityCG.cginc"

sampler2D _HtNoise;      // 256 x 256 random values
float _HtCurve[17];      // correction of the tone for the look being drawn
float _HtTime, _HtSpacing, _HtAngle, _HtContrast;
float4 _HtRes;           // width, height, pixels of the screen per pixel of a 720 high page

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return tex2Dlod(_HtNoise, float4((i + f + 0.5) / 256.0, 0, 0)).r;
}

float Fbm(float2 p) { return Noise(p) * 0.57 + Noise(p * 2.13 + 17.1) * 0.29 + Noise(p * 4.41 + 41.7) * 0.14; }

// The tone to ask of a technique so that it prints the tone wanted
float Corrected(float t)
{
    float x = saturate(t) * 16;
    int i = min(15, (int)x);
    return lerp(_HtCurve[i], _HtCurve[i + 1], x - i);
}

// How much of a pixel a line of half width hw covers when its middle is d pixels away: a box filter, exact for any width
float Box1(float d, float hw) { return saturate(min(hw, d + 0.5) - max(-hw, d - 0.5)); }
#endif
