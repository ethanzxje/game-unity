# <GAME_NAME> — design docs

Source of truth for what the game is. Agents read only the file the task needs (table below); the newest row of the
decision log wins over older text it supersedes. English; conclusion first; numbers with units.

## Which file to read when

| Task | Read |
|---|---|
| What is the game, who is it for, what is in / out of scope | `01-concept.md` |
| A mechanic, control, interaction, progression or tuning number | `02-gameplay.md` |
| A level, chapter, mission, narrative beat, content count | `03-content.md` |
| Anything visible: style, palette, models, lighting, VFX | `04-art-direction.md` |
| Sound, music, voice, haptics | `05-audio.md` |
| Menus, HUD, onboarding, text, accessibility, localization | `06-ui-ux.md` |
| Camera, locomotion, speeds, fades, anything that can make players sick | `07-comfort.md` (always on) |
| Code structure, modules, events, scenes, save data | `08-architecture.md` (always on for code) |
| Frame, draw call, memory, size budgets per target | `09-performance.md` (always on) |
| What to do next, phase gates | `10-roadmap.md` |
| Unresolved questions, risks, spikes | `11-open-questions.md` |
| Sources for figures and third-party code/assets | `12-references.md` |
| Every asset, its source, license and status | `13-assets-list.md` |
| Known bugs and their severity | `14-bugs.md` |
| Playtest sessions and findings | `../playtests/` |
| Release checklist, QA plan, store submission | `../release/` |

## Decision log

