# Sea1: dimensional swell and sunlit shore

The prior Sea1 optics pass had real underwater spatial cues, but the motion still read as a plane. The first
implementation inherited only about 22 mm of available wave amplitude from the shared calm RowingPool field, which
also faded out around 12 m. Increasing reflection, normal-map ripples or contrast cannot produce occlusion against
pilings and a shifting waterline. Those previous Sea1 art rules are superseded. Rowing input, hull/blade response close
to the boat, route, docks, island, radio, depth-mask ordering, stereo rendering and standalone constraints remain.

## Why this approach

- [Finch, GPU Gems, Effective Water Simulation](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-1-effective-water-simulation-physical-models)
  separates the scales resolved by the surface mesh from those only resolved by smaller optical slopes. We elected
  to add a genuine resolved surface, not more bump strength.
- [Tessendorf, Simulating Ocean Water](https://jtessen.people.clemson.edu/reports/papers_files/waterslides2001.pdf)
  documents dispersion and the value of a mixture of wave directions. [Scripps CDIP wave measurement](https://cdip.ucsd.edu/m/documents/wave_measurement.html)
  is a useful reminder that open-water components do not arrive as equally spaced parallel ridges. The six Sea1
  terms are authored, not a fitted forecast or a runtime FFT.
- [Crest Shoreline Simulation](https://docs.crest.waveharmonic.com/Packages/ShallowWater/Shorelines.html) shows the
  kind of advancing/retreating interaction intended by the user-supplied sunlit cove reference. No package is used
  here. We retained the lightest designed approximation, not a shallow-water-fluid solver or a calibrated breaking
  model. No reference image is copied into the project.
- [Bruneton, Neyret and Holzschuch, Real-Time Realistic Ocean Lighting](https://diglib.eg.org/items/fb727c69-2be2-4edd-833e-f7a9baea9b63)
  informed our geometry, optical-normal and distant roughness split. For the absorption and reflection decisions
  retained from the previous pass see [Pelagic research](sea1-pelagic-research.md).

| Approach | Decision |
|---|---|
| Raise normal intensity or recolour the previous low surface | Rejected; cannot shift waterline or obscure a post. |
| Apply larger swell to the whole global water scene and physical boat | Rejected; couples a local art revision to RowingPool, oar leverage, and seated comfort. |
| Full dynamic breaker, planar reflection or opaque/depth buffer copy | Rejected for this implementation; more stereo/tiler cost and gameplay impact than a bounded cove. |
| Shared low chop near the boat, dispersive Sea1 swells elsewhere, world-space graded sand and metric optics | Implemented. Coast and harbour cubemaps are baked once; both eyes sample the same real geometry with their own view directions. |

## Implementation

- `Sea1SwellProfile`, `Sea1SwellField` and `Sea1Swell.hlsl`: six directionally separated 3.58–16.2 m wavelengths;
  actual phase-dependent vertex height, analytical slope, mild crest sharpening and a shared CPU/GPU phase. Longer
  waves and closer ring spacing persist farther from the player, without a blanket geometry subdivision. The
  guard is exactly zero inside 3.60 m around the boat and blends smoothly to full influence by 8.20 m. Within the
  guard, existing paddle and seating physics still use the same short-wave height, gradients and velocities.
- `Sea1ShorelineBuilder`: real 1,680-triangle graded cove sand (visual only, not a new walkable or collision route).
  When the water rises it occludes actual sand, when it falls the sand emerges. Bathymetry incorporates the
  same authored shoreline. Inside the sand pocket, the atlas reserves the lowest material-class B values for sand
  and uses A to encode signed grade for both dry and submerged sand. Subtracting the real grade from the instantaneous
  surface gives film thickness even above the old still-water level. Dampness follows that grade; a local lip responds
  to actual wave rise speed, slope, crest and wet thickness instead of painting a fixed white edge.
- `Sea1Pelagic.shader`: keeps separate per-eye water-column attenuation, refraction and dielectric reflection. A pale
  bottom remains visible in the cove in the right angle, giving way to jade shallow water and the bluer open sea.
  A separate `Sea1CoastalDay` asset reduces fill on stone and uses matching static sky and harbour probe colours;
  shared Morning, RowingPool, and LampRoom do not inherit the change. The probe bake excludes the dynamic sand/water
  surfaces; a build-time guard rejects Unity's shader-error magenta instead of letting it tint the shore.
- There is no new current lane, SSR, opaque/depth frame copy, third-party package, reflection-camera update,
  or compute solver. Vertex cost for six waves, foam pixel work and headset comfort still need device measurements.

See [fixed-camera and motion captures](../captures/sea1-swell/README.md) for test setup and limits.
