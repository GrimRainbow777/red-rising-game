#!/usr/bin/env python3
"""Bakes the repeating close-up textures in assets/worlds/detail/.

    python3 tools/bake_detail.py              all of them
    python3 tools/bake_detail.py rock sea     only the named ones

The globe lays these over the large maps when the camera comes near. Each is a square that repeats without a seam:
red and green are the slope to the right and up, blue is the height, alpha is how light the ground is.
"streets" is different: a gray picture of a city at night, used to break the soft lights of the large maps into streets.
Everything is computed from noise. Nothing is downloaded.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage
from scipy.spatial import cKDTree

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "worlds", "detail")
N = 1024
F = np.float32
YY, XX = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N, indexing="ij")


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gradient(freq, seed, x=XX, y=YY):
    """Gradient noise that repeats after 1, about -1..1."""
    rng = np.random.default_rng(seed)
    a = rng.random((freq, freq)) * 2 * np.pi
    gx, gy = np.cos(a), np.sin(a)
    px, py = x * freq, y * freq
    ix, iy = np.floor(px).astype(int), np.floor(py).astype(int)
    fx, fy = px - ix, py - iy
    u, v = fx ** 3 * (fx * (fx * 6 - 15) + 10), fy ** 3 * (fy * (fy * 6 - 15) + 10)

    def dot(ox, oy):
        i, j = (iy + oy) % freq, (ix + ox) % freq
        return gx[i, j] * (fx - ox) + gy[i, j] * (fy - oy)
    return 1.5 * ((dot(0, 0) * (1 - u) + dot(1, 0) * u) * (1 - v) + (dot(0, 1) * (1 - u) + dot(1, 1) * u) * v)


def fbm(freq, octs, gain, seed, x=XX, y=YY):
    s, amp, tot = 0, 1, 0
    for o in range(octs):
        if freq * 2 ** o > N // 3:
            break
        s = s + amp * gradient(freq * 2 ** o, seed + o * 7, x, y); tot += amp; amp *= gain
    return s / tot


def ridged(freq, octs, gain, seed, x=XX, y=YY):
    s, amp, tot, w = 0, 1, 0, 1
    for o in range(octs):
        if freq * 2 ** o > N // 3:
            break
        r = np.clip(1 - np.abs(gradient(freq * 2 ** o, seed + o * 7, x, y)) * 1.5, 0, 1) ** 2 * w
        s = s + amp * r; tot += amp; amp *= gain; w = np.clip(r * 2, 0, 1)
    return s / tot


def bent(amp, freq, octs, seed):
    return XX + amp * fbm(freq, octs, .5, seed), YY + amp * fbm(freq, octs, .5, seed + 50)


def blur(a, s):
    return ndimage.gaussian_filter(a, s, mode="wrap")


def flat(a, s):
    """Takes out everything broader than s pixels, so that the repetition cannot be seen from afar."""
    a = a - blur(a, s)
    return a / a.std()


def save(name, h, tone, steep):
    """h: height with a spread of about 1. steep: how strong the slopes are."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5; dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * .5   # up is up
    nx, ny = -dx * steep, -dy * steep
    k = 1 / np.sqrt(nx * nx + ny * ny + 1)
    hs = np.clip(.5 + (h - np.median(h)) / (np.percentile(h, 99) - np.percentile(h, 1)) * .9, 0, 1)
    ts = np.clip(.5 + .16 * (tone - tone.mean()) / tone.std(), 0, 1)
    img = np.stack([nx * k * .5 + .5, ny * k * .5 + .5, hs, ts], -1)
    Image.fromarray(np.rint(np.clip(img, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".webp"), quality=90, method=6, exact=True)


def points(n, seed):
    p = np.random.default_rng(seed).random((n, 2))
    t = cKDTree(p, boxsize=1)
    return p, t


def craters(h, n, rmin, rmax, seed, depth=.22, power=2.0):
    """Bowls with raised rims, the small ones over the large ones."""
    rng = np.random.default_rng(seed)
    r = rmin * (1 - rng.random(n) * (1 - (rmin / rmax) ** power)) ** (-1 / power)
    for k in np.argsort(-r):
        R = r[k] * N; cx, cy = rng.random(2) * N; m = int(R * 2.4) + 2
        jj = np.arange(int(cy) - m, int(cy) + m + 1); ii = np.arange(int(cx) - m, int(cx) + m + 1)
        if len(jj) > N:
            continue
        dy, dx = np.meshgrid((jj - cy) / R, (ii - cx) / R, indexing="ij")
        a = np.arctan2(dy, dx); d = np.hypot(dx, dy) * (1 + .05 * np.sin(a * 3 + k) + .03 * np.sin(a * 7 + k * 2.3))
        age = rng.uniform(.25, 1)
        bowl = np.where(d < 1, d ** 2.2 * 1.25 - 1.0, .25 * np.exp(-(d - 1) * 4.5)) * depth * R * age
        w = 1 - smooth(1.6, 2.35, d)
        at = np.ix_(jj % N, ii % N)
        h[at] += bowl * w
    return h


def rock():
    x, y = bent(.035, 5, 5, 1)
    big = ridged(6, 7, .52, 10, x, y)
    x2, y2 = bent(.012, 14, 4, 2)
    gully = ridged(19, 5, .55, 20, x2, y2)
    grain = fbm(70, 3, .6, 30)
    h = 26 * big + 9 * gully * (1 - .5 * big) + 1.5 * grain
    strata = np.sin(big * 46 + 2.5 * fbm(8, 4, .5, 41))
    h = h - blur(h, 150); h += .35 * strata
    tone = flat(h, 14) * .55 + flat(fbm(11, 6, .62, 44), 90) * .7 + .35 * strata * smooth(.35, .7, big) + .3 * grain
    save("rock", h, tone, .62)


def regolith():
    h = 3.2 * flat(fbm(7, 4, .45, 100), 120)
    h = craters(h, 3400, .0045, .075, 101, .34, 1.7)
    h += .16 * flat(fbm(120, 2, .6, 103), 20)
    d, _ = points(5200, 104)[1].query(np.stack([YY, XX], -1).reshape(-1, 2)); d = d.reshape(N, N) * N       # scattered boulders
    pick = np.exp(-(d / 1.6) ** 2)
    h += 1.1 * pick * smooth(.05, .5, fbm(9, 3, .5, 105))
    tone = flat(fbm(9, 7, .6, 106), 120) * .75 + flat(h, 7) * .55 + .7 * pick
    save("regolith", h, tone, .62)


def flora():
    """Woods, clearings and open country seen from above."""
    q = np.stack([YY, XX], -1).reshape(-1, 2)

    def domes(n, seed, R):
        p, t = points(n, seed); d, i = t.query(q)
        size = np.random.default_rng(seed + 1).uniform(.65, 1.15, n)[i]
        return (np.sqrt(np.clip(1 - (d * N / (R * size)) ** 2, 0, 1)) * size).reshape(N, N), (np.random.default_rng(seed + 2).random(n)[i]).reshape(N, N)
    a, ta = domes(15000, 200, 5.6); b, tb = domes(42000, 210, 3.2)
    x, y = bent(.03, 6, 5, 220)
    wood = smooth(-.10, .16, fbm(5, 7, .60, 221, x, y))
    land = 9 * flat(fbm(6, 6, .5, 230), 140)
    h = land + wood * (3.4 + 4.6 * np.maximum(a, .72 * b)) + (1 - wood) * .6 * fbm(90, 2, .5, 231)
    tone = -1.15 * wood + .30 * wood * (ta - .5) + .55 * wood * np.maximum(a, .8 * b) + .45 * flat(fbm(13, 6, .6, 232), 80) * (1 - .6 * wood)
    tone -= .8 * smooth(.10, .02, np.abs(gradient(5, 240, x, y)))                 # brooks between the hills
    save("flora", h, flat(tone, 170), .42)


def sea():
    """Wind waves: a sum of random swells, longer ones higher, most of them along the wind."""
    rng = np.random.default_rng(300)
    kx = np.fft.fftfreq(N, 1 / N)[None, :]; ky = np.fft.fftfreq(N, 1 / N)[:, None]; k = np.hypot(kx, ky); k[0, 0] = 1
    along = np.abs((kx * .83 + ky * .55) / k)
    amp = k ** -2.35 * np.exp(-(11 / k) ** 2) * np.exp(-(k / 260) ** 2) * (.10 + along ** 3); amp[0, 0] = 0
    h = np.real(np.fft.ifft2(amp * np.exp(2j * np.pi * rng.random((N, N)))))
    h = h / h.std() * 3.2
    save("sea", h, flat(h, 40), .55)


def streets():
    """Avenues that ring and cross a city, blocks between them, and single lamps."""
    q = np.stack([YY, XX], -1).reshape(-1, 2)
    x, y = bent(.045, 4, 4, 402)
    n = 90; p, t = points(n, 400); d, i = t.query(np.stack([y, x], -1).reshape(-1, 2) % 1, k=2)
    apart = np.abs(p[i[:, 0]] - p[i[:, 1]]); apart = np.hypot(*np.minimum(apart, 1 - apart).T)
    gap = ((d[:, 1] ** 2 - d[:, 0] ** 2) / (2 * apart) * N).reshape(N, N); cell = i[:, 0].reshape(N, N)      # exact distance to the middle of the avenue
    rng = np.random.default_rng(401); turn = rng.random(n) * np.pi / 2; wide = rng.uniform(14, 26, n); busy = rng.uniform(.15, 1, n)
    dy = (YY - p[cell, 0] + .5) % 1 - .5; dx = (XX - p[cell, 1] + .5) % 1 - .5
    c, s = np.cos(turn[cell]), np.sin(turn[cell]); u, v = (dx * c + dy * s) * N / wide[cell], (dy * c - dx * s) * N / wide[cell]

    def line(a, w):
        return np.exp(-((a - np.rint(a)) * wide[cell] / w) ** 2)
    small = np.maximum(line(u, 1.15), line(v, 1.15)); fine = np.maximum(line(u * 3, 2.4), line(v * 3, 2.4))
    avenue = np.exp(-(gap / 1.0) ** 2) * (.45 + .55 * smooth(-.3, .3, fbm(6, 4, .6, 421)))
    _, t2 = points(9000, 410); d2, j = t2.query(q); lamp = (np.exp(-(d2 * N / 1.35) ** 2) * np.random.default_rng(411).random(9000)[j] ** 3).reshape(N, N)
    crowd = .25 + .95 * smooth(-.25, .35, fbm(7, 5, .6, 420))
    img = .85 * avenue + (.50 * small + .17 * fine) * busy[cell] * crowd + 1.5 * lamp * crowd + .035 * crowd
    img = blur(img, .55)
    print("streets: middle", round(float(np.clip(img, 0, 1).mean()), 4))
    Image.fromarray(np.rint(np.clip(img, 0, 1) * 255).astype(np.uint8), "L").save(os.path.join(OUT, "streets.webp"), quality=88, method=6)


JOBS = dict(rock=rock, regolith=regolith, flora=flora, sea=sea, streets=streets)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:] or JOBS:
        JOBS[name](); print(name, flush=True)
