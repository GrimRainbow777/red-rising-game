"""The HC, trade, and what happens in the mines."""
from motifs import *


def hc_society():
    """The sign of the Society: the pyramid, a bar along each of its three faces, and a circle around all of it."""
    core = tri(48, 68.5, 61.5); bars = join(*[turn(rect(-9, 68.5, 105, 76.5), a) for a in (0, 120, 240)]) & disc(48, 48, 35.5); return join(ring(48, 48, 42, 7), tri(48, 63.5, 46.5)), bars - core
def hc_legions():
    """The standard of a legion: the pyramid between the wings of the Society, a crossbar with tassels, and a disc on the pole."""
    top = tri(48, 37, 31); wing = []
    for y, x in ((9, 6), (20, 12), (31, 18)): wing.append(poly((x, y), (40, y), (40, y + 6.5), (x + 6.5 / math.sqrt(3), y + 6.5)))
    wing = cut(join(*wing), top); tassel = poly((17, 53.5), (27, 53.5), (27, 73), (22, 78), (17, 73))
    return join(top, wing, flip(wing), rect(14, 42, 82, 48.5), disc(48, 66, 12.5), rect(44, 74, 52, 90)), join(tassel, flip(tassel))
def hc_circuit():
    """A duel seen from above: a razor that is stiff, and one that is a lash and closes the ring around it."""
    lit, shade = place(razor(84, 14, 20, 32), 48, 6, 90); b = lit | shade; pts = [polar(48, 48, 34, a) for a in range(24, -253, -3)]; whip = ribbon(pts, lambda t: max(.4, 13 * (1 - t) ** .5))
    h = place((join(rect(-13, 0, 13, 6), rect(-4.5, 6, 4.5, 20)), NONE), *polar(48, 48, 34, 28), 298)[0]; return join(lit, cut(whip, b) - rect(27, 62, 69, 96), cut(h, b)), shade
def hc_net():
    """The holoNet, a net in the shape of the pyramid. Its top has been torn out."""
    low = [(15.3, 80.7), (48, 80.7), (80.7, 80.7), (31.6, 52.4), (64.4, 52.4)]; ways = [(0, 1), (1, 2), (0, 3), (1, 3), (1, 4), (2, 4), (3, 4)]; stub = bar(*low[3], 41.5, 35, THICK)
    return join(*[disc(x, y, 9.3) for x, y in low], disc(60, 17.5, 11.5)), join(stub, *[bar(*low[a], *low[b], THICK) for a, b in ways])
def live():
    """Live pictures: they go out to both sides."""
    near, far = [join(arc(48, 48, r, -58, 58, w), arc(48, 48, r, 122, 238, w)) for r, w in ((30, 7.5), (42, 8))]; return join(turn(tri(48, 57.6, 29.5), 270), near), far
def archive():
    """Pictures of earlier turns, one behind the other, and the way back."""
    front = rect(6, 38, 90, 90) - rect(14, 46, 82, 82); return join(front, turn(tri(48, 74, 29), 90, 48, 64)), join(rect(16, 22, 80, 33), rect(26, 6, 70, 17))
def screens():
    """Two screens above a street, and the people who have to look at them."""
    l = poly((8, 10), (44, 6), (44, 58), (8, 54)) - tri(26, 43, 23); crowd = [join(disc(x, 71, 8.5), poly((x - 12, 90), (x - 7.5, 82), (x + 7.5, 82), (x + 12, 90))) for x in (20, 48, 76)]; return join(l, *crowd), flip(l)
def screens_buy():
    """The holoCan, and the coin that it costs."""
    lit, shade = holocan(6, 6, 76, 76, 8); c = disc(66, 66, 24); return cut(lit, c) | coin(66, 66, 24), cut(shade, c)
def screens_bend():
    """The holoCan and a silver stylus that writes tonight's story."""
    lit, shade = holocan(6, 6, 82, 90, 8); pen = place((poly((0, 0), (10, 20), (10, 26), (-10, 26), (-10, 20)) - rect(-2.25, 11, 2.25, 40), rect(-10, 31, 10, 66)), 48, 84, 240); b = pen[0] | pen[1]
    return cut(lit, b) | b, cut(shade, b) & rect(0, 0, 77, 96)
