# usage: blender -b --factory-startup --python karst_island.py -- <out_dir> <views e.g. A,B,C,D> <samples> <res %> [save.blend]
# Preview of a hero karst island (art bible 04: limestone towers 50-150 m, vertical strata, rounded tops, mist, jade
# water). Deterministic (fixed seeds): re-runs to the same result. Preview mesh is high-poly; the game mesh (2-8 k tris
# + LODs) is a later decimate/bake step. Rock texture: Poly Haven "marble_cliff_05" (CC0), Art/textures/polyhaven/.
import bpy, bmesh, sys, os, math, random, time
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if len(argv) > 0 else os.path.join(ART, 'previews', 'karst_island')
VIEWS = (argv[1] if len(argv) > 1 else 'A,B,C,D').split(',')
SAMPLES = int(argv[2]) if len(argv) > 2 else 96
RES = int(argv[3]) if len(argv) > 3 else 100
SAVE = argv[4] if len(argv) > 4 else ''
TEX = os.path.join(ART, 'textures', 'polyhaven', 'marble_cliff_05')
BOAT = os.path.join(ART, 'models', 'export', 'Rowboat_game.fbx')
T0 = time.time()


def log(*a):
    print('[karst %.1fs]' % (time.time() - T0), *a, flush=True)


# ---------- colour helpers (art bible palette, sRGB hex -> linear) ----------
def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hexc(h, a=1.0):
    h = h.lstrip('#')
    return tuple(_lin(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (a,)


LIMESTONE, LIME_SHADOW, MOSS = hexc('#CFCBC0'), hexc('#8E8A83'), hexc('#6F8F4F')
WATER_SHALLOW, WATER_DEEP = hexc('#5FB3A1'), hexc('#1F5C5E')
WOOD, SKY_PEACH, SKY_LAV = hexc('#7A5A3C'), hexc('#F6C9A8'), hexc('#B9A9D3')


# ---------- geometry ----------
def add_tower(bm, cx, cy, R, H, rng, segs=44, levels=40, z0=-8.0):
    ph = [rng.uniform(0, 6.283) for _ in range(3)]
    amp = [rng.uniform(0.12, 0.26), rng.uniform(0.08, 0.16), rng.uniform(0.04, 0.09)]
    lean = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1))) * R * 0.18
    rings = []
    for i in range(levels + 1):
        t = i / levels
        z = z0 + (H - z0) * t
        tz = max(0.0, z / H)
        taper = 1.0 - 0.20 * tz + 0.10 * math.sin(tz * 3.1416)
        if tz > 0.5:
            u = min(0.999, (tz - 0.5) / 0.5)
            taper *= (1 - u ** 2.4) ** 0.62
        ring = []
        for j in range(segs):
            a = 6.283185 * j / segs
            r = R * taper * (1 + amp[0] * math.sin(2 * a + ph[0] + tz * 0.8) + amp[1] * math.sin(3 * a + ph[1] - tz)
                             + amp[2] * math.sin(5 * a + ph[2]))
            ring.append(bm.verts.new((cx + lean.x * tz + r * math.cos(a), cy + lean.y * tz + r * math.sin(a), z)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for j in range(segs):
            k = (j + 1) % segs
            bm.faces.new((a[j], a[k], b[k], b[j]))
    bm.faces.new(list(reversed(rings[0])))
    top = bm.verts.new((cx + lean.x, cy + lean.y, H + 0.3))
    last = rings[-1]
    for j in range(segs):
        bm.faces.new((last[j], last[(j + 1) % segs], top))


def displace(me, seed):
    off = Vector((seed * 13.7, seed * 7.1, seed * 3.3))
    n = len(me.vertices)
    co = [0.0] * (n * 3)
    me.vertices.foreach_get('co', co)
    nr = [0.0] * (n * 3)
    me.vertices.foreach_get('normal', nr)
    N = noise.noise
    for i in range(n):
        x, y, z = co[3 * i], co[3 * i + 1], co[3 * i + 2]
        nx, ny, nz = nr[3 * i], nr[3 * i + 1], nr[3 * i + 2]
        hl = math.hypot(nx, ny)
        hx, hy = (nx / hl, ny / hl) if hl > 1e-5 else (0.0, 0.0)
        steep = min(1.0, hl * 1.15)
        p = Vector((x, y, z)) + off
        # large warp + medium + fine, along the normal
        dn = 4.5 * N(p * 0.018) + 1.0 * N(p * 0.09) + 0.3 * N(p * 0.35)
        # vertical fluting (karren): thin gullies running down the walls
        f = N(Vector((p.x * 0.10, p.y * 0.10, p.z * 0.010)))
        f2 = N(Vector((p.x * 0.27, p.y * 0.27, p.z * 0.022)))
        f3 = N(Vector((p.x * 0.042, p.y * 0.042, p.z * 0.004)))
        dh = -3.8 * (1 - abs(f)) ** 3 - 1.0 * (1 - abs(f2)) ** 3 + 5.0 * f3  # gullies + big buttresses
        # tilted strata: beds of different protrusion with recessed seams
        zz = z + 0.20 * x - 0.08 * y + 5.0 * N(p * 0.015)
        s = zz / 6.0
        k = math.floor(s)
        seam = (2 * (s - k) - 1) ** 6
        bed = (noise.cell(Vector((k + 0.5, 7.3 + seed, 0.5))) - 0.5) * 2
        dh += -0.45 * seam + 0.5 * bed * (1 - seam)
        dh *= steep
        # tidal notch at the waterline
        if -3.0 < z < 6.0:
            dh -= 2.4 * math.exp(-((z - 1.0) / 1.8) ** 2)
        co[3 * i] = x + nx * dn + hx * dh
        co[3 * i + 1] = y + ny * dn + hy * dh
        co[3 * i + 2] = z + nz * dn
    me.vertices.foreach_set('co', co)
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.update()


def build_rock(name, specs, bridges, voxel, seed, coll):
    rng = random.Random(seed)
    bm = bmesh.new()
    for cx, cy, R, H, kids in specs:
        add_tower(bm, cx, cy, R, H, rng)
        for _ in range(kids):
            a = rng.uniform(0, 6.283)
            d = R * rng.uniform(0.7, 1.15)
            add_tower(bm, cx + math.cos(a) * d, cy + math.sin(a) * d, R * rng.uniform(0.32, 0.58),
                      H * rng.uniform(0.4, 0.95), rng)
    for c, r in bridges:
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0,
                                   matrix=Matrix.Translation(c) @ Matrix.Diagonal((r[0], r[1], r[2], 1.0)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    coll.objects.link(obj)
    m = obj.modifiers.new('rm', 'REMESH')
    m.mode = 'VOXEL'
    m.voxel_size = voxel
    s = obj.modifiers.new('sm', 'SMOOTH')
    s.factor = 0.6
    s.iterations = 4
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    new = bpy.data.meshes.new_from_object(obj.evaluated_get(dg))
    obj.modifiers.clear()
    obj.data = new
    bpy.data.meshes.remove(me)
    new.name = name
    displace(new, seed)
    log(name, 'verts', len(new.vertices), 'faces', len(new.polygons))
    return obj


def build_bushes(name, rock, n_top, n_ledge, seed, coll):
    rng = random.Random(seed)
    me = rock.data
    tops, wt, ledges, wl = [], [], [], []
    for p in me.polygons:
        z = p.center.z
        nz = p.normal.z
        if nz > 0.66 and z > 4.0:
            tops.append(p.index)
            wt.append(p.area)
        elif 0.30 < nz <= 0.66 and z > 6.0:
            ledges.append(p.index)
            wl.append(p.area)
    tb = bmesh.new()
    bmesh.ops.create_icosphere(tb, subdivisions=2, radius=1.0)
    tv = [v.co.copy() for v in tb.verts]
    tf = [[v.index for v in f.verts] for f in tb.faces]
    tb.free()
    verts, faces, cols = [], [], []
    greens = [MOSS, hexc('#4C6B3C'), hexc('#8A9E55'), hexc('#5E8048')]
    picks = [(i, rng.uniform(1.9, 4.2)) for i in rng.choices(tops, weights=wt, k=n_top)] if tops else []
    picks += [(i, rng.uniform(0.8, 1.7)) for i in rng.choices(ledges, weights=wl, k=n_ledge)] if ledges else []
    for idx, s in picks:
        p = me.polygons[idx]
        g = greens[rng.randrange(len(greens))]
        for _ in range(4 if s > 1.75 else 2):  # a crown = a cluster of lumpy blobs
            base = len(verts)
            rot = Matrix.Rotation(rng.uniform(0, 6.283), 3, 'Z')
            so = Vector((rng.uniform(0, 99), rng.uniform(0, 99), rng.uniform(0, 99)))
            r = s * rng.uniform(0.45, 0.8)
            gv = rng.uniform(0.78, 1.18)
            c = p.center + p.normal * (0.3 * r) + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1),
                                                          rng.uniform(0, 0.5))) * (s * 0.55)
            for v in tv:
                lump = 1 + 0.42 * noise.noise(v * 2.1 + so)
                verts.append(c + rot @ Vector((v.x * r * lump, v.y * r * lump, v.z * r * 0.8 * lump)))
                sh = (0.5 + 0.5 * (v.z * 0.5 + 0.5)) * gv * (1 + 0.25 * noise.noise(v * 4.0 + so))
                cols.append((g[0] * sh, g[1] * sh, g[2] * sh, 1.0))
            faces.extend([[base + i for i in f] for f in tf])
    bme = bpy.data.meshes.new(name)
    bme.from_pydata(verts, [], faces)
    ca = bme.color_attributes.new('col', 'FLOAT_COLOR', 'POINT')
    ca.data.foreach_set('color', [x for c in cols for x in c])
    bme.polygons.foreach_set('use_smooth', [True] * len(bme.polygons))
    bme.update()
    obj = bpy.data.objects.new(name, bme)
    coll.objects.link(obj)
    log(name, 'bushes', len(picks), 'tris', len(faces))
    return obj


