"""Original visual-only Sea1 bow dressing. Metres; exported FBX root targets Unity Boat/Visual.

No transforms, bindings, meshes, materials or colliders of the donor boat are changed.
The gunwale profile is a measured fit, not an extracted mesh. The separate solid iron
sockets stop below the existing moving leather collar. The radio stays at (+.25,.4911,.92).
Blender --background --factory-startup --python Art/blender/ch1_reference_boat_details.py
"""
from math import cos, sin, tau, pi, sqrt, copysign
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / "models/export"
# Longitudinal position, inside and outside edges, top Y. Authored fit against the stock
# RowBoatEdit1 hull with the BoatBuilder +.081 m lift. Last raw stem and transom stay stock.
RAIL = [
    (-1.46,.544,.609,.562),(-1.4,.544,.610,.558),(-1.3,.556,.622,.552),
    (-1.2,.566,.634,.546),(-1.0,.588,.654,.537),(-.8,.606,.672,.529),
    (-.6,.620,.686,.524),(-.4,.628,.696,.520),(-.2,.632,.698,.518),
    (-.064,.632,.698,.5171),(-.058,.632,.698,.518),(-.046,.630,.698,.5418),
    (-.035,.630,.698,.5425),(.093,.630,.698,.5425),(.104,.623,.691,.520),
    (.12,.622,.689,.519),(.2,.616,.682,.5206),(.3,.604,.670,.5238),
    (.4,.590,.656,.5279),(.5,.572,.640,.5330),(.6,.554,.620,.5391),
    (.7,.530,.598,.5462),(.8,.504,.572,.5543),(.9,.474,.544,.5633),
    (1.,.442,.512,.5734),(1.1,.404,.476,.5845),(1.2,.362,.434,.5966),
    (1.3,.314,.388,.6097),(1.4,.260,.336,.6238),(1.5,.198,.278,.6390),
    (1.56,.156,.238,.6486),(1.62,.108,.194,.6586),(1.655,.092,.164,.6647),
]
BLUE=(.057,.245,.210)
DEEP=(.031,.151,.138)
SUN=(.124,.343,.281)
WOOD=(.197,.104,.049)
IRON=(.087,.084,.079)
EDGE=(.247,.231,.196)
OCHRE=(.155,.072,.030)
FIBRE=(.401,.263,.129)

def blend(a,b,t):
    t=max(0.0,min(1.0,t))
    return tuple(x+(y-x)*t for x,y in zip(a,b))

def gain(a,f):
    return tuple(max(0.0,min(1.0,x*f)) for x in a)

def xyz(x,y,z):
    # Existing pier and boat round-trip mirrors X going Blender -> Unity. Pre-flip X.
    return (-x,-z,y)

class Mesh:
    def __init__(self):
        self.v=[]; self.faces=[]; self.colors=[]; self.uv=[]

    def tube(self,rings):
        """Each ring has world coordinates, linear pigment and UV. Rings remain true solid geometry."""
        offset=len(self.v)
        sides=len(rings[0])
        for ring in rings:
            for p,c,uv in ring:
                self.v.append(xyz(*p))
                self.colors.append((*c,1.))
                self.uv.append(uv)
        for k in range(len(rings)-1):
            for j in range(sides):
                a=offset+k*sides+j
                b=offset+k*sides+(j+1)%sides
                self.faces.append((a,b,b+sides,a+sides))
        self.faces.append(tuple(offset+j for j in reversed(range(sides))))
        a=offset+(len(rings)-1)*sides
        self.faces.append(tuple(a+j for j in range(sides)))

    def make(self,name):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.v,[],self.faces)
        bm=bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        assert all(e.is_manifold for e in bm.edges),name
        assert all(f.calc_area()>1e-8 for f in bm.faces),name
        bm.to_mesh(me); bm.free()
        color=me.color_attributes.new(name="CoastalPigment",type="FLOAT_COLOR",domain="CORNER")
        uv=me.uv_layers.new(name="Grain")
        for f in me.polygons:
            f.use_smooth=len(f.vertices)==4
            coords=[self.uv[me.loops[j].vertex_index] for j in f.loop_indices]
            seam=f.use_smooth and max(v for u,v in coords)-min(v for u,v in coords)>.55
            for j,(u,v) in zip(f.loop_indices,coords):
                color.data[j].color=self.colors[me.loops[j].vertex_index]
                uv.data[j].uv=(u,v+1 if seam and v<.5 else v)
        ob=bpy.data.objects.new(name,me)
        bpy.context.collection.objects.link(ob)
        me.calc_loop_triangles()
        print(name,len(me.loop_triangles),"tris",flush=True)
        return ob,len(me.loop_triangles)

