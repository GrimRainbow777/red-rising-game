"""A question is put to the player, and he answers it. Every question is a scene of two to four seconds that stays open at its end; every answer closes something: a door, a mine, a life, or it warms. The places are always the same: the hall of marble, the tunnel, the cave below it, a cell, a chamber, the bridge of a ship, and the open air."""
from book import sound
from tones import *

HALL = dict(t60=2.7, dark=.3, size=.8, before=.024, seed="marble"); COURT = dict(t60=1.6, dark=.35, size=.55, before=.016, seed="court"); CHAMBER = dict(t60=1.0, dark=.55, size=.28, before=.007, seed="chamber"); CELL = dict(t60=1.1, dark=.35, size=.16, before=.004, seed="cell")
TUNNEL = dict(t60=2.3, dark=.6, size=.5, before=.014, seed="a gallery of a mine"); CAVE = dict(t60=5.5, dark=.65, size=1, before=.07, seed="cave"); BRIDGE = dict(t60=1.0, dark=.4, size=.3, before=.008, seed="a bridge"); OPEN = dict(t60=2.8, dark=.8, size=1, before=.06, seed="open air")
def inside(x, place, wet, floor=140):
    """A sound in its room. The deepest tones wake no echo, or every blow would drag a cloud behind it."""
    y = echo(high(stereo(x), floor), room(**place), wet, 0); y[:len(x)] += stereo(x); return fade(y, .0006)

# ---------------------------------------------------------------- things. hit, thump, grains, scrape, paper, cloth, breath and creak are those of fx_desk.py: a recipe file cannot borrow from another without signing up its sounds as well.

STUFF = dict(wood=(.10, .85, .35, 1.15), stone=(.055, .45, .16, .55), slate=(.12, .55, .35, 1.0), bone=(.045, .35, .5, 1.5), iron=(.55, .6, .25, .9), brass=(1.3, .75, .4, 1.1))
def hit(r, stuff, pitch, touch=.3, ring=1.0, count=16, bite=.4, wide=.3):
    """One blow on a thing. touch: for how many thousandths of a second the two things touch; a long, soft touch wakes no high tones. bite: the noise of the touch itself."""
    long, fall, a, b = STUFF[stuff]; q = np.concatenate([[1], 1 + np.cumsum(r.uniform(a, b, count - 1))]); f = pitch * q; dies = np.clip(long * ring * (500 / f) ** fall, .005, 8); loud = q ** -.45 * r.uniform(.35, 1, count) / (1 + (f * touch * .0013) ** 2)
    x = struck(list(zip(f, dies, loud)), max(.03, dies.max() * 1.2), r, .0001 + touch * .0003, wide); c = low(noise(.012, r, -1), min(16000, 3200 / touch), 1) * decay(.012, .004 + .004 * touch, .0002)[:, None]; return put(norm(x), norm(c), 0, todb(bite) - 3)
def thump(r, pitch=90, t60=.18, drop=.5, soft=.0015):
    t = time(t60 * 1.3); x = np.sin(phase(pitch * (1 + drop * np.exp(-t / .014)))) * decay(t60 * 1.3, t60, soft) + .5 * low(noise(len(t), r, -3, False), pitch * 3) * decay(t60 * 1.3, t60 * .4, soft); return norm(pan(x))
def grains(r, seconds, rate, one, kinds=8, loud=1.0, wide=.6, wild=.9):
    """Hundreds of small touches of one kind. rate: how many a second, loud: how strong, each a number or a line. one(k) makes one touch."""
    m = n(seconds); rate, loud = np.broadcast_to(rate, (m,)), np.broadcast_to(loud, (m,)); at = np.nonzero(r.random(m) < rate / SR)[0]; kind = r.integers(0, kinds, len(at)); force = np.minimum(r.lognormal(0, wild, len(at)), 9) * loud[at] * r.choice([-1, 1], len(at)); out = np.zeros((m + n(.4), 2), np.float32)
    for k in range(kinds):
        train = np.zeros(m); np.add.at(train, at[kind == k], force[kind == k]); y = signal.oaconvolve(stereo(train), stereo(one(k)), axes=0)[:len(out)]; out[:len(y)] += y * np.array([1 - wide * np.sin(k * 2.4), 1 + wide * np.sin(k * 2.4)])
    return out
def soft(points, seconds): return curve(points, seconds, "smooth")
def scrape(r, seconds, points, stuff="stone", pitch=700, rate=900, ring=.6, touch=.25): e = soft(points, seconds); return norm(grains(r, seconds, rate * e, lambda k: hit(r, stuff, pitch * 2 ** r.uniform(-.7, .7), touch, ring, 9, .6), 10, e ** 1.3, .5))
def paper(r, seconds, points, heavy=.5, rate=1400, air=-9, wild=1.1):
    e = soft(points, seconds); high_ = 5200 - 3300 * heavy
    def fibre(k): c = high_ * 2 ** r.uniform(-1.3, .8); d = r.uniform(.0012, .005) * (1 + heavy); return band(noise(d * 3, r, 0), c * .55, c * 1.8, 1) * decay(d * 3, d * 2, .0002)[:, None]
    y = norm(grains(r, seconds, rate * e, fibre, 14, .15 + e, .5, wild)); k = np.linspace(0, seconds, len(e)); g = shape(noise(seconds, r, -3), lambda f, t: peak(f, 170 + 620 * np.interp(t, k, e), .8)) * (e * (1 + .4 * drift(seconds, 28, r)))[:, None]; return put(y, norm(g), 0, air)
def cloth(r, seconds, points, tone=900, fine=.5): e = soft(points, seconds); k = np.linspace(0, seconds, len(e)); x = shape(noise(seconds, r, -2.5), lambda f, t: peak(f, tone * (.6 + 1.6 * np.interp(t, k, e)), .75) + .3 * fine * peak(f, tone * 5, .6), 1024); return norm(x * (e * (1 + .55 * drift(seconds, 26 + 30 * fine, r)))[:, None])
def breath(r, seconds, out=True, size=1.0):
    """Air through a throat and an open mouth, whose shape moves."""
    u = lambda t: np.clip(t / seconds, 0, 1); x = shape(noise(seconds, r, -1.5), lambda f, t: peak(f, (720 - 260 * u(t) if out else 620 + 420 * u(t)) / size, .28) + .5 * peak(f, (1500 - 300 * u(t) if out else 1700 + 500 * u(t)) / size, .2) + .22 * peak(f, 2900 / size, .25) + .1 * peak(f, 5200, .5), 1024); a = .22 if out else .7
    return norm(x * (curve([(0, 0), (seconds * a, 1), (seconds * (a + .12), .85), (seconds, 0)], seconds, "smooth") * (1 + .25 * drift(seconds, 24, r)))[:, None])
def ticks(r, seconds, rate, wander=.0):
    """The moments at which something that turns comes round again. rate: turns a second, as a line."""
    f = np.asarray(rate) * (1 + wander * drift(seconds, 20, r)); return np.nonzero(np.diff(np.floor(np.cumsum(f) / SR)) > 0)[0] / SR
def creak(r, seconds, points, stuff="wood", pitch=420, ring=.5, loud=((0, 1), (9, 1))):
    """Something gives way under a load: it sticks and slips, some dozen times a second."""
    train = np.zeros(n(seconds)); at = (ticks(r, seconds, soft(points, seconds), .35) * SR).astype(int); train[at] = np.interp(at / SR, *zip(*loud)) * r.uniform(.3, 1, len(at)) * r.choice([1, 1, 1, .4], len(at)); return norm(signal.oaconvolve(stereo(train), hit(r, stuff, pitch, .3, ring, 14, .5), axes=0).astype(np.float32))
def step(r, heavy=.5, floor="stone"): x = put(hit(r, floor, 330 * r.uniform(.9, 1.1), .5, 1.2, 16, .9), hit(r, "wood", 210 * r.uniform(.92, 1.1), .7, .8, 10, .5), 0, -2); put(x, thump(r, 84, .12), 0, -7 + 8 * heavy); return put(np.pad(x, ((0, n(.12)), (0, 0))), hit(r, floor, 610 * r.uniform(.9, 1.1), .3, .8, 12, .9), r.uniform(.045, .07), -9)
def glove(r):
    """Leather slaps on marble: the palm, and three fingers right behind it."""
    x = blank(.4)
    for at, v, p in ((0, 0, 900), (.009, -6, 1500), (.017, -9, 1900), (.029, -12, 1700)): c = norm(band(noise(.05, r, -1), p * .35, p * 2.2, 1) * decay(.05, .035, .0008)[:, None]); put(x, c, at, v)
    put(x, thump(r, 165, .07, .6), 0, -4); return put(x, hit(r, "stone", 520, .9, .9, 12, .3), 0, -10)
