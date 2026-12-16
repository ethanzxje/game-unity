"""Isolated Keeper coastal thrift and leaf accents; no Unity or production output.

Run Blender --background --factory-startup --python-exit-code 1 --python this_file.py.
Original geometric botanical styling from growth habit (not copied assets):
https://www.rhs.org.uk/plants/1597/armeria-maritima/details
Blossoms/CoastalLeaves are opaque both LODs, identity transforms in Keeper metres.
UV0 is (x,z) local metres; Pigment float RGBA in linear, alpha 1.
"""
from math import sin,cos,tau,sqrt
from pathlib import Path
from random import Random
import runpy

import bpy
import bmesh
from mathutils import Vector

root=Path(__file__).resolve().parents[2]
out=root/"Builds/sea1-keeper-flora-prototype"
exp=root/"Art/models/export"
derive=runpy.run_path(str(Path(__file__).with_name("ch1_reference_keeper_groundcover.py")))
Ground=derive["Ground"]
Mesh=derive["Mesh"]
bcoord=derive["bx"]
clearance=derive["clearance"]
P="Ch1RefKeeperFloraPrototype_"

# Compact seed pockets beside the path or over the shoulder's bedding. The center
# is only a search guide; every plant root belongs to both exported terrain LODs.
# x z rX rZ rosettes. Uneven colonies deliberately separated by bare grass and rock.
POCKETS=(
    (-6.37,-4.36,.33,.48,6),
    (-5.61,-3.25,.41,.38,5),
    (.34,-5.47,.47,.61,6),
    (2.21,-4.65,.41,.41,8),
    (4.17,-4.93,.27,.37,5),
)
UP=Vector((0,1,0))
STEM=(.102,.151,.042)
LEAF=(.130,.215,.063)
SAGE=(.117,.184,.107)
STRAW=(.271,.287,.107)
FLOWERS=((.42,.166,.224),(.51,.268,.337),(.37,.154,.248),(.61,.412,.431),(.36,.212,.292))

def add(mesh,points,faces,colors):
    ii=[mesh.vertex(p,(*c,1.)) for p,c in zip(points,colors)]
    mesh.f.extend(tuple(ii[k] for k in f) for f in faces)

def mix(a,b,t):
    return tuple(i+(j-i)*t for i,j in zip(a,b))

def shade(c,m):
    return tuple(i*m for i in c)

def ring_mesh(mesh,rings,n,phase,peak=None):
    # Horizontal ring section; side-on joins stay opaque and connected.
    pts=[];col=[]
    for j,(center,radius,pigment,wobble) in enumerate(rings):
        for i in range(n):
            yaw=phase+tau*i/n
            r=radius*(1+wobble*sin(3*yaw+.6*j))
            rise=0 if wobble==0 else .27*radius*wobble*sin(5*yaw+.77*j)
            pt=center+Vector((r*cos(yaw),rise,r*sin(yaw)))
            pts.append(pt);col.append(shade(pigment,.91+.11*sin(yaw*3+j)))
    faces=[tuple(reversed(range(n)))]
    for j in range(len(rings)-1):
        for k in range(n):
            k2=(k+1)%n
            faces.append((j*n+k,j*n+k2,(j+1)*n+k2,(j+1)*n+k))
    start=(len(rings)-1)*n
    if peak:
        p,c=peak
        pts.append(p);col.append(c)
        faces.extend((start+k,start+(k+1)%n,len(pts)-1) for k in range(n))
    else:
        faces.append(tuple(start+k for k in range(n)))
    add(mesh,pts,faces,col)

def flower(mesh,base,head,hue,width,tilt,r,lod):
    lean=head-base
    # Chromatic bark variation at the stem's root is very subdued, avoiding bright stalks.
    stalk=.0018+r.uniform(0,.00115)
    sides=3 if lod else 4
    stem=[(base,stalk,shade(STEM,.77),0.)]
    if not lod:
        stem.append((base+lean*.51+Vector((-.001,0.,.002)),stalk*.85,STEM,0.))
    stem.append((head,stalk*.65,shade(STEM,.93),0.))
    ring_mesh(mesh,stem,sides,r.uniform(0,tau))
    ph=r.uniform(0,tau)
    n=5 if lod else 7
    rhead=width
    shape=[
        (head-UP*rhead*.17,rhead*.32,mix(STEM,hue,.28),.08),
        (head+UP*rhead*.20,rhead*.65,shade(hue,.80),.24),
        (head+UP*rhead*.54+tilt*.18,rhead,shade(hue,.97),.30),
        (head+UP*rhead*.95+tilt*.25,rhead*.59,mix(hue,(.65,.42,.46),.31),.29),
    ]
    if lod:shape=[shape[0],shape[2],shape[3]]
    ring_mesh(mesh,shape,n,ph,peak=(head+UP*rhead*1.14+tilt*.27,shade(hue,1.05)))
    if not lod:
        # Tiny tight angular cups around the higher dome, varying with development.
        # They break the silhouette but look like a three-dimensional flowerhead
        # rather than dots hovering separately.
        for k in range(r.randint(4,5)):
            th=ph+k*tau/5+r.uniform(-.23,.23)
            dr=rhead*r.uniform(.42,.78)
            a=head+Vector((dr*cos(th),rhead*r.uniform(.78,1.05),dr*sin(th)))+tilt*.23
            q=rhead*r.uniform(.26,.38)
            corolla=mix(hue,(.72,.51,.53),r.uniform(.16,.58))
            pts=[a-UP*q*.40,a+UP*q*.27]
            pigments=[shade(hue,.77),shade(hue,.91)]
            for j in range(5):
                t=th+j*tau/5
                pts.append(a+Vector((q*cos(t),q*(.54+.14*sin(j*2.6)),q*sin(t))))
                pigments.append(shade(corolla,.86+.16*sin(j*3.1+th)))
            fs=[f for j in range(5) for f in
                ((0,j+2,(j+1)%5+2),(1,(j+1)%5+2,j+2))]
            add(mesh,pts,fs,pigments)

