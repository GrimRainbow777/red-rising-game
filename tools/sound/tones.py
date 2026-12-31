"""What the sounds of the game are made of: metal, skin, fire, engines, wind, water, voices. Every function takes a generator r first and returns a sound without a room around it, so that the recipe can choose the room."""
import os, types, sampler
from dsp import *

# ---------------------------------------------------------------- air

def whoosh(r, seconds, start=300, top=2500, end=400, at=.5, width=.7, tilt=-3, rough=.25, sweep=(-.7, .7)):
    """Something passes: noise whose tone climbs from start to top and falls to end. at: when it is loudest, as a part of the time. sweep: from which side to which."""
    u = time(seconds) / seconds; x = noise(len(u), r, tilt); tone = [(0, start), (at, top), (1, end)]; a, b = curve(tone, 1.0, "exp"), None; grid = np.linspace(0, 1, len(a))
    y = shape(x, lambda f, t: peak(f, np.interp(np.clip(t / seconds, 0, 1), grid, a), width) + .06 * peak(f, np.interp(np.clip(t / seconds, 0, 1), grid, a) * 3, width)); e = np.where(u < at, (u / at) ** 2.2, np.maximum(1 - (u - at) / (1 - at), 0) ** 1.7) * (1 + rough * drift(seconds, 24, r)[:len(u)])
    y = norm(y * e[:, None], -6); s = curve([(0, sweep[0]), (1, sweep[1])], u, "smooth"); g = np.stack([np.cos((s + 1) * np.pi / 4), np.sin((s + 1) * np.pi / 4)], 1) * 1.3; return (y * g).astype(np.float32)
def wind(r, seconds, low=180, high=900, gusts=.25, howl=.3, tilt=-3):
    """Wind that breathes. howl: how much it whistles around edges."""
    x = noise(seconds, r, tilt); a = drift(seconds, gusts, r, 0, 1); b = drift(seconds, gusts * 2.7, r, 0, 1); k = .65 * a + .35 * b; g = np.linspace(0, seconds, len(k)); center = low * (high / low) ** k; whistles = [(r.uniform(420, 1500), drift(seconds, gusts * 2, r, 0, 1)) for _ in range(3)]
    def tone(f, t):
        c = np.interp(t, g, center); y = peak(f, c, .9) + .25 * peak(f, c * 2.6, .8)
        for w, d in whistles: y = y + howl * 1.6 * np.interp(t, g, d) ** 3 * peak(f, w * (.85 + .3 * np.interp(t, g, k)), .05)
        return y
    return norm(shape(x, tone, 4096) * (.35 + .65 * k)[:, None], -8)
def hiss(r, seconds, a, b, tilt=0): return norm(band(noise(seconds, r, tilt), a, b), -10)
def rumble(r, seconds, top=90, moving=1.5, grit=.2):
    """The ground, a far engine, a storm below the horizon."""
    x = low(noise(seconds, r, -5), top, 3); e = .6 + .4 * drift(seconds, moving, r); y = norm(x, -3) * e[:, None]; return norm(y + grit * band(np.tanh(y * 6), top, top * 5), -6)

# ---------------------------------------------------------------- blows

def boom(r, seconds=3.0, pitch=48, drop=2.6, punch=.6, crack=.5, body=1.0, debris=.4, size=1.0):
    """An explosion: the pressure (a falling low tone), the crack, the body of fire and what comes down afterwards. size: larger is slower and darker."""
    t = time(seconds); f = pitch * (1 + drop * np.exp(-t / (.045 * size))); sub = np.sin(phase(f)) * decay(seconds, 1.1 * size + .25, .003); out = pan(sub * punch * 1.2)
    fire = noise(len(t), r, -3.5); cut = curve([(0, 7000 / size), (.05 * size, 2600 / size), (.4 * size, 700 / size), (seconds, 130)], seconds, "exp"); k = np.linspace(0, seconds, len(cut)); fire = shape(fire, lambda f, u: 1 / (1 + (f / np.interp(u, k, cut)) ** 3), 1024); e = decay(seconds, 1.5 * size, .002) * (1 + .5 * drift(seconds, 18, r)); out += norm(fire * e[:, None], -2) * body
    snap = noise(.06, r, 1) * decay(.06, .035, .0003)[:, None]; put(out, high(snap, 900), 0, todb(max(crack, 1e-4)) + 4)
    if debris > 0: put(out, norm(rubble(r, seconds * .8, 40 / size, 1400 / size), -9), .12 * size, todb(debris))
    return norm(drive(norm(out, -1), 1.8), -1)
