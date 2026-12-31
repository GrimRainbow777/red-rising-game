"""The people of the cities. Every Color has its own bodies, faces, hair and clothes. The costumes are designs of our own.

body.py is the workbench and says what the points carry. Each entry of MODELS makes three forms: NAME near, NAME_mid and NAME_far.
Which copy walks where, and in what paint, is decided in src/CityPeople.cs.
"""
import math
import os

import bpy

from body import *

BLACK, COAL, INK = hx("232329"), hx("33333a"), hx("1b2030")
STEEL, DARK, BRASS, GILT, SILVERY, BONE = hx("9aa0a8"), hx("3c4048"), hx("b4935a"), hx("ecd08a"), hx("cfd6de"), hx("ddd3bd")
HIDE, SOLE, CANVAS, LINEN = hx("4a3222"), hx("0c0b0a"), hx("8a7a60"), hx("d8cfbd")
SCREEN, AMBER, WHITE, CYAN = hx("7fe0ff"), hx("ffb14a"), hx("eef2f5"), hx("58c8ff")

# How a Color was bred: height of a man and a woman, breadth, skin, hair
BREED = dict(Gold=(2.10, 2.00, 1.12, "dfb592", "e2b858"), Silver=(1.84, 1.75, 1.04, "d6b196", "b9bcc2"), White=(1.80, 1.74, .90, "d9bfa8", "e8e4da"), Copper=(1.77, 1.67, 1.02, "cfa283", "7a3f1e"),
             Blue=(1.84, 1.77, .80, "c3b6b4", "8a96a8"), Yellow=(1.79, 1.69, .96, "d2ad86", "b98a3a"), Green=(1.75, 1.66, .92, "c8a486", "2f3a26"), Violet=(1.78, 1.70, .90, "cda58e", "4a2c5c"),
             Orange=(1.76, 1.67, 1.12, "c4977a", "8a4c28"), Gray=(1.84, 1.74, 1.10, "c69f87", "5b5a58"), Brown=(1.70, 1.61, 1.04, "a87f64", "3d2616"), Obsidian=(2.40, 2.22, 1.34, "d6c6bb", "e9e6df"),
             Pink=(1.72, 1.65, .86, "e2bda8", "c98a78"), Red=(1.64, 1.55, .98, "c89a80", "7c3522"))


def body(name, color, detail, woman=False, tall=1.0, wide=1.0, head=None, skin=None, hair=None):
    m, f, w, s, h = BREED[color]
    t = (f if woman else m) * tall
    # The head grows less than the body: giants have small heads, children large ones.
    return Figure(name, color, detail, t, w * wide * (.98 if woman else 1), woman, head or (1.80 / t) ** .55 * 1.02, skin or s, hair or h)


# ---------------------------------------------------------------- hair

def crop(b, opt=0, thick=.010, front=.056, side=.018, back=-.075, rough=.0):
    b.shell(lambda a: curve([(0, front), (35, front + .004), (62, front - .018), (80, side), (100, side - .006), (125, -.02), (150, back), (180, back)], a)[0], thick, opt=opt, rough=rough)


def swept(b, opt=0, high=.026):
    """Combed back in a wave, longer at the neck."""
    b.shell(lambda a: curve([(0, .062), (30, .066), (60, .044), (82, .0), (100, -.025), (130, -.075), (180, -.100)], a)[0], lambda a: high * (.75 + .25 * math.cos(math.radians(a))) + .004, opt=opt, rough=.12)


def shaggy(b, opt=0):
    b.shell(lambda a: curve([(0, .046), (30, .050), (60, .030), (82, -.022), (110, -.055), (180, -.098)], a)[0], .020, opt=opt, rough=.42)


def bob(b, opt=0, low=-.105, thick=.018):
    b.shell(lambda a: curve([(0, .058), (25, .060), (48, .020), (62, -.050), (80, low + .01), (180, low)], a)[0], thick, opt=opt, rough=.10)


def long(b, opt=0, end=1.30, wide=.085):
    bob(b, opt, -.095, .016)
    b.strands([(0, .040, 1.735, wide * .62, .034), (0, .070, 1.66, wide * .9, .040), (0, .092, 1.58, wide, .042), (0, .112, 1.49, wide * 1.05, .034), (0, .124, 1.40, wide, .026), (0, .128, end, wide * .55, .012)], opt=opt, n=8)


def bun(b, opt=0, high=1.76, back=.10, size=.044):
    crop(b, opt, .012, .058, -.012, -.092)
    c = b.head_size
    b.ball((0, back * c, EYES + (EYES - 1.585) * (c - 1) + (high - EYES) * c), (size, size, size), HAIR, tuple(v * .92 for v in b.hair), HEAD, 9, 6, (b.color + .5) / 16, opt)


def tail(b, opt=0, end=1.34, knots=0):
    crop(b, opt, .013, .058, -.006, -.080)
    b.strands([(0, .092, 1.752, .024, .024), (0, .135, 1.735, .030, .026), (0, .150, 1.65, .032, .026), (0, .146, 1.52, .028, .022), (0, .138, end, .010, .008)], opt=opt, knots=knots)


def braids(b, opt=0, front=True, end=1.20, sides=False, rings=None):
    """Two in front of the shoulders and a thick one behind. sides: the head is shorn above the ears."""
    if sides:
        b.shell(lambda a: curve([(0, .056), (25, .058), (45, .066), (90, .062), (135, .050), (160, -.05), (180, -.09)], a)[0], .020, opt=opt, rough=.1)
        b.shell(lambda a: curve([(0, .058), (60, .04), (82, .012), (120, -.03), (180, -.085)], a)[0], .0025, color=tuple(v * .7 for v in b.hair), opt=opt)
    else:
        crop(b, opt, .015, .060, -.004, -.088)
    b.strands([(0, .098, 1.70, .032, .028), (0, .122, 1.60, .034, .028), (0, .142, 1.46, .032, .026), (0, .150, end, .018, .014)], opt=opt, knots=8)
    for s in (1, -1) if front else ():
        b.strands([(s * .072, .012, 1.70, .013, .013), (s * .086, -.010, 1.62, .015, .015), (s * .092, -.090, 1.50, .016, .015), (s * .088, -.132, 1.36, .015, .014), (s * .086, -.138, end, .008, .008)], opt=opt, knots=9)
        if rings:
            b.ball((s * .086, -.150, 1.27), (.015, .015, .012), METAL, rings, HEAD, 6, 4, (b.color + .5) / 16, opt, at=2)


def beard(b, opt=5, long_=.05, color=None):
    """Hangs from the jaw. Only some of the copies have one."""
    c, eye = color or b.hair, (b.color + .5) / 16
    out = []
    for h, g, z in ((-.036, .003, 0), (-.060, .011, 0), (-.088, .015, -.004), (-.110, .013, -long_ * .6), (-.112, -.012, -long_)):
        r = []
        for a in range(-85, 86, 17):
            x, y, zz = b.skull(math.radians(a), h if abs(a) > 26 or h < -.05 else h - .034, g * (1 - .5 * (abs(a) / 85) ** 2))
            r.append((x, y, zz + z * (1 - (abs(a) / 85) ** 2)))
        out.append(r)
    b.grid(out[::-1], HAIR, lambda i, j: tuple(v * .82 for v in c), HEAD, eye, opt, closed=False, at=1, crease=80)


# ---------------------------------------------------------------- things to wear

def cap_(b, color, kind=PLAIN, peak=True, opt=0, high=.024, band=None):
    b.shell(lambda a: .038 + .010 * math.cos(math.radians(a)), .016, kind, color, 16, 5, opt, top=high)
    if band:
        b.shell(lambda a: .036 + .010 * math.cos(math.radians(a)), .019, kind, band, 16, 2, opt, at=2, top=-.05)
    if peak:
        e = (b.color + .5) / 16
        b.grid([[b.skull(math.radians(a), .046, .016) for a in range(-60, 61, 20)], [(lambda p: (p[0] * 1.03, p[1] - .055 * math.cos(math.radians(a)) - .004, p[2] - .012))(b.skull(math.radians(a), .046, .020)) for a in range(-60, 61, 20)]], kind, tuple(v * .6 for v in color), HEAD, e, opt, closed=False, at=1)


def hard_hat(b, color=hx("c9952e"), opt=0, lamp=True):
    b.shell(lambda a: .034, .022, LEATHER, color, 16, 5, opt, top=.012)
    e = (b.color + .5) / 16
    b.grid([[b.skull(a * TAU / 16, .036, .020) for a in range(16)], [b.skull(a * TAU / 16, .032, .042 + .014 * math.cos(a * TAU / 16)) for a in range(16)]], LEATHER, tuple(v * .8 for v in color), HEAD, e, opt, at=2, caps=(False, False))
    if lamp:
        x, y, z = b.skull(0, .072, .030)
        b.box((x, y, z), (.044, .034, .036), LEATHER, DARK, HEAD, e, opt, at=2)
        b.box((x, y - .019, z), (.032, .006, .026), GLOW, AMBER, HEAD, e, opt)


