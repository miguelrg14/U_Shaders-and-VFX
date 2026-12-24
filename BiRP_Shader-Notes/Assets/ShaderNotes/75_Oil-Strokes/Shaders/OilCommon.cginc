// What the plain picture and the strokes share: how things move, what colour a material has in this light, the sky
#ifndef OIL_COMMON
#define OIL_COMMON
#include "UnityCG.cginc"

#define OIL_MATS 28

float4x4 _OilViewProj, _OilShadowMatrix;
float4 _OilEye, _OilRight, _OilUp, _OilForward;
float4 _OilSun, _OilGlowDir, _OilScreen; // screen: width, height, pixels per unit at distance 1, -
float4 _OilLit[OIL_MATS], _OilShade[OIL_MATS];
float4 _OilSkyLow, _OilSkyMid, _OilSkyHigh, _OilGlow, _OilCloudLit, _OilCloudShade, _OilHaze, _OilGround;
float _OilTime, _OilMirror;
float4 _OilSkyTurn; // cosine and sine of how far the dome has turned
sampler2D _OilShadow;

// Water, wheat, walls and clouds: where a point is now
float3 Moved(float3 p, float sway, float bob)
{
    float gust = sin(_OilTime * 1.6 - p.x * 0.34 - p.z * 0.21) * 0.6 + sin(_OilTime * 3.1 - p.x * 0.9 + p.z * 0.6) * 0.25 + 0.55;
    p.x += sway * gust * 0.55;
    p.z += sway * gust * 0.14;
    if (bob > 0.001)
    {
        float a = bob * 40.0;
        p.y += sin(_OilTime * 1.25 + a) * 0.07;
        p.x += sin(_OilTime * 0.5 + a * 1.7) * 0.12 + (p.y - 0.4) * sin(_OilTime * 0.9 + a) * 0.025;
    }
    return p;
}

// The dome of the sky turns very slowly, and its clouds and strokes with it
float3 Turned(float3 p) { return float3(p.x * _OilSkyTurn.x - p.z * _OilSkyTurn.y, p.y, p.x * _OilSkyTurn.y + p.z * _OilSkyTurn.x); }

float Hash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float Noise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash13(i), Hash13(i + float3(1, 0, 0)), f.x), lerp(Hash13(i + float3(0, 1, 0)), Hash13(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash13(i + float3(0, 0, 1)), Hash13(i + float3(1, 0, 1)), f.x), lerp(Hash13(i + float3(0, 1, 1)), Hash13(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// Heaped clouds over a warm horizon. d is the direction on the dome, which turns slowly with them
float3 SkyColour(float3 d)
{
    d = normalize(d);
    float h = saturate(d.y);
    float3 c = lerp(_OilSkyLow.rgb, _OilSkyMid.rgb, smoothstep(0.02, 0.17, h));
    c = lerp(c, _OilSkyHigh.rgb, smoothstep(0.13, 0.48, h));
    float toward = max(0, dot(d, _OilGlowDir.xyz));
    c = lerp(c, _OilGlow.rgb, saturate(pow(toward, 14) * 0.85 + pow(toward, 90) * 0.5) * (1 - h * 0.6));
    float3 q = d * float3(3.2, 6.5, 3.2) + float3(1.7, 0, 4.2);
    float n = Noise3(q) * 0.55 + Noise3(q * 2.3) * 0.28 + Noise3(q * 5.1) * 0.17;
    float above = Noise3(q + float3(0, 0.55, 0)) * 0.55 + Noise3((q + float3(0, 0.55, 0)) * 2.3) * 0.28 + Noise3(q * 5.1 + 2.8) * 0.17;
    float cloud = smoothstep(0.50, 0.62, n) * smoothstep(0.035, 0.13, h);
    // Thinner just above: this is the top of a heap and takes the light. Thicker above: its underside
    float top = saturate((n - above) * 4.5 + 0.5 + pow(toward, 4) * 0.35);
    float3 cc = lerp(_OilCloudShade.rgb, _OilCloudLit.rgb, smoothstep(0.2, 0.8, top));
    cc = lerp(cc, _OilGlow.rgb, pow(toward, 8) * 0.45);
    return lerp(c, cc, cloud);
}

float SunOn(float3 p)
{
    float4 s = mul(_OilShadowMatrix, float4(p, 1));
    float2 uv = s.xy * 0.5 + 0.5;
    if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return 1;
    return tex2Dlod(_OilShadow, float4(uv, 0, 0)).r > s.z - 0.0035 ? 1 : 0;
}

float3 Air(float3 c, float3 p)
{
    float far = 1 - exp(-max(0, distance(p, _OilEye.xyz) - 34) * 0.010);
    float toward = max(0, dot(normalize(p - _OilEye.xyz), _OilGlowDir.xyz));
    return lerp(c, lerp(_OilHaze.rgb, _OilGlow.rgb, pow(toward, 5) * 0.6), far * 0.85);
}

// Warm where the sun reaches, cool where it does not: each material has its two colours and nothing is black
float3 Lit(float material, float3 p, float3 n, float sun)
{
    int m = (int)(material + 0.5);
    float ndl = dot(n, _OilSun.xyz);
    float k = smoothstep(-0.05, 0.75, ndl) * sun;
    float3 c = lerp(_OilShade[m].rgb, _OilLit[m].rgb, k);
    // What faces the sky in shadow takes its blue, what faces down takes the warmth of the ground
    c = lerp(c, c * 0.82 + _OilSkyHigh.rgb * 0.24, saturate(n.y) * (1 - k) * 0.55);
    c = lerp(c, c * 0.9 + _OilGround.rgb * 0.16, saturate(-n.y * 0.8 + 0.2) * (1 - k));
    return c;
}
#endif
