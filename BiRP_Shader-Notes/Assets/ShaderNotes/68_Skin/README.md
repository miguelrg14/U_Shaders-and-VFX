# 68 · Skin

![Skin](../../../../docs/screenshots/68_Skin.jpg)

- **Demo scene:** `68_Skin.unity`

## Notes

Light goes into skin and comes out a few millimetres away. Red gets furthest, so the edge of a shadow on a face is soft and red.

1. **Table.** For a ball of each size and each angle to the light, the light that reaches a point through the inside is added up around the ring. It is done once, in a picture of 128 × 64. A pixel looks it up with its angle and how curved the surface is there: a nose is soft, a forehead hardly changes.
2. **Through.** Where the head is thin, light from behind comes out in front, redder the more skin it crosses. Watch the ears.
3. **Shine.** Two lobes, a wide one and a narrow one for the oily layer. Pores tilt only this part, because the light inside blurs them.
4. **Shadows.** The edge of the shadow map is widened for red alone.

**Test: no light is made or lost.** Added over the whole ball, every row of the table must give the same as plain diffuse light. It gives between 1.000 and 1.014 times that in red, and up to 1.002 in green and blue. The worst is the most curved ball, 2.5 mm in radius.

## Controls

Tab / 1-9: switch what is shown

- *Before*: the same faces as if they were clay.
- *How curved it is*: blue is flat, orange is curved.
- *Shine only*, *Light that goes through*: each part alone.

## Files

- **Shaders/**: `Skin.shader`, `SkinBake.shader`, `SkinCommon.cginc`
- **Scripts/**: `SkinLight.cs`
- **Models/**: heads, brows and eyes
- **Editor/**: the code that sculpts them (menu *Shader Notes > 68 Skin: rebuild the heads*)

## Implementation notes

- Each head is sculpted in code as a distance to shapes: eggs and cones that melt together, with lids, lips and ears on top, and every brow hair and lash as a thin strip. Curvature is the Laplacian of that distance, and thickness is how far one can walk inwards. Both are kept in the colour of each vertex.
- Only ears and the sides of the nose let light through. Lids and lips let nothing through: there is an eye or teeth behind.
- The spreading of light is a sum of six bells per colour, fitted to measured skin.
- The lamp behind casts no shadows.
- Brows and lashes thinner than a pixel are widened to a pixel and blended over the skin in the same measure.
- While the info panel is open, the view moves so that the three heads are in the free part of the screen.

## References

- Eric Penner, *Pre-Integrated Skin Shading* (SIGGRAPH 2011).
- Eugene d'Eon and David Luebke, *Advanced Techniques for Realistic Real-Time Skin Rendering* (GPU Gems 3).
- Jorge Jimenez et al., *Real-Time Realistic Skin Translucency* (2010).
