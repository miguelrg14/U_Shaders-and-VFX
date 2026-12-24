// The 3D scene itself. Pass 0 draws it smooth (the picture "before", the reflection) or as the toned ground that the
// strokes are laid on. Pass 1 is the shadow of the sun
Shader "Hidden/ShaderStudy/OilPlain"
{
    CGINCLUDE
    #include "OilCommon.cginc"
    struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    ENDCG

    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            float _OilUnder, _OilReveal, _OilProbe, _OilSkyPerPixel;
            sampler2D _OilReflect;

            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 clip : TEXCOORD2; float3 rest : TEXCOORD3; nointerpolation float mat : TEXCOORD4; float3 sky : TEXCOORD5; };

            V Vert(Attributes v)
            {
                V o;
                float mat = floor(v.color.r * 255 + 0.5);
                float3 p = v.vertex.xyz;
                o.rest = p;
                if (mat < 0.5) p = Turned(p);
                p = Moved(p, v.color.g, v.color.b);
                o.world = p;
                o.normal = v.normal;
                o.mat = mat;
                if (_OilMirror > 0.5) p.y = -p.y;
                o.pos = mul(_OilViewProj, float4(p, 1));
                o.clip = o.pos;
                // Under the paint and in the water the sky is worked out at the corners of the dome: its noise is dear
                o.sky = mat < 0.5 && _OilSkyPerPixel < 0.5 ? SkyColour(o.rest) : float3(0, 0, 0);
                return o;
            }

            float4 Frag(V i) : SV_Target
            {
                if (_OilMirror > 0.5) clip(i.world.y - 0.02);
                if (_OilProbe > 0.5) return float4(i.world, 1);
                float3 c;
                if (i.mat < 0.5)
                {
                    if (_OilSkyPerPixel > 0.5) c = SkyColour(i.rest);
                    else c = i.sky;
                }
                else
                {
                    float3 n = normalize(i.normal);
                    if (dot(n, _OilEye.xyz - i.world) < 0 && _OilMirror < 0.5) n = -n;
                    c = Lit(i.mat, i.world, n, SunOn(i.world + n * 0.12));
                    if (abs(i.mat - 1) < 0.5 && _OilMirror < 0.5)
                    {
                        float2 uv = i.clip.xy / i.clip.w * 0.5;
                        #if UNITY_UV_STARTS_AT_TOP
                        uv.y = -uv.y;
                        #endif
                        uv += 0.5;
                        uv.x += sin(i.world.z * 3.1 + _OilTime * 1.7) * 0.004;
                        uv.y += sin(i.world.x * 1.3 + i.world.z * 5.7 - _OilTime * 2.3) * 0.006;
                        float3 r = tex2D(_OilReflect, uv).rgb;
                        c = lerp(c, r * float3(0.9, 0.9, 0.95), 0.72);
                    }
                    c = Air(c, i.world);
                }
                if (_OilUnder > 0.5)
                {
                    // The ground of the canvas: a warm tone with a thin wash of each thing over it
                    float3 canvas = _OilGround.rgb;
                    float grain = Noise3(i.rest * 1.7);
                    float show = saturate((_OilReveal * 5 - 0.4 - grain) * 2);
                    return float4(lerp(canvas, lerp(canvas, c, i.mat < 0.5 ? 0.86 : 0.72), show), 0);
                }
                return float4(c, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            struct V { float4 pos : SV_POSITION; float depth : TEXCOORD0; };

            V Vert(Attributes v)
            {
                V o;
                float3 p = Moved(v.vertex.xyz, v.color.g * 0.3, 0);
                o.pos = mul(_OilViewProj, float4(p, 1));
                // The same numbers SunOn works out, whatever the graphics card does with depth
                o.depth = mul(_OilShadowMatrix, float4(p, 1)).z;
                return o;
            }

            float4 Frag(V i) : SV_Target { return i.depth; }
            ENDCG
        }
    }
}
