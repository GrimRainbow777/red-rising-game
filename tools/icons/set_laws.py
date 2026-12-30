"""The nine reforms and the events."""
from motifs import *
from set_pilots import legion


def law_lungs():
    """The hood of a frysuit. Its hose brings air that somebody has cleaned."""
    hood = join(disc(42, 40, 34) & rect(0, 0, 96, 40), rect(8, 40, 76, 58), poly((8, 58), (76, 58), (62, 82), (22, 82))); pane = poly((16, 34), (24, 22), (60, 22), (68, 34), (68, 44), (60, 52), (24, 52), (16, 44))
    can = disc(42, 72, 18); hose = arc(66, 66, 24, 180, 360, 12) | rect(78, 34, 90, 66); valve = can - ring(42, 72, 11, 4.5)
    for y in (43, 53, 63): hose = hose - rect(70, y, 96, y + 4.5)
    glint = poly((44, 27), (58, 27), (44, 47), (30, 47)); l, r = sides(cut(hood - pane, can), 42); return join(l, valve, cut(hose, can)), r | glint
def law_laurel():
    """The food that the best clan wins, and its bow is a laurel."""
    box = rect(14, 53, 82, 90); lid = rect(6, 36, 90, 48); band = rect(42, 30, 54, 96); l, r = sides(join(box, lid) - rect(37, 0, 42, 96) - rect(54, 0, 59, 96)); a, b = mirror(both(laurel(45, 33, 41, 16, 160), laurel(45, 33, 28.5, 16, 109)))
    return join(l, a), r | b
def law_charter():
    """A deed with a great seal. The three arrows of the Silvers are pressed into it."""
    seal = disc(61, 54, 27); sheet = poly((9, 6), (54, 6), (70, 22), (70, 81), (9, 81)); fold = poly((54, 6), (70, 22), (54, 22)); sheet = sheet - fat(fold, 4)
    for y in (19, 31, 43, 55, 67): sheet = sheet - rect(17, y, 44 if y == 19 else 60, y + 5.5)
    arrows = [place((join(tri(0, 14, 14), rect(-2.5, 12, 2.5, 34)), NONE), *polar(61, 73, 36 if a == 90 else 32, a), a)[0] for a in (90, 128, 52)]; dome = disc(61, 74, 7.5) & rect(0, 0, 96, 74)
    tail = poly((56, 74), (42, 68), (33, 86), (43, 84), (48, 90 + 2)); tails = cut(join(tail, flip(tail, 61)) & rect(0, 0, 96, 90), seal); l, r = split(cut(sheet, seal, tails), 54, 0, 90); return join(l, seal - join(*arrows, dome)), join(fold, tails, r)
def law_census():
    """Nine persons in a table. The clerk has come as far as the fifth."""
    one = lambda x, y: join(disc(x, y + 7.5, 7.5), disc(x, y + 25, 12.5) & rect(0, 0, 96, y + 25)); at = [(18.5 + 29.5 * i, 6 + 29.5 * j) for j in range(3) for i in range(3)]
    return join(*[one(*p) for p in at[:5]]), join(*[one(*p) for p in at[5:]])
def star(x, y, r): return poly(*[polar(x, y, r if i % 2 == 0 else r * .34, 45 * i) for i in range(8)])
def head(x):
    """A bald head in profile that looks to the left. x moves it."""
    return move(join(disc(47, 36, 30), poly((17, 34), (18, 45), (6, 61), (15, 63), (13, 69), (16.5, 72), (16, 81), (24, 85), (40, 80), (40, 90), (74, 90), (71, 72), (76, 56), (77, 36), (47, 36))), x, 0)
def law_sect():
    """Two Blues who grew up in one sect, with a line of stars on their temples."""
    a = head(0); l, r = split(a - star(38, 33, 14) - star(63, 25, 10.5) - star(65, 46, 9), 52, 24, 90); return l, r | (cut(head(13), a) & rect(50, 0, 96, 96))
def law_pension():
    """The helmet of a Gray who has served his time, and the money he was promised."""
    h = [move(grow(s, .88, 14, 6), -8, 0) for s in legion()]; coin = disc(70, 70, 20); l, r = [cut(s, coin) for s in h]; return join(l, coin - tri(70, 77.5, 21)), r
def law_quality():
    """The key of the Board: it opens every door, and it looks at you."""
    eye = leaf(8, 28, 80, 44, 0); hole = eye.buffer(-9); l, r = sides(disc(48, 28, 9)); return join(eye - hole, l, rect(42.5, 44, 53.5, 90), rect(53, 62, 73, 70.5), rect(53, 78, 67, 86.5)), r