def goggles(b, opt=0, up=.05, color=DARK, glass=hx("2c4a50")):
    e = (b.color + .5) / 16
    b.shell(lambda a: up - .008, .014, LEATHER, color, 16, 2, opt, at=2, top=-.11)
    for s in (1, -1):
        x, y, z = b.skull(math.radians(24 * s), up, .014)
        b.tube([(x, y + .012, z, .022), (x * 1.04, y - .010, z, .021)], METAL, STEEL, HEAD, 8, e, opt, at=2)
        b.tube([(x * 1.04, y - .009, z, .018), (x * 1.04, y - .012, z, .016)], VISOR, glass, HEAD, 8, e, opt, at=2)


def scarf_head(b, kind=SECOND, color=tone(1), opt=0):
    b.shell(lambda a: curve([(0, .060), (40, .050), (65, -.02), (85, -.10), (180, -.115)], a)[0], .016, kind, color, 16, 6, opt, rough=.12)
    b.strands([(0, .085, 1.60, .055, .030), (0, .125, 1.50, .060, .020), (0, .140, 1.38, .040, .010)], kind, color, opt)


def hood(b, kind=CLOTH, color=tone(.92), opt=0, up=True):
    if up:
        b.shell(lambda a: curve([(0, .078), (30, .070), (50, .0), (66, -.10), (180, -.13)], a)[0], lambda a: .026 + .010 * (a > 120), kind, color, 18, 7, opt, top=.018)
    b.collar(1.455, .10, kind, color, .035, 0, .012, opt)


def belt(b, color=HIDE, z=1.02, high=.05, grow=.026, buckle=BRASS, kind=LEATHER, opt=0):
    b.trunk(z, z + high, kind, color, grow, 16, 2, opt, at=1)
    if buckle:
        x, y = b.waist(z + high / 2, 0, grow + .006)
        b.box((0, y, z + high / 2), (.052, .010, high * .95), METAL, buckle, opt=opt, at=2)


def pouches(b, color=HIDE, z=1.0, at=(55, -55, 100), opt=0):
    for a in at:
        x, y = b.waist(z, math.radians(a), .050)
        b.box((x, y, z - .02), (.085, .050, .10), LEATHER, color, opt=opt, turn=a, at=2, bevel=.008)


def shoulders(b, kind=METAL, color=STEEL, size=1.0, rim=None, out=.012, layers=1):
    """Plates that move with the arms."""
    for s in (1, -1):
        for k in range(layers):
            x = s * (b.shoulder * b.w + out + .006 * k)
            r = (.082 * size * b.thick ** .5, .096 * size * b.thick ** .5, (.092 - .012 * k) * size)
            b.ball((x, .0, 1.425 - .058 * k * size), r, kind, color if k % 2 == 0 or rim is None else tuple(v * .8 for v in color), ARM_L if s > 0 else ARM_R, 10, 5, b.shoulder * b.w, low=-.25, at=1 if k == 0 else 2)
            if rim:
                b.ball((x, .0, 1.420 - .058 * k * size), (r[0] * 1.05, r[1] * 1.05, r[2] * 1.02), kind, rim, ARM_L if s > 0 else ARM_R, 10, 2, b.shoulder * b.w, low=-.27, high=-.06, at=2)


def epaulettes(b, color=GILT):
    for s in (1, -1):
        b.arms(1.405, 1.425, METAL, color, .020, rows=2, at=1, sides=(s,), caps=(False, False))


def buttons(b, z0=1.10, z1=1.44, n=5, x=.0, color=GILT, grow=.026):
    for i in range(n):
        z = z0 + (z1 - z0) * i / (n - 1)
        a = math.asin(max(-1, min(1, x / (.16 * b.w))))
        px, py = b.waist(z, a, grow)
        b.box((px, py, z), (.016, .008, .016), METAL, color, at=2)


def sash(b, kind=SILK, color=tone(1), grow=.028, opt=0, side=1):
    """From one shoulder to the other hip, around the back as well."""
    out = []
    for wide in (0, .33, .67, 1):                                    # four lines, so that no cloth pokes through between the edges
        r = []
        for j in range(33):
            a = j * TAU / 32
            z = 1.24 + .21 * math.sin(a) * side + .085 * (wide - .5)
            r.append((*b.waist(max(.95, z), a, grow + .007), z))
        out.append(r)
    b.grid(out, kind, color, opt=opt, closed=False, at=1)


def boots_tall(b, color=hx("16151a"), kind=LEATHER):
    b.boots(.47, kind, color, .015)


def shoes(b, color=hx("241a14")):
    b.boots(.09, LEATHER, color, .010, .92)


def trousers(b, kind=SECOND, color=tone(1), grow=.014, low=.10, flare=.010):
    b.legs(low, .95, kind, color, grow, flare=flare)
    b.trunk(.755, 1.05, kind, color, grow, caps=(True, False))


def shirt(b, kind=CLOTH, color=tone(1), grow=.012, low=.94, sleeve=.905, loose=0.0, arms=None, sleeve_color=None):
    b.trunk(low, 1.525, kind, color, (lambda t: grow + loose * max(0, 1 - t * 1.6)))
    b.arms(sleeve, 1.474, arms if arms is not None else kind, sleeve_color or color, grow * .8, flare=.006)
    if sleeve > .95:
        b.arms(.905, sleeve + .03, SKIN, b.skin, 0, rows=6)


def plain(b, ears=True, neck=True, hands=True, **k):
    b.face(ears)
    if neck:
        b.neck()
    if hands:
        b.hands(**k)


def sabre(b, side=1, hilt=GILT, sheath=BLACK, limb=BODY):
    """A long straight blade in its sheath at the hip, tilted back."""
    x = side * (.205 * b.w)
    b.tube([(x + side * .02, .34, .42, .012, .020), (x + side * .012, .14, .74, .015, .024), (x, -.03, 1.0, .015, .025)], LEATHER, sheath, limb, 6, at=1)
    b.tube([(x, -.03, 1.0, .020, .032), (x, -.045, 1.022, .020, .032)], METAL, hilt, limb, 6, at=2)
    b.tube([(x, -.045, 1.022, .013), (x - side * .004, -.10, 1.105, .012), (x - side * .004, -.112, 1.122, .019)], METAL, hilt, limb, 6, at=1)


def rifle(b, color=COAL):
    """Held across the breast, from the right hip to the left shoulder. The shader slings it on the back when the hands are free."""
    m = lambda u, v, w=0: (.30 * u - .02, -.245 - w * .5, 1.215 + .19 * u + v)              # along the gun, above it
    def bar(u0, u1, v, r, q, kind=LEATHER, c=color, at=1, n=6):
        b.tube([(*m(u0, v), r, q), (*m(u1, v), r, q)], kind, c, RIFLE, n, at=at)
    bar(-.95, -.35, -.030, .018, .036, at=1)
    bar(-.42, .45, 0, .024, .034, METAL, DARK, 0)
    bar(.40, 1.30, .006, .011, .011, METAL, DARK, 1)
    bar(.35, .85, -.012, .021, .024, at=2)
    bar(-.18, .22, .046, .013, .015, METAL, DARK, 2)
    b.box(m(.08, -.085), (.035, .030, .12), LEATHER, color, RIFLE, at=2, tilt=0)
    b.box(m(-.30, -.075), (.030, .028, .09), LEATHER, color, RIFLE, at=2)
    bar(-.10, -.02, .010, .026, .012, GLOW, hx("ff7a3a"), 2, 4)


def staff(b, top, kind=LEATHER, color=HIDE, r=.016, foot=.02):
    """Upright in the right hand."""
    x, y = -(b.shoulder * b.w + .040), -.066
    b.tube([(x, y, foot, r), (x, y, 1.0, r * 1.05), (x, y, top, r)], kind, color, ITEM, 6, b.shoulder * b.w, at=0)
    return x, y


def glaive(b, blade=hx("c3ccd4"), color=hx("2b2320")):
    """A heavy blade on a pole."""
    x, y = staff(b, 1.72, color=color, r=.019)
    f = b.shoulder * b.w
    out = []
    for z, a, c in ((1.40, .02, .02), (1.46, -.10, .05), (1.58, -.17, .06), (1.72, -.15, .045), (1.88, -.02, .012)):
        out.append([(x, y + c, z), (x - .012, y + (a + c) / 2, z), (x, y + a, z + .01), (x + .012, y + (a + c) / 2, z)])
    b.grid(out, METAL, blade, ITEM, f, at=0, crease=20, all_rows=True)
    b.tube([(x, y, 1.36, .030), (x, y, 1.42, .030)], METAL, BRASS, ITEM, 6, f, at=2)


def crest(b, color, n=7):
    """A fan of stiff feathers over a helmet."""
    e = (b.color + .5) / 16
    s, up = b.head_size, EYES + (EYES - 1.585) * (b.head_size - 1)
    look = (lambda i, j: tone(1 if j % 2 else .7)) if color is None else (lambda i, j: tuple(v * (1 if j % 2 else .7) for v in color))
    ts = [math.radians(20 + 150 * i / (n * 2)) for i in range(n * 2 + 1)]
    for side in (1, -1) if b.detail else (1,):
        # two rows that lean apart, so that it shows from behind as well
        out = [[(side * (x + (.006 if i % 2 else 0)) * (b.detail > 0), -r * math.cos(t) * s * 1.02, up + (.045 + r * math.sin(t) * .95) * s) for i, t in enumerate(ts)] for r, x in ((.10, .026), (.19, .022), (.245, .002))]
        b.grid(out if side > 0 else [r[::-1] for r in out], CLOTH if color is None else PLAIN, look, HEAD, e, closed=False, at=0)


