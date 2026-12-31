"""The moments of a turn on the desk of the player, the signs of the Colors, and Festus, the old Copper who teaches the game. Small things that are set down, struck, torn and turned, each of its own stuff; a hall of marble only behind the few that are heard once in a turn."""
from book import sound
from tones import *

# ---------------------------------------------------------------- places: the first two are those of fx_ui.py

DESK = dict(t60=.35, dark=.6, size=.08, before=.002, seed="desk"); GALLERY = dict(t60=1.2, dark=.5, size=.35, before=.01, seed="gallery"); HALL = dict(t60=3.1, dark=.3, size=.8, before=.024, seed="marble"); COURT = dict(t60=1.7, dark=.35, size=.55, before=.016, seed="court")
def inside(x, place, wet, floor=140):
    """A sound in its room. The deepest tones wake no echo, or every blow would drag a cloud behind it."""
    y = echo(high(stereo(x), floor), room(**place), wet, 0); y[:len(x)] += stereo(x); return fade(y, .0006)
def desk(x, wet=.24): return inside(x, DESK, wet)
def gallery(x, wet=.22): return inside(x, GALLERY, wet)
def hall(x, wet=.32): return inside(x, HALL, wet)
def court(x, wet=.24): return inside(x, COURT, wet)

# ---------------------------------------------------------------- things

# How long a tone of 500 Hz rings in it (seconds), how much sooner the higher ones die, and how far apart its tones lie.
STUFF = dict(wood=(.10, .85, .35, 1.15), stone=(.055, .45, .16, .55), slate=(.12, .55, .35, 1.0), bone=(.045, .35, .5, 1.5), iron=(.55, .6, .25, .9), brass=(1.3, .75, .4, 1.1))
def hit(r, stuff, pitch, touch=.3, ring=1.0, count=16, bite=.4, wide=.3):
    """One blow on a thing. touch: for how many thousandths of a second the two things touch; a long, soft touch wakes no high tones. bite: the noise of the touch itself."""
    long, fall, a, b = STUFF[stuff]; q = np.concatenate([[1], 1 + np.cumsum(r.uniform(a, b, count - 1))]); f = pitch * q; dies = np.clip(long * ring * (500 / f) ** fall, .005, 8); loud = q ** -.45 * r.uniform(.35, 1, count) / (1 + (f * touch * .0013) ** 2)
    x = struck(list(zip(f, dies, loud)), max(.03, dies.max() * 1.2), r, .0001 + touch * .0003, wide); c = low(noise(.012, r, -1), min(16000, 3200 / touch), 1) * decay(.012, .004 + .004 * touch, .0002)[:, None]; return put(norm(x), norm(c), 0, todb(bite) - 3)
def thump(r, pitch=90, t60=.18, drop=.5, soft=.0015):
    """What the table or the ground does below a blow: a short deep push."""
    t = time(t60 * 1.3); x = np.sin(phase(pitch * (1 + drop * np.exp(-t / .014)))) * decay(t60 * 1.3, t60, soft) + .5 * low(noise(len(t), r, -3, False), pitch * 3) * decay(t60 * 1.3, t60 * .4, soft); return norm(pan(x))
def grains(r, seconds, rate, one, kinds=8, loud=1.0, wide=.6, wild=.9):
    """Hundreds of small touches of one kind: a scrape, gravel, crushed paper. rate: how many a second, and loud: how strong, each a number or a line over the whole time. one(k) makes one touch. wild: how much they differ in strength."""
    m = n(seconds); rate, loud = np.broadcast_to(rate, (m,)), np.broadcast_to(loud, (m,)); at = np.nonzero(r.random(m) < rate / SR)[0]; kind = r.integers(0, kinds, len(at)); force = np.minimum(r.lognormal(0, wild, len(at)), 9) * loud[at] * r.choice([-1, 1], len(at)); out = np.zeros((m + n(.4), 2), np.float32)
    for k in range(kinds):
        train = np.zeros(m); np.add.at(train, at[kind == k], force[kind == k]); y = signal.oaconvolve(stereo(train), stereo(one(k)), axes=0)[:len(out)]; out[:len(y)] += y * np.array([1 - wide * np.sin(k * 2.4), 1 + wide * np.sin(k * 2.4)])
    return out
def speedline(points, seconds): return curve(points, seconds, "smooth")
def scrape(r, seconds, points, stuff="stone", pitch=700, rate=900, ring=.6, touch=.25):
    """A thing slides over another: the finer and faster the touches, the faster it moves. points: time and speed (0 to 1)."""
    e = speedline(points, seconds); y = grains(r, seconds, rate * e, lambda k: hit(r, stuff, pitch * 2 ** r.uniform(-.7, .7), touch, ring, 9, .6), 10, e ** 1.3, .5); return norm(y)
def breath(r, seconds, out=True, size=1.0, voice_=0.0):
    """Somebody breathes: air through a throat and an open mouth, whose shape moves. out: dark and falling, in: higher and brighter at the end."""
    u = lambda t: np.clip(t / seconds, 0, 1); x = shape(noise(seconds, r, -1.5), lambda f, t: peak(f, (720 - 260 * u(t) if out else 620 + 420 * u(t)) / size, .28) + .5 * peak(f, (1500 - 300 * u(t) if out else 1700 + 500 * u(t)) / size, .2) + .22 * peak(f, 2900 / size, .25) + .1 * peak(f, 5200, .5), 1024); a = .22 if out else .7
    return norm(x * (curve([(0, 0), (seconds * a, 1), (seconds * (a + .12), .85), (seconds, 0)], seconds, "smooth") * (1 + .25 * drift(seconds, 24, r)))[:, None])
def paper(r, seconds, points, heavy=.5, rate=1400, air=-9, wild=1.1):
    """Paper that moves: hundreds of tiny snaps of its fibres, dense where it moves fast, and the air that it pushes."""
    e = speedline(points, seconds); high_ = 5200 - 3300 * heavy
    def fibre(k): c = high_ * 2 ** r.uniform(-1.3, .8); d = r.uniform(.0012, .005) * (1 + heavy); return band(noise(d * 3, r, 0), c * .55, c * 1.8, 1) * decay(d * 3, d * 2, .0002)[:, None]
    y = norm(grains(r, seconds, rate * e, fibre, 14, .15 + e, .5, wild)); k = np.linspace(0, seconds, len(e)); g = shape(noise(seconds, r, -3), lambda f, t: peak(f, 170 + 620 * np.interp(t, k, e), .8)) * (e * (1 + .4 * drift(seconds, 28, r)))[:, None]; return put(y, norm(g), 0, air)