def build_water(rock, coll):
    x0, x1, y0, y1, step = -150.0, 130.0, -120.0, 130.0, 1.0
    x1, y1 = x0 + int((x1 - x0) / step) * step, y0 + int((y1 - y0) / step) * step
    nx, ny = int((x1 - x0) / step) + 1, int((y1 - y0) / step) + 1
    verts = [(x0 + i * step, y0 + j * step, 0.0) for j in range(ny) for i in range(nx)]
    faces = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1)
             for i in range(nx - 1)]
    me = bpy.data.meshes.new('WaterNear')
    me.from_pydata(verts, [], faces)
    rm = rock.data
    bvh = BVHTree.FromPolygons([v.co for v in rm.vertices], [tuple(p.vertices) for p in rm.polygons])
    cols = []
    for v in verts:
        hit = bvh.find_nearest(Vector(v), 16.0)
        d = hit[3] if hit[3] is not None else 16.0
        shallow = max(0.0, 1.0 - d / 14.0) ** 1.6
        foam = max(0.0, min(1.0, (1.9 - d) / 1.4))
        cols.extend((shallow, foam, 0.0, 1.0))
    ca = me.color_attributes.new('shore', 'FLOAT_COLOR', 'POINT')
    ca.data.foreach_set('color', cols)
    me.update()
    near = bpy.data.objects.new('WaterNear', me)
    coll.objects.link(near)
    fm = bpy.data.meshes.new('WaterFar')
    # graded grid around the near patch (same level, no overlap); small cells keep the bump stable far away
    offs = [20, 45, 80, 130, 200, 300, 450, 700, 1100, 1800, 3000, 5000, 9000]
    xs = [x0 - o for o in reversed(offs)] + [x0, x1] + [x1 + o for o in offs]
    ys = [y0 - o for o in reversed(offs)] + [y0, y1] + [y1 + o for o in offs]
    m = len(xs)
    fv = [(x, y, 0.0) for y in ys for x in xs]
    ff = [(j * m + i, j * m + i + 1, (j + 1) * m + i + 1, (j + 1) * m + i) for j in range(m - 1) for i in range(m - 1)
          if not (i == len(offs) and j == len(offs))]
    fm.from_pydata(fv, [], ff)
    fa = fm.color_attributes.new('shore', 'FLOAT_COLOR', 'POINT')
    fa.data.foreach_set('color', [0.0, 0.0, 0.0, 1.0] * len(fv))
    fm.update()
    far = bpy.data.objects.new('WaterFar', fm)
    coll.objects.link(far)
    return near, far


