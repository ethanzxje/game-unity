import bpy, sys, bmesh
from mathutils import Vector
path=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)
print("=== ",path)
print("unit scale", bpy.context.scene.unit_settings.scale_length)
tot=0; mn=Vector((1e9,)*3); mx=Vector((-1e9,)*3)
for o in bpy.data.objects:
    print("OBJ",o.name,o.type,"parent",o.parent.name if o.parent else None,"loc",tuple(round(v,3) for v in o.location),"rot",tuple(round(v,3) for v in o.rotation_euler),"scale",tuple(round(v,3) for v in o.scale))
    if o.type=='MESH':
        m=o.data; m.calc_loop_triangles(); t=len(m.loop_triangles); tot+=t
        ws=[o.matrix_world@Vector(c) for c in o.bound_box]
        lo=Vector((min(w[i] for w in ws) for i in range(3))); hi=Vector((max(w[i] for w in ws) for i in range(3)))
        mn=Vector(min(a,b) for a,b in zip(mn,lo)); mx=Vector(max(a,b) for a,b in zip(mx,hi))
        bm=bmesh.new(); bm.from_mesh(m)
        nm=sum(1 for e in bm.edges if not e.is_manifold); op=sum(1 for e in bm.edges if e.is_boundary)
        print("  verts",len(m.vertices),"tris",t,"uv",[u.name for u in m.uv_layers],"mats",[s.material.name if s.material else None for s in o.material_slots],"nonmanifold",nm,"boundary",op)
        print("  bbox world",tuple(round(v,3) for v in lo),tuple(round(v,3) for v in hi),"size",tuple(round(h-l,3) for h,l in zip(hi,lo)))
        bm.free()
print("TOTAL tris",tot,"bbox min",tuple(round(v,3) for v in mn),"max",tuple(round(v,3) for v in mx),"size",tuple(round(b-a,3) for a,b in zip(mn,mx)))
