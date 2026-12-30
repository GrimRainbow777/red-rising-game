"""The Rising: a cruel helmet with a wild crown of long spikes like a sun that comes up, and the slingBlade of the mines around it. No triangle and no rim: people forge it in secret from scrap."""
from relief import *

C = (512, 452)                                                                                              # where all rays come from
FIRES = 7
STEPS = 12                                                                                                  # the rays run from red heat to bare steel in so many steps

def out(a, q): return np.array([C[0] + math.sin(math.radians(a)) * q, C[1] - math.cos(math.radians(a)) * q])
def rivet(r, x, y, size=7, high=8, stuff="rivet"):
    """A rivet that was driven by hand: a flat head that sits on whatever is there."""
    if r.H.size == 1: return
    old, r.stuff = r.stuff, stuff
    for m, z in r.frames:
        i, j = np.clip((r._map(m, np.array([[x, y]], float))[0] * r.k).astype(int), 0, r.n - 1); top = max(0, float(r.H[j, i])) / z; frames, r.frames = r.frames, [(m, z)]
        r.blob(x, y, size, size, top + high * .7, high, how="lay", groove=3.5, reach=2.4, power=2.6); r.frames = frames
    r.stuff = old

# ------------------------------------------------------------------ the crown

def ray(r, a, far, w, base, bend=0, near=96, broken=False):
    """One spike: a forged blade with a sharp back. a: degrees from straight up, far: how far its tip is from C, bend: nobody straightened it."""
    u = out(a, 1) - C; n = np.array([-u[1], u[0]]); p, q = out(a, near), out(a, far); line = bezier(p, (p + q) / 2 + n * bend, q, n=20); t = np.linspace(0, 1, 20)[:, None]; r.stuff = "ray"
    wide = w * (1 - t) ** .86 + .4 if not broken else w * (1 - .55 * t); side = [line + n * wide, (line - n * wide)[::-1]]
    if broken: side.insert(1, np.array([q + n * w * .42 - u * 4, q + n * w * .2 + u * 13, q + n * w * .04 - u * 9, q - n * w * .2 + u * 7, q - n * w * .42 - u * 12]))      # snapped off
    r.plate(np.vstack(side), w * 1.35, soft=w * 1.02, sharp=True, base=base, groove=9, reach=5, steep=3, ink=4)

#        angle, tip, half width, height, bend
BACK = [(-105, 366, 16, 26, 6), (-88, 456, 18, 30, -6), (-71, 424, 17, 28, 4), (-54, 486, 19, 32, -6), (-38, 420, 17, 28, 5), (-23, 462, 19, 32, -4), (-8, 408, 17, 28, 0),
        (9, 432, 17, 28, 5), (24, 460, 19, 32, 4), (40, 414, 17, 28, -5), (56, 474, 19, 32, 5), (72, 412, 17, 28, -4), (88, 330, 16, 26, 3)]
MID = [(-96, 298, 22, 50, 0), (-79, 352, 24, 56, 4), (-46, 376, 25, 62, 3), (-30, 338, 25, 66, 3), (-15, 366, 25, 70, -3), (16, 356, 25, 70, 3), (32, 384, 25, 66, -2), (48, 262, 25, 62, 0), (79, 322, 23, 56, 0)]
#        place on the ring in degrees, length, half width, how far it leans away from its place
FRONT = [(-78, 132, 21, 4), (-52, 176, 24, 2), (-26, 128, 23, -3), (0, 334, 28, 0), (25, 158, 24, 3), (50, 122, 23, -2), (77, 158, 21, 0)]
def on_ring(a): return np.array([512 + 184 * math.sin(math.radians(a)), 482 - 132 * math.cos(math.radians(a))])

def crown(r):
    for i, (a, far, w, base, bend) in enumerate(BACK + MID): ray(r, a, far, w, base, bend, broken=(a == 48))

