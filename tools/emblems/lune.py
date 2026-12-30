"""House Lune: a great crescent of pale gold with the real relief of the Moon, in its arms a veiled woman, below it rays like blades, on violet enamel."""
from relief import *

# ------------------------------------------------ the moon
# The crescent lies between two circles. Its horns rise by RISE degrees above the middle of the outer one.
MX, MY, R1, RISE, THICK = 512.0, 281.0, 285.0, 36.0, 142.0
_c, _s = R1 * math.cos(math.radians(RISE)), R1 * math.sin(math.radians(RISE))
DROP = (_c * _c + _s * _s - (R1 - THICK) ** 2) / (2 * (R1 - THICK) + 2 * _s); R2 = R1 - THICK + DROP; IY = MY - DROP        # the inner circle goes through both tips
SHEATH = 108.0                                  # degrees from straight below: from here on the horn is capped with plain gold

def spot(a, inner=False, off=0.0):
    """A point on the edge of the crescent, a degrees from straight below around the middle of its own circle, off units into the metal."""
    q = math.radians(a); return (MX + (R2 + off) * math.sin(q), IY + (R2 + off) * math.cos(q)) if inner else (MX + (R1 - off) * math.sin(q), MY + (R1 - off) * math.cos(q))

def crescent(r):
    """Distances for every point: into the crescent from outside, from inside, its width there, and the angle from straight below."""
    X, Y = r.grid(); d1 = R1 - np.hypot(X - MX, Y - MY); d2 = np.hypot(X - MX, Y - IY) - R2; return X, Y, d1.astype(F), d2.astype(F), np.maximum(d1 + d2, .5).astype(F), np.degrees(np.arctan2(X - MX, Y - MY)).astype(F)

def field(r, box, f, **put):
    """A free form: f(x, y) in own coordinates gives the height and the distance inside its outline."""
    x0, y0, x1, y1 = box
    for m, z in r.frames:
        got = r._window(r._map(m, np.array([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], float)), 0)
        if got: w, X, Y = got; i = np.linalg.inv(m); h, d = f((i[0, 0] * X + i[0, 1] * Y + i[0, 2]).astype(F), (i[1, 0] * X + i[1, 1] * Y + i[1, 2]).astype(F)); r._put(w, (h * z).astype(F), put.get("how", "lay"), put.get("k", 8) * z, put.get("groove", 4) * z, put.get("reach", 3) * z, (d * z).astype(F), put.get("ink"))

# The near side of the Moon, south below: what lies in the crescent is the real south with Tycho and its rays, and the seas at both limbs. Latitude, longitude, size.
SEAS = [(-24, -39, 8), (-20, -15, 11), (-10, -24, 8), (6, -50, 15), (-9, -46, 9), (20, -58, 13), (-5, -69, 4), (-15, 35, 7), (-3, 51, 9.5), (-13, 52, 6), (9, 31, 13), (17, 59, 8.5), (-1, 68, 4), (13, 69, 3)]
CRATERS = [(-58, -14, 225), (-67, -69, 290), (-32, -5, 230), (-44, -55, 215), (-45, 41, 190), (-25, 60, 177), (-50, -6, 150), (-16, 62, 147), (-49, -22, 145), (-43, -35, 132), (-33, 1, 128), (-9, 61, 127), (-41, 6, 126), (-55, 33, 126), (-36, 60, 125), (28, 56, 126), (-53, -57, 120), (-70, -6, 114), (-42, 14, 114),
           (-60, -28, 110), (-17, -40, 110), (2, -67, 106), (-68, 27, 98), (-24, 17, 98), (-30, -14, 97), (-55, 43, 96), (-67, 4, 95), (-53, 39, 89), (-40, 43, 88), (-30, 32, 88), (-34, 13, 88), (-29, -56, 87), (-43, -11, 124), (-32, 22, 84), (-21, -49, 84), (-29, 56, 83), 
           (-63, 30, 78), (-32, 54, 75), (-37, 47, 70), (21, 46, 64), (6, 46, 56), (16, 47, 34), (24, -47, 44), (8, -38, 36), (-52, -40, 90), (-39, 28, 64)]

def direction(lat, lon): a, o = np.radians(lat), np.radians(lon); return np.stack([np.cos(a) * np.sin(o), np.sin(a), np.cos(a) * np.cos(o)], -1)
def place(lat, lon): v = direction(lat, lon); return MX + v[0] * R1 * 1.01, MY - v[1] * R1 * 1.01

