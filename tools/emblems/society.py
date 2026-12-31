"""The Society: the golden pyramid with three bars fixed to its faces, wings of stepped plates, the ring of the fourteen Colors, on black stone.

Nothing here is drawn by hand, everything is measured. All angles are multiples of 30 degrees or of a fourteenth of the circle, all heights are courses of the pyramid.
The pyramid is an equilateral triangle about the middle of the ring. It has 21 courses: seven above the bars, seven below them, and in between bar, two courses, bar, two
courses, bar. The bars run out of the stone and carry the wings. Gold stands at the top of the ring, Red below, the others go down in pairs."""
import pathlib, subprocess, tempfile
from relief import *

C = 512.0                                       # the middle, across and down
OUT, IN = 504.0, 400.0                          # the ring
RHO = 330.0; TOP, BASE, HALF = C - RHO, C + RHO / 2, RHO * 3 ** .5 / 2; T30 = 3 ** -.5
COURSES = 21; STEP = 1.5 * RHO / COURSES; BARS = (7, 10, 13); THICK = STEP / 2 + 4                 # THICK: half a bar
SLOPE = .30                                     # how fast a face falls away from the front edge
COLORS = ("gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink", "red")
SIGILS = pathlib.Path(__file__).parent.parent.parent / "assets" / "sigils"

def level(c): return TOP + c * STEP              # the upper edge of a course
def polar(a, q): t = math.radians(a); return C + q * math.sin(t), C - q * math.cos(t)              # a in degrees from the top, clockwise
def face(s, ax):
    """The height of the pyramid. s: 0 at the tip, 1 at the base. It is steep above, where the light falls on it, and stands up straight below."""
    return 92 + 1.5 * RHO * (.40 * s - .10 * s * s) - SLOPE * ax

def lay(r, z, on, stuff, groove=5.0, reach=3.0, soft=0.0):
    """Lays a body that is given as heights over the relief."""
    z = np.where(on, z, LOW).astype(F); on = z > r.H
    if groove: r.H -= np.where(on, 0, groove * np.minimum(1, 2.2 * cv2.GaussianBlur(on.astype(F), (0, 0), reach * r.k))).astype(F) * (r.H > LOW / 2)
    r.H = np.maximum(r.H, z); r.S[on] = r._id(stuff); return on

def bevel(d, soft): e = np.clip(d / soft, 0, 1); return np.sqrt(np.maximum(0, 1 - (1 - e) ** 2))   # 0 at an edge, 1 where it is further away than soft

def blade(r, X, Y, a, far, wide, base, stuff, barbs):
    """One plate of the right wing, cut like a knife: it points away from the middle of the base, at a degrees from the top, and ends at far. Its long corner lies on the upper side."""
    s, c = math.sin(math.radians(a)), math.cos(math.radians(a)); x, y = X - C, Y - BASE; u = x * s - y * c; v = x * c + y * s; h = wide[0] + wide[1] * u; cut = ((far - u) - (v + h) * 1.35) * .595
    d = np.minimum(h - np.abs(v), cut); z = base[0] + (base[1] - base[0]) * (u - 250) / (far - 250) + .55 * np.minimum(d, 26) + .10 * v
    if barbs: z = z - 1.0 * (1 - np.abs(np.sin(np.pi * (u - np.abs(v) * .9) / 8.0)) ** .6) * smooth(3, 7, d) * smooth(1, 3, np.abs(v))
    else: z = z - 1.6 * np.exp(-((d - 5.5) / .9) ** 2)
    lay(r, z, (d > 0) & (u > 120), stuff, 6, 3); r.count += 2 + (2 * int((far - 300) / 8) if barbs else 0)

def reach(a, q):
    """How far it is from the middle of the base, a degrees from the top, to a circle of the size q about the middle of the ring."""
    m = RHO / 2; t = math.radians(a); return m * math.cos(t) + math.sqrt(q * q - (m * math.sin(t)) ** 2)
def skin(a): t = math.radians(90 - a); return RHO * .75 / math.cos(t - math.pi / 6)                # the same to the edge of the pyramid

def wings(r):
    """Seven feathers on each side, one for every pair of Colors, a third of a fourteenth of the circle apart. They all point away from the middle of the base. Each is three plates, one stepped upon the other."""
    X, Y = r.grid(); X = C + np.abs(X - C); ends = (416, 411, 404, 395, 384, 371, 356)
    for i in range(6, -1, -1):
        a = (i + 3.5) * 360 / 42; k = skin(a); long = reach(a, ends[i]) - k
        for n, (part, wide, base, stuff) in enumerate((((1.0), (14, .026), (76, 66), "long"), (.66, (10, .026), (92, 84), "plate"), (.36, (6, .026), (107, 100), "tip"))): blade(r, X, Y, a, k + part * long, wide, base, stuff, n == 0)

