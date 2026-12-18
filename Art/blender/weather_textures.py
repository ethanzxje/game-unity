# Weathering pass over the Quest3 packs' textures (run inside Blender: exec(open(path).read())).
# Why: user request 2026-12-12, the models must look old, with traces of time (stains, bleached wood, moss, rust,
# chipped paint) and knocks (dents, chips, gouges: relief in the normal map, bare material in the albedo) instead of
# factory-new tiling materials.
# Input : the packs' *_Albedo.png / *_Normal.png / *_MetallicSmoothness.png, backed up once to Art/textures/<Pack>/original/ and always
#         read from there (so a re-run gives the same result, never weathering on top of weathering).
# Output: Art/textures/<Pack>/<same name>.png; Quest3ArtBuilder.ImportOwnArt copies them over the Assets files.
# Every mask is periodic over the texture, so tiling materials still tile. The rowboat atlas is not handled here: it is
# repainted with geometry-aware wear by rowboat_albedo.py.
import os
import shutil

import bpy
import numpy as np

REPO = os.path.abspath(os.path.join(os.path.dirname(globals().get("__file__", "Art/blender/weather_textures.py")), "..", ".."))
PACKS_DIR = REPO + "/Assets/_Game/Art/Models/Quest3"
OUT_ROOT = REPO + "/Art/textures"

# Material name (after the pack prefix) -> recipe. Anything not listed is left as delivered (glass, lens, grass, rock).
RECIPES = {
    "wood": ["Wood", "TableWood", "Deck", "Timber", "Post", "Siding", "Floor", "FloorCracked", "Furniture", "Mahogany", "HullWood",
             "Spar", "RawWood"],
    "masonry": ["StoneCream", "StoneTrim", "PodiumStone", "BrickRed", "Stone", "Cream"],
    "metal": ["Iron", "RedMetal", "Steel", "IronPaint", "RedPaint", "FloorPlate", "Antifoul"],
    "brass": ["Brass"],
    "roof": ["Terracotta", "RoofTile"],
    "soft": ["Cloth", "Sail", "Rope", "Rug", "Leather", "Paper", "Books"],
    "prop": ["Atlas"],   # MusicBox, Radio atlases: light handling dirt only
}
SKIP_PACKS = {"RowBoat", "FresnelLens"}
# Rust strength per pack (1 = as first painted). World look pass 2026-12-15: the lamp room's walls and floor read as big
# orange blotches at arm's length (art-reviewer, L1/Start); a kept lamp room is painted and swept, rust only creeps in,
# browner and duller than on the outdoor iron.
RUST = {"LampRoom": 0.4}
RUST_COLOUR_DULL = (0.27, 0.19, 0.13)
# Colour fade per <pack>/<material> (0 = as delivered, 1 = grey). World look pass 2026-12-15 (art-reviewer S2: the tower
# stripes are a saturated toy red against the cool sunset): sun and salt fade a painted band to a dusty brick red.
FADE = {"LightHouse/BrickRed": (0.42, 0.9), "LightHouse/RedMetal": (0.3, 0.92)}   # (desaturate, brightness)
LUMA = np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)


def recipe_for(material):
    for recipe, names in RECIPES.items():
        if material in names:
            return recipe
    return None


