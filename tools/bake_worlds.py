#!/usr/bin/env python3
"""Bakes every planet, moon, cloud, ring and star texture in assets/worlds/.

    python3 tools/bake_worlds.py                 all worlds at full size
    python3 tools/bake_worlds.py mars jupiter    only the named ones
    python3 tools/bake_worlds.py --size 1024 --out /tmp/x mars     quick look

Inputs: tools/worlds.json (provinces), tools/earth_land.json (Natural Earth,
public domain). Everything else is computed: noise is evaluated in 3D on the
unit sphere, so maps wrap at the edges and do not pinch at the poles.

Maps are equirectangular: x=0 is longitude -180, y=0 is latitude +90.
Longitude lon, latitude lat is the unit vector
    (cos lat * sin lon,  sin lat,  cos lat * cos lon).
"""
import json
import math
import os
import sys
import time

import numpy as np
from numba import njit, prange
from PIL import Image
from scipy import ndimage
from scipy.spatial import cKDTree

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "assets", "worlds")
SIZE = 4096                    # width of the large maps
F32 = np.float32
D2R = math.pi / 180

# ---------------------------------------------------------------- noise

_FM = dict(fastmath=True, cache=True, nogil=True)


@njit(inline="always", fastmath=True)
def _hash(ix, iy, iz, seed):
    h = (ix * 374761393 + iy * 668265263 + iz * 1440662683 + seed * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 16)) * 668265263) & 0xFFFFFFFF
    return h ^ (h >> 15)


@njit(inline="always", fastmath=True)
def _grad(h, x, y, z):
    h &= 15
    u = x if h < 8 else y
    v = y if h < 4 else (x if (h == 12 or h == 14) else z)
    return (u if (h & 1) == 0 else -u) + (v if (h & 2) == 0 else -v)


@njit(fastmath=True, cache=True)
def noise3(x, y, z, seed):
    """Gradient noise, about -1..1."""
    fx = math.floor(x); fy = math.floor(y); fz = math.floor(z)
    ix = int(fx); iy = int(fy); iz = int(fz)
    x = F32(x - fx); y = F32(y - fy); z = F32(z - fz)
    one = F32(1)
    u = x * x * x * (x * (x * F32(6) - F32(15)) + F32(10))
    v = y * y * y * (y * (y * F32(6) - F32(15)) + F32(10))
    w = z * z * z * (z * (z * F32(6) - F32(15)) + F32(10))
    a = _grad(_hash(ix, iy, iz, seed), x, y, z)
    b = _grad(_hash(ix + 1, iy, iz, seed), x - one, y, z)
    c = _grad(_hash(ix, iy + 1, iz, seed), x, y - one, z)
    d = _grad(_hash(ix + 1, iy + 1, iz, seed), x - one, y - one, z)
    e = _grad(_hash(ix, iy, iz + 1, seed), x, y, z - one)
    f = _grad(_hash(ix + 1, iy, iz + 1, seed), x - one, y, z - one)
    g = _grad(_hash(ix, iy + 1, iz + 1, seed), x, y - one, z - one)
    h = _grad(_hash(ix + 1, iy + 1, iz + 1, seed), x - one, y - one, z - one)
    a += u * (b - a); c += u * (d - c); e += u * (f - e); g += u * (h - g)
    a += v * (c - a); e += v * (g - e)
    return a + w * (e - a)


@njit(parallel=True, **_FM)
def _fbm(X, Y, Z, freq, octs, gain, lac, seed, mode):
    H, W = X.shape
    out = np.empty((H, W), np.float32)
    for j in prange(H):
        for i in range(W):
            x = X[j, i] * freq; y = Y[j, i] * freq; z = Z[j, i] * freq
            s = F32(0); amp = F32(1); tot = F32(0); w = F32(1)
            for o in range(octs):
                n = noise3(x + 17.3 * o, y - 9.1 * o, z + 4.7 * o, seed + o * 31)
                if mode == 0:                          # plain
                    s += amp * n; tot += amp
                elif mode == 1:                        # ridged multifractal
                    r = F32(1) - abs(n) * F32(1.25)
                    if r < 0:
                        r = F32(0)
                    r = r * r * w
                    s += amp * r; tot += amp
                    w = r * F32(2)
                    if w > 1:
                        w = F32(1)
                else:                                  # billow
                    s += amp * abs(n); tot += amp
                amp *= gain
                # rotate the domain a little each octave to hide the lattice
                nx = (F32(0.80) * y + F32(0.60) * z) * lac
                ny = (F32(-0.80) * x + F32(0.36) * y - F32(0.48) * z) * lac
                nz = (F32(-0.60) * x - F32(0.48) * y + F32(0.64) * z) * lac
                x = nx; y = ny; z = nz
            out[j, i] = s / tot if mode else s
    return out