def razor(r, seconds=.32, tail=1.5):
    """The blade of a Gold wakes: a whip of small links slithers, pulls itself together with a hiss that climbs, and is a blade. The snap lies at the end of seconds."""
    x = blank(seconds + tail); e = [(0, .15), (seconds * .7, .7), (seconds, 1)]; put(x, scrape(r, seconds, e, "iron", 2300, 420, .10, .15), 0, -5); h = shape(noise(seconds, r, 0), lambda f, t: peak(f, 1300 * (4.2 ** (np.clip(t / seconds, 0, 1) ** 1.5)), .30)); put(x, norm(h * soft(e, seconds)[:, None] ** 1.6), 0, -6)
    put(x, hit(r, "iron", 1450, .14, .5, 20, 1.2), seconds, 0); put(x, metal(r, 1180, tail, 16, .55, .1, .5, .0004), seconds, -9); b = pulse(np.full(n(.5), 118.), .12) * decay(.5, .4, .004); put(x, high(pan(b), 1400), seconds, -17); return x
def shatter(r, seconds=.9):
    """A glass breaks: the crack, a burst of splinters, and the last of them come to rest on the floor."""
    x = blank(seconds + .3); put(x, norm(high(noise(.05, r, 0), 1500) * decay(.05, .035, .0003)[:, None]), 0, -2); put(x, hit(r, "slate", 1500, .1, .5, 16, 1), 0, -2)
    for _ in range(46): at = min(seconds, r.exponential(.13)); put(x, pan(glass(r, r.uniform(2100, 6800), r.uniform(.05, .3), .3).mean(1), r.uniform(-.7, .7)), at, -6 - 22 * at / seconds - r.exponential(5))
    return x
def drop(r, pitch=1300): t = time(.12); f = pitch * r.uniform(.85, 1.2); return norm(pan(np.sin(phase(f * (1 + 2.2 * t))) * decay(.12, .07, .001) + .3 * np.sin(phase(f * 2.4 * (1 + t))) * decay(.12, .02, .0005), r.uniform(-.6, .6)))
def snow(r, heavy=1.0):
    """A heavy foot goes through a crust of snow and presses what lies below it."""
    x = blank(.6); put(x, grains(r, .3, curve([(0, 900), (.05, 2600), (.3, 300)], .3), lambda k: band(noise(.012, r, -1), 380 * 2 ** (k * .32), 900 * 2 ** (k * .34), 1) * decay(.012, .009, .0003)[:, None], 10, curve([(0, .5), (.04, 1), (.12, .6), (.3, 0)], .3), .4, .7)); x = norm(x); put(x, thump(r, 72, .2, .4, .006), .03, -8 + 4 * heavy); return x
def toll(r, pitch, seconds, warm=.7): return put(bell_tone(r, pitch, seconds, warm), hit(r, "iron", pitch * 2.2, .9, .12, 12, .4), 0, -14)
def purse(r, seconds=.35, many=26):
    x = blank(seconds + .5)
    for i in range(many): at = min(seconds, r.exponential(seconds * .3)); p = r.uniform(1700, 3300); put(x, pan(struck([(p, .10, 1), (p * 1.73, .08, .6), (p * 2.33, .06, .5), (p * 3.9, .04, .3)], .14, r, .0003).mean(1), r.uniform(-.5, .5)), at, -4 - r.exponential(6) - 10 * at / seconds)
    return x

# ---------------------------------------------------------------- voices and strings

def tune(r, seconds, notes, lady=False, open_=.4, effort=.15, vibrato=.006, slide=.08):
    """Somebody hums, who has never learned it. notes: start, MIDI number, length. Each note is reached a little late and from below, trembles only when it stands, and gets rounder as the mouth opens (open_: how far); the voice is rough in the small, as every throat is, and darker when it is soft."""
    t = time(seconds); p, a, w, says = [(0, hz(notes[0][1]) * .955)], [(0, 0)], [(0, 0)], [(0, "m")]
    for i, (at, m, d) in enumerate(notes):
        f = hz(m) * 2 ** (r.normal(0, 7) / 1200); s = slide * r.uniform(.8, 1.3); joined = i + 1 < len(notes) and notes[i + 1][0] < at + d + .05; p += [(at, p[-1][1] if i else f * .955), (at + s, f * 1.006), (at + s * 1.8, f * .998), (at + d * .7, f), (at + d - .005, f * .993)]
        a += [(max(at, a[-1][0] + .001), .5 if i and a[-1][1] > .3 else 0), (at + .09, .8 + .15 * r.random()), (at + d * .55, 1), (at + d - .03, .55 if joined else .3), (at + d + (0 if joined else .12), .5 if joined else 0)]; w += [(at + min(.3, d * .6), 0), (at + d * .85, 1 if d > .5 else .3), (at + d, 0)]; says += [(at + .03, "m"), (at + d * .5, "u" if r.random() < open_ else "m"), (at + d - .02, "m")]
    p.append((seconds + 1, p[-1][1])); a = sorted(a) + [(seconds + 1, 0)]; w = sorted(w) + [(seconds + 1, 0)]; e = curve(a, seconds, "smooth"); f = curve(p, seconds, "smooth") * (1 + .0022 * drift(seconds, 45, r) + .004 * drift(seconds, 2.5, r) + vibrato * curve(w, seconds) * np.sin(phase(5.2 + .7 * drift(seconds, 2, r))))
    x = voice(r, f, says, seconds, lady, effort, .10) * e * (1 + .10 * drift(seconds, 33, r) + .06 * drift(seconds, 6, r)); g = np.linspace(0, seconds, len(e)); return shape(x, lambda q, u: 1 / (1 + (q / (700 + 1900 * np.interp(u, g, e))) ** 2), 1024)
RED = [(0, 62), (1, 65), (2, 64), (3, 57)]   # the song of the mines: D F E A
def red(start, pace, last=1.0, shift=0): return [(start + i * pace, m + shift, last if i == 3 else pace) for i, m in RED]
def bow(r, seconds, notes, size=1.0, press=.5, vib=.0075):
    """One bowed instrument with a body of wood. size 1 is a cello, .5 a violin. Its strength and its colour live with every note, and vibrato comes only when a note stands."""
    t = time(seconds); p, a, w = [(0, hz(notes[0][1]))], [(0, 0)], [(0, 0)]
    for i, (at, m, d) in enumerate(notes): f = hz(m); p += [(at - .03 if i else 0, p[-1][1]), (at + .035, f), (at + d - .031, f)]; a += [(at + .001, .30 if i else 0), (at + min(.16, d * .4), .9), (at + d * .7, 1), (at + d - .002, .32 if i + 1 < len(notes) else 0)]; w += [(at + .12, 0), (at + min(d * .7, .5), 1), (at + d - .01, .8), (at + d, 0)]
    p.append((seconds + 1, p[-1][1])); a.append((seconds + 1, 0)); w.append((seconds + 1, 0)); f = curve(sorted(p), seconds, "smooth") * (1 + vib * curve(sorted(w), seconds) * np.sin(phase(5.3 + .5 * drift(seconds, 2, r))) + .0016 * drift(seconds, 16, r)); e = curve(sorted(a), seconds, "smooth") * (1 + .07 * drift(seconds, 9, r))
    x = (saw(f, r.random()) + .10 * press * band(noise(len(t), r, -.5, False), 900, 6500) * (1 + .8 * pulse(f, .2))) * e; q = rng("body of a cello"); tones_ = np.sort(np.concatenate([[98, 176, 205, 290], q.uniform(320, 1400, 16), q.uniform(1400, 4200, 12)])) / size; b = struck([(g, .13 * (150 / (g * size)) ** .45, (g * size / 150) ** -.42 * q.uniform(.5, 1.2)) for g in tones_], .16, q).mean(1); y = norm(signal.oaconvolve(x, b)[:len(x)].astype(np.float32)) + .16 * norm(low(x.astype(np.float32), 2600)); cut = 700 + 3400 * press * e; k = np.linspace(0, seconds, len(e)); return norm(pan(shape(y.astype(np.float32), lambda g, u: 1 / (1 + (g / (np.interp(u, k, cut) / size ** .6)) ** 2.5), 1024)))
def bark(r, seconds, base, lady=False):
    """Somebody is angry: short hard syllables with stops between them, each on a pitch of its own, and the last one falls. No words."""
    t, says, p, a, bits = 0, [], [], [], []
    while t < seconds - .05:
        d = min(r.uniform(.075, .15), seconds - t); last = t + d > seconds - .12; v = r.choice(list("aeAe@o"), 2); f = base * r.uniform(.95, 1.4) * (1.05 if last else 1); says += [(t, v[0]), (t + d * .8, v[1])]; p += [(t, f * .93), (t + d * .3, f), (t + d * .95, f * (.66 if last else .9))]; a += [(t, 0), (t + .012, 1), (t + d * .55, .85), (t + d * .88, .06), (t + d * .97, 0)]; bits.append((t, r.uniform(1300, 4200), r.uniform(.4, 1))); t += d + r.choice([.0, .02, .05])
    x = voice(r, curve(p, seconds, "smooth"), says, seconds, lady, 1, .3) * curve(a, seconds); x = np.tanh(2.4 * x).astype(np.float32)
    for at, c, v in bits: b = band(noise(.028, r, 0, False), c * .6, c * 1.7) * decay(.028, .024, .002); i = n(at); e = min(len(x), i + len(b)); x[i:e] += b[:e - i] * v * 1.6
    return norm(x)
