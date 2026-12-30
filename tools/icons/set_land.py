"""Land, worlds and power."""
from motifs import *


def land():
    """The marker of a province on the map, with the battlement on its upper edge, and the next province behind it."""
    def mark(x, y, s):
        w = s / 7; return join(poly((x - s / 2, y), (x + s / 2, y), (x, y + s * H)), *[rect(x - s / 2 + i * w, y - 9, x - s / 2 + (i + 1) * w, y + .1) for i in (0, 2, 4, 6)])
    front, back = mark(36, 38, 60), mark(61, 15, 58); return slit(front, 0, 48, 96, 48, 4.5), cut(back, front)
def map():
    """A sheet folded into three panels, with a lane that leads to a province."""
    f = lambda a, b, u, v: poly((a, u), (b, v), (b, v + 64), (a, u + 64)); one, two, three = f(6, 34, 26, 16), f(34, 62, 16, 26), f(62, 90, 26, 16)
    mark = tri(62, 6, 34, True); lane = join(bar(14, 72, 24, 67), bar(31, 64, 41, 60), bar(48, 57, 56, 51)); return cut(join(one, three), mark) - lane | mark, cut(two, mark) - lane
def globe():
    """A world with its axis, to be turned by hand."""
    b = disc(48, 48, 33); lines = join(*[oval(48, 48, r + 2.25, 60) - oval(48, 48, r - 2.25, 60) for r in (15,)], rect(0, 45.75, 96, 50.25)); mer = oval(48, 48, 17, 33) - oval(48, 48, 12.5, 40)
    l, r = sides(b - mer - rect(0, 45.75, 96, 50.25)); axis = join(rect(44, 2, 52, 11), rect(44, 85, 52, 94)); return tuple(turn(s, -30) for s in (join(l, axis), r))
def solar():
    """The Sun in its corner, and worlds on their orbits. The outer one has a ring."""
    c = (6, 90); a, b = disc(*polar(*c, 48, 66), 9.5), disc(*polar(*c, 73, 40), 14); sun = disc(*c, 31); orbits = join(arc(*c, 52, 0, 90, 8), arc(*c, 77, 0, 90, 8)); f = rect(6, 6, 90, 90)
    x, y = polar(*c, 73, 40); r = turn(oval(x, y, 25, 7.5) - oval(x, y, 19, 3), 30, x, y); up = turn(rect(x - 40, y - 40, x + 40, y), 30, x, y); r = r - (disc(x, y, 16) & up)
    return join(sun, a, cut(b, r - up, gap=3.5), r) & f, cut(orbits, a, b, r) & f
def world():
    """A world with the flag of one House on it."""
    ball = disc(48, 98, 46) & rect(0, 0, 96, 90); holes = join(disc(24, 80, 5), disc(46, 69, 4)); pole = rect(30, 6, 37, 58); flag = poly((42, 8), (88, 8), (77, 25), (88, 42), (42, 42)) - tri(58, 15.5, 18, True)
    l, r = split(ball - holes, 54, 0, 90); return join(flag, pole, cut(l, pole)), r
def city():
    """The spires of Agea, and the bridges between them."""
    mid = poly((36, 90), (36, 46), (41, 37.3), (41, 22), (48, 6), (55, 22), (55, 37.3), (60, 46), (60, 90)); left = poly((8, 90), (8, 60), (28, 48.5), (28, 90)); right = poly((68, 90), (68, 26), (88, 37.5), (88, 90))
    br = join(rect(28, 64, 36, 71), rect(60, 50, 68, 57)); win = join(rect(12, 74, 18, 78.5), rect(12, 65, 18, 69.5)); a, b, c = split(mid, 48, 0, 90), split(left - win, 21, 0, 90), split(right, 75, 0, 90); lit, sh = both(a, b, c); return lit, join(sh, br)
def citadel():
    """The palace of the Sovereign on its terraces, and over it the tower like a sword."""
    sword = poly((39, 47), (39, 20), (48, 5.8), (57, 20), (57, 47)); hill = poly((27, 52), (69, 52), (90, 90), (6, 90)); gate = join(disc(48, 75, 8), rect(40, 75, 56, 90)); hill = hill - gate - (rect(0, 65, 37, 70) | rect(59, 65, 96, 70))
    side = join(poly((23, 47), (23, 35), (28, 27), (33, 35), (33, 47))); side = join(side, flip(side)); return both(sides(join(sword, hill)), sides(side) if False else (NONE, side))
def claim():
    """The Morning Throne: its back is the rising sun."""
    c = (48, 50); back = join(disc(48, 42, 15) & rect(0, 0, 96, 42), rect(33, 42, 63, 60)) - tri(48, 53, 17); rays = join(*[sector(*c, 44, a - 8, a + 8) for a in (90, 122, 154, 58, 26)]) - disc(*c, 26)
    arms = join(rect(16, 52, 28, 78), rect(68, 52, 80, 78)); seat = rect(33, 65, 63, 78); base = rect(6, 83, 90, 90); return join(back, arms, base), join(cut(rays, back, arms), seat)
