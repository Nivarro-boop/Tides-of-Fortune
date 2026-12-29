"""Paints the two pictures of the figure from the free templates: python tools/figure/atlas.py

figure_c: colour, alpha = share of the dye. Dyed places hold a quarter of their brightness against the mean of the region.
figure_n: slope (red, green), roughness (blue), metal (alpha).
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
from base import *
Image.MAX_IMAGE_PIXELS = None
OUT = os.path.join(ROOT, 'Unity', 'Tides', 'Assets', 'Resources', 'assets', 'figure')
HERE_ = PAGES
SIDE = 4096


def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def picture(path, n, mode='RGB'): return np.asarray(Image.open(path).convert(mode).resize((n, n), Image.LANCZOS)).astype('f4') / 255
def region(n, skins):
    im = Image.new('L', (n, n)); d = ImageDraw.Draw(im)
    for s in skins:
        uv = s.uv * n
        for t in s.tri: d.polygon([tuple(uv[i]) for i in t], fill=255, outline=255)
    from scipy.ndimage import binary_dilation
    return binary_dilation(np.asarray(im) > 0, iterations=4)


def main():
    os.makedirs(OUT, exist_ok=True)
    C = np.zeros((SIDE, SIDE, 4), 'f4'); N = np.zeros((SIDE, SIDE, 4), 'f4'); N[..., :2] = .5; N[..., 2] = .7
    def lay(key, rgb, mask, normal, rough, metal=0.):
        x, y, n = HERE_[key]; q = (slice(y, y + n), slice(x, x + n)); C[q][..., :3] = srgb(rgb); C[q][..., 3] = mask; N[q][..., :2] = normal[..., :2]; N[q][..., 2] = rough; N[q][..., 3] = metal
    for key, sex, tail in (('m', 'Male', ''), ('f', 'Female', '_BaseColor')):
        c = lin(picture(f'{BODY}/T_Superhero_{sex}_Dark{tail}.png', 2048)); n = picture(f'{BODY}/T_Superhero_{sex}_Normal.png', 2048); r = picture(f'{BODY}/T_Superhero_{sex}_Roughness.png', 2048)[..., 1]
        lum = c.mean(-1); cloth = (c.max(-1) - c.min(-1) < .035) & (lum < .12); skin = ~cloth; mean = c[skin].reshape(-1, 3).mean(0); ratio = c / mean
        ratio[cloth] = 1; lay(key, ratio / 4, 1., n, np.clip(r * .85, .35, .8))
    P = os.path.dirname(file('wear', 'x')); c = lin(picture(P + '/T_Peasant_BaseColor.png', 2048)); n = picture(P + '/T_Peasant_Normal.png', 2048); o = picture(P + '/T_Peasant_ORM.png', 2048)
    legs, feet = [region(2048, [read(file('wear', f'{s}_Peasant_{k}'))[0][1] for s in ('Male', 'Female')]) for k in ('Legs', 'Feet')]; mask = np.zeros(legs.shape, 'f4'); rgb = c * o[..., :1]
    rgb[legs] = rgb[legs] / rgb[legs].mean(0) / 4; mask[legs] = 1
    lum = rgb[feet].mean(-1, keepdims=True); metal = o[..., 2][feet][:, None] > .5; brown = np.array([1.45, .92, .60]); rgb[feet] = np.where(metal, rgb[feet], lum * brown * .85); mask[feet] = 0
    lay('w', rgb, mask, n, np.clip(o[..., 1], .3, .95), o[..., 2])
    c = lin(picture(P + '/T_Ranger_BaseColor.png', 1024)); n = picture(P + '/T_Ranger_Normal.png', 1024); o = picture(P + '/T_Ranger_ORM.png', 1024); lay('r', c * o[..., :1], 0., n, np.clip(o[..., 1], .25, .95), o[..., 2])
    for key, k in (('h1', 1), ('h2', 2)): c = lin(picture(f'{BODY}/T_Hair_{k}_BaseColor.png', 1024)); g = c.mean(-1, keepdims=True); n = picture(f'{BODY}/T_Hair_{k}_Normal.png', 1024); lay(key, np.repeat((g / g.mean()) ** 1.7 / 4, 3, -1), 1., n, .5)
    c = lin(picture(f'{BODY}/T_Eye_Brown.png', 256)); n = picture(f'{BODY}/T_Eye_Normal.png', 256); lay('e', c, 0., n, .16)
    for name, a in (('figure_c', C), ('figure_n', N)): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1'), 'RGBA').save(os.path.join(OUT, name + '.png'), compress_level=6)
    print({f: os.path.getsize(os.path.join(OUT, f)) // 1024 for f in os.listdir(OUT) if f.endswith('.png')})


if __name__ == '__main__': main()
