"""Original Sea1 coastal gull, closed bodies and wings in metre scale, Unity +Z forward."""
from math import cos, sin, tau
from pathlib import Path
import bpy
import bmesh

OUT = Path(__file__).resolve().parents[1] / "models/export/Sea1Gull.fbx"
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, colors, faces = [], [], []

WHITE = (.79, .80, .78)
GREY = (.39, .43, .45)
TIP = (.025, .033, .042)
BILL = (.39, .31, .12)

def tube(rows, sides, around):
    start = len(vertices)
    for i, row in enumerate(rows):
        for j in range(sides):
            pos, color = around(row, j * tau / sides)
            vertices.append((pos[0], -pos[2], pos[1]))
            colors.append(tuple(color) + (1.,))
    for r in range(len(rows)-1):
        for j in range(sides):
            a = start + r*sides
            k = (j+1) % sides
            faces.append((a+j, a+k, a+sides+k, a+sides+j))
    faces.append(tuple(start+i for i in reversed(range(sides))))
    a = start + (len(rows)-1)*sides
    faces.append(tuple(a+i for i in range(sides)))

# Neck and head not round balls: gull tucks its neck forward when flying.
body = (
    (-.38,.005,-.006,.008),(-.24,.040,.005,.030),(-.14,.067,.005,.056),
    (-.043,.086,.014,.076),(.049,.074,.039,.067),(.135,.043,.061,.049),
    (.198,.047,.065,.045),(.236,.037,.059,.034),(.265,.018,.046,.020),
    (.310,.009,.037,.008),(.327,.003,.036,.003),
)
tube(body,12,lambda r,a: ((r[1]*cos(a),r[2]+r[3]*sin(a),r[0]),
    BILL if r[0]>.268 else (.59,.63,.65) if r[0]<-.095 and sin(a)>.46 else WHITE))

# Slightly swept gliding airfoils with dark outer primary feathers, no invisible planes.
wing = (
    (.058,.024,.115,-.137,.026),(.128,.029,.153,-.106,.026),
    (.242,.038,.172,-.064,.021),(.373,.042,.169,-.040,.018),
    (.492,.038,.131,-.051,.014),(.590,.027,.070,-.089,.010),
    (.676,.015,.022,-.130,.007),(.732,.006,-.041,-.142,.005),
    (.755,.003,-.084,-.106,.003),
)
for sign in (-1,1):
    def wing_span(r,a):
        x, y, front, back, rise = r
        if x>.618:
            white_tip = x>.729 and sin(a)<-.30
            c = (.64,.68,.70) if white_tip else TIP
        else:
            c = GREY if sin(a)>.22 else (.67,.71,.72)
            if x>.47 and cos(a)<-.4:
                c = (.235,.264,.29) if sin(a)>.0 else (.45,.48,.51)
        z=(front+back+(front-back)*cos(a))*.5
        return ((sign*x,y+rise*sin(a),z),c)
    tube(wing,10,wing_span)

# Wedge tail: mostly white, wider aft, and a rounded feather edge.
tail = ((-.18,.028,.027,.012),(-.28,.079,.019,.011),(-.352,.098,.014,.009),
        (-.385,.077,.005,.004))
tube(tail,10,lambda r,a: ((r[1]*cos(a),r[2]+r[3]*sin(a),r[0]),
    (.67,.71,.73) if sin(a)>.24 else WHITE))

mesh=bpy.data.meshes.new("Sea1Gull")
mesh.from_pydata(vertices,[],faces)
bm=bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
assert all(e.is_manifold for e in bm.edges)
bm.to_mesh(mesh)
bm.free()
pigment=mesh.color_attributes.new(name="Plumage",type='FLOAT_COLOR',domain='CORNER')
for face in mesh.polygons:
    face.use_smooth=len(face.vertices)==4
    for index in face.loop_indices:
        pigment.data[index].color=colors[mesh.loops[index].vertex_index]
bird=bpy.data.objects.new("Sea1Gull",mesh)
bpy.context.collection.objects.link(bird)
mesh.calc_loop_triangles()
assert len(mesh.loop_triangles) <= 725
print("Sea1Gull",len(mesh.loop_triangles),"manifold triangles, 1.51 m span")
bpy.ops.export_scene.fbx(filepath=str(OUT),axis_forward="-Z",axis_up="Y",
    global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
    mesh_smooth_type="FACE",object_types={"MESH"},colors_type="LINEAR")
