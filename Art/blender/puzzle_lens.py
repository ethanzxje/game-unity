# Lamp-room puzzle lens (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: user request 2026-12-12 "tôi muốn gắn vào cái đèn to ấy cứ không phải gắn vào cục kia ... Vẽ lại cả model đó nếu cần
# nhưng cho nó không bị xuyên mà vẫn hợp lý" + "các vòm nó bị đè lên nhau xuyên vật thể", then "vòng Fresnel cần gắn sẽ ở vị
# trí random". The vendor lens (Lens_Glass: 13.9k faces of overlapping glass bands) is replaced by this one: a beehive of
# 12 horizontal bands, each split by 12 vertical brass ribs into 12 curved glass panels, every panel its own object.
# The game hides 3 randomly picked panels at load and the player puts loose copies back (LampPuzzleController).
#
# Frame (metres, Z up in Blender = Unity Y up): origin = the lens base centre = Lens_Pivot of LampRoom_Quest3.fbx (the
# vendor glass spans 0.12 .. 1.97 m above it, 1.54 m wide; this one 0.11 .. 1.89 m, 1.55 m wide).
# Objects (Blender names = Unity node names):
#   Lens_Brass        base discs, 13 band rings (each ring is the shelf its band's glass rests on, 2 cm proud of the
#                     glass), 12 ribs, dome and finial; one mesh, material PL_Brass.
#   Lens_GlassStatic  panels of the bands that are never missing (b5..b11 sit above standing reach), one mesh, PL_Glass.
#   Panel_b{b}_s{s}   b0..b4 (centre 1.07 .. 1.68 m above the floor with the pivot 0.86 m up), s0..s11 around: one
#                     curved glass panel each, PL_Glass. Origin = the panel centre, local +Z = outward normal (away from the
#                     lens axis), +Y = up: the same pose as its socket.
#   Socket_b{b}_s{s}  empty with the same pose as its panel (where a loose copy is seated).
# Every panel is 3 mm clear of its ribs (side) and of the rings above and below, so a seated copy never touches anything.
# Output: Art/models/export/PuzzleLens.fbx, preview renders in docs/captures/puzzle-lens (PREVIEW = True).
# Re-runs to the same result (no randomness).
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

REPO = "/Users/ethan/develop/game-unity"
EXPORT = REPO + "/Art/models/export/PuzzleLens.fbx"
CAPTURES = REPO + "/docs/captures/puzzle-lens"
COLLECTION = "PuzzleLens"
PREVIEW_COLLECTION = "PuzzleLens_preview"
PREVIEW = True

SEGMENTS = 12                     # ribs / panels around
BANDS = 12
CANDIDATE_BANDS = 5               # b0..b4 are separate objects (the game may pick them); the rest are merged
PITCH = 0.15                      # distance between ring centres
RING0_Z = 0.10
RING_HALF = 0.010                 # ring half height
CLEAR = 0.003                     # panel clearance to rings and ribs
RIB_HALF = 0.013                  # rib half width (constant)
GLASS_IN, GLASS_OUT, BULGE = 0.010, 0.002, 0.016   # glass inner / outer offset from the profile, mid-height bulge
RING_IN, RING_OUT = 0.022, 0.024  # ring extent around the profile radius (outer = the visible shelf)
RIB_IN, RIB_OUT = 0.022, 0.014
ARC_STEPS = 3                     # facets across a panel's arc (same 10 degree facets as the rings: 3 per 30)
PROFILE_POINTS = 5                # points across a panel's height on the outer surface
RING_STEPS = SEGMENTS * 3

# Barrel profile: radius of the glass middle surface by height (the vendor lens, a little slimmer).
KNOTS = [(0.10, 0.50), (0.30, 0.63), (0.50, 0.705), (0.70, 0.74), (0.90, 0.755), (1.10, 0.75), (1.30, 0.72),
         (1.50, 0.65), (1.70, 0.54), (1.90, 0.38)]


