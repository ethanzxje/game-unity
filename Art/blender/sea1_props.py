# Sea1 props (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Replaces the greybox jetty (cube + cylinders) and reef (dark spheres) of Sea1 and grounds the lighthouse island, a
# 1.7 m thin slab whose flat bottom sits exactly on the water, with a rock apron that goes under the surface plus
# shore boulders (user report 2026-12-12: the models must read as a finished game).
# No new textures: the meshes are UV-mapped onto the lighthouse pack's tiling LH_Wood / LH_Rock materials.
# Output (Art/models/export): Jetty.fbx, JettyHome.fbx, IslandBase.fbx (Reef.fbx moved to sea_rocks.py v2, 2026-12-15), each with <Name>_LOD0 / _LOD1 meshes.
# Frames (Blender; Unity +Z = Blender -Y, Unity +X = Blender -X, checked by the bounds after import):
#   Jetty / JettyHome: origin = tip on the still water, deck runs 10 m / 6 m along Blender -Y (Unity +Z), 2 m wide,
#   deck top 0.56 m.
#   Reef: origin = reef centre on the still water.
#   IslandBase: the LightHouse_Quest3 frame (outline read from Island_LOD0 of the pack FBX).
# Re-runs to the same result (fixed seeds).
import math
import os
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

REPO = "/Users/ethan/develop/game-unity"
LIGHTHOUSE_FBX = REPO + "/Assets/_Game/Art/Models/Quest3/LightHouse/Models/LightHouse_Quest3.fbx"
EXPORT_DIR = REPO + "/Art/models/export"
OUT_COLLECTION = "Sea1Props"
ROCK_TILES_PER_M = 0.163   # texel scale of LH_Rock on the island mesh (measured), so the new rock matches it
PLANKS_PER_TILE = 6        # LH_Wood: 6 planks side by side, grain along V


# ---------------------------------------------------------------- helpers

def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    return mat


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


def finish(bm, name, mat, col, smooth_angle=None, recalc=True):
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material(mat))
    if smooth_angle is not None:
        for p in me.polygons:
            p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(smooth_angle))
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    return obj


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


# ---------------------------------------------------------------- wood (jetty)

def board(bm, uv, rng, centre, axes, half, long_axis, col_width=None):
    """Box with hard edges. axes: 3 unit Vectors, half: 3 half sizes. The grain (V of LH_Wood) follows long_axis and
    every face takes one plank column of the texture, so a board never shows the texture's own plank seams."""
    column = rng.randrange(PLANKS_PER_TILE)
    v_off = rng.random()
    inset = 0.014
    others = [i for i in range(3) if i != long_axis]
    if col_width is None:
        col_width = 2.0 * max(half[others[0]], half[others[1]])
    for n_axis in range(3):
        a_axis, b_axis = [i for i in range(3) if i != n_axis]
        for sign in (-1.0, 1.0):
            corners = []
            for sa, sb in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                p = centre + axes[n_axis] * (half[n_axis] * sign) + axes[a_axis] * (half[a_axis] * sa) + axes[b_axis] * (half[b_axis] * sb)
                corners.append((bm.verts.new(p), sa, sb))
            face = bm.faces.new([c[0] for c in corners])
            for loop, (_, sa, sb) in zip(face.loops, corners):
                if a_axis == long_axis:
                    along, across, across_half = sa * half[a_axis], sb, half[b_axis]
                elif b_axis == long_axis:
                    along, across, across_half = sb * half[b_axis], sa, half[a_axis]
                else:  # end grain: a small patch of the same column
                    along, across, across_half = sb * half[b_axis], sa, half[a_axis]
                u = (column + inset + (across * 0.5 + 0.5) * (1.0 - 2.0 * inset)) / PLANKS_PER_TILE
                v = v_off + along / (PLANKS_PER_TILE * col_width)
                loop[uv].uv = (u, v)


