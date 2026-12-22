# 25 · Gradient mapper

![Gradient mapper](../../../../docs/screenshots/25_Gradient-Mapper.jpg)

- **Demo scene:** `25_Gradient-Mapper.unity`

## Notes

Gradient mapping: the sprite's grayscale value is used as the U coordinate of a gradient texture. GradientMapper.cs bakes a Unity Gradient into such a texture: enable 'testing' on a sprite to edit its gradient live, and press 'Make Gradient Map' in its inspector to save it as a PNG in Assets/GradientMaps.
Left column: original grayscale sprites.

## Files

- **Shaders/**: `SpriteGradientMap.shader`
- **Scripts/**: `GradientMapper.cs`
- **Materials/**: `M_GradientMap_Flame_Ice.mat`, `M_GradientMap_Flame_Sunset.mat`, `M_GradientMap_Flame_Toxic.mat`, `M_GradientMap_Planet_Ice.mat`, `M_GradientMap_Planet_Sunset.mat`, `M_GradientMap_Planet_Toxic.mat`
- **Textures/**: `S_Flame_Grayscale.png`, `S_Planet_Grayscale.png`, `T_GradientMap_Ice.png`, `T_GradientMap_Sunset.png`, `T_GradientMap_Toxic.png`

## Implementation notes

-
- The grayscale textures are imported with Sprite Mode = Multiple: the scene references the sliced sprite (`S_*_Grayscale_0`), which does not exist in Single mode, so nothing was drawn.
- `GradientMapper.cs`: "testing" applies the gradient through a MaterialPropertyBlock (per sprite, the material asset is not modified), the texture is reused instead of recreated every frame, and "Make Gradient Map" saves to a unique path in `Assets/GradientMaps`.
