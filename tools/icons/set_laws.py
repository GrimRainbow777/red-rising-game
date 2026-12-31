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
    """Six persons in a table. The clerk has come as far as the fourth."""
    one = lambda x, y: join(disc(x, y + 9, 9), disc(x, y + 35, 13) & rect(0, 0, 96, y + 35), rect(x - 13, y + 34.9, x + 13, y + 39)); at = [(19 + 29 * i, 6 + 45 * j) for j in range(2) for i in range(3)]
    return join(*[one(*p) for p in at[:4]]), join(*[one(*p) for p in at[4:]])
def star(x, y, r): return poly(*[polar(x, y, r if i % 2 == 0 else r * .34, 45 * i) for i in range(8)])
def head(x):
    """A bald head in profile that looks to the left. x moves it."""
    return move(join(disc(47, 36, 30), poly((17, 34), (18, 45), (6, 61), (15, 63), (13, 69), (16.5, 72), (16, 81), (24, 85), (40, 80), (40, 90), (74, 90), (71, 72), (76, 56), (77, 36), (47, 36))), x, 0)
def law_sect():
    """The bald head of a Blue, with a line of stars on the temple. The sect puts them there."""
    l, r = split(head(6), 46, 80, 28); s = join(star(41, 36, 19), star(66, 25, 13), star(69, 49, 12)); return l - s, r - s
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
    """The props of a tunnel break under the rock."""
    post = rect(6, 25, 18, 90); half_ = bar(2, 8, 47, 31, 13) & rect(6, 6, 44, 96); half_ = half_ - poly((40, 10), (50, 10), (50, 60), (44, 60), (37, 34), (42, 26)); post = cut(post, half_); a = poly((23, 90), (25, 74), (33, 68), (40, 74), (42, 90)); b = poly((38, 66), (44, 52), (57, 49), (63, 60), (59, 74), (46, 76)); c = poly((49, 90), (52, 80), (66, 73), (73, 80), (73, 90))
    l, r = both(split(a, 33, 68, 80), split(b, 56, 49, 75), split(c, 65, 73, 80)); return join(l, post, half_), join(r, flip(post), flip(half_))
def song():
    """The forbidden song, cut like the Sigil of a Red."""
    note = disc(32, 68, 22) - tri(32, 58, 22, True); stem = rect(46, 6, 54, 68); flag = poly((54, 6), (86, 24.5), (86, 37), (54, 18.5)); return join(note, stem, flag), move(flag, 0, 22)
def cells():
    """Two hands on the bars of a cell."""
    bars = join(*[rect(x, 6, x + 7, 90) for x in (6, 30.5, 58.5, 83)]); hand = poly((18, 38), (23, 33), (42, 33), (42, 57), (35, 67), (18, 67)) - rect(28, 47, 50, 52.5); hands = join(hand, flip(hand)); return join(hands, cut(bars, hand.convex_hull, flip(hand).convex_hull, gap=4.5)), NONE
def carver():
    """The scalpel of a carver, and a seam that it left."""
    edge = poly(*curve([(-11, 0), (4, 6), (14, 20), (12, 42)]), (-11, 42)); grip = join(rect(-7, 47, 7, 55), rect(-11, 54, 11, 114)) - rect(-20, 61, 20, 66) - rect(-20, 72, 20, 77); l, r = split(join(edge, grip), -1, 0, 90); knife = place((l, r), 8, 88, 225)
    seam = join(bar(56, 90, 90, 56, 9), *[bar(x - 10, y - 10, x + 10, y + 10, 9) for x, y in ((64, 82), (82, 64))]) & rect(0, 0, 90, 90); return tuple(s & rect(6, 6, 90, 90) for s in (knife[0], join(knife[1], seam)))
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
    """Two footprints at your door."""
    def sole(x, y): return join(oval(x, y + 22, 17, 22) , poly((x - 16.7, y + 26), (x + 16.7, y + 26), (x + 11, y + 43), (x - 11, y + 43)), poly((x - 11, y + 48), (x + 11, y + 48), (x + 12.5, y + 58), (x + 7, y + 66), (x - 7, y + 66), (x - 12.5, y + 58))) - rect(0, y + 16, 96, y + 21) - rect(0, y + 28, 96, y + 33)
    return sole(27, 24), sole(69, 6)
def slingblade():
    """The slingBlade of the mines: half a moon on a short grip. A round pin between the two made it a magnifying glass."""
    moon = disc(43, 43, 37) - disc(34, 53, 31) - sector(43, 43, 80, 232, 316); hx, hy = polar(43, 43, 30, -45); u = polar(0, 0, 1, -45); at = lambda d: (hx + u[0] * d, hy + u[1] * d); col = bar(*at(1), *at(8), 24); grip = split(bar(*at(13), *at(60), 14) & rect(0, 0, 90, 90), hx, hy, -45)
    return join(cut(moon, col, gap=.1), col, grip[1]), grip[0]
def hideout():
    """A round hatch in the rock that is on no map. Somebody has rolled it half aside."""
    rock = poly((6, 90), (6, 64), (15, 38), (28, 30), (36, 10), (54, 6), (66, 20), (80, 28), (90, 60), (90, 90)); hole = disc(37, 59, 23); door = disc(62, 59, 24); w = join(ring(62, 59, 13, 4.5), *[bar(62, 59, *polar(62, 59, 18.5, a), 4.5) for a in (90, 210, 330)]); l, r = split(rock - hole, 48, 0, 82); return join(cut(l, door), door - w), cut(r, door)
def hidden_city():
    """Towers that hang from the roof of a cave, with lamps in them."""
    def tower(x, w, y, n):
        v = w * .6; t = join(rect(x - w, 6, x + w, y), rect(x - v, y, x + v, y + 9), poly((x - v, y + 9), (x + v, y + 9), (x, y + 9 + v * 1.732)))
        for i in range(n): t = t - rect(x - w + 4.5, 24 + i * 12, x + w - 4.5, 30 + i * 12)
        return split(t, x, 0, 90)
    rock = poly((6, 6), (90, 6), (90, 17), (6, 17)); l, r = both(tower(18.5, 12.5, 40, 1), tower(48, 12.5, 66, 3), tower(77.5, 12.5, 49, 2)); return join(rock, l), r
def hidden():
    """A ghostCloak: half of somebody is there, and the rest is a bend in the air."""
    l, r = sides(person(42, 6, 1), 45); return l, join(*[move(r & rect(0, y, 96, y + 10), 5 + i % 2 * 7, 0) for i, y in enumerate((8, 23, 38, 52, 66, 80))])


ICONS = [law_lungs, law_laurel, law_charter, law_census, law_sect, law_pension, law_quality, law_merit, law_sky, tunnel, song, cells, carver, mourning, shortweight, opera, stranger, slingblade, hideout, hidden_city, hidden]
