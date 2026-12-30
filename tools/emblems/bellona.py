"""House Bellona: an eagle with raised wings that screams at a rival, a razor in its talons, silver on lapis blue."""
from relief import *
import badge as _b

_line = {}
def edge(y, d=70):
    """x of the line that runs d inside the right side of the triangle, at height y."""
    if d not in _line: q = _b.run(d, step=6)[0][0]; _line[d] = q[np.argsort(q[:, 1])]
    q = _line[d]; return float(np.interp(y, q[:, 1], q[:, 0]))

def along(points, t):
    """A place on a line, t from 0 to 1 by length."""
    p = curve(points) if not isinstance(points, np.ndarray) else points; l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))]); l /= l[-1]
    return np.array([np.interp(t, l, p[:, 0]), np.interp(t, l, p[:, 1])])

def vane(root=.6, full=.4, tip=.80, point=1.8):
    """The outline of a feather: narrow at the quill, wide, with a round point."""
    def f(t): x = np.clip((t - tip) / (1 - tip), 0, 1); return np.where(t < full, root + (1 - root) * smooth(0, full, t), np.maximum(0, 1 - x ** point) ** .72).astype(F)
    return f

def barbs(step=6.0, deep=.10, shaft=.34, tilt=.30, slant=1.15):
    """The surface of a feather: a shaft, barbs that sweep towards the tip, and one side that lies higher than the other, like tiles on a roof."""
    def f(a, s, W): u = np.abs(s); g = np.abs(np.sin(np.pi * (a - slant * u * W) / step)) ** .6; return tilt * s + shaft * np.exp(-(s / .13) ** 2) - .16 * np.exp(-((u - .27) / .10) ** 2) - deep * (1 - g) * smooth(.16, .4, u)
    return f

def feather(r, root, tip, wide, base, high=9, bend=.10, shape=None, surface=None, ink=3, **more):
    a, b = np.array(root, float), np.array(tip, float); d = b - a; n = np.array([-d[1], d[0]]); w = shape or vane(); line = bezier(a, a + d * .5 + n * bend, a + d * .82 + n * bend * .75, b, n=18)
    r.stroke(line, lambda t: wide * w(t), lambda t: high * (.35 + .65 * w(t)), base, pattern=surface, groove=more.pop("groove", 4), reach=more.pop("reach", 2.6), ink=ink, **more)

# ------------------------------------------------ the wing on the right side
ROOTS = "712,206 676,244 646,308 612,382 578,452"
BONE = "560,432 598,374 634,304 660,238 690,192 744,176 792,172"
N = 14
def flight(i):
    """Root and tip of the flight feather i, from the tip of the wing to the body."""
    t = i / (N - 1); y = 169 + 424 * t ** .94; return along(ROOTS, t), np.array([edge(y, 66 + 6 * (i % 2) + 10 * smooth(.6, 1, np.float32(t))), y])

def wing(r, seed=0):
    g = np.random.default_rng(seed)
    r.stuff = "steel"
    for i in range(N - 1, -1, -1):
        a, b = flight(i); hand = i < 7; w = 17.5 if hand else 18.5
        feather(r, a, b, w, (10, 10 + (N - i) * .35), 9, .13 + g.uniform(-.015, .015), vane(.6, .3, .62 if hand else .78, 1.7 if hand else 2.0), barbs(6.4, .11), ink=4)
    r.stuff = "cover"
    for part, count, w, z, h in ((.56, 13, 17, 27, 9), (.36, 13, 15.5, 41, 9)):
        for i in range(count - 1, -1, -1):
            t = (i + (.5 if part > .5 else 0)) / count * .97; a0, b0 = flight(t * (N - 1)); a = a0 + (b0 - a0) * -.05; b = a0 + (b0 - a0) * (part + .02 * (i % 2)); feather(r, a, b, w, (z - 4, z), h, .12, vane(.7, .3, .66, 2.0), barbs(5.6, .08, .30), ink=3)
    # The alula, three small feathers on the wrist.
    for k in range(3): feather(r, (706 + k * 6, 196 + k * 3), (806 - k * 22, 190 + k * 17), 10, 56 - k * 3, 9, .10, vane(.7, .3, .6), barbs(5, .08, .3), ink=3)
    # Small feathers over the arm, in rows, and the hem along the bone.
    r.stuff = "silver"; bone = curve(BONE)
    for row, (off, count, size) in enumerate(((40, 15, 12.5), (22, 17, 11.5))):
        for i in range(count - 1, -1, -1):
            t = (i + .5 * (row % 2)) / count * .97; p = along(bone, 1 - t); e = along(bone, max(0, 1 - t - .02)); d = p - e; d /= np.hypot(*d) + 1e-9; n = np.array([-d[1], d[0]]); q = p + n * off * (.55 + .45 * min(1, t * 2.4)); m = n * .92 + d * .40
            feather(r, q - m * 12, q + m * size * 1.5, size, (50 + row * 9, 56 + row * 9), 8, .08, vane(.75, .3, .5, 2.0), barbs(5, .0, .22), ink=2.5, groove=3)
    r.stroke(bone, (24, 22, 18, 17, 16, 11, 3), (30, 26, 22, 20, 17, 12, 3), (74, 66, 60, 58, 58, 54, 46), groove=6, reach=4, ridge=.2, ink=4)

