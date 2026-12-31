"""The films of duels, the Triumph, the rite before the Rain, and the launch tubes.

The razor has one voice in all of them: RAZOR, a set of tones in D minor. A stiff blade sings with it, the links of the whip click with its upper half, and the air draws it out of the metal when it swings.
Crowds are sown out of short pieces of many single voices, so densely that nobody can be found in them. Each place has its own echo: the hall of marble, the avenue, the hangar of steel, the tube.
"""
import functools
from scipy import fft
from book import sound
from tones import *

# ---------------------------------------------------------------- places

def space(x, ir, wet, cut):
    """A sound in its room. The room answers less to what is below cut, else a deep blow turns to mud in it."""
    x = stereo(x); y = echo(high(x, cut, 2), ir, wet, 0); y[:len(x)] += x; return y
def hall(x, wet=.3): return space(x, room(2.7, .30, .8, .02, "duel hall"), wet, 300)          # marble, high, and three hundred people who swallow the top
def avenue(x, wet=.3): return space(x, room(1.5, .62, 1.0, .05, "avenue", .9), wet, 170)      # open air between two rows of houses
def hangar(x, wet=.4): return space(x, room(4.6, .5, 1.0, .03, "hangar", 1.3), wet, 110)       # a hall of steel as long as a street
def shaft(x, wet=.35): return space(x, room(1.4, .42, .35, .006, "tube", 1.35), wet, 90)      # a tube of steel
def helmet(x): return low(bell(bell(x, 420, 5, 1.2), 1500, 3, 1.5), 3600, 2)                  # what one hears of oneself behind glass
def close_(x, seconds, part=.5):
    """The last part sinks away, so that the echo of a great room does not hang over the next picture."""
    x = x[:n(seconds)]; return fade(x, .0012, len(x) / SR * part)
def on(a, b, level=0.0, at=0.0): """Lays b over a, whichever is longer."""; return put(put(blank(max(len(a) / SR, at + len(b) / SR)), a), b, at, level)
def held(x, points): return x * curve(points, len(x) / SR, "smooth")[:len(x), None].astype(np.float32)

def tint(x, points, most=18):
    """Gives a sound the balance of low and high that the real thing has: points are (Hz, dB) for bands of a third of an octave."""
    size = fft.next_fast_len(len(x), True); X = np.fft.rfft(x, size, axis=0); f = np.fft.rfftfreq(size, 1 / SR); p = np.abs(X) ** 2; p = p.sum(1) if p.ndim == 2 else p; mid = 40 * 2 ** (np.arange(28) / 3); c = np.concatenate([[0], np.cumsum(p)]); i = lambda q: np.clip(np.searchsorted(f, q), 0, len(f)); have = 10 * np.log10(np.maximum(c[i(mid * 1.122)] - c[i(mid / 1.122)], 1e-12)); a, b = np.array(points, float).T
    g = np.interp(np.log(mid), np.log(a), b) - have; ok = (mid >= a[0]) & (mid <= a[-1]); g = np.clip(g - np.median(g[ok]), -most, most); g[mid < a[0]] = min(0, g[ok][0]); g[mid > a[-1]] = min(0, g[ok][-1]); g = np.convolve(np.pad(g, 1, "edge"), (.25, .5, .25), "valid"); k = db(np.interp(np.log(np.maximum(f, 1)), np.log(mid), g)); return np.fft.irfft(X * (k[:, None] if x.ndim == 2 else k), size, axis=0)[:len(x)].astype(np.float32)
FAR_TALK = ((80, -26), (160, -11), (250, -4), (500, 0), (1000, -3), (2000, -8), (4000, -15), (8000, -26), (12000, -40)); SPEECH = ((80, -20), (125, -6), (200, -2), (500, 0), (800, -5), (1250, -8), (2000, -12), (4000, -15), (8000, -18), (12000, -24)); SHOUT = ((100, -30), (160, -20), (250, -11), (400, -4), (630, -1), (1000, 0), (1600, -1), (2500, -5), (4000, -12), (6300, -20), (10000, -30))

# ---------------------------------------------------------------- small things, thrown into time

def sow(r, seconds, at, grains, loud=(-12, 0), wide=.8):
    """Throws copies of a few small sounds into time, each with a level and a side of its own. What rings on after the end is kept, for wrap()."""
    at = np.asarray(at, float); pick = r.integers(len(grains), size=len(at)); side = r.uniform(-wide, wide, len(at)); g = np.asarray(db(r.uniform(*loud, len(at)) if isinstance(loud, tuple) else loud)); m = n(seconds); out = blank(seconds + max(len(k) for k in grains) / SR)
    for i, k in enumerate(grains):
        on = pick == i; j = np.clip((at[on] * SR).astype(int), 0, m - 1); train = np.zeros((m, 2))
        for c, s in ((0, -1), (1, 1)): np.add.at(train[:, c], j, (g * np.sqrt((1 + s * side) / 2) * 1.4)[on])
        y = signal.oaconvolve(train, stereo(k), axes=0); out[:len(y)] += y.astype(np.float32)
    return out
def rub(seconds, r, tilt=0): """The noise of one thing in one place, hardly wider than a point."""; return width(noise(seconds, r, tilt), .35)
def beats(r, rate, loose=.35):
    """The moments of something that rattles: rate is a curve of knocks a second, loose says how uneven they come."""
    p = np.cumsum(rate) / SR; i = np.arange(int(p[-1])) + .5 + r.uniform(-loose, loose, int(p[-1])); return np.interp(i, p, np.arange(len(p)) / SR)
def burst(r, seconds=.004, tilt=0): return noise(seconds * 4, r, tilt, False) * decay(seconds * 4, seconds * 3, .00025)
def knock(r, body, taps=4, gap=.004, fall=.55):
    """Two hard things that meet do not touch once, but chatter for some milliseconds. body is the ring of the thing for one single touch."""
    hits = np.zeros(n(gap * taps * 1.8) + n(.01), np.float32); at = 0.0
    for i in range(taps): b = burst(r, .0006 + .0004 * i) * fall ** i; j = n(at); hits[j:j + len(b)] += b[:len(hits) - j]; at += gap * r.uniform(.5, 1.4) * (.85 ** i)
    return norm(signal.oaconvolve(stereo(hits), stereo(body), axes=0).astype(np.float32), -1)
def stone(r, k=1.0, long=1.0):
    """Marble that is touched: a click of many tones so short that none of them can be named."""
    f = 360 * k * 1.27 ** np.arange(13) * r.uniform(.92, 1.08, 13); return struck([(q, .034 * long * (q / 1000) ** -.45, r.uniform(.5, 1) * min(1, (q / 700)) * (max(q, 1800) / 1800) ** -.8) for q in f], .11 * long, r, .0002, .2) + stereo(1.6 * low(noise(.11 * long, r, -1, False), 6500, 1) * decay(.11 * long, .022 * long, .0003))[:n(.11 * long)]
def thud(r, pitch=90, long=.16, soft=.5): t = time(long * 2); return norm(np.sin(phase(pitch * (1 + .7 * np.exp(-t / .014)))) * decay(long * 2, long, .0015) + 2.2 * (1 - soft) * low(noise(len(t), r, -3, False), pitch * 7) * decay(long * 2, long * .5, .0008), -1)

# ---------------------------------------------------------------- the razor

RAZOR = ((293.7, .45, .08), (587.3, .8, .28), (1174.7, 1.0, 1.0), (1768, .8, .6), (2803, .62, .55), (3716, .5, .45), (4790, .4, .38), (6220, .3, .3), (7930, .22, .2), (9900, .15, .13))
FOE = .749   # the other razor in a fight is a fourth lower
def edge(r, seconds=1.4, k=1.0, soft=.3, long=1.0):
    """The ring of a stiff blade. soft: 0 steel on steel, 1 a finger that brushes it. Each tone is there twice, a hair apart, and beats against itself."""
    return norm(struck([(f * k * b * r.uniform(.9985, 1.0015), d * long, a * (f / 1174) ** (-1.3 * soft) * r.uniform(.7, 1.2)) for f, d, a in RAZOR for b in (1, r.uniform(1.0015, 1.005))], seconds, r, .0002 + .002 * soft, .35), -1)
def link(r, k=1.0): return on(struck([(f * k * 1.5 * r.uniform(.96, 1.04), d * r.uniform(.025, .06), a * (f / 2000) ** -.5) for f, d, a in RAZOR[2:]], .05, r, .0002), burst(r, .0012), -6)
def links(r, rate, k=1.0, loose=.4, loud=(-14, 0), wide=.5):
    """The razor as a whip: its links knock against each other, as often as the curve rate says."""
    return norm(sow(r, len(rate) / SR, beats(r, rate, loose), [link(r, k * q) for q in np.geomspace(.78, 1.45, 11)], loud, wide), -3)
def lock(r, k=1.0): return norm(knock(r, norm(on(struck([(f * k, d * .07, a) for f, d, a in RAZOR], .12, r, .0002), stone(r, .7), -6), -1), 3, .003, .6), -1)
def stiffen(r, k=1.0, slide=.14, ring_=1.4, soft=.25):
    """From whip to blade: the links slide into each other, faster and higher, lock with one hard click at slide, and the blade sings."""
    x = blank(slide + ring_); up = curve([(0, .3), (slide * .85, 1), (slide, .7)], slide)[:, None]; put(x, links(r, curve([(0, 90), (slide, 620)], slide, "exp"), k)[:n(slide)] * up, 0, -7)
    put(x, norm(shape(rub(slide, r, 0), lambda f, t: peak(f, 1500 * k * (1 + 2.6 * (t / slide) ** 2), .45), 512) * up ** 1.5), 0, -11); put(x, lock(r, k), slide, -1); put(x, edge(r, ring_, k, soft), slide, -7); return x
def limp(r, k=1.0, seconds=.6):
    """From blade to whip: a small release, and the links fall one after another on the stone."""
    x = blank(seconds + .1); put(x, lock(r, k * .8), 0, -8); a = curve([(0, 260), (seconds * .5, 90), (seconds, 14)], seconds, "exp"); put(x, links(r, a, k * .8) , .01, -5)
    at = beats(r, a * .4, .45); put(x, sow(r, seconds, at, [stone(r, q) for q in (1.1, 1.4, 1.8)], (-14, -2), .4), .012, -12); return x
def swish(r, seconds, at, slow=260, fast=1500, last=None, sweep=(-.4, .4), k=1.0, rough=.35, song=-13, wide=.26):
    """A blade through the air. Its tone follows the speed of the tip, its loudness more than the square of it, and the stream draws a thin song out of the metal."""
    t = time(seconds); v = curve([(0, .2), (at, 1), (seconds, 0)], seconds, "smooth"); c = slow * (fast / slow) ** v; c = c if last is None else np.where(t > at, last * (fast / last) ** v, c); g = np.linspace(0, seconds, len(t)); center = lambda u: np.interp(u, g, c)
    x = shape(rub(len(t), r, -2), lambda f, u: peak(f, center(u), wide) + .55 * peak(f, center(u) * .4, .7) + .14 * peak(f, center(u) * 2.7, .5), 512) * (v ** 2.2 * (1 + rough * drift(seconds, 70, r)))[:, None]; x = norm(x, -2)
    s = norm(signal.oaconvolve(x, edge(r, .3, k, .5, .3), axes=0)[:len(x)], -2) * (v ** 1.5)[:, None]; x = x + s * float(db(song)); p = curve([(0, sweep[0]), (1, sweep[1])], t / seconds, "smooth"); return norm(x * np.stack([np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4)], 1) * 1.3, -1)
def crack(r, k=1.0):
    """The tip of a whip is faster than sound: one hard step of pressure, up and down, with an edge of metal."""
    t = time(.09); w = np.where(t < .0011, 1 - 2 * t / .0011, 0) * np.minimum(1, t / .00012); x = stereo((w + 1.6 * noise(len(t), r, -.5, False) * decay(.09, .022, .0003)).astype(np.float32)); put(x, edge(r, .09, k * 1.5, 0, .12), .0004, -9); return norm(x, -1)

# ---------------------------------------------------------------- bodies, boots and cloth

def boot(r, heavy=.5, floor=1.0, iron=.2):
    """One step of a hard boot on marble: the heel, and 60 to 90 ms later the sole."""
    x = blank(.34); d = r.uniform(.055, .085)
    put(x, thud(r, r.uniform(98, 124) * (1.15 - .3 * heavy), .085, .35), 0, -11 + 5 * heavy); put(x, knock(r, stone(r, r.uniform(.9, 1.1) * floor), 3, .003, .5), 0, -1); put(x, struck([(2350 * r.uniform(.95, 1.05), .05, 1), (3900, .035, .6), (5650, .02, .3)], .1, r, .0003), .001, todb(iron) - 3)
    put(x, thud(r, r.uniform(125, 160), .06, .2), d, -11); put(x, knock(r, stone(r, 1.25 * floor, .7), 3, .006, .7), d, -13); s = band(noise(.09, r, -1.5), 700, 5200) * np.hanning(n(.09))[:, None] ** 2; put(x, norm(s), d - .02, -22); return norm(x, -1)
