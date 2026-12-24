// One brush stroke: a quad that faces the camera, anchored at a point of a surface, turned along it and given one colour,
// the colour of the light at its anchor. The depth of its corners lies on the plane of the surface, so nearer things
// cover it and it hangs over its own edges. Paint is alpha tested; alpha of the picture holds the height of the paint
Shader "Hidden/ShaderStudy/OilStroke"
{
    CGINCLUDE
    #include "OilCommon.cginc"

    float4 _OilK; // strokes per unit at distance 1, for each layer
    float4 _OilPaint; // size, amount, colour shift, progress of the painting
    float _OilProbe, _OilDirections, _OilRepaint, _OilOnly;
    float4 _OilProbeSize;
    sampler2D _OilBrush, _OilReflect;

    struct Attributes
    {
        float4 vertex : POSITION;   // anchor
        float3 normal : NORMAL;
        float4 tangent : TANGENT;   // direction, kind + 10 * layer
        float4 data : TEXCOORD0;    // corner x, corner y, rank, id
        float4 size : TEXCOORD1;    // generated per unit, length, width, random
        float4 color : COLOR;       // material, sway, float, brush
    };

    struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float4 colour : TEXCOORD1; nointerpolation float4 more : TEXCOORD2; };

    float3 Wheel(float a) { return saturate(abs(frac(a + float3(0, 0.667, 0.333)) * 6 - 3) - 1) * 0.75 + 0.2; }

    float2 Uv(float4 clip)
    {
        float2 uv = clip.xy / clip.w * 0.5;
        #if UNITY_UV_STARTS_AT_TOP
        uv.y = -uv.y;
        #endif
        return uv + 0.5;
    }

    V Vert(Attributes v)
    {
        V o = (V)0;
        // Whole numbers come to the card a hair off: round before comparing
        float code = floor(v.tangent.w + 0.5), layer = floor((code + 0.5) / 10), kind = floor(code - layer * 10 + 0.5);
        float mat = floor(v.color.r * 255 + 0.5);
        float id = v.data.w, rnd = v.size.w;
        float3 rnd3 = frac(rnd * float3(17.3, 71.9, 131.7));
        float3 rest = v.vertex.xyz, p = rest, n = v.normal, along = v.tangent.xyz;
        float grow = 1, sway = v.color.g;
        if (kind == 4) { p = Turned(p); n = -normalize(p); along = Turned(along); }
        if (kind == 3)
        {
            // The river runs: strokes drift and come back, born and gone while very small
            float f = frac(_OilTime * 0.035 + rnd);
            p.x += (f - 0.5) * 1.6;
            grow = saturate(min(f, 1 - f) * 7);
        }
        if (kind == 5)
        {
            // Smoke: rises from the chimney, leans with the wind, spreads and thins
            float f = frac(_OilTime * 0.07 + rnd);
            p += float3(f * f * 3.4 + sin(f * 11 - _OilTime * 0.8) * 0.55 * f + sin(rnd3.x * 6.28) * 0.3 * f, f * 3.4 + (rnd3.y - 0.5) * f * 0.9, (rnd3.z - 0.5) * f * 0.8);
            grow = (0.45 + f * 1.4) * saturate(f * 9) * saturate((1 - f) * 2.5);
        }
        p = Moved(p, sway, v.color.b);

        float3 toEye = _OilEye.xyz - p;
        float d = length(toEye);
        toEye /= d;
        float facing = dot(n, toEye);
        float3 lightNormal = n;
        // Where the plane of the depth is: the surface itself, or upright towards the camera
        float3 plane = n;
        if (kind == 1 || kind == 2 || kind == 5) plane = normalize(float3(toEye.x, toEye.y * 0.25, toEye.z));
        float cosine = clamp(abs(dot(plane, toEye)), 0.3, 1);

        // As many strokes on the screen from near as from far: each has a rank, and those above the share that is
        // wanted here shrink away
        float length_, width, shown = 1;
        float K = (layer < 1.5 ? _OilK.x : layer < 2.5 ? _OilK.y : _OilK.z) * _OilPaint.y;
        if (kind == 2) { length_ = v.size.y; width = v.size.z; }
        else
        {
            float wanted = K * cosine / (d * d) / v.size.x;
            float keep = min(1, wanted);
            shown = saturate((keep * 1.25 - v.data.z) / (keep * 0.5));
            // From too near the strokes grow to close the gaps, but never past twice their usual size
            float usual = d / sqrt(K);
            float spacing = clamp(rsqrt(v.size.x * cosine) * step(1, wanted), usual, usual * 1.9);
            length_ = spacing * v.size.y;
            width = spacing * v.size.z;
        }
        length_ *= _OilPaint.x * grow;
        width *= _OilPaint.x * grow;
        // Surfaces seen from behind are not painted
        if (kind == 0) shown *= smoothstep(-0.25, 0.15, facing);
        if (dot(p - _OilEye.xyz, _OilForward.xyz) < 1.5) shown = 0;

        // Being painted: large strokes first, then smaller; each is drawn from one end to the other
        float start = (layer - 1) * 0.3 + frac(rnd * 7.13) * 0.12 + (kind == 4 ? 0 : 0.06 + saturate(1 - d / 90) * 0.14);
        float drawn = saturate((_OilPaint.w - start) * 14);
        shown *= step(0.001, drawn) * (1 - step(0.5, abs(layer - 1)) * _OilOnly);

        // Which way it goes on the screen
        float3 vr = float3(dot(p - _OilEye.xyz, _OilRight.xyz), dot(p - _OilEye.xyz, _OilUp.xyz), dot(p - _OilEye.xyz, _OilForward.xyz));
        float3 dr = float3(dot(along, _OilRight.xyz), dot(along, _OilUp.xyz), dot(along, _OilForward.xyz));
        float2 way = dr.xy - vr.xy / max(vr.z, 1) * dr.z;
        if (kind == 3) way = float2(1, (rnd3.x - 0.5) * 0.08);
        way = normalize(way + float2(0.0001, 0));
        // Painted again for every picture: each stroke lands a little differently
        float3 wobble = _OilRepaint > 0 ? frac(float3(rnd * 43.7, rnd * 91.3, rnd * 57.1) + _OilRepaint * 0.618) - 0.5 : 0;
        float turn = (rnd3.y - 0.5) * (layer < 1.5 ? 0.45 : 0.3) * (kind == 2 ? 0 : 1) + wobble.z * 0.22;
        float s = sin(turn), c = cos(turn);
        way = float2(way.x * c - way.y * s, way.x * s + way.y * c);
        float3 ax = _OilRight.xyz * way.x + _OilUp.xyz * way.y, ay = _OilRight.xyz * -way.y + _OilUp.xyz * way.x;

        float3 centre = p + (_OilRight.xyz * wobble.x + _OilUp.xyz * wobble.y) * width * 0.6;
        float3 corner = centre + (ax * v.data.x * length_ * 0.5 + ay * v.data.y * width * 0.5) * shown;
        // Bend the depth, not the shape: move the corner along its ray to the plane of the surface
        float3 ray = corner - _OilEye.xyz;
        float below = dot(ray, plane);
        float t = abs(below) < 0.001 ? 1 : dot(centre - _OilEye.xyz, plane) / below;
        float reach = max(length_, width) / d;
        t = clamp(t, 1 - reach, 1 + reach);
        // Each layer lies over the one before, by a little that grows with the distance as the strokes do
        float unit = d / sqrt(_OilK.y);
        float lift = unit * (0.45 + (layer - 1) * 0.8 + rnd * 0.4);
        if (kind == 4) lift = (layer - 1) * 1.2 + rnd * 1.0;
        float3 at = _OilEye.xyz + ray * t * (1 - lift / d);
        o.pos = mul(_OilViewProj, float4(at, 1));
        if (shown <= 0) o.pos = float4(0, 0, -10, 1);

        // A stroke that is not there needs no colour: half of the work of this shader is that
        if (shown <= 0 && _OilProbe < 1.5) return o;

        // Colour of the light at the anchor, not per pixel
        float3 colour;
        if (kind == 4) colour = SkyColour(rest);
        else
        {
            float3 facingNormal = lightNormal;
            if (kind != 0 && dot(facingNormal, toEye) < -0.2) facingNormal = normalize(facingNormal + toEye);
            colour = Lit(mat, p, facingNormal, SunOn(p + lightNormal * 0.3 + _OilSun.xyz * 0.25));
            if (kind == 3)
            {
                // Water: what it mirrors at the centre of the stroke, broken by the ripples
                float4 on = mul(_OilViewProj, float4(p, 1));
                float2 uv = Uv(on);
                uv.x += sin(p.z * 2.3 + _OilTime * 1.3 + rnd * 4) * 0.006 + (rnd3.x - 0.5) * 0.006;
                uv.y += sin(p.x * 0.9 + p.z * 4.1 - _OilTime * 1.9) * 0.012 + (rnd3.z - 0.5) * 0.014;
                float3 mirrored = tex2Dlod(_OilReflect, float4(saturate(uv), 0, 0)).rgb;
                mirrored = saturate((mirrored - dot(mirrored, 0.333)) * 1.3 + dot(mirrored, 0.333));
                colour = lerp(colour, mirrored * float3(0.92, 0.9, 0.95), layer < 1.5 ? 0.9 : 0.86);
                // Some strokes are the sky skating on the top of a ripple
                float glint = step(0.86, rnd3.y) * smoothstep(0.3, 1, sin(_OilTime * 1.1 + rnd * 40 + p.x * 0.5));
                float3 view = reflect(-toEye, float3(0, 1, 0));
                float road = pow(saturate(dot(normalize(view.xz), normalize(_OilGlowDir.xz))), 22);
                colour = lerp(colour, _OilGlow.rgb, saturate(glint * (0.25 + road) + road * step(0.45, rnd3.z) * 0.55));
            }
            if (kind == 5) colour = lerp(colour, _OilSkyMid.rgb, frac(_OilTime * 0.07 + rnd) * 0.75);
            colour = Air(colour, p);
        }
        // Neighbours are never quite the same: a little warmer or cooler, lighter or darker
        float warm = (rnd3.z - 0.5) * _OilPaint.z, value = (rnd3.x - 0.5) * _OilPaint.z;
        float calm = abs(mat - 19) < 0.5 || abs(mat - 14) < 0.5 ? 0.5 : 1;
        colour += (float3(0.13, 0.0, -0.13) * warm + float3(0.05, -0.03, 0.06) * (rnd3.y - 0.5) * _OilPaint.z + value * 0.085) * calm;
        if (_OilDirections > 0.5) colour = Wheel(atan2(way.y, way.x) / 3.14159265) * (0.55 + dot(colour, 0.33) * 0.75);

        o.colour = float4(saturate(colour), 0.22 + layer * 0.17 + frac(rnd * 3.7) * 0.12);
        o.uv = float2(v.data.x * 0.5 + 0.5, (v.data.y * 0.5 + 0.5 + floor(v.color.a * 255 + 0.5)) / 8.0);
        o.more = float4(drawn, id, shown * grow, atan2(way.y, way.x));

        if (_OilProbe > 1.5)
        {
            // For measuring: every stroke as one pixel of a table, saying where it is and how large
            float2 cell = float2(fmod(id, _OilProbeSize.x), floor(id / _OilProbeSize.x));
            float2 ndc = (cell + 0.5 + v.data.xy * 0.5) / _OilProbeSize.xy * 2 - 1;
            #if UNITY_UV_STARTS_AT_TOP
            ndc.y = -ndc.y;
            #endif
            o.pos = float4(ndc, 0.5, 1);
            float4 on = mul(_OilViewProj, float4(centre, 1));
            o.colour = float4(Uv(on) * _OilScreen.xy, shown * grow, max(length_, width) / d * _OilScreen.z);
        }
        return o;
    }

    float4 Frag(V i) : SV_Target
    {
        if (_OilProbe > 1.5) return i.colour;
        float4 brush = tex2D(_OilBrush, i.uv);
        clip(brush.a - 0.5);
        clip(i.more.x * 1.08 - i.uv.x);
        if (_OilProbe > 0.5)
        {
            float id = i.more.y + 1;
            return float4(fmod(id, 256), fmod(floor(id / 256), 256), floor(id / 65536), 255) / 255;
        }
        // Bristles drag streaks of a little more and a little less paint
        float3 c = i.colour.rgb * (1 + (brush.r - 0.5) * 0.22);
        float height = i.colour.a + (brush.g - 0.5) * 0.34;
        return float4(c, max(height, 0.05));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            ENDCG
        }
    }
}