def market():
    """An awning in stripes over a coin."""
    lit, sh = [], []
    for i in range(5):
        a, b = 20 + 11.2 * i, 20 + 11.2 * (i + 1); c, d = 6 + 16.8 * i, 6 + 16.8 * (i + 1); (sh if i % 2 else lit).append(poly((a, 6), (b, 6), (d, 34), ((c + d) / 2, 43), (c, 34)))
    coin = disc(48, 69, 21) - tri(48, 77, 22); posts = join(rect(10, 46, 18, 90), rect(78, 46, 86, 90)); return join(*lit, coin), join(*sh, posts)
def gantry(y=0):
    """The gate of a dock. Its left leg is lit."""
    a = join(poly((14, 6 + y), (49, 6 + y), (49, 19 + y), (6, 19 + y), (6, 12 + y)), rect(10, 19, 21, 82), rect(6, 80, 25, 90)); return sides(join(a, flip(a)))
def dock():
    """A ship leaves the docks of Phobos."""
    s = join(poly((48, 6), (58, 34), (58, 52), (38, 52), (38, 34)), rect(38, 50, 58, 84), poly((38, 56), (32, 62), (32, 84), (38, 84)), poly((58, 56), (64, 62), (64, 84), (58, 84)), rect(41, 83, 55, 90)); return both(sides(s), tuple(cut(p, s) for p in gantry(14)))
def dock_toll():
    """The same dock, and the coin it costs."""
    return both((disc(48, 57, 20.5) - tri(48, 65, 22), NONE), gantry())
def dock_closed():
    """The same dock, shut by the bars of the Society."""
    return both((join(*[poly((48 - w, y), (48 + w, y), (48 + w - 6, y + 11), (48 - w + 6, y + 11)) for y, w in ((27, 22), (44, 22), (61, 22))]), NONE), gantry())
def port():
    """A shuttle that leaves the pad of a city."""
    hull = poly((48, 6), (61, 26), (61, 56), (35, 56), (35, 26)); wing = poly((30, 36), (30, 56), (10, 66), (10, 56)); l, r = sides(hull - rect(41, 24, 55, 30)); fire = join(poly((35, 61), (46, 61), (40.5, 77)), poly((50, 61), (61, 61), (55.5, 77))); return join(l, wing, rect(14, 82, 82, 90)), join(r, flip(wing), fire)
def station():
    """A spindle in space with a ring around it."""
    sp = poly((48, 6), (56, 22), (56, 34), (62, 42), (62, 56), (56, 64), (56, 76), (48, 90), (40, 76), (40, 64), (34, 56), (34, 42), (40, 34), (40, 22)); o = oval(48, 49, 42, 18) - oval(48, 46.5, 30, 9); low = rect(0, 49, 96, 96); front = o & low; back = cut(o - low, sp)
    for a in (-1, 1): front = front - bar(48 + a * 13, 49, 48 + a * 17, 75, 4.5)
    l, r = sides(cut(sp, o & low)); return join(l, front), join(r, back)
def lane():
    """Two worlds, and a fleet on its way between them."""
    a, b = (25, 71), (76, 76); l, r = split(disc(*a, 19), 30, 0, 90); s = disc(*b, 14); o = (50, 56)
    dash = join(*[sector(*o, 42, t - 9, t + 9) - disc(*o, 34) for t in (158, 128, 28, 0)]); tip = place((poly((0, 0), (14, 32), (0, 24), (-14, 32)), NONE), 77, 18, 0)[0]; return join(l, cut(dash, disc(*a, 19), s), tip), join(r, s)
def minor():
    """The villa of a minor House."""
    roof = poly((48, 6), (90, 30.2), (6, 30.2)) - tri(48, 15.5, 11, True); cols = both(*[split(rect(x, 41, x + 13, 75), x + 7.5, 0, 90) for x in (10, 73)]); door = join(disc(48, 58, 14) & rect(0, 0, 96, 58), rect(34, 58, 62, 75)); arch = door - join(disc(48, 59, 8) , rect(40, 59, 56, 76)); return both((join(roof, rect(8, 35, 88, 41), rect(6, 80, 90, 90), arch), NONE), cols)
def court():
    """The noble rose."""
    left = poly(*curve([(56, 64), (26, 66), (12, 44), (20, 18), (28, 22), (32, 42), (62, 50), (62, 56), (60, 61), (56, 64)])); right = poly(*curve([(44, 64), (70, 66), (84, 44), (76, 18), (68, 22), (64, 36), (50, 48), (40, 54), (40, 60), (44, 64)]))
    core = disc(48, 27, 20); s = ribbon(curve([(36, 34), (38, 20), (56, 14), (58, 27), (59, 36), (47, 36), (47, 28)]), lambda t: 4.5); core = core - s; stem = rect(45, 60, 51, 90)
    core = cut(core, left); return join(left, core, cut(stem, left, right), leaf(44, 90, 34, 15, 158)), join(cut(right, left, disc(48, 27, 20)), leaf(52, 90, 34, 15, 22))
