# 69 · Ocean by Fourier transform

![Ocean by Fourier transform](../../../../docs/screenshots/69_Ocean.jpg)

- **Demo scene:** `69_Ocean.unity`

## Notes

The sea is the sum of 65,536 waves. None is drawn by hand: the speed of the wind decides how big each one is.

1. **Spectrum.** The formula of Pierson and Moskowitz, fitted to measured seas, gives the energy of each length of wave. Each one gets a random start and more height the more it goes with the wind.
2. **Time.** Long waves travel faster, as in deep water: ω² = g·k.
3. **Transform.** A fast Fourier transform adds them all, in 8 passes along and 8 across a picture of 256 × 256.
4. **Crests.** Points also move sideways, which gathers them at the crests and makes these sharp.
5. **Foam.** Where that movement squeezes the surface too much, the wave breaks. Foam appears there and takes five seconds to go.

**Test: the height of the waves.** Oceanographers use four times the standard deviation of the surface. The same spectrum says it must be 0.21·U²/g. Mean of 24 moments, read back from the graphics card:

| Wind | Measured | In theory |
| --- | --- | --- |
| 5 m/s | 0.57 m | 0.54 m |
| 10 m/s | 2.13 m | 2.14 m |
| 16 m/s | 5.56 m | 5.48 m |

## Controls

Tab / 1-9: switch what is shown

- *Round waves*: without the sideways movement.
- *One layer of waves*: without the second, smaller copy that hides the repetition up close.
- *Where it is squeezed*: red loses area, blue gains it.

## Files

- **Shaders/**: `OceanWaves.shader` (spectrum, time, transform, foam), `OceanSurface.shader`, `OceanFloat.shader`, `OceanSky.shader`, `OceanCommon.cginc`
- **Scripts/**: `Ocean.cs`

## Implementation notes

- No compute shaders, so it also runs in a browser. Each pass of the transform reads two pixels and writes one (Stockham's order, which needs no shuffling first).
- Height and both sideways movements are real numbers, so two of them travel as one complex number and everything fits in one picture.
- The mesh is a set of rings around the camera. Far rings read a blurred sea, or their waves would flicker.
- Boat and buoys ask the picture for the height at four points around them in the vertex shader. The processor never knows where the sea is.
- They follow the movement of the point they stand on, so the current does not carry them away.

## References

- Jerry Tessendorf, *Simulating Ocean Water* (SIGGRAPH course notes, 2001).
- Willard Pierson and Lionel Moskowitz, *A Proposed Spectral Form for Fully Developed Wind Seas* (1964).
