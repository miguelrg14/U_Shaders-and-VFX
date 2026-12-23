// A front of a building and the rooms behind it, asked by a ray. Nothing here needs geometry nor derivatives, so the
// building itself and its reflection on the wet street use the same function.
#ifndef INTERIOR_COMMON
#define INTERIOR_COMMON

#define BUILDINGS 7
#define LAMPS 8
float4 _InPlace[BUILDINGS];  // middle x, middle z, half width, half depth
float4 _InLook[BUILDINGS];   // height, style, seed
float4 _InWall[BUILDINGS];   // colour of the wall
float4 _InLamp[LAMPS];       // street lamps: place, and how bright
float4 _InSun, _InSunColor, _InSkyTop, _InSkyLow;
float _InNight, _InView, _InPixel;

float Hash1(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash1(float3(i, 7)), Hash1(float3(i + float2(1, 0), 7)), f.x), lerp(Hash1(float3(i + float2(0, 1), 7)), Hash1(float3(i + 1, 7)), f.x), f.y);
}
float3 Lin(float3 c) { return c * c * (0.3 + 0.7 * c); }
float3 Shown(float3 c) { c = max(c, 0); c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14); return pow(saturate(c), 1 / 2.2); }

float3 Sky(float3 d)
{
    float3 c = lerp(_InSkyLow.rgb, _InSkyTop.rgb, pow(saturate(d.y * 1.3 + 0.05), 0.6));
    return c + _InSunColor.rgb * (pow(saturate(dot(d, _InSun.xyz)), 40) * 0.12 + pow(saturate(dot(d, _InSun.xyz)), 900) * 3);
}

// Light of the street lamps, which hang low: a pool under each one
float3 StreetLight(float3 p, float3 n)
{
    float3 sum = 0; if (_InNight < 0.01) return 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _InLamp[i].xyz - p; float d2 = dot(to, to);
        sum += _InLamp[i].w * saturate(dot(n, to) / sqrt(d2) * 0.8 + 0.2) / (1.5 + d2);
    }
    return sum * float3(1, 0.62, 0.3) * _InNight * 9;
}

// ───────────────────────────── The room ─────────────────────────────

struct Room { float3 size; float kind; float4 h, g; float3 tint; float on; };

#define THINGS 7