def cloth(r, seconds, points, tone=1700, thick=260):
    """A heavy cloak that moves: hundreds of tiny folds that rub, under a breath of air."""
    e = curve(points, seconds, "smooth"); g = [band(noise(d, r, -1, False), tone * q * .5, tone * q * 2.2, 1) * np.hanning(n(d)) for d, q in ((.006, 1.7), (.011, 1.2), (.018, 1), (.03, .7), (.045, .5))]; at = beats(r, thick * (.1 + e), .5); x = sow(r, seconds, at, g, (-20, 0), .4)[:n(seconds)]
    return norm(x * e[:, None] + 1.2 * norm(band(noise(seconds, r, -3), 250, 2600, 1)) * (e ** 1.5 * (.7 + .3 * drift(seconds, 25, r)))[:, None] * float(np.abs(x).max()) * .3, -2)
def armor(r, seconds, at, loud=(-14, 0), k=1.0, wide=.6):
    """Plates of armor that shift against each other: short, dull metal, no bells."""
    g = [knock(r, norm(on(metal(r, q * k * r.uniform(.9, 1.1), .16, 14, .45, .55, .1), stone(r, .6), -10)), 3, .005, .6) for q in np.geomspace(330, 1200, 9)]; return sow(r, seconds, at, g, loud, wide)

# ---------------------------------------------------------------- people

def breath(r, seconds, into=True, size=1.0):
    """One person breathes with an open mouth. In: brighter, faster, and it stops short. Out: dark, and it runs out."""
    u = time(seconds) / seconds; e = np.where(u < .72, (u / .72) ** .8, np.maximum(0, 1 - (u - .72) / .28) ** 1.5) if into else np.minimum(1, u / .12) * (1 - u) ** 1.6; f0, f1 = np.array(((820, 1900, 3600), (1150, 2500, 4300)) if into else ((680, 1500, 2700), (480, 1250, 2500))) * size
    return norm(shape(noise(seconds, r, -1, False), lambda f, t: sum(g * peak(f, p + (q - p) * t / seconds, w) for p, q, g, w in zip(f0, f1, (1, .5, .22), (.32, .24, .3))), 1024) * e * (1 + .2 * drift(seconds, 22, r)), -2)
def cry(r, d, pitch, says, lady=False, rough=.5, bend=((0, .82), (.22, 1.1), (.7, 1.0), (1, .74)), air=.25):
    """Somebody shouts a vowel. A voice at full force is never clean: it trembles and rasps."""
    f = pitch * curve([(a * d, b) for a, b in bend], d, "smooth") * (1 + .022 * drift(d, 13, r) + .014 * rough * drift(d, 48, r)); v = voice(r, f, [(a * d, s) for a, s in says], d, lady, .95, air); v = norm(high(tint(v, SHOUT, 14), pitch * .6, 2)); v = v * (1 + rough * drift(d, 85, r)); return norm(np.tanh(v * 2.6) * curve([(0, 0), (.05, 1), (d * .7, .85), (d, 0)], d, "smooth"), -2)
def laugh(r, lady=False):
    c = int(r.integers(3, 7)); step = r.uniform(.15, .2); p = r.uniform(270, 390) if lady else r.uniform(140, 210); v = r.choice(["a", "@", "e"]); x = np.zeros(n(step * c + .1), np.float32)
    for i in range(c): d = step * r.uniform(.7, .9); s = voice(r, p * (1.12 - .06 * i) * curve([(0, 1.1), (d, .88)], d), [(0, v), (d, "@")], d, lady, .5, .35) * curve([(0, 0), (.03, .35), (.06, 1), (d * .6, .7), (d, 0)], d, "smooth"); j = n(i * step); x[j:j + len(s)] += s * (1 - .1 * i)
    return norm(x, -2)
@functools.lru_cache(16)
def people(kind, count=22, seed=0):
    """Single voices to make a crowd of."""
    r = rng("people", kind, seed); out = []
    for i in range(count):
        lady = bool(i % 2); p = r.uniform(320, 500) if lady else r.uniform(185, 330)
        if kind == "roar" and i % 4 == 3: v = cry(r, r.uniform(.6, 1.3), p * r.uniform(1.1, 1.5), [(0, "u"), (.4, "O"), (1, "u")], lady, .15, ((0, .55), (.35, 1.2), (.7, 1.1), (1, .8)), .2)
        elif kind == "roar": v = cry(r, r.uniform(.7, 1.7), p, [(0, r.choice(["O", "A", "@"])), (.3, r.choice(["A", "a"])), (1, r.choice(["a", "e", "O"]))], lady, r.uniform(.3, .9))
        elif kind == "jeer": d = r.uniform(.3, 1.0); v = cry(r, d, p * .85, [(0, r.choice(["u", "O", "e"])), (1, r.choice(["u", "@", "a"]))], lady, .8, ((0, 1.05), (.3, 1.1), (1, .6)))
        elif kind == "scream": v = cry(r, r.uniform(.45, 1.3), p * r.uniform(1.7, 2.4), [(0, r.choice(["a", "e", "i"])), (1, r.choice(["a", "A", "e"]))], lady, r.uniform(.5, 1.1), ((0, .7), (.15, 1.08), (.6, 1), (1, .7)), .4)
        elif kind == "talk": v = tint(talk(r, 5.0, lady, .3, r.uniform(3.8, 5.2)), SPEECH)
        elif kind == "low": v = tint(talk(r, 5.0, lady, .08, r.uniform(3.4, 4.4)), SPEECH)
        elif kind == "laugh": v = laugh(r, lady)
        elif kind == "child": v = speed(laugh(r, True) if i % 3 else cry(r, r.uniform(.3, .8), 430, [(0, "e"), (1, "i")], True, .2), r.uniform(1.18, 1.4))
        elif kind == "in": v = breath(r, r.uniform(.3, .55), True, 1.12 if lady else .95)
        elif kind == "out": v = breath(r, r.uniform(.6, 1.3), False, 1.12 if lady else .95)
        out.append(high(np.asarray(v, np.float32), 75))
    return out
def mass(r, seconds, pool, thick, env=None, piece=(.14, .5), wide=.95, dark=1800, near=.35):
    """A crowd of hundreds or thousands: short pieces of single voices, thick of them a second, each at its own pitch, side and distance. env is a curve over time that says how many there are."""
    pool = [speed(v, k) for v in pool for k in (r.uniform(.88, .97), r.uniform(1.0, 1.12))]; dull = [low(v, dark, 1) for v in pool]; out = blank(seconds + .6); count = int(thick * seconds)
    e = np.ones(256) if env is None else np.interp(np.linspace(0, 1, 256), np.linspace(0, 1, len(env)), env); c = np.concatenate([[0], np.cumsum(e)]); at = np.interp(r.random(count) * c[-1], c, np.linspace(0, seconds, 257)); lift = np.interp(at / seconds, np.linspace(0, 1, 256), e) ** .5
    for a, g in zip(at, lift):
        i = r.integers(len(pool)); d = r.random() ** (1 / max(near, .01)); v = (pool if d > .5 else dull)[i]; m = min(len(v), n(r.uniform(*piece))); s = int(r.integers(0, len(v) - m + 1)); w = np.hanning(m) ** .7 * g * (.25 + .75 * d); p = (r.uniform(-wide, wide) + 1) * np.pi / 4; j = n(a); q = (v[s:s + m] * w).astype(np.float32); out[j:j + m, 0] += q[:len(out) - j] * np.cos(p); out[j:j + m, 1] += q[:len(out) - j] * np.sin(p)
    return norm(out, -2)
def single(r, seconds, pool, count, loud=(-14, 0), wide=.9, span=None, dark=4200):
    """Whole voices out of the crowd, a few of them, still some way off."""
    out = blank(seconds + 6)
    for _ in range(count): put(out, pan(low(speed(pool[r.integers(len(pool))], r.uniform(.92, 1.08)), dark * r.uniform(.6, 1.2), 1), r.uniform(-wide, wide)), r.uniform(*(span or (0, seconds))), r.uniform(*loud))
    return out

# ---------------------------------------------------------------- the duel

@sound("duel_step", "film", loud=-24, takes=5)
def step(r, k): return close_(hall(pan(boot(r, .55 + .08 * (k % 3), 1 + .03 * (k - 2)), r.uniform(-.1, .1)), .34), .95, .8)
@sound("duel_salute", "film", loud=-21)
def salute(r, k):
    """Two razors snap from whip to blade, 40 ms apart: a slither, a hard click at .14 and at .18, and two rings a fourth apart."""
    x = blank(1.7); put(x, pan(stiffen(r, 1, .14, 1.5, .35), -.35), 0); put(x, pan(stiffen(r, FOE, .14, 1.5, .4), .4), .04, -1.5); return close_(hall(x, .34), 1.9, .5)
@sound("duel_high", "film", loud=-27)
def high_(r, k):
    """The blade is lifted: it sings a little while it cuts thin air, and comes to a stop over the head."""
    x = blank(.8); put(x, swish(r, .46, .2, 420, 1250, 620, (-.3, .1), 1, .3, -7, .3), 0); put(x, cloth(r, .4, [(0, .3), (.15, 1), (.4, 0)]), 0, -15); put(x, armor(r, .1, [.02, .33], (-6, 0), 1.2), 0, -20); put(x, edge(r, .45, 1, .8, .5), .30, -21); return close_(hall(x, .3), .95, .5)
@sound("duel_low", "film", loud=-27)
def low_(r, k):
    """The stance goes down: the sole of a boot grinds over marble, and the cloak follows."""
    s = shape(rub(.36, r, -2), lambda f, t: peak(f, 1500 - 1500 * t, .6) + .8 * peak(f, 420, .5), 1024) * (curve([(0, .25), (.05, 1), (.22, .7), (.36, 0)], .36, "smooth") * (1 + .8 * drift(.36, 90, r)))[:, None]; x = blank(.8); put(x, norm(s, -3), 0); put(x, boot(r, .8), .27, -5); put(x, cloth(r, .55, [(0, .1), (.2, 1), (.55, 0)], 1100), .03, -9); put(x, armor(r, .3, [.05, .16, .28], (-8, 0), .9), 0, -15); return close_(hall(x, .3), .95, .5)
@sound("duel_bind", "film", loud=-26)
def bind_(r, k): x = blank(1.0); put(x, limp(r, 1, .62), 0); put(x, edge(r, .2, 1, .4, .16), 0, -13); return close_(hall(x, .3), 1.05, .5)
@sound("duel_plate", "film", loud=-31)
def plate(r, k):
    """Two plates of slate slide out and stop, the second a moment after the first."""
    x = blank(.55)
    for at, w, q in ((0, -.4, 1), (.035, .4, .93)): s = shape(rub(.2, r, -2), lambda f, t: peak(f, (700 + 2600 * t) * q, .7), 512) * (np.hanning(n(.2)) ** .6 * (1 + .6 * drift(.2, 120, r)))[:, None]; put(x, pan(norm(s), w), at, -8); put(x, pan(knock(r, stone(r, .8 * q, 1.3), 3, .005), w), at + .17, -3); put(x, thud(r, 150 * q, .06), at + .17, -9)
    return close_(hall(low(x, 6500), .16), .6, .5)
@sound("duel_swing_high", "film", loud=-22, takes=4)
def swing_high(r, k): x = blank(.8); put(x, swish(r, .30, .215, 300, 1750 * (.9 + .07 * k), 700, (-.15, .15), 1, .35, -15), 0); put(x, swish(r, .30, .19, 110, 420, 160, (0, 0), 1, .5, -60, .5), 0, -5); put(x, cloth(r, .3, [(0, .4), (.12, 1), (.3, 0)], 1300), 0, -17); return close_(hall(x, .22), .72, .55)
@sound("duel_swing_low", "film", loud=-22, takes=4)
def swing_low(r, k): x = blank(.8); put(x, swish(r, .30, .235, 170, 980 * (.9 + .07 * k), 760, (.1, -.1), FOE, .45, -17, .34), 0); put(x, swish(r, .30, .16, 90, 330, 200, (0, 0), 1, .5, -60, .5), 0, -4); put(x, cloth(r, .3, [(0, 1), (.1, .8), (.3, 0)], 900), 0, -12); put(x, boot(r, .4, 1, .05), 0, -17); return close_(hall(x, .22), .72, .55)
@sound("duel_whip", "film", loud=-21, takes=4)
def whip(r, k):
    """The whip flies out: links that run after each other, a whistle that climbs, the crack at .24, and the links that drop."""
    x = blank(1.1); q = 1 + .05 * (k - 1.5); put(x, swish(r, .25, .235, 330, 3300 * q, None, (-.25, .25), q, .7, -9, .2), 0, -6); put(x, held(links(r, curve([(0, 40), (.24, 330)], .24, "exp"), q)[:n(.24)], [(0, .2), (.24, 1)]), 0, -14); put(x, crack(r, q), .24, 0); put(x, thud(r, 230, .05, .1), .24, -8); put(x, limp(r, q, .4), .27, -17); return close_(hall(x, .30), 1.0, .6)
