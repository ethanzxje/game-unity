"""Repair joinery without changing existing FBXs, material atlases, or interaction geometry.

Blender 5.3: blender --background --factory-startup --python-exit-code 1 --python Art/blender/table_joinery.py
The Unity art builder imports the two outputs. Source meshes stay unmodified.
"""
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
EXPORTS = ROOT / "Art/models/export"


def load(relative):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(ROOT / relative))


def sample_wood_face(obj, name, target, axis):
    """Choose source UVs inside a broad face of the original wood. No atlas repacking or rebake."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    matrix = obj.matrix_world
    best = None
    best_score = -1.0
    for tri in mesh.loop_triangles:
        face = mesh.polygons[tri.polygon_index]
        if name not in mesh.materials[face.material_index].name:
            continue
        world = [matrix @ mesh.vertices[index].co for index in tri.vertices]
        v0, v1, v2 = world
        n = (v1 - v0).cross(v2 - v0)
        if n.length < 1e-4:
            continue
        score = n.length * abs(n.normalized().dot(axis)) / (0.03 + ((v0 + v1 + v2) / 3 - target).length_squared)
        coords = [uv[i].uv.copy() for i in tri.loops]
        if score > best_score and abs((coords[1] - coords[0]).cross(coords[2] - coords[0])) > 1e-5:
            best = coords
            best_score = score
    if best is None:
        raise RuntimeError(f"No broad {name} face to sample in {obj.name}")
    return best


def beam(name, center, size, material, swatch):
    """A small solid timber with rounded corners and UVs in the existing atlas."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co = Vector(tuple(v.co[i] * size[i] + center[i] for i in range(3)))
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.003, segments=2, affect="EDGES", profile=0.6)
    bm.normal_update()
    uv = bm.loops.layers.uv.new("UVMap")
    long_axis = max(range(3), key=lambda i: size[i])
    for face in bm.faces:
        side = max((i for i in range(3) if i != long_axis), key=lambda i: 1.0 - abs(face.normal[i]))
        for loop in face.loops:
            s = ((loop.vert.co[long_axis] - center[long_axis]) / size[long_axis]) + 0.5
            t = ((loop.vert.co[side] - center[side]) / size[side]) + 0.5
            # Barycentric inset to stay inside the source face's UV island, away from seams.
            a, b = 0.16 + 0.42 * s, 0.14 + 0.24 * t
            loop[uv].uv = swatch[0] * (1.0 - a - b) + swatch[1] * a + swatch[2] * b
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(material)
    return obj


def save(name, selected, root, bake_axes):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in selected:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    if len(selected) > 1:
        bpy.ops.object.join()
    # Normalize the imported root before export; its local basis should match the original Blender file.
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    root.data.calc_loop_triangles()
    output = EXPORTS / name
    bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=bake_axes, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    print(f"EXPORTED {output.name}: {len(root.data.loop_triangles)} tris, {tuple(round(x, 3) for x in root.dimensions)} m")


def lamp_table():
    load("Art/models/export/RepairTable.fbx")
    table = bpy.data.objects["RepairTable"]
    material = table.data.materials[0]
    swatch = sample_wood_face(table, "RT_Wood", Vector((0.0, 0.205, 0.663)), Vector((0, 1, 0)))
    braces = []
    for side in (-1, 1):
        braces.append(beam(f"EndRail_{side}", (side * 0.255, 0.0, 0.225), (0.04, 0.432, 0.047), material, swatch))
    braces.append(beam("LongStretcher", (0, 0, 0.225), (0.521, 0.035, 0.041), material, swatch))
    # Feet still at z=0; the visible top and all pre-existing UVs remain untouched.
    save("RepairTableBraced.fbx", [table, *braces], table, True)


def house_desk():
    load("Assets/_Game/Art/Models/Quest3/WoodHouse/Models/WoodHouse_Quest3.fbx")
    house = bpy.data.objects["WH_House_LOD0"]
    material = next(m for m in house.data.materials if m.name.startswith("WH_Furniture"))
    swatch = sample_wood_face(house, "WH_Furniture", Vector((2.56, 1.91, 2.084)), Vector((0, 1, 0)))
    # The left end of the existing central rail meets this crossbar, which seats into both existing legs.
    crossbar = beam("DeskCrossbar", (1.962, 1.905, 2.085), (0.048, 0.425, 0.056), material, swatch)
    save("WoodHouseDeskBracing.fbx", [crossbar], crossbar, True)


if __name__ == "__main__":
    lamp_table()
    house_desk()
