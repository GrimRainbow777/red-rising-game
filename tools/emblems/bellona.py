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
def split(r, root, tip, wide, bend, t, e):
    """A gap where the barbs of a feather have parted. t: where on the shaft, e: 1 or -1, the side."""
    a, b = np.array(root, float), np.array(tip, float); d = b - a; n = np.array([-d[1], d[0]]); line = bezier(a, a + d * .5 + n * bend, a + d * .82 + n * bend * .75, b, n=40); i = int(t * 39); u = line[i + 1] - line[i - 1]; u /= np.hypot(*u); m = np.array([-u[1], u[0]]) * e * wide
    r.carve(np.array([line[i] + m * .28 - u * wide * .8, line[i] + m * .65 - u * wide * .32, line[i] + m * 1.02 + u * wide * .25]), (.5, 1.3, 3.0), (1.5, 6, 11))

# ------------------------------------------------ the wing on the right side
ROOTS = "726,214 700,264 666,318 630,380 582,462"
BONE = "552,436 612,376 662,310 688,250 712,203 754,183 798,178"
N = 13
def flight(t):
    """Root and tip of a flight feather, t from 0 at the tip of the wing to 1 at the body."""
    y = 168 + 396 * t ** .95; return along(ROOTS, t), np.array([edge(y, 66 + 12 * float(smooth(.6, 1, np.float32(t)))), y])

def wing(r, seed=0):
    g = np.random.default_rng(seed); w = lambda t: g.uniform(-t, t); bone = curve(BONE)
    r.stuff = "steel"
    for i in range(N - 1, -1, -1):
        a, b = flight(i / (N - 1)); hand = i < 6; b = b + (b - a) * (-.03 * (i % 2) + w(.012))
        bend = .17 - .05 * i / N + w(.012); feather(r, a, b, 19 if hand else 20, (10, 10 + (N - i) * .4), 9, bend, vane(.6, .3, .58 if hand else .76, 1.6 if hand else 2.0), barbs(6.6, .10), ink=4)
        for t, e in ((.60 + w(.05), 1), (.78 + w(.05), -1 if i % 3 else 1))[:1 + (i % 2)]: split(r, a, b, 19, bend, t, e)
    r.stuff = "cover"
    for reach, count, wide, z, half, seam in ((.50, 11, 19, 28, .5, 6), (.28, 11, 17.5, 43, 0, 5)):
        for i in range(count - 1, -1, -1):
            a, b = flight(min(1, (i + half) / (count - .4))); d = b - a; feather(r, a - d * .08, a + d * (reach + w(.012)), wide, (z - 5, z), 9, .13, vane(.7, .3, .62, 1.9), barbs(6, .07, .30), ink=3, groove=seam)
    # The alula, three small feathers on the wrist.
    for k in range(3): feather(r, (712 + k * 4, 198 + k * 6), (822 - k * 26, 190 + k * 16), 10.5, 58 - k * 3, 9, .10, vane(.7, .3, .5, 1.6), barbs(6, .07, .3), ink=3, groove=5)
    # A row of small feathers over the arm, and the hem along the bone.
    r.stuff = "armor"
    for off, count, size, z in ((26, 10, 17, 58),):
        for i in range(count - 1, -1, -1):
            t = .76 - (i + (.5 if off < 30 else 0)) / count * .70; p = along(bone, t); e = along(bone, t + .02); d = e - p; d /= np.hypot(*d); n = np.array([-d[1], d[0]]); m = n * .86 + d * .5; q = p + n * off * .9
            feather(r, q - m * 15, q + m * size * 1.35, size, (z - 8, z), 8, .10, vane(.75, .3, .45, 1.9), barbs(6, .0, .22), ink=2.5, groove=4)
    hem = lambda t: key((27, 24, 20, 18, 16, 11, 2), t); r.stroke(bone, hem, (30, 26, 22, 20, 17, 12, 3), (72, 66, 60, 58, 58, 52, 40), groove=7, reach=4, ridge=.15, ink=4); skin = Skin(r)
    for i in range(14, -1, -1):
        t = .015 + i * .061; p = along(bone, t); e = along(bone, t + .02); d = e - p; d /= np.hypot(*d); n = np.array([-d[1], d[0]]); h = float(hem(np.array([t], F))[0]); a = math.degrees(math.atan2(d[1], d[0]))
        for k in ((-1, 0, 1) if h > 13 else (0,)): q = p + n * k * h * .60 + d * (-10 if k == 0 else 0); scale(r, *q, a + k * 9, 34 * (.55 + h / 50), h * .56, 5, 5, .3, 1.5, soft, skin=skin, groove=3)

