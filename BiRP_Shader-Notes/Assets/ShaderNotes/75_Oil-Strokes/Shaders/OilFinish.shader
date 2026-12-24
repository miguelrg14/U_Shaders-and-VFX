// The last pass: light across the height of the paint, shine where it is thick, the weave of the canvas where it is
// thin, and the line of the split view
Shader "Hidden/ShaderStudy/OilFinish"
{
    Properties { _MainTex ("-", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _OilPainted, _OilPlainPicture;
            float4 _OilFinish; // relief, split in pixels or -1, plain only, relief only
            float4 _OilSize;   // width, height of the screen

            sampler2D _OilWeave;

            float Height(float2 uv)
            {
                float h = tex2D(_OilPainted, uv).a;
                // Thick paint hides the cloth, thin paint follows it
                return h + tex2D(_OilWeave, uv).r * 0.34 * saturate(1 - h * 1.15);
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 px = i.uv * _OilSize.xy;
                if (_OilFinish.z > 0.5 || px.x < _OilFinish.y - 1) return float4(tex2D(_OilPlainPicture, i.uv).rgb, 1);
                if (px.x < _OilFinish.y + 1) return float4(0.96, 0.94, 0.88, 1);
                float2 t = 1 / _OilSize.xy;
                float4 paint = tex2D(_OilPainted, i.uv);
                float h = Height(i.uv);
                float hx = Height(i.uv + float2(t.x, 0)) - Height(i.uv - float2(t.x, 0));
                float hy = Height(i.uv + float2(0, t.y)) - Height(i.uv - float2(0, t.y));
                float3 n = normalize(float3(-hx * _OilFinish.x * 1.5, -hy * _OilFinish.x * 1.5, 1));
                float3 l = normalize(float3(-0.55, 0.65, 0.55));
                float diffuse = dot(n, l) - l.z;
                float shine = pow(saturate(dot(n, normalize(l + float3(0, 0, 1)))), 40) * saturate(h * 1.6 - 0.45) * saturate(_OilFinish.x);
                float3 c = _OilFinish.w > 0.5 ? float3(0.66, 0.63, 0.57) * (0.85 + h * 0.25) : paint.rgb;
                // Softens the hard steps of alpha testing by a touch of the neighbours
                if (_OilFinish.w < 0.5)
                {
                    float3 around = tex2D(_OilPainted, i.uv + t * float2(0.5, 0.5)).rgb + tex2D(_OilPainted, i.uv - t * float2(0.5, 0.5)).rgb;
                    c = lerp(c, around * 0.5, 0.45);
                }
                c *= 1 + diffuse * (_OilFinish.w > 0.5 ? 0.9 : 0.55);
                c += shine * (_OilFinish.w > 0.5 ? 0.3 : 0.16);
                float2 v = i.uv - 0.5;
                c *= 1 - dot(v, v) * 0.16;
                return float4(c, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _OilSize;

            float Weave(float2 px)
            {
                // Threads over and under, not quite straight
                float2 q = px / 3.6 + float2(sin(px.y * 0.043) + sin(px.y * 0.011) * 2, sin(px.x * 0.037) + sin(px.x * 0.013) * 2) * 0.35;
                float2 f = frac(q) - 0.5;
                float over = fmod(floor(q.x) + floor(q.y), 2) < 1 ? 1 : 0;
                float thread = over > 0.5 ? 0.25 - f.x * f.x : 0.25 - f.y * f.y;
                return thread * 2.4 + 0.2 * frac(sin(dot(floor(q), float2(12.9, 78.2))) * 437.5);
            }

            float4 Frag(v2f_img i) : SV_Target { return Weave(i.uv * _OilSize.xy) / 1.0; }
            ENDCG
        }
    }
}
