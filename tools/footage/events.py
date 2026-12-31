"""More of the news, rendered with Blender: what happens in streets, mines, camps and halls. society.py calls these functions and lends its tools (see there how to run it); kit.py brings the houses, vehicles and surfaces of the game's cities, folk.py the people."""
import math, random
from mathutils import Matrix
import __main__; globals().update({k: v for k, v in vars(__main__).items() if not k.startswith("__")})
import kit
from kit import put, slab, block, ball, smoke, sky, point, Build, flat

def air(density, tint="ffffff", box_=(-60, 60, -40, 70, 0, 60), aniso=.35): __main__.air(density, tint, (*box_[:4], box_[4] - .73, box_[5]), aniso)     # its lower side must not lie in the floor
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
    crust = flat("crust", "7e4a20", .66, wear=.6, bumps=.35, size=9); o = ball(x, y, z + .055 * size, .075 * size, crust, .74); o.scale = (.070 * size * long, .066 * size, .052 * size); o.rotation_euler = (0, 0, math.radians(yaw)); cut = flat("crumb", "b98a50", .85, wear=.4, size=12)
    for k in (-1, 0, 1): c = ball(x + math.cos(math.radians(yaw)) * k * .05 * size * long / 1.9, y + math.sin(math.radians(yaw)) * k * .05 * size * long / 1.9, z + .102 * size, .012 * size, cut, .6); c.scale = (.007 * size, .040 * size, .007 * size); c.rotation_euler = (0, 0, math.radians(yaw + 24))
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

def bowl(x, y, z, full=True, r=.085):
    """A bowl of clay, with soup in it or without."""
    clay = flat("clay", "a9826a", .6, wear=.3, size=6); lathe(x, y, [(0, z), (r * .5, z), (r * .55, z + .008), (r * .95, z + .052), (r, z + .062), (r * .93, z + .062), (r * .5, z + .016), (0, z + .014)], clay, 28)
    if full: lathe(x, y, [(0, z + .046), (r * .86, z + .046)], flat("soup", "b5652a", .22, wear=.25, size=14), 28)
def kettle(x, y, z, r=.25, high=.36):
    """A large kettle of soup with a rim, two handles and a ladle that leans in it."""
    iron = flat("kettle", "8a8078", .46, .6, wear=.5, size=5); lathe(x, y, [(0, z), (r * .80, z), (r * .96, z + high * .12), (r, z + high * .35), (r, z + high * .92), (r * 1.07, z + high * .95), (r * 1.07, z + high), (r * .95, z + high), (r * .94, z + high * .8), (0, z + high * .8)], iron, 40)
    lathe(x, y, [(0, z + high * .84), (r * .945, z + high * .84)], flat("soup", "b5652a", .22, wear=.25, size=14), 40)
    rod = lambda q, r, mat: [lathe_between(a, b, r, mat, n=12) for a, b in zip(q, q[1:])] + [ball(*a, r, mat) for a in q]
    for e in (-1, 1): rod([(x + e * r * 1.0, y - .07, z + high * .72), (x + e * r * 1.26, y - .05, z + high * .75), (x + e * r * 1.26, y + .05, z + high * .75), (x + e * r * 1.0, y + .07, z + high * .72)], .011, iron)
    rod([(x + r * .10, y + r * .2, z + high * .80), (x - r * .75, y + r * .55, z + high * 1.72), (x - r * .92, y + r * .60, z + high * 1.76)], .010, flat("ladle", "b8b4ac", .3, .9))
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
    kettle(.06, 2.70, .852); bowl(.40, 2.34, .853); bowl(.60, 2.26, .853); bowl(-.27, 2.33, .853); [bowl(-.36, 2.60, .853 + k * .022, False) for k in range(6)]
    for k, x in enumerate((-.80, 2.55)): crate(x, 2.66, .85, .62, .24, dice.uniform(-6, 6)); [loaf(x + dice.uniform(-.17, .17), 2.66 + dice.uniform(-.10, .10), .90 + .07 * (q // 4), dice.uniform(-30, 30), 1.05) for q in range(13)]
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
        for j, x in enumerate((3.3, 4.35, 6.85, 7.95, 9.05)): folk.stand("palace_guard", e * x, 11.4 + j * .5, top, -e * 24, "2a2a34", "halberd", .3 + .1 * j); halberd(e * x, 11.4 + j * .5, top, -e * 24)     # none of them behind a fire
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
    """A square at first light: a bare wooden frame, a Copper with a scroll, and nobody in the crowd says a word."""
    kit.light(night=.55, awake=.16, owner="a8741c", cloth="6a1a1a", charge="c89a40", wet=.75, dirt=1.2, power=.7); slab(-60, 60, -10, 160, 0, "paving", "7e7a78", .6); wood = flat("beam", "3c2a1c", .8, wear=.7, size=1.5, bumps=.3); iron = flat("iron", "22201e", .5, .8)
    for i in range(38): box(-4.6 + i * .25, 13.5, 1.92, .238, 5.2, .07, wood, .006)
    for x in (-4.5, -1.5, 1.5, 4.5): [box(x, 13.5 + b * 2.4, .94, .2, .2, 1.88, wood, .01) for b in (-1, 0, 1)]; box(x, 13.5, 1.80, .16, 5.1, .18, wood, .01)
    for e in (-1, 1):
        o = box(0, 0, 0, 3.4, .10, .10, wood, .008); o.location = (e * 3.0, 11.05, .95); o.rotation_euler = (0, e * .58, 0); box(e * 3.9, 14.2, 4.2, .26, .26, 4.7, wood, .012); o = box(0, 0, 0, 1.9, .18, .18, wood, .01); o.location = (e * 3.25, 14.2, 5.82); o.rotation_euler = (0, e * .80, 0)
    box(0, 14.2, 6.55, 9.4, .28, .30, wood, .012)
    for i in range(8): box(-6.2 - i * .0, 13.6, .12 + i * .235, 1.2, .30, .05, wood, .005).location = (0, -1.3 + i * .32, 0)
    houses([("tenement_b", -31, 30, 60, "8a7260"), ("tenement_a", 33, 34, -62, "9a7660"), ("tenement_c", -36, 74, 90, "8a7a6a"), ("tenement_c", 38, 80, -90, "a68a72"), ("workshop_a", -9, 92, 0, "7a7068"), ("stacks", 22, 120, 0, "6a6460"), ("headframe", -22, 150, 0, "6a6460"), ("tenement_d", 6, 62, 0, "82705f")]); smoke(22, 120, 58, 26, 60, .05, "9a8c88", 3, (.35, 0))
    for e in (-1, 1): [folk.stand("trooper", e * (2.1 + j * 1.5), 10.2 - .1 * j, 0, e * 4, "2f333a", "guards", .2 + .2 * j) for j in range(4)]; lathe(e * 7.4, 12.6, [(.09, 0), (.06, 5.4)], iron, 12); lantern(e * 7.4, 12.5, 5.6, "ffb870", 420, .22)
    folk.stand("trooper", -3.4, 12.6, 1.955, 0, "2f333a", "guards", .5); folk.stand("trooper", 3.4, 12.6, 1.955, 0, "2f333a", "guards", .8); folk.stand("copper_m", .2, 12.2, 1.955, 4, "4a3020", "hands", .4); scroll(.18, 11.82, 3.05, 4)
    crowd("Red Red Red Brown Orange", -8, 8, .6, 7.9, 88, 180, 26, "stands waits stands hands", 0, look=(0, 14)); [put("banner_small", e * 6.1, 15.4, 7.6, 0, .9) for e in ()]
    sky("26324e", "c08466", (.12, 1, .06), "ff9a5a", 1.1, .75, "b8705a", "2c3046", .55, wide=.5); area((-7, -4, 9), (0, 12, 2), 9, 6, "9ab0dc", 900); area((0, 34, 16), (0, 10, 3), 30, 10, "ffb48a", 2600); air(.0045, "d8c8c8", (-60, 60, -8, 130, 0, 40), .4); eye((-.9, -2.0, 2.05), (.35, 13.5, 3.75), 48)
def lathe_between(a, b, r, mat, r1=None, n=8):
    """A round bar from one point to another."""
    a, b = Vector(a), Vector(b); d = b - a; u = d.orthogonal().normalized(); w = d.normalized().cross(u); v = [p + (u * math.cos(math.tau * i / n) + w * math.sin(math.tau * i / n)) * q for p, q in ((a, r), (b, r if r1 is None else r1)) for i in range(n)]; return solid("rod", v, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n)), tuple(range(n, 2 * n))], mat, True)

def sack(x, y, z, size, turn):
    """A full bag of coarse cloth with a string around its neck."""
    if "sack" not in kit._made:
        from mathutils import noise; v = []; n, m = 48, 30; tied = lambda t: 1.0 if t < .80 else 1 - .80 * float(folk.smooth(.80, .90, t)) + .45 * float(folk.smooth(.92, 1.0, t))
        for j in range(m + 1):
            t = j / m; along = -1 + 2.35 * t
            for i in range(n):
                b = math.tau * i / n; r = (math.sin(math.pi * min(1, t / .92)) ** .55 if t < .80 else math.sin(math.pi * .80 / .92) ** .55 * tied(t)); p = Vector((math.cos(b) * r, along, math.sin(b) * r)); q = noise.noise(p * 1.7 + Vector((3, 0, 0))) * .13 + noise.noise(p * 4.5) * .05 + .05 * math.sin(b * 9) * float(folk.smooth(.55, .85, t)); v.append((p.x * (1 + q), p.y, p.z * (1 + q)))
        me = bpy.data.meshes.new("sack"); me.from_pydata(v, [], [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(m) for i in range(n)]); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.materials.append(flat("sack", "8a7450", .9, weave=2, wear=.4, bumps=.7)); kit._made["sack"] = me
    o = bpy.data.objects.new("sack", kit._made["sack"]); S.collection.objects.link(o); o.location = (x, y, z); o.scale = size; o.rotation_euler = turn; return o
def raid():
    """Masks in the stores: tanks burn behind the wall, and people run off with sacks and boxes."""
    kit.light(night=1, awake=.12, dirt=1.2, wet=.55, owner="8a5a20", cloth="2a3044", power=.6); slab(-90, 90, -10, 160, 0, "concrete", "6a6460", .7); iron = flat("iron", "2a2826", .5, .7, wear=.4)
    houses([("refinery", 34, 92, 0, "6a6a70"), ("helium_tank", -21, 66, 0, "8a8f96"), ("helium_tank", 14, 74, 0, "8a8f96"), ("pipes", -4, 58, 0, "6a6a70"), ("pipes", 20, 58, 0, "6a6a70"), ("workshop_a", -46, 60, 55, "5a5a60"), ("workshop_c", 40, 46, -40, "6a6058"), ("stacks", -2, 128, 0, "5a5450")]); [put("fort_wall", i * 24, 108, 0, 0, 1, "5a5f66") for i in range(-3, 4)]
    # The gate of the store: two leaves of steel, one of them torn off.
    for e in (-1, 1): block(e * 8.2, 22, 0, 6.4, 1.2, 6.2, "concrete", "7a746c"); block(e * 5.3, 21.8, 0, .7, 1.5, 7.2, "armor", "5a5f66"); lathe(e * 5.3, 21.0, [(.1, 7.2), (.08, 7.9)], iron, 10); lantern(e * 5.3, 21.0, 8.1, "ff7a4a", 260, .2)
    block(0, 21.9, 6.5, 11.3, 1.0, .8, "armor", "5a5f66"); g = block(-3.2, 20.4, 0, 4.4, .18, 6.0, "corrugated", "6a4a3a", 38); g = block(0, 0, 0, 4.4, .18, 6.0, "corrugated", "6a4a3a"); g.location = (4.4, 17.6, .1); g.rotation_euler = (math.radians(88), 0, .7)
    put("hauler", 10.5, 15.5, 0, 38, .72, "5a3a2a")
    d = random.Random(5)
    for k in range(9): x, y = -19 + d.uniform(-7, 7), 63 + d.uniform(-3, 3); flame(x, y, 8 + d.uniform(0, 8), d.uniform(7, 12), d.uniform(10, 20), k, 2.6)
    for k in range(5): flame(12 + d.uniform(-4, 4), 70, 6 + d.uniform(0, 5), d.uniform(4, 7), d.uniform(6, 10), 20 + k, 2.2)
    smoke(-19, 66, 14, 34, 74, .09, "4a4240", 2, (.30, 0), 1.0, ("ff5a1a", .5)); smoke(13, 74, 12, 18, 50, .08, "4a4240", 7, (.25, 0), 1.0, ("ff5a1a", .35)); point(-17, 56, 17, "ff8a3a", 190000, 5); point(11, 62, 12, "ff8a3a", 52000, 3); area((-4, 52, 20), (0, 0, 0), 30, 16, "ff8a44", 30000)
    run_ = lambda q, up=0: folk.P(ll=(.75 - q, .35 + q, 0), lr=(-.45 + q, .95 - q * .5, .5), al=(1.76, .36, 1.70, -.02) if up else (.25, .30, 2.0, .9), ar=(.70 - q, .12, 1.25, .25), sp=(.20, -.08 + q * .2, 0, -.10), drop=.03); mask = "241c1a"
    for f, x, y, yaw, q, own, load in (("miner_m", -1.35, 6.2, 12, 0, .3, 1), ("red_man", .95, 7.6, -8, .9, .5, 2), ("red_woman", 1.75, 4.9, -14, .1, .9, 0), ("docker_m", -3.1, 9.4, 20, .8, .1, 1), ("miner_m", 3.6, 10.6, -14, .2, .7, 2), ("red_man", -.3, 12.6, 4, .7, .2, 1), ("docker_m", -4.8, 13.8, 26, .1, .6, 1)):
        folk.stand(f, x, y, 0, yaw, mask, run_(q, load), own); t = math.radians(yaw); up_ = lambda a, b: (x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t)); X, Y = up_(.24, .06)
        if load == 1: sack(X, Y, 1.50, (.21, .33, .19), (.3, .5, t))
        elif load == 2: X, Y = up_(.25, .02); crate(X, Y, 1.42, .5, .30, yaw + 90, "6a4a2a")
        else: a_, b_ = (hand(f, x, y, 0, yaw, run_(q), own, e)[0] for e in (True, False)); c = (a_ + b_) / 2; sack(c.x + .10 * math.sin(t), c.y - .10 * math.cos(t), c.z + .05, (.17, .25, .19), (.2, .3, t + 1.5))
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
def swung(figure, x, y, z, yaw, paint, pose, own):
    """Somebody who swings a pickaxe with both hands."""
    folk.stand(figure, x, y, z, yaw, paint, pose, own); a, b = (hand(figure, x, y, z, yaw, pose, own, k)[0] for k in (True, False)); m = (a + b) / 2; pick(m.x, m.y, m.z, yaw, .30)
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
    rest = folk.P(ll=(1.48, 1.62, 0), lr=(1.34, 1.30, 0), al=(.60, .16, .80, .55), ar=(.55, .14, .85, .60), sp=(.22, 0, 0, .06)); strike = folk.P(ll=(.40, .30, 0), lr=(-.25, .15, 0), al=(1.75, .02, .70, .35), ar=(1.95, .02, .55, .30), sp=(.10, .15, 0, .10)); low = folk.P(ll=(.35, .45, 0), lr=(-.15, .30, 0), al=(.85, .03, .45, .25), ar=(.70, .03, .60, .30), sp=(.35, .12, 0, .05)); dust = "5a4032"
    crate(-.62, 3.0, up(-.6, 3), .66, .42, 8, "5a4028"); lid = box(0, 0, .435, .70, .52, .03, wood, .006); lid.location = (-.62, 3.0, up(-.6, 3)); lid.rotation_euler = (0, 0, math.radians(8)); folk.stand("miner_m", -.62, 2.94, up(-.6, 3) - .02, 6, dust, rest, .35, 1.0); folk.stand("miner_f", .30, 3.75, up(.3, 3.7), 4, "4e3a30", folk.P(al=(.10, .06, .35, .2), ar=(.55, .05, 1.35, .75), sp=(.03, 0, 0, .02)), .6); folk.stand("red_man", -1.72, 4.3, up(-1.7, 4.3), 16, "6a4836", "stands", .2); folk.stand("miner_m", 2.15, 4.2, up(2.1, 4.2), -14, "523a2e", "waits", .8); swung("miner_m", -3.05, 7.0, up(-3.05, 7.0), -118, dust, strike, .5); swung("miner_m", 2.2, 8.6, up(2.3, 8.6), 125, "4e3a30", strike, .9); folk.stand("miner_f", -1.2, 10.4, 0, 170, dust, low, .4); folk.stand("miner_m", .3, 11.6, 0, 185, dust, "walks", .1); folk.stand("red_woman", -.85, 6.4, up(-.8, 6.4), 12, "6a4234", "hands", .4)
    a = hand("red_man", -1.72, 4.3, up(-1.7, 4.3), 16, "stands", .2)[0]; pick(a.x, a.y, a.z + .05, 16, math.pi - .10, (a.z + .05 - up(a.x, a.y)) / .98)     # he leans on his own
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
def burst(at, n, power=60, reach=1.0, seed=1, tint=("fff0c8", "ffc060", "ff8428"), fall=1, wide=1):
    """Sparks that fly from one point in all directions, thin and long. fall=0 is for the space between the worlds."""
    d = random.Random(seed); at = Vector(at); fly = [[], [], []]
    for _ in range(n):
        v = Vector((d.gauss(0, 1), d.gauss(0, 1), d.gauss(.35, 1))).normalized() * reach * d.random() ** 1.6; a = at + v * .25 - Vector((0, 0, .1 * v.length ** 2)) * fall; b = at + v * (.25 + .28 * d.random() + .12) - Vector((0, 0, .35 * v.length ** 2)) * fall; e = (b - a).cross(Vector((0, 1, 0))).normalized() * d.uniform(.0012, .0035) * wide; fly[d.randrange(3)] += [tuple(a - e), tuple(a + e), tuple(b + e * .3), tuple(b - e * .3)]
    for k, t in enumerate(tint): solid("sparks", fly[k], [(q, q + 1, q + 2, q + 3) for q in range(0, len(fly[k]), 4)], plain(f"burst{k}{t}", t, 1, 0, power * (1, .6, .35)[k]))
LUNGE = folk.P(ll=(.95, 1.05, 0), lr=(-.62, .10, .5), al=(-.75, .35, .35, .1), ar=(1.45, .06, .10, 0), sp=(.24, -.25, .10, -.12), drop=.17); PARRY = folk.P(ll=(.45, .55, 0), lr=(-.42, .40, .4), al=(-.55, .50, .60, .2), ar=(1.62, .22, .80, .35), sp=(-.08, .22, -.05, .02), drop=.06); HIGH = folk.P(ll=(.62, .70, 0), lr=(-.55, .20, .5), al=(.55, .55, .55, .1), ar=(2.55, .20, .55, .15), sp=(.10, .22, 0, -.06), drop=.09); LOW = folk.P(ll=(1.05, 1.35, 0), lr=(-.50, .75, .7), al=(-.45, .55, .40, .1), ar=(1.05, .30, .45, .20), sp=(.10, -.18, .05, -.18), drop=.21)
def fighter(figure, x, y, yaw, paint, pose, own, way=None, bend=(0, 0, 1), long=1.25, z=0, glow=0): folk.stand(figure, x, y, z, yaw, paint, pose, own); a, w = hand(figure, x, y, z, yaw, pose, own); return a, razor(a, way or w, bend, long, glow=glow)

def ring(audience=True, near=6.2):
    """The floor on which two Golds fight: white marble with a circle of gold, and rising seats around it. Its middle is at 0, 0."""
    white = marble("white", "ece6da", "ddd5c6", "a09078", .5, .42, .5); dark = marble("dark", "2c2622", "201c1a", "a08050", .3, .14, .5); seat = marble("seat", "b8ac98", "a89c86", "7a6c58", .4, .35, .4)
    white.node_tree.nodes["Principled BSDF"].inputs["Coat Weight"].default_value = 0; lathe(0, 0, [(.01, 0), (9.6, 0)], white, 160, cap=False); lathe(0, 0, [(9.6, .02), (10.6, .02)], dark, 160, cap=False)      # each flat piece for itself: a side in the same piece would bend its light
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
    lamps_over(); air(.010, "ffe8cc", (-11, 11, -7, 22, 0, 16), .45); eye((.15, -5.6, 1.15), (-.20, 0, 1.16), 63)      # both beside whoever presents, who stands at the left, and above the words
