"""Sea1 player-only oar art and wrist-only derivatives of the project's rigged hand assets.

Source geometry uses metres. The oar's +Y in Unity leads from the oarlock to its
grip; the blade push normal is +Z. Do not change the matching OarTuning or physics.
Run with Blender --background --factory-startup --python Art/blender/rowing_visuals.py.
"""
from math import cos, sin, tau, sqrt
from pathlib import Path
import sys
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Art/models/export"
HANDS = ROOT / "Assets/_Game/Art/Models/Quest3/Hands/Models"

# Unity Y, half-width, half-thickness, face camber. One closed, continuously
# tapered stock from rounded 34 mm grip to 155 mm thin spoon blade.
STOCK = (
    (-1.730,.010,.0030,.002), (-1.727,.029,.0045,.003),
    (-1.716,.050,.0060,.004), (-1.694,.068,.0065,.005),
    (-1.659,.075,.0072,.006), (-1.602,.0775,.0075,.006),
    (-1.535,.076,.0082,.005), (-1.468,.071,.0094,.003),
    (-1.414,.062,.0113,.0015), (-1.368,.050,.0147,.000),
    (-1.326,.035,.0172,.000), (-1.280,.024,.0180,.000),
    (-1.225,.021,.0190,.000), (-1.130,.020,.0195,.000),
    (-.920,.021,.0205,.000), (-.610,.022,.0210,.000),
    (-.270,.023,.0225,.000), (-.092,.0231,.0231,.000),
    ( .000,.0231,.0231,.000), ( .092,.0223,.0223,.000),
    ( .169,.0213,.0213,.000), ( .245,.0190,.0190,.000),
    ( .311,.0171,.0174,.000), ( .355,.0168,.0173,.000),
    ( .411,.0168,.0173,.000), ( .449,.0173,.0175,.000),
    ( .461,.0167,.0171,.000), ( .468,.0135,.0137,.000),
    ( .470,.009,.0090,.000),
)
COLLAR = (
    (-.075,.0234,.0234,0),(-.070,.0254,.0254,0),
    (-.061,.0262,.0262,0),(-.053,.0258,.0258,0),
    ( .047,.0254,.0254,0),( .055,.0258,.0258,0),
    ( .064,.0251,.0251,0),( .070,.0228,.0228,0),
)


def stock_mesh(name, rows, wrap, sides=32):
    vertices, faces = [], []
    for s, wr, th, depth_bias in rows:
        for j in range(sides):
            x, t = cos(tau * j / sides), sin(tau * j / sides)
            if not wrap and s < -1.30:
                # Convex face, rounded edges, and a shallow spoon camber instead of a flat slab.
                t = (1 if t >= 0 else -1) * sqrt(abs(t))
            z = t * th + depth_bias * (.55 + .45 * x * x)
            vertices.append((wr * x, -z, s))
    for i in range(len(rows)-1):
        for j in range(sides):
            a,b=i*sides+j, i*sides+(j+1)%sides
            faces.append((a, a+sides, b+sides, b))
    faces.append(tuple(range(sides)))
    faces.append(tuple((len(rows)-1)*sides+j for j in reversed(range(sides))))
    data=bpy.data.meshes.new(name)
    data.from_pydata(vertices,[],faces)
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(data)
    bm.free()
    obj=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(obj)
    uv=data.uv_layers.new(name="Varnish grain")
    for face in data.polygons:
        face.use_smooth=len(face.vertices)==4
        loops=tuple(face.loop_indices)
        vds=[data.loops[i].vertex_index for i in loops]
        ang=[(i%sides)/sides for i in vds]
        if face.use_smooth and max(ang)-min(ang)>.5:
            ang=[a+1 if a<.5 else a for a in ang]
        for i,vid,a in zip(loops,vds,ang):
            s=rows[vid//sides][0]
            uv.data[i].uv=(a, (s+1.73)*1.24) if face.use_smooth else (
                .38 + vertices[vid][0]*6, .31 - vertices[vid][1]*6)
    data.calc_loop_triangles()
    print(name, len(data.loop_triangles), "tris")
    return obj


def export(path, animated=False):
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=False,axis_forward="-Z",axis_up="Y",
                             global_scale=1,apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=not animated,mesh_smooth_type="FACE",add_leaf_bones=False,
                             object_types={"MESH","ARMATURE"} if animated else {"MESH"},
                             bake_anim=animated,bake_anim_use_all_actions=animated,bake_anim_use_nla_strips=False)


