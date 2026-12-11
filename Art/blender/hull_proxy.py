# usage: blender -b --factory-startup --python hull_proxy.py -- <Rowboat.fbx> <out.fbx>
# Lofted closed low-poly proxy of the below-gunwale hull (bow toward Unity +Z after export).
import bpy, bmesh, sys, math
from mathutils import Vector, Matrix
src,out=sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
h=bpy.data.objects['Hull']
vs=[h.matrix_world@v.co for v in h.data.vertices]
xmin=min(v.x for v in vs); xmax=max(v.x for v in vs)
ZTOP=-0.01   # just under the gunwale lower edge (-0.009)
def width(xs,zl,tolx,tolz):
    s=[abs(v.y) for v in vs if abs(v.x-xs)<tolx and abs(v.z-zl)<tolz]
    return max(s) if s else None
# stations (bow at +X in Blender)
xs_list=[xmin+0.03]+[xmin+0.03+(xmax-xmin-0.06)*i/8 for i in range(1,8)]+[xmax-0.03]
rings=[]
for xs in xs_list:
    win=[v for v in vs if abs(v.x-xs)<0.05]
    zmin=min(v.z for v in win)
    hgt=ZTOP-zmin
    levels=[zmin+0.04, zmin+0.40*hgt, zmin+0.75*hgt, ZTOP]
    ws=[]
    for zl in levels:
        w=None; tz=0.03
        while w is None and tz<0.4:
            w=width(xs,zl,0.05,tz); tz*=1.6
        ws.append(w if w else 0.02)
    # keep widths monotone non-decreasing upward and non-zero
    for i in range(1,len(ws)): ws[i]=max(ws[i],ws[i-1])
    ws=[max(w,0.02) for w in ws]
    ring=[(0.0,zmin)]+[(ws[i],levels[i]) for i in range(4)]+[(0.0,ZTOP)]+[(-ws[i],levels[i]) for i in (2,1,0)]
    # ring order: keel, right-bottom..right-top, top-center, left-top..left-bottom
    rings.append([(xs,y,z) for (y,z) in ring])
# fix: ring list above has keel,4 right,topcenter,3 left = 9 pts -> dedupe: right-top already at ZTOP
N=len(rings[0])
bm=bmesh.new()
V=[[bm.verts.new(Vector(p)) for p in r] for r in rings]
for s in range(len(V)-1):
    for i in range(N):
        a,b=V[s][i],V[s][(i+1)%N]; c,d=V[s+1][(i+1)%N],V[s+1][i]
        bm.faces.new((a,b,c,d))
bm.faces.new(V[0][::-1]); bm.faces.new(V[-1])
bmesh.ops.triangulate(bm,faces=bm.faces[:])
bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
mesh=bpy.data.meshes.new("Rowboat_HullProxy"); bm.to_mesh(mesh)
vol=bm.calc_volume(signed=False)
bm.free()
obj=bpy.data.objects.new("Rowboat_HullProxy",mesh); bpy.context.collection.objects.link(obj)
mat=bpy.data.materials.new("M_HullProxy"); obj.data.materials.append(mat)
# rotate so bow (+X) -> +Y (Blender forward) -> Unity +Z
obj.matrix_world=Matrix.Rotation(math.radians(90),4,'Z')
bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active=obj
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
# validation
bm2=bmesh.new(); bm2.from_mesh(obj.data)
openE=sum(1 for e in bm2.edges if not e.is_manifold)
tris=len(bm2.faces)
mins=[min(v.co[i] for v in bm2.verts) for i in range(3)]; maxs=[max(v.co[i] for v in bm2.verts) for i in range(3)]
print("PROXY tris",tris,"verts",len(bm2.verts),"nonmanifold_edges",openE,"volume_m3",round(bm2.calc_volume(signed=True),4),
  "blender-space(x=beam,y=length,z=up) min",[round(m,3) for m in mins],"max",[round(m,3) for m in maxs],
  "length",round(maxs[1]-mins[1],3),"beam",round(maxs[0]-mins[0],3),"depth",round(maxs[2]-mins[2],3))
bm2.free()
bpy.ops.export_scene.fbx(filepath=out,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1.0,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    mesh_smooth_type='FACE',path_mode='STRIP',add_leaf_bones=False)