# ------------------------------------------------ body
def height(r, x, y): i, j = int(np.clip(y * r.k, 0, r.n - 1)), int(np.clip(x * r.k, 0, r.n - 1)); return float(max(r.H[i, j], -20)) if r.H.size > 1 else 0.0

def scale(r, x, y, angle, long, wide, lift=7, high=6, tip=.45, point=1.7, surface=None, groove=3.5, ink=None, skin=None):
    """One scale or small feather that lies on the body: its root is under the skin, its tip stands off."""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle)); p = np.array([[x + c * long * k, y + s * long * k] for k in (0, .33, .66, 1)]); z = [height(skin or r, *q) for q in p]
    r.stroke(p, lambda t: wide * vane(.8, .3, tip, point)(t), high, (z[0] - 5, z[1] - 1, z[2] + lift * .6, z[3] + lift), pattern=surface, groove=groove, reach=2.4, ink=ink)

class Skin:
    """The heights of a body before its feathers are laid on."""
    def __init__(self, r): self.H, self.k, self.n = r.H.copy(), r.k, r.n

def armor(a, s, W):
    """A scale of armor: a ridge down the middle, two flat sides."""
    return .55 * np.maximum(0, 1 - np.abs(s) / .16) + .10 * (1 - np.abs(s))

def body(r):
    r.stuff = "silver"; w = lambda y: float(np.interp(y, (330, 365, 400, 440, 480, 520, 560, 590), (50, 64, 78, 82, 76, 60, 42, 24)))
    with r.layer(groove=9, reach=6, ink=4):
        r.blob(512, 440, 84, 104, 128, 84, k=20); r.blob(512, 535, 52, 72, 112, 64, k=24); r.stroke("498,250 500,310 512,390", (46, 52, 74), (62, 66, 80), (60, 56, 40), how="join", k=24); skin = Skin(r)
        for row in range(11, -1, -1):
            y = 352 + row * 20.5; n = max(1, int(round(w(y + 14) * 2 / 25))); n += (n + row) % 2
            for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)): u = (k - (n - 1) / 2) * 25.5; scale(r, 512 + u * .98, y, 90 - u * .28, 35, 14, surface=armor, tip=.36, point=1.5, skin=skin)

def hackles(r):
    """Long pointed feathers of the neck that fall over breast and shoulders."""
    r.stuff = "silver"

def thigh(r):
    r.stuff = "silver"
    with r.layer(groove=8, reach=5, ink=4):
        r.stroke("492,520 462,560 456,606 474,648", (24, 37, 30, 13), (30, 42, 34, 16), (72, 74, 70, 66), groove=0); skin = Skin(r)
        for row in range(6, -1, -1):
            y = 530 + row * 17; c = float(np.interp(y, (520, 560, 606, 648), (484, 462, 456, 472))); q = float(np.interp(y, (520, 560, 606, 648), (26, 36, 30, 14))); n = max(2, int(round(q * 2 / 20))); n += (n + row) % 2
            for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)): u = (k - (n - 1) / 2) * 20; scale(r, c + u, y, 96 - u * .5, 34, 11.5, 5, 6, .3, 1.3, barbs(5, .0, .25, 0), skin=skin, groove=3)

