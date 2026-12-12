# Art direction (art bible)

Status: Foundation — world look and **water first**; props, characters of the world and VFX details grow in later
phases.

## Style

Slightly stylized, painterly, readable: simplified shapes with soft gradients, not photoreal. A flooded karst valley:
limestone towers rising out of jade water, mist at the waterline, warm lantern light. Chosen for the Quest GPU and so
puzzle objects read at 2–20 m. Scale is real (meters, Y up, +Z forward): boat 3.0 m, eye 0.9 m above water, channels
4–10 m, cliffs 50–150 m. Real-world references (non-game): karst landscapes of Ha Long Bay, the Li River at Guilin and
Tràng An, and stylized painterly landscape / water from free-license (Commons) and CC0 (Met Open Access) collections, with URLs and licenses in
`12-references.md` (per-file license checked before any use beyond viewing; viewed, not downloaded; no screenshots of other games as targets).

## Rules

| Topic | Rule |
|---|---|
| Palette | water shallow `#71BCAC`, water deep `#266B6D` (one step lighter at the same hue and saturation, user request 2026-12-12; was `#5FB3A1` / `#1F5C5E`), limestone `#CFCBC0` (shadow side `#8E8A83`), moss `#6F8F4F`, weathered wood `#7A5A3C`, lantern amber `#F2A541` (accent = interactive light / goal), sky peach `#F6C9A8`, sky lavender `#B9A9D3`. Amber is reserved for lanterns and things the player can use. No pure black or white. |
| Shapes | big readable silhouettes; towers with vertical strata and rounded tops; props chunky with bevels ≥ 1 cm; detail at 1 m (boat, paddle, gates), simplified at 5 m, silhouette only at 20 m+ |
| Materials | URP Lit (Simple Lit where enough) and our shaders; roughness 0.5–0.9 for stone and wood, water the only glossy surface |
| Lighting | baked indirect + one realtime sun; light probes for boat, paddle, floating props; **one bake per chapter scene** in that chapter's time-of-day preset — the day advances only at the chapter change behind the 0.5 s fade, so one lightmap set is loaded at a time |
| VFX | soft, small, no full-screen flashes (comfort); water splashes as small particles and ripple decals |
| UI art | see `06-ui-ux.md` |

## Water (Foundation priority)