def rho(z):
    """Cubic Hermite through KNOTS with Catmull-Rom tangents (smooth, passes through every knot)."""
    zs = [k[0] for k in KNOTS]
    rs = [k[1] for k in KNOTS]
    n = len(zs)
    z = min(max(z, zs[0]), zs[-1])
    i = 0
    while i < n - 2 and z > zs[i + 1]:
        i += 1

    def tangent(j):
        a, b = max(j - 1, 0), min(j + 1, n - 1)
        return (rs[b] - rs[a]) / (zs[b] - zs[a])

    h = zs[i + 1] - zs[i]
    t = (z - zs[i]) / h
    h00, h10, h01, h11 = 2 * t**3 - 3 * t**2 + 1, t**3 - 2 * t**2 + t, -2 * t**3 + 3 * t**2, t**3 - t**2
    return h00 * rs[i] + h10 * h * tangent(i) + h01 * rs[i + 1] + h11 * h * tangent(i + 1)


def ring_z(i):
    return RING0_Z + i * PITCH


def pol(radius, angle, z):
    return Vector((radius * math.cos(angle), radius * math.sin(angle), z))


# ------------------------------------------------------------------------------------------------ materials

def material(name, color, metallic, roughness):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return mat


def materials():
    # Linear values of the sRGB looks used in Unity: LR_LensGlass (0.9, 0.97, 0.96) smooth 0.98 metallic 0.2; brass from
    # the room's LR_Brass albedo (mean 0.66 0.59 0.41), metallic 0.8, smoothness 0.6.
    glass = material("PL_Glass", (0.79, 0.93, 0.91), 0.2, 0.02)
    brass = material("PL_Brass", (0.40, 0.31, 0.12), 0.8, 0.4)
    return glass, brass


# ------------------------------------------------------------------------------------------------ geometry

def new_face(bm, verts):
    try:
        return bm.faces.new(verts)
    except ValueError:
        return None  # degenerate (axis points)


def revolve(bm, profile, steps):
    """Solid of revolution of a profile [(r, z)...] given counter-clockwise in the (r, z) plane (outside on the right)."""
    columns = []
    axis = {}
    for (r, z) in profile:
        if r < 1e-9:
            axis[z] = axis.get(z) or bm.verts.new((0.0, 0.0, z))
            columns.append([axis[z]] * steps)
        else:
            columns.append([bm.verts.new(pol(r, 2 * math.pi * i / steps, z)) for i in range(steps)])
    for k in range(len(profile)):
        a, b = columns[k], columns[(k + 1) % len(profile)]
        for i in range(steps):
            j = (i + 1) % steps
            quad = [a[i], a[j], b[j], b[i]]
            uniq = []
            for v in quad:
                if v not in uniq:
                    uniq.append(v)
            if len(uniq) >= 3:
                new_face(bm, uniq)


def build_base(bm):
    s = RING_STEPS
    revolve(bm, [(0, -0.03), (0.78, -0.03), (0.80, -0.012), (0.80, 0.008), (0.78, 0.02), (0, 0.02)], s)
    revolve(bm, [(0, 0.02), (0.68, 0.02), (0.68, 0.06), (0, 0.06)], s)
    revolve(bm, [(0, 0.06), (0.58, 0.06), (0.58, 0.095), (0, 0.095)], s)
    top = ring_z(BANDS) + RING_HALF - 0.005
    revolve(bm, [(0, top), (0.40, top), (0.385, 1.95), (0.345, 2.01), (0.27, 2.075), (0.17, 2.13), (0.07, 2.18), (0, 2.195)], s)
    revolve(bm, [(0, 2.185), (0.026, 2.185), (0.026, 2.225), (0.014, 2.255), (0, 2.262)], 12)


