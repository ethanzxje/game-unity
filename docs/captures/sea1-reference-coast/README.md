# Sea1 — the fishing coast and its lighthouse

Current art pass: original Unity geometry and shaders built from a private composition reference, not
a projected picture. Folder `Builds/sea1-reference-coast-2026-12-16` is local capture and build evidence,
not a tracked asset dependency.

- The player-facing composition starts inside the real rowboat. Five working sheds, two tied skiffs,
  net racks and a real open basalt arch frame the left. Wind-pruned crowns are separately modelled
  and grounded on a shared high/low-LOD rock surface. The new far sails and distant silhouettes
  establish wide depth layers; no fish schools appear.
- The ivory tower and landing use a shared model origin; the steps, railing, terraced rock, timber
  supported catwalk, amber pole markers and keeper cottage are real geometry. The catwalk is a
  visible connection only. The original navigable channel, dock collider, bell and transition are
  still the playable route. Both scenic floats are collision-free. No change to the original oars.
- The final revision restores the previous golden-dawn water optics and shared wooden rowboat
  materials. The prototype painted trim, rope and kelp/tint additions are not active. The shoreline
  atlas and local probes are rebaked for the new land. The water’s filtered background uses the
  original blue-gray dawn cube, rotated to agree with the new sun; the visible sky and the direct
  glint still use the reference scene lighting. The wave geometry, wet blade contact,
  swell comfort envelope and signed shoreline swash are unchanged.
- The visible radio is disabled only on the Sea1 boat. An audio-only 3D anchor plays the same
  narration and A-button hints; no mesh, LED, blocker or interaction target is attached.
- Four mesh-tested gull perches support staggered wildlife encounters. Visibility checks respect
  the new cliffs. Gulls, terns, cormorants and one dolphin at a time remain; no forced gaze, objects
  spawned in reach, or guarantee that a wildlife event appears on every ride.
- The coastal and gallery sun vectors are the same in their own frames (12.5° high, 22.5° Sea1
  azimuth and 270° gallery azimuth). The lamp still needs a manual rim grip and 2 s continuous
  mirror alignment; completing the lens is still necessary to light the tower. The gallery looks
  onto the same silhouettes, with low-LOD models and an offline room probe. An existing optional
  prerecorded hint still mentions evening. The earlier Intro and voice recording were not changed.

Unity reads FBX exports from `Art/models/export/Ch1Ref*` through `ReferenceCoastBuilder` into the
stable `Assets/_Game/Art/Models/ReferenceCoast/` folder. `Refresh`, `RefreshOptics(true)` and
`LampRoomFinishBuilder.Refresh(true)` rebuild authored assembly and local probes; no runtime
reflection camera. Artwork originals are the `Art/blender/ch1_reference_*.py` scripts.

Screens: use the saved `S1_Start` seated frame and compare it to the archived Golden Dawn
`pilot/Sea1/S1_Start.png`. The PlayMode row take uses normal rowing scenario inputs and
the real water; the gallery take uses the normal input gateway and player hand grabber to turn
the mirror, not a lighting callback. Neither is footage recorded on a headset.

## Geometry budget at the final wooden-boat Mobile tier poses

These are conservative visible **unique-mesh** triangle estimates across the two eye frusta,
using the expected active LOD; they are not GPU submissions, pixel occlusion, or FPS. The combined
total includes the water mesh and keeps the earlier 750,000-art-triangle ceiling as headroom.

| Pose | Unique scene triangles | Water triangles | Editor sample draws |
|---|---:|---:|---:|
| S1 seated | 224,965 | 35,967 | 76 |
| S2 playable dock | 63,159 | 35,967 | 30 |
| S3 crossing (prior identical geometry) | 108,417 | 35,967 | 46 |
| S18 toward dawn | 219,771 | 35,967 | 69 |
| S19 near keeper (prior identical geometry) | 99,063 | 35,967 | 31 |

The changing wildlife and reflection/shadow passes can affect submitted counters and real GPU work.
No physical Quest was connected; 72 Hz timing and comfort still need on-device measurement.

## Runtime checks (Simulator, final coastal layout)

- The short seated video shows 324 distinct rendered frames at 30 fps. Five normal strokes advanced
  the boat 10.409 m. The final clip does not include the separate near-dock setup.
- With the radio model, LCD and light inactive, the actual controller button press/release requested
  `hint.row.straight.1`, starting its recorded voice on the 3D audio-only anchor. It was verified as a
  playing `PlayOneShot` rather than by the AudioSource's unassigned default clip slot.
- The dock test places the entire jointed boat and oars in the same initial frame 12 m from the posted
  pier (port side), then relies on the normal oar stroke runner and water/hull. The actual docking check
  fired after 8.458 m at 0.677 m/s, bow 1.499 m from the original deck edge. The support catwalk is art
  and is not a replacement docking collider.
- 38 targeted final EditMode cases passed, and the three active shaders reported no compiler messages.
  The Sun–mirror–wick sequence was also captured in the same gallery using grip and pose: lamp onset
  on frame 132 after 2.033 s of alignment, without lighting the tower before the lens solve.
