"""A locked-view Blender panorama for the father's memory (no audio, no gameplay assets modified).
Preview: blender --background --factory-startup --python-exit-code 1 --python Art/blender/keeper_memory.py
Render at full resolution by setting KEEPER_PANORAMA_FULL=1. Output goes alongside source previews, not straight into Unity.
"""
import math
import os
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
PREVIEW = ROOT / "Art/previews/keeper_memory"
PREVIEW.mkdir(parents=True, exist_ok=True)


def material(name, color, roughness=0.75, metallic=0.0, glow=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Emission Color"].default_value = (*color, 1)
    bsdf.inputs["Emission Strength"].default_value = glow
    return mat


def seal(obj, name, mat):
    obj.name = name
    obj.data.materials.append(mat)
    return obj


def orb(name, center, size, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, location=center)
    obj = seal(bpy.context.object, name, mat)
    obj.scale = size
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def block(name, center, size, mat, bevel=0.026):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = seal(bpy.context.object, name, mat)
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    mod = obj.modifiers.new("Worn edge", "BEVEL")
    mod.width = bevel
    mod.segments = 3
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj


def limb(name, a, b, r0, r1, mat):
    a, b = Vector(a), Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=r0, radius2=r1, depth=d.length, location=(a+b)/2)
    obj = seal(bpy.context.object, name, mat)
    obj.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    obj.scale.z = 1.0 + 0.024 / d.length
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return obj


def light(name, center, color, power, radius, target=None):
    typ = "AREA" if target is not None else "POINT"
    data = bpy.data.lights.new(name, typ)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = center
    data.color = color
    data.energy = power
    if target is None:
        data.shadow_soft_size = radius
    else:
        data.shape = "DISK"
        data.size = radius
        obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def figures():
    wool = material("Faded blue wool", (0.035, 0.078, 0.103))
    trousers = material("Trousers", (0.085, 0.073, 0.058))
    boot = material("Oiled boot leather", (0.027, 0.022, 0.017))
    skin = material("Warm low-key skin", (0.39, 0.236, 0.151), 0.82)
    hair = material("Salted hair and beard", (0.145, 0.121, 0.096))
    eyes = material("A small shadow beneath the cap", (0.046, 0.029, 0.019))
    child_wool = material("Muted rust child's coat", (0.37, 0.127, 0.052))
    child_hair = material("Dark brown child hair", (0.069, 0.031, 0.017))
    wood = material("Worn honey wood", (0.29, 0.129, 0.041))
    iron = material("Music box hardware", (0.46, 0.238, 0.066), 0.38, 0.70)
    # The child leans into the keeper, in profile, rather than posed toward the camera.
    block("Bench seat", (-0.80, -1.09, 0.43), (0.56, 0.91, 0.08), wood)
    for dx in (-0.20, 0.20):
        for dy in (-0.34, 0.34):
            block("Bench peg leg", (-0.80 + dx, -1.09 + dy, 0.22), (0.07, 0.07, 0.42), wood, 0.010)
    orb("Keeper back and coat", (-0.88, -1.08, 0.79), (0.15, 0.23, 0.34), wool)
    limb("Keeper neck", (-0.88, -1.08, 1.04), (-0.85, -1.08, 1.17), 0.066, 0.060, skin)
    orb("Keeper head", (-0.855, -1.056, 1.22), (0.095, 0.091, 0.112), skin)
    orb("Keeper hair", (-0.89, -1.061, 1.265), (0.086, 0.091, 0.080), hair)
    orb("Keeper beard in profile", (-0.795, -1.053, 1.174), (0.056, 0.073, 0.051), hair)
    orb("Keeper nose in profile", (-0.759, -1.052, 1.223), (0.023, 0.026, 0.031), skin)
    for y in (-1.111, -0.993):
        orb("Keeper lowered eyes", (-0.789, y, 1.239), (0.008, 0.010, 0.004), eyes)
    orb("Keeper cap", (-0.869, -1.068, 1.307), (0.110, 0.103, 0.045), wool)
    for y in (-1.24, -0.94):
        limb("Keeper thigh", (-0.86, y, 0.52), (-0.50, y, 0.53), 0.103, 0.078, trousers)
        limb("Keeper lower leg", (-0.50, y, 0.53), (-0.52, y, 0.12), 0.078, 0.054, trousers)
        orb("Keeper trouser knee", (-0.50, y, 0.53), (0.077, 0.076, 0.082), trousers)
        orb("Keeper boot", (-0.44, y, 0.085), (0.137, 0.076, 0.066), boot)
    orb("Sleeping child coat", (-0.65, -1.13, 0.80), (0.12, 0.137, 0.216), child_wool)
    orb("Child neck", (-0.701, -1.12, 0.976), (0.055, 0.049, 0.075), skin)
    orb("Sleeping child face", (-0.706, -1.107, 1.036), (0.076, 0.070, 0.090), skin)
    orb("Sleeping child hair", (-0.734, -1.118, 1.079), (0.076, 0.072, 0.065), child_hair)
    soldier = orb("Child coat hem", (-0.58, -1.07, 0.677), (0.128, 0.106, 0.081), child_wool)
    soldier.rotation_euler.y = -0.28
    for y in (-1.13, -1.00):
        limb("Child knee", (-0.60, y, 0.67), (-0.43, y, 0.60), 0.067, 0.052, child_wool)
        orb("Coat around child's knee", (-0.43, y, 0.60), (0.052, 0.053, 0.053), child_wool)
        limb("Child leg", (-0.43, y, 0.60), (-0.40, y, 0.46), 0.051, 0.037, trousers)
        orb("Child boot", (-0.36, y, 0.45), (0.070, 0.041, 0.032), boot)
    limb("Keeper near upper arm", (-0.87, -1.28, 0.97), (-0.77, -1.33, 0.70), 0.083, 0.065, wool)
    limb("Keeper cradling forearm", (-0.77, -1.33, 0.70), (-0.57, -1.235, 0.72), 0.065, 0.042, wool)
    orb("Keeper cradling hand", (-0.546, -1.224, 0.73), (0.063, 0.036, 0.030), skin)
    limb("Keeper far upper arm", (-0.86, -0.879, 0.97), (-0.71, -0.818, 0.71), 0.077, 0.059, wool)
    limb("Keeper reaching forearm", (-0.71, -0.818, 0.71), (-0.54, -0.765, 0.64), 0.059, 0.039, wool)
    orb("Keeper far hand", (-0.515, -0.755, 0.635), (0.059, 0.035, 0.029), skin)
    block("Music box", (-0.79, -0.688, 0.512), (0.21, 0.17, 0.095), wood, 0.009)
    block("Music box lid", (-0.80, -0.685, 0.565), (0.21, 0.17, 0.018), wood, 0.008)
    orb("Brass winding key", (-0.671, -0.686, 0.514), (0.041, 0.015, 0.024), iron)


