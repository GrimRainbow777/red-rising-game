"""Models for the four provinces of version 0.5: the seven peaks of Attica, the clans of the Southern Ice, the star of Hildas and the deep tanks of Ceres."""
import math
import random

from kit import TAU, cut, far, grow, ngon, rect

from famous3 import cloth, ringed


# ---------------------------------------------------------------- Attica: thorns of glass on seven peaks, and banks below them

def shard(m, x, y, r, h, lean=(0, 0), n=5, turn=0.0, z=-8, layer="curtain", tip="lampcool"):
    """One splinter of glass and steel that ends in a point."""
    at = ((0, 1), (.42, 1.04), (.70, .74), (.90, .30), (1, .03))
    out = [(ngon(r * k, n, turn + t * .5, x + lean[0] * t * t, y + lean[1] * t * t), z + (h - z) * t) for t, k in at]
    m.loft(out[:4], layer, True)
    m.loft(out[3:], "steel", cap="steel")
    if not m.far:
        for i in range(n):
            m.tube([(*o[i], q) for o, q in out], max(.35, r * .035), 4, "steel", .1)
        for t in (1, 2):
            o, q = out[t]
            for a, b in zip(o, o[1:] + o[:1]):
                m.beam((*a, q), (*b, q), .8, "steel")
    m.lights([(x + lean[0], y + lean[1], h + 1)], 1.1, "lampred" if tip == "lampred" else "lampcool")


def thorn(seed, tall, spread, count):
    @far
    def make(m):
        """A crown of glass splinters on a foot of cut stone, like thorns of ice."""
        r = random.Random(seed)
        m.loft([(ngon(spread * 1.12, 9), -14), (ngon(spread, 9), 7)], "ashlar", cap="paving")
        shard(m, 0, 0, spread * .42, tall, (r.uniform(-8, 8), r.uniform(-6, 6)), 6, tip="lampred")
        for i in range(count):
            a = i * TAU / count + r.uniform(-.3, .3)
            d = spread * r.uniform(.46, .66)
            x, y = d * math.cos(a), d * math.sin(a)
            shard(m, x, y, spread * r.uniform(.18, .28), tall * r.uniform(.34, .74), (x * r.uniform(.2, .8), y * r.uniform(.2, .8)), 5, r.uniform(0, 1), layer=r.choice(("curtain", "curtain", "strip")))
        m.box(9, 2, 9, 0, -spread * .93, 7, "gold", base=True)
        m.box(6, .5, 7, 0, -spread * .96, 7, "lamp", base=True)
        m.spill(ngon(spread * .9, 9), 10)
    return make


def door(m, r, y, z):
    """The round door of a vault, with its wheel, seen from -y."""
    with m.at(0, y, z, tilt=90):
        m.lathe([(r * 1.22, -1), (r * 1.22, .8), (r * 1.06, 1.4)], 28, "steel", cap="steel", smooth=False)
        m.lathe([(r, 1.4), (r, 2.6), (r * .9, 3)], 28, "gold", cap="steel", smooth=False)
        m.lathe([(r * .30, 3), (r * .30, 4.4)], 14, "gold", cap="gold", smooth=False)
        for i in range(8):
            a = i * TAU / 8
            c, s = math.cos(a), math.sin(a)
            m.beam((c * r * .26, s * r * .26, 3.8), (c * r * .72, s * r * .72, 3.8), .55, "gold")
            m.lathe([(r * .055, 2.6), (r * .055, 3.7)], 6, "steel", c * r * .82, s * r * .82, cap="gold")


@far
def vault_bank(m):
    """A bank like a temple, 92 by 72 m: a row of columns, and between them the round door of a vault that nobody has ever seen open."""
    m.box(96, 78, 5, 0, 0, -1, "ashlar", "paving")
    m.stairs(60, 4, 10, 8, 0, -49, 0, "marble")
    m.box(78, 52, 25, 0, 8, 4, "ashlar", "roof")
    for s in (-1, 1):
        for i in range(5 if not m.far else 3):
            x = s * (17 + i * (6 if not m.far else 12))
            m.column(22, 1.5, x, -28, 4, 10 if not m.far else 6)
            if not m.far:
                m.box(3.4, .6, 13, x, -18.2, 8, "lamp" if i % 2 else "palace", base=True)
        m.box(.6, 44, 15, s * 39.2, 8, 8, "palace", fit=True, base=True)
    m.box(86, 16, 4, 0, -25, 26, "marble", "marble", base=True)
    m.gable(90, 18, 13, 0, -25, 30, "roof", "marble", 1)
    with m.on(own=1):
        m.box(26, .4, 5, 0, -34.4, 32, "paint", base=True)
    m.box(28, 6, 24, 0, -18, 4, "marble")
    door(m, 9.5, -21.2, 16)
    m.lathe([(17, 29), (17, 38)], 20, "palace", 0, 12, smooth=False)
    m.dome(18, 15, 38, 20, 6, "gold", 0, 12, 10, "marble")
    m.lathe([(2, 52), (2, 57), (.1, 63)], 8, "gold", 0, 12)
    m.lights([(s * 13, -30, 9) for s in (-1, 1)], 1.6)
    m.spill(rect(96, 78), 8)


