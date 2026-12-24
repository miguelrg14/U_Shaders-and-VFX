# 77 · Hatching and halftone

![Hatching and halftone](../../../../docs/screenshots/77_Hatching-and-Halftone.jpg)

- **Demo scene:** `77_Hatching-and-Halftone.unity`

## Notes

A lighthouse on its rock in a storm, a steam launch, gulls, the sweeping beam and a heavy sky, all 3D and printed live in several ways.

**Looks that live on the surfaces.** Every vertex carries two coordinates along its surface, in world units: rings round the tower and the funnel, level lines on rock facets and walls, lines that run along the waves and bend over them, streaks that curl round the clouds. A line is where a coordinate is a whole number of periods, so it stays on its surface when the camera moves.

- **Spacing on screen.** The period is the power of two that puts lines between half and all of the wanted number of pixels apart. Between one power and the next every other line thins to nothing while the rest swell, so the share covered is the tone at every distance and nothing pops. A line is known by where it lies, so its wave, pressure and breaks go with it from level to level.
- **Pen hatching:** up to three families, one after another as it gets darker, wobbled, pressed unevenly and broken in the light.
- **Engraving:** one family that swells and thins with the tone.
- **Linocut:** white gouges with pointed ends cut out of black, and a second flat colour that does not quite register.
- **Stipple:** points pushed apart in a tile; their radius carries the tone. They are placed on the surface but drawn round on screen. Two sets of dots, one twice as far apart, hand over with distance.

**Looks screened on the page** (`HtPrint.shader`). The **comic** splits the flat colour into cyan, magenta, yellow and black dots at 15, 75, 0 and 45 degrees, multiplied on the paper, with a bold outline. The **riso** mixes two inks by blue noise grain, the **newspaper** by coarse dots on newsprint. These screens belong to the page, as in print, and the picture moves under them.

**Outlines** are found where object, distance or facing change.

## Controls

Tab / 1-9: switch the print · Right mouse drag: orbit · Wheel: zoom · Left drag: move the line of the split view

1. Pen hatching · 2. Engraving · 3. Linocut · 4. Comic halftone · 5. Riso, two inks · 6. Stipple · 7. Before: plain 3D · 8. Split view (any two looks, chosen in the panel) · 9. Newspaper

The panel sets the spacing, the angle of lines and screens, contrast, misregistration, the inks, the paper, pictures per second (every frame, 8 or 12) and the camera.

## Files

- **Shaders/**: `HtCommon.cginc`, `HtScene.shader` (surfaces, sea, sky, beam, lines, stipple), `HtPrint.shader` (outlines, screens, paper)
- **Scripts/**: `HtWorld.cs` (the scene, built in code), `HtStage.cs` (camera, passes, panel, tone curves), `HtTextures.cs` (noise, points, dot sizes, blue noise), `HtPreset.cs`
- **Editor/**: `HtSceneBuilder.cs`, `HtChecks.cs` (the numbers below)

## Measured

*Shader Notes > 77 Measure hatching*, at 1280 × 720.

| Look | Tone: ink against wanted tone over 17 greys, mean / largest, without correction | with it |
|---|---|---|
| Pen hatching | 0.6 / 2.5 % | 0.2 / 2.5 % |
| Engraving | 0.3 / 2.0 % | 0.1 / 2.0 % |
| Linocut | 0.9 / 6.8 % | 0.5 / 6.8 % |
| Comic (black plate) | 0.7 / 2.1 % | 0.0 / 0.1 % |
| Riso (dark ink) | 9.4 / 16.0 % | 0.2 / 0.5 % |
| Stipple | 1.5 / 2.7 % | 0.2 / 1.9 % |
| Newspaper (dark ink) | 0.6 / 2.1 % | 0.0 / 0.1 % |

The correction curve of each look is the inverse of what it printed uncorrected, at 17 points (`HtStage.Curves`). The largest errors left are at solid black (the pen stops at 97.5 %) and, for the linocut, in the palest greys, where thin cuts cannot be left.

**Lines on their surfaces.** The camera moves a little with time stopped. Ink at a point of a surface is compared with ink at the same point afterwards, and with ink at the same pixel.

| | Pan 0.1 units (surfaces move 3.2 px): same point / same pixel | Turn 0.25° (1.5 px) |
|---|---|---|
| Pen hatching | 1.5 / 18.1 % | 5.3 / 11.8 % |
| Engraving | 0.9 / 13.6 % | 4.9 / 10.2 % |
| Linocut | 0.9 / 11.7 % | 3.8 / 8.1 % |
| Stipple | 5.3 / 33.3 % | 7.4 / 22.9 % |
| Comic, screen fixed to the page, for comparison | 40.1 / 3.8 % | 22.5 / 1.5 % |

**Spacing near and far.** A grey card seen from 6 to 390 units: engraved lines stay 4.6 to 7.2 px apart, stipple dots 4.8 to 6.2 px.

**Level changes.** The card moves away in 339 steps of 0.25 %. Mean change of its middle between steps, median / largest: hatching 3.3 / 3.9 %, engraving 3.0 / 3.8 %, linocut 2.1 / 2.9 %, stipple 4.7 / 5.0 %. No step stands out, so nothing pops.

**Still camera.** The same instant drawn twice: 0 % of pixels change. 1/60 s later, with sea, smoke and beam moving, pixels that change by more than 16/255: hatching 9.0 %, engraving 8.6 %, linocut 8.0 %, stipple 9.5 %, comic 1.4 %, riso 0.9 %, newspaper 0.8 %.

### Cost

Windows player at 1280 × 720, frames a second without a cap. Other programs were drawing on the same laptop, and some runs of the Intel card stalled for seconds (any look, the plain 3D too); these are from runs without that.

| | Intel UHD Graphics | GTX 1660 Ti |
|---|---|---|
| Pen hatching | 75 | 603 |
| Engraving | 92 | 474 |
| Linocut | 83 | 498 |
| Comic | 79 | 421 |
| Riso | 94 | 367 |
| Stipple | 80 | 367 |
| Plain 3D | 137 | 491 |
| Split view | 90 | 434 |
| Newspaper | 91 | 443 |

## Implementation notes

- One pass of the scene into three targets (ink, colour and tone, shapes) and one full screen pass. No compute shaders.
- Both shaders compile for GLES 3; it has not been run in a browser.
- No multisampling: lines and dots are antialiased from screen derivatives, and the outlines cover the edges of shapes.
- At grazing angles (the sea near the horizon) lines and dots pack in depth and turn grainy.
- The composition is made for the front; the camera can only go 30° to each side.

## References

- Praun, Hoppe, Webb and Finkelstein, *Real-time hatching* (SIGGRAPH 2001): tone by layers of strokes, kept even across distances.
- Winkenbach and Salesin, *Computer-generated pen-and-ink illustration* (SIGGRAPH 1994).
- Secord, *Weighted Voronoi stippling* (NPAR 2002).
- Ulichney, *The void-and-cluster method for dither array generation* (1993).
