"""Set 3: war, fleets, the Rising, the razor."""
from motifs import *


def march():
    """A winged gravBoot lifts off on two flames."""
    boot = poly((31, 6), (64, 6), (58, 30), (63, 39), (82, 46), (90, 55), (90, 62), (29, 62), (29, 50), (34, 30)) - bar(16, 17, 80, 17, 4.5) - bar(60, 49, 76, 30, 4.5); front = poly((49, 0), (80, 0), (64, 32), (49, 32)); wing = join(*[poly((x, y), (30, y), (30, y + 6.5), (x + 6.5 / math.sqrt(3), y + 6.5)) for x, y in ((6, 22), (12, 33.5), (18, 45))])
    return join(boot - front, cut(wing, boot)), join(boot & front, poly((29, 67), (53, 67), (22, 90)), poly((64, 67), (88, 67), (57, 90)))
def recruit():
    """The breastplate of recoilArmor, with the chevrons of a legion on it."""
    plate = poly((32, 8), (64, 8), (72, 20), (72, 44), (60, 65), (36, 65), (24, 44), (24, 20)) - disc(48, 5, 11.5) - line([(20, 58), (48, 41.8), (76, 58)], 5.5) - line([(20, 42), (48, 25.8), (76, 42)], 5.5)
    pad = poly((19, 10), (19, 40), (13, 40), (6, 28), (6, 17)); skirt = poly((36, 70), (45.5, 70), (45.5, 90), (30, 90), (27, 85)); return sides(join(plate, pad, flip(pad), skirt, flip(skirt)))
def war():
    """Two stiff razors, crossed under the sign of a House."""
    a, b = place(razor(110, 15.5, 18, 28), 8, 90, 226), place(razor(110, 15.5, 18, 28), 88, 90, 314); top = join(*a); return fit((join(a[0], cut(b[0], top), tri(48, 8, 25, True)), join(a[1], cut(b[1], top))))
def truce():
    """A razor whose blade has become a branch of laurel."""
    hilt = join(rect(-16, 0, 16, 7), rect(-5.5, 0, 5.5, 22)); leaves = [laurel(0, -63, 27, 16, 90)]
    for y in (-5, -26, -47): leaves += [laurel(3, y, 30, 15.5, 42), laurel(-3, y, 30, 15.5, 138)]
    a, b = both(*leaves); stem = rect(-3, -66, 3, 0); return fit((place((join(cut(a, hilt), stem, hilt), cut(b, hilt)), 25, 71, 45)))
def parley():
    """A House and a horned helmet of the Rising at one table."""
    floor = rect(0, 0, 96, 57); a = person(26, 6, .95) & floor & rect(6, 0, 96, 96); b = person(70, 6, .95) & floor & rect(0, 0, 90, 96); horn = poly((60, 19), (57, 6), (70, 11)); slit_ = poly((61, 14.5), (68.5, 18.5), (68.5, 22), (62, 20)); f = lambda s: flip(s, 70)
    table = join(rect(6, 62, 90, 70), poly((26, 75), (70, 75), (61, 90), (35, 90))); return fit((join(a, table), join(b, horn, f(horn)) - slit_ - f(slit_)))
def ship():
    """A torchShip under way."""
    return fit(place(tuple(af.scale(s, 1.1, 1.1, origin=(0, 0)) for s in warship(20)), 90, 6, 45))
def prize():
    """A captured ship in the laurel of the victor."""
    s = move(af.scale(join(*warship(0)), .86, .96, origin=(0, 0)), 48, 6); l, r = sides(s); a, b = mirror(both(*[laurel(x, y, 26, 14.5, a) for x, y, a in ((40.5, 85.5, 168), (18.5, 75, 116), (12.5, 52, 82))])); return fit((join(l, cut(a, s, gap=4.5)), join(r, cut(b, s, gap=4.5))))
def shelling():
    """The turret of a railgun fires."""
    base = rect(6, 84, 90, 90); dome = split(sector(33, 79, 27, 0, 180), 40, 0, 90); guns = []
    for a in (-15.5, 0): x, y = 33 + a * .5, 61.5 + a * .866; guns.append(join(bar(x, y, x + 34, y - 19.6, 10), bar(x + 27, y - 15.6, x + 34, y - 19.6, 12.5)))
    u, v = polar(0, 0, 1, 30), polar(0, 0, 1, 120); fire = poly(*[(67.5 + a * u[0] + b * v[0], 31.5 + a * u[1] + b * v[1]) for a, b in ((0, -10), (7, -22), (10, -9), (25, 0), (10, 9), (7, 22), (0, 10))]); return join(base, cut(join(*guns), join(*dome)), dome[0]), join(fire, dome[1])
def boarding():
    """A leechCraft has burned its way into a hull."""
    body = join(disc(48, 40, 22), poly((28.5, 30), (48, 6), (67.5, 30))); teeth = [poly((x - 6, 66), (x + 6, 66), (x, 82)) for x in (34, 48, 62)]; claw = poly((22, 40), (22, 50), (17, 56), (17, 70), (8, 62), (8, 50)); hull = poly((6, 74), (24, 74), (34, 90), (6, 90)); l, r = sides(body)
    return join(l, *teeth, claw), join(r, flip(claw), hull, flip(hull))