| Aspect | Rule | Numbers (starting point) |
|---|---|---|
| Surface motion | calm lagoon: sum-of-waves (Gerstner) small chop + two looping ripple cascades baked from a capillary-gravity spectrum (each wave moves at its own phase speed, ω² = g·k + (σ/ρ)·k³), interpolated between two frames; cascades rotated 37° against each other with a non-integer tile ratio (no rows / columns of repeats); a ~17 m macro layer only modulates ripple strength and roughness (calm / rippled wind patches) and adds a small slope — no UV warping (it made marble swirls); no swell | cascade A 0.25–2 m on a 5.3 m tile (128² × 96 frames, 6 s loop), B 3–25 cm on a 1.37 m tile (256² × 48 frames, 1.5 s loop), both ASTC 4×4, 6.3 MB; phase speed 5 cm 0.30 m/s, 20 cm 0.56 m/s, 1 m 1.25 m/s (quantised ≤ 15 % so every loop divides 600 s); Cox–Munk light wind: total mean-square slope ≈ 0.0105 (0.008–0.013), RMS ≈ 0.071 per axis, along-wind slightly larger, calm patches 2.8× lower; Gerstner 3–4 components, amplitude ≤ 0.04 m, wavelength 0.6–3 m; components ≥ 1.5 m long ≤ 0.005 m each (the boat at rest follows them: yaw in view, `02-gameplay.md`) |
| Physics parity | the same `WaveSet` drives the shader and the CPU `WaveSampler` (kit `vr-environment`); shared time wrapped at 600 s (all periods divide it) | parity error ≤ 5 mm with 2 inverse (fixed-point) iterations |
| Water mesh | camera-centred radial / clipmap mesh, vertex spacing within 10 m per tier (Low 0.22 m, Medium and High 0.15 m), coarser beyond, flat far rings | ≤ 40 k triangles (Low ≤ 25 k), `09-performance.md` Quality tiers |
| Color | water body = per-channel Beer–Lambert over the baked depth (`WaterLevel` − bed height; level is a per-basin uniform so sluices can change it; no depth texture on Quest): transmittance exp(−k·path), path = depth / cos(refracted view angle) + depth; in-scatter = deep jade; every body colour × the actual irradiance (sun × sin elevation + ambient), so the water goes dark at night and warm at low sun; the body is a volume — no per-ripple-facet shading (it read as candy) | k = (1.5, 0.6, 0.95) 1/m; shallow `#71BCAC` at 0.3 m (view cos 0.5), deep `#266B6D` beyond ~3 m (user request 2026-12-12: one step lighter, same hue and saturation) |
| Clarity | `RowingPool` (open sea, 2026-12-12): no visible bed, baked depth 30 m everywhere → body fully deep colour, no shallows, no caustics. Scenes with a shore: the real bed shows through with weight = mean transmittance (alpha = 1 − that, premultiplied blend), only in the first ~1–2 m; texture caustics on the bed in the shallows (`MyVrGame/LagoonBed`: one tileable network sampled twice, min(), fading with depth) | bed visibility > 0.3 at 0.5 m, < 0.1 at 2 m, ~0 at 4 m; caustics gone by 2.5 m |
| Reflection | baked world cubemap (cliffs + sky, 256², captured at the lagoon centre at the water level) on the water material, box-projected; rough-surface Fresnel (Bruneton 2010) on the geometric + macro normal (no Fresnel spikes from ripple normals); mip from the unresolved slope, plus a 3-tap vertical smear along the view (Low tier: 1 tap); sub-pixel ripples move from the normal into roughness (total slope variance constant); fallback without the cubemap: the scene's environment reflection | Fresnel 2 % straight down, ~2–10 % within 5 m of the boat, ~20 % at 3 m, ~50 % at 8 m, < 90 % far (rough); no planar reflections, no SSR on Quest |
| Specular | sun glint only (no extra sky sheen): GGX on the detailed normal with roughness from the unresolved slope — many small irregular sparkles near, a wider glitter path far; soft shoulder, never flat white blobs; weaker with a high sun | soft peak 0.5 LDR, intensity 0.6; full up to 30° sun elevation, 40 % at 60° |
| Currents | readable before entering, from the seated eye (V3): flow-map scrolled normals + light foam streaks + drifting leaf/foam markers on the surface, **plus upright cues** (decision log 2026-12-11): reed clumps on both lane edges leaning and swaying downstream, a floating rope of small buoys anchored upstream and bowed downstream, white water around an upstream post or rock | foam streak and marker speed = current speed; reed lean 10–25° ∝ current speed; reed clumps every 3–5 m along each edge, 0.8–1.5 m tall; rope bow ≥ 1 m over 10 m; V3 passes when the lane edges and flow direction read at 10–25 m in the XR eye |
| Paddle interaction | ring ripple where the blade enters, swirl while it pulls, drips when lifted; small V wake behind the boat above 1 m/s | ripples fade in 1.5 s |
| Edges | soft shore line from a baked shore mask (bed height near the level) + vertex-painted foam on rocks; floating props get a ripple decal instead of intersection foam (no depth texture) | foam band 0.2–0.5 m, at most 50 % opacity, muted off-white `#DDD8CB` (never a white stripe) |
| Mist | low height fog at the waterline, thicker at dawn; lantern and beacon glow have fog influence ≤ 20 % so beacons read at 300 m | fog color matches the sky's horizon color per preset |

## Mood per time of day

