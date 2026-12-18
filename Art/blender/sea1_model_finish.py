"""Sea1 model finish: calm the high-frequency grain of the team's house, lighthouse and boat textures.

The WoodHouse, LightHouse and rowboat albedo/normal maps carry a regular, high-contrast wood grain (period about
10-22 px on 1024 maps). At Quest 3 resolution on the S33 deck and the bollards it reads as parallel stripes, which
the Sea1 Showcase style forbids ("low high-frequency texture detail", docs/game/04-art-direction.md). This script
writes painterly copies; the originals stay untouched.

Per texture: detect the grain axis from the spectrum (25-120 cycles per image), blur along that axis only (Gaussian,
circular, so tileable maps stay seamless), keep dark seams and cracks, and soften normals the same way.

Run headless:
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python Art/blender/sea1_model_finish.py
Output: Art/textures/{LightHouse,LampRoom,WoodHouse,Sea1Finish} and docs/captures/sea1-showcase/finish/grain.tsv.
The shared pack pass starts from each pack's original folder. Hull albedos start from the archived RB2 maps.
"""
import os
import runpy

import bpy
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Art", "textures", "Sea1Finish")
REPORT = os.path.join(ROOT, "docs", "captures", "sea1-showcase", "finish")
WH = "Assets/_Game/Art/Models/Quest3/WoodHouse/Textures/"
LH = "Assets/_Game/Art/Models/Quest3/LightHouse/Textures/"

coastal_wear = runpy.run_path(os.path.join(ROOT, "Art/blender/weathering.py"))["coastal_wear"]

# (folder, base name, grain axis). "y": grain lines run along x and repeat down the rows; "x": the reverse; "auto":
# read it from the spectrum. Deck and floor are forced: their plank seams and rain streaks balance the spectrum.
SETS = [
    (WH, "WH_Timber", "auto"),
    (WH, "WH_Siding", "auto"),
    (WH, "WH_Floor", "y"),
    (WH, "WH_Deck", "y"),
    (WH, "WH_Post", "auto"),
    (LH, "LH_Wood", "auto"),
]

SIGMA_1024 = 7.0
SIGMA_PX = SIGMA_1024  # set per map from its width; at 1024: a 22 px grain keeps 13 %, a 10 px grain under 1 %
MIX = .45  # share of the calmed map in the albedo: the stripes came from the normals, so keep most albedo weathering (finish3 review)
NORMAL_MIX = .75  # the normal grain made the S33 stripes under the 12.5 deg sun (finish1 probe); 25 % keeps a fine grain (finish2 review)
NORMAL_STRENGTH = .45  # keep plank seams and knots, flatten what is left
SEAM = .10  # luma below the blurred value by this much stays original (plank seams, cracks, knots)
STREAK_LIFT = .5  # share of the broad dark rain streaks lifted back to the mean (they read as smears, finish2 review)
WEATHERED = np.array([.478, .353, .235], np.float32)  # palette weathered wood #7A5A3C; replaced by the boat's mean below
BOAT = "Art/textures/RowBoatEdit1/original/RB2_Wood_Albedo.png"  # the hull the player sits in
TOWARD_PALETTE = .5  # pull hue and saturation toward the palette wood so jetty, house and boat read as one place
DESATURATE = .82  # finish3 read orange next to the grey-brown boat
VALUE = .93  # the streak lift raised the mean; settle it back


