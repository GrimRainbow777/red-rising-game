"""People. No skeleton: UV2 tells the shader which limb a point belongs to, and the figure material makes it walk.

UV.x = what it is (0 cloth, 1 second cloth, 2 skin, 3 hair, 4 metal, 5 boots) / 8, UV.y = height on the body for shading.
UV2.x = limb: 0 body, 1 left leg, 2 right leg, 3 left arm, 4 right arm. UV2.y = height of its joint in meters.
"""
import math

from kit import far, rect

CLOTH, TRIM, SKIN, HAIR, METAL, BOOT = range(6)


class Doll:
    def __init__(self, m, h, w, n):
        self.m, self.h, self.w, self.n = m, h, w, n

    def part(self, sections, kind, limb=0, joint=0.0, n=None):
        """Oval sections (x, y, z, half width, half depth), bottom to top, closed at both ends."""
        m, n = self.m, n or self.n
        u = (kind + .5) / 8
        rings = [[(x + a * math.cos((i + .5) * 2 * math.pi / n), y + b * math.sin((i + .5) * 2 * math.pi / n), z) for i in range(n)] for x, y, z, a, b in sections]
        uv = lambda *p: [(u, q[2] / self.h) for q in p]
        with m.on(mat="figure", smooth=True):
            old = m.faces
            m.faces = []
            for a, b in zip(rings, rings[1:]):
                for i in range(n):
                    j = (i + 1) % n
                    p = [a[i], a[j], b[j], b[i]]
                    m.face(p, uv(*p))
            m.face(rings[-1], uv(*rings[-1]))
            m.face(rings[0][::-1], uv(*rings[0]))
            old += [(p, q, limb, joint, own, dirt, glow, smooth, mat) for p, q, _, _, own, dirt, glow, smooth, mat in m.faces]
            m.faces = old


def person(m, h=1.78, w=1.0, robe=False, hair=True, armor=False, cape=False):
    n = 6 if not m.far else 4
    d = Doll(m, h, w, n)
    k = h / 1.78
    hip, shoulder = .92 * k, 1.46 * k
    if m.far:                                       # about 50 triangles for a crowd seen from high above
        d.part([(0, 0, 0, .14 * w, .12), (0, 0, hip, .17 * w, .13), (0, 0, shoulder, .24 * w, .14)], METAL if armor else CLOTH)
        d.part([(0, 0, shoulder, .08, .09), (0, 0, h, .09, .10)], METAL if armor else HAIR)
        return
    for s in (-1, 1):
        l = 1 if s < 0 else 2
        d.part([(s * .10 * w, -.03, 0, .055 * w, .13), (s * .10 * w, 0, .10 * k, .055 * w, .075)], BOOT, l, hip)
        d.part([(s * .10 * w, 0, .10 * k, .055 * w, .065), (s * .10 * w, 0, .48 * k, .068 * w, .075), (s * .09 * w, 0, hip, .09 * w, .10)], METAL if armor else TRIM if not robe else CLOTH, l, hip)
        a = 3 if s < 0 else 4
        d.part([(s * .262 * w, -.03, .84 * k, .036 * w, .044), (s * .25 * w, .01, 1.14 * k, .043 * w, .050), (s * .212 * w, 0, 1.40 * k, .056 * w, .066), (s * .185 * w, 0, 1.47 * k, .035 * w, .05)], METAL if armor else CLOTH, a, shoulder - .04)
        d.part([(s * .262 * w, -.045, .74 * k, .028, .042), (s * .262 * w, -.03, .84 * k, .030, .036)], SKIN if not armor else METAL, a, shoulder - .04, 4)
        if armor:
            d.part([(s * .25 * w, 0, 1.33 * k, .085, .10), (s * .225 * w, 0, 1.46 * k, .085, .10), (s * .19 * w, 0, 1.53 * k, .04, .06)], METAL, 0)
    if robe:
        d.part([(0, 0, .12 * k, .25 * w, .23), (0, 0, .55 * k, .20 * w, .18), (0, 0, 1.0 * k, .155 * w, .125)], CLOTH, 0, n=8)
        d.part([(0, 0, .98 * k, .165 * w, .135), (0, 0, 1.05 * k, .162 * w, .132)], METAL, 0)
    d.part([(0, 0, .86 * k, .165 * w, .12), (0, 0, 1.06 * k, .145 * w, .105), (0, 0, 1.33 * k, .195 * w, .125), (0, 0, 1.44 * k, .175 * w, .105), (0, 0, 1.51 * k, .075 * w, .07)], METAL if armor else CLOTH)
    if not robe:
        d.part([(0, 0, .93 * k, .168 * w, .125), (0, 0, .99 * k, .163 * w, .122)], TRIM)
    d.part([(0, 0, 1.48 * k, .055, .06), (0, 0, 1.56 * k, .05, .055)], SKIN, n=5)
    if armor:
        d.part([(0, 0, 1.52 * k, .085, .10), (0, -.01, 1.64 * k, .115, .135), (0, 0, 1.75 * k, .10, .12), (0, 0, 1.83 * k, .03, .05)], METAL)
        d.part([(0, -.115, 1.61 * k, .085, .035), (0, -.115, 1.67 * k, .085, .035)], BOOT)
        d.part([(0, -.15, .93 * k, .15, .03), (0, -.15, 1.34 * k, .20, .04)], CLOTH)                      # the coat of arms in the color of the owner
        d.part([(.30, -.20, .98 * k, .03, .10), (.02, -.24, 1.20 * k, .03, .10)], BOOT, 0, n=4)            # rifle across the chest
    else:
        d.part([(0, -.005, 1.545 * k, .055, .07), (0, -.01, 1.65 * k, .078, .095), (0, 0, 1.74 * k, .06, .075)], SKIN)
        d.part([(0, .03, 1.60 * k, .075, .075), (0, .025, 1.70 * k, .090, .098), (0, .01, 1.79 * k, .045, .055)], HAIR)
    if cape:
        d.part([(0, .15, .30 * k, .26 * w, .03), (0, .13, 1.0 * k, .22 * w, .03), (0, .08, 1.46 * k, .18 * w, .05)], CLOTH, 5, shoulder)


@far
def person_a(m): person(m, 1.80, 1.0)


@far
def person_b(m): person(m, 1.70, .88, robe=True)


@far
def person_c(m): person(m, 1.74, 1.22)


@far
def noble(m): person(m, 2.05, 1.12, robe=True, cape=True)


@far
def soldier(m): person(m, 1.90, 1.12, armor=True)


def crowd(m):
    """One card with three people for crowds far away. It turns to the camera in the shader."""
    with m.on(mat="figure", smooth=False):
        old, m.faces = m.faces, []
        for x, h, w in ((-.8, 1.75, .5), (.1, 1.85, .55), (.9, 1.66, .5)):
            for z0, z1, kind, k in ((0, .5, TRIM, .7), (.5, .86, CLOTH, 1), (.86, 1, HAIR, .42)):
                p = [(x - w / 2 * k, 0, h * z0), (x + w / 2 * k, 0, h * z0), (x + w / 2 * k, 0, h * z1), (x - w / 2 * k, 0, h * z1)]
                m.face(p, [((kind + .5) / 8, q[2] / 1.8) for q in p])
        m.faces = old + [(p, q, 6, 0.0, o, d, g, s, mat) for p, q, _, _, o, d, g, s, mat in m.faces]


MODELS = dict(person_a=person_a, person_b=person_b, person_c=person_c, noble=noble, soldier=soldier, crowd=crowd)
for f in MODELS.values():
    f.ao = 0
