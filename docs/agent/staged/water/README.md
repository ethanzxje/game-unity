# Water look pass: why the lagoon reads "glossy / plastic" ("bóng bóng"), and a shading fix

Staged only. Nothing under the repo's `Assets/` was written, and Unity was not run. To apply: copy the three files over
the repo paths (or `git apply CHANGES.diff` from the repo root), run the RowingPool builder (it rewrites M_Water,
M_Water_Opaque, T_WaterNormalA/B), then run `verify.sh`.

| File | Change |
|---|---|
| `Assets/_Game/Art/Shaders/Water.shader` | shading rewrite (vertex displacement and `WaterWaves.hlsl` untouched) |
| `Assets/_Game/Editor/Builders/WaterSurfaceBuilder.cs` | new look constants, all lighting params set explicitly, wind-spectrum normal maps, ASTC 4x4 for normals |
| `Assets/_Game/Tests/EditMode/Water/WaterMaterialTests.cs` | 4 new tests plus a macro drift check in the existing wrap test |

## 1. Diagnosis (captures `docs/captures/water-l1/after3/V1, V2, V4`)

1. **The water is a mirror everywhere, and a perfect one far away.** The builder never sets `_ReflectionParams` or
   `_FresnelF0`, so the shader defaults apply: `_ReflectionParams ("Reflection: probe weight, roughness", Vector) = (1, 0.1, 0, 0)`
   is a fixed perceptual roughness of 0.1 at every distance. Detail normals are also faded out with distance:
   `detail *= half(lerp(1.0, 0.1, saturate((dist - 10.0) / 20.0)));`. Beyond about 20 m the surface turns into a smooth,
   mirror-sharp sheet that reflects the sky gradient (V1, V3: a uniform lacquered sheen towards the horizon). Real
   water does the opposite. The sub-pixel ripples are still there, so far water looks *rougher*, with a broad, dull sheen
   (the Toksvig / LEAN reasoning, and the reason Crest has a "Smoothness Far" setting).
2. **The water body is flat paint.** `body *= lerp(half(0.85), half(1.1), saturate(half(mainLight.direction.y) * 2.0h));`
   is a single constant per frame. The normal does not light the body at all, and there is no scatter. When you look
   down (V2), Fresnel is about 0.02, so the pixel is almost entirely `body`: a flat teal plane with no ripples, like
   coloured plastic. Ripples only show where the sky is reflected, which reads as a glossy coating *on top of* a solid
   colour.
3. **The sun glint is a clipped Blinn-Phong blob that ignores Fresnel.**
   `half glint = min(pow(saturate(dot(n, halfVec)), shin) * half(_GlintParams.y), half(_GlintParams.z));` with
   (500, 6, 0.7). Close to the camera the exponent drops to 300 (`lerp(_GlintParams.x * 0.6, ...)`). The `* 6` then
   `min(.., 0.7)` cuts off every lobe flat, so you get large flat-topped white blobs with hard edges (V4). That is the
   classic plastic highlight. The strength is also the same at every sun angle, because it is not weighted by Fresnel.
4. **One ripple size, cross-hatched, visibly tiled.** `EnsureNormalMap` sums 14 cosines in random directions over a
   narrow frequency band (3–14 and 6–22 per tile), and every wave has equal slope (`amp = 1/|f|`, slope ∝ amp·f = const).
   The result is uniform bumps of one size in every direction, at 2.2 m and 0.9 m tiles. Nothing is larger than 2.2 m,
   so the mid-distance water in V1/V3 is a regular texture-stamped pattern: a "textured plastic sheet".
5. Smaller points:
   - Normal maps are compressed as ASTC 6x6 on Android (`format = TextureImporterFormat.ASTC_6x6` for every texture),
     which makes the ripples faceted and adds specular aliasing.
   - With HDR off and no tonemapper (09-performance), any clipped highlight becomes pure white, so the clamp has to be
     shaped inside the shader.
   - The scene has no reflection probe (`RowingPoolBuilder`: Trilight ambient, no `ReflectionProbe`), so the reflection
     is whatever `unity_SpecCube0` holds (the default skybox). See follow-ups.

## 2. Research findings (reference only, nothing downloaded or installed)