# ---------------------------------------------------------------- Golds

def gold_hair_man(b):
    swept(b, 1)
    crop(b, 2, .014)
    b.shell(lambda a: curve([(0, .060), (40, .058), (70, .0), (95, -.06), (180, -.115)], a)[0], .022, opt=3, rough=.2)
    b.strands([(0, .078, 1.62, .060, .036), (0, .100, 1.55, .056, .028), (0, .110, 1.49, .030, .012)], opt=3)


def gold_hair_woman(b):
    long(b, 1)
    bun(b, 2, 1.775, .075, .050)
    tail(b, 3, 1.26, 7)


def gold_officer(d, woman=False):
    """Long uniform coat with a high collar, piped in gold, tall boots, a blade at the hip."""
    b = body("gold_officer", "Gold", d, woman)
    plain(b, kind=LEATHER, color=hx("101014"))
    (gold_hair_woman if woman else gold_hair_man)(b)
    trousers(b, PLAIN, hx("2b2b33"))
    boots_tall(b)
    b.trunk(.93, 1.525, CLOTH, tone(1), .020, 18)
    b.arms(.93, 1.474, CLOTH, tone(1), .013)
    b.arms(.93, 1.02, METAL, GILT, .019, rows=2, at=1)
    b.skirt(.44, .97, .085, CLOTH, tone(.92), 6, .10, .024, 26)
    b.collar(1.487, .092, CLOTH, tone(1), .020, 24, .010)
    b.collar(1.566, .012, METAL, GILT, .032, 24, .001, at=2)
    b.panel(.97, 1.50, -9, 9, METAL, GILT, .0245, 3, 8, at=1, wide=lambda t: .55 + .9 * t)
    b.panel(.97, 1.50, -7, 7, CLOTH, tone(.8), .0285, 3, 8, at=1, wide=lambda t: .55 + .9 * t)
    epaulettes(b)
    belt(b, BLACK, 1.02, .055, .030, GILT)
    b.badge(.085, 1.36, .055, .032)
    sabre(b)
    return b


def gold_knight(d, woman=False, helm=False):
    """Fluted plate over dark mail, a high gorget, a cape in the color of the owner."""
    b = body("gold_knight", "Gold", d, woman, 1.02, 1.05)
    Q = hx("d9b45e")
    b.face()
    b.neck()
    b.legs(.10, .95, PLAIN, COAL, .010)
    b.trunk(.755, 1.12, PLAIN, COAL, .012, caps=(True, False))
    b.legs(.58, .86, LACQUER, tone(1), .015, rows=4, at=1)
    b.legs(.12, .44, LACQUER, tone(1), .022, rows=5)
    for s in (1, -1):
        b.ball((s * .092, -.050, .50), (.060, .045, .070), METAL, Q, LEG_L if s > 0 else LEG_R, 8, 5, at=1)
    b.boots(.12, METAL, Q, .016, 1.05, DARK)
    b.trunk(1.16, 1.50, LACQUER, tone(1), .034, 18, 7)
    b.trunk(1.02, 1.17, PLAIN, hx("4a4650"), .022, 18, 4)
    b.trunk(1.03, 1.075, METAL, Q, .028, 18, 2, at=1)
    b.panel(1.20, 1.46, -3, 3, METAL, GILT, .041, 3, 5, wide=lambda t: .4 + 1.6 * t)
    b.trunk(1.155, 1.185, METAL, GILT, .041, 18, 2, at=1)
    for a in (24, -24, 48, -48):
        b.panel(1.20, 1.40, a - 1.6, a + 1.6, METAL, Q, .0375, 2, 4, at=2)
    # two rows of plates hang from the belt
    b.skirt(.70, 1.04, .050, LACQUER, tone(.80), 9, .05, .026, 22, 27, rows=5)
    b.skirt(.86, 1.05, .034, LACQUER, tone(1), 9, .05, .034, 14, 27, rows=3, at=1)
    b.skirt(.845, .862, .004, METAL, Q, 9, .05, .066, 14, 27, rows=2, at=2)
    b.arms(.92, 1.46, PLAIN, COAL, .008)
    b.arms(.93, 1.12, LACQUER, tone(1), .020, rows=4, flare=.012)
    b.arms(1.24, 1.38, METAL, Q, .018, rows=3, at=1)
    shoulders(b, LACQUER, tone(1), 1.18, tone(1), .018, 3)
    b.hands(LEATHER, BLACK)
    b.collar(1.480, .085, LACQUER, tone(1), .032, 40, .022)
    if helm:
        helmet(b, tone(1), hx("0d1a26"), tone(.8), kind=LACQUER)
        crest(b, None)
    else:
        (gold_hair_woman if woman else gold_hair_man)(b)
    b.cape(.13, 1.475, .175, .36, SILK, tone(1))
    for s in (1, -1):
        b.ball((s * .125 * b.w, -.105, 1.455), (.026, .016, .026), METAL, GILT, n=8, rows=4, at=2)
    sabre(b, 1, GILT, hx("5c3a1a"))
    return b


def helmet(b, color, visor, trim=None, grow=.020, kind=METAL, slit=False):
    """Closed all around. The visor is a band of dark glass, or a slit."""
    e = (b.color + .5) / 16
    n = 18
    hs = [(-.125, .8), (-.112, 1), (-.085, 1), (-.055, 1), (-.028, 1), (.026, 1), (.060, 1), (.090, 1), (.112, 1)]
    face = lambda a: min(a % 360, 360 - a % 360)
    rows = [[(lambda p: (p[0], p[1] * (1.02 if face(j * 360 / n) < 30 else 1), p[2] + (grow if h > .1 else 0)))(b.skull(j * TAU / n, h, grow * k)) for j in range(n)] for h, k in hs]
    wide = 3 if not slit else 2
    b.grid(rows, lambda i, j: VISOR if visor and b.detail == 1 and i == 2 and (j < wide * n / 18 or j >= n - wide * n / 18) else kind, color, HEAD, e, at=0, caps=(True, True), crease=40, all_rows=False if b.detail < 2 else True)
    if visor and b.detail == 2:
        r = [[b.skull(math.radians(a), h, grow + .007) for a in range(-66, 67, 12)] for h in ((-.030, .024) if not slit else (-.012, .012))]
        b.grid(r, VISOR, visor, HEAD, e, closed=False, at=2)
    if trim:
        r = [[(lambda p: (p[0] + w, p[1], p[2]))(b.skull(0 if h < .112 else math.pi, abs(h), grow + .006)) for w in (-.010, .010)] for h in (.026, .06, .09, .111)]
        b.grid(r, kind, trim, HEAD, e, closed=False, at=2)


def gown(b, kind=SILK, color=tone(1), wide=.25, bare=True):
    b.trunk(.95, 1.40 if bare else 1.525, kind, color, .008, 18)
    b.skirt(.03, .98, wide, kind, color, 7, .12, .010, rows=8, ease=1.5)
    if bare:
        b.trunk(1.36, 1.525, SKIN, b.skin, .002, 16, 4)
        b.arms(.905, 1.474, SKIN, b.skin, 0)


def gold_lady(d):
    """Evening dress: a long fall of silk, a collar of gold, a veil from the shoulders."""
    b = body("gold_lady", "Gold", d, True)
    plain(b)
    gold_hair_woman(b)
    gown(b)
    b.trunk(1.045, 1.085, METAL, GILT, .014, 18, 2, at=1)
    b.panel(1.462, 1.505, -88, 88, METAL, GILT, .006, 11, 3, at=1)
    b.panel(1.425, 1.440, -60, 60, METAL, GILT, .006, 9, 2, at=2)
    b.arms(.93, .98, METAL, GILT, .007, rows=2, at=2)
    b.cape(.05, 1.45, .13, .30, SILK, tone(.72), 4, back=.10)
    shoes(b, GILT)
    return b


def gold_lord(d):
    """Evening dress of a man: a short jacket, a sash, a half cape on one shoulder."""
    b = body("gold_lord", "Gold", d)
    plain(b)
    gold_hair_man(b)
    trousers(b, PLAIN, hx("2a2932"))
    shoes(b, hx("0f0e12"))
    shirt(b, SILK, tone(1), .016, .92)
    b.collar(1.487, .070, SILK, tone(1), .016, 50, .008)
    b.panel(1.06, 1.52, -12, 12, PLAIN, LINEN, .019, 3, 6, at=1, wide=lambda t: .3 + 1.2 * t)
    sash(b, SILK, hx("7a1420"))
    belt(b, GILT, 1.0, .03, .024, None, METAL)
    b.arms(.93, .965, METAL, GILT, .013, rows=2, at=2)
    out = b.w
    b.w *= .72
    b.cape(.62, 1.475, .13, .24, SILK, tone(.55), 3)
    b.w = out
    return b


# ---------------------------------------------------------------- Silvers, Coppers, Whites

