"""Original Sea1 rock gate, conifer headland and waterline scree. Blender background.
Design space is Unity metres (+X right, +Y up, +Z away from the front viewer).
Use Unity's established Sea1 FBX importer; the Blender X mirror is compensated.
Two per-mesh LODs, ten named meshes, three materials and original linear vertex RGB.
"""
from dataclasses import dataclass, field
from math import cos, sin, tau
from pathlib import Path
import random
import sys

import bmesh
import bpy
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

LABEL = "Ch1RefArch"
OUT = Path(__file__).resolve().parents[1] / "models/export" / (LABEL+".fbx")
STONE, FOREST, BARK = "Ch1ArchWeatheredStone", "Ch1ArchConifer", "Ch1ArchBark"
BASE, SAND = (.222,.256,.273),(.431,.389,.308)
WET, MOSS = (.061,.088,.092),(.093,.153,.065)

# World x, elevation, depth z, x radius, z radius. A genuine stratified cliff, not stacked disks.
BLUFF = (
    (-13.05,-1.11,2.43,7.87,7.18),(-13.01,-.14,2.45,7.91,7.20),
    (-12.96,.78,2.56,7.68,6.77),(-12.82,1.61,2.48,7.70,6.99),
    (-13.02,3.54,2.78,7.39,6.78),(-13.11,3.88,2.81,7.13,6.59),
    (-13.00,5.80,2.65,7.32,6.52),(-13.13,6.11,2.74,7.03,6.29),
    (-13.20,8.02,2.75,6.87,6.26),(-12.94,8.31,2.58,7.10,6.46),
    (-13.64,10.27,2.83,6.38,6.02),(-13.62,10.55,2.90,6.12,5.95),
    (-13.92,12.24,3.06,5.94,5.78),(-14.02,12.50,3.13,5.73,5.59),
    (-14.25,14.44,3.27,5.53,5.48),(-14.35,14.73,3.25,5.55,5.42),
    (-14.53,16.16,3.38,5.35,5.33),(-14.57,16.60,3.42,5.03,5.18),
    (-14.95,17.55,3.20,4.74,4.94),(-15.13,18.12,3.08,4.53,4.66),
    (-15.16,19.38,3.45,4.26,4.30),(-15.25,20.06,3.58,3.85,3.97),
    (-15.70,20.97,3.67,3.51,3.61),(-15.91,21.46,3.67,2.55,2.92),
    (-16.19,21.84,3.87,1.58,1.91),(-16.48,21.67,3.72,.70,.87),
)

# Inner rim x/y, outer rim x/y, curving center z and geological gate depth.
# The air opening runs all the way through the depth and down to sea level.
ARCH = (
    (-.62,-1.38,-10.9,-1.56,-.27,7.65),(-.91,.29,-9.8,.42,-.24,7.44),
    (-1.32,1.95,-9.25,2.47,-.14,7.22),(-1.43,4.20,-8.85,5.74,-.25,7.06),
    (-.86,5.82,-8.27,8.44,-.16,6.77),(.17,6.87,-6.62,11.13,0,6.67),
    (1.62,7.75,-4.25,12.23,.06,6.53),(3.36,8.58,-1.42,12.84,.37,6.37),
    (4.97,8.57,2.37,12.51,.51,6.12),(6.17,7.69,5.14,12.16,.66,5.98),
    (7.36,6.78,8.11,11.22,.84,5.89),(8.12,5.32,10.55,9.52,1.0,5.91),
    (8.59,3.55,12.0,6.73,1.05,6.25),(8.84,1.95,12.53,3.73,1.05,6.57),
    (8.91,.51,13.03,.98,.93,6.91),(8.62,-1.43,13.71,-1.56,.89,7.05),
)

