using System.Collections.Generic;
using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary> Counts what the README of the note says: tone against ink, lines on their surfaces, spacing, level changes and flicker </summary>
public static class HtChecks
{
    const int Wide = 1280, High = 720;

    static HtStage stage;
    static RenderTexture screen;

    static readonly HtStage.Look[] Printed = { HtStage.Look.Hatching, HtStage.Look.Engraving, HtStage.Look.Linocut, HtStage.Look.Comic, HtStage.Look.Riso, HtStage.Look.Stipple, HtStage.Look.Newspaper };

    [MenuItem("Shader Notes/77 Measure hatching")]
    public static void Measure()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        EditorSceneManager.OpenScene(HtSceneBuilder.ScenePath);
        stage = Object.FindAnyObjectByType<HtStage>();
        stage.enabled = false; stage.enabled = true;
        stage.drifts = false;
        screen = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32); screen.Create();
        var text = new System.Text.StringBuilder("HT\n");
        text.AppendLine($"triangles {stage.World.Triangles}");
        Tone(text);
        Fixed(text);
        Spacing(text);
        Levels(text);
        Flicker(text);
        Gles(text);
        stage.look = HtStage.Look.Hatching; stage.drifts = true; stage.Ramp = -1; stage.Probe = false; stage.Where = false;
        screen.Release();
        Debug.Log(text.ToString().Replace("\n", "\nHT "));
    }

    static Color[] Read(RenderTexture rt, TextureFormat format)
    {
        var t = new Texture2D(rt.width, rt.height, format, false, true);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
        var c = t.GetPixels();
        Object.DestroyImmediate(t);
        return c;
    }

    static Color[] Page(HtStage.Look look, float time = 3)
    {
        stage.look = look;
        stage.Show(screen, Wide, High, time, 0);
        return Read(screen, TextureFormat.RGBA32);
    }

    // ---------------------------------------------------------------- tone reproduction

    static float[] Ramp(HtStage.Look look)
    {
        var covered = new float[17];
        for (int i = 0; i < 17; i++)
        {
            stage.Ramp = i / 16f;
            covered[i] = (float)Page(look).Average(c => (double)c.r);
        }
        stage.Ramp = -1;
        return covered;
    }

    // The input that gives each wanted output, from what an input gives
    static float[] Inverse(float[] given)
    {
        var rising = (float[])given.Clone();
        for (int i = 1; i < 17; i++) rising[i] = Mathf.Max(rising[i], rising[i - 1] + 1e-5f);
        var inverse = new float[17];
        for (int i = 0; i < 17; i++)
        {
            float want = i / 16f;
            int k = 0; while (k < 15 && rising[k + 1] < want) k++;
            inverse[i] = Mathf.Clamp01((k + Mathf.InverseLerp(rising[k], rising[k + 1], want)) / 16f);
        }
        inverse[0] = 0;
        return inverse;
    }

    static void Tone(System.Text.StringBuilder text)
    {
        stage.Probe = true;
        string Errors(float[] m) { var e = Enumerable.Range(0, 17).Select(i => Mathf.Abs(m[i] - i / 16f)).ToArray(); return $"mean {100 * e.Average():0.0} %, largest {100 * e.Max():0.0} %"; }
        foreach (var look in Printed)
        {
            var curve = HtStage.Curves[(int)look];
            var kept = (float[])curve.Clone();
            for (int i = 0; i < 17; i++) curve[i] = i / 16f;
            var bare = Ramp(look);
            var found = Inverse(bare);
            System.Array.Copy(kept, curve, 17);
            var with_ = Ramp(look);
            text.AppendLine($"tone, {HtStage.Names[(int)look]}: without correction {Errors(bare)}; with it {Errors(with_)}");
            text.AppendLine($"curve {look}: {{ {string.Join(", ", found.Select(v => v.ToString("0.000") + "f"))} }}");
        }
        stage.Probe = false;
    }

    // ---------------------------------------------------------------- what stays on its surface while the camera moves

    sealed class Frame
    {
        public Color[] world;
        public float[] ink;
        public Matrix4x4 seen;
    }

    static Frame Take(HtStage.Look look)
    {
        var f = new Frame { seen = stage.Seen(Wide, High, 0) };
        stage.Where = true; Page(look);
        f.world = Read(stage.Shape, TextureFormat.RGBAFloat);
        stage.Where = false;
        // Without outlines: what the surfaces carry, and for the comic the black screen alone
        if (look == HtStage.Look.Comic) { stage.Probe = true; f.ink = Page(look).Select(c => c.r).ToArray(); stage.Probe = false; }
        else { Page(look); f.ink = Read(stage.Ink, TextureFormat.RGBA32).Select(c => c.r).ToArray(); }
        return f;
    }

    static void Fixed(System.Text.StringBuilder text)
    {
        float yaw = stage.yaw; var target = stage.target;
        foreach (var look in new[] { HtStage.Look.Hatching, HtStage.Look.Engraving, HtStage.Look.Linocut, HtStage.Look.Stipple, HtStage.Look.Comic })
            foreach (var (name, turn, pan) in new[] { ("panning 0.1 units", 0f, 0.1f), ("turning 0.25 deg", 0.25f, 0f) })
            {
                var a = Take(look);
                stage.yaw = yaw + turn; stage.target = target + Vector3.right * pan;
                var b = Take(look);
                stage.yaw = yaw; stage.target = target;
                double on = 0, stuck = 0, moves = 0; int n = 0;
                for (int y = 24; y < High - 24; y += 3)
                    for (int x = 24; x < Wide - 24; x += 3)
                    {
                        int i = y * Wide + x;
                        var w = a.world[i];
                        if (w.a < 0.5f || w.a > 1.5f) continue;
                        var c = b.seen * new Vector4(w.r, w.g, w.b, 1);
                        var to = new Vector2((c.x / c.w * 0.5f + 0.5f) * Wide, (c.y / c.w * 0.5f + 0.5f) * High) - new Vector2(0.5f, 0.5f);
                        if (to.x < 2 || to.y < 2 || to.x > Wide - 3 || to.y > High - 3) continue;
                        // Not across an edge
                        var there = b.world[Mathf.RoundToInt(to.y) * Wide + Mathf.RoundToInt(to.x)];
                        if (Vector3.Distance(new Vector3(w.r, w.g, w.b), new Vector3(there.r, there.g, there.b)) > 0.3f) continue;
                        on += Mathf.Abs(a.ink[i] - At(b.ink, to.x, to.y));
                        stuck += Mathf.Abs(a.ink[i] - b.ink[i]);
                        moves += Vector2.Distance(to, new Vector2(x, y)); n++;
                    }
                text.AppendLine($"surface, {HtStage.Names[(int)look]}, {name}: surfaces move {moves / n:0.00} px; ink differs from what was on the same spot of the surface by {100 * on / n:0.0} %, from what was on the same pixel by {100 * stuck / n:0.0} % ({n} places)");
            }
    }

    static float At(float[] p, float x, float y)
    {
        int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy;
        return Mathf.Lerp(Mathf.Lerp(p[iy * Wide + ix], p[iy * Wide + ix + 1], fx), Mathf.Lerp(p[(iy + 1) * Wide + ix], p[(iy + 1) * Wide + ix + 1], fx), fy);
    }

    // ---------------------------------------------------------------- spacing near and far, and between

    static void Card(float tone, float distance) { stage.Ramp = tone; stage.RampDistance = distance; }

    static void Spacing(System.Text.StringBuilder text)
    {
        float pitch = stage.pitch; stage.pitch = 0; stage.Probe = true;
        foreach (var look in new[] { HtStage.Look.Engraving, HtStage.Look.Stipple })
        {
            var all = new List<(float d, float px)>();
            for (float d = 6; d < 400; d *= 1.19f)
            {
                Card(0.3f, d);
                var p = Page(look);
                // Marks met going down a column, or along a row for dots
                int marks = 0, length = 0;
                for (int x = 100; x < Wide - 100; x += 7)
                {
                    bool was = true;
                    for (int y = 40; y < High - 40; y++) { bool now = p[y * Wide + x].r > 0.3f; if (now && !was) marks++; was = now; length++; }
                }
                all.Add((d, length / (float)Mathf.Max(marks, 1)));
            }
            text.AppendLine($"spacing, {HtStage.Names[(int)look]}, a card at 30 % seen from {all[0].d:0} to {all[all.Count - 1].d:0} units: a mark every {all.Min(v => v.px):0.0} to {all.Max(v => v.px):0.0} px ({all.Count} distances: {string.Join(" ", all.Select(v => v.px.ToString("0.0")))})");
        }
        stage.Ramp = -1; stage.Probe = false; stage.pitch = pitch; stage.RampDistance = 36;
    }

    // Stepping back a quarter of one per cent at a time over more than a doubling: a pop would stand out of the steps
    static void Levels(System.Text.StringBuilder text)
    {
        float pitch = stage.pitch; stage.pitch = 0; stage.Probe = true;
        foreach (var look in new[] { HtStage.Look.Hatching, HtStage.Look.Engraving, HtStage.Look.Linocut, HtStage.Look.Stipple })
        {
            var steps = new List<double>();
            Color[] before = null;
            for (float d = 30; d < 70; d *= 1.0025f)
            {
                Card(0.45f, d);
                var p = Page(look);
                if (before != null)
                {
                    double sum = 0;
                    for (int y = High / 2 - 64; y < High / 2 + 64; y++)
                        for (int x = Wide / 2 - 64; x < Wide / 2 + 64; x++) sum += Mathf.Abs(p[y * Wide + x].r - before[y * Wide + x].r);
                    steps.Add(sum / (128 * 128));
                }
                before = p;
            }
            var sorted = steps.OrderBy(v => v).ToArray();
            text.AppendLine($"levels, {HtStage.Names[(int)look]}: {steps.Count} steps back of 0.25 %, the middle 128 px changes by {100 * sorted[sorted.Length / 2]:0.00} % in the median step, {100 * sorted[sorted.Length * 95 / 100]:0.00} % at 95 %, {100 * sorted[sorted.Length - 1]:0.00} % in the largest");
        }
        stage.Ramp = -1; stage.Probe = false; stage.pitch = pitch; stage.RampDistance = 36;
    }

    static void Flicker(System.Text.StringBuilder text)
    {
        foreach (var look in Printed)
        {
            string Change(float t0, float t1)
            {
                var a = Page(look, t0); var b = Page(look, t1);
                int changed = 0;
                for (int i = 0; i < a.Length; i++)
                    if (Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b))) > 16.5f / 255) changed++;
                return (100.0 * changed / a.Length).ToString("0.00") + " %";
            }
            text.AppendLine($"flicker, {HtStage.Names[(int)look]}, still camera: the same instant twice {Change(3, 3)}, 1/60 s later (sea, smoke and beam moving) {Change(3, 3 + 1 / 60f)} of pixels change by more than 16/255");
        }
    }

    static void Gles(System.Text.StringBuilder text)
    {
        int compiled = 0, failed = 0;
        foreach (var shader in new[] { stage.scene, stage.press })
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
