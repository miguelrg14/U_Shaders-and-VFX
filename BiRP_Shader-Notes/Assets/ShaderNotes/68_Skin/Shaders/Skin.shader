Shader "ShaderStudy/Skin"
{
    // Vertex colour of the skin: red is how thick the head is there, green how curved, blue how much of the room it sees, alpha the
    // colour of lips and ears. Of brows and lashes, red is how much of their colour each hair takes
    Properties
    {
        _Color ("Colour", Color) = (0.86, 0.66, 0.56, 1)
        _Flush ("Colour of lips and ears", Color) = (0.72, 0.36, 0.33, 1)
        _Kind ("0 skin, 1 eye, 2 brow", Float) = 0
        [Toggle] _Scalp ("Hair grows on it", Float) = 0
        _Oily ("Oily", Range(0, 1)) = 0.5
        // Brows and lashes are blended over the skin: source 5, destination 10, no depth written
        [HideInInspector] _From ("", Float) = 1
        [HideInInspector] _To ("", Float) = 0
        [HideInInspector] _Depth ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend [_From] [_To]
            ZWrite [_Depth]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "SkinCommon.cginc"
            float4 _Color, _Flush, _SkinBack, _HairTint, _HairMiddle, _HairRadii, _SkinBackColor;
            float _Kind, _Oily, _Scalp, _SkinView, _SkinLut, _SkinThrough;
            float4 _SkinFill;
            sampler2D _SkinTable;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float3 aside : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 at : TEXCOORD1; float3 local : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) float cover : TEXCOORD4; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.at = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.local = v.vertex.xyz;
                o.color = v.color;
                TRANSFER_SHADOW(o)
                o.cover = 1;
                // A hair of a brow or a lash thinner than a pixel is drawn a pixel wide and let through in the same measure
                if (_Kind > 1.5 && dot(v.aside, v.aside) > 0)
                {
                    float3 aside = mul((float3x3)unity_ObjectToWorld, v.aside), middle = o.at - aside;
                    float wide = 2 * length(aside), pixel = 2 * length(_WorldSpaceCameraPos - middle) / (unity_CameraProjection._m11 * _ScreenParams.y);
                    float drawn = max(wide, pixel * 1.1);
                    o.cover = wide / drawn;
                    o.at = middle + aside * (drawn / wide);
                    o.pos = mul(UNITY_MATRIX_VP, float4(o.at, 1));
                }
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + 1), f.x), f.y), f.z);
            }
            // The slope of the same noise, from the same eight corners
            float3 Slope(float3 p)
            {
                float3 i = floor(p), f = frac(p), d = 6 * f * (1 - f); f = f * f * (3 - 2 * f);
                float a = Hash(i), b = Hash(i + float3(1, 0, 0)), c = Hash(i + float3(0, 1, 0)), e = Hash(i + float3(1, 1, 0));
                float g = Hash(i + float3(0, 0, 1)), h = Hash(i + float3(1, 0, 1)), k = Hash(i + float3(0, 1, 1)), m = Hash(i + 1);
                return d * float3(lerp(lerp(b - a, e - c, f.y), lerp(h - g, m - k, f.y), f.z),
                                  lerp(lerp(c - a, e - b, f.x), lerp(k - g, m - h, f.x), f.z),
                                  lerp(lerp(g - a, h - b, f.x), lerp(k - c, m - e, f.x), f.y));
            }
            float Lobe(float nh, float a) { a *= a; float d = nh * nh * (a - 1) + 1; return a / (PI * d * d); }

            float3 Shine(float3 n, float3 v, float3 l, float oily, float curved)
            {
                float3 h = normalize(l + v);
                float nl = saturate(dot(n, l)), nv = saturate(dot(n, v)) + 1e-3, nh = saturate(dot(n, h)), f = 0.028 + 0.972 * pow(1 - saturate(dot(l, h)), 5);
                // Two layers: a wide one, and a narrow one where the skin is oily
                // On a sharp ridge the narrow one would draw a thin bright line
                float d = lerp(Lobe(nh, 0.42), Lobe(nh, 0.17), (0.12 + 0.3 * oily) * saturate(1 - curved * 3)), k = 0.15;
                return d * f * nl / (4 * lerp(k, 1, nl) * lerp(k, 1, nv));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.at), l = _WorldSpaceLightPos0.xyz, b = _SkinBack.xyz;
                float open = i.color.b, shadow = SHADOW_ATTENUATION(i);
                float3 key = _LightColor0.rgb * 0.55, back = _SkinBackColor.rgb * 0.55, sky = lerp(float3(0.05, 0.05, 0.065), float3(0.13, 0.15, 0.2), n.y * 0.5 + 0.5) * open;
                if (_Kind > 0.5)
                {
                    float3 c = _Kind > 1.5 ? Decode(_Color.rgb) * i.color.r : i.color.rgb;
                    // An eye has a warm grey light of the room, and in the shadow of the lamp still a little of it, so that its colour shows
                    float3 room = _Kind < 1.5 ? float3(0.25, 0.22, 0.2) + key * 0.14 * saturate(dot(n, v)) : sky / max(open, 0.1);
                    float3 lit = c * (key * saturate(dot(n, l)) * shadow + back * saturate(dot(n, b)) + room);
                    if (_Kind < 1.5) lit += pow(saturate(dot(n, normalize(l + v))), 900) * 14 * key + pow(saturate(dot(n, normalize(b + v))), 500) * 3 * back + 0.05 * pow(1 - saturate(dot(n, v)), 4);
                    return float4(Shown(_SkinView > 0.5 ? c * 0.1 : lit), saturate(i.cover * 1.25));
                }
                float mm = i.color.r * 40, curved = i.color.g * MOST_CURVED;
                // Pores: only seen in the shine, since the light inside blurs them
                float3 p = i.local * 95;
                float fade = saturate(1.6 - length(fwidth(p)) * 1.4);
                float3 bump = Slope(p) * 0.6;
                float3 rough = normalize(n - UnityObjectToWorldDir(bump) * 0.09 * fade);
                float3 flesh = lerp(Decode(_Color.rgb), Decode(_Flush.rgb), i.color.a) * (0.93 + 0.14 * Noise(i.local * 5));

                if (_Scalp > 0.5)
                {
                    // Roots darken the skin, up to the same line where strands begin
                    float3 q = (i.local - _HairMiddle.xyz) / _HairRadii.xyz;
                    // The same line as in HairStrands.Scalp
                    float ax = min(abs(q.x), 1);
                    float front = 0.47 - 0.035 * exp(-q.x * q.x / 0.012) - 0.3 * ax * ax * ax + 0.012 * sin(q.x * 23) + 0.008 * sin(q.x * 57);
                    float side = lerp(-0.62, -0.05, saturate((q.z + 0.6) / 0.7));
                    float hairline = lerp(side, front, smoothstep(0, 1, saturate((q.z - 0.15) / 0.6)));
                    flesh = lerp(flesh, Decode(_HairTint.rgb) * 0.5 + flesh * 0.12, smoothstep(-0.015, 0.13, q.y - hairline) * 0.85 * step(abs(q.x), 1.04));
                }
                // Creases, nostrils and the edges of the lids see little of the room and stay dark under the lamp too
                flesh *= lerp(0.4, 1, saturate(open * 1.8));
                float3 soft = _SkinLut > 0.5 ? tex2D(_SkinTable, float2(dot(n, l) * 0.5 + 0.5, i.color.g)).rgb : saturate(dot(n, l)).xxx;
                float3 softBack = _SkinLut > 0.5 ? tex2D(_SkinTable, float2(dot(n, b) * 0.5 + 0.5, i.color.g)).rgb : saturate(dot(n, b)).xxx;
                // Red gets further into a shadow than the rest
                float3 edge = _SkinLut > 0.5 ? float3(sqrt(shadow), shadow, shadow) : shadow.xxx;
                // A broad light from where one looks, which softens the shadows of the lamp
                float3 diffuse = key * soft * edge + back * softBack * open + sky + _SkinFill.rgb * (0.45 + 0.55 * saturate(dot(n, v))) * open;
                float3 cross = 0.24 * lerp(0.25, 1, open) * _SkinThrough * smoothstep(1, 0.75, i.color.r) * Through(mm * 0.08) * (key * saturate(0.3 - dot(n, l)) + back * saturate(0.3 - dot(n, b)));
                // The lamp behind casts no shadow map: the head hides it from the face, or it would draw bright lines on nose and brows
                float hidden = 0.85 * smoothstep(0.3, 0.75, i.local.z);
                float3 shine = (Shine(rough, v, l, _Oily, i.color.g) * key * shadow + Shine(rough, v, b, _Oily, i.color.g) * back * open * 0.5 * (1 - hidden)) * PI;
                if (_SkinView > 3.5) return float4(Shown(cross * 5), 1);
                if (_SkinView > 2.5) return float4(Shown(shine), 1);
                if (_SkinView > 1.5) return float4(lerp(float3(0.05, 0.1, 0.25), float3(1, 0.55, 0.15), saturate(i.color.g * 1.4)) * (0.4 + 0.6 * open), 1);
                if (_SkinView > 0.5) return float4(Shown(diffuse * 0.8), 1);
                return float4(Shown(flesh * diffuse + sqrt(flesh) * cross + shine + sky * 0.12 * pow(1 - saturate(dot(n, v)), 4)), 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
