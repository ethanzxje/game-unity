# Lamp-room repair table (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: user request 2026-12-12 "sửa lại texture của bàn gỗ ở trên ngọn hải đăng. Thêm texture gỗ, vibe cũ và có các vết
# sứt mẻ" — the table was a flat-coloured greybox box on one cylinder. This is a real old table of the same footprint:
# top 0.60 × 0.50 m (Unity X × Z), 35 mm thick, top surface 0.74 m above the floor, three planks with gaps, an apron and
# four tapered legs; chipped edges and corners cut into the geometry (raw lighter wood inside every chip).
# Texture: unique UVs, one 1024² set baked in Cycles from a procedural old-wood material — ring grain along each part,
# grime in the corners (AO), worn lighter edges, cup rings and oil stains on the top, scratches.
# Output: Art/models/export/RepairTable.fbx (mesh RepairTable, material RT_Wood) and
#         Art/textures/RepairTable/RT_Wood_Albedo.png, RT_Wood_Normal.png (OpenGL / Unity tangent space),
#         RT_Wood_MetallicSmoothness.png (R metallic 0, A smoothness).
# Frame: origin = floor point under the table centre; Blender X = Unity X (mirrored by the exporter like every own
# prop; the table is symmetric), Blender Y = Unity Z, Blender Z = Unity Y.
# Re-runs to the same result (fixed seeds).
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector

REPO = "/Users/ethan/develop/game-unity"
EXPORT = REPO + "/Art/models/export/RepairTable.fbx"
TEX_DIR = REPO + "/Art/textures/RepairTable"
COLLECTION = "RepairTable"
SIZE = 1024

TOP_X, TOP_Y, TOP_T, TOP_Z = 0.60, 0.50, 0.035, 0.74
PLANKS, GAP = 3, 0.004
LEG_IN, LEG_TOP, LEG_BOTTOM = 0.045, 0.048, 0.036
APRON_H, APRON_T = 0.075, 0.02
BEVEL = 0.004

# Linear values of the sRGB colours: dark grain #3A2516, mid #6B4A2F (art bible weathered wood family), light #8E6A45,
# raw wood inside chips / scratches #A9865E, grime #231A12.
DARK, MID, LIGHT = (0.0423, 0.0185, 0.008), (0.147, 0.0685, 0.0284), (0.2705, 0.1441, 0.0595)
RAW = (0.3968, 0.2384, 0.1119)
GRIME = (0.0168, 0.0103, 0.006)


def clear():
    col = bpy.data.collections.get(COLLECTION)
    if col is not None:
        for o in list(col.objects):
            bpy.data.objects.remove(o)
    else:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    for me in [m for m in bpy.data.meshes if m.users == 0]:
        bpy.data.meshes.remove(me)
    return col


def box(col, name, centre, half, taper_bottom=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        sx, sy, sz = half
        if taper_bottom is not None and v.co.z < 0:
            sx, sy = taper_bottom
        v.co = Vector((v.co.x * 2 * sx, v.co.y * 2 * sy, v.co.z * 2 * sz)) + Vector(centre)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=BEVEL, segments=2, affect="EDGES", profile=0.6)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    return obj


def chip_cutter(col, rng, centre, radius):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    k = Vector((rng.uniform(0.6, 1.4), rng.uniform(0.6, 1.4), rng.uniform(0.5, 1.0)))
    for v in bm.verts:
        d = v.co.normalized()
        bump = 1.0 + 0.25 * math.sin(d.x * 7 + rng.random() * 6) * math.cos(d.y * 5)
        v.co = Vector((d.x * k.x, d.y * k.y, d.z * k.z)) * radius * bump + Vector(centre)
    me = bpy.data.meshes.new("Cutter")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Cutter", me)
    col.objects.link(obj)
    return obj


def cut(target, cutters, chip_mat):
    for c in cutters:
        c.data.materials.append(chip_mat)
        mod = target.modifiers.new("chip", "BOOLEAN")
        mod.operation = "DIFFERENCE"
        mod.solver = "EXACT"
        mod.object = c
        bpy.context.view_layer.objects.active = target
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bpy.data.objects.remove(c)


