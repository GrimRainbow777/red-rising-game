"""An order is planned. Dry and close, on the table of the player: the deed itself is only hinted at, and it is heard later, larger, on the map. What belongs to one place shares one room: the mines, the decks of the fleet, the halls of marble."""
import functools
from book import sound
from tones import *

TABLE = dict(t60=.4, dark=.6, size=.1, before=.002, seed="table"); SHAFT = dict(t60=1.5, dark=.6, size=.45, before=.012, seed="shaft"); DECK = dict(t60=1.3, dark=.4, size=.4, before=.008, seed="deck"); HALL = dict(t60=1.9, dark=.3, size=.6, before=.014, seed="marble"); YARD = dict(t60=.7, dark=.7, size=.5, before=.01, seed="yard")
D2, A2, D3, F3, A3, C4, D4, F4, A4, C5, D5, F5, A5, D6 = (float(hz(m)) for m in (38, 45, 50, 53, 57, 60, 62, 65, 69, 72, 74, 77, 81, 86))

@functools.lru_cache(16)
def _place(p): return high(room(**dict(p)), 150)   # without the lowest tones, or every blow would drag a cloud behind it
def into(x, place, wet, long, hold=.5):
    """Puts a sound into its place, and lets it die away by itself until it is silent after long seconds. hold: from which part of the time on."""
    y = echo(x, _place(tuple(place.items())), wet); y = np.pad(y, ((0, max(0, n(long) - len(y))), (0, 0)))[:n(long)]; t = time(long)[:len(y)]; a = long * hold; return fade(y * (10 ** (-3.1 * np.clip((t - a) / (long - a), 0, 1) ** 1.5))[:, None], 0, .03)
def track(points, seconds, bend="exp"):
    """A line through points that can be asked at any time, for the filters of shape()."""
    g = np.linspace(0, seconds, 400); y = curve(points, g, bend); return lambda t: np.interp(t, g, y)

# ---------------------------------------------------------------- what the orders are made of

def burst(r, a, b, t60, tilt=-1, attack=.0004): s = t60 * 1.3 + .01; return norm(band(noise(s, r, tilt), a, b) * decay(s, t60, attack)[:, None], -3)
def thump(r, pitch, t60=.25, drop=.8, dirt=1.6):
    """The deep part of a blow. Its overtones are there for small speakers."""
    s = t60 * 1.3; f = pitch * (1 + drop * np.exp(-time(s) / .018)); x = sum(a * np.sin(phase(f * q)) * decay(s, t60 * d, .002) for q, a, d in ((1, 1, 1), (1.93, .4, .6), (3.11, .24, .42), (4.7, .12, .3))); return norm(pan(drive(x, dirt)), -2)
def hit(r, modes, seconds=.4, soft=.0004, rough=.6, spread=.35):
    """A thing that is struck by something uneven: the tones of struck(), set off by grains of noise and not by one clean blow, so that they sound of matter."""
    m = n(soft * 6 + .003); e = np.exp(-np.arange(m) / SR / soft) * (1 + rough * 2.5 * r.standard_normal(m)); e = np.concatenate([e, np.zeros(n(.002))]); k = n(r.uniform(.002, .0045)); e[k:] += .35 * e[:-k]; return norm(signal.oaconvolve(struck(modes, seconds, r, .0002, spread), e[:, None], axes=0)[:n(seconds)], -2)
def matter(r, pitch, ratios, t60, die=.6, tilt=.5): return [(pitch * q * r.uniform(.975, 1.025), t60 * q ** -die, q ** -tilt * r.uniform(.5, 1)) for q in ratios]
def stone(r, size=1.0, grit=.5):
    """A block that falls on stone. 1 is as large as a man, .2 as a fist."""
    x = blank(.35 + .5 * size); put(x, hit(r, matter(r, 205 / size ** .6, (1, 1.38, 1.83, 2.41, 3.05, 3.9, 5.1, 6.6, 8.7), .15 * size ** .4), .35, .0006, .9)); put(x, burst(r, 240, 5200 / size ** .3, .085 * size ** .4, -3), 0, -4)
    if size > .3: put(x, thump(r, 60 / size ** .35, .3 * size ** .5), 0, -7)
    if grit: put(x, crumbs(r, .25 + .4 * size, 60), .015, todb(grit) - 9)
    return norm(x, -2)
def wood(r, pitch=150, heavy=.5):
    """Boards and boxes: short, hollow, with air in them."""
    x = blank(.4); put(x, hit(r, matter(r, pitch, (1, 1.29, 1.74, 2.35, 3.1, 4.2, 5.7, 7.6), .15, .75, .45), .35, .0007, .7)); put(x, burst(r, 500, 4200, .035, -2), 0, -8); put(x, thump(r, pitch * .55, .13, .3), 0, -14 + 7 * heavy); return norm(x, -2)
def clank(r, pitch=320, seconds=.5, heavy=.5, bright=.35, dull=.45):
    """Iron that falls into iron: the bite, the body, and a ring that is soon damped."""
    x = blank(seconds + .15); put(x, metal(r, pitch, seconds, 20, bright, dull, .4)); put(x, hit(r, matter(r, pitch * 2.3, (1, 1.27, 1.71, 2.2, 2.9, 3.8), .09, .5, .4), .2, .0003, .9), 0, -5); put(x, burst(r, 1400, 7500, .022), 0, -6); put(x, thump(r, 40 + pitch * .13, .12 + .2 * heavy), 0, -18 + 11 * heavy); return norm(x, -2)
def latch(r, pitch=1500, gap=.013):
    """Something small and exact: two parts of a lock that pass each other."""
    x = blank(.14)
    for at, v, q in ((0, 0, 1), (gap, -3, .81)): put(x, hit(r, matter(r, pitch * q, (1, 1.62, 2.31, 3.4, 4.9), .045, .4, .5), .1, .0002, .8), at, v); put(x, burst(r, 1800, 8000, .008), at, v - 7)
    return norm(x, -2)
def steam(r, seconds, tone=2800, to=1500, attack=.02, hold=.25, grain=.35, tilt=-1.2):
    """Gas under pressure. Its tone sinks as the pressure does, and it is never even."""
    t = time(seconds); c = track([(0, tone * .7), (attack + .02, tone), (seconds, to)], seconds); y = shape(noise(seconds, r, tilt), lambda f, u: peak(f, c(u), .6) + .4 * peak(f, c(u) * 2.2, .5) + .3 * peak(f, c(u) * .33, .6), 1024); e = np.minimum(1, t / attack) ** .8 * np.where(t < hold * seconds, 1, 10 ** (-2.4 * np.clip((t - hold * seconds) / (seconds * (1 - hold)), 0, 1) ** 1.2)); return norm(y * (e * (1 - grain * drift(seconds, 38, r, 0, 1)) * drift(seconds, 7, r, .75, 1))[:, None], -3)
def boot(r, heavy=.5, armor=.3):
    """One step: the heel, the sole a moment later, grit below it, and the plates of the armor."""
    x = blank(.45); v = r.uniform(.92, 1.08); put(x, hit(r, matter(r, 172 * v, (1, 1.52, 2.1, 3.0, 4.3, 6.2), .06, .5, .4), .2, .0009, 1.1), 0, -3); put(x, burst(r, 120, 900, .06, -2.5, .0008), 0, -2); put(x, thump(r, 74 * v, .14 + .1 * heavy), 0, -17 + 8 * heavy); put(x, burst(r, 900, 5200, .05, -1.2), 0, -1); at = r.uniform(.05, .075)
    put(x, hit(r, matter(r, 240 * v, (1, 1.6, 2.3, 3.4), .06, .6, .5), .15, .0015, 1), at, -8); put(x, burst(r, 900, 5200, .09, -1.5, .02), at - .02, -7)
    if armor: put(x, metal(r, r.uniform(620, 980), .16, 10, .4, .5, .4, .0015), r.uniform(.004, .02), todb(armor) - 8); put(x, metal(r, r.uniform(1300, 1900), .09, 7, .4, .5, .4, .001), at + r.uniform(0, .03), todb(armor) - 13)
    return norm(x, -2)
def rank(r, men=16, loose=.016, heavy=.5, armor=.3, deep=14):
    """Many boots in one step. loose: how far apart they come, in seconds. The first is on time."""
    pool = [boot(r, heavy, armor) for _ in range(6)]; out = blank(.75); late = np.abs(r.normal(0, loose, men)); late -= late.min()
    for i in range(men): d = 0 if i == 0 else r.uniform(0, 1); b = speed(pool[i % 6], r.uniform(.86, 1.16)); put(out, pan(low(b, 11000 / (1 + 2.5 * d), 1), r.uniform(-.85, .85) * (.4 + .6 * d)), late[i] + .012 * d, -deep * d)
    return norm(squeeze(norm(out, -2), -12, 2.5), -2)
def links(r, seconds, count=40, pitch=1100, drag=.4, clump=.5):
    """A chain that is dragged or runs: links fall in clumps, none like the other, over a scraping ground."""
    pool = [hit(r, matter(r, pitch * r.uniform(.7, 1.5), (1, 1.41, 2.13, 2.9, 4.1, 5.8), r.uniform(.05, .13), .4, .35), .2, .00025, .7, 0) for _ in range(9)]; out = blank(seconds + .25); rate = drift(seconds, 9, r, 0, 1) ** (1 + 3 * clump) + .06; at = np.sort(np.interp(r.random(count), np.cumsum(rate) / rate.sum(), np.linspace(0, seconds, len(rate))))
    for a in at: put(out, pan(speed(pool[r.integers(9)], r.uniform(.8, 1.25)), r.uniform(-.5, .5)), a, r.uniform(-14, 0))
    s = shape(noise(seconds, r, -2), lambda f, t: peak(f, pitch * .7, .8) + .5 * peak(f, pitch * 2.4, .5), 1024) * (rate / rate.max())[:, None]; put(out, norm(s, -3), 0, todb(max(drag, 1e-3)) - 4); return norm(out, -2)
