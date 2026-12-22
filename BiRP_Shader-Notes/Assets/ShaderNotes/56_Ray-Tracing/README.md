# 56 · Ray tracing (path tracer)

![Ray tracing (path tracer)](../../../../docs/screenshots/56_Ray-Tracing.jpg)

- **Demo scene:** `56_Ray-Tracing.unity`

## Notes

A Monte Carlo path tracer that runs entirely in a compute shader and renders into a `RenderTexture` shown by an image effect.

- **Rays:** one ray per pixel with a random sub-pixel offset (anti-aliasing) and an optional thin-lens offset (depth of field, `focusDistance`).
- **Geometry:** every mesh is flattened into world-space triangles and organised in a bounding volume hierarchy (`BVH.cs`), uploaded as structured buffers. Traversal uses an explicit stack in the kernel.
- **Bounces:** diffuse direction = `normalize(normal + randomDirection)` (cosine-weighted); specular = reflection lerped by `specularProbability`; glass = refraction with Snell's law; the full Fresnel equations (average of both polarizations) give the probability of following the reflected or the refracted ray.
- **Accumulation:** every frame adds its samples to an accumulation texture and `Display.shader` divides by the frame count. Space resets it. With one sample per pixel the image needs around 10-20 seconds to lose most of the noise.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `RayCompute.compute` (kernel), `RayCommon.hlsl` (structs, random numbers, intersections), `Display.shader` (shows/accumulates the result)
- **Scripts/**: `RayComputeManager.cs` (buffers, BVH build, dispatch), `RayTraceDisplay.cs`, `Types/` (BVH, mesh info, model, material), `Helpers/` (compute buffer and maths utilities)

## Implementation notes

- Random numbers: PCG hash seeded with the pixel index and the frame number; random directions from three normally distributed values (uniform on the sphere).
- The original sphere mesh (a 9 MB OBJ) was replaced with Unity's built-in sphere to keep the repository small; the BVH makes the triangle count irrelevant for speed.
- Only runs in Play mode (`IsRendering`); in edit mode the camera shows the normal raster view.
- Sky: simple gradient plus sun disc when `useSky` is on, otherwise only emissive objects light the scene.
