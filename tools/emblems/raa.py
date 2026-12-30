"""House Raa: a white dragon with four heads that holds the thunderbolt of Jupiter in its claws, on storm gray."""
from relief import *

def scales(long, wide, count):
    """A pattern of overlapping scales for a stroke: length of one row, scales across, how strong."""
    def f(a, s, W):
        a = a / long; b = np.arcsin(np.clip(s, -.98, .98)) / np.pi * count + 20; out = np.zeros_like(a)
        for d in (0, 1):
            i = np.floor(a) - d; o = (i % 2) * .5; u = b - o - np.floor(b - o) - .5; v = a - i; on = v < 1.52 - 2.3 * u * u; z = .30 + .55 * v / 1.5 - 1.1 * u * u - .5 * np.clip((v - (1.52 - 2.3 * u * u) + .22) / .22, 0, 1) ** 2
            out = np.where(on, z, out)
        return (out - .4) * wide
    return f

def neck_skin(belly, row=11, plate=12):
    """Scales on the back, broad plates on the belly. belly: 1 or -1, the side of the line where the belly is."""
    sc = scales(row, .34, 7)
    def f(a, s, W):
        x = s * belly; e = np.clip(a / plate + .35 * (1 - x) ** 2, 0, None) % 1; band = .26 * (np.minimum(1, e * 3.2) ** .6 - .6) - .5 * np.exp(-((x - .22) / .06) ** 2) * .5; m = smooth(.18, .26, x); return sc(a, s, W) * (1 - m) + band * m
    return f

def zigzag(line, wide):
    """The outline of a line of lightning with sharp corners. wide: half the width at each point."""
    p = np.array(line, float); n = len(p); a, b = [], []
    for i in range(n):
        u = p[min(i + 1, n - 1)] - p[max(i - 1, 0)] if i in (0, n - 1) else None
        if u is None: e, f = p[i] - p[i - 1], p[i + 1] - p[i]; e, f = e / np.hypot(*e), f / np.hypot(*f); u = e + f; m = 1 / max(.45, abs(np.dot(u / np.hypot(*u), e)))
        else: m = 1
        u = u / np.hypot(*u); q = np.array([-u[1], u[0]]) * wide[i] * m; a.append(p[i] + q); b.append(p[i] - q)
    return a + b[::-1]

