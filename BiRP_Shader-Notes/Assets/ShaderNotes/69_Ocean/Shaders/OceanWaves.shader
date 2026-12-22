Shader "Hidden/ShaderStudy/OceanWaves"
{
    // A sea as the sum of 65,536 waves, added with a fast Fourier transform in pixel shaders
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        #define PI 3.14159265
        #define G 9.81
        #define N 256
        sampler2D_float _Source, _Start;
        sampler2D _Before;
        float4 _Sea; // side of the patch, wind speed, wind direction, time
        float4 _Pass; // size of the pieces joined, 1 along x or 0 along y
        float4 _Crest; // how sharp, foam from, foam lasts, seconds in the frame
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
        float2 Times(float2 a, float2 b) { return float2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x); }
        float2 Wave(int2 i) { return 2 * PI / _Sea.x * float2(i.x < N / 2 ? i.x : i.x - N, i.y < N / 2 ? i.y : i.y - N); }
        float4 At(sampler2D_float t, int2 i) { return tex2Dlod(t, float4((i + 0.5) / N, 0, 0)); }
        ENDCG

        Pass // 0: how big each wave is, by the wind (Pierson and Moskowitz), with a random start
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            uint Scramble(uint x) { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; return x ^ x >> 16; }
            float Dice(uint2 i, uint k) { return (Scramble(i.x + Scramble(i.y + Scramble(k))) >> 8) / 16777216.0; }
            float2 Start(int2 i)
            {
                float2 k = Wave(i);
                float l = length(k);
                if (l < 1e-4) return 0;
                float w = sqrt(G * l), blow = _Sea.y, step = 2 * PI / _Sea.x;
                float s = 0.0081 * G * G / pow(w, 5) * exp(-0.74 * pow(G / (blow * w), 4));
                float c = dot(k / l, float2(cos(_Sea.z), sin(_Sea.z)));
                // Along the wind most of all: the square of the cosine, and a little against it
                float d = 2 / PI * c * c * (c > 0 ? 0.93 : 0.07);
                float size = sqrt(s * d * 0.5 * sqrt(G / l) / l * step * step * 0.5);
                float2 u = float2(max(Dice(i, 1u), 1e-6), Dice(i, 2u) * 2 * PI);
                return size * sqrt(-2 * log(u.x)) * float2(cos(u.y), sin(u.y)) * 0.70710678;
            }
            float4 frag(v2f v) : SV_Target
            {
                int2 i = (int2)(v.uv * N), other = int2((N - i.x) % N, (N - i.y) % N);
                float2 b = Start(other);
                return float4(Start(i), b.x, -b.y);
            }
            ENDCG
        }

        Pass // 1: each wave where it is now. Height and both sideways shifts share one picture
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f v) : SV_Target
            {
                int2 i = (int2)(v.uv * N);
                float2 k = Wave(i);
                float l = length(k), s, c;
                sincos(sqrt(G * l) * _Sea.w, s, c);
                float4 a = At(_Start, i);
                float2 h = Times(a.xy, float2(c, s)) + Times(a.zw, float2(c, -s));
                float2 d = l > 1e-4 ? k / l : 0;
                // Each result is a real number, so two of them travel as one complex: h + i·x, and z
                float2 sx = float2(h.y, -h.x) * d.x, sz = float2(h.y, -h.x) * d.y;
                return float4(h.x - sx.y, h.y + sx.x, sz);
            }
            ENDCG
        }

        Pass // 2: one step of the transform (Stockham), which joins pieces two by two
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f v) : SV_Target
            {
                int2 i = (int2)(v.uv * N);
                int size = (int)(_Pass.x + 0.5), at = _Pass.y > 0.5 ? i.x : i.y, first = at / size * (size / 2) + at % (size / 2);
                float4 a = At(_Source, _Pass.y > 0.5 ? int2(first, i.y) : int2(i.x, first)), b = At(_Source, _Pass.y > 0.5 ? int2(first + N / 2, i.y) : int2(i.x, first + N / 2));
                float s, c;
                sincos(2 * PI * (at % size) / size, s, c);
                return a + float4(Times(b.xy, float2(c, s)), Times(b.zw, float2(c, s)));
            }
            ENDCG
        }

        Pass // 3: where each point of the sea goes: x, height, z
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f v) : SV_Target
            {
                float4 a = At(_Source, (int2)(v.uv * N));
                return float4(a.y * _Crest.x, a.x, a.z * _Crest.x, 1);
            }
            ENDCG
        }

        Pass // 4: slopes, and foam where the surface is squeezed until it folds
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f v) : SV_Target
            {
                int2 i = (int2)(v.uv * N);
                float4 r = At(_Source, int2((i.x + 1) % N, i.y)), l = At(_Source, int2((i.x + N - 1) % N, i.y)), u = At(_Source, int2(i.x, (i.y + 1) % N)), d = At(_Source, int2(i.x, (i.y + N - 1) % N));
                float k = N / (2 * _Sea.x);
                float4 x = (r - l) * k, z = (u - d) * k;
                float xx = 1 + x.y * _Crest.x, zz = 1 + z.z * _Crest.x, xz = x.z * _Crest.x, area = xx * zz - xz * xz;
                float old = tex2Dlod(_Before, float4(v.uv, 0, 0)).z, foam = saturate((_Crest.y - area) * 2.2);
                return float4(x.x / max(xx, 0.25), z.x / max(zz, 0.25), max(foam, old - _Crest.w / _Crest.z), area);
            }
            ENDCG
        }
    }
}