def bar(r, k):
    """One of the three bars: over both faces and a little beyond the edges."""
    X, Y = r.grid(); ax = np.abs(X - C); mid = level(BARS[k]) + STEP / 2; v = Y - mid; w = (mid - TOP) * T30; s = (mid - TOP) / (1.5 * RHO); end = ((Y - TOP) * T30 + 12 - ax) * .866
    gap = (r.where("gold") | r.where("shade")) & (np.abs(v) < THICK + 6.5); r.H = np.where(gap, r.H - 12, r.H).astype(F); r.S[gap] = r._id("niello")                    # black shadow above and below, so that the bars stand free
    d = np.minimum(THICK - np.abs(v), end); z = face(s, np.minimum(ax, w + 4)) + 20 + .26 * v + 12 * (bevel(d, 7) - 1) + 5 * (1 - np.square(v / THICK)) - 2.2 * np.exp(-((np.abs(v) - THICK * .52) / 1.1) ** 2) * smooth(6, 10, end); lay(r, z, d > 0, "bar", 16, 4.5); r.count += 2
    return w

def pyramid(r):
    """The stone turned to gold. Every block is cut by itself, with a small tilt of its own, so that a face glitters and is still one face."""
    X, Y = r.grid(); ax = np.abs(X - C); s = (Y - TOP) / (1.5 * RHO); c = np.clip(np.floor(s * COURSES), 0, COURSES - 1).astype(int); v = Y - (TOP + c * STEP); w = (Y - TOP) * T30; edge = (w - ax) * .866
    L = 2.2 * STEP; odd = c % 2; j = np.floor(ax / L + .5 * odd).astype(int); left = (j - .5 * odd) * L; right = left + L; full = (c + .5) * STEP * T30
    last = np.floor((full - .42 * L) / L + .5 * odd).astype(int); over = j > last; j = np.where(over, np.maximum(last, 0), j); left = (j - .5 * odd) * L; right = np.where(j >= last, 9999, left + L); left = np.where(j <= 0, -9999, left)
    rng = np.random.default_rng(14); tx, ty, tz = (rng.normal(0, a, (COURSES, 40)).astype(F)[c, j] for a in (.030, .045, .7)); d = np.minimum(np.minimum(ax - left, right - ax), np.minimum(v, STEP - v)); cap = c < 3; d = np.where(cap, 99, d)
    z = face(s, ax) + np.where(cap, 0, (1.3 - 2.6 * v / STEP) + tx * (ax - np.where(left < 0, 0, left) - L / 2) + ty * (v - STEP / 2) + tz + 3.4 * (bevel(d, 3.2) - 1)) - 9 * (1 - bevel(edge, 7))
    lay(r, z, (edge > 0) & (Y > TOP) & (Y < BASE), "gold", 9, 6); r.S[r.where("gold") & (X > C)] = r._id("shade"); r.count += sum(2 * int(max(1, (i + .5) * STEP * T30 / L)) for i in range(3, COURSES)) + 1

def draw(r):
    wings(r); pyramid(r); X, Y = r.grid(); ax = np.abs(X - C)
    v = Y - BASE; d = np.minimum(np.minimum(v, 15 - v), HALF + 9 - ax); lay(r, face(1, ax) + 12 + 8 * (bevel(d, 6) - 1), d > 0, "bar", 6, 3)          # the slab it stands on
    for k in (0, 1, 2):
        w = bar(r, k); y = level(BARS[k]) + STEP / 2; r.stuff = "bar"
        with r.both():
            for f in (.36, .74): r.blob(C + w * f, y, 5.6, 5.6, face((y - TOP) / 1.5 / RHO, w * f) + 30, 9, how="lay", groove=5, reach=2)
    r.S[r.where("bar") & (X > C)] = r._id("barshade")

# ---------------------------------------------------------------- the ring and the ground
def inside(r): X, Y = r.grid(); return (OUT - np.hypot(X - C, Y - C)).astype(F)

def sigil(name, least, n=256):
    """A sign of a Color from the game as distances to its outline, 1 = its whole width. least is the alpha that counts: 60 for both planes of the sign, 127 for the lit one."""
    f = tempfile.mktemp(suffix=".png"); subprocess.run(["rsvg-convert", "-w", str(n), "-h", str(n), str(SIGILS / f"{name}.svg"), "-o", f], check=True); a = cv2.imread(f, cv2.IMREAD_UNCHANGED)[..., 3]; pathlib.Path(f).unlink()
    return ((cv2.distanceTransform((a > least).astype(np.uint8), cv2.DIST_L2, 5) - cv2.distanceTransform((a <= least).astype(np.uint8), cv2.DIST_L2, 5)) / n).astype(F)