def head(r, gape=26, seed=0, horn="12,-40 48,-60 88,-62 128,-92"):
    """A head from the side, facing left. The hinge of the jaw is at 0, 0; the snout reaches to about -150."""
    g = np.random.default_rng(seed); r.stuff = "dragon"; J = lambda p: [(8 + (x - 8) * math.cos(math.radians(-gape)) - (y - 20) * math.sin(math.radians(-gape)), 20 + (x - 8) * math.sin(math.radians(-gape)) + (y - 20) * math.cos(math.radians(-gape))) for x, y in p]
    # Horns and frill lie behind the skull.
    r.stuff = "horn"
    rings = lambda a, s, W: -.10 * (np.abs(np.sin(a * .42)) ** 6)
    r.stroke("30,-6 66,-14 98,-8 126,-22", lambda t: 9 * (1 - t) ** .75 + .5, lambda t: 9 * (1 - t) ** .6 + .5, (30, 26, 14), pattern=rings, ink=4)
    r.stroke("26,14 58,16 84,28", lambda t: 7 * (1 - t) ** .75 + .5, lambda t: 7 * (1 - t) ** .6 + .5, (30, 24, 12), ink=4); r.stroke("16,30 42,42 60,60", lambda t: 6 * (1 - t) ** .75 + .5, lambda t: 6 * (1 - t) ** .6 + .5, (28, 22, 10), ink=4)
    r.stuff = "dragon"
    with r.layer(groove=5, reach=3, ink=4):

        # Inside of the mouth.
        r.stuff = "maw"; r.plate([(14, 8), (-60, 2), (-128, 6)] + J([(-116, 18), (-60, 22)]) + [(16, 26)], 4, soft=10, base=8, groove=0)
        r.stuff = "tongue"; q = J([(0, 12), (-40, 8), (-76, 10), (-104, 0)]); r.stroke(q, (9, 9, 7, 1), (7, 7, 6, 1), 16, groove=3)
        # Lower jaw with its teeth.
        r.stuff = "teeth"
        for i, x in enumerate((-112, -97, -82, -66, -50, -34)): l = (22, 12, 16, 12, 11, 9)[i]; r.stroke(J([(x, 26), (x - 1, 24 - l * .6), (x + 4, 22 - l)]), lambda t, l=l: (3 + l * .13) * (1 - t) ** .7 + .3, lambda t: 5 * (1 - t) ** .5 + .4, (22, 20), groove=2, reach=1.5, ink=1.5)
        r.stuff = "dragon"
        r.stroke(J([(16, 20), (-30, 34), (-80, 34), (-120, 25), (-127, 18)]), (17, 14, 12, 10, 6), (18, 17, 15, 13, 8), (20, 18, 17, 16, 14), k=6, how="join", pattern=scales(12, .12, 5))
        r.stroke(J([(-108, 38), (-116, 52), (-106, 64)]), lambda t: 6 * (1 - t) ** .7 + .3, lambda t: 6 * (1 - t) ** .5 + .3, (18, 10), groove=2); r.stroke(J([(-78, 42), (-82, 56), (-70, 66)]), lambda t: 6 * (1 - t) ** .7 + .3, lambda t: 6 * (1 - t) ** .5 + .3, (18, 10), groove=2)
        # Upper teeth.
        r.stuff = "teeth"
        for i, x in enumerate((-136, -121, -104, -89, -73, -57, -41)): l = (15, 32, 15, 21, 14, 12, 9)[i]; r.stroke([(x, 2), (x - 2, 6 + l * .6), (x + 5, 8 + l)], lambda t, l=l: (3 + l * .12) * (1 - t) ** .7 + .3, lambda t: 6 * (1 - t) ** .5 + .4, (24, 24), groove=2, reach=1.5, ink=1.5)
        r.stuff = "dragon"
        # Skull, cheek and snout.
        r.blob(2, -12, 50, 34, 56, 40, turn=8, k=14); r.blob(10, 14, 32, 27, 50, 30, turn=-30, k=14)
        r.stroke("-8,-16 -50,-20 -92,-16 -128,-9 -146,-2", (30, 25, 19, 16, 9), (32, 28, 23, 19, 10), (22, 22, 20, 18, 14), k=12, how="join"); r.blob(-134, -14, 15, 11, 42, 16, turn=10, k=8)
        r.stroke("-146,4 -120,6 -88,2 -56,6 -28,14 -2,18", (5, 6, 6, 6, 6, 5), (6, 7, 7, 7, 7, 5), (26, 28, 30, 32, 32, 30), k=4, how="join")                     # upper lip
        r.carve("-150,-2 -120,-1 -88,-6 -56,-2 -30,6", 1.6, 4)
        # Folds of the snarl on the snout.
        for i in range(4): x = -66 - i * 14; r.raise_([(x + 10, -6), (x + 2, -18), (x + 8, -32)], (2, 3.6, 2), (1, 5, 1)); r.carve([(x + 16, -6), (x + 8, -18), (x + 14, -32)], (1.6, 2.2, 1.4), (1, 4.5, 1))
        r.carve("-140,-16 -134,-20 -128,-16", (2, 4, 2), (4, 12, 3), ink=5)                                                   # nostril
        r.stroke("-124,-22 -122,-34 -112,-44", lambda t: 7 * (1 - t) ** .7 + .3, lambda t: 9 * (1 - t) ** .5 + .3, (30, 26), groove=2, ink=3); r.stroke("-104,-27 -101,-36 -93,-43", lambda t: 5.5 * (1 - t) ** .7 + .3, lambda t: 8 * (1 - t) ** .5 + .3, (32, 28), groove=2, ink=3)
        # Eye under a heavy brow that runs out into a horn.
        r.press("-58,-20 -42,-30 -20,-26 -18,-16 -38,-11", 13, soft=7); r.stuff = "eye"; r.blob(-38, -20, 11, 8, 48, 10, turn=6, how="lay", groove=2); r.stuff = "pupil"; r.stroke("-39,-28 -39,-12", (.3, 1.9, .3), (.3, 1.6, .3), 47.5, groove=0); r.stuff = "dragon"
        r.stroke("-60,-13 -42,-10 -20,-14 -12,-20", (1.5, 3, 3, 1.5), (2, 4, 4, 2), 42, groove=2)
        r.stroke("-74,-24 -56,-32 -30,-36 0,-42 28,-50", (3, 7, 8, 8, 5), (4, 10, 11, 10, 6), (44, 50, 50, 46, 40), k=5, how="lay", groove=4, reach=3, ink=3)
        r.carve("-20,2 0,-2 18,6 20,22", (2, 3, 3, 2), (2, 7, 7, 2), ink=3); r.carve("34,-22 26,0 30,24", (2, 3, 2), (2, 6, 2))
        for x, y, q in ((-14, 24, 5), (-3, 27, 6), (9, 27, 7), (22, 22, 7.5), (32, 12, 7), (36, 0, 6)): r.blob(x, y, q * 1.15, q * .85, 50, 6, turn=-math.degrees(math.atan2(x - 4, y + 6)), k=2, how="lay", groove=2.5, reach=1.8)
        for x, y, q in ((22, -26, 6), (30, -16, 5.5), (12, -20, 6), (20, -10, 5), (6, -6, 5), (-4, -14, 5)): r.blob(x, y, q * 1.2, q * .8, 58, 5, turn=24, k=2, how="lay", groove=1.6, reach=1.6)
    # The two great horns.
    r.stuff = "horn"
    r.stroke(horn, lambda t: 11 * (1 - t) ** .7 + .6, lambda t: 12 * (1 - t) ** .6 + .6, (44, 42, 26), pattern=rings, groove=5, ink=4)
    r.stuff = "dragon"