def terrain(r, X, Y, skin):
    """Seas, craters and the rays of Tycho, as heights to add to the smooth crescent. Everything is measured on the ball, so craters turn into narrow rings near the limb."""
    x, y = (X - MX) / R1 / 1.01, (MY - Y) / R1 / 1.01; P = np.stack([x, y, np.sqrt(np.maximum(1 - x * x - y * y, .0))], -1).astype(F); g = np.random.default_rng(11); n = r.n; T = np.zeros((n, n), F)
    soft = lambda m, seed: cv2.resize(np.random.default_rng(seed).normal(0, 1, (m, m)).astype(F), (n, n), interpolation=cv2.INTER_CUBIC)
    warp = soft(26, 2) * .55 + soft(60, 3) * .3; sea = np.full((n, n), -9, F)
    for la, lo, q in SEAS: sea = np.maximum(sea, q - np.degrees(np.arccos(np.clip(P @ direction(la, lo).astype(F), -1, 1))))
    sea = smooth(-.7, .9, sea + 1.3 * warp); T += (soft(34, 4) * .9 + soft(80, 5) * .5) * (1 - sea) * .8 - 9 * sea + sea * .4 * soft(40, 7)
    tiny = []
    while len(tiny) < 90:
        a, u = g.uniform(-124, 124), g.uniform(0, 1); q = math.radians(a); e = R1 * math.sqrt(g.uniform(.2, .93)); p = (MX + e * math.sin(q), MY + e * math.cos(q))
        if math.hypot(p[0] - MX, p[1] - IY) < R2 + 8: continue
        i, j = int(p[1] * r.k), int(p[0] * r.k)
        if not (0 <= i < n and 0 <= j < n) or (sea[i, j] > .4 and g.uniform() > .14): continue
        v = P[i, j]; tiny.append((math.degrees(math.asin(np.clip(v[1], -1, 1))), math.degrees(math.atan2(v[0], v[2])), 24 + 26 * u ** 3))
    for i, (la, lo, km) in enumerate(CRATERS + tiny):
        v = direction(la, lo).astype(F); big = km / 2 / 1737 * (1.5 if km > 60 else 1.6); cx, cy = place(la, lo); e = big * R1 * 2.4 + 3; got = r._window(np.array([(cx - e, cy - e), (cx + e, cy + e)]), 0)
        if not got: continue
        w, _, _ = got; q = np.arccos(np.clip(P[w] @ v, -1, 1)) / big; size = big * R1; r.count += i < len(CRATERS); deep, high = .50 * size ** .82, .36 * size ** .82; worn = .7 if km > 150 else 1
        ring = np.where(q < 1, smooth(.62, 1, q), np.exp(-(np.maximum(q - 1, 0) / .30) ** 1.2)); z = np.where(q < 1, -deep * (1 - ring) + high * ring, high * ring) * worn
        if 70 < km < 200: z = z + high * 1.1 * np.exp(-(q / .17) ** 2)                                                  # the peak in the middle
        T[w] = T[w] * (1 - .86 * smooth(1.12, .9, q)) + z
    # Tycho throws bright rays over the whole south.
    v = direction(-43, -11); u = np.cross((0, 1, 0), v); u /= np.linalg.norm(u); t = np.cross(v, u); dots = (P @ v.astype(F), P @ u.astype(F), P @ t.astype(F)); far = np.arccos(np.clip(dots[0], -1, 1)); way = np.degrees(np.arctan2(dots[2], dots[1])); ray = np.zeros((n, n), F); near = .052
    for a, l, b in ((8, .95, 2.0), (31, .62, 1.6), (-14, 1.05, 2.2), (-38, .60, 1.6), (62, .5, 1.6), (172, .85, 2.0), (196, 1.0, 2.2), (150, .7, 1.7), (222, .55, 1.6), (118, .45, 1.5), (-68, .42, 1.6), (-100, .30, 1.6), (90, .42, 1.4), (248, .36, 1.6)):
        off = (way - a + 180) % 360 - 180; ray = np.maximum(ray, np.exp(-(off / (b * 1.7 * (.45 + .11 / np.maximum(far, .06)))) ** 2) * smooth(near, near + .03, far) * smooth(l, l * .5, far)); r.count += 1
    T += ray * 1.1; return np.where(skin, T, 0), sea, ray

def moon(r):
    """The body: a scale of degrees along the outer edge, the relief, a setting with stones along the inner edge, plain gold on the horns."""
    X, Y, d1, d2, W, A = crescent(r); cap = np.abs(A) > SHEATH; b1 = np.where(cap, 0, np.minimum(17, W * .17)); b2 = np.where(cap, 0, np.minimum(24, W * .25)); e1, e2 = d1 - b1, d2 - b2; w = np.maximum(e1 + e2, .5)
    c = np.clip(e2 / w, 0, 1) * 2 - 1; f = np.maximum(0, 1 - np.abs(c) ** 2.5) ** .5; f = np.where(cap, .45 * f + .55 * (1 - np.abs(c)), f); band = 50 + np.minimum(W * .14, 14); z = np.where((e1 > 0) & (e2 > 0), band - 9 + np.minimum(w * .62, 70) * f, band)
    # Cords on both sides of the two bands.
    for d, b in ((d1, b1), (d2, b2)): z += np.where(cap, 0, 7 * np.exp(-((d - 3.2) / 2.3) ** 2) + 7 * np.exp(-((d - b + 2.2) / 2.0) ** 2))
    edge = np.minimum(d1, d2); z = z - 4.5 * np.maximum(-edge, 0) - 5 * np.exp(-np.maximum(edge, 0) / 1.6); r.stuff = "moon"; r._put((slice(None), slice(None)), z.astype(F), "lay", 0, 14, 8, edge, 6)
    skin = (e1 > 2) & (e2 > 2) & ~cap & (edge > 0); T, sea, ray = terrain(r, X, Y, skin); fade = smooth(0, 9, np.minimum(e1, e2)); r.H += (T * fade).astype(F)
    on = edge > 0; r.S[on & ((d1 < b1) | (d2 < b2) | cap)] = r._id("band"); r.S[skin & (sea > .5)] = r._id("sea"); r.S[skin & (ray > .45) & (sea < .5)] = r._id("ray"); r.skin = skin
    # The scale: a tick for every two degrees, a longer one for every ten.
    for i, a in enumerate(np.arange(-SHEATH + 4, SHEATH - 3, 2.0)):
        w0 = float(np.interp(abs(a), (0, 60, 90, 98), (17, 16, 11.5, 9))); r.carve([spot(a, off=w0 * (.30 if i % 5 == 0 else .52)), spot(a, off=w0 * .80)], 1.25 if i % 5 else 1.7, 5.5)
    # Stones along the inner edge, smaller towards the horns: violet ones, a bead of gold between two.
    a, last = 0.0, 0; stones = []
    while a < 124:
        q = math.radians(a); wide = float(np.interp(a, (0, 50, 80, 105, 124), (24, 23, 18, 12, 8))); size = wide * .27; stones.append((a, wide, size)); a += math.degrees((size * 2.95 + 1) / R2)
    for a, wide, size in stones:
        for s in ((1,) if a == 0 else (1, -1)):
            x, y = spot(s * a, True, wide * .49); th = math.degrees(math.atan2(x - MX, y - MY))
            if abs(th) > SHEATH - 3: continue
            r.stuff = "band"; r.blob(x, y, size + 2.2, size + 2.2, 64, 9, how="lay", groove=3, reach=2); r.stuff = "stone"; r.blob(x, y, size, size, 72, 12, how="lay", groove=2.5, reach=1.2); r.stuff = "band"
            x, y = spot(s * (a + math.degrees(size * 1.49 / R2)), True, wide * .49)
            for e in (-1, 1): r.blob(x + math.sin(math.radians(a)) * s * e * wide * .15, y + math.cos(math.radians(a)) * e * wide * .15, size * .30, size * .30, 63, 5, how="lay", groove=2, reach=1.2)
    # The caps of the horns: collars, and lines that run into the point.
    with r.both():
        for a, w, h in ((SHEATH - .5, 3.2, 13), (SHEATH + 3, 1.6, 9)):
            p = np.array(spot(a)); d = np.array([MX, MY]) - p; d /= np.hypot(*d); wide = next((q for q in np.arange(4, 90, .5) if np.hypot(*(p + d * q - [MX, IY])) < R2), 40); q = p + d * wide
            r.stroke([tuple(p + d * 1), tuple((p + q) / 2 + [0, 1.5]), tuple(q - d * 1)], w, (8, h, 8), (58, 62, 58), groove=5, reach=3)
        r.carve([spot(SHEATH + 7, off=13), spot(SHEATH + 11, off=9), spot(124, off=1)], (.8, 2.0, .6), (1.5, 4, 1))