def cloth(r, seconds, points, tone=900, fine=.5):
    """Cloth: no snaps, only soft friction that breathes. fine: 0 a banner, 1 silk."""
    e = speedline(points, seconds); k = np.linspace(0, seconds, len(e)); x = shape(noise(seconds, r, -2.5), lambda f, t: peak(f, tone * (.6 + 1.6 * np.interp(t, k, e)), .75) + .3 * fine * peak(f, tone * 5, .6), 1024); return norm(x * (e * (1 + .55 * drift(seconds, 26 + 30 * fine, r)))[:, None])
def coin(r, pitch=3200, ring=.4, touch=.12):
    """A heavy coin. The tones of a round plate, each split in two that beat against each other."""
    q = [(1, 1, 1), (1.73, .8, .55), (2.33, .7, .7), (3.91, .45, .35), (4.11, .4, .4), (6.3, .3, .2)]; x = struck([(pitch * a * r.uniform(.994, 1.006), ring * d, l / (1 + (pitch * a * touch * .001) ** 2) * r.uniform(.5, 1)) for a, d, l in q for _ in (0, 1)], ring * 1.2, r, .0002, .4); return put(norm(x), hit(r, "stone", 1500, .15, .6, 8, .8), 0, -7)
BODY = [(96, .09, .5), (141, .10, .8), (196, .08, 1), (262, .07, .8), (337, .06, .8), (445, .05, .7), (590, .045, .5), (810, .035, .4), (1130, .03, .3), (1640, .02, .22), (2350, .015, .15)]
def pizz(r, pitch, seconds=1.5, warm=.6, slide=None):
    """A string of gut on a small body of wood, plucked with the finger. Its overtones die long before its ground tone: that makes it warm, and not a wire. slide: the pitch over time, as a line of factors."""
    t = time(seconds); f = pitch * (1 + .007 * np.exp(-t / .035)) * (1 if slide is None else slide); p = np.cumsum(f) / SR; ring = 1.25 * (147 / pitch) ** .35; x = np.zeros(len(t)); place = r.uniform(.17, .21)
    for k in range(1, int(5200 / pitch)):
        for s in (-1, 1): x += np.sin(np.pi * k * place) / k ** (.75 + .75 * warm) * np.sin(2 * np.pi * (p * k * np.sqrt(1 + .00016 * k * k) * (1 + s * .0005) + r.random() * .15)) * decay(seconds, ring / (1 + (.05 + .07 * warm) * k ** 1.55) * (1 if s > 0 else .55), .0022)
    b = struck(BODY, .12, rng("festus")).mean(1); y = signal.oaconvolve(x, b)[:len(x)]; y = norm(y) * .8 + norm(x.astype(np.float32)) * .45; f0 = band(noise(.03, r, -2, False), 180, 1500) * decay(.03, .022, .0008); y[:len(f0)] += norm(f0) * .28; return norm(pan(fade(y.astype(np.float32), 0, .05)))
def bronze(r, pitch, seconds=4.0, soft=.5, dull=0.0):
    """A bell that is held in the hand: ground tone and twelfth ring in tune, nothing of a church. Every tone is a pair that beats slowly, and a handful of foreign tones colour the stroke and are gone before one can name them. dull: copper instead of bronze."""
    q = [(.5, .5, .12), (1, 1, 1), (2.0, .42, .22), (3.0, .50, .52), (4.17, .28, .17), (5.43, .22, .22), (7.1, .14, .11), (8.9, .09, .08), (11.3, .06, .05)] + [(r.uniform(1.3, 8.5), r.uniform(.03, .13), r.uniform(.08, .26)) for _ in range(9)]; k = 1 - .55 * dull
    x = struck([(pitch * a + s * r.uniform(.25, .6) * a ** .5, seconds * d * k, l * (1 - .75 * soft * min(1, (a - 1) / 7) if a > 1 else 1) * (1 if s > 0 else .6)) for a, d, l in q for s in (-1, 1)], seconds, r, .0006 + .0025 * soft, .3); return put(norm(x), hit(r, "iron", pitch * 2.6, .25 + .6 * soft, .1, 12, .5), 0, -15 - 6 * soft)
def gong(r, pitch=60, seconds=5.0, bloom=.3, dark=.5):
    """A great gong. The blow wakes the deep tones at once; the shimmer grows out of them and is loudest a moment later."""
    t = time(seconds); out = blank(seconds)
    for i in range(54):
        q = 1 if i == 0 else 1 + 1.02 * i ** .92 * r.uniform(.85, 1.15) * .55; f = pitch * q * r.uniform(.997, 1.003); late = bloom * min(1, (q - 1) / 9); a = q ** (-.35 - .8 * dark) * r.uniform(.4, 1); out += pan(a * np.sin(2 * np.pi * (f * t + r.random())) * (1 - np.exp(-t / (.003 + late))) * 10 ** (-3 * t / (seconds * .95 / (1 + .10 * (q - 1)))), r.uniform(-.6, .6), False)
    return norm(put(fade(out, 0, .2), thump(r, pitch * 1.3, .3, .4, .004), 0, -9))

# ---------------------------------------------------------------- the turn

@sound("ui_seal", "ui", loud=-20)
def seal(r, k):
    """The turn is sealed. A plate of bronze and stone drops into its bed, two bolts fall in behind it, and then the hall holds its breath: an open fifth that swells and is not answered."""
    x = blank(2.6); put(x, thump(r, 52, .42, 1.1, .002), 0, -2); put(x, thump(r, 124, .2, .6), 0, -2); put(x, hit(r, "stone", 210, .5, 2.4, 30, 1.2), 0, 0); put(x, metal(r, 147, 2.0, 34, .42, .12, .6, .0008), .001, -1); put(x, hit(r, "iron", 610, .2, .5, 20, .8), .003, -5); put(x, rubble(r, .45, 70, 1700), .02, -13)
    for at, v in ((.105, -6), (.171, -4)): put(x, hit(r, "iron", 390, .35, .25, 16, .9), at, v); put(x, thump(r, 104, .09), at, v - 3)
    d = 1.95; t = time(d); e = curve([(0, 0), (.45, .14), (1.4, 1), (1.62, .85), (d, 0)], d, "smooth"); g = blank(d)
    for p, v in ((38, 0), (45, -2), (50, -2), (57, -6), (64, -13)): put(g, strings(r, hz(p), d, 7, .3, .3, .16, .003), 0, v)
    put(g, choir(r, hz(50), d, 6, "u", .5, .4, False, .15), 0, -7); a = shape(noise(d, r, -3), lambda f, u: peak(f, 260 + 520 * np.clip(u / 1.4, 0, 1), .7)); put(g, norm(a), 0, -9); put(x, norm(g * e[:, None]), .42, -8); return hall(x, .3)
