# 57 · GPU text rendering (Bézier glyphs)

![GPU text rendering (Bézier glyphs)](../../../../docs/screenshots/57_GPU-Text-Rendering.jpg)

- **Demo scene:** `57_GPU-Text-Rendering.unity`

## Notes

Resolution-independent text rendered from the font outlines, without a texture atlas or signed distance field.

- **Font parsing (CPU):** `FontParser` reads the TrueType tables: `cmap` (character to glyph index), `loca` + `glyf` (contours made of on-curve and off-curve points), `hmtx` (advance widths). Implied on-curve points are inserted between consecutive off-curve points, so every contour becomes a list of quadratic Béziers.
- **Upload:** all curves go into one structured buffer; each glyph instance stores where its curves start and how many it has. A quad per character is built by `QuadMeshGenerator`.
- **Coverage (GPU):** for each pixel the shader casts a horizontal ray and solves the quadratic of every curve for its crossings. Each crossing gives a value in [0, 1] depending on where it falls inside the pixel; it is added when the ray exits the shape (curve going down) and subtracted when it enters, so the sum is the covered fraction of the pixel. This runs three times with small vertical offsets and the results are averaged.
- **Layout:** line height, letter spacing and alignment from `LayoutSettings`, using the advance widths of the font.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Resources/TextShader.shader` (loaded with `Resources.Load`)
- **Scripts/**: `Loader/` (TrueType reader and parser), `Renderer/` (text data, buffers, quad mesh), `Demo/` (`TextRenderComponent`, 2D drag camera, font list)
- **Assets/StreamingAssets/TextRendering/**: the `.ttf` files and their licences (SIL OFL / Apache 2.0). They live in StreamingAssets because the parser reads raw font bytes, which Unity does not keep for imported fonts.

## Implementation notes

- Font paths use `Application.streamingAssetsPath`, so the demo also works in a desktop build.
- Only one weight of each font is shipped; `FontExampleLibrary` lists just those faces and falls back to the other weight when the requested file is missing.
- Curves are stored relative to the glyph bounds so the precision does not depend on the font units.
- Curves are assumed monotonic in y. Where two curves meet at the ray height, only one is counted if both go the same way, and both or neither if they go opposite ways, which avoids double counting.