def spines(r, line, side, wide, count, size, base, start=.06, end=.95):
    """A crest of spikes along one side of a line."""
    p = curve(line); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))]); l /= l[-1]
    for t in np.linspace(start, end, count):
        x, y = np.interp(t, l, p[:, 0]), np.interp(t, l, p[:, 1]); e = 1e-2; u, v = np.interp(t + e, l, p[:, 0]) - np.interp(t - e, l, p[:, 0]), np.interp(t + e, l, p[:, 1]) - np.interp(t - e, l, p[:, 1]); q = math.hypot(u, v); u, v = u / q, v / q; a, b = -v * side, u * side
        w = float(key(wide, np.array([t], F))[0]); s = size * (.75 + .5 * math.sin(t * math.pi)); r.stroke([(x + a * w * .7 + u * s * .3, y + b * w * .7 + v * s * .3), (x + a * (w + s * .45) + u * 0, y + b * (w + s * .45)), (x + a * (w + s) - u * s * .55, y + b * (w + s) - v * s * .55)], lambda t: s * .36 * (1 - t) ** .8 + .3, lambda t: 9 * (1 - t) ** .6 + .3, (base + 4, base - 6), groove=3, ridge=.5, ink=2.5)

def neck(r, line, belly, wide, base, high=.95):
    r.stuff = "dragon"; spines(r, line, -belly, wide, 13, 20, float(np.mean(base))); r.stroke(line, wide, lambda t: key(wide, t) * high, base, pattern=neck_skin(belly), groove=8, reach=5, fine=22, ink=4)

