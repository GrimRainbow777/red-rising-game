"""From the render to the painting: strokes that follow the form, crisp eyes, the brown shadows and warm lights of old varnish, a trace of canvas. Everything in plain numpy, about two seconds."""
import numpy as np, cv2

def srgb(a): a = np.clip(a, 0, 1); return np.where(a < .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055).astype("f")
def blur(a, s): return cv2.GaussianBlur(a, (0, 0), s)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def fill(rgb, a):
    """Continues the colors of the figure into the empty part, so that a brush at the edge never picks up black."""
    out, w = rgb * a[..., None], a.copy(); acc, aw = out.copy(), w.copy()
    for s in (1.5, 3, 6, 12, 24, 60): b, k = blur(out, s), blur(w, s); need = np.clip(1 - aw, 0, 1); f = b / np.maximum(k, 1e-4)[..., None]; g = need * np.minimum(1, k * 30); acc += f * g[..., None]; aw += g
    return acc / np.maximum(aw, 1e-3)[..., None]

def flow(img, s=2.2):
    """Direction along the edges and how clear it is (structure tensor)."""
    g = cv2.cvtColor(img, cv2.COLOR_RGB2GRAY); x, y = cv2.Sobel(g, cv2.CV_32F, 1, 0), cv2.Sobel(g, cv2.CV_32F, 0, 1); E, F, G = blur(x * x, s), blur(x * y, s), blur(y * y, s); d = np.sqrt((E - G) ** 2 + 4 * F * F); l1, l2 = (E + G + d) / 2, (E + G - d) / 2; return np.arctan2(l1 - E, F + 1e-12 * 0 + 0.) if False else .5 * np.arctan2(2 * F, E - G) + np.pi / 2, d / np.maximum(l1 + l2, 1e-7)

def kuwahara(img, radius, q=9., s=2.2):
    """Anisotropic Kuwahara: every spot takes the calmest of eight wedges of an ellipse that lies along the form. This is what makes flat, sharp edged strokes out of noise and soft gradients."""
    h, w = img.shape[:2]; ang, an = flow(img, s); X, Y = np.meshgrid(np.arange(w, dtype="f"), np.arange(h, dtype="f")); radius = np.broadcast_to(np.asarray(radius, "f"), (h, w)); a = radius * (1 + an); b = radius / (1 + an); c, z = np.cos(ang).astype("f"), np.sin(ang).astype("f")
    N = 8; m = np.zeros((N, h, w, 3), "f"); v = np.zeros((N, h, w), "f"); W = np.zeros(N, "f"); k = np.arange(N) * 2 * np.pi / N
    for u in np.linspace(-1, 1, 7):
        for t in np.linspace(-1, 1, 7):
            r2 = u * u + t * t
            if r2 > 1.01: continue
            f = np.maximum(0, (u * np.cos(k) + t * np.sin(k)) + .33 - .9 * (u * np.sin(k) - t * np.cos(k)) ** 2 * 1.4) ** 2 * np.exp(-2.2 * r2); du, dv = a * u, b * t; p = cv2.remap(img, X + (du * c - dv * z).astype("f"), Y + (du * z + dv * c).astype("f"), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); e = (p * p).sum(-1)
            for j in range(N):
                if f[j] > 1e-3: m[j] += p * f[j]; v[j] += e * f[j]; W[j] += f[j]
    out = np.zeros_like(img); n = np.zeros((h, w), "f")
    for j in range(N): mj = m[j] / W[j]; dev = np.sqrt(np.maximum(v[j] / W[j] - (mj * mj).sum(-1), 0)); g = 1 / (1 + (dev * 255 / 6) ** q); out += mj * g[..., None]; n += g
    return out / np.maximum(n, 1e-12)[..., None], ang, an

