# Sea1: transmitted water and continuous maritime meadows

## Visual direction

- In the **Sea1 scene material only**, the production water shader compiles out the reflected sky/harbour image, blend from reflected radiance, and direct angular solar-glitter lobe. Material slots for their cubes are empty. That is an art decision, not a claim that real water has no interface reflection.
- The visible sea is now made from depth-dependent body color, actual seabed return/refraction, short moving diffuse crests, occluded backs, varied capillary disturbance, aerial depth and the physical foam/contact. Do not bring back a continuous coloured trail. All wave displacement, CPU sample, signed beach, oar/wake/foam tracing and collisions still use the same shared parameters and scripts; other WaterSurface materials are not part of the change.
- On both islands, connected slope-fit turf segments replace isolated green flags. The closest turf has original linear blade/soil data from `Art/blender/ch1_meadow_sward.py` (one 512² mipmapped texture, ASTC6×6 on Android), plus short modeled fringe on actual boundaries. Outer roots blend from soil to living swath with packed vertex alpha, but all turf and foliage remain opaque (no dither/transparency grid). Each turf LOD switches with the exact rock mesh it was fitted against. Paths, stairs, docks, rock faces and the arch aperture are unchanged.
- Wind-pruned trees are original opaque rounded canopy meshes with real bent/tapered branching, overlapping asymmetric needle clumps and two tiers. An independent canopy LOD can switch well before the large rock, avoiding its high-detail geometry from sea range. Do not replace the stripes, hull materials, hidden voice or wildlife controls.

Qualitative references only: [NOAA water colour/absorption](https://oceanservice.noaa.gov/facts/oceanblue.html), [JNCC maritime cliffs and short turf](https://sac.jncc.gov.uk/habitat/H1230/), and [NPS wind-adapted coastal trees](https://www.nps.gov/places/point-reyes-cypress-tree-tunnel.htm). No photos/maps were downloaded into this implementation.

## Seated camera: history and what can be measured

Comparison with the first preserved RB2 commit `36e6172`: unchanged start `(-32,0,-32)`/yaw 45°, physical seat offset `(0,.331,-.316)`, rest eye Y `.900m`, hull collider, draft and seated follow equation. XR's user head input still drives the camera. The archived `Sea1_Classic` video drifts gaze with a test-only track, and `S25_UploadLook` is specifically a fixed downward comparison angle (not a new production seat). Those archives do not provide a raw per-eye FOV trace to compare against a physical headset.

Before this change, the no-gaze-override 252-frame live trace gave world eye .9000m, relative seat z −.3160m, no neutral gaze pitch/roll/yaw override, and 95.852° horizontal × 99.010° vertical from the left-eye Simulator projection matrix. Eye remains separate from physical boat pitch/heave. Frame-series evidence is under `Builds/sea1-meadow-transmission-2026-12-16`, not to be confused with Quest measurements.


## Measured release evidence

- Frozen camera/material-swap proof: `release/Sea1/S25_UploadLook.png` vs `S25_UploadLook.prior-optics.png`, with the same production coast, wave time, rig and boat. The former glint patch (x=580–716, y=190–314) was 118.5 → 81.7 at its 95th-percentile displayed luminance; the remaining approach varies with form/depth and motion, not a sun image. Other matched angles `S18_Sun` (sun-facing) and `S24_DockWood` (dock). `S1_Start` is the wide view; `S31_KeeperTurf` shows repaired continuous sod at the steps.
- Exact source-fit repair removed a large square hole in Keeper turf: 300/300 samples of the former gap showed coverage 12–67 mm above the original rock in Blender, then visually verified in Unity. Keeper final model 43,108 / 11,359 triangles; arch 40,819 / 9,161 (separate high/far). The old rock and its collisions did not change.
- New canopy triangle assets: 112,912 / 24,000 arch, 50,496 / 7,848 keeper (Blender), spread across 60 and 12 original rooted sites. Close trees shade with a separate cheap canopy footprint, not the full near geometry twice.

| Measured in the same fixed view survey | Prior stripes | New |
| --- | ---: | ---: |
| Peak estimated visible candidates (stereo union + one LOD, no pixel occlusion) | 257,055 | 289,602 (S27) |
| Peak draw calls / batches in Editor | 83 / 83 | 83 / 83 |
| S1 seated estimated visible candidates | 257,055 | 232,209 |
| S1 seated Editor triangles submitted, includes passes | 665,252 | 596,882 |
| Highest Editor submitted triangle counter anywhere in survey (separate metric) | 665,252 | 691,312 |
| All enabled Sea1 renderer instances, including multiple LOD tiers | 387,783 | 603,246 |

At the 289,602 peak there are 59,056 rock, 112,912 trees/scrub, 40,819 turf, 35,967 water, 28,616 architecture and 12,232 other triangles in the estimator. **38.6%** of the 750,000 visible budget, **460,398** remaining. Geometry numbers are estimates from 11 repeated Meta XR Simulator views, not a physical Quest timing, frustum/occlusion or 72 Hz claim.

## Motion and seated confirmation

The two `final/Sea1-{Truoc,Sau}-Goc-Cheo-Mac-Dinh.mp4` files are shot with **no gaze or rig position override** on the actual Simulator player; each is 8.4 seconds, 252 distinct decoded H.264 frames at 720p/30fps. Both dates used the same normal-stroke script on real boat/oar control. The comparison has a zero paired difference at recorded precision for eye height .9000m, fore-aft seat −.3160m, neutral yaw/pitch/roll, and Simulator left-eye projection 95.852°×99.010°. Mean bow viewport X is .6285 in both, with no changed camera/seat mechanics. `release-live/Camera-Compare.txt` records the matched samples and reveals the normal slight physical swell/phase variation.

`final/Sea1-Bien-Khong-Guong-Va-Tham-Co.mp4` is 440 distinct frames (14.67 s). Its first 8.4 s are that exact neutral recording, followed by a test side glance and separately staged view of the unchanged dock. Live release advanced 7.440m over four strokes. For dock footage the starting distance only was staged by moving the hull and both connected oars together 9.6m from the old dock; actual rowing advanced 3.056m during the accompanying view. Complete docking is independently exercised in the real PlayMode regression. All footage is Simulator, not headset footage or real-device FPS.
