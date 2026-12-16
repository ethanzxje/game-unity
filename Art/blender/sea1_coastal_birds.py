"""Three original Sea1 coastal silhouettes. Artist coordinates: x right, y up, z forward in Unity."""
from math import cos, sin, tau
from pathlib import Path
import bpy
import bmesh

base = Path(__file__).resolve().parents[1] / "models/export"
bpy.ops.wm.read_factory_settings(use_empty=True)

WHITE=(.77,.80,.78); BLACK=(.034,.041,.049); GREY=(.43,.48,.52)
CORAL=(.54,.15,.082); CREAM=(.68,.61,.42); DUSK=(.086,.106,.119)

class Build:
    def __init__(self):
        self.points=[]; self.colors=[]; self.faces=[]
    def tube(self, rows, count, emit):
        o=len(self.points)
        for row in rows:
            for j in range(count):
                p,c=emit(row,j*tau/count)
                self.points.append((p[0],-p[2],p[1]))
                self.colors.append(c+(1.,))
        for i in range(len(rows)-1):
            for j in range(count):
                a=o+i*count; k=(j+1)%count
                self.faces.append((a+j,a+k,a+count+k,a+count+j))
        self.faces.append(tuple(o+j for j in reversed(range(count))))
        o+=(len(rows)-1)*count
        self.faces.append(tuple(o+j for j in range(count)))
    def body(self, rows, tint, sides=10):
        self.tube(rows,sides,lambda r,a: ((r[1]*cos(a),r[2]+r[3]*sin(a),r[0]),tint(r,a)))
    def wing(self, rows, tint, sides=8):
        for d in [-1,1]:
            self.tube(rows,sides,lambda r,a: ((d*r[0],r[1]+r[4]*sin(a),(r[2]+r[3]+(r[2]-r[3])*cos(a))*.5),tint(r,a)))
    def write(self, name, limit):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.points,[],self.faces)
        bm=bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        assert all(e.is_manifold for e in bm.edges),name
        bm.to_mesh(me);bm.free()
        layer=me.color_attributes.new(name="Plumage",type='FLOAT_COLOR',domain='CORNER')
        for f in me.polygons:
            f.use_smooth=len(f.vertices)==4
            for i in f.loop_indices: layer.data[i].color=self.colors[me.loops[i].vertex_index]
        ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
        for thing in bpy.context.selected_objects: thing.select_set(False)
        ob.select_set(True)
        me.calc_loop_triangles(); assert len(me.loop_triangles)<=limit
        print(f"{name}: {len(me.loop_triangles)} triangles, closed volumes")
        bpy.ops.export_scene.fbx(filepath=str(base/(name+".fbx")),axis_forward="-Z",axis_up="Y",
            global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
            mesh_smooth_type="FACE",object_types={"MESH"},colors_type="LINEAR",use_selection=True)
        bpy.data.objects.remove(ob,do_unlink=True)

b=Build()
b.body([(-.26,.018,.014,.012),(-.16,.046,.023,.035),(-.062,.070,.025,.049),
        (.063,.051,.035,.040),(.142,.035,.051,.035),(.179,.024,.042,.025),
        (.222,.009,.040,.008),(.286,.001,.033,.002)],
       lambda r,a: CORAL if r[0]>.19 else BLACK if r[0]>.074 and sin(a)>.04 else WHITE)
b.wing([(.045,.028,.091,-.091,.022),(.130,.032,.115,-.067,.014),
        (.264,.034,.177,-.010,.012),(.386,.031,.147,-.053,.010),
        (.503,.040,.047,-.103,.006),(.566,.043,-.097,-.106,.002)],
       lambda r,a: (.12,.18,.23) if r[0]>.470 and cos(a)>.0 else (.57,.66,.70) if sin(a)>.12 else WHITE)
for d in [-1,1]:
    b.tube([(-.16,.020,.018,.010),(-.27,.049,.014,.007),(-.36,.074,.010,.003),(-.447,.100,.011,.002)],7,
           lambda r,a: ((d*(r[1]+(.013 if r[0]>-.38 else .004)*cos(a)),r[2]+r[3]*sin(a),r[0]),WHITE))
b.write("Sea1Tern",640)

b=Build()
b.body([(-.56,.022,.002,.009),(-.44,.045,.013,.016),(-.31,.069,.027,.051),
        (-.172,.112,.034,.092),(-.063,.113,.051,.100),(.062,.084,.062,.086),
        (.16,.049,.083,.054),(.269,.036,.091,.037),(.37,.034,.113,.046),
        (.448,.029,.128,.033),(.507,.024,.113,.016),(.603,.009,.101,.008),(.632,.004,.089,.004)],
       lambda r,a: CREAM if r[0]>.505 or r[0]>.393 and sin(a)<-.30 else DUSK if sin(a)>.07 else BLACK)
b.wing([(.070,.054,.173,-.183,.039),(.199,.058,.191,-.185,.027),
        (.374,.057,.202,-.151,.021),(.548,.062,.174,-.169,.014),
        (.707,.069,.141,-.132,.012),(.825,.075,.071,-.107,.008),
        (.876,.086,-.027,-.092,.003)],
       lambda r,a: (.13,.165,.18) if r[0]<.56 and sin(a)>.03 else BLACK)
b.body([(-.34,.049,.025,.013),(-.47,.064,.019,.015),(-.56,.074,.014,.006),(-.601,.062,.016,.003)],
       lambda r,a: BLACK,8)
b.write("Sea1Cormorant",675)

b=Build()
b.body([(-.342,.028,.163,.017),(-.221,.053,.188,.036),(-.143,.082,.219,.071),
        (-.049,.086,.221,.084),(.048,.070,.243,.078),(.088,.047,.298,.066),
        (.133,.047,.353,.053),(.182,.036,.357,.041),(.217,.026,.341,.029),
        (.257,.012,.329,.012),(.318,.003,.318,.004)],
       lambda r,a: (.62,.46,.18) if r[0]>.223 else WHITE)
b.wing([(.058,.244,.091,-.28,.044),(.079,.218,.047,-.373,.044),
        (.104,.212,-.045,-.338,.016),(.114,.220,-.106,-.212,.007)],
       lambda r,a: GREY if cos(a)>-.45 else BLACK)
b.body([(-.24,.034,.183,.014),(-.33,.057,.170,.012),(-.424,.063,.165,.006)],
       lambda r,a: GREY if sin(a)>.14 else WHITE,8)
# Webbed toes end at physical y=0; flight and perched references share the actual body y≈.22m.
for d in [-1,1]:
    b.tube([(.197,-.025,.010),(.130,-.056,.009),(.060,-.058,.008),(.017,-.041,.011)],7,
           lambda r,a: ((d*.053+r[2]*cos(a),r[0],r[1]+r[2]*sin(a)),CORAL))
    b.tube([(-.068,.009,.013),(-.017,.016,.026),(.032,.013,.023),(.060,.011,.017)],7,
           lambda r,a: ((d*.053+r[2]*cos(a),r[1]+r[1]*sin(a),r[0]),CORAL))
b.write("Sea1GullPerched",710)