def far_people(r, seconds, mood, people=40, dark=900): return norm(high(low(crowd(r, seconds, mood, people), dark, 2), 160))
def cough(r, pitch=150, size=1.0):
    """The throat bursts open, the voice tears through behind it, and the chest gives a second, weaker push."""
    x = np.zeros(n(.62), np.float32)
    for at, d, v in ((0, .19, 1), (.27, .15, .55)):
        t = time(d); b = shape(noise(d, r, -.5, False), lambda f, u: peak(f, 900 / size, .4) + .7 * peak(f, 1750 / size, .3) + .35 * peak(f, 3300, .5), 1024) * decay(d, d * .8, .004); g = voice(r, pitch * curve([(0, 1.25), (.05, 1.1), (d, .7)], d) * (1 + .09 * drift(d, 90, r)), [(0, "a"), (d, "@")], d, False, .9, .9) * decay(d, d * 1.1, .012); y = norm(b) * .8 + norm(g) * .7; i = n(at); x[i:i + len(y)] += y * v
    return norm(np.tanh(x * 1.6))

# ---------------------------------------------------------------- questions of violence and threat

@sound("ask_duel", "ui", loud=-21)
def ask_duel(r, k):
    """Somebody is challenged. The glove lies on the marble, a razor hisses stiff, the hall falls silent, and one low bell says that it counts."""
    x = blank(3.8); put(x, glove(r), 0, 0); put(x, far_people(r, 1.5, "murmur", 40, 1700) * curve([(0, .55), (.12, 1), (.5, .55), (1.3, 0), (1.5, 0)], 1.5, "smooth")[:, None], .02, -15); put(x, pan(razor(r, .30, 1.4).mean(1), .25), .5, 1); put(x, toll(r, hz(45), 3.0, .9), 1.62, -5); put(x, thump(r, 55, .5, .3, .006), 1.62, -12)
    put(x, strings(r, hz(38), 2.6, 6, 1.0, 1.0, .15, .003), .9, -15); return inside(x, HALL, .34)
@sound("ask_pirate", "ui", loud=-22)
def ask_pirate(r, k):
    """A stolen broadcast. The carrier is torn open in bursts, and through the holes somebody hums the song of the mines, close to a bad microphone."""
    d = 3.5; v = pan(tune(r, d, red(.62, .52, .95), False, .6, .35, .007)); wow = 1 + .006 * drift(d, 2.5, r); v = speed(np.pad(v, ((0, 4000), (0, 0))), wow)[:n(d)]; gate = np.interp(time(d), *zip(*[(0, 0), (.55, 0), (.57, 1), (1.40, 1), (1.405, .1), (1.45, .1), (1.455, 1), (2.32, 1), (2.325, .15), (2.38, 1), (d, 1)]))
    loud = curve([(0, 0), (.02, 1), (.10, .9), (.13, .12), (.27, .1), (.29, .8), (.50, .7), (.56, .10), (1.39, .08), (1.41, .75), (1.46, .10), (2.31, .10), (2.33, .6), (2.39, .1), (3.05, .14), (3.12, 1), (3.24, .8), (3.27, 0), (d, 0)], d); s = shape(noise(d, r, -.5), lambda f, t: peak(f, 1500 * 2 ** (.9 * np.sin(t * 9 + np.sin(t * 5.3))), .8) + .35, 1024); s = norm(s * (1 + .7 * drift(d, 60, r))[:, None]) + .8 * crackle(r, d, 70, 2200)[:n(d)]; m = min(len(v), n(d)); y = blank(d)
    y[:m] += norm(v)[:m] * gate[:m, None] * .8; y += norm(s) * loud[:, None] * 1.1; y += pan(np.sin(phase(1180 + 260 * drift(d, 1.2, r))) * (.022 + .05 * loud) * (time(d) < 3.26)); y = radio(y, 330, 3300, 2.2); y[n(3.268):] = 0; put(y, hit(r, "iron", 900, .3, .15, 8, .8), 3.262, -10); return inside(put(blank(3.9), y), CHAMBER, .14)
@sound("ask_strike", "ui", loud=-23)
def ask_strike(r, k):
    """Machines stop one by one: first the press, then the saw, then the drill, and last the great fan, until the hall is quiet."""
    d = 3.6; x = blank(d); t = time(d)
    for at in ticks(r, d, curve([(0, 5.2), (.62, 5.2), (1.05, 1.6), (1.14, 0), (d, 0)], d)): put(x, hit(r, "iron", 240, .45, .26, 16, .9), at, -1); put(x, thump(r, 98, .12), at, -5)
    f = 640 * curve([(0, 1), (1.15, 1), (1.9, .22), (2.0, .2), (d, .2)], d, "exp"); saw_ = band(pulse(f * (1 + .01 * drift(d, 30, r)), .3) + .6 * noise(d, r, 0, False) * (pulse(f / 9, .5) > 0), 380, 4200) * curve([(0, 1), (1.15, 1), (1.85, .15), (2.0, 0), (d, 0)], d, "smooth"); put(x, pan(norm(saw_), .55), 0, -10)
    go = curve([(0, 15), (1.75, 15), (2.25, 5), (2.45, 0), (d, 0)], d)
    for at in ticks(r, d, go, .1): put(x, pan(hit(r, "stone", 760 * r.uniform(.9, 1.1), .25, .7, 9, 1).mean(1), -.6), at, -5 - 5 * (at > 1.8))
    v = curve([(0, 1), (2.1, 1), (3.3, .16), (d, .12)], d, "exp"); fan = shape(noise(d, r, -3.5), lambda f, u: peak(f, 260 * np.interp(u, t[::480], v[::480]) + 40, .9)); put(x, norm(fan) * ((.75 + .25 * np.sin(phase(13 * v))) * curve([(0, 1), (2.1, 1), (3.3, .12), (d, 0)], d, "smooth"))[:, None], 0, -7); put(x, pan(partials(98 * v, [1, .6, .5, .3, .2, .1], d, r, .3) * curve([(0, 1), (2.1, 1), (3.2, .15), (d, 0)], d, "smooth")), 0, -25)
    put(x, hit(r, "iron", 410, .5, .5, 14, .7), 3.12, -9); return inside(fade(x, .05), TUNNEL, .3)
@sound("ask_fire", "ui", loud=-22)
def ask_fire(r, k):
    """Fire has taken hold of something large. It breathes in gusts, a beam gives way at 1.33, and single people call out behind it, far away, one after another."""
    d = 3.2; x = blank(d); gust = np.clip(.42 + .55 * drift(d, 3.2, r) + .35 * drift(d, 12, r), .06, 1.3) * curve([(0, .15), (.10, .8), (2.4, .9), (d, 0)], d, "smooth"); u = np.linspace(0, d, len(gust)); put(x, norm(shape(noise(d, r, -3), lambda f, t: peak(f, 130 + 260 * np.interp(t, u, gust), .85) + .10 * np.interp(t, u, gust) * peak(f, 1300, .9), 1024) * gust[:, None]), 0, -1)
    e = curve([(0, .3), (.1, 1), (2.6, .9), (d, 0)], d, "smooth")[:, None]; put(x, crackle(r, d, 34, 1300, .008) * e, 0, 0); put(x, crackle(r, d, 60, 3000, .002) * e, 0, -7); put(x, creak(r, .3, [(0, 20), (.3, 90)], "wood", 330), 1.02, -7); put(x, hit(r, "wood", 170, .4, 1.6, 20, 1.2), 1.33, 0); put(x, thump(r, 78, .3), 1.33, -2); put(x, rubble(r, 1.0, 60, 900), 1.36, -9)
    c = blank(3.0)
    for at, f, z, lady, w, v in ((.22, 215, .55, False, -.6, 0), (.82, 390, .7, True, .5, -2), (1.52, 240, .45, False, .1, -1), (1.98, 430, .6, True, -.7, -4), (2.06, 200, .7, False, .7, -2)): q = voice(r, f * curve([(0, .78), (z * .25, 1.12), (z * .6, 1), (z, .7)], z, "smooth") * (1 + .02 * drift(z, 30, r)), [(0, "e"), (z * .3, "a"), (z, "o")], z, lady, 1, .35) * curve([(0, 0), (.04, 1), (z * .7, .8), (z, 0)], z); put(c, pan(np.tanh(2 * q).astype(np.float32), w), at, v)
    y = norm(echo(high(low(c, 1500), 260), room(**OPEN), .9, .3)); put(x, y, .0, -4); return inside(x, OPEN, .12)
