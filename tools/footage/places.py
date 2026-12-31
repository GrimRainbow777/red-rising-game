"""The places of the news, rendered with Blender: a whole city as the game built it, with real light. The game writes it down first (takes.txt: city dump, see src/FootageCity4Test.cs), and society.py runs this for every KEY that has a folder in RR_CITY.
What a city is made of comes from kit.py, everybody in it from folk.py. Here are only the ground, the sky with its worlds, and the order of things."""
import json, math, os, pathlib, re
import __main__, bpy, numpy as np
from mathutils import Matrix, Vector
import kit, folk
from kit import Skin, lin

HOME = pathlib.Path(__file__).resolve().parents[2] / "assets"; S = bpy.context.scene
B = lambda v: Vector((v[0], -v[2], v[1]))                                # from the space of the game to that of Blender
AXES = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
hx = lambda c: "".join(f"{round(min(max(q, 0), 1) * 255):02x}" for q in c[:3])
def quiet(m):
    """Its light still falls on everything, but nobody looks for it on purpose: a city has millions of lit windows."""
    m.cycles.emission_sampling = "NONE"; return m
def picture(path, raw=True):
    i = bpy.data.images.load(str(path), check_existing=True); i.alpha_mode = "CHANNEL_PACKED"
    if raw: i.colorspace_settings.name = "Non-Color"
    return i

# ------------------------------------------------------------ surfaces