def creak(r, seconds, pace, pitch=420, ratios=(1, 1.43, 2.2, 3.1, 4.6), rings=.035, jitter=.12):
    """Something large that turns or slides under a load: it sticks and slips, many small jerks a second, and each jerk shakes the body. pace: points (time, jerks a second); above 200 it is a squeal, below 60 a groan."""
    f = track(pace, seconds); x = np.zeros(n(seconds)); at = 0.0
    while at < seconds - .002: x[n(at)] = r.uniform(.35, 1) * r.choice([1, 1, 1, .3]); at += 1 / float(f(at)) * max(.3, 1 + jitter * r.standard_normal())
    e = np.minimum(1, time(seconds) / .02) * np.minimum(1, (seconds - time(seconds)) / (seconds * .3)); y = signal.oaconvolve((x * e * drift(seconds, 12, r, .4, 1))[:, None], struck(matter(r, pitch, ratios, rings, .3, .35), .2, r, .0003, .3), axes=0)[:len(x)]; return norm(y + .1 * band(noise(len(x), r, -1), pitch, pitch * 6) * (np.abs(y).max() * e)[:, None], -3)
def crumbs(r, seconds, dense=50, tone=1500, fall=True): return norm(low(rubble(r, seconds, dense, tone, fall), 4200, 2), -3)
def coin(r, pitch=2900, seconds=.4, soft=.4): return norm(low(hit(r, [(pitch * q * d, seconds * k, a) for q, k, a in ((1, 1, 1), (1.73, .5, .35), (2.33, .7, .6), (3.91, .35, .3), (4.11, .3, .25)) for d in (1, r.uniform(1.002, 1.007))], seconds, .00015, .4), 13000 - 7000 * soft, 1), -2)
def purse(r, seconds, tones, step):
    """Coins that are counted down on one another, one tone for each."""
    out = blank(seconds + .5); at = 0
    for i, p in enumerate(tones): put(out, pan(coin(r, p, r.uniform(.22, .34)), r.uniform(-.35, .35)), at, r.uniform(-3, 0)); put(out, coin(r, p * r.uniform(.72, .8), .09), at + r.uniform(.018, .03), -9); put(out, burst(r, 500, 2600, .018, -2), at, -9); at += step * r.uniform(.85, 1.15)
    return norm(out, -2)
def spool(r, seconds, pitch, v, thrust=.5, air=.5):
    """The engines of a ship that wake up: gas and reactor, and the turbines as air that whistles, not as a naked tone. v: how fast they turn, one value for each sample."""
    g = np.linspace(0, seconds, 200); c = np.interp(g, time(seconds), v); at = lambda t: np.interp(t, g, c); w = shape(noise(seconds, r, -1), lambda f, t: peak(f, 1150 * at(t), .035) + .7 * peak(f, 1610 * at(t), .03) + .35 * peak(f, 2290 * at(t), .05) + .12 * peak(f, 1700 * at(t), .7), 2048); return norm(engine(r, seconds, pitch, thrust, .25, v) + norm(w, -3) * air * (1 - .4 * drift(seconds, 17, r, 0, 1))[:, None], -3)
def paper(r, seconds, stiff=.5):
    """A leaf that is moved: a soft rush, and in it many small snaps of fibres."""
    out = norm(shape(noise(seconds, r, -.8), lambda f, t: peak(f, 1900 + 900 * stiff, .8), 512) * (np.hanning(n(seconds)) ** .7 * drift(seconds, 28, r, .1, 1))[:, None], -9)
    for _ in range(int(150 * seconds)): u = r.beta(1.6, 1.6); d = r.uniform(.002, .008); out = put(out, pan(burst(r, r.uniform(900, 2200), r.uniform(3500, 8000), d, -.5).mean(1), r.uniform(-.3, .3)), u * seconds, r.uniform(-22, -5))
    return norm(out, -3)
def razor(r, slide=.16, rings=.7, pitch=1900):
    """A razor goes stiff: its links run into one another, faster and higher, snap, and the blade sings thinly."""
    out = blank(slide + rings + .1); c = track([(0, 1500), (slide * .8, 4600), (slide, 5200)], slide); s = shape(noise(slide, r, -.5), lambda f, t: peak(f, c(t), .22) + .8 * peak(f, c(t) * 1.52, .1) + .5 * peak(f, c(t) * .57, .15) + .1 * peak(f, 3000, 1.2), 512) * (np.linspace(.3, 1, n(slide)) * (1 - .6 * drift(slide, 90, r, 0, 1)))[:, None]; put(out, norm(s, -3), 0, -6); count = int(120 * slide)
    for i in range(count): u = ((i + r.random()) / count) ** .7; put(out, pan(hit(r, matter(r, 1500 + 2100 * u, (1, 1.47, 2.2, 3.1), .03, .4, .3), .06, .0002, .8), .5 * u - .3), slide * u, -13 + 5 * u)
    put(out, burst(r, 1700, 9000, .014, 0), slide, -2); put(out, hit(r, matter(r, 640, (1, 1.6, 2.4, 3.7), .06, .5, .4), .15, .0003, .8), slide, -4); put(out, metal(r, pitch, rings, 14, .55, .1, .6, .0004), slide, -7); put(out, metal(r, pitch * 1.007, rings, 5, .5, .1, .6, .02), slide, -12); return norm(out, -2)
def mouth(r, seconds, forms, env, tilt=-1, wide=.17, frame=1024):
    """Air through a mouth or a throat. forms: lines of pitch for the hollows, each with its level."""
    lines = [(track(p, seconds), a) for p, a in forms]; return norm(shape(noise(seconds, r, tilt, False), lambda f, t: sum(a * peak(f, c(t), wide * (1 + .3 * i)) for i, (c, a) in enumerate(lines)) + .035 * peak(f, 2600, 1.4), frame) * env * (1 - .3 * drift(seconds, 40, r, 0, 1)), -3)
def breath(r, seconds, out=True, dark=1.0):
    """One breath. In: it narrows and stops. Out: it opens at once and runs dry."""
    u = time(seconds) / seconds; e = np.minimum(1, u / .12) ** 1.4 * (1 - u) ** 1.5 if out else np.minimum(1, u / .55) ** 1.6 * np.clip((1 - u) / .14, 0, 1) ** .8; k = 1 / dark
    return mouth(r, seconds, [([(0, 620 * k), (seconds, 430 * k)], .9), ([(0, 1500 * k), (seconds, 1050 * k)], 1), ([(0, 2700 * k), (seconds, 2300 * k)], .45)] if out else [([(0, 700 * k), (seconds, 980 * k)], .6), ([(0, 1700 * k), (seconds, 2250 * k)], 1), ([(0, 3000 * k), (seconds, 3700 * k)], .5)], e, -1.5, .22)
def whisper(r, seconds, pace=6.5):
    """Somebody whispers: breath in a mouth that moves from vowel to vowel, small hisses and stops between, and no word."""
    t, marks, env, hisses = 0.0, [], [(0, .3)], []
    while t < seconds - .05:
        d = min(r.uniform(.7, 1.35) / pace, seconds - t); v = VOWELS[r.choice(list("aei@oOu"))]; marks += [(t + d * .25, v), (t + d * .65, v)]; a = r.uniform(.45, 1); env += [(t + .001, .05), (t + d * .22, a), (t + d * .6, a * .7), (t + d * .9, .04)]
        if r.random() < .7: hisses.append((t + d * .8, r.uniform(.035, .085), r.uniform(2600, 5200)))
        t += d
    x = mouth(r, seconds, [([(a, v[0] * 1.35) for a, v in marks], .45), ([(a, v[1] * 1.08) for a, v in marks], 1), ([(a, v[2] * 1.05) for a, v in marks], .8), ([(0, 3600), (seconds, 3500)], .35)], curve(sorted(env) + [(seconds, 0)], seconds), 0, .13); out = np.pad(x, (0, n(.12)))
    for a, d, f in [(0.0, .045, 4200)] + hisses: s = norm(band(noise(d, r, 0, False), f, f * 2.1) * np.hanning(n(d)) ** .6, -12); i = n(a); s = s[:max(0, len(out) - i)]; out[i:i + len(s)] += s
    return norm(low(out, 7500, 1), -3)
def horns(r, f, seconds, men=4, attack=.03, release=.15, loud=.8, wide=.6):
    """Brass as people play it: each one comes in a little early or late, a little sharp or flat, with lungs of his own, and only begins to sway when the note has stood for a while."""
    t = time(seconds); out = blank(seconds + .06)
    for i in range(men): sway = .0035 * r.uniform(.5, 1.4) * np.clip((t - .22) / .4, 0, 1) * np.sin(2 * np.pi * (r.uniform(4.7, 5.8) * t + r.random())); b = brass(r, f * (1 + r.normal(0, .0022) + sway - r.uniform(.005, .03) * np.exp(-t / .03)), seconds, 1, attack * r.uniform(.7, 1.5), release * r.uniform(.8, 1.3), loud * r.uniform(.8, 1.12))[:, 0]; put(out, pan(b * (1 - .18 * drift(seconds, 6, r, 0, 1)), wide * (2 * i / max(1, men - 1) - 1), False), 0 if i == 0 else r.uniform(.002, .02), r.uniform(-3, 0))
    put(out, norm(band(noise(.05, r, -1), 300, 3600) * decay(.05, .05, .006)[:, None], -3), 0, -20); return norm(out, -3)
