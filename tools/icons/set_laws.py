"""The nine reforms and the events."""
from motifs import *
from set_pilots import legion


def law_lungs():
    """The hood of a frysuit. Its hose brings air that somebody has cleaned."""
    hood = join(disc(42, 40, 34) & rect(0, 0, 96, 40), rect(8, 40, 76, 58), poly((8, 58), (76, 58), (62, 82), (22, 82))); pane = poly((16, 34), (24, 22), (60, 22), (68, 34), (68, 44), (60, 52), (24, 52), (16, 44))
    can = disc(42, 73, 17); hose = arc(66, 73, 24, 180, 360, 13) | rect(77, 40, 90, 73)
    for y in (50, 60, 70): hose = hose - rect(70, y, 96, y + 4.5)
    glint = poly((44, 27), (58, 27), (44, 47), (30, 47)); l, r = sides(cut(hood - pane, can), 42)
    for y in (66, 75.5): can = can - rect(33, y, 51, y + 4.5)
    return join(l, can, cut(hose, can)), r | glint
def law_laurel():
    """The food that the best clan wins, and its bow is a laurel."""
    box = rect(14, 53, 82, 90); lid = rect(8, 36, 88, 48); band = rect(42, 30, 54, 96); l, r = sides(join(box, lid) - rect(37, 0, 42, 96) - rect(54, 0, 59, 96)); bow = []
    for a, n in ((158, 40), (112, 26)): bow.append(laurel(48 - 3, 33, n, 17, a))
    a, b = mirror(both(*bow)); return join(l, a), r | b
def law_charter():
    """A deed with a great seal. The three arrows of the Silvers are pressed into it."""
    seal = disc(62, 60, 26); sheet = poly((10, 6), (56, 6), (72, 22), (72, 84), (10, 84)); fold = poly((56, 6), (72, 22), (56, 22)); sheet = sheet - fat(fold, 4)
    for y, x in ((20, 46), (32, 62), (44, 62), (56, 62)): sheet = sheet - rect(20, y, x, y + 5)
    arrows = [place((join(tri(0, 14, 14), rect(-2.5, 12, 2.5, 36)), NONE), *polar(62, 80, 38 if a == 90 else 34, a), a)[0] for a in (90, 128, 52)]
    tails = cut(join(poly((44, 70), (58, 80), (50, 96), (44, 88), (34, 92)), poly((80, 70), (66, 80), (74, 96), (80, 88), (90, 92))) & rect(0, 0, 96, 90), seal); return join(cut(sheet, seal, tails), seal - join(*arrows)), join(fold, tails)
def law_census():
    """Nine persons in a table. The clerk has come as far as the fifth."""
    one = lambda x, y: join(disc(x, y + 7.5, 7.5), disc(x, y + 25, 12.5) & rect(0, 0, 96, y + 25)); at = [(18.5 + 29.5 * i, 6 + 29.5 * j) for j in range(3) for i in range(3)]
    return join(*[one(*p) for p in at[:5]]), join(*[one(*p) for p in at[5:]])
def star(x, y, r): return poly(*[polar(x, y, r if i % 2 == 0 else r * .34, 45 * i) for i in range(8)])
def head(x):
    """A bald head in profile that looks to the left. x moves it."""
    return move(join(disc(54, 38, 32), poly((22, 36), (23, 46), (13, 60), (21, 62), (19, 68), (22, 71), (22, 79), (29, 83), (46, 80), (46, 90), (82, 90), (79, 74), (84, 58), (86, 38), (54, 38))), x, 0)
def law_sect():
    """Two Blues who grew up in one sect, with the stars on their temples."""
    a = head(4); sign = join(line([(42, 26), (57, 38), (76, 26)], 4.5), star(57, 38, 15), disc(42, 26, 5), disc(76, 26, 5)); return a - sign, cut(head(-9) & rect(0, 0, 60, 82), a)
def law_pension():
    """The helmet of a Gray who has served his time, and the money he was promised."""
    h = [move(grow(s, .88, 14, 6), -8, 0) for s in legion()]; coin = disc(70, 70, 20); l, r = [cut(s, coin) for s in h]; return join(l, coin - tri(70, 77.5, 21)), r
