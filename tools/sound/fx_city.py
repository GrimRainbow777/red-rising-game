"""The air of the cities: layers that lie over each other, high above and in the street, weather and water.

A loop here is a circle from the start. Noise, slow changes, filters, echoes and every single event run over its end into its beginning, so there is no moment at which two halves are blended, nothing is heard twice, and no level dips.
Each layer keeps to its own part of the tones and leaves gaps, because up to eight of them are heard at once.
"""
from book import sound
from tones import *
from scipy import fft

# ---------------------------------------------------------------- the circle

def sway(r, s, rate, a=-1.0, b=1.0):
    """A slow random line like drift(), whose end leads back to its beginning. It is a function of time, for levels as well as for filters that move."""
    m = max(4, int(round(s * rate))); k = r.uniform(a, b, m)
    def at(t):
        t = np.asarray(t, float)
        if t.ndim == 1 and len(t) > 50000: i = np.append(np.arange(0, len(t), 64), len(t) - 1); return np.interp(np.arange(len(t)), i, at(t[i])).astype(np.float32)   # it is slow, so a point every 64 samples is enough
        x = t / s % 1 * m; i = x.astype(int) % m; u = x - np.floor(x); p, q, v, w = k[i - 1], k[i], k[(i + 1) % m], k[(i + 2) % m]; return np.clip(q + .5 * u * (v - p + u * (2 * p - 5 * q + 4 * v - w + u * (3 * (q - v) + w - p))), min(a, b), max(a, b))
    return at
def gust(r, s, rate=.14, calm=1.0):
    """How strongly it blows, from 0 to 1: slow waves with finer ones on them. calm above 1 makes the lulls longer."""
    a, b, c = sway(r, s, rate, 0, 1), sway(r, s, rate * 2.7, 0, 1), sway(r, s, rate * 7.3, 0, 1); raw = lambda t: .55 * a(t) + .3 * b(t) + .15 * c(t); least, most = np.percentile(raw(np.linspace(0, s, 3000)), [3, 97]); return lambda t: np.clip((raw(t) - least) / (most - least), 0, 1) ** calm
def mold(x, gain, frame=2048): p = 2 * frame; s = len(x) / SR; return shape(np.concatenate([x[-p:], x, x[:p]]), lambda f, t: gain(f, (t - p / SR) % s), frame)[p:p + len(x)]
def field(r, s, gain, tilt=-3, frame=2048, wide=1.0): return mold(width(noise(float(s), r, tilt), wide), gain, frame)
def cut(x, a=0.0, b=0.0, order=2):
    """Leaves what lies above a and below b."""
    f = np.maximum(fft.rfftfreq(len(x), 1 / SR), 1e-3)[:, None]; g = np.ones_like(f)
    if a: g = g / np.sqrt(1 + (a / f) ** (2 * order))
    if b: g = g / np.sqrt(1 + (f / b) ** (2 * order))
    return fft.irfft(fft.rfft(stereo(x).astype(np.float32), axis=0) * g.astype(np.float32), len(x), axis=0)
def around(x, f): p = n(.5); return f(np.concatenate([x[-p:], x]))[p:]
def lay(into, x, at=0.0, level=0.0):
    """put() on the circle."""
    x = stereo(x) * float(db(level)); i = n(at) % len(into)
    while len(x): k = min(len(x), len(into) - i); into[i:i + k] += x[:k]; x = x[k:]; i = 0
    return into
def inside(x, wet=.3, dry=1.0, thin=220, **where):
    """echo() on the circle. thin: below this the room gives nothing back, or the feet of a whole town add up to a drone."""
    ir = room(**where); m = len(x); k = np.zeros((m, 2), np.float32); lay(k, ir); x = stereo(x).astype(np.float32); f = np.maximum(fft.rfftfreq(m, 1 / SR), 1e-3)[:, None]; return (x * dry + fft.irfft(fft.rfft(x, axis=0) * fft.rfft(k, axis=0) * (wet / (1 + (thin / f) ** 2)).astype(np.float32), m, axis=0)).astype(np.float32)
def moments(r, s, count, loose=.85): return ((np.arange(count) + r.uniform(0, loose, count)) / count + r.random()) % 1 * s
def sow(r, s, grains, rate, wide=.95, levels=(-24, 0), when=None):
    """Thousands of small things, rate of them a second, taken from a few kinds. when: a function of time, 0 to 1, that thins them out."""
    m = n(s); at = r.integers(0, m, r.poisson(rate * s))
    if when is not None: at = at[r.random(len(at)) < when(at / SR)]
    kind = r.integers(0, len(grains), len(at)); a = (r.uniform(-wide, wide, len(at)) + 1) * np.pi / 4; v = db(r.uniform(*levels, len(at))); out = 0
    for j, g in enumerate(grains): w = kind == j; train = np.zeros((m, 2), np.float32); np.add.at(train[:, 0], at[w], (v * np.cos(a))[w]); np.add.at(train[:, 1], at[w], (v * np.sin(a))[w]); out = out + fft.rfft(train, axis=0) * fft.rfft(np.asarray(g, np.float32), m)[:, None]
    return fft.irfft(out, m, axis=0).astype(np.float32)
def many(r, voices, people, across, near=5000, wide=.95):
    """Makes a crowd of a few voices: each copy stands somewhere else, later, and the farther the darker. across: seconds over which the copies are spread, .3 for people who shout together, the whole loop for people who talk."""
    m = len(voices[0]); out = 0; per = max(1, round(people / len(voices) / 2)); f = fft.rfftfreq(m, 1 / SR)
    for i, x in enumerate(voices):
        k = 0
        for tone, quiet in (((1, 0), (.35, -8)) if i % 2 else ((.6, -4), (.2, -11))): q = np.zeros((m, 2), np.float32); a = (r.uniform(-wide, wide, per) + 1) * np.pi / 4; at = (r.random(per) ** .7 * across * SR).astype(int) % m; v = db(quiet + r.uniform(-5, 1, per)); np.add.at(q[:, 0], at, v * np.cos(a)); np.add.at(q[:, 1], at, v * np.sin(a)); k = k + fft.rfft(q, axis=0) * ((1 + (f / (near * tone)) ** 2) ** -.75).astype(np.float32)[:, None]
        out = out + k * fft.rfft(np.asarray(x, np.float32))[:, None]
    return fft.irfft(out, m, axis=0).astype(np.float32)
def tame(x, top):
    """Rounds off what is higher than half of top. In the open air no blow arrives as a needle."""
    a = top / 2; y = np.abs(x); return np.where(y < a, x, np.sign(x) * (a + (top - a) * np.tanh((y - a) / (top - a)))).astype(np.float32)
def blend(*parts, crest=17):
    """Mixes layers of a loop. Each comes with its loudness in LUFS, measured where it is heard, so that a rare thing is as loud as it says. crest: how far a single blow may stand above that, in dB."""
    return sum(tame(x * float(db(v - lufs(x))), float(db(v + crest))) for x, v in parts).astype(np.float32)

# ---------------------------------------------------------------- wind and small things

def blow(r, s, a, b, g=None, lag=.7, wide=.85, tilt=-3.5, upper=.16, rough=.35, howl=0.0, holes=(430, 610, 890)):
    """Wind that crosses from one ear to the other: the gust comes to the left first (lag seconds), its tone climbs from a to b with its strength, and a finer flutter rides on it. howl: how much it sings in gaps."""
    g = g or gust(r, s); fine = [sway(r, s, 6.5) for _ in (0, 1)]; t = time(s); d = (lag / 2, -lag / 2); own = [sway(r, s, .21, .9, 1.1) for _ in holes]; x = width(noise(float(s), r, tilt), .85); out = []
    for c in (0, 1):
        def tone(f, u):
            k = g(u + d[c]); y = peak(f, a * (b / a) ** k, wide) + upper * k * peak(f, 3.1 * a * (b / a) ** k, .9)
            for h, o in zip(holes, own): y = y + howl * k ** 2.5 * peak(f, h * o(u) * (.92 + .16 * k), .035 + .02 * k) * 3
            return y
        k = g(t + d[c]); out.append(mold(x[:, c], tone, 4096) * (.16 + .84 * k ** 1.15) * (1 + rough * k * fine[c](t)))
    return np.stack(out, 1).astype(np.float32)
def buffet(r, s, g, a=45, b=130): k = [sway(r, s, 4.2, 0, 1) for _ in (0, 1)]; t = time(s); return cut(noise(float(s), r, -4), a, b, 3) * np.stack([(k[0](t) * g(t + .3)) ** 2, (k[1](t) * g(t - .3)) ** 2], 1).astype(np.float32)
def speck(r, a, b, d): x = band(noise(max(d * 5, .004), r, 0, False), a, b, 1); return x * np.exp(-np.arange(len(x)) / SR / d)
def specks(r, count, a, b, d, loose=1.0):
    out = []
    for _ in range(count): k = 2 ** r.uniform(-loose, loose); out.append(speck(r, a * k, b * k * 2 ** r.uniform(-.3, .3), d * 2 ** r.uniform(-1, 1)))
    return out
def bubble(r, f, d=.02, rise=3.0): t = np.arange(n(d * 6)) / SR; return (np.sin(2 * np.pi * (f * t + f * rise * t * t)) * np.exp(-t / d) * np.minimum(1, t / .0012)).astype(np.float32)
def bubbles(r, count, a, b, d=.02): return [bubble(r, a * (b / a) ** r.random(), d * r.uniform(.5, 1.7) * (600 / a) ** .3, r.uniform(1, 6)) for _ in range(count)]
def knock(r, f, d=.02, body=(1, 1.7, 2.6, 4.1)): return struck([(f * q * r.uniform(.94, 1.06), d * 3 / (1 + .5 * i), 1 / (1 + i)) for i, q in enumerate(body)], d * 5, r, .0005).mean(1)

# ---------------------------------------------------------------- weather

@sound("air_breeze", "city", loud=-36, loop=True)
def air_breeze(r, k):
    """A light breeze around corners of stone: soft, and now and then it all but stops."""
    g = gust(r, 30, .11, 1.3); return blend((blow(r, 30, 210, 620, g, 1.4, .8, upper=.22, rough=.25), -30), (blow(r, 30, 900, 1700, gust(r, 30, .2, 2.2), .9, .6, upper=0, rough=.5), -42))
@sound("air_wind", "city", loud=-31, loop=True)
def air_wind(r, k):
    """Strong gusts: each one starts as a push of air on the ear, climbs, and sings a little in gaps of the walls."""
    g = gust(r, 30, .16, 1.25); return blend((blow(r, 30, 170, 820, g, .8, .85, rough=.45, howl=.5), -20), (buffet(r, 30, g), -27), (blow(r, 30, 420, 1300, gust(r, 30, .3, 2), .5, .5, upper=.1, rough=.6), -29))
def downpour(r, s, g, stones=1500, roofs=260, near=14):
    """Rain as what it is: single drops on stone, on roofs, in puddles and close by, each kind with its own tone, before the wide sound of all the rain farther away."""
    far_ = field(r, s, lambda f, t: (peak(f, 900 + 500 * g(t), 1.1) + .35 * peak(f, 3600, .8)) * (.55 + .45 * g(t + .4)), -1.5); thin = lambda t: .45 + .55 * g(t)
    return blend((cut(far_, 180, 7500, 1), -27), (cut(sow(r, s, specks(r, 14, 1500, 5200, .0016), stones, .95, (-26, 0), thin), 600, 9000, 1), -26), (sow(r, s, [knock(r, 620 * 2 ** r.uniform(-.8, 1.2), .008) for _ in range(12)], roofs, .9, (-24, 0), thin), -29), (sow(r, s, bubbles(r, 14, 800, 3400, .009), 70, .9, (-22, 0)), -34), (sow(r, s, [knock(r, 300 * 2 ** r.uniform(-.5, 1), .016) for _ in range(9)], near, .95, (-16, 0), thin), -34))
@sound("air_rain", "city", loud=-29, loop=True)
def air_rain(r, k): return inside(downpour(r, 24, gust(r, 24, .25, .7)), .16, 1, t60=1.3, dark=.6, size=.6, seed="street")
@sound("air_storm", "city", loud=-26, loop=True)
def air_storm(r, k):
    """The wind throws the rain in curtains against the walls: rain and gusts rise and fall together."""
    g = gust(r, 24, .22, 1.1); return blend((inside(downpour(r, 24, g, 2600, 420, 30) * (.4 + .6 * np.stack([g(time(24) + .4), g(time(24) - .4)], 1)).astype(np.float32), .14, 1, t60=1.3, dark=.6, size=.6, seed="street"), -21), (blow(r, 24, 150, 760, g, .8, .9, rough=.5, howl=.45, holes=(380, 540)), -20), (buffet(r, 24, g, 40, 120), -25))
@sound("air_drops", "city", loud=-31, loop=True)
def air_drops(r, k):
    """The bottom of a town of towers, where it never quite stops raining: every place that drips keeps its own spot, its own tone and its own tired rhythm. Behind them a gutter runs."""
    out = blank(24)
    for i, side in enumerate(r.permutation(np.linspace(-.95, .95, 17))):
        count = r.integers(6, 17); f = 330 * 2 ** r.uniform(0, 2.1); near = r.random(); wet = i % 3
        for at in np.arange(count) / count * 24 + r.random() * 24 + r.normal(0, .06, count):
            x = blank(.5); v = r.uniform(-7, 0)
            if wet: put(x, bubble(r, f * r.uniform(.84, 1.19), .015 * (500 / f) ** .5, r.uniform(3, 9)), .012, -2); put(x, bubble(r, f * r.uniform(1.5, 2.3), .010, 6), r.uniform(.05, .09), -9)
            else: put(x, knock(r, f * .8 * r.uniform(.94, 1.06), .012), 0, 0)
            put(x, speck(r, 500, 3600, .008), 0, 0); put(x, sum(np.pad(b, (n(q), 0))[:n(.3)] if len(b) + n(q) > n(.3) else np.pad(b, (n(q), n(.3) - len(b) - n(q))) for b, q in ((speck(r, 1500, 6000, .003), r.uniform(.01, .15)) for _ in range(5))), 0, -13); lay(out, pan(low(x, 2200 + 7000 * near, 1), float(side)), at, v - 16 * (1 - near))
    g = sway(r, 24, .7, .4, 1); gutter = cut(sow(r, 24, bubbles(r, 26, 380, 2100, .013), 75, .35, (-20, 0), g), 250, 4000) + .15 * field(r, 24, lambda f, t: peak(f, 700 + 500 * g(t), .5), -2)
    return inside(blend((out, -26), (width(gutter, .5) * [.55, 1], -36), (cut(sow(r, 24, specks(r, 10, 1200, 4500, .002), 120, .95, (-26, 0)), 500, 6000), -43)), .32, 1, t60=2.4, dark=.65, size=.75, before=.02, seed="undercity").astype(np.float32)
@sound("air_snow", "city", loud=-37, loop=True)
def air_snow(r, k):
    """Snow swallows the town: a soft low wind, no edges, and very near the ear a tickle of flakes."""
    g = gust(r, 30, .12, 1.2); return blend((blow(r, 30, 130, 330, g, 1.2, .75, upper=.05, rough=.2), -30), (cut(sow(r, 30, specks(r, 12, 1400, 3600, .003), 90, .95, (-22, 0), lambda t: .3 + .7 * g(t)), 700, 5000), -48))
