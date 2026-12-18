"""Sea1 original coastal pines. Blender 5.3, offline, --background --factory-startup --python this_file.
The orthographic ink render is the coverage atlas. The editable model and the game export share all geometry.
"""
from pathlib import Path
from math import cos, pi, sin, tau
from random import Random
import sys

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ART = Path(__file__).resolve().parents[1]
OUT = ART / "models/export"
ATLAS = ART / "textures/Sea1Slate/PineSprays.png"
BLEND = ART / "models/Sea1Pines.blend"
UP = Vector((0, 0, 1))


def colour(mesh, values):
    layer = mesh.color_attributes.new(name="CoastalAlbedo", type="FLOAT_COLOR", domain="POINT")
    layer.data.foreach_set("color", [v for c in values for v in c])
    mesh.color_attributes.active_color = layer


def mesh_object(name, verts, faces, shades, material):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    assert not data.validate(), name
    data.update()
    colour(data, shades)
    data.materials.append(material)
    ob = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(ob)
    return ob


def material(name):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    graph = mat.node_tree
    graph.nodes.clear()
    vertex = graph.nodes.new("ShaderNodeVertexColor")
    vertex.layer_name = "CoastalAlbedo"
    vertex.location = (-500, -100)
    return mat, graph, vertex, graph.nodes.new("ShaderNodeOutputMaterial")


