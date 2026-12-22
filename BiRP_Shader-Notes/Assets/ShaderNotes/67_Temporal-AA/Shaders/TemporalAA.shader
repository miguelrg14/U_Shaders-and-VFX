Shader "Hidden/ShaderStudy/TemporalAA"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _History, _CameraMotionVectorsTexture;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Jitter, _Lens;
    float _Keep, _Clamp, _Reproject, _First, _ShowMotion;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvDepth : TEXCOORD1; };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = o.uvDepth = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) o.uvDepth.y = 1 - o.uvDepth.y;
        #endif
        return o;
    }

    // Brightness apart from colour: boxes around colours are tighter this way
    float3 Split(float3 c) { return float3(dot(c, float3(0.25, 0.5, 0.25)), dot(c, float3(0.5, 0, -0.5)), dot(c, float3(-0.25, 0.5, -0.25))); }
    float3 Join(float3 c) { return float3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }

    // Where what is in this pixel was a frame ago, taken from the nearest thing around it: its edges move with it
    float2 Motion(float2 uv)
    {
        float2 t = abs(_MainTex_TexelSize.xy), best = uv;
        float nearest = -1;
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                float2 q = uv + float2(x, y) * t;
                float d = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(q, 0, 0));
                #if !defined(UNITY_REVERSED_Z)
                d = 1 - d;
                #endif
                if (d > nearest) { nearest = d; best = q; }
            }
        return tex2Dlod(_CameraMotionVectorsTexture, float4(best, 0, 0)).xy;
    }

    // Five looks that make a sharper curve than one: repeated plain looks would blur a bit more every frame (Catmull-Rom)
    float3 Sharp(float2 uv)
    {
        float2 size = abs(_MainTex_TexelSize.zw), p = uv * size, c = floor(p - 0.5) + 0.5, f = p - c;
        float2 w0 = f * (-0.5 + f * (1 - 0.5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f);
        float2 w12 = w1 + w2, u0 = (c - 1) / size, u12 = (c + w2 / w12) / size, u3 = (c + 2) / size;
        float4 sum = float4(tex2Dlod(_History, float4(u12.x, u0.y, 0, 0)).rgb, 1) * (w12.x * w0.y)
                   + float4(tex2Dlod(_History, float4(u0.x, u12.y, 0, 0)).rgb, 1) * (w0.x * w12.y)
                   + float4(tex2Dlod(_History, float4(u12, 0, 0)).rgb, 1) * (w12.x * w12.y)
                   + float4(tex2Dlod(_History, float4(u3.x, u12.y, 0, 0)).rgb, 1) * (w3.x * w12.y)
                   + float4(tex2Dlod(_History, float4(u12.x, u3.y, 0, 0)).rgb, 1) * (w12.x * w3.y);
        return max(0, sum.rgb / sum.a);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: a little of this frame over all the ones before
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            float4 frag(v2f i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float3 now = Split(tex2D(_MainTex, i.uv).rgb), sum = 0, squares = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float3 c = Split(tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * t, 0, 0)).rgb);
                        sum += c;
                        squares += c * c;
                    }
                float2 motion = _Reproject > 0.5 ? Motion(i.uvDepth) : 0;
                float2 was = i.uvDepth - motion;
                if (_First > 0.5 || any(abs(was - 0.5) > 0.5)) return float4(Join(now), 1);
                float3 history = Split(Sharp(was));
                if (_Clamp > 0.5)
                {
                    // A colour unlike everything around this pixel belongs to something that is no longer here
                    float3 mean = sum / 9, wide = sqrt(max(0, squares / 9 - mean * mean)) * 1.25 + 0.002;
                    float3 off = history - mean, much = abs(off) / wide;
                    history = mean + off / max(1, max(much.x, max(much.y, much.z)));
                }
                return float4(Join(lerp(now, history, _Keep)), 1);
            }
            ENDCG
        }

        // 1: to the screen, with a lens that shows a corner of it many times larger
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv, size = abs(_MainTex_TexelSize.zw);
                float2 box = float2(0.32 * size.y / size.x, 0.32), at = (i.uvDepth - _Lens.xy) / box;
                bool lens = all(abs(at) < 0.5);
                float2 rim = (0.5 - abs(at)) * box * size;
                if (lens)
                {
                    // Whole pixels, not blended: what is being shown is the pixels
                    float2 q = (floor((_Lens.zw + at * box / 7) * size) + 0.5) / size;
                    #if UNITY_UV_STARTS_AT_TOP
                    if (_MainTex_TexelSize.y < 0) q.y = 1 - q.y;
                    #endif
                    uv = q;
                }
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                if (_ShowMotion > 0.5)
                {
                    float2 m = tex2Dlod(_CameraMotionVectorsTexture, float4(lens ? _Lens.zw + at * box / 7 : i.uvDepth, 0, 0)).xy * size;
                    c.rgb = c.rgb * 0.15 + saturate(float3(m.x, abs(m.y), -m.x) * 0.22);
                }
                if (lens && min(rim.x, rim.y) < 2) c = 1;
                float2 frame = abs(i.uvDepth - _Lens.zw) - box / 14;
                if (!lens && max(frame.x * size.x, frame.y * size.y) > 0 && max(frame.x * size.x, frame.y * size.y) < 1.5) c = 1;
                return c;
            }
            ENDCG
        }
    }
}