def duel_2():
    """One is on a knee and still holds the other off."""
    ring(lambda x, y: y > 2 and abs(x - y * .35) < y * 1.3); a, _ = fighter("gold_officer", -.95, .10, 82, "6d1522", HIGH, .5, (.78, -.10, -.42), (0, 0, 1), 1.25); b, _ = fighter("gold_officer", 1.0, .0, -92, "dcd6c8", folk.P(lr=(1.42, 1.50, 0), ll=(-.04, 1.60, .9), drop=.435, al=(-.30, .55, .45, .1), ar=(1.95, .20, .65, .45), sp=(-.08, .10, 0, -.26)), .15, (-.72, -.08, .56), (0, 0, 1), 1.2); hit = (.36, -.02, 1.98); burst(hit, 110, 32, .6, 8); point(*hit, "ffd8a0", 24, .05)
    lamps_over(-1); air(.012, "ffe8cc", (-11, 11, -7, 22, 0, 16), .45); eye((-1.6, -5.0, 1.25), (-.22, 0, 1.16), 63)
def lamps_over(side=1):
    spot((side * 3.4, -1.6, 12), (0, 0, .8), 30, "ffe9c4", 11000, .35, .6); spot((-side * 7, 6.5, 11), (0, 0, 1), 26, "9fbcff", 14000, .4, .5); spot((side * 6, 7.5, 11), (0, 0, 1), 24, "ffcf90", 9000, .4, .5); area((0, 12, 15), (0, 16, 4), 26, 6, "ffd8a8", 1500); world("2a2a38", .22)
def circuit():
    """The ring from above, before the first blow."""
    ring(lambda x, y: y > -6); kit.light(owner="d8a83c", cloth="6d1522", charge="d8a83c")
    for x, yaw, f, t, o in ((-1.5, 90, "gold_officer", "e6e0d2", .3), (1.5, -90, "gold_officer_f", "15151b", .7)): salute = folk.P(ar=(.95, .10, 1.45, .35), al=(.05, .10, .2, .1)); fighter(f, x, 0, yaw, t, salute, o, (.05, 0, 1), (1 if x < 0 else -1, 0, 0), 1.2)
    folk.stand("white_m", .75, 5.6, 0, 0, "f1ede2", "calls", .4); [folk.stand("violet_f", e * 6.4, 6.6, 0, e * -30, "a24f8e", "bears", .4) for e in (-1, 1)]
    for k in range(-2, 3): a = k * .42; put("banner_long", math.sin(a) * 21.2, math.cos(a) * 21.2, 15.4, -math.degrees(a), .42)
    for k in range(10): a = math.tau * k / 10 + .3; spot((math.sin(a) * 9.5, math.cos(a) * 9.5, 17), (math.sin(a) * 1.5, math.cos(a) * 1.5, 0), 26, "ffe6c0", 5200, .3, .4)
    spot((0, -4, 19), (0, 0, 0), 62, "fff0d8", 26000, .4, .5); area((0, 14, 17), (0, 17, 5), 30, 8, "ffd8a8", 3600); world("2a2a38", .22); air(.008, "ffe8cc", (-21, 21, -14, 21, 0, 18), .3); eye((-1.6, -11.6, 4.4), (-.55, 0, 1.16), 52)      # whoever presents stands at the left and the words lie at the bottom: the two are above and to the right of that

def shard(x, y, z, sx, sy, sz, mat, d):
    """A piece of a broken wall, with flat sides and sharp edges where it broke."""
    k = d.randrange(16); key = ("shard", k, mat.name)
    if key not in kit._made:
        q = random.Random(k * 7 + 1); b = bmesh.new(); [b.verts.new([math.copysign(.5 * abs(c) ** .45, c) for c in (q.uniform(-1, 1), q.uniform(-1, 1), q.uniform(-1, 1))]) for _ in range(13)]; r = bmesh.ops.convex_hull(b, input=b.verts); bmesh.ops.delete(b, geom=list({v for v in b.verts if not v.link_faces}), context="VERTS"); bmesh.ops.bevel(b, geom=b.edges[:], offset=.012, segments=1, affect="EDGES"); me = bpy.data.meshes.new("shard"); b.to_mesh(me); b.free(); me.materials.append(mat); kit._made[key] = me
    o = bpy.data.objects.new("shard", kit._made[key]); S.collection.objects.link(o); o.location = (x, y, z); o.scale = (sx, sy, sz); o.rotation_euler = (d.gauss(0, .45), d.gauss(0, .45), d.random() * 6); return o
def battle_1():
    """A Gold leads her soldiers over a barricade into a burning street."""
    kit.light(night=.25, awake=.10, dirt=1.4, wet=.35, owner="b8902e", cloth="8c1f1f"); slab(-60, 60, -12, 160, 0, "paving", "8a8078", 1); d = random.Random(6)
    houses([("block_c", -30, 26, 78, "b0a08c"), ("block_a", 33, 30, -84, "a89a88"), ("block_e", -32, 72, 90, "b8a894"), ("tower_b", 36, 84, -90, "a8a8a8"), ("spire_d", -26, 150, 0, "c0b49c"), ("tower_a", 24, 175, 0, "a8a8b0"), ("spire_b", -4, 230, 0, "b8b0a0"), ("fort_tower", -9, 120, 0, "8a8f96")]); concrete, plaster, brick = flat("rubble", "8e857a", .9, wear=.6, bumps=.6), flat("plaster", "b4a48c", .9, wear=.7, bumps=.5), flat("brick", "7a4632", .9, wear=.7, bumps=.6)
    heap = lambda x, y: 1.15 * math.exp(-((y - 7.2) / 1.2) ** 2) * (.55 + .45 * math.sin(x * 1.7 + 2)) * float(folk.smooth(1.25, 1.7, abs(x + .65)))
    n, m = 160, 40; solid("core", [(-13 + 26 * i / n, 4 + 6.4 * j / m, heap(-13 + 26 * i / n, 4 + 6.4 * j / m) * .88 - .06) for j in range(m + 1) for i in range(n + 1)], [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)], concrete, True)
    for k in range(620):
        u = d.uniform(.75, 1.02); x = d.uniform(-13, 13) if k % 2 else d.gauss(0, 3.4); y = 7.2 + d.gauss(0, 1.1); h = heap(x, y); r = d.uniform(.12, .55); shard(x, y, h * u + r * .12, r * d.uniform(1, 2.1), r * d.uniform(.7, 1.3), r * d.uniform(.45, .9), (concrete, plaster, concrete, brick)[k % 4], d)
    for k in range(700): x, y, r = d.uniform(-13, 13), 7.0 + d.gauss(0, 2.2), d.uniform(.02, .09); shard(x, y, 1.0 * math.exp(-((y - 7.2) / 1.0) ** 2) * (.55 + .45 * math.sin(x * 1.7 + 2)) * (0 if -1.9 < x < .6 else 1) * d.random(), r * 1.5, r, r, (concrete, plaster, brick)[k % 3], d)
    for k in range(22): x, y = d.uniform(-9, 9), d.uniform(6, 8.4); o = lathe(0, 0, [(.018, 0), (.018, d.uniform(.8, 2.2))], flat("rod", "4a2c1c", .7, .5), 6); o.location = (x, y, .2); o.rotation_euler = (d.gauss(0, .7), d.gauss(0, .7), 0)
    charge = folk.P(ll=(1.0, 1.0, 0), lr=(-.42, .55, .6), al=(-.55, .25, 1.0, .2), ar=(2.35, .22, .25, 0), sp=(.14, .12, 0, -.10), drop=.06); fighter("gold_knight_f", -.42, 4.9, 12, "8c1f1f", charge, .4, (.30, -.35, .92), (0, 1, 0), 1.3, .28); run_ = lambda q: folk.P(ll=(.85 - q, .45 + q, 0), lr=(-.45 + q, .95 - q * .5, .5), al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.18, 0, 0, -.12), drop=.05, holds=1); duck = folk.P(**folk.KL, al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.10, 0, 0, -.04), holds=1)
    for f, x, y, z, yaw, w, o in (("trooper", 1.25, 5.6, .35, -6, run_(0), .2), ("trooper_f", -1.9, 6.3, .55, 14, run_(.8), .5), ("trooper", 2.7, 7.4, 1.0, -4, run_(.5), .8), ("trooper", -3.3, 7.6, .8, 10, run_(.2), .35), ("trooper", -2.55, 3.4, 0, 16, duck, .6), ("trooper_f", 2.5, 3.0, 0, -20, duck, .1), ("trooper", .6, 9.6, .1, 0, run_(.9), .4), ("trooper", -1.2, 11, 0, 4, run_(.3), .7), ("trooper", 3.6, 11.4, 0, -6, run_(.7), .15), ("trooper", -4.4, 12.4, 0, 8, run_(.1), .9), ("gold_knight_helm", 1.6, 12.6, 0, 0, run_(.4), .5)): folk.stand(f, x, y, heap(x, y) * .92 - (.16 if y > 7 and y < 8 else 0), yaw, "4a4f56" if f[0] == "t" else "8c1f1f", w, o)
    pole = hand("trooper", -1.2, 11, 0, 4, run_(.3), .7)[0]
    for x, y, w, h in ((-16, 58, 9, 12), (17, 44, 7, 9), (-12, 30, 4, 5), (14, 88, 10, 13)): flame(x, y, .5, w, h, int(x + 40), 1.7); smoke(x, y, h * .5, w * 1.8, h * 5, .10, "5a5048", int(x + 50), (.25, 0), 1.0, ("ff6a2a", .22)); point(x, y - 3, h * .4, "ff8a3a", 9000 * w / 5, 2)
    smoke(4, 26, 0, 22, 9, .035, "a89888", 5); v = []
    for k in range(9): a = Vector((d.uniform(-9, 9), d.uniform(18, 46), d.uniform(2.5, 9))); w = Vector((d.uniform(-.3, .3), -1, d.uniform(-.02, .10))).normalized(); lathe_between(a, a + w * 3.2, .020, plain("tracer", "ffc070", 1, 0, 26), .006, 5)
    for x, y, z in ((-34, 150, 74), (-20, 138, 66), (30, 170, 88)): kit.ship("ripwing", (x, y, z), (.3, -1, -.08), 15, "4a4f58", "8c1f1f", "d0a040")
    sparks(170, (-9, 9), (3, 16), (.3, 6), "ffb050", 14, .018); k = (-.72, .40, .42); sky("52688e", "d8a884", k, "ffc890", 1.0, .65, "e0b498", "56586e", .85); sun([-q for q in k], "ffc68c", 4.4, .8); area((3, -4, 4), (-.4, 6, 1.2), 5, 4, "bccdf0", 420); air(.0042, "ffdcbc", (-60, 60, -8, 220, 0, 90), .5); eye((.55, -1.5, .82), (-.45, 7, 2.35), 55)

def boarding():
    """The first one steps through a glowing hole in the hull, into the hall of another ship."""
    kit.light(night=1, owner="8a929c", awake=.5, dirt=.5); hull = kit.flat("hullsteel", "6a7078", .42, .8, wear=.45, size=1.2); dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); lamp_ = plain("strip", "cfe2ff", 1, 0, 6); red = plain("alarm", "ff2a18", 1, 0, 14); end = 9.0
    floor = kit.Skin("deck"); p = floor.v(floor.n.new("ShaderNodeTexCoord").outputs["Object"]); x_, y_, z_ = floor.split(p); joint = ((x_ / 1.2).fract() - .5).abs().ramp(.485, .497).most(((y_ / 1.2).fract() - .5).abs().ramp(.485, .497)); grime = floor.noise(p, 1.6, 7); floor.bump(joint * -1, .5, .01); floor.set(Base_Color=floor.mix(joint, floor.mix(grime.ramp(.3, .7), "3a4048", "555c66"), "15181c"), Metallic=.7, Roughness=grime.ramp(.35, .65, .16, .46)); box(0, 2, -.1, 9, 26, .2, floor.m, 0); box(0, 2, 5.05, 9, 26, .2, dark, 0)
    for e in (-1, 1):
        for k in range(9):
            y = -5 + k * 1.75; prism([(e * 3.35, 0), (e * 4.3, 0), (e * 4.3, 5), (e * 2.5, 5), (e * 3.05, 3.9), (e * 3.55, 2.6), (e * 3.55, .9)][::e], y - .22, y + .22, hull, .03); box(e * 3.9, y + .87, 2.5, .12, 1.32, 5, dark, .01); box(e * 3.78, y + .87, 1.15, .10, 1.15, 1.6, hull, .03); box(e * 3.78, y + .87, 3.05, .10, 1.15, 1.7, hull, .03); box(e * 3.70, y + .87, 2.06, .05, 1.05, .07, lamp_, 0); [lathe_between((e * (3.72 - q * .10), y - .9, .30 + q * .16), (e * (3.72 - q * .10), y + .9, .30 + q * .16), .05, dark, None, 10) for q in range(2)]
        box(e * 1.5, 2, 4.93, .16, 26, .05, lamp_, 0)
    # The end wall with the hole: a rim that still melts, and drops that run down.
    from mathutils import noise; n = 480; R0 = 1.62; cz = 1.72; rad = lambda a: R0 * (1 + .05 * noise.noise(Vector((math.cos(a) * 2.2, math.sin(a) * 2.2, 3))) + .025 * noise.noise(Vector((math.cos(a) * 7, math.sin(a) * 7, 5)))); v, f = [], []
    for i in range(n): a = math.tau * i / n; c, q = math.cos(a), math.sin(a); k = 6 / max(abs(c), abs(q)); v += [(c * rad(a), end, cz + q * rad(a)), (c * k, end, cz + q * k), (c * rad(a), end + .5, cz + q * rad(a))]
    f = [(3 * i, 3 * ((i + 1) % n), 3 * ((i + 1) % n) + 1, 3 * i + 1) for i in range(n)]; solid("endwall", v, f, hull); hot = plain("cooling", "8a2408", 1, 0, 2.0); np = folk.np
    # The metal glows as long as it melts: white at the cut, red further out, soot around it, and some of it runs down the wall.
    N, wide = 1400, 2.3; q, p = np.meshgrid((np.arange(N) + .5) / N * 2 * wide - wide, (np.arange(N) + .5) / N * 2 * wide - wide); far, a = np.hypot(q, p), np.arctan2(p, q) % math.tau; steps_ = np.linspace(0, math.tau, 1441); around = lambda f: np.interp(a, steps_, [f(t) for t in steps_]); d = far - around(rad); rough_ = around(lambda t: noise.noise(Vector((math.cos(t) * 9, math.sin(t) * 9, 1)))) + .6 * around(lambda t: noise.noise(Vector((math.cos(t) * 31, math.sin(t) * 31, 2))))
    heat = np.exp(-np.maximum(d, 0) / (.040 * (1 + .75 * np.clip(rough_, -1, 1)))) + .28 * np.exp(-np.maximum(d, 0) / .16); r_ = random.Random(6)
    for _ in range(17): t = -math.pi / 2 + r_.uniform(-1.15, 1.15); x, y0, long, w = math.cos(t) * rad(t % math.tau), math.sin(t) * rad(t % math.tau), r_.uniform(.10, .46), r_.uniform(.007, .016); k = np.clip((y0 - p) / long, 0, 1); body = (p < y0 + .02) * (p > y0 - long); heat = np.maximum(heat, body * (1 - .75 * k) * np.exp(-((q - x - .008 * np.sin(p * 23 + x * 9)) / (w * (1 - .45 * k))) ** 2) + .9 * np.exp(-(((q - x) / (w * 1.25)) ** 2 + ((p - y0 + long) / (w * 1.9)) ** 2)) * .45)
    clear = folk.smooth(.004, -.004, d); heat = np.clip(heat, 0, 1) * (1 - clear); soot = .62 * np.exp(-np.maximum(d, 0) / .24) * (1 - clear); ramp_ = lambda h: h[..., None] ** 1.3 * lin("ff4a08")[:3] * 1.7 + h[..., None] ** 3.5 * lin("ff9a28")[:3] * 1.7 + h[..., None] ** 9 * lin("ffd890")[:3] * 2.2; rim = solid("rim", [(-wide, end - .006, cz - wide), (wide, end - .006, cz - wide), (wide, end - .006, cz + wide), (-wide, end - .006, cz + wide)], [(0, 1, 2, 3)], glowing("rim", ramp_(heat), np.repeat((1 - np.maximum(soot, heat * .9))[..., None], 3, 2), 1.0)); k = rim.data.uv_layers.new(name="uv"); k.data.foreach_set("uv", [c for w in rim.data.loops for c in (float(w.vertex_index in (1, 2)), float(w.vertex_index in (2, 3)))]); rim.visible_shadow = False
    # The cut itself, half a meter deep: hot in front, already dark behind.
    ring_ = lambda y, q: [(math.cos(math.tau * i / n) * rad(math.tau * i / n) * q, y, cz + math.sin(math.tau * i / n) * rad(math.tau * i / n) * q) for i in range(n)]; tube_ = lambda name, q, m: solid(name, ring_(end - .004, q) + ring_(end + .5, q), [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], m); tube_("cutface", 1, hull); u, p = np.meshgrid(np.linspace(0, math.tau, 1024), np.linspace(0, 1, 96)); wave = np.interp(u, steps_, [.5 + .5 * noise.noise(Vector((math.cos(t) * 12, math.sin(t) * 12, 8))) for t in steps_]); h = np.exp(-p / (.10 + .16 * wave)); o = tube_("cutglow", .997, glowing("cutglow", ramp_(h * .92), np.repeat((1 - h * .8)[..., None], 3, 2), .55)); k = o.data.uv_layers.new(name="uv"); k.data.foreach_set("uv", [c for f_ in o.data.polygons for w in f_.vertices for c in ((w % n or n * (n - 1 in f_.vertices)) / n, float(w >= n))])
    for b in (-4.4, 4.4): box(b, end + .1, 2.5, 4, .2, 6, hull, 0)
    for k in range(9): y = end + .6 + k * .9; lathe_ring_y(0, y, cz, 1.9, 2.4, .16, dark)
    cyl = [(math.cos(math.tau * i / 48) * 2.25, y, cz + math.sin(math.tau * i / 48) * 2.25) for y in (end + .4, end + 9) for i in range(48)]; solid("tube", cyl, [(i, (i + 1) % 48, 48 + (i + 1) % 48, 48 + i) for i in range(48)], hull); box(0, end + 5, cz - 1.62, 2.4, 9.4, .12, dark, 0); area((0, end + 8.6, cz + .4), (0, 0, cz), 2.6, 2.6, "dcecff", 1500); spot((0, end + 8, cz + 1.5), (0, 2, .5), 40, "dcecff", 9000, .5, .5)
    piece = lathe(0, 0, [(1.4, 0), (1.45, .05), (1.4, .16), (.02, .16)], hull, 64); piece.location = (1.05, end - 1.9, .02); edge = lathe(0, 0, [(1.41, .0), (1.46, .05), (1.41, .10)], hot, 64, cap=False); edge.location = (1.05, end - 1.9, .02)
    step_ = folk.P(ll=(.95, .75, 0), lr=(-.35, .40, .4), al=(-.35, .30, .75, .2), ar=(.95, .30, .55, .15), sp=(.16, -.10, .05, -.02), drop=.05); fighter("gold_knight_helm", -.05, end - .45, 6, "b8a070", step_, .5, (.55, -.45, .55), (0, 0, 1), 1.25, .24, .8); go = folk.P(ll=(.60, .30, 0), lr=(-.35, .55, .4), al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.12, 0, 0, -.04), drop=.03, holds=1)
    folk.stand("trooper", -.85, end + 1.4, .2, 6, "4a4f56", go, .3); folk.stand("trooper_f", .75, end + 1.9, .2, -4, "4a4f56", go, .7); folk.stand("gold_knight", .1, end + 3.2, .2, 0, "b8a070", "stands", .4)
    folk.stand("blue_m", 1.85, 4.9, 0, 168, "1f3f7a", folk.P(al=(1.25, .45, 1.6, .1), ar=(1.25, .45, 1.6, .1), sp=(-.10, 0, 0, -.05)), .3); folk.stand("blue_f", 2.55, 6.1, 0, 200, "2c5597", folk.P(ll=(-.2, .2, 0), lr=(.25, .30, 0), al=(1.1, .30, 1.5, .3), ar=(1.45, .25, 1.4, .2), sp=(-.14, .1, 0, 0)), .6)
    burst((-1.35, end - .1, .55), 120, 34, 1.1, 3); burst((1.2, end - .1, 2.9), 90, 34, 1.2, 5); smoke(0, end - .8, .0, 7.5, 3.4, .11, "a8a8b0", 4, (0, 0)); [ball(e * 3.3, 4.2, 4.3, .09, red) for e in (-1, 1)]; point(-3.0, 3.8, 4.1, "ff2a18", 160, .1); point(3.0, 3.8, 4.1, "ff2a18", 160, .1); point(0, end - .7, 1.7, "ff8a3a", 420, 1.0)
    for k in range(4): area((0, -3 + k * 3, 4.8), (0, -3 + k * 3, 0), 3, .4, "bcd4ff", 46)
    air(.016, "d8e0f0", (-3.4, 3.4, -5, end + 9, 0, 5), .6); world("1a2230", .06); eye((-.75, .2, 1.38), (.30, 8, 1.72), 55)