def stage(center, eye, span, w, h, samples, path):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = samples
    s.cycles.use_denoising = False
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA"
    s.render.filepath = str(path)
    bpy.ops.object.camera_add(location=eye)
    camera = bpy.context.object
    camera.rotation_euler = (Vector(center) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = span
    s.camera = camera
    return s


def ink_atlas():
    """Draw four different brush silhouettes in Blender. Use full-colour pigment under the alpha mask."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts, faces, shades = [], [], []
    rng = Random(8483)
    u = rng.uniform

    def stroke(a, b, width, start, finish, bend):
        t = b - a
        v = Vector((-t.y, t.x)).normalized()
        top = len(verts)
        for k, (f, w) in enumerate(((0, .21), (.29, 1), (.66, .71), (1, .035))):
            for side in (-1, 1):
                p = a + t * f + v * (sin(pi*f) * bend + side * width * w)
                p.x = .5 + (p.x - .5) * .854
                assert .005 < p.x < .995 and 0 < p.y < 1, (p.x, p.y)
                verts.append(((col + p.x)*.5, (row + p.y)*.5, top * .000001))
                rgb = start.lerp(finish, f) * (1 if side > 0 else .83)
                shades.append((*rgb, 1))
            if k:
                i = top + (k - 1) * 2
                faces.append((i, i+2, i+3, i+1))

    for tile in range(4):
        col, row = tile % 2, tile // 2
        hue = Vector(((.56,.71,.35), (.46,.65,.33), (.40,.59,.40), (.69,.72,.36))[tile])
        bark = Vector((.18, .18, .094))
        lean = (-.065, .118, .005, -.13)[tile]
        base = Vector((.50, .015))
        def axis(t):
            return base + Vector((lean*t*t + .027*sin(t*4), .83*t))
        stroke(base, axis(1), .024, bark, hue*.6, lean*.2)
        for i in range(17):
            f = .035 + .049 * i
            sign = -1 if i % 2 == 0 else 1
            start = axis(f)
            reach = (.224 + .125*sin(f*pi)) * (1-f**3) * u(.78, 1.09)
            shoot = Vector((sign*reach, u(.13,.25) * (1-f*.5)))
            end = start + shoot
            shade = u(.61, .92)
            stroke(start, end, .015, bark, hue * shade, .02*sign)
            for j in range(12):
                s = j / 11
                p = start + shoot * s
                heading = (shoot.normalized() + Vector((u(-.58,.46), u(-.6,1.8)))).normalized()
                q = p + heading*u(.073, .164)
                grain = shade * u(.85,1.25)
                stroke(p, q, u(.011,.025), hue * (.39 + .23*s), hue * grain, u(-.014,.02))
        for i in range(23):
            p = axis(u(.56,.97))
            stroke(p, p + Vector((u(-.13,.135), u(.083,.158))), u(.009,.022), hue*.53, hue*u(.82,1.36), -.012)
    mat, graph, vertex, output = material("Spray pigment")
    emission = graph.nodes.new("ShaderNodeEmission")
    graph.links.new(vertex.outputs["Color"], emission.inputs["Color"])
    graph.links.new(emission.outputs[0], output.inputs[0])
    mesh_object("Sea pine ink", verts, faces, shades, mat)
    s = stage((.5,.5,0),(.5,.5,3),1,1024,1024,8,ATLAS)
    s.render.film_transparent = True
    s.view_settings.view_transform = "Standard"
    bpy.ops.render.render(write_still=True)

def preview_materials():
    atlas = bpy.data.images.load(str(ATLAS))
    atlas.pack()
    result = []
    for name in ("Sea pine bark", "Sunlit evergreen"):
        mat, graph, vertex, output = material(name)
        bsdf = graph.nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.location = (0, 50)
        output.location = (300, 50)
        bsdf.inputs["Roughness"].default_value = .87
        bsdf.inputs["Specular IOR Level"].default_value = .18
        pig = vertex.outputs["Color"]
        if name == "Sunlit evergreen":
            image = graph.nodes.new("ShaderNodeTexImage")
            image.image = atlas
            image.location = (-650, 220)
            mul = graph.nodes.new("ShaderNodeMixRGB")
            mul.blend_type = "MULTIPLY"
            mul.inputs[0].default_value = 1
            mul.location = (-275, 110)
            graph.links.new(pig, mul.inputs[1])
            graph.links.new(image.outputs["Color"], mul.inputs[2])
            mask = graph.nodes.new("ShaderNodeMath")
            mask.operation = "GREATER_THAN"
            mask.inputs[1].default_value = .44
            mask.location = (-256,-138)
            graph.links.new(image.outputs["Alpha"], mask.inputs[0])
            graph.links.new(mask.outputs[0], bsdf.inputs["Alpha"])
            bsdf.inputs["Emission Strength"].default_value = .23
            pig = mul.outputs[0]
        graph.links.new(pig, bsdf.inputs["Base Color"])
        graph.links.new(pig, bsdf.inputs["Emission Color"])
        graph.links.new(bsdf.outputs[0], output.inputs[0])
        result.append(mat)
    return result


class Part:
    def __init__(self):
        self.pts, self.faces, self.dye, self.uv = [], [], [], []

    def add(self, p, rgb, uv):
        self.pts.append(tuple(p))
        self.dye.append((*rgb, 1.0))
        self.uv.append(uv)

    def finish(self, name, mat):
        obj = mesh_object(name, self.pts, self.faces, self.dye, mat)
        data = obj.data
        uv = data.uv_layers.new(name="UVMap")
        uv.data.foreach_set("uv", [a for loop in data.loops for a in self.uv[loop.vertex_index]])
        for face in data.polygons:
            face.use_smooth = True
        data.calc_loop_triangles()
        assert all(tri.area > 1e-10 for tri in data.loop_triangles), name
        return len(data.loop_triangles)


def limb(wood, path, radii, sides, rng, sun=1.0):
    """Tapered, ridged timber. Transport the radial frame through successive bends."""
    first = len(wood.pts)
    guide = (path[1] - path[0]).orthogonal().normalized()
    ribs = [rng.uniform(.83, 1.12) for _ in range(sides)]
    for i, pos in enumerate(path):
        direction = (path[min(len(path)-1, i+1)] - path[max(0, i-1)]).normalized()
        second = direction.cross(guide).normalized()
        guide = second.cross(direction).normalized()
        for j in range(sides):
            angle = j * tau / sides + i*.085
            radial = guide*cos(angle) + second*sin(angle)
            color = Vector((.092, .053, .032)).lerp(Vector((.31,.187,.097)), (ribs[j]-.82)*3)
            color *= sun * (.77 + .23*radial.z) * (.72 if i == 0 else 1.0)
            wood.add(pos + radial*radii[i]*ribs[j], color, (j/sides, i*.34))
        if i:
            start = first + (i-1)*sides
            for j in range(sides):
                a, b = start+j, start+(j+1)%sides
                wood.faces.append((a, b, b+sides, a+sides))
    last = len(wood.pts)
    wood.faces.append(tuple(reversed(range(first, first+sides))))
    wood.faces.append(tuple(range(last-sides, last)))


def direction(angle):
    return Vector((cos(angle), sin(angle), 0))


def fan(leaves, start, aim, side, reach, width, tone, panel, near):
    """Fold each needle spray out along its branch, curving the sunlit tip back up."""
    first = len(leaves.pts)
    card = ((0, .92), (.52, 1.), (1, .86)) if near else ((0, 1), (1, .92))
    for index, (t, scale) in enumerate(card):
        centre = start + aim*(reach*t) + UP*((t*t-.60*t)*reach*.26)
        shade = tone * (.51 + .55*t)
        for k in (0, 1):
            uv = ((panel % 2 + .018 + .964*k)/2, (panel//2 + .01 + .98*t)/2)
            leaves.add(centre + side * ((k-.5)*width*scale), shade, uv)
        if index:
            a = first + (index-1)*2
            leaves.faces.append((a, a+1, a+3, a+2))


def spray(leaves, centre, outward, scale, tint, seed, near):
    """A dense centre, lateral sprays and brighter young growth on top. Full volume from either eye."""
    rng = Random(seed)
    u = rng.uniform
    phase = u(0,tau)
    for k in range(10 if near else 5):
        radial = direction(phase + 2.39996*k)
        angle = u(.28, .94) if k % 3 else u(-.32,.12)
        if k == 1:
            angle = 1.39
        aim = (radial * cos(angle) + outward*.34 + UP * sin(angle)).normalized()
        tangent = aim.cross(UP).normalized()
        rotate = u(-1.06,1.06)
        side = (tangent*cos(rotate) + aim.cross(tangent)*sin(rotate)).normalized()
        size = scale*u(.74,1.31)
        colour = tint * u(.80,1.15) * (.80 + aim.z*.27)
        fan(leaves, centre - aim*size*.17, aim, side, size, size*(1.03 if near else 1.2),
            colour, rng.randrange(4), near)


def pine(wood, green, foot, height, radius, lean, seed, near):
    rng = Random(seed)
    u = rng.uniform
    # Bent leaders are broken up by two quieter counter-curves and a rearward fork.
    wind = direction(u(-.72, .31))
    across = UP.cross(wind)
    bias = u(.048,.094)
    bend = u(-.061,.080)
    spin = u(0,tau)
    def node(t):
        reach = lean*t**1.38 - bias*sin(5.97*t)
        kink = bend * sin(t*5.2) + .021*sin(t*9.7)
        return foot + (UP*t + wind*reach + across*kink)*height
    thickness = height*u(.028,.040)
    stops = (0, .074, .19, .285, .405, .51, .633, .73, .85, .92, 1)
    spine = [node(t) for t in stops]
    woodrng = Random(seed*153)
    limb(wood, spine, [thickness*(1.02-.94*t+.48*max(0,1-t/.12)) for t in stops], 9 if near else 5, woodrng)
    if near:
        for i in range(5):
            root = direction(i*tau/5 + spin)
            path = [node(woodrng.uniform(.04,.086)), foot + root*thickness*1.5 + UP*.12, foot + root*thickness*3.3 - UP*.09]
            limb(wood, path, [thickness*.38, thickness*.39, .024], 5, woodrng)
    dye = Vector(((.28,.47,.29),(.34,.52,.27),(.32,.50,.35),(.33,.49,.27))[seed % 4])  # no lime variant (art review, grove3)
    # Narrow leaders still carry substantial needle pads. Keep the gaps between exposed limbs.
    pad = max(radius, .30 * height)
    # Flag-shaped crown (art review, grove6): fewer, larger, flatter pads swept to leeward, short windward limbs,
    # so the bare limbs and the sky between the tiers read at 40-120 m.
    for i in range(9):
        rr = Random(seed + i * 3623)
        f = rr.uniform
        start = 2 + int(i*.75)
        p = spine[start]
        t = stops[start]
        heading = (direction(spin + i * 2.39996 + f(-.18,.18)) + wind * (.55 + lean*1.1)).normalized()
        side = UP.cross(heading)
        size = radius * (.62 + .48*sin(t*pi)) * f(.71,1.22) * (.72 + max(0., heading.dot(wind))*.42)
        if i == 0 or (i == 2 and seed % 2):
            if near:
                limb(wood, [p, p+heading*.28*size, p+(heading*.52-UP*.08)*size],
                     [thickness*.37, thickness*.20, .013], 4, woodrng)
            continue
        # A long, partly bare primary limb forks into raised secondary and tertiary sprays.
        upsweep = f(.05,.20) + (.24 if i == 3 else 0)
        root = p + heading*size*.24 + UP*(size*f(-.13,.18))
        elbow = p + (heading*.57 + UP*(upsweep*.37) + side*f(-.22,.22))*size
        end = p + (heading*.87 + UP*upsweep + side*f(-.16,.16))*size
        width = thickness * (.69 - .44*t) * (1.24 if i==3 else .92)
        limb(wood, [p,root,elbow,end], [width, width*.78, width*.55, .021], 6 if near else 4, woodrng)
        tone = dye * (.64 + .46*t) * f(.83,1.23)
        scale = pad * f(.46, .64)
        spray(green, end, heading, scale, tone, seed*19+i, near)
        for j in range(3):
            sign = 1 if j%2 else -1
            origin = root if j == 2 else elbow
            outer = (heading * f(.13,.76) + side * (sign*f(.41,.92)) + UP * f(.18,.64)).normalized()
            tip = origin + outer * size * f(.28,.58)
            if j == 2:
                continue
            limb(wood, [origin, tip], [width*.49, .012], 4 if near else 3, woodrng, .81)
            spray(green, tip, outer, scale*f(.75, 1.03), tone*(1 if j<2 else .79), seed*27+i*5+j, near)
    for i in range(4):
        head = direction(spin+i*2.399)
        prev = spine[-3] if i < 3 else spine[-2]
        end = prev + head * radius * u(.18,.51) + UP * height * u(.072,.13)
        limb(wood, [prev, end], [thickness*.19, .017], 4, woodrng)
        spray(green, end, head, pad*.49, dye*1.09, seed*11+i, near)
    spray(green, spine[-1], wind, pad*.48, dye*1.19, seed, near)


def scrub(wood, leaves, pos, size, seed, near):
    rng = Random(seed)
    tint = Vector((.27, .39, .26)) * rng.uniform(.82,1.05)  # same family as the pines, not lime
    for i in range(6 if near else 4):
        radial = direction(i * 2.4 + seed)
        end = pos + size*(radial*rng.uniform(.16,.56) + UP*rng.uniform(.17,.54))
        limb(wood, [pos,end], [size*.036,.009], 4, rng)
        spray(leaves, end, radial, size*.55, tint, seed+i, False)


def lighting(scene):
    scene.world = bpy.data.worlds.new("Blue morning")
    world = scene.world.node_tree
    sunfill = world.nodes.get("Background")
    sunfill.inputs["Color"].default_value = (.51,.701,.946,1)
    sunfill.inputs["Strength"].default_value = 1.15
    scene.cycles.transparent_max_bounces = 48
    scene.cycles.max_bounces = 4
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.light_add(type="SUN", location=(5,-12,12))
    sky = bpy.context.object
    sky.data.energy = 4.5
    sky.data.angle = .13
    sky.data.color = (1.,.795,.592)
    sky.rotation_euler = Vector((-.68,.69,-.61)).to_track_quat("-Z","Y").to_euler()

LAND = {
    "Home": ("KeeperHomeIsland", ("KeeperHomeIsland",), ("HomeBark", "HomeConifers")),
    "Arch": ("Ch1RefArch", ("Ch1RefArch_BasaltHeadland","Ch1RefArch_TidalArch","Ch1RefArch_ArchScree"),
             ("Ch1RefArch_Bark","Ch1RefArch_ShoreConifers")),
    "Keeper": ("Ch1RefKeeperIsland", ("Keeper_LayeredRock",), ("Keeper_Bark", "Keeper_Scrub"))
}


def terrain(names, tier):
    points, faces = [], []
    for tag in names + tuple("Strata_" + n for n in names):
        ob = bpy.data.objects[f"{tag}_LOD{tier}"]
        offset = len(points)
        points.extend(ob.matrix_world @ v.co for v in ob.data.vertices)
        faces.extend(tuple(offset+j for j in f.vertices) for f in ob.data.polygons)
    return BVHTree.FromPolygons(points, faces)


def load_ground(tag):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fbx, names, _ = LAND[tag]
    for file in (fbx, "Sea1Strata"):
        bpy.ops.import_scene.fbx(filepath=str(OUT / (file+".fbx")),use_anim=False)
    return [terrain(names,i) for i in range(2)]


def foot(trees,x,y):
    hits = [tree.ray_cast((x,y,35),(0,0,-1)) for tree in trees]
    if any(hit[0] is None or abs(hit[1].z) < .56 for hit in hits):
        return None
    a, b = (hit[0].z for hit in hits)
    if min(a,b) < 1.20 or abs(a-b) > .47:
        return None
    return Vector((x, y, min(a,b)-.17))

# Blender local metres. Keep the tower approach and the porch clear. Stable root heights across both tiers.
SITES = {
    "Home": [
        # 78 % of the first cut: the hut gable (about 5.5 m) must stay above the crowns (art review, grove).
        (8.,-9.,4.88,1.51,.35), (10.,-6.75,3.38,1.21,.20),
        (-14.,-6.,4.04,1.43,.29), (-11.5,-9.5,4.61,1.36,.40)],
    "Arch": [
        (-11.7,0,4.5,1.56,.46),(-10.4,-3.3,3.25,1.15,.27),(-8.3,1.3,4.92,1.41,.32),
        (-6.4,-1.37,3.6,1.21,.20),(-4.7,.3,3.9,1.18,.28),(-1.13,1.65,2.58,.96,.45),
        (1.85,-1.1,4.3,1.4,.34),(3.22,1.91,3.57,1.20,.29),(5.58,1.29,5.16,1.49,.23),
        (6.45,-1.23,3.35,1.15,.15),(8.41,-.39,5.08,1.53,.28),(9.75,2.20,4.9,1.43,.32),
        (11.8,-.1,5.65,1.60,.25),(12.81,-3.82,6.28,1.71,.35),(14.1,-1.8,4.12,1.41,.19),
        (16.7,-2.4,4.8,1.65,.21),(15.4,-6,4.89,1.29,.36),(18.1,-4.05,5.16,1.80,.45),
        (18.7,-6.45,3.20,1.13,.22),(10.51,-5.68,3.62,1.1,.24),(14.,3.78,4.2,1.3,.26),
        (17.,4.3,4.56,1.44,.34),(19.7,4.34,5.17,1.52,.25),(17.47,6.,3.19,1.18,.33)],
    # Keeper grove: 1.3x taller, 0.75x crown radius so the short trees read as pines, not round shrubs (grove7).
    "Keeper": [
        (7.9,-2.86,4.41,1.01,0.2),(7.42,-4.1,5.26,1.18,0.28),(5.39,-4.4,4.84,1.05,0.3),
        (-4.9,-5.4,5.24,1.11,0.17),(-8.3,-4.6,4.41,1.12,0.21),(-8.72,-2.33,4.06,0.90,0.3),
        (-11.75,-1.77,4.35,1.,.21),(-11.32,.38,3.51,.84,.15),(7.68,3.36,2.94,0.77,0.33),
        (4.65,-6.4,4.63,0.98,0.19),(-6.94,-5.7,4.04,1.01,0.22)]
}


def sites(tag):
    ground = load_ground(tag)
    pines, bushes = [], []
    rng = Random(711 + len(tag))
    for i, (x,y,h,r,bias) in enumerate(SITES[tag]):
        for trial in range(45):
            a = trial * 2.39996
            p = foot(ground, x + .037*trial*cos(a), y + .037*trial*sin(a))
            if p is None or any((q[0]-p).length < 1.26 for q in pines):
                continue
            pines.append((p, h, r, bias, rng.randrange(100, 30000)))
            break
    assert len(pines) >= len(SITES[tag])*.87, (tag,len(pines))
    attempts = {"Home": 38, "Keeper": 8, "Arch": 5}[tag]
    for p, h, _, _, _ in pines:
        for _ in range(attempts):
            q = foot(ground, p.x + rng.uniform(-3.8,3.8), p.y + rng.uniform(-2.02,2.02))
            if q is None or abs(q.z-p.z) > 3.2 or any((q-a[0]).length < 1.17 for a in bushes):
                continue
            if tag == "Home" and abs(q.x) < 5.6 or tag == "Keeper" and abs(q.x) < 4.4:
                continue
            # Allow a full spray and its wind excursion outside the plaster and projecting plinth.
            if tag == "Keeper" and -10.9 < q.x < -2.7 and -2.5 < q.y < 4.0:
                continue
            q.z += .072
            bushes.append((q, rng.uniform(.71, 1.37), rng.randrange(40000)))
    print(tag, len(pines), "pines", len(bushes), "scrub")
    return pines, bushes

def build():
    assert bpy.app.background, "Run separately from the artist's open scene"
    ink_atlas()
    layout = {tag: sites(tag) for tag in LAND}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = preview_materials()
    collections = []
    for tag, (forest, bushes) in layout.items():
        totals = []
        for tier in (0,1):
            near = tier == 0
            group = bpy.data.collections.new(f"{tag} | LOD {tier}")
            bpy.context.scene.collection.children.link(group)
            collections.append(group)
            wood, leaves = Part(), Part()
            for spec in forest:
                pine(wood, leaves, *spec, near)
            for k, spec in enumerate(bushes):
                if near or k%2 == 0:
                    scrub(wood, leaves, *spec, near)
            total = 0
            for data, label, mat in zip((wood, leaves), LAND[tag][2], mats):
                name = f"{label}_LOD{tier}"
                total += data.finish(name, mat)
                obj = bpy.data.objects[name]
                group.objects.link(obj)
                bpy.context.collection.objects.unlink(obj)
                obj.select_set(True)
            print(group.name, total, "triangles")
            totals.append(total)
        assert 0 < totals[1] < totals[0] <= 101000, (tag, totals)
    bpy.ops.export_scene.fbx(filepath=str(OUT / "Sea1Pines.fbx"), use_selection=True, object_types={"MESH"},
                            axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL",
                            bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                            colors_type="LINEAR", prioritize_active_color=True)
    for item in collections:
        item.hide_viewport = item.hide_render = True

    # Editable hero study in the same file. The 3 site collections above are the game meshes.
    studies = bpy.data.collections.new("Botanical study | preview only")
    bpy.context.scene.collection.children.link(studies)
    wood, leaves = Part(), Part()
    pine(wood, leaves, Vector((-1.9,0,-.15)), 6.4, 1.93, .34, 179, True)
    pine(wood, leaves, Vector((1.44,1.8,-.18)), 4.11, 1.31, .20, 682, True)
    for k in range(14):
        scrub(wood, leaves, Vector((-3.9 + .62*k,-.4 + .73*sin(k*1.8),-.09)), .73 + .28*sin(k*2.2), 2657+k, True)
    wood.finish("Study | timber", mats[0])
    leaves.finish("Study | sprays", mats[1])
    renders = ART.parent / "docs/captures/sea1-showcase/pines"
    renders.mkdir(parents=True, exist_ok=True)
    scene = stage((0.16,0,3.36),(3.2,-19,4.32),11.32,1480,1060,24,renders / "coastal-pines.png")
    lighting(scene)
    # A small rocky plinth and a pale studio skydome keep the silhouette legible.
    rng = Random(842)
    for i in range(15):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, location=(-4.3 + .64*i, rng.uniform(-.76,.89), -.59))
        ob = bpy.context.object
        ob.name = "Study | slate"
        ob.scale = (rng.uniform(.98,1.96), rng.uniform(1.43,2.73), rng.uniform(.54,.73))
        ob.rotation_euler.z = rng.uniform(-.44,.35)
        mat = bpy.data.materials.new("Slate")
        stone = mat.node_tree.nodes.get("Principled BSDF")
        tone = rng.uniform(.195,.34)
        stone.inputs["Base Color"].default_value = (tone,tone*.974,tone*.846,1)
        stone.inputs["Roughness"].default_value = .96
        ob.data.materials.append(mat)
    for ob in list(bpy.context.collection.objects):
        studies.objects.link(ob)
        bpy.context.collection.objects.unlink(ob)
    bpy.context.preferences.filepaths.save_version = 0
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.region_3d.view_perspective = "CAMERA"
            area.spaces.active.overlay.show_overlays = False
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND),compress=True)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build()
