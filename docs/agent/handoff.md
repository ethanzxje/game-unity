# Handoff

Updated: 2026-12-12 · machine: linux (Ubuntu, no headset, no XR runtime in the Editor) · branch: feat/phase-1

## Now
- Phase: 1 — Foundation (gate: open). Item: Water surface (roadmap, unticked) — REBUILD approved by the user
  2026-12-12 after research; first version is in the main checkout (uncommitted), built and captured.
- Landed: `Water.shader` (world cubemap `_WorldReflection` with box projection + 3-tap vertical stretch, Bruneton-style
  rough Fresnel on the geometric+macro normal, per-channel absorption body lit by real irradiance, GGX sparkle glint,
  no UV warp, no per-facet body light), `LagoonBed.shader` (caustics), looping spectrum ripple arrays
  (`RippleSpectrum.cs`, baked in `WaterSurfaceBuilder`: A 96×128², B 48×256²), `KarstPlaceholderBuilder` (10 towers +
  256² world cubemap), `WaterOptics.cs`, `WaterAbsorption.cs`, `KarstTowerMesh.cs`, tests. Palette one step lighter
  (shallow `#71BCAC`, deep `#266B6D`); ripple rings/wake toned down ~40 % (`PaddleFeedbackBuilder`, `WaterRipple.shader`).
- Captures: `docs/captures/water-rebuild/after1/` V1–V5 (before: `docs/captures/sky-tod/after2/`, `water-now-2026-12-12/`).
  Gone: marble swirls, grid dots, stacked white glint blobs, candy gloss. NOT yet good: tower reflections not visible
  (V1), body flat/dull and not brighter, bed + caustics not visible in the shallows (V5), towers look like loaves.
- Last verify: VERIFY OK 2026-12-12 (256 EditMode, after `SceneBuilder.BuildAll`); PlayMode not run by this session.
- User feedback 2026-12-12 to keep satisfying: no vertical columns of dots, no candy gloss, boat-pass effect less
  strong, colour a bit brighter. User has not yet seen `after1`.
- Other session "Phần còn lại của code" owns Sky + time of day (`TimeOfDayBuilder`, `Scripts/Environment/`, sky-only
  per-preset cubemap in `RenderSettings.customReflectionTexture`). Message it before driving the Editor.
- Worktree `.claude/worktrees/agent-a9bfe122c6061e5de` (branch `worktree-agent-…`) = source of the rebuild; everything
  is copied to the main checkout, it can be removed when the user agrees.

## Next
1. Reflection not visible — leads: towers are pale cream against a pale peach sky (low contrast; darker/mossier
   towers), rough Fresnel factor ≈ 0.5 at grazing for σ ≈ 0.08, towers at 65–260 m vs capture box ±150 m. Check
   `_ReflectionParams`, `_IrradianceRef`, the baked cubemap PNG itself, then recapture V1.
2. Body: brighter (user), visible depth gradient; bed + caustics in shallows (check `_BedColor`, `_BedEstimate`,
   alpha = 1 − mean transmittance, `_Absorption`); recapture V2/V5.
3. Review items open: shortest ripples get 3.9 frames per period (flicker risk → ≥ 8), slice-order test for the
   flipbook import, C#↔HLSL parity test (source-grep tests are interim), foam `noise2` / reflection taps as first
   fetch cuts (9 fetches still water, 17 in lanes).
4. `art-reviewer` on after1 vs before; update `04`/`09` if numbers change; then user headset check.
5. Still staged, not applied: `docs/agent/staged/lamproom/`.

## Needs the other machine
- Mac + Quest 3: GPU ms of the new water (budget 2.0 ms; unmeasured), XR captures V1–V5 both eyes, 72 Hz check,
  shimmer of the ripple arrays in the headset.

## Open decisions
- V3 current-lane art review (failed 5 times, goal paused) — waiting for the user.
- Remove the worktree; commit the rebuild — waiting for the user.
- LampRoom defaults; alternating-stroke yaw wording; final game name; Localization — open.
