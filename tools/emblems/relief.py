"""The sculptor's kit: a relief is a height map (how far every point stands out of the field) that is built from many rounded shapes.

All numbers are canvas units: the canvas is 1024 x 1024, y runs down, heights use the same unit. A relief is worked at any scale: 1 while
drawing, 2 for the final picture. Every shape gives a height for each point of its window. Then it is joined to what is there:
  join   melts into it, like clay pressed on clay. k says how wide the seam is
  lay    lies on top with a chased groove around it, like a lock of hair over another
  raise / carve   lifts or engraves the surface that is there and follows its form
`with r.layer():` collects shapes into one body (a head) that is then laid over the rest. `with r.at(x, y, size, turn, flip):` works in own coordinates.
`with r.both():` does everything twice, mirrored about x = 512.
Colors: `r.stuff = "horn"` names the material of the next shapes. Marks: shapes with ink=GAP also appear in the one color mark, cut free by a gap.
"""
import contextlib, math
import cv2, numpy as np

LOW = -400.0                                    # height where there is nothing
F = np.float32


def points(text):
    """Points from "x,y x,y! ...". A "!" makes a sharp corner. Lists of pairs pass through."""
    if not isinstance(text, str): return [(float(a), float(b)) for a, b in text], [False] * len(text)
    p = text.split(); return [tuple(map(float, q.rstrip("!").split(","))) for q in p], [q.endswith("!") for q in p]

def curve(text, closed=False, fine=10):
    """A smooth line through the points, as an array."""
    p, sharp = points(text); n = len(p); p = np.array(p, float); out = []
    for i in range(n if closed else n - 1):
        j = (i + 1) % n; b, c = p[i], p[j]; chord = np.hypot(*(c - b))
        a = p[i - 1] if (closed or i) and not sharp[i] else b; e = p[(j + 1) % n] if (closed or j + 1 < n) and not sharp[j] else c
        # Tangents are limited by the length of the piece, so a short piece next to a long one makes no loop.
        u, v = (c - a) / 6, (e - b) / 6; u *= min(1, chord / 2.4 / (np.hypot(*u) + 1e-9)); v *= min(1, chord / 2.4 / (np.hypot(*v) + 1e-9))
        t = np.linspace(0, 1, fine, endpoint=False)[:, None]; q, r = b + u, c - v
        out.append((1 - t) ** 3 * b + 3 * (1 - t) ** 2 * t * q + 3 * (1 - t) * t ** 2 * r + t ** 3 * c)
    if not closed: out.append(p[-1:])
    return np.concatenate(out)

def bezier(*p, n=28):
    """A Bezier line of any degree."""
    t = np.linspace(0, 1, n)[:, None]; q = [np.broadcast_to(np.array(a, float), (n, 2)) for a in p]
    while len(q) > 1: q = [(1 - t) * a + t * b for a, b in zip(q, q[1:])]
    return q[0]

def key(v, t):
    """A number, a function of t, or keys spread evenly over 0..1 that are joined smoothly."""
    if callable(v): return v(t)
    if np.isscalar(v): return np.full_like(t, v)
    v = np.asarray(v, F); x = np.clip(t, 0, 1) * (len(v) - 1); i = np.minimum(x.astype(int), len(v) - 2); f = x - i; f = f * f * (3 - 2 * f)
    return (v[i] * (1 - f) + v[i + 1] * f).astype(F)

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def smax(a, b, k):
    if k <= 0: return np.maximum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.maximum(a, b) + h * h * k / 4
def flame(belly=.35, root=.6, sharp=1.3):
    """The width of a lock along its length: narrow root, belly, long tip."""
    return lambda t: np.where(t < belly, root + (1 - root) * np.sin(np.clip(t / belly, 0, 1) * np.pi / 2), np.maximum(0, 1 - np.clip((t - belly) / (1 - belly), 0, 1) ** sharp)).astype(F)
def leaf(t): return np.sqrt(np.maximum(0, 1 - (2 * t - 1) ** 2)).astype(F)


class Noise:
    """Smooth noise on a line, for strands."""
    def __init__(self, seed, n=256): self.v = np.random.default_rng(seed).uniform(-1, 1, n).astype(F)
    def __call__(self, x): i = np.floor(x).astype(int); f = x - i; f = f * f * (3 - 2 * f); n = len(self.v); return self.v[i % n] * (1 - f) + self.v[(i + 1) % n] * f


