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

def head(r, gape=26, seed=0):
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
        for i, x in enumerate((-134, -119, -104, -89, -73, -57, -41)): l = (15, 27, 14, 18, 13, 12, 9)[i]; r.stroke([(x, 2), (x - 2, 6 + l * .6), (x + 5, 8 + l)], lambda t, l=l: (3 + l * .12) * (1 - t) ** .7 + .3, lambda t: 6 * (1 - t) ** .5 + .4, (24, 24), groove=2, reach=1.5, ink=1.5)
        r.stuff = "dragon"
        # Skull, cheek and snout.
        r.blob(2, -12, 50, 34, 56, 40, turn=8, k=14); r.blob(10, 14, 32, 27, 50, 30, turn=-30, k=14)
        r.stroke("-8,-16 -50,-20 -92,-16 -128,-9 -146,-2", (30, 25, 19, 16, 9), (32, 28, 23, 19, 10), (22, 22, 20, 18, 14), k=12, how="join"); r.blob(-134, -14, 15, 11, 42, 16, turn=10, k=8)
        r.stroke("-146,4 -120,6 -88,2 -56,6 -28,14 -2,18", (5, 6, 6, 6, 6, 5), (6, 7, 7, 7, 7, 5), (26, 28, 30, 32, 32, 30), k=4, how="join")                     # upper lip
        r.carve("-150,-2 -120,-1 -88,-6 -56,-2 -30,6", 1.6, 4)
        # Folds of the snarl on the snout.
        for i in range(4): x = -66 - i * 14; r.raise_([(x + 10, -6), (x + 2, -18), (x + 8, -32)], (2, 3.6, 2), (1, 5, 1)); r.carve([(x + 16, -6), (x + 8, -18), (x + 14, -32)], (1.6, 2.2, 1.4), (1, 4.5, 1))
        r.carve("-140,-16 -134,-20 -128,-16", (2, 4, 2), (4, 12, 3), ink=5)                                                   # nostril
        # Eye under a heavy brow that runs out into a horn.
        r.press("-58,-20 -42,-30 -20,-26 -18,-16 -38,-11", 13, soft=7); r.stuff = "eye"; r.blob(-38, -20, 11, 8, 48, 10, turn=6, how="lay", groove=2); r.stuff = "pupil"; r.stroke("-39,-28 -39,-12", (.3, 1.9, .3), (.3, 1.6, .3), 47.5, groove=0); r.stuff = "dragon"
        r.stroke("-60,-13 -42,-10 -20,-14 -12,-20", (1.5, 3, 3, 1.5), (2, 4, 4, 2), 42, groove=2)
        r.stroke("-74,-24 -56,-32 -30,-36 0,-42 28,-50", (3, 7, 8, 8, 5), (4, 10, 11, 10, 6), (44, 50, 50, 46, 40), k=5, how="lay", groove=4, reach=3, ink=3)
        r.carve("-20,2 0,-2 18,6 20,22", (2, 3, 3, 2), (2, 7, 7, 2), ink=3); r.carve("34,-22 26,0 30,24", (2, 3, 2), (2, 6, 2))
        for x, y, q in ((-4, 12, 7), (8, 16, 7), (2, 24, 6), (14, 4, 6), (-12, 20, 5), (18, -14, 7), (6, -18, 6), (20, 16, 5), (16, -28, 6), (0, -26, 5)): r.blob(x, y, q, q * .8, 58 if y < 0 else 54, 6, turn=20, k=2, how="lay", groove=2, reach=1.6)
    # The two great horns.
    r.stuff = "horn"
    r.stroke("12,-40 48,-60 88,-62 128,-92", lambda t: 11 * (1 - t) ** .7 + .6, lambda t: 12 * (1 - t) ** .6 + .6, (44, 42, 26), pattern=rings, groove=5, ink=4)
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
    r.stuff = "wing"; hub = np.array([452, 470.]); tips = [(478, 158), (398, 152), (312, 152), (218, 154), (118, 160), (178, 300), (258, 420)]
    edge = []
    for a, b in zip(tips, tips[1:]): a, b = np.array(a, float), np.array(b, float); m = (a + b) / 2; m = m + (hub - m) * .13; edge += [tuple(a) + (1,), tuple(m) + (0,)]
    edge += [tips[-1] + (1,), (440, 520, 1)]; r.plate(curve(" ".join(f"{x:.1f},{y:.1f}" + ("!" if s else "") for x, y, s in edge), True), 9, soft=12, base=3, groove=0)
    for i, t in enumerate(tips):
        t = np.array(t, float); d = t - hub; n = np.array([-d[1], d[0]]); line = bezier(hub, hub + d * .4 + n * .05, hub + d * .75 + n * .03, t); r.stroke(line, lambda t: 6.5 * (1 - t) ** .6 + 1.2, lambda t: 9 * (1 - t) ** .5 + 1.5, 10, groove=4, reach=4)
        if i < len(tips) - 1:
            e = np.array(tips[i + 1], float) - hub
            for k in (.3, .5, .7): q = d * (1 - k) + e * k; r.carve(bezier(hub + q * .3, hub + q * .55, hub + q * .84), (.8, 1.6, .8), (.5, 2.2, .5))