def cough(r, pitch=125, hard=1.0):
    """The throat bursts open (a hard, wide puff of .05 s), the chest pushes the rest of the air through it, wet and uneven, and only at the end the voice sounds, low and broken."""
    s = .46; t = time(s); wet = 1 + .9 * norm(band(noise(s, r, 0, False), 18, 85), 0); air = 10 ** (-3 * t / .085) + (.26 * hard + .04) * np.minimum(1, t / .05) * 10 ** (-3 * np.maximum(t - .07, 0) / .2); air = air * np.minimum(1, t / .0015)
    a = mouth(r, s, [([(0, 480), (.04, 820), (.2, 700), (s, 520)], .9), ([(0, 1250), (.04, 1650), (.2, 1380), (s, 1150)], 1), ([(0, 2500), (.04, 2900), (s, 2450)], .6), ([(0, 4100), (s, 3500)], .3)], air * wet, -1, .26, 256)
    v = voice(r, pitch * curve([(0, 1.35), (.1, 1.2), (.25, 1.0), (s, .72)], s, "smooth") * (1 + .05 * drift(s, 45, r)), [(0, "a"), (.2, "@"), (s, "@")], s, False, .7, .8) * wet * curve([(0, .25), (.04, .3), (.1, 1), (.17, .6), (.27, 0), (s, 0)], s, "smooth"); y = norm(a, -2); p = burst(r, 180, 2600, .04, -1.8, .001).mean(1); y[:len(p)] += p * .8 * hard; return norm(drive(norm(y + norm(v, -3) * .38, -1), 1.7), -3)
def drill(r, seconds, spin, load=.5, teeth=12):
    """A clawDrill: a motor under load, claws that tear at the rock in turn, and chips that fly. spin: the pitch of its motor, one value for each sample."""
    f = spin * (1 + .02 * drift(seconds, 11, r)); p = phase(f / teeth); claw = (.5 + .5 * np.sin(p + 1.3 * np.sin(p * .5))) ** 2.5 * drift(seconds, 14, r, .5, 1) + .08; motor = saw(f, .1) * .6 + saw(f * 1.507, .4) * .35 + saw(f * 2.013, .7) * .25; motor = bell(bell(low(motor, 3800), 780, 7, 1.5), 1900, 6, 2) * (.45 + .55 * claw); motor = norm(motor, -3); g = np.linspace(0, seconds, 300); c = np.interp(g, time(seconds), f)
    rock = shape(noise(seconds, r, -2), lambda q, t: peak(q, 5 * np.interp(t, g, c), .9) + .6 * peak(q, 620, .8) + .35 * peak(q, 3600, .6), 1024) * (.12 + .88 * claw)[:, None]; return norm(pan(norm(motor, -3)) * (1 - .5 * load) + norm(rock, -3) * (.35 + .8 * load), -2)
def sick(seconds, sink=.94):
    """The low bed of the three cruel means, always the same: close tones that rub against each other and sink, like nausea."""
    r = rng("fx_orders", "sick"); t = time(seconds); bend = curve([(0, 1.02), (seconds * .5, 1), (seconds, sink)], seconds, "smooth"); x = sum(a * saw(f * bend * (1 + .006 * drift(seconds, 2.5, r)), r.random()) for f, a in ((D2, 1), (D2 * 1.0595, .8), (D2 * 1.414, .4), (D2 * 2.03, .45), (D2 * 2.13, .3))); c = track([(0, 160), (seconds * .55, 460), (seconds, 150)], seconds); x = shape(x, lambda f, u: 1 / (1 + (f / c(u)) ** 3)); y = pan(norm(x, -3)) + .5 * norm(rumble(r, seconds, 95, 3, .3), -3); return norm(y * (np.minimum(1, t / .3) ** 1.2 * np.clip((seconds - t) / (seconds * .4), 0, 1))[:, None], -3)

# ---------------------------------------------------------------- the Colors

@sound("ord_favor", "ui", loud=-26)
def favor(r, k):
    """Favor for a Color: two small warm bells, and a few people who murmur that they are content."""
    x = blank(1.1); put(x, low(bell_tone(r, D5, .9, 1), 6500), 0, -5); put(x, low(bell_tone(r, A5, .7, 1), 7000), .085, -8); put(x, hit(r, matter(r, 900, (1, 1.7, 2.6), .03), .1), 0, -16)
    m = blank(1.1)
    for i in range(20):   # some say yes with a closed mouth, some half open, and three of them simply talk
        lady = i % 3 == 2; d = r.uniform(.2, .5); p = r.uniform(92, 150) * (1.7 if lady else 1)
        if i % 7 == 6: v = talk(r, .6, lady, .1, 5.5)
        else: v = voice(r, p * curve([(0, 1.02), (d * .3, .94), (d * .65, 1.2), (d, .98)], d, "smooth"), [(0, "m"), (d * .35, "m"), (d * .6, r.choice(list("@OAe"))), (d, r.choice(list("m@")))], d, lady, r.uniform(.05, .3), .35) * np.hanning(n(d)) ** .8 * (1 - .6 * np.exp(-.5 * ((time(d) / d - .42) / .06) ** 2))
        q = r.random(); put(m, pan(low(v, 2600 - 1500 * q, 1), r.uniform(-.85, .85), False), r.uniform(.08, .42), -2 - 11 * q)
    put(x, norm(echo(m, room(**HALL), .35)[:len(x)], -3), .04, -8)
    return into(x, HALL, .16, .95, .4)
@sound("ord_relief", "ui", loud=-26)
def relief(r, k):
    """Food for the hungry: two crates and a sack are set down, and a warm chord lies under them."""
    x = blank(1.2); put(x, wood(r, 128, .9)); put(x, wood(r, 171, .5), .2, -3); put(x, burst(r, 250, 2600, .16, -3, .012), .37, -7); put(x, thump(r, 92, .12, .3), .375, -9); put(x, crumbs(r, .3, 50, 2100), .21, -22)
    for f, v in ((F3 / 2, -11), (F3, -10), (A3, -11), (C4, -12), (F4, -16)): put(x, strings(r, f, 1.1, 7, .16, .6, .22), .07, v)
    return into(x, TABLE, .25, 1.05, .45)
@sound("ord_threat", "ui", loud=-25)
def threat(r, k):
    """Intimidate: one hard step with an iron heel on marble, and a cold low note that stays."""
    x = blank(.9); put(x, boot(r, 1, .25)); put(x, stone(r, .35, 0), 0, -7); put(x, hit(r, matter(r, 1150, (1, 1.5, 2.3, 3.3), .05, .4, .4), .15, .0002, .7), 0, -10); s = strings(r, D2, .85, 5, .1, .4, .3, .001); put(x, high(s, 95), .04, -10); put(x, strings(r, D2 * 2.004, .85, 4, .12, .4, .2, 0), .04, -9); put(x, strings(r, D2 * 4.24, .8, 3, .3, .3, .1, 0), .05, -18); return into(x, HALL, .2, .85, .45)
@sound("ord_crackdown", "ui", loud=-24)
def crackdown(r, k):
    """Visors snap shut one behind the other, then a row of shields strikes the ground as one."""
    x = blank(1.3)
    for i, at in enumerate((0, .043, .071, .118, .15)): put(x, pan(latch(r, r.uniform(900, 1250), .009), (-.5, .3, -.1, .6, .1)[i]), at, 2 - i); put(x, metal(r, r.uniform(520, 760), .16, 14, .5, .45, .3), at + .003, -1 - i)
    for i in range(13): at = .45 + (0 if i == 0 else abs(r.normal(0, .011))); put(x, pan(clank(r, r.uniform(260, 480), .3, .3, .4, .5), r.uniform(-.9, .9)), at, -9 - 6 * r.random())
    put(x, stone(r, .8, .4), .45, -1); return into(x, YARD, .35, 1.15, .55)

# ---------------------------------------------------------------- the mines

def lever(r, x, at, level=0.0):
    """One notch of the great lever: the pawl jumps, the iron falls into the next tooth, and the long bar shivers."""
    put(x, latch(r, 1050, .01), at, level - 4); put(x, clank(r, 265, .5, .6, .4, .4), at + .022, level); put(x, metal(r, 143, .55, 12, .3, .2, .4, .002), at + .024, level - 7); return x
@sound("ord_quota_mild", "ui", loud=-27)
def quota_mild(r, k):
    """The quota is lowered: the lever is let go, falls back, and steam sighs out of the machine."""
    x = blank(1.2); put(x, latch(r, 900, .016), 0, -2); put(x, burst(r, 300, 2200, .1, -2, .02), .01, -11); put(x, clank(r, 215, .4, .6, .2, .5), .13, -1); put(x, wood(r, 210, .3), .132, -7); put(x, steam(r, .95, 2300, 620, .06, .12, .3, -2.2), .1, -4); put(x, high(norm(rumble(r, .8, 110, 5, .4)), 60) * np.linspace(1, 0, n(.8))[:, None], .12, -17); return into(x, SHAFT, .16, 1.05, .4)
@sound("ord_quota_even", "ui", loud=-27)
def quota_even(r, k): """The lever by one notch."""; x = blank(.8); lever(r, x, 0); put(x, norm(rumble(r, .5, 120, 6, .5)) * np.linspace(1, 0, n(.5))[:, None] ** 1.5, .03, -13); return into(x, SHAFT, .14, .68, .35)
@sound("ord_quota_hard", "ui", loud=-25)
def quota_hard(r, k):
    """Two notches, the second one harder, and far below a drill wakes and begins to scream."""
    x = blank(1.4); lever(r, x, 0, -3); lever(r, x, .17); d = 1.05; spin = curve([(0, 60), (.35, 170), (.8, 330), (d, 350)], d, "smooth"); y = drill(r, d, spin, .3, 9); put(y, creak(r, .86, [(0, 210), (.3, 480), (.66, 830), (.86, 700)], 1180, (1, 1.43, 1.97, 2.8), .012, .05) * np.linspace(0, 1, n(.86))[:, None] ** 1.5, .16, 8); y = y * curve([(0, 0), (.25, .5), (.75, 1), (d, .75)], d, "smooth")[:, None]; y = echo(low(y, 4500, 1), room(**SHAFT), .5, .7); put(x, norm(y, -3), .24, -3); return into(x, SHAFT, .1, 1.3, .68)
