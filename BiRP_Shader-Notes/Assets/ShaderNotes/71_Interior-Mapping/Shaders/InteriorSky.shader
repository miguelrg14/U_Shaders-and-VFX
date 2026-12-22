Shader "ShaderStudy/InteriorSky"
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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "InteriorCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d), c = Sky(d); if (_InView > 4.5) return 0.03;
                float2 q = d.xz / max(d.y + 0.25, 0.05); c = lerp(c, _InSkyLow.rgb * 1.15, 0.55 * smoothstep(0.45, 0.8, Noise2(q * 2 + _Time.y * 0.01) * 0.6 + Noise2(q * 5) * 0.4) * saturate(d.y * 5));
                float3 s = floor(d * 420); float star = Hash1(s + 300); c += step(0.998, star) * smoothstep(0.7, 0, length(frac(d * 420) - 0.5)) * _InNight * 0.5 * saturate(d.y * 4);
                return float4(Shown(c), 1);
            }
            ENDCG
        }
    }
}
