// The air of the Earth as Hillaire 2020 gives it: distances in kilometres, height counted from the centre
#ifndef DAY_AIR
#define DAY_AIR

#define GROUND 6360.0
#define TOP 6460.0
#define EYE (GROUND + 0.2)
#define RAYLEIGH float3(0.005802, 0.013558, 0.033100)
#define MIE_SCATTER 0.003996
#define MIE_ABSORB 0.000440
// Red is 0.0029 and not the 0.00065 that is usual: that is ozone at 680 nm alone, and a screen's red takes in all
// round 600 nm, where it absorbs most. With the usual value dusk comes out violet (see the README)
#define OZONE float3(0.0029, 0.0019, 0.000085)
#define MIE_G 0.8
// Tables hold radiance for a light of 1, times this, so that dusk keeps its digits in half floats
#define KEEP 64.0

sampler2D _DayThrough, _DayBounces;

void Air(float h, out float3 rayleigh, out float mie, out float3 lost)
{
    float dr = exp(-h / 8.0), dm = exp(-h / 1.2), dz = max(0.0, 1.0 - abs(h - 25.0) / 15.0);
    rayleigh = RAYLEIGH * dr;
    mie = MIE_SCATTER * dm;
    lost = rayleigh + (MIE_SCATTER + MIE_ABSORB) * dm + OZONE * dz;
}

// Distance to the sphere of radius R from height r along a direction of cosine mu; negative if it misses
float Reach(float r, float mu, float R)
{
    float d = r * r * (mu * mu - 1.0) + R * R;
    if (d < 0.0) return -1.0;
    d = sqrt(d);
    float a = -r * mu - d, b = -r * mu + d;
    return a >= 0.0 ? a : b;
}

bool HitsGround(float r, float mu) { return mu < 0.0 && r * r * (mu * mu - 1.0) + GROUND * GROUND > 0.0; }

// Table of transmittance, as Bruneton lays it out: more texels where the path runs along the horizon
float2 ThroughUV(float r, float mu)
{
    float H = sqrt(TOP * TOP - GROUND * GROUND), rho = sqrt(max(0.0, r * r - GROUND * GROUND));
    float d = max(0.0, -r * mu + sqrt(max(0.0, r * r * (mu * mu - 1.0) + TOP * TOP)));
    float lo = TOP - r, hi = rho + H;
    float2 uv = float2((d - lo) / (hi - lo), rho / H);
    return 0.5 / float2(256, 64) + uv * (1.0 - 1.0 / float2(256, 64));
}

void ThroughFrom(float2 uv, out float r, out float mu)
{
    uv = saturate((uv - 0.5 / float2(256, 64)) / (1.0 - 1.0 / float2(256, 64)));
    float H = sqrt(TOP * TOP - GROUND * GROUND), rho = H * uv.y;
    r = sqrt(rho * rho + GROUND * GROUND);
    float lo = TOP - r, hi = rho + H, d = lo + uv.x * (hi - lo);
    mu = d == 0.0 ? 1.0 : clamp((H * H - rho * rho - d * d) / (2.0 * r * d), -1.0, 1.0);
}

float3 ThroughTable(float r, float mu) { return tex2Dlod(_DayThrough, float4(ThroughUV(r, mu), 0, 0)).rgb; }

// Light that reaches a point from a body at cosine mu: nothing once the ground is in the way, softly
float3 LightAt(float r, float mu)
{
    float horizon = -sqrt(max(0.0, 1.0 - GROUND * GROUND / (r * r)));
    return ThroughTable(r, max(mu, horizon + 0.001)) * smoothstep(-0.0046, 0.0046, mu - horizon);
}

float PhaseRayleigh(float c) { return 3.0 / (16.0 * UNITY_PI) * (1.0 + c * c); }
float PhaseMie(float c)
{
    float g = MIE_G, k = 3.0 / (8.0 * UNITY_PI) * (1.0 - g * g) / (2.0 + g * g);
    return k * (1.0 + c * c) / pow(abs(1.0 + g * g - 2.0 * g * c), 1.5);
}

// Where a direction is in the sky table: azimuth from the light across, height up, both denser where it changes fast
float2 SkyUV(float3 v, float3 light)
{
    float dip = acos(GROUND / EYE);
    float high = asin(clamp(v.y, -1.0, 1.0)) + dip;
    float y = 0.5 + 0.5 * sign(high) * sqrt(abs(high) / (0.5 * UNITY_PI + dip));
    float2 a = v.xz, b = light.xz;
    float c = dot(a, a) > 1e-8 && dot(b, b) > 1e-8 ? clamp(dot(normalize(a), normalize(b)), -1.0, 1.0) : 1.0;
    return float2(sqrt(acos(c) / UNITY_PI), y);
}
#endif
