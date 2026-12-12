# Rowboat albedo repaint (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: the delivered RB_Atlas_Albedo has a swirly, high-contrast burl grain that reads as noise in VR (user report
# 2026-12-12). This keeps the atlas layout, the low-frequency paint of the original (tone groups, algae, cushion) and
# the nails, and replaces the grain by a straight grain along each part's long axis, with baked contact shading.
# Input : Assets/_Game/Art/Models/Quest3/RowBoat (FBX + original albedo, backed up once to Art/textures/RowBoat/original)
# Output: Art/textures/RowBoat/RB_Atlas_Albedo.png (copy it over the Assets file, then reimport)
# Re-runs to the same result (fixed seeds, fixed samples).
import os
import shutil

import bmesh
import bpy
import numpy as np

REPO = "/Users/ethan/develop/game-unity"
PACK = REPO + "/Assets/_Game/Art/Models/Quest3/RowBoat"
OUT_DIR = REPO + "/Art/textures/RowBoat"
ORIGINAL = OUT_DIR + "/original/RB_Atlas_Albedo.png"
OUT = OUT_DIR + "/RB_Atlas_Albedo.png"
SIZE = 2048
COLLECTION = "RowBoat_src"
BAKE_OBJECTS = ["Boat_Static_LOD0", "Oar_L_LOD0", "Oar_R_LOD0"]


def ensure_import():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
        bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children[col.name]
        bpy.ops.import_scene.fbx(filepath=PACK + "/Models/RowBoat_Quest3.fbx")
    return col


def sock(node, identifier, output=False):
    return next(s for s in (node.outputs if output else node.inputs) if s.identifier == identifier)


def tag_parts(obj):
    """Per loose part: grain axis (longest box axis), tone (-1..1), keep (1 = not wood: cushion, brass)."""
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    grain = np.zeros((len(bm.verts), 3), dtype=np.float32)
    tone = np.zeros(len(bm.verts), dtype=np.float32)
    keep = np.zeros(len(bm.verts), dtype=np.float32)
    seen = set()
    index = 0
    for v in bm.verts:
        if v.index in seen:
            continue
        stack = [v]
        comp = []
        seen.add(v.index)
        while stack:
            a = stack.pop()
            comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in seen:
                    seen.add(b.index)
                    stack.append(b)
        pts = np.array([c.co[:] for c in comp])
        lo, hi = pts.min(0), pts.max(0)
        size = hi - lo
        axis = np.zeros(3, dtype=np.float32)
        axis[int(np.argmax(size))] = 1.0
        # Stable pseudo-random tone from the part's centre (not from the part order).
        centre = (lo + hi) * 0.5
        t = float(np.modf(np.sin(centre[0] * 12.9898 + centre[1] * 78.233 + centre[2] * 37.719) * 43758.5453)[0])
        # Not wood: the seat cushion (0.56 x 0.2 x 0.06 m on the thwart) and the small brass fittings.
        is_cushion = obj.name.startswith("Boat") and abs(size[0] - 0.56) < 0.03 and abs(size[2] - 0.06) < 0.02
        is_fitting = obj.name.startswith("Boat") and float(size.max()) < 0.06
        for c in comp:
            grain[c.index] = axis
            tone[c.index] = t
            keep[c.index] = 1.0 if (is_cushion or is_fitting) else 0.0
        index += 1
    bm.free()
    for name, kind, data in (("grain", "FLOAT_VECTOR", grain), ("tone", "FLOAT", tone), ("keep", "FLOAT", keep)):
        attr = me.attributes.get(name)
        if attr is not None:
            me.attributes.remove(attr)
        attr = me.attributes.new(name, kind, "POINT")
        attr.data.foreach_set("vector" if kind == "FLOAT_VECTOR" else "value", data.ravel())
    return index