def rubble(r, seconds, dense=30, tone=1200, fall=True):
    """Stones, splinters and earth that come down, thick at first and then one by one."""
    out = blank(seconds); count = int(dense * seconds * .5)
    for _ in range(count):
        at = seconds * (r.random() ** (2.2 if fall else 1)); f = tone * 2 ** r.uniform(-1.6, 1.2); d = r.uniform(.012, .06); c = struck([(f * q, d * r.uniform(.5, 1.5), r.uniform(.3, 1)) for q in (1, 1.47, 2.09, 2.9)], d * 1.6, r, .0004); c += .8 * noise(len(c), r, -1, False)[:, None] * np.exp(-np.arange(len(c)) / SR / (d * .3))[:, None]
        put(out, pan(c.mean(1), r.uniform(-.9, .9)), at, r.uniform(-22, 0) - 10 * at / seconds)
    return out
def drum(r, pitch=70, seconds=1.6, hard=.5, bend=.35, skin=1.0, wood=.3):
    """A skin that is struck. Large and deep (pitch 40 to 80) it is a war drum, small and high (200) a hand drum."""
    t = time(seconds); f = pitch * (1 + bend * np.exp(-t / .03)); ratios = [(1, 1, 1.0), (1.59, .55, .62), (2.14, .4, .45), (2.30, .34, .4), (2.65, .28, .3), (2.92, .24, .26), (3.6, .2, .2)]; out = np.zeros(len(t))
    for q, a, d in ratios: out += a * (1 if q == 1 else .35 + hard) * np.sin(phase(f * q * r.uniform(.995, 1.005), r.random() * .1)) * decay(seconds, min(seconds, 2.4 * d * (70 / pitch) ** .4), .0015)
    hit = noise(len(t), r, -2, False) * decay(seconds, .03 + .03 * (1 - hard), .0006); out = out * skin + 5 * low(hit, 1200 + 6000 * hard) * (.15 + hard * .5); stick = struck([(420, .05, wood), (910, .035, wood * .6), (1730, .02, wood * .4)], seconds, r, .0004).mean(1); y = pan(out + stick, 0); return norm(y, -1)
def metal(r, pitch=220, seconds=3.0, modes=28, bright=.5, dull=.0, spread=.5, hit=.0006):
    """A plate, a beam or a blade that is struck. The tones of metal fit no scale. bright: 0 a soft hammer, 1 steel on steel. dull: how quickly it is silent."""
    q = np.sort(np.concatenate([[1], 1 + np.cumsum(r.uniform(.18, .95, modes - 1))])); tones = [(pitch * k * r.uniform(.997, 1.003), seconds * .85 * (1 - dull) / (1 + .22 * (k - 1) ** (1.1 - .4 * bright)), k ** (-1.3 + 1.1 * bright) * r.uniform(.4, 1)) for k in q]; return norm(struck(tones, seconds, r, hit, spread), -1)
def bell_tone(r, pitch, seconds=5.0, warm=.5):
    """A cast bell: hum, prime, tierce, quint, nominal. warm: 1 bronze, 0 glass."""
    q = [(.5, 1, .55), (1, .75, .8), (1.183, .52, .6), (1.506, .4, .3), (2, .36, 1), (2.514, .22, .35), (2.662, .2, .3), (3.011, .17, .35), (4.166, .1, .3), (5.433, .07, .22), (6.796, .05, .15), (8.215, .035, .1)]; return norm(struck([(pitch * a * r.uniform(.9985, 1.0015), seconds * d, l * (1 if a < 2.1 else 1.3 - warm)) for a, d, l in q for _ in (0, 1)], seconds, r, .001 + .002 * warm, .35), -1)
