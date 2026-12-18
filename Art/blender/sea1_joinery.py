"""Sea1 joinery in the original local FBX frames. Metres. No colliders, pivots or gameplay sockets.

blender --background --factory-startup --python Art/blender/sea1_joinery.py
"""
from math import cos, sin, tau
from pathlib import Path
from random import Random
import sys
import bmesh
import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from solid_pier import AXES, X, Y, Z, beam, finish, EXPORT
from rowing_visuals import STOCK, stock_mesh

ASH = (.48, .46, .43)
CEDAR = (.405, .36, .31)
TAR = (.196, .205, .223)
TEAL = (.042, .118, .111)
IRON = (.078, .072, .061)
BRONZE = (.204, .152, .094)   # dull aged bronze: bright brass is for the lamp room only
COPPER = (.143, .091, .062)
LEATHER = (.11, .07, .05)   # dull brown, close to the hull, not rust
# Pigment x calmed map (about .25,.21,.17 linear) lands on the hull's linear mean (.17,.12,.08).
SOLE_LIGHT = (.272, .239, .210)
SOLE_DARK = (.252, .224, .197)
HULL_TAR = (.21, .17, .14)
HULL_ASH = (.29, .24, .20)


class Part:
    def __init__(self, site, surface, tier):
        self.name = f"Craft_{site}_{surface}_LOD{tier}"
        self.mat = bpy.data.materials.get(surface) or bpy.data.materials.new(surface)
        self.fine = tier == 0
        self.rng = Random(4662)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.tint = self.bm.loops.layers.float_color.new("Pigment")

    def plank(self, centre, dims, tone=CEDAR, bevel=.008, axes=AXES):
        # Keep the checks narrow and the grain long. Flip each cut without moving its knots between LODs.
        k = max(range(3),key=lambda i:dims[i])
        first = len(self.bm.faces)
        beam(self.bm,self.uv,self.rng,V(centre),dims,k,bevel if self.fine else 0,axes)
        self.bm.faces.ensure_lookup_table()
        along = axes[k]
        u, v = self.rng.random(), self.rng.random()
        sx = (1.46 if self.name.startswith("Craft_Hull") else 1.08) * (-1 if u < .5 else 1)
        sy = (.45 + .18*abs(u-v)) * (-1 if v < .5 else 1)
        shade = self.rng.uniform(.88,1.04)
        for i in range(first,len(self.bm.faces)):
            f = self.bm.faces[i]
            f.normal_update()
            across = max((a for a in axes if a != along), key=lambda a:abs(along.cross(a).dot(f.normal)))
            grain = along if abs(along.dot(f.normal)) < .94 else across.cross(f.normal)
            for loop in f.loops:
                p = loop.vert.co
                loop[self.uv].uv = (u + p.dot(across)*sx, v + p.dot(grain)*sy)
                loop[self.tint] = (*[q * shade for q in tone], 1)

    def brace(self, a, b, w, h, tone=CEDAR, bevel=.008):
        a,b=V(a),V(b)
        along=(b-a).normalized()
        side=along.cross(Y if abs(along.z)>.96 else Z).normalized()
        self.plank((a+b)*.5, ((b-a).length,w,h), tone, bevel, (along,side,along.cross(side)))

    def turn(self, centre, axis, rings, tone, sides=10):
        # Lathed collars, bungs and coach bolts. A dark side and a brighter rim keep small fittings legible.
        n=V(axis).normalized()
        u=n.cross(X if abs(n.z)>.8 else Z).normalized()
        v=n.cross(u)
        layers=[]
        for d,radius in rings:
            layers.append([self.bm.verts.new(V(centre)+n*d+radius*(u*cos(i*tau/sides)+v*sin(i*tau/sides)))
                           for i in range(sides)])
        def face(verts, shade):
            f=self.bm.faces.new(verts)
            for loop in f.loops:
                p=loop.vert.co
                loop[self.uv].uv=(p.dot(u)*.8,p.dot(v+n)*.8)
                loop[self.tint]=(*[q*shade for q in tone],1)
        face(layers[0][::-1],.77)
        for a,b in zip(layers,layers[1:]):
            for j in range(sides):
                face((a[j-1],a[j],b[j],b[j-1]),.93+.065*sin(j*2.3))
        face(layers[-1],1.1)

    def head(self, p, axis, r=.014, tone=BRONZE):
        self.turn(p, axis, ((-r*.55,r),(r*.52,r*.71)),tone,6 if r>.015 else 5)

    def save(self, cap):
        assert len(self.bm.faces)>0
        obj=finish(self.bm,self.name,self.mat)
        data=obj.data
        assert data.color_attributes["Pigment"] and data.uv_layers.active
        assert len(data.loop_triangles)<=cap, self.name
        assert all(tri.area>1e-11 for tri in data.loop_triangles), self.name
        return obj


