Shader "ShaderStudy/InteriorFront"
{
    // A box with 12 triangles. Each pixel asks what its ray would find in the room behind
    Properties { _Index ("Which building", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "InteriorCommon.cginc"
            float _Index;
            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.at = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target
            {
                // Edges inside a room are edges of nothing, so the hardware cannot smooth them: two rays a pixel do.
                // On a wall, away from any window, one is enough
                float3 n = round(normalize(i.n)), x = ddx(i.at), y = ddy(i.at), sum = 0, first = 0;
                for (int k = 0; k < 2; k++)
                {
                    [branch] if (k == 1 && pane_ > 2) { sum += first; continue; }
                    float2 o = k == 0 ? float2(-0.25, -0.25) : float2(0.25, 0.25);
                    float3 p = i.at + x * o.x + y * o.y, d = p - _WorldSpaceCameraPos; float away = length(d);
                    float3 c = Front((int)(_Index + 0.5), p, d / away, n, away, false); first = _InView > 4.5 ? c : Shown(c); sum += first;
                }
                return float4(sum / 2, 1);
            }
            ENDCG
        }
    }
}
