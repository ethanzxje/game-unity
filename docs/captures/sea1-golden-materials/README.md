# Sea1 — golden light with weathered coastal materials

Comparison target: the user’s feedback on the previous Sea1 Reference Coast build, retaining its
village, natural arch, keeper island, route, existing wooden boat, no visible radio, and working
manual mirror. No scene-reference image or external texture was imported for this pass.

## Source work

- The visible sunrise uses pale clear blue above, sunlit yellow and gold against neutral cool shadow,
  with the same 12.5° solar elevation and the same world/gallery azimuth mapping. Separate 128 px
  scene and gallery sky probes match the new atmosphere; a sunless sea ambient sample keeps the
  direct specular lobe tied to the real sun. Same-frame isolation found the continuous gray polish
  survived when the direct glint was disabled, whereas disabling the indirect reflection uncovered
  the volume shift and the direct trail. The new version filters and masks that indirect contribution
  instead of turning off physical near-surface Fresnel or changing any wave/displacement code.
- `Art/blender/ch1_coastal_bedding_data.py` generates a tileable 1024² linear packed map:
  relief, fissure coverage and mineral-weathering variation. The cliff shader projects it across
  world-meter-scale bedding, derives fine normals from the filtered height, reserves muted moss
  for shelves above the wet toe and uses the original physical shoreline. Normalized triplanar
  projection remains consistent between rock LODs. Each light facet is not a new mesh.
- The Blender arch and keeper generators use actual trunks and irregular branching masses, with
  separate bark/crown slots and differently tinted upper foliage and cool interior. The arch and
  keeper stone/shape, landmark transforms, lake/shore constraints, and physics remain the same.
- `Art/blender/ch1_marine_wood_maps.py` generates two shared 1024² marine wood textures: sRGB albedo
  and linear height, roughness and recess data. The boat keeps its original mesh, old atlas's actual
  plank breaks and minor wear, and the replacement fibers follow the transverse deck/thwarts versus
  the long sides of the hull. The hamlet has true per-piece UV axes (0.40 m/U and 2.0 m/V),
  including boards, beams and supports. The scenic boardwalk uses each piece’s measured long
  dimension, crossing-board or upright. The playable pier retains its original calibrated PBR
  maps with less gloss rather than adding a second aliasing grain layer. The new wooden surfaces
  use filtered height-derived micro normals,
  independently stored roughness, selective dark water marks and diffuse worn faces, not gloss.
  All three maps use mipmapped ASTC on Android (6×6/6×6/5×5; approximately 2.1 MB with mips in total),
  are shared across their renderers and add no full-screen pass.

Reference studies (viewed, not downloaded): [weathered brown planks](https://polyhaven.com/a/weathered_brown_planks),
[dry timber](https://polyhaven.com/a/wooden_planks), and [seaside rock](https://polyhaven.com/a/seaside_rock).
These were used to distinguish fiber scale, wear, wet/dry zones and roughness, not as texture input.

Artifacts are local in `Builds/sea1-golden-materials-2026-12-16`. `before/Sea1` includes same-pose
wide coast, arch and tree closeups; `before-close/Sea1` contains the matching close boat and deck,
with credible diagnostic splits `S18_Sun.optics-1` (indirect sky excluded) and `optics-2`
(direct glitter excluded). Debug variants are not used by any production material.

The selected seated overview and final pier close-up are in `selected/Sea1`; use
`release/Sea1` for the unchanged final boat, arch and trees close-ups. The visual
comparisons and captured gameplay use Meta XR Simulator. Editor mesh statistics
are scene estimates, not hardware timings or verification of 72 Hz on a Quest.

## Selected validation

On identical S18 framing the median sampled off-glint sea pixel was RGB (118,129,134)
before, unchanged when only direct glint was removed, and (81,112,113) in the selected
look. This is a comparative screen sample, not a physical reflectance measurement.
The warm sky patch moved from (207,174,169) to (212,206,184). Selected seated S1 is
232,087 unique frustum triangles (35,967 water) and 78 Editor draw submissions at the
recorded Mobile settings. The full selected edit suite passed 42 cases, and the
actual controller-driven mirror PlayMode regression passed: wrong aim stays dark,
interruption resets, sustained aim ignites the wick without granting a finished lens.