@sound("ord_plague", "ui", loud=-25)
def plague(r, k):
    """A sickness is let into the mines: somebody coughs twice in a gallery, something dark breathes out."""
    x = blank(1.6); put(x, pan(cough(r, 128), -.2)); put(x, pan(cough(r, 118, .5), -.12), .27, -5); y = into(x, SHAFT, .3, 1.5, .6); put(y, stereo(breath(r, .85, True, 1.7)), .5, -8); put(y, sick(1.45), 0, -11); return into(y, TABLE, .05, 1.45, .6)
@sound("ord_vipers", "ui", loud=-25)
def vipers(r, k):
    """Pit vipers: a hiss close by, and the dry rattle of a tail that grows faster."""
    x = blank(1.5); d = 1.15; e = curve([(0, .55), (.05, 1), (.2, .7), (.42, .12), (.7, .16), (.8, .4), (d, 0)], d, "smooth"); c = track([(0, 3600), (.15, 5200), (.5, 3900), (.65, 5600), (d, 3300)], d); h = shape(noise(d, r, 0, False), lambda f, t: peak(f, c(t), .45) + .35 * peak(f, c(t) * .42, .35) + .25 * peak(f, 8800, .4), 1024) * e * drift(d, 30, r, .6, 1); put(x, pan(h / np.abs(h).max(), curve([(0, -.35), (d, .3)], d)), 0, -5)
    at, i = .13, 0
    while at < 1.05: u = (at - .13) / .92; g = np.sin(np.pi * min(1, u * 1.05)) ** .6; put(x, pan(hit(r, matter(r, r.uniform(1900, 2700), (1, 1.37, 1.9, 2.8), .016, .3, .2), .03, .0002, 1.2), .35 + r.uniform(-.1, .1)), at, float(todb(max(g, .03))) + 4 + r.uniform(-4, 0)); at += (.026 - .009 * np.sin(np.pi * u)) * r.uniform(.85, 1.15); i += 1
    y = into(x, SHAFT, .12, 1.35, .6); put(y, sick(1.35), 0, -10); return into(y, TABLE, .05, 1.35, .6)
@sound("ord_gas", "ui", loud=-25)
def gas(r, k):
    """The wheel of a valve is turned in three jerks, each with a squeal of iron, and with each more gas runs into the shaft."""
    x = blank(1.6); put(x, clank(r, 330, .3, .5, .35, .5)); put(x, latch(r, 700, .02), .03, -6)
    for i, at in enumerate((.02, .17, .33)): d = (.1, .11, .14)[i]; put(x, creak(r, d, [(0, 240), (d * .4, 430 + 60 * i), (d, 330)], 900, rings=.02, jitter=.05), at, -5 - i); put(x, clank(r, 420, .12, .2, .3, .6), at + d, -11)
    d = 1.4; flow = curve([(0, 0), (.05, .28), (.15, .24), (.22, .6), (.32, .52), (.42, 1), (.8, .85), (d, .5)], d, "smooth"); c = track([(0, 1900), (.17, 2300), (.24, 3300), (.34, 3100), (.45, 5000), (d, 2700)], d); g = shape(noise(d, r, -1), lambda f, t: peak(f, c(t), .55) + .35 * peak(f, c(t) * .3, .5) + .3 * peak(f, 640, .5), 1024) * (flow * (1 - .4 * drift(d, 33, r, 0, 1)) * drift(d, 6, r, .7, 1))[:, None]; put(x, norm(g, -3), .02, -2); y = into(x, SHAFT, .2, 1.45, .6); put(y, sick(1.45), 0, -9); return into(y, TABLE, .05, 1.45, .6)

# ---------------------------------------------------------------- the legions

@sound("ord_recruit", "ui", loud=-25)
def recruit(r, k):
    """Boots run up and fall into line, each rank closer together than the one before, and at the last one a single drum."""
    x = blank(1.3)
    for at, men, loose, v in ((0, 6, .02, -3), (.155, 8, .017, -3), (.3, 11, .012, -1), (.45, 20, .005, 4)): put(x, rank(r, men, loose, .5, .35), at, v)
    put(x, drum(r, 104, .8, .65, .3, 1, .6), .452, -4); return into(x, YARD, .22, 1.1, .5)
def throat(r, seconds, pitch=D2):
    """Men who sing from the throat, an octave below their own voice, while the hollow of the mouth moves over it."""
    out = blank(seconds)
    for i in range(5): p = pitch * r.uniform(.985, 1.015) * curve([(0, .94), (.2, 1), (seconds, .985)], seconds, "smooth"); marks = [(0, "O"), (seconds * .3, "o"), (seconds * .6, "u"), (seconds, "O")]; v = voice(r, p, marks, seconds, False, .8, .35) + .8 * voice(r, p / 2, marks, seconds, False, .9, .25); put(out, pan(drive(norm(v, -3), 2), -.7 + .35 * i), 0, r.uniform(-4, 0))
    return norm(out * (np.minimum(1, time(seconds) / .18) * np.clip((seconds - time(seconds)) / .35, 0, 1))[:, None], -3)
@sound("ord_obsidians", "ui", loud=-23)
def obsidians(r, k):
    """The Obsidians are called: a horn of bone, deep and rough, over icy wind, and men who chant from the throat."""
    x = blank(2.3); d = 1.15; t = time(d); g = horns(r, D2 * curve([(0, .89), (.1, 1), (.75, 1.004), (d, .93)], d, "smooth"), d, 2, .025, .5, .95, .3)[:n(d)]; g = drive(bell(bell(g, 310, 6, 1.2), 740, 4, 1.5), 1.8) * (curve([(0, .9), (.25, 1), (.5, .6), (.8, .25), (d, 0)], d, "smooth") * (1 - .25 * drift(d, 26, r, 0, 1)))[:, None]; put(x, g, 0, -3); put(x, pan(mouth(r, d, [([(0, 260), (.15, 330), (d, 280)], 1), ([(0, 800), (.15, 1000), (d, 850)], .6)], np.minimum(1, t / .03) * np.clip((d - t) / .6, 0, 1), -2)), 0, -13)
    c = throat(r, 1.35) * curve([(0, .2), (.12, 1), (.34, .75), (.42, .3), (.52, 1), (1.0, .8), (1.35, 0)], 1.35, "smooth")[:, None]; put(x, bell(high(c, 60), 480, 5, 1), .6, 0)
    w = shape(noise(2.2, r, -2.5), (lambda a, b: lambda f, u: peak(f, a(u), .5) + .5 * peak(f, b(u), .08) + .3 * peak(f, 2.3 * a(u), .5))(track([(0, 500), (.4, 1100), (.9, 620), (1.5, 1350), (2.2, 520)], 2.2), track([(0, 900), (.5, 1420), (1.0, 1050), (1.6, 1600), (2.2, 980)], 2.2)), 2048); put(x, norm(w, -3) * curve([(0, .5), (.4, 1), (.9, .55), (1.5, 1), (2.2, 0)], 2.2, "smooth")[:, None], 0, -8); return into(x, dict(t60=1.6, dark=.5, size=.9, before=.03, seed="ice"), .3, 1.95, .62)
@sound("ord_march", "ui", loud=-26)
def march(r, k):
    """Legions march on their own land: a few steps of many boots on dry ground, straps and buckles."""
    x = blank(1.5)
    for i, at in enumerate((0, .345, .695)): put(x, rank(r, 22, .017, .45, .3), at, (-1, 0, -2)[i]); put(x, links(r, .16, 7, 1500, .1, .2), at + .13, -21); put(x, burst(r, 700, 4200, .15, -1.5, .03), at + .015, -9)
    return into(x, YARD, .22, 1.2, .62)
@sound("ord_attack", "ui", loud=-23)
def attack(r, k):
    """Legions attack: the same boots, faster and heavier, armor, and a drum of war that drives them."""
    x = blank(1.9)
    for i, at in enumerate((0, .29, .58, .87)): put(x, rank(r, 22, .014, .7, .8), at, (0, -2, -1, 1)[i] - 2); put(x, links(r, .14, 9, 900, .1, .2), at + .09, -13); put(x, metal(r, r.uniform(420, 600), .2, 16, .5, .5, .8, .002), at + .012, -11)
    for at, p, v in ((0, 62, 0), (.435, 71, -7), (.58, 62, -2), (.725, 71, -6), (.87, 58, 1)): put(x, drum(r, p * 1.25, 1.0, .7, .3, 1, .5), at, v - 7)
    return into(x, YARD, .3, 1.6, .6)
@sound("ord_rain", "ui", loud=-19)
def rain_order(r, k):
    """The Iron Rain: a horn of the fleet far away, suits lock into their tubes one after another, nearer each time, a breath of nothing, and the drop."""
    x = blank(3.6); d = .95; h = sum(a * horns(r, D2 * q * curve([(0, .93), (.07, 1), (.6, 1), (d, .965)], d, "smooth"), d, w, .03, .3, 1) for q, w, a in ((2, 5, 1), (3, 4, .9), (1, 3, .28), (4, 2, .3))); h = echo(low(h, 1900, 1), room(4.2, .5, 1, .01, "fleet"), .6, .8); put(x, norm(width(h[:n(2.6)], .5), -3) * (curve([(0, 1), (.8, 1), (1.75, .6), (2.2, 0), (2.6, 0)], 2.6, "smooth"))[:, None], 0, 0)
    for i, at in enumerate((.6, .79, .97, 1.15, 1.33, 1.5)):
        near = i / 5; y = blank(.7); put(y, clank(r, 250 - 14 * i, .4, .8, .3, .4)); put(y, latch(r, 820, .012), .062, -5); put(y, steam(r, .22, 3000, 1700, .012, .2), .07, -15); put(y, stone(r, .5, 0), 0, -9); put(x, pan(low(y, 2600 + 9000 * near, 1), (-.7, .5, -.4, .65, -.2, 0)[i]), at, -1 + 5 * near)
    u = time(1.7); s = sum(a * np.sin(phase((120 * np.exp(-u / .2) + 36) * q * (1 + .01 * drift(1.7, 9, r)))) * decay(1.7, k, .004) for q, a, k in ((1, 1, 1.4), (1.52, .5, .9), (2.03, .5, .9), (3.1, .4, .7), (4.6, .3, .5))); put(x, pan(drive(s, 2.6)), 1.8, -8); put(x, boom(r, 1.7, 56, 2, .25, .5, 1.1, 0, .7), 1.8, -4); put(x, clank(r, 180, .6, .5, .3, .3), 1.8, -8)
    g = track([(0, 1900), (.12, 900), (.6, 420), (1.5, 180)], 1.5); put(x, norm(shape(noise(1.5, r, -3), lambda f, t: peak(f, g(t), .9) + .4 * peak(f, g(t) * 3, .6)) * (decay(1.5, 1.7, .01) * (1 - .4 * drift(1.5, 16, r, 0, 1)))[:, None], -3), 1.8, -2)
    return into(x, DECK, .2, 3.2, .72)