# ------------------------------------------------ behind it
def blades(r):
    """Light as metal: rays from the middle of the moon, long ones down to the point, short ones into the upper corners. Thin needles with a pearl stand between them."""
    r.stuff = "ray2"; hub = np.array([MX, MY]); at = lambda a, q: hub + q * np.array([math.sin(math.radians(a)), math.cos(math.radians(a))])
    with r.both():
        for a, q, w in ((26.5, 366, 9), (106.5, 398, 8), (17.6, 432, 12), (8.8, 506, 14)):
            r.stroke(np.array([at(a, 262), at(a, 300), at(a, q)]), (w, w, .4), lambda t, w=w: w * 1.7 * (1 - t) ** .8 + 1, (18, 24, 12), ridge=1, groove=7, reach=4, ink=5); n = np.array([math.cos(math.radians(a)), -math.sin(math.radians(a))])
            for e in (-1, 1): r.carve(np.array([at(a, 270) + n * e * w * .52, at(a, 270 + (q - 270) * .45) + n * e * w * .46, at(a, 270 + (q - 270) * .86)]), (1.1, 1.3, .5), (2.2, 2.4, .5))
        for a, q in ((22, 344), (13.2, 396), (4.4, 446), (99.5, 346), (113, 336)): r.stuff = "ray2"; r.stroke(np.array([at(a, 262), at(a, q)]), (3, 1.4), (5, 3), 14, ridge=.4, groove=4, reach=3, ink=4); r.stuff = "pearl"; x, y = at(a, q); r.blob(x, y, 5, 5, 20, 8, how="lay", groove=4, reach=2.5, ink=3)
    r.stuff = "ray2"; r.stroke("512,540 512,620 512,884", (17, 18, .5), lambda t: 30 * (1 - t) ** .8 + 1, (26, 34, 20), ridge=1, groove=8, reach=5, ink=5)
    for e in (-1, 1): r.carve(np.array([(512 + e * 10, 590), (512 + e * 9, 690), (512, 846)]), (1.3, 1.5, .5), (2.6, 2.8, .5))

def orbits(r):
    """Fine circles like those of an astrolabe that repeat the inner curve, with the Earth as a small ball and a few bodies on them.
    They belong to the badge: drawn last, without grooves, so that they pass below the woman."""
    r.stuff = "wire"; ring = lambda q, a, b, n=70: np.stack([MX + q * np.sin(np.radians(np.linspace(a, b, n))), IY + q * np.cos(np.radians(np.linspace(a, b, n)))], 1)
    for q, w in ((R2 - 30, 1.7), (R2 - 56, 1.2)): r.stroke(ring(q, -101, 101), w, w * 2.4, 6, groove=0)
    for a in np.arange(-99, 100, 3.0): r.stroke(np.array([ring(R2 - 30, a, a, 1)[0], ring(R2 - (39 if round((a + 99) / 3) % 5 else 45), a, a, 1)[0]]), .8, 2.2, 5, groove=0)
    for q, a, w in ((R2 - 56, -62, 4), (R2 - 56, 84, 3.4), (R2 - 30, -83, 3.4)): r.stuff = "pearl"; x, y = ring(q, a, a, 1)[0]; r.blob(x, y, w, w, 18, 9, how="lay", groove=4, reach=2.5)
    x, y = ring(R2 - 43, 63, 63, 1)[0]; r.stuff = "wire"; r.blob(x, y, 14, 14, 17, 4, how="lay", groove=5, reach=3); r.stuff = "earth"; r.blob(x, y, 11, 11, 33, 20, how="lay", groove=3, reach=1.6)
    r.stuff = "land"
    for u, v, a, b, t in ((-3, -4, 5, 3.4, 30), (4, 3, 3.6, 4.6, -20), (5, -5, 2.4, 2, 0), (-5, 5, 2.6, 2, 0)): r.tint([(x + u + a * math.cos(o) * math.cos(t) - b * math.sin(o) * math.sin(t), y + v + a * math.cos(o) * math.sin(t) + b * math.sin(o) * math.cos(t)) for o in np.linspace(0, 6.28, 14)], "land")

