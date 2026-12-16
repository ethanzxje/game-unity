"""Rebuild the original CoastalBeddingData.png without reference images or plugins.

Blender --background --factory-startup --python Art/blender/ch1_coastal_bedding_data.py
Top down PNG scanlines; repeat in both axes. Linear RGB8, no gamma/ICC chunk.
R: relative height/bedding (high = exposed ribs and faces).
G: fissure/chip cavity coverage (high = dark recess).
B: mineral/weathering potential (low = cool slate, >0.63 = sparing patina).
Set BEDDING_PREVIEW to an absolute scratch PNG path for the four-panel material inspection.
"""
from pathlib import Path
import os
import struct
import zlib
import numpy as np

SIZE = 1024
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/_Game/Art/Textures/Sea1Slate/CoastalBeddingData.png"


def ramp(a, b, x):
    t = np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)


def lerp(a,b,t):
    return a+(b-a)*t


def field(u,v,nx,ny,seed):
    rng=np.random.default_rng(seed)
    samples=rng.random((ny,nx)).astype(np.float32)
    x=u*nx; y=v*ny
    ix=np.floor(x).astype(np.int32); iy=np.floor(y).astype(np.int32)
    fx=ramp(0,1,x-ix); fy=ramp(0,1,y-iy)
    x0=ix%nx; x1=(ix+1)%nx
    y0=iy%ny; y1=(iy+1)%ny
    return lerp(lerp(samples[y0,x0],samples[y0,x1],fx),
                lerp(samples[y1,x0],samples[y1,x1],fx),fy)


def fault(u,v,nx,ny,seed):
    # Periodic staggered seed lattice, warped before this probe. Distances are allowed to
    # cross the torus seam. Separating nearest sites gives fractures instead of painted dots.
    rng=np.random.default_rng(seed)
    jiggle=rng.random((ny,nx,2)).astype(np.float32)*.78+.11
    grades=rng.random((ny,nx)).astype(np.float32)
    x=u*nx; y=v*ny
    ix=np.floor(x).astype(np.int32); iy=np.floor(y).astype(np.int32)
    best=np.full(x.shape,100.,dtype=np.float32)
    second=best.copy()
    face=np.zeros(x.shape,dtype=np.float32)
    for j in range(-1,2):
        for i in range(-1,2):
            xi=ix+i; yi=iy+j
            vertex=jiggle[yi%ny,xi%nx]
            distance=(xi+vertex[:,:,0]-x)**2+(yi+vertex[:,:,1]-y)**2
            wins=distance<best
            second=np.where(wins,best,np.minimum(second,distance))
            best=np.minimum(best,distance)
            face=np.where(wins,grades[yi%ny,xi%nx],face)
    edge=np.maximum(0,np.sqrt(second)-np.sqrt(best))
    return edge,face


def chunk(marker,data):
    return struct.pack(">I",len(data))+marker+data+struct.pack(">I",zlib.crc32(marker+data)&0xffffffff)


def png(path,pixels):
    h,w,channels=pixels.shape
    assert channels==3 and pixels.dtype==np.uint8
    # Sub filter compresses coherent data, without adding a display transfer curve.
    row=pixels.reshape(h,w*3)
    delta=row.copy()
    delta[:,3:]=row[:,3:]-row[:,:-3]
    scan=bytearray()
    for piece in delta:
        scan.extend(b"\x01")
        scan.extend(piece.tobytes())
    header=struct.pack(">2I5B",w,h,8,2,0,0,0)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+
                     chunk(b"IDAT",zlib.compress(bytes(scan),8))+chunk(b"IEND",b""))


