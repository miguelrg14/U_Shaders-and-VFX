// Everything that stands on the snow. Vertex colour is the paint and uv says what it is and how much snow lies on it.
// Passes: lit, depth seen from the sun, depth seen from below (what presses the snow)
Shader "Hidden/ShaderStudy/SnowThings"
{
    CGINCLUDE
    #include "Snow.cginc"

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float2 uv : TEXCOORD0; float3 fur : TEXCOORD1; float3 bone : TEXCOORD2; float3 weight : TEXCOORD3; };
    struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 colour : COLOR; float2 uv : TEXCOORD2; float3 fur : TEXCOORD3; float3 rest : TEXCOORD4; };

    float _Taker, _OnStill;
    sampler2D _SnowStill;           // what the sun sees of the things that never move
    float4 _SnowStill_TexelSize;

    v2f vert(appdata v)
    {
        v2f o;
        float3 n = UnityObjectToWorldNormal(v.normal);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        if (_Skinned > 0.5) { wp = v.vertex.xyz; n = v.normal; Skin(wp, n, v.bone, v.weight); }
        o.rest = v.vertex.xyz;
        o.wp = wp; o.n = n; o.colour = v.colour; o.uv = v.uv; o.fur = v.fur;
        o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
        return o;
    }

    // What a thing is, in uv.x: 0 plain, 1 wood, 2 needles, 3 snow, 4 window, 5 fur, 6 eye
    float4 frag(v2f i, float side : VFACE) : SV_Target
    {
        float kind = floor(i.uv.x + 0.5);
        float3 n = normalize(i.n);
        float3 v = normalize(_WorldSpaceCameraPos - i.wp);
        if (dot(n, v) < 0.0 && side < 0.0) n = -n;
        float3 l = _SunDir.xyz;
        float3 base = i.colour.rgb;
        float shadow = _SnowFast > 0.5 ? ObjectShadowOne(i.wp, n) : ObjectShadow(i.wp, n);
        // Noise from two sides, or it would be drawn out into streaks on steep faces
        float4 noise = tex2D(_SnowNoise, float2(i.wp.x - i.wp.z, i.wp.y) * 1.3 + 0.27);
        if (_SnowFast < 0.5) noise = (noise + tex2D(_SnowNoise, i.wp.xz * 1.7)) * 0.5;

        if (kind == 4.0)
        {
            // Lamp light seen through a window: brighter low down, where the fire is, and a curtain at the sides
            float2 q = i.fur;
            float curtain = smoothstep(0.55, 0.95, abs(q.x - 0.5) * 2.0 + 0.12 * sin(q.x * 70.0) * (1.0 - q.y));
            float3 c = float3(1.0, 0.56, 0.18) * (2.4 - q.y * 1.1) * (1.0 - curtain * 0.65);
            return float4(c + float3(0.3, 0.1, 0.0) * noise.b, 1);
        }
        if (kind == 3.0) return float4(Haze(SnowColour(i.wp, normalize(n + float3(noise.r - 0.5, 0, noise.g - 0.5) * 0.3), shadow, 0.0), i.wp), 1);

        if (kind == 6.0)
        {
            float3 h = normalize(l + v);
            // The fox's eye: amber, darker at the rim, with an upright pupil. fur holds where on the ball the point is
            if (_Skinned > 0.5 && base.r > 0.3)
            {
                float2 q = i.fur.xy;
                float pupil = smoothstep(1.15, 0.85, length(q / float2(0.17, 0.62)));
                base *= (1.25 - 0.8 * smoothstep(0.35, 1.0, length(q))) * (1.0 - 0.5 * saturate(q.y));
                base = lerp(base, float3(0.006, 0.004, 0.003), pupil);
                shadow = lerp(1.0, shadow, 0.5);
            }
            float3 c = base * (Ambient(n) + SUN * saturate(dot(n, l)) * 0.3 * shadow);
            c += float3(3, 3, 3) * pow(saturate(dot(n, normalize(v + float3(-0.25, 0.6, 0.1)))), _Skinned > 0.5 ? 260.0 : 90.0);
            return float4(c + SUN * pow(saturate(dot(n, h)), 120.0) * shadow, 1);
        }

        float fur = kind == 5.0 ? 1.0 : 0.0;
        float wood = kind == 1.0 ? 1.0 : 0.0;
        float needle = kind == 2.0 ? 1.0 : 0.0;
        base *= 1.0 + wood * (tex2D(_SnowNoise, float2(i.wp.x + i.wp.z, i.wp.y * 9.0) * 0.8).b - 0.5) * 0.7;
        base *= 1.0 + needle * (noise.a - 0.5) * 0.9 * step(0.0, i.uv.y);

        // Hairs on the skin itself, longer than wide
        float streaks = tex2D(_SnowNoise, float2(i.rest.z * 2.0, (i.rest.y + i.rest.x) * 11.0)).b + tex2D(_SnowNoise, float2(i.rest.z * 6.0 + 0.3, (i.rest.y - i.rest.x) * 27.0)).a - 0.8;
        base *= 1.0 + fur * streaks * 0.55;
        float ndl = dot(n, l);
        float soft = fur * 0.45 + needle * 0.5;
        float wrap = saturate((ndl + soft) / (1.0 + soft));
        float3 c = base * (SUN * 0.5 * wrap * shadow + Ambient(n) * 0.9 + WindowLight(i.wp, n));
        // Low sun from behind lights the edge of fur and needles
        float rim = pow(1.0 - saturate(dot(n, v)), 2.5) * saturate(dot(-v, l) * 0.6 + 0.55);
        c += SUN * (base + 0.05) * rim * (fur * 0.55 + needle * 0.25) * lerp(0.35, 1.0, shadow);
        c += base * float3(0.35, 0.4, 0.55) * fur * 0.18;

        // Snow lies on what faces up
        // A negative amount is spread evenly: for things too far to show clumps
        float cover = i.uv.y < 0.0 ? -i.uv.y : i.uv.y * smoothstep(0.5, 0.72, n.y + (noise.b - 0.4) * 0.6);
        if (cover > 0.001) c = lerp(c, SnowColour(i.wp, n, shadow, 0.0), cover);
        return float4(Haze(c, i.wp), 1);
    }

    float4 nothing() : SV_Target { return 0; }
    float4 sunFrag(v2f i) : SV_Target
    {
        float d = -dot(i.wp, _SunDir.xyz);
        // What moves is drawn over a copy of the still picture, and must not hide what is nearer the sun in it
        if (_OnStill > 0.5) d = min(d, tex2Dlod(_SnowStill, float4(i.pos.xy * _SnowStill_TexelSize.xy, 0, 0)).r);
        return float4(d, 0, 0, 1);
    }
    float4 underFrag(v2f i) : SV_Target { return float4(i.wp.y - Land(i.wp.xz), _Taker, 0, 1); }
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
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "SnowSun" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment sunFrag
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "SnowUnder" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment underFrag
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            // Depth alone, ahead of the rest: the firs cover one another many times over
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
