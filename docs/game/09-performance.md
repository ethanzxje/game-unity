# Performance budgets (always on)

Budgets are per target; numbers are measured on the reference hardware (skill `quest-standalone`, `performance`),
never estimated. Frame budget = 1000 / REFRESH_HZ ms. Every budget below is a **starting point** to argue from until a
row in "Measurements" replaces it.

## Targets

| Target | Reference hardware | Min hardware | Refresh rate | Frame budget |
|---|---|---|---|---|
| quest | Quest 3 (the user's headset, on USB to the Mac) | Quest 3S | 72 Hz (90 Hz only if measurements leave ≥ 20 % headroom) | 13.9 ms |

Quest 3 per-eye resolution 2064×2208, Quest 3S 1832×1920 (Meta "unity-perf", via kit notes — see references).
Rendering: URP, single-pass instanced / multiview, Forward, MSAA 2x, Opaque and Depth Texture off, HDR off, no SSAO,
no full-screen post (Unity untethered-XR list, via kit notes). Fixed foveated rendering level set after measuring.
CPU/GPU levels locked while profiling so runs compare.

## GPU budget per element (Quest 3, 72 Hz)

Target app GPU time ≤ 12.5 ms (≈ 10 % headroom under 13.9 ms). Environment (sky + clouds + water + fog + shadows)
≤ 35 % of the frame (kit starting point) → ≤ 4.9 ms.

| Element | GPU ms | Notes |
|---|---|---|
| Water surface (incl. currents, shallows tint) | 2.0 | one surface per view, vertex waves + 2 normal maps; transparency only where measured affordable (open question) |
| Paddle–water VFX (ripples, drips, wake) | 0.5 | particles / decals, small fill |
| Sky + sun | 0.4 | sky shader, horizon haze band |
| Clouds | 0.4 | 2D noise layer in the sky shader (no volumetrics on Quest) |
| Fog / mist | 0.6 | height fog in our shaders + a few soft mist cards |
| Shadows (sun) | 1.5 | one directional light, 1 cascade, short distance (~25 m) |
| Opaque world (cliffs, props, boat, paddle, hands) | 4.5 | LODs, static batching, baked lighting |
| Other transparent (plants, lanterns glow) | 0.8 | |
| UI | 0.3 | only when a panel is open |
| Headroom | 1.5 | spikes, thermals |
| **Total** | **12.5** | |

## Budgets

| Item | quest | Measured by |
|---|---|---|
| App GPU time | ≤ 12.5 ms | OVR Metrics Tool / Meta Quest Developer Hub |
| Main thread CPU | ≤ 8 ms | Unity Profiler (development build) |
| Physics step (boat hull + paddle + ≤ 10 floating props), fixedDeltaTime 1/72 s | ≤ 1.0 ms per step | ProfilerMarker `Boat.Hull`, `Paddle.Blade` |
| Draw calls per frame (multiview) | ≤ 250 | Frame Debugger (Meta example range for busy scenes: 200–300) |
| Triangles in view | ≤ 1.0 M | Meta example range 1.3–1.8 M; we keep headroom for water and foliage |
| GC allocation per frame in gameplay | 0 B | Profiler |
| Texture memory | ≤ 600 MB | Memory Profiler; starting point |
| Load time to first interactive frame | ≤ 10 s | stopwatch in the scenario |
| Build size (APK) | ≤ 1 GB | build report; starting point |
| Missed frames on the 60 s rowing route | 0 | OVR Metrics Tool |

## Measurements

| Date | Build | Target | Scene / view | GPU ms | CPU ms | Missed frames | Evidence |
|---|---|---|---|---|---|---|---|
