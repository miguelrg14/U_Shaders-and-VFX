# 72 · Day and night

![Day and night](../../../../docs/screenshots/72_Day-and-Night.jpg)

- **Demo scene:** `72_Day-and-Night.unity`

## Notes

A coast through 24 hours. A day takes 90 seconds, and hour, day of the year and latitude can be dragged.

1. **The almanac** (`Almanac.cs`). The longitude of the sun along the ecliptic gives its declination; the hour gives its hour angle. The moon goes round once every 29.53 days counted from a new moon of January 2026. The stars turn round the pole, which stands as high as the latitude.
2. **The sky** (Hillaire 2020). Air scatters blue (Rayleigh), haze glows round the sun (Mie) and ozone takes green and red on long paths. Small tables hold it: what gets through (256 × 64, made once), light that bounces twice or more (32 × 32, once), and the sky seen from here (192 × 108 for the sun, 96 × 54 for the moon, when they move).
3. **The light.** The colour of the sun and of the moon is read from the first table. The light of the shade is the sky added up for faces turned six ways (a fourth table, 6 × 1).
4. **The air near by.** Far things fade into the colour of the horizon behind them, so sea and sky meet without a seam.
5. **The rest.** Windows light one by one after sunset and go out late, the lighthouse turns, the sea mirrors sky and village, a thin cloud 6 km up burns from below at dusk, and the exposure follows the brightness like an eye.

## Controls

Tab / 1-8: switch what is shown · Space: stop and run the clock · Left / Right: move the hour (Shift: slowly) · Right mouse drag: look around · Wheel: zoom

- *Whole day*, *Noon*, *Sunset*, *Blue hour*, *Full moon* (26 October, 4:18).
- *Midsummer, 66° N*: the sun touches the northern horizon and does not set.
- *Scattering once only*: without the second table the shade and the dusk are darker.
- *Before: two gradients*: two painted skies blended by the hour.

Look east just after sunset to see the shadow of the Earth rise, with a pink belt above it.

## Files

- **Shaders/**: `DayAir.cginc` (the atmosphere), `DayTables.shader`, `DayCommon.cginc` (sky, lights, haze, lamps, clouds), `DaySky.shader`, `DayLand.shader`, `DaySea.shader`, `DayBeam.shader`, `DayPost.shader`
- **Scripts/**: `Almanac.cs`, `DayNight.cs`, `DayPlace.cs` (the coast, built in code), `DayPreset.cs`

## Measured

Hours of daylight (centre of the sun above −0.833°), counted minute by minute in the model, against `cos H = (sin −0.833° − sin φ sin δ) / (cos φ cos δ)`:

| Place | 21 June model / formula | 21 December model / formula |
|---|---|---|
| Equator | 12h08 / 12h07 | 12h08 / 12h07 |
| Madrid, 40.4° N | 15h04 / 15h04 | 9h17 / 9h17 |
| London, 51.5° N | 16h38 / 16h38 | 7h50 / 7h50 |
| 66° N | 24h00 / 24h00 | 2h46 / 2h46 |
| Tromsø, 69.65° N | 24h00 / 24h00 | 0h00 / 0h00 |

- Sun at noon over Madrid: 73.04° on 21 June and 26.16° on 21 December, which is 90° − 40.4° ± 23.44°.
- The full moons of 2026 fall within two days of the almanac ones: the moon here moves evenly and stays on the ecliptic.

Light left after crossing the air from a sun at a given height (red, green, blue), table against 20,000 steps:

| Height | Table | Brute force |
|---|---|---|
| 90° | 0.942 0.869 0.766 | 0.942 0.871 0.768 |
| 10° | 0.720 0.467 0.230 | 0.721 0.468 0.231 |
| 2° | 0.341 0.088 0.0066 | 0.345 0.091 0.0071 |
| 0° | 0.112 0.0100 0.00005 | 0.119 0.0113 0.00007 |

Sky table with one bounce against a brute force integral (1,500 steps, 300 more towards the sun), brightness in 20 directions:

| Sun height | Mean error | Worst | Later bounces add |
|---|---|---|---|
| 45° | 1.8 % | 3.9 % | 61 % |
| 10° | 1.9 % | 3.4 % | 19 % |
| 2° | 2.1 % | 5.1 % | 15 % |
| −4° | 3.4 % | 22.9 % | 44 % |

- From sun 4° to −16° in 300 steps, the mean of the picture never changes by more than 0.3 % of full white from one step to the next, and never drops below 21 %.
- 170 to 370 frames a second at 1600 × 900 on a GTX 1660 Ti, with other work on the machine.

## Implementation notes

- What is not to scale: the moon gives about 1/200 of the light of the sun instead of 1/400,000 (less while there is daylight), its disc and that of the sun are wider than real, and the village is seen through much more haze than 150 m of air would give.
- After sunset the picture is balanced a little towards blue, as an eye or a camera would be. Without it the dusk of these coefficients looks violet on a screen.
- The tables hold radiance times 64: at dusk the sky is ten thousand times darker than at noon and half floats would lose it.
- One shadow map serves the sun or the moon. It changes hands when the sun is below −1.7°, where it no longer lights anything.
- The place and the eye are linear and developed at the end by `DayPost.shader`: the project is in gamma space.
- A vertex tells what it is in its `uv`. The number of a window has to be rounded in the pixel: the last bit moved by interpolation changes every chance drawn from it.
- The pass that draws the shadow needs a `LightMode` that no camera knows, or the renderer draws it over the colour.
- The reflection is a second camera upside down, so it sits right only on flat water.
- Meant to run on WebGL 2 (no compute, fragment shaders only, half floats). The shaders compile for GLES 3; it has not been run in a browser.

## References

- Sébastien Hillaire, *A Scalable and Production Ready Sky and Atmosphere Rendering Technique* (Computer Graphics Forum, 2020).
- Eric Bruneton and Fabrice Neyret, *Precomputed Atmospheric Scattering* (2008): the layout of the transmittance table.
- U.S. Naval Observatory, *Approximate Solar Coordinates*.
