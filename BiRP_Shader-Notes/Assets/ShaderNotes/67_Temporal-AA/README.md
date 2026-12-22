# 67 · Temporal antialiasing

![Temporal antialiasing](../../../../docs/screenshots/67_Temporal-AA.jpg)

- **Demo scene:** `67_Temporal-AA.unity`

## Notes

One look at each pixel is not enough for a wire thinner than it. Instead of taking many looks per frame, one is taken from a slightly different place each time and all of them are kept.

1. **Jitter.** The projection moves by less than a pixel, through eight places given by the Halton sequence.
2. **Reproject.** The history is read where the surface was a frame ago, using the motion vectors of the nearest thing around the pixel, so that edges move with their object.
3. **Clamp.** The mean and spread of the nine pixels around give a box of believable colours. An old colour outside it belongs to something that has gone, and is pulled to its border.
4. **Blend.** 8 % of the new frame is mixed with 92 % of the history.

The lens magnifies seven times the pixels in the small square.

## Controls

Tab / 1-9: switch effect variant · 0: effect off

- *As it comes*: wires break into dots.
- *Past not corrected*: the kite and the masts drag a trail.
- *Motion not followed*: everything that moves smears.
- *Motion vectors*: red and blue sideways, green up and down.

## Files

- **Shaders/**: `TemporalAA.shader`
- **Scripts/**: `TemporalAA.cs`, `Spinner.cs`

## Implementation notes

- `nonJitteredProjectionMatrix` is set before shifting the projection; otherwise the shift would count as movement in the motion vectors.
- The history is read with a Catmull-Rom curve in five looks. A plain look would blur the picture a little more every frame.
- The box is made in a space with brightness apart (YCoCg), where it fits more tightly.
- A thin object that has just appeared needs a few frames to become smooth, and very fine detail may flicker: the price of the clamp.

## References

- Brian Karis, *High Quality Temporal Supersampling* (SIGGRAPH 2014).
- Marco Salvi, *An Excursion in Temporal Supersampling* (GDC 2016).
- Lasse Jon Fuglsang Pedersen, *Temporal Reprojection Anti-Aliasing in INSIDE* (GDC 2016).