def screens_black():
    """The holoCan, struck out."""
    lit, shade = holocan(10, 6, 86, 90, 8); s = bar(0, 82, 96, 14, 9) & rect(6, 0, 90, 96); return cut(lit, s) | s, cut(shade, s)
def signal():
    """The mast of somebody who has no right to send. Its waves are jagged."""
    legs = join(line([(24, 90), (48, 42), (72, 90)], 9) & rect(0, 0, 96, 90), rect(32, 69, 64, 76)); ball = disc(48, 28, 9.5); near, far = line([(61, 12), (72, 28), (61, 44)], 7), line([(74, 7), (86.5, 28), (74, 49)], 8)
    return join(cut(legs, ball), ball, near, flip(near)), join(far, flip(far)) & rect(6, 6, 90, 96)
def letter():
    """A folded letter. Its flap is the sign of a House, and a seal holds it down."""
    seal = disc(48, 57, 14.5); flap = poly((6, 19), (90, 19), (48, 61)); low = cut(rect(6, 19, 90, 78), flap, seal); l, r = split(low, 48, 0, 90); return join(cut(flap, seal), seal - tri(48, 51.5, 14, True), l), r
def sell():
    """Helium-3 goes, a coin comes. In both icons of trade the thing that you get lies in front."""
    c = disc(65, 65, 25); return coin(65, 65, 25) | trade(), cut(triad(29, 16.5, 10.5, 4), c)
def buy():
    """A coin goes, helium-3 comes."""
    t = triad(57, 47.5, 13.8, 5); return t | trade(), cut(coin(27, 29, 21), t)
def quota():
    """A drill beside a rule: so deep, and not a foot less."""
    rule = rect(6, 6, 30, 90)
    for i, y in enumerate(range(16, 84, 12)): rule = rule - rect(23 if i % 2 else 17, y, 40, y + 5)
    cone = poly((37, 6), (90, 6), (63.5, 90)); lit, shade = sides(cone, 63.5)
    for y in (22, 41, 60): lit, shade = slit(lit, 20, y + 14, 107, y - 14), slit(shade, 20, y + 14, 107, y - 14)
    return join(rule, lit), shade
def cruelty():
    """A back with the marks of the lash."""
    body = join(disc(27, 60, 21), disc(69, 60, 21), rect(27, 39, 69, 60), rect(6, 60, 90, 90)); head = disc(48, 25, 19); body = cut(body, head)
    for y in (57, 70, 83): body = body - turn(leaf(17, y, 62, 7.5, 0), 20, 48, y)
    return sides(join(head, body))
def plague():
    """A germ that carries the mark of the Society."""
    body = disc(48, 48, 25) - tri(48, 57, 27); spikes = join(*[turn(join(rect(70, 44, 86, 52), rect(83, 37, 90, 59)), a) for a in range(0, 360, 60)]); return sides(join(body, spikes))
def vipers():
    """A pitviper that rears up, with its fangs out."""
    top = join(poly((60, 9), (44, 6), (26, 7), (9, 18), (6, 28), (46, 28), (60, 26)), poly((9, 26), (18, 26), (11, 43)), poly((22, 26), (31, 26), (25, 40))); jaw = poly((50, 24), (54, 33), (40, 50), (32, 45), (44, 28)); eye = poly((26, 16), (37, 12), (37, 19))
    way = curve([(57, 17), (72, 17), (80, 27), (80, 38), (80, 60), (16, 52), (16, 70), (16, 88), (56, 82), (90, 84)]); back, belly = halves(way, lambda t: 17 if t < .55 else 17 - 15.5 * (t - .55) / .45, -.15); return join(top - eye, jaw, back), belly
def gas():
    """What comes out of the pipe in the wall of a shaft."""
    pipe = join(rect(6, 34, 22, 68), rect(27, 26, 37, 76)); up = [(42, 44), (69, 44)] + [polar(69, 28, 16, t) for t in range(-85, 191, 5)]; down = [(42, 59), (72, 59)] + [polar(72, 72, 13, t) for t in range(85, -171, -5)]
    return join(pipe, line(up, 10)), line(down, 10)


ICONS = [hc_society, hc_legions, hc_circuit, hc_net, live, archive, screens, screens_buy, screens_bend, screens_black, signal, letter, sell, buy, quota, cruelty, plague, vipers, gas]
