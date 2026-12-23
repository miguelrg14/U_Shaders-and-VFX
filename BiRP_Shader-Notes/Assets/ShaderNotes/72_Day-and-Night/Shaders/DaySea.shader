// The sea: moving slopes that mirror sky, clouds and land, with the glitter of the sun and of the moon
Shader "Hidden/ShaderStudy/DaySea"
{
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "DayCommon.cginc"

            sampler2D _DayMirrored;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v).xyz;
                o.pos = UnityObjectToClipPos(v);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // Slopes of twelve trains of waves. Those shorter than a pixel turn into roughness
            float2 Slopes(float2 p, float footprint, out float rough)
            {
                float2 s = 0; rough = 0;
                float wave = 11.0, angle = 1.9, t = _DayClock.z;
                p += float2(Noise2(p * 0.11), Noise2(p * 0.11 + 31.0)) * 2.6;
                for (int i = 0; i < 12; i++)
                {
                    float2 d = float2(sin(angle), cos(angle));
                    float k = 6.2832 / wave, steep = 0.042;
                    float seen = saturate(wave / footprint / 2.0 - 1.0);
                    s += d * (steep * seen * cos(dot(d, p) * k - sqrt(9.81 * k) * t + i * 1.7));
                    rough += steep * steep * (1.0 - seen) * 0.5;
                    wave *= 0.79; angle += 2.39996 * 0.45 + frac(i * 0.5);
                }
                // Patches of calm and of breeze
                float wind = 0.55 + 0.9 * Noise2(p * 0.02 + 5.0);
                rough *= wind * wind;
                return s * wind;
            }

            // Glitter: share of the facets that send the light to the eye
            float Glitter(float3 n, float3 v, float3 l, float a2)
            {
                float3 h = normalize(l - v);
                float nh = saturate(dot(n, h)), nv = saturate(dot(n, -v)) + 0.02, nl = saturate(dot(n, l));
                float d = nh * nh * (a2 - 1.0) + 1.0;
                float F = 0.02 + 0.98 * pow(1.0 - saturate(dot(-v, h)), 5.0);
                return a2 / (UNITY_PI * d * d) * F * nl / (4.0 * nv * max(nl, 0.12) + 0.05);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = i.world - _WorldSpaceCameraPos;
                float dist = length(v);
                v /= dist;
                float footprint = dist / (_ScreenParams.y * unity_CameraProjection._m11 * 0.5) / max(0.03, -v.y);
                float rough;
                float2 s = Slopes(i.world.xz, footprint * 0.6, rough);
                float3 n = normalize(float3(-s.x, 1, -s.y));
                float3 r = reflect(v, n);
                r.y = abs(r.y) + rough * 1.5;
                r = normalize(r);

                float3 sky = SkyAt(r);
                float4 cloud = Clouds(r);
                sky = lerp(sky, cloud.rgb, cloud.a);
                // The land in the mirror, drawn out downwards by the ripples
                float2 uv = i.screen.xy / i.screen.w;
                float2 shift = float2(n.x, n.z) * float2(0.035, 0.06) * saturate(30.0 / dist + 0.25);
                float spread = 0.004 + 0.012 * saturate(dist / 120.0);
                float4 land = 0;
                for (int k = -2; k <= 2; k++) land += tex2Dlod(_DayMirrored, float4(uv + shift + float2(0, k * spread), 0, 0)) * (3 - abs(k));
                land /= 9.0;
                float3 mirrored = sky * (1.0 - land.a) + land.rgb;

                float F = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, -v)), 5.0);
                F = min(F, 0.6 + 0.4 * (1.0 - saturate(rough * 60.0)));
                float3 up = SkyLight(float3(0, 1, 0));
                float3 body = float3(0.012, 0.055, 0.07) * (up + (SunLight() * max(0.0, _DaySunDir.y) + MoonLight() * max(0.0, _DayMoonDir.y)) / UNITY_PI);
                float3 c = lerp(body, mirrored, F);

                float a2 = 0.0016 + rough * 2.0;
                c += (SunLight() * Glitter(n, v, _DaySunDir, a2) + MoonLight() * 1.3 * Glitter(n, v, _DayMoonDir, a2)) * (1.0 - land.a);
                // Each lamp draws a streak: narrow across, long towards us, broken by the slopes of the waves
                float streaks = 0;
                for (int j = 0; j < LAMPS; j++)
                {
                    if (_DayLamp[j].w <= 0.0) continue;
                    float3 l = normalize(_DayLamp[j].xyz - i.world);
                    float across = (r.x * l.z - r.z * l.x) / max(length(r.xz) * length(l.xz), 0.001), up = r.y - l.y;
                    if (dot(r.xz, l.xz) > 0.0) streaks += _DayLamp[j].w * exp(-across * across / 0.00008 - up * up / 0.012);
                }
                c += WARM * Glow(0.55) * streaks * (0.35 + 1.3 * Noise2(i.world.xz * float2(1.7, 1.3) + _DayClock.z * 0.8));
                return float4(Haze(c, v, dist), 1);
            }
            ENDCG
        }
    }
}
