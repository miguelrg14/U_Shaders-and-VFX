// Everything that is not water or sky: lit by the sun or the moon with their shadow, by the sky from six sides and by
// the lamps, then seen through the air
Shader "Hidden/ShaderStudy/DayLand"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "DayCommon.cginc"

    sampler2D _DayShadow;
    float4x4 _DayShadowAt;
    float4 _DayShadowDir, _DayShadowOwner;
    float _DayClip;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : COLOR; float2 what : TEXCOORD2; };

    v2f vert(appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.normal = v.normal;
        o.color = v.color;
        o.what = v.uv;
        return o;
    }

    float Shadow(float3 world, float3 n)
    {
        float3 p = world + n * 0.22;
        float4 q = mul(_DayShadowAt, float4(p, 1));
        float2 uv = q.xy * 0.5 + 0.5;
        if (any(uv != saturate(uv))) return 1;
        float depth = dot(float3(-55, 10, 60) - p, _DayShadowDir.xyz) - 0.12;
        float size = _DayShadowOwner.z, lit = 0;
        float2 at = uv * size - 0.5, f = frac(at), base = (floor(at) + 0.5) / size;
        // Four by four texels, the outer ones by the part that they cover
        for (int y = -1; y <= 2; y++) for (int x = -1; x <= 2; x++)
        {
            float w = (x == -1 ? 1.0 - f.x : x == 2 ? f.x : 1.0) * (y == -1 ? 1.0 - f.y : y == 2 ? f.y : 1.0);
            lit += w * step(depth, tex2Dlod(_DayShadow, float4(base + float2(x, y) / size, 0, 0)).r);
        }
        return lit / 9.0;
    }

    float4 frag(v2f i, float face : VFACE) : SV_Target
    {
        if (_DayClip > 0.5) clip(i.world.y + 0.05);
        float3 n = normalize(i.normal);
        // Whole numbers again: the last bit that interpolation moves would change every chance drawn from them
        float kind = floor(i.what.x + 0.5), id = floor(i.what.y + 0.5);
        float3 albedo = i.color.rgb;
        float3 eye = _WorldSpaceCameraPos;
        float3 v = i.world - eye;
        float d = length(v);
        v /= d;
        float sheen = 0;
        if (kind > 4.5)
        {
            albedo *= 0.8 + 0.4 * Noise2(i.world.xz * 0.9) * Noise2(i.world.xz * 0.23) * 2.0;
            // Wet and dark where the water reaches
            albedo *= lerp(0.45, 1.0, smoothstep(0.15, 0.7, i.world.y));
        }
        else if (kind > 1.5 && kind < 2.5) albedo *= 0.75 + 0.5 * Noise2(i.world.xz * 2.7 + i.world.y * 3.0);
        else if (kind > 0.5 && kind < 1.5) sheen = 1;
        else albedo *= 0.92 + 0.16 * Noise2((i.world.xz + i.world.y) * 1.7);

        float wrap = kind > 1.5 && kind < 2.5 ? 0.3 : 0.0;
        float shadow = Shadow(i.world, n);
        float3 sun = SunLight() * saturate((dot(n, _DaySunDir) + wrap) / (1.0 + wrap)) * lerp(1.0, shadow, _DayShadowOwner.x);
        float3 moon = MoonLight() * saturate((dot(n, _DayMoonDir) + wrap) / (1.0 + wrap)) * lerp(1.0, shadow, _DayShadowOwner.y);
        // The sky again, and a little of the moon from everywhere, stand for the light that bounces from wall to ground
        // With the sun low the walls that look away from it would be black on a screen: they are helped more then
        float low = smoothstep(16.0, 3.0, _DayClock.y) * smoothstep(-8.0, -1.0, _DayClock.y);
        float3 bounced = (SkyLight(n) * (kind > 4.5 ? 1.35 : 1.6) + SkyLight(float3(0, 1, 0)) * (0.5 * (1.0 - saturate(n.y)))) * (1.0 + 1.6 * low) + MoonLight() * 0.09;
        float3 c = albedo * ((sun + moon) / UNITY_PI + bounced + LampLight(i.world, n));

        if (sheen > 0.5)
        {
            // Glass mirrors the sky; at night, the room behind
            float3 r = reflect(v, n);
            float f = 0.05 + 0.95 * pow(1.0 - saturate(dot(n, -v)), 5.0);
            c = lerp(c, SkyAt(r), f + 0.12);
            float on = Burning(id);
            // Most are warm, some whiter, one in twelve the blue of a screen; some are only lit from the next room
            float3 warm = lerp(WARM, float3(1.0, 0.56, 0.25), smoothstep(0.65, 0.95, Rand(id * 3.3)));
            float level = lerp(0.3, 0.85, Rand(id * 2.2));
            if (Rand(id * 8.8) > 0.92) { warm = float3(0.25, 0.42, 0.75); level = 0.3; }
            c = lerp(c, c * 0.3, on) + warm * (on * Glow(level));
        }
        if (kind > 2.5 && kind < 3.5) c += WARM * (_DayLamp[(int)(id + 0.5)].w * Glow(1.3));
        if (kind > 3.5 && kind < 4.5) c += float3(1.0, 0.72, 0.38) * (_DayBeacon.w * Glow(1.6));
        return float4(Haze(c, v, d), 1);
    }

    // Shadow: how far along the light each thing is
    struct s2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
    s2f shadowVert(appdata v)
    {
        s2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.depth = dot(float3(-55, 10, 60) - mul(unity_ObjectToWorld, v.vertex).xyz, _DayShadowDir.xyz);
        return o;
    }
    float4 shadowFrag(s2f i) : SV_Target { return i.depth; }
    ENDCG

    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            // A name no camera knows: only the command buffer draws this one
            Tags { "LightMode" = "DayShadow" }
            Cull Off
            CGPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma target 3.0
            ENDCG
        }
    }
}
