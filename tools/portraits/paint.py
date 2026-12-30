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
    for u in np.linspace(-1, 1, 9):
        for t in np.linspace(-1, 1, 9):
            r2 = u * u + t * t
            if r2 > 1.01: continue
            f = np.maximum(0, (u * np.cos(k) + t * np.sin(k)) + .33 - .9 * (u * np.sin(k) - t * np.cos(k)) ** 2 * 1.4) ** 2 * np.exp(-2.2 * r2); du, dv = a * u, b * t; p = cv2.remap(img, X + (du * c - dv * z).astype("f"), Y + (du * z + dv * c).astype("f"), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); e = (p * p).sum(-1)
            for j in range(N):
                if f[j] > 1e-3: m[j] += p * f[j]; v[j] += e * f[j]; W[j] += f[j]
    out = np.zeros_like(img); n = np.zeros((h, w), "f")
    for j in range(N): mj = m[j] / W[j]; dev = np.sqrt(np.maximum(v[j] / W[j] - (mj * mj).sum(-1), 0)); g = 1 / (1 + (dev * 255 / 6) ** q); out += mj * g[..., None]; n += g
    return out / np.maximum(n, 1e-12)[..., None], ang, an

def bristles(shape, ang, length=9, seed=0):
    """Noise combed along the form: the ridges that a brush leaves in the paint. Mean 0, deviation 1."""
    h, w = shape; r = np.random.default_rng(seed); n = blur(r.normal(size=(h, w)).astype("f"), .7); X, Y = np.meshgrid(np.arange(w, dtype="f"), np.arange(h, dtype="f")); c, s = np.cos(ang).astype("f"), np.sin(ang).astype("f"); acc = n.copy()
    for sign in (1, -1):
        x, y, dx, dy = X.copy(), Y.copy(), c * sign, s * sign
        for _ in range(length):
            x += dx; y += dy; q = cv2.remap(np.dstack([n, c, s]), x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT); acc += q[..., 0]; f = np.sign(q[..., 1] * dx + q[..., 2] * dy); f[f == 0] = 1; dx, dy = q[..., 1] * f, q[..., 2] * f
    acc -= blur(acc, 4); return acc / acc.std()

def canvas(h, w):
    """A fine weave."""
    y, x = np.mgrid[:h, :w].astype("f"); r = np.random.default_rng(3); j = blur(r.normal(size=(h, w)).astype("f"), 2) * 3; a = np.sin((x + j) * 2 * np.pi / 3.1) * (.5 + .5 * np.sin(y * np.pi / 3.1)) + np.sin((y + j) * 2 * np.pi / 3.1) * (.5 - .5 * np.sin(x * np.pi / 3.1)); return a / a.std()

def grade(x, warm=1.):
    """x in display values. A soft S curve, brown shadows, honey in the lights."""
    y = x @ np.array([.30, .59, .11], "f"); c = x + (x - y[..., None]) * .04; k = y[..., None]; s = k * k * (3 - 2 * k); g = (k * .6 + s * .4) / np.maximum(k, 1e-3); c = c * g * .75 + (c * .6 + c * c * (3 - 2 * c) * .4) * .25; sh = np.array([.020, .010, .005], "f") * warm; hi = np.array([.010, .003, -.012], "f") * warm; return np.clip(c + sh * (1 - k) ** 3 * np.minimum(1, k * 9) + hi * np.clip(k - .35, 0, 1), 0, 1)

def finish(rgba, keep=(), strength=1., exposure=1., seed=0, sink=.45, warm=1.):
    """rgba: linear, premultiplied, first row on top. keep: (x, y, rx, ry, weight) in pixels, spots where the fine drawing comes back (eyes, mouth). Returns 8 bit RGBA."""
    h, w = rgba.shape[:2]; a = np.clip(rgba[..., 3], 0, 1).astype("f"); rgb = (rgba[..., :3] / np.maximum(a, 1e-3)[..., None]).astype("f") * exposure; rgb = rgb / (1 + .16 * np.maximum(rgb - .5, 0)); src = srgb(fill(rgb, a)); u = h / 768
    det = np.zeros((h, w), "f"); X, Y = np.meshgrid(np.arange(w), np.arange(h))
    for x, y, rx, ry, k in keep: det = np.maximum(det, k * np.exp(-(((X - x) / rx) ** 2 + ((Y - y) / ry) ** 2) ** 1.5).astype("f"))
    big, _, _ = kuwahara(src, 5.2 * u * strength, s=3.2 * u); fine, ang, an = kuwahara(src, 2.6 * u * strength, s=1.8 * u)
    # broad strokes in the calm areas, small ones where the picture has something to tell
    y = cv2.cvtColor(src, cv2.COLOR_RGB2GRAY); busy = blur(np.abs(y - blur(y, 2.5 * u)), 3 * u); b = smooth(.004, .022, busy); out = big * (1 - b[..., None]) + fine * b[..., None]; out = out * .86 + src * .14
    out = out * (1 - det[..., None]) + (src + (src - blur(src, 1.2 * u)) * .55) * det[..., None]
    br = bristles((h, w), flow(cv2.resize(src, (w, h)), 6 * u)[0], int(13 * u) + 1, seed); relief = br * (1 - .75 * det) * blur(np.random.default_rng(seed + 1).normal(size=(h, w)).astype("f"), 9 * u) * 9 * u; relief = np.clip(relief, -2, 2); lum = out @ np.array([.3, .59, .11], "f"); out = out * (1 + .011 * strength * relief * (.4 + lum))[..., None] + (.0022 * strength * (relief - np.roll(np.roll(relief, 1, 0), 1, 1)))[..., None]
    out = out * (1 + .006 * min(1, u) ** 3 * canvas(h, w) * (1 - det))[..., None]; out = grade(out, warm)
    if sink: t = np.linspace(0, 1, h, dtype="f")[:, None]; out = out * (1 - sink * smooth(.66, 1.12, t + .10 * np.abs(X / w - .42)) )[..., None]
    a = np.clip((a - .02) / .96, 0, 1); return (np.dstack([np.clip(out, 0, 1), a]) * 255 + .5).astype("u1")

def on(rgba8, color=(26, 27, 31)):
    a = rgba8[..., 3:] / 255.; return (rgba8[..., :3] * a + np.array(color) * (1 - a)).astype("u1")
