Shader "ShaderStudy/OceanFloat"
{
    // Something that rides the waves: the sea is only known to the graphics card, so the vertices ask it themselves
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0, 4)) = 0
        _Pivot ("Where it floats (xyz) and how far apart it touches the water (0: stays still)", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "OceanCommon.cginc"
            float4 _Color, _Pivot;
            float _Glow;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 at : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.at = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                if (_Pivot.w > 0)
                {
                    float2 p = _Pivot.xz;
                    float w = _Pivot.w;
                    float3 m = Shift(p, 1);
                    float hx = Shift(p + float2(w, 0), 1).y - Shift(p - float2(w, 0), 1).y, hz = Shift(p + float2(0, w), 1).y - Shift(p - float2(0, w), 1).y;
                    float3 up = normalize(float3(-hx, 2 * w, -hz)), x = normalize(float3(1, 0, 0) - up * up.x), z = cross(x, up), q = o.at - _Pivot.xyz;
                    o.at = _Pivot.xyz + m + x * q.x + up * q.y + z * q.z;
                    o.n = x * o.n.x + up * o.n.y + z * o.n.z;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.at, 1));
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.at), c = Decode(_Color.rgb);
                float3 light = _OceanSunColor.rgb * saturate(dot(n, _OceanSun.xyz) * 0.9 + 0.1) * 0.75 + lerp(float3(0.1, 0.13, 0.15), float3(0.32, 0.4, 0.52), n.y * 0.5 + 0.5);
                c = c * light + pow(saturate(dot(n, normalize(v + _OceanSun.xyz))), 50) * 0.25 * _OceanSunColor.rgb + c * _Glow;
                c = lerp(c, Sky(normalize(float3(-v.x, 0.02, -v.z))), 1 - exp(-pow(distance(_WorldSpaceCameraPos, i.at) / 420, 2)));
                return float4(Shown(c), 1);
            }
            ENDCG
        }
    }
}