LEDGES = (
    ((-13.6,7.7,-4.16),(5.74,3.82,2.72),-.15),
    ((-16.71,11.44,-3.),(4.68,2.26,2.16),.29),
    ((-10.72,12.17,-1.63),(4.62,2.89,2.24),-.14),
    ((-15.91,17.05,-.29),(3.91,2.55,1.76),.14),
    ((-18.34,4.55,-3.52),(3.28,3.28,2.08),.44),
    ((-7.92,3.46,-3.66),(4.35,4.,2.68),.12),
    ((-5.95,9.75,-.48),(3.08,2.68,2.45),-.26),
    ((1.10,11.88,.78),(3.08,1.08,2.43),-.36),
    ((7.96,10.51,1.03),(2.68,1.71,2.12),.19),
    ((11.42,3.75,1.32),(2.19,4.48,2.45),.16),
)

def B(p):
    x,y,z=p
    return -x,-z,y

def mix(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))

def unit(x):
    return max(0.,min(1.,x))

def smooth(a,b,x):
    t=unit((x-a)/(b-a))
    return t*t*(3-2*t)

def power(x,p):
    return (1 if x>=0 else -1)*abs(x)**p

def N(x,y,z,k):
    return noise.noise_vector(Vector((x*k,y*k,z*k)))[0]

def stone(p,n):
    x,y,z=p
    d=y-.10*x+.065*z-.45*N(x,y,z,.12)
    up=max(0,n.z)
    coarse=N(x+15,y,z,.103); grit=N(x,y,z,.378)
    main=cos(d*1.76+.65*sin(z*.28))
    dry=mix(BASE,SAND,unit(.21+.14*main+.052*sin(d*7.2+.6*sin(.45*x))+
                         .25*coarse+.13*grit+.091*up))
    dry=tuple(c*(.88+.16*smooth(-.42,.24,grit)) for c in dry)
    plants=smooth(.41,.92,up)*smooth(.74,2.7,y)*smooth(-.42,.18,N(x-23,y+.5,z,.224))
    dry=mix(dry,MOSS,plants*.81)
    wet=1-smooth(-.21,1.04,y+.16*sin(x*2.1+z))
    out=mix(dry,WET,wet*.89)
    return tuple(out)+(1.,)

@dataclass
class Mesh:
    vertices:list=field(default_factory=list)
    faces:list=field(default_factory=list)
    colors:list=field(default_factory=list)
    def point(self,p,rgb=None):
        self.vertices.append(p)
        self.colors.append(rgb)
    def closed_loft(self,rows,n):
        self.faces.append(tuple(reversed(range(rows[0],rows[0]+n))))
        for a,b in zip(rows,rows[1:]):
            for i in range(n):
                j=(i+1)%n
                self.faces.append((a+i,a+j,b+j,b+i))
        self.faces.append(tuple(range(rows[-1],rows[-1]+n)))
    def commit(self,name,material,green,smooth_foliage=False):
        me=bpy.data.meshes.new(name)
        me.from_pydata([B(p) for p in self.vertices],[],self.faces)
        assert not me.validate(),name
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        assert all(e.is_manifold for e in bm.edges),name
        assert all(f.calc_area()>1e-9 for f in bm.faces),name
        for e in bm.edges:e.smooth=(smooth_foliage and e.calc_face_angle(0.)<.98) or (not green and e.calc_face_angle(0.)<.71)
        for f in bm.faces:f.smooth=not green or smooth_foliage
        bm.to_mesh(me);bm.free();me.update()
        c=me.color_attributes.new(name="CoastalAlbedo",type="FLOAT_COLOR",domain="CORNER")
        uv=me.uv_layers.new(name="UVMap")
        for f in me.polygons:
            for l in f.loop_indices:
                i=me.loops[l].vertex_index
                p=self.vertices[i]
                c.data[l].color=self.colors[i] if green else stone(p,f.normal)
                x,y,z=p
                axis=max(range(3),key=lambda a:abs(f.normal[a]))
                u,v=(z,y) if axis==0 else (x,y) if axis==1 else (x,z)
                uv.data[l].uv=(u*.164,v*.218)
        me.materials.append(material)
        ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
        ob.select_set(True);me.calc_loop_triangles()
        return len(me.loop_triangles)

