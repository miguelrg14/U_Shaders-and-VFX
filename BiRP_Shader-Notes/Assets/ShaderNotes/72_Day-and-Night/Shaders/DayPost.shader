// Develops the picture: measures how bright it is, lets the eye get used to it slowly, spreads a glow round what
// dazzles, loses colour in the dark, applies the curve of a film and a little noise against bands
Shader "Hidden/ShaderStudy/DayPost"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _Before, _Glow, _Eye;
    float4 _MainTex_TexelSize;
    float _Rate;
    float4 _DayClock;

    float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

    float4 Box4(float2 uv, float r)
    {
        float2 d = _MainTex_TexelSize.xy * r;
        return (tex2D(_MainTex, uv + d) + tex2D(_MainTex, uv - d) + tex2D(_MainTex, uv + float2(d.x, -d.y)) + tex2D(_MainTex, uv + float2(-d.x, d.y))) * 0.25;
    }

    // Log of the brightness, weighted so that the middle counts more and the sun itself hardly
    float4 Measure(v2f_img i) : SV_Target
    {
        float sum = 0;
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
        {
            float2 uv = i.uv + (float2(x, y) - 1.5) / float2(256, 144);
            sum += log2(clamp(Luma(tex2D(_MainTex, uv).rgb), 0.0, 2.5) + 0.0001);
        }
        float2 q = i.uv - float2(0.5, 0.45);
        float w = 1.0 - dot(q, q) * 1.6;
        return float4(sum / 16.0 * w, w, 0, 1);
    }

    float4 Shrink(v2f_img i) : SV_Target
    {
        float4 s = 0;
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
            s += tex2D(_MainTex, i.uv + (float2(x, y) - 1.5) * _MainTex_TexelSize.xy);
        return s / 16.0;
    }

    float4 Adapt(v2f_img i) : SV_Target
    {
        float4 m = tex2D(_MainTex, 0.5);
        float now = m.r / max(m.g, 0.001), before = tex2D(_Before, 0.5).r;
        // At a rate of 1 what was there before is not read at all: a new texture may hold anything
        return float4(_Rate >= 1.0 ? now : lerp(before, now, _Rate), 0, 0, 1);
    }

    float4 Down(v2f_img i) : SV_Target { return Box4(i.uv, 1.0); }
    float4 Up(v2f_img i) : SV_Target { return float4(Box4(i.uv, 0.8).rgb, 0.55); }

    float3 Film(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

    float4 Develop(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        c = lerp(c, tex2D(_Glow, i.uv).rgb, 0.055);
        // After sunset the eye, as a camera would be set to, takes a little of the violet out: the blue hour is blue
        c *= lerp(1.0, float3(0.8, 0.98, 1.14), smoothstep(0.0, -4.0, _DayClock.y));
        float mean = exp2(tex2D(_Eye, 0.5).r);
        // The eye makes up for part of the dark, not all: night stays night
        float exposure = 0.19 * pow(max(mean, 0.0005), -0.75);
        exposure = clamp(exposure, 0.15, 30.0);
        c *= exposure;
        // Rods take over in the dim parts: less colour, and bluer
        float l = Luma(c), dim = saturate(1.0 - mean * 25.0) * (1.0 - smoothstep(0.02, 0.35, l));
        c = lerp(c, l * float3(0.72, 0.92, 1.45), dim * 0.55);
        float2 q = i.uv - 0.5;
        c *= 1.0 - dot(q, q) * 0.25;
        c = Film(c);
        c = c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
        float2 p = i.uv * _ScreenParams.xy;
        float a = frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715))));
        float b = frac(52.9829189 * frac(dot(p + 17.0, float2(0.00583715, 0.06711056))));
        return float4(c + (a + b - 1.0) / 255.0, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Measure
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Shrink
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Adapt
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Down
            #pragma target 3.0
            ENDCG }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Up
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Develop
            #pragma target 3.0
            ENDCG }
    }
}
