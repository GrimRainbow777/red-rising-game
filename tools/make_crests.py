"""Draws the crests of the six Houses, the Society and the Rising as SVG and renders them.

usage: python make_crests.py [NAME ...]      (needs rsvg-convert)

Writes tools/crests/NAME.svg, NAME_mark.svg and NAME_small.svg, and from them assets/crests/NAME.png (color, on its shield), NAME_mark.png
(the charge alone in white, for hulls, flags and armor) and NAME_small.png (a plainer charge for 12 to 40 pixels). Every charge is
drawn once, in named tones. The mark is the same drawing with each tone turned into either paint or gap, used as a mask.
"""
import math, pathlib, subprocess, sys

HERE = pathlib.Path(__file__).parent; SRC = HERE / "crests"; OUT = HERE.parent / "assets" / "crests"


# ---------------------------------------------------------------- pen

def curve(text, close=True):
    """A smooth outline through points written as "x,y x,y". A point with "!" is a sharp corner."""
    pts = [(tuple(map(float, p.rstrip("!").split(","))), p.endswith("!")) for p in text.split()]; n = len(pts)
    d = f"M{pts[0][0][0]:.1f},{pts[0][0][1]:.1f}"
    for i in range(n if close else n - 1):
        (b, bc), (c, cc) = pts[i], pts[(i + 1) % n]; a = pts[i - 1][0] if (close or i) and not bc else b; e = pts[(i + 2) % n][0] if (close or i + 2 < n) and not cc else c
        d += f" C{b[0] + (c[0] - a[0]) / 6:.1f},{b[1] + (c[1] - a[1]) / 6:.1f} {c[0] - (e[0] - b[0]) / 6:.1f},{c[1] - (e[1] - b[1]) / 6:.1f} {c[0]:.1f},{c[1]:.1f}"
    return d + (" Z" if close else "")
def poly(*pts): return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + " Z"
def circle(x, y, r): return f"M{x - r:.1f},{y:.1f} a{r:.1f},{r:.1f} 0 1 0 {2 * r:.1f},0 a{r:.1f},{r:.1f} 0 1 0 {-2 * r:.1f},0 Z"
def polar(r, deg, x=0., y=0.): return x + r * math.cos(math.radians(deg)), y + r * math.sin(math.radians(deg))
def bezier(p, t):
    """A point of a Bezier curve of any degree, and the direction there."""
    q = list(p)
    while len(q) > 2: q = [((1 - t) * a[0] + t * b[0], (1 - t) * a[1] + t * b[1]) for a, b in zip(q, q[1:])]
    dx, dy = q[1][0] - q[0][0], q[1][1] - q[0][1]; l = math.hypot(dx, dy) or 1
    return ((1 - t) * q[0][0] + t * q[1][0], (1 - t) * q[0][1] + t * q[1][1]), (dx / l, dy / l)
def lock(p, width, steps=20, side=0):
    """A shape that follows a Bezier curve and is as wide as width(t), with more points near the tip. With side -1 or 1 only one half of it, for the shade."""
    l, r = [], []
    for i in range(steps + 1):
        t = math.sin(i / steps * math.pi / 2); (x, y), (u, v) = bezier(p, t); w = width(t) / 2
        l.append((x + v * w * (side != 1), y - u * w * (side != 1))); r.append((x - v * w * (side != -1), y + u * w * (side != -1)))
    return poly(*l, *reversed(r))
def flame(w, belly=.3): return lambda t: w * (1 - max(0, (t - belly) / (1 - belly)) ** 1.6) * (.62 + .38 * min(1, t / belly))
def feather(w): return lambda t: w * (.7 + .3 * min(1, t * 2)) * math.sqrt(max(0, 1 - max(0, (t - .78) / .22) ** 2.2))


class Pen:
    """Collects shapes. In a drawing a tone is its color. In a mark it is paint or gap, and tones named in "skip" are left out."""
    def __init__(self, tones, mark=None, skip=()): self.tones, self.mark, self.skip, self.out = tones, mark, skip, []
    def color(self, tone): return ("#000" if tone in self.mark else "#fff") if self.mark is not None else self.tones[tone]
    def fill(self, tone, *d, edge=None, w=3., clip=None):
        if self.mark is not None and tone in self.skip: return
        if tone == "none": return
        e = f' stroke="{self.color(edge)}" stroke-width="{w}" stroke-linejoin="round"' if edge else ""; c = f' clip-path="url(#{clip})"' if clip else ""
        self.out.append(f'<path d="{" ".join(d)}" fill="{self.color(tone)}"{e}{c}/>')
    def line(self, tone, d, w=3., cap="round"):
        if self.mark is not None and tone in self.skip: return
        self.out.append(f'<path d="{d}" fill="none" stroke="{self.color(tone)}" stroke-width="{w}" stroke-linecap="{cap}" stroke-linejoin="round"/>')
    def both(self, draw):
        """Draws something on the right side and again as its mirror image."""
        for s in (1, -1): self.out.append(f'<g transform="scale({s},1)">'); draw(); self.out.append("</g>")
    def group(self, transform, draw): self.out.append(f'<g transform="{transform}">'); draw(); self.out.append("</g>")
    def shade(self, d, a=.22, color="#000"):
        """Shadow or light over what is already there. The mark has none."""
        if self.mark is None: self.out.append(f'<path d="{d}" fill="{color}" fill-opacity="{a}"/>')
    def clip(self, name, d): self.out.append(f'<clipPath id="{name}"><path d="{d}"/></clipPath>')


# ---------------------------------------------------------------- shield

SHIELD = "M256,14 C326,14 396,24 462,44 C468,120 468,196 456,268 C438,372 366,450 256,500 C146,450 74,372 56,268 C44,196 44,120 50,44 C116,24 186,14 256,14 Z"
def inset(k): return f'transform="translate(256,256) scale({k}) translate(-256,-256)"'
def shield(field, deep, rim, rimdark, ink, pattern, body, deco=""):
    """The common shield: dark edge, metal rim, enamel field with a faint pattern, and the charge."""
    return f'''<defs><radialGradient id="f" cx=".42" cy=".3" r=".85"><stop offset="0" stop-color="{field}"/><stop offset="1" stop-color="{deep}"/></radialGradient>
<linearGradient id="r" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{rim}"/><stop offset="1" stop-color="{rimdark}"/></linearGradient><linearGradient id="q" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{rimdark}"/><stop offset="1" stop-color="{rim}"/></linearGradient>
<clipPath id="s"><path d="{SHIELD}" {inset(.905)}/></clipPath></defs>
<path d="{SHIELD}" fill="{ink}"/><path d="{SHIELD}" fill="url(#r)" {inset(.978)}/><path d="{SHIELD}" fill="url(#q)" {inset(.945)}/><path d="{SHIELD}" fill="{ink}" {inset(.922)}/><path d="{SHIELD}" fill="url(#f)" {inset(.905)}/>
<g clip-path="url(#s)">{pattern}{deco}</g>
{body}'''
def lozenges(color, a, step=46):
    k = [f"M{x},0 l512,{512 * 1.5:.0f} M{x + 512},0 l-512,{512 * 1.5:.0f}" for x in range(-512, 1024, step)]
    return f'<path d="{" ".join(k)}" stroke="{color}" stroke-opacity="{a}" stroke-width="2" fill="none"/>'