def hull(wood, fittings):
    # Pigments sit near the stock hull albedo mean (.45,.38,.32) under the calmed Joinery map. Cool greys and blue
    # tar read as pale, separately lit boards at 0.5 m (art review craft3 check).
    # Narrow removable floorboards sit 13 mm proud of the stock sole, with open drainage seams.
    for i in range(-3,4):
        # The hull pinches inward at both ends of the outside pair.
        outer=abs(i)==3
        x=i*(.374/3 if outer else .1304)
        front=-.483 if outer else (-.821 if abs(i)==2 else -.84)
        tail=1.43
        # No nail heads on the boards: at 0.5-1 m they were 2-3 px dots that shimmer (art review craft2).
        wood.plank((x,(tail+front)*.5,-.087),(.082 if outer else .117,tail-front,.022),SOLE_LIGHT if abs(i)%2 else SOLE_DARK,.004)
    wood.plank((0,1.439,-.088),(.838,.031,.029),HULL_TAR,.004)
    # The removable stretcher has worn shoulders. Its feet and knees meet existing ribs, below the seat.
    wood.plank((0,-.47,-.048),(.735,.089,.064),HULL_TAR,.009)
    wood.plank((0,-.473,-.008),(.728,.086,.023),HULL_ASH,.005)
    # A bed under the stretcher and the mortised toes close the gap above the boards.
    wood.plank((0,-.47,-.071),(.758,.123,.021),(.16,.13,.11),.004)
    for side in (-1,1):
        wood.plank((side*.280,-.619,-.058),(.074,.127,.056),HULL_TAR,.005)
        # No upright knee posts at the locker: they caught the sky and read pale sage at 0.5 m (art review craft4).
        wood.brace((side*.307,-.587,-.061),(side*.333,-.84,.162),.037,.045,HULL_TAR,.005)
        fittings.head((side*.307,-.473,.004),Z,.012)
        # Inner ribs take square roves and peened copper clench nails. Keep the plain gunwale and bow clear.
        for y,x in ((-.694,.414),(-.298,.495),(.098,.525),(.494,.521),(.89,.501),(1.286,.470)):
            if wood.fine:
                n=V((-side,0,.44)).normalized()
                across=Y
                p=V((side*x,y,.12))
                fittings.plank(p,(.036,.038,.010),IRON,.002,(across,n.cross(across),n))
                fittings.head(p+n*.005,n,.009,COPPER)
    # Recessed handhold in the forward locker face. Posts and a batten read as a sawhorse (art review craft2).
    fittings.plank((0,-.852,.278),(.129,.014,.045),IRON,.004)
    if wood.fine:
        for sign in (-1,1):
            fittings.head((sign*.046,-.843,.278),Y,.008)
        fittings.turn((0,-.844,.278),Y,((0,.016),(.013,.012),(.020,.023),(.032,.019)),(.09,.06,.045),10)
    # Pitch under the drainage seams. Stop clear of the pinched bow and stern.
    for side in (-1,1):
        for i in range(3):
            start=-.483 if i==2 else (-.821 if i==1 else -.84)
            x=(i+.5)*.1304
            assert x+.011 < .415
            wood.plank((side*x,(tail+start)*.5,-.086),(.022,tail-start-.005,.007),(.052,.044,.039),.001)


