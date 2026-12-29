#!/usr/bin/env python3
"""The great rivers of the deserts on Earth: green valleys with dark water in them, drawn as curves.

bake_worlds.py uses basins() when it makes the whole map. Run by itself, this program repaints only the rivers of the finished map:
it covers what lies there with sand from beside it and draws the valleys anew. Run prepare_worlds.py after it.
"""
import pathlib
import numpy as np
from PIL import Image

# (lat, lon) from the source to the mouth, with the width of the green valley in degrees.
RIVERS = [
    (.13, [(4.9, 31.6), (7.0, 30.6), (9.5, 30.7), (9.6, 31.7), (11.8, 32.8), (13.2, 32.6), (15.6, 32.5), (16.7, 33.4), (17.7, 33.97), (18.8, 33.6), (19.5, 33.2), (18.7, 32.1), (18.0, 30.8), (19.2, 30.4), (20.7, 30.4),
           (21.8, 31.3), (22.6, 31.9), (24.1, 32.9), (25.3, 32.6), (26.1, 32.7), (26.1, 32.2), (27.2, 31.1), (28.1, 30.75), (29.1, 31.1), (30.2, 31.2)]),
    (.08, [(11.8, 34.6), (13.2, 33.9), (14.4, 33.4), (15.6, 32.5)]),
    (.10, [(37.4, 38.3), (36.4, 38.2), (35.9, 39.0), (35.3, 40.1), (34.4, 41.0), (34.0, 42.4), (33.3, 43.5), (32.4, 44.3), (31.3, 45.4), (31.0, 46.5), (30.5, 47.7)]),
    (.10, [(37.2, 42.1), (36.3, 43.1), (35.0, 43.5), (34.1, 43.9), (33.3, 44.4), (32.5, 45.8), (31.7, 47.1), (31.0, 47.5)]),
    (.15, [(33.8, 72.1), (32.6, 71.4), (31.0, 70.9), (29.4, 70.7), (28.4, 69.6), (27.6, 68.7), (26.5, 67.9), (25.4, 68.3), (24.3, 67.8)]),
    (.11, [(12.6, -8.0), (13.4, -6.2), (14.5, -4.3), (15.6, -4.1), (16.6, -3.2), (16.9, -1.6), (16.3, -.1), (14.9, .9), (13.5, 2.1), (12.0, 3.2), (10.7, 4.5), (9.1, 4.9), (7.8, 6.6)]),
]
DELTA = (30.95, 31.1, .85)   # of the Nile: lat, lon, reach


def curve(points, seed, step=.03):
    """A smooth line through all points with small bends of its own. Returns lat, lon."""
    p = np.array([points[0], *points, points[-1]], float); out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        t = np.linspace(0, 1, max(3, int(np.hypot(*(c - b)) / step)), endpoint=False)[:, None]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    q = np.concatenate(out); along = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; way = np.gradient(q, axis=0); way /= np.maximum(np.hypot(*way.T), 1e-6)[:, None]
    rng = np.random.default_rng(seed); bend = sum(.055 / k ** .7 * np.sin(along * 6.283 * k / 1.9 + rng.uniform(0, 6.283)) for k in (1, 2.3, 4.1))
    return (q + np.stack([-way[:, 1], way[:, 0]], 1) * bend[:, None]).T


