using UnityEngine;

namespace ShaderStudy
{
    /// <summary> What each thing is made of; it says which pair of colours of the palette it takes </summary>
    public enum OilMat
    {
        Sky, Water, Grass, Wheat, Earth, Cream, Ochre, Rose, RoofRed, RoofSlate, Stone, Poplar, Tree, Wood, Sail, RedPaint,
        BluePaint, Hill, FarHill, LitWindow, DarkWindow, Poppy, Smoke, Cloth, Skin, Reed, White, Willow
    }

    /// <summary> An hour of the day as a painter's palette: a colour in the light and one in shadow for each material, and the sky </summary>
    public sealed class OilPalette
    {
        public Color[] lit = new Color[28], shade = new Color[28];
        public Color skyLow, skyMid, skyHigh, glow, cloudLit, cloudShade, haze, ground;
        public Vector3 sun, glowWay;

        static Color C(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        void Set(OilMat m, int light, int shadow) { lit[(int)m] = C(light); shade[(int)m] = C(shadow); }

        public static OilPalette Sunset()
        {
            var p = new OilPalette
            {
                skyLow = C(0xF6BF86), skyMid = C(0xC3A7B4), skyHigh = C(0x4F6FA8), glow = C(0xFFE09A),
                cloudLit = C(0xFFD4A6), cloudShade = C(0x8B7399), haze = C(0xB7A0B4), ground = C(0xA8704C),
                sun = new Vector3(0.74f, 0.40f, -0.50f).normalized, glowWay = new Vector3(0.50f, 0.085f, 0.86f).normalized
            };
            p.Set(OilMat.Water, 0x8593AE, 0x3D5377);
            p.Set(OilMat.Grass, 0xA9A84C, 0x3F5F55);
            p.Set(OilMat.Wheat, 0xF0BD55, 0x97683F);
            p.Set(OilMat.Earth, 0xD8A172, 0x74526A);
            p.Set(OilMat.Cream, 0xFFE3B0, 0x96859F);
            p.Set(OilMat.Ochre, 0xF2AE55, 0x8A5E68);
            p.Set(OilMat.Rose, 0xF09A80, 0x855A7E);
            p.Set(OilMat.RoofRed, 0xD9603C, 0x6E3A52);
            p.Set(OilMat.RoofSlate, 0x8C87A6, 0x45476E);
            p.Set(OilMat.Stone, 0xD9BC98, 0x66607F);
            p.Set(OilMat.Poplar, 0x8D9340, 0x243F49);
            p.Set(OilMat.Tree, 0xA6A045, 0x2F5049);
            p.Set(OilMat.Wood, 0xA56A45, 0x46324A);
            p.Set(OilMat.Sail, 0xFFEBC4, 0xA58A9C);
            p.Set(OilMat.RedPaint, 0xE4572E, 0x7C2F45);
            p.Set(OilMat.BluePaint, 0x4C86A8, 0x2B416A);
            p.Set(OilMat.Hill, 0x8F9168, 0x4B5F7C);
            p.Set(OilMat.FarHill, 0xA692A6, 0x6B7099);
            p.Set(OilMat.LitWindow, 0xFFD36B, 0xF0A548);
            p.Set(OilMat.DarkWindow, 0x6E6485, 0x3C3A5C);
            p.Set(OilMat.Poppy, 0xF24A2C, 0xA02C3C);
            p.Set(OilMat.Smoke, 0xD9C2BC, 0x897C9A);
            p.Set(OilMat.Cloth, 0x45689E, 0x2C355F);
            p.Set(OilMat.Skin, 0xF0B48C, 0x96646A);
            p.Set(OilMat.Reed, 0xC2A24E, 0x56604A);
            p.Set(OilMat.White, 0xFFF3D8, 0xA89CB6);
            p.Set(OilMat.Willow, 0xBFB455, 0x4C6650);
            return p;
        }

        /// <summary> The same village after the sun has gone: a moon, blues and violets, and every window lit </summary>
        public static OilPalette BlueHour()
        {
            var p = new OilPalette
            {
                skyLow = C(0x8FA6BC), skyMid = C(0x4E6A9C), skyHigh = C(0x202E62), glow = C(0xEAF0D8),
                cloudLit = C(0xAEB9D2), cloudShade = C(0x3C4478), haze = C(0x5A6C98), ground = C(0x40466A),
                sun = new Vector3(0.62f, 0.55f, -0.56f).normalized, glowWay = new Vector3(0.40f, 0.20f, 0.89f).normalized
            };
            p.Set(OilMat.Water, 0x5B7AA8, 0x1E2F58);
            p.Set(OilMat.Grass, 0x4F7A78, 0x1F3650);
            p.Set(OilMat.Wheat, 0x8E90A0, 0x3C4468);
            p.Set(OilMat.Earth, 0x8A84A0, 0x3A3658);
            p.Set(OilMat.Cream, 0xB4BCD4, 0x4F5A88);
            p.Set(OilMat.Ochre, 0xA08C90, 0x4A446C);
            p.Set(OilMat.Rose, 0x9A80A0, 0x473E70);
            p.Set(OilMat.RoofRed, 0x8A5270, 0x342A52);
            p.Set(OilMat.RoofSlate, 0x6674A4, 0x262E5A);
            p.Set(OilMat.Stone, 0x8E98B4, 0x343C66);
            p.Set(OilMat.Poplar, 0x3E6668, 0x14283E);
            p.Set(OilMat.Tree, 0x467068, 0x192E44);
            p.Set(OilMat.Wood, 0x6A5874, 0x241F40);
            p.Set(OilMat.Sail, 0xD6DCE8, 0x66709C);
            p.Set(OilMat.RedPaint, 0x9A4A68, 0x46264C);
            p.Set(OilMat.BluePaint, 0x4C7AA8, 0x202F5C);
            p.Set(OilMat.Hill, 0x45647E, 0x25365E);
            p.Set(OilMat.FarHill, 0x5C709A, 0x3B4A7C);
            p.Set(OilMat.LitWindow, 0xFFD878, 0xFFB64A);
            p.Set(OilMat.DarkWindow, 0xE8A350, 0xC07C48);
            p.Set(OilMat.Poppy, 0x9C4466, 0x54264C);
            p.Set(OilMat.Smoke, 0x8C96BC, 0x4A5488);
            p.Set(OilMat.Cloth, 0x3E5C90, 0x1C264C);
            p.Set(OilMat.Skin, 0xB08C90, 0x5C4868);
            p.Set(OilMat.Reed, 0x647A78, 0x26384C);
            p.Set(OilMat.White, 0xD0D8EC, 0x646E9C);
            p.Set(OilMat.Willow, 0x5C847A, 0x24404C);
            return p;
        }
    }
}
