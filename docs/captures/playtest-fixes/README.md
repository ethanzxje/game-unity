# Sea1 and LampRoom playtest fixes

## Radio and coast review

18 December 2026. The 66 stereo pairs in this review used the Meta XR Simulator on Mac, Mobile Forward,
4× MSAA and render scale 1.0. Each view has two distinct 1680 × 1760 PNGs. The images stay local.

| View | Earlier left eye | Revised stereo pair |
|---|---|---|
| Radio on the desk | [Desk](deskFinal/DeskFocus.left.png) | [Left](introGold/DeskFocus.left.png) · [Right](introGold/DeskFocus.right.png) |
| Radio in hand | [Key](deskFinal/RadioKey.left.png) | [Left](introGold/RadioKey.left.png) · [Right](introGold/RadioKey.right.png) |
| Cuffs on the oars | [Grip](shaded/Grip.left.png) | [Left](coastalFinal/Grip.left.png) · [Right](coastalFinal/Grip.right.png) |
| Golden crossing | [Start](../sea1-showcase/fix1Shaded/S1_Start.left.png) | [Left](../sea1-showcase/keeperFinal/S1_Start.left.png) · [Right](../sea1-showcase/keeperFinal/S1_Start.right.png) |
| Slate and wet edges | [Rocks](../sea1-showcase/fix1Shaded/S4_Rocks.left.png) | [Left](coastalFinal/S4_Rocks.left.png) · [Right](coastalFinal/S4_Rocks.right.png) |
| Cottage boarding and roof | [Cottage](coastalFinal/OldCottage.left.png) | [Left](coastalFinal/KeeperCottage.left.png) · [Right](coastalFinal/KeeperCottage.right.png) |
| Repair table | [Table](galleryBefore/LampRadio.left.png) | [Left](lampGold/LampRadio.left.png) · [Right](lampGold/LampRadio.right.png) |
| Light through the prism | [Wick](galleryBefore/LampLit.left.png) | [Left](lampGold/LampLit.left.png) · [Right](lampGold/LampLit.right.png) |
| Ship through the window | [Sail](galleryBefore/BeforeSail.left.png) | [Left](lampGold/BeforeSail.left.png) · [Right](lampGold/BeforeSail.right.png) |

The same 2,216-triangle [radio](radioFlat/RadioCabinet.left.png) appears in both rooms. The handle and both
brackets are gone from the [flat top](radioFlat/RadioTop.right.png). The [tuning scale](radioFlat/RadioDial.right.png)
and side key retain separate meshes. Follow [reach](introGold/Reach.right.png), [contact](introGold/Contact.right.png),
[lift](introGold/Lift.right.png) and [press](introGold/IntroPress.right.png). The thumb tip stayed within
3 mm of the side key at 4.00, 4.65 and 5.50 s. The knit cuffs use solid geometry and an opaque shader.

The [Settings](introGold/ReviewSettings.left.png) and [confirmation](introGold/ReviewRestart.left.png)
shots use a paused test pose. The normal Intro remains watch-only. The title had exceeded its 400 mm box.
It now measures 373.9 mm. Restart Checkpoint measures 255.1 of 344 mm and the 100% value fits in 61.4 of 90 mm.
Restart reloads the current scene at entry. New Journey goes directly to the first desk shot.

The gallery shares Sea1's distant meshes and materials, bathymetry, wind, wide ripples, fog and sun.
The tower axis maps to Sea1 (54.752, 4.485) in XZ. The exterior rotates by −112.5° around it.
The measured water clock matched the wrapped game time. The playable room keeps its 18 m sea drop.
The elongated exterior model's [39.445 m drop](sightlines/Survey239d105.left.png) hid the ship behind
the sill from the player's fixed stance. Even [moving it farther out](sightlines/Survey239d207.left.png)
left the rail across the hull. The retained height preserves the ending without moving the player's head.

