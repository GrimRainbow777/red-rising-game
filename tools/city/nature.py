"""Trees and rocks. Trunks and rocks use the shared surfaces, crowns are full of small sprays that turn to the eye (kit.crown), and only the fronds of the palm are cards that keep their place."""
import math
import random

from mathutils import Vector

from kit import TAU, far, mid


def tree(m, h, r, seed, lobes, each=56, size=1.35, color=0):
    """A broad tree: a trunk with roots and limbs, and a full crown."""
    q = random.Random(seed)
    lean = [(0, 0, -.3), (q.uniform(-.2, .2), 0, h * .3), (q.uniform(-.4, .4), q.uniform(-.4, .4), h * .6)]
    m.tube(lean, h * .035, 9 if not m.far else 5, "rock", r1=h * .016)
    if not m.far:
        for i in range(5):                                             # the roots
            a = i * TAU / 5 + q.uniform(-.3, .3)
            m.tube([(h * .068 * math.cos(a), h * .068 * math.sin(a), -.15), (h * .034 * math.cos(a), h * .034 * math.sin(a), h * .035), (h * .012 * math.cos(a), h * .012 * math.sin(a), h * .11)], h * .016, 5, "rock", r1=h * .008)
    clouds = []
    for i in range(lobes):
        a, d = i * 2.4 + q.uniform(-.4, .4), r * .64 * math.sqrt((i + .3) / lobes)
        c = (d * math.cos(a), d * math.sin(a), h * (.655 + .22 * (1 - d / r)) + q.uniform(-.06, .06) * h)
        if i % 2 == 0 or not m.far:
            m.tube([(0, 0, h * (.36 + .10 * (i % 3) / 3)), (c[0] * .35, c[1] * .35, h * .50), (c[0] * .8, c[1] * .8, c[2] - r * .12)], h * .013, 5 if not m.far else 3, "rock", r1=h * .005)
        s = r * q.uniform(.34, .46)
        clouds.append((c, s, s * .88))
    m.crown(clouds, seed, each, size, color)


@mid
def tree_a(m): tree(m, 9, 4.4, 1, 9, 58, 1.24)


@mid
def tree_b(m): tree(m, 13, 5.4, 2, 13, 52, 1.46)


@mid
def tree_c(m): tree(m, 6.5, 3.4, 3, 7, 56, 1.00)


@mid
def tree_d(m): tree(m, 17, 6.7, 4, 16, 50, 1.80)


@far
def palm(m):
    p = [(0, 0, -.2), (.25, 0, 3), (.8, 0, 6), (1.6, 0, 9)]
    m.tube(p, .26, 9 if not m.far else 6, "rock", r1=.17)
    q = random.Random(9)
    n = 21 if not m.far else 7
    with m.on(mat="leaf", layer="leaf"):
        for i in range(n):
            # Every frond is folded along its middle, the young ones stand up and the old ones hang.
            with m.at(1.6, 0, 9, i * 360 * .382 + q.uniform(-8, 8)):
                rise = 1.5 - 2.0 * i / n + q.uniform(-.1, .1)
                a = [(0, 0), (1.0, rise * .62), (2.0, rise * .92), (3.0, rise * .75 - .25), (3.9, rise * .2 - .95), (4.5, -.45 * rise - 1.7)] if not m.far else [(0, 0), (1.4, rise * .8), (2.9, rise * .75 - .2), (4.3, -1.1)]
                k = len(a) - 1
                for j in range(k):
                    (x0, z0), (x1, z1) = a[j], a[j + 1]
                    for s in (-1, 1):
                        w, sag = s * .70, .26
                        v = [(.5 + j / k / 2, .75), (.5 + (j + 1) / k / 2, .75), (.5 + (j + 1) / k / 2, .75 + s * .25), (.5 + j / k / 2, .75 + s * .25)]
                        m.quad((x0, 0, z0), (x1, 0, z1), (x1, w, z1 - sag), (x0, w, z0 - sag), v)


def needles(m, n, z0, tall, wide, slope, w, h, seed, up=.25):
    """Sprays that point up, around a slim shape: slope(u) is how wide it is from the foot (u = 0) to the tip, at most 1."""
    q = random.Random(seed)
    n, k = (n, 1) if not m.far else (round(n * .55), 1.28) if m.far == "mid" else (round(n * .15), 2.2)
    for i in range(n):
        u = (i + .5) / n
        r = wide * slope(u)
        a = i * 2.39996
        o = Vector((math.cos(a), math.sin(a), 0))
        s = k * q.uniform(.85, 1.15) * (1 - .42 * u ** 5)
        m.tuft(Vector((0, 0, z0 + tall * u ** .94)) + o * r * q.uniform(.55, .90), o + Vector((0, 0, up)), w * s, h * s, (.30 + .62 * u ** .7) * q.uniform(.82, 1.1), 2)


@mid
def cypress(m):
    """Slim and dark, of sprays that all point up."""
    m.tube([(0, 0, -.2), (0, 0, 2)], .22, 6, "rock")
    needles(m, 190, .85, 9.6, 1.12, lambda u: math.sin(math.pi * min(1, .14 + u * .86)) ** .55 * (1 - u * .35), .86, 1.31, 12)