# ------------------------------------------------ body
def height(r, skin, x, y):
    """How high the skin lies at a place, both in the coordinates that are in use."""
    if skin.H.size < 2: return 0.0
    m, z = r.frames[0]; u, v = m[:2, :2] @ (x, y) + m[:2, 2]; i, j = int(np.clip(v * r.k, 0, r.n - 1)), int(np.clip(u * r.k, 0, r.n - 1)); return float(max(skin.H[i, j], -20)) / z

def scale(r, x, y, angle, long, wide, lift=7, high=6, tip=.45, point=1.7, surface=None, groove=3.5, ink=None, skin=None, least=-20):
    """One scale or small feather that lies on the body: its root is under the skin, its tip stands off. least: how high it lies at least, where it leaves the body."""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle)); p = np.array([[x + c * long * k, y + s * long * k] for k in (0, .33, .66, 1)]); z = [max(least, height(r, skin or r, *q)) for q in p]
    r.stroke(p, lambda t: wide * vane(.8, .3, tip, point)(t), high, (z[0] - 5, z[1] - 1, z[2] + lift * .6, z[3] + lift), pattern=surface, groove=groove, reach=2.4, ink=ink)

def soft(a, s, W):
    """A small feather: only its shaft shows."""
    return .30 * np.exp(-(s / .16) ** 2)

class Skin:
    """The heights of a body before its feathers are laid on."""
    def __init__(self, r): self.H, self.k, self.n = r.H.copy(), r.k, r.n

def armor(a, s, W):
    """A scale of armor: a ridge down the middle, two flat sides."""
    return .55 * np.maximum(0, 1 - np.abs(s) / .16) + .10 * (1 - np.abs(s))

def body(r):
    r.stuff = "silver"; w = lambda y: float(np.interp(y, (330, 360, 395, 430, 465, 500, 530, 560, 600), (58, 76, 91, 90, 78, 62, 48, 34, 14)))
    with r.layer(groove=9, reach=6, ink=4, floor=30):
        r.blob(512, 418, 95, 98, 130, 88, k=20); r.blob(512, 505, 54, 66, 112, 64, k=24); r.stroke("478,250 484,310 512,380", (46, 58, 84), (62, 68, 82), (14, 20, 42), how="join", k=24); skin = Skin(r)
        for row in range(11, 0, -1):
            y = 332 + row * 21; n = max(1, int(round(w(y + 14) * 2 / 26))); n += (n + row) % 2
            for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)): u = (k - (n - 1) / 2) * 27; r.stuff = "cover" if abs(u) > .62 * w(y + 14) or row > 9 else "armor"; scale(r, 512 + u * .98, y, 90 - u * .30, 37, 15, 8, surface=armor, tip=.36, point=1.5, skin=skin, least=46 if row > 8 and abs(u) < 30 else -20)
        r.stuff = "silver"; hackles(r, skin)

def hackles(r, skin):
    """Long pointed feathers of the neck that fall over breast and shoulders."""
    g = np.random.default_rng(4)
    for row, (x, y, wide, n, long) in enumerate(((512, 338, 68, 9, 76), (506, 312, 68, 8, 70), (500, 284, 54, 7, 66), (494, 256, 40, 5, 62))):
        for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)):
            u = (k - (n - 1) / 2) / ((n - 1) / 2); a = 90 - u * 24 - (8 if u < 0 else 0) * u * u * -2 + g.uniform(-4, 4); scale(r, x + u * wide, y + 8 * (1 - u * u), a, long * (1 + g.uniform(-.08, .08)), 12.5, 9, 9, .34, 1.15, barbs(8, .05, .24, 0, 1.5), skin=skin, groove=4)

def thigh(r):
    r.stuff = "silver"
    with r.layer(groove=8, reach=5, ink=4, floor=26):
        r.stroke("488,486 452,530 444,576 472,622", (23, 34, 26, 11), (30, 42, 34, 16), (72, 74, 70, 66), groove=0); skin = Skin(r)
        for row in range(6, -1, -1):
            y = 494 + row * 18; c = float(np.interp(y, (486, 530, 576, 622), (478, 452, 446, 468))); q = float(np.interp(y, (486, 530, 576, 622), (28, 40, 32, 15))); n = max(2, int(round(q * 2 / 21))); n += (n + row) % 2
            for k in sorted(range(n), key=lambda k: -abs(k - (n - 1) / 2)): u = (k - (n - 1) / 2) * 18.5; r.stuff = "cover" if u < -20 or row > 4 else "armor"; scale(r, c + u, y, 97 - u * .8, 46, 12.5, 6, 7, .3, 1.15, barbs(8, .05, .26, 0, 1.5), skin=skin, groove=4, least=30)

