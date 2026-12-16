# Sea rocks v2 (world look pass, 2026-12-15; run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Replaces the v1 faceted boulders (art review 2026-12-15: "smooth rounded lumps", "yellow polka-dot lichen", no waterline
# contact) with the art bible's rock language (04-art-direction.md "Shapes"): every rock is a stack of fractured slabs,
# flat break faces, slight taper and offset per layer, so it reads as layered sea stone from 10-60 m.
# Outputs (Art/models/export), each with <Name>_LOD0 / _LOD1 meshes (LOD1 = decimated LOD0, same UVs):
#   SeaRocks_A / _B / _C   the three Sea1 outcrops (3, 5, 8 rocks; tallest 5.6 / 7.0 / 4.4 m above the still water)
#   Reef                   12 low rocks 0.15-0.75 m above the water (under the 0.9 m seated eye) over ~7 x 5 m (beside the route; "steer around"; inside 4 m of its centre)
# Texture: ONE shared 2048 atlas SR_Rock (Albedo, Normal, MetallicSmoothness) baked in Cycles from a procedural sea-stone
# material that uses the world height above the still water: dark wet base, a pale barnacle band at the waterline,
# stone with strata and cracks above, moss and muted lichen in patches on up-facing faces. One material for every rock.
# Frame: origin = cluster centre on the still water (Blender Z up; export = Unity Y up, as sea1_props.py).
# Re-runs to the same result (fixed seeds). Writes Art/textures/SeaRocks/SR_Rock_*.png.
import math
import os
import random

import bmesh
import bpy
import numpy as np
from mathutils import Vector, noise

REPO = "/Users/ethan/develop/game-unity"
EXPORT_DIR = REPO + "/Art/models/export"
TEX_DIR = REPO + "/Art/textures/SeaRocks"
OUT_COLLECTION = "SeaRocks"
MAT_NAME = "SR_Rock"
SIZE = 4096   # user 2026-12-15: one level only, push realism (< 750 k tris); one atlas for every rock
SINK = 1.2      # every rock reaches this far under the still water, m
LOD1_RATIO = 0.4
# Smart UV angle: the decimated sculpt is bumpy everywhere; a low limit cut it into thousands of chips (wasted atlas,
# seams everywhere), so islands follow only the big turns of the rock.
UV_ANGLE = 66

# name -> (seed, rocks): centre (x, y) on the water, half extents (x, y), top above the water (m). First rock = the stack.
CLUSTERS = {
    "SeaRocks_A": (11, [
        ((0.0, 0.0), (2.6, 2.1), 5.6),
        ((2.9, -1.4), (1.7, 1.4), 1.6),
        ((-2.4, 1.9), (1.2, 1.0), 0.7),
    ]),
    "SeaRocks_B": (29, [
        ((0.0, 0.0), (3.0, 2.5), 7.0),
        ((-3.4, -0.9), (2.1, 1.8), 3.4),
        ((2.9, 2.2), (1.7, 1.5), 1.9),
        ((3.6, -2.0), (1.2, 1.0), 0.9),
        ((-1.1, 3.4), (1.0, 0.9), 0.5),
    ]),
    "SeaRocks_C": (47, [
        ((0.0, 0.0), (2.3, 2.0), 4.4),
        ((3.4, 1.0), (2.1, 1.8), 3.6),
        ((-3.1, 1.3), (1.8, 1.5), 2.2),
        ((1.2, -3.1), (1.6, 1.4), 1.6),
        ((-2.0, -2.6), (1.3, 1.1), 1.1),
        ((5.6, -1.3), (1.1, 1.0), 0.8),
        ((-5.2, -1.2), (1.0, 0.8), 0.55),
        ((2.1, 3.8), (0.9, 0.8), 0.45),
    ]),
    "Reef": (23, [
        ((0.0, 0.0), (1.5, 1.1), 0.75),
        ((2.1, -0.9), (1.2, 0.9), 0.6),
        ((-1.7, -1.4), (1.0, 1.1), 0.7),
        ((0.6, 1.9), (0.9, 0.7), 0.4),
        ((-2.6, 0.9), (0.7, 0.6), 0.3),
        ((3.4, 1.0), (0.7, 0.8), 0.35),
        ((4.4, -1.6), (0.6, 0.5), 0.2),
        ((-4.0, -1.8), (0.8, 0.6), 0.25),
        ((-0.6, -2.9), (0.6, 0.5), 0.15),
        ((1.8, 2.9), (0.5, 0.5), 0.2),
        ((-3.3, 2.6), (0.5, 0.4), 0.15),
        ((4.9, 0.6), (0.5, 0.4), 0.18),
    ]),
}
# The reef stays inside a 4 m radius of its centre (the "near the reef" hint fires at 8 m; Quest3ArtPrefabTests).
REEF_SPREAD = 0.66
CLUSTERS["Reef"] = (CLUSTERS["Reef"][0], [((x * REEF_SPREAD, y * REEF_SPREAD), h, t) for (x, y), h, t in CLUSTERS["Reef"][1]])
# Clusters sit side by side along X while baking (heights stay world heights above the water at z = 0).
BAKE_SPACING = 40.0   # the island rim spans ~35 m