@sound("duel_clash_high", "film", loud=-17, takes=5)
def clash_high(r, k):
    """Blade on blade: a bite of many touches, both blades ring, and between them the short dense tones of a blow. They part with a scrape."""
    x = blank(1.8); q = 2 ** ((k - 2) * .8 / 12); put(x, pan(knock(r, edge(r, 1.5, q, -.45, .8), 5, .0035, .6), -.3), 0, -3); put(x, pan(knock(r, edge(r, 1.5, q * FOE * 1.06, -.5, .65), 4, .0045, .6), .3), .001, -4); put(x, metal(r, 1130 * q, .5, 40, .9, .35, .6, .0002), 0, -2); put(x, metal(r, 330 * q, .3, 14, .35, .4, .2), 0, -8); put(x, crack(r, q), 0, -5); put(x, thud(r, 165, .07, .1), 0, -7)
    d = .10 + .05 * r.random(); s = shape(rub(d, r, 0), lambda f, t: peak(f, 2600 * q * (1 + 6 * t), .5), 512) * (np.hanning(n(d)) * (1 + .8 * drift(d, 160, r)))[:, None]; put(x, norm(signal.oaconvolve(s, edge(r, .4, q, .1, .3), axes=0).astype(np.float32)), .02 + .03 * r.random(), -12); put(x, crackle(r, .3, 90, 6000, .0012), .004, -17); return close_(hall(drive(norm(x), 1.5), .30), 1.9, .55)
@sound("duel_clash_low", "film", loud=-18, takes=4)
def clash_low(r, k):
    """The same near the floor: the lower blade, more weight, less light, and the point that touches the marble."""
    x = blank(1.6); q = FOE * 2 ** ((k - 1.5) * .9 / 12); put(x, pan(knock(r, edge(r, 1.3, q, .55, .6), 5, .005, .6), .25), 0, -3); put(x, pan(knock(r, edge(r, 1.2, q * 1.41, .5, .45), 4, .005, .6), -.25), .002, -6); put(x, metal(r, 240 * q, .5, 22, .45, .35, .4), 0, -2); put(x, thud(r, 118, .13, .2), 0, -1); put(x, crack(r, q * .7), 0, -9)
    put(x, knock(r, stone(r, 1.1, 1.2), 4, .009, .75), .07 + .03 * r.random(), -9); put(x, norm(shape(rub(.16, r, -1), lambda f, t: peak(f, 1900 - 4000 * t, .5), 512) * (np.hanning(n(.16)) * (1 + drift(.16, 130, r)))[:, None]), .05, -17); return close_(hall(low(drive(norm(x), 1.6), 7500, 1), .32), 1.7, .55)
@sound("duel_clash_bind", "film", loud=-18, takes=4)
def clash_bind(r, k):
    """A whip wraps itself round a blade: the crack, three or four turns that get shorter and faster, and the links that scrape along the edge."""
    x = blank(1.6); q = 1 + .06 * (k - 1.5); put(x, crack(r, q), 0, -1); put(x, knock(r, edge(r, 1.1, q * FOE, .2, .5), 4, .004), 0, -7); put(x, thud(r, 180, .08, .2), 0, -7); at, d = .045, .062
    for i in range(5): put(x, pan(knock(r, metal(r, 640 * q * 1.09 ** i, .2, 20, .6, .5, .2), 4, .006, .7), .35 * (-1) ** i), at, -1 - 1.2 * i); at += d; d *= .78
    s = links(r, curve([(0, 380), (.16, 210), (.5, 60)], .5, "exp"), q, .5, (-12, 0)); put(x, s, .13, -11); put(x, norm(signal.oaconvolve(s, edge(r, .5, q * FOE, .3, .3), axes=0).astype(np.float32)), .13, -11); return close_(hall(drive(norm(x), 1.4), .28), 1.6, .55)

@sound("duel_trip", "film", loud=-21)
def trip(r, k):
    """The whip coils round an ankle at .2: leather, not steel. A stumble, and at .75 the links tear free again."""
    x = blank(1.6); put(x, swish(r, .22, .19, 330, 2400, None, (-.4, 0), 1, .7, -9, .22), 0, -7); put(x, held(links(r, curve([(0, 40), (.2, 260)], .2, "exp"))[:n(.2)], [(0, .2), (.2, 1)]), 0, -17); at, d = .2, .05
    for i in range(4): put(x, band(noise(.05, r, -1.5), 300, 3200) * decay(.05, .04, .0006)[:, None] * 6, at, -6 - 2 * i); put(x, knock(r, link(r, .55), 3, .004), at, -12 - i); at += d; d *= .75
    put(x, thud(r, 150, .08, .2), .2, -5); put(x, pan(breath(r, .16, False), 0), .30, -15); put(x, boot(r, .8), .37, -5); put(x, armor(r, .3, [.02, .07, .2], (-6, 0)), .37, -14); put(x, norm(shape(noise(.2, r, -2), lambda f, t: peak(f, 1300 - 2500 * t, .6), 512) * (np.hanning(n(.2)) * (1 + .8 * drift(.2, 90, r)))[:, None]), .42, -13); put(x, boot(r, .5), .58, -9)
    put(x, held(links(r, curve([(0, 90), (.12, 480)], .12, "exp"), 1.1)[:n(.12)], [(0, .3), (.12, 1)]), .67, -6); put(x, swish(r, .16, .07, 900, 2600, None, (0, .5), 1.1, .6, -8), .72, -8); put(x, crack(r, .9), .75, -7); put(x, limp(r, 1.05, .4), .79, -13); return close_(hall(x, .28), 1.7, .5)
def heart(r, pitch=60):
    """One beat as one hears it in the own chest: the low push, and above it the knock of flesh, which small speakers can play too."""
    x = on(thud(r, pitch, .24, .75), thud(r, pitch * 2.7, .13, .4), -3); x = on(x, thud(r, pitch * 5.6, .075, .3), -3); return norm(on(x, norm(band(noise(.09, r, -2), 240, 1100) * decay(.09, .06, .003)[:, None]), -7), -1)
@sound("duel_slow", "film", loud=-23)
def slow_(r, k):
    """The hall is slowed down like a tape until nothing of it is left. One beat of a heart, and a deep tone that holds."""
    m = mass(r, 1.2, people("talk", 16), 120)[:n(1.2)]; m = hall(m, 1.0)[n(.15):n(1.35)]; v = speed(m, curve([(0, 1), (.42, .28), (1.1, .2)], 1.1, "smooth")); v = shape(v, lambda f, t: 1 / (1 + (f / (2600 * .06 ** np.clip(t / .42, 0, 1) + 90)) ** 3), 1024); t = time(1.25); x = blank(1.25); put(x, held(norm(v), [(0, 1), (.12, 1), (.45, .45), (1.1, 0)])[:n(1.2)], 0, 1)
    for at, p, g in ((.17, 66, 0), (.40, 55, -4)): put(x, heart(r, p), at, g + 3); put(x, drum(r, 330, .25, .4, .2, 1, .5), at, g - 5)
    tone = sum(a * np.sin(phase(f * (1 + .3 * np.exp(-t / .09)))) for f, a in ((36.7, .8), (73.4, 1), (73.9, .5), (110, .5), (146.8, .5), (147.6, .4), (220, .45), (293.7, .45), (294.9, .35), (440, .3), (587.3, .2), (589, .15))) * curve([(0, 0), (.16, 1), (.5, .6), (1.25, 0)], 1.25, "smooth"); put(x, norm(drive(pan(tone), 2.6)), .04, -13); return close_(hall(x, .25), 1.3, .5)
def slowed(r, x, k=.55, top=5200): return low(speed(x, k), top, 2)
def bodyblow(r):
    """The thump below every blow that counts: something heavy meets a person in armor, at half speed. The low part falls, the middle part says on small speakers that it was heavy."""
    x = blank(1.0); t = time(.8); put(x, norm(np.sin(phase(41 * (1 + 1.7 * np.exp(-t / .05)))) * decay(.8, .7, .004) + .8 * np.sin(phase(96 * (1 + .9 * np.exp(-t / .04)))) * decay(.8, .42, .002)), 0, -1); b = noise(.6, r, -4); b = shape(b, lambda f, u: 1 / (1 + (f / (260 + 1900 * np.exp(-u / .07))) ** 3), 1024) * decay(.6, .5, .002)[:, None]; put(x, norm(b), 0, -1); put(x, armor(r, .1, [.0, .012, .05, .08], (-7, 0), .55), 0, -6); return norm(drive(x, 2.2))
@sound("duel_blow_high", "film", loud=-16, takes=2)
def blow_high(r, k):
    """The blow that counts, from above. Everything in it is slowed: the bite of the blade through links and plate, the pieces that spring away, and the thump."""
    c = blank(.5); put(c, knock(r, edge(r, .4, 1 + .06 * k, .1, .45), 5, .003, .6), 0, -2); put(c, norm(shape(rub(.14, r, -.5), lambda f, t: peak(f, 4200 - 17000 * t, .7), 512) * (decay(.14, .12, .002) * (1 + drift(.14, 220, r)))[:, None]), 0, -2); put(c, armor(r, .3, np.sort(r.exponential(.05, 7)), (-10, 0), 1.3), .01, -7); put(c, sow(r, .4, .05 + np.minimum(r.exponential(.09, 9), .2), [link(r, q) for q in (.7, .9, 1.1)], (-14, -4)), 0, -13)
    x = blank(2.2); put(x, bodyblow(r), 0, 0); put(x, slowed(r, c, .5), 0, -1); return close_(hall(squeeze(x, -12, 2.5), .36), 2.1, .6)
@sound("duel_blow_low", "film", loud=-16, takes=2)
def blow_low(r, k):
    """From below: a slip of cloth, a short deep cut, the same thump."""
    c = blank(.6); put(c, cloth(r, .3, [(0, .7), (.05, 1), (.3, 0)], 1500, 340), 0, -3); put(c, swish(r, .16, .05, 500, 1700 + 250 * k, 400, (.4, -.4), FOE, .5, -12, .35), 0, -2); put(c, norm(band(noise(.09, r, -1.5), 500, 3600) * (decay(.09, .08, .004) * (1 + drift(.09, 260, r)))[:, None]), .012, -3); put(c, knock(r, edge(r, .3, FOE, .7, .3), 3, .004), .008, -14); put(c, armor(r, .2, [.03, .09, .13], (-8, 0), .8), 0, -12)
    x = blank(2.2); put(x, bodyblow(r), 0, 0); put(x, slowed(r, c, .5, 4500), 0, 0); return close_(hall(squeeze(x, -12, 2.5), .36), 2.1, .6)
@sound("duel_blow_bind", "film", loud=-16, takes=2)
def blow_bind(r, k):
    """With the whip: slow turns of the links that draw tight, a pull, the same thump."""
    c = blank(.7); at, d = 0.0, .055
    for i in range(6): put(c, knock(r, metal(r, 520 * 1.1 ** i, .12, 16, .5, .5, .2), 4, .005, .7), at, -3 - i); put(c, link(r, .8 + .05 * i), at + .004, -8); at += d; d *= .8
    put(c, links(r, curve([(0, 120), (.26, 420)], .26, "exp"), .9 + .06 * k), 0, -12); s = shape(rub(.2, r, -1), lambda f, t: peak(f, 900 + 7000 * t, .5), 512) * (np.linspace(0, 1, n(.2)) ** 2 * (1 + .7 * drift(.2, 150, r)))[:, None]; put(c, norm(s), .05, -11); put(c, crack(r, .8), .26, -8); put(c, limp(r, .9, .3), .28, -14)
    x = blank(2.4); put(x, bodyblow(r), 0, 0); put(x, slowed(r, c, .5), 0, -1); return close_(hall(squeeze(x, -12, 2.5), .36), 2.1, .6)
