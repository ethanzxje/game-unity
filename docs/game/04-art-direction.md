# Art direction (art bible)

Status: Foundation → world look pass (2026-12-15, user: "make the world look alive"). The world is the **open sea with
seven lighthouses** of `01-concept.md` (decision log 2026-12-15: this doc follows the lighthouse concept; the karst
valley of the first draft is dropped). Water rules below stay as built.

## Style

Slightly stylized, painterly, readable: simplified shapes with soft gradients, not photoreal. An open, calm sea at
sunset: weathered stone lighthouses on small rocky islets, wooden jetties on piles, low rock outcrops and reefs breaking
the surface, mist at the waterline, a warm lamp as the only saturated light. **Cold before a light is lit, warm after**
(`01-concept.md`). Chosen for the Quest GPU and so puzzle objects read at 2–20 m. Real-world references (non-game):
North-Atlantic and Brittany lighthouses on rock, Vietnamese coastal islets (Côn Đảo, Hòn Khoai), and stylized painterly
seascapes from free-license (Commons) and CC0 (Met Open Access) collections, with URLs and licenses in
`12-references.md` (per-file license checked before any use beyond viewing; viewed, not downloaded; no screenshots of
other games as targets).

## World scale (VR, real metres, Y up, +Z forward)

The player is seated in the boat (eye 0.9 m above the water) or standing in the lamp room (eye 1.6 m above the floor).
Everything is built to its real size, never scaled to "read better"; readability comes from placement and silhouette.

| Thing | Size | Why it matters in VR |
|---|---|---|
| Rowboat | 3.42 × 1.40 m, gunwale ~0.45 m above the water | the frame the player sits in for 2 minutes |
| Jetty deck | top 0.5–0.6 m above the still water, 2 m wide, piles Ø 0.20–0.28 m, steps or a ladder at the boat end | at a seated eye of 0.9 m the deck is seen almost edge-on: its silhouette (piles, ladder, bollards, lamp post) must carry it |
| Lighthouse islet | 20–32 m across, rock 1.5–4 m above the water at the rim, shore boulders 0.5–2.5 m | the destination; it must read as rock from 116 m away (dark base, light tower) |
| Lighthouse tower | ~20–25 m to the lamp (model 20.4 m) | 116 m away it spans ~10° — the main landmark of the crossing |
| Sea rock outcrop | 4–8 m above the water for the tallest rock, 6–14 m across | middle-ground depth cue at 30–60 m |
| Reef | rocks 0.15–0.8 m above the water (under the 0.9 m seated eye), 6–8 m across (every rock within 4 m of the centre: the reef hint fires at 8 m) | must read as "steer around" at 15–25 m |
| Table / desk top | 0.72–0.80 m | standing reach; a top lower than 0.6 m reads as a toy |
| Lamp-room interior | Ø 4.4 m; standing eye ≥ 0.6 m from the lens glass | closer than ~0.5 m the eyes cannot converge comfortably |
| Distance bands from the route | near 10–25 m (detail), middle 30–60 m (shapes), far ≥ 100 m (silhouettes against fog) | depth reads from parallax between bands; the straight route keeps ≥ 5 m clear on each side |

## Rules

| Topic | Rule |
|---|---|
| Palette | water shallow `#71BCAC`, water deep `#266B6D` (one step lighter at the same hue and saturation, user request 2026-12-12; was `#5FB3A1` / `#1F5C5E`), cold sea shadow `#032141` and mist violet `#807CA8` (`03-content.md` §2, before a light is lit), sea stone `#8C8780` (wet base `#4E4B4A`, barnacle line `#B8B2A6`), lichen / moss `#6F8F4F`, weathered wood `#7A5A3C`, lighthouse lamp amber `#F2A541` / lamp yellow `#F4C66B` (accent = interactive light / goal), sky peach `#F6C9A8`, sky lavender `#B9A9D3`. Amber is reserved for lamps and things the player can use. No pure black or white. |
| Shapes | big readable silhouettes; rocks in layered, fractured blocks (one shared rock language for islet, outcrops and reef — never smooth blobs, never single faceted lumps); props chunky with bevels ≥ 1 cm (no raw boxes or primitives in view); detail at 1 m (boat, oars, puzzle props), simplified at 5 m, silhouette only at 20 m+ |
| Materials | URP Lit (Simple Lit where enough) and our shaders; roughness 0.5–0.9 for stone and wood, water the only glossy surface outdoors; glass and brass only in the lamp room; no visible texture repeat within 2 m (vary UV offset per board / rock) |
| Lighting | baked indirect + one realtime sun; light probes for boat, paddle, floating props; **one bake per chapter scene** in that chapter's time-of-day preset — the day advances only at the chapter change behind the 0.5 s fade, so one lightmap set is loaded at a time. Built (2026-12-15, `LightBakeBuilder`, last step of BuildAll): Intro (house shell) and LampRoom (room shell) — Baked Indirect, non-directional, 10 texels/m, ≤ 1024 maps (Intro 2, LampRoom 1), sun (+ lamp-room fill) Mixed, every story-switched light realtime, props and hands on a 1 m probe grid; Sea1 stays realtime sun + sky (open sea, nothing to bounce off). Quest pipeline asset on the Medium tier: MSAA 2x, shadows 25 m × 1 cascade (`RenderQualityBuilder`) |
| VFX | soft, small, no full-screen flashes (comfort); water splashes as small particles and ripple decals |
| UI art | see `06-ui-ux.md` |

