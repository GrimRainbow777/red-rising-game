"""More of the news, rendered with Blender: what happens in streets, mines, camps and halls. society.py calls these functions and lends its tools (see there how to run it); kit.py brings the houses, vehicles and surfaces of the game's cities, folk.py the people."""
import math, random
import __main__; globals().update({k: v for k, v in vars(__main__).items() if not k.startswith("__")})
import kit
from kit import put, slab, block, ball, smoke, sky, point, Build, flat

def crowd(kinds, x0, x1, y0, y1, count, yaw, spread, poses, z=0, keep=None, look=None):
    """A loose grid, so that nobody stands inside somebody else. keep(x, y) says who may stay, look = a point that all of them face."""
    kinds, poses = kinds.split(), poses.split(); step = math.sqrt((x1 - x0) * (y1 - y0) / count); across, deep = max(1, int((x1 - x0) / step)), max(1, int((y1 - y0) / step))
    for j in range(deep):
        for i in range(across):
            x = x0 + (i + .5 + dice.uniform(-.31, .31) + .25 * (j % 2 * 2 - 1)) * (x1 - x0) / across; y = y0 + (j + .5 + dice.uniform(-.31, .31)) * (y1 - y0) / deep; kind = dice.choice(kinds); figures, paints = kit.RACK[kind]; f, p, w, q, own = dice.choice(figures.split()), dice.choice(paints.split()), dice.choice(poses), dice.uniform(-.5, .5) * spread, dice.randrange(1, 8) / 8
            if keep and not keep(x, y): continue
            a = yaw if look is None else math.degrees(math.atan2(look[0] - x, -(look[1] - y))); folk.stand(f, x, y, z(x, y) if callable(z) else z, a + q, p, w, own)
def crate(x, y, z, wide=.6, high=.36, yaw=0, tint="8a6238"):
    """An open box of boards."""
    wood = flat("wood", tint, .75, wear=.7, size=3); t = math.radians(yaw); out = []
    for a, b, sx, sy in ((0, -wide * .36, wide, .025), (0, wide * .36, wide, .025), (-wide / 2, 0, .025, wide * .72), (wide / 2, 0, .025, wide * .72)):
        for k in range(3): o = box(0, 0, high * (k + .5) / 3, sx, sy, high / 3 - .012, wood, .004); o.location = (x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t), z); o.rotation_euler = (0, 0, t)
    o = box(0, 0, .015, wide, wide * .72, .02, wood, 0); o.location = (x, y, z); o.rotation_euler = (0, 0, t)
def loaf(x, y, z, yaw, size=1, long=1.9):
    """A loaf of bread with cuts."""
    crust = flat("crust", "7e4a20", .66, wear=.6, bumps=.35, size=9); o = ball(x, y, z + .055 * size, .075 * size, crust, .74); o.scale = (.070 * size * long, .066 * size, .052 * size); o.rotation_euler = (0, 0, math.radians(yaw)); cut = flat("crumb", "e0b878", .8)
    for k in (-1, 0, 1): c = ball(x + math.cos(math.radians(yaw)) * k * .05 * size * long / 1.9, y + math.sin(math.radians(yaw)) * k * .05 * size * long / 1.9, z + .106 * size, .012 * size, cut, .6); c.scale = (.010 * size, .045 * size, .008 * size); c.rotation_euler = (0, 0, math.radians(yaw + 24))
def lantern(x, y, z, tint="ffb860", watts=30, size=.16, wire=None, glow=14):
    """A lamp in a frame of iron with a small roof. wire = how far up it hangs from."""
    iron = flat("iron", "22201e", .5, .8); glass = plain("lampglass", tint, 1, 0, glow); lathe(x, y, [(size * .42, z - size * .8), (size * .5, z), (size * .42, z + size * .8)], glass, 16); lathe(x, y, [(size * .75, z + size * .8), (size * .7, z + size * .95), (size * .1, z + size * 1.5)], iron, 16); lathe(x, y, [(size * .5, z - size * 1.0), (size * .62, z - size * .8)], iron, 16)
    for a in range(4): t = a * math.pi / 2 + .4; box(x + math.cos(t) * size * .56, y + math.sin(t) * size * .56, z, .012, .012, size * 1.7, iron, 0)
    if wire: box(x, y, (z + size * 1.5 + wire) / 2, .014, .014, wire - z - size * 1.5, iron, 0)
    if watts: point(x, y - size * 1.1, z, tint, watts, size * .5)
def awning(x0, x1, y0, y1, back, front, tint, posts=True, yaw=0, stripe=None):
    """A roof of cloth with some thickness, that sags between its poles and has an edge that hangs down. y0 is the front."""
    n, k = 24, 10; m = flat("awning" + tint, tint, .8, weave=1, wear=.3, through=.35); v = []; f = []; w = n + 1
    for j in range(k + 1):
        for i in range(w): u, t = i / n, j / k; v.append((x0 + (x1 - x0) * u, y0 + (y1 - y0) * t, front + (back - front) * t - .10 * math.sin(math.pi * t) * (1 + .3 * math.sin(u * 9)) - .05 * abs(math.sin(u * math.pi * 3)) * math.sin(math.pi * t)))
    f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(k) for i in range(n)]; o = solid("awning", v, f, m, True); s = o.modifiers.new("s", "SOLIDIFY"); s.thickness = .02
    e = [(x0 + (x1 - x0) * i / 60, y0 - .01 + .012 * math.sin(i * 1.3), front - q * (.22 + .05 * abs(math.sin(i * math.pi / 6)))) for q in (0, 1) for i in range(61)]; o = solid("hem", e, [(i, i + 1, 62 + i, 61 + i) for i in range(60)], flat("awning" + (stripe or tint), stripe or tint, .8, weave=1, wear=.3, through=.35), True); s = o.modifiers.new("s", "SOLIDIFY"); s.thickness = .012
    if posts:
        wood = flat("post", "3a2a1e", .7, wear=.6, size=2)
        for x in (x0 + .06, x1 - .06): lathe(x, y0 + .08, [(.045, 0), (.04, front)], wood, 10); lathe(x, y1 - .05, [(.045, 0), (.04, back)], wood, 10)

