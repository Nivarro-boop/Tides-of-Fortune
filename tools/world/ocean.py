"""Blender 5.3 • sea surface and clouds as seamless maps.

blender -b --factory-startup --python-exit-code 1 -P tools/world/ocean.py
assets/world/sea.png: slope x, slope z, foam lace, height of one patch of Blender's ocean simulation.
assets/world/clouds.png: billows, wisps and large weather fields for the sky shader.
"""
import sys
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import OUT

N = 1024
gen = np.random.default_rng(4)


def spectrum(power, low=1, high=N, seed=1):
    """Seamless cloud noise with a power law, mean 0, deviation 1."""
    g = np.random.default_rng(seed)
    f = np.fft.fftfreq(N) * N
    r = np.hypot(*np.meshgrid(f, f))
    a = np.where((r >= low) & (r <= high), np.maximum(r, 1) ** -power, 0)
    out = np.fft.ifft2(np.fft.fft2(g.normal(size=(N, N))) * a).real
    return (out - out.mean()) / out.std()


def worley(count, seed, second=False):
    """Distance to the nearest of count scattered points on a torus, 0…1."""
    g = np.random.default_rng(seed)
    k = int(round(np.sqrt(count)))
    grid = np.stack(np.meshgrid(np.arange(k), np.arange(k)), -1).reshape(-1, 2)
    pts = (grid + g.random((k * k, 2))) / k
    x = (np.arange(N) + .5) / N
    near = np.full((N, N), 9., np.float32)
    next_ = near.copy()
    for px, py in pts:
        dx = np.abs(x - px)
        dy = np.abs(x - py)
        dx = np.minimum(dx, 1 - dx)
        dy = np.minimum(dy, 1 - dy)
        # Only the surroundings of the point can be its cell.
        ix, iy = np.where(dx < 2.2 / k)[0], np.where(dy < 2.2 / k)[0]
        d = np.sqrt(dx[ix][None] ** 2 + dy[iy][:, None] ** 2).astype(np.float32) * k
        s = np.ix_(iy, ix)
        a, b = near[s], next_[s]
        next_[s] = np.where(d < a, a, np.minimum(b, d))
        near[s] = np.minimum(a, d)
    return next_ - near if second else near


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def swell():
    """Height field of a wind sea, 24 m wide, from the ocean modifier."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.mesh.primitive_plane_add()
    obj = bpy.context.object
    mod = obj.modifiers.new("Sea", "OCEAN")
    mod.geometry_mode = "GENERATE"
    mod.spatial_size = 24
    mod.size = 1.
    mod.resolution = mod.viewport_resolution = 22
    mod.depth = 200
    mod.wind_velocity = 5.2
    mod.wave_scale = 1.
    mod.wave_scale_min = .02
    mod.choppiness = 0.
    mod.wave_alignment = .25
    mod.random_seed = 3
    mod.time = 4.
    mesh = obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    p = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", p)
    p = p.reshape(-1, 3)
    n = int(round(np.sqrt(len(p))))
    order = np.lexsort((p[:, 0], p[:, 1]))
    h = p[order, 2].reshape(n, n)[:-1, :-1]
    print("OCEAN", h.shape, h.min(), h.max(), flush=True)
    # Periodic resampling in frequency space.
    m = h.shape[0]
    f = np.fft.fftshift(np.fft.fft2(h))
    big = np.zeros((N, N), complex)
    o = N // 2 - m // 2
    big[o:o + m, o:o + m] = f
    return np.fft.ifft2(np.fft.ifftshift(big)).real * (N / m) ** 2


def save(name, px):
    img = bpy.data.images.new(name, N, N, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "CHANNEL_PACKED"
    img.pixels.foreach_set(np.ascontiguousarray(np.clip(px, 0, 1)[::-1]).astype(np.float32).ravel())
    img.filepath_raw = str(OUT / (name + ".png"))
    img.file_format = "PNG"
    img.save()
    note = OUT / (name + ".png.import")
    if not note.exists():
        note.write_text('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality=true\ncompress/normal_map=2\nmipmaps/generate=true\nmipmaps/limit=-1\nprocess/fix_alpha_border=false\ndetect_3d/compress_to=0\n', encoding="utf-8")


def main():
    h = swell()
    h = h / h.std() * .085
    # Fine capillary ripples on top, sharper crests.
    h = h + .0045 * spectrum(1.35, 40, 260, 9)
    h = h + .35 * np.maximum(h, 0) ** 2 / .085
    step = 24 / N
    sx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * step)
    sz = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * step)
    print("SLOPE", np.abs(sx).max(), sx.std(), sz.std(), flush=True)
    warp = lambda a, s, k: a[(np.arange(N)[:, None] + (spectrum(2.2, 2, 40, s) * k)).astype(int) % N, (np.arange(N)[None] + (spectrum(2.2, 2, 40, s + 1) * k)).astype(int) % N]
    lace = np.zeros((N, N))
    for count, seed, w, wide in ((26 ** 2, 5, 1., .17), (52 ** 2, 6, .8, .2), (104 ** 2, 7, .55, .3)):
        e = 1 - smooth(0., wide, warp(worley(count, seed, True), seed * 3, 5.))
        lace = np.maximum(lace, e * w * smooth(-1.1, .8, spectrum(1.8, 2, 60, seed + 30)))
    lace = np.clip(lace + .2 * spectrum(1.1, 30, 400, 12) * lace, 0, 1)
    save("sea", np.stack([sx / 1.6 * .5 + .5, sz / 1.6 * .5 + .5, lace, np.clip(h / .7 + .5, 0, 1)], -1))
    puff = 1 - worley(8 ** 2, 21)
    puff = puff * .6 + (1 - worley(17 ** 2, 22)) * .27 + (1 - worley(36 ** 2, 23)) * .13
    base = spectrum(1.75, 2, 200, 24)
    billow = smooth(-2.1, 2.1, base * .62 + (puff - puff.mean()) / puff.std() * .72)
    wisps = smooth(-2.4, 2.4, spectrum(1.45, 6, 400, 25) * .7 + ((1 - worley(48 ** 2, 26)) - .55) * 1.6)
    fields = smooth(-2., 2., spectrum(2.3, 1, 30, 27))
    save("clouds", np.stack([billow, wisps, fields, np.ones_like(billow)], -1))
    print("SEA done", flush=True)


main()