def wood_material(name, grain_axis, seed, chip=False):
    """Procedural old wood. grain_axis: 'X', 'Y' or 'Z' (the long axis of the part)."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    N, L = nt.nodes.new, nt.links.new
    rng = random.Random(seed)
    out = N("ShaderNodeOutputMaterial")
    bsdf = N("ShaderNodeBsdfPrincipled")
    emit = N("ShaderNodeEmission")
    tc = N("ShaderNodeTexCoord")
    mp = N("ShaderNodeMapping")
    rot = {"X": (0, 0, 0), "Y": (0, 0, math.pi / 2), "Z": (0, -math.pi / 2, 0)}[grain_axis]
    mp.inputs["Rotation"].default_value = rot
    mp.inputs["Location"].default_value = (rng.uniform(-5, 5), rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3))
    L(tc.outputs["Object"], mp.inputs["Vector"])
    # Rings around the grain axis (after the mapping, X) = stripes along the part on every face.
    wave = N("ShaderNodeTexWave")
    wave.wave_type = "RINGS"
    wave.rings_direction = "X"
    wave.inputs["Scale"].default_value = 14.0
    wave.inputs["Distortion"].default_value = 4.0
    wave.inputs["Detail"].default_value = 3.0
    wave.inputs["Detail Scale"].default_value = 1.5
    L(mp.outputs["Vector"], wave.inputs["Vector"])
    # Fibres: noise stretched along the grain.
    fib_map = N("ShaderNodeMapping")
    fib_map.inputs["Scale"].default_value = (4.0, 120.0, 120.0)
    L(mp.outputs["Vector"], fib_map.inputs["Vector"])
    fib = N("ShaderNodeTexNoise")
    fib.inputs["Scale"].default_value = 2.0
    fib.inputs["Detail"].default_value = 6.0
    L(fib_map.outputs["Vector"], fib.inputs["Vector"])
    grain = N("ShaderNodeMath")
    grain.operation = "MULTIPLY_ADD"
    L(wave.outputs["Fac"], grain.inputs[0])
    grain.inputs[1].default_value = 0.7
    L(fib.outputs["Fac"], grain.inputs[2])
    ramp = N("ShaderNodeValToRGB")
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.35, DARK + (1,)
    els[1].position, els[1].color = 1.05, LIGHT + (1,)
    mid = els.new(0.7)
    mid.color = MID + (1,)
    L(grain.outputs[0], ramp.inputs["Fac"])
    col = ramp.outputs["Color"]

    # Large blotchy value variation (old finish worn unevenly) and dark oil stains.
    blot = N("ShaderNodeTexNoise")
    blot.inputs["Scale"].default_value = 3.0
    blot.inputs["Detail"].default_value = 4.0
    L(mp.outputs["Vector"], blot.inputs["Vector"])
    stain_r = N("ShaderNodeMapRange")
    stain_r.inputs["From Min"].default_value = 0.6
    stain_r.inputs["From Max"].default_value = 0.72
    L(blot.outputs["Fac"], stain_r.inputs["Value"])
    mix_stain = N("ShaderNodeMix")
    mix_stain.data_type = "RGBA"
    mix_stain.blend_type = "MULTIPLY"
    L(stain_r.outputs[0], mix_stain.inputs["Factor"])
    L(col, mix_stain.inputs["A"])
    mix_stain.inputs["B"].default_value = (0.6, 0.55, 0.5, 1)
    col = mix_stain.outputs["Result"]

    if chip:
        raw = N("ShaderNodeMix")
        raw.data_type = "RGBA"
        raw.inputs["Factor"].default_value = 0.7
        L(col, raw.inputs["A"])
        raw.inputs["B"].default_value = RAW + (1,)
        col = raw.outputs["Result"]

    # Cup rings on the top (object space, only on up-facing faces near the top surface).
    geo = N("ShaderNodeNewGeometry")
    ring_total = None
    for (cx, cy, r) in ((0.12, 0.08, 0.036), (-0.17, -0.11, 0.041), (0.02, -0.15, 0.034)):
        d = N("ShaderNodeVectorMath")
        d.operation = "DISTANCE"
        L(tc.outputs["Object"], d.inputs[0])
        d.inputs[1].default_value = (cx, cy, TOP_Z)
        rr = N("ShaderNodeMath")
        rr.operation = "SUBTRACT"
        L(d.outputs["Value"], rr.inputs[0])
        rr.inputs[1].default_value = r
        ab = N("ShaderNodeMath")
        ab.operation = "ABSOLUTE"
        L(rr.outputs[0], ab.inputs[0])
        band = N("ShaderNodeMapRange")
        band.inputs["From Min"].default_value = 0.0035
        band.inputs["From Max"].default_value = 0.0
        L(ab.outputs[0], band.inputs["Value"])
        if ring_total is None:
            ring_total = band.outputs[0]
        else:
            mx = N("ShaderNodeMath")
            mx.operation = "MAXIMUM"
            L(ring_total, mx.inputs[0])
            L(band.outputs[0], mx.inputs[1])
            ring_total = mx.outputs[0]
    up = N("ShaderNodeSeparateXYZ")
    L(geo.outputs["Normal"], up.inputs[0])
    upm = N("ShaderNodeMapRange")
    upm.inputs["From Min"].default_value = 0.8
    upm.inputs["From Max"].default_value = 0.95
    L(up.outputs["Z"], upm.inputs["Value"])
    ring_m = N("ShaderNodeMath")
    ring_m.operation = "MULTIPLY"
    L(ring_total, ring_m.inputs[0])
    L(upm.outputs[0], ring_m.inputs[1])
    ring_k = N("ShaderNodeMath")
    ring_k.operation = "MULTIPLY"
    L(ring_m.outputs[0], ring_k.inputs[0])
    ring_k.inputs[1].default_value = 0.55
    mix_ring = N("ShaderNodeMix")
    mix_ring.data_type = "RGBA"
    L(ring_k.outputs[0], mix_ring.inputs["Factor"])
    L(col, mix_ring.inputs["A"])
    mix_ring.inputs["B"].default_value = GRIME + (1,)
    col = mix_ring.outputs["Result"]

    # Scratches: thin Voronoi cell borders, stretched across the grain; lighter, raw wood.
    scr_map = N("ShaderNodeMapping")
    scr_map.inputs["Scale"].default_value = (6.0, 60.0, 60.0)
    scr_map.inputs["Rotation"].default_value = (0, 0, rng.uniform(0.3, 0.6))
    L(tc.outputs["Object"], scr_map.inputs["Vector"])
    vor = N("ShaderNodeTexVoronoi")
    vor.feature = "DISTANCE_TO_EDGE"
    vor.inputs["Scale"].default_value = 3.0
    L(scr_map.outputs["Vector"], vor.inputs["Vector"])
    scr = N("ShaderNodeMapRange")
    scr.inputs["From Min"].default_value = 0.012
    scr.inputs["From Max"].default_value = 0.0
    L(vor.outputs["Distance"], scr.inputs["Value"])
    gate = N("ShaderNodeTexNoise")
    gate.inputs["Scale"].default_value = 5.0
    L(tc.outputs["Object"], gate.inputs["Vector"])
    gate_r = N("ShaderNodeMapRange")
    gate_r.inputs["From Min"].default_value = 0.5
    gate_r.inputs["From Max"].default_value = 0.65
    L(gate.outputs["Fac"], gate_r.inputs["Value"])
    scr_m = N("ShaderNodeMath")
    scr_m.operation = "MULTIPLY"
    L(scr.outputs[0], scr_m.inputs[0])
    L(gate_r.outputs[0], scr_m.inputs[1])
    mix_scr = N("ShaderNodeMix")
    mix_scr.data_type = "RGBA"
    L(scr_m.outputs[0], mix_scr.inputs["Factor"])
    L(col, mix_scr.inputs["A"])
    mix_scr.inputs["B"].default_value = RAW + (1,)
    col = mix_scr.outputs["Result"]

    # Worn edges: lighter where the bevel normal leaves the face normal.
    bev = N("ShaderNodeBevel")
    bev.samples = 8
    bev.inputs["Radius"].default_value = 0.006
    dot = N("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    L(bev.outputs[0], dot.inputs[0])
    L(geo.outputs["Normal"], dot.inputs[1])
    edge = N("ShaderNodeMapRange")
    edge.inputs["From Min"].default_value = 0.985
    edge.inputs["From Max"].default_value = 0.9
    L(dot.outputs["Value"], edge.inputs["Value"])
    edge_k = N("ShaderNodeMath")
    edge_k.operation = "MULTIPLY"
    L(edge.outputs[0], edge_k.inputs[0])
    edge_k.inputs[1].default_value = 0.6
    mix_edge = N("ShaderNodeMix")
    mix_edge.data_type = "RGBA"
    L(edge_k.outputs[0], mix_edge.inputs["Factor"])
    L(col, mix_edge.inputs["A"])
    mix_edge.inputs["B"].default_value = RAW + (1,)
    col = mix_edge.outputs["Result"]

    # Grime in the corners and gaps (ambient occlusion, short distance).
    ao = N("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.only_local = True   # the table alone, not whatever else sits in the Blender scene
    ao.inputs["Distance"].default_value = 0.05
    ao_r = N("ShaderNodeMapRange")
    ao_r.inputs["From Min"].default_value = 1.0
    ao_r.inputs["From Max"].default_value = 0.4
    L(ao.outputs["AO"], ao_r.inputs["Value"])
    mix_ao = N("ShaderNodeMix")
    mix_ao.data_type = "RGBA"
    L(ao_r.outputs[0], mix_ao.inputs["Factor"])
    L(col, mix_ao.inputs["A"])
    mix_ao.inputs["B"].default_value = GRIME + (1,)
    col = mix_ao.outputs["Result"]

    L(col, bsdf.inputs["Base Color"])
    L(col, emit.inputs["Color"])
    # Roughness: dry old wood, smoother on worn edges and in the rings.
    rough = N("ShaderNodeMath")
    rough.operation = "MULTIPLY_ADD"
    L(edge_k.outputs[0], rough.inputs[0])
    rough.inputs[1].default_value = -0.2
    rough.inputs[2].default_value = 0.9 if chip else 0.8
    L(rough.outputs[0], bsdf.inputs["Roughness"])
    # Bump: grain grooves + scratches.
    hgt = N("ShaderNodeMath")
    hgt.operation = "MULTIPLY_ADD"
    L(scr_m.outputs[0], hgt.inputs[0])
    hgt.inputs[1].default_value = -0.6
    L(grain.outputs[0], hgt.inputs[2])
    bump = N("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.25
    bump.inputs["Distance"].default_value = 0.002
    L(hgt.outputs[0], bump.inputs["Height"])
    L(bump.outputs[0], bsdf.inputs["Normal"])
    L(bsdf.outputs[0], out.inputs["Surface"])
    mat["emit_node"] = emit.name
    mat["bsdf_node"] = bsdf.name
    return mat


def build(col):
    rng = random.Random(5)
    parts = []
    chip_mat_cache = {}

    def chip_mat(axis):
        if axis not in chip_mat_cache:
            chip_mat_cache[axis] = wood_material("RT_Chip_" + axis, axis, 100 + len(chip_mat_cache), chip=True)
        return chip_mat_cache[axis]

    # Top: planks along X.
    w = (TOP_Y - GAP * (PLANKS - 1)) / PLANKS
    for i in range(PLANKS):
        y = -TOP_Y / 2 + w / 2 + i * (w + GAP)
        p = box(col, "Plank%d" % i, (0, y, TOP_Z - TOP_T / 2), (TOP_X / 2, w / 2 - rng.uniform(0, 0.002), TOP_T / 2))
        p.data.materials.append(wood_material("RT_Plank%d" % i, "X", 10 + i))
        cutters = []
        # Chips along the long edges and at the plank ends.
        for _ in range(rng.randint(3, 5)):
            side = rng.choice((-1, 1))
            if i == 0 and side < 0 or i == PLANKS - 1 and side > 0 or rng.random() < 0.3:
                cx = rng.uniform(-TOP_X / 2 + 0.03, TOP_X / 2 - 0.03)
                cutters.append(chip_cutter(col, rng, (cx, y + side * w / 2, TOP_Z - rng.uniform(0, 0.01)), rng.uniform(0.008, 0.018)))
        for end in (-1, 1):
            if rng.random() < 0.6:
                cutters.append(chip_cutter(col, rng, (end * TOP_X / 2, y + rng.uniform(-w / 3, w / 3), TOP_Z - rng.uniform(0, 0.015)),
                                           rng.uniform(0.01, 0.02)))
        parts.append((p, cutters, "X"))
    # One corner broken off for good.
    parts[0][1].append(chip_cutter(col, rng, (TOP_X / 2, -TOP_Y / 2, TOP_Z - 0.008), 0.03))

    # Apron.
    ax, ay = TOP_X / 2 - LEG_IN, TOP_Y / 2 - LEG_IN
    z = TOP_Z - TOP_T - APRON_H / 2
    for s in (-1, 1):
        a = box(col, "ApronX%d" % s, (0, s * ay, z), (ax, APRON_T / 2, APRON_H / 2))
        a.data.materials.append(wood_material("RT_ApronX%d" % s, "X", 20 + s))
        parts.append((a, [chip_cutter(col, rng, (rng.uniform(-ax, ax), s * (ay + APRON_T / 2), z - APRON_H / 2), 0.012)], "X"))
        b = box(col, "ApronY%d" % s, (s * ax, 0, z), (APRON_T / 2, ay, APRON_H / 2))
        b.data.materials.append(wood_material("RT_ApronY%d" % s, "Y", 30 + s))
        parts.append((b, [], "Y"))
    # Legs (tapered, chipped feet).
    lh = TOP_Z - TOP_T
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        lx, ly = sx * (TOP_X / 2 - LEG_IN), sy * (TOP_Y / 2 - LEG_IN)
        leg = box(col, "Leg%d" % i, (lx, ly, lh / 2), (LEG_TOP / 2, LEG_TOP / 2, lh / 2), taper_bottom=(LEG_BOTTOM / 2, LEG_BOTTOM / 2))
        leg.data.materials.append(wood_material("RT_Leg%d" % i, "Z", 40 + i))
        cutters = [chip_cutter(col, rng, (lx + sx * LEG_BOTTOM / 2, ly + sy * LEG_BOTTOM / 2, 0.0), rng.uniform(0.01, 0.016))]
        if rng.random() < 0.6:
            cutters.append(chip_cutter(col, rng, (lx + sx * LEG_TOP / 2, ly - sy * LEG_TOP / 2, rng.uniform(0.2, 0.5)), 0.008))
        parts.append((leg, cutters, "Z"))
    for obj, cutters, axis in parts:
        cut(obj, cutters, chip_mat(axis))
    return [p[0] for p in parts]


def unwrap(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.006, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(objs):
    scene = bpy.context.scene
    old_engine = scene.render.engine
    try:
        scene.render.engine = "CYCLES"
    except TypeError as e:
        raise RuntimeError("Cycles needed for baking: %s" % e)
    scene.cycles.samples = 32
    scene.cycles.device = "CPU"
    images = {}
    for kind in ("Albedo", "Normal", "Rough"):
        name = "RT_Wood_" + kind
        img = bpy.data.images.get(name)
        if img is not None:
            bpy.data.images.remove(img)
        img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=False)
        if kind != "Albedo":
            img.colorspace_settings.name = "Non-Color"
        images[kind] = img
    mats = {m for o in objs for m in o.data.materials}

    def target(img, use_emit):
        for m in mats:
            nt = m.node_tree
            out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
            src = nt.nodes[m["emit_node"] if use_emit else m["bsdf_node"]]
            nt.links.new(src.outputs[0], out.inputs["Surface"])
            t = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
            t.name = "BakeTarget"
            t.image = img
            nt.nodes.active = t

    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bk = scene.render.bake
    bk.margin = 8
    bk.use_clear = True
    target(images["Albedo"], True)
    bpy.ops.object.bake(type="EMIT")
    target(images["Rough"], False)
    bpy.ops.object.bake(type="ROUGHNESS")
    target(images["Normal"], False)
    bk.normal_space = "TANGENT"
    bk.normal_r, bk.normal_g, bk.normal_b = "POS_X", "POS_Y", "POS_Z"   # OpenGL = Unity
    bpy.ops.object.bake(type="NORMAL")
    scene.render.engine = old_engine

    os.makedirs(TEX_DIR, exist_ok=True)
    images["Albedo"].filepath_raw = TEX_DIR + "/RT_Wood_Albedo.png"
    images["Albedo"].file_format = "PNG"
    images["Albedo"].save()
    images["Normal"].filepath_raw = TEX_DIR + "/RT_Wood_Normal.png"
    images["Normal"].file_format = "PNG"
    images["Normal"].save()
    # Metallic-smoothness: R = 0 (metallic), G = B = 0, A = 1 - roughness.
    import numpy as np
    r = np.empty(SIZE * SIZE * 4, dtype=np.float32)
    images["Rough"].pixels.foreach_get(r)
    r = r.reshape(-1, 4)
    ms = np.zeros_like(r)
    ms[:, 3] = 1.0 - r[:, 0]
    msi = bpy.data.images.get("RT_Wood_MS") or bpy.data.images.new("RT_Wood_MS", SIZE, SIZE, alpha=True)
    msi.colorspace_settings.name = "Non-Color"
    msi.pixels.foreach_set(ms.ravel())
    msi.filepath_raw = TEX_DIR + "/RT_Wood_MetallicSmoothness.png"
    msi.file_format = "PNG"
    msi.save()
    return images


def finish(objs, images):
    """Join into one mesh with one material (RT_Wood showing the baked set) and export."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    table = bpy.context.view_layer.objects.active
    table.name = "RepairTable"
    table.data.name = "RepairTable"
    mat = bpy.data.materials.get("RT_Wood") or bpy.data.materials.new("RT_Wood")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    alb = nt.nodes.new("ShaderNodeTexImage")
    alb.image = images["Albedo"]
    nrm = nt.nodes.new("ShaderNodeTexImage")
    nrm.image = images["Normal"]
    rgh = nt.nodes.new("ShaderNodeTexImage")
    rgh.image = images["Rough"]
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(alb.outputs[0], bsdf.inputs["Base Color"])
    nt.links.new(rgh.outputs[0], bsdf.inputs["Roughness"])
    nt.links.new(nrm.outputs[0], nmap.inputs["Color"])
    nt.links.new(nmap.outputs[0], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs[0], out.inputs["Surface"])
    table.data.materials.clear()
    table.data.materials.append(mat)
    for p in table.data.polygons:
        p.use_smooth = True
    table.data.set_sharp_from_angle(angle=math.radians(40))
    bpy.ops.object.select_all(action="DESELECT")
    table.select_set(True)
    bpy.ops.export_scene.fbx(filepath=EXPORT, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    table.data.calc_loop_triangles()
    print("EXPORTED", EXPORT, "tris", len(table.data.loop_triangles), "dims", tuple(round(d, 3) for d in table.dimensions))
    return table


def main():
    col = clear()
    objs = build(col)
    unwrap(objs)
    images = bake(objs)
    finish(objs, images)


main()