def relief():
    """Bread at every corner: a long table in a poor street, and those who wait for their turn."""
    kit.light(owner="a8741c", cloth="e9e4d8", charge="a8741c", dirt=1); slab(-60, 60, -10, 160, 0, "paving", "b0a494", .5)
    for i in range(4): put("tenement_a", -21, 20 + i * 36, 0, 90, 1, "9a7660"); put("tenement_c", 23, 26 + i * 44, 0, -90, 1, "a68a72")
    put("headframe", 8, 150, 0, 0, 1.2); put("stacks", -9, 175, 0, 0, 1.1); put("hauler", -7.5, 19, 0, 24, 1, "8a5a3c")
    # The table is boards on trestles, with a cloth in the colors of the House over its front.
    wood = flat("wood", "8a6238", .75, wear=.7, size=3); linen = flat("linen", "e4dcc8", .85, weave=1.4, wear=.12, through=.12)
    for k in range(4): box(1.0, 2.22 + k * .24, .82, 4.6, .225, .045, wood, .006)
    for e in (-1, 1): [box(1.0 + e * 1.85, 2.58 + d * .3, .4, .07, .07, .80, wood, .006) for d in (-1, 1)]; box(1.0 + e * 1.85, 2.58, .3, .05, .62, .06, wood, .005)
    cloth(-1.22, 2.085, 3.22, 2.085, .16, .852, 13, .035, linen); box(1.0, 2.32, .85, 4.46, .50, .012, linen, .004); o = box(1.0, 2.045, .30, 4.3, .012, .05, flat("trim", "a8741c", .4, .8), 0)
    for k, x in enumerate((-.75, .10, 2.55)): crate(x, 2.66, .85, .62, .24, dice.uniform(-6, 6)); [loaf(x + dice.uniform(-.17, .17), 2.66 + dice.uniform(-.10, .10), .90 + .07 * (q // 4), dice.uniform(-30, 30), 1.05) for q in range(13)]
    for k in range(9): loaf(1.0 + .27 * (k % 5) + dice.uniform(-.03, .03), 2.30 + .17 * (k // 5), .858, dice.uniform(60, 120), 1.15)
    for x, y, z in ((-2.0, 3.2, 0), (-2.05, 3.22, .42), (-2.0, 4.0, 0), (-2.75, 3.5, 0), (-2.0, 4.0, .42), (3.9, 3.1, 0)): crate(x, y, z, .8, .40, dice.uniform(-5, 5)); [loaf(x + dice.uniform(-.25, .25), y + dice.uniform(-.17, .17), z + .26 + .05 * (q % 3), dice.uniform(0, 180), 1.1) for q in range(14)] if z or x > 0 else None
    # Two give, and one of them holds out a loaf that somebody takes with both hands.
    give = folk.P(al=(.80, .04, .55, .16), ar=(.92, .02, .42, .14), sp=(.12, 0, 0, .16)); take = folk.P(al=(1.02, .04, .45, .12), ar=(.96, .04, .55, .12), sp=(.04, 0, 0, .02))
    folk.stand("brown_f", .62, 3.05, 0, 4, "8a7a62", give, .3); folk.stand("yellow_f", 2.2, 3.12, 0, -14, "e6dcae", "bears", .6); folk.stand("brown_m", -.55, 3.3, 0, 12, "6b4e35", "hands", .4); loaf(.66, 2.31, 1.03, 88, 1.0); loaf(2.12, 2.72, 1.13, 80, 1.2)
    folk.stand("red_woman", .70, 1.50, 0, 178, "8a4430", take, .2); folk.stand("child_m", 1.32, 1.35, 0, 196, "6f7f8a", folk.P(ar=(1.5, .05, .7, .1), sp=(-.04, 0, 0, -.18)), .8); folk.stand("red_man", 1.95, 1.05, 0, 205, "6a4a3a", "waits", .5); folk.stand("red_wife", 2.55, .72, 0, 200, "7d3a2c", "bears", .7); loaf(2.42, 1.0, 1.02, 60, 1.2)
    crowd("Red Red Child Brown", 2.9, 8, -.2, 7.5, 24, 235, 50, "waits talks stands", 0, lambda x, y: x > 3.0 + max(0, 3.4 - y) * .1 and not (2.6 < y < 3.8 and x < 4.6)); crowd("Red Brown Child Orange", -8, 13, 10, 36, 46, 0, 360, "waits talks walks bears", 0, lambda x, y: not (-6 < x < -.6 and y < 18))
    for e in (-1, 1): put("banner_small", e * 7.0 + 1, 13.5, 5.2, 0, .8)
    for e in (-1, 1): lathe(e * 7.0 + 1, 13.7, [(.07, 0), (.05, 5.9)], flat("iron", "22201e", .5, .8), 12); box(e * 7.0 + 1, 13.7, 5.5, 2.0, .06, .06, flat("iron", "22201e", .5, .8))
    k = (-.10, -.62, .62); sky("5f86b8", "e8d8c0", (-.5, .8, .3), "ffe2b4", .5, .5, "fff4e4", "98a0b0", .9); sun([-q for q in k], "ffe0b4", 4.6, .9); smoke(-9, 175, 66, 30, 60, .02, "b8b0a8", 3, (.3, 0)); air(.0016, "ffe8cc", (-60, 60, -8, 170, 0, 60)); eye((-1.75, -1.6, 1.62), (1.5, 4.4, 1.12), 50)

def heap(x, y, z, wide, deep, tint, r=.045, layers=3, seed=0):
    """Fruit piled up as a trader does it, one layer on the gaps of the other."""
    d = random.Random(seed); skins = [flat(f"fruit{tint}{k}", t, .42, wear=.35, size=6) for k, t in enumerate((tint, "%02x%02x%02x" % tuple(min(255, int(int(tint[i:i + 2], 16) * .8 + q)) for i, q in ((0, 44), (2, 34), (4, 8)))))]; nx, ny = max(1, int(wide / (2 * r))), max(1, int(deep / (2 * r)))
    for k in range(layers):
        for i in range(nx - k):
            for j in range(ny - k): ball(x + (i - (nx - k - 1) / 2) * 2 * r + d.uniform(-.1, .1) * r, y + (j - (ny - k - 1) / 2) * 2 * r + d.uniform(-.1, .1) * r, z + r + k * r * 1.45, r * d.uniform(.9, 1.04), d.choice(skins), d.uniform(.86, 1.02), 10)
def tray(x, y, z, wide, deep, tilt=.22):
    """A flat box that leans towards the buyer. Returns the height of a point on it."""
    wood = flat("wood", "8a6238", .75, wear=.7, size=3)
    for a, b, sx, sy in ((0, -deep / 2, wide, .02), (0, deep / 2, wide, .02), (-wide / 2, 0, .02, deep), (wide / 2, 0, .02, deep)): box(x + a, y + b, z + .07 + (b + deep / 2) * tilt, sx, sy, .14, wood, .003)
def stall(x, y, side, long, tint, stripe, goods, seller, seed):
    """A stand along a street that runs away from the camera. side -1 stands at the left and looks to the right."""
    d = random.Random(seed); wood = flat("stallwood", "5a3c26", .75, wear=.7, size=2); e = -side; front = x + e * .55
    # The counter: a frame with boards, and a cloth over the side that people see.
    for k in range(int(long / .22)): box(x, y - long / 2 + .11 + k * .22, .88, 1.1, .21, .04, wood, .004)
    for a in (-1, 1):
        for b in (-1, 1): box(x + a * .48, y + b * (long / 2 - .1), .43, .08, .08, .86, wood, .006)
    cloth(front + e * .012, y - long / 2, front + e * .012, y + long / 2, .10, .90, long * 2.6, .028, flat("skirt" + stripe, stripe, .85, weave=1.2, wear=.25, through=.1))
    n = max(2, int(long / .72))
    for k in range(n):
        q = y - long / 2 + (k + .5) * long / n; w = long / n * .88; kind = goods[(k + seed) % len(goods)]
        if kind[0] == "#": crate(x + e * .12, q, .90, .62, .14, 90); heap(x + e * .12, q, .915, w * .62, .52, kind[1:], .042 + .012 * d.random(), 3, seed + k)
        elif kind == "cloth":
            for i in range(5): o = lathe(0, 0, [(.0, 0), (.075, 0), (.08, .02), (.08, .90), (.075, .92), (.0, .92)], flat(f"bolt{i}{seed}", d.choice(("7a1f2a", "c08a3e", "2f5f6f", "4a3a6a", "d8cba8", "3a5a3a")), .7, weave=1.2, wear=.15), 20); o.rotation_euler = (0, math.pi / 2, 0); o.location = (x - .44, q - .28 + .165 * (i if i < 3 else i - 2.5), .985 + (.14 if i > 2 else 0))
        elif kind == "pots":
            for i in range(5): r = d.uniform(.07, .11); lathe(x + e * d.uniform(-.1, .36), q + (i - 2) * .15, [(r * .5, .90), (r, .90 + r * .9), (r * .9, .90 + r * 1.7), (r * .42, .90 + r * 2.2), (r * .55, .90 + r * 2.5), (r * .40, .90 + r * 2.5), (r * .3, .90 + r * 2)], flat(f"pot{i % 3}", ("8a4a2a", "2f5a6a", "b08a4a")[i % 3], .28, wear=.3), 28)
        elif kind == "sacks":
            for i in range(3): ball(x + e * (.18 - .22 * (i % 2)), q + (i - 1) * .25, 1.0, .15, flat("sack", "a08a62", .9, weave=2, wear=.3, bumps=.6), .9); ball(x + e * (.18 - .22 * (i % 2)), q + (i - 1) * .25, 1.085, .10, flat(f"spice{i}", ("b05a1a", "8a2a1a", "c0982a")[i], .95, bumps=.5, size=5), .55)
    # The roof of cloth on four poles, and lamps under its edge.
    m = flat("roof" + tint, tint, .8, weave=1, wear=.3, through=.30); m2 = flat("roof" + stripe, stripe, .8, weave=1, wear=.3, through=.30); x0, x1 = x - side * -.95, front + e * .75; N, K = 28, 10; v = [(x0 + (x1 - x0) * j / K, y - long / 2 - .1 + (long + .2) * i / N, 2.62 - .42 * j / K - .10 * math.sin(math.pi * j / K) - .03 * math.sin(i * .9) * math.sin(math.pi * j / K)) for j in range(K + 1) for i in range(N + 1)]
    for c, mat in enumerate((m, m2)): o = solid("awning", v, [(j * (N + 1) + i, j * (N + 1) + i + 1, (j + 1) * (N + 1) + i + 1, (j + 1) * (N + 1) + i) for j in range(K) for i in range(N) if i // 4 % 2 == c], mat, True); q = o.modifiers.new("s", "SOLIDIFY"); q.thickness = .018
    hem = [(x1 + e * .006 + .01 * math.sin(i * 1.1), y - long / 2 - .1 + (long + .2) * i / 84, 2.20 - k * (.17 + .05 * abs(math.sin(i * math.pi / 6)))) for k in (0, 1) for i in range(85)]
    for c, mat in enumerate((m, m2)): o = solid("hem", hem, [(i, i + 1, 86 + i, 85 + i) for i in range(84) if i // 12 % 2 == c], mat, True); q = o.modifiers.new("s", "SOLIDIFY"); q.thickness = .01
    for b in (-1, 1): lathe(x1 - e * .05, y + b * long / 2, [(.032, 0), (.028, 2.22)], wood, 10); lathe(x0 + e * .1, y + b * long / 2, [(.032, 0), (.028, 2.6)], wood, 10)
    for b in (-.28, .28): lantern(x1 - e * .28, y + b * long, 1.98, watts=95, size=.10, wire=2.24, glow=11)
    f, p = seller; folk.stand(f, x - e * .72, y + d.uniform(-.3, .3), 0, e * 90 + d.uniform(-20, 20), p, d.choice(("hands", "talks", "bears", "waits")), d.random())

def houses(rows):
    """Rows of (model, x, y, yaw, tint)."""
    for name, x, y, yaw, tint in rows: put(name, x, y, 0, yaw, 1, tint)
def strings(x0, x1, y, z, sag, tints, bulbs=None):
    """A line across the street with little flags, or with bulbs."""
    wire = flat("wire", "1a1816", .6); n = 26; P = lambda u: (x0 + (x1 - x0) * u, y, z - sag * 4 * u * (1 - u)); v, f = [], []
    for i in range(n + 1): a = P(i / n); v += [(a[0], a[1], a[2] - .008), (a[0], a[1], a[2] + .008)]
    solid("wire", v, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n)], wire)
    for i in range(n):
        a = P((i + .5) / n)
        if bulbs: ball(a[0], a[1], a[2] - .06, .035, bulbs, 1.2, 8)
        else: c = tints[i % len(tints)]; w = abs(x1 - x0) / n * .33; o = solid("flag", [(a[0] - w, a[1], a[2]), (a[0] + w, a[1], a[2]), (a[0] + w * .1, a[1] + .06, a[2] - .42)], [(0, 1, 2)], flat("bunt" + c, c, .8, weave=1, through=.4)); 

def market_1():
    """The night market of a rich town: two rows of stands under lamps, and the crowd between them."""
    kit.light(night=1, awake=.36, dirt=.9, wet=.55, power=.6); slab(-30, 30, -10, 150, 0, "paving", "8e8478", .5); fruit = ("#b8321e", "cloth", "#d08a1c", "pots", "#6f8a24", "sacks", "#8a1c2a")
    for i in range(4): put("tenement_c", -20.5, 24 + i * 45, 0, 90, 1, "a07a58"); put("tenement_a", 19.5, 17 + i * 35, 0, -90, 1, "8f7a66")
    put("tower_c", 6, 190, 0, 0, 1.1, "8a90a0"); put("spire_b", -26, 260, 0, 0, 1.3, "b0a890")
    for i in range(8):
        y = 4.6 + i * 4.3; stall(-3.35, y, -1, 3.7, ("8e2420", "c8892c", "2c5a5e", "7a2c4a")[i % 4], ("e2d2ac", "7a2018", "dcc89c", "c89a50")[i % 4], fruit[i % 3:] + fruit[:i % 3], (("brown_m", "8a6a48"), ("green_f", "5f7f4a"), ("silver_m", "54465c"), ("yellow_m", "c7a94c"))[i % 4], i)
        stall(3.35, y + .6, 1, 3.7, ("b87a26", "6e1f2c", "9c4a24", "2f4f6a")[i % 4], ("6d1a1a", "dcc694", "e6d8b8", "d8c08a")[i % 4], fruit[(i + 3) % 5:] + fruit[:(i + 3) % 5], (("orange_m", "8a5a34"), ("violet_f", "a24f8e"), ("copper_m", "9c6a44"), ("brown_f", "6b4e35"))[i % 4], i + 20)
    bulb = plain("bulb", "ffc070", 1, 0, 22)
    for i in range(7): strings(-9, 9, 9 + i * 6.5, 6.4 + .5 * (i % 2), .9, ("a02a22", "d8b050", "e8dcc0", "2f6a6a"), bulb if i % 2 else None)
    folk.stand("silver_f", -.55, 5.2, 0, 188, "8e99a8", "walks", .3); folk.stand("silver_m", .35, 5.35, 0, 176, "23272f", "walks", .6); folk.stand("child_f", 1.55, 4.1, 0, 120, "b89a5a", folk.P(ar=(1.5, .1, .4, 0), sp=(-.02, 0, .2, -.15)), .3); folk.stand("copper_f", 2.05, 4.35, 0, 110, "6d3b22", "hands", .5)
    crowd("Silver Copper Violet Green Brown Orange Yellow Pink Child", -2.0, 2.0, 7, 52, 74, 180, 330, "walks walks talks waits hands", 0); crowd("Silver Copper Green Brown", -2.3, -1.7, 3, 40, 14, 90, 40, "hands talks waits"); crowd("Silver Violet Pink Brown", 1.8, 2.4, 6, 40, 13, -90, 40, "hands talks waits")
    for x, y in ((-3.6, 11), (3.8, 19), (-3.4, 27)): smoke(x, y, 2.6, 2.6, 6, .16, "c8b8a8", y, (.25, 0))
    for i in range(4): area((0, 10 + i * 12, 6), (0, 10 + i * 12, 0), 6, 6, "ffc48a", 750)
    sky("0a1430", "3a3048", None, clouds=.5, cloud="4a4460", shade="10162c", power=.5, stars=1); air(.004, "ffd8b0", (-30, 30, -6, 120, 0, 40)); eye((-.35, -1.0, 1.68), (.15, 12, 2.15), 56)

def market_2():
    """The arcade where the Silvers trade: shop windows on two floors under a roof of glass, by evening."""
    white = marble("white", "e6dfd2", "d8cfc0", "8f8473", .4, .2, .4); floor = marble("floor", "d9d0c0", "c4b8a4", "6e6353", .30, .07, .5, 2.4); dark = marble("dark", "2c2a2c", "201e20", "a08a60", .3, .10, .5); glass = plain("glass", "dce8f0", .05); glass.node_tree.nodes["Principled BSDF"].inputs["Transmission Weight"].default_value = 1; glass.node_tree.nodes["Principled BSDF"].inputs["IOR"].default_value = 1.08
    box(0, 40, -.5, 30, 120, 1, floor, 0); [box(e * 1.9, 40, .004, .5, 120, .008, dark, 0) for e in (-1, 1)]; W = 5.4; n = 13; step = 5.0; goods = ("7a1f2a", "c08a3e", "2f5f6f", "4a3a6a", "d8cba8", "3a5a3a", "a8b4c0")
    for e in (-1, 1):
        for i in range(n):
            y = 1 + i * step; column(e * W, y, 5.0, .27, white, gold)
            for f, z in enumerate((0, 5.6)):
                X = e * (W + 1.3); box(X + e * .2, y, z + 2.5, .5, 1.1, 5.0, white, .03); m = y + step / 2; back = e * (W + 3.6); d = random.Random(i * 7 + f + (e > 0) * 50); room_ = flat(f"room{d.randrange(4)}", d.choice(("caa070", "b88a5c", "d8b888", "a88c78")), .8); box(back, m, z + 2.5, .2, 4.4, 5, room_, 0); [box(e * (W + 2.6), m + k * 2.0, z + 2.5, 2.2, .1, 5, room_, 0) for k in (-1, 1)]; box(e * (W + 2.6), m, z + 4.7, 2.2, 4.2, .1, room_, 0); box(e * (W + 2.6), m, z + .1, 2.2, 4.2, .2, dark, 0)
                box(X, m, z + 2.3, .02, 3.9, 4.0, glass, 0); box(X, m, z + 4.45, .30, 4.0, .5, dark, .02); o = box(X - e * .16, m, z + 4.45, .02, 2.2, .20, plain("sign", "ffd9a0", 1, 0, 2.6), 0); [box(X, m + k * 1.95, z + 2.2, .10, .08, 4.4, gold, .01) for k in (-1, 0, 1)]
                area((e * (W + 2.2), m, z + 4.5), (e * (W + 2.4), m, z), 1.6, 3.4, "ffdca8", 520 if f == 0 else 300); kind = d.randrange(3)
                for k in range(4):
                    q = m - 1.4 + k * .93
                    if kind == 0: lathe(e * (W + 2.3), q, [(.12, z + .2), (.05, z + .3), (.04, z + 1.25), (.20, z + 1.45), (.17, z + 1.75), (.23, z + 2.05), (.08, z + 2.2)], flat("dress" + (t := d.choice(goods)), t, .5, weave=1, wear=.1), 24)
                    elif kind == 1: box(e * (W + 2.3), q, z + .75, .5, .55, 1.1, dark, .02); lathe(e * (W + 2.3), q, [(.05, z + 1.3), (.15, z + 1.42), (.17, z + 1.62), (.07, z + 1.82), (.09, z + 1.95)], flat("vase" + (t := d.choice(goods)), t, .15), 28)
                    else: [box(e * (W + 3.2), q, z + 1.0 + h * .7, .4, .8, .04, gold, .005) for h in range(4)]; [ball(e * (W + 3.15), q + d.uniform(-.3, .3), z + 1.13 + h * .7, .11, flat("thing" + (t := d.choice(goods)), t, .25), 1, 10) for h in range(4)]
        box(e * W, 31, 5.3, 1.3, 66, .6, white, .04); box(e * (W + .2), 31, 11.3, 1.6, 66, 1.0, white, .05); box(e * (W - .72), 31, 5.35, .08, 66, .12, gold, .01); box(e * (W + 2), 31, 5.55, 4, 66, .1, white, 0); [box(e * (W - .55), y, 6.1, .05, .05, 1.0, gold, 0) for y in [1 + .5 * k for k in range(126)]]; box(e * (W - .55), 31, 6.62, .10, 63, .08, gold, .02)
        for i in range(n): column(e * W, 1 + i * step, 5.2, .24, white, gold, 5.6)
    # The roof: ribs of iron in a half circle, and glass between them.
    iron = flat("iron", "3a3430", .4, .7)
    for i in range(27): y = 1 + i * 2.5; solid("rib", [(r * math.sin(a), y + s, 11.8 + r * .82 * math.cos(a)) for a in [math.pi * (k / 32 - .5) for k in range(33)] for r in (5.7, 5.95) for s in (-.05, .05)], [f for k in range(32) for f in ((4 * k, 4 * k + 4, 4 * k + 5, 4 * k + 1), (4 * k + 2, 4 * k + 3, 4 * k + 7, 4 * k + 6), (4 * k, 4 * k + 2, 4 * k + 6, 4 * k + 4), (4 * k + 1, 4 * k + 5, 4 * k + 7, 4 * k + 3))], iron)
    for k in range(1, 12): a = math.pi * (k / 12 - .5); box(5.85 * math.sin(a), 33, 11.8 + 5.85 * .82 * math.cos(a), .07, 66, .07, iron, 0)
    for i in range(6): y = 8 + i * 10; lathe(0, y, [(.02, 8.6), (.5, 8.9), (.62, 9.3), (.5, 9.7), (.05, 9.9)], plain("globe", "ffe0b0", 1, 0, 9), 32); lathe(0, y, [(.66, 9.24), (.70, 9.3), (.66, 9.36)], gold, 48); box(0, y, 13.2, .03, .03, 6.6, iron, 0); point(0, y, 8.4, "ffe2b8", 1900, .5)
    for e in (-1, 1): put("banner_small", e * 3.3, 26, 11.2, 0, 1); 
    folk.stand("silver_m", -1.25, 7.4, 0, 60, "3d4a5c", "talks", .3); folk.stand("copper_m", -.35, 7.7, 0, -70, "8a4d2c", "waits", .6); folk.stand("silver_f", 1.7, 6.6, 0, 172, "b9c0ca", "walks", .4); folk.stand("pink_f", 2.35, 7.1, 0, 176, "d995a6", "bears", .5); folk.stand("silver_f", -3.6, 9.5, 0, 90, "54465c", "hands", .7)
    crowd("Silver Silver Copper Pink Violet White Gold", -4.2, 4.2, 10, 60, 62, 0, 360, "talks waits walks walks hands"); crowd("Silver Pink Violet", -6.3, -5.9, 8, 50, 9, 90, 60, "waits talks", 5.6); crowd("Silver Pink Violet", 5.9, 6.3, 12, 50, 8, -90, 60, "waits talks", 5.6)
    sky("1c2c58", "c07a5a", (0, 1, .12), "ffb070", .8, .4, "c08878", "303858", .8); box(0, 68, 6, 11, .3, 12, white, 0); air(.004, "ffe6c8", (-6, 6, -4, 66, 0, 16)); eye((.55, -3.4, 1.62), (-.15, 20, 3.0), 58)

def ceremony():
    """A White sets the laurel on somebody who kneels, on the steps before the columns, in the light of the morning."""
    white = marble("white", "f0ebe0", "e2dacb", "a3957f", .45, .24, .38); floor = marble("floor", "e6dfd2", "d6ccba", "93866f", .3, .16, .45, 2.6); kit.light(owner="d8a83c", cloth="7d1d20", charge="e0b450")
    box(0, 30, -.5, 90, 110, 1, floor, 0); steps(9, 6.0, 34, 24, .17, .46, white, gold); top = 1.53
    for i in range(8): column((i - 3.5) * 5.6 + (1.0 if i > 3 else -1.0), 16.5, 13.5, .80, white, gold, top)
    box(0, 16.5, top + 14.6, 36, 3.4, 2.2, white, .05); box(0, 14.75, top + 14.0, 36.4, .3, .5, gold, .03); box(0, 26, top + 7, 40, .6, 16, white, 0); emblem(0, 25.6, top + 6.3, 3.3, .4, gold, gold, gold, gold)
    for e in (-1, 1): lathe(e * 5.2, 11.2, [(.5, top), (.45, top + .1), (.12, top + .4), (.10, top + 1.5), (.6, top + 1.85), (.68, top + 2.0), (.5, top + 1.95), (.2, top + 1.8)], gold); flame(e * 5.2, 11.2, top + 1.9, 1.1, 1.5, 3 + e, .7)
    crown = folk.P(al=(1.02, .02, .42, .30), ar=(1.02, .02, .42, .30), sp=(.16, 0, 0, .30)); folk.stand("white_f", -.66, 10.9, top, 84, "f1ede2", crown, .22); folk.stand("gold_officer_f", .32, 10.85, top, -86, "1a1a20", "kneels", .4); laurel(.16, 10.86, top + 1.50, 1.12)
    for i in (-1, 0, 1): folk.stand("white_f" if i else "white_m", i * 2.4 + .2, 13.2, top, 0, "e4ddcc", "bears", .5 + .1 * i); lathe(i * 2.4 + .2, 12.86, [(.30, top + 1.13), (.33, top + 1.17), (.31, top + 1.15)], gold, 32)
    for e in (-1, 1):
        for j in range(5): folk.stand("palace_guard", e * (3.4 + j * 1.25), 11.4 + j * .5, top, -e * 24, "2a2a34", "halberd", .3 + .1 * j); halberd(e * (3.4 + j * 1.25), 11.4 + j * .5, top, -e * 24)
    crowd("Gold Gold Silver White", -11, -1.7, -.6, 5.2, 38, 184, 40, "waits stands talks waits", 0, look=(0, 11)); crowd("Gold Gold Silver Violet", 1.9, 11, -.6, 5.2, 38, 176, 40, "waits stands talks waits", 0, look=(0, 11))
    petals(260, (-7, 7), (0, 13), (.2, 7), "a81c28"); k = (.62, -.42, .52); sky("4a78b4", "f0dcc0", (.5, .6, .3), "ffe6c0", .6, .5, "fff6ea", "a8b0c4", .8); sun([-q for q in k], "ffdcae", 4.6, .7); area((-9, 4, 9), (0, 11, 3), 8, 6, "dfe8ff", 700); air(.002, "fff0dc", (-40, 40, -8, 60, 0, 30)); eye((-1.5, -2.6, 2.35), (.25, 12.2, 4.0), 47)

def laurel(x, y, z, size=1):
    """A wreath of golden leaves, for the head of whoever kneels below it."""
    leaf = plain("laurel", "e0ae48", .26, 1); v, f = [], []
    for i in range(52):
        side = i % 2 * 2 - 1; a = side * (1 - (i // 2 + .5) / 26) * math.pi * .92; on = lambda b, h: Vector((math.cos(b) * .122, math.sin(b) * .104, h)); at = on(a, .012 * math.sin(i * 2.4)); ahead = (on(a - side * .1, 0) - on(a, 0)).normalized(); o = Vector((at.x, at.y, 0)).normalized()
        for k in (-1, 1): way = (ahead * .8 + Vector((0, 0, .62 * k)) + o * .35).normalized(); wide = way.cross(o).normalized() * .012; tip = at + way * .058; mid = at + way * .026 + o * .009; n = len(v); v += [at, mid + wide, tip, mid - wide, mid + o * .004]; f += [(n, n + 1, n + 4), (n + 1, n + 2, n + 4), (n + 2, n + 3, n + 4), (n + 3, n, n + 4)]
    o = solid("laurel", v, f, leaf); o.location = (x, y, z); o.scale = (size,) * 3; return o
def halberd(x, y, z, yaw, size=1):
    """A long weapon in the right hand of somebody who stands with the pose of that name."""
    t = math.radians(yaw); a, b = -.36, -.12; X, Y = x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t); wood = flat("shaft", "2a2420", .5, wear=.3); lathe(X, Y, [(.018, z), (.018, z + 2.5)], wood, 10); lathe(X, Y, [(.026, z + 2.42), (.022, z + 2.55), (.045, z + 2.62), (.001, z + 3.05)], steel, 8); o = prism([(0, .02), (.26, -.12), (.30, .10), (.24, .26), (0, .14)], -.008, .008, steel, .003); o.location = (X, Y, z + 2.45); o.rotation_euler = (0, 0, t)
def petals(n, xs, ys, zs, tint, size=.03):
    v, f = [], []
    for _ in range(n):
        c = Vector((dice.uniform(*xs), dice.uniform(*ys), dice.uniform(*zs))); a = Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 1))).normalized(); b = a.cross(Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 1)))).normalized(); r = size * dice.uniform(.7, 1.3); k = len(v); up = a.cross(b) * r * .35; v += [c - a * r, c - a * r * .3 - b * r * .7 + up, c + a * r * .8 - b * r * .5, c + a * r * .8 + b * r * .5, c - a * r * .3 + b * r * .7 + up]; f.append(tuple(range(k, k + 5)))
    return solid("petals", v, f, flat("petal" + tint, tint, .5, through=.35), True)

def reform():
    """The new law stands on a stone in front of a great hall, a Copper reads it out, and those it is about listen."""
    white = marble("white", "eee8dc", "e0d8c8", "9c8e78", .45, .24, .4); floor = marble("floor", "ddd5c6", "cfc5b2", "8c7f68", .3, .16, .45, 2.6); stone = marble("stone", "e8e0d0", "dcd2be", "a8987c", .8, .3, .35); cut = flat("cut", "5a4632", .8); kit.light(owner="d8a83c", cloth="e9e4d8", charge="a8741c")
    box(0, 40, -.5, 120, 130, 1, floor, 0); steps(4, 7.4, 13, 9, .28, .8, white, gold); top = 1.12
    prism([(-2.3, top), (2.3, top), (2.3, top + 7.4), (1.5, top + 8.3), (0, top + 8.6), (-1.5, top + 8.3), (-2.3, top + 7.4)], 12.2, 13.1, stone, .06); box(0, 12.65, top + .3, 5.4, 1.6, .6, white, .05); emblem(0, 12.2, top + 6.9, 1.15, .12, gold, gold, gold, gold)
    d = random.Random(3)
    for i in range(11):
        x = -1.85; z = top + 5.35 - i * .31; end = 1.85 if i % 5 != 4 else .3
        while x < end - .1: w = min(end - x, d.uniform(.14, .52)); box(x + w / 2, 12.195, z, w, .03, .10, cut, 0); x += w + .11
    for e in (-1, 1):
        for i in range(7): column(e * (9 + i * 1.3), 9 + i * 5.2, 13, .85, white, gold)
        a, b = (e * 9, 9), (e * 16.8, 40.2); o = box(0, 0, 0, 34, 3, 1.9, white, .05); o.location = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 13.9); o.rotation_euler = (0, 0, math.atan2(b[1] - a[1], b[0] - a[0])); lathe(e * 4.9, 11.2, [(.5, top), (.45, top + .1), (.12, top + .4), (.10, top + 1.5), (.6, top + 1.85), (.68, top + 2.0), (.5, top + 1.95), (.2, top + 1.8)], gold); flame(e * 4.9, 11.2, top + 1.9, 1.1, 1.5, 3 + e, .6)
    houses([("spire_c", -34, 190, 0, "c8bca8"), ("spire_a", 30, 230, 0, "c0b49c"), ("tower_c", -8, 260, 0, "a8b0bc"), ("spire_b", 62, 210, 0, "c8bca8"), ("tower_d", -78, 220, 0, "a8a090"), ("dome", 4, 170, 0, "d8d0c0"), ("palace_b", -60, 130, 0, "d8ccb8"), ("palace_b", 64, 130, 0, "d8ccb8")])
    read = folk.P(al=(.75, .04, 1.05, .30), ar=(1.25, .20, .55, .10), sp=(.02, 0, 0, .06)); folk.stand("copper_m", -.95, 10.6, top, 14, "6a4a2a", read, .3); scroll(-.85, 10.12, top + 1.18, 14); folk.stand("copper_f", 1.1, 10.9, top, -16, "5a4030", "hands", .6); folk.stand("white_m", 2.1, 11.2, top, -12, "f1ede2", "waits", .4); [(folk.stand("trooper", e * 5.6, 9.6, top * .6 - .1, e * -10, "4a4f56", "guards", .3)) for e in (-1, 1)]
    crowd("Red Red Copper Orange Brown Yellow Green Child Red", -7, 7, .4, 6.6, 58, 180, 40, "waits stands talks waits hands stands", 0, lambda x, y: abs(x + .3) > .45 + max(0, 2.4 - y) * .4, look=(0, 12)); crowd("Red Brown Orange Copper", -16, 16, 18, 40, 40, 0, 360, "talks walks waits")
    k = (-.55, -.50, .55); sky("4f7fbc", "efdcc0", (.6, .6, .3), "ffe6c0", .5, .55, "fff6ea", "a8b0c4", .8); sun([-q for q in k], "ffdcb0", 4.4, .7); air(.0022, "fff0dc", (-60, 60, -8, 240, 0, 60)); eye((-1.0, -1.7, 1.95), (.35, 11, 4.6), 53)
def scroll(x, y, z, yaw):
    """An open scroll between two hands."""
    paper = flat("paper", "e8dcba", .8, wear=.2, through=.3); rod = plain("rod", "c89a40", .3, 1); t = math.radians(yaw); v = [(-.17 + .34 * i / 8, .03 * math.sin(i / 8 * math.pi), h) for h in (-.18, .24) for i in range(9)]; o = solid("scroll", v, [(i, i + 1, 10 + i, 9 + i) for i in range(8)], paper, True); o.location = (x, y, z); o.rotation_euler = (-.5, 0, t)
    for e in (-1, 1): o = lathe(0, 0, [(.016, -.24), (.016, .30)], rod, 10); o.location = (x + e * .18 * math.cos(t), y + e * .18 * math.sin(t), z); o.rotation_euler = (-.5, 0, t)

def gallows():
    """A square at first light. The ropes hang empty, and nobody in the crowd says a word."""
    kit.light(night=.55, awake=.16, owner="a8741c", cloth="6a1a1a", charge="c89a40", wet=.75, dirt=1.2, power=.7); slab(-60, 60, -10, 160, 0, "paving", "7e7a78", .6); wood = flat("beam", "3c2a1c", .8, wear=.7, size=1.5, bumps=.3); rope = flat("rope", "9a8258", .9, weave=2); iron = flat("iron", "22201e", .5, .8)
    for i in range(38): box(-4.6 + i * .25, 13.5, 1.92, .238, 5.2, .07, wood, .006)
    for x in (-4.5, -1.5, 1.5, 4.5): [box(x, 13.5 + b * 2.4, .94, .2, .2, 1.88, wood, .01) for b in (-1, 0, 1)]; box(x, 13.5, 1.80, .16, 5.1, .18, wood, .01)
    for e in (-1, 1):
        o = box(0, 0, 0, 3.4, .10, .10, wood, .008); o.location = (e * 3.0, 11.05, .95); o.rotation_euler = (0, e * .58, 0); box(e * 3.9, 14.2, 4.2, .26, .26, 4.7, wood, .012); o = box(0, 0, 0, 1.9, .18, .18, wood, .01); o.location = (e * 3.25, 14.2, 5.82); o.rotation_euler = (0, e * .80, 0)
    box(0, 14.2, 6.55, 9.4, .28, .30, wood, .012)
    for i in range(8): box(-6.2 - i * .0, 13.6, .12 + i * .235, 1.2, .30, .05, wood, .005).location = (0, -1.3 + i * .32, 0)
    for k, x in enumerate((-2.7, -.9, .9, 2.7)):
        lean = .02 * (-1) ** k; v = [(x + lean * t * 3, 14.2, 6.42 - 1.62 * t) for t in [i / 10 for i in range(11)]]; [lathe_between(a, b, .017, rope) for a, b in zip(v, v[1:])]; end = v[-1]; loop_ = [(end[0] + .15 * math.sin(a) * (1 - .25 * math.cos(a)), 14.2, end[2] - .24 + .24 * math.cos(a)) for a in [math.tau * i / 24 for i in range(25)]]; [lathe_between(a, b, .016, rope) for a, b in zip(loop_, loop_[1:])]; lathe_between((end[0], 14.2, end[2] + .16), (end[0], 14.2, end[2] - .02), .034, rope)
    houses([("tenement_b", -31, 30, 60, "8a7260"), ("tenement_a", 33, 34, -62, "9a7660"), ("tenement_c", -36, 74, 90, "8a7a6a"), ("tenement_c", 38, 80, -90, "a68a72"), ("workshop_a", -9, 92, 0, "7a7068"), ("stacks", 22, 120, 0, "6a6460"), ("headframe", -22, 150, 0, "6a6460"), ("tenement_d", 6, 62, 0, "82705f")]); smoke(22, 120, 58, 26, 60, .05, "9a8c88", 3, (.35, 0))
    for e in (-1, 1): [folk.stand("trooper", e * (2.1 + j * 1.5), 10.2 - .1 * j, 0, e * 4, "2f333a", "guards", .2 + .2 * j) for j in range(4)]; lathe(e * 7.4, 12.6, [(.09, 0), (.06, 5.4)], iron, 12); lantern(e * 7.4, 12.5, 5.6, "ffb870", 420, .22)
    folk.stand("trooper", -3.4, 12.6, 1.955, 0, "2f333a", "guards", .5); folk.stand("trooper", 3.4, 12.6, 1.955, 0, "2f333a", "guards", .8); folk.stand("copper_m", .2, 12.2, 1.955, 4, "4a3020", "hands", .4); scroll(.18, 11.82, 3.05, 4)
    crowd("Red Red Red Brown Orange Child", -8, 8, .6, 7.9, 88, 180, 26, "stands waits stands hands", 0, look=(0, 14)); [put("banner_small", e * 6.1, 15.4, 7.6, 0, .9) for e in ()]
    sky("26324e", "c08466", (.12, 1, .06), "ff9a5a", 1.1, .75, "b8705a", "2c3046", .55, wide=.5); area((-7, -4, 9), (0, 12, 2), 9, 6, "9ab0dc", 900); area((0, 34, 16), (0, 10, 3), 30, 10, "ffb48a", 2600); air(.0045, "d8c8c8", (-60, 60, -8, 130, 0, 40), .4); eye((-.9, -2.0, 2.05), (.35, 13.5, 3.75), 48)
def lathe_between(a, b, r, mat, r1=None, n=8):
    """A round bar from one point to another."""
    a, b = Vector(a), Vector(b); d = b - a; u = d.orthogonal().normalized(); w = d.normalized().cross(u); v = [p + (u * math.cos(math.tau * i / n) + w * math.sin(math.tau * i / n)) * q for p, q in ((a, r), (b, r if r1 is None else r1)) for i in range(n)]; return solid("rod", v, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n)), tuple(range(n, 2 * n))], mat, True)