@far
def bank_tower(m):
    """A counting house, 142 m: pale stone in long upright bands, two steps back, and a golden crown that can be read like a price."""
    z = 0
    for w, h, l in ((42, 62, "grid"), (33, 40, "grid"), (23, 24, "strip")):
        m.prism(cut(w, w, 3), z, z + h, l, True, "roof")
        k = 5 if not m.far else 3
        for side in range(4):
            with m.at(0, 0, 0, side * 90):
                for i in range(k):
                    x = (i / (k - 1) - .5) * (w - 7)
                    m.box(1.7, 1.6, h + 3.5, x, -w / 2 - .5, z, "marble")
        z += h
    for i in range(8):
        a = i * TAU / 8
        m.loft([(rect(2.4, 2.4, 10 * math.cos(a), 10 * math.sin(a)), z), (rect(.4, .4, 7.5 * math.cos(a), 7.5 * math.sin(a)), z + 13)], "gold", cap="gold")
    m.lathe([(7, z), (7, z + 6), (2.5, z + 10), (.2, z + 18)], 12, "gold")
    m.box(20, 3, 12, 0, -21.6, 0, "marble")
    m.box(11, 1, 9, 0, -23.3, 0, "lamp", base=True)
    with m.on(own=1):
        m.box(26, .5, 4, 0, -23.6, 13, "paint", base=True)
    m.lights([(0, 0, z + 19)], 1.2, "lampred")
    m.spill(rect(44, 44), 9)


@far
def peak_fort(m):
    """The fortress on the highest peak: bare stone below, glass and metal above, and a round landing deck on an arm, like a plate in the hand of a waiter."""
    r = random.Random(11)
    rough = [r.uniform(.94, 1.08) for _ in range(12)]
    o = lambda q: [(x * k, y * k) for (x, y), k in zip(ngon(q, 12, .26), rough)]
    m.loft([(o(112), -40), (o(96), 20), (o(90), 52)], "rock", cap="paving")
    m.parapet(o(89), 52, 4, 3, "ashlar")
    m.loft([(o(70), 50), (o(63), 96)], "ashlar", cap="paving")
    m.parapet(o(62), 96, 3, 2, "ashlar")
    for i in range(12 if not m.far else 6):
        a = (i + .5) * TAU / (12 if not m.far else 6)
        for z, d in ((68, 66.5), (82, 64.5)):
            with m.at(d * math.cos(a), d * math.sin(a), z, math.degrees(a) + 90):
                m.box(12, 1.6, 2.2, 0, 0, 0, "lamp", base=True)
    for i in range(6):
        a = i * TAU / 6 + .5
        m.lathe([(9, 40), (7.5, 78), (8.6, 80), (8.6, 84)], 10, "ashlar", 86 * math.cos(a), 86 * math.sin(a), cap="roof", smooth=False)
    shard(m, 0, 6, 27, 262, (6, 8), 6, z=92, tip="lampred")
    for x, y, q, h, l in ((-30, -8, 15, 190, (-10, -4)), (31, -4, 16, 206, (12, -4)), (-14, 34, 14, 170, (-6, 14)), (22, 34, 13, 158, (8, 14)), (0, -30, 12, 148, (0, -8)), (-44, 20, 9, 132, (-10, 4)), (46, 22, 9, 138, (10, 4))):
        shard(m, x, y, q, h, l, 5, x * .1, z=92)
    m.box(26, 10, 30, 0, -92, 4, "ashlar", "roof")
    m.box(14, 1, 22, 0, -97.2, 4, "armor", base=True)
    m.box(1, 1.2, 22, 0, -97.4, 4, "lamp", base=True)
    with m.on(own=1):
        for s in (-1, 1):
            m.box(8, .6, 26, s * 20, -88, 22, "paint", base=True)
    m.stairs(22, 4, 14, 6, 0, -106, 0, "ashlar")
    # The deck on its arm.
    m.loft([(rect(18, 16, 80, -6), 60), (rect(18, 16, 80, -6), 74)], "concrete", cap="roof")
    m.box(96, 12, 7, 128, -6, 62, "steel", "paving", base=True)
    m.beam((88, -6, 34), (150, -6, 62), 5, "steel")
    m.lathe([(5, 52), (30, 63), (40, 66), (40, 70)], 28, "steel", 196, -6, cap="paving")
    m.lathe([(33, 70.1), (33, 70.7), (31, 70.7), (31, 70.1)], 28, "lamp", 196, -6, smooth=False)
    m.lights([(196 + 39 * math.cos(i * TAU / 8), -6 + 39 * math.sin(i * TAU / 8), 71.5) for i in range(8)], 1.3, "lampred")


@far
def gondola(m):
    """A cabin on a rope. The rope is at 0."""
    m.tube([(0, -1.2, .1), (0, 0, -.4), (0, 0, -3)], .16, 5, "steel")
    m.box(1, 3, .7, 0, 0, -.35, "steel", base=True)
    m.prism(cut(3, 5.4, .7), -6.4, -5.2, "armor", base=True)
    m.prism(cut(3, 5.4, .7), -5.2, -3.7, "lamp", cap="steel")
    m.prism(cut(3.2, 5.6, .8), -3.7, -3, "steel")