def cliff(buf,profile,sides):
    rows=[]
    for k,(cx,y,cz,rx,rz) in enumerate(profile):
        rows.append(len(buf.vertices))
        for j in range(sides):
            a=j*tau/sides
            x=power(cos(a+.09),.83); z=power(sin(a+.09),.89)
            shape=1+.114*sin(a*4+.28)+.065*cos(a*7-.2)+.034*sin(a*13-.41)+.025*sin(a*6+y*.76)
            px=cx+rx*x*shape;pz=cz+rz*z*shape
            cross=.086*x*rx-.035*z*rz
            ripple=(.50*sin(a*3+.43)+.25*sin(a*7+y*.39))*smooth(-.8,3.7,y)
            d=.28*N(px,y,pz,.58)+.18*N(px,y,pz,1.28)
            if k==0:cross=ripple=d=0
            buf.point((px+x*d,y+cross+ripple,pz+z*d))
    buf.closed_loft(rows,sides)

def spline(table,u):
    k=min(int(u),len(table)-2); t=u-k
    before=table[max(0,k-1)]; a=table[k]; b=table[k+1]; after=table[min(len(table)-1,k+2)]
    return tuple(.5*((2*p)+(-w+q)*t+(2*w-5*p+4*q-r)*t*t+(-w+3*p-3*q+r)*t*t*t)
                 for w,p,q,r in zip(before,a,b,after))

def archway(buf,stations,sides):
    rows=[]
    for i in range(stations):
        rows.append(len(buf.vertices))
        s=i/(stations-1);xi,yi,xo,yo,cz,w=spline(ARCH,s*(len(ARCH)-1))
        for j in range(sides):
            theta=j*tau/sides
            r=.5+.5*power(cos(theta),.58)
            x=xi+(xo-xi)*r; y=yi+(yo-yi)*r; z=cz+.5*w*power(sin(theta),.46)
            if 0<i<stations-1:
                grain=N(x+5,y,z,.96)*.43+sin(2.27*y+.49*x-.21*z)*.16
                rough=N(x,y,z,.59)
                x+=.14*rough+.094*sin(z*.6+y)
                y+=.57*grain+.17*sin(theta*3+s*tau*5)
                z+=grain+.27*rough
            buf.point((x,y,z))
    buf.closed_loft(rows,sides)

def slab(buf,p,r,angle,sides,levels):
    rng=random.Random(int(161+433*p[0]+137*p[1]+97*p[2]))
    shape=[rng.uniform(.84,1.14) for _ in range(sides)]
    rows=[]
    for k in range(levels):
        rows.append(len(buf.vertices))
        t=k/(levels-1); h=2*t-1
        width=max(.29,(1-h*h)**.46)*(1.08-.27*t)
        for j in range(sides):
            a=j*tau/sides; w=width*shape[j]*(1+.12*cos(t*13.2+(j%3)*.31))
            x=r[0]*power(cos(a),.76)*w; z=r[2]*power(sin(a),.78)*w
            y=p[1]+r[1]*(h+.095*sin(a*3+.707)+.055*sin(a*5+t*4.3))+.10*x+.035*z
            buf.point((p[0]+x*cos(angle)-z*sin(angle)+r[0]*(.27*t-.12),y,
                       p[2]+x*sin(angle)+z*cos(angle)))
    buf.closed_loft(rows,sides)

def landscape(high):
    cliff_mesh=Mesh();gate=Mesh();scree=Mesh()
    cliff(cliff_mesh,BLUFF if high else [BLUFF[i] for i in (0,1,2,4,6,8,10,12,14,16,18,20,22,24,25)],54 if high else 27)
    archway(gate,70 if high else 34,32 if high else 16)
    for i,(p,r,a) in enumerate(LEDGES):
        slab(gate if i>=7 else cliff_mesh,p,r,a,18 if high else 9,13 if high else 7)
    rng=random.Random(2164)
    for i in range(19):
        x=rng.uniform(-20.9,-6.) if i<15 else rng.uniform(10.9,12.7)
        z=rng.uniform(-7.35,-3.52) if i<15 else rng.uniform(-4.30,3.66)
        r=rng.uniform(.64,1.77); y=rng.uniform(-.53,.42)
        height=rng.uniform(.55,1.36);depth=r*rng.uniform(.69,1.23); heading=rng.uniform(-1.3,1.3)
        if high or i not in (2,5,8,11,13,16,18):
            slab(scree,(x,y,z),(r,height,depth),heading,12 if high else 7,8 if high else 5)
    return cliff_mesh,gate,scree