## Chapter 1 visual pilot (2026-12-16)

The first Sea1 pilot used the then-active SunsetCool reflection instead of the RowingPool cubemap. Its contact map
used the placed stone and pier geometry, initially without a visible seabed or a current lane. Distant ripple energy moves to broader
roughness instead of high-contrast lines. Entry droplets originate on the physical water surface, pull ripples lean
with blade motion, and the wet blade sheds a few brief drops after exit. The original boat physics and radio are unchanged.

The chapter's believable wear comes from joined structure: dock braces that meet the piles, restrained tidal rock ledges,
and table stretchers that actually reach their legs. Chapter 1 gains an offshore masonry terrace without adding a
playable route. The player's first-person sleeves only draw with tracked, visible hands; the boat's seated body is visual
and hides when the player steps ashore. The memory's 360° still is an authored night view of the lamp room and the family.

After direct visual review, the Sea1 reflection was revised: one broad sky sample above the horizon transition,
nonparallel resolved optics anchored to the same water geometry, and narrow patches of wash at the rock contact.
The wave normals no longer tilt the sky sample into a bright stripe on each wave. The home and lighthouse both
have a prominent rock bank visible from seated head height; the clear dock and doorway silhouettes matter more
than a uniformly heroic cliff. Scene-specific textured facade fill only affects the Sea1 house.

Latest: the keeper's house sits on a rising offshore island and retaining shelf, not on isolated posts over the sea.
The Sea1 copy is set back and raised; a carved seven-riser quay and wooden rails join the old fixed dock to the house.
Pier boards and rail stock are solid with end grain and chamfers at both LODs. Sea1 rocks use slate with world-scale
bedding and cracks, tight photographic grain with geometric relief, and a local wet-band transition rather than
yellow lichen dots. Other scenes keep their original prefab finishes.

**LampRoom gallery:** steel and patinated brass no longer mirror the entire room as chrome; a low-resolution static
room cubemap restores the window/fixture context to the mirror. Thin, view-dependent glass reveals the lamp and
puts the strongest reflections on the prism edges without an opaque-camera copy. Existing v4 optical, collision
and puzzle poses stay in place. The wall shelf has visible forged supports and the furniture has local foot contacts.
The flame begins at the wick in the real ignition step; a warm point and prism response are kept local under the
cool-blue ambient in the room. The final beam still sweeps and the sea underneath the window keeps a separate shaped
blue body and golden-dawn reflections. The crossing and gallery now share one low, warm yellow sun (12.5° above
the water, azimuth 22.5° on the reference crossing and 270° in the tower frame). The Intro remains untouched. The incoming shaft
shares the same sun vector as the real mirror: turn the stand by its rim, land the spot on the wick and keep it there
for 2 s. Recaptured from the real pose and tested through controller grip; no gameplay rules changed. The existing voice
recordings were not edited, so one existing hint still says evening. See [golden dawn captures](../captures/sea1-golden-dawn/README.md).

## Chapter 1 — reference fishing coast (current)