# ---------------------------------------------------------------- charges, drawn round (0, 0) and about 400 wide

def lion(p):
    def mane():
        # Three rows of flames. The outer ones sweep up at the top and down at the sides, like a mane in the wind of a roar.
        rows = ((70, 206, 11, 58, "deep", 0, 14), (62, 160, 9, 54, "light", 1, 16)) if p.mark is not None else ((70, 208, 13, 50, "deep", 0, 16), (62, 178, 12, 46, "mid", 1, 20), (60, 146, 11, 42, "light", 0, 16))
        for r0, r1, n, w, tone, off, bend in rows:
            for i in range(n):
                a = -90 + (i + off * .5) * 174 / (n - .5); down = max(0, math.sin(math.radians(a))); k = 1 + .16 * down; s = 0 if a < -88 else 1 - 1.5 * max(0, down - .35)
                q = polar(r0, a), polar((r0 + r1) / 2, a - bend * .7 * s), polar(r1 * .82 * k, a + bend * .2 * s), polar(r1 * k, a + bend * 1.1 * s)
                p.fill(tone, lock(q, flame(w)), edge="line", w=5); p.shade(lock(q, flame(w), side=1), .16)
    p.both(mane)
    def ear():
        p.fill("mid", curve("48,-104 58,-140 86,-152 108,-136 110,-104 92,-78"), edge="line", w=5); p.fill("dark", curve("66,-108 72,-130 88,-138 98,-126 98,-106 86,-88"))
    p.both(ear)
    # Beard and lower jaw, then the open mouth, then the mask of the face over it.
    def beard():
        for x, y, tx, ty, w in (46, 104, 74, 176, 34), (26, 118, 40, 206, 34): q = (x, y - 20), (x + 14, y + 24), (tx - 14, ty - 26), (tx, ty); p.fill("mid", lock(q, flame(w)), edge="line", w=5); p.shade(lock(q, flame(w), side=1), .16)
    p.both(beard); q = (0, 100), (0, 150), (0, 190), (0, 222); p.fill("light", lock(q, flame(44)), edge="line", w=5)
    jaw = curve("-62,58 -58,106 -34,142 0,152 34,142 58,106 62,58 0,40"); p.fill("light", jaw, edge="line", w=5)
    p.fill("line", curve("-50,54 -46,96 -26,122 0,128 26,122 46,96 50,54 0,36")); p.fill("tongue", curve("-24,118 -20,96 0,88 20,96 24,118 0,126"))
    p.line("line", curve("0,94 0,108 0,118", False), 3)
    def lower(): p.fill("bone", curve("17,122! 25,84 32,80! 38,96 36,114!"), edge="line", w=2); p.fill("bone", poly((3, 127), (5, 112), (13, 111), (15, 125)))
    p.both(lower)
    # The mask: broad brow, cheeks that end in points, muzzle.
    def cheek():
        p.fill("mid", curve("0,-116! 40,-112 74,-88 88,-52 86,-20! 104,8! 82,8 92,38! 72,34 66,62! 50,58 0,30!"), edge="line", w=5)
        p.fill("light", curve("0,-104! 34,-100 60,-80 72,-52! 46,-44 24,-30 14,-10! 0,-20!"))
        p.fill("light", curve("84,-14! 80,14 62,30 46,30! 52,14 64,-4!"))
    p.both(cheek)
    def fang(): p.fill("bone", curve("24,60! 30,88 36,104! 44,82 46,58!"), edge="line", w=2); p.fill("bone", poly((2, 60), (4, 72), (11, 72), (13, 60))); p.fill("bone", poly((14, 60), (16, 70), (21, 69), (23, 58)))
    p.both(fang)
    def muzzle():
        p.fill("hi", curve("0,18! 22,8 44,16 58,38 56,60 38,72 16,66 0,54!"), edge="line", w=4)
        for x, y in (28, 34), (40, 42), (30, 50), (44, 54): p.fill("line", circle(x, y, 2.6))
        # Bridge of the nose, wrinkled by the roar.
        p.fill("hi", curve("0,-92! 12,-60 16,-30 24,2! 0,10!")); p.line("line", curve("24,-2 34,-10 44,-10", False), 4); p.line("line", curve("20,-16 28,-24 40,-26", False), 4)
    p.both(muzzle)
    def eye():
        p.fill("line", curve("16,-34! 34,-50 58,-58 76,-56! 66,-36 44,-24 24,-24!")); p.fill("eye", curve("28,-34! 44,-46 64,-50! 56,-36 42,-29!")); p.fill("line", circle(47, -40, 5.4))
        p.fill("hi", curve("12,-40! 28,-64 56,-78 82,-70! 58,-66 36,-54 20,-38!"), edge="line", w=3)
        p.line("line", curve("13,-62 9,-76 12,-90", False), 4)
    p.both(eye)
    p.fill("line", curve("-27,6! 0,-4 27,6! 22,24 8,34 0,38! -8,34 -22,24")); p.fill("nose", curve("-19,8! 0,2 19,8! 10,14 0,16 -10,14")); p.line("line", "M0,34 V56", 4)
    p.shade(curve("0,-116! 40,-112 74,-88 88,-52 86,-20! 104,8! 82,8 92,38! 72,34 66,62! 58,106 34,142 0,152!"), .13)


