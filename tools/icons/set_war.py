"""Set 3: war, fleets, the Rising, the razor."""
from motifs import *


def march():
    """A gravBoot that lifts off on two flames."""
    boot = poly((22, 6), (60, 6), (55, 32), (60, 40), (80, 46), (90, 57), (22, 57), (27, 32)) - bar(16, 17, 66, 17, 4.5) - bar(56, 49, 72, 30, 4.5); front = poly((44, 0), (70, 0), (60, 34), (44, 34)); sole = poly((22, 62), (90, 62), (86, 69), (22, 69))
    return tuple(move(s, -6, 0) for s in (join(boot - front, sole), join(boot & front, poly((22, 74), (44, 74), (22, 90)), poly((62, 74), (84, 74), (62, 90)))))
def recruit():
    """The breastplate of recoilArmor, with the chevrons of a legion on it."""
    plate = poly((32, 8), (64, 8), (72, 20), (72, 44), (60, 65), (36, 65), (24, 44), (24, 20)) - disc(48, 5, 11.5) - line([(20, 58), (48, 41.8), (76, 58)], 5.5) - line([(20, 42), (48, 25.8), (76, 42)], 5.5)
    pad = poly((19, 10), (19, 40), (13, 40), (6, 28), (6, 17)); skirt = poly((36, 70), (45.5, 70), (45.5, 90), (30, 90), (27, 85)); return sides(join(plate, pad, flip(pad), skirt, flip(skirt)))
def war():
    """Two stiff razors, crossed under the sign of a House."""
    a, b = place(razor(110, 15.5, 18, 28), 8, 90, 226), place(razor(110, 15.5, 18, 28), 88, 90, 314); top = join(*a); return join(a[0], cut(b[0], top), tri(48, 8, 25, True)), join(a[1], cut(b[1], top))
def truce():
    """A razor whose blade has become a branch of laurel."""
    hilt = join(rect(-16, 0, 16, 7), rect(-5.5, 0, 5.5, 22)); leaves = [laurel(0, -63, 27, 16, 90)]
    for y in (-5, -26, -47): leaves += [laurel(3, y, 30, 15.5, 42), laurel(-3, y, 30, 15.5, 138)]
    a, b = both(*leaves); stem = rect(-3, -66, 3, 0); return place((join(cut(a, hilt), stem, hilt), cut(b, hilt)), 25, 71, 45)
def parley():
    """A House and a horned helmet of the Rising at one table."""
    floor = rect(0, 0, 96, 57); a = person(26, 6, .95) & floor & rect(6, 0, 96, 96); b = person(70, 6, .95) & floor & rect(0, 0, 90, 96); horn = poly((60, 19), (57, 6), (70, 11)); slit_ = poly((61, 14.5), (68.5, 18.5), (68.5, 22), (62, 20)); f = lambda s: flip(s, 70)
    table = join(rect(6, 62, 90, 70), poly((26, 75), (70, 75), (61, 90), (35, 90))); return join(a, table), join(b, horn, f(horn)) - slit_ - f(slit_)
def ship():
    """A torchShip under way."""
    return place(tuple(af.scale(s, 1.12, 1.12, origin=(0, 0)) for s in warship(23)), 90, 6, 45)
def prize():
    """A captured ship in the laurel of the victor."""
    s = move(join(*warship(0)), 48, 6); l, r = sides(s); a, b = mirror(both(*[laurel(x, y, 27, 14.5, a) for x, y, a in ((40, 86, 168), (21, 75, 118), (13, 52, 80))])); return join(l, a), join(r, b)
def shelling():
    """The turret of a railgun fires."""
    base = rect(6, 84, 90, 90); dome = split(sector(33, 79, 27, 0, 180), 40, 0, 90); guns = []
    for a in (-15, 0): x, y = 34 + a * .5, 62 + a * .866; guns.append(join(bar(x, y, x + 36, y - 20.8, 10), bar(x + 30, y - 17.3, x + 36, y - 20.8, 12.5)))
    fire = poly((67, 24), (75, 6), (80, 20), (90, 20), (84, 31), (90, 46), (76, 42)); return join(base, cut(join(*guns), join(*dome)), dome[0]), join(fire, dome[1])
def boarding():
    """A leechCraft has burned its way into a hull."""
    body = join(disc(48, 40, 22), poly((28.5, 30), (48, 6), (67.5, 30))); teeth = [poly((x - 6, 66), (x + 6, 66), (x, 82)) for x in (34, 48, 62)]; claw = poly((22, 40), (22, 50), (17, 56), (17, 70), (8, 62), (8, 50)); hull = poly((6, 74), (24, 74), (34, 90), (6, 90)); l, r = sides(body)
    return join(l, *teeth, claw), join(r, flip(claw), hull, flip(hull))
