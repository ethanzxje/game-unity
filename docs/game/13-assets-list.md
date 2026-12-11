# Assets list

Every model, texture, material, sound, music cue, font and VFX the game ships. Status: `todo` → `greybox` → `wip` →
`final`. `docs_check.py` (DC003) fails when a `todo` asset is already used by a built scene or prefab. The Polish gate (`assets-final`) needs
every row `final` with a license.

| Asset | Type | Used in | Source | License | Status |
|---|---|---|---|---|---|
| `Rowboat` | model | player boat visual (`Rowboat_Visual.prefab`, LOD group), `RowBoat_Quest3` 3.3 × 1.4 × 0.72 m unscaled, oars `Oar_L`/`Oar_R` = the player's oars (decision log 2026-12-12): LOD0 ~6.7 k, LOD1 ~3.3 k, LOD2 ~1.4 k tris (incl. 2 oars), 1 material `RB_Atlas` 2048 (Albedo, Normal, MetallicSmoothness, ASTC), `Radio_Socket` in a wooden box | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/RowBoat/` | own (user) | wip (imported, measuring on Quest) |
| `Rowboat_HullProxy` | model (physics proxy) | player boat physics, track A (readable mesh, 158 tris) | generated from `Rowboat.fbx` by `Art/blender/hull_proxy.py` (Blender 5.3) | own (user) | wip |
| `Lighthouse` | model | far beacon (`Beacon_Lighthouse.prefab`, LOD group): island ~31 × 20 m, tower 12 m, ~20.4 m total, door +Z, LOD0 ~33 k / LOD1 ~15 k / LOD2 ~7.5 k tris, 13 materials (tiling 1024, rock 2048), 1 transparent `LH_Glass` (24 tris), `Lens` + `Beacon` nodes | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/LightHouse/` | own (user) | wip (imported, measuring on Quest) |
| `Lamp Room` | model | own scene `LampRoom` (entered from the lighthouse dock through a fade, loaded by GameFlow, Story phase): interior Ø 3.6 m, dome ~3.6 m, ~46 k tris, no LODs, 12 materials, `LR_Glass` + `LR_LensGlass` (starts opaque), props (logbook, oil can, matchbox, 3 spare lenses), `MusicBox_Socket`, `Spawn_Point`; supersedes the auto-decimated child of `Beacon_Lighthouse` | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/LampRoom/` | own (user) | wip (imported, measuring on Quest) |
| `Fresnel_Lenses` | model | part of `LampRoom_Quest3`: Fresnel lens 2.0 m tall Ø 1.5 m (+ 3 spare lenses as props); the old separate auto-decimated lenses are superseded | in the `LampRoom_Quest3` pack | own (user) | wip (imported with LampRoom, measuring on Quest) |
| `Radio` | model | on the boat in `Radio_Socket`, placed unscaled: 6.4 × 2.9 × 10 cm body (~17 cm with antenna), ~1.2 k tris (body LOD 860 / 430 / 214), `RD_Atlas` 1024 + `RD_Screen` + `RD_LED` | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/Radio/` | own (user) | wip (imported, measuring on Quest) |
| `MusicBox` | model | prop in `LampRoom`'s `MusicBox_Socket`: ~22 cm, LOD0 9.9 k / LOD1 4.9 k / LOD2 2.0 k tris, 1 material `MB_Atlas` 2048, lid with `LidOpen` clip, winding key, cylinder | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/MusicBox/` | own (user) | wip (imported, measuring on Quest) |
| `WoodHouse` | model | landmark in `RowingPool` (`WoodHouse.prefab`, north-west shallows): stilt house 6.8 × 4.6 m, floor 1.90 m above the water, roof 6.7 m, dock + stairs toward +Z, door (closed, static), 2 warm point lights without shadows, `WH_Spawn_Point`; LOD0 6.0 k / LOD1 4.2 k / LOD2 2.2 k tris, 21 draws at LOD0, 16 materials (tiling 1024, ASTC), 1 transparent `WH_Glass` (20 tris), emissive `WH_LampGlow`; MeshColliders from LOD2 (house, dock) | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/WoodHouse/` | own (user) | wip (imported, measuring on Quest) |
| `FloorCrack` | model | inside `WoodHouse.prefab`: 1.28 × 1.28 m floor panel in 4 stages on one pivot (`FC_Floor_Normal` 12 tris shown; `FC_Floor_Crack1/2/3` 1.1 k / 1.5 k / 1.6 k tris hidden), same BoxCollider each; replaces the house's own two floor panels; materials `WH_Floor` (WoodHouse's), `FC_RawWood`, `FC_CrackDark`; stage switching is gameplay work | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/FloorCrack/` | own (user) | wip (imported) |
| `Ship1` | model | landmark in `RowingPool` (`Ship1.prefab`, moored north-east): ~12 m wooden sailboat, origin on the waterline, mast 13.7 m, draft 1.6 m, bow +Z, static (boom/rudder pivots kept for later); LOD0 18.0 k / LOD1 9.5 k / LOD2 2.8 k tris, 17 draws at LOD0, 11 materials, no transparency, `SH_Sail` double-sided; MeshCollider from the LOD2 hull | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/Ship1/` | own (user) | wip (imported, measuring on Quest) |
| `FresnelLens` | model | props `FresnelLens_L` / `_M` / `_S`.prefab (Ø 40 / 24 / 13 cm, pivot on the flat base), not placed yet: LOD0 8.8 k / 5.6 k / 1.6 k tris, 1 material `FL_Glass` (opaque, high smoothness), convex MeshCollider from LOD2, no Rigidbody yet; swapping them for `LampRoom`'s spare lenses needs a budget decision (11-open-questions) | modeler Quest3 pack (own work of the user's team), imported to `Assets/_Game/Art/Models/Quest3/FresnelLens/` | own (user) | wip (imported) |
| `Sky_Sunset` | texture (HDRI, source only) | source of `Sky_CloudMask` (`tools/art/cloud_mask.py`); no material uses it, so it is not in the build | `Sunset.exr` of *Stylized Skyboxes (Free)*, Staggart Creations, copied from the user's RowingGame project (`Packages/xyz.staggartcreations.skyboxes`) as `Art/Textures/Sky/Sky_Sunset.exr` | Unity Asset Store EULA (user's licence; not for redistribution in other Asset Store packages, not for AI training content) | wip |
| `Sky_CloudMask` | texture (lat-long PNG → cubemap, generated) | `M_Sky` cloud layer: R = density, G = local shading, relit per preset (1024² per face, linear, ASTC 6×6 on Android, no mips; `SkyBuilder.CloudMask`) | generated from `Sky_Sunset` by `tools/art/cloud_mask.py` (painted sun patched over) | derived from the Stylized Skyboxes pack (Asset Store EULA) | wip |
| `M_Sky` + `MyVrGame/SkyGradient` | material + shader | skybox of every content scene: gradient, belt of Venus, relit cloud mask, sun/moon disk + glow + halo, stars (`_STARS`), dither; 1 cube sample | started as the RowingGame port; time-of-day rewrite `SkyBuilder` + `TimeOfDayBuilder` | own (user) | wip |
| `SkyReflection_<Preset>` (Dawn, Morning, Afternoon, Night) | texture (cubemap, generated, `Art/Textures/Sky/`) | environment reflection (water sky reflection) of the preset, 128² LDR, sky only so one per preset for every scene | baked from `M_Sky` by `TimeOfDayBuilder.BakeReflections` | own (generated) | wip |
| `TOD_Dawn` / `TOD_Morning` / `TOD_Afternoon` / `TOD_Night` | data (`TimeOfDayPreset`, `Data/Environment/`) | one look per chapter; `RowingPool` uses Afternoon | `TimeOfDayBuilder` (values from 04-art-direction "Mood per time of day") | own | wip |

## 360° videos

Assets for the two pre-rendered 360° videos described in `15-video-360.md`. Rows marked **render only** are used to
render the videos in Unity and never ship in the build; only the two `.mp4` files and the playback assets do.

### Video assets: shared

| Asset | Type | Used in | Source | License | Status |
|---|---|---|---|---|---|
| `Video_Intro360` | video (`Assets/StreamingAssets/Video/intro_360.mp4`) | intro, 48 s, 3840 × 1920, 30 fps, H.265 ~20 Mbit/s, no audio track, ~120 MB | rendered from the `Render_Intro360` scene with Unity Recorder (360 View), encoded to H.265 | own | todo |
| `Video_Memory360` | video (`Assets/StreamingAssets/Video/memory_360.mp4`) | the father's memory, 25 s, same format, ~65 MB | rendered from the `Render_Memory360` scene with Unity Recorder (360 View), encoded to H.265 | own | todo |
| `RT_Video360` | render texture | `VideoPlayer` target in `Intro360` and `Memory360`, 3840 × 1920 | own (builder) | own | todo |
| `M_Skybox360` | material (Skybox/Panoramic, equirectangular, 360°, mono) | shows `RT_Video360` as the skybox while a video plays | own (builder) | own | todo |
| `TOD_Afternoon`, `TOD_Night` | data (existing presets) | sunset light of the intro render scene; night light of the memory render scene | existing rows above | own | wip |

### Video assets: intro

| Asset | Type | Used in | Source | License | Status |
|---|---|---|---|---|---|
| `House_Exterior` | model, render only | shot 1: the father's house porch, facade and the home jetty seen from the porch | modelled by the team (Rose), low-poly, art style of `04-art-direction.md` | own (user) | todo |
| `FatherRoom` | model, render only | shots 2–3: the father's room (desk, chair, window with a sea view, wooden floorboards) | modelled by the team (Rose) | own (user) | todo |
| `FloorCrack` | model + animation, render only, optional | shot 3: a crack running across the floorboards | modelled by the team (Rose) | own (user) | todo |
| `Hands_Child` | model + animation, render only | shot 2: the child's hands picking up the radio and pressing a button, first person | modelled by the team (Rose) | own (user) | todo |
| `Lighthouse` ×7 | model (existing) | shot 1: the 7 dark lighthouses on the horizon; shot 2: seen through the window | existing row above | own (user) | wip |
| `Rowboat` | model (existing) | shot 1: the boat at the home jetty | existing row above | own (user) | wip |
| `Radio` | model (existing) | shot 2: on the desk, picked up by the child's hands | existing row above | own (user) | wip |
| `Music_Intro` | music | intro, 48 s, continues into scene 2 | <https://opengameart.org/content/fouler-lhorizon> | CC0 | todo |
| `SFX_Waves` | sound (loop) | intro ambience | <https://freesound.org/people/SamsterBirdies/sounds/578524/> | CC0 | todo |
| `SFX_Wind` | sound (loop) | intro ambience, soft sunset wind | <https://opengameart.org/content/wind> | CC0 | todo |
| `SFX_RadioClick` | sound | 0:13, the radio button | <https://kenney.nl/assets/ui-audio> (one file of the pack) | CC0 | todo |
| `SFX_RadioStatic` | sound (loop) | 0:13–0:15, before the father's lines | <https://opengameart.org/node/140843> | CC0 | todo |
| `VO_Intro_01`–`VO_Intro_03` | voice | the father's 3 lines, 0:15–0:38, 3D at the radio | Vietnamese text-to-speech, older male voice | per the TTS provider's terms | todo |
| `SFX_WoodCrack` | sound, optional | 0:40–0:44, the floor crack | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> (one file of the pack) | CC0 | todo |
| `SFX_JumpThud`, `SFX_WoodCreak` | sound | 0:44.5–0:48, the jump into the boat | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> (files of the pack) | CC0 | todo |

### Video assets: father memory

| Asset | Type | Used in | Source | License | Status |
|---|---|---|---|---|---|
| `Lamp Room` (night dressing) | model (existing), render only copy | the lamp room at night, lit warm; camera at the present stool position | existing row above | own (user) | wip |
| `Father_Figure` | model, posed, render only | the father on a low bench 0.8 m to the right of the camera | modelled by the team (Rose), low-poly, posed and still | own (user) | todo |
| `Child_Figure` | model, posed, render only | the five-year-old child on the father's lap | modelled by the team (Rose), low-poly, posed and still | own (user) | todo |
| `Bench_Low` | model, render only | the father's low bench | modelled by the team (Rose) | own (user) | todo |
| `MusicBox` | model (existing) | on the bench beside the father | existing row above | own (user) | wip |
| `Lighthouse` ×7 (lit) | model (existing) | the 7 lighthouses burning on the horizon through the sea-facing window | existing row above | own (user) | wip |
| Music_MusicBox | music (loop) | the music box tune under the whole memory, continuing from scene 7 | <https://opengameart.org/node/136996> (one file of the pack) | CC0 | todo |
| `SFX_Waves` | sound (loop) | a quiet, distant night sea | intro row above | CC0 | todo |
| `VO_Memory_01` | voice | the father's narration, 0:01–0:24, 3D at the father figure | Vietnamese text-to-speech, older male voice | per the TTS provider's terms | todo |