def silver(d, woman=False):
    """Money: a long open coat with wide lapels over a pale waistcoat."""
    b = body("silver", "Silver", d, woman, wide=1.0 if woman else 1.10)
    plain(b)
    if woman:
        bob(b, 1), bun(b, 2), long(b, 3, 1.36)
    else:
        swept(b, 1, .020), crop(b, 2), crop(b, 3, .006, .080, .02)
        beard(b, 5, .02)
    trousers(b, PLAIN, hx("4a5058"))
    shoes(b, hx("1d1f24"))
    b.trunk(.94, 1.525, SECOND, tone(1), .010)
    b.collar(1.487, .055, PLAIN, WHITE, .012, 30, .006)
    b.trunk(.96, 1.50, SILK, tone(1), .026, opt=0)
    b.panel(1.0, 1.51, -20, 20, SECOND, tone(1), .0285, 5, 7, at=1, wide=lambda t: .35 + .9 * t)
    for s in (1, -1):
        b.panel(1.10, 1.50, s * 24 - 8, s * 24 + 8, METAL, SILVERY, .033, 3, 5, at=1, wide=lambda t: .35 + .8 * t)
    b.skirt(.36 if not woman else .22, .99, .10, SILK, tone(.95), 6, .12, .028, 44)
    b.arms(.93, 1.474, SILK, tone(1), .018, flare=.022)
    b.arms(.915, .955, METAL, SILVERY, .020, rows=2, at=2)
    buttons(b, 1.06, 1.38, 5, .0, SILVERY, .034)
    b.tube([(-.05, -.19 * b.w ** .3 - .02, 1.20, .004), (.0, -.20, 1.17, .004), (.07, -.19, 1.21, .004)], METAL, SILVERY, n=4, at=2)
    return b


def copper(d, woman=False):
    """The clerks who run everything: a belted coat with a chain of office and a slate that glows."""
    b = body("copper", "Copper", d, woman)
    plain(b)
    if woman:
        bun(b, 1), bob(b, 2), tail(b, 3)
    else:
        crop(b, 1, .010, .062, .02), swept(b, 2, .016), crop(b, 3, .004, .092, .01)
        beard(b, 5, .015)
    trousers(b, PLAIN, hx("3a2a22"))
    shoes(b)
    b.trunk(.94, 1.525, CLOTH, tone(1), .018)
    b.arms(.93, 1.474, CLOTH, tone(1), .013)
    b.arms(.92, 1.0, SECOND, tone(1), .018, rows=2, at=1)
    b.skirt(.52, .98, .070, CLOTH, tone(.95), 5, .08, .022)
    b.collar(1.487, .060, SECOND, tone(1), .016, 30, .006)
    belt(b, HIDE, 1.02, .045, .028, hx("c79a80"))
    b.panel(1.395, 1.465, -62, 62, METAL, hx("c79a80"), .030, 9, 3, at=1, wide=lambda t: .55 + .45 * t)
    b.box((0, b.waist(1.35, 0, .034)[1], 1.355), (.070, .010, .080), METAL, hx("c79a80"), at=1)
    b.badge(0, 1.355, .060, .043)
    slate(b)
    return b


def slate(b, opt=4):
    """A glowing pad in the left hand. Only some copies have it."""
    x, f = b.shoulder * b.w + .030, b.shoulder * b.w
    b.box((x, -.075, .80), (.020, .15, .21), LEATHER, DARK, ARM_L, f, opt, at=1)
    b.box((x - .012, -.075, .80), (.004, .13, .18), GLOW, SCREEN, ARM_L, f, opt, at=2)


def white(d, woman=False):
    """Judges and priests: undyed robes to the ground, a stole, some of them hooded."""
    b = body("white", "White", d, woman)
    plain(b)
    hood(b, CLOTH, tone(.93), 1)
    crop(b, 2, .006, .070, .02), bob(b, 3, -.09)
    b.trunk(.968, 1.525, CLOTH, tone(1), .022)                # it ends where the skirt still lies on it, or its corners look through the cloth
    b.skirt(.03, .98, .17, CLOTH, tone(.96), 8, .14, .024, rows=8)
    b.arms(.90, 1.474, CLOTH, tone(1), .020, flare=.060, caps=(False, True))
    b.collar(1.48, .045, CLOTH, tone(.9), .018, 0, .006)
    for s in (1, -1):
        b.panel(.62, 1.50, s * 20 - 9, s * 20 + 9, PLAIN, hx("b9a77c"), .040, 3, 8, at=1, limb=BODY)
    belt(b, hx("a8935e"), 1.03, .035, .034, None, PLAIN)
    b.badge(0, 1.36, .05, .034)
    shoes(b, hx("6a5a48"))
    return b


# ---------------------------------------------------------------- Blues, Yellows, Greens, Violets

def blue(d, woman=False):
    """Raised for the helm of a ship: hairless, thin, with lines of light under the skin."""
    b = body("blue", "Blue", d, woman, head=1.03)
    plain(b, hands=False)
    e = (b.color + .5) / 16
    # Lines of light from the temples over the head down to the port at the neck.
    for s in (1, -1):
        for k, a0 in ((0, 58), (1, 78)):
            r0, r1 = [], []
            for i in range(9):
                t = i / 8
                a, h = math.radians(s * (a0 + (172 - a0) * t ** 1.3)), (.012 + .020 * k) + (.072 - .015 * k) * math.sin(t * math.pi) ** .8 - .09 * t ** 3
                r0.append(b.skull(a, h - .0035, .0022))
                r1.append(b.skull(a, h + .0035, .0022))
            b.grid([r0, r1] if s > 0 else [r0[::-1], r1[::-1]], GLOW, CYAN, HEAD, e, closed=False, at=1)
    trousers(b, SECOND, tone(1), .008)
    b.boots(.30, LEATHER, hx("1a2334"), .012)
    shirt(b, CLOTH, tone(1), .010)
    b.trunk(1.36, 1.505, SECOND, tone(1), .016, 16, 4)
    b.collar(1.485, .070, CLOTH, tone(.8), .012, 0, .012)
    b.collar(1.552, .008, GLOW, CYAN, .025, 0, .001, at=2)
    for s in (1, -1):
        f = b.shoulder * b.w
        p = [(z, *b.arm_at(s, z, .011)) for z in (.95, 1.05, 1.16, 1.28, 1.40)]
        b.grid([[(x + s * a * .98, y - q, z) for q in (.004, -.004)] for z, x, y, a, _ in p], GLOW, CYAN, ARM_L if s > 0 else ARM_R, f, closed=False, at=1)
    b.panel(1.04, 1.34, -2, 2, GLOW, CYAN, .0125, 2, 5, at=2)
    b.hands()
    belt(b, INK, 1.0, .04, .018, STEEL)
    b.badge(.06, 1.40, .05, .024)
    return b


def yellow(d, woman=False):
    """Doctors and scholars: a long pale coat, a case with instruments, glasses."""
    b = body("yellow", "Yellow", d, woman)
    plain(b, kind=SKIN)
    if woman:
        bun(b, 1), tail(b, 2), bob(b, 3)
    else:
        crop(b, 1), swept(b, 2, .015), crop(b, 3, .005, .095, .015, -.09)
        beard(b, 5, .03)
    trousers(b, PLAIN, hx("5a5648"))
    shoes(b)
    b.trunk(.94, 1.525, SECOND, tone(1), .010)
    b.trunk(.95, 1.50, CLOTH, tone(1), .022)
    b.panel(.96, 1.51, -13, 13, SECOND, tone(1), .0245, 3, 7, at=1, wide=lambda t: .3 + 1.2 * t)
    b.skirt(.40, .98, .085, CLOTH, tone(.96), 5, .10, .024, 16)
    b.arms(.92, 1.474, CLOTH, tone(1), .016, flare=.010)
    b.collar(1.485, .045, CLOTH, tone(1), .016, 60, .010)
    b.badge(.08, 1.36, .05, .032)
    e = (b.color + .5) / 16
    r = [[b.skull(math.radians(a), h, .007) for a in range(-50, 51, 10)] for h in (-.012, .012)]
    b.grid(r, VISOR, hx("b48a3a"), HEAD, e, 4, closed=False, at=2)
    satchel(b, hx("7a5a34"), 5 if woman else 6)
    return b


def satchel(b, color=HIDE, opt=5, side=-1):
    x = side * (.215 * b.w)
    b.box((x, .02, .90), (.085, .26, .19), LEATHER, color, opt=opt, at=1, bevel=.015)
    sash(b, LEATHER, tuple(v * .8 for v in color), .034, opt, -side)