def leaf(mesh,base,angle,length,height,w,color,lod):
    dir=Vector((cos(angle),0,sin(angle)))
    side=Vector((-dir.z,0,dir.x))
    tip=base+dir*length+UP*height
    pts=[];col=[]
    for t,wide in (((.0,.24),(.56,1.)) if lod else ((.0,.24),(.42,.94),(.77,1.))):
        core=base+dir*(length*t)+UP*(height*sin(t*2.05)/sin(2.05))
        across=side*w*wide*.51
        rib=UP*w*.17*wide
        pts.extend((core-across,core+across,core+rib))
        col.extend((shade(color,.78+t*.23),shade(color,.87+t*.2),mix(color,STRAW,t*.22)))
    pts.append(tip);col.append(mix(color,STRAW,.26))
    n=(len(pts)-1)//3
    fs=[(0,2,1)]
    for j in range(n-1):
        for k in range(3):
            fs.append((j*3+k,j*3+(k+1)%3,(j+1)*3+(k+1)%3,(j+1)*3+k))
    last=(n-1)*3
    fs.extend((last+k,last+(k+1)%3,len(pts)-1) for k in range(3))
    add(mesh,pts,fs,col)

def supported(rocks,sods,x,z,s=0.):
    if clearance(x,z)<.22+s:
        return None
    r=[g.at(x,z) for g in rocks]; t=[g.at(x,z) for g in sods]
    if not all(r) or not all(t):
        return None
    if any(rr[1].y<.52 or rr[0]<1.15 or not .010<ss[0]-rr[0]<.071 for rr,ss in zip(r,t)):
        return None
    if abs(t[0][0]-t[1][0])>.31:
        return None
    return [p[0] for p in t]

def colony(rocks,sods):
    plants=[]
    for i,(cx,cz,a,b,n) in enumerate(POCKETS):
        r=Random(62518+709*i)
        pocket=[]
        for attempt in range(400):
            if len(pocket)>=n:break
            th=r.uniform(0,tau);rad=sqrt(r.random())
            x=cx+a*cos(th)*rad;z=cz+b*sin(th)*rad
            if any((x-axx)**2+(z-azz)**2<.11**2 for axx,azz,_,_ in pocket):continue
            heights=supported(rocks,sods,x,z)
            if heights is None:continue
            pocket.append((x,z,heights,r.randrange(2**31)))
        print("FLORA POCKET",i,"count",len(pocket),"mean",
              [round(sum(v[k] for v in pocket)/len(pocket),3) for k in (0,1)] if pocket else [])
        if len(pocket)>=3:plants.extend(pocket)
    return plants

def produce(ground,plants,lod):
    blossoms=Mesh();leaves=Mesh()
    stems=foliage=0
    for index,(x,z,bottom,key) in enumerate(plants):
        if lod and index%5==3:continue
        r=Random(key)
        # Height stays about 7–24 cm after Keeper's authored vertical import scale.
        scale=r.uniform(.82,1.09)
        hue=r.choice(FLOWERS)
        phase=r.uniform(0,tau)
        n=r.randint(3,6)
        # Keep the same staggered tallest stem across LODs.
        for i in range(n):
            spin=r.uniform(-.40,.40)+phase+i*tau/n
            offset=r.uniform(.028,.099)*scale
            dx,dz=cos(spin)*offset,sin(spin)*offset
            hs=ground.at(x+dx,z+dz)
            h=(.053+.072*r.random())*scale
            radius=r.uniform(.009,.015)*scale
            bend=Vector((.012+.012*sin(spin),0.,.007+.014*cos(spin)))*scale
            subkey=r.randrange(2**31)
            if lod and i%3==2:continue
            if not hs or abs(hs[0]-bottom[lod])>.13 or clearance(x+dx,z+dz)<.17:
                continue
            base=Vector((x+dx,hs[0]-.023,z+dz))
            tip=base+UP*(h+.021)+bend
            flower(blossoms,base,tip,hue,radius,bend,Random(subkey),lod)
            stems+=1
        color=mix(LEAF,SAGE,r.uniform(.10,.88))
        root=Vector((x,bottom[lod]-.015,z))
        # Tidy basal leaves with sharp rib and slender golden new growth. A few
        # larger maritime oval leaves enrich the grass where it joins the rock.
        for k in range(10 if not lod else 6):
            yaw=phase+k*2.399963+r.uniform(-.29,.29)
            length=r.uniform(.033,.106)*scale
            height=r.uniform(.025,.069)*scale
            width=r.uniform(.007,.019)*scale
            leaf(leaves,root,yaw,length,height,width,shade(color,r.uniform(.82,1.17)),lod)
            foliage+=1
        if index%4 in (1,2):
            for i in range(5 if not lod else 3):
                yaw=phase+i*2.399963+r.uniform(-.35,.31)
                leaf(leaves,root,yaw,r.uniform(.060,.125),r.uniform(.022,.050),
                     r.uniform(.017,.028),mix(SAGE,STRAW,r.uniform(.10,.30)),lod)
                foliage+=1
    print("FLORA GEOMETRY",lod,stems,"flower heads",foliage,"rosette leaves")
    return blossoms,leaves

