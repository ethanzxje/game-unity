# Assets list

Every model, texture, material, sound, music cue, font and VFX the game ships. Status: `todo` → `greybox` → `wip` →
`final`. `docs_check.py` (DC003) fails when a `todo` asset is already used by a built scene or prefab. The Polish gate (`assets-final`) needs
every row `final` with a license.

| Asset | Type | Used in | Source | License | Status |
|---|---|---|---|---|---|
| `Rowboat` | model | player boat (visual hull, `Rowboat_Visual.prefab`, LOD group): LOD0 4.8 k, LOD1 1.5 k tris | `Art/models/Rowboat.fbx` (Blender 5.3, user); game LODs `Art/models/export/Rowboat_lods.fbx` via `Art/blender/decimate_lods.py` (no oars/oarlocks; radio kept) | own (user) | wip (auto-decimated, no textures yet; user will narrow the hull) |
| `Rowboat_HullProxy` | model (physics proxy) | player boat physics, track A (readable mesh, 158 tris) | generated from `Rowboat.fbx` by `Art/blender/hull_proxy.py` (Blender 5.3) | own (user) | wip |
| `Lighthouse` | model | Sandbox + chapter ends, far beacon (`Beacon_Lighthouse.prefab`, LOD group): LOD0 7.8 k, LOD1 2.9 k, LOD2 1.0 k tris | `Art/models/Lighthouse.fbx` (Blender 5.3, user); game LODs `export/Lighthouse_lods.fbx` | own (user) | wip (auto-decimated, no textures yet) |
| `Lamp Room` | model | beacon close-up interior (inactive child of `Beacon_Lighthouse.prefab`, Story phase): 7.8 k tris | `Art/models/Lamp Room.fbx` (Blender 5.3, user); game copy `export/LampRoom_lods.fbx` | own (user) | wip (auto-decimated, no textures yet) |
| `Fresnel_Lenses` | model | beacon close-up lenses (inactive child of `Beacon_Lighthouse.prefab`): large 2.9 k, medium 1.0 k, small 1.0 k tris | `Art/models/Fresnel_Lenses.fbx` (Blender 5.3, user); game copy `export/FresnelLenses_lods.fbx` | own (user) | wip (auto-decimated, no textures yet) |
| `Sky_Sunset` | texture (HDRI cubemap) | `M_Sky` cloud layer, `RowingPool` (1024² per face, ASTC 6×6 on Android, no mips; `SkyBuilder.CloudCube`) | `Sunset.exr` of *Stylized Skyboxes (Free)*, Staggart Creations, copied from the user's RowingGame project (`Packages/xyz.staggartcreations.skyboxes`) as `Art/Textures/Sky/Sky_Sunset.exr` | Unity Asset Store EULA (user's licence; not for redistribution in other Asset Store packages, not for AI training content) | wip |
| `M_Sky` + `MyVrGame/SkyGradient` | material + shader | skybox of `RowingPool`: gradient + sun glow/halo + cloud layer, 1 cube sample | ported from the user's RowingGame (`RowingGame/SkyGradient`, region 1 "calm dusk"), `SkyBuilder` | own (user) | wip |
| `SkyReflection_RowingPool` | texture (cubemap, generated, `Art/Textures/Sky/`) | scene environment reflection of `RowingPool` (water sky reflection), 128² LDR | baked from `M_Sky` by `SkyBuilder.BuildReflection` | own (generated) | wip |
