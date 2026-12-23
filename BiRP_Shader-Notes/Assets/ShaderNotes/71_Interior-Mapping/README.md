# 71 · Rooms behind the windows

![Rooms behind the windows](../../../../docs/screenshots/71_Interior-Mapping.jpg)

- **Demo scene:** `71_Interior-Mapping.unity`

## Notes

Every building is a box of 12 triangles. The rooms, with their furniture and the people in them, are worked out by each pixel.

1. **The room.** The pixel is on one side of a box, and its ray goes in. Of the three walls ahead, the nearest is the one it hits: `t = min((wall - p) / d)`.
2. **The furniture.** Seven smaller boxes per room, placed by the number of the room: living rooms, bedrooms, kitchens, offices and shops.
3. **The light.** One ray to the lamp says what is in the shade of the furniture. Another to the sun says if it comes in through the window, and leaves its shape on the floor.
4. **The hole.** The wall is 16 cm thick, and the sides of each window are found by moving the ray that far.

The function needs no geometry, only a point and a direction. So the wet street calls it with the ray that bounces, and mirrors the rooms and not a picture of them.

## Controls

Tab / 1-9: switch what is shown

- *Night*, *Sunset*, *Day*: the same rooms with other light.
- *Before*: a flat picture behind each window. Orbit and it slides with the wall.
- *Empty rooms*: the box alone.
- *Where the ray lands*: the point of the room, as a colour.
- *How far it goes*: near in yellow, far in blue.

## Files

- **Shaders/**: `InteriorCommon.cginc` (the rooms and the fronts), `InteriorFront.shader`, `InteriorStreet.shader`, `InteriorSky.shader`
- **Scripts/**: `InteriorStreet.cs`

## Implementation notes

- Edges inside a room are not edges of any triangle, so hardware antialiasing does not see them. Each pixel sends two rays, and only one on a wall away from any window.
- Most of a building is wall, so the rooms are behind a `[branch]`. Without it the graphics card works out both sides and throws one away: 23 frames a second against 278 with it, at 1600 × 900 on a GTX 1660 Ti.
- The boxes of a room are worked out once per ray and asked up to three times: by the eye, by the lamp and by the sun.
- The size of a pixel is worked out from the distance and not from derivatives, which would break where a reflection jumps from one building to the next.
- The people are flat. They turn with the wall and not with the camera, and from the street it does not show.
- Buildings must be aligned with the axes. Neighbouring rooms do not know about each other: there are no corner rooms with two windows.

## References

- Joost van Dongen, *Interior Mapping: A New Technique for Rendering Realistic Buildings* (Computer Graphics International, 2008).