def raid():
    """Masks in the stores: tanks burn behind the wall, and people run off with sacks and boxes."""
    kit.light(night=1, awake=.12, dirt=1.2, wet=.8, owner="8a5a20", cloth="2a3044", power=.6); slab(-90, 90, -10, 160, 0, "concrete", "6a6460", .7); iron = flat("iron", "2a2826", .5, .7, wear=.4)
    houses([("refinery", 34, 92, 0, "6a6a70"), ("helium_tank", -21, 66, 0, "8a8f96"), ("helium_tank", 14, 74, 0, "8a8f96"), ("pipes", -4, 58, 0, "6a6a70"), ("pipes", 20, 58, 0, "6a6a70"), ("workshop_a", -46, 60, 55, "5a5a60"), ("workshop_c", 40, 46, -40, "6a6058"), ("stacks", -2, 128, 0, "5a5450")]); [put("fort_wall", i * 24, 108, 0, 0, 1, "5a5f66") for i in range(-3, 4)]
    # The gate of the store: two leaves of steel, one of them torn off.
    for e in (-1, 1): block(e * 8.2, 22, 0, 6.4, 1.2, 6.2, "concrete", "7a746c"); block(e * 5.3, 21.8, 0, .7, 1.5, 7.2, "armor", "5a5f66"); lathe(e * 5.3, 21.0, [(.1, 7.2), (.08, 7.9)], iron, 10); lantern(e * 5.3, 21.0, 8.1, "ff7a4a", 260, .2)
    block(0, 21.9, 6.5, 11.3, 1.0, .8, "armor", "5a5f66"); g = block(-3.2, 20.4, 0, 4.4, .18, 6.0, "corrugated", "6a4a3a", 38); g = block(0, 0, 0, 4.4, .18, 6.0, "corrugated", "6a4a3a"); g.location = (4.4, 17.6, .1); g.rotation_euler = (math.radians(88), 0, .7)
    put("hauler", 10.5, 15.5, 0, 38, .72, "5a3a2a")
    d = random.Random(5)
    for k in range(9): x, y = -19 + d.uniform(-7, 7), 63 + d.uniform(-3, 3); flame(x, y, 8 + d.uniform(0, 8), d.uniform(7, 12), d.uniform(10, 20), k, 2.6)
    for k in range(5): flame(12 + d.uniform(-4, 4), 70, 6 + d.uniform(0, 5), d.uniform(4, 7), d.uniform(6, 10), 20 + k, 2.2)
    smoke(-19, 66, 14, 34, 74, .09, "4a4240", 2, (.30, 0), 1.0, ("ff5a1a", .5)); smoke(13, 74, 12, 18, 50, .08, "4a4240", 7, (.25, 0), 1.0, ("ff5a1a", .35)); point(-17, 56, 17, "ff8a3a", 190000, 5); point(11, 62, 12, "ff8a3a", 52000, 3); area((-4, 52, 20), (0, 0, 0), 30, 16, "ff8a44", 30000)
    run_ = lambda q: folk.P(ll=(.75 - q, .35 + q, 0), lr=(-.45 + q, .95 - q * .5, .5), al=(.25, .30, 2.0, .9), ar=(.70 - q, .12, 1.25, .25), sp=(.20, -.08 + q * .2, 0, -.10), drop=.03); mask = "241c1a"
    for f, x, y, yaw, q, own, load in (("miner_m", -1.35, 6.2, 12, 0, .3, 1), ("red_man", .95, 7.6, -8, .9, .5, 2), ("red_woman", 1.75, 4.9, -14, .1, .9, 0), ("docker_m", -3.1, 9.4, 20, .8, .1, 1), ("miner_m", 3.6, 10.6, -14, .2, .7, 2), ("red_man", -.3, 12.6, 4, .7, .2, 1), ("docker_m", -4.8, 13.8, 26, .1, .6, 1)):
        folk.stand(f, x, y, 0, yaw, mask, run_(q), own); t = math.radians(yaw); up_ = lambda a, b: (x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t)); X, Y = up_(.21, .04)
        if load == 1: o = ball(X, Y, 1.50, .24, flat("sack", "8a7450", .9, weave=2, wear=.4, bumps=.7), .8, 20); o.rotation_euler = (.3, .5, t); o.scale = (.20, .33, .19)
        elif load == 2: X, Y = up_(.23, -.02); crate(X, Y, 1.42, .5, .30, yaw + 90, "6a4a2a")
    for x, y, a in ((-2.6, 4.4, 20), (1.7, 3.6, -30), (5.4, 6.8, 50), (-6.5, 8.6, 10)): crate(x, y, 0, .8, .42, a, "6a4a2a")
    for k in range(5): o = ball(-2.0 + .5 * k, 4.2 + .2 * (k % 2), .06, .06, flat("tin", "8a8f96", .3, .9), .8)
    folk.stand("red_man", 6.6, 13.6, 0, 60, mask, folk.P(al=(1.5, .3, .3, 0), ar=(1.6, .25, .35, 0), sp=(.1, 0, 0, 0)), .4); sparks(200, (-24, 4), (48, 60), (10, 36), "ffa050", 9, .09)
    area((-6, -4, 7), (0, 8, 1), 7, 5, "9ab4ec", 2600); sky("050814", "2a1a18", None, clouds=.5, cloud="5a3428", shade="0c0c14", power=.6, stars=.5); air(.0009, "ffb890", (-90, 90, -8, 130, 0, 70), .3); eye((-.35, -.8, 1.15), (-1.2, 14, 3.6), 54)
