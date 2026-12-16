"""Keeper coastal turf: solid sod and short roots on actual authored island LODs.
Run Blender --background --factory-startup --python-exit-code 1 --python this_file.py.
Unity-local coordinates are metres (x across, y up, z inland); material UV0 is (x,z).
Pigment is linear RGB; alpha is sod weight (0 edges and cutbanks, 1 rooted interior).
"""
from math import cos, sin, tau, sqrt
from pathlib import Path
from random import Random
from collections import defaultdict, Counter

import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

OUT = Path(__file__).resolve().parents[1] / "models/export"
ISLAND = OUT / "Ch1RefKeeperIsland.fbx"
EXPORT = OUT / "Ch1RefKeeperGroundcover.fbx"
PREFIX = "Ch1RefKeeperGroundcover_"
STAIRS = [(-2.20,-10.0),(-2.22,-7.98),(-4.48,-5.15),(-2.74,-3.43),(-1.02,-2.62),(.8,-1.20)]
# Ellipses blend into carpets on camera-facing south-east shoulder and opposing ridge,
# with separate grass benches behind the cottage. Intact rock and paths separate them.
MEADOWS = (
    ((2.85,-5.62,2.49,1.94),(5.97,-5.40,3.15,1.91),
     (8.91,-4.82,2.68,1.60),(10.58,-3.84,1.32,1.72)),
    ((-8.55,-4.81,2.40,1.64),(-6.00,-3.59,1.93,1.44),
     (-6.77,-1.76,2.04,1.79),(-6.55,.39,2.12,1.78)),
    ((9.59,2.68,2.08,1.81),(6.91,3.47,2.46,1.47),(4.38,4.33,2.15,1.51)),
    ((-5.37,3.72,2.57,1.48),(-3.15,4.94,1.53,1.31)),
)
SHADE=(.087,.160,.045)
SOD=(.147,.252,.074)
GOLD=(.232,.303,.103)
SOIL=(.177,.148,.085)
EDGE=.32

def clamp(v):
    return max(0., min(1., v))

def smooth(v):
    t=clamp(v)
    return t*t*(3-2*t)

def blend(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))

def bx(p):
    return (-p[0],-p[2],p[1])

def ux(p):
    return Vector((-p.x,p.z,-p.y))

def distance_segment(x,z,a,b):
    dx,dz=b[0]-a[0],b[1]-a[1]
    t=clamp(((x-a[0])*dx+(z-a[1])*dz)/(dx*dx+dz*dz))
    return sqrt((x-a[0]-dx*t)**2+(z-a[1]-dz*t)**2)

def clearance(x,z):
    stair=min(distance_segment(x,z,a,b) for a,b in zip(STAIRS,STAIRS[1:]))-1.53
    cottage=max(abs(x-6.8)-3.50,abs(z+.75)-2.55)
    tower=sqrt((x-.8)**2+(z-1.8)**2)-3.18
    landing=max(z+8.83,abs(x+2.23)-2.25)
    return min(stair,cottage,tower,landing)

def meadow(x,z):
    banks=[]
    for group in MEADOWS:
        field=-2.0
        for a,b,w,d in group:
            t=(1-sqrt(((x-a)/w)**2+((z-b)/d)**2))*min(w,d)
            dd=max(.42-abs(t-field),0.)
            field=max(field,t)+dd*dd/(4*.42)
        banks.append(field)
    # Broad scallops with fine asymmetric edge fuzz; no spots in closed interior.
    outline=max(banks)+.13*sin(2.10*x+1.20*z)+.091*sin(4.5*z-.75*x)+.039*sin(12.72*x+8.6*z)
    return min(outline,clearance(x,z))

def pigment(x,z,d,vertical=0.):
    shade=.50+.20*sin(.82*x+.61*z)+.14*sin(-1.6*x+2.2*z)+.083*sin(5.1*x+3.5*z)
    straw=.50+.28*sin(.69*x-1.11*z)+.12*sin(2.76*x+2.81*z)
    col=blend(SHADE,SOD,clamp(shade*1.43))
    col=blend(col,GOLD,smooth((straw-.43)*1.19)*(.45+.35*vertical))
    if vertical:
        col=blend(col,GOLD,vertical*.16)
    cover=smooth(d/EDGE)
    return (*blend(SOIL,col,.16+.84*cover),cover)

