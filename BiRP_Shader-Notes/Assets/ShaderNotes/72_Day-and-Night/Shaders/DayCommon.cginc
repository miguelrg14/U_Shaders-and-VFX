// What every shader of the place asks: the colour of the sky, the two lights, the air between, and the lamps
#ifndef DAY_COMMON
#define DAY_COMMON
#include "DayAir.cginc"
#include "DayEye.cginc"

sampler2D _DaySkySun, _DaySkyMoon, _DayAround;
float3 _DaySunDir, _DayMoonDir;
float4 _DayLights;   // light of the sun, of the moon, many bounces, gradients instead
float4 _DayClock;    // hour, height of the sun in degrees, seconds, part of the moon that is lit
float4 _DayWind;

// The old way: two gradients and a blend by the hour
float Daytime() { return smoothstep(5.0, 8.0, _DayClock.x) * (1.0 - smoothstep(17.0, 20.0, _DayClock.x)); }
float3 GradientSky(float3 v)
{
    float t = sqrt(saturate(v.y));
    float3 day = lerp(float3(0.55, 0.68, 0.85), float3(0.1, 0.25, 0.62), t) * 0.9;
    float3 night = lerp(float3(0.02, 0.03, 0.07), float3(0.003, 0.006, 0.02), t);
    return lerp(night, day, Daytime());
}

// Air glow and the light of the stars: the night is never black
float3 NightGlow(float3 v) { return lerp(float3(0.0011, 0.0019, 0.0040), float3(0.00045, 0.0010, 0.0032), saturate(v.y * 2.0)); }

float3 SkyAt(float3 v)
{
    if (_DayLights.w > 0.5) return GradientSky(v);
    v.y = max(v.y, 0.004);
    float2 a = SkyUV(v, _DaySunDir), b = SkyUV(v, _DayMoonDir);
    float3 sun = tex2Dlod(_DaySkySun, float4((a * float2(191, 107) + 0.5) / float2(192, 108), 0, 0)).rgb;
    float3 moon = tex2Dlod(_DaySkyMoon, float4((b * float2(95, 53) + 0.5) / float2(96, 54), 0, 0)).rgb;
    return (sun * _DayLights.x + moon * _DayLights.y * float3(0.75, 0.88, 1.15)) / KEEP + NightGlow(v);
}

float3 SunLight()
{
    if (_DayLights.w > 0.5) return float3(1.0, 0.95, 0.85) * 8.0 * Daytime();
    return _DayLights.x * LightAt(EYE, _DaySunDir.y);
}
float3 MoonLight()
{
    if (_DayLights.w > 0.5) return float3(0.5, 0.6, 0.9) * 0.02 * (1.0 - Daytime());
    return _DayLights.y * LightAt(EYE, _DayMoonDir.y) * float3(0.8, 0.9, 1.15);
}

// Light from the sky on a face with normal n, from the six values of the table
float3 SkyLight(float3 n)
{
    float3 w = n * n;
    float3 x = tex2Dlod(_DayAround, float4((n.x > 0.0 ? 0.5 : 1.5) / 6.0, 0.5, 0, 0)).rgb;
    float3 y = tex2Dlod(_DayAround, float4((n.y > 0.0 ? 2.5 : 3.5) / 6.0, 0.5, 0, 0)).rgb;
    float3 z = tex2Dlod(_DayAround, float4((n.z > 0.0 ? 4.5 : 5.5) / 6.0, 0.5, 0, 0)).rgb;
    return (x * w.x + y * w.y + z * w.z) / KEEP;
}

// The same air between us and a thing d metres away: it takes its light and gives that of the horizon behind it
float3 Haze(float3 colour, float3 v, float d)
{
    float k = d * 0.00075;
    float f = 1.0 - exp(-k * sqrt(k) - d * 0.00012);
    float3 behind = SkyAt(normalize(float3(v.x, max(v.y, 0.0) * 0.5 + 0.012, v.z)));
    return lerp(colour, behind, saturate(f));
}

#define LAMPS 24
float4 _DayLamp[LAMPS], _DayLampColour[LAMPS];
float4 _DayBeacon, _DayBeaconDir;

// What a source must give to reach "level" on the screen. Against the exposure, so that lamps keep their colour
// however dark the night; by day they are left as dim as a lamp looks then
sampler2D _DayEye;
float Glow(float level) { return level / max(DayExposure(exp2(tex2Dlod(_DayEye, float4(0.5, 0.5, 0, 0)).r)), 3.0); }

// The colour of a filament at about 2700 K, linear
#define WARM float3(1.0, 0.36, 0.085)