def ring(r):
    """The ring of the crown, bent from a strip of iron. The front spikes grow out of it, each held by a bolt."""
    for a, far, w, lean in sorted(FRONT, key=lambda f: -abs(f[0])):
        p = on_ring(a); d = math.radians(a * .86 + lean); u = np.array([math.sin(d), -math.cos(d)]); n = np.array([-u[1], u[0]]); e = 1 - abs(a) / 170; r.stuff = "ray"
        side = lambda s: [p + s * n * w * .8 - u * 12, p + u * 26 + s * n * w * 1.06, p + u * far * .52 + s * n * w * .56]
        r.plate(np.array(side(1) + [p + u * far] + side(-1)[::-1]), w * 1.15, soft=w * 1.02, sharp=True, base=112 * e, groove=10, reach=6, steep=3.5, ink=4)
    r.stuff = "iron"; line = np.array([on_ring(a) for a in np.linspace(-88, 88, 60)]); r.stroke(line, (17, 20, 21, 20, 17), (12, 14, 15, 14, 12), (74, 118, 134, 118, 74), ridge=.1, groove=9, reach=6, steep=5, ink=4)
    r.carve(line + (0, -11), 1.8, 4); r.carve(line + (0, 11), 1.8, 4)
    for a, *_ in FRONT: rivet(r, *on_ring(a), 8.5, 10)
    for a in (-90 + 13, -65, -39, -13, 13, 38, 64)[1:]: rivet(r, *on_ring(a), 4.5, 6)

# ------------------------------------------------------------------ the slingBlade

BLADE = curve("296,846 340,822 404,832 500,884 622,908 748,870 854,776 918,650 934,520 898,396", fine=24)
WIDE = (17, 24, 33, 41, 46, 48, 46, 40, 28, .5)
_g = np.gradient(BLADE, axis=0); _g /= np.hypot(_g[:, 0], _g[:, 1])[:, None]; NORMAL = np.stack([_g[:, 1], -_g[:, 0]], 1); ALONG = np.linspace(0, 1, len(BLADE)); HALF = key(WIDE, ALONG)[:, None]
def on_blade(t, s): i = int(round(t * (len(BLADE) - 1))); return BLADE[i] + NORMAL[i] * HALF[i] * s                      # s: 1 the edge, -1 the back
def along(s, a=0., b=1.): i, j = int(a * (len(BLADE) - 1)), int(b * (len(BLADE) - 1)) + 1; return (BLADE + NORMAL * HALF * s)[i:j]

def blade(r):
    """The slingBlade: a question mark of steel that holds the helmet. Its edge is on the inside."""
    r.stuff = "iron"; r.stroke(BLADE, WIDE, (12, 18, 22, 26, 28, 28, 27, 24, 17, 1), 40, ridge=.9, lean=.35, groove=0, steep=4, ink=4)
    edge = np.vstack([along(.33, .13), along(1.15, .13)[::-1]]); r.tint(edge, "bare")
    r.carve(along(.33, .13, .97), 1.6, 3.5); r.carve(along(-.36, .34, .84), lambda t: 3.4 * np.sin(np.pi * np.clip(t, .02, .98)) ** .4, 5); r.tint(np.vstack([along(-.30, .34, .84), along(-.42, .34, .84)[::-1]]), "heat")       # the groove that glows when it burns a wound shut
    for t, deep in ((.31, 7), (.47, 5), (.505, 9), (.70, 6), (.83, 5)):                                       # nicks in the edge
        a, b = on_blade(t, 1.06), on_blade(t + .004, 1.0 - deep / 40); r.carve(np.array([a, b]), (4.5, 1.5), (16, 6), sharp=.7)
    for i, t in enumerate((.225, .262, .296)): o = np.linspace(0, math.tau, 18)[:-1]; q = on_blade(t, -.02) + (8.5 - i) * np.stack([np.cos(o), np.sin(o)], 1); r.press(q, 0, soft=2.5, floor=34, stuff="dark"); r.carve(q, 1.8, -3, closed=True)
    for t in (.10, .155): rivet(r, *on_blade(t, -.05), 7.5, 8)

