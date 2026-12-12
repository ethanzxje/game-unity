# RowBoatEdit1 weathering (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: user request 2026-12-12 "sửa lại texture của thuyền theo hướng cũ có các dấu vết của thời gian" — the delivered
# RB2_* textures are clean tiling wood / iron. The boat's UVs tile (0..3+), so the weathering is painted INTO the
# tiling textures with periodic noise (weathering.py): seamless, same sizes, same file names, no model change.
#   RB2_Wood   (outer hull, gunwales, oar shafts): sun-bleached grey patches, remnants of an old faded blue-green paint
#              flaking off, grime streaks along the grain, dry cracks, scratches, chipped dents.
#   RB2_WoodIn (inside): no paint; darker water-soaked patches with tide-line rims, dirt, scuffs, cracks.
#   RB2_Iron   (oarlocks, fittings): rust patches and pitting, less metallic and rougher where rusted.
#   RB2_Handle (oar grips): grime in the grain, hand-polished (a little smoother).
# Input : the delivered textures, kept once in Art/textures/RowBoatEdit1/original (every re-run starts from them).
# Output: Art/textures/RowBoatEdit1/*.png; copy over Assets/_Game/Art/Models/Quest3/RowBoatEdit1/Textures/ (same
#         names, import settings untouched) — done by the caller, not here.
# Re-runs to the same result (fixed seeds).
import os

import numpy as np

REPO = "/Users/ethan/develop/game-unity"
exec(open(REPO + "/Art/blender/weathering.py").read())

PACK_TEX = REPO + "/Assets/_Game/Art/Models/Quest3/RowBoatEdit1/Textures"
OUT_DIR = REPO + "/Art/textures/RowBoatEdit1"
ORIG_DIR = OUT_DIR + "/original"

PAINT = hex_rgb("#6A7C78")          # old faded blue-green boat paint (sRGB)
RAW_WOOD = hex_rgb("#9C7F5E")       # freshly exposed wood in chips and scratches
GRIME = hex_rgb("#2E2720")
RUST_DARK = hex_rgb("#5A2E17")
RUST_LIGHT = hex_rgb("#9A5B2C")


def src(name):
    return load_rgba(backup_once(os.path.join(PACK_TEX, name), ORIG_DIR))


def write(name, arr, data):
    save_rgba(arr, os.path.join(OUT_DIR, name), data=data)
    print("WROTE", name, arr.shape[1], "x", arr.shape[0], "mean", arr[..., :3].reshape(-1, 3).mean(0).round(3))


def luma(rgb):
    return rgb[..., 0] * 0.3 + rgb[..., 1] * 0.59 + rgb[..., 2] * 0.11


def wood_layers(h, w, seed, cracks_count_scale=1.0):
    """Masks shared by both woods. Grain runs along the image's vertical axis (axis 0)."""
    rng = np.random.default_rng(seed)
    s = h / 1024.0
    big = periodic_noise(h, w, rng, beta=3.2, lo=1.0, hi=6.0)
    streak = periodic_noise(h, w, rng, beta=2.4, stretch=(10.0, 1.0), lo=1.0, hi=60.0)
    # Dry cracks: long thin lines along the grain (vertical), a little wobble, more where the gate is high.
    crack_gate = periodic_noise(h, w, rng, beta=2.6, lo=1.0, hi=10.0)
    cracks = scratches(h, w, rng, int(38 * cracks_count_scale), 420 * s, (np.pi / 2 - 0.04, np.pi / 2 + 0.04), width=1.4 * s)
    cracks = np.clip(cracks * 1.6, 0.0, 1.0) * (0.45 + 0.55 * smoothstep(0.35, 0.7, crack_gate))
    chip_n = periodic_noise(h, w, rng, beta=1.4, lo=6.0, hi=90.0 * s)
    chips = smoothstep(0.80, 0.86, chip_n)
    scr = scratches(h, w, rng, int(70 * cracks_count_scale), 160 * s, (0.35, 2.8), width=1.2 * s)
    return rng, big, streak, cracks, chips, scr