# ---------- shader helpers ----------
def new_mat(name):
    mat = bpy.data.materials.new(name)
    try:
        mat.use_nodes = True
    except Exception:
        pass
    nt = mat.node_tree
    nt.nodes.clear()
    return mat, nt


def sid(coll, ident):
    return next(s for s in coll if s.identifier == ident)


def put(nt, sock, v):
    if isinstance(v, bpy.types.NodeSocket):
        nt.links.new(v, sock)
    else:
        sock.default_value = v


def mixc(nt, blend, fac, a, b):
    n = nt.nodes.new('ShaderNodeMix')
    n.data_type = 'RGBA'
    n.blend_type = blend
    put(nt, sid(n.inputs, 'Factor_Float'), fac)
    put(nt, sid(n.inputs, 'A_Color'), a)
    put(nt, sid(n.inputs, 'B_Color'), b)
    return sid(n.outputs, 'Result_Color')


def math_(nt, op, a, b=0.0, clamp=False):
    n = nt.nodes.new('ShaderNodeMath')
    n.operation = op
    n.use_clamp = clamp
    put(nt, n.inputs[0], a)
    put(nt, n.inputs[1], b)
    return n.outputs[0]


def mrange(nt, v, a, b, c=0.0, d=1.0):
    n = nt.nodes.new('ShaderNodeMapRange')
    n.interpolation_type = 'SMOOTHSTEP'
    put(nt, n.inputs['Value'], v)
    n.inputs['From Min'].default_value = a
    n.inputs['From Max'].default_value = b
    n.inputs['To Min'].default_value = c
    n.inputs['To Max'].default_value = d
    return n.outputs[0]