@mid
def pine(m):
    """A tall dark conifer of the cold forests: tier over tier of boughs that hang a little."""
    h, q = 21, random.Random(7)
    m.tube([(0, 0, -.4), (0, 0, h * .5), (0, 0, h * .97)], .40, 7 if not m.far else 4, "rust", r1=.05)
    tiers, k = (13, 1) if not m.far else (9, 1.45) if m.far == "mid" else (6, 2.1)
    for i in range(tiers):
        t = i / tiers
        r, z = 3.7 * (1 - t) ** .85 + .25, h * (.12 + .83 * t ** .96)
        rings = ((1.0, .0), (.62, .55), (.25, 1.0)) if not m.far else ((.86, .1), (.30, .8))
        for ring, (part, high) in enumerate(rings):
            n = max(3, round((r * part * 5.4 + 2.2) / k))
            for j in range(n):
                a = (j + ring * .5) * TAU / n + i * 1.7 + q.uniform(-.14, .14)
                o = Vector((math.cos(a), math.sin(a), 0))
                s = k * q.uniform(.85, 1.15) * (.62 + .45 * (1 - t))
                m.tuft(o * r * part * q.uniform(.90, 1.05) + Vector((0, 0, z + high * 1.25 * (1 - .5 * t) + q.uniform(-.16, .16))), o + Vector((0, 0, .45)), 1.42 * s, 2.17 * s, (.26 + .56 * t) * (.52 + .48 * part) * q.uniform(.85, 1.1), 2, True)
    m.tuft((0, 0, h * .965), Vector((0, 0, 1)), .7, 1.6, 1, 2)


@mid
def acacia(m):
    """A flat tree of the dry grass, 9 m high and 15 m wide."""
    q = random.Random(4)
    m.tube([(0, 0, -.3), (.4, 0, 2.6), (.1, .2, 4)], .34, 7 if not m.far else 5, "rock", r1=.24)
    clouds = []
    for i in range(9):
        a, d = i * TAU / 8 + q.uniform(-.2, .2), 0 if i == 8 else q.uniform(3.9, 5.2)
        x, y = d * math.cos(a), d * math.sin(a)
        if i % 2 == 0 or not m.far:
            m.tube([(.1, .2, 3.6), (x * .5, y * .5, 5.8), (x * .92, y * .92, 7.3)], .16, 5 if not m.far else 3, "rock", r1=.06)
        clouds.append(((x, y, 7.75 + q.uniform(-.25, .3) + (.45 if i == 8 else 0)), q.uniform(2.3, 2.8), .78))
    m.crown(clouds, 4, 46, 1.15, 0, 6.2)


@mid
def lilac_crown(m):
    """The flowers of a lilac tree on Luna. Its white trunk is a statue of its own, ivory_trunk."""
    q = random.Random(11)
    clouds = [((0, 0, 9.5), 1.9, 1.5)] + [((2.05 * math.cos(a), 2.05 * math.sin(a), 8.0 + q.uniform(-.5, .5)), q.uniform(1.45, 1.8), 1.35) for a in (i * TAU / 6 + .3 for i in range(6))]
    m.crown(clouds, 11, 52, .98)


@far
def shrub(m):
    m.crown([((0, 0, .75), .95, .72), ((.55, .3, .55), .62, .50), ((-.5, -.25, .6), .66, .54)], 6, 30, .58)


def stone(m, w, d, h, seed, n=9, k=5):
    q = random.Random(seed)
    if m.far:
        n, k = 6, 3
    rings = [[((1 + q.uniform(-.18, .18)) * w / 2 * math.sin((j + .55) / (k + .55) * math.pi / 2 + 1.0) ** 1.2 * math.cos(i * TAU / n) if j else w / 2 * (1 + q.uniform(-.15, .15)) * math.cos(i * TAU / n),
               (1 + q.uniform(-.18, .18)) * d / 2 * (1 - (j / k) ** 2.2 * .85) * math.sin(i * TAU / n), h * j / k * (1 + q.uniform(-.08, .08)) - (.4 if j == 0 else 0)) for i in range(n)] for j in range(k)]
    with m.on(layer="rock", smooth=False):
        for a, b in zip(rings, rings[1:]):
            for i in range(n):
                t = (i + 1) % n
                m.face([a[i], a[t], b[t]])
                m.face([a[i], b[t], b[i]])
        top = (sum(p[0] for p in rings[-1]) / n, sum(p[1] for p in rings[-1]) / n, h)
        for i in range(n):
            m.face([rings[-1][i], rings[-1][(i + 1) % n], top])


@far
def rock_a(m): stone(m, 5, 4, 2.6, 1)


@far
def rock_b(m): stone(m, 9, 7, 6, 2, 11, 6)


@far
def rock_c(m): stone(m, 14, 11, 16, 3, 12, 7)


@far
def rock_d(m):
    """A needle of rock."""
    stone(m, 12, 10, 34, 4, 12, 9)


MODELS = dict(tree_a=tree_a, tree_b=tree_b, tree_c=tree_c, tree_d=tree_d, palm=palm, cypress=cypress, pine=pine, acacia=acacia, lilac_crown=lilac_crown, shrub=shrub, rock_a=rock_a, rock_b=rock_b, rock_c=rock_c, rock_d=rock_d)