def glass(r, pitch=1800, seconds=1.2, soft=.5): return norm(struck([(pitch * q * r.uniform(.999, 1.001), seconds * d, a) for q, d, a in ((1, 1, 1), (2.32, .6, .5 - .3 * soft), (4.25, .35, .35 - .25 * soft), (6.63, .2, .22 - .18 * soft), (1.003, .9, .6))], seconds, r, .001 + .004 * soft, .4), -2)
def clash(r, pitch=1300, seconds=1.4, heavy=.4, spark=.5):
    """Two razors meet: a hard bite, a dense ring that beats against itself, and sparks."""
    out = blank(seconds)
    for k, side in ((1, -.35), (r.uniform(1.09, 1.23), .35)): put(out, pan(metal(r, pitch * k, seconds, 34, .85, .15, 0, .0002).mean(1), side))
    put(out, metal(r, pitch * .27, seconds * .6, 12, .3, .3), 0, todb(heavy + 1e-3)); bite = high(noise(.05, r, 0), 2500) * decay(.05, .03, .0002)[:, None]; put(out, bite, 0, 9); 
    for _ in range(int(26 * spark)): put(out, pan(high(noise(.008, r, 2, False), 5000) * decay(.008, .006, .0002), r.uniform(-.8, .8)), .01 + r.exponential(.09), r.uniform(-14, 4))
    return norm(drive(norm(out, -1), 1.5), -1)
def crackle(r, seconds, rate=22, tone=2600, size=.004):
    """Fire that eats: short snaps, no two alike."""
    out = blank(seconds)
    for _ in range(r.poisson(rate * seconds)): d = size * r.uniform(.4, 3); s = noise(max(d * 3, .003), r, 0, False); s = s * np.exp(-np.arange(len(s)) / SR / d); put(out, pan(band(s, tone * r.uniform(.25, .7), tone * r.uniform(1, 3)), r.uniform(-.9, .9)), r.uniform(0, seconds), 20 * np.log10(r.pareto(1.6) * .3 + .05))
    return norm(np.tanh(out * 2.5), -4)
def fire(r, seconds, large=.5): roar = shape(noise(seconds, r, -4), lambda f, t: peak(f, 90 + 140 * (1 - large), 1.2)) * (1 + .5 * drift(seconds, 7, r))[:, None]; return norm(norm(roar, -5) * (.4 + .6 * large) + crackle(r, seconds, 14 + 30 * large) * .55, -4)

# ---------------------------------------------------------------- machines

def engine(r, seconds, pitch=38, thrust=.6, whine=.2, speed_=None):
    """A ship: burning gas, the hum of its reactor and the whistle of its turbines. speed_: an array around 1 that makes all of it faster or slower."""
    m = n(seconds); v = np.ones(m) if speed_ is None else np.asarray(speed_, float)[:m]; gas = noise(m, r, -4); k = np.linspace(0, seconds, m); gas = shape(gas, lambda f, t: 1 / (1 + (f / (260 + 1500 * thrust * np.interp(t, k, v))) ** 2.2) * (f > 22)); gas = norm(gas, -3) * (1 + .18 * drift(seconds, 30, r))[:, None] * thrust
    hum = sum(a * np.sin(phase(pitch * q * v * (1 + .002 * drift(seconds, 2, r)), r.random())) for q, a in ((1, 1), (2, .5), (3, .28), (4, .16), (6, .08))); turbine = sum(a * np.sin(phase(1150 * q * v * (1 + .004 * drift(seconds, 1.5, r)), r.random())) for q, a in ((1, 1), (1.013, .8), (1.98, .3))); return norm(gas + pan(hum * .34 * (1 - .5 * thrust)) + pan(low(turbine, 6000) * .10 * whine, .15), -3)