// Each piece of furniture is a box. Which ones there are depends on the kind of room, and where on its numbers
void Thing(Room r, int k, out float3 lo, out float3 hi, out float4 color)
{
    float W = r.size.x, H = r.size.y, D = r.size.z; lo = 0; hi = -1; color = float4(0.5, 0.5, 0.5, 0);
    float3 wood = lerp(float3(0.62, 0.42, 0.25), float3(0.3, 0.18, 0.1), r.g.x), cloth = r.tint, pale = float3(0.86, 0.84, 0.8);
    float s = r.h.w; // from one side to the other
    [branch] if (r.kind < 0.5) // a living room: sofa at the back, a table, shelves and a screen by the side
    {
        float x = lerp(0.5, W - 2.4, s);
        if (k == 0) { lo = float3(x, 0, D - 1.0); hi = lo + float3(1.9, 0.45, 0.9); color.rgb = cloth; }
        if (k == 1) { lo = float3(x, 0.4, D - 0.32); hi = lo + float3(1.9, 0.45, 0.25); color.rgb = cloth; }
        if (k == 2) { lo = float3(x + 0.45, 0, D - 2.0); hi = lo + float3(1, 0.38, 0.5); color.rgb = wood; }
        if (k == 3) { lo = float3(s > 0.5 ? 0.05 : W - 0.4, 0, D - 2.2); hi = lo + float3(0.35, 2.1, 1.5); color = float4(wood, 1); }
        if (k == 4) { lo = float3(s > 0.5 ? 0.05 : W - 0.45, 0, 0.7); hi = lo + float3(0.4, 0.5, 1.3); color.rgb = wood; }
        if (k == 5) { lo = float3(s > 0.5 ? 0.12 : W - 0.2, 0.55, 0.8); hi = lo + float3(0.06, 0.65, 1.1); color = float4(0.2, 0.45, 0.9, 2); }
        if (k == 6) { lo = float3(s > 0.5 ? x - 0.4 : x + 2.0, 1.15, D - 0.6); hi = lo + float3(0.3, 0.3, 0.3); color = float4(1, 0.75, 0.42, 3); }
    }
    else [branch] if (r.kind < 1.5) // a bedroom
    {
        float x = lerp(0.6, W - 2.2, s);
        if (k == 0) { lo = float3(x, 0, D - 2.1); hi = lo + float3(1.5, 0.5, 2.0); color.rgb = cloth; }
        if (k == 1) { lo = float3(x + 0.1, 0.45, D - 0.65); hi = lo + float3(1.3, 0.2, 0.45); color.rgb = pale; }
        if (k == 2) { lo = float3(x - 0.05, 0, D - 0.12); hi = lo + float3(1.6, 1.1, 0.1); color.rgb = wood; }
        if (k == 3) { lo = float3(s > 0.5 ? 0.03 : W - 0.63, 0, D - 2.6); hi = lo + float3(0.6, 2.2, 1.8); color.rgb = lerp(wood, pale, 0.5); }
        if (k == 4) { lo = float3(s > 0.5 ? x - 0.5 : x + 1.6, 0, D - 0.5); hi = lo + float3(0.4, 0.5, 0.4); color.rgb = wood; }
        if (k == 5) { lo = float3(s > 0.5 ? x - 0.42 : x + 1.68, 0.62, D - 0.42); hi = lo + float3(0.24, 0.26, 0.24); color = float4(1, 0.7, 0.38, 3); }
        if (k == 6) { lo = float3(x + 0.35, 1.45, D - 0.05); hi = lo + float3(0.8, 0.6, 0.04); color = float4(r.tint.brg, 4); }
    }
    else [branch] if (r.kind < 2.5) // an office: two desks with their screens
    {
        if (k == 0) { lo = float3(0.35, 0.68, 1.1); hi = lo + float3(1.3, 0.06, 0.7); color.rgb = pale; }
        if (k == 1) { lo = float3(0.7, 0.86, 1.6); hi = lo + float3(0.6, 0.38, 0.05); color = float4(0.45, 0.65, 0.9, 2); }
        if (k == 2) { lo = float3(W - 1.7, 0.68, 2.2); hi = lo + float3(1.3, 0.06, 0.7); color.rgb = pale; }
        if (k == 3) { lo = float3(W - 1.35, 0.86, 2.7); hi = lo + float3(0.6, 0.38, 0.05); color = float4(0.45, 0.65, 0.9, 2); }
        if (k == 4) { lo = float3(0.2, 0, D - 0.45); hi = lo + float3(W * 0.55, 1.9, 0.4); color = float4(pale * 0.7, 1); }
        if (k == 5) { lo = float3(0.8, 0.2, 0.55); hi = lo + float3(0.45, 0.75, 0.45); color.rgb = r.tint * 0.5; }
        if (k == 6) { lo = float3(W - 1.25, 0.2, 1.65); hi = lo + float3(0.45, 0.75, 0.45); color.rgb = r.tint * 0.5; }
    }
    else [branch] if (r.kind < 3.5) // a kitchen
    {
        if (k == 0) { lo = float3(0.1, 0, D - 0.62); hi = float3(W - 0.9, 0.9, D); color.rgb = r.tint; }
        if (k == 1) { lo = float3(0.1, 0.9, D - 0.64); hi = float3(W - 0.9, 0.95, D); color.rgb = 0.35; }
        if (k == 2) { lo = float3(0.1, 1.5, D - 0.36); hi = float3(W - 0.9, 2.2, D); color.rgb = lerp(r.tint, pale, 0.4); }
        if (k == 3) { lo = float3(W - 0.8, 0, D - 0.66); hi = float3(W - 0.12, 1.9, D); color.rgb = float3(0.75, 0.78, 0.8); }
        if (k == 4) { lo = float3(W * 0.5 - 0.6, 0.7, 1.2); hi = lo + float3(1.2, 0.05, 0.8); color.rgb = wood; }
        if (k == 5) { lo = float3(W * 0.5 - 0.06, 0, 1.55); hi = lo + float3(0.12, 0.7, 0.12); color.rgb = wood; }
        if (k == 6) { lo = float3(W * 0.5 - 0.16, 0.75, 1.45); hi = lo + float3(0.3, 0.16, 0.3); color.rgb = float3(0.9, 0.45, 0.15); }
    }
    else // a shop: goods on every wall, a stand in the middle and the counter
    {
        if (k == 0) { lo = float3(0.02, 0, 0.9); hi = float3(0.45, 2.3, D - 0.6); color = float4(wood, 1); }
        if (k == 1) { lo = float3(W - 0.45, 0, 0.9); hi = float3(W - 0.02, 2.3, D - 0.6); color = float4(wood, 1); }
        if (k == 2) { lo = float3(0.7, 0, D - 0.45); hi = float3(W - 0.7, 2.5, D - 0.02); color = float4(wood * 0.8, 1); }
        if (k == 3) { lo = float3(W * 0.5 - 0.7, 0, 1.3); hi = lo + float3(1.4, 0.85, 0.7); color = float4(r.tint, 1); }
        if (k == 4) { lo = float3(W * 0.5 - 0.9, 0, 3.0); hi = lo + float3(1.8, 1.0, 0.5); color.rgb = pale; }
        if (k == 5) { lo = float3(W * 0.5 - 0.5, H - 0.6, 1.2); hi = lo + float3(1.0, 0.06, 0.12); color = float4(1, 0.9, 0.75, 3); }
        if (k == 6) { lo = float3(W * 0.5 - 0.5, H - 0.6, 3.0); hi = lo + float3(1.0, 0.06, 0.12); color = float4(1, 0.9, 0.75, 3); }
    }
}