@far
def snow_plow(m):
    """A truck with a blade as wide as its street, and an orange lamp that never rests."""
    with m.on(dirt=.3):
        m.box(3.2, 8.4, 1.2, 0, .4, .7, "armor", base=True)
        m.box(3.2, 2.8, 2.2, 0, -2, 1.9, "paint", "steel")
        m.box(3.3, .2, 1, 0, -3.4, 2.7, "lampcool", base=True)
        m.loft([(rect(3.2, 4.6, 0, 2.3), 1.9), (rect(3.6, 5, 0, 2.3), 3.6)], "corrugated", cap="roof")
        for a, b in (((-2.9, -5.1, .2), (-2.9, -5.6, 1.9)),):
            m.quad(a, (2.9, -6.3, .2), (2.9, -6.8, 1.9), b, None, "steel")
            m.quad(b, (2.9, -6.8, 1.9), (2.9, -6.3, .2), a, None, "rust")
        m.beam((0, -3.4, 1), (0, -5.7, 1), .5, "steel")
        for s in (-1, 1):
            for y in (-2.4, 1.6, 3.6):
                with m.at(s * 1.75, y, .75, roll=90):
                    m.lathe([(.75, -.25), (.75, .25)], 10, "rust", cap="steel")
    m.box(1.4, .5, .4, 0, -2, 4.2, "lamp", base=True)


# ---------------------------------------------------------------- the Southern Ice: twisted spires, halls and longships

def rope(m, path, n, rnd, layer="rock"):
    """A strand of rock through points (x, y, z, radius), rough and without a round edge anywhere."""
    f = [[rnd.uniform(.86, 1.14) for _ in range(n)] for _ in path]
    rings = [[(x + q * f[i][j] * math.cos(j * TAU / n + i * .12), y + q * f[i][j] * math.sin(j * TAU / n + i * .12), z) for j in range(n)] for i, (x, y, z, q) in enumerate(path)]
    with m.on(smooth=True):
        for a, b in zip(rings, rings[1:]):
            for j in range(n):
                k = (j + 1) % n
                m.quad(a[j], a[k], b[k], b[j], None, layer)
    m.face(rings[-1], None, layer)


def nest(m, x, y, z, r):
    """A nest of broken pines, wide enough for something with wings of ten meters."""
    m.lathe([(r * .55, z - 2), (r, z + .6), (r * .94, z + 2.2), (r * .62, z + 1.2)], 11, "rust", x, y, cap="marble", smooth=False)
    if not m.far:
        for i in range(12):
            a = i * TAU / 12 + .2
            m.beam((x + r * .8 * math.cos(a), y + r * .8 * math.sin(a), z + 1), (x + r * 1.35 * math.cos(a + .7), y + r * 1.35 * math.sin(a + .7), z + 2.2 + i % 3), .35, "rust")


def spire(seed, tall, wide, strands, turns, home=True):
    @far
    def make(m):
        """Pillars of black rock that a slow fire has twisted around each other. People live in them behind iron doors, and griffins on top."""
        r = random.Random(seed)
        n = 7 if not m.far else 5
        steps = 13 if not m.far else 6
        for s in range(strands):
            a0, own = s * TAU / strands, r.uniform(.72, 1.0) if s else 1.0
            path = []
            for i in range(steps + 1):
                t = i / steps
                h = -26 + (tall * own + 26) * t
                a = a0 + turns * TAU * t * own
                d = wide * (.60 * (1 - t) ** .8 + .10)
                path.append((d * math.cos(a), d * math.sin(a), h, wide * (.52 * (1 - t) ** .75 + .11)))
            rope(m, path, n, r)
            x, y, z, q = path[-1]
            if s % 2 == 0:
                nest(m, x, y, z, max(6, q * 1.25))
            if home:
                # Windows, a few at each height, on the outer side of the strand.
                for i in range(2, steps - 1, 1 if not m.far else 2):
                    x, y, z, q = path[i]
                    a = math.atan2(y, x) + r.uniform(-.5, .5)
                    for k in range(r.choice((1, 2, 3)) if not m.far else 1):
                        b = a + (k - 1) * 3.4 / q
                        with m.at(x + q * .98 * math.cos(b), y + q * .98 * math.sin(b), z + r.uniform(-4, 4), math.degrees(b) + 90):
                            m.box(1.7, 3, 3.2, 0, .4, 0, "lamp", "rock", base=True)
        if home:
            m.box(15, 10, 17, 0, -wide * 1.02, -4, "ashlar", "rock")
            m.box(9, 1, 12, 0, -wide * 1.02 - 5.2, 0, "armor", base=True)
            m.box(.8, 1.2, 12, 0, -wide * 1.02 - 5.3, 0, "lamp", base=True)
            for s in (-1, 1):
                fire(m, s * 8, -wide * 1.02 - 9, 0, .9)
            m.stairs(16, 2, 5, 4, 0, -wide * 1.02 - 7, -2, "ashlar")
        rope(m, [(0, 0, -26, wide * .8), (0, 0, tall * .3, wide * .42), (0, 0, tall * .62, wide * .14)], n, r)
    return make


