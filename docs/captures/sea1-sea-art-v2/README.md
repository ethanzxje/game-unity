# Sea1 — realism follow-up (2026-12-16)

| View | Prior pass | Current revision | What is worth inspecting |
|---|---|---|---|
| S2_Jetty | [Before](diagnostic/S2_Jetty.current.xr.png) | [After](final/S2_Jetty.xr.png) | The bright horizontal comb is much weaker; the darker bedrock shelf is visible while the entrance and jetty stay readable. |
| S6_Back | [Before](diagnostic/S6_Back.current.xr.png) | [After](final/S6_Back.xr.png) | A planted, irregular tidal bank and warmer facade/stronger window material near the house, not a second realtime light. |
| S5_Sun | [Before](diagnostic/S5_Sun.current.xr.png) | [After](final/S5_Sun.xr.png) | The warm glint follows the sunset instead of dominating the rest of the water. |

The XR Game view is a simulator view, and the paired camera image is a mono reference, not proof of both Quest eyes.
The poses and sunset preset are the same; the prior material dial-outs share their own frozen wave phase, and the final run
explicitly set the water render override to 12 seconds. The precise earlier phase was not logged.

Diagnostic: at S2, disabling only the direct sun glint leaves the XR PNG hash unchanged. Disabling reflections removes the
bright stripes but leaves weaker darkness bands. Controlled change: Sea1-specific rough sky lobe and optical normals,
two original Blender headlands, contact mapped from 8,863 shoreline intersections, local facade finish. No new
collision, force, current, input, camera or radio behavior.

| View | Estimated triangles, counted once per rendered object at predicted LOD in either eye |
|---|---:|
| S2_Jetty | 137,651 |
| S6_Back | 91,879 |
| S5_Sun | 91,403 |

This is a subset of Chapter 1 and an Editor estimate that excludes occlusion and pass/eye repeats. It is not the GPU
triangle submission count (see [capture profiler](final/stats.txt)) or evidence of standalone 72 Hz. Quest frame timings,
thermal, stereo, close-turn mesh clearance and live rowing are pending.
