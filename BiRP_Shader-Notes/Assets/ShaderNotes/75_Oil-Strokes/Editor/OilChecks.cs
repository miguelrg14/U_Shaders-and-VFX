using System.Collections.Generic;
using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary> Counts what the README of the note says: how strokes follow the world, bare canvas, density and popping </summary>
public static class OilChecks
{
    const int Wide = 1280, High = 720;

    static OilStage stage;
    static RenderTexture screen;

    [MenuItem("Shader Notes/75 Measure oil strokes")]
    public static void Measure()
    {
        EditorSceneManager.OpenScene(OilScene.ScenePath);
        stage = Object.FindFirstObjectByType<OilStage>();
        stage.enabled = false; stage.enabled = true;
        stage.motion = OilStage.Motion.Still;
        screen = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32); screen.Create();
        float yaw = stage.yaw, distance = stage.distance;
        Vector3 target = stage.target;
        var text = new System.Text.StringBuilder("OIL STROKES\n");
        text.AppendLine($"strokes in the world: {stage.Strokes.Count}, glass strokes: {stage.GlassCount}");

        // 1. How strokes follow the world. Time stands still and the camera moves a little
        foreach (var (name, view) in new[] { ("strokes in the world", OilStage.View.Painting), ("stuck to the screen", OilStage.View.Glass) })
        {
            foreach (bool turning in new[] { false, true })
            {
                stage.view = view;
                var errors = new List<float>(); var moves = new List<float>();
                for (int step = 0; step < 6; step++)
                {
                    void Camera(int i)
                    {
                        float k = step * 2 + i;
                        stage.yaw = yaw + (turning ? k * 0.5f : 0);
                        stage.target = target + (turning ? Vector3.zero : Vector3.right * (k * 0.15f));
                    }
                    Camera(0);
                    var a = Ids(); var ma = stage.Seen(Wide, High, 0);
                    Vector4[] surfaces = view == OilStage.View.Glass ? Surfaces() : null;
                    Camera(1);
                    var b = Ids(); var mb = stage.Seen(Wide, High, 0);
                    foreach (var pair in a)
                    {
                        var p = pair.Value;
                        if (p.n < 20 || !b.TryGetValue(pair.Key, out var q) || q.n < 20 || Mathf.Abs(p.n - q.n) > p.n * 0.15f) continue;
                        Vector3 point;
                        if (view == OilStage.View.Glass)
                        {
                            var s = surfaces[Mathf.Clamp((int)p.at.y, 0, High - 1) * Wide + Mathf.Clamp((int)p.at.x, 0, Wide - 1)];
                            if (s.w < 0.5f) continue;
                            point = s;
                        }
                        else
                        {
                            var kind = (OilKind)stage.Strokes.kinds[pair.Key];
                            if (kind != OilKind.Surface && kind != OilKind.Upright && kind != OilKind.Line) continue;
                            point = stage.Strokes.anchors[pair.Key];
                        }
                        if (!Project(ma, point, out var from) || !Project(mb, point, out var to)) continue;
                        errors.Add(Vector2.Distance(q.at - p.at, to - from));
                        moves.Add((to - from).magnitude);
                    }
                }
                errors.Sort();
                text.AppendLine($"follow, {name}, {(turning ? "turning 0.5 deg" : "panning 0.15 units")}: surface moves {moves.Average():0.00} px; stroke differs from it by {errors.Average():0.00} px mean, {errors[errors.Count / 2]:0.00} median, {errors[errors.Count * 95 / 100]:0.00} at 95 % ({errors.Count} strokes)");
            }
        }
        stage.yaw = yaw; stage.target = target;

        // 2 and 3. Bare canvas, and strokes on the screen from near and from far
        stage.view = OilStage.View.Painting;
        foreach (float far in new[] { 28f, distance, 58f })
        {
            stage.distance = far;
            stage.Show(screen, Wide, High, 7.3f, 0);
            var paint = Read(stage.Painted);
            int bare = paint.Count(c => c.a == 0);
            var ids = Ids();
            var seen = ids.Where(p => p.Value.n >= 6).ToList();
            var lengths = Table(7.3f, 0);
            var sizes = seen.Where(p => stage.Strokes.layers[p.Key] == 2).Select(p => lengths[p.Key].a).OrderBy(v => v).ToList();
            text.AppendLine($"distance {far}: bare canvas {100.0 * bare / paint.Length:0.00} % of pixels; {seen.Count} strokes on screen, {seen.Count / (Wide * High / 10000.0):0.0} per 100 x 100 px; median length of a middle stroke {sizes[sizes.Count / 2]:0.0} px; median pixels showing {seen.Select(p => p.Value.n).OrderBy(v => v).ElementAt(seen.Count / 2)}");
        }
        stage.distance = distance;