def pile(bm, uv, rng, base, top, radius, sides):
    """Round pile from base to top (Vectors), slightly tapered, capped on top."""
    column = rng.randrange(PLANKS_PER_TILE)
    v_off = rng.random()
    axis = (top - base)
    length = axis.length
    axis.normalize()
    side = axis.cross(Vector((0.0, 1.0, 0.0)))
    if side.length < 1e-3:
        side = axis.cross(Vector((1.0, 0.0, 0.0)))
    side.normalize()
    fwd = axis.cross(side)
    circ = 2.0 * math.pi * radius
    ring_b, ring_t = [], []
    for i in range(sides):
        a = 2.0 * math.pi * i / sides
        d = side * math.cos(a) + fwd * math.sin(a)
        ring_b.append(base + d * radius * 1.06)
        ring_t.append(top + d * radius * 0.94 + axis * rng.uniform(-0.06, 0.02))   # worn, split pile head
    for i in range(sides):
        j = (i + 1) % sides
        vs = [bm.verts.new(p) for p in (ring_b[i], ring_b[j], ring_t[j], ring_t[i])]
        face = bm.faces.new(vs)
        us = (i / sides, (i + 1) / sides, (i + 1) / sides, i / sides)
        vv = (0.0, 0.0, length, length)
        for loop, u, v in zip(face.loops, us, vv):
            loop[uv].uv = ((column + 0.03 + u * 0.94) / PLANKS_PER_TILE, v_off + v / (PLANKS_PER_TILE * circ))
    cap = bm.faces.new([bm.verts.new(p) for p in ring_t])
    for loop, i in zip(cap.loops, range(sides)):
        a = 2.0 * math.pi * i / sides
        loop[uv].uv = ((column + 0.5 + 0.4 * math.cos(a)) / PLANKS_PER_TILE, v_off + 0.03 * math.sin(a))


