"""The sounds of the map: the air of each world, the flights between them, and everything that the replay of a turn shows. The map is seen from very high, so most of it comes from far below: dull at the edges, wide, with the echo of the land in it. What happens in space is heard through a hull."""
from book import sound
from tones import *

# ---------------------------------------------------------------- places

@functools.lru_cache(16)
def place(t60, dark, size, before, seed):
    """A room whose depth has been taken back: room() answers low tones fifteen dB louder than middle ones, and every blow would come out of it as a drone."""
    return shelf(shelf(room(t60, dark, size, before, seed), 260, -9, False), 80, -8, False)
def plain(x, wet=.4): return echo(x, place(2.8, .8, .95, .03, "plain"), wet)       # open land between far hills
def marble(x, wet=.4): return echo(x, place(3.2, .35, .85, .026, "marble"), wet)   # a hall of the Golds
def street(x, wet=.35): return echo(x, place(1.4, .5, .55, .014, "street"), wet)   # between houses
def cave(x, wet=.5): return echo(x, place(4.4, .6, 1.0, .045, "cave"), wet)        # far below the ground
def mine(x, wet=.4): return echo(x, place(1.9, .6, .4, .012, "mine"), wet)         # a gallery
@functools.lru_cache(1)
def _plate():
    r = rng("hull"); x = struck([(f * r.uniform(.98, 1.02), r.uniform(.3, .9) * (200 / f) ** .2, r.uniform(.3, 1) * (f / 300) ** .25) for f in np.geomspace(62, 1900, 60)], 1.2, r, .0005, .8); return x / np.sqrt(np.sum(x ** 2) / 2)
def hull(x, ring_=.6, top=1700, wet=.3):
    """What a ship lets through: the walls take the high tones, and sound themselves."""
    y = low(stereo(x), top, 2); y = np.pad(y, ((0, n(.6)), (0, 0))); return echo(y + ring_ * signal.oaconvolve(y, _plate(), axes=0)[:len(y)].astype(np.float32), place(1.3, .7, .35, .006, "hull"), wet)

# ---------------------------------------------------------------- putting layers together

def lay(into, x, at=0.0, loud=0.0): x = stereo(x); return put(into, x * float(db(loud - max(loudest(x, .1), -90))), at)   # like put(), but loud says how loud the ear takes it: 0 the main thing, -6 beside it, -16 behind it
def strew(into, r, make, count, start, end, loud=(-14, 0), wide=.9, air=(1200, 8000), pool=6, bend=.25):
    """Many of one kind, strewn over a stretch of time: near and far, left and right, high and low."""
    many = [make(r) for _ in range(min(pool, count))]; many = [x * float(db(-loudest(x, .1))) for x in many]
    for k in range(count): near = r.random(); put(into, low(pan(speed(many[k % len(many)], 2 ** r.uniform(-bend, bend)), r.uniform(-wide, wide)), air[0] * (air[1] / air[0]) ** near, 1), start + (end - start) * (k + r.random()) / count, loud[0] + (loud[1] - loud[0]) * near)
    return into
def glue(x, over=-15, ratio=1.9, warm=1.25): return drive(squeeze(norm(shelf(high(x, 34), 75, -3, False), -1), over, ratio, .006, .14), warm)      # makes one sound out of many layers
def fin(x, seconds, out=.5): return fade(x[:n(seconds)], .0012, out)
def lev(x, *points): return stereo(x) * curve(points, len(x) / SR, "smooth")[:len(x), None]                               # moves the level of a layer along (time, level)
def duck(x, *ats, by=9.0, back=.45):
    """Everything makes room for a blow: the bed drops at each of these times and comes back slowly. The ear does the same after a real one."""
    t = time(len(x) / SR)[:len(x)]; g = np.zeros(len(x))
    for at in ats: g = np.minimum(g, np.where(t < at, -by * np.clip((t - at + .02) / .02, 0, 1), -by * np.exp(-np.maximum(t - at, 0) / back * 1.6)))
    return (x * db(g)[:, None]).astype(np.float32)
def open_(x, *points): m, s = x.mean(1, keepdims=True), (x[:, :1] - x[:, 1:]) / 2 * curve(points, len(x) / SR, "smooth")[:len(x), None]; return np.concatenate([m + s, m - s], 1).astype(np.float32)   # the same with its width

# ---------------------------------------------------------------- what things are made of here

def rush(r, seconds, tone, loud, wide=.8, tilt=-3, rough=.25, fast=14):
    """Air that is moved: noise whose tone and level follow lines of (time, value)."""
    g = np.linspace(0, seconds, 600); c = curve(tone, g, "exp"); y = shape(noise(float(seconds), r, tilt), lambda f, t: peak(f, np.interp(t, g, c), wide) + .10 * peak(f, np.interp(t, g, c) * 3.1, wide), 1024 if seconds < 1 else 2048); return norm(y * (curve(loud, float(seconds), "smooth") * (1 + rough * drift(float(seconds), fast, r)))[:, None], -3)
def blast(r, seconds, size=1.0, crack=.6, dirt=.35, pitch=48, roll=.6, top=6500):
    """An explosion on land: a snap, a blow on the chest, burning air that tears itself apart in several gusts, thunder that rolls off over the land, and what comes down again."""
    seconds = float(seconds); t = time(seconds); out = blank(seconds); wob = 1 + .10 * drift(seconds, 24, r); chest = np.tanh(2.2 * np.sin(phase(pitch * wob * (1 + 3.4 * np.exp(-t / (.015 * size + .004)) + .3 * np.exp(-t / (.09 * size))))) * decay(seconds, .75 * size + .15, .0015) * (1 + .5 * drift(seconds, 17, r))); out += pan(chest) * .46
    g = np.linspace(0, seconds, 900); cut = curve([(0, top), (.03 * size, top * .55), (.22 * size, 1100 / size ** .5), (.9 * size + .1, 380 / size ** .5), (max(seconds, 1.2 * size + .2), 150)], g, "exp"); body = shape(noise(seconds, r, -2.6), lambda f, u: 1 / (1 + (f / np.interp(u, g, cut)) ** 2.6), 1024)
    e = decay(seconds, .5 * size + .1, .0008) + sum(r.uniform(.25, .6) * np.where(t > a, 10 ** (-3 * np.maximum(t - a, 0) / (.6 * size + .1)) * (1 - np.exp(-np.maximum(t - a, 0) / .006)), 0) for a in size * r.uniform(.03, .28, 4)); out += norm(body * (e * (1 + .45 * drift(seconds, 34, r)))[:, None], -2) * 1.05; torn = band(noise(seconds, r, -1.5), 260, 2600, 1); out += norm(torn * (decay(seconds, .34 * size ** .7 + .06, .0006) * (1 + .9 * drift(seconds, 70, r)))[:, None], -3) * .55 * min(1, crack + .3)
    if roll: thunder = shape(noise(seconds, r, -4), lambda f, u: peak(f, 105 / size ** .4, 1.0) + .22 * peak(f, 330, .8)); out += norm(thunder * ((1 - np.exp(-t / (.09 * size))) * 10 ** (-3 * t / (2.6 * size + .3)) * (1 + .8 * drift(seconds, 5.5, r)))[:, None], -3) * roll * .6
    if crack: put(out, high(noise(.05, r, .5) * decay(.05, .022, .0002)[:, None], 700), 0, todb(crack) + 7)
    if dirt: put(out, norm(low(rubble(r, min(seconds * .8, 1 + size), 46 / size ** .5, 1100 / size ** .5), 4200 / size ** .5, 2), -10), .10 * size, todb(dirt))
    return norm(drive(norm(out, -1), 1.9), -1)
def bolt(r, pitch=620, seconds=.24):
    """A shot of burning gas: a hard snap, a tone that falls too fast to be a tone, a thump behind it."""
    pitch *= r.uniform(.8, 1.25); t = time(seconds); f = pitch * (.3 + 1.7 * np.exp(-t / .009) + .3 * np.exp(-t / .05)); x = .6 * np.tanh(2.5 * (np.sin(phase(f)) + .5 * np.sin(phase(f * 1.53)))) * decay(seconds, .13, .0005) + 3 * band(noise(seconds, r, 0, False), 600, 4800) * decay(seconds, .075, .0003) + 4 * low(noise(seconds, r, -2, False), 320) * decay(seconds, .17, .0015); return norm(pan(x), -3)
def flyby(r, seconds, near, side=1, pace=13, pitch=380, whine=.35, body=420, burn=.35, mach=.4):
    """A fast machine passes. near: when it is closest. Its pitch sinks as it goes by, far away only the low part is left, and the ground throws its noise back, so that a hollow tone slides through it."""
    seconds = float(seconds); t = time(seconds); u = (t - near) * pace; d = np.sqrt(1 + u * u); bend = 1 / (1 + mach * u / d); g = np.linspace(0, seconds, 500); dd, bb = np.interp(g, t, d), np.interp(g, t, bend)
    gas = shape(noise(seconds, r, -1.5, False), lambda f, q: (peak(f, body * np.interp(q, g, bb), .9) + .55 * peak(f, body * 4.5 * np.interp(q, g, bb), .8) + .7 * peak(f, 130 * np.interp(q, g, bb), .7)) / (1 + (f / (8500 / np.interp(q, g, dd) ** .75)) ** 2), 1024) * (1 + burn * drift(seconds, 45, r)); i = np.arange(len(gas)); gas = norm(gas + .75 * np.interp(i - (.0007 + .0042 / d) * SR, i, gas), -2)
    fan = sum(a * saw(pitch * q * bend * (1 + .004 * drift(seconds, 6, r)), r.random()) for q, a in ((1, 1), (1.012, .8), (2.31, .35))); return norm(fade(pan((gas + whine * .35 * low(fan, 5200, 1)) * d ** -1.3, side * .9 * u / d), .03, .05), -2)
def dome(r, seconds, pitch=88, sizzle=.5, long=1.0, blow=1.0):
    """A shield of energy takes a blow: pressure, then the whole dome sounds, deep and not quite in tune with itself, and current runs over it."""
    seconds = float(seconds); t = time(seconds); out = blank(seconds); bend = 1 + .16 * np.exp(-t / .05)
    for k, q in enumerate((1, 1.51, 2.03, 2.71, 3.46, 4.21, 5.33, 6.62, 8.1, 9.9)):
        a, start, up = (k + 1) ** -.35 * r.uniform(.6, 1), r.random(), .002 + .012 * r.random() * (k > 1)
        for c in (0, 1): out[:, c] += a * np.sin(phase(pitch * q * bend * r.uniform(.997, 1.003), start)) * (1 - np.exp(-t / up)) * 10 ** (-3 * t / (seconds * long * 1.25 / (1 + .28 * k))) * (1 + .4 * drift(seconds, 5 + 2 * k, r))
    out = norm(drive(norm(out, -2), 1.6), -4); arc = band(noise(seconds, r, 0), 1300, 6500, 1) * ((np.sin(phase(100 + 9 * drift(seconds, 6, r))) > .2) * np.clip(.35 + drift(seconds, 22, r), 0, 1) * 10 ** (-3 * t / (seconds * long * .8)))[:, None]; put(out, norm(arc), 0, todb(sizzle) - 4)
    put(out, rush(r, min(seconds, .5), [(0, 350), (.05, 2600), (.5, 420)], [(0, .6), (.03, 1), (.5, 0)], 1.0), 0, -13); return norm(put(out, norm(drum(r, pitch * .55, min(seconds, 1.2), .6, 1.4, 1, 0)), 0, todb(blow) - 5), -1)
def tear(r, seconds, rate, pitch=170, rough=.5, level_=None, modes=24, long=.45):
    """Metal is bent until it gives way: it holds and slips, holds and slips, and every slip strikes the whole plate. rate: slips in a second, as (time, value). Slow it is a groan, fast it is a scream."""
    seconds = float(seconds); f = curve(rate, seconds, "exp") * (1 + .4 * drift(seconds, 13, r)); hits = np.nonzero(np.diff(np.floor(np.cumsum(f) / SR)) > 0)[0]; x = np.zeros((n(seconds), 1), np.float32); x[hits, 0] = r.uniform(.15, 1, len(hits)) ** 1.6 * r.choice([-1, 1], len(hits)); x += low(noise(seconds, r, -1, False), 5000)[:, None] * .012
    y = signal.oaconvolve(x, metal(r, pitch, long, modes, .75, .35, .7), axes=0)[:n(seconds)]; y = y * (1 + .6 * drift(seconds, 9, r))[:, None]; y = fade(norm(drive(norm(y, -1), 1 + 3 * rough), -2), .002, min(.12, seconds / 4)); return y if level_ is None else lev(y, *level_)
def gong(r, pitch, seconds, bright=.6):
    """A great gong: first only the depth, then the high tones bloom out of it, and die long before it."""
    seconds = float(seconds); t = time(seconds); out = blank(seconds)
    for k in range(96):
        q = 1 if k == 0 else 1.5 + 44 * ((k + r.uniform(-.45, .45)) / 95) ** 2.1; up = .0015 + .16 * min(1, q / 14) * r.uniform(.4, 1.3); side = r.uniform(-.7, .7); long = seconds * 1.15 / (1 + .13 * (q - 1)); m = min(len(t), n(long * 1.2)); u = t[:m]
        x = q ** (-1.15 + .6 * bright) * r.uniform(.3, 1) * np.sin(2 * np.pi * (pitch * q * (u + .0036 * np.exp(-u / .3)) + r.random())) * (1 - np.exp(-u / up)) * 10 ** (-3 * u / long); out[:m, 0] += x * np.sqrt(1 - side); out[:m, 1] += x * np.sqrt(1 + side)
    return norm(put(norm(out, -2), drum(r, pitch * .9, .8, .15, .2, 1, 0), 0, -9), -1)
def foot(r, hard=.5):
    """One boot comes down: heel, sole, and a bit of armor."""
    x = struck([(r.uniform(75, 115), .09, 1), (r.uniform(170, 260), .05, .6), (r.uniform(900, 1500), .022, .35 * hard), (r.uniform(2100, 3300), .014, .25 * hard)], .16, r, .0008).mean(1); return norm(pan(x + 5 * band(noise(.16, r, -1, False), 140, 1100 + 2600 * hard) * decay(.16, .05, .0008) + .8 * np.pad(band(noise(.13, r, 0, False), 1500, 6000) * decay(.13, .04, .004), (n(.16) - n(.13), 0))), -3)
def boots(r, seconds, pace=2.2, people=12, loose=.028, hard=.5, start=0.0, slower=0.0):
    """Many boots in step, as many feet do it: not quite together."""
    out = blank(seconds + .2); many = [foot(r, hard) for _ in range(9)]; t = start
    while t < seconds:
        accent = r.uniform(-2.5, 0)
        for _ in range(people): put(out, pan(many[r.integers(9)], r.uniform(-.85, .85)), max(0, t + abs(r.normal(0, loose))), accent + r.uniform(-14, 0))
        t += 1 / pace * r.uniform(.98, 1.02) * (1 + slower * t)
    return norm(out, -3)

# ---------------------------------------------------------------- the air of the worlds: loops of forty seconds, made in a circle, so that there is no seam to hide

LONG = 40.0
def again(rate, r, low_=0.0, high_=1.0):
    """A slow random line like drift(), whose end is its beginning."""
    m = max(5, int(rate * LONG)); k = r.uniform(low_, high_, m); x = np.arange(n(LONG)) * (m / n(LONG)); i = x.astype(int); u = x - i; a, b, c, d = k[(i - 1) % m], k[i % m], k[(i + 1) % m], k[(i + 2) % m]; return np.clip(b + .5 * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))), low_, high_)
def around(f, x, pad=1.5): p = n(pad); return f(np.concatenate([x[-p:], x, x[:p]]))[p:p + len(x)]     # a filter that runs round the circle
def sky(r, low_, high_, gusts=.15, wide=.8, tilt=-3, least=.3, howl=0.0, grain=0.0):
    """Air that never stands still: its tone climbs where it grows, and each side has gusts of its own."""
    x = noise(LONG, r, tilt); g = np.linspace(0, LONG, 4000, endpoint=False); step = n(LONG) // 4000; both = again(gusts, r); out = []; edges = [(r.uniform(380, 1500), again(gusts * 1.5, r)[::step]) for _ in range(4)]
    for c in (0, 1):
        k = np.clip(2.1 * (.5 * both + .33 * again(gusts * 1.7, r) + .17 * again(gusts * 9, r)) - .55, 0, 1); kk = k[::step]; at = lambda t, y: np.interp(t % LONG, g, y)
        def tone(f, t):
            m = low_ * (high_ / low_) ** at(t - 1.5, kk); y = peak(f, m, wide) + .16 * peak(f, m * 2.9, wide)
            for w, d in edges: y = y + howl * at(t - 1.5, d) ** 4 * peak(f, w * (.86 + .28 * at(t - 1.5, kk)), .045)
            return y
        y = around(lambda v: shape(v, tone, 4096), x[:, c]); out.append(y * (least + (1 - least) * k) * (1 + grain * again(8, r, -1, 1)))
    return norm(width(np.stack(out, 1), .78), -3)
def glow(r, tones, move=.12, least=.35, beat=3):
    """Tones that hold for ever and still live: each side has its own copy, a hair apart, and every one swells and sinks for itself. tones: (pitch, level)."""
    t = time(LONG); out = blank(LONG)
    for f, a in tones:
        for c in (0, 1):
            for v in (1, .45): k = round(f * LONG) + r.integers(-beat, beat + 1); out[:, c] += v * a * (least + (1 - least) * again(move, r) ** 1.5) * np.sin(2 * np.pi * (k / LONG * t + r.random()))
    return norm(out, -3)
def scenes(r, count, make, where, loud=(-14, 0), wide=.8):
    """Things that happen now and then, never at equal distances, set into the circle."""
    out = blank(LONG + 6)
    for k in range(count): x = stereo(make(r)); lay(out, pan(x, r.uniform(-wide, wide)), LONG * (k + r.uniform(.05, .95)) / count, r.uniform(*loud))
    return wrap(where(out), LONG)
def mix(*layers):
    """Layers of a loop, each with its loudness."""
    out = blank(LONG)
    for x, loud in layers: out += x * float(db(loud - lufs(x)))
    return norm(out, -3)

@sound("at_mars", "map", loud=-40, loop=True)
def at_mars(r, k):
    """A dry thin wind over a warm hum, and machines so far away that only their weight arrives."""
    far_ = lambda r: strew(blank(3.2), r, lambda q: drum(q, q.uniform(58, 92), .4, .1, .2, 1, .5), 5, .1, 2.6, (-7, 0), .3, (300, 700))
    return mix((sky(r, 420, 1500, .16, .55, -2.5, .22, .5, .12), 0), (sky(r, 130, 420, .1, .8, -3), -4), (glow(r, [(73.4, 1), (110, .8), (146.8, .5), (220, .22), (293.7, .07)], .1), -5), (scenes(r, 16, far_, lambda x: cave(low(x, 520), .9), (-10, 0)), -9))
@sound("at_luna", "map", loud=-40, loop=True)
def at_luna(r, k):
    """The hum of a city that never sleeps: current in many wires, traffic as a far breath, and glass that sounds when nobody touches it."""
    wires = [(110, .45), (164.8, .4), (220, .8), (293.7, .6), (329.6, .3), (440, .45), (587.3, .24), (880, .1)]; panes = [(1174.7, 1), (1396.9, .6), (1760, .8), (2349.3, .35), (2637, .3), (3520, .12)]
    return mix((glow(r, wires, .14, .3), 0), (sky(r, 260, 900, .22, .7, -3, .3), -2), (sky(r, 1400, 3200, .12, .6, -3, .1), -13), (wrap(marble(glow(r, panes, .3, 0, 9) * again(.25, r)[:, None] ** 2, .9), LONG), -13))
@sound("at_earth", "map", loud=-40, loop=True)
def at_earth(r, k):
    """Soft wind, and a sea far below: waves that come from many sides, so that none of them can be counted."""
    def wave(q): d = q.uniform(5, 9); return rush(q, d, [(0, 160), (d * .45, 620), (d * .6, 1500), (d, 2600)], [(0, 0), (d * .3, .2), (d * .48, 1), (d * .62, .6), (d, 0)], 1.1, -3, .2, 5)
    return mix((scenes(r, 15, wave, lambda x: plain(low(x, 2600, 1), .5), (-7, 0), .7), 0), (sky(r, 180, 620, .13, .8, -3, .35, .12), -1), (sky(r, 90, 200, .1, .7, -4), -6), (glow(r, [(146.8, .7), (220, .5), (349.2, .16)], .08), -13))
@sound("at_venus", "map", loud=-40, loop=True)
def at_venus(r, k):
    """Hot air as heavy as water, that pushes and gives way, and rain behind it, more a boiling than a falling."""
    drops = lambda q: crackle(q, 6.0, 260, 3000, .0016); wet = around(lambda v: band(v, 700, 5200, 1), noise(LONG, r, -2)) * (.6 + .4 * again(.3, r))[:, None]
    return mix((sky(r, 90, 380, .2, .75, -3.5, .2, 0, .25), 0), (sky(r, 330, 800, .14, .6, -3, .25, .25, .1), -5), (wet, -8), (scenes(r, 9, drops, lambda x: street(low(x, 4200, 1), .5), (-4, 0), .6), -11), (glow(r, [(73.4, 1), (116.5, .5), (146.8, .6)], .1), -11))
