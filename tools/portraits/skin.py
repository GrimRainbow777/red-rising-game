"""Skin: folds and scars as real relief, color painted like glazes over a base tone, ink, and the material that lets light in.
All places are given on the bare base mesh in millimeters, seen from the front: (x, z) with x > 0 on the left of the person. Eyes at z 729, tip of the nose 692,
mouth 661, chin 620, crown 847. So one description fits every face and stays in place when the face moves."""
import numpy as np, cv2
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter, map_coordinates
import base, finemesh

# ------------------------------------------------------------ helpers

class Noise:
    """Smooth random clouds in space, mean 0, deviation 1."""
    grid = {}
    @classmethod
    def at(cls, p, size, seed=0):
        """p in mm, size = width of a cloud in mm."""
        k = seed % 7
        if k not in cls.grid: g = gaussian_filter(np.random.default_rng(100 + k).normal(size=(64, 64, 64)), 1.1, mode="wrap"); cls.grid[k] = (g / g.std()).astype("f")
        r = np.random.default_rng(seed); q = p / size * 3 + r.uniform(0, 64, 3); return map_coordinates(cls.grid[k], (q % 64).T, order=1, mode="grid-wrap")
    @classmethod
    def fbm(cls, p, size, seed=0, octaves=3, fall=.55): return sum(cls.at(p, size / 2 ** o, seed + 31 * o) * fall ** o for o in range(octaves))

def lin(h):
    """#hex -> linear rgb"""
    c = np.array([int(h.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)]) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

class Map:
    """Finds spots of the fine mesh from (x, z) in mm."""
    def __init__(s, fine):
        s.fine = fine; s.R = fine.rest * 1000; s.N = finemesh.normals(fine.rest, fine.F); s.n = len(s.R); front = np.where((s.N[:, 1] < -.12) & (s.R[:, 1] < -60) & (s.R[:, 2] > 520))[0]
        # Behind the lips and the lids lie bags of skin that also look forward: keep only what lies in front.
        t = cKDTree(s.R[front][:, [0, 2]]); near = t.query_ball_point(s.R[front][:, [0, 2]], 1.3); y = s.R[front, 1]; keep = np.array([y[i] < y[n].min() + 3.2 for i, n in enumerate(near)]); s.front = front[keep]; s.tree = cKDTree(s.R[s.front][:, [0, 2]])
        side = np.where((s.N[:, 0] > .25) & (s.R[:, 2] > 540) & (abs(s.R[:, 0]) > 25))[0]; s.side = side; s.stree = cKDTree(s.R[side][:, 1:])
    def at(s, xz, side=False):
        """indices (k, 4) and weights (k, 4) of the fine vertices around the given spots."""
        d, i = (s.stree if side else s.tree).query(np.atleast_2d(xz), 4); w = 1 / (d + .08) ** 2; return (s.side if side else s.front)[i], w / w.sum(1, keepdims=True)
    def spot(s, xz, side=False): i, w = s.at(xz, side); return (s.R[i] * w[..., None]).sum(1)
    def flip(s, p): return p * [-1, 1, 1]
    def curve(s, pts, side=False, step=.4):
        """A soft line through the points on the skin: places (k, 3) in mm and the way along it 0..1."""
        p = np.array(pts, float); u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; n = max(int(u[-1] / step), 3); t = np.linspace(0, u[-1], n)
        if len(p) > 2:
            from scipy.interpolate import PchipInterpolator, CubicSpline
            q = CubicSpline(u, p, bc_type="natural")(t)
        else: q = np.stack([np.interp(t, u, p[:, k]) for k in range(2)], 1)
        return s.spot(q, side), t / u[-1]
    def blob(s, x, z, r, both=True, side=False, rz=None):
        """1 on the spot, fading out with radius r. Both sides of the face unless told otherwise."""
        c = s.spot((x, z) if not side else (x, z), side)[0]; out = 0
        for f in ((1, -1) if both and (side or abs(x) > .5) else (1,)): d = (s.R - c * [f, 1, 1]) / [r, r, rz or r]; out = out + np.exp(-(d ** 2).sum(1))
        return np.minimum(out, 1)

# ------------------------------------------------------------ relief

def close(line, R, reach):
    """Distance to a line and the nearest point of it, only for places near it."""
    d = np.full(len(R), np.inf); i = np.zeros(len(R), int); b = np.where(((R > line.min(0) - reach) & (R < line.max(0) + reach)).all(1))[0]
    if len(b): d[b], i[b] = cKDTree(line).query(R[b], distance_upper_bound=reach)
    return d, i