@sound("air_dust", "city", loud=-31, loop=True)
def air_dust(r, k):
    """Sand that is blown over stone: millions of dry grains in streaks from left to right, over a thin wind without depth."""
    g = gust(r, 30, .2, 1.4); t = time(30); streaks = np.stack([(.12 + .88 * g(t + .5)) * (1 + .4 * sway(r, 30, 9)(t)), (.12 + .88 * g(t - .5)) * (1 + .4 * sway(r, 30, 9)(t))], 1).astype(np.float32)
    sand = mold(sow(r, 30, specks(r, 16, 2400, 6500, .0009), 5200, .95, (-26, 0)), lambda f, u: peak(f, 2300 * 2.1 ** g(u), .75) + .12, 1024); return blend((sand * streaks, -24), (blow(r, 30, 330, 1250, g, 1.0, .7, tilt=-3, upper=.3, rough=.4, howl=.25, holes=(700, 1150)), -23), (cut(sow(r, 30, [knock(r, 700 * 2 ** r.uniform(-.6, 1), .006) for _ in range(8)], 14, .9, (-20, 0), g), 300, 5000), -40))
@sound("air_ash", "city", loud=-37, loop=True)
def air_ash(r, k):
    """Ash falls. The air is dull, and one hears the flakes only because nothing else is there."""
    g = gust(r, 30, .1); return blend((blow(r, 30, 95, 240, g, 1.4, .8, upper=.10, rough=.15), -30), (cut(sow(r, 30, [low(knock(r, 520 * 2 ** r.uniform(-.7, .9), .006), 2400, 1) for _ in range(14)], 26, .95, (-22, 0), lambda t: .45 + .55 * g(t)), 200, 3200), -40), (cut(sow(r, 30, specks(r, 10, 900, 2600, .005), 40, .95, (-24, 0)), 400, 3600), -44))
@sound("air_sulfur", "city", loud=-32, loop=True)
def air_sulfur(r, k):
    """Heavy yellow air that presses through everything: a thick wind, a hiss like a leak that comes and goes, and acid that eats at the stone."""
    g = gust(r, 30, .13); h = [sway(r, 30, .3, .3, 1) for _ in (0, 1)]; t = time(30); leak = np.stack([field(r, 30, lambda f, u, q=q: peak(f, 2600 * 1.7 ** q(u), .33) * q(u) ** 2, -1, 2048)[:, 0] for q in h], 1)
    acid = sow(r, 30, bubbles(r, 16, 260, 900, .012), 38, .8, (-20, 0), lambda u: h[0](u) ** 2) + 2.2 * cut(sow(r, 30, specks(r, 14, 1300, 4200, .0022), 420, .8, (-30, 0), lambda u: h[0](u) ** 2), 500, 6500); return blend((blow(r, 30, 150, 480, g, 1.0, .8, tilt=-3, upper=.2, rough=.3), -24), (leak, -33), (acid, -34))