def grip(r):
    """The haft: wrapped in strips of red cloth, a bolt where the blade folds, an iron knob."""
    a, b = np.array([292., 850.]), np.array([96., 972.]); d = (b - a) / np.hypot(*(b - a)); n = np.array([-d[1], d[0]]); long = np.hypot(*(b - a)); r.stuff = "iron"
    r.stroke(np.array([a, b]), 17, 22, 40, groove=6, steep=4, ink=4); r.stuff = "cloth"; m = 11
    for i in range(m):
        p = a + d * (30 + (long - 56) * i / (m - 1)); s = 21.5 + 1.8 * math.sin(i * 2.3); e = 9 + 1.5 * math.sin(i * 1.7)
        r.stroke(bezier(p + n * s - d * e, p - d * 1.5, p - n * s + d * e, n=8), 15, (6, 8, 6), (48, 63, 48), k=2, groove=4, reach=2.4, strands=5, depth=.5, steep=2.5, ink=None)
    for line, w, h in (("150,948 158,968 150,990 164,1012", (9, 11, 10, 7), 44), ("136,956 128,976 134,994 122,1010", (8, 10, 9, 5), 50)): r.stroke(line, w, (5, 7, 6, 4), h, strands=4, depth=.3, groove=4, steep=3, ink=None)        # the torn end of the strip
    r.stuff = "iron"; r.blob(*b, 26, 26, 78, 34, how="lay", groove=7, reach=4, ink=4); r.stroke(np.array([a + d * (long - 32) + n * 24, a + d * (long - 32) - n * 24]), 7, 9, 58, groove=5, ink=3)
    r.stroke(np.array([a + d * 22 + n * 25, a + d * 22 - n * 25]), 8, 10, 58, groove=5, ink=3)
    x, y = 305, 843; r.blob(x, y, 31, 31, 74, 26, how="lay", groove=7, reach=4, power=2.4, ink=4)
    h = [(x + 18 * math.cos(q + .3), y + 18 * math.sin(q + .3)) for q in np.arange(6) * math.tau / 6]; r.plate(np.array(h), 12, soft=6, sharp=True, base=72, groove=5, reach=3); r.blob(x, y, 8, 8, 92, 8, how="lay", groove=4, reach=2)

# ------------------------------------------------------------------ the helmet

def lames(r):
    """The guard of the neck: three bands that lie over each other like the tail of a crab and end in sharp corners."""
    r.stuff = "iron"
    with r.both():
        for i, (y, x, e, v) in enumerate(((676, 706, 712, 796), (588, 726, 736, 702), (478, 712, 744, 618))):
            r.plate(f"600,{y}! 690,{y - 6} {x},{y + 14}! {x + 8},{y + 60} {e},{v}! 706,{v - 4} 680,{v + 12} 600,{v + 20}!", 22, soft=20, base=30 + 14 * i, groove=9, reach=6, ink=4)
            r.carve(f"{e - 9},{v - 11} 706,{v - 15} 680,{v + 1}", 2.2, 4); rivet(r, e - 19, v - 28, 6, 7)

def chain(r):
    """What is left of a chain. The last link is torn open."""
    r.stuff = "iron"; at = [(309, 884, 4), (316, 915, -16), (331, 944, -34), (353, 967, -50), (377, 988, -30)]; o = np.linspace(0, math.tau, 40)
    for i, (x, y, turn) in enumerate(at):
        with r.at(x, y, .74, turn=turn):
            if i % 2: r.stroke([(0, -30), (0, 30)], 8, 11, 40 + i, groove=5, ink=3, k=2)                     # seen from the side
            elif i < 4: r.stroke(np.stack([16 * np.sin(o), -29 * np.cos(o)], 1), 7, 12, 40 + i, groove=5, ink=3)
            else: r.stroke(np.stack([16 * np.sin(o), -29 * np.cos(o)], 1)[3:27], 7, 12, 46, groove=5, ink=3)

CHEEK = "532,584! 600,556 660,518! 672,470 708,440! 712,612 684,712 624,784 554,858! 531,806! 534,690"
EYE = "534,540! 600,506 670,468! 662,508 612,544 538,577!"
BROW = "512,522 560,512 630,480 698,442 752,384", (24, 26, 24, 20, .5)
NOSE = "512,372 512,470 512,580 512,716", (12, 21, 27, 1)
def slot(i): w = 62 - i * 13; p = np.array([574 + i * 2, 672. + i * 33]); return np.array([p, p + (w, -20), p + (w + 2, -10), p + (4, 11)])
def dome(r): r.stuff = "paint"; r.blob(512, 470, 188, 172, 146, 96, k=20, how="lay", power=2.3, ink=5); r.press(np.array([(332, 508), (692, 508), (692, 680), (332, 680)]), 0, soft=3, floor=30)