def bolt(r):
    """The thunderbolt: a ribbed grip, flames and barbed lightning at both ends."""
    r.stuff = "bolt"
    with r.both():
        r.stroke("540,664 574,642 612,636 646,644", lambda t: 9 * flame(.4, .5)(t) + .3, None, (56, 60, 50), strands=3, groove=5, ink=3); r.stroke("540,664 574,686 612,692 642,684", lambda t: 9 * flame(.4, .5)(t) + .3, None, (56, 60, 50), strands=3, groove=5, ink=3)
        r.plate([(536, 656), (584, 652), (578, 664), (630, 654), (626, 640), (684, 664), (626, 690), (630, 674), (560, 682), (566, 670), (536, 674)], 16, soft=9, base=64, sharp=True, groove=6, ink=3)
    r.stroke("456,664 512,664 568,664", (11, 15, 11), (12, 16, 12), 62, groove=6, pattern=lambda a, s, W: -.22 * np.abs(np.cos(a * .22)) ** 8, ink=3)

def foot(r):
    """One foot: thigh, shank and three toes that close around the bolt (left side)."""
    r.stuff = "dragon"
    with r.layer(groove=8, reach=5, ink=4):
        r.blob(452, 572, 34, 50, 118, 46, turn=24, k=10); r.stroke("440,594 452,620 470,640", (22, 15, 13), (24, 18, 15), (84, 82, 84), how="join", k=10)
        for x, y, q in ((444, 552, 9), (458, 560, 9), (440, 570, 9), (454, 578, 9), (466, 574, 8), (446, 592, 8), (460, 596, 8), (434, 588, 7), (470, 592, 7), (452, 540, 8), (464, 546, 7)): r.blob(x, y, q, q * 1.05, 123 - abs(x - 452) * .5, 9, k=2, how="lay", groove=3, reach=2)
    for x, y, u in ((452, 642, 440), (470, 644, 468), (488, 642, 494)):
        r.stuff = "dragon"; r.stroke([(470, 632), (x, y), (u, 664), (u + 1, 678)], (9, 8.5, 7.5, 6), (12, 13, 12, 9), (78, 88, 88, 72), groove=5, reach=3, pattern=lambda a, s, W: -.16 * np.abs(np.cos(a * .30)) ** 5, ink=3)
        r.stuff = "horn"; r.stroke([(u + 1, 674), (u + 1, 688), (u + 7, 702)], lambda t: 5.6 * (1 - t) ** .7 + .3, lambda t: 9 * (1 - t) ** .5 + .3, (74, 60), groove=3, ink=3)

def body(r):
    r.stuff = "dragon"
    # The tail comes out below the bolt.
    tail = "512,600 512,690 494,738 520,790 512,842"; w = (30, 22, 17, 12, 5); spines(r, "512,690 494,738 520,790 512,836", 1, (20, 16, 12, 5), 7, 13, 48); spines(r, "512,690 494,738 520,790 512,836", -1, (20, 16, 12, 5), 7, 13, 48)
    r.stroke(tail, w, lambda t: key(w, t) * .95, (50, 46, 40, 34, 28), pattern=scales(11, .34, 7), groove=8, fine=22, ink=4); r.stuff = "horn"; r.plate("512,824! 530,846 512,882! 494,846", 13, soft=10, base=30, sharp=True, ink=3); r.stuff = "dragon"
    with r.layer(groove=9, reach=6, ink=4):
        r.blob(512, 500, 70, 84, 128, 90, k=20); r.blob(512, 580, 46, 60, 116, 70, k=20)
        with r.both(): r.blob(468, 470, 34, 44, 118, 60, turn=-24, k=16)
        # Plates down the breast.
        for i in range(10): y = 436 + i * 20; w = 34 - abs(i - 3) * 2.2; r.plate([(512 - w, y - 9), (512, y - 14), (512 + w, y - 9), (512 + w * .82, y + 7), (512, y + 17), (512 - w * .82, y + 7)], 11, soft=9, base=125 - max(0, i - 4) * 4.5 - (3 - i if i < 3 else 0) * 5, groove=4, k=2, ink=2.5)

def draw(r):
    with r.both(): wing(r)
    body(r)
    with r.both():
        neck(r, "486,474 446,420 446,350 484,292 494,236 466,196", -1, (34, 30, 27, 25, 23, 22), (66, 72, 74, 74, 76, 78))
        neck(r, "462,500 392,482 332,440 322,382 364,336 360,292 330,268", -1, (34, 32, 29, 26, 24, 22, 21), (72, 80, 82, 82, 84, 84, 84))
    bolt(r)
    with r.both(): foot(r)
    with r.both():
        with r.at(452, 196, .80, turn=10):
            with r.layer(lift=66, ink=5): head(r, 30, 1)
        with r.at(312, 282, .86, turn=-6):
            with r.layer(lift=70, ink=5): head(r, 24, 2)