@sound("ui_turn", "ui", loud=-25)
def turn(r, k):
    """A new turn: one bell of bronze, struck with leather. The hall answers and the tone stands in it."""
    x = blank(3.6); put(x, bronze(r, hz(62), 3.6, .15)); put(x, bronze(r, hz(50), 2.4, .8), .002, -13); put(x, bronze(r, hz(69), 2.2, .6), .003, -19); put(x, thump(r, 146, .12), 0, -14); return hall(x, .36)
@sound("ui_tick", "ui", loud=-38, takes=3)
def ratchet(r, k):
    """The pawl of a fine ratchet falls over one tooth: two touches, 5 ms apart."""
    x = blank(.07); put(x, hit(r, "iron", 2100 * 2 ** ((k - 1) / 14), .14, .05, 8, .5)); put(x, hit(r, "wood", 700 * 2 ** ((k - 1) / 20), .3, .35, 7, .3), .0045 + .0006 * k, -2); return desk(low(x, 9500), .12)

# ---------------------------------------------------------------- a province is chosen. The same table, the same finger, and four tones for four owners.

def table(): q = rng("map table"); x = blank(.9); put(x, hit(q, "wood", 330, .45, .8, 14, .5), 0, -3); put(x, thump(q, 128, .09), 0, -8); put(x, hit(q, "slate", 1250, .3, .3, 9, .4), .0025, -11); return x
@sound("ui_land_own", "ui", loud=-30)
def land_own(r, k): x = table(); put(x, bronze(r, hz(62), .8, .7), .002, -3); put(x, bronze(r, hz(69), .5, .8), .003, -10); put(x, pizz(r, hz(50), .5, .8), .002, -7); return desk(low(x, 7000), .3)
@sound("ui_land_free", "ui", loud=-31)
def land_free(r, k): x = table(); put(x, hit(r, "wood", 440, .4, 1.9, 5, .2), .002, 1); put(x, hit(r, "wood", 1130, .3, 1.2, 4, .2), .002, -9); return desk(low(x, 6000), .3)
@sound("ui_land_foe", "ui", loud=-30)
def land_foe(r, k): x = table(); put(x, hit(r, "iron", hz(56), .55, .7, 12, .4), .002, -1); put(x, thump(r, 82, .16), 0, -5); return desk(low(x, 5200), .3)
@sound("ui_land_rising", "ui", loud=-30)
def land_rising(r, k): x = table(); put(x, hit(r, "stone", 260, .6, 1.9, 22, 1), .002, 1); put(x, rubble(r, .2, 90, 1100), .012, -13); return desk(low(x, 4200), .3)

# ---------------------------------------------------------------- questions, refusals, saves

@sound("ui_ask", "ui", loud=-28)
def ask(r, k):
    """Something would be lost: one stroke with felt on a heavy bowl that is held back by the hand. Two close tones rub against each other."""
    x = blank(.95); q = [(110, .95, .5), (112.7, .8, .35), (220.6, .75, .9), (224.4, .6, .6), (304, .5, .8), (466, .38, .7), (640, .28, .5), (905, .16, .3)]; put(x, norm(struck(q, .95, r, .003, .3))); put(x, thump(r, 74, .2, .3, .003), 0, -13); put(x, low(hit(r, "wood", 210, 1.1, .8, 9, .6), 1500), 0, -10); return gallery(x, .25)
@sound("ui_fail", "ui", loud=-28)
def fail(r, k):
    """The key turns into the lock, the lock does not give: a click, metal that strains and buzzes behind a plate, and a dull stop."""
    x = blank(.62); put(x, hit(r, "iron", 760, .25, .16, 12, .7), 0, -3); d = .24; f = curve([(0, 74), (.17, 61), (d, 57)], d) * (1 + .03 * drift(d, 40, r)); b = pulse(f, .22) * (1 + .5 * drift(d, 60, r)); m = struck([(p * r.uniform(.98, 1.02), .035, a) for p, a in ((290, 1), (455, .9), (700, .7), (1080, .5), (1530, .3))], .05, r).mean(1); y = signal.oaconvolve(b, m)[:len(b)]; y = norm(low(y.astype(np.float32), 1700)) * curve([(0, 0), (.02, 1), (.19, .75), (d, 0)], d)
    put(x, pan(y), .045, -4); put(x, hit(r, "iron", 255, .7, .16, 14, .8), .285, 0); put(x, thump(r, 96, .12), .285, -2); return desk(low(x, 4200), .32)
@sound("ui_saved", "ui", loud=-28)
def saved(r, k):
    """A seal is pressed into warm wax: weight on wood, the wax gives way, the stamp comes loose, and a small tone says that it holds."""
    x = blank(.95); put(x, hit(r, "wood", 190, .9, 1.0, 12, .5), 0, -2); put(x, thump(r, 98, .14), 0, -3); w = shape(noise(.17, r, -2), lambda f, t: peak(f, 900 - 3000 * t, .6)); put(x, norm(w * curve([(0, 0), (.05, 1), (.17, 0)], .17, "smooth")[:, None]), .008, -13); put(x, paper(r, .06, [(0, .2), (.02, 1), (.06, 0)], .6, 500), .17, -15); put(x, bronze(r, hz(81), .8, .35), .185, -10); put(x, bronze(r, hz(74), .6, .6), .186, -15); return gallery(x, .2)
@sound("ui_torn", "ui", loud=-29)
def torn(r, k):
    """The wax breaks in three quick cracks, and a hand closes round the paper."""
    x = blank(.55)
    for at, p, v in ((0, 900, 0), (.021, 1350, -5), (.034, 700, -3)): put(x, hit(r, "slate", p, .16, .35, 12, 1.1), at, v)
    put(x, thump(r, 135, .08), 0, -6); put(x, paper(r, .43, [(0, .1), (.06, 1), (.14, .45), (.21, .95), (.31, .3), (.43, 0)], .55, 1500, -8, 1.3), .055, -1); return desk(low(x, 8500), .28)