def ground(q, plan, half):
    """assets/shaders/town_ground.gdshader, the same sums with the same pictures."""
    s = Skin("ground"); x, y, h = s.split(s.place()); up = s.up(); far_ = s.v(s.n.new("ShaderNodeCameraData").outputs["View Distance"]); noise = picture(HOME / "cityview/noise.png"); k3 = lambda f: s.vec(f, f, f); dim = lambda c, f: s.times(c, k3(f) if isinstance(f, kit.Val) else s.color((f, f, f)))
    def tex(u, v): c, a = s.image(noise, s.vec(u, v, 0)); return (*s.split(c, "Color"), a)
    big, mid, fine = (tex(x * f, y * f) for f in (.00052, .0061, .071)); soil, rock, green, paving, street, owner = (s.color(hx(q[n])) for n in ("soil", "rock", "green", "paving", "street", "owner")); lush, deck, ceiling = q.get("lush", .5), q.get("deck", 0), q.get("ceiling", 0); steep = (1 - up + (mid[1] - .5) * .12).ramp(.16, .42)
    land = s.mix(big[0], dim(soil, .82), dim(soil, 1.12)); land = s.mix(mid[1].ramp(.55, .95) * (big[2].ramp(.30, .70) * .55 + .10), land, rock)
    grass = (big[1] * .5 + mid[0] * .5).ramp(.75 - lush * .75, 1 - lush * .55) * (1 - steep) * lush; meadow = dim(green, fine[0] * .23 + mid[3] * .23 + .46); lg = s.luma(green); meadow = s.mix(big[3].ramp(.5, .9) * .35, meadow, s.vec(lg * 1.05, lg * .92, lg * .5)); land = s.mix(grass, land, meadow)
    strata = q.get("strata", 0); bands = tex(x * .0002, h * .0045 + mid[0] * .05)[1]; stone = dim(rock, mid[1] * (1 - .35 - .65 * strata) * .68 + bands * (.35 + .65 * strata) * .68 + .62)
    nx, ny, _ = s.split(s.v(s.n.new("ShaderNodeNewGeometry").outputs["Normal"])); side = (nx.abs() / (nx.abs() + ny.abs() + .0001)).ramp(.35, .65)
    bent = (tex((x + y) * .0013 + .3, h * .0017)[1] - .5) * 150; high = h + (tex((x - y) * .0011 + .7, h * .0013)[0] - .5) * 110      # the picture repeats every hundred meters, which shows on a wall of two kilometers
    def upright(a, b, i): return tex((x + bent + 311) * a, high * b)[i] * (1 - side) + tex((y + bent) * a, high * b)[i] * side
    stone = dim(stone, (upright(.0113, .0017, 1).ramp(.12, .78) * .48 + .68) * (upright(.0021, .0157, 0) * .36 + .82) * (upright(.037, .029, 0) * .28 + .86))
    if q.get("moss"): stone = s.mix((tex((x - y) * .0016, h * .0011)[0] * .6 + bands * .25 + mid[3] * .2).ramp(.42, .62) * q["moss"], stone, dim(green, tex((x - y + bent) * .045, high * .045)[0] * .33 + tex((x - y + bent) * .008, high * .008)[1] * .22 + .30))
    if f := q.get("farms"):
        # A patchwork of fields with hedges between them, each row turned a little against the next.
        gy = y * -1.0; a, b = (x * .94 - gy * .34) / 210, (x * .34 + gy * .94) / 130; a = a + s.dice(s.vec(b.floor(), 3.0, 0)); kind = s.dice(s.vec(a.floor(), b.floor(), 7.0)); crop = s.mix(kind.ramp(.62, .70), dim(green, (kind * 7.3).fract() * .6 + .55), (.42, .36, .15)); crop = dim(crop, (a * 190).sin() * .14 + .86); hedge = ((a.fract() - .5).abs()).most((b.fract() - .5).abs()).ramp(.482, .492); crop = s.mix(hedge * .8, crop, dim(green, .32))
        land = s.mix((x * x + y * y).pow(.5).above(f) * (tex(x * .00021, y * .00021)[0] + (big[1] - .5) * .12).ramp(.50, .44) * (1 - steep) * (h - q["water"]).ramp(3, 6), land, crop)
    land = s.mix(steep, land, stone); snow = q.get("snow", 0)
    if snow > 1.5: r = q.get("faces", [1, 0]); r = r if isinstance(r, list) else [1, 0]; land = s.mix(((x * r[0] - y * r[1]) / half + (mid[1] - .5) * .05 + (big[1] - .5) * .10).ramp(-.006, .006), land, dim(rock, fine[0] * .5 + .7))
    elif snow > .5: land = s.mix(mid[2].ramp(.72, .95) * .35 + steep * .35, land, s.mix(.55, rock, (.42, .72, .92)))
    if q.get("snow_line", 1e6) < 9e5: land = s.mix((h - q["snow_line"] + (big[1] - .5) * 420 + (mid[1] - .5) * 160).ramp(0, 260) * (1 - steep * q.get("sheer", .45)), land, (.46, .50, .56))
    land = dim(land, fine[3] * .28 + .86); icy = snow == 1; rough = (mid[3] * .6 + .4) * -.53 + .95 if icy else fine[3] * 0 + .95; shore = (h - q["water"]).ramp(3, .2); land = s.mix(shore * (1 - steep), land, dim(s.mix(.6, land, dim(soil, 1.15)), .62)); rough = rough * (1 - shore) + shore * .35
    dark = max(q["night"], q["gloom"]); lamp = s.color(hx(q["lamp_tint"])); lamp = s.mix(.35, lamp, s.times(lamp, lamp)); light = dim(lamp, 0.0); add = lambda a, b: s.mix(1.0, a, b, "ADD")
    if q.get("dwellings"):
        # Homes and galleries cut into the rock.
        e = nx.abs().above(ny.abs()); u, v = (x * (1 - e) + y * e) / 4.2, h / 5.0; cu, cv, fu, fv = u.floor(), v.floor(), u.fract(), v.fract(); over = h - max(q["water"], 0); one = s.dice(s.vec(cu, cv, 2.0)); where = tex(cu * .011, cv * .021)[0].ramp(.52, .72) * over.above(6) * over.ramp(210, 120) * (1 - up.above(.72)); hole = fu.above(.28) * (1 - fu.above(.72)) * fv.above(.2) * (1 - fv.above(.75)) * one.above(.35) * where
        land = s.mix(hole * .8, land, (.02, .02, .02)); light = add(light, dim(lamp, hole * (one * 13).fract().above(.35) * (.35 + 1.15 * dark)))
    if q.get("veins"): a, b = (x * .7 - y * .7) * .02 + mid[0] * .05, h * .02 + mid[1] * .05; vein = (tex(a, b)[2] - .52).abs().ramp(.016, 0) * tex((x * .7 - y * .7) * .0062, h * .0062)[0].ramp(.35, .6) * q["veins"]; land = s.mix(vein * .8, land, (.75, .82, .9)); light = add(light, dim(s.color((.35, .45, .6)), vein * (fine[1].ramp(.6, .9) * .75 + .25)))
    if (m := q.get("melt")) and m[3] > 0: at = s.place(); d = s.n.new("ShaderNodeVectorMath"); d.operation = "DISTANCE"; s.t.links.new(at.o, d.inputs[0]); d.inputs[1].default_value = B(m[:3]); g = 1 - (s.v(d.outputs["Value"]) + (mid[0] - .5) * m[3] * .35).ramp(0, m[3]); crack = (tex((x + h) * .018, (h - y) * .018)[1] - .5).abs().ramp(.12, 0); light = add(light, dim(s.color((1, .30, .05)), g * g * (crack * 2.4 + g * g * 3 + .25))); land = dim(land, 1 - g * .6)
    # The city: where the picture of its streets says so.
    if ceiling < .5:
        u, v = x / (2 * half) + .5, y / (2 * half) + .5; t, paved = s.image(plan, s.vec(u, v, 0), wrap="EXTEND"); r, g_, b_ = s.split(t, "Color"); seen = (u - .5).abs().ramp(.499, .4985) * (v - .5).abs().ramp(.499, .4985); d, w = (r * 255 - 128) / 8, (b_ * 255 - 128) / 8
        inside = d.ramp(-.12, .12); town = seen * (d.ramp(-15.4, -12).most(deck)); way = seen * w.ramp(-.3, .3) * (1 - inside); kerb = seen * d.ramp(-2.72, -2.48) * (1 - inside); near, close = far_.ramp(420, 90), far_.ramp(110, 25); line = lambda e, at, wide: 1 - (e - at).abs().ramp(wide, wide + .02)
        sx, sy, px, py = (x / 1.5).fract() - .5, (y / 1.5).fract() - .5, (x / 6).fract() - .5, (y / 6).fract() - .5; joint = line(sx.abs(), .5, .012).most(line(sy.abs(), .5, .012)) * close; seam = line(px.abs(), .5, .004).most(line(py.abs(), .5, .004)) * near
        road = dim(street, (mid[0] * .36 + .80) * (fine[3] * .2 + .9) * (1 - seam * .12)); walk = dim(paving, (mid[3] * .14 + .90) * (s.dice(s.vec((x / 1.5).floor(), (y / 1.5).floor(), 0)) * .14 + .92) * (1 - joint * .35) * .70); yard = s.mix(paved.ramp(.15, .6), dim(s.mix(.55, soil, street), mid[1] * .45 + .75), walk)
        mosaic = paved.ramp(.92, .99) * inside; mx, my = ((x / 12).fract() - .5).abs(), ((y / 12).fract() - .5).abs(); star = (mx + my - .5).abs().least((mx.most(my) - .32).abs()).ramp(.024, .018); yard = s.mix(mosaic, yard, dim(s.mix(star, dim(paving, .78), s.mix(.25, dim(paving, .32), dim(owner, .7))), fine[0] * .12 + .92))
        garden = (g_ + (mid[0] - .5) * .7).ramp(.35, .65) * inside * d.ramp(1.2, 2.2); yard = s.mix(garden * (1 - mosaic), yard, dim(green, (fine[0] * .38 + .52) * (mid[3] * .25 + .9))); built = s.mix(kerb, road, walk); built = s.mix(inside, built, yard); built = s.mix(line(d, -2.6, .10) * near * .7, built, dim(paving, .5)); built = s.mix(mid[1].ramp(.55, .9) * .18 * (1 - deck), built, dim(soil, .7))
        cover = town.most(way); land = s.mix(cover, land, s.mix(town.above(.001), road, built)); land = s.mix(way * (1 - kerb), land, road); rough = rough * (1 - cover) + (mosaic * -.33 + .88 - mid[1] * .14) * cover; light = dim(light, 1 - cover)
        if dark: lit = cover * (d.ramp(-9, -1) * (1 - inside) * (tex(x * .017, y * .017)[1].ramp(.42, .72) * .95 + .14) + inside * d.ramp(7, 0) * .35 + mosaic * .5 + way * .15 + (1 - inside) * .16); light = add(light, s.times(land, dim(lamp, lit * dark * .8))); light = add(light, dim(lamp, line(d, -2.9, .09) * far_.ramp(1500, 400) * (paved + .3).ramp(.55, .9) * town * dark * .9))
        steep = steep * (1 - cover)
        if q.get("wet"): wet = q["wet"]; land = dim(land, 1 - .42 * wet); pool = cover * (mid[0] * .7 + fine[2] * .3).ramp(.44, .57) * wet; rough = rough * (1 - pool) + pool * .05
    if fr := q.get("frost", 0): white = up.ramp(.55, .85) * (fine[0] * .35 + mid[2] * .65 + (1 - fr) * .9).ramp(1.15, .55) * fr; land = s.mix(white, land, (.60, .65, .72)); rough = rough * (1 - white) + white * .8
    s.bump((fine[1] + fine[3]) * .5 + mid[0] * 6 * (steep * .8 + .2) + upright(.037, .029, 0) * steep * 5, .55, .5); return quiet(s.set(Base_Color=land, Roughness=rough, Specular_IOR_Level=.25, Emission_Color=light, Emission_Strength=1.0))