def voices():
    """A speaking horn, and the last of its waves breaks."""
    horn = poly((24, 38), (52, 16), (52, 80), (24, 58)); grip = poly((9, 63), (19, 63), (25, 82), (15, 82)); w = [arc(16, 48, r, -33, 33, 8.5) for r in (47, 60.5, 74)]; w[2] = w[2] - bar(16, 48, 96, 35, 7) - bar(16, 48, 96, 61, 7)
    l, r = split(horn, 0, 48, 0); return join(l, rect(6, 38, 19, 58), grip), join(r, *w)
def triumph():
    """The horses and the wheel of a chariot. The victor wears the laurel, they pull him."""
    horse = poly((61, 6), (66, 13), (74, 16), (90, 33), (86, 40), (80, 41), (70, 34), (69, 44), (75, 54), (72, 64), (66, 68), (66, 90), (57, 90), (56, 70), (30, 62), (30, 40), (44, 36), (50, 22), (58, 14)); far = move(horse, 11, -2) & rect(0, 6, 90, 90); leg = poly((72, 58), (88, 52), (90, 57), (84, 72), (77, 72), (80, 62), (70, 66))
    hub = disc(27, 69, 21); wheel = ring(27, 69, 21, 6) | disc(27, 69, 5.5); car = Polygon(curve([(6, 30), (16, 34), (26, 30), (36, 22)]) + [(36, 60), (6, 60)]).buffer(0)
    for a in (30, 90, 150): wheel = wheel | bar(*polar(27, 69, 18, a), *polar(27, 69, 18, a + 180), 5)
    return join(wheel, cut(join(horse, leg), hub)), cut(car, hub, horse)
def uprising():
    """A slingBlade held up among raised fists."""
    fist = join(poly((-10, 0), (10, 0), (10, 15), (6, 21), (6, 80), (-7, 80), (-7, 21), (-10, 16))) - bar(-12, 11, 5, 11, 3.5); mine_ = poly((-11, 0), (11, 0), (11, 15), (7, 20), (7, 60), (-7, 60), (-7, 20), (-11, 15)); a = place(slingblade(1.14, 21, 18), 57, 84, 90)[0]; hand = join(cut(a, move(mine_, 57, 65), gap=3), move(mine_, 57, 65)) & rect(0, 0, 96, 90)
    return hand, cut(join(move(fist, 22, 58), move(fist, 80, 42)) & rect(6, 0, 90, 90), hand)
def strike():
    """A miner of the Reds with folded arms."""
    hat = join(sector(48, 25, 19, 0, 180), rect(23, 25, 73, 31)) - disc(48, 16.5, 6); face = sector(48, 36, 13, 180, 360); body = join(rect(26, 48, 70, 90), sector(26, 68, 20, 90, 180), sector(70, 68, 20, 0, 90), rect(6, 68, 90, 90)); body = body - disc(48, 38, 16)
    a1 = join(poly((6, 48), (24, 48), (21, 72), (6, 90)), bar(6, 81.5, 74, 66, 14)) & body & rect(6, 0, 90, 88); a2 = flip(a1); return join(hat, face, a1, cut(a2, a1)), cut(body, a1, a2)
def raid():
    """The demonHelm of the Sons, a face that screams."""
    skull = poly((20, 36), (48, 22), (76, 36), (78, 55), (69, 82), (60, 90), (36, 90), (27, 82), (18, 55)); horn = poly((19, 31), (11, 18), (14, 6), (23, 17), (36, 22.5)); eye = poly((23, 42), (43.5, 53), (43.5, 59), (34, 59), (25, 52))
    mouth = poly((34, 65), (62, 65), (65, 73), (59, 85), (37, 85), (31, 73)) - poly((36, 64), (46, 64), (41, 75)) - poly((50, 64), (60, 64), (55, 75)); return sides(join(skull, horn, flip(horn)) - eye - flip(eye) - mouth)
def fallen():
    """The sign of a House breaks."""
    land = tri(45, 7, 74, True); a = poly((-9, 0), (55, 0), (44, 20), (54, 32), (27, 46), (-9, 46)); c = poly((-9, 46), (27, 46), (54, 32), (62, 48), (99, 60), (99, 99), (-9, 99)); one = land & a; three = move(turn(land & c, 14, 48, 70), 3, 8)
    return tuple(grow(move(s, .5, 0), .93) for s in (join(one, cut(three, one)), cut(move(turn(land - a - c, -10, 70, 20), 3, 8), one, three)))
