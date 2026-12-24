using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HtSceneBuilder
{
    public const string Folder = "Assets/ShaderNotes/77_Hatching-and-Halftone";
    public const string ScenePath = Folder + "/77_Hatching-and-Halftone.unity";

    [MenuItem("Shader Notes/77 Build hatching scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var c = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
        cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowMSAA = false;
        var stage = c.AddComponent<HtStage>();
        stage.enabled = false;
        stage.scene = Shader.Find("Hidden/ShaderStudy/HtScene");
        stage.press = Shader.Find("Hidden/ShaderStudy/HtPrint");
        stage.enabled = true;

        var info = new GameObject("Demo Info").AddComponent<DemoInfo>();
        info.title = "77 · Hatching and Halftone";
        info.description = "A lighthouse in a storm, in 3D, printed live in several ways.\n\nFor the pen, the burin and the gouge, every surface carries its own coordinates: lines run along them, so they bend with the form and stay on it. Their spacing is kept in pixels: between one distance and twice as far every other line thins away.\n\nThe comic, the riso and the newspaper screen the picture on the page, ink over ink.";
        info.controls = "Tab / 1-9: switch the print\nRight mouse drag: orbit · Wheel: zoom · Left drag: move the line of the split view\nN / B: next / previous demo · M: menu · H: hide the panels";

        var presets = new (string, HtStage.Look)[]
        {
            ("Pen hatching", HtStage.Look.Hatching), ("Engraving", HtStage.Look.Engraving), ("Linocut", HtStage.Look.Linocut),
            ("Comic halftone", HtStage.Look.Comic), ("Riso, two inks", HtStage.Look.Riso), ("Stipple", HtStage.Look.Stipple),
            ("Before: plain 3D", HtStage.Look.Plain), ("Split view", HtStage.Look.Split), ("Newspaper", HtStage.Look.Newspaper)
        };
        var switcher = new GameObject("Variants").AddComponent<DemoVariantSwitcher>();
        switcher.allowNone = false;
        switcher.variants = presets.Select(v =>
        {
            var p = c.AddComponent<HtPreset>(); p.enabled = false; p.look = v.Item2;
            return new DemoVariantSwitcher.Variant { label = v.Item1, behaviours = new Behaviour[] { p } };
        }).ToArray();
        switcher.variants[0].behaviours[0].enabled = true;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);

        var list = EditorBuildSettings.scenes.ToList();
        if (list.All(s => s.path != ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
    }
}