def grunt(r, low_=1.0):
    """The air is pressed out of a chest: more breath than voice, and the voice breaks."""
    d = r.uniform(.2, .26); t = time(d); f = 118 * low_ * curve([(0, 1.1), (.04, 1.35), (d, .62)], d, "smooth") * (1 + .05 * drift(d, 60, r)); v = voice(r, f, [(0, "@"), (d * .4, "O"), (d, "@")], d, False, .8, .7) * (1 + .9 * np.sin(phase(f * .5))) * (1 + .6 * drift(d, 75, r)); a = shape(noise(d, r, -1, False), lambda h, u: peak(h, 620 - 700 * u, .4) + .7 * peak(h, 1250, .3) + .35 * peak(h, 2700, .35), 512) * (1 + .5 * np.sin(phase(f)))
    return norm(low(norm(v) * curve([(0, .1), (.025, 1), (d * .45, .5), (d * .8, .08), (d, 0)], d, "smooth") + norm(a) * curve([(0, 0), (.008, 1), (d * .4, .6), (d, 0)], d, "smooth") * .8, 4200), -1)
@sound("duel_knee", "film", loud=-21, takes=2)
def knee(r, k):
    """The breath is knocked out of somebody, and at .4 a knee in armor strikes the marble."""
    x = blank(.9); put(x, pan(grunt(r, 1 - .12 * k)), 0, -6); put(x, pan(breath(r, .3, False)), .08, -17); put(x, cloth(r, .4, [(0, .2), (.3, 1), (.4, .3)], 1100), .02, -15); put(x, armor(r, .3, [.03, .15, .24], (-8, -2), .9), 0, -16)
    put(x, thud(r, 88 - 6 * k, .12, .2), .4, -1); put(x, knock(r, stone(r, .85), 4, .006, .65), .4, -2); put(x, armor(r, .2, [0, .006, .015, .05, .09, .13], (-9, 0), .8), .4, -4); put(x, boot(r, .3), .53, -14); return close_(hall(x, .33), 1.3, .5)
@sound("duel_mark", "film", loud=-28)
def mark(r, k): x = blank(1.6); put(x, bell_tone(r, 1174.7, 1.8, .7), 0, 0); put(x, bell_tone(r, 587.3, 1.2, .8), .002, -13); put(x, tick_(r, 1900), 0, -12); return close_(hall(low(x, 6500, 1), .26), 1.7, .6)
def tick_(r, pitch, long=.03): return norm(on(struck([(pitch, long, 1), (pitch * 2.76, long * .5, .4), (pitch * .31, long * 1.4, .5)], long * 2.5, r, .0005), band(noise(.006, r, -1), pitch * .7, min(16000, pitch * 5)) * decay(.006, .005, .0004)[:, None], 9), -1)
@sound("duel_dark", "film", loud=-22)
def dark(r, k):
    """One low drum. The skin is as wide as a table: a push, the slap of the felt, and overtones that go on in the hall."""
    x = blank(1.7); put(x, drum(r, 52, 1.5, .34, .5, 1, .2), 0, -3); put(x, drum(r, 98, .9, .6, .3, .8, .5), .003, -1); put(x, struck([(f * r.uniform(.99, 1.01), t, a) for f, t, a in ((147, .9, .8), (233, .7, .8), (311, .55, .8), (392, .45, .6), (524, .32, .5), (698, .22, .3))], 1.2, r, .0015, .4), .001, -7); put(x, norm(band(noise(.5, r, -2), 220, 2200) * decay(.5, .2, .0015)[:, None]), 0, -2); return close_(hall(drive(x, 1.8), .4), 1.75, .6)
@sound("duel_drop", "film", loud=-21)
def drop(r, k):
    """The razor falls: the point first, two bounces, a last flutter, and then it rings out while nobody moves. Each time it touches the floor, the ring before it is choked."""
    x = blank(3.2); hits = [(0, 0, .3), (.235, -4, .15), (.375, -8, .2)] + [(.455 + .045 * i * (1 - .055 * i), -13 - 2.2 * i, .3) for i in range(5)]
    for i, (at, g, s) in enumerate(hits):
        free = i == len(hits) - 1; till = 9 if free else hits[i + 1][0] - at; song = held(knock(r, edge(r, 2.5, 1.0, s, 1.5 if free else 1.1), 3, .0028, .5), [(0, 1), (till, 1), (till + .006, .1), (till + .3, 0)])
        put(x, song, at, -9 if free else g); put(x, knock(r, stone(r, 1.15, .9), 3, .003, .5), at, g - 3); put(x, metal(r, 700, .25, 18, .7, .5, .4), at, g - 8); put(x, thud(r, 190, .05, .2), at, g - 9)
    return close_(hall(x, .36), 3.1, .5)
@sound("duel_point", "film", loud=-30)
def point(r, k):
    """The blade stops at a throat, and its trembling can be heard: the tones of the razor, that shiver ever more slowly."""
    t = time(1.5); tremor = 1 + .45 * np.sin(phase(curve([(0, 13), (1.5, 4)], 1.5))) * curve([(0, 1), (1.4, .1)], 1.5); a = norm(signal.oaconvolve(noise(1.5, r, -1) * curve([(0, 0), (.09, 1), (.3, .35), (1.5, .1)], 1.5, "smooth")[:, None], edge(r, .7, 1, .1, .7), axes=0)[:len(t)].astype(np.float32)); x = held(a * tremor[:, None], [(0, .4), (.06, 1), (.5, .7), (1.5, 0)]); put(x, edge(r, 1.3, 1, .4, 1.1) * tremor[:n(1.3), None], .012, -7); put(x, swish(r, .16, .06, 500, 1200, None, (.1, 0), 1, .3, -10), 0, -8); return close_(hall(low(x, 7000, 1), .3), 1.7, .6)

# ---------------------------------------------------------------- the hall and its people

@sound("duel_hall", "film", loud=-30, loop=True)
def hall_(r, k):
    """Three hundred nobles murmur on marble steps: low voices close together, cloth, and now and then a jewel that touches another."""
    d = 18.5; m = mass(r, d, people("low"), 95, piece=(.35, 1.1), near=.3); m = m + .8 * mass(r, d, people("talk", 16), 40, piece=(.4, 1.3), dark=1300, near=.2); x = hall(low(m[:n(d)], 3800, 1), 1.3)[:n(d)]; x = norm(tint(x, FAR_TALK)) * (1 + .16 * drift(d, .5, r))[:, None]
    put(x, hall(single(r, d, people("low"), 16, (-14, -4), .9, (0, d - 6), 2600)[:n(d)], 1.0), 0, -16); put(x, hall(cloth(r, d, [(0, .5), (d, .5)], 1500, 60), .8), 0, -27); j = [struck([(f, .09, 1), (f * 1.52, .06, .5), (f * 2.4, .03, .3)], .16, r, .0004) for f in (2900, 3700, 4600, 5300)]; put(x, hall(sow(r, d, r.uniform(0, d, 34), j, (-20, 0), .9), 1.2), 0, -27); put(x, norm(low(noise(d, r, -5), 140)), 0, -24); return ring(x[n(.4):], 16, 2)
@sound("duel_gasp", "film", loud=-23, takes=3)
def gasp(r, k):
    """Everybody draws the breath in at once, a few of them with a voice. Then nobody breathes at all."""
    x = blank(1.6); pool = people("in", 26, k)
    for i in range(120): d = r.random(); put(x, pan(low(speed(pool[i % 26], r.uniform(.95, 1.5)), 2600 + 6000 * d, 1), r.uniform(-.95, .95)), min(.17, r.gamma(1.5, .030)), -18 * (1 - d))
    x = norm(x)
    for i in range(13): d = r.uniform(.14, .27); lady = bool(r.integers(2)); v = voice(r, (r.uniform(260, 420) if lady else r.uniform(150, 240)) * curve([(0, .85), (d, 1.35)], d), [(0, "@"), (d, r.choice(["a", "@", "A"]))], d, lady, .3, .8) * curve([(0, 0), (.04, 1), (d * .75, .8), (d, 0)], d, "smooth"); put(x, pan(low(high(v, 180), 3200, 1), r.uniform(-.9, .9)), r.uniform(.0, .12), r.uniform(-17, -6))
    put(x, cloth(r, .4, [(0, .3), (.10, 1), (.4, 0)], 1400, 500), .01, -11); put(x, armor(r, .3, r.uniform(.02, .3, 7), (-10, 0), 1.5, .9), 0, -25); return close_(hall(x, .42), 1.35, .6)
def cheer_(r, seconds, env, thick=230, wet=.55, far_=0):
    """A hall or a street that shouts for joy: hundreds of throats, the nearer ones to be heard one by one, and hands."""
    s = len(env) - 1; top = int(np.argmax(np.array(env) >= .9 * max(env))) / s * seconds; e = np.interp(time(seconds), np.linspace(0, seconds, s + 1), env); x = blank(seconds + .8); m = mass(r, seconds, people("roar", 26), thick, env, (.25, .8), near=.4); put(x, held(m, [(0, 1), (seconds, 1)])[:n(seconds)] * (.35 + .65 * e[:, None]), 0, 0)
    put(x, single(r, seconds, people("roar", 26, 1), int(13 * seconds), (-18, -5), .9, (0, max(.3, min(seconds - .9, top * 1.8))), 5200), 0, -3); c = clapping(r, seconds, 60) * (e ** 1.5 * np.clip(time(seconds) / .5, 0, 1))[:, None]; put(x, low(c, 6500, 1), 0, -11); b = shape(noise(seconds, r, -2), lambda f, t: peak(f, 620, .8) + .5 * peak(f, 1500, .7), 1024) * (e * (1 + .3 * drift(seconds, 9, r)))[:, None]; put(x, norm(b), 0, -14); return norm(x)
@sound("duel_cheer", "film", loud=-17, takes=3)
def cheer(r, k): return close_(hall(cheer_(r, 2.2, [[.5, 1, 1, .92, .8, .6, .4, .2, .05, 0], [.6, .8, .95, 1, .9, .75, .5, .25, .1, 0], [.45, 1, .95, .8, .85, .7, .45, .3, .1, 0]][k]), .55), 2.7, .55)
@sound("duel_yield", "film", loud=-16)
def yield_(r, k):
    """The hall lets its breath go, and then the relief breaks out."""
    x = blank(4.0); pool = people("out", 26); b = blank(1.6)
    for i in range(90): g = r.random(); put(b, pan(low(speed(pool[i % 26], r.uniform(.9, 1.3)), 1800 + 5000 * g, 1), r.uniform(-.95, .95)), min(.25, r.exponential(.05)), -16 * (1 - g))
    put(x, held(norm(b), [(0, 1), (.35, 1), (.9, 0)]), 0, -10); put(x, mass(r, .5, people("low", 16), 120, [0, 1, .6, 0], (.2, .4)), .12, -16); put(x, cheer_(r, 2.9, [0, .12, .55, .95, 1, 1, .95, .9, .8, .65, .45, .25, .08, 0], 260), .22, 0); return close_(hall(x, .55), 3.6, .45)
@sound("duel_death", "film", loud=-18)
def death(r, k):
    """The breath of the hall rises for .6 s, the blade comes down, one dry cut at .75, and in the same moment there is nothing but the air of the room."""
    x = blank(.82); b = mass(r, .78, people("in", 26), 420, [.5, .4, .45, .55, .75, .95, 1, 1], (.25, .5), dark=2600) + .15 * mass(r, .78, people("low", 16), 120, [.1, .3, .7, 1, 1], (.15, .4)); b[:n(.3)] += norm(pan(breath(r, .5, True, 1.05), -.2))[:n(.3)] * .3 * curve([(0, 1), (.3, 0)], .3)[:, None]; e = curve([(0, .22), (.3, .34), (.6, .8), (.75, 1)], .82, "smooth")[:, None]; x = hall(norm(b[:n(.82)]) * e, .7)[:n(.82)] * .5; put(x, swish(r, .17, .15, 260, 2100, None, (-.2, .1), 1, .4, -9), .595, -4)
    c = blank(.07); put(c, crack(r, .9), 0, -3); put(c, thud(r, 130, .05, .1), 0, 0); put(c, norm(band(noise(.05, r, -1), 400, 5200) * decay(.05, .04, .0004)[:, None]), 0, -4); put(c, edge(r, .05, 1, 0, .1), 0, -8); put(x, c, .75, 4); x = np.concatenate([x[:n(.79)] * curve([(0, 1), (.755, 1), (.79, .0)], .79, "smooth")[:, None], blank(1.9)]).astype(np.float32); x[n(.75):n(.79)] += c[:n(.04)] * np.linspace(1, 0, n(.04))[:, None] ** 2
    a = norm(hall(low(noise(1.9, r, -4), 420), .6)[:n(1.9)]); put(x, held(a, [(0, 0), (.1, 1), (1.9, 0)]), .77, -44); return x
