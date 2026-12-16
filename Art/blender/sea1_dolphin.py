"""Hand-authored layered arc dolphin for Sea1, in real-scale meters, with closed body and fin sections."""
from math import cos,sin,tau
from pathlib import Path
import bpy,bmesh

bpy.ops.wm.read_factory_settings(use_empty=True)
V,C,F=[],[],[]
def tube(rows,n,sample):
    start=len(V)
    for row in rows:
        for i in range(n):
            xyz,col=sample(row,tau*i/n)
            V.append((xyz[0],-xyz[2],xyz[1]))
            C.append(tuple(col)+(1,))
    def row(i):return start+i*n
    for i in range(len(rows)-1):
        for j in range(n):
            k=(j+1)%n
            F.append((row(i)+j,row(i)+k,row(i+1)+k,row(i+1)+j))
    F.append(tuple(row(0)+j for j in reversed(range(n))))
    F.append(tuple(row(len(rows)-1)+j for j in range(n)))

body=[
    (-1.31,.044,-.115,.038),(-1.15,.059,-.090,.058),(-.96,.080,-.075,.076),
    (-.75,.112,-.070,.099),(-.54,.162,-.029,.155),(-.31,.223,-.006,.205),
    (-.04,.259,.005,.240),(.25,.250,.004,.228),(.49,.208,.005,.205),
    (.73,.169,.042,.175),(.87,.126,.038,.130),(.94,.102,.014,.090),
    (.985,.078,-.019,.056),(1.049,.070,-.035,.048),(1.19,.055,-.039,.032),
    (1.26,.028,-.039,.021),(1.28,.013,-.037,.009)
]
def skin(v):
    x=max(0,min(1,(v+.54)*1.18))
    return tuple(a+(b-a)*x for a,b in zip((.31,.38,.405),(.088,.139,.183)))
tube(body,18,lambda r,a: ((r[1]*cos(a),r[2]+r[3]*sin(a),r[0]),skin(sin(a))))
# Falcate dorsal fin; angled backwards from the leading edge and rounded at its tip.
dorsal=((.149,.19,-.35,.055),(.246,.144,-.37,.041),(.372,.051,-.39,.028),
        (.474,-.070,-.397,.018),(.526,-.19,-.398,.010),(.54,-.284,-.397,.006))
tube(dorsal,10,lambda r,a: ((r[3]*sin(a),r[0],(r[1]+r[2]+(r[1]-r[2])*cos(a))*.5),
                          (.077,.129,.172)))
for sign in (-1,1):
    pectoral=((.153,-.061,.43,.13,.049),(.282,-.116,.40,.061,.045),(.445,-.185,.29,-.013,.031),
              (.557,-.223,.179,-.066,.021),(.638,-.220,.072,-.079,.010),(.653,-.212,-.011,-.073,.004))
    tube(pectoral,10,lambda r,a: ((sign*r[0],r[1]+r[4]*sin(a),(r[2]+r[3]+(r[2]-r[3])*cos(a))*.5),
                                skin(sin(a)*.71+.14)))
    fluke=((.014,-.113,-1.054,-1.280,.040),(.13,-.117,-1.019,-1.396,.035),
           (.285,-.126,-1.058,-1.398,.027),(.410,-.142,-1.165,-1.421,.020),
           (.522,-.151,-1.290,-1.45,.010),(.573,-.145,-1.379,-1.433,.005))
    tube(fluke,10,lambda r,a: ((sign*r[0],r[1]+r[4]*sin(a),(r[2]+r[3]+(r[2]-r[3])*cos(a))*.5),
                             skin(sin(a)*.42+.50)))
M=bpy.data.meshes.new("Sea1Dolphin")
M.from_pydata(V,[],F)
bm=bmesh.new()
bm.from_mesh(M)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
assert all(e.is_manifold for e in bm.edges)
bm.to_mesh(M); bm.free()
col=M.color_attributes.new(name="Slate flank",type="FLOAT_COLOR",domain="CORNER")
for face in M.polygons:
    face.use_smooth=len(face.vertices)==4
    for i in face.loop_indices:col.data[i].color=C[M.loops[i].vertex_index]
bpy.context.collection.objects.link(bpy.data.objects.new("Sea1Dolphin",M))
M.calc_loop_triangles()
assert len(M.loop_triangles)<1500
print("Sea1Dolphin",len(M.loop_triangles),"manifold triangles")
bpy.ops.export_scene.fbx(filepath=str(Path(__file__).resolve().parents[1]/"models/export/Sea1Dolphin.fbx"),
    axis_forward="-Z",axis_up="Y",global_scale=1,apply_scale_options="FBX_SCALE_ALL",
    bake_space_transform=True,mesh_smooth_type="FACE",object_types={"MESH"},colors_type="LINEAR")
