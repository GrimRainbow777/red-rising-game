#!/usr/bin/env python3
"""Paints the shared surfaces of the city models: assets/city/city_color.webp and city_data.webp.

    python3 tools/city/textures.py [SIZE]        SIZE is the width of one layer in pixels

Both are sheets of 8 x 4 layers that Godot imports as texture arrays, so that every layer tiles on its own.
color: RGB color, A metal. data: RG normal, B roughness, A light (window glass, or the shape of a lamp).
The layers, their size in meters and their windows are listed in layers.py. Every pattern is computed here.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

from layers import LAYERS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "assets", "city")
N = int(sys.argv[1]) if len(sys.argv) > 1 else 768
Y, X = (np.mgrid[0:N, 0:N] + .5) / N       # Y counts from the top of the picture
Z = 1 - Y                                  # height on the wall


# ---------------------------------------------------------------- tools: everything wraps around

def noise(seed, lo, hi, slope=1.0, sx=1.0, sy=1.0):
    """Tiling noise with waves from lo to hi per tile, mean 0, spread 1. sx, sy stretch it."""
    r = np.random.default_rng(seed)
    fy = np.fft.fftfreq(N, 1 / N)[:, None] * sy
    fx = np.fft.fftfreq(N, 1 / N)[None, :] * sx
    f = np.hypot(fx, fy)
    amp = np.where((f >= lo) & (f <= hi), 1 / np.maximum(f, 1e-3) ** slope, 0)
    v = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * amp).real
    return (v - v.mean()) / (v.std() + 1e-9)


def blur(a, m):
    return ndimage.gaussian_filter(a, m * N, mode="wrap")


def step(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def cells(cols, rows, shift=False):
    """Cell numbers and the place inside the cell, 0..1. Rows count from the bottom."""
    r = np.floor(Z * rows).astype(int)
    x = X * cols + (r % 2) * .5 if shift else X * cols
    c = np.floor(x).astype(int) % cols
    return c, r, x - np.floor(x), Z * rows - r


def pick(seed, c, r, lo=0.0, hi=1.0):
    t = np.random.default_rng(seed).uniform(lo, hi, (64, 64))
    return t[r % 64, c % 64]


def box(u, v, u0, u1, v0, v1, soft=.004):
    """1 inside a rectangle, with a soft edge."""
    d = np.minimum(np.minimum(u - u0, u1 - u), np.minimum(v - v0, v1 - v))
    return step(d, -soft, soft)


def arch(u, v, u0, u1, v0, v1, aspect, soft=.006):
    """A window with a round top. aspect is the width of the cell over its height."""
    mid, r = (u0 + u1) / 2, (u1 - u0) / 2
    top = v1 - r * aspect
    d = np.where(v < top, np.minimum(np.minimum(u - u0, u1 - u), v - v0), r - np.hypot(u - mid, (v - top) / aspect))
    return step(d, -soft, soft)


def joints(cols, rows, w, shift=False, aspect=1.0):
    """1 on the panels, 0 in the joints. w is the half width of a joint in tiles."""
    _, _, u, v = cells(cols, rows, shift)
    d = np.minimum(np.minimum(u, 1 - u) / cols, np.minimum(v, 1 - v) / rows * aspect)
    return step(d, w * .5, w * 1.6)


def tone(*rgb):
    return np.ones((N, N, 3)) * (np.array(rgb) / 255.)


def over(a, b, m):
    m = m[..., None] if a.ndim == 3 else m
    return a * (1 - m) + b * m


class Face:
    """One layer while it is painted."""

    def __init__(self, color, rough=.7, metal=0.0):
        self.c = color.copy()
        self.h = np.zeros((N, N))
        self.r = np.full((N, N), rough)
        self.m = np.full((N, N), metal)
        self.l = np.zeros((N, N))

    def put(self, mask, color=None, rough=None, metal=None, light=None):
        if color is not None:
            self.c = over(self.c, color if isinstance(color, np.ndarray) else tone(*color), mask)
        if rough is not None:
            self.r = over(self.r, rough, mask)
        if metal is not None:
            self.m = over(self.m, metal, mask)
        if light is not None:
            self.l = over(self.l, light, mask)
        return self

    def shade(self, k):
        self.c = self.c * (k[..., None] if isinstance(k, np.ndarray) else k)
        return self

    def glass(self, mask, seed=1, blue=(92, 116, 138), metal=.8):
        """Coated window glass: it mirrors the sky, and it is marked in the light channel."""
        g = tone(*blue) * (1 + .10 * noise(seed, 1, 6)[..., None])
        return self.put(mask, g, .10, metal, 1.0)


GOLD = (214, 168, 84)


def dirt(f, seed, k, warm=(58, 46, 36)):
    """Streaks that run down and blotches."""
    s = noise(seed, 2, 90, .8, 1, 9)
    b = noise(seed + 1, 1, 24, 1.1)
    m = np.clip(step(s * .6 + b * .7, .2, 2.4) * k, 0, 1)
    f.put(m, warm)
    f.r = np.clip(f.r + m * .15, 0, 1)
    return f


# ---------------------------------------------------------------- the layers

def marble():
    w1, w2 = noise(3, 1, 10, 1.4), noise(4, 1, 10, 1.4)
    v = np.abs(noise(5, 1, 14, 1.3) + .5 * w1)
    vein = 1 - step(v, .0, .10)
    fine = 1 - step(np.abs(noise(6, 2, 30, 1.2) + .4 * w2), .0, .07)
    c, r, _, _ = cells(4, 4)
    f = Face(tone(236, 230, 219) * (1 + .018 * w1 + .012 * noise(7, 8, 80, .8))[..., None], .34)
    f.shade(pick(1, c, r, .955, 1.02))
    f.put(vein * .34, (168, 160, 152)).put(fine * .20, (196, 172, 130))
    j = joints(4, 4, .0022)
    f.h += j * .010
    f.put((1 - j) * .55, (120, 108, 92), .7)
    return f


def ashlar():
    f = Face(tone(214, 200, 176) * (1 + .05 * noise(11, 3, 40, 1) + .03 * noise(12, 40, 220, .3))[..., None], .78)
    c, r, _, _ = cells(4, 8, True)
    f.shade(pick(2, c, r, .88, 1.05))
    j = joints(4, 8, .0045, True)
    f.h += blur(j, .003) * .030 + .0022 * noise(13, 10, 120, .7)
    f.put((1 - j) * .6, (112, 96, 78))
    return dirt(f, 14, .22)


def gold():
    f = Face(tone(*GOLD) * (1 + .03 * noise(21, 1, 20, 1) + .02 * noise(22, 4, 200, .5, .1, 1))[..., None], .27, 1.0)
    f.r += .05 * noise(23, 2, 60, .9)
    j = joints(4, 4, .003)
    f.h += j * .010
    f.put((1 - j) * .6, (120, 78, 30), .5)
    return f


def palace():
    f = marble()
    f.h[:] = 0
    c, r, u, v = cells(2, 2)
    f.shade(1.0)
    # pilasters stand out, a gold band and a cornice end every floor
    pil = box(np.minimum(u, 1 - u), v, -1, .10, -1, .90)
    flute = .5 + .5 * np.cos(np.minimum(u, 1 - u) * 2 * np.pi / .034)
    f.h += pil * (.020 - .004 * flute)
    band = box(u, v, -1, 2, .905, 2)
    f.h += band * .030 + box(u, v, -1, 2, .955, 2) * .016
    f.put(box(u, v, -1, 2, .925, .94), GOLD, .3, 1.0)
    f.put(box(np.minimum(u, 1 - u), v, -1, .115, .855, .90), GOLD, .3, 1.0)
    # the frame, the window, its bars and the sill
    frame = arch(u, v, .20, .80, .10, .86, .8)
    win = arch(u, v, .255, .745, .14, .825, .8)
    f.h += frame * .012 - win * .040
    f.put(frame * (1 - win), (244, 239, 228), .4)
    f.glass(win, 31)
    bar = np.maximum(box(np.abs(u - .5), v, -1, .008, .12, .83), box(u, np.abs((v * 5) % 1 - .5), .25, .75, -1, .022))
    f.put(bar * win, GOLD, .35, 1.0, 0.0)
    f.h += bar * win * .012
    sill = box(u, v, .17, .83, .075, .115)
    f.h += sill * .03
    cav = np.clip(1 + (f.h - blur(f.h, .012)) * 14, .55, 1.08)
    return f.shade(cav)


def curtain():
    f = Face(tone(34, 44, 56), .08, .7)
    c, r, u, v = cells(8, 4)
    f.glass(np.ones((N, N)), 41, (104, 134, 158))
    f.shade(pick(3, c, r, .82, 1.15))
    span = box(u, v, -1, 2, -1, .20)
    f.put(span, (58, 60, 64), .3, .7, 0.0)
    f.put(box(u, v, -1, 2, .195, .225), GOLD, .3, 1, 0)
    mul = box(np.minimum(u, 1 - u), v, -1, .045, -1, 2)
    big = box(np.minimum((X * 2) % 1, 1 - (X * 2) % 1), v, -1, .022, -1, 2)
    f.put(np.maximum(mul, big), GOLD, .32, 1, 0)
    f.h += mul * .012 + big * .02 + span * .006
    return f


def grid():
    f = Face(tone(206, 198, 184) * (1 + .03 * noise(51, 2, 60, .8))[..., None], .72)
    c, r, u, v = cells(4, 4)
    f.shade(pick(4, c, r, .95, 1.03))
    f.h += box(np.minimum(u, 1 - u), v, -1, .11, -1, 2) * .014
    f.h += box(u, v, -1, 2, .90, 2) * .020
    win = box(u, v, .20, .80, .20, .84)
    f.h -= win * .035
    f.glass(win, 52)
    bar = np.maximum(box(np.abs(u - .5), v, -1, .016, .2, .84), box(u, np.abs(v - .62), .2, .8, -1, .010))
    f.put(bar * win, (92, 94, 96), .4, .8, 0.0)
    f.h += box(u, v, .17, .83, .155, .20) * .02
    side = box(u, v, .20, .80, .06, .15) * 1.0
    f.put(side * .35, (150, 142, 130))
    f.shade(np.clip(1 + (f.h - blur(f.h, .012)) * 12, .5, 1.06))
    return dirt(f, 53, .28)


def strip():
    f = Face(tone(188, 192, 194) * (1 + .02 * noise(61, 2, 40, .8))[..., None], .45, .25)
    c, r, u, v = cells(4, 4)
    win = box(u, v, -1, 2, .34, .86)
    f.h -= win * .03
    f.glass(win, 62)
    f.put(box(np.minimum(u, 1 - u), v, -1, .02, .34, .86), (70, 74, 80), .4, .8, 0)
    f.put(box(np.abs((u * 2) % 1 - .5), v, -1, .018, .34, .86) * win, (80, 84, 90), .4, .8, 0)
    f.h += box(u, v, -1, 2, .27, .34) * .02
    j = box(np.minimum(u, 1 - u), v, -1, .008, -1, .30)
    f.put(j * .6, (90, 92, 94))
    f.h -= j * .01
    f.shade(np.clip(1 + (f.h - blur(f.h, .012)) * 12, .5, 1.06))
    return dirt(f, 63, .22)


def panel():
    f = Face(tone(126, 132, 138) * (1 + .03 * noise(71, 2, 60, .8))[..., None], .42, .7)
    c, r, u, v = cells(4, 4)
    f.shade(pick(5, c, r, .86, 1.08))
    fin = box(np.minimum(u, 1 - u), v, -1, .06, -1, 2)
    f.put(fin, (176, 160, 128), .36, .9)
    f.h += fin * .03
    win = box(u, v, .14, .60, .14, .88)
    f.h -= win * .02
    f.glass(win, 72)
    f.put(box(u, np.abs(v - .5), .14, .60, -1, .012), (84, 88, 94), .4, .8, 0)
    slat = box(u, v, .68, .88, .18, .84)
    f.h -= slat * (.008 + .008 * (np.sin(v * np.pi * 40) > 0))
    f.put(slat * .5, (70, 74, 80))
    f.put(box(u, v, -1, 2, .955, 2), (90, 94, 100))
    f.shade(np.clip(1 + (f.h - blur(f.h, .012)) * 12, .5, 1.06))
    return dirt(f, 73, .3)


def roof():
    f = Face(tone(120, 118, 114) * (1 + .06 * noise(81, 3, 90, .7) + .04 * noise(82, 80, 300, 0))[..., None], .9)
    c, r, u, v = cells(3, 3)
    f.shade(pick(6, c, r, .86, 1.06))
    j = joints(3, 3, .004)
    f.h += j * .01
    f.put((1 - j) * .6, (64, 62, 60))
    pud = step(noise(83, 1, 8, 1.4), .7, 1.6)
    f.put(pud * .4, (74, 74, 74), .45)
    return f


def steel():
    f = Face(tone(142, 150, 158) * (1 + .025 * noise(91, 2, 60, .8) + .015 * noise(92, 4, 250, .4, .1, 1))[..., None], .4, .85)
    c, r, u, v = cells(4, 4)
    f.shade(pick(7, c, r, .88, 1.06))
    j = joints(4, 4, .0028)
    f.h += j * .012
    f.put((1 - j) * .7, (58, 62, 68), .7)
    bolt = step(.030 - np.hypot(np.abs(u - .5) - .44, np.abs(v - .5) - .44), 0, .008)
    f.h += bolt * .010
    f.put(bolt * .4, (90, 96, 102))
    return dirt(f, 93, .18)


def rust():
    f = Face(tone(84, 82, 80) * (1 + .05 * noise(101, 2, 60, .8))[..., None], .62, .7)
    c, r, u, v = cells(3, 4, True)
    f.shade(pick(8, c, r, .74, 1.14))
    b = np.clip(step(noise(102, 1, 60, 1.0) * .7 + noise(103, 2, 80, .8, 1, 8) * .5, .3, 1.8), 0, 1)
    f.put(b * .85, tone(126, 74, 42) * (1 + .15 * noise(104, 10, 200, .5))[..., None], .92, .05)
    j = joints(3, 4, .0035, True)
    f.h += j * .014 + b * .002 * noise(105, 30, 300, .2)
    f.put((1 - j) * .8, (34, 30, 28), .9)
    du = np.minimum(u, 1 - u) / 3
    row = step(.0052 - np.hypot(du - .012, ((v * 8) % 1 - .5) / 32), 0, .002)
    f.h += row * .010
    return f


def slum():
    f = Face(tone(138, 126, 112) * (1 + .06 * noise(111, 2, 90, .8))[..., None], .88)
    c, r, u, v = cells(4, 4)
    pc = pick(9, c, r)
    f.shade(pick(10, c, r, .84, 1.06))
    w0, w1 = pick(11, c, r, .16, .28), pick(12, c, r, .66, .84)
    v0, v1 = pick(13, c, r, .28, .38), pick(14, c, r, .72, .82)
    win = box(u, v, w0, w1, v0, v1)
    edge = box(u, v, w0 - .035, w1 + .035, v0 - .04, v1 + .04)
    f.put(edge, (84, 80, 76), .6, .4)
    f.h += edge * .010 - win * .03
    f.glass(win, 112, (58, 62, 64), .6)
    f.put(box(np.abs(u - (w0 + w1) / 2), v, -1, .014, v0, v1), (60, 58, 56), .7, .4, 0)
    board = win * (pc > .86)
    f.put(board, tone(96, 72, 50) * (1 + .1 * noise(113, 2, 100, .3, .2, 4))[..., None], .9, 0, 0)
    ac = box(u, v, .60, .86, .10, .25) * (pick(15, c, r) > .55)
    f.put(ac, (108, 106, 102), .6, .5)
    f.h += ac * .035 - ac * .008 * (np.sin(v * np.pi * 90) > 0)
    slab = box(u, v, -1, 2, .95, 2)
    f.h += slab * .02
    f.put(slab * .4, (100, 92, 84))
    pipe = box(np.abs(X - .247), v, -1, .008, -1, 2)
    f.h += pipe * .03
    f.put(pipe, (84, 66, 52), .7, .5)
    f.shade(np.clip(1 + (f.h - blur(f.h, .012)) * 12, .45, 1.06))
    return dirt(f, 114, .75, (44, 36, 30))


def patch():
    f = Face(tone(110, 106, 100), .75, .4)
    c, r, u, v = cells(4, 4)
    c2, r2, u2, v2 = cells(8, 8, True)
    k = pick(16, c2, r2)
    pal = np.array([[118, 112, 104], [96, 84, 72], [88, 94, 96], [126, 94, 66], [104, 108, 100], [80, 76, 74]]) / 255.
    f.c = pal[(k * 6).astype(int) % 6] * (1 + .06 * noise(121, 2, 90, .7))[..., None]
    rib = np.where(k > .5, np.sin(X * np.pi * 2 * 96), 0)
    f.h += rib * .003 + pick(17, c2, r2, 0, .010)
    j = joints(8, 8, .0018, True)
    f.put((1 - j) * .7, (40, 34, 30))
    has = pick(18, c, r) > .22
    win = box(u, v, .24, .68, .36, .76) * has
    f.put(box(u, v, .20, .72, .31, .81) * has, (66, 64, 62), .6, .6)
    f.h += box(u, v, .20, .72, .31, .81) * has * .012 - win * .028
    f.glass(win, 122, (54, 58, 60), .6)
    f.put(box(np.abs(u - .46), v, -1, .014, .36, .76) * has, (52, 50, 48), .7, .4, 0)
    f.shade(np.clip(1 + (f.h - blur(f.h, .012)) * 12, .45, 1.06))
    return dirt(f, 123, .8, (46, 34, 26))


def corrugated():
    f = Face(tone(122, 124, 124) * (1 + .04 * noise(131, 2, 60, .8))[..., None], .55, .75)
    f.h += .010 * np.sin(X * np.pi * 2 * 20)
    f.shade(1 + .10 * np.sin(X * np.pi * 2 * 20))
    c, r, u, v = cells(2, 2)
    f.shade(pick(19, c, r, .84, 1.05))
    e = box(u, v, -1, 2, -1, .014)
    f.put(e * .7, (44, 42, 40))
    b = step(noise(132, 1, 60, .9, 1, 5), .6, 2)
    f.put(b * .8, (122, 76, 46), .9, .1)
    return f


def concrete():
    f = Face(tone(152, 148, 140) * (1 + .05 * noise(141, 2, 90, .8) + .03 * noise(142, 80, 300, 0))[..., None], .86)
    c, r, u, v = cells(3, 3)
    f.shade(pick(20, c, r, .90, 1.05))
    j = joints(3, 3, .003)
    f.h += j * .008 + .001 * noise(143, 20, 200, .4)
    f.put((1 - j) * .6, (80, 76, 72))
    hole = step(.022 - np.hypot(np.abs(u - .5) - .25, np.abs(v - .5) - .25), 0, .008)
    f.h -= hole * .010
    f.put(hole * .6, (74, 70, 66))
    return dirt(f, 144, .45)


def shops():
    f = Face(tone(74, 68, 62), .6, .3)
    c, r, u, v = cells(3, 1)
    f.shade(1 + .05 * noise(151, 2, 80, .8))
    pier = box(np.minimum(u, 1 - u), v, -1, .045, -1, 2)
    f.put(pier, (156, 146, 130), .7, 0)
    f.h += pier * .03
    win = box(u, v, .07, .68, .10, .70)
    door = box(u, v, .73, .92, .02, .70)
    f.glass(np.maximum(win, door), 152, (64, 62, 58), .5)
    f.put(box(np.abs((u * 6.5) % 1 - .5), v, -1, .028, .08, .70), (54, 50, 46), .5, .6, 0)
    # goods behind the glass
    goods = step(noise(153, 14, 60, .4), .4, 1.0) * box(u, v, .08, .67, .11, .36)
    f.put(goods * .75, (120, 92, 60), .7, 0)
    f.h -= np.maximum(win, door) * .03
    sign = box(u, v, .07, .93, .76, .92)
    pal = np.array([[196, 148, 70], [96, 128, 150], [170, 84, 60]]) / 255.
    f.c = over(f.c, pal[c % 3], sign)
    f.m = over(f.m, 0, sign)
    f.l = np.maximum(f.l, sign * .8)
    g = step(noise(154, 16, 60, .6, 1, .6), .7, 1.1) * box(u, v, .12, .88, .79, .89)
    f.put(g, (250, 240, 220), None, None, 1.0)
    f.h += sign * .03
    return f


def armor():
    f = Face(tone(92, 98, 106) * (1 + .03 * noise(161, 2, 60, .8))[..., None], .5, .6)
    # plates with slanted joints
    s = (X * 2 + np.where((Z * 4) % 2 < 1, (Z * 4) % 1, 1 - (Z * 4) % 1) * .35) % 1
    d = np.minimum(np.minimum(s, 1 - s) / 2, np.minimum((Z * 4) % 1, 1 - (Z * 4) % 1) / 4)
    j = step(d, .002, .008)
    r = np.floor(Z * 4).astype(int)
    c = np.floor(X * 2 + np.where((Z * 4) % 2 < 1, (Z * 4) % 1, 1 - (Z * 4) % 1) * .35).astype(int) % 2
    f.shade(pick(21, c, r, .80, 1.12))
    f.h += j * .018
    f.put((1 - j) * .8, (36, 40, 46), .8)
    b = step(.0075 - np.hypot(np.minimum(s, 1 - s) / 2 - .022, (((Z * 12) % 1) - .5) / 12), 0, .003)
    f.h += b * .008
    return dirt(f, 163, .35)


def vent():
    f = Face(tone(86, 90, 94), .55, .75)
    c, r, u, v = cells(2, 2)
    f.shade(1 + .04 * noise(171, 2, 80, .7))
    inn = box(u, v, .08, .92, .08, .92)
    s = (v * 9) % 1
    f.h += inn * (s * .020 - .024)
    f.shade(over(np.ones((N, N)), .35 + .65 * s, inn))
    return dirt(f, 172, .3)


def tiles():
    f = Face(tone(166, 92, 62) * (1 + .05 * noise(181, 2, 90, .7))[..., None], .75)
    c, r, u, v = cells(12, 8)
    f.shade(pick(22, c, r, .78, 1.12))
    hump = np.sin(u * np.pi) ** .7
    f.h += hump * .012 + (1 - v) * .010
    f.shade(.62 + .38 * hump).shade(.75 + .25 * step(v, 0, .25))
    return f


def paving():
    f = Face(tone(190, 180, 164) * (1 + .04 * noise(191, 2, 90, .8))[..., None], .75)
    c, r, u, v = cells(6, 6, True)
    f.shade(pick(23, c, r, .86, 1.06))
    j = joints(6, 6, .003, True)
    f.h += j * .008
    f.put((1 - j) * .6, (104, 94, 82))
    return f


def mosaic():
    f = marble()
    u, v = X * 2 % 1 - .5, Z * 2 % 1 - .5
    d, q = np.hypot(u, v), np.abs(u) + np.abs(v)
    dark = tone(96, 60, 52) * (1 + .1 * noise(201, 2, 60, .8))[..., None]
    f.put(step(.012 - np.abs(d - .40), 0, .006), (70, 74, 84), .3)
    f.put(step(.02 - np.abs(q - .30), 0, .006), dark, .3)
    f.put(step(.16 - q, 0, .006), GOLD, .3, .9)
    f.put(step(.10 - q, 0, .006), (60, 66, 78), .3, 0)
    f.put(step(.09 - (np.abs(np.abs(u) - .5) + np.abs(np.abs(v) - .5)), 0, .006), dark, .3)
    return f


def crops():
    f = Face(tone(92, 68, 48) * (1 + .1 * noise(211, 3, 120, .7))[..., None], .95)
    s = np.abs((X * 8) % 1 - .5)
    leaf = step(.34 - s + .10 * noise(212, 12, 80, .5), 0, .12)
    f.put(leaf, tone(82, 118, 48) * (1 + .22 * noise(213, 16, 160, .3))[..., None], .85)
    f.h += leaf * (.03 + .010 * noise(214, 16, 160, .3))
    return f


def rock():
    a = noise(221, 1, 120, 1.5)
    rid = -np.abs(noise(222, 1, 40, 1.3))
    f = Face(tone(142, 122, 104) * (1 + .10 * a + .08 * rid + .05 * noise(223, 40, 250, .2))[..., None], .92)
    f.h += .016 * a + .018 * rid
    crack = 1 - step(np.abs(noise(224, 1, 24, 1.2)), 0, .06)
    f.put(crack * .5, (70, 58, 50))
    f.h -= crack * .012
    return f


def leaf():
    a = noise(231, 12, 90, .4)
    f = Face(tone(66, 92, 44) * (1 + .32 * a + .10 * noise(232, 1, 8, 1))[..., None], .8)
    f.h += a * .012
    return f


def pad():
    f = concrete()
    f.shade(.62)
    d = np.hypot(X - .5, Y - .5)
    a = np.arctan2(Y - .5, X - .5) * 180 / np.pi
    f.put(step(.008 - np.abs(d - .42), 0, .003), (226, 214, 180), .6)
    f.put(step(.004 - np.abs(d - .30), 0, .002), (226, 214, 180), .6)
    f.put(step(.006 - np.abs(d - .455), 0, .003) * ((a % 15) < 9), (214, 150, 50), .6)
    f.put(step(.05 - np.abs(d - .36), 0, .003) * (np.abs((a % 90) - 45) < 1.5), (226, 214, 180), .6)
    lamp = step(.012 - np.hypot(((a % 30) - 15) * np.pi / 180 * .475, d - .475), 0, .004)
    f.put(lamp, (255, 220, 160), .3, 0, 1.0)
    f.put(step(np.hypot(X - .5, Y - .5) - .20, -.3, 0) * 0)
    v1 = box(np.abs(X - .5), Y, -1, .02, .34, .66, .002)
    v2 = box(np.abs(np.abs(X - .5) + (Y - .5) * .5 - .07), Y, -1, .02, .36, .64, .002)
    f.put(np.maximum(v1 * 0, v2), (226, 214, 180), .6)
    f.put(np.minimum(1, step(d, .47, .54)) * .5, (60, 56, 52))
    return f


def lamp(rgb):
    f = Face(tone(*rgb), .4)
    f.l[:] = 1
    j = joints(2, 2, .004)
    f.put((1 - j) * .4, (120, 110, 100))
    return f


def paint():
    f = Face(tone(226, 226, 224) * (1 + .012 * noise(281, 1, 40, 1))[..., None], .34, .1)
    j = joints(3, 3, .0022)
    c, r, _, _ = cells(3, 3)
    f.shade(pick(24, c, r, .95, 1.02))
    f.h += j * .008
    f.put((1 - j) * .6, (96, 98, 102))
    return dirt(f, 282, .12)


def cloth():
    f = Face(tone(222, 212, 192), .92)
    f.put(step(np.sin(X * np.pi * 2 * 4), -.05, .05), (150, 60, 44))
    f.shade(1 + .05 * noise(291, 30, 200, .2))
    f.h += .004 * np.sin(Y * np.pi * 2 * 6)
    return f


def signs():
    """Glowing boards with made-up marks: bars, rings, arrows. No words."""
    f = Face(tone(18, 20, 26), .3, .3)
    c, r, u, v = cells(4, 4)
    pal = np.array([[255, 176, 84], [92, 200, 230], [255, 96, 72], [240, 226, 190], [120, 220, 150], [226, 130, 210]]) / 255.
    k = (pick(25, c, r) * 6).astype(int) % 6
    col = pal[k]
    inn = box(u, v, .06, .94, .08, .92)
    kind = (pick(26, c, r) * 4).astype(int) % 4
    d = np.hypot(u - .5, v - .5)
    m0 = box(u, (v * 6) % 1, .15, pick(27, c, r + (v * 6).astype(int), .5, .85), .25, .7, .02)
    m1 = np.maximum(step(.03 - np.abs(d - .30), 0, .012), step(.12 - d, 0, .012))
    m2 = step(.05 - np.abs(((np.abs(u - .5) + v) * 3) % 1 - .5) * .3, 0, .012) * box(u, v, .15, .85, .15, .85)
    m3 = box((u * 5) % 1, v, .2, .75, .18, pick(28, c + (u * 5).astype(int), r, .35, .85), .03)
    m = np.choose(kind, [m0, m1, m2, m3]) * inn
    edge = inn * (1 - box(u, v, .09, .91, .12, .88))
    f.c = over(f.c, col * .30, inn)
    f.c = over(f.c, col, np.clip(m + edge, 0, 1))
    f.l = np.clip(inn * .16 + m + edge, 0, 1)
    return f


def macro():
    """Not a surface: large soft noise that breaks up the repeats. R blotches, G streaks, B fine."""
    f = Face(tone(128, 128, 128), .5)
    return f


NAMES = {n: i for i, n in enumerate(LAYERS)}
PAINT = {"lamp": lambda: lamp((255, 214, 150)), "lampcool": lambda: lamp((150, 214, 255)), "lampred": lambda: lamp((255, 92, 48))}


def main():
    color = np.zeros((4 * N, 8 * N, 4), np.uint8)
    data = np.zeros((4 * N, 8 * N, 4), np.uint8)
    for name, i in NAMES.items():
        at = (slice(i // 8 * N, i // 8 * N + N), slice(i % 8 * N, i % 8 * N + N))
        f = PAINT.get(name, globals().get(name))()
        wide, tall = LAYERS[name][0], LAYERS[name][1]
        # height is written in tiles, so the slope only needs the shape of the tile
        gx = (np.roll(f.h, -1, 1) - np.roll(f.h, 1, 1)) * N / 2
        gy = (np.roll(f.h, 1, 0) - np.roll(f.h, -1, 0)) * N / 2 * wide / tall
        k = 1 / np.sqrt(1 + gx * gx + gy * gy)
        nx, ny = -gx * k, -gy * k
        if name == "macro":
            d = np.stack([.5 + .22 * noise(1, 1, 12, 1.3), .5 + .22 * noise(2, 3, 120, .8, 1, 12), .5 + .2 * noise(9, 8, 90, .6), np.ones((N, N))], -1)
        else:
            q = 24                                   # rounding keeps the file small, and nobody sees it
            d = np.stack([np.round(nx * q) / q * .5 + .5, np.round(ny * q) / q * .5 + .5, np.round(f.r * 24) / 24, np.round(f.l * 15) / 15], -1)
        c = np.concatenate([f.c, f.m[..., None]], -1)
        color[at] = np.clip(c * 255 + .5, 0, 255).astype(np.uint8)
        data[at] = np.clip(d * 255 + .5, 0, 255).astype(np.uint8)
        print(name, i, flush=True)
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(color).save(os.path.join(OUT, "city_color.webp"), quality=90, alpha_quality=90, method=4, exact=True)
    Image.fromarray(data).save(os.path.join(OUT, "city_data.webp"), lossless=True, quality=60, method=3, exact=True)


if __name__ == "__main__":
    main()
