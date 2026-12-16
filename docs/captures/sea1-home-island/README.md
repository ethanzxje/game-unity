# Home island, solid timber and coastal stone — 2026-12-16

| Sea1 view | Before | Verified candidate | Inspect |
|---|---|---|---|
| S6 return view | [Before](before/S6_Back.xr.png) | [New](release-candidate/S6_Back.xr.png) | The house is raised on a full island with a tall ridge; the dock deck is now solid even at shallow seated height. |
| S9 close oblique | [Before](before/S9_HomeOblique.xr.png) | [New](release-candidate/S9_HomeOblique.xr.png) | The dock, carved stair, stone courses and part of the existing porch form one route; the house posts terminate in land. |
| S10 near the water | [Before](before/S10_HomeUnderside.xr.png) | [New](release-candidate/S10_HomeUnderside.xr.png) | End grain, underside, fascia, ladder, capped piles, and supports are physical geometry, not painted masks. |
| S4 mid-sea rocks | [Before](before/S4_Rocks.xr.png) | [New](release-candidate/S4_Rocks.xr.png) | Dry, legible fissures and local muted greens with a darker wet band. No yellow speckle map. |
| S2 lighthouse pier | [Before](before/S2_Jetty.xr.png) | [New](release-candidate/S2_Jetty.xr.png) | New solid pier and scene-only stone finish at the existing lighthouse. |

Both rows of evidence use the same named camera transforms, the same SunsetCool preset, and the same rendering wave
phase at 12 seconds. The intermediate `after` and `final` folders were rejected, including two images where a
targeted FBX import had not refreshed the edited rock shader. The verified output is **release-candidate**.
The Camera PNGs are same-pose mono reference images, not independent right-eye or hardware verification.

The S6 estimate added 12,966 triangles compared with the prior S6: 104,845 at the predicted LOD, once per mesh
renderer in either eye. Highest of these five: S2, 139,787, with 610,213 remaining to the 750k chapter ceiling.
See `release-candidate/mesh-budget.tsv`: this is not GPU time, occlusion, or per-eye/per-pass submissions.

Seven Sea1 EditMode tests and eleven Jetty-filtered tests passed. The latter include upper faces, underside faces
and outward end grain in both dock LODs and existing deck, ladder and bell checks. The five comparison views report
zero Unity console errors. Quest 72 Hz/stereo, thermal headroom, comfort and collision under hand-driven play are unverified.