@sound("ask_threat", "ui", loud=-22)
def ask_threat(r, k):
    """Rifles, blades, blood: a dark blow, and a low string that is held and leans against its neighbour."""
    x = blank(3.0); put(x, drum(r, 52, 1.4, .45, .4, 1, .3), 0, 0); put(x, hit(r, "iron", 138, .9, .8, 22, .7), 0, -5); put(x, low(boom(r, 1.4, 44, 1.6, .5, .1, .8, 0, .7), 900), 0, -5); d = 2.7; e = curve([(0, .25), (.9, 1), (1.7, .8), (d, 0)], d, "smooth")[:, None]; g = blank(d); put(g, bow(r, d, [(0, 38, d)], 1.5, .8, .003), 0, -3); put(g, bow(r, d, [(0, 50, d)], 1.2, .7, .003), 0, -3); put(g, strings(r, hz(50), d, 7, .5, .8, .6, .002, True), 0, 0); put(g, strings(r, hz(51), d - .5, 5, 1.0, .7, .6, .002, True), .5, -5); put(x, norm(g) * e, .06, -5)
    for at, p, w in ((.74, 620, -.5), (.86, 880, -.5), (1.42, 560, .5), (1.53, 800, .5)): put(x, pan(hit(r, "iron", p, .3, .14, 14, .9).mean(1), w), at, -7)
    return inside(x, HALL, .22)
@sound("ask_quarrel", "ui", loud=-23)
def ask_quarrel(r, k):
    """Two sharp voices behind a closed door, first in turn, then at once. A glass breaks at 1.4, and nobody says anything any more."""
    x = blank(3.0); q = blank(1.6)
    for at, d, base, lady, w, v in ((0, .50, 158, False, -.35, 0), (.47, .44, 285, True, .35, -1), (.83, .55, 170, False, -.35, 0), (.94, .44, 320, True, .35, 0)): put(q, pan(bark(r, d, base, lady), w), at, v)
    door = shape(inside(q, CELL, .5), lambda f, t: 1 / (1 + (f / 820) ** 2.2) + .20 * peak(f, 1750, .3) + .10 * peak(f, 2900, .25), 1024); put(x, norm(door), 0, -2); put(x, shatter(r, 1.0), 1.4, 1); put(x, hit(r, "wood", 210, .5, 1, 14, .7), 1.39, -8); put(x, thump(r, 120, .1), 1.4, -8); put(x, bow(r, 1.4, [(0, 45, 1.4)], 1.3, .25, .002), 1.5, -17); return inside(x, CHAMBER, .32)

# ---------------------------------------------------------------- what is hidden

@sound("ask_hidden", "ui", loud=-23)
def ask_hidden(r, k):
    """A secret below the ground. A lift goes down and down, the joints of its rails go by, and then the walls are gone: an immense cave, with life in it, far away."""
    x = blank(4.6); d = 2.35; t = time(d); f = 92 * curve([(0, .55), (.35, 1), (1.7, .92), (d, .42)], d, "smooth"); m = low(pan(pulse(f, .3) * .5 + .08 * np.sin(phase(f / 2))), 620) + .5 * norm(shape(noise(d, r, -3), lambda q, u: peak(q, 420 - 110 * u, .8))) * (1 + .3 * drift(d, 14, r))[:, None]; lift = norm(m) * curve([(0, .25), (.12, .8), (.5, 1), (1.8, .7), (d, 0)], d, "smooth")[:, None]
    put(lift, scrape(r, d, [(0, .3), (.4, 1), (1.8, .8), (d, 0)], "iron", 900, 260, .15), 0, -9)
    for at in ticks(r, d, curve([(0, 1.5), (.5, 4.2), (1.7, 3.6), (d, .8)], d), .04): put(lift, hit(r, "iron", 310, .6, .25, 14, .6), at, -2); put(lift, hit(r, "iron", 335, .6, .22, 14, .6), at + .045, -6)
    put(x, inside(shape(high(lift, 85), lambda q, u: 1 / (1 + (q / (3600 * .32 ** u)) ** 2)), CELL, .3), 0, -2); put(x, hit(r, "iron", 175, .9, .5, 18, .6), 2.3, -6); put(x, thump(r, 58, .4), 2.3, -5); c = blank(2.0)
    put(c, hit(r, "iron", 880, .3, .4, 10, .7), .40, -12); put(c, hit(r, "iron", 830, .3, .4, 10, .7), .86, -14); put(c, far_people(r, 1.7, "murmur", 26, 1300) * curve([(0, 0), (.7, 1), (1.7, 0)], 1.7, "smooth")[:, None], .1, -8); put(c, drop(r, 1100), .66, -13); put(c, strings(r, hz(38), 1.7, 6, .7, .8, .1), 0, -11); put(c, strings(r, hz(57), 1.7, 6, .8, .8, .1), 0, -19); put(x, echo(c, room(**CAVE), .85, .45), 2.32, -1); return fade(x[:n(4.6)], 0, 1.0)
@sound("ask_ice", "ui", loud=-23)
def ask_ice(r, k):
    """Obsidians. The wind goes over the ice, somebody very heavy comes through the snow, and a horn answers from far away."""
    d = 3.9; x = blank(5.4); w = norm(wind(r, d, 230, 820, .8, .45, -3)) * curve([(0, .15), (.12, .7), (1.0, 1), (2.6, .75), (d, 0)], d, "smooth")[:, None]; put(x, w, 0, -4); put(x, hiss(r, d, 2600, 7000, -2) * ((.4 + .6 * drift(d, 3, r, 0, 1)) * curve([(0, 0), (.4, 1), (3, .7), (d, 0)], d, "smooth"))[:, None], 0, -17)
    for i, at in enumerate((.34, 1.02, 1.72, 2.40)): put(x, pan(snow(r).mean(1), (-.12, .1)[i % 2]), at, -1 + .6 * i)
    h = blank(2.2); put(h, brass(r, hz(38), 2.1, 4, .35, .9, .5, True)); put(h, brass(r, hz(45), 2.0, 3, .45, .9, .4, True), .05, -6); put(h, brass(r, hz(50), 2.0, 3, .5, .9, .3, True), .05, -9); put(x, width(echo(high(low(h, 1300), 90), room(**OPEN), .8, .5), .45), 1.30, -11); return fade(inside(fade(x, 0, 1.2), OPEN, .12)[:n(5)], 0, .8)
@sound("ask_snakes", "ui", loud=-24)
def ask_snakes(r, k):
    """Something hisses in the tunnel, and something else answers it on the other side. Scales on stone, and drops."""
    d = 2.9; x = blank(d)
    for at, long, w, v, c in ((.0, 1.15, -.55, -2, 4300), (1.18, .95, .6, -5, 5200)): h = shape(noise(long, r, .5, False), lambda f, t: peak(f, c * (1 - .16 * t), .34) + .35 * peak(f, c * .47, .3) + .15 * peak(f, 900, .4)); put(x, pan(norm(h * curve([(0, 0), (.07, .55), (long * .45, 1), (long * .7, .7), (long, 0)], long, "smooth") * (1 + .45 * drift(long, 38, r))), w), at, v)
    s = scrape(r, 2.2, [(0, .1), (.5, .7), (.9, .2), (1.5, .8), (2.2, 0)], "bone", 900, 420, .3, .3); put(x, s, .1, -6); put(x, cloth(r, 2.2, [(0, .2), (.5, 1), (.9, .3), (1.5, .9), (2.2, 0)], 420, 0), .1, -10)
    for at, p, v in ((.62, 1150, -3), (1.55, 860, -3), (2.16, 1400, -6)): put(x, drop(r, p), at, v)
    put(x, rumble(r, d, 130, 1.2, .3) * curve([(0, 0), (.4, 1), (2.2, .7), (d, 0)], d, "smooth")[:, None], 0, -13); return inside(x, TUNNEL, .42)
@sound("ask_dark", "ui", loud=-24)
def ask_dark(r, k):
    """A cell or a back room: a chain is moved, a tool is put back into a tray of steel, and somebody holds his breath."""
    x = blank(3.3); lamp = pulse(np.full(n(3.1), 100.), .12) * (.8 + .2 * drift(3.1, 9, r)); put(x, pan(band(lamp, 180, 2400)) * curve([(0, 0), (.08, 1), (2.7, 1), (3.1, 0)], 3.1, "smooth")[:, None], 0, -31); put(x, hum(r, 3.1, 50, (.5, 1, .5, .3, .2, .1)) * curve([(0, 0), (.1, 1), (2.6, 1), (3.1, 0)], 3.1, "smooth"), 0, -34)
    c = grains(r, .8, curve([(0, 40), (.2, 75), (.55, 30), (.8, 0)], .8), lambda j: hit(r, "iron", 620 * 2 ** r.uniform(-.4, .9), .3, r.uniform(.15, .3), 12, .7), 12, curve([(0, .35), (.2, 1), (.55, .5), (.8, .1)], .8), .3, .6); put(x, norm(c), .03, -2); put(x, scrape(r, .55, [(0, .3), (.2, 1), (.55, 0)], "iron", 420, 300, .3, .4), .05, -13)
    tray = lambda v, at, p: (put(x, hit(r, "iron", p, .16, .5, 18, .9), at, v), put(x, hit(r, "iron", 285, .5, .45, 20, .5), at + .001, v - 3)); tray(-3, 1.18, 2050); tray(-9, 1.245, 1650); tray(-7, 1.56, 2400); put(x, scrape(r, .16, [(0, .2), (.1, 1), (.16, 0)], "iron", 2600, 300, .1, .15), 1.40, -14)
    put(x, breath(r, .72, False), 1.98, -6); put(x, breath(r, .4, True), 2.72, -16); return inside(x, CELL, .34)

