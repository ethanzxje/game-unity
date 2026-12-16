"""Mesh-fitted coastal grass cover for the original Sea1 arch. Blender background.

Regenerate from Ch1RefArch.fbx. Only Ch1RefArchGroundcover.fbx is written. Preview
option: -- --preview /tmp/arch-turf. Linear vertex RGB; alpha is feather density.
Both LODs fit their own approved source terrain, without affecting rock or collision.
"""
from math import ceil, cos, sin, tau
from pathlib import Path
from random import Random
import sys

import bpy
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from ch1_reference_arch import keep_stone, preview

LABEL="Ch1RefArchGroundcover"
FOLDER=Path(__file__).resolve().parents[1]/"models/export"
DOWN=Vector((0,0,-1))
# Centre x,z; plan-view radii; altitude gate. Overlapping catchment envelopes
# merge on the upper bluff and shoulder, while leaving exposed beds on the visible face.
ENVELOPES=(
    (-15.7,-.25,6.68,4.90,11.25,23.6),
    (-16.9,-3.12,6.30,3.68,5.10,17.7),
    (-11.9,-2.24,5.6,3.36,6.90,16.9),
    (-8.46,-1.39,3.79,3.6,7.55,14.7),
    (-15.5,-4.74,6.42,2.58,2.55,10.15),
    (-8.7,-4.66,3.92,2.28,2.98,9.15),
    (-2.39,-.94,3.83,3.22,10.2,14.2),
    (3.18,.29,6.44,2.7,10.4,14.30),
    (8.64,.66,3.11,2.01,8.33,12.39),
)
OLIVE=(.075,.134,.036)
MEADOW=(.164,.278,.079)
DRY=(.245,.230,.079)
UP=Vector((0,0,1))
PAD=.027


def clamp(x):
    return min(1.,max(0.,x))


def smooth(a,b,x):
    t=clamp((x-a)/(b-a))
    return t*t*(3.-2.*t)


def mixed(a,b,t):
    return tuple(a[i]+(b[i]-a[i])*t for i in range(len(a)))


def n(p,f):
    return noise.noise_vector(Vector((p.x*f+14.83,p.y*f-8.71,p.z*f+1.59)))[0]


def mask(p):
    x,z=-p.x,-p.y;y=p.z
    if y<1.8 or x<-22. or x>12.8 or z<-8. or z>4.9:
        return -.65
    warp=.12*n(p,.57)+.067*n(p,1.12)+.028*n(p,2.96)
    maximum=-2.0
    for cx,cz,rx,rz,y0,y1 in ENVELOPES:
        if not(y0-.68<y<y1+.57):continue
        h=smooth(y0-.68,y0+.30,y)*(1.-smooth(y1-.42,y1+.57,y))
        rad=((x-cx)/rx)**2+((z-cz)/rz)**2
        maximum=max(maximum,1.-rad-2.1*(1.-h))
    # Broken edges and islands around individual ledges; not isolated green blobs.
    return maximum+warp-.13*smooth(.05,.38,n(p,.45))


def color(p,d,fringe=False):
    wide=n(p,.28);herb=n(p,.92);small=n(p,2.95)
    green=smooth(-.56,.57,.64*wide+.31*herb+.15*small)
    rgb=mixed(OLIVE,MEADOW,.31+.66*green)
    gold=smooth(.08,.66,.58*herb+.43*wide+.25*small)
    rgb=mixed(rgb,DRY,gold*(.37 if fringe else .29))
    scale=.95+.10*small
    return tuple(x*scale for x in rgb)+(d,)


def actual_terrain(stone,lod):
    # BVH triangulation must match the loop triangles informing make(): building a
    # separate quad BVH occasionally chose the opposite diagonal on irregular stone.
    verts=[];faces=[]
    for (_,level),ob in sorted(stone.items()):
        if level!=lod:continue
        ob.data.calc_loop_triangles()
        offset=len(verts)
        verts.extend(ob.matrix_world@v.co for v in ob.data.vertices)
        faces.extend(tuple(offset+i for i in t.vertices) for t in ob.data.loop_triangles)
    return BVHTree.FromPolygons(verts,faces,all_triangles=True)


def ray(tree,p):
    hit,no,_,_=tree.ray_cast(Vector((p.x,p.y,35)),DOWN,36)
    return hit,no


