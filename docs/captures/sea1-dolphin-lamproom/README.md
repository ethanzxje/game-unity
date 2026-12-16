# One dolphin and the LampRoom gallery — 2026-12-16

**Sea1:** old fish school scheduler, material uniforms and optical shader lookups removed. The same gulls and
their variation still run. One original 1,188-triangle dolphin can appear once between 10.5 and 17.8 seconds
during a normal visit. Its side, height and initial phase vary. A distant seeded corridor is away from the near
boat and the reef; the one event is skipped rather than retried in an unusually close approach. The body clears
the rendered surface by normal depth, and the actual water-height query drives two controlled contacts using
the existing ripple pool and a small one-shot spray. No new collider/light or water copy.

**LampRoom:** original lens slots, grabbables, colliders, puzzle, camera and story sequence preserved. Cool
directional afternoon light meets moderately rough brass and wood; the shelf is braced, furniture contacts
are grounded, and a single 128px reflection baked offline gives the mirror and metal context. The optically
simplified thin prism shader has no camera refraction target or extra light transport. The actual ignition
callback shows a modeled flame anchored on the wick, stable pearly core, gentle motion, and bounded nearby warm
spill; the lens-turn callback still controls the original sweeping light and story. The window sees moving,
noninteracting open sea at the existing tower height.

**Matched evidence:** local `Builds/sea1-dolphin-lamproom-2026-12-16/{before/cold,baseline/lit,after}` contains
L1 lamp, L2 repair table, L3 mirror, L4 keepsake stand, L5 exterior and a low floor/door observation. The cold
and hot shots use the same authored XR camera when applicable; the finished end state uses the genuine light
event raised by the capture harness. The motion sample observes the one-time dolphin on a fixed seed and invokes
the normal ignition and lens-finished callbacks only for evidence. Normal puzzle progress is verified separately
by the chapter scenario. All video/stills come from XR Simulator, not running on a headset.

The final silent clip is `Builds/sea1-dolphin-lamproom-2026-12-16/motion-final/Sea1-Ca-Heo-va-Phong-Den.mp4`.
It decodes to 417 unique 1280×720 frames at 30 fps (13.9 seconds). The replay's dolphin clears the water around
1.37 s into the clip (in-game 13.1 s, about 40 m away); the native seat sees the actual surface spray. The lamp
sequence separately checks an absent cold flame, actual wick lights at frame 42, and settles at Warmth=1.0
after lens finish. Camera-only UI is hidden in this clip but remains present in the build and stills.

In the same Mobile XR Simulator preset, the cold L1 view was 46 → 47 draw calls and 114,870 → 114,898
in-frustum triangles. The detail-heavy L3 view was 64 → 75 calls and 108,182 → 108,482 in-frustum triangles.
These are local Editor counters, not measured GPU times or evidence of a Quest frame rate.


References: [Smithsonian Fresnel lens](https://www.si.edu/object/nmah_844143) (clear prism edges and metal support);
[NOAA Fishery Bulletin](https://spo.nmfs.noaa.gov/sites/default/files/pdf-content/1979/772/wursig.pdf#page=8)
(head-first arched dolphin reentry). No external artwork or textures are used.