def face(r):
    """Two cheeks, a brow like a frown, the guard of the nose. No mouth, no nose: nobody can say who is in it."""
    r.stuff = "paint"
    with r.layer(groove=12, reach=8, ink=5):
        r.plate("512,500 640,480 700,470! 706,600 676,712 562,806! 512,776! 462,806! 348,712 318,600 324,470! 384,480", 80, soft=90, base=52, how="join")
        with r.both():
            r.plate(CHEEK, 42, soft=36, base=104, groove=8, reach=5)     # the cheek
        r.press("500,600! 524,600! 530,800! 512,790! 494,800!", 0, soft=6, floor=20, stuff="dark", ink=True)
        with r.both(): r.press(EYE, 0, soft=4, floor=70, stuff="eye")
    r.stuff = "iron"
    with r.both():
        # The brow: one thick bar that runs from the nose to the temple, cuts across the eyes and ends in a spur.
        r.stroke(*BROW, (22, 28, 28, 24, 2), (150, 150, 140, 118, 84), ridge=.75, lean=-.25, groove=11, reach=7, steep=3.5, ink=4)
        # A bead along the front edge of the cheek, a hem along the jaw.
        r.stroke("537,604 541,690 539,796 553,844", (5, 7, 7, 3), (7, 9, 9, 4), (140, 142, 134, 116), groove=5, ink=3)
        r.stroke("708,524 708,612 680,708 620,782 561,848", (4, 7, 8, 8, 3), (6, 9, 10, 9, 4), (124, 122, 120, 118, 112), groove=5, ink=3)
        for x, y in ((690, 576), (686, 634), (664, 692), (624, 744), (584, 796)): rivet(r, x - 6, y - 2, 5.5, 7)
        for x, y in ((566, 505), (626, 478), (684, 444)): rivet(r, x, y, 6.5, 8)
    for e in (1, -1):
        for i in range(3):                                                                                  # where the breath goes out
            q = slot(i); q[:, 0] = 512 + e * (q[:, 0] - 512); r.press(q, 26, soft=4, stuff="dark"); r.raise_(q[:2] + (0, -5), 3.4, 7); r.raise_(q[2:] + (0, 5), 2.4, 3)
    r.stroke(*NOSE, (14, 26, 30, 6), (150, 164, 160, 128), ridge=1, groove=8, reach=5, ink=4)                          # the guard of the nose, a spear that points down
    for y in (488, 530): rivet(r, 512, y, 7, 8)

def patch(r):
    """What makes it one of a kind: a crack that somebody closed with a scrap of iron, and a count scratched into the other cheek."""
    r.carve("374,560 392,580 386,606 402,640 394,668", (1, 2.6, 2.6, 2, 1), (4, 9, 9, 8, 2), sharp=.5)
    r.stuff = "iron"; r.plate([(356, 594), (424, 582), (433, 626), (363, 642)], 9, soft=4, sharp=True, base=143, groove=5, reach=3)
    for x, y in ((366, 603), (415, 594), (423, 618), (371, 631)): rivet(r, x, y, 4.6, 6)
    for i in range(4): r.carve(np.array([(612 + i * 13, 600 - i * 3), (609 + i * 13, 636 - i * 3)]), 1.8, 5, sharp=.6)
    r.carve(np.array([(600, 631), (664, 600)]), 1.8, 5, sharp=.6)