def tile_noise(rng, size, freq_u, freq_v, octaves=3, gain=0.5):
    """Periodic value noise in 0..1: freq_u / freq_v lattice cells across the texture, doubled per octave."""
    h = w = size
    out = np.zeros((h, w), dtype=np.float32)
    amp, total = 1.0, 0.0
    fu, fv = freq_u, freq_v
    for _ in range(octaves):
        lattice = rng.random((fv, fu)).astype(np.float32)
        x = np.arange(w, dtype=np.float32) * fu / w
        y = np.arange(h, dtype=np.float32) * fv / h
        x0 = np.floor(x).astype(int) % fu
        y0 = np.floor(y).astype(int) % fv
        x1, y1 = (x0 + 1) % fu, (y0 + 1) % fv
        tx, ty = x - np.floor(x), y - np.floor(y)
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        top = lattice[np.ix_(y0, x0)] * (1 - tx)[None, :] + lattice[np.ix_(y0, x1)] * tx[None, :]
        bot = lattice[np.ix_(y1, x0)] * (1 - tx)[None, :] + lattice[np.ix_(y1, x1)] * tx[None, :]
        out += amp * (top * (1 - ty)[:, None] + bot * ty[:, None])
        total += amp
        amp *= gain
        fu, fv = min(fu * 2, w // 2), min(fv * 2, h // 2)
    return out / total


def stamps(rng, size, count, r_lo, r_hi, stretch=1.0):
    """Soft periodic bumps in 0..1: count ellipses, radius r (fraction of the texture) along U, r * stretch along V."""
    out = np.zeros((size, size), dtype=np.float32)
    u = (np.arange(size, dtype=np.float32) + 0.5) / size
    for _ in range(count):
        cu, cv = rng.random(), rng.random()
        r = rng.uniform(r_lo, r_hi)
        du = np.abs(u - cu)
        du = np.minimum(du, 1.0 - du) / r
        dv = np.abs(u - cv)
        dv = np.minimum(dv, 1.0 - dv) / (r * stretch)
        bump = np.clip(1.0 - (du[None, :] ** 2 + dv[:, None] ** 2), 0.0, 1.0) ** 2
        out = np.maximum(out, bump * rng.uniform(0.5, 1.0))
    return out


def slopes(height, strength):
    """Slope (dh/du, dh/dv) of a height field, scaled so its steep parts tilt the normal by about `strength`."""
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5
    peak = max(float(np.percentile(np.abs(np.concatenate([gx.ravel()[::7], gy.ravel()[::7]])), 99.5)), 1e-6)
    k = strength / peak
    return np.clip(gx * k, -1.5, 1.5), np.clip(gy * k, -1.5, 1.5)


def bend_normal(px, sx, sy):
    """Tangent-space normal map (Unity / OpenGL, +Y up; rows run along +V) tilted by the height slopes."""
    n = px[:, :, :3] * 2.0 - 1.0
    n[:, :, 0] -= sx
    n[:, :, 1] -= sy
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    out = px.copy()
    out[:, :, :3] = n * 0.5 + 0.5
    return out


# recipe -> (chipped share of the surface %, bare material colour, dents (count, r lo, r hi), gouges count, normal strength)
DAMAGE = {
    "wood": (0.6, (0.63, 0.53, 0.39), (5, 0.015, 0.04), 14, 0.9),
    "masonry": (3.0, (0.52, 0.49, 0.44), (4, 0.02, 0.05), 0, 1.1),
    "metal": (1.0, (0.20, 0.20, 0.21), (9, 0.03, 0.08), 6, 0.7),
    "brass": (0.8, (0.55, 0.45, 0.20), (8, 0.03, 0.07), 4, 0.6),
    "roof": (2.5, (0.62, 0.36, 0.25), (0, 0.0, 0.0), 0, 1.1),
    "prop": (0.8, (0.50, 0.42, 0.30), (6, 0.01, 0.03), 8, 0.5),
}


def damage(rgb, smooth, recipe, rng, size):
    """Knocks: chips (sharp pits to the bare material, dark rim), dents (soft hollows) and gouges (long scratches along
    V). Returns (rgb, smoothness scale, slope x, slope y); slopes None when the recipe takes no damage (cloth, rope)."""
    if recipe not in DAMAGE:
        return rgb, smooth, None, None
    share, bare, (dent_count, r_lo, r_hi), gouge_count, strength = DAMAGE[recipe]
    flake = tile_noise(rng, size, 20, 20, 3) + (tile_noise(rng, size, 48, 48, 2) - 0.5) * 0.3
    threshold = float(np.percentile(flake[::4, ::4], 100.0 - share))   # the share, whatever the noise's spread
    chip = step(flake, threshold, threshold + 0.02)
    chip_depth = step(flake, threshold - 0.01, threshold + 0.07)
    rim = step(flake, threshold - 0.035, threshold) * (1.0 - chip)
    dents = stamps(rng, size, dent_count, r_lo, r_hi) if dent_count else np.zeros((size, size), dtype=np.float32)
    gouges = stamps(rng, size, gouge_count, 0.003, 0.007, 14.0) if gouge_count else np.zeros((size, size), dtype=np.float32)
    if recipe == "wood":
        # World look pass 2026-12-15 (art review, Intro_Room: pale orange "paint splashes" on the dark wall boards): a knock
        # in old wood shows the same wood a little fresher, not a fixed tan, so the chip lifts the local colour only.
        fresh = np.clip(desaturate(rgb, np.full(rgb.shape[:2], 0.25, dtype=np.float32)) * 1.22, 0.0, 1.0)
        rgb = rgb * (1.0 - (chip * 0.5)[:, :, None]) + fresh * (chip * 0.5)[:, :, None]
    else:
        rgb = tint(rgb, bare, chip * 0.65)
    rgb = rgb * (1.0 - 0.30 * rim)[:, :, None]
    rgb = rgb * (1.0 - 0.15 * dents)[:, :, None]                  # dirt gathers in the hollows
    rgb = tint(rgb, bare, step(gouges, 0.3, 0.8) * 0.4)
    sx, sy = slopes(-(chip_depth + 0.8 * dents + 0.6 * gouges), strength)
    return np.clip(rgb, 0.0, 1.0), smooth * (1.0 - 0.5 * chip), sx, sy


def step(x, lo, hi):
    t = np.clip((x - lo) / (hi - lo), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def tint(rgb, colour, amount):
    return rgb * (1.0 - amount[:, :, None]) + np.array(colour, dtype=np.float32)[None, None, :] * amount[:, :, None]


def desaturate(rgb, amount):
    lum = (rgb @ LUMA)[:, :, None]
    return rgb + (lum - rgb) * amount[:, :, None]


def weather(rgb, recipe, rng, size, wear=1.0):
    """Returns (rgb, smoothness scale 0..1, metallic scale 0..1). Rows of the image run along V: streaks follow V."""
    blotch = tile_noise(rng, size, 3, 3, 4)
    patch = tile_noise(rng, size, 7, 7, 4)
    fine = tile_noise(rng, size, 48, 48, 2)
    streak = tile_noise(rng, size, 40, 2, 3, 0.6)      # narrow across U, long along V: drips and rain streaks
    smooth = np.ones((size, size), dtype=np.float32)
    metal = np.ones((size, size), dtype=np.float32)
    if recipe == "wood":
        bleach = step(blotch, 0.35, 0.8) * 0.5
        rgb = desaturate(rgb, bleach * 0.9)
        rgb = tint(rgb, (0.56, 0.54, 0.50), bleach * 0.35)                # sun-bleached grey
        stain = step(streak * 0.6 + patch * 0.4, 0.52, 0.72)
        rgb = rgb * (1.0 - 0.42 * stain)[:, :, None]                       # dark water stains along the grain
        algae = step(patch, 0.62, 0.85) * step(blotch, 0.3, 0.7) * 0.28
        rgb = tint(rgb, (0.22, 0.27, 0.14), algae)
        rgb = rgb * (0.94 + 0.12 * fine)[:, :, None]
        smooth = 0.55 - 0.25 * bleach + 0.25 * stain
    elif recipe == "masonry":
        grime = step(blotch, 0.3, 0.85)
        rgb = rgb * (1.0 - 0.28 * grime)[:, :, None]
        rgb = tint(rgb, (0.30, 0.27, 0.20), grime * 0.18)
        drips = step(streak, 0.55, 0.8) * (0.4 + 0.6 * patch)
        rgb = tint(rgb, (0.17, 0.16, 0.12), drips * 0.38)                  # rain streaks
        moss = step(blotch, 0.6, 0.9) * step(fine, 0.35, 0.7) * 0.35
        rgb = tint(rgb, (0.25, 0.30, 0.13), moss)
        smooth = 0.6 - 0.2 * grime
    elif recipe in ("metal", "brass"):
        rust_colour = (0.36, 0.17, 0.07) if recipe == "metal" else (0.20, 0.33, 0.27)   # brass goes verdigris
        if wear < 1.0 and recipe == "metal":
            rust_colour = RUST_COLOUR_DULL
        rust = step(patch * 0.65 + fine * 0.35, 0.50, 0.66) * wear
        heavy = step(blotch, 0.5, 0.8) * rust
        rgb = tint(rgb, rust_colour, rust * 0.7)
        rgb = tint(rgb, (0.16, 0.08, 0.04) if recipe == "metal" else (0.12, 0.18, 0.15), heavy * 0.45)
        drips = step(streak, 0.6, 0.85) * 0.3 * wear
        rgb = tint(rgb, rust_colour, drips)
        rgb = rgb * (0.93 + 0.14 * fine)[:, :, None]
        smooth = 1.0 - 0.7 * rust - 0.2 * drips
        metal = 1.0 - 0.85 * rust
    elif recipe == "roof":
        grime = step(blotch, 0.3, 0.8)
        rgb = rgb * (1.0 - 0.3 * grime)[:, :, None]
        moss = step(patch, 0.58, 0.8) * 0.5
        rgb = tint(rgb, (0.23, 0.29, 0.12), moss)
        lichen = step(fine * 0.5 + patch * 0.5, 0.66, 0.70) * (1.0 - moss) * 0.25
        rgb = tint(rgb, (0.66, 0.66, 0.52), lichen)
        smooth = 0.6 - 0.3 * moss
    elif recipe == "soft":
        stain = step(blotch, 0.4, 0.85)
        rgb = desaturate(rgb, stain * 0.3)
        rgb = tint(rgb, (0.45, 0.38, 0.24), stain * 0.22)                  # yellowed, water-marked
        rgb = rgb * (1.0 - 0.18 * step(patch, 0.55, 0.8))[:, :, None]
        rgb = rgb * (0.95 + 0.1 * fine)[:, :, None]
        smooth = 0.8
    elif recipe == "prop":
        dirt = step(blotch * 0.6 + patch * 0.4, 0.45, 0.8)
        rgb = desaturate(rgb, dirt * 0.25)
        rgb = rgb * (1.0 - 0.2 * dirt)[:, :, None]
        rgb = tint(rgb, (0.30, 0.25, 0.17), dirt * 0.12)
        rgb = rgb * (0.96 + 0.08 * fine)[:, :, None]
        smooth = 1.0 - 0.3 * dirt
    return np.clip(rgb, 0.0, 1.0), np.clip(smooth, 0.0, 1.0), np.clip(metal, 0.0, 1.0)


def read(path):
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = "Non-Color"      # stored (encoded) values as they are
    img.alpha_mode = "CHANNEL_PACKED"
    w, h = img.size
    channels = img.channels
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, channels)
    bpy.data.images.remove(img)
    return px


def write(path, px):
    h, w, channels = px.shape
    if channels == 3:
        px = np.concatenate([px, np.ones((h, w, 1), dtype=np.float32)], axis=2)
    img = bpy.data.images.new("weather_out", w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "CHANNEL_PACKED"
    img.pixels.foreach_set(px.astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def original(pack, name):
    """Path of the delivered texture: the backup, made from the Assets file the first time."""
    backup = os.path.join(OUT_ROOT, pack, "original", name)
    if not os.path.exists(backup):
        os.makedirs(os.path.dirname(backup), exist_ok=True)
        shutil.copyfile(os.path.join(PACKS_DIR, pack, "Textures", name), backup)
    return backup


# Set ONLY_PACKS in the exec globals to redo some packs only (the result per pack does not depend on the others).
ONLY_PACKS = globals().get("ONLY_PACKS")


def main():
    done = []
    for pack in sorted(os.listdir(PACKS_DIR)):
        tex_dir = os.path.join(PACKS_DIR, pack, "Textures")
        if pack in SKIP_PACKS or not os.path.isdir(tex_dir) or (ONLY_PACKS and pack not in ONLY_PACKS):
            continue
        for name in sorted(os.listdir(tex_dir)):
            if not name.endswith("_Albedo.png"):
                continue
            stem = name[:-len("_Albedo.png")]
            if globals().get("ONLY_STEMS") and stem not in ONLY_STEMS:
                continue
            material = stem.split("_", 1)[1] if "_" in stem else stem
            recipe = recipe_for(material)
            if recipe is None:
                continue
            albedo = read(original(pack, name))
            size = albedo.shape[0]
            if albedo.shape[1] != size:
                continue  # square tiles / atlases only
            seed = sum(ord(c) * (i + 1) for i, c in enumerate(stem)) % (2 ** 31)
            rng = np.random.default_rng(seed)
            rgb, smooth, metal = weather(albedo[:, :, :3], recipe, rng, size, RUST.get(pack, 1.0))
            fade = FADE.get(pack + "/" + material)
            if fade is not None:
                rgb = desaturate(rgb, np.full(rgb.shape[:2], fade[0], dtype=np.float32)) * fade[1]
            rgb, smooth, sx, sy = damage(rgb, smooth, recipe, rng, size)
            if stem in ("LH_StoneCream", "LH_PodiumStone", "LH_StoneTrim", "LH_BrickRed", "LR_TableWood",
                        "LR_Wood", "WH_Stone", "WH_Furniture"):
                import runpy
                helpers = runpy.run_path(os.path.join(REPO, "Art/blender/weathering.py"))
                out = albedo.copy()
                out[..., :3] = rgb
                out = helpers["coastal_wear"](out, stem, stone=recipe == "masonry", indoors=recipe == "wood")
                rgb = out[..., :3]
                if globals().get("ALBEDO_ONLY"):
                    write(os.path.join(OUT_ROOT, pack, name), out)
                    done.append(stem)
                    continue
            normal_name = stem + "_Normal.png"
            if sx is not None and os.path.exists(os.path.join(tex_dir, normal_name)):
                normal = read(original(pack, normal_name))
                if normal.shape[0] == size and normal.shape[1] == size:
                    write(os.path.join(OUT_ROOT, pack, normal_name), bend_normal(normal, sx, sy))
            if recipe == "prop":
                covered = (albedo[:, :, :3] @ LUMA > 0.03)[:, :, None]      # keep the atlas background
                rgb = np.where(covered, rgb, albedo[:, :, :3])
            out = albedo.copy()
            out[:, :, :3] = rgb
            write(os.path.join(OUT_ROOT, pack, name), out)
            ms_name = stem + "_MetallicSmoothness.png"
            if os.path.exists(os.path.join(tex_dir, ms_name)):
                ms = read(original(pack, ms_name))
                if ms.shape[0] == size and ms.shape[2] == 4:
                    ms = ms.copy()
                    ms[:, :, :3] *= metal[:, :, None]
                    ms[:, :, 3] *= smooth
                    write(os.path.join(OUT_ROOT, pack, ms_name), ms)
            done.append("%s/%s:%s" % (pack, material, recipe))
    print("weather_textures:", len(done), "materials:", " ".join(done))


main()