def eagle(p):
    small = p.mark is not None
    def quill(x, y, a, l, w, tone, bend=6, half=1, rib=False):
        q = (x, y), polar(l * .5, a - bend, x, y), polar(l, a + bend * .8, x, y); p.fill(tone, lock(q, feather(w)), edge="line", w=4.5); p.fill("dark" if rib else "none", lock(q, feather(w), side=half))
        if not rib: p.shade(lock(q, feather(w), side=half), .15)
        else: (tx, ty), _ = bezier(q, .93); p.line("line", f"M{x:.0f},{y:.0f} Q{q[1][0]:.0f},{q[1][1]:.0f} {tx:.0f},{ty:.0f}", 2)
    def wing():
        # Flight feathers fan out from the wrist, the longest at the tip. Rows of short ones cover their roots, and the arm lies on top.
        n = 11 if not small else 8; arm = (34, -22), (74, -36), (104, -84), (134, -128)
        for i in range(n): t = i / (n - 1); (x, y), _ = bezier(arm, 1 - t); quill(x, y, -56 + 138 * t ** .85, 150 - 14 * t + 22 * math.sin(math.pi * t), 40 if not small else 48, "mid", rib=True)
        for m, l, w, tone in ((9, 84, 34, "light"), (8, 52, 30, "hi")) if not small else ((6, 76, 46, "light"),):
            for i in range(m): t = i / (m - 1); (x, y), _ = bezier(arm, 1 - t); quill(x, y, -44 + 122 * t ** .9, l + 6 * math.sin(math.pi * t), w, tone)
        p.fill("hi", curve("20,-70! 50,-78 78,-104 100,-140 126,-160 150,-152 152,-128 136,-106 116,-74 84,-36 46,-10 28,-6!"), edge="line", w=5); p.shade(curve("28,-20! 60,-34 94,-76 122,-116 152,-132! 136,-106 116,-74 84,-36 46,-10 28,-6!"), .16)
        for x, y in ((56, -62), (76, -78), (74, -52), (94, -98), (92, -74), (110, -118), (112, -94), (126, -132)) if not small else (): p.line("dark", f"M{x - 7},{y - 3} Q{x + 1},{y + 11} {x + 9},{y - 1}", 3)
    def tail():
        for i in (3, 2, 1): quill(5 * i, 84, 90 - i * 15, 128 - i * 7, 38, "mid", -5, -1, True)
    p.both(tail); quill(0, 80, 90, 132, 38, "light", 0, 1, True)
    p.both(wing)
    def leg():
        p.fill("light", curve("8,54! 34,40 56,56 60,84 52,112 42,128! 36,116 30,124! 24,110 14,112!"), edge="line", w=4.5); p.shade(curve("40,50 56,56 60,84 52,112 42,128! 44,90!"), .2)
        for dx, dy, bx, by in (30, 22, 40, 2), (12, 34, 22, 14), (-14, 28, -2, 14): p.fill("claw", lock(((42, 122), (42 + bx, 122 + by), (42 + dx * 1.3, 122 + dy * .9), (42 + dx * 1.05, 122 + dy * 1.45)), lambda t: 14 * (1 - t) ** .7 + 1), edge="line", w=3)
    p.both(leg)
    body = curve("-36,-84 -46,-40 -42,10 -24,64 0,100! 24,64 42,10 46,-40 36,-84 0,-104"); p.fill("light", body, edge="line", w=5); p.clip("eb", body)
    if not small:
        for r in range(9):
            for i in range(-3, 4): x, y = i * 19 + (r % 2) * 9.5, 92 - r * 21; p.fill("light" if r % 2 else "hi", f"M{x - 11},{y - 20} V{y - 6} Q{x - 9},{y + 4} {x},{y + 11} Q{x + 9},{y + 4} {x + 11},{y - 6} V{y - 20} Z", edge="line", w=2.2, clip="eb")
        p.shade(curve("6,-104 34,-84 46,-40 42,10 24,64 0,100! 12,20"), .2)
    # Head to the left, with a ruff of pointed feathers round the neck.
    for x0, y0, x1, y1, w in (-30, -112, -46, -66, 26), (30, -112, 48, -64, 26), (-16, -106, -24, -46, 26), (18, -106, 26, -44, 26), (0, -104, 1, -34, 28): p.fill("hi", lock(((x0, y0), ((x0 + x1) / 2 + x0 * .1, (y0 + y1) / 2), (x1, y1)), flame(w)), edge="line", w=4)
    p.fill("hi", curve("-34,-176 -14,-194 16,-192! 12,-184 40,-178! 30,-170 50,-154! 36,-150 48,-128! 36,-128 40,-104! 26,-96 0,-92 -28,-102 -34,-122 -30,-136"), edge="line", w=5); p.fill("light", curve("-4,-150! 14,-140 26,-120 26,-104 0,-96 -24,-104 -30,-120 -20,-132"))
    p.fill("claw", curve("-26,-182 -54,-184 -80,-168 -90,-128! -76,-144 -60,-148 -46,-142! -28,-136 -20,-150 -18,-168"), edge="line", w=4.5); p.line("line", curve("-20,-152 -40,-155 -64,-158", False), 3); p.fill("line", circle(-48, -170, 3))
    p.fill("line", curve("-22,-170! -6,-172 8,-164! -4,-154 -16,-156!")); p.fill("eye", circle(-8, -163, 5)); p.line("line", curve("-28,-178 -8,-180 14,-166", False), 5)


