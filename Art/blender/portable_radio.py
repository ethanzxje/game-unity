"""The keeper's battery radio. Run with Blender -b --factory-startup --python Art/blender/portable_radio.py."""
from math import cos, sin, pi, tau
from pathlib import Path
import sys

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from weathering import save_rgba

bpy.ops.wm.read_factory_settings(use_empty=True)
ART = HERE.parent
ATLAS = ART / "textures/PortableRadio"

# The cloth, mottled bakelite, tuning scale and small fittings share one atlas.
CLOTH, SHELL, DIAL = (9, 9, 247, 247), (265, 9, 503, 247), (13, 267, 499, 373)
BRASS, BONE, RUBBER, RED, EDGE, ENAMEL = [
    (i * 85 + 10, 403, i * 85 + 75, 493) for i in range(6)]


def paint():
    rng = np.random.default_rng(1947)
    y, x = np.mgrid[:512, :512]
    noise = rng.normal(0, .023, x.shape)
    colour = np.ones((512, 512, 4))
    mask = np.zeros_like(colour)
    height = np.zeros_like(x, dtype=float)

    def area(rect, rgb, metal, polish, variation):
        a, b, c, d = rect
        block = np.s_[b:d, a:c]
        colour[block][:, :, :3] = (np.array(rgb) / 255) * (1 + variation[block][..., None])
        mask[block][:, :, 0] = metal
        mask[block][:, :, 3] = polish + noise[block]

    # Alternating over-and-under pairs of flax yarn with a darker backing visible in the gaps.
    u = np.cos(x * tau / 8 + np.sin(y * .16) * .14)
    v = np.cos(y * tau / 6 + np.sin(x * .12) * .12)
    braid = np.sin(x * pi / 8) * np.sin(y * pi / 6)
    weave = np.maximum(u - .32 * braid, v + .32 * braid)
    # The cone reads through sun-bleached cloth. Fibres stay broad enough to survive the mip chain.
    cone = np.clip((100 - np.hypot(x-124, y-129))/19, 0, 1)
    area((0, 0, 256, 256), (205, 173, 126), 0, .13, .43 * weave + noise * 1.6 - .12 - .20 * cone)
    height[:256, :256] = weave[:256, :256] * .54
    vein = np.sin(y * .21 + np.sin(x * .042 + y * .053) * 1.8 + np.cos(x * .018) * 3)
    area((256, 0, 512, 256), (134, 70, 39), 0, .43, noise + vein * .08 + np.sin(y * .056 + x * .027) * .13)
    area((0, 256, 512, 384), (245, 193, 119), .02, .46, noise - .27 * ((y-320)/64)**2)
    for i, (rgb, metal, polish) in enumerate([
        ((221, 160, 79), .78, .52), ((231, 206, 146), 0, .43), ((32, 22, 19), .04, .19),
        ((151, 47, 27), .04, .32), ((91, 55, 25), .60, .39), ((44, 77, 75), .08, .28)]):
        area((85*i, 384, 85*(i+1), 512), rgb, metal, polish, noise*1.6)

    # Fingers have rubbed through the finish at edges, exposing amber resin and oxidised metal.
    mottling = np.sin(x*.094 + np.sin(y*.12)*2) * np.sin(y*.083 + np.cos(x*.18))
    patina = np.clip(.42 + .35*mottling + 5*noise, 0, 1)
    metal = (mask[..., 0] > .55)
    colour[metal,:3] *= (1 - patina[metal,None] * np.array([.79,.58,.37]))
    oxide = np.clip((patina[metal]-.59)*3.8,0,1)
    colour[metal,:3] += oxide[:,None]*np.array([-.07,.10,.10])
    mask[metal,0] *= 1 - .78*oxide
    mask[metal,3] *= .76 - .45*oxide
    height[metal] = -.22*oxide
    # Chipped enamel along the dial surround.
    a,b,c,d = ENAMEL
    edge = np.minimum.reduce([x-a,c-x,y-b,d-y])
    wear = np.clip((patina - .38)*3 - np.maximum(edge,0)/6, 0, 1) * (edge >= -4)
    colour[..., :3] += wear[..., None] * ((.59,.39,.18) - colour[..., :3])
    mask[...,3] += wear*.13
    height -= wear*.35
    for x0,y0,x1,y1 in (SHELL, CLOTH):
        edge = np.minimum.reduce([x-x0,x1-x,y-y0,y1-y])
        zone = (edge >= -4) & (edge < 120)
        scuff = np.clip((patina-.42)*2 - np.maximum(edge,0)/24,0,1)
        patch = colour[..., :3]
        patch[zone] *= (1 - patina[zone,None]*.31)
        patch[zone] += scuff[zone,None]*np.array([.45,.35,.22])
        mask[zone,3] *= .65 + .29 * scuff[zone]
        height[zone] -= .45*scuff[zone]
    for _ in range(86):
        i,j = rng.integers(268,476),rng.integers(24,225)
        run = np.arange(rng.integers(3,26))
        scratch = (j + np.rint(run*rng.uniform(-.7,.7)).astype(int), i+run)
        colour[scratch + (slice(3),)] += (.20,.13,.07)
        height[scratch] -= .32
        mask[scratch + (3,)] *= .5
    colour[256:384,:,:3] *= (1 - .26*patina[256:384,:,None])
    np.clip(colour,0,1,out=colour)
    ink = (.21, .10, .05)
    for i in range(41):
        a = 34 + i*11
        colour[289:289 + (21 if i%5 == 0 else 10), a:a+3, :3] = ink
        colour[347:365, a:a+2, :3] = ink
    colour[283:287, 30:482, :3] = ink
    colour[343:346, 30:482, :3] = ink
    glyphs = ("75557", "26227", "71747", "71717", "55711", "74717", "74757", "71111", "75757", "75717")
    for i, label in enumerate(("54", "65", "80", "100", "125", "160")):
        for j, digit in enumerate(label):
            a = 43 + i*80 + j*16
            for row, bits in enumerate(glyphs[int(digit)][::-1]):
                for col in range(3):
                    if int(bits) & (4 >> col):
                        colour[312+row*5:317+row*5, a+col*4:a+col*4+4, :3] = ink
    colour[269:371, 307:314, :3] = (.7, .048, .019)
    dy, dx = np.gradient(height)
    n = np.stack((-dx, -dy, np.ones_like(dx)), axis=-1)
    normal = np.ones_like(colour)
    normal[..., :3] = .5 + .5 * n / np.linalg.norm(n, axis=-1, keepdims=True)
    for name, image in (("Albedo", colour), ("Normal", normal), ("MetallicSmoothness", mask)):
        save_rgba(image, str(ATLAS / f"PortableRadio_{name}.png"), data=True)


