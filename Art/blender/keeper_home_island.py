"""The keeper's real home island and visitor steps. Origin: Unity HomeJettyRoot at still water."""
from math import cos, pi, sin
from pathlib import Path
from random import Random
import sys
import bpy
import bmesh
from mathutils import Vector, noise

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
from sea1_headlands import add_rock
from solid_pier import beam, bar, finish, Z

EXPORT = Path(__file__).resolve().parents[1] / "models/export"

# As seen from the start, the drowned foot leads to a low central terrace, then a
# main ridge behind the roof and a shorter weather-cut companion ridge on the left.
RIDGES = (
    (-6.4,-19.5,-1.42,9.8,11.0,13.5,-.38,7),
    (-10.6,-13.3,-1.34,7.1,8.9,8.9,-.17,15),
    (5.8,-15.9,-1.3,8.2,9.3,14.1,.27,27),
    (10.5,-12.3,-1.26,6.1,5.9,6.9,.32,31),
    (-2.2,-22.1,-1.4,6.0,8.8,15.8,-.19,38),
    (-11.0,-8.4,-.92,5.7,6.9,5.45,-.62,54),
    (-13.7,-5.5,-.97,3.5,5.5,3.32,-.40,55),
    (7.6,-6.7,-.90,4.8,4.8,4.0,.19,67),
    (11.9,-3.7,-.80,3.2,3.8,2.85,-.41,72),
    (-15.3,-8.7,-1.03,3.3,5.8,2.93,-.72,83),
    (-18.5,-8.4,-.8,2.3,2.7,1.47,-.52,92),
    (14.7,-7.8,-.88,3.3,3.8,2.8,-.32,93),
    (16.8,-8.5,-.88,2.4,2.7,1.96,-.32,94),
    (-6.6,-4.2,-.8,3.3,3.4,1.95,.20,117),
    (5.7,-3.8,-.78,3.2,3.1,1.90,.27,119),
)

def organic_base(vs,faces,spokes):
    """Continuous island foot, formed as one weathered shoreline loop with a notch for the quay."""
    first = len(vs)
    rings = ((-1.7,1.01),(-.37,1.035),(.05,1.0),(.18,.975),(.36,.945),(.72,.92),(1.11,.86))
    for j,(h,scale) in enumerate(rings):
        for k in range(spokes):
            a = k*2*pi/spokes
            n = noise.noise_vector(Vector((cos(a)*3.8, sin(a)*3.8, .18*j)))
            out = scale*(1.0+.085*cos(5*a)+.042*sin(11*a)+.095*n.x)
            x = 19.5*cos(a)*out
            y = -16.0 + sin(a)*out*16.7
            # A deep quayside cut leaves the existing navigable channel and the new stairs clear.
            if y > -3.4:
                y -= 3.05*max(0,1-abs(x)*.128)
            zz = h + .20*n.y + .22*cos(3*a)*(j/len(rings))
            vs.append((x,y,zz))
    for j in range(len(rings)-1):
        for i in range(spokes):
            ni=(i+1)%spokes
            faces.append((first+j*spokes+i,first+j*spokes+ni,first+(j+1)*spokes+ni,first+(j+1)*spokes+i))
    faces.append(tuple(reversed(range(first, first+spokes))))
    faces.append(tuple(range(first+(len(rings)-1)*spokes, first+len(rings)*spokes)))


def terrace(vs,faces,spokes):
    # A separate scored scarp within the island body. Its terrace top is full-area beneath the house,
    # not an isolated object placed beside the house. The raised porch keeps its timber feet.
    first=len(vs)
    for h,scale in ((-.95,1.05),(.08,1.03),(.27,1.00),(.50,.95),(.80,.95),(1.09,.89)):
        for i in range(spokes):
            a=2*pi*i/spokes
            f=scale*(1+.045*sin(a*7)+.06*cos(a*3))
            xs=-1.6+cos(a)*6.1*f
            ys=-8.3+sin(a)*6.4*f
            if ys > -2.30:
                ys = -2.30 + .16*sin(3*a)
            vs.append((xs,ys,h+.042*sin(a*6)))
    for j in range(5):
        for i in range(spokes):
            ii=(i+1)%spokes
            faces.append((first+j*spokes+i,first+j*spokes+ii,first+(j+1)*spokes+ii,first+(j+1)*spokes+i))
    faces.append(tuple(reversed(range(first,first+spokes))))
    faces.append(tuple(range(first+5*spokes,first+6*spokes)))