def clip(points,vals,cut=.07):
    result=[]
    for i,(p,v) in enumerate(zip(points,vals)):
        j=(i+1)%len(points)
        q,w=points[j],vals[j]
        if v>=cut:result.append((p,v))
        if (v>=cut)!=(w>=cut):
            t=(cut-v)/(w-v)
            result.append((p.lerp(q,t),cut))
    return result


class Surface:
    def __init__(self):
        self.vertices=[];self.faces=[];self.density=[];self.cache={};self.area=0.;self.maxerror=0.
    def node(self,p,opacity):
        k=tuple(round(c,5) for c in p)
        if k not in self.cache:
            self.cache[k]=len(self.vertices)
            self.vertices.append(p.copy())
            self.density.append(opacity)
        return self.cache[k]
    def tri(self,a,b,c,opacity):
        ids=tuple(self.node(v,d) for v,d in zip((a,b,c),opacity))
        if len(set(ids))!=3:return
        area=(b-a).cross(c-a).length*.5
        if area<.000007:return
        self.area+=area
        self.faces.append(ids)
    def blade(self,base,height,width,yaw,lean,i):
        side=Vector((cos(yaw),sin(yaw),0))
        drift=Vector((-side.y,side.x,0))
        lower=base+UP*height*.40+drift*lean*.24
        tip=base+UP*height+drift*lean
        root=base-UP*.016
        # Angular cross-section, both bright and shadowed sides; not a billboard.
        p=(root-side*width,root+side*width,root-drift*width*.32,
           lower-side*width*.78,lower+side*width*.78,lower-drift*width*.19,tip)
        for a,b,c in ((2,1,0),(0,1,4),(0,4,3),(1,2,5),(1,5,4),(2,0,3),(2,3,5),
                      (3,4,6),(4,5,6),(5,3,6)):
            self.tri(p[a],p[b],p[c],(1.,1.,1.))
    def emit(self,name,mat,fringe):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.vertices,[],self.faces)
        assert not me.validate(),name
        me.update();me.calc_loop_triangles()
        pigment=me.color_attributes.new(name="CoastalAlbedo",type="FLOAT_COLOR",domain="CORNER")
        uv=me.uv_layers.new(name="UVMap")
        for f in me.polygons:
            if not fringe: assert f.normal.z>.32,(name,f.normal.z)
            for slot in f.loop_indices:
                vi=me.loops[slot].vertex_index
                p=self.vertices[vi]
                pigment.data[slot].color=color(p,self.density[vi],fringe)
                uv.data[slot].uv=(p.x*.37,p.y*.37)
        me.materials.append(mat)
        ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
        ob.select_set(True)
        return ob


def fit(turf,tree,points):
    # Entry filter clips a tessellated polygon on the same source plane. For overlapping
    # structural stones use the highest actual upward face only, not its hidden siblings.
    weights=[mask(p) for p in points]
    poly=clip(points,weights)
    if len(poly)<3:return
    for i in range(1,len(poly)-1):
        triangles=(poly[0],poly[i],poly[i+1])
        a,b,c=(x[0] for x in triangles)
        if (b-a).cross(c-a).z<.000014:continue
        checks=(a,b,c,(a+b+c)/3,(a+b)/2,(b+c)/2,(a+c)/2)
        error=0.
        for p in checks:
            top,normal=ray(tree,p)
            if top is None or normal.z<.39 or top.z<1.8:return
            d=abs(top.z-p.z)
            if d>.019:return
            error=max(error,d)
        turf.maxerror=max(turf.maxerror,error)
        feather=tuple(.18+.82*smooth(.07,.34,w) for _,w in triangles)
        turf.tri(a+UP*PAD,b+UP*PAD,c+UP*PAD,feather)


