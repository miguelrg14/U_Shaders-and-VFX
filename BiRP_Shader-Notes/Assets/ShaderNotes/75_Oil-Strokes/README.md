# 75 · Oil strokes

![Oil strokes](../../../../docs/screenshots/75_Oil-Strokes.jpg)

- **Demo scene:** `75_Oil-Strokes.unity`

## Notes

A river town at sunset, painted live: a painter in a wheat field, boats, a stone bridge, houses round a church, poplars, hills and clouds. It is all 3D, and none of it is a filter over the picture (that is [note 64](../64_Painterly-Filter/README.md)). Every brush stroke belongs to a point of the world.

1. **Strokes on the surfaces** (`OilStrokes.cs`). About 161,000 strokes are scattered over the triangles, as many per unit of area everywhere, each with the same place and number every run. A stroke is a quad that faces the camera, turned along its surface: walls upwards, roofs down the slope, water sideways, the sky round a slow noise. Thin things (masts, ridges, rails, reeds, wheat, poppies) are strokes laid along a line.
2. **One colour each** (`OilStroke.shader`). The light is worked out at the anchor of the stroke, not per pixel: a colour in the sun and another in shadow for each material, with no black, then a small shift of warm, cool and value that neighbours do not share.
3. **Depth without cut-outs.** Each corner of the quad takes the depth of the plane of its surface. Nearer things cover a stroke, but it hangs over the edges of its own surface, so some edges get lost. Strokes are alpha tested, not sorted: the depth buffer keeps their order, which is the same every frame.
4. **From large to small.** A toned ground (the 3D scene, washed with ochre), big blocks, middle strokes, then thin accents on edges, windows, sails and flowers.
5. **The same number on the screen.** Each stroke has a rank. From far, those of high rank shrink away and the rest grow to cover for them; from near, they come back.
6. **Body** (`OilFinish.shader`). Strokes also write how thick their paint is. The last pass lights that height, adds a shine where it is thick and the weave of the canvas where it is thin.
7. **Life.** Wheat, reeds and poplars bend in gusts, boats rock, the river drifts and mirrors what is above it, smoke rises and the sky turns with its clouds.

## Controls

Tab / 1-9: switch what is shown · Right mouse drag: orbit · Wheel: zoom · Middle mouse drag: pan · Left drag: move the line of the split view

- *Painting*.
- *Before: plain 3D*.
- *Split view*: plain on the left, painted on the right.
- *Big strokes only*.
- *Stuck to the screen*: the "shower door" fault. The same brush strokes fixed to the glass, taking the colour of what is behind them.
- *Relief only*.
- *Stroke directions*: the hue says which way each stroke goes.
- *Blue hour*: another palette and a moon.
- *Repainted 8 times a second*: time goes in steps and every stroke lands a little differently.

The panel on the right sets stroke size, number, relief, colour shift, pictures per second and the camera. **Watch it being painted** starts from the toned ground and draws the strokes, large ones first, in seven seconds.

## Files

- **Shaders/**: `OilCommon.cginc` (motion, light, sky), `OilPlain.shader` (the 3D scene, the toned ground, the shadow), `OilStroke.shader`, `OilScreen.shader` (strokes stuck to the screen), `OilFinish.shader`
- **Scripts/**: `OilWorld.cs` (the town, built in code), `OilStrokes.cs` (scattering and the brush textures), `OilStage.cs` (camera, pictures, panel), `OilPalette.cs`, `OilPreset.cs`
- **Editor/**: `OilScene.cs` (builds the scene), `OilChecks.cs` (the numbers below)

## Measured

*Shader Notes > 75 Measure oil strokes*, at 1280 × 720, time stopped.

How far a stroke moves differently from the surface under it, between two views. The stroke is found by its pixels (their middle), so strokes partly covered by others add a little noise.

| | Surface moves | Stroke differs: mean | 95 % under |
|---|---|---|---|
| Strokes in the world, pan | 3.54 px | 0.30 px | 0.86 px |
| Strokes in the world, turn 0.5° | 4.02 px | 0.39 px | 1.13 px |
| Stuck to the screen, pan | 2.62 px | 2.62 px | 5.61 px |
| Stuck to the screen, turn 0.5° | 5.03 px | 5.03 px | 9.07 px |

| Camera distance | Pixels with no stroke | Strokes seen per 100 × 100 px | Median length of a middle stroke |
|---|---|---|---|
| 28 | 9.4 % | 98 | 29 px |
| 44 (default) | 6.5 % | 121 | 30 px |
| 58 | 5.5 % | 145 | 29 px |

Where there is no stroke, the toned ground shows. The length of a stroke holds; the number seen grows with distance because more small things come into view, each cutting strokes into more pieces.

Popping: the largest change of one stroke's size between two frames at 60 a second, as a share of its size.

| | Largest | Strokes that change more than 0.1 |
|---|---|---|
| Camera drifting | 0.008 | none |
| Zoom, 30 % a second | 0.056 | none |
| Turning, 60° a second | 0.30 | 0.04 % |

### Cost

Windows player at 1280 × 720, frames a second without a cap, on the two cards of one laptop. Other programs shared the machine (on a busy one the Intel card fell to 26–60), so take them as a guide.

| | Intel UHD Graphics | GTX 1660 Ti |
|---|---|---|
| Painting | 77 | 320 |
| Split view | 60 | 289 |
| Blue hour | 76 | 253 |
| Plain 3D | 132 | 348 |

The strokes cost mostly vertices (four for each), not pixels, so *Number* and *Stroke size* do not change the speed much.

## Implementation notes

- Everything is drawn by one command buffer: a shadow map (2048², only when the palette changes), the mirrored scene at a third of the size for the water, then ground, strokes and the last pass. No Unity lights or cameras culling.
- Strokes are still meshes grouped by layer and place; groups out of view are skipped. No compute shaders or instancing, so that WebGL 2 can run it. It has not been run in a browser.
- Sky strokes are a dome round the town; the camera can go all round, but the picture is composed for the front.

## References

- Barbara J. Meier, *Painterly rendering for animation* (SIGGRAPH 1996): strokes anchored to particles on surfaces, to avoid the shower door.
- Aaron Hertzmann, *Painterly rendering with curved brush strokes of multiple sizes* (SIGGRAPH 1998): large first, then small.
- Aaron Hertzmann, *Fast paint texture* (NPAR 2002): lighting a height map of the strokes.