class Ground:
    def __init__(self,name):
        obj=bpy.data.objects[name]
        obj.data.calc_loop_triangles()
        self.xyz=[obj.matrix_world@v.co for v in obj.data.vertices]
        self.faces=[tuple(f.vertices) for f in obj.data.loop_triangles]
        self.bvh=BVHTree.FromPolygons(self.xyz,self.faces,all_triangles=True)
    def at(self,x,z):
        p,n,_,_=self.bvh.ray_cast(Vector((-x,-z,11)),Vector((0,0,-1)),15.)
        if p is None:return None
        return p.z,ux(n).normalized()

class Mesh:
    def __init__(self):
        self.p=[];self.f=[];self.c=[];self.indices={}
    def vertex(self,p,col,weld=False):
        key=tuple(round(a,5) for a in p)
        if weld and key in self.indices:
            return self.indices[key]
        idx=len(self.p)
        self.p.append(bx(p));self.c.append(col)
        if weld:self.indices[key]=idx
        return idx
    def finish(self,name,smooth_surface=False):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.p,[],self.f)
        mesh.update()
        uv=mesh.uv_layers.new(name="UVMap")
        pigment=mesh.color_attributes.new(name="Pigment",type="FLOAT_COLOR",domain="CORNER")
        for f in mesh.polygons:
            f.use_smooth=smooth_surface
            for i in f.loop_indices:
                v=mesh.loops[i].vertex_index
                p=self.p[v]
                uv.data[i].uv=(-p[0],-p[1])
                pigment.data[i].color=self.c[v]
        matname=name.split("_LOD")[0].removeprefix(PREFIX)
        mat=bpy.data.materials.get(matname) or bpy.data.materials.new(matname)
        mat.diffuse_color=(*SOD,1)
        mesh.materials.append(mat)
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        mesh.calc_loop_triangles()
        return obj

def nodal_value(p,ground,support):
    x,y,z=p
    # A stable interior mat stays attached on steeper short faces. Let the meadow
    # footprint, not whole rock face borders, decide how far it reaches down.
    recess=.35*smooth((.36-support)/.10)
    d=min(meadow(x,z)-recess,(y-.94)*1.33,(6.52-y)*2)
    if d<-.11:return d
    hit=ground.at(x,z)
    if hit is not None and hit[0]>y+.082:
        d=min(d,(y-hit[0]+.082)*1.6)
    return d

