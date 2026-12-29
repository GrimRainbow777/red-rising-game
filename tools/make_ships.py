"""Models the ships of the Society: python3 tools/make_ships.py [name ..]. Every ship is one unit long and points forwards. Ships.cs knows how large each one really is.
Hulls have no colors of their own. MAIN, SECOND and TRIM are the three paints of a House, which Ships.cs mixes, and CREST is the place of its sign.
Large ships come in three copies: the full model for close-ups, "mid" for some hundred pixels, and "far" for a few dozen."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from modelkit import Matrix, Model, Style, Vector, move, scale, turn

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'ships')
MAIN, SECOND, TRIM = Style('dcdcdc', house=2), Style('dcdcdc', house=3), Style('d4d4d4', house=1)
MAIN2, MAIN3 = Style('b4b4b4', house=2), Style('ffffff', house=2)
STEEL, DARK, GUN = Style('747c88'), Style('474e5a'), Style('1a1d24')
JET, WARM, COLD, RED, LINE, FIELD = Style('9fd0ff', lamp=3.2), Style('ffb870', lamp=1.6), Style('bfe0ff', lamp=1.5), Style('ff4a38', lamp=3, blink=.3), Style('ffffff', lamp=1.3, house=True), Style('4a8cff', lamp=.7)
CREST, GLASS = Style('ffffff', rock=2), Style('10161f')
RUST, TANK, BAND = Style('8f5a40'), Style('d9dde0'), Style('e0a02c')


class Ship(Model):
    """Level 0 is the full model, 1 the middle one and 2 the simple one."""
    def __init__(self, seed, level=0): super().__init__(seed, level == 2); self.level, self.fine, self.lit = level, level == 0, True
    def edge(self, width): self.bevel = width if self.fine else 0


class Side:
    """One side of a lofted hull, to put things on. Rings have to follow one another along y."""
    def __init__(self, rings, i): self.a, self.b = [Vector(r[i]) for r in rings], [Vector(r[(i + 1) % len(r)]) for r in rings]
    def at(self, y, u=.5, lift=0):
        """A place with x across, y towards the bow and z outwards. U runs from 0 to 1 across the side."""
        k = 0
        while k < len(self.a) - 2 and y > self.a[k + 1].y: k += 1
        a0, a1, b0, b1 = self.a[k], self.a[k + 1], self.b[k], self.b[k + 1]; t = (y - a0.y) / (a1.y - a0.y); p, q = a0.lerp(a1, t), b0.lerp(b1, t); along = (a1 + b1 - a0 - b0).normalized(); n = along.cross(q - p).normalized(); mid = p.lerp(q, u)
        if n.dot(Vector((mid.x, 0, mid.z))) < 0: n = -n
        x = along.cross(n); M = Matrix((x, along, n)).transposed().to_4x4(); M.translation = mid + n * lift; return M
    def wide(self, y):
        k = 0
        while k < len(self.a) - 2 and y > self.a[k + 1].y: k += 1
        t = (y - self.a[k].y) / (self.a[k + 1].y - self.a[k].y); return (self.a[k].lerp(self.a[k + 1], t) - self.b[k].lerp(self.b[k + 1], t)).length


# ---------------------------------------------------------------- what every warship wears

def block(y, w, up, low, ridge=.55, keel=.5, hi=.40, lo=.42, z=0):
    """A heavy section with eight corners: a flat deck, a shoulder, an upright flank, a slope below it and a flat belly. Its sides are shoulder, flank, slope, belly and so on around to the deck."""
    p = [(ridge * w, up), (w, up * hi), (w, -low * lo), (keel * w, -low)]; return [(x, y, h + z) for x, h in p + [(-x, h) for x, h in reversed(p)]]


def armor(m, s, y0, y1, u, wide, thick, style, trim=None, cut=.02):
    """A slab of armor that stands off from the hull."""
    y = (y0 + y1) / 2; half = (y1 - y0) / 2
    with m.at(s.at(y, u, thick * .5)):
        m.loft([[(-wide / 2, a, 0), (-wide / 2 + b, a + c, thick), (wide / 2 - b, a + c, thick), (wide / 2, a, 0)] for a, b, c in ((-half, thick * .8, cut * .5), (half, thick * .8, -cut * .5))], style)
        if trim: m.beam((-wide * .30, -half + cut, thick * 1.02), (-wide * .30, half - cut, thick * 1.02), wide * .07, trim, thick * .3)


def plates(m, s, y0, y1, count, size, styles, thick=.0016, u=(.12, .88)):
    """Overlapping plates in many shades of the same paint, so that no side is one smooth face."""
    if not m.fine: return
    for _ in range(count):
        with m.at(s.at(m.rng.uniform(y0, y1), m.rng.uniform(*u))):
            a, b = size * m.rng.uniform(.4, 1), size * m.rng.uniform(.6, 2.2); h = thick * m.rng.uniform(.5, 1.6)
            with m.at(move(0, 0, h / 2)): m.box((a, b, h), m.rng.choice(styles), taper=(.93, .96))


def battery(m, s, y0, y1, count, u, size, long=2.4):
    """A gun deck: housings in a row along the flank with their barrels through the armor."""
    if m.far: return
    for i in range(count):
        with m.at(s.at(y0 + (y1 - y0) * (i + .5) / count, u)):
            m.box((size * 1.5, size * 1.25, size * 1.1), DARK, SECOND, (.72, .8))
            if m.level == 0:
                for k in (-1, 1): m.tube((0, k * size * .27, size * .4), (0, k * size * .27, size * long * .5), size * .13, size * .10, STEEL, 5); m.box((size * 1.7, size * .1, size * .3), STEEL) if k > 0 else None
            else: m.beam((0, 0, size * .4), (0, 0, size * long * .5), size * .3, STEEL)


def gills(m, s, y0, y1, count, u, tall, wide, lean=.35):
    """Hangar slits, cut into the belly like the gills of a sea beast: a dark frame, and light far inside."""
    for i in range(count):
        with m.at(s.at(y0 + (y1 - y0) * (i + .5) / count, u) @ turn(lean)):
            if m.far:
                if i % 2 == 0: m.box((max(tall, .046), wide * 1.6, wide * .5), WARM)
                continue
            m.box((tall, wide, wide * .26), GUN); m.box((tall * .84, wide * .42, wide * .34), FIELD if i % 3 == 2 else WARM)
            for k in (-1, 1):
                with m.at(move(0, k * wide * .52, wide * .16)): m.box((tall * 1.08, wide * .20, wide * .62), SECOND, taper=(.94, .5))


def turret(m, at, size, barrels=2, style=SECOND, long=2.6, yaw=0):
    """A gun on the skin, like a barnacle."""
    if m.far: return
    with m.at(at @ turn(yaw)):
        n = 8 if m.fine else 5; m.lathe([(size * 1.05, -size * .2), (size * .95, size * .18), (size * .78, size * .26)], DARK, n, smooth=False)
        with m.at(move(0, -size * .08, size * .48)): m.box((size * 1.35, size * 1.5, size * .55), style, taper=(.72, .7))
        for k in range(barrels): x = (k - (barrels - 1) / 2) * size * .42; m.beam((x, size * .3, size * .50), (x, size * long, size * .58), size * .17, STEEL)


def engine(m, x, y, z, r, long=.06, n=14):
    """A bell with a bright heart that points backwards."""
    n = n if m.fine else 8
    with m.at(move(x, y, z) @ turn(math.pi / 2, 'X')):
        m.lathe([(r * .74, -long), (r * .84, -long * .35), (r, 0), (r, long * .55), (r * .90, long * .62), (r * .78, long * .60), (r * .70, long * .30), (.0001, long * .24)], [DARK, DARK, TRIM, DARK, GUN, GUN, JET], n)


def crest(m, at, size, field=SECOND):
    """The sign of the House on a shield of its own. X of the place is its right and y its top."""
    with m.at(at):
        if not m.far: m.slab([(-size * .56, -size * .25), (0, -size * .68), (size * .56, -size * .25), (size * .56, size * .56), (-size * .56, size * .56)], size * .035, field, TRIM)
        h = size * .5; z = size * .022; m.face([(-h, -h, z), (h, -h, z), (h, h, z), (-h, h, z)], CREST, [(0, 1), (1, 1), (1, 0), (0, 0)])


def flat(s, y, u, lift, spin=0): return s.at(y, u, lift) @ turn(spin)
def decks(m, tiers, style=SECOND):
    """Terraces of a castle. Each is (y0, y1, half width, z0, z1, share of windows)."""
    for k, (y0, y1, w, z0, z1, lit) in enumerate(tiers):
        body = style.but(windows=lit); top = TRIM if m.far else MAIN if k % 2 else SECOND
        m.loft([[(w, y0, z0), (w * .86, y0 + .004, z1), (-w * .86, y0 + .004, z1), (-w, y0, z0)], [(w, y1 - (y1 - y0) * .22, z0), (w * .86, y1 - (y1 - y0) * .28, z1), (-w * .86, y1 - (y1 - y0) * .28, z1), (-w, y1 - (y1 - y0) * .22, z0)], [(w * .5, y1, z0), (w * .42, y1 - (y1 - y0) * .08, z1), (-w * .42, y1 - (y1 - y0) * .08, z1), (-w * .5, y1, z0)]], [body, top, body, body])


def tower(m, x, y, z, w, l, h, lit=.8, top=MAIN):
    with m.at(move(x, y, z + h / 2)): m.box((w, l, h), SECOND.but(windows=lit), top, (.82, .82))


def mast(m, x, y, z, h, r=.0012, lamp=True):
    if m.far: return
    m.tube((x, y, z), (x, y - h * .12, z + h), r, r * .4, STEEL, 5)
    if lamp:
        with m.at(move(x, y - h * .12, z + h)): m.box((r * 2.4, r * 2.4, r * 2.4), RED)


# ---------------------------------------------------------------- the four classes of the line

def dreadnought(level=0):
    """Four kilometers: a fortress behind a ram. Two armored cheeks close around the long gun of the bow, and a castle stands on its shoulders."""
    m = Ship(3, level); m.edge(.0010); lit = .34
    body = [block(-.455, .058, .050, .050), block(-.41, .082, .064, .066), block(-.22, .088, .066, .074), block(.02, .086, .062, .070), block(.115, .064, .050, .052)]
    m.loft(body, [MAIN, SECOND.but(windows=lit), DARK, GUN, DARK, SECOND.but(windows=lit), MAIN, DARK]); up, flank, under = Side(body, 0), Side(body, 1), Side(body, 2)
    # The cheeks of the bow, with the gap of the great gun between them.
    head = [[(.012, y, u), (w * .55, y, u), (w, y, u * .38), (w, y, -l * .42), (w * .5, y, -l), (.012, y, -l)] for y, w, u, l in ((.085, .070, .052, .056), (.20, .078, .054, .062), (.34, .069, .046, .054), (.445, .050, .032, .040), (.492, .029, .014, .024))]
    with m.both():
        m.loft(head, [MAIN, MAIN, SECOND.but(windows=lit), DARK, GUN, DARK])
    deck, brow, cheek, jaw = Side(head, 0), Side(head, 1), Side(head, 2), Side(head, 3)
    m.tube((0, .06, -.004), (0, .455, -.004), .0085, .0065, STEEL, 10); m.tube((0, .455, -.004), (0, .457, -.004), .0048, .0048, COLD, 10)
    if m.fine:
        for i in range(9): m.tube((0, .12 + i * .036, -.004), (0, .129 + i * .036, -.004), .0125, .0125, DARK, 8)
    with m.both():
        with m.at(move(.0108, .27, .020)): m.box((.0022, .28, .0042), LINE)
        # Belts of armor on the flank, then the gun decks between them.
        for y0, y1 in ((-.40, -.285), (-.275, -.165), (-.155, -.045), (-.035, .075)): armor(m, flank, y0, y1, .20, .020, .009, MAIN, TRIM, .012); armor(m, flank, y0, y1, .84, .016, .007, MAIN, None, .012)
        for y0, y1 in ((.105, .20), (.21, .315), (.325, .435)): armor(m, cheek, y0, y1, .5, .024, .009, MAIN, TRIM, .012)
        battery(m, flank, -.40, .07, 22, .52, .0092); battery(m, brow, .12, .42, 11, .80, .0066, 2.0); battery(m, up, -.40, .06, 15, .78, .0070)
        gills(m, under, -.40, .06, 13, .44, .040, .0110); gills(m, jaw, .13, .40, 7, .5, .026, .0080)
        for y, u in ((-.36, .35), (-.29, .38), (-.21, .35), (-.13, .38), (.055, .40)): turret(m, up.at(y, u, .001), .0088, 2, yaw=.5)
        for y in (.13, .205, .28, .35): turret(m, deck.at(y, .55, .001), .0098 - (y - .13) * .012, 3, yaw=.06)
        # Broad bands in the color of the House run over the shoulders and the ram.
        for s, y0, y1, u, w in ((up, -.41, .09, .10, .013), (brow, .10, .47, .14, .013)):
            n = 5
            for i in range(n):
                with m.at(s.at(y0 + (y1 - y0) * (i + .5) / n, u, .0012)): m.box((w, (y1 - y0) / n * .94, .0024), TRIM)
        plates(m, up, -.42, .08, 70, .016, [MAIN, MAIN3, MAIN2, DARK]); plates(m, deck, .10, .44, 26, .016, [MAIN, MAIN2]); plates(m, brow, .10, .45, 46, .015, [MAIN, MAIN3, MAIN2]); plates(m, under, -.42, .08, 40, .015, [DARK, MAIN2, GUN]); plates(m, jaw, .10, .46, 30, .014, [DARK, MAIN2])
        crest(m, brow.at(.255, .52, .0045) @ turn(math.pi / 2), .044); crest(m, up.at(-.10, .46, .004) @ turn(math.pi / 2), .036)
        # Outriggers of the stern, with an engine in each.
        with m.at(move(.094, -.36, -.008)): m.loft([[(x * w, y, z * h) for x, z in ((1, .6), (1, -.6), (.4, -1), (-1, -1), (-1, 1), (.4, 1))] for y, w, h in ((-.075, .017, .026), (-.02, .024, .036), (.07, .020, .030), (.15, .006, .012))], [SECOND.but(windows=.3), DARK, GUN, DARK, MAIN, MAIN]); m.edge(0); engine(m, 0, -.082, 0, .0165, .036)
        m.edge(.0010)
    # The castle: terraces that climb to the bridge, which stands far forward and looks out over the ram.
    decks(m, [(-.40, .10, .040, .058, .072, .55), (-.36, .085, .031, .071, .085, .65), (-.20, .07, .023, .084, .098, .7)], MAIN)
    m.loft([[(x * w, y, z) for x in (1, -1)][::1] + [(x * w * .8, y + d, z2) for x in (-1, 1)] for y, w, z, z2, d in ((-.075, .015, .096, .133, .008), (.045, .013, .096, .133, -.018))], SECOND.but(windows=.8))
    with m.at(move(0, -.014, .137)): m.box((.046, .062, .010), MAIN, TRIM, (.8, .75)); 
    with m.at(move(0, .0175, .1365)): m.box((.040, .0022, .0042), WARM)
    for x, y, h in ((.018, -.12, .024), (-.018, -.12, .024), (.013, -.19, .018), (-.013, -.19, .018), (.02, -.28, .022), (-.02, -.28, .022), (0, -.33, .026)): tower(m, x, y, .070 if y < -.2 else .084, .011, .024, h + .012)
    mast(m, 0, -.03, .142, .050); mast(m, .012, -.03, .142, .028); mast(m, -.012, -.03, .142, .028)
    for y, z in ((.060, .098), (-.235, .085), (-.385, .072)): turret(m, move(0, y, z), .0095, 3)
    if m.fine:
        with m.at(move(0, -.25, .0852)): m.greeble((.050, .19, .010), [SECOND, DARK, STEEL, MAIN], 34, lamp=WARM)
        with m.both():
            with m.at(move(.036, -.15, .0722)): m.greeble((.012, .40, .007), [SECOND, DARK, STEEL], 40, lamp=WARM)
    # The keel, a second, smaller city that hangs below: the great hangars.
    keel = [block(y, w, .02, l, .9, .7, .5, .5, -.060) for y, w, l in ((-.34, .030, .030), (-.28, .040, .046), (-.04, .036, .040), (.06, .020, .018))]; m.loft(keel, [DARK, SECOND.but(windows=.5), MAIN, DARK, MAIN, SECOND.but(windows=.5), DARK, DARK]); side = Side(keel, 1)
    with m.both(): gills(m, side, -.29, .02, 8, .45, .018, .0115, 0)
    for y in (-.22, -.12): turret(m, move(0, y, -.104) @ turn(math.pi, 'Y'), .008, 2)
    # Two tall fins that carry the crest.
    with m.both():
        with m.at(move(.036, 0, .050) @ turn(math.pi / 2 - .16, 'Y')): m.blade([(0, -.44), (0, -.28), (-.052, -.37), (-.098, -.47), (-.090, -.495), (-.030, -.47)], .0075, MAIN, .005, None, TRIM)
    with m.at(move(0, -.452, 0)): m.box((.120, .020, .092), DARK, taper=(.85, 1))
    m.edge(0)
    with m.both(): engine(m, .030, -.463, .020, .021, .046, 18); engine(m, .030, -.463, -.024, .021, .046, 18)
    engine(m, 0, -.463, -.002, .0125, .036)
    return m


def destroyer(level=0):
    """A kilometer and a half: a long axe. Its bow is an upright blade, its guns stand in two galleries, and its engines on two outriggers."""
    m = Ship(5, level); m.edge(.0014)
    body = [block(-.33, .034, .040, .038), block(-.27, .050, .050, .048), block(-.05, .052, .050, .052), block(.12, .044, .044, .050), block(.30, .024, .040, .058, .5, .5), block(.44, .010, .030, .060, .5, .5), block(.495, .003, .012, .050, .6, .6)]
    m.loft(body, [MAIN, SECOND.but(windows=.36), MAIN, GUN, MAIN, SECOND.but(windows=.36), MAIN, DARK]); up, flank, under = Side(body, 0), Side(body, 1), Side(body, 2)
    with m.both():
        # The gallery of the great railguns on each side, held off the hull by struts.
        pod = [[(x * w + .078, y, z * h) for x, z in ((1, .55), (1, -.55), (.3, -1), (-1, -.7), (-1, .7), (.3, 1))] for y, w, h in ((-.20, .010, .016), (-.15, .019, .027), (.08, .018, .025), (.17, .008, .010))]; m.loft(pod, [MAIN, DARK, GUN, DARK, MAIN, MAIN]); out = Side(pod, 0)
        battery(m, out, -.15, .10, 10, .5, .0120, 2.8)
        for y in (-.16, -.04, .08): m.beam((.045, y, 0), (.066, y, 0), .018, DARK, .012)
        for z in (.010, -.012): m.tube((.078, .14, z), (.078, .33, z), .0052, .0042, STEEL, 8)
        # Engines on outriggers: the fork of the stern.
        nac = [[(x * w + .096, y, z * h - .006) for x, z in ((.5, 1), (1, .4), (1, -.4), (.5, -1), (-.5, -1), (-1, -.4), (-1, .4), (-.5, 1))] for y, w, h in ((-.46, .024, .026), (-.42, .031, .034), (-.28, .027, .030), (-.20, .010, .012))]; m.loft(nac, [MAIN, SECOND.but(windows=.25), DARK, DARK, DARK, DARK, MAIN, TRIM])
        m.loft([[(x, y0, z) for z in (.012, -.018)] + [(x, y1, z) for z in (-.018, .012)] for x, y0, y1 in ((.030, -.32, -.16), (.090, -.42, -.28))], MAIN)
        with m.at(move(.096, -.40, .026) @ turn(math.pi / 2 - .35, 'Y')): m.blade([(0, -.06), (0, .06), (-.050, -.02), (-.075, -.075), (-.066, -.092)], .008, TRIM, .004, None, SECOND)
        for y0, y1 in ((-.26, -.12), (-.11, .03), (.04, .17)): armor(m, flank, y0, y1, .5, .020, .007, MAIN, TRIM, .014)
        for i in range(4):
            with m.at(up.at(-.22 + i * .115, .13, .0012)): m.box((.012, .106, .0026), TRIM)
        for y in (.24, .32, .40):
            with m.at(flank.at(y, .30, .001)): m.box((.013, .070, .0026), TRIM)
        gills(m, under, -.26, .14, 9, .42, .032, .0125); battery(m, up, -.25, .14, 9, .76, .0085)
        for y in (-.23, -.14, .06, .14): turret(m, up.at(y, .42, .001), .0100, 2, yaw=.4)
        plates(m, up, -.30, .28, 46, .018, [MAIN, MAIN3, MAIN2, DARK]); plates(m, flank, .10, .46, 30, .016, [MAIN, MAIN2, MAIN]); plates(m, under, -.30, .44, 46, .017, [MAIN, MAIN2, DARK])
        crest(m, flank.at(.255, .62, .004) @ turn(math.pi / 2), .044); crest(m, up.at(-.045, .50, .004) @ turn(math.pi / 2), .036)
    decks(m, [(-.30, .16, .025, .047, .062, .6), (-.24, .12, .018, .061, .074, .7)], MAIN)
    m.loft([[(w, y, .072), (-w, y, .072), (-w * .8, y + d, .102), (w * .8, y + d, .102)] for y, w, d in ((-.02, .013, .006), (.075, .010, -.016))], SECOND.but(windows=.8))
    with m.at(move(0, .022, .105)): m.box((.040, .050, .009), MAIN, TRIM, (.78, .7))
    with m.at(move(0, .0475, .1045)): m.box((.034, .0026, .004), WARM)
    for y, z, b in ((.135, .062, 3), (.20, .046, 3), (-.10, .074, 2), (-.20, .062, 3)): turret(m, move(0, y, z), .0125, b)
    mast(m, 0, 0, .109, .050); mast(m, .010, -.01, .109, .026)
    if m.fine:
        with m.at(move(0, -.15, .0742)): m.greeble((.028, .16, .010), [SECOND, DARK, STEEL], 22, lamp=WARM)
        with m.both():
            with m.at(move(.0445, -.08, .0225) @ turn(1.2, 'Y')): m.greeble((.012, .34, .006), [SECOND, DARK, STEEL], 26, lamp=WARM)
    with m.at(move(0, -.332, 0)): m.box((.062, .02, .064), DARK, taper=(.85, 1))
    m.edge(0); engine(m, 0, -.343, .002, .024, .050, 18)
    with m.both(): engine(m, .096, -.468, -.006, .0225, .046, 16)
    return m


def corvette(level=0):
    """Four hundred meters, the smallest ship in the line: an arrowhead with one gun, two engines and hardly any room for its crew."""
    m = Ship(7, level); m.edge(.0030)
    body = [block(-.40, .075, .060, .050), block(-.30, .110, .085, .070), block(-.05, .105, .080, .070), block(.20, .062, .056, .052), block(.42, .022, .026, .030), block(.50, .008, .008, .012)]
    m.loft(body, [MAIN, SECOND.but(windows=.40), DARK, GUN, DARK, SECOND.but(windows=.40), MAIN, MAIN]); up, flank, under = Side(body, 0), Side(body, 1), Side(body, 2)
    with m.both():
        with m.at(move(.095, -.20, -.006) @ turn(.16, 'Y')): m.blade([(0, -.17), (.10, -.27), (.165, -.29), (.150, -.17), (.06, .10), (0, .22)], .030, MAIN, .014, DARK, TRIM)
        with m.at(move(.105, -.20, .0125) @ turn(.16, 'Y')): m.blade([(.012, -.12), (.10, -.21), (.115, -.15), (.050, .04), (.012, .13)], .012, TRIM, .005)
        with m.at(move(.055, -.28, .072) @ turn(-1.12, 'Y')): m.blade([(0, -.10), (.10, -.19), (.125, -.18), (.080, -.02), (0, .08)], .016, SECOND, .007, None, TRIM)
        for y0, y1 in ((-.30, -.12), (-.10, .10)): armor(m, flank, y0, y1, .5, .036, .012, MAIN, TRIM, .03)
        battery(m, up, -.24, .16, 5, .74, .0200); gills(m, under, -.24, .06, 4, .45, .050, .028); turret(m, up.at(.02, .42, .002), .022, 2, yaw=.3)
        plates(m, up, -.34, .36, 30, .036, [MAIN, MAIN3, MAIN2], .003); plates(m, under, -.34, .36, 24, .036, [DARK, MAIN2], .003)
        crest(m, up.at(-.215, .46, .006) @ turn(math.pi / 2), .075)
    decks(m, [(-.30, .10, .050, .078, .108, .6)], MAIN)
    with m.at(move(0, -.085, .124)): m.box((.062, .120, .036), SECOND.but(windows=.8), MAIN, (.75, .7))
    with m.at(move(0, -.036, .132)): m.box((.050, .012, .010), WARM, taper=(1, .4))
    m.tube((0, -.05, -.080), (0, .47, -.055), .017, .012, STEEL, 10); m.tube((0, .47, -.055), (0, .473, -.055), .008, .008, COLD, 10)
    if m.fine:
        for i in range(6): m.tube((0, -.02 + i * .075, -.0785 + i * .0036), (0, .0 + i * .075, -.0778 + i * .0036), .023, .023, DARK, 8)
        with m.at(move(0, -.22, .110)): m.greeble((.060, .12, .022), [SECOND, DARK, STEEL], 14, lamp=WARM)
    turret(m, move(0, .155, .060), .022, 2); mast(m, .02, -.10, .140, .075, .003)
    m.edge(0)
    with m.both(): engine(m, .046, -.420, .006, .040, .075, 16)
    engine(m, 0, -.412, -.034, .018, .05)
    return m


def moonbreaker(level=0):
    """Eight kilometers. Its bow is a wide crescent, like the open mouth of a shark, and on its back stands a city. There is hardly ever more than one."""
    m = Ship(19, level); m.edge(.0008); lit = .42
    body = [block(-.470, .070, .046, .046), block(-.43, .100, .060, .062), block(-.24, .112, .064, .072), block(-.02, .098, .058, .066), block(.12, .088, .052, .058), block(.20, .070, .040, .044)]
    m.loft(body, [MAIN, SECOND.but(windows=lit), DARK, GUN, DARK, SECOND.but(windows=lit), MAIN, DARK]); up, flank, under = Side(body, 0), Side(body, 1), Side(body, 2)
    # The crescent. It is bent around a point in front of the hull, thick in the middle and sharp at both horns.
    R, C = .150, .335; n = 26 if m.fine else 16 if level == 1 else 10
    def bow(a, k=1.0):
        t = abs(a) / 2.25; w = (.052 * (1 - t ** 2.2) + .004) * k; h = (.050 * (1 - t ** 1.8) + .004) * k; s, c = math.sin(a), math.cos(a); mid = Vector((s * R * 1.12, C - c * R, 0)); out = Vector((s, -c, 0))
        return [tuple(mid + out * x * w + Vector((0, 0, z * h))) for x, z in ((.45, 1), (1, .35), (1, -.35), (.45, -1), (-.55, -.8), (-1, 0), (-.55, .8))]
    arc = [bow(-2.25 + 4.5 * i / n) for i in range(n + 1)]; m.loft(arc, [MAIN, SECOND.but(windows=lit), DARK, DARK, GUN, MAIN, MAIN])
    # The teeth of the mouth: guns and hangars around its inner edge, lit from within.
    for i in range(1, n * 2):
        a = -2.0 + 4.0 * i / (n * 2); t = abs(a) / 2.25; s, c = math.sin(a), math.cos(a); w = .052 * (1 - t ** 2.2) + .004; h = .050 * (1 - t ** 1.8) + .004; at = move(s * (R * 1.12 - w * .98), C - c * (R - w * .98), 0) @ turn(a)
        if m.far: continue
        with m.at(at):
            m.box((.010, .012, h * .9), DARK, taper=(.8, .8))
            if i % 2 and m.level < 2: m.box((.0042, .0136, h * .60), WARM if i % 4 == 1 else FIELD)
            elif m.fine: m.tube((0, 0, 0), (0, .024, 0), .0026, .0020, STEEL, 6)
        if m.fine:
            r = R + w * .72
            with m.at(move(s * (r + R * .12), C - c * r, h * .86) @ turn(a + math.pi)): turret(m, move(), .0052 if i % 3 else .0074, 2)
    # A line of the color of the House follows the crescent.
    for i in range(n):
        a, b = (-2.1 + 4.2 * (i + k) / n for k in (.04, .96)); p = []
        for q in (a, b): t = abs(q) / 2.25; h = .050 * (1 - t ** 1.8) + .004; p.append((math.sin(q) * R * 1.12, C - math.cos(q) * R, h + .0006))
        m.beam(p[0], p[1], .0095, TRIM, .003)
    with m.both():
        for y0, y1 in ((-.425, -.335), (-.325, -.235), (-.225, -.135), (-.125, -.035), (-.025, .065)): armor(m, flank, y0, y1, .16, .015, .007, MAIN, TRIM, .010); armor(m, flank, y0, y1, .86, .013, .006, MAIN, None, .010)
        battery(m, flank, -.43, .12, 34, .40, .0070); battery(m, flank, -.43, .12, 34, .66, .0062); battery(m, up, -.43, .14, 26, .80, .0060); gills(m, under, -.43, .12, 20, .30, .026, .0090); gills(m, under, -.42, .10, 15, .72, .020, .0085)
        for i in range(9): turret(m, up.at(-.42 + i * .062, .42 + .10 * (i % 2), .001), .0072, 3, yaw=.6)
        for i in range(6):
            with m.at(up.at(-.40 + i * .096, .09, .001)): m.box((.013, .088, .0022), TRIM)
        plates(m, up, -.45, .18, 90, .014, [MAIN, MAIN3, MAIN2, DARK]); plates(m, under, -.45, .18, 60, .013, [DARK, MAIN2, GUN])
        crest(m, up.at(.045, .50, .004) @ turn(math.pi / 2), .042); crest(m, up.at(-.24, .50, .004) @ turn(math.pi / 2), .042)
        with m.at(move(.112, -.40, 0)): m.loft([[(x * w, y, z * h) for x, z in ((1, .6), (1, -.6), (.3, -1), (-1, -1), (-1, 1), (.3, 1))] for y, w, h in ((-.075, .020, .030), (-.03, .030, .042), (.10, .022, .032), (.20, .006, .010))], [SECOND.but(windows=.3), DARK, GUN, DARK, MAIN, MAIN]); m.edge(0); engine(m, .001, -.082, 0, .020, .036)
        m.edge(.0008)
        with m.at(move(.055, 0, .046) @ turn(math.pi / 2 - .30, 'Y')): m.blade([(0, -.46), (0, -.30), (-.040, -.38), (-.072, -.475), (-.066, -.495), (-.024, -.475)], .0060, MAIN, .004, None, TRIM)
    # The city on its back: streets of towers on three terraces, and the bridge above all of them.
    decks(m, [(-.42, .15, .056, .056, .066, .55), (-.37, .13, .044, .065, .076, .6), (-.27, .10, .030, .075, .087, .7)], MAIN)
    count = {0: 90, 1: 16, 2: 0}[level]
    for i in range(count):
        y = m.rng.uniform(-.40, .10); x = m.rng.uniform(.004, .050) * m.rng.choice((-1, 1)); z = .086 if abs(x) < .026 and -.25 < y < .07 else .075 if abs(x) < .040 and -.35 < y < .10 else .065; h = m.rng.uniform(.008, .022) * (1.7 if abs(x) < .02 else 1); tower(m, x, y, z, m.rng.uniform(.006, .012), m.rng.uniform(.008, .022), h, .85, m.rng.choice((MAIN, SECOND, DARK)))
    m.loft([[(w, y, .085), (-w, y, .085), (-w * .72, y + d, .132), (w * .72, y + d, .132)] for y, w, d in ((-.05, .017, .008), (.050, .014, -.016))], SECOND.but(windows=.85))
    with m.at(move(0, .002, .1355)): m.box((.050, .054, .008), MAIN, TRIM, (.8, .75))
    with m.at(move(0, .0295, .1352)): m.box((.044, .002, .0036), WARM)
    mast(m, 0, -.01, .139, .046, .001); mast(m, .014, -.02, .139, .026, .001); mast(m, -.014, -.02, .139, .026, .001)
    keel = [block(y, w, .02, l, .9, .7, .5, .5, -.056) for y, w, l in ((-.38, .040, .026), (-.31, .054, .044), (.00, .048, .038), (.12, .024, .014))]; m.loft(keel, [DARK, SECOND.but(windows=.55), MAIN, DARK, MAIN, SECOND.but(windows=.55), DARK, DARK]); side = Side(keel, 1)
    with m.both(): gills(m, side, -.34, .06, 13, .45, .014, .0100, 0)
    with m.at(move(0, -.468, 0)): m.box((.142, .018, .086), DARK, taper=(.88, 1))
    m.edge(0)
    with m.both():
        for x in (.021, .061): engine(m, x, -.476, .019, .0190, .040, 16); engine(m, x, -.476, -.021, .0190, .040, 16)
    return m


def torchship(level=0):
    """Half a kilometer, lean and fast: a small head, a long neck of fuel, and one huge engine far behind the crew."""
    m = Ship(7, level); m.edge(.0020); lit = .5
    neck = [block(-.27, .034, .030, .030), block(-.20, .024, .022, .022), block(.00, .020, .018, .018), block(.10, .024, .020, .020)]; m.loft(neck, [MAIN, SECOND, DARK, DARK, DARK, SECOND, MAIN, DARK])
    head = [block(.07, .028, .024, .024), block(.12, .052, .044, .040), block(.27, .046, .038, .036), block(.42, .022, .022, .022), block(.50, .006, .006, .008)]; m.loft(head, [MAIN, SECOND.but(windows=lit), DARK, GUN, DARK, SECOND.but(windows=lit), MAIN, MAIN]); up, flank, under = Side(head, 0), Side(head, 1), Side(head, 2)
    with m.both():
        armor(m, flank, .12, .26, .5, .022, .008, MAIN, TRIM, .02); battery(m, up, .13, .36, 6, .74, .0105); gills(m, under, .13, .30, 4, .45, .026, .014)
        with m.at(move(.044, .16, -.004)): m.blade([(0, -.06), (.050, -.13), (.066, -.125), (.040, .03), (0, .10)], .012, MAIN, .006, DARK, TRIM)
        m.tube((.030, .17, -.036), (.026, .46, -.022), .0062, .0046, STEEL, 8)
        for i in range(4 if m.level < 2 else 2):
            for z in (.022, -.022):
                with m.at(move(.032, -.165 + i * (.062 if m.level < 2 else .12), z) @ turn(math.pi / 2, 'X')): m.lathe([(.0001, -.028), (.0105, -.023), (.0150, -.014), (.0150, .014), (.0105, .023), (.0001, .028)], [SECOND, SECOND, TRIM if i % 2 else SECOND, SECOND, SECOND], 10 if m.fine else 7)
        for y in (.18, .30): turret(m, up.at(y, .40, .001), .0115, 2, yaw=.3)
        plates(m, up, .10, .42, 24, .018, [MAIN, MAIN3, MAIN2]); crest(m, up.at(.235, .50, .004) @ turn(math.pi / 2), .038); 
    if m.fine:
        for i in range(8): m.tube((0, -.205 + i * .040, 0), (0, -.199 + i * .040, 0), .034, .034, DARK, 8)
    decks(m, [(.10, .28, .024, .040, .056, .7)], MAIN)
    with m.at(move(0, .175, .068)): m.box((.030, .050, .024), SECOND.but(windows=.85), MAIN, (.75, .7))
    with m.at(move(0, .1945, .074)): m.box((.024, .004, .005), WARM)
    mast(m, 0, .16, .080, .045, .0016)
    # The torch: a cage of armor around one bell.
    for i in range(6):
        with m.at(turn(i * math.pi / 3 + math.pi / 6, 'Y') @ move(.040, -.32, 0)): m.blade([(0, -.13), (.040, -.17), (.052, -.13), (.034, .02), (0, .09)], .012, MAIN if i % 2 else SECOND, .005, None, TRIM)
    m.edge(0)
    with m.at(move(0, -.31, 0) @ turn(math.pi / 2, 'X')): m.lathe([(.024, -.06), (.052, -.02), (.058, .03), (.052, .06), (.036, .075), (.044, .115), (.060, .165), (.066, .18), (.056, .18), (.044, .135), (.0001, .125)], [SECOND, MAIN, TRIM, MAIN, DARK, DARK, TRIM, GUN, GUN, JET], 24 if m.fine else 10)
    return m


# ---------------------------------------------------------------- small craft of war

def ripwing(level=0):
    """A fighter: two long forward-swept talons on a splinter of a hull."""
    m = Ship(17, level); m.edge(.006)
    m.loft([block(-.40, .050, .046, .036), block(-.12, .072, .062, .046), block(.18, .044, .040, .032), block(.50, .004, .004, .004)], [MAIN, SECOND, DARK, DARK, DARK, SECOND, MAIN, MAIN])
    with m.at(move(0, .04, .046)): m.loft([[(x, y, z) for x, z in ((.024, 0), (.015, h), (-.015, h), (-.024, 0))] for y, h in ((-.14, .010), (-.04, .036), (.12, .002))], GLASS)
    with m.both():
        with m.at(move(.05, -.16, 0) @ turn(.14, 'Y')): m.blade([(0, -.17), (.20, -.12), (.37, .16), (.385, .36), (.345, .20), (.17, .04), (0, .18)], .026, MAIN, .012, DARK, TRIM); 
        with m.at(move(.06, -.16, .013) @ turn(.14, 'Y')): m.blade([(.03, -.09), (.17, -.06), (.29, .10), (.17, .00), (.03, .06)], .008, TRIM, .004)
        m.tube((.225, -.10, -.030), (.225, .22, -.030), .014, .009, STEEL, 8); m.tube((.405, .02, -.045), (.405, .34, -.045), .011, .007, STEEL, 6)
        with m.at(move(.05, -.27, .04) @ turn(-.95, 'Y')): m.blade([(0, -.11), (.13, -.21), (.155, -.19), (.09, .0), (0, .09)], .016, SECOND, .006, None, TRIM)
        with m.at(move(.055, -.20, -.040)): m.box((.040, .30, .040), DARK, taper=(.8, .8))
    m.edge(0)
    with m.both(): engine(m, .044, -.42, .004, .040, .06, 12)
    return m


def leechcraft(level=0):
    """Small, ugly and blunt: a box full of soldiers with a ring of drills where others have a bow, and claws to hold on to a hull."""
    m = Ship(23, level); m.edge(.012); grime = [DARK, SECOND, STEEL, RUST]
    body = [block(-.36, .20, .17, .17, .7, .7), block(-.26, .25, .21, .21, .7, .7), block(.16, .25, .21, .21, .7, .7), block(.27, .20, .17, .17, .7, .7)]; m.loft(body, [MAIN, SECOND, DARK, DARK, DARK, SECOND, MAIN, MAIN]); up, flank = Side(body, 0), Side(body, 1)
    with m.at(move(0, .30, 0) @ turn(-math.pi / 2, 'X')):
        m.lathe([(.185, -.05), (.195, .05), (.165, .10), (.135, .10), (.125, .03), (.0001, .02)], [DARK, TRIM, STEEL, GUN, GUN], 20 if m.fine else 10); m.lathe([(.150, .101), (.158, .125), (.142, .125), (.150, .101)], Style('ff7a26', lamp=2.6), 20 if m.fine else 10)
        if m.fine:
            for i in range(10):
                with m.at(turn(i * math.tau / 10) @ move(.150, 0, .11)): m.box((.020, .034, .050), STEEL, taper=(.3, .5))
    for a in (.62, math.pi - .62, math.pi + .62, -.62):
        c, s = math.cos(a), math.sin(a); m.beam((c * .24, -.10, s * .20), (c * .40, .10, s * .34), .050, DARK); m.beam((c * .40, .10, s * .34), (c * .30, .46, s * .26), .040, STEEL)
        with m.at(move(c * .30, .455, s * .26)): m.box((.07, .05, .07), DARK, taper=(.4, .4))
    with m.both():
        plates(m, up, -.24, .14, 8, .11, [MAIN, MAIN2, RUST], .012); plates(m, flank, -.24, .14, 10, .10, grime, .012)
        with m.at(flank.at(-.05, .5, .012) @ turn(math.pi / 2)): m.box((.10, .20, .024), TRIM)
        with m.at(move(.255, -.22, 0)): m.box((.09, .20, .16), DARK, taper=(.7, .7))
        with m.at(move(.12, .24, .165)): m.box((.05, .05, .02), RED)
    with m.at(move(0, -.02, .235)): m.box((.16, .22, .05), DARK, SECOND, (.7, .7)); m.box((.120, .226, .014), WARM)
    m.edge(0)
    with m.both(): engine(m, .10, -.385, .06, .070, .10, 12); engine(m, .10, -.385, -.08, .055, .09, 12)
    return m


def assault(level=0):
    """The winged transport of the landings: a ramp under its chin, tubes for soldiers along its flanks, and drooping wings."""
    m = Ship(29, level); m.edge(.006)
    body = [block(-.42, .095, .100, .070), block(-.30, .135, .135, .085), block(.12, .130, .125, .085), block(.32, .105, .080, .085), block(.46, .060, .030, .070), block(.50, .040, .010, .055)]; m.loft(body, [MAIN, SECOND, DARK, GUN, DARK, SECOND, MAIN, MAIN]); up, flank = Side(body, 0), Side(body, 1)
    with m.at(move(0, .345, .066) @ turn(-.30, 'X')): m.box((.120, .115, .020), GLASS, taper=(.75, .7)); m.box((.128, .008, .014), WARM)
    with m.both():
        with m.at(move(.12, -.06, .060) @ turn(.42, 'Y')): m.blade([(0, -.22), (.16, -.30), (.31, -.27), (.33, -.16), (.14, .10), (0, .20)], .034, MAIN, .016, DARK, TRIM)
        with m.at(move(.13, -.06, .077) @ turn(.42, 'Y')): m.blade([(.05, -.17), (.17, -.22), (.24, -.17), (.12, .02), (.05, .07)], .012, TRIM, .005)
        with m.at(move(.395, -.20, -.110)): m.loft([[(x * w, y, z * w) for x, z in ((.5, 1), (1, 0), (.5, -1), (-.5, -1), (-1, 0), (-.5, 1))] for y, w in ((-.16, .036), (-.08, .050), (.10, .042), (.17, .012))], [SECOND, DARK, DARK, DARK, SECOND, TRIM]); m.edge(0); engine(m, 0, -.17, 0, .034, .05, 12)
        m.edge(.006)
        for i in range(6):
            with m.at(flank.at(-.27 + i * .080, .52, .004)): m.lathe([(.022, 0), (.022, .012), (.015, .012), (.015, -.004), (.0001, -.004)], [STEEL, DARK, GUN, RED if i % 3 == 5 else GUN], 10 if m.fine else 6)
        with m.at(move(.075, -.33, .125) @ turn(-1.10, 'Y')): m.blade([(0, -.10), (.12, -.20), (.15, -.18), (.09, .0), (0, .10)], .018, MAIN, .008, None, TRIM)
        plates(m, up, -.32, .24, 16, .055, [MAIN, MAIN3, MAIN2], .006); crest(m, up.at(-.10, .50, .008) @ turn(math.pi / 2), .085)
        m.tube((.055, .36, -.055), (.055, .54, -.055), .010, .007, STEEL, 6)
    with m.at(move(0, -.12, .140)): m.box((.080, .34, .030), SECOND, DARK, (.7, .85))
    with m.at(move(0, .28, -.082) @ turn(.10, 'X')): m.box((.120, .20, .012), STEEL); 
    m.edge(0)
    with m.both(): engine(m, .055, -.44, .030, .044, .08, 14)
    return m


def soldier(m, joints):
    """Powered armor, twice as tall as a man. It stands along z with its feet at 0, looks along y and is one unit high. Joints bend it: lean, and for each side hip, knee, arm and elbow."""
    plate, soft = MAIN, DARK
    def cut(z, w, d, y=0): return [(x * w, h * d + y, z) for x, h in ((.45, 1), (1, .35), (.9, -.45), (.4, -1), (-.4, -1), (-.9, -.45), (-1, .35), (-.45, 1))]
    def limb(rows, style): m.loft([cut(*r) for r in rows], style)
    with m.at(move(0, 0, .50) @ turn(joints.get('lean', 0), 'X')):
        limb([(-.05, .075, .062), (.03, .082, .072), (.05, .070, .060)], [SECOND, soft, soft, soft, soft, soft, soft, plate]); limb([(.04, .068, .058), (.13, .128, .094), (.25, .138, .102), (.31, .080, .064)], [plate, plate, soft, SECOND, SECOND, SECOND, soft, plate])
        with m.at(move(0, .094, .20)): m.box((.070, .020, .070), TRIM, taper=(.6, .6))
        limb([(.30, .046, .048, .01), (.34, .056, .062, .014), (.41, .050, .056, .012), (.445, .024, .030, .0)], plate)
        with m.at(move(0, .070, .372)): m.box((.060, .018, .013), Style('ffb14a', lamp=2.4))
        with m.at(move(0, -.005, .44) @ turn(math.pi / 2, 'Y')): m.blade([(.02, -.055), (-.030, -.075), (-.035, -.03), (0, .05), (.02, .055)], .010, TRIM, .004)
        with m.both():
            with m.at(move(.055, -.115, .20)): m.box((.076, .070, .20), soft, SECOND, (.8, .7)); m.tube((0, -.02, -.10), (0, -.02, -.14), .030, .036, STEEL, 8); m.tube((0, -.02, -.140), (0, -.02, -.143), .026, .026, JET, 8)
        for s in (1, -1):
            M = Matrix.Identity(4) if s > 0 else scale(-1, 1, 1); arm, elbow = joints['arms'][0 if s > 0 else 1]
            with m.at(M @ move(.165, 0, .255)):
                with m.at(turn(-.30, 'Y')): limb([(-.055, .052, .058), (.0, .074, .080), (.055, .050, .052), (.07, .02, .02)], [plate, plate, soft, soft, soft, soft, plate, TRIM])
                with m.at(turn(arm, 'X')):
                    limb([(-.155, .030, .032), (-.02, .042, .046)], [plate, soft, soft, soft, soft, soft, plate, plate])
                    with m.at(move(0, 0, -.155) @ turn(elbow, 'X')):
                        limb([(-.165, .030, .034), (-.12, .050, .054), (-.02, .042, .046), (.02, .028, .030)], [plate, SECOND, soft, soft, soft, SECOND, plate, plate])
                        if s > 0: m.tube((.0, .012, -.10), (.0, .012, -.33), .020, .015, STEEL, 8); m.tube((0, .012, -.33), (0, .012, -.332), .011, .011, COLD, 8)
    for s in (1, -1):
        M = Matrix.Identity(4) if s > 0 else scale(-1, 1, 1); hip, knee = joints['legs'][0 if s > 0 else 1]
        with m.at(M @ move(.068, 0, .47) @ turn(hip, 'X')):
            limb([(-.20, .044, .048), (-.10, .062, .070), (.02, .060, .062), (.05, .040, .045)], [plate, plate, soft, soft, soft, soft, plate, plate])
            with m.at(move(0, 0, -.205) @ turn(knee, 'X')):
                limb([(-.215, .040, .046), (-.12, .058, .068), (-.02, .048, .056), (.03, .036, .050)], [plate, plate, soft, soft, soft, soft, plate, plate])
                with m.at(move(0, .028, -.245)): m.box((.078, .150, .050), soft, plate, (.75, .7))
                if m.fine: m.tube((0, -.055, -.11), (0, -.070, -.17), .024, .030, STEEL, 8); m.tube((0, -.070, -.17), (0, -.0705, -.172), .022, .022, JET, 8)


def starshell(level=0):
    """The armor that falls in an Iron Rain, head first, with its arms laid back. It points along its fall."""
    m = Ship(13, level); m.edge(.006); m.M = move(0, -.5, 0) @ turn(-math.pi / 2, 'X') @ turn(math.pi)
    soldier(m, {'arms': ((-.32, .10), (-.32, .10)), 'legs': ((-.08, -.16), (.05, -.10))}); return m


def trooper(level=0):
    """The same armor on the ground, in the middle of a leap, with the gun arm raised. Its feet stand at the origin and it looks forwards."""
    m = Ship(14, level); m.edge(.006); soldier(m, {'lean': -.30, 'arms': ((1.05, .35), (-.55, .9)), 'legs': ((.75, -.95), (-.35, -.55))}); return m


def droppod(level=0):
    """A hivepod that carries twelve Grays to the ground, blunt end first."""
    m = Ship(15, level); m.edge(.010); m.M = turn(math.pi / 2, 'X').inverted()
    m.lathe([(.0001, .50), (.13, .47), (.24, .39), (.285, .30), (.27, .24), (.235, .10), (.165, -.30), (.11, -.38), (.0001, -.38)], [Style('ff7a30', lamp=2.2), Style('6b3a28'), DARK, TRIM, MAIN, SECOND, DARK, GUN], 12, smooth=False)
    for i in range(6):
        with m.at(turn(i * math.pi / 3) @ move(.215, 0, 0) @ turn(-.17, 'Y')): m.box((.05, .10, .40), MAIN if i % 2 else SECOND, taper=(.6, .6))
        with m.at(turn(i * math.pi / 3 + math.pi / 6) @ move(.232, 0, .04) @ turn(-.17, 'Y')): m.box((.012, .05, .14), GUN); m.box((.016, .012, .10), WARM)
    m.edge(0)
    for i in range(4):
        with m.at(turn(i * math.pi / 2) @ move(.15, 0, -.33) @ turn(math.pi, 'X') @ turn(math.pi / 2, 'X').inverted()): engine(m, 0, 0, 0, .05, .08, 10)
    for i in range(3):
        with m.at(turn(i * math.tau / 3 + .5) @ move(.12, 0, -.38) @ turn(math.pi / 2, 'X')): m.blade([(0, -.10), (.10, -.12), (.12, -.08), (.05, .12), (0, .14)], .02, TRIM, .008)
    return m


# ---------------------------------------------------------------- ships of peace

def shuttle(level=0):
    """A small lifting body for people of rank: a clean nose with a dark canopy, folded wings and two engines."""
    m = Ship(9, level); m.edge(.005)
    def cut(y, w, up, low, z=0): return [(x, y, h + z) for x, h in ((w * .34, up), (w * .78, up * .55), (w, 0), (w * .74, -low), (-w * .74, -low), (-w, 0), (-w * .78, up * .55), (-w * .34, up))]
    body = [MAIN, MAIN, SECOND, DARK, SECOND, MAIN, MAIN, TRIM]
    m.loft([cut(-.42, .12, .12, .07, .02), cut(-.34, .155, .150, .085, .015), cut(-.02, .165, .150, .090, .01), cut(.18, .145, .125, .080)], body)
    m.loft([cut(.18, .145, .125, .080), cut(.33, .110, .078, .062, -.006)], [GLASS, MAIN, SECOND, DARK, SECOND, MAIN, GLASS, GLASS]); m.loft([cut(.33, .110, .078, .062, -.006), cut(.44, .062, .040, .036, -.014), cut(.50, .018, .010, .012, -.020)], [MAIN, MAIN, SECOND, DARK, SECOND, MAIN, MAIN, MAIN])
    with m.both():
        with m.at(move(.13, -.12, .0) @ turn(.22, 'Y')): m.blade([(0, -.20), (.17, -.33), (.235, -.33), (.215, -.21), (.08, .10), (0, .20)], .034, MAIN, .02, STEEL, TRIM)
        with m.at(move(.13, -.12, .016) @ turn(.22, 'Y')): m.blade([(.04, -.17), (.17, -.27), (.175, -.19), (.08, .02), (.04, .07)], .014, TRIM, .008)
        with m.at(move(.085, -.33, .14) @ turn(-1.15, 'Y')): m.blade([(0, -.11), (.13, -.20), (.16, -.19), (.10, .0), (0, .10)], .020, TRIM, .010, None, MAIN)
        for i in range(4):
            with m.at(move(.150 - .002 * i, -.17 + i * .085, .062) @ turn(1.0, 'Y')): m.box((.030, .045, .008), DARK); m.box((.021, .034, .010), WARM)
        with m.at(move(.12, -.30, -.075)): m.box((.05, .20, .035), DARK, taper=(.8, .85))
        with m.at(move(.360, -.44, -.055)): m.box((.012, .02, .012), RED)
    with m.at(move(0, -.10, .163)): m.box((.07, .30, .022), SECOND, taper=(.6, .8)); m.box((.03, .24, .030), DARK)
    m.edge(0)
    with m.both(): engine(m, .078, -.44, .065, .050, .10, 18)
    engine(m, 0, -.43, -.005, .034, .07, 14)
    return m


def hauler(level=0):
    """A freighter of the helium trade: a block of engines, a long spine hung with tanks, and a small bridge for its crew in front."""
    m = Ship(11, level); m.edge(.002); plate, dirt = Style('5f6a78'), Style('77818c'); grime = [plate, dirt, RUST, DARK]; n = 14 if m.fine else 8 if level == 1 else 6
    if m.level < 2: m.truss((0, -.30, 0), (0, .34, 0), .045, 14 if m.fine else 5, STEEL, .14)
    else: m.beam((0, -.30, 0), (0, .34, 0), .03, STEEL)
    for i in range(6):
        y = -.235 + i * .100
        for a in range(4):
            with m.at(turn(a * math.pi / 2 + math.pi / 4, 'Y') @ move(0, y, .062) @ turn(math.pi / 2, 'X')):
                rows = [(.0001, -.044), (.022, -.039), (.036, -.025), (.0375, -.008), (.0375, .008), (.036, .025), (.022, .039), (.0001, .044)] if m.level < 2 else [(.0001, -.042), (.036, -.022), (.036, .022), (.0001, .042)]
                paint = BAND if (i + a) % 3 else TRIM; m.lathe(rows, [TANK, TANK, TANK, paint, TANK, TANK, TANK] if m.level < 2 else [TANK, paint, TANK], n)
        if m.far: continue
        with m.at(move(0, y + .05, 0) @ turn(math.pi / 2, 'X')): m.lathe([(.105, -.004), (.105, .004), (.090, .004), (.090, -.004)], RUST, 8, smooth=False, closed=True)
        for a in range(4): m.beam((0, y + .05, 0), (.097 * math.cos(a * math.pi / 2), y + .05, .097 * math.sin(a * math.pi / 2)), .009, RUST)
    with m.at(move(0, .385, 0)):
        m.loft([[(x * w, y, z * h) for x, z in ((.5, 1), (1, .4), (1, -.5), (.6, -1), (-.6, -1), (-1, -.5), (-1, .4), (-.5, 1))] for y, w, h in ((-.05, .055, .060), (.045, .058, .062), (.09, .038, .040), (.115, .020, .020))], [plate, dirt, plate.but(windows=.5), DARK, DARK, DARK, plate.but(windows=.5), dirt])
        with m.at(move(0, .035, .070)): m.box((.050, .040, .024), dirt, taper=(.7, .7))
        with m.at(move(0, .0565, .068)): m.box((.038, .004, .008), WARM)
        mast(m, .03, -.02, .055, .075, .002)
        with m.at(move(0, 0, -.060) @ turn(math.pi, 'X')): m.greeble((.08, .09, .02), grime, 8)
    with m.at(move(0, -.37, 0)):
        m.box((.15, .13, .13), plate, taper=(.9, .95))
        for s in (0, math.pi / 2, math.pi, -math.pi / 2):
            with m.at(turn(s, 'Y') @ move(0, 0, .066)): m.greeble((.12, .11, .022), grime, 9, lamp=WARM)
    with m.both():
        with m.at(move(.13, -.34, 0)): m.box((.12, .10, .006), Style('34486e')); m.box((.124, .006, .010), STEEL)
    m.edge(0)
    for x in (-.042, .042):
        for z in (-.036, .036): engine(m, x, -.450, z, .029, .05, 14)
    return m


def yacht(level=0):
    """A toy of the rich in the shape of a sailing boat, with sails and a cabin of glass, and a lantern at its stern."""
    m = Ship(31, level); m.edge(.003); sail = Style('7fb4e8', lamp=.55)
    def rib(y, w, up, low): return [(x, y, z) for x, z in ((w * .85, up), (w, up * .55), (w * .72, -low * .45), (w * .12, -low), (-w * .12, -low), (-w * .72, -low * .45), (-w, up * .55), (-w * .85, up))]
    hull = [rib(-.44, .050, .070, .030), rib(-.34, .082, .046, .062), rib(-.05, .094, .030, .080), rib(.24, .062, .042, .064), rib(.42, .020, .066, .030), rib(.50, .003, .085, -.050)]
    m.loft(hull, [TRIM, MAIN.but(windows=.5), MAIN, SECOND, MAIN, MAIN.but(windows=.5), TRIM, Style('a87c4e')])
    with m.at(move(0, -.20, .066)): m.loft([[(x * w, y, z) for x, z in ((1, 0), (.7, h), (-.7, h), (-1, 0))] for y, w, h in ((-.17, .040, .050), (.02, .052, .044), (.16, .020, .006))], Style('ffcf94', lamp=.9))
    for y, h, w in ((.10, .36, .20), (-.12, .44, .24)):
        m.tube((0, y, .03), (0, y - .02, .03 + h), .0042, .0016, Style('d9b05c'), 6)
        for s in (-1, 1):
            cloth = [(0, y - .008, .06), (s * w * .50, y - .10, .10), (s * w * .36, y - .11, .03 + h * .62), (0, y - .02, .03 + h * .97)]
            for back in (0, .003): m.face([(x, q - back, z) for x, q, z in (cloth if (s > 0) == (back == 0) else cloth[::-1])], sail)
    for i in range(8 if m.fine else 0):
        with m.both():
            with m.at(move(.070 + .012 * math.sin(i * .5), -.36 + i * .085, .062)): m.box((.004, .004, .010), WARM)
    with m.at(move(0, -.455, .100)): m.box((.020, .014, .026), Style('ff9a3c', lamp=2.4))
    m.edge(0)
    with m.both(): engine(m, .035, -.445, .012, .026, .05, 12)
    return m


def racer(level=0):
    """A racing ship like a shark, with a tail like a star that bursts."""
    m = Ship(37, level); m.edge(.004)
    body = [block(-.36, .040, .044, .036), block(-.16, .072, .074, .052), block(.10, .066, .068, .046), block(.34, .034, .032, .028), block(.50, .004, .006, .006)]; m.loft(body, [TRIM, MAIN, SECOND, SECOND, SECOND, MAIN, TRIM, TRIM], smooth=True)
    with m.at(move(0, .12, .052)): m.loft([[(x, y, z) for x, z in ((.034, 0), (.020, h), (-.020, h), (-.034, 0))] for y, h in ((-.16, .006), (-.03, .040), (.15, .000))], GLASS)
    with m.at(turn(math.pi / 2, 'Y')): m.blade([(-.060, -.12), (-.170, -.21), (-.178, -.18), (-.060, .06)], .012, TRIM, .005, None, MAIN)
    with m.both():
        with m.at(move(.055, .00, -.010) @ turn(.32, 'Y')): m.blade([(0, -.10), (.19, -.22), (.215, -.20), (.09, .02), (0, .12)], .016, TRIM, .007, SECOND, MAIN)
        for i in range(3):
            with m.at(move(.062, .10 + i * .024, .000)): m.box((.004, .008, .040), GUN)
    for i in range(9):
        with m.at(turn(i * math.tau / 9 + math.pi / 2, 'Y') @ move(.030, -.34, 0)): m.blade([(0, -.03), (.16 if i % 2 else .11, -.17), (.05, .03), (0, .06)], .007, MAIN if i % 2 else TRIM, .003)
    m.edge(0); engine(m, 0, -.385, .004, .038, .06, 16)
    return m


# ---------------------------------------------------------------- what stands on the ground below a shield. These are one unit wide or high and stand on their origin.

def skyline(level=0):
    """A city under siege, one unit across: low quarters around the edge, towers in rings, and the citadel in the middle."""
    m = Ship(41, level); m.edge(0); r = m.rng
    wall = [Style(c, windows=w) for c, w in (('b7b2a8', .5), ('9aa0aa', .62), ('c9c2b2', .45), ('6f7682', .75), ('857f78', .5))]
    def spire(x, y, w, h, style, kind):
        with m.at(move(x, y, 0) @ turn(r.uniform(0, 1.57))):
            if kind == 0:
                with m.at(move(0, 0, h / 2)): m.box((w, w * r.uniform(.6, 1.3), h), style, SECOND, (.92, .92))
            elif kind == 1:
                k = r.uniform(.5, .7)
                with m.at(move(0, 0, h * k / 2)): m.box((w, w, h * k), style, SECOND)
                with m.at(move(0, 0, h * (k + 1) / 2)): m.box((w * .62, w * .62, h * (1 - k)), style, TRIM if r.random() < .25 else SECOND, (.7, .7))
            else:
                m.loft([[(w * k * .5 * math.cos(a * math.pi / 3), w * k * .5 * math.sin(a * math.pi / 3), z * h) for a in range(6)] for z, k in ((0, 1.1), (.55, .85), (.9, .5), (1, .06))], style)
                m.beam((0, 0, h * .98), (0, 0, h * 1.12), w * .05, STEEL)
    n = {0: 900, 1: 320, 2: 110}[level]
    for i in range(n):
        q = math.sqrt((i + .5) / n); a = i * 2.39996 + r.uniform(-.1, .1); rad = .49 * q; high = .26 * math.exp(-(rad / .13) ** 2) * r.uniform(.35, 1) + .075 * math.exp(-(rad / .30) ** 2) * r.uniform(.3, 1.3) + .012 * r.uniform(.6, 1.6)
        if rad < .035: continue
        spire(rad * math.cos(a), rad * math.sin(a), r.uniform(.6, 1.2) * (.011 + .014 * math.exp(-(rad / .2) ** 2)) * (900 / n) ** .4, high, r.choice(wall), 2 if high > .1 and r.random() < .5 else r.choice((0, 0, 1)))
    # The citadel: a blade of a tower between four lower ones, on a mount of terraces.
    for k, (w, z0, z1) in enumerate(((.075, 0, .020), (.055, .020, .040), (.038, .040, .062))): m.loft([[(w * q * math.cos(a * math.pi / 4), w * q * math.sin(a * math.pi / 4), z) for a in range(8)] for z, q in ((z0, 1), (z1, .9))], [Style('d8d2c4', windows=.35), Style('e0dacb', windows=.35)] * 4)
    m.loft([[(x * w, y * w * .5, z) for x, y in ((1, 0), (.3, 1), (-.3, 1), (-1, 0), (-.3, -1), (.3, -1))] for z, w in ((.06, .024), (.22, .020), (.33, .013), (.385, .001))], [Style('e8e2d2', windows=.6), TRIM, Style('e8e2d2', windows=.6)] * 2)
    for a in range(4): x, y = .032 * math.cos(a * math.pi / 2 + .78), .032 * math.sin(a * math.pi / 2 + .78); m.loft([[(x + w * math.cos(b * math.pi / 3), y + w * math.sin(b * math.pi / 3), z) for b in range(6)] for z, w in ((.05, .010), (.15, .008), (.195, .0005))], Style('e0dacb', windows=.6))
    return m


def pylon(level=0):
    """A generator of the shield, one unit high: three claws around a burning core, on a bunker full of machines."""
    m = Ship(43, level); m.edge(.006); steel = Style('8a92a0')
    m.loft([[(w * math.cos(a * math.pi / 4 + .39), w * math.sin(a * math.pi / 4 + .39), z) for a in range(8)] for z, w in ((0, .36), (.10, .33), (.13, .24), (.24, .20))], [steel.but(windows=.3), DARK] * 4)
    for a in range(8):
        with m.at(turn(a * math.pi / 4) @ move(.30, 0, .07)): m.box((.09, .10, .14), DARK, SECOND, (.7, .8))
    for a in range(3):
        with m.at(turn(a * math.tau / 3)):
            pts = [(.20, .20, .060), (.24, .42, .050), (.19, .66, .040), (.09, .86, .028), (.045, 1.0, .010)]
            for (x0, z0, w0), (x1, z1, w1) in zip(pts, pts[1:]): m.loft([[(x + sx * w, sy * w * .8, z) for sx, sy in ((1, 1), (1, -1), (-1, -1), (-1, 1))] for x, z, w in ((x0, z0, w0), (x1, z1, w1))], [TRIM, steel, DARK, steel])
            m.beam((.16, 0, .30), (.10, 0, .52), .018, DARK)
    m.edge(0)
    m.lathe([(.0001, .22), (.075, .26), (.085, .40), (.060, .56), (.030, .72), (.0001, .80)], Style('8fd4ff', lamp=2.6), 12)
    for z in (.30, .42, .54): m.lathe([(.105, z), (.105, z + .02), (.085, z + .02), (.085, z)], DARK, 14, closed=True)
    m.greeble((.5, .5, .10), [DARK, SECOND, STEEL], 26, lamp=WARM); return m


def cannon(level=0):
    """A railgun of the walls, one unit high to its muzzle, on a tower of concrete."""
    m = Ship(47, level); m.edge(.006); stone = Style('8d8a84')
    m.loft([[(x * w, y * w, z) for x, y in ((1, .5), (.5, 1), (-.5, 1), (-1, .5), (-1, -.5), (-.5, -1), (.5, -1), (1, -.5))] for z, w in ((0, .26), (.42, .20), (.46, .24), (.52, .24))], [stone.but(windows=.35), stone] * 4)
    with m.at(move(0, 0, .56)): m.box((.30, .34, .12), DARK, SECOND, (.8, .8))
    with m.at(move(0, .02, .64) @ turn(.62, 'X')):
        m.box((.16, .30, .12), SECOND, TRIM, (.8, .9))
        for x in (-.045, .045): m.beam((x, .10, .0), (x, .66, .0), .040, STEEL); m.beam((x, .60, 0), (x, .66, 0), .055, DARK)
    m.edge(0)
    with m.at(move(.13, .17, .40)): m.box((.03, .01, .04), WARM)
    return m


SHIPS = {f.__name__: f for f in (dreadnought, destroyer, corvette, moonbreaker, torchship, ripwing, leechcraft, assault, starshell, trooper, droppod, shuttle, hauler, yacht, racer, skyline, pylon, cannon)}
LARGE = ('dreadnought', 'destroyer', 'corvette', 'moonbreaker', 'torchship', 'hauler', 'skyline')


if __name__ == '__main__':
    for name in sys.argv[1:] or SHIPS:
        more = {}
        if name in LARGE: more['mid'] = SHIPS[name](1).finish(None, reach=.10, rays=24)['body']; more['far'] = SHIPS[name](2).finish(None, reach=.10, rays=24, light=0)['body']
        print(name, SHIPS[name]().finish(os.path.join(OUT, name + '.glb'), reach=.10 if name in LARGE else .22, more=more), 'triangles', {k: len(v[0]) // 3 for k, v in more.items()}, flush=True)
