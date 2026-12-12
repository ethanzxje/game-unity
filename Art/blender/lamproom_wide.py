# Wide lamp room (run inside Blender, e.g. through the Blender MCP: exec(open(path).read())).
# Why: user request 2026-12-12 "mở rộng cả cái phòng đó để có thể di chuyển quanh phòng đó": the vendor lamp room
# (LampRoom_Quest3.fbx, interior diameter 3.6 m, a 1.6 m lens in the middle) has no room to walk round the lens. The player
# now stands and walks in it, so the room is widened radially: interior radius 1.80 -> 3.00 m (diameter 6 m, a walkable ring
# 2.1 m wide round the lens and its 0.85 m column). Same nodes, materials and UVs as the vendor file.
#
# How: every vertex of Room_Static / Window_Glass beyond R0 (1.40 m) moves out by DELTA (1.2 m) along its radius; heights and
# profiles stay, windows and mullions grow along the arc by 3.0 / 1.8 (a window is 1.15 m wide instead of 0.69 m, 2.0 m high).
#   - the dome (z > 3.0) is remapped radially (0.35 .. 1.89 m -> 0.35 .. 3.09 m), the finial in the middle keeps its size;
#   - the door sector (+-13 deg round -Y) moves rigidly by DELTA along -Y so the 0.72 m door still fits its opening, the
#     radial shift takes over smoothly over the next pane;
#   - the rug (LR_Cloth) and everything inside R0 (pedestal, floor rings, crank, wick) stays;
#   - the floor's up-facing polygons are planar-mapped in world XY (1 uv = 1 m) in the vendor file: the new XY is written
#     back, so the plate texture keeps its density;
#   - props and sockets on the desk move with the wall (rigidly, same radial shift at their position);
#   - Collider_Room is rebuilt for walking: floor, 32-gon wall ring (full height), gallery rail, lens + pedestal column
#     (r 0.85 m) and the desk (hull of its warped boxes).
# Lens_Glass / Lens_Frame / Prop_SpareLens_* stay as they are (the game hides them; the puzzle lens replaces them).
# Spawn_Point moves from 1.15 m to 2.3 m from the axis so the player does not start inside the lens.
#
# Frame: the vendor FBX (Blender export, default axes, root nodes carry -90 deg X in Unity); re-exported with the same
# settings. Z up in Blender here.
# Output: Art/models/export/LampRoom_Wide.fbx. Re-runs to the same result (no randomness).
import math
import os

import bmesh
import bpy
from mathutils import Vector

REPO = "/Users/ethan/develop/game-unity"
SOURCE = REPO + "/Assets/_Game/Art/Models/Quest3/LampRoom/Models/LampRoom_Quest3.fbx"
EXPORT = REPO + "/Art/models/export/LampRoom_Wide.fbx"
COLLECTION = "LampRoomWide"

DELTA = 1.2                    # how much the wall moves out, m (interior radius 1.80 -> 3.00)
R0 = 1.40                      # vertices closer to the axis than this stay (pedestal, floor rings, crank)
DOME_Z0, DOME_Z1 = 2.96, 3.04  # blend from the wall remap to the dome remap
DOME_R_IN, DOME_R_SRC, DOME_R_DST = 0.35, 1.89, 3.09
DOOR_DEG = -90.0               # the door sits on -Y
DOOR_FULL, DOOR_FADE = 13.0, 35.0
SPAWN = (0.0, -2.3, 0.0)
COLUMN_R, COLUMN_TOP = 0.85, 2.86
WALL_IN, WALL_OUT, WALL_TOP = 2.96, 3.06, 3.05
RAIL_R, RAIL_TOP = 3.32, 1.05
FLOOR_R = 3.42
SEG = 32
FLOOR_MAT_RUG = "LR_Cloth"
DESK_MAT = "LR_Wood"

