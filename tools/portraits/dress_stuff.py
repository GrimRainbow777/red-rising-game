"""What clothes are made of: cloth, leather, metal, enamel, fur, light. Every function returns a material of Blender built from nodes, once per set of arguments.

Lengths are meters. A mesh gives: uv "uv" in meters (x across, y along the grain), and may give per point: "s1".."s4" (signed distance to a seam, the material presses a groove
there), "h" (height of a chased relief, 0 in the ground, 1 on the ridges: the ground gets dark, the ridges are rubbed bright), "wear" and "dirt" (0..1).
"""
import bpy, numpy as np

_made = {}


def rgb(c, k=1.):
    """'#rrggbb' or three linear numbers -> linear color."""
    if isinstance(c, str): c = METALS.get(c, c); c = np.array([int(c.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]); c = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
    return tuple(float(x) * k for x in c[:3]) + (1.,)


def blend(a, b, t): a, b = rgb(a), rgb(b); return tuple(x + (y - x) * t for x, y in zip(a, b))


class G:
    """A material under construction. Sockets and numbers can be mixed freely in all calls."""
    def __init__(s, name):
        s.mat = bpy.data.materials.new(name); s.mat.use_nodes = True; s.t = s.mat.node_tree; s.b = s.t.nodes["Principled BSDF"]; s.co = None

    def n(s, kind, *a, **k):
        x = s.t.nodes.new("ShaderNode" + kind); ins = {i: v for i, v in enumerate(a)}
        for q, v in list(k.items()):
            if hasattr(x, q) and q not in ("vector",): setattr(x, q, v); k.pop(q)
        for q, v in {**ins, **k}.items():
            if v is not None: s.put(x.inputs[q.replace("_", " ") if isinstance(q, str) else q], v)
        return x

    def put(s, i, v):
        if hasattr(v, "node"): s.t.links.new(v, i)
        elif hasattr(i.default_value, "__len__") and not hasattr(v, "__len__"): i.default_value = [v] * len(i.default_value)
        elif hasattr(i.default_value, "__len__"): i.default_value = tuple(v)[:len(i.default_value)]
        else: i.default_value = v

    def set(s, **k):
        for q, v in k.items(): s.put(s.b.inputs[q.replace("_", " ")], v)
        return s

    def m(s, op, a, b=None, c=None, clamp=False): return s.n("Math", a, b, c, operation=op, use_clamp=clamp).outputs[0]
    def add(s, a, b): return s.m("ADD", a, b)
    def mul(s, a, b): return s.m("MULTIPLY", a, b)
    def step(s, x, lo, hi, a=0., b=1., soft=True): r = s.n("MapRange", x, lo, hi, a, b, interpolation_type="SMOOTHSTEP" if soft else "LINEAR"); return r.outputs[0]
    def mix(s, t, a, b, mode="MIX"):
        x = s.n("Mix", data_type="RGBA", blend_type=mode); s.put(x.inputs[0], t); s.put(x.inputs[6], a); s.put(x.inputs[7], b); return x.outputs[2]
    def lerp(s, t, a, b): return s.add(s.mul(s.m("SUBTRACT", 1., t), a), s.mul(t, b))
    def uv(s): return s.n("UVMap", uv_map="uv").outputs[0]
    def obj(s): return s.n("TexCoord").outputs["Object"]
    def attr(s, name): return s.n("Attribute", attribute_name=name).outputs["Fac"]
    def tint(s, name): return s.n("Attribute", attribute_name=name).outputs["Color"]
    def scale(s, v, x, y=None, z=None, turn=0.): return s.n("Mapping", v, None, (0, 0, turn), (x, x if y is None else y, x if z is None else z)).outputs[0]
    def noise(s, v, size, detail=3., rough=.55, bend=0.): return s.n("TexNoise", Vector=v, Scale=1 / size, Detail=detail, Roughness=rough, Distortion=bend).outputs[0]
    def cells(s, v, size, feature="F1", out="Distance", rnd=1.): return s.n("TexVoronoi", Vector=v, Scale=1 / size, Randomness=rnd, feature=feature).outputs[out]
    def lines(s, v, size, along="X", shape="SIN", bend=0.): return s.n("TexWave", Vector=v, Scale=.314159 / size, Distortion=bend, bands_direction=along, wave_profile=shape).outputs[1]
    def room(s, col, power=1., normal=None):
        """Metal is only as rich as what it mirrors, and a studio is black. So the metal carries its own room: a tall warm window on the left, a thin cool one on the right, a floor in the light of candles. No lamps, so nothing else gets brighter."""
        geo = s.n("NewGeometry"); inc = s.n("VectorMath", geo.outputs["Incoming"], operation="SCALE"); inc.inputs["Scale"].default_value = -1.; ref = s.n("VectorMath", inc.outputs[0], normal or geo.outputs["Normal"], operation="REFLECT").outputs[0]
        dot = lambda d: s.n("VectorMath", ref, tuple(np.array(d) / np.linalg.norm(d)), operation="DOT_PRODUCT").outputs["Value"]; z = s.n("SeparateXYZ", ref).outputs[2]
        a = s.mul(s.step(dot((-.80, -.60, .25)), .62, .93), .62); b = s.mul(s.step(dot((.80, -.62, .05)), .93, .985), .34); c = s.mul(s.step(z, -.25, -.85), .16); light = s.mix(1., s.mix(1., s.mix(a, (.018, .020, .026, 1), (1, .93, .82, 1)), s.mix(b, (0, 0, 0, 1), (.72, .85, 1, 1)), "ADD"), s.mix(c, (0, 0, 0, 1), (1, .80, .60, 1)), "ADD")
        s.set(Emission_Color=s.mix(1., col, light, "MULTIPLY"), Emission_Strength=power); s.mat.cycles.emission_sampling = "NONE"; return s

    def ramp(s, x, *stops):
        r = s.n("ValToRGB", x); e = r.color_ramp.elements
        while len(e) < len(stops): e.new(.5)
        for q, (p, c) in zip(e, stops): q.position = p; q.color = c if len(c) == 4 else (*c, 1)
        return r.outputs[0]
    def bump(s, h, depth, before=None, strength=1.): return s.n("Bump", Height=h, Distance=depth, Strength=strength, Normal=before).outputs[0]
    def image(s, img, v, smooth="Cubic"): x = s.n("TexImage", v, interpolation=smooth); x.image = img; return x
    def cavity(s, d=.01): return s.n("AmbientOcclusion", None, d, samples=6, only_local=True).outputs[1]

    def seams(s, names, width=.0022, depth=.0012, before=None, pucker=.6):
        """Grooves along the seams, with the little puckers that the thread draws into the cloth."""
        nrm = before; v = s.obj()
        for a in names:
            d = s.m("ABSOLUTE", s.attr(a)); g = s.step(d, 0., width); fade = s.step(d, .001, .016, 1., 0.); p = s.mul(s.noise(v, .007, 1.), s.mul(fade, pucker)); nrm = s.bump(s.add(g, p), depth, nrm)
        return nrm


def _once(kind):
    def deco(f):
        def g(*a, **k):
            key = (kind, repr(a), repr(sorted(k.items())))
            m = _made.get(key)
            try: ok = m is not None and m.name is not None
            except ReferenceError: ok = False
            if not ok: _made[key] = m = f(*a, **k)
            return m
        g.__doc__ = f.__doc__; return g
    return deco


def _wear(g, color, dust, amount):
    """Dust and dirt settle in the folds and on what looks up."""
    if not amount: return color
    up = g.n("SeparateXYZ", g.n("NewGeometry").outputs["Normal"]).outputs[2]; n = g.noise(g.obj(), .03, 6., .65); return g.mix(g.mul(g.step(g.add(n, g.mul(up, .25)), .42, .78), amount), color, rgb(dust))


@_once("wool")
def wool(color, sheen=.35, twill=.0015, seams=(), dust=0., soft=.82, dustcolor="#8a7560", nap=.00035):
    """Dense uniform cloth: a fine diagonal twill, a matt body and a soft bright edge where the nap catches the light."""
    g = G("wool"); u, o = g.uv(), g.obj(); c = rgb(color); big = g.noise(o, .06, 4.); fine = g.noise(o, .0016, 2.)
    col = g.mix(g.step(big, .3, .7), tuple(x * .82 for x in c), tuple(min(1, x * 1.15 + .002) for x in c)); col = g.mix(g.mul(g.step(fine, .35, .7), .35), col, tuple(min(1, x * 1.5 + .006) for x in c)); col = _wear(g, col, dustcolor, dust)
    tw = g.lines(g.scale(u, 1, 1, 1, .85), twill); h = g.add(g.mul(tw, .4), g.mul(fine, .7)); nrm = g.seams(seams, before=g.bump(h, nap)) if seams else g.bump(h, nap)
    g.set(Base_Color=col, Roughness=soft, Sheen_Weight=sheen, Sheen_Roughness=.42, Sheen_Tint=blend(color, "#ffffff", .55), Specular_IOR_Level=.25, Normal=nrm); return g.mat


@_once("velvet")
def velvet(color, seams=(), crush=.5):
    """Dark where it faces you, bright where it turns away, with the crushed cloudy nap of real velvet."""
    g = G("velvet"); o = g.obj(); c = rgb(color); n = g.noise(o, .035, 5., .6, .6); f = g.noise(o, .0012, 1.); col = g.mix(g.mul(g.step(n, .35, .7), crush), tuple(x * .45 for x in c), c)
    nrm = g.bump(g.add(g.mul(n, 1.), g.mul(f, .25)), .0022); nrm = g.seams(seams, before=nrm) if seams else nrm; g.set(Base_Color=col, Roughness=.9, Sheen_Weight=1., Sheen_Roughness=.28, Sheen_Tint=blend(color, "#ffffff", .35), Specular_IOR_Level=.1, Normal=nrm); return g.mat


@_once("silk")
def silk(color, rough=.34, seams=(), second=None, crumple=.10):
    """Satin: long soft lights that run across the threads, broken by threads of uneven thickness, or it would be latex. second: the color of the other thread, seen at the edge of folds (shot silk)."""
    g = G("silk"); u, o = g.uv(), g.obj(); slub = g.add(g.noise(g.scale(u, 1, .035), .0016, 3., .7), g.mul(g.noise(g.scale(u, .05, 1), .0022, 2., .6), .6)); c = rgb(color); face = g.n("LayerWeight", .45).outputs[1]; far = rgb(second) if second else tuple(min(1, x * 1.25 + .01) for x in c); col = g.mix(g.step(face, .2, .9), c, far); col = g.mix(g.mul(g.noise(o, .05, 3.), .3), col, tuple(x * .7 for x in c)); col = g.mix(g.mul(g.step(slub, .62, 1.0), .22), col, tuple(x * .55 for x in c))
    nrm = g.bump(g.add(g.mul(g.noise(o, .026, 2., .45, .4), crumple), g.mul(slub, .05)), .004); nrm = g.seams(seams, before=nrm) if seams else nrm
    g.set(Base_Color=col, Metallic=.06, Roughness=g.add(rough + .13, g.mul(slub, .10)), Anisotropic=.45, Specular_IOR_Level=.45, Sheen_Weight=.4, Sheen_Tint=far, Sheen_Roughness=.3, Normal=nrm); return g.mat


@_once("linen")
def linen(color, thread=.0021, dust=0., dirt=0., seams=(), dustcolor="#9a8468", dirtcolor="#1d1712", rough=.92, slub=.8, sheen=.12, clean=None):
    """Plain weave: canvas, sackcloth, work cloth. Threads of uneven thickness over and under each other. clean: 1 without clouds in the color; fine linen is clean by itself, and its threads are smaller than a point of the picture, where a regular pattern would only make false stripes."""
    see = float(np.clip((thread - .0014) / .0006, 0, 1)); clean = (.8 if thread < .0015 else 0.) if clean is None else clean; lo_, hi_ = .72 + .24 * clean, 1.18 - .12 * clean; g = G("linen"); u, o = g.uv(), g.obj(); c = rgb(color); a, b = g.lines(u, thread, "X", bend=slub), g.lines(u, thread, "Y", bend=slub); chk = g.n("TexChecker", Vector=u, Scale=1 / thread).outputs[1]; th = g.lerp(chk, a, b); big = g.noise(o, .05, 5., .6)
    col = g.mix(g.step(big, .3, .7), tuple(x * lo_ for x in c), tuple(min(1, x * hi_ + .004) for x in c)); col = g.mix(g.mul(g.m("SUBTRACT", 1., th), .28 * see), col, tuple(x * .4 for x in c)); rub = g.noise(g.scale(u, 1, .25), .006, 4.); col = g.mix(g.mul(g.step(rub, .55, .8), .3 * (1 - .7 * clean)), col, tuple(min(1, x * 1.5 + .03) for x in c))
    col = _wear(g, col, dustcolor, dust)
    if dirt: col = g.mix(g.mul(g.step(g.noise(o, .045, 7., .7, .5), .52, .74), dirt), col, rgb(dirtcolor))
    h = g.add(g.mul(th, .7 * see), g.mul(g.noise(o, .0014, 2.), .4)); nrm = g.bump(h, .0009); nrm = g.seams(seams, before=nrm) if seams else nrm; g.set(Base_Color=col, Roughness=rough, Specular_IOR_Level=.2, Sheen_Weight=sheen, Sheen_Roughness=.5, Normal=nrm); return g.mat


@_once("leather")
def leather(color, wear=.5, grain=.0022, rough=.48, seams=(), crease=.6, oil=.25):
    """Grain, creases, and pale scuffs on every edge that is touched."""
    g = G("leather"); o = g.obj(); c = rgb(color); cell = g.cells(o, grain, "DISTANCE_TO_EDGE"); big = g.noise(o, .04, 6., .62); cr = g.cells(g.scale(o, 1, 1, 1.7), .016, "DISTANCE_TO_EDGE"); crs = g.step(cr, 0., .06)
    col = g.mix(g.step(big, .3, .72), tuple(x * .55 for x in c), tuple(min(1, x * 1.25) for x in c)); edge = g.m("SUBTRACT", 1., g.cavity(.006)); pt = g.n("NewGeometry").outputs["Pointiness"]; rub = g.mul(g.add(g.step(pt, .5, .56), g.mul(g.step(g.noise(o, .012, 8., .75), .56, .75), .7)), wear)
    col = g.mix(g.m("MINIMUM", rub, 1.), col, tuple(min(1, x * 2.4 + .05) for x in c)); h = g.add(g.mul(g.step(cell, 0., .22), .5), g.mul(crs, crease)); nrm = g.bump(h, .0007); nrm = g.seams(seams, before=nrm, pucker=.25) if seams else nrm
    g.set(Base_Color=col, Roughness=g.add(rough, g.mul(g.m("SUBTRACT", big, .5), .35)), Coat_Weight=oil, Coat_Roughness=.35, Specular_IOR_Level=.45, Normal=nrm); return g.mat


def picture(name):
    """One of the repeating drawings of dress_trim as an image of Blender."""
    i = bpy.data.images.get("rr " + name)
    if i is None:
        import dress_trim as T
        a = getattr(T, name)().astype("f")[::-1]; h, w = a.shape; i = bpy.data.images.new("rr " + name, w, h, float_buffer=True, is_data=True); i.pixels.foreach_set(np.stack([a, a, a, np.ones_like(a)], -1).ravel()); i.pack()
    return i


METALS = dict(gold="#e8b04a", palegold="#ecd091", redgold="#d98c50", bronze="#a8713a", silver="#d6dae0", steel="#8f959d", iron="#4c4e52", copper="#c9764a", black="#17171a", brass="#c99a4a", platinum="#cfcac0")


@_once("metal")
def metal(color="gold", rough=.26, brushed=0., scratch=.35, chased=False, patina="#140d06", dull=.0, hammer=0., old=0., grain=None):
    """Worked metal. chased: takes the point value "h", so that the ground of a relief is dark with age and the ridges are rubbed bright. brushed: fine lines along uv y. old: spots of tarnish."""
    g = G("metal"); c = rgb(METALS.get(color, color)); o = g.obj(); big = g.noise(o, .03, 5., .6); sc = g.noise(g.scale(o, 1, 9, 1, .6), .008, 6., .7); col = g.mix(g.step(big, .3, .75), tuple(x * .86 for x in c), c); r = g.add(rough, g.mul(g.m("SUBTRACT", big, .45), .22)); r = g.add(r, g.mul(g.step(sc, .55, .7), scratch * .22)); met = 1.; h = g.mul(sc, scratch * .25)
    if brushed: l = g.noise(g.scale(g.uv(), 1, .012), .0009, 3., .6); r = g.add(r, g.mul(l, .16 * brushed)); h = g.add(h, g.mul(l, brushed * .5))
    if hammer: h = g.add(h, g.mul(g.cells(o, .011), hammer * 6))
    deep = g.step(g.cavity(.007), .25, .85); dark = g.m("SUBTRACT", 1., deep)
    if chased: low = g.step(g.attr("h"), .02, .38, 1., 0.); dark = g.m("MAXIMUM", dark, g.mul(low, .55))
    if old: dark = g.m("MAXIMUM", dark, g.mul(g.step(g.noise(o, .02, 8., .75), .5, .66), old))
    dark = g.m("MULTIPLY", dark, .92); col = g.mix(dark, col, rgb(patina)); r = g.add(r, g.mul(dark, .3)); met = g.m("SUBTRACT", 1., g.mul(dark, .5))
    nn = g.bump(h, .0004 if not hammer else .0009); g.set(Base_Color=col, Metallic=met, Roughness=g.m("MINIMUM", g.add(r, dull), 1.), Anisotropic=.5 * bool(brushed), Normal=nn); g.room(col, g.mul(g.m("SUBTRACT", 1., g.mul(dark, .8)), 1. - .5 * min(1, rough + dull)), nn); return g.mat


@_once("inlay")
def inlay(ground="#0c0c0e", line="gold", rough=.22, groundmetal=.65, scratch=.4, lo=.30, hi=.42, chase=True, second=None, etch=None, etch_size=.085):
    """Two metals in one plate: the point value "h" decides. Low parts are the black or colored steel of the plate, high parts the gold that was hammered on. second: a third color for a point value "k" over .5. etch: a drawing of dress_trim that is bitten into the plate, dull on bright, seen only where the light falls."""
    g = G("inlay"); o = g.obj(); a, b = rgb(METALS.get(ground, ground)), rgb(METALS.get(line, line)); h = g.attr("h"); t = g.step(h, lo, hi); big = g.noise(o, .035, 6., .62); sc = g.noise(g.scale(o, 1, 11, 1, .6), .007, 7., .72)
    base_ = g.mix(g.step(big, .3, .75), tuple(x * .7 for x in a), tuple(min(1, x * 1.25 + .002) for x in a))
    if second: base_ = g.mix(g.step(g.attr("k"), .45, .55), base_, rgb(METALS.get(second, second)))
    edge = g.mul(g.step(sc, .60, .72), scratch * .5); base_ = g.mix(edge, base_, (.32, .32, .34, 1)); dark = g.m("SUBTRACT", 1., g.step(g.cavity(.006), .2, .85)); gold = g.mix(g.m("MAXIMUM", g.mul(dark, .9), g.step(h, hi, hi + .14, .55, 0.)), b, rgb("#2a1405")); col = g.mix(t, base_, gold)
    et = g.image(picture(etch), g.scale(g.uv(), 1 / etch_size)).outputs[0] if etch else 0.; et = g.step(et, .10, .40) if etch else 0.; base_ = base_
    nn = g.bump(g.add(g.mul(sc, scratch), g.mul(et, g.mul(g.m("SUBTRACT", 1., t), 1.2))), .0003); ro = g.lerp(t, g.add(g.add(rough, g.mul(et, .26)), g.mul(g.m("SUBTRACT", big, .4), .3)), g.add(.24, g.mul(big, .16))); g.set(Base_Color=col, Metallic=g.lerp(t, groundmetal, 1.), Roughness=ro, Coat_Weight=g.mul(g.m("SUBTRACT", 1., t), .5), Coat_Roughness=.12, Normal=nn); g.room(col, g.mul(g.m("SUBTRACT", 1., g.mul(et, .45)), g.lerp(t, groundmetal, .85)), nn); return g.mat


@_once("enamel")
def enamel(color, rough=.08):
    """Glass melted on metal: deep color, a hard small light on top, darker where it is thick at the rims."""
    g = G("enamel"); c = rgb(color); n = g.noise(g.obj(), .004, 3.); col = g.mix(g.step(n, .3, .7), tuple(x * .7 for x in c), tuple(min(1, x * 1.15) for x in c)); g.set(Base_Color=col, Roughness=.35, Metallic=.35, Coat_Weight=1., Coat_Roughness=rough, Coat_IOR=1.6, Normal=g.bump(n, .0002)); g.room(col, .5); return g.mat


@_once("thread")
def thread(color="gold", size=.0009, metal_=True, turn=.8):
    """Gold wire laid side by side: braid, embroidery, bullion. uv runs along the piece."""
    g = G("thread"); c = rgb(METALS.get(color, color)); u = g.uv(); l = g.lines(g.scale(u, 1, 1, 1, turn), size); n = g.noise(g.obj(), .005, 3.); col = g.mix(g.mul(g.m("SUBTRACT", 1., l), .6), c, tuple(x * .22 for x in c)); col = g.mix(g.mul(g.step(n, .4, .7), .3), col, tuple(x * .5 for x in c))
    g.set(Base_Color=col, Metallic=.85 if metal_ else 0., Roughness=.38 if metal_ else .8, Normal=g.bump(g.add(l, g.mul(n, .4)), .0006), Sheen_Weight=.2); metal_ and g.room(col, .55); return g.mat


@_once("brocade")
def brocade(ground, figure, img, size=.12, rough=.42, seams=(), shine=.6, ground2=None):
    """Silk with a pattern woven in: ground matt and dark, figures in metal thread that stand up a little. img: name of a gray image that repeats, white is the figure."""
    g = G("brocade"); u, o = g.uv(), g.obj(); x = g.image(picture(img), g.scale(u, 1 / size)).outputs[0]; f = g.step(x, .25, .6); c, d = rgb(ground), rgb(METALS.get(figure, figure)); l = g.lines(g.scale(u, 1, 1, 1, .5), .0011); w = g.lines(u, .0016, "Y"); n = g.noise(o, .04, 4.)
    a = g.mix(g.step(n, .3, .7), tuple(q * .7 for q in c), c); a = g.mix(g.mul(w, .25), a, rgb(ground2) if ground2 else tuple(q * 1.5 for q in c)); b = g.mix(g.mul(g.m("SUBTRACT", 1., l), .5), d, tuple(q * .3 for q in d)); col = g.mix(f, a, b)
    nrm = g.bump(g.add(g.mul(x, 1.), g.add(g.mul(l, .15), g.mul(n, .4))), .0009); nrm = g.seams(seams, before=nrm) if seams else nrm
    g.set(Base_Color=col, Metallic=g.mul(f, .75), Roughness=g.lerp(f, .62, rough), Specular_IOR_Level=.4, Sheen_Weight=.3, Sheen_Tint=blend(ground, "#ffffff", .5), Normal=nrm); g.room(col, g.mul(f, .45), nrm); return g.mat


@_once("fur")
def fur(root, tip, mid=None, rough=.42):
    """Hair of a pelt: the point value "t" runs from the skin to the tip, "r" is a chance number per hair, "w" how white the hair is."""
    g = G("fur"); t = g.attr("t"); r = g.attr("r"); w = g.attr("w"); m = mid or blend(root, tip, .45); col = g.ramp(t, (0., rgb(root, .5)), (.35, rgb(root)), (.62, m if len(m) == 4 else rgb(m)), (.92, rgb(tip))); col = g.mix(g.mul(r, .55), col, tuple(x * .35 for x in rgb(root))); col = g.mix(w, col, g.ramp(t, (0., rgb("#3b352e")), (.4, rgb("#9c9184")), (1., rgb("#f3ece0"))))
    g.set(Base_Color=col, Roughness=rough, Specular_IOR_Level=.4, Sheen_Weight=.15); return g.mat


@_once("glow")
def glow(color, power=6.):
    g = G("glow"); g.set(Base_Color=rgb(color, .2), Emission_Color=rgb(color), Emission_Strength=power, Roughness=.2); return g.mat


@_once("rubber")
def rubber(color="#0b0b0d", rough=.42, hexes=0., seams=(), coat=.0, tint=None):
    """The skin of a pilot suit: matt rubber, with small cells pressed in."""
    g = G("rubber"); o, u = g.obj(), g.uv(); c = rgb(color); n = g.noise(o, .04, 5.); col = g.mix(g.step(n, .3, .7), tuple(x * .75 for x in c), tuple(min(1, x * 1.2 + .002) for x in c)); h = g.mul(g.noise(o, .0012, 2.), .25)
    if hexes: d = g.cells(u, hexes, "DISTANCE_TO_EDGE", rnd=0.); h = g.add(h, g.step(d, .02, .16))
    nrm = g.bump(h, .0008); nrm = g.seams(seams, before=nrm, pucker=.15) if seams else nrm; g.set(Base_Color=col, Roughness=g.add(rough, g.mul(g.m("SUBTRACT", n, .5), .3)), Specular_IOR_Level=.4, Coat_Weight=coat, Coat_Roughness=.25, Sheen_Weight=.1, Normal=nrm); return g.mat


@_once("bone")
def bone(color="#cdbb98"):
    g = G("bone"); o = g.obj(); c = rgb(color); n = g.noise(g.scale(o, 1, 1, .2), .006, 8., .7); a = g.m("SUBTRACT", 1., g.step(g.cavity(.008), .2, .9)); col = g.mix(g.step(n, .35, .75), c, tuple(x * .5 for x in c)); col = g.mix(a, col, rgb("#2a1a0d")); g.set(Base_Color=col, Roughness=.5, Subsurface_Weight=.15, Subsurface_Radius=(.004, .002, .001), Normal=g.bump(n, .0008)); return g.mat


@_once("paint")
def paint(color, wear=.7, metal_="#6d7075", rough=.55):
    """Painted armor that has been used: chips and long scratches down to the metal, dirt in the corners, dull where hands and straps rub."""
    g = G("paint"); o = g.obj(); c = rgb(color); big = g.noise(o, .05, 6., .62); fine = g.noise(o, .004, 5., .7); sc = g.noise(g.scale(o, 1, 14, 1.4, .5), .010, 6., .72); pt = g.n("NewGeometry").outputs["Pointiness"]; edge = g.mul(g.step(g.add(pt, g.mul(g.m("SUBTRACT", fine, .5), .06)), .508, .55), 1.); chip = g.m("MINIMUM", g.add(g.add(edge, g.step(sc, .63, .69)), g.step(g.noise(o, .016, 8., .78), .63, .67)), 1.); chip = g.mul(chip, wear)
    col = g.mix(g.step(big, .3, .72), tuple(x * .66 for x in c), tuple(min(1, x * 1.2 + .004) for x in c)); col = g.mix(chip, col, rgb(metal_)); dark = g.m("SUBTRACT", 1., g.step(g.cavity(.012), .3, .95)); col = g.mix(g.mul(dark, .8), col, rgb("#14110d")); col = _wear(g, col, "#8b8172", .30)
    g.set(Base_Color=col, Metallic=g.mul(chip, .9), Roughness=g.lerp(chip, g.add(rough, g.mul(g.m("SUBTRACT", big, .5), .25)), .34), Normal=g.bump(g.add(g.mul(chip, -1.), g.mul(fine, .25)), .0004)); return g.mat


@_once("glass")
def glass(color="#20303a", rough=.05): g = G("glass"); g.set(Base_Color=rgb(color), Roughness=rough, Metallic=.2, Coat_Weight=1., Coat_Roughness=.03, Specular_IOR_Level=.8); return g.mat
