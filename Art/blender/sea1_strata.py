"""Cut stone shelves to the existing Sea1 coast. Run in Blender's --background --factory-startup.
Each tier shares block pivots, inclinations and exposed edges. The last tier bakes just the front
profile of large slabs into opaque impostor cards. The original cliff remains behind the cards.
"""
from pathlib import Path
from math import sin, cos, pi
from random import Random

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

OUT = Path(__file__).resolve().parents[1] / "models/export"
UP = Vector((0, 0, 1))
# Source name, spacing between beds, typical block width. Local FBX metres, Z up.
COAST = {
    "KeeperHomeIsland": {"KeeperHomeIsland": (1.18, 3.6)},
    "Ch1RefArch": {"Ch1RefArch_BasaltHeadland": (1.65, 4.3), "Ch1RefArch_TidalArch": (1.19, 3.1),
                   "Ch1RefArch_ArchScree": (.57, 1.45)},
    "Ch1RefKeeperIsland": {"Keeper_LayeredRock": (.69, 2.66)},
    "SeaRocks_A": {"SeaRocks_A": (.80, 1.91)},
    "SeaRocks_B": {"SeaRocks_B": (.83, 2.09)},
    "SeaRocks_C": {"SeaRocks_C": (.76, 2.20)},
    "Reef": {"Reef": (.32, .86)},
}


def cut(verts, faces, slab, tier, laid):
    p, n, width, depth, height, dip, seed = slab
    rng = Random(seed)
    u = rng.uniform
    tangent = n.cross(UP)
    shear = u(-.09, .09) if laid else u(-.34, .29)
    # Broken-away corners with a small recess at the foot of each course.
    shape = [(-.5, -.39), (.43, -.47), (.50, .13), (u(.22, .44), .42),
             (u(-.14, .17), u(.42, .54)), (u(-.47, -.26), .37), (-.5, u(.02, .30))]
    if laid:
        shape = [(-.50,-.41),(.46,-.41),(.50,.34),(.445,.48),(.08,.50),(-.463,.46),(-.50,.31)]
    corners = [(x, y, u(-.13, .12), u(-.095, .105)) for x, y in shape]

    def point(i, level, spread):
        x, y, back, high = corners[i]
        dx = width * (x * spread + shear * level * .45)
        dy = depth * (y * spread + back * level + level * .052)
        dz = height * (level + high) + dip * dx + dy * .068
        if not laid:
            # A sloped talus foot buried into the cliff. Pull both ends back so the ledge dies into its host.
            dy -= depth * (max(0, -level) * .42 + x*x*.80)
            dz += height * (min(0, level) * (.6 + x * shear) + .23 * x * shear)
        return p + dx * tangent + dy * n + dz * UP

    start = len(verts)
    if tier == 3:
        # Clipped profile with its own baked AO and face direction. No transparency or camera scripts.
        verts.extend(point(i, z, .94) for i, z in ((3, -.44), (5, -.44), (5, .44), (3, .44)))
        faces.append(tuple(range(start, start + 4)))
        return
    ring = (range(7), (0, 1, 2, 3, 5, 6), (0, 1, 3, 5))[tier]
    layers = (((-.50, .74), (-.34, .99), (.29, 1.0), (.465, .83)),
              ((-.46, .86), (.31, 1.0), (.46, .82)),
              ((-.45, .86), (.43, .94)))[tier]
    if laid:
        layers = tuple((z, .92 if spread < .88 else spread) for z, spread in layers)
    size = len(ring)
    faces.append(tuple(reversed(range(start, start + size))))
    for k, (z, spread) in enumerate(layers):
        verts.extend(point(i, z, spread) for i in ring)
        if k:
            for i in range(size):
                a = start + (k - 1) * size + i
                b = start + (k - 1) * size + (i + 1) % size
                faces.append((a, b, b + size, a + size))
    faces.append(tuple(range(len(verts) - size, len(verts))))


