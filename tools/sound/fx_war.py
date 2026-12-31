"""The films of war: the call of the fleet, the Iron Rain, the battle in space, the boarding of a ship, the speech over the loudspeakers.

Everything here is built the way it would happen: sand, stones, sparks, shots and rivets are single small sounds that are strewn over time by the thousand; steel is a plate with tones of its own, and whatever strikes it, tears it or burns it sounds through these tones; what flies past is moved through the air as physics has it. What happens in space is heard through the hull of one's own ship.
The war_ sounds lie over each other many times a second. Each has its own range: hit and shell the ground, flak and bolt the middle, pop and gun the lower middle without any depth, ping and shield tones, ship and beam the deep.
"""
from book import sound
from tones import *

# ---------------------------------------------------------------- places

def end(x, seconds, hold=.45):
    """The last echo is drawn out to nothing, so that a sound is never longer than it must be. hold: from which part of it on."""
    x = fade(x[:n(seconds)], .001); t = np.arange(len(x)) / SR / seconds; return (x * (np.cos(np.pi / 2 * ((t - hold) / (1 - hold)).clip(0, 1)) ** 2)[:, None]).astype(np.float32)
def place(x, ir, wet, cut=170): x = stereo(x); y = signal.oaconvolve(high(x, cut), ir, axes=0) * wet; y[:len(x)] += x; return y.astype(np.float32)      # a room that keeps the deep tones out of its echo, or every blow would turn to mud
def near(x, wet=.12): return place(x, room(.7, .7, .3, .008, "near"), wet)                   # the ground before the camera
def field(x, wet=.22): return place(x, room(2.2, .8, .95, .045, "field"), wet, 220)          # a burning plain before a city
def corridor(x, wet=.3): return place(x, room(.95, .3, .2, .005, "corridor"), wet, 120)      # a passage of steel, three meters wide
def bridge(x, wet=.3): return place(x, room(2.3, .5, .55, .02, "bridge"), wet, 120)          # the bridge of a warship, large and quiet
def deck(x, wet=.4): return place(x, room(3.2, .6, .7, .03, "deck"), wet, 140)               # an engine room as high as a church
@functools.lru_cache(32)
def plate(seed, a=70, b=1200, count=50, t60=.9, slope=-.3):
    """A piece of steel as a recording of one tap: many tones that fit no scale, and the low ones ring longest."""
    r = rng("plate", seed); x = struck([(q, t60 * (a / q) ** .45 * r.uniform(.5, 1.2), (q / a) ** slope * r.uniform(.3, 1)) for q in a * (b / a) ** r.random(count)], t60 * 1.3, r, .0004, .9); return x / np.sqrt(np.sum(x ** 2) / 2)
def inside(x, top=900, ring_=.25, keep=.4):
    """How a blow out in space is heard: only through the hull of one's own ship, which is low, and rings with it. keep: a little of the middle, so that small loudspeakers have something to play."""
    y = low(x, top, 1) + keep * band(x, top, top * 4, 1); return place(place(y, plate("hull", 120, 2400, 220, .42, .1), ring_, 180), room(1.3, .75, .3, .006, "hull"), .13, 180)

# ---------------------------------------------------------------- very many small things

def beats(r, seconds, rate, loose=.1):
    """Moments that keep a beat, but not exactly. rate: times a second, a number or a curve. loose 1 and more is pure chance."""
    t = np.linspace(0, seconds, 3000); q = curve(rate, t) if isinstance(rate, list) else np.full(3000, float(rate)); p = np.concatenate([[0], np.cumsum((q[1:] + q[:-1]) / 2 * np.diff(t))])
    k = np.cumsum(r.exponential(1, int(p[-1] * 1.4) + 30) if loose >= 1 else np.maximum(.08, 1 + loose * r.standard_normal(int(p[-1] * 1.3) + 5))) - (0 if loose >= 1 else 1); return np.interp(k[(k >= 0) & (k < p[-1])], p, t)
def strew(r, seconds, times, kinds, spread=18.0, wide=.9, follow=None, mid=0.0):
    """Lays many sounds over a stretch of time, each time another of the kinds, another loudness, another side. spread: dB between the loudest and the softest, and the soft ones are more. follow: a curve in dB over all of it. mid: where they gather, from left to right."""
    m = n(seconds); times = np.asarray(times, float); times = times[times < seconds - .001]; i = (times * SR).astype(int); which = r.integers(len(kinds), size=len(i)); g = db(-spread * r.random(len(i)) ** .5 + (curve(follow, times) if follow else 0)); s = (np.clip(mid + r.uniform(-wide, wide, len(i)), -1, 1) + 1) * np.pi / 4; out = blank(seconds)
    for k, kind in enumerate(kinds):
        j = which == k
        if j.any(): lane = np.zeros((m, 2), np.float32); np.add.at(lane, i[j], (np.stack([np.cos(s[j]), np.sin(s[j])], 1) * g[j][:, None] * 1.2).astype(np.float32)); out += signal.oaconvolve(lane, stereo(kind), axes=0)[:m]
    return out
def puff(r, seconds, a, b, t60, tilt=-1, attack=.0005): return band(noise(seconds, r, tilt, False), a, b) * decay(seconds, t60, attack)
def rock(r, pitch, seconds=.08):
    """A stone that strikes a stone: a few tones that are over at once."""
    x = struck([(pitch * q * r.uniform(.95, 1.05), seconds * d * r.uniform(.6, 1.2), a * r.uniform(.5, 1)) for q, d, a in ((1, 1, 1), (1.43, .8, .8), (1.97, .6, .7), (2.71, .5, .5), (3.6, .35, .4))], seconds * 1.4, r, .0003).mean(1); return norm(x + 1.2 * puff(r, len(x) / SR, pitch * .7, pitch * 5, seconds * .4)[:len(x)], -3)
def earth(r, seconds, dense=70, big=1.0):
    """What was thrown up comes down again: a spray of sand, clods, and at last single pebbles."""
    clods = [norm(low(noise(.1, r, -3, False), 420 / big * r.uniform(.7, 1.5)) * decay(.1, .08, .002), -4) for _ in range(5)]; pebbles = [rock(r, 1100 * 2 ** r.uniform(-1.2, 1.2) / big, r.uniform(.03, .08)) for _ in range(7)]; fall = [(0, dense * .5), (.15 * seconds, dense), (.45 * seconds, dense * .35), (seconds, 1.5)]
    sand = shape(noise(seconds, r, -1), lambda f, t: peak(f, 2600 - 900 * t / seconds, .9)) * (curve([(0, .3), (.12 * seconds, 1), (.5 * seconds, .25), (seconds, 0)], seconds, "smooth") * (1 + .5 * drift(seconds, 40, r)))[:, None]
    y = strew(r, seconds, beats(r, seconds, fall, 1), clods, 16) + .55 * strew(r, seconds, beats(r, seconds, fall, 1), pebbles, 24); return norm(norm(y, -3) + .16 * norm(sand, -3), -3)
def arc(r, seconds, tone=3800, rate=150, loose=.4, wide=.5):
    """Electricity that jumps over: a swarm of tiny sparks that keeps an uneven beat. rate: a number or a curve."""
    return norm(strew(r, seconds, beats(r, seconds, rate, loose), [puff(r, .008, tone * q, tone * q * 2.2, .004, 1, .0001) for q in (.5, .8, 1, 1.4, 1.9)], 20, wide), -3)

# ---------------------------------------------------------------- steel

def groan(r, seconds, pitch, seed="beam", a=90, b=1800, slip=.07, breathe=5):
    """Steel under more weight than it can bear: it sticks and slips many times a second, and the whole plate sings with it. pitch: a curve, 40 a groan, 400 a squeal."""
    x = strew(r, seconds, beats(r, seconds, pitch, slip), [puff(r, .004, 60, 5000, .003, -2, .0002) for _ in range(3)], 8, .2); y = echo(x, plate(seed, a, b, 45, .35, -.1), 1, 0, False); return fade(norm(drive(norm(y, -2), 2) * (.25 + .75 * drift(seconds, breathe, r, 0, 1))[:, None], -3), .03, min(.3, seconds * .3))
def tear(r, seconds, rate=((0, 160), (1, 520)), seed="skin", a=260, b=5200):
    """A wall of metal is torn like cloth: a run of small cracks, ever faster, with some large ones in it."""
    q = [(u * seconds, v) for u, v in rate]; x = strew(r, seconds, beats(r, seconds, q, .45), [puff(r, .006, 300, 9000, .004, -1, .0001) for _ in range(4)], 22, .6) + strew(r, seconds, beats(r, seconds, 13 / seconds ** .5, 1), [puff(r, .03, 150, 6000, .02, -2, .0003) * 3 for _ in range(3)], 14, .6)
    return norm(drive(norm(echo(x, plate(seed, a, b, 90, .22, 0), 1, .3, False), -1), 3), -3)
def clank(r, pitch=300, seconds=.6, bright=.4, heavy=.5):
    """A thick piece of metal meets another one: a dull bite, then its own few tones, soon silent."""
    x = metal(r, pitch, seconds, 16, bright, .35, .3, .0004); put(x, puff(r, .05, pitch * .8, min(pitch * 12, 15000), .02), 0, 2); put(x, norm(puff(r, min(seconds, .3), pitch * .25, pitch * .75, min(seconds, .3) * .7, -3, .001)), 0, todb(heavy)); return norm(drive(norm(x, -1), 1.6), -2)

# ---------------------------------------------------------------- blows

def thud(r, seconds=.6, pitch=62, soft=.5):
    """A great weight, and what it falls on gives in: a tone that sinks at once, and the grinding of the ground, which is most of what one hears."""
    t = time(seconds); k = seconds / .6; f = pitch * (1 + 2.1 * np.exp(-t / .02)) * (1 + .03 * drift(seconds, 12, r)); x = pan(np.sin(phase(f)) * decay(seconds, .34 * k, .0012)); g = shape(high(noise(len(t), r, -1.4), 90), lambda f, u: 1 / (1 + (f / (170 + (3000 - 2200 * soft) / (1 + u / (.02 * k)))) ** 2.2), 512) * (decay(seconds, .36 * k, .0008) * (1 + .6 * drift(seconds, 45, r)))[:, None]; return norm(drive(norm(norm(x, -4) + norm(g, -2), -1), 2.2), -2)
def smear(r, x, d): k = noise(d * 3, r, -1) * (np.linspace(0, 1, n(d * 3)) ** .5 * np.exp(-np.linspace(0, 4, n(d * 3))))[:, None]; return signal.oaconvolve(stereo(x), k / np.sqrt(np.sum(k ** 2) / 2), axes=0).astype(np.float32)      # a blow that comes back from a thousand walls has no edge any more
def blast(r, seconds, size=1.0, pitch=50, crack=1.0, fire=1.0, push=1.0, roll=.5, hot=9000, hard=2.2):
    """An explosion. First the crack, which is never one but several within some hundredths of a second; then the push of the air; then the fire, that burns brightly for a moment and cools down as it grows; and then the same blow again from everything that throws it back. size: larger is slower and deeper."""
    t = time(seconds); m = len(t); out = blank(seconds); a = np.exp(-t / (.014 * size)); b = np.exp(-t / (.08 * size))
    sub = np.sin(phase(pitch * (1 + 3.4 * a + .8 * b) * (1 + .04 * drift(seconds, 8, r)))) * decay(seconds, .5 * size + .1, .0012); air = norm(band(noise(m, r, -2), pitch * 1.3, pitch * 6), 0) * decay(seconds, .5 * size + .1, .002)[:, None]; body = norm(drive(norm(pan(sub), -2) + .7 * air, 2.8), -4) * push
    heat = shape(high(noise(m, r, -1.3), 130), lambda f, u: 1 / (1 + (f / (260 + hot / (1 + u / (.03 * size)) ** 1.15)) ** 2.2), 512) * (decay(seconds, .95 * size + .1, .0006) * (1 + .75 * drift(seconds, 42 / size ** .5, r)))[:, None]; heat = norm(heat, -1) * fire; put(out, body + heat); back = smear(r, heat + .5 * push * air, .05 + .05 * size)
    for i in range(6): d = r.uniform(.005, .016) * size ** .5; put(out, pan(puff(r, d * 4, 420 / size ** .5, max(1500, hot * 1.3), d * 3, -1, .0003), r.uniform(-.6, .6)), 0 if i == 0 else r.uniform(.004, .06) * size, 6 - 2.2 * i + todb(crack))
    for i in range(int(7 * min(1, roll * 2))): at = size * (.09 + .15 * i * r.uniform(.7, 1.3)); put(out, high(low(pan(back.mean(1), r.uniform(-.9, .9)), 1900 / (1 + i * .5), 1), 90), at, 1 - 3 * i + todb(roll))
    return fade(norm(drive(norm(out, -1), hard), -1), 0, seconds * .3)

# ---------------------------------------------------------------- what flies

def jet(r, seconds, pitch=420, whine=.4, roar=.8, grit=.3, body=190, v=None):
    """An engine that burns: gas that tears the air apart, blades that sing in it, neither of them steady. body: where the gas is loudest. v: a curve around 1, faster or slower."""
    m = n(seconds); v = np.ones(m) if v is None else np.asarray(v, float)[:m]; g = np.linspace(0, seconds, m); x = shape(noise(m, r, -3), lambda f, t: (lambda q: peak(f, body * q, 1.1) + .55 * peak(f, body * 4 * q, .9) + .25 * peak(f, body * 13 * q, .9))(np.interp(t, g, v))); x = norm(x, -3) * (1 + .4 * drift(seconds, 45, r))[:, None]
    x = x + grit * 2 * (np.maximum(x, 0) ** 2 - np.mean(np.maximum(x, 0) ** 2)); tones = sum(a * np.sin(phase(pitch * q * v * (1 + .004 * drift(seconds, 7, r)), r.random())) * (1 + .55 * drift(seconds, 60, r)) for q, a in ((1, 1), (1.34, .5), (2.02, .5), (2.71, .3), (4.05, .2))); return norm(drive(norm(x, -2) * roar + pan(tones * .3) * whine, 1.7), -3)