def weather_wood_outer():
    alb = src("RB2_Wood_Albedo.png")
    ms = src("RB2_Wood_MetallicSmoothness.png")
    nrm = src("RB2_Wood_Normal.png")
    h, w = alb.shape[:2]
    rng, big, streak, cracks, chips, scr = wood_layers(h, w, 7)
    rgb = alb[..., :3].copy()
    base_l = luma(rgb)[..., None]

    # Sun-bleached grey patches: the brown goes silver where the sun and salt hit the most.
    grey = base_l * np.array([1.06, 1.04, 1.02], dtype=np.float32) + 0.07
    bleach = smoothstep(0.40, 0.80, big) * 0.55
    rgb = lerp(rgb, np.broadcast_to(grey, rgb.shape), bleach)

    # Old paint remnants: big flakes, eroded into islands; the grain shows through the thin paint.
    paint_cover = periodic_noise(h, w, rng, beta=2.2, lo=2.0, hi=40.0)
    flakes = periodic_noise(h, w, rng, beta=1.2, stretch=(3.0, 1.0), lo=8.0, hi=160.0)
    paint = smoothstep(0.56, 0.60, paint_cover) * smoothstep(0.38, 0.44, flakes)
    paint = np.clip(paint - chips, 0.0, 1.0)
    paint_rgb = PAINT[None, None, :] * (1.0 + 0.2 * (blur_periodic(base_l[..., 0], 2.0)[..., None] / max(float(base_l.mean()), 1e-3) - 1.0))
    paint_rgb = lerp(paint_rgb, np.broadcast_to(grey, rgb.shape), 0.25 * smoothstep(0.3, 0.9, big))
    rim = np.clip(blur_periodic(paint, 1.5) - paint, 0.0, 1.0) * 2.0      # thin shadow at the flake edges
    rgb = lerp(rgb, paint_rgb, paint * 0.8)
    rgb = rgb * (1.0 - 0.35 * np.clip(rim, 0, 1))[..., None]

    # Grime streaks down the grain, cracks, chips (raw wood), scratches (lighter).
    grime = smoothstep(0.55, 0.85, streak) * 0.45
    rgb = lerp(rgb, np.broadcast_to(GRIME, rgb.shape), grime * 0.55)
    rgb = lerp(rgb, np.broadcast_to(RAW_WOOD, rgb.shape), chips * 0.75)
    rgb = lerp(rgb, rgb * 0.45, cracks)
    rgb = lerp(rgb, np.broadcast_to(RAW_WOOD, rgb.shape) * 1.05, scr * 0.55)
    rgb = rgb * (0.92 + 0.16 * big)[..., None]       # large wet / dry value variation
    out = alb.copy()
    out[..., :3] = rgb
    write("RB2_Wood_Albedo.png", out, data=False)

    sm = ms.copy()
    smooth = 0.12 + 0.16 * paint + 0.06 * grime - 0.07 * cracks - 0.04 * bleach
    sm[..., 3] = np.clip(smooth, 0.04, 0.5)
    write("RB2_Wood_MetallicSmoothness.png", sm, data=True)

    height = 0.35 * paint - 1.0 * cracks - 0.6 * chips - 0.25 * scr + 0.15 * blur_periodic(flakes, 1.0)
    detail = height_to_normal(height, 3.5)
    nn = nrm.copy()
    nn[..., :3] = blend_normals(nrm[..., :3], detail)
    write("RB2_Wood_Normal.png", nn, data=True)


