# Jetty dressing for Sea1 (world look pass 2026-12-15, plan item B2 "signs of life"): fish crates, a coiled rope, a
# lobster pot and a faded fishing float on the lighthouse jetty and on the home jetty. Own work, Blender 5.3 via the
# Blender MCP. Every prop <= 500 triangles at LOD0, no new texture: LH_Wood (crates, pot), WH_Rope (rope),
# LH_RedMetal (float); Quest3ArtBuilder.BuildJetty assigns them by the object name.
# Frame = the jetty's own (sea1_props.py): deck along Blender -Y from the tip at y = 0, deck top 0.56 m.
# Props stay ~2 m or more from the tip (the boat docks there) and off the centre line (the walk to the shore).
# Run in Blender: exec(open(".../jetty_dressing.py").read()). Exports Art/models/export/{JettyDressing,HomeDressing}.fbx.
import math
import sys
from pathlib import Path
import random

import bmesh
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent if "__file__" in globals() else Path("/Users/ethan/develop/game-unity/Art/blender")
sys.path.insert(0, str(here))
from solid_pier import beam
_src = (here / "sea1_props.py").read_text()
exec(_src[:_src.rindex("\nmain()")], globals())   # helpers only (board, finish, export, material, DECK_TOP, X, Y, Z)

ROPE_COLOUR_RINGS = 3


def solid_slat(bm, uv, rng, centre, axes, half, long_axis):
    # Connected vertices let the normal pass orient every side of a slat consistently.
    beam(bm, uv, rng, centre, tuple(2*h for h in half), long_axis, 0, axes)


def crate(bm, uv, rng, base, yaw, size, lod):
    """Open fish crate: floor, 4 slatted walls (LOD0: 2 slats a side with a gap), corner posts."""
    w, d, h = size
    ax = Vector((math.cos(yaw), math.sin(yaw), 0.0))
    ay = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
    t = 0.018
    if lod > 0:
        solid_slat(bm, uv, rng, base + Z * (h * 0.5), (ax, ay, Z), (w * 0.5, d * 0.5, h * 0.5), 0)
        return
    solid_slat(bm, uv, rng, base + Z * (t * 0.5), (ax, ay, Z), (w * 0.5, d * 0.5, t * 0.5), 0)
    slat = (h - 0.03) / 2.0
    for k in range(2):
        z = t + slat * (k + 0.5) + 0.01 * k
        for side in (-1.0, 1.0):
            solid_slat(bm, uv, rng, base + ay * (side * (d * 0.5 - t * 0.5)) + Z * z, (ax, ay, Z),
                  (w * 0.5, t * 0.5, slat * 0.42), 0)
            solid_slat(bm, uv, rng, base + ax * (side * (w * 0.5 - t * 0.5)) + Z * z, (ax, ay, Z),
                  (t * 0.5, d * 0.5 - t, slat * 0.42), 1)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            solid_slat(bm, uv, rng, base + ax * (sx * (w * 0.5 - 0.025)) + ay * (sy * (d * 0.5 - 0.025)) + Z * (h * 0.5),
                  (ax, ay, Z), (0.022, 0.022, h * 0.5), 2)