def pass_by(make, seconds, at, v=170.0, near_=30.0, way=1, ground=9.0):
    """Something flies past: higher while it comes, lower when it goes, loudest at the closest point, and the ground throws a second copy after it that melts into the first. make: gives the engine for so many seconds. v: meters a second, near_: meters at the closest point."""
    t = time(seconds); u = np.linspace(at - seconds * 3 - 2, at + seconds * 2 + 2, 20000); away = lambda q, h: np.sqrt(near_ ** 2 + h ** 2 + (v * (q - at)) ** 2); heard = u + (away(u, 0) - near_) / 340; e = np.interp(t, heard, u); start = e[0] - .5; x = make(float(e[-1] - start + .6)); x = x.mean(1) if x.ndim == 2 else x; out = 0
    for h, loud in ((0, 1), (ground, .55)):
        q = np.interp(t, u + (away(u, h) - near_) / 340, u); p = np.clip((q - start) * SR, 0, len(x) - 3); i = p.astype(int); w = p - i; out = out + loud * near_ / away(q, h) * (x[i] * (1 - w) + x[i + 1] * w)
    d = away(e, 0); y = shape(out, lambda f, z: 1 / (1 + (f / (15000 / (1 + np.interp(z, t, d) / (near_ * 2.5)))) ** 1.6), 1024); return pan(y, way * .92 * v * (e - at) / d)

# ---------------------------------------------------------------- people

def shout(r, seconds, melody, says, rough=.5, size=1.0, lady=False, level_=((0, 0), (.05, 1), (.7, .85), (1, 0))):
    """Somebody shouts with all the breath there is. The mouth is wide open, so the upper tones are louder than the first; the pitch bends, the throat rattles at half the pitch, and the voice breaks up at its loudest. melody, says and level_ go from 0 to 1. size: below 1 a larger body with a deeper mouth."""
    d = seconds * size; u = np.linspace(0, 1, n(d)); f = curve(list(melody), u, "smooth") / size * (1 + .014 * drift(d, 14, r) + (.006 + .022 * rough) * drift(d, 110, r)); x = voice(r, f, [(a * d, v) for a, v in says], d, lady, 1.0, .25 + .35 * rough); e = curve(list(level_), u, "smooth"); torn = np.clip(.35 + .9 * drift(d, 7, r), 0, 1) * e
    growl = 1 + rough * (.95 * np.sin(phase(f / 2, r.random())) * torn + .8 * drift(d, 130, r) * e); x = bell(shelf(high(x, 1.7 * float(np.median(f)), 1), 750, 9), 2700 * size, 5, .9); y = drive(norm(x * growl, -1), 1.6 + 3 * rough) * e; return norm(high(speed(y, size), 90), -3)
def breath(r, seconds, inward=False, close=1.0):
    """One breath inside a helmet: in, through the teeth, rising until it stops; out, from the chest, quickly begun and long in fading. The shell around the head colors both."""
    x = noise(seconds, r, -.8, False); c = np.array((1250, 2500, 4300) if inward else (620, 1500, 2900)) * r.uniform(.94, 1.06); y = shape(x, lambda f, t: sum(a * peak(f, q * (1 + (.22 if inward else -.16) * t / seconds), .3) for q, a in zip(c, (1, .6, .3))) + .5 * peak(f, 380, .35), 1024); u = time(seconds) / seconds; e = np.sin(np.pi * np.clip(u, 0, 1) ** (1.5 if inward else .55)) ** 1.3 * (1 + .25 * drift(seconds, 18, r)); return echo(pan(norm(y * e) * close), room(.16, .55, .02, .001, "helmet"), .5)
def throats(r, count, rough=(.45, .9), long=(.5, 1.2)):
    """So many people who shout, each with a voice, a pitch and a breath of his own; every fourth is a woman. No two are the same, or a crowd would sound like one man and his echo."""
    out = []
    for i in range(count): lady = i % 4 == 3; p = r.uniform(330, 460) if lady else r.uniform(155, 300); a, b = r.choice(list("aAeO"), 2); top = r.uniform(.15, .45); out.append(shout(r, r.uniform(*long), [(0, p * r.uniform(.72, .9)), (top, p * r.uniform(1.1, 1.3)), (.75, p * r.uniform(.95, 1.15)), (1, p * r.uniform(.65, .85))], [(0, "@"), (r.uniform(.15, .35), a), (1, b)], r.uniform(*rough), r.uniform(.87, 1.06), lady))
    return out

# ================================================================ shared by all films

@sound("war_hit", "film", loud=-18, takes=5)
def hit(r, k):
    """Something as heavy as a house comes down on open ground: the earth gives in, stones break, and what flew up falls back."""
    x = blank(1.4); s = (1, .85, 1.2, .9, 1.1)[k]; put(x, thud(r, .8 * s, (58, 74, 47, 66, 53)[k], (.4, .15, .7, .3, .5)[k]))
    for i in range(r.integers(4, 8)): put(x, pan(rock(r, r.uniform(260, 900) / s, r.uniform(.07, .16)), r.uniform(-.7, .7)), 0 if i == 0 else r.uniform(.004, .13), -7 - 1.6 * i)
    put(x, earth(r, 1.2, (60, 95, 45, 80, 70)[k], s), .05, (-13, -10, -14, -11, -12)[k]); return end(field(x, .2), 1.6)
@sound("war_shell", "film", loud=-17, takes=4)
def shell(r, k):
    """A shell of the big guns, close by: its whistle falls towards the listener for .16 s, then the blow, and a fountain of dirt."""
    t = time(.18); f = curve([(0, 3300), (.16, 1500), (.18, 1300)], .18, "exp") * 2 ** r.uniform(-.25, .25); w = shape(noise(.18, r, -1, False), lambda q, u: peak(q, np.interp(u, t, f), .13) + .1 * peak(q, np.interp(u, t, f) * .5, .5), 512) + .012 * np.sin(phase(f * (1 + .01 * drift(.18, 60, r)))); w = pan(norm(w) * (t / .16).clip(0, 1) ** 1.6 * (t < .163), (-.5, .5, -.25, .35)[k])
    x = blank(1.5); put(x, w, 0, -9); put(x, blast(r, 1.3, (.75, .9, .65, 1.0)[k], (62, 54, 70, 50)[k], 1.1, 1.0, .9, .45, 9500, 2.6), .16); put(x, earth(r, 1.2, (120, 90, 140, 100)[k]), .19, (-9, -11, -8, -10)[k]); return end(field(x, .16), 1.8)
@sound("war_flak", "film", loud=-21, takes=5)
def flak(r, k):
    """A shell bursts high in the sky: a dry crack, a soft thump behind it, and its splinters whistle away to all sides."""
    x = blank(.95); q = 2 ** ((k - 2) * .2); gap = (1, 2.6, .6, 1.5, 4)[k]
    for i in range(3): put(x, pan(puff(r, .06, 480 * q, (6500, 9000, 5200, 7500, 4300)[k], (.045, .03, .02)[i], -1.5, .0004), r.uniform(-.4, .4)), (0, .007, .017)[i] * gap, (0, -3 - (k == 4), -6 + 3 * (k == 1))[i])
    put(x, thud(r, .34, 118 * q, .55), .004, -7); put(x, shape(noise(.5, r, -2.5), lambda f, t: peak(f, 900 * q / (1 + t / .06), 1.1)) * decay(.5, .42, .004)[:, None], .003, -1)
    for i in range(r.integers(3, 6)): d = r.uniform(.16, .4); f = r.uniform(2300, 5200) * curve([(0, 1.25), (d, .62)], d, "exp"); g = np.linspace(0, d, len(f)); put(x, pan(shape(noise(len(f), r, 0, False), lambda h, t: peak(h, np.interp(t, g, f), .07)) * np.hanning(len(f)) ** .6 * (1 + .6 * drift(d, 45, r)), np.linspace(0, r.choice([-1, 1]) * r.uniform(.5, 1), len(f))), .03 + r.uniform(0, .22), r.uniform(-17, -9))
    return end(field(x, (.2, .15, .28, .17, .24)[k]), 1.25)
@sound("war_pop", "film", loud=-23, takes=5)
def pop(r, k):
    """A small explosion some way off: the air has taken the crack away and left a short round blow. Each is another thing that blows up: a shell, two charges in a row, something deep in the ground, ammunition that goes on cracking, and a tank whose sheet flies off."""
    p = (112, 168, 74, 138, 94)[k]; x = blank(.62); put(x, thud(r, .3, p, (.5, .7, .25, .8, .6)[k]), 0, 0); put(x, blast(r, .5, (.26, .16, .40, .18, .24)[k], p, .6, 1.3, (.35, .15, .7, .2, .3)[k], .25, (3600, 5200, 1500, 4200, 3000)[k], 1.8), 0, -1); put(x, pan(puff(r, .16, p * 2, (1600, 2600, 700, 2200, 1500)[k], (.08, .05, .16, .05, .07)[k], -1.5, .0008)), 0, -3)
    if k == 1: put(x, thud(r, .25, 205, .7), .095, -2); put(x, pan(puff(r, .12, 380, 3000, .05, -1.5, .0008), .3), .095, -5)
    if k == 3: put(x, strew(r, .45, .05 + .38 * np.sort(r.random(13)) ** 1.3, [puff(r, .04, f, 6 * f, .02, -1, .0004) for f in (420, 560, 700, 900)], 9, .5), 0, -4)
    if k == 4: put(x, low(clank(r, 290, .4, .5, .5), 2600, 1), .045, -5); put(x, low(clank(r, 410, .3, .5, .4), 2400, 1), .27, -11)
    return end(field(high(low(x, (3400, 5200, 1500, 4600, 3000)[k], 1), 75), (.13, .10, .20, .11, .14)[k]), .85)
@sound("war_bolt", "film", loud=-23, takes=5)
def bolt(r, k):
    """A rifle of the legions: no gun and no toy, but air that is split by a charge. A hard snap, a scorched note that is gone at once, the kick, and the weapon that clicks."""
    q = 2 ** ((k - 2) / 9); x = blank(.42); t = time(.2); f = (170 + 2300 * np.exp(-t / (.013, .019, .010, .024, .015)[k]) + 520 * np.exp(-t / (.06, .04, .09, .05, .075)[k])) * q; burn = shape(noise(.2, r, 0, False), lambda h, u: peak(h, np.interp(u, t, f), .3) + .3 * peak(h, np.interp(u, t, f) * 2.6, .4), 256); tone = np.tanh(3 * np.sin(phase(f * .5 * (1 + .06 * drift(.2, 260, r))) + 1.8 * np.sin(phase(f * (.77, .61, .93, .70, .84)[k]))))
    put(x, pan(drive(norm(burn) * decay(.2, (.24, .30, .20, .34, .26)[k], .0006) + (.24, .34, .16, .28, .4)[k] * tone * decay(.2, (.15, .11, .2, .13, .17)[k], .0006), 3.2)), 0, 2); put(x, puff(r, .02, 1700 * q, 11000, .010, 0, .0004), 0, 3); put(x, thud(r, .2, 150 * q, .4), .001, -3); put(x, pan(rock(r, 2100 * q, .025), .2), (.042, .058, .034, .070, .05)[k], -15); put(x, high(arc(r, .2, 4300 * q, [(0, 420), (.2, 60)], .6), 2200) * decay(.2, .2)[:, None], .006, -10); return end(near(field(x, .07), .13), .55)
@sound("war_fist", "film", loud=-21, takes=5)
def fist(r, k):
    """The pulseFist, the glove of a Gold: the air is struck by a field. A deep electric punch that bends down like a string let go, and a short bright hiss of burnt air after it."""
    q = 2 ** ((0, 2, -2, 4, -4)[k] / 12); t = time(.34); f = (47 + 210 * np.exp(-t / (.03, .044, .022, .036, .052)[k]) + 40 * np.exp(-t / .11)) * q; deep = np.tanh(2.2 * np.sin(phase(f) + (2.6, 1.7, 3.4, 2.1, 3.0)[k] * np.exp(-t / .05) * np.sin(phase(f * (1.51, 1.34, 1.77, 1.25, 1.63)[k]))) * (1 + .25 * drift(.34, 90, r))) * decay(.34, .33, .0012); wave = shape(noise(.34, r, -2), lambda h, u: peak(h, (130 + 1500 * np.exp(-u / .035)) * q, .6), 512) * decay(.34, .26, .001)[:, None]
    x = blank(.55); put(x, pan(norm(deep)), 0, -4); put(x, norm(wave), 0, -1); tail = high(arc(r, .36, 3900 * q, [(0, (700, 500, 900, 400, 620)[k]), (.1, 380), (.36, 90)], .5, .8), 2400) + .5 * shape(noise(.36, r, 0), lambda h, u: peak(h, (5200 - 6500 * u) * q, .28), 512); put(x, norm(tail) * decay(.36, .36, .012)[:, None], .010, -2); return end(near(field(x, .10), .14), .75)
@sound("war_ping", "film", loud=-28, takes=4)
def ping(r, k):
    """A bolt strikes a plate of metal: a bite, the note of the plate, a few sparks."""
    p = (640, 900, 520, 1180)[k]; x = blank(.36); put(x, metal(r, p, .34, 15, .75, .3, .4, .0002), 0, -5); put(x, puff(r, .03, 1500, 12000, .012, 0, .0001)); put(x, pan(rock(r, p * .52, .05)), 0, -4); put(x, high(arc(r, .2, 5200, [(0, 260), (.2, 30)], .8, .9), 3000) * decay(.2, .2)[:, None], .004, -13); return end(near(low(x, 11000, 1), .2), .55)
@sound("war_shield", "film", loud=-20, takes=5)
def shield(r, k):
    """Something strikes a wall of energy: it booms like a gong as large as a gate, but the wall is no metal and never holds one tone: it flutters where it was struck, its upper tones bloom only after the blow, and current runs over it in bursts and dies down."""
    p = 73.42 * 2 ** ((0, 3, 7, -2, 5)[k] / 12); s = 1.3; modes = [(p * a * r.uniform(.965, 1.035), d * r.uniform(.6, 1.2), l * r.uniform(.5, 1)) for a, d, l, m in ((1, .62, 1, 4), (1.52, .6, .7, 3), (2.04, .7, .9, 4), (2.71, .6, .8, 4), (3.6, .5, .7, 5), (4.7, .45, .55, 5)) for _ in range(m)]
    low_ = struck(modes, s, r, .0025, .4); bloom = struck([(p * a, .8 * (6 / a) ** .4, r.uniform(.3, 1)) for a in np.sort(r.uniform(5.2, 19, 34))], s, r, (.03, .05, .02, .07, .04)[k], .8)
    y = speed(np.concatenate([norm(norm(low_) + .55 * norm(bloom)), blank(.35)]), (1 + .09 * np.exp(-time(s) / .07)) * (1 + .022 * drift(s, 9, r) + .010 * drift(s, 31, r))); y = y * (1 + np.linspace(.15, .6, len(y)) * drift(len(y) / SR, (13, 9, 17, 7, 11)[k], r)[:len(y)])[:, None]; x = blank(s); put(x, y, 0, -4); put(x, thud(r, .3, p * 1.6, .7), 0, -4)
    z = arc(r, 1.1, 3400, [(0, 900), (.12, 300), (.6, 90), (1.1, 25)], .5, .95); hiss_ = shape(noise(1.1, r, -.5), lambda f, u: peak(f, 2600 - 1100 * u, .5)); put(x, norm(z * np.clip(.6 + .9 * drift(1.1, (18, 11, 26, 8, 14)[k], r), .06, 2)[:, None]) * decay(1.1, 1.3, .001)[:, None], 0, 2); put(x, norm(hiss_) * decay(1.1, .5, .004)[:, None], .002, -7); put(x, puff(r, .02, 900, 9000, .012), 0, -2); return end(field(drive(norm(x), 1.4), .2), 1.6)
