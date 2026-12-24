# 76 · Watercolour and ink

![Watercolour and ink](../../../../docs/screenshots/76_Watercolour-and-Ink.jpg)

- **Demo scene:** `76_Watercolour-and-Ink.unity`

## Notes

A temple garden in the mountains, painted live as a page of a travel sketchbook: a red bridge over a pond with koi and lilies, a traveller with an umbrella, a pagoda on a crag, old pines, a maple, a stone lantern and three ranges of hills standing in mist. It is all 3D.

Paint is not stored as a colour but as the light it takes away (absorbance, `-log(colour)`). Washes add up, so a glaze over a wash multiplies, white is bare paper and no colour gets darker than the pigments allow.

1. **What lies where** (`WcScene.shader`). The scene is not drawn: for every pixel it writes the pigment and how much of it, the object, the distance, the facing, the light and how wet it is. Unevenness, back-runs, the raggedness of edges and the mist are noise in the space of the objects, with a grain that follows the distance, so nothing swims when the camera moves.
2. **The glaze.** What is in shade gets a second, cooler wash with a hard edge of its own.
3. **Water.** The scene is drawn again upside down under the water, paler and wetter, with broken gaps of white.
4. **Two blurs** of the pigment, at half and quarter size.
   **One field to move by.** The noise of ragged edges is averaged over a neighbourhood, so that it has no jumps where one object meets another. Washes, outlines and pen strokes are all displaced by it: a line stays whole and lies on the edge of its wash, and strokes are hidden by what is nearer after the same displacement.
5. **The page** (`WcPaint.shader`). Where a wash is darker than its narrow blur, pigment is added: the dried edge. Where it was wet, the wide blur replaces it: wet in wet. Small gaps of white open between shapes where it was dry. Pigment settles in the hollows of a paper that stays with the page, most for the blue ones. The wash ends before the page does.
6. **Ink.** Outlines are found where object, distance or facing change, each pixel looked at twice and softened, with a width that presses and lifts, thicker in shade, broken where light falls and fainter far away. On top, `WcInk.shader` draws some 2,500 strokes fixed to the world: eaves, rails, needles, cracks, ripples, a little hatching and dots of moss, each a ribbon with its own pressure and overshoot, plus pencil construction lines.
7. **Life.** Koi swim, the water breaks and moves, clouds and mist drift and the camera sways.

## Controls

Tab / 1-9: switch what is shown · Right mouse drag: orbit · Wheel: zoom · Left drag: move the line of the split view

- *Painting*.
- *Before: plain 3D*.
- *Split view*: plain on the left, painted on the right.
- *Washes only* and *Ink only*.
- *Wet in wet*: the whole sheet was wet.
- *Ink wash, one colour*: one black ink and the red seal.
- *Night*: indigo washes, a moon and a lantern left in the paper.
- *Paper and settling only*: one even blue wash, to see what the paper does.

The panel on the right sets wetness, dark edges, granulation, line weight, wobble, pictures per second (every frame, or 8 or 12 with the pen drawing anew each time) and the camera. **Watch it being painted** takes twelve seconds: pencil, first washes that spread and dry, far things first, then glazes, and the ink last.

## Files

- **Shaders/**: `WcCommon.cginc` (noise, pigment), `WcScene.shader`, `WcPaint.shader` (paper, blurs, outlines, page), `WcInk.shader` (strokes)
- **Scripts/**: `WcWorld.cs` (the garden and the strokes, built in code), `WcStage.cs` (camera, passes, panel), `WcPreset.cs`
- **Editor/**: `WcSceneBuilder.cs` (builds the scene), `WcChecks.cs` (the numbers below)

## Measured

*Shader Notes > 76 Measure watercolour*, at 1280 × 720.

**What stays put.** The camera moves a little with time stopped, and patches of one view are looked for in the other.

| | Surfaces move | Density pattern off its surface: mean, median, 95 % | Paper grain off the page: mean |
|---|---|---|---|
| Pan 0.15 units | 4.54 px | 0.21, 0.10, 0.67 px | 0.06 px |
| Turn 0.5° | 4.88 px | 0.38, 0.16, 1.58 px | 0.07 px |

**Bare paper**, share of the whole frame: 28 % in the painting and in the washes alone, 26 % in one colour, 21 % at night, 91 % in ink alone.

**Dark edges.** Mean pigment (absorbance, mean of the three channels, times four) across 1,834 places where a row steps from bare paper into a wash:

| Pixels into the wash | -2 | 0 | 1 | 2 | 3 | 8 | 18 |
|---|---|---|---|---|---|---|---|
| With darkening | 0.02 | 0.30 | 0.46 | 0.50 | 0.49 | 0.47 | 0.47 |
| Without | 0.01 | 0.22 | 0.35 | 0.39 | 0.41 | 0.43 | 0.44 |

**Line width** (ink over 40 %, by length): 10 % under 1.0 px, median 1.4, 90 % under 3.0, 99 % under 5.7. Ink covers 5.1 % of the page.

**Flicker**, camera still, share of pixels that change by more than 4/255:

| | |
|---|---|
| Redraw off, the same instant drawn twice | 0 % |
| Redraw off, 1/60 s apart (koi, water and clouds move) | 0.07 % |
| 8 pictures a second, two frames of one picture | 0 % |
| 8 pictures a second, from one picture to the next | 9.7 % |

**Darkest colour** over seven views: (24, 22, 28). The pigments allow no less than (24, 21, 28).

### Cost

Windows player at 1280 × 720, frames a second without a cap, on the two cards of one laptop. Other programs shared the machine (on a busier one the Intel card fell to 34–60 in an earlier, heavier version), so take them as a guide.

| | Intel UHD Graphics | GTX 1660 Ti |
|---|---|---|
| Painting | 70 | 608 |
| Split view | 64 | 555 |
| Wet in wet | 69 | 516 |
| Night | 70 | 489 |
| Being painted | 66–67 | 440–514 |
| Plain 3D | 205 | 500 |

## Implementation notes

- One command buffer: the scene into three targets (twice, once mirrored), six small passes for the field and the blurs, then outlines, strokes and the page. The paper is made once for each size of screen.
- No compute shaders. The shaders compile for GLES 3; it has not been run in a browser.
- No multisampling: the ragged edges and four taps of the pigment stand in for it.
- The composition is made for the front; the camera can only go 28° to each side.

## References

- Curtis, Anderson, Seims, Fleischer and Salesin, *Computer-generated watercolor* (SIGGRAPH 1997): glazes, edge darkening, granulation, back-runs.
- Bousseau, Kaplan, Thollot and Sillion, *Interactive watercolor rendering with temporal coherence and abstraction* (NPAR 2006): pigment density as a change of absorbance; paper on the screen.
- Montesdeoca et al., *Art-directed watercolor stylization of 3D animations in real-time* (Computers & Graphics, 2017): noise fixed to the objects for raggedness, bleeding and gaps.