def make(obstacles,lod,tree):
    turf=Surface()
    step=.233 if lod==0 else .422
    for (key,level),ob in sorted(obstacles.items()):
        if level!=lod or key=="ArchScree":continue
        me=ob.data;me.calc_loop_triangles()
        pts=[ob.matrix_world@v.co for v in me.vertices]
        for t in me.loop_triangles:
            a,b,c=(pts[i] for i in t.vertices)
            if max(p.z for p in (a,b,c))<1.8 or min(p.z for p in (a,b,c))>24.:continue
            normal=(b-a).cross(c-a)
            if normal.length_squared<1e-10 or normal.z/normal.length<.405:continue
            if max(p.y for p in (a,b,c))<-4.9 or min(p.y for p in (a,b,c))>8.:continue
            ndiv=ceil(max((b-a).length,(c-a).length,(c-b).length)/step)
            ndiv=min(34,max(1,ndiv))
            da=(b-a)/ndiv; db=(c-a)/ndiv
            for j in range(ndiv):
                for k in range(ndiv-j):
                    u=a+j*da+k*db
                    fit(turf,tree,(u,u+da,u+db))
                    if j+k+1<ndiv:
                        fit(turf,tree,(u+da,u+da+db,u+db))
    return turf


def fringes(turf,tree,lod):
    chunks=Surface();rng=Random(86121+lod)
    far=lod==1
    # A sparse row edge and occasional internal seed head. The continuous mat above
    # carries the field coverage and the fringe never reads as isolated 1 m spikes.
    possibles=sorted(range(len(turf.vertices)),key=lambda i:rng.random())
    used={}
    groups=0
    for i in possibles:
        p=turf.vertices[i]
        d=turf.density[i]
        if d<.28 or d>.81:
            if rng.random()>.016:continue
        if -p.y>2.5 and rng.random()<.67:continue
        cell=(round(p.x/(.67 if far else .41)),round(p.y/(.67 if far else .41)))
        if cell in used:continue
        y0=p.z-PAD
        count=0
        for _ in range(1 if far else 3):
            dx=rng.uniform(-.08,.08);dy=rng.uniform(-.08,.08)
            root,normal=ray(tree,Vector((p.x+dx,p.y+dy,p.z)))
            if root is None or abs(root.z-y0)>.123 or normal.z<.49:continue
            if mask(root)<.10:continue
            h=rng.uniform(.12,.24) if not far else rng.uniform(.15,.22)
            a=rng.uniform(.75,2.7)
            chunks.blade(root+UP*PAD*.72,h,rng.uniform(.011,.024),a,rng.uniform(.041,.11),count)
            count+=1
        if count:
            used[cell]=1
            groups+=1
        if groups>=(64 if far else 235):break
    return chunks,groups


def mat(name,c):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*c,1.)
    return m


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    stone=keep_stone(FOLDER/"Ch1RefArch.fbx")
    for ob in stone.values():ob.select_set(False)
    base=mat("Ch1ArchCoastalTurf",MEADOW)
    fringe=mat("Ch1ArchTurfFringe",MEADOW)
    meshes=[]
    for lod in (0,1):
        tree=actual_terrain(stone,lod)
        patch=make(stone,lod,tree)
        blades,n=fringes(patch,tree,lod)
        for key,buf,m in (("CoastalTurf",patch,base),("TurfFringe",blades,fringe)):
            meshes.append(buf.emit(f"{LABEL}_{key}_LOD{lod}",m,key=="TurfFringe"))
        x,y,z=(min(v[i] for v in patch.vertices) for i in (0,1,2))
        big=(max(v[i] for v in patch.vertices) for i in (0,1,2))
        total=len(patch.faces)+len(blades.faces)
        print(f"LOD{lod}: turf {len(patch.faces)} triangles, {patch.area:.1f} fitted m²; "
              f"short fringe {len(blades.faces)} triangles across {n} tufts. "
              f"Base plane/rock sampled error ≤{patch.maxerror*100:.1f} cm, +{PAD*100:.1f} cm turf lift.")
        print("Blender cover bounds",tuple(round(k,2) for k in (x,y,z)),tuple(round(k,2) for k in big))
        assert patch.area>28,(lod,patch.area)
        assert 500 < total <= (42000 if lod==0 else 12000),(lod,total)
    bpy.ops.export_scene.fbx(filepath=str(FOLDER/(LABEL+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",global_scale=1,
        apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,mesh_smooth_type="FACE",
        add_leaf_bones=False,colors_type="LINEAR",prioritize_active_color=True)
    if "--preview" in sys.argv:
        preview(sys.argv[sys.argv.index("--preview")+1]+".png")


if __name__=="__main__":
    main()
