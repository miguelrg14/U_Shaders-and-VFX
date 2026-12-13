# 59 · Billboard shader

- **Demo scene:** `59_Billboard-Shader.unity`

## Notes

Camera-facing quads without any script.

- The object pivot is moved to view space with `UNITY_MATRIX_V`, then the vertex offset is added there, so the quad stays parallel to the screen.
- Projecting with `UNITY_MATRIX_P` afterwards keeps perspective and depth, so billboards still sort and intersect with the scene.
- The pivot is read from the translation column of `unity_ObjectToWorld`, so batching must be off: batched meshes are already in world space and lose their own pivot.

## Files

- **Shaders/**: `LookAt.shader`
- **Materials/**: `LookAt.mat`

## Implementation notes

- `"DisableBatching" = "True"` tag added to the shader for the reason above.
- Spherical billboard (faces the camera on every axis); a cylindrical one would only rotate around Y.