def save_assets(rocks,sods,plants,original):
    result=[]
    for lod in range(2):
        meshes=produce(sods[lod],plants,lod)
        for mesh,part in zip(meshes,("Blossoms","CoastalLeaves")):
            ob=mesh.finish(P+part+"_LOD"+str(lod),True)
            material=bpy.data.materials.get(part) or bpy.data.materials.new(part)
            material.diffuse_color=(*(FLOWERS[1] if part=="Blossoms" else LEAF),1)
            ob.data.materials[0]=material
            bm=bmesh.new();bm.from_mesh(ob.data)
            assert all(e.is_manifold for e in bm.edges),part
            assert all(f.calc_area()>1.e-8 for f in bm.faces),(part,lod)
            bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
            bm.to_mesh(ob.data);bm.free()
            ob.data.calc_loop_triangles()
            print("FLORA MESH",ob.name,len(ob.data.loop_triangles))
            result.append(ob)
    for obj in original:obj.select_set(False)
    for obj in result:obj.select_set(True)
    bpy.context.view_layer.objects.active=result[0]
    bpy.ops.export_scene.fbx(filepath=str(out/"Ch1RefKeeperFloraPrototype.fbx"),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",global_scale=1,
        apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,
        mesh_smooth_type="FACE",colors_type="LINEAR",add_leaf_bones=False)
    return result

def stills(original,result,plants):
    all_mesh=original+result
    for ob in all_mesh:
        ob.hide_render=ob.name.endswith("LOD1")
        a=next(iter(ob.data.color_attributes),None)
        if a:ob.data.color_attributes.active_color=a
    s=bpy.context.scene
    s.render.engine="BLENDER_WORKBENCH"
    d=s.display.shading
    d.light="STUDIO";d.color_type="VERTEX";d.show_shadows=False;d.show_specular_highlight=False
    d.show_cavity=True;d.cavity_type="WORLD";d.cavity_ridge_factor=.45;d.cavity_valley_factor=.51
    d.background_type="WORLD"
    s.world=bpy.data.worlds.new("Coastal QA")
    s.world.color=(.30,.43,.61)
    s.view_settings.view_transform="Standard"
    s.view_settings.exposure=.53
    bpy.ops.mesh.primitive_plane_add(size=220,location=(0,0,-.028))
    water=bpy.context.object
    a=water.data.color_attributes.new(name="Preview water",type="FLOAT_COLOR",domain="POINT")
    for v in a.data:v.color=(.031,.115,.147,1.)
    bpy.ops.object.camera_add()
    cam=bpy.context.object;s.camera=cam
    s.render.resolution_x=1280;s.render.resolution_y=720;s.render.resolution_percentage=100
    s.render.image_settings.file_format="PNG"
    near=min(plants,key=lambda item:(item[0]-2.23)**2+(item[1]+4.66)**2)
    x,z,b,_=near
    y=b[0]
    for name,start,aim,lens in (
        ("context",(2.05,4.10,-9.75),(.44,3.55,-4.53),33),
        ("close",(x+.62,y+.40,z-.92),(x,y+.12,z),47),
        ("habitat",(6.0,4.25,-14.5),(-1.2,3.55,-4.1),44),
    ):
        cam.location=bcoord(start)
        cam.rotation_euler=(Vector(bcoord(aim))-cam.location).to_track_quat("-Z","Y").to_euler()
        cam.data.lens=lens
        s.render.filepath=str(out/(name+".png"))
        bpy.ops.render.render(write_still=True)

def main():
    out.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name in ("Ch1RefKeeperIsland.fbx","Ch1RefKeeperGroundcover.fbx"):
        bpy.ops.import_scene.fbx(filepath=str(exp/name),colors_type="LINEAR")
    original=list(bpy.data.objects)
    rocks=[Ground("Keeper_LayeredRock_LOD"+str(i)) for i in range(2)]
    sods=[Ground("Ch1RefKeeperGroundcover_CoastalTurf_LOD"+str(i)) for i in range(2)]
    plants=colony(rocks,sods)
    assert len(plants)>=19,len(plants)
    result=save_assets(rocks,sods,plants,original)
    stills(original,result,plants)

if __name__=="__main__":
    main()