def groove(m, line, t, depth, width, lip=.35, ends=.18, seed=0):
    """A fold: a soft valley with slightly raised borders. depth and width in mm, tapering at both ends. Returns the offset along the normal in mm."""
    d, i = close(line, m.R, width * 5); ok = np.isfinite(d); out = np.zeros(m.n); u = t[i[ok]]; d = d[ok]
    a = np.minimum(1, np.minimum(u, 1 - u) / ends) ** .7 if ends else 1.; a = a * (1 + .35 * Noise.at(m.R[ok], 9, seed)); w = width * (.7 + .3 * a)
    out[ok] = a * depth * (-np.exp(-(d / w) ** 2) + lip * np.exp(-((d - 2.1 * w) / (1.1 * w)) ** 2)); return out

FOLDS = dict(
    # name: (points on the left side or across, mirrored?, width mm, depth mm at full strength, lip)
    brow1=([(-40, 771), (-24, 775), (-8, 772.5), (8, 772.5), (24, 775), (40, 771)], False, 1.5, .75, .5),
    brow2=([(-43, 781), (-22, 786), (-4, 783), (12, 784), (28, 786), (43, 780)], False, 1.5, .7, .5),
    brow3=([(-36, 793), (-18, 797), (0, 794.5), (20, 797), (35, 792)], False, 1.4, .5, .5),
    glabella=([(5.0, 741.5), (5.7, 748), (7.0, 755)], True, 1.9, .80, .35),
    root=([(-9, 734.5), (0, 736.5), (9, 734.5)], False, 1.2, .5, .4),
    crow1=([(48.5, 731), (54, 735), (60, 741)], True, .8, .55, .5), crow2=([(49, 728), (56, 729), (63, 731)], True, .8, .6, .5), crow3=([(48.5, 725.5), (54, 722), (61, 719)], True, .8, .55, .5), crow4=([(46, 722), (52, 715), (58, 709)], True, .8, .4, .5),
    under1=([(21, 721), (28, 717.2), (36, 716.8), (44, 720.5)], True, .8, .45, .5), under2=([(20.5, 718.5), (27, 713.6), (35, 712), (43, 714.5), (48, 719)], True, 1.2, .75, .5),
    tear=([(15.5, 723), (19, 716), (25, 709), (33, 704.5)], True, 2.6, .9, .25),
    nose=([(19.5, 693), (23, 687), (27.5, 679), (31.5, 669), (33.5, 659)], True, 2.6, 1.0, .5),
    wing=([(15.5, 682), (18.4, 686.5), (18.6, 691.5), (16.4, 696), (12.5, 698.5)], True, 1.3, .85, .45),
    mouth=([(28.5, 659), (31.5, 651), (32, 643), (30, 636)], True, 1.7, .9, .4),
    chin=([(-16, 647.5), (-7, 644.6), (0, 644), (7, 644.6), (16, 647.5)], False, 2.4, .7, .2),
    cheek=([(48, 700), (45.5, 688), (42.5, 675), (40.5, 662), (41, 650)], True, 2.2, .8, .4),
    neck1=([(-42, 596), (-22, 588), (0, 585), (22, 588), (42, 596)], False, 1.8, .9, .5), neck2=([(-40, 578), (-18, 569), (0, 566), (18, 569), (40, 578)], False, 1.8, .8, .5),
    lip1=([(3.5, 671), (4, 678)], True, .6, .32, .4), lip2=([(8, 670.5), (9.5, 677)], True, .6, .32, .4), lip3=([(12.5, 669), (15, 675)], True, .6, .32, .4), lip4=([(17, 666.5), (20.5, 672)], True, .6, .3, .4), lip5=([(6, 649), (6.6, 643.5)], True, .6, .28, .4), lip6=([(12, 650), (14, 645)], True, .6, .28, .4))

FADE = dict(wing=.35, glabella=.45, nose=.34, mouth=.3, cheek=.3)      # how much of a fold is its fading end. Hard ends look like scratches
def folds(m, strength, seed=0):
    """strength: name of a fold or 'crow', 'lip', 'brow' ... for all that begin so -> 0..1.5. Left and right differ a little, like in life."""
    out = np.zeros(m.n); r = np.random.default_rng(seed + 5)
    for n, (pts, both, w, d, lip) in FOLDS.items():
        k = r.random(4); a = strength.get(n, strength.get(n.rstrip("0123456789"), 0))
        if a <= .02: continue
        j = np.array(pts) + r.normal(0, .5 if w > 1 else .25, (len(pts), 2)); line, t = m.curve(j)
        for i, f in enumerate((1, -1) if both else (1,)): out += groove(m, line * [f, 1, 1], t, d * a * (.75 + .5 * k[i]), w * (.9 + .2 * k[i + 2]), lip, FADE.get(n, .18), seed + 3 * i)
    return out

