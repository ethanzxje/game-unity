"""Original chapter-one keeper island. Unity metres: y up +z inland; y=0 sea.

Island and tower origins match. Export coordinates are mirrored in X to place
the cottage screen-right from the seated route. The exported tower axis is
(-.8,6.50,1.80); cottage slab (-6.8,4.85,-.75); access landing (+2.2,.56,-10.0).
Ornament only by default:
do not use these meshes as colliders or move the authored dock or puzzle.
"""
from pathlib import Path
from math import cos, sin, tau, atan2, pi, sqrt
import random
import sys
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1] / "models/export"
STONE=(.28,.27,.23); LIMESTONE=(.64,.57,.45); MORTAR=(.34,.31,.26)
ROOF=(.27,.075,.044); IRON=(.072,.074,.062); WOOD=(.21,.114,.061)
WALL=(.62,.49,.34); GLASS=(.17,.21,.20); AMBER=(.98,.52,.145)
STAIRS=[(-2.20,.56,-10.0),(-2.22,1.66,-7.98),(-4.48,2.81,-5.15),
        (-2.74,4.12,-3.43),(-1.02,5.28,-2.62),(.8,6.50,-1.20)]

def carve_stair_route(g):
    # Refine the bedding once, sharing edge midpoints, then depress terrain beneath the
    # real continuous treads. Support rock remains immediately below the footpath.
    before=g.f; paint=g.fc; verts=g.v; refined=[]; colors=[]; mids={}
    def mid(a,b):
        key=(min(a,b),max(a,b))
        if key not in mids:
            mids[key]=len(verts);verts.append(tuple((verts[a][i]+verts[b][i])*.5 for i in range(3)))
        return mids[key]
    for face,rgb in zip(before,paint):
        for k in range(1,len(face)-1):
            a,b,c=face[0],face[k],face[k+1]; ab=mid(a,b);bc=mid(b,c);ca=mid(c,a)
            refined.extend(((a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca)))
            colors.extend((rgb,)*4)
    g.f=refined;g.fc=colors
    for j,(x,y,z) in enumerate(verts):
        if y<-.20 or x < -7 or x > 3.0 or z > 1.4:continue
        best=1.e9;grade=0
        for a,b in zip(STAIRS,STAIRS[1:]):
            dx=b[0]-a[0];dz=b[2]-a[2]
            frac=max(0,min(1,((x-a[0])*dx+(z-a[2])*dz)/(dx*dx+dz*dz)))
            d=(x-a[0]-dx*frac)**2+(z-a[2]-dz*frac)**2
            if d<best:best=d;grade=a[1]+(b[1]-a[1])*frac
        t=max(0,min(1,(sqrt(best)-1.28)/1.24))
        weight=1-t*t*(3-2*t)
        top=grade-.68
        if y>top:verts[j]=(x,y-(y-top)*weight,z)


def tone(c,f):
    return tuple(min(.99,x*f) for x in c)

