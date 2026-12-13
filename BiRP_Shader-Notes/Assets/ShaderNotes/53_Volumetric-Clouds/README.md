# 53 · Volumetric clouds

- **Demo scene:** `53_Volumetric-Clouds.unity`

## Notes

Real-time clouds rendered as a full-screen image effect that ray-marches through an axis-aligned box (the `Container`).

- **Density:** a low-frequency 3D shape texture (Worley/Perlin-Worley, 4 channels with weights) is eroded by a higher-frequency detail texture. A 2D weather map and a height gradient decide where clouds can exist.
- **Noise baking:** `NoiseGenCompute.compute` builds the tiling 3D Worley textures, `WeatherMapGen.compute` the weather map. They are regenerated in the editor when the settings change and can be saved as `Texture3D` assets.
- **Lighting:** for every density sample a short secondary march towards the sun accumulates optical depth (Beer's law). A two-lobe Henyey-Greenstein phase function gives the bright forward-scattering rim. `darknessThreshold` keeps the inside of the clouds from going black.
- **Ray offset:** the start of each ray is jittered with a blue-noise texture so the step pattern turns into fine noise instead of banding.
- **Scene depth:** the march stops at `_CameraDepthTexture`, so terrain and objects cut into the clouds correctly.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Clouds.shader` (image effect), `CloudDebug.cginc`, `Compute/NoiseGenCompute.compute`, `Compute/WeatherMapGen.compute`, `Compute/SimplexNoise.compute`, `Compute/Copy.compute`, `Compute/Slicer.compute`
- **Scripts/**: `CloudMaster.cs` (sets every uniform and blits in `OnRenderImage`), `Noise/` (noise and weather map generators + settings), `Editor/` (inspectors that regenerate the noise), `ContainerVis.cs`
- **Settings/**: Worley settings for each channel of the shape/detail textures and the weather map
- **Materials/**: `Sky.mat` (procedural skybox)
- **Textures/**: `BlueNoise.png`

## Implementation notes

- Box intersection: slab method, `rayBoxDst` returns distance to the box and distance inside it.
- Step size is fixed along the view ray; the light march uses `numStepsLight` steps and `lightAbsorptionTowardSun`.
- Final colour: `transmittance * background + lightEnergy * sunColour`, with an early exit when transmittance is almost 0.
- Gamma colour space in this project: values tuned in linear space look a bit brighter here.
