"""Original Sea1 fishing harbour. Run in Blender background. Game metres (x, up, landward)."""
from math import cos, pi, sin, sqrt
from pathlib import Path
from random import Random
import os
import bpy
import bmesh
from mathutils import Vector

EXPORT = Path(__file__).resolve().parents[1] / "models/export"
TAU = 2*pi

def gamma(f):
    return f/12.92 if f<=.04045 else ((f+.055)/1.055)**2.4

def tone(s):
    return tuple(gamma(int(s[i:i+2],16)/255) for i in (0,2,4))

def mul(c,m):
    return tuple(min(1,x*m) for x in c)

def blend(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))

def rot(p, yaw):
    x,y,z = p
    c,s=cos(yaw),sin(yaw)
    return Vector((x*c+z*s,y,-x*s+z*c))

def frame(x,y,z,yaw=0):
    p=Vector((x,y,z)); angle=yaw*pi/180
    return lambda a:p+rot(a,angle)

def native(p):
    return (p[0],-p[2],p[1])

class Chunk:
    def __init__(self,timber=False):
        self.points=[];self.faces=[];self.colors=[];self.smooth=[]
        self.timber=timber;self.grain=[]

    @staticmethod
    def offsets(origin):
        # Stable board phase even if a different detail tier omits adjacent boards.
        x,y,z=(round(v*100) for v in origin)
        h=(x*73856093)^(y*19349663)^(z*83492791)
        return ((h&65535)/65536.,((h>>15)&65535)/65536.)

    def shape(self, points, faces, color, side_smooth=False, grain=None):
        n=len(self.points)
        self.points.extend(native(p) for p in points)
        if self.timber: assert grain is not None, "wood primitive has no structural grain axis"
        for i,f in enumerate(faces):
            self.faces.append(tuple(n+j for j in f))
            self.colors.append(color(i) if callable(color) else color)
            self.smooth.append(side_smooth and len(f)==4 and i<len(faces)-2)
            if self.timber:
                self.grain.append(grain(i) if callable(grain) else grain)
    def boxes(self, p, size, color, local=None):
        px,py,pz=p; a,b,c=(x*.5 for x in size)
        grid=[(px+dx*a,py+dy*b,pz+dz*c) for dx,dy,dz in
              [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        grain=None
        if self.timber:
            # Determine the axis BEFORE the house/crate transform; rotate it along with the board.
            long=max(range(3),key=lambda i:size[i])
            base=Vector(p); forward=base.copy();forward[long]+=1.
            if local:base,forward=local(base),local(forward)
            grain=(Vector(native(base)),Vector(native(forward-base)).normalized(),self.offsets(base),0.)
        self.shape([local(g) for g in grid] if local else grid,
                   [(3,2,1,0),(4,5,6,7),(1,5,4,0),(7,6,2,3),(0,4,7,3),(2,6,5,1)],color,grain=grain)
    def tube(self, rings, color, smooth=False):
        n=len(rings[0]);m=len(rings)
        faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)
               for i in range(m-1) for j in range(n)]
        faces.append(tuple(reversed(range(n))))
        faces.append(tuple((m-1)*n+j for j in range(n)))
        grain=None
        if self.timber:
            # A straight beam's endpoint vector is its grain. For a curved rope or net,
            # follow the centreline section by section with a continuous V distance.
            centers=[sum((Vector(p) for p in row),Vector((0,0,0)))/n for row in rings]
            distances=[0.]
            for a,b in zip(centers,centers[1:]):
                distances.append(distances[-1]+(b-a).length)
            offsets=self.offsets(centers[0])
            axes=[Vector(native(b-a)).normalized() for a,b in zip(centers,centers[1:])]
            def grain(i):
                k=min(m-2,i//n) if i<(m-1)*n else (0 if i==(m-1)*n else m-2)
                return (Vector(native(centers[k])),axes[k],offsets,distances[k])
        self.shape([p for row in rings for p in row],faces,color,smooth,grain)
    def beam(self,a,b,wide,deep,col,dirs=None):
        a,b=Vector(a),Vector(b);direction=(b-a).normalized()
        up=Vector((0,1,0))
        across=direction.cross(up)
        if across.length_squared<.005: across=direction.cross(Vector((0,0,1)))
        across.normalize()
        other=direction.cross(across)
        rings=[[at+across*(i*wide*.5)+other*(j*deep*.5)
                for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for at in (a,b)]
        self.tube(rings,col)
    def line(self,a,b,ra,rb,col,sides=6):
        a,b=Vector(a),Vector(b)
        d=(b-a).normalized()
        u=d.cross(Vector((0,1,0)))
        if u.length_squared<.004:u=d.cross(Vector((0,0,1)))
        u.normalize();v=d.cross(u)
        self.tube([[at+(u*cos(j*TAU/sides)+v*sin(j*TAU/sides))*r for j in range(sides)]
                    for at,r in ((a,ra),(b,rb))],col,True)
    def cable(self,pts,r,col,sides=5):
        points=list(map(Vector,pts))
        rings=[]
        for i,at in enumerate(points):
            direction=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
            u=direction.cross(Vector((0,1,0)))
            if u.length_squared<.004:u=direction.cross(Vector((0,0,1)))
            u.normalize();v=direction.cross(u)
            rings.append([at+r*(u*cos(t*TAU/sides)+v*sin(t*TAU/sides)) for t in range(sides)])
        self.tube(rings,col,True)
    def obj(self,name,material):
        m=bpy.data.meshes.new(name)
        m.from_pydata(self.points,[],self.faces);m.update()
        assert not m.validate(verbose=True,clean_customdata=False)
        bm=bmesh.new();bm.from_mesh(m)
        assert all(e.is_manifold for e in bm.edges),name
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(m);bm.free();m.update()
        pigment=m.color_attributes.new(name="Color",type="FLOAT_COLOR",domain="CORNER")
        uv=m.uv_layers.new(name="UVMap")
        for poly in m.polygons:
            poly.use_smooth=self.smooth[poly.index]
            dominant=max(range(3),key=lambda j:abs(poly.normal[j]))
            dims=[j for j in range(3) if j!=dominant]
            if self.timber:
                origin,axis,phase,at=self.grain[poly.index]
                across=poly.normal.cross(axis)
                endgrain=across.length_squared<.0076
                if endgrain:
                    # Caps are projected across the two cross-section axes, not compressed along V.
                    guide=Vector((1,0,0)) if abs(axis.x)<.88 else Vector((0,1,0))
                    across=guide.cross(axis)
                across.normalize()
                end_v=axis.cross(across) if endgrain else None
            for li in poly.loop_indices:
                p=m.vertices[m.loops[li].vertex_index].co
                if self.timber:
                    d=p-origin
                    u=phase[0]+d.dot(across)/.40
                    v=phase[1]+(d.dot(end_v)/.40 if endgrain else (d.dot(axis)+at)/2.)
                    uv.data[li].uv=(u,v)
                else:
                    uv.data[li].uv=(p[dims[0]]*.48,p[dims[1]]*.48)
                pigment.data[li].color=self.colors[poly.index]+(1.0,)
        m.materials.append(material)
        o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
        m.calc_loop_triangles()
        return o

OAK=tone("775C44")
PINE=tone("B2936D")
DARK=tone("44382D")
WET=tone("323733")
RUST=tone("775040")
IRON=tone("413F3B")
ROPE=tone("B39364")
FOAM=tone("D6CDAD")
FISH_RED=tone("983E2E")
SEA_BLUE=tone("40616F")
CREAM=tone("BC9961")
SLATE=tone("64706E")

class Hamlet:
    def __init__(self,level):
        self.hi=level==0;self.rng=Random(893194)
        self.parts={n:Chunk(timber=n=="Timber") for n in ("Timber","Roof","Iron","Glass","Skiffs")}
        self.wood=self.parts["Timber"];self.metal=self.parts["Iron"]
        self.hull=self.parts["Skiffs"];self.roof=self.parts["Roof"]
        self.glass=self.parts["Glass"]
    def joist(self,a,b,w,d=None,col=OAK,local=None):
        if local:a,b=local(a),local(b)
        return self.wood.beam(a,b,w,d or w,mul(col,self.rng.uniform(.86,1.14)))
    def pier(self,x,z,w,dep,y,side_stakes=True):
        # Planks carry load onto paired stringers, bottom transverse ties and crossed pile braces.
        step=.32 if self.hi else .64;n=round(w/step);pitch=w/n
        for j in range(n):
            dx=j*pitch-w*.5+pitch*.5
            self.wood.boxes((x+dx,y-.077,z),(pitch-.017,.154,dep+self.rng.uniform(-.045,.04)),
                            mul(OAK,self.rng.uniform(.72,1.40)))
            if self.hi and j%3==0:
                for dz in (-dep*.39,dep*.39):
                    self.metal.boxes((x+dx,y+.004,z+dz),(.035,.018,.035),IRON)
        for side in (-1,1):
            row_z=z+side*(dep*.5-.22)
            self.joist((x-w*.5,row_y:=y-.244,row_z),(x+w*.5,row_y,row_z),.23,.22,DARK)
            for i in range(0,max(2,round(w/2.6))+1):
                n_post=max(2,round(w/2.6))
                pos=x+(i/n_post-.5)*(w-.28)
                top=y+(.46 if side_stakes and side==-1 and i%2==0 else -.07)
                bot=-1.76+self.rng.uniform(-.12,.09)
                self.wood.line((pos,bot,row_z),(pos+self.rng.uniform(-.027,.027),top,row_z),
                               .151,.126,DARK,8 if self.hi else 6)
                if i<n_post and (i%2==0 or self.hi):
                    x2=x+((i+1)/n_post-.5)*(w-.28)
                    self.joist((pos,.0,row_z),(x2,y-.36,row_z),.16,.152,WET)
                if side==-1:
                    self.joist((pos,y-.45,row_z),(pos,y-.45,z+dep*.5-.22),.19,.197,DARK)
    def stairs(self,x,z0,z1,y0,y1,w,rails):
        n=max(4,round(abs(y1-y0)/.21));dz=(z1-z0)/n;dy=(y1-y0)/n
        for i in range(n):
            self.wood.boxes((x,y0+dy*(i+1)-.059,z0+dz*(i+.5)),(w,.142,abs(dz)+.053),
                           mul(PINE,self.rng.uniform(.67,1.01)))
        for side in (-1,1):
            ox=x+.40*w*side
            self.joist((ox,y0-.25,z0-.10),(ox,y1-.25,z1+.11),.19,.172,DARK)
            if not rails and side<0:continue
            for t in (0,.5,1):
                at=(ox,y0+(y1-y0)*t,z0+(z1-z0)*t)
                self.joist(at,(at[0],at[1]+.72,at[2]),.085,.10,DARK)
            self.joist((ox,y0+.72,z0),(ox,y1+.72,z1),.11,.095,PINE)
    def house(self, x,z,y,w,d,h,rise,yaw,col,roofcol,style):
        local=frame(x,y,z,yaw);oak=self.wood
        # Underfloor joists and concrete/split hardwood legs meet the individually painted board walls.
        for s in (-1,1):
            for j in (-1,1):
                at=(s*.39*w,0,j*.40*d)
                self.joist((at[0],-y-1.30,at[2]),(at[0],.05,at[2]),.26,.252,WET,local)
            self.joist((s*.36*w,-.15,-d*.52),(s*.36*w,-.15,d*.52),.23,.26,DARK,local)
            self.joist((s*.40*w,-.74,-d*.41),(s*.40*w,-.15,d*.41),.17,.15,WET,local)
        oak.boxes((0,-.030,0),(w+.18,.195,d+.17),DARK,local)
        # Boards are nominally straight but have variable tint and thin shadow seams. No large plastic single box.
        step=.205 if self.hi else .39
        for sx in (-1,1):
            n=max(5,round(d/step))
            for j in range(n):
                at=(j+.5)*d/n-d/2
                vc=mul(col,self.rng.uniform(.71,1.20))
                oak.boxes((sx*(w/2-.040),h/2,at),(.101,h-.005,d/n-.009),vc,local)
                if self.hi and self.rng.random()<.22:
                    oak.boxes((sx*(w/2+.012),self.rng.uniform(.13,.38),at),(.014,.16,d/n*.44),
                              mul(DARK,self.rng.uniform(.94,1.21)),local)
        for sz in (-1,1):
            n=max(5,round(w/step))
            for j in range(n):
                xx=(j+.5)*w/n-w/2
                height=h+rise*(1-abs(2*xx/w))
                vc=mul(col,self.rng.uniform(.73,1.21))
                oak.boxes((xx,height*.5,sz*(d/2-.040)),(w/n-.009,height-.004,.10),vc,local)
                if self.hi and self.rng.random()<.40:
                    oak.boxes((xx,self.rng.uniform(.17,.42),sz*(d*.5+.014)),(w/n*.32,.073,.012),
                              blend(vc,PINE,.44),local)
        for sx in (-1,1):
            for sz in (-1,1):
                oak.boxes((sx*w*.5,h*.5,sz*d*.5),(.095,h+.052,.109),mul(DARK,1.13),local)
                self.joist((0,h+rise+.015,sz*(d*.50+.11)),(sx*(w*.5+.075),h-.040,sz*(d*.50+.11)),
                           .111,.103,PINE,local)
        self.roofs(local,w,d,h,rise,roofcol,style)
        front=-d*.5
        if style==0:
            self.door(local,-.82,front,.02,1.61,2.02,DARK,True)
            self.window(local,1.07,1.24,front,.85,.79,True,dark_trim=True)
            self.window(local,0,h+rise*.53,front,.50,.382,False,dark_trim=False)
            self.canopy(local,-.71,1.88,front,2.20)
        elif style==3:
            self.door(local,.78,front,.021,.76,1.65,SLATE,False)
            self.window(local,-.58,1.42,front,1.08,.79,True,dark_trim=True)
            self.window(local,0,h+rise*.45,front,.63,.38,True,dark_trim=True)
        else:
            self.door(local,-w*.26,front,.02,.73,1.66,blend(col,DARK,.49),False)
            self.window(local,w*.21,1.26,front,.75,.73,style!=2,dark_trim=style!=4)
            if style in (1,4):
                self.window(local,0,h+rise*.41,front,.46,.35,True,dark_trim=True)
        if self.hi:
            # Vent hood/no fake billboard, and metal hatch rivets.
            for sx in (-1,1):
                if style in (0,1,3):
                    self.metal.boxes((sx*w*.512,h-.48,.24),(.037,.27,.48),RUST,local)
                    for j in (-1,0,1):
                        self.wood.boxes((sx*w*.527,h-.48+j*.064,.24),(.055,.025,.42),DARK,local)
        if style in (3,4):
            xx=w*.25
            self.metal.boxes((xx,h+rise*.54,.32),(.455,.98,.50),mul(roofcol,.52),local)
            self.metal.boxes((xx,h+rise*.54+.501,.32),(.56,.082,.59),IRON,local)
    def roofs(self,f,w,d,wall,rise,col,style):
        # A true capped corrugated shell, full geometry across the overhang, not a flat shader sheet.
        xext=w*.5+.28
        lens=d+.63
        pitch=.169 if self.hi else .348
        n=round(lens/pitch);knots=n*(5 if self.hi else 3)
        for s in (-1,1):
            rings=[]
            for i in range(knots+1):
                z=(i/knots-.5)*lens
                wave=(1-cos(i/knots*n*TAU))*.035*.5 if self.hi else (1-cos(i/knots*n*TAU))*.026*.5
                y_e=wall-.133; y_r=wall+rise+.077
                rings.append([f((0,y_r+wave,z)),f((s*xext,y_e+wave,z)),
                              f((s*xext,y_e-.073+wave,z)),f((0,y_r-.073+wave,z))])
            sheet=[mul(col,self.rng.uniform(.70,1.24)) for _ in range((knots+1)//(5 if self.hi else 3)+3)]
            self.roof.tube(rings, lambda i: mul(sheet[min(len(sheet)-1,i//(20 if self.hi else 12))],
                                               .70 if i%4 in (2,3) else 1.0))
            self.joist((s*xext,wall-.17,-lens*.50),(s*xext,wall-.17,lens*.50),.105,.107,DARK,f)
            for t in (-1,1):
                self.metal.beam(f((0,wall+rise+.103,lens*.501*t)),f((s*xext,wall-.09,lens*.501*t)),.092,.042,
                                mul(col,.79))
        self.metal.beam(f((0,wall+rise+.12,-lens*.5)),f((0,wall+rise+.12,lens*.5)),.15,.084,mul(col,.61))
    def window(self,f,x,cy,z,w,h,warm,dark_trim):
        trim=blend(DARK,PINE,.18 if dark_trim else .61)
        glass=tone("D99C47") if warm else tone("506263")
        for sx in (-1,1):
            for sy in (-1,1):
                at=(x+sx*w*.245,cy+sy*h*.235,z-.022)
                col=mul(glass,self.rng.uniform(.76,1.14))
                (self.glass if warm else self.metal).boxes(at,(w*.457,h*.435,.043),col,f)
        for sg in (-1,1):
            self.wood.boxes((x+sg*w*.504,cy,z-.058),(.081,h+.13,.097),trim,f)
            self.wood.boxes((x,cy+sg*h*.506,z-.059),(w+.142,.104,.102),trim,f)
        self.wood.boxes((x,cy,z-.058),(.049,h,.099),trim,f)
        self.wood.boxes((x,cy,z-.057),(w,.050,.101),trim,f)
        self.wood.boxes((x,cy-h*.558,z-.105),(w+.193,.082,.209),mul(trim,1.32),f)
    def door(self,f,x,z,y,w,h,col,double):
        for i in range(9 if double else 5):
            n=9 if double else 5
            self.wood.boxes((x+((i+.5)/n-.5)*w,y+h*.5,z-.063),(w/n-.014,h,.106),
                            mul(col,self.rng.uniform(.82,1.23)),f)
        for sg in (-1,1):
            self.wood.boxes((x+sg*(w/2+.03),y+h*.51,z-.107),(.124,h+.12,.125),DARK,f)
            self.wood.boxes((x,y+h*(.5+sg*.448),z-.117),(w+.17,.123,.121),DARK,f)
        self.joist((x-w*.452,y+.14,z-.142),(x+w*.462,y+h-.123,z-.142),.112,.095,PINE,f)
        if double:
            self.metal.boxes((x-.06,y+h*.46,z-.168),(.173,.056,.078),IRON,f)
        else:
            self.metal.boxes((x+w*.32,y+h*.48,z-.144),(.132,.059,.063),IRON,f)
    def canopy(self,f,x,y,z,w):
        a=[f((x-w*.52,y+.114,z-.034)),f((x+w*.52,y+.114,z-.034)),
           f((x+w*.52,y-.109,z-1.047)),f((x-w*.52,y-.109,z-1.047))]
        b=[v-Vector((0,.102,0)) for v in a]
        self.roof.shape(a+b,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],RUST)
        for sg in (-1,1):
            xx=x+sg*w*.411
            self.joist((xx,y+.32,z),(xx,y-.135,z-1.03),.106,.089,OAK,f)
            self.joist((xx,y-.58,z),(xx,y-.135,z-1.03),.084,.091,DARK,f)
    def net(self,x,y,z,w,h,deck):
        n=7 if self.hi else 4
        color=mul(ROPE,.71)
        # Drying rack ties into the fascia; taut top loops terminate on the timber, not in space.
        for sign in (-1,1):
            xx=x+sign*w*.515
            self.joist((xx,deck-.14,z+.146),(xx,y+.234,z+.151),.131,.113,DARK)
            self.joist((xx,deck+.05,z+.403),(xx,y-.12,z+.151),.082,.089,OAK)
        self.joist((x-w*.55,y+.229,z+.111),(x+w*.55,y+.229,z+.111),.106,.116,PINE)
        def p(i,j):
            u=i/n;v=j/n
            return (x+(u-.5)*w*(1-.215*v),y-v*h-.236*sin(pi*u),z-.153*sin(pi*u)*sin(pi*(.2+.75*v)))
        # All rope strands have actual thickness and cast no transparency overdraw.
        self.wood.cable([p(i,0) for i in range(n+1)],.029,OAK,6)
        for i in range(n+1):
            self.wood.cable([p(i,j) for j in range(n+1)],.013 if self.hi else .023,color,4)
            self.wood.cable([p(j,i) for j in range(n+1)],.013 if self.hi else .023,color,4)
        for i in (0,n):
            self.wood.line(p(i,0),(p(i,0)[0],y+.23,z+.10),.016,.015,ROPE,5)
        for i in range(1,n,2):
            px,py,pz=p(i,n)
            self.wood.boxes((px,py-.022,pz),(.07,.092,.061),DARK)
    def skiff(self,x,z,yaw,l,b,paint,accent,post):
        f=frame(x,.008,z,yaw);n=12 if self.hi else 7
        rings=[]
        for i in range(n+1):
            t=i/n;z0=l*(t-.5)
            wx=b*.5*(.15+.85*max(0,sin(pi*t))**.58)
            wx*= (1-.30*max(0,(.36-t)/.36))
            # Buff gunwale shear; profile starts pinched and rises into a slightly taller bow at local -Z.
            shear=.33+.25*(1-t)**4+.119*t**7
            keel=-.233+.249*(1-t)**5+.11*t**8
            rings.append([f((wx*a,keel+(shear-keel)*h,z0)) for a,h in
                          [(-1,1),(-.99,.67),(-.79,.28),(-.36,.027),(0,0),(.36,.027),
                           (.79,.28),(.99,.67),(1,1),(.91,.994),(.86,.68),(.68,.37),
                           (.30,.132),(0,.122),(-.30,.132),(-.68,.37),(-.86,.68),(-.91,.994)]])
        palette=[accent,paint,paint,mul(paint,.73),mul(paint,.73),paint,paint,accent,
                 DARK,OAK,OAK,PINE,PINE,PINE,PINE,OAK,OAK,DARK]
        self.hull.tube(rings,lambda i:mul(palette[i%len(palette)], self.rng.uniform(.79,1.18)),True)
        # True rim curves and open interior, interior transverse volume seats.
        for j in (0,8):
            self.hull.cable([ring[j] for ring in rings],.048,accent,6 if self.hi else 5)
        for zz,yy,xx in ((-.23,.205,.55),(.52,.261,.54)):
            self.hull.boxes((0,yy,zz),(b*xx,.077,.27),PINE,f)
        self.hull.boxes((0,.108,.03),(b*.377,.067,l*.62),DARK,f)
        for sx in (-1,1):
            for zz in (-.56,.49):
                self.hull.boxes((sx*b*.43,.366,zz),(.103,.061,.124),IRON,f)
        bow=f((0,.51,-l*.43)); stern=f((0,.40,l*.44))
        self.moor(bow,self.cleat(post[0],post[2]+.17),.125)
        self.moor(stern,self.cleat(post[0]+1.68,post[2]+.18),.165)
    def cleat(self,x,z):
        self.metal.boxes((x,1.269,z),(.283,.040,.137),IRON)
        for dx in (-.084,.084):
            self.metal.boxes((x+dx,1.321,z),(.068,.072,.069),IRON)
        self.metal.beam((x-.176,1.362,z),(x+.176,1.362,z),.056,.054,mul(IRON,1.31))
        return (x,1.365,z)
    def moor(self,a,b,sag):
        a,b=Vector(a),Vector(b)
        n=10 if self.hi else 6
        pts=[a.lerp(b,i/n)+Vector((0,-sag*sin(pi*i/n),0)) for i in range(n+1)]
        self.wood.cable(pts,.028 if self.hi else .032,ROPE,5)
    def crate(self,x,y,z,sc,yaw):
        f=frame(x,y,z,yaw)
        self.wood.boxes((0,.19*sc,0),(.63*sc,.39*sc,.47*sc),DARK,f)
        for i in (-1,0,1):
            self.wood.boxes((i*.194*sc,.398*sc,0),(.179*sc,.056*sc,.525*sc),mul(PINE,.79),f)
            for s in (-1,1):
                self.wood.boxes((i*.196*sc,.184*sc,s*.245*sc),(.171*sc,.353*sc,.046*sc),OAK,f)
        for s in (-1,1):
            self.wood.boxes((s*.259*sc,.184*sc,-.273*sc),(.063*sc,.414*sc,.048*sc),PINE,f)
    def barrel(self,x,y,z,s):
        n=11 if self.hi else 7
        ctr=(x,z)
        def r(c,h):return [(ctr[0]+s*c*cos(j*TAU/n),y+s*h,ctr[1]+s*c*sin(j*TAU/n)) for j in range(n)]
        self.wood.tube([r(.238,0),r(.269,.12),r(.306,.38),r(.275,.64),r(.243,.76)],
                       lambda i:mul(PINE,.68+.22*sin(i*3.1)))
        for h,r0 in [(.10,.271),(.59,.290)]:
            self.metal.tube([r(r0,h),r(r0,h+.051)],mul(IRON,1.36))
    def lamp(self,x,y,z):
        self.metal.beam((x,y,z+.405),(x,y,z),.059,.068,IRON)
        self.metal.beam((x,y-.194,z+.282),(x,y,z),.046,.039,RUST)
        self.metal.beam((x,y,z),(x,y-.21,z),.065,.067,IRON)
        self.metal.boxes((x,y-.216,z),(.213,.048,.179),DARK)
        self.glass.boxes((x,y-.320,z),(.147,.187,.13),tone("E8AD4B"))
        self.metal.boxes((x,y-.413,z),(.187,.055,.169),IRON)
        for s in (-1,1):
            for t in (-1,1):
                self.metal.boxes((x+s*.071,y-.322,z+t*.065),(.019,.202,.021),IRON)
    def build(self):
        # Shadow gaps between decks are intentional. The eye sees the structure working from below.
        self.pier(-2.61,-1.27,16.23,1.94,1.25)
        self.pier(-6.92,.58,7.53,2.13,1.44,False)
        self.pier(-.78,.64,7.29,2.11,1.75,False)
        self.pier(3.92,2.38,5.29,2.30,2.13)
        self.pier(-5.97,4.82,8.81,2.51,3.04,False)
        self.stairs(-9.53,1.18,3.84,1.43,3.04,1.3,True)
        self.stairs(1.99,-.53,1.43,1.25,2.13,1.19,True)
        self.stairs(-.67,-.76,1.08,1.25,1.77,1.12,False)
        self.house(-6.81,1.12,1.53,4.44,3.01,2.31,1.29,-6,FISH_RED,tone("776951"),0)
        self.house(-1.64,2.28,1.88,3.23,2.72,2.22,.96,9,CREAM,tone("65635C"),1)
        self.house(3.72,3.59,2.23,2.88,2.48,1.91,.86,-11,SLATE,tone("77786D"),2)
        self.house(-8.12,5.32,3.14,3.14,2.54,2.19,1.29,9,tone("AAA49A"),tone("706562"),3)
        self.house(-3.77,5.60,3.18,3.09,2.25,1.98,1.10,-12,tone("95624B"),tone("655A51"),4)
        self.net(-4.05,2.19,-2.24,1.82,1.20,1.25)
        self.net(4.27,2.88,1.20,1.26,.80,2.13)
        self.skiff(-5.85,-4.66,57,3.88,1.29,FOAM,FISH_RED,(-6.55,1.30,-2.27))
        self.skiff(1.92,-4.39,-69,3.52,1.21,SEA_BLUE,mul(FOAM,.85),(1.56,1.27,-2.26))
        for x,y,z in [(-8.42,1.25,-1.32),(-3.37,1.25,-1.62),(4.79,1.25,-1.39),
                      (-6.05,3.05,4.03),(.72,1.75,.48),(3.69,2.13,1.63)]:
            self.crate(x,y,z,self.rng.uniform(.73,1.20),self.rng.randint(-13,17))
        for x,y,z in [(-7.91,1.25,-1.27),(-7.30,1.25,-1.43),(-2.44,1.75,.54),(4.70,2.13,2.03)]:
            self.barrel(x,y,z,self.rng.uniform(.55,.88))
        self.lamp(-8.14,3.15,-.39);self.lamp(-1.75,3.68,.85);self.lamp(4.51,3.12,2.17)
        # A few draped pot lines and modest rail sections, without masking the sheds.
        for s in (-1,1):
            self.joist((s*.64+4.92,1.23,-1.12),(s*.64+4.92,1.94,-1.12),.135,.116,DARK)
        self.joist((4.29,1.89,-1.12),(5.56,1.89,-1.12),.123,.088,PINE)
        for i in range(4 if self.hi else 2):
            x=-4.32+i*.238;z=-1.75
            loop=[(x+.133*cos(2.0*TAU*j/14),1.306+.018*sin(j*.99),z+.162*sin(2.0*TAU*j/14))
                  for j in range(15)]
            # Open ends are offset vertically so there is no coincident closing point.
            self.wood.cable(loop,.019,ROPE,4)

def material(name,hexcolor):
    m=bpy.data.materials.new(name);m.diffuse_color=tone(hexcolor)+(1.0,)
    return m

def preview(objs,file):
    for o in bpy.context.scene.objects:
        if o.type=="MESH":o.hide_render=not o.name.endswith("_LOD0")
    scene=bpy.context.scene
    cam=bpy.data.objects.new("InspectionCamera",bpy.data.cameras.new("InspectionCamera"))
    scene.collection.objects.link(cam)
    cam.location=native((18,8,-26));toward=Vector(native((-2.0,2.0,.35)))-cam.location
    cam.rotation_euler=toward.to_track_quat("-Z","Y").to_euler()
    cam.data.lens=48;scene.camera=cam
    scene.render.engine="BLENDER_WORKBENCH"
    sh=scene.display.shading
    sh.light="STUDIO";sh.color_type="VERTEX";sh.show_cavity=True;sh.cavity_type="BOTH"
    sh.background_type="WORLD"
    if scene.world is None: scene.world=bpy.data.worlds.new("Inspection backdrop")
    scene.world.color=(.27,.37,.43)
    scene.render.resolution_x=1440;scene.render.resolution_y=900;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format="PNG";scene.render.filepath=file
    bpy.ops.render.render(write_still=True)

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat={name:material("Ch1Hamlet_"+name,color) for name,color in
         {"Timber":"987956","Roof":"797064","Iron":"514944","Glass":"E4A84A","Skiffs":"B8866B"}.items()}
    objs=[]
    for level in (0,1):
        h=Hamlet(level);h.build()
        group=[]
        for name,part in h.parts.items():
            obj=part.obj("Hamlet"+name+"_LOD"+str(level),mat[name])
            group.append(obj);objs.append(obj)
        count=sum(len(o.data.loop_triangles) for o in group)
        cap=(42000,18000)[level]
        assert count<=cap,(level,count,cap)
        coords=[vert.co for o in group for vert in o.data.vertices]
        print(f"Ch1RefHamlet LOD{level}: {count:,} triangles; "+", ".join(f"{o.name.split('_')[0]}={len(o.data.loop_triangles)}" for o in group))
        print("Blender bounds",*[f"{min(p[i] for p in coords):.3f}..{max(p[i] for p in coords):.3f}" for i in range(3)])
    for o in objs:o.select_set(True)
    file=EXPORT/"Ch1RefHamlet.fbx"
    if not os.getenv("HAMLET_PREVIEW_ONLY"):
        bpy.ops.export_scene.fbx(filepath=str(file),axis_forward="-Z",axis_up="Y",
            global_scale=1,apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
            mesh_smooth_type="FACE",object_types={"MESH"},colors_type="LINEAR",use_selection=True)
    if os.getenv("HAMLET_PREVIEW"):preview(objs,os.environ["HAMLET_PREVIEW"])

if __name__=="__main__":main()
