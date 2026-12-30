"""Land, worlds and power."""
from motifs import *


def land():
    """The marker of a province on the map, with the battlement on its upper edge, and the next province behind it."""
    def mark(x, y, s):
        w = s / 7; return join(poly((x - s / 2, y), (x + s / 2, y), (x, y + s * H)), *[rect(x - s / 2 + i * w, y - 9, x - s / 2 + (i + 1) * w, y + .1) for i in (0, 2, 4, 6)])
    front, back = mark(33, 43, 54), mark(60, 15, 60); return slit(front, 0, 53, 96, 53, 4.5), cut(back, front)
def map():
    """A sheet folded into three panels, with a lane that leads to a province."""
    f = lambda a, b, u, v: poly((a, u), (b, v), (b, v + 50), (a, u + 50)); one, two, three = f(6, 30, 40, 26), f(30, 66, 26, 40), f(66, 90, 40, 26)
    mark = tri(56, 6, 36, True); lane = join(*[bar(x, y, x + 9, y - 4.5, 7) for x, y in ((12, 73), (28, 65), (44, 57))]); return cut(join(one, three), mark) - lane | mark, cut(two, mark) - lane
def globe():
    """A world with its axis, to be turned by hand."""
    b = disc(48, 48, 34); mer = oval(48, 48, 19, 43) - oval(48, 48, 14.5, 41); l, r = sides(b - mer - rect(0, 45.75, 96, 50.25))
    pole = rect(43.5, 2.5, 52.5, 9); return tuple(turn(s, -30) for s in (join(l, pole, turn(pole, 180)), r))
def solar():
    """The Sun in its corner, and worlds on their orbits. The outer one has a ring."""
    c = (6, 90); a = disc(*polar(*c, 48, 24), 10); x, y = polar(*c, 78, 52); b = disc(x, y, 14.5); sun = disc(*c, 31); orbits = join(arc(*c, 52, 0, 90, 8), arc(*c, 84, 0, 90, 8)); f = rect(6, 6, 90, 90)
    r = turn(oval(x, y, 27, 8.5) - oval(x, y, 20, 3.4), -30, x, y); up = turn(rect(x - 40, y - 40, x + 40, y), -30, x, y); r = r - (disc(x, y, 16) & up)
    return join(sun, a, cut(b, r - up, gap=4), r) & f, cut(orbits, a, b, r) & f
def world():
    """A world with the flag of one House on it."""
    ball = disc(48, 99, 43) & rect(0, 0, 96, 90); holes = join(disc(25, 81, 4.8), disc(47, 71, 4)); pole = rect(29, 6, 36, 60); flag = poly((41, 8), (89, 8), (78, 25), (89, 42), (41, 42)) - tri(58, 15.5, 18, True)
    l, r = split(ball - holes, 55, 0, 90); return join(flag, pole, cut(l, pole)), r
def city():
    """The spires of Agea, and the bridges between them."""
    mid = poly((35, 90), (35, 47), (40.5, 37.5), (40.5, 22), (48, 6), (55.5, 22), (55.5, 37.5), (61, 47), (61, 90)); left = poly((6, 90), (6, 62), (27, 49.9), (27, 90)); right = poly((69, 90), (69, 24), (90, 36.1), (90, 90))
    br = join(rect(27, 67, 35, 75), rect(61, 52, 69, 60)); win = join(*[rect(10.5, y, 16.5, y + 4.8) for y in (66, 75)]); a, b, c = split(mid, 48, 0, 90), split(left - win, 20, 0, 90), split(right, 77, 0, 90); lit, sh = both(a, b, c); return join(lit, br), sh
def citadel():
    """The palace of the Sovereign on its terraces, and over it the tower like a sword."""
    sword = poly((39, 47), (39, 20), (48, 5.8), (57, 20), (57, 47)); hill = poly((27, 52), (69, 52), (90, 90), (6, 90)); gate = join(disc(48, 75, 8), rect(40, 75, 56, 90)); hill = hill - gate - (rect(0, 65, 37, 70) | rect(59, 65, 96, 70))
    side = join(poly((23, 47), (23, 35), (28, 27), (33, 35), (33, 47))); side = join(side, flip(side)); return both(sides(join(sword, hill)), sides(side) if False else (NONE, side))
