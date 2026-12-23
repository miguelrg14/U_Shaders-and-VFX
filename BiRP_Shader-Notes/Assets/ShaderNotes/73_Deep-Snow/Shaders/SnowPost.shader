// Develops the linear picture: a soft glow round what dazzles, the curve of a film and a little noise against bands
Shader "Hidden/ShaderStudy/SnowPost"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Glow;
    float4 _MainTex_TexelSize;
    float _Map;

    float3 Box4(float2 uv, float r)
    {
        float2 d = _MainTex_TexelSize.xy * r;
        return (tex2D(_MainTex, uv + d).rgb + tex2D(_MainTex, uv - d).rgb + tex2D(_MainTex, uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, uv + float2(-d.x, d.y)).rgb) * 0.25;
    }

    float4 Down(v2f_img i) : SV_Target { return float4(min(Box4(i.uv, 1.0), 12.0), 1); }
    float4 Up(v2f_img i) : SV_Target { return float4(Box4(i.uv, 0.75), 1); }

    float4 Develop(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        if (_Map < 0.5)
        {
            float3 glow = tex2D(_Glow, i.uv).rgb;
            c += max(0.0, glow - 1.1) * 0.16;
            c *= 0.56;
            c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
            float2 q = i.uv - 0.5;
            c *= 1.0 - dot(q, q) * 0.28;
        }
        c = pow(saturate(c), 1.0 / 2.2);
        c += (frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
        return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Down
            ENDCG }
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Develop
            ENDCG }
    }
}