def raytree(parts):
    pts=[];faces=[]
    for g in parts:
        offset=len(pts)
        pts.extend(Vector(B(p)) for p in g.vertices)
        faces.extend(tuple(v+offset for v in f) for f in g.faces)
    return BVHTree.FromPolygons(pts,faces,all_triangles=False)

def locations(high,low):
    rng=random.Random(23307);sites=[]
    quotas=(
        (-19.0,-10.6,-4.0,5.5,6.5,22.3,27),(-13.7,-6.5,-4.46,5.1,5.1,13.9,14),
        (-8.6,-2.5,-2.81,3.8,8.7,13.2,7),(-.85,7.9,-1.7,3.08,10.9,14.1,10),
        (8.45,12.5,-.1,4.35,6.,11.5,8),(-20.4,-7.7,-7.01,-2.7,2.,7.7,11),
    )
    for x0,x1,z0,z1,y0,y1,n in quotas:
        for _ in range(n*30):
            if n==0:break
            x=rng.uniform(x0,x1); z=rng.uniform(z0,z1); o=Vector(B((x,35,z)))
            p,n0,_,_=high.ray_cast(o,Vector((0,0,-1)))
            q,n1,_,_=low.ray_cast(o,Vector((0,0,-1)))
            if p is None or q is None or min(abs(n0.z),abs(n1.z))<.44 or not y0<p.z<y1:
                continue
            if abs(p.z-q.z)>.63: continue
            h=rng.uniform(2.2,6.25)*(.77 if y0<5 else 1.)
            if p.z>18:h=min(h,27.9-p.z)
            span=h*rng.uniform(.15,.245)
            if any((x-t[0])**2+(z-t[2])**2<max(.61,.74*(span+t[4]))**2 for t in sites):
                continue
            sites.append((x,min(p.z,q.z)-.30,z,h,span,rng.randrange(2**22)));n-=1
    return sites

def bark_tube(buf,path,radii,sides,spin,tone):
    rows=[]
    shadow=(.058*tone,.037*tone,.029*tone)
    sun=(.255*tone,.137*tone,.070*tone)
    for i,(c,r) in enumerate(zip(path,radii)):
        axis=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        u=axis.cross(Vector((.43,.52,.77))).normalized()
        v=axis.cross(u)
        rows.append(len(buf.vertices))
        for j in range(sides):
            a=spin+j*tau/sides
            n=u*cos(a)+v*sin(a)
            light=smooth(-.35,.68,n.x*.70-n.z*.38)
            rough=(1.+.11*sin(j*7.1+spin+i*.48))*r
            rgb=mix(shadow,sun,light*(.85+.13*cos(a*2-i*.56)))
            buf.point(tuple(c+rough*n),rgb+(1.,))
    buf.closed_loft(rows,sides)