# ---------------------------------------------------------------- scene helpers

def collection():
    col = bpy.data.collections.get(OUT_COLLECTION)
    if col is not None:
        for o in list(col.objects):
            me = o.data
            bpy.data.objects.remove(o)
            if me is not None and me.users == 0:
                bpy.data.meshes.remove(me)
    else:
        col = bpy.data.collections.new(OUT_COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


# ---------------------------------------------------------------- geometry (v3: sculpted high poly -> baked low poly)
#
# v3 (user 2026-12-15: "the rocks are not realistic; side on, from the jetty, a cluster reads as one piece"): a cluster is
# no longer a few stacked convex slabs. Every rock is a broad, wave-worn mass (overlapping lumps, wider at the water than
# at the top), the cluster stands on a wave-cut platform awash at the waterline, scree boulders lie around it, and the
# surface carries what makes sea stone read as real at 5-60 m: a notch cut by the waves at the waterline, horizontal
# bedding grooves, vertical joint cracks and broken, lumpy relief. That detail lives in a dense HIGH mesh (voxel remesh +
# displacement), which is decimated to the LOW mesh the game uses (<= 3 k tris) and baked into its normal map.

def jitter_hull(bm, rng, centre, half, z0, z1, n=30, squash_top=0.35, cuts=4):
    """One lump: convex hull of points on a jittered rounded box (squarish cross-section, slight taper) from z0 (under
    water) to z1 (top), clipped by `cuts` random fracture planes so it keeps flat broken faces (blocky, not a cone)."""
    pts = []
    yaw = rng.uniform(0, math.pi)
    cy_, sy_ = math.cos(yaw), math.sin(yaw)
    for k in range(n):
        a = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / 8
        ca, sa = math.cos(a), math.sin(a)
        sq = 1.0 / (abs(ca) ** 3 + abs(sa) ** 3) ** (1.0 / 3.0)       # squarish (superellipse m = 3)
        t = rng.random()
        z = z0 + (z1 - z0) * t
        r = sq * (1.0 - squash_top * t ** 3) * rng.uniform(0.85, 1.05)
        lx, ly = ca * half[0] * r, sa * half[1] * r
        pts.append(Vector((centre.x + cy_ * lx - sy_ * ly, centre.y + sy_ * lx + cy_ * ly, z)))
    for _ in range(4):                                # broken, uneven top (no point, no sawn-off plane)
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(0.2, 0.7)
        pts.append(Vector((centre.x + math.cos(a) * half[0] * r, centre.y + math.sin(a) * half[1] * r,
                           z1 - rng.uniform(0.0, 0.18) * (z1 - z0))))
    mid = Vector((centre.x, centre.y, 0.5 * (z0 + z1)))
    for _ in range(cuts):
        a = rng.uniform(0, 2 * math.pi)
        nrm = Vector((math.cos(a), math.sin(a), rng.uniform(-0.3, 0.9))).normalized()
        d = rng.uniform(0.5, 0.85) * (abs(nrm.x) * half[0] + abs(nrm.y) * half[1] + abs(nrm.z) * 0.5 * (z1 - z0))
        for p in pts:
            tt = (p - mid).dot(nrm)
            if tt > d:
                p -= nrm * (tt - d)
    verts = [bm.verts.new(p) for p in pts]
    hull = bmesh.ops.convex_hull(bm, input=verts, use_existing_faces=False)
    loose = list({v for key in ("geom_interior", "geom_unused") for v in hull.get(key, [])
                  if isinstance(v, bmesh.types.BMVert) and v.is_valid and not v.link_faces})
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")


def add_mass(bm, rng, centre, half, top):
    """One rock: a broad lower lump to about half its height, narrower leaning lumps above it up to `top`."""
    height = top + SINK
    jitter_hull(bm, rng, centre, (half[0] * 1.15, half[1] * 1.15), -SINK, -SINK + height * rng.uniform(0.45, 0.6), squash_top=0.3)
    lumps = 1 if top < 1.2 else (2 if top < 3.5 else 3)
    lean = Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), 0.0))
    for k in range(lumps):
        f = (k + 1) / lumps
        c = centre + lean * height * f + Vector((rng.uniform(-0.2, 0.2) * half[0], rng.uniform(-0.2, 0.2) * half[1], 0))
        s = 1.0 - 0.35 * f
        z1 = top if k == lumps - 1 else -SINK + height * rng.uniform(0.6, 0.85)
        jitter_hull(bm, rng, c, (half[0] * s * rng.uniform(0.75, 1.0), half[1] * s * rng.uniform(0.75, 1.0)),
                    -SINK + height * 0.2 * f, z1, squash_top=0.4)