def star(r, x, y, q):
    """A tiny star of four points."""
    for a in (0, 90): u, v = q * math.cos(math.radians(a)), q * math.sin(math.radians(a)); r.stroke([(x - u, y - v), (x, y), (x + u, y + v)], (.3, q * .34, .3), (.8, q * .5, .8), 8, ridge=.7, groove=2, reach=2)

def stars(r):
    r.stuff = "pearl"
    for x, y, q in ((213, 262, 9), (186, 247, 4.5), (150, 197, 5.5), (236, 294, 4), (808, 256, 6), (836, 248, 8), (872, 196, 4.5), (790, 288, 4.5), (337, 575, 6), (686, 572, 6), (320, 540, 3.5), (705, 538, 3.5)): star(r, x, y, q)

# ------------------------------------------------ the woman
def face(r):
    """The face from the front, bowed a little, cold and calm. Smooth hills first, then the few sharp lines."""
    r.stuff = "skin"; ys = (-104, -86, -56, -24, 8, 34, 58, 78, 92, 102, 109, 113.5, 116); ws = (40, 56, 67, 69, 66.5, 61, 53, 45, 36.5, 28, 19.5, 11, .5); hill = lambda x, y, x0, y0, a, b, p=1.0: np.exp(-((((x - x0) / a) ** 2 + ((y - y0) / b) ** 2) ** p))
    def f(x, y):
        a = np.abs(x); w = np.interp(y, ys, ws).astype(F); z = 60 * np.sqrt(np.maximum(0, 1 - np.minimum(a / w, 1) ** 2.2)) * np.sqrt(np.clip(1 - np.clip((y - 40) / 80, 0, 1) ** 2.6 * .8 - np.clip((-30 - y) / 110, 0, 1) ** 2 * .7, 0, 1))
        z = cv2.GaussianBlur(z.astype(F), (0, 0), 5.5 * r.k * WS)                                                                                                                                          # no edge where the sides of the jaw meet
        z += 7 * hill(a, y + .10 * (a - 30), 30, -33, 24, 8) - 15 * hill(a, y, 30, -14, 17, 11) - 6 * hill(a, y, 13, -12, 7, 10)                                                       # brow and hollow of the eye
        n = np.interp(y, (-60, -34, -14, 8, 27, 37, 43, 49), (3, 9, 13, 19, 26, 25, 11, 0)); wn = np.interp(y, (-60, -34, -14, 8, 27, 40), (18, 9.5, 7, 7.5, 9.5, 11)); z += cv2.GaussianBlur((n * np.exp(-(a / wn) ** 2.3)).astype(F), (0, 0), 1.6 * r.k)
        z += 6.5 * hill(a, y, 11, 36, 5.6, 6.4) + 8 * hill(a, y, 44, 14, 18, 14) - 5.5 * hill(a, y, 45, 48, 13, 18) + 6.5 * hill(a, y, 0, 65, 26, 16) + 4.5 * hill(a, y, 0, 101, 24, 14) - 3.2 * hill(a, y, 0, 85.5, 20, 6)
        z += 11 * hill(a, y, 30, -8.5, 16.5, 9, 1.5)                                                                                                                                                       # the ball under the lid
        lip = 62.5 + 2.6 * np.exp(-(a / 3.2) ** 2) - 1.2 * np.exp(-((a - 6) / 4) ** 2) + .09 * a; z += 9 * np.exp(-(np.abs(y - lip - .6) / 4.0) ** 2.6) * smooth(25, 9, a) + 11 * np.exp(-((y - 75.6) / 5.2) ** 2 - (a / 16.5) ** 2.4)
        return 46 + z, np.minimum((w - a) * .8, 116 - y)
    field(r, (-90, -112, 90, 124), f, groove=8, reach=4)
    with r.both(0):
        # Open eyes under heavy lids: dark, with an iris of gold that the upper lid cuts. She looks straight at you.
        r.press("12.5,-5.5! 20,-10.5 31,-12 42,-9.5 51,-4.5! 42,.5 31,2.8 20,0", 5.5, soft=3, stuff="eye"); o = np.linspace(0, 6.28, 20); r.tint(np.stack([31.5 + 6.6 * np.cos(o), -6.2 + 6.6 * np.sin(o)], 1), "iris"); r.tint(np.stack([31.5 + 2.9 * np.cos(o), -6.2 + 2.9 * np.sin(o)], 1), "pupil")
        r.stuff = "skin"; r.stroke("10,-2.5 13,-6 21,-11.4 32,-13.2 43,-10.6 53,-4 58,0", (.6, 2, 3.3, 4, 3.5, 2.2, .4), (.6, 2.4, 4.2, 4.8, 4.2, 2.4, .4), (92, 96, 101, 101, 95, 84, 76), groove=1.5, reach=1.2); r.raise_("14,-2 21,2 31,5 42,2.6 51,-2", (1.1, 1.7, 2, 1.7, 1), (.8, 2, 2.4, 2, .8)); r.carve("13,0 21,7 32,10 44,7", (1.6, 2.6, 2.6, 1.6), (.2, .7, .7, .2))
        r.carve("13,-13 20,-20 32,-23.5 44,-20 54,-11", (1.2, 1.9, 2.1, 1.8, .8), (1.2, 3.6, 4.2, 3.6, .5))                                                                                                 # the fold above the lid
        r.raise_("7,-25 15,-32 29,-38.5 45,-37 59,-27", (2.2, 3, 2.8, 2.3, 1), (2, 5, 5, 3.6, .5)); r.carve("10,-20 17,-27.5 30,-33.5 45,-32 57,-23", (1.4, 2, 2, 1.8, .8), (1, 3, 3, 2, .3))
        r.carve("3.5,42.5 7,41.4 10.5,43", (1.5, 2.3, 1.3), (3, 8, 2)); r.tint("3.6,42.4 7,40.2 10.6,42.6 7.2,43.8", "eye"); r.carve("16.5,29 18.5,35 17,41", (1.4, 2.2, 1.4), (.3, 1.8, .5)); r.carve("18,46 24,53 27,60", (2.6, 3.4, 2), (.2, .8, .2))
        r.carve("0,69.5 6,67.6 13,68.4 20,69.6 25,71.6", (1.9, 1.8, 1.7, 1.4, .8), (8.5, 8, 7, 4.5, .6))
    r.carve("0,49 0,57", (2, 2.6), (1.2, 2.4))