SCAR = [(-57, 719), (-55.5, 711), (-50.5, 700), (-43, 690), (-34.5, 683.5)]   # the crescent of the Peerless: over the right cheekbone, towards the mouth
def scar(m, pts=SCAR, depth=.95, width=.75, seed=0):
    """Relief in mm and a mask for the paint: a healed cut of a razor, sunk in the middle, with tight shining borders."""
    line, t = m.curve(pts); d, i = close(line, m.R, 9); ok = np.isfinite(d); u = t[i[ok]]; a = np.minimum(1, np.minimum(u / .22, (1 - u) / .3)) ** .8; w = width * (.75 + .6 * a * (1 + .25 * Noise.at(m.R[ok], 5, seed)))
    out, mask, rim = np.zeros(m.n), np.zeros(m.n), np.zeros(m.n); q = d[ok] / w; out[ok] = a * depth * (-np.exp(-q ** 2) + .62 * np.exp(-((q - 1.75) / .8) ** 2)); mask[ok] = np.minimum(1, a * 1.3) * np.exp(-(q / 1.15) ** 4); rim[ok] = a * np.exp(-((q - 2.2) / 1.5) ** 2); return out, mask, rim

def texture(m, age, rough=1., seed=0):
    """What keeps skin from looking like wax: uneven flesh, a grain that follows the size of pores on nose, brow and cheeks."""
    R = m.R; big = Noise.at(R, 15, seed + 1) * .22 + Noise.at(R, 7, seed + 2) * .13; coarse = np.clip(m.blob(0, 692, 16) + m.blob(26, 700, 17) + .7 * m.blob(0, 760, 26) + .8 * m.blob(0, 632, 15) + .35, 0, 1.2)
    planes = .32 * m.blob(23, 786, 17, rz=13) - .75 * m.blob(47, 768, 13, rz=16) - .35 * m.blob(0, 768, 9, rz=14) + .45 * m.blob(30, 756, 14, rz=6); grain = -np.maximum(Noise.at(R, 2.3, seed + 3), 0) * .055 - np.maximum(Noise.at(R, 1.5, seed + 4), .4) * .045; return planes * (.6 + age / 100) + (big * (.5 + age / 80) * (.25 + .75 * smooth(575, 625, R[:, 2])) + grain * coarse * (.7 + age / 60)) * rough

# ------------------------------------------------------------ color

def lips(m):
    """Mask of the red of the lips."""
    x, z = abs(m.R[:, 0]), m.R[:, 2]; zu = np.interp(x, [0, 3.5, 6, 12, 19, 24, 27, 29.5], [667.6, 669.6, 669.3, 667.5, 664.8, 663.2, 662.2, 661.2]); zl = np.interp(x, [0, 6, 12, 18, 23, 27, 29.5], [649.6, 650.2, 652, 654.8, 657.5, 659.2, 660.4])
    k = np.maximum(z - zu, zl - z) + np.maximum(x - 29, 0) * 2; return (1 - smooth(-1.3, 1.0, k)) * (m.R[:, 1] < -126)

def beard(m):
    """Where a beard grows, 0..1."""
    x, y, z = abs(m.R[:, 0]), m.R[:, 1], m.R[:, 2]; top = np.interp(x, [0, 8, 14, 20, 28, 36, 46, 56, 64, 72, 90], [679, 679, 678, 675, 668, 664, 668, 680, 700, 720, 735]); low = np.interp(x, [0, 25, 45, 70], [598, 602, 612, 640]); a = smooth(top + 3, top - 5, z) * smooth(low - 10, low + 10, z) * smooth(-48, -66, y)
    return a * (1 - np.clip(lips(m) * 1.3, 0, 1)) * (1 - .45 * m.blob(9, 654, 5)) * (1 - .3 * m.blob(0, 642, 6))