def cluster_parts(bm, rng, rocks):
    """The rocks, the wave-cut platform joining them at the waterline, and scree boulders around them."""
    for (x, y), half, top in rocks:
        add_mass(bm, rng, Vector((x, y, 0.0)), half, top)
    big = [r for r in rocks if r[2] >= 1.0]
    for (x, y), half, top in big:
        # Platform: a low, wide ledge whose top is awash (0.05-0.3 m) around each big rock.
        jitter_hull(bm, rng, Vector((x, y, 0.0)), (half[0] * 1.7, half[1] * 1.7), -SINK, rng.uniform(0.05, 0.3), n=34, squash_top=0.5, cuts=2)
    for (x, y), half, top in rocks:
        for _ in range(2 if top >= 1.0 else 0):
            a = rng.uniform(0, 2 * math.pi)
            d = rng.uniform(1.25, 1.9)
            sz = rng.uniform(0.25, 0.6) * min(half)
            c = Vector((x + math.cos(a) * half[0] * d, y + math.sin(a) * half[1] * d, 0.0))
            jitter_hull(bm, rng, c, (sz * rng.uniform(0.8, 1.3), sz * rng.uniform(0.8, 1.3)), -SINK * 0.6,
                        rng.uniform(0.1, 0.55) * sz + 0.1, n=18, squash_top=0.5, cuts=3)


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def sculpt(obj, seed, voxel, scale):
    """Voxel remesh (one closed body, softened joins), then displacement along the normal."""
    mod = obj.modifiers.new("Remesh", "REMESH")
    mod.mode = "VOXEL"
    mod.voxel_size = voxel
    mod.use_smooth_shade = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    rng = random.Random(seed)
    s1, s2, s3, s4 = (Vector((rng.uniform(0, 90), rng.uniform(0, 90), rng.uniform(0, 90))) for _ in range(4))
    me = obj.data
    me.calc_normals_split() if hasattr(me, "calc_normals_split") else None
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()
    moves = []
    for v in bm.verts:
        p, n = v.co, v.normal
        side = 1.0 - abs(n.z)                                        # vertical faces carry grooves and joints
        big = noise.fractal(p * 0.22 + s1, 0.65, 2.0, 4) * 0.32 * scale
        # Crisp, broken surface: ridged noise gives sharp crests and pits instead of a doughy wobble.
        mid = (noise.ridged_multi_fractal(p * 0.9 + s2, 1.0, 2.1, 3, 1.0, 2.0) - 1.0) * 0.07 * scale
        phase = p.z * 1.9 + 0.7 * noise.noise(p * 0.3 + s3)
        t = phase - math.floor(phase)
        bedding = max(0.0, 1.0 - abs(t - 0.5) / 0.06) * 0.1 * side
        d, _ = noise.voronoi(Vector((p.x * 0.32, p.y * 0.32, 0.0)) + s4)
        joint = max(0.0, 1.0 - (d[1] - d[0]) / 0.06) * 0.2 * side * smoothstep(-0.5, 0.4, p.z)
        notch = smoothstep(-0.45, 0.0, p.z) * (1.0 - smoothstep(0.25, 0.7, p.z)) * 0.16 * side * scale
        moves.append((v, n * (big + mid - bedding - joint - notch)))
    for v, m in moves:
        v.co += m
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = True