def sod_surface(ground,lod):
    mesh=Mesh()
    margin={}
    edges=Counter()
    by_vertex=defaultdict(list)
    # Subdivide the actual rock's own triangular planes, not a floating smoothed
    # approximation. All faces share the same edge samples within each LOD.
    divisions=4 if not lod else 3
    for ids in ground.faces:
        a,b,c=(ux(ground.xyz[i]) for i in ids)
        norm=(b-a).cross(c-a)
        # Blender→Unity reflection reverses handedness.
        if norm.length<1.e-5:continue
        support=-norm.normalized().y
        # Vertical/overhung shelves remain stone. Previously .51 rejected an exact
        # pair of central source polygons at .42–.50, visibly punching a rectangle
        # through uninterrupted dry turf in the seated approach view.
        if support<.26:continue
        if max(a.y,b.y,c.y)<.94 or min(a.y,b.y,c.y)>6.52:continue
        if max(v.z for v in (a,b,c))<-8.5 or min(v.z for v in (a,b,c))>7.5:continue
        lo_x=min(v.x for v in (a,b,c));hi_x=max(v.x for v in (a,b,c))
        lo_z=min(v.z for v in (a,b,c));hi_z=max(v.z for v in (a,b,c))
        if not any(lo_x<=x+w+.3 and hi_x>=x-w-.3 and lo_z<=z+d+.3 and hi_z>=z-d-.3
                   for group in MEADOWS for x,z,w,d in group):continue
        vals={}
        for i in range(divisions+1):
            for j in range(divisions-i+1):
                p=a+(b-a)*(i/divisions)+(c-a)*(j/divisions)
                vals[i,j]=(p,nodal_value(p,ground,support))
        def clip(keys):
            pts=[]
            prev,pd=vals[keys[-1]]
            for idx in keys:
                now,nd=vals[idx]
                if (pd>=0)!=(nd>=0):pts.append((prev.lerp(now,pd/(pd-nd)),0.))
                if nd>=0:pts.append((now,nd))
                prev,pd=now,nd
            if len(pts)<3:return
            area=sum((pts[j][0]-pts[0][0]).cross(pts[j+1][0]-pts[0][0]).length*.5
                     for j in range(1,len(pts)-1))
            if area<.000035:return
            face=[]
            for p,d in pts:
                x,y,z=p
                crust=.021+(.022+.007*sin(10.3*x+9.1*z)*sin(9.3*x-8.7*z))*smooth(d/EDGE)
                ix=mesh.vertex((x,y+crust,z),pigment(x,z,d),True)
                face.append(ix)
                margin[ix]=(x,y,z,d)
            if len(set(face))<3:return
            mesh.f.append(tuple(face))
            for ix in face:by_vertex[ix].append(len(mesh.f)-1)
        for i in range(divisions):
            for j in range(divisions-i):
                clip(((i,j),(i+1,j),(i,j+1)))
                if i+j<divisions-1:clip(((i+1,j),(i+1,j+1),(i,j+1)))
    # Remove clipped scraps: unlike isolated decorative blobs, each kept piece is
    # a field-sized layer. Compute metric area and require a broad connected patch.
    components=[]
    visited=set()
    for origin in range(len(mesh.f)):
        if origin in visited:continue
        collect=[origin];visited.add(origin)
        for f in collect:
            for v in mesh.f[f]:
                for j in by_vertex[v]:
                    if j not in visited:
                        collect.append(j);visited.add(j)
        area=0.
        for f in collect:
            ps=[Vector(mesh.p[k]) for k in mesh.f[f]]
            area+=sum((ps[j]-ps[0]).cross(ps[j+1]-ps[0]).length*.5 for j in range(1,len(ps)-1))
        if area>.48:components.append((area,collect))
    kept={f for _,fs in components for f in fs}
    mesh.f=[f for j,f in enumerate(mesh.f) if j in kept]
    print("MEADOW COMPONENTS SQ METRES",lod,sorted((round(a,2) for a,_ in components),reverse=True))
    assert sum(a for a,_ in components)>62 and max(a for a,_ in components)>19,(lod,len(components))
    directions={}
    surfaces=[]
    for f in mesh.f:
        for i,a in enumerate(f):
            b=f[(i+1)%len(f)]
            k=(min(a,b),max(a,b))
            edges[k]+=1
            directions[k]=(a,b)
        for j in range(1,len(f)-1):
            ps=[Vector(margin[a][:3]) for a in (f[0],f[j],f[j+1])]
            area=(ps[1]-ps[0]).cross(ps[2]-ps[0]).length*.5
            surfaces.append((ps,area))
    # A modeled skinny sod bank descends into rock at the perimeter. Keep the
    # shoulder-to-rock join closed to the eye, with no green curtain below.
    for k,n in edges.items():
        if n!=1:continue
        a,b=directions[k]
        x,y,z,_=margin[a]; u,v,w,_=margin[b]
        low_a=mesh.vertex((x,y-.023,z),(*SOIL,0.),True)
        low_b=mesh.vertex((u,v-.023,w),(*SOIL,0.),True)
        if len({a,b,low_a,low_b})==4:
            mesh.f.append((b,a,low_a,low_b))
    return mesh,surfaces

