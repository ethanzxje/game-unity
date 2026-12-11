#!/usr/bin/env python3
"""Cloud mask for the sky shader (MyVrGame/SkyGradient, _CLOUDS) from the Stylized Skyboxes "Sunset" HDRI.

Usage: python3 -I tools/art/cloud_mask.py Assets/_Game/Art/Textures/Sky/Sky_Sunset.exr Assets/_Game/Art/Textures/Sky/Sky_CloudMask.png

Pure Python (no numpy): reads the 4096x2048 lat-long EXR (ZIP compression, half RGBA), writes a 2048x1024 lat-long
RGB PNG in the same layout (Unity imports it as a cubemap with the same orientation as the EXR):
  R = cloud density: the source's clouds are warm, the gaps between them blue, so density = smoothstep of the warmth
      (R - B) / luminance from -0.35 to 0.55. The painted sunset sun (measured: azimuth 2.2 deg, elevation 7 deg in
      lat-long space) is patched over within 16 deg with the mask from 40 deg further along the same latitude, so it
      does not show as a bright blob (or a disc) under other presets.
  G = local shading: log2 of luminance over a wide box blur (1/64 of the width), mapped 0.5 + 0.5 * log2 / 1.5. It
      keeps the cloud's own light and shadow but drops the sunset's large gradient, so the shader can relight it.
  Below the horizon R = 0.
"""
import math
import struct
import sys
import zlib

SUN_LON, SUN_LAT = 2.2, 7.0


def read_exr(path, step):
    d = open(path, 'rb').read()
    i = 8
    attrs = {}
    while d[i] != 0:
        j = d.index(b'\0', i)
        k = d.index(b'\0', j + 1)
        size = struct.unpack('<i', d[k + 1:k + 5])[0]
        attrs[d[i:j].decode()] = d[k + 5:k + 5 + size]
        i = k + 5 + size
    i += 1
    x0, y0, x1, y1 = struct.unpack('<4i', attrs['dataWindow'])
    W, H = x1 - x0 + 1, y1 - y0 + 1
    if attrs['compression'][0] != 3:
        raise SystemExit('expected ZIP compression (16 lines per block)')
    nb = (H + 15) // 16
    offs = struct.unpack('<%dQ' % nb, d[i:i + 8 * nb])
    img = {}
    for o in offs:
        y, sz = struct.unpack('<ii', d[o:o + 8])
        raw = bytearray(zlib.decompress(d[o + 8:o + 8 + sz]))
        for t in range(1, len(raw)):
            raw[t] = (raw[t - 1] + raw[t] - 128) & 255
        h = len(raw) // 2
        out = bytearray(len(raw))
        out[0::2] = raw[:h]
        out[1::2] = raw[h:]
        mv = memoryview(out)
        for r in range(min(16, H - y)):
            yy = y + r
            if yy % step:
                continue
            base = r * W * 2 * 4
            ch = [struct.unpack('<%de' % W, mv[base + c * W * 2:base + (c + 1) * W * 2])[::step] for c in range(4)]
            img[yy // step] = (ch[3], ch[2], ch[1])  # channels are stored A, B, G, R
    return [img[k] for k in range(H // step)], W // step, H // step


def write_png(path, w, h, rows):
    raw = b''.join(b'\0' + bytes(r) for r in rows)

    def chunk(t, data):
        c = struct.pack('>I', len(data)) + t + data
        return c + struct.pack('>I', zlib.crc32(t + data) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    open(path, 'wb').write(png)


def ss(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def main(src, dst):
    rows, w, h = read_exr(src, 2)
    sl, se = math.radians(SUN_LON), math.radians(SUN_LAT)
    sun = (math.cos(se) * math.cos(sl), math.sin(se), math.cos(se) * math.sin(sl))
    L = [[0.0] * w for _ in range(h)]
    D = [[0.0] * w for _ in range(h)]
    for y in range(h):
        lat = (0.5 - (y + 0.5) / h) * math.pi
        R, G, B = rows[y]
        for x in range(w):
            lum = 0.2126 * R[x] + 0.7152 * G[x] + 0.0722 * B[x]
            L[y][x] = lum
            if lat <= 0:
                continue
            dens = ss(-0.35, 0.55, (R[x] - B[x]) / max(lum, 1e-3))
            lon = (x + 0.5) / w * 2 * math.pi
            dv = (math.cos(lat) * math.cos(lon), math.sin(lat), math.cos(lat) * math.sin(lon))
            ang = math.degrees(math.acos(max(-1.0, min(1.0, sum(a * b for a, b in zip(dv, sun))))))
            D[y][x] = dens
    r = w // 64
    S = [[0.0] * (w + 1) for _ in range(h + 1)]
    for y in range(h):
        acc = 0.0
        for x in range(w):
            acc += L[y][x]
            S[y + 1][x + 1] = S[y][x + 1] + acc
    out = []
    for y in range(h):
        row = bytearray(w * 3)
        y0, y1 = max(0, y - r), min(h, y + r + 1)
        for x in range(w):
            x0, x1 = max(0, x - r), min(w, x + r + 1)
            blur = (S[y1][x1] - S[y0][x1] - S[y1][x0] + S[y0][x0]) / ((y1 - y0) * (x1 - x0))
            sh = 0.5 + 0.5 * math.log(max(L[y][x], 1e-4) / max(blur, 1e-4), 2) / 1.5
            row[x * 3] = int(255 * D[y][x] + 0.5)
            row[x * 3 + 1] = int(255 * min(max(sh, 0.0), 1.0) + 0.5)
        out.append(row)
    # Patch over the painted sunset sun: inside 16 deg of it, blend in the mask from 40 deg further along the same
    # latitude (real cloud structure, so the patch does not read as a disc under other presets).
    shift = int(w * 40.0 / 360.0)
    for y in range(h):
        lat = (0.5 - (y + 0.5) / h) * math.pi
        if lat <= 0:
            continue
        for x in range(w):
            lon = (x + 0.5) / w * 2 * math.pi
            dv = (math.cos(lat) * math.cos(lon), math.sin(lat), math.cos(lat) * math.sin(lon))
            ang = math.degrees(math.acos(max(-1.0, min(1.0, sum(a * b for a, b in zip(dv, sun))))))
            if ang >= 16.0:
                continue
            k = ss(6.0, 16.0, ang)
            src = out[y][((x + shift) % w) * 3:((x + shift) % w) * 3 + 2]
            for c in range(2):
                out[y][x * 3 + c] = int(src[c] * (1 - k) + out[y][x * 3 + c] * k + 0.5)
    write_png(dst, w, h, out)
    print('wrote %s (%dx%d)' % (dst, w, h))


if __name__ == '__main__':
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
