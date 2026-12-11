# Art direction (art bible)

Status: Foundation — world look and **water first**; props, characters of the world and VFX details grow in later
phases.

## Style

Slightly stylized, painterly, readable: simplified shapes with soft gradients, not photoreal. A flooded karst valley:
limestone towers rising out of jade water, mist at the waterline, warm lantern light. Chosen for the Quest GPU and so
puzzle objects read at 2–20 m. Scale is real (meters, Y up, +Z forward): boat 3.0 m, eye 0.9 m above water, channels
4–10 m, cliffs 50–150 m. Reference images: to be collected (license in `12-references.md`) — general karst landscapes
and stylized water, no screenshots of other games as targets.

## Rules

| Topic | Rule |
|---|---|
| Palette | water shallow `#5FB3A1`, water deep `#1F5C5E`, limestone `#CFCBC0` (shadow side `#8E8A83`), moss `#6F8F4F`, weathered wood `#7A5A3C`, lantern amber `#F2A541` (accent = interactive light / goal), sky peach `#F6C9A8`, sky lavender `#B9A9D3`. Amber is reserved for lanterns and things the player can use. No pure black or white. |
| Shapes | big readable silhouettes; towers with vertical strata and rounded tops; props chunky with bevels ≥ 1 cm; detail at 1 m (boat, paddle, gates), simplified at 5 m, silhouette only at 20 m+ |
| Materials | URP Lit (Simple Lit where enough) and our shaders; roughness 0.5–0.9 for stone and wood, water the only glossy surface |
| Lighting | baked indirect + one realtime sun; light probes for boat, paddle, floating props; one preset per time of day (dawn, morning, afternoon, dusk/night) |
| VFX | soft, small, no full-screen flashes (comfort); water splashes as small particles and ripple decals |
| UI art | see `06-ui-ux.md` |

## Water (Foundation priority)

| Aspect | Rule | Numbers (starting point) |
|---|---|---|
| Surface motion | calm lagoon: sum-of-waves (Gerstner) small chop + 2 scrolling normal maps; no swell | 3–4 components, amplitude ≤ 0.04 m, wavelength 0.6–3 m |
| Physics parity | the same `WaveSet` drives the shader and the CPU `WaveSampler` (kit `vr-environment`) | parity error ≤ 5 mm at test points |
| Color | deep → shallow gradient from a baked depth / shore-distance mask (no depth texture on Quest) | shallow `#5FB3A1` at ≤ 0.5 m depth, deep `#1F5C5E` beyond 3 m |
| Clarity | shallows show the bed (stones, weeds) within ~1.5 m; deep water is not see-through | see the open question on transparency cost |
| Reflection | sky / baked reflection probe with Fresnel; cliffs reflected only through the probe | no planar reflections on Quest |
| Specular | sun glint visible at low sun, never blinding | clamp highlights |
| Currents | readable before entering: flow-map scrolled normals + light foam streaks + drifting leaves/petals | foam streak speed = current speed |
| Paddle interaction | ring ripple where the blade enters, swirl while it pulls, drips when lifted; small V wake behind the boat above 1 m/s | ripples fade in 1.5 s |
| Edges | soft shore line (foam band 0.2–0.5 m), no hard intersection lines with rocks | |
| Mist | low height fog at the waterline, thicker at dawn | fog color matches the sky's horizon color per preset |

## Mood per time of day

| Preset | Sun | Sky | Water | Mist |
|---|---|---|---|---|
| Dawn (tutorial) | low, cold, soft | pale lavender → peach | muted teal, low contrast | thick, near 30–60 m |
| Morning (ch. 1) | mid, neutral | clear pale blue, thin haze | clear jade, visible shallows | lifting, far 150 m+ |
| Afternoon (ch. 2) | low, warm golden | peach, long shadows | warm glints, darker deep | light haze |
| Dusk → night (ch. 3) | set / moon | lavender → deep blue, stars | dark, lantern reflections | low, in caves |

## Asset specs (Quest 3 — numbers from `09-performance.md`)

| Asset type | Tris (LOD0) | LODs | Texture size | Texel density | Format |
|---|---|---|---|---|---|
| Boat | ≤ 5 k | 1 | 1024² | ~512 px/m | ASTC (confirm at setup) |
| Paddle | ≤ 1.5 k | 1 | 512² | ~512 px/m | ASTC |
| Interactive props (gate, wheel, lantern, crate) | 1–3 k | 2 | 512² | ~256 px/m | ASTC |
| Karst tower / cliff | 2–8 k | 3 + impostor beyond 200 m | 1024² tiling + trim | tiling | ASTC |
| Plants / clutter | ≤ 500 | 1–2 | atlas 1024² | — | ASTC, alpha-tested sparingly |

## Visual eval views

Fixed views in `RowingPool` (later `Sandbox`), captured before/after each water or look pass into
`docs/captures/<pass>/`; `art-reviewer` scores them against the rules above.

| View | Camera | Checks |
|---|---|---|
| V1 forward | seated eye 0.9 m, looking ahead along the boat | horizon, fog match, water gradient, readability at 5–20 m |
| V2 over the side | looking down 45° over the gunwale | shallows clarity, normals, paddle ripple |
| V3 current lane | 10 m before the current, looking at it | current readable before entering |
| V4 low sun | facing the sun across water | glint not blinding, no banding |
| V5 shore / rock | 3 m from a rock wall | shore foam, no hard intersection |