def servo(r, seconds=.4, start=220, end=620, grind=.3): f = curve([(0, start), (seconds * .8, end), (seconds, end * .97)], seconds, "smooth"); x = pulse(f, .32) * .5 + pulse(f * 2.01, .5) * .25; x = band(x, 200, 5000) * (1 + .35 * np.sin(phase(f / 6))) + grind * band(noise(len(x), r, -1, False), 900, 5200) * .6; return norm(fade(pan(x), .02, .05), -3)
def hum(r, seconds, pitch=50, tones=(1, .5, .3, .18, .1, .05), wander=.3): return norm(partials(pitch, list(tones), seconds, r, wander), -3)
def spark(r, seconds=.35, tone=3200): x = noise(seconds, r, 0, False) * (r.random(n(seconds)) < .02) * 6; x = band(x + .3 * noise(len(x), r, 0, False) * (pulse(np.full(len(x), 100.), .5) > 0), tone * .4, tone * 2.6) * decay(seconds, seconds * .8, .001); return norm(np.tanh(pan(x) * 4), -2)
def radio(x, low_=320, high_=3400, dirt=1.6, crackling=0.0, r=None):
    """Through a loudspeaker or a helmet."""
    y = band(x, low_, high_, 3); y = drive(norm(y, -2), dirt); y = bell(y, 1700, 5, 1.2)
    if crackling and r is not None: y = y + crackle(r, len(y) / SR, 12, 2400)[:len(y)] * crackling + band(noise(len(y), r, 0), low_, high_) * crackling * .25
    return norm(y, -2)

# ---------------------------------------------------------------- water

def water(r, seconds, bubbles=60, flow=.5, tone=900):
    """A stream or a fountain: many small bubbles, each a tone that rises as it breaks."""
    out = blank(seconds); out += norm(band(noise(seconds, r, -2), 300, 5200, 1), -8) * flow * (.8 + .2 * drift(seconds, 6, r))[:, None]
    for _ in range(int(bubbles * seconds)): d = r.uniform(.012, .05); f0 = tone * 2 ** r.uniform(-1.1, 1.5); t = np.arange(n(d * 3)) / SR; put(out, pan(np.sin(2 * np.pi * (f0 * t + f0 * r.uniform(1, 6) * t * t)) * np.exp(-t / d) * np.minimum(1, t / .002), r.uniform(-.9, .9)), r.uniform(0, seconds), r.uniform(-34, -16))
    return norm(out, -4)
def surf(r, seconds, every=9.0, size=1.0):
    """The sea against a shore. Each wave draws back, comes up, breaks and runs out over the stones."""
    out = norm(low(noise(seconds, r, -5), 160), -14); at = -every * r.random()
    while at < seconds:
        d = every * r.uniform(.8, 1.35); x = noise(d, r, -2.2); k = d * r.uniform(.38, .5); g = curve([(0, 180), (k, 1300 * size ** -.4), (k * 1.25, 4200), (d, 6500)], d, "exp"); u = np.linspace(0, d, len(g)); y = shape(x, lambda f, t: 1 / (1 + (f / np.interp(t, u, g)) ** 2.4) * np.minimum(1, (f / 70) ** 1.5)); e = curve([(0, 0), (k * .6, .16), (k, 1), (k * 1.4, .5), (d, 0)], d, "smooth"); put(out, norm(y * e[:, None], -5) * np.array([1, 1]) * (1 + .3 * r.uniform(-1, 1) * np.array([1, -1])), at, r.uniform(-7, 0)); at += every * r.uniform(.6, 1.1)
    return norm(out, -4)
def rain(r, seconds, dense=.6): out = norm(band(noise(seconds, r, -.5), 700, 14000, 1), -14) * (.5 + dense) + norm(crackle(r, seconds, 160 * dense, 3800, .0012), -10) * .8; return norm(out * (.85 + .15 * drift(seconds, .8, r))[:, None], -5)

# ---------------------------------------------------------------- voices