@sound("at_mercury", "map", loud=-41, loop=True)
def at_mercury(r, k):
    """The sun as it is heard on a wire: dry crackling, a high thin tone that wavers, and heat that presses."""
    spit = around(lambda v: band(v, 800, 4200, 1), np.stack([np.where(r.random(n(LONG)) < .00035 * (.2 + 1.8 * again(.5, r) ** 2), r.pareto(1.8, n(LONG)) * r.choice([-1, 1], n(LONG)), 0) for _ in (0, 1)], 1).clip(-6, 6).astype(np.float32))
    return mix((sky(r, 150, 520, .2, .7, -3, .35, 0, .3), 0), (glow(r, [(110, 1), (146.8, .8), (220, .6), (293.7, .3)], .12), -3), (wrap(plain(glow(r, [(1760, 1), (1764.5, .7), (2637, .35), (3524, .2)], .2, .1, 12), .6), LONG), -14), (wrap(street(spit, .5), LONG), -12), (sky(r, 2200, 5200, .3, .5, -2, .05, 0, .4), -14))
@sound("at_belt", "map", loud=-40, loop=True)
def at_belt(r, k):
    """Nothing but a hull: a machine behind walls, steel that settles, and scraps of radio too weak to be read."""
    def creak(q): d = q.uniform(.5, 1.9); return tear(q, d, [(0, q.uniform(14, 34)), (d, q.uniform(6, 18))], q.uniform(150, 330), .1, [(0, 0), (d * .3, 1), (d, 0)], 14, .3)
    def call(q): d = q.uniform(.5, 1.5); return radio(stereo(talk(q, d, bool(q.integers(2)), .3, 5.5)), 500, 2300, 2.4, .5, q)
    motor = around(lambda v: hull(low(v, 420), .8, 500, .2)[:len(v)], noise(LONG, r, -4) * (.55 + .45 * np.sin(2 * np.pi * 3.4 * time(LONG)) * again(.2, r))[:, None].astype(np.float32), 3.0); hum_ = glow(r, [(49, 1), (98, .9), (147, .5), (196, .45), (245, .2), (392, .1)], .2, .5)
    return mix((hum_, 0), (motor, -2), (sky(r, 240, 700, .1, .6, -3, .4), -6), (scenes(r, 22, creak, lambda x: hull(x, .7, 1500, .4), (-11, 0)), -10), (scenes(r, 13, call, lambda x: hull(x, .2, 2600, .3), (-12, 0), .6), -14))
@sound("at_jupiter", "map", loud=-39, loop=True)
def at_jupiter(r, k):
    """A storm deeper than any sea, and the radio noise of the planet, that comes up like surf and whistles as it goes."""
    def whistler(q): d = q.uniform(1.6, 3.6); f = q.uniform(700, 1700); return rush(q, d, [(0, f), (d * .3, f * .72), (d, f * .3)], [(0, 0), (d * .25, 1), (d, 0)], .09, -1, .7, 9)
    return mix((sky(r, 55, 210, .12, .8, -4, .15, 0, .25), 0), (sky(r, 170, 460, .16, .7, -3, .2, 0, .15), -2), (sky(r, 700, 2100, .1, .45, -2, .02, .4, .35), -9), (scenes(r, 13, whistler, lambda x: cave(x, .9), (-12, 0)), -14), (glow(r, [(73.4, 1), (77.8, .5), (146.8, .5), (220, .2)], .1), -7))
@sound("at_saturn", "map", loud=-41, loop=True)
def at_saturn(r, k):
    """The rings: ice so fine that it only shimmers, and tones of glass that come out of nothing, stand alone for a while, and go."""
    bowed = [(293.7, 1), (440, .8), (587.3, .7), (698.5, .45), (880, .4), (1174.7, .25), (1396.9, .16), (1760, .1), (2349.3, .05)]; tones_ = glow(r, bowed, .22, 0, 5) + .6 * glow(r, [(f * 2.76, a * .25) for f, a in bowed[:5]], .3, 0, 9)
    return mix((wrap(cave(tones_, 1.0), LONG), 0), (sky(r, 3000, 6500, .2, .5, -2, .05, 0, .5), -13), (sky(r, 170, 480, .1, .7, -3, .3), -5), (glow(r, [(73.4, 1), (146.8, .8), (220, .3)], .08), -5))
@sound("at_space", "map", loud=-41, loop=True)
def at_space(r, k):
    """Wide and empty: one deep tone that never ends, and from time to time something very large breathes far away."""
    def breath_(q): d = q.uniform(2.6, 3.6); f = q.choice([73.4, 110, 146.8]); return norm(pan(partials(f, [1, .6, .3, .12, .05], d, q, .3)) * curve([(0, 0), (d * .35, 1), (d, 0)], d, "smooth")[:, None], -3) + .3 * rush(q, d, [(0, f * 2), (d * .4, f * 5), (d, f * 2)], [(0, 0), (d * .4, 1), (d, 0)], .5)
    return mix((glow(r, [(36.7, .7), (73.4, 1), (110, .55), (146.8, .5), (220, .3), (293.7, .1)], .07, .4, 2), 0), (scenes(r, 8, breath_, lambda x: cave(x, 1.1), (-5, 0), .7), -5), (sky(r, 220, 800, .07, .7, -3, .15), -7), (sky(r, 1500, 4000, .1, .5, -3, 0), -20))

# ---------------------------------------------------------------- flights and the globe

@sound("fly_to", "map", loud=-26)
def fly_to(r, k):
    """Another world: two bodies of air as large as clouds pass on either side, dust ticks past the ears at .8, and at the end a mass takes hold, D and A, so low that it is more rest than tone."""
    x = blank(2.6); lay(x, open_(rush(r, 2.0, [(0, 180), (.8, 900), (1.25, 420), (2, 200)], [(0, 0), (.3, .18), (.8, 1), (1.2, .3), (2, 0)], .9), (0, .3), (.8, 1.1), (2, .8)), 0, -3)
    for near, side, f, b, v in ((.74, 1, 73.4, 260, 0), (.90, -1, 55, 170, -2)): lay(x, lev(flyby(r, 2.0, near, side, 3.6, f, .34, b, .16, .16), (0, .08), (.4, .3), (.8, 1), (1.2, .55), (2, .2)), 0, v)
    lay(x, rush(r, 2.0, [(0, 1500), (.8, 3900), (2, 1500)], [(0, 0), (.45, .1), (.82, 1), (1.2, .12), (2, 0)], .6, -3, .5, 40), 0, -19)
    for i in range(26): u = r.normal(0, .20); lay(x, pan(low(glass(r, 1300 * 2 ** r.uniform(0, 1.3), .10, .05), 4200 - 3000 * min(1, abs(u) * 2)), np.clip(u * 3, -1, 1)), max(.1, .80 + u), -27 - 16 * abs(u))
    hold = sum(pan(partials(f * (1 + d), [1, .5, .25, .1], 2.0, r, .2), s) for f in (73.4, 110) for d, s in ((-.002, -.6), (.002, .6))); lay(x, lev(hold, (0, 0), (.9, .35), (1.15, 1), (2, 0)), 0, -8); return fin(plain(low(x, 7000, 1), .4), 1.75, .45)
@sound("fly_out", "map", loud=-27)
def fly_out(r, k):
    """Out to where nothing is: the same bodies of air, but they fall behind, one after the other, the depth lets go, and what stays is thin, wide and cold, E over A."""
    x = blank(2.6); lay(x, open_(rush(r, 1.8, [(0, 700), (.7, 1500), (1.8, 2600)], [(0, .1), (.12, .4), (.62, 1), (1.05, .28), (1.8, 0)], .7), (0, 1), (.8, 1.2), (1.8, .5)), 0, -4)
    for near, side, f, b, v in ((.38, -1, 110, 330, 0), (.66, 1, 146.8, 520, -4)): lay(x, high(lev(flyby(r, 1.8, near, side, 3.6, f, .3, b, .16, .20), (0, .25), (.35, 1), (.7, .8), (1.15, .2), (1.8, 0)), 60 + 60 * (near > .5), 1), 0, v)
    hold = glass(r, 440, 1.6, 1) * .7 + glass(r, 880, 1.6, 1) + glass(r, 659.3, 1.6, 1) * .6; lay(x, lev(hold, (0, 0), (.7, .3), (1, 1), (1.6, 0)), .1, -13); lay(x, lev(strings(r, hz(69), 1.7, 6, .7, .8, .2), (0, 0), (.8, .8), (1.1, 1), (1.7, 0)), .05, -17); return fin(cave(low(x, 8000, 1), .55), 1.75, .5)
@sound("fly_down", "map", loud=-22)
def fly_down(r, k):
    """The dive to a city: thin air first, then it grows teeth, beats against the hull, and the cloud swallows everything at 1.3."""
    x = rush(r, 1.9, [(0, 1500), (.5, 900), (1.3, 420), (1.9, 170)], [(0, .06), (.2, .12), (.8, .45), (1.3, 1), (1.5, .5), (1.9, 0)], 1.1, -3, .3, 18); put(x, rush(r, 1.9, [(0, 700), (1.3, 2600), (1.9, 700)], [(0, .05), (.7, .3), (1.3, 1), (1.55, .3), (1.9, 0)], .9, -3, .3, 24), 0, -7)
    buffet = band(noise(1.9, r, -4), 38, 210) * (.25 + np.abs(drift(1.9, 13, r)))[:, None]; lay(x, lev(norm(buffet), (0, 0), (.6, .3), (1.3, 1), (1.9, 0)), 0, loudest(x, .1) - 1); lay(x, rush(r, 1.9, [(0, 880), (1.3, 330), (1.9, 290)], [(0, 0), (.5, .5), (1.2, 1), (1.5, 0), (1.9, 0)], .07, -2), 0, loudest(x, .1) - 13); return fin(plain(glue(x), .35), 1.75, .4)
@sound("fly_up", "map", loud=-24)
def fly_up(r, k):
    """The climb: thick air that beats against the hull, thinner with every moment, and then nothing carries sound any more."""
    x = rush(r, 2.0, [(0, 260), (.45, 620), (1.2, 1500), (2, 3200)], [(0, .35), (.25, 1), (.8, .5), (1.4, .1), (2, 0)], 1.0, -3, .35, 18); buffet = band(noise(2.0, r, -4), 38, 230) * (.25 + np.abs(drift(2.0, 13, r)))[:, None]; lay(x, lev(norm(buffet), (0, .5), (.25, 1), (.9, .25), (1.5, 0), (2, 0)), 0, loudest(x, .1) - 1)
    hold = sum(pan(partials(f * (1 + d), [1, .4, .2], 2.0, r, .2), s) for f in (146.8, 220, 293.7) for d, s in ((-.002, -.7), (.002, .7))); lay(x, lev(hold, (0, 0), (.9, .2), (1.35, 1), (2, 0)), 0, loudest(x, .1) - 17); return fin(cave(x, .3), 2.0, .5)
@sound("map_turn", "map", loud=-34, takes=2)
def map_turn(r, k):
    """The globe turns under the hand: wide soft air from one side to the other."""
    s = 1 if k else -1; x = rush(r, .8, [(0, 260), (.2, 620 + 90 * k), (.7, 220)], [(0, .12), (.2, 1), (.42, .35), (.8, 0)], .8, -3.5, .2, 9); return fin(plain(pan(x, s * curve([(0, -.7), (.5, .7), (.8, .8)], .8, "smooth")) + .5 * x + low(rush(r, .8, [(0, 90), (.25, 160), (.8, 90)], [(0, .1), (.22, 1), (.8, 0)], .7, -4), 400) * .5, .3), .7, .25)
@sound("map_zoom", "map", loud=-40, takes=2)
def map_zoom(r, k):
    """One step of air: the first take comes closer, the second goes farther away."""
    a, b = (330, 760) if k == 0 else (700, 300); return fin(plain(rush(r, .32, [(0, a), (.12, (a + b) / 2), (.32, b)], [(0, .2), (.07, 1), (.32, 0)], .7, -4, .1, 8), .2), .3, .15)
@sound("map_moons", "map", loud=-38)
def map_moons(r, k):
    """Three small notes of glass, D A F, each a little farther away."""
    x = blank(1.6)
    for at, m, v, s in ((0, 74, 0, -.4), (.19, 81, -3, .45), (.43, 77, -5, 0)): put(x, pan(glass(r, hz(m), 1.1, .85).mean(1), s), at, v); put(x, pan(partials(hz(m - 12), [1, .3], .8) * decay(.8, .7, .012), s), at, v - 13)
    return fin(cave(low(x, 5200, 1), .3), 1.6, .5)

# ---------------------------------------------------------------- a province changes hands: the color runs outward for .75 s and is sealed

def stamp(r, dark=0.0, size=1.0):
    """A seal is pressed into metal: weight, the plate that takes it, the edge of the die."""
    x = blank(1.6); lay(x, blast(r, 1.2, .55 * size, .15, 0, 46, .3, 2600), 0, 0); lay(x, drum(r, 58 - 10 * dark, 1.1, .35, .5, 1, .4), 0, -1); lay(x, metal(r, 128 * (1 - .2 * dark), 1.0, 26, .35 - .2 * dark, .35, .5), .002, -5); lay(x, metal(r, 560 * (1 - .3 * dark), .5, 18, .55, .3, .4), .004, -11 - 5 * dark); lay(x, band(noise(.05, r, -1), 500, 4200) * decay(.05, .035, .0005)[:, None], 0, -9); return x
def swell(r, tone, seconds=.75): x = open_(rush(r, seconds, tone, [(0, .05), (seconds * .6, .35), (seconds * .97, 1), (seconds, 0)], .9), (0, .1), (seconds, 1.4)); lay(x, open_(metal(r, 210, seconds, 34, .8, .1, .9)[::-1], (0, 0), (seconds, 1.3)), 0, loudest(x, .1) - 9); return x
@sound("own_win", "map", loud=-20)
def own_win(r, k):
    """The color runs out over the land and is sealed: a swell from the middle to both edges, horns below it, the stamp at .75, and D and A stand in the metal."""
    x = blank(3.0); lay(x, swell(r, [(0, 160), (.75, 1500)]), 0, -6)
    for m in (50, 57): lay(x, brass(r, hz(m), .78, 4, .25, .03, .55, True), 0, -11)
    lay(x, stamp(r), .75, 0)
    for m, v in ((38, -8), (50, -6), (57, -6), (62, -8), (69, -11)): lay(x, brass(r, hz(m), 1.25, 4, .03, 1.0, .6), .75, v)
    lay(x, bell_tone(r, hz(74), 1.8, .5), .755, -13); lay(x, bell_tone(r, hz(81), 1.6, .4), .77, -17); return fin(marble(glue(x), .34), 2.3, .7)
@sound("own_lose", "map", loud=-20)
def own_lose(r, k):
    """The same seal, pressed by somebody else: the swell falls instead of climbing, low strings slide from A down to Eb, and under the stamp the ground is hollow."""
    x = blank(3.2); lay(x, open_(rush(r, .75, [(0, 1300), (.75, 150)], [(0, .15), (.45, .6), (.72, 1), (.75, 0)], .9), (0, 1.3), (.75, .3)), 0, -5); lay(x, strings(r, curve([(0, hz(57)), (.7, hz(51)), (2.6, hz(50))], 2.6, "smooth"), 2.6, 9, .08, 1.5, .3), 0, -9); lay(x, strings(r, curve([(0, hz(45)), (.7, hz(39)), (2.6, hz(38))], 2.6, "smooth"), 2.6, 7, .08, 1.5, .25), 0, -8)
    lay(x, stamp(r, 1, 1.4), .75, 0); lay(x, blast(r, 1.8, 1.5, 0, .1, 38, 1, 900), .75, -4)
    for m, v in ((38, -8), (45, -10), (53, -13)): lay(x, brass(r, hz(m), 1.5, 4, .04, 1.2, .25), .75, v)
    lay(x, choir(r, hz(53), 1.7, 6, "u", .3, 1.2), .8, -15); return fin(marble(low(glue(x), 5200, 1), .4), 2.5, .8)
@sound("own_other", "map", loud=-25)
def own_other(r, k):
    """From one House to another: the same gesture seen from far away, without a judgement."""
    x = blank(2.0); lay(x, swell(r, [(0, 190), (.75, 900)]), 0, -6); lay(x, stamp(r, .4, .6), .75, 0)
    for m, v in ((45, -10), (50, -12)): lay(x, brass(r, hz(m), .7, 3, .03, .55, .25), .75, v)
    return fin(marble(low(glue(x), 4200, 1), .3), 1.75, .6)
def cry(r, d, base, vowels="OA", lady=False, rough_=.5, line=((0, .86), (.25, 1.1), (1, .8)), hold=.7):
    """One throat, one syllable, no word: the pitch is thrown and falls back, and the effort makes it hoarse."""
    f = base * curve([(u * d, v) for u, v in line], d, "smooth") * (1 + .022 * drift(d, 32, r)); growl = .5 + .5 * np.sin(phase(r.uniform(52, 88) * (1 + .15 * drift(d, 20, r)))); x = voice(r, f, [(0, vowels[0]), (d, vowels[1])], d, lady, .92, r.uniform(.25, .7)) * (1 - rough_ * r.uniform(.4, 1) * growl); return drive(x * curve([(0, 0), (.03, 1), (d * hold, .75), (d, 0)], d), 1.7)
def shout(r, seconds, base=120, vowels="OA", people=40, loose=.05, effort=.85, ladies=0.0, hold=.6):
    """Many throats at once, one syllable."""
    seconds = float(seconds); out = blank(seconds + .4); pool = []
    for _ in range(18): lady = r.random() < ladies; pool.append(cry(r, seconds * r.uniform(.75, 1), base * r.uniform(.82, 1.2) * (1.9 if lady else 1), vowels, lady, .3 + .4 * effort, hold=hold))
    for k in range(people): near = r.random(); put(out, low(pan(speed(pool[k % 18], r.uniform(.88, 1.14)), r.uniform(-.9, .9)), 900 + 4200 * near, 1), abs(r.normal(0, loose)), -13 * (1 - near))
    return norm(out, -3)
def rockdrum(r, pitch=62, size=1.0): x = blank(1.3); lay(x, drum(r, pitch, 1.1, .55, .5, 1, .8), 0, 0); lay(x, struck([(q * r.uniform(.95, 1.05), .09, a) for q, a in ((310, 1), (470, .8), (760, .6), (1240, .4), (2150, .2))], .2, r, .0004), 0, -7); lay(x, rubble(r, .5 * size, 60, 1500), .01, -13); return x
@sound("own_rising", "map", loud=-21)
def own_rising(r, k):
    """The Rising takes it: fists and hammers on rock, faster toward the end, and a shout of many when it is done. No metal, no horns."""
    x = blank(3.0); lay(x, rush(r, .78, [(0, 130), (.75, 700)], [(0, .1), (.72, 1), (.78, 0)], .9), 0, -10)
    for i, at in enumerate((0, .26, .47, .62)): lay(x, rockdrum(r, 66 - 2 * i, .6), at + r.uniform(-.008, .008) * (i > 0), -9 + 2 * i)
    lay(x, rockdrum(r, 50, 1.6), .75, 0); lay(x, blast(r, 1.6, .8, .2, .5, 46, .6, 3000), .75, -3); lay(x, shout(r, .75, 125, "OA", 46, .04, .9, .25), .76, -3); lay(x, rockdrum(r, 58, .8), 1.32, -8); return fin(mine(glue(x), .5), 2.3, .7)
@sound("own_throne", "map", loud=-17)
def own_throne(r, k):
    """The seat of the Sovereign has a new master: the greatest seal of all. A gong as wide as the hall at .75, a choir in open fifths over it, and horns that lift it from D by way of B flat and C back to D."""
    x = blank(5.4); lay(x, swell(r, [(0, 110), (.75, 1800)]), 0, -6); lay(x, drum(r, 60, .7, .3), 0, -9); lay(x, drum(r, 60, .7, .3), .375, -7); lay(x, stamp(r, .3, 2.0), .75, 0); lay(x, blast(r, 3.2, 2.2, .2, .15, 40, .8, 3000), .75, -3); lay(x, gong(r, 73.4, 4.4, .7), .75, -3)
    for at, d, notes in ((.75, .95, (38, 50, 57, 62)), (1.62, .55, (34, 46, 53, 58, 65)), (2.12, .55, (36, 48, 55, 60, 67)), (2.62, 2.0, (38, 50, 57, 62, 69))):
        for m in notes: lay(x, brass(r, hz(m), d, 4, .05, .12 if d < 1 else 1.5, .55), at + r.uniform(0, .012), -11)
    for m, v in ((50, -11), (57, -10), (62, -9), (69, -11), (74, -13)): lay(x, choir(r, hz(m), 3.8, 7, "A", .5, 1.8, m > 60, .45), .8, v)
    return fin(marble(glue(x), .42), 4.1, 1.3)

# ---------------------------------------------------------------- battles

def shell(r): return blast(r, .9, r.uniform(.22, .5), .5, .2, r.uniform(52, 78), .5, 4500)
def thud(r):
    """A gun of a ship as its hull feels it: no bang, but a blow in the floor, and the plates that answer."""
    f = r.uniform(58, 105); return norm(put(drum(r, f, .42, .7, 1.2, 1, .2), band(noise(.12, r, -1), 260, 1500) * decay(.12, .07, .0006)[:, None], 0, 6), -2)
