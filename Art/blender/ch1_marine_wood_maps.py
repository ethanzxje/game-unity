"""Original salt-weathered longitudinal wood; grain axis is texture V.

Run Blender background with --python to regenerate both 1024x1024 maps. Color PNG
is sRGB; Detail PNG is linear RGB8: R micro-height, G linear roughness (dry=high),
B narrow checks/dirt (recess=high). The tile is one wood surface, not a plank array:
there are no board seams or fasteners. WOOD_PREVIEW optionally writes a scratch plate.
"""
from pathlib import Path
import os
import struct
import zlib
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
TARGET=ROOT/"Assets/_Game/Art/Textures/Sea1Slate"
SIZE=1024


def ramp(a,b,n):
    f=np.clip((n-a)/(b-a),0,1)
    return f*f*(3-2*f)


def mix(a,b,t):
    return a+(b-a)*t


def tile(u,v,nx,ny,seed):
    a=np.random.default_rng(seed).random((ny,nx)).astype(np.float32)
    x=u*nx; y=v*ny
    i=np.floor(x).astype(np.int32); j=np.floor(y).astype(np.int32)
    s=ramp(0,1,x-i); t=ramp(0,1,y-j)
    i0=i%nx; i1=(i+1)%nx
    j0=j%ny; j1=(j+1)%ny
    return mix(mix(a[j0,i0],a[j0,i1],s),mix(a[j1,i0],a[j1,i1],s),t)


def around(d):
    return (d+.5)%1-.5


def png(path,arr,srgb=False):
    def chunk(code,data):
        return struct.pack(">I",len(data))+code+data+struct.pack(">I",zlib.crc32(code+data)&0xffffffff)
    h,w,c=arr.shape
    assert c==3 and arr.dtype==np.uint8
    row=arr.reshape(h,w*3)
    val=row.copy()
    val[:,3:]=row[:,3:]-row[:,:-3]
    encoded=bytearray()
    for a in val:
        encoded+=b"\x01"+a.tobytes()
    data=b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">2I5B",w,h,8,2,0,0,0))
    if srgb:
        data+=chunk(b"sRGB",b"\x00")
    data+=chunk(b"IDAT",zlib.compress(bytes(encoded),7))+chunk(b"IEND",b"")
    path.write_bytes(data)


def quantize(value):
    return np.rint(np.clip(value,0,1)*255).astype(np.uint8)


