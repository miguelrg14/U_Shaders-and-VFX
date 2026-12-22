# 65 · Physically based shading

![Physically based shading](../../../../docs/screenshots/65_Physically-Based.jpg)

- **Demo scene:** `65_Physically-Based.unity`

## Notes

A surface is taken as countless tiny mirrors. Three questions give its shine:

1. **How are they spread?** `Distribution` (GGX): the share of them that face half way between the light and the eye. Roughness widens it, and the highlight gets dimmer as it gets wider.
2. **How many hide each other?** `Visibility` (Smith, height-correlated): some are in the shadow of others, or behind them.
3. **How much does each reflect?** `Fresnel` (Schlick): 4 % for anything that is not metal seen from the front, nearly all at a grazing angle. Metals reflect far more, tinted, and have no other colour.

Two lamps are added with those three. The rest of the light comes from the whole room, which cannot be summed for every pixel:

- The room is a function of the direction (`Room`), with no photograph. On loading, it is blurred once for each roughness into the levels of a cube map, and once more for matt surfaces.
- How much is sent back in all, by angle and roughness, goes into a 64 × 64 table. A pixel multiplies the two (Karis's split sum).

## The furnace test

In a room of plain light, a metal that absorbs nothing must send back exactly what it gets, so it should vanish. It does not: light that bounces twice between tiny mirrors is not counted. Measured on the picture, from the front:

| Roughness | 0 | 0.14 | 0.29 | 0.43 | 0.57 | 0.71 | 0.86 | 1 |
|---|---|---|---|---|---|---|---|---|
| As it comes | 1.000 | 1.000 | 0.988 | 0.953 | 0.852 | 0.670 | 0.474 | 0.316 |
| Given back | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 |

For roughness 1 looked at straight on, the integral can be done by hand: 1 − ln 2 = 0.307, which agrees with the last column.

## Controls

Tab / 1-9: switch what is shown

## Files

- **Shaders/**: `PbrCommon.cginc` (the three terms, the room and the sampling), `PbrBake.shader`, `PbrSurface.shader`, `PbrSky.shader`
- **Scripts/**: `PhysicallyBased.cs`

## Implementation notes

- The project works in gamma space, so colours are decoded before adding light and encoded at the end, after the tone curve.
- Variant 5 is Blinn-Phong with a highlight of the same width. It is as bright when wide as when narrow, so rough surfaces send out more light than they get.
- The split sum takes the eye as straight above the surface when blurring, so reflections do not stretch at grazing angles as they really do.
- Spheres do not reflect each other: they only see the room.

## References

- Walter et al., *Microfacet Models for Refraction through Rough Surfaces* (2007).
- Brian Karis, *Real Shading in Unreal Engine 4* (SIGGRAPH 2013).
- Fdez-Agüera, *A Multiple-Scattering Microfacet Model for Real-Time Image-based Lighting* (JCGT 2019); Emmanuel Turquin, *Practical multiple scattering compensation for microfacet models* (2019).