def lanes(q):
    """The pavement on which every Color has its own ribbon, see town_lanes.gdshader."""
    t = (HOME / "shaders/town_lanes.gdshader").read_text("utf8"); ends = [float(a) for a in re.search(r"ENDS\[14\] = float\[14\]\((.*?)\);", t).group(1).split(",")]; marks = [tuple(float(b) for b in a.split(",")) for a in re.findall(r"vec3\(([^()]*)\)", re.search(r"MARK\[14\] = vec3\[14\]\((.*?)\);", t, re.S).group(1))]
    s = Skin("lanes"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, v, _ = s.split(s.v(uv.outputs[0])); a = u.abs(); px, py, _ = s.split(s.place()); noise = picture(HOME / "cityview/noise.png"); big, _ = s.image(noise, s.vec(px * .0061, py * .0061, 0)); f, _ = s.image(noise, s.vec(px * .071, py * .071, 0)); g, _, _ = s.split(big, "Color"); h, _, _ = s.split(f, "Color"); k = (g * .18 + .88) * (h * .16 + .90) * .68; stone = s.times(s.color(hx(q["paving"])), s.vec(k, k, k)); l = s.luma(stone); col = stone; glow = s.color((0, 0, 0))
    for i, m in enumerate(marks):
        lo, hi = (ends[i - 1] if i else -1), ends[i]; at = a.above(lo) * (1 - a.above(hi)); edge = at * (1 - (a - hi).abs().ramp(.04, .06)); dyed = s.times(s.color(m), s.vec(l, l, l) if i > 1 else s.color((.9, .9, .9))); col = s.mix(at * (.34 if i == 13 else .20), col, dyed); col = s.mix(edge * .8, col, tuple(c * .72 for c in m)); glow = s.mix(edge, glow, tuple(c * .6 * max(q["night"], q["gloom"]) for c in m))
    dark = max(q["night"], q["gloom"]); glow = s.mix(1.0, glow, s.times(col, s.color(tuple(c * dark * .5 for c in lin(hx(q["lamp_tint"]))))), "ADD"); return quiet(s.set(Base_Color=col, Roughness=.6, Emission_Color=glow, Emission_Strength=1.0))

def vault(tint="f5f9fb"):
    """Clear glass over a town: nearly nothing where one looks straight through it, a mirror where one looks along it. Only from outside: from inside it would be a perfect mirror, and the dome a dark ball."""
    if "vault" in kit._looks: return kit._looks["vault"]
    s = Skin("vault"); f = s.n.new("ShaderNodeFresnel"); f.inputs[0].default_value = 1.35; t = s.n.new("ShaderNodeBsdfTransparent"); t.inputs[0].default_value = (*lin(tint), 1); g = s.n.new("ShaderNodeBsdfGlossy"); g.inputs["Roughness"].default_value = .04; m = s.n.new("ShaderNodeMixShader"); k = (s.v(f.outputs[0]) * .6).least(.35) * (1 - s.v(s.n.new("ShaderNodeNewGeometry").outputs["Backfacing"])); s.t.links.new(k.o, m.inputs[0]); s.t.links.new(t.outputs[0], m.inputs[1]); s.t.links.new(g.outputs[0], m.inputs[2]); e = s.n.new("ShaderNodeEmission"); e.inputs[0].default_value = (*lin("a8c8e0"), 1); w = s.n.new("ShaderNodeLayerWeight"); s.t.links.new((s.v(w.outputs["Facing"]).pow(5) * .07).o, e.inputs[1]); b = s.n.new("ShaderNodeAddShader"); s.t.links.new(m.outputs[0], b.inputs[0]); s.t.links.new(e.outputs[0], b.inputs[1]); s.t.links.new(b.outputs[0], s.n["Material Output"].inputs[0]); s.n.remove(s.b); kit._looks["vault"] = s.m; return s.m
def near_ground(s, reach):
    """1 where water is so shallow that the ground (or the foot of a wall, a pile, a hull) lies right below it, 0 where it is deep. The game keeps a map for this."""
    o = s.n.new("ShaderNodeAmbientOcclusion"); o.samples = 8; o.inputs["Distance"].default_value = reach; s.t.links.new(s.vec(0, 0, -1).o, o.inputs["Normal"]); return 1 - s.v(o.outputs["AO"])
def fluid(l, tint, dry=()):
    """Water that shows the sky, ice, or rock that has not cooled yet."""
    key = f"fluid {l['Fluid']} {tint} {len(dry)}"
    if key in kit._looks: return kit._looks[key]
    s = Skin("fluid"); x, y, h = s.split(s.place()); storm = l["Swell"]
    if l["Fluid"] == "Lava": noise = picture(HOME / "cityview/noise.png"); n, _ = s.image(noise, s.vec(x * .004, y * .004, 0)); m, _ = s.image(noise, s.vec(x * .021, y * .021, 0)); a, b, _ = s.split(n, "Color"); c, d, _ = s.split(m, "Color"); crack = ((a + c * .3) - .62).abs().ramp(.10, 0) * b.ramp(.25, .6); s.bump(c + a * 3, .7, .6); s.set(Base_Color=s.mix(crack, "1a1311", "2a120a"), Roughness=.75, Emission_Color=s.mix(crack.pow(2), "c0300a", "ffb040"), Emission_Strength=crack * 3.2 + .02)
    elif l["Fluid"] == "Ice": c = s.noise(s.vec(x, y, 3), .05, 6, 1.2); floe = s.split(s.image(picture(HOME / "cityview/noise.png"), s.vec(x * .0034, y * .0034, 0))[0], "Color")[2].ramp(.20, .36); s.bump(floe * 1.5 + c * .4 * floe + s.noise(s.vec(x * .6, y, 2), .3, 5, .5) * .5 * (1 - floe), .4, .5); s.set(Base_Color=s.mix(floe, tuple(a * .35 for a in lin(tint)), s.mix(c.ramp(.35, .7), "b9cfdb", "eef5f9")), Roughness=floe * .5 + .07, Specular_IOR_Level=.5)
    else: away = s.v(s.n.new("ShaderNodeCameraData").outputs["View Distance"]); calm = lambda q: away.ramp(q * 3, q * .5); s.bump(s.noise(s.vec(x * .55, y, 0), .05, 3, .5) * (2.2 + 9 * storm) * (calm(900) * .8 + .2) + s.noise(s.vec(x * .7, y, 2), .32, 3, .6) * .8 * calm(160) + s.noise(s.vec(x, y, 4), 1.7, 3) * .15 * calm(40), .5 + .1 * min(storm, 3), .7); shore = near_ground(s, 1.5 + 2 * storm); foam = (shore.ramp(.35, .9) * .6 + s.noise(s.vec(x, y, 1), .35, 6, 1.0) * .62).ramp(.66, .80) * shore.ramp(.25, .5); s.set(Base_Color=s.mix(foam, s.mix(near_ground(s, 9).ramp(.05, .9) * .5, tint_ := s.color(tint), s.mix(.35, s.times(tint_, (2.4, 2.6, 2.4)), "5f8f86")), "e4ecee"), Roughness=foam * .6 + .07 + away.ramp(60, 1200) * .16, IOR=1.33, Specular_IOR_Level=.6)
    if dry:
        # Holes in the sea, where people have pushed the water aside.
        wet = x * 0 + 1
        for a, b, r in dry: wet = wet * ((x - a) * (x - a) + (y + b) * (y + b)).above(r * r)
        t, mx = s.n.new("ShaderNodeBsdfTransparent"), s.n.new("ShaderNodeMixShader"); s.t.links.new(wet.o, mx.inputs[0]); s.t.links.new(t.outputs[0], mx.inputs[1]); s.t.links.new(s.b.outputs[0], mx.inputs[2]); s.t.links.new(mx.outputs[0], s.n["Material Output"].inputs[0])
    kit._looks[key] = quiet(s.m); return s.m

# ------------------------------------------------------------ the sky and its worlds

def heaven(g, l, sun, own, airless):
    """The sky as town_sky.gdshader paints it, for the eye and for everything polished. What it gives to the rest as light is counted as the game counts it (fill, shine), only that here houses stand in its way."""
    w = bpy.data.worlds.new("sky"); S.world = w; w.use_nodes = True; s = Skin.__new__(Skin); s.t = w.node_tree; s.n = s.t.nodes; x, y, z = s.split(s.v(s.n.new("ShaderNodeTexCoord").outputs["Generated"])); up = z.most(0.0); k3 = lambda f: s.vec(f, f, f); add = lambda a, b: s.mix(1.0, a, b, "ADD"); dim = lambda c, f: s.times(c, k3(f) if isinstance(f, kit.Val) else s.color((f, f, f)))
    high, low, glow, tint = (s.color(hx(g[n])) for n in ("sky_high", "sky_low", "low_glow", "sun_tint")); power, dusk, bronze = g["sun_power"], own.get("dusk", g["dusk"]), g["bronze"]; wide = (x * x + y * y).pow(.5).most(.0001); flat = Vector((sun.x, sun.y, 0)); flat = flat.normalized() if flat.length > .001 else Vector((0, 1, 0)); toward = ((x * flat.x + y * flat.y) / wide).most(0.0); near = (x * sun.x + y * sun.y + z * sun.z).most(0.0); day = 0.0 if airless else 1.0
    rim = (1 - up).pow(3.4); c = s.mix(rim, high, low); c = s.mix((rim * (toward.pow(3) * .72 + .18)) * dusk * day, c, dim(glow, .8 + .5 * power)); c = add(c, dim(glow, near.pow(10) * .5 * dusk * day))
    if bronze: c = s.mix(bronze * dusk * .72, c, s.times(glow, k3((rim * .61 + .34) * (toward * .35 + .75))))
    c = add(c, dim(tint, (near.pow(6) * .07 + near.pow(90) * .30) * power * (1 - .9 * (1 - day)))); soft = c
    stars = own.get("stars", 1 if airless else max(l["Stars"], g["night"] * .8))
    if stars: su = x.op("ARCTAN2", y) / math.tau; sv = z.op("ARCSINE") / math.pi + .5; far, _ = s.image(picture(HOME / "worlds/stars.webp", False), s.vec(su, sv, 0)); q = s.n.new("ShaderNodeTexVoronoi"); q.inputs["Scale"].default_value = 170; s.t.links.new(s.vec(x, y, z).o, q.inputs["Vector"]); dot = s.v(q.outputs["Distance"]).ramp(.07, .02) * s.dice(s.v(q.outputs["Color"])).pow(9) * 2.2; c = add(c, dim(add(dim(far, 1.1), k3(dot)), stars * (up.ramp(-.02, .35) if not airless else up.ramp(-.02, 0))))
    if (much := own.get("clouds", min(l["Clouds"] * 1.2 + .10, .9) if l["Clouds"] > .02 else l["Clouds"])) > .01 and not airless:
        noise = picture(HOME / "cityview/noise.png"); a, b = x / (up + .10) + own.get("wind", 0) * 10, y / (up + .10); fine = s.noise(s.vec(a, b, 1), 6, 7, .4, rough=.62); fbm = lambda dx, dy: s.noise(s.vec((a + dx) * .55, b + dy, 4), 1.1, 9, .7, rough=.60); n = fbm(0, 0) * .8 + fine * .2; thick = n.ramp(.70 - much * .30, .92 - much * .26) * up.ramp(.005, .12); body = (fbm(0, 0) - fbm(flat.x * .10, flat.y * .10)) * 5 + .5
        cloud = s.mix((body * .8 + fine * .2).ramp(.35, .95), dim(low, 1.12), add(dim(high, .5), dim(low, .32))); cloud = s.mix((toward * .55 + .25) * dusk, cloud, dim(glow, 1.1)); cloud = add(cloud, dim(tint, near.pow(12) * .35 * power * (1 - thick * .6))); c = s.mix(thick * .9, c, cloud)
    if power > .02: size = math.radians(l["SunSize"]) * .5; c = add(c, dim(tint, near.ramp(math.cos(size * 1.3), math.cos(size)) * 9 + near.pow(2200) * 1.2))
    fill = g["fill"] * own.get("fill", 3.4); shine = [q * own.get("shine", 1.0) for q in g["shine"][:3]]; give = add(dim(soft, fill), s.color(lin(hx(shine)))); p = s.n.new("ShaderNodeLightPath"); eye = s.v(p.outputs["Is Camera Ray"]).most(s.v(p.outputs["Is Glossy Ray"])).most(s.v(p.outputs["Is Transmission Ray"])); s.t.links.new(s.mix(eye, give, c).o, s.n["Background"].inputs[0]); s.n["Background"].inputs[1].default_value = 1.0; w.cycles.sampling_method = "MANUAL"; w.cycles.sample_map_resolution = 1024

def world(b, sun, l, night, airless, own):
    """A planet or a moon as town_sky.gdshader draws it: never more than half in the dark, and by day the air lies before it."""
    at = B(b["at"]).normalized(); far = 48000; r = far * math.tan(math.radians(b["size"]) / 2); s = Skin("world"); s.n.remove(s.b); n = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); x, y, z = s.split(n); z = (1 - x * x - y * y).most(0).pow(.5); giant, ringed = b["art"] in ("jupiter", "saturn"), b["art"] == "saturn"
    # The ball lies as the game turns it: z looks at the city, y is up in the sky, leaned by the tilt.
    zz = -at; xx = Vector((0, 0, 1)).cross(at).normalized(); yy = at.cross(xx); xx, yy = -xx, yy; c, k = math.cos(b["tilt"]), math.sin(b["tilt"]); xr, yr = xx * c + yy * k, yy * c - xx * k; m = Matrix((xr, yr, zz)).transposed().to_4x4()
    n_, h_ = (y * .92 - z * .38, z * .92 + y * .38) if ringed else (y, z); u = x.op("ARCTAN2", h_) / math.tau + .5; v = 1 - n_.op("ARCCOSINE") / math.pi; art = HOME / f"worlds/{b['art']}_albedo.webp"; art = art if art.exists() else next(HOME.glob(f"**/{b['art']}_albedo.webp")); t, _ = s.image(picture(art, False), s.vec(u, v, 0), wrap="REPEAT"); hs = s.n.new("ShaderNodeHueSaturation"); hs.inputs["Saturation"].default_value = own.get("rich", 1.25); s.t.links.new(t.o, hs.inputs["Color"]); t = s.v(hs.outputs[0])
    way = Vector((sun.dot(xr), sun.dot(yr), sun.dot(zz) + .85)).normalized(); day = (x * way.x + y * way.y + z * way.z).ramp(-.10, .45); limb = z.most(.02).pow(.45) * .75 + .25; rim = (1 - z).most(0).pow(4) * day * .5; veil = own.get("veil", b["veil"] * (1 - night) + b["veil"] * .35 * night); e = s.mix(1.0, s.times(t, s.vec(*[day * limb * 1.25 + .012] * 3)), s.times(s.mix(.6, (.25, .4, .7), t), s.vec(rim, rim, rim)), "ADD")
    em = s.n.new("ShaderNodeEmission"); s.t.links.new(e.o, em.inputs[0]); em.inputs[1].default_value = own.get("worlds", .62) * (1 - veil * .5); out = s.n["Material Output"]
    if airless: s.t.links.new(em.outputs[0], out.inputs[0])
    else: g = s.n.new("ShaderNodeBsdfTransparent"); g.inputs[0].default_value = (*[veil + (1 - veil) * .06] * 3, 1); a = s.n.new("ShaderNodeAddShader"); s.t.links.new(em.outputs[0], a.inputs[0]); s.t.links.new(g.outputs[0], a.inputs[1]); s.t.links.new(a.outputs[0], out.inputs[0])
    bpy.ops.mesh.primitive_circle_add(vertices=256, radius=1, fill_type="NGON"); o = bpy.context.object      # flat, with a round look: a real ball of this size would be so near that it shows far less than half of itself
    o.name = "world_" + b["art"]; o.matrix_world = Matrix.Translation(at * far) @ m @ Matrix.Scale(r, 4); o.data.materials.append(quiet(s.m)); bpy.ops.object.shade_smooth(); shy(o)
    if ringed:
        s = Skin("ring"); s.n.remove(s.b); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; t, a = s.image(picture(HOME / "worlds/saturn_rings.png", False) if (HOME / "worlds/saturn_rings.png").exists() else picture(next(HOME.glob("**/saturn_rings.png")), False), s.v(uv.outputs[0]), wrap="EXTEND"); em = s.n.new("ShaderNodeEmission"); s.t.links.new(t.o, em.inputs[0]); em.inputs[1].default_value = .95 * 1.2; g = s.n.new("ShaderNodeBsdfTransparent"); mx = s.n.new("ShaderNodeMixShader"); s.t.links.new((a * (.92 * (1 - veil * .5))).o, mx.inputs[0]); s.t.links.new(g.outputs[0], mx.inputs[1]); s.t.links.new(em.outputs[0], mx.inputs[2]); s.t.links.new(mx.outputs[0], s.n["Material Output"].inputs[0])
        N = 180; v, f, w = [], [], []; [v.extend([(math.cos(i / N * math.tau) * q, math.sin(i / N * math.tau) * q, 0) for q in (1.24, 2.27)]) for i in range(N)]; f = [(2 * i, 2 * i + 1, (2 * i + 3) % (2 * N), (2 * i + 2) % (2 * N)) for i in range(N)]; me = bpy.data.meshes.new("ring"); me.from_pydata(v, [], f); q = me.uv_layers.new(name="uv"); q.data.foreach_set("uv", [c for _ in range(N) for c in (0, .5, 1, .5, 1, .5, 0, .5)]); me.materials.append(quiet(s.m)); o = bpy.data.objects.new("ring", me); S.collection.objects.link(o); o.matrix_world = Matrix.Translation(at * far) @ m @ Matrix.Scale(r, 4) @ Matrix.Rotation(math.pi / 2 - math.asin(.38), 4, "X"); shy(o)