def paint(m, p, eyes, seed=0):
    """Vertex colors (linear), roughness and depth of the light. p is the person (see head.Person), eyes the distance of every vertex to the nearest eyeball in mm."""
    R, n = m.R, m.n; tone = lin(p.skin); c = np.tile(tone, (n, 1)); male, age = p.male, p.years; old = np.clip((age - 35) / 40, 0, 1)
    def glaze(mask, color, a): nonlocal c; c = c * (1 - (mask * a)[:, None]) + c * np.array(color) * (mask * a)[:, None]
    def cover(mask, color, a=1.): nonlocal c; k = np.clip(mask * a, 0, 1)[:, None]; c = c * (1 - k) + np.array(color) * k
    red, blue, yellow, dark = (1.16, .74, .70), (.80, .86, 1.0), (1.05, 1.0, .82), (.62, .50, .46)
    f = p.flush; ear = smooth(70, 74, abs(R[:, 0])) * smooth(676, 684, R[:, 2]) * smooth(738, 730, R[:, 2]); clouds = Noise.fbm(R, 16, seed + 11)
    glaze(m.blob(0, 790, 34), yellow, .55); cheek = .32 if male else .46; hollow = 1. if male else .45; glaze(m.blob(43, 696, 24, rz=20) * (1 + .5 * clouds), red, cheek * f); glaze(m.blob(0, 693, 11), red, cheek * f); glaze(m.blob(15.5, 688, 5.5), red, .5 * f); glaze(m.blob(0, 630, 13), red, .22 * f); glaze(ear, red, .7 * f); glaze(m.blob(54, 768, 17, rz=22), (.84, .76, .74), .5 * hollow); glaze(m.blob(47, 676, 13, rz=22), (.86, .78, .76), .40 * hollow); glaze(m.blob(0, 752, 14), red, .3 * f)
    glaze(m.blob(29, 738, 11, rz=7), (.86, .66, .60), .6 + .25 * old); glaze(m.blob(27, 716, 11, rz=6), (.84, .68, .72), .45 + .5 * old + .4 * p.tired); glaze(m.blob(17, 730, 7), dark, .35)
    lid = np.exp(-((eyes - 1.2) / 1.6) ** 2) * m.blob(31, 728, 17, rz=10); glaze(lid, (1.05, .60, .56), .7); glaze(m.blob(33, 735.5, 12, rz=4.5), dark, .30 if male else .55); cover(m.blob(17.8, 727.2, 2.6) * (eyes < 3), tone * [1.05, .55, .5], .8)
    # the lower face of a man is cooler and darker, and more so when the razor was not there
    if male: b = beard(m); h = lin(p.hair) * .5; k = b * (.24 + .5 * p.stubble) * (1 + .25 * Noise.at(R, 6, seed + 9)); c = c * (1 - k[:, None]) + (c * [.60, .58, .60] * .6 + h * .4) * k[:, None]
    # blotches, small and large
    v = 1 + .018 * clouds + .018 * Noise.at(R, 4, seed + 12) + .016 * Noise.at(R, 2, seed + 13); warm = Noise.fbm(R, 9, seed + 14) * .011 * (1 + p.weather); c = c * v[:, None] * np.stack([1 + warm * .6, 1 - warm, 1 - warm * 1.2], 1)
    if p.weather > 0: glaze(np.clip(Noise.at(R, 5, seed + 15) - .6, 0, 1) * (m.blob(40, 700, 22) + m.blob(0, 695, 14)), (1.10, .70, .64), .5 * min(p.weather, .9)); glaze(np.clip(Noise.fbm(R, 26, seed + 16) * .5 + .35, 0, 1), (.80, .68, .58), .5 * p.weather)
    if p.freckles: glaze((Noise.at(R, 2.6, seed + 17) > 1.35) * np.clip(m.blob(35, 706, 22) + m.blob(0, 705, 14) + .3, 0, 1), (.66, .48, .38), p.freckles)
    if old > .3: glaze(np.clip((Noise.at(R, 7, seed + 18) - 1.55) * 3, 0, 1) * (R[:, 2] > 745), (.70, .56, .46), .7 * old)
    r = np.random.default_rng(seed + 19)                                                                      # one or two moles, nobody is spotless but the Pinks
    for _ in range(0 if p.flawless else r.integers(0, 3)): cover(m.blob(r.uniform(10, 50) * r.choice([-1, 1]), r.uniform(635, 712), .9, both=False), tone * [.42, .30, .26], .85)
    glaze(vein(m, seed), (.84, .90, .98), .28 * (1 - .6 * p.weather) * (.5 + p.pale))
    l = lips(m); lt = lin(p.lips) if p.lips else tone * np.array([.98, .56, .52]); wet = 1 - .16 * np.maximum(Noise.at(R * [1, .25, .25], 1.6, seed + 20), 0); c = c * (1 - .92 * l[:, None]) + lt * wet[:, None] * .92 * l[:, None]; glaze(np.exp(-((R[:, 2] - 661) / 1.1) ** 2) * l, dark, .95); glaze(m.blob(28.5, 660.5, 2.6) , dark, .5); glaze(m.blob(0, 646, 9, rz=3.5), dark, .30 if male else .14); glaze(m.blob(0, 666.5, 13, rz=3) * l, dark, .30)
    # what gives a nose its shape in a small picture: the crease round the wings, the shade in the nostrils and under the tip
    wing = np.zeros(n)
    for s in (1, -1): d, i = close(m.curve(FOLDS["wing"][0])[0] * [s, 1, 1], R, 6); wing = np.maximum(wing, np.exp(-(np.minimum(d, 99) / 1.5) ** 2) * np.sin(np.linspace(.3, np.pi - .3, i.max() + 1))[i])
    glaze(wing, (.58, .42, .38), .50); glaze(m.blob(9.2, 685.6, 4.2, rz=2.4), (.40, .28, .25), .75); glaze(m.blob(11, 677, 8, rz=5) + m.blob(0, 679, 6, rz=4), (.84, .76, .73), .45)
    rough = .47 - .07 * m.blob(0, 700, 20) + .05 * m.blob(0, 785, 34) + .05 * old + .03 * Noise.at(R, 5, seed + 21) - .05 * l - .05 * l * m.blob(5, 654.5, 9, rz=3) + .10 * ear + .05 * m.blob(42, 690, 18) + .10 * m.blob(32, 710, 15) + .10 * m.blob(11, 675, 10, rz=8); rough = rough + p.dry + .055 * float(np.interp(tone @ [.3, .59, .11], [.08, .35], [1, 0]))
    deep = np.clip(1 - .75 * l - .6 * np.exp(-((eyes - .5) / 2.5) ** 2) - .35 * ear, .15, 1); return np.clip(c, .002, .95), np.clip(rough, .2, .8), deep