class Relief:
    def __init__(self, scale=1.0, size=1024, seed=5):
        self.k = scale; self.n = int(round(size * scale)); self.rng = np.random.default_rng(seed); self.count = 0
        self.H = np.full((self.n, self.n), LOW, F); self.S = np.zeros((self.n, self.n), np.uint8); self.names = [""]; self.stuff = "body"
        self.mark = np.zeros((self.n, self.n), F); self.frames = [(np.eye(3), 1.0)]; self.seed = 0

    # ------------------------------------------------ where
    @contextlib.contextmanager
    def at(self, x=0, y=0, size=1.0, turn=0.0, flip=False, pivot=(0, 0)):
        """Own coordinates: pivot comes to lie at x, y, enlarged, turned clockwise in degrees, flipped left to right first."""
        c, s = math.cos(math.radians(turn)) * size, math.sin(math.radians(turn)) * size; f = -1 if flip else 1
        M = np.array([[c * f, -s, x], [s * f, c, y], [0, 0, 1.0]]) @ np.array([[1, 0, -pivot[0]], [0, 1, -pivot[1]], [0, 0, 1.0]])
        old = self.frames; self.frames = [(m @ M, z * size) for m, z in old]
        try: yield self
        finally: self.frames = old
    @contextlib.contextmanager
    def both(self, axis=512):
        old = self.frames; m = np.array([[-1, 0, 2 * axis], [0, 1, 0], [0, 0, 1.0]]); self.frames = [f for a, z in old for f in ((a, z), (a @ m, z))]
        try: yield self
        finally: self.frames = old
    @contextlib.contextmanager
    def layer(self, groove=5.0, reach=4.0, lift=0.0, ink=0.0, follow=0.0, floor=0.0):
        """Collects shapes into one body. groove, reach: the chased line around it. lift: raises it. follow: how much of the ground below it takes over.
        What lies below floor is cut off, so the body stands on the ground with a clean wall."""
        H, S, inner = self.H, self.S, self.mark; self.H = np.full_like(H, LOW); self.S = np.zeros_like(S); self.mark = np.zeros_like(inner)
        yield self
        L, T, M = self.H, self.S, self.mark; self.H, self.S, self.mark = H, S, inner; L = np.where(L > floor, L + lift, LOW).astype(F)
        if follow: L = np.where(L > LOW / 2, L + follow * cv2.GaussianBlur(np.maximum(H, 0), (0, 0), 14 * self.k), L)
        on = L > np.maximum(H, -20)
        if groove: soft = cv2.GaussianBlur(on.astype(F), (0, 0), reach * self.k); H -= np.where(on, 0, groove * np.minimum(1, soft * 2.2)) * (H > LOW / 2)
        self.H = np.maximum(H, L); self.S = np.where(on, T, S).astype(np.uint8)
        if ink: self._free(on, ink); self.mark = np.where(on, M, self.mark)
        elif M.any(): self.mark = np.where(on, M, self.mark)
        self.on = on

    # ------------------------------------------------ helpers
    def _window(self, pts, margin):
        a = np.floor((pts.min(0) - margin) * self.k).astype(int); b = np.ceil((pts.max(0) + margin) * self.k).astype(int) + 1
        x0, y0 = np.clip(a, 0, self.n); x1, y1 = np.clip(b, 0, self.n)
        if x1 <= x0 or y1 <= y0: return None
        x = (np.arange(x0, x1, dtype=F) + .5) / self.k; y = (np.arange(y0, y1, dtype=F) + .5) / self.k; X, Y = np.meshgrid(x, y); return (slice(y0, y1), slice(x0, x1)), X, Y
    def _near(self, X, Y, p):
        """For each point: distance to the line, side (+-1) and the place along it from 0 to 1."""
        d = np.diff(p, axis=0); l = np.hypot(d[:, 0], d[:, 1]); keep = l > 1e-6; a, d, l = p[:-1][keep], d[keep], l[keep]; run = np.concatenate([[0], np.cumsum(l)])
        best = np.full(X.shape, 1e18, F); T = np.zeros(X.shape, F); side = np.ones(X.shape, F)
        for i in range(len(l)):
            u, v = X - F(a[i, 0]), Y - F(a[i, 1]); dx, dy = F(d[i, 0]), F(d[i, 1]); t = (u * dx + v * dy) / F(l[i] ** 2); t = np.clip(t, 0, 1); ex, ey = u - t * dx, v - t * dy; q = ex * ex + ey * ey
            m = q < best; best = np.where(m, q, best); T = np.where(m, F(run[i]) + t * F(l[i]), T); side = np.where(m, np.sign(dx * v - dy * u), side)
        return np.sqrt(best), side, np.clip(T / F(run[-1]), 0, 1), run[-1]
    def _inside(self, X, Y, p):
        """Signed distance to a closed outline, positive inside."""
        q = np.vstack([p, p[:1]]); d, _, _, _ = self._near(X, Y, q); odd = np.zeros(X.shape, bool)
        for (x0, y0), (x1, y1) in zip(q[:-1], q[1:]):
            if y0 == y1: continue
            hit = ((Y >= min(y0, y1)) & (Y < max(y0, y1))); odd ^= hit & (X < (x0 + (Y - F(y0)) * F((x1 - x0) / (y1 - y0))))
        return np.where(odd, d, -d)
    def _id(self, name):
        if name not in self.names: self.names.append(name)
        return self.names.index(name)
    def _put(self, w, z, how, k, groove, reach, solid, ink, ease=1):
        """Joins one shape to the relief. z: heights, solid: distance inside the outline (negative outside)."""
        self.count += 1; H = self.H[w]
        if how == "lay":
            z = np.where(solid < -max(1.6, 1.6 / self.k), LOW, z).astype(F)                      # a clean wall instead of a skirt
            if groove: H = H - np.where(H > LOW / 2, groove * ease * np.exp(-np.square(np.maximum(-solid, 0) / reach)) * (solid <= 0), 0).astype(F)
            on = z > H; new = np.maximum(H, z)
        else: on = z > H; new = smax(H, z, k)
        self.H[w] = new; S = self.S[w]; S[on] = self._id(self.stuff)
        if ink is not None: self._ink(w, solid, ink)
    def _ink(self, w, solid, gap):
        """In the mark the shape is white and a gap frees it from what lies below."""
        m = self.mark[w]; s = 1 / self.k; free = np.clip((-solid - gap) / s + .5, 0, 1) if gap else 1.0; full = np.clip(solid / s + .5, 0, 1); self.mark[w] = np.maximum(np.where(solid < 0, m * free, m).astype(F), full)
    def _free(self, on, gap):
        d = cv2.distanceTransform((~on).astype(np.uint8), cv2.DIST_L2, 5) / self.k; self.mark *= np.clip((d - gap) * self.k + .5, 0, 1)
    def _map(self, m, p): return p @ m[:2, :2].T + m[:2, 2]

    # ------------------------------------------------ shapes
    def blob(self, x, y, rx, ry, top, deep=None, turn=0, k=16, how="join", groove=4, reach=3, ink=None, power=2.0):
        """An egg: the highest point is at height top, it falls by deep towards its edge. power above 2 makes it boxier."""
        deep = min(rx, ry) if deep is None else deep
        for m, z in self.frames:
            e = max(rx, ry) * 2.2; box = self._map(m, np.array([(x - e, y - e), (x + e, y - e), (x + e, y + e), (x - e, y + e)], float)); got = self._window(box, 0)
            if not got: continue
            w, X, Y = got; i = np.linalg.inv(m); u = i[0, 0] * X + i[0, 1] * Y + i[0, 2] - x; v = i[1, 0] * X + i[1, 1] * Y + i[1, 2] - y
            c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn)); a, b = np.abs((u * c + v * s) / rx), np.abs((v * c - u * s) / ry); r = (a ** power + b ** power) ** (1 / power)
            o = np.maximum(r - .94, 0); f = np.where(r < .94, np.sqrt(np.maximum(0, 1 - np.minimum(r, .94) ** 2)), .3412 - 2.755 * o - 9 * o * o).astype(F)
            self._put(w, ((top - deep + deep * f) * z).astype(F), how, k * z, groove * z, reach * z, (1 - r) * min(rx, ry) * z, None if ink is None else ink * z)

    def stroke(self, line, wide, high=None, base=0.0, k=8, how="lay", groove=4, reach=3, strands=0, depth=.16, lean=0.0, ridge=0.0, wave=0.0, ink=None, steep=4.5, fade=False, fine=8, pattern=None):
        """A body that follows a line: a lock, a horn, a neck, a wrinkle. wide: half the width along the line, high: how far its back rises above base.
        strands: how many hairs are engraved along it, depth: how deep (part of high). lean: moves the back to one side (-1..1). ridge: 0 round, 1 a sharp edge.
        fade: no groove around the root, so that a lock grows out of what lies below it."""
        p = line if isinstance(line, np.ndarray) else curve(line, fine=fine); probe = np.linspace(0, 1, 40).astype(F); big = float(np.max(key(wide, probe))); high = (lambda t, h=wide: key(h, t) * .8) if high is None else high
        self.seed += 1; noise = Noise(self.seed * 17 + 3)
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, big * z + 26 * z)
            if not got: continue
            w, X, Y = got; d, side, t, long = self._near(X, Y, q); side = side * (1 if np.linalg.det(m[:2, :2]) > 0 else -1); W = np.maximum(key(wide, t) * z, .02); u = d / W; h = key(high, t) * z
            c = np.clip(u, 0, .96); s = c * side; b = s - lean * (1 - s * s); round_ = np.sqrt(np.maximum(0, 1 - np.minimum(np.abs(b), .96) ** 2)); f = round_ * (1 - ridge) + (1 - np.abs(b)) * ridge
            if strands:
                x = s * strands * .5 * (1 + .12 * np.sin(t * 5 + self.seed)) + wave * np.sin(t * 9 + self.seed) + 40; x = x + .35 * noise(x * .9 + 7); g = np.abs(np.sin(np.pi * x)) ** .55; big_ = .55 + .45 * noise(np.floor(x) * 1.7)
                f = f - depth * (1 - g) * (.6 + .4 * big_) * smooth(0, .12, t) - depth * .5 * (1 - np.abs(np.sin(np.pi * x * 2.03 + 1)) ** .6) * .5
            if pattern is not None: f = f + pattern(t * long / z, s, W / z)
            out = np.maximum(d - W * .96, 0); zed = key(base, t) * z + h * f - steep * out - .8 / z * out * out
            self._put(w, zed.astype(F), how, k * z, groove * z, reach * z, (W - d).astype(F), None if ink is None else ink * z, smooth(.02, .16, t) if fade else 1)

    def plate(self, outline, high, soft=20, base=0.0, k=8, how="lay", groove=4, reach=3, blur=0, ink=None, tilt=(0, 0), sharp=False, steep=4.5, bowl=0.0):
        """A body from an outline: rises from the edge like a cushion and is level where the edge is further away than soft. sharp: a flat bevel. tilt: slope of the top in x and y."""
        p = curve(outline, True) if isinstance(outline, str) else np.asarray(outline, float)
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, 26 * z)
            if not got: continue
            w, X, Y = got; d = self._inside(X, Y, q); e = np.clip(d / (soft * z), 0, 1); f = e if sharp else np.sqrt(np.maximum(0, 1 - (1 - np.maximum(e, .03)) ** 2))
            if blur: f = np.where(d > 0, np.minimum(f, cv2.GaussianBlur(f, (0, 0), blur * z * self.k) * 1.02 + .0), f)
            i = np.linalg.inv(m); mid = p.mean(0); u = i[0, 0] * X + i[0, 1] * Y + i[0, 2] - mid[0]; v = i[1, 0] * X + i[1, 1] * Y + i[1, 2] - mid[1]
            zed = (base + high * f - bowl * e * e + (tilt[0] * u + tilt[1] * v)) * z - steep * np.maximum(-d, 0) - .8 / z * np.square(np.maximum(-d, 0))
            self._put(w, zed.astype(F), how, k * z, groove * z, reach * z, d.astype(F), None if ink is None else ink * z)

    def carve(self, line, wide, deep, ink=None, closed=False, sharp=.0, only=None):
        """An engraved line (or with a negative deep a raised one). It follows the surface that is there. ink: width of the gap in the mark."""
        p = line if isinstance(line, np.ndarray) else curve(line, closed); probe = np.linspace(0, 1, 40).astype(F); big = float(np.max(key(wide, probe))); self.count += 1
        if closed: p = np.vstack([p, p[:1]])
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, big * z * 2.6 + 2)
            if not got: continue
            w, X, Y = got; d, _, t, _ = self._near(X, Y, q); W = np.maximum(key(wide, t) * z, .05); u = d / W; f = np.exp(-u * u) * (1 - sharp) + np.maximum(0, 1 - u) * sharp; H = self.H[w]; self.H[w] = np.where(H > LOW / 2, H - key(deep, t) * z * f, H).astype(F)
            if ink is not None: g = key(ink, t) * z * .5; self.mark[w] *= np.clip((d - g) * self.k + .5, 0, 1)
    def raise_(self, line, wide, high, **more): self.carve(line, wide, (lambda t: -key(high, t)), **more)

    def press(self, outline, deep, soft=6, floor=None, stuff=None, ink=False):
        """Sinks an area. With floor it is cut down to that height (an open mouth)."""
        p = curve(outline, True) if isinstance(outline, str) else outline; self.count += 1
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, 4 * z)
            if not got: continue
            w, X, Y = got; d = self._inside(X, Y, q); f = smooth(0, soft * z, d); H = self.H[w]; self.H[w] = (H - deep * z * f if floor is None else np.where(d > 0, np.maximum(H, floor * z) * (1 - f) + floor * z * f, H)).astype(F)
            if stuff: S = self.S[w]; S[d > 0] = self._id(stuff)
            if ink: self.mark[w] *= np.clip(.5 - d * self.k, 0, 1)
    def tint(self, outline, stuff):
        """Changes the material inside an outline."""
        p = curve(outline, True) if isinstance(outline, str) else outline
        for m, z in self.frames:
            got = self._window(self._map(m, p), 2)
            if got: w, X, Y = got; d = self._inside(X, Y, self._map(m, p)); S = self.S[w]; S[d > 0] = self._id(stuff)

    def ground(self, z, mask=None, stuff="field"):
        """The plate below everything."""
        on = self.H < z if mask is None else (self.H < z) & mask; self.H = np.where(on, F(z), self.H); self.S[on] = self._id(stuff)
    def where(self, name): return (self.S == self.names.index(name)) if name in self.names else np.zeros(self.S.shape, bool)
    def grid(self): c = (np.arange(self.n, dtype=F) + .5) / self.k; return np.meshgrid(c, c)

    # ------------------------------------------------ fine surface
    def flow(self, guides, power=2.2, mirror=512):
        """A direction field from a few arrows (x, y, dx, dy) that is smooth in between. With mirror the arrows also count on the other side."""
        if mirror: guides = list(guides) + [(2 * mirror - x, y, -u, v) for x, y, u, v in guides]
        m, z = self.frames[0]; guides = [(*(m[:2, :2] @ (x, y) + m[:2, 2]), *(m[:2, :2] @ (u, v))) for x, y, u, v in guides]
        c = np.linspace(0, self.n / self.k, 129, dtype=F); X, Y = np.meshgrid(c, c); U = np.zeros_like(X); V = np.zeros_like(X); W = np.zeros_like(X)
        for x, y, u, v in guides: l = math.hypot(u, v); w = 1 / (((X - x) ** 2 + (Y - y) ** 2) + 60) ** (power / 2); U += w * u / l; V += w * v / l; W += w
        return cv2.resize(U / W, (self.n, self.n), interpolation=cv2.INTER_CUBIC), cv2.resize(V / W, (self.n, self.n), interpolation=cv2.INTER_CUBIC)
    def comb(self, flow, amount, mask, length=26, grain=1.5, seed=1):
        """Short engraved hair along a direction field: noise that is smeared along the flow. flow: (u, v) arrays of the size of the relief, mask: 0..1."""
        n = self.n; rng = np.random.default_rng(seed); img = cv2.GaussianBlur(rng.normal(0, 1, (n, n)).astype(F), (0, 0), grain * self.k * .5); u, v = flow; l = np.sqrt(u * u + v * v) + 1e-6; u, v = u / l, v / l
        yy, xx = np.mgrid[0:n, 0:n].astype(F); total = img.copy(); steps = max(4, int(length * self.k / 2 / 1.5)); u, v = u.astype(F), v.astype(F)
        for sign in (1, -1):
            x, y = xx.copy(), yy.copy()
            for _ in range(steps):
                du = cv2.remap(u, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); dv = cv2.remap(v, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); x += sign * 1.5 * du; y += sign * 1.5 * dv
                total += cv2.remap(img, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
        total /= total.std() + 1e-6; self.H = np.where(self.H > LOW / 2, self.H + amount * mask * np.clip(total, -2, 2), self.H).astype(F)
