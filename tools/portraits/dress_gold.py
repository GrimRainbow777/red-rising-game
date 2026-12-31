"""What the people of the great Houses wear: uniform, armor, cape, fur, evening dress, the robe of a politician, the plain coat of the Rim."""
import math
import numpy as np
import dress_form as D, dress_trim as T
from dress import *  # noqa


@outfit
def uniform(s, cut=None, high=.056, boards=True, laurels=True, sash=False, cord=False, medals=False, thread=None):
    """The high-collared uniform of a House. cut: guard (one flap across the breast), plastron (a breast piece with two rows of buttons), hussar (rows of braid), court (the front and the collar heavy with gold), night (nothing but one line of color, for the Julii)."""
    p = s.pal; k = whole = coat(s); b = s.b; pit = b.pit; cut = cut or dict(bellona="hussar", lune="court", julii="night", telemanus="plastron").get(p.mark, "guard"); cloth = ("wool", dict(color=p.cloth, seams=("s1", "s2"))); pipe = ("thread", dict(color=thread or p.trim)); red = ("wool", dict(color=p.accent)); x, y, z = k.v["x"], k.v["y"], k.v["z"]; front = y < b.neck[1]
    k.v["s1"] = k.v["arm"]; k.v["s2"] = np.where(front, np.abs(x) - (.088 + .9 * np.clip(pit[2] - .06 - z, 0, .2) ** 2 + .35 * np.clip(z - pit[2] + .06, 0, .1)), .05); body = k.clip("neck"); s.add("coat", body, cloth); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y); kw = dict(piping=pipe, pipe_r=.0014); lining = ("wool", dict(color=p.lining))
    if cut == "guard":
        edge = -.014 - .046 * smooth(pit[2] + .004 - z, 0, .085) - .06 * np.clip(pit[2] - .08 - z, 0, .2); k.v["flap"] = np.where(front, x - edge, -.05); f1 = layer(s, "flap", k.clip("neck"), "flap", cloth, .0022, soft=("far",), **kw); buttons(s, spots(down(longest(f1.lines("flap", .013))), .030, .047))
    elif cut == "plastron":
        k.v["breast"] = np.where(front, (.062 + .030 * smooth(z, pit[2] - .20, pit[2] - .035) - .028 * smooth(z, pit[2] - .030, pit[2] + .012)) - np.abs(x), -.05); f1 = layer(s, "plastron", k.clip("neck"), "breast", red, .0030, **kw); [buttons(s, spots(down(l), .022, .037), .0078) for l in f1.lines("breast", .0135, .1)]; f1.v["in"] = f1.v["breast"]; [s.add("plastron line", T.tube(l.even(.002, 3), .0010, 7, lift=.0008), pipe) for l in f1.lines("breast", .0265, .1)]
    elif cut == "hussar": frogs(s, body, pipe)
    elif cut == "court":
        k.v["flap"] = np.where(front, x + .0015, -.05); f1 = layer(s, "front", k.clip("neck"), "flap", cloth, .0020, soft=("far",)); body.v["mid"] = np.where(body.v["y"] < b.neck[1], np.abs(body.v["x"]) - .004, .05)
        on = lambda l: f1 if l.p[:, 0].mean() > 0 else body
        for l in body.lines("mid", .016, .1): l = down(l).even(.002, 4); l = T.Line(*on(l).lay(l.p)); s.add("embroidery", relief(beside(l, on(l)), T.scroll(), .030, l.length, .0019, taper=lambda a, b_: 1.), pipe)
        for d in (.0002, .0345): [s.add("embroidery edge", T.rope(T.Line(*on(l).lay(down(l).even(.002, 4).p)), .0014, 2, .0055), pipe) for l in body.lines("mid", d, .1)]
        for m in (1, -1):
            # Under the embroidery a spray of laurel over the breast.
            l = T.line([body.shot(m * .052, pit[2] - .150, -1)[0], body.shot(m * .078, pit[2] - .110, -1)[0], body.shot(m * .122, pit[2] - .078, -1)[0]], .002); l = T.Line(*on(l).lay(l.p)).even(.002, 4); s.add("spray", relief(beside(l, on(l)), T.laurel(), .026, l.length, .0017, taper=lambda a, b_: np.clip((l.length - a) / .02, 0, 1) > np.abs(b_) / .013), pipe)
    elif cut == "night":
        edge = -.020 - .62 * np.clip(pit[2] + .01 - z, 0, .3) ** 1.0; k.v["flap"] = np.where(front, x - edge, -.05) * .85; f1 = layer(s, "flap", k.clip("neck"), "flap", cloth, .0022, soft=("far",), piping=("silk", dict(color=p.accent, rough=.3)), pipe_r=.0022); s.add("gold line", T.tube(down(longest(f1.lines("flap", .0050))).even(.002, 3), .0008, 7, lift=.0006), pipe)
        q, n = body.shot(-.082, pit[2] - .085, -1, .002); sign(s, q, n, .046)
    c = collar(s, whole, cloth, lining, piping=pipe if cut != "night" else ("silk", dict(color=p.accent, rough=.3)), h=high, back=high + .004); s.collar = c
    if laurels and cut != "court": trim_collar(s, c, laurel=cut != "night")
    if cut == "court":
        for m in (1, -1):
            def f(a, b_, lift, m=m): u = (a + .006 + c.gap / 2) / c.len; q, n = c.at(u if m > 0 else 1 - u, .5 + b_ / np.maximum(c.height(u), .040), c.thick / 2 + .0002); return q, n
            s.add("collar embroidery", relief(f, T.scroll(), .036, .125, .0018), pipe)
    if boards: st = red if cut in ("guard", "night") else cloth if cut == "court" else lining; [board(s, body, d, st) for d in (boards if isinstance(boards, str) else "lr")]
    if sash: band_of_honor(s, body)
    if cord: cords(s, body, pipe)
    if medals: stars(s, body)
    return body


def down(l): return l if l.p[0, 2] > l.p[-1, 2] else l.back()


def frogs(s, body, pipe, rows=8, step=.0215):
    """The breast of a hussar: cords of braid from side to side, a knot at each end, a ball button in the middle of each."""
    b = s.b; z0 = b.pit[2] - .022
    for i in range(rows):
        z = z0 - i * step; w = .134 - .0072 * i if i > 2 else (.082, .108, .122)[i]; balls = []
        for d in (-.0036, .0036):
            t = np.linspace(-1, 1, 160); q, n = body.shot(t * w, z + d * (1 - np.abs(t) ** 8) - .006 * np.abs(t) ** 2, -1, 0.); s.add("frog", T.rope(T.Line(q, n), .00185, 2, .0062), pipe)
        for m in (1, -1):
            a = np.linspace(0, 2 * np.pi, 140); r = .0098 * np.abs(np.cos(1.5 * a)) ** .8 + .0014; cx, cz = m * (w + .0085), z - .0075; q, n = body.shot(cx + m * r * np.cos(a), cz + r * np.sin(a), -1, .0004); s.add("frog knot", T.rope(T.Line(q[:-1], n[:-1], True), .00165, 2, .0056), pipe); balls.append(body.shot(m * w * .58, z - .002, -1, .0030))
        balls.append(body.shot(0., z, -1, .0036)); a = T.lathe([(.0066 * math.sin(t), .0052 + .0066 * math.cos(t)) for t in np.linspace(.001, 2.7, 14)], 24); s.add("ball buttons", T.join([T.place(a, q, n) for q, n in balls]), ("metal", dict(color=s.pal.trim, rough=.16)))


def cords(s, body, pipe, m=-1):
    """The cords of an adjutant: two braids from the shoulder to the buttons."""
    b = s.b; a = body.shot(m * (abs(b.shoulder_l[0]) - .030), b.shoulder_l[2] + .035, -1, .006)[0]
    for i, (sag, x1, z1, r) in enumerate(((.040, .004, -.064, .0033), (.078, .004, -.066, .0033), (.018, .004, -.062, .0024))): e = body.shot(x1, b.pit[2] + z1, -1, .004)[0]; t = np.linspace(0, 1, 70)[:, None]; w = a + [0, 0, -.004 * i] + (e - a) * t; w[:, 2] -= (sag * 4 * t * (1 - t))[:, 0]; q, n = body.lay(w, .0024 + .002 * i); s.add("cords", T.rope(T.Line(q, n).even(.002, 4), r, 3, .013), pipe)
    for x1, z1, r in ((.004, -.064, .0082), (None, None, .0070)): q, n = body.shot(x1, b.pit[2] + z1, -1, .008) if x1 is not None else (a, np.array([m * .5, -1., .6])); buttons(s, [(q, n)], r, name="cord button")