def fire(m, x, y, z, s=1.0, glow=True):
    """An iron bowl on three legs in which seal oil burns."""
    for i in range(3):
        a = i * TAU / 3 + .5
        m.beam((x + 1.5 * s * math.cos(a), y + 1.5 * s * math.sin(a), z), (x + .7 * s * math.cos(a), y + .7 * s * math.sin(a), z + 3 * s), .22 * s, "rust")
    m.lathe([(.5 * s, z + 2.6 * s), (1.5 * s, z + 3.4 * s), (1.6 * s, z + 3.8 * s)], 9, "rust", x, y, cap="lamp")
    for i in range(4 if not m.far else 1):                          # tongues of flame that lean around each other
        a = i * TAU / 4 + x
        c, d, h = .5 * s * math.cos(a), .5 * s * math.sin(a), (2.6, 1.7, 3.2, 2.1)[i] * s
        m.tube([(x + c, y + d, z + 3.6 * s), (x + c * 1.5, y + d * 1.4, z + 3.6 * s + h * .35), (x + c * .9 - d * .5, y + d * .9 + c * .5, z + 3.6 * s + h * .7), (x + c * .3 - d * .4, y + d * .3 + c * .4, z + 3.6 * s + h)], .62 * s, 6, "lamp", .04)
    if glow:
        m.pool(9 * s, x, y, .14)


@far
def brazier(m):
    """A bowl of burning seal oil, 7 m high. Its smoke smells of the sea."""
    m.lathe([(2.4, 0), (2, .8)], 8, "ashlar", cap="ashlar", smooth=False)
    fire(m, 0, 0, .8)


def boat_roof(m, w, d, z, h, lift, layer="roof", rows=9):
    """A roof like a ship turned over: its ridge climbs towards both ends, and its sides belly out."""
    rows = rows if not m.far else 5
    prof = ((-1, 0), (-.93, .36), (-.62, .74), (0, 1), (.62, .74), (.93, .36), (1, 0))
    sec = []
    for i in range(rows):
        t = i / (rows - 1) * 2 - 1
        k = 1 - .16 * t * t
        sec.append([(x * w / 2 * k, t * d / 2 * (1 + .05 * q), z + q * h + lift * q * t ** 4) for x, q in prof])
    for a, b in zip(sec, sec[1:]):
        for j in range(len(prof) - 1):
            m.quad(a[j], b[j], b[j + 1], a[j + 1], None, layer)
    m.face(sec[0], None, "rust")
    m.face(sec[-1][::-1], None, "rust")
    return sec


def beast(m, x, y, z, s, side=-1):
    """The carved head of a beast at the end of a beam. It looks to -y, or to +y with side 1."""
    m.tube([(x, y - side * 3 * s, z - 3 * s), (x, y + side * .5 * s, z), (x, y + side * 2.2 * s, z + 2.6 * s), (x, y + side * 1.6 * s, z + 4.6 * s)], .75 * s, 5, "rust", .5 * s)
    m.loft([(rect(1.3 * s, 1.3 * s, x, y + side * 1.7 * s), z + 4.1 * s), (rect(1.1 * s, 3.2 * s, x, y + side * 2.7 * s), z + 5 * s), (rect(.7 * s, 1.4 * s, x, y + side * 2.2 * s), z + 5.9 * s)], "rust", cap="rust", base=True)
    for q in (-1, 1):
        m.beam((x + q * .4 * s, y + side * 1.4 * s, z + 5.6 * s), (x + q * 1.1 * s, y + side * .2 * s, z + 7.4 * s), .22 * s, "marble")


@far
def ice_hall(m):
    """A long hall of a clan, 20 by 54 m, under a roof like a ship turned over. Light falls out of its one door."""
    m.box(19, 48, 3.6, 0, 0, -1.4, "ashlar")
    boat_roof(m, 21, 54, 1.8, 11.6, 4)
    for s in (-1, 1):
        beast(m, 0, s * 27, 15.5, .9, s)
        for i in range(7 if not m.far else 3):
            y = (i / (6 if not m.far else 2) - .5) * 42
            m.beam((s * 11.8, y, -1), (s * 9.6, y, 6.4), .5, "rust")
            if not m.far and i % 2:
                with m.at(s * 11.7, y + 3.4, 3.4, s * 90, tilt=74):
                    with m.on(own=1):
                        m.lathe([(1.35, 0), (1.2, .3), (.3, .55)], 9, "paint", cap="steel", smooth=False)
    m.box(6.4, 2.4, 7.4, 0, -26.6, -.4, "ashlar", "rust")
    m.box(3.8, .4, 5.2, 0, -27.9, 0, "lamp", base=True)
    m.box(3, 4, 2.2, 0, 4, 13, "rust")
    m.pool(9, 0, -31)
    fire(m, 7, -31, 0, .6)