def weather_wood_inner():
    alb = src("RB2_WoodIn_Albedo.png")
    ms = src("RB2_WoodIn_MetallicSmoothness.png")
    nrm = src("RB2_WoodIn_Normal.png")
    h, w = alb.shape[:2]
    rng, big, streak, cracks, chips, scr = wood_layers(h, w, 19, cracks_count_scale=1.3)
    rgb = alb[..., :3].copy()

    # Water-soaked patches with a darker tide-line rim where puddles dried.
    soak_n = periodic_noise(h, w, rng, beta=2.6, lo=1.0, hi=14.0)
    soak = smoothstep(0.58, 0.66, soak_n)
    tide = np.clip(soak - smoothstep(0.62, 0.70, soak_n), 0.0, 1.0)
    rgb = rgb * (1.0 - 0.10 * soak - 0.14 * tide)[..., None]
    dirt = smoothstep(0.35, 0.9, big) * 0.4 + smoothstep(0.6, 0.9, streak) * 0.3
    rgb = lerp(rgb, np.broadcast_to(GRIME, rgb.shape), dirt * 0.5)
    # Scuffs from boots: lighter, smoother patches.
    scuff = smoothstep(0.62, 0.8, periodic_noise(h, w, rng, beta=2.0, stretch=(1.0, 3.0), lo=3.0, hi=30.0)) * 0.35
    rgb = lerp(rgb, rgb * 1.18 + 0.03, scuff)
    rgb = lerp(rgb, np.broadcast_to(RAW_WOOD, rgb.shape) * 0.9, chips * 0.6)
    rgb = lerp(rgb, rgb * 0.45, cracks)
    rgb = lerp(rgb, np.broadcast_to(RAW_WOOD, rgb.shape), scr * 0.4)
    out = alb.copy()
    out[..., :3] = rgb
    write("RB2_WoodIn_Albedo.png", out, data=False)

    sm = ms.copy()
    sm[..., 3] = np.clip(0.13 + 0.12 * soak + 0.08 * scuff - 0.06 * cracks, 0.04, 0.5)
    write("RB2_WoodIn_MetallicSmoothness.png", sm, data=True)

    height = -1.0 * cracks - 0.6 * chips - 0.25 * scr - 0.2 * scuff
    nn = nrm.copy()
    nn[..., :3] = blend_normals(nrm[..., :3], height_to_normal(height, 3.0))
    write("RB2_WoodIn_Normal.png", nn, data=True)


def weather_iron():
    alb = src("RB2_Iron_Albedo.png")
    ms = src("RB2_Iron_MetallicSmoothness.png")
    nrm = src("RB2_Iron_Normal.png")
    h, w = alb.shape[:2]
    rng = np.random.default_rng(31)
    cover = periodic_noise(h, w, rng, beta=2.0, lo=1.0, hi=30.0)
    fine = periodic_noise(h, w, rng, beta=1.0, lo=4.0, hi=90.0)
    rust = np.clip(smoothstep(0.42, 0.62, cover) * (0.6 + 0.4 * fine), 0, 1)
    rust_rgb = lerp(np.broadcast_to(RUST_DARK, alb[..., :3].shape), np.broadcast_to(RUST_LIGHT, alb[..., :3].shape),
                    smoothstep(0.3, 0.8, fine))
    rgb = lerp(alb[..., :3], rust_rgb, rust * 0.9)
    out = alb.copy()
    out[..., :3] = rgb
    write("RB2_Iron_Albedo.png", out, data=False)
    sm = ms.copy()
    sm[..., 0] = np.clip(ms[..., 0] * (1.0 - 0.8 * rust), 0, 1)
    sm[..., 3] = np.clip(ms[..., 3] * (1.0 - 0.65 * rust), 0.05, 1)
    write("RB2_Iron_MetallicSmoothness.png", sm, data=True)
    pits = smoothstep(0.75, 0.9, fine) * rust
    nn = nrm.copy()
    nn[..., :3] = blend_normals(nrm[..., :3], height_to_normal(0.6 * rust - 0.8 * pits, 2.5))
    write("RB2_Iron_Normal.png", nn, data=True)


def weather_handle():
    alb = src("RB2_Handle_Albedo.png")
    ms = src("RB2_Handle_MetallicSmoothness.png")
    h, w = alb.shape[:2]
    rng = np.random.default_rng(43)
    grime = smoothstep(0.5, 0.85, periodic_noise(h, w, rng, beta=2.2, stretch=(6.0, 1.0), lo=1.0, hi=50.0))
    out = alb.copy()
    out[..., :3] = lerp(alb[..., :3], np.broadcast_to(GRIME, alb[..., :3].shape), grime * 0.3) * 0.95
    write("RB2_Handle_Albedo.png", out, data=False)
    sm = ms.copy()
    sm[..., 3] = np.clip(ms[..., 3] + 0.06 - 0.05 * grime, 0.04, 0.7)
    write("RB2_Handle_MetallicSmoothness.png", sm, data=True)


weather_wood_outer()
weather_wood_inner()
weather_iron()
weather_handle()