def bake():
    grid=(np.arange(SIZE,dtype=np.float32)+.5)/SIZE
    u,v=np.meshgrid(grid,grid)
    curl=(field(u,v,4,5,347)-.5)
    tear=(field(u,v,12,11,1207)-.5)
    coast=(field(u,v,4,8,419)-.5)
    # Strongly anisotropic bedding, but bend it, let packets terminate, and disrupt it
    # with independent oblique fault blocks. The field itself is periodic.
    shards=field(u,v,57,69,842)-.5
    wx=u+.061*curl+.019*tear+.0062*shards
    wy=v+.082*coast+.024*tear+.015*(field(u,v,24,20,54)-.5)+.0071*shards
    ribs,grain_face=fault(wx,wy,5,19,48)
    angle=wy+.18*np.sin(2*np.pi*wx)+.021*curl
    slab,block=fault(wx,angle,8,7,196)
    local=field(wx,wy,19,43,129)
    ash=field(u,v,54,64,377)
    flakes=field(u,v,128,143,706)
    chip=field(wx,wy,36,56,171)
    shutter=field(wx,wy,9,21,593)
    shelf=field(wx,wy,3,13,521)
    mineral=field(u+.015*tear,v+.026*curl,5,10,663)

    # Narrow uneven fault lines, intermittent deeply chipped beds, sparse pits spread
    # over chosen rock faces. Not every bedding seam becomes a continuous black stripe.
    faults=field(wx,wy,13,15,301)
    split=ramp(.36,.75,.57*faults+.29*local+.14*ash)
    main=(1-ramp(.006,.063+.046*local,slab))*lerp(.075,.91,split)
    litcuts=(1-ramp(.006,.062+.107*chip,ribs))*ramp(.31,.73,shutter)*lerp(.63,1,ash)
    hair=(1-ramp(.003,.031,slab))*.29*split*ramp(.34,.70,flakes)
    pit=ramp(.59,.87,chip+(.5-slab)*.19)*ramp(.37,.82,local)*.72
    fissure=np.clip(np.maximum(main+hair*.50,litcuts*.90)+pit*.72,0,1)

    ledge=ramp(.021,.24+.16*shutter,ribs)
    plate=ramp(.037,.27,slab)
    joints=lerp(grain_face,block,.32)
    height=np.clip(.332+.225*ledge+.104*plate+.154*(joints-.5)+.109*(shelf-.5)+
                   .096*(local-.5)+.096*(ash-.5)+.051*(flakes-.5)-.267*fissure,0,1)

    # Disconnected patches, especially along sheltered ledges; avoid bright yellow dots.
    patina=ramp(.46,.82,mineral*.66+shelf*.24+chip*.10)
    patina*=.45+.55*ramp(.18,.65,ledge)
    mineral_class=np.clip(.18+.455*patina+.133*field(wx,wy,11,13,522)+.093*(ash-.5)-
                           .157*fissure+.074*ramp(.13,.87,height),0,1)
    out=np.rint(np.clip(np.stack((height,fissure,mineral_class),axis=-1),0,1)*255).astype(np.uint8)
    for axis in (0,1):
        inner=np.abs(np.diff(out.astype(np.float32),axis=axis)).mean(axis=(0,1))
        outer=np.abs(np.take(out,-1,axis=axis).astype(np.float32)-np.take(out,0,axis=axis)).mean(axis=0)
        assert np.all(outer<inner*2.6+.7),(axis,inner,outer)
        print("edge/interior delta axis",axis,np.round(outer,2),np.round(inner,2))
    print("channel p01/median/p95/max",np.percentile(out.reshape(-1,3),[1,50,95,100],axis=0))
    return out


def preview(path,out):
    raw=out.astype(np.float32)/255
    h,c,m=raw[:,:,0],raw[:,:,1],raw[:,:,2]
    nx=-1.35*(np.roll(h,-1,1)-np.roll(h,1,1))
    ny=-1.35*(np.roll(h,-1,0)-np.roll(h,1,0))
    n=1/np.sqrt(1+nx*nx+ny*ny)
    sun=np.maximum(0,n*(.78+nx*.41-ny*.47))
    value=(.65+.35*sun)*(.65+.45*h)*(1-.52*c)
    base=lerp(np.array([.45,.53,.58])[None,None,:],np.array([.58,.60,.46])[None,None,:],ramp(.53,.76,m)[:,:,None])
    rgb=np.rint(np.clip(base*value[:,:,None]*255,0,255)).astype(np.uint8)
    gray=[np.repeat(out[:,:,i:i+1],3,axis=2) for i in range(3)]
    png(path,np.vstack((np.hstack((rgb[::2,::2],gray[0][::2,::2])),
                        np.hstack((gray[1][::2,::2],gray[2][::2,::2])))))


def main():
    rgb=bake()
    png(OUT,rgb)
    if os.getenv("BEDDING_PREVIEW"):
        preview(Path(os.environ["BEDDING_PREVIEW"]),rgb)
    print("CoastalBedding",OUT,rgb.shape,OUT.stat().st_size)


if __name__=="__main__":
    main()
