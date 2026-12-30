"""Set 3: war, fleets, the Rising, the razor."""
from motifs import *


def march():
    """A gravBoot that lifts off on two flames."""
    shaft = poly((28, 6), (64, 6), (68, 14), (59, 30), (34, 30), (24, 14)); foot = poly((33, 35), (58, 35), (68, 42), (84, 46), (90, 55), (90, 59), (25, 59), (25, 43)); l, r = split(shaft, 50, 6, 90)
    fire = lambda x: poly((x, 64), (x + 26, 64), (x - 5, 90)) - poly((x + 9, 64), (x + 17, 64), (x + 5, 77)); return join(l, foot), join(r, fire(25), fire(62))
def recruit():
    """The breastplate of recoilArmor, with the chevrons of a legion on it."""
    plate = poly((32, 8), (64, 8), (72, 20), (72, 44), (60, 65), (36, 65), (24, 44), (24, 20)) - disc(48, 5, 11.5) - line([(20, 58), (48, 41.8), (76, 58)], 5.5) - line([(20, 44), (48, 27.8), (76, 44)], 5.5)
    pad = poly((19, 10), (19, 40), (13, 40), (6, 28), (6, 17)); skirt = poly((36, 70), (45.5, 70), (45.5, 90), (32, 90), (28.5, 84)); return sides(join(plate, pad, flip(pad), skirt, flip(skirt)))
def war():
    """Two stiff razors, crossed under the sign of a House."""
    a, b = place(razor(114, 15.5, 19, 28), 7, 90, 226), place(razor(114, 15.5, 19, 28), 89, 90, 314); top = join(*a); return join(a[0], cut(b[0], top), tri(48, 8, 25, True)), join(a[1], cut(b[1], top))
def truce():
    """A razor whose blade has become a branch of laurel."""
    hilt = join(rect(30, 69, 66, 76), rect(42.5, 69, 53.5, 90)); leaves = [laurel(48, 33, 27, 17, 90)]
    for y, n, a in ((62, 33, 27), (44, 30, 27)): leaves += [laurel(50, y, n, 17, a), laurel(46, y, n, 17, 180 - a)]
    a, b = both(*leaves); stem = rect(45, 30, 51, 64); return join(cut(a, hilt), stem, hilt), cut(b, hilt)
def parley():
    """A House and a hooded rebel at one table."""
    a = person(26, 6, .95) & rect(6, 0, 46, 57); b = join(poly((71, 4), (83, 20), (83, 35), (59, 35), (59, 20)), poly((59, 33), (83, 33), (90, 42), (90, 57), (51, 57), (51, 42))) - poly((71, 16), (77, 23), (77, 30), (71, 36), (65, 30), (65, 23)); table = join(rect(6, 62, 90, 70), poly((26, 75), (70, 75), (61, 90), (35, 90)))
    return join(a, table), b
def ship():
    """A torchShip under way."""
    top = poly((25, 43), (90, 58), (25, 58)); low = poly((25, 58), (90, 58), (33, 79), (25, 79)); tower = join(poly((29, 38), (29, 30), (47, 30), (56, 44.3)), rect(33, 20, 41, 31), rect(27, 14, 53, 21)); fire = [poly((20, y), (20, y + 10), (6, y + 5)) for y in (41, 55, 69)]
    return join(top - rect(32, 49.5, 52, 54), tower), join(low, *fire)
def prize():
    """A captured ship in the laurel of the victor."""
    s = join(poly((48, 6), (64, 56), (64, 62), (32, 62), (32, 56)), rect(37, 67, 45.5, 76), rect(50.5, 67, 59, 76)); s = s - line([(20, 60), (48, 43.8), (76, 60)], 4.5); leaves = [laurel(x, y, 27, 14.5, a) for x, y, a in ((37, 84, 168), (18, 72, 118), (12, 48, 82))]; lit, shade = both(*leaves); l, r = sides(s)
    a, b = mirror((lit, shade)); return join(l, a), join(r, b)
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
    horn = poly((26, 40), (52, 22), (52, 74), (26, 56)); box_ = rect(8, 40, 21, 56); grip = poly((12, 61), (21, 61), (26, 78), (17, 78)); w = [arc(20, 48, r, -33, 33, 8) for r in (46, 58, 70)]; w[2] = w[2] - bar(20, 48, 90, 36, 7) - bar(20, 48, 90, 60, 7)
    l, r = split(horn, 0, 48, 0); return join(l, box_, grip), join(r, *w)