def hair(r):
    """Parted in the middle, laid in waves over the temples."""
    r.stuff = "hair"
    for i, (q, w) in enumerate(((0, 13), (1, 12), (2, 11), (3, 10))):
        with r.both(0): r.stroke([(-2, -112 + i * 9), (26 + i, -104 + i * 9), (54 - i * 1.5, -78 + i * 11), (72 - i * 4, -36 + i * 9), (77 - i * 3, 8 + i * 5), (68 - i * 3, 48)], (w * .5, w * 1.05, w * 1.1, w, w * .8, 1), (w * .5, w * .9, w, w * .9, w * .7, 1), (92 - i, 98, 92, 80, 70, 56), strands=4, depth=.18, groove=6, reach=3)

def cloth(r, line, wide, base, high=1.0, ridge=.22, lean=0.0, k=7, how="join", stuff="veil", groove=6):
    """One fold of the veil."""
    r.stuff = stuff; r.stroke(line, wide, lambda t: key(wide, t) * high, base, how=how, k=k, ridge=ridge, lean=lean, groove=groove, reach=4, fade=True, ink=3)

def along(a, off):
    """A point near the inner curve of the moon, in the coordinates of the woman."""
    x, y = spot(a, True, off); return (x - WX) / WS, (y - WY) / WS

def veil(r):
    """The veil: over the head, down both sides of the face, then out along the inner curve of the moon, so that she grows out of it."""
    with r.layer(groove=12, reach=8, ink=5):
        r.stuff = "veil"; half = [(38, -129), (70, -108), (90, -72), (97, -24), (96, 30), (91, 74), (94, 110), along(28, -34), along(40, -30), along(40, -5), along(24, -4), along(12, -4)]
        r.plate(curve([(0, -134)] + half + [along(0, -4)] + [(-x, y) for x, y in half[::-1]], True), 34, soft=22, base=6)
        with r.both(0):
            for line, end, w, z in (([(0, -126), (44, -120), (78, -84), (92, -30), (91, 30), (86, 76), (94, 112)], [(30, -32), (46, -27), (62, -20), (76, -9)], 12.5, (24, 32, 32, 32, 34, 40, 38, 26)),
                                    ([(0, -120), (40, -112), (70, -78), (82, -26), (80, 34), (77, 84), (86, 122)], [(26, -22), (42, -19), (58, -12), (70, -7)], 12, (34, 44, 44, 44, 46, 50, 44, 30)),
                                    ([(72, 60), (70, 104), (78, 134)], [(22, -14), (36, -11), (50, -7), (62, -4)], 12, (50, 54, 50, 44, 34)), ([(64, 84), (58, 118), (62, 146)], [(16, -8), (28, -6), (42, -4)], 10, (54, 56, 50, 40))):
                cloth(r, line + [along(*e) for e in end], lambda t, w=w, n=len(line): w * np.minimum(1, .35 + 5 * t) * (1 - np.clip((t - .62) / .38, 0, 1) ** 1.5) + .4, z)
            cloth(r, np.array([along(e, -8 + e * .12) for e in np.linspace(1, 40, 24)]), (8, 9, 8, .5), (44, 46, 42, 30))
            cloth(r, "0,-114 38,-105 65,-74 75,-24 73,36 68,84 58,130", (5, 7, 7.5, 7.5, 7.5, 8, 5), (54, 62, 58, 54, 52, 50, 44), 1.1, k=4)
        on = (r.H > 0).astype(F); soft = lambda a: cv2.GaussianBlur(a, (0, 0), 1.5 * r.k); r.H = np.where(on > 0, soft(r.H * on) / np.maximum(soft(on), .01), r.H).astype(F)
        with r.both(0):
            for line, o, w in (([(14, -127), (50, -114), (81, -78), (92, -28), (91, 30), (87, 78), (97, 112)], ((31, -35), (47, -29), (63, -21)), 1.5), ([(20, -117), (48, -104), (74, -72), (84, -24), (83, 34), (80, 84), (89, 122)], ((27, -25), (43, -21), (59, -14)), 1.3),
                               ([(77, 66), (75, 104), (83, 134)], ((23, -17), (37, -14), (51, -9)), 1.2), ([(69, 84), (64, 118), (69, 146)], ((17, -11), (29, -8), (43, -6)), 1.1)):
                r.carve(line + [along(*e) for e in o], (.6, w, w, w, .5), (.6, 2.2, 2.0, 2.4, .4))

