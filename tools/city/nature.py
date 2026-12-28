"""Trees and rocks. Trunks and rocks use the shared surfaces, leaves are cards with their own picture."""
import math
import random

from kit import TAU, far


def tree(m, h, r, seed, lobes, color=0):
    """A broad tree: a trunk with limbs, and clouds of leaf cards."""
    q = random.Random(seed)
    m.tube([(0, 0, -.3), (q.uniform(-.2, .2), 0, h * .3), (q.uniform(-.4, .4), q.uniform(-.4, .4), h * .6)], h * .035, 6, "rust", r1=h * .016)
    cards = []
    for i in range(lobes):
        a, d = i * 2.4 + q.uniform(-.4, .4), r * .62 * math.sqrt((i + .3) / lobes)
        c = (d * math.cos(a), d * math.sin(a), h * (.66 + .22 * (1 - d / r)) + q.uniform(-.06, .06) * h)
        if i % 2 == 0:
            m.tube([(0, 0, h * .38), (c[0] * .6, c[1] * .6, c[2] - r * .15)], h * .014, 4, "rust", r1=h * .006)
        s = r * q.uniform(.85, 1.1)
        for k in range(3 if not m.far else 2):
            cards.append((c, s, s * .92, q.uniform(0, 180) + k * 60, q.uniform(-25, 25), color + q.randrange(2)))
    m.leaves(cards)


@far
def tree_a(m): tree(m, 9, 4.6, 1, 9)


@far
def tree_b(m): tree(m, 13, 5.6, 2, 13)


@far
def tree_c(m): tree(m, 6.5, 3.6, 3, 7)


@far
def tree_d(m): tree(m, 17, 7.0, 4, 16)


@far
def palm(m):
    p = [(0, 0, -.2), (.25, 0, 3), (.8, 0, 6), (1.6, 0, 9)]
    m.tube(p, .26, 7, "rust", r1=.17)
    q = random.Random(9)
    n = 11 if not m.far else 6
    with m.on(mat="leaf", layer="leaf"):
        for i in range(n):
            with m.at(1.6, 0, 9, i * 360 / n + q.uniform(-10, 10)):
                rise = q.uniform(.2, .9)
                a = [(0, 0), (1.4, rise), (2.8, rise * .9), (4.1, -.6 + rise * .3)]
                for j in range(3):
                    (x0, z0), (x1, z1) = a[j], a[j + 1]
                    m.quad((x0, -.62, z0), (x1, -.62, z1), (x1, .62, z1), (x0, .62, z0), [(.5 + j / 6, .5), (.5 + (j + 1) / 6, .5), (.5 + (j + 1) / 6, 1), (.5 + j / 6, 1)])


@far
def cypress(m):
    m.tube([(0, 0, -.2), (0, 0, 2)], .22, 6, "rust")
    with m.on(mat="leaf", layer="leaf"):
        for i in range(4 if not m.far else 2):
            with m.at(0, 0, 0, i * 180 / (4 if not m.far else 2)):
                m.quad((-1.45, 0, .7), (1.45, 0, .7), (1.45, 0, 11), (-1.45, 0, 11), [(0, .5), (.5, .5), (.5, 1), (0, 1)])


@far
def shrub(m):
    q = random.Random(6)
    m.leaves([((q.uniform(-.4, .4), q.uniform(-.4, .4), .7), 1.9, 1.5, i * 45 + 10, q.uniform(-20, 20), i % 2) for i in range(4 if not m.far else 2)])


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
