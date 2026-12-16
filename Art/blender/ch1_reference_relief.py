"""Original reference-coast accents; Blender local metres stored as Unity +Y up, +Z inland."""
from pathlib import Path
from math import sin,cos,tau,pi,sqrt
import bpy
from mathutils import Vector

OUT=Path(__file__).resolve().parents[1]/"models/export"
bpy.ops.wm.read_factory_settings(use_empty=True)

class Kit:
    def __init__(self):
        self.v=[];self.c=[];self.f=[]
    def point(self,p,c):
        self.v.append((p[0],-p[2],p[1]));self.c.append((*c,1.))
        return len(self.v)-1
    def frustum(self,rows,sides,pattern):
        s=len(self.v)
        for j,(y,r) in enumerate(rows):
            for i in range(sides):
                t=tau*i/sides
                self.point((r*cos(t),y,r*sin(t)),pattern(j,i))
        for j in range(len(rows)-1):
            for i in range(sides):
                a=s+j*sides;i1=(i+1)%sides
                self.f.append((a+i,a+i1,a+sides+i1,a+sides+i))
        self.f.append(tuple(s+i for i in range(sides-1,-1,-1)))
        a=s+(len(rows)-1)*sides
        self.f.append(tuple(a+i for i in range(sides)))
    def bar(self,a,b,r,sides,c):
        a=Vector(a);b=Vector(b);axis=(b-a).normalized()
        u=axis.cross(Vector((.73,.29,.17))).normalized();v=axis.cross(u)
        i=len(self.v)
        for p in (a,b):
            for j in range(sides):
                t=tau*j/sides
                q=p+r*(cos(t)*u+sin(t)*v)
                self.point(tuple(q),c)
        self.f.append(tuple(i+j for j in range(sides-1,-1,-1)))
        for j in range(sides):
            k=(j+1)%sides
            self.f.append((i+j,i+k,i+sides+k,i+sides+j))
        self.f.append(tuple(i+sides+j for j in range(sides)))
    def object(self,name):
        data=bpy.data.meshes.new(name)
        data.from_pydata(self.v,[],self.f);data.update()
        attr=data.color_attributes.new(name="CoastalPigment",type='FLOAT_COLOR',domain='CORNER')
        uv=data.uv_layers.new(name="UVMap")
        for poly in data.polygons:
            n=poly.normal
            for loop in poly.loop_indices:
                ix=data.loops[loop].vertex_index
                p=data.vertices[ix].co
                attr.data[loop].color=self.c[ix]
                uv.data[loop].uv=(p.x*.8,p.y*.8) if abs(n.z)>.50 else (p.y*.8,p.z*.8)
        obj=bpy.data.objects.new(name,data)
        bpy.context.collection.objects.link(obj)
        data.calc_loop_triangles()
        print(name,len(data.loop_triangles))
        return obj

def save(name,workers):
    keys=[]
    for key,b in workers:keys.append(b.object(key))
    for o in keys:o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),axis_forward="-Z",axis_up="Y",
        global_scale=1.,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,mesh_smooth_type="FACE",
        object_types={"MESH"},colors_type="LINEAR",use_selection=True)
    for x in keys:bpy.data.objects.remove(x,do_unlink=True)

oldred=(.51,.076,.055);coated=(.71,.132,.093);iron=(.21,.118,.084);gold=(.47,.306,.109)
b=Kit()
b.frustum([(-.20,.29),(-.10,.61),(.13,.64),(.34,.589),(.39,.51),(.37,.33)],28,
    lambda j,i: iron if j==1 else tuple(x*(.73+ .23*abs(sin(i*13.8))) for x in (oldred if j<=2 else coated)))
b.frustum([(.33,.42),(.42,.42),(.448,.344),(.425,.304)],24,
    lambda j,i: coated if (i%9)<6 else (.53,.259,.157))
for i in range(3):
    phi=i*tau/3+pi*.16
    a=(.43*cos(phi),.38,.43*sin(phi));e=(.161*cos(phi),2.00,.161*sin(phi))
    b.bar(a,e,.044,8,coated if i!=1 else oldred)
    e2=(.161*cos(phi+tau/3),2.00,.161*sin(phi+tau/3))
    b.bar(e,e2,.030,7,iron)
    a2=(.43*cos(phi+tau/3),.73,.43*sin(phi+tau/3))
    b.bar(a,a2,.029,7,oldred)