def shy(o): o.visible_shadow = o.visible_diffuse = False; o.visible_volume_scatter = False

# ------------------------------------------------------------ the city

STANCE = ["stands", "guards", "bears", "raises", "stands", "cheers", "bears", "talks", "guards", "hands", "sits_up", "sits_up", "hands", "waits", "kneels", "hails"]
def build(name):
    where = pathlib.Path(os.environ["RR_CITY"]) / name; d = json.loads((where / "city.json").read_text("utf8")); raw = np.memmap(where / "city.bin", np.uint8, "r"); l, g = d["look"], d["ground"]; night, airless = max(g["night"], g["gloom"]), g["airless"] > .5; own = json.loads((pathlib.Path(__file__).parent / "places.json").read_text("utf8")).get(name, {})
    part = lambda q, kind, w: np.frombuffer(raw[q[0]:q[0] + q[1] * w * 4].tobytes(), kind).reshape(-1, w) if w > 1 else np.frombuffer(raw[q[0]:q[0] + q[1] * 4].tobytes(), kind)
    kit.light(night=night, awake=own.get("awake", .42), lamp=hx(l["Lamp"]), owner=hx(g["owner"]), cloth=own.get("cloth", "7d1d20"), charge="d8a83c", dirt=.8, wet=g["wet"], power=own.get("lamps", .42)); quiet(kit.wall()); plan = picture(where / "plan.png"); half = d["half"]
    # The camera, as the game held it.
    cam = d["camera"] | own.get("camera", {}); eye = B(cam["from"]); way = (B(cam["to"]) - eye if "to" in cam else B(cam["way"])).normalized(); up = B(cam["up"]).normalized() if "to" not in cam else way.cross(Vector((0, 0, 1))).cross(way).normalized(); c = bpy.data.cameras.new("c"); high = math.radians(cam["wide"]); c.sensor_width = 36; c.lens = 18 / (math.tan(high / 2) * 16 / 9); c.clip_start = .3; c.clip_end = 90000; o = bpy.data.objects.new("c", c); S.collection.objects.link(o); right = way.cross(up).normalized(); o.matrix_world = Matrix.Translation(eye) @ Matrix((right, up, -way)).transposed().to_4x4(); S.camera = o; tx, ty = math.tan(high / 2) * 16 / 9, math.tan(high / 2)
    def seen(p, r=0): v = p - eye; z = v.dot(way); k = r * 1.5 + 4; return z > -k and abs(v.dot(right)) < z * tx + k * 1.6 and abs(v.dot(up)) < z * ty + k * 1.6
    # What belongs to this city alone.
    looks = {}; models = {}
    for f in d["faces"]:
        q = f["look"]; kind = q.get("shader"); key = json.dumps(q, sort_keys=True)
        if kind in ("ship", "town_pool", "town_mark", "town_glow", "town_smoke", "town_drift", "town_sky", "town_order", "town_haze"): continue
        if key not in looks: looks[key] = ground(q, plan, half) if kind == "town_ground" else kit.wall() if kind == "town_wall" else vault() if kind == "town_glass" else fluid(l, hx(q.get("water", l["Water"])), [a for a in q.get("dry", []) if a[2] > 0]) if kind == "town_water" else lanes(q) if kind == "town_lanes" else kit.screen() if kind == "town_screen" else kit.flag() if kind == "town_flag" else kit.leaves() if kind == "town_leaf" else kit.flat("plain", hx(q.get("tint", [.5, .5, .5])))
        v = part(f["v"], np.float32, 3); n = part(f["n"], np.float32, 3) if f["n"][1] else None; uv = part(f["uv"], np.float32, 2) if f["uv"][1] else np.zeros((len(v), 2)); u2 = part(f["uv2"], np.float32, 2) if f["uv2"][1] else np.zeros((len(v), 2)); co = part(f["c"], np.float32, 4) if f["c"][1] else np.ones((len(v), 4)); ix = part(f["ix"], np.int32, 1).reshape(-1, 3)[:, ::-1]; flip = lambda a: a[:, [0, 2, 1]] * [1, -1, 1]
        o = bpy.data.objects.new("face_" + str(kind), kit._mesh("face", flip(v), uv.astype(float), u2[:, 0].astype(float), co.astype(float), ix, np.zeros(len(ix)), [looks[key]], None if n is None else flip(n))); me = o.data
        if f["of"].startswith("model:"): models[f["of"][6:]] = me; bpy.data.objects.remove(o); continue
        S.collection.objects.link(o); a = f["at"]; o.matrix_world = AXES @ Matrix((a[0:4], a[4:8], a[8:12], (0, 0, 0, 1))) @ AXES.inverted(); o.color = (1, 1, 1, .5)
        if kind == "town_glass": o.visible_shadow = False
    # The models of the kit, thousands of them.
    # Far away the ground is coarser than the height a tree was planted at: plants and stones come down onto what is really there.
    from mathutils.bvhtree import BVHTree; soil = [(o.matrix_world, o.data) for o in S.objects if o.name.startswith("face_town_ground")]; vs, fs = [], []
    for m, me in soil: k = len(vs); vs += [m @ v.co for v in me.vertices]; fs += [[i + k for i in f.vertices] for f in me.polygons]
    soil = BVHTree.FromPolygons(vs, fs) if fs else None; grown = ("acacia", "palm", "cypress", "pine", "shrub", "tree_a", "tree_b", "tree_c", "tree_d"); snows = min([f["look"].get("snow_line", 1e6) for f in d["faces"]] or [1e6])
    count = 0
    for what, rows in d["things"].items():
        if what not in kit._kit() and what not in models: print("no model", what); continue
        me = models.get(what) or kit.model(what); size = max(Vector(v.co).length for v in me.vertices)
        for q in rows:
            m = AXES @ Matrix((q[0:4], q[4:8], q[8:12], (0, 0, 0, 1))) @ AXES.inverted(); p = m.translation; r = size * m.median_scale; far = (p - eye).length
            # Whoever is neither seen nor near enough to throw a shadow into the picture stays at home.
            if r / max(far, 1) < .0011 or not seen(p, r) and far > r * 3 + 260: continue
            if what in grown and what != "pine" and p.z > max(snows, 0) + 60: continue      # nothing but pines stands in the snow
            if soil and (what in grown or what[:5] == "rock_" and what[5:] in "abcd"):
                low = soil.ray_cast(p + Vector((0, 0, 400)), Vector((0, 0, -1)))[0]
                if low and low.z < p.z - .2 and p.z - low.z < 120: m.translation.z = low.z - .1 * m.median_scale
            o = bpy.data.objects.new(what, me); S.collection.objects.link(o); o.matrix_world = m; o.color = (*lin(hx(q[12:15])), min(abs(q[15]) % 1, .98)); count += 1; kit.fires(o)
            if what == "lamp" and night and far < 420 and seen(p, 30): kit.point(p.x, p.y, p.z + 5.4 * m.median_scale, hx(l["Lamp"]), own.get("street", 420) * night, .2)
    for q in d["ships"]:
        a = q["yaw"]; kit.ship(q["kind"].lower(), B(q["at"]), B((-math.sin(a), 0, -math.cos(a))), q["length"], own.get("hull", "8d929c"), own.get("paint", "323a4a"), hx(l["Trim"]), .6)
    # Everybody who is out: near ones each for himself, far ones in a few kinds.
    many = 0
    for what, rows in d["people"].items():
        if what in own.get("without", ()): continue
        rows = np.array(rows, float).reshape(-1, 11); at = np.c_[rows[:, 0], -rows[:, 2], rows[:, 1]]; far = np.linalg.norm(at - np.array(eye), axis=1); person = what not in kit._kit() and what not in models; wide = 0 if person else max(Vector(v.co).length for v in (models.get(what) or kit.model(what)).vertices)      # nothing cut off flies through the corner of the picture
        for q, p, f in sorted(zip(rows, at, far), key=lambda k: k[2]):
            if f > (own.get("people", 420) if person else 3200) or f < (3 if person else max(own.get("clear", 26), wide * q[6] * own.get("small", 16))) or not seen(Vector(p), 2 if person else 14): continue
            yaw = math.degrees(math.atan2(q[3], q[5]))
            if person:
                stays = q[10] >= 16; pose = STANCE[int(q[10] % 16)]; pose = pose if stays or pose != "stands" else "walks"; near = f < 60; paint = hx(q[7:10]) if near else "".join("%02x" % (int(int(hx(q[7:10])[i:i + 2], 16) / 85 + .5) * 85) for i in (0, 2, 4)); folk.stand(what, *p, yaw, paint, pose, round((q[10] % 1) / .9, 1) if near else .3 if q[10] % 1 < .45 else .7, max(q[6], .5)); many += 1
            else: kit._made.setdefault(what, models.get(what)) if what in models else None; o = kit.put(what, *p, yaw, q[6], hx(q[7:10])); pitch = math.degrees(math.asin(max(-1, min(1, q[4])))); o.matrix_world = o.matrix_world @ Matrix.Rotation(math.radians(-pitch), 4, "X"); count += 1
    print(f"{count} models, {many} people")
    # Smoke of the works, the tallest first.
    for q in sorted(d["smokes"], key=lambda q: -q[0] * q[8] / (B(q[1:4]) - eye).length)[:own.get("smokes", 0 if airless else 5)]:
        if seen(B(q[1:4]), 40) and (B(q[1:4]) - eye).length > own.get("smokeless", 150): p = B(q[1:4]); kit.smoke(p.x, p.y, p.z, q[0] * 9, q[8] * 1.2, .16 / max(q[0], 1) * q[7] * own.get("smoke", 1), hx(q[4:7]), int(p.x) % 17, (.45, .15), 1.5, ("ff8030", .4) if q[7] > 1 else None, plume=.8)
    for q in d["lamps"]: p = B((q["at"][3], q["at"][7], q["at"][11])); kit.point(p.x, p.y, p.z, hx(q["tint"]), q["power"] * q["range"] ** 2 * own.get("inner", 1.2), .5)
    if "extra" in own: globals()[own["extra"]](eye, way, right, night)
    # Air, sky and the light of the hour.
    S.view_settings.exposure = own.get("ev", 0); S.view_settings.look = "AgX - " + own.get("look", "Medium High Contrast")
    sun = B(g["sun_at"]).normalized(); turn = math.atan2(way.x, way.y) + math.radians(own.get("side", 0)); sun = Vector((math.sin(turn) * math.hypot(sun.x, sun.y), math.cos(turn) * math.hypot(sun.x, sun.y), sun.z)) if "side" in own else sun; low = hx(g["sky_low"]); power = g["sun_power"]; under = l["Under"]; tint = hx(g["sun_tint"])
    if under: w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (*lin(low), 1); b.inputs[1].default_value = own.get("sky", .5)
    else: heaven(g, l, sun, own, airless)
    if not under:
        # In the game nothing far away throws a shadow. Here a ridge at the edge of the city does, so where the sun is needed it may stand a little higher than its picture in the sky (rise).
        if power > .02: up_ = math.tan(math.radians(own.get("rise", 5))) * math.hypot(sun.x, sun.y); way_ = Vector((sun.x, sun.y, max(sun.z, up_))).normalized(); light(-way_, tint, own.get("sun", 6.5) * power, max(l["SunSize"], .6))
        if night > .5: b = d["bodies"][0]["at"] if d["bodies"] else (.5, .7, .5); light(-Vector((B(b).x * .4 + .5, B(b).y * .4 - .6, .8)).normalized(), "9db8e8", own.get("moon", .35) * night, 2)
    for b in ([] if under else d["bodies"]): world(b, sun, l, night, airless, own)
    if "sea" in own: cloudsea(*own["sea"][:3], "f6efe8", low)
    if not airless:
        # The haze of the distance comes from make_footage.py (grade.json: air), which costs nothing. Real air is only for where beams of light should be seen: over a whole city it eats the low sun.
        reach = max(d["r"] * 3, 3000); dens = own.get("air", .25 if under else 0) * 1.1 / min(g["sight"], 14000)
        if dens: haze("air", dens, "ffffff", (-reach, reach, -reach, reach, (d["water"] if d["water"] > -900 else -260) - 3, 700), .45)
        if g["mist"]: haze("air_mist", own.get("mist", 1) * g["mist"] / 1500, "ffffff", (-reach + 5, reach - 5, -reach + 5, reach - 5, (d["water"] if d["water"] > -900 else -250) - 2, g["mist_top"]), .4)
