# Shared helpers for the texture weathering scripts (rowboat2_weathering.py, repair_table.py).
# Loaded with exec(open(path).read()) inside Blender (numpy + bpy). Every noise here is PERIODIC (built in the
# frequency domain), so a tiling texture stays seamless after weathering.
# Arrays are (H, W) or (H, W, C) float32 in the image's stored space (bytes / 255): sRGB for albedo, linear data for
# normal and metallic-smoothness maps.
import os
import shutil

import bpy
import numpy as np


def load_rgba(path):
    im = bpy.data.images.load(path, check_existing=False)
    w, h = im.size
    a = np.empty(w * h * 4, dtype=np.float32)
    im.pixels.foreach_get(a)
    bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def save_rgba(arr, path, data=False):
    """Write an (H, W, 4) array as an 8-bit PNG (data=True for normal / mask maps: no colour management)."""
    h, w, _ = arr.shape
    name = "__weather_out"
    old = bpy.data.images.get(name)
    if old is not None:
        bpy.data.images.remove(old)
    im = bpy.data.images.new(name, w, h, alpha=True)
    if data:
        im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(np.clip(arr, 0.0, 1.0).astype(np.float32).ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save()
    bpy.data.images.remove(im)


def backup_once(src, backup_dir):
    """Keep the delivered file once, so every re-run starts from the original."""
    os.makedirs(backup_dir, exist_ok=True)
    dst = os.path.join(backup_dir, os.path.basename(src))
    if not os.path.exists(dst):
        shutil.copy2(src, dst)
    return dst


def periodic_noise(h, w, rng, beta=2.0, stretch=(1.0, 1.0), lo=1.0, hi=None):
    """Periodic fractal noise in [0, 1]: white noise filtered by 1/f^beta in the frequency domain.
    stretch = (sy, sx): > 1 makes the features longer along that axis (grain). lo / hi: band of cycles per tile."""
    white = rng.standard_normal((h, w)).astype(np.float32)
    # A frequency along an axis counts `stretch` times higher, so it is filtered out sooner: longer features there.
    fy = np.fft.fftfreq(h)[:, None] * h * stretch[0]
    fx = np.fft.fftfreq(w)[None, :] * w * stretch[1]
    f = np.sqrt(fx * fx + fy * fy)
    amp = np.where(f >= lo, 1.0 / np.maximum(f, 1e-6) ** (beta * 0.5), 0.0)
    if hi is not None:
        amp = amp * np.exp(-(f / hi) ** 2)
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * amp)).astype(np.float32)
    out -= out.min()
    out /= max(out.max(), 1e-6)
    return out


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def blur_periodic(a, radius):
    """Gaussian blur with wrap-around (radius in pixels)."""
    h, w = a.shape[:2]
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    g = np.exp(-2.0 * (np.pi * radius) ** 2 * (fx * fx + fy * fy)).astype(np.float32)
    if a.ndim == 2:
        return np.real(np.fft.ifft2(np.fft.fft2(a) * g)).astype(np.float32)
    return np.stack([blur_periodic(a[..., c], radius) for c in range(a.shape[2])], axis=-1)


def scratches(h, w, rng, count, length, angle_range, width=1.0):
    """Thin straight scratches drawn with wrap-around: (H, W) mask in [0, 1]."""
    m = np.zeros((h, w), dtype=np.float32)
    for _ in range(count):
        y0, x0 = rng.uniform(0, h), rng.uniform(0, w)
        ang = rng.uniform(*angle_range)
        ln = rng.uniform(length * 0.4, length)
        steps = int(ln * 2)
        t = np.linspace(0, ln, steps)
        ys = (y0 + np.sin(ang) * t + rng.normal(0, 0.3, steps).cumsum() * 0.05).astype(int) % h
        xs = (x0 + np.cos(ang) * t).astype(int) % w
        fade = np.sin(np.linspace(0, np.pi, steps)) * rng.uniform(0.5, 1.0)
        m[ys, xs] = np.maximum(m[ys, xs], fade)
    if width > 0:
        m = blur_periodic(m, width * 0.5)
        m /= max(m.max(), 1e-6)
    return m