_stamps = {}
def stamp(w, l, k, n=24):
    """The mark of a bristle brush: (opacity, height of the paint) of a stroke w wide and l long, turned to angle k of n. Five different ones each."""
    key = (w, l, k)
    if key not in _stamps:
        r = np.random.default_rng(int(w * 100 + l)); R = int(np.ceil(l / 2 + w / 2)) + 2; y, x = np.mgrid[-R:R + 1, -R:R + 1].astype("f"); a = np.pi * k / n; p, q = x * np.cos(a) + y * np.sin(a), -x * np.sin(a) + y * np.cos(a); out = []
        for v in range(5):
            c = r.uniform(-.12, .12); q2 = q - c * p * p / l * 2; hair = np.interp(q2 / w * 2, np.linspace(-1.1, 1.1, 15), r.uniform(.25, 1, 15)); drag = np.clip((p + l / 2) / l, 0, 1); d = np.maximum(np.abs(q2) - w / 2, 0); body = np.clip(1 - np.hypot(np.maximum(np.abs(p) - (l - w) / 2, 0), np.minimum(np.abs(q2), w)) / (w / 2) + .55, 0, 1); m = np.clip(body * 1.6, 0, 1) * np.clip(1.25 - .75 * drag * (1.35 - hair), 0, 1); out.append(((m * .92).astype("f"), (hair * (.6 + .4 * (1 - drag)) * m).astype("f")))
        _stamps[key] = R, out
    return _stamps[key]

def strokes(src, ang, detail, u=1., seed=0):
    """Paints the picture again with some ten thousand strokes in three sizes: broad ones everywhere, small ones where the broad ones miss something. Returns the painting and the relief of the paint."""
    h, w = src.shape[:2]; r = np.random.default_rng(seed); out = blur(src, 5 * u); rel = np.zeros((h, w), "f"); n = 24
    for wide, long, grid, limit in ((15, 40, 7.5, 0), (8.5, 25, 4.6, .012), (4.6, 14, 2.9, .020)):
        wide, long, grid = wide * u, long * u, max(grid * u, 1.5); ref = blur(src, wide * .22); err = blur(np.abs(ref - out).max(-1), wide * .3); y, x = np.meshgrid(np.arange(0, h, grid), np.arange(0, w, grid), indexing="ij"); y = np.clip(y + r.uniform(-.6, .6, y.shape) * grid, 0, h - 1).ravel().astype(int); x = np.clip(x + r.uniform(-.6, .6, x.shape) * grid, 0, w - 1).ravel().astype(int); o = r.permutation(len(x)); x, y = x[o], y[o]
        if limit: k = err[y, x] > limit * r.uniform(.6, 1.6, len(x)); x, y = x[k], y[k]
        a = ang[y, x] + r.normal(0, .16, len(x)); ki = np.round(a / np.pi * n).astype(int) % n; col = ref[y, x] * (1 + r.normal(0, .016, (len(x), 1))) + r.normal(0, .0045, (len(x), 3)); v = r.integers(0, 5, len(x))
        for i in range(len(x)):
            R, st = stamp(wide, long, int(ki[i])); m, b = st[v[i]]; X, Y = x[i], y[i]; y0, y1, x0, x1 = max(Y - R, 0), min(Y + R + 1, h), max(X - R, 0), min(X + R + 1, w); sl = (slice(y0 - Y + R, y1 - Y + R), slice(x0 - X + R, x1 - X + R)); q = m[sl]; t = out[y0:y1, x0:x1]; t += (col[i].astype("f") - t) * q[..., None]; z = rel[y0:y1, x0:x1]; z += (b[sl] - z) * q
    return out, rel

def canvas(h, w):
    """A fine weave."""
    y, x = np.mgrid[:h, :w].astype("f"); r = np.random.default_rng(3); j = blur(r.normal(size=(h, w)).astype("f"), 2) * 3; k = blur(r.normal(size=(h, w)).astype('f'), 14) * 24; a = np.sin((x + j) * 2 * np.pi / 3.1) * (.5 + .5 * np.sin(y * np.pi / 3.1)) + np.sin((y + j) * 2 * np.pi / 3.1) * (.5 - .5 * np.sin(x * np.pi / 3.1)); return a / a.std() * np.clip(.7 + k, 0, 1.6)

def grade(x, warm=1.):
    """x in display values. A soft S curve, brown shadows, honey in the lights."""
    y = x @ np.array([.30, .59, .11], "f"); c = x + (x - y[..., None]) * .04; k = y[..., None]; s = k * k * (3 - 2 * k); g = (k * .42 + s * .58) / np.maximum(k, 1e-3); c = c * g * .75 + (c * .6 + c * c * (3 - 2 * c) * .4) * .25; sh = np.array([.020, .010, .005], "f") * warm; hi = np.array([.010, .000, -.004], "f") * warm; return np.clip(c + sh * (1 - k) ** 3 * np.minimum(1, k * 9) + hi * np.clip(k - .35, 0, 1), 0, 1)