def beam(r):
    """A heavy gun from ship to ship: a roar that is thrown out in a third of a second, and the hit."""
    y = rush(r, .5, [(0, 1800), (.06, 1100), (.5, 260)], [(0, .3), (.03, 1), (.22, .6), (.5, 0)], .9, -2, .5, 60) * (.7 + .3 * np.sign(np.sin(phase(np.full(n(.5), 92.)))))[:, None]; x = blank(1.4); lay(x, y, 0, -4); lay(x, blast(r, 1.3, .8, .4, .1, 40, .5, 3200), .03, 0); return x
def hammer(r):
    """A burst out of a gun against the sky: five or seven blows, almost evenly."""
    x = blank(.9); one = blast(r, .25, .16, .5, 0, 82, 0, 3000); gap = r.uniform(.075, .1)
    for i in range(r.integers(5, 8)): put(x, one * r.uniform(.7, 1), i * gap + r.uniform(0, .006))
    return x
@sound("act_field", "map", loud=-20, takes=4)
def act_field(r, k):
    """A battle on land from high above: columns come up, the rifles begin, shells walk through them, and two flights of fighters cross the field, first from the left, then from the right."""
    x = blank(2.6); lay(x, lev(engine(r, 2.0, (62, 55, 70, 58)[k], .5, .1, curve([(0, .75), (.7, 1), (2, .85)], 2.0)), (0, .4), (.45, 1), (.8, .4), (1.9, 0)), 0, (-11, -13, -7, -12)[k]); lay(x, lev(boots(r, .9, (2.6, 2.9, 2.4, 2.7)[k], 26, .02, .6), (0, 1), (.6, 1), (.95, 0)), 0, (-6, -3, -8, -5)[k])
    strew(x, r, bolt, (40, 26, 30, 46)[k], .30, 1.32, (-24, -6), .95, (1000, 9000), 8, .3); strew(x, r, shell, (9, 13, 10, 7)[k], .40, 1.36, (-18, (-1, 0, 0, -2)[k]), .9, (700, 6500), 7); lay(x, shell(r), (.47, .40, .55, .43)[k], 1); lay(x, bolt(r), .30, -5)
    lay(x, flyby(r, .95, .40, 1, 15, (340, 300, 410, 370)[k], .6, (480, 560, 430, 520)[k]), .22, (-3, -5, -1, -2)[k]); lay(x, flyby(r, .95, .40, -1, 16, (390, 330, 350, 430)[k], .6, (520, 450, 560, 470)[k]), .64, (-1, -3, -3, -1)[k]); return fin(plain(low(glue(x), 8000, 1), .32), 1.95, .5)
def armor(r): x = metal(r, r.uniform(150, 520), .3, 24, r.uniform(.3, .6), .5, .3); return put(x, band(noise(.04, r, -1), 500, 5000) * decay(.04, .025, .0004)[:, None], 0, 6)
@sound("act_clash", "map", loud=-19, takes=3)
def act_clash(r, k):
    """The lines meet: a wall of shields that runs into another one, iron on iron so close together that it is one blow, three blades out of it that one can tell apart, a cry, one explosion, and men who go on striking."""
    x = blank(2.4); at = (.12, .06, .21)[k]; lay(x, armor(r), 0, 2); strew(x, r, armor, 15, 0, (.11, .16, .09)[k], (-11, -2), .8, (2200, 8000), 9, .4); lay(x, drum(r, 96, .4, .6, .9, 1, .7), 0, -2); lay(x, shout(r, .55, (150, 130, 165)[k], "aA", 40, .05, .95), .03, -5)
    for t, f, s, v in (((.05, 1240, -.6, -5), (.30, 930, .5, -3), (.62, 1480, -.1, -8)), ((.10, 880, .5, -4), (.38, 1330, -.6, -4), (.55, 1090, .3, -8)), ((.04, 1010, .1, -6), (.36, 1410, -.5, -3), (.74, 840, .7, -7)))[k]: lay(x, pan(clash(r, f, .8, .6, .5), s), t, v)
    x = duck(x, at, by=7, back=.16); lay(x, blast(r, 1.3, (1.0, .75, 1.2)[k], .8, .5, (52, 60, 47)[k], .45), at, 1)
    strew(x, r, armor, 10, .28, .95, (-15, -6), .9, (1800, 7000)); strew(x, r, bolt, 6, .3, 1.0, (-20, -10)); lay(x, tear(r, .5, [(0, 70), (.5, 30)], 480, .5, None, 14, .25), .34, -13); return fin(plain(low(glue(high(x, 42)), 8500, 1), .36), 1.5, .5)
@sound("act_shield", "map", loud=-21, takes=3)
def act_shield(r, k):
    """The defenders hold: the blow is caught, a dome of energy stands in the air for a moment, and the fight dies away in front of it."""
    x = blank(2.6); lay(x, dome(r, 1.9, (82, 92, 73)[k], (.5, .8, .4)[k], 1, 1), 0, 0); lay(x, blast(r, 1.0, .4, .5, .2, 60, .4), 0, -8); strew(x, r, bolt, (8, 5, 11)[k], .06, .8, (-22, -10)); return fin(plain(low(glue(x), 8000, 1), .4), 1.7, .7)
@sound("act_void", "map", loud=-20, takes=3)
def act_void(r, k):
    """A battle in space, felt through a hull: heavy engines come up to .7, guns thump in the floor from .42 to 2.42, four of them much heavier, and fighters are thin threads outside."""
    x = blank(3.6); lay(x, lev(engine(r, 3.3, (30, 27, 34)[k], .7, .2, curve([(0, .8), (.7, 1.06), (3.3, .92)], 3.3)), (0, .22), (.6, 1), (1, .5), (2.5, .42), (3.2, 0)), 0, -5); lay(x, rush(r, 3.3, [(0, 90), (.65, 330), (3.3, 110)], [(0, .1), (.62, 1), (1.1, .3), (3.3, 0)], .9, -4, .4), 0, -7); strew(x, r, thud, (58, 44, 66)[k], .42, 2.42, (-20, -7), .8, (500, 3000), 9)
    for i, at in enumerate(((.62, 1.12, 1.58, 2.12), (.50, .98, 1.74, 2.20), (.74, 1.20, 1.50, 2.30))[k]): lay(x, pan(beam(r), (-.5, .55, .2, -.3)[i]), at, (-2, 0, -1, 0)[i])
    x = hull(x, .7, 1900); wings = blank(3.6)
    for at, s in (((.4, 1), (1.3, -1), (2.0, 1)), ((.55, -1), (1.5, 1)), ((.35, 1), (.95, 1), (1.8, -1)))[k]: lay(wings, flyby(r, 1.0, .45, s, 9, r.uniform(620, 900), 1.6, 900, .2, .3), at, 0)
    lay(x, hull(band(wings, 420, 2600, 1), .2, 2600), 0, loudest(x, .1) - 12); return fin(glue(x), 3.1, .6)
@sound("act_ship", "map", loud=-20, takes=4)
def act_ship(r, k):
    """A ship breaks up: one dull blow inside it, a second when the fire finds the air, and steel that is pulled apart."""
    x = blank(2.4); lay(x, blast(r, 1.6, (1.0, .8, 1.25, .9)[k], .35, .1, (44, 52, 39, 48)[k], .6, 3500), 0, 0); lay(x, blast(r, 1.4, .7, .3, .1, 50, .5, 2600), (.21, .13, .3, .17)[k], -3); d = (1.1, .8, 1.25, .95)[k]; lay(x, tear(r, d, [(0, (260, 140, 90, 330)[k]), (d * .4, (90, 260, 60, 120)[k]), (d, (24, 40, 18, 55)[k])], (150, 210, 118, 180)[k], .6, [(0, .2), (.12, 1), (d * .6, .7), (d, 0)]), .05, -5)
    strew(x, r, armor, 7, .2, .9, (-20, -11), .7, (700, 2600), 6, .3); return fin(hull(glue(x), .55, 2800), 1.7, .7)
@sound("act_dreadnought", "map", loud=-17)
def act_dreadnought(r, k):
    """The last and largest one: a blow so deep that the floor drops, blasts that run along it, the long groan of a keel that breaks, and plates that drift against the hull."""
    x = blank(4.4); lay(x, blast(r, 3.4, 2.3, .4, .1, 36, 1, 3500), 0, 0); lay(x, blast(r, 1.6, 1.0, .6, 0, 50, .5, 4200), 0, -4)
    for at, v in ((.27, -4), (.46, -3), (.82, -5), (1.3, -8)): lay(x, pan(blast(r, 1.6, r.uniform(.7, 1.1), .35, .1, r.uniform(42, 56), .5, 2600), r.uniform(-.6, .6)), at, v)
    lay(x, tear(r, 2.5, [(0, 70), (.5, 34), (1.2, 21), (2.5, 9)], 96, .7, [(0, 0), (.35, 1), (1.4, .75), (2.5, 0)], 30, .7), .2, -4); lay(x, tear(r, 1.0, [(0, 330), (.4, 170), (1, 60)], 190, .7, [(0, 0), (.2, 1), (1, 0)]), .5, -9); strew(x, r, armor, 13, .7, 2.3, (-20, -10), .8, (600, 2400), 7, .3); return fin(hull(glue(x), .6, 2400), 3.4, 1.1)

# ---------------------------------------------------------------- the Iron Rain

def rainfall(r, moon):
    """An Iron Rain until its great blow at 2.65: a fleet comes over the horizon, two bays open, the tubes begin to throw, the sky burns, the guns of the defenders answer, and the first ones strike the ground."""
    x = blank(5.4); lay(x, lev(engine(r, 4.8, 41, .7, .1, curve([(0, .85), (1.25, 1.03), (2.6, 1), (4.8, .9)], 4.8)) + engine(r, 4.8, 49, .5, 0), (0, .4), (.7, .7), (1.25, 1), (2.6, 1), (2.85, .4), (4.7, 0)), 0, -8)
    for at, v in ((.35, -3), (.60, -2)): lay(x, metal(r, 84 if at < .5 else 97, 1.0, 34, .3, .45, .6), at, v - 3); lay(x, drum(r, 47, .7, .5, .6), at, v - 2); lay(x, tear(r, .5, [(0, 40), (.5, 110)], 130, .4, [(0, 0), (.1, 1), (.5, 0)], 20, .3), at + .03, v - 9)
    for i in range(34): u = (i + r.random() * .5) / 34; lay(x, low(pan(thud(r), .7 * (-1) ** i * r.uniform(.3, 1)), 2600, 1), .7 + 1.8 * u ** .72, -9 + 6 * u + r.uniform(-2, 1))
    strew(x, r, hammer, 15, .75, 2.4, (-20, -11), .95, (700, 3500), 5, .15); strew(x, r, shell, 15, 1.2, 2.6, (-20, -8), .9, (400, 2600)); strew(x, r, shell, 18, 2.62, 3.3, (-20, -10), .9, (400, 2200))
    if not moon:
        y = rush(r, 5.4, [(0, 150), (.8, 170), (1.7, 330), (2.63, 780), (2.75, 420), (3.6, 200), (5.4, 110)], [(0, 0), (.6, .03), (1.3, .17), (2.0, .45), (2.63, 1), (2.74, .42), (3.3, .22), (5.0, 0)], 1.3, -3, .45, 22); lay(x, y, 0, 2); lay(x, lev(fire(r, 5.0, .9), (0, 0), (1, .1), (2.63, 1), (2.8, .35), (4.8, 0)), 0, -9)
        def streak(q): d = q.uniform(.55, .95); f = q.uniform(700, 1500); return rush(q, d, [(0, f * 1.4), (d, f * .55)], [(0, 0), (d * .7, 1), (d, 0)], .13, -1.5, .6, 40)
        strew(x, r, streak, 17, .85, 2.2, (-23, -13), .95, (1200, 5000), 8)
    return x
@sound("act_rain", "map", loud=-17)
def act_rain(r, k):
    """An Iron Rain. It grows until 2.63 and lets go there, so that the great blow has its place."""
    return fin(plain(lev(low(glue(rainfall(r, False)), 8000, 1), (0, .5), (1.2, .55), (2.0, .72), (2.66, 1.3), (2.76, .6), (5.4, .4)), .4), 4.7, 1.6)
@sound("act_rain_moon", "map", loud=-18)
def act_rain_moon(r, k):
    """The same on a moon without air: no roar and no sky, only what the hull hands on, and voices in the helmets that count or pray."""
    x = hull(lev(glue(rainfall(r, True)), (0, .5), (1.2, .6), (2.0, .8), (2.63, 1.15), (2.74, .55), (5.4, .4)), .7, 1100, .35); y = blank(5.4); lay(y, lev(rush(r, 5.4, [(0, 1500), (2.6, 1900), (5.4, 1300)], [(0, .35), (2.6, 1), (2.75, .5), (5.4, .1)], .6, -1, .6, 9), (0, 1), (5.4, 1)), 0, -17)
    for at, d, s, w in ((.15, .75, -.5, False), (1.0, .6, .5, True), (1.5, 1.0, -.2, False), (3.0, .9, .4, False)): lay(y, pan(radio(stereo(talk(r, d, w, .55, 5.8)), 450, 2700, 2.6, .5, r), s), at, -11)
    lay(x, rush(r, 5.0, [(0, 60), (2.63, 170), (2.8, 80), (5, 60)], [(0, .1), (1.2, .4), (2.63, 1), (2.8, .3), (5, 0)], .7, -4, .5, 26), 0, loudest(x, .1) - 4); lay(x, street(y, .15), 0, loudest(x, .1) - 9); return fin(drive(norm(x, -2), 1.1), 4.7, 1.6)
@sound("act_rain_near", "map", loud=-24, takes=4)
def act_rain_near(r, k):
    """One of them falls past, close enough to feel: fire that flaps and tears, nearest at .3, and its pitch falls away below. The first and third keep a little to the left, the others to the right; the last one is a pod, deeper and heavier."""
    x = blank(1.3); body, pitch = ((430, 190), (520, 235), (380, 165), (240, 105))[k]; side = (-.35, .35, -.25, .25)[k]; y = flyby(r, 1.1, .30, 1, 7.5, pitch, .22, body, 1.1, .5).mean(1); y = y * (.35 + .65 * np.abs(drift(1.1, (46, 55, 40, 30)[k], r))); lay(x, pan(drive(norm(y, -1), 2), side), 0, 0); lay(x, pan(lev(crackle(r, 1.0, 110, 2300, .003), (0, 0), (.28, 1), (.6, .15), (1, 0)).mean(1), side), 0, -8)
    lay(x, pan(rush(r, .9, [(0, 120), (.3, 170), (.9, 60)], [(0, 0), (.3, 1), (.9, 0)], .7, -4, .5, 30), side), 0, -4 + 2 * (k == 3)); return fin(plain(low(x, 7500, 1), .35), .95, .35)
@sound("act_rain_won", "map", loud=-13)
def act_rain_won(r, k):
    """The strike. One blow for a whole province: a crack that ends all other sounds, a fall below hearing, and a thunder that needs four seconds to cross the land."""
    x = blank(6.0); lay(x, blast(r, 5.4, 3.2, .9, .4, 36, 1, 7500), 0, 0); lay(x, blast(r, 2.4, 1.3, 1, .3, 52, .4, 8000), 0, -2); lay(x, blast(r, 3.4, 2.0, .3, .3, 44, .8, 3200), .085, -6); t = time(3.0); lay(x, pan(np.tanh(1.8 * np.sin(phase(26 + 62 * np.exp(-t / .5)))) * decay(3.0, 2.6, .01)), .02, -7)
    lay(x, rush(r, 6.0, [(0, 420), (.5, 240), (2, 130), (6, 75)], [(0, 0), (.5, .8), (1, .75), (2.6, .35), (5.5, 0)], 1.0, -4, .7, 5), 0, -8); lay(x, low(blast(r, 3.0, 2.2, 0, .2, 40, 1, 1400), 1200), .62, -9); lay(x, low(blast(r, 3.0, 2.2, 0, 0, 38, 1, 900), 800), 1.18, -13); lay(x, low(rubble(r, 2.6, 40, 800), 2600, 1), .35, -14); return fade(fin(plain(glue(x, -14, 2.6, 1.7), .4), 4.7, 2.0), .005)
@sound("act_rain_lost", "map", loud=-15)
def act_rain_lost(r, k):
    """The shield holds. The roar runs against it and breaks off, and what remains is the dome, that booms and rings over the city and slowly comes to rest."""
    x = blank(4.6); lay(x, dome(r, 4.2, 65, .9, 1.0, 1), 0, 0); lay(x, blast(r, 2.4, 1.7, .5, 0, 42, .7, 5200), 0, -2); lay(x, rush(r, .5, [(0, 900), (.3, 1600), (.5, 700)], [(0, .9), (.1, 1), (.3, 0), (.5, 0)], 1.2, -3, .4, 24), 0, -4); lay(x, dome(r, 3.0, 97.5, .3, 1.2, 0), .11, -8)
    for at in (.18, .34, .57, .95): lay(x, pan(spark(r, .3, 2400), r.uniform(-.8, .8)), at, -14 - 5 * at)
    return fin(plain(low(glue(x, -15, 2.4, 1.4), 8000, 1), .42), 3.7, 1.5)

# ---------------------------------------------------------------- uprisings

THRONG = {"angry": ((.18, .55), (150, 265), ("ae", "ea", "A@", "oa", "@a"), .75, ((0, .85), (.22, 1.18), (1, .78))), "cheer": ((.45, 1.5), (195, 330), ("ea", "aa", "ee", "uO", "aA"), .35, ((0, .74), (.18, 1.15), (.6, 1.08), (1, .7))), "wail": ((.6, 1.4), (170, 290), ("aO", "uO", "a@", "ea"), .3, ((0, .85), (.15, 1.22), (.5, .98), (1, .62)))}
def throng(r, seconds, mood, dense=60, ladies=.35):
    """A crowd in which every call is made anew: dense calls in a second, near and far, and below them the noise of all the breath, that swells where they swell."""
    seconds = float(seconds); (a, b), (lo, hi), vow, rough_, line = THRONG[mood]; x = blank(seconds + 1.6); count = int(dense * seconds); pool = []
    for _ in range(min(count, 44)): lady = r.random() < ladies; pool.append(cry(r, r.uniform(a, b), r.uniform(lo, hi) * (1.75 if lady else 1), r.choice(vow), lady, rough_, tuple((u, 1 + (v - 1) * r.uniform(.5, 1.7)) for u, v in line)))
    for k in range(count): near = r.random() ** 1.6; put(x, low(pan(speed(pool[k % len(pool)], r.uniform(.9, 1.12)), r.uniform(-.95, .95)), 800 + 4800 * near, 1), (seconds + .25) * (k + r.random()) / count - .25 * r.random(), -17 * (1 - near) + r.uniform(-3, 0))
    x = norm(x[:n(seconds)], -3); e = np.sqrt(np.maximum(0, ndimage.uniform_filter1d(x.mean(1).astype(np.float64) ** 2, n(.09)))); bed = shape(noise(seconds, r, -2), lambda f, t: peak(f, 780, .9) + .4 * peak(f, 2300, .6)) * (e / max(1e-6, e.max()))[:, None]; return norm(x + norm(bed, -9), -3)
def mob(r, seconds, mood, people=30, near=5, top=4200):
    """A crowd that is still made of people: the many as a body, and a few who stick out of it."""
    if mood == "murmur": x = crowd(r, float(seconds), mood, people); y = crowd(r, float(seconds), mood, near)
    else: x = throng(r, seconds, mood, people * 2.6); y = throng(r, seconds, mood, near)
    out = blank(seconds); lay(out, x, 0, 0); lay(out, y, 0, -6); return low(out * (.75 + .25 * drift(float(seconds), 4, r))[:, None], top, 1)
def scream(r, seconds=.8, pitch=560, lady=True): """One voice in fear, too far away to be a person that one knows."""; seconds = float(seconds); p = pitch * curve([(0, .72), (.09, 1.12), (seconds * .5, 1.18), (seconds, .7)], seconds, "smooth") * (1 + .035 * drift(seconds, 40, r)); return stereo(drive(voice(r, p, [(0, "a"), (seconds * .6, "e"), (seconds, "@")], seconds, lady, .95, .5) * curve([(0, 0), (.05, 1), (seconds * .6, .75), (seconds, 0)], seconds), 2))
def ignite(r): """A fire catches: the air is drawn in and beats once."""; x = rush(r, .75, [(0, 90), (.1, 430), (.75, 150)], [(0, 0), (.07, 1), (.2, .5), (.75, 0)], 1.1, -3, .5, 28); return put(x, crackle(r, .7, 60, 2200, .003), .04, -9)
def pane(r):
    """Glass breaks: the blow, and the pieces that fall for a moment."""
    x = blank(.9); put(x, high(noise(.03, r, .5), 1500) * decay(.03, .02, .0003)[:, None], 0, 4)
    for _ in range(24): put(x, pan(glass(r, 1500 * 2 ** r.uniform(0, 1.9), r.uniform(.06, .22), .1).mean(1), r.uniform(-.5, .5)), min(.6, r.exponential(.11)), r.uniform(-24, -9))
    return low(x, 8500, 1)
def volley(r, guns=11, loose=.028):
    """A rank fires on one command."""
    x = blank(.5); shots = [bolt(r) for _ in range(5)]
    for i in range(guns): put(x, pan(speed(shots[i % 5].mean(1), r.uniform(.85, 1.15)), r.uniform(-.8, .8)), abs(r.normal(0, loose)), r.uniform(-9, 0))
    return norm(x, -2)