b.bar((0,1.78,0),(0,2.51,0),.056,10,coated)
b.frustum([(2.09,.158),(2.17,.192),(2.22,.186),(2.235,.108)],18,lambda j,i: oldred if j>1 else iron)
b.frustum([(1.16,.252),(1.19,.271),(1.245,.194),(1.47,.123),(1.68,.084),(1.717,.044)],16,lambda j,i: gold)
b.bar((0,1.09,0),(0,1.29,0),.039,10,iron)
b.frustum([(2.38,.056),(2.47,.073),(2.54,.046)],13,lambda j,i: coated)
save("Ch1RefBuoy",[("RefBuoy_WetIron",b)])

h=Kit()
sections=[(-3.24,.06,.38),(-2.69,.63,.46),(-1.86,.89,.53),(-.88,1.03,.55),
          (.25,1.10,.69),(1.16,.91,.79),(2.11,.64,.86),(2.92,.08,.93)]
S=9
for k,(z,w,y) in enumerate(sections):
    for j in range(S):
        s=-1+2*j/(S-1)
        h.point((w*s,y-.66*(1-abs(s)**1.6),z),(.236,.057,.039) if j not in (0,S-1) else (.63,.596,.458))
for k in range(len(sections)-1):
    for j in range(S-1):
        i=k*S+j;h.f.append((i,i+S,i+S+1,i+1))
for k in range(1,len(sections)-1):
    y=sections[k][2]-.13
    h.bar((-.89*sections[k][1],y,sections[k][0]),(.89*sections[k][1],y,sections[k][0]),.075,6,(.302,.181,.080))
h.bar((0,.41,.30),(.02,6.57,.09),.073,10,(.254,.158,.073))
h.bar((0,1.43,.35),(-.18,1.52,-2.73),.055,8,(.303,.196,.112))
s=Kit()
for fore in (False,True):
    n=8;off=len(s.v)
    a=Vector((.013,6.27,.11)) if not fore else Vector((.01,5.23,.23))
    b=Vector((.01,1.51,.16)) if not fore else Vector((.0,1.15,2.66))
    c=Vector((-.20,1.61,-2.78)) if not fore else Vector((-.07,1.20,.58))
    rows=[]
    for j in range(n+1):
        row=[]
        for k in range(n+1-j):
            u=j/n;v=k/n;w=1-u-v
            p=a*u+b*v+c*w
            p.x+=.56*sin(pi*u)*sin(pi*min(1,v+w*.60))+.06*sin(33*p.y)
            row.append(s.point(tuple(p),(.835,.774,.615) if (j%5)<4 else (.751,.686,.519)))
        rows.append(row)
    for j in range(n):
        for k in range(len(rows[j])-1):
            a0,a1,b0=rows[j][k],rows[j][k+1],rows[j+1][k]
            s.f += [(a0,a1,b0),(b0,a1,a0)]
            if k+1<len(rows[j+1]):
                b1=rows[j+1][k+1];s.f += [(a1,b1,b0),(b0,b1,a1)]
save("Ch1RefSail",[("RefSail_Hull",h),("RefSail_Cloth",s)])

def headland(i,span,back,rise,color):
    m=Kit()
    rows=7;cols=82
    for z0 in range(rows):
        r=z0/(rows-1)
        for j in range(cols):
            u=-1+2*j/(cols-1)
            envelope=(max(0,1-abs(u))**.16)
            wave=(.40+.13*cos(u*11+i)+.095*sin(u*23+i*1.9)+.048*sin(u*61+i))
            wave+=.24*max(0,cos(u*6.9-i*3.5))**5
            y=max(.05,rise*envelope*(.25+wave)*sin(pi*r)**.40)
            p=u*span+2.7*r*sin(u*13)
            q=back+r*(48+i*12)+4.1*sin(u*7.3)
            sat=.81+.24*sin(u*19+i)*cos(r*9)
            m.point((p,y,q),tuple(x*sat for x in color))
    for j in range(rows-1):
        for i in range(cols-1):
            k=j*cols+i
            m.f.append((k,k+1,k+cols+1,k+cols))
    return m
save("Ch1RefHorizon",[
    ("RefHorizon_Near",headland(0,112,0,26,(.259,.273,.426))),
    ("RefHorizon_Mid",headland(1,180,56,36,(.318,.323,.480))),
    ("RefHorizon_Far",headland(2,228,108,47,(.396,.402,.567))),
])
