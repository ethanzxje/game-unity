#!/usr/bin/env python3
"""Original tileable sward-detail bake: blade density, fine relief, and soil flecks (linear RGB)."""
from pathlib import Path
import math
import random
import struct
import zlib

SIZE = 512
rng = random.Random(314087)
density = [0.0] * (SIZE * SIZE)
relief = [0.0] * (SIZE * SIZE)
humus = [0.0] * (SIZE * SIZE)

def dab(x, y, radius, a, b, d):
    """A radial, applied height/pigment stroke; the tile has wrapped positions, never seams."""
    x0, y0 = math.floor(x), math.floor(y)
    span = math.ceil(radius)
    for j in range(y0 - span, y0 + span + 1):
        for i in range(x0 - span, x0 + span + 1):
            k = 1.0 - ((i - x) ** 2 + (j - y) ** 2) / radius ** 2
            if k > 0:
                f = k * k
                index = j % SIZE * SIZE + i % SIZE
                density[index] += a * f
                relief[index] += b * f
                humus[index] += d * f

for _ in range(3600):
    x, y = rng.choices(range(SIZE), k=2)
    dab(x, y, rng.uniform(1.6, 9.4), 0.0, -.035, rng.uniform(.10, .52))
for _ in range(1760):
    x, y = rng.uniform(0, SIZE), rng.uniform(0, SIZE)
    for k in range(rng.randint(3, 7)):
        angle = rng.gauss(-.32, 1.22)
        dx, dy = math.cos(angle), math.sin(angle)
        length = rng.uniform(2.2, 10.0)
        bend = rng.uniform(-2.2, 3.3)
        pigment = rng.uniform(.09, .34)
        for j in range(8):
            t = j / 7
            bend_step = bend * t * t
            dab(x + dx * length * t - dy * bend_step, y + dy * length * t + dx * bend_step,
                1.4 - .58 * t, pigment * (.73 + .27 * t), .06 + .18 * t, 0.0)

def b(v):
    return min(255, max(0, round(v * 255)))

def chunk(code, payload):
    return struct.pack(">I", len(payload)) + code + payload + struct.pack(">I", zlib.crc32(code + payload))

def bake(path):
    pixels = bytearray()
    for y in range(SIZE):
        pixels.append(0)
        for x in range(SIZE):
            k = y * SIZE + x
            d = 1.0 - math.exp(-density[k] * 1.7)
            h = 1.0 - math.exp(-max(0.0, relief[k]) * 2.0)
            m = 1.0 - math.exp(-humus[k] * 1.44)
            pixels.extend((b(.29 + .66*d), b(.20 + .71*h), b(.11 + .81*m*(1-.39*d))))
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack(">2I5B", SIZE, SIZE, 8, 2, 0, 0, 0))
                     + chunk(b'IDAT', zlib.compress(pixels, 9)) + chunk(b'IEND', b''))

if __name__ == "__main__":
    bake(Path("Assets/_Game/Art/Textures/Sea1Slate/CoastalSwardData.png"))
