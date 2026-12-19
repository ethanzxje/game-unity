# Performance budgets (always on)

Budgets are per target; numbers are measured on the reference hardware (skill `quest-standalone`, `performance`),
never estimated. Frame budget = 1000 / REFRESH_HZ ms. Every budget below is a **starting point** to argue from until a
row in "Measurements" replaces it.

## Targets

| Target | Reference hardware | Min hardware | Refresh rate | Frame budget |
|---|---|---|---|---|
| quest | Quest 3 (the user's headset, wireless ADB, unplugged) | Quest 3S | 72 Hz (90 Hz only if measured headroom ≥ 20 %, definition in Quality tiers) | 13.9 ms |

Quest 3 per-eye resolution 2064×2208, Quest 3S 1832×1920 (Meta "unity-perf", via kit notes — see references).
Rendering uses URP Forward, single-pass instanced / multiview, MSAA 4x, Opaque and Depth Texture off, HDR off, no SSAO,
no full-screen post (Unity untethered-XR list, via kit notes). Fixed foveated rendering level set after measuring.
CPU/GPU levels locked while profiling so runs compare.

## Sea1 Showcase · Quest 3 at 72 Hz

This is the rendering target for the entire playable exterior. It supersedes the old environmental percentage,
future chapter reserves and shipping estimates below for Sea1. Keep the existing settings menu and saves.
A frame lasts 13.8889 ms. **12.50 ms maximum app GPU** leaves 1.3889 ms (10%) outside the allocation.
The first 11.20 ms is planned work. Keep 1.30 ms inside the cap for overlap, head turns and variability.

| Work in both eyes | Target GPU ms | Includes |
|---|---:|---|
| Lighting | 1.60 | Shadow pass, indirect, probes, fog and fixed grade |
| Water | 2.60 | Displacement, shoaling, foam, bed, caustics, reflections and glint |
| Rock and island | 1.65 | Terrain, cliffs, shore, detail materials and distant silhouettes |
| Vegetation | 1.40 | 724 grass instances, 25 m cutoff, batches of 128. Shrub and flower cells, pine LODs, alpha-to-coverage and vertex wind included |
| Models | 2.15 | House, tower, harbours, boat, oars and props |
| Sky | 0.65 | Background, sun and cloud layers |
| Other moving draws | 0.75 | Wildlife, hands and existing VFX |
| UI and comfort | 0.40 | Existing overlays and comfort cues |
| In-budget contingency | 1.30 | Keep unused at steady state |
| **Total** | **12.50** | No reserve for future chapters |

Measure the total first. Compare one change at a time at fixed levels and pose with matched warm runs. Use GPU
pass counters or controlled pass toggles for attribution. Do not sum overlapping estimates as measurements.
An overrun blocks promotion. Optimise the offending pass and recheck every view. Protect light, then water,
stone, planting and finally model detail. Remove expendable model trim first if a cross-pass cut is needed.
Simulator work may be staged offline. Each unmeasured milestone remains **PENDING [Quest]**.

Sea1 rock contact uses one 1024² R8 map (1 MiB on GPU and a readable copy for CPU queries).
The new bilinear read is in the vertex shaders. At 17,929 surface vertices, 903 on sand and 64
ripple quads the stereo estimate is 38,176 reads before cache reuse or vertex reprocessing.
At an assumed 500 million filtered reads/s this is about 0.076 ms for sampling. The foam edge
reuses the existing shore distance. Check the complete change against **+0.10 ms** with a matched
Quest GPU capture, including arithmetic, memory traffic and any vertex reprocessing. **PENDING [Quest]**.

Use the Mobile Forward path, Vulkan multiview, no extra opaque/depth copy or full-frame grade. The 17 December
playtest build uses pipeline scale 1.0 and 4× MSAA. The earlier `fix0` capture used 0.8 and 2×.
The shared Mobile asset supplies MSAA. The Quest rig requests Normal eye buffer sharpening from the compositor. The player sets eye scale to 1.0 by default or 0.8 on manual Low.
On Quest, SettingsService sets fixed foveation to Medium for Auto/Medium, High for Low and Low for High.
It reapplies the tier when the XR session resumes. Tracking and the centre resolution stay unchanged.
Apply quality changes behind a 0.2 s fade each way. Reuse the existing eye buffers when the scale stays the same.
The boat, sailboat, house and matchbox use one LOD group per independently controlled part. Each renderer has a single owner.
GPU cost is **PENDING [Quest]**. Measure 2× and 4× at the same eye scale and fixed FFR, then compare scales
at the same MSAA level to isolate each cost. Check actual XR allocation, sample count, backend and
fixed FFR on the device. No eye tracking. Keep 0 B/frame managed allocations, the 8 ms main-thread target and
the comfort rules. Treat draw, geometry, texture and APK figures below as diagnostic guides for this level.
Record packed texture payload, resident texture memory and final APK bytes separately.

**Device protocol** · Connect wireless ADB, verify the serial and unplug power before profiling. Verify an
unplugged battery state. Record OS, build, refresh rate, thermal state, CPU/GPU levels and frequencies.
Warm the player, run each [fixed view](../captures/sea1-showcase/README.md) for 60 s with live water,
then a rapid head-turn sweep, a 60 s rowing route and a 15 min soak. Never animate the player rig for a test.
Keep captures and readbacks outside timing windows. Export OVR Metrics device CSV, align a Perfetto or
Unity Profiler trace for CPU timings and frame spikes. Convert microseconds to ms. Report p95 and maximum,
check every frame for misses or hitches and keep the raw traces. Require 72 Hz, zero misses and ≤12.5 ms
app GPU in **every** view including warm repeats. See [measurement sources](12-references.md).

**Upgrade gate** · After all six passes, require at least 20% measured headroom at the worst view (GPU
≤11.11 ms at 72 Hz), stable CPU and zero misses. Validate the new baseline first. Then try 1.1, 1.2 and 1.3 render scale
in separate builds, then ease fixed FFR one level at a time if active. Recheck the full route and headroom
after each change. Require ≥20% again before taking the next step and ≥10% to keep a step. Revert any failing step. Evaluate 90 Hz separately only with evidence for its 11.11 ms
frame, including margin. SpaceWarp requires measured evidence and the user's approval.

## Earlier GPU budget per element (Quest 3, 72 Hz)

Target app GPU time ≤ 12.5 ms (≈ 10 % headroom under 13.9 ms). Environment (sky + clouds + water + fog + shadows)
≤ 35 % of the frame (kit starting point) → ≤ 4.9 ms.

| Element | GPU ms | Notes |
|---|---|---|
| Water surface (incl. currents, shallows tint) | 2.0 | one premultiplied-alpha surface per view, vertex waves; fragment fetches: still water 13 (lagoon data, macro, 2 ripple cascades × 2 layers (anti-repetition, 2026-12-12) × 2 frames, world cubemap × 3 taps), current lanes 25 (+ second flow phase 8, foam 4); Low: 1 reflection tap (11 / 23). Textures: ripple arrays 6.3 MB + world cubemap 0.5 MB (ASTC 4×4). Unmeasured on Quest: [Quest] pass before the tier numbers are trusted |
| Paddle–water VFX (ripples, drips, wake) | 0.5 | ≤ 64 live ripple decals, ≤ 200 particles |
| Sky + sun | 0.4 | sky shader, horizon haze band |
| Clouds | 0.4 | 2D noise layer in the sky shader (no volumetrics on Quest) |
| Fog / mist | 0.6 | height fog in our shaders + a few soft mist cards |
| Shadows (sun) | 1.5 | one directional light, 1 cascade, short distance (~25 m) |
| Opaque world (cliffs, props, boat, paddle, hands) | 4.5 | LODs, static batching, baked lighting |
| Other transparent (plants, lanterns glow) | 0.8 | |
| UI | 0.3 | only when a panel is open |
| Comfort vignette (when enabled) | 0.2 | eye-locked mesh ring, not post |
| Headroom inside the budget | 1.3 | spikes; the 1.4 ms between 12.5 and 13.9 ms is compositor / thermal margin, never planned |
| **Total** | **12.5** | |

## Quality tiers

These historical Low, Medium and High recipes apply outside Sea1 Showcase. The opaque water fallback and
grouped upgrades below do not apply to Sea1. Preserve transmitted shallows and use the single-step gate above.

Three tiers, chosen per machine (graphics options are per device, not per player profile); the tier is stored in the
settings file (`08-architecture.md`, Save data). The setting is **Auto / Low / Medium / High**; the default is **Auto**
(not chosen), resolved once at first load by the pure function `QualityTierDefaults.ForDevice(headsetModel)`:
Quest 3 → Medium, Quest 3S → Medium, unknown → Medium. Quest 3S has the same Snapdragon XR2 Gen 2 SoC as Quest 3
with 1832×1920 instead of 2064×2208 per eye (≈ 23 % fewer pixels; sources in `12-references.md`), so it needs no lower
default. **High is hidden on Quest 3S and capped to Medium** if found in a settings file. Low is a manual option and the
fallback if a measurement shows Medium misses the budget. All numbers are **starting points**; a row in "Measurements"
per tier replaces them. The tier changes only the rows below; design, physics and comfort values never change by tier.

**Headroom** (one definition, used everywhere): (13.9 − measured app GPU ms) / 13.9 at 72 Hz. Threshold: **≥ 20 %**
(measured app GPU ≤ 11.1 ms) for anything above the Medium baseline: tier High, render scale above 1.0, 90 Hz.

| Setting | Low | Medium (default) | High (Quest 3 only) |
|---|---|---|---|
| Render scale | 0.8 | 1.0 | 1.0 (1.2 only with headroom ≥ 20 %) |
| Fixed foveated rendering | High | Medium | Low |
| MSAA | 4x | 4x | 4x |
| Shadow distance · cascades | 15 m · 1 | 25 m · 1 | 40 m · 2 |
| Water ripples · reflection taps | 2 spectrum cascades · 1 tap (`_WATER_REFL_STRETCH` off) | 2 cascades · 3 taps | 2 cascades · 3 taps |
| Water surface | opaque fallback (painted bed in shallows) | alpha-blended with baked depth tint if the spike keeps water ≤ 2.0 ms, else the opaque fallback (below) | alpha-blended, depth tint + sparkle |
| Foam / flow (minimum current cue in every tier) | shore mask foam + flow-map scrolled normals + foam streaks, flow map and streak texture at half resolution | shore foam + flow-map normals + foam streaks + drifting leaves/petals | same as Medium at full resolution, denser streaks |
| Fog / mist cards | height fog only, 0 mist cards | height fog + ≤ 6 mist cards | height fog + ≤ 12 mist cards |
| LOD bias | 0.7 (switch earlier) | 1.0 | 1.5 |
| Ripple decals · particles (max live) | 24 · 80 | 64 · 200 | 96 · 300 |
| Water mesh: vertex spacing within 10 m · triangles | 0.22 m · ≤ 25 k | 0.15 m · ≤ 40 k | 0.15 m · ≤ 40 k |

Mesh check: a 10 m radius at 0.15 m spacing is ≈ 28 k triangles (+ coarser rings ≤ 12 k = 40 k); at 0.22 m ≈ 13 k
(+ rings ≤ 12 k = 25 k).

GPU budget per element and tier (**Medium = the per-element table above**; every column sums to 12.5 ms, the frame
stays 13.9 ms). Environment = sky + clouds + water + fog + shadows; the 35 % rule is measured against 13.9 ms (4.9 ms).

| Element (GPU ms) | Low | Medium | High |
|---|---|---|---|
| Water surface | 1.2 | 2.0 | 2.5 |
| Paddle–water VFX | 0.3 | 0.5 | 0.7 |
| Sky + sun | 0.4 | 0.4 | 0.4 |
| Clouds | 0.3 | 0.4 | 0.4 |
| Fog / mist | 0.3 | 0.6 | 0.8 |
| Shadows (sun) | 1.0 | 1.5 | 1.9 |
| **Environment subtotal (share of 13.9 ms)** | **3.2 (23 %)** | **4.9 (35 %)** | **6.0 (43 %)** |
| Opaque world | 4.5 | 4.5 | 4.3 |
| Other transparent | 0.6 | 0.8 | 0.7 |
| UI | 0.3 | 0.3 | 0.3 |
| Comfort vignette | 0.2 | 0.2 | 0.2 |
| Headroom inside the budget | 3.4 | 1.3 | 0.3 |
| **Total** | **12.5** | **12.5** | **12.5** |

High exceeds the 35 % environment rule on purpose (43 % = 6.0 ms) and only if the **measured** headroom is ≥ 20 %;
otherwise High is not offered. Low's larger headroom is a margin for thermals, not spare budget.

Rules:
- A tier ships only when its 60 s rowing route has 0 missed frames and the 15 min thermal soak holds ≥ 71 fps.
  Medium and Low are checked on a Quest 3 (render scale 0.8 for Low); Medium on a Quest 3S is a [User] item if the user
  has no 3S, then marked "3S not measured".
- **Transparency fallback:** if the water spike (`11-open-questions.md`) measures water > 2.0 ms at Medium, Medium uses
  the Low water surface (opaque, painted bed), its water row becomes ≤ 1.2 ms and the freed budget goes to headroom.
  The spike closes (question answered, decision logged) **before** the roadmap item "Graphics quality tiers".
- **Current readability:** capture view V3 (`04-art-direction.md`) once per tier; the current is readable ≥ 10 m before
  the 5 m edge ramp starts (`07-comfort.md`). Low and Medium and High all keep flow-map normals and foam streaks;
  leaves/petals are Medium and High only.
- **Ripple decal spawn budget:** ≤ 2 decals per blade entry + 1 per 0.5 s of pull + 1 per floating prop, each fading
  in 1.5 s. Sustained 60 strokes/min = 1 stroke/s with ≈ 1 s of pull: 2 + 2 = 4 decals/s, so live decals =
  4 × 1.5 s = 6 (single-blade paddle), + ≤ 10 floating props touching the water = ≤ 16 live. A burst of 3 strokes/s =
  12 + 10 = 22 live. Both stay under every cap (Low 24, Medium 64, High 96); Low drops the oldest decal first.
- Verified on a Quest 3 at a given render scale, Low and Medium render more pixels than a Quest 3S at the same scale
  (4.56 M vs 3.52 M per eye before scale), so that measurement is a conservative stand-in until a 3S is measured.
- Low must leave the game fully readable (puzzle objects visible at 2–20 m).
- A tier switch applies behind the 0.2 / 0.2 s fade (`07-comfort.md`), never as a visible pop.

## Budgets

| Item | quest | Measured by |
|---|---|---|
| App GPU time | ≤ 12.5 ms | OVR Metrics Tool / Meta Quest Developer Hub |
| Main thread CPU | ≤ 8 ms | Unity Profiler (development build) |
| Physics (boat hull + paddle + ≤ 10 floating props) | ≤ 1.0 ms per frame (steps per frame × step cost; 1/72 s or 1/144 s, `08-architecture.md`) | ProfilerMarker `Boat.Hull`, `Paddle.Blade` |
| Draw calls per frame (multiview) | ≤ 250 | Frame Debugger (Meta example range for busy scenes: 200–300) |
| Triangles in view | ≤ 1.0 M hard cap; Chapter 1 level ≤ 750 k (user 2026-12-15: one level only, spend on realism) | Meta example range 1.3–1.8 M; we keep headroom for water and foliage |
| GC allocation per frame in gameplay | 0 B | Profiler |
| Texture memory | ≤ 600 MB | Memory Profiler; starting point |
| Load time to first interactive frame | ≤ 10 s | stopwatch in the scenario |
| Build size (APK) | ≤ 1 GB | build report; starting point |
| Missed frames on the 60 s rowing route | 0 | OVR Metrics Tool |
| Thermal soak: 15 min on the route | ≥ 71 fps average, no step down in CPU/GPU level | OVR Metrics Tool |
| Water mesh | ≤ 40 k triangles (Low ≤ 25 k, Quality tiers) | Frame Debugger |

- **Audio latency:** DSP buffer 256 samples (5.3 ms at 48 kHz, set by `PaddleFeedbackBuilder`) for the 28 ms paddle
  feedback budget. [Quest] check on the first RowingPool run: 60 s of hard paddling with no crackle or dropouts; if
  it crackles, 512 (10.7 ms) and re-measure the entry latency.

## Local resource accounting

At the lighting checkpoint Unity on Android imported 129 main texture assets under the combined Sea1 and
Persistent dependency paths. Their estimated footprint was 139,894,624 bytes (133.4 MiB) including complete
mip chains where present, compressed block rounding, array layers and cube faces. This counts referenced
assets including dormant dependencies and excludes embedded font atlases, runtime targets, platform overhead
and transient allocations. The Editor process reported 253,273,385 bytes of current texture memory. The two
4096 px stone maps are scheduled for reduction. Actual Quest residency and APK acceptance are pending.

## Measurements

**2026-12-19 · Quest 3, 72 Hz · scripted diagnostic.** Android Release, Vulkan, 1680 × 1760 per eye,
4× MSAA configured, Auto, USB power, automatic clocks. Replayed the same rowing and lamp puzzle route
with the headset on a table. Compare one-second VrApi App samples wholly within each phase, ending
at least 3 seconds after resume, with SF=1 and Prd>0. The headset slept about every 15 seconds.

| Phase | Before mean / max ms (FFR off) | After mean / max ms (FFR Medium) | After samples | FPS | Stale / Tear |
|---|---:|---:|---:|---:|---:|
| Idle boat | 10.39 / 10.49 | 9.18 / 9.24 | 12 | 71–73 | 0 / 0 |
| Normal strokes | 9.75 / 10.27 | 8.42 / 9.17 | 29 | 71–73 | 0 / 1 |
| Hard strokes | 8.97 / 9.71 | 7.99 / 8.35 | 15 | 72–73 | 0 / 3 |
| LampRoom before solving | 10.21 / 10.39 | 8.63 / 8.69 | 20 | 72–73 | 0 / 1 |
| LampRoom lit | 11.99 / 12.85 | 9.57 / 9.78 | 53 | 72–73 | 0 / 1 |

126/129 samples reached 72 FPS. The three 71 FPS samples ended 3.2–3.4 seconds after resume.
Outside those windows, the docking load still reported nine stale frames. The light-on event went
from nine stale frames to zero in this run. Local logs under `Builds/android/quest-72hz-20261219-1005`
and `Builds/android/quest-perf-20261219-0919`. The per-frame GPU counter returned no data.
Unplugged continuous play, head turns, per-frame tracing and fixed-view acceptance remain pending.

**Repeat after removing the scenic red sailboat (2026-12-19).** Same protocol. 127/131 one-second
gameplay samples reached 72 FPS. Four reported 71 FPS within 4.3 seconds of resume. Zero stale frames
and one Tear in these samples. Eight stale frames during docking, zero at light-on. With the beacon on,
55 samples averaged 9.50 ms App, maximum 9.57 ms. One of 5,405 Unity frame intervals in uninterrupted
five-second windows exceeded 20.83 ms (23.76 ms). Local evidence in the `no-red-boat` subdirectory
of the optimized run. The small difference between runs does not isolate the sailboat's GPU cost.

## Sea1 measurement plan

**Sea1 Showcase · PENDING [Quest]**. A dash means no sample. No Quest 3 was connected for baseline capture.
Preserve a new table per measured build with links to the CSV and trace. CPU and GPU entries are p95 / max.
FFR is the observed fixed level. Scale includes the pipeline and XR multipliers and the eye size.

| Scene / view | Build / run | GPU ms | CPU ms | Missed frames | CPU / GPU level | FFR | Render scale | MSAA | Charging cable | Evidence |
|---|---|---:|---:|---:|---|---|---|---|---|---|
| Sea1 / S1_Start | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S2_Jetty | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S3_Midway | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S4_Rocks | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S6_Back | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S7_PovDown | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S12_DockShelfDown | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S13_HorizonLow | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S32_Seated | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
| Sea1 / S33_Island | baseline | — | — | — | — | — | — | — | — | PENDING [Quest] |