def build_high(col, name, seed, rocks, voxel, scale):
    rng = random.Random(seed)
    bm = bmesh.new()
    cluster_parts(bm, rng, rocks)
    me = bpy.data.meshes.new(name + "_HIGH")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(me.name, me)
    col.objects.link(obj)
    sculpt(obj, seed, voxel, scale)
    return obj


def build_low(col, high, name, target):
    me = high.data.copy()
    me.name = name + "_LOD0"
    obj = bpy.data.objects.new(me.name, me)
    col.objects.link(obj)
    obj.location = high.location
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = min(1.0, target / max(1, len(me.polygons) * 2))
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    tri = obj.modifiers.new("Tri", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier=tri.name)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


# ---------------------------------------------------------------- UVs and material

def unwrap(objs):
    """UVs for the baked atlas. Smart UV on the bumpy sculpt cuts it into thousands of chips, so every LOW mesh is
    projected through a heavily smoothed proxy with the same topology (islands follow the macro shape), the UVs are
    copied back loop by loop, then texel density is evened out and the islands packed on the real meshes."""
    proxies = []
    for o in objs:
        me = o.data.copy()
        bm = bmesh.new()
        bm.from_mesh(me)
        for _ in range(40):
            bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        bm.to_mesh(me)
        bm.free()
        p = bpy.data.objects.new(o.name + "_UVProxy", me)
        o.users_collection[0].objects.link(p)
        p.location = o.location
        proxies.append(p)
    bpy.ops.object.select_all(action="DESELECT")
    for p in proxies:
        p.select_set(True)
    bpy.context.view_layer.objects.active = proxies[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(UV_ANGLE), island_margin=0.002, area_weight=1.0, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for o, p in zip(objs, proxies):
        if not o.data.uv_layers:
            o.data.uv_layers.new(name="UVMap")
        src = p.data.uv_layers.active.data
        dst = o.data.uv_layers.active.data
        for i in range(len(dst)):
            dst[i].uv = src[i].uv
        me = p.data
        bpy.data.objects.remove(p)
        bpy.data.meshes.remove(me)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.003, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def hexcol(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (lin[0], lin[1], lin[2], 1.0)


def rock_material():
    """Procedural sea stone, driven by world height z (water at 0) and the up-facing normal (art bible palette)."""
    mat = bpy.data.materials.get(MAT_NAME) or bpy.data.materials.new(MAT_NAME)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    N = nt.nodes.new
    L = nt.links.new
    out = N("ShaderNodeOutputMaterial")
    geo = N("ShaderNodeNewGeometry")
    sep = N("ShaderNodeSeparateXYZ")
    L(geo.outputs["Position"], sep.inputs[0])
    sepn = N("ShaderNodeSeparateXYZ")
    L(geo.outputs["Normal"], sepn.inputs[0])

    def math_(op, a, b=0.0, clamp=False):
        m = N("ShaderNodeMath")
        m.operation = op
        m.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)):
                m.inputs[i].default_value = v
            else:
                L(v, m.inputs[i])
        return m.outputs[0]

    def mrange(v, a, b):
        r = N("ShaderNodeMapRange")
        r.clamp = True
        L(v, r.inputs["Value"])
        r.inputs["From Min"].default_value = a
        r.inputs["From Max"].default_value = b
        return r.outputs["Result"]

    def tex_noise(scale, detail=4.0, rough=0.55):
        t = N("ShaderNodeTexNoise")
        t.inputs["Scale"].default_value = scale
        t.inputs["Detail"].default_value = detail
        t.inputs["Roughness"].default_value = rough
        L(geo.outputs["Position"], t.inputs["Vector"])
        return t.outputs["Fac"]

    def mix(fac, a, b):
        m = N("ShaderNodeMix")
        m.data_type = "RGBA"
        m.blend_type = "MIX"
        L(fac, m.inputs["Factor"]) if not isinstance(fac, float) else None
        if isinstance(fac, float):
            m.inputs["Factor"].default_value = fac
        for sock, v in ((m.inputs[6], a), (m.inputs[7], b)):
            if isinstance(v, tuple):
                sock.default_value = v
            else:
                L(v, sock)
        return m.outputs[2]

    z = sep.outputs["Z"]
    up = sepn.outputs["Z"]

    def photo(asset, kind, tile_m, colour=True):
        """Poly Haven CC0 photo texture (Art/textures/polyhaven/<asset>), box-projected in world space, `tile_m` per repeat."""
        path = "%s/Art/textures/polyhaven/%s/%s_%s.jpg" % (REPO, asset, asset, kind)
        img = bpy.data.images.load(path, check_existing=True)
        if not colour:
            img.colorspace_settings.name = "Non-Color"
        t = N("ShaderNodeTexImage")
        t.image = img
        t.projection = "BOX"
        t.projection_blend = 0.3
        sc = N("ShaderNodeVectorMath")
        sc.operation = "SCALE"
        L(geo.outputs["Position"], sc.inputs[0])
        sc.inputs["Scale"].default_value = 1.0 / tile_m
        L(sc.outputs[0], t.inputs["Vector"])
        return t

    # Stone body (v3.1, user 2026-12-15: free online materials for realism): the photo-scanned weathered rock face
    # rock_face_03 (Poly Haven, CC0), 2.7 m a tile, its brown pulled to the art bible's grey sea stone.
    face = photo("rock_face_03", "Diffuse", 2.7)
    hsv = N("ShaderNodeHueSaturation")
    hsv.inputs["Saturation"].default_value = 0.3
    hsv.inputs["Value"].default_value = 1.05
    L(face.outputs["Color"], hsv.inputs["Color"])
    body = mix(0.3, hsv.outputs["Color"], hexcol("#8C8780"))
    body = mix(mrange(tex_noise(0.18, 2.0), 0.25, 0.75), mix(0.35, body, hexcol("#55514D")), body)   # large tonal patches
    strata = math_("MULTIPLY", math_("SINE", math_("ADD", math_("MULTIPLY", z, 5.5), tex_noise(1.2, 2.0))), 0.5)
    body = mix(math_("MULTIPLY", mrange(strata, 0.1, 0.5), 0.2), body, hexcol("#6E6963"))
    face_height = photo("rock_face_03", "Displacement", 2.7, colour=False)
    face_rough = photo("rock_face_03", "Rough", 2.7, colour=False)
    moss_photo = photo("mossy_rock", "Diffuse", 3.0)
    crack = math_("MULTIPLY", 0.0, 0.0)   # cracks come from the photo now
    # Moss (#6F8F4F) and muted ochre lichen on up-facing faces above the spray line, in patches (never dots).
    upf = mrange(up, 0.45, 0.85)
    dry = mrange(z, 0.9, 1.8)
    moss = math_("MULTIPLY", math_("MULTIPLY", upf, dry), mrange(tex_noise(0.8, 4.0), 0.5, 0.62))
    moss_col = mix(0.25, moss_photo.outputs["Color"], hexcol("#6F8F4F"))
    body = mix(math_("MULTIPLY", moss, 0.85), body, moss_col)
    lichen = math_("MULTIPLY", math_("MULTIPLY", mrange(up, 0.1, 0.6), dry), mrange(tex_noise(1.7, 5.0), 0.6, 0.68))
    body = mix(math_("MULTIPLY", lichen, 0.55), body, hexcol("#A8935E"))
    # Barnacle band at the waterline (pale, speckled), then the dark wet base below it.
    zj = math_("ADD", z, math_("MULTIPLY", math_("SUBTRACT", tex_noise(2.5, 2.0), 0.5), 0.25))
    band = math_("MULTIPLY", mrange(zj, -0.15, 0.08), math_("SUBTRACT", 1.0, mrange(zj, 0.35, 0.6)))
    speck = mrange(tex_noise(22.0, 2.0, 0.7), 0.45, 0.6)
    body = mix(math_("MULTIPLY", band, math_("ADD", 0.35, math_("MULTIPLY", speck, 0.45))), body, hexcol("#B8B2A6"))
    wet = math_("SUBTRACT", 1.0, mrange(zj, -0.1, 0.55))
    body = mix(math_("MULTIPLY", wet, 0.8), body, hexcol("#4E4B4A"))
    # Bake target for albedo: emission of the colour.
    emit = N("ShaderNodeEmission")
    L(body, emit.inputs["Color"])
    # PBR: roughness 0.85 dry, 0.5 wet; bump from noise + cracks.
    rough = math_("SUBTRACT", mrange(face_rough.outputs["Color"], 0.0, 1.0), math_("MULTIPLY", wet, 0.4))
    bump = N("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.8
    bump.inputs["Distance"].default_value = 0.06
    L(math_("ADD", face_height.outputs["Color"], math_("MULTIPLY", tex_noise(3.0, 6.0, 0.6), 0.25)), bump.inputs["Height"])
    bsdf = N("ShaderNodeBsdfPrincipled")
    L(body, bsdf.inputs["Base Color"])
    L(rough, bsdf.inputs["Roughness"])
    L(bump.outputs["Normal"], bsdf.inputs["Normal"])
    L(bsdf.outputs[0], out.inputs["Surface"])
    mat["emit_node"] = emit.name
    mat["bsdf_node"] = bsdf.name
    return mat


# ---------------------------------------------------------------- bake (same method as repair_table.py)

def bake(pairs, mat):
    """Bakes each HIGH mesh onto its LOW mesh (selected to active) into the one shared atlas."""
    scene = bpy.context.scene
    old_engine = scene.render.engine
    try:
        scene.render.engine = "CYCLES"
    except TypeError as e:
        raise RuntimeError("Cycles needed for baking: %s" % e)
    scene.cycles.samples = 4
    scene.cycles.device = "CPU"
    images = {}
    for kind in ("Albedo", "Normal", "Rough"):
        name = MAT_NAME + "_" + kind
        img = bpy.data.images.get(name)
        if img is not None:
            bpy.data.images.remove(img)
        img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=False)
        if kind != "Albedo":
            img.colorspace_settings.name = "Non-Color"
        images[kind] = img
    nt = mat.node_tree
    out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    t = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
    t.name = "BakeTarget"

    def target(img, use_emit):
        src = nt.nodes[mat["emit_node"] if use_emit else mat["bsdf_node"]]
        nt.links.new(src.outputs[0], out.inputs["Surface"])
        t.image = img
        nt.nodes.active = t

    bk = scene.render.bake
    bk.margin = 6
    bk.use_selected_to_active = True
    bk.cage_extrusion = 0.25
    bk.max_ray_distance = 0.6
    bk.normal_space = "TANGENT"
    bk.normal_r, bk.normal_g, bk.normal_b = "POS_X", "POS_Y", "POS_Z"   # OpenGL = Unity
    for kind, bake_type, emit in (("Albedo", "EMIT", True), ("Rough", "ROUGHNESS", False), ("Normal", "NORMAL", False)):
        target(images[kind], emit)
        for i, (high, low) in enumerate(pairs):
            bpy.ops.object.select_all(action="DESELECT")
            high.select_set(True)
            low.select_set(True)
            bpy.context.view_layer.objects.active = low
            bk.use_clear = i == 0
            bpy.ops.object.bake(type=bake_type)
    target(images["Albedo"], False)   # leave the BSDF on the output, showing the baked albedo node idle
    bk.use_selected_to_active = False
    scene.render.engine = old_engine

    os.makedirs(TEX_DIR, exist_ok=True)
    for kind in ("Albedo", "Normal"):
        images[kind].filepath_raw = "%s/%s_%s.png" % (TEX_DIR, MAT_NAME, kind)
        images[kind].file_format = "PNG"
        images[kind].save()
    r = np.empty(SIZE * SIZE * 4, dtype=np.float32)
    images["Rough"].pixels.foreach_get(r)
    r = r.reshape(-1, 4)
    ms = np.zeros_like(r)
    ms[:, 3] = 1.0 - r[:, 0]
    old = bpy.data.images.get(MAT_NAME + "_MS")
    if old is not None:
        bpy.data.images.remove(old)
    msi = bpy.data.images.new(MAT_NAME + "_MS", SIZE, SIZE, alpha=True)
    msi.colorspace_settings.name = "Non-Color"
    msi.pixels.foreach_set(ms.ravel())
    msi.filepath_raw = "%s/%s_MetallicSmoothness.png" % (TEX_DIR, MAT_NAME)
    msi.file_format = "PNG"
    msi.save()


