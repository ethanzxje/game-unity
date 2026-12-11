# usage: blender -b --factory-startup --python export_game.py -- <src.fbx> <out.fbx> <rotZdeg> <remove-regex>
# Cleans a user FBX (source untouched): drops cameras/lights and non-game objects, flattens hierarchy,
# optional Z rotation (Blender space) so the model front faces Unity +Z, applies rot/scale (keeps per-object pivots),
# exports Y-up / -Z forward, 1 unit = 1 m.
import bpy, sys, re, math
from mathutils import Matrix
src,out,rot,rx=sys.argv[sys.argv.index('--')+1:][:4]
rot=math.radians(float(rot)); rx=re.compile(rx) if rx!='-' else None
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
removed=[]
for o in list(bpy.data.objects):
    if o.type!='MESH' or (rx and rx.search(o.name)):
        removed.append(o.name); 
        if o.type=='MESH': bpy.data.objects.remove(o,do_unlink=True)
meshes=[o for o in bpy.data.objects if o.type=='MESH']
for o in meshes:
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
for o in list(bpy.data.objects):
    if o.type!='MESH': bpy.data.objects.remove(o,do_unlink=True)
R=Matrix.Rotation(rot,4,'Z')
for o in meshes:
    o.matrix_world=R@o.matrix_world
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active=meshes[0]
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
tris=0
for o in meshes:
    o.data.calc_loop_triangles(); tris+=len(o.data.loop_triangles)
bpy.ops.export_scene.fbx(filepath=out,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1.0,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    mesh_smooth_type='FACE',use_mesh_modifiers=True,path_mode='STRIP',add_leaf_bones=False)
print("EXPORTED",out,"meshes",len(meshes),"tris",tris,"removed",removed)