# Dimensions in mm as viewed from the front. Z is the relief toward the player.
def to_blender(x, y, z):
    return x*.001, -z*.001, y*.001


class Part:
    def __init__(self):
        self.verts, self.faces, self.uvs = [], [], []

    def solid(self, loops, rect):
        start = len(self.verts)
        sides = len(loops[0])
        for loop in loops:
            self.verts.extend(to_blender(*p) for p in loop)
        self.faces.append(tuple(reversed(range(start, start+sides))))
        for level in range(len(loops)-1):
            b = start + level*sides
            for i in range(sides):
                j = (i+1) % sides
                self.faces.append((b+i, b+j, b+j+sides, b+i+sides))
        self.faces.append(tuple(range(len(self.verts)-sides, len(self.verts))))
        self.uvs.extend([rect] * (2 + (len(loops)-1) * sides))

    def panel(self, x, y, width, h, back, front, radius, rect, bevel=0):
        rings = [(back, 0), (front, 0)]
        if bevel:
            rings = [(back, bevel), (back+bevel, 0), (front-bevel, 0), (front, bevel)]
        segments = 3 if radius >= 6 else (1 if radius else 0)
        def outline(z, inset):
            for quadrant, (sx, sy) in enumerate(((1,1), (-1,1), (-1,-1), (1,-1))):
                for k in range(segments+1):
                    a = (quadrant + k/max(1, segments))*pi/2
                    yield (x + sx*(width/2-radius) + (radius-inset)*cos(a),
                           y + sy*(h/2-radius) + (radius-inset)*sin(a), z)
        self.solid([list(outline(*ring)) for ring in rings], rect)

    def knob(self, x, y, profile, rect, knurled=False):
        steps = 32 if knurled else (16 if profile[0][1] > 4 else 10)
        def circle(z, radius):
            for i in range(steps):
                r = radius - (.68 if knurled and i%2 else 0)
                yield (x+r*cos(tau*i/steps), y+r*sin(tau*i/steps), z)
        self.solid([list(circle(*row)) for row in profile], rect)

    def commit(self, name, origin=(0, 0, 0)):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.update()
        assert not mesh.validate() and len(self.uvs) == len(mesh.polygons)
        uv = mesh.uv_layers.new(name="UVMap")
        for face, (x0, y0, x1, y1) in zip(mesh.polygons, self.uvs):
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            a, b = [(1, 2), (0, 2), (0, 1)][axis]
            points = [mesh.vertices[i].co for i in face.vertices]
            u0, v0 = min(p[a] for p in points), min(p[b] for p in points)
            du, dv = max(p[a] for p in points)-u0, max(p[b] for p in points)-v0
            assert du > 0 and dv > 0 and face.area > 0
            for loop, p in zip(face.loop_indices, points):
                uv.data[loop].uv = ((x0 + (p[a]-u0)/du*(x1-x0))/512, (y0 + (p[b]-v0)/dv*(y1-y0))/512)
        obj = bpy.data.objects.new(name, mesh)
        obj.location = to_blender(*origin)
        bpy.context.collection.objects.link(obj)
        obj.select_set(True)
        mesh.calc_loop_triangles()
        return len(mesh.loop_triangles)


