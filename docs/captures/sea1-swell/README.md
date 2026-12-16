# Sea1 — actual geometry and moving coast, 2026-12-16

`before` is the previous Sea1 optical-depth build, which still used almost-flat shared lagoon geometry.
`first-pass`, `verified`, and `final`, `release` and `release-motion` are intermediate development captures; they are not release evidence. The
release set is taken at the same saved camera transforms and at 12 seconds, with a separate phase-sampled clip.

| View | Before | Current | What to compare |
|---|---|---|---|
| S12, close down on the dock shelf | [Old optics](before/S12_DockShelfDown.xr.png) | [CoastalDay](crest-release/S12_DockShelfDown.xr.png) | Real graded pale sand, clear shallow bottom, and distinct surface |
| S14, camera 34 cm above the open sea | [Old optics](before/S14_SwellSkim.xr.png) | [CoastalDay](release/S14_SwellSkim.xr.png) | A raised swell occludes distant water and the silhouette across the route |
| S15, same light/phase and shore camera | [Swell off](crest-motion/S15_QuayWaveGauge-flat.xr.png) | [Swell on](crest-motion/S15_QuayWaveGauge-shaped.xr.png) | Watch how much of the fixed brown braces is physically exposed |
| S16, sunlit cove | [Sunlit cove](crest-release/S16_SunlitPocket.xr.png) | [Cove motion clip](crest-motion/sea1-sunlit-shore-steps.mp4) | Pale sand, jade shallows, offshore blue and rafts of wash moving back and forth |

[Rising crest at 9.875 s](crest-motion/runup-002.png) and [retreat at 10.375 s](crest-motion/runup-006.png) show the same camera: the jade wave obscures the rock-water junction and white water spreads near the sand, then the grade re-emerges. The fixed crop around the waterline contains 3,915 near-white pixels at the first phase, falling to 1,319 in the second. This is a visual comparison, not a world-space area measurement.

The [phase log](crest-motion/frames.tsv) tracks a fixed XR Simulator camera at 9.75 to 14.375 seconds
with the same world and lighting every time. The 38 frames are encoded at 8 fps (4.75 s) to show the actual
time sequence; this is a deterministic in-engine capture, not real-time headset footage. A pair of same-light
frames isolates swell geometry and matching slopes from any colour changes. The original geometry-art references,
performance trade-offs and limits are in [the research note](../../agent/sea1-swell-shore-research.md).

EditMode: 3 Sea1 swell tests, 8 Sea1 world tests, 18 time-of-day tests and 6 shared wave-parity tests. The automated
cove reaches 0.557 m peak-to-trough. In the 3.60 m guarded zone, 240 samples returned exactly zero extra height,
slope and vertical velocity. Over 324 shader/CPU probes the maximum mismatch is 0.024 mm in height;
the fixed-cove signed grade matches both exposed and submerged mesh surfaces, and rising velocity matches within 0.00007 m/s.
The Sea1 viewpoint water mesh has 35,967 triangles, only 830 more than the previous 35,137. The [geometry estimate](crest-release/mesh-budget.tsv)
counts once per selected renderer in either eye at predicted LOD, not per-eye/per-pass submissions or true
occlusion. Do not infer performance, full-scene maximum, or stereo comfort from these estimates.

Next: measure Quest GPU frame time/stale frames at 72 Hz and check both-eye waterline, reflection, wake and paddling.
Coves are a mounted shoreline approximation, not a full breaking/keyed shallow-water fluid system. No headset
installation or frame-rate claim.