def scars(r):
    """It has been worn. Three deep cuts run from the forehead over the brow into the cheek, many small ones everywhere."""
    for dx, a, b, w in ((0, 398, 572, 2.6), (19, 386, 584, 3.4), (39, 406, 562, 2.4)):
        q = bezier((566 + dx, a), (588 + dx, (a + b) / 2 - 20), (626 + dx, b), n=14); r.carve(q, lambda t, w=w: w * np.sin(np.pi * np.clip(t, .02, .98)) ** .6 + .2, 9, sharp=.6); r.carve(q + (3.4, 1), lambda t: 1.6 * np.sin(np.pi * t) + .2, -3)
    g = np.random.default_rng(14); names = [r._id(x) for x in ("iron", "paint", "ray")]; m = 0
    while m < 90:
        x, y = g.uniform(60, 980), g.uniform(60, 960); a = g.normal(-.9, .5) + math.pi * (g.random() < .2); l = g.uniform(8, 30); q = np.array([(x, y), (x + math.cos(a) * l * .5 + g.normal(0, 1), y + math.sin(a) * l * .5 + g.normal(0, 1)), (x + math.cos(a) * l, y + math.sin(a) * l)]); i = np.clip((q * r.k).astype(int), 0, r.n - 1)
        if not all(r.S[v, u] in names for u, v in i): continue
        r.carve(q, lambda t: .9 * np.sin(np.pi * t) + .2, 1.8 + g.random() * 1.6, sharp=.5); m += 1

# ------------------------------------------------------------------ the surface

def cloud(r, seed, sizes=((9, .5), (28, .4), (90, .35), (260, .3))):
    g = np.random.default_rng(seed); return sum(cv2.resize(g.normal(0, 1, (m, m)).astype(F), (r.n, r.n), interpolation=cv2.INTER_CUBIC) * w for m, w in sizes)
def hammer(r, where, step=30, round_=70, seed=4):
    """Hammer marks: flat hollows side by side with soft ridges between them."""
    g = np.random.default_rng(seed); n = r.n; m = int(1024 / step) + 2; c = (np.stack(np.meshgrid(np.arange(m), np.arange(m)), -1).reshape(-1, 2) + g.uniform(-.36, .36, (m * m, 2))) * step * r.k; seeds = np.ones((n, n), np.uint8)
    c = c.astype(int); c = c[(c >= 0).all(1) & (c < n).all(1)]; seeds[c[:, 1], c[:, 0]] = 0; d = cv2.distanceTransform(seeds, cv2.DIST_L2, 5) / r.k; low = cv2.GaussianBlur(np.minimum(d * d / (2 * round_), 4), (0, 0), 1.6 * r.k)
    r.H = np.where(where, r.H + low - 1.4, r.H).astype(F)

def _across():
    """The direction across the slingBlade, for every point the one of the nearest piece."""
    c = np.linspace(0, 1024, 257, dtype=F); X, Y = np.meshgrid(c, c); near = np.full(X.shape, 1e18, F); U, V = np.zeros_like(X), np.zeros_like(X)
    for (x, y), (u, v) in zip(BLADE[::6], NORMAL[::6]): q = (X - x) ** 2 + (Y - y) ** 2; m = q < near; near[m] = q[m]; U[m] = u + .35 * v; V[m] = v - .35 * u
    return U, V

