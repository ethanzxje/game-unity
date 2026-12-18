"""Sea1 herbarium. Edit the four orthographic Blender drawings, or regenerate them headlessly."""
from math import cos, sin, pi, tau
from pathlib import Path
from random import Random
import sys

import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from sea1_coastal_pines import ART, material, mesh_object, stage

ATLAS = ART / "textures/Sea1Slate/Sea1Tuft.png"
rng = Random(6214)
u = rng.uniform
verts, faces, colours = [], [], []


def ink(a, b, width, base, tip, bend=0., blade=False):
    """A folded leaf. Each half of the midrib catches a different amount of skylight."""
    diff = b - a
    cross = V((-diff.y, diff.x)).normalized()
    n = len(verts)
    for k, (t, w) in enumerate(((0., .74 if blade else .08), (.32, 1.), (.71, .47 if blade else .81), (1., .018))):
        p = a + t*diff + cross*(bend*sin(t*pi))
        for side, value in ((-1, .76), (0, 1.1), (1, .93)):
            x, y = p + cross*(w*width*side)
            # Gutter protects mip levels. The four equal panels occupy a 2:1 image.
            verts.append((max(.027,min(.973,x)), max(.007,min(.991,y))*2, n*.000005))
            colours.append((*(base.lerp(tip,t)*value),1.))
        if k:
            j = n + (k-1)*3
            for i in (j, j+1):
                faces.append((i,i+3,i+4,i+1))


def ray(t):
    return V((cos(t),sin(t)))


def blades():
    for i in range(24):
        x = u(.22,.8)
        h = u(.48,.94) * (1 - abs(x-.5)*.55)
        light = V((.25,.42,.142)) if i % 6 else V((.52,.46,.21))
        ink(V((x,.014)), V((.52 + 1.39*(x-.5) + u(-.13,.13),h)), u(.013,.031),
            V((.038,.085,.04)), light*u(.76,1.13), u(-.096,.06), True)


def moss():
    for i in range(300):
        a = i*2.39996
        radius = (.375 + .045*cos(5*a) + .06*sin(3*a)) * u(0,1)
        p = V((.5,.5)) + ray(a)*radius
        tint = V((.074,.133,.059)) * u(.6,1.25) * (.54+radius)
        ink(p, p + ray(a+.31)*u(.054,.134), u(.026,.068), tint*.47, tint*1.5, .018)


def herb(bloom):
    dark = V((.022,.065,.045))
    for i in range(9 if bloom else 13):
        x = .50 + .31*sin(i*2.4)
        p = V((u(.39,.61),.015))
        h = u(.55,.94) * (1-.8*abs(x-.50))
        top = V((x,h))
        green = V((.153,.304,.105)) if bloom else V((.114,.254,.154))
        warm = V((.373,.44,.14))
        ink(p, top, .008 if bloom else .013, V((.053,.042,.019)), green, .012, True)
        for j in range(6 if bloom else 10):
            t = (j+1)*(.075 if bloom else .090)
            mid = p.lerp(top,t)
            d = 1 if j%2 else -1
            reach = u(.074,.166) * (1-.64*t*t)
            light = green.lerp(warm,u(.0,.53)) * (.54 + .59*t)
            ink(mid, mid + V((d*reach, u(.058,.184))), u(.023,.046), dark, light, d*.020)
        if bloom:
            gold = V((.97,.70 if i%2 else .53,.048))
            for j in range(6):
                ink(top, top + ray(j*tau/6+i)*u(.052,.076), .023, gold*.66, gold*1.19, .007)
            ink(top - V((.023,0)), top + V((.024,.006)), .020, V((.49,.171,.008)), gold*.71)


def build():
    assert bpy.app.background
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat, nodes, vertex, output = material("Leaf pigment")
    emission = nodes.nodes.new("ShaderNodeEmission")
    nodes.links.new(vertex.outputs["Color"], emission.inputs["Color"])
    nodes.links.new(emission.outputs[0], output.inputs[0])
    for i, paint in enumerate((blades, moss, lambda: herb(True), lambda: herb(False))):
        verts.clear()
        faces.clear()
        colours.clear()
        paint()
        name = ("Bent dune grass", "Rock moss", "Golden flower drift", "Sea hebe")[i]
        ob = mesh_object(name,verts,faces,colours,mat)
        ob.location.x = i
        assert len(faces) > 100 and len(colours) == len(verts)
    s = stage((2,1,0),(2,1,5),4,1024,512,12,ATLAS)
    s.render.film_transparent = True
    s.view_settings.view_transform = "Standard"
    bpy.context.preferences.filepaths.save_version = 0
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.region_3d.view_perspective = "CAMERA"
            area.spaces.active.overlay.show_overlays = False
            area.spaces.active.shading.color_type = "VERTEX"
    bpy.ops.wm.save_as_mainfile(filepath=str(ART/"models/Sea1Herbarium.blend"),compress=True)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build()
