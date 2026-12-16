# Sea1: matte coast, early hull, planted ledges and two lighthouse bands

## Scope

- The first preserved version of the current playable `RowBoatEdit1` hull is `36e6172`. Restore the era's 9 exact albedo, normal and metallic/smoothness source files from `Art/textures/RowBoatEdit1/original/` into 3 local `OriginalHull` materials (8 slots over the boat LODs). Do not replace geometry, the original shared prefab, current oars, dynamics, hands, or the foredeck hint audio; the visible radio/rope/trim are not restored.
- Retain the wave mesh/displacement, bathymetry, foam, oar interactions and cove depth. Use the area-specific `M_Sea1MatteShore` for less reflected skylight coverage at grazing angles, a narrower/dimmer direct lobe and less artificially modulated body brightness. The old reflected level remains available as a review toggle on a *cloned* Play-mode material. This is not zero specular; close Fresnel and the shallow-clear transition remain.
- Reintroduce just the two original weathered brick red bands at 25.8–45.8% and 63.3–81.25% of the tower shaft, measured from the old FBX's assignments to `LH_BrickRed` and `LH_StoneCream`. The current tower, cottage, positions and red cap keep their geometry; the lantern stays dark before the actual story solve.
- Replace repeating fissures as the primary visible rock structure. Irregular world-meter layer placement, exposure/porosity, shallow normal relief, and real local wet/dry contact now supply the main shading. Tile-map relief is only a low-weight detail; the lower wet rock remains distinct. No green paint-only grass.
- `ch1_reference_arch_groundcover.py` and `ch1_reference_keeper_groundcover.py` author separate deterministic opaque meshes against the approved terrain LODs. Folded, curved blades and thin raised moss cushions sit on actual ledges, leave sheer exposed faces visible and never add collision. Underlying rock geometry and the playable route/stairs remain untouched. New imported grass/moss combined: **23,192 near / 6,152 far triangles** (9,378/2,770 arch plus 13,814/3,382 Keeper after import; two material slots per active tier).

## A/B

All images are from the real Meta XR Simulator scene, not illustration. The local evidence has `before/Sea1`, `first-review/Sea1`, and `release/Sea1` under `Builds/sea1-coast-stripes-2026-12-16`.
- `S25_UploadLook`: closest reproduced seated/downward angle to the requested screenshot. `first-review/Sea1/S25_UploadLook.optics-{0,1}.png` isolates the water appearance at one freeze frame; both files differ, while the bow patch does not. In the 137×125 focus region (x=580–716, y=190–314), screen luminance p95 was 176.5 versus 120.7. Pixels above a screen luminance of 147 dropped from 6,005 to 0. These numbers are image values, not physical reflectance or a headset test.
- `S27_ArchGrass` checks relief without mistaking a vertical underside for a place grass should grow. `S30_ArchLedge` and `S31_KeeperTurf` show modelled blades/moss on the approved rock at close range.
- `S1_Start` and `S29_TowerWide` show the retained route and tower, including the two bands.

## Counting

Use the Simulator camera's stereo-frustum union and one predicted LOD per renderer; count each visible candidate triangle once, with no occlusion deduction or double-eye double-count. All enabled Sea1 mesh renderers of all LODs are recorded separately in the inventory; this total is not simultaneously drawn. The Unity *Triangles Count* profiler recorder is a different metric, with rendering passes and Editor overhead. It's not equivalent to the 750k visible-geometry budget or to performance on Quest.

### Measured release sample

| View or metric | Triangles |
| --- | ---: |
| S1 seated / S25 down across the bow, peak among 11 fixed production views | 257,055 |
| S18 toward the sun | 252,403 |
| S27 oblique side of the arch | 173,959 |
| S30 ledge at the arch | 139,279 |
| S3 midway | 124,685 |
| S31 grass by the Keeper stair | 120,285 |
| S29 lighthouse and S24 dock | 118,385 / 118,225 |
| Geometry room to the 750,000 visible cap at sampled peak | 492,945 |
| Unity Editor's separate submitted triangle counter at S1 (83 draws) | 665,252 |
| Active-scene renderer instances with every authored LOD counted together (113 renderers) | 387,783 |
| Deduplicated assets of that inventory (108 meshes) | 384,091 |

At S1 the visible geometry estimate contains 67,056 rocky surfaces, 37,942 tree/scrub triangles, 23,192 new grass and moss, 35,967 water, 10,700 boat/oars, 18,524 for the lighthouse itself (the cottage sits in the island assets), 33,424 fishing/harbour architecture, and 30,250 other; no particles in the frozen survey view. The live normal-stroke scenario ran through 5 strokes and moved 9.455 m on the unchanged route. No standalone headset performance or FPS was measured.