def wing(r):
    """Low behind everything: bones that fan out from the shoulder and the skin between them."""
    r.stuff = "wing"; hub = np.array([452, 470.]); tips = [(478, 158), (398, 152), (312, 152), (218, 154), (118, 160), (196, 330)]
    edge = []
    for a, b in zip(tips, tips[1:]): a, b = np.array(a, float), np.array(b, float); m = (a + b) / 2; m = m + (hub - m) * .13; edge += [tuple(a) + (1,), tuple(m) + (0,)]
    edge += [tips[-1] + (1,), (420, 500, 1)]; r.plate(curve(" ".join(f"{x:.1f},{y:.1f}" + ("!" if s else "") for x, y, s in edge), True), 9, soft=12, base=3, groove=0)
    for i, t in enumerate(tips):
        t = np.array(t, float); d = t - hub; n = np.array([-d[1], d[0]]); line = bezier(hub, hub + d * .4 + n * .05, hub + d * .75 + n * .03, t); r.stroke(line, lambda t: 6.5 * (1 - t) ** .6 + 1.2, lambda t: 9 * (1 - t) ** .5 + 1.5, 10, groove=4, reach=4)
        if i < len(tips) - 1:
            e = np.array(tips[i + 1], float) - hub
            for k in (.3, .5, .7): q = d * (1 - k) + e * k; r.carve(bezier(hub + q * .3, hub + q * .55, hub + q * .84), (.8, 1.6, .8), (.5, 2.2, .5))

def bolt(r):
    """The thunderbolt: a ribbed grip, flames and barbed lightning at both ends."""
    r.stuff = "bolt"
    with r.both():
        for e in (-1, 1): r.stroke([(536, 664), (566, 664 + e * 24), (598, 664 + e * 36), (628, 664 + e * 30), (642, 664 + e * 46)], lambda t: 9 * flame(.45, .5)(t) + .3, None, (56, 58, 44), strands=3, groove=5, ink=3)
        r.plate(zigzag([(528, 664), (580, 644), (592, 688), (634, 640), (646, 684), (676, 664)], (12, 12, 12, 11, 10, 7)), 22, soft=11, base=66, sharp=True, groove=7, ink=3.5); r.plate([(660, 630), (720, 664), (660, 698), (674, 664)], 22, soft=12, base=66, sharp=True, groove=7, ink=3.5)
    r.stroke("452,664 512,664 572,664", (11, 15, 11), (12, 16, 12), 66, groove=6, pattern=lambda a, s, W: -.22 * np.abs(np.cos(a * .22)) ** 8, ink=3)

def foot(r):
    """One foot: thigh, shank and three toes that close around the bolt (left side)."""
    r.stuff = "dragon"
    with r.layer(groove=8, reach=5, ink=4):
        r.stroke("466,528 446,566 448,604 470,640", (24, 37, 27, 13), (26, 40, 30, 16), (80, 82, 78, 78), pattern=scales(13, .30, 7), groove=0)
    for x, y, u in ((446, 640, 436), (468, 642, 466), (490, 640, 495)):
        r.stuff = "dragon"; r.stroke([(470, 630), (x, y), (u, 664), (u + 1, 680)], (9, 9, 8, 6), (12, 14, 13, 9), (80, 92, 92, 74), groove=5, reach=3, pattern=lambda a, s, W: -.16 * np.abs(np.cos(a * .30)) ** 5, ink=3)
        r.stuff = "horn"; r.stroke([(u + 1, 676), (u + 1, 690), (u + 8, 706)], lambda t: 6.2 * (1 - t) ** .7 + .3, lambda t: 9 * (1 - t) ** .5 + .3, (76, 60), groove=3, ink=3)

def tail(r):
    r.stuff = "dragon"
    # The tail comes out below the bolt.
    w = (28, 21, 16, 11, 6); t = "512,600 512,690 486,734 530,784 512,838"; spines(r, t, 1, w, 13, 15, 36, .30, .92); spines(r, t, -1, w, 13, 15, 36, .30, .92)
    r.stroke(t, w, lambda t: key(w, t) * .95, (50, 46, 40, 34, 28), pattern=scales(11, .34, 7), groove=8, fine=22, ink=4); r.stuff = "horn"; r.plate("512,816! 524,836 544,838! 531,856 512,896! 493,856 480,838! 500,836", 15, soft=11, base=30, sharp=True, ink=3); r.stuff = "dragon"