# ---------------------------------------------------------------- the works

@sound("ord_forts", "ui", loud=-25)
def forts(r, k):
    """A block of stone drops into a wall, rocks once into its bed, and dust runs down. A mallet sets it right."""
    x = blank(1.2); put(x, stone(r, 1.25, .5)); g = shape(noise(.16, r, -3), lambda f, t: peak(f, 420 + 900 * t, .8), 1024) * (np.hanning(n(.16)) * drift(.16, 60, r, .2, 1))[:, None]; put(x, norm(g, -3), .07, -13); put(x, stone(r, .5, .2), .17, -7); put(x, wood(r, 330, .5), .47, -8); put(x, stone(r, .4, .1), .472, -12)
    d = shape(noise(.7, r, -1.5), lambda f, t: peak(f, 2600 - 1500 * t, .9), 1024) * decay(.7, .8, .05)[:, None]; put(x, norm(d, -3), .04, -23); put(x, crumbs(r, .75, 45, 1900), .08, -17); return into(x, YARD, .3, 1.05, .55)
@sound("ord_mines", "ui", loud=-25)
def mines(r, k):
    """A drill bites into rock: iron strikes, the motor sinks under the load, and chips fly."""
    x = blank(1.4); put(x, clank(r, 290, .3, .6, .35, .55), 0, -4); put(x, stone(r, .7, .5), .012, -3); d = 1.15; spin = curve([(0, 210), (.07, 128), (.3, 150), (.55, 118), (.8, 168), (d, 60)], d, "smooth"); y = drill(r, d, spin, .7) * curve([(0, .6), (.05, 1), (.75, .95), (d, 0)], d, "smooth")[:, None]; put(x, norm(y, -3), 0, -4); put(x, crumbs(r, 1.1, 60, 1700, False), .05, -14); return into(x, SHAFT, .2, 1.2, .6)
@sound("ord_markets", "ui", loud=-26)
def markets(r, k):
    """A market is built: a chain runs over a crane, the load is set down at .42, and behind it people push in."""
    x = blank(1.6); put(x, links(r, .42, 34, 820, .35, .3) * curve([(0, 1), (.3, .9), (.42, .5), (.67, .2)], .67)[:, None], 0, 0); put(x, clank(r, 610, .2, .2, .4, .6), 0, -4); put(x, creak(r, .36, [(0, 230), (.12, 330), (.36, 180)], 760, rings=.025, jitter=.07), .05, -8); put(x, wood(r, 138, .55), .42, -3); put(x, wood(r, 215, .4), .49, -8); put(x, clank(r, 520, .2, .2, .4, .6), .44, -12)
    c = crowd(r, 2.6, "murmur", 26)[n(.8):n(2.1)]; put(x, low(c, 3000, 1) * curve([(0, .1), (.3, .5), (.6, 1), (1.3, 0)], 1.3, "smooth")[:, None], .1, -3); return into(x, YARD, .3, 1.2, .6)

# ---------------------------------------------------------------- quiet orders

@sound("ord_spy", "ui", loud=-28)
def spy(r, k):
    """Informants: somebody whispers close to the left ear, a radio clicks."""
    x = blank(1.1); put(x, pan(whisper(r, .56), -.45, False)); c = blank(.3); put(c, latch(r, 1900, .007), 0, -2); put(c, radio(noise(.17, r, 0, False), 700, 3200, 2.5) * decay(.17, .16, .002), .008, -8); put(c, latch(r, 1500, .005), .17, -9); put(x, pan(c, .4), .62, -2); return into(x, TABLE, .16, .9, .72)
@sound("ord_bribe", "ui", loud=-26)
def bribe(r, k):
    """A heavy purse in cloth is laid on the table, its coins settle, and somebody whispers."""
    x = blank(1.2); y = blank(.5); put(y, thump(r, 118, .09, .5), 0, -6); put(y, burst(r, 140, 1500, .09, -3, .002), 0, 2)
    for i in range(26): at = r.exponential(.028) if i < 18 else r.uniform(.08, .24); put(y, pan(coin(r, r.uniform(1900, 3400), r.uniform(.05, .13), .75), r.uniform(-.4, .4)), at, r.uniform(-10, 0) - 14 * at)
    put(x, low(y, 5200, 1)); put(x, burst(r, 700, 3200, .2, -2, .06), .1, -20); put(x, pan(whisper(r, .5, 7), .4, False), .33, -1); return into(x, TABLE, .2, .92, .7)
@sound("ord_parley", "ui", loud=-26)
def parley(r, k):
    """Talks with rebels: the static of a worn radio is keyed on, and through it somebody hums one low note, D3."""
    d = 1.5; t = time(d); st = band(noise(d, r, -.5, False), 350, 3300) * (.45 + .55 * drift(d, 14, r, 0, 1) ** 2) * curve([(0, 1), (.09, .75), (.3, .32), (1.0, .28), (1.15, .6), (d, .3)], d, "smooth"); wow = 1 + .007 * np.sin(2 * np.pi * 1.3 * t + 1) + .004 * drift(d, 9, r); h = voice(r, D3 * wow * curve([(.0, .93), (.32, .95), (.42, 1), (d, .99)], d, "smooth"), [(0, "m"), (.5, "m"), (.75, "@"), (1.0, "m"), (d, "m")], d, False, .45, .25) * curve([(0, 0), (.2, 0), (.38, 1), (.85, .8), (1.15, 0), (d, 0)], d, "smooth")
    y = radio(norm(h, -3) * .9 * (1 - .45 * (drift(d, 17, r) > .72)) + norm(st, -3) * .5, 190, 3000, 2.6); y = pan(y) + .3 * crackle(r, d, 34, 2000, .0015); x = blank(1.8); put(x, y, .004); put(x, latch(r, 1300, .009), 0, 0); put(x, partials(100, [.3, 1, .2, .5, .1, .3], 1.4, r, .3) * np.linspace(1, .1, n(1.4)), 0, -26); return into(x, TABLE, .16, 1.4, .72)
@sound("ord_court", "ui", loud=-27)
def court(r, k):
    """A minor House is courted: two glasses touch, and a harp runs up a few strings."""
    x = blank(1.5); put(x, pan(low(glass(r, 1396.9, .75, .3), 9000, 1), -.2), 0, -4); put(x, pan(low(glass(r, 1760, .6, .3), 9000, 1), .2), .009, -6); put(x, hit(r, matter(r, 3100, (1, 1.4, 2.1), .012), .05, .0002), 0, -12)
    for i, f in enumerate((D4, F4, A4, C5, D5, F5)): put(x, pan(low(pluck(r, f, 1.0, .35, .12), 5200, 1), -.3 + .12 * i), .17 + .062 * i + r.uniform(-.006, .006), -9 + .8 * i)
    return into(x, HALL, .22, 1.15, .4)
@sound("ord_honor", "ui", loud=-25)
def honor(r, k):
    """Somebody is raised up: a pin goes through cloth and is fastened, and soft brass salutes."""
    x = blank(1.7); put(x, burst(r, 900, 4200, .05, -1.5, .012), 0, -7); put(x, latch(r, 2100, .02), .012, 2); put(x, coin(r, 2050, .3, .6), .034, -7)
    for f, v in ((A3, -4), (D4, -8)): put(x, horns(r, f, .17, 3, .022, .06, .42), .16, v - 3)
    for f, v in ((D3, -8), (A3, -6), (D4, -4), (F4, -6)): put(x, horns(r, f, .85, 3, .035, .55, .45), .345, v - 2)
    return into(x, HALL, .26, 1.3, .5)
def groan(r, seconds, loud=1.0): return creak(r, seconds, [(0, 44), (seconds * .3, 70), (seconds * .7, 52), (seconds, 34)], 240, (1, 1.5, 2.3, 3.4, 5.2, 7.7), .05, .16) * loud
@sound("ord_guest", "ui", loud=-25)
def guest(r, k):
    """A hostage is asked for: the bolt of a large door is drawn, the door swings open with a groan, the air of a hall comes in, and one low string is held."""
    x = blank(1.9); put(x, clank(r, 420, .3, .3, .35, .5), 0, -2); put(x, wood(r, 105, .6), .05, -4); put(x, groan(r, .75), .1, -4); a = shape(noise(1.5, r, -3), (lambda c: lambda f, t: peak(f, c(t), .9))(track([(0, 200), (.6, 620), (1.5, 300)], 1.5)), 2048) * curve([(0, 0), (.5, 1), (1.5, .1)], 1.5, "smooth")[:, None]; put(x, norm(a, -3), .1, -15)
    for f, p, v in ((D2, 3, -6), (D3, 4, -6)): put(x, strings(r, f, 1.35, p, .3, .5, .32, .003), .38, v)
    return into(x, HALL, .28, 1.65, .62)
