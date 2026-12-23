// Puts the low picture on the screen: each of its pixels a square of whole screen pixels, moved by the part of a pixel
// that the camera could not. Optionally the look of an old screen
Shader "Hidden/ShaderStudy/PixelPresent"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _Art, _Plain;
            float4 _ArtSize, _PlainSize; // width, height, part of a pixel to move
            float4 _Screen;              // width, height, zoom, split (in screen pixels; below 0: no split)
            float _Filter;

            float3 Low(sampler2D t, float4 size, float2 pixel, out float2 at)
            {
                at = (pixel - _Screen.xy * 0.5) / _Screen.z + size.xy * 0.5 + size.zw;
                return tex2Dlod(t, float4((floor(at) + 0.5) / size.xy, 0, 0)).rgb;
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 pixel = floor(i.uv * _Screen.xy) + 0.5;
                float2 at;
                float3 c = pixel.x < _Screen.w ? Low(_Plain, _PlainSize, pixel, at) : Low(_Art, _ArtSize, pixel, at);
                if (_Filter > 0.5)
                {
                    // Dark gaps between the rows and a faint mask of three lights across
                    float row = frac(at.y);
                    c *= row < 1.0 / _Screen.z + 0.001 ? 0.78 : 1.04;
                    float k = fmod(floor(pixel.x), 3.0);
                    c *= k < 0.5 ? float3(1.07, 0.95, 0.95) : k < 1.5 ? float3(0.95, 1.07, 0.95) : float3(0.95, 0.95, 1.07);
                    float2 q = i.uv - 0.5;
                    c *= 1.02 - dot(q, q) * 0.22;
                }
                float line_ = abs(pixel.x - _Screen.w);
                if (_Screen.w >= 0 && line_ < 2.5) c = line_ < 1.5 ? float3(0.96, 0.95, 0.87) : float3(0.11, 0.09, 0.19);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
