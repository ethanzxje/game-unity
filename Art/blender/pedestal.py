# Lamp room pedestal (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: world look pass 2026-12-15 (art-reviewer, 04-art-direction.md "no primitives in view"): the mirror stand and the
# keepsake (music box) stand were a 8 cm grey-brown cylinder under a flat box. This is an old turned-wood pedestal:
# round stepped foot, turned column with rings, square top plate with a bevelled edge.
# Frame: origin on the floor at the column axis, +Z up (Unity +Y), top of the plate at exactly 1.0 m: LampRoomBuilder
# scales the instance along Y to the stand height (0.8-0.85 m, so the turnings stay in proportion).
# Material: the lamp room pack's tiling LR_Wood (no new texture): cylindrical UVs, grain along the column.
# Output: Art/models/export/Pedestal.fbx with Pedestal_LOD0 (16 sides) / Pedestal_LOD1 (8 sides). Same result on re-run.
import math
import os

import bmesh
import bpy

REPO = "/Users/ethan/develop/game-unity"
EXPORT_DIR = REPO + "/Art/models/export"
OUT_COLLECTION = "Pedestal"
TEXTURE_M = 0.5            # LR_Wood: one texture repeat per 0.5 m
PLATE = 0.32               # top plate side, m (the old box top)
PLATE_T = 0.03
# Turned profile (height m, radius m) from the floor to under the plate.
PROFILE = (
    (0.0, 0.15), (0.025, 0.15), (0.04, 0.125), (0.06, 0.12), (0.075, 0.09), (0.11, 0.066),
    (0.16, 0.062), (0.19, 0.08), (0.215, 0.08), (0.24, 0.058), (0.72, 0.05), (0.76, 0.062),
    (0.785, 0.07), (0.81, 0.058), (0.9, 0.062), (0.93, 0.085), (0.955, 0.105), (1.0 - PLATE_T, 0.105),
)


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


def build(col, lod):
    sides = 16 if lod == 0 else 8
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    profile = PROFILE if lod == 0 else PROFILE[::2] + (PROFILE[-1],)
    rings = []
    for z, r in profile:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides), z))
                      for i in range(sides)])
    # Lathe faces; V runs along the column (grain), U around it, both in metres of texture.
    length = 0.0
    for k in range(len(rings) - 1):
        (z0, r0), (z1, r1) = profile[k], profile[k + 1]
        seg = math.hypot(z1 - z0, r1 - r0)
        for i in range(sides):
            j = (i + 1) % sides
            f = bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
            for loop, (a, r, l) in zip(f.loops, ((i, r0, length), (i + 1, r0, length), (i + 1, r1, length + seg), (i, r1, length + seg))):
                loop[uv].uv = (a / sides * 2 * math.pi * 0.07 / TEXTURE_M, l / TEXTURE_M)
        length += seg
    bottom = bm.faces.new(list(reversed(rings[0])))
    for loop in bottom.loops:
        loop[uv].uv = (loop.vert.co.x / TEXTURE_M, loop.vert.co.y / TEXTURE_M)
    # Square top plate with a 6 mm bevel round its upper edge.
    h, b, z0, z1 = PLATE * 0.5, 0.006, 1.0 - PLATE_T, 1.0
    lower = [bm.verts.new((sx * h, sy * h, z0)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    mid = [bm.verts.new((sx * h, sy * h, z1 - b)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    upper = [bm.verts.new((sx * (h - b), sy * (h - b), z1)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for a_ring, b_ring in ((lower, mid), (mid, upper)):
        for i in range(4):
            j = (i + 1) % 4
            f = bm.faces.new((a_ring[i], a_ring[j], b_ring[j], b_ring[i]))
            for loop in f.loops:
                p = loop.vert.co
                along = p.x if i % 2 == 0 else p.y
                loop[uv].uv = (p.z / TEXTURE_M + 0.31, along / TEXTURE_M)
    for face_verts in (upper, list(reversed(lower))):
        f = bm.faces.new(face_verts)
        for loop in f.loops:
            loop[uv].uv = (loop.vert.co.x / TEXTURE_M + 0.13, loop.vert.co.y / TEXTURE_M)   # grain along Y
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("Pedestal_LOD%d" % lod)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(40))
    mat = bpy.data.materials.get("LR_Wood") or bpy.data.materials.new("LR_Wood")
    me.materials.append(mat)
    obj = bpy.data.objects.new("Pedestal_LOD%d" % lod, me)
    col.objects.link(obj)
    return obj


def main():
    col = collection()
    objs = [build(col, 0), build(col, 1)]
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    out = os.path.join(EXPORT_DIR, "Pedestal.fbx")
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    objs[1].hide_set(True)
    for o in objs:
        o.data.calc_loop_triangles()
    report = {o.name: len(o.data.loop_triangles) for o in objs}
    print("PEDESTAL", out, report)
    return report


REPORT = main()