# ---------------------------------------------------------------- the mines, and grief

@sound("ask_rockfall", "ui", loud=-20)
def ask_rockfall(r, k):
    """A mine comes down, far below: the props groan, the roof breaks, and then there is only dust and one last stone."""
    x = blank(4.5); put(x, creak(r, .42, [(0, 25), (.42, 80)], "wood", 260, 1), 0, -9); put(x, hit(r, "stone", 190, .5, 2.5, 24, 1), .40, -3); b = blank(3.2)
    for at, p, z, v in ((0, 52, 1.0, 0), (.34, 44, 1.2, 1), (.83, 60, .9, -4)): put(b, boom(r, 2.2, p, 1.6, .8, .15, 1, 0, z), at, v)
    put(b, rubble(r, 2.0, 80, 420), .05, 0); put(b, rubble(r, 2.2, 70, 900), .15, -6)
    for at, p, v in ((.22, 180, -1), (.52, 240, -2), (.74, 150, 0), (1.02, 270, -5), (1.31, 210, -8)): put(b, hit(r, "stone", p, .6, 3, 24, .8), at, v); put(b, thump(r, p * .38, .2), at, v - 2)
    put(x, low(norm(b), 2600, 1), .44, 0); dust = shape(noise(3.2, r, -1.5), lambda f, t: peak(f, 1900 - 330 * t, .9)) * curve([(0, 0), (.8, 1), (1.7, .5), (3.2, 0)], 3.2, "smooth")[:, None]; put(x, norm(dust), .9, -19); put(x, rubble(r, 1.9, 22, 2100), 1.7, -20); put(x, hit(r, "stone", 940, .3, 1, 12, .8), 3.36, -21); put(x, hit(r, "stone", 860, .3, 1, 12, .8), 3.50, -26); return inside(x, TUNNEL, .42, 90)
@sound("ask_knock", "ui", loud=-24)
def ask_knock(r, k):
    """They are alive down there. Three knocks on a pipe, a pause, three knocks: they come through the rock, and the second time with less strength."""
    x = blank(4.4)
    for at, v in ((0, 0), (.5, -1), (1.0, -.5), (2.2, -2.5), (2.7, -4), (3.2, -3)): h = put(hit(r, "iron", 292 * r.uniform(.995, 1.005), .5, 1.1, 20, .8), hit(r, "iron", 118, .9, .9, 12, .4), 0, -4); put(x, low(h, 1700, 1), at, v); put(x, thump(r, 95, .12), at, v - 5); put(x, hit(r, "stone", 430, .5, 1, 12, .6), at, v - 9); put(x, rubble(r, .25, 24, 2300), at + .05, v - 30)
    d = 4.2; put(x, shape(noise(d, r, -4), lambda f, t: peak(f, 150 + 30 * np.sin(t * 2), .9)) * (curve([(0, 0), (.3, 1), (3.5, 1), (d, 0)], d, "smooth") * (1 + .3 * drift(d, 2, r)))[:, None], 0, -19); put(x, drop(r, 1000), 1.62, -15); put(x, drop(r, 1350), 3.71, -18); return inside(x, TUNNEL, .5)
@sound("ask_song", "ui", loud=-24)
def ask_song(r, k):
    """The forbidden song. A woman hums four notes in a tunnel, not for anybody, and then it is quiet, and one hears that somebody listened."""
    d = 3.4; x = blank(4.3); notes = [(.16, 62, .56), (.72, 65, .60), (1.32, 64, .58), (1.90, 57, 1.05)]; put(x, breath(r, .20, False, .9), 0, -20); put(x, pan(tune(r, d, notes, True, .5, .22, .009, .09))); put(x, drop(r, 1050), 3.22, -17); put(x, drop(r, 1500), 3.80, -24); a = shape(noise(4.2, r, -4), lambda f, t: peak(f, 170, .9)) * curve([(0, 0), (.4, 1), (3.4, 1), (4.2, 0)], 4.2, "smooth")[:, None]; put(x, norm(a), 0, -28); return inside(x, TUNNEL, .62)
@sound("ask_grief", "ui", loud=-24)
def ask_grief(r, k):
    """Somebody is dead. A low bell, and one cello that reaches up a sixth and has to come down again."""
    x = blank(4.4); put(x, toll(r, hz(50), 4.2, .95), 0, -4); put(x, toll(r, hz(45), 3.0, 1), .004, -15); put(x, bow(r, 4.1, [(.42, 50, .60), (1.02, 58, .92), (1.94, 57, .46), (2.40, 53, .46), (2.86, 52, 1.15)], 1, .5, .008), 0, 0); return inside(x, HALL, .4)
@sound("ask_sick", "ui", loud=-26)
def ask_sick(r, k):
    """A fever. A long room full of beds: somebody coughs, cloth is wrung out over a bowl, another one coughs far behind."""
    x = blank(3.4); put(x, shape(noise(3.2, r, -4), lambda f, t: peak(f, 210, .9)) * curve([(0, 0), (.1, 1), (2.6, 1), (3.2, 0)], 3.2, "smooth")[:, None], 0, -18); put(x, breath(r, .28, False), .06, -17); put(x, low(pan(cough(r, 165), -.25), 2600), .34, -1); put(x, breath(r, .55, True), 1.02, -16); put(x, cloth(r, .75, [(0, 0), (.16, 1), (.3, .4), (.5, .9), (.75, 0)], 620, .3), 1.12, -10)
    for at in (1.62, 1.70, 1.83, 1.90, 2.06): put(x, drop(r, 900), at, -19)
    put(x, echo(low(pan(cough(r, 205, .87), .6), 1300), room(**CHAMBER), .7, .4), 2.12, -10); put(x, hit(r, "iron", 1250, .3, .5, 10, .4), 1.96, -22); return inside(x, dict(t60=1.3, dark=.7, size=.4, before=.01, seed="a ward"), .4)

# ---------------------------------------------------------------- guests, hope and business

@sound("ask_oath", "ui", loud=-24)
def ask_oath(r, k):
    """A stranger kneels. The feast falls silent, one pair of steps comes up the hall, a knee touches the stone, and a warm chord holds its breath."""
    x = blank(4.0); f = put(far_people(r, 1.3, "murmur", 44, 2300), glass(r, 1900, .3, .6), .22, -14); put(f, glass(r, 2300, .25, .6), .47, -16); put(x, f[:n(1.3)] * curve([(0, .3), (.09, 1), (.42, .9), (1.0, .1), (1.3, 0)], 1.3, "smooth")[:, None], 0, -5)
    for i, at in enumerate((.92, 1.38, 1.85)): put(x, step(r, .5), at, -7 + 1.5 * i)
    put(x, hit(r, "iron", 420, .5, .2, 14, .7), 2.30, -9); put(x, thump(r, 86, .16), 2.30, -7); put(x, cloth(r, .3, [(0, 0), (.1, 1), (.3, 0)], 600, .2), 2.12, -17); d = 1.9; g = blank(d)
    for p, v in ((34, -2), (41, -2), (50, -3), (57, -4), (65, -6)): put(g, strings(r, hz(p), d, 7, .45, .7, .32, .004), 0, v)
    put(g, choir(r, hz(50), d, 6, "o", .5, .7, False, .2), 0, -8); put(x, norm(g), 2.05, -4); return inside(x, HALL, .34)
@sound("ask_guest", "ui", loud=-25)
def ask_guest(r, k):
    """Three knocks. The bolt is drawn, and a large door swings open into a hall."""
    x = blank(2.7)
    for at, v in ((0, -1), (.31, -2), (.63, 0)): put(x, hit(r, "wood", 148, .6, 1.8, 20, .7), at, v); put(x, thump(r, 86, .16), at, v - 3); put(x, hit(r, "bone", 700, .5, .6, 8, .6), at, v - 12)
    put(x, hit(r, "iron", 520, .35, .25, 14, .8), 1.10, -8); put(x, hit(r, "iron", 390, .4, .3, 14, .7), 1.17, -6); put(x, creak(r, .95, [(0, 14), (.35, 34), (.7, 26), (.95, 9)], "wood", 230, .9, loud=[(0, .3), (.3, 1), (.95, .1)]), 1.22, -11); a = whoosh(r, 1.2, 160, 520, 240, .5, .8, -4, .2, (-.3, .3)); put(x, a, 1.18, -10); put(x, far_people(r, 1.1, "hush", 20, 1500) * np.hanning(n(1.1))[:, None], 1.45, -22); return inside(x, COURT, .36)