| Preset | Sun | Sky | Water | Mist |
|---|---|---|---|---|
| Dawn (tutorial) | low, cold, soft | pale lavender → peach | muted teal, low contrast | fog end 60 m |
| Morning (ch. 1) | mid, neutral | clear pale blue, thin haze | clear jade, visible shallows | fog end 250 m |
| Afternoon (ch. 2) | low, warm golden | peach, long shadows | warm glints, darker deep | fog end 400 m |
| Dusk → night (ch. 3) | set / moon | lavender → deep blue, stars | dark, lantern reflections | fog end 150 m, denser in caves |
| Sunset (`RowingPool`, RowingGame's "calm dusk", 2026-12-12) | 14°, west, `#FFE2B8` 1.0, glow + halo, no drawn disk | `#7E8DB8` → `#F4C9A6`, the "Sunset" HDRI as the cloud layer (tint `#FFF4F0`, 0.8, exposure 0.9, saturation 0.7, fade 0.08) | open sea, deep jade | fog 60–320 m |

## Asset specs (Quest 3 — numbers from `09-performance.md`)

| Asset type | Tris (LOD0) | LODs | Texture size | Texel density | Format |
|---|---|---|---|---|---|
| Rowboat (player boat, user model `RowBoat_Quest3`) | LOD0 ≤ 7 k (delivered ~6.7 k), LOD1 ~3.3 k, LOD2 ~1.4 k | 3 | `RB_Atlas` 2048, PBR URP Lit (Albedo, Normal, MetallicSmoothness) | atlas | ASTC; used unscaled (3.3 × 1.4 × 0.72 m), oars visible and driven by the oar physics (decision log 2026-12-12) |
| Paddle | ≤ 1.5 k | 1 | 512² | ~512 px/m | ASTC |
| Interactive props (gate, wheel, lantern, crate) | 1–3 k | 2 | 512² | ~256 px/m | ASTC |
| Karst tower / cliff | 2–8 k | 3 + impostor beyond 200 m | 1024² tiling + trim | tiling | ASTC |
| Lighthouse (beacon, user model `LightHouse_Quest3`) | LOD0 ≤ 35 k (delivered ~33 k), LOD1 ≤ 16 k (~15 k), LOD2 ≤ 8 k (~7.5 k) (+ impostor beyond 200 m, later) | 3 | tiling 1024, rock 2048, 13 materials, PBR URP Lit; one transparent `LH_Glass` (24 tris) | tiling | ASTC; island ~31 × 20 m, ~20.4 m total; GPU ms unmeasured ([Quest] pass) |
| Lamp Room (own scene `LampRoom`, incl. Fresnel lens) | ≤ 48 k (delivered v3 ~47 k), only the interior on screen | 1 (no LODs) | 12 materials, tiling PBR URP Lit; `LR_Glass` + `LR_LensGlass` (starts opaque, high smoothness) | tiling | ASTC; v3 Ø 4.4 m, lens 2.0 m tall Ø 1.5 m (our `PuzzleLens` replaces it); GPU ms unmeasured ([Quest] pass) |
| Radio (on the boat) | ~1.2 k (body LOD 860 / 430 / 214) | 3 | `RD_Atlas` 1024 + `RD_Screen` + `RD_LED` | atlas | ASTC; placed unscaled at `Radio_Socket` |
| MusicBox (LampRoom prop) | LOD0 ≤ 10 k, LOD1 ≤ 5 k, LOD2 ≤ 2 k | 3 | `MB_Atlas` 2048 | atlas | ASTC; ~22 cm, `LidOpen` clip |
| Plants / clutter | ≤ 500 | 1–2 | atlas 1024² | — | ASTC, alpha-tested sparingly |

### Hero assets (the user's own models)

Decision log 2026-12-11 and 2026-12-12 (`README.md`): the user's models are now the textured Quest3 packs (PBR atlases / tiling, URP Lit, no longer vertex colour; palette above stays the colour guide).

| Model | Role | Rules |
|---|---|---|
| Rowboat | the player's boat, unscaled 3.3 × 1.4 m (decision log 2026-12-12); its two oars `Oar_L`/`Oar_R` are the player's oars, visible and driven by the oar physics, pinned at their oarlocks; the Radio sits at `Radio_Socket`, unscaled | hull physics proxy stays separate from the visual mesh; weathered wood `#7A5A3C` |
| Lighthouse (far) + LampRoom scene (interior, Fresnel lens, MusicBox) | the end-of-chapter beacon, relit at the chapter end; one Lighthouse model reused in every chapter (starting point; a variant per chapter only if the art pass wants it) | tower body limestone-neutral; the lamp glass (amber `#F2A541`) is the **warmest, most saturated point of the view** |

Beacon visibility (acceptance, view V6): the beacon glow uses the fog factor `min(fog, 0.2)` (at most 20 % fog, fixed in
the glow shader). At 300 m, in all four presets (Mood table), the lamp glass (or its glow halo) subtends ≥ 0.5° (≈ 2.6 m
wide at 300 m) and has a luminance contrast ≥ 3:1 against the fog color behind it. A darker rim / halo around the glow
keeps the contrast at dawn and in thick fog. Relighting staging: `03-content.md`.

## Visual eval views

Fixed views in `RowingPool` (later `Sandbox`), captured before/after each water or look pass into
`docs/captures/<pass>/`; `art-reviewer` scores them against the rules above.

| View | Camera | Checks |
|---|---|---|
| V1 forward | seated eye 0.9 m, looking ahead along the boat | horizon, fog match, water gradient, readability at 5–20 m |
| V2 over the side | looking down 45° over the gunwale | shallows clarity, normals, paddle ripple |
| V3 current lane | 10 m before the current's edge ramp, looking at it; captured per quality tier | current readable ≥ 10 m before the 5 m ramp starts (`07-comfort.md`); flow normals + foam streaks visible in Low |
| V4 low sun | facing the sun across water | glint not blinding, no banding |
| V5 shore / rock | 3 m from a rock wall | shore foam, no hard intersection |
| V6 beacon at 300 m | on the water 300 m from the Lighthouse, once per preset (4) | lamp glass ≥ 0.5° and ≥ 3:1 against the fog color, glow fog factor ≤ 0.2 |