def lathe_ring_y(x, y, z, r0, r1, deep, mat, n=64):
    """A ring one looks through along y."""
    v = [(x + r * math.cos(math.tau * i / n), y + d, z + r * math.sin(math.tau * i / n)) for r, d in ((r0, 0), (r1, 0), (r1, deep), (r0, deep)) for i in range(n)]; return solid("ringy", v, [(j * n + i, j * n + (i + 1) % n, (j + 1) % 4 * n + (i + 1) % n, (j + 1) % 4 * n + i) for j in range(4) for i in range(n)], mat, bevel=.01)

def mutiny():
    """Somebody stands over the raised arms of an engine deck, and the crew changes sides."""
    kit.light(night=1, owner="8a929c", dirt=.8); hull = flat("hullsteel", "5e6670", .42, .8, wear=.5, size=1.2); dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); brass = flat("brass", "a07838", .35, .9, wear=.4); core = plain("core", "4aa0ff", 1, 0, 2.6)
    slab(-30, 30, -8, 60, 0, "vent", "6a6e74", .8); box(0, 27, 24, 60, 74, .6, dark, 0)
    for e in (-1, 1):
        for k in range(5):
            x, y = e * 11.5, 10 + k * 9.5; lathe(x, y, [(3.4, 0), (3.4, 1.2), (2.7, 1.6), (2.7, 3.4), (3.1, 3.8)], hull, 48); lathe(x, y, [(2.2, 3.8), (2.2, 13)], core, 40); [lathe(x, y, [(2.3, 4.6 + q * 1.8), (2.85, 4.7 + q * 1.8), (2.85, 5.3 + q * 1.8), (2.3, 5.4 + q * 1.8)], brass if q % 2 else hull, 48) for q in range(5)]; lathe(x, y, [(3.1, 13), (3.4, 13.6), (3.4, 24)], hull, 48); [lathe_between((x + math.cos(a) * 2.75, y + math.sin(a) * 2.75, 3.4), (x + math.cos(a) * 2.75, y + math.sin(a) * 2.75, 13.4), .13, dark, None, 8) for a in [math.tau * q / 8 for q in range(8)]]; point(x - e * 4.2, y - 1.5, 7, "7abaff", 1500, 1.5)
        for q in range(4): lathe_between((e * (6.6 - q * .7), -6, 15 + q * 1.1), (e * (6.6 - q * .7), 60, 15 + q * 1.1), .30 - .05 * q, (hull, brass, dark, hull)[q], None, 14)
    # The gallery over the crowd, and she who speaks from it.
    b = Build("8a8e94", .6); b.block(1.2, 17, 3.2, 30, 3.0, .25, "vent"); [b.bar((-13.8, 15.55, 3.45 + h), (16.2, 15.55, 3.45 + h), .06, .06, "steel") for h in (.55, 1.1)]; [b.block(-13.8 + k * 1.5, 15.55, 3.4, .07, .07, 1.1, "steel") for k in range(21)]; [b.block(x, 17, 0, .4, .4, 3.2, "rust") for x in (-9, -3, 4, 11)]; b.done("gallery")
    call = folk.P(al=(-.10, .35, .8, .7), ar=(2.45, .25, .45, .1), sp=(.02, .10, .05, -.02)); folk.stand("gold_officer_f", 1.6, 15.95, 3.45, -4, "e6e0d2", call, .3); folk.stand("gold_knight", 3.5, 17.0, 3.45, -10, "b8a070", "stands", .6); folk.stand("orange_m", -.2, 16.4, 3.45, 8, "b8642a", "fist", .5); folk.stand("blue_f", -1.6, 16.7, 3.45, 10, "2c5597", "cheers", .2); lathe_between((1.35, 15.6, 4.5), (1.35, 15.6, 5.02), .012, dark); ball(1.35, 15.6, 5.05, .045, dark)
    crowd("Orange Orange Red Blue Orange Green Gray", -8.4, 8.4, .4, 14.2, 118, 180, 30, "cheers raises fist cheers raises cheers stands", 0, lambda x, y: abs(x + .3) > .35 + max(0, 2.5 - y) * .45, look=(1.6, 17)); crowd("Orange Red Blue Brown", -8, 9, 19.5, 40, 60, 0, 30, "cheers raises fist waits", 0)
    for k in range(3): box(0, 14 + k * 14, 23.6, 13, .5, .1, plain("strip", "cfe2ff", 1, 0, 10), 0)
    spot((-4, 2, 20), (1.6, 16, 4.6), 15, "ffe6c0", 26000, .3, .5); area((0, 4, 21), (0, 7, 0), 14, 8, "a8c4f0", 5200); area((-3, -4, 6), (0, 8, 1.5), 6, 4, "ffd0a0", 700); area((0, 30, 20), (0, 16, 3), 16, 6, "ffc890", 3200); smoke(6, 40, 0, 18, 13, .02, "b0b8c8", 4); air(.006, "cfdcf4", (-24, 24, -6, 60, 0, 23), .5); world("1a2230", .10); eye((-1.0, -2.3, 2.05), (.75, 14, 4.1), 52)

def screen(x, y, z, wide, high, yaw, picture, power=3.0, frame=True, crop=(0, 0, 1, 1)):
    """A screen with a picture on it, whose light falls on whoever stands before it. crop = left, low, width, height."""
    m = bpy.data.materials.new("screen"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n["Principled BSDF"]; i = n.new("ShaderNodeTexImage"); i.image = picture; i.extension = "EXTEND"; l.new(i.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = power; b.inputs["Base Color"].default_value = (.01, .01, .01, 1); b.inputs["Roughness"].default_value = .12
    o = solid("panel", [(-wide / 2, 0, -high / 2), (wide / 2, 0, -high / 2), (wide / 2, 0, high / 2), (-wide / 2, 0, high / 2)], [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name="uv"); a, c, w, h = crop; u.data.foreach_set("uv", [q for k in o.data.loops for q in (a + w * (o.data.vertices[k.vertex_index].co.x / wide + .5), c + h * (o.data.vertices[k.vertex_index].co.z / high + .5))]); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(yaw))
    if frame: f = box(0, .13, 0, wide + .24, .22, high + .24, flat("darksteel", "2a2e34", .45, .8, wear=.4), .03); f.location = (x, y, z); f.rotation_euler = (0, 0, math.radians(yaw))
    return o
def helm_picture():
    """The helm of the Rising in flames, red as a stolen signal, with the lines of a bad picture."""
    np = folk.np; i = bpy.data.images.load(str(folk.ROOT / "assets/people/speaker_helm_loyal.webp")); w0, h0 = i.size; a = np.array(i.pixels[:], np.float32).reshape(h0, w0, 4); W, H = 640, 400; out = np.zeros((H, W, 3)); r = np.random.default_rng(4); v, u = np.mgrid[0:H, 0:W]; k = H * 1.42 / h0; X = ((u - W / 2) / k + w0 / 2).astype(int); Y = (v / k + h0 * .30).astype(int); ok = (X >= 0) & (X < w0) & (Y >= 0) & (Y < h0); q = np.zeros((H, W, 4)); q[ok] = a[Y[ok], X[ok]]
    def field(nx, ny): g = r.random((ny + 2, nx + 2)); p, t = u / W * nx, v / H * ny; i_, j_ = p.astype(int), t.astype(int); p, t = p - i_, t - j_; p, t = p * p * (3 - 2 * p), t * t * (3 - 2 * t); return (g[j_, i_] * (1 - p) + g[j_, i_ + 1] * p) * (1 - t) + (g[j_ + 1, i_] * (1 - p) + g[j_ + 1, i_ + 1] * p) * t
    heat = np.clip(1.25 - v / H * 1.15 + (field(7, 3) - .5) * 1.0 + (field(16, 7) - .5) * .6 + (field(34, 16) - .5) * .3 - .5 * np.clip(abs(u / W - .5) * 2 - .62, 0, 1), 0, 1.4); fire = np.stack([heat ** 1.1 * 1.0, heat ** 2.3 * .50, heat ** 5 * .12], 2); gray = (q[..., :3] @ [.3, .6, .1])[..., None]; green = np.clip(q[..., 1:2] - np.maximum(q[..., :1], q[..., 2:3]) * .82, 0, 1) * 3.2; body = np.clip(gray ** 1.5 * 1.5, 0, .55) * [1.0, .36, .12] * (1 - np.clip(green, 0, 1)) + np.clip(green, 0, 1) * [1.5, .62, .12] + [.012, .004, .002]; out = fire * (1 - q[..., 3:]) + body * q[..., 3:]; front = np.clip(heat - .98, 0, 1)[..., None] * [1.0, .42, .08]; out = out + front * 1.0; out *= (.80 + .20 * np.sin(v * math.pi / 2.0))[..., None]
    for _ in range(5): y = r.integers(20, H - 30); h = r.integers(3, 14); out[y:y + h] = np.roll(out[y:y + h], r.integers(-40, 40), 1) * 1.2
    return folk.image("helm", np.clip(out, 0, 1))
def pirate():
    """For two minutes a burning helm looks down from every screen of the city."""
    kit.light(night=1, awake=.22, dirt=1, wet=.95, power=.55, lamp="ffb878"); slab(-60, 60, -10, 150, 0, "paving", "6a6660", .6); helm = helm_picture()
    houses([("tower_e", -31, 40, 60, "8a8a94"), ("tower_b", 34, 44, -62, "8a8a94"), ("block_d", -31, 14, 82, "8e8478"), ("block_c", 32, 12, -86, "988a7a"), ("tower_a", 10, 84, 0, "7a8090"), ("tower_f", -30, 88, 0, "8a8a94"), ("tower_c", 44, 92, 0, "8a8a94"), ("spire_a", -4, 170, 0, "9a94a0")])
    # The great screen on its frame of steel, and all the others.
    dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); screen(1.2, 31, 13.2, 21, 13.1, 0, helm, 1.25); [box(x, 31.6, 5, .8, .8, 10, dark, .03) for x in (-7.5, 9.9)]; box(1.2, 31.6, 6.0, 20, .5, .5, dark, .03); [lathe_between((x, 31.8, 6), (x + e * 5.6, 31.8, .3), .16, dark) for x, e in ((-7.5, 1), (9.9, -1))]
    for x, y, z, w, yaw in ((-15.6, 24, 6.4, 5.4, 52), (-16.6, 17, 11.5, 4.6, 66), (17.2, 25, 7.0, 5.6, -50), (17.6, 17.5, 12.6, 4.8, -64), (-15.0, 45, 20, 8, 40), (19.0, 49, 24, 9, -40), (-13.4, 27.5, 13.6, 3.6, 46), (7.5, 70, 38, 13, 0), (-22, 78, 34, 11, 8)): screen(x, y, z, w, w * .625, yaw, helm, 1.4)
    for x, y in ((-6.2, 11.6), (8.6, 13.4)): box(x, y, 1.05, .5, .3, 2.1, dark, .02); screen(x, y - .2, 1.75, .95, .6, 0, helm, 1.6)
    crowd("Silver Copper Green Violet Brown Orange Gray Pink", -9, 9.5, 1.6, 17, 62, 180, 24, "stands waits stands hands", 0, lambda x, y: abs(x - .1) > .5 + max(0, 5 - y) * .35 and math.hypot(x + 6.2, y - 11.6) > 1 and math.hypot(x - 8.6, y - 13.4) > 1, look=(1.2, 34)); folk.stand("child_m", .55, 4.7, 0, 176, "b89a5a", folk.P(ar=(1.7, .15, .15, 0), sp=(-.05, 0, 0, -.2)), .3); folk.stand("silver_f", 1.15, 4.9, 0, 178, "54465c", "waits", .6); put("hover_car", -4.6, 6.6, .35, 160, 1, "8a2a2a"); put("hover_car", 5.4, 20, .35, -20, 1, "3a4a6a")
    for k in range(5): x = -12 + k * 6.2; lathe(x, 20 + k % 2, [(.09, 0), (.06, 5.6)], dark, 10)
    area((1.2, 30, 13), (0, 8, 1), 20, 12, "ff4a22", 5200); area((-7, -5, 8), (0, 8, 1), 8, 5, "6a86c4", 900); sky("060a18", "2a1c2c", None, clouds=.7, cloud="6a2c28", shade="0e1020", power=.55); smoke(0, 60, 0, 60, 24, .008, "a89098", 3); air(.0055, "e8c0b8", (-30, 30, -8, 120, 0, 60), .45); eye((-.35, -1.1, 1.72), (.85, 24, 7.2), 56)

# ------------------------------------------------------------ evenings of the high Colors

def candles(x, y, z, high, arms=5, watts=36):
    """A tall candelabra of gold."""
    lathe(x, y, [(.26, z), (.24, z + .05), (.07, z + .16), (.035, z + .4), (.05, z + high * .5), (.03, z + high * .55), (.035, z + high)], gold, 24); wax = plain("wax", "f0e2c4", .5); fire = plain("candle", "ffc060", 1, 0, 45)
    for k in range(arms):
        a = math.tau * k / arms + .3; r = .30 if k else 0; X, Y, Z = x + math.cos(a) * r, y + math.sin(a) * r, z + high - (.0 if k else -.18)
        if k: lathe_between((x, y, z + high * .82), (X, Y, Z), .014, gold)
        lathe(X, Y, [(.05, Z), (.055, Z + .02), (.02, Z + .03)], gold, 14); lathe(X, Y, [(.018, Z + .02), (.018, Z + .20)], wax, 10); b = ball(X, Y, Z + .25, .016, fire, 2.6, 8)
    point(x, y - .1, z + high + .35, "ffc478", watts, .12)
def chandelier(x, y, z, r, watts=900):
    """Rings of light under each other, with drops of glass."""
    fire = plain("candle2", "ffd088", 1, 0, 26); drop = plain("drop", "fff0d8", .08, .2, 1.0)
    for q, (k, h) in enumerate(((1, 0), (.68, .55), (.36, 1.0))):
        lathe(x, y, [(r * k - .03, z + h), (r * k + .03, z + h), (r * k + .03, z + h + .06), (r * k - .03, z + h + .06)], gold, 64); n = int(26 * k)
        for i in range(n): a = math.tau * i / n; X, Y = x + math.cos(a) * r * k, y + math.sin(a) * r * k; ball(X, Y, z + h + .17, .035, fire, 2.0, 8); ball(X, Y, z + h - .10, .022, drop, 2.6, 6)
        for i in range(4): a = math.tau * i / 4; lathe_between((x + math.cos(a) * r * k, y + math.sin(a) * r * k, z + h), (x, y, z + 2.2), .012, gold, None, 6)
    lathe_between((x, y, z + 1), (x, y, z + 9), .03, gold); point(x, y, z - .45, "ffce8c", watts, .5)
def gala():
    """Forty candelabra, one staircase, and somebody at the top of it."""
    white = marble("white", "ece4d6", "ddd2c0", "a08e74", .45, .20, .42); floor = marble("floor", "ded4c4", "cabda8", "6e6250", .3, .07, .5, 2.2); red = flat("carpet", "7a1220", .92, weave=1.2, wear=.1); kit.light(owner="d8a83c", cloth="5a1420", charge="e0b450", night=1); dark = marble("dark", "3a2c28", "2c211e", "b08a50", .3, .12, .5)
    box(0, 20, -.5, 60, 80, 1, floor, 0); n = 17; rise, run_ = .19, .46; y0 = 13.0; top = n * rise
    for i in range(n): w = 9.4 - 3.6 * (i / n) ** .7; box(0, y0 + i * run_ + 4, rise * (i + .5), w, 8, rise, white, .012); box(0, y0 + i * run_ + .23, rise * (i + 1) + .006, 2.7, .48, .014, red, 0); box(0, y0 + i * run_ - .006, rise * (i + .5) + .006, 2.7, .012, rise, red, 0)
    box(0, y0 + n * run_ + 6, top - .1, 34, 12, .2, white, 0); box(0, 11.2, .006, 2.7, 3.7, .012, red, 0); box(0, 4, .006, 2.7, 11, .012, red, 0); back = y0 + n * run_ + 11
    for e in (-1, 1):
        # The banister follows the steps, which grow narrower.
        for i in range(n): w = (9.4 - 3.6 * (i / n) ** .7) / 2 - .16; X = e * w; Y = y0 + i * run_ + .2; Z = rise * (i + 1); lathe(X, Y, [(.05, Z), (.09, Z + .10), (.045, Z + .34), (.085, Z + .60), (.05, Z + .74)], white, 16)
        q = [Vector((e * ((9.4 - 3.6 * (i / n) ** .7) / 2 - .16), y0 + i * run_ + .2, rise * (i + 1) + .80)) for i in range(n)]; [lathe_between(a, b, .075, gold, None, 10) for a, b in zip(q, q[1:])]; box(q[0].x, y0 - .15, .62, .5, .5, 1.25, white, .03); candles(q[0].x, y0 - .15, 1.25, 1.25, 6, 90)
        for i in range(7): X = e * (3.6 + i * 1.9); box(X, y0 + n * run_ + .15, top + .95, 1.9, .14, .12, gold, .02); [lathe(X + k * .38, y0 + n * run_ + .15, [(.05, top), (.085, top + .12), (.045, top + .4), (.08, top + .7), (.05, top + .9)], white, 14) for k in (-2, -1, 0, 1, 2)]
        for i in range(6): column(e * 9.2, 3 + i * 5.4, 11.8, .62, dark, gold); candles(e * 7.0, 3.6 + i * 1.8 if i < 5 else 3, 0, 1.75, 5, 34) if i < 5 else None
        for i in range(3): column(e * (4.6 + i * 4.4), back - 2.6, 8.6, .48, dark, gold, top)
        box(e * 12, y0 + n * run_ + 1.2, top / 2 - .1, 12, 2.4, top, white, 0); cloth(e * 5.6, back - .5, e * 8.2, back - .5, top, top + 9, 6, .16, flat("velvet", "5a1420", .7, weave=1)); put("banner_long", e * 9.2, 1.9 + 5.4 * 2, 10.4, 0, .34)
        crowd("Gold Gold Silver Violet Gold Pink", *sorted((e * 1.75, e * 8.4)), 3.4, 12.2, 26, 180, 90, "talks waits hands stands talks", 0, look=(0, 20)); crowd("Gold Silver Gold", *sorted((e * 3.8, e * 10)), y0 + n * run_ + .6, back - 3.2, 11, 0, 60, "talks waits hands", top)
    box(0, back, 8, 40, .5, 18, white, 0); emblem(0, back - .3, top + 5.6, 2.3, .3, gold, white, white, gold); box(0, 20, 13.2, 40, 60, .5, white, 0); [box(0, 2 + k * 5.4, 12.7, 20, .7, .7, gold, .04) for k in range(7)]
    folk.stand("gold_lady", .42, y0 + n * run_ + .35, top, -6, "a8182c", folk.P(al=(.25, .22, .85, .45), ar=(.55, .42, .55, .1), sp=(-.02, .06, .08, -.05)), .4); folk.stand("gold_lord", -.42, y0 + n * run_ + .45, top, 6, "14141a", folk.P(ar=(.30, .22, 1.15, .5), al=(-.05, .1, .2, .1), sp=(-.02, 0, -.08, -.04)), .6)
    chandelier(0, 8.2, 8.6, 1.7, 2100); chandelier(0, 16.5, 9.4, 1.5, 1700); spot((0, 4, 11.8), (0, y0 + n * run_, top + 1.2), 17, "fff0d4", 7600, .3, .5); area((0, -4, 7), (0, 8, 1), 8, 4, "ffd8a8", 460); area((0, back - 3, 12.6), (0, back - 2, 4), 14, 4, "ffd8a8", 900); world("30262a", .16); air(.0055, "ffe2bc", (-10, 10, -4, back - .5, 0, 13), .4); eye((-.75, -2.0, 1.72), (.10, 18, 3.75), 54)

def drama():
    """The opera about a House that burned its own city: a painted town in flames, one voice, and a dark hall."""
    red = flat("velvet", "6e1018", .75, weave=1.2); kit.light(night=1, awake=.5, owner="b8902e", power=.8, dirt=.8); wood = flat("boards", "4a3020", .45, wear=.4, size=1.2); seat = flat("seat", "4a0e16", .8, weave=1); dark = marble("dark", "241c1c", "1a1414", "8a6a3a", .3, .2, .5); white = marble("white", "d8ccb8", "c8baa2", "8c7a5e", .45, .24, .4); floor_y = 13.0
    for k in range(44): box(-8.6 + k * .4, 18.5, .95, .392, 12.4, .1, wood, .004)
    box(0, 12.3, .45, 20, .25, 1.02, dark, .02); [ball(-7.8 + k * 1.3, 12.62, 1.03, .10, plain("foot", "ffd090", 1, 0, 9), .8, 10) for k in range(13)]
    # The frame of the stage and its curtain.
    for e in (-1, 1):
        column(e * 9.7, 12.4, 12.2, .72, white, gold); cloth(e * 8.8, 12.9, e * 5.9, 13.3, 1.0, 11.4, 6, .22, red); [box(e * 13.4, 9.5 - k * 0, 3.4 + k * 3.3, 5.2, 7, .35, white, .05) for k in range(3)]
        for k in range(3): solid("front", [(e * 10.9, 6, 3.5 + k * 3.3), (e * 10.9, 13, 3.5 + k * 3.3), (e * 10.75, 13, 4.5 + k * 3.3), (e * 10.75, 6, 4.5 + k * 3.3)], [(0, 1, 2, 3)], gold); [folk.stand(*q) for q in [(dice.choice(("gold_lady", "gold_lord", "gold_officer", "silver_f")), e * (11.5 + .3 * (j % 2)), 7.0 + j * 1.2, 3.55 + k * 3.3 - .35, -e * 70 + 25 * e, dice.choice(("ece8de", "17171d", "6d1522", "1c2c4e")), "waits", dice.randrange(1, 8) / 8) for j in range(5)]]; point(e * 12.8, 9, 5.9 + k * 3.3, "ffc078", 70, .3); box(e * 16, 9.5, 5 + k * 3.3, .3, 7, 3.2, red, 0)
        lathe(e * 6.4, 13.0, [(.10, 6.0), (.16, 6.1), (.05, 6.3)], gold, 16)
    cloth(-9.2, 12.8, 9.2, 12.8, 9.3, 11.9, 16, .20, red); box(0, 12.45, 12.0, 20.8, .9, 1.5, white, .05); emblem(0, 11.95, 12.0, .95, .12, gold, white, white, gold); box(0, 12.6, 16, 34, .4, 7, dark, 0)
    # The town on the stage is small and made of boards, but it burns well.
    houses_ = [("spire_a", -3.6, 21.2, .046), ("spire_c", 3.9, 21.6, .050), ("tower_c", -5.6, 20.8, .044), ("tower_d", 1.5, 22.2, .050), ("palace_a", -1.3, 21.0, .060), ("spire_b", 6.2, 21.0, .036), ("tower_a", -7.6, 21.4, .050), ("block_a", 5.0, 19.9, .050), ("block_d", -4.4, 19.8, .050), ("tenement_a", 2.9, 19.9, .040), ("dome", .6, 20.6, .040)]
    for name, x, y, q in houses_: put(name, x, y, 1.0, 10 * x, q, "b8a488")
    for k in range(15): x = -8.2 + k * 1.17 + dice.uniform(-.3, .3); flame(x, 19.3 + .95 * (k * 2 % 3), .96, dice.uniform(1.6, 2.6), dice.uniform(1.8, 4.6), 30 + k, 1.4)
    backdrop("red.png", 0, 23.8, 1.0, 19, 10.5, .85); moon = kit.flat("moon", "e8c8a0", .8, glow=1.6); ball(4.7, 23.2, 8.2, 1.0, moon, 1, 32); smoke(0, 19.5, 1.0, 13, 5.5, .07, "b08878", 6); point(0, 19.6, 2.6, "ff7a30", 900, .8)
    # The singer, those who stand for the people of the town, and the hall.
    folk.stand("gold_officer", .15, 14.6, 1.0, 2, "b02030", folk.P(al=(.85, .75, .35, .0), ar=(1.45, .55, .30, .0), sp=(-.10, 0, 0, -.22)), .5); [folk.stand(f, x, y, 1.0, a, t, w, o) for f, x, y, a, t, w, o in (("violet_f", -3.4, 16.3, 30, "6b3a94", "raises", .3), ("violet_m", -4.4, 15.8, 40, "3a2a2a", "kneels", .6), ("pink_f", 3.5, 16.2, -30, "c9a0c4", "calls", .5), ("violet_m", 4.6, 15.7, -40, "4a3a2a", "looks", .2), ("violet_f", -2.3, 17.4, 20, "2f7f86", "calls", .8), ("violet_f", 2.4, 17.5, -20, "c08a3e", "raises", .7))]
    for r in range(7):
        y = 9.8 - r * 1.35; z = -.55 + .16 * r
        for i in range(22):
            x = (i - 10.5) * .84 + .42 * (r % 2)
            if abs(x - .1) < .42 and r > 2: continue
            box(x, y - .1, z + .55, .72, .12, 1.05, seat, .05); f, p = kit.RACK[dice.choice(("Gold", "Gold", "Silver", "Violet"))]; folk.stand(dice.choice(f.split()), x, y + .1, z - .02, 180 + dice.uniform(-8, 8), dice.choice(p.split()), dice.choice(("sits", "sits_l", "sits_r", "sits_up")), dice.randrange(1, 8) / 8)
    slab(-20, 20, -8, 12.3, -.6, "tiles", "3a2420", .2); spot((0, 1, 13.5), (.15, 14.6, 1.9), 9, "fff2da", 9000, .15, .35); spot((-7, 13.4, 10.5), (1, 17, 1.4), 40, "ff9a5a", 2600, .3, .6); area((0, 12.6, 1.0), (0, 14, 6), 14, .4, "ffc080", 240); area((0, 2, 15), (0, 6, 0), 16, 8, "ffc890", 300); world("241a20", .10); air(.0075, "ffd8b8", (-11, 11, -6, 23.5, -1, 15), .5); eye((-.45, -2.4, 2.35), (.12, 14.6, 3.9), 50)

def guest():
    """Somebody of high birth comes down from a shuttle at night, between two rows of guards."""
    kit.light(night=1, awake=.35, owner="b8902e", cloth="24395f", charge="e8d9b0", wet=.9, power=.8); slab(-80, 80, -10, 140, 0, "paving", "8a8c96", .4); [put("colonnade", k * 24, 47, 0, 0, 1.25, "c4bcae") for k in range(-3, 4)]; [put("banner_long", k * 9.6, 42.6, 11.4, 0, .5) for k in range(-3, 4) if k]; houses([("spire_c", -58, 150, 0, "b8b0a4"), ("tower_c", 44, 130, 0, "9aa0ac"), ("spire_a", 78, 180, 0, "b8b0a4"), ("palace_b", -70, 90, 0, "b8b0a4"), ("palace_a", 66, 92, 0, "b8b0a4"), ("tower_f", -26, 170, 0, "9aa0ac")])
    kit.ship("shuttle", (5.0, 20.4, 4.0), (-1, -.10, 0), 32, "3a4a6c", "b8b4a8", "c89a40", .45); hull = flat("hullsteel", "6a7484", .45, .7, wear=.4); lamp_ = plain("strip", "ffd49a", 1, 0, 1.2)
    o = solid("ramp", [(-1.55, 9.2, .02), (1.55, 9.2, .02), (1.55, 15.4, 2.35), (-1.55, 15.4, 2.35), (-1.55, 9.2, -.12), (1.55, 9.2, -.12), (1.55, 15.4, 2.10), (-1.55, 15.4, 2.10)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (3, 0, 4, 7), (2, 3, 7, 6)], hull); run_ = flat("carpet", "8a1a24", .92, weave=1.2, wear=.1); solid("carpet", [(-.95, 9.1, .06), (.95, 9.1, .06), (.95, 15.4, 2.40), (-.95, 15.4, 2.40)], [(0, 1, 2, 3)], run_); box(0, 4.0, .012, 1.9, 10.4, .024, run_, .005)
    for e in (-1, 1): lathe_between((e * 1.48, 9.3, .12), (e * 1.48, 15.3, 2.42), .03, lamp_)
    dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); [box(e * 1.72, 16.6, 3.75, .5, 2.6, 3.3, dark, .10) for e in (-1, 1)]; box(0, 16.6, 5.4, 3.94, 2.6, .45, dark, .10); box(0, 17.6, 3.75, 3.0, .1, 3.2, plain("door", "ffcf90", 1, 0, 1.6), 0); [lathe_between((x, 20.4, .0), (x * .9 + .5, 20.4, 3.0), .20, dark) for x in (-7, 9, 16)]
    slope = lambda y: .04 + (y - 9.2) * .372; walk = folk.P(ll=(.42, .30, 0), lr=(-.22, .45, .3), al=(-.15, .10, .35, .15), ar=(.20, .12, .55, .2), sp=(-.02, 0, 0, .04)); folk.stand("gold_lord", -.05, 11.0, slope(11.0), 0, "6a1f2a", walk, .55); folk.stand("gold_lady", -.55, 12.7, slope(12.7), 4, "dcd0b8", "walks", .4); folk.stand("silver_m", .62, 13.6, slope(13.6), -4, "39455a", "bears", .8); box(.62, 13.34, slope(13.6) + 1.06, .42, .30, .20, flat("chest", "4a2a1a", .5, wear=.3), .02)
    for e in (-1, 1):
        for j in range(5): x, y = e * 2.55, 1.6 + j * 1.75; folk.stand("palace_guard", x, y, 0, -e * 90, "2a3350", "halberd", .2 + .13 * j); halberd(x, y, 0, -e * 90)
        for j in range(5): folk.stand("gold_knight_helm", e * (4.8 + j * 1.5), 8.8 + .2 * j, 0, -e * 14, "8f7a4e", "stands", .3 + .1 * j) if e < 0 or j < 2 else None
        lathe(e * 4.3, 12.4, [(.14, 0), (.08, .3), (.06, 4.4)], dark, 12); lantern(e * 4.3, 12.4, 4.7, "ffd29a", 520, .24); spot((e * 13, 19, 13), (0, 11, 1.4), 26, "a8c4ff", 11000, .5, .5)
    folk.stand("gold_lord", .55, 2.1, 0, 178, "1b2946", folk.P(al=(.75, .55, .40, .0), ar=(.60, .45, .45, .0), sp=(.02, 0, 0, .04)), .7); folk.stand("gold_lady", -.62, 1.9, 0, 174, "e8dcc0", "hands", .4)
    area((0, 15.2, 5.1), (0, 9, 0), 2.6, .8, "ffd8a0", 260); area((-13, 3, 14), (1, 18, 4), 6, 6, "b8ccff", 2600); area((0, -5, 6), (0, 6, 1.4), 6, 4, "c0d0f4", 420); smoke(-5.5, 22, 0, 8, 3.5, .05, "c8d0e0", 4); smoke(5.5, 21, 0, 8, 3.2, .05, "c8d0e0", 9); sky("0a142e", "3a3a5a", None, clouds=.45, cloud="4a4a68", shade="10182c", power=.6); air(.006, "cfdcff", (-40, 40, -8, 90, 0, 30), .5); eye((1.35, -2.3, 1.62), (-.12, 12, 2.55), 46)