def room():
    bpy.ops.import_scene.fbx(filepath=str(ROOT / "Assets/_Game/Art/Models/Quest3/LampRoom/Models/LampRoom_Quest3.fbx"))
    stone = material("Salt dark stone", (0.18, 0.194, 0.191), 0.88)
    wood = material("Timber in old light", (0.22, 0.104, 0.039))
    brass = material("Old optical brass", (0.40, 0.214, 0.066), 0.37, 0.65)
    glass = material("Satin Fresnel glass", (0.104, 0.201, 0.188), 0.18, 0.48)
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH":
            continue
        if obj.name in ("Collider_Room", "Window_Glass", "Door_Glass") or obj.name.startswith("Prop_"):
            obj.hide_render = True
            continue
        for slot in obj.material_slots:
            n = slot.material.name.lower() if slot.material is not None else ""
            slot.material = glass if "glass" in n else brass if "brass" in n else wood if "wood" in n else stone


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    room()
    existing = set(bpy.context.scene.objects)
    figures()
    figure_objects = [obj for obj in bpy.context.scene.objects if obj not in existing]
    grouping = bpy.data.objects.new("Father and child at the voice's right-hand direction", None)
    bpy.context.collection.objects.link(grouping)
    for obj in figure_objects:
        obj.parent = grouping
    grouping.scale.x = -1.0
    sky = bpy.data.worlds.new("Blue night over the sea")
    sky.use_nodes = True
    bg = sky.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.036, 0.081, 0.20, 1.0)
    bg.inputs["Strength"].default_value = 0.34
    bpy.context.scene.world = sky
    sea = material("Moonlit sea", (0.021, 0.048, 0.068), 0.33, 0.13)
    block("Sea to horizon", (0, 0, -6), (580, 580, 0.03), sea, 0)
    lamp = material("Lamplight", (1.0, 0.51, 0.19), glow=3.5)
    orb("Wick glow", (0, 0, 1.78), (0.045, 0.045, 0.079), lamp)
    light("Amber lamp", (0, -0.12, 2.25), (1.0, 0.50, 0.24), 180, 0.32)
    light("Night from seaward window", (4.0, 1.0, 2.7), (0.24, 0.47, 1.0), 360, 4.0, (0.0, -0.6, 1.0))
    light("Soft light reflected from wood", (0.26, -0.64, 1.26), (1.0, 0.46, 0.20), 11, 0.46, (0.78, -1.07, 0.91))
    stone = material("Far islets", (0.031, 0.043, 0.055))
    for i, (angle, radius) in enumerate(zip((-153, -107, -64, -43, 46, 96, 142), (106, 138, 115, 155, 112, 141, 128))):
        rad = math.radians(angle)
        x, y = radius * math.sin(rad), radius * math.cos(rad)
        orb("Islet " + str(i + 1), (x, y, -5.2), (4.8, 4.0, 1.5), stone)
        top = 2.44 + 0.30 * math.sin(i * 1.6)
        limb("Distant tower " + str(i + 1), (x, y, -4.3), (x, y, top), 0.52, 0.36, stone)
        orb("Light " + str(i + 1), (x, y, top + 0.26), (0.49, 0.49, 0.34), lamp)
    camera_data = bpy.data.cameras.new("Locked memory")
    camera_data.type = "PANO"
    camera_data.panorama_type = "EQUIRECTANGULAR"
    camera = bpy.data.objects.new("Locked memory", camera_data)
    bpy.context.collection.objects.link(camera)
    camera.location = (0.0, -1.15, 1.20)
    camera.rotation_euler = Vector((0, 1, 0)).to_track_quat("-Z", "Y").to_euler()
    camera_data.clip_end = 600
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 28
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.view_settings.view_transform = "AgX"
    full = os.environ.get("KEEPER_PANORAMA_FULL") == "1"
    scene.render.resolution_x = 3840 if full else 1920
    scene.render.resolution_y = 1920 if full else 960
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.filepath = str(PREVIEW / ("KeeperMemory_3840.png" if full else "KeeperMemory_preview.png"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