def torus(bm, uv, centre, major, minor, seg, sides, v0, lift=0.0):
    """Ring of rope; U around the strand, V along it (WH_Rope twists along V)."""
    rings = []
    for i in range(seg + 1):
        a = 2.0 * math.pi * i / seg
        c = centre + Vector((math.cos(a) * major, math.sin(a) * major, lift * i / seg))
        radial = Vector((math.cos(a), math.sin(a), 0.0))
        ring = []
        for j in range(sides + 1):
            b = 2.0 * math.pi * j / sides
            ring.append(bm.verts.new(c + radial * (math.cos(b) * minor) + Z * (math.sin(b) * minor)))
        rings.append(ring)
    length = 2.0 * math.pi * major
    for i in range(seg):
        for j in range(sides):
            f = bm.faces.new((rings[i][j], rings[i + 1][j], rings[i + 1][j + 1], rings[i][j + 1]))
            for loop, (ii, jj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                loop[uv].uv = (jj / sides, v0 + length * ii / seg / (2.0 * math.pi * minor * 4.0))


def rope_coil(bm, uv, base, lod):
    """A flat coil of mooring rope: stacked turns, each a little smaller."""
    minor = 0.02
    if lod > 0:
        torus(bm, uv, base + Z * minor, 0.2, minor * 1.6, 8, 4, 0.0)
        return
    for k in range(ROPE_COLOUR_RINGS):
        torus(bm, uv, base + Z * (minor + k * minor * 1.7), 0.23 - k * 0.035, minor, 14, 5, k * 0.37)


def lathe(bm, uv, base, profile, sides):
    """Surface of revolution round Z; profile = ((z, r), ...) bottom to top. U round, V up."""
    rings = []
    for z, r in profile:
        ring = []
        for i in range(sides + 1):
            a = 2.0 * math.pi * i / sides
            ring.append(bm.verts.new(base + Vector((math.cos(a) * r, math.sin(a) * r, z))))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            f = bm.faces.new((rings[k][i], rings[k][i + 1], rings[k + 1][i + 1], rings[k + 1][i]))
            for loop, (kk, ii) in zip(f.loops, ((k, i), (k, i + 1), (k + 1, i + 1), (k + 1, i))):
                loop[uv].uv = (ii / sides, profile[kk][0] * 0.8)


FLOAT_PROFILE = ((0.0, 0.0), (0.03, 0.07), (0.09, 0.115), (0.17, 0.13), (0.26, 0.115), (0.32, 0.07), (0.35, 0.02),
                 (0.38, 0.02), (0.38, 0.0))


def fishing_float(bm, uv, top, lod):
    """Old pear-shaped float hanging off the deck edge by its eye (top = the eye)."""
    prof = FLOAT_PROFILE if lod == 0 else FLOAT_PROFILE[::2] + (FLOAT_PROFILE[-1],)
    lathe(bm, uv, top - Z * 0.38, prof, 12 if lod == 0 else 6)


def lobster_pot(bm, uv, rng, base, yaw, lod):
    """Slatted wooden pot: base board, three bows (boards round a half circle), slats along the top."""
    ax = Vector((math.cos(yaw), math.sin(yaw), 0.0))
    ay = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
    length, radius = 0.62, 0.24
    if lod > 0:
        solid_slat(bm, uv, rng, base + Z * (radius * 0.5), (ax, ay, Z), (length * 0.5, radius, radius * 0.5), 0)
        return
    solid_slat(bm, uv, rng, base + Z * 0.012, (ax, ay, Z), (length * 0.5, radius, 0.012), 0)
    steps = 7
    for bow in (-0.27, 0.0, 0.27):
        for s in range(steps):
            a0 = math.pi * s / steps
            a1 = math.pi * (s + 1) / steps
            am = 0.5 * (a0 + a1)
            centre = base + ax * bow + ay * (math.cos(am) * radius) + Z * (0.02 + math.sin(am) * radius)
            tangent = (ay * -math.sin(am) + Z * math.cos(am)).normalized()
            normal = (ay * math.cos(am) + Z * math.sin(am)).normalized()
            seg = 2.0 * radius * math.sin((a1 - a0) * 0.5)
            solid_slat(bm, uv, rng, centre, (ax, -tangent, normal), (0.021, seg * 0.54, 0.015), 1)
    for sign in (-1, 1):
        for side in (-1, 1):
            solid_slat(bm, uv, rng, base + ax * (sign*.292) + ay * (side*.071) + Z*.129,
                 (ax, ay, Z), (.012, .019, .112), 2)
    for a in (0.23, 0.69, 1.14, 1.57, 2.00, 2.45, 2.91):
        centre = base + ay * (math.cos(a) * (radius + 0.01)) + Z * (0.02 + math.sin(a) * (radius + 0.01))
        normal = (ay * math.cos(a) + Z * math.sin(a)).normalized()
        tangent = (ay * -math.sin(a) + Z * math.cos(a)).normalized()
        solid_slat(bm, uv, rng, centre, (ax, -tangent, normal), (length * 0.5, 0.033, 0.012), 0)


def deck(x, y):
    return Vector((x, y, DECK_TOP))


# Per jetty: crates (base, yaw, size), rope coil base, pot (base, yaw), float eye. Blender frame (Unity x = -x, z = -y).
DRESSING = {
    "JettyDressing": {
        "seed": 31,
        "crates": [(deck(0.55, -8.55), 0.08, (0.55, 0.38, 0.26)), (deck(0.57, -8.5) + Z * 0.262, -0.12, (0.55, 0.38, 0.26)),
                   (deck(0.62, -7.95), 0.3, (0.55, 0.38, 0.26))],
        "rope": deck(-0.6, -4.3),
        "pot": (deck(-0.55, -7.4), 1.52),
        "float": Vector((1.13, -6.25, DECK_TOP - 0.08)),
    },
    "HomeDressing": {
        "seed": 47,
        "crates": [(deck(-0.6, -5.2), -0.2, (0.55, 0.38, 0.26))],
        "rope": deck(0.6, -3.6),
        "pot": (deck(0.55, -4.75), 1.65),
        "float": Vector((-1.13, -2.4, DECK_TOP - 0.08)),
    },
}


def build(col, name, lod):
    spec = DRESSING[name]
    out = []
    rng = random.Random(spec["seed"] + lod)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for base, yaw, size in spec["crates"]:
        crate(bm, uv, rng, base, yaw, size, lod)
    pot_base, pot_yaw = spec["pot"]
    lobster_pot(bm, uv, rng, pot_base, pot_yaw, lod)
    assert all(e.is_manifold for e in bm.edges), "Open crate or pot slat"
    assert len(bm.faces) * 2 <= 1000
    out.append(finish(bm, "%s_Wood_LOD%d" % (name, lod), "LH_Wood", col))
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rope_coil(bm, uv, spec["rope"], lod)
    out.append(finish(bm, "%s_Rope_LOD%d" % (name, lod), "WH_Rope", col, smooth_angle=80))
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    fishing_float(bm, uv, spec["float"], lod)
    out.append(finish(bm, "%s_Float_LOD%d" % (name, lod), "LH_RedMetal", col, smooth_angle=60))
    return out


def dressing_main():
    col = collection()
    report = {}
    for name in DRESSING:
        objs = build(col, name, 0) + build(col, name, 1)
        export(objs, name + ".fbx")
        report[name] = {o.name: tris(o) for o in objs}
    print("DRESSING", report)
    return report


REPORT = dressing_main()
