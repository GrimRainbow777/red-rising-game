"""Set 3: war, fleets, the Rising, the razor."""
from motifs import *


def march():
    """A winged gravBoot lifts off on two flames."""
    boot = poly((31, 6), (64, 6), (58, 30), (63, 39), (82, 46), (90, 55), (90, 62), (29, 62), (29, 50), (34, 30)) - bar(16, 17, 80, 17, 4.5) - bar(60, 49, 76, 30, 4.5); front = poly((49, 0), (80, 0), (64, 32), (49, 32)); wing = join(*[poly((x, y), (30, y), (30, y + 6.5), (x + 6.5 / math.sqrt(3), y + 6.5)) for x, y in ((6, 22), (12, 33.5), (18, 45))])
    return join(boot - front, cut(wing, boot)), join(boot & front, poly((29, 67), (53, 67), (22, 90)), poly((64, 67), (88, 67), (57, 90)))
def recruit():
    """The breastplate of recoilArmor, with the chevron of a legion on it."""
    plate = poly((33, 6), (63, 6), (71, 14), (71, 46), (62, 66), (62, 72), (34, 72), (34, 66), (25, 46), (25, 14)) - disc(48, 2, 13) - line([(10, 63.9), (48, 42), (86, 63.9)], 6.5)
    pad = poly((20, 10), (20, 44), (12, 48), (6, 36), (6, 20)); belt = poly((34, 77), (62, 77), (66, 90), (30, 90)); return sides(join(plate, pad, flip(pad), belt))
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
    return fit(place(tuple(af.scale(s, 1.36, 1.1, origin=(0, 0)) for s in warship(18)), 90, 6, 45))
def prize():
    """A captured ship in the laurel of the victor. The ship is lit and the laurel lies in the shade, or both blur."""
    s = move(af.scale(join(*warship(0)), .92, 1.0, origin=(0, 0)), 48, 6); return tuple(af.scale(p, .91, .99, origin=(48, 6)) & rect(6, 6, 90, 90) for p in (s, mirror((cut(join(*[leaf(x, y, n, 19, a) for x, y, n, a in ((44, 86, 32, 170), (18.5, 78, 31, 118), (12, 51, 31, 82))]), s, gap=4.5), NONE))[0]))
def shelling():
    """The turret of a railgun fires."""
    base = rect(6, 84, 90, 90); dome = split(sector(33, 79, 27, 0, 180), 40, 0, 90); guns = []
    for a in (-15.5, 0): x, y = 33 + a * .5, 61.5 + a * .866; guns.append(join(bar(x, y, x + 34, y - 19.6, 10), bar(x + 27, y - 15.6, x + 34, y - 19.6, 12.5)))
    u, v = polar(0, 0, 1, 30), polar(0, 0, 1, 120); fire = poly(*[(67.5 + a * u[0] + b * v[0], 31.5 + a * u[1] + b * v[1]) for a, b in ((0, -10), (7, -22), (10, -9), (25, 0), (10, 9), (7, 22), (0, 10))]); return join(base, cut(join(*guns), join(*dome)), dome[0]), join(fire, dome[1])
def boarding():
    """A leechCraft has rammed itself through a hull, and the pieces fly."""
    pod = poly((35, 6), (61, 6), (65, 14), (65, 52), (48, 90), (31, 52), (31, 14)) - rect(0, 22, 96, 27.5); bit = join(poly((6, 26), (22, 34), (12, 44)), poly((14, 8), (24, 14), (15, 21))); wall = rect(6, 53, 90, 73); hole = poly((22, 46), (74, 46), (68, 59), (73, 66), (60, 80), (36, 80), (23, 66), (28, 59))
    l, r = sides(pod); hull = wall - hole; return join(l, hull & rect(0, 0, 48, 96)), join(r, bit, flip(bit), hull & rect(48, 0, 96, 96))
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
    """In a crowd somebody holds up a slingBlade."""
    arm = join(rect(43, 50, 65, 72), poly((46, 71), (62, 71), (66, 92), (42, 92))) - rect(42, 56, 58, 60) - rect(42, 64, 58, 68); a = cut(place(slingblade(1.12, 22, 21), 54, 74, 90)[0], arm, gap=4) & rect(-9, -9, 96, 57)
    man = lambda x, y: join(disc(x, y, 10.5), disc(x, y + 30, 16) & rect(0, 0, 96, y + 30), rect(x - 16, y + 29, x + 16, 92)) & rect(0, 0, 99, 92); hand = join(a, arm); return fit((hand, cut(join(man(22, 62), man(86, 54)), hand)))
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
    hilt = place((join(rect(-18, 0, 18, 8.5), rect(-7, 8, 7, 26)), NONE), 27, 69, 45)[0]; stiff = split(bar(30.5, 65.5, 51, 45, 21), 30.5, 65.5, 45); lash = ribbon(curve([(50.9, 45.1), (59, 37), (46, 32), (46, 20), (46, 7), (63, 4), (71, 16), (77, 26), (72, 38), (92, 35)]), lambda t: 21 * (1 - t) ** .7 + .5); return fit((join(hilt, stiff[0], lash), stiff[1]))
def stance_high():
    """A razor held high, about to fall."""
    r = place(razor(84, 25, 19, 40), 90, 26, 0); a = arc(8, 26, 77, -43, -20, 18); x, y = polar(8, 26, 68, -42); return r[0], join(r[1], a, place((poly((-19, 0), (19, 0), (0, -26)), NONE), x, y, -138)[0]) & rect(0, 0, 90, 90)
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
    """The grave of a Gold: his razor in the ground, and his helmet on it."""
    helm = join(disc(48, 21, 15) & rect(0, 0, 96, 21), poly((32.5, 21), (63.5, 21), (63.5, 27), (57, 38), (39, 38), (32.5, 27))) - poly((37, 21), (59, 21), (59, 25.5), (50.5, 27.5), (50.5, 40), (45.5, 40), (45.5, 27.5), (37, 25.5)); g = rect(25, 43, 71, 50); mound = join(rect(6, 83, 90, 90), poly((24, 83.1), (34, 76), (62, 76), (72, 83.1)))
    a, b = sides(helm); c, d = sides(rect(40.5, 50, 55.5, 71)); return join(a, g, c, mound), join(b, d)


ICONS = [march, recruit, war, truce, parley, ship, prize, shelling, boarding, voices, triumph, uprising, strike, raid, fallen, obsidian, truth, blade, stance_high, stance_low, stance_bind, yielded, spared, death]