@sound("war_wing", "film", loud=-20, takes=4)
def wing(r, k):
    """Three fighters sweep past close together, nearest at .9 s, from left to right. They fire as they come, from .3 to .85, and the guns stop just before they are overhead."""
    x = blank(2.0); p = (520, 610, 450, 560)[k]
    for i in range(3): put(x, pass_by(lambda s: jet(r, s, p * r.uniform(.9, 1.1), .26, 1, .6, 210), 2.0, .9 + (0, -.09, .12)[i] * r.uniform(.8, 1.2), r.uniform(165, 205), r.uniform(26, 44)), 0, -2.5 * i)
    s = beats(r, .53, 23, .13) + .3; g = [end(place(pan(puff(r, .07, 260 * q, 4200, .035, -1.5, .0005) + thud(r, .07, 170 * q, .3).mean(1) * .5), room(.7, .7, .3, .008, "near"), .1), .16) for q in (.9, 1, 1.12)]
    for at in s: put(x, pan(g[r.integers(3)].mean(1), -.75 + .75 * ((at - .3) / .55) ** 1.5), at, -4 + 6 * (at - .3) / .55 + r.uniform(-2, 1))
    return end(field(fade(x, .05), .12), 2.0, .6)
@sound("war_beam", "film", loud=-20, takes=4)
def beam(r, k):
    """A heavy gun from ship to ship. For .1 s it draws its charge, then it roars for .3 s with all the current of a ship, and at .4 its beam strikes."""
    q = 2 ** ((0, -3, 2, -5)[k] / 12); x = blank(1.1); t = time(.1); c = np.sin(phase(curve([(0, 180), (.1, 1500)], .1, "exp") * q * (1 + .03 * drift(.1, 90, r)))) * (t / .1) ** 1.5; put(x, norm(pan(c) * .4 + arc(r, .1, 3200, [(0, 200), (.1, 1100)], .4)) * (t / .1)[:, None], 0, -12); put(x, clank(r, 420, .12, .5, .2), 0, -13)
    t = time(.36); e = curve([(0, 0), (.004, 1), (.29, .8), (.31, .2), (.36, 0)], .36); f = 55 * q * (1 + .5 * np.exp(-t / .03)) * (1 + .02 * drift(.36, 30, r)); core = sum(saw(f * a, r.random()) for a in (1, 1.007, 1.502, 2.01)); wash = shape(noise(.36, r, -1), lambda h, u: peak(h, 700 * q * (1 + 1.6 * np.exp(-u / .05)), .8) + .4 * peak(h, 2600 * q, .5), 512); b = drive(norm(norm(pan(core)) * .55 + wash / np.abs(wash).max()), 4) * (1 + .4 * drift(.36, 110, r))[:, None]; put(x, bell(norm(b), 900 * q, 5, .8) * e[:, None], .1, -3)
    put(x, blast(r, .7, .7, 52 * q, .7, .8, 1.1, .4, 3500, 2.6), .4, 0); put(x, echo(puff(r, .02, 100, 4000, .015), plate("target", 110, 2600, 60, .5), 1, 0), .4, -5); return end(echo(low(x, 5200, 1), room(1.4, .8, .35, .008, "hull"), .1), 1.25, .5)
@sound("war_gun", "film", loud=-26, takes=5)
def gun(r, k):
    """A quick defence gun, somewhere on the hull one stands in: a dull knock with a short run of the mechanism after it."""
    q = (1, 1.13, .88, 1.24, .95)[k]; x = blank(.3); put(x, thud(r, .2, 128 * q, .3), 0, 0); put(x, pan(puff(r, .05, 300 * q, 1900, .03, -1, .0008)), 0, -2); put(x, thud(r, .12, 165 * q, .5), .05 + .012 * r.random(), -9); put(x, pan(rock(r, 780 * q, .03)), .085 + .01 * r.random(), -15); return end(inside(x, 1000, .22, .4), .5)
@sound("war_hull", "film", loud=-20, takes=4)
def hull(r, k):
    """A blow on a hull, heard from within: the plates take it, ring, and one of them tears."""
    q = (1, .84, 1.18, .93)[k]; x = blank(1.1); put(x, thud(r, .5, 78 * q, .35), 0, 0); put(x, echo(puff(r, .03, 90, 5000, .02, -1), plate("side" + str(k), 95 * q, 2400, 60, .8), 1, 0), 0, 4); put(x, tear(r, .5, ((0, 420 * q), (.4, 190 * q), (1, 90 * q)), "skin", 240 * q, 3800) * decay(.5, .6, .012)[:, None], (.03, .07, .02, .10)[k], -7)
    for at in beats(r, .5, 9, 1): put(x, pan(clank(r, r.uniform(500, 1300), .1, .5, .1).mean(1), r.uniform(-.8, .8)), .1 + at, r.uniform(-24, -14))
    return end(inside(x, 1700, .2, .6), 1.25)
@sound("war_ship", "film", loud=-17, takes=3)
def ship(r, k):
    """A ship blows up out in space. There is no air to carry a crack: a blow through the hull, heavy and dull and soon over, and in it steel that is torn."""
    q = (1, .85, 1.15)[k]; x = blank(1.9); put(x, blast(r, 1.7, 1.15 / q, 50 * q, .8, .9, 1.1, .35, 3000, 2.8)); put(x, blast(r, 1.2, .7, 64 * q, .5, .9, .8, .2, 2400, 2.2), (.17, .11, .24)[k], -4); put(x, tear(r, .9, ((0, 300 * q), (.3, 420 * q), (1, 120)), "skin", 200 * q, 3000) * decay(.9, 1.0, .03)[:, None], .06, -9); put(x, groan(r, 1.0, [(0, 120 * q), (1, 60 * q)], "beam"), .35, -13); put(x, strew(r, 1.4, beats(r, 1.4, [(0, 4), (.3, 22), (1.4, 2)], 1), [clank(r, r.uniform(300, 900), .16, .4, .3) for _ in range(5)], 20), .1, -12); return end(inside(x, 1300, .2, .55), 2.1)
@sound("war_ship_big", "film", loud=-14, takes=2)
def ship_big(r, k):
    """A great warship breaks in two. Its magazine goes first, the reactor half a second later and far deeper; then the keel bends, groans and gives way, and for seconds its pieces strike the hull one stands in."""
    q = (1, .88)[k]; two = (.52, .66)[k]; x = blank(4.4); put(x, blast(r, 2.4, 1.5, 46 * q, 1.0, .9, 1.0, .5, 5200, 2.6)); put(x, blast(r, 3.4, 2.6, 34 * q, .7, 1.0, 1.3, .8, 3600, 3), two, 1); t = time(3.0); put(x, pan(np.sin(phase(curve([(0, 62), (.5, 36), (3, 24)], 3.0, "exp") * q)) * decay(3.0, 2.6, .02)), two, -5)
    put(x, tear(r, 1.5, ((0, 90), (.35, 380 * q), (1, 70)), "keel", 130 * q, 2600) * np.sin(np.pi * np.linspace(0, 1, n(1.5)))[:, None] ** .6, .3, -5); put(x, groan(r, 2.6, [(0, 96 * q), (.7, 58 * q), (1.4, 74 * q), (2.6, 31 * q)], "keel", 70, 1500, .09, 4) * curve([(0, 0), (.4, 1), (1.7, .8), (2.6, 0)], 2.6, "smooth")[:, None], .9, -4)
    put(x, strew(r, 3.2, beats(r, 3.2, [(0, 3), (.5, 16), (1.6, 9), (2.6, 1.5), (3.2, 0)], 1), [clank(r, r.uniform(120, 620) * q, r.uniform(.2, .6), .35, .7) for _ in range(8)], 20), .7, -6); return end(inside(x, 1700, .2, .55), 4.6, .5)
@sound("war_chain", "film", loud=-18, takes=2)
def chain(r, k):
    """Fire runs through a hull from one end to the other: eight blasts, .11 s apart, each stronger and deeper than the one before."""
    x = blank(1.5)
    for i in range(8): put(x, pan(blast(r, .5 + .05 * i, (.28 + .07 * i) * (1, 1.2)[k], (104 - 7 * i) * (1, .82)[k], .9, .9, .9, .15, (2600 + 260 * i) * (1, .75)[k], 2.4).mean(1) * (1 + 0 * i), (-.8 + 1.5 * i / 7) * (1, -1)[k]), .11 * i, -11 + 1.55 * i); put(x, pan(clank(r, r.uniform(240, 520), .14, .4, .3).mean(1), (-.8 + 1.5 * i / 7) * (1, -1)[k]), .11 * i + .012, -18 + i)
    return end(inside(x, 1600, .12, .55), 1.6, .6)
@sound("war_dark", "film", loud=-23, takes=3)
def dark(r, k):
    """The power of a ship dies: relays let go one after another while the lights stutter, the hum of its reactor runs down and drops out of hearing, and in the middle of it the main switch falls."""
    q = (1, .8, .64)[k]; x = blank(1.3); t = time(1.25); f = 118 * q * curve([(0, 1), (.4, .86), (1.25, .16)], 1.25, "exp") * (1 + .01 * drift(1.25, 8, r)); gate = 1 - .85 * (drift(1.25, 26, r) > .25) * (t < .42); y = low(saw(f) + .7 * saw(f * 1.004, .3) + .5 * pulse(f * 2, .3), 900) * gate; y = ndimage.uniform_filter1d(y, 40) * curve([(0, .9), (.45, 1), (1.0, .5), (1.25, 0)], 1.25, "smooth"); put(x, fade(pan(drive(norm(y), 1.8)), .004), 0, -5)
    for i, at in enumerate((0, .075, .13, .22, .30)): put(x, pan(clank(r, 760 * q * r.uniform(.8, 1.25), .06, .5, .4).mean(1), r.uniform(-.6, .6)), at + r.uniform(0, .015) * (i > 0), -9 - r.uniform(0, 4))
    put(x, clank(r, 210 * q, .4, .25, 1), .46, 0); put(x, thud(r, .4, 82 * q, .6), .46, -2); put(x, shape(noise(.9, r, -2), lambda f, u: peak(f, 900 * np.exp(-u / .35) + 90, .7)) * decay(.9, .9, .02)[:, None], .46, -10); return end(inside(x, 1700, .2, .5), 1.45)
@sound("war_light", "film", loud=-21)
def light(r, k):
    """The reactor of a taken ship starts again. At .1 s its first charge goes through with a thump; it coughs, catches, and the hum climbs to its pitch while pumps come in and a turbine runs up. Then the large engines burn and swing the ship round, from left to right."""
    x = blank(3.6); s = 3.5; t = time(s); climb = curve([(0, .42), (.12, .5), (1.2, 1), (s, 1.0)], s, "smooth"); f = 36.71 * climb * (1 + .006 * drift(s, 3, r)); y = sum(a * saw(f * q * (1 + .002 * i), r.random()) * (.7 + .3 * drift(s, 5, r)) for i, (q, a) in enumerate(((1, .6), (2, 1), (2.006, .8), (3.003, .7), (4.01, .5), (6.02, .3)))); cough = np.where(t < .85, .25 + .75 * np.clip(.5 + 1.6 * drift(s, 13, r), 0, 1), 1); cough = ndimage.uniform_filter1d(cough, 900)
    y = shape(pan(y * cough), lambda h, u: 1 / (1 + (h / (90 + 900 * np.clip(u / 1.3, 0, 1) ** 1.5)) ** 2.2)) * (curve([(0, .1), (.12, .4), (1.1, 1), (2.2, .6), (s, 0)], s, "smooth") * (1 + .2 * drift(s, 11, r)))[:, None]; put(x, drive(norm(y), 1.8), 0, -6)
    put(x, clank(r, 240, .5, .3, 1), .1, -3); put(x, thud(r, .6, 56, .45), .1, 1); put(x, arc(r, .9, 2600, [(0, 520), (.9, 40)], .6, .8) * decay(.9, .9)[:, None], .11, -12); put(x, strew(r, 1.3, .22 + beats(r, 1.0, [(0, 5), (1, 13)], .15), [low(clank(r, p, .1, .4, .6), 2600, 1) for p in (300, 340, 270)], 8, .4), 0, -11)
    spin = shape(noise(s, r, -.5), lambda h, u: peak(h, 420 + 1500 * np.clip((u - .3) / 1.6, 0, 1) ** .7, .12) + .5 * peak(h, 840 + 3000 * np.clip((u - .3) / 1.6, 0, 1) ** .7, .1)) * curve([(0, 0), (.3, 0), (1.6, 1), (2.4, .7), (s, 0)], s, "smooth")[:, None]; put(x, norm(spin), 0, -17)
    v = curve([(0, .35), (.9, 1.0), (1.7, 1.12), (2.9, .9)], 2.9, "smooth"); j = jet(r, 2.9, 240, .25, 1, .5, 120, v) * curve([(0, 0), (.8, .8), (1.3, 1), (2.9, 0)], 2.9, "smooth")[:, None]; g = np.linspace(-.5, .6, len(j)); put(x, pan(j.mean(1), g) + .4 * j, .7, -1); return end(inside(x, 1700, .13, .5), 3.6, .6)
# ================================================================ the call: the fleet lies ready