def vein(m, seed):
    """Two branching veins under the thin skin of the temples."""
    out = np.zeros(m.n); r = np.random.default_rng(seed + 23)
    for f in (1, -1):
        y, z = -118 + r.uniform(-4, 4), 742 + r.uniform(-4, 6); pts = [(y, z)]
        for _ in range(4): y += r.uniform(2, 8); z += r.uniform(5, 12); pts.append((y, z))
        line, t = m.curve(pts, side=True); d, i = close(line, m.R * [f, 1, 1], 6); ok = np.isfinite(d); out[ok] += np.exp(-(d[ok] / 1.3) ** 2) * np.minimum(1, (1 - t[i[ok]]) * 2)
    return out

# ------------------------------------------------------------ ink: everything drawn on the skin lies on one sheet around the skull

class Sheet:
    """A picture wrapped around the head like a map around a globe: longitude from the face, latitude from the middle of the skull."""
    C = np.array([0, -55., 735.]); W, H = 4096, 2048
    def __init__(s, m): s.m = m; s.a = np.zeros((s.H, s.W), "f"); s.glow = np.zeros((s.H, s.W), "f")
    @classmethod
    def uv(cls, p): d = p - cls.C; return np.stack([np.arctan2(d[:, 0], -d[:, 1]) / (2 * np.pi) + .5, np.arctan2(d[:, 2], np.hypot(d[:, 0], d[:, 1])) / np.pi + .5], 1)
    def line(s, pts, mm=1., on="a", side=False, flip=1, raw=False, value=1.):
        """A drawn line, mm wide, through spots given like in FOLDS (or places in space with raw=True)."""
        q = np.asarray(pts, float) if raw else s.m.curve(pts, side)[0]; q = q * [flip, 1, 1]; uv = s.uv(q); px = np.stack([uv[:, 0] * s.W, (1 - uv[:, 1]) * s.H], 1); r = np.linalg.norm(q - s.C, axis=1).mean(); w = max(1, round(mm * s.H / np.pi / r)); cv2.polylines(getattr(s, on), [np.round(px * 16).astype(np.int32)], False, float(value), w, cv2.LINE_AA, 4)
    def area(s, pts, soft=2., value=.8, flip=1):
        """A filled patch with soft borders (soft in mm)."""
        q = s.m.curve(list(pts) + [pts[0]])[0] * [flip, 1, 1]; uv = s.uv(q); px = np.stack([uv[:, 0] * s.W, (1 - uv[:, 1]) * s.H], 1); a = np.zeros_like(s.a); cv2.fillPoly(a, [np.round(px * 16).astype(np.int32)], 1., cv2.LINE_AA, 4); s.a = np.maximum(s.a, cv2.GaussianBlur(a, (0, 0), soft * 7) * value)
    def dot(s, xz, mm, on="a", side=False, flip=1, value=1.): q = s.m.spot(xz, side) * [flip, 1, 1]; uv = s.uv(q)[0]; r = np.linalg.norm(q[0] - s.C); cv2.circle(getattr(s, on), (int(uv[0] * s.W * 16), int((1 - uv[1]) * s.H * 16)), max(1, int(mm * s.H / np.pi / r * 16)), float(value), -1, cv2.LINE_AA, 4)
    def globe(s, pts, mm=1., on="a", flip=1, value=1.):
        """A smooth line through (longitude, latitude) in degrees: 0, 0 is between the eyes, 0, 90 the crown, 90, 0 the ear. For the bald skull."""
        from scipy.interpolate import CubicSpline
        p = np.array(pts, float); u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; q = CubicSpline(u, p, bc_type="natural")(np.linspace(0, u[-1], max(8, int(u[-1])))) if len(p) > 2 else p; px = np.stack([(q[:, 0] * flip / 360 + .5) * s.W, (.5 - q[:, 1] / 180) * s.H], 1)
        w = max(1, round(mm * s.H / np.pi / 95)); cv2.polylines(getattr(s, on), [np.round(px * 16).astype(np.int32)], False, float(value), w, cv2.LINE_AA, 4)
    def star(s, lon, lat, mm, on="a", flip=1, value=1., hollow=0):
        c = ((lon * flip / 360 + .5) * s.W, (.5 - lat / 180) * s.H); r = mm * s.H / np.pi / 95; k = 1 / max(np.cos(np.radians(lat)), .2); cv2.ellipse(getattr(s, on), (int(c[0] * 16), int(c[1] * 16)), (int(r * k * 16), int(r * 16)), 0, 0, 360, float(value), hollow or -1, cv2.LINE_AA, 4)
    def glyph(s, strokes, x, z, size, mm=.9, flip=1, tilt=0., side=False, on="a"):
        """A sign made of straight strokes in a box 0..1 (x to the left of the picture's right, y up), its middle at (x, z)."""
        c, d = np.cos(np.radians(tilt)), np.sin(np.radians(tilt))
        for st in strokes: q = (np.array(st, float) - [.5, .5]) * [size * .7, size]; q = q @ np.array([[c, d], [-d, c]]) + [x, z]; s.line(q, mm, on, side, flip)