def lightning(r, near, high_, wander, long, claps, parts=2600):
    """Thunder as nature makes it: the path of the flash is a crooked line, every piece of it cracks at the same moment, and the ear hears the near pieces first and the far ones seconds later, darker. near: meters to the foot of the flash, high_: how high it reaches, long: seconds one crack lasts, claps: (time, strength, width), where a piece of the path lies across and all of it arrives at once."""
    d = r.normal(0, 1, (parts, 3)); d = signal.lfilter([.12], [1, -.88], d, axis=0) * 3 + d * .8 + [wander, .2 * wander, 1.0]; path = np.cumsum(d, 0); path = path * high_ / path[-1, 2] + [near, 0, 0]
    for _ in range(3): i = r.integers(parts // 6, parts); b = np.cumsum(r.normal(0, 1, (parts // 7, 3)) + r.normal(0, .8, 3), 0) * high_ / parts * 1.5; path = np.concatenate([path, path[i] + b])
    way = np.linalg.norm(path, axis=1); side = np.clip(path[:, 1] / way * 1.6 + r.normal(0, .12, len(way)), -.8, .8); late = (way - way.min()) / 343; a = (side + 1) * np.pi / 4; loud = (way.min() / way) ** .7 * r.uniform(.2, 1, len(way)) * .10
    late = np.concatenate([late] + [np.abs(c + w * (r.gamma(1.3, .5, 260) if c < .3 else r.gamma(3.2, .3, 260))) for c, _, w in claps]); a = np.concatenate([a] + [np.clip(r.uniform(.4, 1.2) + r.normal(0, .25, 260), 0, 1.57) for _ in claps]); loud = np.concatenate([loud] + [v * r.uniform(.1, 1, 260) * r.choice([1, 1, -1], 260) for _, v, _ in claps]); out = blank(late.max() + .5)
    for lo, hi, tone in ((0, .15, 11000), (.15, .7, 4200), (.7, 1.8, 1900), (1.8, 30, 900)):
        w = (late >= lo) & (late < hi)
        if not w.any(): continue
        tr = np.zeros_like(out); i = (late[w] * SR).astype(int); np.add.at(tr[:, 0], i, (loud * np.cos(a))[w]); np.add.at(tr[:, 1], i, (loud * np.sin(a))[w]); k = n(long * (1 + .4 * lo)); wave = np.concatenate([np.linspace(0, 1, max(2, k // 30)), np.linspace(1, -1, k), np.linspace(-1, 0, max(3, k // 12))]).astype(np.float32); out += low(signal.oaconvolve(tr, wave[:, None], axes=0)[:len(out)].astype(np.float32), tone, 1)
    return norm(out, -2)
CLAPS = (((0, 1, .10), (.42, .5, .16), (1.05, .38, .25), (2.3, .30, .4)), ((0, 1, .05), (.16, .7, .10), (.85, .30, .3), (1.7, .42, .3), (3.0, .2, .5)), ((.35, .5, .5), (1.5, 1, .5), (2.9, .5, .7)), ((.7, 1, .7), (2.3, .6, .5), (3.6, .35, .5)), ((.1, .8, .3), (1.0, .5, .6), (2.5, .8, .6)))
@sound("air_thunder", "city", loud=-20, takes=5)
def air_thunder(r, k):
    """The first two are near: the air tears, then the blow, then it rolls away over the roofs in several claps. The other three come from behind the horizon and have no beginning, only a swell. Echoes of hills and walls prolong them."""
    x = blank(6.4)
    if k < 2:
        bolt = lightning(r, (190, 320)[k], (1150, 1500)[k], (.5, -.4)[k], .0032, CLAPS[k]); rip = blank(.5)
        for at in np.sort(r.random((150, 60)[k]) ** .7) * (.13, .04)[k]: put(rip, pan(speck(r, 450, 5200, r.uniform(.001, .007)), r.uniform(-.5, .3)), at, r.uniform(-20, -4) + 60 * at)
        split = blank(4)
        for c, v, w in CLAPS[k][:3]: [put(split, pan(speck(r, 700, 5600 * .5 ** (c + q), r.uniform(.0015, .009)), r.uniform(-.8, .8)), c + q, 20 * np.log10(v) + r.uniform(-18, 0) - 9 * q / (w + .1)) for q in r.gamma(1.2, w * .9 + .05, 150) if c + q < 3.8]
        split = shape(split, lambda f, t: 1 / (1 + (f / (9000 * .22 ** t)) ** 2), 1024); put(x, shelf(norm(split), 1500, 5), (.13, .03)[k], (0, -1)[k]); put(x, bell(norm(rip), 2400, 4, .6), 0, 1); put(x, drive(bolt, 3), (.13, .03)[k], 2); put(x, pan(np.sin(phase(curve([(0, 130), (.10, 66), (1.2, 40)], 1.2, "exp"))) * decay(1.2, .9, .004)), (.13, .03)[k], -8); y = echo(x, room(3.8, .75, 1, .06, "valley", 1.1), .30); y = shelf(y, 75, -4, False)
    else:
        bolt = lightning(r, (2600, 3600, 1900)[k - 2], (1900, 2300, 1700)[k - 2], (1.5, -2.2, .8)[k - 2], .0075, CLAPS[k]); put(x, low(bolt, 700, 1), 0); y = echo(x, room(4, .9, 1, .08, "horizon", 1.1), .8); t = time(len(y) / SR); y = low(shelf(y, 80, -9, False), 700, 1); y = y * (curve([(0, .1), ((.5, 1.0, .25)[k - 2], 1), (4, .8), (6.2, 0), (99, 0)], t[:len(y)], "smooth"))[:, None]; y = bell(y, 240, 5, .8); y = y + .16 * np.abs(y).max() * low(band(np.tanh(norm(y, 0) * 4), 260, 1000, 1), 1100, 1)
    y = bell(high(y, 34), 420, 4, .7); return fade(squeeze(norm(y[:n(6.1)], -2), -14, 1.5, .02, .3), 0, 1.8)

# ---------------------------------------------------------------- water

def lap(r, d, a, b, foam=.4, drops=10):
    """A little water that slaps against something and runs off: a push of air and water, then the hollow bubbles that it leaves."""
    k = r.uniform(.18, .35) * d; y = shape(noise(d, r, -2.5, False), lambda f, t: peak(f, np.interp(t, [0, k, d], [a, b, a * 1.3]), .6) + foam * peak(f, b * 2.6, .7) * (t > k * .6) * np.exp(-np.maximum(t - k, 0) / (.3 * d)), 1024) * curve([(0, 0), (k, 1), (k * 1.8, .45), (d, 0)], d, "smooth"); y = norm(y * (1 + .5 * drift(d, 22, r)), -5); out = stereo(y).copy()
    for _ in range(drops): f = a * 2 ** r.uniform(0, 1.7); put(out, stereo(bubble(r, f, .016 * (500 / f) ** .5, r.uniform(1, 5))), k * r.uniform(.6, 1) + r.exponential(.16 * d), r.uniform(-24, -9))
    return out.mean(1)
def breaker(r, d, size=1.0, along=.35, rocks=0.0):
    """One wave: it draws breath, stands up, breaks, and what is left runs back hissing. The break travels along the shore, so one ear hears it before the other (along, in seconds). size: larger is slower and darker."""
    out = []; d = round(d, 1)
    for c in (0, 1):
        k = d * .34 + (along if c else -along) / 2; x = noise(d, r, -2.0, False); cutoff = lambda t: np.exp(np.interp(t, [0, k * .7, k, k + .12 * d, d], np.log([170, 380 / size ** .5, 3400 / size ** .7, 2600 / size ** .5, 1500]))); bottom = lambda t: np.exp(np.interp(t, [0, k, k + .1 * d, k + .3 * d, d], np.log([40, 45, 130, 520, 900]))); y = shape(x, lambda f, t: 1 / (1 + (f / cutoff(t)) ** 2.6) / np.sqrt(1 + (bottom(t) / np.maximum(f, 5)) ** 4), 1024)
        out.append(y * curve([(0, 0), (k * .55, .10), (k * .9, .42), (k, 1), (k + .07 * d, .72), (k + .2 * d, .27), (k + .42 * d, .09), (d, 0)], d, "smooth") * (1 + .55 * drift(d, 26 / size ** .5, r)))
    y = norm(np.stack(out, 1), -4); k = d * .34; tail = sum(cut(sow(r, d, g, q, .9, (-22, 0), lambda t: np.where(t < k, 0, np.exp(-(t - k) / (.22 * d)))), 250, 6000) * v for g, q, v in ((bubbles(r, 16, 420, 2600, .010), 170, .30), (specks(r, 10, 1500, 4800, .003), 260, .55))); y += tail * .45
    if rocks: q = 1.5 * size ** .5; put(y, pan(band(noise(q, r, -3, False), 55, 330 / size ** .5, 1) * curve([(0, 0), (.12 * q, 1), (.35 * q, .4), (q, 0)], q, "smooth") * (1 + .6 * drift(q, 9, r)) * 1.6 * rocks, r.uniform(-.4, .4)), k - .15 * q)
    return y.astype(np.float32)
@sound("water_river", "city", loud=-33, loop=True)
def water_river(r, k):
    """A slow wide river: small laps against a quay, more of them when the wake of a barge arrives, and below it the dull pull of the water."""
    g = gust(r, 30, .13); pool = [lap(r, r.uniform(.45, 1.2), 230 * 2 ** r.uniform(-.4, .5), 560 * 2 ** r.uniform(-.4, .5), .25, 9) for _ in range(14)]; laps = sow(r, 30, pool, 2.6, .9, (-16, 0), lambda t: .25 + .75 * g(t))
    pull = field(r, 30, lambda f, t: peak(f, 210 * 1.7 ** g(t), .7) * (.5 + .5 * g(t)), -3); return inside(blend((cut(laps, 120, 3800), -25), (pull, -33), (cut(sow(r, 30, bubbles(r, 22, 420, 1500, .014), 16, .95, (-20, 0), g), 300, 3000), -36)), .18, 1, t60=1.1, dark=.6, size=.7, seed="quay")
@sound("water_sea", "city", loud=-30, loop=True)
def water_sea(r, k):
    """A grey sea on rocks. Waves of different size come in from left to right in no order, between them the last one still runs out of the cracks."""
    out = blank(40)
    for i, at in enumerate(moments(r, 40, 9, .75)): q = r.uniform(.7, 1.5); lay(out, breaker(r, r.uniform(6.5, 9.5), q, r.choice([-1, 1]) * r.uniform(.2, .7), .5 * q) * [r.uniform(.6, 1.1), r.uniform(.6, 1.1)], at, r.uniform(-8, 0))
    g = gust(r, 40, .12); deep = field(r, 40, lambda f, t: peak(f, 150 + 80 * g(t), .8) * (.5 + .5 * g(t)), -3); return blend((cut(out, 45, 7000, 1), -24), (deep, -33), (cut(sow(r, 40, bubbles(r, 20, 380, 1700, .012), 32, .95, (-22, 0), lambda t: .3 + .7 * g(t)), 300, 3500), -40))
def groan(r, d, pitch, tones=9):
    """Steel, wood or ice under a load too great for it: it sticks and slips, pitch times a second and never evenly, and each slip lets the whole body ring for a moment."""
    way = lambda t: np.interp(t, [0, d * .3, d * .62, d], [.75, 1.2, .95, .6]); at, t = [], 0.0
    while t < d: at.append(t); t += r.gamma(7, 1 / 7) / (pitch * way(t))
    at = np.array(at); tr = np.zeros(n(d)); tr[(at * SR).astype(int)] = r.uniform(.25, 1, len(at)) * r.choice([1, 1, -1], len(at)); base = pitch * r.uniform(3.2, 4.4); out = np.zeros(n(d))
    for q in (np.cumsum(r.uniform(.3, .95, tones)) + .5): f = base * q; y = signal.sosfilt(signal.butter(1, [f * .955, f * 1.047], "band", fs=SR, output="sos"), tr); out += y * r.uniform(.4, 1) / q ** .25
    rub = band(noise(d, r, -2, False), base, base * 5, 1); e = ndimage.gaussian_filter1d(np.abs(tr), 160); out = out / (np.abs(out).max() + 1e-9) + .5 * rub * e / (e.max() + 1e-9) * 4
    y = speed(out.astype(np.float32), 1 + .09 * np.sin(np.linspace(0, r.uniform(2, 5), n(d)) + r.uniform(0, 6))); return norm(y * np.interp(np.linspace(0, 1, len(y)), [0, .25, .7, 1], [0, 1, .7, 0]), -4)
@sound("water_giant", "city", loud=-25, loop=True)
def water_giant(r, k):
    """A sea without land: waves as high as houses run against the legs of a platform. Long slow blows, water that falls back from high up, wind that never lets go, and the steel complains."""
    out = blank(40)
    for i, at in enumerate(moments(r, 40, 7, .7)):
        q = r.uniform(2.0, 3.6); lay(out, breaker(r, r.uniform(9, 13), q, r.choice([-1, 1]) * r.uniform(.3, .9), 1.1) * [r.uniform(.6, 1.1), r.uniform(.6, 1.1)], at, r.uniform(-6, 0)); lay(out, cut(sow(r, 5, specks(r, 12, 700, 3600, .006), 700, .9, (-24, 0), lambda t: np.exp(-((t - 2) / .9) ** 2)), 400, 5000), at + 3.4 + r.uniform(0, 1), -11)
    g = gust(r, 40, .13); steel = blank(40)
    for at in moments(r, 40, 6): lay(steel, pan(groan(r, r.uniform(2.4, 4.5), r.uniform(34, 58)), r.uniform(-.7, .7)), at, r.uniform(-10, 0))
    return blend((cut(out, 32, 5500, 1), -19), (blow(r, 40, 170, 560, g, .9, .8, rough=.45, howl=.3, holes=(310, 470)), -25), (inside(cut(steel, 90, 1500), .7, .5, t60=3.4, dark=.7, size=.8, seed="platform"), -27))
@sound("water_ice", "city", loud=-33, loop=True)
def water_ice(r, k):
    """Black water that is almost too thick to move. Floes rub against each other, knock, and somewhere the ice cracks from one end to the other: the high tones of a crack run ahead of the low ones."""
    out = blank(30); g = gust(r, 30, .12)
    for at in moments(r, 30, 11): lay(out, pan(low(groan(r, r.uniform(1.2, 3.4), r.uniform(46, 105), 7), 1900, 1), r.uniform(-.9, .9)), at, r.uniform(-16, -3))
    for at in moments(r, 30, 14): x = blank(.5); f = r.uniform(130, 330); put(x, stereo(knock(r, f, .035)), 0, -2); put(x, stereo(knock(r, f * 1.3, .02)), r.uniform(.05, .12), -9); lay(out, pan(low(x, 1800, 1), r.uniform(-.9, .9)), at, r.uniform(-16, -5))
    for at in moments(r, 30, 8): d = r.uniform(.12, .3); x = np.sin(phase(curve([(0, r.uniform(2600, 4200)), (d * .12, 1500), (d, r.uniform(260, 480))], d, "exp"))) * decay(d, d * 1.1, .001) + .5 * low(noise(d, r, -1, False), 3000) * decay(d, d * .3, .0005); lay(out, pan(low(x, 2600, 1), r.uniform(-.95, .95)), at, r.uniform(-24, -13))
    pool = [lap(r, r.uniform(.9, 2.0), 150 * 2 ** r.uniform(-.3, .4), 330 * 2 ** r.uniform(-.3, .4), .12, 7) for _ in range(10)]; swell = sow(r, 30, pool, 1.1, .8, (-12, 0), lambda t: .3 + .7 * g(t)); return blend((inside(out, .55, .8, t60=3.2, dark=.5, size=.9, before=.03, seed="ice"), -26), (cut(swell, 90, 1600), -27), (field(r, 30, lambda f, t: peak(f, 130 + 60 * g(t), .7), -3), -36))
@sound("water_lagoon", "city", loud=-36, loop=True)
def water_lagoon(r, k):
    """Warm water that hardly moves: a thin edge of a wave runs up the sand, stops, and sinks into it with a tiny hiss."""
    out = blank(30)
    for at in moments(r, 30, 12, .8):
        d = r.uniform(3.2, 5); k0 = d * r.uniform(.3, .42); two = []
        for c in (0, 1): j = k0 + r.uniform(-.25, .25); y = shape(noise(d, r, -2, False), lambda f, t: peak(f, np.interp(t, [0, j, d], [480, 1150, 2900]), .62) + .3 * peak(f, np.interp(t, [0, j, d], [240, 420, 500]), .6) * (t < j * 1.6), 1024); two.append(y * curve([(0, 0), (j, 1), (j * 1.5, .42), (d, 0)], d, "smooth") * (1 + .4 * drift(d, 15, r)))
        x = norm(np.stack(two, 1), -5) + .35 * sow(r, d, specks(r, 10, 2200, 5200, .0012), 240, .9, (-20, 0), lambda t: np.exp(-((t - j * 1.7) / (.22 * d)) ** 2)) + .25 * sow(r, d, bubbles(r, 10, 700, 2400, .008), 26, .9, (-20, 0), lambda t: np.exp(-((t - j * 1.2) / (.2 * d)) ** 2)); lay(out, x * [r.uniform(.4, 1.1), r.uniform(.4, 1.1)], at, r.uniform(-9, 0))
    return blend((cut(out, 160, 6500, 1), -30), (field(r, 30, lambda f, t: peak(f, 260, .6), -3), -44))
@sound("water_dock", "city", loud=-35, loop=True)
def water_dock(r, k):
    """Still dark water below a pier: single hollow slaps between the posts, drops that fall back, a rope that takes the strain."""
    out = blank(30); pool = [lap(r, r.uniform(.35, .8), 150 * 2 ** r.uniform(-.3, .5), 390 * 2 ** r.uniform(-.3, .4), .15, 8) for _ in range(14)]
    for at in moments(r, 30, 13): side = r.uniform(-.85, .85); [lay(out, pan(pool[r.integers(14)], np.clip(side + r.normal(0, .15), -1, 1)), at + j * r.uniform(.35, .75), r.uniform(-12, 0) - 5 * j) for j in range(r.integers(1, 4))]
    ropes = blank(30); [lay(ropes, pan(high(groan(r, r.uniform(.6, 1.6), r.uniform(70, 130), 6), 250), r.uniform(-.8, .8)), at, r.uniform(-12, 0)) for at in moments(r, 30, 5)]; return inside(blend((cut(around(out, lambda x: bell(x, 260, 5, 2)), 90, 2600), -27), (cut(sow(r, 30, bubbles(r, 18, 420, 1500, .014), 5, .8, (-18, 0)), 300, 3000), -37), (cut(ropes, 250, 2200), -42), (field(r, 30, lambda f, t: peak(f, 170, .7), -3), -45)), .35, 1, t60=1.5, dark=.6, size=.4, before=.008, seed="pier")

# ---------------------------------------------------------------- people

SOLES = dict(boot=(1.0, 1.0, .5, .085), shoe=(.55, .85, .4, .07), sandal=(.3, .4, .8, .05), bare=(.35, .12, .5, .045))
def foot(r, sole="shoe"):
    """One step on stone: the heel, then the ball of the foot, then a bit of sand under it."""
    w, heel, toe, gap = SOLES[sole]; x = blank(.34); put(x, struck([(r.uniform(88, 130), .06, w * .7), (r.uniform(190, 280), .045, w), (r.uniform(420, 680), .03, heel * .8), (r.uniform(1000, 1900), .016, heel * .5)], .16, r, .0016)); put(x, band(noise(.05, r, -1), 260, 2900, 1) * decay(.05, .04, .0022)[:, None] * heel * 1.7)
    d = r.uniform(.07, .13); put(x, band(noise(d, r, -1), 700, 4600, 1) * (np.sin(np.linspace(0, np.pi, n(d))) ** 1.5)[:, None] * toe, gap * r.uniform(.8, 1.3)); return x.mean(1)
def walker(out, r, at, sole="shoe", near=4.0, loud=0.0, pace=None, long=20.0):
    """Somebody goes by: comes nearer, passes and is gone, with a pace of his own. near: meters at the nearest point."""
    pace = pace or r.uniform(1.6, 2.1); v = pace * .72 * r.choice([-1, 1]); feet = [foot(r, sole) for _ in range(6)]; t = -long / 2; i = 0
    while t < long / 2: d = np.hypot(near, v * t); lay(out, pan(low(feet[i % 2 + 2 * r.integers(3)], 11000 / (1 + d / 9), 1), float(v * t / d * .9)), at + t, loud - 26 * np.log10(1 + d / 3) + r.uniform(-2.5, 1)); t += r.normal(1, .035) / pace; i += 1
def say(r, parts, base, lady=False, effort=.6, breath=.16):
    """Syllables, but no word. parts: (start, length, pitch at the start, pitch at the end, vowel, level); the pitches are parts of base."""
    s = max(p[0] + p[1] for p in parts) + .08; env, tone, says = [(0, 0)], [], []
    for at, d, p, q, v, a in parts: at = max(at, env[-1][0] + .004); d = max(d, .05); env += [(at, .02), (at + min(.05, d * .3), a), (at + d * .7, a * .8), (at + d - .002, .02)]; tone += [(at, base * p), (at + d * .9, base * q)]; says += [(at, v[0]), (at + d * .8, v[-1])]
    return norm(shelf(shelf(voice(r, curve(tone, s, "smooth"), says, s, lady, effort, breath), 850, 10 * effort), 260, -5 * effort, False) * curve(env + [(s, 0)], s), -4)
def call_(r, kind, lady=False):
    """What one person throws over a street. hawk: a seller who sings his ware. order: a drawn word and a short one. laugh, hey: what they say. child: two or three bright notes."""
    if kind == "order": return say(r, [(0, r.uniform(.35, .7), 1, 1.12, "aA", .8), (r.uniform(.85, 1.1), .2, 1.45, 1.1, "a", 1)], r.uniform(150, 190), lady, 1, .3)
    if kind == "hey": return say(r, [(0, r.uniform(.16, .4), r.uniform(1, 1.2), r.uniform(.75, .95), r.choice(["ei", "a", "Oa", "o"]), 1)] + ([(.42, r.uniform(.15, .3), .95, .8, r.choice(["a", "@", "o"]), .7)] if r.random() < .5 else []), r.uniform(290, 380) if lady else r.uniform(170, 240), lady, .85, .2)
    if kind == "laugh": m = r.integers(4, 9); d = r.uniform(.14, .19); return say(r, [(i * d * r.uniform(.94, 1.06), d * .6, 1.25 - .06 * i, 1.12 - .06 * i, r.choice(["a", "e", "@"]), 1 - .09 * i) for i in range(m)], r.uniform(270, 380) if lady else r.uniform(140, 210), lady, .45, .55)
    if kind == "child": x = say(r, [(0, r.uniform(.1, .25), 1, 1.25, r.choice(["i", "a", "e"]), .9), (.3, r.uniform(.15, .45), 1.3, r.uniform(.85, 1.1), r.choice(["a", "i", "ei"]), 1)] + ([(.8, .2, 1.1, .9, "a", .7)] if r.random() < .5 else []), r.uniform(270, 340), True, .7, .22); return speed(x, 1.3)
    turn = r.choice([1.0, 1.122, 1.189, 1.335, .891], 6); parts = []; t = 0
    for i in range(r.integers(3, 6)): d = r.uniform(.13, .26); parts.append((t, d, turn[i], turn[i] * r.uniform(.97, 1.03), r.choice(["a", "o", "e", "i", "A"]), r.uniform(.7, 1))); t += d + r.uniform(.02, .08)
    return say(r, parts + [(t, r.uniform(.5, 1.0), 1.335 * r.uniform(.98, 1.02), r.choice([.84, 1, 1.12]), r.choice(["ao", "e", "ai", "O"]), 1)], r.uniform(290, 370) if lady else r.uniform(165, 225), lady, .85, .2)
def babble(r, s, voices=12, people=60, effort=.3, near=3800, wide=.95, ladies=.5, pace=4.6):
    """People who talk, all at different times. The low tones of the chest do not carry, so they are taken off, and what makes speech is lifted."""
    return cut(around(many(r, [fade(talk(r, float(s), r.random() < ladies, effort * r.uniform(.6, 1.4), pace), .05, .05) for _ in range(voices)], people, s, near * 1.35, wide), lambda x: shelf(x, 900, 10)), 210) * (1 + .38 * np.stack([sway(r, s, .7)(time(s)), sway(r, s, .7)(time(s))], 1)).astype(np.float32)
def talkers(r, s, count, tone=(1200, 3200), effort=.35, ladies=.5, pace=4.6):
    """A few people whom one could almost understand, each says something and falls silent again."""
    def one(i): d = r.uniform(2.5, 6.5); return high(shelf(talk(r, d, r.random() < ladies, effort * r.uniform(.7, 1.5), pace), 900, 10), 200) * np.sin(np.linspace(0, np.pi, n(d))) ** .5
    return scatter(r, s, count, one, .9, (-13, -1), tone)
def scatter(r, s, count, make, wide=.9, levels=(-14, 0), near=(1200, 6000), loose=.9):
    """Single things all over the place, none like the other: make(i) gives each of them, near how dull the far and how clear the close ones are."""
    out = blank(s)
    for i, at in enumerate(moments(r, s, count, loose)): u = r.random(); lay(out, pan(low(make(i), near[0] * (near[1] / near[0]) ** u, 1), r.uniform(-wide, wide)), at, levels[0] + (levels[1] - levels[0]) * u)
    return out

# ---------------------------------------------------------------- things

def mono(x): return x.mean(1) if x.ndim == 2 else x
def door(r):
    x = blank(1.6); at = 0
    if r.random() < .5: at = r.uniform(.4, .8); put(x, stereo(high(groan(r, at, r.uniform(90, 170), 6), 350)), 0, -13)
    put(x, struck([(r.uniform(75, 105), .16, 1), (r.uniform(150, 210), .12, .9), (r.uniform(290, 380), .08, .5), (r.uniform(560, 800), .05, .3)], .3, r, .0015), at); put(x, band(noise(.05, r, -1), 250, 3000, 1) * decay(.05, .04, .001)[:, None], at, 1); put(x, stereo(knock(r, 1500, .008)), at + r.uniform(.03, .07), -12); return trim(x.mean(1), -50)
def bounce(r, make, first=.16, times=5, less=4.0, shrink=.72):
    """Something falls and jumps a few times, always quicker and lower."""
    x = blank(first * 5 + 1.2); at, gap = 0.0, first * r.uniform(.8, 1.2)
    for i in range(times): put(x, make(i), at, -less * i + r.uniform(-1, 1)); at += gap; gap *= shrink * r.uniform(.9, 1.1)
    return trim(x.mean(1), -50)
def pot(r): f = r.uniform(420, 1300); m = [(q * r.uniform(.97, 1.03), r.uniform(.1, .35) / q ** .5, r.uniform(.3, 1) / q ** .7) for q in (1, 1.52, 2.31, 2.94, 4.1, 5.3)]; return bounce(r, lambda i: struck([(f * q, d, a * r.uniform(.5, 1)) for q, d, a in m], .5, r, .0008), .11, r.integers(1, 5), 5)
def coins(r, count=None): x = blank(1.4); [put(x, struck([(f * q, .16 / q, 1 / q) for q in (1, 1.58, 2.2)], .25, r, .0003), at, v) for f, at, v in ((r.uniform(2700, 4800), a, r.uniform(-12, 0)) for a in np.cumsum(r.exponential(.06, count or r.integers(3, 9))))]; return trim(x.mean(1), -50)
def crate(r): x = blank(1.1); d = r.uniform(.15, .5); s = band(noise(d, r, -2), 160, 1500, 1) * (np.sin(np.linspace(0, np.pi, n(d))) * (1 + .7 * drift(d, 30, r)))[:, None]; put(x, s, 0, -3); [put(x, stereo(knock(r, f, .03)), d + a, v) for f, a, v in ((r.uniform(110, 190), -.02, 2), (r.uniform(240, 400), r.uniform(0, .05), -5))]; return trim(x.mean(1), -50)
def hammer(r, kind="anvil", pitch=None):
    """anvil: iron on iron, and the hammer jumps once. nail: into wood. beam: a long piece of steel."""
    if kind == "nail": f = pitch or r.uniform(260, 420); return mono(struck([(f, .07, 1), (f * 2.1, .05, .7), (f * 3.7, .03, .45), (f * .45, .09, .8), (2600, .03, .25)], .2, r, .0005)) + np.pad(speck(r, 900, 5200, .004), (0, n(.2) - n(.02)))[:n(.2)] * 1.2
    f = pitch or (r.uniform(780, 1250) if kind == "anvil" else r.uniform(150, 290)); long = .7 if kind == "anvil" else 1.5; q = r.uniform(.96, 1.04, 8); m = [(f * a * b, long / (1 + .35 * i), c) for i, (a, b, c) in enumerate(zip((1, 1.48, 2.31, 2.76, 3.9, 5.1, 6.6, 8.3), q, (.7, 1, .8, .5, .5, .3, .2, .12)))]
    x = blank(long + .2); put(x, struck(m + [(170, .06, .8), (330, .05, .5)], long, r, .0004)); put(x, stereo(speck(r, 900, 6500, .003)), 0, 2)
    if kind == "anvil" and r.random() < .6: put(x, struck(m, long * .6, r, .0004), r.uniform(.12, .19), -11)
    return trim(x.mean(1), -52)
def saw_(r, strokes=6):
    """A hand saw in wood: every tooth is a small bite, the push is louder and higher than the pull."""
    x = blank(strokes * .62 + .5); at = 0
    for i in range(strokes * 2): push = i % 2 == 0; d = r.uniform(.24, .32); u = np.linspace(0, 1, n(d)); teeth = np.zeros(n(d)); f = (70 + 70 * np.sin(np.pi * u)) * (1.15 if push else .9); k = np.nonzero(np.diff(np.floor(np.cumsum(f * (1 + .5 * drift(d, 60, r))) / SR)))[0]; teeth[k] = r.uniform(.4, 1, len(k)); y = signal.oaconvolve(teeth, speck(r, 700, 4200, .0035))[:n(d)].astype(np.float32); y = shape(y, lambda g, t: peak(g, (1500 if push else 1050) * (1 + .5 * np.sin(np.pi * t / d)), .8) + .1, 512) * np.sin(np.pi * u) ** .6; put(x, stereo(y), at, 0 if push else -6); at += d + r.uniform(.02, .06)
    return norm(trim(x.mean(1), -50), -6)
def chain(r, d=1.6, rate=17, pitch=1.0):
    """A chain that runs over a wheel: link after link, faster and slower, each with a clink of its own."""
    x = blank(d + .4); t = 0
    while t < d: f = pitch * r.uniform(900, 2300); put(x, struck([(f, .07, 1), (f * 1.63, .05, .8), (f * 2.7, .035, .5), (f * .37, .05, .7)], .12, r, .0004), t, r.uniform(-9, 0)); t += r.gamma(9, 1 / 9) / (rate * (.55 + .45 * np.sin(np.pi * min(1, t / d) ** .7)))
    return x.mean(1)
def steam(r, d=1.4, tone=2300): y = shape(noise(d, r, -1, False), lambda f, t: peak(f, tone * np.interp(t, [0, .06, d], [.5, 1.1, .55]), .8) + .35 * peak(f, tone * .22, .7), 1024); return norm(y * curve([(0, 0), (.05, 1), (d * .5, .55), (d, 0)], d, "smooth") * (1 + .25 * drift(d, 28, r)), -5)
def motor(r, d=3.0, pitch=62, up=1.35, rough=.5):
    """A heavy winch: the drive climbs to its speed, holds it and runs down; the teeth of its wheels strike one another, never quite evenly."""
    v = curve([(0, .4), (d * .22, up), (d * .7, up * .97), (d, .35)], d, "smooth") * (1 + .012 * drift(d, 7, r)); f = pitch * v; x = band(saw(f, r.random()) * .5 + pulse(f * 3.02, .3) * .32, 110, 1300, 1); at = np.nonzero(np.diff(np.floor(np.cumsum(f * .55 * (1 + .25 * drift(d, 40, r))) / SR)))[0]; clatter = np.zeros(n(d), np.float32)
    for g in (knock(r, r.uniform(380, 620), .005), knock(r, r.uniform(800, 1300), .004), speck(r, 900, 3000, .003)): tr = np.zeros(n(d)); w = r.random(len(at)) < .5; tr[at[w]] = r.uniform(.2, 1, w.sum()); clatter += signal.oaconvolve(tr, g)[:n(d)].astype(np.float32)
    y = norm(x, -6) * (1 + .3 * np.sin(phase(f * .25))) + rough * norm(clatter, -3) + rough * .25 * norm(band(noise(d, r, -2, False), 300, 1500, 1), -6) * v; return norm(y * curve([(0, 0), (.12 * d, .4), (d * .3, 1), (d * .75, .9), (d, 0)], d, "smooth"), -5)
def weld(r, d=1.6):
    """An arc that eats steel: a hundred small snaps a second, uneven, with a wet hiss, and it goes out for a moment."""
    t = time(d); gate = np.clip(np.interp(t, np.linspace(0, d, 24), r.uniform(-.25, 1, 24)) * 3, 0, 1); tr = np.zeros(n(d)); k = np.cumsum(r.gamma(3, 1 / 3, int(d * 130)) / 105); k = k[k < d - .01]; tr[(k * SR).astype(int)] = r.pareto(2.2, len(k)) + .3; y = signal.oaconvolve(tr, speck(r, 1300, 5200, .0016))[:n(d)] + .35 * band(noise(d, r, -1, False), 1500, 5000, 1); return norm(np.tanh(y * 1.5).astype(np.float32) * gate * curve([(0, 0), (.02, 1), (d - .05, 1), (d, 0)], d), -6)
def rockdrill(r, d=3.0, rate=17, pitch=125):
    """A hammer drill as tall as a man, some way off: blows so quick that they almost become a tone, and the rock that breaks under them."""
    x = np.zeros(n(d + .4)); hit = [mono(struck([(pitch * q * r.uniform(.96, 1.04), .05 / q ** .3, a) for q, a in ((1, 1), (1.9, .7), (3.3, .5), (5.9, .35), (9.5, .2))], .11, r, .0006)) for _ in range(6)]; grit = [speck(r, 700, 3600, .006) for _ in range(6)]; t = 0
    while t < d: v = np.interp(t, [0, .3, d - .3, d], [.55, 1, 1, .5]); i = n(t); h, g = hit[r.integers(6)], grit[r.integers(6)]; a = r.uniform(.6, 1); x[i:i + len(h)] += h * a; x[i:i + len(g)] += g[:len(x) - i] * a * 1.3; t += r.normal(1, .06) / (rate * v)
    return norm((x * curve([(0, .3), (.3, 1), (d - .1, .9), (d + .4, 0)], n(d + .4) / SR)).astype(np.float32), -4)
def cloth(r, d=2.4, large=1.0):
    """A banner in the wind: it fills with a dull blow, runs through its length, and its end snaps."""
    x = blank(d + .3); t = 0
    while t < d - .2: a = r.uniform(.12, .3); y = shape(noise(a, r, -3, False), lambda f, u: peak(f, np.interp(u, [0, a], [170 / large, 520 / large]), .8), 512) * np.sin(np.linspace(0, np.pi, n(a))); v = r.uniform(-9, 0); put(x, stereo(norm(y, -6)), t, v); put(x, stereo(speck(r, 700 / large, 2400 / large, .009)), t + a * .75, v - 8); t += r.uniform(.14, .5)
    return x.mean(1)

# ---------------------------------------------------------------- beasts

def note(r, d, tones, buzz=0.0, second=.18, rate=90):
    """One whistle of a bird, along a line of pitches."""
    f = curve([(i * d / (len(tones) - 1), v) for i, v in enumerate(tones)], d, "exp"); u = np.linspace(0, 1, n(d)); p = phase(f * (1 + .004 * drift(d, 30, r))); return ((np.sin(p) + second * np.sin(2 * p + 1)) * np.sin(np.pi * u ** .8) ** .8 * (1 - buzz * (.5 + .5 * np.sin(2 * np.pi * rate * u * d)))).astype(np.float32)
def bird(r, kind, key=1.0):
    """A phrase of one bird, never twice the same. key: the build of this one bird."""
    x = np.zeros(n(4.5), np.float32); at = 0.0
    def add(y, t, v=1.0): i = n(t); e = min(len(x), i + len(y)); x[i:e] += y[:max(0, e - i)] * v
    u = lambda a, b: r.uniform(a, b) * key
    if kind == "sparrow":
        for _ in range(r.integers(2, 7)): d = r.uniform(.05, .1); add(note(r, d, [u(2900, 3400), u(4300, 5200), u(3000, 3700)], .35, .3, r.uniform(80, 160)), at, r.uniform(.5, 1)); at += r.uniform(.17, .42)
    elif kind == "thrush":
        for _ in range(r.integers(3, 7)): d = r.uniform(.1, .32); f = u(1500, 2600); add(note(r, d, [f, f * r.uniform(.88, 1.15), f * r.uniform(.8, 1.2), f * r.uniform(.9, 1.1)], .1, .1, 25), at, r.uniform(.5, 1)); at += d + r.uniform(.03, .16)
        for _ in range(r.integers(0, 7)): add(note(r, .04, [u(3300, 5200), u(3300, 5200)], 0, .1), at, r.uniform(.1, .3)); at += r.uniform(.045, .08)
    elif kind == "tit":
        a, b = u(4300, 4900), u(3300, 3700)
        for _ in range(r.integers(3, 6)): add(note(r, .1, [a, a * .97, a], .1), at); add(note(r, .13, [b * 1.04, b, b * .98], .1), at + .14, .8); at += r.uniform(.28, .31)
    elif kind == "finch":
        m = r.integers(9, 15); f, gap = u(4900, 5500), .16
        for i in range(m): d = gap * .62; add(note(r, d, [f * 1.12, f * .82, f * .9], .2), at, .4 + .6 * i / m); at += gap; gap = max(.065, gap * .9); f *= .955
        add(note(r, .2, [f * 1.1, f * 1.7, f * .95], .3), at + .02, .9)
    elif kind == "dove":
        song = [(r.uniform(.14, .24), 1, 1.05, .6), (r.uniform(.4, .6), r.uniform(1.10, 1.18), 1.05, 1), (r.uniform(.3, .42), .98, .95, .8), (.2, 1.02, .97, .6)]
        for d, a, b, v in (song + song * (r.random() < .5))[:r.integers(3, 8)]: add(note(r, d, [470 * key * a, 470 * key * b], 0, .06) + .02 * band(noise(d, r, -1, False), 300, 1200, 1), at, v); at += d + r.uniform(.05, .14)
    elif kind == "warbler":
        k = r.uniform(13, 21); f = u(3900, 5300); m = int(k * r.uniform(.6, 1.6))
        for i in range(m): add(note(r, .8 / k, [f * 1.14, f * .86, f], .1), at, np.sin(np.pi * (i + 1) / (m + 1)) ** .6); at += r.normal(1, .02) / k
    elif kind == "robin":   # thin glassy runs, each made anew, with long waits between
        for _ in range(r.integers(2, 5)): m = r.integers(3, 6); f = u(3000, 5600); d = r.uniform(.045, .12); add(note(r, d * m, [f * r.uniform(.72, 1.3) for _ in range(m + 1)], .05, .06, 30), at, r.uniform(.35, 1)); at += d * m + r.uniform(.04, .30)
    elif kind == "wings":   # one starts from a branch
        rate = r.uniform(13, 17)
        for i in range(r.integers(7, 14)): add(mono(band(noise(.05, r, -1), 500, 3200, 1)) * np.sin(np.linspace(0, np.pi, n(.05))) ** 2 * .5, at, .9 ** i); at += r.normal(1, .06) / rate
    elif kind == "crow":
        for _ in range(r.integers(1, 4)): d = r.uniform(.2, .34); f = curve([(0, 520 * key), (d * .3, 610 * key), (d, 430 * key)], d, "smooth") * (1 + .12 * drift(d, 60, r)); y = saw(f, r.random()) + 1.6 * noise(d, r, -1, False); add(norm(shape(y, lambda g, t: peak(g, 1350, .35) + .4 * peak(g, 2700, .3), 512) * np.sin(np.linspace(0, np.pi, n(d))) ** .6, -2), at, r.uniform(.6, 1)); at += d + r.uniform(.16, .4)
    return trim(x, -46)
def cricket(r, f, beats): return sum(np.pad(note(r, .013, [f * 1.01, f, f * .99], 0, .04) * v, (n(i / 33), n(beats / 33 + .02) - n(i / 33) - n(.013)))[:n(beats / 33)] for i, v in zip(range(beats), (.5, .8, 1, .9, .8)))
def frog(r, f):
    d = r.uniform(.2, .34); tr = np.zeros(n(d)); k = np.cumsum(r.normal(1, .04, 40)) / r.uniform(34, 42); k = k[k < d - .02]; tr[(k * SR).astype(int)] = 1; y = signal.oaconvolve(tr, mono(struck([(f, .035, 1), (f * 2.02, .025, .7), (f * 3.3, .015, .25)], .06, r, .001)))[:n(d)]; return norm(y.astype(np.float32) * np.sin(np.linspace(0, np.pi, n(d))) ** .5, -3)

# ---------------------------------------------------------------- the quarters

STREET = dict(t60=1.15, dark=.6, size=.42, before=.012, seed="street"); LANE = dict(t60=.7, dark=.7, size=.2, before=.005, seed="lane"); COURT = dict(t60=2.0, dark=.4, size=.45, before=.012, seed="court"); SQUARE = dict(t60=2.3, dark=.65, size=.95, before=.045, seed="square"); SHOP = dict(t60=1.0, dark=.5, size=.35, before=.008, seed="shop"); YARD = dict(t60=1.6, dark=.6, size=.8, before=.03, seed="yard"); PIT = dict(t60=2.6, dark=.7, size=.9, before=.03, seed="pit")
def town(r, s, a=95, b=330, rate=.12): g = gust(r, s, rate); return field(r, s, lambda f, t: (peak(f, a, .55) + .5 * peak(f, b * 1.3 ** g(t), .6)) * (.6 + .4 * g(t)), -3)
def fountain(r, s, tone=700): g = sway(r, s, 1.1, .7, 1); return cut(sow(r, s, bubbles(r, 110, tone * .6, tone * 3.6, .008), 260, .55, (-24, 0), g) + .6 * cut(sow(r, s, specks(r, 14, 1200, 3800, .003), 900, .7, (-26, 0), g), 500, 6000), 260, 6500)
@sound("city_far", "city", loud=-32, loop=True)
def city_far(r, k):
    """A whole city from high above. No single thing is left of it: a wide hum of a thousand engines, none on the same tone, traffic that swells and fades far below, and a breath of all the voices."""
    t = time(30); hum_ = sum(pan(np.sin(2 * np.pi * (round(f * 30) / 30 * t + .35 * sway(r, 30, .3)(t))).astype(np.float32) * sway(r, 30, .16, 0, 1)(t) ** 2 * (110 / f) ** .6, r.uniform(-.9, .9), False) for f in np.concatenate([r.uniform(66, 180, 18), r.uniform(180, 440, 22)])); ways = blank(30)
    for at in moments(r, 30, 13): d = r.uniform(3.5, 7.5); c = r.uniform(260, 620); y = shape(noise(d, r, -3, False), lambda f, u: peak(f, c * np.interp(u, [0, d * .5, d], [1.15, 1, .82]), .38), 4096) * np.sin(np.linspace(0, np.pi, n(d))) ** 3; lay(ways, pan(y, np.linspace(-1, 1, n(d)) * r.choice([-.9, .9])), at, r.uniform(-10, 0))
    g = gust(r, 30, .17); low_ = field(r, 30, lambda f, t: (peak(f, 92, .5) * (.35 + .65 * g(t)) + .6 * peak(f, 230 * 1.5 ** g(t + 6), .5) * (.2 + .8 * g(t + 6))), -3); single = scatter(r, 30, 14, lambda i: (hammer(r, "beam", r.uniform(170, 420)), door(r), crate(r), call_(r, "hey", bool(i % 3)), norm(steam(r, r.uniform(.5, 1.5), 1300)) * .5)[i % 5], .95, (-13, 0), (420, 1100))
    return blend((low_, -28), (hum_.astype(np.float32), -31), (ways, -28), (inside(cut(babble(r, 30, 8, 90, .5, 900), 180, 1100), .8, .4, **SQUARE), -35), (inside(cut(single, 130), 1, .1, t60=3.2, dark=.8, size=1, before=.06, seed="below"), -36))
@sound("city_street", "city", loud=-31, loop=True)
def city_street(r, k):
    """A street of a decent quarter: people on their way, each with his own pace, two or three who talk as they pass, a door now and then."""
    out = blank(30); [walker(out, r, at, ("shoe", "boot", "shoe", "sandal")[i % 4], (3, 8, 5, 14, 9, 4, 18, 11)[i], 0) for i, at in enumerate(moments(r, 30, 8))]
    return blend((inside(cut(out, 110), .28, 1, **STREET), -27), (inside(talkers(r, 30, 8), .45, .8, **STREET), -31), (inside(babble(r, 30, 10, 30, .3, 2400), .6, .6, **STREET), -35), (inside(scatter(r, 30, 6, lambda i: door(r), .9, (-16, -4), (700, 3000)), .5, .8, **STREET), -34), (cut(town(r, 30, 140, 380), 90), -44))
@sound("city_poor", "city", loud=-31, loop=True)
def city_poor(r, k):
    """Crowded lanes: everybody talks at once and over the others, children run through, somebody laughs, and there is always a pot that falls."""
    run = blank(30); [walker(run, r, at, r.choice(["bare", "sandal"]), r.uniform(2, 7), r.uniform(-6, 0), r.uniform(3.2, 4.2), 9) for at in moments(r, 30, 5)]; [walker(run, r, at, r.choice(["sandal", "bare", "shoe"]), r.uniform(1.5, 9), r.uniform(-6, 0)) for at in moments(r, 30, 8)]
    kids = scatter(r, 30, 17, lambda i: call_(r, r.choice(["child", "child", "laugh"]), True), .9, (-15, -2), (1100, 3600)); near = scatter(r, 30, 13, lambda i: call_(r, r.choice(["hey", "laugh", "hey"]), bool(i % 2)), .9, (-14, -2), (900, 3000)); return blend((inside(babble(r, 30, 16, 60, .5, 3200, .95, .5, 5.2), .35, .8, **LANE), -29), (inside(talkers(r, 30, 14, (1500, 4200), .55, .5, 5.4), .35, .8, **LANE), -30), (inside(kids, .5, .8, **LANE), -33), (inside(near, .5, .8, **LANE), -33), (inside(cut(run, 130), .3, 1, **LANE), -32), (inside(scatter(r, 30, 22, lambda i: pot(r) if i % 3 else crate(r), .9, (-18, 0), (1200, 6000)), .35, .9, **LANE), -32), (inside(cut(babble(r, 30, 6, 90, .5, 1100), 200, 1100), .6, .5, **STREET), -36))
@sound("city_rich", "city", loud=-34, loop=True)
def city_rich(r, k):
    """Quiet courts of marble: a fountain on the left, a smaller one farther off on the right, and somebody in soft soles who has time."""
    steps = blank(30); [walker(steps, r, at, r.choice(["sandal", "shoe"]), r.uniform(4, 11), r.uniform(-4, 0), r.uniform(1.35, 1.7)) for at in moments(r, 30, 4)]; return blend((inside(fountain(r, 30, 620) * [1, .45], .35, .8, **COURT), -30), (inside(cut(fountain(r, 30, 1050), 300, 3200, 1) * [.25, 1], .7, .4, **COURT), -38), (inside(cut(steps, 140, 4200, 1), .6, .8, **COURT), -37), (inside(cut(babble(r, 30, 5, 10, .15, 1500), 200, 1500), .9, .2, **COURT), -45), (cut(town(r, 30, 160, 300), 110), -48))
@sound("city_plaza", "city", loud=-31, loop=True)
def city_plaza(r, k):
    """A large open square: a sea of voices without a middle, soles on slabs, and walls so far away that they answer late."""
    feet = [high(low(foot(r, s), 5000, 1), 170) for s in ("shoe", "shoe", "boot", "sandal", "sandal", "shoe", "boot", "shoe")]; g = gust(r, 30, .2, .7); return blend((inside(babble(r, 30, 18, 110, .45, 2600), .5, .7, **SQUARE), -28), (inside(talkers(r, 30, 16, (1000, 2800), .45), .55, .8, **SQUARE), -29), (inside(sow(r, 30, feet, 17, .95, (-28, 0), lambda t: .4 + .6 * g(t)), .3, .9, **SQUARE), -32), (inside(scatter(r, 30, 16, lambda i: call_(r, ("hey", "laugh", "child", "hey")[i % 4], bool(i % 2)), .95, (-16, -3), (700, 2200)), .9, .5, **SQUARE), -36), (cut(town(r, 30, 140, 300), 90), -42))
@sound("city_market", "city", loud=-31, loop=True)
def city_market(r, k):
    """Sellers who sing their wares, each with his own call and his own patience, over a crowd that bargains; coins on wood, crates that are pushed about."""
    calls = blank(30)
    for i, side in enumerate(r.permutation(np.linspace(-.9, .9, 7))):
        q = rng("hawker", i); tone = q.uniform(900, 4200); [lay(calls, pan(low(call_(q, "hawk", bool(i % 3 == 1)), tone, 1), float(side)), at, 6 * np.log2(tone / 4200) + r.uniform(-3, 0)) for at in moments(r, 30, r.integers(2, 5))]
    return blend((inside(calls, .55, .8, **STREET), -31), (inside(babble(r, 30, 16, 60, .5, 3000, .95, .5, 5), .35, .8, **STREET), -30), (inside(talkers(r, 30, 10, (1200, 3400), .5, .5, 5.2), .35, .8, **STREET), -32), (inside(scatter(r, 30, 24, lambda i: coins(r), .85, (-16, 0), (2600, 9000)), .2, 1, **STREET), -34), (inside(scatter(r, 30, 12, lambda i: high(crate(r), 110), .9, (-14, 0), (900, 4000)), .35, .9, **STREET), -33), (inside(scatter(r, 30, 9, lambda i: call_(r, ("hey", "laugh")[i % 2], bool(i % 2)), .9, (-14, -3), (900, 2800)), .5, .8, **STREET), -35))
@sound("city_palace", "city", loud=-34, loop=True)
def city_palace(r, k):
    """Halls of stone, larger than anybody needs. Two guards on their round, far apart, and every step comes back; banners move, and the air itself hums in the vaults."""
    hall = dict(t60=4.6, dark=.42, size=.95, before=.04, seed="palace"); steps = blank(30); [walker(steps, r, at, "boot", near, v, pace, 26) for at, near, v, pace in ((r.uniform(0, 30), 9, 0, 1.55), (r.uniform(0, 30), 20, 0, 1.48))]
    flags = scatter(r, 30, 7, lambda i: cloth(r, r.uniform(1.6, 3), 1.2), .9, (-10, 0), (500, 1500)); t = lambda f, c: peak(f, c, .06); a = sway(r, 30, .13, 0, 1); b = sway(r, 30, .17, 0, 1); vault = field(r, 30, lambda f, u: a(u) * t(f, 98) + b(u) * t(f, 147) + a(u) * .7 * t(f, 221) + .12 * peak(f, 190, .7), -3, 8192)
    return blend((inside(cut(steps, 130), .42, .8, 160, **hall), -29), (inside(cut(flags, 110), .6, .7, **hall), -34), (vault, -40), (inside(scatter(r, 30, 3, lambda i: door(r), .8, (-8, 0), (400, 900)), 1, .1, **hall), -41), (inside(cut(babble(r, 30, 5, 8, .2, 900), 150, 900), 1, .05, **hall), -44))
@sound("city_traffic", "city", loud=-33, loop=True)
def city_traffic(r, k):
    """Hovering cars: no wheels and no engine, only air that is pressed aside and the thin electric song of the coils. Each passes once and is gone, the tone falls as it goes by."""
    out = blank(30)
    for at in moments(r, 30, 19):
        d = r.uniform(3.2, 7); near = r.uniform(5, 40); v = r.uniform(13, 30) * r.choice([-1, 1]); t = time(d) - d / 2; way = np.hypot(near, v * t); fall = 1 / (1 + np.gradient(way, 1 / SR) / 343); c = r.uniform(420, 900); grid = np.linspace(0, d, len(t))
        air = shape(noise(d, r, -2.5, False), lambda f, u: peak(f, c * np.interp(u, grid, fall), .75) + .3 * peak(f, c * 3.2 * np.interp(u, grid, fall), .6) * np.interp(u, grid, near / way), 2048); f = r.uniform(130, 250) * fall * (1 + .004 * drift(d, 5, r)); coil = partials(f, [.5, .3, .5, .2, .12, .3, .06], d, r, .3)
        lay(out, pan((air * 1.6 + coil * .10 * (1 + .2 * drift(d, 11, r))) * (near / way) ** 1.3 * np.sin(np.linspace(0, np.pi, len(t))) ** .8, v * t / way * .95), at, -14 * (near / 40) ** .7 + r.uniform(-3, 0))
    return blend((inside(out, .25, 1, **STREET), -28), (field(r, 30, lambda f, t: peak(f, 340, .6), -3), -44))
def smith(r, out, kind, side, pace, blows, rests, loud, tone):
    """One worker who hammers in his own rhythm: some blows, a look at the piece, some blows. Every blow meets the piece at another spot."""
    s = len(out) / SR; f = dict(anvil=r.uniform(700, 1150), nail=r.uniform(260, 420), beam=r.uniform(160, 270))[kind]; pool = [low(hammer(r, kind, f * r.uniform(.97, 1.03)), tone, 1) for _ in range(5)]; at = r.uniform(0, 3); end = at + s - 1.5
    while at < end:
        for i in range(r.integers(*blows)):
            if at < end: lay(out, pan(pool[r.integers(5)], side), at, loud + r.uniform(-7, 0)); at += r.normal(1, .06) / pace
        at += r.uniform(*rests)
@sound("city_works", "city", loud=-31, loop=True)
def city_works(r, k):
    """Workshops with open doors: three smiths who never fall into one beat, a saw across the lane, a grinder that throws sparks, and a big press that is felt more than heard."""
    out = blank(30); smith(r, out, "anvil", -.45, 1.9, (3, 7), (1.2, 3.2), 0, 5200); smith(r, out, "anvil", .7, 2.4, (4, 9), (1.8, 5), -9, 2300); smith(r, out, "beam", .2, 1.3, (2, 5), (2.5, 6), -7, 1900); smith(r, out, "nail", -.8, 3.1, (3, 6), (1, 4), -8, 3600)
    saws = scatter(r, 30, 4, lambda i: saw_(r, r.integers(4, 8)), .8, (-8, 0), (2200, 4800)); grind = blank(30)
    for at in moments(r, 30, 5): d = r.uniform(1.2, 2.8); g = curve([(0, .5), (d * .15, 1), (d * .8, .92), (d, .55)], d, "smooth"); wheel = r.uniform(420, 560); y = shape(noise(d, r, -1, False), lambda f, t: sum(v * peak(f, wheel * q * np.interp(t, [0, d * .15, d * .8, d], [.7, 1, .9, .6]), .07) for q, v in ((1, .7), (2.1, 1), (4.3, .7), (7.2, .4))) + .12 * peak(f, 3400, .7), 2048) * g * np.sin(np.linspace(0, np.pi, n(d))) ** .5 * (1 + .4 * drift(d, 14, r)); lay(grind, pan(y, r.uniform(-.7, .7)), at, r.uniform(-9, 0))
    press = blank(30); [lay(press, stereo(low(drum(r, 62, .7, .3, .2, 1, .4).mean(1), 420, 1)), at + r.normal(0, .05), r.uniform(-3, 0)) for at in np.arange(11) * 30 / 11]
    return blend((inside(cut(out, 130), .4, .9, **SHOP), -26), (inside(saws, .3, .9, **SHOP), -33), (inside(grind, .4, .8, **SHOP), -36), (inside(cut(press, 45), .5, .7, 90, **YARD), -34), (inside(babble(r, 30, 6, 16, .5, 2200), .6, .6, **SHOP), -40), (inside(scatter(r, 30, 9, lambda i: high(crate(r), 130) if i % 2 else weld(r, r.uniform(.4, 1.2)), .9, (-14, 0), (900, 4200)), .4, .8, **SHOP), -36))
@sound("city_port", "city", loud=-31, loop=True)
def city_port(r, k):
    """A harbor at work: cranes that lift, chains that run, containers that come down on steel, and far out the engines of ships that wait."""
    t = time(30); idle = blank(30)
    for p, w in ((41, -.7), (52, .6)): beat = 1 + .45 * np.sin(2 * np.pi * (round(p / 7 * 30) / 30 * t + .4 * sway(r, 30, .3)(t))); x = field(r, 30, lambda f, u: sum(peak(f, p * q, .07) / q ** .4 for q in (1, 2, 3, 4, 5, 6)) + .10 * peak(f, 260, .8), -2, 8192)[:, 0] * beat * sway(r, 30, .15, .35, 1)(t); idle += pan(x, w, False)
    cranes = scatter(r, 30, 6, lambda i: motor(r, r.uniform(3, 5.5), r.uniform(48, 85), r.uniform(1.2, 1.6), .7), .9, (-9, 0), (900, 3000)); chains = scatter(r, 30, 7, lambda i: chain(r, r.uniform(.9, 2.6), r.uniform(12, 21), r.uniform(.5, .9)), .9, (-13, 0), (1200, 4800)); boxes = scatter(r, 30, 7, lambda i: low(norm(hammer(r, "beam", r.uniform(95, 180)) * .6, -6), 1500, 1) if i % 2 else crate(r), .9, (-10, 0), (600, 2400)); creaks = scatter(r, 30, 5, lambda i: high(groan(r, r.uniform(.8, 2), r.uniform(50, 100)), 180), .8, (-9, 0), (900, 2600))
    return blend((idle, -32), (inside(cranes, .4, .8, **YARD), -29), (inside(chains, .35, .9, **YARD), -32), (inside(cut(boxes, 60), .6, .8, **YARD), -29), (inside(creaks, .5, .7, **YARD), -37), (inside(scatter(r, 30, 7, lambda i: call_(r, "hey"), .9, (-10, 0), (900, 2200)), .7, .6, **YARD), -38))
def ranks(r, s, times, men=26, sole="boot", loose=.012, tone=4200, kit=.5):
    """Many boots that come down as one, almost, and the straps and buckles that follow."""
    pool = [foot(r, sole) for _ in range(8)]; jingle = [mono(struck([(r.uniform(1800, 3600), .05, 1), (r.uniform(3600, 6200), .03, .6), (r.uniform(500, 900), .03, .8)], .08, r, .0005)) for _ in range(6)]; out = blank(s); places = r.uniform(-1, 1, men)
    for at, v, w in times:
        for p in places: lay(out, pan(low(pool[r.integers(8)], tone * r.uniform(.4, 1), 1), float(np.clip(w + .25 * p, -1, 1))), at + r.normal(0, loose), v - 10 + r.uniform(-7, 0))
        for _ in range(int(men * kit / 3)): lay(out, pan(jingle[r.integers(6)], float(np.clip(w + .25 * r.uniform(-1, 1), -1, 1))), at + .03 + r.exponential(.03), v - 26 + r.uniform(-8, 0))
    return out
@sound("city_barracks", "city", loud=-32, loop=True)
def city_barracks(r, k):
    """A drill yard between walls. A squad marches past, somewhere a voice that is used to being obeyed throws two syllables, and a whole rank answers: one stamp, one stroke of rifles against armor."""
    march = [(i / 1.93 + r.normal(0, .006), -22 * abs(i / 28 - 1) ** 1.6, i / 28 - 1) for i in range(57)]; x = ranks(r, 30, march, 22); drill = blank(30)
    for at, side, far_, v in ((3.5, -.5, 2400, -2), (11.8, .55, 1500, -7), (20.4, -.25, 1900, -5), (26.1, .8, 1000, -11)):
        lay(drill, pan(low(call_(r, "order"), far_, 1), side), at, v - 3); beat = at + r.uniform(1.45, 1.6); lay(drill, low(ranks(r, 2, [(.1, 0, side)], 30, "boot", .014, far_ * 1.6, 1), far_ * 2, 1), beat, v + 3)
        clack = blank(1); [put(clack, pan(knock(r, r.uniform(420, 900), .012), np.clip(side + r.uniform(-.25, .25), -1, 1)), .05 + r.normal(0, .012) + j * .42, r.uniform(-9, 0)) for _ in range(22) for j in (0, 1)]; lay(drill, low(clack, far_ * 2, 1), beat + .5, v - 5)
    return blend((inside(cut(x, 100), .3, .9, **YARD), -30), (inside(cut(drill, 100), .6, .8, **YARD), -29), (inside(babble(r, 30, 6, 14, .4, 1600, ladies=.25), .7, .5, **YARD), -41), (inside(scatter(r, 30, 6, lambda i: low(hammer(r, "beam", r.uniform(240, 420)), 2500, 1), .9, (-14, 0), (900, 2600)), .6, .6, **YARD), -41), (cut(town(r, 30, 130, 300), 90), -46))
@sound("city_mine", "city", loud=-30, loop=True)
def city_mine(r, k):
    """A pit head. The great wheel turns and its bearing complains once in each round, the cage rattles in its guides, below a drill eats rock, steam is let off, haulers crawl past with their load."""
    t = time(30); turn = 30 / 13; wheel = field(r, 30, lambda f, u: (peak(f, 74, .3) + .5 * peak(f, 148, .25) + .22 * peak(f, 420, .6)) * (.7 + .3 * np.sin(2 * np.pi * u / turn)), -3, 4096); squeal = blank(30); [lay(squeal, pan(band(groan(r, r.uniform(.35, .55), r.uniform(120, 150), 7), 300, 3200, 1), -.35), i * turn + r.normal(0, .07), r.uniform(-10, 0)) for i in range(13)]
    rattle = sow(r, 30, [knock(r, 380 * 2 ** r.uniform(-.7, 1.2), .008) for _ in range(12)], 21, .4, (-22, 0), sway(r, 30, .3, 0, 1)); drills = scatter(r, 30, 5, lambda i: rockdrill(r, r.uniform(2.2, 4.8), r.uniform(14, 19), r.uniform(105, 150)), .7, (-6, 0), (900, 2600)); jets = scatter(r, 30, 6, lambda i: steam(r, r.uniform(.6, 2.2), r.uniform(1300, 2600)), .85, (-12, 0), (1800, 5200)); haul = blank(30)
    for at in moments(r, 30, 3): d = r.uniform(9, 12); m = motor(r, d, r.uniform(44, 60), 1.15, .8); lay(haul, pan(low(m, 1800, 1) * np.sin(np.linspace(0, np.pi, len(m))) ** 1.5, np.linspace(-1, 1, len(m)) * r.choice([-.9, .9])), at, r.uniform(-5, 0))
    return blend((wheel * (.75 + .25 * sway(r, 30, .4)(t))[:, None], -30), (inside(squeal, .5, .8, **YARD), -38), (inside(rattle, .4, .8, **YARD), -36), (inside(cut(drills, 70), .5, .8, **PIT), -29), (inside(jets, .35, .8, **YARD), -33), (inside(cut(haul, 70), .3, .9, **YARD), -31), (inside(cut(sow(r, 30, [knock(r, 240 * 2 ** r.uniform(-.8, 1.5), .012) for _ in range(12)], 7, .9, (-22, 0)), 90), .6, .6, **PIT), -39))
@sound("city_mine_idle", "city", loud=-33, loop=True)
def city_mine_idle(r, k):
    """The same place when nobody works. No machine at all: wind over the empty yard, a loose chain that knocks against its mast and a sheet of iron that complains. Before the gate stand men who have been waiting for long: they mutter low, one coughs, another shifts his feet."""
    g = gust(r, 30, .16, 1.1); links = blank(30); mast = blank(30); push = lambda at: 7 * (g(np.array([at]))[0] - .6)
    for at in moments(r, 30, 15): [lay(links, pan(low(chain(r, r.uniform(.15, .6), r.uniform(9, 17), r.uniform(.45, .7)), 3800, 1), .45 + r.uniform(-.06, .06)), at + j * r.uniform(.3, .6), r.uniform(-9, 0) + push(at)) for j in range(r.integers(1, 4))]; lay(mast, pan(low(hammer(r, "beam", 212 * r.uniform(.99, 1.01)), 1500, 1), .45), at + r.uniform(0, .3), r.uniform(-10, 0) + push(at))
    creak = scatter(r, 30, 5, lambda i: groan(r, r.uniform(.6, 1.7), r.uniform(26, 48)), .7, (-8, 0), (900, 2600)); cough = lambda i: say(r, [(j * r.uniform(.24, .34), .11, 1.05, .8, "@", 1 - .25 * j) for j in range(r.integers(1, 4))], r.uniform(110, 160), False, .9, 1.6)
    men = shelf(babble(r, 30, 12, 26, .22, 1500, .8, .15, 3.4), 420, 5, False); low_ = scatter(r, 30, 11, lambda i: shelf(high(talk(r, d := r.uniform(1.4, 4.5), False, r.uniform(.15, .32), 3.6), 140), 800, 6) * np.sin(np.linspace(0, np.pi, n(d))) ** .5, .75, (-10, 0), (700, 2400))
    return blend((blow(r, 30, 170, 520, g, .9, .8, howl=.5, holes=(294, 440, 587)), -33), (inside(men, .5, .7, **YARD), -36), (inside(low_, .45, .9, **YARD), -32), (inside(links, .4, .9, **YARD), -32), (inside(mast, .5, .8, **YARD), -35), (inside(cut(creak, 160), .6, .6, **YARD), -38), (inside(scatter(r, 30, 6, cough, .8, (-9, 0), (900, 3000)), .5, .8, **YARD), -37), (inside(cut(sow(r, 30, [low(foot(r, "boot"), 2400, 1) for _ in range(8)], 2.2, .8, (-18, 0)), 150), .4, .8, **YARD), -38))
@sound("city_site", "city", loud=-31, loop=True)
def city_site(r, k):
    """A building site: hammers on wood and on steel, an arc that hisses and goes out, and above all of it a crane that turns slowly and creaks."""
    out = blank(24); smith(r, out, "nail", -.6, 2.7, (3, 7), (1, 3), 0, 5000); smith(r, out, "nail", .75, 2.2, (2, 6), (1.5, 4), -7, 2200); smith(r, out, "beam", .1, 1.5, (2, 4), (2, 5), -5, 2600); arcs = scatter(r, 24, 6, lambda i: weld(r, r.uniform(.8, 2.2)), .8, (-9, 0), (2400, 6000))
    crane = scatter(r, 24, 4, lambda i: motor(r, r.uniform(3.5, 5.5), r.uniform(66, 88), 1.25, .5), .5, (-5, 0), (1100, 2200)); creak = scatter(r, 24, 8, lambda i: high(groan(r, r.uniform(.5, 1.5), r.uniform(75, 150), 7), 260), .6, (-9, 0), (1500, 3400)); return blend((inside(cut(out, 120), .32, .95, **STREET), -26), (inside(arcs, .25, .9, **STREET), -34), (inside(cut(crane, 150, 0, 3), .4, .8, **STREET), -36), (inside(creak, .5, .8, **STREET), -33), (inside(scatter(r, 24, 6, lambda i: call_(r, "hey", i == 2), .9, (-9, 0), (1000, 2600)), .6, .7, **STREET), -36), (inside(scatter(r, 24, 7, lambda i: high(crate(r), 100), .9, (-10, 0), (900, 3000)), .4, .8, **STREET), -34))

# ---------------------------------------------------------------- green places, and the night

GROVE = dict(t60=1.5, dark=.75, size=.7, before=.02, seed="grove")
def leaves(r, s, g, dry=0.0): return mold(sow(r, s, specks(r, 26, 1500 + 900 * dry, 4600 + 1500 * dry, .0032), 1500, .95, (-28, 0), lambda t: .05 + .95 * g(t) ** 1.5), lambda f, t: peak(f, 1700 * 1.9 ** g(t), .85) + .08, 1024) * (.25 + .75 * np.stack([g(time(s) + .5), g(time(s) - .5)], 1)).astype(np.float32)
def birds(r, s, perches):
    """Every bird has a branch of its own and comes back to it. perches: (kind, how many phrases, side, distance 0 to 1)."""
    out = blank(s)
    for kind, count, side, far_ in perches:
        key = r.uniform(.9, 1.12)
        for at in moments(r, s, count, .7): lay(out, pan(low(bird(r, kind, key), 9000 * .22 ** far_, 1), side, False), at, -17 * far_ + r.uniform(-4, 0))   # a whistle that reaches the ears at two times would cancel itself out
    return out
@sound("city_park", "city", loud=-34, loop=True)
def city_park(r, k):
    """Wind goes through the trees and they answer one after the other; a small brook on the right, and a few birds that do not care about anybody."""
    g = gust(r, 30, .17, 1.2); brook = cut(sow(r, 30, bubbles(r, 90, 480, 2200, .010), 95, .4, (-22, 0), sway(r, 30, .8, .4, 1)), 300, 4000) * [.35, 1]; return blend((leaves(r, 30, g), -30), (blow(r, 30, 220, 520, g, .8, .7, upper=.1), -39), (inside(brook, .2, .9, **GROVE), -35), (inside(birds(r, 30, (("thrush", 3, -.6, .25), ("tit", 2, .5, .4), ("sparrow", 3, -.2, .55), ("finch", 2, .8, .7), ("dove", 1, -.85, .8))), .45, .8, **GROVE), -37))
@sound("city_birds", "city", loud=-35, loop=True)
def city_birds(r, k):
    """Birds by day: a few close by, each with something else to say, now and then wings that leave a branch, and behind them the whole wood, so far away that only a glimmer of it is left."""
    near_ = (("thrush", 3, -.55, .3), ("robin", 4, .6, .25), ("sparrow", 5, .35, .35), ("sparrow", 3, -.8, .5), ("tit", 3, -.2, .45), ("finch", 2, .85, .5), ("warbler", 2, -.4, .5), ("dove", 2, .3, .75), ("wings", 3, -.1, .2)); g = gust(r, 40, .12, 1.4)
    far_ = [(("thrush", "robin", "sparrow", "finch", "robin", "warbler", "tit")[i % 7], int(r.integers(4, 8)), r.uniform(-1, 1), r.uniform(.75, 1.1)) for i in range(20)] + [("dove", 2, -.7, 1), ("crow", 1, .4, .95), ("crow", 1, -.5, 1.05)]
    return blend((inside(birds(r, 40, near_), .4, .9, **GROVE), -28), (inside(birds(r, 40, far_), 1, .3, **GROVE), -33), (leaves(r, 40, g), -42), (field(r, 40, lambda f, t: peak(f, 320, .7) * (.4 + .6 * g(t)), -3), -46))
@sound("city_night", "city", loud=-36, loop=True)
def city_night(r, k):
    """A warm night. Crickets, each with his own tone and his own patience, a whole field of them far off, one frog who tries again and again, and air that does not move much."""
    out = blank(30)
    for f, rate, side, far_ in ((4250, 1.9, -.5, .1), (4700, 2.3, .7, .35), (3850, 1.6, .2, .5), (4480, 2.1, -.9, .6), (4050, 1.75, .95, .75)):
        s_, sing, m = sway(r, 30, .13, 0, 1), sway(r, 30, 1, .7, 1), round(30 * rate)
        for i in range(m):
            at = i * 30 / m + r.normal(0, .012)
            if s_(at) > .25: lay(out, pan(low(cricket(r, f * (1 + .004 * np.sin(at / 4.77)), r.choice([3, 4, 4])), 7000 * .5 ** far_, 1), side, False), at, -13 * far_ + todb(sing(at)) + r.uniform(-2, 0))
    t = time(30); meadow = field(r, 30, lambda f, u: peak(f, 3300, .10) + .7 * peak(f, 2750, .08), 0) * np.stack([(.55 + .45 * np.sin(2 * np.pi * (q * t + sway(r, 30, .5, 0, 2)(t)))) * sway(r, 30, .2, .4, 1)(t) for q in (23, 26)], 1).astype(np.float32); frogs = blank(30)
    for f, side, far_, count in ((610, -.75, 0, 5), (480, .6, .6, 4)): [lay(frogs, pan(low(frog(r, f * r.uniform(.97, 1.03)), 3000 * .5 ** far_, 1), side), at + j * r.uniform(.42, .6), -12 * far_ + r.uniform(-4, 0)) for at in moments(r, 30, count) for j in range(r.integers(1, 4))]
    return blend((inside(out, .4, .9, **GROVE), -36), (meadow * (.35 + .65 * gust(r, 30, .13)(t))[:, None], -42), (inside(frogs, .5, .9, **GROVE), -37), (blow(r, 30, 170, 340, gust(r, 30, .1), 1.2, .7, upper=.06), -40), (leaves(r, 30, gust(r, 30, .12, 2.5)), -46))
@sound("city_lamps", "city", loud=-38, loop=True)
def city_lamps(r, k):
    """A town at night. The lamps hum, each a hair beside the tone of the next, one of them flickers; and now and then something far away, a gate, steps, a train of cars, that only the night lets through."""
    t = time(24); out = blank(24)
    for f, side in ((110, -.6), (110 + 1 / 6, .1), (110 - 5 / 24, .75)): lamp = sum(a * np.sin(2 * np.pi * (round(f * q * 24) / 24 * t + r.random() + .02 * sway(r, 24, 1.5)(t))) * sway(r, 24, .5, .5, 1)(t) for q, a in ((1, .4), (2, 1), (3, .35), (4, .5), (6, .28), (8, .16), (10, .1))); out += pan(lamp.astype(np.float32) * sway(r, 24, .18, .3, 1)(t), side, False)
    flick = sway(r, 24, 9, -1, 1)(t) * (sway(r, 24, .25, -1, 1)(t) > .3); buzz = sow(r, 24, specks(r, 8, 1500, 4000, .0015), 100, .1, (-10, 0), lambda u: np.clip(np.interp(u, t, flick), 0, 1)) * [.3, 1]
    far_ = blank(24); [lay(far_, pan(low(x, tone, 1), side), at, v) for x, tone, side, at, v in ((door(r), 900, -.7, 3.2, 0), (norm(hammer(r, "beam", 230)), 700, .8, 9.7, -9), (door(r), 600, .3, 17.9, -5), (norm(chain(r, .5, 9)), 1500, -.3, 13.4, -14))]; walker(far_, r, 6, "shoe", 25, 14, 1.7, 13); walker(far_, r, 20, "boot", 32, 14, 1.85, 11)
    d = 9; cars = pan(shape(noise(float(d), r, -3, False), lambda f, u: peak(f, 330 * np.interp(u, [0, d / 2, d], [1.1, 1, .88]), .5), 4096) * np.sin(np.linspace(0, np.pi, n(d))) ** 2, np.linspace(-.9, .7, n(d))); lay(far_, cars, 11, -6)
    return blend((cut(out, 90, 1800, 1), -32), (buzz, -46), (inside(cut(far_, 90), 1, .25, **SQUARE), -34), (cut(town(r, 24, 120, 260), 80), -38))

# ---------------------------------------------------------------- the state of the town

def chorus(r, s, voices, lines, base, ladies=.35, effort=.7, late=.03, sharp=.012, silent=.12, breath=.2):
    """The same line from many throats: each has its own pitch, comes a little early or late, and leaves out a phrase to breathe. lines: (time, parts for say())."""
    out = []
    for i in range(voices):
        lady = r.random() < ladies; own = base * (2 if lady else 1) * (1 + r.normal(0, sharp)); y = np.zeros(n(s), np.float32); lag = r.normal(0, late)
        for at, parts in lines:
            if r.random() < silent: continue
            x = say(r, [(a + r.normal(0, late * .5) if a else 0, d * r.uniform(.88, 1.05), p * (1 + r.normal(0, sharp)), q * (1 + r.normal(0, sharp)), v, w * r.uniform(.8, 1)) for a, d, p, q, v, w in parts], own, lady, effort * r.uniform(.8, 1.15), breath); k = (n(at + lag) + np.arange(len(x))) % len(y); y[k] += x
        out.append(y)
    return out
def shouts(r, s, rate, tone=2600, when=None): return cut(sow(r, s, [call_(r, "hey", bool(i % 2)) for i in range(18)], rate, .95, (-20, 0), when), 200, tone, 1)
def stamps(r, s, beats, feet=60, loose=.03, tone=2600):
    pool = [low(foot(r, k), tone, 1) for k in ("boot", "boot", "bare", "shoe", "boot", "boot")]; out = blank(s)
    for at, v in beats: [lay(out, pan(pool[r.integers(6)], r.uniform(-.95, .95)), at + r.normal(0, loose), v + r.uniform(-12, 0)) for _ in range(feet)]; d = .34; lay(out, band(noise(d, r, -3), 70, 260, 1) * (decay(d, .3, .012) * 2.2)[:, None], at, v + 6)
    return out
@sound("city_strike", "city", loud=-27, loop=True)
def city_strike(r, k):
    """Thousands of Reds on the squares. A slow call of the men, an answer a third higher from all of them, two stamps, and iron on iron. They have time. The walls give everything back."""
    call = [(0, .95, .94, 1.0, "OA", 1)]; answer = [(0, .62, 1.189, 1.189, "a", 1), (.62, .5, 1.12, .98, "aO", .9)]; men = chorus(r, 24, 12, [(3 * i, call) for i in range(8)], 146.8, .1, .85, .045); all_ = chorus(r, 24, 20, [(3 * i + 1.0, answer) for i in range(8)], 146.8, .5, .95, .05); beats = [(3 * i + b + r.normal(0, .012), v + r.uniform(-1.5, 0)) for i in range(8) for b, v in ((0, -7), (2.0, 0), (2.42, -2))]; iron = blank(24)
    pool = [low(x, 3600, 1) for x in [hammer(r, "beam", r.uniform(320, 760)) for _ in range(6)] + [pot(r) for _ in range(4)]]; [lay(iron, pan(pool[r.integers(10)], r.uniform(-.95, .95)), at + r.normal(0, .035), r.uniform(-15, 0) + v) for at, v in beats if v > -6 for _ in range(9)]
    return blend((inside(cut(many(r, men, 260, .22, 2400), 95), .55, .7, 160, **SQUARE), -27), (inside(cut(many(r, all_, 420, .25, 2700), 110), .55, .7, 160, **SQUARE), -25), (inside(cut(stamps(r, 24, beats, 70), 55), .4, .9, 120, **SQUARE), -27), (inside(iron, .5, .7, **SQUARE), -33), (inside(shouts(r, 24, 5, 2200), .8, .5, **SQUARE), -38), (inside(babble(r, 24, 8, 80, .7, 1700), .8, .4, **SQUARE), -39))
@sound("city_tense", "city", loud=-34, loop=True)
def city_tense(r, k):
    """Before it breaks. The town holds its breath: shutters are down, hardly any wind. Three times, streets away, something: a shout, running feet, a pane of glass."""
    far_ = dict(t60=3.0, dark=.7, size=.9, before=.05, seed="streets"); g = gust(r, 30, .1, 1.3); out = blank(30); lay(out, pan(low(call_(r, "hey"), 1000, 1), -.6), 4.6, -9); lay(out, pan(low(call_(r, "hey"), 800, 1), -.35), 6.1, -13); lay(out, pan(low(call_(r, "order"), 800, 1), .7), 22.4, -11); run = blank(30); walker(run, r, 13.2, "shoe", 16, 0, 3.3, 7); walker(run, r, 13.9, "boot", 18, -2, 3.0, 6)
    panes = blank(3); [put(panes, pan(mono(glass(r, r.uniform(1700, 5200), r.uniform(.08, .5), .2)), r.uniform(-.2, .6)), .02 + r.gamma(1.5, .16), r.uniform(-20, -2)) for _ in range(34)]; put(panes, high(noise(.05, r, 0), 1500) * decay(.05, .04)[:, None], 0, 2); lay(out, low(panes, 2400, 1), 17.3, -14); lay(out, pan(low(door(r), 800, 1), .4), 27.0, -9)
    t = time(30); swell = lambda at, w: np.exp(3.2 * (np.cos(2 * np.pi * (t - at) / 30) - 1) / w ** 2); dread = 0   # the tone is not always there: it comes up slowly before each of the three, and is gone again
    for f, a, late in ((73.4, .25, 0), (146.8, .8, 0), (147.7, .5, .8), (155.6, .55, 2.0), (220, .5, 1), (293.7, .32, 1.6), (311.1, .2, 2.4)): dread = dread + a * np.sin(2 * np.pi * (round(f * 30) / 30 * t + r.random())) * (.9 * swell(2.5 + late, .62) + swell(15.0 + late, .5) + .7 * swell(24.5 + late, .45))
    shut = scatter(r, 30, 4, lambda i: groan(r, r.uniform(.5, 1.2), r.uniform(38, 60), 6), .8, (-9, 0), (700, 1900))
    return blend((inside(cut(out, 150), .9, .35, **far_), -32), (inside(cut(run, 180, 2200, 1), .8, .3, **far_), -36), (cut(blow(r, 30, 150, 380, g, 1.4, .75, howl=.45, holes=(294, 441), rough=.2), 80), -36), (inside(stereo(dread.astype(np.float32)), .8, .6, 60, **far_), -40), (inside(cut(shut, 170), .8, .4, **far_), -40), (inside(cut(sow(r, 30, [low(knock(r, 420 * 2 ** r.uniform(-.7, 1), .01), 1800, 1) for _ in range(9)], .6, .9, (-16, 0)), 150), .8, .4, **far_), -43))
SONG = [((0, 1.5, 7), (1.5, .5, 3), (2, 1, 5), (3, 1, 2)), ((0, 2, 3), (2, 1.3, 0)), ((0, 1.5, 7), (1.5, .5, 7), (2, 1, 10), (3, 1, 5)), ((0, 3, 7),), ((0, 1.5, 12), (1.5, .5, 10), (2, 1, 7), (3, 1, 3)), ((0, 2, 5), (2, 1.3, 2)), ((0, 1, 3), (1, 1, 5), (2, 1, 3), (3, 1, 2)), ((0, 3.2, 0),)]
def sung(r, bars, beat, vowels, level=1.0): half = lambda k: 2 ** (k / 12); return [(i * 4 * beat, [(a * beat, d * beat * .92, half(p) * .97, half(p), vowels[(i + j) % len(vowels)], level) for j, (a, d, p) in enumerate(bar)]) for i, bar in enumerate(bars)]
@sound("city_rebels", "city", loud=-27, loop=True)
def city_rebels(r, k):
    """The rebels hold the town. Three drums made of barrels and hides, not quite together, a song that nobody ever wrote down, roared rather than sung, cheers, and fires in the streets. It comes from around the corner."""
    beat = .75; drums = blank(24); big = [drum(r, 76 * r.uniform(.98, 1.02), .9, .45, .35, .8, .6).mean(1) for _ in range(4)]; mid = [drum(r, 128 * r.uniform(.98, 1.02), .5, .55, .25, .9, .8).mean(1) for _ in range(4)]; can = [low(mono(struck([(q * r.uniform(.98, 1.02), .10, 1 / (1 + j * .4)) for j, q in enumerate((310, 520, 790, 1240, 1900))], .25, r, .0005)), 3000, 1) for _ in range(4)]
    for bar in range(8):
        for b, v in ((0, 0), (1.5, -4), (2, -1), (3.5, -7)) if bar % 4 < 3 else ((0, 0), (1, -3), (2, 0), (2.5, -4), (3, -1), (3.5, -2)): lay(drums, pan(big[r.integers(4)], -.25), (bar * 4 + b) * beat + r.normal(0, .010), v + r.uniform(-1.5, 0))
        for b, v in ((.5, -5), (1, -2), (2.5, -6), (3, -2), (3.25, -9)): lay(drums, pan(mid[r.integers(4)], .45), (bar * 4 + b) * beat + r.normal(0, .014), v - 3 + r.uniform(-3, 0))
        for b in np.arange(0, 4, .5): lay(drums, pan(can[r.integers(4)], .1), (bar * 4 + b) * beat + r.normal(0, .016), -13 + (b % 1 == 0) * 3 + r.uniform(-6, 0))
    song = chorus(r, 24, 18, sung(r, SONG, beat, ["O", "a", "e", "A", "o"]), 146.8, .33, .9, .035, .013, .1, .3); hurra = lambda t: np.clip(np.cos(2 * np.pi * (t - 10.6) / 12) * 3 - 2, .12, 1); return blend((inside(around(cut(drums, 62, 4200), lambda x: bell(x, 330, 5, .7)), .35, .85, 120, **SQUARE), -25), (inside(cut(many(r, song, 150, .10, 2800), 130), .5, .8, 160, **STREET), -25), (inside(shouts(r, 24, 16, 3000, hurra), .6, .7, **SQUARE), -32), (blaze(r, 24, .7), -35), (inside(babble(r, 24, 8, 40, .8, 2000), .5, .6, **STREET), -38))
def blaze(r, s, large=.5):
    """An open fire: gas that flutters, sap that snaps, wood that whistles for a moment. No two snaps are alike."""
    a, b = sway(r, s, 6.5, .35, 1), sway(r, s, 11, .5, 1); g = gust(r, s, .35, .8); t = time(s); roar = field(r, s, lambda f, u: (peak(f, 70 + 60 * g(u), .55) + .5 * peak(f, 210 + 160 * g(u), .6) + .10 * peak(f, 900, .8)) * (.5 + .5 * g(u)), -3) * np.stack([a(t) * b(t), b(t + .1) * a(t + .13)], 1).astype(np.float32); burst = lambda t: (.12 + .88 * g(t + 1.7) ** 2)
    snaps = sow(r, s, specks(r, 24, 1100, 5200, .0022), 38, .8, (-34, 0), burst) + 1.2 * sow(r, s, [knock(r, 520 * 2 ** r.uniform(-.6, 1.4), .005) for _ in range(12)], 5, .7, (-22, 0), burst); fizz = cut(sow(r, s, specks(r, 14, 2600, 6500, .0009), 420, .8, (-28, 0), lambda t: g(t + 4) ** 2), 1500, 9000); return blend((roar, -26 + 3 * large), (snaps, -27), (fizz, -36))
@sound("city_fire", "city", loud=-30, loop=True)
def city_fire(r, k):
    """A house burns, not ours. The fire breathes and snaps, and once a beam gives way, slowly, and comes down in its own ashes."""
    beam = blank(3.5); put(beam, stereo(low(groan(r, 1.1, 62, 8), 1700, 1)), 0, -8); put(beam, low(norm(rubble(r, 1.6, 34, 520)), 2600, 1), 1.0, -4); put(beam, stereo(low(norm(hammer(r, "nail", 120)), 700, 1)), 1.02, -1); put(beam, stereo(knock(r, 92, .05)), 1.05, 0); put(beam, crackle(r, 1.6, 60, 2600) * decay(1.6, 1.8, .05)[:, None], 1.1, -9); x = blank(16); lay(x, width(beam, .7), 9.2); return blend((blaze(r, 16, .5), -27), (inside(cut(x, 60), .3, .9, **LANE), -33))
@sound("city_march", "city", loud=-31, loop=True)
def city_march(r, k):
    """A march with torches. They do not keep step, but the song under their breath pulls the feet towards one beat; a low song of work, hummed more than sung, and the torches flutter past the ear."""
    beat = .625; feet = [low(foot(r, k_), 4200, 1) for k_ in ("shoe", "boot", "bare", "boot", "sandal", "shoe", "boot", "shoe", "bare", "boot")]; pull = lambda t: .28 + .72 * np.clip(np.cos(2 * np.pi * (t - .02) / beat), 0, 1) ** 2; line = [((0, 2, 0), (2, 1, 3), (3, 1, 2)), ((0, 3, 0),), ((0, 2, -2), (2, 1, 0), (3, 1, 2)), ((0, 3, -5),), ((0, 2, 0), (2, 1, 3), (3, 1, 5)), ((0, 2, 3), (2, 1.6, 2)), ((0, 2, 0), (2, 1, -2), (3, 1, -3)), ((0, 3.2, -5),)]
    men = chorus(r, 20, 13, sung(r, line, beat, ["u", "m", "O", "u", "o"]), 146.8, .12, .22, .05, .010, .14, .22); t = time(20); flames = blank(20)
    for side in (-.8, -.25, .35, .85): f = sway(r, 20, 9, 0, 1)(t) * sway(r, 20, 15, .4, 1)(t) * sway(r, 20, .3, .15, 1)(t); flames += pan(field(r, 20, lambda q, u: peak(q, 230, .6) + .3 * peak(q, 700, .6), -3)[:, 0] * f ** 1.5, side, False)
    return blend((inside(cut(sow(r, 20, feet, 58, .95, (-24, 0), pull), 110), .3, .9, **STREET), -28), (inside(cut(many(r, men, 40, .08, 1900), 90), .5, .8, 160, **STREET), -28), (flames, -37), (inside(cut(sow(r, 20, specks(r, 12, 1200, 4600, .002), 9, .9, (-24, 0)), 600, 6000), .2, 1, **STREET), -42), (inside(babble(r, 20, 6, 14, .25, 1700), .6, .6, **STREET), -41))
@sound("city_ruins", "city", loud=-33, loop=True)
def city_ruins(r, k):
    """After the battle. Wind goes in at one window and out at another where no roof is left, stones still find their place, a siren turns somewhere because nobody is there to switch it off, and people call for people."""
    far_ = dict(t60=3.4, dark=.7, size=.95, before=.06, seed="ruins"); g = gust(r, 30, .15, 1.2); t = time(30); f = 350 * 1.42 ** (.5 - .5 * np.cos(2 * np.pi * (t / 7.5 + .03 * np.sin(2 * np.pi * t / 15)))); f = f * round(f.mean() * 30) / 30 / f.mean(); siren = sum(a * np.sin(q * phase(f)) for q, a in ((1, 1), (2, .45), (3, .3), (4, .1))) * gust(r, 30, .12, 1.3)(t); siren = cut(stereo(siren.astype(np.float32)), 200, 750, 1) * [.5, 1]
    slides = scatter(r, 30, 7, lambda i: mono(rubble(r, r.uniform(.8, 2.2), r.uniform(9, 26), r.uniform(500, 1100))), .9, (-14, 0), (1000, 3800)); pebbles = sow(r, 30, [knock(r, 900 * 2 ** r.uniform(-1, 1), .006) for _ in range(14)], 2.4, .95, (-22, 0)); tick = sow(r, 30, [mono(struck([(f0, .12, 1), (f0 * 2.7, .05, .5)], .2, r, .0004)) for f0 in r.uniform(1100, 2400, 7)], .6, .8, (-20, 0)); calls = scatter(r, 30, 4, lambda i: call_(r, "hey", bool(i % 2)), .9, (-7, 0), (700, 1500))
    return blend((blow(r, 30, 170, 640, g, .9, .75, rough=.4, howl=.9, holes=(311, 466, 587)), -27), (inside(slides, .45, .8, **YARD), -31), (inside(pebbles, .5, .8, **YARD), -36), (inside(tick, .4, .7, **YARD), -43), (inside(siren, 1, 0, **far_), -38), (inside(calls, 1, .2, **far_), -37), (cut(noise(30.0, r, -5), 38, 85, 3) * (.3 + .7 * sway(r, 30, .25, 0, 1)(t))[:, None], -41))
@sound("city_feast", "city", loud=-29, loop=True)
def city_feast(r, k):
    """A Triumph is prepared. Down the avenue a crowd that has waited since morning, and when the wind stands right it brings the drums, and trumpets that try the great fanfare once more."""
    beat = .75; g = gust(r, 24, .2, .8); hill = lambda t, at, w: np.exp((np.cos(2 * np.pi * (t - at) / 24) - 1) / w ** 2); near_ = lambda t: np.clip(.25 * g(t) + .85 * hill(t, 2.4, .62) + .7 * hill(t, 14.6, .62), 0, 1); music = blank(24); hum_ = lambda k_: 293.66 * 2 ** (k_ / 12)
    for at, side, v, notes in ((0, -.4, 0, ((0, .5, 0), (.5, .25, 0), (.75, .25, 0), (1, 1, 7), (2, .75, 7), (2.75, .25, 8), (3, 1, 7), (4, 2.6, 12))), (12, .45, -2, ((0, .75, 7), (.75, .25, 7), (1, 1, 12), (2, .5, 10), (2.5, .5, 8), (3, 1, 7), (4, 1, 3), (5, 2, 7)))):
        for a, d, p in notes: lay(music, width(brass(r, hum_(p), d * beat * .95 + .1, 4, .04, .12, .8), .5) * [1 - side, 1 + side], at + a * beat, v); lay(music, width(brass(r, hum_(p - (5 if p in (12, 0) else 7 if p != 3 else 3)) / 2, d * beat * .95 + .1, 3, .05, .12, .6), .5) * [1 - side, 1 + side], at + a * beat, v - 11)
    drums = blank(24); skins = [drum(r, 66 * r.uniform(.99, 1.01), 1.0, .3, .25, 1, .3).mean(1) for _ in range(4)]; side_ = [low(speck(r, 700, 3600, .028), 3400, 1) for _ in range(4)]
    for b in range(32): lay(drums, pan(skins[r.integers(4)], -.1), b * beat + r.normal(0, .006), (0 if b % 4 == 0 else -5 if b % 2 == 0 else -9) + r.uniform(-1, 0)); [lay(drums, pan(side_[r.integers(4)], .2), (b + q) * beat + r.normal(0, .005), v + r.uniform(-3, 0)) for q, v in (((0, -9), (.5, -14), (.75, -13)) if b % 2 else ((0, -8), (.25, -15), (.5, -12), (.75, -14)))]
    band_ = mold(inside(around(cut(music, 200), lambda x: bell(x, 1300, 6, .6)) * 1.5 + .7 * cut(drums, 62), .75, .4, 90, **SQUARE), lambda f, t: (1 / (1 + (f / (850 * 4 ** near_(t))) ** 2)) * (.22 + .78 * near_(t))); joy = []
    for i in range(16): lady = bool(i % 2); d = r.uniform(.7, 1.6); joy.append(say(r, [(0, d, .82, 1.12, r.choice(["ea", "A", "e", "Oa"]), 1), (d, d * .6, 1.12, .9, "a", .7)], r.uniform(330, 470) if lady else r.uniform(200, 310), lady, .9, .35))
    roar = lambda t: np.clip(.35 * g(t + 9) + .9 * hill(t, 7.2, .42) + .75 * hill(t, 19.6, .5) + .3 * hill(t, 11.5, .3), .05, 1); crowd_ = cut(sow(r, 24, joy, 13, .95, (-22, 0), lambda t: .12 + .88 * roar(t)), 220, 2800, 1); hands = [speck(r, 700 * 2 ** r.uniform(-.4, .6), 2600, .006) for _ in range(20)]
    return blend((band_, -24), (inside(crowd_, .6, .6, **SQUARE), -27), (inside(babble(r, 24, 12, 60, .7, 2200), .6, .5, **SQUARE), -34), (inside(cut(sow(r, 24, hands, 260, .95, (-24, 0), lambda t: .1 + .9 * roar(t - .5) ** 2), 400, 3800), .5, .5, **SQUARE), -36), (field(r, 24, lambda f, t: (peak(f, 900 * 1.25 ** roar(t), .6) + .5 * peak(f, 2500, .45)) * (.08 + .92 * roar(t)), -2), -35))
@sound("city_yard", "city", loud=-34, loop=True)
def city_yard(r, k):
    """The generator of a shield. Its field is filled every two seconds: the coils take the load, the air in the yard tightens, and lets go again; tiny discharges walk along the insulators."""
    t = time(20); push = 1 + sway(r, 20, .5, -.16, .16)(t); u = (t / 2 + .015 * sway(r, 20, .5)(t)) % 1; swell = np.where(u < .3, np.sin(np.pi * u / .6) ** 2, np.maximum(1 - (u - .3) / .7, 0) ** 2.2) * push; out = blank(20)
    for f, a, open_, side in ((73.4, .5, 0, 0), (73.5, .3, 0, -.4), (110, .6, .3, .3), (146.8, 1, .4, -.3), (146.95, .7, .5, .5), (220, .8, 1.0, 0), (220.15, .4, 1.0, .4), (293.65, .7, 1.5, -.6), (440, .42, 2.0, .6), (587.3, .28, 2.6, -.2), (880, .13, 3.2, .3), (1174.7, .06, 4, -.4)): out += pan((a * np.sin(2 * np.pi * (round(f * 20) / 20 * t + r.random() + .012 * sway(r, 20, 3)(t))) * (.16 + .84 * swell) ** (1 + open_ * .5)).astype(np.float32), side, False)
    air_ = field(r, 20, lambda f, q: peak(f, 190 * 2.6 ** np.interp(q % 2, [0, .6, 2], [0, 1, 0]), .5) * np.interp(q % 2, [0, .6, 1.4, 2], [.12, 1, .3, .12]), -3); load = lambda q: np.interp(q % 2, [0, .35, .75, 1.6, 2], [.08, .6, 1, .15, .08]); arcs = sow(r, 20, specks(r, 16, 1700, 6000, .0011), 46, .7, (-26, 0), load) + sow(r, 20, [spark(r, r.uniform(.05, .14), 2600).mean(1) * .5 for _ in range(6)], 1.0, .7, (-20, -4), load)
    return blend((inside(out, .25, 1, 50, **YARD), -27), (air_, -37), (inside(cut(arcs, 900, 7000), .4, .8, **YARD), -40))

# ---------------------------------------------------------------- on the way

@sound("city_cloud", "city", loud=-26, loop=True)
def city_cloud(r, k):
    """Inside a cloud: thick, soft, everywhere at once. The air pushes against the ear in slow blows; nothing whistles, because there is nothing it could whistle on."""
    w = gust(r, 10, .8, .8); g = lambda t: .45 + .55 * w(t); return blend((blow(r, 10, 115, 330, g, .5, 1.0, tilt=-4, upper=.10, rough=.5), -24), (buffet(r, 10, g, 42, 120), -29), (field(r, 10, lambda f, t: peak(f, 700 + 500 * g(t + 2), .8) * (.3 + .7 * g(t + 2)), -3), -36))
@sound("city_hull", "city", loud=-28, loop=True)
def city_hull(r, k):
    """No air outside. One hears only what the hull hears: its plates hum, dust runs along it, and the thrust comes through the floor."""
    g = gust(r, 10, .4, .8); plates = [(f, sway(r, 10, .5, .2, 1), r.uniform(.05, .09)) for f in (87, 131, 178, 233, 311, 402, 548)]; t = time(10); ring_ = field(r, 10, lambda f, u: sum(peak(f, c, w) * q(u) * (130 / c) ** .8 for c, q, w in plates) + .05 * peak(f, 200, 1), -2, 8192); dust = cut(sow(r, 10, specks(r, 14, 700, 2200, .004), 500, .9, (-28, 0), g), 300, 2400)
    return blend((ring_, -26), (field(r, 10, lambda f, u: peak(f, 170 * 1.9 ** g(u), .5) * (.4 + .6 * g(u)), -3), -29), (cut(noise(10.0, r, -4), 36, 75, 3) * (.7 + .3 * sway(r, 10, 2)(t))[:, None], -33), (inside(dust, .5, .6, t60=.9, dark=.7, size=.3, seed="hull"), -39))
@sound("city_shaft", "city", loud=-27, loop=True)
def city_shaft(r, k):
    """A lift goes down into a mine: the rollers rumble along the rails, the cage shakes, the rope hums far above, and the air of the shaft is pushed ahead."""
    g = gust(r, 10, .5, .8); t = time(10); roll = field(r, 10, lambda f, u: peak(f, 62, .35) + .55 * peak(f, 124, .3) + .3 * peak(f, 250, .5), -3, 4096) * (.62 + .38 * sway(r, 10, 7)(t))[:, None]; cage = sow(r, 10, [knock(r, 330 * 2 ** r.uniform(-.8, 1.3), .010) for _ in range(16)], 26, .7, (-22, 0), sway(r, 10, .8, .1, 1)); rope = field(r, 10, lambda f, u: (peak(f, 147, .03) + .5 * peak(f, 294, .03)) * (.4 + .6 * g(u + 3)), 0, 8192)
    return blend((roll, -25), (inside(cage, .5, .8, **PIT), -31), (inside(rope, .5, .6, **PIT), -36), (field(r, 10, lambda f, u: peak(f, 380 * 1.6 ** g(u), .55) * (.4 + .6 * g(u)), -3), -32))
@sound("city_reveal", "city", loud=-22)
def city_reveal(r, k):
    """The clouds part. The wind falls away under one, and what opens is warm and very wide: low strings and a choir on D that swell to .8 and then only ring, while the first hum of the town comes up from below."""
    s = 4.6; x = blank(s); u = curve([(0, 1), (.35, .9), (1.3, .12), (2.4, 0), (s, 0)], s, "smooth"); wind_ = shape(noise(s, r, -3), lambda f, t: peak(f, np.interp(t, [0, .3, 1.4, s], [420, 560, 150, 90]), .95), 2048) * u[:, None] * (1 + .3 * drift(s, 6, r))[:, None]; put(x, norm(wind_, -4), 0, 1); pad = blank(s)
    for f, v, side in ((73.42, 0, 0), (110, -2, -.3), (146.83, -1, .25), (174.61, -5, -.5), (220, -5, .5)): put(pad, strings(r, f, s, 8, .12, 1.6, .5), 0, v)
    for f, v in ((146.83, -5), (220, -7), (293.66, -11)): put(pad, choir(r, f, s, 6, "O", .15, 1.6, f > 200, .25), 0, v)
    swell = curve([(0, .03), (.18, .25), (.58, 1), (.74, .88), (1.2, .42), (2.0, .24), (3.0, .11), (4.1, 0), (s, 0)], s, "smooth"); pad = shape(pad, lambda f, t: 1 / (1 + (f / np.interp(t, [0, .7, 2.5, s], [300, 2600, 900, 350])) ** 2), 2048) * swell[:, None]; put(x, norm(pad, -2)); put(x, stereo(np.sin(phase(np.full(n(s), 36.71))) * swell + .5 * np.sin(phase(np.full(n(s), 73.42))) * swell), 0, -17)
    low_ = shape(noise(s, r, -3), lambda f, t: peak(f, 140, .5) + .5 * peak(f, 420, .6), 2048) + .8 * high(low(sum(pan(talk(r, s, bool(i % 2), .4), r.uniform(-.9, .9)) for i in range(8)), 1100), 200); put(x, norm(low_ * curve([(0, 0), (.6, 0), (2, 1), (3, .7), (4.2, 0), (s, 0)], s, "smooth")[:, None], -14)); return fade(echo(x, room(3.0, .6, 1, .03, "valley"), .35)[:n(4.2)], 0, 1.3)
@sound("city_leave", "city", loud=-24)
def city_leave(r, k):
    """Up again. The town falls away and loses its high tones first, the air takes over, climbs, and closes."""
    s = 2.2; x = blank(s); under = high(sum(pan(talk(r, s, bool(i % 2), .5), r.uniform(-.9, .9)) for i in range(12)), 180) + .5 * noise(s, r, -3); under = shape(norm(under), lambda f, t: 1 / (1 + (f / np.interp(t, [0, .5, .9, s], [2600, 520, 160, 90])) ** 3), 1024) * curve([(0, .9), (.3, .8), (.95, 0), (s, 0)], s, "smooth")[:, None]; put(x, norm(under, -10)); rise = lambda t: np.interp(t, [0, .62, 1.2, s], [190, 780, 520, 240])
    air_ = shape(noise(s, r, -3), lambda f, t: peak(f, rise(t), .8) + .16 * peak(f, rise(t) * 3.2, .7), 2048) * (curve([(0, .10), (.3, .35), (.68, 1), (1.15, .5), (1.85, 0), (s, 0)], s, "smooth") * (1 + .3 * drift(s, 11, r)))[:, None]; put(x, norm(air_, -2)); put(x, norm(shape(noise(s, r, -4), lambda f, t: peak(f, np.interp(t, [0, .7, s], [70, 135, 70]), .5), 2048) * curve([(0, 0), (.7, 1), (1.7, 0), (s, 0)], s, "smooth")[:, None]), 0, -12); return fade(echo(x, room(1.6, .7, .9, .03, "valley"), .2)[:n(1.95)], .004, .5)
@sound("city_mist", "city", loud=-26)
def city_mist(r, k):
    """To another room of the town: a lift or a tunnel. The rush swells for half a second, at .56 everything goes dull as if a door had fallen shut behind one, and then it lets go."""
    s = 2.7; x = blank(s); c = lambda t: np.interp(t, [0, .3, .54, .62, 1.2, s], [240, 520, 1250, 260, 190, 330]); rush = shape(noise(s, r, -3), lambda f, t: peak(f, c(t), .75) + .3 * peak(f, c(t) * 2.7, .6) * (t < .58), 1024) * (curve([(0, .12), (.3, .38), (.55, 1), (.66, .42), (1.3, .22), (2.3, 0), (s, 0)], s, "smooth") * (1 + .3 * drift(s, 16, r)))[:, None]; put(x, norm(rush, -3)); rail = blank(s); at = 0
    while at < .56: put(rail, pan(knock(r, r.uniform(330, 900), .008), r.uniform(-.6, .6)), at, -16 + 22 * at + r.uniform(-4, 0)); at += r.uniform(.05, .08) * (1.3 - at)
    put(x, rail, 0, -4); put(x, stereo(low(knock(r, 88, .05, (1, 1.6, 2.9)), 420, 1)), .545, -8); put(x, norm(shape(noise(s, r, -3), lambda f, t: peak(f, np.interp(t, [0, .56, 1.4, s], [85, 150, 95, 70]), .45), 2048) * curve([(0, .1), (.56, 1), (1.0, .45), (2.2, 0), (s, 0)], s, "smooth")[:, None]), 0, -13); put(x, norm(shape(noise(s, r, -2.5), lambda f, t: peak(f, np.interp(t, [0, .8, 1.5, s], [300, 340, 900, 600]), .7), 2048) * curve([(0, 0), (.75, 0), (1.35, 1), (2.35, 0), (s, 0)], s, "smooth")[:, None]), 0, -15); return fade(echo(x, room(1.8, .7, .6, .015, "tunnel"), .3)[:n(2.5)], .004, .5)
@sound("city_glide", "city", loud=-33, takes=2)
def city_glide(r, k):
    """The view glides to another place: fast at first, then slower and slower. Air, and nothing else; the second one comes from the other side."""
    s = 2.1; c = lambda t: np.interp(t, [0, .28, 1, s], ([300, 720, 330, 190], [260, 600, 380, 170])[k]); e = curve([(0, .06), (.12, .4), ((.30, .38)[k], 1), (.8, .46), (1.4, .15), (2.0, 0), (s, 0)], s, "smooth") * (1 + .22 * drift(s, 9, r)); y = shape(noise(s, r, -3), lambda f, t: peak(f, c(t), .8) + .13 * peak(f, c(t) * 3, .7), 2048) * e[:, None]; way = curve([(0, -.75), (.5, .1), (s, .7)], s, "smooth") * (1, -1)[k]; g = np.stack([np.cos((way + 1) * np.pi / 4), np.sin((way + 1) * np.pi / 4)], 1); return fade(echo(y * g, room(1.4, .7, .8, .02, "street"), .2)[:n(2.05)], .004, .4)
