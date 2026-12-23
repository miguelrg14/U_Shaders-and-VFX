// The snow is a height field in a texture, moved on by these passes. r: surface above fresh snow (m, negative in a
// print), g: snow pushed out and not yet laid down, b: snow packed in place (m), a: touched, for the decal.
// r + g + b is the amount of snow: only the ball and new snow change its sum
Shader "Hidden/ShaderStudy/SnowSim"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _Under;     // _Under: lowest point of whatever is there, above the land (r), and if it keeps snow (g)
    float4 _MainTex_TexelSize;
    float _Texel, _Push, _Reach, _Rest, _Hold, _Fill, _Clod;

    #define DEEPEST -0.22

    float4 State(float2 uv) { return tex2D(_MainTex, uv); }
    float Under(float2 uv, float surface) { return step(tex2D(_Under, uv).r, surface + 0.003); }

    // Whatever reaches below the surface presses it down to where it is. Part is packed, the rest is pushed out
    float4 Press(v2f_img i) : SV_Target
    {
        float4 s = State(i.uv);
        float4 u = tex2D(_Under, i.uv);
        float to = max(u.r, DEEPEST);
        float gone = max(0.0, s.r - to);
        if (gone > 0.0)
        {
            s.r -= gone;
            if (u.g < 0.5) { s.g += gone * _Push; s.b += gone * (1.0 - _Push); }
        }
        if (u.r < -0.012) s.a = 1.0;
        return s;
    }

    // Snow under something walks sideways, a few texels at a time, until it comes out: that is the rim.
    // Every texel gives an eighth of what it has to eight others, so nothing is made or lost
    float4 Spread(v2f_img i) : SV_Target
    {
        static const float2 to[8] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1), float2(0.7, 0.7), float2(-0.7, 0.7), float2(0.7, -0.7), float2(-0.7, -0.7) };
        float4 s = State(i.uv);
        float came = 0;
        for (int k = 0; k < 8; k++)
        {
            float2 o = floor(to[k] * _Reach + 0.5) * _MainTex_TexelSize.xy;
            came += State(i.uv - o).g;
        }
        came *= 0.125;
        if (Under(i.uv, s.r) > 0.5) s.g = came;
        else { s.r += came; s.g = 0.0; }
        return s;
    }

    // Slopes steeper than the angle of rest give snow to the neighbour below. Packed snow holds steeper walls.
    // Both sides of a pair work out the same flow with opposite signs
    float4 Slide(v2f_img i) : SV_Target
    {
        float4 s = State(i.uv);
        float mine = Under(i.uv, s.r);
        float flow = 0;
        [unroll] for (int y = -1; y <= 1; y++)
        [unroll] for (int x = -1; x <= 1; x++)
        {
            if (x == 0 && y == 0) continue;
            float2 uv = i.uv + float2(x, y) * _MainTex_TexelSize.xy;
            float4 n = State(uv);
            float d = n.r - s.r;
            float packed = d > 0.0 ? n.b : s.b;
            // Snow breaks in clods: the slope that holds is not the same everywhere. It belongs to the pair
            float2 pair = floor((i.uv + uv) * 0.5 / _MainTex_TexelSize.xy * 0.5);
            float clod = 1.0 - _Clod * 0.5 + _Clod * frac(sin(dot(pair, float2(12.9898, 78.233))) * 43758.5453);
            float limit = lerp(_Rest, _Hold, smoothstep(0.004, 0.02, packed)) * clod * _Texel * length(float2(x, y));
            float over = sign(d) * max(0.0, abs(d) - limit);
            // Nothing slides into the place where something is standing
            float taken = d > 0.0 ? mine : Under(uv, n.r);
            flow += over * (1.0 - taken);
        }
        s.r += flow * 0.11;
        return s;
    }

    // New snow: it settles in the hollows first and rounds off what stands out
    float4 Fill(v2f_img i) : SV_Target
    {
        float4 s = State(i.uv);
        float2 t = _MainTex_TexelSize.xy * 2.0;
        float round1 = (State(i.uv + float2(t.x, 0)).r + State(i.uv - float2(t.x, 0)).r + State(i.uv + float2(0, t.y)).r + State(i.uv - float2(0, t.y)).r) * 0.25;
        s.r = lerp(s.r, round1, saturate(_Fill * 60.0));
        s.r = s.r < 0.0 ? min(0.0, s.r + _Fill) : max(0.0, s.r - _Fill * 0.35);
        s.b = max(0.0, s.b - _Fill);
        s.a = saturate(s.a - _Fill * 12.0);
        return s;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Press
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Spread
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Slide
            #pragma target 3.0
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fill
            #pragma target 3.0
            ENDCG }
    }
}