def law_quality():
    """The key of the Board: it opens every door, and it looks at you."""
    eye = leaf(8, 28, 80, 44, 0); hole = eye.buffer(-9); ball = disc(48, 28, 8.5); l, r = sides(rect(42, 44, 54, 90)); teeth = join(rect(54, 62, 74, 70), rect(54, 78, 68, 86)); return join(eye - hole, ball, l), cut(r, eye, gap=0) | teeth
def law_merit():
    """The stairs of the pyramid. Its top belongs to whoever climbs them."""
    k = math.sqrt(3); s = tri(48, 90, 84) & rect(0, 40, 96, 90); way = poly((41, 40), (55, 40), (66, 90), (30, 90)); l, r = sides(cut(s, way)); who = join(disc(48, 14, 8), poly((48 - 12 / k, 24), (48 + 12 / k, 24), (48 + 29 / k, 35), (48 - 29 / k, 35)))
    for y in (47, 58, 69, 80): way = way - rect(0, y, 96, y + 5)
    return join(l, who, way), r
def law_sky():
    """Somebody at the bottom of a shaft sees the Sun."""
    a = poly((6, 6), (28, 6), (20, 24), (30, 42), (22, 60), (32, 90), (6, 90)); b = poly((90, 6), (66, 6), (76, 22), (67, 38), (75, 60), (64, 90), (90, 90)); return join(a, disc(48, 27, 15), person(48, 54, .45)), b
def tunnel():
    """The roof of a tunnel has come down, and behind the stones a lamp still burns."""
    arch = join(arc(48, 48, 42, 0, 180, 12), rect(6, 48, 18, 90), rect(78, 48, 90, 90)) - sector(48, 48, 60, 40, 84); fall = turn(rect(48, 20, 66, 34), -22, 57, 27)
    s1 = poly((23, 90), (23, 62), (36, 56), (47, 74), (44, 90)); s2 = poly((49, 90), (52, 72), (64, 62), (73, 68), (73, 90)); s3 = turn(rect(41, 44, 59, 60), 28, 50, 52); l, r = both(split(s1, 36, 70, 100), split(s2, 62, 70, 80), split(s3, 50, 52, 62), split(fall, 57, 27, 60)); return join(arch & rect(0, 0, 60, 96), l), join(arch & rect(60, 0, 96, 96), r)
def song():
    """The forbidden song, cut like the Sigil of a Red."""
    note = disc(32, 68, 22) - tri(32, 58, 22, True); stem = rect(46, 6, 54, 68); flag = poly((54, 6), (86, 24.5), (86, 37), (54, 18.5)); return join(note, stem, flag), move(flag, 0, 22)
def cells():
    """Magnetic manacles. One of them is open already, for the price of a name."""
    a = ring(29, 31, 23, 10); x, y = 65, 62; b = arc(x, y, 23, 120, 330, 10); jaw = turn(arc(x, y, 23, -30, 120, 10), 55, *polar(x, y, 18, 120)); lock = turn(rect(37, 38, 57, 54), 45, 47, 46)
    return join(cut(a, lock), lock), cut(join(b, jaw), lock)
def carver():
    """The scalpel of a carver, and the Sigil of a Gold."""
    edge = join(poly((-6, 38), (-6, 30), (0, 0), (6, 6), (6, 38))) ; knife = place((join(edge, rect(-6, 43, 6, 100)) - rect(-9, 50, 9, 54.5) - rect(-9, 59, 9, 63.5), NONE), 18, 90, 236)[0]; d = disc(48, 36, 18) - tri(48, 44, 21); wing = join(rect(6, 18, 25, 26), rect(12, 31, 25, 39), rect(18, 44, 28, 52)); return knife, cut(join(d, wing, flip(wing)), knife)
def mourning():
    """A haemanthus bows its head and loses a petal."""
    stem = line(curve([(27, 90), (27, 64), (24, 48), (24, 32), (24, 14), (36, 9.5), (52, 9.5)]), 7, False); p = [laurel(56, 22, n, 12.5, a) for a, n in ((200, 26), (229, 37), (258, 41), (287, 41), (316, 37), (345, 26))]; l, r = both(*p); a, b = laurel(62, 68, 24, 13, 300); cup = sector(56, 21, 15, 0, 180); return join(stem, cup, cut(l, cup, gap=0), a), r | b