Both the [first pass](../sea1-showcase/keeperGold/frames.tsv) and [final pass](../sea1-showcase/keeperFinal/frames.tsv)
matched the draw and triangle submission counts of `fix1Shaded` in every Sea1 view. Peak counts were
164 draws and 708,102 submitted triangles. The [first stereo mesh estimate](../sea1-showcase/keeperGold/geometry.tsv)
peaked at 282,363 triangles and the [final estimate](../sea1-showcase/keeperFinal/geometry.tsv) at 280,799.
Only the boat's frustum count varied as the hull settled. All ten camera poses were identical.
The added scenery raised LampRoom's L1_Lamp from 52 draws and 237,832 submitted triangles to
127 and 424,832. The lit lamp reached 129 draws and 425,520 triangles. All capture passes reported
zero console errors. Check frame time and head turns on Quest 3 before drawing device performance conclusions.

`verify.sh --playmode` returned **VERIFY OK**. All 1,093 EditMode tests, 110 PlayMode tests and
19 XR scenario checks passed. The no-XR assumption was inconclusive with the simulator active.
The continuous chapter took 388.7 s, including the 23.7 s memory, ship turn, credits and return to Start.
Separate ray tests covered text bounds on all pages, cancel, a double request during fade, a fresh boat,
a fresh puzzle, retained settings and guide history, and New Journey returning to the first second of Intro.

The Android compiler flagged the caustic function's early return. Initializing it with the distant mean and
evaluating the two wave patterns only up close removed the warning on GLES3, Vulkan and Metal.
All 1,093 EditMode tests passed again. Rechecked the [shallow shelf](waterRelease/S12_DockShelfDown.left.png),
[rock edge](waterRelease/S4_Rocks.left.png) and [low horizon](waterRelease/S13_HorizonLow.right.png) in stereo.
The local ARM64 test APK `TheSevenLights-Quest3-2026-12-18.apk` is 259,749,613 bytes. Signature v2, archive
integrity and all six scene entries checked. The build had zero errors, 78 existing warnings about renderers
in multiple LOD groups and one screen-space occlusion warning. That feature belongs to the PC renderer.
Android uses the Mobile renderer and excludes the PC tier.

## Earlier captures

The 17 December 2026 baseline used the Meta XR Simulator on Mac, Mobile Forward, MSAA 2× and scale 0.8.
The eye images were 1344 × 1408. Stereo PNGs stay local per the project's capture policy.
[Frame counters](../sea1-showcase/fix0/frames.tsv) and [mesh estimates](../sea1-showcase/fix0/geometry.tsv)
cover all ten fixed views, with the water clock at 12 s, seed 172 and zero console errors.

## Local stereo comparisons

Open L or R for the corresponding eye on the capture machine. The full-resolution pairs are local.

| Subject | Earlier | Revised |
|---|---|---|
| Hands at rest | [L](before/Free.left.png) · [R](before/Free.right.png) | [L](shaded/Free.left.png) · [R](shaded/Free.right.png) |
| Oar grip | [L](before/Grip.left.png) · [R](before/Grip.right.png) | [L](shaded/Grip.left.png) · [R](shaded/Grip.right.png) |
| Bent wrists | [L](before/Bend.left.png) · [R](before/Bend.right.png) | [L](shaded/Bend.left.png) · [R](shaded/Bend.right.png) |
| Direct sun on the wrist | [L](../sea1-showcase/fix1Rest/S6_Back.left.png) · [R](../sea1-showcase/fix1Rest/S6_Back.right.png) | [L](shaded/SunRest.left.png) · [R](shaded/SunRest.right.png) |
| Lens at 0.5 m | [L](polished/LensNear.left.png) · [R](polished/LensNear.right.png) | [L](softer/LensNear.left.png) · [R](softer/LensNear.right.png) |
| Lens at 1 m | [L](polished/LensMid.left.png) · [R](polished/LensMid.right.png) | [L](softer/LensMid.left.png) · [R](softer/LensMid.right.png) |
| Lens at 1.5 m | [L](polished/LensFar.left.png) · [R](polished/LensFar.right.png) | [L](softer/LensFar.left.png) · [R](softer/LensFar.right.png) |
| Radio in hand | [L](walkie/IntroPress.left.png) · [R](walkie/IntroPress.right.png) | [L](deskFinal/IntroPress.left.png) · [R](deskFinal/IntroPress.right.png) |
| Buoy | [L](before/BuoyLow.left.png) · [R](before/BuoyLow.right.png) | [L](buoy/BuoyLow.left.png) · [R](buoy/BuoyLow.right.png) |
| Gull departure | [L](before/BirdClimb.left.png) · [R](before/BirdClimb.right.png) | [L](departure/BirdClimb.left.png) · [R](departure/BirdClimb.right.png) |
| Wave crest at the rock | [L](departure/RockCrest.left.png) · [R](departure/RockCrest.right.png) | [L](waves/RockCrest.left.png) · [R](waves/RockCrest.right.png) |
| First line of dialogue | [L](subtitleBefore/IntroVoice.left.png) · [R](subtitleBefore/IntroVoice.right.png) | [L](deskFinal/IntroVoice.left.png) · [R](deskFinal/IntroVoice.right.png) |
| Memory | [L](overlay/Panorama.left.png) · [R](overlay/Panorama.right.png) | [L](gallery/BoxAmber.left.png) · [R](gallery/BoxAmber.right.png) |

