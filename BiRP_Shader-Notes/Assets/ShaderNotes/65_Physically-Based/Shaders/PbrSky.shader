Shader "ShaderStudy/PbrSky"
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
            samplerCUBE _PbrRoom;
            float _PbrView;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.d = v.vertex.xyz;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                if (_PbrView > 4.5) return float4(LinearToGammaSpace((0.5).xxx), 1);
                // Out of focus, as behind anything photographed from near
                float3 c = texCUBElod(_PbrRoom, float4(i.d, 2.6)).rgb * 0.3;
                return float4(LinearToGammaSpace(saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14))), 1);
            }
            ENDCG
        }
    }
}
