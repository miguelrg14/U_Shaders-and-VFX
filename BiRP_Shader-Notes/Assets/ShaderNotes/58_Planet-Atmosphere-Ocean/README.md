# 58 · Planet atmosphere and ocean

![Planet atmosphere and ocean](../../../../docs/screenshots/58_Planet-Atmosphere-Ocean.jpg)

- **Demo scene:** `58_Planet-Atmosphere-Ocean.unity`

## Notes

Both effects are full-screen passes that reconstruct a world-space view ray per pixel and intersect it with spheres analytically (`raySphere` in `Math.cginc`), using `_CameraDepthTexture` to know where the solid planet is.

**Ocean** (`OceanEffect.shader`)

- Distance through water = `min(exit distance, scene depth) - entry distance`. Colour lerps from shallow to deep with `1 - exp(-depth * depthMultiplier)`, alpha the same with `alphaMultiplier`, so coasts fade out.
- Waves: two normal maps sampled tri-planarly on the sphere and scrolled in different directions, blended with the sphere normal.
- Lighting: `saturate(dot(sphereNormal, dirToSun))` diffuse plus a Gaussian specular term on the wave normal driven by `smoothness`.

**Atmosphere** (`Atmosphere.shader`)

- The view ray is clipped to the atmosphere shell and to the planet/ocean, then sampled at `numInScatteringPoints`.
- At each sample: local density `exp(-h * falloff) * (1 - h)`, optical depth towards the sun and back towards the camera, transmittance `exp(-depth * scatteringCoefficients)`.
- Scattering coefficients are `(400 / wavelength)^4 * strength`, which makes blue scatter most: blue sky by day, red sunsets at the terminator.
- Optical depth along a straight line only depends on height and angle, so `AtmosphereTexture.compute` bakes it into a 2D lookup texture once.
- Blue-noise dithering hides the banding of the few samples.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Atmosphere.shader`, `OceanEffect.shader`, `AtmosphereTexture.compute`, `Includes/Math.cginc`, `Includes/Triplanar.cginc`, `PlanetSurface.shader` (vertex-colour surface shader for the planet)
- **Scripts/**: `PlanetEffects.cs` (fills both materials, bakes the optical depth texture, chains the two passes in `OnRenderImage`), `PlanetMesh.cs` (cube-sphere planet with fractal noise heights and vertex colours)
- **Materials/**: `M_Planet.mat`
- **Textures/**: `BlueNoise.png`, `WaveNormalA.png`, `WaveNormalB.png`

## Implementation notes

- Order matters: ocean first, then atmosphere, so the atmosphere also scatters over the water.
- The atmosphere stops at the ocean sphere too (`oceanRadius`), otherwise light would scatter through the water.
- The camera renders a depth texture (`DepthTextureMode.Depth`), required by both passes.
- Settings are the Earth-like defaults; the planet in the original game came from a full generator, here it is a small noise-displaced cube sphere.