def voices():
    """A speaking horn, and the last of its waves breaks."""
    horn = poly((21.5, 37), (47, 15), (47, 81), (21.5, 59)); grip = poly((8, 64), (17, 64), (23.5, 83), (14.5, 83)); w = [arc(-20, 48, r, -a, a, 8) for r, a in ((85, 21.5), (97.8, 21.5), (110, 21.5))]; w[2] = w[2] - bar(-20, 48, 100, 36, 7) - bar(-20, 48, 100, 60, 7)
    l, r = split(horn, 0, 48, 0); return join(l, rect(6, 37, 16.5, 59), grip), join(r, *w)
def triumph():
    """The horses and the wheel of a chariot. The victor wears the laurel, they pull him."""
    horse = poly((61, 6), (66, 13), (74, 16), (90, 33), (86, 40), (80, 41), (70, 34), (69, 44), (75, 54), (72, 64), (66, 68), (66, 90), (57, 90), (56, 70), (30, 62), (30, 40), (44, 36), (50, 22), (58, 14)); far = move(horse, 11, -2) & rect(0, 6, 90, 90); leg = poly((72, 58), (88, 52), (90, 57), (84, 72), (77, 72), (80, 62), (70, 66))
    hub = disc(27, 69, 21); wheel = ring(27, 69, 21, 6) | disc(27, 69, 5.5); car = Polygon(curve([(6, 30), (16, 34), (26, 30), (36, 22)]) + [(36, 60), (6, 60)]).buffer(0)
    for a in (30, 90, 150): wheel = wheel | bar(*polar(27, 69, 18, a), *polar(27, 69, 18, a + 180), 5)
    return fit((join(wheel, cut(join(horse, leg), hub)), cut(car, hub, horse)))
def uprising():
    """A slingBlade held up among raised fists."""
    def fist(x, y, w): return (join(rect(x - w, y, x + w, y + 21), poly((x - w, y + 20), (x + w, y + 20), (x + 6, y + 27), (x + 6, 90), (x - 7, 90), (x - 7, y + 27))) - rect(x - w - 1, y + 5, x + w - 6, y + 9) - rect(x - w - 1, y + 14, x + w - 6, y + 18)) & rect(0, 0, 96, 90)
    a = place(slingblade(1.17, 21, 18), 56, 84, 90)[0]; hand = join(cut(a, fist(56, 65, 11), gap=4) - rect(40, 62, 70, 96), fist(56, 65, 11)); return fit((hand, cut(join(fist(21, 60, 11), fist(80.7, 30, 9.3)), hand)))
def strike():
    """A miner of the Reds with folded arms."""
    hat = join(sector(48, 25, 19, 0, 180), rect(23, 25, 73, 31)) - disc(48, 16.5, 6); face = sector(48, 36, 13, 180, 360); body = join(rect(26, 48, 70, 90), sector(26, 68, 20, 90, 180), sector(70, 68, 20, 0, 90), rect(6, 68, 90, 88)) & rect(0, 0, 96, 88); body = body - disc(48, 38, 16)
    a1 = join(poly((6, 48), (24, 48), (21, 72), (6, 90)), bar(6, 81.5, 74, 66, 14)) & body & rect(6, 0, 90, 88); a2 = join(*[g for g in parts(cut(flip(a1), a1)) if g.area > 60]); return join(hat, face, a1, a2), join(*[g for g in parts(cut(body, a1, flip(a1))) if g.area > 60])
def raid():
    """The demonHelm of the Sons, a face that screams."""
    skull = poly((20, 36), (48, 22), (76, 36), (78, 55), (69, 82), (60, 90), (36, 90), (27, 82), (18, 55)); horn = poly((19, 31), (11, 18), (14, 6), (23, 17), (36, 22.5)); eye = poly((23, 42), (43.5, 53), (43.5, 59), (34, 59), (25, 52))
    mouth = poly((34, 65), (62, 65), (65, 73), (59, 85), (37, 85), (31, 73)) - poly((36, 64), (46, 64), (41, 75)) - poly((50, 64), (60, 64), (55, 75)); return fit((sides(join(skull, horn, flip(horn)) - eye - flip(eye) - mouth)))
def fallen():
    """The sign of a House breaks."""
    land = tri(45, 7, 74, True); a = poly((-9, 0), (55, 0), (44, 20), (54, 32), (27, 46), (-9, 46)); c = poly((-9, 46), (27, 46), (54, 32), (62, 48), (99, 60), (99, 99), (-9, 99)); one = land & a; three = move(turn(land & c, 14, 48, 70), 3, 8)
    return tuple(grow(move(s, .5, 0), .93) for s in (join(one, cut(three, one)), cut(move(turn(land - a - c, -10, 70, 20), 3, 8), one, three)))
