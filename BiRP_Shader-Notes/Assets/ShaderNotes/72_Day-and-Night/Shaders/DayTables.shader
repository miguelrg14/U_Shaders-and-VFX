// The four small tables of the sky: what gets through, light that bounces twice or more, the sky seen from here, and
// the light that falls from it on a face turned each of six ways
Shader "Hidden/ShaderStudy/DayTables"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "DayCommon.cginc"

    float3 _Light;
    float4 _Size;

    float4 Through(v2f_img i) : SV_Target
    {
        float r, mu; ThroughFrom(i.uv, r, mu);
        float len = max(0.0, Reach(r, mu, TOP)), dt = len / 120.0;
        float3 sum = 0;
        for (int s = 0; s < 120; s++)
        {
            float t = (s + 0.5) * dt;
            float3 ray, lost; float mie;
            Air(sqrt(r * r + t * t + 2.0 * r * mu * t) - GROUND, ray, mie, lost);
            sum += lost * dt;
        }
        return float4(exp(-sum), 1);
    }

    // Second order light from every side, taken as even, and the series of the orders after it
    float4 Bounces(v2f_img i) : SV_Target
    {
        float2 uv = saturate((i.uv * 32.0 - 0.5) / 31.0);
        float mus = uv.x * 2.0 - 1.0, r = GROUND + max(0.01, uv.y * (TOP - GROUND - 0.02));
        float3 sun = float3(sqrt(max(0.0, 1.0 - mus * mus)), mus, 0);
        float3 second = 0, again = 0;
        [loop] for (int k = 0; k < 64; k++)
        {
            float z = 1.0 - (k + 0.5) / 32.0, a = k * 2.39996323, q = sqrt(1.0 - z * z);
            float3 v = float3(q * cos(a), z, q * sin(a));
            bool ground = HitsGround(r, v.y);
            float len = Reach(r, v.y, ground ? GROUND : TOP), dt = len / 20.0;
            float3 thr = 1, light = 0, ms = 0;
            float3 o = float3(0, r, 0);
            [loop] for (int s = 0; s < 20; s++)
            {
                float3 p = o + v * ((s + 0.5) * dt);
                float h = length(p);
                float3 ray, lost; float mie;
                Air(h - GROUND, ray, mie, lost);
                float3 step = exp(-lost * dt), scatter = ray + mie;
                float3 part = thr * (1.0 - step) / max(lost, 1e-6);
                light += part * scatter * LightAt(h, dot(p, sun) / h) / (4.0 * UNITY_PI);
                ms += part * scatter;
                thr *= step;
            }
            if (ground)
            {
                float3 p = o + v * len;
                float c = saturate(dot(normalize(p), sun));
                light += thr * LightAt(GROUND + 0.001, dot(normalize(p), sun)) * c * 0.3 / UNITY_PI;
            }
            second += light / 64.0;
            again += ms / 64.0;
        }
        return float4(second / max(1.0 - again, 0.05) * KEEP, 1);
    }

    float4 Sky(v2f_img i) : SV_Target
    {
        // _Size is the size of the table: the same pass makes the one of the sun and the smaller one of the moon
        float2 uv = saturate((i.uv * _Size.xy - 0.5) / (_Size.xy - 1.0));
        float dip = acos(GROUND / EYE);
        float y = uv.y * 2.0 - 1.0;
        float high = sign(y) * y * y * (0.5 * UNITY_PI + dip) - dip;
        float az = uv.x * uv.x * UNITY_PI;
        float3 v = float3(cos(high) * cos(az), sin(high), cos(high) * sin(az));
        float3 l = float3(sqrt(max(0.0, 1.0 - _Light.y * _Light.y)), _Light.y, 0);
        bool ground = HitsGround(EYE, v.y);
        float len = Reach(EYE, v.y, ground ? GROUND : TOP);
        float c = dot(v, l), pr = PhaseRayleigh(c), pm = PhaseMie(c);
        float3 thr = 1, sum = 0;
        float t = 0;
        [loop] for (int s = 0; s < 40; s++)
        {
            // Short steps near the eye, long ones far away
            float next = (s + 1) / 40.0; next = next * next * len;
            float dt = next - t;
            float3 p = float3(0, EYE, 0) + v * (t + dt * 0.4);
            t = next;
            float h = length(p), mus = dot(p, l) / h;
            float3 ray, lost; float mie;
            Air(h - GROUND, ray, mie, lost);
            float3 step = exp(-lost * dt);
            float3 ms = tex2Dlod(_DayBounces, float4((float2(mus * 0.5 + 0.5, (h - GROUND) / (TOP - GROUND)) * 31.0 + 0.5) / 32.0, 0, 0)).rgb / KEEP;
            float3 gain = LightAt(h, mus) * (ray * pr + mie * pm) + ms * (ray + mie) * _DayLights.z;
            sum += thr * gain * (1.0 - step) / max(lost, 1e-6);
            thr *= step;
        }
        return float4(sum * KEEP, 1);
    }

    // Irradiance over pi on a face turned to +x, -x, +y, -y, +z, -z
    float4 Around(v2f_img i) : SV_Target
    {
        int k = (int)(i.uv.x * 6.0);
        float3 n = float3(k < 2, k == 2 || k == 3, k > 3) * (k == 0 || k == 2 || k == 4 ? 1.0 : -1.0);
        float3 sun = 0; float weight = 0;
        float3 up = 0; float upWeight = 0;
        [loop] for (int s = 0; s < 96; s++)
        {
            float z = (s + 0.5) / 96.0, a = s * 2.39996323, q = sqrt(1.0 - z * z);
            float3 v = float3(q * cos(a), z, q * sin(a));
            float3 sky = SkyAt(v);
            up += sky * z; upWeight += z;
            float w = max(0.0, dot(n, v));
            sun += sky * w; weight += w;
        }
        up /= upWeight;
        // Below the horizon there is ground, lit by the sky and the lights
        float3 ground = float3(0.13, 0.12, 0.1) * (up + (SunLight() * max(0.0, _DaySunDir.y) + MoonLight() * max(0.0, _DayMoonDir.y)) / UNITY_PI);
        [loop] for (int g = 0; g < 96; g++)
        {
            float z = (g + 0.5) / 96.0, a = g * 2.39996323, q = sqrt(1.0 - z * z);
            float3 v = float3(q * cos(a), -z, q * sin(a));
            float w = max(0.0, dot(n, v));
            sun += ground * w; weight += w;
        }
        // The weights of a whole hemisphere of even light add up to 48
        return float4(sun / 48.0 * KEEP, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Through
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bounces
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Sky
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Around
            #pragma target 3.0
            ENDCG }
    }
}
