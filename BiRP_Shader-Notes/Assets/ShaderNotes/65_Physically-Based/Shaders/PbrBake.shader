Shader "Hidden/ShaderStudy/PbrBake"
{
    // Sums done once, when the scene loads, so that a pixel only has to look them up
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "PbrCommon.cginc"
        float4 _Face; // which side of the cube, and the roughness it is for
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
        float3 Direction(float2 uv)
        {
            float2 p = uv * 2 - 1;
            p.y = -p.y;
            float3 d = _Face.x < 0.5 ? float3(1, p.y, -p.x) : _Face.x < 1.5 ? float3(-1, p.y, p.x) : _Face.x < 2.5 ? float3(p.x, 1, -p.y) : _Face.x < 3.5 ? float3(p.x, -1, p.y) : _Face.x < 4.5 ? float3(p.x, p.y, 1) : float3(-p.x, p.y, -1);
            return normalize(d);
        }
        ENDCG

        // 0: what a surface of a given roughness sees of the room, looking along each direction
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float3 n = Direction(i.uv);
                if (_Face.y < 0.01) return float4(Room(n), 1);
                float3 sum = 0;
                float total = 0, a = _Face.y * _Face.y;
                for (uint k = 0; k < 512u; k++)
                {
                    float3 h = Around(Facet(Spread(k, 512u), a), n), l = reflect(-n, h);
                    float nl = dot(n, l);
                    if (nl <= 0) continue;
                    sum += Room(l) * nl;
                    total += nl;
                }
                return float4(sum / total, 1);
            }
            ENDCG
        }

        // 1: all the light that reaches a matt surface facing each way
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float3 n = Direction(i.uv), sum = 0;
                for (uint k = 0; k < 1024u; k++)
                {
                    float2 u = Spread(k, 1024u);
                    float f = u.x * 2 * PI, s = sqrt(u.y);
                    sum += Room(Around(float3(cos(f) * s, sin(f) * s, sqrt(1 - u.y)), n));
                }
                return float4(sum / 1024, 1);
            }
            ENDCG
        }

        // 2: how much a surface sends back in all, by angle and roughness: x times f0, plus y (Karis)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float nv = max(i.uv.x, 0.002), a = max(i.uv.y * i.uv.y, 0.002);
                float3 v = float3(sqrt(1 - nv * nv), 0, nv);
                float2 sum = 0;
                for (uint k = 0; k < 512u; k++)
                {
                    float3 h = Facet(Spread(k, 512u), a), l = 2 * dot(v, h) * h - v;
                    float nl = l.z, nh = saturate(h.z), vh = saturate(dot(v, h));
                    if (nl <= 0) continue;
                    float g = Visibility(nl, nv, a) * 4 * nl * vh / nh, f = pow(1 - vh, 5);
                    sum += float2((1 - f) * g, f * g);
                }
                return float4(sum / 512, 0, 1);
            }
            ENDCG
        }
    }
}