def clap(r): return pan(norm(band(noise(.09, r, -.5, False), r.uniform(600, 900), r.uniform(2200, 3600), 1) * decay(.09, .035, .0004) + .5 * thud(r, 210, .045, .3)), r.uniform(-.8, .8))
@sound("duel_mercy", "film", loud=-23)
def mercy(r, k):
    """A blade slides softly home and clicks at .5. Two gloves meet at 1.0. The hall does not know what to say, and a few hands begin to clap."""
    x = blank(4.2); s = shape(rub(.5, r, -.5), lambda f, t: peak(f, 1500 + 1700 * (t / .5) ** 1.5, .4) + .4 * peak(f, 620, .6), 1024) * (curve([(0, .1), (.12, .7), (.42, 1), (.5, 0)], .5, "smooth") * (1 + .5 * drift(.5, 110, r)))[:, None]; put(x, norm(s), 0, -12); put(x, norm(signal.oaconvolve(s, edge(r, .4, 1, .4, .35), axes=0).astype(np.float32)), 0, -14); put(x, lock(r, .7), .5, -10); put(x, thud(r, 170, .06), .5, -12)
    put(x, norm(band(noise(.12, r, -2), 180, 2400) * decay(.12, .08, .002)[:, None]), 1.0, -5); put(x, thud(r, 145, .09, .4), 1.0, -5); put(x, cloth(r, .3, [(0, .6), (.1, 1), (.3, 0)], 900), 1.03, -15); put(x, mass(r, 2.8, people("talk", 20), 75, [.05, .3, .7, 1, 1, .9, .7, .4, .15, 0], (.3, .9), near=.35), .65, -8)
    for t0, c, p in ((1.62, 4, .37), (2.02, 3, .31), (2.3, 2, .4)):
        one = clap(r)
        for i in range(c): put(x, one, t0 + p * i * r.uniform(.94, 1.06), r.uniform(-9, -4) - (0 if i else 4))
    return close_(hall(x, .5), 3.8, .4)
@sound("duel_plan", "film", loud=-24)
def plan_(r, k):
    """Two razors hiss stiff, first the left, then the right, and touch once at .78. The hall holds its breath."""
    x = blank(2.4); put(x, pan(stiffen(r, 1, .16, 1.0, .5), -.4), 0, -5); put(x, pan(stiffen(r, FOE, .16, .9, .5), .45), .24, -6); put(x, knock(r, edge(r, 1.3, 1, .15, .8), 3, .004, .5), .78, -4); put(x, knock(r, edge(r, 1.2, FOE, .2, .7), 3, .005, .5), .781, -6); put(x, thud(r, 240, .04, .1), .78, -10); put(x, mass(r, .5, people("in", 20), 160, [.3, 1, .8, 0], (.25, .45)), .16, -20); return close_(hall(x, .42), 2.2, .5)
@sound("duel_hum", "film", loud=-38, loop=True)
def hum_(r, k):
    """Two razors that wait. Every tone of them swells and sinks for itself, over a thin electric buzz, and far behind it lies the hall."""
    d = 14.6; x = blank(d)
    for q, w in ((1, -.5), (FOE, .5)):
        for f, _, a in RAZOR[:7]:
            for b in (1, r.uniform(1.0008, 1.0025)): v = np.sin(phase(f * q * b * (1 + .0006 * drift(d, 1, r)), r.random())) * (.25 + .75 * drift(d, .7, r, 0, 1) ** 2); put(x, pan(v.astype(np.float32), w * r.uniform(.6, 1.3)), 0, float(todb(a * (f / 900) ** -.7)) - 22)
        z = pulse(73.42 * q * (1 + .001 * drift(d, 2, r)), .08); z = shape(z, lambda f, t: peak(f, 1175 * q, .16) + .6 * peak(f, 2800 * q, .14) + .25 * peak(f, 440, .4)) * (.4 + .6 * drift(d, 1.3, r, 0, 1)); put(x, pan(z.astype(np.float32), w), 0, -8)
    x = norm(x); put(x, crackle(r, d, 5, 4200, .0015), 0, -26); c = mass(r, d, people("low", 16), 90, None, (.3, .9)); put(x, low(hall(c, 1.5)[:n(d)], 900, 1), 0, -15); return ring(hall(x, .4)[:n(d)], 12, 2)
def small(x, seconds): return close_(hall(low(x, 9000, 1), .10), seconds, .5)
@sound("duel_pick_high", "film", loud=-28, takes=2)
def pick_high(r, k): x = blank(.6); put(x, swish(r, .17, .10, 420, 2000 + 250 * k, 900, (.2, -.2), 1, .3, -9), 0); put(x, knock(r, edge(r, .25, 1 + .05 * k, .2, .25), 3, .003), .15, -7); put(x, tick_(r, 1150), .15, -8); return small(x, .5)
@sound("duel_pick_low", "film", loud=-28, takes=2)
def pick_low(r, k): x = blank(.6); s = shape(rub(.24, r, -2), lambda f, t: peak(f, (420 + 90 * k) + 1500 * t, .55) + .5 * peak(f, 240, .5), 512) * (curve([(0, .3), (.06, 1), (.2, .8), (.24, 0)], .24, "smooth") * (1 + .7 * drift(.24, 100, r)))[:, None]; put(x, norm(s), 0, -2); put(x, thud(r, 118 + 8 * k, .09, .3), .19, -2); put(x, knock(r, stone(r, .8), 3, .005), .19, -8); return small(x, .5)
@sound("duel_pick_bind", "film", loud=-28, takes=2)
def pick_bind(r, k): x = blank(.7); put(x, lock(r, .85 + .08 * k), 0, -7); put(x, held(links(r, curve([(0, 420), (.12, 90), (.3, 330)], .3, "exp"), .9 + .08 * k)[:n(.3)], [(0, 1), (.12, .4), (.27, .9), (.3, .3)]), .01, -3); put(x, knock(r, metal(r, 760, .12, 16, .5, .5, .2), 3, .004), .30, -5); return small(x, .55)

# ---------------------------------------------------------------- the Triumph

BEAT = 1 / 2.4   # one step of the legions. The far drums of tri_crowd and the drums of tri_legions keep the same time
def loop(bed, events, seconds, level=0.0, over=2.0): return ring(high(bed, 24), seconds, over) + wrap(high(events, 24), seconds) * float(db(level))
def flag(r, seconds, many=2, calm=.35):
    """Banners in the wind: heavy cloth that ripples and snaps, never at an even pace."""
    x = blank(seconds + .4)
    for _ in range(many):
        g = calm + (1 - calm) * drift(seconds, .45, r, 0, 1); at = beats(r, .9 + 6.0 * g ** 1.7, .5); w = r.uniform(-.9, .9); snaps = [band(noise(d, r, -2.2, False), 90 * q, 1300 * q, 1) * (np.linspace(0, 1, n(d)) ** 1.5 * np.linspace(1, 0, n(d)) ** .7 if q < 1 else decay(d, d * .7, .003)) for d, q in ((.12, .7), (.09, .9), (.06, 1.2), (.05, 1.6), (.035, 2.1))]
        put(x, pan(sow(r, seconds, at, snaps, todb(np.interp(at, np.arange(len(g)) / SR, g) ** 1.6) + r.uniform(-9, 0, len(at)), .1), w))
    return norm(x, -2)
