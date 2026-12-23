# 73 · Deep snow

![Deep snow](../../../../docs/screenshots/73_Deep-Snow.jpg)

- **Demo scene:** `73_Deep-Snow.unity`

## Notes

A clearing at low sun, and snow that sinks under whatever walks on it. A fox wanders and leaves its paws, a ball grows as it rolls, a sledge can be pulled.

1. **The height field** (`SnowField.cs`, `SnowSim.shader`). Two half float textures of 1024² (768² on the web, 512² at low detail) over 12 × 12 m take turns. Red is the surface above fresh snow, green the snow on its way to the rim, blue the snow packed in place. Red + green + blue is the amount of snow.
2. **Looked at from below.** The fox, the ball and the sledge are drawn from under the ground: the depth test keeps the lowest point of each texel.
3. **Press.** Where that point is under the surface, the snow goes down to it. 35 % of what goes is packed there; 65 % is pushed out.
4. **The rim.** Pushed snow walks sideways, an eighth to each of eight neighbours, and is laid down as soon as it is no longer under anything. The ball keeps what it presses.
5. **The angle of rest.** Each pair of neighbours steeper than the angle moves snow from the higher to the lower; both sides work out the same flow with opposite signs. Packed snow holds 76°. The angle varies from pair to pair, so walls break in clods.
6. **New snow** fills the hollows first, a millimetre at a time (less than that is lost in a half float).
7. **Light.** The height field casts its own soft shadows (a march of 22 steps to the sun). Inside prints and behind rims, light that has gone through snow comes out blue, because snow takes up red first. Glints are tiny mirrors in cells fixed to the world, so they do not swim when the camera moves. Grain comes from a noise made at start.
8. **The grid** of the ground is in tiles of 3 m, each drawn with 192, 96, 48 or 16 squares a side by its distance, with a skirt to hide the joins. No compute and no tessellation.
9. **The fox** (`SnowFox.cs`) is sculpted once as a distance to rounded shapes melted together (`SnowFoxShape.cs`, about 38,000 vertices) and moved by 23 bones in the vertex shader. Its fur is up to 22 shells (6 to 10 at low detail, fewer when far), smoothed by the coverage of the samples. It walks a four-beat walk: a paw that lands stays where it is until it is lifted.

## Controls

Tab / 1-7: switch what is shown · Left click: send the fox there · Left drag: roll the ball, pull the sledge · Right mouse drag: orbit · Wheel: zoom · Middle mouse drag: pan

- *All*.
- *Pressed only*: everything that goes down is packed, nothing goes to a rim.
- *No sliding*: walls stay as they were cut.
- *No light inside*: only the sky and its shadow in the prints.
- *Height map*: blue below fresh snow, orange above, a line every centimetre.
- *Heavy snowfall*: prints fill in seconds.
- *Before: a decal*: a print painted on flat snow.

Changing what moves the snow starts again with fresh snow and walks it in, so variants show the same history. The panel on the right sets the snowfall and the angle of rest.

## Files