@far
def chief_hall(m):
    """The hall of the king of a tribe, 46 by 122 m: three roofs above each other, posts carved as beasts, and a door for giants."""
    m.prism(cut(58, 136, 8), -8, 3, "ashlar", cap="paving")
    m.box(40, 108, 12, 0, 0, 3, "ashlar")
    boat_roof(m, 48, 122, 11, 15, 5, rows=11)
    m.box(24, 90, 9, 0, 0, 22, "rust")
    boat_roof(m, 31, 100, 29, 12, 6, rows=9)
    m.box(12, 56, 6, 0, 0, 38, "rust")
    boat_roof(m, 18, 66, 43, 10, 7, rows=7)
    for s in (-1, 1):
        beast(m, 0, s * 61, 29, 1.7, s)
        beast(m, 0, s * 50, 45, 1.5, s)
        beast(m, 0, s * 33, 58, 1.3, s)
        for i in range(9 if not m.far else 4):
            y = (i / (8 if not m.far else 3) - .5) * 100
            m.loft([(rect(3, 3, s * 27, y), 3), (rect(2, 2, s * 23, y), 18)], "rust", cap="rust")
        if not m.far:
            for i in range(8):
                m.box(.5, 3, 4, s * 20.1, -44 + i * 12.6, 6, "lamp", base=True)
                m.box(.5, 2.4, 3, s * 12.1, -38 + i * 10.8, 25, "lamp", base=True)
        fire(m, s * 15, -74, 0, 2)
    m.stairs(22, 3, 9, 6, 0, -71, 0, "ashlar")
    m.box(18, 5, 19, 0, -60, 3, "ashlar", "rust")
    m.box(11, .6, 14, 0, -62.8, 3, "lamp", base=True)
    for s in (-1, 1):
        m.box(5.4, 5.4, 13, s * 8.4, -66, 3, "armor", base=True)
    with m.on(own=1):
        for s in (-1, 1):
            m.box(4, .4, 13, s * 12.6, -59, 7, "paint", base=True)
    m.spill(rect(58, 136), 9)


@far
def longship(m):
    """A longship, 48 m, with a square sail in the color of whoever rules. The water is at 0."""
    st = [(-23, .3, 5.6, 3.2), (-19, 1.7, 3.6, 1), (-11, 3.6, 2.4, -.8), (0, 4.4, 2.1, -1.2), (11, 3.8, 2.4, -.8), (19, 1.8, 3.7, 1), (23, .3, 5.8, 3.4)]
    ring = lambda y, w, g, k: [(-w, y, g), (-w * .82, y, (g + k) / 2 - .4), (0, y, k), (w * .82, y, (g + k) / 2 - .4), (w, y, g)]
    rs = [ring(*s) for s in st]
    for a, b in zip(rs, rs[1:]):
        for j in range(4):
            m.quad(a[j], a[j + 1], b[j + 1], b[j], None, "rust")
            m.quad(b[j], b[j + 1], a[j + 1], a[j], None, "rust")
        m.quad((-a[4][0] * .8, a[0][1], .9 + a[0][2] * .1), (a[4][0] * .8, a[0][1], .9 + a[0][2] * .1), (b[4][0] * .8, b[0][1], .9 + b[0][2] * .1), (-b[4][0] * .8, b[0][1], .9 + b[0][2] * .1), None, "rust")
    beast(m, 0, -23, 6.6, .85, -1)
    beast(m, 0, 23, 6.2, .7, 1)
    m.tube([(0, 0, .8), (0, 0, 24)], .34, 6, "rust", .2)
    m.tube([(-8.5, -.5, 21), (8.5, -.5, 21)], .24, 5, "rust")
    with m.on(own=1):
        for i in range(4):
            x0, x1 = -8 + i * 4, -4 + i * 4
            b = lambda x, t: -1 - 3.2 * math.sin(t * math.pi * .8) * (1 - (x / 11) ** 2)
            for t0, t1 in ((0, .5), (.5, 1)):
                cloth(m, [(x0, b(x0, t1), 21 - 13.5 * t1), (x1, b(x1, t1), 21 - 13.5 * t1), (x1, b(x1, t0), 21 - 13.5 * t0), (x0, b(x0, t0), 21 - 13.5 * t0)])
    for s in (-1, 1):
        for i in range(9 if not m.far else 0):
            y = -13 + i * 3.2
            w = 4.45 - abs(y) ** 2 * .0055
            with m.at(s * w, y, 2.5, s * 90, tilt=80):
                m.lathe([(.95, 0), (.8, .2), (.2, .42)], 7, ("steel", "gold", "rust")[i % 3], smooth=False)
            m.beam((s * w, y, 2), (s * (w + 5.5), y - 1.2, -.4), .14, "rust")
    m.lights([(0, 21.4, 7.6)], .8, "lamp")