# ------------------------------------------------------------ marches

def standard(x, y, z, yaw, size=.95):
    """The standard of a House in the hand of somebody who stands with the pose halberd."""
    t = math.radians(yaw); a, b = -.36, -.12; put("standard", x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t), z, yaw, size)
MARCH = [dict(ll=(e * .48, max(0, -e) * .55 + .08, max(0, -e) * .35), lr=(-e * .48, max(0, e) * .55 + .08, max(0, e) * .35), al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.03, 0, 0, 0), drop=.045, holds=1) for e in (-1, 1)]
def cohort(x0, y0, across, deep, step, yaw=0, kind="trooper", tint="3f434a", z=0, keep=None, gait=None):
    """A square of soldiers who all put down the same foot."""
    walk = folk.P(**MARCH[0]) if gait is None else gait
    for j in range(deep):
        for i in range(across):
            x, y = x0 + (i - (across - 1) / 2) * step + dice.uniform(-.03, .03), y0 + j * step * 1.25 + dice.uniform(-.04, .04)
            if keep is None or keep(x, y): folk.stand(dice.choice((kind, kind, kind + "_f")) if kind == "trooper" else kind, x, y, z(x, y) if callable(z) else z, yaw + dice.uniform(-2, 2), tint, walk, .5)
def legions_1():
    """The legions come through the arch in the evening, their standards ahead."""
    kit.light(owner="d8a83c", cloth="7d1d20", charge="e0b450"); slab(-160, 160, -12, 420, 0, "paving", "bdb2a2", .25); put("great_arch", 0, 118, 0, 0, 1.5, "d8ccb8"); [put("victor", e * 30, 60, 0, 0, 1.1, "d8ccb8") for e in (-1, 1)]; [put("flag_pole", e * 15.5, 6 + j * 15, 0, -e * 90 + 90, 1.35) for e in (-1, 1) for j in range(7)]
    houses([(n, e * (58 + q), y, -e * 90, "cfc2ac") for n, e, y, q in (("palace_a", -1, 60, 6), ("palace_b", 1, 64, 6), ("spire_a", -1, 150, 0), ("spire_c", 1, 170, 6), ("palace_b", -1, 118, 10), ("palace_a", 1, 122, 10), ("spire_b", -1, 240, -8), ("spire_d", 1, 260, -12), ("tower_c", -1, 210, 40), ("tower_b", 1, 220, 40))])
    for i in range(7): x = (i - 3) * 1.75 + .15; y = 4.2 + abs(i - 3) * .55; folk.stand("gold_knight_helm" if i != 3 else "gold_knight", x, y, 0, 0, "94804f", "halberd", .2 + .1 * i); standard(x, y, 0, 0, .93)
    gait = folk.P(**MARCH[0]); [cohort(x, 9.0, 9, 20, 1.0, 0, gait=gait) for x in (-5.3, 5.3)]; cohort(0, 40, 20, 14, 1.0, 0, gait=gait); [cohort(e * 25, 10, 8, 16, 1.15, -e * 90, gait="guards") for e in (-1, 1)]; crowd("Gold Silver Copper Violet White", -40, -31, 12, 60, 70, 78, 30, "cheers hands raises stands", 0); crowd("Gold Silver Copper Violet White", 31, 40, 12, 60, 70, -78, 30, "cheers hands raises stands", 0)
    kit.ship("dreadnought", (-150, 640, 205), (.35, -1, 0), 330, "5a5450", "7a2020", "d0a040", .8); kit.ship("destroyer", (120, 520, 150), (-.2, -1, 0), 130, "5a5450", "7a2020", "d0a040", .8); [kit.ship("ripwing", (-20 + 13 * k, 150 - abs(k - 2) * 7, 62 - 3 * abs(k - 2)), (.1, -1, -.02), 9, "5a5450", "7a2020", "d0a040", 1) for k in range(5)]
    k = Vector((-.62, .62, .30)); sky("5a6ea0", "f0b078", tuple(k), "ffcf90", 1.0, .55, "ffd2a0", "8a7078", .75); sun(-k, "ffbe7c", 5.2, .8); area((3, -6, 5), (0, 5, 1.6), 9, 5, "c8d4f4", 620); air(.0022, "ffdcb0", (-120, 120, -8, 330, 0, 70), .55); eye((-1.35, -2.4, 1.25), (.75, 9, 3.2), 54)

def legions_2():
    """They go aboard while the light goes: two long rows, a ramp and a warm hold."""
    kit.light(night=.8, awake=.6, owner="b8902e", cloth="8a1f22", charge="f0dcae", wet=.7, power=.8); slab(-200, 200, -14, 500, 0, "paving", "7c7a7c", .5); hull = flat("hullpaint", "4c535e", .5, .6, wear=.6, size=.5); dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); steel_ = flat("deck", "4a4e56", .5, .7, wear=.6); lamp_ = plain("strip", "ffd9a0", 1, 0, 9); red = plain("alarm", "ff3a20", 1, 0, 18)
    def transport(X, Y, near):
        shape = lambda k, w, h, c: [(X + a * w, Y + k, 3.2 + b * h) for a, b in ((-1 + c, 0), (1 - c, 0), (1, c * 1.2), (1, 1 - c), (1 - c * 1.3, 1), (-1 + c * 1.3, 1), (-1, 1 - c), (-1, c * 1.2))]; rows = [shape(0, 7.2, 6.6, .20), shape(3, 8.0, 8.0, .22), shape(34, 8.0, 8.4, .22), shape(46, 5.0, 6.4, .3)]; v = [q for r in rows for q in r]; f = [(j * 8 + i, j * 8 + (i + 1) % 8, j * 8 + 8 + (i + 1) % 8, j * 8 + 8 + i) for j in range(3) for i in range(8)]; o = solid("hull", v, f + [tuple(range(24, 32))], hull, bevel=.05); o.data.update()
        # The stern is open: a frame around the hold, whose ribs are lit.
        w, h = 4.4, 4.6; z0 = 3.35; edge = rows[0]; hole = [(X - w, Y, z0), (X + w, Y, z0), (X + w, Y, z0 + h), (X - w, Y, z0 + h)]; out = [edge[7], edge[0], edge[1], edge[2], edge[3], edge[4], edge[5], edge[6]]; ring_ = out; solid("stern", hole + ring_, [(0, 1, 6, 5), (1, 7, 6), (1, 2, 8, 7), (2, 9, 8), (2, 3, 10, 9), (3, 11, 10), (3, 0, 4, 11), (0, 5, 4)], hull); solid("hold", [(X + a, Y + b, z0 + c) for b in (0, 26) for a, c in ((-w, 0), (w, 0), (w, h), (-w, h))], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], steel_)
        for k in range(8): y = Y + .3 + k * 3.2; [box(X + e * (w - .12), y, z0 + h / 2, .24, .3, h, dark, .02) for e in (-1, 1)]; box(X, y, z0 + h - .12, 2 * w, .3, .24, dark, .02); [box(X + e * (w - .30), y + 1.6, z0 + 2.9, .06, 2.0, .10, lamp_, 0) for e in (-1, 1)]
        for k in range(3): point(X, Y + 3 + k * 7, z0 + h - .8, "ffc888", 950 if near else 700, .6)
        o = solid("ramp", [(X - 3.6, Y - 11, .03), (X + 3.6, Y - 11, .03), (X + 3.6, Y + .1, z0), (X - 3.6, Y + .1, z0), (X - 3.6, Y - 11, -.2), (X + 3.6, Y - 11, -.2), (X + 3.6, Y + .1, z0 - .35), (X - 3.6, Y + .1, z0 - .35)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (3, 0, 4, 7), (2, 3, 7, 6)], steel_, bevel=.02); [box(X, Y - 10.6 + k * .55, .12 + k * .55 * (z0 / 11.1), 6.9, .06, .05, dark, 0) for k in range(20)]; [lathe_between((X + e * 3.5, Y - 10.8, .15), (X + e * 3.5, Y, z0 + .1), .05, lamp_) for e in (-1, 1)]; [lathe_between((X + e * 4.2, Y - .1, z0 + h - .3), (X + e * 3.6, Y - 5.4, z0 / 2 + .1), .06, dark) for e in (-1, 1)]
        for e in (-1, 1):
            c = [(1.0, 0), (1.9, .5), (2.2, 3), (2.2, 11), (1.7, 14), (1.0, 15)]; n = 40; v = [(X + e * 11.2 + math.cos(math.tau * i / n) * r, Y - 1 + d, 8.4 + math.sin(math.tau * i / n) * r) for r, d in c for i in range(n)]; solid("engine", v, [(j * n + i, j * n + (i + 1) % n, j * n + n + (i + 1) % n, j * n + n + i) for j in range(5) for i in range(n)], hull, True); lathe_ring_y(X + e * 11.2, Y - 1.25, 8.4, .95, 1.95, .5, dark); box(X + e * 9.0, Y + 6, 8.6, 3.6, 7, .8, hull, .1); q = ball(X + e * 11.2, Y - .2, 8.4, 1.0, plain("ember", "ff7a3a", 1, 0, 2.2), 1, 24)
            [lathe_between((X + e * 6.6, Y + y, 4.2), (X + e * 8.4, Y + y, .25), .28, dark) for y in (5, 30)]; [box(X + e * 8.4, Y + y, .16, 1.8, 2.2, .3, dark, .05) for y in (5, 30)]; ball(X + e * 6.3, Y - .1, 9.6, .16, red)
    transport(0, 25, True); transport(-44, 52, False); transport(43, 56, False); rise = lambda x, y: float(np_clip((y - 14) / 11.1, 0, 1)) * 3.32; up = folk.P(**{**MARCH[1], "sp": (.09, 0, 0, 0)}); [cohort(x, 1.4, 2, 28, 1.05, 180, z=rise, gait=up) for x in (-1.45, 1.25)]; [cohort(X, 16, 5, 22, 1.15, 180, z=0, gait=up, keep=lambda x, y, Y=Y: y < Y - 11) for X, Y in ((-44, 52), (43, 56))]
    folk.stand("gold_officer", 3.75, 3.5, 0, 202, "1a1a20", folk.P(ar=(1.50, .10, .10, .0), al=(-.38, .12, .62, .95), sp=(.02, .10, .04, -.03)), .4); folk.stand("gold_knight_helm", 5.9, 5.6, 0, 60, "94804f", "stands", .3); folk.stand("copper_f", 4.55, 4.9, 0, 40, "6d3b22", "bears", .6); q = box(0, 0, 0, .40, .28, .02, dark, .004); q.location = (4.55 + .36 * math.sin(math.radians(40)), 4.9 - .36 * math.cos(math.radians(40)), 1.14); q.rotation_euler = (0, 0, math.radians(40))
    for j in range(4): [put("flag_pole", e * 13.5, 4 + j * 9, 0, 90, 1.0) for e in (-1, 1) if j or e < 0]
    kit.ship("dreadnought", (150, 760, 250), (-1, -.25, 0), 360, "4a4c56", "7a2020", "d0a040", 1); kit.ship("destroyer", (-190, 560, 160), (-1, -.3, .02), 130, "4a4c56", "7a2020", "d0a040", 1); [kit.ship("assault", (-70 + 22 * k, 190 + 16 * k, 52 + 11 * k), (.3, 1, .35), 24, "4a4c56", "7a2020", "d0a040", 2.0) for k in range(4)]
    k = Vector((.55, .8, .10)); sky("26335e", "e08a58", tuple(k), "ffb070", .8, .6, "e88a60", "4a3c54", .62); sun(-k, "ff9a5c", 2.2, 1); area((-9, -7, 9), (0, 8, 1), 9, 7, "8ea6dc", 1500); spot((9, -4, 9), (4.4, 3.3, 1.4), 22, "ffe0b8", 1500, .3, .6); smoke(-9, 27, 0, 9, 4, .05, "b0a8b0", 4); smoke(9.5, 27, 0, 9, 3.6, .05, "b0a8b0", 8); air(.0035, "ffd0b0", (-120, 120, -10, 300, 0, 60), .5); eye((1.55, -3.6, 1.95), (.30, 16, 4.0), 56)