X, Y, Z = Vector((1.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((0.0, 0.0, 1.0))
JETTY_HALF_WIDTH = 1.0
DECK_TOP = 0.56
# name -> (deck length m, pile rows as distances from the tip m, seed). Jetty = the lighthouse's; JettyHome = the 6 m
# one the boat starts beside (Sea1Builder.HomeJettyTip).
JETTIES = {
    "Jetty": (10.0, (0.15, 2.6, 5.05, 7.5, 9.85), 11),
    "JettyHome": (6.0, (0.15, 2.95, 5.85), 17),
}


def build_jetty(col, lod, name, bell=False):
    JETTY_LENGTH, PILE_ROWS, seed = JETTIES[name]
    rng = random.Random(seed)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    plank_t = 0.05
    if lod == 0:
        # Deck planks across the pier, each a little different: length, skew, height, one lifted end.
        pitch, width = 0.252, 0.24
        count = int(JETTY_LENGTH / pitch)
        for i in range(count):
            y = -(i + 0.5) * pitch
            yaw = math.radians(rng.uniform(-0.7, 0.7))
            half_len = JETTY_HALF_WIDTH + rng.uniform(-0.03, 0.05)
            centre = Vector((rng.uniform(-0.02, 0.02), y, DECK_TOP - plank_t * 0.5 + rng.uniform(-0.004, 0.004)))
            # Years of use (user request 2026-12-12): a plank gone, ends snapped off, boards warped up at one end.
            fate = rng.random()
            tilt = 0.0
            if 2 < i < count - 2:
                if fate < 0.05:
                    continue
                if fate > 0.87:
                    lost = rng.uniform(0.25, 0.6)
                    half_len -= lost * 0.5
                    centre.x += lost * 0.5 * rng.choice((-1.0, 1.0))
                elif fate > 0.76:
                    tilt = math.radians(rng.uniform(1.5, 3.5)) * rng.choice((-1.0, 1.0))
                    centre.z += 0.012
            ax = Vector((math.cos(yaw) * math.cos(tilt), math.sin(yaw) * math.cos(tilt), math.sin(tilt)))
            ay = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
            board(bm, uv, rng, centre, (ax, ay, ax.cross(ay)), (half_len, width * 0.5, plank_t * 0.5), 0)
    else:
        # One slab: the texture's 6 plank columns run across the pier, repeated along it.
        slab = bm.faces
        h = plank_t * 0.5
        c = Vector((0.0, -JETTY_LENGTH * 0.5, DECK_TOP - h))
        half = (JETTY_HALF_WIDTH, JETTY_LENGTH * 0.5, h)
        for n_axis, a_axis, b_axis in ((2, 0, 1), (0, 1, 2), (1, 0, 2)):
            axes = (X, Y, Z)
            for sign in (-1.0, 1.0):
                corners = []
                for sa, sb in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = c + axes[n_axis] * (half[n_axis] * sign) + axes[a_axis] * (half[a_axis] * sa) + axes[b_axis] * (half[b_axis] * sb)
                    corners.append(bm.verts.new(p))
                face = slab.new(corners)
                for loop in face.loops:
                    p = loop.vert.co
                    loop[uv].uv = (-p.y / (0.252 * PLANKS_PER_TILE), (p.x + p.z) / (PLANKS_PER_TILE * 0.24))
    # Stringers under the deck, along the pier.
    for x in (-0.7, 0.7):
        board(bm, uv, rng, Vector((x, -JETTY_LENGTH * 0.5, DECK_TOP - plank_t - 0.08)), (X, Y, Z), (0.06, JETTY_LENGTH * 0.5 - 0.03, 0.08), 1)
    sides = 8 if lod == 0 else 6
    for row, d in enumerate(PILE_ROWS):
        y = -d
        tall = row < 2          # the two outer rows stand above the deck as mooring posts
        for sx in (-1.0, 1.0):
            lean = Vector((rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), 0.0))
            top_z = (1.18 + rng.uniform(-0.06, 0.08)) if tall else 0.36
            if bell and row == 0 and sx < 0:
                lean = Vector((0.0, 0.0, 0.0))
                top_z = BELL_POST_TOP   # the bell post (see build_bell)
            base = Vector((sx * 1.06, y, -2.2)) - lean * 2.2
            top = Vector((sx * 1.06, y, top_z)) + lean * top_z
            pile(bm, uv, rng, base, top, 0.11 + rng.uniform(-0.01, 0.012), sides)
        # Cap beam across each pile pair, under the stringers.
        board(bm, uv, rng, Vector((0.0, y, DECK_TOP - plank_t - 0.16 - 0.06)), (X, Y, Z), (1.2, 0.06, 0.06), 0)
        if lod == 0 and row < 3:
            # Diagonal brace between the pair, in the tidal zone.
            a = Vector((-0.98, y - 0.13, 0.16))
            b = Vector((0.98, y - 0.13, -0.62))
            d_axis = (b - a).normalized()
            board(bm, uv, rng, (a + b) * 0.5, (d_axis, Y, d_axis.cross(Y).normalized()), ((b - a).length * 0.5, 0.02, 0.055), 0)
    # World look pass 2026-12-15: from the boat (eye 0.9 m, deck top 0.56 m) the deck is seen almost edge on and read as
    # loose slats over piles. A fascia board on each side gives it a solid edge.
    for sx in (-1.0, 1.0):
        board(bm, uv, rng, Vector((sx * (JETTY_HALF_WIDTH + 0.025), -JETTY_LENGTH * 0.5, DECK_TOP - 0.11)), (X, Y, Z),
              (0.025, JETTY_LENGTH * 0.5, 0.1), 1)
    # Ladder down the tip face into the water, its rails standing 0.85 m above the deck as grab handles.
    rail_top, rail_bottom = DECK_TOP + 0.85, -1.0
    for sx in (-1.0, 1.0):
        board(bm, uv, rng, Vector((LADDER_X + sx * 0.22, 0.07, (rail_top + rail_bottom) * 0.5)), (X, Y, Z),
              (0.03, 0.04, (rail_top - rail_bottom) * 0.5), 2)
    if lod == 0:
        for k in range(5):
            board(bm, uv, rng, Vector((LADDER_X, 0.07, DECK_TOP - 0.28 - k * 0.3)), (X, Y, Z), (0.2, 0.025, 0.022), 0)
    if bell:
        # Bell post: the tip pile on -X rises to BELL_POST_TOP, an arm reaches over the deck, the bell hangs from it.
        arm_z = BELL_POST_TOP - 0.12
        board(bm, uv, rng, Vector(((-1.06 + BELL_X) * 0.5 - 0.05, -0.15, arm_z)), (X, Y, Z),
              ((BELL_X + 1.06) * 0.5 + 0.12, 0.05, 0.06), 0)
        if lod == 0:
            # Knee brace under the arm.
            a, b = Vector((-1.0, -0.15, arm_z - 0.5)), Vector((-0.7, -0.15, arm_z - 0.06))
            d_axis = (b - a).normalized()
            board(bm, uv, rng, (a + b) * 0.5, (d_axis, Y, d_axis.cross(Y).normalized()), ((b - a).length * 0.5, 0.035, 0.035), 0)
    return finish(bm, "%s_LOD%d" % (name, lod), "LH_Wood", col)


# The lighthouse jetty's bell (Sea1Builder plays SFX_Bell from it: navigation by sound, 03-content.md). Jetty frame:
# tip at the origin, bell centre at Blender (BELL_X, -0.15, BELL_Z) = Unity local (-BELL_X, BELL_Z, 0.15).
LADDER_X = 0.45
BELL_X = -0.45
BELL_POST_TOP = 2.75
BELL_Z = 2.32   # bell centre height (mouth 2.12, crown 2.52)
# Lathe profile of a ship's bell: (height from the mouth, radius), m.
BELL_PROFILE = ((0.0, 0.165), (0.03, 0.16), (0.09, 0.13), (0.2, 0.115), (0.3, 0.105), (0.36, 0.08), (0.4, 0.035))


def build_bell(col, lod, name):
    """Bronze bell under the arm of the bell post, plus its clapper; LH_Iron (one extra draw call)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    sides = 14 if lod == 0 else 8
    mouth_z = BELL_Z - 0.2
    rings = []
    for h, r in BELL_PROFILE:
        ring = []
        for i in range(sides):
            a = 2.0 * math.pi * i / sides
            ring.append(bm.verts.new((BELL_X + r * math.cos(a), -0.15 + r * math.sin(a), mouth_z + h)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            f = bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
            for loop, (u, v) in zip(f.loops, ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))):
                loop[uv].uv = (u / sides, v / (len(rings) - 1))
    bm.faces.new(rings[-1])   # crown cap
    # Inside of the bell (a darker hollow when seen from below): the mouth ring closed one step up.
    inner = [bm.verts.new((BELL_X + 0.14 * math.cos(2.0 * math.pi * i / sides), -0.15 + 0.14 * math.sin(2.0 * math.pi * i / sides),
                           mouth_z + 0.05)) for i in range(sides)]
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((rings[0][j], rings[0][i], inner[i], inner[j]))
    bm.faces.new(list(reversed(inner)))
    # Shackle on the crown, up to the arm.
    board(bm, uv, random.Random(3), Vector((BELL_X, -0.15, BELL_POST_TOP - 0.12 - 0.06 - 0.09)), (X, Y, Z), (0.02, 0.02, 0.1), 2)
    if lod == 0:
        board(bm, uv, random.Random(4), Vector((BELL_X, -0.15, mouth_z - 0.04)), (X, Y, Z), (0.025, 0.025, 0.04), 2)
    return finish(bm, "%s_Bell_LOD%d" % (name, lod), "LH_Iron", col, smooth_angle=40.0)


# ---------------------------------------------------------------- rock

def rock_params(rng):
    cuts = []
    for _ in range(6):
        n = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.5, 1))).normalized()
        cuts.append((n, rng.uniform(0.5, 0.85)))
    return {"offset": Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50))), "cuts": cuts,
            "yaw": rng.uniform(0, 2 * math.pi), "tilt": Vector((rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2), 0.0))}


def add_rock(bm, uv, params, centre, size, subdiv):
    """Faceted boulder: an icosphere pushed by fractal noise and cut by a few planes; same shape at every subdiv."""
    geom = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    verts = geom["verts"]
    rot = Matrix.Rotation(params["yaw"], 3, "Z") @ Matrix.Rotation(params["tilt"].x, 3, "X") @ Matrix.Rotation(params["tilt"].y, 3, "Y")
    for v in verts:
        d = v.co.normalized()
        p = d * (1.0 + 0.30 * noise.fractal(d * 1.4 + params["offset"], 1.0, 2.0, 3))
        for n, dist in params["cuts"]:
            t = p.dot(n)
            if t > dist:
                p -= n * (t - dist) * 0.9
        p = Vector((p.x * size[0], p.y * size[1], p.z * size[2]))
        v.co = rot @ p + centre
    faces = set(f for v in verts for f in v.link_faces)
    for f in faces:
        n = f.normal if f.normal.length > 0 else Vector((0, 0, 1))
        f.normal_update()
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            p = loop.vert.co
            if az >= ax and az >= ay:
                u, w = p.x, p.y
            elif ax >= ay:
                u, w = p.y, p.z
            else:
                u, w = p.x, p.z
            loop[uv].uv = (u * ROCK_TILES_PER_M + params["offset"].x, w * ROCK_TILES_PER_M + params["offset"].y)


REEF_ROCKS = (  # centre (x, y, z), size (half extents before noise), big
    ((0.0, 0.0, -0.22), (1.25, 0.95, 0.62), True),
    ((1.7, -0.8, -0.30), (0.95, 0.75, 0.52), True),
    ((-1.35, -1.3, -0.24), (0.8, 0.9, 0.42), True),
    ((0.5, 1.6, -0.20), (0.7, 0.55, 0.36), False),
    ((-1.9, 0.7, -0.16), (0.5, 0.42, 0.24), False),
    ((2.4, 1.0, -0.14), (0.42, 0.5, 0.2), False),
)


def build_reef(col, lod):
    rng = random.Random(23)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for centre, size, big in REEF_ROCKS:
        params = rock_params(rng)
        subdiv = (3 if big else 2) if lod == 0 else 2
        add_rock(bm, uv, params, Vector(centre), size, subdiv)
    return finish(bm, "Reef_LOD%d" % lod, "LH_Rock", col, smooth_angle=38)


# ---------------------------------------------------------------- island base (apron + boulders)

def island_outline(bins):
    obj = bpy.data.objects.get("Island_LOD0")
    if obj is None:
        col = bpy.data.collections.new("LightHouse_src")
        bpy.context.scene.collection.children.link(col)
        bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children[col.name]
        bpy.ops.import_scene.fbx(filepath=LIGHTHOUSE_FBX)
        obj = bpy.data.objects["Island_LOD0"]
    pts = np.array([(obj.matrix_world @ v.co)[:] for v in obj.data.vertices])
    c = pts[:, :2].mean(0)
    ang = np.arctan2(pts[:, 1] - c[1], pts[:, 0] - c[0])
    rad = np.hypot(pts[:, 0] - c[0], pts[:, 1] - c[1])
    index = ((ang + math.pi) / (2 * math.pi) * bins).astype(int) % bins
    r = np.array([rad[index == i].max() if (index == i).any() else 0.0 for i in range(bins)])
    for i in range(bins):  # fill empty bins
        if r[i] == 0.0:
            r[i] = max(r[(i - 1) % bins], r[(i + 1) % bins])
    r = (np.roll(r, 1) + 2.0 * r + np.roll(r, -1)) / 4.0
    return c, r


def ring_noise(theta, k, seed):
    return 0.5 + 0.5 * noise.noise(Vector((math.cos(theta) * k, math.sin(theta) * k, seed)))


def build_apron(col, lod, centre, radius):
    """Rock apron around the island: a low ledge out of the cliff foot, awash at the waterline, then down to -2.2 m."""
    bins = len(radius)
    step = 1 if lod == 0 else 2
    profile = (  # (radial offset, radial noise, height, height noise)
        (-0.9, 0.0, 0.30, 0.0),
        (0.15, 0.55, 0.22, 0.14),
        (0.95, 0.9, -0.04, 0.08),
        (1.9, 1.0, -0.7, 0.2),
        (3.0, 1.0, -2.2, 0.0),
    )
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rings = []
    arc = [0.0]
    idx = list(range(0, bins, step))
    for k, i in enumerate(idx):
        theta = -math.pi + (i + 0.5) * 2 * math.pi / bins
        d = Vector((math.cos(theta), math.sin(theta), 0.0))
        row = []
        for j, (off, off_n, z, z_n) in enumerate(profile):
            rr = radius[i] + off + off_n * (ring_noise(theta, 3.1, 4.0 + j) - 0.3) + 0.35 * off_n * (ring_noise(theta, 11.0, 9.0 + j) - 0.5)
            zz = z + z_n * (ring_noise(theta, 7.0, 20.0 + j) - 0.5) * 2.0
            row.append(Vector((centre[0], centre[1], 0.0)) + d * rr + Vector((0.0, 0.0, zz)))
        rings.append(row)
        if k > 0:
            arc.append(arc[-1] + (rings[k][1] - rings[k - 1][1]).length)
    arc.append(arc[-1] + (rings[0][1] - rings[-1][1]).length)
    count = len(rings)
    verts = [[bm.verts.new(p) for p in row] for row in rings]
    for k in range(count):
        n = (k + 1) % count
        dist = 0.0
        for j in range(len(profile) - 1):
            # Counter-clockwise ring, profile going outward: this winding faces up / out.
            face = bm.faces.new((verts[k][j], verts[k][j + 1], verts[n][j + 1], verts[n][j]))
            seg = (rings[k][j + 1] - rings[k][j]).length
            uvs = ((arc[k], dist), (arc[k], dist + seg), (arc[k + 1], dist + seg), (arc[k + 1], dist))
            for loop, (u, v) in zip(face.loops, uvs):
                loop[uv].uv = (u * ROCK_TILES_PER_M, v * ROCK_TILES_PER_M)
            dist += seg
    bm.normal_update()
    up = sum(f.normal.z for f in bm.faces)
    if up < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return finish(bm, "IslandApron_LOD%d" % lod, "LH_Rock", col, smooth_angle=50, recalc=False)


def boulder_layout(centre, radius):
    rng = random.Random(37)
    bins = len(radius)
    out = []
    tries = 0
    # World look pass 2026-12-15 (art-reviewer S2: egg-shaped boulders as big as the tower base): the sculpted IslandRim
    # outcrops (sea_rocks.py) now make the shore; these are only the small loose stones between them.
    while len(out) < 16 and tries < 400:
        tries += 1
        i = rng.randrange(bins)
        theta = -math.pi + (i + rng.random()) * 2 * math.pi / bins
        big = rng.random() < 0.35
        s = rng.uniform(0.55, 0.9) if big else rng.uniform(0.25, 0.5)
        rr = radius[i] + rng.uniform(0.1, 1.9)
        x = centre[0] + math.cos(theta) * rr
        y = centre[1] + math.sin(theta) * rr
        # Keep the jetty lane clear: the jetty runs along Blender -Y from the tip at y = -20.1 (Unity +Z), 2 m wide,
        # and the boat comes alongside it.
        if y < -6.0 and abs(x) < 4.5:
            continue
        if any((x - o[0][0]) ** 2 + (y - o[0][1]) ** 2 < (0.8 * (s + o[1][0])) ** 2 for o in out):
            continue
        size = (s * rng.uniform(0.85, 1.3), s * rng.uniform(0.7, 1.1), s * rng.uniform(0.35, 0.55))
        z = -0.25 * size[2] + rng.uniform(-0.1, 0.12)
        out.append(((x, y, z), size, big, rock_params(rng)))
    return out


def build_boulders(col, lod, layout):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for centre, size, big, params in layout:
        subdiv = (3 if big else 2) if lod == 0 else (2 if big else 1)
        add_rock(bm, uv, params, Vector(centre), size, subdiv)
    return finish(bm, "IslandBoulders_LOD%d" % lod, "LH_Rock", col, smooth_angle=38)


# ---------------------------------------------------------------- export

def export(objs, name):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    out = os.path.join(EXPORT_DIR, name)
    # Same settings as export_game.py: meters, Y up, -Z forward, transforms baked.
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)
    return out


def main():
    centre, radius = island_outline(96)
    col = collection()
    jetty = [build_jetty(col, 0, "Jetty", bell=True), build_jetty(col, 1, "Jetty", bell=True),
             build_bell(col, 0, "Jetty"), build_bell(col, 1, "Jetty")]
    home = [build_jetty(col, 0, "JettyHome"), build_jetty(col, 1, "JettyHome")]
    layout = boulder_layout(centre, radius)
    base = [build_apron(col, 0, centre, radius), build_apron(col, 1, centre, radius),
            build_boulders(col, 0, layout), build_boulders(col, 1, layout)]
    for objs, name in ((jetty, "Jetty.fbx"), (home, "JettyHome.fbx"), (base, "IslandBase.fbx")):
        path = export(objs, name)
        print("EXPORTED", path, {o.name: tris(o) for o in objs})
    # Preview layout in Blender only (the exports above are in their own frames): jetty at the tip, reef beside it.
    for o in jetty:
        o.location = (0.0, -20.1, 0.0)
        o.rotation_euler = (0.0, 0.0, math.pi)
    for o in home:
        o.location = (30.0, -20.0, 0.0)
    for o in col.objects:
        if o.name.endswith("_LOD1"):
            o.hide_set(True)
            o.hide_render = True
    print("boulders", len(layout))


main()
