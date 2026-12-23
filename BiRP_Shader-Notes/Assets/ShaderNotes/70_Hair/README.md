# 70 · Hair

![Hair](../../../../docs/screenshots/70_Hair.jpg)

- **Demo scene:** `70_Hair.unity`

## Notes

Eleven thousand strands, each a ribbon that turns to the camera. A strand is like a glass fibre with colour inside, and light leaves it in three ways:

1. **R**: it bounces off the scales outside. White, and moved towards the root because the scales are tilted.
2. **TT**: it crosses the strand. Hair against a lamp glows.
3. **TRT**: it goes in, bounces off the far wall and comes out. A second shine, moved towards the tip and with the colour of the hair.

A fibre has no single normal, so the shine depends on the angle to its direction. That is why hair shows rings and not spots. Light that passes from strand to strand many times gives the soft colour below.

## Controls

Tab / 1-9: switch what is shown

- *1*, *2*, *3*: each way alone.
- *Before*: lit as something solid, with a round highlight.

## Files

- **Shaders/**: `Hair.shader`
- **Scripts/**: `HairStrands.cs`, `HairLight.cs`

## Implementation notes

- Strands start anywhere on the scalp with the same chance by area. They leave from a parting, fall and are kept outside the shape of the head, which is measured from its mesh. Neighbours gather in 260 locks.
- A ribbon is never drawn thinner than 1.2 pixels. A thinner strand, and each tip, covers only part of the samples of a pixel (alpha to coverage), so it fades instead of breaking into dots.
- A broad light from the side of the camera softens the shadows on the face.
- There is no shadow map. How deep a strand lies is known when it grows, and the head shades as an egg would: enough for hair that keeps its shape.
- The hair moves with the wind but it is not simulated. It does not collide.
- The skin under it is painted with the colour of the hair, so that the scalp does not show.

## References

- Stephen Marschner et al., *Light Scattering from Human Hair Fibers* (SIGGRAPH 2003).
- Brian Karis, *Physically Based Hair Shading in Unreal* (SIGGRAPH 2016).
- James Kajiya and Timothy Kay, *Rendering Fur with Three Dimensional Textures* (SIGGRAPH 1989).