def build_rings(bm):
    for i in range(BANDS + 1):
        z = ring_z(i)
        r = rho(z)
        a_in, a_out = r - RING_IN, r + RING_OUT
        lo, hi = z - RING_HALF, z + RING_HALF
        loop = [[(a_in, lo), (a_out, lo), (a_out, hi), (a_in, hi)]]
        v = {}
        for s in range(RING_STEPS):
            ang = 2 * math.pi * s / RING_STEPS
            for c, (a, zz) in enumerate(loop[0]):
                v[(s, c)] = bm.verts.new(pol(a, ang, zz))
        for s in range(RING_STEPS):
            n = (s + 1) % RING_STEPS
            # c: 0 = inner/bottom, 1 = outer/bottom, 2 = outer/top, 3 = inner/top
            new_face(bm, [v[(s, 1)], v[(n, 1)], v[(n, 2)], v[(s, 2)]])  # outer wall
            new_face(bm, [v[(s, 2)], v[(n, 2)], v[(n, 3)], v[(s, 3)]])  # top (the shelf's other side is the glass)
            new_face(bm, [v[(s, 0)], v[(s, 3)], v[(n, 3)], v[(n, 0)]])  # inner wall (faces the axis)
            new_face(bm, [v[(s, 1)], v[(s, 0)], v[(n, 0)], v[(n, 1)]])  # bottom (faces down)


def build_ribs(bm):
    samples = 24
    z0, z1 = ring_z(0) - RING_HALF, ring_z(BANDS) + RING_HALF
    for k in range(SEGMENTS):
        ang = 2 * math.pi * k / SEGMENTS
        u = Vector((math.cos(ang), math.sin(ang), 0.0))
        t = Vector((-math.sin(ang), math.cos(ang), 0.0))
        levels = []
        for j in range(samples + 1):
            z = z0 + (z1 - z0) * j / samples
            r = rho(z)
            a_in, a_out = r - RIB_IN, r + RIB_OUT
            pts = [(a_in, -RIB_HALF), (a_out, -RIB_HALF), (a_out, RIB_HALF), (a_in, RIB_HALF)]
            levels.append([bm.verts.new(u * a + t * w + Vector((0, 0, z))) for (a, w) in pts])
        for j in range(samples):
            for c in range(4):
                n = (c + 1) % 4
                new_face(bm, [levels[j][c], levels[j][n], levels[j + 1][n], levels[j + 1][c]])
        new_face(bm, list(reversed(levels[0])))
        new_face(bm, levels[-1])


def panel_geometry(band, seg):
    """Vertices (lens frame) and faces (index lists) of one glass panel; outward normals by construction."""
    lo_ang = 2 * math.pi * seg / SEGMENTS
    hi_ang = 2 * math.pi * (seg + 1) / SEGMENTS
    s_edge = RIB_HALF + CLEAR
    z_lo = ring_z(band) + RING_HALF + CLEAR
    z_hi = ring_z(band + 1) - RING_HALF - CLEAR
    verts = []

    def add(point):
        verts.append(point)
        return len(verts) - 1

    def column_angles(radius):
        d = math.asin(s_edge / radius)
        return [lo_ang + d + (hi_ang - lo_ang - 2 * d) * j / ARC_STEPS for j in range(ARC_STEPS + 1)]

    outer = []
    for k in range(PROFILE_POINTS):
        u = k / (PROFILE_POINTS - 1)
        z = z_lo + (z_hi - z_lo) * u
        radius = rho(z) + GLASS_OUT + BULGE * 4 * u * (1 - u)
        outer.append([add(pol(radius, a, z)) for a in column_angles(radius)])
    inner = []
    for z in (z_lo, z_hi):
        radius = rho(z) - GLASS_IN
        inner.append([add(pol(radius, a, z)) for a in column_angles(radius)])
    faces = []
    for k in range(PROFILE_POINTS - 1):
        for j in range(ARC_STEPS):
            faces.append([outer[k][j], outer[k][j + 1], outer[k + 1][j + 1], outer[k + 1][j]])
    for j in range(ARC_STEPS):
        faces.append([inner[0][j], inner[1][j], inner[1][j + 1], inner[0][j + 1]])
        top = PROFILE_POINTS - 1
        faces.append([outer[top][j], outer[top][j + 1], inner[1][j + 1], inner[1][j]])
        faces.append([outer[0][j], inner[0][j], inner[0][j + 1], outer[0][j + 1]])
    lo_cap = [outer[k][0] for k in range(PROFILE_POINTS)] + [inner[1][0], inner[0][0]]
    hi_cap = [outer[k][ARC_STEPS] for k in range(PROFILE_POINTS)] + [inner[1][ARC_STEPS], inner[0][ARC_STEPS]]
    faces.append(lo_cap)
    faces.append(list(reversed(hi_cap)))
    return verts, faces


