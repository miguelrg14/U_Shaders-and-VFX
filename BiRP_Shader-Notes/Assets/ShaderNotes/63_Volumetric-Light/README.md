# 63 · Volumetric light (sun shafts)

![Volumetric light (sun shafts)](../../../../docs/screenshots/63_Volumetric-Light.jpg)

- **Demo scene:** `63_Volumetric-Light.unity`

## Notes

Air with dust in it scatters some of the light that crosses it, so a sunbeam can be seen from the side.

1. **Sun map.** An orthographic camera placed at the sun draws the scene with a replacement shader that writes the distance along the light: a shadow map made by hand.
2. **Ray march.** From the eye to the scene, each pixel's ray is walked in 32 steps. A step adds light if the sun map says the sun gets there, dimmed by the air already crossed (Beer-Lambert) and by drifting dust (value noise).
3. **Phase function.** Dust sends most light onwards (Henyey-Greenstein), so shafts are brighter looking towards the sun.
4. **Jitter and blur.** All rays starting at the same distance give bands. Starting each one at a different point turns them into grain, and a blur that respects depth removes it. Variants 3 to 5 show the three stages with 12 steps.
5. **Upsample.** It runs at half size. Each pixel of the final picture takes, from the four around it, those nearest to its own depth, so the shafts keep sharp edges behind the columns.

## Controls

Tab / 1-9: switch effect variant · 0: effect off

## Files

- **Shaders/**: `VolumetricLight.shader`, `SunMapDepth.shader`
- **Scripts/**: `VolumetricLight.cs`

## Implementation notes

- The sun map is drawn by the script instead of reading Unity's own shadow map, whose cascades and format change between platforms. It costs a second pass over the scene and works the same in WebGL.
- Rays stop at 18 m. Through an open window they would go on for the whole reach of the sun and turn it plain white.
- The shafts are added with a screen blend, so bright areas approach white instead of clipping.