def green(d, woman=False):
    """They keep the machines thinking inside the law: a quilted vest full of tools, a glass over one eye."""
    b = body("green", "Green", d, woman)
    plain(b)
    if woman:
        bob(b, 1, -.07), tail(b, 2), shaggy(b, 3)
    else:
        shaggy(b, 1), crop(b, 2, .008), swept(b, 3)
    trousers(b, SECOND, tone(1), .020)
    b.boots(.20, LEATHER, hx("22241f"), .014)
    shirt(b, SECOND, tone(.8), .010)
    b.trunk(1.0, 1.485, CLOTH, tone(1), .032, 16, 8)
    for z in (1.10, 1.20, 1.30):
        b.trunk(z, z + .012, CLOTH, tone(.55), .036, 16, 2, at=2)
    b.collar(1.485, .070, CLOTH, tone(.9), .026, 40, .010)
    pouches(b, hx("3a4030"), 1.0, (50, -50, 120, -120))
    belt(b, hx("20241c"), 1.0, .05, .036, STEEL)
    for s in (1, -1):
        x, y = b.waist(1.33, math.radians(28 * s), .040)
        b.box((x, y, 1.33), (.075, .020, .075), CLOTH, tone(.8), turn=28 * s, at=2)
    e = (b.color + .5) / 16
    x, y, z = b.skull(math.radians(-22), 0, .016)
    b.box((x, y, z), (.040, .005, .030), GLOW, hx("6cff9a"), HEAD, e, 4, at=2)
    b.box((x - .028, y + .035, z), (.010, .075, .014), LEATHER, DARK, HEAD, e, 4, at=2)
    b.arms(.95, 1.03, LEATHER, DARK, .016, rows=2, at=2, sides=(1,))
    slate(b, 5)
    return b


def violet(d, woman=False):
    """Artists: asymmetrical drapes, one bare arm, dyed hair."""
    b = body("violet", "Violet", d, woman)
    plain(b)
    if woman:
        long(b, 1, 1.24), bun(b, 2, 1.80, .03, .055), bob(b, 3, -.05, .026)
    else:
        swept(b, 1, .034), tail(b, 2, 1.44), shaggy(b, 3)
    trousers(b, SECOND, tone(1), .008 if woman else .014, .16)
    b.boots(.22, LEATHER, hx("3a2440"), .012)
    b.trunk(.985, 1.50, CLOTH, tone(1), .014)
    b.arms(.905, 1.474, CLOTH, tone(1), .016, sides=(1,), flare=.050, caps=(False, True))
    b.arms(.905, 1.474, SKIN, b.skin, 0, sides=(-1,))
    b.arms(1.24, 1.29, METAL, hx("c9a0e0"), .008, rows=2, at=2, sides=(-1,))
    if woman:
        b.skirt(.10, 1.04, .16, CLOTH, tone(.9), 7, .18, .018, dip=-.16)
        b.skirt(.44, 1.0, .15, SILK, tone(.62), 7, .16, .028, dip=.12, at=1)
    else:
        b.skirt(.60, 1.04, .08, CLOTH, tone(.9), 6, .16, .020, dip=.14)
    sash(b, SILK, hx("e0a83c"), .024, side=1)
    b.collar(1.480, .05, SILK, tone(.7), .020, 70, .016)
    belt(b, hx("3a2440"), 1.02, .06, .026, hx("c9a0e0"))
    return b


# ---------------------------------------------------------------- Oranges, Browns, Pinks

def orange(d, woman=False):
    """Mechanics: overalls, thick gloves, a belt that sags with tools."""
    b = body("orange", "Orange", d, woman)
    plain(b, sigil=True)
    if woman:
        bun(b, 1), shaggy(b, 2)
    else:
        crop(b, 1, .010), shaggy(b, 2)
        beard(b, 5, .03)
    cap_(b, hx("6a4a2c"), opt=3)
    b.legs(.10, .95, CLOTH, tone(1), .020, flare=.014)
    b.trunk(.755, 1.06, CLOTH, tone(1), .020, caps=(True, False))
    b.boots(.26, LEATHER, hx("2a2320"), .022, 1.12)
    b.trunk(1.02, 1.525, SECOND, tone(1), .012)
    b.arms(1.10, 1.474, SECOND, tone(1), .014, rows=6)
    b.arms(.905, 1.13, SKIN, b.skin, 0, rows=5)
    b.panel(1.03, 1.36, -38, 38, CLOTH, tone(1), .024, 7, 5, wide=lambda t: 1 - .25 * t)
    for s in (1, -1):
        b.panel(1.34, 1.50, s * 26 - 5, s * 26 + 5, CLOTH, tone(.8), .024, 2, 4, at=1)
        b.panel(1.06, 1.50, 180 + s * 24 - 5, 180 + s * 24 + 5, CLOTH, tone(.8), .024, 2, 5, at=1)
        b.box((s * .105, -.092, .47), (.10, .020, .12), LEATHER, HIDE, LEG_L if s > 0 else LEG_R, at=2)
    belt(b, HIDE, .985, .055, .034, STEEL)
    pouches(b, HIDE, .97, (75, -60, 130))
    x, y = b.waist(.96, math.radians(-88), .050)
    b.tube([(x, y, .78, .012), (x, y, 1.0, .012)], METAL, STEEL, n=5, at=2)
    b.box((x, y, .77), (.030, .060, .030), METAL, STEEL, at=2)
    goggles(b, 6)
    return b


def docker(d, woman=False):
    """Works at cranes and ships: a padded suit with reflecting bands, a hard hat."""
    b = body("docker", "Orange", d, woman)
    plain(b, kind=LEATHER, color=hx("5a4630"), fist=False)
    crop(b, 0, .008, .05, .0)
    hard_hat(b, hx("d8a030"), lamp=False)
    b.legs(.10, .95, CLOTH, tone(1), .026, flare=.010)
    b.trunk(.755, 1.525, CLOTH, tone(1), .026, caps=(True, False))
    b.arms(.93, 1.474, CLOTH, tone(1), .022)
    b.boots(.24, LEATHER, hx("231f1c"), .026, 1.15)
    band = hx("e8e0b0")
    b.legs(.30, .345, PLAIN, band, .031, rows=2, at=1)
    b.arms(1.05, 1.09, PLAIN, band, .027, rows=2, at=1)
    b.trunk(1.09, 1.135, PLAIN, band, .031, 16, 2, at=1)
    for s in (1, -1):
        b.panel(1.12, 1.50, s * 32 - 6, s * 32 + 6, PLAIN, band, .031, 2, 5, at=1)
        b.panel(1.12, 1.50, 180 + s * 30 - 6, 180 + s * 30 + 6, PLAIN, band, .031, 2, 5, at=1)
    b.collar(1.480, .055, CLOTH, tone(.7), .028, 30, .008)
    belt(b, COAL, 1.0, .05, .034, STEEL)
    b.box((.10, -.170, 1.36), (.050, .032, .080), LEATHER, DARK, at=2)
    return b


def brown(d, woman=False):
    """Servants and porters: a wrapped smock, an apron, a cloth over the hair."""
    b = body("brown", "Brown", d, woman)
    plain(b)
    if woman:
        scarf_head(b, SECOND, tone(1), 1), bun(b, 2, 1.70, .105), bob(b, 3, -.06)
    else:
        crop(b, 1), shaggy(b, 2)
        cap_(b, hx("5a4632"), peak=False, opt=3)
        beard(b, 5, .04)
    if woman:
        b.legs(.08, .95, PLAIN, hx("2e241c"), .004, at=1)
        b.skirt(.14, 1.0, .125, SECOND, tone(1), 8, .13, .014)
    else:
        trousers(b, SECOND, tone(1), .020, .14, .016)
        b.skirt(.66, 1.0, .045, CLOTH, tone(.9), 6, .10, .020, 120)
    shoes(b, hx("33241a"))
    b.trunk(.99, 1.51, CLOTH, tone(1), .016)
    b.arms(1.08, 1.474, CLOTH, tone(1), .018, rows=7, flare=.016)
    b.arms(.905, 1.12, SKIN, b.skin, 0, rows=5)
    b.panel(1.00, 1.50, -14, 14, SECOND, tone(.8), .020, 3, 6, at=1, wide=lambda t: .2 + 1.2 * t)
    b.panel(.93, 1.05, -58, 58, PLAIN, LINEN, .034, 9, 2, at=1)
    out = [[(x * (1 + .10 * t), y - .080 * t - .012, .95 - .42 * t) for x, y in [b.waist(.95, math.radians(a), .034) for a in range(-52, 53, 13)]] for t in (1, .5, 0)]
    b.grid(out, PLAIN, LINEN, SKIRT, .5, closed=False, at=1)
    belt(b, hx("5a4028"), 1.03, .035, .032, None, PLAIN)
    return b


def basket(b, opt=6):
    """On the back, with straps."""
    b.tube([(0, .24, 1.02, .13, .10), (0, .25, 1.20, .15, .12), (0, .26, 1.44, .17, .13)], PLAIN, CANVAS, n=8, opt=opt, at=1)


def pink(d, woman=True):
    """Bred to please the eye. Fully and finely dressed: a high neck, long sleeves, soft folds."""
    b = body("pink", "Pink", d, woman)
    plain(b)
    if woman:
        long(b, 1, 1.18, .075), bun(b, 2, 1.74, .10, .048), tail(b, 3, 1.22, 8)
    else:
        swept(b, 1, .024), bob(b, 2, -.085, .016), tail(b, 3, 1.42)
    if woman:
        gown(b, SILK, tone(1), .19, False)
        b.arms(.905, 1.474, SILK, tone(1), .006, flare=.050, caps=(False, True))
        b.skirt(.30, 1.02, .13, SILK, tone(.80), 6, .16, .022, 40, at=1)
        shoes(b, hx("c79aa0"))
    else:
        trousers(b, SECOND, tone(1), .020, .10, .012)
        shoes(b, hx("6a4a50"))
        b.trunk(.99, 1.525, SILK, tone(1), .012)
        b.arms(.915, 1.474, SILK, tone(1), .010, flare=.026)
        b.skirt(.62, 1.05, .06, SILK, tone(.92), 6, .12, .020, 20)
    b.collar(1.487, .062, SILK, tone(1), .010, 0, .006)
    b.trunk(1.05, 1.10, PLAIN, hx("8a5a64"), .018, 16, 2, at=1)
    b.panel(1.435, 1.452, -50, 50, METAL, hx("d8a890"), .015, 9, 2, at=2)
    b.panel(1.385, 1.44, -5, 5, METAL, hx("d8a890"), .015, 3, 2, at=2)
    return b