VOWELS = {"a": (730, 1090, 2440), "e": (530, 1840, 2480), "i": (290, 2250, 3010), "o": (560, 840, 2410), "u": (310, 870, 2240), "@": (500, 1450, 2500), "A": (660, 1000, 2500), "O": (460, 760, 2400), "m": (260, 1100, 2100)}
def voice(r, pitch, says, seconds, high_=False, effort=.4, breath=.12, vibrato=0.0):
    """One human voice that sings or calls vowels. pitch: Hz, a number or an array. says: [(time, vowel) ..]. effort: 0 a murmur, 1 a shout."""
    m = n(seconds); t = time(seconds); f = np.broadcast_to(np.asarray(pitch, float), (m,)) * (1 + .006 * drift(seconds, 5, r) + vibrato * np.minimum(1, t / .6) * np.sin(2 * np.pi * (r.uniform(4.9, 5.9) * t + r.random()))); x = saw(f, r.random()); x = x + breath * noise(m, r, 0, False) * 2.2 * (1 + .5 * x); size = (1.17 if high_ else 1) * r.uniform(.96, 1.05)
    grid = np.array([a for a, _ in says], float); forms = np.array([VOWELS[v] + (3350, 4100) for _, v in says], float) * size; wide = np.array([85, 100, 140, 210, 260]) * (1 + .5 * effort); loud = np.array([1, .62, .34, .2, .1]) * np.array([1, 1, 1, 1 + effort, 1 + effort]); tilt = 2.0 - 1.4 * effort
    def mouth(f, u):
        y = 0
        for k in range(5): c = np.interp(u, grid, forms[:, k]); y = y + loud[k] / np.sqrt(1 + ((f - c) / (wide[k] / 2)) ** 2)
        return y / (1 + (f / 500) ** 2) ** (tilt / 4) * np.minimum(1, (f / 90) ** 2)
    return norm(shape(x, mouth, 1536), -6)
def talk(r, seconds, high_=False, effort=.3, pace=4.6):
    """Somebody speaks, too far away or too low to be understood: phrases, syllables, hisses, and no words."""
    says, t, f0 = [], 0.0, r.uniform(165, 225) if high_ else r.uniform(88, 135); env, pitch, hiss_ = [(0, 0)], [(0, f0)], []
    while t < seconds:
        long = r.uniform(.8, 2.6); start = t; push = r.uniform(.9, 1.15)
        while t < min(start + long, seconds):
            d = 1 / pace * r.uniform(.6, 1.5); v = r.choice(list("aeiou@@A")); says.append((t, v)); says.append((t + d * .6, v)); p = f0 * push * (1.12 - .22 * (t - start) / long) * r.uniform(.94, 1.08) * (1 + .4 * effort); pitch += [(t + d * .2, p), (t + d * .7, p * r.uniform(.95, 1.03))]; a = r.uniform(.5, 1); env += [(t, .04), (t + d * .25, a), (t + d * .6, a * .8), (t + d * .92, .05)]
            if r.random() < .4: hiss_.append((t + d * .85, r.uniform(.03, .09)))
            t += d
        env.append((t, 0)); t += r.uniform(.2, .9); env.append((t - .02, 0))
    x = voice(r, curve(pitch + [(seconds + 9, f0)], seconds, "smooth"), says, seconds, high_, effort, .1) * curve(sorted(env) + [(seconds + 9, 0)], seconds)
    for at, d in hiss_: s = band(noise(d, r, 1, False), 3000 * r.uniform(.8, 1.4), 9000) * np.hanning(n(d)); i = n(at); e = min(len(x), i + len(s)); x[i:e] += s[:max(0, e - i)] * .5
    return norm(x, -4)
