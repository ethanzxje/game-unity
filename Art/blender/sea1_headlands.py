"""Broad tidal headlands that read from Chapter 1's seated eye; Blender meters, Z up.

Existing houses, tower, routes, bays, collision and cameras are unchanged.
"""
from math import cos, pi, sin
from pathlib import Path
import bpy
from mathutils import Vector, noise

EXPORT = Path(__file__).resolve().parents[1] / "models/export"

# Rock records are (x, y, bottom, rx, ry, height, yaw, erratic seed) in local Blender metres.
# Blender Y is Unity forward after export/import. The old small shell was behind the house; these are flank banks.
HOME = (
    (-3.2, -2.9, -1.12, 4.6, 5.6, 3.05, -.38, 10),
    (3.4, -3.5, -1.22, 4.8, 4.3, 3.35, .18, 21),
    (-.8, -5.5, -1.4, 3.7, 4.5, 4.67, -.34, 18),
    (3.9, -1.1, -1.05, 3.4, 3.3, 2.28, .18, 23),
    (-3.9, -.2, -1.0, 3.4, 4.2, 2.3, -.60, 43),
    (1.6, 1.4, -.88, 3.7, 3.2, 1.7, .13, 5),
    (-3.9, 3.1, -.78, 2.1, 3.8, 1.39, -.65, 79),
    (2.3, 4.1, -.78, 2.6, 3.0, 1.37, -.17, 99),
    (-.6, 3.6, -.8, 3.8, 1.9, 1.22, .01, 47),
    (6.2, .5, -.84, 2.35, 3.3, 2.46, .24, 72),
    (-6.1, -2.1, -.84, 2.85, 2.45, 2.56, -.52, 202),
    (-7.3, -3.6, -.89, 1.94, 2.43, 2.1, -.52, 203),
)
TOWER = (
    (-5.3, -2.0, -1.23, 5.6, 4.1, 2.94, .22, 10),
    (-2.0, -3.2, -1.27, 4.0, 4.2, 2.26, .17, 17),
    (2.0, -3.1, -1.44, 4.8, 4.9, 2.27, -.14, 52),
    (5.3, -2.3, -1.0, 4.2, 3.9, 2.65, -.23, 27),
    (7.5, -.2, -1.1, 3.5, 3.66, 4.45, -.55, 21),
    (-7.9, 1.32, -.9, 3.2, 4.1, 3.91, .17, 29),
    (-5.25, 2.5, -1.2, 3.7, 4.9, 4.9, -.19, 33),
    (-1.0, 2.7, -1.5, 4.2, 4.9, 3.45, -.19, 35),
    (4.5, 2.6, -1.06, 4.6, 4.6, 3.88, -.30, 38),
    (7.3, 4.9, -1.3, 3.8, 3.4, 4.2, -.47, 46),
    (10.3, 1.5, -1.0, 3.6, 4.2, 2.82, .6, 61),
    (-10.1, -1.7, -.98, 3.5, 3.4, 2.52, .54, 81),
    (-10.5, 4.4, -.89, 2.8, 3.0, 3.01, .19, 67),
    (11.35, -1.6, -.80, 2.8, 2.44, 1.47, .4, 73),
    (-13.35, -.07, -.85, 2.56, 2.26, 1.57, .1, 71),
)

# Bedding planes snap simultaneously through each block, not a regular stack of round pebbles.
BEDS = ((0, .98), (.15, 1.02), (.29, .99), (.32, .90), (.52, .87), (.55, .75),
        (.72, .73), (.76, .66), (.90, .61), (.94, .53), (1, .45))

def add_rock(verts, quads, record, spokes, steps):
    x, y, z, rx, ry, h, yaw, seed = record
    first = len(verts)
    for k in range(steps + 1):
        t = k / steps
        for (lo, rl), (hi, rh) in zip(BEDS, BEDS[1:]):
            if lo <= t <= hi:
                swell = rl + (rh - rl) * (t - lo) / (hi - lo)
                break
        for j in range(spokes):
            a = 2 * pi * j / spokes
            ca, sa = cos(a), sin(a)
            nv = noise.noise_vector(Vector((ca * 2.5 + seed, sa * 2.5, .45 * t)))
            rough = noise.noise_vector(Vector((ca * 4.4 - seed, sa * 4.4, t * 3.4)))
            # Flattened asymmetric escarpment; fragments are elongated with the same strata dip.
            outline = (1 + .13 * cos(3 * a + .7 * seed) + .09 * cos(9 * a + seed) + .22 * nv.x)
            u = ca * swell * outline * rx + t * .16 * rx + rough.x * (.06 + .22 * t)
            v = sa * swell * outline * ry - t * .11 * ry + rough.y * (.06 + .27 * t)
            xx, yy = x + u * cos(yaw) - v * sin(yaw), y + u * sin(yaw) + v * cos(yaw)
            zz = z + h * t + (.12 * u - .095 * v + .18 * rough.z) * (.14 + .86 * t)
            verts.append((xx, yy, zz))
    for k in range(steps):
        for i in range(spokes):
            j = (i + 1) % spokes
            quads.append((first + k * spokes + i, first + k * spokes + j,
                          first + (k+1) * spokes + j, first + (k+1) * spokes + i))
    quads.append(tuple(first + i for i in reversed(range(spokes))))
    quads.append(tuple(first + steps * spokes + i for i in range(spokes)))

def export(name, records):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    material = bpy.data.materials.new("SeaRidge")
    for level, (spokes, steps) in enumerate(((44, 24), (26, 14), (14, 8))):
        vs, fs = [], []
        for record in records:
            add_rock(vs, fs, record, spokes, steps)
        suffix = f"{name}_LOD{level}"
        mesh = bpy.data.meshes.new(suffix)
        mesh.from_pydata(vs, [], fs)
        mesh.update()
        uv = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            dominant = max(range(3), key=lambda i: abs(poly.normal[i]))
            for li in poly.loop_indices:
                p = mesh.vertices[mesh.loops[li].vertex_index].co
                if dominant == 2:
                    uv.data[li].uv = (p.x * .275 + p.z * .08, p.y * .275)
                else:
                    uv.data[li].uv = ((p[1-dominant] + p.z * .25) * .24, p.z * .31)
            poly.use_smooth = True
        mesh.set_sharp_from_angle(angle=.86)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(suffix, mesh)
        bpy.context.collection.objects.link(obj)
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        mesh.calc_loop_triangles()
        print(f"{suffix}: {len(mesh.loop_triangles)} tris")
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / f"{name}.fbx"), use_selection=True, object_types={"MESH"},
                             axis_forward="-Z", axis_up="Y", global_scale=1, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)

if __name__ == "__main__":
    export("HomeWavecutHeadland", HOME)
    export("KeeperSeawardShelf", TOWER)