class Grid:
    """Unit vectors and helpers for one map resolution."""

    def __init__(self, w):
        self.W, self.H = w, w // 2
        self.lon = (((np.arange(w) + 0.5) / w) * 360 - 180).astype(F32)
        self.lat = (90 - ((np.arange(w // 2) + 0.5) / (w // 2)) * 180).astype(F32)
        cl, sl = np.cos(self.lat * D2R), np.sin(self.lat * D2R)
        self.cos = cl.astype(F32)
        self.X = np.outer(cl, np.sin(self.lon * D2R)).astype(F32)
        self.Y = np.repeat(sl[:, None], w, 1).astype(F32)
        self.Z = np.outer(cl, np.cos(self.lon * D2R)).astype(F32)
        self.LAT = np.repeat(self.lat[:, None], w, 1)
        self.LON = np.repeat(self.lon[None, :], w // 2, 0)
        self.maxoct = lambda f: max(1, int(math.log2(w / (2 * math.pi) * 0.62 / f)) + 1)

    def fbm(self, freq, octs=20, gain=0.5, lac=2.0, seed=0, warp=None, mode=0):
        n = min(octs, self.maxoct(freq))
        X, Y, Z = warp if warp is not None else (self.X, self.Y, self.Z)
        return _fbm(X, Y, Z, F32(freq), n, F32(gain), F32(lac), seed, mode)

    def ridged(self, freq, octs=20, gain=0.5, lac=2.0, seed=0, warp=None):
        return self.fbm(freq, octs, gain, lac, seed, warp, 1)

    def billow(self, freq, octs=20, gain=0.5, lac=2.0, seed=0, warp=None):
        return self.fbm(freq, octs, gain, lac, seed, warp, 2)

    def warp(self, amp, freq, octs=4, seed=0, gain=0.5, base=None):
        X, Y, Z = base if base is not None else (self.X, self.Y, self.Z)
        return (X + F32(amp) * self.fbm(freq, octs, gain, seed=seed, warp=base),
                Y + F32(amp) * self.fbm(freq, octs, gain, seed=seed + 101, warp=base),
                Z + F32(amp) * self.fbm(freq, octs, gain, seed=seed + 202, warp=base))

    def dist(self, lat, lon, warp=None):
        """Angular distance in degrees to a point."""
        X, Y, Z = warp if warp is not None else (self.X, self.Y, self.Z)
        v = vec(lat, lon)
        d = np.sqrt((X - v[0]) ** 2 + (Y - v[1]) ** 2 + (Z - v[2]) ** 2)
        return (2 * np.arcsin(np.minimum(d * 0.5, 1)) / D2R).astype(F32)

    def blur(self, a, deg):
        """Gaussian blur with a constant radius on the sphere."""
        H, W = a.shape
        s = deg / 180 * H
        if s < 0.3:
            return a.copy()
        pad = min(H, int(s * 3.5) + 1)
        top = np.roll(a[:pad][::-1], W // 2, 1)
        bot = np.roll(a[-pad:][::-1], W // 2, 1)
        b = ndimage.gaussian_filter1d(np.concatenate([top, a, bot]), s, axis=0, truncate=3.4)[pad:-pad]
        f = np.fft.rfft(b, axis=1)
        k = np.arange(f.shape[1])
        sx = np.minimum(s / np.maximum(self.cos, 1e-3), W)[:, None]
        f *= np.exp(-0.5 * (k[None, :] * 2 * math.pi / W * sx) ** 2)
        return np.fft.irfft(f, W, axis=1).astype(F32)


def vec(lat, lon):
    lat, lon = np.asarray(lat) * D2R, np.asarray(lon) * D2R
    return np.array([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)])


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return (t * t * (3 - 2 * t)).astype(F32)


def lerp(a, b, t):
    return a + (b - a) * t


def ramp(x, stops):
    """Colour ramp in linear steps: stops = [(pos, (r, g, b)), ...] with 0..255 colours."""
    p = [s[0] for s in stops]
    return np.stack([np.interp(x, p, [s[1][c] for s in stops]) for c in range(3)], -1).astype(F32)


def mix(img, col, t):
    """Blend a colour (tuple or image) over img by mask t."""
    c = np.asarray(col, F32)
    return img + (c - img) * np.asarray(t, F32)[..., None]


# ---------------------------------------------------------------- output

def path(name):
    os.makedirs(OUT, exist_ok=True)
    return os.path.join(OUT, name)


def to8(a):
    return np.clip(np.rint(a), 0, 255).astype(np.uint8)


def save_webp(name, img, q):
    Image.fromarray(to8(img), "RGB").save(path(name), quality=q, method=5)


def shrink(img, w):
    if img.shape[1] == w:
        return img
    k = img.shape[1] // w
    H, W = img.shape[:2]
    return img.reshape(H // k, k, W // k, k, -1).mean((1, 3)).reshape(H // k, W // k, *img.shape[2:]).astype(F32)


def normals(g, h, strength, flat=None):
    """Tangent space normal map from a height field, slopes measured on the sphere."""
    H, W = h.shape
    top = np.roll(h[:1], W // 2, 1)
    bot = np.roll(h[-1:], W // 2, 1)
    p = np.concatenate([top, h, bot])
    dn = (p[:-2] - p[2:]) * F32(0.5)
    de = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * F32(0.5) / np.maximum(g.cos, 0.02)[:, None]
    s = F32(strength * W / 4096 * 1.0)
    if flat is not None:
        s = s * (1 - flat)
    nx, ny = -de * s, -dn * s
    inv = 1 / np.sqrt(nx * nx + ny * ny + 1)
    return np.stack([nx * inv, ny * inv, inv], -1) * 127.5 + 127.5


# ---------------------------------------------------------------- provinces

PROV = json.load(open(os.path.join(HERE, "worlds.json"), encoding="utf-8"))


def seeds_of(world):
    return [p for p in PROV if p["World"].lower() == world and not p["Satellite"]]


@njit(parallel=True, **_FM)
def _voronoi(X, Y, Z, sv, sid, sw, n):
    """Squared chord distance to every province (min over its seeds, scaled by weight)."""
    H, W = X.shape
    d = np.empty((n, H, W), np.float32)
    for j in prange(H):
        for i in range(W):
            il = F32(1) / math.sqrt(X[j, i] ** 2 + Y[j, i] ** 2 + Z[j, i] ** 2)
            x = X[j, i] * il; y = Y[j, i] * il; z = Z[j, i] * il
            for k in range(n):
                d[k, j, i] = F32(99)
            for s in range(len(sid)):
                q = math.sqrt((x - sv[s, 0]) ** 2 + (y - sv[s, 1]) ** 2 + (z - sv[s, 2]) ** 2) - sw[s]
                if q < d[sid[s], j, i]:
                    d[sid[s], j, i] = q
    return d


def provinces(g, world, helpers=(), warp_seed=0, amp=1.0):
    """Returns (index map, distance stack, province list). helpers: (id, lat, lon, weight)."""
    ps = seeds_of(world)
    ids = [p["Id"] for p in ps]
    pts = [(k, p["Lat"], p["Lon"], 0.0) for k, p in enumerate(ps)]
    pts += [(ids.index(h[0]), h[1], h[2], h[3] if len(h) > 3 else 0.0) for h in helpers]
    sv = np.array([vec(p[1], p[2]) for p in pts], F32)
    # Pull the warp to zero next to the real seeds so that each stays well inside.
    a = np.full((g.H, g.W), amp, F32)
    for p in ps:
        a *= 0.25 + 0.75 * smooth(2, 14, g.dist(p["Lat"], p["Lon"]))
    w1 = [g.fbm(1.9, 2, 0.5, seed=900 + warp_seed + c * 7) for c in range(3)]
    w2 = [g.fbm(7.0, 5, 0.55, seed=950 + warp_seed + c * 7) for c in range(3)]
    q = [b + a * (0.11 * u + 0.034 * v) for b, u, v in zip((g.X, g.Y, g.Z), w1, w2)]
    d = _voronoi(q[0], q[1], q[2], sv, np.array([p[0] for p in pts]), np.array([p[3] for p in pts], F32), len(ps))
    idx = np.argmin(d, 0).astype(np.int32)
    idx = drop_enclaves(idx, d)
    return idx, d, ps


def label_wrap(mask):
    lab, n = ndimage.label(mask, np.ones((3, 3)))
    if n == 0:
        return lab, 0
    parent = np.arange(n + 1)

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    L, R = lab[:, 0], lab[:, -1]
    for a, b in zip(L, R):
        if a and b:
            ra, rb = find(a), find(b)
            if ra != rb:
                parent[max(ra, rb)] = min(ra, rb)
    for row in (lab[0], lab[-1]):              # everything in a pole row touches the pole
        u = np.unique(row[row > 0])
        for b in u[1:]:
            ra, rb = find(u[0]), find(b)
            if ra != rb:
                parent[max(ra, rb)] = min(ra, rb)
    root = np.array([find(a) for a in range(n + 1)])
    return root[lab], n


def drop_enclaves(idx, d):
    """Keep only the largest part of every province; give the rest to a neighbour."""
    bad = np.zeros(idx.shape, bool)
    for k in range(d.shape[0]):
        lab, _ = label_wrap(idx == k)
        c = np.bincount(lab.ravel())
        c[0] = 0
        if len(c) > 1:
            bad |= (idx == k) & (lab != c.argmax())
    if bad.any():
        near = ndimage.distance_transform_edt(bad, return_distances=False, return_indices=True)
        idx = idx[near[0], near[1]]
    return idx


def crossings(g, val_a, val_b, axis, mask):
    """Unit vectors of zero crossings between neighbour pixels along an axis."""
    j, i = np.nonzero(mask)
    a, b = val_a[j, i].astype(np.float64), val_b[j, i].astype(np.float64)
    den = a - b
    t = np.where(np.abs(den) > 1e-9, a / np.where(den == 0, 1, den), 0.5)
    t = np.where((t < 0) | (t > 1), 0.5, t)
    lat = g.lat[j].astype(np.float64)
    lon = g.lon[i].astype(np.float64)
    if axis == 1:
        lon = lon + t * 360 / g.W
    else:
        lat = lat - t * 180 / g.H
    return vec(lat, lon).T


def border_points(g, idx, d):
    pts = []
    for axis in (0, 1):
        o = np.roll(idx, -1, axis)
        m = idx != o
        if axis == 0:
            m[-1] = False
        j, i = np.nonzero(m)
        a, b = idx[j, i], o[j, i]
        j2, i2 = (j + 1, i) if axis == 0 else (j, (i + 1) % g.W)
        ga = np.zeros(idx.shape, F32); gb = np.zeros(idx.shape, F32)
        ga[j, i] = d[a, j, i] - d[b, j, i]
        gb[j, i] = d[a, j2, i2] - d[b, j2, i2]
        pts.append(crossings(g, ga, gb, axis, m))
    return np.concatenate(pts)


def coast_points(g, h):
    pts = []
    for axis in (0, 1):
        o = np.roll(h, -1, axis)
        m = (h > 0) != (o > 0)
        if axis == 0:
            m[-1] = False
        pts.append(crossings(g, h, o, axis, m))
    return np.concatenate(pts)


def arc_to(g, pts, maxdeg):
    """Degrees of arc from each pixel of g to the nearest point, capped."""
    if len(pts) == 0:
        return np.full((g.H, g.W), maxdeg, F32)
    t = cKDTree(pts)
    q = np.stack([g.X, g.Y, g.Z], -1).reshape(-1, 3)
    lim = 2 * math.sin(maxdeg * D2R / 2)
    d, _ = t.query(q, distance_upper_bound=lim, workers=4)
    d = np.minimum(d, lim)
    return (2 * np.arcsin(d / 2) / D2R).reshape(g.H, g.W).astype(F32)


def write_fields(world, g, idx, d, ps, h01, sea, lights):
    """ids.png and fields.png. sea: signed height above water at g's size, or None."""
    lut = np.array([p["Id"] for p in ps], np.uint8)
    Image.fromarray(lut[idx], "L").save(path(f"{world}_ids.png"), optimize=True)
    f = Grid(g.W // 2)
    r = arc_to(f, border_points(g, idx, d), 3.0) / 3.0 * 255
    if sea is None:
        c = np.full((f.H, f.W), 255, F32)
    else:
        sg = np.where(shrink(sea, f.W) > 0, 1, -1)
        c = arc_to(f, coast_points(g, sea), 3.0) / 3.0
        c = np.where(sg > 0, 128 + 127 * c, 128 - 128 * c)
    if lights.shape[1] != f.W:
        lights = shrink(lights, f.W)
    out = np.stack([r, c, shrink(h01, f.W) * 255, lights * 255], -1)
    Image.fromarray(to8(out), "RGBA").save(path(f"{world}_fields.png"), optimize=True)
