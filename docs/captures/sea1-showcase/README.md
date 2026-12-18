# Sea1 Showcase

The [art direction](../../game/04-art-direction.md) and [device budget](../../game/09-performance.md) govern this pass.
**PENDING [Quest]** · Simulator images establish composition and stereo evidence. A moving headset is required for
temporal aliasing, frame pacing, comfort and acceptance. The repository keeps PNGs local under the captures tree.

See the [playtest comparison](../playtest-fixes/README.md#showcase-comparison) for all ten views before and after the December fixes.
The [radio and coast review](../playtest-fixes/README.md#radio-and-coast-review) covers the final
[Sea1 counters](keeperFinal/frames.tsv), the gallery sightline and both stereo views of the new materials.

## Original direction studies

| A · Painterly forms, selected | B · More naturalistic surface study |
|---|---|
| ![Morning on the keeper's coast, painted study](mood/paint.png) | ![Same coast, alternate study](mood/coast.png) |

The selected treatment keeps plausible sunlight, baked bounce and optically clear, reflective water.
These are offline Blender concepts, separate from the Unity renders below.

## Locked views

Eye centre in Unity metres (x, y, z) and pitch, yaw, roll in degrees. Both eye images come from one resolved
XR texture array. The Mobile pipeline used 2× MSAA at 0.8 scale through `fix0` (1344×1408 per eye).
From `fix1` it uses 4× at 1.0 (1680×1760). The resolved Simulator slices report one sample each.

| Pose | Eye centre | Angles | Inspect | Before | After |
|---|---|---|---|---|---|
| S1_Start | (-32.0000, 0.9000, -32.0000) | (0.000, 45.000, 0.000) | Bow, tower, working harbour and first sightline | [L](before/S1_Start.left.png) · [R](before/S1_Start.right.png) | [L](craft7/S1_Start.left.png) · [R](craft7/S1_Start.right.png) |
| S2_Jetty | (30.0000, 0.9000, 30.0000) | (0.000, 45.000, 0.000) | Arrival bell and piling contact | [L](before/S2_Jetty.left.png) · [R](before/S2_Jetty.right.png) | [L](craft7/S2_Jetty.left.png) · [R](craft7/S2_Jetty.right.png) |
| S3_Midway | (-0.1802, 0.9000, -0.1802) | (0.000, 45.000, 0.000) | Reef against the crossing | [L](before/S3_Midway.left.png) · [R](before/S3_Midway.right.png) | [L](craft7/S3_Midway.left.png) · [R](craft7/S3_Midway.right.png) |
| S4_Rocks | (3.3553, 0.9000, 31.6396) | (0.000, 315.000, 0.000) | Ledges and tidal line | [L](before/S4_Rocks.left.png) · [R](before/S4_Rocks.right.png) | [L](craft7/S4_Rocks.left.png) · [R](craft7/S4_Rocks.right.png) |
| S6_Back | (-32.0000, 0.9000, -32.0000) | (0.000, 225.000, 0.000) | Home, cliff and return landing | [L](before/S6_Back.left.png) · [R](before/S6_Back.right.png) | [L](craft7/S6_Back.left.png) · [R](craft7/S6_Back.right.png) |
| S7_PovDown | (-32.2235, 0.9000, -32.2235) | (52.000, 45.000, 0.000) | Hull planks and oar sockets | [L](before/S7_PovDown.left.png) · [R](before/S7_PovDown.right.png) | [L](craft7/S7_PovDown.left.png) · [R](craft7/S7_PovDown.right.png) |
| S12_DockShelfDown | (-39.0004, 0.9400, -35.4648) | (21.717, 236.889, 0.000) | Sand bed, swash and house stilts | [L](before/S12_DockShelfDown.left.png) · [R](before/S12_DockShelfDown.right.png) | [L](craft7/S12_DockShelfDown.left.png) · [R](craft7/S12_DockShelfDown.right.png) |
| S13_HorizonLow | (-1.0287, 0.4600, -3.5743) | (0.000, 337.932, 0.000) | Low grazing horizon and far aliasing | [L](before/S13_HorizonLow.left.png) · [R](before/S13_HorizonLow.right.png) | [L](craft7/S13_HorizonLow.left.png) · [R](craft7/S13_HorizonLow.right.png) |
| S32_Seated | (-32.2235, 0.9000, -32.2235) | (8.000, 22.500, 0.000) | Seat against actual sun glint | [L](before/S32_Seated.left.png) · [R](before/S32_Seated.right.png) | [L](craft7/S32_Seated.left.png) · [R](craft7/S32_Seated.right.png) |
| S33_Island | (-40.1247, 3.4400, -40.1247) | (22.000, 59.000, 0.000) | Standing on upper landing, looking seaward | [L](before/S33_Island.left.png) · [R](before/S33_Island.right.png) | [L](craft7/S33_Island.left.png) · [R](craft7/S33_Island.right.png) |

### Reproduce

From the project root with a clean Editor and Meta XR Simulator active, use
`tools/scenarios/sea1-graphics-budget.sh --showcase <pass>` with a new pass name. It uses the Editor's
existing capture markers, temporarily selects Mobile, freezes the water at 12 s, reads the two eye slices and
restores the quality setting. The default route preserves the Simulator's idle inputs for comparison.
Use `SEA1_REST_HANDS=1 tools/scenarios/sea1-graphics-budget.sh --showcase <pass>` for a repeat
with both hands 31 cm below the eyes, 32.3 cm ahead and 18.2 cm either side. This affects the capture only.
[Initial frame counters](before/frames.tsv) and [estimated geometry](before/geometry.tsv) differ because the latter
counts one mesh per visible renderer across both frusta and predicts LOD. Neither is GPU time.

For hardware comparison, use an isolated profiling build for each marker, with the world registered to the
tracked start pose before the first visible frame. Keep tracking live. S13 is a test eye at 0.46 m above
the sea and S33 is 1.60 m above the 1.84 m upper landing. Never ask the player to crouch to the water, teleport
them between poses, or drive the camera. Restart behind a black loading view for each pose. Use real gameplay
for the separate rowing and turning trials. Keep water and wildlife live throughout the timing run and capture
screenshots separately. Check the actual viewpoint and hardware state against [09](../../game/09-performance.md)
before recording results. Device runs and pose registration remain pending.

## Milestones

| Stage | Local evidence | Quest 3 |
|---|---|---|
| Audit | 10 original Simulator pairs at 12 s, zero console errors. Initial 1009 EditMode tests passed after replacing a slow byte-array assertion with exact sequence equality. | PENDING [Quest] |
| Research and plan | [Versioned sources](../../game/12-references.md), A selected, GI decision logged. Design review found a false positive from placeholder measurement rows. The plan now sits outside the measured section. | PENDING [Quest] |
| Lighting | Mixed sun, 2 lightmaps, 207 probes, 2 baked cubes. VERIFY OK (1011 EditMode) and 5 PlayMode checks including additive activation. VR review addressed stale interpolation, repeated UVs, sky refresh and LOD grading. Every pose matched and console errors were zero. | PENDING [Quest] |
| Water | Plan approved by the user (2026-12-16). `_SEA1_SHOWCASE` on the production water: rough Fresnel over a baked sunless sky and two 128 px harbour cubes, GGX sun path with filtered sparkle, rock-edge foam, shallow caustics, horizon haze from the sky itself. Cubes from `Sea1ShelvesBuilder.RefreshShowcaseWater()` (camera renders on Mobile; the old probe bakes caught the Persistent ScreenFader in one face). VERIFY OK (1017 EditMode, Sea1 parity tests included), zero console errors. Art review PASS on the first capture, code review 0 blocking; both sets of fixes applied, then recaptured. | PENDING [Quest] |
| Stone | One stone family: every rock on `Sea1Slate` (`M_Sea1WetStone`; arch and keeper headland on the warm tint `M_Sea1WarmStone`, replacing the tan `M_RefCoastBedRock`). Occlusion baked into vertex colour by `Sea1RockBuilder.Apply()` (21 renderers, 165,568 vertices, 24 cosine rays within 1.6 m), photo grain filtered by footprint and lowered toward the palette (S12 stipple), wrack and barnacle band at the waterline. Then `Sea1LightingBuilder.Bake()` and `RefreshShowcaseWater()` as separate commands. VERIFY OK (1023 EditMode), zero console errors. Captures in [stone/](stone/). **Art review FAIL** (0 blocking, 6 views regressed): stone reads pale cream and smooth at mid and far range, the islet base is no darker than the tower, no visible wet band or wrack. Code review 0 blocking; its 6 should-fix items applied (builder checks before writes, stable AO keys and stale cleanup, inverse-transpose normals, waterline-only branch, lightmap moon tint, SRP Batcher CBUFFER and tinted bounce in the Meta pass). Two correction rounds followed ([stone2](stone2/), [stone3](#stone3)). | FAIL (art, 3 rounds: stopped), PENDING [Quest] |
| Vegetation (step 1: wind) | `_COAST_WIND` vertex sway on the Sea1 trees (`ReferenceCoast.shader`), weights baked into vertex alpha by `Sea1FoliageBuilder.Apply()` (10 tree renderers, 363,743 vertices; trunk bases still), on the shared water clock with periods 4 / 2.5 / 30 s that divide its 600 s wrap. The keyword lives only on the Sea1 copies `M_Sea1WindLeaves` / `M_Sea1WindBark`; the shared originals used by LampRoom stay still (tested). Stone AO and tree wind now run inside `LightBakeBuilder.BuildAll` before the Sea1 GI bake (BuildAll itself not rerun yet). Code review 0 blocking; its 4 should-fix items applied. The crown shadow does not sway (≤ 0.10 m, accepted). VERIFY OK (1038 EditMode), zero console errors; stills in [foliage-wind/](foliage-wind/) show no displaced trees. Cards with alpha-to-coverage, ground cover and billboards not started. Motion: PENDING [Quest]. | PENDING [Quest] |
| Vegetation (step 2: ground cover) | `MyVrGame/Sea1Tuft`: crossed cards cut with alpha-to-coverage (no blend), tip sway on the shared clock (vertex alpha 0 = no sway), probe SH + sun, no shadow. Project-drawn atlas `T_Sea1Tuft.png` (left: moss-green blades; right: a moss pad that seats each tuft; coverage-preserving mips, ASTC 4×4 on Android). `Sea1GroundCoverBuilder.Apply()` (also in `LightBakeBuilder.BuildAll`) places 690 tufts (5,520 tris, 37 chunks of 8 m culled below 0.12 screen height) by `GroundCoverScatter` (seeded drifts with bare gaps, fuller in the heart of a drift): on the headland turf (≤ 38°) and on flat stone tops (≤ 28°, ≥ 1.4 m) within 18 m of the home jetty and 15 m of the keeper landing; steps and quay stay clear. VERIFY OK (1045 EditMode), zero console errors. **Art review FAIL after 3 rounds, stopped:** [groundcover/](groundcover/) P 6–7 (dark olive); [groundcover2/](groundcover2/) S12 C 7, S6 R 7 / C 7 (pasted on, no seat); [groundcover3/](groundcover3/) S12 P 7 S 7 L 7 X 7, S6 P 7 R 7 X 7 (emerald vs muted moss, no contact darkening, 3–8 px specks at 20–30 m). Palette scores swing between rounds (8 → 7 when made less yellow), so the next step needs the user's eye or a headset look. Open fixes: a 15–25 m fade, tufts ≤ 20 cm on stone shelves, lean away from exposed edges, base AO. No stereo artifact, no regression in other views. | PENDING [Quest] |
| Sky | Project-painted cloud layers replace the Sea1 mask that came from the Stylized Skyboxes HDRI (via RowingGame): `Sea1CloudLayers.cs` (low cumulus belt 2–30° that swells and thins, mid fleece groups, high cirrus along the wind; R = density, G = shading toward the sun, lowest octave ~1.5° so no sparkle) → `Sky_Sea1CloudLayers.png` (2048×1024 lat-long → 1024² cube, ASTC 6×6) by `Sea1SkyBuilder.Apply()` (in `BuildAll`), sky reflection, probes and water cubes re-baked. Preset: sky top toward lavender, sky-lavender #B9A9D3 band opposite the sun, lavender-grey cloud undersides. Sun vector identical in sky, light and reflection (0.00°). VERIFY OK (1054 EditMode), zero console errors. **Art review FAIL after 3 rounds, stopped:** [sky/](sky/) P 6 (cyan zenith, sparse); [sky2/](sky2/) every sky view ≥ 8 except S6 P 7; [sky3/](sky3/) S6 passes but P 7 in S1, S2, S3, S13, S32, S33 (cream-yellow near the sun, not peach) and S33 L 7 (blotchy cloud reflection on dock water), S4 R 7 (small ragged puffs). No stereo artifact, no regression vs [groundcover3/](groundcover3/). Live state = sky3. | PENDING [Quest] |
| Water revision | [surf-final](#surf-final), 10 matched XR pairs. 1058 EditMode, 0 console errors. All 10 reached the local art threshold. | PENDING [Quest] |
| Fractured stone | [strata2](#strata2) · 700 original Blender blocks, embedded ends, route and LOD checks. All ten views meet local art thresholds. 1058 EditMode and 0 errors. | PENDING [Quest] |
| Vegetation (pines, scrub, grass) | [grove11](#grove11) · Blender wind-pruned pines and shrubs (`Art/blender/sea1_coastal_pines.py`, 3 groves, near/far meshes, flag-shaped crowns: 9 limbs biased downwind, flat leeward tiers; keeper pines 1.3× taller, 0.75× crown) on `_COAST_PINE` alpha-to-coverage sprays (ambient floor (.27, .30, .36), sun split .34 + .66, aerial haze to the fog colour from 40 m, at most 40 % by 200 m); ground-cover chunks with baked grass blades, small moss seats, scrub and cadmium flower cards (`Sea1Tuft`, whole-card 14–24 m thinning, `_BaseColor` (.78, .80, .84)). The runtime instanced grass (`Sea1Grass`) drew nothing in XR play (0 changed pixels at S12 with all 36 patches on), so it was removed and the blades are baked into the 40 LOD-culled chunks. Wind reach 6 m to match the 2.3–6.3 m pines. 1059 EditMode, 0 console errors. **Art review PASS (grove11, round 11):** every scorable view ≥ 8 on P/R/S/L, S4 9/9/9/8; no stereo blocker; no regression vs strata2. Earlier rounds: grove–grove6 round leafy crowns, grove7–grove9 shrub tone and grass missing, grove10 S12 L 7 (shade too dark). Live = [grove12](grove12/frames.tsv): code-review fixes (one pivot per tuft in UV2, thinned cards dropped in the vertex stage), same look as grove11 in S6 and S12, 1059 EditMode, 0 console errors. Code review 0 blocking. Open notes: far crowns could fade more at 60–100 m; shrub seats at S12; flowers small at 20–30 m; shimmer of needle cards needs a headset look. | PASS (art), PENDING [Quest] |
| Models (audit only, 2026-12-17) | Not built. Sea1 model renderers outside rock, water, sky and foliage: LightHouse_Quest3 27,202 tris (6 renderers, LOD, URP Lit, one 1024 map, about 17 px/m by bounds area), fishing hamlet 26,208 (MarineWood, LOD), Island 20,692 (LOD, about 11 px/m), RB2_Boat 13,404 (LOD, about 100 px/m), WH_House 9,426 (LOD, about 25 px/m), Jetty_Model 8,052 (LOD, 512 map), PlayerOarArt 4,720 (no LOD, about 255 px/m), KeeperTerrace 4,656 (no LOD, 2048 map), Radio 1,816 (about 2,400 px/m). Texel density is uneven (rough bounds metric, not UV area): the lighthouse and island are the lowest and most visible. Suggested order: lighthouse, house, piers, then boat and oars (visual meshes only; physics untouched). | not started, PENDING [Quest] |
| Models (step 1: wood finish) | [finish5](#finish5) · The parallel stripes on the S33 deck and bollard tops (present since [before](before/frames.tsv)) came from the regular grain in the team's WoodHouse and LightHouse **normal and smoothness maps** under the 12.5° sun: shadow bias, foliage shadows, sun shadows and receive-shadows probes changed nothing; removing the deck normal and gloss maps removed them. `Art/blender/sea1_model_finish.py` writes calmer Sea1-only copies (grain filtered along its axis, 25 % normal grain kept, normals at 45 %, albedo 45 % calmed, broad rain streaks lifted, colour pulled toward the hull's grey-brown), `Sea1ModelFinishBuilder` puts them on `M_Sea1Finish_*` materials (smoothness ≤ 0.45, ASTC 4×4 close-ups / 6×6 masks and walls, 1024) in Sea1 only; prefab and Intro keep the originals (tested). 1061 EditMode, VERIFY OK. **Art review PASS (round 4):** S33 8/8/9/8, S12 8/9/9/8, S6 9/8/9/9, others held; no stereo blocker. Rounds: finish2 S33 R 7 L 7 (flat deck, smears), finish3 P 7 in S33/S12/S6 (orange vs boat). Code review 0 blocking, should-fix applied. Open: lighthouse jetty and hamlet pilings still use the stripier originals; boat floor grain at 0.5 m (pre-existing, S7); per-board tone on the S33 deck. Console: the capture runs log 1 `[Pipeline] … GET /api/commands … headers are sent` error from the unity CLI bridge package, none from the game. | PASS (art), PENDING [Quest] |
| Blender planting | [herbarium2](#herbarium2) · 1,241 plants in all, 724 instanced fans, 26 cells of moss and flowering scrub. New local Blender atlas. VERIFY OK, 1,062 EditMode, 0 console errors. All ten matched pairs passed art review. Wind, distant coverage, shimmer and frame time await the headset. | PENDING [Quest] |
| Models (step 2: joinery) | [craft5](#craft5) · `Art/blender/sea1_joinery.py` (own Blender, art only, no colliders): boat floorboards with drainage seams, a foot stretcher, iron clench plates, locker handhold; oar leather, bronze rings and painted bands; house post boots, pile straps, ledger, stair treads, shutters, porch lamp; pier gantry cap, pile bands, crate bindings and cork floats; closed beveled crates (`jetty_dressing.py`); tower weathervane, window hoods and arched door (`ch1_reference_keeper.py`). Installed by `Sea1ModelFinishBuilder.Apply()` on `M_GiltWood_Joinery` (`MarineWood`, `_WoodCalm` 0.7, no wet band). 17,896 LOD0 triangles near the dock (test cap 20 k). VERIFY OK, 1,063 EditMode, 0 console errors. Art review PASS on round 4: craft2 FAIL (stretched orange/teal boards, S33 overlay ridges), craft3 FAIL (bleached boards: calm mean set in sRGB), craft4 FAIL (pale knee posts). Code review 0 blocking. Open: drainage seams may crawl at 0.5 m, iron reads navy, tower red now stronger (user to confirm). | PASS (art), PENDING [Quest] |
| Joinery and LOD ownership | [craft6](#craft6) · Recessed caulking under the sole, quieter bronze, grey iron and less orange grain. Removed duplicate outer LOD controllers on scene instances and disabled CPU access to the imported fittings. Home dressing wood and rope now receive indirect light. Stone planting starts at 1.4 m and meadow planting at 0.9 m. VERIFY OK, 1,065 EditMode tests passed. The peak estimated unique count was 271,199 at S1, with 0 console errors. | PENDING [Quest] |
| Cottage and foot stretcher | [craft7](#craft7) · A fitted door hood, reveals, shutters and projecting joists at the keeper cottage. Moved the two foot stretcher supports and shortened the outboard sole for at least 4.1 mm hull clearance across LODs. Seven groups total 19,896 triangles at their highest tiers. 42 static renderers, three lightmaps, 207 probes and two baked reflections. 1,065 EditMode passed, 0 console errors, 271,379 peak unique triangles estimated at S1. | PENDING [Quest] |

## Independent art review

Each cell gives palette / readability / scale / lighting / stereo / consistency out of ten. Require ≥8 for
each of the first four in every view and no stereo blockers. The baseline reviewer found no confirmed
binocular mismatch. All ten missed the lighting threshold. S7 needs sky fill in the hull, S12 needs believable
support contact and softer grain, S13 has a cloud join and S32 lacks the path of reflected sun. Simulated
hands can intrude at the upper edge. Fixed eye and rendered wave time do not lock boat physics or the cloud
clock. The first run predates logging hull pose. Compare those small movements separately.

| View | Before | lighting | surf-final | strata | strata2 | herbarium2 | craft6 | craft7 |
|---|---|---|---|---|---|---|---|---|
| S1_Start | 8/7/8/5/9/7 | 8/9/9/8/9/8 | 9/9/9/8/9/8 | 8/8/8/8/9/7 | 8/9/8/8/9/8 | 9/9/9/8/9/9 | 9/9/9/8/9/9 | 9/9/9/8/9/9 |
| S2_Jetty | 7/6/8/5/9/6 | 8/9/8/8/9/8 | 8/9/8/8/9/8 | 8/9/8/8/9/8 | 8/9/8/8/9/8 | 8/9/9/9/9/9 | 8/8/8/8/9/9 | 8/8/8/8/9/9 |
| S3_Midway | 8/7/8/6/9/7 | 9/9/9/8/9/8 | 9/9/8/8/9/8 | 8/9/8/8/9/8 | 8/9/8/8/9/8 | 9/9/9/8/9/9 | 9/9/9/8/9/8 | 9/9/9/8/9/9 |
| S4_Rocks | 6/6/8/5/9/4 | 9/8/8/8/9/8 | 8/8/8/8/9/8 | 8/6/7/7/9/6 | 8/8/8/8/9/8 | 8/9/8/8/9/9 | 8/8/8/8/9/8 | 8/8/8/8/9/8 |
| S6_Back | 7/8/8/6/9/6 | 8/9/9/8/9/8 | 8/9/9/8/9/9 | 8/7/7/7/9/6 | 8/9/8/8/9/8 | 9/9/9/8/9/9 | 9/9/9/8/9/9 | 9/9/9/8/9/9 |
| S7_PovDown | 6/5/8/4/9/6 | 8/8/9/8/9/8 | 8/8/9/8/9/8 | 8/8/8/8/9/8 | 8/8/8/8/9/8 | 8/8/9/8/9/9 | 8/9/8/8/9/8 | 8/9/8/8/9/9 |
| S12_DockShelfDown | 7/5/6/4/9/4 | 8/7/8/8/9/8 | 8/8/8/8/9/8 | 8/8/8/8/9/7 | 8/8/8/8/9/8 | 9/9/9/8/9/9 | 8/9/8/8/9/9 | 8/9/8/8/9/9 |
| S13_HorizonLow | 7/7/8/5/9/6 | 8/8/8/8/9/8 | 8/8/8/8/9/8 | 8/8/8/8/9/7 | 8/8/8/8/9/8 | 8/9/9/8/9/9 | 8/8/8/8/9/8 | 8/8/8/8/9/8 |
| S32_Seated | 8/7/8/5/9/7 | 8/9/9/8/9/8 | 9/9/9/8/9/8 | 8/9/8/8/9/8 | 8/9/8/8/9/8 | 9/9/9/8/9/9 | 9/9/9/8/9/9 | 9/9/9/8/9/9 |
| S33_Island | 8/7/7/6/9/5 | 8/9/9/8/9/8 | 9/8/8/8/9/8 | 8/8/8/8/9/6 | 8/8/8/8/9/8 | 9/8/9/8/9/9 | 8/9/9/8/9/8 | 8/9/9/8/9/8 |

Design review passed after separating planned rows from measured samples, clarifying upgrades and preserving
clear shallows. The capture code review requested evidence protection, checked restoration and recording
simulation time. New runs now refuse an existing folder, verify the original quality and log time and hull pose.

### lighting

ART REVIEW PASS for this comparison. An independent reviewer inspected all 40 originals, scoring both
passes afresh. Nine improved and S7 held. No visible stereo blocker. S12 readability scored 7 for the stippled
quay steps and ledges. Recheck after the stone pass. Add reflected sun in S1 and S32, reduce masonry contrast
and preserve fill below the eaves. Scores from separate reviews can differ. Compare verdicts within a single review.

[Frames](lighting/frames.tsv) · [Geometry](lighting/geometry.tsv) · reviewed against before.

S1 [L](lighting/S1_Start.left.png) · [R](lighting/S1_Start.right.png) · S2 [L](lighting/S2_Jetty.left.png) · [R](lighting/S2_Jetty.right.png) · S3 [L](lighting/S3_Midway.left.png) · [R](lighting/S3_Midway.right.png) · S4 [L](lighting/S4_Rocks.left.png) · [R](lighting/S4_Rocks.right.png) · S6 [L](lighting/S6_Back.left.png) · [R](lighting/S6_Back.right.png) · S7 [L](lighting/S7_PovDown.left.png) · [R](lighting/S7_PovDown.right.png) · S12 [L](lighting/S12_DockShelfDown.left.png) · [R](lighting/S12_DockShelfDown.right.png) · S13 [L](lighting/S13_HorizonLow.left.png) · [R](lighting/S13_HorizonLow.right.png) · S32 [L](lighting/S32_Seated.left.png) · [R](lighting/S32_Seated.right.png) · S33 [L](lighting/S33_Island.left.png) · [R](lighting/S33_Island.right.png)

### water

ART REVIEW PASS against lighting (independent reviewer, both eyes): seven views improved, three held, none
dropped, no stereo mismatch. Scores (palette / readability / scale / lighting / stereo / consistency):
S1 8/9/9/8/8/8 · S2 8/9/8/8/8/8 · S3 8/8/8/8/8/7 · S4 8/8/8/8/8/8 · S6 8/8/8/8/8/7 · S7 8/8/8/8/8/8 ·
S12 8/7/8/8/8/8 · S13 8/8/8/8/8/8 · S32 8/9/9/8/8/8 · S33 8/8/9/8/8/8. These scores are for the first water
capture. The images linked below were recaptured after its fixes and have not been re-scored:
blurrier harbour reflections, a Fresnel cap against grey mid-water, a footprint and grazing fade on the sparkle,
softer near foam with a distant halo. Superseded by [water-fix](#water-fix). Temporal shimmer: PENDING [Quest].

[Frames](water/frames.tsv) · [Geometry](water/geometry.tsv) · reviewed against lighting.

S1 [L](water/S1_Start.left.png) · [R](water/S1_Start.right.png) · S2 [L](water/S2_Jetty.left.png) · [R](water/S2_Jetty.right.png) · S3 [L](water/S3_Midway.left.png) · [R](water/S3_Midway.right.png) · S4 [L](water/S4_Rocks.left.png) · [R](water/S4_Rocks.right.png) · S6 [L](water/S6_Back.left.png) · [R](water/S6_Back.right.png) · S7 [L](water/S7_PovDown.left.png) · [R](water/S7_PovDown.right.png) · S12 [L](water/S12_DockShelfDown.left.png) · [R](water/S12_DockShelfDown.right.png) · S13 [L](water/S13_HorizonLow.left.png) · [R](water/S13_HorizonLow.right.png) · S32 [L](water/S32_Seated.left.png) · [R](water/S32_Seated.right.png) · S33 [L](water/S33_Island.left.png) · [R](water/S33_Island.right.png)

### water-fix

Second water round (2026-12-16), against [water/](water/): caustic contrast 0.7 about an unchanged mean, Fresnel cap
0.68 (both mirrored in `Sea1ShowcaseWater.cs` and pinned by tests), harbour reflections at mip +2, grazing clamp on
the GGX sun lobe, softer and dimmer distant reef halo, rock-edge foam as warm paper lace without per-pixel grit, sand
pocket swash capped and broken by the crest grain. Measured: S33 lower-right foam bank 10.8 % → 0 % pixels above
0.84 luminance; 1–7.5 % of the lower half changes per view. VERIFY OK (1030 EditMode), zero console errors.

ART REVIEW (fresh reviewer, both eyes, water only): S1 8/8/8/9/8 · S2 8/8/8/9/8 · S3 8/8/8/9/8 · S4 8/8/8/9/8 ·
S6 8/8/8/9/8 · S7 8/8/8/9/8 · S13 8/8/8/9/8 · S32 8/8/8/9/8 (palette / readability / lighting / stereo /
consistency). **Still below 8:** S12 8/8/7/9/8 (sand-edge foam is the brightest patch; −15 % peak suggested) and
S33 7/8/8/7/8 (foam reads cool grey; a coarse stipple at the stone ledge, right eye, about x 1050–1200,
y 1090–1130, probably the shore-distance field's texel steps). S33 foam has now failed three rounds: stopped per
the project rule, open for a decision. Temporal shimmer and GPU ms: PENDING [Quest].

[Frames](water-fix/frames.tsv) · [Geometry](water-fix/geometry.tsv)

S1 [L](water-fix/S1_Start.left.png) · [R](water-fix/S1_Start.right.png) · S2 [L](water-fix/S2_Jetty.left.png) · [R](water-fix/S2_Jetty.right.png) · S3 [L](water-fix/S3_Midway.left.png) · [R](water-fix/S3_Midway.right.png) · S4 [L](water-fix/S4_Rocks.left.png) · [R](water-fix/S4_Rocks.right.png) · S6 [L](water-fix/S6_Back.left.png) · [R](water-fix/S6_Back.right.png) · S7 [L](water-fix/S7_PovDown.left.png) · [R](water-fix/S7_PovDown.right.png) · S12 [L](water-fix/S12_DockShelfDown.left.png) · [R](water-fix/S12_DockShelfDown.right.png) · S13 [L](water-fix/S13_HorizonLow.left.png) · [R](water-fix/S13_HorizonLow.right.png) · S32 [L](water-fix/S32_Seated.left.png) · [R](water-fix/S32_Seated.right.png) · S33 [L](water-fix/S33_Island.left.png) · [R](water-fix/S33_Island.right.png)

### stone3

Stone after three review rounds (2026-12-17), against [water/](water/). Round 1 ([stone/](stone/)): one Sea1Slate
family with baked vertex AO; the arch and headland lost their grey vertex dye and a warm tint turned them cream.
Round 2 ([stone2/](stone2/)): neutral tint, darker palette; lit faces still too light. Round 3: lit stone near
#8C8780, desaturated baked fill, wet base toward #4E4B4A, continuous barnacle line at range, and no grain in the
bump (its pixel-rate derivatives caused the blue/yellow stipple on the quay steps). VERIFY OK (1030 EditMode), zero
console errors.

ART REVIEW (both eyes on S4, S6, S12, S13, S33): S1 8/8/8/8/9/8 · S2 8/8/8/8/9/8 · S7 8/8/8/8/9/8 ·
S13 8/8/8/8/9/8 · S32 8/8/8/8/9/8 · S33 8/8/7/8/9/8 · **below 8:** S3 6/8/8/7/9/7 (reef rocks near-black: the wet
band covers low rocks whole — regression), S4 7/8/8/7/9/7, S6 7/6/7/6/8/6, S12 6/6/7/7/8/6 (palette / readability /
scale / lighting / stereo / consistency). Stipple gone; S12 quay wall now reads as a regular tile grid.
**Needs geometry, not material:** stratified ledges on the arch, cliff, S13 islet and S6 island; irregular block
courses on the S12 quay wall. **Material:** cap the wet band on low rocks (S3), a visible wet band and barnacle
line on tall rock, the dotted sand rim in S12. **Lighting:** blocky tree shadows in S6/S12 (present before).
Stopped after three failed rounds per the project rule. Afterwards the S3 regression alone was fixed (wet band partial, lighter wet base): [S3 L](stone4/S3_Midway.left.png) · [R](stone4/S3_Midway.right.png) in [stone4/](stone4/), VERIFY OK (1030), zero console errors; not re-scored.

[Frames](stone3/frames.tsv) · [Geometry](stone3/geometry.tsv)

S1 [L](stone3/S1_Start.left.png) · [R](stone3/S1_Start.right.png) · S2 [L](stone3/S2_Jetty.left.png) · [R](stone3/S2_Jetty.right.png) · S3 [L](stone3/S3_Midway.left.png) · [R](stone3/S3_Midway.right.png) · S4 [L](stone3/S4_Rocks.left.png) · [R](stone3/S4_Rocks.right.png) · S6 [L](stone3/S6_Back.left.png) · [R](stone3/S6_Back.right.png) · S7 [L](stone3/S7_PovDown.left.png) · [R](stone3/S7_PovDown.right.png) · S12 [L](stone3/S12_DockShelfDown.left.png) · [R](stone3/S12_DockShelfDown.right.png) · S13 [L](stone3/S13_HorizonLow.left.png) · [R](stone3/S13_HorizonLow.right.png) · S32 [L](stone3/S32_Seated.left.png) · [R](stone3/S32_Seated.right.png) · S33 [L](stone3/S33_Island.left.png) · [R](stone3/S33_Island.right.png)

### surf-final

ART REVIEW PASS. The reviewer checked both eyes in all 10 views. Compared with sky3, S3 readability rose
from 8 to 9, S6 consistency from 8 to 9, S12 readability and lighting from 7 to 8, S33 consistency from 7 to 8.
Six other views held. No water mismatch was visible in the common field of the two eyes.
The S12 sand boundary still looks abrupt and the broader S33 foam patches soft. Motion is PENDING [Quest].

The fixed views use the same camera centres and angles. The shader keeps the CPU sampler's 600-second wrap,
samples all three bed maps with explicit gradients, and uses a square-root shore channel to resolve the foam
band. All six faces of all three sunless reflection strips must pass validation before the first strip is imported.
Both ASTC close-up maps were regenerated with full mips. The earlier [surf run](surf/frames.tsv) retains the
intermediate sampling result for diagnosis.

[Frames](surf-final/frames.tsv) · [Geometry](surf-final/geometry.tsv) · reviewed against sky3.

S1 [L](surf-final/S1_Start.left.png) · [R](surf-final/S1_Start.right.png) · S2 [L](surf-final/S2_Jetty.left.png) · [R](surf-final/S2_Jetty.right.png) · S3 [L](surf-final/S3_Midway.left.png) · [R](surf-final/S3_Midway.right.png) · S4 [L](surf-final/S4_Rocks.left.png) · [R](surf-final/S4_Rocks.right.png) · S6 [L](surf-final/S6_Back.left.png) · [R](surf-final/S6_Back.right.png) · S7 [L](surf-final/S7_PovDown.left.png) · [R](surf-final/S7_PovDown.right.png) · S12 [L](surf-final/S12_DockShelfDown.left.png) · [R](surf-final/S12_DockShelfDown.right.png) · S13 [L](surf-final/S13_HorizonLow.left.png) · [R](surf-final/S13_HorizonLow.right.png) · S32 [L](surf-final/S32_Seated.left.png) · [R](surf-final/S32_Seated.right.png) · S33 [L](surf-final/S33_Island.left.png) · [R](surf-final/S33_Island.right.png)

### strata

ART REVIEW FAIL. The first original Blender cut regressed S1, S4, S6 and S33. Square ledges projected too
far and dark overhangs hid their attachment to the parent cliff. S4 and S6 fell below the four required scores.
S3 and S12 improved. S2, S7, S13 and S32 held. The inspector found no stereo blockers. Inspection in the
Editor also exposed an inverted FBX node at the arch. This pass is diagnostic only and was superseded.
The code review requested excluding LOD3 from all ground queries, checking route distances and preserving
serialized references when retiring old meshes. The next pass includes those checks.

[Frames](strata/frames.tsv) · [Geometry](strata/geometry.tsv) · reviewed against surf-final.

S1 [L](strata/S1_Start.left.png) · [R](strata/S1_Start.right.png) · S2 [L](strata/S2_Jetty.left.png) · [R](strata/S2_Jetty.right.png) · S3 [L](strata/S3_Midway.left.png) · [R](strata/S3_Midway.right.png) · S4 [L](strata/S4_Rocks.left.png) · [R](strata/S4_Rocks.right.png) · S6 [L](strata/S6_Back.left.png) · [R](strata/S6_Back.right.png) · S7 [L](strata/S7_PovDown.left.png) · [R](strata/S7_PovDown.right.png) · S12 [L](strata/S12_DockShelfDown.left.png) · [R](strata/S12_DockShelfDown.right.png) · S13 [L](strata/S13_HorizonLow.left.png) · [R](strata/S13_HorizonLow.right.png) · S32 [L](strata/S32_Seated.left.png) · [R](strata/S32_Seated.right.png) · S33 [L](strata/S33_Island.left.png) · [R](strata/S33_Island.right.png)

### strata2

ART REVIEW PASS. All 40 original PNGs inspected. Six views improved, four held. S4 now reads as one
fractured mass with a wet toe, S6 has sloping ledges and the house reads clearly again. S12's courses meet
the return. The nearest post still needs a shoe that lands on its cap, assigned to model detail. S32 retains
a short, square lip above the huts. No blockers or regressions in the shared field. Headset motion pending.

The revised Blender export has 700 fractured forms, including rubbed quay blocks, at three geometric tiers
and one clipped, opaque profile tier. The arch placement uses the FBX root. The original rotation had been
applied twice. Visual-only meshes carry vertex AO and receive the triplanar detail normal near the viewer.
Verified 1058 EditMode, 0 console errors. The code re-review found no open issues. The Simulator maximum
was 252,553 estimated visible triangles (S1), after 253,909 for the first cut.

[Frames](strata2/frames.tsv) · [Geometry](strata2/geometry.tsv) · reviewed against strata.

S1 [L](strata2/S1_Start.left.png) · [R](strata2/S1_Start.right.png) · S2 [L](strata2/S2_Jetty.left.png) · [R](strata2/S2_Jetty.right.png) · S3 [L](strata2/S3_Midway.left.png) · [R](strata2/S3_Midway.right.png) · S4 [L](strata2/S4_Rocks.left.png) · [R](strata2/S4_Rocks.right.png) · S6 [L](strata2/S6_Back.left.png) · [R](strata2/S6_Back.right.png) · S7 [L](strata2/S7_PovDown.left.png) · [R](strata2/S7_PovDown.right.png) · S12 [L](strata2/S12_DockShelfDown.left.png) · [R](strata2/S12_DockShelfDown.right.png) · S13 [L](strata2/S13_HorizonLow.left.png) · [R](strata2/S13_HorizonLow.right.png) · S32 [L](strata2/S32_Seated.left.png) · [R](strata2/S32_Seated.right.png) · S33 [L](strata2/S33_Island.left.png) · [R](strata2/S33_Island.right.png)

### grove3

ART REVIEW FAIL (third round, stopped). Scores P/R/S/L/X/C: S1 7/8/8/8/9/8, S2 9/9/9/9/9/9, S3 7/7/7/8/9/7,
S4 8/8/8/8/9/8, S6 8/8/8/8/9/8, S7 9/9/9/9/9/9, S12 7/7/8/8/9/7, S13 7/8/8/8/9/8, S32 8/8/8/8/9/8, S33 7/8/8/8/9/8.
No stereo blocker, no regression vs [strata2](#strata2). Round changes: [grove](grove/frames.tsv) first cut;
[grove2](grove2/frames.tsv) home pines at 78 % height, narrower far needle cards, a cut that rises from 40 m to
open far crowns, teal needle cast `_BaseColor` (0.84, 0.93, 0.97); grove3 removed the coverage dither of the
14–24 m fade (whole cards leave at a per-tuft seeded distance) — the S6 ledge checkerboard is gone.
Open fixes from the review: aerial fade of far foliage toward the mist violet, keeper grove hue matched to the
arch pines (lime today) and a conifer silhouette there, raggeder crowns at 50–120 m, smaller near spray cards and
yellow flower heads at S12. Code review (vegetation): 0 blocking; null guards, culling mask, batch ranges + tests,
lightmap importer guard and FBX key check applied; first-use instanced-variant hitch, SRP Batcher layout of
`ReferenceCoast` and LRZ/overdraw of the crowns are [Quest] checks.

[Frames](grove3/frames.tsv) · [Geometry](grove3/geometry.tsv) · reviewed against strata2.

S1 [L](grove3/S1_Start.left.png) · [R](grove3/S1_Start.right.png) · S2 [L](grove3/S2_Jetty.left.png) · [R](grove3/S2_Jetty.right.png) · S3 [L](grove3/S3_Midway.left.png) · [R](grove3/S3_Midway.right.png) · S4 [L](grove3/S4_Rocks.left.png) · [R](grove3/S4_Rocks.right.png) · S6 [L](grove3/S6_Back.left.png) · [R](grove3/S6_Back.right.png) · S7 [L](grove3/S7_PovDown.left.png) · [R](grove3/S7_PovDown.right.png) · S12 [L](grove3/S12_DockShelfDown.left.png) · [R](grove3/S12_DockShelfDown.right.png) · S13 [L](grove3/S13_HorizonLow.left.png) · [R](grove3/S13_HorizonLow.right.png) · S32 [L](grove3/S32_Seated.left.png) · [R](grove3/S32_Seated.right.png) · S33 [L](grove3/S33_Island.left.png) · [R](grove3/S33_Island.right.png)

### finish5

Art review PASS against [grove12](grove12/frames.tsv), both eyes. P/R/S/L/X/C: S33 8/8/9/8/10/8 (was 8/7/9/7), S12 8/9/9/8/10/9,
S6 9/8/9/9/10/9, S1 S2 S3 S4 S13 S32 9/9/9/9/10/9, S7 8/9/9/8/10/9; stripes about 90 % gone, wood in the hull's family.

[Frames](finish5/frames.tsv) · [Geometry](finish5/geometry.tsv) · [Grain axes](finish/grain.tsv) · reviewed against grove12.

S1 [L](finish5/S1_Start.left.png) · [R](finish5/S1_Start.right.png) · S2 [L](finish5/S2_Jetty.left.png) · [R](finish5/S2_Jetty.right.png) · S3 [L](finish5/S3_Midway.left.png) · [R](finish5/S3_Midway.right.png) · S4 [L](finish5/S4_Rocks.left.png) · [R](finish5/S4_Rocks.right.png) · S6 [L](finish5/S6_Back.left.png) · [R](finish5/S6_Back.right.png) · S7 [L](finish5/S7_PovDown.left.png) · [R](finish5/S7_PovDown.right.png) · S12 [L](finish5/S12_DockShelfDown.left.png) · [R](finish5/S12_DockShelfDown.right.png) · S13 [L](finish5/S13_HorizonLow.left.png) · [R](finish5/S13_HorizonLow.right.png) · S32 [L](finish5/S32_Seated.left.png) · [R](finish5/S32_Seated.right.png) · S33 [L](finish5/S33_Island.left.png) · [R](finish5/S33_Island.right.png)

### grove11

Art review PASS against [strata2](#strata2), both eyes. P/R/S/L/X/C: S1 8/8/9/8/9/8, S2 held, S3 8/9/8/8/9/8, S4 9/9/9/8/9/8,
S6 8/8/8/8/9/8, S7 held, S12 8/8/8/8/9/8, S13 8/8/8/8/9/8, S32 8/8/8/8/9/8, S33 8/8/8/8/9/8. Round changes after grove6:
[grove7](grove7/frames.tsv) flag-shaped crowns; [grove8](grove8/frames.tsv) taller, narrower keeper pines;
[grove9](grove9/frames.tsv) smaller moss pads and a cool cast on the ground cover; [grove10](grove10/frames.tsv) cooler scrub,
more haze, darker shade (S12 L 7); grove11 shade floor between grove9 and grove10 and grass blades baked into the chunks.
Open, not blocking: stronger fade of 60–100 m crowns, a seat under shrubs at S12, flower drifts that read at 20–30 m,
needle-card shimmer on the headset. grove12 = grove11 after the code-review fixes (vertex-stage card drop), same look. Rock pass, not scored here: lime turf patches on the keeper rock, pale beige home rock.

[Frames](grove11/frames.tsv) · [Geometry](grove11/geometry.tsv) · reviewed against strata2.

S1 [L](grove11/S1_Start.left.png) · [R](grove11/S1_Start.right.png) · S2 [L](grove11/S2_Jetty.left.png) · [R](grove11/S2_Jetty.right.png) · S3 [L](grove11/S3_Midway.left.png) · [R](grove11/S3_Midway.right.png) · S4 [L](grove11/S4_Rocks.left.png) · [R](grove11/S4_Rocks.right.png) · S6 [L](grove11/S6_Back.left.png) · [R](grove11/S6_Back.right.png) · S7 [L](grove11/S7_PovDown.left.png) · [R](grove11/S7_PovDown.right.png) · S12 [L](grove11/S12_DockShelfDown.left.png) · [R](grove11/S12_DockShelfDown.right.png) · S13 [L](grove11/S13_HorizonLow.left.png) · [R](grove11/S13_HorizonLow.right.png) · S32 [L](grove11/S32_Seated.left.png) · [R](grove11/S32_Seated.right.png) · S33 [L](grove11/S33_Island.left.png) · [R](grove11/S33_Island.right.png)

### grove6

ART REVIEW FAIL (sixth round, stopped for the user's eye). P/R/S/L/X/C: S1 8/8/9/8/9/7, S2 8/8/9/8/9/9,
S3 7/8/8/8/9/7, S4 8/7/8/8/9/8, S6 8/8/8/8/9/8, S7 8/8/9/8/9/9, S12 8/8/8/8/9/8, S13 8/8/8/8/9/8,
S32 8/8/9/8/9/7, S33 8/8/9/8/9/7. No stereo blocker. After grove3: no lime dye in pines or scrub, cadmium-yellow
flower heads (bible palette), needle cast (0.80, 0.79, 0.82), sun/shade split 0.28 + 0.72·N·L on crowns, aerial
haze toward the fog colour from 40 m (at most 30 %; [grove4](grove4/frames.tsv) had too little at 35 m / 55 %
over 240 m only on S3, [grove5](grove5/frames.tsv) too much from 20 m). Open: keeper-island crowns lighter and
warmer than the arch pines (S3), dense dark arch crowns at 30–40 m (S4), and a flag-shaped pine silhouette
(Blender re-cut of the crowns: fewer, larger pads, leeward sweep, visible limbs). Shimmer and wind motion: [Quest].

[Frames](grove6/frames.tsv) · [Geometry](grove6/geometry.tsv) · reviewed against strata2.

S1 [L](grove6/S1_Start.left.png) · [R](grove6/S1_Start.right.png) · S2 [L](grove6/S2_Jetty.left.png) · [R](grove6/S2_Jetty.right.png) · S3 [L](grove6/S3_Midway.left.png) · [R](grove6/S3_Midway.right.png) · S4 [L](grove6/S4_Rocks.left.png) · [R](grove6/S4_Rocks.right.png) · S6 [L](grove6/S6_Back.left.png) · [R](grove6/S6_Back.right.png) · S7 [L](grove6/S7_PovDown.left.png) · [R](grove6/S7_PovDown.right.png) · S12 [L](grove6/S12_DockShelfDown.left.png) · [R](grove6/S12_DockShelfDown.right.png) · S13 [L](grove6/S13_HorizonLow.left.png) · [R](grove6/S13_HorizonLow.right.png) · S32 [L](grove6/S32_Seated.left.png) · [R](grove6/S32_Seated.right.png) · S33 [L](grove6/S33_Island.left.png) · [R](grove6/S33_Island.right.png)

### craft5

**PASS** against herbarium2, both eyes, all 40 images. P/R/S/L: S3, S6, S12 and S33 improved to 8–9 (closed crates, shutters, ledger, tower details); S1, S7 and S32 8/8/8/8 with richer boat carpentry; S2, S4 and S13 held. No z-fighting or one-eye objects.
Non-blocking notes: darken the pale drainage seams (shimmer risk), floor 10 % less warm in sun, greyer iron, darker bronze rivets; pre-existing hull flecks and repeat.

[Frames](craft5/frames.tsv) · [Geometry](craft5/geometry.tsv) · reviewed against herbarium2.

S1 [L](craft5/S1_Start.left.png) · [R](craft5/S1_Start.right.png) · S2 [L](craft5/S2_Jetty.left.png) · [R](craft5/S2_Jetty.right.png) · S3 [L](craft5/S3_Midway.left.png) · [R](craft5/S3_Midway.right.png) · S4 [L](craft5/S4_Rocks.left.png) · [R](craft5/S4_Rocks.right.png) · S6 [L](craft5/S6_Back.left.png) · [R](craft5/S6_Back.right.png) · S7 [L](craft5/S7_PovDown.left.png) · [R](craft5/S7_PovDown.right.png) · S12 [L](craft5/S12_DockShelfDown.left.png) · [R](craft5/S12_DockShelfDown.right.png) · S13 [L](craft5/S13_HorizonLow.left.png) · [R](craft5/S13_HorizonLow.right.png) · S32 [L](craft5/S32_Seated.left.png) · [R](craft5/S32_Seated.right.png) · S33 [L](craft5/S33_Island.left.png) · [R](craft5/S33_Island.right.png)

### herbarium2

**PASS.** The art reviewer inspected all 40 source images. S1, S3, S6, S12 and S32 improved. Five views held, including S2 and S7 where the planting is out of frame. No stereo blocker. The cool green masses separate at the tower and shrubs now trace the home ledge. S12 still shows dark slivers under the shaded shrubs. S3 would benefit from more rock breaks in the green below the cottage.

Compare S12 [grass on L](herbarium2/S12_DockShelfDown.left.png) · [off L](herbarium2/proof/no-grass.left.png) and [grass on R](herbarium2/S12_DockShelfDown.right.png) · [off R](herbarium2/proof/no-grass.right.png). With the same paused pose, toggling the draw changed 1,482 L and 6,425 R pixels by more than 8/255 on at least one RGB channel. Reproduce with `SEA1_GRASS_PROOF=1 tools/scenarios/sea1-graphics-budget.sh --showcase <new-directory>`. The earlier `herbarium` route had one CLI bridge error entering Play. This rerun waited for Unity's play-mode event and recorded zero console errors.

[Frames](herbarium2/frames.tsv) · [Geometry](herbarium2/geometry.tsv) · reviewed against finish5.

S1 [L](herbarium2/S1_Start.left.png) · [R](herbarium2/S1_Start.right.png) · S2 [L](herbarium2/S2_Jetty.left.png) · [R](herbarium2/S2_Jetty.right.png) · S3 [L](herbarium2/S3_Midway.left.png) · [R](herbarium2/S3_Midway.right.png) · S4 [L](herbarium2/S4_Rocks.left.png) · [R](herbarium2/S4_Rocks.right.png) · S6 [L](herbarium2/S6_Back.left.png) · [R](herbarium2/S6_Back.right.png) · S7 [L](herbarium2/S7_PovDown.left.png) · [R](herbarium2/S7_PovDown.right.png) · S12 [L](herbarium2/S12_DockShelfDown.left.png) · [R](herbarium2/S12_DockShelfDown.right.png) · S13 [L](herbarium2/S13_HorizonLow.left.png) · [R](herbarium2/S13_HorizonLow.right.png) · S32 [L](herbarium2/S32_Seated.left.png) · [R](herbarium2/S32_Seated.right.png) · S33 [L](herbarium2/S33_Island.left.png) · [R](herbarium2/S33_Island.right.png)

### craft6

**PASS** on the Simulator. The reviewer checked both eyes in all 10 matched views. S7 readability rose from 8 to 9. The drainage seams no longer show bright strips of water. Nine other views held. The S7 boards read slightly grey and the dark caulking is heavy. The S3 cottage door still lacks depth. The simulated hand moved from upper left to far right on S7, S12, S13, S32 and S33, outside the shared frustum. No eye-specific loss was found. Check shimmer in motion on the headset.

[Frames](craft6/frames.tsv) · [Geometry](craft6/geometry.tsv) · reviewed against craft5.

S1 [L](craft6/S1_Start.left.png) · [R](craft6/S1_Start.right.png) · S2 [L](craft6/S2_Jetty.left.png) · [R](craft6/S2_Jetty.right.png) · S3 [L](craft6/S3_Midway.left.png) · [R](craft6/S3_Midway.right.png) · S4 [L](craft6/S4_Rocks.left.png) · [R](craft6/S4_Rocks.right.png) · S6 [L](craft6/S6_Back.left.png) · [R](craft6/S6_Back.right.png) · S7 [L](craft6/S7_PovDown.left.png) · [R](craft6/S7_PovDown.right.png) · S12 [L](craft6/S12_DockShelfDown.left.png) · [R](craft6/S12_DockShelfDown.right.png) · S13 [L](craft6/S13_HorizonLow.left.png) · [R](craft6/S13_HorizonLow.right.png) · S32 [L](craft6/S32_Seated.left.png) · [R](craft6/S32_Seated.right.png) · S33 [L](craft6/S33_Island.left.png) · [R](craft6/S33_Island.right.png)

### craft7

**PASS** on all ten view pairs. The pale jamb and green-blue shutters at S3 frame the lit panes. The two short supports meet the boards at S7. Consistency rose one point at each of those views. The reviewer found no regression in the other eight. The outer conifer overlaps the right window. A separate check against the actual `Sea1Pines.fbx` confirmed branches inside the cottage, so a planting correction follows. The S12 pile could use a wet band. S2 ladder fronts remain dark, and S33 has repeating dark marks across the treads.

[Frames](craft7/frames.tsv) · [Geometry](craft7/geometry.tsv) · reviewed against craft6.

S1 [L](craft7/S1_Start.left.png) · [R](craft7/S1_Start.right.png) · S2 [L](craft7/S2_Jetty.left.png) · [R](craft7/S2_Jetty.right.png) · S3 [L](craft7/S3_Midway.left.png) · [R](craft7/S3_Midway.right.png) · S4 [L](craft7/S4_Rocks.left.png) · [R](craft7/S4_Rocks.right.png) · S6 [L](craft7/S6_Back.left.png) · [R](craft7/S6_Back.right.png) · S7 [L](craft7/S7_PovDown.left.png) · [R](craft7/S7_PovDown.right.png) · S12 [L](craft7/S12_DockShelfDown.left.png) · [R](craft7/S12_DockShelfDown.right.png) · S13 [L](craft7/S13_HorizonLow.left.png) · [R](craft7/S13_HorizonLow.right.png) · S32 [L](craft7/S32_Seated.left.png) · [R](craft7/S32_Seated.right.png) · S33 [L](craft7/S33_Island.left.png) · [R](craft7/S33_Island.right.png)