# Our own angular signs in the way of carved staves: one upright, twigs, knots. None may look like a letter.
V_ = [(.5, 0), (.5, 1)]
RUNES = [[V_, [(.5, .95), (.95, .65)], [(.5, .70), (.95, .40)], [(.5, .45), (.95, .15)]], [V_, [(.05, .95), (.5, .62), (.95, .95)], [(.05, .05), (.5, .38), (.95, .05)]], [V_, [(.5, .82), (.9, .5), (.5, .18), (.1, .5), (.5, .82)]], [V_, [(.1, .60), (.9, .92)], [(.1, .34), (.9, .66)], [(.1, .08), (.9, .40)]],
         [[(.1, .55), (.5, 1), (.9, .55)], [(.1, .28), (.5, .73), (.9, .28)], [(.1, 0), (.5, .46), (.9, 0)]], [V_, [(.5, 1), (.08, .66)], [(.5, .66), (.92, .33)], [(.5, .33), (.08, 0)]], [V_, [(.5, 1), (.1, .72), (.5, .44)], [(.5, .60), (.9, .30), (.5, .02)]], [V_, [(.1, 1), (.1, .55), (.9, .55), (.9, 1)]], [V_, [(.1, 0), (.5, .40), (.9, 0)], [(.2, .76), (.8, .76)]],
         [[(.15, 0), (.5, .5), (.15, 1)], [(.85, 0), (.5, .5), (.85, 1)], [(.5, .1), (.5, .9)]], [V_, [(.12, .84), (.88, .5), (.12, .16)]]]