@far
def howl_stone(m):
    """A face of stone, 15 m, with an open mouth in which a fire burns. When the wind stands right, it screams."""
    m.loft([(cut(11, 9, 3), -3), (cut(10, 8, 3), 4), (cut(11, 8.6, 3), 9), (cut(8.6, 7, 2.6), 14), (cut(5, 4.4, 1.4), 16.5)], "rock", cap="rock")
    m.loft([(rect(9.6, 2, 0, -4.2), 9.8), (rect(8.6, 3, 0, -4.4), 11), (rect(7, 1.4, 0, -3.6), 12.4)], "rock", cap="rock", base=True)
    m.loft([(rect(2.4, 1.6, 0, -4.8), 6.6), (rect(1.3, 1.4, 0, -4.4), 10)], "rock", cap="rock", base=True)
    for s in (-1, 1):
        m.box(2, .6, 1.5, s * 2.5, -4.35, 8.1, "vent", base=True)
        m.loft([(rect(2, 2, s * 4.3, -3.8), 1), (rect(1.6, 1.8, s * 4, -4), 7)], "rock", cap="rock")
    m.prism([(-2.7, -4.9), (2.7, -4.9), (2.7, -4), (-2.7, -4)], 1.2, 6, "vent", cap="rock", base=True)
    m.box(3.4, .3, 3, 0, -5, 1.6, "lampred", base=True)
    m.pool(8, 0, -8, .14, .8, "lampred")


def griffin(rest):
    @far
    def make(m):
        """A white griffin, 14 m from wing to wing. It flies to -y."""
        def skin(rows, n, layer="paint"):
            rs = [[(w * math.cos(j * TAU / n), y - (h * .5 if y < -3 else 0) * math.sin(j * TAU / n), c + h * math.sin(j * TAU / n)) for j in range(n)] for y, w, h, c in rows]
            with m.on(smooth=True):
                for a, b in zip(rs, rs[1:]):
                    for j in range(n):
                        k = (j + 1) % n
                        m.quad(a[j], b[j], b[k], a[k], None, layer)
            m.face(rs[0], None, layer)
            m.face(rs[-1][::-1], None, layer)
        n = 10 if not m.far else 5
        both = lambda p, layer="paint": (m.face(p, None, layer), m.face(p[::-1], None, layer))
        skin([(-4.9, .22, .24, 2.0), (-4.7, .52, .55, 2.05), (-4.2, .66, .70, 2.05), (-3.6, .60, .74, 1.75), (-2.8, .78, .95, 1.15), (-1.8, 1.18, 1.25, .55), (-.4, 1.22, 1.22, .28), (1.2, 1.0, 1.05, .22), (2.6, .92, .98, .18), (3.6, .42, .5, .2)], n)
        skin([(-6.0, .06, .10, 1.15), (-5.75, .16, .26, 1.45), (-5.3, .24, .36, 1.85), (-4.8, .30, .34, 2.0)], 6, "gold")
        for s in (-1, 1):
            m.lathe([(.12, 2.18), (.02, 2.36)], 5, "vent", s * .5, -4.75)
            m.beam((s * .3, -4.0, 2.6), (s * .42, -3.3, 3.2), .22, "paint", .06)
            # The arm of the wing, the wing itself in three parts, and the long feathers at its end.
            if rest:
                front = [(s * .9, -2.0, 1.3), (s * 1.9, -1.4, 2.9), (s * 1.9, 1.2, 2.2), (s * 1.3, 4.4, .9)]
                back = [(s * 1.0, -.6, .1), (s * 1.8, .2, .4), (s * 1.6, 2.4, .5), (s * 1.0, 4.8, .5)]
            else:
                front = [(s * .9, -2.0, 1.1), (s * 3.2, -3.0, 2.5), (s * 5.4, -2.5, 2.9), (s * 7.3, -1.2, 2.6)]
                back = [(s * .9, .8, .8), (s * 3.0, .9, 1.7), (s * 5.1, 1.0, 2.2), (s * 6.8, 1.1, 2.3)]
            for i in range(3):
                both([front[i], front[i + 1], back[i + 1], back[i]])
            m.tube(front, .30, 6, "paint", .10)
            if not m.far:
                for i in range(12 if not rest else 6):
                    t = i / (11 if not rest else 5) * 2.999
                    k = int(t)
                    root = [a + (b - a) * (t - k) for a, b in zip(back[k], back[k + 1])]
                    q = (t / 3) ** 2
                    long_ = 1.1 + 1.5 * q
                    tip = (root[0] + s * long_ * q * 1.3, root[1] + long_, root[2] - .12)
                    both([(root[0] - s * .30, root[1] - .3, root[2] + .03), (root[0] + s * .30, root[1] - .3, root[2] + .03), tip])
            fold = -1 if rest else 1
            m.tube([(s * .6, -1.9, -.3), (s * .75, -2.2, -1.3), (s * .75, -2.2 + .9 * fold, -2.0)], .30, 6, "gold", .13)
            m.tube([(s * .7, 2.3, .1), (s * .85, 2.9, -1.0), (s * .85, 2.9 + 1.1 * fold, -1.7)], .42, 6, "paint", .16)
        m.tube([(0, 3.4, .25), (0, 5.2, .1), (0, 6.6, .5)], .16, 5, "paint", .07)
        both([(-.55, 7.5, .6), (0, 6.3, .5), (.55, 7.5, .6), (0, 7.2, .7)])
    return make