def age(r):
    """Wear, rust and the light along every edge. The worn edges are what draws the sign on black."""
    solid = r.H > 0; is_ = lambda *n: np.isin(r.S, [r._id(x) for x in n]) & solid
    soft = cv2.GaussianBlur(is_("iron", "paint").astype(F), (0, 0), 3 * r.k); hammer(r, is_("iron") & (soft > .8)); hammer(r, is_("paint") & (soft > .8), 34, 125); hammer(r, is_("ray"), 24, 170, 9)
    X, Y = r.grid(); u, v = (cv2.resize(cv2.GaussianBlur(a, (0, 0), 12), (r.n, r.n)) for a in _across()); r.comb((u, v), .13, cv2.GaussianBlur(is_("bare").astype(F), (0, 0), r.k), length=22, grain=1.6)     # the marks of the grindstone
    pits = cloud(r, 33, ((150, .5), (320, .5))); r.H += pits * sum(cv2.GaussianBlur(is_(n).astype(F), (0, 0), 1.5 * r.k) * a for n, a in (("iron", .25), ("paint", .17), ("ray", .13), ("cloth", .3)))       # raw metal is never quite even
    H = np.maximum(r.H, 0); edge = sum((H - cv2.GaussianBlur(H, (0, 0), s * r.k)) / s for s in (2, 4)); a, b = cloud(r, 7), cloud(r, 21); d = cv2.distanceTransform(solid.astype(np.uint8), cv2.DIST_L2, 5) / r.k
    iron, paint, bars = is_("iron", "rivet"), is_("paint"), is_("ray")
    soot = np.clip((Y - 560) / 420, -.5, .6) + .62 * cloud(r, 51, ((7, .7), (22, .5), (70, .35), (200, .2))); r.S[paint & (soot > .10)] = r._id("paint1"); r.S[paint & (soot > .42)] = r._id("paint2")
    g = np.random.default_rng(3)                                                                            # rust that ran down from the bolts and the slots
    for x, y in [(512 + e * x, y) for e in (-1, 1) for x, y in ((52, 520), (112, 494), (178, 592), (174, 650), (152, 706), (108, 760), (70, 690), (96, 680), (116, 672), (74, 724), (100, 714), (78, 754), (92, 416), (40, 398), (140, 440))] + [(368, 646), (392, 642), (424, 632)]:
        l, w = g.uniform(22, 62), g.uniform(2.2, 5); t = np.linspace(0, 1, 9)[:, None]; m = np.hstack([x + np.cumsum(g.normal(0, .7, (9, 1)), 0), y + t * l]); v = np.hstack([w * (1 - t) ** .7 * g.uniform(.6, 1.2, (9, 1)), 0 * t]); mask = cv2.fillPoly(np.zeros((r.n, r.n), np.uint8), [(np.vstack([m - v, (m + v)[::-1]]) * r.k).astype(np.int32)], 1); r.S[paint & (mask > 0)] = r._id("drip")
    r.S[paint & ((edge > .54 + .22 * a) | (a + .5 * b + .25 * np.clip((Y - 640) / 200, 0, 1) > .84))] = r._id("iron"); r.S[iron & (b + a * .4 > .72) & (edge < .4)] = r._id("rust")
    r.S[(iron | paint) & (edge > .78 + .2 * b)] = r._id("bare"); r.S[solid & (d < 2.6 + .8 * a) & ~is_("cloth", "dark", "eye")] = r._id("bare")
    q = np.hypot(X - C[0], Y - C[1]) + 16 * b; step = np.clip((q - 130) / 190 * STEPS, 0, STEPS - 1).astype(int)
    hole = is_("eye"); w = cv2.distanceTransform(hole.astype(np.uint8), cv2.DIST_L2, 5) / r.k; heat = np.clip(w / 7.5, 0, 1) * (1.12 - .85 * np.clip((np.abs(X - 512) - 40) / 125, 0, 1) ** 1.6) + .16 * b
    for i in range(FIRES): r.S[hole & (np.clip(heat * FIRES, 0, FIRES - 1).astype(int) == i)] = r._id(f"fire{i}")
    for i in range(STEPS): r.S[bars & (step == i)] = r._id(f"ray{i}")

def draw(r):
    crown(r); chain(r); blade(r); grip(r); lames(r); dome(r); ring(r); face(r); patch(r)
    scars(r); age(r)

def mark(r):
    """The sign in one color, the way it is painted on a wall: spikes, helmet, slingBlade, every part cut free."""
    crown(r); lames(r); r.stroke(BLADE, WIDE, 1, ink=7); r.cut(along(.30, .10, .97), (2, 4, 4, 1))
    for t in (.31, .505, .70): r.hole(np.array([on_blade(t - .012, 1.1), on_blade(t + .012, 1.1), on_blade(t + .002, .62)]))
    a, b = np.array([292., 850.]), np.array([84., 980.]); d = (b - a) / np.hypot(*(b - a)); n = np.array([-d[1], d[0]]); r.line(np.array([a, b]), 23, 0)
    for i in range(6): p = a + d * (46 + i * 30); r.cut(np.array([p + n * 30 - d * 11, p - n * 30 + d * 11]), 3.4)
    r.blob(88, 977, 30, 30, 1, ink=6); r.blob(305, 843, 35, 35, 1, ink=6); r.hole([(305 + 13 * math.cos(q), 843 + 13 * math.sin(q)) for q in np.arange(6) * math.tau / 6])
    r.shape([on_ring(q) for q in np.linspace(-92, 92, 40)] + [(690, 640), (334, 640)], 7); ring(r)
    for q, *_ in FRONT: x, y = on_ring(q); r.hole([(x + 6.5 * math.cos(o), y + 6.5 * math.sin(o)) for o in np.linspace(0, 6.28, 14, endpoint=False)])
    with r.both(): r.shape(CHEEK, 7)
    r.hole("497,560! 527,560! 531,812! 512,800! 493,812!")
    with r.both(): r.hole("524,520! 600,486 690,440! 676,520 616,562 524,604!"); r.line(*BROW, 7); [r.hole(slot(i)) for i in range(3)]
    r.line(*NOSE, 7)

