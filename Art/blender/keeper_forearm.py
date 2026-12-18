"""Blender --background --factory-startup --python Art/blender/keeper_forearm.py"""
from math import cos, sin, tau
from pathlib import Path
import bpy

# Distance behind wrist, half breadth, half thickness (mm), fabric band.
# The turned edge folds back over the sleeve and casts a narrow dark crease.
PROFILE = [
    (-14, 20, 18, 0), (-4, 29, 25, 0), (8, 32, 27, 0), (24, 34, 29, 0),
    (22, 37, 32, 1), (16, 40, 35, 1), (17, 43, 38, 2), (21, 45, 39, 2),
    (34, 46, 41, 2), (38, 45, 40, 2), (39, 46, 41, 1), (42, 48, 43, 2),
    (57, 49, 44, 2), (62, 47, 42, 2), (63, 44, 39, 1), (70, 45, 40, 3),
    (86, 52, 46, 3), (105, 49, 46, 3), (130, 54, 49, 3),
    (174, 57, 52, 3), (226, 60, 54, 3), (246, 59, 52, 3),
]
N = 20
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces = [], []
for j, (z, rx, ry, band) in enumerate(PROFILE):
    for i in range(N):
        a = tau * i / N
        fold = (1.5 * sin(a * 4 + z * .042) + sin(a * 7 - z * .018)) if band else 0
        skew = 4 * sin(a + z * .017) + 2 * sin(2 * a) if band else 0
        verts.append(((rx + fold) * .001 * cos(a), (ry + fold) * .001 * sin(a), (z + skew) * .001))
        if j:
            k, l = j * N + i, j * N + (i + 1) % N
            faces.append((k - N, l - N, l, k))
mesh = bpy.data.meshes.new("KeeperForearm")
mesh.from_pydata(verts, [], faces)
mesh.update()
uv = mesh.uv_layers.new()
for p in mesh.polygons:
    p.use_smooth = True
    band = PROFILE[1 + p.index // N][3]
    for loop in p.loop_indices:
        uv.data[loop].uv = (band / 3, max(0, verts[mesh.loops[loop].vertex_index][2] / .25))
assert len(faces) * 2 < 900 and not mesh.validate()
obj = bpy.data.objects.new("KeeperForearm", mesh)
bpy.context.collection.objects.link(obj)
out = Path(__file__).resolve().parents[1] / "models/export/KeeperForearm.fbx"
bpy.ops.export_scene.fbx(filepath=str(out), axis_forward="-Z", axis_up="Y",
                         apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                         mesh_smooth_type="FACE", object_types={"MESH"}, bake_anim=False)