@sound("ui_sweep", "ui", loud=-28)
def sweep(r, k):
    """All orders are taken back: the edge of a hand goes over the table from left to right and takes a handful of tags along; two of them fall over the edge."""
    x = blank(.8); s = scrape(r, .42, [(0, .25), (.16, 1), (.33, .8), (.42, 0)], "wood", 900, 700); put(x, s * np.stack([np.linspace(1, .5, len(s)), np.linspace(.5, 1, len(s))], 1), 0, -9); put(x, cloth(r, .42, [(0, .3), (.16, 1), (.42, 0)], 800, .4), 0, -10)
    for i in range(15): at = .5 * (i + r.uniform(0, .9)) / 15; put(x, pan(hit(r, "iron", r.uniform(1100, 2300), .2, r.uniform(.12, .3), 9, .5).mean(1), 1.7 * at / .5 - .85), at, r.uniform(-11, -2) - 5 * abs(at - .25) / .25)
    for at, v in ((.545, -10), (.615, -13)): put(x, pan(hit(r, "iron", r.uniform(1300, 1900), .3, .3, 9, .6).mean(1), .8), at, v); put(x, hit(r, "stone", 480, .4, 1, 9, .5), at, v - 2)
    return desk(low(x, 9000), .3)

# ---------------------------------------------------------------- paper, slate and light

@sound("ui_card", "ui", loud=-34, takes=2)
def card(r, k):
    """A thin slate slides out of its slot and stops."""
    x = blank(.3); d = .13 + .015 * k; put(x, scrape(r, d, [(0, .2), (d * .55, 1), (d, .1)], "slate", 1250 - 150 * k, 800, .4), 0, -3); put(x, hit(r, "slate", 780 - 70 * k, .35, .5, 10, .4), d, -1); put(x, thump(r, 170, .05), d, -9); return desk(low(x, 7500), .25)
@sound("ui_fold", "ui", loud=-30)
def fold(r, k):
    """Heavy paper is folded once: it bends, the two halves meet, and a thumb runs along the crease."""
    x = blank(.45); put(x, paper(r, .17, [(0, .35), (.07, 1), (.17, .2)], .9, 700, -4), 0, -6); put(x, thump(r, 150, .07, .3, .004), .15, -11); put(x, paper(r, .05, [(0, 1), (.05, 0)], .7, 1600, -3), .15, -3); put(x, paper(r, .17, [(0, 0), (.05, .8), (.13, 1), (.17, 0)], .35, 2600, -14, .6), .2, -7); return desk(low(x, 7500), .28)
@sound("ui_leaf", "ui", loud=-31, takes=3)
def leaf(r, k):
    """A page of the manual is turned: it lets go, sweeps over, and falls flat on the others."""
    x = blank(.5); a, b = ((.09, .235), (.12, .275), (.07, .205))[k]; put(x, paper(r, b, [(0, .55), (.03, .3), (a, 1), (b, .25)], .75 - .1 * k, 900, -2), 0, -4); put(x, paper(r, .09, [(0, 1), (.03, .4), (.09, 0)], .85, 1300, 1), b, -2); put(x, thump(r, 165 - 15 * k, .06, .3, .003), b, -7); p = np.linspace(.55, -.45, len(x)); return desk(low(x * np.stack([np.sqrt(1 - p), np.sqrt(1 + p)], 1), 7000), .28)
@sound("ui_line", "ui", loud=-30)
def line(r, k):
    """A line of light runs from the middle to both edges: a thin string of steel, rubbed and drawn apart to left and right, tighter and tighter, until it stands. The tone is made of friction, so it is alive and never pure."""
    d = 1.5; t = time(d); go = 1 - (1 - np.clip(t / .9, 0, 1)) ** 3; x = blank(d); e = curve([(0, 0), (.03, .7), (.4, 1), (.9, .5), (d, 0)], d, "smooth"); g = lambda u, y: np.interp(u, t[::240], y[::240])
    for side in (-1, 1):
        f = hz(69) * (1 + .002 * side) * (.91 + .09 * go) * (1 + .003 * drift(d, 11, r)); own = [drift(d, 13, r, .25, 1) for _ in range(22)]
        def string(q, u): return sum(g(u, own[j - 1]) * j ** -.6 * np.clip(g(u, go) * 15 - j + 4, 0, 1) * np.exp(-.5 * ((q - g(u, f) * j * np.sqrt(1 + .0011 * j * j)) / (7 + 2.2 * j)) ** 2) for j in range(1, 16)) + .012 * peak(q, 2400 + 3000 * g(u, go), .7)
        v = shape(noise(d, r, -1, False), string, 4096); w = partials(f, [1, .4, .3, .2, .14, .1, .07], d, r, .5); a = partials(f / 2, [.8, 1, .3, .2], d, r, .5); put(x, pan((norm(v) + .16 * norm(w) + .10 * norm(a)) * e, side * go * .95, False))
    put(x, hit(r, "iron", 1900, .2, .12, 8, .3), 0, -16); put(x, whoosh(r, .9, 300, 1100, 500, .35, .8, -4, .2, (0, 0)), 0, -15); return gallery(high(x, 150), .3)
def foil(r, seconds, points, top=1.0):
    """A large sheet of thin metal that bends: a crowd of narrow tones in a restless noise, all of which slide together as the sheet curves. points: time and how strongly it moves."""
    e = speedline(points, seconds); m = 38; own = [135 * (1 + i * .55 * r.uniform(.75, 1.25)) ** 1.12 * top for i in range(m)]; bend = [r.uniform(.5, 1.5) for _ in own]; k = np.linspace(0, seconds, n(seconds)); wave = drift(seconds, 9, r) * (.35 + e) * .2 + drift(seconds, 3.5, r) * .16; beat = [drift(seconds, 11, r, -.3, 1) for _ in own]
    def sheet(f, t):
        y = 0
        for i in range(m): c = own[i] * 2 ** (np.interp(t, k, wave) * bend[i]); y = y + np.maximum(0, np.interp(t, k, beat[i])) * (1 + i) ** -.2 * np.exp(-.5 * ((f - c) / (14 + .008 * c)) ** 2)
        return y + .035 * peak(f, 1500, 1.3)
    return put(norm(shape(noise(seconds, r, -2), sheet, 2048) * e[:, None]), paper(r, seconds, points, .35, 700, -20), 0, -9)
def shimmer(r, seconds, count, up=True):
    """The light of a hologram: many tiny touches of glass that belong to one chord."""
    y = blank(seconds + .5)
    for i in range(count): u = (i + r.random()) / count; p = r.choice([86, 89, 93, 98, 101, 105]); put(y, pan(glass(r, hz(p) * r.uniform(.997, 1.003), r.uniform(.15, .4), .9).mean(1), r.uniform(-.9, .9)), u * seconds, r.uniform(-16, -2) + (-9 * (1 - u) if up else -9 * u))
    return norm(y)
