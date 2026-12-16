"""Weathered retaining apron and out-of-route service steps for the lighthouse rock.
Run with Blender in background; imports the same stone atlas as the existing island.
"""
from math import cos, sin
from pathlib import Path
from random import Random

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Art/models/export/KeeperTerrace.fbx"


def stone(mesh, uv, center, dimensions, angle, bevel, seed):
    rng = Random(seed)
    result = bmesh.ops.create_cube(mesh, size=1.0)
    nodes = result["verts"]
    dx, dy, dz = dimensions
    for v in nodes:
        x, y, z = v.co
        u = x * dx + rng.uniform(-0.024, 0.024)
        w = y * dy + rng.uniform(-0.027, 0.027)
        rz = z * dz + rng.uniform(-0.019, 0.019)
        v.co = Vector((center[0] + cos(angle) * u - sin(angle) * w,
                       center[1] + sin(angle) * u + cos(angle) * w, center[2] + rz))
    faces = {f for vert in nodes for f in vert.link_faces}
    if bevel > 0.0:
        edges = {e for vert in nodes for e in vert.link_edges}
        faces.update(bmesh.ops.bevel(mesh, geom=list(edges), offset=bevel,
                                    segments=2, affect="EDGES", profile=0.55)["faces"])
    for face in faces:
        if not face.is_valid:
            continue
        face.normal_update()
        dominant = max(range(3), key=lambda axis: abs(face.normal[axis]))
        axes = [i for i in range(3) if i != dominant]
        for loop in face.loops:
            v = loop.vert.co
            loop[uv].uv = (v[axes[0]] * 0.54 + 0.07, v[axes[1]] * 0.54 + 0.10)


def structure(lod, material):
    rng = Random(124)
    m = bmesh.new()
    uv = m.loops.layers.uv.new("UVMap")
    if lod != 2:
        courses = 4 if lod == 0 else 3
        segments = 8 if lod == 0 else 5
        for row in range(courses):
            height = 0.42 if lod == 0 else 0.54
            z = -0.06 + (row + 0.5) * height
            r = 5.2 - row * (0.22 if lod == 0 else 0.28)
            for i in range(segments):
                t = -0.88 + (i + 0.5 + (0.13 if row % 2 else -0.13)) * 1.76 / segments
                p = (sin(t) * r, cos(t) * r - 2.4, z + rng.uniform(-0.015, 0.015))
                length = r * 1.76 / segments - 0.022
                stone(m, uv, p, (length, 1.46, height + 0.01), -t, 0.05 if lod == 0 else 0.0, row * 41 + i)
    else:
        for i in range(5):
            t = -0.88 + (i + 0.5) * 1.76 / 5
            p = (sin(t) * 4.88, cos(t) * 4.88 - 2.4, 0.76)
            stone(m, uv, p, (1.74, 1.65, 1.59), -t, 0.0, 37 + i)
    # Small service steps into the old maintenance terrace, not the player's marked docking route.
    count = (8, 5, 3)[lod]
    for i in range(count):
        y = 3.09 - i * (1.83 / count)
        z = 0.09 + i * (1.46 / count)
        stone(m, uv, (-3.9, y, z - 0.09), (1.08, 0.34 + (0.13 if lod else 0.0), 0.28),
              -0.12, 0.034 if lod == 0 else 0.0, 70 + i)
    m.normal_update()
    shape = bpy.data.meshes.new(f"KeeperTerrace_LOD{lod}")
    m.to_mesh(shape)
    m.free()
    shape.materials.append(material)
    obj = bpy.data.objects.new(shape.name, shape)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    shape.calc_loop_triangles()
    print(obj.name, len(shape.loop_triangles), "tris")
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = bpy.data.materials.new("LH_Rock")
    for lod in range(3):
        obj = structure(lod, mat)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=str(OUT), use_selection=True, object_types={"MESH"}, axis_forward="-Z",
                             axis_up="Y", global_scale=1.0, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)


if __name__ == "__main__":
    main()
