"""The HC, trade, and what happens in the mines."""
from motifs import *


def hc_society():
    ringed = ring(48, 48, 42, 7); p = tri(48, 63.5, 46.5); bars = join(*[turn(rect(-9, 68.5, 105, 76.5), a) for a in (0, 120, 240)]) & disc(48, 48, 35.5)
    core = tri(48, 68.5, 61.5); bars = bars - core; return join(ringed, p), bars
def hc_legions():
    """The standard of a legion: the pyramid between the wings of the Society, over a cloth with a fringe."""
    top = tri(48, 37, 31); wing = []
    for y, x in ((9, 6), (20, 12), (31, 18)): wing.append(poly((x, y), (40, y), (40, y + 6.5), (x + 6.5 / math.sqrt(3), y + 6.5)))
    wing = cut(join(*wing), top); cloth = rect(24, 43, 72, 74); fringe = join(*[rect(x, 79, x + 7, 90) for x in (24, 37.67, 51.33, 65)]); l, r = sides(join(cloth, fringe)); return join(top, wing, flip(wing), l), r
def hc_circuit():
    """A duel seen from above: a razor that is stiff, and one that is a lash and closes the ring around it."""
    lit, shade = place(razor(84, 14, 20, 32), 48, 6, 90); b = lit | shade; pts = [polar(48, 48, 34, a) for a in range(24, -253, -3)]; whip = ribbon(pts, lambda t: max(.4, 12 * (1 - t) ** .55))
    h = place((join(rect(-13, 0, 13, 6), rect(-4.5, 6, 4.5, 20)), NONE), *polar(48, 48, 34, 28), 298)[0]; return join(lit, cut(whip, b), cut(h, b)), shade
def hc_net():
    n = [(15, 81), (48, 81), (81, 81), (31.5, 52.4), (64.5, 52.4)]; e = [(0, 1), (1, 2), (0, 3), (1, 3), (1, 4), (2, 4), (3, 4)]
    nodes = join(*[disc(x, y, 9) for x, y in n]); lines = join(*[bar(*n[a], *n[b], 7) for a, b in e]); top = disc(58, 17, 11); stub = bar(31.5, 52.4, 42, 34, 7); return join(nodes, top), join(lines, stub)
def live():
    waves = [join(arc(48, 48, r, -58, 58, w), arc(48, 48, r, 122, 238, w)) for r, w in ((29.5, 7.5), (42, 8.5))]; return join(turn(tri(48, 57.3, 28.5), 270), waves[0]), waves[1]
def archive():
    """Pictures of earlier turns, one behind the other, and the way back."""
    front = rect(6, 38, 90, 90) - rect(14, 46, 82, 82); return join(front, turn(tri(48, 74, 29), 90, 48, 64)), join(rect(16, 22, 80, 33), rect(26, 6, 70, 17))
def screens():
    l = poly((8, 10), (44, 6), (44, 58), (8, 54)) - tri(26, 43, 23); heads = []
    for x in (20, 48, 76): heads.append(join(disc(x, 71, 8.5), poly((x - 12, 90), (x - 8, 81), (x + 8, 81), (x + 12, 90))))
    return join(l, *heads), flip(l)
def screens_buy():
    lit, shade = holocan(6, 6, 76, 76, 8); c = disc(66, 66, 24); return cut(lit, c) | coin(66, 66, 24), cut(shade, c)
def screens_bend():
    lit, shade = holocan(6, 6, 80, 86, 8); pen = place((poly((0, 0), (9, 18), (9, 24), (-9, 24), (-9, 18)) - rect(-2.2, 10, 2.2, 30), rect(-9, 29, 9, 62)), 50, 77, 240); b = pen[0] | pen[1]
    bent = cut(poly((18, 64), (43, 69), (43, 38), (39, 30)), b); return cut(lit, b) | b | bent, cut(shade, b)
def screens_black():
    lit, shade = holocan(10, 6, 86, 90, 8); s = bar(0, 82, 96, 14, 9) & rect(6, 0, 90, 96); return cut(lit, s) | s, cut(shade, s)
def signal():
    legs = join(line([(24, 90), (48, 42), (72, 90)], 9), rect(32, 69, 64, 76)); ball = disc(48, 28, 9.5); a = line([(61, 12), (72, 28), (61, 44)], 7); b = line([(74, 7), (87, 28), (74, 49)], 8)
    return join(cut(legs, ball), ball, a, flip(a)), join(b, flip(b)) & rect(6, 6, 90, 96)
def letter():
    """A folded letter. Its flap is the sign of a House, and a seal holds it down."""
    seal = disc(48, 57, 14.5); flap = poly((6, 19), (90, 19), (48, 61)); low = cut(rect(6, 19, 90, 78), flap, seal); l, r = split(low, 48, 0, 90); return join(cut(flap, seal), seal - tri(48, 51.5, 14, True), l), r
def swap(): return join(arc(55, 36, 30, 0, 90, 9), poly((67.5, 34), (92, 34), (79.5, 47))) & rect(0, 0, 90, 96)
def sell():
    c = disc(58, 65, 25); return coin(58, 65, 25) | swap(), cut(triad(29.5, 17, 11, 4), c)