def fringe(ground,surfaces,lod):
    mesh=Mesh()
    rng=Random(62311+lod)
    for pts,area in surfaces:
        base=(3.45 if lod else 15.2)*area
        for _ in range(int(base)+(rng.random()<base%1)):
            a,b=rng.random(),rng.random()
            if a+b>1.:a,b=1-a,1-b
            p=pts[0]+(pts[1]-pts[0])*a+(pts[2]-pts[0])*b
            x,y,z=p
            d=meadow(x,z)
            if d<.025 or clearance(x,z)<.10:continue
            hit=ground.at(x,z)
            if not hit or abs(hit[0]-y)>.048:continue
            # Young shoots merge into the edge's micro-silhouette; interiors
            # remain tight clipped grassturf, never waist-high pointy flags.
            edge=1-smooth(d/.38)
            swale=.50+.29*sin(2.0*x-z)+.19*sin(3.47*z+2.70*x)
            for i in range((1 if lod else 2)+(rng.random()<.34+.48*swale)+(not lod and rng.random()<.22*swale)):
                px=x+rng.uniform(-.042,.042);pz=z+rng.uniform(-.042,.042)
                bottom=ground.at(px,pz)
                if not bottom or abs(bottom[0]-y)>.084:continue
                h=(.030+.068*swale+.069*rng.random())*(1.02-.30*edge)
                w=(.009+.021*rng.random())*(1.27 if lod else 1.)
                yaw=rng.uniform(0,tau);cs,sn=cos(yaw),sin(yaw)
                pos=Vector((px,bottom[0]+.018,pz))
                side=Vector((cs,0.,sn))*w*.50
                signed=Vector((sn,0.,-cs))*w*.19
                top=pos+Vector((.16*h+.36*h*sn,h,.13*h-.35*h*cs))
                around=(pos-side,pos+side,pos+signed)
                ids=[mesh.vertex(v,pigment(px,pz,d)) for v in around]
                ids.append(mesh.vertex(top,pigment(px,pz,d,.62+.38*rng.random())))
                n,m,o,t=ids
                mesh.f.extend(((n,o,m),(m,o,t),(o,n,t),(n,m,t)))
    # Enforce consistent outward winding on the closed triangular shoots.
    return mesh

def validate_seated_shoulder(turf,ground):
    turf.data.calc_loop_triangles()
    tri=[tuple(f.vertices) for f in turf.data.loop_triangles]
    tree=BVHTree.FromPolygons([v.co for v in turf.data.vertices],tri,all_triangles=True)
    checked=covered=0
    for iz in range(20):
        for ix in range(15):
            x,z=3.72+ix*.09,-6.67+iz*.076
            rock=ground.at(x,z)
            if rock is None or rock[0]<1.05 or rock[1].y<.39 or meadow(x,z)<.37:
                continue
            checked+=1
            hit=tree.ray_cast(Vector((-x,-z,11)),Vector((0,0,-1)),15.)[0]
            if hit is not None and .012<hit.z-rock[0]<.067:
                covered+=1
    print("S31 ADHERED DRY SHOULDER",covered,"of",checked,"rock samples")
    assert checked>=245 and covered>=checked*.99,(covered,checked)

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(ISLAND),colors_type="LINEAR")
    old=list(bpy.data.objects)
    objects=[]
    for lod in range(2):
        ground=Ground("Keeper_LayeredRock_LOD"+str(lod))
        mat,surfaces=sod_surface(ground,lod)
        plants=fringe(ground,surfaces,lod)
        turf=mat.finish(PREFIX+"CoastalTurf_LOD"+str(lod),True)
        blades=plants.finish(PREFIX+"TurfFringe_LOD"+str(lod))
        if not lod:validate_seated_shoulder(turf,ground)
        for ob in (turf,blades):
            bm=bmesh.new();bm.from_mesh(ob.data)
            assert all(f.calc_area()>1.e-9 for f in bm.faces),ob.name
            if ob==blades:
                assert all(e.is_manifold for e in bm.edges),ob.name
                bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
                bm.to_mesh(ob.data);ob.data.calc_loop_triangles()
            bm.free()
        count=sum(len(o.data.loop_triangles) for o in (turf,blades))
        print("TURF",lod,[(o.name,len(o.data.loop_triangles)) for o in (turf,blades)],count)
        assert (12000 if not lod else 4100)<=count<=(45200 if not lod else 13200),count
        objects.extend((turf,blades))
    for obj in old:obj.select_set(False)
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(EXPORT),use_selection=True,object_types={"MESH"},axis_forward="-Z",
        axis_up="Y",global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
        mesh_smooth_type="FACE",colors_type="LINEAR",add_leaf_bones=False)

if __name__=="__main__":
    main()