def load(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return a


def save(a, path):
    h, w = a.shape[:2]
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    img.pixels[:] = a.reshape(-1)
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def grain_axis(rgb):
    """0: stripes vary along rows (y), 1: along columns (x), None: no dominant grain."""
    g = rgb.mean(-1)
    g = g - g.mean()
    f = np.abs(np.fft.fft2(g))
    h, w = g.shape
    fy = np.abs(np.fft.fftfreq(h) * h)[:, None]
    fx = np.abs(np.fft.fftfreq(w) * w)[None, :]
    r = np.sqrt(fx * fx + fy * fy)
    band = (r > 25) & (r < 120)
    ey = float((f * (band & (fx < .2 * fy))).sum())
    ex = float((f * (band & (fy < .2 * fx))).sum())
    if max(ex, ey) < 1.3 * min(ex, ey):
        return None, ex, ey
    return (0 if ey > ex else 1), ex, ey


def blur_axis(a, axis, sigma):
    """Circular Gaussian blur along one image axis (0 = y, 1 = x) of an H x W x C array."""
    n = a.shape[axis]
    freq = np.fft.fftfreq(n)
    gain = np.exp(-2.0 * (np.pi * sigma * freq) ** 2)
    shape = [1, 1, 1]
    shape[axis] = n
    spec = np.fft.fft(a, axis=axis) * gain.reshape(shape)
    return np.real(np.fft.ifft(spec, axis=axis)).astype(np.float32)


def finish_albedo(a, axis):
    rgb = a[..., :3]
    if axis is None:
        soft = .5 * (blur_axis(rgb, 0, SIGMA_PX * .45) + blur_axis(rgb, 1, SIGMA_PX * .45))
    else:
        soft = blur_axis(rgb, axis, SIGMA_PX)
    out = rgb + (soft - rgb) * MIX
    luma = rgb @ np.array([.2126, .7152, .0722], np.float32)
    soft_luma = soft @ np.array([.2126, .7152, .0722], np.float32)
    keep = np.clip((soft_luma - luma - SEAM) / .06, 0, 1)[..., None]
    out = out + (rgb - out) * keep * .85
    # Broad dark streaks: compare a wide blur with the map mean and lift only the dark side.
    wide = .5 * (blur_axis(out, 0, 24.0) + blur_axis(out, 1, 24.0))
    mean = out.reshape(-1, 3).mean(0)
    out = out + np.clip(mean - wide, 0, None) * STREAK_LIFT
    # Toward the palette: keep each pixel's value, move its chroma toward weathered wood.
    value = out @ np.array([.2126, .7152, .0722], np.float32)
    target = WEATHERED / (WEATHERED @ np.array([.2126, .7152, .0722], np.float32)) * value[..., None]
    out = out + (target - out) * TOWARD_PALETTE
    value = (out @ np.array([.2126, .7152, .0722], np.float32))[..., None]
    out = (value + (out - value) * DESATURATE) * VALUE
    res = a.copy()
    res[..., :3] = np.clip(out, 0, 1)
    return res


def finish_normal(a, axis):
    if axis is None:
        return a.copy()
    n = a[..., :3] * 2 - 1
    soft = blur_axis(n, axis, SIGMA_PX)
    n = n + (soft - n) * NORMAL_MIX
    n[..., :2] *= NORMAL_STRENGTH
    n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-5)
    res = a.copy()
    res[..., :3] = n * .5 + .5
    return res


def main():
    os.makedirs(OUT, exist_ok=True)
    for pack, names in (("LightHouse", ["LH_StoneCream", "LH_PodiumStone", "LH_StoneTrim", "LH_BrickRed"]),
                        ("LampRoom", ["LR_TableWood", "LR_Wood"]), ("WoodHouse", ["WH_Stone", "WH_Furniture"])):
        runpy.run_path(os.path.join(ROOT, "Art/blender/weather_textures.py"),
                       init_globals={"ONLY_PACKS": [pack], "ONLY_STEMS": names, "ALBEDO_ONLY": True})
    os.makedirs(REPORT, exist_ok=True)
    global WEATHERED
    # Match the dock and house to the grey-brown hull, the wood the player sees most (finish3 review: orange vs boat).
    boat = load(os.path.join(ROOT, BOAT))[..., :3].reshape(-1, 3).mean(0)
    WEATHERED = boat.astype(np.float32)
    rows = ["texture\taxis\tgrainX\tgrainY", f"# target wood colour from the hull: {WEATHERED.round(3).tolist()}"]
    for folder, name, kind in SETS:
        albedo = load(os.path.join(ROOT, folder, name + "_Albedo.png"))
        global SIGMA_PX
        SIGMA_PX = SIGMA_1024 * albedo.shape[1] / 1024.0  # same blur relative to the grain on 512 px maps (LH_Wood)
        axis, ex, ey = grain_axis(albedo[..., :3])
        if kind != "auto":
            axis = 0 if kind == "y" else 1
        rows.append(f"{name}\t{'y' if axis == 0 else 'x' if axis == 1 else '-'}\t{ex:.0f}\t{ey:.0f}")
        finished = coastal_wear(finish_albedo(albedo, axis), name, grain=axis or 0, indoors=name == "WH_Floor")
        save(finished, os.path.join(OUT, name + "_Albedo.png"))
        # Smoothness grain turns into specular stripes under the low sun: calm the mask map along the same axis.
        mask_path = os.path.join(ROOT, folder, name + "_MetallicSmoothness.png")
        if os.path.exists(mask_path) and axis is not None:
            mask = load(mask_path)
            mask = mask + (blur_axis(mask, axis, SIGMA_PX) - mask) * MIX
            save(np.clip(mask, 0, 1), os.path.join(OUT, name + "_MetallicSmoothness.png"))
        normal_path = os.path.join(ROOT, folder, name + "_Normal.png")
        if os.path.exists(normal_path):
            save(finish_normal(load(normal_path), axis), os.path.join(OUT, name + "_Normal.png"))
    for name in ("RB2_Wood", "RB2_WoodIn"):
        hull = load(os.path.join(ROOT, os.path.dirname(BOAT), name + "_Albedo.png"))
        axis, _, _ = grain_axis(hull[..., :3])
        save(coastal_wear(hull, name, grain=axis or 0), os.path.join(OUT, name + "_Albedo.png"))
    with open(os.path.join(REPORT, "grain.tsv"), "w") as f:
        f.write("\n".join(rows) + "\n")
    print("Sea1 model finish:", len(SETS), "texture sets ->", OUT)
    print("\n".join(rows))


main()
