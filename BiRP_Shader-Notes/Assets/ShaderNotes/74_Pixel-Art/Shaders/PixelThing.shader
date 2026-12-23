// Draws the island into the low picture, without choosing any colour: which material, how much light, how much lamp,
// which object, and the normal and depth that the lines are drawn from. Pass 1 is the shadow of the sun
Shader "Hidden/ShaderStudy/PixelThing"
{
    CGINCLUDE
    #include "UnityCG.cginc"

    float4 _PixRight, _PixUp, _PixForward, _PixEye;
    float4 _PixSun, _PixSunX, _PixSunY, _PixLow;
    float4 _PixLamps[8];
    float _PixTime, _PixMirror, _PixDusk;
    sampler2D _PixShadow, _PixReflect0;

    struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };

    float3 Place(Attributes v)
    {
        float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
        // The wind: what is higher up in a tree moves more
        float w = v.color.b * (sin(_PixTime * 1.9 - p.x * 0.6 + p.z * 0.4) * 0.6 + 0.4 * sin(_PixTime * 4.3 + p.x * 2.0));
        p.x += w * 0.22;
        p.z += w * 0.05;
        return p;
    }

    float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
    float Noise(float2 p)
    {
        float2 i = floor(p), f = frac(p);
        f = f * f * (3 - 2 * f);
        return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
    }

    // Where a point of the world falls on the map of the sun, and how far along its rays
    float3 SunAt(float3 p)
    {
        return float3(dot(p, _PixSunX.xyz) / _PixSunX.w + 0.5, dot(p, _PixSunY.xyz) / _PixSunY.w + 0.5, 0.5 - dot(p, _PixSun.xyz) / 60.0);
    }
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

            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 data : TEXCOORD2; float4 screen : TEXCOORD3; };
            struct Out { float4 a : SV_Target0; float4 b : SV_Target1; };

            V Vert(Attributes v)
            {
                V o;
                float3 p = Place(v);
                o.world = p;
                o.normal = UnityObjectToWorldNormal(v.normal);
                // Mirrored meshes turn their triangles inside out, and so their normals
                float3 x = unity_ObjectToWorld._m00_m10_m20, y = unity_ObjectToWorld._m01_m11_m21, z = unity_ObjectToWorld._m02_m12_m22;
                if (dot(cross(x, y), z) < 0) o.normal = -o.normal;
                if (_PixMirror > 0.5) p.y = -p.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.screen = ComputeScreenPos(o.pos);
                o.data = v.color;
                return o;
            }

            float Shadowed(float3 p, float3 n)
            {
                float3 at = SunAt(p + n * 0.09);
                return tex2Dlod(_PixShadow, float4(at.xy, 0, 0)).r < at.z - 0.0022 ? 1 : 0;
            }

            Out Frag(V i)
            {
                float3 p = i.world, n = normalize(i.normal);
                float m = floor(i.data.r * 255 + 0.5), id = i.data.g;
                if (_PixMirror > 0.5) clip(p.y - 0.03);
                if (dot(n, _PixForward.xyz) > 0 && _PixMirror < 0.5) n = -n;

                float ndl = max(0, dot(n, _PixSun.xyz));
                float sun = ndl * (1 - Shadowed(p, n));
                // Clouds pass over: their shadow has a hard edge
                float cloud = Noise(p.xz * 0.16 + float2(_PixTime * 0.09, _PixTime * 0.03)) * 0.7 + Noise(p.xz * 0.47 + float2(_PixTime * 0.25, 0)) * 0.3;
                if (cloud > 0.64) sun *= 0.35;
                float s = 1.0 + 0.3 * n.y + 2.0 * sun;

                float t = _PixTime;
                if (m == 2) // grass: tufts and patches
                {
                    float h = Hash(floor(p.xz * 4.2));
                    if (h > 0.955) s += 1; else if (h < 0.035) s -= 0.8;
                    if (Noise(p.xz * 0.9 + 3) > 0.66) s -= 0.55;
                }
                else if (m == 3) // rock: layers
                {
                    float l = frac(p.y * 1.5 + Noise(p.xz * 1.3) * 0.7);
                    if (l < 0.13) s -= 0.8; else if (l > 0.9) s += 0.6;
                    // Blocks broken off along the face
                    float block = Noise(float2((p.x + p.z * 0.6) * 1.7, p.y * 0.8));
                    if (block > 0.66) s -= 0.9; else if (block < 0.25) s += 0.7;
                }
                else if (m == 4) { if (Hash(floor(p.xz * 6)) > 0.88) s -= 0.9; }
                else if (m == 13 || m == 14) { if (frac(p.y * 3.6) < 0.28) s -= 0.9; }
                else if (m == 15) // stone courses
                {
                    float row = floor(p.y * 4.5);
                    if (frac(p.y * 4.5) < 0.22 || frac((p.x + p.z) * 2.2 + row * 0.5) < 0.12) s -= 0.7;
                }
                else if (m == 12) { if (frac((p.x + p.z) * 3.3) < 0.2) s -= 0.6; }
                else if (m == 16 || m == 17 || m == 18) // leaves
                {
                    float h = Hash(floor(float2(p.x + p.y * 0.3, p.y + p.z * 0.5) * 5));
                    if (h > 0.86) s += 0.9; else if (h < 0.13) s -= 0.8;
                }
                else if (m == 32) { if (frac(p.y * 8) < 0.3) s -= 0.7; }
                else if (m == 5 || m == 6)
                {
                    if (n.y < 0.5) // the cut side of the block of sea
                    {
                        s = m == 6 ? 2.0 : 2.0 - saturate(-p.y) * 1.2;
                        if (m == 6 && p.y > -0.09) s = 3.6;
                    }
                    else
                    {
                        // Distance to the cliff, the same outline the island is built from
                        float2 q = p.xz / float2(7.4, 5.4);
                        float a = atan2(q.y, q.x), shore = 1 + 0.07 * sin(3 * a + 1) + 0.05 * sin(5 * a + 4) + 0.03 * sin(11 * a);
                        float d = (length(q) - shore * 1.03) * 6.0;
                        float fall = length((p.xz - float2(0.8, -6.0)) * float2(1, 1.5));
                        m = d + 0.35 * sin(a * 9) < 1.5 ? 6 : 5;
                        s = 2.0;
                        // The reflection, shaken in steps and broken by lines of water. Lines and dashes follow
                        // the screen, not the compass: across is along the view's right, away is into the picture
                        float2 ahead = normalize(_PixForward.xz);
                        float across = dot(p.xz, _PixRight.xz), away = dot(p.xz, ahead);
                        float2 uv = i.screen.xy / i.screen.w;
                        uv.x += floor(sin(away * 7 + across * 0.6 + t * 2.7) * 1.3 + 0.5) / _PixLow.x;
                        float4 r = tex2Dlod(_PixReflect0, float4(uv, 0, 0));
                        float rm = floor(r.r * 255 + 0.5);
                        float2 dash = float2(floor(across * 1.1 + t * 0.35 + Hash(floor(away * 3.2)) * 9), floor(away * 3.2));
                        if (rm > 0.5 && frac(away * 1.9 + t * 0.35) > 0.3 + saturate(d * 0.2) && Hash(float2(floor(across * 1.6 + away * 5), floor(away * 3.2))) < 0.85) { m = rm; s = max(1, r.g * 4 - 0.8); id = r.a; }
                        else if (Hash(dash) > 0.9) s = 3;
                        if (cloud > 0.64) s -= 0.55;
                        bool foam = d < 0.17 + 0.08 * sin(a * 23 + t * 2.2);
                        float ring = frac(t * 0.22);
                        foam = foam || (abs(d - 0.35 - ring * 0.9) < 0.06 && Noise(p.xz * 2.3 + floor(t * 0.22) * 7) > 0.35 + ring * 0.4);
                        foam = foam || (fall < 1.9 && abs(frac(fall * 1.5 - t * 0.9) - 0.5) < 0.17 && Noise(p.xz * 3 + t) > 0.3) || fall < 0.65;
                        if (foam) { m = 7; s = 3; }
                    }
                }
                else if (m == 8) // the stream runs towards us
                {
                    float2 c = float2(floor(p.x * 8), floor((p.z + t * 1.6 + Hash(floor(p.x * 8)) * 3) * 2.4));
                    s = Hash(c) > 0.76 ? 4 : 3 - (1 - step(0.001, sun));
                }
                else if (m == 9) // the fall: streaks that drop
                {
                    float column = floor(p.x * 8);
                    float l = frac(p.y * 0.8 + p.z * 0.4 + t * 1.5 + Hash(column) * 5);
                    s = 2.4 + (l < 0.3 ? 1.6 : 0) - (Hash(column + 3) > 0.7 ? 0.7 : 0);
                    if (p.y < 0.35 + 0.2 * Hash(column + floor(t * 8))) { m = 7; s = 3; }
                }
                else if (m == 31) s = 2.2 + saturate(n.y + ndl) * 1.4;
                else if (m == 20 || m == 29) s = max(s, 2.6 + step(0.3, ndl) * 0.6);
                else if (m == 33 || m == 34 || m == 35) s = max(s, 2);

                float lamp = 0;
                if (_PixDusk > 0.5)
                {
                    for (int k = 0; k < 7; k++)
                    {
                        float3 d = _PixLamps[k].xyz - p;
                        float far = length(d), near = saturate(1 - far / _PixLamps[k].w);
                        lamp = max(lamp, near * saturate(dot(n, d / max(far, 0.01)) * 1.5 + 0.55));
                    }
                    if (m == 21 || m == 22) { lamp = 0; s = 3; }
                    if (m == 5 || m == 6) lamp *= 0.75;
                }
                else if (m == 22) s = max(s, 2);

                Out o;
                o.a = float4(m / 255.0, saturate(s / 4), lamp, id);
                float3 eye = float3(dot(n, _PixRight.xyz), dot(n, _PixUp.xyz), -dot(n, _PixForward.xyz));
                o.b = float4(eye, dot(i.world - _PixEye.xyz, _PixForward.xyz));
                return o;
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
                float3 at = SunAt(Place(v));
                float2 xy = at.xy * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                xy.y = -xy.y;
                #endif
                #if defined(UNITY_REVERSED_Z)
                float z = 1 - at.z;
                #else
                float z = at.z * 2 - 1;
                #endif
                o.pos = float4(xy, z, 1);
                o.depth = at.z;
                return o;
            }

            float4 Frag(V i) : SV_Target { return i.depth; }
            ENDCG
        }
    }
}