def grips(m):
    # All rings are concentric with the unchanged Y axis in Unity. No extensions beyond the ash handle.
    for s,r in ((-.059,.0269),(.052,.0267),(.293,.0216),(.447,.0209)):
        m.turn((0,0,s),Z,((-.006,r-.001),(-.004,r),(.004,r),(.006,r-.001)),BRONZE,16)
    m.turn((0,0,0),Z,((.298,.0189),(.311,.0192),(.366,.0185),(.428,.0191),(.442,.0186)),LEATHER,20)
    for i in range(8):
        s=.31+.0168*i
        r=.0192+.0005*cos(i*tau/7)
        m.turn((0,0,s),Z,((-.0018,r-.00035),(0,r+.0003),(.0016,r-.00035)),(.15,.10,.07),16)
    # Two faded painted bands below each leather oarlock.
    for s,h,tone in ((-.294,.084,TEAL),(-.235,.015,(.40,.36,.30))):
        m.turn((0,0,s),Z,((-h*.5,.02385),(h*.5,.02395)),tone,18)

def landing(wood,metal):
    # WH_Dock and WH_House share a local origin, 1.20 m above the sea. Sink boots through both stone LODs.
    for y in (-6.78,-4.92):
        for x in (-2.93,-.37):
            bottom=-1.88 if y < -6 else -.95
            wood.turn((x,y,0),Z,((bottom,.120),(-.16,.118),(.022,.124)),TAR,12 if wood.fine else 8)
            metal.turn((x,y,0),Z,((-.126,.132),(-.118,.153),(.091,.153),(.101,.147)),IRON,12)
            if wood.fine:
                for z in (-.072,.045):
                    metal.head((x,y-.152,z),-Y,.022,BRONZE)
                # 135 mm radius post. Clear the timber even at the flats, and keep the lower rope clear.
                assert .151*cos(tau/24) > .135+.007
                metal.turn((x,y,1.357),Z,((-.031,.145),(-.026,.151),(.026,.151),(.031,.145)),TEAL,12)
                metal.head((x,y-.151,1.357),-Y,.012,BRONZE)
    for y in (-4.82,-4.12,-3.42):
        for x in (-2.54,-.76):
            wood.plank((x,y,-.114),(.09,.09,.32),TAR)
            metal.plank((x,y,.021),(.112,.111,.116),IRON)
    for x,y in [(-1.65,-4.96)]+[(x,y) for y in (-3.22,-.4) for x in (-3.5,-.6,1.45,3.5)]:
        wood.plank((x,y,-.197),(.234,.234,.43),TAR)
        metal.plank((x,y,.011),(.263,.263,.125),IRON)
        if wood.fine:
            metal.head((x,y-.134,.014),-Y,.021)
    # The old braces top out at 1.445 m below the 1.500 m fascia. Seat both ends in a continuous ledger.
    for y in (-3.22,-.4):
        wood.plank((0,y,1.455),(7.18,.218,.19),TAR,.013)
    for x in (-3.5,3.5):
        wood.plank((x,-1.81,1.458),(.195,2.66,.188),TAR,.011)
    for x in (-2.94,-1.15,-.03,.85,2.03,2.94):
        metal.head((x,-3.327,1.457),-Y,.024,BRONZE)
    # The landing keeps the approved finish5 deck. Overlay boards drew fine ridges in S33 (art review craft2).
    for i in range(5):
        y=-4.76+i*.31
        z=.95+.19*i
        wood.plank((-1.65,y,z-.009),(1.60,.319,.036),ASH if i%2 else CEDAR,.006)
    # Recessed green shutters flank the existing panes. Keep the door, lantern and window clear.
    for x in (-.077,3.24):
        metal.plank((x,-2.293,3.285),(.286,.081,1.79),TEAL)
        for z in (2.515,4.068):
            metal.plank((x,-2.35,z),(.303,.04,.087),(.072,.16,.146))
        if wood.fine:
            for j in range(12):
                metal.plank((x,-2.355,2.632+.12*j),(.234,.032,.082),(.061,.137,.134),.007)
    for x,y,z,w in ((1.60,-2.416,2.37,3.25),(-.8,-2.399,4.77,.93),(-1.65,-2.4,4.094,1.49)):
        wood.plank((x,y,z),(w,.212,.101),ASH,.014)
        metal.plank((x,y-.097,z+.022),(w+.026,.044,.070),TEAL,.009)
    for side in (-1,1):
        end=-.80+side*3.0
        wood.brace((-.8,-2.803,6.69),(end,-2.803,4.398),.112,.157,ASH,.015)
        metal.brace((-.8,-2.873,6.636),(end,-2.873,4.345),.035,.076,TEAL,.006)
        wood.brace((-.8+side*2.25,-2.28,4.48),(-.8+side*2.25,-2.752,4.861),.108,.119,TAR)
    wood.plank((2.84,-2.735,4.38),(1.98,.15,.13),ASH)
    metal.plank((2.84,-2.81,4.406),(1.98,.043,.068),TEAL)
    if wood.fine:
        # Brass corner fixings and the keeper's shaded porch lamp.
        for x in (-3.5,-.6,1.45,3.5):
            for z in (1.53,1.736):
                metal.head((x,-3.357,z),-Y,.032)
        for z,r in ((3.336,.104),(3.59,.126)):
            metal.turn((-2.62,-2.60,z),Z,((-.018,r),(.034,r),(.065,r*.51)),TEAL,10)
        for side in (-1,1):
            metal.plank((-2.62+side*.062,-2.663,3.47),(.012,.018,.267),IRON,.002)