From the original seated starting bearing, a working pile hamlet with two moored skiffs and an open,
wind-bent conifer arch frame the left side. A red-cap ivory tower, tiered limestone, keeper's cottage
and stepped landing frame the right. A red bell-shaped navigation buoy and a distant sail are scenic,
not usable items, audible guides, or obstructions. The playable route, dock and controls are unchanged.
Sea1 uses the original wooden boat and materials, without the prototype painted bow trim or rope.
Only the foredeck radio is hidden; the existing A-button hints and spatial narration still work.

The gold-lit clouds and cool shadows show the new morning palette. The sea uses the original golden-dawn
water optics and unchanged waves and wet blade, with only local shoreline maps and reflections rebaked
to fit the new cliffs. No optical kelp layer or reference-only sea tint. The dark red lantern roof does not imply a lit lens; only the player activating the actual mirror
and completing the lens enables the beacon. Ordinary windows and dock markers use smaller amber accents.
The tower room looks out on the same silhouette families in its local coordinates; the usual Intro is
unchanged. See [implementation and validation](../captures/sea1-reference-coast/README.md).

## Current finish: golden light and marine materials

The reference bay layout stays, but its surface treatment now distinguishes split rock faces,
wet tidal toes and individually branched conifers. The boat's geometry and plain gunwales are unchanged;
shore timbers and the boat's original hull have localized matte wood finishes with physically directed
grain. The visible radio is still absent on the boat and the A-button voice path still works.

The lower dawn is yellow against a pale blue zenith. Reflected sky and direct glint are treated
separately: broad reflections receive a sunless filtered probe while the real sun still drives
broken gold glints. Underwater visibility and the geometric waves, shoreline contact and oar behavior
are kept. Only the actual mirror alignment can ignite the wick. See the
[material studies and comparison notes](../captures/sea1-golden-materials/README.md).

## Water (Foundation priority)

**Sea1 water replacement (2026-12-16):** the table below describes the inherited RowingPool/legacy recipe, not active
Sea1. Sea1 keeps an authored metric submerged shelf, rough per-eye Fresnel, spectral absorption and separate
bottom/column/reflection response. It now has directional geometry swells, a sunlit graded sand cove, and broken
whitewater tied to an advancing/retreating waterline. The flat lagoon geometry, decorative white contour, opaque
shore and previous Sea1 sky palette are not requirements here. See [optics research](../agent/sea1-pelagic-research.md)
and [swell and shore research](../agent/sea1-swell-shore-research.md). Existing rowing and headset comfort are requirements.

