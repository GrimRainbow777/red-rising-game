"""Trees and rocks. Trunks and rocks use the shared surfaces, leaves are cards with their own picture."""
import math
import random

from mathutils import Vector

from kit import TAU, far


def tree(m, h, r, seed, lobes, each=46, size=1.35, color=0):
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
        c = (d * math.cos(a), d * math.sin(a), h * (.66 + .22 * (1 - d / r)) + q.uniform(-.06, .06) * h)
        if i % 2 == 0 or not m.far:
            m.tube([(0, 0, h * (.36 + .10 * (i % 3) / 3)), (c[0] * .35, c[1] * .35, h * .50), (c[0] * .8, c[1] * .8, c[2] - r * .12)], h * .013, 5 if not m.far else 3, "rock", r1=h * .005)
        s = r * q.uniform(.36, .48)
        clouds.append((c, s, s * .84))
    m.crown(clouds, seed, each, size, color)


@far
def tree_a(m): tree(m, 9, 4.6, 1, 9, 44, 1.30)


@far
def tree_b(m): tree(m, 13, 5.6, 2, 13, 40, 1.55)


@far
def tree_c(m): tree(m, 6.5, 3.6, 3, 7, 44, 1.05)


@far
def tree_d(m): tree(m, 17, 7.0, 4, 16, 38, 1.95)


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


@far
def cypress(m):
    """Slim and dark, of sprays that all point up."""
    m.tube([(0, 0, -.2), (0, 0, 2)], .22, 6, "rock")
    q = random.Random(12)
    n = 150 if not m.far else 24
    for i in range(n):
        u = (i + .5) / n
        z = .9 + 9.6 * u ** .92
        r = 1.18 * math.sin(math.pi * min(1, .14 + u * .86)) ** .55 * (1 - u * .35)
        a = i * 2.39996
        o = Vector((math.cos(a), math.sin(a), 0))
        k = (1 if not m.far else 1.9) * q.uniform(.85, 1.15)
        p = Vector((0, 0, z)) + o * r * q.uniform(.55, .85)
        m.tuft(p, o * .3 + Vector((0, 0, 1.6)), o + Vector((0, 0, .25)), .95 * k, 1.45 * k, .32 + .55 * u ** .7, 2, q)


@far
def shrub(m):
    m.crown([((0, 0, .75), .95, .72), ((.55, .3, .55), .62, .50), ((-.5, -.25, .6), .66, .54)], 6, 26, .62)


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


MODELS = dict(tree_a=tree_a, tree_b=tree_b, tree_c=tree_c, tree_d=tree_d, palm=palm, cypress=cypress, shrub=shrub, rock_a=rock_a, rock_b=rock_b, rock_c=rock_c, rock_d=rock_d)