- **Shaders/**: `Snow.cginc` (land, sky, light, shadows, glints), `SnowSim.shader`, `SnowGround.shader`, `SnowThings.shader`, `SnowFur.shader`, `SnowSky.shader`, `SnowFlakes.shader`, `SnowPost.shader`
- **Scripts/**: `DeepSnow.cs`, `SnowField.cs`, `SnowFox.cs`, `SnowFoxShape.cs`, `SnowToys.cs` (ball and sledge), `SnowPlace.cs` (firs, cabin, fence, built in code), `SnowPen.cs`, `SnowPreset.cs`

## Measured

Read back from the textures by a script in the editor.

Eight balls of 12 cm radius pressed 8 cm into fresh snow and taken away (litres):

| | Holes | Rim | Packed | Holes not accounted for |
|---|---|---|---|---|
| With rim, 1024² | 13.74 | 7.95 | 5.62 | −1.25 % |
| With rim, 768² | 13.72 | 7.92 | 5.57 | −1.67 % |
| Pressed only, 1024² | 14.53 | 0 | 14.54 | +0.06 % |
| Pressed only, 768² | 14.54 | 0 | 14.53 | −0.08 % |

2,000 more steps of sliding after that change the total by less than 0.001 l: the loss happens while snow moves, in the rounding of half floats.

The 20 seconds of history without new snow, 1024²: 100 l of holes, 35 l of rim, 42 l packed. The field has 23.3 l less; the ball says it took 22.3 l (from its path, as a slice of a circle times the distance).

Slope of loose walls after sliding, round a hole 12 cm deep cut with upright walls, median (clods off, so that there is one angle to compare with):

| Angle set | 40° | 52° | 65° |
|---|---|---|---|
| 1024² | 40.1° | 52.1° | 65.0° |
| 768² | 40.3° | 52.1° | 65.1° |

With clods the medians are 39.9°, 51.6° and 63.6° (1024²).

A print of the size of a paw, 6.4 cm deep, 1024²:

| Snowfall | Half as deep | Under 5 mm |
|---|---|---|
| Normal (0.7 mm/s) | 37 s | 67 s |
| Heavy (3 mm/s) | 9 s | 16 s |

### Cost

Windows player at 1280 × 720, median frame, on the two cards of one laptop. Other programs shared the Intel chip at times, so take its numbers as a guide.

| Detail | Intel UHD Graphics | GTX 1660 Ti |
|---|---|---|
| Low | 20 ms (about 50 frames a second) | 2 ms |
| Medium | 44 ms | 2.3 ms |
| High | 95 ms | 4 ms |

Before there were levels the demo took 160 to 320 ms a frame on the Intel chip (the person who reported it saw 5 to 7 frames a second in a browser). Most went into lighting the ground pixel by pixel, the 38,000 vertices of the fox drawn once for each of 22 shells and the shadow of the whole place drawn every frame. Now:

- The soft, costly part of the light on the snow is worked out once a step, one value for each texel of the field, not once a pixel.
- The shadow of firs, cabin and fence is drawn once; each frame only the fox, the ball and the sledge are added to a copy.
- Fur shells and shadows use a fox of fewer vertices; the fine one is for close views at high detail. The paws that press the snow are still the fine ones.
- At low and medium detail the place and the ground are drawn once for depth alone, so that hidden pixels are not lit, and the picture is drawn at 70 % or 85 % of the size and stretched.

*Detail* in the panel is *Auto* by default. It starts low on integrated cards and in browsers that hide the name of the card, then watches the frame time: under 29 frames a second it steps down for good, over 55 it steps up. By itself it never changes the size of the field or the antialiasing while you watch: those follow at the next fresh snow. A level chosen by hand applies at once.

- A step of the field takes, on the GTX 1660 Ti, 1.24 ms at 1024² with sliding and 0.47 ms without (0.84 and 0.38 ms at 768², 0.69 and 0.30 ms at 512²).
- The snow moves 30 times a second.
- At 512² the eight balls above give 13.41 l of holes (−1.33 % not accounted for), the loose walls stand at 40.0°, 52.0° and 60.3° for 40°, 52° and 65° set (a wall that steep is only a few texels wide there), and a paw print is half as deep after 23 s, not 37 s.

In 300 s of wandering 1,422 paws landed, and none moved while it stood.

## Implementation notes

- One height per point: no overhangs, and a paw lifted sideways would plough a furrow, so it goes up before it goes along.
- What is under the surface is only known where something is seen from below. Legs deeper than the paw are hidden by it.
- The rim does not know which way the thing was moving: it is heaped all round.
- The ball, the sledge and the fox do not collide with fence or cabin.
- The land under the field is almost flat: sliding looks at the snow alone, not at the slope of the ground.
- The place is drawn in linear light and developed by `SnowPost.shader`: the project is in gamma space.
- Sun shadows of things come from one map of 4096 × 2048 (2048 × 1024 at low detail); the snow shades itself from its own heights.
- Meant to run on WebGL 2 (fragment shaders only, half float targets, a field of 768² or 512²). The shaders compile for GLES 3; it has not been run in a browser.

## References

- Colin Barré-Brisebois, *Deformable Snow Rendering in Batman: Arkham Origins* (GDC 2014): prints from a depth pass seen from below.
- Anton Michels and Peter Sikachev, *Deferred Snow Deformation in Rise of the Tomb Raider* (GPU Pro 7, 2016): the raised rim.
- Robert W. Sumner, James F. O'Brien and Jessica K. Hodgins, *Animating Sand, Mud, and Snow* (Computer Graphics Forum, 1999): pressing, pushing out and letting slopes slide on a height field.
- James Lengyel, Emil Praun, Adam Finkelstein and Hugues Hoppe, *Real-Time Fur over Arbitrary Surfaces* (I3D 2001): fur by shells.