def plates(a, s, W):
    """Broad plates across a toe, each with a sharp lower edge."""
    e = a / 7 + .25 * s * s; e = e - np.floor(e); return .20 * (np.minimum(1, e * 2.6) ** .6 - 1) - .10 * np.exp(-((np.abs(s) - .72) / .08) ** 2)

FEET = (False, 0), (True, 9)                  # flipped or not, how far below
def shank(r): r.stuff = "leg"; r.stroke("474,604 477,646 471,670", (11, 11, 15), (15, 14, 17), (40, 46, 66), pattern=plates, groove=5, ink=3)

def foot(r):
    """The toes of the left foot, claws around the grip."""
    def one(line, wide, base, tip):
        r.stuff = "leg"; r.stroke(line, wide, lambda t: key(wide, t) * 1.2, base, pattern=plates, groove=5, reach=3, ink=3); r.stuff = "claw"; w = wide[-1]
        r.stroke(tip, lambda t: w * .95 * (1 - t) ** .72 + .3, lambda t: w * 1.35 * (1 - t) ** .6 + .3, (base[-1] + 5, base[-1] - 6), groove=4, ink=3, ridge=.35)
    one("468,664 448,667 437,684", (9, 10.5, 8, 9.5, 8), (76, 78, 70), "438,680 434,700 449,719")
    one("470,666 461,684 470,702", (9.5, 11.5, 8.8, 10.5, 8.6), (82, 86, 80), "469,698 475,718 496,723")
    one("474,660 493,660 508,674", (9.5, 11.5, 8.8, 10.5, 8.6), (90, 100, 98), "506,670 522,684 521,704")

def tail(r):
    r.stuff = "steel"
    for k, (x, y) in enumerate(((70, 700), (54, 742), (31, 781))):
        for e in (-1, 1): feather(r, (512 + e * 8, 560), (512 + e * x, y), 19, (8, 12 + k * 4), 9, -.05 * e, vane(.5, .5, .80, 2.0), barbs(6.6, .10, .34, .2 * e), ink=4)

def razor(r):
    """The weapon of a Gold: a grip and a straight blade that is made of links, for it can also be a whip."""
    r.stuff = "blade"; r.plate("496,712! 528,712! 526,840 512,900! 498,840", 20, soft=15.5, base=46, sharp=True, groove=7, ink=4)
    for i in range(9): y = 742 + i * 13; r.carve([(498, y - 7), (512, y + 4), (526, y - 7)], .9, 2.6 * (1 - i / 9))
    r.stuff = "hilt"; r.stroke("512,606 512,660 512,712", (11, 10, 11), (13, 12, 13), 64, pattern=lambda a, s, W: -.2 * np.abs(np.sin((a + s * 5) * .36)) ** 6, groove=6, ink=3)
    r.plate("486,704 512,699 538,704 544,714 532,722 512,719 492,722 480,714", 16, soft=8, base=62, groove=5, ink=3); r.blob(512, 602, 14, 14, 86, 18, how="lay", ink=3)