def keeper_cottage(trim):
    # Match the original plaster, door and two amber panes in ch1_reference_keeper.cottage.
    x,z = -6.43,4.85
    chalk=(.63,.57,.46)
    for side in (-1,1):
        trim.plank((x+side*.474,2.404,z+1.25),(.121,.223,1.917),chalk,.016)
    trim.plank((x,2.435,z+2.221),(1.16,.265,.157),chalk,.013)
    trim.plank((x,2.506,z+2.328),(1.42,.52,.088),TEAL,.012)
    trim.plank((x,2.653,z+.35),(1.079,.238,.07),TAR,.009)
    for xx in (-5.15,-8.28):
        trim.plank((xx,2.444,z+.999),(1.047,.211,.118),chalk,.012)
        for side in (-1,1):
            trim.plank((xx+side*.513,2.393,z+1.57),(.218,.086,1.021),TEAL,.008)
            if trim.fine:
                for v in (1.193,1.942):
                    trim.plank((xx+side*.513,2.447,z+v),(.227,.05,.076),(.114,.202,.17),.004)
    # Projecting joists bear on the stone plinth at 4.63 m. The path follows the opposite side.
    for xx in (-9.10,-7.73,-6.34,-4.51):
        trim.plank((xx,2.195,4.551),(.226,1.037,.247),TAR,.013)
        if trim.fine:
            trim.brace((xx,1.83,4.373),(xx,2.51,4.635),.121,.126,TAR)
    if not trim.fine: return
    trim.plank((-6.80,2.605,z+2.607),(5.412,.107,.143),TAR,.011)
    for side in (-1,1):
        trim.brace((x+side*.487,2.442,z+1.914),(x+side*.487,2.695,z+2.292),.079,.081,TAR,.006)
    trim.head((x-.304,2.445,z+1.267),Y,.061)
    for height in (.665,1.829):
        trim.plank((x+.218,2.452,z+height),(.363,.068,.074),IRON,.006)
    # Exposed projecting rafter tails, visible when rowing past the arch.
    for dx in (-2.51,-1.94,-1.32,-.78,-.18,.41,1.19,1.74,2.39):
        trim.plank((-6.8+dx,2.465,z+2.538),(.105,.428,.141),TAR,.008)


