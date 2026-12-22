Shader "Hidden/ShaderStudy/SkinBake"
{
    // How light spreads around a ball of skin: angle to the light across, how curved the ball is upwards (1 / radius in mm)
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "SkinCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = float4(v.vertex.xy * 2 - 1, 0.5, 1);
                o.uv = v.texcoord;
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float angle = acos(clamp(i.uv.x * 2 - 1, -1, 1)), radius = 1 / max(i.uv.y * MOST_CURVED, 1e-3);
                float3 sum = 0, weight = 0;
                // All the ring gives light to this point, less the further it is through the ball
                for (int k = 0; k < 400; k++)
                {
                    float x = ((k + 0.5) / 400 * 2 - 1) * min(PI, 24 / radius);
                    float3 r = Profile(2 * radius * abs(sin(x * 0.5)));
                    sum += saturate(cos(angle + x)) * r;
                    weight += r;
                }
                return float4(sum / weight, 1);
            }
            ENDCG
        }
    }
}
