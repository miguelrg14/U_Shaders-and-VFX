Shader "ShaderStudy/InteriorStreet"
{
    // The ground and what stands on it. Where it is wet, it asks the buildings with the ray that bounces
    Properties { _Color ("Colour", Color) = (0.3, 0.3, 0.33, 1) _Wet ("Wet", Range(0, 1)) = 0 _Glow ("Glow", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "InteriorCommon.cginc"
            float4 _Color; float _Wet, _Glow;
            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.at = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.at, n = normalize(i.n), to = p - _WorldSpaceCameraPos; float away = length(to); float3 d = to / away, c = Lin(_Color.rgb), hit, m; float t;
                float wet = 0;
                if (_Wet > 0 && n.y > 0.5)
                {
                    float grain = Noise2(p.xz * 14) * 0.5 + Noise2(p.xz * 43) * 0.5; c *= 0.8 + 0.4 * lerp(0.5, grain, saturate(1.5 - away * 0.05));
                    // Water gathers in the low places
                    float low = Noise2(p.xz * 0.33) * 0.65 + Noise2(p.xz * 0.9 + 7) * 0.35; wet = _Wet * smoothstep(0.42, 0.6, low); c *= lerp(1, 0.45, max(wet, _Wet * 0.4));
                }
                float sun = saturate(dot(n, _InSun.xyz)); if (sun > 0 && _InSunColor.r > 0.05 && Meet(p + n * 0.01, _InSun.xyz, t, m) >= 0) sun = 0;
                float3 color = c * (Sky(normalize(n + float3(0, 0.4, 0))) * 0.5 + _InSunColor.rgb * sun + StreetLight(p, n)) + Lin(_Color.rgb) * _Glow * lerp(0.15, 1, _InNight);
                if (_Wet > 0 && n.y > 0.5)
                {
                    // Out of the puddles it is rough: the ray goes anywhere near
                    float2 shake = (float2(Noise2(p.xz * 3 + _Time.y * 0.7), Noise2(p.xz * 3 + 40 - _Time.y * 0.6)) - 0.5) * 0.035 + (float2(Hash1(float3(p.xz * 91, 1)), Hash1(float3(p.zx * 87, 2))) - 0.5) * 0.09 * (1 - wet);
                    float3 up = normalize(float3(shake.x, 1, shake.y)), r = reflect(d, up); r.y = abs(r.y); float f = (0.03 + 0.97 * pow(1 - saturate(dot(-d, up)), 5)) * lerp(0.35, 1, wet) * _Wet;
                    // Where next to nothing bounces, it is not asked
                    [branch] if (f > 0.02) {
                    int which = Meet(p, r, t, m); float3 seen = 0; [branch] if (which >= 0) seen = Front(which, p + r * t, r, m, away + t, true); else seen = Sky(r);
                    // Lamps are drops of light, long on the wet ground
                    for (int k = 0; k < LAMPS; k++) { float3 l = _InLamp[k].xyz - p; float far = length(l); if (far < t || which < 0) seen += float3(1, 0.62, 0.3) * _InLamp[k].w * _InNight * 14 * pow(saturate(dot(r, l / far)), 900); }
                    color = color * (1 - f) + seen * f; }
                }
                color = lerp(color, Sky(float3(d.x, 0, d.z)), smoothstep(45, 78, length(p.xz)));
                return float4(_InView > 4.5 ? 0.06 + 0.1 * n.y : Shown(color), 1);
            }
            ENDCG
        }
    }
}