def height_to_normal(height, strength):
    """Tangent-space normal (x, y, z in [-1, 1]) of a periodic height field; strength = slope per height unit."""
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    n = np.stack([-dx, -dy, np.ones_like(height)], axis=-1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def blend_normals(base_rgb, detail):
    """Whiteout blend of a detail normal (unit vectors) onto a stored normal map (RGB in [0, 1]); returns RGB."""
    b = base_rgb * 2.0 - 1.0
    n = np.stack([b[..., 0] + detail[..., 0], b[..., 1] + detail[..., 1], b[..., 2] * detail[..., 2]], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def lerp(a, b, t):
    if t.ndim == a.ndim - 1:
        t = t[..., None]
    return a + (b - a) * t


def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float32)


def coastal_wear(albedo, name, *, stone=False, indoors=False, grain=0):
    """Tiled runoff, efflorescence and fractures baked into the existing albedo. Preserve atlas alpha."""
    h, w = albedo.shape[:2]
    rng = np.random.default_rng(sum((i + 1) * ord(c) for i, c in enumerate(name)))
    rgb = albedo[..., :3]
    grey = rgb @ np.array([.213, .715, .072], dtype=np.float32)
    damp = periodic_noise(h, w, rng, 2.6, hi=23)
    grain_noise = periodic_noise(h, w, rng, 1.7, lo=9, hi=170)
    rivulets = periodic_noise(h, w, rng, 1.6, stretch=(12, 1), lo=9, hi=150)
    runoff = smoothstep(.49, .76, rivulets) * smoothstep(.26, .68, damp)
    # Moisture concentrates in the existing recessed joints. Salt crystals fringe the evaporation line.
    recess = blur_periodic(grey, w / 115) - grey
    joint = smoothstep(.016, .095, recess)
    tide = damp + .14 * (grain_noise - .5) + .09 * runoff
    salt = smoothstep(.12, .015, np.abs(tide - .63)) * smoothstep(.4, .68, grain_noise)
    moss = smoothstep(.53, .79, tide + .14 * joint + .15 * (grain_noise - .5))
    if indoors:
        moss *= .055
        runoff *= .42
        salt *= .48
    out = rgb * (1 - .22 * runoff[..., None])
    out = lerp(out, np.array([.27,.322,.184], np.float32), moss * (.65 if stone else .43))
    out = lerp(out, np.array([.855,.838,.734], np.float32), salt * .22)

    # Branch cracks from the mortar. Splits in timber instead follow the measured board axis.
    if stone:
        flakes = smoothstep(.53, .71, grain_noise)
        edge = smoothstep(.009, .068, -recess) * flakes
        out = lerp(out, np.array([.56,.486,.394], np.float32), edge * .68)
        out += (.09 * np.roll(edge, 2, axis=0))[..., None]
        fault = periodic_noise(h, w, rng, 3.3, hi=43)
        cracks = smoothstep(.018, .003, abs(fault - .5)) * smoothstep(.45,.68,tide + joint * .24)
        cracks = np.maximum(cracks, joint * smoothstep(.53, .78, grain_noise))
    else:
        angle = np.pi / 2 if grain == 1 else 0
        cracks = scratches(h,w,rng,67,w * .14,(angle - .055, angle + .055),max(1,w / 540))
        cracks *= smoothstep(.26,.60,grain_noise + .19 * joint)
        out += (.084 * np.roll(cracks, 2, axis=grain))[..., None]
    out *= 1 - (.51 * cracks)[..., None]
    if indoors:
        # Keep bright flecks on the wiped furniture below the local contrast of bare outdoor timber.
        excess = out @ np.array([.213, .715, .072], np.float32) - blur_periodic(grey, w / 55)
        out -= .7 * np.maximum(excess - .085, 0)[..., None]
    result = albedo.copy()
    result[..., :3] = np.clip(out, 0, 1)
    assert result.shape == albedo.shape and np.array_equal(result[..., 3], albedo[..., 3])
    assert np.isfinite(result).all() and .0004 < np.abs(result - albedo).mean() < .075, name
    return result