def sparks(n, xs, ys, zs, tint, power, size):
    """Sparks in the air, little lines that go up."""
    v, f = [], []
    for _ in range(n): c = Vector((dice.uniform(*xs), dice.uniform(*ys), dice.uniform(*zs))); a = Vector((dice.gauss(.3, .5), 0, dice.gauss(.8, .4))).normalized() * size * dice.uniform(.6, 3); b = Vector((a.z, 0, -a.x)).normalized() * size * .3 * dice.uniform(.5, 1.2); k = len(v); v += [c - a, c + b, c + a, c - b]; f.append((k, k + 1, k + 2, k + 3))
    return solid("sparks", v, f, plain("spark" + tint, tint, 1, 0, power))

# ------------------------------------------------------------ below the ground

def stone(name, dark, light, scale, deep, rough=.88, wet=0):
    """Rock that breaks, with dust in its hollows. wet = the share that shines."""
    s = kit.Skin(name); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); n = s.noise(p, scale, 11, rough=.64); c = s.mix(n.ramp(.34, .70), dark, light); s.bump(n, .8, deep); r = s.noise(p, .55 * scale, 5).ramp(.44, .58, .14, rough) if wet else rough; return s.set(Base_Color=c, Roughness=r)
def cave(shape, y0, y1, rock, m=420, h=300, size=1.0, seed=0.0, open_=1.10):
    """A tunnel of broken rock along y. shape(y) gives its half width, its height and how rough it is there."""
    from mathutils import noise
    sway = lambda p: Vector([noise.noise(p + Vector((a, 0, a))) for a in (0, 17.3, 41.9)]) * 1.4
    def blocks(p, k, turn): c = noise.voronoi(p * k)[1][0]; n = sway(c * 5.7 + Vector((turn, 0, 0))); return n.x * .5 + (p * k - c).dot(n) * .9
    v = []
    for j in range(h + 1):
        y = y0 + (y1 - y0) * j / h; wide, high, k = shape(y)
        for i in range(m + 1):
            a = math.pi * (open_ - (2 * open_ - 1) * i / m); c, s = math.cos(a), math.sin(a); x, z = c * wide * (1 - .10 * abs(s) ** 3), (abs(s) ** .72 * (1 if s >= 0 else -1)) * high; q = Vector((x * .30 + seed, y * .30, z * .30)) / size; p = q + sway(q * 2.1) * .10
            d = (1.5 * noise.fractal(q * .8, 1, 2, 3) + 1.5 * blocks(p, .9, 0) + .75 * blocks(p, 2.3, 9) + .30 * blocks(p, 6.1, 17) - .1) * k * size; r = max(math.hypot(x, z), .1); v.append((x - x / r * d, y + .35 * noise.noise(q * 3) * k * size, z - z / r * d))
    return solid("cave", v, [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(h) for i in range(m)], rock)