@sound("ui_unroll", "ui", loud=-28)
def unroll(r, k):
    """The globe opens into a flat map: a large sheet of thin metal rolls out, lies down, and light runs over it."""
    x = blank(1.3); put(x, foil(r, .72, [(0, .25), (.12, .7), (.42, 1), (.6, .5), (.72, 0)]), 0, -2); put(x, whoosh(r, .8, 220, 900, 380, .55, .9, -4, .15, (-.2, .2)), 0, -8); put(x, hit(r, "iron", 175, .8, .25, 18, .5), .6, -9); put(x, thump(r, 88, .18, .4, .004), .6, -6); put(x, shimmer(r, .6, 30), .28, -10); return gallery(low(x, 9000), .24)
@sound("ui_roll", "ui", loud=-29)
def roll(r, k):
    """The sheet runs together again, faster and higher, and closes with a clack."""
    x = blank(1.0); f = foil(r, .56, [(0, .2), (.15, .75), (.42, 1), (.56, 0)]); put(x, speed(f, curve([(0, .85), (.5, 1.3)], .5)), 0, -2); put(x, whoosh(r, .55, 420, 1100, 500, .75, .9, -4, .15, (.2, -.2)), 0, -9); put(x, hit(r, "iron", 330, .45, .2, 16, .7), .47, -4); put(x, hit(r, "iron", 480, .4, .12, 12, .5), .512, -11); put(x, thump(r, 105, .13), .47, -5); put(x, shimmer(r, .35, 12, False), .02, -17); return gallery(low(x, 9000), .22)

# ---------------------------------------------------------------- the table of the match

@sound("ui_dice", "ui", loud=-30)
def dice(r, k):
    """Three dice of bone on marble. Each bounces on a clock of its own, lower and faster, and lies still."""
    x = blank(.8)
    for d in range(3):
        at, gap, v, p = (0, .021, .055)[d], (.15, .19, .125)[d], (0, -2, -3)[d], (2150, 1800, 2500)[d]
        while gap > .02 and at < .72: b = pan(put(hit(r, "bone", p * r.uniform(.9, 1.12), .12, 1, 10, .7), hit(r, "stone", 820 * r.uniform(.85, 1.2), .25, .9, 12, .4), 0, -5).mean(1), (-.25, .03, .28)[d] + at * .2); put(x, b, at, v); at += gap * r.uniform(.85, 1.15); gap *= r.uniform(.55, .72); v -= r.uniform(3, 5.5)
    return gallery(low(x, 11000), .16)
@sound("ui_pennant", "ui", loud=-29)
def pennant(r, k):
    """The pole of a banner is set on stone, and its cloth falls open."""
    x = blank(.6); put(x, hit(r, "wood", 245, .5, 1.5, 14, .5)); put(x, hit(r, "stone", 420, .35, 1, 14, .8), 0, -4); put(x, thump(r, 104, .13), 0, -4); put(x, hit(r, "wood", 255, .6, 1.2, 10, .4), .052, -13); put(x, cloth(r, .42, [(0, 0), (.06, 1), (.13, .35), (.2, .75), (.42, 0)], 480, .15), .035, -9); return gallery(low(x, 7000), .2)
@sound("ui_gears", "ui", loud=-28)
def gears(r, k):
    """An orrery of brass turns into another position: a small wheel and a large one run, slow down, and a catch falls in."""
    x = blank(1.3); e = lambda t: np.sin(np.pi * np.clip(t / .72, 0, 1)) ** .6
    for teeth, p, v, w in ((46, 1500, -7, -.35), (17, 610, -3, .3)):
        go = np.cumsum(e(time(.72))); go = go / go[-1] * teeth
        for i in range(teeth): at = float(np.searchsorted(go, i + .3)) / SR + r.normal(0, .0012); put(x, pan(hit(r, "brass", p * r.uniform(.96, 1.05), .3, .045, 9, .5).mean(1), w), max(0, at), v + r.uniform(-5, 0) + todb(.3 + .7 * e(at)))
    put(x, norm(foil(r, .74, [(0, 0), (.35, 1), (.74, 0)], .8)), 0, -19); put(x, hit(r, "iron", 420, .5, .2, 16, .7), .745, 0); put(x, thump(r, 112, .14), .745, -3); put(x, hit(r, "brass", 590, .4, .55, 12, .3), .748, -4); put(x, hit(r, "brass", 880, .4, .4, 9, .3), .79, -13); return gallery(low(x, 9000), .24)

# ---------------------------------------------------------------- the pyramid of the Colors, and the seat

def cracks(r, seconds, count, pitch=1700, start=.004, wide=.6):
    """Stone tears: one snap, and behind it a run of smaller ones that thins out as it wanders through the stone."""
    x = blank(seconds + .25); put(x, hit(r, "stone", pitch, .12, 1.2, 20, 1.6)); side = r.choice([-1, 1]) * wide
    for at in np.sort(start * (seconds / start) ** r.random(count)): u = at / seconds; put(x, pan(hit(r, "stone", pitch * 2 ** r.uniform(-1, 1.1), .1 + .1 * r.random(), r.uniform(.5, 1.4), 10, 1.3).mean(1), side * (u ** .5 * 1.6 - .6) + r.uniform(-.2, .2)), at, -4 - 9 * u ** .5 - r.exponential(5))
    return x
def falls(r, pitch, loud=0, times=3, gap=.16, hard=1.0):
    """A piece of stone falls and jumps a few times."""
    x = blank(1.2); at = 0
    for i in range(times): put(x, hit(r, "stone", pitch * r.uniform(.88, 1.14), .3 / hard, 1.5, 18, .9), at, loud); put(x, thump(r, pitch * .42, .1), at, loud - 5); at += gap * r.uniform(.85, 1.2); gap *= .55; loud -= r.uniform(4, 7)
    return x
@sound("ui_crack_1", "ui", loud=-26)
def crack_1(r, k):
    """A hairline crack: it ticks through the stone and is gone."""
    x = blank(.8); put(x, cracks(r, .42, 34, 2300)); put(x, hit(r, "stone", 520, .4, 1.6, 14, .4), 0, -6); put(x, thump(r, 150, .1), 0, -10); put(x, rubble(r, .4, 26, 3200), .06, -22); return gallery(x, .26)
