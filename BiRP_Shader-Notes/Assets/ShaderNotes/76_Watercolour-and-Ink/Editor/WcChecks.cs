using System.Collections.Generic;
using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary> Counts what the README of the note says: what stays put, bare paper, dark edges, line widths, flicker and darkest colour </summary>
public static class WcChecks
{
    const int Wide = 1280, High = 720;

    static WcStage stage;
    static RenderTexture screen;

    [MenuItem("Shader Notes/76 Measure watercolour")]
    public static void Measure()
    {
        EditorSceneManager.OpenScene(WcSceneBuilder.ScenePath);
        stage = Object.FindAnyObjectByType<WcStage>();
        stage.enabled = false; stage.enabled = true;
        stage.drifts = false; stage.Progress = 1;
        screen = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32); screen.Create();
        var text = new System.Text.StringBuilder("WC\n");
        text.AppendLine($"WC triangles {stage.World.Triangles}, pen strokes {stage.World.Strokes}");
        Fixed(text);
        Paper(text);
        Edges(text);
        Lines(text);
        Flicker(text);
        Darkest(text);
        Gles(text);
        stage.view = WcStage.View.Painting; stage.Progress = -1; stage.drifts = true;
        screen.Release();
        Debug.Log(text.ToString().Replace("\n", "\nWC "));
    }

    static Color[] Page(WcStage.View view, int probe = 0, float time = 5, float drift = 0)
    {
        stage.view = view; stage.Probe = probe;
        stage.Show(screen, Wide, High, time, drift);
        stage.Probe = 0;
        return Read(screen, TextureFormat.RGBA32);
    }

    static Color[] Read(RenderTexture rt, TextureFormat format)
    {
        var t = new Texture2D(rt.width, rt.height, format, false, true);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
        var c = t.GetPixels();
        Object.DestroyImmediate(t);
        return c;
    }

    // ---------------------------------------------------------------- what stays put while the camera moves

    sealed class Frame
    {
        public Color[] world, shape, pigment;
        public float[] grain;
        public Matrix4x4 seen;
    }

    static Frame Take()
    {
        var f = new Frame { seen = stage.Seen(Wide, High, 0) };
        // The grain on the page, as it shows: the washes with granulation over the washes without it
        stage.granulation = 1; var with_ = Page(WcStage.View.Washes);
        stage.granulation = 0; var without = Page(WcStage.View.Washes);
        stage.granulation = 1;
        f.grain = with_.Select((c, i) => c.g / Mathf.Max(without[i].g, 0.01f)).ToArray();
        Page(WcStage.View.Washes);
        f.shape = Read(stage.Shape, TextureFormat.RGBAFloat);
        f.pigment = Read(stage.Pigment, TextureFormat.RGBA32);
        stage.Probe = 3; stage.Show(screen, Wide, High, 5, 0); stage.Probe = 0;
        f.world = Read(stage.Pigment, TextureFormat.RGBAFloat);
        return f;
    }

    static void Fixed(System.Text.StringBuilder text)
    {
        float yaw = stage.yaw; var target = stage.target;
        foreach (var (name, turn, pan) in new[] { ("panning 0.15 units", 0f, 0.15f), ("turning 0.5 deg", 0.5f, 0f) })
        {
            var a = Take();
            stage.yaw = yaw + turn; stage.target = target + Vector3.right * pan;
            var b = Take();
            stage.yaw = yaw; stage.target = target;
            var pattern = new List<float>(); var moves = new List<float>(); var grain = new List<float>();
            float[] pa = a.pigment.Select(c => c.a).ToArray(), pb = b.pigment.Select(c => c.a).ToArray();
            for (int y = 24; y < High - 24; y += 12)
                for (int x = 24; x < Wide - 24; x += 12)
                {
                    int i = y * Wide + x;
                    var w = a.world[i];
                    if (w.a < 0.5f || w.a > 1.5f || !OneSurface(a, x, y)) continue;
                    var c = b.seen * new Vector4(w.r, w.g, w.b, 1);
                    var to = new Vector2((c.x / c.w * 0.5f + 0.5f) * Wide, (c.y / c.w * 0.5f + 0.5f) * High) - new Vector2(0.5f, 0.5f);
                    if (to.x < 24 || to.y < 24 || to.x > Wide - 24 || to.y > High - 24) continue;
                    if (Match(pa, x, y, pb, to, out var off))
                    {
                        pattern.Add(off); moves.Add(Vector2.Distance(to, new Vector2(x, y)));
                        // And the grain of the paper, looked for where it was on the page
                        if (Match(a.grain, x, y, b.grain, new Vector2(x, y), out var g)) grain.Add(g);
                    }
                }
            pattern.Sort(); grain.Sort();
            text.AppendLine($"fixed, {name}: surfaces move {moves.Average():0.00} px. Density pattern off its surface {pattern.Average():0.00} px mean, {pattern[pattern.Count / 2]:0.00} median, {pattern[pattern.Count * 95 / 100]:0.00} at 95 % ({pattern.Count} patches). Paper grain off the page {grain.Average():0.00} px mean, {grain[grain.Count / 2]:0.00} median ({grain.Count} patches)");
        }
    }

    // All of a patch on one object and at much the same distance, so that no outline helps the match
    static bool OneSurface(Frame f, int x, int y)
    {
        var c = f.shape[y * Wide + x];
        for (int dy = -8; dy <= 8; dy += 4)
            for (int dx = -8; dx <= 8; dx += 4)
            {
                var s = f.shape[(y + dy) * Wide + x + dx];
                if (Mathf.Abs(s.r - c.r) > 0.5f || Mathf.Abs(s.g - c.g) > c.g * 0.05f) return false;
            }
        return true;
    }

    static float At(float[] p, float x, float y)
    {
        int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy;
        return Mathf.Lerp(Mathf.Lerp(p[iy * Wide + ix], p[iy * Wide + ix + 1], fx), Mathf.Lerp(p[(iy + 1) * Wide + ix], p[(iy + 1) * Wide + ix + 1], fx), fy);
    }

    // Where, near the expected place, the patch of a is found in b: how far from the expected place it is
    static bool Match(float[] a, int x, int y, float[] b, Vector2 expected, out float off)
    {
        const int R = 8, S = 5;
        var errors = new float[2 * S + 1, 2 * S + 1];
        float mean = 0, spread = 0; int n = 0;
        for (int dy = -R; dy <= R; dy++) for (int dx = -R; dx <= R; dx++) { float v = a[(y + dy) * Wide + x + dx]; mean += v; spread += v * v; n++; }
        mean /= n; spread = spread / n - mean * mean;
        off = 0;
        if (spread < 0.0001f) return false; // nothing to hold on to
        int bx = 0, by = 0; float best = float.MaxValue;
        for (int sy = -S; sy <= S; sy++)
            for (int sx = -S; sx <= S; sx++)
            {
                float other = 0;
                for (int dy = -R; dy <= R; dy++) for (int dx = -R; dx <= R; dx++) other += At(b, expected.x + dx + sx, expected.y + dy + sy);
                other /= n;
                float e = 0;
                for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        float d = (a[(y + dy) * Wide + x + dx] - mean) - (At(b, expected.x + dx + sx, expected.y + dy + sy) - other);
                        e += d * d;
                    }
                errors[sx + S, sy + S] = e;
                if (e < best) { best = e; bx = sx; by = sy; }
            }
        if (Mathf.Abs(bx) == S || Mathf.Abs(by) == S || best > spread * n) return false;
        float Part(float l, float m, float r) => l - 2 * m + r > 1e-9f ? 0.5f * (l - r) / (l - 2 * m + r) : 0;
        float px = bx + Part(errors[bx + S - 1, by + S], best, errors[bx + S + 1, by + S]);
        float py = by + Part(errors[bx + S, by + S - 1], best, errors[bx + S, by + S + 1]);
        off = Mathf.Sqrt(px * px + py * py);
        return true;
    }

    // ---------------------------------------------------------------- bare paper and dark edges

    static float Amount(Color c) => (c.r + c.g + c.b) * 4 / 3; // probe 1 writes a quarter of the absorbance

    static void Paper(System.Text.StringBuilder text)
    {
        foreach (var view in new[] { WcStage.View.Painting, WcStage.View.Washes, WcStage.View.Ink, WcStage.View.Sumi, WcStage.View.Night })
        {
            var p = Page(view, 1);
            text.AppendLine($"bare paper, {view}: {100.0 * p.Count(c => Amount(c) < 0.03f) / p.Length:0.0} % of the page; pale (under 0.1) {100.0 * p.Count(c => Amount(c) < 0.1f) / p.Length:0.0} %");
        }
    }

    // The mean of the pigment along rows that step from bare paper into a wash
    static void Edges(System.Text.StringBuilder text)
    {
        var offsets = new[] { -4, -2, 0, 1, 2, 3, 5, 8, 12, 18 };
        stage.edgeDarkening = 0; var flat = Page(WcStage.View.Washes, 1).Select(Amount).ToArray();
        stage.edgeDarkening = 1; var dark = Page(WcStage.View.Washes, 1).Select(Amount).ToArray();
        var places = new List<(int at, int way)>();
        for (int y = 0; y < High; y++)
            for (int x = 8; x < Wide - 20; x++)
                foreach (int way in new[] { 1, -1 })
                {
                    int i = y * Wide + x;
                    if (way < 0 && (x < 20 || x > Wide - 8)) continue;
                    if (flat[i] > 0.1f && flat[i - way] <= 0.1f && flat[i - 4 * way] < 0.05f && flat[i + 4 * way] > 0.12f && flat[i + 12 * way] > 0.12f) places.Add((i, way));
                }
        foreach (var (name, p) in new[] { ("without", flat), ("with", dark) })
            text.AppendLine($"edge profile {name} darkening, {places.Count} edges, pixels into the wash {string.Join(" ", offsets)}: {string.Join(" ", offsets.Select(o => places.Average(e => p[e.at + o * e.way]).ToString("0.00")))}");
    }

    // ---------------------------------------------------------------- the pen

    static void Lines(System.Text.StringBuilder text)
    {
        var ink = Page(WcStage.View.Ink, 2);
        bool On(int x, int y) => x >= 0 && y >= 0 && x < Wide && y < High && ink[y * Wide + x].r > 0.4f;
        // Across a line, the shortest way out of the ink: along four directions, the shortest run through each pixel.
        // A pixel counts for one over that width, so that each length of line counts once
        var widths = new List<(float width, float weight)>();
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                if (!On(x, y)) continue;
                float least = float.MaxValue;
                foreach (var (dx, dy, step) in new[] { (1, 0, 1f), (0, 1, 1f), (1, 1, 1.414f), (1, -1, 1.414f) })
                {
                    int n = 1;
                    for (int k = 1; k < 24 && On(x + dx * k, y + dy * k); k++) n++;
                    for (int k = 1; k < 24 && On(x - dx * k, y - dy * k); k++) n++;
                    least = Mathf.Min(least, n * step);
                }
                widths.Add((least, 1 / least));
            }
        widths.Sort((a, b) => a.width.CompareTo(b.width));
        float total = widths.Sum(w => w.weight);
        float P(int percent) { float sum = 0; foreach (var w in widths) { sum += w.weight; if (sum >= total * percent / 100f) return w.width; } return 0; }
        text.AppendLine($"line width (ink over 40 %), px: 10 % of the length under {P(10):0.0}, median {P(50):0.0}, 90 % under {P(90):0.0}, 99 % under {P(99):0.0}; ink on {100.0 * widths.Count / ink.Length:0.0} % of the page");
    }

    static void Flicker(System.Text.StringBuilder text)
    {
        foreach (var (name, rate, t0, t1) in new[] {
            ("redraw off, the same instant twice", 0, 5f, 5f), ("redraw off, 1/60 s apart, the world moving", 0, 5f, 5f + 1 / 60f),
            ("8 pictures a second, two frames of one picture", 8, 5.01f, 5.01f + 1 / 60f), ("8 pictures a second, from one picture to the next", 8, 5.01f, 5.135f) })
        {
            stage.rate = rate;
            var a = Page(WcStage.View.Painting, 0, t0); var b = Page(WcStage.View.Painting, 0, t1);
            stage.rate = 0;
            int changed = 0; float sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b)));
                sum += d; if (d > 4.5f / 255) changed++;
            }
            text.AppendLine($"flicker, still camera, {name}: {100.0 * changed / a.Length:0.00} % of pixels change by more than 4/255; mean change {255 * sum / a.Length:0.000}/255");
        }
    }

    static void Darkest(System.Text.StringBuilder text)
    {
        // The paper, at its dimmest (relief and the corners), seen through the most pigment a pixel may hold
        var floor = new Color(0.962f * Mathf.Exp(-2.25f), 0.945f * Mathf.Exp(-2.35f), 0.902f * Mathf.Exp(-2.05f)) * 0.93f;
        var low = new Color(1, 1, 1);
        foreach (WcStage.View view in new[] { WcStage.View.Painting, WcStage.View.Washes, WcStage.View.Ink, WcStage.View.Wet, WcStage.View.Sumi, WcStage.View.Night, WcStage.View.Paper })
            foreach (var c in Page(view)) low = new Color(Mathf.Min(low.r, c.r), Mathf.Min(low.g, c.g), Mathf.Min(low.b, c.b));
        text.AppendLine($"darkest value of each channel over 7 views: {low.r * 255:0} {low.g * 255:0} {low.b * 255:0}; the pigments allow no less than {floor.r * 255:0} {floor.g * 255:0} {floor.b * 255:0}");
    }

    static void Gles(System.Text.StringBuilder text)
    {
        int compiled = 0, failed = 0;
        foreach (var shader in new[] { stage.scene, stage.pen, stage.paint })
        {
            var data = ShaderUtil.GetShaderData(shader).GetSubshader(0);
            for (int p = 0; p < data.PassCount; p++)
                foreach (var type in new[] { ShaderType.Vertex, ShaderType.Fragment })
                {
                    var r = data.GetPass(p).CompileVariant(type, new string[0], ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL);
                    if (r.Success) compiled++;
                    else { failed++; foreach (var m in r.Messages) text.AppendLine($"{shader.name} pass {p} {type}: {m.message} line {m.line}"); }
                }
        }
        text.AppendLine($"GLES3: {compiled} stages compiled, {failed} failed");
    }
}
