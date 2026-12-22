# 61 · Indirect GPU instancing

![Indirect GPU instancing](../../../../docs/screenshots/61_GPU-Instancing-Indirect.jpg)

- **Demo scene:** `61_GPU-Instancing-Indirect.unity`

## Notes

Drawing huge numbers of the same mesh with per-instance data that lives only on the GPU.

- **Arguments buffer:** 5 uints (index count, instance count, start index, base vertex, start instance) in a `ComputeBufferType.IndirectArguments` buffer. A compute shader could change the instance count without the CPU knowing.
- **Per-instance data:** a `StructuredBuffer<Particle>` (position, colour). The vertex shader takes `uint instanceID : SV_InstanceID`, reads `Particles[instanceID]` and adds the particle position to the scaled mesh vertex (`UnityWorldToClipPos`), with a simple Lambert term from the mesh normal.
- **Animation:** `Animate.compute` (64 threads per group) moves every particle outwards at its own random speed and restarts it near the centre once it passes `maxRadius`, so the burst loops.

**Desktop only:** compute shaders are not available in WebGL.

## Files

- **Shaders/**: `Animate.compute`, `InstancedUnlit.shader`
- **Scripts/**: `InstancingExample.cs`

## Implementation notes

- Particle stride is taken from `Marshal.SizeOf<Particle>()` so it always matches the HLSL struct (two float3 = 24 bytes).
- `unity_ObjectToWorld` is not meaningful for an indirect draw, so the shader works in world space directly.
- Bounds passed to the draw must contain every instance, otherwise the whole batch is culled at once.