@sound("act_revolt", "map", loud=-20, takes=2)
def act_revolt(r, k):
    """An uprising: a cry, a crowd that comes up like water, fires that catch one after another, a window, and a few shots at the other end of the town."""
    x = blank(2.8); lay(x, lev(mob(r, 2.6, "angry", 22, 6), (0, .3), (.3, .7), (1.2, 1), (1.7, .8), (2.6, 0)), 0, -1); lay(x, shout(r, .5, (170, 150)[k], ("aA", "eA")[k], 16, .03, .95, .3), 0, -3); lay(x, shout(r, .5, (150, 175)[k], ("AO", "aA")[k], 14, .05, .95, .3), (.66, .58)[k], -3); lay(x, lev(fire(r, 2.6, .8), (0, 0), (.7, .8), (1.6, 1), (2.6, 0)), 0, -9)
    for i, at in enumerate(((.06, .27, .44, .70), (.03, .19, .52, .81))[k]): lay(x, pan(ignite(r), (-.6, .5, -.1, .7)[i]), at, -5 + 1.5 * i)
    for at, s in (((.36, .5), (.98, -.6)), ((.24, -.5), (.62, .3), (1.21, .7)))[k]: lay(x, pan(pane(r), s), at, -5)
    for at in ((.50, .74, .79, 1.31), (.42, .47, .95, 1.02))[k]: lay(x, low(bolt(r), 2200, 1), at, -5)
    lay(x, low(shell(r), 2500, 1), (.60, .75)[k], -2); return fin(street(plain(low(glue(x), 7500, 1), .2), .25), 2.1, .7)
@sound("act_revolt_won", "map", loud=-20)
def act_revolt_won(r, k):
    """The anger turns over into joy: one cry, then everybody, and somebody beats on iron."""
    x = blank(2.6); lay(x, lev(mob(r, 2.4, "cheer", 26, 7, 5200), (0, .3), (.3, 1), (.62, .7), (.95, 1), (2.3, 0)), 0, 0); lay(x, shout(r, .8, 185, "aA", 26, .035, .95, .4), 0, -1); lay(x, shout(r, .7, 205, "eA", 20, .06, .95, .5), .78, -4); lay(x, clapping(r, 2.0, 40), .25, -11)
    for at, f, s in ((.45, 2100, -.7), (1.0, 2350, .6)): lay(x, pan(low(fade(stereo(np.sin(phase(f * curve([(0, .8), (.12, 1.1), (.3, .86)], .32, 'smooth'))) + .4 * band(noise(.32, r, 0, False), f * .8, f * 1.3)), .02, .1), 3500, 1), s), at, -17)
    for at in (.18, .52, .86, 1.2): lay(x, pan(armor(r), r.uniform(-.7, .7)), at + r.uniform(-.02, .02), -11); lay(x, rockdrum(r, 72, .5), at, -9)
    return fin(street(plain(low(glue(x), 7500, 1), .25), .3), 1.9, .7)
@sound("act_revolt_lost", "map", loud=-21)
def act_revolt_lost(r, k):
    """Three volleys on command, a wall of energy stands in the street, and the voices break off. The last sounds are fires."""
    x = blank(2.4); lay(x, duck(lev(mob(r, 1.2, "angry", 22, 6), (0, 1), (.22, .9), (.5, .45), (.68, .06), (1.0, 0)), 0, .31, .60, by=6, back=.2), 0, -3); lay(x, scream(r, .5, 470), .33, -14)
    for i, at in enumerate((0, .31, .60)): lay(x, volley(r, 11, .02), at, (-1, 0, -1)[i])
    lay(x, dome(r, 1.6, 104, .6, .8, .6), .05, -3); lay(x, lev(fire(r, 2.2, .5), (0, .3), (.8, 1), (2.2, 0)), 0, -15); lay(x, rubble(r, .8, 40, 1000), .7, -17); return fin(street(plain(low(glue(x), 7000, 1), .3), .3), 1.7, .7)
@sound("act_massacre", "map", loud=-19)
def act_massacre(r, k):
    """Nobody is spared: a wall of fire, bells of alarm that somebody strikes far too fast, screams a long way off, and a drum so slow that it belongs to nothing human."""
    x = blank(4.0); bells = blank(3.6); t = .04
    while t < 2.7: put(bells, bell_tone(r, 466 * r.uniform(.997, 1.003), .9, .6), t, r.uniform(-4, 0)); put(bells, bell_tone(r, 622, .8, .6), t + .105, r.uniform(-9, -4)); t += .235 * r.uniform(.93, 1.08)
    lay(x, low(bells, 3200, 1), 0, -8); lay(x, duck(lev(high(fire(r, 3.6, 1.0), 70), (0, .35), (.9, 1), (2.2, .9), (3.5, 0)), 0, .8, 1.6, 2.4, by=5), 0, -6); lay(x, duck(rush(r, 3.6, [(0, 160), (.8, 400), (2, 300), (3.6, 140)], [(0, .1), (.8, 1), (2, .7), (3.5, 0)], 1.1, -3, .5, 9), 0, .8, 1.6, 2.4, by=5), 0, -6); lay(x, lev(speed(mob(r, 3.4, "angry", 26, 4, 2600), .8)[:n(3.4)], (0, .4), (.5, 1), (1.6, .6), (3.4, 0)), 0, -7)
    for at, f, s, w in ((.32, 590, -.7, 1), (.78, 480, .6, 1), (1.12, 700, .2, 1), (1.55, 370, -.4, 0), (1.95, 620, .8, 1), (2.35, 520, -.6, 1)): lay(x, pan(low(scream(r, r.uniform(.6, .95), f, bool(w)), 2300, 1), s), at, -10)
    for at in (0, .80, 1.60, 2.40): lay(x, drum(r, 55, 1.4, .4, .5, 1, .2), at, 3); lay(x, blast(r, .8, .5, .1, 0, 52, .5, 1500), at, -3)
    return fin(plain(low(glue(x), 6500, 1), .4), 3.1, .9)
def drill(r, seconds, pace, pitch=1.0):
    """A clawed drill in rock: blows so fast that they become a growl. pace: blows in a second, as (time, value)."""
    seconds = float(seconds); f = curve(pace, seconds, "exp") * (1 + .05 * drift(seconds, 9, r)); hits = np.nonzero(np.diff(np.floor(np.cumsum(f) / SR)) > 0)[0]; x = np.zeros((n(seconds), 1), np.float32); x[hits, 0] = r.uniform(.6, 1, len(hits)); knock = struck([(q * pitch * r.uniform(.97, 1.03), .07, a) for q, a in ((190, 1), (330, .9), (520, .8), (870, .6), (1490, .5), (2600, .3))], .1, r, .0003, .5); knock += band(noise(.1, r, -1), 600, 5000) * decay(.1, .03, .0004)[:, None] * 2
    y = signal.oaconvolve(x, knock, axes=0)[:n(seconds)]; grit = band(noise(seconds, r, -1.5), 500, 3600, 1) * np.clip(f / max(f), 0, 1)[:, None] ** 1.5 * (1 + .5 * drift(seconds, 30, r))[:, None]; return norm(norm(y, -3) + .5 * norm(grit, -3) + .25 * pan(low(pulse(f * 5.02, .4), 900)), -2)
def tool(r):
    """Iron is dropped on stone, and lies still after two small bounces."""
    f = r.uniform(420, 1150); x = blank(.8); one = metal(r, f, .32, 14, .55, .35, .2); gap = r.uniform(.09, .15)
    for i, v in enumerate((0, -7, -13)): put(x, speed(one, 1 + .03 * i), gap * (1.7 * i - .45 * i * i) * .75, v); put(x, struck([(260, .04, 1), (610, .02, .7)], .06, r, .0004), gap * (1.7 * i - .45 * i * i) * .75, v - 3)
    return x
def hum_of_many(r, seconds, tones_=(73.4, 110, 146.8), up=.6, down=.8, people=11):
    """Closed mouths, very many: more a pressure than a song."""
    x = blank(seconds)
    for f in tones_: lay(x, choir(r, f, float(seconds), people, "m", up, down, f > 180, .25), 0, -3 if f < 100 else 0)
    return low(x * (.8 + .2 * drift(float(seconds), 3, r))[:, None], 1700, 1)
@sound("act_strike", "map", loud=-22)
def act_strike(r, k):
    """The mines stop: drills and engines run down, tools fall on stone from .2 to 1.0, and in the silence that follows thousands hum, and stamp once a second."""
    x = blank(3.8); lay(x, lev(drill(r, 1.5, [(0, 27), (.25, 25), (1.0, 7), (1.5, 2.4)]), (0, 1), (.5, .8), (1.2, .4), (1.5, 0)), 0, -3); lay(x, lev(engine(r, 1.7, 68, .5, .35, curve([(0, 1), (.2, .97), (1.1, .28), (1.7, .1)], 1.7, "smooth")), (0, 1), (.6, .8), (1.4, .15), (1.7, 0)), 0, -2)
    for i, at in enumerate((.20, .37, .52, .66, .84, 1.0)): lay(x, pan(tool(r), (-.5, .6, -.1, .8, -.8, .3)[i]), at, -1 - r.uniform(0, 4))
    lay(x, hum_of_many(r, 2.7, (73.4, 110, 146.8), .7, .7), 1.0, -3); lay(x, lev(crowd(r, 2.4, "murmur", 24), (0, 0), (1, 1), (2.4, 0)), 1.1, -15)
    for i, at in enumerate((1.50, 2.02, 2.54)): lay(x, boots(r, .1, 1, 60, .02, .5), at, -4 + i); lay(x, drum(r, 56, .6, .3, .3), at, -8)
    return fin(plain(mine(low(glue(x), 6500, 1), .45), .25), 3.0, .8)
def whistle(r, seconds, pitch=2450):
    """A whistle with a pea in it, blown by somebody who runs."""
    seconds = float(seconds); pea = .5 + .5 * np.sin(phase(31 + 5 * drift(seconds, 7, r))); f = pitch * (1 + .028 * pea + .012 * drift(seconds, 9, r)); x = (np.sin(phase(f)) + .35 * np.sin(phase(f * 1.043))) * (.35 + .65 * pea) + 1.2 * band(noise(seconds, r, 0, False), pitch * .85, pitch * 1.25) * (.5 + .5 * pea); return stereo(norm(x * curve([(0, 0), (.02, 1), (seconds * .8, .85), (seconds, 0)], seconds), -3))
def runners(r, seconds, count, hard=.6): return strew(blank(seconds + .4), r, lambda q: foot(q, hard), count, 0, seconds, (-17, 0), .95, (900, 6000), 9)
@sound("act_strike_broken", "map", loud=-22)
def act_strike_broken(r, k):
    """The strike is broken up: whistles from three streets, and feet that run in all directions."""
    x = blank(2.2); lay(x, high(runners(r, 1.25, 46, .95), 120), 0, 0); lay(x, high(boots(r, 1.2, 3.1, 14, .018, .9), 120), 0, -3); lay(x, lev(mob(r, 1.6, "angry", 14, 5), (0, .8), (.5, 1), (1.5, 0)), 0, -7)
    for at, d, f, s, v in ((.0, .32, 2450, -.6, -2), (.42, .5, 2290, .7, -5), (.95, .3, 2520, -.1, -8)): lay(x, pan(low(whistle(r, d, f), 4200, 1), s), at, v)
    return fin(street(low(glue(x), 7000, 1), .35), 1.5, .5)

def raid(r):
    """The start that both endings share: three stolen shuttles, badly kept, come in low over the hills."""
    x = blank(4.2)
    for near, s, f, v in ((.62, 1, 112, -3), (.74, 1, 134, -5), (.70, -1, 98, -5)): y = flyby(r, 1.7, near, s, 4.2, f, .8, 230, .6, .33); lay(x, y * (.65 + .35 * np.sin(phase(23 + 6 * drift(1.7, 5, r))))[:, None], 0, v)
    lay(x, lev(engine(r, 1.6, 52, .6, .3), (0, .4), (.7, 1), (1.1, .3), (1.6, 0)), 0, -7); return x
@sound("act_raid_won", "map", loud=-19)
def act_raid_won(r, k):
    """The first blast at .52, at .80 the whole depot goes up, and the shuttles race away with what they came for."""
    x = duck(raid(rng("raid")), .52, .8, by=13, back=1.2); lay(x, blast(r, 1.2, .7, .6, .3, 58, .4), .52, 4)
    for at in (.61, .69, .74): lay(x, pan(shell(r), r.uniform(-.7, .7)), at, -3)
    x = duck(x, .80, by=10, back=1); lay(x, blast(r, 3.0, 2.2, .9, .4, 40, 1, 7500), .80, 9); lay(x, rush(r, 2.4, [(0, 300), (.2, 900), (.9, 300), (2.4, 130)], [(0, 0), (.2, 1), (.7, .45), (2.4, 0)], 1.2, -3, .5, 20), .86, 0); lay(x, blast(r, 1.4, .9, .5, .3, 52, .5), 1.12, 1)
    for s, f, v in ((1, 128, -1), (-1, 104, -3)): lay(x, flyby(r, 2.6, .55, s, 2.1, f, 1.0, 330, .5, .33), .95, v)
    return fin(plain(low(glue(x), 8000, 1), .3), 3.1, 1.0)
@sound("act_raid_lost", "map", loud=-19)
def act_raid_lost(r, k):
    """The same start, but the fighters of the garrison were waiting: guns from .3, and three shuttles burst at .98, 1.32 and 1.49."""
    x = raid(rng("raid")); x = duck(lev(x, (0, 1), (1.0, .7), (1.5, .2), (1.9, 0), (4.2, 0)), .98, by=12); lay(x, flyby(r, 1.1, .5, -1, 13, 420, .7, 560), .28, -3); lay(x, flyby(r, 1.1, .45, 1, 12, 380, .7, 500), .95, -6)
    for i, at in enumerate((.30, .55, .83, 1.17)):
        for j in range(5): lay(x, pan(bolt(r, 820, .16), (-.5, .5, -.2, .6)[i]), at + .052 * j, -3 + r.uniform(-2, 1))
    x = duck(x, .98, 1.32, 1.49, by=8, back=.3)
    for at, z, v, s in ((.98, 1.1, 6, -.35), (1.32, .8, 5, .5), (1.49, 1.3, 7, .05)): lay(x, open_(pan(blast(r, 2.2, z, .7, .4, 50 / z ** .4, .7), s), (0, 1), (2.2, 1)), at, v); lay(x, tear(r, .7, [(0, 240), (.7, 40)], 190, .6, [(0, 0), (.08, 1), (.7, 0)]), at + .03, v - 9)
    lay(x, lev(fire(r, 1.6, .7), (0, 0), (.3, 1), (1.6, 0)), 1.4, -6); return fin(plain(low(glue(x), 8000, 1), .3), 3.1, 1.0)

# ---------------------------------------------------------------- a province comes over without a fight

def chord(r, notes, seconds, bow=0.0, horn=None, sing=None, attack=.25, down=1.0, bright=.35, vowel="A"):
    """Several notes held together, by strings (bow), horns and voices, each with its loudness or None. Nobody begins at the same moment."""
    x = blank(seconds + .1)
    for m in notes:
        f = hz(m); v = -.12 * max(0, m - 50)
        if bow is not None: lay(x, strings(r, f, seconds, 8, attack, down, bright), r.uniform(0, .03), bow + v)
        if horn is not None and m < 72: lay(x, brass(r, f, seconds, 4, attack * .7 + .03, down, bright), r.uniform(0, .02), horn + v)
        if sing is not None: lay(x, choir(r, f, seconds, 7, vowel, attack * 1.6, down, m > 60, .3), r.uniform(0, .05), sing + v)
    return norm(x, -3)
def knee(r, heavy=1.0):
    """A knee in armor meets stone: the plate, the weight behind it, and the small parts that settle."""
    x = blank(1.0); lay(x, drum(r, 74, .5, .5, .4, 1, .6), 0, -2); lay(x, metal(r, 205, .5, 22, .45, .5, .3), 0, -3); lay(x, band(noise(.09, r, -1), 250, 3800) * decay(.09, .06, .0006)[:, None], 0, -4)
    for at, v in ((.055, -12), (.10, -15), (.19, -19), (.26, -22)): lay(x, metal(r, r.uniform(900, 1900), .16, 10, .6, .4, .5), at + r.uniform(-.01, .01), v)
    return x
@sound("act_joined", "map", loud=-23)
def act_joined(r, k):
    """A House bends its knee: armor on stone, and then a chord that begins open on G and D and comes to rest on F and A."""
    x = blank(3.4); lay(x, knee(r), 0, 0); lay(x, chord(r, (38, 50, 57), 2.4, -3, -8, None, .3, 1.2), .24, -3); lay(x, chord(r, (62, 67), .75, 0, None, -6, .25, .4), .28, -7); lay(x, chord(r, (62, 65, 69), 1.7, 0, -8, -5, .3, 1.1), .82, -4); return fin(marble(glue(x), .4), 2.5, .9)
@sound("act_joined_red", "map", loud=-24)
def act_joined_red(r, k):
    """Rebels lay down what they carried: three weapons on the ground, somebody breathes out, and a few strings, played simply."""
    x = blank(3.4)
    for at, s, v in ((0, -.4, 0), (.21, .5, -4), (.50, .1, -6)): lay(x, pan(tool(r), s), at, v); lay(x, drum(r, 92, .25, .2, .2, 1, .5), at, v - 7)
    lay(x, breath(r, .9, False), .52, -11); lay(x, strings(r, hz(53), 1.0, 4, .18, .5, .35), .40, -7); lay(x, strings(r, hz(57), 1.0, 4, .2, .5, .35), .43, -9); lay(x, strings(r, hz(50), 1.7, 4, .2, 1.1, .3), 1.05, -6); lay(x, strings(r, hz(57), 1.7, 4, .2, 1.1, .35), 1.08, -8); lay(x, strings(r, hz(62), 1.7, 3, .3, 1.1, .3), 1.1, -10); return fin(mine(plain(glue(x), .25), .3), 2.5, .9)
def breath(r, seconds, lady=False, out=True):
    """Air through a mouth, nothing else."""
    seconds = float(seconds); q = 1.15 if lady else 1; x = shape(noise(seconds, r, -1, False), lambda f, t: peak(f, (620 if out else 900) * q, .5) + .6 * peak(f, 1500 * q, .3) + .3 * peak(f, 2900 * q, .4), 1024); return pan(norm(x * curve([(0, 0), (seconds * (.18 if out else .7), 1), (seconds, 0)], seconds, "smooth") * (1 + .2 * drift(seconds, 14, r)), -6))
def gate(r, seconds, heavy=1.0):
    """A great gate moves: stone rolls, a hinge as thick as a man complains, and it comes to rest with its whole weight."""
    seconds = float(seconds); x = blank(seconds + 1.5); roll = shape(noise(seconds, r, -3.5), lambda f, t: peak(f, 95, 1.0) + .5 * peak(f, 420, .8)) * (.6 + .4 * drift(seconds, 13, r))[:, None]; lay(x, lev(roll, (0, .3), (.15, 1), (seconds * .8, .9), (seconds, 0)), 0, -3); lay(x, tear(r, seconds, [(0, 34), (seconds * .4, 19), (seconds, 11)], 74 / heavy, .35, [(0, .2), (.15, 1), (seconds * .8, .6), (seconds, 0)], 26, .6), 0, -4)
    lay(x, drum(r, 52, .8, .5, .5), 0, -2); lay(x, metal(r, 96, 1.0, 30, .35, .4, .5), .004, -5); lay(x, blast(r, 1.3, .8 * heavy, .1, .2, 44, .6, 1800), seconds, -1); lay(x, metal(r, 78, 1.4, 34, .3, .35, .5), seconds, -4); return x
@sound("act_joined_seat", "map", loud=-20)
def act_joined_seat(r, k):
    """The Senate opens the gates of the Citadel: bolts, stone that rolls until 1.45, and behind the gate a chord as large as the hall."""
    x = blank(5.0); lay(x, gate(r, 1.45, 1.2), 0, 0); lay(x, lev(chord(r, (38, 50, 57, 62), 1.5, -2, -2, None, .5, .3), (0, .1), (1.4, 1)), .28, -7); lay(x, chord(r, (38, 45, 50, 57, 62, 65, 69), 2.6, -3, 0, 0, .06, 1.5, .55), 1.45, 2); lay(x, drum(r, 73.4, 1.2, .5, .1), 1.45, -2); lay(x, gong(r, 73.4, 2.6, .6), 1.45, -7); return fin(marble(glue(x), .42), 3.6, 1.2)