float3 LampLight(float3 p, float3 n)
{
    float3 sum = 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 d = _DayLamp[i].xyz - p;
        float r2 = dot(d, d);
        if (r2 > 160.0) continue;
        float3 l = d * rsqrt(r2 + 0.01);
        float fade = 1.0 - r2 / 160.0;
        // The hood throws the light down: a pool round the foot and little to the walls
        float pool = 0.12 + 0.88 * smoothstep(0.3, 0.85, l.y);
        sum += _DayLampColour[i].rgb * (_DayLamp[i].w * saturate(dot(n, l) * 0.8 + 0.2) * pool * fade * fade / (r2 * 0.3 + 2.0));
    }
    sum *= Glow(3.6);
    // The beam of the lighthouse sweeping over what it meets
    float3 d = p - _DayBeacon.xyz;
    float r = length(d);
    float along = abs(dot(d / max(r, 0.01), _DayBeaconDir.xyz));
    sum += float3(1.0, 0.86, 0.6) * (_DayBeacon.w * pow(along, 500.0) * saturate(dot(n, -d / r) + 0.15) * 0.18 * saturate(1.0 - r / 110.0) * smoothstep(3.0, 9.0, r));
    return sum;
}

float Rand(float x) { return frac(sin(x * 12.9898) * 43758.547); }

// How lit a window or lamp with this number is: on one by one as it darkens, off late, a few up early
float Burning(float id)
{
    float h = _DayClock.x, night = h < 12.0 ? h + 24.0 : h;
    float dark = smoothstep(0.0, 0.6, lerp(2.0, -7.0, Rand(id * 31.7)) - _DayClock.y);
    float bed = 22.0 + 4.5 * pow(Rand(id * 57.3), 1.5);
    float evening = step(12.0, night) * (1.0 - smoothstep(bed, bed + 0.05, night));
    float wake = 5.3 + 2.2 * Rand(id * 91.1);
    float morning = step(wake, h) * step(h, 12.0) * step(0.65, Rand(id * 13.1));
    float owl = step(0.94, Rand(id * 77.7));
    return dark * saturate(evening + morning + owl) * step(Rand(id * 5.3), 0.8);
}

float Noise2(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float4 h = frac(sin(float4(dot(i, float2(127.1, 311.7)), dot(i + float2(1, 0), float2(127.1, 311.7)), dot(i + float2(0, 1), float2(127.1, 311.7)), dot(i + float2(1, 1), float2(127.1, 311.7)))) * 43758.547);
    return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y);
}

// Sum of octaves, each turned so that their lattices do not line up
float Puffs(float2 p, int octaves)
{
    float n = 0, a = 0.5, all = 0;
    for (int i = 0; i < octaves; i++) { n += a * Noise2(p); all += a; p = mul(float2x2(1.62, 1.18, -1.18, 1.62), p) + 7.7; a *= 0.55; }
    return n / all;
}

// A thin layer of cloud 6 km up. It sees the sun a little longer than the ground, so at dusk it burns from below
float4 Clouds(float3 v)
{
    if (v.y <= 0.0) return 0;
    const float R = 6360.0, H = 6.0;
    float t = sqrt(R * R * v.y * v.y + 2.0 * R * H + H * H) - R * v.y;
    float2 p = v.xz * t * 0.11 + _DayWind.xy * 0.13;
    // Where there is cloud at all, then short streaks along the wind, then what tears them
    float patch = smoothstep(0.44, 0.68, Puffs(p * 0.75, 3));
    if (patch <= 0.0) return 0;
    float2 q = mul(float2x2(0.87, 0.5, -0.5, 0.87), p);
    q += float2(Noise2(q * 1.9), Noise2(q * 1.9 + 19.0)) * 0.55;
    float streak = Puffs(q * float2(1.3, 4.2), 4), crumbs = Puffs(p * 9.0, 3);
    float body = streak * 0.72 + crumbs * 0.28;
    float cover = patch * smoothstep(0.42, 0.72, body);
    if (cover <= 0.0) return 0;
    float thick = patch * smoothstep(0.5, 0.78, body);
    float r = GROUND + H;
    float3 c;
    if (_DayLights.w > 0.5)
        c = lerp(float3(0.02, 0.025, 0.04), float3(0.85, 0.86, 0.9), Daytime());
    else
    {
        float cs = dot(v, _DaySunDir), cm = dot(v, _DayMoonDir);
        float3 sun = _DayLights.x * LightAt(r, _DaySunDir.y), moon = _DayLights.y * LightAt(r, _DayMoonDir.y);
        c = sun * (0.11 + 0.14 * pow(saturate(cs * 0.5 + 0.5), 12.0)) * (1.0 - thick * 0.5);
        c += moon * (0.035 + 0.16 * pow(saturate(cm * 0.5 + 0.5), 12.0));
        c += SkyLight(float3(0, 1, 0)) * 0.62;
    }
    float alpha = cover * 0.8 * smoothstep(0.0, 0.12, v.y);
    return float4(c, alpha);
}
#endif