def ground(x0, x1, y0, y1, mat, rough=.16, m=220, base=None, name="ground"):
    """Uneven ground. Returns a function that gives its height."""
    from mathutils import noise
    up = lambda x, y: (base(x, y) if base else 0) + rough * noise.fractal(Vector((x * .5, y * .5, 0)), 1, 2, 5) + rough * .3 * noise.noise(Vector((x * 2.3, y * 2.3, 4))); P = lambda i, j: (x0 + (x1 - x0) * i / m, y0 + (y1 - y0) * j / m); solid(name, [(*P(i, j), up(*P(i, j))) for j in range(m + 1) for i in range(m + 1)], [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(m) for i in range(m)], mat, True); return up
def pick(x, y, z, yaw, tilt, size=1):
    """A pickaxe. Its handle starts at the point and leans by tilt from upright, away from whoever holds it."""
    wood = flat("shaft", "5a4028", .6, wear=.4); t = math.radians(yaw); d = Vector((math.sin(t) * math.sin(tilt), -math.cos(t) * math.sin(tilt), math.cos(tilt))); a = Vector((x, y, z)); b = a + d * .95 * size; lathe_between(a - d * .12, b, .02, wood); u = d.cross(Vector((math.cos(t), math.sin(t), 0))).normalized(); q = [b + u * k * .36 * size - d * abs(k) ** 2 * .12 for k in (-1, -.5, 0, .5, 1)]
    for i in range(4): lathe_between(q[i], q[i + 1], .028 if i in (1, 2) else .008 if i == 0 else .028, steel, .028 if i in (0, 1) else .028 if i == 1 else .007 if i == 3 else .028)
def headlamp(x, y, z, to, watts=60, tint="ffe2b0"):
    ball(x, y, z, .035, plain("headlamp", tint, 1, 0, 40), 1, 10); spot((x, y - .04, z), to, 46, tint, watts, .04, .6)