def claim():
    """The Morning Throne: its back is the rising sun."""
    c = (48, 48); back = join(disc(48, 35, 16) & rect(0, 0, 96, 35), rect(32, 35, 64, 55)) - tri(48, 49, 20); rays = join(*[sector(*c, 42, a - 8, a + 8) for a in (90, 121, 152, 59, 28)]) - disc(*c, 31)
    arm = join(rect(16, 50, 27, 80), rect(10, 45, 27, 54)); body = join(arm, flip(arm), rect(26, 60, 70, 70)); base = rect(6, 84, 90, 90); return join(back, body, base), cut(rays, back, body)
def market():
    """An awning in stripes over a coin."""
    lit, sh = [], []
    for i in range(5):
        a, b = 20 + 11.2 * i, 20 + 11.2 * (i + 1); c, d = 6 + 16.8 * i, 6 + 16.8 * (i + 1); (sh if i % 2 else lit).append(poly((a, 6), (b, 6), (d, 34), ((c + d) / 2, 43), (c, 34)))
    coin = disc(48, 69, 21) - tri(48, 77, 22); posts = join(rect(10, 46, 18, 90), rect(78, 46, 86, 90)); return join(*lit, coin), join(*sh, posts)
def gantry():
    """The gate of a dock. Its left leg is lit."""
    a = join(poly((14, 6), (49, 6), (49, 18), (6, 18), (6, 12)), rect(9, 18, 19, 82), rect(6, 81, 23, 90)); return sides(join(a, flip(a)))
def dock():
    """The gate of the docks of Phobos, and a ship on its way out."""
    s = poly((48, 24), (57, 46), (57, 57), (68, 68), (68, 83), (58, 83), (55, 90), (41, 90), (38, 83), (28, 83), (28, 68), (39, 57), (39, 46)); return both(sides(s), gantry())
def dock_toll():
    """The same dock, and the coin it costs."""
    return both((disc(48, 57, 20.5) - tri(48, 65, 22), NONE), gantry())
def dock_closed():
    """The same dock, shut by its bars."""
    return both((join(*[poly((24, y), (72, y), (66, y + 9), (30, y + 9)) for y in (25, 42, 59, 76)]), NONE), gantry())
def port():
    """A shuttle that leaves the pad of a city."""
    hull = poly((48, 6), (62, 28), (62, 57), (34, 57), (34, 28)); wing = poly((29, 36), (29, 57), (6, 68), (6, 58)); l, r = sides(hull - rect(40, 25, 56, 31)); fire = join(poly((34, 62), (46, 62), (40, 78)), poly((50, 62), (62, 62), (56, 78))); return join(l, wing, rect(12, 82, 84, 90)), join(r, flip(wing), fire)
def station():
    """A spindle in space with a ring around it."""
    sp = poly((48, 6), (57, 23), (57, 33), (64, 42), (64, 58), (57, 66), (57, 74), (48, 90), (39, 74), (39, 66), (32, 58), (32, 42), (39, 33), (39, 23)); o = oval(48, 49, 42, 21) - oval(48, 45.5, 29, 9.5); low = rect(0, 49, 96, 96); front = o & low; back = cut(o - low, sp)
    for a in (-1, 1): front = front - bar(48 + a * 13, 49, 48 + a * 17, 75, 4.5)
    l, r = sides(cut(sp, o & low)); return join(l, front), join(r, back)
def lane():
    """Two worlds, and a fleet on its way between them."""
    a, b = (25, 71), (75, 75); l, r = split(disc(*a, 19), 30, 0, 90); s = disc(*b, 15); o = (48, 56)
    dash = join(*[sector(*o, 42, t - 9, t + 9) - disc(*o, 34) for t in (156, 126, 28, 2)]); tip = place((poly((0, 0), (14, 32), (0, 24), (-14, 32)), NONE), 76, 20, 0)[0]; return join(l, cut(dash, disc(*a, 19), s), tip), join(r, s)