def hem(r):
    """The border of the veil, a fine cord with pearls, frames the hair and the face."""
    with r.both(0):
        r.stuff = "band"; line = "0,-119 36,-110 62,-80 72,-30 71,30 65,84 52,128"; r.stroke(line, 3.4, 4.5, (74, 78, 72, 66, 62, 60, 56), groove=5, reach=3)
        p = curve(line, fine=30); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))]); r.stuff = "pearl"
        for q in np.arange(6, l[-1] - 4, 8.4): x, y = np.interp(q, l, p[:, 0]), np.interp(q, l, p[:, 1]); r.blob(x, y, 2.7, 2.7, float(np.interp(q / l[-1], np.linspace(0, 1, 7), (74, 78, 72, 66, 62, 60, 56))) + 8.5, 5, how="lay", groove=2, reach=1.2)

def neck(r):
    r.stuff = "skin"; r.stroke("0,90 0,120 0,142", (32, 30, 30), (30, 28, 24), (24, 26, 20), groove=0); r.carve("0,112 0,150", (6, 4), (1, 4))
    with r.both(0): r.raise_("34,104 20,132 6,154", (5, 5, 3), (2, 7, 3))
    # The veil closes below the neck in hanging folds.
    for i, (y, w, d) in enumerate(((128, 54, 20), (140, 56, 24), (152, 56, 27), (163, 46, 24))): cloth(r, [(-w, y - 28 + i * 3), (-w * .55, y - 6), (0, y + d * .32), (w * .55, y - 6), (w, y - 28 + i * 3)], (2, 7, 9.5, 7, 2), (52, 58, 62, 58, 52), 1.05, how="lay", groove=7)

def diadem(r):
    """A thin laurel over the hair and a stone on the brow."""
    r.stuff = "leaf"; line = curve("3,-90 24,-84 45,-66 58,-42 64,-16", fine=20); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(line, axis=0).T))])
    with r.both(0):
        r.stroke(line, 1.8, 3, (106, 102, 92, 80, 68), groove=4, reach=3)
        for i, q in enumerate(np.linspace(l[-1] * .93, 8, 9)):
            x, y = np.interp(q, l, line[:, 0]), np.interp(q, l, line[:, 1]); e = 2; u, v = np.interp(q - e, l, line[:, 0]) - x, np.interp(q - e, l, line[:, 1]) - y; o = math.hypot(u, v); u, v = u / o, v / o; z = float(np.interp(q / l[-1], (0, .25, .5, .75, 1), (108, 104, 94, 82, 70))); s = 15 + 2.5 * (i > 3)
            for side in (-1, 1): a, b = -v * side, u * side; r.stroke([(x, y), (x + u * s * .5 + a * 5, y + v * s * .5 + b * 5), (x + u * s + a * 6.5, y + v * s + b * 6.5)], lambda t: 4.2 * leaf(np.clip(t * .95 + .03, 0, 1)), 5, (z, z + 3, z - 1), ridge=.6, groove=3.5, reach=1.8)
    r.stuff = "band"; r.blob(0, -92, 9, 11, 118, 14, how="lay", groove=5, reach=3); r.stuff = "stone"; r.blob(0, -92, 6.4, 8.4, 126, 13, how="lay", groove=2.5, reach=1.4); r.stuff = "pearl"; r.blob(0, -76, 3.4, 4.6, 112, 8, how="lay", groove=3, reach=1.6)

WX, WY, WS = 512.0, 262.0, .885                 # where the woman stands and how large she is
def woman(r):
    with r.at(WX, WY, WS):
        with r.layer(lift=34, groove=12, reach=8, ink=6): veil(r); neck(r); face(r); hair(r); diadem(r); hem(r)

def clasp(r):
    """The stone that holds the rays, on the lower edge of the moon."""
    r.stuff = "band"
    with r.both():
        for a, l in ((62, 40), (28, 33)):
            with r.at(512, 570, turn=a): r.stroke("0,0 0,-22 2,-40", lambda t: 9 * leaf(np.clip(.2 + t * .8, 0, 1)), 12, (84, 88, 78), ridge=.5, groove=5, reach=3, ink=3)
    r.blob(512, 570, 22, 27, 104, 26, how="lay", groove=8, reach=4, ink=4); r.stuff = "stone"; r.blob(512, 570, 15.5, 20.5, 122, 26, how="lay", groove=5, reach=2, ink=3)

def drops(r):
    for y, q in ((618, 6), (638, 4.6), (654, 3.4)): r.stuff = "band"; r.blob(512, y, q + 2.4, q + 2.4, 66, 9, how="lay", groove=4, reach=2.4); r.stuff = "pearl"; r.blob(512, y, q, q, 73, 10, how="lay", groove=2.5, reach=1.4)

def draw(r): blades(r); moon(r); woman(r); clasp(r); drops(r)