def ahead(eye, way, right, far, side, high): p = eye + Vector((way.x, way.y, 0)).normalized() * far + right * side; return Vector((p.x, p.y, high))
def siege(eye, way, right, night):
    """A war comes over the city: ships that hang low, streets that burn, and fire from the ground."""
    import random; d = random.Random(4); at = lambda f, s, h: ahead(eye, way, right, f, s, h); turn = lambda a, b, c: right * a + Vector((way.x, way.y, 0)) * b + Vector((0, 0, c))
    for f, s, w, h in ((900, -330, 40, 60), (980, -196, 26, 44), (1120, -118, 34, 60), (860, 86, 24, 40), (1050, 196, 36, 60), (930, 330, 44, 70), (1500, 30, 60, 90)): p = at(f, s, 14); __main__.flame(p.x, p.y, p.z, w, h, int(f + s), 1.6); kit.smoke(p.x, p.y, p.z + h * .3, w * 2.6, w * 9, 2.0 / w, "2c2624", int(f) % 23, (.42, .05), 1.95, ("ff6a20", .05), plume=.72); q = p - way * 22; kit.point(q.x, q.y, h * .6, "ff7a30", 90000 * w / 30, 6)
    for name, f, s, h, a, b, long, roll in (("dreadnought", 1500, -360, 520, 1, -.25, 640, -8), ("torchship", 2100, 420, 610, -1, -.2, 460, 6), ("destroyer", 900, 250, 300, -.8, -.5, 140, 14), ("destroyer", 1000, -60, 390, .8, -.6, 140, -12)): kit.ship(name, at(f, s, h), turn(a, b, -.03), long, "4a4f58", "7a1c1c", "d0a040", 1, roll=roll)
    for k in range(9): p = at(d.uniform(380, 900), d.uniform(-300, 300), d.uniform(110, 260)); kit.ship("ripwing", p, turn(d.uniform(-1, 1), d.uniform(-1, -.2), d.uniform(-.2, .1)), 14, "4a4f58", "7a1c1c", "d0a040", 1, roll=d.uniform(-40, 40))
    for k in range(26): p = at(d.uniform(800, 1700), d.uniform(-520, 520), d.uniform(120, 460)); kit.comet(p, turn(d.uniform(-.16, .22), 0, -1), d.uniform(70, 130), 1.7, "ffb060", 26)
    for k in range(11):
        p = at(d.uniform(760, 1200), d.uniform(-380, 380), 30); u = turn(d.uniform(-.35, .35), d.uniform(0, .3), 1).normalized()
        for q in range(6): kit.comet(p + u * (q * 52 + d.uniform(0, 14)), u, 20, .62, "ffd9a0", 34, "tracer")
    for k in range(9): p = at(d.uniform(900, 1300), d.uniform(-420, 420), d.uniform(210, 430)); r = d.uniform(9, 16); kit.blast(p.x, p.y, p.z, r * 1.7, k + 3, .10 if k % 3 == 0 else 0)  # a ragged ball: a short column of smoke looks like a tin
