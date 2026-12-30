"""The Rising: a cruel helmet with a wild crown of long spikes like a sun that comes up, and the slingBlade of the mines around it. No triangle and no rim: people forge it in secret from scrap."""
from relief import *

C = (512, 452)                                                                                              # where all rays come from
STEPS = 12                                                                                                  # the rays run from red heat to bare steel in so many steps

def out(a, q): return np.array([C[0] + math.sin(math.radians(a)) * q, C[1] - math.cos(math.radians(a)) * q])
def rivet(r, x, y, size=7, high=8, stuff="rivet"):
    """A rivet that was driven by hand: a flat head that sits on whatever is there."""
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
FRONT = [(-78, 132, 21, 4), (-52, 176, 24, 2), (-26, 128, 23, -3), (0, 352, 28, 0), (25, 158, 24, 3), (50, 122, 23, -2), (77, 158, 21, 0)]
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
    r.carve(along(.33, .13, .97), 1.6, 3.5); r.carve(along(-.36, .2, .84), lambda t: 3.4 * np.sin(np.pi * np.clip(t, .02, .98)) ** .4, 5); r.tint(np.vstack([along(-.30, .2, .84), along(-.42, .2, .84)[::-1]]), "heat")       # the groove that glows when it burns a wound shut
    for t, deep in ((.31, 7), (.47, 5), (.505, 9), (.70, 6), (.83, 5)):                                       # nicks in the edge
        a, b = on_blade(t, 1.06), on_blade(t + .004, 1.0 - deep / 40); r.carve(np.array([a, b]), (4.5, 1.5), (16, 6), sharp=.7)
    for t in (.10, .155): rivet(r, *on_blade(t, -.05), 7.5, 8)

def grip(r):
    """The haft: wrapped in strips of red cloth, a bolt where the blade folds, an iron knob."""
    a, b = np.array([292., 850.]), np.array([96., 972.]); d = (b - a) / np.hypot(*(b - a)); n = np.array([-d[1], d[0]]); long = np.hypot(*(b - a)); r.stuff = "iron"
    r.stroke(np.array([a, b]), 17, 22, 40, groove=6, steep=4, ink=4); r.stuff = "cloth"; m = 11
    for i in range(m):
        p = a + d * (30 + (long - 56) * i / (m - 1)); s = 21.5 + 1.8 * math.sin(i * 2.3); e = 9 + 1.5 * math.sin(i * 1.7)
        r.stroke(bezier(p + n * s - d * e, p - d * 1.5, p - n * s + d * e, n=8), 15, (6, 8, 6), (48, 63, 48), k=2, groove=4, reach=2.4, strands=5, depth=.22, steep=2.5, ink=None)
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

def dome(r): r.stuff = "paint"; r.blob(512, 470, 188, 172, 146, 96, k=20, how="lay", power=2.3, ink=5); r.press(np.array([(300, 508), (724, 508), (724, 680), (300, 680)]), 0, soft=3, floor=30)

def face(r):
    """Two cheeks, a brow like a frown, the guard of the nose. No mouth, no nose: nobody can say who is in it."""
    r.stuff = "paint"
    with r.layer(groove=12, reach=8, ink=5):
        r.plate("512,500 640,480 700,470! 706,600 676,712 562,806! 512,776! 462,806! 348,712 318,600 324,470! 384,480", 80, soft=90, base=52, how="join")
        with r.both():
            r.plate("532,584! 600,556 660,518! 672,470 708,440! 712,612 684,712 624,784 554,858! 531,806! 534,690", 42, soft=36, base=104, groove=8, reach=5)     # the cheek
        r.press("500,600! 524,600! 530,800! 512,790! 494,800!", 0, soft=6, floor=20, stuff="dark", ink=True)
        with r.both(): r.press("534,532! 600,496 668,462! 664,514 612,549 538,581!", 0, soft=4, floor=70, stuff="eye", ink=True); r.tint("546,540! 600,510 652,486! 650,514 606,540 550,566!", "fire")
    r.stuff = "iron"
    with r.both():
        # The brow: one thick bar that runs from the nose to the temple, cuts across the eyes and ends in a spur.
        r.stroke("512,522 560,512 630,480 698,442 752,384", (24, 26, 24, 20, .5), (22, 28, 28, 24, 2), (150, 150, 140, 118, 84), ridge=.75, lean=-.25, groove=11, reach=7, steep=3.5, ink=4)
        # A bead along the front edge of the cheek, a hem along the jaw.
        r.stroke("537,604 541,690 539,796 553,844", (5, 7, 7, 3), (7, 9, 9, 4), (140, 142, 134, 116), groove=5, ink=3)
        r.stroke("708,524 708,612 680,708 620,782 561,848", (4, 7, 8, 8, 3), (6, 9, 10, 9, 4), (124, 122, 120, 118, 112), groove=5, ink=3)
        for x, y in ((690, 576), (686, 634), (664, 692), (624, 744), (584, 796)): rivet(r, x - 6, y - 2, 5.5, 7)
        for x, y in ((566, 505), (626, 478), (684, 444)): rivet(r, x, y, 6.5, 8)
    for e in (1, -1):
        for i in range(3):                                                                                  # where the breath goes out
            w = 62 - i * 13; p = np.array([574 + i * 2, 672. + i * 33]); q = np.array([p, p + (w, -20), p + (w + 2, -10), p + (4, 11)]); q[:, 0] = 512 + e * (q[:, 0] - 512); r.press(q, 26, soft=4, stuff="dark", ink=True)
    r.stroke("512,372 512,470 512,580 512,716", (12, 21, 27, 1), (14, 26, 30, 6), (150, 164, 160, 128), ridge=1, groove=8, reach=5, ink=4)                          # the guard of the nose, a spear that points down
    for y in (488, 530): rivet(r, 512, y, 7, 8)