def law_merit():
    """The pyramid has stairs on one side, and somebody has climbed them all."""
    s = poly((6, 90), (6, 77), (19, 77), (19, 63), (32, 63), (32, 49), (66, 49), (66 + 41 / math.sqrt(3), 90)); r, l = split(s, 53, 49, -60); return join(l, person(49, 6, .475) & rect(0, 0, 96, 44)), r
def law_sky():
    """The roof of rock splits, and there is a Sun behind it."""
    a = poly((6, 50), (17, 46), (27, 60), (23, 68), (38, 78), (35, 90), (6, 90)); b = poly((90, 46), (80, 42), (70, 57), (74, 66), (57, 76), (62, 90), (90, 90))
    sun = join(disc(48, 44, 17), *[bar(*polar(48, 44, 23, d), *polar(48, 44, 38, d), 7.5) for d in (30, 60, 90, 120, 150)]); return join(a, sun), b
def tunnel():
    """The roof of a tunnel comes down."""
    arch = join(arc(48, 43, 37, 0, 180, 11), rect(11, 43, 22, 80), rect(74, 43, 85, 80)) - line([(50, 0), (54, 11), (46, 15), (52, 24)], 5.5)
    a = poly((6, 90), (8, 70), (24, 60), (37, 70), (33, 90)); b = poly((38, 90), (43, 68), (58, 64), (67, 76), (63, 90)); c = poly((68, 90), (73, 70), (84, 64), (90, 76), (90, 90)); d = turn(rect(28, 37, 46, 54), 28, 37, 45); e = turn(rect(50, 25, 64, 39), -20, 57, 32)
    l, r = both(split(a, 24, 60, 80), split(b, 56, 64, 80), split(d, 38, 46, 62), split(e, 57, 32, 70), (NONE, c)); u, v = (cut(s, a, b, c) for s in sides(arch, 50)); return join(u, l), join(v, r)
def song():
    """The forbidden song, cut like the Sigil of a Red."""
    note = disc(32, 68, 22) - tri(32, 58, 22, True); stem = rect(46, 6, 54, 68); flag = poly((54, 6), (86, 24.5), (86, 37), (54, 18.5)); return join(note, stem, flag), move(flag, 0, 22)
def cells():
    """A prisoner looks out between the bars, with both hands on them."""
    bars = join(*[rect(x, 6, x + 7, 90) for x in (6, 28, 61, 83)]); who = join(disc(48, 27, 13), disc(48, 74, 33) & rect(0, 0, 96, 74), rect(15, 74, 81, 90)); hand = poly((22, 54), (26, 50), (41, 50), (41, 68), (35, 77), (22, 77)); hand = hand - rect(29, 57, 50, 61) - rect(29, 66, 50, 70)
    hands = join(hand, flip(hand)); bars = cut(bars, fat(hands, 2).buffer(-2), gap=4); return join(bars, hands), cut(who, bars, hand.convex_hull, flip(hand).convex_hull, gap=4)
def carver():
    """The scalpel of a carver, with the wings of a Gold."""
    edge = poly((38, 58), *curve([(58, 58), (61, 73), (55, 83), (38, 90)])); grip = join(rect(41, 6, 55, 48), rect(44, 48, 52, 54)); wings = []
    for y in (13, 21.5, 30): grip = grip - rect(38, y, 58, y + 4.5)
    for i, y in enumerate((12, 27.5, 43)): x = 6 + i * 8; wings.append(poly((x, y), (36, y), (36, y + 10.5), (x + 10.5 / math.sqrt(3), y + 10.5)))
    w = join(*wings); return join(grip, edge, w), flip(w)
def mourning():
    """A haemanthus bows its head and loses a petal."""
    x, y = 53, 24; stem = ribbon(curve([(20, 91), (24, 62), (13, 44), (16, 26), (19, 6), (48, 3), (53, 20)]), lambda t: 8.5 - 2.5 * t); cup = leaf(x, y + 7, 18, 12, 90); p = [laurel(x, y, n, 14, a) for a, n in ((207, 33), (233, 41), (259, 44), (285, 44), (311, 40), (337, 34))]; l, r = both(*p); a, b = laurel(67, 65.5, 25, 14, 300)
    l, r = (cut(s, stem, cup, gap=4.5) for s in (l, r)); return tuple(s & rect(0, 6, 96, 90) for s in (join(stem, cup, l, a), r | b))