def sun(p):
    small = p.mark is not None; wide = 14 if not small else 20; d = math.radians(128)
    # The spear goes in at the upper right and comes out at the lower left. (x across, r along the shaft from the middle of the sun)
    def at(x, r): return r * math.cos(d) - x * math.sin(d) * -1, r * math.sin(d) - x * math.cos(d)
    def ring(r, w=11): p.fill("gold", poly(*[at(a, b) for a, b in ((-w, r), (w, r), (w, r + 10), (-w, r + 10))]), edge="line", w=4)
    def shaft(a, b): p.fill("wood", poly(*[at(x, r) for x, r in ((-wide / 2, a), (wide / 2, a), (wide / 2, b), (-wide / 2, b))]), edge="line", w=5); p.shade(poly(*[at(x, r) for x, r in ((0, a), (wide / 2, a), (wide / 2, b), (0, b))]), .25)
    def ray(i):
        a = i * 22.5 + 11.25; w = lambda t: 44 * (1 - t) ** .85 + 1
        if i % 2: q = polar(92, a), polar(128, a + 15), polar(142, a - 17), polar(166, a + 10), polar(188, a - 2); p.fill("mid", lock(q, w), edge="line", w=5); p.fill("dark", lock(q, w, side=-1))
        else: b, c, t = polar(90, a - 14), polar(90, a + 14), polar(204, a); p.fill("light", poly(b, t, c), edge="line", w=5); p.fill("mid", poly(polar(90, a), t, c))
    for i in range(16): ray(i)
    shaft(80, 178); k = 1.25 if small else 1.1
    def head():
        p.fill("steel", curve("0,-12! 20,8 24,24 0,84! -24,24 -20,8"), edge="line", w=5); p.fill("steeldark", curve("0,-12! 20,8 24,24 0,84!")); p.fill("tear", curve("-12,46! -6,34 4,42 12,30 18,40! 0,84!"))
    p.group(f"rotate(38) translate(0,168) scale({k})", head); ring(160, 14)
    p.fill("mid", circle(0, 0, 112), edge="line", w=6); p.fill("light", circle(0, 0, 99), edge="line" if not small else None, w=3)
    if not small:
        p.shade(curve("20,-97 70,-70 99,0 70,70 0,99 -50,85! 30,70 62,20 50,-50"), .12, "#7a1c00"); p.fill("hi", curve("-90,-20 -70,-64 -24,-92 14,-94! -14,-72 -44,-40 -64,20!"))
    # The face looks down in grief. Tears run from the closed lids and over the edge.
    def eye():
        p.fill("line", curve("14,-10! 28,-24 52,-26 74,-8! 58,8 32,8!")); p.fill("light" if not small else "line", curve("20,-11! 32,-20 52,-21 68,-9! 52,-1 34,-1!")); p.line("line", curve("10,-30 26,-50 54,-54 80,-38", False), 7)
    p.both(eye); p.fill("mid", curve("-8,-52! 0,-54 8,-52! 9,0 20,26 12,36 0,38 -12,36 -20,26 -9,0"), edge="line", w=4); p.fill("hi", curve("-4,-48! 3,-48! 4,10 6,26 -4,28 -6,0")) if not small else None
    p.fill("line", curve("-32,72! -14,60 -4,58 0,61 4,58 14,60 32,72! 14,68 0,70 -14,68")) ; p.line("line", curve("-16,82 0,79 16,82", False), 5)
    for x, y0, y1, w in ((46, 6, 82, 9), (-44, 6, 70, 9), (62, 2, 48, 6), (-60, 2, 54, 6)) if not small else ((46, 8, 70, 15), (-46, 8, 70, 15)):
        p.fill("tear", curve(f"{x - w * .55},{y0}! {x + w * .55},{y0}! {x + w * .6},{y1 - w * 1.4} {x + w},{y1} {x},{y1 + w} {x - w},{y1} {x - w * .6},{y1 - w * 1.4}"), edge="line", w=3)
    for x, y, k in (-34, 142, 1.25), (36, 150, 1.4), (4, 178, 1.2): p.fill("tear", curve(f"{x},{y - 24 * k}! {x + 11 * k},{y + 2 * k} {x},{y + 14 * k} {x - 11 * k},{y + 2 * k}"), edge="line", w=5); p.shade(circle(x - 3 * k, y + 3 * k, 2.6 * k), .8, "#fff")
    # The rear of the spear and the crack where it entered.
    if not small: p.line("line", curve("36,-46 18,-62 22,-80", False), 4); p.line("line", curve("44,-52 62,-44 84,-54", False), 4); p.line("line", curve("36,-44 34,-28 24,-22", False), 3)
    shaft(-212, -56); ring(-212); ring(-132); p.fill("line", poly(*[at(a, b) for a, b in ((-15, -60), (-7, -46), (0, -56), (8, -44), (15, -60), (0, -66))]))


def fox(p):
    small = p.mark is not None
    # A ruff of fur below, tall ears, and a head of flat planes that narrows to the nose.
    def ruff():
        for x0, y0, x1, y1, x2, y2, w, tone in ((96, 10, 150, 40, 176, 96, 58, "deep"), (84, 40, 128, 80, 142, 138, 56, "mid"), (62, 66, 96, 112, 98, 172, 52, "deep"), (40, 90, 60, 130, 54, 198, 48, "mid")) if not small else ((92, 16, 146, 50, 164, 108, 64, "deep"), (62, 60, 100, 110, 104, 170, 64, "mid")): q = (x0, y0), (x1, y1), (x2, y2); p.fill(tone, lock(q, flame(w)), edge="line", w=5); p.shade(lock(q, flame(w), side=1), .2)
    p.both(ruff); q = (0, 90), (0, 150), (0, 214); p.fill("cream", lock(q, flame(56)), edge="line", w=5)
    def ear(): p.fill("mid", curve("34,-74! 74,-146 126,-206! 146,-140 140,-70 124,-22!"), edge="line", w=5); p.fill("dark", curve("66,-78! 90,-130 120,-172! 130,-126 126,-84 112,-50!")); p.fill("cream", lock(((74, -62), (86, -90), (108, -122)), flame(24))) ; p.fill("cream", lock(((92, -50), (108, -78), (122, -104)), flame(22)))
    p.both(ear)
    def face():
        p.fill("mid", curve("0,-104! 40,-98 84,-72 116,-36 150,22! 126,20 134,48! 104,44 74,72 44,116 16,146 0,150!"), edge="line", w=5)
        p.fill("light", curve("0,-104! 36,-98 70,-80! 50,-40 24,-10 12,60! 0,80!")); p.fill("cream", curve("144,22! 108,8 72,6 48,26 34,60 18,100! 0,112! 0,150! 16,146 44,116 74,72 104,42! 130,46! 124,20!"))
        p.shade(curve("134,48! 104,44 74,72 44,116 16,146 0,150! 0,138! 30,116 64,64 96,34!"), .13)
        p.fill("line", curve("26,-22! 48,-46 84,-50 104,-40! 92,-18 62,-8 40,-8!")); p.fill("eye", curve("40,-21! 58,-38 80,-41 92,-36! 82,-22 60,-15!")); p.fill("line", curve("66,-41 72,-28 66,-15 60,-28"))
        p.fill("hi", curve("20,-34! 44,-66 84,-74 112,-52! 84,-60 52,-52 28,-22!"), edge="line", w=3)
        if not small: p.line("line", curve("0,-98 10,-70 8,-40", False), 3); [p.line("line", curve(f"{x},{y} {x + 8},{y + 10} {x + 9},{y + 20}", False), 3) for x, y in ((96, 40), (78, 58))]
    p.both(face)
    p.fill("line", curve("-22,106! 0,96 22,106! 18,124 0,136 -18,124")); p.fill("hi", curve("-13,109! 0,103 13,109! 0,114")); p.line("line", "M0,134 V148", 4)
    def mouth(): p.line("line", curve("0,148 14,146 30,128", False), 4); [p.fill("line", circle(x, y, 2.4)) for x, y in ((30, 100), (38, 88), (28, 88)) if not small]
    p.both(mouth); p.shade(curve("0,-104! 40,-98 84,-72 116,-36 150,22! 126,20 134,48! 104,44 74,72 44,116 16,146 0,150!"), .12)


