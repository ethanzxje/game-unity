# Sea rock outcrops (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Three rock outcrops standing out of the open sea of Sea1 (user request 2026-12-12: "3 mỏm đá trên biển, số lượng đá
# mỗi mỏm khác nhau"): SeaRocks_A = 3 rocks, SeaRocks_B = 5 rocks, SeaRocks_C = 8 rocks. Each has one tall stack
# (4.4-7 m above the still water) and lower boulders around it; every rock goes ~1.2 m under the surface so the
# waves never show a floating bottom.
# No new textures: same faceted-boulder method and texel scale as sea1_props.py, UV-mapped on the lighthouse pack's
# tiling LH_Rock material.
# Output (Art/models/export): SeaRocks_A.fbx, SeaRocks_B.fbx, SeaRocks_C.fbx, each with <Name>_LOD0 / _LOD1.
# Frame: origin = outcrop centre on the still water (Blender Z up; export = Unity Y up, same as sea1_props.py).
# Re-runs to the same result (fixed seeds).
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

REPO = "/Users/ethan/develop/game-unity"
EXPORT_DIR = REPO + "/Art/models/export"
OUT_COLLECTION = "SeaRocks"
ROCK_TILES_PER_M = 0.163   # texel scale of LH_Rock on the island mesh (sea1_props.py), so every rock matches
SINK = 1.2                 # every rock reaches this far under the still water, m

# centre (x, y) on the water, half extents (x, y; z unused: from the top and SINK), top above the water (m). The first rock is the stack.
OUTCROPS = {
    "SeaRocks_A": (11, [
        ((0.0, 0.0), (2.6, 2.1, 0), 5.6),
        ((2.9, -1.4), (1.7, 1.4, 0), 1.6),
        ((-2.4, 1.9), (1.2, 1.0, 0), 0.7),
    ]),
    "SeaRocks_B": (29, [
        ((0.0, 0.0), (3.0, 2.5, 0), 7.0),
        ((-3.4, -0.9), (2.1, 1.8, 0), 3.4),
        ((2.9, 2.2), (1.7, 1.5, 0), 1.9),
        ((3.6, -2.0), (1.2, 1.0, 0), 0.9),
        ((-1.1, 3.4), (1.0, 0.9, 0), 0.5),
    ]),
    "SeaRocks_C": (47, [
        ((0.0, 0.0), (2.3, 2.0, 0), 4.4),
        ((3.4, 1.0), (2.1, 1.8, 0), 3.6),
        ((-3.1, 1.3), (1.8, 1.5, 0), 2.2),
        ((1.2, -3.1), (1.6, 1.4, 0), 1.6),
        ((-2.0, -2.6), (1.3, 1.1, 0), 1.1),
        ((5.6, -1.3), (1.1, 1.0, 0), 0.8),
        ((-5.2, -1.2), (1.0, 0.8, 0), 0.55),
        ((2.1, 3.8), (0.9, 0.8, 0), 0.45),
    ]),
}


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    return mat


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


def rock_params(rng, tall):
    cuts = []
    for _ in range(7 if tall else 6):
        # Tall stacks: more near-vertical cuts, so they read as weathered cliff faces, not blobs.
        z = rng.uniform(-0.3, 0.4) if tall else rng.uniform(-0.5, 1)
        n = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), z)).normalized()
        cuts.append((n, rng.uniform(0.55, 0.85)))
    return {"offset": Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50))), "cuts": cuts,
            "yaw": rng.uniform(0, 2 * math.pi), "tilt": Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), 0.0))}


def add_rock(bm, uv, params, centre, size, subdiv, strata):
    """Faceted boulder: icosphere pushed by fractal noise, cut by planes, with faint horizontal strata (limestone)."""
    geom = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    verts = geom["verts"]
    rot = Matrix.Rotation(params["yaw"], 3, "Z") @ Matrix.Rotation(params["tilt"].x, 3, "X") @ Matrix.Rotation(params["tilt"].y, 3, "Y")
    for v in verts:
        d = v.co.normalized()
        p = d * (1.0 + 0.28 * noise.fractal(d * 1.4 + params["offset"], 1.0, 2.0, 3))
        for n, dist in params["cuts"]:
            t = p.dot(n)
            if t > dist:
                p -= n * (t - dist) * 0.9
        if strata:
            # Ledges every ~0.35 of the height: the sides step in and out a little.
            band = math.sin(p.z * 9.0 + params["offset"].z) * 0.05
            p = Vector((p.x * (1.0 + band), p.y * (1.0 + band), p.z))
        p = Vector((p.x * size[0], p.y * size[1], p.z * size[2]))
        v.co = rot @ p + centre
    faces = set(f for v in verts for f in v.link_faces)
    for f in faces:
        f.normal_update()
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            p = loop.vert.co
            if az >= ax and az >= ay:
                u, w = p.x, p.y
            elif ax >= ay:
                u, w = p.y, p.z
            else:
                u, w = p.x, p.z
            loop[uv].uv = (u * ROCK_TILES_PER_M + params["offset"].x, w * ROCK_TILES_PER_M + params["offset"].y)


def build(col, name, seed, rocks, lod):
    rng = random.Random(seed)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for i, ((x, y), half, top) in enumerate(rocks):
        params = rock_params(rng, i == 0)
        # Half height so the rock spans [-SINK, top]; centre in the middle of that span.
        hz = (top + SINK) * 0.5
        size = (half[0], half[1], hz)
        centre = Vector((x, y, top - hz))
        big = i == 0 or top >= 1.0
        subdiv = (4 if big else 3) if lod == 0 else (3 if big else 2)
        add_rock(bm, uv, params, centre, size, subdiv, strata=big)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("%s_LOD%d" % (name, lod))
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material("LH_Rock"))
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(38))
    obj = bpy.data.objects.new(me.name, me)
    col.objects.link(obj)
    return obj


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def export(objs, name):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    out = os.path.join(EXPORT_DIR, name)
    # Same settings as export_game.py / sea1_props.py: meters, Y up, -Z forward, transforms baked.
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    return out


def main():
    col = collection()
    preview_x = 40.0
    for name, (seed, rocks) in OUTCROPS.items():
        objs = [build(col, name, seed, rocks, 0), build(col, name, seed, rocks, 1)]
        path = export(objs, name + ".fbx")
        print("EXPORTED", path, len(rocks), "rocks", {o.name: tris(o) for o in objs})
        # Preview only (exports are in their own frame): side by side beside the Sea1 props.
        for o in objs:
            o.location = (preview_x, 20.0, 0.0)
        preview_x += 14.0
    for o in col.objects:
        if o.name.endswith("_LOD1"):
            o.hide_set(True)
            o.hide_render = True


main()
