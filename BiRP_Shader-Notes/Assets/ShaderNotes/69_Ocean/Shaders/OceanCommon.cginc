#include "UnityCG.cginc"
#define PI 3.14159265
sampler2D _OceanShift, _OceanSlope;
sampler2D _OceanNoise;
float4 _OceanSun, _OceanSunColor;
float _OceanSide, _OceanView, _OceanFoam;

float3 Decode(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 Shown(float3 c) { c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)); return max(1.055 * pow(c, 0.416666667) - 0.055, 0); }

float3 Sky(float3 d)
{
    float up = saturate(d.y), sun = saturate(dot(d, _OceanSun.xyz));
    float3 c = lerp(float3(0.62, 0.55, 0.5), float3(0.12, 0.25, 0.48), pow(up, 0.42));
    c += float3(1, 0.5, 0.2) * (0.28 * pow(sun, 5) + 0.5 * pow(sun, 60)) * (1 - 0.6 * up);
    // Long clouds, thinner towards the horizon
    float2 p = d.xz / (up + 0.12);
    float cloud = tex2Dlod(_OceanNoise, float4(p * float2(0.05, 0.11) + _Time.y * 0.0012, 0, 0)).r * 0.65 + tex2Dlod(_OceanNoise, float4(p * float2(0.17, 0.31), 0, 0)).r * 0.35;
    cloud = smoothstep(0.48, 0.78, cloud) * smoothstep(0.02, 0.25, up);
    return lerp(c, float3(0.86, 0.72, 0.66) + float3(0.9, 0.4, 0.15) * pow(sun, 4), cloud * 0.7);
}

float3 Shift(float2 xz, float lod) { return tex2Dlod(_OceanShift, float4(xz / _OceanSide, 0, lod)).xyz; }