def socket_frame(band, seg, verts):
    """Pose of a panel: +Z = outward at the panel's mid azimuth, +Y = up, origin = centre of its bounding box."""
    ang = 2 * math.pi * (seg + 0.5) / SEGMENTS
    z_axis = Vector((math.cos(ang), math.sin(ang), 0.0))
    y_axis = Vector((0.0, 0.0, 1.0))
    x_axis = y_axis.cross(z_axis)
    rot = Matrix(((x_axis.x, y_axis.x, z_axis.x), (x_axis.y, y_axis.y, z_axis.y), (x_axis.z, y_axis.z, z_axis.z)))
    local = [rot.transposed() @ v for v in verts]
    lo = Vector((min(p.x for p in local), min(p.y for p in local), min(p.z for p in local)))
    hi = Vector((max(p.x for p in local), max(p.y for p in local), max(p.z for p in local)))
    origin = rot @ ((lo + hi) * 0.5)
    m = rot.to_4x4()
    m.translation = origin
    return m


def mesh_from(name, verts, faces, mat, smooth_angle=35.0):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(smooth_angle))
    return me


# ------------------------------------------------------------------------------------------------ scene

def clear(name):
    col = bpy.data.collections.get(name)
    if col is not None:
        for o in list(col.objects):
            bpy.data.objects.remove(o)
    else:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    for me in [m for m in bpy.data.meshes if m.users == 0]:
        bpy.data.meshes.remove(me)
    return col


