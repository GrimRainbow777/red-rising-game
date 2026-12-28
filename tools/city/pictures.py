#!/usr/bin/env python3
"""Paints the two small pictures of the city kit: leaves.png (foliage cards) and emblem.png (the stand-in for flags).

    python3 tools/city/pictures.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "city")
S = 2           # drawn larger, then made smaller
H = 512 * S     # one of four pictures


def blade(d, x, y, a, l, w, c):
    p = []
    for i in range(13):
        t = i / 12
        s = math.sin(t * math.pi) ** .8 * w / 2
        p.append((t * l, s))
    q = p + [(u, -v) for u, v in p[::-1]]
    ca, sa = math.cos(a), math.sin(a)
    d.polygon([(x + u * ca - v * sa, y + u * sa + v * ca) for u, v in q], fill=c)


def tone(r, base, k):
    j = r.uniform(-.12, .12)
    return tuple(int(max(0, min(255, v * (k + j)))) for v in base) + (255,)


def cloud(seed, base):
    """A round cluster of leaves, dark inside and light at the top."""
    r = random.Random(seed)
    im = Image.new("RGBA", (H, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    lumps = [(r.uniform(.26, .74), r.uniform(.28, .72), r.uniform(.13, .24)) for _ in range(9)] + [(.5, .5, .28)]
    n = 1700
    for i in range(n):
        cx, cy, cr = r.choice(lumps)
        a, q = r.uniform(0, 2 * math.pi), cr * math.sqrt(r.random()) * 1.08
        x, y = cx + q * math.cos(a), cy + q * math.sin(a)
        lit = .55 + .45 * i / n + .35 * (.5 - y)
        blade(d, x * H, y * H, r.uniform(0, 6.3), H * r.uniform(.045, .075), H * r.uniform(.018, .030), tone(r, base, lit))
    return im


def cypress():
    r = random.Random(3)
    im = Image.new("RGBA", (H, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    n = 2600
    for i in range(n):
        t = r.random() ** .8
        half = .40 * math.sin(min(1, (1 - t) * 1.5) * math.pi / 2) ** 1.1 * (.35 + .65 * min(1, t * 6))
        x = .5 + half * r.uniform(-1, 1)
        lit = .5 + .5 * i / n + .15 * (x - .5)
        blade(d, x * H, (1 - t) * H * .97 + H * .015, -math.pi / 2 + r.uniform(-.5, .5) + (x - .5) * .8, H * r.uniform(.03, .06), H * .012, tone(r, (52, 78, 44), lit))
    return im


def frond():
    r = random.Random(4)
    im = Image.new("RGBA", (H, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.line([(0, H / 2), (H * .97, H / 2)], fill=(120, 128, 60, 255), width=int(H * .022))
    for i in range(64):
        t = .04 + i / 64 * .93
        l = H * .47 * math.sin(min(1, (1.06 - t) * 1.7) * math.pi / 2) * min(1, .35 + t * 3) * (1 if t < .8 else (1.02 - t) / .22)
        for s in (-1, 1):
            blade(d, t * H, H / 2, s * (1.15 - t * .5) + r.uniform(-.06, .06), l, H * .024, tone(r, (92, 126, 54), .75 + .3 * r.random()))
    return im


def leaves():
    im = Image.new("RGBA", (2 * H, 2 * H), (0, 0, 0, 0))
    im.paste(cypress(), (0, 0))
    im.paste(frond(), (H, 0))
    im.paste(cloud(1, (92, 122, 58)), (0, H))
    im.paste(cloud(2, (106, 128, 62)), (H, H))
    im = im.resize((1024, 1024), Image.LANCZOS)
    # the empty part takes the color of the leaves around it, so that no dark edge shows
    a = im.getchannel("A")
    fill = im
    for k in (2, 4, 8, 16, 32):
        g = im.filter(ImageFilter.GaussianBlur(k))
        ga = g.getchannel("A").point(lambda v: 255 if v > 6 else 0)
        fill = Image.composite(fill, g, fill.getchannel("A").point(lambda v: 255 if v > 128 else 0)) if k == 2 else fill
        im2 = Image.composite(g.convert("RGB"), Image.new("RGB", im.size, (84, 110, 54)), ga)
        break
    rgb = Image.composite(im.convert("RGB"), im2, a.point(lambda v: 255 if v > 200 else 0))
    rgb.putalpha(a)
    rgb.save(os.path.join(OUT, "leaves.webp"), quality=88, method=5, exact=True)


def emblem():
    """A rising sun over two wings of laurel. Made for this game."""
    n = 1024
    im = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(im)
    c = n / 2
    for i in range(12):
        a = i * math.pi / 6
        w = .055 if i % 2 else .085
        l = .22 if i % 2 else .29
        p = lambda q, r: (c + math.cos(q) * r * n, c * .86 + math.sin(q) * r * n)
        d.polygon([p(a - w * 1.9, .135), p(a, l), p(a + w * 1.9, .135)], fill=255)
    d.ellipse([c - .105 * n, c * .86 - .105 * n, c + .105 * n, c * .86 + .105 * n], fill=255)
    for s in (-1, 1):
        for i in range(9):
            a = math.pi / 2 - s * (.22 + i * .235)
            r = .385 * n
            x, y = c + math.cos(a) * r, c * .92 + math.sin(a) * r
            t = a - s * math.pi / 2
            for k in (-.55, .45):
                l, w = n * (.105 - i * .003), n * .036
                p = []
                for j in range(13):
                    u = j / 12
                    p.append((u * l, math.sin(u * math.pi) * w / 2))
                p += [(u, -v) for u, v in p[::-1]]
                ca, sa = math.cos(t + k), math.sin(t + k)
                d.polygon([(x + u * ca - v * sa, y + u * sa + v * ca) for u, v in p], fill=255)
    im = im.resize((256, 256), Image.LANCZOS)
    out = Image.new("RGBA", (256, 256), (255, 255, 255, 0))
    out.putalpha(im)
    out.save(os.path.join(OUT, "emblem.png"), optimize=True)


if __name__ == "__main__":
    leaves()
    emblem()