// Where a ray goes into a box, or a huge number
float Enter(float3 p, float3 inv, float3 lo, float3 hi, out float3 n)
{
    float3 a = (lo - p) * inv, b = (hi - p) * inv, near = min(a, b), far = max(a, b);
    float t = max(max(near.x, near.y), near.z), e = min(min(far.x, far.y), far.z);
    n = near.x >= t ? float3(1, 0, 0) : near.y >= t ? float3(0, 1, 0) : float3(0, 0, 1); n *= -sign(inv);
    return t > 0.0005 && t < e ? t : 1e5;
}

// The boxes of the room the ray is in, worked out once and asked up to three times
static float3 low_[THINGS], high_[THINGS]; static float4 what_[THINGS];

float Seen(float3 p, float3 to)
{
    float3 inv = 1 / (to + 1e-5), n; float clear = 1;
    for (int k = 0; k < THINGS; k++) if (what_[k].a < 2.5 && Enter(p, inv, low_[k], high_[k], n) < 1) clear = 0;
    return clear;
}

float Capsule(float2 p, float2 a, float2 b, float r) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))) - r; }

// The colour of what a ray finds in a room, from a point of its window. window: low x, low y, high x, high y
float3 Inside(Room r, float3 p, float3 d, float4 window, float3 sun, out float how)
{
    float3 inv = 1 / (abs(d) < 1e-5 ? 1e-5 : d), far = max(-p * inv, (r.size - p) * inv), n = 0;
    // From within a box, the way out is the nearest of the three far walls. This is all interior mapping is
    float t = min(min(far.x, far.y), far.z); how = t;
    n = t == far.x ? float3(-sign(d.x), 0, 0) : t == far.y ? float3(0, -sign(d.y), 0) : float3(0, 0, -1);
    float3 at = p + d * t, color; float glow = 0;
    if (_InView > 4.5 && _InView < 5.5) return frac(at + 1e-3) * 0.8 * (0.4 + 0.6 * abs(dot(n, float3(0.5, 0.8, 1))));
    float3 paint = lerp(float3(0.82, 0.77, 0.68), r.tint, 0.3);
    if (n.y > 0.5)
    {
        // Boards, or tiles where it gets wet
        float2 q = r.kind > 2.5 && r.kind < 3.5 ? at.xz / 0.45 : float2(at.z / 1.4 + Hash1(float3(floor(at.x / 0.16), 1, 2)), at.x / 0.16);
        float2 e = abs(frac(q) - 0.5); color = (r.kind > 2.5 && r.kind < 3.5 ? float3(0.7, 0.68, 0.64) : lerp(float3(0.5, 0.33, 0.2), float3(0.3, 0.19, 0.12), r.g.y)) * (0.85 + 0.3 * Hash1(float3(floor(q), 3))) * (max(e.x, e.y) > 0.47 ? 0.7 : 1);
        // A carpet
        float2 c = abs(at.xz - float2(r.size.x * 0.5, r.size.z * 0.55)); if (r.kind < 1.5 && c.x < 1.15 && c.y < 0.8) color = lerp(r.tint.gbr, 0.8, c.x > 1.02 || c.y > 0.67 ? 0.6 : 0.1) * 0.75;
    }
    else if (n.y < -0.5) color = 0.82;
    else
    {
        color = paint; if (at.y < 0.1) color = 0.8;
        // On the wall at the back, a door or a picture
        if (n.z < -0.5 && r.kind != 3)
        {
            float2 q = at.xy - float2(lerp(r.size.x - 0.7, 0.7, r.h.w), 1.02); if (abs(q.x) < 0.42 && q.y < 1.02) color = abs(q.x) > 0.37 || q.y > 0.97 ? 0.75 : lerp(float3(0.5, 0.34, 0.2), 0.7, r.g.z);
        }
        else if (abs(n.x) > 0.5) { float2 q = abs(at.zy - float2(r.size.z * 0.42, 1.65)); if (r.g.w > 0.4 && q.x < 0.45 && q.y < 0.32) color = q.x > 0.41 || q.y > 0.28 ? 0.12 : lerp(r.tint.brg, float3(0.2, 0.3, 0.5), Noise2(at.zy * 6 + r.h.xy * 40)); }
    }
    float3 m; float4 c; bool furnished = _InView < 3.5 || _InView > 5.5;
    for (int j = 0; j < THINGS; j++) { if (furnished) Thing(r, j, low_[j], high_[j], what_[j]); else { low_[j] = 0; high_[j] = -1; what_[j] = 3; } }
    if (furnished)
    {
        for (int k = 0; k < THINGS; k++)
        {
            float e = Enter(p, inv, low_[k], high_[k], m); if (e >= t) continue; c = what_[k];
            t = e; at = p + d * t; n = m; color = c.rgb; glow = 0;
            if (c.a > 3.5) color *= 0.5 + Noise2(at.xy * 7 + r.h.xy * 30);
            else if (c.a > 2.5) glow = 1.6;
            else if (c.a > 1.5) glow = 0.75 + 0.5 * Hash1(float3(floor(_Time.y * 2.5 + r.h.x * 50), r.h.y * 90, 1));
            else if (c.a > 0.5 && n.y < 0.5)
            {
                // Rows of books and boxes on the front of the shelves
                float2 q = float2(abs(n.x) > 0.5 ? at.z : at.x, at.y) / float2(r.kind > 3.5 ? 0.07 + 0.3 * r.g.y * r.g.y : 0.055, 0.37); float w = Hash1(float3(floor(q.x), floor(q.y), r.h.x * 70));
                float tall = 0.5 + 0.42 * w; if (frac(q.y) > 0.07 && frac(q.y) < tall && w > 0.12) color = lerp(0.55, r.tint, r.kind > 3.5 ? 0.3 : 0.15) * (0.6 + 0.6 * frac(w * 31)) * (1 + 0.42 * cos(6.28 * (w * 7.3 + float3(0, 0.33, 0.67)))); else if (frac(q.y) > 0.07) color *= 0.25;
            }
        }
        // Somebody, as thin as paper: nobody notices from the street
        float when = _Time.y * 0.25 + r.h.x * 60, walk = abs(frac(when * 0.25) * 2 - 1), z = r.size.z * 0.45, e = (z - p.z) * inv.z;
        if (r.h.y > 0.62 && r.on > 0.5 && e > 0 && e < t)
        {
            float3 q = p + d * e; q.x -= lerp(0.6, r.size.x - 0.6, smoothstep(0.15, 0.85, walk)); float swing = walk > 0.15 && walk < 0.85 ? sin(_Time.y * 5 + r.h.x * 9) * 0.13 : 0.02;
            float legs = min(Capsule(q.xy, float2(0, 0.85), float2(swing, 0.07), 0.075), Capsule(q.xy, float2(0, 0.85), float2(-swing, 0.07), 0.075)), body = min(Capsule(q.xy, float2(0, 0.95), float2(0, 1.32), 0.15), min(Capsule(q.xy, float2(0.12, 1.36), float2(0.2 - swing, 0.9), 0.045), Capsule(q.xy, float2(-0.12, 1.36), float2(-0.2 + swing, 0.9), 0.045))), head = length((q.xy - float2(0, 1.62)) * float2(1.15, 1)) - 0.12;
            if (min(min(legs, body), head) < 0) { t = e; at = p + d * e; glow = 0; n = normalize(float3(q.x * 4, 0.2, -1)); color = head < min(legs, body) ? (q.y > 1.66 ? float3(0.2, 0.12, 0.07) : float3(0.8, 0.56, 0.42)) : body < legs ? r.tint.grb : float3(0.12, 0.14, 0.2); }
        }
    }
    how = t; color = Lin(color);

    // The lamp in the ceiling, with the shade of the furniture
    float3 lamp = float3(r.size.x * 0.5, r.size.y - 0.35, r.size.z * 0.5), to = lamp - at; float d2 = dot(to, to);
    float3 warm = r.kind > 1.5 && r.kind < 2.5 ? float3(0.85, 0.95, 1.05) : lerp(float3(1, 0.6, 0.28), float3(1, 0.8, 0.55), r.g.z), light = 0;
    [branch] if (r.on > 0.5) light = warm * (3.4 * saturate(dot(n, to) / sqrt(d2) * 0.85 + 0.15) * lerp(0.3, 1, Seen(at + n * 0.01, to)) / (0.7 + d2) + 0.2);
    // What comes in from outside: less the further in, and the sun only where a straight line to it goes out by the window
    float3 day = lerp(_InSkyLow.rgb, _InSkyTop.rgb, 0.4); light += day * (0.55 * (window.z - window.x) * (window.w - window.y) / (1.6 + at.z * at.z) + 0.03);
    [branch] if (sun.z < -0.02 && dot(n, sun) > 0)
    {
        float3 q = at + sun * (at.z / -sun.z); [branch] if (all(q.xy > window.xy) && all(q.xy < window.zw)) light += _InSunColor.rgb * dot(n, sun) * Seen(at + n * 0.01, sun * (at.z / -sun.z)) * 1.3;
    }
    // Corners
    float3 edge = min(at, r.size - at); edge = lerp(edge, 1, abs(n)); float shade = lerp(0.45, 1, saturate(1 - exp(-4 * min(edge.x, min(edge.y, edge.z)))));
    return color * (light * shade + glow * (0.4 + _InNight * 1.4));
}

