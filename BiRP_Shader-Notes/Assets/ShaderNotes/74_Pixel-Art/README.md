# 74 · Pixel art

![Pixel art](../../../../docs/screenshots/74_Pixel-Art.jpg)

- **Demo scene:** `74_Pixel-Art.unity`

## Notes

A windmill village on a cliff: a stream that falls into the sea, a boat, a walker, smoke and birds. It is all 3D, drawn at 320 × 180 (or 240 × 135, 160 × 90) and enlarged by a whole number. Drawing small is only the start: that alone shimmers and looks muddy. The rest is here.

1. **Whole pixels** (`PixelStage.cs`). The camera is orthographic and only moves by whole pixels of the small picture. The part of a pixel left over moves the enlarged picture on the screen, so motion stays smooth and nothing crawls. Small moving things (walker, boat, birds, smoke) sit on the same grid. The zoom is the screen height divided by the lines, rounded; the small picture is made as large as needed to fill the window.
2. **Two steps.** `PixelThing.shader` draws no colour: material, amount of light, lamp light, object, normal and depth. `PixelCompose.shader` picks the colour of each pixel. `PixelPresent.shader` enlarges. All render targets have one sample: the 4 × MSAA of the quality level never touches the pixels.
3. **Few colours** (`PixelPalette.cs`). Each material has five steps of light. In OKLab, shadows are darker and lean to blue violet, lights lean to yellow; then each step becomes the nearest of 32 colours. Other choices: 24 colours found by k-means from the picture itself (read back once), four tones, or no palette.
4. **Dithering only where it helps.** Between two steps, pixels are mixed by a Bayer 4 × 4, Bayer 8 × 8 or blue noise threshold (made by void and cluster), but only near half way, and only on large surfaces: grass, sea, sky, lamp light. Walls, leaves and people stay flat. The pattern moves with the world, not with the screen.
5. **Lines.** Where a pixel is farther than its neighbour by more than the slope of both surfaces explains, the farther one takes the darkest step of the nearer material. Of a solid 2 × 2 of line pixels, one gives way. Convex edges of one object get a line one step lighter, on one side only.
6. **Moving by hand.** Walker, boat, sails, water, clouds and their shadows move 10 times a second (8, 12 or every frame); the camera does not. The reflection is the island drawn upside down, shaken by whole pixels and broken into lines; foam is drawn round the cliff from the same outline that builds it.
7. **Dusk.** Another row of colours for every material, and a third one for lamp light. Near a lamp, pixels change to that row, dithered at the rim; in the air the same makes a halo.
8. **Old screen** (panel): dark gaps between rows and a faint mask of three lights.

## Controls

Tab / 1-9: switch what is shown · Right mouse drag: orbit · Wheel: zoom · Middle mouse drag: pan · Left drag: move the line of the split view

- *Pixel art*.
- *Before: just pixelated*: the same island, smooth light, no grid, no lines, every frame.
- *Split view*: before on the left, after on the right.
- *Stable pixels only*: the grid, with smooth colour.
- *No lines*.
- *Palette from the picture*.
- *4 tones*.
- *Where the lines go*: dark lines in black, light ones in red.
- *Dusk with lamps*.

The panel on the right sets resolution, palette, dithering, lines, pictures per second, day or dusk, the camera (drifts, turns, still) and the old screen.

## Files

- **Shaders/**: `PixelThing.shader` (what is where, shadow of the sun), `PixelCompose.shader` (colour, dithering, lines, sky), `PixelPresent.shader` (enlarging, split, old screen)
- **Scripts/**: `PixelStage.cs` (camera, pictures, panel), `PixelWorld.cs` (the island, built in code), `PixelShapes.cs` (mesh builder), `PixelPalette.cs` (OKLab, ramps, k-means, dither patterns), `PixelPreset.cs`
- **Editor/**: `PixelArtScene.cs` (builds the scene), `PixelArtChecks.cs` (the numbers below)

## Measured

*Shader Notes > 74 Measure pixel art*, at 1280 × 720 (small picture 322 × 182), time stopped.

Shimmer: share of the small pixels that change while the camera moves a little, after taking away the whole pixels that the screen moves.

| | Pan, 0.25 pixel a step | Turn, 0.25° a step |
|---|---|---|
| Just pixelated | 6.46 % | 3.90 % |
| Pixel art | 0.00 % | 2.80 % |

The grid cures sliding, not turning: when the view turns, edges have to be drawn again.

| Picture | Colours used | Mean OKLab distance to the 32 colours |
|---|---|---|
| Just pixelated | 937 | 0.028 |
| Pixel art | 32 | 0 |
| Palette from the picture | 24 (0.001 from its own) | 0.032 |
| 4 tones | 4 | 0.046 |
| Dusk | 29 | 0 |

The wanted colour of a step is on average 0.051 (OKLab) from the palette colour that stands for it.

Lines: 1,605 dark and 170 light pixels in the default view; none of them in a solid 2 × 2 block (7.5 % of the dark ones were, before one of each square gave way).

### Cost

Windows player at 1280 × 720, frames a second without a cap, on the two cards of one laptop, lowest and highest of two runs. Other programs shared the machine, so take them as a guide.

| | Intel UHD Graphics | GTX 1660 Ti |
|---|---|---|
| Pixel art | 291–355 | 540–877 |
| Split view (the island twice) | 245–297 | 455–657 |
| Dusk | 329–336 | 533–882 |
| Turning, 320 × 180 | 323–326 | 729–742 |

## Implementation notes

- The mirrored island, the island and the shadow map (1024²) are drawn every frame through one command buffer; no Unity lights, cameras or culling.
- The sea, sky, clouds and water lines are worked out in the shaders; there are no textures besides the small tables.
- Everything is chosen for WebGL 2: fragment shaders, two render targets (8 bit and half float), no compute. It has not been run in a browser.
- The project is in gamma space: the smooth "before" picture is lit in linear light and converted by the shader.

## References

- Björn Ottosson, *A perceptual color space for image processing* (2020): OKLab.
- Bryce E. Bayer, *An optimum method for two-level rendition of continuous-tone pictures* (1973): ordered dithering.
- Robert Ulichney, *The void-and-cluster method for dither array generation* (1993): blue noise.
- Timothy Gerstner et al., *Pixelated Image Abstraction* (NPAR 2012): palettes and small pictures.