@sound("ord_guest_home", "ui", loud=-26)
def guest_home(r, k):
    """The hostage goes home: the same door falls shut, a ship lifts off behind it and is soon far away."""
    x = blank(2.0); put(x, wood(r, 112, .7)); put(x, stone(r, .6, 0), 0, -5); put(x, clank(r, 420, .25, .3, .3, .55), .085, -3); d = 1.6; v = curve([(0, .7), (.45, 1.15), (1.0, 1.45), (d, 1.3)], d, "smooth"); e = bell(high(spool(r, d, 101.3, v, .9, .5), 130, 1), 720, 9, .7); c = track([(0, 700), (.35, 5200), (.8, 2300), (d, 420)], d); e = shape(e, lambda f, t: 1 / (1 + (f / c(t)) ** 2.4)) * (1 - .35 * drift(d, 23, r, 0, 1))[:, None] * curve([(0, 0), (.35, 1), (.7, .55), (d, .03)], d, "smooth")[:, None]; put(x, pan(e.mean(1), curve([(0, -.3), (d, .7)], d)), .12, 1)
    return into(x, HALL, .26, 1.65, .65)
@sound("ord_guest_dead", "ui", loud=-23)
def guest_dead(r, k):
    """The hostage shall die: a razor is drawn slowly to its end, nothing for a moment, and a bell that does not ring, only falls."""
    x = blank(2.6); put(x, razor(r, .36, .5, 2150), 0, 5); put(x, latch(r, 2300, .02), 0, -2); put(x, creak(r, .3, [(0, 190), (.3, 520)], 2300, (1, 1.5, 2.2), .012, .1), .01, -7); u = .72; b = sum(a * bell_tone(r, f, 1.7, 1) for f, a in ((155.56, 1), (D3, .8), (103.83, .6))); put(x, low(b, 2300, 1), u, -10); put(x, drum(r, 58, 1.2, .3, .3, 1, .2), u, -8); put(x, clank(r, 175, .5, .4, .2, .3), u, -9); put(x, breath(r, .5, False, 1.4)[:, None] * np.ones(2), .24, -17)
    return into(x, dict(t60=2.6, dark=.6, size=.8, before=.02, seed="cell"), .24, 2.2, .55)
@sound("ord_duel", "ui", loud=-24)
def duel_order(r, k):
    """The white glove is thrown: leather slaps on marble, and at .35 a razor hisses stiff."""
    x = blank(1.5); put(x, burst(r, 350, 4600, .05, -2, .0008)); put(x, burst(r, 900, 6500, .018, -.5), .002, -4); put(x, hit(r, matter(r, 260, (1, 1.6, 2.5, 3.6), .045), .15, .001, 1), 0, -5); put(x, thump(r, 130, .07, .4), 0, -12); put(x, burst(r, 400, 3000, .05, -2, .004), .055, -11); put(x, razor(r, .12, .75), .35, -3); return into(x, HALL, .24, 1.2, .6)

# ---------------------------------------------------------------- Houses among each other

@sound("ord_war", "ui", loud=-20)
def war_order(r, k):
    """War is declared: a horn that rises and does not ask, and one great drum that ends it."""
    x = blank(3.0); d = 1.2; bend = curve([(0, .9), (.07, 1), (.5, 1), (.98, 1.018), (d, .97)], d, "smooth"); e = (curve([(0, .8), (.1, .75), (.94, 1), (.985, .9), (1.07, .06), (d, 0)], d, "smooth") * (1 - .35 * curve([(0, .8), (.2, .15), (.95, 1), (d, 1)], d) * (.5 + .5 * np.sin(phase(27 + 5 * drift(d, 5, r))))))[:, None]
    for f, p, v in ((D2, 3, -2), (A2, 3, 3), (D3, 5, 8), (D4, 1, -4)): put(x, horns(r, f * bend, d, p, .02, .16, 1.05)[:n(d)] * e, 0, v)
    put(x, pan(mouth(r, .12, [([(0, 420), (.12, 300)], 1), ([(0, 1300), (.12, 900)], .7)], decay(.12, .12, .003), -1.5)), 0, -10); a = horns(r, A2 * 2 * curve([(0, .94), (.08, 1), (.75, 1)], .75), .75, 3, .04, .25, .8); put(x, pan(low(a, 1300, 1).mean(1), .65), .42, 0)
    put(x, drum(r, 66, 1.7, .8, .4, 1, .4), 1.0, 9); put(x, drum(r, 98, 1.0, .9, .3, 1, .8), 1.003, 10); put(x, boom(r, 1.4, 70, 1.5, .1, .5, 1, 0, .4), 1.0, 5); put(x, wood(r, 190, .2), 1.0, 2); return into(x, dict(t60=2.4, dark=.5, size=.9, before=.025, seed="war"), .3, 2.6, .6)
def shatter(r, seconds=.7, count=46, pitch=2300):
    """Thin glass breaks: the crack, splinters that ring for a moment, and what lands on the stone afterwards."""
    out = blank(seconds + .2); put(out, burst(r, 1200, 9000, .03, -.5), 0, -2); put(out, hit(r, matter(r, pitch * .5, (1, 1.6, 2.3, 3.5, 5.1), .07, .4, .2), .2, .0002, .9), 0, -3)
    for _ in range(count): at = r.exponential(.09) if r.random() < .6 else r.uniform(.12, seconds); put(out, pan(hit(r, matter(r, pitch * 2 ** r.uniform(-.8, 1.1), (1, 1.52, 2.4, 3.3), r.uniform(.03, .12), .5, .5), .16, .0002, .5, 0), r.uniform(-.8, .8)), min(at, seconds), r.uniform(-16, -4) - 9 * at / seconds)
    return norm(low(out, 9500, 1), -2)
@sound("ord_break", "ui", loud=-23)
def break_order(r, k):
    """A truce is broken: the seal cracks, and a glass is thrown down after it."""
    x = blank(1.1); put(x, burst(r, 500, 5200, .022, -1.5)); put(x, hit(r, matter(r, 640, (1, 1.5, 2.2, 3.3), .03), .1, .0004, 1), 0, -4); put(x, crumbs(r, .12, 160, 1900), .01, -9); put(x, stone(r, .3, 0), .095, -8); put(x, shatter(r, .55), .095, 0); return into(x, HALL, .2, .92, .5)
@sound("ord_truce", "ui", loud=-27)
def truce_order(r, k):
    """A truce is offered: one soft bell, a leaf is drawn over the table, and at .5 a seal is pressed on it."""
    x = blank(1.8); put(x, low(bell_tone(r, A4, 1.7, 1), 4200, 1), 0, -5); put(x, low(bell_tone(r, D4, 1.5, 1), 3000, 1), .004, -11); put(x, paper(r, .34), .15, -9); put(x, burst(r, 160, 1500, .08, -3, .004), .5, -2); put(x, wood(r, 165, .6), .5, -4); put(x, paper(r, .12), .5, -13); return into(x, HALL, .2, 1.45, .5)
def couple(r, on=True):
    """A tank of helium takes hold of its pipe, or lets it go."""
    x = blank(.7)
    if on: put(x, clank(r, 300, .3, .5, .35, .45), 0, -2); put(x, clank(r, 470, .2, .3, .4, .5), .075, -3); put(x, latch(r, 1000, .012), .13, -4); put(x, steam(r, .14, 3300, 2400, .008, .3), .085, -9)
    else: put(x, latch(r, 1000, .012), 0, -4); put(x, clank(r, 380, .25, .4, .4, .5), .018, -1); put(x, steam(r, .3, 3600, 1500, .008, .12), .025, -5); put(x, clank(r, 250, .3, .5, .3, .45), .11, -5)
    return norm(x, -2)
RUN = (1750, 1960, 2080, 2340, 2620, 2790, 3120, 3520)   # eight coins, each a little smaller than the one before
@sound("ord_sell", "ui", loud=-27)
def sell(r, k): """Helium-3 is sold: a tank lets go of its pipe with a short hiss, and coins run up."""; x = blank(1.2); put(x, couple(r, False)); put(x, purse(r, .8, RUN, .058), .24, -3); return into(x, TABLE, .3, 1.0, .6)
@sound("ord_buy", "ui", loud=-27)
def buy(r, k): """Helium-3 is bought: coins run down, and a tank locks to its pipe."""; x = blank(1.2); put(x, purse(r, .8, RUN[::-1], .053), 0, -3); put(x, couple(r), .47); return into(x, TABLE, .3, 1.0, .65)
@sound("ord_law", "ui", loud=-25)
def law(r, k):
    """A law: three strokes of a chisel in stone, no two alike, and at .9 the heavy seal."""
    x = blank(1.9)
    for i, at in enumerate((0, .262, .54)): v = (0, -2, 1)[i]; put(x, hit(r, matter(r, 1400 * (1, 1.04, .97)[i], (1, 1.53, 2.27, 3.3, 4.6), .11, .5, .4), .2, .0002, .6), at, v - 3); put(x, hit(r, matter(r, 520, (1, 1.4, 1.9, 2.7, 3.6), .05), .15, .0005, 1), at, v - 1); put(x, burst(r, 700, 6000, .025, -1), at, v - 3); put(x, stone(r, .25, 0), at, v - 7); put(x, crumbs(r, .2, 80, 2200), at + .012, v - 12)
    put(x, stone(r, 1.0, .15), .9, 3); put(x, clank(r, 210, .5, .6, .25, .35), .9, 0); put(x, drum(r, 84, .8, .3, .2, 1, .1), .9, -3); return into(x, HALL, .26, 1.6, .62)
def gong(r, pitch, seconds, size=1.0):
    """A gong as wide as a man. The low tones answer the blow at once, the high ones only wake after it and are gone first, so that it opens like a door."""
    out = blank(seconds); ladder = np.sort(pitch * np.concatenate([[1, 1.51, 2.0, 2.72, 3.0, 4.03], 2 ** r.uniform(1.2, 5.6, 80)]))
    for a, b, rise, t60, level in ((0, 260, .006, 1.0, 0), (260, 620, .05, .75, -2), (620, 1500, .13, .5, -3), (1500, 5200, .24, .32, -5)): f = [q for q in ladder if a <= q < b]; put(out, norm(struck([(q * r.uniform(.998, 1.002), seconds * t60 * r.uniform(.7, 1.1), r.uniform(.4, 1) * (q / pitch) ** -.35) for q in f for _ in (0, 1)], seconds, r, rise * size, .8), -3), 0, level)
    put(out, burst(r, 90, 900, .12, -3, .004), 0, -5); return norm(drive(norm(out, -1), 1.4), -2)