def np_clip(q, a, b): return max(a, min(b, q))

def helmet(x, y, z, turn, tint="b8904a", size=1.0):
    """The helmet of a knight without the knight. turn = three angles, as it lies."""
    np = folk.np; f = "gold_knight_helm"; V, *_ = folk.load(f); v, n, uv, u2, col, tri, K = folk.bend(f, folk.POSES["stands"], .4); up = V[:, 1] > 1.60 * K if K > .5 else V[:, 1] > 1.6; keep = up[tri].all(1); t = tri[keep]; used = np.unique(t); c = v[used].mean(0); kinds = (col[:, 3] * 16).astype(int); gold_, dark = flat("helmgold", tint, .28, .95, wear=.5, size=6), flat("helmdark", "14120f", .4, .4); idx = {int(q): i for i, q in enumerate(used)}; pts = [tuple((v[q] - c) * size) for q in used]; o = None
    o = solid("helmet", [(a, -d, b) for a, b, d in pts], [tuple(idx[int(q)] for q in w) for w in t], gold_); o.data.materials.append(dark); bright = col[:, :3].max(1); [setattr(o.data.polygons[i], "material_index", 1) for i, w in enumerate(t) if bright[w].mean() < .16]; o.location = (x, y, z); o.rotation_euler = [math.radians(a) for a in turn]; return o
def wreath(x, y, z, turn, r=.24, tint="d8a83c"):
    """A laurel of gold, open at the top, as it is worn on the head. turn = three angles, as it lies."""
    leaf = flat("laurel", tint, .26, .95, wear=.35, size=8); v, f = [], []
    for e in (-1, 1):
        for k in range(17):
            a = math.radians(-90 + e * (4 + k * 9.4)); c = Vector((math.cos(a), math.sin(a), 0)) * r; way = Vector((-math.sin(a), math.cos(a), 0)) * e
            for side in (-1, 0, 1):
                d = (way + c.normalized() * side * .75 + Vector((0, 0, .45 if side == 0 else .12))).normalized(); q = d.cross(Vector((0, 0, 1))).normalized(); up = q.cross(d); long, wide = r * (.36 - .008 * k), r * .075; n = len(v)
                v += [c, c + d * long * .45 + q * wide, c + d * long, c + d * long * .45 - q * wide, c + d * long * .5 + up * wide * .45]; f += [(n, n + 1, n + 4), (n + 1, n + 2, n + 4), (n + 2, n + 3, n + 4), (n + 3, n, n + 4)]
    o = solid("laurel", v, f, leaf); t = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn[2]), 4, "Z") @ Matrix.Rotation(math.radians(turn[0]), 4, "X") @ Matrix.Rotation(math.radians(turn[1]), 4, "Y"); o.matrix_world = t; ring_ = [Vector((math.cos(a), math.sin(a), -.004)) * r for a in [math.radians(-244 + 308 * k / 40) for k in range(41)]]
    for a, b in zip(ring_, ring_[1:]): lathe_between(t @ a, t @ b, r * .022, leaf, None, 8)
def massacre():
    """Nobody is left on the steps of the high house. The gates are open, and a golden laurel lies where it fell."""
    white = marble("white", "d8ccba", "c4b6a0", "7a6a58", .45, .22, .42); kit.light(night=1, awake=.12, owner="b8902e", cloth="7d1d20", charge="d8a83c", wet=.5); dark = flat("gate", "3a2a20", .5, .3, wear=.6); slab(-90, 90, -12, 60, 0, "tiles", "8a8078", .5); steps(11, 5.0, 26, 40, .17, .50, white, gold); top = 11 * .17
    for i in range(6): column((i - 2.5) * 5.2 + (.9 if i > 2 else -.9), 14.5, 12, .78, white, gold, top)
    for e in (-1, 1): box(e * 11.8, 19, top + 6.5, 17.4, 1.2, 13, white, 0); q = box(0, 0, 4.2, 3.0, .28, 8.4, dark, .04); q.location = (e * 3.05, 18.2 - (.0 if e < 0 else -.6), top); q.rotation_euler = (0, 0, e * math.radians(-62 if e < 0 else -38)); [setattr(k, "parent", q) for k in [box(0, -.17, 1.1 + 2.1 * j, 2.6, .06, 1.7, gold, .03) for j in range(4)]]
    box(0, 19, top + 10.9, 6.3, 1.2, 4.2, white, 0); box(0, 14.5, top + 13.2, 40, 4, 2.4, white, .05); emblem(0, 18.2, top + 10.2, 1.2, .2, gold, white, white, gold); solid("far", [(-30, 44, 0), (30, 44, 0), (30, 44, 34), (-30, 44, 34)], [(0, 1, 2, 3)], marble("dark", "2a1c18", "1c1412", "6a4a30", .3, .3, .5)); [column(e * 6.4, 24 + 6 * k, 11, .7, white, gold, top) for e in (-1, 1) for k in range(3)]; [column(e * 2.3, 37, 13, .85, white, gold, top) for e in (-1, 1)]; box(0, 32, top - .1, 30, 26, .2, white, 0)
    # What they left: the laurel, a torn banner, small lamps of the mines, one after the other up the steps.
    wreath(-.62, 6.02, .565, (48, 14, -10), .25); spot((-2.4, 2.4, 3.4), (-.62, 5.7, .5), 16, "ffd9a0", 260, .1, .7); torn = flat("banner2", "2c4470", .85, weave=1.4, wear=.3); np = folk.np; n, m = 240, 140; rise = lambda y: (min(11, max(0, math.floor((y - 5.0) / .5) + 1)) * .17); from mathutils import noise
    v = []
    for j in range(m + 1):
        for i in range(n + 1): b = j / m; a = i / n * (.80 + .13 * (noise.noise(Vector((j * .11, 1, 0))) + .30 * noise.noise(Vector((j * .5, 1, 0))))); x = 1.2 + 3.4 * b + .55 * a; y = 3.6 + 5.4 * a - .4 * b + .1 * noise.noise(Vector((a * 9, b * 9, 2))); k = sum(rise(y + .02 + .05 * q) for q in range(6)) / 6 + .02; v.append((x + .05 * math.sin(a * 21 + b * 4), y, k + .02 + .10 * abs(noise.noise(Vector((a * 3.2, b * 4, 0)))) + .035 * (1 + math.sin(b * 13 + a * 5))))
    solid("torn", v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)], torn, True)
    for x, y, q in ((-2.9, 4.2, 60), (2.4, 9.3, 44), (-1.9, 8.2, 44), (1.0, 11.4, 34), (-.7, 13.4, 40), (.9, 16.4, 50)): lantern(x, y, rise(y) + .13, "ffb050", q, .125, None, 16)
    lathe_between((-4.6, 6.1, .56), (-2.7, 7.0, .72), .022, flat("shaft2", "6a4a30", .5, wear=.3)); o = prism([(0, .02), (.26, -.12), (.30, .10), (.24, .26), (0, .14)], -.008, .008, steel, .003); o.location = (-4.45, 6.17, .60); o.rotation_euler = (math.radians(80), 0, math.radians(24))
    point(0, 27, 5, "ff8a3c", 1900, 1.5); smoke(1, 24, top, 10, 11, .09, "7a6a68", 5, (.25, 0), 1.0); smoke(-7, 16.5, top, 5, 12, .05, "6a6068", 8, (.3, 0)); k = Vector((-.5, -.35, .75)); sky("1a2444", "4a4660", None, clouds=.5, cloud="4a4458", shade="141a2c", power=.45); sun(-k, "9ab4f0", 1.0, 2); area((-6, -3, 6), (0, 6, 0), 6, 5, "9ab0e8", 420); air(.006, "d0c8d8", (-40, 40, -8, 42, 0, 26), .4); eye((-1.25, -.55, .80), (.42, 14, 2.55), 54)

def refuge():
    """A town that is on no map: houses in a hall of rock, lamps on wires, and two people who come home."""
    rock = stone("rock", "3a241a", "8a5a40", .5, .45); floor = stone("floor", "2a1a12", "6a4a34", .6, .22, .9); kit.light(night=1, awake=.75, dirt=.9, lamp="ffb868", power=.9); cave(lambda y: (40 + 4 * math.sin(y * .07), 30, 1), -14, 130, rock, 420, 360, 3.2, 7.0); solid("end", [(-90, 126, -14), (90, 126, -14), (90, 126, 60), (-90, 126, 60)], [(0, 1, 2, 3)], rock)
    lie = lambda x, y: 10.5 * float(folk.smooth(8, 40, abs(x - 1.5))) + 5.5 * float(folk.smooth(30, 110, y)) - 9.5 + 9.0 * float(folk.smooth(4.6, 2.6, y + .35 * abs(x) * (x < 0) + .9 * abs(x) * (x > 0))); up = ground(-46, 46, -8, 124, floor, .34, 420, lie); from mathutils import noise
    seen = []
    for k in range(170):
        x, y = dice.uniform(-36, 36), dice.uniform(13, 108)
        if abs(x - 1.5) < 3.3 + .03 * y or any(math.hypot(x - a, y - b) < 7.6 for a, b in seen): continue
        seen.append((x, y)); z = lie(x, y); yaw = (-90 if x > 1.5 else 90) * (.55 + .3 * dice.random()) * .8; put(dice.choice(("cave_home_a", "cave_home_b", "cave_home_c", "cave_home_a")), x, y, z - .5, yaw, dice.uniform(.88, 1.1), dice.choice(("c08a60", "b08060", "b88a64", "a87a5a")));
        if dice.random() < .5: put(dice.choice(("cave_home_b", "cave_home_c")), x + dice.uniform(-.8, .8), y + .4, z + 5.0, yaw + dice.uniform(-8, 8), .82, "b08464")
        if k % 3 == 0 and y < 70: lantern(x - math.copysign(3.4, x - 1.5), y - 3.2, z + 2.6, "ffb058", 420, .20)
    # Wires with lamps across the street, and a school with a big window.
    for y, h, n in ((15, 5.2, 9), (24, 6.0, 9), (35, 7.5, 10), (48, 9.5, 11), (64, 12, 11)):
        x0, x1 = -15, 18; wire = flat("wire", "1a1816", .6); q = [Vector((x0 + (x1 - x0) * i / 40, y + 1.5 * i / 40, h - 9.5 + 5.5 - 2.3 * 4 * (i / 40) * (1 - i / 40) + lie(1.5, y) + 9.5 - 4)) for i in range(41)]; [lathe_between(a, b, .016, wire, None, 6) for a, b in zip(q, q[1:])]
        for i in range(2, 39, 4): p = q[i]; ball(p.x, p.y, p.z - .16, .13, plain("bulb", "ffd08a", 1, 0, 22), 1, 12)
        point((x0 + x1) / 2, y, q[20].z - .5, "ffb868", 2600, 1.6)
    for k in range(46): x, y = dice.uniform(-38, 38), dice.uniform(20, 116); q = 22 + 6 * dice.random() - .010 * x * x; ball(x, y, q, .16, plain("star", "dff0ff" if k % 3 else "ffd9a0", 1, 0, 40), 1, 8)
    crowd("Red Red Brown Orange Child Miner", -3.0, 6.0, 10, 62, 66, 0, 330, "talks waits stands walks bears hands", lie, lambda x, y: abs(x - 1.5) < 3.0 + .03 * y); area((0, 40, 27), (0, 46, 0), 50, 60, "9ab8d8", 21000); area((0, 110, 24), (0, 80, 4), 40, 14, "ffb070", 9000)
    # The ledge, from which one sees it for the first time.
    folk.stand("red_man", -1.30, 1.35, up(-1.30, 1.35) - .04, 170, "6a4a3a", folk.P(al=(.62, .30, .35, .1), ar=(-.05, .10, .30, .1), sp=(.02, 0, .06, .10)), .4); folk.stand("child_f", -.72, 1.55, up(-.72, 1.55) - .04, 190, "a8563c", folk.P(ar=(1.55, .12, .10, 0), sp=(-.03, 0, 0, .05)), .6); folk.stand("red_wife", -2.12, 1.25, up(-2.12, 1.25) - .04, 164, "7d3a2c", "hands", .3); lantern(-2.62, 1.2, up(-2.62, 1.2) + .20, "ffb058", 26, .15); area((-6, -3, 5), (-1.5, 1.6, 1), 3, 3, "ffc890", 190)
    smoke(4, 74, -2, 60, 20, .006, "c8b0a0", 5); air(.0045, "f0d0b0", (-40, 40, -6, 120, -9, 34), .4); world("1a1418", .3); eye((.95, -3.2, 2.35), (-.10, 30, -1.2), 56)

def reins(a, b, sag, mat): q = [Vector(a).lerp(Vector(b), i / 14) - Vector((0, 0, sag * 4 * (i / 14) * (1 - i / 14))) for i in range(15)]; [lathe_between(c, d, .011, mat, None, 6) for c, d in zip(q, q[1:])]
def chariot(x, y, z=0):
    """A light car of gold and red leather on two wheels, seen from the front."""
    hide = flat("hide", "5a1418", .5, wear=.4); body = []; n = 40; R0 = .82
    for h, r in ((.70, .96), (.78, 1.0), (1.36, 1.03), (1.52, 1.07)): body += [(x + math.cos(math.pi * (1 + i / n)) * R0 * r, y + .35 + math.sin(math.pi * (1 + i / n)) * 1.05 * r, z + h + (.18 * math.sin(math.pi * i / n) if h > 1.3 else 0)) for i in range(n + 1)]
    f = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(3) for i in range(n)]; solid("tub", body, f, hide, True); top = body[-(n + 1):]; [lathe_between(a, b, .035, gold, None, 10) for a, b in zip(top, top[1:])]; low = body[:n + 1]; [lathe_between(a, b, .04, gold, None, 10) for a, b in zip(low, low[1:])]; box(x, y + .55, z + .70, 1.6, 1.7, .10, hide, .02)
    for k in range(5): a = math.pi * (1 + (k + .5) / 5); lathe_between((x + math.cos(a) * R0 * 1.03, y + .35 + math.sin(a) * 1.08, z + .74), (x + math.cos(a) * R0 * 1.10, y + .35 + math.sin(a) * 1.14, z + 1.50), .025, gold, None, 8)
    emblem(x, y - .80, z + 1.18, .25, .05, gold, gold, gold, gold)
    for e in (-1, 1):
        X = x + e * 1.16; n = 40; r = .60; ring_ = [Vector((X, y + .75 + math.cos(math.tau * i / n) * r, z + r + math.sin(math.tau * i / n) * r)) for i in range(n + 1)]; [lathe_between(a, b, .045, gold, None, 8) for a, b in zip(ring_, ring_[1:])]; hub = Vector((X, y + .75, z + r)); [lathe_between(hub, ring_[i * 5], .024, gold, None, 8) for i in range(8)]; ball(X, y + .75, z + r, .11, gold)
    lathe_between((x - 1.2, y + .75, z + .60), (x + 1.2, y + .75, z + .60), .05, steel); lathe_between((x, y - .5, z + .72), (x, y - 3.7, z + 1.18), .045, gold); lathe_between((x - 2.3, y - 1.75, z + .92), (x + 2.3, y - 1.75, z + .92), .035, gold)
def triumph_2():
    """Four white horses, and the one for whom the petals fall."""
    kit.light(owner="d8a83c", cloth="8a1a24", charge="e8c060"); slab(-160, 160, -14, 420, 0, "paving", "c8beb0", .2); put("great_arch", 0, 150, 0, 0, 1.5, "e0d6c4"); houses([(n, e * q, y, -e * 90, "ddd2c0") for n, e, y, q in (("palace_a", -1, 40, 52), ("palace_b", 1, 36, 52), ("palace_b", -1, 100, 52), ("palace_a", 1, 96, 52), ("spire_a", -1, 170, 46), ("spire_c", 1, 200, 50), ("spire_b", 1, 290, 20), ("spire_d", -1, 300, 26), ("tower_c", -1, 240, 60), ("tower_b", 1, 250, 70))])
    for e in (-1, 1): [put(dice.choice(("tree_a", "tree_b")), e * 15.5, 6 + j * 13, 0, dice.uniform(0, 360), .82, "ffffff") for j in range(8)]; [put("banner_long", e * 11.8, 12 + j * 13, 9.6, 0, .42) for j in range(6)]; [lathe_between((e * 11.8, 12.05 + j * 13, 0), (e * 11.8, 12.05 + j * 13, 10.2), .08, gold) for j in range(6)]; crowd("Gold Silver Copper Violet White Yellow Blue Green Brown Orange Child", *sorted((e * 5.6, e * 12)), .5, 46, 170, -e * 62, 40, "cheers raises hands cheers fist", 0); [folk.stand("trooper", e * 4.7, 2 + j * 4.2, 0, -e * 90, "4a4e56", "guards", .5) for j in range(9)]
    far = [(-2.15, .0, .10), (-.98, -.10, .62), (.98, .05, .36), (2.15, -.05, .86)]; hide = flat("rein", "3a1210", .5); ride = folk.P(ar=(2.35, .30, .25, .1), al=(.62, .10, 1.05, .22), sp=(-.02, 0, .04, -.05)); fist, _ = hand("gold_knight", 0, 4.55, .75, 3, ride, .4, False)
    for i, (x, y, q) in enumerate(far): kit.horse(x, y, 0, dice.uniform(-2, 2), q, .11 + .27 * i, "b01824"); [reins((x + e * .10, y + .1, 1.78), fist, .10, hide) for e in (-1, 1)]
    chariot(0, 4.2); folk.stand("gold_knight", 0, 4.55, .75, 3, "c8a050", ride, .4); laurel(0, 4.53, .75 + 2.05, 1.18); folk.stand("white_f", -.36, 5.15, .75, 4, "f1ede2", folk.P(ar=(1.9, .15, .7, .3), al=(.2, .1, .3, .1)), .3)
    for i in range(6): x = (i - 2.5) * 1.5; folk.stand("gold_knight_helm", x, 8.6, 0, 0, "94804f", "halberd", .2 + .1 * i); standard(x, 8.6, 0, 0, .92)
    cohort(0, 11.5, 8, 26, 1.05, 0); petals(900, (-9, 9), (-3, 26), (.1, 9), "b01c2a", .035); petals(700, (-6, 6), (-3, 20), (.012, .03), "b01c2a", .04); k = Vector((.62, -.48, .62)); sky("3a72b8", "e6dcca", tuple(k), "fff0d0", .6, .55, "ffffff", "a8b4cc", .85); sun(-k, "ffe8c4", 4.4, .6); area((-7, -6, 5), (0, 2, 1.6), 7, 5, "dfe8ff", 420); air(.0016, "fff4e4", (-60, 60, -10, 300, 0, 60), .5); eye((-.75, -5.6, 1.55), (.14, 5, 1.95), 55)