def storm(eye, way, right, night):
    """Rain that the wind drives past the camera, and a bolt behind the city."""
    import random, events; d = random.Random(7); s = Skin("raindrop"); s.n.remove(s.b); e = s.n.new("ShaderNodeEmission"); e.inputs[0].default_value = (.55, .66, .78, 1); e.inputs[1].default_value = .30; t = s.n.new("ShaderNodeBsdfTransparent"); m = s.n.new("ShaderNodeMixShader"); m.inputs[0].default_value = .34; s.t.links.new(t.outputs[0], m.inputs[1]); s.t.links.new(e.outputs[0], m.inputs[2]); s.t.links.new(m.outputs[0], s.n["Material Output"].inputs[0]); v, f = [], []; flat = Vector((way.x, way.y, 0)).normalized()
    for k in range(5200): z = 3 + 90 * d.random() ** 1.5; p = eye + flat * z + right * d.uniform(-.75, .75) * z + Vector((0, 0, d.uniform(-.46, .46) * z)); u = (right * .42 + Vector((0, 0, -1)) + flat * d.uniform(-.05, .05)).normalized() * d.uniform(.5, 1.3); w = right * (.0016 + z * .00016); i = len(v); v += [p - w, p + w, p + u + w * .4, p + u - w * .4]; f.append((i, i + 1, i + 2, i + 3))
    me = bpy.data.meshes.new("rain"); me.from_pydata(v, [], f); me.materials.append(s.m); o = bpy.data.objects.new("air_rain", me); S.collection.objects.link(o); shy(o)
    hot = __main__.plain("bolt", "dfe8ff", 1, 0, 60); top = ahead(eye, way, right, 4200, -1100, 2900); p = top
    def run(p, to, r, steps):
        for i in range(steps): q = p.lerp(to, 1 / (steps - i)) + (right * d.uniform(-1, 1) + Vector((0, 0, d.uniform(-.4, .4)))) * (to - p).length * .10 * (i < steps - 1); events.lathe_between(p, q, r, hot, r * .85, 6); p = q; r *= .95; (run(p, p + right * d.uniform(-260, 260) + Vector((0, 0, -d.uniform(160, 420))), r * .45, 5) if d.random() < .3 and steps > 8 else None)
    run(top, ahead(eye, way, right, 4200, -640, 0), 5.0, 14); kit.point(*ahead(eye, way, right, 4000, -760, 700), "b8c8ff", 9e8, 60)