| Date | Decision | Why | Files |
|---|---|---|---|
| 2026-12-11 | World: misty flooded karst valley with lanterns; paddle-and-water puzzle game, calm, no combat | user choice; scale + water + light carry the puzzles | `01-concept.md` |
| 2026-12-11 | Core action: seated, two-hand single-blade canoe paddle, facing forward | steering by stroke side is a skill; puzzles stay in view | `01-concept.md` |
| 2026-12-11 | TARGET quest, REFRESH_HZ 72, STORES none | Mac can build and measure over adb; stylized look fits mobile GPU | `01-concept.md`, `.claude/project.env` |
| 2026-12-11 | v1 scope small: tutorial + 3 chapters, 15 puzzles, ~2 h | doable by agents + user; enough to prove the idea | `01-concept.md` |
| 2026-12-11 | Concept approved (Gate 0) | user approval | `01-concept.md`, `10-roadmap.md` |
| 2026-12-11 | Phase 1 order: rowing (boat + paddle physics and feel) and water first; sky, clouds, sandbox world, audio after | user priority; the two highest risks are paddle feel and water on Quest | `10-roadmap.md` |
| 2026-12-11 | Unity 6 LTS; reference hardware = the user's Quest 3 on USB to the Mac | user answer | `08-architecture.md`, `09-performance.md` |
| 2026-12-11 | Horizon locked by default (boat pitch/roll/heave not passed to the camera), no snap/smooth turn in v1, vignette off by default | comfort: self-driven boat motion only; boat turns by paddling | `07-comfort.md` |
| 2026-12-11 | Design review fixes: one glide definition (50 % in 2.5–4 s, 0.1 m/s in 8–12 s); stroke table + scenarios; current gradient/ramp limits; rigid LateUpdate rig follow; recenter only behind a fade; depth = level − baked bed; one bake per chapter; fresh-tester comfort survey moved to Gameplay round 1 | `design-reviewer` BLOCKING/SHOULD FIX items | `01`, `02`, `04`, `07`, `08`, `09`, `10`, `11` |
| 2026-12-11 | Stack: Unity 6000.3.29f1 (6.3 LTS) URP 17.3, OpenXR 1.16.1 (pinned as Meta's setup tool does), Meta XR Core + Interaction (OVR) 210.0.0 from the Meta NPM scoped registry; Cinemachine removed (user) | installed editor; Meta packages without an Asset Store sign-in | `Packages/manifest.json`, `CLAUDE.md` |
| 2026-12-11 | Meta Project Setup Tool: applied Subsampled Layout, 1 pixel light, HDR off, Android MSAA; deferred Target API 34 (release), hand tracking (later), graphics jobs (measure first), SpaceWarp (optional), on-tile post (no post planned) | match `09-performance.md`; the rest needs a measurement or a later phase | `ProjectSettings/` |
| 2026-12-11 | User models (Rowboat, Lighthouse, Lamp Room, Fresnel_Lenses .fbx, Blender 5.3, no textures) are the user's own work; Rowboat = the player's boat hull visual (single-blade two-hand paddle kept, no oarlocks/oars); Lighthouse + Lamp Room + Fresnel lenses = the end-of-chapter beacon | user answers | `13-assets-list.md`, `04-art-direction.md`, `03-content.md` |
| 2026-12-11 | Meta XR Simulator allowed for XR captures (Editor only) | user answer | `Packages/manifest.json`, `docs/agent/tooling.md` |
| 2026-12-11 | Boat size stays 3.0 × 0.85 m (canoe feel, single-blade paddle reach): the user narrows the Rowboat model (now 3.2 × 1.41 m hull) in Blender; physics and tests use the procedural 3.0 × 0.85 m placeholder hull until then. Rowboat radio prop kept (possible story use) | user answer; a 1.41 m beam puts the water out of reach of a 1.45 m paddle from the centre seat | `02-gameplay.md`, `13-assets-list.md` |
| 2026-12-11 | User models over the Quest budget (boat 74 k, lighthouse 148 k, lamp room 105 k, lenses 78 k tris): automatic Blender decimation + LODs into budget as `wip` game copies; the user's clean low-poly versions replace them by Polish; originals untouched | user answer | `04-art-direction.md`, `13-assets-list.md` |
| 2026-12-11 | Beacon: `Lighthouse` (with its own lantern) is the far beacon seen through mist; `Lamp Room` + `Fresnel_Lenses` are the close-up interior for the chapter-end relighting (Story phase) | user answer | `04-art-direction.md`, `03-content.md` |
| 2026-12-11 | Currents are signalled by upright world cues as well as the water surface: reed clumps on both lane edges leaning and swaying with the flow, a floating rope of small buoys anchored upstream and bowed downstream, white water around an upstream post/rock, plus the existing flow normals, foam streaks and drifting leaf/foam markers | surface-only cues failed the V3 art review 3 times (flat markings foreshorten ~20:1 at 0.9 m eye height); user chose terrain cues | `04-art-direction.md`, `07-comfort.md` |
| 2026-12-11 | Calmer long waves: the 3.0 m / 1.9 m lagoon components drop from 14 / 11 mm to 5 / 4 mm (total 22 mm); new band "at rest on the lagoon waves": peak ≤ 0.05 m/s, ≤ 2 °/s, net drift ≤ 0.02 m/s over 10 s; the flat-water rest band (0.005 m/s, 0.05 °/s) is unchanged | at rest the hull followed the long components (peaks 0.094 m/s, 4.2 °/s = ±0.5–0.9° heading wiggle + ±1.5 cm sway in view, not the player's intent); user chose calmer water over a new wide band or yaw filtering in RigFollower | `02-gameplay.md`, `04-art-direction.md`, `WaterSurfaceBuilder.cs`, `tools/scenarios/rowingpool-runtime.sh` |
| 2026-12-12 | Rowboat visual = `RowBoat_Quest3` (3.3 × 1.4 × 0.72 m, bow +Z) scaled non-uniformly to the 3.0 × 0.85 m physics/design hull, its oars hidden (single two-hand paddle stays); `Radio_Quest3` placed at `Radio_Socket` unscaled; the modeler still owes a hull with beam ≤ 0.9 m (then the squeeze goes away) | user decision; keeps the canoe feel and paddle reach | `04-art-direction.md`, `13-assets-list.md`, `11-open-questions.md` |
| 2026-12-12 | Core action changed: two oars pinned in oarlocks (the model's `Oar_L`/`Oar_R`) replace the single-blade paddle; player faces the bow and push-rows (push handles = forward); left hand = left oar, right hand = right oar, always held, no button; oars never leave the oarlocks; boat = the model unscaled 3.3 × 1.4 m (squeeze dropped); single paddle removed (supersedes the "paddle always in the hands" row and the 2026-12-11 boat-size row) | user decision (reference image of a rowboat with oarlocks); facing the bow keeps puzzles in view and avoids backward vection | `01-concept.md`, `02-gameplay.md`, `04-art-direction.md`, `13-assets-list.md`, `10-roadmap.md` |
| 2026-12-12 | Paddle always in the hands: tracked controllers hold it with no grip button; at the start (and whenever no hand holds it) it is put straight into the hands, top grip in the higher hand; a free hand closes on the shaft within 0.12 m; holder only while no controller is tracked (`PaddleTuning.alwaysHeld`, default on; off = old grip-button mode). Bug fixed with it: `PaddleGrip` never reached the `InputGateway` (persistent scene), so the controllers could not paddle → `InputGatewayAnchor` runtime anchor | user request ("always hold the paddle, just paddle"); Simulator test showed no paddling | `02-gameplay.md`, `PaddleGrip.cs`, `tools/scenarios/paddle-in-hands.sh` |
| 2026-12-12 | Budgets raised to the delivered Quest3 models: Lighthouse LOD0 ≤ 35 k / LOD1 ≤ 16 k / LOD2 ≤ 8 k, LampRoom ≤ 48 k (own scene, only the interior on screen), MusicBox prop 10 k / 5 k / 2 k, Rowboat LOD0 ≤ 7 k; textured PBR (atlases, tiling URP Lit) replaces vertex colour; `LR_LensGlass` starts opaque (high smoothness); GPU ms measured on the Mac + Quest pass | user decision; GPU ms still unmeasured | `04-art-direction.md`, `09-performance.md`, `10-roadmap.md` |
| 2026-12-12 | `LampRoom` = separate scene, entered from the lighthouse dock through a fade, loaded by GameFlow; the old auto-decimated Lamp Room + Fresnel lenses child of `Beacon_Lighthouse` is superseded | user decision; the delivered lamp room is bigger than the lighthouse's own lantern | `03-content.md`, `13-assets-list.md` |
| 2026-12-12 | Sky ported from RowingGame (user request): `MyVrGame/SkyGradient` skybox with RowingGame region 1 "calm dusk" values (top `#7E8DB8`, horizon `#F4C9A6`, below `#5C6B8C`, sun glow `#FFE2B8` 0.6 + halo 0.8) and the Stylized Skyboxes "Sunset" cloud layer yawed under the scene sun; linear fog 60–320 m in the horizon colour; the water reflects a 128² sky-only cubemap set as the scene's custom environment reflection. Ambient trilight and the sun light of `RowingPool` unchanged; no time-of-day presets yet (roadmap sky line stays open) | user asked for the RowingGame sky; reflection probe left in the scene was ignored (URP probe atlas on, water shader has no probe blending) | `SkyBuilder.cs`, `SkyGradient.shader`, `RowingPoolBuilder.cs`, `13-assets-list.md`, `docs/captures/sky-port/` |
| 2026-12-12 | `RowingPool` dressing cleared for the user's redraw: rock wall, buoy slalom, floating crates and the current-lane upright cues (reeds, float rope, upstream post + its collider) removed with their builder, shader, mesh, materials and logic/tests; the lagoon bed has no rock footprint (no rubble shelf, no shore foam ring). Kept: sun, sky, water + current lane (surface cues only), bed/bank, boat, rig, capture views V1–V5 (V5 now looks at empty water). The 2026-12-11 upright-cue decision is suspended until the user's new dressing exists | user request ("remove all the stray objects, I'll draw them again") | `RowingPoolBuilder.cs`, `BoatBuilder.cs`, `WaterSurfaceBuilder.cs`, `RowingPoolLayout.cs`, 08-architecture |