def small(r):
    """For 16 to 40 pixels: seven spikes, the helmet with its two slits, the hook of the slingBlade."""
    for a, far, w in ((-82, 470, 50), (-55, 500, 56), (-28, 450, 56), (28, 450, 56), (55, 500, 56), (82, 430, 50), (0, 540, 64)):
        p, q, u = out(a, 150), out(a, far), out(a, 1) - C; n = np.array([-u[1], u[0]]); r.shape(np.array([p + n * w, p + (q - p) * .25 + n * w, q, p + (q - p) * .25 - n * w, p - n * w]), 16)
    p = curve("250,880 330,850 440,900 580,950 760,920 890,800 950,640 930,440", fine=14); r.line(p, (30, 44, 56, 62, 60, 48, 1), 0); r.line([(270, 872), (70, 990)], 40, 0)
    r.shape("512,250! 640,276 722,380! 734,560 716,720 590,870! 512,800! 434,870! 308,720 290,560 302,380! 384,276", 20)
    r.hole("512,560! 700,452! 690,548 650,590 546,650! 546,900! 478,900! 478,650! 374,590 334,548 324,452!")

def blend(*c): return lambda t: tuple(float(np.interp(t, np.linspace(0, 1, len(c)), [x[i] for x in c])) for i in range(3))
_heat = blend((.62, .030, .008), (.56, .060, .020), (.46, .17, .10), (.52, .44, .40), (.62, .62, .63), (.68, .69, .72))
STUFFS = {"iron": ((.165, .158, .155), 1, .38, 0, .9), "rivet": ((.36, .35, .34), 1, .30, 0, .8), "paint": ((.40, .012, .010), .9, .37, .1, 1.15), "paint1": ((.25, .008, .007), .85, .44, .05, 1.2), "paint2": ((.135, .006, .005), .8, .52, 0, 1.2), "drip": ((.105, .026, .010), .6, .58, 0, 1), "rust": ((.23, .060, .020), .4, .62, 0, .7), "bare": ((.74, .75, .77), 1, .20, 0, .25), "heat": ((.50, .05, .015), .3, .5, 0, .3),
          "cloth": ((.23, .007, .007), .85, .52, 0, 1.3), "dark": ((.004, .003, .003), 0, .8, 0, 0), "ray": ((.6, .6, .6), 1, .28, 0, .8), "void": ((.004, .004, .005), 0, .9, 0, 0),
          **{f"ray{i}": (_heat(i / (STEPS - 1)), 1, .27, 0, .8) for i in range(STEPS)}}
_fire = blend((.10, .006, .0), (.55, .035, .004), (1.3, .14, .012), (2.2, .42, .04), (3.2, 1.0, .12), (4.2, 2.2, .5))
STUFFS.update({f"fire{i}": ((.05, .01, .004), 0, .6, 0, 0) for i in range(FIRES)}); GLOW = {f"fire{i}": (_fire(i / (FIRES - 1)), .16) for i in range(FIRES)}
GLOW.update({f"ray{i}": ((.17 * (1 - i / 5) ** 1.6, .013 * (1 - i / 5) ** 1.8, .001), .35) for i in range(5)})                        # the crown still holds the heat of the forge
AGE = dict(patina=(.10, .020, .008))
LIGHT = 1.6
def badge(r, d): d[:] = -99; r.ground(0, stuff="void")
def under(r): return 0.0