def mine_1():
    """Those who dig: a shift in a new tunnel looks into a camera that nobody was meant to bring down."""
    rock = stone("rock", "3a241c", "8a5a40", 1.5, .14); floor = stone("floor", "2a1a14", "5e4030", 1.9, .08, .85, wet=1); iron = flat("iron", "3a3430", .55, .8, wear=.7, size=3); wood = flat("prop", "4a3424", .85, wear=.7, size=2, bumps=.4)
    cave(lambda y: (4.9 - 2.2 * float(folk.smooth(9, 15, y)), 5.1 - 1.8 * float(folk.smooth(9, 15, y)), 1 - .3 * float(folk.smooth(11, 16, y))), -6, 17, rock, 460, 320, .62); solid("end", [(-6, 16, -1), (6, 16, -1), (6, 16, 7), (-6, 16, 7)], [(0, 1, 2, 3)], rock); up = ground(-7, 7, -6, 17, floor, .13)
    for y in (3.2, 7.4, 11.4):
        for e in (-1, 1): o = lathe(0, 0, [(.13, -.2), (.12, 3.9)], wood, 12); o.location = (e * (3.35 - .06 * y), y, 0); o.rotation_euler = (0, -e * .07, 0)
        lathe_between((-3.5 + .06 * y, y, 3.85), (3.5 - .06 * y, y, 3.95), .14, wood, None, 12)
    for e in (-1, 1): lathe_between((e * .42 + 1.15, -6, up(1.5, 0) + .10), (e * .42 + .5, 15, .12), .04, iron)
    for k in range(24): o = box(0, 0, 0, 1.4, .18, .08, wood, .01); o.location = (1.15 - .031 * (k * .85), -5 + k * .85, .05)
    # A wagon full of ore on the rails, and on its edge the oldest man of the shift.
    ore = stone("ore", "4a2c20", "a8704a", 5, .03); x, y = 1.02, 4.7; [box(x + a, y + b, .72, sx, sy, .72, iron, .015) for a, b, sx, sy in ((0, -.62, 1.15, .05), (0, .62, 1.15, .05), (-.56, 0, .05, 1.24), (.56, 0, .05, 1.24))]; box(x, y, .38, 1.15, 1.24, .05, iron, .01); box(x, y - .65, 1.07, 1.25, .05, .08, iron, .01)
    for e in (-1, 1): [setattr(lathe(0, 0, [(.0, -.04), (.17, -.04), (.17, .04), (.0, .04)], iron, 20), "matrix_world", __import__("mathutils").Matrix.Translation((x + e * .42, y + d * .4, .30)) @ __import__("mathutils").Matrix.Rotation(math.pi / 2, 4, "Y")) for d in (-1, 1)]
    d = random.Random(4)
    for k in range(60): o = ball(x + d.uniform(-.45, .45), y + d.uniform(-.5, .5), 1.02 + d.uniform(0, .20), d.uniform(.07, .16), ore, d.uniform(.6, 1), 5); o.rotation_euler = (d.random() * 6, d.random() * 6, 0)
    for k in range(70): a, b = d.uniform(-3.4, 3.2), d.uniform(-1, 14); r = d.uniform(.03, .16) * (1.5 if abs(a) > 2.3 else .7); o = ball(a, b, up(a, b) + r * .3, r, ore if k % 3 else rock, d.uniform(.5, .9), 5); o.rotation_euler = (d.random() * 6, d.random() * 6, 0)
    rest = folk.P(ll=(1.25, 1.35, 0), lr=(1.05, 1.15, 0), al=(.60, .16, .80, .55), ar=(.55, .14, .85, .60), sp=(.22, 0, 0, .06)); strike = folk.P(ll=(.40, .30, 0), lr=(-.25, .15, 0), al=(1.75, .02, .70, .35), ar=(1.95, .02, .55, .30), sp=(.10, .15, 0, .10)); low = folk.P(ll=(.35, .45, 0), lr=(-.15, .30, 0), al=(.85, .03, .45, .25), ar=(.70, .03, .60, .30), sp=(.35, .12, 0, .05)); dust = "5a4032"
    crate(-.62, 3.0, up(-.6, 3), .62, .44, 8, "5a4028"); folk.stand("miner_m", -.62, 2.92, up(-.6, 3) - .06, 6, dust, rest, .35, 1.0); folk.stand("miner_f", .30, 3.75, up(.3, 3.7), 4, "4e3a30", folk.P(al=(.10, .06, .35, .2), ar=(.55, .05, 1.35, .75), sp=(.03, 0, 0, .02)), .6); folk.stand("red_man", -1.72, 4.3, up(-1.7, 4.3), 16, "6a4836", "stands", .2); folk.stand("miner_m", 2.15, 4.2, up(2.1, 4.2), -14, "523a2e", "waits", .8); folk.stand("miner_m", -2.55, 7.2, up(-2.5, 7.2), 118, dust, strike, .5); pick(-3.05, 7.0, 1.85, 118, .15); folk.stand("miner_m", 2.3, 8.6, up(2.3, 8.6), -125, "4e3a30", strike, .9); pick(2.75, 8.35, 1.85, -125, .1); folk.stand("miner_f", -1.2, 10.4, 0, 170, dust, low, .4); folk.stand("miner_m", .3, 11.6, 0, 185, dust, "walks", .1); folk.stand("red_woman", -.85, 6.4, up(-.8, 6.4), 12, "6a4234", "hands", .4)
    lathe_between((-1.72 - .36, 4.05, up(-1.7, 4.3) + .02), (-1.72 - .30, 4.02, 1.02), .02, wood)
    for x, y, z in ((-2.72, 3.05, 2.9), (2.75, 7.2, 2.75), (-2.3, 11.2, 2.6)): lantern(x, y, z, "ffb868", 420, .12, None, 12)
    lantern(-1.12, 3.0, up(-1.1, 3) + .20, "ffb868", 110, .10, None, 12)
    spot((-2.4, -3.0, 2.9), (-.2, 4, 1.2), 50, "e6eaf4", 1500, .25, .7); spot((2.8, 14, 3.2), (-.5, 4, .8), 60, "ff9a50", 900, .3, .6); air(.009, "e8c0a0", (-6, 6, -5.8, 15.8, -1, 6.5), .5); world("2a1c16", .10); eye((-.12, -1.55, 1.38), (-.10, 5, 1.52), 58)

def mine_2():
    """The great drill in its shaft, and the people who are small beside it."""
    rock = stone("rock", "2e1c16", "7a4c36", .5, .5); floor = stone("floor", "20140f", "52382a", .6, .22, .85, wet=1); iron = flat("iron", "2e2c2a", .55, .8, wear=.6); kit.light(night=1, awake=.6, power=1.2, dirt=1.1, lamp="ffc080")
    cave(lambda y: (30, 40, 1), -8, 82, rock, 420, 320, 3.2, 3.0); solid("end", [(-60, 80, -10), (60, 80, -10), (60, 80, 70), (-60, 80, 70)], [(0, 1, 2, 3)], rock); from mathutils import noise
    pit = lambda x, y: -7 * float(folk.smooth(13, 6, math.hypot(x - 4, (y - 40)))) + 5 * float(folk.smooth(17, 30, abs(x))); up = ground(-40, 40, -8, 82, floor, .7, 260, pit); put("claw_drill", 4, 40, 35.5, 12, .40, "b0a090", .5); hot = plain("hot", "ff7a2a", 1, 0, 7); lathe(4, 40, [(4.6, -6.3), (2.2, -5.8), (.2, -5.5)], hot, 40); point(4, 38, -1.5, "ff6a22", 26000, 2.5); smoke(4, 40, -6, 20, 26, .10, "b89880", 3, (.1, 0), 1.1, ("ff6a2a", .10))
    # A road of steel leads along the wall to the drill. Men cross it with lamps on their heads.
    deck = Build("8a7a6a", .7); z = 2.6
    for k in range(9): deck.block(-10.6, -4 + k * 4.0, z, 4.6, 3.96, .22, "vent"); [deck.block(-10.6 + e * 2.2, -4 + k * 4.0, z + .2, .10, .10, 1.12, "steel") for e in (-1, 1)]; [deck.block(-10.6 + e * 1.9, -4 + k * 4.0, -3, .35, .35, 5.8, "rust") for e in (-1, 1)]
    for e in (-1, 1): [deck.bar((-10.6 + e * 2.2, -6, z + h), (-10.6 + e * 2.2, 30, z + h), .07, .07, "steel") for h in (.75, 1.3)]
    deck.done("deck"); put("gallery_mouth", -20.5, 47, up(-20, 45), 38, .8, "a08870"); put("conveyor", 21, 34, 1.4, -20, .9, "8a7a6a"); put("hauler", 12, 21, up(12, 21), 200, 1, "a8622a"); put("containers", -14, 58, 1, 14, .7, "8a5a3a")
    for f, x, y, yaw, w, o in (("miner_m", -10.0, 3.4, 176, "walks", .3), ("miner_m", -11.2, 5.2, 184, "walks", .7), ("miner_f", -9.6, 8.6, 150, "waits", .4), ("miner_m", -11.6, 12.5, 172, "walks", .1), ("orange_m", -9.4, 13.5, 120, "speaks", .6), ("miner_m", -10.4, 18.5, 178, "walks", .9)): folk.stand(f, x, y, z + .22, yaw, "6a4a38", w, o)
    d = random.Random(3)
    for k in range(34): x, y = d.uniform(-7, 24), d.uniform(10, 34); (math.hypot(x - 4, y - 40) > 13.5 and abs(x - 12) + abs(y - 21) > 7) and (folk.stand(d.choice(("miner_m", "miner_f", "red_man")), x, y, up(x, y) - .03, d.uniform(0, 360), d.choice(("6a4a38", "523a2e", "7a5a44")), d.choice(("walks", "waits", "bears", "hands", "stands")), d.randrange(1, 8) / 8))
    for k in range(9): a = k * .7 + .3; x, y = 4 + math.cos(a) * 14.4, 40 + math.sin(a) * 14.4; g = up(x, y); lathe(x, y, [(.10, g - .3), (.07, g + 5)], iron, 8); lantern(x, y, g + 5.1, "ffc078", 700, .30, None, 18)
    for k in range(5): lantern(-8.3, -1 + k * 7.5, z + 2.5, "ffc078", 170, .15, None, 16); lathe(-8.4, -1 + k * 7.5, [(.04, z), (.035, z + 2.4)], iron, 8)
    for x, y, r in ((-24, 26, 26), (26, 50, 22), (-10, 66, 30), (18, 70, 26)): lantern(x, y, r, "ffd0a0", 5200, .5, None, 22)
    spot((-20, 8, 34), (6, 42, 6), 34, "b8ccf4", 90000, 1.2, .6); spot((26, 16, 36), (0, 44, 10), 30, "b8ccf4", 60000, 1.2, .6); area((4, 14, 30), (4, 40, 4), 20, 10, "a8bce8", 5200); air(.0055, "e8c8b0", (-34, 34, -7, 79, -12, 44), .45); world("2a1c16", .16); eye((-12.0, -4.2, 5.9), (1.2, 36, 10.6), 60)