def obsidian():
    """The helmet of an Obsidian. Its horns are their Sigil."""
    moon = (disc(48, 1, 49) - disc(48, -17, 51)) & rect(0, 8, 96, 96); dome = cut(disc(48, 34, 22), moon) & rect(0, 0, 96, 40); face = cut(poly((20, 42), (76, 42), (76, 68), (64, 91), (58.5, 91), (58.5, 73), (37.5, 73), (37.5, 91), (32, 91), (20, 68)), moon); eye = poly((26, 57), (42.5, 57), (42.5, 67), (32, 67), (26, 62)); nose = poly((42.5, 54), (53.5, 54), (53.5, 80), (48, 89), (42.5, 80))
    a, b = sides(join(moon, dome, face - eye - flip(eye), nose)); f = lambda s: af.scale(s, .915, 1, origin=(48, 48)) & rect(6, 0, 90, 90); return f(a), f(b)
def truth():
    """The mask of a god is broken."""
    rays = join(*[poly(polar(48, 46, 28, a - 14), polar(48, 46, 28, a + 14), polar(48, 46, 41, a)) for a in range(0, 181, 30)]); face = join(sector(48, 46, 23, 0, 180), poly((25, 46), (71, 46), (67, 70), (56, 84), (40, 84), (29, 70))); eye = poly((30, 43), (44, 47), (44, 52), (34, 52)); mouth = rect(41, 65, 55, 70)
    mask = join(rays, face - eye - flip(eye) - mouth); z = poly((60, 0), (52, 20), (60, 34), (47, 48), (56, 62), (46, 96), (120, 96), (120, 0)); one = move(mask - z, -1.2, 1); return fit((one, cut(move(turn(mask & z, 12, 60, 60), 4, 4), one, gap=4.5)))
def blade():
    """A razor, half blade and half lash."""
    hilt = place((join(rect(-16, 0, 16, 7.5), rect(-6, 7, 6, 24)), NONE), 27, 69, 45)[0]; stiff = split(bar(30.5, 65.5, 51, 45, 18), 30.5, 65.5, 45); lash = ribbon(curve([(50.9, 45.1), (59, 37), (47, 32), (47, 21), (47, 9), (63, 6), (70, 17), (75, 26), (70, 38), (89, 35)]), lambda t: 18 * (1 - t) ** .75 + .5); return fit((join(hilt, stiff[0], lash), stiff[1]))
def stance_high():
    """A razor held high, about to fall."""
    r = place(razor(84, 20, 18, 34), 90, 23, 0); a = arc(12, 23, 75, -47, -20, 15); x, y = polar(12, 23, 67.5, -46); return r[0], join(r[1], a, place((poly((-18, 0), (18, 0), (0, -28)), NONE), x, y, -141)[0])
def stance_low():
    """A razor held low, about to rise."""
    return tuple(af.scale(s, 1, -1, origin=(48, 48)) for s in stance_high())
def stance_bind():
    """A lash has wound itself around a stiff blade."""
    T = lambda s: place((s, NONE), 88, 8, 45)[0]; r = place(razor(111, 18, 19, 31), 88, 8, 45); b = [bar(16, y + 5, -16, y - 5, 9) for y in (68, 39)]; lash = ribbon(curve([(15.8, 73), (28, 77), (38, 70), (48, 59)]), lambda t: 9); tail = ribbon(curve([(-15.8, 34), (-28, 30), (-36, 36), (-48, 48)]), lambda t: 9 * (1 - t) ** .6)
    band = T(join(*b, lash, tail)); return fit((join(cut(r[0], band), band), cut(r[1], band)))
def yielded():
    """An open hand, and a razor on the ground."""
    r = place(razor(84, 13, 18, 24), 90, 78, 0); hand = join(poly((34, 6), (66, 6), (70, 11), (70, 46), (61, 61), (41, 61), (30, 47), (30, 11)), poly((36, 54.6), (12, 35), (18, 26), (31, 37), (40, 40))) - rect(40.2, 0, 45.2, 28) - rect(54.8, 0, 59.8, 28); return join(r[0], hand), r[1]
def spared():
    """Somebody kneels beside the razor that did not kill him. It stands in the ground."""
    man = join(disc(30, 24, 12), poly((14, 48), (19, 41), (39, 41), (41, 57), (62, 57), (62, 84), (67, 84), (67, 90), (51, 90), (51, 69), (36, 69), (27, 90), (3, 90), (3, 82), (13, 82), (12, 61))); r = place(razor(98, 14, 18, 27), 79.5, 106, 270); r = tuple(s & rect(0, 0, 96, 79) for s in r)
    return fit((join(man, r[0], rect(72, 84, 92, 90)), r[1]))
def death():
    """A razor in the ground, and somebody who lies under a cloth."""
    r = place(razor(104, 15, 18, 36), 48, 110, 270); body = join(disc(17, 67, 11), poly((32, 62), (42, 56), (56, 62), (76, 68), (81, 56), (90, 60), (90, 79), (32, 79))); r = tuple(cut(s, body) for s in r); r = tuple(s & rect(0, 0, 96, 70) for s in r); return join(r[0], rect(6, 84, 90, 90)), join(r[1], body)


ICONS = [march, recruit, war, truce, parley, ship, prize, shelling, boarding, voices, triumph, uprising, strike, raid, fallen, obsidian, truth, blade, stance_high, stance_low, stance_bind, yielded, spared, death]