@sound("ui_crack_2", "ui", loud=-23)
def crack_2(r, k):
    """A deep crack: the whole block of marble jumps, and the tear runs on inside of it."""
    x = blank(1.1); put(x, cracks(r, .6, 46, 1150)); put(x, hit(r, "stone", 235, .5, 2.6, 26, .9), 0, 0); put(x, thump(r, 78, .3, .9), 0, -2); put(x, scrape(r, .32, [(0, .2), (.05, 1), (.32, 0)], "stone", 420, 700, 1.0, .4), .03, -9); put(x, cracks(r, .25, 16, 800), .19, -7); put(x, rubble(r, .6, 34, 2200), .12, -17); return court(x)
@sound("ui_crack_3", "ui", loud=-21)
def crack_3(r, k):
    """The stone breaks: a tear, the break itself, a block that slides away, and its pieces fall on the floor."""
    x = blank(1.7); put(x, cracks(r, .3, 40, 1300), 0, -2); put(x, cracks(r, .5, 40, 700), .115, 0); put(x, hit(r, "stone", 160, .6, 3.2, 30, 1), .115, 1); put(x, thump(r, 62, .42, 1.1), .115, 0); put(x, thump(r, 135, .18), 0, -7); put(x, scrape(r, .45, [(0, 0), (.1, 1), (.3, .7), (.45, 0)], "stone", 330, 900, 1.2, .45), .14, -5)
    for at, p, v, w in ((.42, 300, -2, -.5), (.56, 520, -6, .5), (.68, 250, -3, .15), (.86, 760, -10, -.3)): put(x, pan(falls(r, p, 0).mean(1), w), at, v)
    put(x, rubble(r, 1.1, 60, 1500), .3, -11); return court(x, .26)
@sound("ui_heal", "ui", loud=-27)
def heal(r, k):
    """The grains run back, more and more of them, and the stone closes with a warm knock at .7."""
    x = blank(1.4); back = put(rubble(r, .68, 90, 1500), rubble(r, .68, 60, 700), 0, -3)[::-1]; put(x, norm(back) * np.stack([np.linspace(1.2, .8, len(back)), np.linspace(.6, .8, len(back))], 1), .015, -4); put(x, scrape(r, .69, [(0, .3), (.45, .6), (.66, 1), (.69, 0)], "stone", 620, 800, .8, .4), 0, -6); put(x, hit(r, "stone", 260, .6, 2.4, 20, .6), .7, 0); put(x, hit(r, "wood", 330, .6, 1.4, 12, .4), .7, -1); put(x, thump(r, 98, .18), .7, -5); put(x, pizz(r, hz(50), .7, .8), .702, -8); put(x, bronze(r, hz(57), .7, 1), .703, -14); return gallery(low(x, 7000), .24)
def city_horn(r, d, pitch, fifth=.6):
    """A horn on a roof, driven by compressed air: the plate growls, the tone climbs into its pitch as the pressure comes, and sags when it goes."""
    t = time(d); p = curve([(0, 0), (.13, .9), (d * .5, 1), (d - .28, .95), (d, 0)], d, "smooth"); f = pitch * (.88 + .12 * p) * (1 + .004 * drift(d, 9, r)); growl = 1 + .22 * np.sin(phase(f / 6)) * drift(d, 5, r, .3, 1); h = blank(d)
    for q, w, v in ((1, -.2, 1), (1.009, .2, .8), (1.334, 0, fifth)): put(h, pan(pulse(f * q, .24, r.random()), w), 0, todb(v))
    h = h + .25 * noise(d, r, -1); g = np.linspace(0, d, len(p)); h = shape(h * (p * growl)[:, None], lambda q, u: np.minimum(1, (q / 170) ** 2) / (1 + (q / (300 + 1700 * np.interp(u, g, p))) ** 3), 1024); return norm(bell(bell(h, 640, 6, 1.5), 1150, 5, 2))
@sound("ui_rival_claims", "ui", loud=-20)
def rival_claims(r, k):
    """A rival claims the seat. A gong that is not ours, and over the roofs of a city the horn of an alarm. It comes back from the towers, and a second one answers from farther off, a half tone too low."""
    x = blank(3.9); put(x, gong(r, 52, 3.6, .3, .32), 0, 2); put(x, hit(r, "iron", 208, 1.2, .5, 16, .6), 0, -8); a, b = city_horn(r, 1.45, 155.6), city_horn(r, 1.3, 146.8, .3); city = blank(3.6)
    for h, at, v, w, c in ((a, 0, 0, -.3, 2600), (a, .29, -9, .7, 1500), (a, .55, -13, -.8, 1100), (b, 1.05, -7, .55, 1100), (b, 1.42, -15, -.5, 700)): put(city, pan(low(h, c, 1).mean(1), w), at, v)
    put(x, width(echo(high(fade(city, 0, .4), 130), room(2.6, .7, 1, .05, "over the city"), .45, .6), .7), .32, -1); return hall(fade(x, 0, .5), .14)
@sound("ui_drum", "ui", loud=-24)
def royal_drum(r, k):
    """One stroke of the royal drum. Skin, a wooden shell, and the chains of its frame that shiver."""
    x = blank(1.6); put(x, drum(r, 63, 1.5, .5, .3, 1, .2)); put(x, hit(r, "wood", 172, .7, 2.2, 18, .9), 0, -3); put(x, norm(band(noise(.09, r, -1.5), 260, 2400, 1) * decay(.09, .07, .0008)[:, None]), 0, -5); put(x, grains(r, .3, curve([(0, 260), (.3, 20)], .3), lambda j: hit(r, "iron", r.uniform(1300, 2600), .3, .1, 7, .3), 6, curve([(0, .6), (.05, 1), (.3, 0)], .3)), .012, -30); return hall(x, .24)
@sound("ui_reach", "ui", loud=-25)
def reach(r, k):
    """The seat is within reach: two high bells, F and the A above it, and a breath of light behind them."""
    x = blank(2.0); put(x, bronze(r, hz(77), 1.5, .2), 0, -2); put(x, bronze(r, hz(81), 1.9, .15), .2, 0); put(x, bronze(r, hz(65), 1.6, .7), .003, -9); put(x, bronze(r, hz(69), 1.6, .7), .203, -9); put(x, glass(r, hz(93), .7, .8), .204, -21); g = choir(r, hz(69), 1.5, 6, "a", .5, .7, True, .15); put(x, high(g, 300), .12, -19); return hall(x, .3)