class Mesh:
    def __init__(self, seed):
        self.v=[];self.f=[];self.fc=[];self.rand=random.Random(seed)
    def add(self, points, faces, rgb, change=.08):
        i=len(self.v);self.v+=points
        for f in faces:
            self.f.append(tuple(i+j for j in f))
            self.fc.append(tone(rgb,1+self.rand.uniform(-change,change)))
    def box(self,p,s,c,yaw=0):
        x,y,z=p;w,h,d=(v/2 for v in s);a=cos(yaw);b=sin(yaw)
        pts=[(x+a*i+b*k,y+j,z-b*i+a*k) for i,j,k in
          ((-w,-h,-d),(w,-h,-d),(w,h,-d),(-w,h,-d),(-w,-h,d),(w,-h,d),(w,h,d),(-w,h,d))]
        self.add(pts,[(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(0,1,5,4),(3,7,6,2)],c)
    def beam(self,a,b,w,d,c):
        x,y,z=(b[i]-a[i] for i in range(3));ll=sqrt(x*x+y*y+z*z)
        if ll<.001:return
        n=Vector((x,y,z)).normalized()
        u=n.cross(Vector((0,1,0)) if abs(n.y)<.90 else Vector((0,0,1))).normalized()*w*.5
        v=n.cross(u).normalized()*d*.5
        pts=[tuple(Vector(base)+i*u+j*v) for base in [a,b] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
        self.add(pts,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c)
    def rings(self,p,rings,n,c,ell=1,noise=0,layer_colors=None):
        x,y,z=p;pts=[];fs=[];cols=[]
        for k,(r,h) in enumerate(rings):
            for j in range(n):
                t=tau*j/n
                wob=1+noise*(.41*sin(3*t+.2)+.36*cos(7*t-1)+.22*sin(13*t+k*.25))
                pts.append((x+r*ell*wob*cos(t),y+h,z+r*wob*sin(t)))
        fs.append(tuple(reversed(range(n))));cols.append(c)
        for k in range(len(rings)-1):
            for j in range(n):
                l=(j+1)%n
                fs.append((k*n+j,(k+1)*n+j,(k+1)*n+l,k*n+l))
                cols.append(layer_colors[k] if layer_colors else c)
        fs.append(tuple((len(rings)-1)*n+j for j in range(n)));cols.append(c)
        i=len(self.v);self.v+=pts
        for f,col in zip(fs,cols):
            self.f.append(tuple(i+j for j in f));self.fc.append(tone(col,1+self.rand.uniform(-.10,.10)))
    def finish(self,name):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata([(-x,-z,y) for x,y,z in self.v],[],self.f);mesh.update()
        uv=mesh.uv_layers.new(name="UVMap")
        pigment=mesh.color_attributes.new(name="Pigment",type="FLOAT_COLOR",domain="CORNER")
        for face,col in zip(mesh.polygons,self.fc):
            idx=max(range(3),key=lambda i:abs(face.normal[i]))
            axes=[i for i in range(3) if i!=idx]
            for loop in face.loop_indices:
                p=mesh.vertices[mesh.loops[loop].vertex_index].co
                uv.data[loop].uv=(.5*p[axes[0]],.5*p[axes[1]])
                pigment.data[loop].color=(*col,1)
        verify=bmesh.new();verify.from_mesh(mesh)
        # The baked X mirror reverses handedness; restore outward winding on every closed component.
        bmesh.ops.recalc_face_normals(verify,faces=list(verify.faces))
        assert all(e.is_manifold for e in verify.edges),name
        verify.to_mesh(mesh);verify.free()
        if name.startswith(("Keeper_Scrub","Keeper_Bark")):
            for polygon in mesh.polygons:
                polygon.use_smooth = True
        material=bpy.data.materials.get(name.split("_LOD")[0]) or bpy.data.materials.new(name.split("_LOD")[0])
        material.diffuse_color=(*self.fc[len(self.fc)//2],1)
        mesh.materials.append(material)
        obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
        return obj

def terrain(g,lod):
    # Bedding is real geometry. Deliberately broken ledges, blue/olive strata, dark wet toe.
    n=56 if lod==0 else 32
    rx=[13.1,13.4,13.65,12.8,12.55,11.05,10.65,9.15,7.85,6.72,6.2,5.2,3.95,3.18]
    rz=[10.45,10.9,10.65,10.05,9.64,9.1,8.60,7.90,7.66,6.55,5.38,4.84,4.22,3.28]
    heights=[-1.35,-.37,.28,.50,1.12,1.34,2.14,2.80,3.01,3.92,4.23,5.52,6.03,6.49]
    pts=[]
    for k,(xr,zr,y) in enumerate(zip(rx,rz,heights)):
        for i in range(n):
            t=tau*i/n
            rough=1+.13*sin(t*3+.65)+.067*sin(t*5-1.4)+.045*cos(t*11+.33*k)+.031*sin(t*17-.17*k)
            crest=sin(4*t+.3)*.55+cos(t*7+k*.31)*.22+sin(13*t-.37*k)*.13
            pts.append((.8+xr*cos(t)*rough,y+crest*(1 if k<12 else (12-k)*.1),.9+zr*sin(t)*rough+.07*k))
    faces=[tuple(reversed(range(n)))]
    for k in range(len(rx)-1):
        for j in range(n):
            i=k*n+j;ln=k*n+(j+1)%n
            if (j+k)%3==1:
                faces.extend(((i,ln,ln+n),(i,ln+n,i+n)))
            else:faces.append((i,ln,ln+n,i+n))
    faces.append(tuple((len(rx)-1)*n+j for j in range(n)))
    g.add(pts,faces,STONE,0)
    b=len(g.fc)-len(faces);layers=((.82,.94,1.0),(.39,.52,.57),(.51,.60,.59),
         (.83,.85,.85),(.98,.97,.86),(.72,.76,.72),(.97,1.0,.91),
         (1.12,1.02,.83),(.73,.79,.74),(1.04,1.04,.95),(1.16,1.13,1.02),(1.23,1.15,1.04),(1.29,1.23,1.05))
    ii=b+1
    for k in range(len(rx)-1):
        for j in range(n):
            t=tau*j/n
            mottled=(.88+.22*sin(t*4+.61*k)+.09*sin(t*14)+.10*g.rand.random())
            rgb=tuple(STONE[a]*layers[k][a]*mottled for a in range(3))
            for _ in range(2 if (j+k)%3==1 else 1):
                g.fc[ii]=rgb;ii+=1
    carve_stair_route(g)
    for lr,cx,cz,ell in [(1.55,-9.1,-5.15,1.55),(1.08,-5.1,-8.9,1.18),(1.70,9.6,-5.7,1.34),
                        (1.04,11.25,1.9,1.6),(.77,-12.1,.2,1.83),(1.34,11.1,4.3,1.03),(.8,5.2,-8.45,1.21)]:
        g.rings((cx,-.35,cz),[(lr,.03),(lr*1.03,.72),(lr*.81,1.11),(lr*.58,1.18)],11 if not lod else 7,
                tone(STONE,1.10),ell,.36,[(.135,.161,.16),STONE,(.34,.33,.27)])
    # Flat ruin bench takes actual cottage slab; tall retaining blocks nest into bedrock, not suspended.
    g.rings((6.85,0,-.79),[(2.86,2.80),(2.70,3.31),(2.47,3.40),(2.41,3.94),
                         (2.24,4.04),(2.22,4.48),(2.11,4.58),(2.10,4.73)],
            18 if lod==0 else 11,tone(STONE,1.28),1.49,.16,
            [( .34,.31,.25),(.32,.29,.24),(.37,.34,.27),(.33,.31,.27),
             (.40,.37,.30),(.35,.34,.27),(.44,.40,.33)])
    if not lod:
        for j in range(16):
            x=4.12+j*.35;z=-2.87+.035*(j%3)
            g.box((x,4.57,z),(.33,.17,.18),tone(STONE,1.12+.06*(j%4)),.03)
    g.box((6.80,4.74,-.75),(6.3,.22,4.45),MORTAR,.065)
    g.rings((.8,0,1.8),[(2.89,6.12),(2.82,6.42),(2.75,6.50)],28 if not lod else 18,LIMESTONE,.99,.01)

def stair(rock,timber,light,lod):
    # Each flight ends at the start of the next flight's level rest landing.
    points=STAIRS
    for idx,(a,b) in enumerate(zip(points,points[1:])):
        dx=b[0]-a[0];dz=b[2]-a[2];dist=sqrt(dx*dx+dz*dz);angle=atan2(dx,dz);dx/=dist;dz/=dist
        run=dist-.20;n=max(6,round((b[1]-a[1])/.155));width=1.48 if idx<3 else 1.34
        for i in range(n):
            t=(i+.5)/n;h=a[1]+(b[1]-a[1])*(i+1)/n
            p=(a[0]+dx*run*t,h-.17,a[2]+dz*run*t)
            rock.box(p,(width,.34,run/n+.035),tone(LIMESTONE,.72+(i%4)*.066),angle)
        rock.box((b[0],b[1]-.21,b[2]),(width+.15,.42,.76),tone(LIMESTONE,.79),angle)
        xa=a[0]+dz*(width*.53);za=a[2]-dx*(width*.53)
        xb=b[0]+dz*(width*.53);zb=b[2]-dx*(width*.53)
        timber.beam((xa,a[1]+.80,za),(xb,b[1]+.80,zb),.093,.12,WOOD)
        if not lod:timber.beam((xa,a[1]+.44,za),(xb,b[1]+.44,zb),.058,.065,WOOD)
        for j in range(4 if not lod else 3):
            t=j/(3 if not lod else 2);h=a[1]*(1-t)+b[1]*t
            timber.box((xa*(1-t)+xb*t,h+.41,za*(1-t)+zb*t),(.10,.93,.10),tone(WOOD,.83+(j%3)*.11),angle)
    for x,z in [(-2.88,-9.47),(-4.97,-5.13),(-.41,-1.75)]:
        y=.58 if z<-8 else 2.8 if z<-4 else 5.27
        timber.box((x,y+.53,z),(.13,1.09,.13),IRON)
        timber.box((x,y+1.08,z),(.27,.32,.25),IRON)
        light.box((x,y+1.11,z-.136),(.18,.19,.024),AMBER)
        light.box((x+.136,y+1.11,z),(.024,.19,.18),AMBER)

def cottage(g,glass,lod):
    x,z,y=6.8,-.75,4.85
    g.box((x,y+.11,z),(5.30,.22,3.45),tone(STONE,1.18))
    g.box((x,y+1.42,z),(4.96,2.45,3.16),WALL)
    g.box((x-1.95,y+1.39,z-.08),(.41,2.4,3.16),tone(WALL,.87))
    for s in (-1,1):
        for j in range(1,8 if not lod else 4):
            yy=y+.27+j*(.275 if not lod else .55)
            g.box((x,yy,z+s*1.589),(4.96,.036,.036),tone(WALL,.82+.074*(j%3)))
        for xx in (-2.45,2.45):
            g.box((x+xx,y+1.42,z+s*1.605),(.13,2.45,.095),tone(WALL,.69))
    # Visible pitched roof with closed underside, thick fascia and individually varied shingle seams at LOD0.
    e=y+2.72;r=y+3.95;w=2.75;d=1.88;rv=[(x-w,e,z-d),(x+w,e,z-d),(x-w,r,z),(x+w,r,z),
                                           (x-w,e,z+d),(x+w,e,z+d)]
    g.add(rv,[(0,1,3,2),(2,3,5,4),(0,2,4),(1,5,3),(0,4,5,1)],ROOF,.09)
    for side in (-1,1):
        for i in range(10 if not lod else 5):
            t=i/(10 if not lod else 5)
            yy=r+(e-r)*t+.027;zz=z+side*d*t
            g.beam((x-w,yy,zz),(x+w,yy,zz),.05,.036,tone(ROOF,.73+(i%4)*.115))
        g.beam((x-w,e,z+side*d),(x+w,e,z+side*d),.15,.10,tone(WOOD,.80))
    g.box((x+1.47,y+3.63,z+.58),(.44,1.56,.45),tone(LIMESTONE,.82))
    g.box((x+1.47,y+4.42,z+.58),(.57,.13,.58),IRON)
    g.box((x-.37,y+1.18,z-1.61),(.83,1.91,.13),tone(WOOD,1.06))
    for xx in (-1.65,1.48):
        g.box((x+xx,y+1.57,z-1.606),(.88,1.03,.10),tone(WALL,1.12))
        glass.box((x+xx,y+1.57,z-1.673),(.64,.77,.027),tone(AMBER,.86 if xx<0 else .72))
        g.box((x+xx,y+1.56,z-1.69),(.055,.83,.04),WOOD)
        g.box((x+xx,y+1.58,z-1.69),(.69,.052,.04),WOOD)
    glass.box((x+2.491,y+1.56,z-.28),(.04,.67,.87),tone(AMBER,.67))
    g.box((x-.37,y+.25,z-1.87),(1.12,.20,.47),tone(LIMESTONE,.90))

def connected_tube(mesh, centers, profile, n, season, phase=0):
    """A single sealed tube with a wind-bent axis and uneven organic cross sections."""
    points=[]
    for k,((x,y,z),(w,d)) in enumerate(zip(centers,profile)):
        # Twist the cross section per growth year: no repeated fan look from above.
        if k<len(centers)-1: v=Vector(centers[k+1])-Vector(centers[k])
        else: v=Vector(centers[k])-Vector(centers[k-1])
        axis=v.normalized()
        u=axis.cross(Vector((0,1,0)) if abs(axis.y)<.93 else Vector((0,0,1))).normalized()
        v=axis.cross(u).normalized()
        for n0 in range(n):
            ang=tau*n0/n+.16*k+phase
            ragged=1+.18*sin(3*ang+.73*k)+.11*cos(5*ang-phase)
            points.append(tuple(Vector((x,y,z))+ragged*(u*w*cos(ang)+v*d*sin(ang))))
    mesh.add(points,[tuple(reversed(range(n)))],season[0],.10)
    # The end caps above and the side walls below must share the same vertex indices.
    start=len(mesh.v)-len(points)
    for k in range(len(centers)-1):
        for j in range(n):
            i=(j+1)%n
            f=(k*n+j,(k+1)*n+j,(k+1)*n+i,k*n+i)
            mesh.f.append(tuple(start+t for t in f))
            yy=sum(points[t][1] for t in f)/4-(centers[k][1]+centers[k+1][1])*.5
            rel=.5+.5*max(-1,min(1,yy/max(.018,profile[k][1])))
            low,high=season
            pigment=tuple(lo+(hi-lo)*rel for lo,hi in zip(low,high))
            mesh.fc.append(tone(pigment,mesh.rand.uniform(.83,1.16)))
    mesh.f.append(tuple(start+(len(centers)-1)*n+j for j in range(n)))
    mesh.fc.append(season[1])


def needle_crown(mesh, pivot, heading, length, width, depth, palette, seed, sides, rings):
    """Closed rounded sprays: a low, slightly domed fan, not a pointed umbrella."""
    r=random.Random(seed)
    ax=Vector(heading).normalized()
    wing=ax.cross(Vector((0,1,0))).normalized()
    up=wing.cross(ax).normalized()
    center=Vector(pivot)
    pts=[tuple(center-ax*length)]
    point_light=[.36]
    for j in range(1,rings+1):
        theta=pi*j/(rings+1)
        radial=sin(theta)
        for m in range(sides):
            ang=tau*m/sides+.18*sin(j*.71+seed)
            rough=1+r.uniform(-.13,.13)+.095*cos(ang*3+theta*4)
            d=up*sin(ang)*depth*(1.10 if sin(ang)>0 else .79)+wing*cos(ang)*width
            pp=center-ax*(cos(theta)*length)+rough*radial*d+up*(.045*length*sin(2*theta))
            pts.append(tuple(pp))
            point_light.append(.53+.47*sin(ang))
    pts.append(tuple(center+ax*length))
    point_light.append(.56)
    faces=[]
    for i in range(sides):
        j=(i+1)%sides
        faces.append((0,1+j,1+i))
        for k in range(rings-1):
            q=1+k*sides
            faces.append((q+i,q+j,q+sides+j,q+sides+i))
        q=1+(rings-1)*sides
        faces.append((q+i,q+j,len(pts)-1))
    base=len(mesh.v);mesh.v.extend(pts)
    low,high=palette
    for face in faces:
        mesh.f.append(tuple(base+i for i in face))
        avg=sum(point_light[i] for i in face)/len(face)
        blend=min(1.0,max(0.0,avg*.87+r.uniform(-.12,.13)))
        mesh.fc.append(tuple(x+(y-x)*blend for x,y in zip(low,high)))

def planted(needles, bark, lod):
    trees=[(-8.04,2.9,1.8,3.65),(-7.7,3.4,4.1,4.65),(-5.1,4.02,4.4,3.91),
           (4.7,4.82,5.1,4.35),(8.2,3.45,4.6,3.2),(8.5,3.68,2.5,3.85),
           (10.9,1.8,.9,2.64),(9.5,3.1,-2.65,2.21),(-7.7,2.64,-3.37,2.13),
           (-4.6,4.4,6.6,3.56),(4.0,4.95,6.52,3.03),(7.34,4.5,5.6,3.27)]
    # Fir column, shore pine spread, wind-pruned pine, dry scrubby pine. The trees share prevailing
    # wind but vary at the individual leader and branch-spray scale. Ground roots do not move.
    habits=((.83,.11,.31), (1.09,.20,.27), (1.22,.30,.31), (.98,.26,.13))
    palettes=(((.041,.105,.052),(.158,.256,.080)), ((.031,.083,.045),(.121,.223,.084)),
              ((.052,.123,.053),(.218,.296,.090)), ((.031,.092,.057),(.123,.220,.125)),
              ((.047,.106,.046),(.180,.257,.082)))
    for i,(x,y,z,h) in enumerate(trees):
        r=random.Random(337771+71*i)
        spread,slant,start=habits[(i+1)%len(habits)]
        lean=h*slant*r.uniform(.78,1.13)
        cross=h*r.uniform(-.045,.06)
        stem=h*r.uniform(.029,.037)
        phase=r.uniform(0,tau)
        def trunk(t):
            curl=1.0 if t>.45 else .45
            return (x+lean*t*t+stem*.43*sin(t*5.7+phase)*curl,
                    y+h*t,z+cross*t*t+stem*.61*sin(6*t+phase))
        wood=((.078,.049,.031),(.196,.122,.067))
        fractions=(-.095,.08,.23,.39,.58,.78,.96)
        connected_tube(bark,[trunk(t) for t in fractions],
                       [(stem*s,stem*s*.87) for s in (1.36,1.15,.90,.70,.52,.30,.03)],
                       8 if not lod else 6,wood,phase)

        levels=(0,1,2,3,4,5,6) if not lod else (0,2,4,6)
        for k in levels:
            rng=random.Random(i*11579+53279+31*k)
            t=start+(0.875-start)*(k/6)
            n=(5,5,4,4,4,3,2)[k]
            sectors=range(n) if not lod else range(min(n,4))
            whorl=phase+k*1.14
            for j in sectors:
                angle=whorl+tau*j/n+rng.uniform(-.19,.19)
                d=Vector((cos(angle),0,sin(angle)))
                to_leeward=(.5+.5*d.x)
                branch_tip_len=h*(.355-.253*t)*spread*(.73+.36*to_leeward)*rng.uniform(.83,1.11)
                p0=Vector(trunk(t+rng.uniform(-.021,.018)))
                dip=h*rng.uniform(.044,.069)*(1.0-t*.31)
                p1=p0+d*(branch_tip_len*.38)+Vector((.019*h,-dip,0))
                p2=p0+d*(branch_tip_len*.88)+Vector((.038*h,-dip*.64,0))
                p3=p0+d*(branch_tip_len*1.13)+Vector((.055*h,h*.009,0))
                r0=max(.015,stem*(.52-.27*t))
                if not lod:
                    connected_tube(bark,[p0,p1,p2,p3],[(r0*s,r0*s*.72) for s in (1,.78,.36,.10)],5,wood,angle)
                else:bark.beam(p0,p2,r0*1.26,r0,wood[j%2])
                # Rounded layered crowns slope along the live branch. Short inward sprays overlap,
                # keeping consistent subject silhouettes without planar transparent layers.
                span=branch_tip_len
                top=min(.14*h,.16*span)
                foliage=palettes[(3*i+k+j)%len(palettes)]
                mid=p1.lerp(p2,.43)+Vector((0,.047*h,0))
                lead=(p3-p1).normalized()
                if not lod:
                    needle_crown(needles,mid,lead,span*.47,span*.36,top,foliage,i*1239+k*47+j,7,3)
                    for s in range(2 if k<5 else 1):
                        a=(1 if s else -1)*rng.uniform(.34,.69)
                        side=Vector((cos(angle+a),rng.uniform(.06,.20),sin(angle+a)))
                        offs=p1.lerp(p2,.30+.46*s)+side*(span*.32)+Vector((0,.021*h,0))
                        f=.84+rng.random()*.21
                        needle_crown(needles,offs,side,span*.29*f,span*.24*f,top*.81,
                                     palettes[(i+k+s)%len(palettes)],i*9823+k*573+j*39+s,6,3)
                else:
                    needle_crown(needles,mid,lead,span*.52,span*.48,top*1.17,
                                 foliage,i*1239+k*47+j,6,2)

        # Blunt living leader amid smaller needles. Rounded rather than a single tall detached cone.
        for k in range(3 if not lod else 2):
            t=.85+k*.065
            main=Vector(trunk(t))
            angle=phase+.67+k*2.01
            fuzz=Vector((.13*cos(angle),.40,.13*sin(angle)))
            needle_crown(needles,main,fuzz,h*(.089-k*.016),h*(.089-k*.015),h*(.067-k*.01),
                         palettes[(i+k+1)%len(palettes)],80*i+k,7 if not lod else 6,3 if not lod else 2)

    r=random.Random(92861)
    for i in range(41 if not lod else 17):
        t=r.random()*tau
        x=8.4*cos(t);z=6.78*sin(t)+.86
        if -3<x<3 and z<-1.2 or x>3.9 and -3<z<1.9:continue
        h=2.50+.29*sin(t*4)+r.uniform(-.31,.29)
        xx=x+r.uniform(-.66,.69);zz=z+r.uniform(-.57,.57)
        rr=r.uniform(.16,.52)
        olive= ((.086,.138,.048),(.238,.280,.093)) if i%3 else ((.071,.121,.065),(.172,.224,.093))
        # Split small windswept bushes into different-sized rounded low branches.
        for j in range(2 if not lod else 1):
            a=t+(j-.4)*1.87
            span=rr*r.uniform(.62,1.02)
            d=Vector((cos(a),.18,sin(a)))
            pos=Vector((xx,h-.04,zz))+d*(span*.43)
            needle_crown(needles,pos,d,span,span*.68,span*.34,olive,1809+i*31+j,6,2)


def tower(s,metal,glass,lod):
    x=.8;y=6.50;z=1.8;n=48 if not lod else 24
    s.rings((x,y,z),[(2.70,0),(2.70,.23),(2.43,.35),(2.30,.69)],n,tone(LIMESTONE,.82))
    # Batch the stone ashlar shaft by pigment. Slight lippage and thin geometric joints, soft beige not white paint.
    # Original LightHouse_Quest3 shaft is cream from z=2.50 to 14.50, with its
    # two LH_BrickRed bands at 5.60–8.00 and 10.10–12.25. Normalize that exact
    # material zoning onto this shaft, with an explicit mortar seam at each
    # band edge in both LODs. The custom shaft profile and silhouette stay put.
    historic_cuts=(2.50,5.60,8.00,10.10,12.25,14.50)
    course_counts=(9,7,6,6,6) if not lod else (4,4,3,3,3)
    old_brick=(.361,.073,.049)
    levels=[]
    for k,nc in enumerate(course_counts):
        lo,hi=(.70+(17.12-.70)*(historic_cuts[i]-2.50)/12.0 for i in (k,k+1))
        for j in range(nc):
            levels.append((lo+(hi-lo)*j/nc,lo+(hi-lo)*(j+1)/nc,
                           old_brick if k in (1,3) else LIMESTONE))
    m=32 if not lod else 16
    for row,(h,h2,plaster) in enumerate(levels):
        rad=2.28-(h/17.12)*.71;rt=2.28-(h2/17.12)*.71
        gap=.016 if not lod else .010
        for j in range(m):
            aa=tau*(j+.48*(row%2))/m+.0019;bb=aa+tau/m-.0038
            l=.94+.12*sin(row*.53)+s.rand.uniform(-.12,.09)
            p=[(x+R*cos(t),y+hh,z+R*sin(t)) for R,hh in
               [(rad-.055,h),(rad,h+gap),(rt,h2-gap),(rt-.055,h2)] for t in (aa,bb)]
            s.add(p,[(0,1,3,2),(2,3,5,4),(4,5,7,6),(6,7,1,0),(0,2,4,6),(1,7,5,3)],tone(plaster,l),.055)
    s.rings((x,y,z),[(2.20,.72),(1.524,17.13)],n,MORTAR)
    # Rounded drip courses, broad enough to separate the entrance and gallery from the shaft.
    porcelain=(.72,.67,.56)
    verde=(.046,.113,.104)
    brass=(.46,.243,.074)
    paint=(.335,.063,.034)
    for r,hh,ht in [(2.47,.69,.16),(2.26,3.90,.14),(1.79,16.62,.16),
                     (2.18,17.06,.23),(2.71,17.63,.28),(2.77,17.86,.10)]:
        s.rings((x,y+hh,z),[(r*.92,0),(r,ht*.25),(r,ht),(r*.95,ht+.05)],n,porcelain)
    # Stone hoods keep the glass in blue-green shade. Group all the inset frames with the existing iron.
    for h in (3.24,6.93,11.50,15.31):
        r=2.28-h/17.12*.71
        px=x+.10
        s.box((px,y+h,z-r-.018),(.74,1.18,.22),tone(porcelain,.87))
        metal.box((px,y+h,z-r-.143),(.53,.94,.058),IRON)
        glass.box((px,y+h+.02,z-r-.176),(.42,.81,.021),(.066,.14,.162))
        s.box((px,y+h-.58,z-r-.094),(.91,.131,.397),tone(porcelain,.9))
        s.box((px,y+h+.56,z-r-.08),(.89,.13,.32),porcelain)
        if not lod:
            for dh in (-.185,.135):
                metal.box((px,y+h+dh,z-r-.20),(.47,.028,.041),verde)
            metal.box((px,y+h,z-r-.206),(.028,.86,.038),verde)
            s.box((px,y+h+.62,z-r-.248),(.22,.2,.126),tone(porcelain,1.08))
    # Glazed entrance over an old green plank door, with a fanlight framed by wedge stones.
    face=z-2.28
    for side in (-1,1):
        s.box((x+side*.59,y+1.335,face),(.224,1.71,.48),tone(LIMESTONE,.78))
        s.box((x+side*.59,y+2.11,face-.045),(.316,.14,.51),porcelain)
    metal.box((x,y+1.44,face-.119),(.99,1.78,.116),tone(verde,.56))
    glass.box((x,y+2.22,face-.192),(.89,.28,.035),(.081,.161,.159))
    pieces=11 if not lod else 7
    for i in range(pieces):
        a=i*pi/pieces
        b=(i+1)*pi/pieces
        reach=.74 if i==pieces//2 else .69
        pts=[(x+r*cos(t),y+2.13+r*.61*sin(t),face+d)
             for d in (-.271,.22) for t,r in ((a,.476),(a,reach),(b,reach),(b,.476))]
        s.add(pts,[(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(0,1,5,4),(3,7,6,2)],porcelain)
    for j in range(3):
        h=.24+j*.155
        s.box((x,y+h*.5,face-.70+.236*j),(1.54-j*.08,h,.395),tone(STONE,1.07))
        s.box((x,y+h+.04,face-.73+.236*j),(1.59-j*.08,.088,.425),tone(STONE,1.46))
    if not lod:
        for i in range(6):
            metal.box((x+(i-2.5)*.144,y+1.38,face-.188),(.135,1.35,.042),tone(verde,.81+i*.075))
        for h in (.84,1.79):
            metal.box((x-.21,y+h,face-.218),(.412,.047,.034),IRON)
        metal.box((x+.3,y+1.36,face-.24),(.115,.176,.06),brass)
        for a in (-.84,0,.84):
            metal.beam((x,y+2.1,face-.225),(x+.455*sin(a),y+2.13+.30*cos(a),face-.225),.041,.035,verde)
    # The gallery needs brackets. Its dark soffit reads from the crossing as one shadow line.
    metal.rings((x,y,z),[(2.43,17.54),(2.71,17.62),(2.72,17.7)],n,verde)
    for j in range(12):
        a=j*tau/12
        def point(r,h):
            return (x+r*cos(a),y+h,z+r*sin(a))
        s.beam(point(1.58,16.52),point(2.47,17.61),.205,.228,tone(LIMESTONE,.86))
        if not lod:
            metal.beam(point(1.94,17.27),point(2.06,17.58),.116,.093,IRON)
    posts=24 if not lod else 18
    for i in range(posts):
        t=tau*i/posts;nt=tau*(i+1)/posts
        a=(x+2.57*cos(t),y+18.96,z+2.57*sin(t));b=(x+2.57*cos(nt),y+18.96,z+2.57*sin(nt))
        metal.beam(a,b,.078,.085,verde)
        metal.beam((a[0],y+18.,a[2]),a,.072,.072,IRON)
        metal.beam((a[0],y+18.43,a[2]),(b[0],y+18.43,b[2]),.044,.05,IRON)
        if not lod and i%3==0:
            metal.rings(a,[(.064,-.04),(.081,.023),(.032,.103)],6,brass)
    s.rings((x,y,z),[(1.96,17.95),(1.96,18.08),(1.64,18.38)],n,tone(LIMESTONE,.81))
    metal.rings((x,y,z),[(1.73,18.19),(1.76,18.39),(1.70,18.45)],n,verde)
    # Cool glazing catches the sky. No lamp light or active lens before the signal is earned.
    p=12
    glass.rings((x,y,z),[(1.635,18.34),(1.635,19.55),(1.635,20.01)],p,GLASS,
                layer_colors=[(.065,.128,.151),(.18,.278,.293)])
    for i in range(p):
        t=tau*i/p
        a=(x+1.655*cos(t),y+18.22,z+1.655*sin(t))
        metal.beam(a,(a[0],y+20.14,a[2]),.109,.10,IRON)
        if not lod:
            metal.beam((a[0],y+19.56,a[2]),(x+1.656*cos(t+tau/p),y+19.56,z+1.656*sin(t+tau/p)),.055,.05,verde)
    metal.rings((x,y,z),[(1.84,19.94),(2.02,20.00),(2.04,20.14),(1.85,20.17)],n,verde,
                layer_colors=[IRON,verde,brass])
    profile=[(1.96,20.13),(1.92,20.28),(1.72,20.44),(1.51,20.75),(1.08,21.17),(.58,21.44),(.18,21.60)]
    metal.rings((x,y,z),profile,n,paint,layer_colors=[tone(paint,.72),tone(paint,1.19),paint,tone(paint,1.1),paint,tone(paint,.93)])
    if not lod:
        for i in range(12):
            t=tau*i/12
            for (r,a),(rr,b) in zip(profile,profile[1:]):
                metal.beam((x+r*cos(t),y+a+.012,z+r*sin(t)),(x+rr*cos(t),y+b+.012,z+rr*sin(t)),.046,.047,tone(paint,1.35))
    metal.rings((x,y,z),[(.34,21.52),(.34,21.66),(.19,21.7),(.19,21.89),(.37,21.94),(.13,22.1)],12,verde)
    metal.rings((x,y,z),[(.07,22.04),(.035,23.05),(.026,23.22)],8,IRON)
    metal.rings((x,y+22.18,z),[(.075,0),(.161,.083),(.155,.187),(.061,.272)],10,brass)
    # A small copper weather vane. Thick forged shapes keep the silhouette stable in stereo.
    metal.beam((x-.92,y+22.76,z),(x+.92,y+22.76,z),.062,.071,verde)
    for side in (-1,1):
        metal.beam((x+.95,y+22.76,z),(x+.56,y+22.76+side*.136,z),.071,.069,verde)
        metal.beam((x-.52,y+22.76,z),(x-.94,y+22.76+side*.126,z),.097,.082,verde)
    metal.box((x-.79,y+22.76,z),(.194,.212,.071),verde)

def export(group, objects):
    for ob in bpy.context.view_layer.objects: ob.select_set(False)
    for ob in objects: ob.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    path=ROOT/(group+".fbx")
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={"MESH"},axis_forward="-Z",
        axis_up="Y",global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
        mesh_smooth_type="FACE",colors_type="LINEAR",add_leaf_bones=False)
    if "--preview" not in sys.argv:return
    for ob in objects:
        ob.hide_render=ob.name.endswith("LOD1")

def preview():
    scene=bpy.context.scene
    scene.render.engine="BLENDER_WORKBENCH"
    shade=scene.display.shading
    shade.light="STUDIO";shade.studio_light="paint.sl";shade.color_type="VERTEX"
    shade.show_shadows=True;shade.show_cavity=True;shade.cavity_type="BOTH"
    shade.show_object_outline=False;shade.studiolight_rotate_z=.40
    shade.background_type="WORLD";scene.world=bpy.data.worlds.new("Preview");scene.world.color=(.28,.35,.46)
    bpy.ops.object.camera_add(location=(24,12,-7))
    cam=bpy.context.object
    if "--foliage-preview" in sys.argv:
        cam.location=(10,32,9);tar=Vector((0,0,5.5))
    else:
        cam.location=(12,44,11.3);tar=Vector((0,0,12.8))
    cam.rotation_euler=(tar-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.lens=45
    scene.camera=cam
    scene.render.resolution_x=820;scene.render.resolution_y=900;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format="PNG"
    scene.render.filepath="/tmp/ch1-keeper-foliage-preview.png" if "--foliage-preview" in sys.argv else "/tmp/ch1-keeper-striped-preview.png" if "--tower-only" in sys.argv else "/tmp/ch1-keeper-preview.png"
    bpy.ops.render.render(write_still=True)

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    island=[];beacon=[]
    for lod in range(2):
        rg,wood,light,flora,bark=(Mesh(944),Mesh(914),Mesh(857),Mesh(664),Mesh(667))
        terrain(rg,lod);stair(rg,wood,light,lod);cottage(wood,light,lod);planted(flora,bark,lod)
        island.extend([data.finish(name+"_LOD"+str(lod)) for name,data in
           [("Keeper_LayeredRock",rg),("Keeper_CottageAndRails",wood),("Keeper_WarmFixtures",light),("Keeper_Scrub",flora),("Keeper_Bark",bark)]])
        shaft,cap,pane=(Mesh(204),Mesh(712),Mesh(663))
        tower(shaft,cap,pane,lod)
        beacon.extend([data.finish(name+"_LOD"+str(lod)) for name,data in
           [("Beacon_Limestone",shaft),("Beacon_IronAndCap",cap),("Beacon_UnlitGlass",pane)]])
    for name,objects in (("Ch1RefKeeperIsland",island),("Ch1RefKeeperTower",beacon)):
        for lod,budget in ([(0,64000),(1,23000)] if name.endswith("Island") else [(0,45000),(1,19000)]):
            objs=[ob for ob in objects if ob.name.endswith(str(lod))]
            for ob in objs: ob.data.calc_loop_triangles()
            counts=[(ob.name,len(ob.data.loop_triangles)) for ob in objs]
            total=sum(n for _,n in counts)
            assert total<=budget,counts
            print(name,"lod",lod,total,counts)
        skip_export = (name=="Ch1RefKeeperTower" and "--island-only" in sys.argv
                       or name=="Ch1RefKeeperIsland" and "--tower-only" in sys.argv)
        if not skip_export:
            export(name,objects)
        elif "--preview" in sys.argv:
            for obj in objects:
                obj.hide_render=obj.name.endswith("LOD1")
    if "--preview" in sys.argv:preview()

if __name__=="__main__":
    main()