# ------------------------------------------------ head
def head(r):
    """The head from the side, facing left. The eye is at 0, 0, the tip of the beak at -130, 66."""
    g = np.random.default_rng(9)
    with r.layer(groove=8, reach=5, ink=5, floor=20):
        r.stuff = "maw"; r.plate("4,30 -40,14 -100,14 -112,40 -96,80 -40,70 6,50", 6, soft=10, base=22, groove=0)
        r.stuff = "tongue"; r.stroke("8,46 -30,54 -62,52 -88,36 -96,30", (8, 9, 7, 3.5, .5), (9, 10, 8, 5, 1), 32, groove=3, pattern=lambda a, s, W: -.3 * np.exp(-(s / .15) ** 2), ink=2)
        # Lower half of the beak.
        r.stuff = "beak"; r.plate("18,42! -16,58 -50,74 -76,80 -98,74! -94,90 -74,101 -40,98 -6,86 20,70", 22, soft=16, base=26, groove=4, ink=3); r.carve("8,64 -28,78 -62,90 -88,88", (1, 2.4, 1), (0, 3, 0))
        # Skull and cheek.
        r.stuff = "silver"; r.blob(18, -4, 60, 41, 72, 50, turn=4, k=16); r.blob(24, 32, 46, 38, 62, 42, turn=-20, k=20); r.stroke("40,-2 56,36 50,78", (30, 32, 27), (44, 44, 36), 22, how="join", k=24, steep=9)
        r.stroke("-34,-14 -8,-20 30,-22", (15, 20, 20), (26, 30, 30), 40, how="join", k=14, steep=9); skin = Skin(r)
        # Feathers that stream away from the beak: long ones on the nape that stand up in anger, short ones behind the eye.
        for R, n, a0, a1, long, wide in ((112, 9, -34, 84, 54, 12), (96, 9, -40, 86, 50, 11.5), (80, 8, -44, 78, 46, 10.5), (62, 7, -40, 66, 38, 9)):
            for k in range(n):
                t = k / (n - 1); a = a0 + (a1 - a0) * t + g.uniform(-2, 2); c, q = math.cos(math.radians(a)), math.sin(math.radians(a))
                scale(r, -24 + R * c * .84, 4 + R * q * .80, a * .72 + 24 * t - (6 if R > 110 else 0), long * (1.10 - .1 * t + g.uniform(-.06, .06)), wide, 9, 9, .34, 1.15, barbs(8, .05, .24, 0, 1.5), skin=skin, groove=4.5, least=34 if R > 90 else 40)
        for i in range(6): scale(r, 32 - i * 11.5, -30 + i * .8, -13 + i * 2.5, 27, 7.5, 5, 6, .34, 1.2, barbs(7, .0, .22, 0), skin=skin, groove=3)
        # Upper half of the beak: cere, ridge and hook.
        r.stuff = "beak"; r.stroke("-6,30 10,34 16,42 6,54", (4, 6, 6.5, 3), (5, 7, 7, 3), (56, 56, 54, 44), groove=4, ink=2)
        r.plate("-22,-30! -54,-34 -88,-29 -116,-9 -131,18 -135,46 -129,70! -119,46 -107,31 -92,27 -76,30 -52,23 -28,26 10,39! 10,27 -20,8 -30,-12", 42, soft=28, base=32, groove=5, ink=4)
        r.stroke("-24,-23 -56,-26 -86,-20 -110,-1 -124,24 -129,52", (4, 6, 7, 7, 5, 1), (4, 7, 8, 8, 6, 1), (66, 70, 70, 66, 58, 46), how="join", k=6, steep=30)
        r.plate("-20,-29! -44,-34 -58,-29 -61,-12 -55,8 -40,18 -24,12 -22,-10", 8, soft=9, base=72, groove=4, ink=2.5); r.carve("-55,-6 -47,-15 -38,-17", (3, 5, 3), (6, 15, 6), ink=6)
        r.carve("-112,14 -86,12 -58,13 -30,20 4,32", (1, 2, 1.4), (0, 3, 1))
        # The eye under its roof.
        r.stuff = "silver"; r.press("-28,-6 -8,-20 22,-15 28,8 8,22 -18,16", 16, soft=9); r.stuff = "ring"; r.blob(0, 2, 24, 22, 76, 14, how="lay", groove=5); r.stuff = "eye"; r.blob(-1, 3, 20, 18.5, 84, 10, how="lay", groove=3); r.stuff = "pupil"; r.blob(-4, 7, 9.5, 9.5, 90, 4, how="lay", groove=2)
        r.stuff = "silver"; r.stroke("-24,18 -4,25 16,19 32,4", (2, 4, 4, 2), (3, 6, 6, 3), (66, 70, 72, 72), groove=3, ink=2)
        r.stroke("-47,15 -26,1 2,-9 32,-14 62,-10", (3, 9, 12, 11, 3), (6, 17, 21, 16, 4), (78, 87, 91, 85, 74), groove=6, reach=4, ridge=.3, lean=.2, ink=3)

def draw(r):
    tail(r); wing(r, 1)
    with r.at(1024, 0, flip=True): wing(r, 2)
    razor(r)
    for f, e in FEET:
        with r.at(550 if f else 474, 606 + e, 1.2, flip=f, pivot=(474, 632)): shank(r)
    with r.both(): thigh(r)
    body(r)
    for f, e in FEET:
        with r.at(550 if f else 474, 606 + e, 1.2, flip=f, pivot=(474, 632)): foot(r)
    with r.at(501, 226, .92, flip=True):
        with r.layer(lift=78, ink=5): head(r)