def build_lens(col, glass, brass):
    bm = bmesh.new()
    build_base(bm)
    build_rings(bm)
    build_ribs(bm)
    bm.verts.index_update()
    verts = [v.co.copy() for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    obj = bpy.data.objects.new("Lens_Brass", mesh_from("Lens_Brass", verts, faces, brass))
    col.objects.link(obj)

    static_verts, static_faces = [], []
    panels, sockets = {}, {}
    for b in range(BANDS):
        for s in range(SEGMENTS):
            verts, faces = panel_geometry(b, s)
            if b >= CANDIDATE_BANDS:
                base = len(static_verts)
                static_verts += verts
                static_faces += [[i + base for i in f] for f in faces]
                continue
            m = socket_frame(b, s, verts)
            inv = m.inverted()
            me = mesh_from(f"Panel_b{b}_s{s}", [inv @ v for v in verts], faces, glass)
            p = bpy.data.objects.new(f"Panel_b{b}_s{s}", me)
            p.matrix_world = m
            col.objects.link(p)
            sock = bpy.data.objects.new(f"Socket_b{b}_s{s}", None)
            sock.empty_display_type = "ARROWS"
            sock.empty_display_size = 0.03
            sock.matrix_world = m
            col.objects.link(sock)
            panels[(b, s)], sockets[(b, s)] = p, sock
    static = bpy.data.objects.new("Lens_GlassStatic", mesh_from("Lens_GlassStatic", static_verts, static_faces, glass))
    col.objects.link(static)
    return obj, static, panels, sockets


def tri_count(obj):
    me = obj.data
    me.calc_loop_triangles()
    return len(me.loop_triangles)


def export(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=EXPORT, use_selection=True, object_types={"MESH", "EMPTY"}, axis_forward="-Z",
                             axis_up="Y", global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             path_mode="STRIP", add_leaf_bones=False)


# ------------------------------------------------------------------------------------------------ checks

def bvh(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    return BVHTree.FromObject(obj, dg)


def world_bvh(obj, matrix=None):
    m = matrix if matrix is not None else obj.matrix_world
    me = obj.data
    verts = [m @ v.co for v in me.vertices]
    me.calc_loop_triangles()
    tris = [tuple(t.vertices) for t in me.loop_triangles]
    return BVHTree.FromPolygons(verts, tris, epsilon=0.0), verts


def check(brass, static, panels):
    """Intersection and clearance numbers: every panel (in place) against the brass, the static glass and the other
    panels; and the three loose panels seated by pose (matrix = socket) against the lens without them."""
    brass_t, brass_v = world_bvh(brass)
    static_t, static_v = world_bvh(static)
    trees = {k: world_bvh(p) for k, p in panels.items()}
    overlaps = 0
    min_clear = 9.0
    for k, (t, verts) in trees.items():
        overlaps += len(t.overlap(brass_t)) + len(t.overlap(static_t))
        for v in verts:
            hit = brass_t.find_nearest(v)
            if hit[0] is not None:
                min_clear = min(min_clear, hit[3])
        for bv in brass_v[::7]:
            hit = t.find_nearest(bv)
            if hit[0] is not None:
                min_clear = min(min_clear, hit[3])
        for k2, (t2, v2) in trees.items():
            if k2 <= k:
                continue
            overlaps += len(t.overlap(t2))
    return overlaps, min_clear


def check_loose(brass, static, panels, loose, picks):
    """Loose panels (the same mesh) at their socket pose against the lens without the hidden fixed panel."""
    brass_t, _ = world_bvh(brass)
    static_t, _ = world_bvh(static)
    count = 0
    for copy, key in zip(loose, picks):
        t, _ = world_bvh(copy)
        count += len(t.overlap(brass_t)) + len(t.overlap(static_t))
        for k2, p in panels.items():
            if k2 != key:
                count += len(t.overlap(world_bvh(p)[0]))
    return count



# ------------------------------------------------------------------------------------------------ preview

PICKS = [(3, 7), (1, 9), (2, 11)]   # example: 3 panels 60 degrees apart (225, 285, 345 deg), bands 1..3


def hide_other_collections(hidden):
    state = {}
    for lc in bpy.context.view_layer.layer_collection.children:
        if lc.name not in (COLLECTION, PREVIEW_COLLECTION):
            state[lc.name] = lc.hide_viewport
            lc.hide_viewport = hidden
    return state


def set_camera(cam, location, target, lens=18.0):
    cam.location = location
    cam.data.lens = lens
    d = Vector(target) - Vector(location)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def render(path, cam, size=(1280, 720)):
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.filepath = path
    sc.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)


def preview(brass, static, panels, sockets, glass):
    os.makedirs(CAPTURES, exist_ok=True)
    pcol = clear(PREVIEW_COLLECTION)
    sc = bpy.context.scene
    keep_cam = sc.camera
    # floor 0.86 m below the pivot, a sun, a flat sky
    bpy.ops.mesh.primitive_circle_add(vertices=64, radius=2.2, fill_type="NGON", location=(0, 0, -0.86))
    floor = bpy.context.active_object
    floor.name = "PV_Floor"
    floor.data.materials.append(material("PV_Floor", (0.18, 0.17, 0.16), 0.0, 0.9))
    for c in list(floor.users_collection):
        c.objects.unlink(floor)
    pcol.objects.link(floor)
    sun = bpy.data.objects.new("PV_Sun", bpy.data.lights.new("PV_Sun", "SUN"))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    pcol.objects.link(sun)
    fill = bpy.data.objects.new("PV_Fill", bpy.data.lights.new("PV_Fill", "POINT"))
    fill.data.energy = 120.0
    fill.location = (-1.2, -2.0, 1.4)
    pcol.objects.link(fill)
    world = sc.world or bpy.data.worlds.new("World")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.55, 0.6, 0.7, 1.0)
    bg.inputs["Strength"].default_value = 1.0

    # picked panels: hide the fixed ones, show loose copies on a tray (lying outward-normal up, side by side)
    loose = []
    wood = material("PV_Wood", (0.14, 0.08, 0.04), 0.0, 0.7)
    tray = bpy.data.objects.new("PV_Tray", bpy.data.meshes.new("PV_Tray"))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * 0.52, v.co.y * 0.42, v.co.z * 0.03))
    bm.to_mesh(tray.data)
    bm.free()
    tray.data.materials.append(wood)
    tray.location = (-0.35, -0.80, -0.11 - 0.015)
    pcol.objects.link(tray)
    for i, key in enumerate(PICKS):
        panels[key].hide_viewport = True
        panels[key].hide_render = True
        copy = panels[key].copy()
        copy.data = panels[key].data
        copy.name = f"LensPanel_{i}"
        copy.hide_viewport = False
        copy.hide_render = False
        pcol.objects.link(copy)
        # Lying flat, outward normal up: panel +Z -> world +Z, panel +X (tangent, the long side) -> world +Y (tray depth),
        # panel +Y -> world -X; columns 0.17 m apart along X.
        loc = Vector((-0.35 + (i - 1) * 0.17, -0.80, -0.11 + 0.035))
        copy.matrix_world = Matrix(((0, -1, 0, loc.x), (1, 0, 0, loc.y), (0, 0, 1, loc.z), (0, 0, 0, 1)))
        loose.append(copy)

    cam = bpy.data.objects.new("PV_Cam", bpy.data.cameras.new("PV_Cam"))
    pcol.objects.link(cam)
    outs = []
    # 1. seated player: eye 1.2 m above the floor, 1.15 m in front of the lens axis (-Y), looking at the lens
    set_camera(cam, (0.0, -1.15, 0.34), (0.0, 0.0, 0.70), lens=17.0)
    render(CAPTURES + "/1_seated_view.png", cam)
    # 2. wider, three quarter, with the tray
    set_camera(cam, (-1.7, -2.3, 0.95), (-0.1, -0.2, 0.55), lens=24.0)
    render(CAPTURES + "/2_lens_and_tray.png", cam)
    # 3. loose panels on the tray, from above
    set_camera(cam, (-0.35, -1.25, 0.55), (-0.35, -0.80, -0.08), lens=40.0)
    render(CAPTURES + "/3_panels_on_tray.png", cam)
    # 4. close up of one gap (the loose copy is still on the tray): the ledge the glass rests on, the ribs beside it
    # 5. the same view with the copy seated by pose (the socket matrix): 3 mm all round, nothing touching
    for shot, name in ((0, "4_gap_closeup.png"), (1, "5_panel_seated_closeup.png")):
        if shot == 1:
            for i, key in enumerate(PICKS):
                loose[i].matrix_world = sockets[key].matrix_world
        m = sockets[PICKS[1]].matrix_world
        centre = m.translation
        normal = m.to_3x3() @ Vector((0, 0, 1))
        set_camera(cam, centre + normal * 0.55 + Vector((0, 0, 0.12)), centre, lens=35.0)
        render(CAPTURES + "/" + name, cam)
    sc.camera = keep_cam
    return loose