# ---------------------------------------------------------------- Grays and their like

def trooper(d, woman=False):
    """A soldier in dark gear: soft armor with hard plates, a visor, the number of the legion on the breast and the arm."""
    b = body("trooper", "Gray", d, woman)
    G, H = hx("3a3e45"), hx("24272c")
    b.face()
    b.neck(kind=PLAIN, color=H)
    helmet(b, hx("474c54"), hx("0a1a1f"), None, .024, LEATHER)
    e = (b.color + .5) / 16
    for s in (1, -1):
        x, y, z = b.skull(math.radians(94 * s), -.02, .026)
        b.box((x, y, z), (.020, .055, .070), LEATHER, H, HEAD, e, at=2)
    x, y, z = b.skull(0, -.082, .026)
    b.box((x, y - .004, z), (.075, .040, .045), LEATHER, H, HEAD, e, at=1, bevel=.010)
    b.legs(.10, .95, PLAIN, H, .016)
    b.trunk(.755, 1.10, PLAIN, H, .016, caps=(True, False))
    b.boots(.34, LEATHER, hx("17181b"), .020, 1.10)
    for s in (1, -1):
        l = LEG_L if s > 0 else LEG_R
        b.box((s * .100, -.082, .50), (.115, .040, .13), LEATHER, G, l, at=1, bevel=.014)
        b.box((s * .178 * b.w ** .5, .0, .76), (.055, .13, .17), LEATHER, H, l, at=2, bevel=.012)
    b.trunk(1.02, 1.525, PLAIN, H, .014)
    b.arms(.92, 1.474, PLAIN, H, .013)
    b.arms(.94, 1.10, LEATHER, G, .020, rows=3, at=1)
    b.trunk(1.13, 1.47, LEATHER, G, .036, 16, 6, caps=(True, True))
    b.panel(1.17, 1.42, -40, 40, OWNER, tone(.75), .043, 7, 4, wide=lambda t: .8 + .3 * t)
    b.box((0, .165, 1.28), (.24 * b.w, .085, .30), LEATHER, H, at=1, bevel=.018)
    shoulders(b, LEATHER, G, 1.0, None, .012, 1)
    for s in (1, -1):
        b.ball((s * (b.shoulder * b.w + .016), 0, 1.40), (.088, .102, .05), OWNER, tone(.8), ARM_L if s > 0 else ARM_R, 10, 2, b.shoulder * b.w, low=-.3, high=.05, at=1)
    b.hands(LEATHER, hx("1d1e21"))
    belt(b, H, 1.0, .06, .030, None)
    pouches(b, H, 1.0, (30, -30, 62, -62, 110, -110))
    numeral(b, 7)
    rifle(b)
    return b


STROKES = {"I": [(0, 0, 0, 1)], "V": [(-.35, 1, 0, 0), (.35, 1, 0, 0)], "X": [(-.35, 0, .35, 1), (.35, 0, -.35, 1)]}


def numeral(b, n, z=1.30, size=.075, grow=.048):
    """The number of the legion in white strokes."""
    text = {7: "VII", 9: "IX", 13: "XIII"}[n]
    wide = [.55 if c == "I" else 1.0 for c in text]
    x = -sum(wide) / 2 * size * .75
    for c, w in zip(text, wide):
        x += w * size * .375
        for a, z0, e, z1 in STROKES[c]:
            q = []
            for u, v in ((a, z0), (e, z1)):
                px = x + u * size * .75
                for g in (-.006, .006):
                    k = math.asin(max(-.95, min(.95, (px + g) / (.20 * b.w))))
                    q.append((px + g, b.waist(z + v * size, k, grow)[1], z + v * size))
            r = [q[:2], q[2:]] if z1 > z0 else [q[2:], q[:2]]
            b.grid(r, PLAIN, WHITE, closed=False, at=2)
        x += w * size * .375


def guard(d, woman=False):
    """Watches a mine: no helmet, a patched coat, a stubbly face, a gun as old as the job."""
    b = body("guard", "Gray", d, woman, .97, 1.06)
    plain(b)
    crop(b, 1, .007, .064, .02), crop(b, 2, .005, .092, .01, -.09)
    cap_(b, hx("4c4a44"), opt=3)
    beard(b, 5, .015)
    trousers(b, PLAIN, hx("45433c"), .022, .20, .010)
    b.boots(.32, LEATHER, hx("2a2420"), .022, 1.10)
    b.trunk(.94, 1.525, PLAIN, hx("6a675c"), .012)
    b.trunk(.95, 1.48, CLOTH, tone(1), .028)
    b.panel(.97, 1.49, -11, 11, PLAIN, hx("6a675c"), .0305, 3, 7, at=1, wide=lambda t: .3 + 1.3 * t)
    b.skirt(.70, .98, .035, CLOTH, tone(.85), 5, .10, .030, 18)
    b.arms(.93, 1.474, CLOTH, tone(1), .020, flare=.010)
    b.collar(1.478, .060, CLOTH, tone(.75), .030, 60, .020)
    b.panel(1.12, 1.24, 40, 72, CLOTH, tone(.5), .032, 3, 2, at=2)
    b.panel(1.02, 1.12, -150, -120, PLAIN, hx("5a4a38"), .032, 3, 2, at=2)
    belt(b, HIDE, 1.0, .055, .036, STEEL)
    pouches(b, HIDE, 1.0, (60, -45))
    f = b.shoulder * b.w
    b.arms(1.28, 1.35, OWNER, tone(.8), .025, rows=2, at=1, sides=(1,))
    rifle(b, hx("4a3a2a"))
    return b


def palace_guard(d):
    """The guard of the highest hall: a long aubergine coat under black lacquer, a tall closed helm with a fan, a pale ring on the breast."""
    b = body("palace_guard", "Gray", d, False, 1.10, 1.06)
    V, L = hx("4d2466"), hx("25222e")
    b.face()
    b.neck(kind=PLAIN, color=L)
    helmet(b, L, hx("c9b8f0"), SILVERY, .024, LEATHER, True)
    crest(b, hx("5a2a78"))
    b.legs(.10, .95, PLAIN, L, .014)
    boots_tall(b, L)
    b.trunk(.94, 1.525, PLAIN, V, .020)
    b.skirt(.16, 1.0, .12, PLAIN, V, 6, .12, .026, 34)
    b.arms(.92, 1.474, PLAIN, V, .014)
    b.arms(.93, 1.10, LEATHER, L, .021, rows=4, at=1)
    b.trunk(1.14, 1.49, LEATHER, L, .036, 18, 6, caps=(True, True))
    b.collar(1.482, .080, LEATHER, L, .032, 0, .014)
    shoulders(b, LEATHER, L, 1.12, SILVERY, .014, 2)
    # the pale ring: our own badge of the guard
    out = []
    for r in (.052, .036):
        ring = []
        for j in range(17):
            a = j * TAU / 16
            px = r * math.sin(a)
            ring.append((px, b.waist(1.33, math.asin(px / (.2 * b.w)), .044)[1], 1.33 + r * math.cos(a)))
        out.append(ring)
    b.grid(out, METAL, SILVERY, closed=False, at=1)
    b.cape(.20, 1.47, .16, .30, PLAIN, hx("35194a"), 4)
    belt(b, L, 1.02, .06, .034, SILVERY)
    b.hands(LEATHER, L, fist=True)
    glaive(b, hx("dfe6ee"), hx("1c1822"))
    return b


# ---------------------------------------------------------------- the giants

def ink(b, a0, a1, h0, h1, wide=.005, n=5, color=hx("27424f")):
    """A line drawn on the skin of the face."""
    e = (b.color + .5) / 16
    rows = [[b.skull(math.radians(a0 + (a1 - a0) * i / (n - 1)), h0 + (h1 - h0) * i / (n - 1) + g, .0016) for i in range(n)] for g in (-wide / 2, wide / 2)]
    b.grid(rows if a1 > a0 else [r[::-1] for r in rows], PLAIN, color, HEAD, e, closed=False, at=2)


def tattoos(b):
    for s in (1, -1):
        ink(b, s * 40, s * 75, .030, .005), ink(b, s * 38, s * 72, -.018, -.045), ink(b, s * 42, s * 66, -.034, -.066)
    ink(b, -10, 10, .046, .046, .006)
    f = b.shoulder * b.w
    for s in (1, -1):
        for z in (1.00, 1.05, 1.09, 1.21, 1.27, 1.31):
            b.arms(z, z + .013, PLAIN, hx("4a5a62"), .0025, rows=2, at=2, sides=(s,), n=10)


