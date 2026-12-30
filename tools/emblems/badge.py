"""What all badges of the Houses share: the inverted triangle, its rim, the enamel, and the way a relief becomes colors."""
from relief import *

RIM = 46                                        # width of the rim


def outline(inset=0.0):
    """The triangle: a flat top, sides that bow out a little, the point below."""
    a, b, c = np.array([34, 100.]), np.array([990, 100.]), np.array([512, 940.]); side = lambda p, q, e: bezier(p, (p + q) / 2 + e * np.array([30, -4.]), q, n=40)[:-1]
    top = np.linspace(a, b, 24, endpoint=False); return np.concatenate([top, side(b, c, 1), side(c, a, -1)])

def inside(r):
    """Distance to the edge of the badge for every point, positive inside."""
    X, Y = r.grid(); return r._inside(X, Y, outline()).astype(F)

def run(d, count=None, step=None):
    """Points on a line that runs d inside the edge, from the point below up both sides to the middle of the top: position and direction (degrees), right half only."""
    grow = lambda p, q: (q - p) / np.hypot(*(q - p)); p = outline(); n = len(p); a = int(np.argmin(np.abs(p - [512, 940]).sum(1))); half = p[:a + 1][::-1]; half = half[half[:, 0] >= 511.9]        # point -> right corner -> middle
    corner = int(np.argmax(half[:, 0])); legs = []
    for leg in (half[:corner + 1], half[corner:]):
        t = np.gradient(leg, axis=0); t /= np.hypot(t[:, 0], t[:, 1])[:, None]; legs.append(leg + np.stack([t[:, 1], -t[:, 0]], 1) * d)
    out = []
    for leg in legs:
        l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(leg, axis=0).T))]); m = max(2, int(l[-1] / step)); at = np.linspace(0, l[-1], m); q = np.stack([np.interp(at, l, leg[:, 0]), np.interp(at, l, leg[:, 1])], 1); t = np.gradient(q, axis=0); out.append((q, np.degrees(np.arctan2(t[:, 1], t[:, 0]))))
    return out

def free(x, y): return min(np.hypot(x - 512, y - 940) - 44, 990 - 46 - x) >= 0

def rim(r, d, ornament=None, metal="rim", stud=None):
    """The rim: an outer cord, a channel with an ornament, an inner cord, and the wall down to the enamel."""
    k = [(0, 6), (2, 26), (3.5, 33), (6.5, 40), (10, 42), (13, 38), (15, 30), (17, 25), (24, 22), (31, 25), (33, 31), (35.5, 40), (39, 44), (42.5, 40), (44.5, 30), (RIM, 12), (RIM + 1.5, 0)]; x, y = zip(*k)
    fine = np.interp(np.linspace(-2, 50, 1041), x, y, left=6, right=0); fine = cv2.GaussianBlur(fine.astype(F).reshape(1, -1), (0, 0), 14).ravel(); z = np.interp(d, np.linspace(-2, 50, 1041), fine).astype(F)
    on = d < RIM + 1.2; new = np.where(on, z, LOW); up = new > r.H; r.H = np.maximum(r.H, new.astype(F)); r.S[up & on] = r._id(metal); r.S[up & (d > 15.2) & (d < 32.8)] = r._id("channel"); r.stuff = metal
    if ornament: ornament(r)
    if stud: stud(r)

def laurel(r, step=15):
    """A garland of bay leaves that climbs from the point to the middle of the top."""
    keep = r.mark.copy()
    for leg in run(24, step=step):
        for (x, y), a in zip(*leg):
            if not free(x, y) or (x < 520 and y < 300): continue
            with r.both(), r.at(x, y, turn=a):
                for e in (-1, 1): r.stroke([(-4, 0), (6, e * 4.6), (17, e * 7.6)], lambda t: 4.4 * leaf(np.clip(t * .94 + .03, 0, 1)), 5.5, 24, groove=3, reach=1.6, ridge=.5, steep=3)
                r.stroke([(-3, 0), (8, 0), (20, 0)], lambda t: 4.6 * leaf(np.clip(t * .94 + .03, 0, 1)), 7, 28, groove=3, reach=1.6, ridge=.6, steep=3)
    r.mark = keep

def bosses(r):
    """A round boss on each upper corner, and beads that fill the tips of the channel."""
    r.blob(512, 903, 7, 8, 40, 14, how="lay", groove=4, reach=2)
    with r.both(): r.blob(66, 120, 6, 5.5, 40, 14, how="lay", groove=4, reach=2); r.blob(92, 134, 16, 16, 52, 22, how="lay", groove=6, reach=3); r.blob(92, 134, 8, 8, 59, 10, how="lay", groove=4, reach=2)
def studs(r):
    """The bosses, and a knot in the middle of the top where the garland closes."""
    bosses(r)
    with r.both():
        for e in (0, 1): r.stroke([(514, 124), (526, 124 - 9 + 18 * e), (546, 124 - 5 + 10 * e)], lambda t: 5 * leaf(np.clip(t * .94 + .03, 0, 1)), 7, 28, groove=3, reach=1.6, ridge=.5)
    r.blob(512, 124, 11, 11, 54, 18, how="lay", groove=5, reach=3)

def rays(r, x, y, count=120, wave=11.0, bend=.5):
    """A guilloche for below the enamel: engraved rays that waver on their way out."""
    X, Y = r.grid(); a = np.arctan2(Y - y, X - x); q = np.hypot(X - x, Y - y); return (np.abs(np.sin(a * count / 2 + bend * np.sin(q / wave))) ** .7).astype(F)

def cavity(H, k):
    """0..1: how deep a point lies below what is around it, and how much it stands out."""
    H = np.maximum(H, -6); deep = np.zeros_like(H); high = np.zeros_like(H)
    for s, a in ((2.0, .5), (5, .5), (13, .5), (32, .35)): v = (cv2.GaussianBlur(H, (0, 0), s * k) - H) / (s * 1.5); deep += a * np.clip(v, 0, 1); high += a * np.clip(-v, 0, 1)
    return np.clip(deep, 0, 1), np.clip(high, 0, 1)

def paint(r, stuffs, patina=(.055, .022, .010), age=1.0, seed=3):
    """Turns the materials into pictures for the forge. stuffs: name -> (color, metal, roughness, coat, how much patina gathers in it)."""
    n = r.n; color = np.zeros((n, n, 3), F); look = np.zeros((n, n, 3), F); aged = np.zeros((n, n), F)
    for name, (c, metal, rough, coat, old) in stuffs.items(): on = r.where(name); color[on] = c; look[on] = (metal, rough, coat); aged[on] = old
    soft = .55 * r.k; color, look, aged = (cv2.GaussianBlur(a, (0, 0), soft) for a in (color, look, aged)); deep, high = cavity(r.H, r.k); rng = np.random.default_rng(seed)
    cloud = sum(cv2.resize(rng.normal(0, 1, (m, m)).astype(F), (n, n), interpolation=cv2.INTER_CUBIC) * w for m, w in ((8, .5), (24, .35), (90, .3), (300, .2)))
    old = np.clip(deep * (1.25 + .25 * cloud) * age, 0, 1) * aged; color = color * (1 - old[..., None] * .92) + np.array(patina, F) * old[..., None] * .92; color *= (1 + .10 * high * aged)[..., None]
    look[..., 1] = np.clip(look[..., 1] + aged * (.30 * old + .035 * cloud - .06 * high), .05, .95); look[..., 0] *= 1 - .5 * old; return color.astype(F), look.astype(F)