@sound("ask_truce", "ui", loud=-24)
def ask_truce(r, k):
    """A messenger under a white flag: a horn that asks and does not call to arms, and a letter that is unrolled."""
    x = blank(4.4); h = blank(2.1); put(h, brass(r, hz(57), .62, 3, .09, .16, .35), 0, -2); put(h, brass(r, hz(62), 1.35, 3, .10, .7, .4), .56, 0); put(h, brass(r, hz(50), 1.35, 2, .2, .8, .2), .56, -9); put(x, width(echo(low(h, 2400), room(**OPEN), .7, .6), .5), 0, 0); put(x, paper(r, .55, [(0, .1), (.14, 1), (.3, .45), (.42, .8), (.55, 0)], .6, 1100, -7), 1.82, -3); put(x, thump(r, 160, .06, .3, .004), 2.28, -19); put(x, paper(r, .12, [(0, 1), (.12, 0)], .7, 1200, -6), 2.27, -5); return inside(fade(x, 0, 1.2), CHAMBER, .16)
@sound("ask_hope", "ui", loud=-25)
def ask_hope(r, k):
    """Something good, and it is not certain yet: strings that open upwards in D major and stay on a ninth."""
    d = 3.4; g = blank(d)
    for at, p, v in ((0, 38, -5), (0, 50, 0), (.05, 57, -1), (.50, 62, -2), (.95, 66, -2), (1.40, 69, -3), (1.85, 76, -7)): put(g, strings(r, hz(p), d - at, 9, .38 if at else .16, 1.15, .32 + .05 * at, .005), at, v)
    put(g, pizz_(r, hz(50)), .0, -10); put(g, choir(r, hz(62), 2.2, 6, "a", .9, 1.0, True, .15), 1.0, -13); return inside(g * curve([(0, .6), (1.9, 1), (d, .7)], d, "smooth")[:, None], HALL, .32)
def pizz_(r, pitch, seconds=1.6): return low(pluck(r, pitch, seconds, .3, .1), 1800)
def console(r, pitch, seconds=.6, soft_=.012): t = time(seconds); f = np.full(len(t), float(pitch)); return pan(((np.sin(phase(f) + 1.0 * np.exp(-t / .07) * np.sin(phase(f * 2))) + .25 * np.sin(phase(f * 1.004)) + .12 * np.sin(phase(f * 3.01)) * np.exp(-t / .1)) * decay(seconds, seconds * .9, soft_)).astype(np.float32))
@sound("ask_ship", "ui", loud=-25)
def ask_ship(r, k):
    """A captain of the Blues. The bridge hums, three calm tones answer each other, and somebody strikes the ship's bell twice."""
    d = 3.3; x = blank(d); put(x, high(engine(r, d, 58, .3, .3), 90) * curve([(0, .2), (.12, .9), (2.5, 1), (d, 0)], d, "smooth")[:, None], 0, -14)
    for at, p, w, v in ((.02, 74, -.4, -7), (.27, 69, .3, -9), (.52, 77, -.1, -9), (2.15, 69, .4, -14)): put(x, console(r, hz(p)) * np.array([1 - w, 1 + w]), at, v)
    for at, v in ((1.10, 0), (1.42, -2)): put(x, bell_tone(r, hz(86), 2.4, .3), at, v - 1); put(x, hit(r, "iron", 2400, .15, .15, 14, .9), at, v - 9)
    return inside(x, BRIDGE, .3)
@sound("ask_court", "ui", loud=-27)
def ask_court(r, k):
    """Books and business: two leaves are turned, a stamp comes down, and the pans of a scale swing until they agree."""
    x = blank(2.4); put(x, paper(r, .24, [(0, .5), (.09, 1), (.24, .2)], .7, 950, -4), 0, -5); put(x, paper(r, .22, [(0, .3), (.1, 1), (.22, .1)], .6, 950, -4), .30, -7); put(x, hit(r, "wood", 205, .7, 1, 14, .6), .74, 0); put(x, thump(r, 108, .12), .74, -3); put(x, paper(r, .05, [(0, 1), (.05, 0)], .8, 900), .74, -10)
    for i, at in enumerate((1.08, 1.21, 1.35, 1.52, 1.70)): put(x, pan(hit(r, "brass", (930, 1010)[i % 2], .3, .3, 10, .3).mean(1), (-.4, .4)[i % 2]), at, -7 - 2.2 * i)
    put(x, creak(r, .7, [(0, 22), (.7, 7)], "iron", 1500, .15, loud=[(0, 1), (.7, 0)]), 1.06, -20); return inside(x, CHAMBER, .32)
@sound("ask_gala", "ui", loud=-26)
def ask_gala(r, k):
    """A gala: behind two doors a small orchestra plays a waltz, glasses touch, and everybody is charming."""
    d = 3.6; b = .335; o = blank(d)
    for i in range(3):
        at = i * 3 * b; root, a, c = ((50, 57, 65), (55, 58, 64), (57, 61, 67))[i]; put(o, bow(r, b * 1.3, [(0, root - 12, b * 1.2)], 1.2, .4, .002) * curve([(0, 1), (b * .5, .6), (b * 1.3, 0)], b * 1.3)[:, None], at, -9); put(o, pizz_(r, hz(root), .5), at, -2)
        for j in (1, 2): [put(o, strings(r, hz(p), b * .62, 5, .015, .10, .5), at + j * b + r.uniform(0, .01), -3) for p in (a, c)]
    line = [(0, 77, b * 2), (b * 2, 76, b), (b * 3, 74, b), (b * 4, 70, b), (b * 5, 74, b), (b * 6, 73, b * 2.6)]
    for w in (-.3, .3): put(o, bow(r, d, line, .5, .5, .009) * np.array([1 - w, 1 + w]), 0, -5)
    x = blank(d); put(x, echo(high(low(norm(o), 2300), 120), room(**COURT), .5, .7)[:n(d)] * curve([(0, .2), (.09, .8), (.5, 1), (2.6, .9), (d, 0)], d, "smooth")[:, None], 0, 0); put(x, far_people(r, d, "murmur", 36, 1900) * curve([(0, .2), (.1, .9), (2.6, 1), (d, 0)], d, "smooth")[:, None], 0, -9)
    for at, p, w in ((.62, 2050, -.4), (.655, 2380, -.35), (1.86, 1880, .5), (2.41, 2600, .1)): put(x, pan(glass(r, p, .55, .35).mean(1), w), at, -11)
    return inside(x, CHAMBER, .2)
@sound("ask_opera", "ui", loud=-26)
def ask_opera(r, k):
    """An orchestra tunes. The oboe gives the A, one desk after another slides into it and tries its fifths, a flute runs over it, somebody lays down his bow."""
    d = 3.5; x = blank(d); t = time(2.5); f = 440 * (1 + .004 * np.sin(phase(5.2 + .5 * drift(2.5, 2, r))) * np.minimum(1, t)) * curve([(0, .985), (.09, 1), (2.5, 1)], 2.5); o = (pulse(f, .16) + .06 * noise(2.5, r, 0, False)) * curve([(0, 0), (.07, 1), (1.8, .8), (2.5, 0)], 2.5, "smooth"); put(x, low(bell(bell(pan(o, .15), 1150, 7, 2), 2900, 4, 2), 4200, 1), 0, -6)
    put(x, strings(r, hz(57), 2.8, 12, .8, .8, .3, .001), .35, -8); put(x, strings(r, hz(69), 2.4, 12, .9, .8, .3, .001), .7, -11); own = ((.30, 57, 50, -.6, .6), (.48, 69, 62, .5, .5), (.80, 62, 55, .7, .8), (1.02, 57, 50, -.2, .72), (1.18, 69, 76, -.75, .5), (1.36, 45, 38, .4, 1.1), (1.55, 62, 69, .15, .55), (1.80, 50, 43, -.45, 1.0), (2.02, 69, 62, .8, .5))
    for i, (at, p, q, w, s) in enumerate(own):
        long = r.uniform(.8, 1.25); half = long * r.uniform(.4, .55); wrong = r.uniform(-.55, .4); g = lambda m, v: bow(r, long, [(0, m + wrong, half * .5), (half * .5, m + wrong * .2, half * .5), (half, m, long - half)], s, .45, .002) * v; y = put(g(p, 1), g(q, .8), .04 * r.random()); put(x, pan(y.mean(1), w), at, -8 - (4 if p < 55 else 0))
    for i, m in enumerate((69, 74, 76, 78, 81, 78, 74)): f = hz(m + 12); z = .125; put(x, pan(((np.sin(phase(np.full(n(z), f))) + .2 * np.sin(phase(np.full(n(z), 2 * f))) + .5 * band(noise(n(z), r, 0, False), f, f * 2)) * np.hanning(n(z)) ** .5).astype(np.float32), -.35), 1.45 + i * .1 + r.uniform(0, .012), -21)
    put(x, hit(r, "wood", 420, .4, .8, 10, .4), 2.52, -10); put(x, hit(r, "wood", 560, .3, .8, 10, .4), 2.61, -14); put(x, far_people(r, d, "murmur", 24, 1500) * curve([(0, .3), (.1, 1), (2.6, .6), (d, 0)], d, "smooth")[:, None], 0, -17); return inside(x, HALL, .36)
