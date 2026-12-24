// The pen. Each stroke is a ribbon between two points of the world, so it stays on its object; its width is set in
// pixels, presses unevenly along its length and can be drawn anew a few times a second. Pass 0: ink (red channel),
// pass 1: the same strokes as graphite (green channel), pass 2: the construction lines, seen through everything
Shader "Hidden/ShaderStudy/WcInk"
{
    CGINCLUDE
    #include "WcCommon.cginc"

    float4x4 _WcViewProj;
    float4 _WcEye;
    sampler2D _WcShape;

    struct Attributes { float4 a : POSITION; float3 b : NORMAL; float4 at : TEXCOORD0; float4 more : TEXCOORD1; };
    struct V { float4 pos : SV_POSITION; float3 local : TEXCOORD0; float2 half_ : TEXCOORD1; float depth : TEXCOORD2; };

    V Stroke(Attributes v, bool graphite)
    {
        V o = (V)0;
        float side = v.at.x, end = v.at.y, order = v.at.w, along = v.more.x, seed = v.more.y;
        float3 a = v.a.xyz, b = v.b;
        // A little towards the eye, so that a stroke on a surface is not hidden by it
        float3 pa = a + (_WcEye.xyz - a) * 0.012, pb = b + (_WcEye.xyz - b) * 0.012;
        float4 ca = mul(_WcViewProj, float4(pa, 1)), cb = mul(_WcViewProj, float4(pb, 1));
        if (ca.w < 0.1 || cb.w < 0.1) { o.pos = float4(0, 0, -2, 1); return o; }
        float2 sa = ca.xy / ca.w * _WcRes.xy * 0.5, sb = cb.xy / cb.w * _WcRes.xy * 0.5;
        float scale = _WcRes.y / 720.0;
        // Where the brush put this point: the page shows at a place what lies Shift further on
        float2 ua = sa / _WcRes.xy, ub = sb / _WcRes.xy;
        #if UNITY_UV_STARTS_AT_TOP
        ua.y = -ua.y; ub.y = -ub.y;
        #endif
        ua += 0.5; ub += 0.5;
        float2 da = Shift(ua - Shift(ua)) * _WcRes.xy, db = Shift(ub - Shift(ub)) * _WcRes.xy;
        #if UNITY_UV_STARTS_AT_TOP
        da.y = -da.y; db.y = -db.y;
        #endif
        sa -= da; sb -= db;
        if (_WcPen.z > 0.5)
        {
            float2 j = Noise2(float2(seed * 7.3 + _WcPen.z * 13.7, along * 3.0 + _WcPen.z * 5.1)) - 0.5;
            float2 k = Noise2(float2(seed * 3.1 + _WcPen.z * 9.2, along * 3.0 + 0.35)) - 0.5;
            float2 move = float2(j.x, k.y) * 3.2 * _WcPen.y * scale;
            sa += move; sb += move;
        }
        float2 dir = sb - sa;
        float len = length(dir);
        dir = len > 1e-4 ? dir / len : float2(1, 0);
        float press = 0.42 + 0.58 * pow(saturate(sin(3.14159 * (along * 0.9 + 0.05))), 0.6);
        press *= 0.55 + 0.9 * Noise2(float2(seed * 11.0, along * 2.6)).x;
        float width = v.at.z * press * _WcPen.x * scale;
        if (graphite) width = 1.35 * scale;
        float r = max(width, 0.6) * 0.5;
        float pad = r + 1;
        float2 p = (end > 0.5 ? sb + dir * pad : sa - dir * pad) + float2(-dir.y, dir.x) * side * pad;
        float4 c = end > 0.5 ? cb : ca;
        o.pos = float4(p / (_WcRes.xy * 0.5) * c.w, c.z, c.w);
        o.depth = c.w;
        o.local = float3(end > 0.5 ? len + pad : -pad, side * pad, len);
        // Thinner than a pixel: fainter instead
        float ink = saturate(width / 0.6);
        // Drawn in its turn while the painting builds up
        float shown = _WcPen.w >= 1.5 ? 1 : saturate((_WcPen.w * 1.15 - order * 0.9 - along * 0.1) * 30);
        o.half_ = float2(r, ink * shown);
        return o;
    }

    float Cover(V i)
    {
        float2 d = float2(i.local.x - clamp(i.local.x, 0, i.local.z), i.local.y);
        return saturate(i.half_.x - length(d) + 0.5) * i.half_.y;
    }

    // Hidden by what is nearer, judged where the washes are: after the same Shift
    float Seen(V i)
    {
        float2 uv = i.pos.xy / _WcRes.xy;
        uv += Shift(uv);
        float2 h = float2(0.6, 0.35) / _WcRes.xy;
        float2 scene = float2(tex2Dlod(_WcShape, float4(uv + h, 0, 0)).y, tex2Dlod(_WcShape, float4(uv - h, 0, 0)).y);
        return dot(saturate((scene * 1.006 - i.depth) / (scene * 0.006)), float2(0.5, 0.5));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One One BlendOp Max
        Pass
        {
            ZTest Always
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            V Vert(Attributes v) { return Stroke(v, false); }
            float4 Frag(V i) : SV_Target { return float4(Cover(i) * Seen(i), 0, 0, 0); }
            ENDCG
        }
        Pass
        {
            ZTest Always
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            V Vert(Attributes v) { return Stroke(v, true); }
            float4 Frag(V i) : SV_Target { return float4(0, Cover(i) * Seen(i), 0, 0); }
            ENDCG
        }
        Pass
        {
            ZTest Always
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            V Vert(Attributes v) { return Stroke(v, true); }
            float4 Frag(V i) : SV_Target { return float4(0, Cover(i), 0, 0); }
            ENDCG
        }
    }
}
