using UnityEngine;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Bakes a Unity Gradient into a gradient-map texture. With "testing" on, the texture is
/// rebuilt every frame and applied to this sprite only (MaterialPropertyBlock), so the
/// gradient can be edited live without touching the shared material asset.
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(SpriteRenderer))]
public class GradientMapper : MonoBehaviour {

	[Header("Gradient map parameters")]
	public Vector2Int gradientMapDimensions = new Vector2Int(128, 32);
	public Gradient gradient = new Gradient();

	[Header("Enable testing")]
	public bool testing = false;

	private SpriteRenderer spriteRenderer;
	private MaterialPropertyBlock block;

	[HideInInspector]
	public Texture2D texture;

	private void OnEnable() {
		spriteRenderer = GetComponent<SpriteRenderer>();
		block = new MaterialPropertyBlock();
	}

	void Update () {
		if (testing) {
			BakeTexture();
			spriteRenderer.GetPropertyBlock(block);
			block.SetTexture("_GradientMap", texture);
			spriteRenderer.SetPropertyBlock(block);
		} else if (spriteRenderer != null && spriteRenderer.HasPropertyBlock()) {
			// Back to the texture assigned in the material
			spriteRenderer.SetPropertyBlock(null);
		}
	}

	public void BakeTexture() {
		int w = Mathf.Max(2, gradientMapDimensions.x);
		int h = Mathf.Max(1, gradientMapDimensions.y);
		// Reuse the texture: creating a new one every frame leaks memory
		if (texture == null || texture.width != w || texture.height != h) {
			DestroyTexture();
			texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.hideFlags = HideFlags.DontSave;
		}
		for (int x = 0; x < w; x++) {
			Color color = gradient.Evaluate((float) x / (w - 1));
			for (int y = 0; y < h; y++) {
				texture.SetPixel(x, y, color);
			}
		}
		texture.Apply();
	}

	void OnDisable() {
		if (spriteRenderer != null) {
			spriteRenderer.SetPropertyBlock(null);
		}
		DestroyTexture();
	}

	void DestroyTexture() {
		if (texture == null) return;
		if (Application.isPlaying) Destroy(texture); else DestroyImmediate(texture);
		texture = null;
	}
}

#if UNITY_EDITOR
[CustomEditor(typeof(GradientMapper))]
public class GradientMapperEditor : Editor {

	const string folder = "Assets/GradientMaps";

	public override void OnInspectorGUI () {
		GradientMapper gradientMapper = target as GradientMapper;
		DrawDefaultInspector();
		if (gradientMapper.testing) {
			EditorGUILayout.HelpBox("Testing is active: the gradient is applied live to this sprite.", MessageType.Warning, true);
		}
		if (GUILayout.Button("Make Gradient Map")) {
			gradientMapper.BakeTexture();
			if (!AssetDatabase.IsValidFolder(folder)) {
				AssetDatabase.CreateFolder("Assets", "GradientMaps");
			}
			string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/gradient_map.png");
			File.WriteAllBytes(path, gradientMapper.texture.EncodeToPNG());
			AssetDatabase.ImportAsset(path);
			Debug.Log("Gradient map saved to " + path);
		}
	}
}
#endif
