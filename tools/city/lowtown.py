"""The lower city: tenements that grew on top of each other, workshops, pipes and lamps."""
import math
import random

from kit import TAU, cut, far, grow, ngon, rect


def shacks(m, w, d, z, n, seed=0):
    """Sheds built on a roof."""
    r = random.Random(f"{m.name}s{seed}")
    for i in range(n):
        a, b, h = r.uniform(3.4, 6), r.uniform(3.4, 6), r.uniform(2.6, 4.4)
        x, y = r.uniform(-.5, .5) * (w - a), r.uniform(-.5, .5) * (d - b)
        with m.at(x, y, z, r.uniform(-6, 6)):
            m.box(a, b, h, 0, 0, 0, r.choice(("patch", "corrugated", "patch")), fit=True)
            m.quad((-a / 2 - .4, -b / 2 - .4, h), (a / 2 + .4, -b / 2 - .4, h), (a / 2 + .4, b / 2 + .4, h + .9), (-a / 2 - .4, b / 2 + .4, h + .9), None, "corrugated")


def balconies(m, x0, x1, y, z0, floors, step=3.25, every=1, seed=0):
    """Iron balconies with washing, on a wall that faces -y."""
    if m.far:
        return
    r = random.Random(f"{m.name}b{seed}")
    n = int((x1 - x0) // 3.3)
    for f in range(floors):
        for i in range(n):
            if r.random() > .45:
                continue
            x, z = x0 + (i + .5) * (x1 - x0) / n, z0 + f * step
            m.box(2.8, 1.2, .15, x, y - .6, z, "rust", base=True)
            m.box(2.8, .08, .9, x, y - 1.16, z + .15, "corrugated" if r.random() < .5 else "rust")
            if r.random() < .35:
                with m.on(own=1 if r.random() < .3 else 0):
                    m.quad((x - 1.1, y - 1.25, z - .6), (x + .7, y - 1.25, z - .6), (x + .7, y - 1.2, z + 1.0), (x - 1.1, y - 1.2, z + 1.0), None, "cloth")


@far
def tenement_a(m):
    with m.on(dirt=.7):
        m.box(24, 16, 3.6, 0, 0, 0, "shops", fit=True)
        m.box(24, 16, 26, 0, 0, 3.6, "slum", "roof", fit=True)
        m.box(12, 10, 9.75, -5, 2, 29.6, "slum", "roof", fit=True)
        balconies(m, -12, 12, -8, 6.8, 7)
        with m.at(0, 0, 0, 180):
            balconies(m, -12, 12, -8, 6.8, 7, seed=1)
        shacks(m, 8, 14, 29.6, 2)
        with m.at(-5, 2):
            shacks(m, 10, 8, 39.35, 2, 1)
        m.tube([(12.4, -5, 0), (12.4, -5, 31), (9, -5, 31.6)], .3, 6, "rust")
        m.tube([(12.4, -4, 0), (12.4, -4, 24)], .22, 6, "rust")
        m.clutter(20, 14, 29.6, 5, poor=True)
        m.box(5, .4, 2.2, 6, -8.5, 4, "signs")
    m.awnings(-12, 12, -8.05, 3.5, 4.5)
    m.spill(rect(24, 16))
    for i, (x, z, w, h) in enumerate(((-10, 9, 1.6, 6), (9.5, 14, 1.8, 7), (1, 4.3, 4, 1.8))):
        m.sign(w, h, x, -8.9 if w < 2 else -8.3, z, 0, i * 5 + 2)
    m.sign(5, 5, -5, 1, 40, 0, 7) if not m.far else None


@far
def tenement_b(m):
    """Two leaning towers with a stair between them."""
    with m.on(dirt=.8):
        for x, w, h, l in ((-7, 12, 35.75, "slum"), (7.5, 10, 26, "patch")):
            m.box(w, 14, 3.4, x, 0, 0, "shops", fit=True)
            m.box(w, 14, h, x, 0, 3.4, l, "roof", fit=True)
            balconies(m, x - w / 2, x + w / 2, -7, 6.6, int(h // 3.25) - 1, seed=x)
            with m.at(x, 0):
                shacks(m, w, 12, h + 3.4, 3, x)
        for i in range(7 if not m.far else 0):
            z = 4 + i * 3.6
            m.box(3.4, 5, .2, 0.8, -4, z, "rust", base=True)
            m.beam((-.6, -6 + (i % 2) * 4, z), (2.2, -6 + (i % 2) * 4, z + 3.6), .4, "rust", .9)
        with m.at(7.5, 0):
            m.clutter(9, 12, 29.4, 4, poor=True)
        with m.on(own=1):
            m.box(3, .2, 7, -7, -7.2, 26, "cloth")
    m.awnings(-13, 12, -7.05, 3.4, 4)
    m.spill(rect(25, 14, -.3))
    m.sign(1.7, 8, -12, -8, 8, 0, 4)
    m.sign(1.5, 5, 11.6, -8, 12, 0, 9)
    m.sign(4, 2, 7.5, -7.4, 4, 0, 12)


@far
def tenement_c(m):
    """A long block, half concrete and half patchwork, with pipes on the front."""
    with m.on(dirt=.8):
        m.box(34, 12, 3.6, 0, 0, 0, "shops", fit=True)
        for i, (x, w, h, l) in enumerate(((-11.5, 11, 19.5, "slum"), (0, 12, 26, "patch"), (11.5, 11, 16.25, "slum"))):
            m.box(w, 12 - (i % 2) * .8, h, x, 0, 3.6, l, "roof", fit=True)
            balconies(m, x - w / 2, x + w / 2, -6, 6.8, int(h // 3.25) - 1, seed=i)
            with m.at(x, 0):
                shacks(m, w, 10, h + 3.6, 2, i)
        m.tube([(-17.4, -6.5, 3), (-6, -6.5, 3.2), (-6, -6.5, 15), (6, -6.5, 15), (6, -6.5, 4), (17.4, -6.5, 4)], .4, 6, "rust")
        m.clutter(30, 8, 20, 4, poor=True, high=False)
    m.awnings(-17, 17, -6.05, 3.5, 4.4)
    m.spill(rect(34, 12))
    m.sign(1.7, 6, -16, -7, 8, 0, 6)
    m.sign(1.7, 9, 5, -6.9, 12, 0, 1)
    m.sign(4.4, 2, 12, -6.7, 4.2, 0, 13)


@far
def tenement_d(m):
    """A stack of housing boxes in a steel frame."""
    r = random.Random(4)
    with m.on(dirt=.7):
        for x in (-9, -3, 3, 9):
            for y in (-5, 5):
                m.beam((x, y, 0), (x, y, 31), .5, "rust")
        for f in range(9):
            z = 1 + f * 3.4
            m.box(19, 11, .25, 0, 0, z - .3, "rust", base=True) if not m.far else None
            for i in range(3):
                if r.random() < .88:
                    m.box(5.6, 9 + r.uniform(-.6, 1.6), 2.9, -6 + i * 6, r.uniform(-.6, .6), z, r.choice(("patch", "patch", "slum")), "corrugated", fit=True)
        with m.at(0, 0, 0):
            shacks(m, 16, 9, 31.4, 3)
        m.beam((-10.5, -3, 0), (-10.5, -3, 33), .3, "rust")
        m.beam((-10.5, 3, 0), (-10.5, 3, 33), .3, "rust")
        m.box(2.4, 5, 3.2, -10.6, 0, 15, "corrugated", base=True)
        with m.on(own=1):
            m.box(5.6, .2, 2.4, 0, -5.8, 18.3, "paint")
    m.sign(1.6, 7, 8.6, -6.4, 10, 0, 3)
    m.sign(5, 3, -6, -6.2, 25, 0, 10)
    m.spill(rect(19, 11), 4, power=.6)


@far
def stacks(m):
    """Three chimneys over a boiler house."""
    with m.on(dirt=.8):
        m.box(26, 14, 10, 0, 0, 0, "rust", "roof", bevel=.4)
        for y in (-7.05, 7.05):
            for i in range(5):
                m.box(3, .2, 5, -10 + i * 5, y, 2.5, "vent")
        for i, (x, h) in enumerate(((-8, 52), (0, 60), (8, 46))):
            m.lathe([(3.2, 10), (2.9, 12), (2.3, h * .6), (2.0, h - 2), (2.5, h - 1.6), (2.5, h), (1.7, h), (1.6, h - 3)], 14, "concrete", x)
            with m.on(own=1):
                m.lathe([(2.42, h - 9), (2.36, h - 6)], 14, "paint", x)
            m.lights([(x + 2.3 * math.cos(a), 2.3 * math.sin(a), h + .3) for a in (0, 2.1, 4.2)], .3, "lampred")
            m.tube([(x, -6, 8), (x, -8.5, 8), (x, -8.5, 1)], .8, 8, "rust")


@far
def workshop_a(m):
    """A shed with a sawtooth roof."""
    with m.on(dirt=.6):
        m.box(30, 18, 6, 0, 0, 0, "corrugated")
        for i in range(5):
            x = -12 + i * 6
            m.quad((x - 3, -9, 6), (x - 3, 9, 6), (x - 3, 9, 9.4), (x - 3, -9, 9.4), [(0, 0), (1.5, 0), (1.5, .25), (0, .25)][::-1], "strip")
            m.quad((x + 3, -9, 6), (x + 3, 9, 6), (x - 3, 9, 9.4), (x - 3, -9, 9.4), None, "corrugated")
            for y, s in ((-9, 1), (9, -1)):
                p = [(x - 3, y, 6), (x + 3, y, 6), (x - 3, y, 9.4)]
                m.face(p if s > 0 else p[::-1], None, "corrugated")
        for x in (-8, 4):
            m.box(6, .3, 4.6, x, -9.1, 0, "vent")
            m.box(6.6, .8, .4, x, -9.3, 4.7, "lamp")
        with m.on(own=1):
            m.box(5, .2, 2, 11, -9.1, 3, "paint")
        m.lathe([(.8, 6), (.8, 14), (1.1, 14.2), (1.1, 15), (0, 15.2)], 8, "rust", 10, 6)
    m.spill(rect(30, 18), 5, power=.5)


@far
def workshop_b(m):
    """A foundry with a tall hall and a glowing mouth."""
    with m.on(dirt=.8):
        m.box(20, 24, 13, 0, 0, 0, "rust", "roof")
        m.gable(20, 24, 4, 0, 0, 13, "corrugated", "rust", .5)
        m.box(8, 14, 7, 13.5, 3, 0, "patch", "corrugated", fit=True)
        m.arcade(12, 9, 1, 2.2, .3, 0, -14.2, 0, "concrete", back="lampred", key="")
        m.box(4, 18, 3, 0, 0, 16, "vent", "steel")
        m.lathe([(2.2, 0), (2, 6), (1.4, 24), (1.7, 24.4), (1.7, 26), (1.2, 26)], 10, "rust", -12.5, 6)
        m.tube([(-10, 0, 9), (-14, 0, 9), (-14, -8, 9), (-14, -8, 0)], .7, 8, "rust")
        with m.on(own=1):
            m.box(12, .2, 1.4, 0, -14.35, 7.6, "paint")
    m.pool(13, 0, -16, power=1.3, layer="lampred")


@far
def workshop_c(m):
    """A repair yard: a crane arm over a deck with sheds."""
    with m.on(dirt=.7):
        m.box(26, 22, 1, 0, 0, 0, "concrete", "concrete")
        m.box(10, 20, 6.5, -7.5, 0, 1, "patch", "corrugated", fit=True)
        m.box(8, 8, 3.25, -7, 5, 7.5, "slum", "corrugated", fit=True)
        m.truss((8, 6, 1), (8, 6, 17), 1.8, 7, .22)
        m.truss((12, 6, 17), (-6, 6, 18), 1.4, 7, .2)
        m.beam((-4, 6, 17), (-4, 6, 9), .12, "steel")
        m.box(3, 2, 1.6, -4, 6, 8, "vent")
        for i, (x, y) in enumerate(((4, -6), (9, -5), (3, -1))):
            m.box(3.4, 2.4, 2.2, x, y, 1, ("corrugated", "rust", "paint")[i])
        m.quad((-2.4, -8, 1.02), (-2.4, 8, 1.02), (-2.45, 8, 4.5), (-2.45, -8, 4.5), [(0, 0), (1, 0), (1, 1), (0, 1)], "shops")
        m.lights([(8, 6, 18.4)], .4, "lampred")
    m.sign(3.6, 1.8, -7.5, -10.3, 7.6, 0, 8)
    m.pool(9, 6, -4, 1.1)


def pipes(m):
    """A bundle of pipes on trestles, 24 m long. Ends meet the next one."""
    with m.on(dirt=.6):
        for x in (-8, 0, 8):
            m.beam((x, -2.4, 0), (x, -2, 5), .35, "rust")
            m.beam((x, 2.4, 0), (x, 2, 5), .35, "rust")
            m.beam((x, -2.8, 5), (x, 2.8, 5), .4, "rust")
        for y, r, l, z in ((-1.9, .7, "rust", 5.9), (-.2, .9, "steel", 6.1), (1.6, .6, "rust", 5.8), (.7, .35, "corrugated", 7.2)):
            m.tube([(-12, y, z), (12, y, z)], r, 8, l)
            for x in (-6, 6):
                with m.at(x, y, z, 90, tilt=90):
                    m.lathe([(r * 1.02, -.3), (r * 1.25, -.25), (r * 1.25, .25), (r * 1.02, .3)], 8, l, smooth=False)
        with m.on(own=1):
            m.tube([(-3, -.2, 6.1), (-1.5, -.2, 6.1)], .93, 8, "paint")


@far
def water_tank(m):
    with m.on(dirt=.6):
        for k in range(4):
            a = math.pi / 4 + k * TAU / 4
            m.beam((4.6 * math.cos(a), 4.6 * math.sin(a), 0), (3.6 * math.cos(a), 3.6 * math.sin(a), 13), .5, "rust")
            b = a + TAU / 4
            m.beam((4.3 * math.cos(a), 4.3 * math.sin(a), 4), (3.9 * math.cos(b), 3.9 * math.sin(b), 9), .2, "rust")
        m.lathe([(.6, 0), (.6, 12.6), (1.5, 12.8), (4.6, 14), (4.9, 14.4), (4.9, 21), (5.2, 21.1), (3, 22.8), (0, 23.4)], 14, "rust")
        with m.on(own=1):
            m.lathe([(4.95, 17), (4.95, 19)], 14, "paint")
        m.lights([(0, 0, 23.8)], .3, "lampred")


def lamp(m):
    """A street lamp, 7 m high."""
    m.lathe([(.35, 0), (.3, .5), (.12, .8), (.09, 6.4)], 7, "rust")
    m.beam((0, 0, 6.3), (0, -1.5, 6.8), .12, "rust")
    m.lathe([(.14, 7.05), (.5, 6.75), (.5, 6.65)][::-1], 8, "rust", 0, -1.6)
    m.lathe([(0, 6.45), (.42, 6.66), (0, 6.7)], 8, "lamp", 0, -1.6)
    m.pool(8.5, 0, -1.6)


MODELS = dict(tenement_a=tenement_a, tenement_b=tenement_b, tenement_c=tenement_c, tenement_d=tenement_d, stacks=stacks, workshop_a=workshop_a, workshop_b=workshop_b,
              workshop_c=workshop_c, pipes=pipes, water_tank=water_tank, lamp=lamp)