def triumph_1():
    """The Triumph from the balcony of a palace: all the city stands at the edge of one white street."""
    kit.light(owner="d8a83c", cloth="8a1a24", charge="e8c060"); slab(-160, 160, -14, 420, 0, "paving", "c8beb0", .2); put("great_arch", 0, 168, 0, 0, 1.5, "e0d6c4"); slab(-5.2, 5.2, -14, 165, .02, "tiles", "e4dccc", .2); [box(e * 5.3, 76, .03, .16, 178, .05, gold, 0) for e in (-1, 1)]
    houses([(n, e * q, y, -e * 90, "ddd2c0") for n, e, y, q in (("palace_a", -1, 34, 50), ("palace_b", 1, 30, 50), ("palace_b", -1, 96, 50), ("palace_a", 1, 90, 50), ("palace_a", -1, 156, 52), ("palace_b", 1, 150, 52), ("spire_a", -1, 210, 46), ("spire_c", 1, 230, 50), ("spire_b", 1, 330, 20), ("spire_d", -1, 330, 26), ("tower_c", -1, 270, 66), ("tower_b", 1, 280, 76))])
    for e in (-1, 1): [put(dice.choice(("tree_a", "tree_b")), e * 16.5, 8 + j * 13, 0, dice.uniform(0, 360), .8, "ffffff") for j in range(12)]; [put("banner_long", e * 13.2, 14 + j * 13, 10.6, 0, .46) for j in range(11)]; [lathe_between((e * 13.2, 14.05 + j * 13, 0), (e * 13.2, 14.05 + j * 13, 11.2), .08, gold) for j in range(11)]; crowd("Gold Silver Copper Violet White Yellow Green Brown Orange Child", *sorted((e * 6.6, e * 13)), -1, 62, 330, -e * 74, 36, "cheers raises hands cheers fist", 0); crowd("Silver Copper Violet White Brown Orange", *sorted((e * 6.6, e * 13)), 62, 150, 260, -e * 80, 20, "cheers raises", 0); [folk.stand("trooper", e * 5.9, 1 + j * 4.2, 0, -e * 90, "4a4e56", "guards", .5) for j in range(30)]
    ride = folk.P(ar=(2.35, .30, .25, .1), al=(.62, .10, 1.05, .22), sp=(-.02, 0, .04, -.05)); y0 = 17; fist, _ = hand("gold_knight", 0, y0 + 4.55, .75, 3, ride, .4, False); hide = flat("rein", "3a1210", .5)
    for i, (x, y, q) in enumerate(((-2.15, .0, .10), (-.98, -.10, .62), (.98, .05, .36), (2.15, -.05, .86))): kit.horse(x, y0 + y, 0, dice.uniform(-2, 2), q, .11 + .27 * i, "b01824"); [reins((x + e * .10, y0 + y + .1, 1.78), fist, .10, hide) for e in (-1, 1)]
    chariot(0, y0 + 4.2); folk.stand("gold_knight", 0, y0 + 4.55, .75, 3, "c8a050", ride, .4); laurel(0, y0 + 4.53, .75 + 2.05, 1.18); folk.stand("white_f", -.36, y0 + 5.15, .75, 4, "f1ede2", folk.P(ar=(1.9, .15, .7, .3), al=(.2, .1, .3, .1)), .3)
    for j in range(2): [(folk.stand("gold_knight_helm", (i - 2.5) * 1.5, y0 - 5.5 + j * 15, 0, 0, "94804f", "halberd", .2 + .1 * i), standard((i - 2.5) * 1.5, y0 - 5.5 + j * 15, 0, 0, .92)) for i in range(6)]
    for k in range(4): cohort(0, 36 + k * 27, 8, 15, 1.12, 0); [standard((i - .5) * 6, 34 + k * 27, 0, 0, .95) or folk.stand("gold_knight_helm", (i - .5) * 6, 34 + k * 27, 0, 0, "94804f", "halberd", .5) for i in range(2)]
    # The banner on the balcony itself, near enough to touch.
    lathe_between((-4.25, 4.5, 0), (-4.25, 4.5, 10.6), .055, gold); kit.ball(-4.25, 4.5, 10.7, .11, gold); put("banner_long", -3.2, 4.5, 10.25, 0, .29)
    petals(1500, (-10, 9), (0, 40), (.1, 13), "b01c2a", .05); petals(1200, (-6, 6), (0, 60), (.03, .05), "b01c2a", .05); k = Vector((.62, -.48, .62)); sky("3a72b8", "e6dcca", tuple(k), "fff0d0", .6, .55, "ffffff", "a8b4cc", .85); sun(-k, "ffe8c4", 4.4, .6); air(.0016, "fff4e4", (-60, 60, -10, 300, 0, 60), .5); eye((1.6, -5.5, 8.6), (-.5, 30, 2.6), 58)

# ------------------------------------------------------------ work, and those who stop it

def strike_2():
    """The docks stand still. Nobody lifts a crate, and somebody has painted a scythe on the largest container."""
    kit.light(night=.35, awake=.35, owner="b8902e", cloth="7d1d20", charge="d8a83c", dirt=1.1, wet=.8, power=.7); slab(-120, 120, -12, 46, 0, "paving", "6e6a68", .8); kit.water(-600, 600, 46, 1400, -2.4, "1a2a34", .22, 1.6)
    for x, y, yaw, q in ((-22, 38, 180, 1.0), (4, 40, 180, 1.18), (31, 37, 180, 1.0), (58, 40, 180, 1.0)): put("dock_crane", x, y, 0, yaw, q, "8a7a5c")
    kit.ship("hauler", (-34, 88, 7), (1, .05, 0), 92, "5a4a40", "8a6a34", "c89a40", .4); kit.ship("hauler", (96, 120, 8), (-1, .1, 0), 100, "4a5058", "6a3a30", "c89a40", .4)
    # The containers, and the sign on the largest of them.
    tints = ("8a3a26", "3a5a6a", "6a6a5a", "9a6a2a", "4a4e56", "6a2a24")
    def box_(x, y, z, yaw, tint, wide=6.1, high=2.6, deep=2.5):
        b = flat("tin" + tint, tint, .6, .35, wear=.75, size=1.1); t = math.radians(yaw); parts = [box(0, 0, high / 2, wide - .08, deep - .08, high - .08, b, .02)] + [box(-wide / 2 + .22 + k * .30, -deep / 2 + .02, high / 2, .15, .07, high - .34, b, .02) for k in range(int((wide - .3) / .30))] + [box(e * (wide / 2 - .06), f * (deep / 2 - .06), high / 2, .13, .13, high, b, .01) for e in (-1, 1) for f in (-1, 1)] + [box(0, f * (deep / 2 - .05), h, wide, .12, .15, b, .01) for f in (-1, 1) for h in (.08, high - .08)]
        for o in parts: o.location = (x, y, z); o.rotation_euler = (0, 0, t)
    for x, y, z, yaw, k in ((-9.6, 13.0, 0, 6, 3), (-9.4, 13.1, 2.62, 3, 0), (-10.2, 13.2, 5.24, 8, 4), (-3.0, 14.4, 0, 0, 2), (9.9, 13.4, 0, -7, 1), (10.3, 13.3, 2.62, -4, 5), (3.6, 14.6, 0, 0, 4), (-16.4, 10.5, 0, 34, 1), (-16.2, 10.4, 2.62, 30, 2), (16.6, 10.4, 0, -36, 3), (16.4, 10.7, 2.62, -32, 0)): box_(x, y, z, yaw, tints[k])
    box_(.35, 14.5, 2.62, 0, "5a2a22", 10.2, 3.1, 2.5); paint = flat("paint", "e8e0cc", .85, wear=.55, size=2.2); q = []
    for i in range(41): a = math.radians(200 - 215 * i / 40); w = .36 * math.sin(math.pi * (i / 40) ** .62) ** .8 + .015; q.append((math.cos(a) * 1.05, math.sin(a) * 1.05, w))
    v = [(.2 + x * (1 + s_ * w), 13.155, 4.42 + z * (1 + s_ * w)) for x, z, w in q for s_ in (0, -1)]; solid("sign", v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(40)], paint); solid("sign", [(-.91, 13.155, 4.26), (-.68, 13.155, 4.20), (-1.30, 13.155, 2.98), (-1.52, 13.155, 3.06)], [(0, 1, 2, 3)], paint); [solid("drip", [(x - .03, 13.15, z), (x + .03, 13.15, z), (x + .015, 13.15, z - h), (x - .015, 13.15, z - h)], [(0, 1, 2, 3)], paint) for x, z, h in ((-.5, 5.1, .7), (.35, 5.42, .55), (1.0, 5.0, .8), (-.95, 3.9, .5))]
    arms = folk.P(al=(.62, -.10, 1.72, 1.02), ar=(.62, -.10, 1.72, 1.02), sp=(-.04, 0, 0, -.02)); sit = (("docker_m", -3.6, 6.7, 14, "c2662a"), ("docker_f", -2.7, 6.9, -4, "a35424"), ("orange_m", 3.9, 6.6, -10, "4d5a68"))
    for f, x, y, yaw, t in sit: folk.stand(f, x, y + .15, 0, yaw, t, "sits", .4); box(x, y + .32, .235, .95, .62, .47, flat("wood", "8a6238", .75, wear=.7, size=3), .02)
    for f, x, y, yaw, t, w in (("docker_m", -1.55, 5.6, 6, "c2662a", arms), ("red_woman", -.62, 5.35, 2, "9a4a34", arms), ("docker_m", .35, 5.5, -2, "a35424", "stands"), ("docker_f", 1.35, 5.75, -6, "4d5a68", arms), ("orange_m", 2.45, 6.0, -8, "b8642a", "waits")): folk.stand(f, x, y, 0, yaw, t, w, dice.random())
    for k in range(3): folk.stand(("docker_m", "red_man", "docker_f")[k], -2.6 + k * 2.4, 14.3, (2.62, 5.72, 2.62)[k] if k == 1 else 2.62, 0, ("a35424", "7d3a2c", "c2662a")[k], ("stands", arms, "waits")[k], .3) if k == 1 else None
    crowd("Docker Docker Orange Red Brown", -8.5, 8.5, 7.6, 12.4, 58, 0, 40, "waits stands stands talks", 0); folk.stand("trooper", 2.30, 2.7, 0, 186, "3f434a", "guards", .5); folk.stand("copper_m", 1.45, 1.35, 0, 184, "6d3b22", "bears", .4); q = box(0, 0, 0, .34, .26, .02, flat("board", "2a221c", .6), .004); q.location = (1.47, 1.70, 1.12); q.rotation_euler = (-.3, 0, 0)
    [(lathe(e * 8.0, 9 + 0 * e, [(.10, 0), (.07, .5), (.05, 6.2)], flat("darksteel", "2a2e34", .45, .8, wear=.4), 12), lantern(e * 8.0, 9, 6.5, "ffd6a0", 700, .22)) for e in (-1, 1)]; k = Vector((-.72, .55, .16)); sky("48668e", "e8b07e", tuple(k), "ffd2a0", .9, .55, "f0c8a4", "68708a", .8); sun(-k, "ffc286", 3.6, 1); area((5, -6, 7), (0, 6, 1.4), 9, 6, "dfe4f4", 1500); area((-9, 1, 6), (0, 6.5, 1.3), 4, 4, "ffc48c", 1500); smoke(0, 60, 0, 160, 12, .005, "d8c8bc", 4); air(.0016, "f0dccc", (-110, 110, -10, 220, 0, 60), .4); eye((-.55, -3.3, 1.72), (.25, 9, 2.85), 54)

def docks_1():
    """A hauler is loaded, and every crate goes over the scales."""
    kit.light(night=.6, awake=.7, owner="b8902e", cloth="2a3a5a", charge="d8a83c", dirt=1, wet=.95, power=.9); slab(-160, 160, -12, 44, 0, "paving", "74706e", .7); kit.water(-700, 700, 44, 1600, -2.4, "14242e", .25, 1.5); dark = flat("darksteel", "2a2e34", .45, .8, wear=.4); wood = flat("wood", "8a6238", .75, wear=.7, size=3); lamp_ = plain("strip", "ffe0b0", 1, 0, 8)
    kit.ship("hauler", (22, 72, 10.5), (1, .18, 0), 116, "5a5e66", "9a6a2a", "d0a040", .5); kit.ship("hauler", (-120, 190, 14), (1, -.3, 0), 120, "4a5058", "7a3a30", "c89a40", .5); kit.ship("shuttle", (-29, 120, 40), (-.6, -1, .1), 22, "4a5058", "7a3a30", "c89a40", 1.4)
    for x, y, yaw, q in ((-30, 37, 180, 1.0), (14, 38, 180, 1.12), (76, 37, 180, 1.0), (-78, 38, 180, 1.0)): put("dock_crane", x, y, 0, yaw, q, "9a8a68")
    houses([("tower_e", -96, 420, 0, "8a8a94"), ("tower_a", -40, 460, 0, "8a8a94"), ("spire_a", 30, 520, 0, "9a94a0"), ("tower_c", 90, 470, 0, "8a8a94"), ("block_d", 150, 380, 0, "8a8a94"), ("tower_f", 200, 440, 0, "8a8a94"), ("tower_b", -170, 430, 0, "8a8a94")])
    [put("containers", x, y, 0, yaw, q, t) for x, y, yaw, q, t in ((-17, 20, 90, .72, "a87a54"), (-15, 34, 86, .72, "7a8a94"), (20, 24, -88, .72, "a86a4a"))]
    # The scales: a plate of steel with a great dial, and the crate that is not as heavy as it should be.
    box(1.2, 5.2, .11, 2.6, 2.2, .22, dark, .04); box(1.2, 5.2, .235, 2.3, 1.9, .03, flat("plate", "7a7e84", .4, .8, wear=.7, size=2), .01); box(2.75, 5.9, 1.15, .34, .34, 2.3, dark, .03); dial = lathe(0, 0, [(.02, 0), (.62, 0), (.66, .03), (.66, .14), (.02, .14)], gold, 48); dial.location = (2.75, 5.70, 2.45); dial.rotation_euler = (math.pi / 2, 0, 0); face_ = lathe(0, 0, [(.001, 0), (.56, 0)], plain("dial", "f6ecd4", .5, 0, 1.1), 48); face_.location = (2.75, 5.545, 2.45); face_.rotation_euler = (math.pi / 2, 0, 0)
    ink = flat("ink", "1a1612", .6); [lathe_between((2.75 + math.cos(a) * .42, 5.535, 2.45 + math.sin(a) * .42), (2.75 + math.cos(a) * .52, 5.535, 2.45 + math.sin(a) * .52), .010 if k % 3 else .018, ink, None, 6) for k, a in [(q, math.radians(210 - 240 * q / 12)) for q in range(13)]]; lathe_between((2.75, 5.525, 2.45), (2.75 - .36, 5.525, 2.45 + .24), .014, plain("needle", "b01a1a", .5), None, 6)
    def chest(x, y, z, sx, sy, sz, yaw=0):
        b = box(0, 0, sz / 2, sx, sy, sz, wood, .015); t = [b] + [box(0, f * sy / 2, h, sx + .02, .05, .09, flat("band", "5a3c22", .7, wear=.5), .008) for f in (-1, 1) for h in (.10, sz - .10)] + [box(e * (sx / 2 - .06), f * sy / 2, sz / 2, .09, .055, sz, flat("band", "5a3c22", .7, wear=.5), .008) for e in (-1, 1) for f in (-1, 1)] + [box(e * sx / 2, 0, h, .05, sy, .09, flat("band", "5a3c22", .7, wear=.5), .008) for e in (-1, 1) for h in (.10, sz - .10)]
        for o in t: o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(yaw))
    chest(1.15, 5.25, .25, 1.5, 1.1, 1.05, 5); [chest(*q) for q in ((-3.6, 6.6, 0, 1.3, 1, .95, 12), (-3.5, 6.7, .95, 1.1, .9, .8, -6), (-4.9, 7.2, 0, 1.3, 1, .95, -8), (-2.1, 9.4, 0, 1.4, 1.1, 1.0, 20), (5.9, 7.6, 0, 1.3, 1.1, 1.0, -14), (6.0, 7.5, 1.0, 1.1, .9, .8, 8), (4.9, 9.6, 0, 1.4, 1.1, 1.0, 30))]
    folk.stand("copper_f", -.62, 4.75, 0, 62, "8a4d2c", "bears", .4); t = math.radians(62); q = box(0, 0, 0, .36, .26, .02, flat("board", "e8dcba", .8), .004); q.location = (-.62 + .36 * math.sin(t), 4.75 - .36 * math.cos(t), 1.12); q.rotation_euler = (-.3, 0, t); folk.stand("silver_m", -1.45, 5.55, 0, 52, "3d4a5c", "hands", .7); folk.stand("trooper", 3.75, 5.0, 0, -30, "3f434a", "guards", .5)
    carry = folk.P(ll=(.38, .20, 0), lr=(-.30, .40, .2), al=(.72, .02, 1.05, .12), ar=(.72, .02, 1.05, .12), sp=(-.05, 0, 0, 0))
    for f, x, y, yaw, t_ in (("docker_m", -2.9, 3.9, 74, "c2662a"), ("docker_f", -1.4, 8.9, 60, "a35424"), ("orange_m", 3.4, 12.0, 190, "4d5a68"), ("docker_m", 1.6, 14.4, 178, "a35424"), ("docker_m", 2.6, 18.0, 180, "c2662a")): folk.stand(f, x, y, 0, yaw, t_, carry, .5); q = math.radians(yaw); chest(x + .52 * math.sin(q), y - .52 * math.cos(q), .92, .62, .46, .42, yaw)
    crowd("Docker Docker Orange Copper", -12, 12, 16, 34, 26, 180, 360, "walks talks stands waits", 0, lambda x, y: abs(x - 2.4) > 2); [(lathe(x, y, [(.10, 0), (.07, .5), (.05, 6.6)], dark, 12), lantern(x, y, 6.9, "ffce90", w, .24)) for x, y, w in ((-6.6, 9.5, 900), (7.4, 10.6, 900), (-7.5, 27, 900), (8.5, 28, 900))]
    k = Vector((-.55, .80, .12)); sky("3a4a70", "e8a070", tuple(k), "ffc890", .9, .7, "e8a888", "4e4a60", .7); sun(-k, "ffb27a", 2.8, 1.5); area((-6, -5, 6), (0, 5, 1.2), 7, 5, "d8dcf0", 1100); area((4, -1, 3.2), (-1.0, 5, 1.5), 2.5, 2, "ffdcb4", 130); spot((6, -2, 7), (1.1, 5.2, .8), 26, "ffe4bc", 1700, .3, .6); smoke(-10, 60, -2, 120, 12, .012, "d0b8b0", 6); air(.0045, "f0d4c0", (-150, 150, -10, 400, 0, 80), .45); eye((-1.55, -.9, 1.62), (.95, 10, 2.55), 56)

