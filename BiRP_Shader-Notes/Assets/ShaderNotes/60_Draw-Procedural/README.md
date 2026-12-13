# 60 · DrawProcedural (no mesh)

- **Demo scene:** `60_Draw-Procedural.unity`

## Notes

The minimum setup for GPU-generated geometry.

- `ProcTest.compute` writes 6 positions (two triangles) into a `RWStructuredBuffer<float3>`.
- The same buffer is bound to the material as a `StructuredBuffer<float3>`; the vertex shader takes `uint id : SV_VertexID` instead of vertex attributes and reads `VertexBuffer[id]`.
- `Graphics.DrawProcedural(material, bounds, MeshTopology.Triangles, 6)` issues the draw every frame; the bounds are only used for culling.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `ProcTest.compute`, `DrawMat.shader`
- **Scripts/**: `ProceduralTest.cs`

## Implementation notes

- Buffers are created with `new ComputeBuffer(count, stride)` and released in `OnDestroy`.
- Base for particle systems, grass or any geometry that is simulated on the GPU and never read back.
