Shader "ShaderStudy/OceanSky"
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
            #include "OceanCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.d = v.vertex.xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                return float4(Shown(Sky(d) + _OceanSunColor.rgb * 3 * smoothstep(0.9993, 0.9997, dot(d, _OceanSun.xyz))), 1);
            }
            ENDCG
        }
    }
}