def build_bake_material(image):
    mat = bpy.data.materials.get("RB_Bake")
    if mat is not None:
        bpy.data.materials.remove(mat)
    mat = bpy.data.materials.new("RB_Bake")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    N = nt.nodes.new
    L = nt.links.new

    def vmath(op, a, b=None, scale=None):
        n = N("ShaderNodeVectorMath")
        n.operation = op
        L(a, n.inputs[0])
        if b is not None:
            L(b, n.inputs[1])
        if scale is not None:
            s = sock(n, "Scale")
            if isinstance(scale, (int, float)):
                s.default_value = scale
            else:
                L(scale, s)
        return n

    def fmath(op, a, b):
        n = N("ShaderNodeMath")
        n.operation = op
        for i, x in enumerate((a, b)):
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                L(x, n.inputs[i])
        return n.outputs[0]

    def attr(name):
        n = N("ShaderNodeAttribute")
        n.attribute_name = name
        return n

    coord = N("ShaderNodeTexCoord")
    pos = sock(coord, "Object", True)
    grain = sock(attr("grain"), "Vector", True)
    tone = sock(attr("tone"), "Fac", True)
    keep = sock(attr("keep"), "Fac", True)

    along = vmath("DOT_PRODUCT", pos, grain)
    along_value = sock(along, "Value", True)
    along_vec = vmath("SCALE", grain, scale=along_value)
    perp = vmath("SUBTRACT", pos, sock(along_vec, "Vector", True))
    # Grain space: 1 across the grain, 0.035 along it (long streaks), decorrelated per part by the tone.
    stretched = vmath("SCALE", sock(along_vec, "Vector", True), scale=0.035)
    shift = vmath("SCALE", grain, scale=fmath("MULTIPLY", tone, 7.3))
    v = vmath("ADD", sock(perp, "Vector", True), sock(stretched, "Vector", True))
    v = vmath("ADD", sock(v, "Vector", True), sock(shift, "Vector", True))
    vec = sock(v, "Vector", True)

    def noise(scale, detail, rough):
        n = N("ShaderNodeTexNoise")
        L(vec, sock(n, "Vector"))
        sock(n, "Scale").default_value = scale
        sock(n, "Detail").default_value = detail
        sock(n, "Roughness").default_value = rough
        return n.outputs[0]

    bands = noise(14.0, 2.0, 0.5)      # broad early/late wood bands, ~7 cm
    streaks = noise(70.0, 3.0, 0.6)    # the grain lines, ~1.5 cm
    fibres = noise(260.0, 2.0, 0.5)    # fine fibres, ~4 mm
    g = fmath("MULTIPLY", fmath("SUBTRACT", bands, 0.5), 0.40)
    g = fmath("ADD", g, fmath("MULTIPLY", fmath("SUBTRACT", streaks, 0.5), 0.85))
    g = fmath("ADD", g, fmath("MULTIPLY", fmath("SUBTRACT", fibres, 0.5), 0.32))
    g = fmath("ADD", g, fmath("MULTIPLY", fmath("SUBTRACT", tone, 0.0), 0.05))
    g = fmath("MULTIPLY", g, fmath("SUBTRACT", 1.0, keep))   # no grain on cushion / brass
    g = fmath("ADD", fmath("MULTIPLY", g, 0.5), 0.5)         # grain factor (1 + g) stored as g / 2 + 0.5

    comb = N("ShaderNodeCombineColor")
    L(g, comb.inputs[0])
    L(keep, comb.inputs[1])
    comb.inputs[2].default_value = 0.0
    emit = N("ShaderNodeEmission")
    L(comb.outputs[0], emit.inputs[0])
    out = N("ShaderNodeOutputMaterial")
    L(emit.outputs[0], out.inputs[0])
    tex = N("ShaderNodeTexImage")
    tex.image = image
    nt.nodes.active = tex
    tex.select = True
    return mat


def build_wear_material(image, boat):
    """R = up-facing (normal z), G = height above the keel / 0.8 m (1 for the oars), B = pointiness (convex edges)."""
    name = "RB_WearBake_Boat" if boat else "RB_WearBake_Oar"
    mat = bpy.data.materials.get(name)
    if mat is not None:
        bpy.data.materials.remove(mat)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    N = nt.nodes.new
    L = nt.links.new
    geom = N("ShaderNodeNewGeometry")
    sep_n = N("ShaderNodeSeparateXYZ")
    L(sock(geom, "Normal", True), sep_n.inputs[0])
    up = N("ShaderNodeMath")
    up.operation = "MULTIPLY_ADD"
    L(sock(sep_n, "Z", True), up.inputs[0])
    up.inputs[1].default_value = 0.5
    up.inputs[2].default_value = 0.5
    comb = N("ShaderNodeCombineColor")
    L(up.outputs[0], comb.inputs[0])
    if boat:
        coord = N("ShaderNodeTexCoord")
        sep_p = N("ShaderNodeSeparateXYZ")
        L(sock(coord, "Object", True), sep_p.inputs[0])
        height = N("ShaderNodeMath")
        height.operation = "DIVIDE"
        height.use_clamp = True
        L(sock(sep_p, "Z", True), height.inputs[0])
        height.inputs[1].default_value = 0.8
        L(height.outputs[0], comb.inputs[1])
    else:
        comb.inputs[1].default_value = 1.0
    L(sock(geom, "Pointiness", True), comb.inputs[2])
    emit = N("ShaderNodeEmission")
    L(comb.outputs[0], emit.inputs[0])
    out = N("ShaderNodeOutputMaterial")
    L(emit.outputs[0], out.inputs[0])
    tex = N("ShaderNodeTexImage")
    tex.image = image
    nt.nodes.active = tex
    tex.select = True
    return mat