paint()
body = Part()
plate = body.panel
plate(0, 60, 184, 112, -28, 26, 12, SHELL, 3)
plate(0, 60, 185, 113, -21, -20, 13, EDGE)
plate(0, 60, 177, 105, 25, 28, 10, BRASS)
plate(0, 60, 174, 102, 27, 29, 9, SHELL)
plate(-31, 60, 105, 91, 28, 31, 7, EDGE)
plate(-31, 60, 102, 88, 30, 32, 6, BRASS)
plate(-31, 60, 98, 84, 31, 32.5, 5, CLOTH)
for i in (-1, 0, 1):
    plate(-31, 60+i*21, 100, 1.4, 32, 34, 0, BONE)
# Green enamel control plate, amber scale with a red pointer, ridged volume and tuning dials.
plate(53, 60, 54, 91, 28, 31, 6, BRASS)
plate(53, 60, 51, 88, 30, 32, 5, ENAMEL)
plate(53, 87, 46, 22, 31, 33, 2, RUBBER)
# Recessed slotted fasteners and the little ivory index marks catch light at arm's length.
for xx in (33, 73):
    for yy in (22, 101):
        body.knob(xx, yy, [(31.9, 2.25), (32.8, 2.25), (33.3, 1.75)], BRASS)
        plate(xx, yy, 2.9, .55, 33, 33.45, 0, RUBBER)
for tick in range(-3,4):
    a = tick*pi/8
    plate(53+17*sin(a), 58+17*cos(a), 1.25, 1.45, 31.9, 32.6, 0, BONE)
dial = Part()
dial.panel(53, 87, 44, 19, 32, 34, 1, DIAL)
for y, r in ((58, 12), (31, 9)):
    body.knob(53, y, [(31, r+3), (33, r+3), (34, r+2)], BRASS)
    body.knob(53, y, [(34, r), (42, r), (43, r-1)], RUBBER, True)
    body.knob(53, y, [(42, r-2), (44, r-2), (45, r-3)], BONE)
    plate(53, y+.55*r, 1.45, .56*r, 44, 45.3, 0, EDGE)
for y in (57, 60, 63):
    plate(-31, y, 21-abs(y-60)*2, 2, 33.6, 35, 0, BRASS)

# Cover vents, rubber feet and folded corner shoes.
for i in range(-5, 6):
    plate(i*9, 66, 3.8, 53, -28.6, -27, 0, RUBBER)
for side in (-1, 1):
    plate(side*67, 3, 29, 6, -21, 21, 2, RUBBER)
    plate(side*81, 11, 15, 10, -22, 29.5, 4, BRASS, 1)
    plate(side*81, 11, 11, 7, 29, 29.8, 3, EDGE)
# Its local pivot moves with the actor's left thumb.
key = Part()
key.panel(0, 0, 7, 21, -6, 6, 3, RED, 1)

tris = body.commit("Cabinet") + dial.commit("TuningScale") + key.commit("PTT", (-94, 80, 1))
assert tris <= 3000, tris
print(f"Portable radio: {tris} triangles, 3 meshes")
bpy.ops.export_scene.fbx(filepath=str(ART / "models/export/PortableRadio.fbx"),
    axis_forward="-Z", axis_up="Y", global_scale=1., apply_scale_options="FBX_SCALE_ALL",
    bake_space_transform=True, object_types={"MESH"}, use_selection=True, bake_anim=False)