Pickup sequence · [Reach](deskFinal/Reach.right.png) → [Contact](deskFinal/Contact.right.png) → [Lift](deskFinal/Lift.right.png) → [Press](deskFinal/RadioKey.right.png).

## Baseline

LampRoom uses the Gilt Dawn gallery. `LampRoomFinishBuilder.Refresh(true)` baked its 128 px reflection.
Keep the archived daytime lightmaps detached. The initial cold bake contained cyan shader placeholders.
A synchronous rebake showed the gallery and the sky in all six faces. `LightBakeTests` passed, including
the three static interior meshes and probe grid. The first run passed all 1,075 EditMode tests but reported
one stale Unity CLI HTTP header error. A clean repeat returned `VERIFY OK` with no failing baseline tests.
Existing lint warnings cover the type name in LampRoomDecorBuilder and the coroutine in RigFollower.

Static frames allow a comparison of edge quality, visibility, draw counts and mesh budgets. Thermal behaviour,
motion shimmer, comfort and GPU time require a headset.

## Hands · first iteration, superseded on 18 December

The 18 December decision retires this forearm. See the final hands-only comparison below.


The `before` and `hands` folders use the same simulated sockets and tracked poses. The oar socket
rotations mirrored correctly. The positional clamp left pitch alone. The old shoulder aim reached
58.4° off the hand axis on both sides in `Bend`. In the new stereo pairs both cuffs cover the wrist
root with no visible gap. The right and left angles were 5.1° and 6.4° in `Grip`, 7.5° and 7.5° in
`Free`, and 25° and 25° in `Bend`. Both renderers stayed active in `Face` and `FaceClose` as the
near fabric faded. Check native tracking and the perceived wrist angle in motion on Quest.
EditMode passed 1,080 tests. The five poses each drew 99 calls and 510,702 triangles with zero console errors.

The first visual review exposed an open sleeve when looking along the bent wrist and coarse grain
close to the face. The `buoy` run repeats the hand poses with the revised fold behind the rolled cuff,
4× alpha-to-coverage, a finer dither and a fade relative to the near plane. The cuff axis and
grip pose stay fixed as the cloth falls away. Both forearm silhouettes now remain visible in `Bend`.

The Simulator had its right controller parked 42 cm left, 34 cm above and 27 cm ahead of the eyes.
That put one wrist in the far upper left of several original left-eye views. `buoy/StartRest` and
`buoy/ShelfRest` repeat S1 and S12 with both hands at rest. The corner clears and both hands
stay below the route. The unmodified ten-view showcase retains the actual Simulator input.

## Anti-aliasing

The matched `hands` and `quality` runs used Mobile Forward with a 12 s water clock and seed 172.
The XR Simulator returned a resolved 1× eye image in both cases. The actual colour and depth
attachments changed from 1344 × 1408 at 2× to 1680 × 1760 at 4×, with eye scale 1.0. The new
allocation has 56.25% more pixels per eye. The tower railing and weather vane are more continuous
in S1 and the window bars and diagonal dock braces are smoother in S12.

| View | Draws before / after | Submitted triangles before / after |
|---|---|---|
| S1_Start | 132 / 132 | 712,672 / 712,672 |
| S12_DockShelfDown | 118 / 118 | 435,950 / 435,950 |