# ------------------------------------------------ in one color
def arc(off, a, b, inner, n=60): return np.array([spot(t, inner, off) for t in np.linspace(a, b, n)])
def disk(r, x, y, q, what="hole"): p = [(x + q * math.cos(o), y + q * math.sin(o)) for o in np.linspace(0, 6.28, 18, endpoint=False)]; r.hole(p) if what == "hole" else r.shape(p, 0)

def mark(r):
    """The crescent large and solid, a band of stones, a few craters, the woman and the rays in few shapes."""
    hub = np.array([MX, MY]); at = lambda a, q: tuple(hub + q * np.array([math.sin(math.radians(a)), math.cos(math.radians(a))]))
    with r.both():
        for a, q, w in ((27.5, 384, 10), (18.2, 440, 13), (9.1, 506, 15)): r.line([at(a, 280), at(a, 310), at(a, q)], (w, w, .4), 6)
        for a, q in ((22.8, 350), (13.6, 398), (4.6, 446)): r.line([at(a, 280), at(a, q)], (2.6, 2.2), 4); disk(r, *at(a, q), 5.6, "shape")
    r.line("512,540 512,630 512,890", (18, 19, .5), 6); tip = 90 + RISE
    r.shape(np.concatenate([arc(0, -tip, tip, False, 90), arc(0, 90 + math.degrees(math.asin((IY - MY + _s) / R2)), -90 - math.degrees(math.asin((IY - MY + _s) / R2)), True, 90)]), 8)
    r.cut(arc(25, -92, 92, True, 90), lambda t: .4 + 2.6 * np.minimum(1, 6 * np.minimum(t, 1 - t)))
    for a in np.arange(0, 88, 8.2):
        for e in ((1,) if a == 0 else (1, -1)): disk(r, *spot(e * a, True, 12.0 * min(1, (118 - a) / 60)), 5.6 * min(1, (124 - a) / 80))
    # Craters: a ring for the large ones, the rays of Tycho.
    x, y = place(-43, -11)
    for a, l in ((8, 150), (34, 74), (-16, 120), (62, 50), (118, 46), (150, 84), (172, 104), (196, 130), (222, 74), (252, 40), (290, 40), (324, 66)): v = np.array([math.cos(math.radians(a)), math.sin(math.radians(a)) * .74]); r.cut([tuple(v * 20 + (x, y)), tuple(v * l + (x, y))], (2.6, .3))
    for u, v, q in ((x, y, 13), (612, 488, 13), (692, 462, 19), (402, 474, 15), (560, 524, 11), (340, 408, 13), (742, 392, 13), (652, 510, 8), (452, 524, 9), (770, 326, 10), (282, 336, 10), (366, 452, 6), (726, 430, 7), (300, 290, 5)):
        th = math.degrees(math.atan2(u - MX, v - MY)); s_ = max(.45, math.sqrt(max(0, 1 - (math.hypot(u - MX, v - MY) / R1) ** 2)))
        with r.at(u, v, turn=-th): o = np.linspace(0, 6.284, 28); r.cut(np.stack([q * np.cos(o), q * s_ * np.sin(o)], 1), 2.1)
    # The woman: the veil from the relief, the face in few lines.
    with r.at(WX, WY, WS):
        half = [(38, -129), (70, -108), (90, -72), (97, -24), (96, 30), (91, 74), (94, 110), along(28, -34), along(44, -31), along(62, -24), along(80, -10), along(60, -6), along(40, -7), along(20, -7), along(8, -7)]; r.shape(curve([(0, -134)] + half + [along(0, -7)] + [(-x, y) for x, y in half[::-1]], True), 6)
        with r.both(0):
            for line, o, w in (([(77, 54), (76, 100), (84, 130)], ((24, -20), (40, -17), (62, -11)), 3.4),): r.cut(line + [along(*e) for e in o], (.6, w, w, w, .5))
        r.hole("0,-110 34,-102 59,-76 68,-28 67,32 58,86 42,122 0,136 -42,122 -58,86 -67,32 -68,-28 -59,-76 -34,-102")
        for y, w in ((122, 50), (140, 46)): r.line([(-w, y - 26), (-w * .5, y - 5), (0, y + 6), (w * .5, y - 5), (w, y - 26)], (1, 6.5, 9, 6.5, 1), 4)
        r.shape("0,-78 30,-72 54,-48 62,-20 60,12 54,40 43,68 28,92 12,106 0,109 -12,106 -28,92 -43,68 -54,40 -60,12 -62,-20 -54,-48 -30,-72", 5)
        with r.both(0):
            line = curve("4,-94 26,-88 46,-68 60,-42 67,-12", fine=20); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(line, axis=0).T))])
            for q in np.linspace(l[-1] * .92, 12, 7):
                x, y = np.interp(q, l, line[:, 0]), np.interp(q, l, line[:, 1]); u, v = np.interp(q - 2, l, line[:, 0]) - x, np.interp(q - 2, l, line[:, 1]) - y; o = math.hypot(u, v); u, v = u / o, v / o
                for e in (-1, 1): r.line([(x, y), (x + u * 9 - v * e * 5, y + v * 9 + u * e * 5), (x + u * 18 - v * e * 7, y + v * 18 + u * e * 7)], lambda t: 4.8 * leaf(np.clip(t * .95 + .03, 0, 1)), 2)
            r.hole("11,-6! 21,-13 33,-14 45,-10 54,-4! 43,1 32,3 21,1"); disk(r, 32, -7, 5.4, "shape"); r.cut("8,-24 15,-32 30,-38 46,-36 58,-27", (.8, 3, 3.4, 2.6, .5)); r.cut("8,-20 9,4 13,30 16,38 9,43", (1.6, 1.4, 1.2, 2.2, 1.4))
            r.cut("0,68 8,66 16,68 26,71", (2.6, 2.4, 2.2, .6)); r.cut("0,84 8,83 12,81", (1.8, 1.4, .3))
        disk(r, 0, -92, 8, "shape")
    r.shape([(512 + 25 * math.cos(o), 568 + 30 * math.sin(o)) for o in np.linspace(0, 6.28, 30, endpoint=False)], 6); r.cut([(512 + 15 * math.cos(o), 568 + 20 * math.sin(o)) for o in np.linspace(0, 6.284, 30)], 2.4)