def places():
    """Angle of every Color on the ring: Gold above, Red below, the rest in pairs, left and right."""
    a = 360 / 14; return {n: (0 if i == 0 else 180 if i == 13 else (-1 if i % 2 else 1) * a * ((i + 1) // 2)) for i, n in enumerate(COLORS)}

def ring(r, d):
    """Fourteen blocks between two cords, with a notch between two blocks. In every block the sign of its Color is cut and filled with black."""
    k = [(-2, 6), (0, 12), (2, 36), (5, 50), (9.5, 57), (14, 57), (18.5, 50), (21.5, 38), (23.5, 28), (33.5, 28), (34.5, 22), (87.5, 22), (88.5, 28), (90, 42), (93.5, 51), (97, 48), (99.5, 36), (101, 28), (103.5, 24), (104.2, 0)]; x, y = zip(*k); on = (d > -1.5) & (d < 104)
    at = np.linspace(-2, 108, 2201); fine = cv2.GaussianBlur(np.interp(at, x, y, right=0).astype(F).reshape(1, -1), (0, 0), 11).ravel(); z = np.where(on, np.interp(d, at, fine), LOW).astype(F)
    up = z > r.H; r.H = np.maximum(r.H, z); r.S[up & on] = r._id("rim"); r.S[up & (d > 33.8) & (d < 88.2)] = r._id("channel"); X, Y = r.grid(); turn = np.arctan2(X - C, C - Y); q = OUT - d
    a = turn * 252 / math.tau; e = np.hypot((a - np.round(a)) * math.tau * (OUT - 28.5) / 252, d - 28.5) / 5.2; lay(r, 27 + 12 * np.sqrt(np.maximum(0, 1 - e * e)), e < 1, "rim", 2, 1.5); r.count += 252
    a = turn * 14 / math.tau; side = np.sin((.5 - np.abs(a - np.round(a))) * math.tau / 14) * q; e = np.minimum(np.minimum(side - 8, d - 35.5), 86.5 - d); lay(r, 27 + 13 * bevel(e, 5) + 7 * (1 - np.square((d - 61) / 26)) - 2.0 * np.exp(-((e - 5.2) / .9) ** 2), e > 0, "block", 4, 2); r.count += 14
    e = np.minimum(np.minimum(3.4 - side, d - 39), 83 - d); lay(r, 26 + 14 * bevel(e, 3.4), e > 0, "rim", 3, 1.5); r.count += 14
    for name, a in places().items():
        size = 49.0; x, y = polar(a, OUT - 61); t = a if abs(a) < 90 else a + 180; r.count += 4
        w, X, Y = r._window(np.array([(x - 32, y - 32), (x + 32, y + 32)]), 0); co, si = math.cos(math.radians(t)), math.sin(math.radians(t)); u, v = X - x, Y - y; u, v = u * co + v * si, v * co - u * si
        for least, deep in (60, 2.2), (127, 3.2):
            # The shaded plane is a shallow step in the gold, the lit one goes deeper and is filled with black.
            g = sigil(name, least); n = g.shape[0]; e = cv2.remap(g, (u / size + .5) * n, (v / size + .5) * n, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=-1) * size + .4; r.H[w] -= (deep * smooth(-.6, 1.0, e)).astype(F)
            if least == 127: S = r.S[w]; S[e > 0] = r._id("niello")

def ground(r, d):
    """Black stone: rays from the middle of the base, between the plates of the wings, and below the pyramid the stair that leads up to it. Thin lines of gold are let into both."""
    r.ground(0, d > -1); X, Y = r.grid(); ax = np.abs(X - C); f = r.where("field") & (d > 102); q = np.hypot(X - C, Y - BASE); a = np.degrees(np.arctan2(ax, BASE - Y)); one = 360 / 84; n = np.round(a / one); off = np.abs(a - n * one) * np.pi / 180 * q
    y = BASE + 15; stair = f & (Y > y) & (ax < (Y - TOP) * T30 + 8); lines = np.zeros_like(stair); i = 0
    while y < C + IN:                                                                               # every step is a little higher than the one above it, for it is nearer
        rise = 15 * 1.13 ** i; on = stair & (Y >= y); r.H = np.where(on, 2 + 1.7 * i + 1.6 * bevel(Y - y, 2.5), r.H).astype(F); lines |= on & (Y > y + 1) & (Y < y + 2.6); y += rise; i += 1
    ray = f & ~stair & (Y < BASE) & (off < np.where(n % 2 == 0, 1.4, .7)); r.S[stair] = r._id("stair"); r.S[ray | lines] = r._id("inlay"); r.count += i + 42

def badge(r, d): ground(r, d); ring(r, d)
def under(r):
    X, Y = r.grid(); a = np.arctan2(X - C, BASE - Y); return (np.abs(np.sin(a * 84)) ** .7 * 1.2 * (Y < BASE) * smooth(60, 300, np.hypot(X - C, Y - BASE))).astype(F)

STUFFS = {"gold": ((1.0, .62, .20), 1, .30, 0, 1), "shade": ((.90, .46, .115), 1, .30, 0, 1), "bar": ((1.0, .74, .34), 1, .19, 0, .8), "barshade": ((.98, .60, .215), 1, .19, 0, .8), "plate": ((.93, .52, .165), 1, .27, 0, 1.1), "long": ((.80, .37, .11), 1, .28, 0, 1.1), "tip": ((1.0, .62, .21), 1, .25, 0, 1), "block": ((.90, .48, .145), 1, .30, 0, 1), "niello": ((.004, .003, .003), 1, .5, .05, 0), "rim": ((.93, .55, .17), 1, .22, 0, 1), "inlay": ((.80, .46, .13), 1, .30, 0, .2),
          "field": ((.012, .012, .014), 1, .22, .22, .1), "stair": ((.016, .016, .018), 1, .26, .22, .2), "channel": ((.010, .009, .010), 1, .3, .2, .2)}
LIGHT = 1.4

def _white(r, d): r.mark = np.maximum(r.mark, np.clip(d * r.k + .5, 0, 1)).astype(F)
def _free(r, d): r.mark = (r.mark * np.clip(.5 - d * r.k, 0, 1)).astype(F)
def _feather(X, Y, a, far, wide):
    s, c = math.sin(math.radians(a)), math.cos(math.radians(a)); x, y = X - C, Y - BASE; u = x * s - y * c; v = x * c + y * s; h = wide[0] + wide[1] * u; return np.minimum(np.minimum(h - np.abs(v), ((far - u) - (v + h) * 1.35) * .595), u - 100)

def mark(r):
    """The seal in one color. The lit face is solid, the shaded face is cut into its courses, as an engraver does it."""
    X, Y = r.grid(); ax = np.abs(X - C); Z = C + ax; q = np.hypot(X - C, Y - C); tri = lambda grow: np.minimum(((Y - TOP) * T30 - ax) * .866 + grow, BASE - Y + grow)
    for i in range(6, -1, -1):                                                                       # the wings
        a = (i + 3.5) * 360 / 42; k = skin(a); long = reach(a, 385 - 4 * i) - k
        for part, wide in ((1.0, (12, .026)), (.62, (9, .026)), (.33, (6, .026))): d = _feather(Z, Y, a, k + part * long, wide); _free(r, d + 9); _white(r, d)
    y, i = BASE + 34, 0
    while y < C + IN - 40: h = 4.5 + 1.6 * i; _white(r, np.minimum(np.minimum(h - np.abs(Y - y), ((Y - TOP) * T30 - ax) * .866 - 6), 378 - q)); y += 2 * h + 17; i += 1          # the stair
    _free(r, tri(13)); _white(r, tri(0)); s = (Y - TOP) / STEP; n = np.round(s); _free(r, np.where((X > C) & (n > 2) & (n < COURSES) & (tri(6) > 0), 2.6 - np.abs(s - n) * STEP, -9)); _free(r, np.minimum(3.2 - ax, tri(4)))
    for k in BARS: v = np.abs(Y - level(k) - STEP / 2); e = ((Y - TOP) * T30 + 16 - ax) * .866; d = np.minimum(THICK - 1 - v, e); _free(r, np.minimum(THICK + 7.5 - v, e + 9)); _white(r, d)
    side = np.sin((.5 - np.abs((t := np.arctan2(X - C, C - Y) * 14 / math.tau) - np.round(t))) * math.tau / 14) * q; _white(r, np.minimum(np.minimum(OUT - q, q - 408), side - 7))

def small(r):
    """For 16 to 40 pixels: the ring, the pyramid with its three bars, three feathers on each side."""
    X, Y = r.grid(); ax = np.abs(X - C); q = np.hypot(X - C, Y - C); _white(r, np.minimum(OUT - q, q - 424)); top, base = 172.0, 706.0
    for a in (33, 53, 73): s, c = math.sin(math.radians(a)), math.cos(math.radians(a)); x, y = ax, Y - base; v = x * c + y * s; _white(r, np.minimum(np.minimum(34 - np.abs(v), x * s - y * c - 60), 378 - q))
    tri = np.minimum(((Y - top) * T30 - ax) * .866, base - Y); _free(r, np.where(Y < base + 60, tri + 34, -1)); _white(r, tri)
    for y in (406, 502, 598): _free(r, np.minimum(10 - np.abs(Y - y), tri + 20))