All three rig cameras permit MSAA. Both vegetation atlases, timber, rope and roof textures have
trilinear mipmaps and 4× anisotropy. EditMode passed 1,086 tests and the repeat capture had zero
console errors. Actual GPU cost, motion shimmer and 4× resolve behaviour are **PENDING [Quest]**.

## Bell buoy

`before/Buoy` and `before/BuoyLow` showed the water through the inverted drum. The mesh was
enabled with no LOD switch. Blender found zero outward side faces among the lowest 56 before
the repair and all 56 after it. The `buoy` pairs show a continuous painted drum and brass bell
at the original float height. The scene builder now assigns marine iron to the single named root.
The drum side reaches 34 cm above the float plane. Tests require at least 15 cm of outward-facing
drum on every enabled tier. EditMode passed 1,087 tests and both stereo pairs had zero console errors.

## Departing gull

The same perch on SeaRocks_A and seed 172 were used in `before` and `departure`.
The previous curve lifted the bird 1.05 m while travelling just 8 cm horizontally in 0.4 s.
Measured horizontal travel is now 0.96 m after 0.12 s, 3.20 m after 0.4 s and 6.40 m after 0.8 s.
The flying mesh's origin is 21.8 cm above the feet. Relative to that origin the bird climbed
1.19 m in the first 0.4 s. The profile, level and descent views show a wingbeat followed by a glide.
At 2.15 s and 3.95 s the body was 2.94 m and 2.87 m above the perch. The route turns away
from the boat before lift. Both mirrored tests covered 512 successive frames at 72 Hz with zero
managed allocations. EditMode passed 1,089 tests and the capture run had zero console errors.

## Water at rock contacts

The `departure` and `waves` stereo pairs share the same rig poses, clocks and seed. The 7,332
waterline segments now also produce a separate R8 amplitude map for solid contacts. The Sea1 shader
is `Sea1Pelagic`. The legacy pool surface retains its old behaviour. Both harbour cubes passed
the colour checks after the lightmaps were ready. EditMode passed 1,090 tests including a GPU/CPU
height comparison. The capture had zero console errors.

| View | Water time | Draws both runs | Triangles both runs | Observation |
|---|---:|---:|---:|---|
| S4_Rocks | 12 s | 36 | 355,268 | The foot of B stays visible. |
| S33_Island | 12 s | 170 | 667,118 | Open sea still moves and the island edge stays intact. |
| RockCrest | 25.7 s | 29 | 342,720 | Sampled rise at the rock went from +33.36 cm to 0. |
| RockTrough | 40.2 s | 29 | 342,720 | Sampled fall went from −34.35 cm to 0. |

The close pair looks at (−2.59031, 36.93911) in XZ. Both new frames show the wet stone and a narrow
foam line. The buoy, start and jetty tip all sampled amplitude 1. The Editor took 2.12 ms to query
20,000 bilinear samples. See the [performance budget](../../game/09-performance.md) for the conditional
GPU estimate. A matched headset run is still due.

## Prism glass

Compare `before` with `polished` at the same table centre (0.62, 0.79, 1.40) and 0.50, 1.00 and
1.50 m viewing distances. The v4 room has three grabbable rings and one fixed lens. All four use
the polished prism material with a seeded dust and scratch mask in local space. `PuzzleLens` remains
an archived prefab. The first pass made the large stack too pale, so the revised Fresnel term concentrates
brightness at the edge. Draws stayed at 27, 32 and 46 at the three distances. L1 stayed at 54.

The gallery bake now excludes the Persistent screen fader. A shared check rejects shader-error colours
and black faces before a broken cube can replace a good one. `L3_Mirror` and `LampLit` are extra
after views. The latter stages the existing wick and the fully warm lighting. Both are visible
with the flame at the wick. The separate art review passed all six pairs. The three distance views
scored 4.33/5 each. The smallest piece still overlaps its neighbours from this angle and the polished
reservoir catches a strong highlight. Check in motion on Quest. No console errors. 1,089 EditMode
tests passed after moving the active glass from the old opaque-material cases to the prism test.

## Portable radio

