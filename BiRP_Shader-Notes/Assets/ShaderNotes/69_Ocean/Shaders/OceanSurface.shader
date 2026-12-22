Shader "ShaderStudy/OceanSurface"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "OceanCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; float2 still : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                // Rings around the camera, wider with distance: what is far moves with the mean of its waves
                float2 xz = v.vertex.xz + _WorldSpaceCameraPos.xz;
                float gap = v.vertex.y, far = length(v.vertex.xz);
                float3 s = _OceanView > 4.5 ? 0 : Shift(xz, max(0, log2(gap * 256 / _OceanSide)));
                o.still = xz;
                o.at = float3(xz.x + s.x, s.y, xz.y + s.z);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.at, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.at;
                float far = length(v);
                v /= far;
                float2 uv = i.still / _OceanSide;
                float4 s = tex2D(_OceanSlope, uv);
                // The same waves again, small, turned and quicker to the eye
                float2 small = float2(uv.x * 4.1 - uv.y * 2.9, uv.x * 2.9 + uv.y * 4.1);
                float4 t = tex2D(_OceanSlope, small);
                float2 slope = s.xy + float2(t.x * 0.82 + t.y * 0.58, -t.x * 0.58 + t.y * 0.82) * 0.4;
                if (_OceanView > 2.5 && _OceanView < 3.5) slope = s.xy;
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                if (_OceanView > 0.5 && _OceanView < 1.5) return float4(saturate(0.5 + i.at.y * 0.22).xxx * float3(0.75, 0.95, 1), 1);
                if (_OceanView > 1.5 && _OceanView < 2.5) return float4(s.w < 1 ? lerp(float3(1, 0.25, 0.1), float3(0.9, 0.9, 0.88), saturate(s.w)) : lerp(float3(0.9, 0.9, 0.88), float3(0.1, 0.35, 0.8), saturate((s.w - 1) * 1.5)), 1);
                float nv = saturate(dot(n, v)), wide = saturate(far / 260);
                float fresnel = 0.02 + 0.98 * pow(1 - nv, 5) / (1 + 2.2 * wide);
                float3 r = reflect(-v, n);
                r.y = abs(r.y);
                float3 l = _OceanSun.xyz, sky = Sky(normalize(r + float3(0, 0.12 * wide, 0)));
                // Inside: deep blue, and green where the sun crosses a crest
                float crest = saturate(i.at.y * 0.35 + 0.35);
                float3 water = float3(0.006, 0.05, 0.075) + float3(0.03, 0.2, 0.17) * crest * (0.35 + 1.6 * pow(saturate(dot(v, -normalize(l + n * 0.45))), 3)) * _OceanSunColor.rgb * 0.5;
                float3 h = normalize(l + v);
                float a = lerp(0.0016, 0.03, wide), nh = saturate(dot(n, h)), d = nh * nh * (a - 1) + 1;
                float3 c = lerp(water, sky, fresnel) + _OceanSunColor.rgb * min(a / (PI * d * d), 90) * (0.02 + 0.98 * pow(1 - saturate(dot(l, h)), 5)) * saturate(l.y * 4) * 0.35;
                // Foam breaks into holes as it fades
                float holes = tex2D(_OceanNoise, i.still * 0.11).r * 0.55 + tex2D(_OceanNoise, i.still * 0.47 + 0.3).r * 0.45;
                float foam = smoothstep(holes * 0.85, holes * 0.85 + 0.3, s.z * 1.15) * _OceanFoam;
                c = lerp(c, float3(0.62, 0.66, 0.7) + _OceanSunColor.rgb * 0.3 * saturate(dot(n, l) + 0.3), foam * 0.92);
                c = lerp(c, Sky(normalize(float3(-v.x, 0.02, -v.z))), 1 - exp(-pow(far / 420, 2)));
                return float4(Shown(c), 1);
            }
            ENDCG
        }
    }
}