// ───────────────────────────── The front ─────────────────────────────

// Pixels from the last point asked to the nearest window: negative inside one
static float pane_;

/// p on the box of building i, d the way of the ray, n the side. away: how far it has come, for the size of a pixel
float3 Front(int i, float3 p, float3 d, float3 n, float away, bool cheap)
{
    float4 place = _InPlace[i], look = _InLook[i]; float3 wall = Lin(_InWall[i].rgb);
    float3 right = float3(-n.z, 0, n.x); float half_ = abs(right.x) * place.z + abs(right.z) * place.w, u = dot(p - float3(place.x, 0, place.y), right) + half_, v = p.y;
    float3 q3 = float3(dot(d, right), d.y, -dot(d, n)), sun = float3(dot(_InSun.xyz, right), _InSun.y, -dot(_InSun.xyz, n)); float px = away * _InPixel / max(0.15, q3.z); pane_ = 1e3;
    if (n.y > 0.5) return Lin(float3(0.36, 0.35, 0.36)) * (Sky(float3(0, 1, 0)) * 0.6 + _InSunColor.rgb * saturate(_InSun.y));

    // Which room: the ground floor is taller
    float style = look.y, across = max(1, round(2 * half_ / (style < 0.5 ? 3.3 : style < 1.5 ? 3.9 : 3.6))), W = 2 * half_ / across, side = n.x * 2 + n.z * 5 + look.z * 11;
    bool ground = v < 4.2; float2 id = float2(floor(u / W), ground ? -1 : floor((v - 4.2) / 3)); float H = ground ? 4.2 : 3, base = ground ? 0 : 4.2 + id.y * 3; bool top = base + H > look.x + 0.01;
    float2 q = float2(u - id.x * W, v - base);
    float4 w = ground ? float4(0.28, 0.45, W - 0.28, 3.35) : style < 0.5 ? float4(W * 0.5 - 0.75, 0.75, W * 0.5 + 0.75, 2.5) : style < 1.5 ? float4(0.22, 0.35, W - 0.22, 2.7) : float4(W * 0.5 - 1.15, 0.95, W * 0.5 + 1.15, 2.45);

    // The wall: bricks, slabs or plaster
    float3 stone = wall; float2 b = float2(u, v);
    if (style < 0.5) { b /= float2(0.26, 0.085); b.x += floor(b.y) * 0.5; float2 e = min(frac(b), 1 - frac(b)) * float2(0.26, 0.085); float fine = saturate(1.4 - px * 28); stone *= lerp(1, (0.8 + 0.4 * Hash1(float3(floor(b), i))) * lerp(0.72, 1, smoothstep(0.002, 0.008 + px, min(e.x, e.y))), fine); }
    else { float2 e = min(frac(b / float2(W, 1.5)), 1 - frac(b / float2(W, 1.5))) * float2(W, 1.5); stone *= 0.94 + 0.12 * Noise2(b * 1.7); if (style > 1.5) stone *= lerp(0.8, 1, smoothstep(0.01, 0.02 + px, min(e.x, e.y))); }
    if (ground) stone = lerp(stone, Lin(float3(0.2, 0.2, 0.22)), 0.55);
    // Water leaves dark streaks under the sills
    stone *= 1 - 0.25 * saturate(1 - abs(q.x - w.x - 0.05) * 9) * saturate(1 - (w.y - q.y) * 1.2) * step(q.y, w.y);
    float3 lamps = StreetLight(p, n), out_ = stone * (Sky(normalize(n + float3(0, 0.6, 0))) * 0.55 + _InSunColor.rgb * saturate(dot(n, _InSun.xyz)) + lamps) * lerp(0.6, 1, saturate(v / 6));

    float2 gap = max(w.xy - q, q - w.zw); float edge = max(gap.x, gap.y), inWall = saturate(edge / max(px, 1e-4) + 0.5); if (!top) pane_ = edge / max(px, 1e-4);
    float3 all_ = out_;
    // A real branch: most of a building is wall, and it costs nothing of what follows
    [branch] if (!top && inWall < 1)
    {

    // The hole is 16 cm deep: its sides are seen at a slant, without any being there
    float t = 0.16 / max(q3.z, 0.02); float2 g = q + q3.xy * t; gap = max(w.xy - g, g - w.zw); float3 hole;
    float3 frame = Lin(style > 0.5 && style < 1.5 ? float3(0.13, 0.14, 0.16) : float3(0.85, 0.84, 0.8)), outside = Sky(normalize(n + float3(0, 0.5, 0))) * 0.4 + _InSunColor.rgb * saturate(dot(n, _InSun.xyz)) * 0.4 + lamps;
    if (max(gap.x, gap.y) > 0) hole = stone * outside * (g.y < w.y ? 1.5 : 0.55);
    else
    {
        float2 near = min(g - w.xy, w.zw - g); float bars = min(near.x, near.y) - 0.055; float2 size = w.zw - w.xy;
        if (!ground) bars = min(bars, abs(g.x - (w.x + w.z) * 0.5) - 0.03); if (style < 0.5 && !ground) bars = min(bars, abs(g.y - lerp(w.y, w.w, 0.66)) - 0.025);
        float inFrame = saturate(0.5 - bars / max(px, 1e-4));

        Room r; r.h = float4(Hash1(float3(id, side)), Hash1(float3(id.yx + 9, side)), Hash1(float3(id + 31, side)), Hash1(float3(id.yx + 47, side))); r.g = float4(Hash1(float3(id + 60, side)), Hash1(float3(id.yx + 73, side)), Hash1(float3(id + 88, side)), Hash1(float3(id.yx + 101, side)));
        r.size = float3(W, H - 0.25, 3.6 + 1.4 * r.g.x + (ground ? 1.5 : 0)); r.kind = ground ? 4 : style > 0.5 && style < 1.5 ? 2 : floor(r.h.z * 2.99); if (r.kind == 2 && style != 1) r.kind = 3;
        r.tint = 0.5 + 0.38 * cos(6.28 * (r.h.x + float3(0, 0.3, 0.6)) + r.g.y); r.tint = lerp(dot(r.tint, 0.33).xxx, r.tint, 0.62);
        // Somebody turns a light on or off now and then
        float now = floor(_Time.y / 9 + r.h.x * 7); r.on = Hash1(float3(id + 5, side + floor(now) * 0.37)) < (ground ? 0.95 : style > 0.5 && style < 1.5 ? 0.5 : 0.62) * _InNight + (style > 0.5 && style < 1.5 ? 0.3 : 0.04) ? 1 : 0;

        float3 from = float3(g, 0.001), way = q3; if (_InView > 2.5 && _InView < 3.5) { way = float3(0, 0, 1); } // a flat picture of the same room
        // Curtains or a blind, a hand behind the glass. Nobody looks at the room behind a curtain
        float2 c = g + q3.xy * (0.1 / max(q3.z, 0.02)); float open = lerp(0.5, 0.12, r.g.w), x = (c.x - w.x) / size.x;
        bool office = style > 0.5 && style < 1.5, dressed = _InView < 2.5 && !ground && r.h.x > 0.3, hidden = dressed && !office && min(x, 1 - x) < open + 0.012 * sin(c.y * 5);
        float how = 0; float3 see = 0; [branch] if (!hidden) see = Inside(r, from, way, w, sun, how);
        if (dressed)
        {
            float back = r.on * 0.55 + 0.1; float3 lit = lerp(float3(1, 0.62, 0.3), 0.9, 0.2) * back * 0.55 * (r.on > 0.5 ? 1 : 0) + outside * 0.7;
            if (office) { float down = lerp(w.w, w.y, r.g.w * r.g.w); if (c.y > down) see = lerp(see, Lin(0.8) * lit, saturate(0.86 - 0.5 * step(0.7, frac(c.y / 0.07)) * saturate(1.5 - px * 40))); }
            else if (hidden)
            {
                float fold = 0.5 + 0.5 * sin(c.x * 48 + sin(c.y * 1.5 + r.h.x * 9)); see = Lin(lerp(0.88, r.tint, 0.55)) * lit * (0.65 + 0.5 * fold);
            }
        }
        // The glass sends back the sky, more at a slant
        float3 m = d - 2 * dot(d, n) * n; float f = 0.05 + 0.95 * pow(1 - saturate(-dot(d, n)), 5); float3 back_ = Sky(m); back_ = lerp(back_, back_ * 0.35 + 0.02, smoothstep(0.32, 0.22, m.y + 0.05 * Noise2(float2(atan2(m.x, m.z) * 14, 1))));
        if (_InView < 2.5 || _InView > 3.5) see = see * (1 - f) * 0.92 + back_ * f * 1.1;
        hole = lerp(see, frame * outside + frame * r.on * 0.05, inFrame);
        // Shade of the hole over the glass
        if (_InView > 5.5) hole = lerp(float3(1, 0.75, 0.3), float3(0.03, 0.08, 0.25), saturate(how / 7));
        else if (sun.z < 0 && !cheap) { float2 cast = g - sun.xy * (0.16 / sun.z); if (any(cast < w.xy) || any(cast > w.zw)) hole *= 0.85; }
    }
    all_ = lerp(hole, out_, inWall);
    }
    return all_;
}

/// The first building a ray meets
int Meet(float3 p, float3 d, out float t, out float3 n)
{
    int which = -1; t = 1e4; n = 0; float3 inv = 1 / (abs(d) < 1e-5 ? 1e-5 : d), m;
    for (int i = 0; i < BUILDINGS; i++)
    {
        float4 b = _InPlace[i]; float e = Enter(p, inv, float3(b.x - b.z, 0, b.y - b.w), float3(b.x + b.z, _InLook[i].x, b.y + b.w), m);
        if (e < t) { t = e; n = m; which = i; }
    }
    return which;
}
#endif
