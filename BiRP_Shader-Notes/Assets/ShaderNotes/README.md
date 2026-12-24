# Shader notes (Built-in Render Pipeline)

Personal notes and experiments on shaders and image effects for Unity's Built-in Render Pipeline,
one folder and one demo scene per topic.

- Open `Assets/ShaderNotes/_Common/Scenes/00_Menu.unity` and press Play to browse all demos, or open any
  `NN_*/NN_*.unity` directly. Inside a demo: **N / B** next / previous, **M** menu, **H** hide the info panel.
- Menu: type to filter, Enter opens the first match. Card thumbnails are `_Common/Resources/MenuThumbs/<scene name>.jpg`
  (384x216 captures of each scene with the panels hidden); a scene without one just shows an empty frame.
- Web build: scenes that need geometry, tessellation or compute shaders (`desktopOnlyPrefixes` in `DemoMenu.cs`) show
  `_Common/Resources/DesktopCaptures/<scene name>.jpg` (1280x720 capture of the desktop build) instead of running.
- Each folder has a `README.md` with notes, the files and implementation notes.
- Third-party licence notice: `LICENSE_ThirdParty.txt`.

| # | Topic |
|---|-------|
| 01 | [Introduction to image effects](01_Introduction-to-Image-Effects/README.md) |
| 02 | [Simple masks](02_Simple-Masks/README.md) |
| 03 | [Custom masks: disc mask](03_Custom-Masks-Disc/README.md) |
| 04 | [Custom masks: ring mask](04_Custom-Masks-Ring/README.md) |
| 05 | [Random stripes mask](05_Random-Stripes-Mask/README.md) |
| 06 | [Simple displacement](06_Simple-Displacement/README.md) |
| 07 | [Custom wavy displacement](07_Custom-Wavy-Displacement/README.md) |
| 08 | [Waving displacement](08_Waving-Displacement/README.md) |
| 09 | [Chromatic aberration](09_Chromatic-Aberration/README.md) |
| 10 | [Night-time shader](10_Night-Time/README.md) |
| 11 | [Glitch image effect](11_Glitch-Image-Effect/README.md) |
| 12 | [Shockwave effect](12_Shockwave/README.md) |
| 13 | [GrabPass](13_GrabPass/README.md) |
| 14 | [Dissolve shader](14_Dissolve/README.md) |
| 15 | [Stencil shader (Antichamber effect)](15_Stencil-Antichamber/README.md) |
| 16 | [Shader bits: world space & screen space](16_ShaderBits-World-Screen-Space/README.md) |
| 17 | [Shader bits: camera distance, view direction & normals](17_ShaderBits-Distance-ViewDir-Normals/README.md) |
| 18 | [Firewatch multi-coloured fog](18_Firewatch-Fog/README.md) |
| 19 | [ABZÛ portal cards](19_Abzu-Portal-Cards/README.md) |
| 20 | [BLUK visuals (2D fog & parallax)](20_BLUK-Visuals/README.md) |
| 21 | [Directional colouring](21_Directional-Coloring/README.md) |
| 22 | [Snow shader](22_Snow/README.md) |
| 23 | [Shader bits: camera depth textures](23_ShaderBits-Depth-Textures/README.md) |
| 24 | [Edge detection image effect](24_Edge-Detection/README.md) |
| 25 | [Gradient mapper](25_Gradient-Mapper/README.md) |
| 26 | [Directional dissolve](26_Directional-Dissolve/README.md) |
| 27 | [Spherical mask dissolve](27_Spherical-Mask-Dissolve/README.md) |
| 28 | [Unlit waterfall](28_Unlit-Waterfall/README.md) |
| 29 | [Vertical fog (intersection)](29_Vertical-Fog/README.md) |
| 30 | [Teleportation dissolve](30_Teleportation-Dissolve/README.md) |
| 31 | [Radial blur](31_Radial-Blur/README.md) |
| 32 | [Spherical mask post-processing effect](32_Spherical-Mask-PostProcess/README.md) |
| 33 | [Butterflies & fish (vertex animation)](33_Butterflies-and-Fish/README.md) |
| 34 | [Surface shader: custom lighting override](34_Surface-Shader-Lighting/README.md) |
| 35 | [LUT colour grading](35_LUT-Color-Grading/README.md) |
| 36 | [SDF icons](36_SDF-Icons/README.md) |
| 37 | [Parallax effect (part 1)](37_Parallax-Part1/README.md) |
| 38 | [Parallax effect (part 2): layered parallax](38_Parallax-Part2-Layered/README.md) |
| 39 | [Interior mapping](39_Interior-Mapping/README.md) |
| 40 | [VFX master shader (part 1): apprentice](40_VFX-Master-Shader-Part1/README.md) |
| 41 | [VFX master shader (part 2)](41_VFX-Master-Shader-Part2/README.md) |
| 42 | [VFX master shader (part 3): transparent](42_VFX-Master-Shader-Part3/README.md) |
| 43 | [GrabPass distortion](43_GrabPass-Distortion/README.md) |
| 44 | [Simple subsurface scattering](44_Subsurface-Scattering/README.md) |
| 45 | [Water shader](45_Water-Shader/README.md) |
| 46 | [Geometry shaders](46_Geometry-Shaders/README.md) |
| 47 | [Grass shader (part 1)](47_Grass-Shader-Part1/README.md) |
| 48 | [Grass shader (part 2)](48_Grass-Shader-Part2/README.md) |
| 49 | [Cel shading](49_Cel-Shading/README.md) |
| 50 | [Cliff terrain shader](50_Cliff-Terrain/README.md) |
| 51 | [Stylized water shader](51_Stylized-Water/README.md) |
| 52 | [Sky shader](52_Sky-Shader/README.md) |
| 53 | [Volumetric clouds](53_Volumetric-Clouds/README.md) |
| 54 | [Ray marching (signed distance fields)](54_Raymarching-SDF/README.md) |
| 55 | [Ray marching a fractal (Mandelbulb)](55_Raymarching-Fractal/README.md) |
| 56 | [Ray tracing (path tracer)](56_Ray-Tracing/README.md) |
| 57 | [GPU text rendering (Bézier glyphs)](57_GPU-Text-Rendering/README.md) |
| 58 | [Planet atmosphere and ocean](58_Planet-Atmosphere-Ocean/README.md) |
| 59 | [Billboard shader](59_Billboard-Shader/README.md) |
| 60 | [DrawProcedural (no mesh)](60_Draw-Procedural/README.md) |
| 61 | [Indirect GPU instancing](61_GPU-Instancing-Indirect/README.md) |
| 62 | [Screen-space ambient occlusion](62_Ambient-Occlusion/README.md) |
| 63 | [Volumetric light (sun shafts)](63_Volumetric-Light/README.md) |
| 64 | [Painterly filter (Kuwahara)](64_Painterly-Filter/README.md) |
| 65 | [Physically based shading](65_Physically-Based/README.md) |
| 66 | [Screen-space reflections](66_Screen-Space-Reflections/README.md) |
| 67 | [Temporal antialiasing](67_Temporal-AA/README.md) |
| 68 | [Skin](68_Skin/README.md) |
| 69 | [Ocean by Fourier transform](69_Ocean/README.md) |
| 70 | [Hair](70_Hair/README.md) |
| 71 | [Rooms behind the windows](71_Interior-Mapping/README.md) |
| 72 | [Day and night](72_Day-and-Night/README.md) |
| 73 | [Deep snow](73_Deep-Snow/README.md) |
| 74 | [Pixel art](74_Pixel-Art/README.md) |
| 75 | [Oil strokes](75_Oil-Strokes/README.md) |
| 76 | [Watercolour and ink](76_Watercolour-and-Ink/README.md) |
| 77 | [Hatching and halftone](77_Hatching-and-Halftone/README.md) |