def stars(s, body):
    """Two orders on the breast: a star of rays with enamel in it, a smaller one below."""
    b = s.b; p = s.pal
    for x, z, r in ((.082, -.098, .026), (.112, -.142, .019)):
        q, n = body.shot(x, b.pit[2] + z, -1, .003); a = np.linspace(0, 2 * np.pi, 16 * 6 + 1)[:-1]; u = np.linspace(0, 1, 14)[:, None]; ray = .62 + .38 * np.abs(((a / (2 * np.pi) * 16) % 1) - .5) * 2 * (1 - .28 * (np.floor(a / (2 * np.pi) * 16 + .5) % 2)); R = u * r * ray; h = .0040 * (1 - u ** 1.5) + .0012 * np.cos(a * 16) * u * (1 - u) * 2; P = np.stack([R * np.cos(a), R * np.sin(a), h], -1); s.add("star", T.place((P.reshape(-1, 3), T.grid(14, 96, loop_v=True), P.reshape(-1, 3)[:, :2]), q, n), ("metal", dict(color=p.trim, rough=.2))); bd = T.badge(p.mark, r * .74, .0022, 150, "round"); s.add("star heart", (*T.place(bd, q + n * .0040, n), bd[3]), ("inlay", dict(ground=p.accent, line=p.trim, groundmetal=.15, rough=.1, lo=.08, hi=.14)))


def band_of_honor(s, body, w=.072, color=None):
    """A sash of silk from the right shoulder to the left hip."""
    b = s.b; sh = abs(b.shoulder_l[0]); pit = b.pit; P = np.array([[-sh + .070, b.neck[1] + .05, pit[2] + .02], [-sh + .072, b.neck[1] - .01, pit[2] + .06], [-sh + .080, b.neck[1] - .08, pit[2] + .012], [-.030, pit[1] - .05, pit[2] - .115], [.075, pit[1] - .05, pit[2] - .235]]); l = T.line(P, .003); q, n = body.lay(l.p, .0); l = T.Line(q, n).even(.003, 8); L = l.length; u = np.linspace(-.5, .5, 45)[:, None]; f = beside(l, body); A = np.linspace(0, L, 150)[None]; q, n = f(np.broadcast_to(A, (45, 150)), np.broadcast_to(u * w, (45, 150)), .0045 + .0022 * np.abs(np.sin(u * 13 + np.sin(A * 14) * .5)) ** .7 * np.clip((.5 - np.abs(u)) * 12, 0, 1)); sh_ = Sheet(q); cloth2(s, "sash", sh_, ("silk", dict(color=color or s.pal.accent, rough=.36, crumple=.08)), None, .0016, 2, flip=_inward(sh_))


def trim_collar(s, c, wide=.024, long=.075, sign_at=.018, laurel=True):
    """Laurels in gold thread along both ends of a collar, and the animal of the House in metal in front of them."""
    p = s.pal; h = c.h
    for m in (1, -1):
        def f(a, b, lift): u = (a + sign_at + .016 + c.gap / 2) / c.len; H = np.maximum(c.height(u), wide + .003); q, n = c.at(u if m > 0 else 1 - u, .5 + b / H, c.thick / 2 + .0002); return q, n
        if laurel: s.add("collar laurel", relief(f, T.laurel(), wide, long, .0015, taper=lambda a, b: 1 - .0 * a), ("thread", dict(color=p.trim, size=.0008)))
        q, n = c.at(np.array([sign_at / c.len if m > 0 else 1 - sign_at / c.len]), np.array([.5]), c.thick / 2); sign(s, q[0], n[0], .0255, name="collar sign")


# ------------------------------------------------------------ armor

def blank(wide, high, k=4): return np.zeros((int(high * 1000 * k), int(wide * 1000 * k)))