def terraform():
    """Those from the deep mines see the sky for the first time, and sit down on the grass."""
    from mathutils import noise; np = folk.np; rock = stone("rock", "4a2e22", "9a6a4c", 1.1, .16); earth = stone("earth", "3a3a1c", "5e6a2c", 2.4, .05); kit.light(dirt=.7, owner="d8a83c")
    hill = lambda x, y: -max(0, y - 6) ** 1.25 * .055 - .0 * x + 1.4 * float(folk.smooth(18, 60, abs(x))) * float(folk.smooth(4, 40, y)); up = ground(-30, 30, -4, 60, earth, .20, 260, hill); far_ = flat("valley", "56682e", .9, wear=.7, size=.02); v = []
    far = lambda x, y: hill(0, min(y, 60)) - 2 - max(0, y - 60) * .035 + 34 * float(folk.smooth(120, 900, abs(x + 40))) * (.7 + .6 * noise.fractal(Vector((x * .004, y * .004, 1)), 1, 2, 5)) + 4 * noise.noise(Vector((x * .012, y * .012, 2))); m = 160; solid("far", [(-1400 + 2800 * i / m, 50 + 1900 * (j / m) ** 1.7, far(-1400 + 2800 * i / m, 50 + 1900 * (j / m) ** 1.7)) for j in range(m + 1) for i in range(m + 1)], [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(m) for i in range(m)], far_, True); water = plain("water", "6a9ab8", .06, .3); lathe(-60, 620, [(330, -52), (.1, -51.9)], water, 90)
    # Grass, blade by blade near the camera.
    r = np.random.default_rng(5); n = 150000; y = 1.2 + (r.random(n) ** 1.8) * 26; x = (r.random(n) - .5) * (6 + y * 1.7) * 1.5; keep = ~((abs(x + .2) < 2.4) & (y < 1.9)); x, y = x[keep], y[keep]; z = np.array([up(a, b) for a, b in zip(x, y)]); n = len(x); h = .10 + .17 * r.random(n) + .03 * np.sqrt(y); a = r.random(n) * math.tau; w = .0045 + .0010 * y; bend = r.normal(0, .35, (n, 2)) * h[:, None]; dx, dy = np.cos(a) * w, np.sin(a) * w; pts = np.stack([np.c_[x - dx, y - dy, z - .02], np.c_[x + dx, y + dy, z - .02], np.c_[x + bend[:, 0] * .4 + dx * .6, y + bend[:, 1] * .4 + dy * .6, z + h * .6], np.c_[x + bend[:, 0], y + bend[:, 1], z + h], np.c_[x + bend[:, 0] * .4 - dx * .6, y + bend[:, 1] * .4 - dy * .6, z + h * .6]], 1).reshape(-1, 3); part = r.integers(0, 3, n)
    for k, t in enumerate(("5f7a26", "7c8c30", "4a6420")): i = np.nonzero(part == k)[0] * 5; me = bpy.data.meshes.new("grass"); me.from_pydata(pts.tolist(), [], np.c_[i, i + 1, i + 2, i + 3, i + 4].tolist()); me.materials.append(flat("grass" + t, t, .55, through=.45)); S.collection.objects.link(bpy.data.objects.new("grass", me))
    d = random.Random(8)
    for k in range(150): a, b = d.uniform(-9, 9), 2.4 + d.random() ** 1.5 * 16; ball(a, b, up(a, b) + d.uniform(.16, .26), d.uniform(.018, .03), flat(f"bloom{k % 3}", ("f0ead8", "e8c040", "c83a3a")[k % 3], .7, through=.3), .5, 6)
    for k in range(46): a = d.uniform(-1, 1); b = d.uniform(24, 58); a *= 4 + b * .9; (abs(a) > 5 + b * .12) and put(d.choice(("tree_a", "tree_b", "tree_d", "cypress", "tree_c")), a, b, up(a, b) - .3, d.uniform(0, 360), d.uniform(.55, .95))
    for k in range(260): b = 80 + d.random() * 620; a = d.uniform(-1, 1) * (40 + b * .7); (math.hypot(a + 60, b - 620) > 345) and put(d.choice(("tree_a_far", "tree_b_far", "tree_d_far")), a, b, far(a, b) - .6, d.uniform(0, 360), d.uniform(1.0, 1.9))
    for name, a, b, q in (("spire_a", 150, 1050, 2.2), ("spire_c", 60, 1180, 2.4), ("spire_b", 250, 1220, 2.0), ("tower_c", 200, 980, 1.6), ("tower_d", 20, 1100, 1.7), ("dome", 120, 940, 1.5), ("spire_d", -20, 1300, 2.6), ("tower_f", 300, 1080, 1.6), ("palace_a", 40, 960, 1.6), ("tower_a", 170, 1140, 1.9), ("tower_e", 90, 1020, 1.4)): put(name, a, b, -40, 20 * a % 90, q, "e0d4c0")
    # The mouth of the tunnel frames the picture.
    v = []; m, h = 200, 60
    for j in range(h + 1):
        for i in range(m + 1): a = math.pi * (1.12 - 1.24 * i / m); t = j / h; c, q = math.cos(a), math.sin(a); r_ = 1 + t * .05; p = Vector((c * 3.05 * r_ - .1, -.9 + t * 2.1, max(-.4, q * 3.35 * r_ + .1))); k = Vector((p.x * .8, p.y * .8, p.z * .8)); e = .55 * noise.fractal(k, 1, 2, 4) + .35 * noise.noise(k * 2.7) + .22 * abs(noise.noise(k * 6)); l = max(math.hypot(p.x, p.z), .1); v.append((p.x - p.x / l * e, p.y, p.z - p.z / l * e))
    solid("mouth", v, [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(h) for i in range(m)], rock)
    ground_sit = folk.P(ll=(1.62, 1.75, 0), lr=(1.40, 1.15, 0), al=(.55, .20, .40, .3), ar=(.60, .16, .55, .5), sp=(.10, 0, .1, -.12)); shade = folk.P(ar=(1.55, .30, 2.05, .75), al=(.05, .10, .25, .1), sp=(-.04, 0, .06, -.12)); both = folk.P(al=(1.5, .30, 2.05, .8), ar=(1.5, .30, 2.05, .8), sp=(.02, 0, 0, 0)); point_ = folk.P(ar=(1.55, .15, .10, 0), al=(.10, .12, .4, .2), sp=(-.04, 0, .2, -.15))
    for f, x, y, yaw, w, o, t in (("miner_m", -1.25, 4.9, 172, shade, .3, "5a4032"), ("red_wife", .15, 5.6, 184, "hands", .5, "7d3a2c"), ("child_f", .78, 5.35, 176, point_, .3, "b89a5a"), ("red_man", 2.3, 5.2, 190, shade, .8, "6a4836"), ("miner_f", -2.6, 6.9, 168, both, .6, "523a2e"), ("red_woman", 3.6, 8.2, 200, "waits", .2, "9a4a34"), ("miner_m", -.8, 9.6, 176, "calls", .9, "6a4a38"), ("red_man", 1.3, 11.6, 185, "walks", .4, "7a5a44"), ("child_m", 2.0, 12.4, 190, "walks", .7, "6f7f8a"), ("miner_m", -3.8, 11.2, 160, "waits", .1, "5a4032")): folk.stand(f, x, y, up(x, y) - .02, yaw, t, w, o)
    for f, x, y, yaw, o, t in (("miner_m", 1.25, 4.05, 186, .55, "5a4436"), ("red_woman", -2.35, 5.0, 170, .15, "8a4430"), ("red_man", -.55, 7.6, 180, .65, "74503c"), ("miner_f", 3.0, 6.9, 196, .85, "5a4436")): folk.stand(f, x, y, up(x, y) - .02 - .40, yaw, t, ground_sit, o)
    k = (-.55, .66, .40); sky("3f78c4", "dcdcd0", k, "ffe8b8", .9, .55, "fffaf0", "a8b4c8", 1.0); sun([-q for q in k], "ffe2b0", 5.0, .7); area((0, -3, 3.2), (0, 3, 1.6), 4, 3, "ffd8b0", 120); air(.00045, "dfe8f4", (-900, 900, 0, 1400, -60, 120)); eye((-.15, -1.1, 1.58), (.35, 8, 2.05), 58)

# ------------------------------------------------------------ those who fight

def hand(figure, x, y, z, yaw, pose, own=.5, right=True, size=1):
    """Where a hand of somebody is, and the way his lower arm points, so that what he holds is really in it."""
    np = folk.np; V, *_ = folk.load(figure); v, n, uv, u2, col, tri, K = folk.bend(figure, folk.POSES[pose] if isinstance(pose, str) else pose, own); arm = u2[:, 0].astype(int) == (4 if right else 3); low = arm & (V[:, 1] < .84 * K); mid = arm & (V[:, 1] > .98 * K) & (V[:, 1] < 1.12 * K); a, b = v[low].mean(0), v[mid].mean(0); t = math.radians(yaw); P = lambda q: Vector((x + size * (q[0] * math.cos(t) + q[2] * math.sin(t)), y + size * (q[0] * math.sin(t) - q[2] * math.cos(t)), z + size * q[1])); a, b = P(a), P(b); return a, (a - b).normalized()
def razor(at, way, bend=(0, 0, 1), long=1.25, curl=.16, tint="cfd8e4", glow=0):
    """The blade of the Golds: a hilt in the hand, and a thin edge that curves."""
    way = Vector(way).normalized(); up = Vector(bend); up = (up - way * up.dot(way)).normalized(); side = way.cross(up); m = plain("razor" + tint, tint, .16, 1, 0); m.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = lin("a8c8ff"); m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = glow or .35; grip = plain("grip", "1c1a1c", .5); lathe_between(at - way * .09, at + way * .09, .017, grip, None, 12); lathe_between(at + way * .09, at + way * .115, .030, gold, None, 16); n = 26; v = []
    for i in range(n + 1): t = i / n; c = at + way * (.11 + long * t) + up * curl * long * t * t; w = .021 * (1 - t ** 3) + .001; v += [c + up * w, c + side * .005 * (1 - t), c - up * w, c - side * .005 * (1 - t)]
    return solid("razor", v, [(4 * i + a, 4 * i + (a + 1) % 4, 4 * i + 4 + (a + 1) % 4, 4 * i + 4 + a) for i in range(n) for a in range(4)], m, True)
def burst(at, n, power=60, reach=1.0, seed=1, tint=("fff0c8", "ffc060", "ff8428")):
    """Sparks that fly from one point in all directions, thin and long."""
    d = random.Random(seed); at = Vector(at); fly = [[], [], []]
    for _ in range(n):
        v = Vector((d.gauss(0, 1), d.gauss(0, 1), d.gauss(.35, 1))).normalized() * reach * d.random() ** 1.6; a = at + v * .25 - Vector((0, 0, .1 * v.length ** 2)); b = at + v * (.25 + .28 * d.random() + .12) - Vector((0, 0, .35 * v.length ** 2)); e = (b - a).cross(Vector((0, 1, 0))).normalized() * d.uniform(.0012, .0035); fly[d.randrange(3)] += [tuple(a - e), tuple(a + e), tuple(b + e * .3), tuple(b - e * .3)]
    for k, t in enumerate(tint): solid("sparks", fly[k], [(q, q + 1, q + 2, q + 3) for q in range(0, len(fly[k]), 4)], plain(f"burst{k}{t}", t, 1, 0, power * (1, .6, .35)[k]))
LUNGE = folk.P(ll=(.95, 1.05, 0), lr=(-.62, .10, .5), al=(-.75, .35, .35, .1), ar=(1.45, .06, .10, 0), sp=(.24, -.25, .10, -.12), drop=.17); PARRY = folk.P(ll=(.45, .55, 0), lr=(-.42, .40, .4), al=(-.55, .50, .60, .2), ar=(1.62, .22, .80, .35), sp=(-.08, .22, -.05, .02), drop=.06); HIGH = folk.P(ll=(.62, .70, 0), lr=(-.55, .20, .5), al=(.55, .55, .55, .1), ar=(2.55, .20, .55, .15), sp=(.10, .22, 0, -.06), drop=.09); LOW = folk.P(ll=(1.05, 1.35, 0), lr=(-.50, .75, .7), al=(-.45, .55, .40, .1), ar=(1.05, .30, .45, .20), sp=(.10, -.18, .05, -.18), drop=.21)
def fighter(figure, x, y, yaw, paint, pose, own, way=None, bend=(0, 0, 1), long=1.25, z=0, glow=0): folk.stand(figure, x, y, z, yaw, paint, pose, own); a, w = hand(figure, x, y, z, yaw, pose, own); return a, razor(a, way or w, bend, long, glow=glow)

