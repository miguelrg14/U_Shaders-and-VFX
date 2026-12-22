// The pieces of a microfacet surface, and the room it stands in
#ifndef PBR_COMMON
#define PBR_COMMON
#define PI 3.14159265

// How many of the tiny mirrors face half way between the light and the eye (Trowbridge-Reitz, "GGX")
float Distribution(float nh, float a)
{
    float a2 = a * a, d = nh * nh * (a2 - 1) + 1;
    return a2 / (PI * d * d);
}

// How many of them are not hidden by others, from the light and from the eye at once (Smith), over 4 nl nv
float Visibility(float nl, float nv, float a)
{
    float a2 = a * a;
    float v = nl * sqrt(nv * nv * (1 - a2) + a2), l = nv * sqrt(nl * nl * (1 - a2) + a2);
    return 0.5 / max(v + l, 1e-5);
}

// Everything is a mirror at a grazing angle (Schlick)
float3 Fresnel(float3 f0, float c)
{
    float k = 1 - c, k2 = k * k;
    return f0 + (1 - f0) * k2 * k2 * k;
}

float Panel(float3 d, float3 n, float3 right, float2 size, float soft)
{
    float t = dot(d, n);
    float3 p = d / max(t, 1e-3) - n;
    float2 q = abs(float2(dot(p, right), dot(p, cross(n, right)))) - size;
    return t > 0 ? smoothstep(soft, -soft, max(q.x, q.y)) : 0;
}

// A photographer's room worked out from the direction alone: grey walls, a warm floor and three soft lights
float3 Room(float3 d)
{
    float3 c = lerp(float3(0.20, 0.22, 0.27), float3(0.46, 0.5, 0.58), smoothstep(-0.1, 0.9, d.y));
    c = lerp(c, float3(0.17, 0.13, 0.1), smoothstep(0.02, -0.25, d.y));
    c += float3(6.5, 6.0, 5.2) * Panel(d, normalize(float3(-0.75, 0.55, -0.6)), normalize(float3(0.6, 0, -0.75)), float2(0.38, 0.3), 0.03);
    c += float3(1.5, 2.6, 4.2) * Panel(d, normalize(float3(0.95, 0.25, -0.25)), normalize(float3(0.25, 0, 0.95)), float2(0.14, 0.6), 0.03);
    c += float3(3.4, 3.4, 3.4) * Panel(d, float3(0, 1, 0), float3(1, 0, 0), float2(0.7, 0.16), 0.03);
    c += float3(2.4, 1.3, 0.6) * Panel(d, normalize(float3(0.3, 0.1, 1)), normalize(float3(1, 0, -0.3)), float2(0.75, 0.12), 0.03);
    return c;
}

// Points spread evenly over a square (Hammersley)
float2 Spread(uint i, uint n)
{
    uint b = i;
    b = (b << 16u) | (b >> 16u);
    b = ((b & 0x55555555u) << 1u) | ((b & 0xAAAAAAAAu) >> 1u);
    b = ((b & 0x33333333u) << 2u) | ((b & 0xCCCCCCCCu) >> 2u);
    b = ((b & 0x0F0F0F0Fu) << 4u) | ((b & 0xF0F0F0F0u) >> 4u);
    b = ((b & 0x00FF00FFu) << 8u) | ((b & 0xFF00FF00u) >> 8u);
    return float2((i + 0.5) / n, b * 2.3283064365e-10);
}

// A tiny mirror drawn at random, the likeliest more often
float3 Facet(float2 u, float a)
{
    float c = sqrt((1 - u.y) / (1 + (a * a - 1) * u.y)), s = sqrt(1 - c * c), f = 2 * PI * u.x;
    return float3(cos(f) * s, sin(f) * s, c);
}

float3 Around(float3 v, float3 n)
{
    float3 t = normalize(cross(abs(n.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0), n));
    return t * v.x + cross(n, t) * v.y + n * v.z;
}
#endif
