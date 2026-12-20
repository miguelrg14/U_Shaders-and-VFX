using UnityEngine;

namespace ShaderStudy
{
    /// <summary>
    /// Shared IMGUI look for the menu and the demo panels: dark rounded panels, one accent colour,
    /// styles built in code (no skin asset). Rounded corners come from small procedural textures
    /// drawn as 9-slices (GUIStyle.border).
    /// </summary>
    public static class DemoUI
    {
        public static readonly Color Background = Hex(0x0E1016);
        public static readonly Color BackgroundTop = Hex(0x1A1F2C);
        public static readonly Color Panel = Hex(0x141821, 0.92f);
        public static readonly Color Card = Hex(0x1A1F2B);
        public static readonly Color CardHover = Hex(0x222837);
        public static readonly Color Line = Hex(0x2A3142);
        public static readonly Color Text = Hex(0xE6E9F0);
        public static readonly Color Muted = Hex(0x8A93A8);
        public static readonly Color Accent = Hex(0x6ECDA5);
        public static readonly Color Warning = Hex(0xE0A458);

        public const string MutedHex = "#8A93A8";
        public const string AccentHex = "#6ECDA5";

        public static GUIStyle PanelStyle, CardStyle, ButtonStyle, ChipStyle, ChipOnStyle, KeyStyle, PillStyle, FieldStyle;
        public static GUIStyle H1, H2, Body, Small, Caption, Number, CardTitle;
        public static Texture2D White;

        private static Texture2D panelTex, cardTex, cardHoverTex, buttonTex, buttonHoverTex, buttonActiveTex,
            chipOnTex, keyTex, pillTex, fieldTex, fieldFocusTex, gradientTex;

        /// <summary>Scales the GUI so it reads the same at any resolution. Returns the virtual screen size.</summary>
        public static Vector2 BeginScaled()
        {
            Init();
            float scale = Mathf.Max(1f, Screen.height / 1000f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            return new Vector2(Screen.width / scale, Screen.height / scale);
        }

        public static void DrawBackground(Rect r)
        {
            GUI.DrawTexture(r, gradientTex, ScaleMode.StretchToFill);
        }

        public static void DrawRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        private static void Init()
        {
            // Textures are lost when the play session or the graphics device restarts: rebuild them then.
            if (panelTex != null) return;

            White = Texture2D.whiteTexture;
            panelTex = Rounded(Panel, Line, 10, 1);
            cardTex = Rounded(Card, Line, 10, 1);
            cardHoverTex = Rounded(CardHover, Accent, 10, 2);
            buttonTex = Rounded(Hex(0x232938), Line, 7, 1);
            buttonHoverTex = Rounded(Hex(0x2C3446), Accent, 7, 1);
            buttonActiveTex = Rounded(Hex(0x1C2230), Accent, 7, 1);
            chipOnTex = Rounded(Hex(0x1F3A33), Accent, 7, 1);
            keyTex = Rounded(Hex(0x262D3D), Hex(0x3A4358), 5, 1);
            pillTex = Rounded(Hex(0x3A2E1C), Warning, 9, 1);
            fieldTex = Rounded(Hex(0x10131B), Line, 8, 1);
            fieldFocusTex = Rounded(Hex(0x10131B), Accent, 8, 1);
            gradientTex = VerticalGradient(BackgroundTop, Background, 64);

            PanelStyle = new GUIStyle { normal = { background = panelTex }, border = new RectOffset(10, 10, 10, 10), padding = new RectOffset(18, 18, 16, 16) };

            CardStyle = new GUIStyle
            {
                normal = { background = cardTex }, hover = { background = cardHoverTex }, active = { background = cardHoverTex },
                border = new RectOffset(10, 10, 10, 10)
            };

            ButtonStyle = new GUIStyle
            {
                normal = { background = buttonTex, textColor = Text }, hover = { background = buttonHoverTex, textColor = Color.white },
                active = { background = buttonActiveTex, textColor = Accent },
                border = new RectOffset(7, 7, 7, 7), padding = new RectOffset(12, 12, 6, 7), margin = new RectOffset(3, 3, 3, 3),
                alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold, richText = true
            };

            ChipStyle = new GUIStyle(ButtonStyle) { fontStyle = FontStyle.Normal, padding = new RectOffset(10, 10, 5, 6) };
            ChipOnStyle = new GUIStyle(ChipStyle)
            {
                normal = { background = chipOnTex, textColor = Accent }, hover = { background = chipOnTex, textColor = Accent },
                fontStyle = FontStyle.Bold
            };

            KeyStyle = new GUIStyle
            {
                normal = { background = keyTex, textColor = Text }, border = new RectOffset(5, 5, 5, 5),
                padding = new RectOffset(7, 7, 3, 4), margin = new RectOffset(0, 8, 2, 2),
                fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };

            PillStyle = new GUIStyle
            {
                normal = { background = pillTex, textColor = Warning }, border = new RectOffset(9, 9, 9, 9),
                padding = new RectOffset(8, 8, 2, 3), fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };

            FieldStyle = new GUIStyle
            {
                normal = { background = fieldTex, textColor = Text }, hover = { background = fieldTex, textColor = Text },
                focused = { background = fieldFocusTex, textColor = Color.white },
                border = new RectOffset(8, 8, 8, 8), padding = new RectOffset(12, 12, 8, 8),
                fontSize = 15, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip
            };

            H1 = Label(32, Text, FontStyle.Bold);
            H2 = Label(18, Text, FontStyle.Bold);
            Body = Label(13, Hex(0xC9CEDA), FontStyle.Normal);
            Body.wordWrap = true;
            Small = Label(12, Muted, FontStyle.Normal);
            Small.wordWrap = true;
            Caption = Label(11, Accent, FontStyle.Bold);
            Number = Label(13, Accent, FontStyle.Bold);
            CardTitle = Label(14, Text, FontStyle.Bold);
            CardTitle.clipping = TextClipping.Clip;
        }

        private static GUIStyle Label(int size, Color color, FontStyle style)
        {
            return new GUIStyle { fontSize = size, fontStyle = style, richText = true, normal = { textColor = color }, wordWrap = false };
        }

        public static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
        }

        /// <summary>Rounded rectangle with an anti-aliased edge and an optional border, for 9-slicing.</summary>
        private static Texture2D Rounded(Color fill, Color border, int radius, int borderWidth)
        {
            int size = radius * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Signed distance to a rounded box filling the texture
                float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                float coverage = Mathf.Clamp01(0.5f - outside);
                float borderMix = borderWidth > 0 ? Mathf.Clamp01(outside + borderWidth + 0.5f) : 0f;
                Color c = Color.Lerp(fill, border, borderMix);
                c.a *= coverage;
                pixels[y * size + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D VerticalGradient(Color top, Color bottom, int height)
        {
            var tex = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < height; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / (height - 1f)));
            tex.Apply();
            return tex;
        }
    }
}
