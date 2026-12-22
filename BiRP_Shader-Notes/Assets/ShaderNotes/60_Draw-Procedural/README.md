# 60 · DrawProcedural (no mesh)

![DrawProcedural (no mesh)](../../../../docs/screenshots/60_Draw-Procedural.jpg)

- **Demo scene:** `60_Draw-Procedural.unity`

## Notes

GPU-generated geometry drawn without a `Mesh`.

- `ProcTest.compute` runs one thread per grid cell and writes its 6 vertices (2 triangles, position + normal) into a `RWStructuredBuffer<Vertex>`. The surface is a sum of sine waves animated with `time`; normals come from central differences of the height function.
- The same buffer is bound to the material as a `StructuredBuffer<Vertex>`. The vertex shader has no vertex attributes: it takes `uint vertexID : SV_VertexID` and reads `VertexBuffer[vertexID]`.
- `Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles, vertexCount)` issues the draw every frame; the bounds are only used for culling.
- The fragment shader shades with a height gradient and Lambert lighting, and draws grid lines on the cell borders (`frac` + `fwidth`) to show the generated quads.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `ProcTest.compute`, `DrawMat.shader`
- **Scripts/**: `ProceduralTest.cs`

## Implementation notes

- There is no renderer, so `unity_ObjectToWorld` is not set for the draw: the script passes `transform.localToWorldMatrix` as `_LocalToWorld` and the sun direction as `_SunDir`.
- Vertex stride is 24 bytes (`sizeof(float) * 6`) and must match the HLSL struct.
- `Cull Off` with `SV_IsFrontFace` to flip the normal, so the surface can be seen from below.
- The buffer is recreated if `resolution` changes and released in `OnDestroy`.
- Base for particle systems, grass or any geometry that is simulated on the GPU and never read back.