def bake():
    a=(np.arange(SIZE,dtype=np.float32)+.5)/SIZE
    u,v=np.meshgrid(a,a)
    coarse=tile(u,v,7,4,18)
    sway=tile(u,v,14,7,32)-.5
    fine=tile(u,v,137,85,192)
    fibers=tile(u,v,114,29,876)
    tiny=tile(u,v,232,124,652)
    wind=(tile(u,v,9,7,67)-.5)
    warp=u+.014*sway+.023*wind+.005*(tile(u,v,39,8,70)-.5)
    eye=np.zeros_like(u)
    circulation=eye.copy()
    knotcheck=eye.copy()
    # Off-center oval knots of different age and size; steer longitudinal fibres around them.
    for x,y,rx,ry,angle,seed in [( .24,.31,.041,.099,.15,381),
                                ( .68,.78,.029,.069,-.18,741),
                                ( .86,.10,.017,.045,.24,825)]:
        dx=around(u-x); dy=around(v-y)
        d=dx-dy*angle
        rr=np.sqrt((d/rx)**2+(dy/ry)**2)
        knot=(1-ramp(.39,1.94,rr))
        warp+=rx*.92*np.tanh(d/(rx*.46))*knot
        core=1-ramp(.055,.55,rr)
        eye=np.maximum(eye,core)
        rings=rr*(3.19+.37*(sway+.5))+.39*fibers
        bands=(.5+.5*np.cos(2*np.pi*rings))**5
        circulation=np.maximum(circulation,knot*bands*(.65+.35*tile(u,v,82,41,seed)))
        # Longitudinal splitting mostly follows knot ends, with a finer fork on one side.
        long=1-ramp(ry*.54,ry*1.79,abs(dy))
        ends=ramp(ry*.11,ry*.60,abs(dy))*long
        check=1-ramp(.00035,.0035,abs(d+.0031*(fibers-.5)+.009*dy/ry))
        fork=(1-ramp(.0006,.0025,abs(d-.0035-.015*dy/ry)))*ramp(.14,.71,dy/ry)
        knotcheck=np.maximum(knotcheck,ends*np.maximum(check,fork*.61))

    # Varied anisotropy, narrow and broad widths, irregular gaps where weather strips
    # earlywood, and fine lengthwise end checks. No repeating edge strip between boards.
    ribbon=tile(warp,v,42,9,19)
    wide=tile(warp,v,17,6,49)
    threads=tile(warp+.002*(fine-.5),v,130,32,971)
    splinters=tile(warp,v,248,63,339)
    phase=57*warp + .82*(tile(warp,v,23,6,169)-.5)+.53*(tile(warp,v,56,13,596)-.5)
    folded=np.abs((phase+.5)%1-.5)
    early=(1-ramp(.043,.29,folded))*mix(.28,1,ribbon)
    opened=1-ramp(.013,.089,folded+.016*(tiny-.5))
    dry=ramp(.29,.73,coarse*.51+wide*.25+tile(u,v,15,11,830)*.24)
    erosion=tile(warp,v,77,28,574)
    narrow=opened*ramp(.49,.85,erosion*.54+threads*.23+dry*.23)
    narrow*=ramp(.13,.39,ribbon) * (1-.78*eye)
    cracks=np.clip(np.maximum(narrow*.71,knotcheck*.74)+.17*eye+
                   .201*ramp(.58,.94,splinters*.57+fine*.28+dry*.15),0,1)

    rough=np.clip(.485+.246*dry+.13*cracks+.051*(fibers-.5)+.031*(tiny-.5),.38,.96)
    height=np.clip(.50+.062*(wide-.5)+.109*(ribbon-.5)-.079*early+
                   .076*(threads-.5)+.047*(splinters-.5)-.089*circulation-
                   .198*cracks-.075*eye,0,1)

    # Color samples in sRGB: worn oak and silvered patches, no saturation spikes.
    old=np.array([.570,.527,.462],dtype=np.float32)
    fresh=np.array([.465,.339,.220],dtype=np.float32)
    tone=mix(fresh,old,np.clip(.12+.84*dry,0,1)[:,:,None])
    signal=(.080*(wide-.5)+.096*(ribbon-.5)-.059*early+.052*(threads-.5)+
            .036*(fine-.5)+.024*(tiny-.5)-.061*circulation-.139*eye-.105*cracks)
    color=quantize(tone+signal[:,:,None]*np.array([1.,.95,.85],dtype=np.float32))
    detail=quantize(np.stack((height,rough,cracks),axis=-1))
    for name,res in [("albedo",color),("detail",detail)]:
        data=res.astype(np.float32)
        for axis in (0,1):
            seam=np.abs(np.take(data,0,axis=axis)-np.take(data,-1,axis=axis)).mean(axis=0)
            regular=np.abs(np.diff(data,axis=axis)).mean(axis=(0,1))
            assert np.all(seam<regular*2.5+.8),(name,axis,seam,regular)
            print(name,"boundary vs interior",axis,np.round(seam,2),np.round(regular,2))
        print(name,"p05/p50/p95",np.percentile(res.reshape(-1,3),[5,50,95],axis=0))
    return color,detail


def main():
    color,detail=bake()
    png(TARGET/"MarineWoodColor.png",color,True)
    png(TARGET/"MarineWoodDetail.png",detail)
    if os.getenv("WOOD_PREVIEW"):
        # Left half full-color tile; right halves roughness/checks. Preview is non-authoritative.
        low=color[::2,::2]
        rough=np.repeat(detail[::4,::2,1:2],3,axis=2)
        crack=np.repeat(detail[::4,::2,2:3],3,axis=2)
        png(Path(os.environ["WOOD_PREVIEW"]),np.hstack((low,np.vstack((rough,crack)))),True)


if __name__=="__main__":
    main()
