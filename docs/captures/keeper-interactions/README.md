# Keeper interactions · 17 December 2026

## Comparison

Unity Editor mono views at 1056 × 896. Each pair uses the same eye pose and field of view. PNGs stay local under
`before/` and `after/` per repository convention. The Intro comparison uses the prior desk light and wrist-only
hands in the same scripted poses. On the water, the comparison hides the bow props and restores the previous
surface maps on the renderers. These are controlled comparisons within the current scenes.

| View | Before / 5 | After / 5 | Art review |
| --- | ---: | ---: | --- |
| desk | 3.8 | 4.0 | Wall and desk grain remain visible around the lamp. |
| pickup | 3.4 | 4.0 | Rolled cuffs join the wrists to the sleeves. |
| press | 3.6 | 4.0 | Thumb pad within 3 mm of the button centre. The notebook is visible only at the elbow end of the fade. |
| boat | 3.8 | 4.4 | Lantern and radio read below the horizon. |
| bow | 3.8 | 4.2 | Clear view of the flame through the metal frame. |
| pier | 4.0 | 4.2 | Weathering preserves the plank joints. |
| materials | 3.67 | 4.33 | Blender swatches of lighthouse, table, siding, deck, pilings and hull. Similar moss patches on the last two. |
| title | — | 4.6 | Sea window, facing the sail from the stand. |
| CreditsTeam | — | 4.4 | Full heading above the gold line. |
| CreditsSound | — | 4.4 | Full attribution heading fits its panel. |

The art reviewer passed the mono comparison. Scores average the visible criteria only. The swatches cover palette,
readability and consistency. The Unity views add scale and exposure. Stereo was excluded throughout.

## Runtime checks

EditMode passed 1,075 tests. The final PlayMode run passed 109 with zero failures. The no-XR test was
inconclusive because the simulator was active.

The full chapter took 395.0 s on the final scripted run, including the detour at sea. Intro took 20.6 s, the
puzzle 152.6 s, the ending 28.8 s and the credits 12.0 s. The boat docked at 0.34 m/s. In the separate
12 m approach the boat travelled 8.41 m before docking at 0.70 m/s. The scripted chapter uses
the puzzle simulation hooks. The hand-driven tests check physical pickup, mirror dwell and lens removal separately.

The Meta XR Simulator exposed a missing cuff when looking over the gunwale. The hull's water mask wrote depth
before the sleeve. The sleeve now draws after opaque wood and before that mask. The art reviewer passed the
five final RowingPool XR views in `../scenario-xr-visibility/xr/`. All show an attached left cuff. The right
hand was out of frame on this pass. Use the XR frames for this check. The auxiliary Start mono reference
showed shader loading colors. A small dark sliver at the top edge of Start and V1 needs a headset check.
After the XR captures, the elbow fade switched to fine coverage so the gaps leave depth clear for sky and
water. The final mono pickup and press scored 4.0 each. The pattern is visible at the sleeve ends.

Unity's command bridge logged HTTP errors during startup. After recording those errors, the five-view check
ran again in the active simulator with a clean console. The oar checks passed in the same session. The stroke
reached 1.04 m/s with 0.3 mm pin drift and haptic commands on both controllers.

## Rebuild

1. Run Blender headless on `Art/blender/keeper_forearm.py` and `Art/blender/sea1_model_finish.py`.
   The latter reads the archived source maps. All 16 albedo outputs retain the previous width and height.
2. The Quest3 import copies the shared pack maps. The coast install copies the two hull albedos from
   `Art/textures/Sea1Finish`. The Sea1 model finish applies the six wood sets. Existing surface slots carry
   the wear, with no new weathering passes or renderers.
3. The XR and Intro builders share the same wrist models. The boat builder installs the lantern with one LOD
   owner, a 60% model scale and a 60° yaw. The project builders own the scenes and prefabs.
4. Check `HeldSweepTests`, `HeldObjectTests`, `HeldLampRoomTests`, `SunsetMirrorInteractionTests`,
   `IntroHandsTests`, `TimelineTests`, `EndingSceneTests`, `Quest3ArtPrefabTests` and `Sea1ModelFinishTests`.

## PENDING [Quest]

Check the 72 Hz frame budget while both hands sweep props. If the sweep causes hitches, keep the release and
return rules. Check grip and haptic feel, wrist joins, shimmer at the sleeve ends against water and sky,
flicker and stereo in the lantern and reflection, ship visibility with natural head movement, the title and both
credits pages. Compare on-device draw calls for the weathering pass separately from the new meshes.