def tile_noise(rng, fu, fv, octaves=3, gain=0.5):
    """Value noise in 0..1 over the atlas (same scheme as weather_textures.py)."""
    out = np.zeros((SIZE, SIZE), dtype=np.float32)
    amp, total = 1.0, 0.0
    for _ in range(octaves):
        lattice = rng.random((fv, fu)).astype(np.float32)
        x = np.arange(SIZE, dtype=np.float32) * fu / SIZE
        y = np.arange(SIZE, dtype=np.float32) * fv / SIZE
        x0, y0 = np.floor(x).astype(int) % fu, np.floor(y).astype(int) % fv
        x1, y1 = (x0 + 1) % fu, (y0 + 1) % fv
        tx, ty = x - np.floor(x), y - np.floor(y)
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        top = lattice[np.ix_(y0, x0)] * (1 - tx)[None, :] + lattice[np.ix_(y0, x1)] * tx[None, :]
        bot = lattice[np.ix_(y1, x0)] * (1 - tx)[None, :] + lattice[np.ix_(y1, x1)] * tx[None, :]
        out += amp * (top * (1 - ty)[:, None] + bot * ty[:, None])
        total += amp
        amp *= gain
        fu, fv = min(fu * 2, SIZE // 2), min(fv * 2, SIZE // 2)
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


def step(x, lo, hi):
    t = np.clip((x - lo) / (hi - lo), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def new_image(name):
    old = bpy.data.images.get(name)
    if old is not None:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    return img


def bake(objs, kind, image, material, clear=True):
    scene = bpy.context.scene
    try:
        scene.render.engine = "CYCLES"
    except TypeError as e:
        raise RuntimeError("Cycles is needed for baking: " + str(e))
    scene.cycles.samples = 1 if kind == "EMIT" else 48
    scene.cycles.use_denoising = False
    originals = {}
    hidden = {}
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        hidden[o.name] = (o.hide_render, o.hide_get())
    try:
        for i, o in enumerate(objs):
            originals[o.name] = o.material_slots[0].material
            o.material_slots[0].material = material
            # Contact shading of each object alone: the oars move at runtime, their shadow must not be painted in.
            # (hidden in the view layer too: the bake's rays also hit objects that are only render-hidden, and the
            # LOD copies sit on top of LOD0.)
            for other in col.objects:
                other.hide_render = other is not o
                other.hide_set(other is not o)
            bpy.ops.object.select_all(action="DESELECT")
            o.hide_set(False)
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.bake(type=kind, margin=12, use_clear=(clear and i == 0))
    finally:
        for o in objs:
            if o.name in originals:
                o.material_slots[0].material = originals[o.name]
        for o in col.objects:
            o.hide_render = hidden[o.name][0]
            o.hide_set(hidden[o.name][1])
    return np.array(image.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)


def blur(a, radius, passes=3):
    """Separable box blur (edge clamped), repeated: close to a Gaussian."""
    out = a.astype(np.float32)
    for _ in range(passes):
        for axis in (0, 1):
            pad = [(0, 0)] * out.ndim
            pad[axis] = (radius + 1, radius)
            c = np.cumsum(np.pad(out, pad, mode="edge"), axis=axis, dtype=np.float64)
            n = out.shape[axis]
            hi = np.take(c, np.arange(2 * radius + 1, 2 * radius + 1 + n), axis=axis)
            lo = np.take(c, np.arange(0, n), axis=axis)
            out = ((hi - lo) / (2 * radius + 1)).astype(np.float32)
    return out


def main():
    ensure_import()
    os.makedirs(os.path.dirname(ORIGINAL), exist_ok=True)
    if not os.path.exists(ORIGINAL):
        shutil.copyfile(PACK + "/Textures/RB_Atlas_Albedo.png", ORIGINAL)  # the modeler's delivery, kept once
    objs = [bpy.data.objects[n] for n in BAKE_OBJECTS]
    parts = sum(tag_parts(o) for o in objs)

    grain_img = new_image("RB_GrainBake")
    mat = build_bake_material(grain_img)
    grain = bake(objs, "EMIT", grain_img, mat)
    ao_img = new_image("RB_AOBake")
    next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE").image = ao_img
    ao = bake(objs, "AO", ao_img, mat)[:, :, 0]

    wear_img = new_image("RB_WearBake")
    bake(objs[:1], "EMIT", wear_img, build_wear_material(wear_img, True))
    wear = bake(objs[1:], "EMIT", wear_img, build_wear_material(wear_img, False), clear=False)

    src = bpy.data.images.load(ORIGINAL, check_existing=False)
    src.colorspace_settings.name = "Non-Color"  # work on the stored (sRGB-encoded) values
    orig = np.array(src.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)
    bpy.data.images.remove(src)
    rgb = orig[:, :, :3]
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    mask = (lum > 0.03).astype(np.float32)

    # Low-frequency paint of the original (island-normalised): tone groups, algae, cushion colour; no swirls.
    cover = blur(mask, 11)
    base = blur(rgb * mask[:, :, None], 11) / np.maximum(cover, 1e-4)[:, :, None]
    base_lum = base @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    # Calm the orange: less saturation, a little darker (art bible wood #6B4A2F family). Greens (algae) untouched.
    green = np.clip((base[:, :, 1] - base[:, :, 0] * 0.92) * 12.0, 0.0, 1.0)[:, :, None]
    graded = (base_lum[:, :, None] + (base - base_lum[:, :, None]) * 0.72) * 0.90
    base = graded * (1.0 - green) + base * green

    g = (grain[:, :, 0] - 0.5) * 2.0
    keep = np.clip(grain[:, :, 1], 0.0, 1.0)[:, :, None]
    shade = 0.72 + 0.28 * np.clip(ao, 0.0, 1.0)
    wood = base * (1.0 + g)[:, :, None] * shade[:, :, None]
    out = wood * (1.0 - keep) + rgb * shade[:, :, None] * keep

    # Traces of time (user request 2026-12-12), from the geometry: grey sun-bleached tops, a wet stained bilge and
    # waterline with algae, pale worn edges, dirt in the creases, scuffs and scratches.
    rng = np.random.default_rng(7)
    up = np.clip((wear[:, :, 0] - 0.5) * 2.0, 0.0, 1.0)
    height = wear[:, :, 1]
    point = wear[:, :, 2]
    blotch = tile_noise(rng, 5, 5, 4)
    patch = tile_noise(rng, 14, 14, 3)
    grit = tile_noise(rng, 160, 160, 2)
    wood_only = 1.0 - keep[:, :, 0]
    bleach = (step(up, 0.5, 0.9) * (0.35 + 0.65 * step(blotch, 0.3, 0.7)) * 0.55 * wood_only)[:, :, None]
    grey = (out @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32))[:, :, None]
    out = out + (grey - out) * bleach * 0.8
    out = out * (1.0 - bleach * 0.5) + np.array([0.58, 0.56, 0.52], dtype=np.float32) * bleach * 0.5
    wet = ((1.0 - step(height, 0.14, 0.34)) * (0.45 + 0.55 * step(patch, 0.3, 0.7)))[:, :, None]
    out = out * (1.0 - 0.38 * wet)
    algae = wet * (step(blotch, 0.45, 0.75) * 0.32)[:, :, None]
    out = out * (1.0 - algae) + np.array([0.20, 0.26, 0.13], dtype=np.float32) * algae
    crease = (np.clip(1.0 - ao, 0.0, 1.0) ** 2 * 0.45)[:, :, None]
    out = out * (1.0 - crease) + np.array([0.13, 0.11, 0.07], dtype=np.float32) * crease
    edge = (step(point, 0.56, 0.72) * (0.4 + 0.6 * grit) * 0.5 * wood_only)[:, :, None]
    out = out * (1.0 - edge) + np.array([0.66, 0.56, 0.42], dtype=np.float32) * edge
    dashes = step(tile_noise(rng, 36, 36, 2), 0.58, 0.66)      # breaks the lines into short scuffs
    scratch = (step(tile_noise(rng, 10, 420, 2, 0.6), 0.76, 0.80) * step(patch, 0.45, 0.65)
               + step(tile_noise(rng, 420, 10, 2, 0.6), 0.76, 0.80) * step(blotch, 0.5, 0.7))
    scratch = (np.clip(scratch, 0.0, 1.0) * dashes * 0.22 * wood_only)[:, :, None]
    out = out * (1.0 - scratch) + np.array([0.70, 0.62, 0.50], dtype=np.float32) * scratch
    stain = (step(patch * 0.5 + blotch * 0.5, 0.56, 0.72) * 0.22)[:, :, None]
    out = out * (1.0 - stain)
    out = out * (0.95 + 0.10 * grit)[:, :, None]

    # Knocks (user request 2026-12-12): nicks on the convex edges, scattered chips, dents and gouges, as relief in the
    # normal map and bare pale wood in the albedo.
    # Thresholds from percentiles, so the chipped area is a set share of the atlas whatever the noise's spread:
    # nicks on the sharpest 6 % (convex edges), broken up; scattered chips on 1.2 %.
    in_mask = mask > 0
    edge_t = float(np.percentile(point[in_mask][::5], 94.0))
    nick_n = tile_noise(rng, 110, 110, 2)
    chip = step(point, edge_t, edge_t + 0.05) * step(nick_n, float(np.percentile(nick_n[::4, ::4], 65.0)), float(np.percentile(nick_n[::4, ::4], 75.0)))
    flake = tile_noise(rng, 40, 40, 3) + (grit - 0.5) * 0.3
    flake_t = float(np.percentile(flake[::4, ::4], 98.8))
    chip = chip + 0.9 * step(flake, flake_t, flake_t + 0.02)
    chip = np.clip(chip, 0.0, 1.0) * wood_only * mask
    dents = stamps(rng, SIZE, 26, 0.006, 0.016) * mask
    gouges = stamps(rng, SIZE, 30, 0.002, 0.004, 10.0) * wood_only * mask
    bare = np.array([0.66, 0.57, 0.43], dtype=np.float32)
    out = out * (1.0 - 0.5 * chip)[:, :, None] + bare * (0.5 * chip)[:, :, None]
    out = out * (1.0 - 0.14 * dents)[:, :, None]
    scar = step(gouges, 0.3, 0.8) * 0.3
    out = out * (1.0 - scar)[:, :, None] + bare * scar[:, :, None]
    sx, sy = slopes(-(chip + 0.8 * dents + 0.6 * gouges), 0.9)
    normal_original = OUT_DIR + "/original/RB_Atlas_Normal.png"
    if not os.path.exists(normal_original):
        shutil.copyfile(PACK + "/Textures/RB_Atlas_Normal.png", normal_original)
    nsrc = bpy.data.images.load(normal_original, check_existing=False)
    nsrc.colorspace_settings.name = "Non-Color"
    nsrc.alpha_mode = "CHANNEL_PACKED"
    npx = np.array(nsrc.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, nsrc.channels)
    bpy.data.images.remove(nsrc)
    if npx.shape[2] == 3:
        npx = np.concatenate([npx, np.ones((SIZE, SIZE, 1), dtype=np.float32)], axis=2)
    nimg = bpy.data.images.new("RB_Atlas_Normal_new", SIZE, SIZE, alpha=True)
    nimg.colorspace_settings.name = "Non-Color"
    nimg.alpha_mode = "CHANNEL_PACKED"
    nimg.pixels.foreach_set(bend_normal(npx, sx, sy).astype(np.float32).ravel())
    nimg.filepath_raw = OUT_DIR + "/RB_Atlas_Normal.png"
    nimg.file_format = "PNG"
    nimg.save()
    bpy.data.images.remove(nimg)

    # Nails / rivets: small bright cream dots of the original, kept.
    nail = ((rgb.min(axis=2) > 0.38) & (rgb[:, :, 0] > 0.72) & (lum - base_lum > 0.16)).astype(np.float32)
    nail = np.clip(blur(nail, 1, 1) * 3.0, 0.0, 1.0)[:, :, None] * mask[:, :, None]
    out = out * (1.0 - nail) + rgb * 0.88 * nail

    # Padding: outside the islands keep the dilated colour where a neighbour island is within the blur, else original.
    inside = (cover > 0.02)[:, :, None]
    out = np.where(inside, np.clip(out, 0.0, 1.0), rgb)
    result = np.concatenate([out, orig[:, :, 3:4]], axis=2).astype(np.float32)

    name = "RB_Atlas_Albedo_new"
    old = bpy.data.images.get(name)
    if old is not None:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True)
    img.colorspace_settings.name = "Non-Color"  # values are already sRGB-encoded: write them as they are
    img.pixels.foreach_set(result.ravel())
    img.filepath_raw = OUT
    img.file_format = "PNG"
    img.save()
    img.colorspace_settings.name = "sRGB"
    print("rowboat_albedo: chipped share", round(float(chip[in_mask].mean()), 4), "dent share", round(float((dents[in_mask] > 0.2).mean()), 4))
    print("rowboat_albedo: parts", parts, "->", OUT,
          "mean", [round(float(x), 3) for x in out[mask > 0].mean(axis=0)],
          "grain range", round(float(g.min()), 2), round(float(g.max()), 2),
          "ao mean", round(float(ao[mask > 0].mean()), 2))


main()