@far
def gods_mount(m):
    """The house of those whom the tribes take for gods: a pyramid of black glass among eight towers with bridges as thin as threads, 380 m wide."""
    m.loft([(ngon(230, 12), -70), (ngon(196, 12, .1), -6), (ngon(188, 12), 0)], "rock", cap="paving")
    m.loft([(rect(150, 150), 0), (rect(4, 4), 168)], "armor", cap="lampcool")
    for z in (34, 76, 118):
        w = 150 - 146 * z / 168
        m.loft([(rect(w + .8, w + .8), z), (rect(w - .6, w - .6), z + 1.6)], "lampcool")
    for s in range(4):
        with m.at(0, 0, 0, s * 90 + 45):
            m.beam((105, 0, 0), (2, 0, 170), 2.4, "gold")
        with m.at(0, 0, 0, s * 90):
            m.box(14, 6, 22, 0, -76, 0, "armor")
            m.box(7, .6, 16, 0, -79.2, 0, "lampcool", base=True)
    top = []
    for i in range(8):
        a = i * TAU / 8 + TAU / 16
        x, y, h = 158 * math.cos(a), 158 * math.sin(a), (150, 206, 170, 232, 160, 214, 176, 196)[i]
        m.loft([(ngon(13, 6, a, x, y), -4), (ngon(10.5, 6, a, x, y), h * .72), (ngon(12.5, 6, a, x, y), h * .76), (ngon(.6, 6, a, x, y), h + 26)], "armor", cap="steel")
        m.lathe([(12.7, h * .765), (12.2, h * .79)], 6, "lampcool", x, y, a, smooth=False)
        m.lights([(x, y, h + 27)], 1.6, "lampred")
        top.append((x, y, h * .58))
    for a, b in zip(top, top[1:] + top[:1]):
        m.beam(a, b, 2.2, "steel")
    for p in top[::2]:
        m.beam(p, (p[0] * .28, p[1] * .28, p[2]), 1.8, "steel")
    m.stairs(40, 22, 60, 12, 0, -200, -22, "ashlar")


# ---------------------------------------------------------------- the Belt: Hildas and Ceres

def bowl(m, r, x, y, z, turn, tilt):
    """A dish that listens."""
    with m.at(x, y, z, turn, tilt=tilt):
        m.lathe([(0, 0), (r * .5, r * .08), (r * .86, r * .26), (r, r * .40)], 20, "marble")
        m.lathe([(r, r * .40), (r * .84, r * .22), (r * .5, r * .04), (0, -r * .05)], 20, "steel")
        for i in range(3):
            a = i * TAU / 3
            m.beam((r * .8 * math.cos(a), r * .8 * math.sin(a), r * .24), (0, 0, r * .85), r * .03, "steel")
        m.lights([(0, 0, r * .85)], r * .06, "lampred")


@far
def relay_mast(m):
    """The mast that every message to the Rim passes, 470 m of open steel with dishes on it that look both ways."""
    m.loft([(ngon(44, 8), -20), (ngon(36, 8), 8), (ngon(30, 8), 30)], "armor", cap="steel")
    ringed(m, 33, 14, 6, 5, 24)
    m.lathe([(38.2, 16), (38.2, 18.4)], 24, "lamp", smooth=False)
    w = 26
    for z0, z1, w in ((30, 170, 26), (170, 300, 17), (300, 400, 9)):
        m.truss((0, 0, z0), (0, 0, z1), w, 9 if not m.far else 4, 1.5 if w > 12 else .9, "steel")
        m.lathe([(w * .85, z1 - 4), (w * 1.0, z1), (w * 1.0, z1 + 5), (w * .7, z1 + 8)], 16, "armor", cap="steel", smooth=False)
        m.lathe([(w * 1.01, z1 + 1.6), (w * 1.01, z1 + 3.2)], 16, "lampcool", smooth=False)
    m.loft([(ngon(3, 6), 400), (ngon(.3, 6), 470)], "steel", cap="steel")
    m.tube([(0, 0, 30), (0, 0, 398)], 2.4, 8, "rust")
    for r, z, turn, tilt in ((34, 190, 20, 62), (30, 196, 205, 66), (22, 318, 70, 58), (20, 322, 250, 60), (15, 392, 160, 70), (15, 394, -20, 64), (19, 120, 120, 70), (19, 116, -65, 72)):
        a = math.radians(turn - 90)
        d = 15 + r * .4
        bowl(m, r, d * math.cos(a), d * math.sin(a), z, turn, tilt)
        m.beam((0, 0, z - 6), (d * math.cos(a), d * math.sin(a), z), 2, "steel")
    with m.on(own=1):
        m.lathe([(36.8, 9), (31, 28)], 8, "paint", smooth=False)
    m.lights([(0, 0, 471), (0, 0, 309), (0, 0, 180)], 2, "lampred")