def shortweight():
    """A load that is lighter than its papers."""
    beam = bar(12, 13, 84, 35, 8); post = cut(join(rect(44, 6, 52, 80), poly((36, 76), (60, 76), (68, 90), (28, 90))), beam, gap=0); crate = rect(6, 34, 34, 60); mark = join(bar(6, 34, 34, 60, 4.5), bar(6, 60, 34, 34, 4.5)); coin = disc(76, 62, 14)
    return join(beam, post, rect(17, 14, 23, 34), rect(73, 34, 79, 50), crate - (mark & rect(10, 38, 30, 56)), coin - tri(76, 67, 13)), NONE
def opera():
    """The mask of a singer. It laughs and weeps at once."""
    m = join(poly((8, 6), (42, 14), (76, 6), (76, 44), (8, 44)), oval(42, 44, 34, 42) & rect(0, 44, 96, 96)); m = m - arc(26, 38, 10, 0, 180, 5.5) - sector(42, 53, 18, 180, 270) - turn(leaf(50, 34, 19, 9, 0), 28, 59, 34) - arc(42, 77, 18, 15, 90, 6); l, r = sides(m, 42)
    return l, r | cut(bar(71, 56, 88, 92, 8) & rect(0, 0, 90, 90), m, gap=4)
def boot():
    """A boot that looks to the right. Its cuff lies at (0, 0), and it is 60 wide and 80 high."""
    up = poly((2, 0), (32, 0), (29, 34), (36, 44), (52, 49), (60, 58), (60, 66), (0, 66), (4, 34)); return join(up - rect(-5, 11, 40, 15.5), rect(0, 70.5, 60, 76), rect(0, 70.5, 20, 81))
def stranger():
    """Somebody has left a pair of wet boots at your door."""
    b = move(grow(boot(), .92, 0, 0), 6, 6); c = move(b, 28.5, 0); return join(b, rect(6, 84.5, 90, 90)), cut(c, b)
def slingblade():
    """The slingBlade of the mines: half a moon on a hinge, and a grip as long as an arm."""
    x, y = 39, 39; moon = disc(x, y, 33) - disc(x - 6, y + 10.4, 24) - sector(x, y, 70, 236, 311); hx, hy = polar(x, y, 28.5, -47); pin = disc(hx, hy, 9); u = polar(0, 0, 1, -48); grip = bar(hx, hy, hx + u[0] * 70, hy + u[1] * 70, 15) & rect(0, 0, 90, 90); r, l = split(grip, hx, hy, 132)
    return join(*[cut(s, pin, gap=4) for s in (moon, l)], pin), cut(r, pin, gap=4)
def hideout():
    """A round hatch in the rock that is on no map. Somebody has rolled it half aside."""
    rock = poly((6, 90), (6, 64), (15, 38), (28, 30), (36, 10), (54, 6), (66, 20), (80, 28), (90, 60), (90, 90)); hole = disc(37, 59, 23); door = disc(62, 59, 24); w = join(ring(62, 59, 13, 4.5), *[bar(62, 59, *polar(62, 59, 18.5, a), 4.5) for a in (90, 210, 330)]); l, r = split(rock - hole, 48, 0, 82); return join(cut(l, door), door - w), cut(r, door)
def hidden_city():
    """Towers that hang from the roof of a cave, with lamps in them."""
    def tower(x, w, y, n):
        v = w * .62; t = join(rect(x - w, 6, x + w, y), rect(x - v, y, x + v, y + 12), poly((x - v, y + 12), (x + v, y + 12), (x, y + 12 + v * 1.732)))
        for i in range(n): t = t - rect(x - 7.4, 22 + i * 11.5, x - 2.4, 27 + i * 11.5) - rect(x + 2.4, 22 + i * 11.5, x + 7.4, 27 + i * 11.5)
        return split(t, x, 0, 90)
    roof = rect(6, 6, 90, 16); l, r = both(tower(18, 12, 42, 2), tower(48, 13, 60, 4), tower(78, 12, 34, 1)); g = join(rect(6, 80, 34, 90), rect(12, 72, 24, 90), rect(62, 80, 90, 90), rect(70, 66, 82, 90)); return join(roof, l), r | g
def hidden():
    """A ghostCloak: half of somebody is there, and the rest is a bend in the air."""
    l, r = sides(person(42, 6, 1), 45); return l, join(*[move(r & rect(0, y, 96, y + 10), 5 + i % 2 * 7, 0) for i, y in enumerate((8, 23, 38, 52, 66, 80))])


ICONS = [law_lungs, law_laurel, law_charter, law_census, law_sect, law_pension, law_quality, law_merit, law_sky, tunnel, song, cells, carver, mourning, shortweight, opera, stranger, slingblade, hideout, hidden_city, hidden]
