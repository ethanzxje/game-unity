# usage: blender -b --factory-startup --python decimate_lods.py -- <src.fbx> <out.fbx> <rotZdeg> <remove-regex> <name> <spec> <preview_dir>
# Makes game LODs from a user FBX (source untouched). Same cleanup/axes as export_game.py, then per LOD:
# drop tiny objects, join, weld, planar dissolve, collapse decimate (material borders kept) to the tri target.
# <spec>: "join:<tris>,<tris>,..;drop:<f>,<f>,..;"  -> joined LODs named <name>_L0.. ; drop = min object size as
#         a fraction of the model's bbox diagonal per LOD
#      or "each:<regex>=<tris>,<regex>=<tris>"  -> per-object decimation (lenses), names kept
import bpy, sys, re, math, os, bmesh
from mathutils import Matrix, Vector
src,out,rot,rx,name,spec,prev=sys.argv[sys.argv.index('--')+1:][:7]
rot=math.radians(float(rot)); rx=re.compile(rx) if rx!='-' else None
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
for o in list(bpy.data.objects):
    if o.type!='MESH' or (rx and rx.search(o.name)): bpy.data.objects.remove(o,do_unlink=True)
meshes=[o for o in bpy.data.objects if o.type=='MESH']
for o in meshes:
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
for o in list(bpy.data.objects):
    if o.type!='MESH': bpy.data.objects.remove(o,do_unlink=True)
R=Matrix.Rotation(rot,4,'Z')
for o in meshes: o.matrix_world=R@o.matrix_world
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active=meshes[0]
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)  # bake world transforms (joined LODs have no pivots)
def tris(o):
    o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
def dims(o):
    return max(o.dimensions)
allv=[o.matrix_world@Vector(c) for o in meshes for c in o.bound_box]
lo=Vector([min(v[i] for v in allv) for i in range(3)]); hi=Vector([max(v[i] for v in allv) for i in range(3)])
diag=(hi-lo).length
full_tris=sum(tris(o) for o in meshes)
print("FULL",name,full_tris,"diag",round(diag,2))
originals=list(meshes)
for o in originals: o.name=o.name+'_src'
results=[]
def modapply(o,mod):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.modifier_apply(modifier=mod.name)
def decimate_to(o,target):
    # planar dissolve first (removes coplanar detail for free), then collapse in steps
    bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=0.0005)
    bpy.ops.mesh.dissolve_limited(angle_limit=math.radians(4),delimit={'MATERIAL','SHARP'} if False else {'MATERIAL'})
    bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.object.mode_set(mode='OBJECT')
    for _ in range(8):
        n=tris(o)
        if n<=target: break
        m=o.modifiers.new("dec",'DECIMATE'); m.decimate_type='COLLAPSE'; m.ratio=max(0.02,min(0.97,target*0.97/n)); m.delimit={'MATERIAL'}; m.use_collapse_triangulate=True
        modapply(o,m)
    # shade: flat for sharp angles, smooth otherwise
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))
    return tris(o)
def dup_join(objs,nm):
    cps=[]
    for o in objs:
        c=o.copy(); c.data=o.data.copy(); bpy.context.collection.objects.link(c); cps.append(c)
    bpy.ops.object.select_all(action='DESELECT')
    for c in cps: c.select_set(True)
    bpy.context.view_layer.objects.active=cps[0]
    bpy.ops.object.join()
    j=bpy.context.view_layer.objects.active; j.name=nm; j.data.name=nm
    return j
if spec.startswith('join:'):
    t=spec.split(';')[0][5:].split(','); d=spec.split(';')[1][5:].split(',')
    for i,(tt,dd) in enumerate(zip(t,d)):
        keep=[o for o in originals if dims(o)>=float(dd)*diag]
        j=dup_join(keep,f"{name}_L{i}")
        n=decimate_to(j,int(tt)); results.append((j.name,n,len(keep)))
else:
    rules=[(re.compile(a.split('=')[0]),int(a.split('=')[1])) for a in spec[5:].split(',')]
    for o in originals:
        tgt=None
        for r,tv in rules:
            if r.search(o.name): tgt=tv
        c=dup_join([o],o.name+"_g")
        if tgt==0: bpy.data.objects.remove(c,do_unlink=True); continue
        n=decimate_to(c,tgt); c.name=o.name[:-4]; results.append((c.name,n,1))
lods=[bpy.data.objects[r[0]] for r in results]
bpy.ops.object.select_all(action='DESELECT')
for o in lods: o.select_set(True)
bpy.context.view_layer.objects.active=lods[0]
bpy.ops.export_scene.fbx(filepath=out,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1.0,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    mesh_smooth_type='FACE',path_mode='STRIP',add_leaf_bones=False)
for r in results: print("LOD",name,r[0],"tris",r[1],"parts_kept",r[2])
# ---- previews (Workbench, studio light, two views per LOD)
if prev!='-':
    os.makedirs(prev,exist_ok=True)
    sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sc.render.resolution_x=720; sc.render.resolution_y=540
    sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=False
    sc.display.render_aa='8'
    sc.world=bpy.data.worlds.new("w"); sc.world.color=(0.75,0.8,0.85)
    cam=bpy.data.cameras.new("c"); cam.type='ORTHO'; co=bpy.data.objects.new("c",cam); bpy.context.collection.objects.link(co); sc.camera=co
    # material display colour = a flat placeholder so silhouettes read
    for m in bpy.data.materials: m.diffuse_color=(0.62,0.55,0.45,1)
    def shoot(objs,label):
        for o in bpy.data.objects:
            if o.type=='MESH': o.hide_render=o not in objs
        vs=[o.matrix_world@Vector(c) for o in objs for c in o.bound_box]
        l=Vector([min(v[i] for v in vs) for i in range(3)]); h=Vector([max(v[i] for v in vs) for i in range(3)])
        ctr=(l+h)/2; size=max((h-l).length,0.1)
        for view,(az,el) in {'3q':(35,25),'side':(90,0)}.items():
            a=math.radians(az); e=math.radians(el)
            d=Vector((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
            co.location=ctr+d*size*2; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
            cam.ortho_scale=size*1.05
            sc.render.filepath=os.path.join(prev,f"{name}_{label}_{view}.png"); bpy.ops.render.render(write_still=True)
    shoot(originals,"full")
    if spec.startswith('join:'):
        for o in lods: shoot([o],o.name.split('_')[-1])
    else:
        shoot(lods,"LOD0")