@sound("ord_claim", "ui", loud=-18)
def claim(r, k):
    """The claim on the seat of the Sovereign: a gong in a hall without an end. Out of its sound a choir rises, D and A and at last E, and breaks off at its height, with the hall still ringing."""
    x = blank(5.4); put(x, gong(r, D2, 4.6)); put(x, gong(r, D2 / 2, 4.0, 1.5), 0, -8); d = 3.15; e = (curve([(0, .03), (1.2, .3), (2.4, .8), (d - .08, 1), (d, 0)], d, "smooth"))[:, None]
    for f, lady, vow, who, at, v in ((D2, False, "O", 6, 0, -6), (A2, False, "O", 7, 0, -1), (D3, False, "A", 8, 0, 0), (A3, True, "O", 8, .3, 0), (D4, True, "A", 8, .7, 1), (float(hz(64)), True, "A", 7, 1.5, 0)): z = choir(r, f, d - at, who, vow, .9, .06, lady, .45); put(x, z * e[n(d) - len(z):], .3 + at, v)
    put(x, strings(r, D2, d, 6, 1.6, .06, .35) * e, .3, -7); return into(x, dict(t60=4.6, dark=.42, size=1, before=.035, seed="throne"), .5, 5.2, .69)

# ---------------------------------------------------------------- the fleet

@sound("ord_fleet", "ui", loud=-25)
def fleet(r, k):
    """The fleet sails: two calm tones on a bridge, and engines spool up below the deck."""
    x = blank(1.8)
    for f, at, v in ((A4, 0, -7), (D5, .115, -6)): y = struck([(f, .5, 1), (f * 1.004, .45, .5), (f * 2, .25, .3), (f * 3.01, .12, .12)], .6, r, .004, .3); put(x, low(y, 4000, 1), at, v)
    d = 1.45; v = curve([(0, .35), (.5, .75), (1.0, 1.25), (d, 1.3)], d, "smooth"); e = spool(r, d, 84.6, v, .7, .55); c = track([(0, 260), (.9, 2600), (d, 1300)], d); e = shape(e, lambda f, t: 1 / (1 + (f / c(t)) ** 2.2)) * curve([(0, .1), (.4, .5), (1.0, 1), (d, .1)], d, "smooth")[:, None]; put(x, e, .02, 2); put(x, clank(r, 200, .3, .4, .2, .5), .2, -9); return into(x, DECK, .2, 1.45, .7)
@sound("ord_shell", "ui", loud=-24)
def shell_order(r, k):
    """Guns as large as houses are loaded: the shell rolls into the cradle, is rammed home at .38, the breech falls shut and locks."""
    x = blank(1.6); put(x, clank(r, 230, .35, .5, .3, .5), 0, -3); s = shape(noise(.36, r, -2), lambda f, t: peak(f, 380 + 900 * t, .7) + .5 * peak(f, 1500 + 1800 * t, .3), 1024) * (np.linspace(.35, 1, n(.36)) * drift(.36, 45, r, .3, 1))[:, None]; put(x, norm(s, -3), .02, -8); put(x, clank(r, 185, .45, .8, .3, .4), .38, 0); put(x, metal(r, 118, .8, 16, .25, .1, .5, .002), .38, -6); put(x, clank(r, 260, .4, .7, .35, .4), .63, 0); put(x, latch(r, 760, .016), .72, -3); put(x, steam(r, .28, 2600, 1300, .01, .1), .73, -11); return into(x, DECK, .26, 1.25, .62)
@sound("ord_board", "ui", loud=-24)
def board(r, k):
    """Grapples bite into a hull: three claws one after another, the pull of their magnets, and plates that complain when the cable goes tight."""
    x = blank(1.6)
    for i, at in enumerate((0, .085, .27)): put(x, pan(clank(r, (240, 285, 205)[i], .5, .7, .45, .3), (-.5, .45, 0)[i]), at, (0, -2, 0)[i]); put(x, burst(r, 1600, 7000, .035, -.5), at, -8)
    put(x, metal(r, 92, 1.1, 14, .2, .1, .6, .003), .27, -7); h = partials(100, [.5, 1, .3, .6, .2, .4, .1, .2], .5, r, .3) * curve([(0, 0), (.03, 1), (.3, .6), (.5, 0)], .5); put(x, h, .28, -22); put(x, creak(r, .5, [(0, 48), (.2, 95), (.5, 60)], 310, (1, 1.47, 2.3, 3.6, 5.1), .05, .14), .42, -3); return into(x, DECK, .28, 1.25, .6)
@sound("ord_speak", "ui", loud=-26)
def speak(r, k):
    """The loudspeakers of a foreign ship are opened: a knock in the line, a hum that fills the decks, a first breath of feedback, a click."""
    x = blank(1.6); d = .86; t = time(d); put(x, radio(burst(r, 150, 5000, .035, -1.5), 260, 3600, 3), 0, 2); put(x, thump(r, 120, .1, .4), 0, -8); put(x, radio(burst(r, 200, 4000, .02), 260, 3600, 3), .075, -5); sag = curve([(0, .8), (.09, 1.02), (.3, 1), (d, 1)], d, "smooth")
    h = sum(a * np.sin(phase(100 * q * sag * (1 + .002 * drift(d, 6, r)), r.random())) * (.55 + .45 * drift(d, 9 + q, r)) for q, a in ((1, .5), (2, 1), (3, .45), (4, .8), (5, .3), (6, .5), (8, .35), (10, .22), (12, .16), (15, .1))); air = shape(noise(d, r, -1.5, False), lambda f, u: peak(f, 900, 1.0) + .5 * peak(f, 2300, .5)); h = radio(norm(h, -3) + norm(air, -3) * .55 * (1 - .5 * drift(d, 20, r, 0, 1)), 170, 3400, 2.6); put(x, pan(h) * curve([(0, .15), (.09, 1), (.28, .5), (.6, .62), (.74, .1), (d, 0)], d, "smooth")[:, None], .006, -7); put(x, crackle(r, .7, 30, 1700, .002), .05, -13)
    f = D6 * (1 + .004 * np.sin(2 * np.pi * 6.3 * t) + .003 * drift(d, 20, r)); ring_ = sum(a * np.sin(phase(f * q)) for q, a in ((1, 1), (1.335, .35), (2.01, .25))); put(x, pan(ring_ * (1 - .4 * drift(d, 25, r, 0, 1))) * curve([(0, 0), (.24, .03), (.52, 1), (.62, .35), (.74, 0), (d, 0)], d, "smooth")[:, None], 0, -13); put(x, latch(r, 900, .018), .8, 2); put(x, radio(burst(r, 200, 4000, .02), 260, 3600, 3), .8, -4); return into(x, dict(t60=1.6, dark=.45, size=.8, before=.03, seed="decks"), .34, 1.2, .68)

# ---------------------------------------------------------------- the docks of Phobos

def gate(r, seconds, pace):
    """A gate as high as a house rolls on its rails: weight, wheels that pass over the joints, iron that complains. pace: points (time, speed 0 to 1)."""
    v = curve(pace, seconds, "smooth"); g = track(pace, seconds, "smooth"); w = drift(seconds, 21, r, .35, 1); m = shape(noise(seconds, r, -3), lambda f, t: g(t) * (peak(f, 130 + 260 * g(t), .6) + sum(a * peak(f, q * (.8 + .25 * g(t)), .05) for q, a in ((212, .9), (347, .8), (561, .7), (905, .6), (1430, .5))) + .16 * peak(f, 2700, .6)), 2048) * w[:, None]; out = norm(m, -3) + .35 * norm(rumble(r, seconds, 95, 9, .5), -3) * v[:, None]; out = np.pad(out, ((0, n(.4)), (0, 0))); at, i = .05, 0
    while at < seconds - .04:
        sp = float(g(at))
        if sp > .15: put(out, clank(r, r.uniform(210, 330), .16, .5, .2, .6), at, -7 + 6 * sp - 3 * (i % 2)); i += 1
        at += (.055 if i % 2 else .13) / max(sp, .3) * r.uniform(.9, 1.1)
    return norm(out, -2)
@sound("ord_docks_open", "ui", loud=-25)
def docks_open(r, k):
    """The gates of Phobos are unlocked and roll open, until they rest at the end of their way."""
    x = blank(2.0); put(x, clank(r, 215, .5, .7, .35, .35)); put(x, latch(r, 700, .02), .03, -5); put(x, gate(r, 1.15, [(0, 0), (.25, .75), (.6, 1), (.95, .7), (1.15, 0)]), .07, 0); put(x, creak(r, .5, [(0, 95), (.2, 170), (.5, 120)], 380, (1, 1.52, 2.4, 3.7), .06, .1), .12, -9); put(x, clank(r, 170, .5, .8, .2, .4), 1.14, -5); a = shape(noise(1.3, r, -2.5), (lambda c: lambda f, t: peak(f, c(t), .8))(track([(0, 300), (.7, 900), (1.3, 500)], 1.3)), 2048) * curve([(0, 0), (.8, 1), (1.3, 0)], 1.3, "smooth")[:, None]; put(x, norm(a, -3), .15, -13); return into(x, DECK, .3, 1.6, .7)
@sound("ord_docks_toll", "ui", loud=-25)
def docks_toll(r, k):
    """The gate stops half way at .52, and a coin falls."""
    x = blank(1.7); put(x, clank(r, 215, .4, .6, .35, .4), 0, -2); put(x, gate(r, .53, [(0, .1), (.18, .9), (.4, .85), (.53, .25)]), .03, -1); put(x, creak(r, .2, [(0, 330), (.1, 240), (.2, 110)], 620, (1, 1.52, 2.4, 3.7), .05, .06), .36, -7); put(x, clank(r, 185, .45, .8, .3, .4), .52, 1)
    for at, v in ((.71, 0), (.80, -6), (.86, -10), (.90, -14)): put(x, coin(r, 2350 * r.uniform(.99, 1.01), .5, .35), at, v - 4)
    return into(x, DECK, .25, 1.3, .66)
