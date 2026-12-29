"""Draws the Sigils of the fourteen Colors as white SVG icons: one pen width, straight cuts, circles, arrows and short bars.

usage: python make_sigils.py path/to/assets/sigils
"""
import math, pathlib, sys

PEN = 32


def line(*pts, w=PEN, close=False): return f'<path d="M{" L".join(f"{x:.1f},{y:.1f}" for x, y in pts)}{" Z" if close else ""}" stroke-width="{w}"/>'
def fill(*pts): return f'<path d="M{" L".join(f"{x:.1f},{y:.1f}" for x, y in pts)} Z" fill="#fff" stroke="none"/>'
def ring(x, y, r, w=PEN): return f'<circle cx="{x}" cy="{y}" r="{r}" stroke-width="{w}"/>'
def disc(x, y, r): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="#fff" stroke="none"/>'
def polar(x, y, r, deg): return x + r * math.cos(math.radians(deg)), y - r * math.sin(math.radians(deg))
def arc(x, y, r, a, b, w=PEN):
    """A piece of a circle, counterclockwise from angle a to angle b, with 0 to the right and 90 up."""
    p, q = polar(x, y, r, a), polar(x, y, r, b)
    return f'<path d="M{p[0]:.1f},{p[1]:.1f} A{r},{r} 0 {int((b - a) % 360 > 180)} 0 {q[0]:.1f},{q[1]:.1f}" stroke-width="{w}"/>'
def arrow(x, y, deg, length, head=74, w=PEN):
    """An arrow from (x, y) in a direction. The head is filled and a little longer than wide."""
    d = math.radians(deg); u, v = (math.cos(d), -math.sin(d)), (math.sin(d), math.cos(d)); tip = x + u[0] * length, y + u[1] * length; foot = tip[0] - u[0] * head, tip[1] - u[1] * head; s = head * .56
    return line((x, y), (foot[0] + u[0] * 4, foot[1] + u[1] * 4), w=w) + fill(tip, (foot[0] + v[0] * s, foot[1] + v[1] * s), (foot[0] - v[0] * s, foot[1] - v[1] * s))
def bars(x, ys, half=48): return "".join(line((x - half, y), (x + half, y), w=26) for y in ys)


def gold():
    # A disc with a triangle cut out of it, on a short foot, between wings of straight bars that get shorter downward.
    out = '<path fill="#fff" stroke="none" fill-rule="evenodd" d="M256,142 a96,96 0 1 0 .1,0 Z M256,172 L312,276 L200,276 Z"/>' + fill((232, 324), (280, 324), (300, 398), (212, 398))
    for y, a, b in (150, 104, 254), (196, 116, 226), (242, 118, 196), (288, 106, 162):
        for s in (-1, 1): out += fill((256 + s * a, y - 15), (256 + s * b, y - 15), (256 + s * (b - 22), y + 15), (256 + s * a, y + 15))
    return out
def silver(): return arrow(256, 330, 90, 296) + arrow(238, 336, 128, 262, 70) + arrow(274, 336, 52, 262, 70) + '<path fill="#fff" stroke="none" d="M190,372 A66,66 0 0 1 322,372 Z"/>' + line((120, 356), (256, 476), (392, 356))
def white(): return arrow(256, 490, 90, 474) + ring(256, 172, 92, 28) + ring(256, 320, 60, 28) + ring(256, 424, 38, 26)
def copper(): return line((96, 60), (416, 452), w=24) + line((416, 60), (96, 452), w=24) + fill((180, 163), (332, 163), (256, 256)) + fill((180, 349), (332, 349), (256, 256)) + arc(256, 256, 168, 128, 232) + arc(256, 256, 168, -52, 52)
def blue(): return arrow(256, 420, 90, 404) + line((112, 128), (112, 262), (400, 262), (400, 128)) + arrow(112, 200, 90, 160) + arrow(400, 200, 90, 160) + bars(256, [330, 384], 70) + fill((206, 424), (306, 424), (306, 492), (206, 492))
def yellow(): return line((40, 74), (472, 74), (256, 462), close=True, w=28) + fill((132, 134), (380, 134), (256, 356))
def green(): return ring(256, 344, 86) + arc(256, 344, 152, -20, 200) + line((256, 192), (256, 24)) + bars(256, [68, 128], 72)
def violet(): return ring(256, 226, 78) + "".join(arrow(*polar(256, 226, 78, a), a, 186) for a in (35, 145, 270))
def orange():
    n, pts = 12, []
    for i in range(n):
        for off, r in ((-9.5, 178), (-6, 226), (6, 226), (9.5, 178)): pts.append(polar(256, 256, r, i * 360 / n + off))
    return f'<path fill="#fff" stroke="none" fill-rule="evenodd" d="M{" L".join(f"{x:.1f},{y:.1f}" for x, y in pts)} Z M256,118 a138,138 0 1 0 .1,0 Z"/>'
def gray(): return ring(256, 288, 74) + arc(256, 70, 144, 192, 348) + arc(256, 288, 142, 148, 392) + line((256, 430), (256, 494)) + line((256, 214), (256, 180), w=26)
def brown():
    c, d, r = math.cos(math.radians(45)), 30, 206; out = ring(256, 256, r)
    for s in (-1, 1):
        for a in (45, 135):
            u = polar(0, 0, 1, a); v = (-u[1] * d * s, u[0] * d * s); k = math.sqrt(r * r - d * d)
            out += line((256 + u[0] * k + v[0], 256 + u[1] * k + v[1]), (256 - u[0] * k + v[0], 256 - u[1] * k + v[1]), w=22)
    return out
def obsidian(): return '<path fill="#fff" stroke="none" d="M22,150 A236,236 0 0 0 490,150 A262,176 0 0 1 22,150 Z"/>'
def pink(): return line((196, 432), (52, 432), (256, 70), (460, 432), (316, 432)) + disc(256, 424, 34)
def red(): return ring(256, 244, 84) + arrow(256, 328, 270, 166, 84) + line((256, 160), (256, 18)) + bars(256, [56, 110], 72)


if __name__ == "__main__":
    out = pathlib.Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    for f in (gold, silver, white, copper, blue, yellow, green, violet, orange, gray, brown, obsidian, pink, red):
        (out / f"{f.__name__}.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 512 512"><g fill="none" stroke="#fff" stroke-linejoin="miter" stroke-miterlimit="6">{f()}</g></svg>\n')