**Coastal wildlife:** Sea1 shows gulls, agile fork-tailed terns, dark low-flying cormorants and one dolphin
at a time. Sightings are varied by a visit seed, with some at the start and others only as the boat advances. New
encounters must begin ahead of the bow and inside the tracked head's useful view, outside the interaction area. Birds
enter without scaling in midair, and some gulls flare, land on actual two-LOD rock tops, pause, then depart. A dolphin
can surface far to either side, at most once per eligible part of the route; its two wet contacts use the actual animated
waterline. The bell and beacon remain clear. No fish schools, collisions, new wildlife sound or forced camera moves.
Base silhouettes follow the [tern](https://www.allaboutbirds.org/guide/Common_Tern/id) and
[cormorant](https://www.allaboutbirds.org/guide/Double-crested_Cormorant/lifehistory) references; all models are original.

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
| SunsetCool (historical Sea1 look, 2026-12-15) | the Sunset sun (14°, west) a touch paler, shadow side cool | the Sunset sky and HDRI clouds kept; clouds slightly cooler, horizon unchanged | deeper and cooler (`#032141` toward the shadow side), glint path stays warm under the sun | fog 50–300 m in a violet-tinted horizon (`#807CA8` mixed in), so far rocks and lighthouses sit in mist |
| CoastalDay (archived alternate Sea1 look) | 48° maritime light | blue sky with same-look static reflection | sunny cove with pale sand and jade shallows | fog 47–280 m |
| Golden dawn (archived simpler-layout coast and LampRoom) | 12.5° warm-yellow sun; warm lit edges and blue ambient shade | pale blue overhead, cream and yellow near the sun; no stars | visible jade shelves and moving swash, aligned gold glint, separately baked harbour and room reflections | Sea1 60–355 m; gallery 76–415 m |
| Reference golden dawn (current Sea1 and LampRoom) | shared 12.5° warm yellow; pale gold on masonry, blue shadows | dense clouds with golden shoulders and blue-violet breaks | original golden-dawn optics; rebaked shore contacts, genuine swash and one sky lobe | Sea1 70–420 m; gallery 72–438 m |
| Coastal sunset / gallery (archived variant) | shared low sun 12.5°; warm direct light, cool shadows | copper glow at the disk, dusty peach near horizon and slate blue above; no stars/moon disk | original waves, visible shallow depth and wash retained; matching offline sky/harbour/window reflections | Sea1 58–330 m; gallery 75–390 m |
| Moonlit coast / gallery (archived variant) | 20° cool moon: coast azimuth 135°, west gallery window 270° in tower coordinates | slate/violet over water; subtle stars, one moon disk and cooler matching offline reflections | water keeps shore gradient, bed, foam and wave displacement; small amber dock lamps, main beacon off until the puzzle | Sea1 57–290 m, gallery 75–390 m |
| Warm after lighting (lamp room once lit, and the ending seen through its sea window) | same sun | sky unchanged | `LampRoomLighting` shifts the room fill and the sea from cold to amber (`#F4C66B`, `#B87936`) during the "light comes on" beat | the puzzle lighting beat still only changes the lamp room, not Sea1 |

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
| Lighthouse islet base + shore rocks (own, `IslandBase` + `IslandRim`) | LOD0 ≤ 24 k, LOD1 ≤ 8 k | 2 | the lighthouse pack's tiling `LH_Rock` (2048) + one lichen/wet tint by vertex colour | tiling | ASTC |
| Jetty / home jetty (own) | ≤ 3 k / ≤ 2 k | 2 | `LH_Wood` tiling; the lighthouse jetty's bell is a second mesh in `LH_Iron` (one more draw call, the bell the player steers by) | tiling | ASTC |
| Sea rock outcrop (own, ×3) + reef + islet rim | outcrop ≤ 12 k, reef ≤ 6 k, rim ≤ 16 k (LOD1 40 %) | 2 | ONE shared 4K atlas `SR_Rock`: sculpted HIGH baked to LOW, photo rock `rock_face_03` + `mossy_rock` (Poly Haven, CC0) box-projected in the bake, pulled to sea-stone grey, wet base / barnacle band by height | baked atlas | ASTC (4K only for this set) |
| Lamp-room furniture (own: stands, lens table) | ≤ 1.5 k each | 1 | `LR_TableWood` / the room's materials | tiling | ASTC |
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

### Chapter 1 views (2026-12-15, world look pass)

Captured in the XR Simulator by `capture-xr.sh` at `CaptureView_*` transforms the builders place; before/after in
`docs/captures/world-look/{before,after}/`; `art-reviewer` scores each against this doc. Seated eye = 0.9 m above the
water, standing eye = 1.6 m above the floor.

| View | Scene | Camera | Checks |
|---|---|---|---|
| S1_Start | Sea1 | seated at the start, facing lighthouse 1 (116 m) | horizon, fog, depth bands (near / middle / far), lighthouse silhouette |
| S2_Jetty | Sea1 | seated 8.5 m before the jetty tip | islet reads as rock, jetty silhouette, shore contact (no hard line where rock meets water) |
| S3_Midway | Sea1 | seated 45 m along the route (10 m before the reef), facing the lighthouse | reef at 6 m left reads as "steer around", outcrops as middle ground |
| S4_Rocks | Sea1 | seated 12 m from outcrop B, facing it | rock shape language, waterline contact, scale against the boat |
| S5_Sun | Sea1 | seated at the start, facing the sun (west) | glint, no blinding flat blob, no banding in sky and fog |
| S6_Back | Sea1 | seated at the start, looking back at the home jetty | home jetty and the father's stilt house read as a grounded place behind the island shelf |
| S14–S17 | Sea1 | 0.34 m route skim, 0.44 m quay gauge, 0.77 m sand pocket, 0.60 m oblique crest | actual swell occlusion, rising/retreating waterline against solid pilings, three-zone water colour, broken swash |
| L1_Lamp…L4_MusicBox | LampRoom | standing at the stand (r 1.2 m) | props at real size, no primitives, glass and brass read as materials, nothing overlapping |
| L5_Window | LampRoom | standing at the stand, facing the sea window | the sea seen through the glass is real water, not a flat plane |
| Intro_Porch / Intro_Room / Intro_Crack | Intro | the cut-scene viewpoints | nothing within 0.5 m of the eye, props at real size, no stretched textures or stiff cloth |