K_DOME = (DOME_R_DST - DOME_R_IN) / (DOME_R_SRC - DOME_R_IN)


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def warp(x, y, z):
    """The room's radial widening: returns the new (x, y, z) of a point of the vendor room."""
    r = math.hypot(x, y)
    if r < 1e-6:
        return x, y, z
    dx, dy = x / r, y / r
    # door sector: angle from the door axis
    phi = (math.degrees(math.atan2(y, x)) - DOOR_DEG + 180.0) % 360.0 - 180.0
    a = abs(phi)
    w = 1.0 if a <= DOOR_FULL else 1.0 - smooth((a - DOOR_FULL) / (DOOR_FADE - DOOR_FULL))
    wall = (0.0, 0.0)
    if r > R0:
        mx, my = (1.0 - w) * dx + w * 0.0, (1.0 - w) * dy + w * -1.0
        n = math.hypot(mx, my)
        wall = (DELTA * mx / n, DELTA * my / n)
    r_new = r if r <= DOME_R_IN else DOME_R_IN + (r - DOME_R_IN) * K_DOME
    dome = ((r_new - r) * dx, (r_new - r) * dy)
    wz = smooth((z - DOME_Z0) / (DOME_Z1 - DOME_Z0))
    return x + (1 - wz) * wall[0] + wz * dome[0], y + (1 - wz) * wall[1] + wz * dome[1], z


def get_collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def obj(name):
    return bpy.data.objects[name]


def mat_name(me, p):
    m = me.materials[p.material_index]
    return m.name if m else ""


def step_import():
    """Fresh import of the vendor room into the collection LampRoomWide (an old one is deleted)."""
    col = get_collection()
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for o in bpy.data.objects:
        if o.name.startswith("Cube") or o.type in {"LIGHT", "CAMERA"}:
            o.hide_set(True)
    for m in list(bpy.data.materials):
        if m.name.startswith("LR_") or m.name.startswith("No Name"):
            bpy.data.materials.remove(m)  # a re-run must not leave "LR_Wood.001" names in the export
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=SOURCE)
    for o in set(bpy.data.objects) - before:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        col.objects.link(o)
    print("imported", len(col.objects), "objects")


def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def step_warp():
    """Widen Room_Static and Window_Glass, move the doors, sockets and props."""
    me = obj("Room_Static").data
    rug = set()
    other = set()
    for p in me.polygons:
        (rug if mat_name(me, p) == FLOOR_MAT_RUG else other).update(p.vertices)
    shared = rug & other
    print("rug verts", len(rug), "shared with other parts", len(shared))
    for name in ("Room_Static", "Window_Glass"):
        o = obj(name)
        keep = rug if name == "Room_Static" else set()
        for v in o.data.vertices:
            if v.index in keep:
                continue
            v.co.x, v.co.y, v.co.z = warp(v.co.x, v.co.y, v.co.z)
        o.data.update()
    # Rigid parts: translate by the shift at their origin.
    for name in ("Door_Pivot", "MusicBox_Socket", "Prop_Logbook", "Prop_Matchbox", "Prop_OilCan"):
        o = obj(name)
        w = o.matrix_world.translation
        nx, ny, nz = warp(w.x, w.y, w.z)
        m = o.matrix_world.copy()
        m.translation = Vector((nx, ny, nz))
        o.matrix_world = m
    sp = obj("Spawn_Point")
    sp.location = SPAWN
    bpy.context.view_layer.update()


def step_uv():
    """Floor polygons that face up are planar-mapped in world XY in the vendor file: keep that for the new XY."""
    o = obj("Room_Static")
    me = o.data
    uv = me.uv_layers.active.data
    n = 0
    for p in me.polygons:
        if p.normal.z < 0.9 or max(me.vertices[v].co.z for v in p.vertices) > 0.1:
            continue
        if mat_name(me, p) == FLOOR_MAT_RUG:
            continue
        for l in p.loop_indices:
            c = me.vertices[me.loops[l].vertex_index].co
            uv[l].uv = (c.x, c.y)
        n += 1
    print("floor uv rewritten", n)