def uprising_2():
    """The low streets by night. They walk with torches, and they sing."""
    kit.light(night=1, awake=.38, dirt=1.4, wet=.75, power=.6, cloth="8a1a1e", charge="e8d8c0", lamp="ffb070"); slab(-40, 40, -12, 190, 0, "paving", "5a5250", 1.0); wood = flat("shaft", "3a281a", .8, wear=.5)
    for j in range(6): [put(("tenement_a", "tenement_b", "tenement_c", "tenement_d")[(j + (e > 0) * 2) % 4], e * (17.5 + .5 * (j % 2)), 14 + j * 29, 0, -e * 90, .92, ("8a6a56", "7a5e50", "94765e")[j % 3]) for e in (-1, 1)]
    [strings(-9, 9, y, 11 + q, .9, ("8a1a1e", "3a3a44", "7a5a44", "b0a08a"), None) for y, q in ((17, 0), (31, 2), (47, 4))]; put("fort_gate", 0, 176, 0, 0, 1.0, "6a6a70"); [flame(x, 150, 4, 13, 24, 40 + k, 1.6) for k, x in enumerate((-13, -4, 11))]; point(0, 140, 12, "ff7a34", 60000, 4); smoke(-6, 165, 8, 46, 70, .055, "4a3630", 5, (.2, 0), 1.0, ("ff5a1a", .015))
    torch = folk.P(ll=(.40, .30, 0), lr=(-.30, .42, .3), ar=(1.62, .30, 1.10, .06), al=(-.15, .12, .5, .1), sp=(.04, 0, 0, -.03)); shout = folk.P(ll=(-.28, .4, .3), lr=(.38, .28, 0), al=(2.45, .28, .45, 0), ar=(.1, .12, .8, .1), sp=(.02, 0, 0, -.12)); fist = folk.P(ll=(.36, .30, 0), lr=(-.28, .42, .3), ar=(2.55, .22, .5, 0), al=(-.1, .12, .6, .1), sp=(.02, 0, 0, -.10)); rows = []; seed = 60
    for f, x, y, yaw, t, w, o in (("red_woman", .15, 2.6, 2, "9a3a28", torch, .4), ("miner_m", -1.25, 3.2, 8, "6a4a3a", fist, .6), ("red_man", 1.45, 3.1, -6, "7a5a44", shout, .2), ("orange_m", -2.6, 4.0, 10, "8a5a34", torch, .8), ("miner_f", 2.75, 3.9, -10, "5a4436", torch, .5), ("brown_f", -.55, 4.4, 4, "8a6a48", shout, .3), ("red_man", .85, 4.8, -2, "9a4a34", torch, .7), ("pink_f", -3.9, 5.4, 14, "9c4560", fist, .1), ("miner_m", 4.1, 5.3, -14, "74503c", fist, .9)):
        folk.stand(f, x, y, 0, yaw, t, w, o)
        if w is torch:
            a, way = hand(f, x, y, 0, yaw, w, o); b = Vector((a.x, a.y - .02, a.z)); lathe_between(b - Vector((0, 0, .26)), b + Vector((.02, 0, .46)), .020, wood, .026); flame(b.x + .02, b.y, b.z + .42, .30, .62, seed, 1.5); point(b.x, b.y - .12, b.z + .70, "ff9a48", 85, .10); seed += 1
    crowd("Red Red Miner Orange Brown Docker Pink Red", -6.6, 6.6, 6.4, 70, 330, 0, 24, "cheers raises fist walks calls fist cheers", 0)
    for k in range(64): y = 7 + 62 * dice.random(); x = dice.uniform(-6, 6); z = 2.05 + dice.uniform(0, .25); lathe_between((x, y, z - .55), (x, y, z), .02, wood); flame(x, y, z - .05, .36, .72, 90 + k % 9, 1.5); point(x, y, z + .3, "ff9040", 110, .15) if k % 4 == 0 else None
    # A banner in red, without any sign, between two poles.
    red = flat("banner", "9a1a20", .85, weave=1.4, wear=.3, through=.4); n, m = 40, 12; v = [(-3.3 + 6.6 * i / n, 9.0 + .16 * math.sin(i * .55), 2.95 + 1.35 * j / m - .16 * math.sin(math.pi * i / n) + .03 * math.sin(i * .9 + j)) for j in range(m + 1) for i in range(n + 1)]; solid("banner", v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)], red, True); [lathe_between((x, 9.0, .9), (x, 9.0, 4.5), .03, wood) for x in (-3.32, 3.32)]
    sparks(170, (-6, 6), (4, 60), (2.2, 12), "ffb050", 26, .035); sky("0a0e1e", "4a2420", None, clouds=.6, cloud="6a3428", shade="14121e", power=.5); area((-5, -6, 6), (0, 4, 1.4), 6, 5, "7a94d0", 420); smoke(0, 40, 0, 26, 9, .012, "a07a68", 9); air(.0085, "f0c0a0", (-30, 30, -10, 180, 0, 60), .45); eye((.05, -1.9, 1.38), (.02, 9, 2.75), 56)

def ash():
    """A day on which it rains ash over the low streets, and somebody has hung out the washing all the same."""
    kit.light(awake=.10, dirt=1.6, power=.25, lamp="ffc890"); slab(-40, 40, -12, 190, 0, "paving", "9a958e", 1.0); line = flat("wire", "1a1816", .6)
    for j in range(5): [put(("tenement_a", "tenement_b", "tenement_c", "tenement_d")[(j + (e > 0) * 2) % 4], e * (15.5 + .5 * (j % 2)), 13 + j * 29, 0, -e * 90, .92, ("9a8c80", "8c8078", "a2968a")[j % 3]) for e in (-1, 1)]
    put("stacks", 5, 172, 0, 0, 1.2); put("headframe", -14, 150, 0, 0, 1.1); put("fort_gate", 0, 146, 0, 0, 1.0, "8a8680"); smoke(4, 160, 20, 50, 80, .05, "4a4644", 5, (.25, 0), 1.0)
    # The washing: sheets and shirts on two lines across the street, gray already on their upper edges.
    def wash(x, y, z, wide, high, tint, shirt=False):
        n, m = 16, 12; k = dice.uniform(0, 6); v = []
        for j in range(m + 1):
            for i in range(n + 1): u, h = i / n - .5, j / m; w = wide * (1 if not shirt or h < .34 else .60); v.append((x + u * w, y + .10 * h * math.sin(u * 7 + k) + .16 * h * h, z - .035 * math.cos(u * math.pi) - high * h * (1 if not shirt or h > .34 or abs(u) < .30 else .92) - .02 * h * math.sin(u * 11 + k)))
        o = solid("wash", v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)], flat("wash" + tint, tint, .9, wear=.35, through=.35), True)
    for y, z, items in ((7.6, 3.75, ((-.5, 1.5, 1.35, "c9c2b6", 0), (.85, .95, 1.0, "8a4a3a", 1), (2.05, .95, 1.05, "b4aca0", 1), (3.35, 1.3, 1.5, "a8a49c", 0), (4.5, .8, .9, "5f6a74", 1))), (13.5, 5.6, ((-3.6, 1.5, 1.5, "b0a89c", 0), (-1.9, 1.0, 1.1, "6a7078", 1), (.2, 1.6, 1.5, "c4bdb0", 0), (2.0, 1.0, 1.1, "9a6a4a", 1), (3.9, 1.5, 1.7, "aaa294", 0)))):
        v = [(-8 + 16 * i / 30, y, z - .28 + .28 * (i / 15 - 1) ** 2 * 1.6 + d) for i in range(31) for d in (-.012, .012)]; solid("line", v, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(30)], line); [wash(x, y, z - .28 + .28 * ((x + 8) / 8 - 1) ** 2 * 1.6, w, h, c, bool(s)) for x, w, h, c, s in items]
    # Those who have to go out all the same. Two of them carry a lamp by day.
    lamp = folk.P(ll=(.34, .12, 0), lr=(-.28, .50, .4), ar=(.62, .16, .75, .1), al=(-.2, .08, .3, .1), sp=(.05, 0, 0, .16))
    for f, x, y, yaw, c in (("red_woman", 1.75, 4.9, 12, "6e6660"), ("brown_m", -1.6, 9.5, -8, "5c5854")):
        folk.stand(f, x, y, 0, yaw, c, lamp, .4); q, _ = hand(f, x, y, 0, yaw, lamp, .4); lantern(q.x, q.y - .02, q.z - .24, "ffb860", 60, .15, q.z, 16)
    folk.stand("red_man", 3.0, 6.2, 0, 172, "6a625c", "walks", .7); folk.stand("child_m", .95, 5.3, 0, 20, "7a7068", folk.P(ll=(.30, .12, 0), lr=(-.24, .45, .4), al=(.75, .12, 1.0, .3), sp=(.04, 0, 0, -.22)), .2)
    crowd("Red Brown Red Orange", -6, 6, 11, 60, 34, 0, 360, "walks walks hands walks waits", 0)
    petals(1500, (-9, 9), (2.5, 30), (0, 10), "c8c4bc", .026); petals(420, (-3, 3), (.7, 4), (0, 3.4), "d8d4cc", .009); petals(700, (-7, 7), (2, 24), (.004, .02), "d0ccc4", .03)
    sky("8e8c8a", "b4aaa0", None, clouds=.9, cloud="a8a4a0", shade="787676", power=2.3); area((-6, 0, 14), (1, 8, 1), 14, 10, "e4e4e6", 3200); smoke(0, 60, .06, 40, 14, .02, "a09a94", 9); air(.012, "c4beb8", (-30, 30, -10, 180, 0, 60), .3); eye((.05, -1.9, 1.5), (.02, 9, 2.75), 56)

def rain_2():
    """Iron Rain over a city: they fall like burning stars, and the guns on the roofs answer."""
    kit.light(night=1, awake=.30, owner="b8902e", cloth="7d1d20", power=.9, dirt=.6); dark = flat("darksteel", "2a2e34", .45, .8, wear=.5)
    for name, x, y, yaw, q in (("spire_a", -88, 250, 0, 1.0), ("tower_a", -48, 190, 10, 1.0), ("tower_c", -120, 170, 0, 1.0), ("palace_b", -8, 260, 0, 1.2), ("spire_c", 44, 300, 0, 1.0), ("tower_e", 74, 200, 0, 1.0), ("tower_b", 118, 230, 0, 1.0), ("block_a", -70, 120, 8, 1.0), ("block_c", 84, 118, -6, 1.0), ("block_d", 30, 150, 4, 1.0), ("block_b", -16, 140, -4, 1.0), ("tower_f", 160, 180, 0, 1.0), ("tower_d", -165, 210, 0, 1.0), ("spire_b", 6, 420, 0, 1.0), ("spire_d", -140, 380, 0, 1.0), ("tower_a", 140, 380, 0, 1.0), ("block_e", -110, 90, 0, 1.0), ("block_f", 128, 96, 0, 1.0), ("block_a", 44, 86, 0, .9), ("block_c", -36, 78, 0, .9)): put(name, x, y, -46, yaw, q, dice.choice(("8a8a94", "9a94a0", "a09484")))
    slab(-500, 500, -20, 900, -46, "paving", "4a4a50", .8); [flame(x, y, z, 26, 44, 20 + k, 1.4) for k, (x, y, z) in enumerate(((-62, 160, -30), (58, 236, -14), (104, 170, -30)))]; [smoke(x, y, z, 34, 90, .035, "3a3032", 5 + k, (.25, 0), 1.0, ("ff5a1a", .02)) for k, (x, y, z) in enumerate(((-62, 166, -24), (58, 242, -8), (104, 176, -24)))]; [point(x, y, z, "ff7a30", 52000, 6) for x, y, z in ((-62, 150, -16), (58, 226, 0), (104, 160, -16))]
    # The roof with the gun, and those who serve it.
    slab(-14, 14, -8, 14, 0, "tiles", "6a6664", .8); b = Build("7a7674", .8); [b.block(x, 13.6, 0, 3.2, .7, 1.05, "concrete") for x in (-12, -8.4, -4.8, 4.8, 8.4, 12)]; b.done("wall"); put("gun_tower", 6.2, 9.0, 0, 200, .145, "8a8a90")
    for f, x, y, yaw, w in (("trooper", -2.6, 8.4, 168, folk.P(ar=(1.9, .12, .25, 0), al=(-.1, .1, .3, .1), sp=(-.10, 0, 0, -.22))), ("trooper_f", -3.9, 9.6, 176, "guards"), ("gold_officer", -1.3, 9.2, 182, folk.P(al=(-.38, .12, .62, .95), ar=(-.38, .12, .62, .95), sp=(-.08, 0, 0, -.24))), ("trooper", 3.2, 6.4, 150, "calls")): folk.stand(f, x, y, 0, yaw, "3f434a" if "troop" in f else "e6e0d2", w, .5)
    d = random.Random(12); away = Vector((.32, -.10, -1))
    for k in range(190):
        y = d.uniform(150, 900); x = d.uniform(-.75, .75) * y; z = d.uniform(.02, .62) * y; w = (away + Vector((d.uniform(-.05, .05), 0, d.uniform(-.05, .05)))); kit.comet((x, y, z), w, d.uniform(.07, .16) * y ** .92 * 1.5, .0010 * y * d.uniform(.6, 1.4) + .08, "ffb060", 24)
    for x, y, z, long, r in ((-30, 92, 40, 60, .62), (20, 120, 26, 74, .74), (52, 100, 50, 58, .62), (-74, 130, 34, 70, .74)): kit.comet((x, y, z), away, long, r, "ffb060", 40); o = kit.ship("starshell", (x, y, z - .4), (.2, -.4, -1), 5.2, "2a2e38", "7a2020", "d0a040", 1, (0, -1, .1)); point(x, y - 3, z + 3, "ffa050", 5200, 1)
    for k in range(26): x, y = d.uniform(-130, 130), d.uniform(120, 330); a = Vector((x, y, d.uniform(-20, 20))); w = Vector((d.uniform(-.5, .3), d.uniform(-.1, .3), 1)).normalized(); [kit.comet(a + w * (q * 34 + d.uniform(0, 10)), w, 9, .30, "9fd0ff", 30, "tracer") for q in range(5)]
    [kit.comet(Vector((5.0 - 0, 11.4, 5.0)) + Vector((-.30, .62, .72)) * (q * 13 + 4), (-.30, .62, .72), 6, .16, "9fd0ff", 40, "tracer") for q in range(7)]
    sky("0c1226", "5a3436", None, clouds=.8, cloud="8a5444", shade="1a1826", power=.55); area((-8, -6, 9), (-1, 9, 1.2), 8, 5, "8aa4e0", 1300); area((6, 22, 16), (-1, 8, 1.4), 12, 6, "ff9a50", 2400); air(.0016, "e8b8a0", (-420, 420, -10, 700, -44, 260), .5); eye((.4, -1.6, 1.85), (-.4, 30, 9.6), 62)

# ------------------------------------------------------------ the ice, the hall of the laws, and a film that sells something

def ice():
    """Somebody in gold stands before the clans of the ice, without a helmet and with an open hand."""
    snow = stone("snow", "a8b8cc", "e6ecf4", .7, .10, .85); rock = stone("rock", "2a2e36", "5e6672", .5, .5); kit.light(night=.9, awake=.8, lamp="ffb060", owner="8a6a34", cloth="4a3a2a", charge="c8b898", dirt=.4, power=1); up = ground(-70, 70, -8, 90, snow, .30, 320, lambda x, y: .5 * float(folk.smooth(9, 30, math.hypot(x, y - 8)))); from mathutils import noise
    peaks = lambda x, y: 95 * float(folk.smooth(150, 420, y)) * (.35 + .9 * abs(noise.fractal(Vector((x * .006, y * .008, 3)), 1, 2.1, 5))) + 10 * noise.fractal(Vector((x * .03, y * .03, 1)), 1, 2, 5); ground(-620, 620, 95, 700, snow, .6, 300, lambda x, y: -3 + peaks(x, y), "peaks")
    put("chief_hall", 34, 96, .3, -28, .62, "8a8078"); put("ice_hall", -44, 74, .3, 30, .9, "8a8078"); put("longship", -30, 40, .8, 62, .72, "7a6a58"); put("howl_stone", -13.5, 26, up(-13.5, 26) - .4, 18, .62, "7a7c84"); put("howl_stone", 16, 31, up(16, 31) - .4, -22, .52, "7a7c84")
    for x, y, q in ((-4.6, 10.6, .62), (4.9, 10.2, .62), (-9, 17, .7), (9.6, 18, .7)): z = up(x, y) - .05; lathe(x, y, [(.10, z), (.07, z + .3), (.06, z + .9), (.50, z + 1.05), (.62, z + 1.28), (.54, z + 1.26), (.30, z + 1.12)], flat("iron", "22201e", .5, .8), 20); flame(x, y, z + 1.12, 1.05, 1.75, int(y * 3), 1.6); point(x, y - .3, z + 1.9, "ff8a3c", 900, .35)
    bare = folk.P(ar=(.80, .75, .60, .05), al=(-.05, .30, .20, 0), sp=(-.02, 0, 0, -.10)); z = up(.15, 6.4); folk.stand("gold_knight", -.15, 5.6, z, 116, "c8a050", bare, .4); spot((-3, 1, 5), (-.15, 5.6, z + 1.3), 20, "ffe0b4", 900, .3, .7)
    crowd("Obsidian", -8.4, 8.4, 9.0, 19, 74, 0, 26, "stands waits stands guards", lambda x, y: up(x, y) - .03, lambda x, y: math.hypot(x * .55, y - 7.0) > 3.0 and min(math.hypot(x - a_, y - b_) for a_, b_ in ((-4.6, 10.6), (4.9, 10.2), (-9, 17), (9.6, 18))) > 1.2, look=(.15, 5.4)); [folk.stand(f, x, y, up(x, y) - .03, yaw, "4a4038", w, o) for f, x, y, yaw, w, o in (("giant_f", -2.55, 7.6, 34, "waits", .3), ("giant_m", 2.7, 7.7, -34, "stands", .6), ("giant_m", -3.9, 6.0, 62, "stands", .8), ("giant_f", 4.2, 6.2, -60, "waits", .2), ("giant_m", -1.0, 10.0, 6, "stands", .5), ("giant_black", 1.15, 10.2, -6, "stands", .4))]
    v, f = [], []
    for k in range(1500): c = Vector((dice.uniform(-9, 9), dice.uniform(-1.5, 26), dice.uniform(0, 8))); r = dice.uniform(.006, .016); n = len(v); v += [c + Vector((math.cos(q * math.pi / 4) * r, 0, math.sin(q * math.pi / 4) * r)) for q in range(8)]; f.append(tuple(range(n, n + 8)))
    solid("snowfall", v, f, plain("flake", "e8f0fa", .8, 0, .35)); k = Vector((.45, .85, .10)); sky("1c2c52", "c87a7c", tuple(k), "ffb48a", .8, .55, "c88a94", "3a3c5c", .55, .5); sun(-k, "ffa88a", 1.7, 2); area((-6, -5, 7), (0, 7, 1.5), 8, 5, "a8c0f4", 900); air(.0042, "c8d0ec", (-150, 150, -8, 300, 0, 60), .45); eye((-1.55, .55, 1.55), (.45, 9, 2.15), 54)

def senate_2():
    """The hall of the laws on Luna, in the last sun, with the Earth above it."""
    kit.light(night=.25, awake=.5, owner="b8902e", cloth="7d1d20", charge="e0b450", dirt=.35); slab(-260, 260, -14, 520, 0, "tiles", "cfc4b2", .2); white = marble("white", "ece4d6", "ddd2c0", "a08e74", .45, .24, .40); put("senate", 6, 330, 1.9, 0, .86, "e8ddcb")
    for i in range(12): box(0, 90 + i * .8 + 200, .16 * (i + .5), 240 - i * 1.4, 400, .16, white, .015)
    for e in (-1, 1): [(column(e * 9.5, 14 + j * 11, 9.4, .60, white, gold), lathe(e * 9.5, 14 + j * 11, [(.9, 9.4), (.8, 9.6), (.25, 9.9), (.2, 10.4), (.75, 10.8), (.85, 11.0), (.6, 10.95), (.2, 10.8)], gold, 24), flame(e * 9.5, 14 + j * 11, 10.8, 1.2, 1.9, 9 + j, .9)) for j in range(4)]; [put(("tree_c", "cypress", "tree_c")[j % 3], e * (17 + 5 * (j % 2)), 16 + j * 9.5, 0, j * 70, 1.0, "ffffff") for j in range(7)]; [put("banner_long", e * 14, 26 + j * 17, 11.5, 0, .5) for j in range(3)]
    houses([("moon_spire", -190, 400, 0, "d8ccb8"), ("moon_spire", 212, 420, 0, "d8ccb8"), ("spire_c", -230, 330, 0, "d8ccb8"), ("spire_a", 280, 460, 0, "d8ccb8"), ("moon_spire", -120, 620, 0, "d8ccb8"), ("spire_b", 130, 640, 0, "d8ccb8")])
    kit.planet("earth", 250, 1250, 480, 190, (18, -20, 205), .55, .85); run_ = flat("carpet", "7a1220", .92, weave=1.2, wear=.1); box(0, 26, .015, 4.2, 62, .03, run_, 0)
    talk = (("gold_officer", -1.25, 6.1, 150, "ece8de", "talks", .3), ("gold_lord", -.35, 6.7, 212, "17171d", "waits", .6), ("silver_m", 1.75, 8.6, 170, "3d4a5c", "walks", .5), ("copper_f", 2.45, 8.9, 176, "8a4d2c", "walks", .2)); [folk.stand(f, x, y, 0, a, t, w, o) for f, x, y, a, t, w, o in talk]; crowd("Gold Gold Silver Copper White Silver", -7.5, 7.5, 11, 46, 40, 180, 60, "walks talks walks waits stands", .02, lambda x, y: abs(x) > .7); [(folk.stand("palace_guard", e * 3.0, 9 + j * 5, 0, -e * 90, "2a3350", "halberd", .4), halberd(e * 3.0, 9 + j * 5, 0, -e * 90)) for e in (-1, 1) for j in range(6) if j or e > 0]
    k = Vector((-.70, .42, .20)); sky("16264e", "e8b48a", tuple(k), "ffd0a0", .8, .45, "e8c0a4", "5a5470", .75, .6); sun(-k, "ffc890", 4.0, .8); area((5, -6, 7), (0, 7, 1.5), 9, 6, "cfdcf8", 700); air(.0016, "ffe0c4", (-240, 240, -10, 480, 0, 90), .5); eye((.35, -2.2, 1.85), (.95, 40, 9.4), 58)

