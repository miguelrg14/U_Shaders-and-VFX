// Planet surface: lit with the Standard model, albedo from vertex colours.
Shader "Custom/PlanetSurface"
{
    Properties
    {
        _Glossiness ("Smoothness", Range(0, 1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        half _Glossiness;

        struct Input
        {
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = IN.color.rgb;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    // Fallback provides the ShadowCaster pass, which also writes the camera depth texture.
    FallBack "Diffuse"
}