def whistle(r, d=.5): f = r.uniform(1500, 2100) * curve([(0, 1), (d * .35, r.uniform(1.25, 1.5)), (d, r.uniform(.8, 1.1))], d, "smooth"); return norm((np.sin(phase(f * (1 + .004 * drift(d, 30, r)))) + .5 * band(noise(d, r, 0, False), 1500, 3400) * 2) * np.hanning(n(d)) ** .5, -2)
def applause(r, seconds, count): return on(clapping(r, seconds, count), clapping(r, seconds, count // 2), -3)
@sound("tri_crowd", "film", loud=-22, loop=True)
def crowd_(r, k):
    """Thousands along an avenue: a wide roar without a face, nearer calls over it, hands, banners, and the drums of the legions from far down the street, forty beats long."""
    m = 40 * BEAT; d = m + 2.3; f = mass(r, d, people("roar", 26), 330, None, (.2, .7), dark=1100, near=.15); x = avenue(f, 1.1)[:n(d)]; x = norm(x) * (1 + .22 * drift(d, .45, r))[:, None]; put(x, avenue(mass(r, d, people("roar", 26, 1), 70, .55 + .45 * drift(1, 9, r)[::480], (.3, .9), near=.5), .6)[:n(d)], 0, -7); put(x, avenue(single(r, d, people("roar", 26, 2), 40, (-16, -4), .9, (0, d - 2)), .6)[:n(d)], 0, -12)
    put(x, low(applause(r, d, 70), 4200, 1), 0, -19); put(x, flag(r, d, 3), 0, -21); put(x, wind(r, d, 160, 600, .3, 0), 0, -27); e = blank(m + 2)
    for i in range(40): put(e, drum(r, 58 if i % 4 == 0 else 74 if i % 2 == 0 else 96, .9, .35, .3, 1, .1), i * BEAT + r.normal(0, .006), (0, -9, -4, -10)[i % 4] + r.uniform(-1, 1))
    return loop(x, avenue(low(norm(e), 420, 1), 1.0), m, -13)
def hoof(r, k=1.0):
    """An iron shoe on stone: the hollow knock of the hoof, the click of the iron, and the weight behind it."""
    a = struck([(560 * k, .05, .8), (905 * k, .042, 1), (1420 * k, .03, .6), (2240 * k, .02, .35), (3180 * k, .055, .3), (4460 * k, .04, .2), (6100 * k, .025, .1)], .12, r, .0003); return norm(on(on(a, stone(r, 1.1 * k), -3), thud(r, 105, .06, .3), -5), -1)
def snort(r, d=.6): f = curve([(0, 31), (d, 17)], d); x = shape(noise(d, r, -1.5, False), lambda g, t: peak(g, 420, .5) + .6 * peak(g, 1300 - 500 * t / d, .5) + .25 * peak(g, 2700, .4), 1024) * (.35 + .65 * np.maximum(0, np.sin(phase(f))) ** 1.5) * curve([(0, 0), (.05, 1), (d * .5, .7), (d, 0)], d, "smooth"); return norm(x * (1 + .3 * drift(d, 60, r)), -2)
@sound("tri_hoofs", "film", loud=-24, loop=True)
def hoofs(r, k):
    """Four horses at a walk: four hoofs in every .242 s, always in the same order and never quite at the same moment, with harness and bits. 32 clusters, then it begins again."""
    m, step = 7.744, .242; x = blank(m + 2.5); horses = [(q, w, o) for q, w, o in ((1, -.45, .004), (1.13, .4, .031), (.9, -.15, .055), (1.06, .7, .082))]; feet = [[hoof(r, q * f) for f in (1, .93, 1.05, .97)] for q, _, _ in horses]
    for i in range(32):
        for h, (q, w, o) in enumerate(horses): put(x, pan(feet[h][(i + h) % 4], w), max(0, i * step + o + r.normal(0, .006)), r.uniform(-5, 0) - (0, 3, 1, 4)[(i + h) % 4] - 1.5 * (h == 3))
        for _ in range(r.integers(1, 5)): put(x, pan(struck([(f * r.uniform(.8, 1.2), .05, 1) for f in (3300, 4700, 6900)], .1, r, .0004), r.uniform(-.6, .6)), i * step + r.uniform(0, .24), r.uniform(-34, -23))
        if r.random() < .45: put(x, pan(creak(r, r.uniform(.07, .16), 1.7), r.uniform(-.5, .5)), i * step + r.uniform(0, .2), r.uniform(-34, -26))
    put(x, pan(snort(r, .55), .35), 2.61, -17); put(x, pan(snort(r, .7) , -.4), 6.33, -20); return wrap(high(avenue(x, .28), 24), m)
def creak(r, d=.35, k=1.0, slow=26, fast=70):
    """Wood or leather under load: it sticks and slips, thirty to seventy times a second, and the beam answers."""
    c = curve([(0, slow), (d * .7, fast), (d, slow * 1.4)], d, "smooth"); g = [struck([(f * k * r.uniform(.98, 1.02), t, a) for f, t, a in ((310, .03, 1), (540, .024, .8), (930, .018, .6), (1650, .012, .35))], .05, r, .0004) for _ in range(4)]; x = sow(r, d, beats(r, c, .16), g, (-5, 0), .05)[:n(d)]; return norm(x * (np.hanning(n(d)) ** .6)[:, None], -2)
@sound("tri_wheels", "film", loud=-29, loop=True)
def wheels(r, k):
    """The chariot rolls: iron tires grind over slabs of stone, knock over every joint, and the wood of the car complains."""
    d = 12.6; turn = 1 + .16 * np.sin(phase(np.full(n(d), .4)) + 1); g = shape(noise(d, r, -2.5), lambda f, t: peak(f, 240, .7) + .5 * peak(f, 760, .5) + .2 * peak(f, 2300, .5), 1024) * (turn * (1 + .55 * drift(d, 17, r)))[:, None]; x = norm(g) * .36; put(x, norm(low(noise(d, r, -5), 105, 3)) * (1 + .4 * drift(d, 6, r))[:, None], 0, -9); at = beats(r, 9 * (1 + .25 * drift(d, .8, r)), .3); iron = [on(on(struck([(f * q, .06, a) for f, a in ((430, 1), (1150, .7), (2700, .5), (4300, .3))], .1, r, .0003), stone(r, .7 * q), -2), thud(r, 95 * q, .07, .3), 0) for q in np.geomspace(.8, 1.25, 10)]
    put(x, sow(r, d, at, iron, (-15, 0), .5)[:n(d)], 0, -9); t = .4
    while t < d - .8: put(x, pan(creak(r, r.uniform(.18, .55), r.uniform(.8, 1.35), r.uniform(18, 30), r.uniform(45, 85)), r.uniform(-.4, .4)), t, r.uniform(-18, -10)); t += r.uniform(.5, 1.6)
    return ring(high(avenue(low(x, 6000, 1), .22), 48)[:n(d)], 10, 2)
def shackle(r, k=1.0): return norm(struck([(f * k * r.uniform(.95, 1.05), t, a) for f, t, a in ((640, .07, .5), (1130, .09, .9), (1870, .08, 1), (2740, .06, .7), (3950, .045, .5), (5600, .03, .25))], .13, r, .0003, .1), -2)
@sound("tri_chains", "film", loud=-25, loop=True)
def chains(r, k):
    """Nine prisoners: feet that hardly leave the ground, iron that swings against iron and drags over the stone, and a crowd that jeers."""
    m = 8.0; x = blank(m + 2); g = [shackle(r, q) for q in np.geomspace(.6, 1.45, 15)]; sole = [norm(band(noise(d, r, -2), 260, 2400, 1) * np.hanning(n(d))[:, None] ** 1.5) for d in (.12, .16, .2)]
    for i in range(9):
        c = (18, 19, 18, 19, 20, 18, 19, 18, 19)[i]; w = -.8 + .2 * i; t0 = r.uniform(0, .43); near = r.uniform(-7, 0)
        for j in range(c):
            t = (t0 + j * m / c + r.normal(0, .03)) % m; put(x, pan(sole[r.integers(3)], w), t, near - r.uniform(12, 18)); put(x, pan(thud(r, r.uniform(85, 130), .06, .5), w), t + .05, near - r.uniform(11, 17)); a = t + .03 + r.exponential(.045, r.integers(2, 7)); put(x, pan(sow(r, .5, np.minimum(a - t, .45), g, (-14, 0), .1), w), t, near - r.uniform(2, 9))
    b = blank(m + 2.4); s = sow(r, m + 2.2, beats(r, 70 * (.35 + .65 * drift(m + 2.2, 1.4, r, 0, 1)), .5), [q * np.exp(-np.arange(len(q)) / SR / .018)[:, None] for q in g], (-20, -4), .7); put(b, norm(s), 0, -13); j = mass(r, m + 2.2, people("jeer", 26), 85, None, (.3, .9), dark=1500, near=.3); put(b, avenue(j, .8), 0, -17); put(b, avenue(single(r, m, people("jeer", 26, 1), 9, (-12, -3), .9, (0, m)), .6), 0, -18)
    for _ in range(4): put(b, avenue(low(pan(whistle(r, r.uniform(.3, .6)), r.uniform(-.8, .8)), 2600, 1), .8), r.uniform(.5, m - .5), r.uniform(-33, -27))
    return loop(b, avenue(norm(x), .25), m, 0)
@sound("tri_bread", "film", loud=-26, loop=True)
def bread(r, k):
    """People who are given bread: close, warm, everybody talks at once, somebody laughs, children, baskets of wicker."""
    d = 12.4; x = norm(mass(r, d, people("talk", 26), 26, None, (.7, 1.9), dark=2400, near=.8)[:n(d)]); put(x, mass(r, d, people("low", 22), 70, None, (.35, 1.2), dark=1400, near=.2)[:n(d)], 0, -6); put(x, single(r, d, people("laugh", 18), 22, (-14, -2), .9, (0, d - 1.2), 4200)[:n(d)], 0, -5); put(x, single(r, d, people("child", 18), 17, (-14, -3), .9, (0, d - 1), 4200)[:n(d)], 0, -9); put(x, mass(r, d, people("roar", 26), 60, None, (.3, .8), dark=1000, near=.05)[:n(d)], 0, -15); at = r.uniform(0, d - .5, 14)
    for t in at: put(x, pan(sow(r, .3, r.uniform(0, .3, 9), [struck([(f * q, .02, 1), (f * 1.7 * q, .012, .5)], .04, r, .0004) for f in (700, 1050) for q in (1, 1.2)], (-10, 0), .1), r.uniform(-.7, .7)), t, r.uniform(-23, -15)); put(x, pan(cloth(r, .5, [(0, 0), (.2, 1), (.5, 0)], 1300, 200), r.uniform(-.8, .8)), t + .1, r.uniform(-23, -15))
    return ring(low(tint(avenue(x, .3)[:n(d)], ((80, -24), (125, -10), (200, -3), (500, 0), (1000, -4), (2000, -8), (4000, -13), (8000, -21), (12000, -32))), 9000), 10, 2)
@sound("tri_legions", "film", loud=-21, loop=True)
def legions(r, k):
    """A legion marches past: a hundred boots in every step, none exactly in time, plates that shift with them, and drums. Twenty steps at 2.4 a second."""
    m = 20 * BEAT; x = blank(m + 1.5); g = [on(boot(r, .5 + .4 * r.random(), r.uniform(.8, 1.15), .15), stone(r, r.uniform(.6, .9)), -8) for _ in range(12)]; far_ = [low(q, 1600, 1) for q in g]; e = blank(m + 2)
    for i in range(20):
        t = i * BEAT; put(x, sow(r, .3, .045 + r.normal(0, .019, 46), g, (-20, -3), .95), t); put(x, sow(r, .3, .06 + r.normal(0, .034, 70), far_, (-20, -5), .95), t, -2); put(x, armor(r, .3, .10 + r.normal(0, .05, 16), (-22, -8), 1.1, .95), t, -6)
        put(e, drum(r, 54 if i % 2 == 0 else 82, 1.2, .45, .35, 1, .25), t + .03 + abs(r.normal(0, .004)), (0, -8, -2, -6)[i % 4] + r.uniform(-1, 1))
        if i % 4 == 3: put(e, drum(r, 90, .6, .5, .3, 1, .3), t + BEAT / 2 + .03, -9)
    b = blank(m + 2.1); put(b, norm(low(noise(m + 2.1, r, -5), 170)) * (1 + .3 * drift(m + 2.1, 2.4, r))[:, None], 0, -12); y = blank(m + 4); put(y, norm(x), 0, 0); put(y, norm(e), 0, -3); return loop(b, avenue(y, .4), m, 0)
@sound("tri_swell", "film", loud=-18)
def swell(r, k): x = cheer_(r, 3.0, [.3, .4, .6, .85, 1, 1, .9, .75, .6, .45, .3, .15, 0], 330); return close_(avenue(x, .6), 3.6, .5)
def goldleaf(r, seconds, points, count):
    """Leaves of beaten gold that touch each other: tiny, high, and without any weight."""
    e = np.maximum(curve(points, seconds), 1e-3); at = beats(r, e * count / (np.sum(e) / SR), .5); g = [struck([(f * q * r.uniform(.98, 1.02), t, a) for q, t, a in ((1, .07, 1), (1.47, .05, .7), (2.13, .03, .4), (2.9, .02, .2))], .12, r, .0012, .2) for f in (2350, 2790, 3140, 3520, 4190, 4700)]; return norm(sow(r, seconds, at, g, (-20, 0), .5), -3)
@sound("tri_hush", "film", loud=-24)
def hush(r, k):
    """Thousands stop to breathe. In the quiet the leaves of the laurel move at .6, and a clear bell strikes at 1.2, when it touches the brow."""
    x = blank(3.4); put(x, avenue(mass(r, .9, people("in", 26), 300, [.5, 1, .9, .5, .15, 0], (.25, .5)), .7), 0, -8); put(x, avenue(mass(r, .9, people("talk", 20), 160, [1, .8, .4, .15, 0], (.2, .5), dark=1100, near=.15), .8), 0, -9); put(x, flag(r, 2.4, 1, .2), 0, -29); put(x, wind(r, 2.6, 160, 500, .5, 0), 0, -27); put(x, goldleaf(r, .7, [(0, .2), (.25, 1), (.7, .2)], 44), .6, -9); put(x, cloth(r, .7, [(0, 0), (.3, 1), (.7, 0)], 1500, 200), .55, -19); put(x, bell_tone(r, 880, 2.0, .45), 1.2, -1); put(x, bell_tone(r, 1174.7, 1.2, .3), 1.202, -11); return close_(avenue(x, .35), 3.0, .4)
@sound("tri_roar", "film", loud=-14)
def roar(r, k):
    """The greatest roar: thousands at once, deep men below, bright calls above, whistles, stamping, and the street that throws it back."""
    e = [.65, 1, 1, 1, .97, .95, .9, .8, .65, .45, .25, .1, 0]; x = cheer_(r, 3.2, e, 480); put(x, speed(cheer_(r, 2.4, e, 260), .74), .02, -5); put(x, mass(r, 3.0, people("scream", 20), 60, e, (.3, .8), dark=2400), .05, -14); b = low(noise(3.2, r, -4.5), 190) * (np.interp(np.linspace(0, 1, n(3.2)), np.linspace(0, 1, 13), e) * (1 + .5 * drift(3.2, 11, r)))[:, None]; put(x, norm(b), 0, -10)
    for _ in range(7): put(x, low(pan(whistle(r, r.uniform(.3, .7)), r.uniform(-.9, .9)), 3000, 1), r.uniform(.2, 2), r.uniform(-31, -24))
    return close_(avenue(squeeze(norm(x), -14, 2.5), .55), 3.7, .45)
@sound("tri_shot", "film", loud=-14)
def shot(r, k):
    """One crack from a roof, a beam that tears the air for a moment, and the stones beside the chariot fly apart. From .9 on nothing moves but a pebble. At 1.4 somebody screams."""
    x = blank(2.9); put(x, crack(r, .8), 0, 1); put(x, high(noise(.05, r, 0), 1500) * decay(.05, .04, .0003)[:, None] * 3, 0, 0); b = saw(curve([(0, 2100), (.18, 260)], .18, "exp")) * decay(.18, .2, .001) + .7 * noise(.18, r, 0, False) * decay(.18, .16, .001) * 4; put(x, norm(band(b, 500, 7000)), .002, -9); y = boom(r, 1.3, 50, 2.4, .7, .9, 1, .5, .75); put(x, y, .035, 0); put(x, knock(r, metal(r, 190, .5, 26, .5, .3), 4, .008), .04, -8); put(x, rubble(r, .9, 70, 1700, True), .10, -4)
    x = avenue(drive(norm(x), 1.7), .4)[:n(2.9)]; x = held(x, [(0, 1), (.55, .85), (.90, .02), (1.0, 0), (2.9, 0)]); y = blank(2.9)
    for at in (.93, 1.06, 1.11, 1.27): put(y, pan(stone(r, r.uniform(1.1, 1.7)), r.uniform(-.6, .6)), at, r.uniform(-34, -28))
    put(y, pan(cry(r, .95, 880, [(0, "e"), (.3, "a"), (1, "a")], True, .7, ((0, .75), (.12, 1.12), (.55, 1.02), (1, .7)), .35), .35), 1.4, -17); put(y, pan(cry(r, .6, 540, [(0, "a"), (1, "A")], True, .8, ((0, .8), (.2, 1.1), (1, .7)), .4), -.6), 1.86, -24); y = avenue(low(y, 4200, 1), .8)[:n(2.9)]; return close_(put(blank(2.9), x + y, .002), 2.85, .2)
def whinny(r, d, top=860, shake=11.5):
    """A horse that is afraid: air first, then the voice jumps up, breaks into a shaking fall, a thin second voice whistles above it, and it ends in the throat. Most of what one hears are the overtones, not the lowest tone."""
    t = time(d); u = t / d; wob = np.sin(phase(shake * curve([(0, .8), (.3, 1.12), (1, .7)], u) * (1 + .3 * drift(d, 4, r)))); deep = curve([(0, 0), (.13, .15), (.28, 1), (.85, .9), (1, .3)], u, "smooth"); f = top * curve([(0, .48), (.05, .60), (.075, .92), (.17, 1), (.4, .86), (.75, .55), (1, .26)], u, "smooth") * (1 + .085 * deep * wob + .010 * drift(d, 40, r) + .016 * drift(d, 9, r))
    x = saw(f, r.random()) * (1 + .5 * drift(d, 90, r)) + .6 * pulse(f * .5, .4) * curve([(0, .8), (.09, .1), (.35, .1), (.6, .5), (1, 1)], u); g = f * curve([(0, 3.7), (.3, 3.3), (1, 4.4)], u); x = x + .22 * np.sin(phase(np.minimum(g, 5200) * (1 + .02 * drift(d, 30, r)))) * curve([(0, 0), (.1, 1), (.5, .7), (.8, 0), (1, 0)], u) + noise(d, r, -.3, False) * (1.3 + .7 * wob * deep) * curve([(0, 2.4), (.08, 1), (.7, 1), (1, 2.2)], u); gap = 1 - .9 * np.minimum(1, deep * 1.15) * (.5 - .5 * np.tanh(2 * wob) / np.tanh(2)) * (1 + .1 * drift(d, 8, r))
    x = shape(x.astype(np.float32), lambda h, w: .4 * peak(h, 700, .35) + peak(h, 1650 - 350 * w / d, .24) + 1.5 * peak(h, 2700 - 500 * w / d, .20) + 1.1 * peak(h, 3900, .18) + .4 * peak(h, 5600, .25) + .04, 1024); return norm(np.tanh(norm(x) * 2.4 * (1 + .5 * drift(d, 70, r))) * gap * curve([(0, 0), (.02, .5), (.07, .9), (.2, 1), (.7, .7), (1, 0)], u, "smooth"), -1)
@sound("tri_horse", "film", loud=-20, takes=3)
def horse(r, k):
    x = blank(2.2); d = (1.25, 1.0, 1.4)[k]; put(x, pan(whinny(r, d, (860, 1010, 740)[k], (11.5, 13, 10.5)[k]), (-.3, .3, .1)[k], False)); put(x, pan(snort(r, .35)), d - .12, -15)
    if k != 1: put(x, pan(hoof(r, 1.1), .3), .52, -15); put(x, pan(hoof(r, .95), .1), .81, -17)
    return close_(avenue(low(high(x, 160), 7000, 1), .18), 2.0, .5)
def run(r, steps, g):
    """One person runs past: his own pace, his own boots, near for a moment."""
    pace = r.uniform(.25, .33); x = blank(steps * pace + .5); two = [g[r.integers(len(g))], g[r.integers(len(g))]]
    for i in range(steps): put(x, two[i % 2], i * pace + abs(r.normal(0, .010)), -14 * abs(2 * i / max(1, steps - 1) - 1) ** 1.5 + r.uniform(-2, 0))
    return x
@sound("tri_panic", "film", loud=-20, loop=True)
def panic(r, k):
    """The street runs. Many screams, none of them near, hundreds of feet, short hard orders of the guards, and something burns."""
    d = 10.3; x = norm(mass(r, d, people("scream", 26), 34, .5 + .5 * drift(1, 9, r)[::480], (.4, 1.2), dark=1700, near=.3)[:n(d)]) * .6; put(x, mass(r, d, people("roar", 26), 60, .5 + .5 * drift(1, 9, r)[::480], (.3, .9), dark=1200, near=.2)[:n(d)], 0, -8); put(x, single(r, d, people("scream", 26, 1), 24, (-13, -1), .95, (0, d - 1.4), 3400)[:n(d)], 0, -4)
    g = [low(boot(r, .3 + .4 * r.random(), r.uniform(.85, 1.2), .05), q, 1) for q in (900, 1500, 2500, 5000, 1200, 3500)]; f = blank(d)
    for _ in range(46): put(f, pan(run(r, int(r.integers(6, 16)), g), r.uniform(-.95, .95)), r.uniform(-1.5, d - .5), r.uniform(-14, 0))
    put(x, norm(f), 0, -1)
    for i in range(6): t = r.uniform(.23, .4); put(x, pan(radio(cry(r, t, r.uniform(150, 210), [(0, r.choice(["a", "O", "e"])), (1, "a")], False, .9, ((0, 1), (.3, 1.12), (1, .7))), 300, 3000), r.uniform(-.7, .7)), .5 + i * 1.6 + r.uniform(0, .8), r.uniform(-24, -17))
    y = avenue(x, .5)[:n(d)]; put(y, fire(r, d, .7), 0, -14); return ring(high(y, 30), 8, 2)
@sound("tri_empty", "film", loud=-30, loop=True)
def empty(r, k):
    """Nobody is left: wind along the houses, a few small fires, one torn banner, and a siren many streets away."""
    m = 10.0; d = m + 2.4; gust = drift(d, .95, r, 0, 1)[:, None]; x = norm(wind(r, d, 130, 620, .4, .2)) * db(-15 + 15 * gust) + .5 * norm(wind(r, d, 420, 1500, .5, .5)) * db(-26 + 26 * gust ** .7); x = x.astype(np.float32); put(x, low(fire(r, d, .25), 5200, 1), 0, -9); put(x, flag(r, d, 2, .1), 0, 0); e = blank(m + 3); f = curve([(0, 215), (3.2, 415), (4.4, 422), (8.6, 200)], 8.6, "smooth"); s = pan(partials(f, [1, .55, .35, .2, .12, .06], 8.6, r, .2) * curve([(0, 0), (2.5, 1), (5, .9), (8.6, 0)], 8.6, "smooth") * (1 + .25 * drift(8.6, 2, r)), -.45); put(e, norm(low(s, 900, 2)), .7, 0); return loop(avenue(x, .35)[:n(d)], avenue(e, 1.6), m, -28)

# ---------------------------------------------------------------- the rite

@sound("rite_hall", "film", loud=-29, loop=True)
def rite_hall(r, k):
    """The hangar of the flagship: a mountain of steel that breathes through its shafts, a wall of force that hums at the open side, and four hundred people who keep still."""
    d = 14.6; a = [drift(d, .3, r, .78, 1.28) for _ in range(4)]; e = [drift(d, .55, r, .25, 1) for _ in range(4)]; g = np.linspace(0, d, n(d)); x = shape(noise(d, r, -3), lambda f, t: sum(l * np.interp(t, g, o) * peak(f, c * np.interp(t, g, q), w) for c, w, l, q, o in zip((66, 152, 335, 820), (.5, .30, .22, .45), (.6, .8, 1.1, .8), a, e)), 4096); x = norm(x) * (1 + .22 * drift(d, 1.1, r))[:, None]
    h = sum(l * np.sin(phase(f * (1 + .0008 * drift(d, .8, r)), r.random())) * (.6 + .4 * drift(d, .5, r)) for f, l in ((55, .7), (55.31, .6), (110, 1), (110.4, .7), (165, .4), (220.7, .35), (330, .15), (441, .1))); put(x, pan(h.astype(np.float32), .35), 0, -19); z = band(noise(d, r, 0), 1800, 5200) * (.5 + .5 * np.sin(phase(np.full(n(d), 110.)))[:, None]) * drift(d, 3, r, .3, 1)[:, None]; put(x, norm(z), 0, -33)
    b = blank(d + 2); pool = people("out", 20) + people("in", 20)
    for _ in range(230): put(b, pan(low(pool[r.integers(40)], r.uniform(1200, 4000), 1), r.uniform(-.95, .95)), r.uniform(0, d), r.uniform(-18, 0))
    put(x, hangar(norm(b), .5)[:n(d)], 0, -8); put(x, hangar(armor(r, d, r.uniform(0, d, 60), (-22, 0), .8, .95), .8)[:n(d)], 0, -24); return ring(high(x[:n(d)], 28), 12, 2)
def deck(r, k=1.0, long=1.0): return norm(struck([(f * k * r.uniform(.94, 1.06), t * long, a * r.uniform(.6, 1.1)) for _ in (0, 1, 2) for f, t, a in ((97, .20, .8), (151, .17, 1), (233, .13, .8), (318, .09, .55), (452, .10, .6), (690, .07, .5), (1040, .05, .4), (1720, .035, .3), (2900, .02, .2))], .3 * long, r, .0004, .3), -1)
@sound("rite_stamp", "film", loud=-13, takes=3)
def stamp(r, k):
    """Two hundred armored boots come down as one: the deck booms, the plates of the armor follow, and the hull goes on ringing under everybody's feet."""
    x = blank(4.2); g = [norm(on(on(boot(r, .9, r.uniform(.75, .95), .3), deck(r, r.uniform(.9, 1.15)), -3), metal(r, r.uniform(380, 700), .12, 14, .5, .5, .1), -10)) for _ in range(10)]; at = np.abs(r.normal(.004, .011, 150)); put(x, high(norm(sow(r, .3, at, g, (-14, 0), .95)), 120, 1), 0, 6); t = time(1.4); put(x, norm(np.sin(phase((48 - 2 * k) * (1 + 1.3 * np.exp(-t / .03)))) * decay(1.4, .62, .003) + .7 * np.sin(phase(89 * (1 + .6 * np.exp(-t / .025)))) * decay(1.4, .32, .002)), 0, -4); put(x, drum(r, 78 + 3 * k, .7, .7, .3, 1, .2), .003, -5)
    put(x, armor(r, .4, .015 + r.exponential(.05, 60), (-18, 0), .9, .95), 0, -3); hull = struck([(f * r.uniform(.99, 1.01), q, a) for f, q, a in ((37, 3.2, .5), (61.5, 3, .8), (84, 2.8, 1), (113, 2.5, 1), (149, 2.2, .9), (197, 1.9, .9), (263, 1.6, .8), (371, 1.3, .6), (548, 1.0, .45), (815, .7, .3))], 3.8, r, .012, .6); put(x, norm(hull), .006, -17); return close_(hangar(drive(norm(x), 2.6), .30), 3.7, .55)
@sound("rite_kneel", "film", loud=-22)
def kneel(r, k):
    """Hundreds go down on one knee, a rustle and a rattle that runs through the ranks for half a second, and then it is so quiet that the hall can be heard."""
    x = blank(3.6); at = np.clip(r.gamma(3.2, .085, 150), 0, .85); put(x, armor(r, .95, at, (-18, 0), .85, .95), 0, 0); g = [norm(on(thud(r, r.uniform(80, 125), .10, .4), on(stone(r, .7), metal(r, 420, .12, 14, .4, .6, .1), -5), -3)) for _ in range(6)]; put(x, sow(r, .95, np.clip(r.normal(.36, .10, 90), .1, .85), g, (-16, 0), .95), 0, 1); put(x, cloth(r, 1.0, [(0, .5), (.25, 1), (.7, .3), (1, 0)], 1100, 700), 0, -5); put(x, thud(r, 58, .3, .6), .33, -9); return close_(hangar(norm(x), .45), 3.2, .6)
@sound("rite_laurel", "film", loud=-27)
def laurel(r, k):
    """The wide sleeve of a robe, thin leaves of gold that tremble against each other, and at .3 a soft bell, where they touch the brow."""
    x = blank(3.0); put(x, cloth(r, 1.1, [(0, .6), (.2, 1), (.6, .35), (1.1, 0)], 1500, 240), 0, -10); put(x, goldleaf(r, 1.0, [(0, .5), (.22, 1), (.45, .5), (1.0, .05)], 62), 0, -7); put(x, norm(on(bell_tone(r, 587.3, 2.4, .8), bell_tone(r, 880, 1.6, .7), -10)), .3, -1); return close_(hangar(low(x, 7500, 1), .32), 2.9, .6)
def wet(r, seconds, points):
    """Something thick is spread: small bubbles that open and close, over skin."""
    e = curve(points, seconds, "smooth"); g = []
    for f in np.geomspace(420, 3100, 24) * r.uniform(.93, 1.07, 24): t = time(.022); g.append((np.sin(2 * np.pi * (f * t + f * r.uniform(3, 9) * t * t)) * np.exp(-t / .0045) * np.minimum(1, t / .0008)).astype(np.float32))
    x = norm(sow(r, seconds, beats(r, 25 + 150 * e, .5), g, (-22, 0), .25)[:n(seconds)]) * e[:, None]; s = shape(rub(seconds, r, -2.5), lambda f, t: peak(f, 520, .6) + .5 * peak(f, 1500, .5), 1024) * (e * (1 + .7 * drift(seconds, 38, r)))[:, None]; return norm(x * .5 + norm(s) * .9, -2)
@sound("rite_paint", "film", loud=-27)
def paint(r, k):
    """An iron is taken up and rings for a moment. From .55 to 1.25 it draws a slow wet line over a palm."""
    x = blank(2.3); put(x, knock(r, metal(r, 690, 1.0, 20, .35, .15, .3, .002), 2, .004), 0, -9); put(x, knock(r, metal(r, 1450, .6, 10, .3, .3, .2, .002), 2, .005), .07, -17); put(x, wet(r, .74, [(0, 0), (.06, .9), (.4, .75), (.62, 1), (.7, .8), (.74, 0)]), .54, -3); put(x, tick_(r, 700, .02), 1.25, -24); return close_(hangar(x, .22), 2.0, .5)
@sound("rite_palm", "film", loud=-24)
def palm(r, k):
    """The red hand on the cheek: leather and skin, dull and close, a low drum with it, and one long breath out."""
    x = blank(2.6); put(x, norm(band(noise(.14, r, -1.5), 220, 2600) * decay(.14, .07, .0012)[:, None]), 0, 4); put(x, thud(r, 165, .07, .5), 0, -4); put(x, wet(r, .3, [(0, .8), (.1, .6), (.3, 0)]), .015, -15); put(x, cloth(r, .5, [(0, .2), (.15, 1), (.5, 0)], 700), .05, -17); put(x, pan(breath(r, 1.0, False, .95)), .38, -9); put(x, on(drum(r, 57, 1.6, .3, .35, 1, .1), drum(r, 113, .8, .4, .3, 1, .1), -2), .004, -6); return close_(hangar(x, .38), 2.5, .6)

# ---------------------------------------------------------------- the tubes

def steam(r, seconds, tone=4200): x = shape(rub(seconds, r, 0), lambda f, t: peak(f, tone * (1.25 - .5 * t / seconds), .6) + .35 * peak(f, 1100, .7), 1024); return norm(x * (curve([(0, 0), (.02, 1), (seconds * .35, .6), (seconds, 0)], seconds, "smooth") * (1 + .35 * drift(seconds, 45, r)))[:, None], -2)
def slam(r, k=1.0, dull=0):
    """A plate of steel as heavy as a car meets its frame: weight, the bark of the plate, a short clatter of its edges."""
    x = blank(.9); put(x, norm(on(thud(r, 64 * k, .26, .3), thud(r, 131 * k, .15, .2), -2)), 0, -6); put(x, knock(r, deck(r, k, 1.5), 4, .006, .6), 0, 1); put(x, knock(r, metal(r, 370 * k, .5, 34, .6, .45, .4), 5, .006, .6), 0, 3 - 7 * dull); put(x, crack(r, .4), 0, -5 - 9 * dull); put(x, metal(r, 171 * k, .7, 16, .35, .25, .3), 0, -9); return norm(drive(norm(x), 1.9))
def bolt(r, k=1.0): return norm(on(knock(r, metal(r, 560 * k, .16, 20, .5, .5, .2), 3, .004), thud(r, 180 * k, .06, .2), -4))
@sound("tube_room", "film", loud=-23)
def tube_room(r, k):
    """Twenty-two tubes in red light. The magnets hum, and from the first moment their tone climbs, from A to the A above it. A dull horn warns, hands close clasps."""
    d = 2.55; f = 55 * 2 ** (curve([(0, 0), (2.1, 1), (d, 1.04)], d) ** 1.25); x = blank(d); h = sum(a * np.sin(phase(f * q * (1 + .0015 * drift(d, 2, r)), r.random())) for q, a in ((1, 1), (2, .8), (2.012, .5), (3, .45), (4, .5), (6, .35), (8, .25), (12, .14))) * (1 + .12 * drift(d, 14, r)); h = high(low(drive(norm(h.astype(np.float32)), 3), 2600, 1), 90, 1) * curve([(0, .35), (.3, .55), (2.1, 1), (d, .9)], d); put(x, pan(h), 0, -4); m = shape(noise(d, r, -3), lambda q, t: peak(q, 180 * 2 ** (t / 2.1), .5) + .4 * peak(q, 900 * 2 ** (t / 2.1), .35)) * curve([(0, .3), (2.1, 1), (d, .8)], d)[:, None]; put(x, norm(m), 0, -9)
    for at in (.06, .68, 1.30, 1.92): t = time(.34); w = sum(a * np.sin(phase(np.full(len(t), 293.7 * q) * (1 - .012 * (t < .04)))) for q, a in ((1, 1), (1.004, .8), (2, .5), (3, .4), (5, .15))); put(x, shaft(pan(low(drive(w.astype(np.float32), 1.5), 1300, 1) * curve([(0, 0), (.03, 1), (.22, .8), (.34, 0)], .34, "smooth"), .3), .9), at, -15)
    for at, w, q in ((.31, -.5, 1), (.43, -.5, 1.2), (.97, .45, .9), (1.09, .45, 1.15), (1.58, -.1, 1.05), (1.68, -.1, 1.25)): put(x, pan(bolt(r, q * 1.3), w), at, -4); put(x, pan(armor(r, .1, [.0, .03], (-6, 0), 1.2), w), at - .05, -20)
    return held(shaft(x, .35)[:n(2.5)], [(0, 1), (2.1, 1), (2.5, 0)])
@sound("tube_door", "film", loud=-20, takes=5)
def tube_door(r, k):
    """A door of steel drops and locks: the blow, two bolts, a hiss of steam at .15."""
    q = (1, .93, 1.06, .97, 1.12)[k]; x = blank(1.4); put(x, slam(r, q), 0, 0); put(x, knock(r, metal(r, 520 * q, .35, 26, .6, .5, .3), 4, .005), 0, -4); put(x, bolt(r, q), .072 + .008 * r.random(), -8); put(x, bolt(r, q * 1.2), .118 + .01 * r.random(), -11); put(x, pan(steam(r, .36, 3900 * q), r.uniform(-.3, .3)), .15, -13); return close_(shaft(x, .34), 1.25, .6)
@sound("tube_shut", "film", loud=-15)
def tube_shut(r, k):
    """The last door, from inside. One huge dull slam that is felt in the teeth, a lock that turns, and then the world is gone: only the own breath, in at .5 and out at 1.05."""
    x = blank(2.0); put(x, low(slam(r, .72, 1), 2400, 1), 0, 3); put(x, low(knock(r, deck(r, 1.9, 1.8), 4, .007, .6), 2000, 1), .001, 1); t = time(1.0); put(x, norm(np.sin(phase(37 * (1 + 1.5 * np.exp(-t / .035)))) * decay(1.0, .7, .003)), 0, -4); put(x, low(knock(r, metal(r, 290, .8, 22, .35, .25, .3), 3, .008), 1900, 1), .002, -3); put(x, low(bolt(r, .55), 900, 1), .16, -9); put(x, low(bolt(r, .7), 800, 1), .25, -13); x = close_(shaft(drive(norm(x), 1.8), .18), .95, .85); y = blank(2.0); put(y, x)
    b = blank(2.0); put(b, pan(breath(r, .46, True)), .5, -3); put(b, pan(breath(r, .8, False)), 1.05, 0); put(y, helmet(echo(b, room(.14, .7, .03, .001, "glass"), .5)), 0, -13); return close_(y, 1.95, .1)
@sound("tube_rings", "film", loud=-21)
def tube_rings(r, k):
    """Eight magnets take hold one after another, .058 s apart: a clunk and a hum each time, up the scale of D minor."""
    x = blank(1.4)
    for i, f in enumerate((73.4, 87.3, 98, 110, 130.8, 146.8, 174.6, 220)): t = i * .058; w = (-1) ** i * .35; put(x, pan(thud(r, f * 1.5, .06, .2), w), t, -2); put(x, pan(bolt(r, .8 * 1.12 ** i), w), t, 3); d = 1.0 - t * .6; h = drive(partials(f, [1, .8, .5, .4, .25, .2, .1, .08], d, r, .2), 2) * curve([(0, 0), (.012, 1), (.07, .3), (d, 0)], d, "smooth"); put(x, pan(low(h, 1500 + 250 * i, 1), w * .6), t, -11)
    return close_(shaft(norm(x), .3), 1.25, .5)
@sound("tube_open", "film", loud=-20)
def tube_open(r, k):
    """The far end opens in a third of a second: two halves of steel grind apart, the air falls out, and the hum of the magnets turns into one clear bright tone. By .6 almost nothing is left of it."""
    x = blank(1.6); put(x, bolt(r, .6), 0, -4)
    for w in (-1, 1): g = shape(noise(.36, r, -2, False), lambda f, t: peak(f, 260, .7) + .6 * peak(f, 900 + 900 * t, .5) + .2 * peak(f, 3000, .5), 1024) * (curve([(0, .4), (.05, 1), (.28, .9), (.36, 0)], .36, "smooth") * (1 + .8 * drift(.36, 85, r))); p = curve([(0, .05 * w), (.36, .9 * w)], .36); put(x, pan(norm(g), p[:len(g)]), 0, -7)
    put(x, thud(r, 88, .12, .3), .33, -8); put(x, bolt(r, .7), .335, -4); a = shape(rub(.85, r, -1), lambda f, t: peak(f, 500 * 7 ** np.clip(t / .5, 0, 1), .55), 1024) * curve([(0, 0), (.12, .7), (.27, 1), (.45, .35), (.65, .04), (.85, 0)], .85, "smooth")[:, None]; put(x, norm(a), .02, -4)
    c = sum(l * np.sin(phase(np.full(n(1.4), f) * (1 + .0008 * drift(1.4, 3, r)), r.random())) * np.clip((time(1.4) - .05 - .05 * i) / .2, 0, 1) for i, (f, l) in enumerate(((146.8, .3), (293.7, .8), (440, .6), (587.3, .8), (881, .6), (1174.7, .6), (1177, .5), (1762, .35), (2349, .25)))) * curve([(0, 0), (.32, 1), (.6, .10), (1.4, 0)], 1.4, "smooth"); put(x, pan(c.astype(np.float32)), 0, -12); return close_(shaft(x, .32), 1.45, .45)
@sound("tube_throw", "film", loud=-12)
def tube_throw(r, k):
    """A cannon of magnets fires, and one is the shell. The shot at 0, eight rings of the shaft that rush past from .158 to .40, each higher and closer to the next, until at .45 the tube ends and there is nothing but sky."""
    x = blank(2.4); put(x, boom(r, 1.4, 50, 3.2, .6, 1, 1, 0, .6) * decay(1.4, .75, .001)[:, None], 0, 1); put(x, crack(r, .5), 0, -2); put(x, slam(r, .8), .004, -6); z = saw(curve([(0, 160), (.4, 1150)], .42, "exp")) * curve([(0, 1), (.4, .5), (.42, 0)], .42); put(x, pan(low(drive(z, 2), 3800, 1)), 0, -17)
    v = 2.35; e = curve([(0, .15), (.16, .3), (.40, .85), (.47, 1), (.75, .75), (1.4, .35), (v, 0)], v, "smooth"); w = shape(noise(v, r, -2.5), lambda f, t: peak(f, np.interp(t, (0, .4, .5, 1.6), (200, 900, 620, 380)), 1.1) + .30 * peak(f, np.interp(t, (0, .42, .55, 1.6), (900, 4200, 2600, 1300)), .7), 1024) * (e * (1 + .3 * drift(v, 20, r)))[:, None]; put(x, width(norm(w), 1.4), 0, -3)
    dips = np.ones(len(x))
    for i, t in enumerate((.158, .208, .25, .292, .317, .35, .375, .40)): d = .075 - .004 * i; dips *= 1 - .75 * np.exp(-.5 * ((time(2.4) - t + .017 - .001 * i) / (.012 - .0008 * i)) ** 2)
    x = (x * dips[:, None]).astype(np.float32)
    for i, t in enumerate((.158, .208, .25, .292, .317, .35, .375, .40)): d = .075 - .004 * i; w = .5 * (-1) ** i; s = shape(rub(d, r, -1), lambda f, u: peak(f, (700 + 230 * i) * 2 ** (.5 - 1.4 * u / d), .35), 512) * (np.interp(time(d), (0, .006, d), (0, 1, 0)) ** 1.3)[:, None]; put(x, pan(norm(s), w), t - .003, 4); put(x, pan(thud(r, 170 * 1.1 ** i, .035, .1), w * .6), t, 2); put(x, pan(knock(r, metal(r, 420 * 1.1 ** i, .09, 14, .6, .4, .1), 2, .003), w), t, -2)
    y = drive(norm(squeeze(norm(x), -12, 3, .004, .12)), 1.8); y = fade(shaft(fade(y[:n(.47)], 0, .04), .3), .0012); z = blank(2.4); put(z, y); u = norm(x)[n(.43):]; put(z, fade(drive(u, 1.8), .04), .43, 0); return close_(z, 2.2, .65)
