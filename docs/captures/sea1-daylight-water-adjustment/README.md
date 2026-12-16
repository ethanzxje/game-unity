# Sea1 production: water-column lift and directional dawn fill

Separate from the optional vegetation feasibility scene. No prototypes are added to the production map or build settings. The existing reflection-free transmitted shader stays active: no reflected sky/harbour image or solar glitter trail. TransmissionLift = 1 increases water-column scatter by 7% at shallow depths to 15% offshore, not the surveyed seabed return or a global exposure; only positive broad slope/crest lighting and additive rim are attenuated, retaining wave geometry, dark troughs, foam and paddle wakes.

Frozen same-camera testing compared two lighting-only candidates without changing the gold/blue sky or sun vector (12.5° elevation and 22.5° azimuth). Selected L2 increases three-tone environmental fill in shadow, uses a slightly gentler key and keeps more separation between distant islands (65–375 m). No additional light, SSAO/post effect or LampRoom change.

Primary references: [Unity outdoor lighting](https://docs.unity3d.com/es/current/Manual/BestPracticeMakingBelievableVisuals6.html), [three-tone ambient](https://docs.unity3d.com/ja/6000.0/ScriptReference/Rendering.AmbientMode.Trilight.html), and [untethered XR graphics](https://docs.unity.com/en-us/engine/6000.0/manual/xr/graphics/untethered-device-optimization).

Fixed actual XR screen crops in Builds/sea1-daylight-water-adjustment-2026-12-16/candidates: L0 = old lighting, L1/L2 = candidates, W0 = old water, W1 = brighter transmitted water.

| Screen-domain Y′ 0–255 | Prior | Water only | Light only | Both |
| --- | ---: | ---: | ---: | ---: |
| S25 sea median | 79.9 | 82.4 | 85.6 | 88.3 |
| S1 darker sea median | 51.3 | 55.0 | 55.4 | 59.7 |
| S25 bow wall in shadow median | 50.8 | 50.8 | 59.8 | 59.8 |
| S1 cliff in shadow median | 67.6 | 67.6 | 78.4 | 78.4 |
| S1 hamlet in shadow median | 36.2 | 36.2 | 43.7 | 43.7 |
| S29 bright ivory p95 | 240.2 | 240.2 | 236.8 | 236.8 |

Water-only S1 median lifts 51.3→55.0 while its p95 goes 66.1→65.8. This separates slightly brighter body color from the reduction in conspicuous top-end luminance. Figures are display values, not physical reflectance or Quest FPS.