def ring(audience=True, near=6.2):
    """The floor on which two Golds fight: white marble with a circle of gold, and rising seats around it. Its middle is at 0, 0."""
    white = marble("white", "ece6da", "ddd5c6", "a09078", .5, .42, .5); dark = marble("dark", "2c2622", "201c1a", "a08050", .3, .14, .5); seat = marble("seat", "b8ac98", "a89c86", "7a6c58", .4, .35, .4)
    lathe(0, 0, [(.01, 0), (9.6, 0), (9.6, -.4)], white, 160, cap=False); lathe(0, 0, [(9.6, .02), (10.6, .02), (10.6, -.4)], dark, 160, cap=False)
    for r, w in ((1.3, .05), (4.9, .07), (9.55, .10)): lathe(0, 0, [(r, .001), (r, .006), (r + w, .006), (r + w, .001)], gold, 160, cap=False)
    for k in range(24): a = math.tau * k / 24; solid("ray", [(math.sin(a - s * .035) * r, math.cos(a - s * .035) * r, .004) for r, s in ((1.42, 0), (1.42, .3), (4.8, .8), (4.8, -.8), (1.42, -.3))], [(0, 1, 2, 3, 4)], dark)
    lathe(0, 0, [(10.6, 0), (10.6, 1.25), (10.9, 1.3), (10.9, 1.1)], seat, 160, cap=False); lathe(0, 0, [(10.55, 1.12), (10.52, 1.2), (10.55, 1.28)], gold, 160, cap=False)
    for k in range(9): lathe(0, 0, [(10.9 + k * 1.25, .9 + k * .55), (12.15 + k * 1.25, .9 + k * .55), (12.15 + k * 1.25, 1.45 + k * .55)], seat, 160, cap=False)
    if audience:
        for k in range(9):
            r = 11.5 + k * 1.25; n = int(math.tau * r / .92)
            for i in range(n):
                a = math.tau * (i + .5 * (k % 2)) / n + dice.uniform(-.012, .012); x, y = math.sin(a) * r, math.cos(a) * r
                if audience(x, y): f, p = kit.RACK[dice.choice(("Gold", "Gold", "Gold", "Silver", "Violet", "White"))]; folk.stand(dice.choice(f.split()), x, y, .9 + k * .55, -math.degrees(a) + dice.uniform(-14, 14), dice.choice(p.split()), dice.choice(("waits", "stands", "talks", "hands", "waits", "stands", "cheers") if dice.random() < .6 else ("waits", "stands")), dice.randrange(1, 8) / 8)
    lathe(0, 0, [(22.4, 0), (22.4, 16)], dark, 160, cap=False)
    for k in range(20): a = math.tau * (k + .5) / 20; column(math.sin(a) * 22.0, math.cos(a) * 22.0, 9.5, .5, seat, gold, 5.6)

def duel_1():
    """Two razors meet in a shower of sparks."""
    ring(lambda x, y: y > 2 and abs(x) < y * 1.25); a, _ = fighter("gold_officer", -1.32, 0, 88, "e6e0d2", LUNGE, .3, (1, -.02, .34), (0, 0, 1), 1.2); b, _ = fighter("gold_officer_f", 1.12, .06, -86, "15151b", PARRY, .7, (-.62, -.05, .78), (-1, 0, .2), 1.15); hit = (.20, -.02, 1.86)
    ball(*hit, .014, plain("hit", "fff6e0", 1, 0, 120), 1, 10); burst(hit, 190, 34, .95, 3); point(hit[0], hit[1] - .1, hit[2], "ffd8a0", 70, .05)
    lamps_over(); air(.010, "ffe8cc", (-11, 11, -7, 22, 0, 16), .45); eye((.15, -5.6, 1.0), (.10, 0, 1.42), 50)
def duel_2():
    """One is on a knee and still holds the other off."""
    ring(lambda x, y: y > 2 and abs(x - y * .35) < y * 1.3); a, _ = fighter("gold_officer", -.95, .10, 82, "6d1522", HIGH, .5, (.78, -.10, -.42), (0, 0, 1), 1.25); b, _ = fighter("gold_officer", 1.0, .0, -92, "dcd6c8", folk.P(**folk.KL, al=(-.30, .55, .45, .1), ar=(1.95, .20, .65, .45), sp=(-.08, .10, 0, -.26)), .15, (-.72, -.08, .56), (0, 0, 1), 1.2); hit = (.36, -.02, 1.98); burst(hit, 110, 32, .6, 8); point(*hit, "ffd8a0", 24, .05)
    lamps_over(-1); air(.012, "ffe8cc", (-11, 11, -7, 22, 0, 16), .45); eye((-1.6, -5.0, 1.15), (.08, 0, 1.45), 50)
def lamps_over(side=1):
    spot((side * 3.4, -1.6, 12), (0, 0, .8), 30, "ffe9c4", 11000, .35, .6); spot((-side * 7, 6.5, 11), (0, 0, 1), 26, "9fbcff", 14000, .4, .5); spot((side * 6, 7.5, 11), (0, 0, 1), 24, "ffcf90", 9000, .4, .5); area((0, 12, 15), (0, 16, 4), 26, 6, "ffd8a8", 1500); world("2a2a38", .22)
def circuit():
    """The ring from above, before the first blow."""
    ring(lambda x, y: y > -6); kit.light(owner="d8a83c", cloth="6d1522", charge="d8a83c")
    for x, yaw, f, t, o in ((-2.6, 90, "gold_officer", "e6e0d2", .3), (2.6, -90, "gold_officer_f", "15151b", .7)): salute = folk.P(ar=(.95, .10, 1.45, .35), al=(.05, .10, .2, .1)); fighter(f, x, 0, yaw, t, salute, o, (.05, 0, 1), (1 if x < 0 else -1, 0, 0), 1.2)
    folk.stand("white_m", 0, 5.6, 0, 0, "f1ede2", "calls", .4); [folk.stand("violet_f", e * 6.4, 6.6, 0, e * -30, "a24f8e", "bears", .4) for e in (-1, 1)]
    for k in range(-2, 3): a = k * .42; put("banner_long", math.sin(a) * 21.2, math.cos(a) * 21.2, 15.4, -math.degrees(a), .42)
    for k in range(10): a = math.tau * k / 10 + .3; spot((math.sin(a) * 9.5, math.cos(a) * 9.5, 17), (math.sin(a) * 1.5, math.cos(a) * 1.5, 0), 26, "ffe6c0", 5200, .3, .4)
    spot((0, -4, 19), (0, 0, 0), 62, "fff0d8", 26000, .4, .5); area((0, 14, 17), (0, 17, 5), 30, 8, "ffd8a8", 3600); world("2a2a38", .22); air(.008, "ffe8cc", (-21, 21, -14, 21, 0, 18), .3); eye((-2.6, -12.8, 8.4), (.3, 2.6, 1.1), 56)

def battle_1():
    """A Gold leads her soldiers over a barricade into a burning street."""
    kit.light(night=.25, awake=.10, dirt=1.4, wet=.35, owner="b8902e", cloth="8c1f1f"); slab(-60, 60, -12, 160, 0, "paving", "8a8078", 1); d = random.Random(6)
    houses([("block_c", -30, 26, 78, "b0a08c"), ("block_a", 33, 30, -84, "a89a88"), ("block_e", -32, 72, 90, "b8a894"), ("tower_b", 36, 84, -90, "a8a8a8"), ("spire_d", -26, 150, 0, "c0b49c"), ("tower_a", 24, 175, 0, "a8a8b0"), ("spire_b", -4, 230, 0, "b8b0a0"), ("fort_tower", -9, 120, 0, "8a8f96")]); concrete = flat("rubble", "8e857a", .9, wear=.6, bumps=.6)
    for k in range(260):
        u = d.random(); x = d.uniform(-13, 13); y = 7.2 + d.gauss(0, 1.1); h = 1.15 * math.exp(-((y - 7.2) / 1.2) ** 2) * (.55 + .45 * math.sin(x * 1.7 + 2)) * (0 if -1.9 < x < .6 else 1); r = d.uniform(.12, .55); o = box(0, 0, 0, r * d.uniform(1, 2.4), r * d.uniform(.7, 1.4), r * d.uniform(.4, .9), concrete if k % 4 else flat("iron", "3a3632", .6, .7, wear=.6), .015); o.location = (x, y, h * u + r * .2); o.rotation_euler = (d.gauss(0, .5), d.gauss(0, .5), d.random() * 6)
    for k in range(22): x, y = d.uniform(-9, 9), d.uniform(6, 8.4); o = lathe(0, 0, [(.018, 0), (.018, d.uniform(.8, 2.2))], flat("rod", "4a2c1c", .7, .5), 6); o.location = (x, y, .2); o.rotation_euler = (d.gauss(0, .7), d.gauss(0, .7), 0)
    charge = folk.P(ll=(1.0, 1.0, 0), lr=(-.42, .55, .6), al=(-.55, .25, 1.0, .2), ar=(2.35, .22, .25, 0), sp=(.14, .12, 0, -.10), drop=.06); fighter("gold_knight_f", -.42, 4.9, 12, "8c1f1f", charge, .4, (.30, -.35, .92), (0, 1, 0), 1.3, .28); run_ = lambda q: folk.P(ll=(.85 - q, .45 + q, 0), lr=(-.45 + q, .95 - q * .5, .5), al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.18, 0, 0, -.12), drop=.05, holds=1); duck = folk.P(**folk.KL, al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.10, 0, 0, -.04), holds=1)
    for f, x, y, z, yaw, w, o in (("trooper", 1.25, 5.6, .35, -6, run_(0), .2), ("trooper_f", -1.9, 6.3, .55, 14, run_(.8), .5), ("trooper", 2.7, 7.4, 1.0, -4, run_(.5), .8), ("trooper", -3.3, 7.6, .8, 10, run_(.2), .35), ("trooper", -2.55, 3.4, 0, 16, duck, .6), ("trooper_f", 2.5, 3.0, 0, -20, duck, .1), ("trooper", .6, 9.6, .1, 0, run_(.9), .4), ("trooper", -1.2, 11, 0, 4, run_(.3), .7), ("trooper", 3.6, 11.4, 0, -6, run_(.7), .15), ("trooper", -4.4, 12.4, 0, 8, run_(.1), .9), ("gold_knight_helm", 1.6, 12.6, 0, 0, run_(.4), .5)): folk.stand(f, x, y, z, yaw, "4a4f56" if f[0] == "t" else "8c1f1f", w, o)
    pole = hand("trooper", -1.2, 11, 0, 4, run_(.3), .7)[0]
    for x, y, w, h in ((-16, 58, 9, 12), (17, 44, 7, 9), (-12, 30, 4, 5), (14, 88, 10, 13)): flame(x, y, .5, w, h, int(x + 40), 1.7); smoke(x, y, h * .5, w * 1.8, h * 5, .10, "5a5048", int(x + 50), (.25, 0), 1.0, ("ff6a2a", .22)); point(x, y - 3, h * .4, "ff8a3a", 9000 * w / 5, 2)
    smoke(4, 26, 0, 22, 9, .035, "a89888", 5); v = []
    for k in range(9): a = Vector((d.uniform(-9, 9), d.uniform(18, 46), d.uniform(2.5, 9))); w = Vector((d.uniform(-.3, .3), -1, d.uniform(-.02, .10))).normalized(); lathe_between(a, a + w * 3.2, .020, plain("tracer", "ffc070", 1, 0, 26), .006, 5)
    for x, y, z in ((-34, 150, 74), (-20, 138, 66), (30, 170, 88)): kit.ship("ripwing", (x, y, z), (.3, -1, -.08), 15, "4a4f58", "8c1f1f", "d0a040")
    sparks(170, (-9, 9), (3, 16), (.3, 6), "ffb050", 14, .018); k = (-.72, .40, .42); sky("52688e", "d8a884", k, "ffc890", 1.0, .65, "e0b498", "56586e", .85); sun([-q for q in k], "ffc68c", 4.4, .8); area((3, -4, 4), (-.4, 6, 1.2), 5, 4, "bccdf0", 420); air(.0042, "ffdcbc", (-60, 60, -8, 220, 0, 90), .5); eye((.55, -1.5, .82), (-.45, 7, 2.35), 55)

def run(name): globals()[name]()