def small(r):
    """For 16 to 40 pixels: the crescent, thick, and three rays below it."""
    R, T, y, e = 412.0, 226.0, 352.0, math.radians(38); D = (R * R - (R - T) ** 2) / (2 * (R - T) + 2 * R * math.sin(e)); Q = R - T + D; b = math.pi / 2 + math.asin((R * math.sin(e) - D) / Q); o, i = np.linspace(-math.pi / 2 - e, math.pi / 2 + e, 90), np.linspace(b, -b, 90)
    r.shape(np.concatenate([np.stack([512 + R * np.sin(o), y + R * np.cos(o)], 1), np.stack([512 + Q * np.sin(i), y - D + Q * np.cos(i)], 1)]), 0)
    r.line("512,806 512,894 512,1106", (44, 66, 2), 0)
    with r.both(): r.line("657,784 688,858 758,1006", (36, 54, 2), 0)

import badge as _b
STUFFS = {"moon": ((.88, .70, .41), 1, .37, 0, 1.75), "sea": ((.125, .085, .115), .95, .46, 0, .8), "ray": ((1.0, .89, .64), 1, .26, 0, .5), "band": ((.90, .68, .34), 1, .22, 0, 1), "stone": ((.155, .026, .40), .85, .09, .35, .2), "pearl": ((.93, .90, .88), .85, .16, .6, .4), "ray2": ((.74, .52, .26), 1, .24, 0, 1), "wire": ((.80, .62, .34), 1, .24, 0, .7),
          "earth": ((.03, .12, .40), .6, .2, 1, .2), "land": ((.60, .52, .28), .9, .3, .4, .2), "eye": ((.030, .012, .06), .5, .25, .5, .2), "iris": ((1.0, .74, .26), .9, .25, .4, .1), "pupil": ((.01, .004, .02), .2, .2, 1, 0), "skin": ((.81, .775, .765), 1, .35, 0, .85), "hair": ((.86, .66, .36), 1, .28, 0, 1.1), "veil": ((.33, .295, .43), 1, .31, 0, 1.0), "leaf": ((.98, .78, .42), 1, .22, 0, .9),
          "rim": ((.74, .57, .37), 1, .24, 0, 1.1), "field": ((.088, .014, .250), 1, .30, .4, .5), "channel": ((.030, .008, .080), .9, .3, 1, .5), "lit": ((.95, .80, .52), 1, .2, 0, .6), "dark": ((.030, .008, .080), .9, .3, 1, .3)}
AGE = {"patina": (.030, .016, .034)}
LIGHT = 1.36

def phases(r, step=24.5):
    """The moon grows from the point below to the full moon in the middle of the top: small disks, the lit part gold, the dark part enamel, a seed between two."""
    legs = _b.run(24, step=step); total = sum(len(q) for q, _ in legs); i = 0
    for q, a in legs:
        for (x, y), t in zip(q, a):
            i += 1; lit = .06 + .94 * i / total
            if not _b.free(x, y) or (x < 524 and y < 300): continue
            with r.both():
                r.stuff = "rim"; r.blob(x, y, 7.6, 7.6, 33, 9, how="lay", groove=3, reach=2); r.stuff = "dark"; r.blob(x, y, 6.4, 6.4, 35, 6, how="lay", groove=1.5, reach=1)
                o = np.linspace(-np.pi / 2, np.pi / 2, 16); edge = np.stack([x + 6.4 * np.cos(o), y + 6.4 * np.sin(o)], 1); mid = np.stack([x + 6.4 * (1 - 2 * lit) * np.cos(o), y + 6.4 * np.sin(o)], 1); r.stuff = "lit"; r.plate(np.concatenate([edge, mid[::-1]]), 5, soft=3.5, base=33, groove=0)
                with r.at(x, y, turn=t): r.stuff = "rim"; r.stroke("12.2,-5.5 12.2,0 12.2,5.5", (.4, 2.2, .4), (2, 6, 2), 25, ridge=.6, groove=3, reach=1.6)
def studs(r):
    _b.bosses(r); r.stuff = "rim"; r.blob(512, 124, 14, 14, 50, 14, how="lay", groove=6, reach=3); r.stuff = "lit"; r.blob(512, 124, 11, 11, 58, 16, how="lay", groove=3, reach=2)
    for x, y, q in ((508, 121, 3.4), (516, 127, 2.6), (512, 131, 1.6), (517, 119, 1.8)): r.press([(x + q * math.cos(o), y + q * math.sin(o)) for o in np.linspace(0, 6.28, 14, endpoint=False)], 2.2, soft=1.5)
def badge(r, d): orbits(r); stars(r); r.ground(0, d > -1); _b.rim(r, d, phases, stud=studs)
def under(r): return _b.rays(r, MX, MY, 180, 13, .30) * .7
