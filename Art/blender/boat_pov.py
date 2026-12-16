"""Original first-person legs for the Sea1 rowing seat. Metres; Blender -Y is the game's forward axis.

Only the visible trousers and boots are exported. The seat and hands keep their existing gameplay transforms.
"""
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Art/models/export/BoatPovLegs.fbx"


def volume(name, center, radii, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = radii
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def part(name, a, b, start, end, mat):
    a, b = Vector(a), Vector(b)
    axis = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=start, radius2=end,
                                   depth=axis.length + 0.032, location=(a + b) * 0.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return obj


def group(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    root = bpy.context.object
    root.name = root.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return root


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cloth = bpy.data.materials.new("BoatPovTrousers")
    boot_mat = bpy.data.materials.new("BoatPovBoots")
    legs, boots = [], []
    for side in (-1, 1):
        hip = (side * 0.10, 0.055, 0.105)
        knee = (side * 0.15, -0.365, 0.120)
        ankle = (side * 0.16, -0.592, -0.175)
        legs.append(volume("Hip", hip, (0.104, 0.100, 0.089), cloth))
        legs.append(part("Thigh", hip, knee, 0.101, 0.078, cloth))
        legs.append(volume("Trouser knee", knee, (0.079, 0.084, 0.082), cloth))
        legs.append(part("Tapered shin", knee, ankle, 0.075, 0.044, cloth))
        boots.append(volume("Leather upper", (ankle[0], -0.653, -0.202), (0.064, 0.144, 0.057), boot_mat))
        boots.append(volume("Leather sole", (ankle[0], -0.674, -0.239), (0.067, 0.142, 0.022), boot_mat))
        boots.append(part("Boot cuff", (ankle[0], -0.606, -0.215), (ankle[0], -0.566, -0.106), 0.060, 0.053, boot_mat))
    trousers = group(legs, "BoatPovTrousers")
    footwear = group(boots, "BoatPovBoots")
    trousers.select_set(True)
    footwear.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False)
    for obj in (trousers, footwear):
        obj.data.calc_loop_triangles()
        print(obj.name, len(obj.data.loop_triangles), "tris")


if __name__ == "__main__":
    main()
