using System.Collections.Generic;
using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary> Counts what the README of the note says: shimmer, colours, doubled lines and distance to the palette </summary>
public static class PixelArtChecks
{
    const int Wide = 1280, High = 720;

    [MenuItem("Shader Notes/74 Measure pixel art")]
    public static void Measure()
    {
        EditorSceneManager.OpenScene(PixelArtScene.ScenePath);
        var stage = Object.FindFirstObjectByType<PixelStage>();
        stage.enabled = false; stage.enabled = true;
        var presets = stage.GetComponents<PixelPreset>();
        var screen = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32); screen.Create();
        var palette = PixelPalette.Labs(PixelPalette.Original);
        var tones = PixelPalette.Labs(PixelPalette.Tones);
        float yaw = stage.yaw;
        void Use(int k) { foreach (var p in presets) p.enabled = false; presets[k].enabled = true; }
        Color32[] Picture(bool before, Vector3 look)
        {
            stage.Show(screen, Wide, High, 7.3f, look);
            return Read(before ? stage.Plain : stage.Art);
        }
        var text = new System.Text.StringBuilder("PIXEL ART\n");

        // 1. Shimmer: the camera pans a quarter of a low pixel at a time (or turns a quarter of a degree), time stopped
        float texel = stage.span / ((float)High / stage.Zoom(High));
        foreach (var (name, k, before) in new[] { ("before", 1, true), ("pixel art", 0, false) })
        {
            Use(k);
            foreach (bool turning in new[] { false, true })
            {
                float raw = 0, left = 0; const int Steps = 24;
                Color32[] last = null; Vector2Int origin = default; int w = 0, h = 0;
                for (int i = 0; i <= Steps; i++)
                {
                    stage.yaw = yaw + (turning ? i * 0.25f : 0);
                    var look = stage.LookAt(0) + (turning ? Vector3.zero : Quaternion.Euler(stage.pitch, yaw, 0) * Vector3.right * (i * 0.25f * texel));
                    var now = Picture(before, look);
                    var rt = before ? stage.Plain : stage.Art; w = rt.width; h = rt.height;
                    var at = before ? Vector2Int.zero : stage.ArtOrigin;
                    if (last != null)
                    {
                        raw += Changed(last, now, w, h, 0, 0);
                        // The screen gives back whole pixels: what is still different after that is shimmer
                        var move = at - origin;
                        float least = before ? Mathf.Min(Changed(last, now, w, h, 0, 0), Changed(last, now, w, h, 1, 0)) : Changed(last, now, w, h, move.x, move.y);
                        left += least;
                    }
                    last = now; origin = at;
                }
                text.AppendLine($"shimmer, {name}, {(turning ? "turning 0.25 deg" : "panning 0.25 px")}: {raw / Steps * 100:0.00} % of pixels change a step, {left / Steps * 100:0.00} % once moved back");
                stage.yaw = yaw;
            }
        }

        // 2 and 4. Colours used and how far they are from the palette
        foreach (var (name, k, before) in new[] { ("before", 1, true), ("pixel art", 0, false), ("palette from picture", 5, false), ("4 tones", 6, false), ("dusk", 8, false) })
        {
            Use(k);
            var now = Picture(before, stage.LookAt(0));
            var used = k == 5 ? stage.PaletteFromPicture : k == 6 ? tones : palette;
            var count = new HashSet<int>(); double far = 0, far32 = 0;
            foreach (var c in now)
            {
                count.Add(c.r << 16 | c.g << 8 | c.b);
                var lab = PixelPalette.ToOklab(c);
                far += Vector3.Distance(lab, used[PixelPalette.Nearest(lab, used)]);
                far32 += Vector3.Distance(lab, palette[PixelPalette.Nearest(lab, palette)]);
            }
            text.AppendLine($"colours, {name}: {count.Count} used, mean OKLab distance to its palette {far / now.Length:0.0000}, to the 32 colours {far32 / now.Length:0.0000}");
        }
        // What the palette costs: each step of light against the colour that stands for it
        double cost = 0; int n = 0;
        for (int mood = 0; mood < 3; mood++)
            for (int m = 1; m < (int)PixelMat.Count; m++)
                for (int s = 0; s < PixelPalette.Steps; s++) { var want = PixelPalette.Ideal(m, mood, s); cost += Vector3.Distance(want, palette[PixelPalette.Nearest(want, palette)]); n++; }
        text.AppendLine($"ramps: mean OKLab distance from the wanted colour to the palette colour {cost / n:0.000}");

        // 3. Line pixels with a doubled neighbour: part of a solid square of 2 x 2
        Use(7);
        {
            var now = Picture(false, stage.LookAt(0));
            int w = stage.Art.width, h = stage.Art.height;
            foreach (var (name, isLine) in new (string, System.Func<Color32, bool>)[] { ("dark", c => c.r == 0 && c.g == 0 && c.b == 0), ("light", c => c.r == 255 && c.g == 0 && c.b == 0) })
            {
                var line = now.Select(isLine).ToArray();
                int all = 0, doubled = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!line[y * w + x]) continue;
                        all++;
                        bool square = false;
                        for (int dy = -1; dy <= 0; dy++)
                            for (int dx = -1; dx <= 0; dx++)
                                if (x + dx >= 0 && y + dy >= 0 && x + dx + 1 < w && y + dy + 1 < h
                                    && line[(y + dy) * w + x + dx] && line[(y + dy) * w + x + dx + 1] && line[(y + dy + 1) * w + x + dx] && line[(y + dy + 1) * w + x + dx + 1]) square = true;
                        if (square) doubled++;
                    }
                text.AppendLine($"lines, {name}: {all} pixels, {doubled} ({(all > 0 ? 100f * doubled / all : 0):0.0} %) in a 2 x 2 block");
            }
        }
        Use(0);
        screen.Release();
        Debug.Log(text.ToString());
    }

    static float Changed(Color32[] a, Color32[] b, int w, int h, int dx, int dy)
    {
        int changed = 0, all = 0;
        // Away from the border, which the screen does not show
        for (int y = 4; y < h - 4; y++)
            for (int x = 4; x < w - 4; x++)
            {
                Color32 p = a[(y + dy) * w + x + dx], q = b[y * w + x];
                all++;
                if (p.r != q.r || p.g != q.g || p.b != q.b) changed++;
            }
        return (float)changed / all;
    }

    static Color32[] Read(RenderTexture rt)
    {
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
        var c = t.GetPixels32();
        Object.DestroyImmediate(t);
        return c;
    }
}
