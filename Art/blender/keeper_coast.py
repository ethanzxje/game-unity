"""Layered visual-only coastal modules for The Seven Lights, in metres.

Blender 5.3: blender --background --factory-startup --python-exit-code 1 --python Art/blender/keeper_coast.py
Original towers, rocks, dock meshes and colliders are not edited by this script.
"""
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector, noise

ROOT = Path(__file__).resolve().parents[2]
EXPORT = ROOT / "Art/models/export"

# z, radius: a broad underwater foot, wave-cut ledges and narrow fractured tops.
PROFILE = ((0.0, 1.02), (0.10, 1.05), (0.22, 1.00), (0.24, 0.92),
           (0.42, 0.91), (0.44, 0.82), (0.60, 0.80), (0.62, 0.69),
           (0.78, 0.66), (0.82, 0.53), (1.0, 0.46))


def radius_at(t):
    for i in range(len(PROFILE) - 1):
        z0, r0 = PROFILE[i]
        z1, r1 = PROFILE[i + 1]
        if z0 <= t <= z1:
            return r0 + (r1 - r0) * (t - z0) / (z1 - z0)
    return PROFILE[-1][1]


# Each row is (x, y, bottom, half-width, half-depth, height, yaw, seed).
# A few strong forms rather than evenly sized individual pebbles.
APRON = [
    (-4.1, -1.8, -1.10, 5.4, 3.6, 2.7, 0.16, 11),
    (3.6, -1.4, -0.90, 5.7, 3.4, 3.2, -0.11, 5),
    (-7.0, 1.4, -1.32, 3.4, 4.8, 3.7, 0.25, 8),
    (-2.7, 2.1, -1.16, 5.0, 4.6, 4.1, -0.18, 17),
    (3.9, 2.7, -1.0, 4.6, 4.6, 4.8, 0.12, 23),
    (7.4, 1.9, -0.9, 3.5, 3.8, 3.2, -0.38, 31),
    (-1.3, 4.6, -1.3, 3.0, 3.1, 5.6, 0.01, 42),
]
HOME = [
    (-3.1, -0.2, -1.40, 4.0, 2.7, 1.9, 0.21, 51),
    (2.5, 0.2, -1.22, 4.3, 3.0, 2.2, -0.17, 53),
    (-1.2, 2.6, -1.10, 5.0, 2.5, 2.1, 0.05, 57),
    (3.0, 2.7, -1.10, 2.9, 2.7, 2.4, 0.20, 65),
]
STACK = [
    (-2.6, 0.2, -1.2, 2.4, 2.8, 3.5, 0.12, 72),
    (-1.3, 0.9, -1.2, 2.2, 2.5, 7.0, 0.14, 79),
    (1.1, -0.45, -1.35, 1.75, 2.3, 5.5, -0.21, 81),
    (3.0, 0.18, -1.27, 2.4, 2.25, 3.3, -0.26, 91),
]


def add_rock(verts, faces, record, around, up):
    x, y, z, rx, ry, height, yaw, seed = record
    first = len(verts)
    for k in range(up + 1):
        t = k / up
        rad = radius_at(t)
        for i in range(around):
            angle = 2 * pi * i / around
            ca, sa = cos(angle), sin(angle)
            n = noise.noise_vector(Vector((ca * 2.4 + seed, sa * 2.4 - seed, t * 2.4)))
            # Four oblique beds, with asymmetric depth, keep tiny facets from defining the silhouette.
            seam = 0.06 * sin(7 * angle + seed) + 0.045 * sin(13 * angle - 5 * t)
            scallop = rad * (1.0 + 0.23 * n.x + seam)
            u = ca * rx * scallop + 0.11 * t * rx
            v = sa * ry * scallop - 0.05 * t * ry
            xx = x + u * cos(yaw) - v * sin(yaw)
            yy = y + v * cos(yaw) + u * sin(yaw)
            zz = z + height * t + (0.12 * u + 0.035 * v + n.z * 0.18) * (0.3 + 0.7 * t)
            verts.append((xx, yy, zz))
    for k in range(up):
        for i in range(around):
            j = (i + 1) % around
            faces.append((first + k * around + i, first + k * around + j,
                          first + (k + 1) * around + j, first + (k + 1) * around + i))
    faces.append(tuple(first + i for i in reversed(range(around))))
    faces.append(tuple(first + up * around + i for i in range(around)))


def make(name, records, around, up, material):
    verts, faces = [], []
    for record in records:
        add_rock(verts, faces, record, around, up)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        n = poly.normal
        dominant = max(range(3), key=lambda i: abs(n[i]))
        axes = [i for i in range(3) if i != dominant]
        for index in poly.loop_indices:
            p = mesh.vertices[mesh.loops[index].vertex_index].co
            uv.data[index].uv = (p[axes[0]] * 0.54, p[axes[1]] * 0.54)
        poly.use_smooth = True
    mesh.set_sharp_from_angle(angle=0.7)
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def main():
    for name, records in (("KeeperIslandApron", APRON), ("HomeTidalShelf", HOME), ("KeeperSplitStack", STACK)):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        material = bpy.data.materials.new("LH_Rock")
        objects = [make(f"{name}_LOD{i}", records, sides, layers, material)
                   for i, (sides, layers) in enumerate(((48, 24), (28, 13), (16, 8)))]
        for obj in objects:
            obj.select_set(True)
            obj.data.calc_loop_triangles()
            print(obj.name, len(obj.data.loop_triangles), "tris")
        bpy.context.view_layer.objects.active = objects[0]
        bpy.ops.export_scene.fbx(filepath=str(EXPORT / f"{name}.fbx"), use_selection=True, object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", global_scale=1, apply_scale_options="FBX_SCALE_ALL",
                                 bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)


if __name__ == "__main__":
    main()