def patch(r):
    """What makes it one of a kind: a crack that somebody closed with a scrap of iron, and a count scratched into the other cheek."""
    r.carve("374,560 392,580 386,606 402,640 394,668", (1, 2.6, 2.6, 2, 1), (4, 9, 9, 8, 2), sharp=.5)
    r.stuff = "iron"; r.plate([(356, 594), (424, 582), (433, 626), (363, 642)], 9, soft=4, sharp=True, base=143, groove=5, reach=3)
    for x, y in ((366, 603), (415, 594), (423, 618), (371, 631)): rivet(r, x, y, 4.6, 6)
    for i in range(4): r.carve(np.array([(616 + i * 13, 592 - i * 3), (613 + i * 13, 630 - i * 3)]), 1.8, 5, sharp=.6)
    r.carve(np.array([(604, 624), (668, 592)]), 1.8, 5, sharp=.6)

# ------------------------------------------------------------------ the surface

def cloud(r, seed, sizes=((9, .5), (28, .4), (90, .35), (260, .3))):
    g = np.random.default_rng(seed); return sum(cv2.resize(g.normal(0, 1, (m, m)).astype(F), (r.n, r.n), interpolation=cv2.INTER_CUBIC) * w for m, w in sizes)
def hammer(r, where, step=30, round_=70, seed=4):
    """Hammer marks: flat hollows side by side with soft ridges between them."""
    g = np.random.default_rng(seed); n = r.n; m = int(1024 / step) + 2; c = (np.stack(np.meshgrid(np.arange(m), np.arange(m)), -1).reshape(-1, 2) + g.uniform(-.36, .36, (m * m, 2))) * step * r.k; seeds = np.ones((n, n), np.uint8)
    c = c.astype(int); c = c[(c >= 0).all(1) & (c < n).all(1)]; seeds[c[:, 1], c[:, 0]] = 0; d = cv2.distanceTransform(seeds, cv2.DIST_L2, 5) / r.k; low = cv2.GaussianBlur(np.minimum(d * d / (2 * round_), 4), (0, 0), 1.6 * r.k)
    r.H = np.where(where, r.H + low - 1.4, r.H).astype(F)

def age(r):
    """Wear, rust and the light along every edge. The worn edges are what draws the sign on black."""
    solid = r.H > 0; is_ = lambda *n: np.isin(r.S, [r._id(x) for x in n]) & solid
    soft = cv2.GaussianBlur(is_("iron", "paint").astype(F), (0, 0), 3 * r.k); hammer(r, is_("iron", "paint") & (soft > .8))
    H = np.maximum(r.H, 0); edge = sum((H - cv2.GaussianBlur(H, (0, 0), s * r.k)) / s for s in (2, 4)); a, b = cloud(r, 7), cloud(r, 21); d = cv2.distanceTransform(solid.astype(np.uint8), cv2.DIST_L2, 5) / r.k
    iron, paint, bars = is_("iron", "rivet"), is_("paint"), is_("ray")
    r.S[paint & ((edge > .62 + .22 * a) | (a + .5 * b > 1.02))] = r._id("iron"); r.S[iron & (b + a * .4 > .72) & (edge < .4)] = r._id("rust")
    r.S[(iron | paint) & (edge > .78 + .2 * b)] = r._id("bare"); r.S[solid & (d < 2.6 + .8 * a) & ~is_("cloth", "dark", "eye", "fire")] = r._id("bare")
    X, Y = r.grid(); q = np.hypot(X - C[0], Y - C[1]) + 16 * b; step = np.clip((q - 130) / 190 * STEPS, 0, STEPS - 1).astype(int)
    for i in range(STEPS): r.S[bars & (step == i)] = r._id(f"ray{i}")

def draw(r):
    crown(r); chain(r); blade(r); grip(r); lames(r); dome(r); ring(r); face(r); patch(r)
    if r.H.size > 1: age(r)

def mark(r): draw(r)
def small(r): draw(r)

def blend(*c): return lambda t: tuple(float(np.interp(t, np.linspace(0, 1, len(c)), [x[i] for x in c])) for i in range(3))
_heat = blend((.62, .055, .012), (.58, .10, .035), (.46, .22, .14), (.52, .45, .41), (.62, .62, .63), (.68, .69, .72))
STUFFS = {"iron": ((.24, .23, .225), 1, .34, 0, .8), "rivet": ((.36, .35, .34), 1, .30, 0, .8), "paint": ((.40, .022, .014), .35, .42, .25, .9), "rust": ((.23, .060, .020), .4, .62, 0, .7), "bare": ((.74, .75, .77), 1, .20, 0, .25), "heat": ((.50, .05, .015), .3, .5, 0, .3),
          "cloth": ((.42, .020, .014), 0, .75, .1, .9), "dark": ((.004, .003, .003), 0, .8, 0, 0), "eye": ((.5, .05, .01), 0, .5, 0, 0), "fire": ((.8, .3, .05), 0, .5, 0, 0), "ray": ((.6, .6, .6), 1, .28, 0, .8), "void": ((.004, .004, .005), 0, .9, 0, 0),
          **{f"ray{i}": (_heat(i / (STEPS - 1)), 1, .27, 0, .8) for i in range(STEPS)}}
GLOW = {"eye": ((1.3, .20, .02), .6), "fire": ((1.2, .62, .13), .35)}
AGE = dict(patina=(.10, .020, .008))
LIGHT = 1.6
def badge(r, d): d[:] = -99; r.ground(0, stuff="void")
def under(r): return 0.0