def basins(lat, lon):
    """The green of the valleys and the water in them, 0 to 1, for rows of latitudes and columns of longitudes."""
    green = np.zeros((len(lat), len(lon)), np.float32); water = np.zeros_like(green)
    for n, (wide, points) in enumerate(RIVERS):
        la, lo = curve(points, 40 + n); rng = np.random.default_rng(90 + n); knots = rng.uniform(.6, 1.35, len(la) // 12 + 2); broad = wide * np.interp(np.arange(len(la)) / 12, np.arange(len(knots)), knots)
        for y, x, w in zip(la, lo, broad):
            r = .6; j = np.flatnonzero(abs(lat - y) < r); i = np.flatnonzero(abs(lon - x) < r); box = np.ix_(j, i)
            d = np.hypot(lat[j][:, None] - y, (lon[i][None] - x) * np.cos(np.radians(y)))
            green[box] = np.maximum(green[box], np.exp(-(d / w) ** 2)); water[box] = np.maximum(water[box], np.exp(-(d / .035) ** 2))
    y, x, r = DELTA; d = np.hypot(lat[:, None] - y, (lon[None] - x) * .86); fan = np.exp(-(d / r) ** 6) * np.clip((lat[:, None] - 30.05 - abs(lon[None] - x) * .75) * 6, 0, 1)
    return np.maximum(green, fan), water


def repaint(path):
    im = np.asarray(Image.open(path).convert("RGB")).astype(np.float32); H, W = im.shape[:2]; lat = 90 - (np.arange(H) + .5) * 180 / H; lon = (np.arange(W) + .5) * 360 / W - 180; per = W / 360
    # Green in dry land close to the old lines is what has to go.
    OLD = [((4.8, 31.7), (9.5, 31.4), (15.6, 32.5), (18.5, 33.6), (19.6, 32.2), (18.1, 30.8), (21.8, 31.3), (25.7, 32.7), (27.2, 31.1), (30, 31.2)), ((37.5, 38.5), (35.6, 40), (33.4, 43.4), (31, 46.9)),
           ((36.8, 42.4), (33.3, 44.4), (31, 47)), ((34, 71.5), (29.4, 71), (26, 68), (24.4, 67.8)), ((13.6, -7), (16.8, -3), (13, 3), (7.6, 6.6))]
    away = np.full((H, W), 9, np.float32)
    for pts in OLD:
        for (a, b), (c, d) in zip(pts, pts[1:]):
            for t in np.linspace(0, 1, 160):
                y, x = a + (c - a) * t, b + (d - b) * t; j = np.flatnonzero(abs(lat - y) < 1.6); i = np.flatnonzero(abs(lon - x) < 1.6); box = np.ix_(j, i); away[box] = np.minimum(away[box], np.hypot(lat[j][:, None] - y, lon[i][None] - x))
    y, x, _ = DELTA; away = np.minimum(away, np.maximum(0, np.hypot(lat[:, None] - y, lon[None] - x) - .9))
    dry = np.stack([np.asarray(Image.fromarray(im[..., k]).resize((W // 24, H // 24), Image.BOX).resize((W, H), Image.BICUBIC)) for k in range(3)], -1)
    sandy = np.clip((dry[..., 0] - dry[..., 1] - 12) / 14, 0, 1); lit = im.sum(-1); land = im[..., 0] > im[..., 2] + 4
    gone = np.clip((1.05 - away) / .45, 0, 1) * land * sandy; clean = im.copy(); left = gone > 0
    # Sand from beside the river: the first of several steps away that is not river itself.
    for dy, dx in ((0, 2.2), (0, -2.2), (1.8, 2.2), (-1.8, -2.2), (0, 3.4), (0, -3.4), (2.6, 0), (-2.6, 0), (3, 3), (-3, -3)):
        s = np.roll(im, (int(dy * per), int(dx * per)), (0, 1)); ok = left & (np.roll(away, (int(dy * per), int(dx * per)), (0, 1)) > 1.05) & (s[..., 0] > s[..., 2] + 50) & (s[..., 0] > s[..., 1] + 14); clean[ok] = s[ok]; left &= ~ok
    im = im + (clean - im) * gone[..., None]
    green, water = basins(lat, lon); rng = np.random.default_rng(5); grain = np.asarray(Image.fromarray(rng.uniform(.75, 1.1, (H // 2, W // 2)).astype(np.float32)).resize((W, H), Image.BILINEAR))
    dryness = np.clip((im[..., 0] - im[..., 1] - 6) / 20, 0, 1)
    k = np.clip(green * 1.25 * grain, 0, 1) * dryness * land; k = k ** 1.2 * .9
    im = im + (np.array((66, 84, 42), np.float32) - im) * k[..., None]; im = im + (np.array((26, 48, 50), np.float32) - im) * (water * .75 * np.maximum(k, .35) * land)[..., None]
    Image.fromarray(np.clip(im + .5, 0, 255).astype(np.uint8)).save(path, quality=93, method=6)


if __name__ == "__main__":
    repaint(pathlib.Path(__file__).resolve().parent.parent / "assets/worlds/earth_albedo.webp")