def foot(r):
    """Shank and toes of the left foot, claws around the grip."""
    toe = lambda a, s, W: -.16 * np.abs(np.cos(a * .36)) ** 6; claw = lambda t: (1 - t) ** .7
    def one(line, wide, base, tip):
        r.stuff = "leg"; r.stroke(line, wide, lambda t: key(wide, t) * 1.25, base, pattern=toe, groove=5, reach=3, ink=3); r.stuff = "claw"; w = wide[-1] if not np.isscalar(wide) else wide
        r.stroke(tip, lambda t: w * .92 * claw(t) + .3, lambda t: w * 1.3 * claw(t) + .3, (base[-1] + 4, base[-1] - 6), groove=4, ink=3, ridge=.25)
    r.stuff = "leg"; r.stroke("474,632 476,650 472,668", (12, 11, 14), (15, 14, 17), 76, pattern=toe, groove=5, ink=3)
    one("468,664 448,668 438,684", (9, 9, 7.5), (76, 76, 70), "438,682 436,700 448,716")
    one("470,666 462,684 470,702", (9.5, 9.5, 8), (82, 84, 80), "469,700 476,716 494,722")
    one("476,660 494,662 508,674", (9.5, 9.5, 8), (90, 98, 98), "507,672 520,684 522,700")

def tail(r):
    r.stuff = "steel"; tips = [(0, 772)] + [(edge(y, 74) - 512, y) for y in (744, 712, 676, 640)]
    for k in range(4, -1, -1):
        x, y = tips[k]
        for e in ((-1, 1) if k else (1,)): feather(r, (512 + e * (6 + k * 5), 545), (512 + e * x, y), 19, (8, 20 - k * 2), 9, -.05 * e if k else 0, vane(.5, .5, .82, 2.0), barbs(6.4, .11, .34, .2 * e), ink=4)

def razor(r):
    """The weapon of a Gold: a grip and a straight blade that is made of links, for it can also be a whip."""
    r.stuff = "blade"; r.plate("497,722! 527,722! 525,840 512,896! 499,840", 20, soft=13, base=44, sharp=True, groove=7, ink=4)
    r.stuff = "hilt"; r.stroke("512,628 512,680 512,722", (10, 9.5, 10), (12, 12, 12), 62, pattern=lambda a, s, W: -.2 * np.abs(np.sin((a + s * 5) * .42)) ** 6, groove=6, ink=3)
    r.plate("488,716 512,712 536,716 540,724 530,732 512,730 494,732 484,724", 14, soft=7, base=62, groove=5, ink=3); r.blob(512, 626, 13, 13, 82, 16, how="lay", ink=3)