        // 4. Popping: the largest change of one stroke between two frames at 60 a second
        foreach (var (name, turn, zoom, drifting) in new[] { ("camera drifting", 0f, 0f, true), ("turning 60 deg/s", 1f, 0f, false), ("zooming 30 %/s", 0f, 0.005f, false) })
        {
            stage.motion = drifting ? OilStage.Motion.Drifts : OilStage.Motion.Still;
            Color[] last = null;
            float worst = 0; long all = 0, jumps = 0;
            for (int i = 0; i <= 40; i++)
            {
                stage.yaw = yaw + turn * i;
                stage.distance = distance * (1 - zoom * i);
                var now = Table(7.3f + i / 60f, drifting ? 20 + i / 60f : 0);
                if (last != null)
                    for (int k = 0; k < stage.Strokes.Count; k++)
                    {
                        Color p = last[k], q = now[k];
                        if (p.r < 0 || p.g < 0 || p.r > Wide || p.g > High || q.r < 0 || q.g < 0 || q.r > Wide || q.g > High || (p.r == 0 && p.g == 0)) continue;
                        float change = Mathf.Abs(q.b - p.b);
                        worst = Mathf.Max(worst, change); all++;
                        if (change > 0.1f) jumps++;
                    }
                last = now;
            }
            text.AppendLine($"popping, {name}: largest change of one stroke's size between frames {worst:0.000} of its size; {100.0 * jumps / all:0.000} % of strokes change more than 0.1");
        }
        stage.motion = OilStage.Motion.Drifts; stage.yaw = yaw; stage.distance = distance;
        screen.Release();
        Debug.Log(text.ToString());
    }

    static bool Project(Matrix4x4 m, Vector3 p, out Vector2 at)
    {
        var c = m * new Vector4(p.x, p.y, p.z, 1);
        at = default;
        if (c.w < 0.1f) return false;
        at = new Vector2((c.x / c.w * 0.5f + 0.5f) * Wide, (c.y / c.w * 0.5f + 0.5f) * High);
        return true;
    }

    struct Mark { public Vector2 at; public int n; }

    // Which stroke shows in each pixel: where its pixels are and how many
    static Dictionary<int, Mark> Ids()
    {
        stage.Probing = 1;
        stage.Show(screen, Wide, High, 7.3f, 0);
        stage.Probing = 0;
        var pixels = Read(stage.Painted);
        var marks = new Dictionary<int, Mark>();
        for (int i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            int id = c.r + c.g * 256 + c.b * 65536 - 1;
            if (id < 0 || c.a != 255) continue;
            marks.TryGetValue(id, out var m);
            m.at += new Vector2(i % Wide + 0.5f, i / Wide + 0.5f); m.n++;
            marks[id] = m;
        }
        foreach (var k in marks.Keys.ToList()) { var m = marks[k]; m.at /= m.n; marks[k] = m; }
        return marks;
    }

    static Vector4[] Surfaces()
    {
        stage.Probing = 3;
        stage.Show(screen, Wide, High, 7.3f, 0);
        stage.Probing = 0;
        var t = new Texture2D(Wide, High, TextureFormat.RGBAFloat, false, true);
        RenderTexture.active = stage.Painted; t.ReadPixels(new Rect(0, 0, Wide, High), 0, 0); RenderTexture.active = null;
        var v = t.GetPixels().Select(c => new Vector4(c.r, c.g, c.b, c.a)).ToArray();
        Object.DestroyImmediate(t);
        return v;
    }

    static Color[] Table(float time, float drift)
    {
        stage.Probing = 2;
        stage.Show(screen, Wide, High, time, drift);
        stage.Probing = 0;
        var rt = stage.Probe;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
        var c = t.GetPixels();
        Object.DestroyImmediate(t);
        return c;
    }

    static Color32[] Read(RenderTexture rt)
    {
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, true);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
        var c = t.GetPixels32();
        Object.DestroyImmediate(t);
        return c;
    }
}