def buy():
    t = triad(56, 49.2, 13.5); return t | swap(), cut(coin(27, 29, 21), t)
def quota():
    cap = poly((34, 20), (42, 6), (78, 6), (86, 20)); cap = join(cap, flip(cap.intersection(NONE), 60)); low = poly((34, 76), (86, 76), (78, 90), (42, 90)); return join(cap, low, rect(34, 47, 86, 71), turn(tri(48, 48, 24), 90, 48, 48).intersection(NONE), poly((8, 32), (28, 44.5), (8, 57))), rect(34, 25, 86, 42)
def cruelty():
    """A back with the marks of the lash."""
    body = join(disc(27, 60, 21), disc(69, 60, 21), rect(27, 39, 69, 60), rect(6, 60, 90, 90)); head = disc(48, 25, 19); body = cut(body, head)
    for i in (-1, 0, 1): body = body - turn(leaf(17, 67, 62, 8, 0), -30, 48, 67).buffer(0) if i == 0 else body - move(turn(leaf(17, 67, 62, 8, 0), -30, 48, 67), i * 4, i * 15)
    return sides(join(head, body))
def plague():
    """A germ that carries the mark of the Society."""
    body = disc(48, 48, 25) - tri(48, 57, 27); spikes = join(*[turn(join(rect(70, 44, 86, 52), rect(83, 37, 90, 59)), a) for a in range(0, 360, 60)]); return sides(join(body, spikes))
def vipers():
    """A pitviper that rears up, with its fangs out."""
    top = join(poly((66, 11), (46, 6), (26, 7), (9, 19), (6, 29), (48, 29), (66, 28)), poly((9, 27), (18, 27), (11, 44)), poly((22, 27), (31, 27), (25, 41))); jaw = poly((66, 27), (48, 29), (31, 47), (39, 51), (62, 36)); eye = poly((26, 17), (37, 13), (37, 20))
    way = [(64, 20)] + [polar(64, 41, 21, a) for a in range(90, -91, -3)] + [(36, 62)]; tail = [(36, 62)] + [polar(36, 72.5, 10.5, a) for a in range(90, 271, 5)] + [(50, 83), (90, 83)]; edge = half(36, 62, 60)
    return join(top - eye, jaw, ribbon(way, lambda t: 15) - edge), cut(ribbon(tail, lambda t: 14 if t < .5 else 14 - 12 * (t - .5) / .5) , NONE) - fat(half(36, 62, 60, right=True) & rect(0, 50, 96, 74), 0)
def gas():
    """A tap in the pipe, and what comes out of it."""
    pipe = join(rect(6, 43, 30, 69), rect(35, 36, 44, 76), rect(15, 29, 21, 45), rect(6, 20, 30, 28)); a = [(49, 46.5), (71, 46.5)] + [polar(71, 32, 14.5, t) for t in range(-85, 186, 5)]; b = [(49, 65), (74, 65)] + [polar(74, 76, 11, t) for t in range(85, -161, -5)]
    return join(pipe, line(a, 9)), line(b, 9)
def triad(x, y, r, g=GAP):
    d = 2 * r + g; t = [disc(x, y, r), disc(x - d / 2, y + d * H, r), disc(x + d / 2, y + d * H, r)]; return join(*t)
def signal2():
    moon = disc(41, 52, 35) - disc(54, 39, 34); moon = moon & half(0, 0, 45, right=False) | moon; grip = bar(28, 60, 12, 90, 11) & rect(0, 0, 96, 90); feed = disc(50, 43, 8); out = []
    for r, w in ((0, 7), (15, 8)): out.append(turn(move(line([(-14, 12), (0, 0), (14, 12)], w), 48, 14 - r), 45, 48, 48))
    return join(moon, cut(grip, moon, gap=0), feed, out[0]), out[1]
def quota2():
    cone = poly((36, 6), (90, 6), (63, 90)); lit, shade = sides(cone, 63)
    for y in (24, 43, 62): lit, shade = slit(lit, 30, y + 9, 96, y - 9), slit(shade, 30, y + 9, 96, y - 9)
    ticks = join(rect(6, 6, 28, 13), rect(6, 26, 20, 33), rect(6, 46, 28, 53)); return join(ticks, lit), shade
def cruelty2():
    grip = bar(8, 88, 34, 43, 13) & rect(6, 0, 96, 90); way = [(34, 43)] + [polar(58, 40, 26, a) for a in range(160, -200, -4)]; lash = ribbon(curve([(34, 43), (46, 20), (84, 0), (84, 34), (84, 62), (46, 60), (52, 40), (58, 24), (74, 40), (66, 56), (60, 70), (70, 84), (90, 84)]), lambda t: max(1, 10 - 9 * t)); return join(grip, lash), NONE


ICONS = [cruelty2, quota2, signal2, hc_society, hc_legions, hc_circuit, hc_net, live, archive, screens, screens_buy, screens_bend, screens_black, signal, letter, sell, buy, quota, cruelty, plague, vipers, gas]
