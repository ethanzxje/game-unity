# Sea1 natural water and paddle contact — 2026-12-16

## Same-view comparisons

| View | Sunny Swash at wave t = 12 s | Natural Water at the same pose and t |
|---|---|---|
| Seated start: transition toward open water | [Before](../sea1-swell/release/S1_Start.xr.png) | [After](final/S1_Start.xr.png) |
| Sandy pocket: shallows and glare | [Before](../sea1-swell/crest-release/S16_SunlitPocket.xr.png) | [After](final/S16_SunlitPocket.xr.png) |
| Low oblique run-up: foam and wet/dry line | [Before](../sea1-swell/crest-release/S17_CrestAndRunup.xr.png) | [After](final/S17_CrestAndRunup.xr.png) |
| Shell/stone visible below the dock | [Before](../sea1-swell/crest-release/S12_DockShelfDown.xr.png) | [After](final/S12_DockShelfDown.xr.png) |

An isolation capture at the same seated start and wave phase disabled the two baked harbour cubemaps in a disposable
runtime material. The dark sheet beside the bow disappeared without changing waves. The final keeps reflections
but limits those local cubes using both measured shore distance and distance from the probe. In a fixed
180 × 42 crop (x 1055–1234, y 426–467), the old/final water RGB means were (74, 94, 113) / (114, 135, 151);
the unchanged sky crop differed by <0.1 level per channel. This is a pixel comparison, not a physical colour target.
The result keeps ordinary water Fresnel (~2% at normal incidence) rather than the previous extra near-camera sheen,
and depth, sediment and clarity change continuously instead of being keyed to the rock/sand material label.

Signed grade and coverage now live in a separate 128² clamped texture and are filtered as a premultiplied pair.
That prevents invalid samples on the edge of the beach from blending rock/texture values into the actual wet height.
Dry-to-wet sand and the contact marks use the same moving height function as the surface. The exposed sand,
jade shallow water, bluer offshore water and localized white run-up remain.

## Timing and rowing verification

- The before/after 300-frame, 60 capture-Hz seated traces are in
  `Builds/sea1-natural-water-2026-12-16/TRACE-{before,after}.tsv`. There were **31 → 0** water-mesh
  jumps greater than 10 cm, with largest displacement per frame **20.93 → 2.11 cm**. The eye/fade-centre mismatch
  went **2.13 cm → 0** to the logging precision. Sea1 uses a continuous centre after the seated rig update and
  a smoother moving envelope outside the unchanged 3.60 m protected zone.
- `Builds/sea1-natural-water-2026-12-16/rowing-final/Sea1-Bien-Tu-Nhien-Cheo-POV.mp4` is the same 13 s
  camera path at normal scripted timing, captured from the actually running XR Simulator Game View.
  It is a 720p silent H.264 clip with **780 distinct frames at 60 fps**, not footage or FPS measurements from a Quest.
  The A/B follows the same camera path and stroke inputs; motion is not phase-locked between recordings as the stills are.
- The new run travelled **13.20 m** at **1.453 m/s** peak, with 7 actual entries per blade, 14 visual impacts,
  63 distance-gated pull curls and 14 lift traces. The stationary-blade and flutter tests prevent repeated effects
  while parked or oscillating at the waterline. No forces, input, route or radio changed.
- Contact is an initially small pressure/spray lobe, then unequal curling trails that move and lose energy, then fine
  drain drops. The former paired concentric rings are not used in Sea1. These remain the existing bounded ripple pool
  and particle systems, same triangle count, and do not add a second scene render, reflection camera or translucency pass.
- 35 targeted EditMode tests plus 3 PlayMode checks passed, including moving CPU/Metal parity (0.024 mm height error),
  authored signed grades above/below still water, the shared short-wave checks, the fixed pool, and real oar feedback
  latency. The final shoreline-probe weight also imported cleanly and ran through the current verified simulator clip.
  No Quest was connected for GPU frame time, stereo or 72 Hz verification.

The separately named Android output belongs in
`Builds/android/sea1-natural-water-2026-12-16/TheSevenLights-Sea1-Natural-Water-2026-12-16.apk`.
It does not replace the Sunny Swash APK.
