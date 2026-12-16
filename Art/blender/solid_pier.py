"""Closed beveled pier timber, with the old dock frames, deck heights and fixtures retained."""
from math import cos, sin, pi
from pathlib import Path
from random import Random
from mathutils import Vector
import ast
import bmesh
import bpy

EXPORT = Path(__file__).resolve().parents[1] / "models/export"
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
AXES = (X, Y, Z)


def beam(dst, uv, rng, centre, dims, long_axis, bevel=.007, axes=AXES):
    """An actual manifold rectangular timber: 8 shared corners, outward winding, cap/end grain, edge chamfer."""
    src = bmesh.new()
    bmesh.ops.create_cube(src, size=2)
    for v in src.verts:
        for a in range(3):
            v.co[a] *= dims[a] * .5
    if bevel:
        bmesh.ops.bevel(src, geom=list(src.edges), offset=min(bevel, min(dims) * .18),
                       segments=1, affect="EDGES", profile=.54)
    src.normal_update()
    assert all(e.is_manifold for e in src.edges)
    slot = rng.randrange(6)
    along_offset = rng.random()
    across = [i for i in range(3) if i != long_axis]
    placed = {v: dst.verts.new(centre + sum((axes[a] * v.co[a] for a in range(3)), Vector())) for v in src.verts}
    for f in src.faces:
        q = dst.faces.new(tuple(placed[v] for v in f.verts))
        drop = max(range(3), key=lambda i: abs(f.normal[i]))
        for loop, orig in zip(q.loops, f.verts):
            p = orig.co
            if drop == long_axis:
                u = .5 + p[across[0]] / dims[across[0]]
                v = (p[across[1]] / dims[across[1]]) * .17
            else:
                axis = next(a for a in across if a != drop)
                u = .5 + p[axis] / dims[axis]
                v = p[long_axis] / (6.0 * max(dims[a] for a in across))
            loop[uv].uv = ((slot + .035 + .93 * u) / 6, along_offset + v)
    src.free()


def bar(mesh, uv, rng, a, b, width, thick, bevel):
    a, b = Vector(a), Vector(b)
    axis = (b - a).normalized()
    across = axis.cross(Z)
    if across.length < .03:
        across = axis.cross(Y)
    across.normalize()
    beam(mesh, uv, rng, (a + b) * .5, ((b-a).length, width, thick), 0,
         bevel=bevel, axes=(axis, across, axis.cross(across)))


def piles(bm, uv, rng, length, rows, bell, high):
    for row, d in enumerate(rows):
        for sign in (-1, 1):
            x, y = sign * 1.06, -d
            top = 2.75 if bell and row == 0 and sign < 0 else (1.19 if row < 2 else .43)
            bottom = -2.19
            n = 12 if high else 8
            br, tr = [], []
            for j in range(n):
                a = j * (2*pi/n)
                dx, dy = cos(a), sin(a)
                br.append(bm.verts.new((x + dx*.124, y + dy*.124, bottom)))
                tr.append(bm.verts.new((x + dx*.109 + .018, y + dy*.109, top + .017*sin(a*3))))
            for j in range(n):
                k = (j + 1) % n
                f = bm.faces.new((br[j],br[k],tr[k],tr[j]))
                for loop,u,v in zip(f.loops,(j/n,k/n,k/n,j/n),(0,0,top-bottom,top-bottom)):
                    loop[uv].uv = (.53 + .12*u, .12 + v*.37)
            for vs in (list(reversed(br)), tr):
                f = bm.faces.new(vs)
                for j, loop in enumerate(f.loops):
                    a = j * (2 * pi / n)
                    loop[uv].uv = (.55+.07*cos(a), .61+.09*sin(a))
        beam(bm, uv, rng, Vector((0, -d, .328)), (2.27, .16, .18), 0, .014 if high else .003)


def finish(mesh, name, matslot):
    mesh.normal_update()
    bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))
    bmesh.ops.triangulate(mesh, faces=list(mesh.faces))
    assert all(e.is_manifold for e in mesh.edges), f"{name} has a missing side/end cap"
    data = bpy.data.meshes.new(name)
    mesh.to_mesh(data)
    mesh.free()
    data.materials.append(matslot)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    data.calc_loop_triangles()
    print(name, len(data.loop_triangles), "tris")
    return obj


def pier(label, length, row_positions, bell):
    source = Path(__file__).parent / "sea1_props.py"
    tree = ast.parse(source.read_text())
    # Reuse the existing bell silhouette; do not run its exporter or edit its authoring file.
    tree.body = [n for n in tree.body if not (isinstance(n, ast.Expr) and isinstance(n.value, ast.Call)
                 and isinstance(n.value.func, ast.Name) and n.value.func.id == "main")]
    ns = {"__file__": str(source)}
    if bell:
        exec(compile(tree, str(source), "exec"), ns)
    asset_name = "Jetty" if bell else "JettyHome"
    for level in (0, 1):
        high = level == 0
        rng = Random(82 + int(bell))
        me = bmesh.new()
        uv = me.loops.layers.uv.new("UVMap")
        thick = .092
        count = round(length/.255)
        pitch = length/count
        # Thickness and end caps remain in the distant LOD too. Deliberate drainage seams, without broken slat holes.
        for i in range(count):
            z = .56 - thick*.5 + rng.uniform(-.0017,.0017)
            x = rng.uniform(-.019,.019)
            y = -(i+.5)*pitch
            beam(me, uv, rng, Vector((x,y,z)), (2.04+rng.uniform(-.029,.034), pitch-.011, thick),
                 0, .009 if high else 0)
        for x in (-.692,.692):
            beam(me, uv, rng, Vector((x,-length*.5,.40)), (.158,length-.02,.16), 1, .012 if high else .002)
        for sign in (-1,1):
            beam(me,uv,rng,Vector((sign*1.025,-length*.5,.445)),(.10,length+.035,.195),1,.013 if high else .003)
        beam(me,uv,rng,Vector((0,-.035,.457)),(2.13,.115,.197),0,.012 if high else .003)
        piles(me, uv, rng, length, row_positions, bell, high)
        # Existing ladder and bell locations are part of the route setup. Do not change their clearance.
        for x in (.23,.67):
            beam(me,uv,rng,Vector((x,.070,.245)),(.102,.115,2.45),2,.011 if high else .003)
        for k in range(5):
            beam(me,uv,rng,Vector((.45,.081,.27-.30*k)),(.477,.082,.077),0,.008 if high else .002)
        if bell:
            bar(me,uv,rng,(-1.07,-.15,2.63),(-.39,-.15,2.63),.132,.138,.014)
            bar(me,uv,rng,(-1.06,-.15,2.25),(-.60,-.15,2.58),.09,.091,.01)
        mat = bpy.data.materials.get("LH_Wood") or bpy.data.materials.new("LH_Wood")
        mesh_obj = finish(me, f"{asset_name}_LOD{level}", mat)
        mesh_obj.select_set(True)
        bpy.context.view_layer.objects.active = mesh_obj
        if bell:
            col = bpy.context.collection
            obj = ns["build_bell"](col, level, asset_name)
            obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / f"{label}.fbx"),use_selection=True,object_types={"MESH"},
                             axis_forward="-Z",axis_up="Y",global_scale=1,apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True,mesh_smooth_type="FACE",add_leaf_bones=False)


if __name__ == "__main__":
    for label, length, rows, bell in (("JettySolidTimber",10,(.15,2.6,5.05,7.5,9.85),True),
                                      ("HomeJettySolidTimber",6,(.15,2.95,5.85),False)):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        pier(label,length,rows,bell)
