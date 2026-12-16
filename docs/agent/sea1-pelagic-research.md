# Sea1 water: near shelf, optical depth, and open sea

**Decision (2026-12-16):** supersedes the old Sea1-specific flat, effectively opaque water art.
The previous uniform 30 m depth, single painted foam ribbon, broad lake-like reflective sheen and artificial
horizon folding are no longer art requirements in Sea1. These remain implemented only in older material assets
and shared contexts such as RowingPool. Boat/gameplay, depth-mask ordering, headset comfort and standalone GPU
constraints are separate and unchanged.

## References that changed a decision

- [Bruneton, Neyret and Holzschuch, Real-time Realistic Ocean Lighting (authors' paper)](https://anato-data.inrialpes.fr/Publications/2010/BNH10/article.pdf)
  distinguishes resolved geometry, resolved normals and unresolved reflectance. Sea1 uses the same safe geometry as the
  physics sampler, two crossed optical slope bands at shorter scales, and adds unresolved slope variance to lobe roughness.
  We did not copy their implementation, use their performance results or claim their multiscale solver.
- [Cox and Munk, sea slopes measured from sun glitter](https://opg.optica.org/josa/abstract.cfm?URI=josa-44-11-838):
  a sun path emerges from a distribution of sloping facets, not a prepainted visible stripe. Direct sun glint is a lobe
  from the same optical normals and is separate from the actual sky/harbour reflection.
- [Lee, Carder, Mobley et al., measurements/model of shallow-water optical return](https://www.ldeo.columbia.edu/~ajit/Papers/Lee1999AO.pdf):
  keep bottom return, scattered water-column return, and surface reflection distinct. Color follows the metric path
  into and back out of the water; no depth-colored decal over the open sea. Project coefficients are art-calibrated,
  not a measurement of water chemistry.
- [National Park Service, Schoodic rocky shore](https://npgallery.nps.gov/AssetDetail/b1523a55-c59b-4e69-b677-38491062d40d)
  and [NOAA, Farallones coastal habitats](https://sanctuaries.noaa.gov/pgallery/pgfarallones/habitats/gof_habitats.html):
  use irregular boulders, shelves, scour/beach deposits and pockets of wash, not a constant-width turquoise strip around
  an island. Reference only, no image licensed into the level.
- [Unity 6.3, untethered XR optimization](https://docs.unity.com/en-us/engine/6000.3/manual/xr/graphics/untethered-device-optimization):
  no new URP opaque/depth texture, no planar/SSR pass, and no runtime FFT/compute or reflection-camera update just for Sea1.

## Chosen approximation and alternatives

| Alternative | Decision |
|---|---|
| Retune flat water with new color and wave strength | Rejected; cannot reveal any underwater spatial reference. |
| Transparent surface, full world seabed and screen-space depth/refraction | Rejected for this device pass; extra overdraw and depth/opaque capture rather than a bounded local solution. |
| Planar or screen-space dynamic reflection, or a full wave FFT | Rejected for this pass; stereo/cost/comfort unknown, no new GPU allocation or geometry budget available. |
| Metric bathymetric heightfield + world-space refracted shading + bounded static harbour probes | Implemented for Sea1 only. The exposed part of the actual rock intersections seeds the shoreline and underwater rock geometry. A shaped, deterministic shelf continues between those rock faces and deep water. Two bounded height samples reveal the bottom without referencing a screen buffer. |

The generated 1024² field covers 192 m across (4 MiB RGBA). R stores a square-root companded depth up to 26 m,
G stores nearest rock shore up to 30 m, and B/A hold authored bed class and local variation. The field combines
8,790 true rock/water intersections with 67,197 local submerged/crossing rock triangles. Decoded example values are
0.49 m beside the close dock shelf, 1.00 m at the nearby harbour turn, 1.79 m at boat start, 5.76 m near mid-channel/
reef, and 26.0 m in deep water. Fine bed color uses the project's existing local CC0 slate-photo derivative.
The seabed is a world-space optical heightfield, not a new collision surface and not a full underwater player environment.

The shader uses per-eye direction, Snell refraction to two bounded heightfield points only in the near shallows,
wavelength-dependent in/out attenuation, rough dielectric Fresnel, and two baked harbour sky/rock/pier cubes.
It uses the scene sky outside their local influence. Putting the first home probe under the dock failed the visual gate;
the accepted probe sees the actual island and pilings from beside the pier. The accepted grazing lobe avoids switching
individual facets between bright sky and artificial black slits. Foam is locally wave-caught at actual rock waterlines.
An opt-in Sea1 component uploads the actual hull's position, forward axis and speed for contact shadow and a low-energy
bow/wake pattern. No changes to CPU buoyancy, waves, controller, camera comfort, oar feedback, radio, or colliders.

## Verification and remaining limits

See [same poses and wave phase](../captures/sea1-pelagic/README.md). Simulator desktop evidence is not Quest rendering.
The new shader preserves 35,137 water mesh triangles, the existing draw, the boat depth mask, and the current-lane
setting; editor counts and the compile do not predict fragment cost on two Quest eyes. Measure hardware app GPU time,
stale frames and 72 Hz thermal soak, stereo shoreline/refraction, and a held-paddle stroke. The baked cubes cannot
reflect moving boat/people or future time-of-day changes, and the phase-based foam does not model a breaking surf solver.