def noise_(nt, vec, mscale, scale=1.0, detail=3.0, rough=0.55, loc=(0, 0, 0)):
    mp = nt.nodes.new('ShaderNodeMapping')
    mp.inputs['Scale'].default_value = mscale
    mp.inputs['Location'].default_value = loc
    nt.links.new(vec, mp.inputs['Vector'])
    n = nt.nodes.new('ShaderNodeTexNoise')
    nt.links.new(mp.outputs[0], n.inputs['Vector'])
    n.inputs['Scale'].default_value = scale
    n.inputs['Detail'].default_value = detail
    n.inputs['Roughness'].default_value = rough
    return n.outputs[0]


def load_img(fn, data=False):
    img = bpy.data.images.load(os.path.join(TEX, fn), check_existing=True)
    if data:
        img.colorspace_settings.name = 'Non-Color'
    return img


def rock_material():
    mat, nt = new_mat('M_KarstRock_Preview')
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs['Surface'])
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    pos, nrm = geo.outputs['Position'], geo.outputs['Normal']
    sp = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(pos, sp.inputs[0])
    sn = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(nrm, sn.inputs[0])
    z, nz = sp.outputs['Z'], sn.outputs['Z']
    steep = math_(nt, 'SUBTRACT', 1.0, math_(nt, 'ABSOLUTE', nz), clamp=True)
    mp = nt.nodes.new('ShaderNodeMapping')
    mp.inputs['Scale'].default_value = (1 / 24.0,) * 3
    nt.links.new(pos, mp.inputs['Vector'])
    td = nt.nodes.new('ShaderNodeTexImage')
    td.image = load_img('marble_cliff_05_Diffuse.jpg')
    td.projection = 'BOX'
    td.projection_blend = 0.3
    nt.links.new(mp.outputs[0], td.inputs['Vector'])
    th = nt.nodes.new('ShaderNodeTexImage')
    th.image = load_img('marble_cliff_05_Displacement.jpg', True)
    th.projection = 'BOX'
    th.projection_blend = 0.3
    nt.links.new(mp.outputs[0], th.inputs['Vector'])
    # painterly: half texture, half flat palette limestone
    col = mixc(nt, 'MIX', 0.5, td.outputs['Color'], LIMESTONE)
    macro = mrange(nt, noise_(nt, pos, (0.02,) * 3), 0.35, 0.65)
    col = mixc(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', macro, 0.45), col, LIME_SHADOW)
    # vertical dark rain streaks and ochre mineral streaks on the walls
    st = mrange(nt, noise_(nt, pos, (0.09, 0.09, 0.007), detail=4.0, rough=0.6), 0.5, 0.72)
    col = mixc(nt, 'MIX', math_(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', st, steep), 0.8), col, hexc('#6C6C70'))
    oc = mrange(nt, noise_(nt, pos, (0.05, 0.05, 0.004), detail=3.0, loc=(31, 17, 5)), 0.56, 0.74)
    col = mixc(nt, 'MIX', math_(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', oc, steep), 0.5), col, hexc('#B98F5E'))
    # wet band above the waterline
    wet = mrange(nt, z, 0.2, 3.8, 1.0, 0.0)
    col = mixc(nt, 'MIX', math_(nt, 'MULTIPLY', wet, 0.7), col, hexc('#4E5A50'))
    # moss / scrub on everything that is not a wall
    up = mrange(nt, nz, 0.30, 0.68)
    br = math_(nt, 'MULTIPLY', math_(nt, 'SUBTRACT', noise_(nt, pos, (0.15,) * 3, detail=4.0), 0.5), 1.1)
    mfac = math_(nt, 'MULTIPLY', math_(nt, 'ADD', math_(nt, 'MULTIPLY', up, 1.5), br, clamp=True),
                 mrange(nt, z, 2.5, 5.0))
    mcol = mixc(nt, 'MIX', noise_(nt, pos, (0.06,) * 3, loc=(9, 3, 1)), hexc('#4C6B3C'), MOSS)
    col = mixc(nt, 'MIX', mfac, col, mcol)
    nt.links.new(col, bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.85
    bump = nt.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = 0.55
    bump.inputs['Distance'].default_value = 0.7
    nt.links.new(th.outputs['Color'], bump.inputs['Height'])
    nt.links.new(bump.outputs[0], bsdf.inputs['Normal'])
    return mat


def bush_material():
    mat, nt = new_mat('M_KarstScrub_Preview')
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs['Surface'])
    at = nt.nodes.new('ShaderNodeAttribute')
    at.attribute_name = 'col'
    nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.9
    return mat


def water_material():
    mat, nt = new_mat('M_Water_Preview')
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs['Surface'])
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    pos = geo.outputs['Position']
    at = nt.nodes.new('ShaderNodeAttribute')
    at.attribute_name = 'shore'
    sc = nt.nodes.new('ShaderNodeSeparateColor')
    nt.links.new(at.outputs['Color'], sc.inputs[0])
    shallow, foam = sc.outputs[0], sc.outputs[1]
    col = mixc(nt, 'MIX', shallow, WATER_DEEP, WATER_SHALLOW)
    fmask = math_(nt, 'MULTIPLY', foam, mrange(nt, noise_(nt, pos, (0.9,) * 3, detail=4.0), 0.35, 0.6), clamp=True)
    col = mixc(nt, 'MIX', math_(nt, 'MULTIPLY', fmask, 0.85), col, hexc('#E4ECE2'))
    nt.links.new(col, bsdf.inputs['Base Color'])
    nt.links.new(math_(nt, 'ADD', 0.06, math_(nt, 'MULTIPLY', fmask, 0.5)), bsdf.inputs['Roughness'])
    bsdf.inputs['IOR'].default_value = 1.33
    patch = mrange(nt, noise_(nt, pos, (0.03, 0.012, 0.03), detail=2.0), 0.3, 0.7)
    bump = nt.nodes.new('ShaderNodeBump')
    nt.links.new(math_(nt, 'ADD', 0.03, math_(nt, 'MULTIPLY', patch, 0.14)), bump.inputs['Strength'])
    bump.inputs['Distance'].default_value = 0.1
    nt.links.new(noise_(nt, pos, (0.9, 0.9, 0.9), detail=3.0), bump.inputs['Height'])
    nt.links.new(bump.outputs[0], bsdf.inputs['Normal'])
    return mat


def flat_material(name, color, rough=0.8):
    mat, nt = new_mat(name)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs['Surface'])
    bsdf.inputs['Base Color'].default_value = color
    bsdf.inputs['Roughness'].default_value = rough
    return mat


def fog_material():
    mat, nt = new_mat('M_Mist_Preview')
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    vol = nt.nodes.new('ShaderNodeVolumePrincipled')
    nt.links.new(vol.outputs[0], out.inputs['Volume'])
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sp = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Position'], sp.inputs[0])
    dens = math_(nt, 'ADD', mrange(nt, sp.outputs['Z'], 0.0, 90.0, 0.0009, 0.00012),
                 mrange(nt, sp.outputs['Z'], 0.0, 6.0, 0.0009, 0.0))
    nt.links.new(dens, vol.inputs['Density'])
    vol.inputs['Color'].default_value = (0.95, 0.90, 0.86, 1.0)
    vol.inputs['Anisotropy'].default_value = 0.35
    return mat


def build_world(scene):
    w = bpy.data.worlds.new('PreviewSky')
    try:
        w.use_nodes = True
    except Exception:
        pass
    scene.world = w
    nt = w.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputWorld')
    bg = nt.nodes.new('ShaderNodeBackground')
    nt.links.new(bg.outputs[0], out.inputs['Surface'])
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sp = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(tc.outputs['Generated'], sp.inputs[0])
    t = mrange(nt, sp.outputs['Z'], -0.02, 0.6)
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    nt.links.new(t, ramp.inputs[0])
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, SKY_PEACH
    e[1].position, e[1].color = 1.0, hexc('#8E9BD0')
    m = ramp.color_ramp.elements.new(0.38)
    m.color = SKY_LAV
    cl = mrange(nt, noise_(nt, tc.outputs['Generated'], (1.6, 1.6, 7.0), detail=5.0, rough=0.6), 0.5, 0.78)
    cl = math_(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', cl, mrange(nt, sp.outputs['Z'], 0.0, 0.25)), 0.55)
    nt.links.new(mixc(nt, 'MIX', cl, ramp.outputs[0], hexc('#FBEADB')), bg.inputs['Color'])
    bg.inputs['Strength'].default_value = 1.1


def add_camera(name, loc, target, lens, coll):
    cd = bpy.data.cameras.new(name)
    cd.lens = lens
    cd.clip_start, cd.clip_end = 0.1, 20000.0
    ob = bpy.data.objects.new(name, cd)
    ob.location = loc
    ob.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    coll.objects.link(ob)
    return ob


def add_boat(loc, rotz, mat):
    if not os.path.exists(BOAT):
        return
    before = set(bpy.data.objects)
    try:
        bpy.ops.import_scene.fbx(filepath=BOAT)
    except Exception as ex:
        log('boat import failed', ex)
        return
    new = [o for o in bpy.data.objects if o not in before]
    root = bpy.data.objects.new('BoatScaleRef', None)
    bpy.context.scene.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
        if o.type == 'MESH':
            if 'LOD1' in o.name or 'LOD2' in o.name:
                o.hide_render = True
                o.hide_viewport = True
            o.data.materials.clear()
            o.data.materials.append(mat)
    root.location = loc
    root.rotation_euler = (0, 0, rotz)


def setup_render(scene):
    scene.render.engine = 'CYCLES'
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        scene.cycles.device = 'GPU'
    except Exception as ex:
        log('GPU setup failed, CPU render:', ex)
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.cycles.volume_bounces = 1
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.render.resolution_percentage = RES
    scene.render.image_settings.file_format = 'PNG'


# ---------- scene ----------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
coll = scene.collection

# hero island: main summit 125 m, shoulder, back tower, a pillar joined by a natural arch (boat-sized gap), a sea stack
HERO = [(0, 0, 27, 142, 4), (30, 6, 19, 88, 2), (6, 34, 21, 108, 2), (-63, -4, 14, 60, 1), (46, -42, 7, 32, 0)]
ARCH = [(Vector((-40, -4, 36)), (18, 10, 12))]
hero = build_rock('KarstIsland_Hero', HERO, ARCH, 0.8, 3, coll)
scrub = build_bushes('KarstIsland_Scrub', hero, 1700, 240, 11, coll)

BG = [(-420, 520, 45, 150), (-180, 760, 60, 190), (260, 480, 38, 120), (520, 820, 70, 170), (-650, 300, 35, 95),
      (160, 1100, 80, 220), (430, 150, 25, 70), (-300, 230, 22, 62), (-900, 700, 75, 180), (760, 420, 50, 135),
      (-520, -260, 30, 85), (640, -180, 40, 110)]
bg_objs = []
for i, (x, y, R, H) in enumerate(BG):
    bg_objs.append(build_rock('KarstBG_%02d' % i, [(x, y, R, H, 2)], [], 3.0, 20 + i, coll))

near, far = build_water(hero, coll)
log('water done')

m_rock, m_scrub, m_water = rock_material(), bush_material(), water_material()
m_wood = flat_material('M_BoatRef', WOOD)
m_clay = flat_material('M_Clay', (0.55, 0.55, 0.55, 1.0), 0.9)
for o in [hero] + bg_objs:
    o.data.materials.append(m_rock)
scrub.data.materials.append(m_scrub)
near.data.materials.append(m_water)
far.data.materials.append(m_water)

fm = bpy.data.meshes.new('Mist')
fb = bmesh.new()
bmesh.ops.create_cube(fb, size=1.0, matrix=Matrix.Translation((0, 0, 100)) @ Matrix.Diagonal((7000, 7000, 200, 1)))
fb.to_mesh(fm)
fb.free()
fog = bpy.data.objects.new('Mist', fm)
coll.objects.link(fog)
fm.materials.append(fog_material())

build_world(scene)
sd = bpy.data.lights.new('Sun', 'SUN')
sd.energy = 5.0
sd.color = (1.0, 0.86, 0.68)
sd.angle = math.radians(3.0)
sun = bpy.data.objects.new('Sun', sd)
sun.rotation_euler = Vector((0.74, 0.56, -0.40)).to_track_quat('-Z', 'Y').to_euler()
coll.objects.link(sun)

add_boat((-20, -143, 0.0), math.radians(20), m_wood)
add_boat((-52, -42, 0.0), math.radians(-60), m_wood)

cams = {
    'A': add_camera('Cam_A_PlayerEye', (-28, -175, 0.9), (-6, 0, 60), 20, coll),
    'B': add_camera('Cam_B_Aerial', (200, -230, 105), (-10, 0, 42), 32, coll),
    'C': add_camera('Cam_C_Arch', (-78, -74, 0.9), (-38, -2, 30), 17, coll),
    'D': add_camera('Cam_D_Clay', (-215, 185, 115), (-8, 5, 45), 32, coll),
}
setup_render(scene)
if SAVE:
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)
    log('saved', SAVE)

os.makedirs(OUT, exist_ok=True)
for v in VIEWS:
    if v not in cams:
        continue
    scene.camera = cams[v]
    clay = v == 'D'
    bpy.context.view_layer.material_override = m_clay if clay else None
    fog.hide_render = clay
    scene.render.filepath = os.path.join(OUT, 'karst_island_%s.png' % v)
    bpy.ops.render.render(write_still=True)
    log('rendered', scene.render.filepath)
log('DONE')
