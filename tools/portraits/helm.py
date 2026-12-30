"""The voice under the helm: nobody's face. Our own design: a lantern of the deep mines, made into a hood of riveted iron. Where a face should be stands a caged lamp, and what burns in it looks out between the bars.

    helm.build() -> objects around the head of base.py (chin at z = 1.50, crown at 1.735)"""
import numpy as np
import base, eyes, dress, dress_stuff as M, dress_trim as T
from skin import Noise

C = np.array([0., -.028])                                            # middle of the bell as seen from above
def bell(phi, z, out=0.):
    """A place on the bell. phi: degrees, 0 = in front, + = towards the left shoulder of the wearer."""
    phi, z = np.broadcast_arrays(np.radians(np.asarray(phi, float)), np.asarray(z, float)); r = np.interp(z, [1.462, 1.480, 1.500, 1.530, 1.580, 1.640, 1.690, 1.722, 1.745, 1.760, 1.768], [.121, .112, .1035, .1035, .1085, .1100, .1030, .0880, .0640, .0360, .003]) + out
    s, c = np.sin(phi), np.cos(phi); k = (np.abs(s) ** 2.5 + np.abs(c) ** 2.5) ** (-1 / 2.5); return np.stack([C[0] + r * k * s, C[1] - r * 1.17 * k * c, z], -1)