def art(wide, high, border="laurel", band=.013, line=.0014, motif=None, k=4, sides=True, gap=.0035):
    """The drawing for a plate of this size in meters: a frame of two lines with a running ornament between them, and a motif in the field. Gray image, first row on top."""
    im = blank(wide, high, k); H, W = im.shape; e = lambda m: int(round(m * 1000 * k)); y, x = np.mgrid[0:H, 0:W].astype(float); d = np.minimum(y, H - 1 - y); d = np.minimum(d, np.minimum(x, W - 1 - x)) if sides else d; d /= 1000 * k
    if motif is not None:
        inner = gap + (band + line * 2 if border else line) + .002; m = motif(im.shape, k); im = np.where(d > inner, m, 0.)
    def ring(at, w): t = np.clip(1 - np.abs(d - at) / (w / 2), 0, 1); return np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1))
    im = np.maximum(im, ring(gap, line * 1.3))
    if border:
        im = np.maximum(im, ring(gap + band + line, line)); b = dict(laurel=T.laurel, scroll=T.scroll, meander=T.meander)[border](e(band * .92)); h = b.shape[0]
        def run(L): return np.concatenate([b] * (L // b.shape[1] + 2), 1)
        o = e(gap + line * .5 + band * .04); r = run(W); a = np.zeros_like(im); m = W // 2; a[o:o + h, m:] = r[:, :W - m]; a[o:o + h, :m] = r[:, :m][:, ::-1]; a[H - o - h:H - o, m:] = r[:, :W - m]; a[H - o - h:H - o, :m] = r[:, :m][:, ::-1]
        if sides: c = run(H)[:, :H]; q = np.zeros_like(im); q[:, o:o + h] = np.rot90(c); q[:, W - o - h:W - o] = np.rot90(c, -1); keep = (np.minimum(x, W - 1 - x) < np.minimum(y, H - 1 - y)); a = np.where(keep, q, a)
        im = np.maximum(im, np.where((d > gap + line * .7) & (d < gap + band + line * .5), a, 0))
    return np.clip(im, 0, 1)


def plate(s, name, f, wide, high, im, depth=.0014, stuff=None, res=.0009, thick=.0030, rim=.0022, rimstuff=None, keep=None, dome=0.):
    """One plate of armor on a surface f(a, b, lift), a along (0..wide), b from the upper to the lower edge (0..high): chased by the drawing, with a turned rim all round."""
    p_ = s.pal; na, nb = max(12, int(wide / res)), max(12, int(high / res)); A, B = np.meshgrid(np.linspace(0, wide, na), np.linspace(0, high, nb), indexing="ij"); h = T.sample(im, B / high, A / wide * (im.shape[1] - 1) / im.shape[1], (False, False)) if im is not None else np.zeros_like(A); p, n = f(A, B, 0.); p = p + n * (h * depth)[..., None]; q = T.grid(na, nb)
    if (np.cross(p[1:, :-1] - p[:-1, :-1], p[:-1, 1:] - p[:-1, :-1]) * n[:-1, :-1]).sum() < 0: q = q[:, ::-1]
    if keep is not None: q = q[keep(A, B).ravel()[q].all(1)]
    s.add(name, (p.reshape(-1, 3), q, np.stack([A, B], -1).reshape(-1, 2), h.ravel()), stuff or ("inlay", dict(ground=p_.plate, line=p_.trim)))
    if rim:
        t = np.linspace(0, 1, 120); o = np.zeros(120); a = np.r_[t * wide, o + wide, t[::-1] * wide, o]; b = np.r_[o, t * high, o + high, t[::-1] * high]; q, m = f(a, b, 0.); l = T.Line(q[:-1] - m[:-1] * rim * .35, m[:-1], True).even(.0014, 1.5); s.add(name + " rim", T.tube(l, rim, 10), rimstuff or ("metal", dict(color=p_.trim, rough=.22)))
    return f


class Shoulder:
    """The space round a shoulder for plates: at(psi, theta, lift) with psi in degrees in the plane of the chest (-60 towards the neck, 0 up, 90 outward, 180 down) and theta from the back (-90) to the front (+90). The radius is measured on the body, so plates fit a boy and a giant."""
    def __init__(s, fit, side, form, off=.016, size=1.):
        b = fit.b; s.m = 1 if side == "l" else -1; sh = getattr(b, "shoulder_" + side); s.c = np.array([sh[0] - s.m * .004, sh[1] + .002, sh[2] - .012]); s.psi, s.th = np.linspace(-80, 170, 40), np.linspace(-90, 90, 25); P, H = np.meshgrid(s.psi, s.th, indexing="ij"); d = s.ray(P, H); f = form.field(.05, .012); r = np.full(P.shape, .02)
        for _ in range(40): x = form.at(f, (s.c + d * r[..., None]).reshape(-1, 3)).reshape(P.shape); r = np.clip(r + np.clip(off - x, -.01, .01) * .8, .02, .15)
        far = np.median(r[(P > 30) & (P < 100)]); r = np.minimum(r, far * 1.25); r = np.maximum(r, far * .98 * (1 - .10 * np.abs(H / 90) ** 2)); s.r = T.nd.gaussian_filter(r, 3.0, mode="nearest") * size; s.far = far
    def ray(s, psi, th): a, t = np.radians(psi), np.radians(th); return np.stack([s.m * np.sin(a) * np.cos(t), -np.sin(t), np.cos(a) * np.cos(t)], -1)
    def rad(s, psi, th): g = lambda x, a: (np.asarray(x, float) - a[0]) / (a[1] - a[0]); psi, th = np.broadcast_arrays(psi, th); return T.nd.map_coordinates(s.r, [g(psi, s.psi).ravel(), g(th, s.th).ravel()], order=3, mode="nearest").reshape(psi.shape)
    def at(s, psi, th, lift=0.):
        psi, th = np.broadcast_arrays(np.asarray(psi, float), np.asarray(th, float)); p = s.c + s.ray(psi, th) * (s.rad(psi, th) + lift)[..., None]; e = .5; du = s.ray(psi + e, th) * s.rad(psi + e, th)[..., None] - s.ray(psi - e, th) * s.rad(psi - e, th)[..., None]; dv = s.ray(psi, th + e) * s.rad(psi, th + e)[..., None] - s.ray(psi, th - e) * s.rad(psi, th - e)[..., None]; n = np.cross(du, dv); n /= np.maximum(1e-12, np.linalg.norm(n, axis=-1, keepdims=True)); return p, n * np.sign((n * s.ray(psi, th)).sum(-1, keepdims=True))


MOTIFS = {}
def motif(f): MOTIFS[f.__name__] = f; return f
@motif
def feather(shape, k): im = T.feathers(256, 6, 6); n = int(60 * k); im = T.cv2.resize(im, (n, n), interpolation=T.cv2.INTER_AREA); return np.tile(im, (shape[0] // n + 1, shape[1] // n + 1))[:shape[0], :shape[1]] * .9
@motif
def scale_(shape, k): im = T.feathers(256, 8, 8, .35); n = int(56 * k); im = T.cv2.resize(im, (n, n), interpolation=T.cv2.INTER_AREA); return np.tile(im, (shape[0] // n + 1, shape[1] // n + 1))[:shape[0], :shape[1]] * .9
@motif
def flutes(shape, k): x = np.arange(shape[1]) / (9 * k) * 2 * np.pi; return np.broadcast_to(np.clip(np.sin(x) * 1.3, 0, 1)[None] ** .5 * .28, shape).copy()
@motif
def vines(shape, k): h = max(24, min(shape[0], int(34 * k))); b = T.scroll(h); r = np.concatenate([b] * (shape[1] // b.shape[1] + 2), 1); m = shape[1] // 2; o = np.zeros(shape); y0 = max(0, (shape[0] - h) // 2); t = min(h, shape[0]); o[y0:y0 + t, m:] = r[:t, :shape[1] - m]; o[y0:y0 + t, :m] = r[:t, :m][:, ::-1]; return o
@motif
def plain(shape, k): return np.zeros(shape)


ETCH = dict(bellona=("feathers", .11), telemanus=(None, 1), raa=(None, 1), rising=(None, 1))
def STEEL(p): e = ETCH.get(p.mark, ("damask", .10)); return "inlay", dict(ground=p.plate, line=p.trim, etch=e[0], etch_size=e[1])


STYLE = dict(augustus=("vines", "laurel"), bellona=("feather", "meander"), julii=("flutes", "scroll"), lune=("vines", "scroll"), telemanus=("scale_", "meander"), raa=("scale_", None), society=("vines", "laurel"), rising=("plain", None))


@outfit
def armor(s, motif=None, border=None, crest=.022, shoulders="lr"):
    """The armor of a commander: gorget, breastplate with the emblem standing out of it, shoulders of layered plates."""
    p = s.pal; b = s.b; st = STYLE.get(p.mark, STYLE["society"]); mo, bo = MOTIFS[motif or st[0]], border if border is not None else st[1]; pd = lambda b: pads(b, .004, .020, .030); g = s.f.plus(pd(b)); c = region(2); a = np.clip(c.S @ (b.arm["l"] + b.arm["r"]), 0, 1); x = c.S @ b.v; x = g.snap(x, .013, .05, .012); x = D.even(x, c.q, 14); x = g.snap(x, .013, .05, .012, only=True); x = D.even(x, c.q, 3); A, q = D.split(c.q, len(x)); x, a = A @ x, A @ a
    nk = s.around(x); nk = np.where(x[:, 2] > b.pit[2] - .10, nk, .1); nk = np.where((x[:, 2] > b.pit[2] + .045) & (np.abs(x[:, 0]) < .06), -.02, nk); front = x[:, 1] < b.neck[1]; ax = np.abs(x[:, 0]); sh = abs(b.shoulder_l[0]); z = x[:, 2]; hole = sh - .018 - .034 * smooth(b.shoulder_l[2] + .03 - z, 0, .11)
    # A ridge down the middle, as on every breastplate that has to turn a blade.
    n = T.Skin(x, q).n; x = x + n * (.007 * np.exp(-(ax / .012) ** 1.2) * smooth(b.pit[2] - .03 - z, 0, .08) * front)[:, None]
    k = T.Skin(x, q, neck=nk, arm=np.minimum(hole - ax, (.5 - a) * .1), x=x[:, 0], z=z, uv=np.stack([x[:, 0], z], 1)); s.shell = k; steel = STEEL(p); s.cover.append(under(s)); mail = "#%02x%02x%02x" % tuple(int(int(p.plate[i:i + 2], 16) * .35 + 52) for i in (1, 3, 5)); s.add("undersuit", T.Skin(x - n * .010, q, neck=nk, uv=k.v["uv"]).clip("neck"), ("rubber", dict(color=mail, hexes=.0062, rough=.36, coat=.2)))
    # The upper arm: plate with a rim of metal, so that no black gap opens between breast and shoulder.
    ar = T.Skin(x + n * .001, q, x=x[:, 0], z=z, uv=k.v["uv"]); ar.v["sleeve"] = np.maximum(ax - sh + .004, 0) - .012 + .25 * (a - .30); sl = ar.clip("sleeve"); sl.v["h"] = np.zeros(len(sl.p)); s.add("arm plate", sl, steel); [s.add("arm rim", T.tube(l.even(.002, 4), .0026, 8), ("metal", dict(color=p.trim, rough=.22))) for l in sl.rims(.05, "sleeve")]
    k.v["scoop"] = k.v["neck"] - .020 - .012 * (front * np.exp(-(ax / .05) ** 2)); br = k.clip("scoop").clip("arm"); br.v["h"] = np.zeros(len(br.p)); s.add("breast", br, steel); gold = ("metal", dict(color=p.trim, rough=.22))
    for v in ("scoop", "arm"):
        for l in br.rims(.05, v):
            e = l.even(.002, 3); s.add("breast rim", T.rope(T.Line(e.p - e.n * .001, e.n, e.loop), .0032, 2, .010) if v == "scoop" else T.tube(e, .0030, 10), gold)
    for l in k.lines("arm", .013): l = l.even(.002, 4); s.add("breast band", relief(beside(l, br), T.laurel() if bo == "laurel" else T.scroll(), .014, l.length, .0016, ground=.0002), steel)
    for l in k.lines("arm", .0225): s.add("breast line", T.tube(l.even(.002, 4), .0011, 8), gold)
    # The emblem of the House, large, on the heart of the plate.
    w = .128; im = T.emblem(p.mark, 420, 10); zc = b.pit[2] - .116; f = lambda a, c_, l: br.shot(a - w / 2, zc - c_, -1, l); part = relief(f, im, w, w, .0085, .0006, flip=False); s.add("breast emblem", part, ("metal", dict(color=p.trim, chased=True, rough=.24)))
    # The gorget: a standing plate round the neck and two that lie on the breast.
    lower = k.moved(.0065); lower.v["out"] = .040 + .010 * np.where(front, np.exp(-(ax / .045) ** 2), 0) - lower.v["neck"]; lower.v["in"] = lower.v["neck"] + .001; lo = lower.clip("out").clip("in"); lo.v["h"] = np.zeros(len(lo.p)); s.add("gorget", lo, steel)
    for l in lo.rims(.05, "out"): e = l.even(.002, 3); s.add("gorget rim", T.tube(e, .0028, 10), gold)
    for l in lower.lines("out", .0125)[:1]: l = l.even(.002, 4); s.add("gorget band", relief(beside(l, lo), T.meander() if bo == "meander" else T.scroll(), .0155, l.length, .0016, ground=.0002), steel)
    for l in lower.lines("out", .0225)[:1]: s.add("gorget line", T.tube(l.even(.002, 4), .0011, 8), gold)
    c2 = Collar(s, k, h=.040, back=.052, lean=-.10, gap=.0004, round_=.001, tight=.013, seat=.004); s.neckplate = c2; L = c2.len; W = .036
    def fc(a, b_, lift): u = np.clip(a / L, 0, 1); q_, n_ = c2.at(u, 1 - b_ / W, np.broadcast_to(lift, a.shape)); return q_, n_
    plate(s, "neck plate", fc, L, W, art(L, W, bo or "laurel", .011, motif=None, sides=False), stuff=steel, rim=.0026)
    p1, n1 = c2.at(np.linspace(0, 1, 300), np.zeros(300), -.004); s.add("collar suit", collar_part(s, k, .30), ("rubber", dict(color="#0a0a0c")))
    for side in shoulders: pauldron(s, side, g, mo, bo, crest)


def collar_part(s, k, low=0.):
    """The black under-suit that comes out of the armor and closes round the neck, ribbed. low: where it begins; behind a neck plate not on the seam, or its foot stands out under the plate like an open slit."""
    c = Collar(s, k, h=.050, back=.062, lean=.16, gap=.0004, round_=.001, tight=.004); u = np.linspace(0, 1, 300); v = np.linspace(low, 1, 90); U, V = np.meshgrid(u, v, indexing="ij"); p, n = c.at(U, V, 0.); p = p + n * (.0011 * np.abs(np.sin(V * 26)) ** .6 + .0010 - .004 * (V > .985))[..., None]; s.top = max(s.top, p[..., 2].max()); return p.reshape(-1, 3), T.grid(300, 90), np.stack([U * c.len, V * .05], -1).reshape(-1, 2)


def pauldron(s, side, g, mo, bo, crest=.022, rows=4, size=1., metal=False):
    p = s.pal; sh = Shoulder(s, side, g, .024, size); steel = ("metal", dict(color=p.trim, chased=True, rough=.24)) if metal else STEEL(p); R = sh.far; span = 78.
    def strip(psi0, psi1, lift, flare, th=span, up=0.):
        W = np.radians(2 * th) * R * .92; H = np.radians(psi1 - psi0) * R
        def f(a, b_, l):
            t = (a / W - .5) * 2; v = b_ / H; bow = 1 - .16 * np.abs(t) ** 2.2; psi = psi0 + (psi1 - psi0) * v; mid = (psi0 + psi1) / 2; psi = mid + (psi - mid) * bow + 4 * np.abs(t) ** 2; rise = lift + flare * v ** 3 + up * (1 - v) ** 4 * (1 - .75 * np.abs(t) ** 2); return sh.at(psi, t * th, rise + l)
        return f, W, H
    for i in range(rows - 1, 0, -1):
        a = 38 + 24 * i; f, W, H = strip(a, a + 34, .001 + .0036 * (rows - i) * .5, .005, 70); plate(s, f"lame {side}{i}", f, W, H, art(W, H, None, motif=None, line=.0012) if i % 2 == 0 or not bo else art(W, H, bo, H * .30, motif=None), rim=.0021, stuff=steel)
    f, W, H = strip(-46, 66, .010, .006, span, crest); im = art(W, H, bo, .0125, motif=mo); plate(s, f"pauldron {side}", f, W, H, im, rim=.0030, stuff=steel, depth=.0020)
    # The ridge: a bar of gold from the neck to the arm, and a boss with the emblem where the light falls.
    v = np.linspace(.03, .97, 120); q, n = f(np.full(120, W * .5), v * H, np.full(120, .0008)); s.add(f"ridge {side}", T.rope(T.Line(q, n), .0036, 2, .012), ("metal", dict(color=p.trim, rough=.22)))
    q, n = f(np.array([W * .745]), np.array([H * .50]), np.array([.0035])); bd = T.badge(p.mark, .044, .0040, 220, "round"); pt = T.place(bd, q[0], n[0]); s.add(f"boss {side}", (*pt, bd[3]), ("metal", dict(color=p.trim, chased=True, rough=.22)))
    t = np.linspace(.06, .94, 13); q, n = f(t * W, np.full(13, H * .985 - .0085), np.full(13, .0004)); 


# ------------------------------------------------------------ cape and fur

def over(s, thick=.012, close=.045, blur=.014, extra=()):
    """The form with coat or armor on it, for what hangs over them."""
    g = s.f.below(max(s.b.nape[2], s.b.pit[2]) + .045).plus([*pads(s.b), *extra]); return g.over(thick, close, blur)


def cape(s, side="l", stuff=None, lining=None, long=.46, form=None, folds=13, border=True, clasp=True, key="cape", cord=True):
    """A cape over one shoulder: gathered at the neck, a border of gold along its front edge, a clasp with the emblem and a cord across the breast that holds it."""
    p = s.pal; g = form or over(s, .016); m = 1 if side == "l" else -1; a, b = 28., 205.; nu, nv = 157, 85; phi = np.linspace(a, b, nu) * m; P = poncho(s, g, phi, long, nv, .004, .09, .02, start=.004); u = np.linspace(0, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None]; rg = np.random.default_rng(s.seed + 5); wob = np.interp(np.linspace(0, 1, nu), np.linspace(0, 1, 14), rg.normal(0, .5, 14))[:, None]
    # The front edge begins in a valley. On a crest it stands up in the air, turns over and shows its lining as a flat pale strip.
    skin = P.skin(); n = skin.n.reshape(P.P.shape); n = n * np.sign((n[..., 2:3].mean() + 1e-9)); wave = (.5 - .5 * np.cos(u * 2 * np.pi * folds + (wob - wob[0]) * 2.2)) * .036 * smooth(v, -.02, .30) + .004; P = Sheet(P.P + n * wave[..., None]); top = np.linalg.norm(np.diff(P.P[:, 0], axis=0), axis=1).sum(); bot = np.linalg.norm(np.diff(P.P[:, -1], axis=0), axis=1).sum(); R = fan(nu, nv, top * 1.55, bot * 1.5, long); hold = np.where(v < .02, 1., 0.) * np.ones((nu, 1)); hold = np.maximum(hold, .25 * (u < .02) * (v < .30))
    P = P.fall(key, g, "velvet", rest=R, hold=hold, steps=100, coarse=2, gap=.004, close=.03, blur=.01, bend=.003, friction=.15, press=1., selfgap=.005); st = stuff or ("wool", dict(color=p.accent, sheen=.5)); k = np.array([m * .35, -1, .25]); k /= np.linalg.norm(k)
    if clasp:
        # The brooch presses the folds down that it holds, or the edge of the cape lies like a finger across it.
        q = P.at(np.array([.012]), np.array([.045]))[0][0]; e = P.P - q; h = e @ k; r = np.linalg.norm(e - h[..., None] * k, axis=-1); top_ = .026 + .8 * np.clip(r - .037, 0, None); P = Sheet(P.P - k * (np.clip(h - top_, 0, None) * (r < .09))[..., None])
    s.capesheet = cloth2(s, "cape", P, st, lining or ("silk", dict(color=p.second)), .0026, 2, flip=_inward(P), facing=.040); f = s.capesheet; sg = -1 if _inward(P) else 1
    if border:
        L = f.size[1]; W = f.size[0]
        def edge(a_, b_, lift): q, k = f.at((b_ + .017) / W, a_ / L); return q + k * sg * (.0016 + np.asarray(lift))[..., None] if np.ndim(lift) else q + k * sg * (.0016 + lift), k * sg
        s.add("cape border", relief(edge, T.scroll(), .026, L, .0014, .0006), ("thread", dict(color=p.trim)))
        for x in (.0025, .0315): q, k = edge(np.linspace(0, L, 400), np.full(400, x - .017), 0.); s.add("cape line", T.tube(T.Line(q, k).even(.002, 1), .0013, 8), ("thread", dict(color=p.trim)))
    if clasp:
        q, k = f.at(np.array([.012]), np.array([.045])); q = q[0]; k = np.array([m * .35, -1, .25]); k = k / np.linalg.norm(k); e = f.P.reshape(-1, 3) - q; h = e @ k; near = np.linalg.norm(e - h[:, None] * k, axis=1) < .038; at = q + k * np.clip(h[near].max() + .005, .010, .034); b_ = T.badge(p.mark, .050, .0050, 240, "round"); s.add("clasp", (*T.place(b_, at, k), b_[3]), ("inlay", dict(ground=p.plate, line=p.trim, lo=.08, hi=.14))); s.add("clasp back", T.place(T.lathe([(1e-5, .0), (.030, .0), (.0335, .0015), (.034, -.002), (.032, -.006), (.02, -.007)], 48), at, k), ("metal", dict(color=p.trim, rough=.2)))
        if cord:
            c0 = at + np.array([-m * .012, -.002, -.004]); c1 = np.array([-m * (abs(s.b.shoulder_l[0]) - .015), s.b.pit[1] + .02, s.b.shoulder_l[2] + .03]); t = np.linspace(0, 1, 60)[:, None]
            for i, sag in enumerate((.022, .050)): w = c0 + (c1 - c0) * t; w[:, 2] -= sag * 4 * (t * (1 - t))[:, 0]; w = g.snap(np.c_[w[:, 0], w[:, 1] - .03, w[:, 2]], .006, .02, .008, 14); w = np.stack([T.nd.gaussian_filter1d(w[:, j], 2, mode="nearest") for j in range(3)], 1); fl = g.grad(g.field(.02, .008), w); s.add("cape cord", T.rope(T.Line(w, fl), .0034, 2, .011), ("thread", dict(color=p.trim, size=.0007)))
    return P


def _inward(P): p = P.P; n = P.skin().n.reshape(p.shape); c = p.reshape(-1, 3).mean(0) * [0, 1, 1]; return (n * (p - c)).sum() < 0


@outfit
def caped(s, under="uniform", side="l", cape_stuff=None, **k):
    """Uniform or armor with a cape over one shoulder."""
    if under == "uniform": k.setdefault("boards", "r" if side == "l" else "l")
    else: k.setdefault("shoulders", "r" if side == "l" else "l")
    OUTFITS[under](s, **k); cape(s, side, cape_stuff, form=over(s, .034 if under == "armor" else .016))


def fur_collar(s, form, long=.17, start=.012, hair=.040, n=130000, root="#2a1c12", tip="#b8935f", mid=None, white=.05, a=16., name="mantle", plump=.030, clump=.6, lie=.5, back=1.):
    """A mantle of fur round the neck and over the shoulders, open in front."""
    phi = np.linspace(a, 360 - a, 181); v = np.linspace(0, 1, 41)[None]; far = long * (1 - .18 * np.cos(np.radians(phi)) ** 2) if back == 1. else long; off = .006 + plump * np.sin(np.pi * np.clip(v * .92 + .04, 0, 1)) ** .8; P = poncho(s, form, phi, long, 41, np.broadcast_to(off, (181, 41)), .08, .02, start); sg = -1 if _inward(P) else 1; P = P if sg > 0 else P.flip(); cloth2(s, name, P, ("leather", dict(color=root, wear=.2)), None, .004, 2)
    p, m, t, uv = seed_on(s, P, n); edge = np.minimum(uv[0], 1 - uv[0]); L = hair * (.55 + .45 * smooth(uv[1], 0, .25)) * (.6 + .4 * smooth(edge, 0, .03)); pelt(s, name + " fur", p, m, t, L, root, tip, mid, white=white, clump=clump, lie=lie); return P


def on_neck(s, f, up=.0, off=.001):
    """A ring of points round the neck, this much above the seam of a collar, one every two degrees."""
    phi = np.linspace(0, 360, 181)[:-1]; d = heading(phi); b = s.b; z = b.pit[2] + (b.nape[2] - b.pit[2]) * (.5 - .5 * np.cos(np.radians(phi))) + up; c = np.stack([np.zeros(180), np.full(180, s.nc[1]), z], 1); r = np.full(180, .03); g = f.field(.012, .006)
    for _ in range(50): r += np.clip(off - f.at(g, c + d * r[:, None]), -.004, .008)
    return c + d * T.nd.gaussian_filter1d(r, 3, mode="wrap")[:, None]


def necklace(s, kind="collar", gem=None, metal=None, r0=.012, r1=.050, form=None, off=.0012):
    """Jewels on the bare neck or on the coat. kind: collar (plates of gold with stones), pearls (three strings), chain (links and a medal with the emblem), drops (a line of stones)."""
    p = s.pal; metal = metal or p.trim; gem = gem or p.accent; f = form or s.f; N = poncho(s, f, np.linspace(0, 360, 181)[:-1], .20, 61, off, .012, .006, ring=on_neck(s, f, .034, off) if form is None else None, start=.004); N.loop = True; sg = -1 if _inward(N) else 1; st = ("enamel", dict(color=gem)); gold = ("metal", dict(color=metal, rough=.18))
    def ring(d0, d1, k=2.2, lift=0.): u = np.linspace(0, 1, 721); v = (d0 + (d1 - d0) * (.5 + .5 * np.cos(u * 2 * np.pi)) ** k) / .20; q, n = N.at(u, v); n = n * sg; q = np.stack([T.nd.gaussian_filter1d(q[:-1, i], 5, mode="wrap") for i in range(3)], 1); return T.Line(q + n[:-1] * lift, n[:-1], True)
    stone = lambda r, h=.75: T.lathe([(1e-5, r * h), (r * .45, r * h * .9), (r * .8, r * h * .55), (r, 0), (r * .9, -r * .2)], 18); cup = lambda r: T.lathe([(r * .86, r * .10), (r * 1.02, r * .30), (r * 1.16, r * .22), (r * 1.20, -.05 * r), (r, -r * .3)], 20)
    def row(l, r, gap, what, start=0.): n = max(1, int(l.length / gap)); x = (np.arange(n) + start) * l.length / n; q, m, t = l.at(x); return [T.place(what, a, b, c) for a, b, c in zip(q, m, t)]
    if kind == "collar":
        for i in range(4):
            l = ring(r0 + .011 * i, r0 + (r1 - r0 + .018) * (i / 3) ** .9 + .004, 2.0); r = .0042 + .0009 * i; s.add(f"necklace {i}", T.join(row(l.even(.002, 1), r, r * 2.5, cup(r))), gold); s.add(f"stones {i}", T.join(row(l.even(.002, 1), r, r * 2.5, stone(r))), st if i % 2 else ("enamel", dict(color=p.second)))
            s.add(f"wire {i}", T.rope(ring(r0 + .011 * i + .0055, r0 + (r1 - r0 + .018) * ((i + .5) / 3) ** .9 + .004, 2.0), .0011, 2, .005), gold)
        l = ring(r0 + .033, r1 + .022, 2.0).even(.002, 1); k = 26; x = np.r_[np.linspace(0, .20, k // 2), 1 - np.linspace(.016, .20, k // 2)] * l.length; q, m, t = l.at(x); d = np.cross(m, t); d *= np.sign((d * (q - s.nc)).sum(1))[:, None]; drop = T.lathe([(1e-5, .005), (.0022, .0045), (.0036, .002), (.004, 0), (.003, -.001)], 14); drop = (drop[0] * [1, 1.8, 1], *drop[1:]); s.add("drops", T.join([T.place(drop, a + e * .0085, b, e) for a, b, e in zip(q, m, d)]), st)
    elif kind == "pearls":
        for i in range(3): l = ring(r0 + .008 * i, r0 + .010 + (r1 - r0) * (i + 1) / 3, 1.6, .003).even(.002, 1); s.add(f"pearls {i}", T.join(row(l, .0042, .0086, T.lathe([(1e-5, .0042)] + [(.0042 * math.sin(a), .0042 * math.cos(a)) for a in np.linspace(.35, 2.8, 8)], 16))), ("enamel", dict(color="#e9e2d4", rough=.18)))
    elif kind == "drops":
        l = ring(r0, r1, 1.5).even(.002, 1); s.add("chain", T.rope(l, .0010, 2, .0045), gold); r = .0058; s.add("settings", T.join(row(l, r, .0165, cup(r))), gold); s.add("stones", T.join(row(l, r, .0165, stone(r, .9))), st); q, m, t = l.at([0.]); d = np.cross(m, t)[0]; d *= -np.sign(d[2]); g = stone(.0105, .8); g = (g[0] * [1, 1.45, 1], *g[1:]); c = cup(.0105); c = (c[0] * [1, 1.42, 1], *c[1:]); at = q[0] + d * .024; s.add("great stone", T.place(g, at, m[0], -d), st); s.add("great setting", T.place(c, at, m[0], -d), gold)
    elif kind == "chain":
        l = ring(r0 + .03, r1 + .075, 1.05, .0035).even(.002, 2); n = int(l.length / .0125); q, m, t = l.at((np.arange(n) + .5) * l.length / n); a = np.linspace(0, 2 * np.pi, 40, endpoint=False); o = np.stack([np.cos(a) * .0044, np.sin(a) * .0085, np.zeros(40)], 1); w = np.zeros((40, 3)); w[:, 2] = 1; lk = T.tube(T.Line(o, w, True), .0014, 7); s.add("chain", T.join([T.place(lk, x, y if i % 2 else y * .35 + np.cross(y, z) * .95, z) for i, (x, y, z) in enumerate(zip(q, m, t))]), gold)
        q, m = N.at(np.array([0.]), np.array([(r1 + .075 + .034) / .20])); m = m * sg; at = q[0] + m[0] * .006; b = T.badge(p.mark, .046, .0045, 240, "round"); s.add("medal", (*T.place(b, at, m[0]), b[3]), ("inlay", dict(ground=gem, line=metal, groundmetal=.15, rough=.12, lo=.08, hi=.14))); s.add("medal rim", T.place(T.lathe([(.029, .0008), (.0305, .0030), (.0325, .0026), (.033, -.001), (.031, -.004), (.02, -.005)], 48), at, m[0]), gold)
    return N


@outfit
def mantle(s, under="uniform", fur=("#22160e", "#b07a45", "#5e3a20"), white=.06, hair=.042, straps=True, **k):
    """A mantle of fur over leather, for people who like the cold: held by a chain between two bosses."""
    if under == "leather": leather_coat(s)
    else: OUTFITS[under](s, **({"boards": False} if under == "uniform" else {}), **k)
    g = over(s, .013 if under != "armor" else .030); P = fur_collar(s, g, .185, hair=hair, root=fur[0], tip=fur[1], mid=fur[2], white=white); s.mantlesheet = P; c = []
    for m in (1, -1):
        a = np.array([[m * .060, s.b.pit[1] - .08, s.b.pit[2] - .050]]); f = g.field(.03, .01); q = g.snap(a, .053, .03, .01)[0]; n = g.grad(f, q[None])[0]; b = T.badge(s.pal.mark, .038, .0042, 200, "round"); s.add("boss", (*T.place(b, q, n), b[3]), ("metal", dict(color=s.pal.trim, chased=True, rough=.24))); s.add("boss rim", T.place(T.lathe([(.0235, .001), (.0255, .0032), (.0275, .0026), (.028, -.002), (.024, -.007)], 40), q, n), ("metal", dict(color=s.pal.trim, rough=.22))); c.append((q, n))
    (a, n0), (b, n1) = c; t = np.linspace(0, 1, 90)[:, None]
    for sag in (.020, .046):
        w = a + (b - a) * t; w[:, 2] -= sag * 4 * (t * (1 - t))[:, 0]; w = g.snap(w, .008, .03, .01, only=True); l = T.Line(w, np.tile([[0, -1., .1]], (90, 1))).even(.002, 2); n = int(l.length / .0125); q, m, t_ = l.at((np.arange(n) + .5) * l.length / n); e = np.linspace(0, 2 * np.pi, 40, endpoint=False); o = np.stack([np.cos(e) * .0046, np.sin(e) * .0088, np.zeros(40)], 1); u = np.zeros((40, 3)); u[:, 2] = 1; lk = T.tube(T.Line(o, u, True), .0016, 7); s.add("mantle chain", T.join([T.place(lk, x, y if i % 2 else y * .35 + np.cross(y, z) * .95, z) for i, (x, y, z) in enumerate(zip(q, m, t_))]), ("metal", dict(color=s.pal.trim, rough=.25)))


def leather_coat(s, color=None, quilt=True):
    """A coat of thick leather with a standing collar, laced in front."""
    p = s.pal; b = s.b; k = coat(s, "leather", "leather", thick=.009, folds=.30, chest=.12); x, y, z = k.v["x"], k.v["y"], k.v["z"]; front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; k.v["s2"] = np.where(front, np.abs(x) - (.088 + .9 * np.clip(b.pit[2] - .06 - z, 0, .2) ** 2), .05); hide = ("leather", dict(color=color or p.hide, seams=("s1", "s2"), wear=.6)); s.add("coat", k.clip("neck"), hide); s.cover.append(under(s)); th = ("linen", dict(color=p.second)); body = k.clip("neck")
    for v in ("s1", "s2"):
        for lv in (-.004, .004):
            for l in body.lines(v, lv, .05): s.add("stitches", T.stitches(l.even(.002, 2), .0044, .0018, .00055), th)
    c = collar(s, k, hide, None, .0046, h=.050, back=.056, round_=.012, gap=.012); s.collar = c
    for l in [c.line(lambda u: c.top(u) - .006 / c.height(u), lift=c.thick / 2)]: s.add("stitches", T.stitches(l, .0044, .0018, .00055), th)
    xs = .017; lace = []
    for i in range(9):
        zz = b.pit[2] - .022 - .021 * i; A = body.shot(np.array([-xs, xs]), np.array([zz, zz - .0]), -1, .0012); [lace.append(T.place(T.lathe([(.0026, .0002), (.0036, .0016), (.0050, .0012), (.0052, -.0008)], 18), q, n)) for q, n in zip(*A)]; u = np.linspace(0, 1, 26)
        for m in (1, -1): q, n = body.shot(m * (-xs + 2 * xs * u), zz - .021 * u, -1, .0022 + .0014 * np.sin(u * np.pi) + (.0016 if m > 0 else 0)); s.add("lace", T.tube(T.Line(q, n), .0019, 8, .7), ("leather", dict(color="#6b4a2c", wear=.3)))
    s.add("eyelets", T.join(lace), ("metal", dict(color=p.trim, rough=.3))); body.v["mid"] = np.where(body.v["y"] < b.neck[1], np.abs(body.v["x"]) - .0045, .05)
    for l in body.lines("mid", 0., .05): s.add("slit", T.tube(l.even(.002, 2), .0022, 8), hide)
    return k


@outfit
def gown(s, jewel="collar", plate_=True, drape=True, color=None):
    """Evening dress: silk gathered in a brooch on one shoulder, the other one bare, jewels, and the single golden shoulder that is the fashion at the galas of Luna."""
    p = s.pal; b = s.b; k = coat(s, "gown", "silk", pad=False, thick=.0025, sleeve=.004, close=.035, blur=.010, folds=.3, chest=.3, detail=2, raised=20.); x, y, z = k.v["x"], k.v["y"], k.v["z"]; m = 1.; front = y < b.neck[1]; sh = abs(b.shoulder_l[0]); top = b.shoulder_l[2] + .065
    # The upper edge: from the brooch on the left shoulder down to the right armpit, in front and behind.
    a0 = np.array([sh * .58, top]); a1 = np.array([-sh * .93, b.pit[2] - .118]); d = a1 - a0; L = np.hypot(*d); t = ((x - a0[0]) * d[0] + (z - a0[1]) * d[1]) / L; e = ((x - a0[0]) * d[1] - (z - a0[1]) * d[0]) / L * -1; e = -e if ((0 - a0[0]) * d[1] - (b.pit[2] - .3 - a0[1]) * d[0]) * -1 < 0 else e; sag = .022 * np.sin(np.clip(t / L, 0, 1) * np.pi)
    k.v["cut"] = e - sag * 0 - (.0) - np.where(front, 0, -.01) + sag * .9; arm = -k.v["arm"] - .006; k.v["hole"] = np.where(x > 0, np.minimum(arm + .030 * smooth(z, b.pit[2] - .08, top), .2), arm); c = k.clip("cut").clip("hole"); c = c.clip(np.where(c.v["neck"] > .006, 1., -1.) * .01 + 0) if False else c
    # Folds that run together in the brooch.
    q = np.stack([c.v["x"] - a0[0], (c.v["z"] - a0[1])], 1); an = np.arctan2(q[:, 0], -q[:, 1]); r = np.hypot(*q.T); g = s.rng; nz = lambda f, sd: np.interp(an, np.linspace(-3, 3, 200), T.nd.gaussian_filter1d(np.random.default_rng(sd + s.seed).normal(0, 1, 200), f) * f ** .5); ph = an * 34 + 2.4 * nz(5, 1) + 5 * r * nz(6, 2); w = (.5 + .5 * np.sin(ph)) ** 1.6 * (.6 + .4 * np.sin(an * 9 + 1)) ; c = T.Skin(c.p + c.n * (w * np.clip(.0022 + r * .032, 0, .0085) * smooth(c.v["cut"], .000, .012))[:, None], c.q, **c.v); silk = ("silk", dict(color=color or p.cloth, second=p.accent, crumple=.06)); s.add("gown", c, silk)
    for v in ("cut", "hole"):
        for l in c.rims(.03, v): s.add("gown hem", T.rope(l.even(.002, 3), .0024, 2, .010) if v == "cut" else T.tube(l.even(.002, 3), .0016, 8), ("thread", dict(color=p.trim)))
    # The dress lies so close that skin could shine through: what is well inside its edges goes away.
    near, deep = T.cKDTree(c.p), np.minimum(c.v["cut"], c.v["hole"]); s.cover.append(lambda q: (lambda d, i: (d < .016) & (deep[i] > .038))(*near.query(q)) | (q[:, 2] < b.pit[2] - .30))
    d, i = near.query(b.v[:D.SKIN]); b.v[:D.SKIN] -= D.normals(b.v[:D.SKIN], D.quads()) * (.0035 * smooth(deep[i], 0, .012) * (d < .02))[:, None]     # and near them it sinks a little
    f, n = c.lay(np.array([[a0[0] + .006, b.shoulder_l[1] - .035, top - .020]])); bd = T.badge(p.mark, .040, .0045, 220, "round"); n0 = n[0] * [.4, 1, .6]; n0 = n0 / np.linalg.norm(n0); at = f[0] + n0 * .012; s.add("brooch", (*T.place(bd, at, n0), bd[3]), ("metal", dict(color=p.trim, chased=True, rough=.2))); s.add("brooch rim", T.place(T.lathe([(.0250, .0008), (.0268, .0032), (.0290, .0026), (.0296, -.002), (.026, -.008)], 44), at, n0), ("metal", dict(color=p.trim, rough=.18)))
    if jewel: necklace(s, jewel)
    if plate_: st = STYLE.get(p.mark, STYLE["society"]); pauldron(s, "r", s.f, MOTIFS[st[0]], "scroll", .004, 3, .86, metal=True)
    s.top = b.pit[2]


def shot(c, to=(201, 120, 70), t=.38): return "#" + "".join(f"{int(int(c[i:i + 2], 16) * (1 - t) + x * t):02x}" for i, x in zip((1, 3, 5), to))     # the other thread of a silk that shimmers in two colors


@outfit
def toga(s, sash=True, suit=None, chain=True):
    """The robe of a politician: a dark suit with a standing collar, and over it a wide cloth laid in folds from the shoulder across the breast."""
    p = s.pal; b = s.b; k = coat(s); cloth = ("wool", dict(color=suit or p.cloth, seams=("s1", "mid"))); x, y = k.v["x"], k.v["y"]; k.v["s1"] = k.v["arm"]; k.v["mid"] = np.where(y < b.neck[1], x, .05); body = k.clip("neck"); s.add("coat", body, cloth); s.cover.append(under(s)); pipe = ("thread", dict(color=p.trim))
    c = collar(s, k, cloth, ("silk", dict(color=p.lining)), piping=pipe, h=.052, back=.058); s.collar = c; trim_collar(s, c, .020, .055); l = longest(body.lines("mid", .0)); l = l if l.p[0, 2] > l.p[-1, 2] else l.back(); buttons(s, spots(l, .018, .030), .0052)
    g = over(s, .010); drape_across(s, g, ("silk", dict(color=p.second if suit else p.accent, second=shot(p.second if suit else p.accent), crumple=.08, rough=.42)), border=True)
    if chain: necklace(s, "chain", form=g, off=.002)


def drape_across(s, g, stuff, border=True, pleats=9, key="drape", m=1, width=.30, amp=.017):
    """A wide cloth in folds, from the back over the left shoulder and across the breast to the other hip."""
    b = s.b; sh = abs(b.shoulder_l[0]); z = b.pit[2]; nu, nv = 121, 129; f = g.field(.07, .015); y0 = b.neck[1]
    # Two lines on the body, the upper and the lower edge. The cloth lies between them, narrow on the shoulder and wide on the breast.
    A = np.array([[m * .115, y0 + .20, z - .16], [m * .112, y0 + .11, z + .02], [m * .108, y0 + .02, z + .085], [m * .098, y0 - .07, z + .02], [m * .045, y0 - .14, z - .065], [-m * .06, y0 - .18, z - .155], [-m * .17, y0 - .13, z - .25]]); B = np.array([[m * (sh + .030), y0 + .16, z - .20], [m * (sh + .028), y0 + .09, z - .01], [m * (sh + .026), y0 + .01, z + .055], [m * (sh + .018), y0 - .10, z - .04], [m * .165, y0 - .16, z - .18], [m * .10, y0 - .20, z - .30], [-m * .02, y0 - .20, z - .42]])
    la, lb = T.line(A, .002), T.line(B, .002); t = np.linspace(0, 1, nv); a, _, _ = la.at(t * la.length); c, _, _ = lb.at(t * lb.length); u = np.linspace(0, 1, nu)[:, None, None]; P = a[None] * (1 - u) + c[None] * u; P = g.snap(P.reshape(-1, 3), .010, .07, .015, 20).reshape(P.shape); P = D.even(P.reshape(-1, 3), T.grid(nu, nv), 10).reshape(P.shape)
    n = Sheet(P).skin().n.reshape(P.shape); n = n * np.sign((n * (P - [0, y0, z - .1])).sum()); rg = np.random.default_rng(s.seed + 11); w1 = T.nd.gaussian_filter1d(rg.normal(0, 1, (9, nv)), 16, axis=1); w1 = w1 / w1.std(); d = np.stack([np.interp(np.linspace(0, 1, nu), np.linspace(0, 1, 9), w1[:, j]) for j in range(nv)], 1); uu = u[..., 0]; cum = np.r_[0, np.cumsum(rg.uniform(.45, 1.6, pleats))]; cum *= pleats / cum[-1]; tt = t[None] * np.ones((nu, 1)); ph = np.interp((uu + .020 * d * np.sin(np.pi * uu)).clip(0, 1), np.linspace(0, 1, pleats + 1), cum); own = np.array([np.interp(t, np.linspace(0, 1, 7), rg.uniform(.15, 1.35, 7)) for _ in range(pleats + 2)]); own = T.nd.gaussian_filter(own, (0, 6)); a_ = T.nd.map_coordinates(own, [ph, np.broadcast_to(np.arange(nv), ph.shape)], order=1, mode='nearest'); ph = ph * 2 * np.pi; x_ = .5 - .5 * np.cos(ph); wave = (.45 * x_ ** 1.5 + .55 * np.abs(np.sin(ph / 2))) * a_ + .16 * np.sin(ph * 2.3 + d * 3 + tt * 5) * (1 - x_); ease = np.minimum(1, np.minimum(uu, 1 - uu) * 10); P = P + n * (amp * wave * (.55 + .45 * uu))[..., None] + 0
    # The folds lean over each other, like tiles.
    du = np.gradient(P, axis=0); du /= np.maximum(1e-9, np.linalg.norm(du, axis=2, keepdims=True)); P = P + du * (np.sin(ph) * amp * .45)[..., None] * ease[..., None]
    r = np.linalg.norm(np.diff(P, axis=0), axis=2); W = r.sum(0).max(); L = la.length; rest = np.stack(np.meshgrid(np.linspace(0, W * 1.04, nu), np.linspace(0, (la.length + lb.length) / 2 * 1.02, nv), indexing="ij"), -1); hold = np.where((t < .02) | (t > .98), 1., .02)[None] * np.ones((nu, 1)); hold = np.maximum(hold, .30 * np.exp(-((t - .33) / .05) ** 2)[None])
    P = Sheet(P).fall(key, g, "wool", rest=None, hold=hold, steps=40, gap=.0085, close=.03, blur=.008, bend=.02, friction=.5, press=.8, selfgap=.004, grow=1.01); flip = _inward2(P, [0, y0, z - .1]); f = cloth2(s, key, P, stuff, None, .0022, 2, flip=flip); sg = -1 if flip else 1; p = s.pal
    if border:
        for at, w in ((1, .020), (0, .012)):
            e = f.line(at, (0, 1), 0., 700); e = T.Line(e.p, e.n * sg); q, n = f.at(np.full(700, .985 if at else .015), np.linspace(0, 1, 700)); into = q - e.p; into /= np.maximum(1e-9, np.linalg.norm(into, axis=1, keepdims=True)); G = Sheet(np.stack([f.at(np.full(700, (1 - x) if at else x), np.linspace(0, 1, 700))[0] for x in np.linspace(0, w / f.size[0], 8)], 1)); fl = _inward2(G, [0, y0, z - .1]); sg2 = -1 if fl else 1; LL = G.size[0]
            def on(a_, b_, lift): q, n = G.at(a_ / LL, b_ / w + .5); return q + n * sg2 * .0014, n * sg2
            s.add(key + " border", relief(on, T.laurel() if at else T.meander(), w * .9, LL, .0012, .0007), ("thread", dict(color=p.trim)))
    return P


def _inward2(P, c): return (P.skin().n.reshape(P.P.shape) * (P.P - np.asarray(c))).sum() < 0


@outfit
def rimcoat(s, scarf=True, scarfcolor=None):
    """The coat of the Rim: thick plain wool, crossed over the breast, a high soft collar, a second layer on the shoulders against the wind, no gold anywhere, one small sign."""
    p = s.pal; b = s.b; k = whole = coat(s, "rim", "heavy", thick=.011, folds=.5, chest=.10); x, y, z = k.v["x"], k.v["y"], k.v["z"]; front = y < b.neck[1]; pit = b.pit; k.v["s1"] = k.v["arm"]; k.v["s2"] = .05 + 0 * x; wool_ = ("linen", dict(color=p.cloth, thread=.0017, rough=.9, sheen=.35, seams=("s1",), dust=.25, dustcolor="#a9a59a")); th = ("linen", dict(color=p.second)); s.add("coat", k.clip("neck"), wool_); s.cover.append(under(s)); far = np.minimum(-k.v["arm"] - .002, b.neck[1] - .025 - y); k.v["far"] = far
    edge = .052 - 1.05 * np.clip(pit[2] + .01 - z, 0, .2) + .9 * np.clip(pit[2] - .10 - z, 0, .2); k.v["flap"] = np.where(front, x - edge, -.05) * .72; f1 = layer(s, "wrap", k.clip("neck"), "flap", wool_, .0045, soft=("far",), stitch=th, inset=.007)
    # The yoke: a short cape sewn into the collar.
    k2 = T.Skin(whole.p, whole.q, **whole.v); yk = np.where(front, .100 + .020 * np.cos(np.clip(np.abs(x) / .16, 0, 1) * np.pi), .13); k2.v["yoke"] = yk - k2.v["neck"]; k2.v["open"] = np.where(front, np.where(x > 0, x - .035 - .55 * np.clip(pit[2] - z, 0, .2), -x - .030 + .10 * np.clip(pit[2] - z, 0, .2)), .05); layer(s, "yoke", k2.clip("neck"), "yoke", wool_, .0085, more=("open",), stitch=th, inset=.007)
    c = collar(s, whole, wool_, ("wool", dict(color=p.lining)), .0060, h=.050, back=.068, round_=.022, gap=.060, lean=.0, flare=.10, tight=.012); s.collar = c
    for d in (.007, .012): s.add("collar stitches", T.stitches(c.line(lambda u: c.top(u) - d / c.height(u), lift=c.thick / 2)), th)
    l = f1.lines("flap", .020); l = longest(l); l = l if l.p[0, 2] > l.p[-1, 2] else l.back(); horn = ("bone", dict(color="#4a4038")); s.add("horn buttons", T.join([T.place(T.button(.0105, "flat"), a, n) for a, n in spots(l, .052, .075)]), horn)
    q, n = f1.shot(.095, pit[2] - .075, -1, .001); sign(s, q, n, .024, metal="steel")
    if scarf: scarf_(s, scarfcolor or p.lining, wraps=2, tail=14)


def scarf_(s, color, form=None, key="scarf", rows=3, fat=.030, rise=.052, stuff=None, wraps=2, tail=None):
    """A cloth wound loosely round the neck. Every turn is a soft roll with a tilt of its own, its folds run round it like the thread of a screw, so that two turns cross in front of the throat. tail: the direction (degrees) in which one end hangs down."""
    f = form or over(s, .013); n = 145; phi = np.linspace(180, 540, n)[:-1]; a = np.radians(phi)[:, None]; d = heading(phi); rg = np.random.default_rng(s.seed + 3); st = stuff or ("linen", dict(color=color, thread=.0022, slub=1.5, sheen=.35)); R = np.hypot(d[:, 0] * (s.nr[0] - .004), d[:, 1] * (s.nr[1] - .002))[:, None]; h = s.b.pit[2] + (s.b.nape[2] - s.b.pit[2]) * (.5 - .5 * np.cos(a)); out = []; soft = lambda m=3, k=.5: sum(rg.normal(0, k) / i * np.cos(a * i + rg.uniform(0, 6)) for i in range(1, m + 1)); fr = .5 + .5 * np.cos(a)
    for w in range(wraps):
        low = w / max(1, wraps - 1) if wraps > 1 else .5; v = np.linspace(0, 1, 45)[None]; t = np.radians(-118 + 236 * v); tilt = (1 if w % 2 else -1) * (.20 + .12 * rg.random()); wide = rise * (.86 if wraps > 1 else 1.) * (1 + .20 * soft()) * (.70 + .30 * fr); thick = fat * (.55 + .5 * fr) * (1 + .2 * soft())
        turn = [1, -2, 1][w % 3]; p1 = rows * 2 * np.pi * v + turn * a + 2.4 * soft(3) + w * 2; crease = 1 - np.abs(np.sin(p1 / 2)) ** .55; crease2 = (1 - np.abs(np.sin(p1 * .81 + 1 + soft(3, .8))) ** .7) * (.5 + .5 * np.sin(2 * a + v * 5 + w)); side = np.sin(v * np.pi) ** .5
        depth = thick * (.36 * crease * (.65 + .5 * soft(3)) + .24 * crease2) * side; r = R + .010 + low * fat * .75 * fr + thick * .5 + (thick - depth) * np.cos(t) * .8; z = h + .008 + rise * (.50 - low * .42) + tilt * wide * np.sin(a) * fr ** .5 - np.sin(t) * (wide * .5 - depth * .5) - low * .010 * fr
        P = s.nc * [1, 1, 0] + d[:, None] * r[..., None]; P[..., 2] = z; P = Sheet(P, True).fall(key + str(w), f, "soft", hold=.12, steps=22, gap=.004 + .006 * low, grow=(1.02, 1.02, 1.02), bend=.25, press=1.); out.append(cloth2(s, key + " " + str(w), P, st, None, .0022, 2, flip=_inward(P)))
    if tail is not None:
        nu, nv = 41, 75; u = np.linspace(-1, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None]; q = np.radians(tail); x0 = s.nc[0] + np.sin(q) * (s.nr[0] + .022); y0 = s.nc[1] - np.cos(q) * (s.nr[1] + .02); w = .026 + .020 * v ** .7; pl = np.sin(u * 6.5 + 1.2 * np.sin(v * 2.2)) * .008 * (1 - .3 * v); P = np.stack([x0 + u * w + .018 * np.sign(tail) * v, y0 + 0 * u * v, s.b.pit[2] + .030 - .235 * v + .012 * u * v], -1); P[..., 1] -= .02; q_ = P.reshape(-1, 3); q_ = f.snap(q_, .008 + (pl.ravel() + .007), .05, .01, 12); P = Sheet(q_.reshape(P.shape)).fall(key + "end", f, "soft", hold=np.where(v < .06, 1., .02) + 0 * u, steps=24, gap=.004, grow=(1.02, 1.02, .995), bend=1.5, press=.15); e = cloth2(s, key + " end", P, st, None, .0022, 2, flip=(P.skin().n[:, 1].mean() > 0)); g = np.random.default_rng(5); k = np.linspace(0, 1, 5)[:, None]
        s.add(key + " fringe", T.join([T.tube(T.line(c + np.array([[0, -.0006, -.019]]) * k + np.array([[g.normal(0, .0016), g.normal(0, .0008), 0]]) * k ** 2), .00055, 5) for c in e.line((.02, .98), 1.).even(.0021).p]), st)
    return out[0]
