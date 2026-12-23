// The sky: the table of scattering, the sun and the moon in their places, the stars turning round the pole, a faint
// milky band and the clouds
Shader "Hidden/ShaderStudy/DaySky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "DayCommon.cginc"

            float4x4 _DayStarTurn;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.dir = v.xyz;
                return o;
            }

            float3 Hash3(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // One star at most in each little cube that the sphere crosses
            float3 Field(float3 e, float scale, float share, float pixel)
            {
                float3 cell = floor(e * scale), h = Hash3(cell);
                if (h.x > share) return 0;
                float3 at = normalize(cell + 0.2 + 0.6 * Hash3(cell + 71.3));
                float d = length(e - at) / pixel;
                float bright = pow(Hash3(cell + 13.7).x, 6.0);
                float3 tint = lerp(float3(0.65, 0.78, 1.15), float3(1.15, 0.85, 0.62), h.y);
                return tint * (0.0015 + 0.06 * bright) * exp(-d * d * 1.1);
            }

            // The brightest stars of the Plough, Cassiopeia, Orion and a few more, by right ascension (hours) and declination
            static const float3 Named[24] = {
                float3(2.530, 89.26, 2.0), float3(11.062, 61.75, 1.8), float3(11.031, 56.38, 2.4), float3(11.897, 53.69, 2.4), float3(12.257, 57.03, 3.3), float3(12.900, 55.96, 1.8), float3(13.399, 54.93, 2.2), float3(13.792, 49.31, 1.9),
                float3(0.153, 59.15, 2.3), float3(0.675, 56.54, 2.2), float3(0.945, 60.72, 2.5), float3(1.430, 60.24, 2.7), float3(5.919, 7.41, 0.5), float3(5.242, -8.20, 0.1), float3(5.418, 6.35, 1.6), float3(5.796, -9.67, 2.1),
                float3(5.679, -1.94, 1.8), float3(5.604, -1.20, 1.7), float3(5.533, -0.30, 2.2), float3(6.752, -16.72, -1.4), float3(18.616, 38.78, 0.0), float3(19.846, 8.87, 0.8), float3(20.690, 45.28, 1.3), float3(14.261, 19.18, 0.0) };

            float3 Stars(float3 v, float3 e, float pixel)
            {
                float3 c = Field(e, 90.0, 0.07, pixel) + Field(e, 210.0, 0.06, pixel) * 0.4;
                [unroll] for (int i = 0; i < 24; i++)
                {
                    float a = Named[i].x * UNITY_PI / 12.0, d = radians(Named[i].y);
                    float3 at = float3(cos(d) * cos(a), cos(d) * sin(a), sin(d));
                    float q = length(e - at) / (pixel * 1.25);
                    if (q < 4.0) c += float3(0.95, 0.97, 1.05) * (0.045 * pow(2.0, -Named[i].z)) * exp(-q * q);
                }
                // They tremble when seen through a lot of air
                float low = 1.0 - saturate(v.y * 4.0);
                c *= 1.0 + low * 0.5 * sin(_DayClock.z * 9.0 + dot(e, float3(811.0, 537.0, 389.0)));
                return c;
            }

            // The Milky Way: a band round the pole of the galaxy, wider and brighter towards its centre
            float3 Milky(float3 e)
            {
                const float3 pole = float3(-0.8677, -0.1981, 0.4560), centre = float3(-0.0548, -0.8734, -0.4838);
                float across = dot(e, pole), middle = dot(e, centre) * 0.5 + 0.5;
                float band = exp(-across * across / (0.012 + 0.03 * middle * middle));
                if (band < 0.01) return 0;
                float3 p = e * 9.0;
                float n = Noise2(p.xy + p.z * 3.1) * 0.55 + Noise2(p.yz * 2.7 + p.x * 5.0) * 0.3 + Noise2(p.zx * 7.0 + p.y * 11.0) * 0.15;
                float dust = smoothstep(0.45, 0.75, Noise2(p.xz * 2.0 + p.y * 4.0)) * exp(-across * across / 0.003);
                return float3(0.75, 0.78, 0.95) * band * (0.25 + 1.5 * n * n) * (0.35 + middle * middle) * (1.0 - dust * 0.75) * 0.0042;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.dir);
                float3 c = SkyAt(v);
                if (_DayLights.w > 0.5)
                {
                    float4 cl = Clouds(v);
                    return float4(lerp(c, cl.rgb, cl.a), 1);
                }
                float pixel = max(length(fwidth(v)) * 0.7, 0.0003);
                float3 through = ThroughTable(EYE, max(v.y, 0.0)) * smoothstep(-0.004, 0.004, v.y);
                float3 beyond = 0;

                // Moon: a ball lit by the sun from where the sun is, so its phase and its tilt come by themselves
                const float big = 0.0125;
                float3 m = (v - _DayMoonDir * dot(v, _DayMoonDir)) / big;
                float r2 = dot(m, m);
                float onMoon = dot(v, _DayMoonDir) > 0.0 ? saturate((1.0 - sqrt(r2)) * big / pixel + 0.5) : 0.0;
                if (onMoon > 0.0)
                {
                    float3 n = m - _DayMoonDir * sqrt(saturate(1.0 - r2));
                    float lit = smoothstep(-0.04, 0.16, dot(n, _DaySunDir));
                    float3 p = n * 2.3;
                    float seas = smoothstep(0.42, 0.62, Noise2(p.xy + p.z * 1.7 + 4.0) * 0.65 + Noise2(p.yz * 3.0 + p.x) * 0.35);
                    float craters = Noise2(p.zx * 9.0 + p.y * 5.0);
                    float3 face = float3(0.9, 0.9, 0.86) * (1.0 - 0.42 * seas) * (0.85 + 0.3 * craters);
                    beyond = face * (lit * 0.075 + 0.0012);
                }
                // While there is any daylight the eye cannot pick them out
                beyond += (Stars(v, mul((float3x3)_DayStarTurn, v), pixel) + Milky(mul((float3x3)_DayStarTurn, v))) * (1.0 - onMoon) * smoothstep(-2.0, -11.0, _DayClock.y);
                c += beyond * through;
                // A soft halo of the moon in damp air
                c += float3(0.6, 0.72, 1.0) * _DayLights.y * through * (pow(saturate(dot(v, _DayMoonDir)), 900.0) * 0.12);

                // Sun, darker at its edge
                const float radius = 0.0085;
                float s = length(v - _DaySunDir) / radius;
                float inside = saturate((1.0 - s) * radius / pixel + 0.5);
                if (inside > 0.0)
                    c += through * _DayLights.x * 55.0 * inside * (0.4 + 0.6 * sqrt(saturate(1.0 - s * s)));

                float4 cloud = Clouds(v);
                c = lerp(c, cloud.rgb, cloud.a);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
