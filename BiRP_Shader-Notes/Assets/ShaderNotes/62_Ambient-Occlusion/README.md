# 62 · Screen-space ambient occlusion

![Screen-space ambient occlusion](../../../../docs/screenshots/62_Ambient-Occlusion.jpg)

- **Demo scene:** `62_Ambient-Occlusion.unity`

## Notes

Ambient light comes from everywhere, so a point gets less of it when things around it cover part of the sky. That is what darkens corners, cracks and the ground under objects.

1. **Occlusion.** The position of each pixel is rebuilt from `_CameraDepthTexture` and its normal read from `_CameraDepthNormalsTexture`. Sixteen points are spread over the hemisphere above it (golden angle, more of them close by). A point is hidden when the depth texture shows something in front of it.
2. **Range check.** If what hides the point is much nearer to the camera than the radius, it is another object and counts less. Without this, every outline gets a dark halo.
3. **Blur.** The points are turned by a different angle in each pixel (interleaved gradient noise), which trades bands for grain. Two passes, horizontal and vertical, average the grain, leaving out neighbours at another depth.
4. **Combine.** The picture is multiplied by the result.

## Controls

Tab / 1-9: switch effect variant · 0: effect off

## Files

- **Shaders/**: `AmbientOcclusion.shader`
- **Scripts/**: `AmbientOcclusion.cs`

## Implementation notes

- Occlusion goes in the red channel and the depth is packed into the other three, so the blur reads one texture instead of two.
- The normals texture only has 16 bits of depth, too few for positions: they come from the depth texture, and only the normal from the other one.
- It runs at half size; the *Small radius* variant runs at full size, because thin cracks need it.
- Multiplying the whole picture also darkens direct sunlight, which real occlusion would not. Doing it right needs the ambient light on its own, as deferred rendering has.
- Works in WebGL: only depth textures and loops of a fixed length.