def needles(eye, way, right, night):
    """Phobos from near: between the towers that the game built stand many more, so that nobody sees the plates of the moon under them."""
    from mathutils.kdtree import KDTree; there = [o.matrix_world.translation.copy() for o in S.objects if o.type == "MESH" and not o.name.startswith("face_")]; tree = KDTree(len(there)); [tree.insert(p, i) for i, p in enumerate(there)]; tree.balance()
    heart = Vector((0, 0, -554)); n = 5200; low = ("containers", "stacks", "refinery", "block_c", "block_d", "station_module", "tenement_a"); tall = ("needle_c", "needle_d", "tower_e", "tower_b", "needle_a", "tenement_a"); count = 0
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; a = i * 2.399963; up = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)); p = heart + up * 630
        if z > .80 or (eye - p).dot(up) < -120 or tree.find(p)[2] < 17: continue
        d = (i * .754877) % 1; e = (i * .569840) % 1; high = d > .80; what = (tall if high else low)[int(e * (len(tall) if high else len(low)))]; size = (.42 + .5 * e) if high else (.38 + .42 * d); turn = up.to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(a * 3, 4, "Z")
        o = bpy.data.objects.new(what, kit.model(what)); S.collection.objects.link(o); o.matrix_world = Matrix.Translation(p - up * 2) @ turn @ Matrix.Scale(size, 4); q = .62 + .36 * e; o.color = (q, q * .97, q * .93, .1 + .8 * d); kit.fires(o); count += 1
    print(count, "more on the moon")
