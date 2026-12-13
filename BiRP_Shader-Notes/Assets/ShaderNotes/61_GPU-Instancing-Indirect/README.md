# 61 · Indirect GPU instancing

- **Demo scene:** `61_GPU-Instancing-Indirect.unity`

## Notes

Drawing huge numbers of the same mesh with per-instance data that lives only on the GPU.

- **Arguments buffer:** 5 uints (index count, instance count, start index, base vertex, start instance) in a `ComputeBufferType.IndirectArguments` buffer. A compute shader could change the instance count without the CPU knowing.
- **Per-instance data:** a `StructuredBuffer<Particle>` (position, colour). The vertex shader takes `uint instanceID : SV_InstanceID`, reads `Particles[instanceID]` and offsets the mesh vertex by the particle position.
- **Animation:** `Animate.compute` (64 threads per group) updates the positions in place every frame.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Animate.compute`, `InstancedUnlit.shader`
- **Scripts/**: `InstancingExample.cs`

## Implementation notes

- Particle stride is taken from `Marshal.SizeOf<Particle>()` so it always matches the HLSL struct (two float3 = 24 bytes).
- Bounds passed to the draw must contain every instance, otherwise the whole batch is culled at once.
