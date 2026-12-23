// The snow on the ground: a grid lifted by the height field, lit by a low sun with shadows from the same field,
// blue light that has travelled through snow, fine grain and glints
Shader "Hidden/ShaderStudy/SnowGround"
{
    CGINCLUDE
    #include "Snow.cginc"

    // Marches from the point to the sun over the height field. Says how much sun arrives and how many metres
    // of the way are inside the snow
    float2 ToSun(float3 p)
    {
        float2 along = normalize(_SunDir.xz);
        float rise = _SunDir.y / length(_SunDir.xz);
        float lit = 1.0, inside = 0.0, t = 0.0, step1 = 0.0141;
        for (int i = 0; i < 22; i++)
        {
            t += step1;
            float over = p.y + rise * t - Surface(p.xz + along * t);
            lit = min(lit, saturate(0.6 + over / (0.008 + t * 0.07)));
            if (over < 0.0) inside += step1;
            step1 *= 1.16;
        }
        return float2(lit, inside);
    }

    float2 Slope(float2 p, float e)
    {
        return float2(Surface(p + float2(e, 0)) - Surface(p - float2(e, 0)), Surface(p + float2(0, e)) - Surface(p - float2(0, e))) / (2.0 * e);
    }

    // How far the point lies below what surrounds it
    float Cavity(float2 p, float here)
    {
        float around = 0.0;
        for (int k = 0; k < 8; k++)
        {
            float a = k * 0.785398, r = (k & 1) ? 0.05 : 0.11;
            around += State(p + float2(cos(a), sin(a)) * r).r;
        }
        return saturate((around * 0.125 - here) / 0.045);
    }

    // For each texel of the field: the sun that arrives, the metres of its way inside the snow, the shadow of things
    // and the hollow. Soft things all, so a texel is fine enough
    float4 bake(v2f_img i) : SV_Target
    {
        float2 p = i.uv * _SnowField.y - _SnowField.x;
        float3 wp = float3(p.x, Surface(p), p.y);
        float2 slope = Slope(p, _SnowField.w);
        float2 sun = _SnowFlags.z < 0.5 ? ToSun(wp + float3(0, 0.002, 0)) : float2(1, 0);
        float obj = ObjectShadow(wp, normalize(float3(-slope.x, 1.0, -slope.y)));
        float cavity = _SnowFlags.z < 0.5 ? Cavity(p, State(p).r) : 0.0;
        return float4(sun, obj, cavity);
    }

    struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };

    v2f vert(appdata_base v)
    {
        v2f o;
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        // A vertex of the skirt hangs below its tile, to hide the gap with a coarser neighbour
        wp.y = Surface(wp.xz) - v.texcoord.x * 0.12;
        o.wp = wp;
        o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
        return o;
    }

    float4 nothing() : SV_Target { return 0; }
    ENDCG
    SubShader
    {
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            sampler2D _SnowLight;

            
            float4 frag(v2f i) : SV_Target
            {
                float3 wp = i.wp;
                float4 s = State(wp.xz);
                float e = max(_SnowField.w, length(fwidth(wp.xz)) * 0.7);
                float2 slope = Slope(wp.xz, e);
                float3 v = normalize(_WorldSpaceCameraPos - wp);
                float3 l = _SunDir.xyz;
                float away = length(_WorldSpaceCameraPos - wp);

                // Grain: two sizes of bumps, and pressed snow is crumbly
                float4 g1 = tex2D(_SnowNoise, wp.xz * 0.9), g2 = tex2D(_SnowNoise, wp.zx * 4.3 + 0.37);
                float crumb = smoothstep(0.002, 0.015, s.b) * (1.0 - _SnowFlags.z);
                float heaped = smoothstep(0.001, 0.008, s.r) * (1.0 - _SnowFlags.z);
                // The finest grain only shows where the snow has been broken
                float4 g3 = float4(0.5, 0.5, 0.5, 0.5);
                [branch] if (crumb + heaped > 0.0) g3 = tex2Dlod(_SnowNoise, float4(wp.xz * 11.0 + 0.11, 0, log2(max(length(fwidth(wp.xz)) * 11.0 * 256.0, 1.0))));
                float2 grain = (g1.rg - 0.5) * 0.18 + (g2.rg - 0.5) * (0.22 + crumb * 0.35 + heaped * 0.5) + (g3.rg - 0.5) * (crumb * 0.35 + heaped * 0.8);
                float3 n = normalize(float3(-slope.x - grain.x, 1.0, -slope.y - grain.y));
                float3 smooth1 = normalize(float3(-slope.x, 1.0, -slope.y));

                float toes = 0.0;
                [branch] if (_SnowFlags.z < 0.5 && s.r < 0.0)
                {
                    // At the scale of a toe, or the shape of a paw would be lost in the shade
                    float close = State(wp.xz + float2(0.018, 0)).r + State(wp.xz - float2(0.018, 0)).r + State(wp.xz + float2(0, 0.018)).r + State(wp.xz - float2(0, 0.018)).r;
                    toes = clamp((s.r - close * 0.25) / 0.006, -1.0, 1.0) * saturate(-s.r * 50.0);
                }

                if (_SnowFlags.y > 0.5)
                {
                    // Height map: blue below fresh snow, orange above, a line every centimetre
                    float h = s.r;
                    float3 c = float3(0.62, 0.64, 0.66);
                    c = lerp(c, lerp(float3(0.05, 0.45, 0.75), float3(0.03, 0.02, 0.25), saturate(-h / 0.11)), saturate(-h / 0.008));
                    c = lerp(c, lerp(float3(0.95, 0.55, 0.05), float3(0.7, 0.03, 0.02), saturate(h / 0.05)), saturate(h / 0.006));
                    float q = h * 100.0, w = max(fwidth(q), 1e-4);
                    float line1 = 1.0 - saturate(min(frac(q), 1.0 - frac(q)) / w);
                    c *= 1.0 - line1 * 0.45 * step(0.004, abs(h));
                    c = lerp(c, float3(0.9, 0.0, 0.6), saturate(s.g * 300.0));
                    float2 uv = FieldUV(wp.xz);
                    if (any(uv < 0.0) || any(uv > 1.0)) c *= 0.5;
                    return float4(c * (0.75 + 0.25 * saturate(dot(smooth1, l) * 2.0)), 1);
                }

                // Sun, shadows and hollows were worked out for the field; beyond it there are only the shadows of things
                float2 uv = FieldUV(wp.xz);
                float4 baked = float4(1, 0, 1, 0);
                if (all(uv > 0.0) && all(uv < 1.0)) baked = tex2Dlod(_SnowLight, float4(uv, 0, 0));
                else baked.z = ObjectShadow(wp, smooth1);
                float2 sun = baked.xy;
                float obj = baked.z, cavity = baked.w;
                float shadow = sun.x * obj;
                float ndl = dot(n, l);
                float wrap = saturate((ndl + 0.18) / 1.18);
                float inner = _SnowFlags.x;

                float3 albedo = float3(0.87, 0.89, 0.93) * (1.0 - crumb * 0.05) * (0.95 + 0.10 * g1.b);
                float3 sky = Ambient(normalize(lerp(smooth1, n, crumb))) * (1.0 - cavity * lerp(0.55, 0.3, inner)) * (1.0 - crumb * saturate(g3.b * 1.4 - 0.3 + (g2.a - 0.4)) * 0.3);
                float3 c = albedo * (SUN * 0.56 * wrap * shadow + sky);

                // Light that went in somewhere else and comes out here: red is taken up first, so what is left is blue.
                // The longer the way through the snow, the deeper the blue
                float dim = saturate(1.0 - wrap * shadow * 2.5);
                float3 through = exp(-float3(26.0, 16.0, 9.5) * (sun.y * 0.8 + 0.022 + max(0.0, -s.r) * 0.4));
                c += SUN * through * (dim * obj * 0.07 * saturate(cavity + sun.y * 10.0)) * inner;
                c *= lerp(float3(1, 1, 1), float3(0.83, 0.91, 0.99), saturate(cavity * dim * 1.2) * inner);

                c *= 1.0 + toes * float3(0.22, 0.17, 0.09);

                c += albedo * WindowLight(wp, n);

                // Decal: the print is only painted
                c *= lerp(float3(1, 1, 1), float3(0.55, 0.62, 0.76), s.a * _SnowFlags.z);

                float3 h3 = normalize(l + v);
                float glint = Sparkle(wp, h3) * (1.0 - crumb * 0.7) * saturate(ndl * 4.0);
                c += SUN * glint * shadow * 7.0;
                // Low sun grazing the snow ahead
                c += SUN * pow(saturate(dot(reflect(-v, n), l)), 6.0) * shadow * 0.035;
                c += WindowLight(wp, n) * Sparkle(wp, normalize(normalize(_WindowAt.xyz - wp) + v)) * 3.0;
                return float4(Haze(c, wp), 1);
            }
            ENDCG
        }
        Pass
        {
            // Tagged, or the ground renderers would draw this pass and the next as their own
            Tags { "LightMode" = "SnowBake" }
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bake
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            // Depth alone, ahead of everything: the costly shading then runs once for each pixel that is seen
            Tags { "LightMode" = "SnowDepth" }
            Cull Off ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment nothing
            #pragma target 3.0
            ENDCG
        }
    }
}