def step_normals():
    """The widened walls and the flatter dome have new normals: recompute them from the sharp edges of the vendor mesh."""
    for name in ("Room_Static", "Window_Glass"):
        o = obj(name)
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
        o.data.update()
        print(name, "custom normals:", o.data.has_custom_normals)


def ring_faces(bm, r, z0, z1, inward, seg=SEG):
    """A closed cylinder wall (no caps) between z0 and z1; faces point to the axis when inward."""
    lo = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z0)) for i in range(seg)]
    hi = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z1)) for i in range(seg)]
    for i in range(seg):
        j = (i + 1) % seg
        q = [lo[i], lo[j], hi[j], hi[i]]
        bm.faces.new(q[::-1] if inward else q)
    return lo, hi


def disc(bm, r, z, up=True, seg=SEG):
    vs = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)]
    bm.faces.new(vs if up else vs[::-1])


def step_collider():
    """Collider_Room for walking: floor, wall ring, gallery rail, lens column and the desk hull."""
    o = obj("Collider_Room")
    bm = bmesh.new()
    disc(bm, FLOOR_R, 0.0, up=True)
    # wall ring: inner face toward the axis, outer face outward, top cap as a ring between them
    lo_i, hi_i = ring_faces(bm, WALL_IN, 0.0, WALL_TOP, inward=True)
    lo_o, hi_o = ring_faces(bm, WALL_OUT, 0.0, WALL_TOP, inward=False)
    for i in range(SEG):
        j = (i + 1) % SEG
        bm.faces.new([hi_i[i], hi_i[j], hi_o[j], hi_o[i]][::-1])
    # gallery rail
    lo_a, hi_a = ring_faces(bm, RAIL_R - 0.03, 0.0, RAIL_TOP, inward=True)
    lo_b, hi_b = ring_faces(bm, RAIL_R + 0.03, 0.0, RAIL_TOP, inward=False)
    for i in range(SEG):
        j = (i + 1) % SEG
        bm.faces.new([hi_a[i], hi_a[j], hi_b[j], hi_b[i]][::-1])
    # lens + pedestal column
    clo, chi = ring_faces(bm, COLUMN_R, 0.0, COLUMN_TOP, inward=False)
    bm.faces.new(chi)
    # desk: hull of the warped wooden boxes of Room_Static
    me = obj("Room_Static").data
    pts = set()
    for p in me.polygons:
        if mat_name(me, p) == DESK_MAT:
            pts.update(p.vertices)
    desk = [bm.verts.new(me.vertices[i].co) for i in sorted(pts)]
    geom = bmesh.ops.convex_hull(bm, input=desk)
    dead = {g for g in geom["geom_interior"] + geom["geom_unused"] if isinstance(g, bmesh.types.BMVert)}
    bmesh.ops.delete(bm, geom=list(dead), context="VERTS")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    bm.to_mesh(o.data)
    bm.free()
    o.data.update()
    print("collider tris", tris(o), "desk verts", len(pts))


def step_export():
    root = obj("LampRoom_Root")
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root] + list(root.children_recursive):
        o.hide_set(False)
        o.select_set(True)
    os.makedirs(os.path.dirname(EXPORT), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=EXPORT, use_selection=True, object_types={"MESH", "EMPTY"}, axis_forward="-Z",
                             axis_up="Y", global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=False,
                             mesh_smooth_type="OFF", use_mesh_modifiers=True, path_mode="STRIP", add_leaf_bones=False)
    total = sum(tris(o) for o in root.children_recursive if o.type == "MESH")
    print("EXPORTED", EXPORT, "tris", total)


def report():
    root = obj("LampRoom_Root")
    out = {}
    for o in root.children_recursive:
        if o.type == "MESH":
            out[o.name] = tris(o)
    print(out, "TOTAL", sum(out.values()), "without lens parts",
          sum(v for k, v in out.items() if not k.startswith(("Lens_", "Prop_SpareLens", "Collider"))))