- **Unity Boat Attack (URP water)**, [WaterCommon.hlsl](https://github.com/Unity-Technologies/BoatAttack/blob/master/Packages/com.verasl.water-system/Shaders/WaterCommon.hlsl).
  It samples one detail map twice at two scales (`detailBump1 + detailBump2 * 0.5`) on top of the Gerstner normal. Its
  subsurface term is lit from the sun and *wave height*, back-lit:
  `pow(dot(viewDir, -L) * waveHeight, 3) * 5 * lightColor`. The final mix is `lerp(lerp(refraction, reflection, fresnel) + sss + spec, foam, foamMask)`.
  We took the crest/back-light scatter idea (height comes from our vertex result), without a depth or opaque texture.
- **Crest water appearance docs**, [crest.readthedocs.io water-appearance](https://crest.readthedocs.io/en/stable/user/water-appearance.html).
  URP has "Vary Smoothness Over Distance", "Smoothness Far", "Smoothness Far Distance" and "Smoothness Falloff"
  ("spreads out highlights in the mid-to-far background"), plus Fresnel power and SSS (base and sun). This is the same
  near/far roughness ramp we added.
- **Toksvig, "Mipmapping Normal Maps"** ([NVIDIA whitepaper](https://developer.download.nvidia.com/whitepapers/2006/Mipmapping_Normal_Maps.pdf)) and
  **Self Shadow, "Specular Showdown in the Wild West"** ([blog](https://blog.selfshadow.com/page/13)). When normal detail
  is filtered or flattened away, its variance must become roughness, or distant surfaces turn *glossier*. That is exactly
  our far-water bug. A texture-free approximation (distance → roughness) is enough for us.
- **Stylized Water 3 (Staggart)**, [docs: Shader section](https://staggart.xyz/unity/stylized-water-3/sw3-docs/?section=shader-2) and the
  [Unity forum thread](https://discussions.unity.com/t/stylized-water-3-art-focused-water-shader/1542753). The "Simple"
  shading mode "should always be used on mobile hardware". The advanced mode adds "a second normal sample for distance
  normals" (a large-scale far normal, as our macro normal), but the docs say it offers little benefit for background
  water. World-XZ projected UVs.
- **Meta Quest guidance**, [Unity mobile performance intro](https://developers.meta.com/vr/documentation/unity/unity-mobile-performance-intro)
  (ASTC, always mipmap), [Graphics rendering pipeline](https://developers.meta.com/vr/design/design-graphic-rendering-pipeline)
  (alpha blending costs fill rate) and
  [Common rendering mistakes](https://developers.meta.com/vr/blog/common-rendering-mistakes-how-to-find-them-and-how-to-fix-them)
  (texture and specular aliasing). They support: keep one blended pass, mip every normal map, avoid high-frequency
  specular cores (VR shimmer), so we floor the GGX alpha.

## 3. Changes and expected visual effect

| # | Change | Expected effect (views) |
|---|---|---|
| 1 | **Roughness ramp + roughness-aware Fresnel.** `_RoughnessParams` near 0.12 → far 0.36 over 6–40 m. The reflection uses `GlossyEnvironmentReflection(.., rough, ..)`. Fresnel is `F0 + (max(1-rough, F0) - F0)·(1-n·v)^5`. Currents add +0.12. | Far water becomes a soft, slightly hazy sky sheen instead of a lacquer mirror. The horizon band is less white. The lane stays rougher, so it reads better (V1, V3) |
| 2 | **Sun glint = GGX (URP minimalist Cook-Torrance) × Schlick F(l·h) × N·L, with a soft shoulder** `max·(1-2^(-g/max))` instead of `min()`. Uses the same roughness. GGX alpha is floored at 0.08² against fireflies. Computed in float, because fp16 underflows. Colour = sun hue warmed toward peach. | No more flat white blobs. A glitter path made of many small sparkles near the boat that widens and dims with distance. Weak with a high sun, strong with a low sun (V4) |
| 3 | **Lit body + crest scatter.** Wrapped N·L on the detailed normal scales the body ×0.72…1.18 (flat surface at a 40° sun ≈ the old ×1.07, so the palette is kept). The crest factor from the vertex wave height (shading only) adds a shallow-colour tint, ×0.25 always and +0.6 when back-lit. | Looking down (V2), the ripples show in the body colour itself: the water reads as a medium, not paint. Crests glow jade toward the sun (V4) |
| 4 | **Macro normal + wind patches.** One extra fetch of normal A at 0.06 tiles/m (~17 m, rotated, slow drift n/600), slope ×0.06, never faded. Its slope also makes "cat's-paw" patches: roughness ±35 % and fine-detail ×0.7–1.3. | Breaks the 2.2 m / 0.9 m tiling. Far water gets broad light/dark undulation and calmer/rougher areas, the strongest "real lake" cue (V1, V3) |
| 5 | **Wind-spectrum normal maps (builder, procedural PNG, zero runtime cost).** 48 waves, log-spread 2–18 (A) and 5–40 (B) per tile, cos² spread ±70° around a 20° wind, 25 % counter-waves, height ∝ f^-1.6. Slope RMS is normalised to the old maps, so the material strengths keep their meaning. ASTC 4x4 on Android for normal maps (64 KB each). | Ripples of many sizes with a direction instead of a uniform cross-hatch. Less faceting and shimmer in the headset (V1, V2, V3) |

Untouched: wave displacement math, `WaterWaves.hlsl`, `WaterParityProbe`, `WaveSet`, the C# sampler (parity ≤ 5 mm),
stereo macros (`UNITY_VERTEX_OUTPUT_STEREO` / `SETUP_STEREO_EYE_INDEX_POST_VERTEX`), the alpha/clarity logic, foam,
lane streaks, the opaque fallback keyword, and the no-depth/opaque texture rule. There is no C# runtime change, so
there are no allocations.

## 4. GPU cost (Quest 3, water row = 2.0 ms Medium, 1.2 ms Low)

- Per fragment: +1 texture fetch (the macro normal, 256² ASTC 4x4, cache-friendly at its large scale). Still water
  goes from 4 to 5 fetches; current lanes from 8 to 9.
- ALU: about +25–35 instructions (GGX in float, two Schlick terms, wrap, scatter). This replaces one pow(·, 300–500).
- Vertex: +4 adds, 1 divide, +1 interpolator (half).
- Estimate: +12–20 % of the water fragment cost, about +0.15–0.3 ms. If water is currently about 1.2–1.6 ms, it should
  stay ≤ 2.0 ms on Medium, but **this is not measured**: it needs a [Quest] GPU ms check (the water spike / open
  question).
- Low tier: no runtime tier switch exists yet (handoff). When it exists, Low can drop the macro fetch with a
  `shader_feature_local` keyword (macro = 0, patch = 0.5).

## 5. Captures to redo

V1 (far sheen, tiling, patches), V2 (lit body when looking down), V3 (lane roughness and readability, per tier), V4 (glint
shape), V5 (shore: body light and foam unchanged, check that the shallows clarity still reads). Capture before and after
with the same `ViewCapture.CaptureViews`, then get a fresh `art-reviewer` score. V6 is not affected. Do an XR/headset
check of shimmer when the Mac/Quest session happens.

## 6. Tests (in the staged `WaterMaterialTests.cs`)

- `Roughness_StaysInTheWaterRange_AndGrowsWithDistance`: near 0.08–0.2, far 0.25–0.5, far > near, calm patches ≥ 0.06.
- `SunSpecularAndFresnel_AreSoftClampedAndPhysical`: F0 0.018–0.025, glint soft max 0.3–0.8, reflection weight
  0.5–1, body wrap min < max.
- `WaterNormalMaps_UseAstc4x4OnAndroid`: normal maps have mips and use ASTC 4x4.
- `ShaderShading_DoesNotTouchTheWaveParityInclude`: Water.shader includes WaterWaves.hlsl and has no own `sincos(`
  (the wave math stays in one place; the existing `WaveParityTests` still guard the ≤ 5 mm parity).
- `NormalMapDrift_RepeatsAtTheWaterTimeWrap`: extended to `_MacroParams.zw`.

## 7. Notes, risks and follow-ups

- **Not compiled.** Review points: `GlossyEnvironmentReflection(half3, float3, half, half)` exists in URP 17.3
  (checked in `Library/PackageCache`). `SafeNormalize(float3)` comes from core Common.hlsl. The new local is named
  `fr0` because `f0` is already the flow phase, and `windPatch` because `patch` is a GLSL keyword.
- **The old `_GlintParams` value stays serialized in M_Water.mat** but is no longer used (harmless; the builder now sets
  every lighting parameter).
- **Reflection source (follow-up, not changed):** there is no `ReflectionProbe` and the lighting is not baked, so in a
  player build `unity_SpecCube0` may not match the sky the player sees. Suggest a baked box probe over the lagoon in
  `RowingPoolBuilder` (or, later, a custom cubemap per mood preset from the sky work). It costs nothing extra in the
  shader: the fetch already exists.
- **Tuning knobs, if the reviewer still finds it too glossy:** raise `Roughness.x` to 0.15 or `Roughness.y` to 0.42, or
  lower `SunSpecular.y` to 0.6. If it is too dull, lower `BodyLight` contrast (0.8 / 1.12).
- The normal map RNG sequence changed (the rejection sampling consumes extra randoms), so both PNGs are regenerated.
  The builder already writes them only when the bytes differ.