def minor():
    """The villa of a minor House."""
    roof = poly((48, 6), (90, 30.2), (6, 30.2)) - tri(48, 14.5, 13, True); cols = both(*[split(rect(x, 41, x + 16, 75), x + 8, 0, 90) for x in (9, 71)]); door = join(disc(48, 58, 13) & rect(0, 0, 96, 58), rect(35, 58, 61, 75)); arch = door - join(disc(48, 58, 6.5), rect(41.5, 58, 54.5, 76))
    return both((join(roof, rect(9, 35, 87, 41), rect(6, 80, 90, 90), arch), NONE), cols)
def court():
    """The noble rose."""
    left = poly(*curve([(56, 62), (26, 64), (10, 42), (18, 16), (26, 20), (32, 40), (62, 48), (62, 54), (60, 59), (56, 62)])); right = poly(*curve([(50, 63), (78, 63), (90, 40), (79, 15), (68, 20), (60, 30), (50, 40)])); ball = disc(48, 26, 20)
    core = cut(ball - ribbon(curve([(35, 33), (37, 19), (55, 13), (58, 26), (59, 35), (47, 35), (47, 27)]), lambda t: 4.5), left); stem = rect(45, 60, 51, 90)
    return join(left, core, cut(stem, left, right), leaf(44, 87, 35, 15, 160)), join(cut(right, left.convex_hull, ball), leaf(52, 87, 35, 15, 20))
def praetorian():
    """The helm of a Praetorian: the head of a serpent with its fangs, and its hood of scales."""
    head = poly((48, 6), (61, 11), (70, 26), (69, 41), (60, 57), (54, 72), (48, 60), (42, 72), (36, 57), (27, 41), (26, 26), (35, 11)); eye = poly((32, 31), (44, 41), (44, 46), (34.5, 39.5)); hood = poly((78, 10), (90, 36), (83, 60), (64, 90), (32, 90), (13, 60), (6, 36), (18, 10))
    h = cut(hood, head.convex_hull)
    for y in (30, 54, 78): h = h - line([(-12, y - 34.6), (48, y), (108, y - 34.6)], GAP)
    h = join(*[p for p in parts(h) if p.area > 60]); return head - eye - flip(eye) - bar(48, 0, 48, 29, 4.5) - bar(48, 50, 48, 70, 4.5), h
def scepter():
    """The Dawn Scepter: a rising sun with the sign of the Society, and under it the withered heart of a warlord."""
    d = 48; o = (62, 34); up = lambda s: move(turn(s, d - 90, 0, 0), *o); sun = poly(*[polar(*o, 28 if i % 2 == 0 else 18.5, d + 18 + 36 * i / 2) for i in range(20)]) - tri(o[0], o[1] + 6.8, 20.5)
    heart = join(disc(-4.9, 28, 5.9), disc(4.9, 28, 5.9), poly((-10.2, 30.8), (10.2, 30.8), (0, 43.5))); rod = join(rect(-5, 36, 5, 72), rect(-11, 50, 11, 56.5), poly((-10, 68), (10, 68), (0, 78)))
    h = cut(up(heart), sun | disc(*o, 18.5), gap=4); return join(sun, cut(up(rod), h, sun, gap=4.5)), h
def scepter_b():
    """The heart lit, the grip in the shade."""
    d = 48; o = (62, 34); up = lambda s: move(turn(s, d - 90, 0, 0), *o); sun = poly(*[polar(*o, 28 if i % 2 == 0 else 18.5, d + 18 * i) for i in range(20)]) - tri(o[0], o[1] + 6.8, 20.5)
    rod = join(rect(-5.5, 24, 5.5, 72), poly((-14, 32), (14, 32), (8, 41), (-8, 41)), rect(-10, 60, 10, 66), poly((-9, 67), (9, 67), (0, 78))) - rect(-20, 44, 20, 48.5); return cut(sun, NONE) | cut(up(rod), disc(*o, 18.5), gap=2), NONE


ICONS = [land, map, globe, solar, world, city, citadel, claim, market, dock, dock_toll, dock_closed, port, station, lane, minor, court, praetorian, scepter, scepter_b]