def shortweight():
    """A load that is lighter than its papers."""
    dx, dy = 28, 10; post = join(rect(44.5, 6, 51.5, 80), poly((36, 78), (60, 78), (66, 90), (30, 90))); beam = line([(48 - dx - 3, 20 - dy - 1), (48 + dx + 3, 20 + dy + 1)], 7); out = [cut(post, beam, gap=0), beam]
    for x, y in ((48 - dx, 20 - dy), (48 + dx, 20 + dy)): bowl = sector(x, y + 32, 15, 180, 360); out += [bowl, line([(x - 13, y + 33), (x, y + 3), (x + 13, y + 33)], 4.5)]
    return join(*out), NONE
def opera():
    """The mask of a singer. It laughs and weeps at once."""
    m = join(poly((8, 8), (42, 16), (76, 8), (76, 44), (8, 44)), oval(42, 44, 34, 40) & rect(0, 44, 96, 96)); m = m - (arc(26, 38, 10, 0, 180, 5.5)) - sector(42, 52, 18, 180, 270) - turn(leaf(50, 34, 19, 9, 0), 28, 59, 34) - arc(42, 76, 18, 15, 90, 6); l, r = sides(m, 42); rod = bar(72, 56, 86, 90, 8); return join(l, cut(rod, m, gap=0)) if False else l, r | cut(rod, m, gap=4)
def boot():
    """A boot that looks to the right. Its cuff lies at (0, 0), and it is 60 wide and 80 high."""
    up = poly((2, 0), (32, 0), (29, 34), (36, 44), (52, 49), (60, 58), (60, 66), (0, 66), (4, 34)); return join(up - rect(-5, 11, 40, 15.5), rect(0, 70.5, 60, 76), rect(0, 70.5, 20, 81))
def stranger():
    """Somebody has left a pair of wet boots at your door."""
    b = move(boot(), 6, 8); c = move(turn(boot(), 0, 0, 0), 30, 8); return b, cut(c, b)
def slingblade():
    """The slingBlade of the mines: half a moon on a hinge, and a long grip."""
    x, y, r = 40, 36, 30; moon = (disc(x, y, r) - disc(x + 9, y - 4, r - 6.5)) - half(x, y, -58) ; hx, hy = 58, 62; pin = disc(hx, hy, 9); grip = bar(hx, hy, 86, 90, 11); return join(moon, cut(grip, pin, gap=4.5), pin), NONE
def hideout():
    """A round hatch in the rock that is on no map. It stands half open."""
    rock = poly((20, 6), (70, 6), (90, 28), (90, 74), (74, 90), (18, 90), (6, 66), (6, 26)); hole = disc(40, 48, 31); door = disc(59, 48, 31); w = join(*[bar(59, 48, *polar(59, 48, 24, a), 6) for a in range(30, 391, 60)]); hub = disc(59, 48, 12) - disc(59, 48, 6); return door - cut(ring(59, 48, 25, 5), NONE) - (w - disc(59, 48, 12)), cut(rock - hole, door)
def hidden_city():
    """Towers that hang from the roof of a cave, with lamps in them."""
    def tower(x, w, y, n):
        t = join(rect(x - w, 6, x + w, y), rect(x - w * .6, y, x + w * .6, y + 12), poly((x - w * .6, y + 12), (x + w * .6, y + 12), (x, y + 12 + w * .6 * 1.732)))
        for i in range(n): t = t - rect(x - 7, 24 + i * 12, x - 2.2, 29 + i * 12) - rect(x + 2.2, 24 + i * 12, x + 7, 29 + i * 12)
        return split(t, x, 0, 90)
    roof = rect(6, 6, 90, 16); l, r = both(tower(19, 11, 40, 2), tower(48, 12, 60, 4), tower(77, 11, 34, 1)); g = join(rect(6, 78, 30, 90), rect(14, 72, 24, 90), rect(66, 72, 90, 90), rect(72, 64, 82, 90)); return join(roof, l), r | g
def hidden():
    """A ghostCloak: half of somebody is there, and the rest is a bend in the air."""
    who = person(40, 6, 1.05); l, r = sides(who, 40); out = []
    for i, y in enumerate(range(6, 90, 12)): out.append(move(r & rect(0, y, 96, y + 8), 5 + (i % 2) * 7, 0))
    return l, join(*out)


ICONS = [law_lungs, law_laurel, law_charter, law_census, law_sect, law_pension, law_quality, law_merit, law_sky, tunnel, song, cells, carver, mourning, shortweight, opera, stranger, slingblade, hideout, hidden_city, hidden]