def moon(p):
    small = p.mark is not None; k = "M20,-182 A184,184 0 1 0 182,58 A150,150 0 1 1 20,-182 Z"
    p.fill("mid", k, edge="line", w=7); p.clip("mk", k)
    if small: return
    # Engraved like an old coin: a bright inner edge, hatching along the dark one, seas and craters.
    p.out.append('<g clip-path="url(#mk)">'); p.fill("light", circle(20, -20, 178)); p.fill("hi", circle(48, -32, 166))
    for i in range(92): a = 52 + i * 2.45; q0, q1 = polar(186, a, -2, 0), polar(158 - 12 * (i % 2), a, -2, 0); p.line("dark", f"M{q0[0]:.1f},{q0[1]:.1f} L{q1[0]:.1f},{q1[1]:.1f}", 2.2)
    for x, y, r in (-122, -36, 17), (-110, 50, 25), (-48, 118, 16), (-86, -98, 12), (-146, 8, 8), (-72, 92, 8), (28, 144, 13), (-96, 2, 8), (76, 136, 7), (-52, -128, 7):
        p.fill("light", circle(x, y, r), edge="dark", w=2.6); p.fill("dark", f"M{x - r * .7:.1f},{y - r * .7:.1f} A{r},{r} 0 0 1 {x + r * .7:.1f},{y - r * .7:.1f} A{r * 1.2:.1f},{r * 1.2:.1f} 0 0 0 {x - r * .7:.1f},{y - r * .7:.1f} Z")
    p.out.append("</g>"); p.line("line", k, 7)
    # Stars of eight points stand in the opening.
    for x, y, r in (78, -44, 34), (128, -116, 15), (30, 22, 15), (146, -6, 11), (62, -128, 9):
        for off, l, w in (45, .55, .13), (0, 1, .16): p.fill("star", poly(*[polar(r * (l if i % 2 == 0 else w), i * 45 + off - 90, x, y) for i in range(8)]))


def dragon(p):
    small = p.mark is not None
    def wing():
        # A bat's wing: skin between long fingers that all start at the wrist.
        tips = (206, -40), (182, 36), (136, 78), (84, 86); wrist = 118, -150
        p.fill("dark", curve("20,-20! 60,-100 118,-150! 176,-124 206,-40! 184,-26 180,2 182,36! 156,34 140,50 136,78! 114,62 96,66 84,86! 70,60 50,50 30,60!"), edge="line", w=5)
        for tx, ty in tips: p.fill("mid", lock((wrist, ((wrist[0] + tx) / 2 + 16, (wrist[1] + ty) / 2 - 14), (tx, ty)), lambda t: 10 * (1 - t) + 3), edge="line", w=2.5)
        p.fill("light", lock(((22, -14), (60, -76), (88, -126), (124, -160)), lambda t: 24 * (1 - t) + 10), edge="line", w=4.5); p.fill("horn", lock(((116, -152), (112, -176), (128, -196)), lambda t: 13 * (1 - t) + 1), edge="line", w=4)
    if not small: p.both(wing)
    def head():
        # Faces right, joined to the neck at (0, 0): swept horns, a ridged brow, a long snout and open jaws.
        for a, b, c, d in (-16, -36, -52, -48), (-26, -20, -62, -22), (-24, 0, -48, 6): p.fill("horn", lock(((2, -8), (a, b), (c, d)), lambda t: 15 * (1 - t) + 1), edge="line", w=3.5)
        p.fill("light", curve("-12,18! -4,32 18,38 40,42 66,36! 52,30 34,20 22,8!"), edge="line", w=4); p.fill("tongue", curve("20,16! 40,20 58,12 76,20! 58,24 38,28!")); p.fill("bone", poly((50, 32), (54, 18), (59, 34)), edge="line", w=2)
        p.fill("hi", curve("-16,16! -20,-8 -6,-24 12,-30 24,-24! 40,-16 58,-20 74,-12 80,2 74,14! 66,8! 62,20! 54,7 46,6! 42,18! 34,5 20,6 10,14 0,22!"), edge="line", w=4); p.shade(curve("-14,14! -4,4 16,2 40,0 78,6! 74,14! 66,8! 62,20! 54,7 46,6! 42,18! 34,5 20,6 10,14 0,22!"), .14)
        p.fill("line", curve("8,-8! 20,-20 38,-12! 24,-4")); p.fill("eye", circle(22, -10.5, 3.4)); p.fill("line", circle(69, -7, 2.6)); p.line("line", curve("2,-18 18,-26 40,-16", False), 4)
    def neck(q, w0, w1, flip, turn, k):
        wd = lambda t: w0 + (w1 - w0) * t
        for i in range(2, 9):
            t = i / 9.6; (x, y), (u, v) = bezier(q, t); w = wd(t) / 2 * flip; bx, by = x + v * w, y - u * w; n = v * flip, -u * flip; p.fill("horn", poly((bx - u * 9, by - v * 9), (bx + n[0] * 15 + u * -8, by + n[1] * 15 - v * 8), (bx + u * 7, by + v * 7)), edge="line", w=2.6)
        p.fill("light", lock(q, wd, 24), edge="line", w=5); p.fill("mid", lock(q, wd, 24, side=flip))
        for i in range(1, 10 if not small else 0): t = i / 10; (x, y), (u, v) = bezier(q, t); w = -wd(t) / 2 * flip; p.line("line", f"M{x:.1f},{y:.1f} L{x + v * w:.1f},{y - u * w:.1f}", 2.2)
        (x, y), _ = bezier(q, 1); p.group(f"translate({x:.1f},{y:.1f}) rotate({turn}) scale({k})", head)
    # The tail winds below, then two heads on each side, the body, and the claws with the thunderbolt.
    q = (0, 80), (80, 130), (30, 200), (-70, 180), (-110, 190), (-122, 146); w = lambda t: 42 * (1 - t) + 6; p.fill("light", lock(q, w, 30), edge="line", w=5); p.fill("mid", lock(q, w, 30, side=1)); p.fill("horn", curve("-122,158! -148,148 -140,112! -126,124 -106,114! -106,144!"), edge="line", w=4)
    p.both(lambda: neck(((22, 8), (92, 24), (66, -54), (108, -72)), 48, 27, -1, 8, 1.)); p.both(lambda: neck(((12, -10), (62, -66), (-2, -112), (34, -168)), 48, 27, -1, -10, 1.))
    p.fill("light", curve("-42,-34 -54,20 -36,72 0,104 36,72 54,20 42,-34 0,-56"), edge="line", w=5)
    for i in range(7 if not small else 0): y = -36 + i * 19; w = (20, 27, 30, 30, 26, 20, 12)[i]; p.fill("hi", curve(f"-{w},{y} 0,{y + 10} {w},{y}! {w - 2},{y + 15} 0,{y + 25} -{w - 2},{y + 15}!"), edge="line", w=2.6)
    p.fill("bolt", poly((-164, 92), (-34, 58), (-26, 86), (52, 62), (60, 92), (168, 60), (46, 134), (38, 106), (-40, 132), (-48, 102)), edge="line", w=5)
    if not small: p.fill("bolthi", poly((-140, 89), (-40, 64), (-32, 92), (46, 68), (54, 98), (130, 76), (50, 106), (42, 82), (-36, 106), (-44, 80)))
    def arm():
        p.fill("light", curve("36,14! 66,20 78,46 70,76! 52,80 44,64 32,58!"), edge="line", w=4.5); p.shade(curve("62,22 78,46 70,76! 62,78 66,48"), .2)
        for x in (46, 60, 74): p.fill("horn", lock(((x, 72), (x + 12, 96), (x - 4, 122)), lambda t: 15 * (1 - t) + 1), edge="line", w=3)
    p.both(arm)


