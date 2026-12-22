# 59 · Billboard shader

![Billboard shader](../../../../docs/screenshots/59_Billboard-Shader.jpg)

- **Demo scene:** `59_Billboard-Shader.unity`

## Notes

Camera-facing quads without any script doing the rotation.

- The object pivot (translation column of `unity_ObjectToWorld`) is moved to view space with `UNITY_MATRIX_V`, then the vertex offset scaled by the object scale is added there, so the quad stays parallel to the screen.
- Projecting with `UNITY_MATRIX_P` afterwards keeps perspective and depth, so billboards still sort and intersect with the scene.
- Spherical billboard: it faces the camera on every axis. A cylindrical one would keep the Y axis and only rotate around it.
- The fragment shader draws a procedural disc with a ring and `clip`s the corners, so the shape reads the same from any angle.

## Files

- **Shaders/**: `LookAt.shader`
- **Materials/**: `LookAt.mat`
- **Scripts/**: `BillboardField.cs` (spawns the ground and 80 quads with random colours, bobs them up and down)

## Implementation notes

- The pivot is read from `unity_ObjectToWorld`, so batching must be off (`"DisableBatching" = "True"`): batched meshes are already in world space and lose their own pivot.
- Only the local vertex offset is added in view space, not the world position: adding `mul(unity_ObjectToWorld, vertex)` would add the translation twice and only work for objects at the origin.
- Per-object colour comes from a `MaterialPropertyBlock`, so all quads share one material.