def main():
    col = clear(COLLECTION)
    glass, brass = materials()
    brass_obj, static, panels, sockets = build_lens(col, glass, brass)
    tris = tri_count(brass_obj) + tri_count(static) + sum(tri_count(p) for p in panels.values())
    print("TRIS brass", tri_count(brass_obj), "static glass", tri_count(static), "panels", len(panels), "x",
          tri_count(panels[(0, 0)]), "total", tris)
    sizes = []
    for k, p in panels.items():
        me = p.data
        xs = [v.co.x for v in me.vertices]
        ys = [v.co.y for v in me.vertices]
        sizes.append((max(xs) - min(xs), max(ys) - min(ys)))
    print("PANEL arc m", round(min(s[0] for s in sizes), 3), "..", round(max(s[0] for s in sizes), 3), "height m",
          round(min(s[1] for s in sizes), 3), "..", round(max(s[1] for s in sizes), 3))
    overlaps, min_clear = check(brass_obj, static, panels)
    print("OVERLAP panels vs lens/panels", overlaps, "min clearance m", round(min_clear, 4))
    export([brass_obj, static] + list(panels.values()) + list(sockets.values()))
    print("EXPORTED", EXPORT)
    if PREVIEW:
        state = hide_other_collections(True)
        loose = preview(brass_obj, static, panels, sockets, glass)
        print("OVERLAP loose panels seated at their sockets", check_loose(brass_obj, static, panels, loose, PICKS))
        for lc in bpy.context.view_layer.layer_collection.children:
            if lc.name in state:
                lc.hide_viewport = state[lc.name]
    return brass_obj, static, panels, sockets


main()