The Blender model uses a bakelite cabinet, yarn grille, brass trim, two knurled knobs, a carry
handle and an independent PTT key. The set costs 2,172 triangles and three renderers sharing
two URP materials. Compare `walkie` and `portable` for the first desk change. `desk` and `set`
cover the lamp room. The cabinet moved 47 mm back to clear the logbook. The original hand
contact volume stayed put. In the revised `softer/LampRadio` the surface has scratches, patches
of oxidation and a fainter scale.

At sea compare `foredeck` and `portableSea`. Before the hand revision, removing the radio
saved ten draws and 2,226 submitted triangles in each of S1, S7 and S32. The Voice source
sits 14 cm to the right of the rig and 28 cm below the eye. The table source takes precedence
when the room loads. The two retired deck instances contained disabled radio boxes.
The other 159 collider, rigidbody and joint records matched the original five scenes.
The first radio pass passed 1,090 EditMode tests.

## Dialogue and settings

Compare `subtitleBefore` and `deskFinal` at GraphicsPage and IntroVoice. The first spoken line played
in each run. The empty panel under the desk view is gone, along with the preference, event
asset, producers and listener. A version 1 file containing the obsolete key preserved voice
volume and Vietnamese on load and omitted the key on write. 1,082 EditMode tests passed.
The second line of the game title is still part of the title.

## In-room memory

`overlay/Panorama` records the old fallback. `memory/BoxOpen`, `BoxAmber`, `LampAmber` and
`BoxReturn` show the gallery under the normal light, during the memory and at the ending.
The stereo capture drove the actual winding logic and sampled the ending by seeking the timeline.
LampRoom stayed active. The box played both sources at 4.20 s into the narration on the final `gallery` run. The fill
changed to RGB (255, 151, 60) and returned to (194, 163, 138) when both sources stopped.
The 21.700 s Vietnamese recording sets the new duration to 23.700 s. There is no extra
five-second wait. Walking pauses, hand and head tracking remain live. The archived scene and
builder are available to the editor. The build list now has six scenes.

## Follow-up on 18 December

The latest wrist, glass and radio choices supersede the earlier iterations.

- **Hands only.** Compare `before` with `seaFinal` for Grip, Free, Bend and Face. Use
  `departure/FaceClose` as the fifth baseline. The existing bones and grip centres stay in place.
  The last 29 mm of the authored mesh round off at the wrist with a feathered silhouette.
  The edge follows the palm bone so the thumb can press the key without deforming the wrist.
  The faint centre avoids a hollow appearance when looking along the hand. The rig and intro
  have no forearm instances. The native tracked mesh remains available when free.
- **Glass.** Compare `polished` with `softer`. The material scales coverage by 0.68 and reduces
  rim, dust and flame contributions. The independent review scored 4.67, 4.50 and 4.33 out of
  five at 0.5, 1 and 1.5 m. L1 and the lit lamp both scored 4.83. The small ring at 1.5 m
  needs a motion check. The adjacent dark mirror remains harder to read.
- **Desk.** `deskFinal` includes the reach at 1.60 s, contact at 2.22 s and lift at 2.97 s.
  Fingers begin closing at 1.78 s and settle at 2.19 s before the lift at 2.27 s.
  The two middle fingertips reach behind the back of the cabinet, and the thumb stays
  2.92 mm from the key centre at the 4.00, 4.65 and 5.50 s presses. Use DeskFocus to
  inspect the set at rest. The level gaze in IntroDesk sees the wall above it.
  The three quality buttons also fit inside the panel after removing the caption option.
- **Departure.** The gull fades over its final visible extension. In `finished/BirdFade`
  the measured fade was 0.500 at 119% of normal exit time. Inspect the fine grain on
  the wings in motion on Quest.
- **Memory.** `gallery` repeats the earlier `memory` views with the updated wrist weights,
  a 0.4 s amber ramp and separate opacity for story and recenter fades. BoxOpen is the
  moment before winding, with the lid still closed. BoxAmber shows the mechanism.
  The final code review found no outstanding blockers after separating those fades
  and retiring the gull gradually.

## Showcase comparison

