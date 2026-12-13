# 55 · Ray marching a fractal (Mandelbulb)

- **Demo scene:** `55_Raymarching-Fractal.unity`

## Notes

Same sphere-tracing loop as note 54, with the Mandelbulb distance estimator instead of primitive SDFs.

- The estimator iterates `z = z^power + c` in spherical coordinates and keeps the running derivative `dr`; the distance is `0.5 * log(r) * r / dr`.
- Colour: `dot(normal * 0.5 + 0.5, -lightDir)` mixed with `escapeIterations / 16` using two colour weights; normals by central differences.
- `marchSteps / darkness` multiplies the result: rays that needed many steps (creases, silhouettes) get a different brightness, a cheap ambient occlusion. `blackAndWhite` fades to grey.
- In Play mode `power` ping-pongs inside `powerRange` (1.5 to 12) at `powerIncreaseSpeed`, so the shape keeps morphing; letting it grow without limit ends in a shapeless noisy ball.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Fractal.compute`
- **Scripts/**: `FractalMaster.cs` (camera matrices, power, colours, dispatch in `OnRenderImage`)

## Implementation notes

- Iteration count and epsilon trade detail for speed; the fractal is very sensitive to both.
- Missing-script components from the original scene (post-processing stack) were removed.