def society(p):
    small = p.mark is not None; inner = 206
    p.fill("ink", circle(0, 0, 250)); p.fill("rim", circle(0, 0, 243)); p.shade("M172,-172 A243,243 0 0 1 -172,172 Z", .16)
    if not small: p.line("rimdark", circle(0, 0, 225), 5); p.line("hi", circle(0, 0, 238), 3)
    p.fill("ink", circle(0, 0, inner + 6)); p.fill("field", circle(0, 0, inner)); p.clip("sc", circle(0, 0, inner + (8 if small else 0)))
    # Three parallel bars run from each face of the pyramid to the ring.
    top, foot, half = -158, 96, 140
    for y in (-66, -12, 42):
        p.fill("mid", poly((-250, y), (250, y), (250, y + 32), (-250, y + 32)), clip="sc")
        if not small: p.fill("rimdark", poly((-250, y + 21), (250, y + 21), (250, y + 32), (-250, y + 32)), clip="sc"); p.fill("light", poly((-250, y), (250, y), (250, y + 4), (-250, y + 4)), clip="sc")
    p.fill("ink", poly((0, top - 34), (half + 32, foot + 18), (-half - 32, foot + 18)), clip="sc"); p.fill("light", poly((0, top), (half, foot), (-half, foot))); p.fill("rimdark" if not small else "light", poly((0, top), (half, foot), (38, foot)))
    if small: p.line("ink", poly((0, top), (38, foot)), 11); return
    p.shade(poly((0, top), (half, foot), (half - 26, foot)), .2, "#ffd877"); p.fill("hi", poly((0, top), (-half, foot), (-half + 24, foot)))
    for i in range(1, 9): t = i / 9; y = top + (foot - top) * t; w = half * t; p.line("line", f"M{-w:.0f},{y:.0f} L{38 * t:.0f},{y:.0f}", 2, "butt"); p.line("ink", f"M{38 * t:.0f},{y:.0f} L{w:.0f},{y:.0f}", 2, "butt")
    p.fill("light", poly((-150, 118), (150, 118), (132, 130), (-132, 130))); p.fill("mid", poly((-112, 142), (112, 142), (90, 152), (-90, 152)))


def helm(p):
    small = p.mark is not None
    # The curved blade of the scythe cups the helmet, with its grip at the lower right.
    blade = "M172,98 C128,204 -20,246 -124,180 C-200,132 -226,40 -198,-56 C-190,36 -150,106 -76,134 C6,164 86,144 128,70 Z"
    p.fill("steel", blade, edge="line", w=7); p.fill("steeldark", "M172,98 C128,204 -20,246 -124,180 C-200,132 -226,40 -198,-56 C-204,56 -158,136 -78,166 C14,198 104,172 152,86 Z")
    for x0, y0, x1, y1 in ((-150, 112, -168, 126), (-60, 176, -66, 194), (40, 180, 46, 196)) if not small else (): p.line("line", f"M{x0},{y0} L{x1},{y1}", 3)
    def grip():
        p.fill("wood", poly((-15, -6), (15, -6), (13, 88), (-13, 88)), edge="line", w=6); p.fill("steel", poly((-21, -16), (21, -16), (21, 0), (-21, 0)), edge="line", w=5)
        for y in (18, 36, 54): p.line("line", f"M-13,{y} L13,{y + 9}", 4)
    p.group("translate(154,84) rotate(-42) scale(.86)", grip)
    # Spikes of a sunburst, rising from the crown.
    for i in list(range(1, 10, 2)) + list(range(0, 11, 2)): a = -90 + (i - 5) * 18.5; long = i % 2 == 1; r = (222 if long else 168) - abs(i - 5) * 5; h = 11 if long else 9; b, c, t = polar(74, a - h, 0, -18), polar(74, a + h, 0, -18), polar(r, a, 0, -18); p.fill("light" if long else "mid", poly(b, t, c), edge="line", w=6); p.fill("dark", poly(polar(74, a, 0, -18), t, c))
    dome = curve("0,-120! 50,-114 88,-80 98,-28 94,24! 100,34! 90,86 58,140! 44,124 30,92! 0,78! -30,92! -44,124 -58,140! -90,86 -100,34! -94,24! -98,-28 -88,-80 -50,-114"); p.fill("mid", dome, edge="line", w=7)
    def half():
        p.fill("light", curve("10,-110! 44,-102 74,-72 86,-34! 60,-46 34,-44 10,-26!")); p.fill("dark", curve("82,-22! 90,24 80,82 58,132! 54,96 60,54 74,18!"))
        # The brow comes down hard over eyes that glow. A long gap parts the cheeks.
        p.fill("line", curve("8,10! 30,-6 62,-20 88,-22! 84,8 64,26 38,28 16,24!")); p.fill("eye", curve("24,14! 44,2 64,-6 78,-9! 70,10 54,19 36,20!"))
        p.fill("hi" if not small else "mid", curve("8,-2! 34,-20 64,-34 98,-34! 96,-22 64,-18 34,-4 12,14!"), edge="line", w=4)
        p.fill("line", curve("0,20! 12,26 24,38! 22,66 26,92! 0,80!"))
        for x in (40, 53, 66) if not small else (): p.fill("line", poly((x, 58), (x + 6, 54), (x + 3, 100 - (x - 40) * .4), (x - 2, 104 - (x - 40) * .4)))
    p.both(half); p.fill("hi", poly((-10, -126), (10, -126), (15, -8), (0, 44), (-15, -8)), edge="line", w=5); p.fill("light" if not small else "hi", poly((0, -122), (8, -122), (12, -8), (0, 36)))