@sound("ask_letter", "ui", loud=-27)
def ask_letter(r, k):
    """A letter is laid on stone. A thumb goes under the seal, the wax breaks, and the paper opens."""
    x = blank(1.9); put(x, paper(r, .07, [(0, 1), (.07, 0)], .85, 1300, 0), 0, -3); put(x, thump(r, 170, .06, .3, .002), 0, -8); put(x, hit(r, "stone", 480, .8, .8, 10, .3), 0, -14); put(x, paper(r, .20, [(0, .8), (.2, 0)], .5, 1500, -9, .6), .05, -13)
    for at, p, v in ((.70, 1050, 0), (.716, 1500, -6)): put(x, hit(r, "slate", p, .15, .35, 14, 1.1), at, v - 1)
    put(x, thump(r, 190, .05), .70, -11); put(x, paper(r, .5, [(0, .2), (.12, 1), (.24, .35), (.36, .8), (.5, 0)], .55, 1200, -6), .86, -5); return inside(x, CHAMBER, .32)

# ---------------------------------------------------------------- answers that close something

@sound("ans_storm", "ui", loud=-20)
def ans_storm(r, k):
    """A door is breached: wood and iron give way at one blow, and boots go in over the splinters."""
    x = blank(2.3); put(x, boom(r, 1.0, 68, 1.4, .7, .5, .8, 0, .5), 0, -3); put(x, hit(r, "wood", 150, .3, 2.4, 28, 1.3), 0, 3); put(x, hit(r, "iron", 260, .3, .5, 22, .8), .004, -4)
    for i in range(9): put(x, pan(hit(r, "wood", r.uniform(420, 1300), .2, .9, 12, 1.3).mean(1), r.uniform(-.7, .7)), .02 + r.exponential(.09), -1 - r.exponential(4))
    put(x, hit(r, "wood", 165, .6, 1.8, 20, .8), .30, -6); put(x, hit(r, "iron", 410, .4, .4, 14, .7), .33, -10)
    for i in range(13): at = .26 + i * .118 + r.normal(0, .016); put(x, pan(step(r, .8).mean(1), .75 * np.sin(i * 2.1)), at, -9 + r.uniform(-3, 1) - max(0, at - 1.1) * 9); put(x, pan(hit(r, "iron", r.uniform(700, 1500), .3, .12, 9, .4).mean(1), .75 * np.sin(i * 2.1)), at + .02, -20 + r.uniform(-3, 2) - max(0, at - 1.1) * 9)
    return inside(x, COURT, .26)
@sound("ans_bomb", "ui", loud=-16)
def ans_bomb(r, k):
    """A bomb from orbit. For half a second there is only something thin that falls. Then one blow, far away and terrible, and the rock comes down. The blow has a torn middle above its depth, so that small speakers play it too. Nobody cheers."""
    x = blank(5.2); f = curve([(0, 1500), (.46, 860)], .5, "exp"); w = shape(noise(.5, r, -1), lambda q, u: peak(q, np.interp(u, [0, .5], [1500, 860]), .05) + .10 * peak(q, 2400 - 1500 * u, .7), 1024); fall = norm(w) + .10 * pan(np.sin(phase(f * (1 + .012 * drift(.5, 30, r))))); put(x, fall * curve([(0, .25), (.03, .5), (.40, 1), (.46, 0), (.5, 0)], .5)[:, None], 0, -27)
    b = blank(4.6); put(b, boom(r, 4.4, 33, 2.2, 1, .12, 1, 0, 2.2), 0, 0); put(b, boom(r, 3.0, 58, 1.5, .7, .10, 1, 0, 1.3), .012, -2); put(b, low(boom(r, 3.0, 46, 1.2, .8, 0, 1, 0, 1.7), 500), .22, -5); t = time(3.8); growl = shape(noise(3.8, r, -3), lambda q, u: peak(q, 190 - 28 * u, .9)) * (curve([(0, 1), (.5, .8), (1.6, .35), (3.8, 0)], 3.8, "smooth") * (1 + .5 * drift(3.8, 9, r)))[:, None]; put(b, norm(growl), .02, -5); put(x, high(drive(low(norm(b), 1900, 1), 2.6), 38, 1), .5, -4)
    tear = shape(noise(2.6, r, -1), lambda q, u: peak(q, 330 + 620 * np.exp(-u / .16), .75), 1024) * (curve([(0, 0), (.006, 1), (.16, .55), (.7, .26), (2.6, 0)], 2.6) * np.clip(1 + .6 * drift(2.6, 14, r), .2, 2))[:, None]; put(x, drive(norm(tear), 2), .5, -3); put(x, hit(r, "stone", 150, .9, 2.5, 26, 1), .5, -4)
    rock = blank(3.6); put(rock, rubble(r, 3.0, 60, 380), 0, 0); put(rock, rubble(r, 3.2, 50, 850), .1, -7)
    for at, p, v in ((.0, 170, -3), (.33, 230, -4), (.61, 140, -2), (1.02, 210, -6), (1.5, 260, -10), (1.95, 180, -12)): put(rock, hit(r, "stone", p, .7, 3, 22, .7), at, v); put(rock, thump(r, p * .4, .2), at, v - 2)
    put(x, low(norm(rock), 2600, 1), 1.25, -3); return width(inside(x, dict(CAVE, t60=4.2), .3, 90), .7)
@sound("ans_rope", "ui", loud=-23)
def ans_rope(r, k):
    """An execution, and nothing of it is shown: a beam creaks, a rope takes up a weight, and then there is nothing."""
    x = blank(1.9); put(x, creak(r, .5, [(0, 12), (.2, 30), (.5, 9)], "wood", 210, 1.2, loud=[(0, .6), (.2, 1), (.5, .2)]), 0, -5); put(x, hit(r, "wood", 230, .8, .8, 12, .4), 0, -11); t = [(0, 28), (.18, 75), (.36, 150), (.42, 170)]; put(x, creak(r, .42, t, "bone", 620, 1.2, loud=[(0, .25), (.3, 1), (.42, .8)]), .46, -5); put(x, creak(r, .42, t, "wood", 330, .6, loud=[(0, .25), (.3, 1), (.42, .8)]), .46, -4)
    put(x, hit(r, "wood", 128, 1.1, 1.3, 14, .5), .88, 0); put(x, thump(r, 70, .22), .88, -2); put(x, creak(r, .40, [(0, 17), (.4, 6)], "wood", 280, 1, loud=[(0, 1), (.4, 0)]), 1.06, -17); a = shape(noise(1.85, r, -4), lambda f, u: peak(f, 230, .8)) * curve([(0, 1), (.9, 1), (1.85, 0)], 1.85, "smooth")[:, None]; put(x, norm(a), 0, -24); return inside(low(x, 5200, 1), CELL, .22)
@sound("ans_sealed", "ui", loud=-21)
def ans_sealed(r, k):
    """The tunnel is sealed. Somebody still knocks behind the rock; a slab slides, falls, and the knocking stops."""
    x = blank(2.8)
    for at, v in ((0, 0), (.27, -1), (.54, 0)): put(x, low(hit(r, "iron", 292, .5, .7, 18, .8), 1500, 1), at, v - 7); put(x, thump(r, 95, .1), at, v - 12)
    put(x, scrape(r, .46, [(0, .1), (.2, .7), (.46, 1)], "stone", 260, 900, 1.4, .4), .36, -9); put(x, hit(r, "stone", 130, .6, 3.4, 30, 1.1), .82, 0); put(x, thump(r, 50, .5, 1.2, .002), .82, 0); put(x, thump(r, 112, .22, .6), .82, -3); put(x, hit(r, "stone", 165, .6, 2.4, 24, .8), .955, -8); put(x, rubble(r, 1.0, 60, 1300), .85, -13); put(x, norm(shape(noise(1.6, r, -1.5), lambda f, t: peak(f, 1700 - 600 * t, .9)) * curve([(0, 0), (.12, 1), (.5, .4), (1.6, 0)], 1.6, "smooth")[:, None]), .82, -20); return inside(x, TUNNEL, .3)