def obsidian():
    """The helmet of an Obsidian. Its horns are their Sigil."""
    moon = (disc(48, 1, 49) - disc(48, -17, 51)) & rect(0, 8, 96, 96); dome = cut(disc(48, 34, 22), moon) & rect(0, 0, 96, 40); face = cut(poly((22, 42), (74, 42), (74, 68), (62, 91), (56, 91), (56, 73), (40, 73), (40, 91), (34, 91), (22, 68)), moon); eye = poly((27.5, 57), (43, 57), (43, 67), (33, 67), (27.5, 62)); nose = poly((43, 54), (53, 54), (55, 80), (48, 89), (41, 80))
    a, b = sides(join(moon, dome, face - eye - flip(eye), nose)); f = lambda s: af.scale(s, .915, 1, origin=(48, 48)) & rect(6, 0, 90, 90); return f(a), f(b)
def truth():
    """The mask of a god is broken."""
    rays = join(*[poly(polar(48, 46, 28, a - 14), polar(48, 46, 28, a + 14), polar(48, 46, 41, a)) for a in range(0, 181, 30)]); face = join(sector(48, 46, 23, 0, 180), poly((25, 46), (71, 46), (67, 70), (56, 84), (40, 84), (29, 70))); eye = poly((30, 43), (44, 47), (44, 52), (34, 52)); mouth = rect(41, 65, 55, 70)
    mask = join(rays, face - eye - flip(eye) - mouth); z = poly((60, 0), (52, 20), (60, 34), (47, 48), (56, 62), (46, 96), (120, 96), (120, 0)); one = move(mask - z, -1.2, 1); return one, cut(move(turn(mask & z, 12, 60, 60), 4, 4), one, gap=4.5)
def blade():
    """A razor, half blade and half lash."""
    hilt = place((join(rect(-15, 0, 15, 7), rect(-5.5, 7, 5.5, 23)), NONE), 25.5, 70.5, 45)[0]; stiff = split(bar(29, 67, 50, 46, 16), 29, 67, 45); lash = ribbon(curve([(49.9, 46.1), (58, 38), (45, 33), (45, 21), (45, 9), (62, 4), (69, 16), (74, 26), (68, 38), (90, 35)]), lambda t: 16 * (1 - t) ** .7 + .3); return join(hilt, stiff[0], lash), stiff[1]
def stance_high():
    """A razor held high, about to fall."""
    r = place(razor(84, 17, 18, 30), 90, 21, 0); a = arc(14, 21, 72, -50, -17, 12); x, y = polar(14, 21, 66, -49); return r[0], join(r[1], a, place((poly((-15, 0), (15, 0), (0, -24)), NONE), x, y, -143)[0])
def stance_low():
    """A razor held low, about to rise."""
    return tuple(af.scale(s, 1, -1, origin=(48, 48)) for s in stance_high())
def stance_bind():
    """A lash has wound itself around a stiff blade."""
    T = lambda s: place((s, NONE), 88, 8, 45)[0]; r = place(razor(111, 18, 19, 31), 88, 8, 45); b = [bar(16, y + 5, -16, y - 5, 9) for y in (68, 39)]; lash = ribbon(curve([(15.8, 73), (28, 77), (38, 70), (48, 59)]), lambda t: 9); tail = ribbon(curve([(-15.8, 34), (-28, 30), (-36, 36), (-48, 48)]), lambda t: 9 * (1 - t) ** .6)
    band = T(join(*b, lash, tail)); return join(cut(r[0], band), band), cut(r[1], band)
def yielded():
    """An open hand, and a razor on the ground."""
    r = place(razor(84, 13, 18, 24), 90, 78, 0); hand = join(poly((34, 6), (66, 6), (70, 11), (70, 46), (61, 61), (41, 61), (30, 47), (30, 11)), poly((33, 53), (12, 35), (18, 26), (33, 36))) - rect(40.2, 0, 45.2, 28) - rect(54.8, 0, 59.8, 28); return join(r[0], hand), r[1]
def spared():
    """A razor on the shoulder of somebody who kneels."""
    man = join(disc(33, 26, 12), poly((19, 43), (43, 43), (45, 58), (71, 58), (71, 84), (79, 84), (79, 90), (59, 90), (59, 70), (40, 70), (31, 90), (6, 90), (6, 82), (17, 82), (16, 61))); r = place(razor(60, 12, 14, 23), 36, 38, 210); return join(cut(man, join(*r)), r[0]), r[1]
def death():
    """A razor in the ground, and somebody who lies under a cloth."""
    r = place(razor(104, 15, 18, 36), 48, 110, 270); body = join(disc(17, 67, 11), poly((32, 62), (42, 56), (56, 62), (76, 68), (81, 56), (90, 60), (90, 79), (32, 79))); r = tuple(cut(s, body) for s in r); r = tuple(s & rect(0, 0, 96, 70) for s in r); return join(r[0], rect(6, 84, 90, 90)), join(r[1], body)


ICONS = [march, recruit, war, truce, parley, ship, prize, shelling, boarding, voices, triumph, uprising, strike, raid, fallen, obsidian, truth, blade, stance_high, stance_low, stance_bind, yielded, spared, death]
