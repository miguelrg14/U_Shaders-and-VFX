#ifndef PI
#define PI 3.14159265
#endif
// The most curved that the table goes: a ball of 2.5 mm
#define MOST_CURVED 0.4

// Light that comes out at a distance in mm from where it came in, as six bells (d'Eon and Luebke, GPU Gems 3)
float3 Bells(float d2, float3 a, float3 b, float3 c, float3 d, float3 e, float3 f)
{
    return a * exp(-d2 / (2 * 0.0064)) + b * exp(-d2 / (2 * 0.0484)) + c * exp(-d2 / (2 * 0.187)) + d * exp(-d2 / (2 * 0.567)) + e * exp(-d2 / (2 * 1.99)) + f * exp(-d2 / (2 * 7.41));
}

float3 Profile(float mm)
{
    #define BELL(v) (1 / (2 * PI * v))
    return Bells(mm * mm, float3(0.233, 0.455, 0.649) * BELL(0.0064), float3(0.1, 0.336, 0.344) * BELL(0.0484), float3(0.118, 0.198, 0) * BELL(0.187),
                 float3(0.113, 0.007, 0.007) * BELL(0.567), float3(0.358, 0.004, 0) * BELL(1.99), float3(0.078, 0, 0) * BELL(7.41));
}

// Light that crosses so many mm of skin (Jimenez et al. 2010)
float3 Through(float mm)
{
    float d = -mm * mm;
    return float3(0.233, 0.455, 0.649) * exp(d / 0.0064) + float3(0.1, 0.336, 0.344) * exp(d / 0.0484) + float3(0.118, 0.198, 0) * exp(d / 0.187)
         + float3(0.113, 0.007, 0.007) * exp(d / 0.567) + float3(0.358, 0.004, 0) * exp(d / 1.99) + float3(0.078, 0, 0) * exp(d / 7.41);
}

float3 Decode(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 Shown(float3 c) { c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)); return max(1.055 * pow(c, 0.416666667) - 0.055, 0); }