def advert():
    """A film that sells something: a round stage, a lot of light, and a flacon that is worth a year of work."""
    kit.light(night=1, owner="c89a40"); gloss = plain("gloss", "c8a0b4", .10, coat=1); rose = flat("rose", "d88aa0", .55, .0, wear=.05); lamp_ = plain("ringlight", "ffe8dc", 1, 0, 5.0); slab(-30, 30, -12, 40, 0, "tiles", "8a5a70", .1)
    lathe(0, 0, [(3.4, 0), (3.4, .20), (3.32, .24), (.01, .24)], rose, 128); lathe(0, 0, [(2.5, .24), (2.5, .42), (2.44, .46), (.01, .46)], gloss, 128); lathe(0, 0, [(3.41, .08), (3.44, .10), (3.41, .13)], lamp_, 128, cap=False); lathe(0, 0, [(2.51, .30), (2.54, .33), (2.51, .36)], lamp_, 128, cap=False)
    # A half round wall of silk with a great ring of light before it.
    silk_ = flat("silk", "c06a88", .42, weave=.6); n = 260; v = [((5.4 + .13 * math.sin(i * .62) + .05 * math.sin(i * .23)) * math.sin(-1.75 + 3.5 * i / n), (5.4 + .13 * math.sin(i * .62)) * math.cos(-1.75 + 3.5 * i / n), z) for z in (0, 1.6, 3.2, 4.8, 6.4) for i in range(n + 1)]; solid("silkwall", v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(4) for i in range(n)], silk_, True); q = [Vector((math.cos(math.tau * i / 90) * 1.75, 3.6, 2.55 + math.sin(math.tau * i / 90) * 1.75)) for i in range(91)]; [lathe_between(a, b, .045, lamp_, None, 10) for a, b in zip(q, q[1:])]; q = [Vector((math.cos(math.tau * i / 90) * 1.88, 3.68, 2.55 + math.sin(math.tau * i / 90) * 1.88)) for i in range(91)]; [lathe_between(a, b, .05, gold, None, 10) for a, b in zip(q, q[1:])]
    # The flacon on its pillar.
    glass = bpy.data.materials.new("flacon"); glass.use_nodes = True; b = glass.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = lin("ffb868"); b.inputs["Roughness"].default_value = .03; b.inputs["Transmission Weight"].default_value = 1; b.inputs["IOR"].default_value = 1.45; x, y = .95, -.35; lathe(x, y, [(.36, .46), (.36, .52), (.27, .58), (.25, 1.18), (.33, 1.24), (.33, 1.30), (.01, 1.30)], marble("white", "f0e8e0", "e2d6cc", "a08a78", 1.2, .2, .4), 64)
    lathe(x, y, [(.01, 1.302), (.15, 1.302), (.20, 1.36), (.215, 1.50), (.17, 1.66), (.06, 1.74), (.055, 1.80), (.01, 1.80)], glass, 64); lathe(x, y, [(.062, 1.77), (.07, 1.79), (.07, 1.85), (.03, 1.87), (.03, 1.89), (.085, 1.95), (.09, 2.0), (.05, 2.06), (.001, 2.08)], gold, 48)
    show = folk.P(al=(.95, .55, .35, .05), ar=(-.15, .32, 1.25, .50), sp=(.02, .10, -.06, -.02)); folk.stand("pink_f", -.05, .1, .46, 14, "f0e2d8", show, .3); folk.stand("violet_f", -1.55, .75, .46, 20, "6b3a94", folk.P(al=(.75, .55, .40, .0), ar=(.60, .45, .45, .0), sp=(.02, 0, 0, .0)), .6)
    for x, y, h in ((-3.6, -2.2, 3.0), (3.9, -1.9, 3.2), (4.6, 1.2, 3.4)): area((x * .97, y, h), (0, 0, 1.4), .9, .65, "ffeade", 210)
    for x, y, tint, w in ((-3, 4.4, "ff5a90", 900), (3, 4.4, "8a6aff", 900)): area((x, y - 1.2, 5.8), (x * .6, 5.2, 2), 2, .6, tint, w * .35)
    spot((-1.5, -5, 6.5), (0, 0, 1.5), 26, "fff2e6", 1500, .3, .6); area((0, 3.2, 6), (0, 0, 1.5), 3, 1, "ffd0dc", 340); world("201a26", .12); air(.010, "ffdce4", (-9, 9, -8, 7, 0, 7), .4); eye((.75, -5.35, 1.62), (.12, 0, 1.68), 50)

# ------------------------------------------------------------ between the worlds

def space(turn=0, power=1.0):
    """The night between the worlds: the Milky Way of the game's sky and sharp stars, in all directions."""
    w = bpy.data.worlds.new("space"); S.world = w; w.use_nodes = True; s = kit.Skin.__new__(kit.Skin); s.t = w.node_tree; s.n = s.t.nodes; x, y, z = s.split(s.v(s.n.new("ShaderNodeTexCoord").outputs["Generated"])); i = bpy.data.images.load(str(kit.CITY.parent / "worlds/stars.webp"), check_existing=True); far, _ = s.image(i, s.vec(x.op("ARCTAN2", y) / math.tau + turn, z.op("ARCSINE") / math.pi + .5, 0)); q = s.n.new("ShaderNodeTexVoronoi"); q.inputs["Scale"].default_value = 170; s.t.links.new(s.vec(x, y, z).o, q.inputs["Vector"]); dot = s.v(q.outputs["Distance"]).ramp(.07, .02) * s.dice(s.v(q.outputs["Color"])).pow(9) * 2.4
    s.t.links.new(s.mix(1.0, s.times(far, s.color((.8, .8, .8))), s.vec(dot, dot, dot), "ADD").o, s.n["Background"].inputs[0]); s.n["Background"].inputs[1].default_value = power
def orb(name, x, y, z, r, tint, turn=(0, 0, 0), clouds=.8, glow=1.0):
    """A world so near that one sees its air as a thin line of light."""
    kit.planet(name, x, y, z, r, turn, clouds); s = kit.Skin("orbair"); s.n.remove(s.b); w = s.n.new("ShaderNodeLayerWeight"); w.inputs[0].default_value = .5; f = s.v(w.outputs["Facing"]); n = s.v(s.n.new("ShaderNodeNewGeometry").outputs["Normal"]); a, b, c = s.split(n); k = Vector(S["sunward"]); day = (a * k.x + b * k.y + c * k.z).ramp(-.25, .5); e = s.n.new("ShaderNodeEmission"); e.inputs[0].default_value = lin(tint); s.t.links.new((f.ramp(.35, .84).pow(3) * f.ramp(1.0, .84) * day * glow).o, e.inputs[1]); t = s.n.new("ShaderNodeBsdfTransparent"); m = s.n.new("ShaderNodeAddShader"); s.t.links.new(e.outputs[0], m.inputs[0]); s.t.links.new(t.outputs[0], m.inputs[1]); s.t.links.new(m.outputs[0], s.n["Material Output"].inputs[0])
    bpy.ops.mesh.primitive_uv_sphere_add(segments=160, ring_count=80, radius=1); o = bpy.context.object; o.name = "air_orb"; o.location = (x, y, z); o.scale = (r * 1.014,) * 3; o.data.materials.append(s.m); bpy.ops.object.shade_smooth()
def star(k, tint="fff4e4", power=5.0): S["sunward"] = tuple(Vector(k).normalized()); sun([-q for q in k], tint, power, .5)
def jet(at, ahead, long, r, tint="6fa8ff", power=6): kit.comet(at, ahead, long, r, tint, power, "jet")
def fireball(x, y, z, r, seed, watts=60000): kit.blast(x, y, z, r * 1.9, seed); point(x, y - r * 1.4, z, "ff9a50", watts, r * .5); burst((x, y, z), 60, 9, r * 3, seed, fall=0, wide=9)
def salvo(a, b, n, long, r, tint, seed, wild=.03):
    """Shots that fly from a to b in a loose line."""
    d = random.Random(seed); a, b = Vector(a), Vector(b)
    for k in range(n): t = d.random(); w = b - a; p = a + w * t + Vector((d.gauss(0, wild), d.gauss(0, wild), d.gauss(0, wild))) * w.length; kit.comet(p, w, long * d.uniform(.6, 1.3), r, tint, 9, "shot" + tint)
def fighters(n, seed, xs, ys, zs, way, hull, paint, long=13):
    """Small ships in twos and threes, each with the light of its engine behind it."""
    d = random.Random(seed)
    for k in range(n): c = Vector((d.uniform(*xs), d.uniform(*ys), d.uniform(*zs))); w = (Vector(way) + Vector((d.gauss(0, .16), d.gauss(0, .16), d.gauss(0, .08)))).normalized(); [(kit.ship("ripwing", c + q, w, long, hull, paint, "d0a040", 1, roll=d.uniform(-40, 40)), jet(c + q - w * long * .45, w, long * d.uniform(1.4, 2.6), long * .055)) for q in [Vector((0, 0, 0)), Vector((d.uniform(16, 26), d.uniform(-14, 14), d.uniform(-9, 9)))][:d.randrange(1, 3)]]

def fleet_1():
    """Two fleets nose to nose over a world, and neither has turned away yet."""
    kit.light(night=1); star((.42, -.62, .66)); orb("mars", 300, 4300, -4150, 3700, "ffb890", (20, 30, 140), .5, 1.3); space(.32)
    for name, at, way, long, hull, paint, roll in (("dreadnought", (-226, 330, 8), (.82, .60, .02), 470, "5a5e68", "7a1c1c", 7), ("dreadnought", (248, 392, 34), (-.82, .56, -.03), 500, "b4b8c0", "323a4a", -8), ("torchship", (-430, 1250, 230), (1, -.10, 0), 420, "5a5e68", "7a1c1c", 4), ("torchship", (470, 1500, 250), (-1, -.10, 0), 430, "b4b8c0", "323a4a", -4), ("destroyer", (-116, 330, -84), (1, .42, .03), 120, "5a5e68", "7a1c1c", 12), ("destroyer", (150, 372, -100), (-1, .20, .04), 125, "b4b8c0", "323a4a", -14), ("corvette", (62, 300, 96), (-1, .30, -.05), 62, "b4b8c0", "323a4a", -20), ("corvette", (-64, 420, 118), (1, .1, -.04), 66, "5a5e68", "7a1c1c", 16), ("destroyer", (-330, 900, -150), (1, 0, 0), 130, "5a5e68", "7a1c1c", 0), ("destroyer", (300, 980, -160), (-1, 0, 0), 130, "b4b8c0", "323a4a", 0)): kit.ship(name, at, way, long, hull, paint, "d0a040", .8, roll=roll)
    fighters(12, 3, (-150, 0), (240, 620), (-90, 110), (1, .2, 0), "6a6e78", "8c1f1f"); fighters(12, 5, (0, 170), (240, 620), (-90, 110), (-1, .2, 0), "c4c8d0", "323a4a"); fighters(2, 8, (-40, 40), (90, 130), (-34, -20), (.5, 1, .1), "6a6e78", "8c1f1f")
    salvo((-50, 470, 14), (70, 530, 34), 16, 24, .32, "ffb070", 2, .06); salvo((70, 530, 40), (-50, 470, 20), 16, 24, .32, "7fb8ff", 4, .06); salvo((-60, 330, -80), (90, 372, -96), 7, 14, .22, "ffb070", 6, .03); salvo((60, 300, 90), (-60, 420, 110), 7, 14, .22, "7fb8ff", 7, .03); fireball(18, 470, 2, 13, 3, 260000); fireball(-46, 610, 74, 9, 5, 130000); fireball(128, 520, 34, 8, 7, 120000)
    eye((0, 0, 0), (0, 500, 4), 60); S.camera.data.clip_end = 20000

def fleet_2():
    """One line of light through the dark, and at its end a great ship that burns."""
    kit.light(night=1); star((-.35, -.70, .62)); orb("venus", -500, 4300, -4200, 3750, "bcd8ff", (0, 20, 60), .9, 1.4); space(.08); a, b = Vector((-54, 267, -23)), Vector((62, 560, 34))
    for name, at, way, long, hull, paint, roll in (("dreadnought", (-104, 150, -40), (.42, 1, .10), 250, "5a5e68", "7a1c1c", 5), ("dreadnought", (150, 580, 26), (-1, -.16, .03), 560, "b4b8c0", "323a4a", -10), ("torchship", (-120, 1000, 190), (-1, -.10, .02), 330, "b4b8c0", "323a4a", 6), ("destroyer", (70, 330, -96), (.55, -.6, -.10), 130, "b4b8c0", "323a4a", 24), ("corvette", (-128, 300, 92), (.5, 1, .06), 60, "5a5e68", "7a1c1c", 18), ("corvette", (4, 240, -72), (.35, 1, .04), 52, "5a5e68", "7a1c1c", -16), ("destroyer", (330, 900, 210), (-1, .1, 0), 140, "b4b8c0", "323a4a", 0)): kit.ship(name, at, way, long, hull, paint, "d0a040", 1, roll=roll)
    beam = plain("beam", "ffd8a8", 1, 0, 16); lathe_between(a, b, .42, beam, .42, 12); kit.comet(b, b - a, (b - a).length * 1.02, 2.6, "ffb070", 2.5, "beamglow"); point(b.x - 6, b.y - 26, b.z, "ffc890", 900000, 6); burst(b, 260, 14, 60, 9, fall=0, wide=40); fireball(66, 556, 34, 20, 3, 500000); fireball(190, 548, 44, 12, 5, 260000); fireball(262, 540, 14, 9, 6, 160000); smoke(110, 590, 30, 150, 70, .012, "5a5048", 8, (.4, 0), 1.0)
    fighters(10, 12, (-140, 170), (190, 700), (-90, 110), (.35, 1, .04), "6a6e78", "8c1f1f"); fighters(8, 15, (-120, 200), (240, 700), (-80, 100), (-.6, -1, .0), "c4c8d0", "323a4a"); salvo((-60, 262, 0), (130, 560, 40), 14, 20, .28, "ffb070", 3, .06); salvo((100, 540, 30), (-90, 240, 10), 14, 20, .28, "7fb8ff", 5, .06)
    eye((0, 0, 0), (0, 500, 4), 60); S.camera.data.clip_end = 20000

def ships_1():
    """A fleet in formation, all on one course, and nobody fights. No world is near, so that it can be on its way to any of them."""
    kit.light(night=1); star((-.55, -.62, .56), power=5.5); space(.55, 1.3); c = Vector((112, 560, 14)); w = Vector((-.80, -.60, -.03)).normalized(); side = Vector((.60, -.80, 0)); up = Vector((0, 0, 1)); at = lambda a, b, h: c + w * a + side * b + up * h
    for name, a, b, h, long in (("dreadnought", 0, 0, 0, 430), ("torchship", -190, -290, 60, 330), ("torchship", -420, 230, 70, 330), ("destroyer", 190, 90, -62, 130), ("destroyer", 170, -170, 34, 130), ("destroyer", 60, 150, -78, 130), ("destroyer", -520, -460, 130, 150), ("destroyer", -560, -170, 150, 150), ("corvette", 270, -30, 62, 60), ("corvette", 60, -120, 118, 60), ("corvette", -60, -60, 140, 60)): kit.ship(name, at(a, b, h), w, long, "9a9ea8", "2c3444", "d0a040", 1.2)
    for a, b, h in ((330, 20, -10), (250, 130, 20), (90, 60, 110)):
        for k in (-1, 0, 1): q = at(a - abs(k) * 13, b + k * 17, h); kit.ship("ripwing", q, w, 12, "9a9ea8", "2c3444", "d0a040", 1); jet(q - w * 5.4, w, 22, .66)
    area((-260, 120, 220), tuple(c), 260, 160, "9fb4e8", 260000); eye((0, 0, 0), (0, 500, 4), 60); S.camera.data.clip_end = 20000

def ships_2():
    """The same fleet in line ahead: one great ship behind the other, far into the dark, with the small ones at their sides."""
    kit.light(night=1); star((-.62, -.55, .56), power=5.5); space(.12, 1.3); w = Vector((-.40, -.91, -.07)).normalized(); side = Vector((.91, -.40, 0)); up = Vector((0, 0, 1)); c = Vector((36, 330, -4)); at = lambda a, b, h: c + w * a + side * b + up * h
    for name, a, b, h, long in (("dreadnought", 0, 0, 0, 300), ("torchship", -330, 0, 26, 270), ("torchship", -640, 0, 44, 270), ("dreadnought", -1000, 0, 60, 330), ("torchship", -1420, 0, 84, 300), ("torchship", -1800, 0, 104, 300), ("destroyer", -60, -150, 52, 100), ("destroyer", -400, -190, 76, 120), ("destroyer", -800, -230, 110, 130), ("destroyer", -130, 104, -62, 100), ("destroyer", -470, 100, -78, 120), ("destroyer", -900, 120, -70, 130), ("corvette", 20, -76, 74, 40), ("corvette", 60, 60, -50, 36)): kit.ship(name, at(a, b, h), w, long, "9a9ea8", "2c3444", "d0a040", 1.2)
    for a, b, h in ((-40, 60, 62), (-240, -90, 100)):
        for k in (-1, 0, 1): q = at(a - abs(k) * 13, b + k * 17, h); kit.ship("ripwing", q, w, 12, "9a9ea8", "2c3444", "d0a040", 1); jet(q - w * 5.4, w, 22, .66)
    area((-260, 60, 200), tuple(c), 260, 160, "9fb4e8", 260000); eye((0, 0, 0), (0, 500, 4), 60); S.camera.data.clip_end = 20000

def rain_1():
    """Iron Rain, seen by those who have just jumped: thousands of lights that fall towards the dark side of a world."""
    kit.light(night=1); star((-.55, .80, .16), "ffd8b0", 4.2); orb("mars", 200, 2700, -5000, 4250, "ff9a60", (30, 40, 200), .8, 3.2); space(.55); d = random.Random(21); way = Vector((.10, .46, -.88))
    for k in range(430):
        y = 24 + 1500 * d.random() ** 1.6; x = d.uniform(-.70, .70) * y; z = -y * d.uniform(-.24, .92); w = way + Vector((d.gauss(0, .025), 0, d.gauss(0, .02))); kit.comet((x, y, z), w, d.uniform(.10, .22) * y ** .92 * 1.5, .0013 * y * d.uniform(.6, 1.5) + .05, "ffb060", 8)
    for x, y, z, yaw in ((-3.0, 10.5, .4, .35), (4.6, 14.5, -2.6, -.3), (1.5, 21, -7.6, .1), (-9.5, 24, -4.6, .2), (11.5, 27, 1.6, -.4), (-5.4, 37, -15, 0)): kit.ship("starshell", (x, y, z), (yaw * .3, .30, -1), 3.0, "2a2e38", "7a2020", "d0a040", 1, (yaw, -1, -.2)); kit.comet(Vector((x, y, z)) - way * 1.05, way, 13 + y * .5, .42, "ff9030", 2.4, "burn"); point(x + .4, y - 1.2, z - 2.2, "ffa050", 700, .6)
    for x, y, z in ((-26, 74, 4), (30, 96, -18), (8, 130, -44)): kit.ship("droppod", (x, y, z), way, 7, "4a4e58", "7a2020", "d0a040", 1, (0, -1, 0)); kit.comet(Vector((x, y, z)) - way * 1.5, way, 60, 2.2, "ffa040", 3.2, "burn"); point(x, y - 5, z - 5, "ffa050", 9000, 2)
    kit.ship("torchship", (-116, 250, 78), (.55, .55, .05), 300, "6a6e78", "7a1c1c", "d0a040", 1, roll=-30); kit.ship("destroyer", (170, 420, 96), (-.4, 1, 0), 150, "6a6e78", "7a1c1c", "d0a040", 1, roll=20); area((4, 2, 6), (0, 12, -1), 10, 6, "8ea8e0", 700)
    eye((0, 0, 0), (0, 10, -3.5), 64); S.camera.data.clip_end = 20000

def run(name): globals()[name]()
