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

import earth_rivers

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
    soft = 1 / np.sqrt(1 + (nx * nx + ny * ny) * F32(0.45))       # tame cliffs
    nx, ny = nx * soft, ny * soft
    inv = 1 / np.sqrt(nx * nx + ny * ny + 1)
    return np.stack([nx * inv, ny * inv, inv], -1) * 127.5 + 127.5


# ---------------------------------------------------------------- provinces

PROV = json.load(open(os.path.join(HERE, "worlds.json"), encoding="utf-8"))


def named(*names):
    """The numbers of provinces, by name."""
    return [next(p["Id"] for p in PROV if p["Name"] == n) for n in names]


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

# ---------------------------------------------------------------- terrain

def up2(a):
    """Double the resolution of a map (cubic), respecting the wrap and the poles."""
    p = 4
    W = a.shape[1]
    b = np.concatenate([np.roll(a[:p][::-1], W // 2, 1), a, np.roll(a[-p:][::-1], W // 2, 1)])
    b = np.concatenate([b[:, -p:], b, b[:, :p]], 1)
    b = ndimage.zoom(b, 2, order=3, grid_mode=True, mode="nearest")
    return b[2 * p:-2 * p, 2 * p:-2 * p].astype(F32)


_DJ = np.array([-1, 1, 0, 0, -1, -1, 1, 1])
_DI = np.array([0, 0, -1, 1, -1, 1, -1, 1])


@njit(cache=True, nogil=True)
def _flood(h, outlet, order, parent, lev, fill):
    """Priority flood from the outlets with a bucket queue: gives a drainage order in
    which every cell comes after the cell it drains to, and fills depressions."""
    H, W = h.shape
    NL = 1 << 17
    lo = h.min(); hi = h.max()
    k = (NL - 1) / max(hi - lo, 1e-9)
    head = np.full(NL, -1, np.int32); tail = np.full(NL, -1, np.int32)
    nxt = np.full(H * W, -1, np.int32)
    seen = np.zeros(H * W, np.uint8)
    for j in range(H):
        for i in range(W):
            if outlet[j, i]:
                c = j * W + i
                q = int((h[j, i] - lo) * k)
                seen[c] = 1; lev[c] = q; parent[c] = c; fill[j, i] = h[j, i]
                if head[q] < 0:
                    head[q] = c
                else:
                    nxt[tail[q]] = c
                tail[q] = c
    n = 0
    for q in range(NL):
        while head[q] >= 0:
            c = head[q]
            head[q] = nxt[c]
            order[n] = c; n += 1
            cj = c // W; ci = c - cj * W
            for m in range(8):
                j = cj + _DJ[m]
                if j < 0 or j >= H:
                    continue
                i = (ci + _DI[m]) % W
                b = j * W + i
                if seen[b]:
                    continue
                seen[b] = 1
                parent[b] = c
                ql = int((h[j, i] - lo) * k)
                if ql <= q:
                    ql = q
                    fill[j, i] = max(h[j, i], fill[cj, ci])
                else:
                    fill[j, i] = h[j, i]
                lev[b] = ql
                nxt[b] = -1
                if head[ql] < 0:
                    head[ql] = b
                else:
                    nxt[tail[ql]] = b
                tail[ql] = b
    return n


@njit(parallel=True, cache=True, nogil=True, fastmath=True)
def _receivers(h, fill, lev, parent, cosl, step, rec, dist, seed):
    H, W = h.shape
    for j in prange(H):
        dx = step * max(cosl[j], 0.02)
        dd = math.sqrt(dx * dx + step * step)
        for i in range(W):
            c = j * W + i
            p = parent[c]
            best = 0.0; r = p
            if p != c:
                for m in range(8):
                    jj = j + _DJ[m]
                    if jj < 0 or jj >= H:
                        continue
                    b = jj * W + (i + _DI[m]) % W
                    if lev[b] < lev[c]:
                        L = step if m < 2 else (dx if m < 4 else dd)
                        s = (fill[j, i] - fill[jj, (i + _DI[m]) % W]) / L
                        s *= 0.75 + 0.5 * ((_hash(b, m, 3, seed) & 1023) / 1023.0)
                        if s > best:
                            best = s; r = b
            rec[c] = r
            rj = r // W; di = abs(r - rj * W - i); dj = abs(rj - j)
            dist[c] = step if di == 0 else (dx if dj == 0 else dd)


@njit(cache=True, nogil=True, fastmath=True)
def _carve(h, n, order, rec, dist, cosl, step, K, up, area, m, talus):
    H, W = h.shape
    hf = h.ravel(); Kf = K.ravel(); uf = up.ravel(); af = area.ravel()
    for j in range(H):
        for i in range(W):
            area[j, i] = step * step * max(cosl[j], 0.01)
    for q in range(n - 1, -1, -1):
        c = order[q]
        r = rec[c]
        if r != c:
            af[r] += af[c]
    for q in range(n):
        c = order[q]
        r = rec[c]
        if r == c:
            continue
        z = hf[c] + uf[c]
        if z > hf[r]:
            f = Kf[c] * af[c] ** m / dist[c]
            z = (z + f * hf[r]) / (1 + f)
            lim = hf[r] + talus * dist[c]
            if z > lim:
                z = lim + (z - lim) * F32(0.5)
        hf[c] = z


def erode(g, h, K, up, iters, m=0.5, sea=0.0, talus=9.0, seed=0, deep=None):
    """Stream power erosion on the sphere. Returns (height, drainage area in square degrees)."""
    H, W = h.shape
    h = h.astype(F32).copy()
    K = np.broadcast_to(np.asarray(K, F32), h.shape).copy()
    up = np.broadcast_to(np.asarray(up, F32), h.shape).copy()
    N = H * W
    order = np.empty(N, np.int32); parent = np.empty(N, np.int32); lev = np.empty(N, np.int32)
    rec = np.empty(N, np.int32); dist = np.empty(N, F32); fill = np.empty((H, W), F32); area = np.empty((H, W), F32)
    # Water is routed over a slightly rough copy: on flat ground it then wanders
    # like a real stream instead of following the grid.
    rough = np.random.default_rng(seed + 1).random((H, W), F32) * F32(0.022 * (1024 / 2 / H) ** 0.7)
    for it in range(iters):
        out = (h <= sea) if deep is None else ((h <= sea) | deep)
        n = _flood(np.where(out, h, h + rough), out, order, parent, lev, fill)
        _receivers(h, fill, lev, parent, g.cos, 180.0 / H, rec, dist, seed + it // 6)
        _carve(h, n, order, rec, dist, g.cos, F32(180.0 / H), K, up, area, F32(m), F32(talus))
    return h, area


@njit(cache=True, nogil=True, fastmath=True)
def _stamp(h, X, Y, Z, latv, C, seed, fresh, floor):
    """Stamps impact craters. C rows: x y z radius(rad) depth rim age floorflat."""
    H, W = h.shape
    for k in range(C.shape[0]):
        cx, cy, cz, R, depth, rim, age, flat = C[k]
        reach = R * 2.6
        lat = math.asin(min(1.0, max(-1.0, cy)))
        lon = math.atan2(cx, cz)
        j0 = max(0, int((math.pi / 2 - lat - reach) / math.pi * H))
        j1 = min(H - 1, int((math.pi / 2 - lat + reach) / math.pi * H) + 1)
        # level of the ground under the crater
        jc = min(H - 1, max(0, int((math.pi / 2 - lat) / math.pi * H)))
        base = 0.0
        for m in range(8):
            a = m * math.pi / 4
            la = lat + math.sin(a) * R * 1.05
            jj = min(H - 1, max(0, int((math.pi / 2 - la) / math.pi * H)))
            lo = lon + math.cos(a) * R * 1.05 / max(math.cos(la), 0.02)
            base += h[jj, int((lo + math.pi) / (2 * math.pi) * W) % W]
        base /= 8
        fq = 1.6 / R
        for j in range(j0, j1 + 1):
            cl = max(math.cos(latv[j] * math.pi / 180), 1e-4)
            sr = math.sin(reach * 0.5) ** 2 - math.sin((latv[j] * math.pi / 180 - lat) * 0.5) ** 2
            if sr <= 0:
                continue
            s = math.sqrt(sr / (cl * max(math.cos(lat), 1e-4)))
            span = W // 2 if s >= 1 else min(W // 2, int(2 * math.asin(s) / (2 * math.pi) * W) + 1)
            ic = int((lon + math.pi) / (2 * math.pi) * W)
            for ii in range(ic - span, ic + span + (1 if span < W // 2 else 0)):
                i = ii % W
                x = X[j, i]; y = Y[j, i]; z = Z[j, i]
                d = math.sqrt((x - cx) ** 2 + (y - cy) ** 2 + (z - cz) ** 2) / R
                if d > 2.6:
                    continue
                w = noise3(x * fq + 5.1 * k, y * fq, z * fq, seed) + 0.5 * noise3(x * fq * 2.7, y * fq * 2.7, z * fq * 2.7, seed + 1)
                r = d * (1 + 0.13 * w)
                e = depth * (1 - age)
                rh = rim * (1 - age)
                if r < 1:
                    if flat > 0:
                        t = (r - 0.5) / 0.5
                        if t < 0:
                            t = 0.0
                        p = t * t * (1.6 - 0.6 * t)
                        # terraces on the inner wall
                        p += 0.05 * math.sin(t * 18) * t * (1 - t) * 4
                        zf = -e + (e + rh) * p
                        zf += flat * e * 0.55 * math.exp(-(r / 0.13) ** 2) * (1 + 0.6 * w)
                    else:
                        zf = -e + (e + rh) * r * r
                    t = min(1.0, (1.0 - r) / 0.25)
                    keep = 1 - (0.75 - 0.5 * age) * t
                    h[j, i] = h[j, i] * keep + base * (1 - keep) + zf
                    floor[j, i] = max(floor[j, i] * (1 - t), (1 - age) * min(1.0, max(0.0, (0.72 - r) / 0.2)))
                else:
                    q = r ** -3.2 * max(0.0, 1 - (r - 1) / 1.6)
                    h[j, i] += rh * q * (1 + 0.35 * w * (r - 1))
                f = (1 - age) * (1.0 if r < 1.05 else r ** -2.5)
                if f > fresh[j, i]:
                    fresh[j, i] = f


def crater_list(rng, n, rmin, rmax, slope=2.0, depth=0.1, where=None, age=(0, .8), flat_from=1.6, fixed=()):
    """Random craters, power law sizes in degrees; big and old first. fixed: (lat, lon, r, age)."""
    u = rng.random(n)
    a, b = rmin ** -slope, rmax ** -slope
    r = (a + (b - a) * u) ** (-1 / slope)
    v = rng.normal(size=(n, 3)); v /= np.linalg.norm(v, axis=1)[:, None]
    ag = rng.uniform(age[0], age[1], n)
    if where is not None:
        keep = rng.random(n) < where(v, r)
        v, r, ag = v[keep], r[keep], ag[keep]
    o = np.argsort(-r * (0.4 + ag))
    v, r, ag = v[o], r[o], ag[o]
    if len(fixed):
        fx = np.array(fixed, float)
        v = np.concatenate([v, vec(fx[:, 0], fx[:, 1]).T]); r = np.concatenate([r, fx[:, 2]]); ag = np.concatenate([ag, fx[:, 3]])
    d = depth * np.where(r < flat_from, r, flat_from * (r / flat_from) ** 0.35)
    fl = smooth(flat_from * .8, flat_from * 1.6, r) * np.where(r > 7, 0.35, 1)
    return np.column_stack([v, r * D2R, d, d * 0.42, ag, fl])


def stamp(g, h, C, seed=0):
    fresh = np.zeros(h.shape, F32); floor = np.zeros(h.shape, F32)
    _stamp(h, g.X, g.Y, g.Z, g.lat.astype(np.float64), C, seed, fresh, floor)
    return h, fresh, floor


def sampler(g, a):
    """Nearest lookup of a map by unit vectors (n, 3)."""
    def f(v):
        j = np.clip(((90 - np.arcsin(np.clip(v[:, 1], -1, 1)) / D2R) / 180 * g.H).astype(int), 0, g.H - 1)
        i = ((np.arctan2(v[:, 0], v[:, 2]) / D2R + 180) / 360 * g.W).astype(int) % g.W
        return a[j, i]
    return f


@njit(parallel=True, **_FM)
def _rays(X, Y, Z, C, seed):
    """Bright ejecta rays. C rows: x y z radius(rad) reach(in radii) strength."""
    H, W = X.shape
    out = np.zeros((H, W), np.float32)
    for j in prange(H):
        for i in range(W):
            x = X[j, i]; y = Y[j, i]; z = Z[j, i]
            keep = 1.0
            for k in range(C.shape[0]):
                cx, cy, cz, R, reach, st = C[k]
                d = math.sqrt((x - cx) ** 2 + (y - cy) ** 2 + (z - cz) ** 2) / R
                if d > reach:
                    continue
                # direction from the crater in its tangent plane
                ex, ez = cz, -cx
                l = math.sqrt(ex * ex + ez * ez) + 1e-9
                ex /= l; ez /= l
                nx = cy * ez; ny = cz * ex - cx * ez; nz = -cy * ex
                a = x * ex + z * ez
                b = x * nx + y * ny + z * nz
                q = math.sqrt(a * a + b * b) + 1e-9
                a /= q; b /= q
                n = noise3(a * 5.5 + k * 3.7, b * 5.5, d * 0.05, seed + k)
                n2 = noise3(a * 15 + k * 1.7, b * 15, d * 0.12, seed + 50 + k)
                n3 = noise3(x * 60, y * 60, z * 60, seed + 99)
                s = max(0.0, n * 1.5 + n2 * 0.7 - 0.10 + 0.25 * n3)
                f = (1 - d / reach) ** 1.5
                v = s * f * min(1.0, d / 2)
                if d < 2.4:
                    t = min(1.0, (2.4 - d) / 1.4)
                    v = max(v, t * (0.75 + 0.35 * n2))
                v = min(1.0, max(0.0, v * st))
                keep *= 1 - v
            out[j, i] = 1 - keep
    return out


def rays(g, items, seed=0):
    C = np.array([[*vec(a, o), r * D2R, reach, st] for a, o, r, reach, st in items])
    return _rays(g.X, g.Y, g.Z, C, seed)


def polyline(g, pts, warp=None):
    """(distance in degrees to a polyline of (lat, lon, value), interpolated value)."""
    X, Y, Z = warp if warp is not None else (g.X, g.Y, g.Z)
    v = vec([p[0] for p in pts], [p[1] for p in pts]).T
    val = [p[2] if len(p) > 2 else 1.0 for p in pts]
    fv, fval = [v[0]], [val[0]]
    for a in range(len(v) - 1):                  # long legs follow the curve of the globe
        k = int(np.linalg.norm(v[a + 1] - v[a]) / (3 * D2R)) + 1
        for t in np.arange(1, k + 1) / k:
            q = lerp(v[a], v[a + 1], t)
            fv.append(q / np.linalg.norm(q)); fval.append(lerp(val[a], val[a + 1], t))
    v, val = np.array(fv, F32), np.array(fval, F32)
    return _poly(X, Y, Z, v, val)


@njit(parallel=True, **_FM)
def _poly(X, Y, Z, v, val):
    H, W = X.shape
    D = np.empty((H, W), np.float32); V = np.empty((H, W), np.float32)
    for j in prange(H):
        for i in range(W):
            x = X[j, i]; y = Y[j, i]; z = Z[j, i]
            best = F32(9e9); bv = F32(0)
            for s in range(len(v) - 1):
                ax = v[s + 1, 0] - v[s, 0]; ay = v[s + 1, 1] - v[s, 1]; az = v[s + 1, 2] - v[s, 2]
                L = ax * ax + ay * ay + az * az
                t = ((x - v[s, 0]) * ax + (y - v[s, 1]) * ay + (z - v[s, 2]) * az) / L
                t = min(F32(1), max(F32(0), t))
                d = (x - v[s, 0] - t * ax) ** 2 + (y - v[s, 1] - t * ay) ** 2 + (z - v[s, 2] - t * az) ** 2
                if d < best:
                    best = d; bv = val[s] + (val[s + 1] - val[s]) * t
            D[j, i] = math.sqrt(best) * F32(57.29578); V[j, i] = bv
    return D, V


def _patch_grid(step, half):
    n = int(round(half / step))
    a = (np.arange(2 * n) - n + 0.5) * step
    x, y = np.meshgrid(a, a)
    return n, np.hypot(x, y), np.arctan2(x, y) / D2R


def erode_sphere(g, h, K, up, iters, **kw):
    """erode() on the map, with two flat polar patches blended in, because the cells of
    an equirectangular map become slivers near the poles."""
    H, W = h.shape
    K = np.broadcast_to(np.asarray(K, F32), h.shape); up = np.broadcast_to(np.asarray(up, F32), h.shape)
    step = 180.0 / H
    cap = np.abs(g.LAT) > 68
    he, ae = erode(g, h, np.where(cap, 0, K), np.where(cap, 0, up), iters, deep=cap, **kw)
    n, rho, az = _patch_grid(step, 44)

    class Flat:
        cos = np.ones(2 * n, F32)
    pad = 4
    rows = np.arange(H)[np.abs(g.lat) > 54]
    for sgn in (1, -1):
        jj = (90 - sgn * (90 - rho)) / step - 0.5 + pad
        ii = (az + 180) / step - 0.5 + pad

        def pull(a):
            a = np.asarray(a)
            b = np.concatenate([np.roll(a[:pad][::-1], W // 2, 1), a, np.roll(a[-pad:][::-1], W // 2, 1)])
            b = np.concatenate([b[:, -pad:], b, b[:, :pad]], 1)
            return ndimage.map_coordinates(b, [jj, ii], order=1).astype(F32)
        edge = rho > 43.5
        hp, ap = erode(Flat, pull(h), np.where(edge, 0, pull(K)), np.where(edge, 0, pull(up)), iters,
                       deep=edge, **{**kw, "seed": kw.get("seed", 0) + 77})
        r = rows[g.lat[rows] * sgn > 0]
        R = (90 - np.abs(g.lat[r]))[:, None]
        L = g.lon[None, :] * D2R
        q = [R * np.cos(L) / step + n - 0.5, R * np.sin(L) / step + n - 0.5]
        t = smooth(55, 63, np.abs(g.lat[r]))[:, None]
        he[r] = lerp(he[r], ndimage.map_coordinates(hp, q, order=1), t)
        ae[r] = lerp(ae[r], ndimage.map_coordinates(ap, q, order=1), t)
    return he, ae


def jitter(g, a, deg, seed):
    """Nudge a map by a small smooth noise, so that channels lose their grid directions."""
    s = 1 / (6 * deg * D2R)
    dy = deg * 1.6 * g.fbm(s, 2, 0.6, seed=seed) * g.H / 180
    dx = deg * 1.6 * g.fbm(s, 2, 0.6, seed=seed + 5) * g.H / 180 / np.maximum(g.cos, 0.1)[:, None]
    p = 12
    b = np.pad(a, ((p, p), (0, 0)), mode="edge")
    b = np.pad(b, ((0, 0), (p, p)), mode="wrap")
    j, i = np.mgrid[0:g.H, 0:g.W].astype(F32)
    return ndimage.map_coordinates(b, [j + dy + p, np.clip(i + dx, -p, g.W + p - 1) + p], order=1).astype(F32)


def grow(macro, iters, W, **kw):
    """Coarse to fine: erode at 1024, double, add the finer detail of the macro shape, erode again."""
    w = 1024
    h = prev = A = None
    for n in iters:
        g = Grid(w)
        m, K, up, extra = macro(g)
        if h is None:
            h = m
        else:
            h = jitter(g, up2(h), 0.55 * 360 / w * 2, w) + (m - up2(prev))
        h, A = erode_sphere(g, h, K, up, n, seed=w, **kw)
        prev = m
        if w >= W:
            break
        w *= 2
    return g, h, A, extra


def carve_along(g, h, pts, floor, seed, wob=0.034, sharp=0.6):
    """Cut a canyon along (lat, lon, half width) points down to a floor level."""
    D, V = polyline(g, pts, g.warp(wob, 7, 8, seed, 0.58))
    t = 1 - smooth(sharp, 1.0, D / np.maximum(V, 1e-3))
    return np.where(h > floor, lerp(h, floor, t), h), t


def shield(g, lat, lon, R, height, seed, caldera, scarp=0.12, power=1.35):
    """Shield volcano: dome, basal scarp, radial flow texture, nested caldera."""
    d = g.dist(lat, lon, g.warp(0.022, 9, 5, seed))
    x = d / R
    dome = np.where(x < 1, (1 - np.clip(x, 0, 1) ** power), 0)
    # flows: noise stretched along the radius
    dirs = [(a - b * c) for a, b, c in zip((g.X, g.Y, g.Z), vec(lat, lon), [np.cos(d * D2R)] * 3)]
    s = 1 / np.maximum(np.sin(d * D2R), 1e-4)
    flow = g.fbm(9, 4, 0.6, seed=seed + 3, warp=tuple(a * s + b * 0.05 * d for a, b in zip(dirs, vec(lat, lon))))
    prof = height * (dome * (1 - scarp) + scarp * (1 - smooth(0.88, 1.03, x))) + 0.016 * height * flow * smooth(.05, .3, x) * (1 - smooth(.8, 1.3, x))
    depth = np.zeros_like(d)
    for (dy, dx, r, dep) in caldera:
        dd = g.dist(lat + dy, lon + dx, g.warp(0.004, 40, 3, seed + 9))
        depth = np.maximum(depth, dep * (1 - smooth(r * 0.86, r, dd)))
    return (prof - height * depth).astype(F32), x.astype(F32), depth.astype(F32)


# ---------------------------------------------------------------- Mars

# Where the northern sea ends: longitude and latitude of its shore. Tharsis, Alba and Tempe reach far north, Chryse and Isidis are gulfs.
SHORE = ((-180, -168, -152, -141, -128, -112, -96, -82, -70, -60, -50, -40, -30, -18, -4, 12, 28, 44, 58, 70, 80, 90, 100, 112, 124, 136, 150, 165, 180),
         (-8, -5, 0, 14, 31, 44, 48, 40, 34, 27, 15, 9, 9, 17, 26, 25, 28, 33, 32, 25, 11, 3, 2, 3, 0, -3, -8, -10, -9))
# Where islands stand: latitude, longitude, radius of the group in degrees, and how much of it is land.
ISLES = ((48, -25, 9, .62), (57, -8, 10, .5), (34, -38, 9, .42), (43, 107, 10, .62), (27, 118, 11, .45), (56, 134, 12, .5), (24, 146, 10, .95), (40, 168, 13, .5), (57, -80, 9, .6), (62, -112, 10, .45), (44, 88, 9, .42), (62, 100, 9, .45), (12, 160, 9, .45), (38, 142, 8, .42), (50, -48, 9, .45),
         (16, -164, 13, .55), (36, -158, 13, .5), (52, -176, 12, .45), (62, 60, 10, .55), (50, 74, 7, .5), (15, 172, 7, .55), (30, -52, 5, .4), (66, 10, 7, .5), (16, 90, 4, .4))


def mars_macro(g):
    w = g.warp(0.16, 1.7, 7, 11, 0.55)
    n1 = g.fbm(1.6, 20, 0.52, seed=21, warp=w)
    n2 = g.fbm(5, 20, 0.55, seed=22)
    lat = g.LAT + 9 * n1 + 4 * n2
    # highlands in the south, lowlands in the north
    south = 1 - smooth(4, 34, lat + 8 * np.sin((g.LON + 40) * D2R))
    h = 0.20 + 0.40 * south + 0.16 * n1 + 0.05 * n2
    rough = g.ridged(4.5, 20, 0.52, seed=23, warp=w)
    # only parts of the planet are mountainous; the rest is rolling plain
    rugged = smooth(0.0, 0.5, g.fbm(2.1, 5, 0.5, seed=26, warp=w) + 0.22 * south)
    for a, o, r in ((-36, -78, 13), (-24, -52, 10), (14, 24, 9), (-22, 22, 12), (-14, 104, 12), (52, -8, 8), (36, 122, 9), (32, -84, 10)):
        rugged = np.maximum(rugged, 0.95 * (1 - smooth(r * .35, r * 1.2, g.dist(a, o, w))))
    h += (0.04 + 0.50 * rugged) * (rough - 0.30)
    # Tharsis rise
    th = g.dist(2, -98, w)
    h += 0.45 * (1 - smooth(5, 34, th))
    # The northern lowlands are full of water. The shore follows the true edge of the southern highlands.
    n3 = 13 * g.fbm(2.4, 20, 0.55, seed=24) + 5 * g.fbm(9, 20, 0.6, seed=25)
    n4 = g.fbm(3.4, 20, 0.58, seed=27, warp=w)
    shore = np.interp(g.LON, SHORE[0], SHORE[1]).astype(F32)
    into = g.LAT - shore + 5 + .62 * n3 + 7 * n4                    # degrees beyond the shore
    sea = .16 * smooth(-1.5, 2.5, into) + .74 * smooth(1, 26, into)
    # islands: ridges that rise out of the shallows, a few large ones, and wide open water between them
    ridge = g.ridged(5.2, 20, 0.5, seed=28, warp=w); speck = g.ridged(13, 20, .55, seed=29, warp=g.warp(.03, 8, 5, 34))
    field = np.zeros_like(h)
    for a, o, r, k in ISLES:
        field = np.maximum(field, k * (1 - smooth(.35, 1.15, g.dist(a, o, w) / r)))
    isle = np.maximum(smooth(.62, .30, 1.05 - ridge * (.55 + .75 * field) - .30 * field), field * smooth(.36, .56, speck + .16 * field) * .95)
    sea = sea * (1 - isle * smooth(.02, .30, field + .10 * smooth(.1, .5, n4)))
    sea = sea * (1 - smooth(76, 82, g.LAT + .5 * n3))           # the land under the northern ice
    for a, o, r in ((13, 88, 9.5), (-27, -92, 4.0), (-21, 106, 5), (-58, -100, 7), (-62, 128, 7), (13, 38, 2.6), (-14, 34, 3.2), (-52, -38, 3.6), (-38, -160, 5.5), (-20, 160, 4.5), (-46, 172, 5)):
        sea = np.maximum(sea, 0.62 * (1 - smooth(r * 0.4, r * 1.3, g.dist(a, o, w) + n3 * 0.4)))
    h = h - sea * (0.55 + h * 0.9)
    # basins: raised broken rim, terraced slope, sea on the floor
    for a, o, r, dep, sr in ((-43, 71, 15.5, 0.62, 9.0), (-48.5, 2.5, 10.5, 0.62, 5.2)):
        d = g.dist(a, o, g.warp(0.05, 4, 6, 31 + int(r)))
        x = d / r
        h = lerp(h, 0.14 - 0.30 * (1 - smooth(sr / r * 0.7, sr / r * 1.15, x)), 1 - smooth(0.55, 1.02, x))
        h += 0.24 * np.exp(-((x - 1.06) / 0.10) ** 2) * (0.45 + 0.9 * np.clip(rough, 0, 1)) + 0.09 * np.exp(-((x - 1.32) / 0.10) ** 2)
    h = h.astype(F32)
    # keep land around the seats of power
    for p in seeds_of("mars"):
        d = g.dist(p["Lat"], p["Lon"], w)
        near, far = (2.2, 7) if p["Name"] in ("Utopia", "Acidalia") else (3.2, 10)      # an island, or a piece of the coast
        t = 1 - smooth(near, far, d + .25 * n3)
        h = lerp(h, np.maximum(h, 0.13 + 0.10 * n2 + 0.05 * rough), t)
    # craters, old and worn in the highlands
    rng = np.random.default_rng(5)
    c = Grid(512)
    sm = sampler(c, 1 - smooth(-12, 34, c.LAT + 14 * c.fbm(1.6, 4, seed=21)))
    px = 360 / g.W
    big = crater_list(rng, 260, 1.4, 6.0, 1.9, 0.105, lambda v, r: 0.10 + 0.9 * sm(v), (0.15, 0.8))
    fixed = crater_list(rng, 0, 1, 2, depth=0.105, fixed=[(-5, 137, 1.7, .1), (-14, 175, 1.9, .3), (-20, 30, 3.6, .45), (22, 36, 2.6, .3),
                        (-30, -26, 2.2, .1), (14, -46, 1.2, .0), (36, 60, 1.5, .05), (-35, 40, 3.0, .35), (-16, 88, 2.4, .2), (-24, -42, 1.6, .05)])
    C = np.concatenate([big, fixed])
    C = C[C[:, 3] / D2R > px * 1.6]
    h = h.astype(F32)
    land0 = h > 0
    h2, fresh, floor = stamp(g, h.copy(), C, 40)
    h = np.where(land0, h2, np.minimum(h, h2))
    # volcanoes
    vol = np.zeros(h.shape, F32)
    cald = np.zeros(h.shape, F32)
    for a, o, R, z, cal, sd in ((20, -131, 8.4, 1.5, ((0, 0, 1.35, .16), (.6, .5, .75, .24), (-.55, .6, .6, .28), (.1, -.75, .55, .22)), 1),
                                (12, -103, 4.6, .85, ((0, 0, .8, .22), (.35, .3, .45, .28)), 2),
                                (1.5, -111, 4.2, .75, ((0, 0, .95, .22), (-.15, .2, .5, .28)), 3),
                                (-9, -119, 4.9, .85, ((0, 0, 1.25, .2),), 4),
                                (40, -112, 6.5, .30, ((0, 0, 1.0, .25), (.6, 1.0, .6, .3)), 5),
                                (24, 146, 5.0, .62, ((0, 0, .6, .25),), 6),
                                (31, 141, 2.6, .30, ((0, 0, .5, .3),), 7),
                                (14, 148, 2.4, .28, ((0, 0, .5, .3),), 8)):
        s, x, pit = shield(g, a, o, R, z, 300 + sd * 11, cal, .16 if sd == 1 else .06)
        t = 1 - smooth(1.0, 1.5, x)
        h = lerp(h, np.maximum(h, 0.16) * 0.55 + 0.05, t) + s
        vol = np.maximum(vol, 1 - smooth(.8, 1.35, x))
        cald = np.maximum(cald, pit)
    # Attica: seven sharp peaks that stand together in the southern mountains
    al, ao = seat_of("Attica")
    q = g.dist(al, ao, g.warp(.02, 9, 5, 95))
    h += .30 * (1 - smooth(3.0, 8.5, q)) * np.clip(.35 + 1.0 * g.ridged(9, 20, .55, seed=96, warp=w), 0, 1)
    peaks = np.zeros(h.shape, F32)
    for k in range(7):
        r0, a = (0, 0) if k == 0 else (2.25 + .5 * (k % 2), k * math.pi / 3 + .3)
        s = 1 - np.clip(g.dist(al + r0 * math.sin(a), ao + r0 * math.cos(a) / math.cos(al * D2R), g.warp(.012, 22, 5, 97 + k)) / (1.35 + .15 * (k % 3)), 0, 1)
        peaks = np.maximum(peaks, s ** 1.25)
    h += .95 * peaks
    vol = np.maximum(vol, .5 * smooth(.0, .3, peaks))
    # canyons of Valles Marineris
    fl = 0.075 + 0.11 * g.ridged(16, 20, 0.5, seed=60) + 0.03 * g.fbm(5, 20, seed=61)
    can = np.zeros(h.shape, F32)
    for pts, sd in ((((-6.5, -66, .8), (-7.5, -58, 1.5), (-8.5, -50, 1.7), (-9, -43, 2.6), (-10.5, -36, 1.9), (-9, -28, 1.7), (-5.5, -21, 2.0), (-2.5, -15, 1.9), (2, -11, 1.6), (8, -11, 1.5), (14, -15, 1.8), (20, -19, 2.4)), 71),
                    (((-5.2, -55, .7), (-5.4, -47, 1.3), (-5.6, -40, 1.6), (-7, -36, 1.2)), 72),
                    (((-1.8, -49, .9), (-1.5, -43, 1.3), (-3.5, -40, 1.2)), 73),
                    (((-13.0, -37, .7), (-14.2, -30, 1.1), (-13, -22, .9), (-8, -14, .7), (-3, -12, .7)), 74),
                    (((0, -33, .5), (3, -29.5, .8), (8, -30, .7), (12, -27, 1.2), (17, -29.5, .9), (21, -28, 1.5)), 75)):
        h, t = carve_along(g, h, pts, fl, sd)
        can = np.maximum(can, t)
    # its river, with long narrow lakes
    D, V = polyline(g, ((-8, -57, .16), (-8.6, -50, .3), (-9.2, -45, .75), (-9.3, -41, .55), (-10.4, -36, .22), (-9, -28, .25), (-6.6, -23.5, .6),
                        (-4.8, -21.5, .3), (-2.7, -15, .28), (2, -11.2, .45), (8, -11, .25), (14, -15, .3), (21, -20, .5)), g.warp(0.022, 14, 6, 77, .6))
    t = 1 - smooth(0.6, 1.25, D / V)
    h = lerp(h, -0.05, t)
    # Noctis Labyrinthus: a maze of broken blocks at the head of the canyons
    maze = 1 - np.abs(g.fbm(13, 3, 0.4, seed=80, warp=g.warp(0.02, 10, 3, 81))) * 5.5
    t = smooth(0.25, 0.7, maze) * (1 - smooth(4, 8.5, g.dist(-6.5, -72, w)))
    h = np.where(h > fl + .12, lerp(h, fl + .12, t * 0.9), h)
    can = np.maximum(can, t)
    h = h.astype(F32)
    wetness = (1 - smooth(0.05, 0.75, h))
    K = 0.003 + 0.045 * wetness * (1 - vol) + 0.05 * rugged + 0.10 * (can > .02) * (h > .2)
    K = np.where(vol > 0.3, 0.004, K) * (0.5 + 0.9 * smooth(-.3, .5, g.fbm(3, 4, seed=90)))
    K = np.where((can > .5) & (h < .25), 0.002, K)
    return h, K.astype(F32), (0.0002 + 0.0022 * rugged).astype(F32), dict(rugged=rugged, peaks=peaks, cald=cald, fresh=fresh, vol=vol, can=can, rough=rough, floor=floor)


def water_colour(h, shallow, mid, deep, scale=1.0, tint=None):
    d = np.clip(-h * scale, 0, 1)
    return ramp(d, [(0, shallow), (0.10, lerp(np.array(shallow, float), np.array(mid, float), .55)), (0.28, mid), (0.75, deep), (1, deep)])


def cavity(g, h, deg):
    return h - g.blur(h, deg)


GREEN = .50                  # the share of Mars that is green


def mars(W):
    g, h, A, x = grow(mars_macro, (45, 18, 7), W)
    f = g.fbm
    # younger craters, untouched by water
    rng = np.random.default_rng(6)
    sm = sampler(g, np.where(h > 0.04, 1 - smooth(-5, 40, g.LAT) * .85, 0) * (1 - .8 * x["vol"]) * (1 - x["can"]) * (1 - 0.6 * x["rugged"]))
    C = crater_list(rng, 26000, 0.17, 2.4, 2.0, 0.085, lambda v, r: sm(v), (0.0, 0.8))
    h, fr2, fl2 = stamp(g, h, C[C[:, 3] / D2R > 360 / W * 1.6], 45)
    x["fresh"] = np.maximum(x["fresh"], fr2); x["floor"] = np.maximum(x["floor"], fl2)
    # Old craters on wet ground hold lakes.
    pick = g.fbm(9, 3, .5, seed=47)
    pond = smooth(.55, .85, x["floor"]) * (h > 0) * (h < .42) * smooth(-.12, .02, pick)
    h = np.where(pond > .5, -.05 * pond, h).astype(F32)
    land = h > 0
    step = 360 / W
    slope = np.hypot((np.roll(h, -1, 1) - np.roll(h, 1, 1)) / np.maximum(g.cos, .03)[:, None], np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * step)
    cav = np.clip(cavity(g, h, 0.35) * 14, -1, 1) + 0.6 * np.clip(cavity(g, h, 0.12) * 30, -1, 1)
    w = g.warp(0.10, 2.2, 8, 400, 0.6)
    a1 = f(2.0, 20, 0.6, seed=401, warp=w)
    a2 = f(6.0, 20, 0.62, seed=402, warp=g.warp(0.05, 5, 6, 403))
    fine = f(40, 20, 0.65, seed=404)
    # dust to bare rock to basalt
    t = 0.50 + 0.55 * a1 + 0.28 * a2 + 0.10 * fine + 0.25 * np.clip(h - 0.3, -.4, .6)
    img = ramp(t, [(0.0, (74, 38, 28)), (0.25, (118, 58, 38)), (0.5, (158, 84, 52)), (0.72, (184, 112, 72)), (1.0, (212, 156, 112))])
    # dark plains
    dk = np.zeros_like(h)
    for a, o, ra, ro in ((9, 66, 13, 10), (-6, 70, 9, 8), (-26, 135, 9, 26), (-32, -115, 9, 24), (-30, -10, 8, 22), (-22, 40, 8, 18), (44, -28, 10, 18), (-2, 8, 6, 14), (30, 100, 7, 12)):
        q = np.hypot((g.LAT - a + 7 * a2) / ra, ((g.LON - o + 180) % 360 - 180 + 9 * a1) / ro)
        dk = np.maximum(dk, 1 - smooth(0.45, 1.25, q + 0.25 * a2))
    dk = np.clip(dk * (0.75 + 0.5 * a2) + 0.12 * fine * dk, 0, 1)
    img = mix(img, ramp(0.5 + a2 * .6, [(0, (48, 38, 37)), (1, (98, 66, 54))]), dk * 0.9)
    # canyon walls: layered; volcano flanks: greyer rock with flows
    bands = 0.5 + 0.5 * np.sin(h * 95 + 5 * a2)
    img = mix(img, ramp(bands, [(0, (120, 56, 34)), (1, (196, 128, 84))]), 0.55 * smooth(.05, .5, x["can"]) * smooth(.02, .10, h) * smooth(.05, .25, slope))
    img = mix(img, ramp(0.5 + .8 * fine + .3 * a2, [(0, (104, 62, 47)), (1, (190, 134, 98))]), 0.55 * x["vol"])
    img = mix(img, (62, 40, 36), smooth(0.02, 0.2, x["cald"]) * 0.75)
    # fresh crater ejecta lighter, floors darker
    img *= (1 + 0.22 * x["fresh"] * (0.6 + a2) - 0.12 * x["floor"])[..., None]
    # Life took the low and the wet ground, half of the planet. The high south, the volcanoes and steep rock stay red.
    seaw = g.blur((~land).astype(F32), 8.0)
    river = np.clip(np.log10(np.maximum(A, 1e-3) / .8) / 1.6, 0, 1) * land
    rw = .45 * np.clip(g.blur(river.astype(F32), 0.45) * 3.0, 0, 1) + .55 * np.clip(g.blur(river.astype(F32), 1.8) * 5.0, 0, 1)
    low = 1 - smooth(0.12, 0.62, .5 * h + .5 * g.blur(h, 1.5))
    near = np.zeros_like(h)                       # farmed land around the seats
    for p in seeds_of("mars"):
        if p["Name"] in ("Attica", "The Southern Ice"):       # rock and snow
            continue
        near = np.maximum(near, 1 - smooth(2, 13, g.dist(p["Lat"], p["Lon"], w) + 4 * a2))
    wild = f(1.5, 20, .58, seed=405, warp=w)      # whole regions are wetter or drier than others
    wet = .9 * seaw + .85 * rw * (.3 + low) + .75 * low + .9 * smooth(.2, .8, x["can"]) * low + .30 * near + .55 * wild + .20 * a2 + .06 * fine
    wet -= .75 * smooth(.30, .85, h) + .9 * x["vol"] * smooth(.12, .5, h) + .30 * smooth(.06, .3, slope) + .022 * np.maximum(np.abs(g.LAT) - 52, 0)
    # The line between green and red is set so that green covers this share of the planet.
    aw = np.broadcast_to(g.cos[:, None], h.shape); o = np.argsort(-np.where(land, wet, -9)[::4, ::4].ravel()); cs = np.cumsum(aw[::4, ::4].ravel()[o]); line = np.where(land, wet, -9)[::4, ::4].ravel()[o][np.searchsorted(cs, GREEN * cs[-1])]
    lush = wet - line
    g1 = smooth(-.10, .16, lush) * land
    veg = ramp(lush + .22 * a1 + .13 * fine, [(-.1, (150, 126, 78)), (.08, (122, 120, 70)), (.28, (84, 102, 56)), (.55, (52, 80, 45)), (.95, (30, 58, 38))])
    plain = smooth(.02, .30, f(7, 20, .55, seed=406, warp=w)) * smooth(.3, .02, slope) * smooth(.45, .1, h)
    veg = mix(veg, ramp(.5 + .8 * fine + .3 * a2, [(0, (92, 116, 54)), (1, (146, 146, 82))]), plain * .55)       # meadows and fields between the woods
    img = mix(img, veg, np.clip(g1 * 1.05, 0, 0.97))
    print(f"mars: sea {float((aw * ~land).sum() / aw.sum()):.2f}, green {float((aw * (g1 > .5)).sum() / aw.sum()):.2f}")
    temp = 1 - smooth(56, 74, np.abs(g.LAT) + 5 * a2)
    # shading that is not sunlight: crevices, steep rock
    img *= (1 + 0.13 * cav - 0.08 * smooth(.1, .7, slope))[..., None]
    img *= (1 + 0.10 * fine)[..., None]
    # rivers and water
    img = mix(img, (28, 66, 82), smooth(0.36, 0.66, river) * (.25 + low) * temp * 0.9)
    depth = np.minimum(h, 0) + 0.05 * a2 * smooth(0, -.12, h)
    sea = water_colour(depth, (62, 122, 124), (18, 66, 92), (8, 32, 62), 2.6)
    sea *= (1 + 0.10 * a2 + 0.05 * fine)[..., None]
    img = np.where(land[..., None], img, sea)
    beach = np.exp(-(np.maximum(h, 0) / 0.010)) * land
    img = mix(img, (196, 158, 112), 0.45 * beach)
    # ice caps with spiral troughs, winter snow, sea ice
    al = np.abs(g.LAT)
    n = f(5, 20, 0.6, seed=410)
    for s, edge in ((1, 81), (-1, 67.5)):          # the south is a whole continent of ice
        la = g.LAT * s
        cap = smooth(edge - 2.0, edge + 2.0, la + 5.5 * n + 2.0 * fine + 8 * np.clip(h, -.1, .2))
        sp = np.sin((g.LON * D2R * 3 + (90 - la) * 0.62) + 3.0 * n)
        ice = ramp(0.55 + .45 * n + .2 * fine, [(0, (208, 214, 220)), (1, (246, 247, 247))])
        ice = mix(ice, (176, 140, 116), 0.55 * (s > 0) * smooth(.62, .95, sp) * smooth(90, 86, la) * smooth(edge, edge + 4, la))
        # Black volcanic mountains stand out of the southern ice.
        crag = smooth(.05, .34, slope + .05 * cav + .10 * fine) * smooth(-.25, .15, n + .35 * a2) * (1 - smooth(84, 88, la)) * (s < 0) * land
        ice = mix(ice, ramp(.5 + .8 * fine, [(0, (44, 41, 43)), (1, (92, 84, 82))]), .85 * crag)
        img = mix(img, ice, cap)
        frost = smooth(edge - 12, edge - 2, la + 9 * n + 5 * cav * .5) * (0.55 + 0.4 * fine) * np.where(land, 1, .35)
        img = mix(img, (226, 226, 228), np.clip(frost, 0, .8) * (1 - cap))
    # Snow lies on Attica all year, and thins out down its valleys.
    al, ao = seat_of("Attica")
    q = g.dist(al, ao, w)
    snow = np.clip((1 - smooth(4.2, 11, q + 1.8 * n)) * (1.0 + .5 * fine - .4 * smooth(.16, .5, slope)) + smooth(.12, .5, x["peaks"]) * (1 - .55 * smooth(.35, .9, slope)), 0, 1) * land
    img = mix(img, ramp(.55 + .4 * n + .2 * fine, [(0, (198, 208, 220)), (1, (247, 249, 251))]), .94 * snow)
    peaks = smooth(0.95, 1.5, h + .25 * n) * 0.35
    img = mix(img, (232, 226, 222), peaks * smooth(-.1, .5, fine + .2))
    hn = np.maximum(h, 0) + 0.006 * f(60, 20, .6, seed=420) * land
    r = dict(g=g, h=h, img=img, normal=normals(g, hn, 48, (~land)), sea=h, h01=np.clip(h / 1.6, 0, 1), river=river * low, A=A)
    r["lights"], _ = lights_for("mars", r, 1500, 430, 1.25, coast=.9, seat=15, base=.05, lat_lim=66, size=(.12, 1.0), roads=.25, power=1.2)
    return r


# ---------------------------------------------------------------- Earth

def earth_land(w=8192):
    """Land coverage 0..1 rasterised from the Natural Earth TopoJSON."""
    from PIL import ImageDraw
    t = json.load(open(os.path.join(HERE, "earth_land.json")))
    sx, sy = t["transform"]["scale"]; tx, ty = t["transform"]["translate"]
    arcs = [np.cumsum(np.array(a, float), 0) * (sx, sy) + (tx, ty) for a in t["arcs"]]

    def ring(ids):
        p = [arcs[i] if i >= 0 else arcs[~i][::-1] for i in ids]
        return np.concatenate([p[0]] + [q[1:] for q in p[1:]])
    polys = []
    for gm in t["objects"]["land"]["geometries"]:
        polys += gm["arcs"] if gm["type"] == "MultiPolygon" else [gm["arcs"]]
    rings = []
    for p in polys:
        for k, r in enumerate(p):
            c = ring(r)
            lon = np.unwrap(c[:, 0], period=360)          # rings that cross the date line
            c = np.column_stack([lon, c[:, 1]])
            if abs(lon[-1] - lon[0]) > 180:               # Antarctica goes round the pole
                c = np.concatenate([c, [(lon[-1], -91), (lon[0], -91), (lon[0], c[0, 1])]])
            area = abs(np.sum(c[:-1, 0] * c[1:, 1] - c[1:, 0] * c[:-1, 1])) / 2
            rings.append((area, 0 if k else 255, c))
    im = Image.new("L", (w, w // 2), 0)
    dr = ImageDraw.Draw(im)
    for area, v, c in sorted(rings, key=lambda q: -q[0]):
        for off in (-360, 0, 360):
            if c[:, 0].max() + off > -180 and c[:, 0].min() + off < 180:
                dr.polygon([((x + off + 180) / 360 * w - 0.5, (90 - y) / 360 * w - 0.5) for x, y in c], fill=v)
    lk = np.random.default_rng(8)
    # the great lakes and other inland water, which a land outline does not carry
    for pts, r in ((((46.8, -91), (47.6, -87.5), (46.8, -85)), .75), (((45.6, -87), (42.2, -87)), .75), (((45.8, -83.5), (43.6, -82)), .8),
                   (((41.6, -83), (42.7, -79.4)), .42), (((43.4, -79), (43.8, -76.6)), .38), (((52.2, -97.5), (50.8, -96.8)), .4),
                   (((62, -116), (61.4, -110)), .5), (((66.3, -122), (65.6, -119)), .7), (((-0.2, 32.2), (-1.8, 33.4)), 1.15), (((-3.6, 29.3), (-8.4, 30.8)), .28),
                   (((-9.8, 34.2), (-14, 34.9)), .28), (((51.6, 104), (53.2, 107.6), (55.6, 109.6)), .28), (((60.6, 31.2), (61.2, 31.8)), .75), (((46.6, 74.5), (46.4, 78.5)), .22),
                   (((13.2, 14.2),(13.0, 14.4)), .35), (((-15.6, -69.8), (-16.2, -69)), .3), (((45.2, 59.2), (44.8, 59.4)), .7), (((61.8, 35.2), (61.4, 35.8)), .5), (((42.4, 77.2), (42.4, 77.6)), .25)):
        for a, b in zip(pts, pts[1:]):
            for u in np.linspace(0, 1, 24):
                la, lo = lerp(a[0], b[0], u), lerp(a[1], b[1], u)
                q = r * (0.72 + 0.28 * math.sin(u * 9 + la) + 0.2 * math.sin(u * 23 + lo)) * (0.45 + 0.55 * math.sin(math.pi * min(1, max(0, u * .9 + .05))) if len(pts) == 2 else 1)
                rx = q / math.cos(la * D2R)
                x, y = (lo + 180) / 360 * w, (90 - la) / 360 * w
                k = w / 360
                for _ in range(4):                        # ragged shores
                    ox, oy, s = lk.normal() * .34, lk.normal() * .34, lk.uniform(.45, .8)
                    dr.ellipse([x + (ox - s) * rx * k, y + (oy - s) * q * k, x + (ox + s) * rx * k, y + (oy + s) * q * k], fill=0)
    # the Yucatan shelf, raised above the sea: the seat of The Americas stands on it
    for _ in range(26):
        la, lo, r = lk.normal(21.75, .30), lk.normal(-88.2, .55), lk.uniform(.45, .85)
        x, y, k = (lo + 180) / 360 * w, (90 - la) / 360 * w, w / 360
        dr.ellipse([x - r * k, y - r * k * .8, x + r * k, y + r * k * .8], fill=255)
    return np.asarray(im, F32) / 255


# ranges: height, then (lat, lon, half width in degrees) points
RANGES = [
    (1.00, (10, -73, 1.2), (4, -75.5, 1.8), (-3, -78.5, 1.6), (-10, -76.5, 2.2), (-15, -71.5, 3.0), (-20, -67.5, 3.6), (-27, -68, 2.6), (-34, -70, 1.7), (-42, -71.8, 1.3), (-51, -73, 1.2)),
    (0.72, (62, -141, 2.4), (59, -129, 3.0), (52, -119, 3.0), (46, -114, 3.6), (41, -110, 4.0), (36, -106.5, 3.2), (31, -106, 2.4), (25, -104, 2.8), (19.5, -99, 2.4), (16.5, -94, 1.2), (14.5, -89, 1.2), (9.5, -83, .8)),
    (0.60, (60.5, -139, 1.2), (54, -129, 1.6), (49, -121.6, 1.4), (43.5, -122, 1.0), (38, -119.5, 1.2), (34.4, -117.5, 1.0), (30, -115, .7)),
    (0.50, (39, -117, 4.2), (35, -112, 3.6)),
    (0.90, (63, -151, 1.6), (61.4, -143, 1.8)), (0.40, (68.4, -155, 1.8), (68.8, -144, 1.8)),
    (0.26, (34.5, -84.5, 1.6), (38.5, -79.5, 1.5), (42, -75, 1.5), (45, -70.5, 1.6), (48.6, -66, 1.2)),
    (0.45, (66, -64, 1.8), (72, -76, 1.8)),
    (1.25, (36, 74.5, 2.0), (33, 78, 1.6), (29.5, 82.5, 1.5), (27.8, 88, 1.4), (28.6, 95, 1.6), (26, 98.6, 1.4)),
    (1.00, (36.4, 78, 2.2), (36, 86, 2.4), (35.5, 94, 2.6), (34, 99.5, 2.6), (30, 100.5, 2.6)),
    (0.80, (33, 84, 3.6), (33, 91, 3.8)),
    (0.80, (36.5, 71, 1.8), (34.6, 66.5, 1.8)), (0.35, (30.5, 68, 1.8), (27, 66, 1.4)),
    (0.80, (39, 71.5, 2.0), (41.6, 76.5, 1.6), (42.6, 83, 1.6), (43.4, 89, 1.3)), (0.60, (49.4, 87, 2.2), (47, 93, 1.8), (46, 99, 1.6)),
    (0.45, (52, 94, 2.0), (52.6, 101, 1.8), (54, 110, 2.2), (56.5, 118, 2.4), (56, 128, 2.2)),
    (0.42, (61, 139, 2.0), (65, 130, 1.6), (69, 128, 1.4)), (0.48, (62, 148, 2.4), (66, 142, 2.2), (67.5, 158, 2.0), (67, 172, 2.0)),
    (0.45, (57, 159.6, .9), (52.4, 157.6, .8)), (0.30, (48, 138, 1.4), (44.6, 135, 1.0)), (0.32, (42, 128, 1.4), (37.5, 128.6, .8)),
    (0.50, (43.4, 142.6, .7), (40, 140.8, .6), (36.2, 137.8, .8), (34, 134, .5), (32.4, 131, .5)), (0.5, (24.4, 121.2, .5), (22.8, 120.8, .4)),
    (0.42, (25, 103, 2.6), (22, 104, 1.8), (17, 106, 1.0), (12.4, 108.3, .9)), (0.34, (20, 98.4, 1.2), (14, 99, .7), (5, 101.6, .7)), (0.30, (25, 94, .9), (20, 94.4, .6)),
    (0.30, (27, 112, 1.6), (26, 117, 1.8), (30, 110, 1.6), (33.6, 109, 1.6)), (0.32, (38, 112.6, 1.8), (41, 116, 1.6), (47, 121, 1.8)),
    (0.45, (5, 96.6, .7), (0, 100.2, .7), (-5, 104, .6)), (0.40, (-7.2, 107.4, .4), (-7.8, 113, .4), (-8.4, 117, .3)), (0.40, (5.6, 116.4, .7), (1, 114, 1.0)),
    (0.45, (-2, 120.2, .6), (1, 121, .4)), (0.95, (-3.6, 135.6, 1.0), (-4.6, 140, 1.1), (-6, 144, 1.2), (-9, 148, .7)), (0.35, (17, 121, .6), (8, 125, .6)),
    (0.60, (38.4, 43, 2.0), (35, 47, 2.0), (31.5, 51, 2.0), (28, 55.6, 1.6)), (0.60, (36.6, 49.6, 1.0), (36.2, 53, 1.0), (37, 58, 1.2)), (0.28, (32.6, 56.5, 3.4)  , (30, 58, 2.6)),
    (0.72, (43.6, 40.6, .7), (42.4, 45, .8), (41, 48, .6)), (0.42, (37.2, 30, 1.2), (38, 36, 1.8), (39.6, 41, 1.8)), (0.32, (41, 33, 1.0), (40.6, 38, 1.0)),
    (0.82, (44.4, 7, .8), (46.1, 7.8, .9), (46.8, 10.6, 1.0), (47.2, 13.4, .9)), (0.55, (42.7, -.8, .5), (42.5, 2, .5)),
    (0.38, (49.2, 20, .8), (47.8, 24.6, .7), (45.5, 25, .8), (45.2, 22.6, .7)), (0.38, (45.4, 15, .7), (43.4, 18.4, .8), (41, 20.6, .8), (39, 21.8, .6)), (0.34, (42.6, 24, .9)  , (41.6, 24.6, .8)),
    (0.34, (44.2, 10, .5), (42.2, 13.6, .5), (39.4, 16.4, .4)), (0.32, (37.1, -3.2, .5), (38, -2.4, .7)), (0.22, (40.4, -4.4, 1.4), (42.8, -5.4, .8)),
    (0.55, (59.6, 7, 1.0), (62, 9, 1.2), (65.6, 14.6, .9), (68.4, 18.6, .8)), (0.18, (57, -4.6, .5), (56.6, -4, .5)), (0.30, (64.6, -18.4, 1.0), (65, -16.6, .8)),
    (0.30, (51.6, 58.4, .9), (57, 59.4, .9), (62.6, 59.4, .9), (67.4, 65, .9)), (0.62, (31, -8.2, .8), (32.4, -4.6, .9), (34.6, 2, .8), (35.4, 7.6, .7)),
    (0.70, (15, 38.6, 1.2), (12, 38.4, 1.8), (8.4, 37.8, 2.0), (6.8, 40, 1.4)), (0.42, (1.5, 35.2, 1.2), (-2, 36.4, 1.2), (-6, 35.6, 1.4), (-10, 34.4, 1.0)), (0.42, (1.6, 30, .8), (-3, 29.4, 1.0), (-7, 30, 1.0)),
    (0.42, (-23.6, 30.4, .9), (-27, 30.2, 1.2), (-29.4, 29.2, 1.1), (-32, 27, 1.2)), (0.30, (-12.4, 15.2, 1.4), (-18, 14.6, 1.0), (-22.8, 17, 1.4)), (0.30, (-15, 47, .9), (-20, 46.6, 1.0)),
    (0.48, (21, 17.6, 1.2), (19.4, 18.6, .9)), (0.42, (23.4, 5.8, 1.3), (24.6, 9, .9)), (0.34, (6.2, 10.6, 1.0), (8, 12.2, .9)), (0.36, (13, 24.2, .8), (13.6, 24.6, .7)),
    (0.42, (14, 44, .9), (18, 42.8, .8), (22, 40.4, .8), (27.4, 36, .8)), (0.36, (23.2, 57.4, .5), (22.8, 58.4, .4)), (0.22, (20, 73.8, .6), (14, 75, .6), (10, 77, .5)), (0.12, (18, 78, 3.0), (14, 77.4, 2.4)),
    (0.24, (-16, 145, .8), (-22, 148, 1.0), (-28, 152, .9), (-33, 150.4, .9), (-37, 148, .9)), (0.16, (-24, 133, 1.6), (-23.6, 129, 1.4)), (0.12, (-22, 118, 2.0), (-24, 121, 1.8)),
    (0.70, (-45, 168.2, .7), (-43.2, 171, .7), (-41.6, 173.4, .5)), (0.3, (-39.2, 175.8, .6), (-38, 177, .5)),
    (0.26, (-22.6, -45.6, 1.4), (-19.6, -43.6, 1.6), (-14, -41.6, 1.4)), (0.14, (-15, -49, 3.4), (-20, -52, 3.0)), (0.32, (4.6, -61, 1.6), (3.4, -65, 1.4)),
    (0.55, (-84, -170, 2.0), (-78, 162, 1.8), (-72, 168, 1.4)), (0.5, (-79, -86, 2.0), (-70, -65, 1.4), (-65, -61, .8)),
]


def seat_of(name):
    return next((p["Lat"], p["Lon"]) for p in PROV if p["Name"] == name)


def venus_helpers():
    IS, AP, LA = named("Ishtar", "Aphrodite", "Lada")
    return ((LA, -46, -60), (LA, -62, 14), (AP, -9, 95), (AP, 0, 45), (IS, 66, 26))


def mars_helpers():
    """The ice belongs to its clans, and the cold land around it to the provinces north of it. Attica keeps to its mountains."""
    ice, attica, argyre, lykos, hellas, elysium, olympus, tharsis = named("The Southern Ice", "Attica", "Argyre", "Lykos", "Hellas", "Elysium", "Olympus Mons", "Tharsis")
    return [(ice, -78, o) for o in range(-180, 180, 45)] + [(attica, -58, -40), (attica, -62, -10), (argyre, -51, -4), (argyre, -54, 8), (argyre, -55, 20), (argyre, -47, 24), (hellas, -54, 52), (hellas, -56, 86), (hellas, -50, 108),
            (elysium, -54, 134), (elysium, -34, 134), (elysium, -52, 164), (elysium, -26, 158), (olympus, -53, -166), (olympus, -30, -158), (olympus, -53, -134), (tharsis, -34, -118), (tharsis, -54, -106), (lykos, -53, -76), (lykos, -46, -62)]


def earth_helpers():
    AF, AS, AM, SP, EU = named("Africa", "Asia", "The Americas", "South Pacifica", "Europe")
    H = {AF: ((32, 9), (31, 20), (28, 28), (20, 32), (10, 40), (8, 46), (22, -8), (32, -6), (22, 8), (8, -8), (-8, 24), (-22, 22), (-30, 24), (-20, 46), (-6, 36)),
         AS: ((28, 39), (20, 45), (17, 48), (34, 41), (39, 33), (40, 45), (32, 55), (47, 57), (56, 68), (64, 70), (70, 80), (62, 100), (66, 130), (66, 160), (66, 178), (55, 160),
              (24, 78), (12, 78), (22, 98), (12, 105), (30, 112), (45, 125), (37, 138), (44, 143), (24, 121), (3, 101), (0, 114), (-6, 108), (12, 123), (2, 121)),
         AM: ((36, -96), (50, -112), (62, -120), (65, -157), (56, -161), (50, -75), (54, -60), (72, -100), (80, -70), (72, -42), (75, -28), (67, -36), (62, -46), (10, -74), (0, -60), (-8, -44), (-15, -60), (-30, -62), (-45, -70), (21, -78)),
         SP: ((-22, 120), (-32, 120), (-18, 132), (-5, 138), (-3, 131), (-6, 147), (-9, 160), (-42, 172), (-20, 172), (-17, -178), (-12, 128), (-42, 146), (-14, -165)),
         EU: ((43, 11), (39.5, -4), (47, 1), (55, -3), (64.5, -18), (62, 10), (67, 22), (78, 20), (60, 32), (56, 52), (64, 52), (50, 46), (47, 42), (48, 32), (42, 24.5), (39, 22), (37.5, 15.2))}
    return [(k, *p) for k, v in H.items() for p in v]


_EARTH = {}


def earth_macro(g):
    if "m" not in _EARTH:
        _EARTH["m"] = earth_land()
        q = Grid(2048)
        m = shrink(_EARTH["m"], 2048) - 0.5
        _EARTH["sd"] = arc_to(q, coast_points(q, m), 14) * np.where(m > 0, 1, -1).astype(F32)
    m = shrink(_EARTH["m"], g.W)
    sd = _EARTH["sd"]
    if g.W > 2048:
        for _ in range(int(math.log2(g.W // 2048))):
            sd = up2(sd)
    elif g.W < 2048:
        sd = shrink(sd, g.W)
    n1 = g.fbm(2.2, 20, 0.55, seed=501)
    n2 = g.fbm(7, 20, 0.55, seed=502)
    rg = g.ridged(9, 20, 0.52, seed=503, warp=g.warp(0.03, 6, 5, 504))
    inl = np.maximum(sd, 0)
    h = 0.012 + 0.07 * (1 - np.exp(-inl / 3)) + 0.05 * smooth(1, 9, inl) * (0.6 + n1) + 0.045 * smooth(0, 2, inl) * (n2 + 0.6 * (rg - .35))
    wr = g.warp(0.026, 8, 6, 505, 0.6)
    mt = np.zeros_like(h)
    for r in RANGES:
        D, V = polyline(g, r[1:], wr)
        x = D / V
        b = np.exp(-(x / 0.95) ** 2) * r[0]
        mt = np.maximum(mt, b)
    h += mt * (0.30 + 1.15 * rg) * smooth(-0.1, 1.0, inl)
    # Greenland and Antarctica are ice domes
    ice = np.maximum(smooth(59, 63, g.LAT) * (g.LON > -58) * (g.LON < -20) * (1 - smooth(82.6, 84.5, g.LAT)),
                     smooth(-61, -64, g.LAT))
    ice = ice * smooth(5, 7, g.dist(65, -18))
    h = lerp(h, 0.05 + 0.32 * (1 - np.exp(-inl / 4)) + 0.35 * mt * rg, ice * (inl > 0))
    # sea floor: shelves, slopes, ridges
    off = np.maximum(-sd, 0)
    shelf = np.maximum(0.35, 0.75 + 1.5 * g.fbm(4, 5, 0.6, seed=508)).astype(F32)
    base = shelf.copy()
    for a, o, r, w in ((56, 4, 9, 6), (4, 108, 11, 6), (-46, -63, 9, 5), (73, 90, 30, 6), (72, 150, 22, 6), (46, -52, 7, 4), (24, -78, 4, 3), (28, -84, 5, 2.4), (62, -172, 11, 6), (38, 123, 8, 6),
                       (-10, 133, 10, 5), (60, -85, 9, 6), (-38, 146, 4, 2), (71, 40, 14, 6), (52, -8, 6, 3), (22, 90, 4, 2), (27, 52, 4, 4), (28, 122, 5, 4), (-1, -47, 5, 3), (42, 30, 1, 1)):
        shelf = np.maximum(shelf, base + w * (1 - smooth(r * .5, r, g.dist(a, o))))
    k = smooth(0.3, 1.7, off / (shelf * (1 + 0.9 * n2)))
    ridge = g.ridged(3.0, 8, 0.5, seed=506, warp=g.warp(.2, 1.5, 4, 507))
    sea = -(0.02 + 0.05 * smooth(0, 1, off / shelf) + k * (0.62 - 0.35 * smooth(.6, .95, ridge) + 0.25 * n1 + 0.12 * n2))
    h = np.where(m > 0.5, np.maximum(h, 0.004), np.minimum(sea, -0.004)).astype(F32)
    K = 0.010 + 0.05 * smooth(0.03, 0.35, mt) + 0.01 * smooth(0, .5, n1)
    K = np.where(ice > .5, 0.002, K)
    return h, K.astype(F32), (0.0022 * mt).astype(F32), dict(mt=mt, ice=ice, m=m, sd=sd, rg=rg)


def blobs(g, warp, items):
    """Sum of soft ellipses: (lat, lon, radius lat, radius lon, weight)."""
    s = np.zeros((g.H, g.W), F32)
    dla, dlo = warp
    for a, o, ra, ro, wt in items:
        q = ((g.LAT + dla - a) / ra) ** 2 + (((g.LON + dlo - o + 180) % 360 - 180) / ro) ** 2
        s += wt * np.exp(-q * 0.9)
    return s


def earth(W):
    g, h, A, x = grow(earth_macro, (22, 12, 6), W)
    f = g.fbm
    land = x["m"] > 0.5
    h = np.where(land, np.maximum(h, 0.002), np.minimum(h, -0.002)).astype(F32)
    n1 = f(2.5, 20, 0.58, seed=510, warp=g.warp(0.08, 3, 6, 511))
    n2 = f(8, 20, 0.62, seed=512, warp=g.warp(0.03, 8, 6, 513))
    fine = f(45, 20, 0.66, seed=514)
    al = np.abs(g.LAT)
    # moisture: belts, then what the real continents do
    wj = (5 * n1 + 2 * n2, 7 * f(2.5, 20, 0.58, seed=516) + 2 * n2)
    belt = 0.80 * np.exp(-(g.LAT / 11) ** 2) - 0.38 * np.exp(-((al - 25) / 8.5) ** 2) + 0.38 * np.exp(-((al - 50) / 13) ** 2)
    dry = blobs(g, wj, ((23, 2, 8.5, 22, -1.5), (22, 25, 8, 14, -1.5), (24, 45, 9, 11, -1.4), (29, 57, 6, 8, -.9), (27, 71, 4.5, 5, -.7), (40, 61, 6, 11, -.9), (39.5, 83, 3.6, 8, -1.3), (42.5, 104, 5, 11, -1.0), (47, 80, 5, 10, -.5),
                        (34, 88, 5, 9, -.6), (-24, 134, 9, 14, -1.1), (-27, 122, 7, 8, -.9), (-24, 17, 8, 6, -1.0), (-20, 13.5, 8, 2, -.8), (-22, -69, 9, 2.6, -1.4), (-43, -68, 8, 4, -.8), (-10, -78, 6, 1.4, -.6),
                        (34, -113, 6, 6, -1.0), (39, -117, 5, 5, -.7), (28, -104, 5, 4, -.8), (43, -106, 7, 6, -.45), (28, -113, 5, 2.4, -.8), (9, 47, 6, 5, -.9), (3, 41, 5, 4, -.5), (36, 40, 5, 6, -.5), (-8, -39, 6, 4, -.55),
                        (34, 5, 2.4, 10, -.3), (38, 34, 2.6, 5, -.3), (52, 60, 5, 10, -.25), (72, -90, 12, 40, -.2), (16.5, 77, 5, 3, -.3)))
    wet = blobs(g, wj, ((-4, -62, 9, 11, .55), (6, -73, 6, 5, .3), (1, 20, 6, 10, .5), (7, -9, 3, 6, .4), (1, 113, 8, 12, .5), (-5, 141, 5, 7, .5), (24, 95, 5, 5, .55), (14, 104, 7, 6, .4), (27, 113, 6, 8, .55), (36, 137, 6, 5, .5),
                        (34, -84, 6, 8, .65), (45, -74, 6, 9, .4), (50, -124, 9, 3.4, .5), (52, 5, 8, 12, .3), (-27, -51, 6, 6, .5), (-20, -47, 6, 6, .2), (-44, -73, 8, 1.6, .7), (-42, 171, 6, 4, .6), (-34, 151, 6, 2.6, .5), (-16, 146, 5, 1.6, .4),
                        (-18, 48.6, 7, 1.6, .5), (43, 42, 2, 5, .3), (22, 88, 4, 5, .3), (12, 75.4, 6, 1.2, .5), (20, -76, 4, 8, .55), (15, 122, 5, 4, .6), (23.5, 121, 2.4, 2, .7), (20, 110, 3, 3, .5), (32, 131, 3, 3, .3), (22, 81, 5, 5, .45), (13, 79, 5, 3, .25), (26, 84, 2.5, 8, .4), (29, 77, 3, 4, .45), (31, 73, 3, 3, .5), (17, -90, 4, 5, .5), (10, -84, 3, 3, .4), (9, 38, 3, 3, .5), (56, 100, 7, 30, .15), (-30, 30, 4, 2.4, .3)))
    mo = 0.42 + belt + dry + wet + 0.24 * n1 + 0.26 * n2 + 0.10 * fine + 0.10 * np.exp(-np.maximum(x["sd"], 0) / 1.5)
    river = np.clip(np.log10(np.maximum(A, 1e-3) / 0.8) / 1.7, 0, 1) * land
    rw = np.clip(g.blur(river.astype(F32), 0.12) * 1.6, 0, 1)
    river *= smooth(0.12, 0.34, mo)
    mo += 0.22 * rw * smooth(0.1, .3, mo)
    # the great desert rivers
    nile, water = earth_rivers.basins(g.lat, g.lon)
    river = np.maximum(river, water * land)
    mo = np.maximum(mo, 0.72 * nile)
    hot = 30 - 0.0078 * al ** 2.02 - 0.9 * np.maximum(al - 62, 0) * .5 - 26 * np.maximum(h - 0.10, 0) + 2.5 * n1 + 1.2 * n2
    hot -= 4 * np.exp(-((g.LAT - 66) / 10) ** 2) * ((g.LON < -60) & (g.LON > -110))
    # ground colour by moisture for warm, temperate and cold climates
    v = np.clip(mo + 0.10 * fine, 0, 1.4) / 1.4
    warm = ramp(v, [(0, (214, 182, 132)), (.10, (204, 168, 116)), (.20, (178, 146, 96)), (.30, (138, 124, 72)), (.42, (96, 100, 52)), (.58, (60, 78, 38)), (.8, (38, 62, 32)), (1, (30, 54, 29))])
    temp = ramp(v, [(0, (190, 166, 126)), (.12, (172, 150, 108)), (.22, (146, 134, 88)), (.34, (108, 114, 64)), (.48, (72, 90, 44)), (.65, (46, 70, 34)), (1, (34, 58, 32))])
    cold = ramp(v, [(0, (142, 130, 106)), (.2, (118, 112, 84)), (.4, (78, 84, 56)), (.6, (48, 64, 42)), (1, (38, 54, 38))])
    img = lerp(cold, temp, smooth(1, 9, hot)[..., None])
    img = lerp(img, warm, smooth(15, 23, hot)[..., None])
    # sand seas are yellow, Australia is red, volcanic and stony deserts are dark
    arid = (1 - smooth(0.10, 0.42, mo)) * land
    red = blobs(g, wj, ((-25, 132, 9, 15, 1), (-22, 118, 6, 8, .8), (-24, 18, 7, 6, .5), (36, -111, 4, 4, .55), (25, 48, 8, 5, .3), (28, 5, 5, 8, .3)))
    img = mix(img, (176, 104, 62), np.clip(red, 0, 1) * arid * 0.72)
    img = mix(img, (142, 112, 86), arid * smooth(0.02, .4, n2 + .8 * x["mt"]) * 0.5)
    img = mix(img, (232, 204, 154), arid * smooth(0.0, .5, f(6, 6, .5, seed=520)) * (1 - smooth(.1, .3, h)) * 0.55)
    # tundra, high rock, snow
    img = mix(img, ramp(0.5 + .9 * n2 + .3 * fine, [(0, (92, 92, 70)), (1, (134, 126, 100))]), (1 - smooth(-10, -3, hot + 3 * n2)) * 0.85)
    step = 360 / W
    slope = np.hypot((np.roll(h, -1, 1) - np.roll(h, 1, 1)) / np.maximum(g.cos, .03)[:, None], np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * step)
    cav = np.clip(cavity(g, h, 0.35) * 22, -1, 1) + 0.6 * np.clip(cavity(g, h, 0.12) * 45, -1, 1)
    img = mix(img, ramp(0.5 + .7 * fine + .5 * n2, [(0, (104, 92, 78)), (1, (156, 140, 118))]), 0.65 * smooth(.30, .75, h) + 0.30 * smooth(.15, .6, slope) * smooth(.08, .3, h))
    # fields and clearings where people farm
    farm = blobs(g, wj, ((41, -92, 6, 9, 1), (50, 10, 6, 16, .8), (50, 34, 5, 12, .9), (34, 114, 6, 6, 1), (27, 80, 4, 9, .9), (-33, -61, 5, 5, .8), (45, 126, 4, 5, .7), (-22, -50, 4, 5, .6), (9, 5, 3, 8, .5), (52, -108, 3, 9, .7), (15, 102, 3, 3, .6)))
    img = mix(img, (142, 134, 78), np.clip(farm, 0, 1) * smooth(-.15, .45, f(22, 5, .7, seed=518) + .4 * fine) * 0.42 * smooth(.3, .6, mo))
    img *= (1 + 0.17 * cav + 0.16 * fine + 0.08 * n2)[..., None]
    snow = smooth(-2.5, -10.5, hot + 5 * fine + 3 * n2 - 5 * np.clip(cav, -1, 1) * smooth(.2, .5, h))
    snow = np.maximum(snow * smooth(.05, .3, h + .02 * np.maximum(al - 60, 0)), smooth(71, 80, g.LAT + 6 * n2 + 20 * h))
    icecol = ramp(0.5 + .6 * n2 + .5 * cav, [(0, (206, 220, 232)), (1, (248, 250, 252))])
    img = mix(img, icecol, np.clip(snow, 0, 1))
    img = mix(img, icecol, x["ice"] * smooth(0.05, 0.6, x["sd"] + 0.5 * n2) * land)
    img = mix(img, (38, 66, 74), smooth(0.45, 0.8, river) * 0.7 * (hot > 0) * (1 - x["ice"]))
    # sea
    d = -h + 0.02 * n2 * smooth(0, .1, -h)
    trop = np.exp(-(g.LAT / 28) ** 2)[..., None]
    shal = lerp(np.array((34, 66, 76), F32), np.array((44, 104, 112), F32), trop)
    midc = lerp(np.array((14, 40, 62), F32), np.array((14, 58, 82), F32), trop)
    deep = np.array((7, 22, 46), F32); dee2 = np.array((5, 14, 33), F32)
    sea = lerp(shal, midc, smooth(0.0, 0.055, d)[..., None])
    sea = lerp(sea, deep, smooth(0.05, 0.30, d)[..., None])
    sea = lerp(sea, dee2, smooth(0.35, 0.85, d)[..., None])
    sea *= (1 + .10 * n1 + .05 * n2)[..., None]
    # reefs and sand banks in warm shallows; pack ice in the Arctic
    reef = trop[..., 0] * smooth(.25, .6, f(30, 5, .6, seed=530) + 0.5 * n2) * (1 - smooth(0.03, .09, d))
    sea = mix(sea, (84, 142, 138), reef * .5)
    pack = np.maximum(smooth(74, 81, g.LAT + 9 * n1 + 2 * n2), smooth(-64, -69, g.LAT + 6 * n1 + 2 * n2))
    crack = smooth(.05, .16, np.abs(f(16, 5, .55, seed=531, warp=g.warp(.02, 12, 4, 532))) + .1 * (pack - .3))
    sea = mix(sea, ramp(.5 + n2 + .3 * fine, [(0, (170, 192, 210)), (1, (234, 241, 246))]), pack * (0.72 + 0.28 * crack) * .95)
    img = np.where(land[..., None], img, sea)
    hn = np.maximum(h, 0) + 0.004 * f(60, 20, .6, seed=540) * land * (1 - .7 * x["ice"])
    r = dict(g=g, h=h, img=img, normal=normals(g, hn, 60, ~land), sea=np.where(land, np.maximum(h, 1e-3), np.minimum(h, -1e-3)), h01=np.clip(h / 1.3, 0, 1) ** .7, river=river, A=A, lights=None)
    dry_ = shrink(mo + .6 * nile, W // 2); cold_ = shrink(hot, W // 2)

    def people(q):
        z = np.zeros((q.H, q.W), F32)
        p = blobs(q, (z, z), ((40, -78, 6, 9, 2.2), (34, -84, 5, 8, 1.3), (42, -90, 5, 8, 1.2), (31, -97, 4, 5, 1.0), (36, -120, 4, 2.5, 1.7), (47, -122, 2, 2, 1.0), (20, -100, 3, 5, 1.2), (6, -75, 5, 3, .9), (-23, -47, 4, 6, 1.6), (-34, -59, 3, 4, 1.1), (-33, -71, 3, 1.5, .8), (10, -67, 1.5, 4, .8),
                                (50, 6, 5, 9, 2.4), (45, 10, 3, 6, 1.5), (52, 22, 5, 9, 1.4), (55, 38, 4, 7, 1.2), (40, -4, 4, 5, 1.1), (39, 32, 3, 6, 1.0), (30.5, 31, 1.6, 1.6, 2.4), (33, 44, 3, 4, 1.2), (25, 50, 4, 5, 1.2), (32, 35.4, 2, 1.4, 1.6),
                                (28, 78, 4, 7, 2.3), (19, 75, 5, 4, 1.4), (12, 78, 3, 2.6, 1.4), (24, 89, 2.5, 3, 2.0), (31, 73, 3, 3, 1.4), (33, 116, 6, 6, 2.3), (23, 114, 2, 3, 2.2), (39, 116, 3, 4, 1.8), (44, 126, 3, 4, .9), (30, 105, 3, 3, 1.4), (36, 138, 3, 4, 2.6), (37, 127, 2, 2, 2.4), (24, 120.6, 1.6, 1, 2.2),
                                (14, 101, 3, 3, 1.4), (-7, 110, 1.6, 5, 2.2), (3, 102, 2, 2, 1.4), (14, 121, 2, 1.6, 1.8), (10.5, 106.5, 2, 2, 1.4), (7, 5, 3, 7, 1.4), (-26, 28, 2.5, 3, 1.4), (-33, 150, 4, 3, 1.3), (-37, 145, 2, 2.4, 1.2), (-32, 116, 1.6, 1.4, .9), (-1, 36, 2, 2.6, .8), (-41, 174, 3, 2, .8), (34, -6, 2, 3, .9), (36.6, 4, 1.2, 5, .9)))
        return (.16 + p) * (.12 + .88 * smooth(-.05, .25, dry_)) * smooth(-6, 4, cold_)
    r["lights"], _ = lights_for("earth", r, 5200, 560, 1.0, coast=1.1, river=.5, seat=16, base=.55, lat_lim=70, extra=people, size=(.09, 1.1), roads=.19, spread=1.45, reach=7, power=.95)
    return r


# ---------------------------------------------------------------- gas giants and weather

@njit(parallel=True, **_FM)
def _trace(lat, lon, U, V, dt, steps):
    """Follow the flow backwards; U, V are frames (t, H, W) of degrees per unit time."""
    T, H, W = U.shape
    h, w = lat.shape
    la = lat.copy(); lo = lon.copy()
    for j in prange(h):
        for i in range(w):
            a = la[j, i]; o = lo[j, i]
            for s in range(steps):
                ft = F32(s) / max(steps - 1, 1) * (T - 1)
                t0 = min(int(ft), max(T - 2, 0)); tt = F32(ft - t0) if T > 1 else F32(0)
                t1 = min(t0 + 1, T - 1)
                y = (F32(90) - a) / F32(180) * H - F32(.5); x = (o + F32(180)) / F32(360) * W - F32(.5)
                y = min(max(y, F32(0)), F32(H - 1.001))
                y0 = int(y); x0 = int(math.floor(x)); fy = F32(y - y0); fx = F32(x - x0)
                xa = x0 % W; xb = (x0 + 1) % W
                c00 = (1 - fy) * (1 - fx); c01 = (1 - fy) * fx; c10 = fy * (1 - fx); c11 = fy * fx
                u = (U[t0, y0, xa] * c00 + U[t0, y0, xb] * c01 + U[t0, y0 + 1, xa] * c10 + U[t0, y0 + 1, xb] * c11) * (1 - tt) + (U[t1, y0, xa] * c00 + U[t1, y0, xb] * c01 + U[t1, y0 + 1, xa] * c10 + U[t1, y0 + 1, xb] * c11) * tt
                v = (V[t0, y0, xa] * c00 + V[t0, y0, xb] * c01 + V[t0, y0 + 1, xa] * c10 + V[t0, y0 + 1, xb] * c11) * (1 - tt) + (V[t1, y0, xa] * c00 + V[t1, y0, xb] * c01 + V[t1, y0 + 1, xa] * c10 + V[t1, y0 + 1, xb] * c11) * tt
                o = o - u * dt; a = min(max(a - v * dt, F32(-89.9)), F32(89.9))
            la[j, i] = a; lo[j, i] = o
    return la, lo


def flow(q, psi, zonal=None):
    """Velocity (degrees of longitude, degrees of latitude) from a stream function."""
    st = 180 / q.H
    c = np.maximum(q.cos, .12)[:, None]
    p = np.concatenate([psi[:1], psi, psi[-1:]])
    dlat = (p[:-2] - p[2:]) / (2 * st)
    dlon = (np.roll(psi, -1, 1) - np.roll(psi, 1, 1)) / (2 * st)
    pole = 1 - smooth(74, 86, np.abs(q.LAT))
    u = -dlat / c * pole
    v = dlon / c * pole
    if zonal is not None:
        u = u + zonal[:, None] / c * pole
    return u.astype(F32), v.astype(F32)


def oval(q, lat, lon, rx, ry):
    dx = ((q.LON - lon + 180) % 360 - 180) * math.cos(lat * D2R)
    return np.hypot(dx / rx, (q.LAT - lat) / ry)


def unit(lat, lon):
    c = np.cos(lat * D2R)
    return (c * np.sin(lon * D2R)).astype(F32), np.sin(lat * D2R).astype(F32), (c * np.cos(lon * D2R)).astype(F32)


JETS = [(-90, 0), (-70, 3), (-60, 9), (-53, 26), (-48, 2), (-43, 24), (-39.5, -2), (-36, 30), (-32, -14), (-27, 40), (-23, 6), (-19.5, -60), (-14, 4), (-8, 100), (-4, 82), (0, 74), (4, 86), (7.5, 104), (13, 6), (17, -26),
        (20.5, 30), (23.8, 140), (27, 24), (31, -26), (35, 26), (39, -12), (42.5, 20), (47, -4), (52, 14), (56, 0), (62, 12), (70, 3), (90, 0)]


def jupiter(W):
    q = Grid(min(2048, W)); g = Grid(W)
    zon = np.interp(-q.lat, [-p[0] for p in JETS[::-1]], [p[1] for p in JETS[::-1]])
    zon = ndimage.gaussian_filter1d(zon, 1.1 * q.H / 180).astype(F32)
    ovs = [(-22.3, 62, 9.4, 5.6, 1.0)] + [(-33.6, -152, 2.6, 1.7, .5), (-33.2, -127, 3.3, 2.1, .5), (-33.9, -104, 2.2, 1.5, .45), (-33.4, 12, 3.8, 2.3, .55), (-34, 131, 2.4, 1.6, .5)] + \
          [(-40.8, -61, 2.3, 1.5, .4), (-41.2, -38, 1.5, 1.1, .3), (-40.4, 84, 1.9, 1.4, .4), (-51, -140, 1.5, 1.1, .3), (-52.5, 40, 1.8, 1.3, .3), (-58, 118, 1.4, 1.2, .3)] + \
          [(41.5, -90, 1.8, 1.2, .3), (42.2, 66, 1.4, 1.0, .3), (18.6, -128, 2.3, 1.3, .4), (56, -20, 1.6, 1.3, .3), (60, 100, 1.5, 1.3, .3)]
    barges = [(15.4, o, 3.2, .95) for o in (-175, -96, -62, -8, 44, 101, 150)]
    turb = np.interp(q.lat, [-90, -60, -48, -30, -22, -14, -8, 0, 7, 14, 20, 26, 34, 46, 60, 90], [.8, .85, .62, .50, .52, 1.10, .60, .28, .80, 1.05, .48, .52, .60, .62, .80, .8]).astype(F32)[:, None]
    wake = np.exp(-(((q.LON - 62 + 34 + 180) % 360 - 180) / 26) ** 2 - ((q.LAT + 15.5) / 5) ** 2)
    calm = np.ones_like(wake)
    for a, o, rx, ry, k in ovs:
        calm *= smooth(.9, 1.5, oval(q, a, o, rx, ry))
    U, V = [], []
    for t in range(4):
        ps = 0
        for fr, amp, sd in ((5, 95, 0), (11, 62, 1), (23, 34, 2), (47, 15, 3)):
            m = tuple(a + b for a, b in zip((q.X, q.Y * 2.0, q.Z), (.05 * t, 0, .04 * t * (1 + sd))))
            ps = ps + amp * q.fbm(fr * .7, 1, seed=900 + sd * 10, warp=m)
        ps = ps * turb * (1 + 1.5 * wake) * (.12 + .88 * calm)
        for a, o, rx, ry, k in ovs:
            e = oval(q, a, o, rx, ry)
            s = 1 if a < 0 else -1
            ps = ps + s * 95 * k * ry * np.exp(-(e / 1.05) ** 4) * .55
        for a, o, rx, ry in barges:
            ps = ps - 20 * np.exp(-oval(q, a, o, rx, ry) ** 2)
        u, v = flow(q, ps, zon)
        U.append(u); V.append(v)
    U, V = np.stack(U), np.stack(V)

    def paint(rows, sub):
        lat = (90 - (np.arange(rows.start * sub, rows.stop * sub) + .5) / (g.H * sub) * 180).astype(F32)
        la0 = np.repeat(lat[:, None], g.W, 1)
        lo0 = np.repeat(g.lon[None], len(lat), 0)
        L1, O1 = _trace(la0, lo0, U, V, F32(.0045), 130)
        L2, O2 = _trace(la0, lo0, U[::-1].copy() * F32(.8), V[::-1].copy() * F32(1.25), F32(.0032), 60)

        class P:
            pass
        A = unit(L1, O1); B = unit(L2, O2); Z = unit(la0, lo0)

        def n(p, fr, octs, sd, gain=.5, sy=3.0):
            return _fbm(p[0], p[1] * F32(sy), p[2], F32(fr), octs, F32(gain), F32(2), sd, 0)
        a1 = n(A, 3.0, 4, 920); a2 = n(A, 9, 3, 921, .6); b1 = n(B, 8, 4, 922, .6); b2 = n(B, 26, 3, 923, .6)
        # the source latitude carries the band pattern; a long slow wave keeps the edges from being ruler straight
        s = L1 * F32(.70) + L2 * F32(.30) + 2.2 * a1 + 1.1 * b1 + 1.3 * n(Z, 2.6, 2, 933, .5, .6)
        stops = [(-90, (104, 98, 104)), (-74, (120, 112, 112)), (-69, (146, 134, 126)), (-65, (118, 106, 104)), (-60, (160, 144, 130)), (-56, (134, 114, 102)), (-52, (182, 164, 144)), (-48, (142, 116, 100)), (-45, (190, 168, 144)), (-42, (140, 110, 92)), (-39, (196, 176, 152)), (-35.5, (164, 132, 108)), (-31, (150, 112, 86)),
                 (-28, (214, 194, 166)), (-24, (238, 226, 204)), (-21, (226, 200, 166)), (-19, (160, 98, 66)), (-16, (136, 78, 52)), (-12, (176, 118, 82)), (-9.5, (140, 84, 58)), (-7, (206, 168, 128)), (-4, (240, 228, 204)), (0, (232, 212, 178)), (4, (240, 228, 206)),
                 (6.6, (196, 172, 146)), (8.2, (128, 82, 60)), (11, (150, 86, 54)), (14.5, (120, 66, 42)), (17.5, (184, 132, 92)), (20, (240, 228, 206)), (23.2, (230, 208, 176)), (25, (186, 122, 78)), (28, (198, 146, 104)), (31.5, (226, 208, 182)), (35, (176, 146, 120)), (39, (202, 180, 154)),
                 (42.5, (142, 112, 94)), (46, (188, 166, 144)), (50, (146, 122, 108)), (55, (172, 154, 138)), (60, (128, 114, 108)), (65, (152, 140, 132)), (71, (120, 112, 114)), (90, (102, 100, 108))]
        img = ramp(s, stops)
        # filaments: thin bright and dark streaks carried by the flow
        fil = 0.55 * a2 + 0.40 * b2 + .3 * b1
        img *= (1 + .26 * fil)[..., None]
        img = mix(img, (246, 238, 222), np.clip(smooth(.22, .62, a2 + .5 * b2) * .55, 0, 1))
        img = mix(img, (112, 62, 42), np.clip(smooth(.25, .65, -a2 + .5 * b1) * .38 * (np.abs(la0) < 48), 0, 1))
        # blue-grey festoons hanging from the north edge of the equatorial zone
        wv = np.sin((lo0 + 9 * n(Z, 2.2, 3, 930)) * D2R * 12)
        fe = np.exp(-((la0 - 6.6 + 1.1 * wv + 1.5 * b1) / 1.25) ** 2) * smooth(-.2, .8, wv + .8 * a1)
        hook = np.exp(-(((la0 - 2.6) - 1.8 * np.sin((lo0 - la0 * 3.2 + 9 * a1) * D2R * 12) + 2 * b1) / .75) ** 2) * smooth(-.1, .5, a1 + .6 * b1) * .6
        img = mix(img, (104, 112, 128), np.clip(fe * .78 + hook * .62, 0, .85))
        # ovals

        class R:
            LAT = la0; LON = lo0
        for a, o, rx, ry, k in ovs[1:]:
            e = oval(R, a, o, rx, ry) + .10 * b1
            img = mix(img, (118, 84, 66), .45 * np.exp(-((e - 1.12) / .16) ** 2))
            img = mix(img, (246, 240, 228), (1 - smooth(.55, 1.05, e + .12 * b2)) * .82)
            img = mix(img, (214, 196, 172), .5 * np.exp(-((e - .55) / .14) ** 2))
        for a, o, rx, ry in barges:
            e = oval(R, a, o, rx, ry) + .15 * b1
            img = mix(img, (92, 44, 30), (1 - smooth(.5, 1.05, e)) * .8)
        a, o, rx, ry, k = ovs[0]
        e = oval(R, a, o, rx, ry)
        dx = ((lo0 - o + 180) % 360 - 180) * math.cos(a * D2R) / rx; dy = (la0 - a) / ry
        th = np.arctan2(dy, dx)
        hollow = (1 - smooth(1.05, 1.62, e + .16 * b1 + .10 * np.sin(th))) * smooth(-1.35, -.2, dy + .2)
        img = mix(img, (244, 232, 212), hollow * .85)
        swirl = _fbm((np.cos(th + e * 5.5) * e).astype(F32), (np.sin(th + e * 5.5) * e * 1.0).astype(F32), (e * 2.5).astype(F32), F32(2.6), 5, F32(.58), F32(2), 940, 0)
        spot = ramp(e + .34 * swirl, [(0, (150, 70, 50)), (.35, (180, 92, 64)), (.62, (202, 122, 88)), (.85, (176, 92, 66)), (1.0, (220, 164, 128))])
        img = mix(img, spot, (1 - smooth(.84, 1.06, e + .12 * b1 + .06 * a2)) * .95)
        img = mix(img, (120, 66, 48), .30 * np.exp(-((e - 1.0) / .045) ** 2))
        # polar storms
        al = np.abs(la0)
        cell = smooth(.12, .42, b1 + .5 * b2) * smooth(52, 66, al)
        img = mix(img, (176, 170, 168), cell * .35)
        img *= (1 + .07 * n(Z, 60, 3, 950, .6, 2.0) * smooth(4, 30, al))[..., None]
        return img.reshape(-1, sub, g.W, 3).mean(1)
    out = np.concatenate([paint(slice(k, k + 256), 2) for k in range(0, g.H, 256)])
    # keep the poles free of the stretched trace
    save_webp("jupiter_albedo.webp", out, 92)


def saturn(W):
    q = Grid(min(2048, W)); g = Grid(W)
    zon = (60 * np.exp(-(q.lat / 14) ** 2) * 1.6 + 22 * np.sin(q.lat * D2R * 9)).astype(F32)
    ps = sum(a * q.fbm(f, 1, seed=1000 + f, warp=(q.X, q.Y * 2.5, q.Z)) for f, a in ((6, 20), (15, 14), (33, 9), (60, 4)))
    spots = [(38, -60, 3.2, 1.7, 1), (37, -20, 2.0, 1.2, 1), (-41, 80, 3.4, 1.9, 1), (-43, 130, 2.2, 1.3, 1), (62, 40, 2.4, 1.6, 1), (-12, -110, 5.0, 2.2, .7), (-58, -60, 2.0, 1.5, 1)]
    for a, o, rx, ry, k in spots:
        ps = ps + (1 if a < 0 else -1) * 40 * k * ry * np.exp(-(oval(q, a, o, rx, ry) / 1.05) ** 4)
    u, v = flow(q, ps, zon)
    L, O = _trace(g.LAT.copy(), g.LON.copy(), u[None], v[None], F32(.005), 80)
    A = unit(L, O)
    n1 = _fbm(A[0], A[1] * F32(4), A[2], F32(4), 4, F32(.55), F32(2), 1010, 0)
    s = L + .7 * n1
    img = ramp(s, [(-90, (150, 138, 112)), (-70, (178, 160, 122)), (-58, (196, 174, 130)), (-52, (184, 160, 118)), (-44, (206, 184, 140)), (-38, (194, 168, 122)), (-30, (214, 192, 146)), (-24, (200, 172, 124)), (-17, (222, 200, 152)), (-11, (206, 176, 124)), (-6, (234, 214, 170)),
                   (0, (240, 222, 180)), (6, (236, 216, 172)), (10, (210, 180, 128)), (16, (224, 202, 154)), (22, (202, 174, 128)), (28, (216, 194, 148)), (35, (196, 172, 128)), (42, (208, 188, 146)), (50, (186, 166, 126)), (58, (194, 178, 140)), (66, (170, 160, 130)), (76, (152, 150, 130)), (82, (130, 136, 126)), (90, (112, 122, 120))])
    fineb = np.interp(s, np.linspace(-90, 90, 900), ndimage.gaussian_filter1d(np.random.default_rng(3).normal(size=900), 1.3))
    n2 = _fbm(A[0], A[1] * F32(7), A[2], F32(14), 6, F32(.6), F32(2), 1011, 0)
    img = (img / 200) ** 1.35 * 176                                              # deeper colors between the bright zones
    img *= (1 + .045 * fineb + .06 * n1 + .11 * n2)[..., None]
    for a, o, rx, ry, k in spots:
        e = oval(g, a, o, rx, ry) + .25 * n2
        img = mix(img, (236, 222, 190), (1 - smooth(.45, 1.05, e)) * .42 * k); img = mix(img, (128, 108, 78), .32 * k * np.exp(-((e - 1.1) / .2) ** 2))
    # the hexagon round the north pole
    lon6 = (g.LON % 60) - 30
    hexr = 13.2 * math.cos(math.pi / 6) / np.cos(lon6 * D2R)
    c = 90 - g.LAT
    img = mix(img, (150, 146, 118), .55 * np.exp(-((c - hexr) / .7) ** 2))
    img = mix(img, (120, 128, 116), .45 * (1 - smooth(-1.5, .5, c - hexr)))
    save_webp("saturn_albedo.webp", img, 92)


def uranus(W):
    g = Grid(W // 4)
    n = g.fbm(3, 5, .5, seed=1100, warp=(g.X, g.Y * 5, g.Z))
    img = ramp(g.LAT + 3 * n, [(-90, (150, 200, 208)), (-45, (158, 210, 216)), (-15, (168, 218, 222)), (0, (164, 214, 220)), (20, (172, 220, 224)), (40, (182, 226, 228)), (60, (198, 234, 234)), (90, (212, 240, 238))])
    img *= (1 + .012 * n + .01 * np.sin(g.LAT * D2R * 22))[..., None]
    save_webp("uranus_albedo.webp", img, 95)


def neptune(W):
    g = Grid(W // 4); q = g
    zon = (-50 * np.cos(q.lat * D2R * 2.2)).astype(F32)
    ps = sum(a * q.fbm(f, 1, seed=1200 + f, warp=(q.X, q.Y * 2, q.Z)) for f, a in ((5, 30), (12, 16), (25, 7)))
    ps = ps + 200 * np.exp(-oval(q, -21, 30, 9, 5) ** 4)
    u, v = flow(q, ps, zon)
    L, O = _trace(g.LAT.copy(), g.LON.copy(), u[None], v[None], F32(.005), 90)
    A = unit(L, O)
    n1 = _fbm(A[0], A[1] * F32(5), A[2], F32(4), 5, F32(.55), F32(2), 1210, 0)
    img = ramp(L + 4 * n1, [(-90, (52, 84, 158)), (-62, (68, 106, 178)), (-45, (56, 94, 170)), (-25, (74, 118, 190)), (-5, (64, 108, 184)), (20, (80, 124, 196)), (45, (62, 102, 176)), (90, (50, 84, 154))])
    img *= (1 + .09 * n1)[..., None]
    e = oval(g, -21, 30, 9, 5) + .1 * n1
    img = mix(img, (30, 54, 128), (1 - smooth(.6, 1.05, e)) * .75)
    cir = smooth(.24, .55, n1) * (np.exp(-((g.LAT + 28) / 5) ** 2) + np.exp(-((g.LAT + 46) / 4) ** 2) * .8 + .7 * np.exp(-((g.LAT - 26) / 5) ** 2))
    img = mix(img, (214, 230, 250), np.clip(cir * .5, 0, .5))
    save_webp("neptune_albedo.webp", img, 94)


def rings():
    n = 4096
    x = np.arange(n) / (n - 1)
    r = 1.11 + x * (2.27 - 1.11)                 # in Saturn radii, D ring to A ring edge
    rng = np.random.default_rng(12)

    def ringlets(sig, seed):
        a = ndimage.gaussian_filter1d(np.random.default_rng(seed).normal(size=n), sig)
        return a / a.std()
    fine = .5 * ringlets(1.2, 1) + .6 * ringlets(4, 2) + .7 * ringlets(12, 3) + .5 * ringlets(34, 4)
    op = np.interp(r, [1.11, 1.235, 1.239, 1.30, 1.45, 1.524, 1.528, 1.62, 1.72, 1.80, 1.945, 1.950, 1.955, 2.022, 2.027, 2.10, 2.20, 2.268, 2.27],
                   [.00, .03, .10, .14, .22, .30, .72, .80, .94, .97, .96, .80, .05, .05, .72, .66, .60, .55, 0])
    var = np.interp(r, [1.11, 1.24, 1.52, 1.53, 1.65, 1.95, 1.96, 2.02, 2.03, 2.27], [.01, .06, .07, .16, .09, .05, .018, .018, .045, .04])
    op = op + var * fine
    # Cassini division has faint ringlets of its own; Encke and Keeler gaps are empty
    op += .10 * np.exp(-((r - 1.988) / .010) ** 2) + .06 * np.exp(-((r - 2.004) / .004) ** 2)
    for c, w in ((2.214, .0030), (2.265, .0012), (1.290, .0016), (1.445, .0022), (1.495, .0016), (1.9515, .0022)):
        op *= 1 - np.exp(-((r - c) / w) ** 4)
    for c, w, a in ((1.4408, .0016, .5), (1.452, .001, .3), (1.29, .0008, .3)):
        op += a * np.exp(-((r - c) / w) ** 2)
    op = np.clip(op, 0, 1)
    tone = np.clip(.62 + .10 * fine + np.interp(r, [1.11, 1.24, 1.52, 1.6, 1.9, 1.96, 2.03, 2.27], [-.34, -.30, -.16, .04, .14, -.12, .02, -.02]), 0, 1.2)
    col = ramp(tone, [(0, (66, 60, 56)), (.35, (130, 118, 105)), (.65, (194, 179, 156)), (.9, (229, 218, 199)), (1.2, (248, 242, 230))])
    img = np.concatenate([col, op[:, None] * 255], 1)
    Image.fromarray(np.repeat(to8(img)[None], 8, 0), "RGBA").save(path("saturn_rings.png"), optimize=True)


# ---------------------------------------------------------------- clouds

def clouds(world, W):
    g = Grid(W // 2); q = Grid(min(1024, W // 2))
    rng = np.random.default_rng(dict(earth=21, venus=22, mars=23, luna=24)[world])
    sd = dict(earth=1300, venus=1400, mars=1500, luna=1600)[world]
    # trade winds westward, westerlies eastward
    zon = {"earth": -16 * np.exp(-(q.lat / 14) ** 2) + 22 * np.exp(-((np.abs(q.lat) - 45) / 13) ** 2),
           "venus": -46 * np.cos(q.lat * D2R) ** .7, "mars": 26 * np.sin(q.lat * D2R * 3), "luna": 14 * np.cos(q.lat * D2R * 3)}[world].astype(F32)
    ps = sum(a * q.fbm(f, 2, seed=sd + f, warp=(q.X, q.Y * (1.0 if world == "earth" else 1.8), q.Z)) for f, a in ((3, 150), (7, 80), (16, 24)))
    ps = ps * {"earth": 1.0, "venus": .55, "mars": .8, "luna": .7}[world]
    cyc = []
    if world == "earth":
        for _ in range(26):
            s = 1 if rng.random() < .5 else -1
            c = (s * rng.uniform(36, 62), rng.uniform(-180, 180), rng.uniform(5.5, 11), s * rng.uniform(.7, 1.1))
            if all(math.hypot(c[0] - d[0], ((c[1] - d[1] + 180) % 360 - 180) * .6) > 15 for d in cyc):
                cyc.append(c)
        for a, o in ((17, 132), (15, -46), (-16, 74), (22, -112)):        # tropical storms
            cyc.append((a, o, 3.2, (1 if a > 0 else -1) * 1.9))
    if world == "mars":
        cyc = [(52, -70, 9, .8), (-55, 30, 9, -.8), (60, 90, 8, .8), (-60, 150, 9, -.8)]
    if world == "venus":
        cyc = [(66, 60, 10, .6), (-66, -60, 11, -.6)]
    for a, o, r, k in cyc:
        ps = ps - k * 34 * r * np.exp(-(q.dist(a, o) / r) ** 2)
    u, v = flow(q, ps, zon)
    k1, k2 = {"earth": (62, 26), "venus": (110, 60), "mars": (80, 40), "luna": (80, 40)}[world]
    L1, O1 = _trace(g.LAT.copy(), g.LON.copy(), u[None], v[None], F32(.006), k1)
    L2, O2 = _trace(g.LAT.copy(), g.LON.copy(), u[None], v[None], F32(.004), k2)
    if world == "venus":                          # the winds draw everything out into chevrons
        O1 = O1 + 62 * (np.abs(L1) / 60) ** 1.3; O2 = O2 + 55 * (np.abs(L2) / 60) ** 1.3
    A, B = unit(L1, O1), unit(L2, O2)

    def n(p, fr, octs, s, gain=.55, sy=1.0, mode=0):
        return _fbm(p[0], p[1] * F32(sy), p[2], F32(fr), octs, F32(gain), F32(2), s, mode)
    base = n(A, 2.4, 5, sd + 40)
    mid = n(B, 7, 5, sd + 41, .6)
    det = g.fbm(28, 20, .62, seed=sd + 42, warp=g.warp(.02, 14, 4, sd + 43))
    puff = 1 - g.billow(30, 20, .6, seed=sd + 44, warp=B) * 2.0
    al = np.abs(g.LAT)
    if world == "earth":
        cover = .30 * np.exp(-((g.LAT - 6 + 5 * base) / 7) ** 2) - .26 * np.exp(-((al - 23) / 9) ** 2) + .22 * np.exp(-((al - 52) / 14) ** 2) + .05
        front = 1 - np.abs(n(A, 2.0, 5, sd + 45)) * 4.2
        x = cover + .62 * base + .42 * mid + .20 * det + .20 * np.clip(front, 0, 1) * smooth(24, 40, al)
        x = x - .06
        sheet = smooth(.02, .95, x) ** 1.15                                       # thick decks fade out softly
        cell = np.clip(.5 + .9 * n(B, 34, 20, sd + 48, .62) + .5 * det, 0, 1)     # broken cumulus texture
        warm = 1 - smooth(26, 44, al)
        conv = smooth(.34, 1.15, cell + .75 * x) * smooth(-.12, .42, x)
        c = lerp(sheet * (.62 + .62 * cell), np.maximum(sheet * (.35 + .75 * cell), conv * (.45 + .6 * np.clip(.5 + n(B, 60, 20, sd + 50, .6), 0, 1))), warm)
        cirrus = smooth(.0, .9, n(A, 5, 6, sd + 46, .62, 1.0)) * .42 * smooth(-.35, .25, x)
        c = 1 - (1 - np.clip(c, 0, 1)) * (1 - cirrus)
        mack = smooth(.0, .7, cell - .15) * .30 * np.exp(-((al - 24) / 9) ** 2) * smooth(-.35, .0, x)
        c = np.maximum(c, mack)
        for a, o, r, k in cyc:
            d = g.dist(a, o)
            if r < 4:
                ang = np.arctan2(g.LAT - a, ((g.LON - o + 180) % 360 - 180) * math.cos(a * D2R))
                arm = .5 + .5 * np.cos(2 * ang + (1 if k > 0 else -1) * 3.0 * np.log(np.maximum(d, .2)) * 2.0 + 1.5 * mid)
                t = np.exp(-(d / 2.3) ** 2) + .85 * arm * np.exp(-(d / 5.2) ** 2)
                c = np.maximum(c * smooth(3, 9, d), np.clip(t * (.8 + .5 * det), 0, 1)) * smooth(.18, .42, d)
            else:
                c = np.maximum(c * (1 - .55 * np.exp(-((d / r - .55) / .22) ** 2) * smooth(-.1, .3, -base)), 0)
        c = np.clip(c, 0, 1)
    elif world == "venus":
        cover = .10 + .16 * np.sin(al * D2R * 3.2)
        st = n(A, 2.2, 6, sd + 47, .56, 3.2)
        thin = n(B, 5, 6, sd + 48, .60, 3.4)
        x = cover + .62 * st + .20 * n(A, 8, 5, sd + 49, .6, 2.4) + .10 * det
        c = smooth(.0, .95, x) ** 1.15 * (.86 + .25 * det)
        c = 1 - (1 - np.clip(c, 0, 1)) * (1 - .30 * smooth(-.15, .85, thin + .4 * st))
        c = np.clip(c, 0, 1) * .95
    elif world == "mars":
        cover = -.20 + .22 * np.exp(-((al - 58) / 12) ** 2) + .16 * np.exp(-(g.dist(18, -128) / 11) ** 2) + .14 * np.exp(-(g.dist(-1, -112) / 12) ** 2) + .10 * smooth(130, 170, np.abs(g.LON))
        x = cover + .60 * base + .45 * mid + .18 * det
        c = np.clip(smooth(-.02, .80, x) * (.85 + .5 * det), 0, 1) * .9
        c = 1 - (1 - c) * (1 - .34 * smooth(-.05, .95, n(A, 5, 7, sd + 46, .62, 2.2)))
    else:
        x = -.16 + .55 * base + .45 * mid + .15 * det + .1 * np.exp(-(g.dist(12, 30) / 30) ** 2)
        c = np.clip(smooth(-.06, .75, x) * (.85 + .5 * det), 0, 1) * .55
        c = 1 - (1 - c) * (1 - .28 * smooth(-.05, .95, n(A, 5, 7, sd + 46, .62, 2.4)))
    img = np.repeat(np.clip(c, 0, 1)[..., None] * 255, 3, 2)
    save_webp(f"{world}_clouds.webp", img, 92)


# ---------------------------------------------------------------- stars

def stars(W):
    """The Milky Way as clouds of light. The single stars are drawn by the shaders, sharp at every size.
    It is baked much brighter than it is shown, because 8 bits are few for a sky that is almost black."""
    W = W // 2; g = Grid(W)
    pole = vec(38, -62); core = np.cross(pole, vec(10, 20)); core /= np.linalg.norm(core); third = np.cross(pole, core)      # the band runs on a tilted great circle
    w = g.warp(.045, 3, 6, 1701, .55)
    b = np.arcsin(np.clip(w[0] * pole[0] + w[1] * pole[1] + w[2] * pole[2], -1, 1)) / D2R
    cx = g.X * core[0] + g.Y * core[1] + g.Z * core[2]; sx = g.X * third[0] + g.Y * third[1] + g.Z * third[2]
    lon = np.arctan2(sx, cx); toward = np.exp(-(lon / .62) ** 2)
    n1 = g.fbm(3, 8, .55, seed=1710, warp=w); n2 = g.fbm(9, 20, .62, seed=1711, warp=w); n3 = g.fbm(26, 20, .62, seed=1712)
    wide = 5.5 + 9.0 * toward
    disc = np.exp(-(np.abs(b) / wide) ** 1.35) * (.62 + .22 * np.cos(lon) ** 2 + .60 * toward); bulge = np.exp(-(np.hypot(lon / D2R, b * 1.5) / 15) ** 1.5)
    clumps = np.clip(1 + .40 * n1 + .42 * n2 + .40 * n3, .3, 1.9)
    light = disc * clumps + .70 * bulge * (1 + .25 * n2 + .25 * n3)
    # lanes of dust along the middle, torn into threads that hang out of it
    q = g.warp(.07, 5, 7, 1713, .6); lane = g.ridged(6.5, 20, .62, seed=1714, warp=q)
    mid = np.exp(-((b + .8 + 3.2 * n1 + 1.6 * n2) / (1.3 + 1.7 * toward)) ** 2)
    dust = np.clip(smooth(.30, .78, lane + .20 * n2) * np.exp(-(b / (wide * .8)) ** 2) * .75 + smooth(.12, .8, mid * (1 + 1.6 * n2 + 1.0 * n3)) * .9, 0, 1)
    warm = np.clip(toward * 1.05 + .5 * dust, 0, 1)[..., None]
    tone = lerp(np.array((.74, .84, 1.06), F32), np.array((1.10, .96, .82), F32), warm)
    img = (light * (1 - .90 * dust))[..., None] * tone * 116
    img = img + (light * dust * 15)[..., None] * np.array((1.12, .84, .64), F32)                       # the dust itself is brown
    rose = g.blur(np.clip(g.fbm(11, 20, .6, seed=1717, warp=w) - .30, 0, 1) * np.exp(-(b / 5) ** 2), .35)              # clouds of glowing hydrogen
    img = img + (rose * 40)[..., None] * np.array((1.0, .42, .52), F32)
    blue = np.clip(g.fbm(2.0, 20, .58, seed=1715, warp=g.warp(.2, 2, 6, 1716)) - .12, 0, 1) ** 1.3       # very faint light far from the band
    img = img + (blue * 17)[..., None] * np.array((.42, .66, 1.0), F32) + np.array((7, 9, 14), F32)
    for a, o, r, k in ((-62, 20, 5.2, 1.0), (-52, 52, 3.0, .62)):                                       # two small galaxies beside ours
        d = g.dist(a, o, w); img = img + (np.exp(-(d / r) ** 1.4) * np.clip(1 + .7 * n3 + .4 * n2, 0, 2) * 40 * k)[..., None] * np.array((.86, .92, 1.08), F32)
    x = np.maximum(img, 0); x = np.where(x < 170, x, 170 + 85 * (1 - np.exp(-(x - 170) / 85)))
    save_webp("stars.webp", x, 93)


# ---------------------------------------------------------------- city lights

@njit(cache=True, nogil=True, fastmath=True)
def _clusters(out, X, Y, Z, latv, P, seed):
    """P rows: x y z radius(rad) brightness. Each town is a ragged cluster of points."""
    H, W = out.shape
    for k in range(P.shape[0]):
        cx, cy, cz, R, br = P[k]
        lat = math.asin(min(1.0, max(-1.0, cy))); lon = math.atan2(cx, cz)
        reach = R * 2.2
        j0 = max(0, int((math.pi / 2 - lat - reach) / math.pi * H)); j1 = min(H - 1, int((math.pi / 2 - lat + reach) / math.pi * H) + 1)
        span = min(W // 2 - 1, int(reach / max(math.cos(lat), .05) / (2 * math.pi) * W) + 2)
        ic = int((lon + math.pi) / (2 * math.pi) * W)
        for j in range(j0, j1 + 1):
            for ii in range(ic - span, ic + span + 1):
                i = ii % W
                x = X[j, i]; y = Y[j, i]; z = Z[j, i]
                d = math.sqrt((x - cx) ** 2 + (y - cy) ** 2 + (z - cz) ** 2) / R
                if d > 2.2:
                    continue
                n = noise3(x * 1.3 / R + k, y * 1.3 / R, z * 1.3 / R, seed) + .6 * noise3(x * 3 / R, y * 3 / R + k, z * 3 / R, seed + 1)
                q = d * (1 + .7 * n)
                if q < 0:
                    q = 0.0
                sp = (_hash(i, j, 5, seed) & 1023) / 1023.0
                v = br * (math.exp(-q * q * 6) * (.75 + .35 * sp) + .75 * math.exp(-q * 1.9) * max(0.0, sp - .35) * max(0.0, 1 - d / 2.2))
                out[j, i] = max(out[j, i], v) + min(out[j, i], v) * .5


def splat(out, lat, lon, v):
    H, W = out.shape
    y = np.clip((90 - lat) / 180 * H - .5, 0, H - 1.001); x = ((lon + 180) / 360 * W - .5) % W
    j, i = y.astype(int), x.astype(int); fy, fx = y - j, x - i
    for dj, di, w in ((0, 0, (1 - fy) * (1 - fx)), (0, 1, (1 - fy) * fx), (1, 0, fy * (1 - fx)), (1, 1, fy * fx)):
        np.maximum.at(out, (j + dj, (i + di) % W), v * np.sqrt(w))


def city_lights(g, density, land, n, seed, big=(), size=(0.12, 1.5), roads=0.35, spread=1.3, reach=14):
    """Towns drawn from a density map, joined by roads. big: (lat, lon, radius, brightness)."""
    rng = np.random.default_rng(seed)
    p = (density * land * g.cos[:, None]).astype(np.float64)
    c = np.cumsum(p.ravel())
    pick = np.searchsorted(c, rng.random(n) * c[-1])
    j, i = np.divmod(np.minimum(pick, p.size - 1), g.W)
    la = g.lat[j] + (rng.random(n) - .5) * 180 / g.H; lo = g.lon[i] + (rng.random(n) - .5) * 360 / g.W
    dn = density[j, i] / max(density.max(), 1e-6)
    r = size[0] * (1 - rng.random(n) * .995) ** (-1 / spread)
    r = np.minimum(r, size[1]) * (.6 + .6 * dn)
    b = np.clip(.30 + .55 * dn + .25 * (r / size[1]), 0, 1)
    if len(big):
        B = np.array(big, float)
        la, lo, r, b = (np.concatenate([q, w]) for q, w in zip((B[:, 0], B[:, 1], B[:, 2], B[:, 3]), (la, lo, r, b)))
    v = vec(la, lo).T
    out = np.zeros((g.H, g.W), F32)
    line = np.zeros_like(out)
    # roads: every town to its nearest larger towns
    o = np.argsort(-r); v, r, b, la, lo = v[o], r[o], b[o], la[o], lo[o]
    m = min(len(r), 900)
    t = cKDTree(v[:m])
    _, nb = t.query(v[:m], k=min(9, m))
    seen = set()
    for a in range(m):
        got = 0
        for e in nb[a][1:]:
            if e >= m or got >= (3 if a < 120 else 2) or (min(a, e), max(a, e)) in seen:
                continue
            seen.add((min(a, e), max(a, e)))
            L = math.acos(max(-1, min(1, float(v[a] @ v[e])))) / D2R
            if L > reach or L < .3:
                continue
            u = np.linspace(0, 1, int(L / 180 * g.H * 2.5) + 2)[:, None]
            q = v[a] * (1 - u) + v[e] * u
            wob = .05 * min(L, 6) * D2R * 2.2 * np.sin(math.pi * u)
            ph = rng.random(6) * 9
            s = u * L
            q = q + wob * np.concatenate([np.sin(s * 1.3 + ph[0]) + .5 * np.sin(s * 3.1 + ph[3]), np.sin(s * 1.1 + ph[1]) + .5 * np.sin(s * 2.7 + ph[4]), np.sin(s * 1.2 + ph[2]) + .5 * np.sin(s * 2.9 + ph[5])], 1)
            q /= np.linalg.norm(q, axis=1)[:, None]
            qa, qo = np.arcsin(q[:, 1]) / D2R, np.arctan2(q[:, 0], q[:, 2]) / D2R
            jj = np.clip(((90 - qa) / 180 * g.H).astype(int), 0, g.H - 1); ii = ((qo + 180) / 360 * g.W).astype(int) % g.W
            if (~land[jj, ii]).mean() > .12:
                continue
            got += 1
            w = roads * (b[a] + b[e]) * .5 * (1 if a < 120 else .7)
            splat(line, qa, qo, (w * (.55 + .6 * rng.random(len(qa)))).astype(F32))
    _clusters(out, g.X, g.Y, g.Z, g.lat.astype(np.float64), np.column_stack([v, r * D2R, b]), seed)
    out = np.maximum(out, line) + .4 * np.minimum(out, line)
    # a breath of glow round the bright places
    out = out + .30 * g.blur(out, .35) + .22 * g.blur(out, 1.1)
    return np.clip(out, 0, 1) * np.where(land, 1, .25), line


def lights_for(world, r, n, seed, big_r=1.6, coast=1.0, river=.6, seat=14, base=.05, lat_lim=66, extra=None, power=1.4, **kw):
    """Density: round the seats of power, along coasts and rivers, on low ground."""
    g = r["g"]
    q = Grid(g.W // 2)
    h = shrink(r["sea"], q.W) if r["sea"] is not None else shrink(r["h01"], q.W) + .02
    land = h > 0
    near = np.zeros_like(h)
    big = []
    rng = np.random.default_rng(seed + 9)
    for p in seeds_of(world):
        near = np.maximum(near, np.exp(-(q.dist(p["Lat"], p["Lon"]) / seat) ** 1.4))
        big.append((p["Lat"], p["Lon"], big_r, 1.0))
        for _ in range(5):
            a, s = rng.random() * 6.28, rng.uniform(1.2, 4.2) * big_r
            big.append((p["Lat"] + s * math.sin(a), p["Lon"] + s * math.cos(a) / math.cos(p["Lat"] * D2R), big_r * rng.uniform(.3, .6), rng.uniform(.7, 1)))
    d = base + 1.0 * near
    if (~land).any():
        d = d + coast * q.blur((~land).astype(F32), .7) * 1.4 * (.3 + near)
    d = d + river * np.clip(q.blur(shrink(r["river"], q.W), .5) * 3, 0, 1) * (.35 + near)
    d *= np.exp(-np.maximum(h - .15, 0) * 4) * (1 - smooth(lat_lim - 12, lat_lim, np.abs(q.LAT)))
    d *= smooth(-.35, .4, q.fbm(5, 5, .6, seed=seed + 4))
    if extra is not None:
        d = d * extra(q)
    li, road = city_lights(q, np.maximum(d, 0) ** power, land, n, seed, [b for b in big if land[min(q.H - 1, int((90 - b[0]) / 180 * q.H)), int((b[1] + 180) / 360 * q.W) % q.W]], **kw)
    return li, road


# ---------------------------------------------------------------- Luna

def city_grid(g, lat, lon, radius, seed, cell=2.5, wob=0.35):
    """Street plan around a city: (density 0..1, street lines 0..1, block tone 0..1, tall 0..1).

    Works on a tangent plane; districts are Voronoi cells that each have their own
    street direction, cut by ring roads and avenues that run out from the centre."""
    d = g.dist(lat, lon)
    f = vec(lat, lon)
    e = np.array([math.cos(lon * D2R), 0, -math.sin(lon * D2R)])
    n = np.cross(f, e)
    x = (g.X * e[0] + g.Y * e[1] + g.Z * e[2]) / D2R
    y = (g.X * n[0] + g.Y * n[1] + g.Z * n[2]) / D2R
    x = np.where(d < 80, x, 999).astype(F32); y = np.where(d < 80, y, 999).astype(F32)
    sprawl = g.fbm(5, 20, 0.6, seed=seed) * wob * 2 + g.fbm(18, 20, 0.62, seed=seed + 1) * wob
    q = d / radius + sprawl
    dens = 1 - smooth(0.35, 1.0, q)
    street, tone, tall = _streets(x, y, F32(360 / g.W), F32(cell * max(1, g.W / 2048)), F32(radius), seed)
    m = d < radius * 1.8
    return dens * m, street * m, tone * m, tall * m


@njit(parallel=True, **_FM)
def _streets(X, Y, px, cell, radius, seed):
    H, W = X.shape
    S = np.zeros((H, W), np.float32); T = np.zeros((H, W), np.float32); U = np.zeros((H, W), np.float32)
    D = radius * 0.17                    # district size
    for j in prange(H):
        for i in range(W):
            x = X[j, i]; y = Y[j, i]
            if x * x + y * y > (radius * 1.8) ** 2:
                continue
            # district = nearest jittered lattice point
            gx = math.floor(x / D); gy = math.floor(y / D)
            b1 = 9e9; b2 = 9e9; hid = 0
            for a in range(-1, 2):
                for b in range(-1, 2):
                    h = _hash(int(gx) + a, int(gy) + b, 7, seed)
                    cx = (gx + a + 0.15 + 0.7 * ((h & 1023) / 1023.0)) * D
                    cy = (gy + b + 0.15 + 0.7 * (((h >> 10) & 1023) / 1023.0)) * D
                    q = math.sqrt((x - cx) ** 2 + (y - cy) ** 2)
                    if q < b1:
                        b2 = b1; b1 = q; hid = h
                    elif q < b2:
                        b2 = q
            ang = ((hid >> 5) & 255) / 255.0 * 1.5708
            ca = math.cos(ang); sa = math.sin(ang)
            u = x * ca + y * sa; v = -x * sa + y * ca
            best = 0.0
            for lev in range(2):         # blocks inside larger blocks
                c = cell * px * (4.0 if lev == 0 else 1.0)
                c2 = c * (1.0 + 0.6 * (((hid >> 13) & 255) / 255.0))
                fu = u / c - math.floor(u / c); fv = v / c2 - math.floor(v / c2)
                du = min(fu, 1 - fu) * c; dv = min(fv, 1 - fv) * c2
                w = px * (1.25 if lev == 0 else 0.80)
                l = max(0.0, 1 - min(du, dv) / w)
                best = max(best, l * (1.0 if lev == 0 else 0.55))
                if lev == 1:
                    h = _hash(int(math.floor(u / c)), int(math.floor(v / c2)), int(hid & 65535), seed + 3)
                    T[j, i] = (h & 1023) / 1023.0
                    U[j, i] = max(0.0, ((h >> 10) & 1023) / 1023.0 - 0.72) / 0.28
            best = max(best, 1.0 * max(0.0, 1 - (b2 - b1) / (2.2 * px)))      # avenues between districts
            r = math.sqrt(x * x + y * y)
            k = r / (radius * 0.26)
            fr = abs(k - math.floor(k + 0.5)) * radius * 0.26
            if k > 0.5:
                best = max(best, 1.0 * max(0.0, 1 - fr / (1.5 * px)))         # ring roads
            S[j, i] = min(1.0, best)
    return S, T, U


def city_net(g, land, n, seed):
    """Hubs spread evenly over the land and the wide roads between neighbors: (glow round the hubs 0..1, roads 0..1)."""
    rng = np.random.default_rng(seed)
    v = rng.normal(size=(40000, 3)); v /= np.linalg.norm(v, axis=1)[:, None]
    la, lo = np.arcsin(v[:, 1]) / D2R, np.arctan2(v[:, 0], v[:, 2]) / D2R
    dry = g.blur(land.astype(F32), .8)
    ok = (dry[((90 - la) / 180 * g.H).astype(int).clip(0, g.H - 1), ((lo + 180) / 360 * g.W).astype(int) % g.W] > .75) & (np.abs(la) < 74)
    pts = [vec(p["Lat"], p["Lon"]) for p in seeds_of("luna")]
    for p in v[ok]:
        if len(pts) >= n:
            break
        if min(np.sum((q - p) ** 2) for q in pts) > .0072 * rng.uniform(.5, 1.7):
            pts.append(p)
    P = np.array(pts); size = rng.uniform(.45, 1.0, len(P)); size[:len(seeds_of("luna"))] = 1.25
    q = np.stack(g.warp(.012, 14, 5, seed + 1), -1).reshape(-1, 3)
    d, k = cKDTree(P).query(q, k=1, workers=4)
    hub = np.exp(-(d / D2R / (2.9 * size[k])) ** 1.5).reshape(g.H, g.W).astype(F32)
    line = np.zeros((g.H, g.W), F32); _, nb = cKDTree(P).query(P, k=8); seen = set()
    for a in range(len(P)):
        for e in nb[a][1:7 if a < 12 else 5 if size[a] > .8 else 4]:
            if (min(a, e), max(a, e)) in seen:
                continue
            seen.add((min(a, e), max(a, e))); L = math.acos(max(-1, min(1, float(P[a] @ P[e])))) / D2R
            if L > 16:
                continue
            u = np.linspace(0, 1, int(L / 180 * g.H * 3) + 2)[:, None]; c = P[a] * (1 - u) + P[e] * u
            side = np.cross(P[a], P[e]); c = c + side * np.sin(math.pi * u) * rng.uniform(-.14, .14); c /= np.linalg.norm(c, axis=1)[:, None]
            for off in ((0,) if g.W < 2048 else (-.5, .5)):
                z = c + side / max(np.linalg.norm(side), 1e-6) * off * 180 / g.H * D2R; splat(line, np.arcsin(np.clip(z[:, 1], -1, 1)) / D2R, np.arctan2(z[:, 0], z[:, 2]) / D2R, np.full(len(z), .55 + .45 * min(size[a], size[e]), F32))
    return hub, line


def street_net(g, seed):
    """Streets for a whole world: (street lines, tone of the blocks, tall blocks). Every district is a cell with a direction of its own."""
    rng = np.random.default_rng(seed); n = 2600
    i = np.arange(n) + .5; y = 1 - 2 * i / n; a = i * 2.399963; r = np.sqrt(1 - y * y); P = np.stack([r * np.sin(a), y, r * np.cos(a)], -1)
    P += rng.normal(size=P.shape) * .018; P /= np.linalg.norm(P, axis=1)[:, None]
    ax = rng.normal(size=P.shape); ax -= P * np.sum(ax * P, 1)[:, None]; ax /= np.linalg.norm(ax, axis=1)[:, None]; ay = np.cross(P, ax)
    out = [np.empty((g.H, g.W), F32) for _ in range(3)]; t = cKDTree(P); px = 360 / g.W; row = max(1, g.H // 16)
    for j in range(0, g.H, row):
        q = np.stack([g.X[j:j + row], g.Y[j:j + row], g.Z[j:j + row]], -1).reshape(-1, 3); d, k = t.query(q, k=2, workers=4); k0 = k[:, 0]
        u = np.sum(q * ax[k0], 1) / D2R; v = np.sum(q * ay[k0], 1) / D2R; s = np.maximum(0, 1 - (d[:, 1] - d[:, 0]) / D2R / (1.6 * px))
        cell = .34 + .20 * (k0 * .618 % 1); fine = max(cell.mean() / 3, 2.6 * px)
        for c, w, amp in ((cell, 1.0 * px, .9), (np.full_like(cell, fine), .8 * px, .5)):
            fu, fv = np.abs(u / c - np.rint(u / c)) * c, np.abs(v / (c * 1.4) - np.rint(v / (c * 1.4))) * c * 1.4
            s = np.maximum(s, amp * np.clip(1 - np.minimum(fu, fv) / w, 0, 1))
        b = np.sin(np.floor(u / fine) * 12.9898 + np.floor(v / fine / 1.4) * 78.233 + k0 * 3.7) * 43758.5453; b = b - np.floor(b)
        for o, val in zip(out, (s, b, np.maximum(0, (b * 7.3 % 1) - .72) / .28)):
            o[j:j + row] = val.reshape(-1, g.W)
    return out


# The hearts of the city: latitude, longitude, radius in degrees.
CORES = ((-16, 38, 15), (8, -8, 13), (22, 74, 9), (40, 14, 8), (10, 160, 11), (-36, 10, 7), (-34, 62, 7), (46, -45, 6), (-12, -40, 8), (0, 112, 8), (-20, -128, 8), (24, 128, 6), (-40, 138, 6), (22, -100, 8), (-46, -70, 7), (50, 60, 6), (50, -120, 6), (-8, -78, 6))
SEAS = ((26, 18, 12.0, 1), (10, 29, 11.0, 1), (4, 37, 8, 1), (16.5, 57, 12.0, 1), (34, -18, 14.0, 1), (24, -30, 8, .8), (-4, 53, 8.0, 1), (-13, 57, 5, .8), (27, 147, 8.0, 1), (22, 139, 5, .7), (-20, 129, 5, 1), (-20, -93, 6.0, 1),
        (57, 14, 5.0, .9), (58, -4, 5, .9), (57, -20, 5, .9), (55, -36, 5, .8), (-24, -39, 7, 1), (-20, -46, 5, .7), (-37, 160, 9.0, 1), (-46, 174, 8, 1), (-42, -176, 7, .8), (13, -56, 9.0, 1), (28, -58, 8.0, .9), (40, -62, 6, .8), (3, 86, 5, 1), (-3, 90, 4, .7),
        (-46, 90, 7, 1), (45, 118, 6, 1), (-4, -160, 7.0, 1), (4, -153, 5, .8), (32, -140, 9, 1), (38, -128, 6, .8), (-62, -60, 6, .8))


def luna_macro(g):
    w = g.warp(0.10, 2.4, 7, 601, 0.55)
    n1 = g.fbm(1.8, 20, 0.52, seed=602, warp=w)
    n2 = g.fbm(6, 20, 0.55, seed=603)
    rough = g.ridged(5, 20, 0.5, seed=604, warp=w)
    h = 0.34 + 0.18 * n1 + 0.08 * n2 + 0.10 * (rough - .3)
    # seas are pools that run into each other, with ragged shores and drowned craters
    pool = np.zeros_like(h)
    ws = g.warp(0.06, 4, 6, 606, 0.6)
    for a, o, r, wt in SEAS:
        d = g.dist(a, o, ws)
        pool += wt * np.exp(-(d / r) ** 2 * 1.1)
        h += 0.10 * np.exp(-((d / r - 1.3) / 0.12) ** 2) * (0.2 + rough) * (r > 6)
    pool += 0.40 * g.fbm(3.2, 20, 0.6, seed=605) + 0.16 * g.fbm(10, 20, 0.62, seed=607)
    for p in seeds_of("luna"):
        pool -= 0.7 * np.exp(-(g.dist(p["Lat"], p["Lon"]) / 7) ** 2)
    mare = smooth(0.38, 0.62, pool)
    # wide dark plains that stayed dry
    dark = smooth(-0.02, 0.35, n1 * .5 + n2 * .35 + 0.62 * np.exp(-(g.dist(14, -48, w) / 26) ** 2) + 0.35 * np.exp(-(g.dist(-16, -18, w) / 14) ** 2) + 0.45 * np.exp(-(g.dist(-52, 176, w) / 22) ** 2) + .55 * smooth(.02, .4, pool) - .16)
    h -= 0.10 * dark
    h = lerp(h, -0.20 - 0.10 * smooth(.2, 1, mare) + 0.05 * n2 + 0.05 * (rough - .3), mare)
    rng = np.random.default_rng(60)
    px = 360 / g.W
    big = crater_list(rng, 420, 1.6, 9.0, 1.7, 0.10, None, (0.1, 0.8))
    h = h.astype(F32)
    s = h > 0.02
    h2, fresh, floor = stamp(g, h.copy(), big, 61)
    h = np.where(s, h2, lerp(h, h2, .75))
    for p in seeds_of("luna"):
        d = g.dist(p["Lat"], p["Lon"], w)
        h = lerp(h, np.maximum(h, 0.14 + 0.05 * n2), 1 - smooth(5, 11, d))
    K = 0.002 + 0.022 * (1 - smooth(0.0, 0.35, h))
    return h.astype(F32), K.astype(F32), F32(0), dict(dark=dark, mare=mare, fresh=fresh, floor=floor)


def luna(W):
    g, h, A, x = grow(luna_macro, (14, 6, 3), W)
    f = g.fbm
    rng = np.random.default_rng(62)
    px = 360 / W
    sm = sampler(g, np.where(h > 0.03, 1 - 0.75 * x["dark"], 0))
    C = crater_list(rng, 60000, 0.16, 2.2, 1.95, 0.10, lambda v, r: sm(v), (0.0, 0.75))
    C = C[C[:, 3] / D2R > px * 1.5]
    h, fr2, fl2 = stamp(g, h, C, 63)
    named = [(-43, -11, 1.9, .0), (10, -20, 1.8, .05), (8, -38, 1.1, .0), (24, -47.5, 1.0, .0), (16, -11.5, 1.3, .1), (-9, -61, 1.3, .1), (32, 100, 1.4, .0), (-7, 118, 1.6, .0), (-30, 88, 1.2, .05),
             (5, -129, 1.7, .0), (-28, 178, 1.5, .05), (52, 145, 1.6, .0), (-42, -90, 1.5, .1), (-58, -14, 3.6, .3), (-32, -3, 2.8, .4), (3, 139, 2.0, .1), (-55, 60, 1.6, 0), (62, 80, 1.4, 0)]
    h, fr3, fl3 = stamp(g, h, crater_list(rng, 0, 1, 2, depth=.11, fixed=named), 64)
    fresh = np.maximum(np.maximum(x["fresh"] * .7, fr2), fr3); floor = np.maximum(x["floor"], fl2)
    ry = rays(g, [(a, o, r, 26 if r > 1.6 else 17, .95) for a, o, r, ag in named if ag < .2], 640)
    land = h > 0
    slope = np.hypot((np.roll(h, -1, 1) - np.roll(h, 1, 1)) / np.maximum(g.cos, .03)[:, None], np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px)
    n1 = f(2.2, 20, .58, seed=610, warp=g.warp(.08, 3, 6, 611)); n2 = f(8, 20, .62, seed=612, warp=g.warp(.02, 9, 5, 613)); fine = f(45, 20, .68, seed=614)
    cav = np.clip(cavity(g, h, 0.4) * 22, -1, 1) + 0.6 * np.clip(cavity(g, h, 0.12) * 50, -1, 1)
    t = 0.56 + 0.34 * n1 + 0.22 * n2 + 0.12 * fine + 0.16 * smooth(.55, 1, fresh) - 0.04 * floor
    img = ramp(t, [(0, (88, 87, 89)), (.35, (128, 126, 125)), (.6, (160, 158, 155)), (.85, (190, 188, 185)), (1.1, (220, 219, 217))])
    dk = np.clip(x["dark"] * (0.85 + .5 * n2) * (1 - .55 * fresh), 0, 1)
    img = mix(img, ramp(.5 + n2 + .4 * fine, [(0, (50, 50, 56)), (1, (90, 88, 91))]), dk * .92)
    # terraformed rims: muted sage green, then darker woods at the shore
    shore = g.blur((~land).astype(F32), 2.2); shw = g.blur((~land).astype(F32), 6)
    low = 1 - smooth(.10, .42, h)
    wet = 1.5 * shore + 1.1 * shw - .16 + .34 * n2 + .12 * fine
    wet = wet * (0.35 + low) * (1 - smooth(58, 74, np.abs(g.LAT) + 5 * n2))
    img = mix(img, ramp(wet, [(.1, (122, 130, 98)), (.4, (78, 104, 64)), (.8, (44, 76, 48))]), np.clip(smooth(.10, .55, wet) * land * .95, 0, .9))
    img = mix(img, (224, 225, 226), ry * land * .78)
    img *= (1 + .10 * cav + .10 * fine)[..., None]
    # water
    depth = np.minimum(h, 0)
    sea = water_colour(depth + .015 * n2 * smooth(0, -.05, depth), (52, 80, 88), (17, 46, 66), (7, 22, 42), 5.5)
    sea *= (1 + .10 * n2 + .05 * fine)[..., None]
    img = np.where(land[..., None], img, sea)
    # One city covers the moon. Hubs lie on a net of wide roads, streets fill the ground between them, and only parks, seas and the largest craters stay free.
    hub, way = city_net(g, land, 460, 6400)
    big = np.zeros_like(h)
    for a, o, r in CORES:
        big = np.maximum(big, np.exp(-(g.dist(a, o, g.warp(.03, 6, 5, 6401)) / r) ** 2))
    core = np.zeros_like(h)
    for p in seeds_of("luna"):
        core = np.maximum(core, np.exp(-(g.dist(p["Lat"], p["Lon"]) / 4.5) ** 2))
    region = f(3.2, 20, .6, seed=6402, warp=g.warp(.06, 4, 5, 6403))
    dens = 1.05 * hub + .75 * big + .50 * g.blur(way, .8) * 3 + .55 * region + .22 * f(16, 20, .62, seed=6404) - .55 * floor * (1 - big) - .50 * smooth(.25, .6, slope) - .55 * smooth(68, 82, np.abs(g.LAT)) + .27
    urban = smooth(.18, .52, dens) * land
    st, tone, tall = street_net(g, 6405)
    tall = tall * smooth(.35, .9, hub + big + core)
    steel = ramp(tone * .70 + .30 * region + .30 * tall, [(0, (50, 52, 60)), (.35, (74, 76, 84)), (.7, (106, 104, 104)), (1.1, (170, 158, 138))])
    steel = mix(steel, (206, 168, 104), np.clip(tall * (core + .4 * big), 0, 1) * .85)            # gilded towers
    steel = mix(steel, (36, 38, 46), st * .55)
    park = smooth(.20, .42, f(26, 20, .6, seed=6406) + .10 * hub) * (1 - core)
    steel = mix(steel, ramp(.5 + .8 * fine, [(0, (46, 70, 46)), (1, (84, 104, 70))]), park * .9)
    img = mix(img, steel, urban * .94)
    img = mix(img, (158, 134, 98), np.clip(way * (1.3 if W > 2048 else .7), 0, .7) * np.where(land, 1, .75))                # the great roads cross the seas on bridges
    metal = urban
    glow = urban * (1 - .75 * park) * (.10 + .50 * st + .38 * tone ** 3 + .35 * tall) * (.42 + .55 * hub + .45 * big + .5 * core)
    lights = np.clip(np.maximum(glow, way * (.62 + .30 * hub)), 0, 1)
    lights = np.clip(lights + .22 * g.blur(lights, .30) + .14 * g.blur(lights, 1.0), 0, 1)
    print(f"luna: sea {float((g.cos[:, None] * ~land).mean() / g.cos.mean()):.2f}, city {float((g.cos[:, None] * (urban > .5)).mean() / g.cos.mean()):.2f}")
    # ice at the poles
    pole = smooth(76, 84, np.abs(g.LAT) + 7 * n2)
    img = mix(img, (228, 233, 238), pole * .8 * smooth(-.4, .3, n2 + .5 * cav))
    hn = np.maximum(h, 0) * (1 - .55 * metal) + .010 * metal * lights + .003 * fine * land * (1 - metal)
    return dict(g=g, h=h, img=img, normal=normals(g, hn, 62, ~land), sea=h, h01=np.clip(h / .8, 0, 1), river=np.zeros_like(h), A=A, metal=metal, lights=lights)


# ---------------------------------------------------------------- moons

def moon_out(name, g, img, h, strength):
    save_webp(f"{name}_albedo.webp", img, 91)
    q = Grid(g.W // 2)
    save_webp(f"{name}_normal.webp", normals(q, shrink(h.astype(F32), q.W), strength), 93)


def moon_base(g, seed, relief=.16, ncr=9000, rmin=.35, rmax=14, slope=1.85, depth=.10, age=(0, .85), nbig=260):
    n1 = g.fbm(1.9, 20, .55, seed=seed, warp=g.warp(.10, 2, 6, seed + 1)); n2 = g.fbm(7, 20, .6, seed=seed + 2); fine = g.fbm(40, 20, .68, seed=seed + 3)
    h = (.4 + relief * n1 + relief * .35 * n2).astype(F32)
    rng = np.random.default_rng(seed)
    C = np.concatenate([crater_list(rng, nbig, 2.2, rmax, slope, depth, None, age), crater_list(rng, ncr, rmin, 2.2, slope, depth, None, age)])
    h, fresh, floor = stamp(g, h, C, seed + 5)
    return h, n1, n2, fine, fresh, floor


def cavs(g, h, k=1.0):
    return np.clip(cavity(g, h, .8) * 14 * k, -1, 1) + .6 * np.clip(cavity(g, h, .25) * 34 * k, -1, 1)


def phobos(W):
    g = Grid(W // 2)
    h, n1, n2, fine, fr, fl = moon_base(g, 2000, .30, 7000, .4, 9, 1.8, .13)
    d = g.dist(4, -46, g.warp(.03, 4, 5, 2010)); q = d / 21
    bowl = 1 - np.clip((q - .30) / .70, 0, 1) ** 1.7
    h = lerp(h, h * .35 - 3.6 + .16 * n2, bowl) + 1.1 * np.exp(-(np.maximum(q - 1.02, 0) / .26) ** 1.2) * smooth(.9, 1.02, q) * (.8 + .8 * n2)
    # grooves fanning out from Stickney
    f0 = vec(4, -46); e0 = np.array([math.cos(-46 * D2R), 0, -math.sin(-46 * D2R)]); m0 = np.cross(f0, e0)
    ax = g.X * e0[0] + g.Z * e0[2]; ay = g.X * m0[0] + g.Y * m0[1] + g.Z * m0[2]
    gr = np.sin((ay * 58 + 3.0 * n1 + 5 * ax * ay)) ; gr = smooth(.72, .98, gr) * smooth(1.1, 1.6, q) * (1 - smooth(4.2, 6.2, q)) * smooth(-.35, .2, n2 + .4 * n1)
    h = (h - .07 * gr).astype(F32)
    cv = cavs(g, h, .8)
    img = ramp(.5 + .45 * n1 + .25 * n2 + .14 * fine, [(0, (62, 53, 47)), (.4, (96, 84, 74)), (.7, (128, 113, 99)), (1.1, (166, 150, 134))])
    img = mix(img, (112, 118, 130), .40 * smooth(.0, .4, n1 + .4 * n2) * np.exp(-(g.dist(10, -20) / 34) ** 2))
    img *= (1 + .20 * cv - .14 * gr - .16 * bowl)[..., None]
    img = mix(img, (182, 170, 156), .35 * smooth(.6, 1, fr) * smooth(.0, .5, fine + .3))
    # pale streaks run down the walls of Stickney
    wall = smooth(.42, .7, q) * (1 - smooth(.98, 1.08, q))
    az = np.arctan2(ay, ax)
    st_ = g.fbm(7, 5, .6, seed=2015, warp=(np.cos(az).astype(F32), np.sin(az).astype(F32), (q * .16).astype(F32)))
    img = mix(img, (176, 168, 162), wall * smooth(-.05, .45, st_) * .55); img = mix(img, (58, 50, 46), wall * smooth(.05, .5, -st_) * .45)
    img = mix(img, (150, 140, 130), .5 * np.exp(-((q - 1.04) / .07) ** 2) * smooth(-.3, .4, n2))
    # docks: seams of metal with lit bays, along great circles and round Stickney
    seam = np.zeros_like(h); lamp = np.zeros_like(h)
    for pts in (((-12, -28), (-6, -2), (0, 24), (6, 52), (2, 82)), ((22, -30), (30, 0), (26, 34), (14, 60)), ((-6, -2), (-26, 8), (-44, 20)), ((0, 24), (30, 0)), ((2, 82), (-6, 118), (4, 150), (0, 178)), ((4, -68), (0, -100), (-8, -140), (0, -178))):
        D, _ = polyline(g, pts, g.warp(.010, 6, 3, 2020))
        seam = np.maximum(seam, 1 - smooth(.55, .95, D)); lamp = np.maximum(lamp, (1 - smooth(.10, .26, np.abs(D - .42))))
    arc = smooth(-.15, .25, g.fbm(1.6, 3, .5, seed=2021))                # broken gantries along the rim
    seam = np.maximum(seam, (1 - smooth(.25, .6, np.abs(d - 21.6))) * arc * .8); lamp = np.maximum(lamp, (1 - smooth(.08, .20, np.abs(np.abs(d - 21.6) - .3))) * arc)
    for a, o, r, s in ((4, -46, 9, 1), (0, 24, 6, 2), (2, 82, 5, 3), (26, 34, 4, 4), (-44, 20, 4, 5), (-8, -140, 5, 6)):
        dens, st, tone, tall = city_grid(g, a, o, r, 2030 + s, 3.0)
        m = dens * smooth(-.3, .1, n2 + .4)
        img = mix(img, mix(ramp(tone, [(0, (66, 70, 78)), (.6, (120, 124, 130)), (1, (172, 172, 170))]), (34, 36, 42), st * .55), m * .92)
        lamp = np.maximum(lamp, m * smooth(.86, .95, tone) * .9)
    img = mix(img, ramp(.5 + fine, [(0, (50, 57, 70)), (1, (104, 114, 130))]), seam * .92)
    bays = (np.random.default_rng(5).random(h.shape) > .72)
    img = mix(img, (255, 214, 150), np.clip(lamp * bays, 0, 1) * .85)
    moon_out("phobos", g, img, h * (1 - .4 * seam) + .012 * seam, 46)


def rhea(W):
    """A dead moon: ground of soot and glass, long cold cracks, and a few scars where the bare ice shows."""
    g = Grid(W // 2)
    h, n1, n2, fine, fr, fl = moon_base(g, 2700, .14, 16000, .35, 10, 1.85, .10, (0, .8), 300)
    w = g.warp(.07, 3, 6, 2710, .6)
    crack = smooth(.80, .97, g.ridged(3.4, 3, .5, seed=2711, warp=w)); melt = smooth(.05, .45, g.fbm(2.6, 20, .58, seed=2712, warp=w) + .2 * n2)
    h = (lerp(h, g.blur(h, 1.6), melt * .8) - .05 * crack).astype(F32)
    cv = cavs(g, h, .9)
    img = ramp(.45 + .40 * n1 + .28 * n2 + .14 * fine, [(0, (20, 19, 21)), (.4, (38, 35, 35)), (.7, (58, 53, 50)), (1.1, (86, 78, 72))])
    img = mix(img, ramp(.5 + n2 + .5 * fine, [(0, (14, 15, 19)), (1, (40, 42, 50))]), melt * .85)              # plains of dark glass
    img = mix(img, (92, 48, 32), crack * .55 * smooth(-.2, .3, n1))                                          # rust along the cracks
    img = mix(img, (168, 172, 178), smooth(.72, 1, fr) * smooth(.12, .5, n2 + .3 * n1) * .55)                 # ice under the soot
    img *= (1 + .26 * cv)[..., None]
    moon_out("rhea", g, img, h, 44)


def io(W):
    g = Grid(W // 2); f = g.fbm
    w = g.warp(.12, 2.4, 7, 2101, .55)
    n1 = f(2.0, 20, .56, seed=2102, warp=w); n2 = f(7, 20, .6, seed=2103, warp=g.warp(.03, 7, 5, 2104)); fine = f(40, 20, .66, seed=2105)
    al = np.abs(g.LAT)
    img = ramp(.5 + .55 * n1 + .28 * n2 + .08 * fine, [(0, (150, 108, 44)), (.25, (190, 144, 66)), (.5, (214, 184, 98)), (.72, (230, 212, 146)), (.95, (238, 233, 208))])
    img = mix(img, (166, 104, 58), .72 * smooth(44, 72, al + 14 * n1) * (.7 + n2))
    img = mix(img, (196, 208, 140), .35 * smooth(.1, .45, n2 - n1 * .5) * (al < 60))
    img = mix(img, (244, 240, 226), .75 * smooth(.16, .46, f(3.1, 20, .6, seed=2106, warp=w)))
    h = (.4 + .05 * n1 + .015 * n2).astype(F32)
    rng = np.random.default_rng(2110)
    mt = smooth(.50, .85, g.ridged(3.2, 20, .52, seed=2107, warp=w)) * smooth(.12, .4, f(2.6, 4, .5, seed=2108))
    h += .20 * mt
    img = mix(img, (188, 160, 112), mt * .5)
    v = rng.normal(size=(110, 3)); v[:, 1] *= .8; v /= np.linalg.norm(v, axis=1)[:, None]
    la = np.arcsin(v[:, 1]) / D2R; lo = np.arctan2(v[:, 0], v[:, 2]) / D2R
    warps = {}
    for k in range(110):
        r = float(np.clip(.7 * (1 - rng.random()) ** -.55, .7, 3.4))
        kw = (k % 5, 6 if r > 1.8 else 13)
        if kw not in warps:
            warps[kw] = g.warp(.18 / kw[1], kw[1], 5, 2120 + k % 5, .58)
        d = g.dist(la[k], lo[k], warps[kw]); q = d / r
        kind = rng.random()
        if kind < .30:                                  # plume deposits: broad rings
            R = rng.uniform(4.5, 8.5)
            c = (206, 74, 34) if rng.random() < .55 else (250, 246, 232)
            img = mix(img, c, .68 * np.exp(-((q / R - 1) / .30) ** 2) * (.6 + .8 * smooth(-.4, .4, n2)))
        img = mix(img, (116, 62, 30), .60 * np.exp(-(q / 1.9) ** 2))
        flow_ = smooth(.10, .45, f(3.2 / max(r, 1) + 2.5, 6, .6, seed=2130 + k, warp=warps[kw]) + .55 * (1 - q / 3.6)) * (q < 5)
        img = mix(img, (52, 34, 26) if kind > .55 else (176, 88, 34), .72 * flow_ * (1 - smooth(2.0, 4.8, q)))
        pit = 1 - smooth(.80, 1.02, q)
        img = mix(img, (22, 15, 14), pit * .95)
        img = mix(img, (255, 122, 34), pit * smooth(.12, .38, f(24, 4, .6, seed=2140 + k % 3)) * (.9 if k % 3 == 0 else .15))
        h -= .12 * pit
    img *= (1 + .10 * fine + .16 * cavs(g, h.astype(F32), 1))[..., None]
    moon_out("io", g, img, h, 36)


def europa(W):
    g = Grid(W // 2); f = g.fbm
    n1 = f(1.9, 20, .56, seed=2201, warp=g.warp(.10, 2, 6, 2202)); n2 = f(7, 20, .6, seed=2203); fine = f(40, 20, .66, seed=2204)
    img = ramp(.55 + .5 * n1 + .25 * n2 + .08 * fine, [(0, (158, 178, 196)), (.4, (196, 212, 224)), (.7, (222, 232, 238)), (1, (243, 246, 246))])
    # open water between the plates, and chaos terrain
    sea = smooth(.20, .34, f(1.7, 20, .56, seed=2205, warp=g.warp(.16, 1.8, 7, 2206)) + .10 * n2)
    deep = smooth(.30, .55, f(1.7, 20, .56, seed=2205, warp=g.warp(.16, 1.8, 7, 2206)) + .10 * n2)
    img = mix(img, (194, 158, 124), .55 * smooth(.12, .42, f(2.5, 20, .6, seed=2207, warp=g.warp(.08, 3, 6, 2208)) + .2 * n2) * (1 - sea))
    h = (.4 + .02 * n1 + .012 * n2 + .01 * fine).astype(F32)
    rng = np.random.default_rng(2210)
    line = np.zeros_like(h); core = np.zeros_like(h); rid = np.zeros_like(h)
    for k in range(150):                                # lineae: long arcs of small and great circles
        big = k < 34
        p = rng.normal(size=3); p /= np.linalg.norm(p)
        off = rng.uniform(-.35, .35) if big else rng.uniform(-.8, .8)
        c = rng.normal(size=3); c -= p * (c @ p); c /= np.linalg.norm(c)
        e = np.cross(p, c)
        w = g.warp(.012 if big else .006, 3.5, 5, 2220 + k % 6, .5) if k % 6 == 0 or k == 0 else w
        s = (w[0] * p[0] + w[1] * p[1] + w[2] * p[2]) - off
        a = np.arctan2(w[0] * e[0] + w[1] * e[1] + w[2] * e[2], w[0] * c[0] + w[1] * c[1] + w[2] * c[2])
        ln = rng.uniform(.5, 1.5) if big else rng.uniform(.18, .7)
        sm = 1 - smooth(ln * .6, ln, np.abs(a))
        wd = (rng.uniform(.35, .8) if big else rng.uniform(.14, .30)) * D2R
        x = np.abs(s) / wd
        line = np.maximum(line, sm * np.exp(-(x / 1.0) ** 2) * (1 if big else .75))
        core = np.maximum(core, sm * np.exp(-(x / .28) ** 2) * big)
        rid = np.maximum(rid, sm * np.exp(-((x - .8) / .35) ** 2))
    tone = smooth(-.4, .3, n2 + .6 * n1)
    img = mix(img, ramp(tone, [(0, (150, 98, 66)), (1, (188, 138, 98))]), np.clip(line * .86, 0, 1))
    img = mix(img, (226, 214, 200), core * .5)
    ocean = ramp(deep, [(0, (72, 136, 164)), (.5, (28, 88, 128)), (1, (12, 54, 96))]) * (1 + .1 * n2 + .05 * fine)[..., None]
    img = mix(img, ocean, sea * (1 - .75 * line))
    fl = smooth(.05, .16, np.abs(f(13, 4, .55, seed=2240, warp=g.warp(.02, 9, 3, 2241)))) * (1 - deep) * sea
    img = mix(img, (226, 236, 242), fl * .62)
    C = crater_list(rng, 160, .4, 2.4, 1.9, .06, None, (0, .5)); h, fr, _ = stamp(g, h, C, 2250)
    img = mix(img, (246, 250, 252), .5 * smooth(.4, 1, fr) * (1 - sea))
    h = h * (1 - sea) + .38 * sea + .028 * rid * (1 - sea)
    img *= (1 + .16 * np.clip(cavs(g, h.astype(F32), 1.4), -1, 1) * (1 - sea))[..., None]
    moon_out("europa", g, img, h, 40)


def callisto(W):
    g = Grid(W // 2)
    h, n1, n2, fine, fr, fl = moon_base(g, 2300, .10, 30000, .30, 8, 1.9, .09, (0, .8), 420)
    rng = np.random.default_rng(2301)
    # Valhalla: a bright palimpsest with many thin rings
    for a, o, R in ((15, -56, 9.5), (-42, 100, 6)):
        d = g.dist(a, o, g.warp(.02, 4, 5, 2302)); q = d / R
        rg = np.zeros_like(h)
        for k in range(1, 9):
            rg += np.exp(-((q - .75 - k * .34) / .055) ** 2) * (1 - k / 10) * smooth(-.25, .15, g.fbm(4, 4, .6, seed=2310 + k))
        h += .05 * rg
        fr = np.maximum(fr, .0)
        n1 = n1 + .75 * np.exp(-(q / .85) ** 4) + .22 * rg
    cv = cavs(g, h.astype(F32), 1)
    img = ramp(.42 + .42 * n1 + .22 * n2 + .12 * fine, [(0, (38, 32, 30)), (.35, (66, 57, 51)), (.6, (96, 84, 74)), (.9, (146, 132, 118)), (1.2, (196, 186, 172))])
    named = [(o1, o2, r, 0) for o1, o2, r in ((40, -12, 1.8), (-22, 34, 1.6), (6, 80, 1.7), (-50, -70, 1.9), (30, 150, 1.6), (-12, -130, 2.0), (62, 60, 1.4), (-30, -20, 1.2), (10, 14, 1.1), (-64, 160, 1.6), (52, -120, 1.5), (20, 112, 1.2))]
    h, f3, _ = stamp(g, h.astype(F32), crater_list(rng, 0, 1, 2, depth=.1, fixed=named), 2320)
    ry = rays(g, [(a, o, r, 12, .85) for a, o, r, _ in named], 2330)
    rim = smooth(.55, 1.0, fr) * smooth(.0, .8, cv) * smooth(-.15, .45, n2 + .5 * g.fbm(3, 5, .6, seed=2340))
    img = mix(img, (214, 208, 198), .70 * rim)
    img = mix(img, (226, 222, 214), np.clip(np.maximum(ry, .9 * smooth(.6, 1, f3)), 0, 1) * .8)
    img *= (1 + .20 * cv)[..., None]
    moon_out("callisto", g, img, h, 40)


def ceres(W):
    """The dwarf world of the belt: ground like coal dust, one lonely mountain, and salt that shines from the floors of a few craters."""
    g = Grid(W // 2)
    h, n1, n2, fine, fr, fl = moon_base(g, 2900, .12, 22000, .32, 9, 1.9, .10, (0, .85), 330)
    rng = np.random.default_rng(2901)
    named = [(o1, o2, r, 0) for o1, o2, r in ((18, -8, 5.2), (-24, 62, 6.5), (40, 110, 5.5), (-46, -60, 7.0), (6, -120, 6.0), (-12, 168, 5.0), (52, -86, 4.0))]
    h, f3, floor = stamp(g, h.astype(F32), crater_list(rng, 0, 1, 2, depth=.085, fixed=named), 2920)
    mount = 1 - np.clip(g.dist(-10, 30, g.warp(.01, 12, 5, 2925)) / 2.1, 0, 1)
    h = (h + .30 * smooth(0, .75, mount)).astype(F32)
    cv = cavs(g, h, 1)
    img = ramp(.42 + .36 * n1 + .22 * n2 + .13 * fine, [(0, (44, 42, 43)), (.35, (70, 66, 64)), (.6, (96, 91, 87)), (.9, (126, 121, 116)), (1.2, (158, 154, 150))])
    img = mix(img, (92, 104, 122), .55 * smooth(.25, .9, np.maximum(fr, f3)) * smooth(-.3, .3, n2))                 # young ground is a little blue
    ry = rays(g, [(a, o, r, 11, .7) for a, o, r, _ in named[:4]], 2930)
    img = mix(img, (150, 156, 166), np.clip(ry, 0, 1) * .40)
    # The salt: one bright dome with thinner patches beside it.
    salt = np.zeros_like(h); sw = g.warp(.02, 14, 6, 2940, .6)
    for a, o, r, k in ((18, -8, 1.25, 1), (17.2, -5.2, .62, .85), (19.2, -5.9, .42, .8), (16.4, -10.4, .40, .7), (-24, 62, .9, .7), (-22.4, 64.6, .5, .6), (40, 110, .8, .75), (-46, -60, .8, .6), (6, -120, .9, .7), (7.4, -117.8, .4, .6), (-12, 168, .7, .6)):
        salt = np.maximum(salt, k * (1 - smooth(r * .45, r * 1.25, g.dist(a, o, sw))))
    img = mix(img, (244, 243, 236), np.clip(salt * (1 + .4 * fine), 0, 1))
    img = mix(img, (186, 184, 180), .5 * smooth(.15, .8, mount) * smooth(-.4, .6, cv + fine))
    img *= (1 + .24 * cv)[..., None]
    moon_out("ceres", g, img, h, 44)


def titan(W):
    g = Grid(W // 2); f = g.fbm
    w = g.warp(.14, 2, 7, 2401, .55)
    n1 = f(1.9, 20, .56, seed=2402, warp=w); n2 = f(7, 20, .6, seed=2403); fine = f(40, 20, .64, seed=2404)
    al = np.abs(g.LAT)
    img = ramp(.55 + .5 * n1 + .22 * n2, [(0, (146, 88, 34)), (.35, (186, 120, 52)), (.65, (212, 152, 76)), (1, (234, 188, 116))])
    # equatorial dune seas, combed by the wind, broken by bright Xanadu
    dn = np.exp(-((g.LAT + 4 + 6 * n1) / 19) ** 2) * smooth(-.16, .16, f(1.7, 20, .55, seed=2405, warp=w) + .08 + .10 * n2) * smooth(8, 24, g.dist(-8, -90, w) / 1.0)
    comb = np.sin((g.LAT * 2.6 + 9 * f(1.6, 4, .5, seed=2406) + 1.2 * n2) * 2 * math.pi / 2.2)
    img = mix(img, ramp(.5 + .32 * comb + .4 * n2, [(0, (54, 30, 16)), (1, (108, 64, 30))]), np.clip(dn, 0, 1) * .88)
    # methane lakes at the poles with branching shores
    lk = smooth(.12, .24, f(3.0, 20, .58, seed=2407, warp=g.warp(.08, 3, 6, 2408)) + .5 * smooth(56, 74, al) - .30) * smooth(50, 60, al)
    img = mix(img, (28, 22, 22), lk * .92)
    img = mix(img, (236, 196, 128), .5 * np.exp(-((lk - .3) / .18) ** 2) * smooth(50, 60, al))
    h = (.4 + .10 * n1 + .05 * n2 + .06 * g.ridged(5, 20, .5, seed=2409, warp=w) + .012 * comb * dn - .05 * lk).astype(F32)
    img *= (1 + .16 * cavs(g, h, .8) + .06 * fine)[..., None]
    haze = f(2.4, 5, .5, seed=2410, warp=(g.X, g.Y * 3.5, g.Z))
    img = mix(img, (222, 154, 76), np.clip(.20 + .24 * haze + .22 * smooth(55, 85, g.LAT), 0, .6))
    town = np.zeros_like(h)
    for a, o, r, s in ((8, -20, 5, 1), (-14, 48, 4, 2), (22, 110, 4, 3), (-8, -90, 5.5, 4), (30, -140, 3.5, 5)):
        dens, st, tone, tall = city_grid(g, a, o, r, 2450 + s, 3)
        m = dens * smooth(-.3, .1, n2 + .3)
        img = mix(img, mix(ramp(tone, [(0, (92, 66, 40)), (1, (240, 200, 130))]), (52, 34, 20), st * .5), m * .75); town = np.maximum(town, m)
    moon_out("titan", g, img, h * (1 - .3 * town), 26)


def iapetus(W):
    g = Grid(W // 2)
    h, n1, n2, fine, fr, fl = moon_base(g, 2500, .20, 14000, .35, 15, 1.75, .11, (0, .8), 300)
    ridge = np.exp(-(np.abs(g.LAT + 1.2 * n2) / 1.0) ** 1.4) * (.75 + .6 * n2) * smooth(-.4, .1, n1 + .4 + .3 * np.cos((g.LON + 90) * D2R))
    h = (h + .30 * ridge).astype(F32)
    lead = -np.sin(g.LON * D2R) * np.cos(g.LAT * D2R)                     # the dark side faces longitude -90
    x = lead + .42 * n1 + .26 * n2 + .10 * fine - 0.62 * smooth(38, 72, np.abs(g.LAT)) * (.8 + n1)
    warmf = cavs(g, h, 1) * .10
    dark = smooth(-.06, .16, x - warmf * 1.2 + .06 * fine)
    white = ramp(.6 + .4 * n1 + .25 * n2 + .1 * fine, [(0, (170, 164, 156)), (.5, (214, 211, 205)), (1, (244, 243, 240))])
    blk = ramp(.5 + .5 * n1 + .3 * n2 + .15 * fine, [(0, (28, 20, 16)), (.6, (54, 39, 30)), (1, (84, 62, 48))])
    img = lerp(white, blk, dark[..., None])
    img = mix(img, (58, 42, 34), .55 * fl * (1 - dark) * smooth(-.45, -.05, x))          # dark stuff pools in crater floors
    img = mix(img, (150, 128, 108), .40 * smooth(.2, 1, cavs(g, h, .8)) * dark * smooth(-.1, .5, n2))
    img = mix(img, (112, 92, 76), .35 * ridge * dark)
    img *= (1 + .17 * cavs(g, h, 1))[..., None]
    moon_out("iapetus", g, img, h, 40)


def enceladus(W):
    g = Grid(W // 2); f = g.fbm
    n1 = f(2, 20, .56, seed=2601, warp=g.warp(.10, 2.4, 6, 2602)); n2 = f(8, 20, .6, seed=2603); fine = f(40, 20, .66, seed=2604)
    south = smooth(-38, -62, g.LAT + 7 * n1)
    smoothp = smooth(-.05, .25, f(1.6, 6, .5, seed=2605) + .1 * n2)
    h = (.4 + .06 * n1 + .03 * n2).astype(F32)
    rng = np.random.default_rng(2610)
    sm = sampler(g, (1 - south) * (1 - .92 * smoothp))
    h, fr, fl = stamp(g, h, crater_list(rng, 9000, .4, 5, 1.8, .085, lambda v, r: sm(v), (.1, .85)), 2611)
    # wrinkled plains
    wr = g.ridged(9, 6, .5, seed=2612, warp=g.warp(.14, 2.2, 5, 2613))
    h += .07 * wr * np.maximum(smoothp, south) * 1.0
    crack = np.zeros_like(h)
    for k in range(60):
        p = rng.normal(size=3); p /= np.linalg.norm(p); off = rng.uniform(-.7, .7)
        c = rng.normal(size=3); c -= p * (c @ p); c /= np.linalg.norm(c); e = np.cross(p, c)
        if k % 6 == 0:
            w = g.warp(.012, 4, 5, 2620 + k, .5)
        s = np.abs(w[0] * p[0] + w[1] * p[1] + w[2] * p[2] - off)
        a = np.abs(np.arctan2(w[0] * e[0] + w[1] * e[1] + w[2] * e[2], w[0] * c[0] + w[1] * c[1] + w[2] * c[2]))
        crack = np.maximum(crack, np.exp(-(s / (rng.uniform(.12, .34) * D2R)) ** 2) * (1 - smooth(.3, .8, a)) * rng.uniform(.4, 1))
    # tiger stripes: four long blue sulci side by side across the south pole
    wp = g.warp(.030, 4, 5, 2630, .55)
    stripe = np.zeros_like(h); halo = np.zeros_like(h)
    for k, x0 in enumerate((-.255, -.095, .070, .225)):
        s = np.abs(wp[0] * .82 + wp[2] * .57 - x0 - .10 * (wp[2] * .82 - wp[0] * .57) ** 2)
        t = np.abs(wp[2] * .82 - wp[0] * .57 + .04 * (k - 1.5))
        m = (1 - smooth(.30, .50, t)) * (g.LAT < 0)
        stripe = np.maximum(stripe, np.exp(-(s / .013) ** 2) * m); halo = np.maximum(halo, np.exp(-(s / .045) ** 2) * m)
        for b in (-1, 1):                                   # side branches
            u = np.abs(s - .055 - .05 * np.sin(t * 21 + k * 2 + b))
            stripe = np.maximum(stripe, .45 * np.exp(-(u / .006) ** 2) * m * smooth(-.1, .3, n2))
    ringf = np.exp(-((g.LAT + 56 + 5 * n1) / 1.6) ** 2)                      # the fold belt round the south
    h = (h - .06 * crack - .16 * stripe + .06 * np.exp(-((halo - .5) / .2) ** 2) + .05 * ringf).astype(F32)
    cv = cavs(g, h, 1.1)
    img = ramp(.62 + .30 * n1 + .22 * n2 + .08 * fine, [(0, (198, 216, 230)), (.45, (226, 236, 243)), (.8, (246, 250, 252)), (1.1, (255, 255, 255))])
    img = mix(img, (150, 196, 222), .55 * crack)
    img = mix(img, (146, 200, 226), .60 * halo)
    img = mix(img, (34, 128, 178), np.clip(stripe * 1.05, 0, 1) * .92)
    img = mix(img, (188, 214, 230), .35 * ringf)
    img = mix(img, (176, 206, 224), .30 * fl)
    img *= (1 + .12 * np.clip(cv, -1.3, .4))[..., None]
    moon_out("enceladus", g, img, h, 44)


def ganymede_macro(g):
    w = g.warp(.16, 1.8, 7, 2701, .55)
    n1 = g.fbm(1.7, 20, .54, seed=2702, warp=w); n2 = g.fbm(6, 20, .56, seed=2703); rg = g.ridged(5, 20, .52, seed=2704, warp=w)
    h = .04 + .62 * n1 + .16 * n2 + .20 * (rg - .35) * smooth(-.1, .25, n1)
    rng = np.random.default_rng(2705)
    h, _, _ = stamp(g, h.astype(F32), crater_list(rng, 90, 1.8, 7, 1.7, .10, None, (.2, .8)), 2706)
    K = .010 + .045 * smooth(0, .4, h)
    return h.astype(F32), K.astype(F32), F32(.0008), dict(rg=rg)


def ganymede(W):
    g, h, A, x = grow(ganymede_macro, (24, 9), W // 2)
    f = g.fbm; land = h > 0
    n1 = f(2.4, 20, .58, seed=2710, warp=g.warp(.08, 3, 6, 2711)); n2 = f(8, 20, .62, seed=2712); fine = f(42, 20, .66, seed=2713)
    al = np.abs(g.LAT); cv = cavs(g, h, .9)
    t = h + .12 * n2 + .08 * n1
    img = ramp(t, [(0, (92, 116, 72)), (.08, (52, 86, 48)), (.22, (34, 66, 42)), (.36, (62, 80, 58)), (.5, (124, 116, 104)), (.7, (170, 162, 154)), (.95, (232, 232, 236))])
    img = mix(img, (120, 104, 92), .55 * smooth(.12, .42, f(2.6, 20, .58, seed=2714, warp=g.warp(.1, 2.5, 5, 2715))) * land)        # old dark ground
    img = mix(img, (176, 172, 170), .5 * smooth(.70, .95, 1 - np.abs(np.sin((g.X * 9 + g.Y * 14 + 4 * n1) * 5))) * smooth(.1, .4, f(2.0, 4, .5, seed=2716)) * land)   # grooves
    img *= (1 + .20 * cv + .12 * fine)[..., None]
    river = np.clip(np.log10(np.maximum(A, 1e-3) / .8) / 1.6, 0, 1)
    img = mix(img, (38, 82, 108), smooth(.4, .8, river) * land * .7)
    sea = water_colour(np.minimum(h, 0) + .03 * n2 * smooth(0, -.08, h), (74, 142, 158), (24, 86, 132), (9, 38, 82), 2.4) * (1 + .1 * n1 + .05 * fine)[..., None]
    img = np.where(land[..., None], img, sea)
    snow = smooth(62, 76, al + 9 * n2 + 10 * np.clip(h, -.2, .3))
    img = mix(img, (232, 238, 244), snow * .92)
    # cities with a plum glow
    q = Grid(1024)
    d = np.maximum(q.fbm(4, 4, .6, seed=2720) + .25, 0)
    li, rd = city_lights(q, d * (1 - smooth(50, 64, np.abs(q.LAT))), shrink(h, 1024) > .01, 420, 2721, size=(.35, 2.2), roads=.3)
    glow = q.blur(li, 2.0)
    while li.shape[1] < g.W:
        li, glow = up2(li), up2(glow)
    img = mix(img, (142, 74, 132), np.clip(glow * 1.5, 0, .42))
    img = mix(img, (226, 176, 214), np.clip(li * 1.0 - .1, 0, 1) * land * .75)
    moon_out("ganymede", g, img, np.maximum(h, 0), 34)


# ---------------------------------------------------------------- Venus

VENUS_LEVEL = -0.215         # raises or lowers the land: about 38 percent of the planet


def venus_macro(g):
    w = g.warp(0.22, 1.4, 8, 701, 0.55)
    n1 = g.fbm(1.5, 20, 0.53, seed=702, warp=w)
    n2 = g.fbm(6, 20, 0.56, seed=703)
    # long island chains: crests of a few sinuous folds, broken by noise
    w2 = g.warp(0.35, 1.3, 6, 704, 0.5)
    fold = 1 - np.abs(g.fbm(1.7, 20, 0.42, seed=705, warp=w2)) * 2.6
    fold2 = 1 - np.abs(g.fbm(3.1, 20, 0.45, seed=706, warp=g.warp(0.22, 2.2, 6, 707, .5))) * 2.6
    # (the crest rises and sinks along its length, so that chains break into islands)
    chain = np.maximum(smooth(.25, .95, fold) * smooth(-.30, .25, g.fbm(3.4, 5, .55, seed=716)), .85 * smooth(.35, .95, fold2) * smooth(-.12, .35, g.fbm(4.2, 5, .55, seed=717)))
    h = VENUS_LEVEL + 0.50 * chain + 0.24 * n1 + 0.14 * n2
    for a, o, r, k in ((60, -8, 17, .62), (66, 26, 12, .42), (52, -38, 9, .34), (-6, 66, 13, .55), (-9, 92, 12, .5), (-4, 118, 9, .36), (-2, 45, 8, .36), (-54, -22, 14, .55), (-62, 14, 10, .42), (-46, -50, 9, .38),
                       (24, -78, 9, .30), (-22, 158, 9, .28), (30, 150, 8, .28), (-30, 10, 6, .26), (10, -140, 9, .26), (-55, 120, 9, .3), (62, 110, 9, .3), (-24, -100, 8, .26)):
        h += k * np.exp(-(g.dist(a, o, w) / r) ** 2)
    rg = g.ridged(5, 20, 0.52, seed=708, warp=w)
    mt = np.zeros_like(h)
    for z, *pts in ((.85, (64, -24, 1.8), (66.5, -8, 2.4), (65, 6, 2.6), (62, 16, 1.8)), (.6, (57, -26, 1.4), (53, -12, 1.8), (54, 2, 1.4)),
                    (.62, (-3, 48, 1.4), (-7, 62, 2.0), (-10, 76, 2.2), (-8, 94, 2.2), (-13, 108, 1.6), (-6, 120, 1.2)), (.55, (-50, -38, 1.5), (-56, -26, 2), (-58, -10, 2), (-63, 8, 1.6)),
                    (.4, (22, -84, 1.2), (27, -72, 1.2))):
        D, V = polyline(g, pts, g.warp(0.04, 5, 6, 709))
        mt = np.maximum(mt, z * np.exp(-(D / V) ** 2))
    h += mt * (.25 + 1.0 * rg) + 0.12 * (rg - .35) * smooth(-.1, .3, h)
    for p in seeds_of("venus"):
        h = lerp(h, np.maximum(h, 0.10 + .05 * n2), 1 - smooth(4, 10, g.dist(p["Lat"], p["Lon"]) + 6 * n2))
    h = np.where(h > 0, h * .85, h)
    # atolls: drowned crater rims in the shallows
    rng = np.random.default_rng(70)
    s = sampler(g, ((h < -0.10) & (h > -0.45)).astype(F32))
    C = crater_list(rng, 620, 0.40, 2.2, 1.9, 0.055, lambda v, r: s(v), (0.0, 0.5), 9)
    C[:, 5] = 0.30 * (1 - .5 * C[:, 6]); C[:, 4] = 0.03
    h, _, _ = stamp(g, h.astype(F32), C[C[:, 3] / D2R > 540 / g.W], 71)
    K = 0.012 + 0.05 * mt + 0.02 * smooth(0, .3, n1)
    return h.astype(F32), K.astype(F32), (0.0016 * mt).astype(F32), dict(mt=mt, chain=chain, rg=rg)


def venus(W):
    g, h, A, x = grow(venus_macro, (26, 12, 6), W)
    f = g.fbm
    land = h > 0
    n1 = f(2.4, 20, .58, seed=710, warp=g.warp(.08, 3, 6, 711)); n2 = f(8, 20, .62, seed=712, warp=g.warp(.03, 8, 5, 713)); fine = f(45, 20, .67, seed=714)
    step = 360 / W
    slope = np.hypot((np.roll(h, -1, 1) - np.roll(h, 1, 1)) / np.maximum(g.cos, .03)[:, None], np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * step)
    cav = np.clip(cavity(g, h, 0.35) * 18, -1, 1) + 0.6 * np.clip(cavity(g, h, 0.12) * 38, -1, 1)
    t = h + .10 * n2 + .05 * n1 + .03 * fine
    img = ramp(t, [(0.0, (82, 92, 56)), (.06, (54, 74, 42)), (.16, (40, 62, 37)), (.27, (80, 82, 50)), (.38, (136, 113, 74)), (.55, (168, 137, 92)), (.8, (194, 164, 122)), (1.05, (218, 202, 172))])
    ish = np.exp(-(g.dist(60, 0) / 26) ** 2)
    img = mix(img, ramp(.5 + n2 + .3 * fine, [(0, (138, 106, 68)), (1, (190, 156, 108))]), ish * smooth(.12, .34, t) * .8)
    img = mix(img, (150, 116, 78), smooth(.15, .7, slope) * .35)
    img = mix(img, (134, 150, 74), smooth(.05, .4, f(3.5, 20, .6, seed=715)) * (1 - smooth(.1, .3, h)) * .45)
    river = np.clip(np.log10(np.maximum(A, 1e-3) / 0.5) / 1.7, 0, 1) * land
    img *= (1 + .18 * cav + .13 * fine + .06 * n2)[..., None]
    beach = np.exp(-np.maximum(h, 0) / (.012 + .016 * smooth(-.2, .4, n1 + n2))) * land * (1 - smooth(.10, .35, slope))
    img = mix(img, (206, 190, 158), np.clip(beach, 0, 1) * .5)
    img = mix(img, (28, 62, 66), smooth(.45, .8, river) * .7 * (1 - smooth(.25, .5, h)))
    d = -np.minimum(h, 0) + .035 * n2 * smooth(0, .10, -h) + .02 * fine * smooth(0, .08, -h)
    sea = ramp(np.maximum(d, 0), [(0, (92, 132, 124)), (.012, (50, 104, 108)), (.045, (25, 76, 88)), (.11, (15, 58, 74)), (.28, (11, 45, 63)), (.55, (8, 34, 53)), (.9, (6, 26, 44))])
    reef = smooth(.12, .5, f(26, 5, .62, seed=720) + .5 * n2) * smooth(.004, .02, d) * (1 - smooth(.05, .13, d))
    sea = mix(sea, (54, 96, 92), reef * .5)
    sea = mix(sea, (112, 148, 138), smooth(.3, .6, f(14, 6, .6, seed=721, warp=g.warp(.05, 6, 4, 722))) * (1 - smooth(.03, .10, d)) * .35)
    # long swells of current in the open sea
    sea *= (1 + .10 * n1 + .05 * f(5, 8, .6, seed=723, warp=g.warp(.3, 2, 5, 724)))[..., None]
    img = np.where(land[..., None], img, sea)
    snow = smooth(.78, 1.05, h + .1 * n2 + .1 * cav) * .7
    img = mix(img, (246, 242, 234), snow)
    hn = np.maximum(h, 0) + .004 * f(60, 20, .6, seed=730) * land
    r = dict(g=g, h=h, img=img, normal=normals(g, hn, 58, ~land), sea=h, h01=np.clip(h / 1.1, 0, 1), river=river, A=A)
    r["lights"], _ = lights_for("venus", r, 1300, 740, 1.3, coast=1.3, seat=20, base=.10, lat_lim=76, size=(.13, 1.0), roads=.28)
    return r


# ---------------------------------------------------------------- Mercury

def mercury(W):
    g = Grid(W)
    f = g.fbm
    w = g.warp(.10, 2.2, 7, 801, .55)
    n1 = f(1.9, 20, .54, seed=802, warp=w); n2 = f(6.5, 20, .58, seed=803); fine = f(45, 20, .68, seed=804)
    rough = g.ridged(4.5, 20, .52, seed=805, warp=w)
    h = 0.4 + .16 * n1 + .05 * n2 + .10 * (rough - .3)
    plains = smooth(-.05, .30, n1 * .6 + .35 * n2 + .7 * np.exp(-(g.dist(68, 60, w) / 26) ** 2) + .4 * np.exp(-(g.dist(-10, 130, w) / 18) ** 2) + .4 * np.exp(-(g.dist(5, -110, w) / 16) ** 2) - .12)
    h = lerp(h, .30 + .04 * n1 + .012 * n2, plains * .85)
    px = 360 / W
    rng = np.random.default_rng(80)
    pl = sampler(g, plains)
    h = h.astype(F32)
    big = crater_list(rng, 620, 1.6, 9, 1.8, .10, lambda v, r: 1 - .8 * pl(v), (.05, .8))
    h, fr1, fl1 = stamp(g, h, big, 81)
    # Caloris: a flooded basin with mountain rings and wrinkle ridges
    cd = g.dist(28, -40, g.warp(.035, 4, 7, 806, .55)); q = cd / 17.0
    inside = 1 - smooth(.86, 1.0, q)
    floor = .17 + .010 * n2
    ring = np.zeros_like(h)
    for r0, wd, z in ((1.0, .045, .26), (1.17, .05, .16), (1.36, .055, .10), (.74, .022, .045), (.55, .02, .040), (.37, .018, .036), (.21, .016, .03)):
        ring += z * np.exp(-((q + .035 * n2 - r0) / wd) ** 2) * (.45 + .9 * rough if r0 > .9 else .5 + 1.2 * np.clip(.3 + n2 + .6 * n1, 0, 1))
    f0 = vec(28, -40); e0 = np.array([math.cos(-40 * D2R), 0, -math.sin(-40 * D2R)]); m0 = np.cross(f0, e0)
    ax = g.X * e0[0] + g.Y * e0[1] + g.Z * e0[2]; ay = g.X * m0[0] + g.Y * m0[1] + g.Z * m0[2]
    il = 1 / np.maximum(np.hypot(ax, ay), 1e-5)
    az = f(11, 4, .55, seed=807, warp=((ax * il).astype(F32), (ay * il).astype(F32), (q * .10).astype(F32)))
    ring -= .07 * smooth(.18, .5, np.abs(az) * -2.2 + .55) * smooth(.06, .16, q) * (1 - smooth(.45, .62, q))        # Pantheon Fossae
    ring += .13 * az * smooth(1.0, 1.15, q) * (1 - smooth(1.5, 2.6, q))                                            # sculpted ejecta
    h = lerp(h, floor, inside) + ring
    h = h.astype(F32)
    near = np.zeros_like(h)
    for p in seeds_of("mercury"):
        near = np.maximum(near, 1 - smooth(1.5, 4, g.dist(p["Lat"], p["Lon"])))
    nr = sampler(g, near); ins = sampler(g, inside)
    C = crater_list(rng, 80000, .16, 2.4, 1.95, .10, lambda v, r: (1 - .8 * pl(v)) * (1 - .75 * ins(v)) * (1 - nr(v)), (0, .8))
    h, fr2, fl2 = stamp(g, h, C[C[:, 3] / D2R > px * 1.5], 82)
    named = [(-11, 31, 1.7, 0), (-33, -12, 1.6, 0), (57, -8, 1.8, 0), (15, 10, 1.5, 0), (-5, -78, 1.9, 0), (-58, 92, 1.8, 0), (34, 96, 1.7, 0), (4, 168, 1.8, 0), (-32, -132, 1.9, 0), (48, -140, 1.7, 0), (-65, -50, 1.4, 0),
             (-20, 72, 1.2, 0), (20, 58, 1.2, 0), (-48, 22, 1.2, .0), (68, 118, 1.3, 0), (8, -20, 1.0, 0), (-18, -50, 1.1, 0), (28, 140, 1.2, 0), (-8, 105, 1.1, 0), (2, 72, 3.4, .25), (-28, 28, 3.0, .3), (-50, -90, 3.6, .3), (40, 30, 2.6, .2)]
    h, fr3, fl3 = stamp(g, h, crater_list(rng, 0, 1, 2, depth=.115, fixed=named), 83)
    fresh = np.maximum(np.maximum(fr1 * .6, fr2), fr3)
    ry = rays(g, [(a, o, r, (34 if r > 1.5 else 22), 1.0) for a, o, r, ag in named if ag < .1], 840)
    cav = np.clip(cavity(g, h, .4) * 20, -1, 1) + .6 * np.clip(cavity(g, h, .12) * 48, -1, 1)
    t = .5 + .38 * n1 + .24 * n2 + .12 * fine + .14 * smooth(.6, 1, fresh)
    img = ramp(t, [(0, (58, 50, 47)), (.35, (100, 86, 77)), (.6, (142, 124, 109)), (.85, (180, 160, 139)), (1.1, (214, 196, 172))])
    img = mix(img, ramp(.5 + n2 + .3 * fine, [(0, (74, 50, 38)), (1, (138, 98, 68))]), plains * .80)                 # warm dark plains
    lrm = smooth(.12, .42, f(2.8, 20, .6, seed=808, warp=w) + .15 * n2)
    img = mix(img, ramp(.5 + n2, [(0, (52, 60, 76)), (1, (104, 114, 132))]), lrm * .74 * (1 - inside))                 # blue-grey metal rich ground
    img = mix(img, ramp(.5 + .8 * n2 + .4 * fine, [(0, (112, 90, 74)), (1, (178, 150, 120))]), np.clip((1 - smooth(.62, 1.06, q + .22 * n2)) * (.58 + .9 * n1), 0, .85))          # Caloris floor
    img = mix(img, (74, 66, 62), .55 * smooth(.98, 1.1, q) * (1 - smooth(1.25, 1.75, q + .3 * n2)))
    for a, o, r in ((22, -52, 2.2), (30, -28, 1.6), (18, -36, 1.4), (-22, 96, 2), (51, 40, 1.8), (-44, 66, 1.8)):    # pyroclastic halos
        img = mix(img, (206, 150, 92), .6 * np.exp(-(g.dist(a, o, w) / r) ** 2))
    img = mix(img, (228, 224, 216), np.clip(ry * 1.15 - .15, 0, 1) * .55)
    hol = smooth(.42, .6, f(38, 4, .6, seed=809)) * fl1 * .8
    img = mix(img, (170, 190, 200), hol * .5)
    img *= (1 + .13 * cav + .11 * fine)[..., None]
    lights = np.zeros_like(h); metal = np.zeros_like(h)
    for a, o, r, sd, gain in ((28, -40, 10.5, 1, 1), (62, 60, 9, 2, 1), (-38, 48, 9.5, 3, 1), (14, -28, 4.6, 4, .8), (38, -58, 4.8, 5, .8), (45, 92, 4.6, 6, .75), (-18, 58, 5.0, 7, .8), (-52, 20, 4.4, 8, .75), (70, 10, 3, 9, .5), (-12, -8, 3.2, 10, .5),
                              (6, 104, 3.2, 11, .5), (-30, -100, 3.2, 12, .5), (20, 168, 3.2, 13, .5)):
        dens, st, tone, tall = city_grid(g, a, o, r, 8400 + sd * 13)
        core = np.exp(-(g.dist(a, o) / (r * .42)) ** 2)
        m = np.clip(dens * 1.2 * gain + .2 * core, 0, 1) * smooth(-.3, .2, f(15, 20, .6, seed=8500 + sd) + core)
        steel = ramp(tone * .8 + .2 * core + .35 * tall, [(0, (66, 70, 78)), (.4, (98, 100, 106)), (.75, (134, 136, 140)), (1.15, (206, 212, 216))])
        steel = mix(steel, (150, 204, 214), smooth(.6, 1, tone) * .40); steel = mix(steel, (222, 178, 112), tall * .6); steel = mix(steel, (36, 36, 42), st * .5)
        img = mix(img, steel, m * .92)
        metal = np.maximum(metal, m)
        lights = np.maximum(lights, np.clip(m * (.18 + .85 * st + .5 * tone ** 3 + .5 * tall) * (.45 + .75 * core), 0, 1))
    r = dict(g=g, h=h, sea=None, h01=np.clip(h * 1.1, 0, 1), river=np.zeros_like(h))
    town, road = lights_for("mercury", r, 760, 820, 1.0, seat=20, base=.08, lat_lim=80, size=(.12, .9), roads=.45)
    up = (lambda a: up2(a) if a.shape[1] * 2 == W else a)
    town, road = up(town), up(road)
    img = mix(img, (58, 56, 60), np.clip(road * 2.0, 0, .6) * (1 - metal))
    img = mix(img, ramp(f(150, 2, .5, seed=821) * .8 + .5, [(0, (84, 86, 92)), (1, (188, 194, 198))]), np.clip(town * 1.1 - .12, 0, .75) * (1 - metal))
    r["lights"] = np.maximum(lights, town * .85)
    hn = h * (1 - .5 * metal) + .010 * metal * lights + .003 * fine * (1 - metal)
    r["img"] = img; r["normal"] = normals(g, hn, 60)
    return r
def finish(world, r, helpers=(), warp_seed=0, amp=1.0):
    g = r["g"]
    save_webp(f"{world}_albedo.webp", r["img"], 94)
    save_webp(f"{world}_normal.webp", r["normal"], 95)
    idx, d, ps = provinces(g, world, helpers, warp_seed, amp)
    lights = r.get("lights")
    if lights is None:
        lights = np.zeros((g.H // 2, g.W // 2), F32)
    write_fields(world, g, idx, d, ps, r["h01"], r["sea"], lights)


def main(argv):
    global SIZE, OUT
    names = []
    it = iter(argv)
    for a in it:
        if a == "--size":
            SIZE = int(next(it))
        elif a == "--out":
            OUT = next(it)
        else:
            names.append(a)
    for n in names or list(JOBS):
        t = time.time()
        JOBS[n]()
        print(f"{n}: {time.time() - t:.1f} s", flush=True)


JOBS = {
    "mars": lambda: finish("mars", mars(SIZE), mars_helpers(), warp_seed=1),
    "earth": lambda: finish("earth", earth(SIZE), earth_helpers(), 3, 0.42),
    "luna": lambda: finish("luna", luna(SIZE), warp_seed=2),
    "venus": lambda: finish("venus", venus(SIZE), venus_helpers(), 4),
    "mercury": lambda: finish("mercury", mercury(SIZE), warp_seed=5),
    "jupiter": lambda: jupiter(SIZE),
    "saturn": lambda: saturn(SIZE),
    "uranus": lambda: uranus(SIZE),
    "neptune": lambda: neptune(SIZE),
    "rings": rings,
    "earth_clouds": lambda: clouds("earth", SIZE),
    "venus_clouds": lambda: clouds("venus", SIZE),
    "mars_clouds": lambda: clouds("mars", SIZE),
    "luna_clouds": lambda: clouds("luna", SIZE),
    "stars": lambda: stars(SIZE),
    **{n: (lambda n=n: globals()[n](SIZE)) for n in ("phobos", "rhea", "ganymede", "io", "europa", "callisto", "ceres", "titan", "iapetus", "enceladus")},
}

if __name__ == "__main__":
    main(sys.argv[1:])