def exposed(name, obj, step, width, rng):
    mesh = obj.data
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    tree = BVHTree.FromPolygons(points, [face.vertices[:] for face in mesh.polygons])
    top = max(p.z for p in points)
    u = rng.uniform
    # Each bedding plane runs continuously across the formation. Interrupt runs at deep joints.
    for edge in range(4):
        a = edge * pi / 2 + .093
        out = Vector((cos(a), sin(a), 0))
        across = UP.cross(out)
        end = max(p.dot(across) for p in points)
        front = max(p.dot(out) for p in points) + 1
        low = min(p.dot(across) for p in points)
        level = .14 * step
        while level < top:
            thick = step * u(.62, 1.42)
            x = low + u(.12, .58) * width
            while x < end:
                length = width * u(.52, 1.57)
                lateral = x
                x += length * u(.77, 1.32)
                if rng.random() < .16:
                    continue
                slope = .093 * out.y + .038 * out.x
                z = level + u(-.18, .17) * step + min(1, level / 4) * slope * lateral
                p, normal, _, _ = tree.ray_cast(front * out + lateral * across + z * UP, -out)
                if p is None or abs(normal.z) > .78 or normal.dot(out) < .36:
                    continue
                # Keep the arch opening, stairs, paths and landing clear. Never extend the wet footprint
                # along the navigable channel. The quay gets hand-laid blocks below.
                if name == "KeeperHomeIsland" and abs(p.x) < 5.2 and p.y > -11:
                    continue
                if "TidalArch" in name and -9.8 < p.x < 2.3 and p.z < 8.8:
                    continue
                if name == "Keeper_LayeredRock" and p.y > 1.2 and abs(p.x) < 4.2:
                    continue
                direction = (out * .56 + Vector((normal.x, normal.y, 0))).normalized()
                thick_here = thick * u(.86, 1.54)
                if name == "Reef":
                    thick_here = min(.38, thick_here)
                depth = min(length * u(.45, .87), step * 1.68)
                if z < .84:
                    depth = min(.64, depth)
                # Keep both shoulders on the same exposed face. Thin stacks and concave corners otherwise
                # produce long floating-looking brackets when the probe lands on a small shoulder.
                side = direction.cross(UP)
                for _ in range(3):
                    if all(tree.ray_cast(p + side * length * sign + direction * depth * .5,
                                         -direction, depth * .85)[0] is not None for sign in (-.32,.32)):
                        break
                    length *= .74
                else:
                    continue
                depth = min(depth, length * .81, thick_here * 1.62)
                pivot = p - direction * depth * u(.19, .32)
                yield pivot, direction, length, depth, thick_here, -slope + u(-.095, .10), rng.randrange(10**7)
            level += thick * u(.78, 1.21)


def quay(rng):
    """Scarp at the water-facing lip of the terrace and staggered stone cheeks beside the treads."""
    u = rng.uniform
    for s in (-1, 1):
        for z, height, run in ((.025, .51, 4.65), (.412, .437, 4.35), (.752, .359, 4.21), (1.012, .259, 3.87)):
            x = .94
            while x < run:
                length = min(run - x + .18, u(.59, 1.29))
                mid = x + length / 2
                y = -2.23 - .064 * (mid - 1.83) ** 2 - .09 * z + u(-.048, .028)
                n = Vector((s * .15 * (mid - 1.45), 1, 0)).normalized()
                yield Vector((s * mid, y, z)), n, length, u(.68, .85), height, u(-.021, .024), rng.randrange(10**7)
                x += length * .91
        for level in range(4):
            y = .04 + max(0, level - 1) * .28
            while y < 2.26:
                length = min(2.44 - y, u(.38, .77))
                z = .10 + .288 * level
                if z + .17 < .56 + int(y / .34 + 1) * (1.28 / 7):
                    yield (Vector((.984 * s, -y - length * .5, z)), Vector((s, 0, 0)),
                           length, u(.255, .365), u(.29, .34), u(-.066, .062), rng.randrange(10**7))
                y += length * .94


def build():
    assert bpy.app.background, "Run separately from the artist's open Blender scene."
    groups = {}
    for index, (fbx, selection) in enumerate(COAST.items()):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(OUT / (fbx + ".fbx")), use_anim=False)
        for name, (spacing, width) in selection.items():
            obj = bpy.data.objects[name + "_LOD0"]
            groups[name] = list(exposed(name, obj, spacing, width, Random(2357 + index)))
    groups["KeeperQuaySteps"] = list(quay(Random(150)))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    matte = bpy.data.materials.new("SeaSlate")
    for tag, stones in groups.items():
        counts = []
        assert stones, tag
        for tier in range(4):
            name = f"Strata_{tag}_LOD{tier}"
            vertices, faces = [], []
            for slab in stones:
                cut(vertices, faces, slab, tier, tag == "KeeperQuaySteps")
            data = bpy.data.meshes.new(name)
            data.from_pydata(vertices, [], faces, shade_flat=True)
            assert not data.validate(verbose=True), name
            data.update()
            data.calc_loop_triangles()
            assert all(t.area > 1e-8 for t in data.loop_triangles), name
            counts.append(len(data.loop_triangles))
            data.materials.append(matte)
            obj = bpy.data.objects.new(name, data)
            bpy.context.collection.objects.link(obj)
            obj.select_set(True)
        print(tag, len(stones), "blocks", counts)
        assert counts[0] > counts[1] > counts[2] > counts[3], tag
    bpy.ops.export_scene.fbx(filepath=str(OUT / "Sea1Strata.fbx"), use_selection=True, object_types={"MESH"},
                            axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL",
                            bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)


if __name__ == "__main__":
    build()