def praetorian():
    """The helm of a Praetorian: the head of a serpent, and its hood of scales."""
    head = poly((48, 6), (62, 12), (70, 28), (67, 42), (56, 63), (40, 63), (29, 42), (26, 28), (34, 12)); eye = poly((32, 32), (44, 41), (44, 46.5), (34, 40)); hood = poly((20, 10), (76, 10), (90, 36), (83, 60), (64, 90), (32, 90), (13, 60), (6, 36))
    nose = poly((48, 49), (51.5, 64), (44.5, 64)); h = cut(hood, head)
    for y in (32, 51, 73): h = h - line([(-12, y - 34.6), (48, y), (108, y - 34.6)], GAP)
    h = join(*[p for p in parts(h) if p.area > 40]); return head - eye - flip(eye) - bar(48, 0, 48, 30, 4.5) - nose, h
def scepter():
    """The Dawn Scepter: the triangle of the Society, and under it the withered heart of a warlord."""
    r = 23; o = polar(48, 48, 24, 60); up = lambda s: move(turn(s, -30, 0, 0), *o); heart = join(disc(-5, 31, 6), disc(5, 31, 6), poly((-10.4, 34), (10.4, 34), (0, 46))); rod = rect(-5, 48, 5, 66) ; rod = join(rect(-5, 45, 5, 66), poly((-9, 71), (9, 71), (5, 82), (-5, 82)))
    return join(up(ring(0, 0, r, 6.5)), tri(o[0], o[1] + 9.2, 27.5), up(cut(rod, heart, gap=4.5))), up(heart)
def city_b():
    """Many slim spires, bridges."""
    t = lambda x, y, w: poly((x, 90), (x, y + w * 1.4), (x + w / 2, y), (x + w, y + w * 1.4), (x + w, 90)); one, two, three, four = t(39, 6, 18), t(18, 34, 15), t(63, 24, 15), t(83 - 1, 52, 8)
    zero = t(6, 56, 8); lit, sh = both(sides(one), split(two, 25.5, 0, 90), split(three, 70.5, 0, 90)); br = join(rect(33, 62, 39, 69), rect(57, 50, 63, 57)); return join(lit, br), join(sh, zero, four)
def lane_b():
    """Two worlds cut off by the frame."""
    f = rect(6, 6, 90, 90); a = disc(14, 82, 42) & f; b = disc(86, 10, 27) & f; l, r = split(a, 30, 0, 90); q = poly((0, 0), (9, 18), (0, 13), (-9, 18)); d = join(*[place((q, NONE), *polar(14, 82, u, 45), 45)[0] for u in (63, )]); d = join(*[bar(*polar(14, 82, u, t), *polar(14, 82, u + 9, t), 7) for t in (30, 60) for u in (47, 61)]); return join(l, cut(d, a, b)), join(r, b)
def court_b():
    """The rose of the heralds: five petals around five, with the points of its leaves between them."""
    c = (48, 48); pet = join(*[disc(*polar(*c, 25, 90 + 72 * k), 16.5) for k in range(5)]); inner = join(*[disc(*polar(*c, 10, 90 + 72 * k), 8) for k in range(5)]); sep = join(*[poly(polar(*c, 20, 126 + 72 * k), polar(*c, 38, 126 + 72 * k + 13), polar(*c, 46, 126 + 72 * k), polar(*c, 38, 126 + 72 * k - 13)) for k in range(5)])
    for k in range(5): pet = slit(pet, *c, *polar(*c, 60, 126 + 72 * k), 4.5)
    pet = pet - fat(inner, 4.5); core = inner - disc(*c, 5.5); return join(pet, core), cut(sep, pet, gap=4)
def claim_b():
    """Bolder."""
    c = (48, 58); back = poly((32, 60), (32, 32), (48, 22.8), (64, 32), (64, 60)) - tri(48, 53, 20); rays = join(*[poly(c, polar(*c, 52, a - 7), polar(*c, 52, a + 7)) for a in (90, 118, 146, 62, 34)]) & rect(6, 6, 90, 90)
    arms = join(poly((14, 50), (27, 50), (27, 78), (14, 78)), rect(69, 50, 82, 78)); seat = rect(32, 65, 64, 78); base = rect(6, 83, 90, 90); return join(back, arms, base), join(cut(rays, back, arms), seat)
def scepter_b():
    """With the rays of the dawn."""
    o = polar(48, 48, 21, 60); up = lambda s: move(turn(s, -30, 0, 0), *o); t = tri(o[0], o[1] + 10, 30); rays = join(*[sector(*o, 26, a - 11, a + 11) for a in range(-60, 181, 40)]) - disc(*o, 0); rays = cut(rays, t); collar = poly((-13, 22), (13, 22), (6, 32), (-6, 32)); rod = join(collar, rect(-5, 31, 5, 70)) ; rod = rod - rect(-9, 40, 9, 44.5) - rect(-9, 52, 9, 56.5); pom = poly((-10, 66), (10, 66), (0, 78)); return join(t, cut(up(join(rod, pom)), t)), cut(rays, up(rod))


ICONS = [land, map, globe, solar, world, city, citadel, claim, market, dock, dock_toll, dock_closed, port, station, lane, minor, court, praetorian, scepter, city_b, lane_b, court_b, claim_b, scepter_b]
