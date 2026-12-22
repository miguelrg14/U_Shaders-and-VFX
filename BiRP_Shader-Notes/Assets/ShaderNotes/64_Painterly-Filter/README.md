# 64 · Painterly filter (Kuwahara)

![Painterly filter (Kuwahara)](../../../../docs/screenshots/64_Painterly-Filter.jpg)

- **Demo scene:** `64_Painterly-Filter.unity`

## Notes

Each pixel looks at several areas around it and takes the average colour of the one with the least variation. Flat areas get flatter and edges stay sharp, because an area that crosses an edge is never the calmest: the result looks like paint.

- **Squares (Kuwahara, 1976).** Four squares that share the pixel as a corner. Simple, but the squares show.
- **Strokes (anisotropic, Kyprianidis 2009-2011).** The structure tensor (from Sobel differences, blurred) gives the direction the edges run and how much the surroundings agree. The brush becomes an ellipse laid along that direction, split into eight sectors that overlap softly and are mixed by how calm each one is.
- **Round brush.** The same without stretching.
- **Directions.** The direction found at each pixel as a colour; darker where there is none.
- **On canvas.** A bigger brush, a weave, and light over the thickness of the paint.

## Controls

Tab / 1-9: switch effect variant · 0: effect off

## Files

- **Shaders/**: `PainterlyFilter.shader`
- **Scripts/**: `PainterlyFilter.cs`

## Implementation notes

- Directions cannot be averaged as angles (179° and 1° are almost the same line), but the tensor can, so the blur is done before taking the angle out of it.
- The sector weights are polynomials instead of a texture or `atan2`, following Kyprianidis's later paper.
- About 113 samples for each pixel. It works on at most 720 rows (540 on the web): the brush hides the difference, and the cost stops growing with the screen.
- Points are taken in opposite pairs: the weights of one are those of the other with the sectors turned half a circle, so they are worked out once for both.
- Pictures without detail do not change much: the filter needs texture to turn into strokes. That is why the materials of this scene have noise.