def sheet(name, P, mat, loop=False, res=1.):
    nu, nv = P.shape[:2]; o = base.mesh(name, P.reshape(-1, 3), [[int(i) for i in f] for f in T.grid(nu, nv, loop)]); a = np.cumsum(np.r_[0, np.linalg.norm(np.diff(P[:, nv // 2], axis=0), axis=1)]); b = np.cumsum(np.r_[0, np.linalg.norm(np.diff(P[nu // 2], axis=0), axis=1)])
    dress._uv(o, np.stack(np.broadcast_arrays(a[:, None], b[None]), -1).reshape(-1, 2)); o.data.materials.append(mat); return o
def plate(name, p0, p1, z0, z1, mat, out=.0035, thick=.003, nu=90, nv=60):
    """A plate that lies on the bell, with its own thickness and a soft edge."""
    u = np.linspace(p0, p1, nu); v = np.linspace(z0, z1, nv); U, V = np.meshgrid(u, v, indexing="ij"); a, b = np.minimum(U - p0, p1 - U) / 1.6, np.minimum(V - z0, z1 - V) / .003; e = np.clip(np.minimum(abs(a), b), 0, 1); return sheet(name, bell(U, V, out - thick * (1 - e) ** 2 * 1.4 + .0009 * Noise.at(np.stack([U, V * 900, 0 * U], -1).reshape(-1, 3), 22, 5).reshape(U.shape)), mat)
def rivets(at, mat, r=.0042, name="rivets"):
    parts = []; th, ph = np.meshgrid(np.linspace(0, np.pi / 2, 7), np.linspace(0, 2 * np.pi, 13)[:-1], indexing="ij"); d = np.stack([np.sin(th) * np.cos(ph), .62 * np.cos(th), np.sin(th) * np.sin(ph)], -1).reshape(-1, 3) * r; P, F, n = [], [], 0; g = T.grid(7, 12, False, True)
    for q, out in at: y = out / np.linalg.norm(out); x = np.cross(y, [0, 0, 1.]); x /= np.linalg.norm(x) + 1e-9; z = np.cross(x, y); P.append(q + d @ np.stack([x, y, z])); F += [[int(i) + n for i in f] for f in g]; n += len(d)
    o = base.mesh(name, np.concatenate(P), F); dress._uv(o, np.concatenate(P)[:, [0, 2]]); o.data.materials.append(mat); return o
def normal(phi, z): a = bell(phi, z, .0); b = bell(phi, z, .01); return b - a
def ring(cx, cz, r, n=120, y=0.): a = np.linspace(0, 2 * np.pi, n + 1); return np.stack([cx + r * np.cos(a), 0 * a + y, cz + r * np.sin(a)], 1)

def build(seed=1):
    iron = M.metal("iron", rough=.50, scratch=.9, hammer=.55, old=.6); dark = M.metal("iron", rough=.62, scratch=.5, hammer=.3, old=.9); worn = M.metal("steel", rough=.34, scratch=1.); lamp = M.glow("#d9ff9a", 5.); core = M.glow("#fbffe2", 16.); o = []
    U, V = np.meshgrid(np.linspace(0, 360, 241)[:-1], np.r_[np.linspace(1.462, 1.72, 110), np.linspace(1.724, 1.768, 30)], indexing="ij"); q = np.stack([U, V * 900, 0 * U], -1).reshape(-1, 3); dent = Noise.at(q, 34, seed + 3).reshape(U.shape); o.append(sheet("bell", bell(U, V, .0012 * dent - .004 * np.exp(-((U - 312) / 16) ** 2 - ((V - 1.69) / .018) ** 2)), iron, True))
    # hoops and straps hold the plates together
    hoops = [plate("hoop low", 0, 359.9, 1.474, 1.494, dark, .0050, nu=240, nv=24), plate("hoop high", 0, 359.9, 1.681, 1.697, dark, .0042, nu=240, nv=20)]; straps = [plate(f"strap {p}", p - 5.5, p + 5.5, 1.492, 1.752, dark, .0040, nu=20, nv=110) for p in (-62, 62, -118, 118, 180)]; o += hoops + straps
    at = [(bell(p, z, .0050), normal(p, z)) for z, k in ((1.484, 26), (1.689, 22)) for p in np.linspace(0, 360, k + 1)[:-1]] + [(bell(p, z, .0046), normal(p, z)) for p in (-62, 62, -118, 118) for z in np.linspace(1.512, 1.735, 9) if abs(z - 1.689) > .012]; o.append(rivets(at, worn))
    # the port of the lamp: a thick flange, a throat, the glass, the cage
    cz, R = 1.602, .063; y0 = bell(0, cz)[1] - .010; th = np.linspace(0, 2 * np.pi, 161); prof = [(R + .021, .034), (R + .021, .006), (R + .018, .0), (R + .010, -.003), (R + .004, -.004), (R, -.001), (R - .003, .006), (R - .004, .030)]
    P = np.stack([np.stack([r * np.sin(th), 0 * th + y0 + y, cz + r * .92 * np.cos(th)], -1) for r, y in prof], 1); f = sheet("flange", P[::-1], dark, True) if False else sheet("flange", P, dark); o.append(f)
    o.append(rivets([(np.array([(R + .0125) * np.sin(a), y0 - .0025, cz + (R + .0125) * .92 * np.cos(a)]), np.array([0, -1., 0])) for a in np.linspace(0, 2 * np.pi, 13)[:-1] + .26], worn, .0052, "bolts"))
    r = np.linspace(0, R + .002, 24); G = np.stack([np.outer(np.sin(th), r), y0 + .026 - .012 * np.cos(np.outer(np.ones_like(th), r / R) * np.pi / 2), cz + .92 * np.outer(np.cos(th), r)], -1); o.append(sheet("glass", G, lamp))
    for sx in (-1, 1): a = np.linspace(0, 1, 40); w = np.stack([sx * .020 + .0045 * np.sin(a * 21), 0 * a + y0 + .010, cz - .030 + .060 * a], 1); o.append(eyes.tube("wick", w, .0024, core, 8))                 # two wicks burn side by side, like a glance
    bow = lambda t: -.0135 * np.cos(np.clip(t, -1, 1) * np.pi / 2) ** .7
    for x in (-.040, -.0135, .0135, .040): h = np.sqrt(1 - (x / (R + .006)) ** 2) * (R + .006) * .92; t = np.linspace(-1, 1, 50); o.append(eyes.tube("bar", np.stack([x + 0 * t, y0 - .002 + bow(t), cz + h * t], 1), .0040, iron, 10))
    for z in (-.024, .024): h = np.sqrt(1 - (z / (R + .006)) ** 2) * (R + .006); t = np.linspace(-1, 1, 50); o.append(eyes.tube("bar", np.stack([h * t, y0 - .0055 + bow(t), cz + z + 0 * t], 1), .0034, iron, 10))
    # a brow of iron over the lamp, bent down in the middle like a frown
    t = np.linspace(-1, 1, 70); v = np.linspace(0, 1, 26); A, B = np.meshgrid(t, v, indexing="ij"); x = .098 * A; far = bell(np.degrees(A * .86), 1.672 - .004 * abs(A)); ed = np.stack([x, y0 - .020 + .064 * abs(A) ** 2.3, 1.655 + .012 * abs(A) - .011 * np.exp(-(A / .22) ** 2)], -1); o.append(sheet("brow", far * (1 - B[..., None]) + ed * B[..., None] + np.stack([0 * B, 0 * B, .010 * np.sin(B * np.pi)], -1), iron)); o.append(eyes.tube("brow edge", ed[:, 0], .0032, worn, 10))
    # two breathing cans low on the jaw with ribbed hoses, and the eye by which a lantern hangs
    for s in (-1, 1):
        a = np.array(bell(s * 47, 1.512, .004)); d = np.array([s * .62, -.72, -.30]); d /= np.linalg.norm(d); e1 = np.cross(d, [0, 0, 1.]); e1 /= np.linalg.norm(e1); e2 = np.cross(e1, d); pr = [(.0, .034), (.021, .034), (.0235, .036), (.0235, .044), (.021, .046), (.0195, .046), (.0185, .043), (.0, .043)]; tt = np.linspace(0, 2 * np.pi, 61); o.append(sheet("can", np.stack([a + (np.cos(tt)[:, None] * e1 + np.sin(tt)[:, None] * e2) * r + d * h * .72 for r, h in [(.021, -.02)] + pr[1:]], 1), dark)); o.append(rivets([(a + d * .0325 + (np.cos(k) * e1 + np.sin(k) * e2) * .0105, d) for k in np.linspace(0, 2 * np.pi, 7)[:-1]], M.metal("iron", rough=.8, old=1.), .0032, "holes"))
        k = np.linspace(0, 1, 160); p0 = a + d * .004 - np.array([0, 0, .020]); p1 = np.array([s * .150, -.055, 1.415]); m = np.array([s * .135, -.150, 1.455]); path = (1 - k)[:, None] ** 2 * p0 + 2 * (k * (1 - k))[:, None] * m + k[:, None] ** 2 * p1; o.append(eyes.tube("hose", path, .0092 + .0016 * np.sin(k * 190), M.rubber("#25262a", rough=.6), 14))
    a = np.linspace(0, 2 * np.pi, 60); o.append(eyes.tube("eye", np.stack([.0165 * np.cos(a), C[1] + 0 * a, 1.779 + .0165 * np.sin(a)], 1), .0042, worn, 10)); return o