@sound("ui_broke", "ui", loud=-25)
def broke(r, k):
    """The House cannot pay its legions: the lid of an empty chest falls shut, and the hollow in it answers with a low tone."""
    x = blank(1.3); box = struck([(118, .30, 1), (171, .24, .8), (243, .17, .8), (352, .12, .6), (505, .08, .4), (760, .05, .25)], .45, r, .0015, .3); put(x, norm(box), 0, -2); put(x, hit(r, "wood", 330, .35, 1.4, 18, .9), 0, 1); put(x, hit(r, "iron", 890, .25, .12, 9, .6), .006, -14); put(x, norm(box), .118, -12); put(x, hit(r, "wood", 350, .4, 1, 14, .7), .118, -9); t = time(1.1)
    y = partials(hz(38), [.5, 1, .5, .35, .2, .12, .07], 1.1, r, .2) + .5 * partials(hz(38) * 1.012, [.3, .8, .4, .2], 1.1, r, .2); put(x, pan(y * np.minimum(1, t / .05) * decay(1.1, 1.3)), .04, -13); return gallery(low(x, 5500), .28)
@sound("ui_radar", "ui", loud=-28)
def radar(r, k):
    """A world is in danger: three soft low pulses, .52 s apart, each a little more urgent. A felt hammer on a great bowl that lies in the dark behind the map: every pulse breathes in the bowl before it is gone."""
    x = blank(2.0); bowl = [(1, .50, 1), (1.012, .42, .7), (2.02, .34, .55), (3.03, .22, .40), (4.21, .15, .24), (5.6, .10, .14)]
    for i in range(3):
        v = -4 + 2 * i; put(x, norm(struck([(hz(50) * q * r.uniform(.998, 1.002), d, a) for q, d, a in bowl], .55, r, .006, .25)), .52 * i, v); put(x, low(thump(r, 98, .13, .3, .004), 700), .52 * i, v - 9)
        air = shape(noise(.4, r, -1.5), lambda f, t: peak(f, hz(62) * (1 - .15 * t), .10) + .6 * peak(f, hz(74), .08) + .10 * peak(f, 900, .8), 2048) * curve([(0, 0), (.02, 1), (.12, .5), (.4, 0)], .4, "smooth")[:, None]; put(x, norm(air), .52 * i, v - 8)
    return inside(x, dict(t60=1.6, dark=.75, size=.6, before=.03, seed="behind the map"), .32, 100)
def count(r, up):
    """A short run of coins that are counted on a pile."""
    x = blank(.6); m = 7
    for i in range(m): u = i / (m - 1); h = 2 ** ((u if up else 1 - u) * .8) * r.uniform(.98, 1.02); at = .29 * u ** .9 + r.uniform(0, .008); v = -7 + 5 * u + r.uniform(-1.5, 0); put(x, pan(coin(r, 1650 * h, .14 + (.16 if i == m - 1 else 0), .25).mean(1), (u - .5) * .6), at, v); put(x, hit(r, "wood", 390 * h, .4, .9, 8, .4), at, v - 4)
    return desk(low(x, 9500), .26)
@sound("ui_more", "ui", loud=-33)
def more(r, k): return count(r, True)
@sound("ui_less", "ui", loud=-33)
def less(r, k): return count(r, False)

# ---------------------------------------------------------------- Festus: gut strings on a small body of wood, and a bell of copper that has seen better days

ROOM = dict(t60=.7, dark=.65, size=.2, before=.005, seed="a room full of files")
def study(x, wet=.24): return inside(x, ROOM, wet)
def his_bell(r, pitch=hz(86), seconds=.8): return bronze(r, pitch, seconds, .15, 1.0)
@sound("fest_note", "ui", loud=-29, takes=2)
def fest_note(r, k):
    """Festus has something to say: the bell and then two notes, or the two notes and then the bell."""
    x = blank(1.4); a, b, c = ((.05, .27, 0), (0, .20, .37))[k]; put(x, pizz(r, hz(50), 1.2), a, 0); put(x, pizz(r, hz(57), 1.0), b, -2 + k); put(x, his_bell(r, hz(86)), c, -6 - 2 * k); return study(x)
@sound("fest_full", "ui", loud=-27)
def fest_full(r, k):
    """His motif: up a fifth, and home again step by step, with a small wait before the last note as if he looked over his glasses."""
    x = blank(3.2)
    for at, p, v in ((0, 50, 0), (.29, 57, -1), (.68, 55, -2), (.90, 53, -3), (1.12, 52, -3), (1.50, 50, 0)): put(x, pizz(r, hz(p), 1.7), at + r.uniform(0, .008), v)
    put(x, pizz(r, hz(38), 1.7, .8), 1.503, -7); put(x, pizz(r, hz(45), 1.2, .8), .004, -10); put(x, his_bell(r, hz(86), 1.1), 1.56, -8); put(x, his_bell(r, hz(81), .9), 1.565, -15); return study(x, .28)
@sound("fest_low", "ui", loud=-29)
def fest_low(r, k): x = blank(1.4); put(x, low(his_bell(r, hz(84), .7), 3500), 0, -12); put(x, pizz(r, hz(48), 1.3, .95), .06, 0); put(x, pizz(r, hz(55), 1.1, .95), .33, -2); put(x, pizz(r, hz(36), 1.2, .9), .062, -9); return study(low(x, 2600), .3)
def nib(r, strokes):
    """A pen on paper. strokes: start, length and speed of each."""
    x = blank(max(a + d for a, d, _ in strokes) + .1)
    for a, d, v in strokes: put(x, scrape(r, d, [(0, .3), (d * .4, 1), (d, .15)], "bone", 1700 * v, 1500, .25, .15), a, 0); put(x, paper(r, d, [(0, .4), (d * .5, 1), (d, 0)], .2, 900, -20, .5), a, -7)
    return norm(x)
@sound("fest_done", "ui", loud=-30)
def fest_done(r, k):
    """A step is done: the pen makes a tick, and two small notes nod."""
    x = blank(1.0); put(x, hit(r, "bone", 900, .25, .8, 8, .8), 0, -9); put(x, nib(r, ((0, .05, .8), (.062, .11, 1.25))), 0, -6); put(x, pizz(r, hz(57), .7, .5), .19, -2); put(x, pizz(r, hz(62), .8, .5), .30, 0); return study(x)