# ------------------------------------------------ one color
def wing_mark(r):
    """The right wing in one color: ten broad feathers, a row of coverts, the arm."""
    bone = curve(BONE); n = 10
    for i in range(n - 1, -1, -1):
        a, b = flight(i / (n - 1)); feather(r, a, b, 23, 0, 9, .15, vane(.7, .3, .6 if i < 5 else .74, 1.6 if i < 5 else 2.0), ink=5)
        q = b - a; m = np.array([-q[1], q[0]]); r.cut(bezier(a + q * .52 + m * .10, a + q * .72 + m * .09, b - q * .10 + m * .02), lambda t: .8 + 1.8 * leaf(t))
    for i in range(7, -1, -1): a, b = flight((i + .4) / 7.8); q = b - a; feather(r, a - q * .1, a + q * .47, 23, 0, 9, .12, vane(.8, .3, .55, 1.9), ink=5)
    side = np.gradient(bone, axis=0); side /= np.hypot(side[:, 0], side[:, 1])[:, None]; side = np.stack([-side[:, 1], side[:, 0]], 1); t = np.linspace(0, 1, len(bone))[:, None]
    r.shape(np.concatenate([bone - side * np.interp(t, (0, .6, 1), (26, 18, 2)), (bone + side * np.interp(t, (0, .3, .75, 1), (30, 46, 34, 2)))[::-1]]), 6)
    for i in range(7): k = .10 + i * .115; p, e = along(bone, k), along(bone, k + .02); d = (e - p) / np.hypot(*(e - p)); m = np.array([-d[1], d[0]]); r.cut([tuple(p - m * 8 - d * 2), tuple(p + m * 10 + d * 13), tuple(p + m * 30 + d * 4)], (.6, 2.6, .6))

def head_mark(r):
    """The head in one color, facing left."""
    for k, (a, l) in enumerate(((-30, 150), (-14, 160), (2, 162), (18, 160), (34, 160), (50, 158), (66, 150))): c, q = math.cos(math.radians(a)), math.sin(math.radians(a)); r.line([(-14 + 40 * c, 4 + 40 * q), (-14 + l * .7 * c, 4 + l * .64 * q), (-14 + l * c, 4 + l * .92 * q - 4)], lambda t: 17 * vane(.9, .2, .45, 1.2)(t), 5)
    r.shape("8,44! -30,52 -64,50 -92,32! -72,64 -36,70 4,58", 0); r.shape("20,40! -16,58 -50,74 -76,80 -98,74! -94,92 -74,103 -40,100 -6,88 24,70", 6)
    r.shape("-24,-32 0,-42 34,-42 64,-26 76,4 70,40 52,70 34,86 22,70 10,42! -2,26 -28,16! -18,-6", 5)
    r.shape("-22,-32! -54,-36 -88,-31 -116,-10 -131,18 -136,46 -129,72! -118,46 -106,31 -92,27 -76,30 -52,24 -28,27 10,40! 10,26 -20,8 -28,-12", 5); r.cut("-24,-28 -36,-14 -34,4 -22,14", (1, 2.6, 1)); r.cut("-62,-10 -52,-18 -46,-16", (1.5, 4, 1.5))
    r.hole("-34,12! -10,0 30,-12! 28,8 12,21 -12,20"); r.shape("-12,4! 16,-5! 15,8 4,14 -8,11", 0)
    r.cut("-18,-12 6,-22 36,-26 62,-20", (1, 3, 3, 1)); r.cut("26,22 40,34 44,58", (.8, 3, .8)); r.cut("46,2 58,16 60,36", (.8, 3, .8))

def mark(r):
    """The eagle in one color."""
    tail(r)
    with r.both(): wing_mark(r)
    razor(r)
    for f, e in FEET:
        with r.at(550 if f else 474, 606 + e, 1.2, flip=f, pivot=(474, 632)): shank(r)
    with r.both():
        r.shape("492,480 462,494 434,524 418,556 412,592! 428,586 432,612! 448,600 456,626! 470,612 484,626! 500,600 506,540", 6)
        for x, y in ((446, 540), (470, 526), (458, 566), (482, 556)): r.cut([(x - 9, y - 6), (x - 1, y + 12), (x + 8, y - 6)], (.6, 2.6, .6))
    r.shape("470,280 560,300 590,360 600,410 594,462 572,514 540,556 512,580! 484,556 452,514 430,462 424,410 434,356", 6)
    for row in range(4):
        for k in range(-2, 3):
            x = 512 + (k + .5 * (row % 2)) * 42; y = 418 + row * 33
            if abs(x - 512) < (66, 68, 48, 26)[row]: r.cut([(x - 18, y - 11), (x, y + 16), (x + 18, y - 11)], (.6, 3.0, .6))
    for u in (-1, 1, -.66, .66, -.33, .33, 0): scale(r, 510 + u * 66, 312 + 10 * (1 - u * u), 90 - u * 16, 84, 15, tip=.4, point=1.2, ink=5)
    for f, e in FEET:
        with r.at(550 if f else 474, 606 + e, 1.2, flip=f, pivot=(474, 632)): foot(r)
    with r.at(501, 226, .92, flip=True): head_mark(r)

