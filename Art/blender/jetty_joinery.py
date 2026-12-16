"""Supplemental dock joinery: physical visual connections without editing existing deck models or colliders."""
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
EXPORT = ROOT / "Art/models/export"


def timber(mesh, uv, a, b, width, thickness):
    a, b = Vector(a), Vector(b)
    along = (b - a).normalized()
    mid = (a + b) / 2
    across = along.cross(Vector((0, 0, 1))).normalized()
    depth = across.cross(along).normalized()
    length = (b - a).length
    added = bmesh.ops.create_cube(mesh, size=1)["verts"]
    init = {vert: vert.co.copy() for vert in added}
    for vert in added:
        u, v, w = init[vert]
        vert.co = mid + across * u * width + depth * v * thickness + along * w * length
    faces = {face for vert in added for face in vert.link_faces}
    for face in faces:
        for loop in face.loops:
            u, v, w = init[loop.vert]
            # Same grain atlas as the source pier, along V.
            loop[uv].uv = (0.55 + (u + v) * 0.105, w * length * 0.46)


def structure(name, rows, lod):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    # Existing capping beams are left alone. Endpoints penetrate the existing capping beams, stringers and piles.
    for i, at in enumerate(rows):
        for side in (-1, 1):
            x = side * 1.06
            timber(bm, uv, (x, -at, -0.44 if i == 0 else -0.28),
                   (side * 0.65, -at, 0.43), 0.13, 0.11)
            if lod == 0 and i + 1 < len(rows):
                later = rows[i + 1]
                timber(bm, uv, (x, -at - 0.035, -0.33),
                       (x, -later + 0.035, 0.254), 0.095, 0.103)
    if lod == 0:
        # Broad block between the two original stringers under the exposed outer boards.
        timber(bm, uv, (-0.72, -0.53, 0.443), (0.72, -0.53, 0.443), 0.17, 0.132)
    bm.normal_update()
    shape = bpy.data.meshes.new(name)
    bm.to_mesh(shape)
    bm.free()
    obj = bpy.data.objects.new(name, shape)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    shape.materials.append(bpy.data.materials["LH_Wood"])
    return obj


def main():
    for kind, rows in (("JettyStructural", (0.15, 2.60, 5.05)), ("HomeJettyStructural", (0.15, 2.95, 5.85))):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.data.materials.new("LH_Wood")
        for index in range(2):
            obj = structure(f"{kind}_LOD{index}", rows, index)
            obj.data.calc_loop_triangles()
            print(obj.name, len(obj.data.loop_triangles), "tris")
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(filepath=str(EXPORT / (kind + ".fbx")), use_selection=True, object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", global_scale=1.0, apply_scale_options="FBX_SCALE_ALL",
                                 bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)


if __name__ == "__main__":
    main()