PREVIEW = True
CAPTURES = REPO + "/docs/captures/lamproom-wide"
PREVIEW_COLLECTION = "LampRoomWide_preview"
PUZZLE_LENS = REPO + "/Art/models/export/PuzzleLens.fbx"
LENS_PIVOT_Z = 0.86
# (file, camera position, target, focal length mm, section = hide everything above 1.25 m)
SHOTS = [
    ("1-inside-wall-to-lens.png", (2.45, 1.55, 1.6), (0.0, 0.0, 1.45), 18, False),
    ("2-inside-from-spawn.png", (0.0, -2.35, 1.6), (0.0, 0.5, 1.5), 16, False),
    ("3-inside-desk-and-door.png", (-2.2, 1.6, 1.6), (1.5, -2.2, 1.0), 18, False),
    ("4-top-walkable-ring.png", (0.0, 0.0, 9.0), (0.0, 0.0, 0.0), 24, True),
]


def step_preview():
    """Workbench renders with the puzzle lens (not part of the export) into docs/captures/lamproom-wide."""
    scn = bpy.context.scene
    pc = bpy.data.collections.get(PREVIEW_COLLECTION) or bpy.data.collections.new(PREVIEW_COLLECTION)
    if pc.name not in scn.collection.children:
        scn.collection.children.link(pc)
    for o in list(pc.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    if os.path.exists(PUZZLE_LENS):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=PUZZLE_LENS)
        for o in set(bpy.data.objects) - before:
            for c in list(o.users_collection):
                c.objects.unlink(o)
            pc.objects.link(o)
            if o.parent is None:
                o.location.z += LENS_PIVOT_Z
    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    pc.objects.link(cam)
    cam.data.clip_start = 0.05
    room = obj("Room_Static")
    section = room.copy()
    section.data = room.data.copy()
    section.name = "PreviewSection"
    pc.objects.link(section)
    bm = bmesh.new()
    bm.from_mesh(section.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z > 1.25], context="FACES")
    bm.to_mesh(section.data)
    bm.free()
    hidden = ("Lens_Glass", "Lens_Frame", "Prop_SpareLens_L", "Prop_SpareLens_M", "Prop_SpareLens_S", "Collider_Room")
    for n in hidden:
        obj(n).hide_render = True  # the game hides the vendor lens; the collider is not drawn
    old = (scn.camera, scn.render.engine, scn.render.resolution_x, scn.render.resolution_y, scn.render.filepath)
    scn.render.engine = "BLENDER_WORKBENCH"
    scn.render.resolution_x, scn.render.resolution_y = 1280, 720
    sh = scn.display.shading
    sh.light, sh.color_type = "STUDIO", "TEXTURE"
    scn.camera = cam
    os.makedirs(CAPTURES, exist_ok=True)
    for name, pos, target, lens, sect in SHOTS:
        room.hide_render = sect
        section.hide_render = not sect
        obj("Window_Glass").hide_render = True  # Workbench draws the glass as an opaque white wall
        cam.location = pos
        cam.data.lens = lens
        d = Vector(target) - Vector(pos)
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        scn.render.filepath = CAPTURES + "/" + name
        bpy.ops.render.render(write_still=True)
    room.hide_render = False
    for n in hidden + ("Window_Glass",):
        obj(n).hide_render = False
    scn.camera, scn.render.engine, scn.render.resolution_x, scn.render.resolution_y, scn.render.filepath = old
    for o in list(pc.objects):
        bpy.data.objects.remove(o, do_unlink=True)


def run_all():
    step_import()
    step_warp()
    step_uv()
    step_normals()
    step_collider()
    report()
    step_export()
    if PREVIEW:
        step_preview()


if not globals().get("NO_AUTORUN"):
    run_all()