def triumph():
    """The victor in the chariot of a Triumph."""
    wheel = ring(34, 66, 24, 6.5) | disc(34, 66, 6.5); hub = disc(34, 66, 24)
    for a in (30, 90, 150): wheel = wheel | bar(*polar(34, 66, 21, a), *polar(34, 66, 21, a + 180), 5)
    car = Polygon(curve([(22, 38), (34, 42), (52, 40), (58, 24), (62, 16), (78, 14), (84, 22), (79, 30), (79, 46), (70, 61)]) + [(22, 61)]).buffer(0); pole = poly((66, 66), (90, 66), (90, 72.5), (62, 72.5)); man = person(37, 6, .8)
    return join(wheel, cut(join(car, pole), hub)), cut(man, car, hub)
def uprising():
    """A slingBlade held up in front of a crowd with raised fists."""
    fist = poly((-11, 0), (11, 0), (11, 15), (6, 20), (6, 60), (-8, 60), (-8, 20), (-11, 15)); a = place(slingblade(1.1, 22, 19), 62, 82, 90)[0]; hand = join(cut(a, move(fist, 62, 63), gap=3), move(fist, 62, 63)) & rect(0, 0, 96, 90)
    return hand, cut(join(move(fist, 32, 65), move(fist, 14, 74), move(fist, 86, 70)) & rect(6, 0, 90, 90), hand)
def strike():
    """A miner of the Reds with crossed arms."""
    hat = join(sector(48, 25, 19, 0, 180), rect(23, 25, 73, 31)) - disc(48, 17, 6.5); face = sector(48, 36, 13, 180, 360); a1 = line([(17, 53), (13.5, 80), (72, 65)], 13); a2 = flip(a1); arms = join(a1, cut(a2, a1)); chest = poly((26, 54), (70, 54), (76, 90), (20, 90))
    return join(hat, face, arms), cut(chest, a1, a2, face)
def raid():
    """The demonHelm of the Sons, a face that screams."""
    skull = poly((22, 32), (48, 22), (74, 32), (76, 52), (67, 82), (58, 90), (38, 90), (29, 82), (20, 52)); horn = ribbon(curve([(29, 31), (16, 34), (6, 26), (8, 6)]), lambda t: 15 * (1 - t) ** .8); eye = poly((25, 39), (44, 50), (44, 56), (35, 56), (27, 49))
    mouth = poly((35, 63), (61, 63), (63, 72), (57, 84), (39, 84), (33, 72)) - poly((37, 62), (46.5, 62), (42, 72)) - poly((49.5, 62), (59, 62), (54, 72)); return sides(join(skull, horn, flip(horn)) - eye - flip(eye) - mouth)
def fallen():
    """The sign of a House breaks."""
    land = tri(45, 7, 74, True); a = poly((-9, 0), (55, 0), (44, 20), (54, 32), (27, 46), (-9, 46)); c = poly((-9, 46), (27, 46), (54, 32), (62, 48), (99, 60), (99, 99), (-9, 99)); one = land & a; three = move(turn(land & c, 14, 48, 70), 3, 8)
    return join(one, cut(three, one)), cut(move(turn(land - a - c, -10, 70, 20), 3, 8), one, three)
def obsidian():
    """The helmet of an Obsidian. Its horns are their Sigil."""
    moon = (disc(48, 1, 49) - disc(48, -17, 51)) & rect(0, 8, 96, 96); dome = cut(disc(48, 34, 22), moon) & rect(0, 0, 96, 40); face = cut(poly((24, 44), (72, 44), (72, 68), (61, 90), (55.5, 90), (55.5, 74), (40.5, 74), (40.5, 90), (35, 90), (24, 68)), moon); eye = poly((28, 58), (43, 58), (43, 68), (33, 68), (28, 63)); nose = poly((44, 54), (52, 54), (54, 80), (48, 88), (42, 80))
    return sides(join(moon, dome, face - eye - flip(eye), nose))