def crowd(r, seconds, mood="murmur", people=60, wide=.95):
    """Many people at once. mood: murmur (a hall before the speech), cheer, angry, wail, chant (a slow Ho .. Ho), hush (a few whispers)."""
    pool = []; long = min(seconds, 9.0)
    for i in range(18):
        lady = bool(i % 2)
        if mood in ("murmur", "hush"): v = talk(r, long, lady, .25 if mood == "murmur" else .05)
        elif mood == "chant":
            v = np.zeros(n(long), np.float32); base = r.uniform(105, 130) * (2 if lady else 1); t0 = 0
            while t0 < long - 1.2: d = r.uniform(.5, .62); s = voice(r, base * curve([(0, .92), (.12, 1.05), (d, .86)], d), [(0, "O"), (d, "A")], d, lady, .85, .2) * curve([(0, 0), (.05, 1), (d * .7, .8), (d, 0)], d); i0 = n(t0 + r.uniform(0, .07)); v[i0:i0 + len(s)] += s[:len(v) - i0]; t0 += 1.5
        else:
            v = np.zeros(n(long), np.float32); t0 = r.uniform(0, .5)
            while t0 < long:
                d = r.uniform(.5, 1.7) if mood != "angry" else r.uniform(.22, .6); base = (r.uniform(300, 480) if lady else r.uniform(180, 320)) * (.75 if mood == "wail" else 1); rise = {"cheer": [(0, .8), (d * .3, 1.15), (d, .85)], "angry": [(0, .95), (d * .3, 1.12), (d, .8)], "wail": [(0, .9), (d * .25, 1.2), (d, .62)]}[mood]; vow = r.choice({"cheer": ["A", "a", "e", "O"], "angry": ["a", "e", "@", "A"], "wail": ["O", "u", "a"]}[mood], 2); s = voice(r, base * curve(rise, d, "smooth"), [(0, vow[0]), (d, vow[1])], d, lady, .9, .3) * curve([(0, 0), (.06, 1), (d * .75, .8), (d, 0)], d); i0 = n(t0); s = s[:max(0, len(v) - i0)]; v[i0:i0 + len(s)] += s * r.uniform(.5, 1); t0 += d + r.uniform(.05, .7)
        pool.append(np.concatenate([v, v[:n(.02)]]))
    out = blank(seconds)
    for i in range(people):
        v = speed(pool[i % len(pool)], r.uniform(.9, 1.12)); shift = 0 if mood == "chant" else r.integers(len(v)); v = np.roll(v, shift); v = np.tile(v, int(np.ceil(n(seconds) / len(v))))[:n(seconds)]; near = r.random() ** .5; put(out, low(pan(v, r.uniform(-wide, wide)), 1500 + 6000 * (1 - near), 1), r.uniform(0, .06) if mood == "chant" else 0, -20 * near)
    bed = {"cheer": .5, "angry": .35, "wail": .2}.get(mood, .12); out = norm(out, -3) + bed * norm(shape(noise(seconds, r, -2), lambda f, t: peak(f, 900, 1.0) + .5 * peak(f, 2600, .6)) * (.8 + .2 * drift(seconds, 1, r))[:, None], -4); return norm(out, -3)
def clapping(r, seconds, people=70):
    """Applause: each pair of hands has its own pace and its own tone."""
    out = blank(seconds)
    for _ in range(people):
        pace, t0, f, where, dist = r.uniform(3.2, 5.2), r.uniform(0, .5), r.uniform(700, 2100), r.uniform(-.95, .95), r.uniform(-20, 0); c = pan(band(noise(.05, r, 0, False), f * .6, f * 2.2) * decay(.05, .028, .0004), where)
        while t0 < seconds: put(out, c, t0 + r.normal(0, .008), dist + r.uniform(-4, 0)); t0 += 1 / pace * r.uniform(.93, 1.07)
    return norm(np.tanh(out * 1.5), -4)

# ---------------------------------------------------------------- instruments made of nothing but sums

REAL = sampler.ready() and os.environ.get("ORCHESTRA") != "made"
def _played(r, groups, pitch, seconds, attack, release, force, shape_, bright, spread, tremble=False):
    """One held tone by recorded players (sampler.py), or None if it lies outside of what their instruments can do. pitch may be a curve, and then the tone slides."""
    slides = np.ndim(pitch) > 0; f = np.asarray(pitch, float); ref = float(np.median(f)); m = 69 + 12 * np.log2(ref / 440); groups = [g for g in groups if sampler.reach(g[0])[0] - 4 <= m <= sampler.reach(g[0])[1] + 5]
    if not groups or slides and max(f.max() / ref, ref / f.min()) > 2: return None
    pos = np.cumsum(np.concatenate([[0], f[:-1] / ref])) if slides else None; long = pos[-1] / SR + .1 if slides else seconds; release = min(release, seconds * .8); end = long - .1 - release if slides else seconds - release
    note = types.SimpleNamespace(at=0, end=max(.03, end), pitch=m, tied=False, force=.8, slide=False); y = sampler.line(rng(r.random(), "tone"), [note], long + .05, groups, lambda t: np.full(len(t), force), attack, release, spread, .010, 5, 0, .8)
    y = sampler._turn(np.pad(y, ((0, 8), (0, 0))), np.minimum(pos, len(y))) if slides else y; y = np.pad(y, ((0, max(0, n(seconds) - len(y))), (0, 0)))[:n(seconds)]; return sampler._voice(y, seconds, lambda t: np.clip(shape_(t), 0, 1), bright)