def top_rail(detail):
    out=Mesh()
    z_values=[]
    for a,b in zip(RAIL,RAIL[1:]):
        n=max(1,int((b[0]-a[0])/detail+.4))
        for i in range(n):
            z_values.append(tuple(x+(y-x)*i/n for x,y in zip(a,b)))
    z_values.append(RAIL[-1])
    for side in (1,-1):
        rings=[]
        for z,x_in,x_out,y in z_values:
            p=(z+1.46)/3.115
            # Retain soft wood seen at stem, and feather paint loss at hard rub edges.
            scuff=.5+.27*sin(z*7.3+.4*side)+.23*sin(z*14.7-1.1*side)
            chip=.50+.24*sin(z*42.1+side)+.18*sin(z*17.3-.7)+.092*cos(z*73.1)
            long_patch=max(0.,(scuff-.75)*1.9)
            deck=blend(BLUE,SUN,.27+.32*scuff)
            loss=max(long_patch,max(0.,chip-.54)*3.85)
            inner_edge=blend(DEEP,WOOD,loss*.88)
            polished=blend(deck,WOOD,loss)
            worn_top=blend(deck,WOOD,loss*.76)
            outer=blend(blend(BLUE,DEEP,.35),WOOD,max(.04,loss*.75))
            # Narrower toward the ends, with a paint-return rather than plaquey square slab.
            e=max(0.,min(1.,(z+1.46)*10,(1.655-z)*10))
            yl=y
            coords=[
                # inward lower edge, upward chamfer, upper painted cap and exterior return
                (x_in-.004,yl-.022*e-.003,inner_edge),
                (x_in-.008,yl-.005,inner_edge),
                (x_in+.003,yl+.0045,polished),
                (x_out-.008,yl+.0040,worn_top),
                (x_out+.0035,yl-.004,outer),
                (x_out+.0050,yl-.024*e-.004,blend(outer,DEEP,.17)),
                (x_out-.004,yl-.027*e-.005,DEEP),
                (x_in+.005,yl-.025*e-.005,DEEP),
            ]
            # Slight longitudinal/marine grain; old wood appears at most exposed radius.
            rings.append([((side*x,h,z),gain(c,.90+.15*scuff+.035*sin(z*83+k*.8)),
                           (p*7,k/len(coords))) for k,(x,h,c) in enumerate(coords)])
        out.tube(rings)
    return out

def curve(a,b,c,d,t):
    u=1-t
    return a*u**3+b*(3*u*u*t)+c*(3*u*t*t)+d*t**3

def rope_profile(z):
    # Three planks at 0.4911, 0.5017 and 0.5134 m; apparent cap tangent spans the
    # interrupted plank gaps exactly as a stiff line bridging them would.
    return .4911+.089*(z-.92)

