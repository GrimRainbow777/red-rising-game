"""Models the ships of the Society: python3 tools/make_ships.py [name ..]. Every ship is one unit long and points forwards. Ships.cs knows how large each one really is."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from modelkit import Model, Style, move, scale, turn

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'ships')
IVORY, STEEL, DARK, GUN = Style('d6d2c8', .10), Style('8a93a2', .16), Style('3a414e'), Style('20242c')
GOLD, HOUSE, DECK = Style('d9b05c'), Style('b8b8b8', house=True), Style('767f8e', .55)
JET, WARM, COLD, RED, LINE = Style('9fd0ff', lamp=3.2), Style('ffcb90', lamp=1.5), Style('bfe0ff', lamp=1.5), Style('ff4a38', lamp=3, blink=.3), Style('ffffff', lamp=1.5, house=True)
RUST, TANK, BAND = Style('8f5a40'), Style('d9dde0'), Style('e0a02c')


def outline(w, up, low, chine=0, z=0, ridge=.16):
    """A hull section: a flat ridge on top, a long slope down to a sharp side, and a shallower belly."""
    return [(ridge * w, up + z), (w * .62, up * .52 + z), (w, chine + z), (w * .55, -low * .62 + z), (ridge * w, -low + z), (-ridge * w, -low + z), (-w * .55, -low * .62 + z), (-w, chine + z), (-w * .62, up * .52 + z), (-ridge * w, up + z)]


def section(y, *a, **k): return [(x, y, z) for x, z in outline(*a, **k)]


def engine(m, x, y, z, r, long=.06, n=14):
    """A bell with a bright heart that points backwards."""
    with m.at(move(x, y, z) @ turn(math.pi / 2, 'X')):
        m.lathe([(r * .74, -long), (r * .80, -long * .35), (r, 0), (r, long * .55), (r * .90, long * .62), (r * .78, long * .60), (r * .70, long * .30), (.0001, long * .24)], [STEEL, DARK, GOLD, DARK, GUN, GUN, JET], n)


def turrets(m, spots, size, up=1):
    if m.far: return
    for x, y, z, lean in spots:
        with m.at(move(x, y, z) @ turn(lean, 'Y') @ scale(1, 1, up)):
            m.lathe([(size * .75, -size * .2), (size * .66, size * .30), (size * .3, size * .5), (.0001, size * .5)], DARK, 8, smooth=False)
            for s in (-1, 1): m.beam((s * size * .24, size * .2, size * .26), (s * size * .20, size * 2.1, size * .34), size * .16, STEEL)


def dreadnought(far=False):
    """The pride of a House: a double-edged blade, split down the middle of its bow, under a crest of layered armor."""
    m = Model(3, far); m.bevel = .0011
    side = [IVORY, IVORY, STEEL.but(windows=.42), STEEL, DARK, STEEL, STEEL.but(windows=.42), IVORY, IVORY, DARK]
    m.loft([section(-.44, .040, .040, .036), section(-.40, .062, .052, .046), section(-.22, .070, .056, .050), section(.02, .058, .046, .044), section(.14, .044, .036, .036)], side)
    # The two blades of the bow, with the long gun between them.
    with m.both():
        def bow(y, inner, outer, up, low): return [(inner, y, up), (inner + (outer - inner) * .45, y, up * .72), (outer, y, .0), (inner + (outer - inner) * .5, y, -low * .75), (inner, y, -low)]
        m.loft([bow(.10, .009, .052, .040, .038), bow(.26, .0095, .038, .031, .030), bow(.40, .011, .024, .019, .019), bow(.50, .0125, .014, .003, .004)], [IVORY, IVORY, STEEL.but(windows=.3), DARK, GUN])
        with m.at(move(.0102, .27, 0)): m.box((.002, .30, .006), LINE)
        # Inlays that follow the edges of the blades.
        for a, b, wide, s in (((.030, .115, .0365), (.0165, .455, .0125), .0060, HOUSE), ((.0365, .115, .0310), (.0185, .455, .0108), .0022, GOLD), ((.0500, .115, .0085), (.0215, .445, .0048), .0030, DARK)): m.beam(a, b, wide, s, .0032)
        for i in range(7):
            t = i / 7
            with m.at(move(.0445 - .0245 * t, .13 + .28 * t, .0205 - .0115 * t) @ turn(.80, 'Y')): m.box((.010 - .005 * t, .020, .003), DARK if i % 2 else STEEL, taper=(.8, .85))
    m.tube((0, .10, 0), (0, .37, 0), .0065, .0045, DARK, 8)
    for i in range(6): m.tube((0, .14 + i * .04, 0), (0, .147 + i * .04, 0), .0085, .0085, STEEL, 8)
    m.tube((0, .37, 0), (0, .373, 0), .0042, .0042, COLD, 8)
    # Three layers of armor on each flank, like feathers. Each ends in a point.
    with m.both():
        for k, (x, z, y0, y1, w, lean) in enumerate([(.066, .012, -.36, .22, .034, -.42), (.073, -.004, -.43, .10, .040, -.12), (.060, -.024, -.39, .04, .030, .40)]):
            with m.at(move(x, 0, z) @ turn(lean, 'Y')): m.blade([(-w * .5, y0 + .03), (w * .45, y0), (w * .62, y0 + .05), (w * .30, y1 - .13), (-w * .30, y1), (-w * .5, y1 - .16)], .010, HOUSE if k == 1 else IVORY, .0055, STEEL, GOLD if k == 1 else STEEL)
        # Struts and lit galleries in the gaps between the layers.
        for i in range(9):
            y = -.34 + i * .05; m.beam((.045, y, .004), (.074, y - .01, .002), .005, DARK)
            with m.at(move(.0665, y + .02, .0035)): m.box((.010, .026, .0025), WARM if i % 2 else COLD)
    # Terraces that climb towards the stern, and the tower on top of them.
    for y0, y1, w, z0, z1, s in ((-.41, -.02, .034, .040, .054, DECK), (-.40, -.10, .026, .053, .066, IVORY), (-.385, -.17, .019, .065, .078, DECK)):
        m.loft([[(w, y0, z0), (w * .8, y0 + .006, z1), (-w * .8, y0 + .006, z1), (-w, y0, z0)], [(w, y1 - .05, z0), (w * .8, y1 - .065, z1), (-w * .8, y1 - .065, z1), (-w, y1 - .05, z0)], [(w * .25, y1, z0), (w * .2, y1 - .02, z1), (-w * .2, y1 - .02, z1), (-w * .25, y1, z0)]], s)
    with m.at(move(0, -.315, .078)):
        m.loft([[(.012, -.050, 0), (.008, -.044, .034), (-.008, -.044, .034), (-.012, -.050, 0)], [(.013, .030, 0), (.010, .014, .034), (-.010, .014, .034), (-.013, .030, 0)]], DECK.but(windows=.8))
        with m.at(move(0, -.012, .036)): m.box((.034, .034, .007), IVORY, taper=(.8, .6))
        with m.at(move(0, .0062, .0365)): m.box((.027, .002, .003), WARM)
        with m.at(move(0, -.012, .0415)): m.box((.020, .020, .004), GOLD, taper=(.5, .5))
        for x, h in ((0, .060), (.009, .035), (-.009, .035)): m.tube((x, -.016, .04), (x, -.022, .04 + h), .0012, .0004, STEEL, 5)
        with m.at(move(0, -.022, .1005)): m.box((.003, .003, .003), RED)
    # The crest: one tall fin behind the tower and a deep keel below.
    with m.at(turn(math.pi / 2, 'Y')):
        m.blade([(-.035, -.47), (-.035, -.24), (-.060, -.33), (-.150, -.505), (-.142, -.53), (-.075, -.485)], .009, HOUSE, .005, None, IVORY)
        m.blade([(.030, -.44), (.080, -.43), (.112, -.47), (.106, -.40), (.060, -.16), (.034, .02)], .010, IVORY, .005, None, STEEL)
    with m.both():
        with m.at(move(.05, -.40, .015) @ turn(-.62, 'Y')): m.blade([(0, -.05), (.075, -.115), (.090, -.110), (.060, .0), (0, .09)], .006, IVORY, .004, None, GOLD)
        with m.at(move(.05, -.40, -.02) @ turn(.55, 'Y')): m.blade([(0, -.05), (.055, -.10), (.066, -.095), (.045, -.0), (0, .07)], .006, STEEL, .004)
    # A band of gold and House color around the neck, and hangars in the belly.
    with m.both():
        for y in (.055, .070):
            with m.at(move(.0365, y, .0285) @ turn(.62, 'Y')): m.box((.040, .006, .0022), GOLD if y < .06 else HOUSE)
        for i in range(5):
            with m.at(move(.026, -.33 + i * .062, -.0415) @ turn(-.47, 'Y')): m.box((.022, .040, .006), GUN); m.box((.015, .032, .0066), WARM if i % 2 == 0 else COLD)
        for i in range(12):
            with m.at(move(.0545 - .0006 * i, -.36 + i * .034, .0315 - .0002 * i) @ turn(.72, 'Y')): m.box((.012, .016, .004), DARK if i % 3 else GOLD, taper=(.7, .8))
        turrets(m, [(.043, -.10 + i * .055, .040 - i * .0035, .55) for i in range(4)], .0085); turrets(m, [(.030, -.14 + i * .06, -.044 + i * .002, .45) for i in range(3)], .008, -1)
    turrets(m, [(0, -.075, .058, 0), (0, -.005, .050, 0), (0, .06, .044, 0)], .0105)
    with m.at(move(0, -.06, .0475)): m.greeble((.03, .16, .006), [STEEL, DARK, IVORY], 16)
    # Stern.
    with m.at(move(0, -.445, 0)): m.box((.070, .02, .058), DARK, taper=(.7, 1))
    m.bevel = 0
    engine(m, 0, -.462, .004, .021, .05, 20)
    with m.both(): engine(m, .034, -.452, .010, .0125, .04); engine(m, .026, -.455, -.020, .0095, .036); engine(m, .062, -.425, -.002, .0075, .03)
    return m


def destroyer(far=False):
    """A dagger with a wide guard: a narrow prow, two swept wings and a heavy gun under each."""
    m = Model(5, far); m.bevel = .0014
    m.loft([section(-.42, .036, .044, .034), section(-.36, .058, .056, .044), section(-.12, .060, .052, .042), section(.16, .038, .034, .030), section(.38, .018, .017, .016), section(.50, .002, .002, .003, ridge=.5)], [IVORY, IVORY, STEEL.but(windows=.45), STEEL, DARK, STEEL, STEEL.but(windows=.45), IVORY, IVORY, HOUSE])
    with m.both():
        with m.at(move(.045, -.10, .004) @ turn(.10, 'Y')): m.blade([(0, -.22), (.14, -.34), (.165, -.33), (.150, -.20), (.045, .10), (0, .17)], .016, IVORY, .008, STEEL, GOLD)
        with m.at(move(.045, -.10, .0135) @ turn(.10, 'Y')): m.blade([(.02, -.16), (.115, -.25), (.120, -.19), (.045, .02), (.02, .05)], .006, HOUSE, .003)
        with m.at(move(.158, -.33, -.004)): m.loft([[(x * s, y, z * s) for x, z in ((.012, .010), (.017, 0), (.010, -.012), (-.010, -.012), (-.017, 0), (-.012, .010))] for y, s in ((-.05, .7), (-.02, 1), (.12, .8), (.24, .15))], STEEL.but(windows=.3))
        m.tube((.095, -.20, -.018), (.095, .16, -.018), .010, .007, DARK, 10); m.tube((.095, .16, -.018), (.095, .163, -.018), .005, .005, COLD, 10)
        for i in range(4): m.tube((.095, -.02 + i * .04, -.018), (.095, -.01 + i * .04, -.018), .0125, .0125, STEEL, 10)
        with m.at(move(.095, -.12, -.010)): m.box((.020, .13, .020), STEEL)
        for i in range(8):
            with m.at(move(.044 - .0011 * i, -.30 + i * .05, .036 - i * .0016) @ turn(.80, 'Y')): m.box((.012, .022, .005), DARK if i % 2 else GOLD, taper=(.7, .8))
        turrets(m, [(.030, -.02 + i * .07, .043 - i * .006, .5) for i in range(3)], .0095); turrets(m, [(.026, -.20 + i * .09, -.043 + .001 * i, .4) for i in range(3)], .009, -1)
    for y0, y1, w, z0, z1, s in ((-.37, .02, .030, .046, .064, DECK), (-.35, -.10, .021, .062, .080, IVORY)):
        m.loft([[(w, y0, z0), (w * .75, y0 + .01, z1), (-w * .75, y0 + .01, z1), (-w, y0, z0)], [(w * .9, y1 - .07, z0), (w * .7, y1 - .09, z1), (-w * .7, y1 - .09, z1), (-w * .9, y1 - .07, z0)], [(w * .2, y1, z0), (w * .15, y1 - .03, z1), (-w * .15, y1 - .03, z1), (-w * .2, y1, z0)]], s)
    with m.at(move(0, -.27, .093)): m.box((.024, .07, .028), DECK.but(windows=.85), IVORY, (.7, .8))
    with m.at(move(0, -.262, .110)): m.box((.034, .036, .007), IVORY, taper=(.7, .6))
    with m.at(move(0, -.243, .1095)): m.box((.028, .003, .0035), WARM)
    m.tube((0, -.28, .11), (0, -.295, .165), .0015, .0005, STEEL, 5)
    with m.at(move(0, -.295, .167)): m.box((.004, .004, .004), RED)
    with m.at(turn(math.pi / 2, 'Y')): m.blade([(.034, -.40), (.075, -.42), (.098, -.47), (.094, -.38), (.050, -.10), (.034, 0)], .010, IVORY, .005, None, STEEL)
    m.bevel = 0
    engine(m, 0, -.440, .010, .023, .055, 18)
    with m.both(): engine(m, .034, -.425, -.004, .013, .045); engine(m, .158, -.385, -.004, .009, .035)
    return m


def torchship(far=False):
    """All neck and fire: a thin spear with a crew in its head, and one huge engine far behind them."""
    m = Model(7, far); m.bevel = .0016
    side = [IVORY, IVORY, STEEL.but(windows=.55), STEEL, DARK, STEEL, STEEL.but(windows=.55), IVORY, IVORY, HOUSE]
    m.loft([section(.10, .016, .016, .014), section(.15, .040, .036, .030), section(.28, .036, .032, .028), section(.42, .015, .015, .014), section(.50, .002, .002, .002, ridge=.5)], side)
    m.loft([section(-.30, .030, .030, .028), section(-.24, .024, .024, .022), section(-.02, .014, .014, .013), section(.12, .015, .015, .013)], [IVORY, STEEL, STEEL, DARK, DARK, DARK, STEEL, STEEL, IVORY, HOUSE])
    with m.both():
        with m.at(move(.030, .16, .004)): m.blade([(0, -.05), (.060, -.13), (.066, -.12), (.035, .04), (0, .10)], .008, HOUSE, .004, STEEL, GOLD)
        m.tube((.024, .16, -.022), (.024, .44, -.012), .005, .0035, DARK, 8)
        # Fuel along the neck.
        for i in range(4):
            for z in (.017, -.017):
                with m.at(move(.026, -.185 + i * .062, z) @ turn(math.pi / 2, 'X')): m.lathe([(.0001, -.027), (.008, -.023), (.0125, -.014), (.0125, .014), (.008, .023), (.0001, .027)], [TANK, TANK, BAND if i == 1 else TANK, TANK, TANK], 10)
        turrets(m, [(.022, .19, .030, .5), (.018, .27, .026, .5)], .009)
    for i in range(6): m.tube((0, -.205 + i * .055, 0), (0, -.198 + i * .055, 0), .034, .034, DARK, 6)
    with m.at(move(0, .155, .038)): m.box((.030, .075, .018), DECK.but(windows=.85), IVORY, (.7, .7))
    with m.at(move(0, .160, .051)): m.box((.018, .030, .010), IVORY, taper=(.7, .6))
    with m.at(move(0, .1745, .050)): m.box((.013, .003, .003), WARM)
    m.tube((0, .15, .05), (0, .135, .10), .0014, .0005, STEEL, 5)
    # The torch: a cage of fins around one bell.
    for i in range(6):
        with m.at(turn(i * math.pi / 3 + math.pi / 6, 'Y') @ move(.030, -.32, 0)): m.blade([(0, -.13), (.045, -.17), (.052, -.12), (.030, .02), (0, .09)], .008, IVORY if i % 2 else STEEL, .004, None, GOLD if i % 2 else STEEL)
    m.bevel = 0
    with m.at(move(0, -.31, 0) @ turn(math.pi / 2, 'X')):
        m.lathe([(.020, -.06), (.046, -.02), (.052, .03), (.046, .06), (.030, .075), (.038, .115), (.054, .165), (.060, .18), (.050, .18), (.038, .135), (.0001, .125)], [STEEL, STEEL, GOLD, STEEL, DARK, DARK, GOLD, GUN, GUN, JET], 24)
    return m


def shuttle():
    """A small lifting body for people of rank: a clean nose with a dark canopy, folded wings and two engines."""
    m = Model(9); m.bevel = .005
    def cut(y, w, up, low, z=0): return [(x, y, h + z) for x, h in ((w * .34, up), (w * .78, up * .55), (w, 0), (w * .74, -low), (-w * .74, -low), (-w, 0), (-w * .78, up * .55), (-w * .34, up))]
    glass = Style('141b28', .0); body = [IVORY, IVORY.but(windows=.0), STEEL.but(windows=0), DARK, STEEL.but(windows=0), IVORY.but(windows=.0), IVORY, HOUSE]
    m.loft([cut(-.42, .12, .12, .07, .02), cut(-.34, .155, .150, .085, .015), cut(-.02, .165, .150, .090, .01), cut(.18, .145, .125, .080)], body)
    m.loft([cut(.18, .145, .125, .080), cut(.33, .110, .078, .062, -.006)], [glass, IVORY, STEEL.but(windows=0), DARK, STEEL.but(windows=0), IVORY, glass, glass]); m.loft([cut(.33, .110, .078, .062, -.006), cut(.44, .062, .040, .036, -.014), cut(.50, .018, .010, .012, -.020)], [IVORY, IVORY, STEEL.but(windows=0), DARK, STEEL.but(windows=0), IVORY, IVORY, IVORY])
    with m.both():
        with m.at(move(.13, -.12, .0) @ turn(.22, 'Y')): m.blade([(0, -.20), (.17, -.33), (.235, -.33), (.215, -.21), (.08, .10), (0, .20)], .034, IVORY, .02, STEEL, GOLD)
        with m.at(move(.13, -.12, .016) @ turn(.22, 'Y')): m.blade([(.04, -.17), (.17, -.27), (.175, -.19), (.08, .02), (.04, .07)], .014, HOUSE, .008)
        with m.at(move(.085, -.33, .14) @ turn(-1.15, 'Y')): m.blade([(0, -.11), (.13, -.20), (.16, -.19), (.10, .0), (0, .10)], .020, HOUSE, .010, None, IVORY)
        for i in range(4):
            with m.at(move(.150 - .002 * i, -.17 + i * .085, .062) @ turn(1.0, 'Y')): m.box((.030, .045, .008), DARK); m.box((.021, .034, .010), WARM)
        with m.at(move(.12, -.30, -.075)): m.box((.05, .20, .035), DARK, taper=(.8, .85))
        with m.at(move(.360, -.44, -.055)): m.box((.012, .02, .012), RED)
    with m.at(move(0, -.10, .163)): m.box((.07, .30, .022), STEEL.but(windows=0), taper=(.6, .8)); m.box((.03, .24, .030), DARK)
    m.bevel = 0
    with m.both(): engine(m, .078, -.44, .065, .050, .10, 18)
    engine(m, 0, -.43, -.005, .034, .07, 14)
    return m


def hauler(far=False):
    """A freighter of the helium trade: a block of engines, a long spine hung with tanks, and a small bridge for its crew in front."""
    m = Model(11, far); m.bevel = .002
    grime = [Style('5f6a78', .06), Style('77818c', .1), RUST, DARK]
    m.truss((0, -.30, 0), (0, .34, 0), .045, 14, STEEL, .14)
    for i in range(6):
        y = -.235 + i * .100
        for a in range(4):
            with m.at(turn(a * math.pi / 2 + math.pi / 4, 'Y') @ move(0, y, .062) @ turn(math.pi / 2, 'X')):
                m.lathe([(.0001, -.044), (.022, -.039), (.036, -.025), (.0375, -.008), (.0375, .008), (.036, .025), (.022, .039), (.0001, .044)], [TANK, TANK, TANK, BAND if (i + a) % 3 else HOUSE, TANK, TANK, TANK], 14)
        with m.at(move(0, y + .05, 0) @ turn(math.pi / 2, 'X')): m.lathe([(.105, -.004), (.105, .004), (.090, .004), (.090, -.004)], RUST, 8, smooth=False, closed=True)
        for a in range(4): m.beam((0, y + .05, 0), (.097 * math.cos(a * math.pi / 2), y + .05, .097 * math.sin(a * math.pi / 2)), .009, RUST)
    with m.at(move(0, .385, 0)):
        m.loft([[(x * w, y, z * h) for x, z in ((.5, 1), (1, .4), (1, -.5), (.6, -1), (-.6, -1), (-1, -.5), (-1, .4), (-.5, 1))] for y, w, h in ((-.05, .055, .060), (.045, .058, .062), (.09, .038, .040), (.115, .020, .020))], [grime[0], grime[1], grime[0].but(windows=.5), DARK, DARK, DARK, grime[0].but(windows=.5), grime[1]])
        with m.at(move(0, .035, .070)): m.box((.050, .040, .024), grime[1], taper=(.7, .7))
        with m.at(move(0, .0565, .068)): m.box((.038, .004, .008), WARM)
        m.tube((.03, -.02, .055), (.035, -.03, .13), .002, .001, STEEL, 5)
        with m.at(move(.035, -.03, .132)): m.box((.007, .007, .007), RED)
        with m.at(move(0, 0, -.060) @ turn(math.pi, 'X')): m.greeble((.08, .09, .02), grime, 8)
    with m.at(move(0, -.37, 0)):
        m.box((.15, .13, .13), grime[0], taper=(.9, .95))
        for s in (0, math.pi / 2, math.pi, -math.pi / 2):
            with m.at(turn(s, 'Y') @ move(0, 0, .066)): m.greeble((.12, .11, .022), grime, 9, lamp=WARM)
    with m.both():
        with m.at(move(.13, -.34, 0)): m.box((.12, .10, .006), Style('34486e')); m.box((.124, .006, .010), STEEL)
    m.bevel = 0
    for x in (-.042, .042):
        for z in (-.036, .036): engine(m, x, -.450, z, .029, .05, 14)
    return m


def starshell():
    """The armor that falls in an Iron Rain: a giant of metal, arms folded back and head first. It points along its fall."""
    m = Model(13); m.bevel = .008
    plate, dull = IVORY.but(windows=0), STEEL.but(windows=0)
    def cut(y, w, d, z=0): return [(x * w, y, h * d + z) for x, h in ((.45, 1), (1, .35), (.9, -.45), (.4, -1), (-.4, -1), (-.9, -.45), (-1, .35), (-.45, 1))]
    m.loft([cut(-.06, .075, .06), cut(.02, .085, .075), cut(.16, .150, .115), cut(.27, .135, .105), cut(.31, .07, .06)], [plate, plate, dull, dull, dull, dull, dull, HOUSE][0:7] + [HOUSE])
    m.loft([cut(.30, .050, .050, .01), cut(.36, .060, .062, .01), cut(.43, .046, .050, .0), cut(.46, .02, .02, -.01)], plate)
    with m.at(move(0, .425, -.035) @ turn(.5, 'X')): m.box((.06, .012, .018), Style('ff9a3c', lamp=2.5))
    with m.both():
        with m.at(move(.185, .235, .01) @ turn(.35, 'Y')): m.loft([cut(-.09, .050, .055), cut(-.01, .078, .080), cut(.07, .060, .062), cut(.10, .02, .02)], [HOUSE, plate, dull, dull, dull, dull, plate, HOUSE])
        with m.at(move(.215, .06, -.01) @ turn(.10)): m.loft([cut(-.20, .034, .036), cut(-.15, .056, .058), cut(-.03, .048, .050), cut(.09, .034, .036)], [plate, plate, dull, dull, dull, dull, plate, plate])
        m.tube((.225, -.16, -.03), (.235, -.36, -.03), .014, .010, DARK, 8)
        with m.at(move(.070, -.17, 0) @ turn(-.06)): m.loft([cut(-.15, .046, .050), cut(-.06, .056, .062), cut(.06, .062, .066), cut(.12, .05, .05)], [plate, plate, dull, dull, dull, dull, plate, HOUSE])
        with m.at(move(.085, -.38, .005)): m.loft([cut(-.11, .040, .062), cut(-.06, .058, .075), cut(.05, .062, .066), cut(.10, .04, .04)], [plate, plate, dull, dull, dull, dull, plate, plate])
        with m.at(move(.062, .13, .125) @ turn(.10, 'X')): m.box((.08, .20, .075), dull, taper=(.7, .8))
        with m.at(move(.085, .10, .16) @ turn(-1.05, 'Y')): m.blade([(0, -.10), (.11, -.24), (.125, -.22), (.08, 0), (0, .06)], .012, HOUSE, .006)
    m.bevel = 0
    with m.both(): engine(m, .062, .015, .13, .036, .05, 10); engine(m, .085, -.49, .005, .030, .03, 10)
    return m


def droppod():
    """A pod that carries a squad of Grays to the ground, blunt end first."""
    m = Model(15); m.bevel = .010; m.M = turn(math.pi / 2, 'X').inverted()
    dull = STEEL.but(windows=0)
    m.lathe([(.0001, .50), (.13, .47), (.24, .39), (.285, .30), (.27, .24), (.235, .10), (.165, -.30), (.11, -.38), (.0001, -.38)], [Style('ff7a30', lamp=2.2), Style('6b3a28'), DARK, GOLD, IVORY, IVORY.but(windows=.0), DARK, GUN], 12, smooth=False)
    for i in range(6):
        with m.at(turn(i * math.pi / 3) @ move(.215, 0, 0) @ turn(-.17, 'Y')): m.box((.05, .10, .40), HOUSE if i % 2 else dull, taper=(.6, .6))
        with m.at(turn(i * math.pi / 3 + math.pi / 6) @ move(.232, 0, .04) @ turn(-.17, 'Y')): m.box((.012, .05, .14), GUN); m.box((.016, .012, .10), WARM)
    m.bevel = 0
    for i in range(4):
        with m.at(turn(i * math.pi / 2) @ move(.15, 0, -.33) @ turn(math.pi, 'X') @ turn(math.pi / 2, 'X').inverted()): engine(m, 0, 0, 0, .05, .08, 10)
    for i in range(3):
        with m.at(turn(i * math.tau / 3 + .5) @ move(.12, 0, -.38) @ turn(math.pi / 2, 'X')): m.blade([(0, -.10), (.10, -.12), (.12, -.08), (.05, .12), (0, .14)], .02, HOUSE, .008)
    return m


def ripwing():
    """A fighter: two long forward-swept wings on a splinter of a hull."""
    m = Model(17); m.bevel = .006
    m.loft([section(-.38, .055, .050, .040), section(-.10, .075, .070, .050), section(.18, .050, .045, .035), section(.50, .004, .004, .004, ridge=.5)], [IVORY, IVORY, STEEL.but(windows=0), DARK, DARK, DARK, STEEL.but(windows=0), IVORY, IVORY, HOUSE])
    with m.at(move(0, .06, .055)): m.loft([[(x, y, z) for x, z in ((.022, 0), (.014, h), (-.014, h), (-.022, 0))] for y, h in ((-.12, .008), (-.03, .030), (.10, .004))], Style('141b28'))
    with m.both():
        with m.at(move(.05, -.16, 0) @ turn(.12, 'Y')): m.blade([(0, -.17), (.20, -.10), (.36, .18), (.375, .34), (.345, .20), (.17, .04), (0, .16)], .022, HOUSE, .012, STEEL, IVORY)
        m.tube((.405, -.02, -.045), (.405, .30, -.045), .012, .008, DARK, 8)
        with m.at(move(.05, -.27, .04) @ turn(-.95, 'Y')): m.blade([(0, -.11), (.13, -.20), (.15, -.18), (.09, .0), (0, .09)], .014, IVORY, .006)
    m.bevel = 0
    with m.both(): engine(m, .040, -.41, .004, .038, .06, 12)
    return m


SHIPS = {f.__name__: f for f in (dreadnought, destroyer, torchship, shuttle, hauler, starshell, droppod, ripwing)}
FAR = ('dreadnought', 'destroyer', 'torchship', 'hauler')


def simple(name):
    """The copy for a ship that is seen from far away. The color of its House covers more of it."""
    m = SHIPS[name](True)
    for i, s in enumerate(m.styles):
        if s is GOLD or s is DECK and name != 'hauler': m.styles[i] = HOUSE
    nodes = m.finish(None, reach=.11, light=0); return {'far': nodes['body']}


if __name__ == '__main__':
    for name in sys.argv[1:] or SHIPS:
        more = simple(name) if name in FAR else {}
        print(name, SHIPS[name]().finish(os.path.join(OUT, name + '.glb'), reach=.11 if name in FAR[:3] else .22, more=more), 'triangles, from far', len(more['far'][0]) // 3 if more else '-', flush=True)