def giant(d, woman=False):
    """Furs, bare tattooed arms, a heavy blade on a pole."""
    b = body("giant", "Obsidian", d, woman)
    F, G = hx("6a5b4c"), hx("8d7f6d")
    b.face()
    b.neck()
    b.hands(fist=True)
    braids(b, 1, True, 1.16, True, BRASS)
    braids(b, 2, True, 1.24, False, BRASS)
    tail(b, 3, 1.20, 9)
    if not woman:
        beard(b, 5, .10)
    tattoos(b)
    trousers(b, LEATHER, hx("2e2722"), .016)
    b.boots(.40, PLAIN, hx("3a3028"), .034, 1.10)
    for z in (.16, .25, .34):
        b.legs(z, z + .022, LEATHER, HIDE, .040, rows=2, at=2)
    b.trunk(.95, 1.50, LEATHER, hx("3b2f28"), .018)
    b.arms(.905, 1.474, SKIN, b.skin, .002)
    b.arms(.93, 1.09, LEATHER, hx("2c241f"), .012, rows=3, at=1)
    b.skirt(.52, 1.02, .085, PLAIN, F, 9, .22, .024, 30)
    belt(b, hx("241d19"), 1.0, .09, .034, hx("b9c2ca"))
    # the fur lies over the shoulders in two ragged layers
    rnd = b.rnd
    for z0, z1, g, c in ((1.33, 1.52, .062, F), (1.42, 1.56, .050, G)):
        wob = [rnd.uniform(-.030, .030) for _ in range(20)]
        rows = []
        for t, q in ((0, .7), (.35, 1.2), (.7, .95), (1, .25)):
            rows.append([(lambda p: (p[0] * (1.12 + .10 * (1 - t)), p[1], z0 + (z1 - z0) * t + wob[j] * (1 - t)))(b.waist(min(1.50, z0 + (z1 - z0) * t), j * TAU / 20, g * q + .01)) for j in range(20)])
        b.grid(rows, PLAIN, lambda i, j, c=c: tuple(v * (.75 + .5 * ((i + j) % 2)) for v in c), at=0, crease=30, caps=(False, False))
    glaive(b)
    return b


def giant_guard(d, helm=True, woman=False):
    """The same people in the service of others: black lacquered plates, a helm like a pale bony mask."""
    b = body("giant_guard", "Obsidian", d, woman, 1.0, .98)
    L, M = hx("30303a"), hx("4a4a56")
    b.face()
    b.neck(kind=SKIN)
    if helm:
        helmet(b, BONE, None, None, .022, PLAIN)
        e = (b.color + .5) / 16
        # the mask: a heavy brow, two dark hollows, a ridge of teeth and two short horns that lie back
        for s in (1, -1):
            r = [[b.skull(math.radians(s * a), h, .0245) for a in ((9, 22, 36, 44) if s > 0 else (44, 36, 22, 9))] for h in (-.026, -.010, .012)]
            b.grid(r, PLAIN, hx("0b0a0c"), HEAD, e, closed=False, at=1)
            r = [[b.skull(math.radians(s * a), h, g) for a in ((4, 22, 40, 56) if s > 0 else (56, 40, 22, 4))] for h, g in ((.014, .026), (.022, .042), (.040, .026))]
            b.grid(r, PLAIN, tuple(v * .92 for v in BONE), HEAD, e, closed=False, at=1)
            x, y, z = b.skull(math.radians(s * 80), .060, .012)
            b.tube([(x, y, z, .024), (x + s * .055, y + .040, z + .030, .019), (x + s * .075, y + .115, z + .050, .010), (x + s * .062, y + .175, z + .040, .003)], PLAIN, tuple(v * .8 for v in BONE), HEAD, 6, e, at=0)
        for a in range(-30, 31, 12):
            x, y, z = b.skull(math.radians(a), -.082, .026)
            b.box((x, y, z), (.012, .012, .034), PLAIN, BONE, HEAD, e, at=2, turn=a)
        b.strands([(0, .10, 1.60, .040, .030), (0, .15, 1.48, .036, .026), (0, .17, 1.18, .016, .012)], knots=8)
    else:
        braids(b, 1, False, 1.18, True), braids(b, 2, True, 1.22), tail(b, 3, 1.16, 9)
        tattoos(b)
    b.legs(.10, .95, PLAIN, L, .014)
    b.legs(.58, .86, LEATHER, M, .028, rows=4, at=1)
    b.legs(.12, .45, LEATHER, M, .026, rows=4)
    b.boots(.12, LEATHER, L, .020, 1.10)
    b.trunk(.755, 1.12, PLAIN, L, .016, caps=(True, False))
    for i, g in enumerate((.026, .033, .040, .046)):
        b.trunk(1.04 + .095 * i, 1.16 + .095 * i, LEATHER, M if i % 2 else L, g, 16, 3, at=0 if i in (1, 3) else 1, caps=(True, True))
    b.skirt(.56, 1.05, .075, OWNER, tone(.55), 6, .10, .030, 50, rows=5)
    b.trunk(1.43, 1.53, LEATHER, L, .024)
    b.collar(1.480, .070, LEATHER, L, .034, 0, .016)
    b.arms(.92, 1.46, PLAIN, L, .010)
    b.arms(.93, 1.11, LEATHER, M, .022, rows=3, at=1)
    shoulders(b, LEATHER, M, 1.22, BONE, .018, 3)
    b.hands(LEATHER, L, fist=True)
    belt(b, L, 1.0, .08, .044, BONE)
    glaive(b)
    return b


# ---------------------------------------------------------------- Reds

def red_hair_man(b, cap=True):
    shaggy(b, 1), crop(b, 2, .012, .054, .0)
    if cap:
        cap_(b, hx("4a3c32"), opt=3)
    else:
        swept(b, 3, .018)
    beard(b, 5, .035)


def red_hair_woman(b):
    long(b, 1, 1.28, .080), braids(b, 2, True, 1.26), bun(b, 3, 1.72, .10)


def miner(d, woman=False):
    """From the deep: a sealed heat suit with hoses, a frame on the back, a helmet with a lamp."""
    b = body("miner", "Red", d, woman)
    plain(b, kind=LEATHER, color=hx("2c2724"))
    crop(b, 0, .010, .05, .0)
    hard_hat(b, hx("8a8378"), 1), hard_hat(b, hx("a8642c"), 2)
    goggles(b, 3, .046)
    shaggy(b, 3)
    b.legs(.10, .95, CLOTH, tone(1), .024, flare=.006)
    b.trunk(.755, 1.525, CLOTH, tone(1), .024, caps=(True, False))
    b.arms(.93, 1.474, CLOTH, tone(1), .020)
    b.boots(.36, LEATHER, hx("26211e"), .030, 1.18)
    R = hx("1f1c1b")
    for z in (.55, .72):
        b.legs(z, z + .03, LEATHER, R, .030, rows=2, at=2)
    for z in (1.02, 1.22, 1.33):
        b.arms(z, z + .026, LEATHER, R, .026, rows=2, at=2)
    b.collar(1.470, .085, LEATHER, R, .034, 0, .018)
    b.trunk(1.16, 1.42, LEATHER, hx("4a4038"), .038, 16, 5, caps=(True, True))
    b.box((0, .175, 1.24), (.25, .10, .38), METAL, hx("5a544c"), at=0, bevel=.02)
    for s in (1, -1):
        b.tube([(s * .070, .235, 1.10, .036), (s * .070, .235, 1.40, .036), (s * .070, .230, 1.43, .015)], METAL, hx("8a5a34"), n=8, at=2)
        b.tube([(s * .09, .20, 1.42, .013), (s * .16, .10, 1.50, .013), (s * .12, -.10, 1.44, .013), (s * .07, -.165, 1.34, .013)], LEATHER, R, n=5, at=2)
        b.box((s * .10, -.105, .49), (.11, .030, .14), LEATHER, R, LEG_L if s > 0 else LEG_R, at=2)
    b.box((0, -.185, 1.30), (.060, .024, .050), GLOW, AMBER, at=1)
    belt(b, HIDE, 1.0, .06, .034, STEEL)
    pouches(b, HIDE, 1.0, (60, -60))
    return b


def red_man(d):
    """Off work: a collarless shirt with rolled sleeves, braces, trousers that were patched often."""
    b = body("red_man", "Red", d)
    plain(b)
    red_hair_man(b)
    trousers(b, SECOND, tone(1), .020, .12, .012)
    b.boots(.24, LEATHER, hx("2c221c"), .020, 1.08)
    b.trunk(.95, 1.51, CLOTH, tone(1), .016)
    b.arms(1.14, 1.474, CLOTH, tone(1), .018, rows=6)
    b.arms(1.12, 1.17, CLOTH, tone(.8), .024, rows=2, at=1)
    b.arms(.905, 1.15, SKIN, b.skin, 0, rows=5)
    for s in (1, -1):
        b.panel(1.0, 1.50, s * 28 - 4, s * 28 + 4, LEATHER, HIDE, .021, 2, 6, at=1)
        b.panel(1.0, 1.50, 180 + s * 26 - 4, 180 + s * 26 + 4, LEATHER, HIDE, .021, 2, 6, at=1)
    belt(b, HIDE, .985, .045, .028, STEEL)
    b.collar(1.478, .035, SECOND, tone(1.0), .024, 0, .010, 4)
    b.legs(.42, .52, SECOND, tone(.6), .026, rows=2, at=2, sides=(1,))
    return b


