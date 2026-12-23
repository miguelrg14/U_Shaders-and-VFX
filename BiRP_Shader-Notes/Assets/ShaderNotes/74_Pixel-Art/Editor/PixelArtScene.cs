using System.Linq;
using ShaderStudy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PixelArtScene
{
    public const string Folder = "Assets/ShaderNotes/74_Pixel-Art";
    public const string ScenePath = Folder + "/74_Pixel-Art.unity";

    [MenuItem("Shader Notes/74 Build pixel art scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var c = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
        cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowMSAA = false;
        var stage = c.AddComponent<PixelStage>();
        stage.enabled = false;
        stage.thing = Shader.Find("Hidden/ShaderStudy/PixelThing");
        stage.compose = Shader.Find("Hidden/ShaderStudy/PixelCompose");
        stage.present = Shader.Find("Hidden/ShaderStudy/PixelPresent");
        stage.enabled = true;

        var info = new GameObject("Demo Info").AddComponent<DemoInfo>();
        info.title = "74 · Pixel Art";
        info.description = "The island is 3D. It is drawn very small and enlarged by a whole number, but that alone gives a shimmering, muddy picture.\n\nWhat makes it pixel art: the camera moves by whole pixels and the screen gives back the rest; each material has a few steps of light, cool in shadow and warm in the sun, taken from 32 colours; lines one pixel wide; and water and people move 10 times a second.";
        info.controls = "Tab / 1-9: switch what is shown\nRight mouse drag: orbit · Wheel: zoom · Middle mouse drag: pan · Left drag: move the line of the split view\nN / B: next / previous demo · M: menu · H: hide the panels";

        PixelPreset P(System.Action<PixelPreset> f) { var p = c.AddComponent<PixelPreset>(); p.enabled = false; f(p); return p; }
        var presets = new (string, PixelPreset)[]
        {
            ("Pixel art", P(p => { })),
            ("Before: just pixelated", P(p => { p.before = true; p.stable = false; p.outlines = false; p.rate = 0; p.dithering = PixelStage.Dithering.None; })),
            ("Split view", P(p => p.split = true)),
            ("Stable pixels only", P(p => { p.smooth = true; p.outlines = false; })),
            ("No lines", P(p => p.outlines = false)),
            ("Palette from the picture", P(p => p.colours = PixelColours.FromPicture)),
            ("4 tones", P(p => p.colours = PixelColours.FourTones)),
            ("Where the lines go", P(p => p.showLines = true)),
            ("Dusk with lamps", P(p => p.dusk = true))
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
