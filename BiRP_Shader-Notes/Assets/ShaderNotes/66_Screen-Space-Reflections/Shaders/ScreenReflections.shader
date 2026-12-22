Shader "Hidden/ShaderStudy/ScreenReflections"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _Reflection;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Unproject, _Direction; // 1/P00, 1/P11, P00, P11
    float4x4 _ToWorld, _ToView;
    float _Reach, _Thickness, _Refine, _Fade, _Show, _Rain, _Steps;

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

    float EyeDepth(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
    // Seen from the camera, z into the screen
    float3 ViewPosition(float2 uv) { return float3((uv * 2 - 1) * _Unproject.xy, 1) * EyeDepth(uv); }
    float2 OnScreen(float3 p) { return p.xy / p.z * _Unproject.zw * 0.5 + 0.5; }
    float GradientNoise(float2 pixel) { return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))); }

    float2 Hash(float2 p)
    {
        float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
        q += dot(q, q.yzx + 33.33);
        return frac((q.xx + q.yz) * q.zy);
    }
    float Noise(float2 p)
    {
        float2 i = floor(p), f = frac(p);
        f = f * f * (3 - 2 * f);
        return lerp(lerp(Hash(i).x, Hash(i + float2(1, 0)).x, f.x), lerp(Hash(i + float2(0, 1)).x, Hash(i + 1).x, f.x), f.y);
    }

    // 1 in a puddle, less on ground that is only damp
    float Wet(float2 p) { return lerp(0.3, 1, smoothstep(0.42, 0.56, Noise(p * 0.55) * 0.65 + Noise(p * 1.3 + 7) * 0.35)); }

    // The slope of rings that drops open on the water, each cell with a drop of its own
    float2 Rings(float2 p, float t)
    {
        float2 slope = 0, cell = floor(p);
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                float2 c = cell + float2(x, y), h = Hash(c);
                float time = t * 0.9 + h.x * 7, age = frac(time);
                float2 d = p - c - Hash(c + floor(time) * 3.1);
                float r = length(d), ring = r - age * 1.1;
                slope += d / max(r, 1e-3) * sin(ring * 34) * exp(-ring * ring * 60) * (1 - age) * (1 - age);
            }
        return slope;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: follow the reflected ray from every pixel of the ground. rgb: what it hits; a: how much to trust it
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            float4 frag(v2f i) : SV_Target
            {
                float3 p = ViewPosition(i.uvDepth);
                float3 world = mul(_ToWorld, float4(p.xy, -p.z, 1)).xyz;
                // The ground of this scene is flat at height zero, which is far more exact than an eight bit normal
                if (abs(world.y) > 0.012 || p.z > 60) return 0;
                float wet = Wet(world.xz);
                float2 slope = Rings(world.xz * 1.6, _Time.y) * 0.05 * _Rain * smoothstep(0.75, 1, wet) + (Noise(world.xz * 38) - 0.5) * 0.05 * (1 - wet);
                float3 normal = mul((float3x3)_ToView, normalize(float3(slope.x, 1, slope.y)));
                normal.z = -normal.z;
                float3 ray = reflect(normalize(p), normal);

                int steps = (int)_Steps;
                float jitter = GradientNoise(i.pos.xy), before = 0, now = 0, used = steps;
                float2 hit = 0;
                bool found = false;
                [loop] for (int k = 1; k <= 64; k++)
                {
                    if (k > steps) break;
                    // Short steps near, where a gap would show, and long ones far away
                    float t = (k - 1 + jitter) / steps;
                    now = _Reach * t * t + 0.03;
                    float3 q = p + ray * now;
                    float2 uv = OnScreen(q);
                    if (q.z < 0.1 || any(abs(uv - 0.5) > 0.5)) { used = k; break; }
                    float behind = q.z - EyeDepth(uv);
                    float thick = _Thickness + (now - before) * abs(ray.z);
                    if (behind > 0.01 && behind < thick)
                    {
                        // Went in: halve the last step until it is where the surface is
                        float a = before, b = now;
                        [loop] for (int j = 0; j < 6 && _Refine > 0.5; j++)
                        {
                            float m = (a + b) * 0.5;
                            float3 c = p + ray * m;
                            if (c.z - EyeDepth(OnScreen(c)) > 0) b = m; else a = m;
                        }
                        now = b;
                        hit = OnScreen(p + ray * b);
                        found = true;
                        used = k;
                        break;
                    }
                    before = now;
                }
                if (_Show > 1.5) return float4(lerp(float3(0.05, 0.1, 0.4), float3(1, 0.85, 0.2), used / steps), 1);
                if (!found) return 0;
                // Nothing is known past the edge of the picture: let go gently before getting there
                float2 edge = smoothstep(0, 0.14, 0.5 - abs(hit - 0.5));
                float trust = lerp(1, edge.x * edge.y * (1 - smoothstep(0.7, 1, now / _Reach)), _Fade);
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) hit.y = 1 - hit.y;
                #endif
                // Light through damp ground is spread, more the further it comes from: a blur kept in how much is trusted
                return float4(tex2Dlod(_MainTex, float4(hit, 0, 0)).rgb * trust, trust);
            }
            ENDCG
        }

        // 1: a small blur, as wide as the ground is dull
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float3 p = ViewPosition(i.uvDepth);
                float3 world = mul(_ToWorld, float4(p.xy, -p.z, 1)).xyz;
                float wide = lerp(3.2, 0.5, Wet(world.xz)) * lerp(1, 0.35, saturate(p.z / 25));
                float4 sum = 0;
                float total = 0;
                [loop] for (int k = -4; k <= 4; k++)
                {
                    float w = exp(-k * k / 8.0);
                    sum += tex2Dlod(_MainTex, float4(i.uv + _Direction.xy * k * wide, 0, 0)) * w;
                    total += w;
                }
                return sum / total;
            }
            ENDCG
        }

        // 2: over the picture, more the flatter it is looked at
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv), r = tex2D(_Reflection, i.uvDepth);
                float3 p = ViewPosition(i.uvDepth);
                float3 world = mul(_ToWorld, float4(p.xy, -p.z, 1)).xyz;
                if (_Show > 1.5) return r.a > 0 ? r : c * 0.15;
                if (_Show > 0.5) return float4(r.rgb, 1);
                if (abs(world.y) > 0.012 || p.z > 60) return c;
                float wet = Wet(world.xz), down = saturate((_WorldSpaceCameraPos.y - world.y) / length(_WorldSpaceCameraPos - world));
                float shine = (0.06 + 0.94 * pow(1 - down, 3)) * lerp(0.35, 1, wet);
                // Wet ground is darker too: light that goes in finds it harder to come out
                c.rgb *= lerp(0.85, 0.45, smoothstep(0.3, 1, wet));
                c.rgb = c.rgb * (1 - shine * r.a) + r.rgb * shine * 1.15;
                return c;
            }
            ENDCG
        }
    }
}
