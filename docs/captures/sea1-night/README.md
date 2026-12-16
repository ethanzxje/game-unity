# Sea1 and LampRoom — moonlit night, 2026-12-16

Intro stays in the earlier sunset. The route and gallery now share a cool moon, seen in their different reference
frames: azimuth 135° in Sea1, and 270° in the west gallery window. Elevation remains 20°, so the actual mirror
aiming vector is still exactly the same as before. The gallery's previous daylight bake is detached, not deleted,
and its reflection is rebuilt from moonlit surroundings. No runtime probe, reflection camera, or screen copy.
Sea1 uses its own matching night sky cube (128²) and two local night harbour cubes (64²); the previous Sunny
sources and signed daytime APKs are kept separately. The water keeps the same bathymetry, wave displacement,
boat height, oars and swash. Only optic illumination changes. Two small, warm post markers help reveal the dock;
the lighthouse's main beacon remains unlit before its puzzle, rather than giving away the ending.

The fish shoals are still removed. The existing seagulls and single optional distant dolphin encounter remain.
The moonlit ray shows the same playable target, and the warm flame still starts at the real wick event and later
warms the prisms locally. No story state, recording, interaction, time band or tool position was edited. Some
older, optional prerecorded puzzle hints still refer to sunlight, not moonlight.

## Simulator evidence

Local `Builds/sea1-night-2026-12-16/pilot/Sea1` contains the starting route, dock, home island, shallow shelf
and explicitly turned head view toward the moon. `pilot/LampRoom/{cold,lit}` holds matched room shots from
the same positions. Preview `motion/Sea1-Dem-Trang-Ca-Heo-va-Phong-Den.mp4` is three cut extracts: a seated
glance at the moon, one seeded game-driven dolphin and a true wick-to-lit pass through the running scene.
The lighting callbacks are triggered by the capture harness; they are not a substitute for the existing puzzle
logic regressions. Frame rate, visual contrast and stereo on a physical Quest still need a hardware run.

The final simulator preview runs at normal game timing and decodes to 492 unique frames at 1280×720 / 30 fps.
In it the dolphin breaks the water once at approximately 40 m, between the left outcrop and the tower.
It leaves two logged surface contacts. Gulls are still independently varied and share a genuinely dimmer
moonlit response rather than the earlier white daytime fill.

Counted in the Mobile XR Simulator view, the initial route used 69 calls and 340,099 frustum triangles,
the dock 62 calls and 203,831 frustum triangles, and the lit L1 gallery 59 calls and 127,304 frustum triangles.
These are editor render counters, not a Quest frame-rate measurement. A prior full chapter playthrough passed
with the same story and puzzle mechanics (434.0 seconds, all original timing bands), before the light-only
night conversion. The night pass repeats the focused rig/wave, mirror, puzzle, and scene smoke tests.