@sound("ans_grim", "ui", loud=-23)
def ans_grim(r, k):
    """Any other hard answer: something heavy is closed, once, and a low note stays."""
    x = blank(1.8); put(x, hit(r, "wood", 112, .9, 2, 18, .7), 0, 0); put(x, hit(r, "stone", 190, .7, 2, 20, .9), .002, 1); put(x, thump(r, 60, .35, .7), 0, -1); put(x, hit(r, "iron", 330, .6, .2, 12, .5), .062, -13); d = 1.6; g = blank(d); put(g, bow(r, d, [(0, 38, d)], 1.5, .35, .002)); put(g, bow(r, d, [(0, 45, d)], 1.3, .25, .002), 0, -7); put(x, g * curve([(0, 1), (.5, .8), (d, 0)], d, "smooth")[:, None], .05, -12); return inside(x, COURT, .24)
@sound("ans_duel", "ui", loud=-21)
def ans_duel(r, k):
    """The challenge is accepted: a razor leaves its sheath as a whip, snaps into a blade, and the crowd behind the doors roars."""
    x = blank(2.4); put(x, scrape(r, .22, [(0, .5), (.12, 1), (.22, .3)], "iron", 1500, 800, .25, .15), 0, -7); put(x, hit(r, "iron", 820, .25, .2, 12, .8), 0, -8); put(x, razor(r, .26, 1.6), .16, 0); put(x, thump(r, 105, .14), .42, -5); c = far_people(r, 1.9, "cheer", 60, 1500) * curve([(0, 0), (.35, .8), (.7, 1), (1.9, 0)], 1.9, "smooth")[:, None]; put(x, inside(c, COURT, .6)[:n(1.9)], .44, -12); put(x, thump(r, 58, .5, .3, .01), .44, -12); return inside(x, COURT, .2)
@sound("ans_scorn", "ui", loud=-25)
def ans_scorn(r, k):
    """The challenge is refused: the glove is pushed aside over the marble. One hears two or three of the nearest breathe out through the nose, and then the murmur of the hall, that falls."""
    x = blank(2.0); put(x, scrape(r, .3, [(0, .4), (.1, 1), (.3, 0)], "stone", 1500, 500, .3, .5), 0, -10); put(x, cloth(r, .34, [(0, .5), (.1, 1), (.34, 0)], 620, .1), 0, -1); put(x, thump(r, 150, .06), 0, -8); put(x, norm(band(noise(.05, r, -1), 400, 2200, 1) * decay(.05, .035, .001)[:, None]), .33, -9)
    for at, z, w, v in ((.40, .20, -.45, -8), (.52, .26, .5, -10), (.80, .18, .15, -13)): put(x, pan(shape(noise(z, r, -1), lambda f, t: peak(f, 1150 - 1500 * t, .35) + .4 * peak(f, 2600, .3), 1024).mean(1) * curve([(0, 0), (.02, 1), (z * .4, .6), (z, 0)], z, "smooth"), w), at, v - 4)
    m = put(far_people(r, 1.5, "murmur", 26, 1500), far_people(r, 1.5, "murmur", 7, 2400), 0, -4); m = speed(m, curve([(0, 1.12), (1.3, .84)], 1.35)); put(x, m * curve([(0, 0), (.22, 1), (.6, .8), (len(m) / SR, 0)], np.arange(len(m)) / SR, "smooth")[:, None], .28, -4)
    for i in range(7): z = r.uniform(.4, .65); v = voice(r, r.uniform(95, 150) * curve([(0, 1.1), (.08, 1.16), (z, .72)], z, "smooth") * (1 + .012 * drift(z, 40, r)), [(0, "o"), (z * .4, "@"), (z, "u")], z, False, .25, .35) * curve([(0, 0), (.07, 1), (z * .5, .7), (z, 0)], z, "smooth"); put(x, pan(low(v, 800), r.uniform(-.85, .85)), .36 + r.uniform(0, .35), -10 - r.uniform(0, 5))
    return inside(x, COURT, .42)

# ---------------------------------------------------------------- answers that warm, cost, or are simply given

@sound("ans_warm", "ui", loud=-25)
def ans_warm(r, k):
    """A kind answer: a chord that leans, and comes to rest in D major. Strings, and a few soft voices."""
    d = 2.1; g = blank(d)
    for p, v in ((38, -4), (45, -5), (50, -2), (57, -3), (62, -3)): put(g, strings(r, hz(p), d, 9, .06, 1.2, .3, .005), 0, v)
    put(g, strings(r, hz(67), .62, 9, .07, .16, .35, .005), 0, -3); put(g, strings(r, hz(66), d - .48, 9, .12, 1.2, .35, .005), .48, -2); put(g, strings(r, hz(69), d - .55, 9, .3, 1.2, .35, .005), .55, -7)
    put(g, choir(r, hz(62), d, 6, "o", .25, 1.2, False, .2), 0, -9); put(g, choir(r, hz(67), .62, 5, "o", .2, .16, True, .2), 0, -11); put(g, choir(r, hz(66), d - .48, 5, "a", .15, 1.2, True, .2), .48, -10); put(g, pizz_(r, hz(50)), 0, -8); return inside(g, COURT, .34)
@sound("ans_song", "ui", loud=-24)
def ans_song(r, k):
    """The song may go on: one voice begins, others know it, men below and women above, and the last note opens to D major."""
    d = 3.3; x = blank(d)
    for i in range(9):
        lady = i % 2 == 0; late = 0 if i == 0 else r.uniform(.02, .11); s = 0 if lady else -12; end = (57, 50, 66, 54, 62, 57, 69, 62, 66)[i]; end += -12 if not lady and end > 60 else 0; q = [(0, 62 + s, .46), (.46, 65 + s, .46), (.92, 64 + s, .48), (1.40, 57 + s if s == 0 else 57, .46), (1.86, end, 1.05)]; q = q if i == 0 or i % 3 else q[1:]
        v = tune(r, d, [(a + late, m, b) for a, m, b in q], lady, .3 + .1 * (i % 5), .25, .008, .08); put(x, pan(v, (0, -.5, .5, .3, -.75, .75, -.3, .6, -.6)[i]), 0, 0 if i == 0 else -5)
    g = blank(1.5); [put(g, strings(r, hz(p), 1.45, 6, .5, .8, .2, .004), 0, v) for p, v in ((38, 0), (50, -3), (57, -4))]; put(x, g, 1.75, -14); return inside(x, TUNNEL, .5)
@sound("ans_coins", "ui", loud=-28)
def ans_coins(r, k):
    """The answer has its price: a purse is set down, and what is in it settles."""
    x = blank(1.1); put(x, thump(r, 124, .1, .4, .003), 0, -4); put(x, cloth(r, .22, [(0, 1), (.08, .5), (.22, 0)], 520, .2), 0, -7); put(x, low(purse(r, .30, 34), 6500), .003, -1); put(x, low(purse(r, .16, 9), 7000), .27, -9); put(x, hit(r, "wood", 260, .8, .7, 12, .4), 0, -5); return inside(x, CHAMBER, .22)
@sound("ans_sign", "ui", loud=-27)
def ans_sign(r, k):
    """The ordinary answer: a signature in five strokes with a line below it, and a stamp at .68."""
    x = blank(1.3)
    for at, d, v in ((0, .07, .9), (.075, .05, 1.2), (.13, .08, 1.0), (.215, .05, 1.3), (.27, .09, .85), (.42, .16, 1.15)): put(x, scrape(r, d, [(0, .3), (d * .4, 1), (d, .15)], "bone", 1500 * v, 1500, .25, .15), at, -7 + r.uniform(-2, 1)); put(x, paper(r, d, [(0, .4), (d * .5, 1), (d, 0)], .3, 900, -20, .5), at, -13)
    put(x, hit(r, "bone", 800, .3, .8, 9, .6), 0, -12); put(x, hit(r, "wood", 205, .7, 1, 14, .6), .68, 0); put(x, thump(r, 106, .12), .68, -2); put(x, paper(r, .05, [(0, 1), (.05, 0)], .8, 900), .68, -9); put(x, hit(r, "iron", 1250, .3, .1, 8, .4), .725, -17); return inside(x, CHAMBER, .28)
@sound("ans_door", "ui", loud=-26)
def ans_door(r, k):
    """A refusal: a heavy door shuts, and its bolt falls in."""
    x = blank(1.2); put(x, hit(r, "wood", 126, .7, 1.9, 20, .8), 0, 0); put(x, thump(r, 74, .24, .6), 0, -2); put(x, hit(r, "wood", 330, .4, .9, 14, .8), .001, -4); put(x, hit(r, "iron", 460, .35, .22, 14, .8), .052, -7); put(x, hit(r, "iron", 620, .3, .22, 14, .8), .135, -9); put(x, norm(shape(noise(.22, r, -3), lambda f, t: peak(f, 380 - 700 * t, .8)) * decay(.22, .2, .004)[:, None]), 0, -11); return inside(x, COURT, .26)