def forge(eye, way, right, night):
    """The light of the furnaces lies on the lake: over each river of fire hangs glowing steam."""
    for k, o in enumerate([o for o in S.objects if o.name.split(".")[0] == "furnace"]):
        m = o.matrix_world; a, b = m @ Vector((-10, -52, 0)), m @ Vector((-10, -84, 0)); kit.point(a.x, a.y, 14, "ff5a1e", 3e4, 4); kit.point(b.x, b.y, 10, "ff5a1e", 2.6e5, 5); kit.smoke(b.x, b.y, .4, 50, 74, .045, "c08070", k + 2, (.3, 0), 1.3, ("ff4a14", .55), plume=.5)
def lotus(eye, way, right, night):
    """From so near one sees that the arch under the bridge ends before the tower of the opera: here it goes on to the wall."""
    import events; operas = [o.matrix_world.translation for o in S.objects if o.name.split(".")[0] == "sky_opera"]
    for o in [o for o in S.objects if o.name.split(".")[0] == "skyway"]:
        m = o.matrix_world; e = min((-1, 1), key=lambda e: min((m @ Vector((e * 100, 0, 0)) - q).length for q in operas)); events.lathe_between(m @ Vector((e * 99, 0, -23.7)), m @ Vector((e * 134, 0, -38)), 1.6 * m.median_scale, __main__.steel, None, 8)
def launch(eye, way, right, night):
    """The clouds under a ship that has just left its pad, lit by its own fire."""
    import random; d = random.Random(2); x, y = 296.6, 343.9
    for k in range(15): a = k * 2.4; r = 16 + k * 7.5; w = 46 + k * 4.5; kit.smoke(x + math.cos(a) * r, y + math.sin(a) * r, -5, w, w * d.uniform(.62, .95), 3.0 / w, "f0e6da", k + 1, (0, 0), 1.25, ("ff9a48", .10) if k < 5 else None)
    kit.smoke(x, y, 4, 26, 70, .10, "fff0e0", 40, (0, 0), 1.2, ("ffb060", .7)); kit.point(x, y, 62, "ffb060", 9e6, 7)
    # The game's flame is seven tubes that hide behind their glare: here it gets a soft one, hot at the engines.
    for o in [o for o in S.objects if o.name.startswith("face_town_wall") and len(o.data.vertices) == 272 and abs(o.location.x - x) < 1]: S.collection.objects.unlink(o)
    [kit.comet((x, y, 168.8 + up), (0, 0, 1), long, r, tint, power, name) for up, long, r, tint, power, name in ((6, 150, 24, "ff8a30", 1.3, "plume"), (4, 118, 13, "ffc070", 3.5, "jet"), (2, 80, 6.5, "ffe8c0", 8, "core"))]
def light(to, tint, power, size): d = bpy.data.lights.new("sun", "SUN"); d.color = lin(tint); d.energy = power; d.angle = math.radians(size); o = bpy.data.objects.new("sun", d); S.collection.objects.link(o); o.rotation_euler = Vector(to).to_track_quat("-Z", "Y").to_euler()
def cloudsea(bottom, top, density, tint, lift, wide=16000):
    """Clouds seen from above, out of which the towers of a city rise: thick below, torn on top."""
    s = Skin("cloudsea"); s.n.remove(s.b); x, y, z = s.split(s.place()); n = s.noise(s.vec(x, y, z * 1.6), .0011, 9, .5, rough=.58); m = s.noise(s.vec(x, y, 0), .00022, 3); h = (z - bottom) / (top - bottom); f = ((n - .5) * 2.4 + (m - .5) * 1.6 + 1 - h * 1.7).ramp(.0, .22) * density; v = s.n.new("ShaderNodeVolumePrincipled"); v.inputs["Color"].default_value = (*lin(tint), 1); v.inputs["Anisotropy"].default_value = .35; s.t.links.new(f.o, v.inputs["Density"]); v.inputs["Emission Color"].default_value = (*lin(lift), 1); s.t.links.new((f * .10).o, v.inputs["Emission Strength"]); s.t.links.new(v.outputs[0], s.n["Material Output"].inputs["Volume"])
    q = [(a, b, c) for a in (-wide, wide) for b in (-wide, wide) for c in (bottom, top)]; me = bpy.data.meshes.new("air_sea"); me.from_pydata(q, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); me.materials.append(s.m); o = bpy.data.objects.new("air_sea", me); S.collection.objects.link(o); S["scatter"] = 2
def haze(name, density, tint, q, aniso):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.remove(t.nodes["Principled BSDF"]); v = t.nodes.new("ShaderNodeVolumeScatter"); v.inputs["Color"].default_value = (*lin(tint), 1); v.inputs["Density"].default_value = density; v.inputs["Anisotropy"].default_value = aniso; t.links.new(v.outputs[0], t.nodes["Material Output"].inputs["Volume"]); a, b, c, e, f, h = q
    me = bpy.data.meshes.new(name); me.from_pydata([(x, y, z) for x in (a, b) for y in (c, e) for z in (f, h)], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); me.materials.append(m); o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
