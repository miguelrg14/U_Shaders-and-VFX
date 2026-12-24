# U_Shaders-and-VFX

Personal study library of shaders and VFX in Unity. Two Unity projects (Unity 6000.7.0f1):

| Project | Pipeline | Content |
|---------|----------|---------|
| [`BiRP_Shader-Notes/`](BiRP_Shader-Notes) | Built-in | Shaders and image effects, one demo scene per topic |
| [`URP_VFX-Notes/`](URP_VFX-Notes) | URP | Real-time VFX made with VFX Graph, one scene per effect |

Open each folder as a separate project in Unity Hub (*Add > Add project from disk*).

## Shader notes (`BiRP_Shader-Notes`)

Notes and experiments on shaders, image effects and VFX techniques, each one with its own **demo scene**,
materials and a README.

- **Unity:** 6000.7.0f1, **Built-in Render Pipeline** (surface shaders, `GrabPass`, `OnRenderImage`).
- **Play it:** [in the browser](https://miguelrg14.github.io/U_Shaders-and-VFX/) (demos 45-48 need geometry/tessellation
  shaders and 53-58, 60-61 need compute shaders, so the web build only shows a capture of them) or download the Windows build from
  [Releases](https://github.com/miguelrg14/U_Shaders-and-VFX/releases).
- **Start here:** open `BiRP_Shader-Notes/Assets/ShaderNotes/_Common/Scenes/00_Menu.unity` and press Play. All demos are in the
  Build Settings, so you can jump between them: **N / B** next / previous, **M** menu, **H** hide the info panel,
  right mouse to orbit, wheel to zoom.
- **Structure:** `BiRP_Shader-Notes/Assets/ShaderNotes/NN_Topic/` contains `Shaders/`, `Scripts/`, `Materials/`, `Textures/`,
  the scene and a `README.md`. `_Common/` holds the shared demo helpers (info panel, menu, orbit camera,
  animators, particle/mesh builders).
- **Textures** are mostly procedurally generated (noises, ramps, LUTs, SDFs, normal maps, cubemap...). Note 57 reads its
  `.ttf` fonts from `BiRP_Shader-Notes/Assets/StreamingAssets/TextRendering/` (each font with its own licence).

Click a picture to open the notes of that demo.

<table>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/01_Introduction-to-Image-Effects/README.md"><img src="docs/screenshots/01_Introduction-to-Image-Effects.jpg" alt="Introduction to image effects"></a><br><sub><b>01</b> · Introduction to image effects</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/02_Simple-Masks/README.md"><img src="docs/screenshots/02_Simple-Masks.jpg" alt="Simple masks"></a><br><sub><b>02</b> · Simple masks</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/03_Custom-Masks-Disc/README.md"><img src="docs/screenshots/03_Custom-Masks-Disc.jpg" alt="Custom masks: disc mask"></a><br><sub><b>03</b> · Custom masks: disc mask</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/04_Custom-Masks-Ring/README.md"><img src="docs/screenshots/04_Custom-Masks-Ring.jpg" alt="Custom masks: ring mask"></a><br><sub><b>04</b> · Custom masks: ring mask</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/05_Random-Stripes-Mask/README.md"><img src="docs/screenshots/05_Random-Stripes-Mask.jpg" alt="Random stripes mask"></a><br><sub><b>05</b> · Random stripes mask</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/06_Simple-Displacement/README.md"><img src="docs/screenshots/06_Simple-Displacement.jpg" alt="Simple displacement"></a><br><sub><b>06</b> · Simple displacement</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/07_Custom-Wavy-Displacement/README.md"><img src="docs/screenshots/07_Custom-Wavy-Displacement.jpg" alt="Custom wavy displacement"></a><br><sub><b>07</b> · Custom wavy displacement</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/08_Waving-Displacement/README.md"><img src="docs/screenshots/08_Waving-Displacement.jpg" alt="Waving displacement"></a><br><sub><b>08</b> · Waving displacement</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/09_Chromatic-Aberration/README.md"><img src="docs/screenshots/09_Chromatic-Aberration.jpg" alt="Chromatic aberration"></a><br><sub><b>09</b> · Chromatic aberration</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/10_Night-Time/README.md"><img src="docs/screenshots/10_Night-Time.jpg" alt="Night-time shader"></a><br><sub><b>10</b> · Night-time shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/11_Glitch-Image-Effect/README.md"><img src="docs/screenshots/11_Glitch-Image-Effect.jpg" alt="Glitch image effect"></a><br><sub><b>11</b> · Glitch image effect</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/12_Shockwave/README.md"><img src="docs/screenshots/12_Shockwave.jpg" alt="Shockwave effect"></a><br><sub><b>12</b> · Shockwave effect</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/13_GrabPass/README.md"><img src="docs/screenshots/13_GrabPass.jpg" alt="GrabPass"></a><br><sub><b>13</b> · GrabPass</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/14_Dissolve/README.md"><img src="docs/screenshots/14_Dissolve.jpg" alt="Dissolve shader"></a><br><sub><b>14</b> · Dissolve shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/15_Stencil-Antichamber/README.md"><img src="docs/screenshots/15_Stencil-Antichamber.jpg" alt="Stencil shader (Antichamber effect)"></a><br><sub><b>15</b> · Stencil shader (Antichamber effect)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/16_ShaderBits-World-Screen-Space/README.md"><img src="docs/screenshots/16_ShaderBits-World-Screen-Space.jpg" alt="Shader bits: world space & screen space"></a><br><sub><b>16</b> · Shader bits: world space & screen space</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/17_ShaderBits-Distance-ViewDir-Normals/README.md"><img src="docs/screenshots/17_ShaderBits-Distance-ViewDir-Normals.jpg" alt="Shader bits: camera distance, view direction & normals"></a><br><sub><b>17</b> · Shader bits: camera distance, view direction & normals</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/18_Firewatch-Fog/README.md"><img src="docs/screenshots/18_Firewatch-Fog.jpg" alt="Firewatch multi-coloured fog"></a><br><sub><b>18</b> · Firewatch multi-coloured fog</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/19_Abzu-Portal-Cards/README.md"><img src="docs/screenshots/19_Abzu-Portal-Cards.jpg" alt="ABZÛ portal cards"></a><br><sub><b>19</b> · ABZÛ portal cards</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/20_BLUK-Visuals/README.md"><img src="docs/screenshots/20_BLUK-Visuals.jpg" alt="BLUK visuals (2D fog & parallax)"></a><br><sub><b>20</b> · BLUK visuals (2D fog & parallax)</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/21_Directional-Coloring/README.md"><img src="docs/screenshots/21_Directional-Coloring.jpg" alt="Directional colouring"></a><br><sub><b>21</b> · Directional colouring</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/22_Snow/README.md"><img src="docs/screenshots/22_Snow.jpg" alt="Snow shader"></a><br><sub><b>22</b> · Snow shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/23_ShaderBits-Depth-Textures/README.md"><img src="docs/screenshots/23_ShaderBits-Depth-Textures.jpg" alt="Shader bits: camera depth textures"></a><br><sub><b>23</b> · Shader bits: camera depth textures</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/24_Edge-Detection/README.md"><img src="docs/screenshots/24_Edge-Detection.jpg" alt="Edge detection image effect"></a><br><sub><b>24</b> · Edge detection image effect</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/25_Gradient-Mapper/README.md"><img src="docs/screenshots/25_Gradient-Mapper.jpg" alt="Gradient mapper"></a><br><sub><b>25</b> · Gradient mapper</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/26_Directional-Dissolve/README.md"><img src="docs/screenshots/26_Directional-Dissolve.jpg" alt="Directional dissolve"></a><br><sub><b>26</b> · Directional dissolve</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/27_Spherical-Mask-Dissolve/README.md"><img src="docs/screenshots/27_Spherical-Mask-Dissolve.jpg" alt="Spherical mask dissolve"></a><br><sub><b>27</b> · Spherical mask dissolve</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/28_Unlit-Waterfall/README.md"><img src="docs/screenshots/28_Unlit-Waterfall.jpg" alt="Unlit waterfall"></a><br><sub><b>28</b> · Unlit waterfall</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/29_Vertical-Fog/README.md"><img src="docs/screenshots/29_Vertical-Fog.jpg" alt="Vertical fog (intersection)"></a><br><sub><b>29</b> · Vertical fog (intersection)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/30_Teleportation-Dissolve/README.md"><img src="docs/screenshots/30_Teleportation-Dissolve.jpg" alt="Teleportation dissolve"></a><br><sub><b>30</b> · Teleportation dissolve</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/31_Radial-Blur/README.md"><img src="docs/screenshots/31_Radial-Blur.jpg" alt="Radial blur"></a><br><sub><b>31</b> · Radial blur</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/32_Spherical-Mask-PostProcess/README.md"><img src="docs/screenshots/32_Spherical-Mask-PostProcess.jpg" alt="Spherical mask post-processing effect"></a><br><sub><b>32</b> · Spherical mask post-processing effect</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/33_Butterflies-and-Fish/README.md"><img src="docs/screenshots/33_Butterflies-and-Fish.jpg" alt="Butterflies & fish (vertex animation)"></a><br><sub><b>33</b> · Butterflies & fish (vertex animation)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/34_Surface-Shader-Lighting/README.md"><img src="docs/screenshots/34_Surface-Shader-Lighting.jpg" alt="Surface shader: custom lighting override"></a><br><sub><b>34</b> · Surface shader: custom lighting override</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/35_LUT-Color-Grading/README.md"><img src="docs/screenshots/35_LUT-Color-Grading.jpg" alt="LUT colour grading"></a><br><sub><b>35</b> · LUT colour grading</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/36_SDF-Icons/README.md"><img src="docs/screenshots/36_SDF-Icons.jpg" alt="SDF icons"></a><br><sub><b>36</b> · SDF icons</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/37_Parallax-Part1/README.md"><img src="docs/screenshots/37_Parallax-Part1.jpg" alt="Parallax effect (part 1)"></a><br><sub><b>37</b> · Parallax effect (part 1)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/38_Parallax-Part2-Layered/README.md"><img src="docs/screenshots/38_Parallax-Part2-Layered.jpg" alt="Parallax effect (part 2): layered parallax"></a><br><sub><b>38</b> · Parallax effect (part 2): layered parallax</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/39_Interior-Mapping/README.md"><img src="docs/screenshots/39_Interior-Mapping.jpg" alt="Interior mapping"></a><br><sub><b>39</b> · Interior mapping</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/40_VFX-Master-Shader-Part1/README.md"><img src="docs/screenshots/40_VFX-Master-Shader-Part1.jpg" alt="VFX master shader (part 1): apprentice"></a><br><sub><b>40</b> · VFX master shader (part 1): apprentice</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/41_VFX-Master-Shader-Part2/README.md"><img src="docs/screenshots/41_VFX-Master-Shader-Part2.jpg" alt="VFX master shader (part 2)"></a><br><sub><b>41</b> · VFX master shader (part 2)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/42_VFX-Master-Shader-Part3/README.md"><img src="docs/screenshots/42_VFX-Master-Shader-Part3.jpg" alt="VFX master shader (part 3): transparent"></a><br><sub><b>42</b> · VFX master shader (part 3): transparent</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/43_GrabPass-Distortion/README.md"><img src="docs/screenshots/43_GrabPass-Distortion.jpg" alt="GrabPass distortion"></a><br><sub><b>43</b> · GrabPass distortion</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/44_Subsurface-Scattering/README.md"><img src="docs/screenshots/44_Subsurface-Scattering.jpg" alt="Simple subsurface scattering"></a><br><sub><b>44</b> · Simple subsurface scattering</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/45_Water-Shader/README.md"><img src="docs/screenshots/45_Water-Shader.jpg" alt="Water shader"></a><br><sub><b>45</b> · Water shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/46_Geometry-Shaders/README.md"><img src="docs/screenshots/46_Geometry-Shaders.jpg" alt="Geometry shaders"></a><br><sub><b>46</b> · Geometry shaders</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/47_Grass-Shader-Part1/README.md"><img src="docs/screenshots/47_Grass-Shader-Part1.jpg" alt="Grass shader (part 1)"></a><br><sub><b>47</b> · Grass shader (part 1)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/48_Grass-Shader-Part2/README.md"><img src="docs/screenshots/48_Grass-Shader-Part2.jpg" alt="Grass shader (part 2)"></a><br><sub><b>48</b> · Grass shader (part 2)</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/49_Cel-Shading/README.md"><img src="docs/screenshots/49_Cel-Shading.jpg" alt="Cel shading"></a><br><sub><b>49</b> · Cel shading</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/50_Cliff-Terrain/README.md"><img src="docs/screenshots/50_Cliff-Terrain.jpg" alt="Cliff terrain shader"></a><br><sub><b>50</b> · Cliff terrain shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/51_Stylized-Water/README.md"><img src="docs/screenshots/51_Stylized-Water.jpg" alt="Stylized water shader"></a><br><sub><b>51</b> · Stylized water shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/52_Sky-Shader/README.md"><img src="docs/screenshots/52_Sky-Shader.jpg" alt="Sky shader"></a><br><sub><b>52</b> · Sky shader</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/53_Volumetric-Clouds/README.md"><img src="docs/screenshots/53_Volumetric-Clouds.jpg" alt="Volumetric clouds"></a><br><sub><b>53</b> · Volumetric clouds</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/54_Raymarching-SDF/README.md"><img src="docs/screenshots/54_Raymarching-SDF.jpg" alt="Ray marching (signed distance fields)"></a><br><sub><b>54</b> · Ray marching (signed distance fields)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/55_Raymarching-Fractal/README.md"><img src="docs/screenshots/55_Raymarching-Fractal.jpg" alt="Ray marching a fractal (Mandelbulb)"></a><br><sub><b>55</b> · Ray marching a fractal (Mandelbulb)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/56_Ray-Tracing/README.md"><img src="docs/screenshots/56_Ray-Tracing.jpg" alt="Ray tracing (path tracer)"></a><br><sub><b>56</b> · Ray tracing (path tracer)</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/57_GPU-Text-Rendering/README.md"><img src="docs/screenshots/57_GPU-Text-Rendering.jpg" alt="GPU text rendering (Bézier glyphs)"></a><br><sub><b>57</b> · GPU text rendering (Bézier glyphs)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/58_Planet-Atmosphere-Ocean/README.md"><img src="docs/screenshots/58_Planet-Atmosphere-Ocean.jpg" alt="Planet atmosphere and ocean"></a><br><sub><b>58</b> · Planet atmosphere and ocean</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/59_Billboard-Shader/README.md"><img src="docs/screenshots/59_Billboard-Shader.jpg" alt="Billboard shader"></a><br><sub><b>59</b> · Billboard shader</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/60_Draw-Procedural/README.md"><img src="docs/screenshots/60_Draw-Procedural.jpg" alt="DrawProcedural (no mesh)"></a><br><sub><b>60</b> · DrawProcedural (no mesh)</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/61_GPU-Instancing-Indirect/README.md"><img src="docs/screenshots/61_GPU-Instancing-Indirect.jpg" alt="Indirect GPU instancing"></a><br><sub><b>61</b> · Indirect GPU instancing</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/62_Ambient-Occlusion/README.md"><img src="docs/screenshots/62_Ambient-Occlusion.jpg" alt="Screen-space ambient occlusion"></a><br><sub><b>62</b> · Screen-space ambient occlusion</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/63_Volumetric-Light/README.md"><img src="docs/screenshots/63_Volumetric-Light.jpg" alt="Volumetric light (sun shafts)"></a><br><sub><b>63</b> · Volumetric light (sun shafts)</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/64_Painterly-Filter/README.md"><img src="docs/screenshots/64_Painterly-Filter.jpg" alt="Painterly filter (Kuwahara)"></a><br><sub><b>64</b> · Painterly filter (Kuwahara)</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/65_Physically-Based/README.md"><img src="docs/screenshots/65_Physically-Based.jpg" alt="Physically based shading"></a><br><sub><b>65</b> · Physically based shading</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/66_Screen-Space-Reflections/README.md"><img src="docs/screenshots/66_Screen-Space-Reflections.jpg" alt="Screen-space reflections"></a><br><sub><b>66</b> · Screen-space reflections</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/67_Temporal-AA/README.md"><img src="docs/screenshots/67_Temporal-AA.jpg" alt="Temporal antialiasing"></a><br><sub><b>67</b> · Temporal antialiasing</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/68_Skin/README.md"><img src="docs/screenshots/68_Skin.jpg" alt="Skin"></a><br><sub><b>68</b> · Skin</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/69_Ocean/README.md"><img src="docs/screenshots/69_Ocean.jpg" alt="Ocean by Fourier transform"></a><br><sub><b>69</b> · Ocean by Fourier transform</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/70_Hair/README.md"><img src="docs/screenshots/70_Hair.jpg" alt="Hair"></a><br><sub><b>70</b> · Hair</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/71_Interior-Mapping/README.md"><img src="docs/screenshots/71_Interior-Mapping.jpg" alt="Rooms behind the windows"></a><br><sub><b>71</b> · Rooms behind the windows</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/72_Day-and-Night/README.md"><img src="docs/screenshots/72_Day-and-Night.jpg" alt="Day and night"></a><br><sub><b>72</b> · Day and night</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/73_Deep-Snow/README.md"><img src="docs/screenshots/73_Deep-Snow.jpg" alt="Deep snow"></a><br><sub><b>73</b> · Deep snow</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/74_Pixel-Art/README.md"><img src="docs/screenshots/74_Pixel-Art.jpg" alt="Pixel art"></a><br><sub><b>74</b> · Pixel art</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/75_Oil-Strokes/README.md"><img src="docs/screenshots/75_Oil-Strokes.jpg" alt="Oil strokes"></a><br><sub><b>75</b> · Oil strokes</sub></td>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/76_Watercolour-and-Ink/README.md"><img src="docs/screenshots/76_Watercolour-and-Ink.jpg" alt="Watercolour and ink"></a><br><sub><b>76</b> · Watercolour and ink</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="25%"><a href="BiRP_Shader-Notes/Assets/ShaderNotes/77_Hatching-and-Halftone/README.md"><img src="docs/screenshots/77_Hatching-and-Halftone.jpg" alt="Hatching and halftone"></a><br><sub><b>77</b> · Hatching and halftone</sub></td>
</tr>
</table>

## VFX notes (`URP_VFX-Notes`)

Real-time VFX built with **VFX Graph** in URP (bloom + ACES tonemapping), one folder and scene per effect.
See [`URP_VFX-Notes/Assets/VFXNotes/README.md`](URP_VFX-Notes/Assets/VFXNotes/README.md) for the workflow.
VFX Graph needs compute shaders, so these effects ship only in the Windows build
([Releases](https://github.com/miguelrg14/U_Shaders-and-VFX/releases)).

## Licence

- Third-party licence notice for part of the shader/script code: `BiRP_Shader-Notes/Assets/ShaderNotes/LICENSE_ThirdParty.txt`.
- Everything else: this repository's licence (`LICENSE`).


## Publishing to itch.io

`.github/workflows/publish-itch.yml` uploads the game to itch.io with [butler](https://itch.io/docs/butler/) when a release is published and on every push to main (web build from GitHub Pages) (or by hand from **Actions > Publish to itch.io**). Every file of the release goes to its channel (web build -> `html5`, Windows -> `windows`, Linux -> `linux`, APK -> `android`).

One-time setup in **Settings > Secrets and variables > Actions**:

- Secret `BUTLER_API_KEY`: an API key from https://itch.io/user/settings/api-keys
- Variable `ITCH_GAME`: the itch.io page as `user/game`, e.g. `miguel-rg14/shader-notes`

The web build uses the full-window template in `Assets/WebGLTemplates/FullWindow`, so it fills the itch.io frame or the browser window at any size.