def body(r):
    """Breast and belly, drawn over the roots of the necks."""
    r.stuff = "dragon"
    with r.layer(groove=9, reach=6, ink=4):
        r.blob(512, 505, 66, 86, 122, 90, k=20); r.blob(512, 590, 44, 54, 110, 70, k=20)
        with r.both(): r.stroke("462,528 478,486 506,450", (30, 34, 26), (34, 40, 30), (76, 88, 88), pattern=scales(12, .26, 7), how="join", k=12)
        # Plates down the breast.
        for i in range(9): y = 452 + i * 21; w = (17, 25, 33, 37, 37, 34, 31, 28, 25)[i]; r.plate([(512 - w, y - 11), (512 - w * .4, y - 8), (512, y - 14), (512 + w * .4, y - 8), (512 + w, y - 11), (512 + w * .86, y + 7), (512 + w * .35, y + 12), (512, y + 20), (512 - w * .35, y + 12), (512 - w * .86, y + 7)], 11, soft=8, base=(126, 128, 126, 123, 120, 116, 112, 108, 104)[i], groove=4, k=2, ink=2.5)

def draw(r):
    with r.both(): wing(r)
    tail(r)
    with r.both():
        neck(r, "486,474 446,420 446,350 484,292 494,236 464,190", -1, (34, 30, 27, 25, 23, 22), (56, 62, 64, 62, 62, 62))
        neck(r, "462,500 392,486 330,444 316,386 356,340 358,300 326,274", -1, (34, 32, 29, 26, 24, 22, 21), (62, 68, 68, 66, 64, 62, 60))
    body(r); bolt(r)
    with r.both(): foot(r)
    with r.both():
        with r.at(306, 290, .86, turn=-4):
            with r.layer(lift=48, ink=5): head(r, 22, 2, "14,-40 52,-58 96,-48 126,-18")
        with r.at(450, 186, .80, turn=8):
            with r.layer(lift=56, ink=5): head(r, 24, 1, "14,-40 40,-66 70,-74 96,-104")

import badge as _b
STUFFS = {"dragon": ((.90, .91, .92), .72, .34, 0, 1), "horn": ((.93, .92, .88), .85, .20, 0, .9), "teeth": ((.95, .94, .90), .5, .18, 0, .4), "maw": ((.02, .024, .032), .3, .4, .5, .4), "tongue": ((.16, .18, .22), .8, .35, 0, .6), "wing": ((.20, .23, .28), 1, .36, 0, .9),
          "bolt": ((1.0, .68, .24), 1, .17, 0, .7), "eye": ((1.0, .62, .10), .9, .14, 1, .1), "pupil": ((.01, .01, .012), .2, .2, 1, 0), "rim": ((.72, .75, .80), 1, .24, 0, 1), "field": ((.050, .060, .078), 1, .32, 1, .4)}
AGE = {"patina": (.016, .021, .032)}

def lightning(r):
    """A running line of lightning in the channel of the rim."""
    d = 24
    for leg in _b.run(d, step=13):
        q, a = leg; n = np.stack([-np.sin(np.radians(a)), np.cos(np.radians(a))], 1); p = q + n * (6.0 * (-1.0) ** np.arange(len(q)))[:, None]; near = [_b.free(*c) for c in q]; p = p[near]
        with r.both(): r.carve(p, 2.3, -9, sharp=1.0)
def badge(r, d): r.ground(0, d > -1); _b.rim(r, d, lightning, stud=_b.bosses)
def under(r):
    """Storm clouds, engraved like the lines of a weather chart."""
    X, Y = r.grid(); g = np.random.default_rng(8); n = sum(cv2.resize(g.normal(0, 1, (m, m)).astype(F), (r.n, r.n), interpolation=cv2.INTER_CUBIC) * w for m, w in ((5, 1.0), (10, .55), (19, .22))); return 1.2 * np.abs(np.sin(Y / 9 + 4.2 * n)) ** .7