@sound("call_fleet", "film", loud=-23)
def call_fleet(r, k):
    """A fleet at rest, in long lines. Nothing moves, but a dozen giant reactors turn over, each at its own slow pace, and the hull that one stands in carries them all. It opens with the picture and thins out from 3.7 s on."""
    x = blank(5.0); t = time(5.0)
    for i, p in enumerate((36.7, 36.95, 55, 55.3, 73.4, 73.1, 110.2, 146.6)): y = np.tanh(1.6 * (np.sin(phase(p * (1 + .003 * drift(5.0, .8, r)), r.random())) + .4 * np.sin(phase(p * 2.003, r.random())))) * (.55 + .45 * drift(5.0, r.uniform(.6, 1.6), r)); put(x, pan(y, r.uniform(-.8, .8)), 0, -3 * (i // 2))
    gas = shape(noise(5.0, r, -3), lambda f, u: peak(f, 150, 1.2) + .3 * peak(f, 620, .7)) * (.7 + .3 * drift(5.0, 1.3, r))[:, None]; y = norm(x) + 1.1 * norm(gas); y = y + .10 * norm(groan(r, 5.0, [(0, 52), (2.5, 47), (5, 55)], "fleet", 120, 900, .1, .9)); return norm(inside(y, 800, .2, .5)[:n(5.0)]) * curve([(0, .15), (.32, 1), (3.7, .9), (5.0, 0)], 5.0, "smooth")[:, None]
@sound("call_horn", "film", loud=-21)
def call_horn(r, k):
    """A horn calls through the fleet: a tube as long as a street, blown on D with the fifth above it. It needs a moment to speak, and from the other end of the line a second ship answers, already half lost in the dark."""
    def horn(d): t = time(d); y = .5 * brass(r, 73.42, d, 4, .2, .7, .8, True) + brass(r, 146.83, d, 6, .26, .7, .75, True) + .7 * brass(r, 220, d, 4, .34, .7, .65, True) + .3 * brass(r, 293.66, d, 3, .42, .6, .5, True); b = band(noise(d, r, -2), 160, 1800) * np.minimum(1, t / .1)[:, None] * np.clip((d - t) / .7, 0, 1)[:, None]; return norm(norm(y) * (1 + .14 * drift(d, 9, r))[:, None] + .35 * b)
    x = blank(3.4); put(x, width(speed(horn(1.9), 1 - .035 * np.exp(-time(1.9) / .09) - .03 * np.clip((time(1.9) - 1.35) / .5, 0, 1) ** 2 + .004 * drift(1.9, 6, r)), .6), 0, 0); put(x, low(pan(horn(1.7).mean(1), .6), 700, 1), 1.35, -9); return end(width(place(low(x, 2600, 1), room(5.0, .75, 1, .06, "fleet"), .42, 150), .75), 4.6, .5)
@sound("call_pass", "film", loud=-24, takes=5)
def call_pass(r, k):
    """The volunteers come in their own ships, and each brakes as soon as it is past: a racer that sings, a yacht on a smooth turbine, a shuttle, a corvette that growls, and another racer."""
    p, whine, roar, grit, body, v, near_ = ((700, .75, .8, .4, 330, 215, 24), (330, .6, .55, .05, 170, 130, 20), (235, .4, .9, .3, 125, 120, 20), (88, .5, 1, .7, 78, 105, 26), (860, .7, .85, .5, 390, 240, 26))[k]
    def make(s): return jet(r, s, p, whine, roar, grit, body, curve([(0, 1), (max(.1, s - 1.55), 1), (max(.2, s - 1.0), .72), (s, .6)], s, "smooth"))
    x = pass_by(make, 1.7, .5, v, near_); hiss_ = shape(noise(.8, r, -1), lambda f, t: peak(f, 2400 - 1700 * t, .7)) * np.sin(np.pi * np.linspace(0, 1, n(.8)) ** .6)[:, None]; put(x, pan(hiss_.mean(1), .5), .62, -20 if k != 3 else -26); return end(echo(low(fade(x, .02), 4200, 1), room(2.6, .8, .8, .03, "fleet"), .1), 1.75, .5)

# ================================================================ the Iron Rain

@sound("rain_wake", "film", loud=-22)
def rain_wake(r, k):
    """Row after row of launch tubes wakes up along the belly of the flagship: twenty-two heavy switches within half a second, each a shade higher, and the magnets they feed begin to hum and hold."""
    x = blank(1.25); t = time(1.2)
    for i in range(22): at = .5 * i / 22; put(x, pan(clank(r, 300 * 2 ** (i / 20) * r.uniform(.97, 1.03), .16, .45, .9).mean(1), -.8 + 1.6 * i / 21), at + r.uniform(0, .004), -8 + .28 * i + r.uniform(-1.5, 1)); put(x, pan(thud(r, .09, 105 + 3 * i, .5).mean(1), -.8 + 1.6 * i / 21), at, -11 + .2 * i)
    f = curve([(0, 40), (.52, 110), (1.2, 110)], 1.2, "smooth"); y = sum(a * saw(f * q * (1 + .003 * drift(1.2, 5, r)), r.random()) for q, a in ((1, 1), (1.007, .8), (2.0, .6), (2.99, .5))); y = low(y * (1 + .4 * np.sin(phase(f / 9))), 1300) * curve([(0, 0), (.5, 1), (.75, .85), (1.2, 0)], 1.2, "smooth"); put(x, pan(norm(y)), 0, -6); put(x, arc(r, 1.1, 3000, [(0, 60), (.5, 420), (1.1, 60)], .35) * curve([(0, .1), (.5, 1), (1.1, 0)], 1.1)[:, None], 0, -16); return end(inside(x, 2200, .15, .5), 1.4, .55)
def rail(r, q=1.0):
    """One capsule leaves its tube: the blow of the magnets on a drum of steel, and the short breath of the shaft."""
    x = blank(.5); put(x, thud(r, .26, 96 * q, .25)); put(x, echo(puff(r, .02, 200, 6000, .012, -1), plate("tube", 170 * q, 2600, 36, .32), 1, 0), 0, 5); put(x, pan(shape(noise(.2, r, -1, False), lambda f, u: peak(f, (420 + 1500 * np.exp(-u / .04)) * q, .5), 512) * decay(.2, .17, .002)), .004, -7); return norm(x, -2)
@sound("rain_launch", "film", loud=-18, loop=True)
def rain_launch(r, k):
    """The tubes fire: a hail of shots, like drums on steel, the next ones hard and close, the others ever farther along the hull until they are only a patter. The deck shakes under it. All of it comes through the hull, for this is space."""
    s = 8.0; near_ = [rail(r, q) for q in (.84, .92, 1, 1.07, 1.16, 1.25)]; mid = [low(rail(r, q), 1500, 1) for q in (.8, .95, 1.1, 1.3)]; far_ = [low(rail(r, q)[:n(.3)], 700) for q in (1, 1.2, 1.45)]; x = strew(r, s, beats(r, s, 7.5, .3), near_, 7, .8) + .5 * strew(r, s, beats(r, s, 17, .5), mid, 10) + .4 * strew(r, s, beats(r, s, 55, 1), far_, 14)
    x = norm(x, -1); g = shape(noise(s, r, -3), lambda f, t: peak(f, 75, .7) + .4 * peak(f, 260, .8)) * (1 + .5 * drift(s, 14, r))[:, None]; return ring(squeeze(inside(x + .35 * norm(g), 1500, .2, .5), -18, 2.5), 6, 1.8)
@sound("rain_fall", "film", loud=-16)
def rain_fall(r, k):
    """The fall beside the soldiers, heard in one's own helmet. At first almost nothing; then the air grips, from .2 s on it burns, and all grows to a scream that shakes the shell. Voices on the radio, without words. At 1.4 s the cloud swallows everything: dull, wet, rushing; at 2.1 it is over."""
    s = 2.6; t = time(s); g = lambda pts, u: np.interp(u, *np.array(pts).T); force = curve([(0, .012), (.3, .07), (.8, .38), (1.35, 1), (2.6, 1)], s, "exp"); shake = 1 + .45 * drift(s, 17, r)
    air = shape(noise(s, r, -2), lambda f, u: (lambda c: peak(f, c, 1.1) + .35 * peak(f, c * 3.4, .8))(g([(0, 170), (.8, 520), (1.4, 1250)], u)), 1024) * shake[:, None]; howl = shape(noise(s, r, 0), lambda f, u: sum(peak(f, b * g([(0, .55), (1.4, 1.5)], u) * (1 + .06 * np.sin(2 * np.pi * (w * u + b))), .035) for b, w in ((640, 2.1), (910, 3.4), (1480, 2.7))), 2048) * (.5 + .5 * drift(s, 6, r))[:, None]
    burn = norm(fire(r, s, .8)) * curve([(0, 0), (.2, .02), (.45, .5), (.9, 1), (2.6, 1)], s)[:, None]; x = (norm(air) + .5 * norm(howl) + .55 * burn * (.6 + .4 * drift(s, 9, r))[:, None]) * force[:, None]; x += .5 * force[:, None] * rumble(r, s, 80, 9, .5); x = drive(norm(x), 1.8)
    dull = low(low(x, 420), 700, 1); wet = shape(noise(s, r, -1.2), lambda f, u: peak(f, 900 - 260 * (u - 1.4), 1.0) + .5 * peak(f, 3600, .5)) * (1 + .3 * drift(s, 11, r))[:, None]; m = curve([(0, 0), (1.32, 0), (1.52, 1), (2.6, 1)], s, "smooth")[:, None]; x = x * (1 - m) + (1.5 * dull + .3 * norm(wet)) * m * curve([(0, 1), (1.7, 1), (2.12, .03), (2.4, 0), (2.6, 0)], s, "smooth")[:, None]
    for at, d, i in ((.02, .42, 1), (.56, .5, 0), (1.12, .36, 1), (1.6, .5, 0)): put(x, breath(r, d, i == 1), at, -13 if at < 1 else -9)
    for at, d, side in ((.22, .75, -.5), (.95, .5, .55)): put(x, pan(radio(stereo(shout(r, d, [(0, 150), (.3, 235), (1, 170)], [(0, "@"), (.4, "a"), (1, "e")], .4)), 420, 2900, 2.4, .25, r).mean(1), side), at, -15)
    return fade(x[:n(2.45)], .02, .2)
@sound("rain_fall_moon", "film", loud=-20)
def rain_fall_moon(r, k):
    """The same fall over a world without air. No wind and no fire: only one's own breath, fast and close, a suit that rattles, the shaking of the braking jets in the bones, and voices on the radio."""
    s = 2.6; e = curve([(0, .25), (.5, .5), (1.4, 1), (2.0, .8), (2.4, 0), (2.6, 0)], s, "smooth"); x = rumble(r, s, 85, 7, .9) * e[:, None] * .5; bits = [low(clank(r, p, .07, .5, .2), 3600, 1) for p in (640, 850, 1130, 1500, 420)]; x += .5 * norm(strew(r, s, beats(r, s, [(0, 14), (1.4, 31), (2.6, 24)], .22), bits, 14, .5)) * e[:, None]
    jets = shape(noise(s, r, -2), lambda f, t: peak(f, 300, .8) + .2 * peak(f, 1100, .5)) * (np.maximum(0, drift(s, 5, r)) ** .7 * e)[:, None]; x += .35 * norm(jets)
    for at, d, i in ((.0, .38, 1), (.42, .5, 0), (.96, .34, 1), (1.33, .48, 0), (1.85, .36, 1)): put(x, breath(r, d, i == 1), at, -3)
    for at, d, side in ((.35, .7, -.5), (1.3, .6, .5)): put(x, pan(radio(stereo(shout(r, d, [(0, 140), (.3, 205), (1, 150)], [(0, "a"), (.5, "@"), (1, "o")], .3)), 420, 2900, 2.4, .3, r).mean(1), side), at, -10)
    return fade(x, .004, .25)
@sound("rain_tear", "film", loud=-21, takes=3)
def rain_tear(r, k):
    """A heat shell has done its work and comes off: the ceramic cracks right across, breaks into plates, and the wind takes them away, fluttering, to one side."""
    q = (1, 1.22, .84)[k]; side = (-1, 1, 1)[k]; x = blank(.95); put(x, puff(r, .05, 500 * q, 9000, .03, -1, .0005), 0, 4); put(x, thud(r, .2, 135 * q, .3), .0, -5)
    put(x, strew(r, .35, np.concatenate([[.004], beats(r, .35, [(0, 90), (.12, 34), (.35, 6)], 1)]), [rock(r, r.uniform(700, 3000) * q, r.uniform(.035, .1)) for _ in range(9)], 15, .6), 0, 1)
    d = .75; f = curve([(0, 2600 * q), (d, 520 * q)], d, "exp"); g = np.linspace(0, d, len(f)); beat = phase(curve([(0, 46), (d, 17)], d)); y = shape(noise(d, r, -1, False), lambda h, u: peak(h, np.interp(u, g, f), .55) + .4 * peak(h, np.interp(u, g, f) * .35, .6), 512) * (.35 + .65 * np.abs(np.sin(beat + .8 * drift(d, 9, r)))) * curve([(0, .1), (.09, 1), (.3, .5), (d, 0)], d, "smooth"); put(x, pan(norm(y), np.linspace(.1, .95, len(f)) * side), .02, -3); return end(near(low(x, 9000, 1), .1), .95, .4)
@sound("rain_siege", "film", loud=-18, loop=True)
def rain_siege(r, k):
    """The war over a city, from the edge of it: explosions that roll over the plain, some near and most far, strings of shells, rifles like hail, two sirens far below, and a wind that the fires have made."""
    s = 14.5; far_ = [low(field(smear(r, blast(r, 1.6, 48 / p, p, .3, 1.1, .5, .9, 4200, 1.8), 5 / p), .4), 28 * p - 500, 1)[:n(2.8)] for p in np.linspace(38, 80, 13)]; near_ = [field(blast(r, 1.3, 44 / p, p, r.uniform(.6, 1.2), 1.1, r.uniform(.5, .8), .5, r.uniform(4500, 9000)), .2)[:n(2)] for p in np.linspace(50, 88, 10)]
    def string(q, c): y = blank(1.5); [put(y, low(thud(r, .09, 190 * q, .2) + pan(puff(r, .09, 400 * q, 3000, .05)), c, 1), at, r.uniform(-3, 0)) for at in beats(r, r.uniform(.5, 1.0), 11, .06)]; return norm(field(y, .35)[:n(2)], -3)
    x = strew(r, s, beats(r, s, 3.2, .7), far_, 11) + .55 * strew(r, s, beats(r, s, 1.7, .5), near_, 9) + .5 * strew(r, s, beats(r, s, 1.9, .5), [string(q, c) for q, c in ((1, 2200), (1.2, 1500), (.85, 1100), (1.1, 3000), (.95, 900))], 9)
    pops = [low(bolt(r, i)[:n(.25)], c, 1) for i, c in enumerate((3500, 2200, 1500, 2800, 1200))]; x = norm(x, -1) + .28 * norm(strew(r, s, beats(r, s, 24, 1), pops, 22)); t = time(s)
    for f0, w, a, side in ((293.7, 6.0, .10, -.5), (220.0, 4.0, .07, .6)): y = np.tanh(2 * np.sin(phase(f0 * 2 ** (.29 * np.sin(2 * np.pi * t / w))))) * (.6 + .4 * drift(s, .5, r)); x += a * norm(low(place(band(pan(y, side), 200, 1500), room(4.5, .8, 1, .08, "far town"), 1.2, 100)[:n(s)], 1100, 1))
    g = norm(wind(r, s, 130, 520, .4, .1, -3.5)); return ring(width(squeeze(x + .30 * g + .30 * rumble(r, s, 75, 2, .4), -17, 2.2), .75), 12, 2.4)
@sound("rain_guns", "film", loud=-22, loop=True)
def rain_guns(r, k):
    """Sixteen guns hammer at the sky, eleven shots a second each, in strings with short pauses. Three are near enough to feel, the others lie farther and farther away; no two keep the same beat, so that it rolls and never ticks."""
    def flash(r, q): y = blank(.2); put(y, thud(r, .16, 118 * q, .15)); put(y, pan(puff(r, .1, 320 * q, 5200, .05, -1.2, .0004)), 0, 2); put(y, clank(r, 480 * q, .1, .5, .1), .012, -12); return y
    s = 8.0; x = blank(s)
    for i in range(16):
        d = (42, 50, 64)[i] if i < 3 else r.uniform(110, 520); q = r.uniform(.82, 1.25); kind = [low(field(flash(r, q * w), .1 + d / 900)[:n(.7)], max(420, 9000 / (1 + d / 45)), 1) for w in (.97, 1, 1.04)]; t0 = -r.uniform(0, .8); hits = []
        while t0 < s: on = r.uniform(.5, 1.5); hits.append(t0 + beats(r, on, 11 * r.uniform(.94, 1.06), .05)); t0 += on + r.uniform(.12, .5)
        at = np.concatenate(hits); x += strew(r, s, at[at > 0], kind, 3, 0) @ np.array([[1 - p, 1 + p] for p in (r.uniform(-.85, .85),)] * 2, np.float32) * float(db(-9 * np.log2(1 + d / 60)))
    return ring(squeeze(norm(x, -1), -16, 2), 6, 1.8)
@sound("rain_pod", "film", loud=-14, takes=5)
def rain_pod(r, k):
    """A drop pod. For .55 s the scream of its fall comes straight at the listener, higher and louder to the end; then four tons of steel strike the ground, and the ground answers. Earth and stones come down, the hull rings, and at 1.2 s a hatch is blown open."""
    q = (1, 1.12, .9, 1.2, .95)[k]; z = (1.5, 1.15, 1.3, 1.0, 1.25)[k]; d = .55; t = time(d); f = curve([(0, 620), (d, 1250)], d, "exp") * q; e = curve([(0, .03), (.3, .2), (d - .012, 1), (d, 0)], d, "exp"); x = blank(2.7)
    fall = shape(noise(d, r, -1.4, False), lambda h, u: peak(h, np.interp(u, t, f), .22) + .7 * peak(h, np.interp(u, t, f) * 2.37, .16) + .8 * peak(h, 240 * q, .9), 512) * (1 + .5 * drift(d, 55, r)); sing = np.tanh(2 * np.sin(phase(f * (1 + .012 * drift(d, 40, r))) + .8 * np.sin(phase(f * 1.41)))) * (1 + .5 * drift(d, 60, r)); put(x, pan(drive(norm(norm(fall) + .16 * sing) * e, 1.8), r.uniform(-.35, .35)), 0, -4)
    put(x, blast(r, 2.0, z, 50 * q, 1.2, .9, 1.15, .5, 7500, 3.2), d); put(x, thud(r, .7, 72 * q, .2), d, -1); put(x, echo(puff(r, .03, 90, 6000, .02, -1), plate("pod", 105 * q, 2800, 60, .9), 1, 0), d, 1); put(x, earth(r, 1.7, 130, 1.1), d + .03, -8)
    at = d + .62 + .06 * r.random(); put(x, clank(r, 260 * q, .5, .4, .9), at, -7); put(x, puff(r, .4, 700, 7000, .3, -1, .004), at + .01, -13); put(x, clank(r, 380 * q, .3, .4, .5), at + .19, -13); return end(field(x, .17), 2.8, .55)
@sound("rain_charge", "film", loud=-20, loop=True)
def rain_charge(r, k):
    """A hundred and seventy soldiers leap across the burning ground. They shout, boots strike and throw them up again with a short jet, the fists of the Golds beat to the left and right, and from the front the rifles answer in volleys."""
    s = 10.0; leap = []
    for q in (.9, 1, 1.15, .8, 1.25): y = blank(.8); put(y, thud(r, .2, 92 * q, .4)); put(y, pan(clank(r, 520 * q, .08, .4, .3).mean(1)), .004, -10); j = shape(noise(.5, r, -1.5, False), lambda f, u: peak(f, (380 + 1500 * u) * q, .7)) * curve([(0, 0), (.05, 1), (.2, .5), (.5, 0)], .5, "smooth"); put(y, norm(j) * (1 + .4 * drift(.5, 40, r)), .05, -5); leap.append(field(y, .12)[:n(1)])
    fists = [low(fist(r, i), c, 1) for i, c in enumerate((1800, 1100, 2600, 900, 1500))]; front = [low(field(bolt(r, i)[:n(.3)], .3), c, 1)[:n(.8)] for i, c in enumerate((4200, 2800, 3500, 2000, 2400))]; x = strew(r, s, beats(r, s, 9, .6), leap, 13) + .8 * strew(r, s, beats(r, s, 11, .8), fists, 15)
    volley = np.concatenate([a + np.sort(r.exponential(.07, 9)) for a in beats(r, s, 1.6, .3)]); x = norm(x, -1) + .5 * norm(strew(r, s, volley, front, 12, .35))
    cries = [field(low(v, 2300, 1), .45)[:n(2)] for v in throats(r, 26)]; mob = crowd(r, s, "angry", 40)
    x += .5 * norm(strew(r, s, beats(r, s, 5.5, .6), [c.mean(1) for c in cries], 14)) + .22 * low(mob, 1700, 1); return ring(squeeze(x + .2 * rumble(r, s, 85, 3, .4), -17, 2.2), 8, 1.9)
@sound("rain_overload", "film", loud=-20)
def rain_overload(r, k):
    """The generators of the shield are given more than they can bear. For half a second they howl upwards, faster and faster, beating against each other, and are cut off at the top, in the moment before the blow."""
    d = .54; f = curve([(0, 98), (.3, 250), (d, 640)], d, "exp"); y = sum(saw(f * q * (1 + .012 * drift(d, 28, r)), r.random()) for q in (1, 1.019, 1.49, 2.03)); y = low(y * (1 + .5 * np.sin(phase(f / 6.5))), 3600) + .6 * band(noise(d, r, 0, False), 700, 5200) * (np.sin(phase(f / 2)) > 0); e = curve([(0, .10), (.5, 1), (.525, .6), (d, 0)], d, "smooth"); x = blank(1.0); put(x, pan(drive(norm(y), 2.2) * e)); put(x, arc(r, d, 3300, [(0, 70), (.5, 1100)], .45, .9) * e[:, None], 0, -7); put(x, norm(rumble(r, d, 95, 12, .6)) * e[:, None], 0, -5)
    put(x, clank(r, 330, .2, .5, .8), .505, -9); return end(field(fade(x, .008), .3), 1.0, .5)
@sound("rain_generator", "film", loud=-12)
def rain_generator(r, k):
    """The largest explosion of the film: the generator of the shield. A crack that takes the breath away, a second blast right behind it, all the current of a city that leaps to the ground, then a drop that goes below what one can hear, and stones for a long time."""
    x = blank(4.6); t = time(3.4); put(x, blast(r, 4.0, 2.7, 38, 1.6, 1.15, 1.2, .8, 11000, 3.6)); put(x, blast(r, 2.6, 1.6, 52, 1.3, 1.1, .9, .5, 9000, 3), .10, -2); put(x, blast(r, 3.2, 2.2, 31, .4, .9, 1.2, .6, 3000, 3), .42, -5)
    deep = np.tanh(1.8 * np.sin(phase(curve([(0, 120), (.12, 74), (.7, 44), (2.2, 23), (3.4, 18)], 3.4, "exp")))) * decay(3.4, 3.2, .004); put(x, pan(deep), .02, -5); z = arc(r, 2.0, 2400, [(0, 1500), (.25, 520), (.8, 170), (2.0, 25)], .7, 1.0) * (.4 + .6 * drift(2.0, 16, r, 0, 1))[:, None] * decay(2.0, 2.2, .001)[:, None]; put(x, drive(norm(z), 3), .03, -9)
    buzz = pan(low(pulse(np.full(n(.9), 98.) * (1 + .05 * drift(.9, 30, r)), .2) * (drift(.9, 22, r) > -.1), 2600) * decay(.9, .9, .002)); put(x, norm(buzz), .05, -13); put(x, earth(r, 3.4, 150, 1.4), .15, -11); put(x, strew(r, 3.2, beats(r, 3.2, [(0, 2), (.6, 9), (2.6, 1), (3.2, 0)], 1), [clank(r, r.uniform(150, 600), .4, .4, .6) for _ in range(6)], 18), .5, -14); return end(field(x, .2), 4.9, .5)
@sound("rain_shield_falls", "film", loud=-17)
def rain_shield_falls(r, k):
    """A dome of light as large as a city breaks. It cracks once, bursts into a cloud of glass, and for 1.25 s all of it sinks: the shards, the current and the hum that was in the air the whole time slide down together until nothing hums any more. A few last pieces."""
    d = 1.3; x = blank(3.1); t = time(d); fall = curve([(0, 1.18), (.25, 1.0), (d, .26)], d, "smooth"); shards = [glass(r, hz(m) * r.uniform(.985, 1.015), r.uniform(.3, .8), r.uniform(.1, .5)).mean(1) for m in (74, 77, 81, 84, 86, 89, 93, 98)] + [rock(r, r.uniform(1800, 5200), .07) for _ in range(4)]; cloud = strew(r, 1.6, beats(r, 1.6, [(0, 60), (.06, 420), (.5, 170), (1.6, 60)], 1), shards, 22, .95); put(x, norm(speed(cloud, fall)) * curve([(0, 1), (.4, .75), (d, 0)], len(speed(cloud, fall)) / SR, "smooth")[:, None], 0, 0)
    hum_ = sum(saw(73.42 * q * fall ** 1.6 * (1 + .006 * drift(d, 9, r)), r.random()) for q in (1, 1.008, 1.498, 2.0, 2.997)); g = np.linspace(0, d, len(hum_)); hum_ = shape(hum_, lambda f, u: 1 / (1 + (f / (2600 * np.interp(u, g, fall) ** 2.2)) ** 2.4), 1024) * curve([(0, .7), (.2, 1), (.9, .7), (d, 0)], d, "smooth") * (1 + .35 * drift(d, 21, r)); put(x, pan(drive(norm(hum_), 1.6)), 0, -4)
    wash = shape(noise(d, r, -1), lambda f, u: peak(f, 3400 * np.interp(u, g, fall) ** 2, .9)) * curve([(0, .3), (.08, 1), (d, 0)], d, "smooth")[:, None]; put(x, norm(wash), 0, -8); put(x, norm(speed(arc(r, 1.6, 3600, [(0, 800), (1.6, 60)], .7, .95), fall)) * curve([(0, 1), (d, 0)], len(speed(blank(1.6), fall)) / SR)[:, None], 0, -11); put(x, blast(r, 1.6, 1.3, 46, 1.5, .8, .9, .6, 9000, 2.4), 0, -3)
    bits = [glass(r, r.uniform(2100, 5600), .16, .2).mean(1) for _ in range(6)] + shards[8:]; put(x, strew(r, 2.0, beats(r, 2.0, [(0, 0), (.6, 34), (1.4, 9), (2.0, 1)], 1), bits, 20), .5, -13); return end(field(x, .3), 3.2, .5)
@sound("rain_second", "film", loud=-19)
def rain_second(r, k):
    """The second wave: twenty shuttles come from behind, over the head and on into the city, one pushing the other, and above them a destroyer so large that its engines are felt in the stomach. The soldiers see them and cheer."""
    x = blank(3.5)
    for at, n_, v, side in ((.55, 22, 150, -.7), (.92, 34, 135, .5), (1.15, 19, 160, .85), (1.48, 44, 130, -.4), (1.76, 21, 150, .1), (2.08, 36, 140, -.85), (2.45, 26, 150, .65)): p = pass_by(lambda s: jet(r, s, r.uniform(250, 420), .5, 1, .5, r.uniform(150, 230)), 3.5, at, v, n_).mean(1); g = np.interp(time(3.5), [at - .6, at + .8], [side, side * .15]); put(x, pan(p, g), 0, -20 * np.log10(n_ / 20) * .6)
    big = pass_by(lambda s: jet(r, s, 62, .7, 1, .6, 74), 3.5, 1.9, 70, 95).mean(1); put(x, pan(big), 0, -4); joy = crowd(r, 3.5, "cheer", 34) * curve([(0, 0), (.3, .2), (1.2, 1), (2.6, .8), (3.5, 0)], 3.5, "smooth")[:, None]; x = drive(norm(x), 1.5) * curve([(0, .12), (.5, .6), (1.2, 1), (3.5, 1)], 3.5, "smooth")[:, None]; put(x, norm(field(low(joy, 3000, 1), .4)[:n(3.5)]), 0, -5)
    for at, p, v in ((.9, 260, "e"), (1.35, 215, "a"), (1.9, 300, "A"), (2.3, 240, "e")): put(x, field(pan(low(shout(r, .8, [(0, p * .85), (.3, p * 1.25), (1, p * .9)], [(0, v), (1, "a")], .4), 2800, 1), r.uniform(-.8, .8)), .5), at, -13)
    return end(field(x, .15), 3.6, .72)
@sound("rain_flare", "film", loud=-14)
def rain_flare(r, k):
    """Lost. The shield answers: all the fire that fell on it comes back as one stroke, a gong as wide as the city, whose upper tones wake late and roar, and a wall of pressed air rolls out from it over the plain."""
    x = blank(3.8); m = 3.4; p = 36.71; low_ = struck([(p * a * r.uniform(.998, 1.002), t60, l) for a, t60, l in ((1, 4.0, .8), (1.51, 3.6, .55), (2, 3.6, 1), (2.013, 3.2, .8), (2.66, 2.8, .7), (3.17, 2.6, .7), (4.02, 2.2, .75), (4.05, 2.1, .6), (5.31, 1.8, .5), (6.5, 1.5, .45), (8.1, 1.3, .4))], m, r, .004, .5); rise = curve([(0, .12), (.22, 1), (.6, .8), (m, .1)], m, "smooth")[:, None]; bloom = struck([(p * a, r.uniform(1.0, 2.2), .3 * r.uniform(.4, 1) * (10 / a) ** .4) for a in r.uniform(9, 42, 60)], m, r, .02, .95) * rise
    put(x, drive(norm(norm(low_) + .95 * norm(bloom)), 2)); wall = shape(noise(2.2, r, -2), lambda f, u: peak(f, 110 + 900 * np.exp(-((u - .28) / .22) ** 2) + 120 * np.exp(-u), 1.1)) * (curve([(0, .1), (.26, 1), (.7, .5), (2.2, 0)], 2.2, "smooth") * (1 + .4 * drift(2.2, 20, r)))[:, None]; put(x, norm(wall), .03, 0)
    put(x, blast(r, 2.2, 2.0, 40, 1.2, .8, 1.1, .6, 6000, 3), 0, -1); z = arc(r, 2.6, 3000, [(0, 1100), (.3, 700), (1, 150), (2.6, 20)], .6, 1.0); put(x, norm(z) * decay(2.6, 2.6, .002)[:, None], .01, -11); return end(field(drive(norm(x), 1.5), .2), 4.0, .5)
@sound("rain_retreat", "film", loud=-22)
def rain_retreat(r, k):
    """Lost. The last fists fire and stop, one after another. Men call each other back, their voices break, and boots run past on both sides, over earth, in armor, without any order."""
    s = 2.2; x = blank(s); boots = []
    for q in (.9, 1, 1.12, 1.25, .8): y = blank(.3); put(y, thud(r, .16, 98 * q, .5)); put(y, pan(rock(r, 620 * q, .05)), .008, -9); put(y, low(clank(r, 900 * q, .1, .5, .2), 4500, 1), .02, -14); boots.append(y.mean(1))
    for i in range(9): t0, side = r.uniform(0, .9), r.uniform(-1, 1); put(x, strew(r, s, t0 + beats(r, 1.3, r.uniform(5.2, 6.2), .08), boots, 4, .1, [(0, -14), (t0 + .5, -2), (s, -18)], side * .9), 0, 2 - r.uniform(0, 6))
    for i, (at, d, p, v, w, side) in enumerate(((.03, .55, 250, "a", "A", -.6), (.42, .7, 205, "O", "a", .5), (.62, .5, 310, "e", "a", -.2), (.95, .75, 180, "A", "O", .8), (1.15, .6, 340, "a", "e", -.8), (1.42, .6, 230, "o", "@", .1))): y = shout(r, d, [(0, p * .85), (.2, p * 1.2), (.6, p * 1.05), (1, p * .62)], [(0, "@"), (.25, v), (1, w)], .55, r.uniform(.9, 1.05), i in (2, 4)); put(x, field(pan(low(y, 2700, 1), side), .5), at, -11 - 1.5 * (i % 3))
    for at, i, l in ((0, 1, -4), (.16, 3, -7), (.31, 0, -6), (.62, 2, -10)): put(x, field(low(fist(r, i), 1700, 1), .3), at, l)
    put(x, norm(wind(r, s, 140, 600, .5, .1)), 0, -20); return end(x, 2.4, .62)
@sound("rain_wreck", "film", loud=-16)
def rain_wreck(r, k):
    """Lost. A shuttle that came to fetch them falls out of the sky from the right, on fire. Its engine howls, chokes, catches again and chokes; the pitch falls all the time. At 1.35 s it strikes, breaks up, and burns."""
    d = 1.38; x = blank(3.4); t = time(d); v = curve([(0, 1.35), (.3, 1.2), (.75, .95), (d, .55)], d, "smooth") * (1 + .05 * drift(d, 9, r)); gate = np.ones(n(d))
    for a, b in ((.30, .37), (.55, .60), (.68, .80), (.93, .97), (1.04, 1.13)): gate[n(a):n(b)] = .12
    gate = ndimage.gaussian_filter1d(gate, 260); j = jet(r, d, 410, .95, .9, .6, 200, v) * (gate * curve([(0, .12), (.5, .4), (1.3, 1), (d, .8)], d, "smooth"))[:, None]; howl = np.tanh(2.5 * np.sin(phase(330 * v ** 1.6 * (1 + .03 * drift(d, 19, r))) + 1.1 * np.sin(phase(166 * v)))) * (.3 + .7 * gate) * curve([(0, .1), (1.3, 1), (d, .4)], d); where = curve([(0, .85), (d, .1)], d, "smooth")
    put(x, pan(norm(j.mean(1)) + .20 * howl, where), 0, -3); put(x, fire(r, d, .9) * curve([(0, .1), (d, .9)], d)[:, None], 0, -9); put(x, fade(tear(r, .25, ((0, 90), (1, 300)), "skin"), .02, .02), .62, -12)
    put(x, blast(r, 2.0, 1.6, 47, 1.2, 1, 1.1, .6, 7000, 3.2), 1.35); put(x, tear(r, .8, ((0, 420), (1, 110)), "keel", 170, 3600) * decay(.8, .9, .01)[:, None], 1.37, -7); put(x, strew(r, 1.5, beats(r, 1.5, [(0, 34), (.5, 9), (1.5, 1)], 1), [clank(r, r.uniform(200, 900), .35, .5, .5) for _ in range(7)], 18), 1.42, -7); put(x, earth(r, 1.4, 90, 1.1), 1.4, -12)
    put(x, fire(r, 2.0, .9) * curve([(0, 0), (.15, 1), (1.2, .7), (2.0, 0)], 2.0, "smooth")[:, None], 1.4, -10); return end(field(fade(x, .02), .18), 3.4, .7)

# ================================================================ the battle in space, heard through one's own hull

@sound("void_near", "film", loud=-20)
def void_near(r, k):
    """Two fleets rush at each other. Their engines are at full power when the picture opens, and then they brake: each sinks from its own height at its own moment, coughs once as the thrust turns round, and the hull shakes with it. Under them grows a cold low chord, D with Eb rubbing against it."""
    s = 3.1; x = blank(s); t = time(s)
    for i, (p, b, l, at, w) in enumerate(((330, 92, 0, .25, -.7), (430, 120, -2, .45, .6), (260, 74, 0, .7, .05), (560, 160, -5, .15, .9), (380, 105, -3, .95, -.4), (290, 84, -4, 1.2, .35))): v = curve([(0, 1.3), (at, 1.22), (at + 1.1, .55), (s, .42)], s, "smooth"); e = curve([(0, .9), (at, 1), (at + .07, .45), (at + .22, 1), (at + 1.1, .55), (s, 0)], s, "smooth"); put(x, pan(jet(r, s, p, .55, 1, .6, b, v).mean(1) * e * (1 + .3 * drift(s, 15, r)), w), 0, l)
    y = sum(a * saw(np.full(n(s), f) * (1 + .005 * drift(s, 3, r)), r.random()) * (.7 + .3 * drift(s, 2, r)) for f, a in ((36.71, .7), (73.42, 1), (77.78, .7), (110.0, .6), (146.8, .35), (155.6, .3))); y = shape(pan(y), lambda f, u: 1 / (1 + (f / (110 + 900 * np.clip(u / 2.4, 0, 1) ** 2.2)) ** 2.2)) * curve([(0, .08), (1.4, .5), (2.4, 1), (s, 0)], s, "smooth")[:, None]
    put(x, norm(y), 0, -5); put(x, norm(rumble(r, s, 70, 9, .5)) * curve([(0, 1), (1.6, .6), (s, 0)], s)[:, None], 0, -9); put(x, groan(r, 1.7, [(0, 96), (1.7, 50)], "keel", 90, 1200), .7, -16); return end(inside(fade(x, .03), 1400, .12, .5), 3.3, .75)
@sound("void_salvos", "film", loud=-18, loop=True)
def void_salvos(r, k):
    """Broadsides. A whole deck fires within half a second, from its first gun to its last, and before that has rolled away the other side answers: left, right, left. Between them the farther ships of the line. Deep and muffled, for it comes through the hull."""
    s = 10.5; guns = [blast(r, 1.1, 43 / p, p, r.uniform(.6, 1.2), 1.1, .55, .3, r.uniform(2400, 4200), 2.6) for p in np.linspace(46, 72, 10)]; far_ = [low(smear(r, blast(r, 1.2, z, p, .4, 1, .6, .6, 2200, 2), .08), 800, 1) for z, p in ((.8, 60), (1.0, 50), (.6, 72))]; x = .5 * strew(r, s, beats(r, s, 5, 1), far_, 12); t0, side = -.4, 1
    while t0 < s: d = r.uniform(.45, .8); b = np.sort(t0 + d * r.random(r.integers(6, 10))); x += strew(r, s, b[b > 0], guns, 8, .3, None, .62 * side); t0 += d + r.uniform(.05, .4); side = -side
    return ring(width(squeeze(inside(norm(x) + .22 * rumble(r, s, 70, 4, .4), 1300, .22, .5), -17, 2.4), .85), 8, 2.2)
@sound("void_wings", "film", loud=-23, takes=4)
def void_wings(r, k):
    """Two fighters pass close by in space, nearest at .5, with a short burst of fire. No air carries them: what comes through the hull is the growl of the drives and the knocking of the guns."""
    x = blank(1.4); side = (1, -1, 1, -1)[k]; p = (380, 460, 340, 520)[k]
    for i in range(2): put(x, pass_by(lambda s: jet(r, s, p * r.uniform(.92, 1.1), .5, 1, .5, 190), 1.4, .5 + .1 * i * r.uniform(.7, 1.3), 175, 20 + 8 * i, side), 0, -3 * i)
    kinds = [low(thud(r, .1, 180 * q, .2), 2200, 1) for q in (.9, 1, 1.15)]; put(x, strew(r, 1.2, (.1, .2, .06, .16)[k] + beats(r, (.32, .42, .36, .28)[k], 21, .1), kinds, 4, .25, None, -.35 * side), 0, -1); return end(inside(fade(x, .02), 1500, .22, .5), 1.5, .5)
@sound("void_bite", "film", loud=-20, takes=4)
def void_bite(r, k):
    """A leechCraft bites into a hull: four claws of steel strike one after the other within a tenth of a second and dig in, and the magnet pulls the craft down until it sits with a dull blow."""
    q = (1, .8, 1.24, .9)[k]; x = blank(1.0)
    for i in range(4): put(x, pan(clank(r, 330 * q * r.uniform(.8, 1.4), .3, .5, .8).mean(1), r.uniform(-.6, .6)), 0 if i == 0 else i * (.03, .038, .022, .033)[k] + r.uniform(0, .012), -1 - 1.5 * i)
    put(x, echo(puff(r, .02, 120, 5000, .014, -1), plate("bite", 130 * q, 2600, 50, .7), 1, 0), 0, 2); put(x, tear(r, .26, ((0, 260 * q), (1, 90)), "skin", 300 * q, 3400) * decay(.26, .3, .01)[:, None], .08, -9); d = .3; f = curve([(0, 49), (d, 98)], d, "smooth"); y = np.tanh(3 * (np.sin(phase(f)) + .6 * np.sin(phase(f * 3.0)))) * curve([(0, 0), (d * .9, 1), (d, .7)], d); put(x, pan(low(y, 1200)), .10, -10); put(x, thud(r, .45, 58 * q, .35), .37, 0); put(x, clank(r, 170 * q, .4, .3, 1), .372, -4); return end(inside(x, 2000, .15, .6), 1.15, .55)
def torch(r, seconds, tone=2600):
    """A cutting torch on thick plate: the roar of the flame that gutters, molten drops that spit, and the plate that sings a little with it."""
    x = shape(noise(seconds, r, -.5), lambda f, t: peak(f, tone, .6) + .5 * peak(f, tone * .32, .7) + .3 * peak(f, tone * 2.3, .5)) * (np.clip(.6 + .8 * drift(seconds, 21, r), .08, 1.4) * np.clip(.65 + .6 * drift(seconds, 1.7, r), .12, 1.2))[:, None]; flame = shape(noise(seconds, r, -3), lambda f, t: peak(f, 190, .8)) * np.clip(.6 + .8 * drift(seconds, 12, r), .1, 1.4)[:, None]; drops = strew(r, seconds, beats(r, seconds, 34, 1), [puff(r, .03, tone * q, tone * q * 3, .012 * v, 0, .0003) for q, v in ((.4, 2), (.7, 1), (1.1, .7), (1.6, .5))], 24)
    return norm(norm(x) + .33 * norm(flame) + .9 * norm(drops) + .2 * norm(echo(x.mean(1), plate("wall", 260, 3000, 60, .4), 1, 0, False)), -3)
@sound("void_cut", "film", loud=-25, loop=True)
def void_cut(r, k):
    """Molten steel: several cutting torches at work on thick plate, one near, two behind it; they gutter and spit, and the plate carries it."""
    s = 6.0; x = torch(r, s, 2300) + .5 * low(torch(r, s, 1700), 1800, 1) + .4 * low(torch(r, s, 3100), 2600, 1); return ring(width(squeeze(near(norm(x) + .12 * rumble(r, s, 95, 4, .3), .2)[:n(s)], -18, 2), .75), 4, 1.6)
@sound("void_flee", "film", loud=-22)
def void_flee(r, k):
    """The beaten turn and run: one engine after another flares up to full power within .3 s, and they draw away, lower, duller and smaller, until only the hull hums."""
    s = 2.7; x = blank(s)
    for i, (at, p, b) in enumerate(((0, 170, 85), (.09, 230, 110), (.2, 130, 66), (.34, 290, 140))): d = s - at; v = curve([(0, .38), (.32, 1.45), (.62, 1.38), (1.5, .9), (d, .72)], d, "smooth"); put(x, pan(jet(r, d, p, .7, 1, .6, b, v).mean(1) * curve([(0, .15), (.26, 1), (.7, .75), (d, .02)], d, "smooth"), np.linspace((-.5, .4, -.1, .7)[i], (.5, .8, .6, .9)[i], n(d))), at, -2 * i)
    x = shape(x, lambda f, t: 1 / (1 + (f / (3600 / (1 + 7 * np.clip(t - .4, 0, 9) ** 1.3) + 180)) ** 2)); return end(inside(x, 1500, .2, .5), 2.7, .4)

# ================================================================ boarding

@sound("board_fly", "film", loud=-18)
def board_fly(r, k):
    """Close behind a leechCraft: a rough little engine in a hull of loose plates. It rattles, it brakes all the way, and the pitch sinks until 2.2 s, where the craft strikes. Behind it many others of its kind."""
    s = 2.4; x = blank(s); v = curve([(0, 1.3), (.6, 1.12), (1.5, .74), (2.2, .42), (s, .4)], s, "smooth"); j = jet(r, s, 330, .75, 1, .9, 150, v); beat = 34 * v; j = j * (.55 + .45 * np.maximum(0, np.sin(phase(beat * (1 + .06 * drift(s, 16, r))))) ** .5)[:, None]; put(x, j, 0, 0); moan = np.tanh(2.2 * sum(a * np.sin(phase(84 * q * v * (1 + .01 * drift(s, 12, r)), r.random())) for q, a in ((1, 1), (2.01, .7), (3.02, .5), (4.98, .3)))); put(x, pan(moan * (1 + .4 * drift(s, 27, r))), 0, -8)
    q = [(a, 34 * b) for a, b in ((0, 1.3), (.6, 1.12), (1.5, .74), (2.2, .42), (s, .4))]; put(x, strew(r, s, beats(r, s, q, .16), [low(clank(r, p, .06, .5, .1), 5000, 1) for p in (520, 760, 1040, 1500)], 14, .5), 0, -5); others = sum(pan(jet(r, s, p, .5, 1, .4, b, v * r.uniform(.9, 1.1)).mean(1), w) for p, b, w in ((250, 110, -.8), (290, 125, .75), (210, 95, -.3), (370, 160, .4))); put(x, low(norm(others), 1100, 1), 0, -5)
    e = curve([(0, 0), (.05, .8), (.5, 1), (2.0, .75), (2.2, .55), (2.36, 0), (s, 0)], s)[:, None]; return end(inside(x * e, 2400, .2, .5), 2.6, .8)
@sound("board_bite", "film", loud=-14)
def board_bite(r, k):
    """Seven of them bite into the armor in the same instant. Claws of steel, twenty-eight of them, as one massive clamp; a thump that one feels; and then the whole hull rings like a bell that was never meant to be one. Four late ones, farther along."""
    x = blank(2.9)
    for i in range(14): put(x, pan(clank(r, 210 * r.uniform(.6, 1.9), .35, .45, .9).mean(1), r.uniform(-.8, .8)), 0 if i < 2 else r.uniform(.002, .05), -4 - .6 * i)
    put(x, thud(r, 1.0, 44, .3), 0, 2); put(x, thud(r, .5, 88, .1), .004, -2); put(x, echo(puff(r, .03, 60, 6000, .02, -1), plate("flank", 98, 2400, 60, 1.6), 1, 0), 0, 3); bell_ = struck([(73.42 * a * r.uniform(.997, 1.003), t60, l) for a, t60, l in ((1, 4.2, .6), (1.004, 4.0, .5), (1.63, 3.9, .8), (2.41, 3.6, 1), (2.423, 3.4, .8), (3.36, 3.0, .9), (3.38, 2.8, .7), (4.6, 2.6, .8), (6.02, 2.1, .7), (7.7, 1.7, .6), (9.9, 1.3, .5), (12.6, 1.0, .4))], 2.8, r, .003, .5); put(x, drive(norm(bell_), 1.8), 0, -1); put(x, tear(r, .5, ((0, 300), (.5, 170), (1, 60)), "skin", 180, 3600) * decay(.5, .6, .02)[:, None], .06, -9)
    for at, l, w in ((.045, -9, .8), (.17, -13, -.7), (.29, -15, .5), (.41, -18, -.9)): put(x, low(pan(void_bite(r, r.integers(4)).mean(1), w), 1500, 1), at, l)
    return end(inside(x, 2800, .18, .55), 3.0, .6)
@sound("board_hall", "film", loud=-30, loop=True)
def board_hall(r, k):
    """A quiet corridor of a ship: air that comes out of a grille, the hum behind the wall, and an alarm that sounds two decks away and is no more than a color of the silence."""
    s = 12.5; air = shape(noise(s, r, -2), lambda f, t: peak(f, 210, .9) + .35 * peak(f, 900, .8) + .10 * peak(f, 3400, .6)) * (.85 + .15 * drift(s, .9, r))[:, None]; h = hum(r, s, 55, (1, .7, .25, .4, .1, .2, .05, .1), .3); t = time(s); a = np.zeros(n(s))
    for i in range(7): at = i * 2.0 + .3; a += np.interp(t, [at, at + .12, at + .7, at + 1.0], [0, 1, .9, 0])
    y = low(pulse(np.full(n(s), 349.2) * (1 - .055 * (np.mod(t - .3, 2.0) > .5)), .4) * a, 1100); y = place(low(pan(y, .5), 700, 1), room(3.4, .8, .7, .05, "two decks away"), 1.0, 100)[:n(s)]; tick_ = strew(r, s, beats(r, s, 1.6, 1), [low(rock(r, p, .03), 2600, 1) for p in (900, 1300, 700)], 16, .8); return ring(width(norm(air) + .24 * pan(h) + .26 * norm(y) + .07 * corridor(tick_)[:n(s)], .8), 10, 2.4)
@sound("board_melt", "film", loud=-21)
def board_melt(r, k):
    """A ring in the wall begins to glow. Behind the plate a torch runs round and round; the hiss grows, climbs and draws nearer, metal spits, and at the end the whole piece groans in its frame. A little to the left."""
    s = 1.55; g = np.linspace(0, s, n(s)); x = shape(noise(s, r, -.6, False), lambda f, t: peak(f, 900 * 2 ** (1.35 * t / s), .5) + .5 * peak(f, 2700 * 2 ** (1.1 * t / s), .45) + .4 * peak(f, 300 * 2 ** (.6 * t / s), .6)) * (1 + .4 * drift(s, 26, r)); sing = echo(x, plate("wall", 260, 3000, 60, .4), 1, 0, False).mean(1); spit = strew(r, s, beats(r, s, [(0, 14), (s, 95)], 1), [puff(r, .03, p, p * 3, .012 * v, 0, .0003) for p, v in ((900, 2), (1700, 1), (3000, .7), (4600, .5))], 22, .3).mean(1)
    e = curve([(0, .10), (.4, .25), (1.1, .7), (1.45, 1), (1.5, .8), (s, 0)], s, "smooth"); round_ = -.3 + .32 * np.sin(2 * np.pi * 1.43 * g); y = pan((norm(x) + .45 * norm(sing) + .9 * norm(spit)) * e, round_); put(y, groan(r, .62, [(0, 62), (.4, 105), (.62, 150)], "frame", 110, 1500, .1, 9), .92, -3); put(y, norm(rumble(r, s, 90, 8, .4)) * e[:, None], 0, -9); return corridor(fade(y, .008, .04), .18)[:n(1.75)]
@sound("board_ready", "film", loud=-27)
def board_ready(r, k):
    """Seven guards raise their rifles, one after another from left to right: a boot is set, a stock comes to the shoulder, and a small cell whines up to its charge."""
    x = blank(1.5)
    for i in range(7):
        at, w, q = .13 * i + r.uniform(0, .02), -.75 + .25 * i, r.uniform(.9, 1.12); put(x, pan(thud(r, .13, 125 * q, .4).mean(1), w), at, -7); put(x, pan(rock(r, 540 * q, .04), w), at + .006, -13); put(x, pan(clank(r, 880 * q, .1, .5, .3).mean(1), w), at + .07, -8 - r.uniform(0, 3)); put(x, pan(puff(r, .07, 500, 3500, .06, -1.5, .012), w), at + .03, -18)
        t = time(.42); f = curve([(0, 620), (.3, 2300), (.42, 2400)], .42, "exp") * q; y = (np.sin(phase(f)) + .5 * np.sin(phase(f * 1.505))) * (1 + .6 * drift(.42, 70, r)) * curve([(0, 0), (.2, .7), (.32, 1), (.42, 0)], .42, "smooth"); put(x, pan(y * .3, w), at + .09, -17)
    return end(corridor(x, .3), 1.55, .72)
@sound("board_breach", "film", loud=-13)
def board_breach(r, k):
    """The wall falls in, and one stands in the same corridor. The crack, the pressure that has nowhere to go and comes back from both ends, at .2 s the plate that slams on the floor. Then the ears give up: for .4 s everything is dull and far, with a faint ring in it, and the world comes back only slowly."""
    x = blank(3.0); put(x, blast(r, 1.8, 1.25, 56, 1.7, 1.2, 1.1, .25, 11000, 3.8)); put(x, echo(puff(r, .02, 200, 9000, .012), plate("wall", 200, 3600, 60, .5), 1, 0), 0, 1)
    for i in range(5): put(x, low(pan(blast(r, .5, .5, 92, .4, 1, .5, 0, 3500, 2).mean(1), (-.8, .8)[i % 2]), 2600 / (1 + i * .4), 1), .055 * (i + 1) * r.uniform(.85, 1.15), -7 - 3 * i)
    put(x, clank(r, 150, .9, .4, 1), .20, 0); put(x, thud(r, .5, 70, .2), .20, -1); put(x, clank(r, 215, .5, .5, .6), .33, -8); put(x, strew(r, 2.2, beats(r, 2.2, [(0, 40), (.5, 14), (2.2, 2)], 1), [rock(r, r.uniform(600, 3000), .05) for _ in range(5)] + [clank(r, r.uniform(500, 1400), .2, .5, .2) for _ in range(4)], 22), .3, -9); f = fire(r, 2.4, .6) * curve([(0, 1), (2.4, .1)], 2.4)[:, None]; put(x, f, .25, -15)
    x = corridor(x, .35); s = len(x) / SR; m = curve([(0, 0), (.36, 0), (.44, 1), (.80, 1), (1.7, 0), (s, 0)], s, "smooth")[:, None]; dull = low(low(x, 210), 420, 1) * 1.15; t = time(s); ring_ = (np.sin(phase(np.full(len(x), 2349.3))) + .7 * np.sin(phase(np.full(len(x), 2361.0)))) * curve([(0, 0), (.3, 0), (.5, 1), (.95, .8), (2.2, 0), (s, 0)], s, "smooth"); x = x * (1 - m) + dull * m + .012 * float(np.abs(x).max()) * pan(ring_, 0); return end(x, 2.9, .55)
@sound("board_debris", "film", loud=-20)
def board_debris(r, k):
    """Nine torn pieces of a wall come down on a grating. Each strikes, jumps and strikes again, quicker every time, and the bars rattle under it."""
    x = blank(1.6)
    for i in range(9):
        at, w, p, l = (0, .05, .11, .16, .22, .27, .33, .39, .44)[i] + r.uniform(0, .02) * (i > 0), r.uniform(-.8, .8), r.uniform(170, 620), r.uniform(-6, 0); gap = r.uniform(.12, .2)
        for j in range(r.integers(2, 5)): c = clank(r, p * r.uniform(.96, 1.05), .3 * r.uniform(.6, 1.2), .5, .8).mean(1); put(x, pan(c, w), at, l); put(x, pan(echo(puff(r, .012, 250, 7000, .008), plate("grate", 380, 5200, 70, .2), 1, 0).mean(1), w), at, l + 1); at += gap; gap *= .62; l -= 5
    return end(corridor(x, .22), 1.5, .55)
def armored(r, pitch=95, floor="grate", heavy=1.0):
    """One boot of a man in armor: the heel, the floor under it, the plates on his legs."""
    y = blank(.4); put(y, thud(r, .16, pitch, .35), 0, -1 + todb(heavy)); put(y, rock(r, pitch * 5.2, .05), .001, -8); put(y, echo(puff(r, .012, 200, 5000, .008), plate(floor, *((330, 4200, 60, .16) if floor == "grate" else (700, 5200, 40, .05))), 1, 0)[:n(.3)], 0, -3 if floor == "grate" else -10); put(y, low(clank(r, pitch * r.uniform(8, 13), .08, .5, .1), 5000, 1), .02 + r.uniform(0, .02), -15); put(y, thud(r, .09, pitch * 1.5, .6), .055 + r.uniform(0, .02), -13); return norm(y, -2)
@sound("board_run", "film", loud=-21)
def board_run(r, k):
    """Eight people in armor run out of the smoke over a grating, one after another, a step every .19 s each. The bars ring, the plates on their shoulders beat time, and they pass from left to right."""
    s = 2.7; x = blank(s); feet = [armored(r, p).mean(1) for p in (88, 95, 102, 110, 80)]
    for i in range(8): t0 = .18 * i + r.uniform(0, .17) * (i > 0); at = beats(r, 1.5, 1 / .19 * r.uniform(.94, 1.05), .06); at = t0 + at - at[0]; at = at[at < s - .2]; heavy = 3 if i in (2, 5) else 0; put(x, strew(r, s, at, feet if not heavy else [feet[4]], 4, .06, [(0, -9), (t0 + .5, 0), (t0 + 1.5, -12), (s + 9, -40)], -.6 + 1.1 * ((i * .37) % 1)), 0, heavy); put(x, strew(r, s, at + .03, [low(clank(r, q, .06, .6, 0), 6000, 1) for q in (1400, 1900, 2600)], 10, .1, [(0, -14), (t0 + .5, -4), (s, -20)], -.6 + 1.1 * ((i * .37) % 1)), 0, -8)
    return end(corridor(x, .25), 2.8, .72)
@sound("board_cry", "film", loud=-18, takes=2)
def board_cry(r, k):
    """The first is the cry of a Gold who has waited a year for this: it climbs, breaks, and holds. The second is an Obsidian: hardly a voice any more, a roar out of a chest like a barrel."""
    if k == 0: a = shout(r, 1.0, [(0, 185), (.14, 265), (.45, 345), (.75, 330), (1, 205)], [(0, "@"), (.15, "a"), (.7, "a"), (1, "A")], .55, .97, False, ((0, 0), (.06, .8), (.4, 1), (.78, .8), (1, 0))); b = shout(r, 1.0, [(0, 180), (.14, 262), (.45, 349), (.75, 326), (1, 200)], [(0, "@"), (.15, "a"), (.7, "a"), (1, "A")], .95, .93, False, ((0, 0), (.1, .5), (.45, 1), (1, 0))); y = norm(a) + .5 * norm(b); x = pan(bell(y, 2900, 4, 1.2))
    else: a = shout(r, 1.15, [(0, 78), (.2, 112), (.5, 124), (1, 70)], [(0, "O"), (.25, "a"), (.7, "A"), (1, "O")], 1.0, .78, False, ((0, 0), (.08, .9), (.5, 1), (.8, .7), (1, 0))); b = shout(r, 1.15, [(0, 155), (.2, 226), (.5, 246), (1, 138)], [(0, "O"), (.25, "a"), (1, "A")], 1.0, .8); c = breath(r, 1.15).mean(1)[:len(a)]; b = b[:len(a)]; b = np.pad(b, (0, len(a) - len(b))); y = norm(a) + .35 * norm(b) + .22 * norm(c) + .25 * np.tanh(4 * low(norm(a), 200)); x = pan(drive(norm(y), 2.2))
    return end(corridor(x, .32), 1.5, .6)
@sound("board_bridge", "film", loud=-30, loop=True)
def board_bridge(r, k):
    """The bridge after the fight. Nothing but the hum of the ship, a few consoles that go on asking soft questions, and people who breathe."""
    s = 12.6; h = hum(r, s, 73.42, (.8, 1, .3, .35, .1, .12), .35) * (.85 + .15 * drift(s, .4, r)); air = shape(noise(s, r, -2.4), lambda f, t: peak(f, 170, 1.0) + .22 * peak(f, 1100, .8)); tones = [struck([(p, .3, 1), (p * 2.005, .16, .25), (p * 3.01, .08, .1)], .5, r, .012).mean(1) for p in (587.3, 698.5, 880, 1174.7, 440)]; asks = bridge(low(strew(r, s, beats(r, s, 2.6, .7), tones, 16, .85), 1900, 1), .8)[:n(s)]; people = blank(s)
    for i in range(5):
        at, w, pace = -r.uniform(0, 3), r.uniform(-.8, .8), r.uniform(1.25, 1.7)
        while at < s: a = breath(r, pace * .75, True).mean(1); b = breath(r, pace, False).mean(1); put(people, low(pan(a, w), 2600, 1), at, -6 - r.uniform(0, 5)); put(people, low(pan(b, w), 2000, 1), at + pace * .95, -3 - r.uniform(0, 5)); at += pace * r.uniform(2.3, 2.7)
    return ring(norm(.42 * pan(h) + .6 * norm(air) + .30 * norm(asks) + .55 * norm(bridge(people, .5)[:n(s)])), 10, 2.5)
@sound("board_steps", "film", loud=-24, takes=5)
def board_steps(r, k): """One slow step in armor on tiles, on a bridge that has fallen silent."""; return end(bridge(armored(r, (92, 80, 106, 96, 74)[k], "tile", 1.1), .16), .62, .25)

# ================================================================ the speech over the loudspeakers

def oration(r, parts, base, lady=False, size=1.0, pace=3.8):
    """Somebody who is used to being obeyed speaks: phrases that begin high and come to rest, syllables that lean on one another, with their closures, hums and hisses, and nothing in it that is a word. parts: [(from, to) ..], the phrases, in seconds, and silence between them."""
    s = parts[-1][1] + .5; says, env, pitch, hiss_ = [(0, "@")], [(0, 0)], [(0, base)], []
    for a, b in parts:
        count = max(3, int(round((b - a) * pace))); lean = [j == count - 2 or j % 3 == int(r.integers(2)) for j in range(count)]; d = np.array([(1.45 if j == count - 1 else 1.25 if lean[j] else .78) * r.uniform(.85, 1.15) for j in range(count)]); d *= (b - a) / d.sum(); top = r.uniform(1.14, 1.3); t = a; env += [(a - .015, 0)]
        for j in range(count):
            last = j == count - 1; kind = r.choice(5, p=(.24, .26, .2, .2, .1)); c = min((.07, .07, .085, .045, .02)[kind], d[j] * .4); v, w = r.choice(list("aAeoO@@iu"), 2); shut = (.30, 0, .02, .45, .5)[kind]; p = base * (top - (top - .82) * (j / (count - 1)) ** .8) * r.uniform(.97, 1.03); loud = (1 if lean[j] else .58) * (1 - .3 * j / count) * (.75 if last else 1)
            says += [(t, "m" if kind == 0 else v), (t + c, "m" if kind == 0 else ("i", "u", "@", "e")[r.integers(4)]), (t + c + .05, v), (t + d[j] * .65, v), (t + d[j] * .97, w if r.random() < .5 else "@")]; env += [(t + .004, shut * loud), (t + c * .9, shut * loud), (t + c + .04, loud), (t + d[j] * .6, loud * .8), (t + d[j] * .97, .12 * loud)]; pitch += [(t + c, p * .97), (t + c + d[j] * .28, p * (1.13 if lean[j] else 1.02)), (t + d[j] * .93, p * (.80 if last else .93))]
            if kind in (1, 2): hiss_.append((t + c * (.7 if kind == 1 else .1), .02 if kind == 1 else c, kind, loud))
            t += d[j]
        env += [(b + .03, 0)]
    f = lambda q: curve([(a * size, b) for a, b in sorted(q)] + [(s * size + 9, q[-1][1])], s * size, "smooth"); x = voice(r, f(pitch) / size * (1 + .008 * drift(s * size, 45, r)), [(a * size, v) for a, v in says], s * size, lady, .38, .13) * f(env); x = speed(x, size)
    for at, d, kind, l in hiss_: y = (band(noise(d + .01, r, 0, False), 3000, 8000) * np.hanning(n(d + .01)) * .45 if kind == 2 else puff(r, d + .01, 700, 4500, d, -1, .001) * .8) * l; i = n(at); e = min(len(x), i + len(y)); x[i:e] += y[:max(0, e - i)] * .5
    x = x * (1 + .16 * drift(len(x) / SR, 70, r)[:len(x)] + .10 * drift(len(x) / SR, 9, r)[:len(x)])
    for a, _ in parts[1:]: d = .27; y = shape(noise(d, r, -.5, False), lambda q, u: peak(q, 1350, .22) + .6 * peak(q, 2650, .2) + .3 * peak(q, 4100, .2), 1024) * np.sin(np.pi * np.linspace(0, 1, n(d)) ** 1.4) ** 1.2; i = n(a - .31); x[i:i + len(y)] += norm(y) * .045 * float(np.abs(x).max())
    return norm(shelf(bell(high(x, 80), 260, 2, .9), 1300, 6), -3)
@functools.lru_cache(2)
def leader(lady):
    """The whole speech, once as a man and once as a woman: the first part is given on the bridge, and the second comes out of the loudspeakers below decks, by the same voice."""
    return oration(rng("the leader", lady), [(.06, 1.55), (1.95, 3.45), (3.85, 5.0), (5.4, 7.15), (7.6, 9.1)] if not lady else [(.05, 1.3), (1.62, 3.45), (3.85, 5.45), (5.8, 7.0), (7.4, 9.15)], 178 if lady else 92, lady, 1.0 if lady else .92, 4.1 if lady else 3.7)
def on_bridge(r, lady): x = pan(squeeze(fade(leader(lady)[:n(3.72)], 0, .05), -16, 2.2)); x = bridge(x, .2); return end(x, 4.2, .84)
def on_deck(r, lady):
    """Tin: a horn that knows only the middle of a voice, its membrane rattling along, and then the engine room that throws every phrase back."""
    y = leader(lady)[n(3.80):n(9.35)]; h = band(y, 480, 3100, 3); h = bell(bell(drive(norm(h), 3.4, .25), 1150, 9, 2.2), 2300, 6, 2.5); buzz = band(np.abs(norm(h)) ** 1.5 * np.sign(h), 1800, 5200) * .5; h = high(norm(h) + buzz, 420, 3) + .012 * band(noise(len(h), r, -1, False), 300, 3600); return end(place(low(pan(h, -.12), 4200, 2), room(3.2, .6, .7, .03, "deck"), .34, 260), 6.2, .87)
@sound("speak_man", "film", loud=-21)
def speak_man(r, k): """A leader stands on the bridge and speaks to the crews of the enemy: deep, calm, without haste. One hears that it is a promise, and no word of it."""; return on_bridge(r, False)
@sound("speak_woman", "film", loud=-21)
def speak_woman(r, k): """The same, a woman."""; return on_bridge(r, True)
@sound("speak_man_far", "film", loud=-23)
def speak_man_far(r, k): """The speech goes on, out of a loudspeaker of tin on the wall of an engine room."""; return on_deck(r, False)
@sound("speak_woman_far", "film", loud=-23)
def speak_woman_far(r, k): """The same, a woman."""; return on_deck(r, True)
@sound("speak_wave", "film", loud=-30, loop=True)
def speak_wave(r, k):
    """The broadcast that runs out over the ships: a soft carrier with a pulse every third of a second, each one a ring that widens and is gone. The way is long, so the carrier trembles, now one of its tones fades and now another, and static lies over it."""
    s = 6.0; t = time(s); u = np.mod(t, 1 / 3) * 3; e = (.10 + .90 * np.minimum(1, u / .12) * np.exp(-3.0 * u)); far_ = lambda: np.clip(.62 + .75 * drift(s, 2.6, r), .06, 1.3)
    tone = sum(a * pan(np.sin(phase(np.full(n(s), f) * (1 + .004 * drift(s, 5, r)), r.random()) + 1.5 * drift(s, 28, r) + .5 * drift(s, 90, r)) * far_(), w) for f, a, w in ((293.66, .8, -.3), (295.6, .7, .3), (440.0, .6, .5), (442.2, .4, -.5), (587.33, .5, -.2), (881.0, .28, .4), (1174.7, .16, -.4), (1468, .08, .2)))
    air = shape(noise(s, r, -1), lambda f, q: peak(f, 700 + 1500 * np.mod(q, 1 / 3) * 3, .4), 1024) * e[:, None]; st = (crackle(r, s, 26, 2300, .0015) + .3 * band(noise(s, r, -1), 900, 3800)) * np.clip(.5 + .7 * drift(s, 3, r), .1, 1.2)[:, None]
    return ring(width(low(norm(tone * e[:, None]), 2400, 1) + .42 * norm(air) + .20 * norm(st), .8), 4, 1.6667)
@sound("speak_deck", "film", loud=-25, loop=True)
def speak_deck(r, k):
    """The engine deck, where the crews stand and listen: two large engines that turn over at their own pace, pumps, steam that escapes somewhere, water that drips from pipes, and a buzzer that beats faintly with the red lamp, ten times in the loop."""
    b = 1.0472; s = 10 * b + 2.6; t = time(s); e = jet(r, s, 118, .35, 1, .3, 88) + .5 * low(jet(r, s, 171, .4, .8, .3, 140), 900, 1); pump = strew(r, s, beats(r, s, 3.1, .05), [low(thud(r, .2, p, .6), 700, 1) for p in (74, 78, 71)], 3, .15, None, -.4) + .7 * strew(r, s, beats(r, s, 2.3, .06), [low(clank(r, p, .2, .3, .8), 1500, 1) for p in (310, 330)], 4, .15, None, .5); steam = shape(noise(s, r, -.5), lambda f, u: peak(f, 2900, .7)) * (.25 + np.maximum(0, drift(s, 1.7, r)) ** 1.5)[:, None]
    drops = []
    for p in (1350, 1750, 980, 2200): d = time(.09); drops.append(np.sin(phase(p * (1 + 2.2 * d))) * np.exp(-d / .016) * np.minimum(1, d / .0015))
    lamp = 1.6 * low(pulse(np.full(n(s), 116.5), .3) + .5 * pulse(np.full(n(s), 233.4), .4), 900) * np.interp(np.mod(t, b), [0, .03, .30, .42, b], [0, 1, .8, 0, 0]); x = norm(e) + .5 * norm(pump) + .28 * norm(steam) + .34 * norm(strew(r, s, beats(r, s, 3.4, 1), drops, 18)) + .09 * pan(norm(lamp), .45); return ring(deck(x, .3)[:n(s)], 10 * b, 2 * b)
@sound("speak_rise", "film", loud=-16)
def speak_rise(r, k):
    """One fist goes up, and one voice; and .2 s later the whole deck answers. Hundreds shout, fists fall on pipes, boots stamp on the grating, and it grows until the end."""
    s = 3.3; x = blank(s); put(x, deck(pan(shout(r, .62, [(0, 190), (.2, 300), (.6, 320), (1, 230)], [(0, "e"), (.3, "a"), (1, "a")], .5, 1.0), -.15), .3), .05, -5); pool = throats(r, 32, (.4, .8), (.5, 1.3))
    at = np.concatenate([.25 + r.gamma(2, .045, 26), .45 + beats(r, 2.3, 34, 1)]); hall = strew(r, s, at, [low(v, 3400, 1) for v in pool], 18, .95) + .8 * norm(crowd(r, s, "cheer", 40)) * curve([(0, 0), (.24, 0), (.42, 1), (2.4, .8), (s, 0)], s, "smooth")[:, None] * .5; put(x, norm(hall), 0, 0)
    pipes = [echo(clank(r, p, .4, .5, .8), plate("pipe" + str(i), 210 + 23 * i, 4200, 90, .34, .1), .4)[:n(.7)] for i, p in enumerate((262, 318, 287, 391, 345, 233))]; put(x, strew(r, s, np.concatenate([.42 + beats(r, 2.2, 9, .7)]), pipes, 12), 0, -4); put(x, strew(r, s, np.concatenate([.5 + beats(r, 2.2, 15, .8)]), [armored(r, p) for p in (74, 82, 90, 98)], 10), 0, -5); return end(deck(drive(norm(x), 1.6), .3), 3.7, .68)
@sound("speak_silence", "film", loud=-23)
def speak_silence(r, k):
    """Nobody rises. A foot is drawn over the floor; at .5 s an officer barks one short order; and from 1.1 s on one hammer begins again, then a second, then others, without any beat."""
    x = blank(3.2); d = .34; y = shape(noise(d, r, -1.5, False), lambda f, t: peak(f, 900 + 700 * t / d, .8)) * np.hanning(n(d)) ** .8 * (1 + .6 * drift(d, 38, r)); put(x, pan(norm(y), .35), .03, -13); put(x, pan(thud(r, .14, 104, .6).mean(1), .4), .36, -14)
    for at, dd, p in ((.5, .17, 215), (.69, .26, 250)): put(x, pan(shout(r, dd, [(0, p), (.25, p * 1.18), (1, p * .8)], [(0, "a"), (1, "@")], .45, 1.0, False, ((0, 0), (.08, 1), (.7, .9), (1, 0))), -.3), at, -4)
    for at, i, w, l in ((1.1, 0, -.6, -3), (1.62, 0, -.6, -5), (1.80, 1, .7, -8), (2.13, 0, -.6, -4), (2.26, 2, .2, -10), (2.33, 1, .7, -7), (2.63, 0, -.6, -6), (2.72, 3, -.1, -12), (2.79, 2, .2, -9), (2.86, 1, .7, -8)): h = echo(clank(r, (300, 395, 345, 460)[i] * r.uniform(.93, 1.07), .45, r.uniform(.45, .7), .9), plate("anvil" + str(i), 330, 5200, 60, .3, .1), .45 + .3 * r.random()); put(x, pan(h.mean(1), w), at + r.uniform(0, .015) * (at > 1.1), l + r.uniform(-1, 1))
    return end(deck(x, .42), 4.0, .68)