# ---------------------------------------------------------------- the same signs for the size of an icon: few shapes, wide gaps

def mirrored(p, *d, tone="on"): p.both(lambda: p.fill(tone, *d))
def small_lion(p):
    for i in range(9): a = -90 + i * 20; k = 1 + .12 * max(0, math.sin(math.radians(a))); q = polar(60, a), polar(150, a - 8 * (0 < i < 8)), polar(214 * k, a + 7 * (0 < i < 7)); p.both(lambda q=q: p.fill("on", lock(q, flame(84))))
    p.fill("on", circle(0, 0, 130)); face = "0,-112 50,-104 90,-66 92,-10 78,50 58,110 0,146 -58,110 -78,50 -92,-10 -90,-66 -50,-104"; p.fill("on", curve(face), edge="off", w=22)
    mirrored(p, curve("14,-22! 44,-44 82,-48! 70,-14 34,-6!"), poly((0, 14), (34, 14), (10, 46), (10, 62), (0, 62)), curve("0,74! 26,72 46,60! 44,96 24,120 0,124!"), tone="off")
def small_eagle(p):
    for i in range(6): t = i / 5; x, y = 116 - 76 * t, -92 + 74 * t; a = -48 + 124 * t; p.both(lambda: p.fill("on", lock(((x, y), polar(70, a - 6, x, y), polar(146 - 10 * t, a + 4, x, y)), feather(46))))
    mirrored(p, curve("14,-60! 60,-84 98,-132 124,-150 150,-130 120,-60 70,0 20,20!"))
    for a in (90, 66, 114): p.fill("on", lock(((0, 70), polar(70, a, 0, 70), polar(128, a, 0, 70)), feather(44)))
    p.fill("on", curve("0,-100 40,-70 46,-10 30,70 0,110 -30,70 -46,-10 -40,-70"), edge="off", w=14)
    p.fill("on", curve("-30,-188 6,-204 40,-184 46,-140 40,-84 0,-70 -36,-90 -34,-130! -58,-142 -78,-138 -100,-112! -98,-156 -72,-184"), edge="off", w=12); p.fill("off", circle(-14, -160, 9))
def small_sun(p):
    for i in range(12): a = i * 30 + 8; p.fill("on", poly(polar(96, a - 13), polar(218 if i % 2 else 186, a), polar(96, a + 13)))
    p.fill("on", circle(0, 0, 116), edge="off", w=16); mirrored(p, curve("18,-18! 46,-34 80,-20! 62,4 36,4!"), poly((38, 14), (60, 14), (56, 74), (42, 74)), tone="off"); p.fill("off", curve("-40,86! 0,58 40,86! 0,76"))
    u = polar(1, 128); at = lambda x, r: (u[0] * r + u[1] * x, u[1] * r - u[0] * x); p.fill("on", poly(at(-13, -236), at(13, -236), at(13, -40), at(-13, -40)), edge="off", w=14); p.fill("on", poly(at(0, 262), at(34, 176), at(12, 150), at(12, 122), at(-12, 122), at(-12, 150), at(-34, 176)), edge="off", w=14)
def small_fox(p):
    mirrored(p, poly((26, -90), (140, -206), (152, -60), (100, 10))); mirrored(p, poly((66, -100), (118, -152), (122, -84)), tone="off")
    p.fill("on", poly((0, -100), (76, -80), (128, -30), (190, 70), (128, 62), (134, 112), (84, 104), (28, 190), (0, 204), (-28, 190), (-84, 104), (-134, 112), (-128, 62), (-190, 70), (-128, -30), (-76, -80)))
    mirrored(p, poly((26, 10), (98, -36), (86, 22), (52, 32)), poly((0, 130), (32, 130), (20, 164), (0, 172)), tone="off")
def small_moon(p): p.fill("on", "M20,-182 A184,184 0 1 0 182,58 A150,150 0 1 1 20,-182 Z")
def small_dragon(p):
    def head(): p.fill("on", poly((-22, 20), (-24, -10), (-70, -40), (-8, -30), (24, -34), (92, -2), (78, 14), (30, 4), (70, 36), (52, 48), (4, 38))); p.fill("off", poly((4, -12), (32, -16), (22, -2)))
    def neck(q, turn, k):
        p.fill("on", lock(q, lambda t: 46 - 12 * t), edge="off", w=12); (x, y), _ = bezier(q, 1); p.group(f"translate({x:.0f},{y:.0f}) rotate({turn}) scale({k})", head)
    p.both(lambda: neck(((20, 60), (120, 60), (84, 0), (130, -28)), 14, 1.05)); p.both(lambda: neck(((14, 20), (62, -50), (24, -100), (66, -150)), -34, 1.0))
    p.fill("on", curve("0,-60 50,-20 56,40 0,100 -56,40 -50,-20")); p.fill("on", poly((-190, 116), (-34, 74), (-24, 108), (60, 76), (70, 112), (196, 74), (50, 176), (38, 138), (-44, 172), (-56, 132)), edge="off", w=16)
def small_society(p):
    p.fill("on", circle(0, 0, 248)); p.fill("off", circle(0, 0, 200)); p.clip("sc", circle(0, 0, 214))
    for y in (-58, 14): p.fill("on", poly((-250, y), (250, y), (250, y + 38), (-250, y + 38)), clip="sc")
    p.fill("off", poly((0, -214), (196, 128), (-196, 128)), clip="sc"); p.fill("on", poly((0, -150), (134, 92), (-134, 92)))
def small_helm(p):
    p.fill("on", "M186,104 C130,226 -30,256 -134,184 C-216,128 -232,30 -198,-66 C-188,34 -146,96 -76,126 C10,160 90,136 136,66 Z")
    for i in range(7): a = -90 + (i - 3) * 29; p.fill("on", poly(polar(70, a - 13, 0, -14), polar(232 - abs(i - 3) * 12, a, 0, -14), polar(70, a + 13, 0, -14)))
    p.fill("on", curve("0,-126! 56,-118 98,-76 104,10! 96,90 60,150! 34,96! 0,84! -34,96! -60,150! -96,90 -104,10! -98,-76 -56,-118"), edge="off", w=16); mirrored(p, curve("14,20! 50,-14 88,-24! 80,20 44,36!"), poly((0, 28), (16, 34), (18, 96), (0, 90)), tone="off")
