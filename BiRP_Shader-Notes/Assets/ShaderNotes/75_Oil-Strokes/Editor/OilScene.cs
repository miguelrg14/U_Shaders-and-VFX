using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OilScene
{
    public const string Folder = "Assets/ShaderNotes/75_Oil-Strokes";
    public const string ScenePath = Folder + "/75_Oil-Strokes.unity";

    [MenuItem("Shader Notes/75 Build oil strokes scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var c = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
        cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowMSAA = false;
        var stage = c.AddComponent<OilStage>();
        stage.enabled = false;
        stage.plain = Shader.Find("Hidden/ShaderStudy/OilPlain");
        stage.stroke = Shader.Find("Hidden/ShaderStudy/OilStroke");
        stage.glass = Shader.Find("Hidden/ShaderStudy/OilScreen");
        stage.finish = Shader.Find("Hidden/ShaderStudy/OilFinish");
        stage.enabled = true;

        var info = new GameObject("Demo Info").AddComponent<DemoInfo>();
        info.title = "75 · Oil Strokes";
        info.description = "A 3D river town painted live, one brush stroke at a time.\n\nEach stroke is stuck to a point of a surface, turned along it and given one colour, that of the light there. So the paint stays on the world when the camera moves, unlike a filter over the picture. Large strokes go first, smaller ones on top, the smallest only on edges and bright things; a last pass lights the thickness of the paint.";
        info.controls = "Tab / 1-9: switch what is shown\nRight mouse drag: orbit · Wheel: zoom · Middle mouse drag: pan · Left drag: move the line of the split view\nN / B: next / previous demo · M: menu · H: hide the panels";

        OilPreset P(System.Action<OilPreset> f) { var p = c.AddComponent<OilPreset>(); p.enabled = false; f(p); return p; }
        var presets = new (string, OilPreset)[]
        {
            ("Painting", P(p => { })),
            ("Before: plain 3D", P(p => p.view = OilStage.View.Plain)),
            ("Split view", P(p => p.view = OilStage.View.Split)),
            ("Big strokes only", P(p => p.bigOnly = true)),
            ("Stuck to the screen", P(p => p.view = OilStage.View.Glass)),
            ("Relief only", P(p => p.reliefOnly = true)),
            ("Stroke directions", P(p => p.directions = true)),
            ("Blue hour", P(p => p.blueHour = true)),
            ("Repainted 8 times a second", P(p => p.rate = 8))
        };
        var switcher = new GameObject("Variants").AddComponent<DemoVariantSwitcher>();
        switcher.allowNone = false;
        switcher.variants = presets.Select(v => new DemoVariantSwitcher.Variant { label = v.Item1, behaviours = new Behaviour[] { v.Item2 } }).ToArray();
        presets[0].Item2.enabled = true;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);

        var list = EditorBuildSettings.scenes.ToList();
        if (list.All(s => s.path != ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
    }
}