def red_woman(d, dance=True):
    """Dressed for the dance: three skirts over each other in rust, ember and wine, a laced bodice."""
    b = body("red_woman", "Red", d, True)
    plain(b)
    red_hair_woman(b)
    b.boots(.22, LEATHER, hx("30221b"), .014)
    b.legs(.08, .95, SKIN, b.skin, .002, at=1)
    b.skirt(.10, 1.01, .23, PLAIN, hx("4c1410"), 9, .14, .012, sway=1.0)
    b.skirt(.30, 1.02, .215, PLAIN, hx("7c2615"), 9, .14, .030, at=1, dip=.02)
    b.skirt(.52, 1.03, .185, PLAIN, hx("a04622"), 9, .14, .044, at=0, dip=-.03)
    b.trunk(1.0, 1.36, SECOND, tone(1), .016)
    b.trunk(1.30, 1.50, PLAIN, hx("cbb898"), .010, 16, 4)
    b.arms(1.12, 1.474, PLAIN, hx("cbb898"), .016, rows=6, flare=.020)
    b.arms(.905, 1.15, SKIN, b.skin, 0, rows=5)
    for z in (1.10, 1.16, 1.22):
        b.panel(z, z + .010, -12, 12, LEATHER, hx("d8c49a"), .021, 3, 2, at=2)
    b.trunk(1.01, 1.06, LEATHER, HIDE, .024, 16, 2, at=1)
    return b


def red_wife(d):
    """At work in the weaving halls and on the markets: a long plain dress, a shawl, a bundle."""
    b = body("red_wife", "Red", d, True, .99, 1.06)
    plain(b)
    scarf_head(b, SECOND, tone(1), 1), bun(b, 2, 1.71, .10), braids(b, 3, False, 1.24)
    shoes(b, hx("2e221b"))
    b.legs(.08, .95, PLAIN, hx("2c241e"), .004, at=1)
    b.skirt(.13, 1.0, .12, CLOTH, tone(.92), 8, .15, .016)
    b.trunk(.96, 1.50, CLOTH, tone(1), .016)
    b.arms(1.02, 1.474, CLOTH, tone(1), .016, rows=7, flare=.012)
    b.arms(.905, 1.06, SKIN, b.skin, 0, rows=4)
    rows = [[(lambda p: (p[0] * 1.10, p[1], z - .10 * math.cos(j * TAU / 18) ** 2))(b.waist(min(z, 1.50), j * TAU / 18, g)) for j in range(18)] for z, g in ((1.24, .045), (1.36, .050), (1.48, .030), (1.55, .022))]
    b.grid(rows, SECOND, lambda i, j: tone(1 if (i + j) % 2 else .8), at=1, caps=(False, False), opt=5)
    out = [[(x * (1 + .08 * t), y - .05 * t, .97 - .46 * t) for x, y in [b.waist(.95, math.radians(a), .034) for a in range(-48, 49, 12)]] for t in (1, .5, 0)]
    b.grid(out, PLAIN, hx("a59882"), SKIRT, .5, 4, closed=False, at=1)
    belt(b, HIDE, 1.01, .035, .026, None)
    return b


def child(d, girl=False, color="Red"):
    """Large head, short limbs, hand-me-downs."""
    b = body("child", color, d, girl, (1.18 if not girl else 1.12) / BREED[color][1 if girl else 0], .92, 1.24)
    b.table = WOMAN if False else MAN
    b.woman = False
    b.shoulder = .178
    b.thick = .84
    plain(b)
    if girl:
        tail(b, 1, 1.42, 6), bob(b, 2, -.08), braids(b, 3, True, 1.36)
        b.legs(.08, .95, SKIN, b.skin, .002)
        b.skirt(.36, 1.04, .14, CLOTH, tone(1), 7, .15, .014)
        b.trunk(1.0, 1.51, CLOTH, tone(1), .014)
        b.arms(1.18, 1.474, CLOTH, tone(1), .016, rows=5, flare=.014)
        b.arms(.905, 1.20, SKIN, b.skin, 0, rows=5)
        b.trunk(1.03, 1.08, SECOND, tone(1), .022, 16, 2, at=1)
    else:
        shaggy(b, 1), crop(b, 2, .012), cap_(b, hx("4a3c32"), opt=3)
        trousers(b, SECOND, tone(1), .024, .20, .016)
        b.legs(.08, .24, SKIN, b.skin, .002, rows=3)
        b.trunk(.90, 1.51, CLOTH, tone(1), .022)
        b.arms(1.06, 1.474, CLOTH, tone(1), .020, rows=6, flare=.012)
        b.arms(.905, 1.10, SKIN, b.skin, 0, rows=4)
    b.boots(.14, LEATHER, hx("33261e"), .016)
    return b


# ---------------------------------------------------------------- things that people carry

def crate(d):
    b = Figure("load_crate", "Brown", d)
    b.box((0, -.40, 1.06), (.44, .32, .30), PLAIN, hx("9a7648"), at=0, bevel=.012)
    for x in (-.15, .15):
        b.box((x, -.40, 1.06), (.05, .335, .315), PLAIN, hx("6a4c2c"), at=1)
    return b


def seat(d):
    """A bench for one."""
    b = Figure("bench_seat", "Gray", d)
    b.box((0, .06, .44), (.62, .42, .07), PLAIN, hx("6d675e"), at=0)
    for x in (-.24, .24):
        b.box((x, .06, .20), (.06, .36, .41), PLAIN, hx("4a463f"), at=1)
    return b


def console(d):
    """A stand with levers and a lit panel, for whoever works a machine."""
    b = Figure("console", "Gray", d)
    b.box((0, -.52, .48), (.62, .30, .96), METAL, hx("5c6066"), at=0, bevel=.02)
    b.box((0, -.50, .99), (.66, .38, .06), LEATHER, DARK, at=0, tilt=22)
    b.box((0, -.485, 1.028), (.50, .24, .012), GLOW, AMBER, at=1, tilt=22)
    for x in (-.24, .24):
        b.tube([(x, -.42, 1.0, .010), (x, -.36, 1.14, .010), (x, -.355, 1.16, .020)], METAL, STEEL, n=5, at=2)
    return b


def crowd(d):
    return red_man(0)


T, F_ = True, False
MODELS = dict(
    gold_officer=gold_officer, gold_officer_f=lambda d: gold_officer(d, T), gold_knight=gold_knight, gold_knight_f=lambda d: gold_knight(d, T), gold_knight_helm=lambda d: gold_knight(d, F_, T), gold_lord=gold_lord, gold_lady=gold_lady,
    silver_m=silver, silver_f=lambda d: silver(d, T), copper_m=copper, copper_f=lambda d: copper(d, T), white_m=white, white_f=lambda d: white(d, T),
    blue_m=blue, blue_f=lambda d: blue(d, T), yellow_m=yellow, yellow_f=lambda d: yellow(d, T), green_m=green, green_f=lambda d: green(d, T), violet_m=violet, violet_f=lambda d: violet(d, T),
    orange_m=orange, orange_f=lambda d: orange(d, T), docker_m=docker, docker_f=lambda d: docker(d, T), brown_m=brown, brown_f=lambda d: brown(d, T), pink_m=lambda d: pink(d, F_), pink_f=pink,
    trooper=trooper, trooper_f=lambda d: trooper(d, T), mine_guard=guard, palace_guard=palace_guard,
    giant_m=giant, giant_f=lambda d: giant(d, T), giant_helm=giant_guard, giant_black=lambda d: giant_guard(d, F_),
    miner_m=miner, miner_f=lambda d: miner(d, T), red_man=red_man, red_woman=red_woman, red_wife=red_wife, child_m=child, child_f=lambda d: child(d, T),
    load_crate=crate, bench_seat=seat, console=console,
)


def save(group, makers, path=None):
    """Writes assets/city/people.glb with every form of everybody, and gives the rows for kit.json."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rows = []
    for name, make in makers.items():
        for d, end in ((2, ""), (1, "_mid"), (0, "_far")):
            b = make(d)
            b.name = name + end
            ob = b.build()
            p = [v.co for v in ob.data.vertices]
            size = [round((max(v[i] for v in p) - min(v[i] for v in p)), 2) for i in (0, 2, 1)]
            rows.append(dict(name=b.name, size=size, tris=b.count(), mats=["figure"], owner=any(OWNER in q[2] for q in b.parts)))
    path = path or os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "city", group + ".glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_yup=True, export_apply=False, export_normals=True, export_tangents=False, export_texcoords=True, export_vertex_color="ACTIVE",
                              export_all_vertex_colors=False, export_materials="EXPORT", export_animations=False, export_skins=False, export_morph=False, export_lights=False, export_cameras=False)
    print(f"{group}: {len(rows)} meshes, {sum(r['tris'] for r in rows)} triangles, {os.path.getsize(path) / 1e6:.1f} MB")
    return rows