def foliage_lobe(buf, center, axis, span, depth, lift, a, rng, colors, high):
    """Closed scalloped volume, not an alpha card or a pointed leaf. Smooth shaded."""
    side=Vector((-axis.z,0,axis.x))
    dark,cool,light,tip=colors
    n=7 if high else 5
    polar=(.27,.49,.72) if high else (.28,.63)
    phase=rng.uniform(0,tau)
    tone=rng.uniform(.93,1.18)
    low=len(buf.vertices)
    buf.point(tuple(center+Vector((0,-lift*.85,0))),tuple(c*tone for c in dark)+(1.,))
    rings=[]
    for f in polar:
        y=-cos(f*tau*.5)
        scale=sin(f*tau*.5)
        rings.append(len(buf.vertices))
        for j in range(n):
            t=j*tau/n + (.29*(-1)**len(rings) if high else .24*len(rings))
            # Two scale layers: broad off-center shoulders and tighter bumps at their perimeter.
            w=(1+.16*sin(t*3+phase+.78*y)+.078*cos(t*5+phase*1.7-y)
                 +.047*cos(t*7-phase+y*3))
            along=cos(t)*scale*span*w
            edge=sin(t)*scale*depth*w
            yy=y*lift*(.85 if y<0 else 1.) + lift*(.14*cos(t*3+phase)*scale+.085*sin(t+a))
            loc=center+axis*along+side*edge+Vector((0,yy,0))
            exposure=smooth(-.66,.88,y*.75+.26*sin(t+a-.5))
            core=mix(dark,cool,smooth(-.90,.24,y))
            rgb=mix(core,light,exposure*.91)
            rgb=mix(rgb,tip,.23*smooth(.27,.75,y)*smooth(-.35,.77,cos(t+a)))
            detail=(1+.11*sin(t*3+phase+y*2.5)+.046*cos(t*4+y*6+phase))
            buf.point(tuple(loc),tuple(c*tone*detail for c in rgb)+(1.,))
    top=len(buf.vertices)
    buf.point(tuple(center+side*(depth*rng.uniform(-.24,.24))+axis*(span*.12)
        +Vector((0,lift*.94,0))),tuple(c*tone for c in mix(light,tip,.17))+(1.,))
    for j in range(n):
        k=(j+1)%n
        buf.faces.append((low,rings[0]+k,rings[0]+j))
        for q,r in zip(rings,rings[1:]):
            buf.faces.append((q+j,q+k,r+k,r+j))
        buf.faces.append((rings[-1]+j,rings[-1]+k,top))

    if high and phase < 3.23:
        # Tight, opaque needle groups only on selected outer branches. At seated distance
        # these read as broken foliage fringe, not separate paddles or billboard points.
        rr=random.Random(round(phase*2**24))
        for j in range(3):
            t=phase+j*.43+rr.uniform(-.18,.18)
            pad=(axis*(cos(t)*span)+side*(sin(t)*depth))
            root=center+pad*.72+Vector((0,lift*rr.uniform(.24,.47),0))
            direction=(axis*cos(t)+side*sin(t)).normalized()
            sideleaf=Vector((-direction.z,0,direction.x))
            length=min(.16,max(.043,pad.length*rr.uniform(.24,.39)))
            half=min(.023,length*rr.uniform(.12,.19))
            mid=root+direction*length*.52+Vector((0,length*.52,0))
            dst=root+direction*length+Vector((0,length*rr.uniform(.51,.89),0))
            # Folded tapered triangular form, not a broad flat triangle.
            first=len(buf.vertices)
            paint=mix(cool,light,rr.uniform(.44,.82))
            edge=mix(light,tip,rr.uniform(.15,.58))
            for pos,rgb in ((root,paint),(mid+sideleaf*half,paint),
                            (mid+Vector((0,half*.38,0)),edge),
                            (mid-sideleaf*half,mix(paint,edge,.25)),(dst,edge)):
                buf.point(tuple(pos),rgb+(1.,))
            for k,m in ((1,2),(2,3),(3,1)):
                buf.faces.extend(((first,first+m,first+k),(first+4,first+k,first+m)))



def needles_palette(seed,tone):
    u=(seed%311)/310
    dark=mix((.032,.071,.048),(.050,.077,.033),u)
    cool=mix((.053,.123,.078),(.088,.145,.053),u)
    light=mix((.105,.191,.097),(.158,.207,.073),u)
    tip=mix((.164,.248,.127),(.221,.256,.107),u)
    return tuple(tuple(c*tone for c in v) for v in (dark,cool,light,tip))