def hand(side):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(HANDS / f"Hand_{side}.fbx"),use_image_search=False)
    obj=next(x for x in bpy.data.objects if x.type=="MESH")
    assert obj.matrix_world.translation.length < .0001
    # A turned knit cuff closes the hand inside the original 29 mm wrist envelope.
    cut=-.019
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.000003,
                          plane_co=(0,cut,0),plane_no=(0,1,0),clear_outer=True)
    rim=[e for e in bm.edges if e.is_boundary and all(abs(v.co.y-cut)<.00002 for v in e.verts)]
    assert rim, "expected the wrist cut loop"
    vertices={v for edge in rim for v in edge.verts}
    center=Vector((min(v.co[i] for v in vertices)+max(v.co[i] for v in vertices))*.5 for i in range(3))
    deform=bm.verts.layers.deform.active
    assert deform is not None
    # The source thumb influences the base of the palm. Blend into the hand bone at the rim
    # so a press cannot pull the rounded wrist end into two lobes.
    palm=obj.vertex_groups[f"Hand.{side}"].index
    for v in bm.verts:
        blend=min(1,max(0,(v.co.y-cut+.025)/.025))
        if blend==0:
            continue
        weights=v[deform]
        for g,w in list(weights.items()):
            weights[g]=w*(1-blend)
        weights[palm]=weights.get(palm,0)+blend
    assert all(v[deform][palm]>.999 for v in vertices)
    obj.data.materials.append(bpy.data.materials.new("WristCuff"))
    previous={v:v for v in vertices}
    for depth,ratio in ((.002,1.10),(.007,1.12),(.012,1.07),(.021,1.05),(.027,.80)):
        ring={}
        for v in vertices:
            point=center+(v.co-center)*ratio
            point.y=cut+depth
            w=bm.verts.new(point)
            w[deform][palm]=1
            ring[v]=w
        for edge in rim:
            v,w=edge.verts
            face=bm.faces.new((previous[v],previous[w],ring[w],ring[v]))
            face.material_index=1
            face.smooth=True
        previous=ring
    tip=bm.verts.new((center.x,cut+.029,center.z))
    tip[deform][palm]=1
    for edge in rim:
        v,w=edge.verts
        face=bm.faces.new((previous[v],previous[w],tip))
        face.material_index=1
        face.smooth=True
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(not e.is_boundary for e in tip.link_edges)
    assert max(v.co.y for v in bm.verts)<.01002
    # The cuff seam follows the palm bone on both hands.
    uv=bm.loops.layers.uv.active
    for face in bm.faces:
        if face.material_index==1:
            for loop in face.loops:
                loop[uv].uv=(0, min(1,max(0,(loop.vert.co.y-cut)/.029)))
    bm.to_mesh(obj.data)
    bm.free()
    poses=[a.name for a in bpy.data.actions]
    assert any("Grip" in a for a in poses) and any("Open" in a for a in poses)
    obj.data.calc_loop_triangles()
    print("Wrist-only",side,len(obj.data.loop_triangles),"tris",poses)
    export(OUT / f"PlayerWrist_{side}.fbx",animated=True)


if __name__ == "__main__":
    if "--hands-only" not in sys.argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        stock_mesh("RowingOarAsh",STOCK,False)
        stock_mesh("RowingOarLeather",COLLAR,True)
        export(OUT / "RowingOars.fbx")
    for side in ("L","R"):
        hand(side)