SMALL = dict(augustus=small_lion, bellona=small_eagle, julii=small_sun, telemanus=small_fox, lune=small_moon, raa=small_dragon, society=small_society, rising=small_helm)


GOLD = dict(rim="#fff0b0", rimdark="#8a5a12"); SILVER = dict(rim="#f4f8ff", rimdark="#5d6f8c")

CRESTS = {
    "augustus": dict(draw=lion, at=(256, 236, .83), mark=(256, 250, 1.12), gap=("line", "dark", "eye"), skip=(), tones=dict(line="#33060a", deep="#7a0f16", dark="#5a0a10", mid="#a5161c", light="#c92a27", hi="#e2503c", bone="#fff0cf", eye="#ffd44d", nose="#7a2a2a", tongue="#c94a45"),
        shield=dict(field="#ffd868", deep="#c98a1c", rim="#fff0b0", rimdark="#8a5a12", ink="#2a0a08", pattern=lozenges("#7a4a00", .13))),
    "bellona": dict(draw=eagle, at=(256, 250, .74), mark=(256, 266, .92), gap=("line", "eye", "dark"), skip=("dark",), tones=dict(line="#0a1734", dark="#8ba3c8", mid="#b4c6e0", light="#d5e1f2", hi="#f6faff", claw="#f2c14a", eye="#ffdf70"),
        shield=dict(field="#2f7be8", deep="#0f3283", **SILVER, ink="#081230", pattern=lozenges("#ffffff", .09))),
    "julii": dict(draw=sun, at=(260, 232, .82), mark=(256, 256, 1.1), gap=("line",), skip=("dark",), tones=dict(line="#1a0702", dark="#c23c0a", mid="#ee6414", light="#ff9130", hi="#ffb765", steel="#eef2f8", steeldark="#a3afc0", wood="#7c3416", gold="#ffc95c", tear="#d8230f"),
        shield=dict(field="#2c2728", deep="#0b090a", rim="#ffb35e", rimdark="#8a3208", ink="#120503", pattern=lozenges("#ff7a1f", .10))),
    "telemanus": dict(draw=fox, at=(256, 250, .84), mark=(256, 256, 1.16), gap=("line", "eye", "dark"), skip=(), tones=dict(line="#2a070a", deep="#7d1519", dark="#4a0b10", mid="#a82023", light="#cc3a2e", hi="#e8644a", cream="#fff1da", eye="#ffc638"),
        shield=dict(field="#f3e6cd", deep="#c9ae85", rim="#d8574a", rimdark="#5a0d12", ink="#2a070a", pattern=lozenges("#7d1519", .10))),
    "lune": dict(draw=moon, at=(256, 246, .84), mark=(256, 262, 1.2), gap=("line",), skip=(), tones=dict(line="#160a2e", dark="#a8741c", mid="#d9a437", light="#f0c65a", hi="#ffe7a0", star="#fff6da"),
        shield=dict(field="#4a3488", deep="#150d30", rim="#ffffff", rimdark="#8f7cc4", ink="#0d0720", pattern=lozenges("#ffffff", .06))),
    "raa": dict(draw=dragon, at=(256, 254, .9), mark=(256, 260, 1.22), gap=("line", "eye", "tongue"), skip=(), tones=dict(line="#101a26", dark="#7f95a8", mid="#b9c9d6", light="#e3ecf2", hi="#ffffff", horn="#93a9ba", eye="#ffd76a", tongue="#3a4b5c", bone="#ffffff", bolt="#ffc83c", bolthi="#fff0a8"),
        shield=dict(field="#52687c", deep="#17212d", rim="#ffffff", rimdark="#7f95a8", ink="#0b121b", pattern=lozenges("#ffffff", .07))),
    "society": dict(draw=society, at=(256, 256, 1.), gap=("ink", "line", "field"), skip=(), tones=dict(ink="#0a0b10", field="#171a26", line="#7a500f", mid="#c8902a", light="#f0c14c", hi="#ffe49a", rim="#e2ad3e", rimdark="#8a5a12")),
    "rising": dict(draw=helm, at=(262, 272, 1.06), mark=(260, 268, 1.1), gap=("line", "eye"), skip=("dark",), tones=dict(line="#14060a", dark="#7c0c18", mid="#bb1526", light="#ea2440", hi="#ff6070", steel="#eef0f4", steeldark="#9aa3b2", wood="#6a4632", eye="#ffd35a")),
}


def build(name):
    c = CRESTS[name]; x, y, k = c["at"]; at = f'<g transform="translate({x},{y}) scale({k})">'
    p = Pen(c["tones"]); c["draw"](p); body = at + "".join(p.out) + "</g>"
    if "shield" in c: body = shield(**c["shield"], body=body)
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512">{{}}</svg>\n'; SRC.mkdir(exist_ok=True)
    (SRC / f"{name}.svg").write_text(svg.format(body))
    m = Pen({}, c["gap"], c["skip"]); c["draw"](m); x, y, k = c.get("mark", c["at"])
    (SRC / f"{name}_mark.svg").write_text(svg.format(f'<mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="512" height="512"><g transform="translate({x},{y}) scale({k})">{"".join(m.out)}</g></mask><rect width="512" height="512" fill="#fff" mask="url(#m)"/>'))
    t = Pen(dict(on="#fff", off="#000")); SMALL[name](t); (SRC / f"{name}_small.svg").write_text(svg.format(f'<mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="512" height="512"><g transform="translate(256,256)">{"".join(t.out)}</g></mask><rect width="512" height="512" fill="#fff" mask="url(#m)"/>'))
    for n, size in (name, 512), (name + "_mark", 512), (name + "_small", 128): subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size), str(SRC / f"{n}.svg"), "-o", str(OUT / f"{n}.png")], check=True)


if __name__ == "__main__":
    for n in sys.argv[1:] or CRESTS: build(n)
    (SRC / "shield.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512"><path d="{SHIELD}" fill="#fff"/></svg>\n'); subprocess.run(["rsvg-convert", "-w", "128", "-h", "128", str(SRC / "shield.svg"), "-o", str(OUT / "shield.png")], check=True)