# ------------------------------------------------ head
def head(r):
    """The head from the side, facing left. The eye is at 0, 0, the tip of the beak at -134, 52."""
    with r.layer(groove=7, reach=5, ink=5):
        r.stuff = "maw"; r.plate("4,30 -40,14 -100,14 -112,40 -92,82 -40,66 6,48", 6, soft=10, base=14, groove=0)
        r.stuff = "tongue"; r.stroke("4,44 -34,50 -66,46 -90,34", (8, 8.5, 6.5, .8), (9, 10, 8, 1), 24, groove=3, pattern=lambda a, s, W: -.3 * np.exp(-(s / .15) ** 2), ink=2)
        # Lower half of the beak.
        r.stuff = "beak"; r.plate("16,40! -20,54 -56,68 -84,72 -104,66! -100,82 -78,92 -44,90 -8,80 18,66", 22, soft=16, base=24, groove=4, ink=3); r.carve("6,60 -30,72 -66,82 -92,80", (1, 2.4, 1), (0, 3, 0))
        # Skull and throat.
        r.stuff = "silver"; r.blob(34, -6, 74, 52, 74, 54, turn=6, k=16); r.blob(34, 40, 56, 40, 60, 42, turn=-14, k=20); r.stroke("70,-10 90,40 74,100", (46, 54, 56), (52, 54, 50), 18, how="join", k=24)
        r.stroke("-34,-18 -10,-22 30,-26", (18, 24, 26), (26, 30, 30), 40, how="join", k=14)
        # Upper half of the beak: cere, ridge and hook.
        r.stuff = "beak"; r.plate("-22,-38! -52,-42 -86,-38 -116,-18 -133,14 -136,40 -130,60! -120,38 -108,24 -92,22 -76,26 -52,20 -28,24 8,36! 8,26 -20,8 -30,-14", 44, soft=30, base=30, groove=5, ink=4)
        r.stroke("-22,-32 -56,-35 -88,-30 -114,-10 -128,18 -131,44", (4, 6, 7, 7, 5, 1), (4, 7, 8, 8, 6, 1), (66, 70, 70, 66, 58, 46), how="join", k=6)
        r.plate("-20,-36! -44,-41 -58,-36 -60,-16 -54,6 -40,16 -24,10 -22,-12", 8, soft=9, base=72, groove=4, ink=2.5); r.press("-52,-16 -44,-22 -34,-14 -38,-6 -48,-8", 12, soft=4, ink=True)
        r.carve("-110,10 -84,8 -56,10 -30,18 2,30", (1, 2, 1.4), (0, 3, 1))
        # The eye under its roof.
        r.stuff = "silver"; r.press("-26,-8 -8,-22 22,-16 24,8 4,20 -18,14", 14, soft=9); r.stuff = "ring"; r.blob(0, 0, 21, 19, 76, 14, how="lay", groove=4); r.stuff = "eye"; r.blob(0, 0, 16.5, 15.5, 84, 13, how="lay", groove=3); r.stuff = "pupil"; r.blob(-2, 0, 7.4, 7.4, 88, 5, how="lay", groove=1.5)
        r.stuff = "silver"; r.stroke("-38,2 -18,-12 6,-18 34,-16 54,-6", (3, 8, 10, 9, 3), (6, 15, 18, 14, 4), (80, 86, 88, 82, 74), groove=6, reach=4, ridge=.25, ink=3)

def draw(r):
    tail(r); wing(r, 1)
    with r.at(1024, 0, flip=True): wing(r, 2)
    razor(r)
    with r.both(): thigh(r)
    body(r)
    for f, e in ((False, 0), (True, 9)):
        with r.at(1024 if f else 0, e, flip=f): foot(r)
    with r.at(506, 226, .92, flip=True):
        with r.layer(lift=66, ink=5): head(r)

STUFFS = {"steel": ((.52, .57, .66), 1, .27, 0, 1.1), "cover": ((.70, .74, .80), 1, .25, 0, 1.05), "silver": ((.92, .93, .95), 1, .24, 0, 1), "beak": ((.80, .83, .88), 1, .15, 0, .8), "ring": ((.30, .34, .42), 1, .25, 0, .8), "maw": ((.012, .018, .04), .3, .4, .5, .4), "tongue": ((.30, .36, .50), .9, .30, 0, .7),
          "eye": ((1.0, .80, .36), .9, .12, 1, .1), "pupil": ((.006, .007, .012), .2, .2, 1, 0), "leg": ((.72, .75, .80), 1, .26, 0, 1.2), "claw": ((.34, .38, .46), 1, .13, 0, .6), "blade": ((.95, .96, .98), 1, .12, 0, .5), "hilt": ((.30, .34, .42), 1, .25, 0, 1), "rim": ((.76, .79, .84), 1, .22, 0, 1),
          "field": ((.012, .055, .30), 1, .30, 1, .5), "channel": ((.010, .035, .16), 1, .3, .8, .5)}
AGE = {"patina": (.012, .018, .036)}
LIGHT = 1.25
def badge(r, d): r.ground(0, d > -1); _b.rim(r, d, None, stud=_b.bosses)
def under(r): X, Y = r.grid(); return 1.2 * np.abs(np.sin(Y / 9 + X / 40)) ** .7
