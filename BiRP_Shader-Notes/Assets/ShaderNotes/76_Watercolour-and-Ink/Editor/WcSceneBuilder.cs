using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WcSceneBuilder
{
    public const string Folder = "Assets/ShaderNotes/76_Watercolour-and-Ink";
    public const string ScenePath = Folder + "/76_Watercolour-and-Ink.unity";

    [MenuItem("Shader Notes/76 Build watercolour scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var c = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
        cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowMSAA = false;
        var stage = c.AddComponent<WcStage>();
        stage.enabled = false;
        stage.scene = Shader.Find("Hidden/ShaderStudy/WcScene");
        stage.pen = Shader.Find("Hidden/ShaderStudy/WcInk");
        stage.paint = Shader.Find("Hidden/ShaderStudy/WcPaint");
        stage.enabled = true;

        var info = new GameObject("Demo Info").AddComponent<DemoInfo>();
        info.title = "76 · Watercolour and Ink";
        info.description = "A temple garden in 3D, painted live as a page of a travel sketchbook.\n\nPaint is kept as the light it takes away, so washes over washes multiply and white is bare paper. Each wash darkens where it dries at its edge, settles in the grain of the paper and runs into its neighbour where it was wet. A pen draws over it: strokes fixed to the world, and outlines found where objects, distances or facings change.";
        info.controls = "Tab / 1-9: switch what is shown\nRight mouse drag: orbit · Wheel: zoom · Left drag: move the line of the split view\nN / B: next / previous demo · M: menu · H: hide the panels";

        var presets = new (string, WcStage.View)[]
        {
            ("Painting", WcStage.View.Painting), ("Before: plain 3D", WcStage.View.Plain), ("Split view", WcStage.View.Split),
            ("Washes only", WcStage.View.Washes), ("Ink only", WcStage.View.Ink), ("Wet in wet", WcStage.View.Wet),
            ("Ink wash, one colour", WcStage.View.Sumi), ("Night", WcStage.View.Night), ("Paper and settling only", WcStage.View.Paper)
        };
        var switcher = new GameObject("Variants").AddComponent<DemoVariantSwitcher>();
        switcher.allowNone = false;
        switcher.variants = presets.Select(v =>
        {
            var p = c.AddComponent<WcPreset>(); p.enabled = false; p.view = v.Item2;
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