The final [frame counters](../sea1-showcase/fix1/frames.tsv) and
[mesh estimates](../sea1-showcase/fix1/geometry.tsv) use the same ten positions and rotations as
`fix0`. Each capture has distinct left and right images. The final run used 1680 × 1760 per eye,
Mobile Forward at 4× MSAA, a 12 s water clock and zero console errors. Deltas are `fix1` minus
`fix0`. Submitted counts cover the frame. The estimate counts meshes visible to either eye once.

| View | Draws | Draws Δ | Submitted triangles | Triangles Δ | Mesh estimate |
|---|---:|---:|---:|---:|---:|
| S1_Start | 120 | -12 | 708,102 | -4,570 | 279,235 |
| S2_Jetty | 34 | -2 | 178,922 | -2,344 | 74,967 |
| S3_Midway | 56 | -2 | 304,074 | -2,344 | 129,604 |
| S4_Rocks | 34 | -2 | 352,924 | -2,344 | 147,740 |
| S6_Back | 134 | -7 | 476,806 | -3,086 | 159,569 |
| S7_PovDown | 87 | -12 | 506,132 | -4,570 | 179,131 |
| S12_DockShelfDown | 114 | -4 | 433,374 | -2,576 | 141,141 |
| S13_HorizonLow | 45 | -2 | 439,632 | -2,344 | 176,930 |
| S32_Seated | 116 | -12 | 690,730 | -4,570 | 274,975 |
| S33_Island | 164 | -6 | 664,078 | -3,040 | 260,161 |

All ten views submitted fewer draws and triangles. The largest reductions were at the boat,
where the deck radio and forearms are gone. The isolated anti-aliasing comparison above held
geometry constant. These counters do not predict the GPU cost of the extra pixels and samples.

The first hands-only review passed all five poses. Bend and Face improved to 4.33 and 4.50.
Grip, Free and FaceClose held their scores. Check the faint oval where the wrist fades when
very close to the face and watch for shimmer in motion. The desk review passed the pickup,
button contact and weathered finish.

### Resting controllers

The initial showcase review flagged the parked Simulator hand in just the upper left of the
left eye. The original `fix0` and `fix1` pairs are preserved. The separate [resting pass](../sea1-showcase/fix1Rest/frames.tsv)
used `SEA1_REST_HANDS=1` on the same ten views. Only the controller poses changed.
All ten head positions, rotations, draw counts and submitted triangle counts matched `fix1`.
Both eyes were saved separately with zero console errors. Use the resting pass to judge hand
placement, and use the original pair of runs for the budget comparison.

The review passed all ten resting pairs. In S6, direct sunlight still picked out two bright
discs. The final wrist shader fades direct light across the rounded surface. In the eight
`shaded` comparisons the reviewer scored SunRest and SeaRest at 4.50, up from 4.33.
DownRest and all five hand poses held. At extreme proximity the fine grain and a faint
boundary are still visible. The [final repeat](../sea1-showcase/fix1Shaded/frames.tsv)
matched all ten `fix1` draw and submitted triangle counts, with zero console errors.
The [frustum estimate](../sea1-showcase/fix1Shaded/geometry.tsv) changed by one 1,564-triangle
boat renderer in S1 and S6. The floating hull settles at slightly different angles before each freeze.

## Verification

`verify.sh --playmode` returned **VERIFY OK** on 18 December. The compiler and console reported
zero errors. Docs passed. The two baseline lint warnings remain. All 1,080 EditMode tests passed.
PlayMode recorded 107 passes, zero failures and one inconclusive result. The no-device assumption
in `InputGatewayNoXrTests` excludes a running Meta XR Simulator. All 7 XR visibility and 12 oar
checks passed. The VR code review passed after the recenter and bird exit fixes.

The first continuous run from the desk through credits to the start screen took 388.6 s.
The boat docked after 125.5 s of rowing including the tutorial and off-course branch.
The lamp puzzle took 152.7 s. All timing bands passed. During the 23.7 s memory the test
confirmed the active room, fade, amber light, tune, spatial narration and walking lock.
At the ending it confirmed silence from the box, restored light and released movement.

The repeat with the final wrist shader took 395.9 s. Rowing took 132.8 s, the puzzle 152.6 s
and the memory 23.7 s. All timing bands passed again. EditMode and PlayMode counts matched.
