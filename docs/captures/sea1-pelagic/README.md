# Sea1 — same-camera before/after water proof, 2026-12-16

The before and verified stills use the same saved camera/pose and the same water rendering phase of 12 seconds.
The first-pass set is deliberately retained as rejected evidence of black grazing seams and an under-dock reflection
probe. The verified folder adds a stronger, independently moving close surface above the bed; it also uses the corrected side-on home probe and stable rough grazing reflection. No installation.

| View | Old water | New water | Read for |
|---|---|---|---|
| S1 start | [Before](before/S1_Start.xr.png) | [After](verified/S1_Start.xr.png) | Open water from the actual boat seat |
| S2 lighthouse pier | [Before](before/S2_Jetty.xr.png) | [After](verified/S2_Jetty.xr.png) | Long-range sky and local coast/piles |
| S4 reefs and rocks | [Before](before/S4_Rocks.xr.png) | [After](verified/S4_Rocks.xr.png) | Coast contact, sky reflection and water depth |
| S5 sunset | [Before](before/S5_Sun.xr.png) | [After](verified/S5_Sun.xr.png) | Directional glitter, not uniform brightness |
| S6 looking home | [Before](before/S6_Back.xr.png) | [After](verified/S6_Back.xr.png) | Layering in the harbor with the island and dock untouched |
| S11 down the gunwale | [Before](before/S11_StarboardDown.xr.png) | [After](verified/S11_StarboardDown.xr.png) | Bottom fading into deeper water; local reflection retained |
| S12 close above shelf | [Before](before/S12_DockShelfDown.xr.png) | [After](verified/S12_DockShelfDown.xr.png) | Textured submerged shelf visible beneath separate moving surface glare |
| S13 low horizon | [Before](before/S13_HorizonLow.xr.png) | [After](verified/S13_HorizonLow.xr.png) | Smooth transition to sky at grazing angles, no black tears |

8 Sea1 EditMode tests, 7 wave-parity tests and all eight fixed XR Simulator views pass; zero scene console errors.
[Geometry estimate](verified/mesh-budget.tsv): the water holds at 35,137 triangles; the largest of these eight views
is 139,787 at S2, counted once per renderer at predicted LOD in either eye. No occlusion or pass/eye repetitions;
these are not Quest frame timings, stereo verification, or a whole-chapter maximum.


**Motion:** [Dock-shelf phase clip](verified/near-surface-steps/shelf-surface-phase.mp4) steps the visible surface
while retaining the fixed viewpoint and stable bottom. [Sea1 rowing sequence](rowing-motion/sea1-scripted-stroke-steps.mp4)
encodes 23 actual stepped XR Simulator frames of normal scripted physics strokes, not wall-clock or headset footage.
The [events](rowing-motion/events.tsv) record 12 blade entries, 64 ripple spawns and peak 1.366 m/s. It is an
external demo angle, not an altered player camera. In the dock clip at frames 00 versus 08, an open-water crop has
a mean absolute difference of 9.31/255 in RGB channels; the fixed above-water rock crop changes by only 0.002/255.
This is evidence of surface motion at a still camera, not a photorealism score. [Before cycle wrap](verified/horizon-wrap/t-599.97.png) /
[after cycle wrap](verified/horizon-wrap/t-0.03.png) sample the horizon across the 600 s cycle.

The two wrap samples differ by 2.81/255 mean absolute RGB in the open-water crop, with no visible one-frame horizon step.