def pine(foliage,wood,p,high,wind_pruned=False):
    x,y,z,h,width,seed=p
    rng=random.Random(seed)
    theta=rng.uniform(0,tau)
    # On exposed ends lean with prevailing coastal wind; dense stands shelter narrower trunks.
    growth=Vector((1.,0,.29)).normalized() if wind_pruned else Vector((cos(theta),0,sin(theta)))
    across=Vector((-growth.z,0,growth.x))
    bias=h*(rng.uniform(.145,.29) if wind_pruned else rng.uniform(.06,.135))
    kink=h*rng.uniform(-.063,.092)
    tone=rng.uniform(.80,1.20)
    broad=rng.uniform(.92,1.29)*(1.08 if wind_pruned else 1.)
    thick=rng.uniform(.104,.169)*width
    colors=needles_palette(seed,tone)
    def trunk(t):
        bow=t*t*(1.17-.17*t)
        return Vector((x,y+h*t,z))+growth*(bias*bow)+across*(kink*sin(3.56*t)*t)
    ts=(0.,.075,.22,.41,.58,.74,.87,1.) if high else (0.,.18,.45,.7,1.)
    bark_tube(wood,[trunk(t) for t in ts],
        [thick*((1.-t)**.91+.099+(.18 if t<.05 else 0.)) for t in ts], 7 if high else 5,theta,tone)
    arms=7+(seed%5==0)
    first=rng.uniform(.25,.37)
    for i in range(arms):
        if not high and i not in (0,1,3,5,6,arms-1):
            continue
        rr=random.Random(seed+5021+i*697)
        t=first+(.92-first)*i/(arms-1)+rr.uniform(-.045,.045)
        a=theta+i*2.399963+rr.uniform(-.52,.54)
        heading=Vector((cos(a),0,sin(a)))
        if wind_pruned:
            heading=(heading+growth*(.38+.27*t)).normalized()
        side=Vector((-heading.z,0,heading.x))
        reach=width*(1.41-.88*t)*rr.uniform(.76,1.31)*broad
        if wind_pruned:
            reach*=.81+.29*heading.dot(growth)
        c=trunk(t)
        sag=reach*rr.uniform(.035,.21)*(1-.49*t)
        rise=reach*rr.uniform(.12,.38)
        start=c-heading*(thick*.28)+Vector((0,-thick*.12,0))
        neck=c+heading*reach*.23+Vector((0,-sag*.55,0))
        elbow=c+heading*reach*.60+side*(rr.uniform(-.18,.22)*reach)+Vector((0,-sag,0))
        end=c+heading*reach+side*(rr.uniform(-.17,.21)*reach)+Vector((0,rise,0))
        radius=thick*(.49-.24*t)*rr.uniform(.71,1.14)
        bark_tube(wood,[start,neck,elbow,end] if high else [start,elbow,end],
            [radius,radius*.82,radius*.61,radius*.24] if high else [radius,radius*.61,radius*.24],
            5 if high else 4,a,tone)
        limb_w=reach*rr.uniform(.36,.54)
        limb_h=reach*rr.uniform(.19,.33)*(1.14 if t>.72 else 1.)
        axis=(end-elbow);axis.y=0;axis.normalize()
        # Main crown pad and two staggered rounded clusters overlap; irregular edges keep them from
        # reading as disconnected spheres/stamps. Branch groins are open close to the leader.
        center=elbow.lerp(end,.77)+Vector((0,limb_h*.28,0))
        foliage_lobe(foliage,center,axis,reach*rr.uniform(.49,.65),limb_w,
            limb_h,a,rr,colors,high)
        for j in (-1,1):
            if not high and j!=(-1 if i%2 else 1):
                continue
            jo=rr.uniform(.35,.62)
            fork=elbow.lerp(end,jo)+side*(j*limb_w*rr.uniform(.53,.88))
            fork.y+=reach*rr.uniform(-.09,.16)
            steer=(axis+side*j*.40).normalized()
            if high and (i<4 or j==(-1 if i%2 else 1)):
                twig_end=fork+steer*(reach*.28)
                bark_tube(wood,[elbow,elbow.lerp(twig_end,.58),twig_end],
                    [radius*.53,radius*.37,radius*.13],3,a+.77*j,tone)
            foliage_lobe(foliage,fork+steer*reach*.17,steer,reach*rr.uniform(.26,.43),
                limb_w*rr.uniform(.48,.69),limb_h*rr.uniform(.61,.92),a+j,rr,colors,high)
        if high and (i+seed)%5==0:
            guide=(axis+side*rr.uniform(-.87,.77)).normalized()
            foliage_lobe(foliage,center+guide*reach*.38+Vector((0,limb_h*.37,0)),guide,
                reach*.24,limb_w*.59,limb_h*.76,a+1.23,rr,colors,True)
    # Multiple unequal gently rounded leaders; there is no spire/cone at the center.
    center=trunk(.945)
    for j in range(3 if high else 2):
        rr=random.Random(seed+1673*j)
        a=theta+j*2.41
        steer=Vector((cos(a),0,sin(a)))
        c=center+steer*(width*rr.uniform(.15,.45))+Vector((0,h*(.013-.025*j),0))
        if wind_pruned:
            c+=growth*(width*.25)
        foliage_lobe(foliage,c,steer,width*rr.uniform(.39,.55),width*rr.uniform(.33,.45),
            width*rr.uniform(.26,.42),a,rr,colors,high)