def finish(rgba, keep=(), strength=1., exposure=1., seed=0, sink=.30, warm=1., brush=.75, sparks=()):
    """rgba: linear, premultiplied, first row on top. keep: (x, y, rx, ry, weight) in pixels, spots where the fine drawing comes back (eyes, mouth). sparks: (x, y, radius, strength), the last touch of white in the eyes. Returns 8 bit RGBA."""
    h, w = rgba.shape[:2]; a = np.clip(rgba[..., 3], 0, 1).astype("f"); rgb = (rgba[..., :3] / np.maximum(a, 1e-3)[..., None]).astype("f") * exposure; t = np.maximum(rgb - .55, 0); rgb = np.minimum(rgb, .55) + .45 * t / (t + .45); src = srgb(fill(rgb, a)); u = h / 768
    det = np.zeros((h, w), "f"); X, Y = np.meshgrid(np.arange(w), np.arange(h))
    for x, y, rx, ry, k in keep: det = np.maximum(det, k * np.exp(-(((X - x) / rx) ** 2 + ((Y - y) / ry) ** 2) ** 1.5).astype("f"))
    big, _, _ = kuwahara(src, 4.6 * u * strength, s=3.2 * u); fine, ang, an = kuwahara(src, 2.6 * u * strength, s=1.8 * u)
    # broad strokes in the calm areas, small ones where the picture has something to tell
    y = cv2.cvtColor(src, cv2.COLOR_RGB2GRAY); busy = blur(np.abs(y - blur(y, 2.5 * u)), 3 * u); b = smooth(.004, .022, busy); out = big * (1 - b[..., None]) + fine * b[..., None]; out = out * .78 + src * .22
    out = out * (1 - det[..., None]) + (src + (src - blur(src, 1.2 * u)) * .55) * det[..., None]
    lum = lambda a: a @ np.array([.3, .59, .11], "f")
    wild = flow(src, 6 * u)[0]; still = np.clip(flow(src, 3 * u)[1] * 1.2, 0, 1); two = np.stack([np.cos(2 * wild) * (1 - still) + np.cos(2 * ang) * still, np.sin(2 * wild) * (1 - still) + np.sin(2 * ang) * still], -1).astype("f"); two = blur(two, 2.5 * u); st, rel = strokes(src, .5 * np.arctan2(two[..., 1], two[..., 0]), det, u, seed); g = (brush * (1 - .92 * det) * (1 - .62 * b))[..., None]; out = out * (1 - g) + st * g
    rel = blur(rel, .55 * u); ridge = rel - np.roll(np.roll(rel, 1, 0), 1, 1); out = out + (np.clip(ridge, -.4, .4) * .10 * (.15 + lum(out)))[..., None] * g
    out = out * (1 + .0045 * min(1, u) ** 3 * canvas(h, w) * (1 - det))[..., None]; out = grade(out, warm)
    if sink: t = np.linspace(0, 1, h, dtype="f")[:, None]; out = out * (1 - sink * smooth(.66, 1.12, t + .10 * np.abs(X / w - .42)) )[..., None]
    for x, y, r, k in sparks:                                          # a small pane with soft corners, and its pale echo where the light leaves the eye again
        q = ((np.abs(X - x + .15 * (Y - y)) / r) ** 3 + (np.abs(Y - y) / (r * 1.15)) ** 3) ** (1 / 3); m = (np.clip(1.45 - q, 0, 1) * k * .97)[..., None]; out = out * (1 - m) + np.array([1., .965, .90]) * m
        q = np.hypot((X - x - 2.6 * r) / (r * 1.5), (Y - y - 2.7 * r) / (r * 1.3)); out = out * (1 + .55 * k * np.exp(-q ** 2))[..., None]
    a = np.clip((a - .02) / .96, 0, 1); return (np.dstack([np.clip(out, 0, 1), a]) * 255 + .5).astype("u1")

def on(rgba8, color=(26, 27, 31)):
    a = rgba8[..., 3:] / 255.; return (rgba8[..., :3] * a + np.array(color) * (1 - a)).astype("u1")
