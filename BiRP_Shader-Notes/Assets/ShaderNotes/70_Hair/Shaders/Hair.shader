Shader "ShaderStudy/Hair"
{
    Properties
    {
        _Color ("Colour", Color) = (0.36, 0.2, 0.1, 1)
        _Thick ("Thickness", Float) = 0.011
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            // The samples of each pixel that a strand covers: thin ones fade instead of breaking
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #define PI 3.14159265
            float4 _Color, _HairTint, _HairBack, _HairBackColor;
            float4 _HairHead, _HairSize; // middle of the head, and its three radii
            float _Thick, _HairView, _HairWind;
            // Along the strand in the normal; uv: from root to tip, side; uv2: chance, depth among the others (1 outside)
            struct appdata { float4 vertex : POSITION; float3 along : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 colour : TEXCOORD0; float cover : TEXCOORD1; };

            float3 Decode(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float3 Shown(float3 c) { c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)); return max(1.055 * pow(c, 0.416666667) - 0.055, 0); }

            float Bell(float x, float wide) { return exp(-0.5 * x * x / (wide * wide)) / (sqrt(2 * PI) * wide); }
            float Bounce(float c) { const float f0 = 0.0465; return f0 + (1 - f0) * pow(1 - saturate(c), 5); }

            // Karis's short form of Marschner: light that bounces (R), crosses (TT) and comes back out (TRT)
            float3 Strand(float3 t, float3 v, float3 l, float3 color, float rough, float open)
            {
                float st = clamp(dot(t, l), -1, 1), sv = clamp(dot(t, v), -1, 1), vl = dot(v, l);
                float cd = cos(0.5 * abs(asin(sv) - asin(st))), a = rough * rough;
                float3 lp = l - st * t, vp = v - sv * t;
                float cp = dot(lp, vp) * rsqrt(dot(lp, lp) * dot(vp, vp) + 1e-4), chp = sqrt(saturate(0.5 + 0.5 * cp)), shift = 0.035;
                float n = 1.19 / cd + 0.36 * cd;
                // R: off the scales of the outside, tilted towards the root. It has the colour of the light
                float r = Bell(st + sv + 2 * shift * chp * 1.4, a) * 0.25 * chp * Bounce(sqrt(saturate(0.5 + 0.5 * vl)));
                // TT: straight through, tinted once. Seen against the light
                float k = 1 / n, h = (1 + k * (0.6 - 0.8 * cp)) * chp;
                float f = Bounce(cd * sqrt(saturate(1 - h * h)));
                float3 tt = Bell(st + sv - shift, a * 0.5) * exp(-3.65 * cp - 3.98) * (1 - f) * (1 - f) * pow(color, 0.5 * sqrt(saturate(1 - h * h * k * k)) / cd);
                // TRT: in, off the far wall and out again, tinted twice. The second, coloured shine
                f = Bounce(cd * 0.5);
                float3 trt = Bell(st + sv - 4 * shift, a * 2) * exp(17 * cp - 16.78) * (1 - f) * (1 - f) * f * pow(color, 0.8 / cd);
                if (_HairView > 0.5 && _HairView < 1.5) return r;
                if (_HairView > 1.5 && _HairView < 2.5) return tt * open;
                if (_HairView > 2.5 && _HairView < 3.5) return trt;
                return r + tt * open + trt;
            }

            // How much hair and head there is towards a light: the head is an egg, and so is the hair around it
            float Clear(float3 p, float3 l, float outer)
            {
                float3 o = (p - _HairHead.xyz) / _HairSize.xyz, d = l / _HairSize.xyz;
                float b = dot(o, d) / dot(d, d), near = length(o + d * max(0, -b));
                float head = smoothstep(0.82, 1.02, -b > 0 ? near : 9);
                float inside = saturate(dot(normalize(o), normalize(d)) * 0.5 + 0.5);
                return head * lerp(exp(-3.2 * (1 - outer) * (1.3 - inside)), 1, 0.12) * lerp(0.35, 1, smoothstep(0, 0.65, inside));
            }

            // The light of a point of a strand. Worked out at the vertices: strands overlap many times over, and along one
            // the light changes slowly
            float3 Lit(float3 at, float3 tangent, float along, float chance, float outer)
            {
                float3 t = normalize(tangent), v = normalize(_WorldSpaceCameraPos - at), l = _WorldSpaceLightPos0.xyz, b = _HairBack.xyz, n = normalize((at - _HairHead.xyz) / (_HairSize.xyz * _HairSize.xyz));
                                float3 color = Decode(_HairTint.rgb) * (0.7 + 0.6 * chance), key = _LightColor0.rgb * 0.8, back = _HairBackColor.rgb * 0.8;
                color = lerp(color, color * 1.45 + 0.012, along * 0.6);
                float open = Clear(at, l, outer), openBack = Clear(at, b, outer), deep = lerp(0.25, 1, outer);
                float3 sky = lerp(float3(0.05, 0.05, 0.07), float3(0.16, 0.18, 0.24), n.y * 0.5 + 0.5) * deep, c;
                if (_HairView > 3.5 && _HairView < 4.5)
                {
                    // As if it were a solid thing with a highlight
                    c = color * (key * saturate(dot(n, l)) + back * saturate(dot(n, b)) + sky) + pow(saturate(dot(n, normalize(l + v))), 40) * 0.3 * key;
                    return Shown(c);
                }
                float rough = 0.3 + 0.08 * chance;
                c = Strand(t, v, l, color, rough, 1) * key * open * PI + Strand(t, v, b, color, rough, 1) * back * openBack * PI;
                if (_HairView < 0.5)
                {
                    // Light that goes from strand to strand many times: soft, and more tinted the deeper it is
                    float3 soft = normalize(n + v * 0.4 - t * dot(t, n + v * 0.4));
                    c += sqrt(color) * pow(color / max(max(color.r, color.g), color.b), 1 - open) * color * 1.1 * (key * saturate(dot(soft, l) * 0.6 + 0.4) * open + back * saturate(dot(soft, b) * 0.6 + 0.4) * openBack);
                    c += color * sky * 1.6;
                }
                return Shown(c);
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz, t = UnityObjectToWorldDir(v.along);
                float free = v.uv.x * v.uv.x, now = _Time.y;
                // Wind: slow gusts that move locks together, and a quiver of each strand
                float gust = 0.5 + 0.5 * sin(now * 0.9 + p.x * 0.5);
                p += free * _HairWind * (float3(0.16 * gust, 0, 0.05) + 0.05 * float3(sin(now * 2.3 + p.y * 1.4 + p.z), 0, cos(now * 1.9 + p.y * 1.7 + p.x)) + 0.012 * sin(now * 6 + v.uv2.x * 40));
                // A ribbon turned to the camera, never thinner than a pixel and a bit: a thinner strand covers only part of it
                float3 eye = _WorldSpaceCameraPos - p, side = normalize(cross(t, eye));
                float pixel = 2 * length(eye) / (unity_CameraProjection._m11 * _ScreenParams.y), own = _Thick * (1 - 0.75 * v.uv.x), wide = max(own, pixel * 1.2);
                o.cover = own / wide * saturate((1 - v.uv.x) * 5 + 0.15);
                p += side * v.uv.y * wide * 0.5;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.colour = float4(Lit(p, t, v.uv.x, v.uv2.x, v.uv2.y), v.uv2.x);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Dithered, or every strand would cover the same samples of a pixel
                float dither = frac(sin(dot(i.pos.xy + i.colour.a * 91, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                return float4(i.colour.rgb, saturate(i.cover * 1.2 + dither * 0.25));
            }
            ENDCG
        }
    }
}