def open_ray(tree,x,y):
    return tree.ray_cast(Vector(B((x,y,-15))),Vector((0,-1,0)),34)[0] is None

def palette(label,col):
    m=bpy.data.materials.get(label) or bpy.data.materials.new(label)
    m.diffuse_color=(*col,1.);m.use_nodes=True
    t=m.node_tree; v=t.nodes.new("ShaderNodeVertexColor");v.layer_name="CoastalAlbedo"
    shader=t.nodes.get("Principled BSDF")
    t.links.new(v.outputs["Color"],shader.inputs["Base Color"]);shader.inputs["Roughness"].default_value=.84
    if label in (FOREST,BARK):
        shader.inputs["Roughness"].default_value=.92
        shader.inputs["Specular IOR Level"].default_value=.19
    return m

def keep_stone(path):
    # A foliage-only rebake can reuse the approved exported six terrain meshes.
    # Keep their vertex arrays, faces, UVs, colors, transforms and authored normals.
    bpy.ops.import_scene.fbx(filepath=str(path),colors_type="LINEAR")
    found={}
    groups=("BasaltHeadland","TidalArch","ArchScree")
    for ob in list(bpy.context.scene.objects):
        key=next(((group,i) for group in groups for i in (0,1)
                  if ob.name==f"{LABEL}_{group}_LOD{i}"),None)
        if key is None:
            bpy.data.objects.remove(ob,do_unlink=True)
        else:
            found[key]=ob
            ob.select_set(True)
    assert len(found)==6, found.keys()
    return found