def gale(r, seconds, low_=260, high_=1100, howl=.6):
    """Wind over ice for a few seconds: two streams of air, and an edge that sings in the gusts."""
    seconds = float(seconds); g = np.linspace(0, seconds, 300); a, b = drift(seconds, 1.4, r, 0, 1)[::max(1, n(seconds) // 300)][:300], drift(seconds, 2.3, r, 0, 1)[::max(1, n(seconds) // 300)][:300]; at = lambda t, y: np.interp(t, g[:len(y)], y); y = shape(noise(seconds, r, -2.5), lambda f, t: (.35 + .65 * at(t, a)) * peak(f, low_ * (high_ / low_) ** at(t, a), .7) + .5 * at(t, b) * peak(f, 2600, .5) + howl * at(t, a) ** 3 * (peak(f, 560 + 260 * at(t, b), .05) + .6 * peak(f, 910 + 300 * at(t, a), .05))); return norm(y, -3)
def throat(r, seconds, pitch=69):
    """Song from the bottom of the throat: the tone is almost a rattle, and a second one whistles over it."""
    seconds = float(seconds); return pan(voice(r, pitch * (1 + .012 * drift(seconds, 6, r)), [(0, "O"), (seconds * .4, "u"), (seconds * .7, "O"), (seconds, "u")], seconds, False, .75, .25)) + .3 * pan(voice(r, pitch * 1.498, [(0, "u"), (seconds, "O")], seconds, False, .5, .2))
@sound("act_joined_ice", "map", loud=-22)
def act_joined_ice(r, k):
    """The clans of the Southern Ice: wind first, then drums as deep as the snow, and old throats behind them."""
    x = blank(4.0); lay(x, lev(gale(r, 3.8), (0, .5), (.5, 1), (2.6, .9), (3.8, 0)), 0, -5)
    for i, at in enumerate((.28, .98, 1.33, 1.68, 2.38)): lay(x, drum(r, 73.4, 1.0, .5, .4, 1, .5), at, (0, 0, -7, 0, 0)[i]); lay(x, blast(r, .7, .4, 0, 0, 50, .4, 900), at, (-8, -8, -14, -8, -8)[i])
    lay(x, sum(pan(lev(throat(r, 2.4, 73.4 * d), (0, 0), (.5, 1), (1.8, .8), (2.4, 0)), s) for d, s in ((.997, -.5), (1.004, .4), (.99, 0))), .6, -3); return fin(plain(low(glue(x), 6000, 1), .45), 3.1, .9)

# ---------------------------------------------------------------- the seat of the Sovereign, and whole worlds

def fanfare(r, x, events, loud=0.0, bright=.65, sing=None, vowel="A"):
    """events: (time, length, notes). Horns, and a choir under the long ones."""
    for at, d, notes in events:
        for m in notes: lay(x, brass(r, hz(m), d + .06, 5 if m < 60 else 4, .028, min(d * .5, 1.4) if d > .5 else .06, bright), at + r.uniform(0, .010), loud - 4 - .10 * abs(m - 57))
        if sing is not None and d > .4:
            for m in notes: lay(x, choir(r, hz(m + (12 if m < 50 else 0)), d + .5, 7, vowel, .12, min(1.4, d * .6), m > 57, .5), at, loud + sing)
    return x
def kettle(r, x, *hits):
    for at, v in hits: lay(x, drum(r, 73.4 * 1.02, 1.5, .5, .22, 1, .2), at, v); lay(x, blast(r, .9, .5, .15, 0, 52, .5, 2200), at, v - 5)
@sound("act_claim_own", "map", loud=-16)
def act_claim_own(r, k):
    """The player claims the seat: two short calls, at .20 the wings of the Society open in B flat, by C it climbs, and at 1.55 it stands in D with the whole choir, a gong behind it."""
    x = blank(6.0); kettle(r, x, (0, -6), (.10, -8), (.20, 0), (.88, -3), (1.22, -6), (1.38, -4), (1.55, 2)); lay(x, open_(metal(r, 260, 1.4, 40, .9, .1, .9), (0, .2), (.5, 1.4)), .20, -12); lay(x, rush(r, .9, [(0, 300), (.25, 1700), (.9, 500)], [(0, 0), (.16, 1), (.9, 0)], .8), .12, -9)
    fanfare(r, x, ((0, .09, (50, 57)), (.10, .09, (50, 57, 62)), (.20, .66, (34, 46, 53, 58, 62)), (.88, .32, (36, 48, 55, 60, 64)), (1.22, .15, (48, 55, 60, 67)), (1.38, .16, (48, 55, 60, 67)), (1.55, 3.0, (38, 50, 57, 62, 69))), 0, .7, -4); lay(x, brass(r, hz(74), 2.6, 4, .05, 1.5, .55), 1.56, -9); lay(x, gong(r, 73.4, 3.6, .7), 1.55, -5); return fin(marble(glue(x), .42), 4.6, 1.6)
@sound("act_claim_foe", "map", loud=-16)
def act_claim_foe(r, k):
    """A rival does the same. The calls are lower, the wings open in E flat minor over D, and what stands at the end is no chord to live in."""
    x = blank(6.0); kettle(r, x, (0, -6), (.10, -8), (.20, 1), (.88, -2), (1.38, -4), (1.55, 3), (2.25, -5)); lay(x, open_(metal(r, 170, 1.6, 40, .7, .1, .9), (0, .2), (.5, 1.4)), .20, -11); lay(x, rush(r, .9, [(0, 220), (.25, 1000), (.9, 300)], [(0, 0), (.16, 1), (.9, 0)], .8), .12, -8)
    fanfare(r, x, ((0, .09, (45, 50)), (.10, .09, (45, 50, 53)), (.20, .66, (39, 46, 51, 54, 58)), (.88, .46, (41, 48, 53, 56)), (1.38, .16, (40, 46, 52, 55)), (1.55, 3.0, (26, 38, 45, 50, 53))), 0, .55, -4, "O"); lay(x, lev(strings(r, hz(51), 2.8, 10, .5, 1.4, .5, .0045, True), (0, .2), (1.2, 1), (2.8, .3)), 1.6, -9); lay(x, choir(r, hz(56), 2.6, 7, "u", .8, 1.4, False, .3), 1.7, -10); lay(x, gong(r, 55, 3.8, .4), 1.55, -4); return fin(marble(low(glue(x), 6500, 1), .42), 4.6, 1.6)
def clang(r):
    """A crest of metal as large as a gate strikes stone, tips over, and lies still."""
    x = blank(2.6)
    for at, v, f in ((0, 0, 118), (.34, -7, 124), (.53, -11, 121), (.64, -14, 127), (.71, -17, 125)): lay(x, metal(r, f, 1.5, 34, .7, .25, .6), at, v); lay(x, metal(r, f * 4.3, .9, 22, .8, .2, .5), at, v - 8); lay(x, drum(r, 62, .5, .6, .5, 1, .8), at, v - 3); lay(x, rubble(r, .4, 60, 1300), at + .01, v - 12)
    return x
@sound("act_claim_failed", "map", loud=-18)
def act_claim_failed(r, k):
    """The same horns, but the breath leaves them: every one sinks at its own pace, until none is in tune, and at 1.2 the crest lies on the stones."""
    x = blank(4.6); kettle(r, x, (0, -3), (.10, -6)); lay(x, drum(r, 60, 1.2, .4, .3), 1.2, 0)
    for m, fall in ((38, 5), (46, 3.2), (50, 6.5), (53, 4.1), (58, 7.6), (62, 5.4)):
        for _ in (0, 1): q = r.uniform(.8, 1.2) * fall; lay(x, brass(r, hz(curve([(0, m), (.30, m), (.62, m - .22 * q), (1.35, m - q)], 1.4, "smooth")), 1.4, 2, .03, .6, .6), r.uniform(0, .02), -6)
    lay(x, lev(mob(r, 1.6, "murmur", 18, 3, 2600), (0, 0), (.6, 1), (1.6, 0)), .1, -13); x = duck(x, 1.2, by=8); lay(x, clang(r), 1.2, 3); return fin(marble(glue(x), .42), 3.4, 1.2)
def horn_call(r, m, seconds, dark=False): x = brass(r, hz(curve([(0, m - 1.2), (.04, m), (seconds, m)], seconds)), seconds, 6, .02, seconds * .7, .4 if dark else .7); return lev(x, (0, 1), (.09, 1), (.32, .42), (seconds, .1))
@sound("act_world_own", "map", loud=-18)
def act_world_own(r, k):
    """A whole world: three horns call from three sides, D, A and the D above, and far below them something as large as the planet has been struck."""
    x = blank(4.4); lay(x, blast(r, 3.2, 2.6, .15, .1, 38, 1, 2400), 0, 0); lay(x, gong(r, 73.4, 3.4, .5), 0, -4)
    for at, m, s in ((0, 50, -.6), (.20, 57, .6), (.40, 62, 0)): x = duck(x, at, by=3 * (at > 0), back=.3); lay(x, pan(horn_call(r, m, 2.6 - at), s), at, 4 + 5 * at); lay(x, pan(horn_call(r, m - 12, 2.6 - at), s), at, -3); lay(x, drum(r, 73.4, .8, .5, .3, 1, .2), at, -4)
    lay(x, chord(r, (62, 69, 74), 2.2, None, None, 0, .3, 1.4), .45, -5); return fin(plain(marble(glue(x), .35), .3), 3.1, 1.1)
@sound("act_world_foe", "map", loud=-18)
def act_world_foe(r, k):
    """The same three horns for somebody else: D, A flat, and an E flat that rubs against the first."""
    x = blank(4.4); lay(x, blast(r, 3.2, 2.8, .1, .1, 35, 1, 1600), 0, 1); lay(x, gong(r, 55, 3.4, .3), 0, -4)
    for at, m, s in ((0, 38, -.6), (.20, 44, .6), (.40, 51, 0)): x = duck(x, at, by=3 * (at > 0), back=.3); lay(x, pan(horn_call(r, m, 2.7 - at, True), s), at, 4 + 5 * at); lay(x, pan(horn_call(r, m + 12, 2.7 - at, True), s), at, -4); lay(x, drum(r, 66, .8, .5, .3, 1, .2), at, -4)
    lay(x, chord(r, (50, 56, 63), 2.3, None, None, 0, .5, 1.4, .3, "u"), .5, -6); return fin(plain(marble(low(glue(x), 5000, 1), .35), .3), 3.1, 1.1)

# ---------------------------------------------------------------- fleets

def arrival(r, seconds=3.6, stop=1.35):
    """Something as large as a town comes in, turns its engines against the way it flies, and stands."""
    x = blank(seconds); v = curve([(0, 1.4), (stop * .7, 1.0), (stop, .72), (seconds, .66)], seconds, "smooth"); lay(x, lev(engine(r, seconds, 46, .7, .35, v) + .7 * engine(r, seconds, 57, .6, .2, v), (0, .12), (stop * .72, 1), (stop, .55), (seconds, .2)), 0, 0); lay(x, rush(r, seconds, [(0, 200), (stop * .75, 620), (stop, 380), (seconds, 130)], [(0, .05), (stop * .5, .3), (stop * .8, 1), (stop * 1.05, .18), (seconds, 0)], 1.1, -3, .55, 26), 0, -1); return x
@sound("act_fleet", "map", loud=-21)
def act_fleet(r, k):
    """A fleet arrives: weight that comes closer, three ships that fire their engines against the way they fly, left, right and before us, at 1.0 the short seal of the House, and when the last flame is out at 1.35 the hull settles and somewhere clamps shut."""
    x = lev(arrival(r), (0, .8), (1.0, 1), (1.4, .75), (1.9, .32), (3.6, .1))
    for at, d, s, f, v in ((.24, .55, -.75, 420, -4), (.52, .60, .7, 520, -2), (.80, .55, 0, 360, 0)): y = rush(r, d + .2, [(0, f * .5), (.07, f * 1.5), (d, f), (d + .2, f * .4)], [(0, 0), (.05, 1), (d * .8, .8), (d + .2, 0)], .9, -2, .55, 48); lay(x, pan(y, s), at, v); lay(x, pan(drum(r, 74, .4, .4, .6, 1, .4), s), at, v - 4)
    x = duck(x, 1.0, by=9, back=.34); lay(x, stamp(r, .2, .6), 1.0, 5); lay(x, metal(r, 293.7, 1.1, 18, .6, .25, .4), 1.0, -4); lay(x, metal(r, 440, .9, 14, .6, .25, .4), 1.004, -9); lay(x, tear(r, .8, [(0, 34), (.8, 12)], 210, .2, [(0, 0), (.3, 1), (.8, 0)], 16, .4), 1.42, -12)
    for at, s, v in ((1.62, .6, -10), (1.78, -.5, -13), (2.05, .2, -15)): lay(x, pan(clang(r), s), at, v)
    return fin(hull(low(glue(high(x, 38)), 6500, 1), .22, 5600, .3), 2.9, .9)
@sound("act_fleet_shell", "map", loud=-20)
def act_fleet_shell(r, k):
    """Two fleets a long way off: guns as a flicker of thunder, and four times a hull that does not hold."""
    x = blank(3.0); strew(x, r, thud, 40, 0, 1.45, (-18, -4), .95, (400, 2200), 9)
    for at, z, v, s in ((.12, .9, 0, -.5), (.58, 1.2, 1, .6), (.93, .8, -2, -.1), (1.27, 1.4, 1, .25)): x = duck(x, at, by=5, back=.25); lay(x, pan(beam(r), s), at - .10 if at > .1 else at, -4); lay(x, low(pan(blast(r, 1.6, z, .5, .2, 50 / z ** .3, .9), s), 2600, 1), at, v)
    return fin(plain(low(glue(x), 4200, 1), .4), 2.1, .7)
def torch(r, seconds, tone=2600):
    """A flame that eats steel: it spits, drags, catches again, and an electric growl sits inside it."""
    seconds = float(seconds); arc = .55 + .45 * np.sign(np.sin(phase(100 * (1 + .03 * drift(seconds, 9, r))))) * np.clip(.5 + drift(seconds, 11, r), 0, 1); y = shape(noise(seconds, r, -.5), lambda f, t: peak(f, tone, .8) + .5 * peak(f, tone * .32, .5) + .4 * peak(f, 190, .4)) * (arc * (.55 + .45 * drift(seconds, 27, r)))[:, None]; return norm(norm(y, -3) + .7 * crackle(r, seconds, 70, tone, .0025), -2)
@sound("act_fleet_board", "map", loud=-22)
def act_fleet_board(r, k):
    """Another ship is boarded: a clamp takes the hull, torches bite into it at three places, and steel begins to give."""
    x = blank(3.0); lay(x, metal(r, 92, 1.4, 36, .4, .35, .5), 0, -1); lay(x, drum(r, 56, .8, .6, .6), 0, 0); lay(x, metal(r, 118, 1.0, 30, .4, .4, .5), .19, -6)
    for at, d, f, s, v in ((.10, 1.7, 2300, -.5, -4), (.34, 1.4, 3000, .55, -5), (.62, 1.2, 1700, .05, -3)): lay(x, pan(lev(torch(r, d, f), (0, 0), (.05, 1), (d * .8, .8), (d, 0)), s), at, v)
    lay(x, tear(r, 1.2, [(0, 13), (.7, 26), (1.2, 60)], 130, .3, [(0, 0), (.5, .5), (1.05, 1), (1.2, 0)]), .75, -6); return fin(hull(glue(x), .35, 5200, .35), 2.1, .6)
def speech(r, phrases=(5, 4), base=112, pace=.19, gap=.20, effort=.6):
    """Somebody speaks and one hears that it is speech, but never a word: syllables that open and close, tongue and teeth between them, and a voice that sinks at the end of each phrase."""
    out = []; t = .06
    for q, count in enumerate(phrases):
        for i in range(count):
            d = pace * r.uniform(.72, 1.15) * (1.55 if i == count - 1 else 1); a, b, c = r.choice(list("aeiou@A"), 3); top = base * (1.22 - .36 * i / count - .06 * q) * r.uniform(.95, 1.1); v = voice(r, top * curve([(0, .92), (d * .35, 1.05), (d, .84)], d, "smooth"), [(0, b), (d * .4, a), (d, c)], d, False, effort, .10) * curve([(0, 0), (.014, .9), (d * .35, 1), (d * .7, .6), (d * .95, 0), (d, 0)], d); out.append((t, norm(v, -2) * r.uniform(.6, 1))); k = r.random()
            if k < .4: out.append((t - .012, norm(band(noise(.018, r, 0, False), 900, 3800) * decay(.018, .010, .0004), -9)))
            elif k < .75: e = r.uniform(.05, .08); out.append((t - e * .8, norm(band(noise(e, r, 0, False), 2200, 6500) * np.hanning(n(e)), -13)))
            t += d + r.uniform(.004, .022)
        t += gap
    x = np.zeros(n(t + .1), np.float32)
    for at, v in out: a = max(0, n(at)); x[a:a + len(v)] += v[:len(x) - a]
    return x
@sound("act_fleet_speak", "map", loud=-23)
def act_fleet_speak(r, k):
    """Somebody speaks to the crews of another fleet: a switch, a short ring of the loudspeakers, and a calm voice that comes back from the decks behind."""
    x = blank(3.2); v = speech(r); lay(x, norm(low(noise(.02, r, 0), 2500) * decay(.02, .012, .0003)[:, None]), 0, -5); lay(x, pan(partials(1130, [1, .1], .3, r) * curve([(0, 0), (.05, 1), (.3, 0)], .3)), .02, -21); lay(x, lev(hum(r, 1.95, 100, (.3, 1, .4, .6, .3, .3)), (0, 1), (1.85, .8), (1.95, 0)), .01, -27)
    for at, s, top, lv in ((0, -.15, 4200, 0), (.105, .65, 1900, -11), (.21, -.75, 1200, -15)): lay(x, pan(radio(stereo(v), 330, top, 1.9), s), at, lv)
    return fin(hull(low(x, 6000, 1), .06, 5600, .20), 2.2, .4)
@sound("act_fleet_beaten", "map", loud=-21)
def act_fleet_beaten(r, k):
    """A fleet that nobody lets in: guns, two hits, and engines that turn away and grow small. Nothing arrives."""
    x = blank(3.6); strew(x, r, thud, 30, 0, 1.2, (-16, -2), .9, (500, 2800), 8); go = curve([(0, .8), (.7, .9), (1.3, 1.25), (3.2, 1.0)], 3.2, "smooth"); lay(x, lev(engine(r, 3.2, 47, .75, .5, go), (0, .35), (.9, 1), (1.4, .8), (2.5, .15), (3.2, 0)), 0, -3); x = duck(x, .14, .62, by=7, back=.3)
    for at, z, s in ((.14, 1.0, -.4), (.62, 1.3, .4)): lay(x, pan(blast(r, 1.5, z, .6, .2, 46, .6, 4000), s), at, 2); lay(x, tear(r, .7, [(0, 160), (.7, 30)], 170, .5, [(0, 0), (.1, 1), (.7, 0)]), at + .04, -7)
    lay(x, lev(flyby(r, 2.4, .35, 1, 2.0, 150, .5, 320, .5, .35), (0, 0), (.3, 1), (2.4, .4)), .85, -4); return fin(hull(low(glue(x), 5000, 1), .35, 3600, .35), 2.7, 1.1)

# ---------------------------------------------------------------- the hidden base, and the city under it

def stones(r, seconds, dense=16, tone=420):
    """Rock comes down in a cave: large pieces, not gravel."""
    x = blank(seconds + .4)
    for _ in range(int(dense * seconds)):
        at = seconds * r.random() ** 1.7; f = tone * 2 ** r.uniform(-1.6, .9); d = .05 + .10 * r.random(); c = struck([(f * q, d * r.uniform(.6, 1.4), a) for q, a in ((1, 1), (1.62, .7), (2.4, .5), (3.7, .25))], .3, r, .0006).mean(1) + 3 * low(noise(.3, r, -2, False), f * 5) * decay(.3, d * 1.2, .0008); lay(x, pan(c, r.uniform(-.9, .9)), at, r.uniform(-18, 0) - 9 * at / seconds)
    return norm(x, -3)
@sound("act_base_storm", "map", loud=-17)
def act_base_storm(r, k):
    """The hidden base is stormed: craft dive and shoot until .9, blasts walk toward the gate, at 1.02 it goes up below its roof of rock, and then there is only fire, and stones that find their way down."""
    x = blank(5.0)
    for near, s, f, v in ((.38, 1, 300, -2), (.72, -1, 250, -1), (.60, 1, 210, -4)): lay(x, flyby(r, 1.5, near, s, 7, f, .7, 430, .5, .42), 0, v)
    for i, at in enumerate((.05, .30, .56, .74)):
        for j in range(4): lay(x, pan(bolt(r, 760, .2), (-.6, .4, -.1, .6)[i]), at + .055 * j, -4 + r.uniform(-2, 1))
    for i in range(7): at = .45 + .085 * i; lay(x, pan(shell(r), r.uniform(-.7, .7)), at, -4 + .5 * i)
    x = duck(x, 1.02, by=14, back=1.0); y = blast(r, 3.8, 2.4, .7, 0, 38, 1, 4200); lay(x, y, 1.02, 7); lay(x, cave(low(y, 900), .9), 1.05, -3); lay(x, tear(r, .9, [(0, 60), (.9, 14)], 88, .5, [(0, 0), (.1, 1), (.9, 0)], 26, .5), 1.12, -5); lay(x, stones(r, 2.3, 20, 380), 1.25, -2); lay(x, lev(high(fire(r, 3.4, .9), 60), (0, 0), (.4, 1), (1.4, .7), (3.4, 0)), 1.1, -7); return fin(cave(low(glue(x), 7000, 1), .28), 3.7, 1.3)
@sound("act_base_storm_city", "map", loud=-18)
def act_base_storm_city(r, k):
    """The hidden city falls street by street: the fighting goes from the left to the right, and behind it, where it has been, nobody calls any more. One last blow at 2.3. Then the wind, that has found the way in."""
    x = blank(5.6); x_at = lambda t: float(np.clip(-.95 + 1.9 * t / 2.3, -.95, .95)); full = 2.3
    for i in range(46): at = full * (i + r.random()) / 46; v = -3 - 7 * at / full; lay(x, low(pan(bolt(r), np.clip(x_at(at) + r.uniform(-.25, .25), -1, 1)), 4200, 1), at, v + r.uniform(-9, 0))
    for at in (.02, .34, .61, .98, 1.27, 1.72): lay(x, pan(blast(r, 1.2, r.uniform(.4, .8), .5, .4, r.uniform(48, 64), .5, 4200), x_at(at)), at, 0 - 2.5 * at)
    for many, end, v in ((30, 1.0, -2), (12, 1.7, -4), (4, 2.15, -5)): c = throng(r, 2.4, "wail" if many < 20 else "angry", many * 1.6); t = time(2.4); lay(x, low(pan(c, np.clip(.25 + .5 * t / 2.3, -1, 1)) * .8 + c * .3, 3000, 1) * curve([(0, 1), (end * .7, .8), (end, 0)], 2.4, "smooth")[:, None], 0, v)
    lay(x, pan(low(scream(r, .8, 430), 2000, 1), .75), 1.52, -9); x = duck(x, 2.3, by=16, back=2); lay(x, low(blast(r, 2.2, 1.6, .3, 0, 42, .9, 2600), 2600), 2.3, 3); lay(x, stones(r, 1.2, 9, 520), 2.45, -13); lay(x, lev(gale(r, 3.2, 210, 640, .5), (0, 0), (1.0, .8), (1.8, 1), (3.2, 0)), 2.2, -7); return fin(cave(low(glue(x), 6500, 1), .34), 4.3, 1.3)
def bomb(r, seconds, big):
    """A bomb from orbit. The world does not know yet: hardly a wind. Something thin that tumbles as it falls whistles from .25, torn by the air, almost nothing. At 1.12 even that is gone. Then the ground jumps, and everything that was, is over; from 1.6 the rock itself gives way."""
    x = blank(seconds + 2); f = curve([(0, 2100), (.45, 1720), (.87, 900)], .87, "smooth") * (1 + .045 * drift(.87, 13, r) + .012 * drift(.87, 60, r)); lay(x, lev(gale(r, 1.12, 240, 420, 0), (0, .5), (.9, .6), (1.10, 0), (1.12, 0)), 0, -31)
    if big: lay(x, lev(low(crowd(r, 1.12, "murmur", 26), 900), (0, 1), (.8, .8), (1.10, 0), (1.12, 0)), 0, -29)
    g = np.linspace(0, .87, 400); at = lambda t: np.interp(t, g, f[::max(1, len(f) // 400)][:400]); line = shape(noise(.87, r, -1), lambda q, t: peak(q, at(t), .07) + .5 * peak(q, at(t) * 1.47, .10) + .22 * peak(q, at(t) * .52, .35) + .12 * peak(q, 2600, .8), 1024) * (curve([(0, 0), (.2, .12), (.80, 1), (.868, .9), (.87, 0)], .87) * (.30 + .70 * np.abs(drift(.87, 17, r))))[:, None]     # fins that tumble: it whistles, loses the note, finds it again
    line = echo(norm(line, -3), place(1.6, .5, .9, .04, "sky"), .5)[:n(.87)]; lay(x, line, .25, -20); x[n(1.12):] = 0; z = 3.0 + 1.0 * big
    lay(x, blast(r, seconds, z, .8, 0, 35, 1, 6000), 1.15, 0); lay(x, blast(r, 2.0, 1.1, .8, 0, 54, .4, 7500), 1.15, -1); lay(x, blast(r, 3.6, z * .7, .2, 0, 44, 1, 2600), 1.24, -5); lay(x, pan(np.tanh(2 * np.sin(phase(25 + 70 * np.exp(-time(3.4) / .55)))) * decay(3.4, 3.0, .012)), 1.16, -7)
    lay(x, rush(r, seconds, [(0, 170), (.8, 260), (2.4, 120), (seconds, 65)], [(0, 0), (.5, 1), (1.6, .7), (seconds * .8, 0)], 1.0, -4, .8, 6), 1.5, -5); lay(x, stones(r, 1.9 + big, 24, 210), 1.6, -5); lay(x, tear(r, 1.6, [(0, 24), (1.6, 7)], 60, .5, [(0, 0), (.2, 1), (1.6, 0)], 30, .7), 1.62, -10); return x
@sound("act_base_bomb", "map", loud=-14)
def act_base_bomb(r, k):
    """See bomb(). No triumph in it."""
    return fin(cave(glue(bomb(r, 5.0, 0), -14, 2.4, 1.6), .3), 5.2, 2.2)
@sound("act_base_bomb_city", "map", loud=-13)
def act_base_bomb_city(r, k):
    """The same on a city, of which one hears a murmur until 1.12, and never again. The land throws the blow back twice, and at the end only dust runs."""
    x = bomb(r, 6.4, 1)
    for at, v, top in ((2.05, -8, 1200), (2.95, -12, 800)): lay(x, low(blast(r, 3.0, 2.6, 0, 0, 38, 1, top * 1.3), top), at, v)
    lay(x, lev(rush(r, 3.4, [(0, 2400), (3.4, 1300)], [(0, 0), (1, 1), (3.4, 0)], .7, -2, .7, 16), (0, 1), (3.4, 1)), 2.6, -24); return fin(cave(glue(x, -14, 2.4, 1.7), .32), 6.3, 2.6)
MOTIF = (50, 53, 52, 45)     # D F E A: the song of the Rising
def rough(r, m, seconds, loud=.75):
    """A horn that was beaten out of a pipe: brass, a growl below it, and dirt."""
    f = hz(m); g = pan(low(saw(np.full(n(seconds), f / 2) * (1 + .004 * drift(seconds, 5, r)), r.random()), 900) * curve([(0, 0), (.03, 1), (seconds * .8, .8), (seconds, 0)], seconds)); return norm(drive(norm(brass(r, f, seconds, 5, .035, min(.35, seconds * .4), loud) + .28 * g * (.8 + .2 * np.sin(phase(np.full(n(seconds), 27.))))[:, None], -1), 2.4), -3)
def rising(r):
    """The gates of the hidden city grind open, more and more people stand behind them, and at .9 somebody begins the song. Both endings begin with this."""
    x = blank(7.0); lay(x, gate(r, 1.5, 1.4), 0, -2); lay(x, lev(mob(r, 5.4, "cheer", 34, 7, 3800), (0, .04), (.7, .22), (1.6, .62), (1.8, 1), (3.6, .9), (5.4, 0)), 0, -1)
    for i, at in enumerate((.30, .60, .90, 1.10, 1.30, 1.50)): lay(x, rockdrum(r, 60, 1), at, -7 + .8 * i)
    for i, m in enumerate(MOTIF): lay(x, rough(r, m, .24 if i < 3 else .30), .90 + .2 * i, -1)
    return x
@sound("act_base_rise_won", "map", loud=-16)
def act_base_rise_won(r, k):
    """At 1.7 it breaks out: the song again, twice as broad, with horns, voices and drums of thousands, into the light."""
    x = duck(rising(rng("rising")), 1.7, by=4, back=.5); lay(x, blast(r, 2.4, 1.3, .3, .2, 44, .8, 3000), 1.7, 0); lay(x, shout(r, 1.0, 135, "OA", 50, .05, .95, .3), 1.7, -2)
    for i, m in enumerate(MOTIF):
        at, d = 1.7 + .42 * i, (.44, .44, .44, 2.0)[i]
        for q, v in ((0, 1), (12, 0), (-12, -4), (7 if i != 2 else 8, -6)): lay(x, rough(r, m + q, d + .05, .8) if q <= 0 else brass(r, hz(m + q), d + .05, 5, .04, .3 if i < 3 else 1.2, .75), at + r.uniform(0, .012), v)
        lay(x, choir(r, hz(m + 12), d + .4, 9, "O", .08, .35 if i < 3 else 1.2, False, .7), at, -2); lay(x, rockdrum(r, 54, 1.3), at, 1); lay(x, rockdrum(r, 66, .8), at + .21, -6)
    lay(x, rockdrum(r, 50, 1.6), 3.38, 2); lay(x, mob(r, 1.9, "cheer", 26, 6, 5000) * curve([(0, 0), (.3, 1), (1.9, 0)], 1.9)[:, None], 3.1, -3); return fin(plain(mine(low(glue(x, -14, 2.2, 1.35), 7500, 1), .25), .35), 5.1, 1.7)
@sound("act_base_rise_lost", "map", loud=-18)
def act_base_rise_lost(r, k):
    """The same gates, the same song, but the square is held: volleys fall into the last notes, and at 1.8 everything breaks off. What is left is an echo, a fire, and one drum that has not understood it yet."""
    x = rising(rng("rising")); x = lev(duck(x, 1.24, 1.52, by=6, back=.25), (0, 1), (1.70, 1), (1.84, .02), (2.0, 0), (7, 0)); lay(x, volley(r, 13, .02), 1.24, 0); lay(x, volley(r, 15, .02), 1.52, 1); lay(x, blast(r, 2.0, 1.4, .7, .4, 46, .8, 5200), 1.8, 5); lay(x, volley(r, 12, .03), 1.86, -3)
    lay(x, pan(low(scream(r, .7, 460), 2200, 1), -.5), 1.95, -9); lay(x, rockdrum(r, 60, .6), 2.32, -8); lay(x, rockdrum(r, 60, .4), 2.80, -13); lay(x, lev(high(fire(r, 2.2, .5), 60), (0, 0), (.5, 1), (2.2, 0)), 1.9, -14); return fin(plain(mine(low(glue(x), 7000, 1), .3), .4), 4.1, 1.3)
def drop(r, tone=900): d = r.uniform(.02, .045); f = tone * 2 ** r.uniform(-.5, .8); t = time(.25); return pan((np.sin(2 * np.pi * (f * t + f * r.uniform(2, 5) * t * t)) * np.exp(-t / d) * np.minimum(1, t / .0015)).astype(np.float32) + .15 * band(noise(.25, r, 0, False), 1500, 6000) * decay(.25, .015, .0005))
def whisper(r, seconds, pace=5.0):
    """Words that are all breath: the mouth moves, the voice is silent."""
    seconds = float(seconds); m = int(seconds * pace) + 2; at = np.cumsum(r.uniform(.6, 1.4, m)) / pace; forms = [VOWELS[v] for v in r.choice(list("aeiou@"), m)]; e = np.full(n(seconds), .04); t = time(seconds)
    for a in at: e = e + np.exp(-((t - a) / r.uniform(.03, .06)) ** 2) * r.uniform(.4, 1) * (r.random() > .15)
    x = shape(noise(seconds, r, -.5, False), lambda f, u: sum(a * peak(f, np.interp(u, at, [v[i] * 1.05 for v in forms]), w) for i, a, w in ((0, .5, .3), (1, 1, .2), (2, .8, .2))) + .35 * peak(f, 5200, .4), 1024); return pan(norm(x * e, -4))
@sound("act_base_terms", "map", loud=-30)
def act_base_terms(r, k):
    """Almost nothing: a large cave, single drops, somebody whispers and somebody answers, and then very many feet that try not to be heard, and go away."""
    x = blank(5.0); lay(x, rush(r, 4.4, [(0, 150), (2, 210), (4.4, 130)], [(0, .6), (2, 1), (4.4, 0)], .8, -4, .3, 3), 0, -13)
    for at, s, v in ((0, -.3, -4), (.71, .6, -8), (1.33, -.7, -5), (2.2, .2, -9), (2.74, -.5, -10)): lay(x, pan(drop(r), s), at, v)
    lay(x, pan(whisper(r, .75, 5.5), -.35), .14, -1); lay(x, pan(whisper(r, .6, 6), .4), .98, -4); feet = strew(blank(3.2), r, lambda q: low(foot(q, .15), 1500, 1), 70, 0, 2.6, (-16, 0), .8, (500, 2200), 9); lay(x, lev(feet, (0, .2), (.6, 1), (1.4, .5), (2.7, .05), (3.2, 0)), 1.05, -4); return fin(cave(x, .5), 3.7, 1.2)

# ---------------------------------------------------------------- docks, a Triumph, the Guard

LAMPS = (69, 74, 76, 77, 81, 84, 86)     # seven of them, .15 s apart, from .15 to 1.05
def lock(r, f=88):
    """A lock as large as a house lets go: iron, weight, and the steam that held it."""
    x = blank(1.4); lay(x, metal(r, f, 1.0, 30, .45, .4, .5), 0, 0); lay(x, drum(r, 54, .6, .6, .6, 1, .6), 0, 0); lay(x, metal(r, f * 3.3, .4, 18, .6, .5, .4), .035, -7); lay(x, rush(r, .9, [(0, 3600), (.9, 1500)], [(0, 0), (.04, 1), (.9, 0)], .9, -1, .3, 30), .05, -14); return x
def docks(r):
    """The docks of Phobos open: seven lamps, each with its own clear tone, three locks, and ships that come gliding in."""
    x = blank(4.6)
    for i, m in enumerate(LAMPS): at = .15 + .15 * i; s = -.75 + .25 * i; lay(x, pan(glass(r, hz(m), 1.1, .6).mean(1) + .5 * partials(hz(m), [1, .25, .3, .05], 1.1) * decay(1.1, .6, .003), s), at, -6 + .5 * i); lay(x, norm(low(noise(.012, r, 0), 3000) * decay(.012, .008, .0003)[:, None]), at, -20)
    for at, f, v in ((0, 82, -4), (.55, 91, -3), (1.12, 76, 0)): lay(x, lock(r, f), at, v)
    lay(x, lev(gate(r, 1.2, .8), (0, .5), (1.2, .5), (2.7, 0)), 1.14, -10); lay(x, flyby(r, 3.0, 1.0, 1, 1.9, 92, .4, 250, .3, .2), .75, -5); lay(x, flyby(r, 2.6, 1.1, -1, 2.4, 118, .4, 310, .3, .2), 1.05, -8); lay(x, lev(engine(r, 3.0, 55, .4, .25, curve([(0, 1.2), (2, .85), (3, .8)], 3.0)), (0, 0), (1.1, 1), (3, 0)), .8, -7); return x
@sound("act_docks_open", "map", loud=-21)
def act_docks_open(r, k):
    """See docks()."""
    return fin(hull(low(glue(docks(rng("docks"))), 7500, 1), .2, 7000, .4), 3.1, 1.0)
@sound("act_docks_toll", "map", loud=-21)
def act_docks_toll(r, k):
    """The same, and at 2.2 a coin is laid on iron: it turns, faster and faster, and lies."""
    x = docks(rng("docks")); x = lev(x, (0, 1), (1.7, 1), (2.2, .45), (4.6, .3)); t = 0.0; one = norm(struck([(3150, .5, 1), (5230, .35, .8), (7900, .22, .5), (9400, .15, .3), (1480, .1, .4)], .6, r, .0003, .3), -3); gap = .095
    lay(x, one, 2.2, 0); lay(x, metal(r, 330, .4, 14, .4, .5, .3), 2.2, -9)
    while gap > .012: t += gap; lay(x, speed(one, 1 + .02 * r.random()), 2.32 + t, -7 - 14 * t); gap *= .84
    return fin(hull(low(glue(x), 9000, 1), .2, 8000, .35), 3.1, .7)
def klaxon(r, seconds, f=233.1):
    """An alarm horn at the end of a hall of iron: two tones, B flat and E flat, that hurt each other."""
    seconds = float(seconds); v = curve([(0, .82), (.07, 1), (seconds - .08, 1), (seconds, .9)], seconds); x = drive(pan(pulse(f * v, .28) + .8 * pulse(f * 1.334 * v, .3)), 3); x = band(x, 190, 3300, 1); x = bell(bell(x, 640, 6, 1.2), 1500, 5, 1.5); return norm(x * curve([(0, 0), (.02, 1), (seconds - .05, 1), (seconds, 0)], seconds)[:, None], -3)
@sound("act_docks_closed", "map", loud=-20)
def act_docks_closed(r, k):
    """The docks close: a horn, seven bolts that fall one after another from .15 to 1.05, ships that brake hard at .95, stand for a moment, and leave."""
    x = blank(4.6); lay(x, klaxon(r, .55), 0, 2); lay(x, klaxon(r, .55), .75, -1)
    for i in range(7): lay(x, pan(metal(r, 128 - 6 * i, .5, 26, .5, .5, .3), -.75 + .25 * i), .15 + .15 * i, -1); lay(x, pan(drum(r, 60, .35, .6, .6, 1, .7), -.75 + .25 * i), .15 + .15 * i, -1 + (i == 6) * 3)
    lay(x, rush(r, 1.0, [(0, 300), (.2, 1200), (1, 260)], [(0, 0), (.16, 1), (1, 0)], 1.0, -3, .6, 30), .80, -2); lay(x, lev(engine(r, 3.4, 58, .7, .6, curve([(0, 1.0), (.9, 1.08), (1.3, .6), (1.9, .8), (3.4, 1.3)], 3.4, "smooth")), (0, .3), (.95, 1), (1.4, .4), (2.0, .7), (3.3, 0)), 0, -5); lay(x, flyby(r, 2.4, .6, -1, 2.6, 130, .5, 330, .5, .35), 1.3, -5); return fin(hull(low(glue(x), 6500, 1), .25, 5200, .42), 3.1, 1.0)
def hoof(r): f = r.uniform(420, 640); return norm(pan(struck([(f, .035, 1), (f * 1.9, .025, .8), (f * 3.1, .016, .5), (165, .05, .7), (88, .06, .5)], .12, r, .0005).mean(1) + 1.6 * band(noise(.12, r, -1, False), 500, 4200) * decay(.12, .022, .0004)), -3)
def horses(r, seconds, gap=.242):
    """Four horses side by side at a walk on stone."""
    x = blank(seconds + .3); feet = [hoof(r) for _ in range(8)]; t = 0.0
    while t < seconds:
        for i in range(4): put(x, pan(feet[r.integers(8)], r.uniform(-.4, .4)), max(0, t + r.normal(0, .017) + .011 * i), r.uniform(-9, 0))
        t += gap * r.uniform(.97, 1.03)
    return x
def trumpets(r, notes, off=0.0):
    """Trumpets of a parade, a long way down the avenue. notes: (time, length, pitch)."""
    x = blank(max(a + d for a, d, _ in notes) + .5)
    for a, d, m in notes:
        for q, v in ((0, 0), (-5, -4), (-12, -6)): lay(x, brass(r, hz(m + q) * (1 + off * r.uniform(-1, 1)), d, 3, .022, min(.12, d * .3), .85), a + r.uniform(0, .012), v)
    return x
CALL = ((.10, .13, 69), (.25, .13, 69), (.40, .13, 69), (.55, .42, 74), (1.00, .20, 72), (1.22, .20, 74), (1.45, 1.3, 77))
@sound("act_triumph", "map", loud=-20)
def act_triumph(r, k):
    """A Triumph on the other side of the world: people without number, trumpets over them, and four horses that walk in the middle of it as if nothing were the matter."""
    x = blank(4.6); lay(x, lev(mob(r, 4.0, "cheer", 40, 6, 3600), (0, .55), (.5, .6), (1.3, .65), (1.75, 1), (2.6, .85), (4, 0)), 0, -3); lay(x, low(trumpets(r, CALL), 4200, 1), 0, 3); lay(x, lev(horses(r, 3.0), (0, 1), (2.4, .8), (3.3, 0)), 0, -5)
    for at in (.55, 1.0, 1.45, 1.9, 2.35): lay(x, drum(r, 78, .7, .5, .3, 1, .3), at, -6)
    lay(x, clapping(r, 3.0, 50), .2, -15); return fin(plain(low(glue(x), 5200, 1), .5), 3.5, 1.1)
def chains(r, seconds, dense=16):
    """Iron links over stone: they clink in bundles, and drag in between."""
    seconds = float(seconds); x = blank(seconds + .3); links = [metal(r, r.uniform(900, 2300), .13, 9, .65, .35, .3) for _ in range(9)]; t = 0.0
    while t < seconds:
        for j in range(r.integers(2, 6)): put(x, pan(links[r.integers(9)].mean(1), r.uniform(-.6, .6)), t + j * r.uniform(.014, .034), r.uniform(-16, -2))
        t += r.exponential(4 / dense) + .05
    drag = shape(noise(seconds, r, -1), lambda f, u: peak(f, 1500, .5) + .6 * peak(f, 420, .5)) * np.clip(drift(seconds, 6, r), 0, 1)[:, None]; return norm(put(x, norm(drag, -14)), -3)
@sound("act_triumph_chains", "map", loud=-20)
def act_triumph_chains(r, k):
    """The same parade, but behind the horses go people in irons. The trumpets play as always; the crowd does not quite know."""
    x = blank(4.6); lay(x, lev(mob(r, 4.0, "cheer", 9, 4, 3200), (0, .6), (.8, 1), (1.6, .6), (2.4, .8), (4, 0)), 0, -5); lay(x, lev(mob(r, 4.0, "murmur", 26, 4, 2600), (0, .8), (1.5, 1), (4, 0)), 0, -7); lay(x, low(trumpets(r, tuple((a, d, m - 5) for a, d, m in CALL)), 3200, 1), 0, 1)
    for i, at in enumerate((0, .52, 1.06, 1.57, 2.1, 2.62)): lay(x, lev(chains(r, .42, 40), (0, 1), (.2, .8), (.42, .1)), at, -1 - (i % 2) * 3); lay(x, boots(r, .1, 1, 9, .05, .35), at + .04, -4)
    lay(x, lev(horses(r, 3.0), (0, 1), (3.2, 0)), 0, -10); return fin(plain(low(glue(x), 5600, 1), .42), 3.5, 1.1)
@sound("act_triumph_failed", "map", loud=-18)
def act_triumph_failed(r, k):
    """It ends in blood: one dry shot from a roof just before, at 1.05 the explosion, the trumpets fall out of the air, and then people scream and run."""
    q = rng("parade"); x = blank(5.0); lay(x, mob(q, 1.4, "cheer", 34, 6, 3600), 0, -4); lay(x, low(trumpets(q, CALL[:5]), 3600, 1), 0, -2); lay(x, horses(q, 1.2), 0, -7); x = lev(x, (0, .8), (.97, 1), (1.12, .08), (1.4, 0), (5, 0)); lay(x, bolt(r, 900, .2), .955, 2); lay(x, blast(r, 2.8, 1.7, .9, .5, 44, .9, 7000), 1.05, 6)
    lay(x, low(brass(r, hz(curve([(0, 72), (.35, 66)], .4)), .4, 3, .01, .2, .8), 3000, 1), 1.06, -8)
    for at, f, s, w in ((1.34, 640, -.5, 1), (1.62, 520, .6, 1), (1.83, 380, .1, 0), (2.12, 700, -.8, 1), (2.45, 560, .4, 1)): lay(x, pan(low(scream(r, r.uniform(.6, .9), f, bool(w)), 3200, 1), s), at, -5)
    lay(x, lev(mob(r, 2.8, "wail", 24, 6, 3200), (0, 0), (.35, 1), (1.4, .8), (2.8, 0)), 1.2, -4); lay(x, lev(high(runners(r, 2.4, 60, .8), 110), (0, 0), (.4, 1), (2.4, .1)), 1.25, -5); return fin(street(plain(low(glue(x), 7000, 1), .3), .25), 3.7, 1.3)
@sound("act_guard", "map", loud=-21)
def act_guard(r, k):
    """The Praetorian Guard changes sides. Nobody speaks. Cloth, one breath, then at .7 sixty boots turn in one step, at 1.0 the shafts of the halberds meet the marble, and a chord opens as dark as their cloaks."""
    x = blank(4.4); lay(x, rush(r, .8, [(0, 180), (.8, 260)], [(0, .7), (.3, 1), (.8, .3)], .8, -4, .2, 4), 0, -20); lay(x, rush(r, .34, [(0, 900), (.2, 2100), (.34, 1200)], [(0, 0), (.24, 1), (.34, 0)], .8, -2, .6, 40), .38, -13); lay(x, boots(r, .05, 1, 60, .009, .9), .7, 0); lay(x, drum(r, 62, .5, .5, .4), .7, -6)
    halb = blank(1.0)
    for _ in range(26): lay(halb, pan(struck([(q * r.uniform(.95, 1.05), .06, a) for q, a in ((230, 1), (520, .8), (960, .6), (1900, .5), (3300, .3))], .1, r, .0003).mean(1), r.uniform(-.9, .9)), abs(r.normal(0, .009)), r.uniform(-10, 0)); lay(halb, pan(metal(r, r.uniform(700, 1700), .5, 12, .7, .3, .2).mean(1), r.uniform(-.9, .9)), abs(r.normal(0, .010)), r.uniform(-24, -12))
    lay(x, halb, 1.0, 2); lay(x, drum(r, 55, 1.0, .5, .5), 1.0, -2); lay(x, chord(r, (38, 45, 52, 53, 57), 2.6, -1, 0, -2, .35, 1.6, .2, "u"), 1.02, -4); lay(x, chord(r, (38, 50), 2.4, None, 0, None, .5, 1.5, .1), 1.05, -6); return fin(marble(low(glue(x), 6500, 1), .5), 3.1, 1.2)

# ---------------------------------------------------------------- the public screens: everything comes out of loudspeakers as high as houses, over a street

def static(r, seconds, torn=30):
    """A broadcast tears: noise that is chopped to pieces, each piece in another place of the spectrum."""
    seconds = float(seconds); x = blank(seconds); at = 0.0
    while at < seconds: d = min(r.uniform(.008, .045), seconds - at + .002); f = 700 * 2 ** r.uniform(-.6, 2.4); c = band(noise(max(d, .004), r, 0), f * .5, f * 2, 1); put(x, c * r.uniform(.3, 1) / max(1e-6, np.abs(c).max()) * np.array([r.uniform(.5, 1), r.uniform(.5, 1)], np.float32), at); at += d * r.uniform(.7, 1.2)
    lay(x, drive(pan(low(saw(np.full(n(seconds), 50.) * (1 + .3 * drift(seconds, torn, r))), 2400)), 2), 0, loudest(x, .1) - 7); return norm(x, -3) * .5
def screens(r):
    """The picture of the Society stands over the street, with its hum and a cold clear fifth, and at .55 it tears."""
    x = blank(3.6); lay(x, lev(hum(r, .62, 100, (.6, 1, .5, .6, .3, .35, .2)), (0, 1), (.55, 1), (.62, 0)), 0, -14); lay(x, lev(chord(r, (62, 69), .9, -2, None, 0, .02, .3, .3, "u"), (0, .8), (.52, 1), (.6, 0)), 0, -9); lay(x, static(r, .24), .55, -3); return x
def loud_street(x, wet=.3, top=6500):
    """Loudspeakers over a street: they have no depth and no air, and the houses answer."""
    y = bell(band(x, 170, top, 1), 1300, 3, .8); z = np.pad(y, ((0, n(.6)), (0, 0))); put(z, low(y[:, ::-1], 2200, 1), .118, -11); put(z, low(y, 1400, 1), .231, -16); return street(z, wet)
def chime(r, x, at, notes, gap=.085, v=0.0):
    """Advertising: sweet, round, quite without a care."""
    for i, m in enumerate(notes): lay(x, pan(glass(r, hz(m), 1.2, .7).mean(1) + .6 * partials(hz(m), [1, .35, .12], 1.2) * decay(1.2, .9, .006), -.4 + .8 * i / max(1, len(notes) - 1)), at + gap * i, v)
@sound("act_screens_buy", "map", loud=-23)
def act_screens_buy(r, k):
    """The pyramid tears at .55, and at .75 stands something to buy: F A C F in glass on a soft cushion."""
    x = screens(rng("screens")); chime(r, x, .75, (65, 69, 72, 77, 81), .09, 1); lay(x, chord(r, (53, 57, 60, 67), 1.4, -2, None, -3, .12, .8, .6), .75, -4); lay(x, open_(rush(r, .9, [(0, 2500), (.9, 6500)], [(0, 0), (.4, 1), (.9, 0)], .5, -1, .5, 30), (0, .4), (.9, 1.3)), .78, -17); return fin(loud_street(low(x, 7000, 1), .3), 2.5, .8)
def bent(r, lost):
    """A story is bent like a tape under a thumb: a proud chord of the Society, that sinks after the tear, turns at .8, and climbs until it sounds as if it had always stood there."""
    tape = chord(r, (57, 62, 69), 5.0, 0, -2, None, .05, .5, .5); chime(r, tape, 0, (69, 74, 81), .02, -6); p = [(0, 0), (.04, -1), (.25, -11), (.55, -3), (.95, 5), (1.4, 5)] if not lost else [(0, 0), (.04, -1), (.25, -11), (.52, -3), (.80, 4.7), (.86, 5), (1.10, -6), (1.7, -24)]; long = p[-1][0]; k = 2 ** ((curve(p, long, "smooth") + .22 * drift(long, 11, r)) / 12); return fade(speed(tape, k), .01, .3)
@sound("act_screens_bend", "map", loud=-23)
def act_screens_bend(r, k):
    """The story is bent and fits: down to .8, up, and a polite little bell confirms it."""
    x = screens(rng("screens")); lay(x, bent(r, False), .55, 1); chime(r, x, 1.52, (74, 81), .07, -3); return fin(loud_street(low(x, 6000, 1), .3), 2.5, .8)
def laugh(r, seconds=.9, pitch=150, lady=False, pace=6.0, effort=.5):
    """Somebody laughs, out of the chest, not kindly."""
    x = np.zeros(n(seconds + .2), np.float32); t, i = 0.0, 0
    while t < seconds: d = 1 / pace * r.uniform(.6, .85); p = pitch * (1.12 - .22 * t / seconds) * r.uniform(.94, 1.08); v = voice(r, p * curve([(0, 1.12), (d, .86)], d), [(0, "a"), (d, "@")], d, lady, effort, .5) * curve([(0, 0), (.018, 1), (d * .5, .6), (d, 0)], d); a = n(t); x[a:a + len(v)] += v[:len(x) - a] * (1 - .55 * t / seconds); t += 1 / pace * r.uniform(.9, 1.12)
    return x
@sound("act_screens_bend_lost", "map", loud=-23)
def act_screens_bend_lost(r, k):
    """The same, but it does not hold: at 1.4 the tone loses its footing and slides away, and down in the street a man laughs, then two."""
    x = screens(rng("screens")); lay(x, bent(r, True), .55, 1); x = loud_street(low(x, 6000, 1), .3); y = blank(3.6); lay(y, pan(laugh(r, .85, 138), -.35), 1.52, 0); lay(y, pan(laugh(r, .6, 196, False, 6.8), .5), 1.86, -6); y = street(low(y, 3400, 1), .55); return fin(put(x, y * float(db(loudest(x, .1) - loudest(y, .1) - 1)), 0), 2.7, .6)
@sound("act_screens_black", "map", loud=-23)
def act_screens_black(r, k):
    """The tear, a tube that falls in on itself, one dull click at .75, and all at once one hears how loud the hum was, because it is gone."""
    x = screens(rng("screens")); lay(x, lev(hum(r, .20, 100, (.6, 1, .5, .6, .3, .35, .2)), (0, 1), (.19, 1), (.2, 0)), .55, -8); f = curve([(0, 5200), (.05, 2600), (.17, 260)], .17, "exp"); lay(x, pan(np.sin(phase(f)) * curve([(0, .1), (.12, 1), (.17, 0)], .17) * (1 + .5 * drift(.17, 60, r))), .62, -13)
    y = blank(1.6); lay(y, drum(r, 82, .4, .5, .8, 1, .9), 0, 0); lay(y, struck([(340, .06, 1), (790, .04, .7), (1630, .03, .5)], .1, r, .0004), 0, -3); lay(y, low(metal(r, 150, .5, 18, .2, .6, .3), 900), .003, -9); x = loud_street(low(x, 7000, 1), .3); x[n(.785):] *= db(-9); v = loudest(x, .1); lay(x, street(y, .45), .75, v + 1); return fin(x, 2.0, .5)
def stolen(r):
    """The Rising breaks in at .75: D F E A out of beaten pipes, with somebody striking the rock."""
    x = screens(rng("screens")); lay(x, static(r, 1.2, 14), .70, -11)
    for i, m in enumerate(MOTIF): d = .22 if i < 3 else 1.0; lay(x, rough(r, m + 12, d, .85), .75 + .2 * i, 0); lay(x, rough(r, m, d, .7), .75 + .2 * i, -3); lay(x, rockdrum(r, 84, .5), .75 + .2 * i, (-1, -6, -4, 0)[i])
    lay(x, shout(r, .7, 140, "OA", 26, .05, .9, .3), 1.35, -5); return x
@sound("act_screens_steal", "map", loud=-22)
def act_screens_steal(r, k):
    """See stolen(). It stays, and people in the street answer."""
    return fin(loud_street(drive(norm(stolen(rng("stolen")), -1), 1.6), .32), 2.7, .9)
@sound("act_screens_steal_lost", "map", loud=-23)
def act_screens_steal_lost(r, k):
    """The same, until 1.15: somebody has found the switch. The hum of the Society is back, as if nothing had been."""
    x = stolen(rng("stolen")); x[n(1.15):] = 0; x = fade(x[:n(1.15)], 0, .004); x = np.pad(x, ((0, n(1.4)), (0, 0))); y = drive(norm(x, -1), 1.6); lay(y, lev(hum(r, .7, 100, (.6, 1, .5, .6, .3, .35, .2)), (0, 0), (.05, 1), (.4, .6), (.7, 0)), 1.19, loudest(y, .1) - 15); y = loud_street(y, .28); lay(y, street(put(drum(r, 88, .3, .6, .7, 1, .9), struck([(410, .05, 1), (980, .04, .7), (2100, .02, .5)], .1, r, .0004), 0, 0), .35), 1.15, loudest(y, .1) - 2); return fin(y, 2.0, .6)

# ---------------------------------------------------------------- cruel means in a mine

def cough(r, lady=False, wet=.5):
    """Two blows of air out of a sick chest."""
    x = np.zeros(n(.75), np.float32); t = 0.0
    for i in range(r.integers(2, 4)): d = r.uniform(.13, .20); v = voice(r, (190 if lady else 118) * curve([(0, 1.35), (d, .72)], d) * (1 + .10 * drift(d, 70, r)), [(0, "@"), (d * .5, "a"), (d, "@")], d, lady, .75, .9) * curve([(0, 0), (.007, 1), (d * .45, .45), (d, 0)], d); b = band(noise(d, r, -.5, False), 450, 3600, 1) * decay(d, .11, .002) * (1 + wet * drift(d, 60, r)); a = n(t); x[a:a + len(v)] += (v * .7 + norm(b, -5))[:len(x) - a] * (1 - .22 * i); t += d + r.uniform(.05, .12)
    return norm(x, -3)
def lamps(r):
    """A gallery at night: drops, a drill far away that somebody stops, and then the lamps go out one after another from .54 to 1.46, each taking a bit of the hum with it. At .85 something heavy closes below."""
    x = blank(4.4); bed = hum(r, 1.6, 100, (.8, 1, .6, .7, .4, .4, .2, .2)); steps = np.ones(n(1.6)); marks = [.54 + .115 * i + r.uniform(-.012, .012) * (0 < i < 8) for i in range(9)]
    for at in marks: steps[n(at):] *= .74
    lay(x, stereo(fade(bed * ndimage.uniform_filter1d(steps, n(.006)), 0, .08)), 0, -13); lay(x, low(lev(drill(r, 1.1, [(0, 23), (.6, 21), (1.1, 6)]), (0, 1), (.5, .8), (1.1, 0)), 900, 1), 0, -11)
    for i, at in enumerate(marks): c = struck([(1450 * r.uniform(.9, 1.1), .022, 1), (3300, .014, .5), (520, .035, .8)], .06, r, .0003); near = 1 - i / 11; lay(x, low(pan(put(stereo(c), glass(r, 2600 * r.uniform(.9, 1.1), .12, .1), .003, -15), -.8 + .2 * i), 1500 + 5000 * near, 1), at, -3 - 6 * (1 - near))
    for at, s in ((.0, .3), (.31, -.5), (1.12, .6), (1.93, -.2), (2.6, .4)): lay(x, pan(drop(r), s), at, -11)
    lay(x, drum(r, 60, 1.4, .3, .7, 1, .1), .85, 0); lay(x, blast(r, 1.8, 1.4, 0, 0, 42, .9, 700), .85, -3); return x
@sound("act_mines_plague", "map", loud=-23)
def act_mines_plague(r, k):
    """Sickness: three people cough in the dark, each farther away, and a bell tolls for the first."""
    x = lamps(rng("lamps"))
    for at, s, w, top, v in ((1.10, -.4, 0, 4200, 0), (1.62, .6, 1, 2600, -4), (2.05, .0, 0, 1700, -8)): lay(x, low(pan(cough(r, bool(w)), s), top, 1), at, v)
    for at, v in ((1.30, -3), (2.35, -8)): lay(x, low(bell_tone(r, 220, 2.4, 1), 1800, 1), at, v - 2)
    return fin(mine(cave(x, .25), .35), 3.1, 1.1)
def rattle(r, seconds, pace=(52, 38)):
    """The tail of a pit viper: dry husks, so fast that they nearly become a tone."""
    seconds = float(seconds); f = curve([(0, pace[0]), (seconds, pace[1])], seconds) * (1 + .10 * drift(seconds, 12, r)); hits = np.nonzero(np.diff(np.floor(np.cumsum(f) / SR)) > 0)[0]; x = np.zeros((n(seconds), 1), np.float32); x[hits, 0] = r.uniform(.35, 1, len(hits)); husk = struck([(2700, .010, 1), (4300, .008, .8), (6100, .006, .5), (1600, .012, .5)], .03, r, .0002, .4) + band(noise(.03, r, 0), 1800, 7500) * decay(.03, .010, .0002)[:, None] * 2; return norm(signal.oaconvolve(x, husk, axes=0)[:n(seconds)] * curve([(0, 0), (.08, 1), (seconds * .75, .8), (seconds, 0)], seconds)[:, None], -3)
def hissing(r, seconds, tone=4200, wide=.6):
    """Air through a narrow place. It is never even: it leans forward and draws back."""
    seconds = float(seconds); g = np.linspace(0, seconds, 200); d = drift(seconds, 3.5, r)[::max(1, n(seconds) // 200)][:200]; return norm(shape(noise(seconds, r, 0), lambda f, t: peak(f, tone * (1 + .22 * np.interp(t, g[:len(d)], d)), wide) + .25 * peak(f, tone * .37, .5), 1024) * (.72 + .28 * drift(seconds, 7, r))[:, None], -3)
@sound("act_mines_vipers", "map", loud=-23)
def act_mines_vipers(r, k):
    """Pit vipers: in the dark one rattle starts, then another behind it, and a long hiss comes nearer along the wall."""
    x = lamps(rng("lamps"))
    for at, d, s, v in ((.98, .85, -.55, -2), (1.38, 1.0, .6, -5), (1.95, .6, .05, 0)): lay(x, pan(rattle(r, d, (r.uniform(44, 56), r.uniform(34, 42))), s), at, v - 2)
    for at, d, s, v in ((1.12, .8, .4, -5), (1.72, 1.05, -.3, -1)): lay(x, pan(lev(hissing(r, d), (0, 0), (d * .6, 1), (d, 0)), s), at, v - 2)
    return fin(mine(low(x, 8500, 1), .42), 3.1, .9)
@sound("act_mines_gas", "map", loud=-23)
def act_mines_gas(r, k):
    """Gas: a valve far down is opened, it hisses for a long time out of every crack, a vent claps shut at 2.05, and then it is still. That is the worst of the three."""
    x = lamps(rng("lamps")); lay(x, tear(r, .3, [(0, 40), (.3, 90)], 420, .3, None, 12, .2), .60, -12); lay(x, lev(hissing(r, 1.45, 2600, 1.0), (0, 0), (.25, .6), (1.0, 1), (1.36, .7), (1.45, 0)), .66, -2); lay(x, lev(rush(r, 1.45, [(0, 300), (1.0, 520), (1.45, 200)], [(0, 0), (.8, 1), (1.45, 0)], .8, -3, .4, 12), (0, 1), (1.45, 1)), .66, -7)
    lay(x, metal(r, 165, .7, 22, .4, .5, .3), 2.05, -3); lay(x, drum(r, 70, .4, .5, .6), 2.05, -4); lay(x, pan(drop(r), -.4), 2.62, -14); return fin(mine(x, .42), 3.1, .8)

# ---------------------------------------------------------------- guests, the ice, oaths, wars

def yacht(r, seconds, near, pitch=146.8, grace=1.0, side=1):
    """An elegant engine: almost a chord, D and A, and the air it parts."""
    seconds = float(seconds); t = time(seconds); u = (t - near) * 1.9; d = np.sqrt(1 + u * u); bend = 1 / (1 + .10 * u / d); y = sum(a * partials(pitch * q * bend * (1 + e), [1, .5, .3, .18, .1, .06], seconds, r, .35) for q, a in ((1, 1), (1.5, .6), (2, .35)) for e in (-.0025, .0025)); return norm(pan((low(y.astype(np.float32), 2600, 1) * .7 * grace) * d ** -1.1, side * .8 * u / d), -3) + .8 * flyby(r, seconds, near, side, 1.9, pitch * 2, .1, 420, .22, .10)
def door(r, seconds=.9):
    """A door of wood and bronze, as high as a room, falls softly into its frame."""
    x = blank(seconds); lay(x, drum(r, 68, .6, .35, .4, 1, .7), 0, 0); lay(x, struck([(145, .16, 1), (236, .12, .8), (410, .08, .5), (690, .05, .35), (1180, .03, .2)], .4, r, .0008), 0, -2); lay(x, metal(r, 520, .35, 12, .4, .4, .3), .038, -12); lay(x, rush(r, .3, [(0, 260), (.3, 120)], [(0, .2), (.05, 1), (.3, 0)], .8, -4), 0, -10); return x
@sound("act_guest_sent", "map", loud=-24)
def act_guest_sent(r, k):
    """A hostage is sent: a ship too beautiful for its errand passes, at 1.6 a door falls into its frame, and a chord stands beside it, correct and without warmth."""
    x = blank(4.2); lay(x, lev(yacht(r, 2.2, .85), (0, .5), (.3, 1), (1.6, .6), (2.2, 0)), 0, -3); lay(x, door(r), 1.6, 1); lay(x, chord(r, (38, 50, 57, 62, 64), 1.6, 0, -5, None, .05, 1.0, .35), 1.64, -3); return fin(marble(low(glue(x), 7000, 1), .38), 2.9, .9)
@sound("act_guest_home", "map", loud=-24)
def act_guest_home(r, k):
    """The guest comes home: the same ship from the other side, the same door, but behind it is F, with horns and a soft voice."""
    x = blank(4.2); lay(x, lev(yacht(r, 2.2, 1.0, 174.6, 1.2, -1), (0, .5), (.4, 1), (1.6, .6), (2.2, 0)), 0, -3); lay(x, door(r), 1.6, -1); lay(x, chord(r, (41, 48, 57, 60, 65), 1.7, 0, -3, -4, .16, 1.1, .45), 1.58, -1); lay(x, strings(r, hz(69), 1.3, 6, .35, .9, .5), 1.85, -9); return fin(marble(low(glue(x), 7000, 1), .38), 2.9, .9)
@sound("act_guest_fled", "map", loud=-21)
def act_guest_fled(r, k):
    """The guest flees: a small engine with everything it has, a siren that wakes up too late, and searchlights that strike one after another and hum."""
    x = blank(3.8); y = flyby(r, 2.4, .50, 1, 3.4, 215, 1.3, 520, .5, .33); lay(x, y * (.75 + .25 * np.sign(np.sin(phase(np.full(len(y), 37.) * (1 + .1 * drift(len(y) / SR, 6, r))))))[:, None], 0, 0); lay(x, lev(engine(r, 2.2, 78, .6, .8, curve([(0, 1.1), (.5, 1.05), (.8, .9), (2.2, .85)], 2.2)), (0, .7), (.5, 1), (1.2, .3), (2.2, 0)), 0, -6)
    a = 1.9; f = curve([(0, 300), (.45, 622), (.95, 622), (1.25, 466), (1.55, 622), (a, 440)], a, "exp"); lay(x, low(lev(drive(pan(pulse(f, .4)), 2), (0, 0), (.3, .7), (1.4, 1), (a, 0)), 2100, 1), .42, -6)
    for i, at in enumerate((.18, .47, .81, 1.12)): s = (-.7, .6, -.2, .8)[i]; lay(x, pan(tool(r)[:n(.12)], s), at, -4 - i); lay(x, pan(drum(r, 90, .3, .5, .6, 1, .6), s), at, -5 - i); lay(x, pan(lev(hum(r, 1.5, 100 + .7 * i, (.7, 1, .4, .8, .3, .5)), (0, 0), (.04, 1), (1.0, .8), (1.5, 0)), s), at, -14)
    return fin(street(plain(low(glue(x), 7000, 1), .3), .25), 2.7, 1.0)
def clink(r): return norm(put(glass(r, r.uniform(1500, 2900), .5, .15), glass(r, r.uniform(1700, 3100), .3, .15), .004, -5), -3)     # two glasses touch
@sound("act_guest_killed", "map", loud=-20)
def act_guest_killed(r, k):
    """At the table: talk, glasses, somebody is amused. At .80 a blade, short and dry; a chair goes over, one glass rolls. Nobody says anything after that."""
    x = blank(3.8); talk_ = crowd(r, 1.2, "murmur", 9, .8) + .8 * crowd(r, 1.2, "murmur", 3, .6); lay(x, lev(low(talk_, 4200, 1), (0, .8), (.6, 1), (.80, .95), (.84, 0), (1.2, 0)), 0, -5); lay(x, pan(laugh(r, .42, 205, True, 6.5, .3), .5), .24, -10)
    for at, s, v in ((.03, -.4, -7), (.19, .5, -11), (.46, -.1, -8), (.66, .7, -12)): lay(x, pan(clink(r), s), at, v)
    lay(x, razor(r, .16), .72, -5); lay(x, band(noise(.10, r, -1), 380, 4200) * decay(.10, .055, .0004)[:, None], .80, 3); lay(x, drum(r, 82, .3, .6, .9, 1, .3), .80, 1); lay(x, metal(r, 1250, .6, 16, .8, .3, .2), .80, -9); lay(x, pan(tear(r, .16, [(0, 90), (.16, 45)], 310, .1, None, 12, .12), .2), .90, -9)
    for at, f, v in ((1.06, 190, 1), (1.17, 260, -5), (1.25, 230, -10)): lay(x, struck([(f, .10, 1), (f * 2.2, .07, .8), (f * 3.9, .045, .5), (f * 6.3, .03, .3)], .2, r, .0006), at, v)
    for i in range(7): lay(x, pan(glass(r, 2050 * (1 + .01 * i), .10, .1), .4 + .06 * i), 1.16 + .062 * i * (1 + .05 * i), -16 - 1.5 * i)
    return fin(marble(low(x, 8000, 1), .28), 2.9, .9)
def razor(r, seconds=.35):
    """A razor: the whip draws itself together with a hiss of links, and stands as a blade, which rings for a moment."""
    seconds = float(seconds); d = max(.07, seconds * .55); x = blank(seconds + 1.0); f = curve([(0, 120), (d, 420)], d, "exp"); c = (pulse(f, .2) * .5 + .8) * noise(d, r, 0, False)[:n(d)] ; y = shape(c.astype(np.float32), lambda q, t: peak(q, 1500 * (4.2 ** np.clip(t / d, 0, 1)), .55), 512) * curve([(0, .15), (d * .9, 1), (d, .5)], d); lay(x, pan(y), 0, -2); lay(x, metal(r, 1710, .55, 18, .8, .25, .3), d, -4); lay(x, struck([(3100, .02, 1), (5200, .014, .7), (900, .03, .6)], .05, r, .0002), d, -3); return x
def clans(r):
    """Night on the southern ice: wind, five fires that light each other, and old men who speak from the chest in a circle."""
    x = blank(5.4); lay(x, lev(gale(r, 5.0, 280, 1000, .7), (0, .7), (.6, 1), (3.5, .8), (5, 0)), 0, -6)
    for i, at in enumerate((.02, .24, .43, .60, .77)): lay(x, pan(ignite(r), (-.3, .5, -.7, .2, .8)[i]), at, -6 + i * .7)
    for d, s in ((.94, -.5), (1.03, .45), (1.0, 0)): lay(x, low(pan(lev(throat(r, 1.2, 82 * d), (0, 0), (.25, 1), (.9, .8), (1.2, 0)), s), 1500, 1), .05, -5)
    return x
@sound("act_truth_won", "map", loud=-18)
def act_truth_won(r, k):
    """They believe it. At .95 a whole people cries out, not in anger but as one wakes up, and the great drums that were made for gods begin for men."""
    x = duck(clans(rng("clans")), .95, by=5, back=.8); lay(x, shout(r, 1.5, 98, "OA", 60, .05, .95, .02, .7), .95, 2); lay(x, shout(r, 1.3, 128, "aO", 40, .07, .95, .1, .7), .99, -2); lay(x, shout(r, 1.1, 104, "OA", 60, .05, .95, .02, .6), 2.35, 0)
    for i, at in enumerate((.95, 1.42, 1.65, 1.89, 2.36, 2.83, 3.06)): v = (3, 0, -5, 1, 2, 0, -5)[i]; lay(x, drum(r, 68, 1.4, .5, .45, 1, .5), at, v); lay(x, blast(r, 1.0, .7, .1, 0, 50, .6, 1800), at, v - 6)
    lay(x, brass(r, hz(38), 2.6, 5, .15, 1.4, .5, True), 1.0, -6); return fin(plain(low(glue(x, -14, 2.2, 1.35), 6500, 1), .42), 4.1, 1.3)
@sound("act_truth_lost", "map", loud=-21)
def act_truth_lost(r, k):
    """They do not. Two old ones laugh, slowly, the wind leans on the fires, and one after another they go out, until it is only the wind."""
    x = clans(rng("clans")); lay(x, pan(low(laugh(r, 1.15, 92, False, 3.9, .6), 2600, 1), -.35), .88, 0); lay(x, pan(low(laugh(r, .85, 118, False, 4.5, .6), 2200, 1), .5), 1.22, -4)
    for i, at in enumerate((.95, 1.14, 1.32, 1.50)): lay(x, pan(rush(r, .5, [(0, 500), (.12, 700), (.5, 160)], [(0, .2), (.10, 1), (.5, 0)], .9, -3, .8, 40), (-.6, .4, -.1, .7)[i]), at, -6)
    lay(x, lev(gale(r, 2.6, 330, 900, .9), (0, 0), (.9, 1), (1.4, .7), (2.6, 0)), .9, -4); return fin(plain(low(glue(x), 6500, 1), .4), 3.3, 1.1)
@sound("act_oath", "map", loud=-23)
def act_oath(r, k):
    """A lancer without a name: three steps in a great hall, a knee at .75, a razor that is held up on both hands, and at 1.0 a noble chord takes him in, B flat over D that comes home to F."""
    x = blank(4.4)
    for at, v in ((0, -4), (.27, -3), (.53, -2)): lay(x, foot(r, 1.0), at, v); lay(x, drum(r, 96, .2, .4, .3, 1, .4), at, v - 8)
    lay(x, knee(r), .75, 1); lay(x, metal(r, 1480, .9, 14, .8, .2, .2), .93, -15); lay(x, chord(r, (38, 50, 58, 62, 65), 1.1, -2, -1, None, .12, .5, .4), 1.0, -2); lay(x, chord(r, (38, 50, 57, 60, 65), 2.0, -1, 0, -4, .2, 1.4, .45), 1.75, 0); return fin(marble(low(glue(x), 7000, 1), .45), 3.1, 1.2)
@sound("act_war", "map", loud=-18)
def act_war(r, k):
    """A House declares war: a horn as old as war, that rises a fifth and is held too long, and two drums that end the discussion."""
    x = blank(4.8); f = hz(curve([(0, 36.5), (.10, 38), (.62, 38), (.80, 45), (2.3, 45), (2.7, 43.5)], 2.7, "smooth")); y = sum(pan(brass(r, f * q * r.uniform(.996, 1.004), 2.7, 3, .05, .7, v), s) * a for q, a, s, v in ((1, 1, -.3, .75), (1, 1, .3, .8), (2, .45, 0, .6), (.5, .5, 0, .5))); lay(x, lev(drive(norm(y, -1), 1.8), (0, .9), (.6, .9), (1.4, 1), (2.7, .6)), 0, 2)
    lay(x, blast(r, 1.8, 1.2, .1, 0, 44, .8, 1800), 0, -7); x = duck(x, 1.10, 1.95, by=5, back=.5)
    for at in (1.10, 1.95): lay(x, drum(r, 60, 1.6, .5, .5, 1, .5), at, 3); lay(x, drum(r, 73, 1.2, .7, .4, 1, .6), at + .008, -2); lay(x, blast(r, 1.6, 1.3, .3, .2, 46, .8, 2800), at, 0)
    return fin(plain(low(glue(x, -14, 2.2, 1.4), 6500, 1), .5), 3.5, 1.2)
@sound("act_broken_word", "map", loud=-21)
def act_broken_word(r, k):
    """A string snaps: a crack like a whip, the two ends that fly back over the wood, and the hollow body that keeps the last of the tone."""
    x = blank(1.6); lay(x, high(noise(.05, r, .5) * decay(.05, .018, .0002)[:, None], 900), 0, 0); lay(x, struck([(196, .5, 1), (292, .35, .8), (411, .28, .6), (655, .15, .4), (1050, .09, .3)], .7, r, .0006, .4), .001, -2); f = hz(curve([(0, 55), (.05, 47), (.6, 33)], .6)); y = low(saw(f, .3), 3000) * decay(.6, .34, .001); lay(x, pan(y), 0, -5)
    for i in range(9): lay(x, pan(pluck(r, 330 * 2 ** r.uniform(-.8, .9), .12, .8, .5), r.uniform(-.6, .6)), .035 + .5 * (i / 9) ** 1.5 + r.uniform(0, .02), -9 - 1.4 * i)
    return fade(fin(marble(low(glue(x), 8000, 1), .35), 1.05, .4), .003)
@sound("act_truce", "map", loud=-24)
def act_truce(r, k):
    """Two Houses make peace: one blade goes into its sheath, then, a little later, the other. A seal sinks into wax. The chord is open, D A E, and one voice in it is not quite in tune with the rest."""
    x = blank(4.4)
    for at, s, v in ((0, -.5, 0), (.36, .5, -2)): lay(x, pan(rush(r, .26, [(0, 5200), (.26, 1900)], [(0, .3), (.12, 1), (.24, .8), (.26, 0)], .5, -.5, .6, 50), s), at, v - 5); lay(x, pan(struck([(620, .06, 1), (1500, .04, .8), (240, .09, .9), (3100, .02, .4)], .15, r, .0004), s), at + .25, v - 1); lay(x, pan(metal(r, 1650, .5, 14, .8, .3, .2), s), at, v - 15)
    lay(x, drum(r, 88, .4, .1, .3, 1, .3), .85, -3); lay(x, low(noise(.18, r, -2), 1400) * np.hanning(n(.18))[:, None], .83, -9); lay(x, chord(r, (38, 50, 57, 64), 2.6, -1, -5, None, .5, 1.5, .4), .98, -1); lay(x, pan(strings(r, hz(69) * curve([(0, .994), (1.2, 1.004), (2.4, .990)], 2.4, "smooth"), 2.4, 3, .7, 1.3, .4), .4), 1.2, -8); return fin(marble(low(glue(x), 7000, 1), .42), 3.1, 1.2)
def heart(r, x, at, v=0.0):
    for d, q in ((0, 0), (.25, -4)): lay(x, low(drum(r, 52, .4, .15, .6, 1, 0), 400), at + d, v + q); lay(x, low(noise(.09, r, -2), 330) * np.hanning(n(.09))[:, None], at + d, v + q - 6)
@sound("act_betrayal", "map", loud=-21)
def act_betrayal(r, k):
    """Somebody draws a blade behind a door and takes his time. Low strings, D and E flat, too close to each other. One heartbeat, not his."""
    x = blank(4.4); d = 1.35; scrape = shape(noise(d, r, 0) * (.6 + .4 * np.sign(np.sin(phase(curve([(0, 70), (d, 210)], d)))))[:, None].astype(np.float32), lambda f, t: peak(f, 1900 + 1500 * t / d, .35) + .7 * peak(f, 4300 + 1800 * t / d, .25), 1024) * (.5 + .5 * np.abs(drift(d, 16, r)))[:, None]; lay(x, lev(scrape, (0, .15), (.9, .75), (1.30, 1), (d, 0)), 0, -4); lay(x, lev(metal(r, 1130, d + .9, 22, .9, .1, .4)[::-1], (0, 0), (1.2, 1), (d + .9, 0))[:n(d)], 0, -9); lay(x, metal(r, 1130, 1.3, 18, .85, .2, .4), d - .01, -7)
    lay(x, strings(r, hz(38), 2.8, 7, .6, 1.2, .35, .003), .35, -2); lay(x, strings(r, hz(39), 2.6, 7, .9, 1.2, .35, .003, True), .55, -4); lay(x, strings(r, hz(50.6), 2.3, 4, 1.0, 1.1, .3, .003), .8, -10); heart(r, x, 1.95, 2); return fin(marble(low(glue(x), 7000, 1), .35), 3.3, 1.0)
@sound("act_fallen", "map", loud=-18)
def act_fallen(r, k):
    """A House falls. The great bell of its city, a second time more softly; the banner burns and beats in its own fire; and a choir that has nobody left to sing for, D minor, losing one voice after another."""
    x = blank(8.0)
    for at, v in ((0, 0), (2.9, -8)): lay(x, bell_tone(r, 146.8, 5.6, .9), at, v); lay(x, bell_tone(r, 73.4, 5.6, 1), at, v - 5); lay(x, drum(r, 62, .9, .3, .3, 1, .2), at, v - 6); lay(x, metal(r, 310, 1.2, 26, .5, .4, .4), at, v - 13)
    flag = rush(r, 5.4, [(0, 260), (2.5, 420), (5.4, 180)], [(0, 0), (.8, .8), (2.8, 1), (5.4, 0)], .9, -3, .2, 5) * (.35 + .65 * np.abs(np.sin(phase(2.6 * (1 + .45 * drift(5.4, 2.5, r))))) ** 2.5)[:, None]; lay(x, flag, .3, -7); lay(x, lev(high(fire(r, 5.6, .7), 60), (0, 0), (1.0, .8), (3, 1), (5.6, 0)), .3, -9)
    for m, d, v, w in ((50, 5.2, -4, "A"), (57, 4.5, -5, "A"), (62, 3.9, -5, "A"), (65, 3.2, -6, "A"), (69, 2.5, -7, "O")): lay(x, choir(r, hz(m), d, 8, w, .7, d * .6, m > 60, .4), .35, v)
    lay(x, strings(r, hz(38), 5.2, 7, .8, 2.8, .25), .4, -8); return fin(marble(low(glue(x), 6500, 1), .5), 6.2, 2.6)

# ---------------------------------------------------------------- a duel is told

def hush(r, x, at, points, v): lay(x, lev(low(crowd(r, float(points[-1][0]), "murmur", 22), 2600, 1), *points), at, v)
def duel(r):
    """Two razors draw themselves together with a hiss, 60 ms apart, and meet at .50, .82 and 1.10. A ring of people stands around them and does not breathe loudly."""
    x = blank(4.6); hush(r, x, 0, ((0, .8), (.4, .5), (1.2, .6), (1.5, .6), (1.6, 0)), -15); lay(x, pan(razor(r, .30), -.5), 0, -4); lay(x, pan(razor(r, .32), .5), .06, -5)
    for at, f, v, s in ((.50, 1180, -1, -.2), (.82, 1420, -2, .25), (1.10, 960, 1, 0)):
        lay(x, pan(rush(r, .20, [(0, 700), (.17, 2200), (.20, 1200)], [(0, 0), (.16, 1), (.20, 0)], .5, -2, .4, 40), -s), at - .17, -10); lay(x, clash(r, f, 1.1, .6, .5), at, v); lay(x, drum(r, 105, .25, .6, .6, 1, .4), at, v - 8)
    return x
@sound("act_duel_yield", "map", loud=-21)
def act_duel_yield(r, k):
    """A blade falls on stone at 1.45, bounces twice, turns once and lies there; the hall lets its breath go."""
    x = duel(rng("duel"))
    for at, v, f in ((1.45, 0, 890), (1.66, -6, 905), (1.80, -11, 897), (1.89, -15, 911)): lay(x, metal(r, f, 1.1, 24, .75, .15, .4), at, v); lay(x, struck([(300, .05, 1), (720, .03, .7), (1650, .02, .5)], .1, r, .0004), at, v - 4)
    lay(x, breath(r, .9), 1.72, -14); hush(r, x, 1.75, ((0, 0), (.5, 1), (1.2, 0)), -12); return fin(marble(low(glue(x), 9000, 1), .42), 2.7, .8)
@sound("act_duel_death", "map", loud=-21)
def act_duel_death(r, k):
    """One cut at 1.45, hardly a sound at all. Somebody's knees, somebody's weight. The hall was murmuring; now it is not."""
    x = duel(rng("duel")); hush(r, x, .9, ((0, .3), (.45, 1), (.60, .5), (.75, 0)), -9); lay(x, rush(r, .16, [(0, 900), (.13, 3000), (.16, 1500)], [(0, 0), (.13, 1), (.16, 0)], .5, -2), 1.32, -6); lay(x, band(noise(.09, r, -1), 420, 3800) * decay(.09, .05, .0004)[:, None], 1.45, 0); lay(x, drum(r, 74, .4, .5, .9, 1, .2), 1.45, -1); lay(x, low(knee(r), 2600, 1), 1.76, -6); lay(x, low(drum(r, 58, .6, .3, .5, 1, .3), 900), 2.03, -4); lay(x, tool(r), 2.05, -13); return fin(marble(low(glue(x), 9000, 1), .42), 2.7, .7)
@sound("act_duel_mercy", "map", loud=-21)
def act_duel_mercy(r, k):
    """The last blow does not come. A blade hums at rest, a breath is held and let go, and then people begin to murmur, because they do not know what they have seen."""
    x = duel(rng("duel")); lay(x, breath(r, .30, False, False), 1.32, -8); lay(x, lev(metal(r, 740, 1.4, 14, .9, .05, .3), (0, .3), (.3, 1), (1.4, 0)), 1.36, -15); lay(x, breath(r, .7), 1.86, -8); hush(r, x, 1.85, ((0, 0), (.45, .8), (.9, 1), (1.6, 0)), -4); lay(x, crowd(r, 1.2, "murmur", 4) * curve([(0, 0), (.4, 1), (1.2, 0)], 1.2)[:, None], 2.0, -8); return fin(marble(low(glue(x), 9000, 1), .42), 2.9, .8)
@sound("act_duel_refused", "map", loud=-24)
def act_duel_refused(r, k):
    """A glove lies on the stone and nobody picks it up. The hall says what it thinks of that, without a word."""
    x = blank(3.0); lay(x, band(noise(.11, r, -2), 260, 3200) * decay(.11, .06, .0008)[:, None], 0, 0); lay(x, drum(r, 104, .22, .3, .4, 1, .4), 0, -2); lay(x, band(noise(.08, r, -2), 300, 2200) * decay(.08, .05, .002)[:, None], .075, -7); lay(x, struck([(1900, .03, 1), (3100, .02, .6)], .06, r, .0003), .012, -14)
    c = low(crowd(r, 1.7, "murmur", 26), 2100, 1); y = c * curve([(0, 0), (.45, 1), (.9, .85), (1.7, 0)], 1.7, "smooth")[:, None]; lay(x, y, .25, -3); lay(x, shout(r, .8, 96, "Ou", 22, .08, .3, .15, .5), .42, -5); lay(x, pan(breath(r, .35), .5), .38, -11); return fin(marble(x, .42), 1.9, .7)