def small(r):
    """For 16 to 40 pixels: wings of three feathers each, the head with its hook, a body that ends in the blade."""
    with r.both():
        for (x, y), (u, v), w in (((600, 660), (850, 590), 58), ((620, 560), (960, 400), 68), ((650, 440), (1046, 96), 84)):
            r.line(bezier((x, y), ((x + u) / 2 + 24, (y + v) / 2 + 66), (u, v)), lambda t, w=w: w * vane(.85, .3, .55, 1.4)(t), 38)
    r.shape("400,360! 392,520 416,640 476,780 512,1034! 548,780 608,640 632,520 620,380", 38)
    r.shape("318,176! 414,184 390,96! 500,126 600,116 712,172 770,300 752,420! 706,344 640,330 612,352 706,452! 606,458 562,500 512,556 440,496 356,440! 414,404 312,328! 396,292", 42)
    r.hole("520,224! 622,196 632,244 566,268")

# The silver grows brighter from the flight feathers to the head, so that the face stands out even when the badge is small.
STUFFS = {"steel": ((.46, .52, .64), .96, .27, 0, 1.3), "cover": ((.72, .76, .82), .94, .25, 0, 1.4), "armor": ((.79, .825, .88), .93, .26, 0, 1.5), "silver": ((.96, .965, .975), .92, .27, 0, 1.5), "beak": ((.86, .89, .94), .90, .19, 0, .8), "ring": ((.05, .06, .09), .6, .3, 0, .8), "maw": ((.014, .020, .046), 1, .5, 0, .4), "tongue": ((.36, .44, .62), .9, .32, 0, .7),
          "eye": ((1.0, .72, .24), .5, .30, .25, .1), "pupil": ((.004, .004, .006), 1, .4, 0, 0), "leg": ((.74, .77, .82), .95, .27, 0, 1.4), "claw": ((.48, .53, .62), 1, .20, 0, .6), "blade": ((.95, .96, .98), 1, .15, 0, .7), "hilt": ((.50, .55, .64), 1, .28, 0, .8), "rim": ((.76, .79, .84), 1, .22, 0, 1),
          "link": ((.84, .87, .92), .9, .28, 0, 1), "field": ((.010, .058, .36), 1, .30, 1, .5), "channel": ((.006, .022, .11), .5, .5, .2, .4)}
AGE = {"patina": (.012, .018, .036)}
LIGHT = 1.42
def links(r):
    """The links of a razor, cut like diamonds, with a bead between them, in the channel of the rim."""
    r.stuff = "link"
    for leg in _b.run(24, step=38):
        for (x, y), a in zip(*leg):
            if not _b.free(x, y) or (x < 530 and y < 300): continue
            with r.both(), r.at(x, y, turn=a): r.plate("-14,0! 0,-7.4! 14,0! 0,7.4!", 12, soft=6.4, base=28, sharp=True, groove=3, reach=2); r.blob(19, 0, 2.8, 2.8, 35, 8, how="lay", groove=2.5, reach=1.5)
    r.plate("486,124! 512,115! 538,124! 512,133!", 17, soft=8, base=28, sharp=True, groove=3, reach=2); r.stuff = "rim"
def badge(r, d): r.ground(0, d > -1); _b.rim(r, d, links, stud=_b.bosses)
def under(r):
    """Wind that rises from the point and bends away under the wings, engraved in fine lines."""
    X, Y = r.grid(); a = np.arctan2(X - 512, 1120 - Y); q = np.hypot(X - 512, Y - 1120); g = np.random.default_rng(11); n = sum(cv2.resize(g.normal(0, 1, (m, m)).astype(F), (r.n, r.n), interpolation=cv2.INTER_CUBIC) * w for m, w in ((4, 1.0), (8, .4)))
    return (1.9 * np.abs(np.sin(a * 170 + 2.8 * np.sin(q / 70 + a * 3) + 2.4 * n)) ** .7).astype(F)