@sound("ord_docks_closed", "ui", loud=-24)
def docks_closed(r, k):
    """The gates slam together, and two bolts as thick as trees run home."""
    x = blank(1.8); put(x, clank(r, 165, .8, .8, .4, .2), 0, 1); put(x, clank(r, 260, .6, .5, .4, .3), .006, -3); put(x, boom(r, .9, 62, 1.6, .3, .5, .7, 0, .35), 0, -4); put(x, metal(r, 104, 1.1, 18, .3, .1, .7, .002), 0, -6)
    for at, p, v in ((.42, 330, -2), (.58, 280, 0)): s = shape(noise(.1, r, -2), lambda f, t: peak(f, 900 + 6000 * t, .5), 512) * np.linspace(.2, 1, n(.1))[:, None]; put(x, norm(s, -3), at - .1, v - 11); put(x, clank(r, p, .35, .6, .35, .4), at, v); put(x, latch(r, 900, .011), at + .03, v - 7)
    return into(x, DECK, .3, 1.4, .6)

# ---------------------------------------------------------------- before the eyes of all

def fanfare(r, notes, far_=60):
    """Trumpets down the avenue. notes: (pitch, from, length, level)."""
    x = blank(2.4)
    for f, at, d, v in notes: put(x, horns(r, f, d, 4, .02, min(.12, d * .4), .95), at, v)
    return low(x, 16000 / (1 + far_ / 60), 1)
AVENUE = dict(t60=2.2, dark=.45, size=1, before=.05, seed="avenue")
@sound("ord_triumph", "ui", loud=-24)
def triumph(r, k):
    """A Triumph with bread for all: trumpets down the avenue, a glad crowd, bells over the roofs."""
    x = blank(2.6); put(x, fanfare(r, [(F4, 0, .2, 0), (C5, 0, .2, 0), (F4, .235, .085, -3), (A4, .235, .085, -3), (A4, .34, .09, -2), (C5, .34, .09, -2), (F4, .45, .95, -3), (A4, .45, .95, -3), (C5, .45, .95, -2), (F5, .45, .95, -3), (F3, .45, .95, -7)]), 0, -7)
    c = crowd(r, 3.0, "cheer", 34)[n(.6):n(2.9)]; put(x, low(c, 3600, 1) * curve([(0, .5), (.5, .6), (1.0, 1), (2.3, .1)], 2.3, "smooth")[:, None], 0, -2)
    for at, f, v in ((.46, C5, -2), (.71, F5, -4), (.93, A4, -4), (1.17, C5, -6)): put(x, pan(low(bell_tone(r, f, 1.4, .8), 6000, 1), r.uniform(-.7, .7)), at, v)
    return into(x, AVENUE, .32, 2.1, .6)
@sound("ord_chains", "ui", loud=-24)
def chains(r, k):
    """A Triumph with prisoners: the same trumpets in the minor and lower, a harder crowd, and close by chains that are dragged over the stone, step by step."""
    x = blank(2.6); put(x, low(fanfare(r, [(D4, 0, .2, 0), (A4, 0, .2, 0), (D4, .235, .085, -3), (F4, .235, .085, -3), (F4, .34, .09, -2), (A4, .34, .09, -2), (D3, .45, .85, -4), (A3, .45, .85, -4), (D4, .45, .85, -2), (F4, .45, .85, -2), (D2, .45, .85, -14)]), 2300, 1), 0, -14)
    c = crowd(r, 3.0, "angry", 30)[n(.5):n(2.8)]; put(x, low(c, 1700, 1) * curve([(0, .4), (1.0, 1), (2.3, .1)], 2.3, "smooth")[:, None], 0, -8)
    for at, v in ((.03, 0), (.55, 0), (1.08, -1)): put(x, pan(links(r, .42, 30, 880, .75, .4).mean(1), -.35 + .5 * at) * curve([(0, .3), (.1, 1), (.3, .6), (.67, 0)], .67, "smooth")[:, None], at, v + 3); put(x, boot(r, .3, 0), at + .02, -6)
    return into(x, AVENUE, .24, 2.1, .62)
def jingle(r, held=1.0):
    """The little tune of a very rich company: four tones as smooth as enamel over a chord that costs money."""
    x = blank(1.5)
    for f, at, v in ((F4, 0, -3), (C5, .085, -3), (A4, .17, -4), (D5, .28, 0)):
        t = time(1.0); y = sum(a * np.sin(phase(np.full(n(1.0), f * q * c)) + 1.6 * np.exp(-t / .07) * np.sin(phase(np.full(n(1.0), f * 3.0 * c)))) * 10 ** (-3 * t / k / held) for q, a, k in ((1, 1, .9), (2, .35, .5), (4, .1, .2)) for c in (.9985, 1.0017)) * (1 - np.exp(-t / .002)); put(x, pan(low(y, 6500, 1), (at - .14) * 3), at, v - 8)
    for f in (F3, C4, D4, A4): put(x, strings(r, f, 1.1, 5, .12, .55, .5, .002), .02, -18)
    return norm(x, -2)
@sound("ord_screens_buy", "ui", loud=-26)
def screens_buy(r, k): """The public screens are bought: a glossy little jingle, and coins that pay for it."""; x = blank(1.6); put(x, jingle(r)); put(x, purse(r, .5, (2100, 2480, 2290, 2700, 2180), .05), .48, -6); return into(x, TABLE, .3, 1.15, .6)
@sound("ord_screens_bend", "ui", loud=-26)
def screens_bend(r, k):
    """The story is bent: the jingle begins, sags out of tune like a tape that is held by hand, and a pen strikes through it."""
    x = blank(1.6); j = jingle(r, 2.2); k_ = curve([(0, 1), (.2, 1), (.33, .87), (.42, .97), (.6, .76), (.68, .82), (.95, .56), (1.3, .5)], 1.3, "smooth"); j = speed(j, k_); j = drive(j, 1.6); put(x, j * curve([(0, 1), (.7, .9), (len(j) / SR, .2)], len(j) / SR)[:, None][:len(j)], 0, 0)
    for at, d, v in ((.62, .2, 0), (.88, .11, -3)): c = track([(0, 2300), (d * .6, 3400), (d, 2700)], d); p = shape(noise(d, r, -.5), lambda f, t: peak(f, c(t), .4) + .5 * peak(f, 900, .5), 512) * (np.minimum(1, time(d) / .008) * np.minimum(1, (d - time(d)) / .02) * drift(d, 75, r, .25, 1))[:, None]; put(x, norm(p, -3), at, v - 3); put(x, creak(r, d, [(0, 330), (d, 520)], 1500, rings=.01, jitter=.2), at, v - 13); put(x, wood(r, 420, .2), at, v - 13)
    return into(x, TABLE, .28, 1.25, .66)
@sound("ord_screens_black", "ui", loud=-25)
def screens_black(r, k):
    """The screens go black: a heavy switch is thrown, relays fall one after another, and the hum of the whole city's glass sinks until nothing is left."""
    x = blank(1.6); put(x, clank(r, 280, .35, .7, .35, .5), 0, 1); put(x, latch(r, 800, .018), 0, -3); d = 1.15; f = 100 * curve([(0, 1), (.12, .97), (.5, .62), (d, .2)], d, "smooth"); h = sum(a * np.sin(phase(f * q * (1 + .003 * drift(d, 4, r)), r.random())) for q, a in ((1, .5), (2, 1), (3, .3), (4, .7), (6, .45), (8, .3), (12, .2), (16, .12))); w = np.sin(phase(9200 * curve([(0, 1), (.15, .8), (.5, .3)], d))) * curve([(0, .5), (.35, 0), (d, 0)], d); c = track([(0, 4200), (.4, 900), (d, 120)], d); h = shape(drive(h, 1.8) + .05 * w, lambda q, t: 1 / (1 + (q / c(t)) ** 2)) * curve([(0, 0), (.006, .9), (.1, 1), (.6, .5), (d, 0)], d, "smooth"); put(x, pan(norm(h, -3)), 0, -7)
    for at, p, v in ((.13, 640, -5), (.25, 560, -7), (.4, 500, -9), (.6, 430, -12)): put(x, pan(clank(r, p, .12, .3, .3, .6), r.uniform(-.7, .7)), at, v)
    return into(x, YARD, .3, 1.25, .6)
@sound("ord_truth", "ui", loud=-24)
def truth(r, k):
    """The truth for the Obsidians: the seal of a helmet opens with a sigh, polar wind comes in, and a man who was called a god draws one breath of it."""
    x = blank(2.5); put(x, latch(r, 1150, .02), 0, 0); put(x, clank(r, 540, .2, .2, .4, .6), .02, -3); put(x, steam(r, .42, 3000, 900, .012, .15, .3, -1.5), .03, -3); d = 2.2; a, b, q = track([(0, 350), (.35, 900), (.8, 520), (1.35, 1250), (d, 480)], d), track([(0, 800), (.4, 1500), (.9, 1080), (1.4, 1750), (d, 1000)], d), track([(0, 2300), (.5, 3100), (1.3, 2500), (d, 2900)], d); w = shape(noise(d, r, -2), lambda f, t: peak(f, a(t), .55) + .55 * peak(f, b(t), .06) + .14 * peak(f, q(t), .4), 2048) * curve([(0, 0), (.35, 1), (.8, .55), (1.4, 1), (d, .05)], d, "smooth")[:, None]; put(x, norm(w, -3), .12, -7)
    put(x, breath(r, .62, False, 1.15), .62, -5); put(x, breath(r, .7, True, 1.2), 1.28, -8); return into(x, dict(t60=1.4, dark=.5, size=.9, before=.03, seed="ice"), .16, 2.25, .68)