# ---------------------------------------------------------------- LODs and export

def make_lod1(lod0):
    me = lod0.data.copy()
    me.name = lod0.name.replace("_LOD0", "_LOD1")
    obj = bpy.data.objects.new(me.name, me)
    for c in lod0.users_collection:
        c.objects.link(obj)
    obj.location = lod0.location
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = LOD1_RATIO
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def export(objs, name):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    saved = {}
    for o in objs:
        saved[o.name] = o.location.copy()
        o.location = (0.0, 0.0, 0.0)
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    out = os.path.join(EXPORT_DIR, name)
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    for o in objs:
        o.location = saved[o.name]
    return out


# name -> (voxel m, relief scale, LOD0 triangle target). Targets keep A < B < C; user 2026-12-15: one level only, the
# scene may go up to 750 k tris, so an outcrop <= 12 k and the island rim <= 16 k (04-art-direction.md asset specs).
SPECS = {
    "SeaRocks_A": (0.07, 1.0, 7000),
    "SeaRocks_B": (0.07, 1.0, 10000),
    "SeaRocks_C": (0.07, 1.0, 11000),
    "Reef": (0.045, 0.45, 5000),
    "IslandRim": (0.09, 0.9, 16000),
}


def island_rim_rocks():
    """Rocks along the lighthouse islet's shore (the pack's Island_LOD0 outline, read by sea1_props.py): the islet was a
    1.7 m thin slab that read as one flat piece from the boat. 1.2-3.4 m tall, gaps between them, the jetty lane and the
    path from the jetty to the door kept clear (Blender -Y side, |x| < 5 m)."""
    src = open(REPO + "/Art/blender/sea1_props.py").read()
    src = src[:src.rindex("main()")]
    ns = {"__name__": "sea1_props_lib"}
    exec(src, ns)
    centre, radius = ns["island_outline"](96)
    rng = random.Random(53)
    rocks = []
    bins = len(radius)
    i = 0
    while i < bins:
        theta = -math.pi + (i + 0.5) * 2 * math.pi / bins
        rr = radius[i] + rng.uniform(0.2, 1.4)
        x, y = centre[0] + math.cos(theta) * rr, centre[1] + math.sin(theta) * rr
        span = rng.randint(4, 8)
        if not (y < -4.0 and abs(x) < 5.0):
            half = (rng.uniform(1.3, 2.4), rng.uniform(1.1, 2.0))
            top = rng.choice((1.2, 1.6, 2.0, 2.6, 3.4)) * rng.uniform(0.85, 1.05)
            rocks.append(((x, y), half, top))
        i += span
    for name in ("Island_LOD0", "Island_LOD1"):
        o = bpy.data.objects.get(name)
        if o is not None:
            o.hide_set(True)
    return rocks


def main():
    col = collection()
    mat = rock_material()
    clusters = dict(CLUSTERS)
    clusters["IslandRim"] = (61, island_rim_rocks())
    pairs = []
    x = 0.0
    for name, (seed, rocks) in clusters.items():
        voxel, scale, target = SPECS[name]
        high = build_high(col, name, seed, rocks, voxel, scale)
        high.data.materials.append(mat)
        low = build_low(col, high, name, target)
        high.location = low.location = (x, 0.0, 0.0)
        pairs.append((high, low))
        x += BAKE_SPACING if name != "SeaRocks_C" else BAKE_SPACING * 1.5
    bpy.context.view_layer.update()
    unwrap([low for _, low in pairs])
    bake(pairs, mat)
    report = {}
    for high, low in pairs:
        name = low.name[:-5]
        lod1 = make_lod1(low)
        lod1.hide_set(True)
        high.hide_set(True)
        export([low, lod1], name + ".fbx")
        report[name] = (tris(high), tris(low), tris(lod1))
    print("SEA ROCKS v3", report)
    return report


REPORT = main()
