# 66 · Screen-space reflections

![Screen-space reflections](../../../../docs/screenshots/66_Screen-Space-Reflections.jpg)

- **Demo scene:** `66_Screen-Space-Reflections.unity`

## Notes

The picture already holds most of what the ground reflects, so it is looked up there instead of drawing the scene again.

1. **Ray.** The position of each pixel of the ground is rebuilt from the depth texture, and the line of sight is reflected.
2. **Walk.** The ray advances in up to 48 steps, short at first and longer with distance. At each one its depth is compared with that of the picture. Going behind something, but not far behind, is a hit.
3. **Refine.** The last step is halved six times to land on the surface. Variant 4, with 16 steps and no refining, shows the noise this removes.
4. **Trust.** Reflections fade before the edge of the picture and at the end of the ray, since nothing is known beyond.
5. **Blur and combine.** Damp ground blurs more than puddles, and everything reflects more the flatter it is looked at.

Puddles are noise in world space, and the rings of the drops bend the normal before reflecting.

## Controls

Tab / 1-9: switch effect variant · 0: effect off

## Files

- **Shaders/**: `ScreenReflections.shader`
- **Scripts/**: `ScreenReflections.cs`

## Implementation notes

- What is off screen or hidden cannot be reflected: the undersides of the signs and whatever is behind the camera are missing. Games fill those gaps with reflection probes.
- The depth texture only knows the front of things, so a thickness has to be assumed: too little lets rays through, too much stretches objects.
- Only the ground at height zero reflects. That avoids the eight-bit normals of `_CameraDepthNormalsTexture`, which would make a flat puddle wavy.
- The start of each ray is shifted by a different amount in each pixel, which trades bands for grain, and the blur removes it.
- *Steps taken* (variant 3) shows the cost: yellow rays used every step.

## References

- McGuire and Mara, *Efficient GPU Screen-Space Ray Tracing* (JCGT 2014).
- Sébastien Lagarde, *Water drop* series on wet surfaces (2012–2013).