def export(name):
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / f"{name}.fbx"),use_selection=True,object_types={"MESH"},
                             axis_forward="-Z",axis_up="Y",global_scale=1,apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True,mesh_smooth_type="FACE",add_leaf_bones=False)


def island():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat=bpy.data.materials.new("SeaSlate")
    for lv,(sp,ly) in enumerate(((48,28),(24,15),(14,8))):
        vs,fs=[],[]
        organic_base(vs,fs,sp*2)
        terrace(vs,fs,sp)
        for rec in RIDGES:
            first=len(vs)
            add_rock(vs,fs,rec,sp,ly)
            for i in range(first,len(vs)):
                x,y,z=vs[i]
                q=noise.noise_vector(Vector((x*.88,y*.71,z*.91)))
                exposed=min(1,max(0,(z-.18)*.56))
                vs[i]=(x+q.x*.38*exposed,y+q.y*.39*exposed,z+q.z*.27*exposed)
        name=f"KeeperHomeIsland_LOD{lv}"
        data=bpy.data.meshes.new(name)
        data.from_pydata(vs,[],fs)
        data.update()
        for p in data.polygons:
            p.use_smooth=True
        data.set_sharp_from_angle(angle=.54)
        data.materials.append(mat)
        obj=bpy.data.objects.new(name,data)
        bpy.context.collection.objects.link(obj)
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        data.calc_loop_triangles()
        print(name,len(data.loop_triangles),"tris")
    export("KeeperHomeIsland")


def supports():
    specs=(("KeeperQuaySteps",False),("KeeperQuayRails",True))
    for name,wood in specs:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        mat=bpy.data.materials.new("LH_Wood" if wood else "SeaSlate")
        for lv in (0,1):
            me=bmesh.new()
            uv=me.loops.layers.uv.new("UVMap")
            rng=Random(42)
            if wood:
                for s in (-1,1):
                    for d,y in ((.19,.68),(1.29,1.27),(2.33,1.82)):
                        beam(me,uv,rng,Vector((s*.83,-d,y+.34)),(.135,.14,1.07),2,.012 if lv==0 else .003)
                    bar(me,uv,rng,(s*.82,-.09,1.52),(s*.82,-2.48,2.72),.135,.145,.012 if lv==0 else .003)
                    bar(me,uv,rng,(s*.83,-.20,1.18),(s*.83,-2.38,2.35),.083,.104,.009 if lv==0 else .003)
            else:
                # Step dimensions mirror Sea1Builder: seven risers, .34 m tread; top at +1.84 m.
                for i in range(7):
                    top=.56+(i+1)*(1.28/7.0)
                    centre_y=-(i+.5)*.34
                    bottom = -.98 + min(i,3)*.12
                    beam(me,uv,rng,Vector((0,centre_y,(top+bottom)*.5)),(1.73,.35,top-bottom),
                         0,.026 if lv==0 else .007)
                beam(me,uv,rng,Vector((0,-2.49,.38)),(1.76,.26,2.92),0,.023 if lv==0 else .005)
                # Dressed stones below the two timber footings and on the exposed quarried cheeks.
                for s in (-1,1):
                    for course in range(3):
                        for block in range(5):
                            span=.66+.06*sin(block*8+course)
                            x=s*(1.18 + block*.63 + (course%2)*.21)
                            y=-3.50-.19*block + .04*sin(block+3*course)
                            z=.34+course*.32
                            beam(me,uv,rng,Vector((x,y,z)),(span,.87,.303),0,.045 if lv==0 else .012)
                    for j in range(7):
                        d=-(j+.50)*.34
                        for k in range(3):
                            z=.11+k*.285
                            if z < .46 + j*.174:
                                beam(me,uv,rng,Vector((s*.83,d,z)),(.18,.325,.265),1,.029 if lv==0 else .010)
            ob=finish(me,f"{name}_LOD{lv}",mat)
            ob.select_set(True)
            bpy.context.view_layer.objects.active=ob
        export(name)


if __name__=="__main__":
    island()
    supports()