def _as_loud(x, m, seconds, pitches, levels):
    """Makes a recorded tone exactly as loud as the made one that the recipes were mixed with."""
    return x * float(db(np.interp(m, pitches, levels) + 10 * np.log10(np.clip((seconds - .1) / .4, .1, 1)) - loudest(x)))
def strings(r, pitch, seconds, players=14, attack=.35, release=.6, bright=.5, vibrato=.0045, tremble=False):
    """A section of bowed strings. pitch in Hz. The players are recorded ones if their recordings are there (sampler.py). If not, or for tones that no string has, they are made of sums."""
    if REAL:
        m = 69 + 12 * np.log2(float(np.median(pitch)) / 440); off = int(r.integers(0, 2)); trem = "_trem" if tremble else ""; low_ = "cellos_trem" if tremble else "bass" if vibrato > .001 else "bass_still"
        who = [(low_, off)] + ([("cellos" + trem, off)] if m >= 35 else []) if m < 40 else [("cellos" + trem, off), ("cellos" + trem, off + 1)] if m < 51 else [("violas" + trem, off), ("cellos" + trem, off)] if m < 57 else [("violas" + trem, off), ("violins" + trem, off)] if m < 65 else [("violins" + trem, off), ("violins" + trem, off + 1)]
        if players <= 3: who = who[:1]
        x = _played(r, who, pitch, seconds, attack, release, .3 + .5 * bright, lambda t: np.full(len(t), .8), (bright - .45) * .8, (0, 0) if players <= 3 else (-.45, .45))
        if x is not None: return _as_loud(high(x, 40), m, seconds, (33, 45, 57, 69, 81), (-16.5, -15.7, -13.9, -10.8, -12.3))
    m = n(seconds); out = np.zeros((m, 2), np.float32); t = time(seconds)
    for i in range(players):
        f = pitch * (1 + r.normal(0, .0028) + .0012 * drift(seconds, 3, r) + vibrato * r.uniform(.6, 1.3) * np.sin(2 * np.pi * (r.uniform(4.8, 6.3) * t + r.random()))); x = saw(f, r.random()) + .10 * band(noise(m, r, -1, False), 1500, 7000)
        if tremble: x = x * (.45 + .55 * np.abs(np.sin(np.pi * (r.uniform(6.5, 8.2) * 2 * t + r.random())))) 
        out += pan(x * (.85 + .15 * drift(seconds, 4, r)), (i / max(1, players - 1) * 2 - 1) * .75) / np.sqrt(players)
    out = low(out, 1400 + 5200 * bright, 1); out = high(out, 90)
    for f, g, q in ((280, 3, 1.4), (460, 2.5, 2), (1100, -2, 1), (2600, 3, 1.5), (4200, -2, 1.5)): out = bell(out, f, g, q)
    return norm(out * np.minimum(np.minimum(1, t / attack) ** 1.3, np.clip((seconds - t) / release, 0, 1) ** 1.3)[:, None], -6)
