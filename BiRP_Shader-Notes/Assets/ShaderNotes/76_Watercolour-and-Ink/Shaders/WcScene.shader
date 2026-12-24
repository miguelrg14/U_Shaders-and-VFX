// The 3D scene. Pass 0 does not paint it: it writes what the painting needs to know (which pigment, how much, which
// object, how far, how lit, how wet and how ragged), with every pattern tied to the objects so that nothing swims.
// Pass 1 draws the same scene as plain 3D, the picture "before"
Shader "Hidden/ShaderStudy/WcScene"
{
    CGINCLUDE
    #include "WcCommon.cginc"

    float4x4 _WcViewProj, _WcView;
    float4 _WcEye, _WcSun;
    float _WcMirror, _WcFocal, _WcProbe, _WcMist;

    struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 info : TEXCOORD0; float4 extra : TEXCOORD1; };
    struct V
    {
        float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 colour : TEXCOORD2; float3 rest : TEXCOORD3;
        nointerpolation float4 info : TEXCOORD4; nointerpolation float2 mist : TEXCOORD5; float3 shown : TEXCOORD6;
    };

    V Vert(Attributes v)
    {
        V o;
        float3 p = v.vertex.xyz;
        o.rest = p;
        if (abs(v.info.y - 2) < 0.5) // koi swim slowly round their place
        {
            float a = v.info.w;
            p.x += sin(_WcTime * 0.31 + a) * 0.45;
            p.z += sin(_WcTime * 0.23 + a * 2) * 0.22 + sin(_WcTime * 3.2 + p.x * 3.5 + a) * 0.045;
        }
        o.world = p;
        if (_WcMirror > 0.5) p.y = -p.y;
        o.shown = p;
        o.pos = mul(_WcViewProj, float4(p, 1));
        o.normal = v.normal;
        o.colour = v.color;
        o.info = v.info;
        o.mist = v.extra.xy;
        return o;
    }

    // Noise whose grain is about px pixels of a 720 high page at this distance, without popping as the distance changes
    float2 Anchored(float3 p, float dist, float px)
    {
        float level = log2(px * dist / _WcFocal);
        float low = floor(level), f = level - low;
        float s = exp2(-low);
        return lerp(Noise3(p * s), Noise3(p * s * 0.5 + 19.3), smoothstep(0.2, 0.8, f));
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
            #pragma target 3.5

            struct Out { float4 pigment : SV_Target0; float4 shape : SV_Target1; float4 feel : SV_Target2; };

            Out Frag(V i)
            {
                float kind = i.info.y, id = i.info.x, wet = i.info.z;
                bool sky = abs(kind - 1) < 0.5, mirrored = _WcMirror > 0.5;
                if (mirrored) clip(i.world.y - 0.01);
                else clip(i.world.y + 0.005);

                float3 rest = i.rest;
                float dist = distance(i.world, _WcEye.xyz);
                float3 n = normalize(i.normal);
                if (dot(n, _WcEye.xyz - i.world) < 0) n = -n;
                float3 colour = i.colour.rgb;
                float density = i.colour.a * 2;
                float light = dot(n, _WcSun.xyz) * 0.5 + 0.5;

                // Broad and small unevenness of the wash, and here and there a back-run: water that crept back into it
                float2 broad = Anchored(rest, dist, 80), fine = Anchored(rest + 7.1, dist, 16);
                density *= 1 + (broad.x - 0.5) * 0.75 + (fine.x - 0.5) * 0.3;
                float run = broad.y + (fine.y - 0.5) * 0.3;
                float inside = smoothstep(0.66, 0.68, run), rim = smoothstep(0.625, 0.66, run) * (1 - inside);
                density *= 1 - inside * 0.32 + rim * 0.38;
                float2 other = Noise3(rest * exp2(-floor(log2(120 * dist / _WcFocal))) + 23.9);
                wet = saturate(wet + (other.x - 0.62) * 1.8);
                density *= lerp(1.12, 0.78, saturate(light * 1.3 - 0.3));

                if (sky)
                {
                    float3 d = normalize(rest);
                    float2 c = Noise3(d * float3(5, 15, 5) + float3(_WcTime * 0.006, 0, 0));
                    float c2 = Noise3(d * float3(13, 34, 13)).x;
                    // Deeper above, bare paper at the horizon, clouds left unpainted
                    density = smoothstep(0.025, 0.21, d.y) * (0.85 + (broad.x - 0.5) * 0.7) + 0.02;
                    density *= 1 - smoothstep(0.44, 0.52, c.x + (c2 - 0.5) * 0.35) * 0.95;
                    // Low down a second, warm wash: where the blue has already run out, or the two would make grey
                    float warm = smoothstep(0.1, 0.055, d.y);
                    colour = lerp(colour, float3(0.95, 0.74, 0.55), warm);
                    density = lerp(density, 0.34 + (broad.x - 0.5) * 0.3, warm * smoothstep(0.0, 0.03, d.y));
                    float sun = length((d - normalize(float3(-0.245, 0.18, 1))) * float3(1, 1, 1));
                    float disc = smoothstep(0.0215, 0.0228, sun + (fine.x - 0.5) * 0.002);
                    density *= disc;
                    light = 1;
                    if (_WcNight > 0.5) { colour = float3(0.2, 0.28, 0.52); density = disc * (0.75 + smoothstep(0.0, 0.3, d.y) * 0.55 + (broad.x - 0.5) * 0.5) * (1 - 0.35 * smoothstep(0.05, 0.022, sun)) * (1 - smoothstep(0.55, 0.68, c.x + (c2 - 0.5) * 0.3) * 0.35); }
                }
                else if (_WcNight > 0.5)
                {
                    if (abs(kind - 3) < 0.5) { colour = float3(1.0, 0.72, 0.28); density = 0.75; light = 1; }
                    else { colour *= float3(0.42, 0.52, 0.8); density = density * 0.75 + 0.38; }
                }

                // Mist: the foot of far things is left bare
                if (i.mist.y > i.mist.x)
                {
                    float2 m = Noise3(float3(rest.x * 0.09 + _WcTime * 0.012 * _WcMist, rest.y * 0.45, rest.z * 0.09));
                    float keep = smoothstep(i.mist.x, i.mist.y, rest.y + (m.x - 0.5) * 3.4 + (broad.y - 0.5) * 1.2);
                    density *= keep;
                    wet = max(wet, saturate(1.2 - keep * 1.4));
                }

                float2 ragged = Anchored(rest + 3.3, dist, 13) - 0.5 + (fine - 0.5) * 0.2;

                if (mirrored)
                {
                    // Where the eye meets the water on its way to what is mirrored
                    float3 w = lerp(_WcEye.xyz, i.shown, _WcEye.y / (_WcEye.y - i.shown.y));
                    float2 flat_ = Noise3(float3(w.x * 0.55, w.z * 3.1, _WcTime * 0.25));
                    float gap = smoothstep(0.6, 0.66, flat_.x);
                    colour = lerp(colour, _WcNight > 0.5 ? float3(0.2, 0.3, 0.52) : float3(0.5, 0.66, 0.72), 0.3);
                    density = (density * 0.55 + (sky ? 0.04 : 0.1) + (flat_.y - 0.5) * 0.14) * (1 - gap * (sky ? 0.9 : 0.75));
                    if (abs(kind - 3) < 0.5 && _WcNight > 0.5) { colour = float3(1.0, 0.72, 0.28); density = 0.6 * (1 - gap); }
                    wet = max(wet, 0.45);
                    ragged.x += sin(w.z * 7.0 + _WcTime * 1.3) * 0.35;
                    light = 1;
                    id = 201 + fmod(id, 50);
                }

                float3 nv = mul((float3x3)_WcView, n);
                Out o;
                o.pigment = float4(colour, saturate(density * 0.5));
                o.shape = float4(id, -mul(_WcView, float4(i.shown, 1)).z, nv.x, nv.y);
                o.feel = float4(saturate(0.5 + ragged * 0.66), wet, light);
                if (_WcProbe > 0.5) o.pigment = float4(sky ? normalize(rest) * 220 : i.world, sky ? 2 : mirrored ? 3 : 1);
                return o;
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            float4 Frag(V i) : SV_Target
            {
                bool sky = abs(i.info.y - 1) < 0.5, mirrored = _WcMirror > 0.5;
                if (mirrored) clip(i.world.y - 0.01);
                else clip(i.world.y + 0.005);
                float3 n = normalize(i.normal);
                if (dot(n, _WcEye.xyz - i.world) < 0) n = -n;
                float3 haze = _WcNight > 0.5 ? float3(0.12, 0.17, 0.3) : float3(0.78, 0.83, 0.86);
                float3 c = i.colour.rgb * (0.42 + 0.72 * saturate(dot(n, _WcSun.xyz)) + 0.1 * n.y);
                if (_WcNight > 0.5) c = abs(i.info.y - 3) < 0.5 ? float3(1, 0.8, 0.4) : c * float3(0.3, 0.4, 0.65);
                if (sky) c = lerp(haze, _WcNight > 0.5 ? float3(0.04, 0.07, 0.17) : float3(0.45, 0.62, 0.84), smoothstep(0, 0.4, normalize(i.rest).y));
                else c = lerp(c, haze, saturate((distance(i.world, _WcEye.xyz) - 30) / 110));
                if (mirrored) c = lerp(c, float3(0.2, 0.32, 0.34), 0.45);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