def make_rope(n,sides):
    end=pi+.28
    num=2.65
    raw=[]
    for i in range(370):
        u=i/369
        ang=end-tau*num*(1-u)
        r=.059+u*.097+.004*sin(ang*2+.30)
        x=-.228+r*cos(ang)+.007*sin(ang+.8)
        z=1.060+.86*r*sin(ang)+.005*cos(ang*2.0)
        y=rope_profile(z)+.0138+.0016*sin(ang*1.6)+.001*cos(ang*.7)
        raw.append(Vector((x,y,z)))
    a=raw[-1]
    b=Vector((a.x+.009,a.y+.015,a.z-.076))
    c=Vector((-.169,.551,.922))
    d=Vector((.031,rope_profile(.982)+.014,.982))
    for i in range(1,120):
        # Outside free end crosses back over the near wraps. Late sky lighting pulls
        # out the two actual layers of rope without adding any explicit shadow decal.
        u=i/119
        p=curve(a,b,c,d,u)
        p.y+=.030*sin(pi*u)**1.7
        raw.append(p)
    dist=[0.]
    for a,b in zip(raw,raw[1:]):
        dist.append(dist[-1]+(b-a).length)
    length=dist[-1]
    ring_pts=[]
    k=1
    for j in range(n):
        s=j*length/(n-1)
        while k<len(dist)-1 and dist[k]<s:k+=1
        ring_pts.append(raw[k-1].lerp(raw[k],(s-dist[k-1])/(dist[k]-dist[k-1])))
    rings=[]
    for j,p in enumerate(ring_pts):
        t=(ring_pts[min(n-1,j+1)]-ring_pts[max(0,j-1)]).normalized()
        a=Vector((0,1,0)).cross(t).normalized()
        b=t.cross(a).normalized()
        s=j*length/(n-1)
        # Geometric three-strand lay plus periodic pigment, not three separate helical
        # meshes or fine geometry which shimmers on Quest. Stock fibre radius ~14–15mm.
        lay=tau*s/.098
        end_trim=min(1.,s/.026,(length-s)/.024)
        loops=[]
        for h in range(sides):
            theta=tau*h/sides
            strand=cos(3*theta-lay)
            r=(.0141+.0031*strand-.00045*cos(6*theta-2*lay))*(0.67+.33*end_trim)
            q=p+a*(r*cos(theta))+b*(r*sin(theta)*.96)
            dry=.89+.105*sin(s*7.1+1.4)+.055*cos(s*22.4)
            shade=dry*(.94+.29*strand+.065*sin(theta))+.027*sin(theta*2-lay)
            wood=blend(FIBRE,(.636,.449,.251),.46+.11*sin(s*3.6))
            if end_trim<.8:
                wood=blend(wood,(.244,.116,.042),.24*(1-end_trim))
            loops.append((q,gain(wood,shade),(s/.42,h/sides)))
        rings.append(loops)
    out=Mesh()
    out.tube(rings)
    return out

def radial(m,cx,cz,rows,sides,octagon=False):
    rings=[]
    for j,(y,wx,wz,col) in enumerate(rows):
        ring=[]
        for i in range(sides):
            a=tau*i/sides+pi/sides
            c,s=cos(a),sin(a)
            if octagon:
                c,s=copysign(sqrt(abs(c)),c),copysign(sqrt(abs(s)),s)
            tone=blend(col,OCHRE,.25*max(0.,sin(i*2.7+j*.8)))
            ring.append(((cx+c*wx,y,cz+s*wz),gain(tone,.93+.11*cos(i*1.7)),
                        (j/(len(rows)-1),i/sides)))
        rings.append(ring)
    m.tube(rings)

def make_iron(detail):
    m=Mesh()
    n=12 if detail else 8
    for cx in (+.665,-.665):
        pz=.034
        # Worn dark socket set into the hull's existing raised lock-block. Outer
        # metal stays below the moving shaft, so the old leather collar is untouched.
        radial(m,cx,pz,[(.539,.028,.075,IRON),(.541,.031,.078,IRON),(.546,.030,.076,EDGE),
                        (.548,.027,.071,IRON)],n,True)
        radial(m,cx,pz,[(.547,.029,.024,IRON),(.550,.028,.023,EDGE),
                         (.551,.022,.018,IRON),(.549,.014,.012,IRON)],n)
        for z in (pz-.053,pz+.056):
            radial(m,cx,z,[(.546,.007,.007,IRON),(.5485,.007,.007,EDGE),
                            (.552,.0050,.0050,EDGE),(.553,.0025,.0025,IRON)],8 if detail else 6)
    return m

def export(first):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    entries=(
        ("RefBoat_Gunwale",top_rail(.045 if first else .092)),
        ("RefBoat_Hemp",make_rope(122 if first else 52,9 if first else 7)),
        ("RefBoat_Iron",make_iron(first)),
    )
    count=0
    for name,mesh in entries:
        _,tris=mesh.make(name)
        count+=tris
    assert count<=(5000 if first else 2600),count
    path=OUT/("Ch1RefBoatDressing.fbx" if first else "Ch1RefBoatDressingLOD1.fbx")
    bpy.ops.export_scene.fbx(filepath=str(path),axis_forward="-Z",axis_up="Y",global_scale=1,
                             apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
                             mesh_smooth_type="FACE",object_types={"MESH"},colors_type="LINEAR")
    print(path.name,count,"triangles total",flush=True)

if __name__=="__main__":
    export(True)
    export(False)