def brass(r, pitch, seconds, players=5, attack=.07, release=.25, loud=.7, swell=False):
    """Horns and trombones: the louder they play the brighter they are, and each note opens like a mouth. Recorded players as in strings()."""
    if REAL:
        m = 69 + 12 * np.log2(float(np.median(pitch)) / 440); off = int(r.integers(0, 2)); who = [("tuba", 0), ("trombone", off)] if m < 41 else [("trombone", off), ("horn", off), ("trombone", off + 1)] if m < 52 else [("horn", off), ("horn", off + 1), ("trombone", off)] if m < (60 if loud > .5 else 67) else [("trumpet", off), ("horn", off), ("trumpet", off + 1)] if m < 70 else [("trumpet", off), ("trumpet", off + 1)]
        x = _played(r, who[:1 if players <= 1 else 2 if players <= 3 else 3], pitch, seconds, attack, release, loud, (lambda t: np.interp(t, [0, seconds * .85, seconds], [.45, 1, .95])) if swell else (lambda t: np.interp(t, [0, .25, seconds], [.95, .87, .84])), (loud - .6) * .7, (0, 0) if players <= 1 else (-.35, .35))
        if x is not None: return _as_loud(drive(norm(x, -3), 1 + .6 * loud), m, seconds, (38, 50, 62, 74), (-9.5, -7.2, -7.2, -5.8))
    m = n(seconds); t = time(seconds); e = np.minimum(1, t / attack) ** 1.2 * (curve([(0, .35), (seconds * .85, 1), (seconds, .9)], seconds, "smooth") if swell else curve([(0, 1), (.25, .78), (seconds, .74)], seconds)) * np.clip((seconds - t) / release, 0, 1); out = np.zeros((m, 2), np.float32); g = np.linspace(0, seconds, m)
    for i in range(players): f = pitch * (1 + r.normal(0, .0016) + .0008 * drift(seconds, 4, r) - .02 * np.exp(-t / .03)); out += pan(saw(f, r.random()), (i / max(1, players - 1) * 2 - 1) * .5) / np.sqrt(players)
    cut = (260 + pitch * 1.4) * (1 + 7.5 * loud * e ** 1.7); out = shape(out, lambda f, u: 1 / (1 + (f / np.interp(u, g, cut)) ** 3.2), 1024); out = bell(out, 520, 3, 1); out = bell(out, 1250, 2.5, 1.2); return norm(drive(norm(out * e[:, None], -3), 1.2 + loud), -3)
def choir(r, pitch, seconds, singers=10, vowel="A", attack=.7, release=1.0, high_=False, loud=.35):
    out = blank(seconds)
    for i in range(singers): put(out, pan(voice(r, pitch * (1 + r.normal(0, .003)), [(0, vowel), (seconds, vowel)], seconds, high_, loud, .16, .007), (i / max(1, singers - 1) * 2 - 1) * .8), 0, -6)
    t = time(seconds); return norm(out * np.minimum(np.minimum(1, t / attack) ** 1.4, np.clip((seconds - t) / release, 0, 1) ** 1.2)[:, None], -6)
def organ(r, pitch, seconds, stops=(.5, 1, 2, 3, 4), attack=.06, release=.12):
    t = time(seconds); out = blank(seconds)
    for i, q in enumerate(stops): x = partials(pitch * q * (1 + r.normal(0, .0007)), [1, .45, .3, .16, .12, .07, .05, .03], seconds, r, .04); put(out, pan(x + .05 * band(noise(len(x), r, 0, False), pitch * q, pitch * q * 4 + 500), r.uniform(-.5, .5)), 0, -3 * i)
    return norm(out * np.minimum(np.minimum(1, t / attack), np.clip((seconds - t) / release, 0, 1))[:, None], -6)
def pluck(r, pitch, seconds=3.0, bright=.6, nail=.3):
    """A plucked string (Karplus and Strong): harp, zither, lute."""
    m = n(seconds); p = SR / pitch; d = int(p - .5); frac = p - .5 - d; seed = noise(max(d, 4), r, 0, False)[:d] * 4; seed = low(np.tile(seed, 3), 1500 + 9000 * bright, 1)[d:2 * d]; seed -= seed.mean(); x = np.zeros(m); x[:d] = seed; c = .5 ** (1 / 1); k = 10 ** (-3 * p / SR / (seconds * .9)); b = np.zeros(d + 3); b[d] = c * (1 - frac) * k; b[d + 1] = c * k; b[d + 2] = c * frac * k; y = signal.lfilter([1], np.concatenate([[1], -b[1:]]), x); y = y + nail * np.pad(high(noise(.012, r, 0, False), 2000) * decay(.012, .01), (0, m - n(.012))) * 2; return norm(high(y.astype(np.float32), 50), -3)
