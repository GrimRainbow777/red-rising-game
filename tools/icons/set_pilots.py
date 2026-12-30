"""The first sixteen icons. They set the hand for all others."""
from motifs import *


def credits():
    """Two coins of the Society, with the pyramid struck through them."""
    front = disc(35, 57, 29); hole = tri(35, 67.5, 31); back = cut(disc(61, 38, 29), front) - ring(61, 38, 22, 4.5)
    return front - hole, back | (hole & half(35, 0, 90, right=True))
def helium():
    """A fuel cell with the core of helium-3 in it: three balls, two protons and a neutron."""
    r = 12; g = GAP; d = (2 * r + g) * H; y = 48 + d / 2; a, b, c = disc(48, y - d, r), disc(48 - r - g / 2, y, r), disc(48 + r + g / 2, y, r)
    cap = poly((23, 20), (31, 6), (65, 6), (73, 20)); wall = poly((15, 25), (26, 25), (18, 37), (18, 59), (26, 71), (15, 71), (7, 58), (7, 38))
    return join(cap, turn(cap, 180), a, b, c), cut(join(wall, flip(wall)), a, b, c)
def influence():
    """The signet ring of a House, with its sign on the plate. The Institute gives its own out in iron."""
    plate = poly((23, 8), (73, 8), (73, 21), (61, 36), (35, 36), (23, 21)); band = disc(48, 60, 31) - disc(48, 60.5, 23); inside = disc(48, 60.5, 23) - disc(43, 66, 21.5); sign = tri(48, 13.5, 16.5, True)
    return tuple(move(turn(grow(s, .95), -30), -1.5, 2.5) for s in ((plate - sign) | cut(band, plate), cut(inside, plate)))
def standing():
    """The laurel of a victor, open at the top. Its leaves are few and fat, or it turns into a ring at 16 pixels."""
    leaves = []
    for a in (-58, -26, 6, 38): leaves.append(laurel(*polar(48, 47, 25, a), 23.5, 14.5, a + 61))
    lit, shade = both(*leaves); stem = line([(41, 87.5), polar(48, 47, 28, -62)], LINE); return mirror((join(lit, stem), shade))
def command():
    """The pyramid of the Society, cut into ranks. Orders go down."""
    k = 1 / math.sqrt(3); s = tri(48, 87, 80) & rect(6, 0, 90, 90)
    for y in (38, 61): s = s - line([(-12, y + 60 * k), (48, y), (108, y + 60 * k)], GAP)
    return sides(s)
def legion():
    """The closed helmet of a Gray."""
    shell = join(disc(48, 40, 34) & rect(0, 0, 96, 40), rect(14, 40, 82, 60), poly((14, 60), (82, 60), (64.7, 90), (31.3, 90))); slot = poly((22, 42), (74, 42), (74, 48), (67, 52), (53, 52), (53, 96), (43, 96), (43, 52), (29, 52), (22, 48))
    ear = poly((0, 57), (24, 57), (27, 62.2), (0, 62.2)); return sides(shell - slot - ear - flip(ear))
def fort():
    """A keep under a pulseShield."""
    dome = join(arc(48, 48, 42, 0, 180, THICK), rect(6, 48, 6 + THICK, 77), rect(90 - THICK, 48, 90, 77))
    for a in (60, 120): dome = dome - bar(48, 48, *polar(48, 48, 50, a), GAP)
    keep = join(poly((28, 42), (68, 42), (75, 77), (21, 77)), *[rect(x, 32, x + 8.2, 44) for x in (28, 43.9, 59.8)]) - tri(48, 78, 24); return join(keep, rect(6, 82, 90, 90)), dome
def mine():
    """The clawDrill: a metal hand that gnaws at the rock."""
    body = poly((32, 6), (64, 6), (72, 18), (72, 29), (24, 29), (24, 18)); cone = poly((33, 34), (63, 34), (48, 90)); drill = cone
    for y in (46, 59, 71): drill = slit(drill, 20, y + 8, 76, y - 8, 4.5)
    claw = cut(poly((19, 14), (19, 34), (17, 40), (17, 55), (34, 82), (13, 70), (6, 56), (6, 32)), cone); l, r = sides(drill); return join(body, claw, l), join(flip(claw), r)
def attack():
    """A razor through the land of a House."""
    blade = poly((39, 27), (57, 27), (57, 74), (48, 90), (39, 74)); hilt = join(rect(29, 15, 67, 22), rect(42.5, 6, 53.5, 17)); land = cut(tri(48, 19, 71, True), blade, hilt)
    l, r = both(sides(blade), sides(land)); return join(hilt, l), r
def rain():
    """StarShells on their way down."""
    return both(shell(21.5, 90, 1.31, 35), shell(9.5, 57.9, .9, 32.5), shell(58, 84.5, .9, 32.5))
def duel():
    """A razor that is stiff against a razor that is a whip."""
    lit, shade = place(razor(104, 13, 20, 27), 85.4, 9.6, 47); hilt = place((join(rect(-13, 0, 13, 6), rect(-4.5, 6, 4.5, 19)), NONE), 72, 72, 133)[0]
    whip = ribbon(curve([(68.6, 68.3), (59, 58), (50, 51.5), (40, 42), (30, 32), (24, 39), (15.4, 33), (4.4, 25), (8.4, 9), (24, 9), (40, 9), (45, 26), (30, 29)]), lambda t: max(.3, 11.5 * (1 - t) ** .7)); b = lit | shade
    return join(lit, cut(whip, b), cut(hilt, b)), shade
def circle():
    """Three people you rule through."""
    floor = rect(6, 0, 90, 90); a = person(48, 6, 1) & floor; b = person(26.5, 23.64, .79); return a, cut(join(b, flip(b)), a)
def rivals():
    """The standards of two Houses."""
    front, back = standard(30, 14), standard(66, 0); return front - tri(30, 48, 21, True), cut(back, front)
def reform():
    """A law of the Society on an open scroll."""
    sheet = rect(20, 21, 76, 75) - tri(43, 50, 24) - rect(29, 55, 57, 60) - rect(29, 65, 48, 70); return split(join(sheet, rect(10, 6, 86, 16), rect(10, 80, 86, 90)), 62, 0, 90)
def hc():
    """The holoCan that hangs over every common: a box with a picture on each side, and the pyramid floating in front of it."""
    face = poly((48, 14), (6, 21), (6, 79), (48, 88)); hole = poly((48, 21), (13, 27), (13, 72.7), (48, 80.5)); p = tri(48, 69.5, 34)
    low = flip(hole) & rect(48, 74.2, 76.15, 96); return join(face - hole, p, rect(44.5, 6, 51.5, 14.6)), cut(flip(face), p) - low


def endturn():
    """An hourglass of two pyramids, between the wings of the Society."""
    top = tri(48, 6, 39, True); level = rect(0, 0, 96, 19); wings = []
    for y, x in ((6, 6), (17, 12), (28, 18)): a = 20.5 + (y - 6) / math.sqrt(3); wings.append(poly((x, y), (a, y), (a + 6 / math.sqrt(3), y + 6), (x, y + 6)))
    w = join(*wings); return join(tri(48, 90, 39), top - level, w, flip(w)), top & level


ICONS = [credits, helium, influence, standing, command, legion, fort, mine, attack, rain, duel, circle, rivals, reform, hc, endturn]
