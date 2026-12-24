// The fault the note is about avoiding: the same strokes fixed to the glass of the screen. Each takes the colour of
// whatever is behind it now, so the world slides under the paint like under a shower door
Shader "Hidden/ShaderStudy/OilScreen"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "OilCommon.cginc"

            float4 _OilPaint, _OilProbeSize;
            float _OilProbe, _OilRepaint;
            sampler2D _OilBrush, _OilPicture;

            struct Attributes
            {
                float4 vertex : POSITION;  // centre on the screen, 0 to 1; layer
                float4 data : TEXCOORD0;   // corner x, corner y, random, id
                float4 size : TEXCOORD1;   // length, width in pixels of a screen 720 high, angle, brush
            };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float4 colour : TEXCOORD1; nointerpolation float2 more : TEXCOORD2; };

            V Vert(Attributes v)
            {
                V o;
                float layer = v.vertex.z, rnd = v.data.z;
                float3 rnd3 = frac(rnd * float3(17.3, 71.9, 131.7));
                float k = _OilScreen.y / 720 * _OilPaint.x / sqrt(max(_OilPaint.y, 0.2));
                float s = sin(v.size.z), c = cos(v.size.z);
                float2 local = v.data.xy * v.size.xy * 0.5 * k;
                float2 px = v.vertex.xy * _OilScreen.xy + float2(local.x * c - local.y * s, local.x * s + local.y * c);
                float2 ndc = px / _OilScreen.xy * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                ndc.y = -ndc.y;
                #endif
                float depth = 0.6 - layer * 0.1 - rnd * 0.05;
                #if UNITY_REVERSED_Z
                depth = 1 - depth;
                #else
                depth = depth * 2 - 1;
                #endif
                o.pos = float4(ndc, depth, 1);
                float3 colour = tex2Dlod(_OilPicture, float4(v.vertex.xy, 0, 0)).rgb;
                colour += (float3(0.13, 0, -0.13) * (rnd3.z - 0.5) + (rnd3.x - 0.5) * 0.085) * _OilPaint.z;
                o.colour = float4(saturate(colour), 0.22 + layer * 0.17 + frac(rnd * 3.7) * 0.12);
                o.uv = float2(v.data.x * 0.5 + 0.5, (v.data.y * 0.5 + 0.5 + v.size.w) / 8.0);
                o.more = float2(saturate((_OilPaint.w - (layer - 1) * 0.3 - rnd * 0.2) * 14), v.data.w);
                return o;
            }

            float4 Frag(V i) : SV_Target
            {
                float4 brush = tex2D(_OilBrush, i.uv);
                clip(brush.a - 0.5);
                clip(i.more.x * 1.08 - i.uv.x);
                if (_OilProbe > 0.5)
                {
                    float id = i.more.y + 1;
                    return float4(fmod(id, 256), fmod(floor(id / 256), 256), floor(id / 65536), 255) / 255;
                }
                return float4(i.colour.rgb * (1 + (brush.r - 0.5) * 0.22), max(i.colour.a + (brush.g - 0.5) * 0.34, 0.05));
            }
            ENDCG
        }
    }
}
