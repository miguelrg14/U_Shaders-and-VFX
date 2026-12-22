# 54 · Ray marching (signed distance fields)

![Ray marching (signed distance fields)](../../../../docs/screenshots/54_Raymarching-SDF.jpg)

- **Demo scene:** `54_Raymarching-SDF.unity`

## Notes

Sphere tracing in a compute shader, drawn as an image effect over the camera image.

- Each pixel builds a ray from the inverse projection and camera-to-world matrices and steps forward by the distance to the closest surface until it is closer than an epsilon.
- Primitives: sphere, box, torus, triangular prism and capped cylinder SDFs. Each shape uses the position and (parent-scaled) scale of its transform; rotation is ignored.
- Combining: union (`min`), smooth blend (polynomial smooth min), cut (`max(a, -b)`) and mask (`max(a, b)`). A shape can blend with its direct children.
- Normals: central differences of the distance field. Shadows: a second march towards the light; a hit gives a fixed shadow intensity, near misses darken with `min(brightness, d * 200)` for a cheap penumbra.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Raymarching.compute`
- **Scripts/**: `Master.cs` (collects shapes into a `ComputeBuffer`, dispatches 8x8 groups in `OnRenderImage`), `Shape.cs` (type, operation, colour, blend strength)

## Implementation notes

- Shapes are sorted by operation and children are written right after their parent, so the kernel can blend a parent with its children in one pass.
- Pixels that miss every surface keep the original camera colour.
- The prism and cylinder SDFs were in the kernel but not reachable from `Shape.ShapeType`; both now have an enum value and were fixed to measure from the shape centre.