@far
def berth(m):
    """A berth for one long hauler: two arms with clamps and hoses, and a customs house at their root. It is open to -y, 92 by 190 m, and the ship lies at 26 m."""
    m.box(92, 30, 44, 0, 78, 0, "armor", "steel", base=True)
    m.box(60, 1, 14, 0, 62.6, 22, "strip", fit=True, base=True)
    with m.on(own=1):
        m.box(40, 1, 7, 0, 62.4, 8, "paint", base=True)
    for s in (-1, 1):
        m.box(12, 160, 12, s * 40, -14, 20, "armor", "steel", base=True)
        m.box(1, 150, 2, s * 33.6, -14, 25, "lampcool", base=True)
        m.truss((s * 40, -90, 38), (s * 40, 60, 38), 10, 10 if not m.far else 4, .8, "steel")
        m.box(16, 14, 26, s * 40, -94, 13, "armor", "steel", base=True)
        m.lights([(s * 40, -102, 40), (s * 40, -102, 14)], 2, "lampred")
        for i in range(4):
            y = -66 + i * 34
            m.box(9, 8, 8, s * 30, y, 22, "rust", base=True)
            m.beam((s * 26, y, 26), (s * 14, y, 26), 2.4, "steel")
            if not m.far:
                m.tube([(s * 36, y + 14, 34), (s * 26, y + 14, 42), (s * 16, y + 15, 38), (s * 11, y + 16, 31)], .8, 6, "rust")
        m.lathe([(8, 0), (8, 14), (4, 19)], 14, "marble", s * 30, 80, cap="steel")
    m.box(20, 20, 20, 0, 80, 44, "strip", "steel", fit=True)
    m.lights([(0, 80, 66)], 1.6, "lampred")


@far
def long_gun(m):
    """A gun with two barrels, 74 m, that follows whatever comes near."""
    m.lathe([(24, -10), (22, 4), (18, 10)], 20, "armor", cap="steel", smooth=False)
    m.lathe([(18.5, 6), (18.5, 8)], 20, "lampred", smooth=False)
    m.loft([(cut(30, 34, 7, 0, 2), 10), (cut(28, 30, 7, 0, 4), 22), (cut(18, 18, 5, 0, 8), 28)], "armor", cap="steel")
    with m.on(own=1):
        m.box(20, .8, 5, 0, 19.6, 12, "paint", base=True)
    with m.at(0, -8, 18, tilt=-9):
        for s in (-1, 1):
            m.box(8, 16, 8, s * 7, -4, -4, "steel", base=True)
            for a, b, q in ((0, -26, 2.6), (-26, -52, 1.9)):
                m.beam((s * 7, a, 0), (s * 7, b, 0), q * 1.8, "armor")
            m.box(4.6, 5, 4.6, s * 7, -51, -2.3, "steel", base=True)
    m.tube([(9, 8, 28), (9, 8, 44)], .3, 5, "steel")
    m.lights([(9, 8, 45)], 1, "lampred")


@far
def deep_tank(m):
    """A tank for helium-3, 78 m high and 42 m wide, white with frost at the foot, where it is colder than the ice around it."""
    m.lathe([(23, 0), (23, 3), (21, 4)], 24, "concrete", cap="concrete", smooth=False)
    m.lathe([(17, 4), (20.5, 10), (21, 14)], 24, "marble")
    m.lathe([(21, 14), (21, 60)], 24, "armor")
    m.lathe([(21, 60), (19, 68), (13, 74), (5, 77), (0, 77.6)], 24, "steel")
    for z in (20, 34, 48, 59):
        ringed(m, 21, z, 1.8, 1, 24)
    with m.on(own=1):
        m.lathe([(21.25, 38), (21.25, 45)], 24, "paint", smooth=False)
    for i in range(10 if not m.far else 5):
        a = i * TAU / (10 if not m.far else 5)
        m.beam((25 * math.cos(a), 25 * math.sin(a), 0), (21.4 * math.cos(a), 21.4 * math.sin(a), 20), 1.3, "steel")
    m.tube([(0, 0, 77), (0, 0, 82), (14, -14, 82), (19, -19, 76), (19, -19, 0)], 1.4, 8, "rust")
    m.box(5, 4, 9, 0, -23, 0, "concrete")
    m.box(3, .4, 5, 0, -25.1, 1, "lampcool", base=True)
    if not m.far:
        for z in (22, 36, 50):
            m.truss((-3, -23.6, z - 14), (3, -23.6, z), 1.2, 4, .2, "steel")
        m.box(4, .3, 3, 0, -22.3, 30, "lamp", base=True)
    m.lights([(0, 0, 83), (0, -23, 62)], 1.1, "lampred")


MODELS = {
    "thorn_a": thorn(1, 244, 40, 6), "thorn_b": thorn(2, 186, 30, 5), "thorn_c": thorn(4, 124, 38, 8), "vault_bank": vault_bank, "bank_tower": bank_tower, "peak_fort": peak_fort, "gondola": gondola, "snow_plow": snow_plow,
    "spire_twist_a": spire(1, 430, 46, 5, .62), "spire_twist_b": spire(2, 300, 34, 4, .74), "spire_twist_c": spire(3, 176, 24, 3, .55), "spire_twist_d": spire(5, 250, 26, 4, .9, False),
    "brazier": brazier, "ice_hall": ice_hall, "chief_hall": chief_hall, "longship": longship, "howl_stone": howl_stone, "griffin": griffin(False), "griffin_nest": griffin(True), "gods_mount": gods_mount,
    "relay_mast": relay_mast, "berth": berth, "long_gun": long_gun, "deep_tank": deep_tank,
}
