// Replaces every opaque material while the sun's map is drawn: distance along the light, 0 at the sun, 1 at the end of its reach
Shader "Hidden/ShaderStudy/SunMapDepth"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.depth = -UnityObjectToViewPos(v.vertex).z * _ProjectionParams.w;
                return o;
            }

            float4 frag(v2f i) : SV_Target { return i.depth.xxxx; }
            ENDCG
        }
    }
}
