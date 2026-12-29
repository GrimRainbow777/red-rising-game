"""Draws the crests of the six Houses, the Society and the Rising as SVG and renders them.

usage: python make_crests.py [NAME ...]      (needs rsvg-convert)

Writes tools/crests/NAME.svg and NAME_mark.svg, and from them assets/crests/NAME.png (color, on its shield) and NAME_mark.png (the
charge alone in white, for hulls, flags and small sizes). Every charge is drawn once, in named tones. The mark is the same drawing
with each tone turned into either paint or gap, used as a mask.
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
def lock(p, width, steps=16, side=0):
    """A shape that follows a Bezier curve and is as wide as width(t). With side -1 or 1 only one half of it, for the shade."""
    l, r = [], []
    for i in range(steps + 1):
        t = i / steps; (x, y), (u, v) = bezier(p, t); w = width(t) / 2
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
    def wing():
        # Flight feathers fan out from the wrist. Two rows of short ones cover their roots, and the arm lies on top.
        n = 9 if not small else 8
        for i in range(n):
            t = i / (n - 1); x, y = 142 - 108 * t, -108 + 78 * t ** 1.3; a = -62 + 142 * t ** .92; l = 118 + 58 * math.sin(math.pi * min(1, t * 1.15)) - 26 * t
            q = (x, y), polar(l * .5, a - 7, x, y), polar(l, a + 5, x, y); p.fill("mid", lock(q, feather(35)), edge="line", w=4.5); p.fill("dark", lock(q, feather(35), side=1)); p.line("line", f"M{x:.0f},{y:.0f} Q{q[1][0]:.0f},{q[1][1]:.0f} {q[2][0] * .94 + x * .06:.0f},{q[2][1] * .94 + y * .06:.0f}", 2)
        for m, l0, w, tone in ((8, 66, 32, "light"), (6, 38, 28, "hi")) if not small else ((6, 60, 40, "light"),):
            for i in range(m):
                t = i / (m - 1); x, y = 140 - 104 * t, -108 + 66 * t ** 1.3; a = -40 + 116 * t; q = (x, y), polar(l0 * .5, a - 6, x, y), polar(l0 + 8 * math.sin(math.pi * t), a, x, y); p.fill(tone, lock(q, feather(w)), edge="line", w=4); p.shade(lock(q, feather(w), side=1), .16)
        p.fill("hi", curve("22,-66! 60,-92 104,-124 138,-146 156,-142 158,-122 140,-102 104,-82 60,-54 30,-28!"), edge="line", w=5); p.fill("light", curve("30,-30! 60,-56 104,-84 140,-104 157,-122! 150,-122 104,-98 60,-70 26,-50!"))
    def tail():
        for i in (3, 2, 1): a = 90 - i * 17; q = (6 * i, 84), polar(60, a + 4, 4 * i, 84), polar(118 - i * 7, a - 5, 4 * i, 84); p.fill("mid", lock(q, feather(34)), edge="line", w=4.5); p.fill("dark", lock(q, feather(34), side=-1))
    p.both(tail); q = (0, 80), (0, 140), (0, 208); p.fill("light", lock(q, feather(36)), edge="line", w=4.5); p.line("line", "M0,110 V190", 2)
    p.both(wing)
    def leg():
        p.fill("light", curve("8,54! 34,40 56,56 60,84 52,112 42,128! 36,116 30,124! 24,110 14,112!"), edge="line", w=4.5); p.shade(curve("40,50 56,56 60,84 52,112 42,128! 44,90!"), .2)
        for dx, dy, bx, by in (30, 22, 40, 2), (12, 34, 22, 14), (-14, 28, -2, 14): p.fill("claw", lock(((42, 122), (42 + bx, 122 + by), (42 + dx * 1.3, 122 + dy * .9), (42 + dx * 1.05, 122 + dy * 1.45)), lambda t: 13 * (1 - t) ** .7 + 1), edge="line", w=3)
    p.both(leg)
    body = curve("-34,-84 -44,-40 -42,10 -24,64 0,100! 24,64 42,10 44,-40 34,-84 0,-104"); p.fill("light", body, edge="line", w=5); p.clip("eb", body)
    if not small:
        for r in range(9):
            for i in range(-3, 4): x, y = i * 19 + (r % 2) * 9.5, 92 - r * 21; p.fill("light" if r % 2 else "hi", f"M{x - 11},{y - 20} V{y - 4} A11,13 0 0 0 {x + 11},{y - 4} V{y - 20} Z", edge="line", w=2.2, clip="eb")
        p.shade(curve("6,-104 34,-84 44,-40 42,10 24,64 0,100! 12,20"), .2)
    # Head to the left, with a ruff of pointed feathers round the neck.
    for x0, y0, x1, y1, w in (-30, -112, -44, -66, 26), (30, -112, 46, -64, 26), (-16, -106, -24, -48, 26), (18, -106, 26, -46, 26), (0, -104, 1, -38, 28): p.fill("hi", lock(((x0, y0), ((x0 + x1) / 2 + x0 * .1, (y0 + y1) / 2), (x1, y1)), flame(w)), edge="line", w=4)
    p.fill("hi", curve("-34,-176 -14,-194 16,-190! 10,-184 34,-176! 26,-170 42,-154! 32,-152 42,-130! 34,-130 34,-100 0,-92 -28,-102 -34,-122 -30,-136"), edge="line", w=5); p.fill("light", curve("-4,-150! 14,-140 26,-120 26,-104 0,-96 -24,-104 -30,-120 -20,-132"))
    p.fill("claw", curve("-26,-180 -54,-180 -78,-162 -84,-134! -72,-146 -58,-148 -44,-144! -28,-138 -20,-150 -18,-168"), edge="line", w=4.5); p.line("line", curve("-20,-152 -40,-154 -62,-156", False), 3); p.fill("line", circle(-46, -168, 3))
    p.fill("line", curve("-22,-170! -6,-172 8,-164! -4,-154 -16,-156!")); p.fill("eye", circle(-8, -163, 5)); p.line("line", curve("-26,-178 -8,-180 12,-168", False), 4.5)


def sun(p):
    small = p.mark is not None
    # The spear goes in at the upper right and comes out at the lower left: its rear half lies over the sun up to the wound.
    def shaft(a, b, w, tone="wood"): d = math.radians(128); u = (math.cos(d), math.sin(d)); v = (-u[1], u[0]); p.fill(tone, poly(*[(u[0] * r + v[0] * s * w / 2, u[1] * r + v[1] * s * w / 2) for r, s in ((a, -1), (b, -1), (b, 1), (a, 1))]), edge="line", w=5)
    def head():
        p.fill("steel", curve("0,-34! 15,-20 20,8 0,64! -20,8 -15,-20"), edge="line", w=5); p.fill("steeldark", curve("0,-34! 15,-20 20,8 0,64!")); p.fill("gold", poly((-9, -46), (9, -46), (12, -30), (-12, -30)), edge="line", w=4)
    shaft(90, 176, 13); p.group("rotate(38) translate(0,176)", head)
    for i in range(16):
        a = i * 22.5 + 11.25
        if i % 2: q = polar(84, a), polar(118, a + 13), polar(134, a - 15), polar(158, a + 9), polar(176, a - 1); p.fill("mid", lock(q, lambda t: 36 * (1 - t) ** .8 + 1, 22), edge="line", w=5); p.fill("dark", lock(q, lambda t: 36 * (1 - t) ** .8 + 1, 22, side=-1))
        else: b, c, t = polar(82, a - 13), polar(82, a + 13), polar(186, a); p.fill("light", poly(b, t, c), edge="line", w=5); p.fill("mid", poly(polar(82, a), t, c))
    p.fill("mid", circle(0, 0, 98), edge="line", w=6); p.fill("light", circle(0, 0, 88), edge="line", w=3 if not small else 0.1)
    if not small: p.fill("hi", curve("-80,-20 -60,-60 -20,-80 20,-80! -10,-60 -40,-30 -56,20!"))
    # The face: closed eyes, a long nose, a mouth turned down, and tears that run over the edge.
    def eye(): p.line("line", curve("18,-14 34,-2 52,-4 66,-18", False), 7); p.line("line", curve("16,-34 34,-50 54,-48 70,-36", False), 6); [p.line("line", f"M{x},{y} l{dx},9", 4) for x, y, dx in ((30, -3, -3), (42, -1, 1), (55, -6, 5)) if not small]
    p.both(eye); p.fill("mid", curve("-7,-44! 0,-46 7,-44! 9,0 18,24 0,34 -18,24 -9,0"), edge="line", w=4); p.line("line", curve("-26,62 -12,50 0,53 12,50 26,62", False), 7); p.line("line", curve("-10,68 0,72 10,68", False), 4)
    for x, y, k in (-42, 24, 1.), (42, 24, 1.), (-46, 62, .8), (47, 64, .8), (-34, 126, 1.25), (30, 140, 1.4), (2, 176, 1.1): p.fill("tear", curve(f"{x},{y - 22 * k}! {x + 10 * k},{y + 2 * k} {x},{y + 13 * k} {x - 10 * k},{y + 2 * k}"), edge="line", w=4); p.shade(circle(x - 3 * k, y + 3 * k, 2.6 * k), .8, "#fff")
    shaft(-196, -58, 13); p.fill("gold", *[poly(*[(x * math.cos(math.radians(38)) - y * math.sin(math.radians(38)), x * math.sin(math.radians(38)) + y * math.cos(math.radians(38))) for x, y in ((-11, r), (11, r), (11, r + 10), (-11, r + 10))]) for r in (-196, -120)], edge="line", w=4)
    p.fill("line", curve("20,-60! 34,-52 50,-32 54,-38! 58,-56 40,-72 26,-74!")) if False else None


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
    small = p.mark is not None; k = "M-26,-172 A176,176 0 1 0 128,114 A150,150 0 1 1 -26,-172 Z"
    p.fill("mid", k, edge="line", w=6); p.clip("mk", k)
    if not small:
        # Engraved like an old coin: hatching along the dark edge, seas and craters.
        p.out.append(f'<g clip-path="url(#mk)">'); p.fill("light", circle(-22, -14, 164)); p.fill("mid", circle(8, -28, 160)) ; p.fill("hi", circle(22, -34, 150)); 
        for i in range(74): a = 78 + i * 3.1; q0, q1 = polar(178, a, 0, 0), polar(150 - 10 * (i % 2) + 6, a, 0, 0); p.line("dark", f"M{q0[0]:.1f},{q0[1]:.1f} L{q1[0]:.1f},{q1[1]:.1f}", 2)
        for x, y, r in (-128, -28, 15), (-108, 58, 22), (-52, 122, 14), (-98, -92, 10), (-146, 22, 7), (-66, 88, 7), (8, 140, 10), (-84, 14, 8): p.fill("light", circle(x, y, r), edge="dark", w=2.6); p.fill("dark", f"M{x - r * .7:.1f},{y - r * .7:.1f} A{r},{r} 0 0 1 {x + r * .7:.1f},{y - r * .7:.1f} A{r * 1.2:.1f},{r * 1.2:.1f} 0 0 0 {x - r * .7:.1f},{y - r * .7:.1f} Z")
        p.out.append("</g>"); p.line("line", k, 6)
    # The phases of the moon rise through the opening.
    for i, (x, y, r) in enumerate(((96, -112, 11), (62, -58, 15), (52, 8, 19))) if False else (): p.fill("hi", circle(x, y, r))


def dragon(p):
    small = p.mark is not None
    def wing():
        m = curve("22,-30! 70,-96 128,-128 196,-142! 206,-92 202,-52 192,-14! 168,-26 150,-18 146,10! 124,-4 104,4 102,34! 80,18 60,26 40,44!"); p.fill("dark", m, edge="line", w=5)
        for tx, ty in (192, -14), (146, 10), (102, 34): p.line("mid", curve(f"126,-116 {(126 + tx) / 2 + 8},{(-116 + ty) / 2} {tx},{ty}", False), 7) if not small else p.line("line", curve(f"126,-116 {(126 + tx) / 2 + 8},{(-116 + ty) / 2} {tx},{ty}", False), 5)
        p.fill("light", lock(((24, -34), (70, -100), (126, -124), (198, -144)), lambda t: 17 * (1 - t) + 3), edge="line", w=4.5); p.fill("light", poly((122, -124), (128, -152), (138, -126)), edge="line", w=4)
    p.both(wing)
    def head():
        # Faces right, joined to the neck at (0, 0).
        for x0, y0, a, b, c, d in (4, -14, -20, -30, -48, -34), (-2, -4, -24, -10, -44, -6): p.fill("horn", lock(((x0, y0), (a, b), (c, d)), lambda t: 13 * (1 - t) + 1), edge="line", w=3.5)
        p.fill("light", curve("-10,16! -8,30 14,32 36,34 54,26! 40,20 26,14 18,6!"), edge="line", w=4); p.fill("tongue", curve("18,12! 36,14 56,8 64,14! 50,18 34,20!"))
        p.fill("hi", curve("-14,14! -18,-6 -4,-22 16,-24 34,-18 54,-14 66,-4 64,8! 58,8 56,16! 50,8 44,8! 42,14! 36,7 20,6 10,14 2,18!"), edge="line", w=4); p.fill("light", curve("-12,12! -6,2 14,4 34,2 62,6! 58,8 56,14! 50,8 36,7 20,6 10,14 2,18!"))
        p.fill("line", curve("10,-8! 20,-16 30,-12! 22,-4")); p.fill("eye", circle(20.5, -9.5, 2.8)); p.fill("line", circle(56, -5, 2.4))
    def neck(q, w0, w1, flip, turn, k):
        wd = lambda t: w0 + (w1 - w0) * t; p.fill("light", lock(q, wd, 24), edge="line", w=5); p.fill("mid", lock(q, wd, 24, side=flip))
        for i in range(1, 9 if not small else 0):
            t = i / 9; (x, y), (u, v) = bezier(q, t); w = wd(t) / 2 * -flip; p.line("line", f"M{x:.1f},{y:.1f} L{x + v * w * -1 * -1:.1f},{y - u * w:.1f}", 2.2)
        for i in range(2, 9):
            t = i / 9.5; (x, y), (u, v) = bezier(q, t); w = wd(t) / 2 * flip; bx, by = x + v * w, y - u * w; n = (v * flip, -u * flip); p.fill("horn", poly((bx - u * 7, by - v * 7), (bx + n[0] * 14 - u * 7, by + n[1] * 14 - v * 7), (bx + u * 6, by + v * 6)), edge="line", w=2.6)
        (x, y), _ = bezier(q, 1); p.group(f"translate({x:.1f},{y:.1f}) rotate({turn}) scale({k})", head)
    # The tail winds below, then the body, two heads on each side, and the claws with the thunderbolt.
    q = (0, 80), (70, 120), (30, 190), (-60, 170), (-104, 186), (-120, 142); p.fill("light", lock(q, lambda t: 42 * (1 - t) + 5, 30), edge="line", w=5); p.fill("mid", lock(q, lambda t: 42 * (1 - t) + 5, 30, side=1)); p.fill("horn", curve("-120,150! -142,146 -134,112! -122,124 -104,118! -104,140!"), edge="line", w=4)
    def necks(): neck(((20, 6), (96, 0), (70, -70), (134, -84)), 44, 24, 1, -8, 1.02)
    p.both(necks)
    def inner(): neck(((12, -10), (56, -70), (2, -120), (44, -176)), 46, 25, 1, -14, 1.02)
    p.both(inner)
    p.fill("light", curve("-40,-34 -52,20 -36,72 0,104 36,72 52,20 40,-34 0,-52"), edge="line", w=5)
    for i in range(6 if not small else 0): y = -22 + i * 20; w = (24, 28, 28, 25, 20, 12)[i]; p.fill("hi", curve(f"-{w},{y} 0,{y + 10} {w},{y}! {w - 2},{y + 16} 0,{y + 26} -{w - 2},{y + 16}!"), edge="line", w=2.6)
    bolt = poly((-150, 88), (-34, 62), (-26, 86), (52, 66), (60, 92), (154, 62), (46, 128), (38, 104), (-40, 126), (-48, 100)); p.fill("bolt", bolt, edge="line", w=5); p.fill("bolthi", poly((-128, 86), (-40, 68), (-32, 92), (46, 72), (54, 98), (110, 80), (50, 108), (42, 86), (-36, 106), (-44, 82))) if not small else None
    def arm():
        p.fill("light", curve("34,20! 62,24 74,48 66,74! 50,78 44,62 30,58!"), edge="line", w=4.5)
        for x in (48, 60, 72): p.fill("horn", lock(((x, 72), (x + 10, 92), (x - 2, 112)), lambda t: 13 * (1 - t) + 1), edge="line", w=3)
    p.both(arm)


def society(p):
    small = p.mark is not None
    if not small: p.fill("ink", circle(0, 0, 246)); p.fill("rim", circle(0, 0, 240)); p.fill("ink", circle(0, 0, 204)); p.fill("field", circle(0, 0, 200)); [p.line("rimdark", f"M{polar(212, a)[0]:.1f},{polar(212, a)[1]:.1f} L{polar(232, a)[0]:.1f},{polar(232, a)[1]:.1f}", 5, "butt") for a in range(0, 360, 6)]
    else: p.fill("rim", circle(0, 0, 246)); p.fill("ink", circle(0, 0, 208))
    # Three parallel bars run from each face of the pyramid to the ring.
    top, foot, half = -150, 112, 150
    def side():
        for i, y in enumerate((-62, -8, 46)):
            x = half * (y + 17 - top) / (foot - top); r = 202 if not small else 214; e = math.sqrt(r * r - max(y * y, (y + 34) ** 2)); p.fill("mid", poly((x - 20, y), (e, y), (e, y + 34), (x - 20, y + 34))); p.shade(poly((x - 20, y + 22), (e, y + 22), (e, y + 34), (x - 20, y + 34)), .25)
    p.both(side)
    p.fill("ink", poly((0, top - 34), (half + 32, foot + 18), (-half - 32, foot + 18))); p.fill("light", poly((0, top), (half, foot), (-half, foot))); p.fill("mid", poly((0, top), (half, foot), (34, foot))); p.fill("hi", poly((0, top), (-half, foot), (-half + 26, foot))) if not small else None
    for t in (.28, .52, .76) if not small else (): y = top + (foot - top) * t; w = half * t; p.line("line", f"M{-w:.0f},{y:.0f} L{34 * t:.0f},{y:.0f} L{w:.0f},{y:.0f}", 4, "butt")
    if small: p.line("ink", poly((0, top), (34, foot)), 9)


def helm(p):
    small = p.mark is not None
    # The curved blade of the scythe cups the helmet, with its grip at the lower right.
    blade = "M176,112 C120,206 -20,238 -120,176 C-190,132 -222,50 -206,-36 C-186,48 -140,112 -72,138 C6,166 92,148 140,86 Z"
    p.fill("steel", blade, edge="line", w=6); p.fill("steeldark", "M176,112 C120,206 -20,238 -120,176 C-190,132 -222,50 -206,-36 C-196,60 -150,132 -76,164 C14,196 110,172 156,98 Z"); p.group("translate(160,96) rotate(-52)", lambda: (p.fill("wood", poly((-13, -4), (13, -4), (11, 92), (-11, 92)), edge="line", w=5), [p.line("line", f"M-11,{y} L11,{y + 8}", 4) for y in (20, 38, 56, 74)]))
    # Spikes of a sunburst, rising from the crown.
    for i in list(range(0, 11, 2)) + list(range(1, 10, 2)): a = -90 + (i - 5) * 19; long = i % 2; r = (212 if long else 178) - abs(i - 5) * 4; x, y = 0, -18; b, c, t = polar(74, a - 10, x, y), polar(74, a + 10, x, y), polar(r, a, x, y); p.fill("light" if long else "mid", poly(b, t, c), edge="line", w=5); p.fill("dark", poly(polar(74, a, x, y), t, c)) if not small else None
    dome = curve("0,-118! 46,-112 82,-80 94,-30 90,30 78,84 60,132! 40,122 26,96! 0,84! -26,96! -40,122 -60,132! -78,84 -90,30 -94,-30 -82,-80 -46,-112"); p.fill("mid", dome, edge="line", w=6)
    def half():
        p.fill("light", curve("8,-108! 40,-100 68,-74 80,-30! 60,-40 36,-40 8,-22!")); p.fill("dark", curve("80,-26! 86,20 74,82 60,126! 54,96 58,50 70,16!"))
        # Eyes that glow through angry slits, and the long gap that parts the cheeks.
        p.fill("line", curve("10,-6! 40,-18 74,-22 82,-16! 76,10 58,26 34,26 14,14!")); p.fill("eye", curve("24,4! 44,-6 66,-10! 60,8 46,16 34,14!"))
        p.fill("line", curve("0,18! 12,22 22,34! 18,70 12,94! 0,86!")); [p.fill("line", poly((x, 62), (x + 7, 60), (x + 4, 92), (x - 1, 92))) for x in (34, 48) if not small]
        p.line("line", curve("12,-24 44,-40 82,-36", False), 5)
    p.both(half); p.fill("hi", poly((-9, -122), (9, -122), (13, -10), (0, 30), (-13, -10)), edge="line", w=5)
    for x, y, k in (52, -196, 1.), (-93, -178, .9), (-18, -206, .8): p.fill("light", curve(f"{x},{y - 16 * k}! {x + 7 * k},{y + 2 * k} {x},{y + 10 * k} {x - 7 * k},{y + 2 * k}")) if False else None


GOLD = dict(rim="#fff0b0", rimdark="#8a5a12"); SILVER = dict(rim="#f4f8ff", rimdark="#5d6f8c")

CRESTS = {
    "augustus": dict(draw=lion, at=(256, 236, .83), mark=(256, 250, 1.12), gap=("line", "dark", "eye"), skip=(), tones=dict(line="#33060a", deep="#7a0f16", dark="#5a0a10", mid="#a5161c", light="#c92a27", hi="#e2503c", bone="#fff0cf", eye="#ffd44d", nose="#7a2a2a", tongue="#c94a45"),
        shield=dict(field="#ffd868", deep="#c98a1c", rim="#fff0b0", rimdark="#8a5a12", ink="#2a0a08", pattern=lozenges("#7a4a00", .13))),
    "bellona": dict(draw=eagle, at=(256, 254, .82), mark=(256, 256, 1.17), gap=("line", "eye", "dark"), skip=("dark",), tones=dict(line="#0a1734", dark="#8ba3c8", mid="#b4c6e0", light="#d5e1f2", hi="#f6faff", claw="#f2c14a", eye="#ffdf70"),
        shield=dict(field="#2f7be8", deep="#0f3283", **SILVER, ink="#081230", pattern=lozenges("#ffffff", .09))),
    "julii": dict(draw=sun, at=(256, 238, .86), mark=(256, 256, 1.14), gap=("line",), skip=("dark",), tones=dict(line="#1a0702", dark="#c23c0a", mid="#ee6414", light="#ff9130", hi="#ffb765", steel="#eef2f8", steeldark="#a3afc0", wood="#7c3416", gold="#ffc95c", tear="#d8230f"),
        shield=dict(field="#2c2728", deep="#0b090a", rim="#ffb35e", rimdark="#8a3208", ink="#120503", pattern=lozenges("#ff7a1f", .10))),
    "telemanus": dict(draw=fox, at=(256, 250, .84), mark=(256, 256, 1.16), gap=("line", "eye", "dark"), skip=(), tones=dict(line="#2a070a", deep="#7d1519", dark="#4a0b10", mid="#a82023", light="#cc3a2e", hi="#e8644a", cream="#fff1da", eye="#ffc638"),
        shield=dict(field="#f3e6cd", deep="#c9ae85", rim="#d8574a", rimdark="#5a0d12", ink="#2a070a", pattern=lozenges("#7d1519", .10))),
    "lune": dict(draw=moon, at=(262, 246, .9), mark=(262, 262, 1.3), gap=("line",), skip=(), tones=dict(line="#160a2e", dark="#a8741c", mid="#d9a437", light="#f0c65a", hi="#ffe7a0"),
        shield=dict(field="#4a3488", deep="#150d30", rim="#ffffff", rimdark="#8f7cc4", ink="#0d0720", pattern=lozenges("#ffffff", .06))),
    "raa": dict(draw=dragon, at=(256, 250, .88), mark=(256, 256, 1.16), gap=("line", "eye"), skip=(), tones=dict(line="#101a26", dark="#7f95a8", mid="#b9c9d6", light="#e3ecf2", hi="#ffffff", horn="#93a9ba", eye="#ffd76a", tongue="#c25a5a", bolt="#ffc83c", bolthi="#fff0a8"),
        shield=dict(field="#52687c", deep="#17212d", rim="#ffffff", rimdark="#7f95a8", ink="#0b121b", pattern=lozenges("#ffffff", .07))),
    "society": dict(draw=society, at=(256, 256, 1.), gap=("ink", "line"), skip=(), tones=dict(ink="#0a0b10", field="#171a26", line="#7a500f", mid="#c8902a", light="#f0c14c", hi="#ffe49a", rim="#e2ad3e", rimdark="#8a5a12")),
    "rising": dict(draw=helm, at=(268, 276, 1.), mark=(272, 280, 1.12), gap=("line", "eye"), skip=("dark",), tones=dict(line="#14060a", dark="#7c0c18", mid="#bb1526", light="#ea2440", hi="#ff6070", steel="#eef0f4", steeldark="#9aa3b2", wood="#6a4632", eye="#ffd35a")),
}


def build(name):
    c = CRESTS[name]; x, y, k = c["at"]; at = f'<g transform="translate({x},{y}) scale({k})">'
    p = Pen(c["tones"]); c["draw"](p); body = at + "".join(p.out) + "</g>"
    if "shield" in c: body = shield(**c["shield"], body=body)
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512">{{}}</svg>\n'; SRC.mkdir(exist_ok=True)
    (SRC / f"{name}.svg").write_text(svg.format(body))
    m = Pen({}, c["gap"], c["skip"]); c["draw"](m); x, y, k = c.get("mark", c["at"])
    (SRC / f"{name}_mark.svg").write_text(svg.format(f'<mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="512" height="512"><g transform="translate({x},{y}) scale({k})">{"".join(m.out)}</g></mask><rect width="512" height="512" fill="#fff" mask="url(#m)"/>'))
    for n in name, name + "_mark": subprocess.run(["rsvg-convert", "-w", "512", "-h", "512", str(SRC / f"{n}.svg"), "-o", str(OUT / f"{n}.png")], check=True)


if __name__ == "__main__":
    for n in sys.argv[1:] or CRESTS: build(n)
