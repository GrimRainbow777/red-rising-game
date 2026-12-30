"""Paints the skies behind the windows and the screens of the stages in sets.txt: dawn.png, dusk.png, night.png and red.png. usage: python paint.py"""
import pathlib
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom
HERE = pathlib.Path(__file__).parent; rng = np.random.default_rng(7)
def noise(h, w, cell, octaves=5):
    out = np.zeros((h, w)); amp = 1
    for _ in range(octaves):
        a = rng.random((max(2, int(h / cell[0]) + 3), max(2, int(w / cell[1]) + 3))); z = zoom(a, (h / (a.shape[0] - 2), w / (a.shape[1] - 2)), order=3)[:h, :w]; out += z * amp; amp *= .5; cell = (max(1.5, cell[0] / 2), max(1.5, cell[1] / 2))
    return (out - out.min()) / np.ptp(out)
def ramp(y, stops): return np.stack([np.interp(y, [s[0] for s in stops], [int(s[1][k:k + 2], 16) / 255 for s in stops]) for k in (0, 2, 4)], -1)
def save(c, name): Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).save(HERE / name)
def towers(c, base, n, high, wide, tint, haze):
    """Far towers against the light, each with a point."""
    h, w = c.shape[:2]
    for k in range(n):
        x = rng.random() * w; t = high * (.35 + .65 * rng.random() ** 2) * h; b = wide * (.5 + rng.random()) * w; top = int(base * h - t)
        for y in range(max(0, top), int(base * h)):
            u = (y - top) / t; half = b * (.12 + .88 * min(1, u * 1.5) ** .6) / 2; a, e = int(max(0, x - half)), int(min(w, x + half)); c[y, a:e] = c[y, a:e] * haze + np.array(tint) * (1 - haze)
    return c

h, w = 1280, 768; y = np.linspace(0, 1, h)[:, None] * np.ones((1, w)); x = np.linspace(0, 1, w)[None] * np.ones((h, 1))
c = ramp(y, [(0, "1d3566"), (.35, "5a6f9c"), (.58, "d39a78"), (.74, "ffcf8a"), (.80, "fff0c4"), (1, "e8a868")]); n = noise(h, w, (60, 260)); c += ((np.clip(n - .5, 0, 1) * 1.2) * np.exp(-((y - .5) / .28) ** 2))[..., None] * np.array([.9, .5, .3])
c = towers(c, .82, 15, .24, .05, (.62, .42, .36), .55); c = towers(c, .84, 10, .40, .045, (.42, .30, .34), .35); d = np.hypot((x - .5) * w, (y - .79) * h) / w; c += np.exp(-(d / .06) ** 2)[..., None] * 1.5 + np.exp(-d / .22)[..., None] * np.array([.75, .5, .25]); g = y > .84; c[g] = c[g] * .5 + np.array([.55, .36, .26]) * .45; save(c, "dawn.png")

h, w = 1024, 420; y = np.linspace(0, 1, h)[:, None] * np.ones((1, w)); c = ramp(y, [(0, "2a2b52"), (.4, "7a4f6e"), (.66, "e07a48"), (.80, "ffc070"), (1, "7a4334")]); n = noise(h, w, (40, 200)); c += (np.clip(n - .5, 0, 1) * np.exp(-((y - .55) / .25) ** 2))[..., None] * np.array([1.1, .5, .25]); c = towers(c, .86, 9, .30, .09, (.34, .20, .24), .45); c = towers(c, .9, 6, .42, .08, (.20, .13, .18), .2); g = y > .88; c[g] = np.array([.16, .10, .12]); save(c, "dusk.png")

h, w = 960, 1664; y, x = np.mgrid[0:h, 0:w]; c = ramp(y / h, [(0, "0a1130"), (.6, "1c2f66"), (1, "3a4f8c")]); star = rng.random((h, w)) > .9988; c += gaussian_filter(star * 9.0, 1.1)[..., None]
r = np.hypot(x - w * .5, y - h * .50) / (h * .375); n = noise(h, w, (150, 150)); disc = np.clip((1 - r) * h * .375, 0, 1)[..., None]; moon = np.array([.93, .90, .80]) * (.70 + .42 * n[..., None]) * (1 - .30 * np.clip(r, 0, 1)[..., None] ** 3)
for _ in range(26): cx, cy, q = w * .5 + rng.normal() * h * .19, h * .5 + rng.normal() * h * .19, h * (.008 + .035 * rng.random() ** 2); e = np.hypot(x - cx, y - cy) / q; moon -= (np.exp(-(e / .8) ** 4) * .10 - np.exp(-((e - 1.05) / .16) ** 2) * .10)[..., None]
c = c * (1 - disc) + moon * disc + np.exp(-np.clip(r - 1, 0, 9) * 3.4)[..., None] * np.array([.30, .32, .40]) * (1 - disc); hill = h * (.86 + .05 * np.sin(x / 190) + .035 * np.sin(x / 71 + 2)); c[y > hill] = np.array([.03, .045, .09]); save(c, "night.png")

h, w = 440, 740; y, x = np.mgrid[0:h, 0:w]; n = noise(h, w, (6, 90)); base = .62 + .38 * np.exp(-(((x / w - .5) / .5) ** 2 + ((y / h - .5) / .55) ** 2)); c = np.stack([.78 * base, .07 * base, .06 * base], -1) * (.72 + .45 * n[..., None])
for _ in range(9): a = rng.integers(0, h - 14); b = rng.integers(2, 12); c[a:a + b] = np.roll(c[a:a + b], rng.integers(-40, 40), 1) * (1.25 if rng.random() < .5 else .55)
save(c * (1 - .10 * (y % 6 < 2))[..., None], "red.png")