def truth():
    """The mask of a god is broken."""
    rays = join(*[poly(polar(48, 46, 28, a - 14), polar(48, 46, 28, a + 14), polar(48, 46, 41, a)) for a in range(0, 181, 30)]); face = join(sector(48, 46, 23, 0, 180), poly((25, 46), (71, 46), (67, 70), (56, 84), (40, 84), (29, 70))); eye = poly((30, 43), (45, 47), (45, 52), (34, 52)); mouth = rect(41, 65, 55, 70)
    mask = join(rays, face - eye - flip(eye) - mouth); z = poly((60, 0), (52, 20), (60, 34), (47, 48), (56, 62), (46, 96), (120, 96), (120, 0)); return move(mask - z, -2, 3), move(turn(mask & z, 12, 60, 60), 5, 6)
def blade():
    """A razor, half blade and half lash."""
    hilt = place((join(rect(-14, 0, 14, 7), rect(-5.5, 7, 5.5, 23)), NONE), 25, 71, 45)[0]; stiff = split(bar(28.5, 67.5, 50, 46, 14), 28.5, 67.5, 45); lash = ribbon(curve([(49.9, 46.1), (60, 36), (46, 30), (46, 20), (46, 8), (62, 4), (68, 16), (74, 28), (66, 40), (90, 38)]), lambda t: 14 * (1 - t) ** .75 + .3); return join(hilt, stiff[0], lash), stiff[1]
def stance_high():
    """A razor held high, about to fall."""
    r = place(razor(84, 17, 18, 30), 90, 21, 0); a = arc(14, 21, 72, -50, -17, 12); x, y = polar(14, 21, 66, -49); return r[0], join(r[1], a, place((poly((-15, 0), (15, 0), (0, -24)), NONE), x, y, -143)[0])
def stance_low():
    """A razor held low, about to rise."""
    return tuple(af.scale(s, 1, -1, origin=(48, 48)) for s in stance_high())
def stance_bind():
    """A blade held level, and a lash that winds around it."""
    r = place(razor(84, 17, 18, 30), 90, 48, 0); lash = join(ribbon(curve([(90, 85), (84, 72), (78, 66), (72, 62), (64, 56), (62, 40), (56, 33)]), lambda t: 11), ribbon(curve([(54, 63), (46, 56), (44, 40), (37, 33), (28, 24), (30, 10), (44, 9), (52, 9), (58, 12), (62, 18)]), lambda t: 11 * min(1, 1.9 * (1 - t) + .02)))
    return cut(r[0], lash), join(cut(r[1], lash), lash)
def yielded():
    """An open hand, and a razor on the ground."""
    r = place(razor(84, 12, 18, 22), 90, 79, 0); hand = join(poly((34, 6), (62, 6), (66, 12), (66, 48), (58, 62), (40, 62), (30, 48), (30, 12)), poly((33, 52), (14, 34), (20, 26), (33, 36))) - rect(41, 0, 44, 28) - rect(52, 0, 55, 28); return join(r[0], hand), r[1]
def spared():
    """A razor on the shoulder of somebody who kneels."""
    man = join(disc(34, 25, 12), poly((20, 42), (44, 42), (46, 57), (72, 57), (72, 84), (80, 84), (80, 90), (60, 90), (60, 69), (41, 69), (32, 90), (6, 90), (6, 82), (18, 82), (17, 60))); r = place(razor(61, 12, 15, 24), 38, 38, 210); return join(cut(man, join(*r)), r[0]), r[1]
def death():
    """A razor in the ground, and somebody who lies under a cloth."""
    r = place(razor(104, 15, 18, 36), 48, 110, 270); body = join(disc(17, 67, 11), poly((32, 62), (42, 56), (56, 62), (76, 68), (81, 56), (90, 60), (90, 79), (32, 79))); r = tuple(cut(s, body) for s in r); r = tuple(s & rect(0, 0, 96, 70) for s in r); return join(r[0], rect(6, 84, 90, 90)), join(r[1], body)


ICONS = [march, recruit, war, truce, parley, ship, prize, shelling, boarding, voices, triumph, uprising, strike, raid, fallen, obsidian, truth, blade, stance_high, stance_low, stance_bind, yielded, spared, death]