def preserved_points(objects,level):
    parts=[]
    for key,ob in objects.items():
        if key[1]!=level:continue
        pts=[ob.matrix_world @ v.co for v in ob.data.vertices]
        parts.append(Mesh([(-p.x,p.z,-p.y) for p in pts],
                          [tuple(f.vertices) for f in ob.data.polygons]))
    return tuple(parts)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    preserved=keep_stone(Path(sys.argv[sys.argv.index("--preserve-stone")+1])) if "--preserve-stone" in sys.argv else {}
    rock=palette(STONE,BASE) if not preserved else None
    green=palette(FOREST,(.063,.139,.046));bark=palette(BARK,(.125,.072,.047))
    variants=[preserved_points(preserved,i) for i in range(2)] if preserved else [landscape(True),landscape(False)]
    trees=[raytree(v) for v in variants]
    for i,t in enumerate(trees):
        checks=[x/20 for x in range(-25,192) if open_ray(t,x/20,1.15)]
        # Demand a continuous opening and several horizontal lines of sight through the crown in BOTH meshes.
        assert len(checks)>170 and max(checks)-min(checks)<11.5,checks
        assert all(open_ray(t,x,y) for x in (0.,2.,4.,6.,7.45) for y in (1.15,2.3,4.1,5.65))
        crown=max(y/20 for y in range(175) if all(open_ray(t,x,y/20) for x in (2.5,3.5,4.5)))
        assert crown>=7.65,crown
        print(f"LOD{i}: at y=1.15 true through-width={max(checks)-min(checks):.2f}m from x={min(checks):.2f}; central crown {crown:.2f}m")
    sites=locations(*trees)
    assert len(sites)>=26,len(sites)
    print(f"Conifers: {len(sites)} shared anchors raycast against actual rock in both LODs")
    numbers=[]
    tree_numbers=[]
    high_ledge=sorted((p for p in sites if p[1]>15),key=lambda p:p[1]+.25*p[3],reverse=True)
    arch_edge=sorted((p for p in sites if p[0]>2.5),key=lambda p:p[0],reverse=True)
    wind={p[5] for p in high_ledge[::2][:4]+arch_edge[1::3][:3]}
    assert len(wind)==7, len(wind)
    print(f"Windswept trees: {len(wind)} original seeded sites")
    for i,g in enumerate(variants):
        forest=Mesh();wood=Mesh()
        for p in sites:
            pine(forest,wood,p,i==0,p[5] in wind)
        total=0
        timber_total=0
        parts=g+(forest,wood)
        for n,b,m in zip(("BasaltHeadland","TidalArch","ArchScree","ShoreConifers","Bark"),
                        parts, (rock,rock,rock,green,bark)):
            name=f"{LABEL}_{n}_LOD{i}"
            ob=preserved.get((n,i))
            if ob is None:
                count=b.commit(name,m,n in ("ShoreConifers","Bark"),smooth_foliage=n in ("ShoreConifers","Bark"))
            else:
                ob.data.calc_loop_triangles()
                count=len(ob.data.loop_triangles)
            total+=count
            if n in ("ShoreConifers","Bark"): timber_total+=count
            print(f"{name}: {count} manifold triangles")
        pts=[p for b in parts for p in b.vertices]
        span=tuple((round(min(p[j] for p in pts),2),round(max(p[j] for p in pts),2)) for j in range(3))
        print(f"LOD{i}: {total} triangles; Unity design X,Y,Z bounds {span}")
        numbers.append(total)
        tree_numbers.append(timber_total)
    print(f"Tree-only near/far triangles: {tree_numbers}")
    assert 75000<=tree_numbers[0]<=120000 and 10000<=tree_numbers[1]<=27000,tree_numbers
    bpy.ops.export_scene.fbx(filepath=str(OUT),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",
        global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
        mesh_smooth_type="FACE",add_leaf_bones=False,colors_type="LINEAR",prioritize_active_color=True)
    if "--preview" in sys.argv:
        preview(sys.argv[sys.argv.index("--preview")+1])

def preview(path):
    s=bpy.context.scene
    for o in s.objects:
        if o.name.endswith("LOD1"):o.hide_render=True
    s.render.engine="BLENDER_WORKBENCH"
    d=s.display.shading;d.light="STUDIO";d.color_type="VERTEX";d.show_cavity=True;d.cavity_type="BOTH"
    d.cavity_ridge_factor=.73;d.cavity_valley_factor=.70
    d.background_type="WORLD"
    if s.world is None:s.world=bpy.data.worlds.new("QA azure")
    s.world.color=(.17,.23,.30)
    bpy.ops.mesh.primitive_plane_add(size=300,location=(0,0,-.017))
    water=bpy.context.object
    c=water.data.color_attributes.new(name="QA Water",type="FLOAT_COLOR",domain="POINT")
    for datum in c.data:datum.color=(.067,.178,.220,1.)
    bpy.ops.object.camera_add(location=B((18,2.1,-47)))
    camera=bpy.context.object
    camera.rotation_euler=(Vector(B((-4.5,10.,.8)))-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.lens=39;camera.data.clip_end=255
    s.camera=camera;s.render.resolution_x=1280;s.render.resolution_y=768
    s.render.resolution_percentage=100;s.render.filepath=path
    bpy.ops.render.render(write_still=True)

if __name__=="__main__":
    main()