def pier(m,home):
    length=6 if home else 10
    for row,y in enumerate((-.15,-2.95 if home else -2.60)):
        for side in (-1,1):
            x=side*1.06+.017
            tall=not home and side<0 and row==0
            for z,h in ((.736,.074),(1.06,.064),(2.37,.09)) if tall else ((.736,.074),(1.06,.064)):
                profile=((-h*.5,.116),(-h*.39,.126),(h*.39,.126),(h*.5,.116)) if m.fine else ((-h*.5,.124),(h*.5,.124))
                m.turn((x,y,z),Z,profile,IRON,12 if m.fine else 8)
                if m.fine:
                    m.head((x,y-.124,z),-Y,.014,BRONZE)
                    m.head((x,y+.124,z),Y,.014,BRONZE)
            if not tall:
                m.turn((x,y,1.19),Z,((-.038,.121),(.019,.12),(.037,.105)),TEAL,12)
                # End-grain tone: a bronze cap read as a cream knob at 8 m (art review craft4).
                m.turn((x,y,1.225),Z,((0,.057),(.008,.049)),(.20,.15,.10),10)
    if not home:
        # Protective cap and gussets on the bell gantry. Leave the bell itself free.
        m.turn((-1.042,-.15,2.75),Z,((-.07,.134),(.017,.136),(.06,.05)),TEAL)
        m.plank((-.768,-.15,2.709),(.89,.266,.075),TEAL)
        m.plank((-.774,-.15,2.746),(.945,.295,.034),COPPER)
    if not m.fine: return
    for x in (.23,.67):
        m.plank((x,.070,1.443),(.115,.13,.064),(.48,.35,.17),.009)
    # Dark runners under the lobster pot, inset to meet the slatted base and the existing deck.
    x,y,yaw=(.55,-4.75,1.65) if home else (-.55,-7.4,1.52)
    a=V((cos(yaw),sin(yaw),0))
    b=Z.cross(a)
    for side in (-1,1):
        m.plank(V((x,y,.579))+b*side*.236,(.661,.045,.054),TAR,.004,(a,b,Z))
        m.plank(V((x,y,.587))+a*side*.306,(.056,.493,.06),IRON,.004,(a,b,Z))
        # Weathered crest, brighter than the deck under it.
        m.plank(V((x,y,.838))+b*side*.027,(.622,.049,.021),TEAL if side<0 else BRONZE,.003,(a,b,Z))
    for i in range(round(length/.255)):
        y=-(i+.5)*length/round(length/.255)
        for x in (-.69,.69):
            m.head((x,y,.561),Z,.013,IRON)
    # Buckled iron bindings on the slatted fish boxes. Locations in jetty_dressing.py, deck top = .56.
    crates=((-.60,-5.20,.56,-.20),) if home else ((.55,-8.55,.56,.08),(.57,-8.5,.822,-.12),(.62,-7.95,.56,.30))
    for x,y,z,angle in crates:
        p=V((x,y,z))
        a=V((cos(angle),sin(angle),0))
        b=Z.cross(a)
        for j in (-1,1):
            m.plank(p+b*(j*.187)+Z*.232,(.563,.026,.046),TEAL,.004,(a,b,Z))
            m.plank(p+a*(j*.273)+Z*.181,(.028,.227,.041),IRON,.003,(a,b,Z))
            for k in (-1,1):
                m.head(p+b*(j*.197)+a*(k*.228)+Z*.232,j*b,.012)
        # Rounded cork floats inside the open crate.
        for i in range(3):
            m.turn(p+a*((i-1)*.14)+Z*(.13+.018*(i%2)),b,
                   ((-.127,.031),(-.080,.064),(.068,.064),(.129,.03)),COPPER if i!=1 else TEAL)


def build():
    assert bpy.app.background
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for tier in (0,1):
        for name, part in (("Hull",hull),("Landing",landing)):
            wood,metal=Part(name,"Timber",tier),Part(name,"Fittings",tier)
            part(wood,metal)
            wood.save(4300 if tier==0 else 1400)
            metal.save(5200 if tier==0 else 1900)
        trim=Part("Cottage","Fittings",tier)
        keeper_cottage(trim)
        trim.save(1900 if tier==0 else 210)
        for name in ("HomePier","BellPier"):
            hardware=Part(name,"Fittings",tier)
            pier(hardware,name=="HomePier")
            hardware.save(5600 if tier==0 else 980)
    grip=Part("Oar","Fittings",0)
    grips(grip)
    grip.save(2300)
    # Retain both endpoints, the widest section of the spoon, and the physical lock centre.
    profile=[STOCK[i] for i in (0,2,3,5,7,9,11,13,15,17,18,19,22,25,28)]
    low=stock_mesh("Craft_Oar_Ash_LOD1",profile,False,sides=10)
    assert len(low.data.loop_triangles)<350
    bpy.ops.export_scene.fbx(filepath=str(EXPORT/"Sea1Joinery.fbx"),object_types={"MESH"},axis_forward="-Z",
        axis_up="Y",apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,mesh_smooth_type="FACE",
        colors_type="LINEAR",prioritize_active_color=True,add_leaf_bones=False,bake_anim=False)


if __name__=="__main__":
    build()