@sound("fest_chapter", "ui", loud=-26)
def fest_chapter(r, k):
    """A chapter is done: a fanfare for a small band, two horns and gut strings in F, and coins that are laid on the table one after another."""
    x = blank(2.7)
    for at, p, d in ((0, 60, .2), (.17, 65, .2), (.34, 69, .22)): put(x, brass(r, hz(p), d, 2, .03, .1, .35), at, -5); put(x, pizz(r, hz(p - 12), .8, .5), at, -3)
    for p, v in ((53, -4), (60, -7), (65, -6), (69, -5), (72, -5)): put(x, brass(r, hz(p), 1.05, 2, .04, .55, .38), .53, v - 3); put(x, pizz(r, hz(p - 12 if p > 53 else p), 1.2, .5), .53 + (p - 53) * .0015, v - 1)
    put(x, his_bell(r, hz(89), 1.0), .535, -13); put(x, drum(r, 98, .5, .25, .2, 1, .2), .53, -10)
    for i, at in enumerate((1.17, 1.34, 1.485, 1.60)): put(x, coin(r, 2500 * 1.06 ** i, .3, .2), at, -9 + i * .7); put(x, hit(r, "wood", 380, .4, .6, 8, .3), at, -15)
    return study(low(x, 9000), .32)
@sound("fest_no", "ui", loud=-31)
def fest_no(r, k):
    """A click beside the frame: he taps a finger on the wood, twice."""
    x = blank(.4)
    for at, v, p in ((0, 0, 1), (.135, -2.5, .97)): put(x, hit(r, "wood", 255 * p, 1.0, .8, 10, .5), at, v); put(x, hit(r, "bone", 640 * p, .8, .5, 7, .4), at + .001, v - 9); put(x, thump(r, 118, .07), at, v - 6)
    return study(low(x, 4000), .2)
@sound("fest_cough", "ui", loud=-30, takes=2)
def fest_cough(r, k):
    """A dry remark: a knock on wood, and a string that slides up a little as an eyebrow does. In the other take it slides down."""
    x = blank(.85); put(x, hit(r, "wood", (520, 430)[k], .35, 1.5, 7, .4)); put(x, hit(r, "wood", (760, 640)[k], .3, 1, 6, .3), .075 + .015 * k, -8); d = .55; g = curve([(0, 1), (.05, 1), (.2, (1.19, .8)[k]), (d, (1.19, .8)[k])], d, "smooth"); put(x, pizz(r, hz((50, 53)[k]), d, .7, g), .15 + .02 * k, -3); return study(x)

# ---------------------------------------------------------------- the panels of the Colors

@sound("caste_gold", "ui", loud=-29)
def caste_gold(r, k): x = blank(1.2); put(x, bronze(r, hz(81), 1.1, .35), 0, -2); put(x, bronze(r, hz(74), 1.0, .6), .002, -9); put(x, cloth(r, .5, [(0, .25), (.13, 1), (.24, .4), (.34, .7), (.5, 0)], 1300, 1), .02, -9); return court(x, .26)
@sound("caste_silver", "ui", loud=-30)
def caste_silver(r, k):
    """A heavy coin falls on a marble table, dances, and lies still. One hears the table more than the silver."""
    x = blank(1.0); at, gap, v = 0, .19, 0
    while gap > .010: put(x, coin(r, 1580 * r.uniform(.985, 1.015), .42 if v > -8 else .2, .17), at, v - 7); put(x, hit(r, "stone", 430, .35, 2.2, 18, .6), at, v + 2); put(x, thump(r, 190, .07), at, v - 2); at += gap; gap *= .66; v -= 2.6
    return gallery(low(x, 7000, 1), .2)
@sound("caste_copper", "ui", loud=-30)
def caste_copper(r, k):
    """A stamp on a pile of papers, and a ring of keys that is put down."""
    x = blank(.8); put(x, hit(r, "wood", 210, .7, 1, 12, .6), 0, 0); put(x, thump(r, 112, .11), 0, -3); put(x, paper(r, .06, [(0, 1), (.06, 0)], .8, 900, -4), 0, -8); put(x, hit(r, "iron", 1300, .3, .1, 8, .4), .045, -16)
    for at in (.2, .222, .251, .27, .305, .36, .41): put(x, pan(hit(r, "iron", r.uniform(1700, 3400), .16, r.uniform(.2, .45), 8, .3).mean(1), r.uniform(-.4, .4)), at, -9 + r.uniform(-5, 0) - (at - .2) * 22)
    return desk(low(x, 9500), .3)
@sound("caste_blue", "ui", loud=-30)
def caste_blue(r, k):
    """Two calm tones of a console on a bridge, soft as breath on glass, with the hum of the ship below."""
    x = blank(1.3)
    for at, p, v in ((0, 69, -1), (.21, 74, 0)): d = .85; t = time(d); f = hz(p); y = np.sin(phase(np.full(len(t), f)) + .9 * np.exp(-t / .09) * np.sin(phase(np.full(len(t), f * 2.0)))) + .3 * np.sin(phase(np.full(len(t), f * 1.004))) + .10 * np.sin(phase(np.full(len(t), f * 3.01))) * np.exp(-t / .12); put(x, pan((y * decay(d, .75, .012)).astype(np.float32), (-.25, .25)[p > 70]), at, v - 3); put(x, band(noise(.05, r, -1), f * 1.5, f * 6) * decay(.05, .04, .004)[:, None] * 3, at, -14)
    put(x, hum(r, 1.0, 73.4, (.5, 1, .5, .3, .2)) * curve([(0, 0), (.1, 1), (.5, .7), (1, 0)], 1.0, "smooth"), 0, -17); return inside(x, dict(t60=1.0, dark=.4, size=.3, before=.008, seed="a bridge"), .34)
@sound("caste_gray", "ui", loud=-30)
def caste_gray(r, k):
    """Heels come together. Two boots, never quite at once."""
    x = blank(.6)
    for at, p, v, w in ((0, 1, 0, -.25), (.011, 1.09, -2, .25)): b = put(hit(r, "wood", 480 * p, .28, .7, 12, 1.0), hit(r, "stone", 900 * p, .25, .8, 12, .8), 0, -3); put(x, pan(b.mean(1), w), at, v); put(x, thump(r, 128 * p, .07), at, v - 6)
    put(x, cloth(r, .12, [(0, .4), (.03, 1), (.12, 0)], 700, .2), 0, -17); put(x, hit(r, "iron", 2100, .3, .12, 7, .3), .03, -22); return gallery(low(x, 9000), .26)
@sound("caste_red", "ui", loud=-29)
def caste_red(r, k):
    """A pick bites into rock, splinters, and the one who swings it breathes out."""
    x = blank(1.0); put(x, hit(r, "iron", 1180, .16, .3, 12, .9), 0, -4); put(x, hit(r, "stone", 330, .3, 1.8, 20, 1.2), 0, 0); put(x, thump(r, 120, .12), 0, -4); put(x, rubble(r, .4, 60, 1800), .015, -14); put(x, breath(r, .42, out=True), .23, -13); return inside(x, dict(t60=1.5, dark=.6, size=.45, before=.012, seed="a gallery of a mine"), .3)
