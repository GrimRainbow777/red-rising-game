"""The HC, the great news of the Society: its four channels with their signs, cuts and plates, the Rising that breaks in, the people who speak and the pictures behind them.

Everything comes out of one box of glass, box(), slightly narrow like a very good loudspeaker. Only the papers and the notes of the Politico lie outside of it, on a desk of wood, table(), and the smallest set of all is tiny()."""
from book import sound
from tones import *

D2, A2, D3, F3, A3, BB3, C4, D4, E4, F4, G4, A4, BB4, C5, D5, E5, F5, G5, A5, C6, D6, E6, F6, A6 = hz([38, 45, 50, 53, 57, 58, 60, 62, 64, 65, 67, 69, 70, 72, 74, 76, 77, 79, 81, 84, 86, 88, 89, 93])
EB2, AB2, BB2, EB3, F2, G3 = hz([39, 44, 46, 51, 41, 55])
GLASS, MARBLE, STEEL, ARENA, OFFICE, NEXT = dict(t60=.42, dark=.25, size=.1, before=.003, seed="hc glass"), dict(t60=1.9, dark=.3, size=.6, before=.018, seed="hc marble"), dict(t60=1.0, dark=.22, size=.32, before=.006, seed="hc steel"), dict(t60=2.0, dark=.45, size=.8, before=.02, seed="hc arena"), dict(t60=.28, dark=.6, size=.06, before=.0015, seed="hc office"), dict(t60=.45, dark=.8, size=.2, before=.005, seed="hc next room")

# ---------------------------------------------------------------- the box, and other places

def box(x, wet=.16, narrow=.65, top=11500, floor=48):
    """The glass box: four thin walls that ring for a moment, a good loudspeaker, nothing below its floor, and what is deep comes out of its middle."""
    x = high(stereo(x), floor); x = bell(bell(x, 235, 2, .9), 2700, 2, .8); return middle(width(echo(low(x, top, 1), room(**GLASS), wet), narrow))
def middle(x, below=240): deep = low(x, below); return x - deep + deep.mean(1, keepdims=True)
def table(x, wet=.2):
    """A desk of wood in a small, quiet room full of books. What is deep stays in the middle."""
    return middle(echo(x, room(**OFFICE), wet))
def tiny(x, dirt=1.4):
    """A loudspeaker as small as a coin, low at the right side of the room."""
    return echo(pan(radio(stereo(x).mean(1), 420, 4300, dirt), .35), room(**NEXT), .14)
def end(x, seconds, fall=.4):
    """Lets a sound die away until a certain moment."""
    x = x[:n(seconds)]; return fade(x, 0, min(fall, len(x) / SR))
def gate(x, points):
    """Opens and shuts a line: (time, level) points, straight lines between them."""
    return (stereo(x) * curve(points, len(x) / SR)[:len(x), None]).astype(np.float32)
def around(x, f, before=2.5):
    """Sends a loop through filters and rooms without a seam: it hears its own end before its beginning."""
    k = min(n(before), len(x)); return f(np.concatenate([x[-k:], x]))[k:k + len(x)].astype(np.float32)
def breath(seconds, r, low=-1, high=1, first=1, count=5):
    """A slow random line like drift(), that comes back to its beginning: for loops."""
    t = np.arange(n(seconds)) / n(seconds); y = sum(r.normal() / (k + 1) ** .5 * np.sin(2 * np.pi * ((first + k) * t + r.random())) for k in range(count)); y = (y - y.min()) / (y.max() - y.min()); return low + (high - low) * y

# ---------------------------------------------------------------- what the box is made of

def snap(r, pitch, ring=.05, wood=.4, bite=.5):
    """Something small that falls into its place: a touch of noise, a bit of metal, a body below it."""
    x = struck([(pitch, ring, 1), (pitch * 2.71, ring * .5, .4), (pitch * 5.2, ring * .28, .14), (pitch * .33, ring * 1.5, wood)], max(.03, ring * 2.4), r, .0006); return put(x, band(noise(.006, r, -1), pitch * .8, min(pitch * 5, 15000)) * decay(.006, .005, .0003)[:, None], 0, todb(bite))
def relay(r, deep=1.0, bounce=.021):
    """A coil pulls an arm of iron against its stop: a thud, the bite of the contacts, and a small bounce."""
    x = blank(.42)
    for at, v in ((0, 0), (bounce, -11), (bounce * 1.7, -17)): put(x, drum(r, 105 / deep, .2, .3, .3, 1, .25), at, v - 3); put(x, metal(r, 560 / deep, .14, 12, .45, .3, .25, .0003), at + .0012, v - 9); put(x, snap(r, 1900 / deep ** .5, .02, .3, .9), at + .002, v - 11)
    return x
def static(r, seconds, low_=320, high_=5200, crack=.6, pace=11):
    """The noise of a line. It never stands still: its tone wanders, it flutters, small sparks run through it."""
    a = drift(seconds, pace, r, 0, 1); g = np.linspace(0, seconds, len(a)); y = shape(noise(seconds, r, -1.5), lambda f, t: peak(f, low_ * (high_ / low_) ** (.3 + .45 * np.interp(t, g, a)), .95) + .12, 512); y = norm(y) * (.62 + .38 * drift(seconds, 46, r))[:, None] + crack * .7 * crackle(r, seconds, 55, 2500, .0007)
    return norm(drive(bell(band(y, low_, high_, 2), 1700, 4, 1.2), 1.6), -2)
def rip(r, seconds, start=130, last=38, top=3400, foot=700):
    """Something is torn: noise in rough teeth, whose pace and tone fall as it opens."""
    m = n(seconds); p = np.cumsum(curve([(0, start), (seconds, last)], seconds, "exp") * (1 + .45 * drift(seconds, 38, r))) / SR; k = p.astype(int); teeth = (r.uniform(.15, 1, k[-1] + 2)[k] * np.exp(-(p - k) * 2.6)); x = noise(m, r, -1) * teeth[:, None]
    y = shape(x, lambda f, t: peak(f, top * (foot / top) ** np.clip(t / seconds, 0, 1), 1.0) + .22 * peak(f, 260, .8), 512); return fade(norm(drive(norm(y), 2.4), -2), .0015)
def hummed(r, tune, seconds, people=16, wide=.8, women=.5, lag=.07, mouth="m", air=.18):
    """Many people hum the same few tones, tune is [(time, pitch) ..]. Nobody is quite together or quite in tune, and they slide."""
    out = blank(seconds)
    for i in range(people):
        lady = r.random() < women; late = r.uniform(0, lag * 2); points = [(0, tune[0][1])]
        for (a, p), (_, q) in zip(tune[1:], tune): points += [(a + late, q), (a + late + r.uniform(.07, .16), p)]
        f = curve(points + [(seconds + 9, tune[-1][1])], seconds, "smooth") * (1 if lady else .5) * 2 ** (r.normal(0, .15) / 12); e = curve([(0, 0), (late + r.uniform(.12, .3), 1), (seconds * .8, .9), (seconds, .7)], seconds, "smooth"); near = r.random()
        put(out, low(pan(voice(r, f, [(0, mouth), (seconds * r.uniform(.3, .6), r.choice(["m", "u"])), (seconds, mouth)], seconds, lady, .4, air, .004) * e, r.uniform(-wide, wide)), 1300 + 2600 * near, 1), 0, -9 * (1 - near) - 6)
    return norm(out, -4)
def scrape(r, seconds, tone, last=None, teeth=70, modes=9, rough=.6):
    """A heavy thing is dragged over another: friction in small jerks, that makes the plate itself sound."""
    m = n(seconds); u = curve([(0, tone), (seconds, last or tone)], seconds, "exp"); g = np.linspace(0, seconds, m); q = [(r.uniform(.6, 6.5), r.uniform(.3, 1)) for _ in range(modes)]; p = np.cumsum(teeth * (1 + .6 * drift(seconds, 20, r))) / SR; jerk = 1 - rough + rough * r.uniform(0, 1, int(p[-1]) + 2)[p.astype(int)] * np.exp(-(p % 1) * 2)
    x = noise(m, r, -1.5) * jerk[:, None]; return norm(shape(x, lambda f, t: sum(a * peak(f, np.interp(t, g, u) * k, .045) for k, a in q) + .20 * peak(f, np.interp(t, g, u) * 2, 1.2), 1024), -2)

def horns(r, pitch, seconds, men=4, loud=.6, fall=.45, release=.3):
    """Horns as men play them: each comes a little late, finds his pitch from below, and lets the tone sink. A chord of them breathes, where a chord of machines would stand still."""
    out = blank(seconds + .03); t = time(seconds)
    for i in range(men):
        f = pitch * (1 + r.normal(0, .0021) - .013 * np.exp(-t / r.uniform(.02, .05)) + .0028 * np.minimum(1, t / .5) * np.sin(2 * np.pi * (r.uniform(4.6, 5.8) * t + r.random())) + .0016 * drift(seconds, 5, r)); y = brass(r, f, seconds, 1, r.uniform(.018, .04), release, loud * r.uniform(.8, 1.15)).mean(1); put(out, pan(y * (.86 + .14 * drift(seconds, 6, r)), (i / max(1, men - 1) * 2 - 1) * .55), r.uniform(0, .013), -6)
    return norm(out * curve([(0, 1), (.10, 1), (max(.2, seconds * .45), .5 + .5 * fall), (max(.3, seconds), fall)], len(out) / SR, "smooth")[:len(out), None], -3)

# ---------------------------------------------------------------- the box itself

@sound("hc_open", "hc", loud=-24)
def open_(r, k):
    """The great HC wakes: a deep relay, a transformer that climbs to its pitch, and the glass that answers."""
    s = 2.1; x = blank(s); put(x, relay(r, 1.35, .031), 0); put(x, drum(r, 58, .5, .2, .5, 1, .3), .002, -9); f = curve([(0, 21), (.12, 25), (.95, D2 / 2), (s, D2 / 2)], s, "smooth") * (1 + .003 * drift(s, 6, r)); e = curve([(0, 0), (.05, .12), (.85, 1), (1.05, .8), (1.4, .28), (s, 0)], s, "smooth")
    coil = partials(f, [.1, .5, .3, .7, .3, .7, .3, .6, .25, .42, .2, .36, .16, .24, .12, .18, .1, .13, .08, .1], s, r, .5) * (1 + .25 * np.sin(phase(f * 2)) * drift(s, 9, r)); put(x, pan(drive(coil * .3, 1.8)) * e[:, None], .02, -5)
    put(x, shape(noise(s, r, -2), lambda f, t: peak(f, 260 + 900 * np.clip(t, 0, 1), .8), 1024) * e[:, None] ** 1.5, .02, -13); put(x, crackle(r, .8, 34, 3300, .0009) * decay(.8, .8, .1)[:, None], .25, -14)
    for at, p, v in ((.80, D6, -9), (.92, A6, -13), (1.05, D6 * 1.99, -17)): put(x, glass(r, p, 1.3, .7), at, v)
    return end(box(x, .25), 2.0, .9)
@sound("hc_close", "hc", loud=-28)
def close(r, k):
    """The glass goes quiet: the hum sinks away under a small relay."""
    s = .55; x = blank(.75); f = curve([(0, D3), (.3, 58), (s, 40)], s, "exp"); e = curve([(0, 0), (.004, 1), (.1, .8), (.32, .25), (s, 0)], s); put(x, pan(drive(partials(f, [.6, .8, .5, .6, .3, .35, .2, .2, .1, .1], s, r, .4) * .35, 1.6)) * e[:, None]); g = np.linspace(0, s, 256)
    put(x, shape(noise(s, r, -2), lambda q, t: peak(q, np.interp(t, g, 2300 * (.09 ** (g / s))), .55), 512) * e[:, None], 0, -4); put(x, relay(r, .85, .016), .235, -5); return end(box(x), .72, .3)
@sound("hc_hum", "hc", loud=-42, loop=True)
def hum_(r, k):
    """Four walls of glass in a dark room. Two tones lie so close together that they beat, seven times in twenty seconds. All tones fit into the loop a whole number of times, so there is no seam."""
    s = 20; t = time(s); out = np.zeros((len(t), 2)); near = lambda f: round(f * s) / s
    for f, a in ((D2, .8), (D2 * 1.5, .22), (D3, .7), (D3 + .35, .6), (D3 * 1.5, .18), (D4, .16), (D4 + .7, .13), (D4 * 1.5, .05), (D3 * 4.98, .018), (D3 * 6.74, .012), (D3 * 9.31, .007)):
        for c in (0, 1): out[:, c] += a * np.sin(2 * np.pi * (near(f) * t + r.random() * .15 * c)) * breath(s, r, .55, 1)
    air = ring(shape(noise(s + 4.0, r, -3), lambda f, t: peak(f, 210, 1.0) + .10 * peak(f, 1250, .5), 4096), s, 3.5); return quietly(width((out * .2 + norm(air, -13) * breath(s, r, .5, 1, 2)[:, None]).astype(np.float32), .8))
@sound("hc_turn", "hc", loud=-29, takes=2)
def turn(r, k):
    """The heavy box swings by a quarter. Everything follows its speed: the air, the oiled bearing, the weight of the glass."""
    s = .62; t = time(s); v = np.sin(np.pi * np.clip(t / .45, 0, 1)) ** 1.6; g = np.linspace(0, s, 512); w = np.interp(g, t, v); x = blank(.75); air = shape(noise(s, r, -3), lambda f, u: peak(f, 95 + (330 + 60 * k) * np.interp(u, g, w), .85) + .10 * peak(f, 500 + 1500 * np.interp(u, g, w), .7), 1024); put(x, norm(air * v[:, None]), 0, -1)
    p = np.cumsum(34 + 210 * v) / SR; balls = band(noise(s, r, -1), 480, 2600) * (np.exp(-(p % 1) * 5) * v ** 1.3)[:, None]; put(x, norm(balls), 0, -17); body = partials(66 + 14 * v, [.8, .5, .3, .22, .1, .08], s, r, .6) * v; put(x, pan(body), 0, -13); put(x, snap(r, 420, .05, 1, .3), 0, -21); put(x, snap(r, 300, .07, 1, .2), .44, -20)
    return end(box(x, .12, .9), .7, .2)
@sound("hc_lock", "hc", loud=-33)
def lock(r, k): x = blank(.3); put(x, snap(r, 1750, .03, .5, .8)); put(x, drum(r, 165, .1, .3, .2, 1, .4), 0, -9); put(x, snap(r, 2500, .014, .1, .4), .013, -12); return end(box(low(x, 9000), .1), .26, .2)

# ---------------------------------------------------------------- the four signs, each in .98 s

@sound("hc_sting_society", "hc", loud=-23, takes=3)
def sting_society(r, k):
    """Marble and brass: a held low fifth, three steps that climb with the three wings, and a choir that only breathes."""
    s = 2.2; x = blank(s); steps, low_, sung = [((D4, A4, D5), (D2, A2, D3), (D4, F4, A4)), ((F4, BB4, D5), (BB2 / 2, BB2, D3), (D4, F4, BB4)), ((A4, C5, F5), (F2, C4 / 2, F3), (C4, F4, A4))][k]
    put(x, drum(r, low_[0], 1.2, .1, .15, 1, .1), 0, -9); put(x, stone(r, 196, .09, .8), 0, -15)
    for i, p in enumerate(low_[1:]): put(x, strings(r, p, 1.25, 8, .12, .6, .25), 0, -10 - i); put(x, horns(r, p, 1.15, 3, .5, .3, .4), .03, -11)
    for i, (at, p) in enumerate(zip((.18, .32, .46), steps)): put(x, horns(r, p, 1.3 - at, 4, .52 + .07 * i, .3, .45), at, -5 + i); put(x, stone(r, 520 + 90 * i, .05, .5), at, -17); put(x, glass(r, p * 2, 1.3, .7), at, -14 + i); put(x, pluck(r, p, .9, .5, .2), at, -13)
    for i, p in enumerate(sung): put(x, pan(voice(r, p * (1 + r.normal(0, .002)), [(0, "u"), (.5, "A"), (1.5, "u")], 1.5, True, .2, .5, .005) * curve([(0, 0), (.4, 1), (.7, .7), (1.5, 0)], 1.5, "smooth"), (i - 1) * .7), .34, -8)
    return end(box(echo(x, room(**MARBLE), .34), .08, .75), 2.15, .9)
@sound("hc_sting_legions", "hc", loud=-21, takes=3)
def sting_legions(r, k):
    """Two plates of steel run together and meet at .2 with one stamp. Two covered drums, then the plates are dragged apart."""
    s = 1.8; x = blank(s); a = scrape(r, .2, 420 + 50 * k, 900, 110) * curve([(0, .45), (.17, 1), (.2, .6)], .2)[:, None]; put(x, pan(a, -.4), 0, -4); put(x, pan(speed(a, 1.07), .4), .008, -4)
    put(x, drum(r, 56, .5, .8, .7, 1, .6), .2, -4); put(x, metal(r, 171 + 14 * k, .8, 26, .5, .25, .4, .0005), .2, -2); put(x, metal(r, 437 - 31 * k, .6, 18, .55, .2, .6, .0003), .202, -6); put(x, band(noise(.12, r, -2), 300, 5200) * decay(.12, .09, .0005)[:, None], .2, 2); put(x, metal(r, 297, .35, 14, .4, .4, .4), .226, -11)
    for at, v in ((.40, -9), (.53 - .02 * k, -7)): put(x, low(drum(r, 92, .3, .3, .3, 1, .5), 900, 1), at, v)
    b = scrape(r, .34, 610 - 40 * k, 330, 62) * curve([(0, 0), (.03, .9), (.2, .7), (.34, 0)], .34)[:, None]; put(x, pan(b, -.55), .605, -5); put(x, pan(speed(b, .93), .55), .615, -6); put(x, radio(static(r, .5, 500, 3800)) * decay(.5, .6, .02)[:, None], .22, -27); return end(box(echo(x, room(**STEEL), .28), .08, .8), 1.75, .7)
@sound("hc_sting_circuit", "hc", loud=-22, takes=3)
def sting_circuit(r, k):
    """A blade is drawn in a circle around the listener, two razors cross at .4, silver runs down, and the whole arena takes a breath as the eye opens."""
    s = 2.0; x = blank(s); m = .44; t = time(m); g = np.linspace(0, m, 256); f = curve([(0, 760), (.34, 1450 + 90 * k), (m, 1300)], g, "smooth"); lines = [(q, r.uniform(.4, 1)) for q in (1, 1.53, 2.07, 2.66, 3.3, 4.2, 5.4)]
    steel = shape(noise(m, r, 0, False), lambda q, u: sum(a * peak(q, np.interp(u, g, f) * c, .011) for c, a in lines) + .035 * peak(q, np.interp(u, g, f) * 3.4, .9), 2048); steel = norm(steel) * curve([(0, .12), (.06, .45), (.36, 1), (m, 0)], m) * (1 + .4 * drift(m, 70, r)); put(x, pan(steel, .85 * np.sin(2 * np.pi * t / m * (1 if k % 2 else -1))), 0, -9)
    put(x, clash(r, 1010 + 95 * k, 1.1, .5, .7), .4, -4); put(x, drum(r, D3, .3, .3, .2, 1, .3), .4, -13); run = [(A6, F6, D6, A5, F5, D5), (D5, A5, F5, D6, A5, F6), (F6, D6, E6, C6, A5, D5)][k]
    for i, p in enumerate(run): at = .43 + .034 * i * (1 + .1 * i); put(x, pan(pluck(r, p, .9, .8, .3), r.uniform(-.7, .7)), at, -5 - i * .6); put(x, glass(r, p, .7, .3), at, -15)
    for i, p in enumerate((D3, A3)): put(x, strings(r, p, .9, 8, .02, .6, .4), .4, -13)
    gasp = sum(pan(shape(noise(.42, r, -1, False), lambda f, u, q=r.uniform(.8, 1.35): peak(f, (620 + 1500 * u) * q, .28) + .6 * peak(f, (1900 + 1200 * u) * q, .22) + .15 * peak(f, 4200 * q, .5), 512) * curve([(0, 0), (.05 + .05 * r.random(), .6), (.27, 1), (.33 + .05 * r.random(), 0), (.42, 0)], .42), r.uniform(-.9, .9)) for _ in range(14)); put(x, norm(gasp), .575, -10)
    for _ in range(9): lady = r.random() < .6; d = r.uniform(.24, .34); put(x, pan(low(voice(r, (r.uniform(250, 340) if lady else r.uniform(140, 190)) * curve([(0, .85), (d, 1.35)], d), [(0, "@"), (d, "a")], d, lady, .15, 2.6) * curve([(0, 0), (d * .7, 1), (d, 0)], d, "smooth"), 3200, 1), r.uniform(-.9, .9)), .575 + r.uniform(0, .05), -23)
    return end(box(echo(x, room(**ARENA), .26), .08, .85), 1.95, .8)
@sound("hc_sting_net", "hc", loud=-24, takes=3)
def sting_net(r, k):
    """A line that is being tapped: static, eleven dry keys, a scratch, nothing at all for a moment, and then a thin tone that cannot hold its pitch."""
    x = blank(1.5); put(x, static(r, .69, 380, 4600, .9, 14) * curve([(0, .9), (.05, .5), (.4, .45), (.69, .75)], .69)[:, None], 0, -9); put(x, relay(r, .7), 0, -9)
    for i in range(11): at = .2 + .033 * i + r.normal(0, .0028) * (i > 0); put(x, pan(key(r).mean(1), -.3 + .06 * i), at, -1 + r.uniform(-3, 0))
    put(x, scratch(r, .15), .4, -4); x = gate(x, [(0, 1), (.688, 1), (.692, 0), (9, 0)]); m = .55; w = 1 + .010 * np.sin(2 * np.pi * 5.3 * time(m) + k) + .012 * drift(m, 9, r) - .03 * np.exp(-time(m) / .03); tone = partials((D5, A4, F5)[k] * w, [1, .35, .5, .12, .2, .06, .08], m, r, .7) * (.8 + .2 * drift(m, 28, r)); hold = curve([(0, 0), (.003, 1), (.12, .75), (.34, .5), (m, 0)], m)
    y = pan(tone * .2) + .25 * static(r, m, 700, 4200, .5); x = put(gate(box(x, .1, .6), [(0, 1), (.69, 1), (.70, 0), (9, 0)]), box(radio(y, 420, 3900, 1.5) * hold[:, None], .1, .5), .78, -9); return end(x, 1.32, .3)
def key(r):
    """One stroke of a worn keyboard: the cap, the plate below it, and the way back up."""
    x = blank(.11); put(x, snap(r, r.uniform(1500, 2300), .012, .9, 1)); put(x, struck([(r.uniform(300, 420), .03, 1), (r.uniform(700, 950), .02, .5)], .08, r, .0005), .001, -4); put(x, snap(r, r.uniform(2300, 3000), .008, .2, .6), r.uniform(.028, .04), -14); return x
def scratch(r, seconds, tone=2100):
    """A fast stroke of a pen or a brush: rough friction that speeds up and stops."""
    u = time(seconds) / seconds; v = np.sin(np.pi * u ** .8) ** .8; g = np.linspace(0, seconds, 256); y = shape(noise(seconds, r, -1), lambda f, t: peak(f, tone * (.55 + .8 * np.interp(t, g, np.sin(np.pi * (g / seconds) ** .8))), .55) + .2 * peak(f, 420, .5), 512) * (v * (1 + .7 * drift(seconds, 130, r)))[:, None]; return norm(y, -3)

# ---------------------------------------------------------------- from one story to the next: the picture changes at .13

@sound("hc_cut_society", "hc", loud=-33, takes=2)
def cut_society(r, k): x = blank(.6); y = shape(noise(.42, r, -2), lambda f, t: peak(f, 1300 + 5200 * t, .75), 512) * curve([(0, .12), (.13, 1), (.22, .45), (.42, 0)], .42, "smooth")[:, None]; put(x, norm(y), 0, -8); put(x, glass(r, (D6, A5)[k], .5, 1), .12, -15); put(x, glass(r, (A6, F6)[k], .4, 1), .135, -21); put(x, drum(r, 120, .15, 0, .1, 1, .2), .12, -19); return end(box(x), .5, .3)
@sound("hc_cut_legions", "hc", loud=-30, takes=2)
def cut_legions(r, k):
    """The squelch of a radio: the key is pressed, the line hisses, and is cut off."""
    x = blank(.6); m = .19 - .04 * k; y = radio(static(r, m, 600, 4200, .9, 30), 480, 3600, 2.4) * curve([(0, .5), (.03, 1), (m * .7, .7), (m, 1)], m)[:, None]; put(x, gate(y, [(0, 1), (m - .004, 1), (m, 0)]), .012, -4); put(x, snap(r, 1250, .012, .6, 1)); put(x, snap(r, 900 + 250 * k, .015, .8, 1), m + .012, -2)
    p = pulse(np.full(n(.05), 1180. - 260 * k), .3) * decay(.05, .05); put(x, radio(pan(p), 480, 3600), m + .014, -16); return end(box(echo(x, room(**STEEL), .1)), .42, .2)
@sound("hc_cut_circuit", "hc", loud=-31, takes=2)
def cut_circuit(r, k): x = blank(.7); put(x, whoosh(r, .27, 900, 5200 - 900 * k, 1900, .46, .5, -1.5, .3, (-.6, .6) if k == 0 else (.6, -.6))); put(x, scratch(r, .09, 1700) * curve([(0, 1), (.09, .4)], .09)[:, None], 0, -13); put(x, snap(r, 2300, .01, .3, 1), 0, -19); put(x, metal(r, 2150 + 240 * k, .4, 9, .5, .2, .3), .125, -14); put(x, snap(r, 1500, .02, .8, .5), .125, -13); return end(box(echo(x, room(**ARENA), .06)), .5, .25)
@sound("hc_cut_net", "hc", loud=-30, takes=2)
def cut_net(r, k):
    """A dirty tear, and whatever was on the line sinks as if a thumb lay on the reel."""
    s = .4; x = blank(.7); put(x, rip(r, .3, 210 - 50 * k, 32, 3600, 420) * decay(.3, .7, .002)[:, None], 0, -2); f = curve([(0, 760 + 150 * k), (.1, 420), (s, 62)], s, "exp") * (1 + .03 * drift(s, 25, r)); y = drive(partials(f, [1, .6, .5, .3, .3, .2, .1], s, r, .6) * .4 + .2 * noise(s, r, -1, False), 3) * curve([(0, .3), (.1, 1), (s, 0)], s); put(x, radio(pan(y), 260, 3000, 1.5), .02, -7); put(x, snap(r, 700, .02, 1, .8), .13, -8); return end(box(x), .48, .2)
@sound("hc_static", "hc", loud=-26, loop=True)
def static_(r, k):
    """The noise of a broadcast through a small loudspeaker. The mains hum in it fits into the loop, everything else has no shape that one could know again."""
    s = 8; x = ring(static(r, s + 2.5, 330, 5400, .55, 15), s, 2.0); t = time(s); hum_ = sum(a * np.sin(2 * np.pi * f * t + r.random() * 6) for f, a in ((100, .5), (200, 1), (300, .7), (500, .5), (700, .3))); return around(norm(x, -4) + pan((hum_ * .018 * breath(s, r, .5, 1, 1, 9)).astype(np.float32)), lambda y: box(bell(y, 900, 3, 1), .1, .6, 7000))

# ---------------------------------------------------------------- the headline arrives on the plate of its channel: it glides fast at first and settles

def stone(r, pitch, ring_=.09, soft=.5):
    """A block of marble that touches marble: a dense, short, dull chord and a little grit."""
    x = struck([(pitch * q * r.uniform(.99, 1.01), ring_ * d, a) for q, d, a in ((1, 1.4, 1), (1.62, 1.1, .8), (2.41, .8, .6), (3.3, .6, .5), (4.7, .4, .35), (6.9, .25, .25 * (1.5 - soft)))], ring_ * 3, r, .0006 + .0012 * soft, .3); return norm(put(x, band(noise(.03, r, -2), 200, 5500 - 3000 * soft) * decay(.03, .025, .0008)[:, None], 0, 6), -2)
@sound("hc_plate_society", "hc", loud=-32, takes=2)
def plate_society(r, k):
    """A slab of marble glides in and comes to rest at .30."""
    x = blank(.9); y = scrape(r, .3, 330 - 40 * k, 210, 95, 7, .5) * curve([(0, .1), (.05, 1), (.16, .55), (.3, .08)], .3, "smooth")[:, None]; put(x, pan(low(y, 3800, 1), .1 * (1 - 2 * k)), 0, -7); put(x, stone(r, 228 + 24 * k, .10, .6), .295, 0); put(x, drum(r, 84, .25, .1, .1, 1, .2), .296, -6); put(x, stone(r, 410, .05, .8), .325 + .012 * k, -13); return end(box(echo(low(x, 7500), room(**MARBLE), .12), .1), .85, .45)
@sound("hc_plate_legions", "hc", loud=-30, takes=2)
def plate_legions(r, k):
    """A plate of steel shoots in from the right, stops hard at .23, and its bolts rattle."""
    x = blank(.9); y = scrape(r, .23, 700 + 60 * k, 520, 150, 9, .5) * curve([(0, .2), (.03, .9), (.2, .6), (.23, .3)], .23)[:, None]; put(x, (y.mean(1)[:, None] * pan(np.ones(len(y)), curve([(0, .9), (.23, .05)], .23))).astype(np.float32), 0, -7); put(x, metal(r, 262 - 24 * k, .42, 20, .42, .3, .4, .0003), .23, 0); put(x, drum(r, 88, .2, .6, .3, 1, .5), .23, -5); put(x, snap(r, 1150, .025, .8, 1), .23, -4)
    for i in range(5 + k): put(x, pan(snap(r, r.uniform(1500, 2900), .03, .3, .5).mean(1), r.uniform(-.5, .5)), .262 + .034 * i * (1 + .12 * i) + r.uniform(-.006, .006), -11 - 2.6 * i)
    return end(box(echo(x, room(**STEEL), .13), .1), .8, .4)
@sound("hc_plate_circuit", "hc", loud=-32, takes=2)
def plate_circuit(r, k):
    """Silver opens from the middle to both sides, and two small bells of silver answer."""
    x = blank(1.2)
    for side in (-1, 1): a = whoosh(r, .34, 1500, 4200, 2200, .3, .45, -1, .3, (0, .9 * side)); put(x, a, 0, -13)
    y = scrape(r, .28, 1900, 2500, 240, 8, .3) * curve([(0, .2), (.06, 1), (.28, 0)], .28)[:, None]; put(x, y, 0, -20); put(x, snap(r, 820, .03, .8, .5), .10, -9)
    for at, p, v in ((.105, (D6, F6)[k], -4), (.192, (A6, D6 * 2)[k], -6)): put(x, struck([(p * q * r.uniform(.999, 1.001), d, a) for q, d, a in ((1, .8, 1), (1.004, .7, .6), (2.76, .35, .4), (5.40, .18, .16), (.5, .3, .15))], .9, r, .0012, .3), at, v - 6)
    return end(box(echo(low(x, 9500), room(**ARENA), .1), .1, .85), .95, .5)
@sound("hc_plate_net", "hc", loud=-32, takes=2)
def plate_net(r, k):
    """A strip of tape is torn off its roll and pressed on with a thumb, a brush writes, keys tick."""
    x = blank(1.1); put(x, high(rip(r, .15, 420, 260, 3600, 2500), 500) * curve([(0, .5), (.12, 1), (.15, 0)], .15)[:, None], 0, -6); put(x, snap(r, 1700, .012, .3, 1), .147, -5); put(x, drum(r, 150, .1, .2, .1, 1, .5), .225, -5); put(x, crumple(r, .1, 30), .222, -9)
    for i, at in enumerate((.33, .405, .47 + .02 * k)): put(x, pan(scratch(r, r.uniform(.055, .085), 1500 + 260 * (i % 2)).mean(1), -.3 + .3 * i), at, -7)
    put(x, scratch(r, .16, 1150), .60, -8)
    for i in range(6): put(x, pan(key(r).mean(1), .1 + .08 * i), .52 + .056 * i + r.uniform(-.008, .008), -10 + r.uniform(-3, 0))
    return end(box(x, .12), .95, .15)
def crumple(r, seconds, grains=60, lowest=1400, highest=7000):
    """Paper: many small dry folds, and the soft friction between them."""
    out = blank(seconds + .05)
    for _ in range(int(grains * seconds * 10)): d = r.uniform(.0008, .005); s = band(noise(d * 4 + .002, r, -1, False), lowest * r.uniform(.6, 1.6), highest * r.uniform(.5, 1.2)); put(out, pan(s * np.exp(-np.arange(len(s)) / SR / d), r.uniform(-.5, .5)), r.uniform(0, seconds), r.uniform(-26, 0))
    return norm(out[:n(seconds)] + .25 * norm(band(noise(seconds, r, -2), 500, 5000) * (.5 + .5 * drift(seconds, 40, r))[:, None], -8), -3)

# ---------------------------------------------------------------- the Rising breaks in

def growl(r, seconds, pitch=D2 / 2, open_=900, dirt=4.0):
    """The drone of the pirates: three worn oscillators of the same tone and its fifth, driven until they crack."""
    m = n(seconds); f = lambda q, w=.004: pitch * q * (1 + w * drift(seconds, 3, r)); x = sum(a * saw(f(q), r.random()) for q, a in ((1, .8), (2.008, .8), (1.994, .7), (3, .45), (4.02, .3))) + .5 * noise(m, r, -3, False); glow = .82 + .18 * np.sin(5.2 * time(seconds)); g = np.linspace(0, seconds, 512); w = np.interp(g, time(seconds), glow)
    x = drive(low(x, open_ * 1.6, 2) * .5, dirt); return norm(bell(shape(pan(x), lambda q, t: 1 / (1 + (q / (open_ * np.interp(t, g, w) ** 3 * 1.6)) ** 2.6), 1024), 320, 4, .8), -3)
def heart(r, hard=.4):
    """Two beats of a heart, as one hears one's own."""
    x = blank(.75); put(x, drum(r, 52, .45, hard, .5, 1, .1)); put(x, low(noise(.09, r, -2), 420) * decay(.09, .08, .004)[:, None], 0, 4); put(x, drum(r, 61, .35, hard * .7, .4, 1, .1), .25, -5); return x
@sound("hc_break_in", "hc", loud=-19)
def break_in(r, k):
    """The line is ripped away: a tearing burst, a blink of the roar, a held breath, and at .62 the drone. The heart beats at the pace of the red glow, somebody writes in a hurry, and far behind many people hum."""
    s = 5.4; x = blank(s); put(x, relay(r, 1.1), 0, -2); put(x, rip(r, .23, 230, 90, 4200, 900), 0, 5); put(x, norm(static(r, .5, 260, 5600, 1, 30)) * curve([(0, 1), (.21, .7), (.22, .2), (.34, .5), (.5, 0)], .5)[:, None], 0, -3); put(x, fade(growl(r, .12, D2 / 2, 1700, 7), .002, .004), .22, 2); put(x, rip(r, .17, 120, 40, 2400, 500) * decay(.17, .25, .002)[:, None], .34, -4)
    air = shape(noise(.2, r, -1), lambda f, t: peak(f, 900 + 3600 * t, .35) + .5 * peak(f, 2300, .3), 512) * np.hanning(n(.2))[:, None]; put(x, norm(air), .40, -17)
    d = growl(r, 3.6, D2 / 2, 1250, 5) * curve([(0, 0), (.004, 1), (.35, .72), (3.3, .85), (3.4, 1), (3.6, 0)], 3.6)[:, None]; put(x, d, .62, -6); put(x, drum(r, 46, .9, .5, 1.0, 1, .3), .62, 0); put(x, metal(r, 97, .9, 20, .3, .3, .4), .62, -10)
    for at, v in ((1.44, -3), (2.65, -3)): put(x, heart(r, .5), at, v)
    at = .75
    while at < 2.06: d = r.uniform(.035, .10); put(x, pan(scratch(r, d, r.uniform(1500, 2500)).mean(1), -.5 + .7 * (at - .75) / 1.35), at, -11 + r.uniform(-4, 0)); at += d + r.choice([.004, .012, .05], p=[.5, .35, .15])
    h = hummed(r, [(0, D4), (.75, F4), (1.45, E4), (2.1, A3)], 3.35, 34, .9, .45, .09, "m", .2) * curve([(0, 0), (.5, .8), (2.4, 1), (3.0, 1), (3.35, 0)], 3.35, "smooth")[:, None]; put(x, echo(far(norm(h), 25), room(2.6, .5, .8, .03, "hc tunnel"), .9), .85, -2)
    x = gate(x, [(0, 1), (4.02, 1), (4.05, .0), (9, 0)]); put(x, rip(r, .42, 60, 210, 900, 4300) * curve([(0, .5), (.25, 1), (.42, 0)], .42)[:, None], 3.80, 2); put(x, fade(growl(r, .12, D2 / 2, 1500, 7), .002, .004), 4.08, -3); put(x, norm(static(r, .8, 300, 5000, 1, 24)) * curve([(0, .8), (.2, 1), (.45, .3), (.8, 0)], .8)[:, None], 4.0, -10); put(x, relay(r, .8), 4.38, -8)
    return end(box(x, .14, .75, 10000, 34), 4.85, .35)
@sound("hc_break_end", "hc", loud=-25)
def break_end(r, k):
    """Somebody finds the right switch: a relay slams, the drone is choked, the static falls together."""
    x = blank(1.1); put(x, relay(r, 1.25, .027), 0, 1); put(x, metal(r, 310, .3, 16, .45, .3, .3), .002, -8); f = curve([(0, D2), (.3, 24)], .3, "exp"); put(x, pan(drive(partials(f, [1, .8, .7, .5, .4, .3, .2, .2], .3, r, .3), 4)) * decay(.3, .35, .002)[:, None], .01, -5)
    g = np.linspace(0, .6, 256); y = shape(static(r, .6, 280, 5600, .8, 20), lambda f, t: 1 / (1 + (f / (6500 * 10 ** (-1.35 * np.clip(t / .5, 0, 1)))) ** 4), 512) * curve([(0, 1), (.12, .6), (.4, .16), (.6, 0)], .6)[:, None]; put(x, y, .006, -4); put(x, snap(r, 1500, .02, .5, .6), .46, -14); return end(box(x), .82, .3)
@sound("hc_taken", "hc", loud=-36, loop=True)
def taken(r, k):
    """The news goes on, but it is not safe any more: a second carrier below it, a slow pulse of the red light, and now and then two tones that somebody hums and does not finish."""
    s = 20; t = time(s); near = lambda f: round(f * s) / s; w = sum(a * np.sin(2 * np.pi * near(f) * t + .9 * np.sin(2 * np.pi * 7 * t / s) + r.random() * 6) * breath(s, r, .3, 1) for f, a in ((D2, .5), (D3, .7), (D3 * 1.0085, .5), (A3, .35), (D4 * 1.004, .3), (A4, .16), (D5 * 1.006, .1), (1330, .07))); pulse_ = .55 + .45 * np.clip(np.sin(2 * np.pi * 16 * t / s), 0, 1) ** 2; x = pan(drive((w * .35 * pulse_).astype(np.float32), 2.2))
    bed = ring(static(r, s + 3.0, 300, 2600, .35, 3), s, 2.5) * breath(s, r, .15, 1, 1, 6)[:, None]; y = blank(s + 6)
    for i, (at, tune) in enumerate(((1.2, (D4, F4)), (6.3, (E4, C4)), (10.9, (A3, D4)), (16.1, (F4, E4)))): m = r.uniform(2.2, 3.0); h = hummed(r, [(0, tune[0]), (m * .45, tune[1])], m, 5, .7, .3 + .1 * i, .06) * curve([(0, 0), (m * .3, 1), (m * .6, .7), (m, 0)], m, "smooth")[:, None]; put(y, echo(h, room(2.6, .5, .8, .03, "hc tunnel"), 1.2, .15), at + r.uniform(-.4, .4), r.uniform(-4, 0))
    return quietly(around(norm(x, -11) + norm(bed, -14) + norm(squeeze(wrap(y, s), -20, 2.5), -9), lambda z: box(low(z, 3400, 1), .15, .7)))
def quietly(x, reach=None):
    """Turns a loop so that it begins in its quietest moment, at most reach seconds away. A file that begins in the middle of a loud wave clicks a little, however well the wave fits."""
    e = np.abs(x).max(1) + 12 * np.abs(np.diff(x, axis=0, prepend=x[-1:])).max(1); c = np.concatenate([e[-240:], e, e[:240]]); w = np.convolve(c, np.ones(481) / 481, "valid")
    if reach: w[n(reach):-n(reach)] = 9
    return np.roll(x, -int(np.argmin(w)), axis=0)

# ---------------------------------------------------------------- small deeds at the box

def hands(r, seconds, people, start=0.0, stop=None):
    """A few people clap because a lamp tells them to: they begin together and stop together."""
    out = blank(seconds)
    for _ in range(people):
        at, pace, f = start + r.uniform(0, .07), r.uniform(4.0, 5.4), r.uniform(800, 1900); c = pan(band(noise(.06, r, -.5, False), f * .55, f * 2.3) * decay(.06, .03, .0005) + .5 * band(noise(.06, r, -2, False), 220, 650) * decay(.06, .025), r.uniform(-.8, .8)); far_ = r.uniform(-9, 0)
        while at < (stop or seconds) + r.uniform(-.05, .05): put(out, c, at, far_ + r.uniform(-4, 0)); at += r.uniform(.92, 1.08) / pace
    return norm(out, -4)
@sound("hc_gift", "hc", loud=-27)
def gift(r, k):
    """The player owns the channels: a harp runs up in sugar, strings swell a little too sweetly, a few hands clap on command."""
    x = blank(2.6)
    for i, p in enumerate((F4, A4, C5, D5, F5, A5, C6, D6, F6)): put(x, pan(pluck(r, p, 1.4, .55, .15), -.6 + .15 * i), .042 * i * (1 - .02 * i) + r.uniform(0, .004), -7 + i * .4)
    for p, v in ((F3, -10), (C4, -9), (A4, -8), (D5, -9), (F5, -10)): put(x, strings(r, p, 1.25, 9, .28, .55, .55, .007), .22, v)
    for at, p in ((.36, C6 * 2), (.52, A5 * 2), (.68, F6)): put(x, glass(r, p, .8, .5), at, -19)
    put(x, echo(far(hands(r, .95, 9, 0, .8), 14), room(**ARENA), .3), .82, 4); return end(box(echo(x, room(**ARENA), .14), .1, .8), 2.0, .6)
@sound("hc_archive", "hc", loud=-29, takes=2)
def archive(r, k):
    """A spool runs past the head: a gabble of old programs, a ratchet that changes its pace, and a touch of glass. Take one runs backwards and slows down, take two runs forwards and gets away."""
    s = .36; t = time(s); v = curve([(0, .5), (.08, 1), (s, .22)] if k == 0 else [(0, .3), (.25, 1), (s, .85)], s, "smooth"); old = np.concatenate([talk(r, 1.6, False, .4), talk(r, 1.2, True, .4)]); y = speed(old, v * (6.2 + k)); y = y if k else y[::-1]; x = blank(.8); put(x, radio(pan(y[:n(s)]), 500, 5200) * fade(np.ones(min(len(y), n(s)), np.float32), .01, .05)[:, None], 0, -9)
    p = np.cumsum(20 + 95 * v) / SR; i = np.flatnonzero(np.diff(np.floor(p))) / SR
    for at in i: put(x, pan(snap(r, r.uniform(2100, 2500), .008, .5, .8).mean(1), .3 * (1 if k else -1)), at, -11 + r.uniform(-3, 0))
    put(x, shape(noise(s, r, -2), lambda f, u: peak(f, 500 + 1500 * np.interp(u, t, v), .5), 512) * v[:, None], 0, 2); put(x, snap(r, 760, .03, 1, .6), s - .005, -6); put(x, glass(r, (A5, D6)[k], .45, .7), s - .005, -14); return end(box(x), .58, .22)
@sound("hc_stop", "hc", loud=-32)
def stop(r, k): x = blank(.4); put(x, snap(r, 210, .05, 1, .15)); put(x, drum(r, 118, .16, .05, .15, 1, .5), 0, -3); put(x, snap(r, 330, .03, .8, .1), .028, -10); return end(box(low(x, 1900), .1), .3, .2)
@sound("hc_hold", "hc", loud=-31)
def hold(r, k): x = blank(.35); put(x, snap(r, 1250, .02, .5, .7), 0, -5); put(x, snap(r, 610, .04, 1, .5), .036); put(x, drum(r, 150, .1, .2, .1, 1, .4), .036, -9); return end(box(low(x, 8000), .1), .26, .18)
@sound("hc_go", "hc", loud=-31)
def go(r, k): x = blank(.35); put(x, snap(r, 660, .03, .9, .5)); put(x, snap(r, 1480, .03, .5, .6), .042, -2); put(x, struck([(1480, .09, 1), (2230, .06, .4)], .12, r, .002), .044, -19); return end(box(low(x, 9000), .1), .26, .18)
@sound("hc_ticker", "hc", loud=-36, takes=3)
def ticker(r, k):
    """The line of short news: a burst of a teleprinter, in letters and gaps, over its small motor."""
    x = blank(.6); put(x, band(partials(np.full(n(.36), 118.), [.3, 1, .6, .7, .4, .3, .2], .36, r, .8), 200, 1800)[:, None] * curve([(0, .4), (.05, 1), (.28, .8), (.36, 0)], .36)[:, None] * np.ones((1, 2)), 0, -26); at = 0
    for i in range(8 + k): put(x, pan(key(r).mean(1), -.3 + .07 * i), at, r.uniform(-4, 0)); put(x, struck([(3300 * r.uniform(.97, 1.03), .015, 1), (4700, .01, .5)], .03, r, .0004), at + .004, -15); at += .031 + (.03 if (i * 5 + k * 3) % 4 == 0 else 0) + r.uniform(-.002, .003)
    return end(box(low(x, 8000), .12), .46, .12)
@sound("hc_marker", "hc", loud=-32)
def marker(r, k):
    """A fat pen goes three times around on glass and squeaks a little where it hurries, then the two strokes of an arrow. The rubbing carries the sound, the squeak only colors it."""
    def pen(d, turns, high_):
        t = time(d); u = t / d; go_ = .5 - .5 * np.cos(2 * np.pi * turns * u + .8); e = np.minimum(1, u * 14) * np.minimum(1, (1 - u) * 9) * (.35 + .65 * go_); f = high_ * (1 + .22 * go_ + .05 * drift(d, 25, r)); g = np.linspace(0, d, 256); w = np.interp(g, t, f)
        rub = shape(noise(d, r, -1, False), lambda q, a: peak(q, np.interp(a, g, w) * 2.3, .6) + .7 * peak(q, 460, .4), 512); slip = saw(f, 0) * (.55 + .45 * drift(d, 16, r)) * go_ ** 1.5; slip = band(slip, high_ * .8, high_ * 4.5) * (.7 + .3 * drift(d, 90, r)); return pan((norm(rub, -4) + .42 * slip) * e, .3 * np.sin(2 * np.pi * turns * u))
    x = blank(1.4); put(x, pen(.70, 3, 700)); put(x, pen(.13, .5, 760), .80, -1); put(x, pen(.11, .5, 850), .95, -1); put(x, snap(r, 900, .02, .8, .4), 0, -10); put(x, snap(r, 1000, .02, .8, .4), .80, -10); return end(box(bell(x, 1350, 4, 3), .2), 1.15, .12)

# ---------------------------------------------------------------- outside of the box: the quiet office of the Politico

@sound("hc_papers", "hc", loud=-28)
def papers(r, k):
    """A thick stack of reports is laid on a desk of wood, and squared up with three small knocks on its edges."""
    x = blank(1.1); put(x, crumple(r, .1, 40), 0, -13); put(x, low(noise(.12, r, -3), 900) * decay(.12, .10, .004)[:, None], .012, 8); put(x, drum(r, 96, .22, .05, .15, 1, .6), .014, -4); put(x, struck([(172, .13, 1), (293, .09, .6), (468, .06, .4)], .3, r, .001), .014, -7); put(x, crumple(r, .16, 26, 1000, 5000), .03, -15)
    for at, v, w in ((.31, -7, -.3), (.43, -10, -.2), (.60, -8, .3)): put(x, crumple(r, .05, 70, 1100, 5200), at - .022, v - 6); put(x, pan(snap(r, 310 * r.uniform(.9, 1.1), .035, 1, .5).mean(1), w), at, v); put(x, struck([(172, .09, 1), (293, .06, .6)], .2, r, .001), at, v - 6)
    return end(table(high(low(x, 9000, 1), 55), .15), .85, .25)
@sound("hc_papers_off", "hc", loud=-30)
def papers_off(r, k):
    """The stack is lifted, and one sheet slides after it."""
    x = blank(.9); put(x, crumple(r, .16, 55, 900, 5200) * curve([(0, .4), (.06, 1), (.16, 0)], .16)[:, None], 0, -5); put(x, struck([(190, .06, 1), (330, .04, .6)], .15, r, .001), .004, -10); y = shape(noise(.3, r, -1.5), lambda f, t: peak(f, 1100 + 2600 * np.clip(t / .3, 0, 1), .75) + .3 * peak(f, 520, .4), 512) * curve([(0, 0), (.05, .7), (.2, 1), (.3, 0)], .3, "smooth")[:, None] * (.75 + .25 * drift(.3, 60, r))[:, None]; put(x, norm(y), .15, -9); put(x, crumple(r, .07, 40), .42, -15); return end(table(x), .62, .15)
@sound("hc_politico", "hc", loud=-28, takes=3)
def politico(r, k):
    """A card is pushed over a wooden desk, and a finger taps on it. No electronics at all: this one does not lie."""
    d = (.24, .29, .20)[k]; x = blank(.95); u = time(d) / d; e = np.sin(np.pi * u ** .7) ** .7; g = np.linspace(0, d, 200); y = shape(noise(d, r, -2), lambda f, t: (.6 * peak(f, 240, .25) + .8 * peak(f, 610, .3) + peak(f, 1500 + 1500 * np.sin(np.pi * np.clip(t / d, 0, 1) ** .7), .7)) * np.minimum(1, (f / 180) ** 2), 512) * (e * (1 + .35 * drift(d, 95, r)))[:, None]; put(x, pan(norm(y, -4), curve([(0, .35), (d, .05)], d)), 0, -8); put(x, snap(r, 640, .02, 1, .4), d - .01, -13)
    for at, v in (((d + .11, 0), (d + .235, -4)), ((d + .13, 0),), ((d + .09, -3), (d + .20, 0)))[k]: put(x, struck([(205 * r.uniform(.97, 1.03), .05, 1), (342 * r.uniform(.98, 1.02), .045, .9), (560, .035, .7), (910, .022, .4)], .2, r, .0012), at, v - 2); put(x, low(noise(.02, r, -1), 2600) * decay(.02, .014, .0015)[:, None], at, v + 3)
    return end(table(low(x, 9500, 1), .13), .66, .2)

# ---------------------------------------------------------------- the program on the map, turn by turn

def felt(r, pitch, seconds=1.4, bronze=.4):
    """One low stroke with a soft hammer: skin below, warm bronze above it, so that small loudspeakers have something to say too."""
    x = drum(r, pitch, seconds, .12, .12, 1, .25); put(x, bell_tone(r, pitch * 2, seconds * 1.6, 1), .001, todb(bronze) - 3); return put(x, low(noise(.05, r, -2), 800) * decay(.05, .04, .003)[:, None], 0, 2)
def wing(r, pitch, seconds=1.5):
    """A tone of the signature: glass with a soft edge, a harp string inside it, and its own octave that comes a little later."""
    x = blank(seconds); put(x, glass(r, pitch, seconds, .75), 0, -2); put(x, pluck(r, pitch, seconds * .8, .45, .1), 0, -9); put(x, glass(r, pitch * 2.002, seconds * .6, .9), .012, -15); return x
@sound("hc_live_open", "hc", loud=-22, takes=3)
def live_open(r, k):
    """The signature of the HC. One low stroke, three wings of glass (D F A), a chord as warm as a lamp that is over at 1.25. There the static swells, a switch falls, and the map lies open."""
    x = blank(3.2); put(x, felt(r, D2, 1.3), 0, -4); chord, base = [((D3, A3, D4, F4), D2), ((D3, A3, D4, F4, C5), BB2 / 2), ((D3, F3, A3, D4, E4), D2)][k]
    for i, (at, p, w) in enumerate(((.18, D5, -.45), (.32, F5, .45), (.46, A5, 0))): put(x, pan(wing(r, p, 1.7).mean(1), w), at, -3.5 + i * 1.3)
    for i, p in enumerate(chord): w = (i / (len(chord) - 1) - .5) * 1.1; put(x, strings(r, p, 1.12, 7, .30, .48, .32), .30, -11); put(x, horns(r, p, 1.0, 3, .28, .35, .42) * np.minimum(1, np.arange(n(1.03)) / n(.2))[:, None], .36, -14); put(x, pan(voice(r, p * (2 if p < D4 else 1), [(0, "u"), (1.1, "O")], 1.1, True, .12, .35, .004) * curve([(0, 0), (.45, 1), (.75, .8), (1.1, 0)], 1.1, "smooth"), w), .34, -17)
    put(x, strings(r, base, 1.1, 5, .25, .5, .25), .30, -15); x = box(echo(x, room(**MARBLE), .30), .06, .9)
    m = .56; hiss_ = static(r, m, 420, 5200, .25, 16) * curve([(0, 0), (.10, .10), (.215, 1), (.222, .55), (.36, .16), (m, 0)], m)[:, None]; put(x, box(hiss_, .08, .7), 1.03, -13); put(x, box(relay(r, .72 + .04 * k, .017), .1), 1.25, -12); return end(x, 2.6, 1.0)
@sound("hc_live_black", "hc", loud=-25)
def live_black(r, k):
    """The same with black screens: the low stroke stands alone, and a choir hums behind closed lips, very politely."""
    x = blank(3.2); put(x, felt(r, D2, 1.7, .3), 0, -2)
    for i, (p, v) in enumerate(((D3, 0), (A3, -1), (D4, -2), (F4, -4), (EB3 * 2, -15))): put(x, hummed(r, [(0, p)], 2.0, 4, .7, 0 if p < D4 else 1, .05) * curve([(0, 0), (.45, 1), (1.2, .75), (2.0, 0)], 2.0, "smooth")[:, None], .22, v - 8) if p >= D4 else put(x, hummed(r, [(0, p * 2)], 2.0, 4, .7, 0, .05) * curve([(0, 0), (.5, 1), (1.3, .8), (2.0, 0)], 2.0, "smooth")[:, None], .18, v - 7)
    return end(box(echo(x, room(**MARBLE), .28), .1, .85, 5200), 2.5, .8)
@sound("hc_live_cut", "hc", loud=-31, takes=4)
def live_cut(r, k):
    """A cut to the next story: one small clean switch, and a puff of static that is gone in a third of a second."""
    q = 2 ** ((k - 1.5) / 12); x = blank(.6); put(x, relay(r, .62 / q, .014), 0, -3); put(x, snap(r, 1350 * q, .018, .5, .7), 0, -6); y = shape(static(r, .34, 520, 5400, .3, 22), lambda f, t: 1 / (1 + (f / (6200 * 10 ** (-.75 * np.clip(t / .34, 0, 1)))) ** 3), 512) * curve([(0, .4), (.012, 1), (.10, .42), (.34, 0)], .34, "smooth")[:, None]; put(x, y, .003, -9); return end(box(x, .12), .42, .15)
@sound("hc_live_break", "hc", loud=-19)
def live_break(r, k):
    """The Rising steals the broadcast: a burst, one deep broken blow with the helmet at .3, a breath, and many voices as it clears."""
    x = blank(2.4); put(x, relay(r, 1.1), 0, -3); put(x, rip(r, .29, 240, 70, 4200, 900), 0, 0); put(x, norm(static(r, .95, 260, 5600, 1, 30)) * curve([(0, 1), (.27, .7), (.3, .25), (.45, .5), (.76, .42), (.95, 0)], .95)[:, None], 0, -8); d = growl(r, .62, D2 / 2, 1500, 6) * decay(.62, .85, .003)[:, None]; put(x, d, .3, 1); put(x, drum(r, 47, .7, .6, 1.0, 1, .4), .3, 1); put(x, metal(r, 104, .7, 22, .35, .3, .4), .3, -7)
    air = shape(noise(.2, r, -1), lambda f, t: peak(f, 900 + 3400 * t, .35) + .5 * peak(f, 2300, .3), 512) * np.hanning(n(.2))[:, None]; put(x, norm(air), .66, -13); h = hummed(r, [(0, D4), (.42, F4)], 1.15, 22, .9, .45, .05) * curve([(0, 0), (.18, 1), (.6, .8), (1.15, 0)], 1.15, "smooth")[:, None]; put(x, echo(far(norm(h), 15), room(2.6, .5, .8, .03, "hc tunnel"), .5), .74, -1); return end(box(x, .14, .75, 10000, 36), 2.0, .55)
@sound("hc_jolt", "hc", loud=-29, takes=3)
def jolt(r, k):
    """The line stutters: it is there, gone, there, in uneven pieces."""
    s = .19; bits = [((0, .045), (.062, .085), (.11, .18)), ((0, .02), (.035, .095), (.13, .185)), ((0, .07), (.088, .10), (.115, .13), (.145, .18))][k]; y = static(r, s, 300, 4800, 1, 40) + .5 * pan(drive(saw(np.full(n(s), (110., 92., 124.)[k])) * .5, 3)); g = np.zeros(n(s))
    for a, b in bits: g[n(a):n(b)] = r.uniform(.6, 1)
    x = blank(.4); put(x, y * low(g, 900, 1)[:, None]); put(x, snap(r, 800 + 200 * k, .015, 1, 1), 0, -3); return end(box(x, .1), .26, .08)
@sound("hc_off", "hc", loud=-28)
def off(r, k):
    """A picture tube falls together: its whistle drops in .17 s, the coil lets go with a dull thump, and suddenly there is only a small dry room, in which the glass still ticks."""
    s = .2; f = curve([(0, 7800), (.05, 5200), (.17, 240), (s, 120)], s, "exp"); y = sum(a * sine(f * q * (1 + .012 * drift(s, 40, r))) for q, a in ((1, .7), (.513, .5), (1.47, .25))) * (1 + .5 * drift(s, 60, r)) + .8 * shape(noise(s, r, 0, False), lambda q, t: peak(q, np.interp(t, time(s), f), .22), 256); x = blank(1.1); put(x, pan(low(y, 7000, 1)) * curve([(0, .25), (.02, .55), (.13, 1), (s, 0)], s)[:, None], 0, -15); put(x, static(r, .17, 500, 6000, .4) * curve([(0, .8), (.17, 0)], .17)[:, None], 0, -10)
    put(x, drum(r, 68, .3, .2, .7, 1, .5), .155, -4); put(x, struck([(148, .15, .8), (266, .13, 1), (411, .09, .7), (680, .05, .4)], .3, r, .0015), .157, -1); put(x, low(noise(.05, r, -2), 1400) * decay(.05, .04, .002)[:, None], .156, 6); put(x, snap(r, 1050, .02, .9, .7), .17, -9)
    for at, p, v in ((.36, 3100, -21), (.47, 2650, -25), (.66, 3400, -28)): put(x, struck([(p, .012, 1), (p * 1.7, .008, .5)], .05, r, .0004), at, v)
    return end(table(x, .3), .85, .3)
@sound("hc_on", "hc", loud=-29)
def on(r, k):
    """The tube wakes: a soft magnetic blow, crackle over the glass, and a whistle that climbs out of hearing."""
    s = .5; x = blank(.9); put(x, relay(r, .8), 0, -4); put(x, struck([(92, .25, 1), (171, .18, .8), (266, .1, .5)], .4, r, .006), .012, -4); put(x, crackle(r, .42, 90, 3400, .0009) * curve([(0, .4), (.06, 1), (.42, 0)], .42)[:, None], .01, -5); f = curve([(0, 190), (.06, 420), (.3, 5200), (s, 9000)], s, "exp"); y = sum(a * sine(f * q * (1 + .01 * drift(s, 30, r))) for q, a in ((1, .6), (.507, .5), (1.51, .2))) * (1 + .5 * drift(s, 50, r)) + shape(noise(s, r, 0, False), lambda q, t: peak(q, np.interp(t, time(s), f), .25), 256)
    put(x, pan(low(y, 6000, 1)) * curve([(0, 0), (.05, .8), (.22, 1), (s, 0)], s, "smooth")[:, None], .02, -17); put(x, static(r, .45, 500, 5200, .3) * curve([(0, 0), (.17, 1), (.45, 0)], .45, "smooth")[:, None], .05, -12); return end(box(x, .14), .65, .25)
@sound("hc_live_close", "hc", loud=-29)
def live_close(r, k):
    """The wide program shrinks to a small box on the wall at the right: its air narrows and climbs, and a hook clicks at .42."""
    s = .43; g = np.linspace(0, s, 300); u = np.clip(g / s, 0, 1); c = 420 * (3300 / 420) ** (u ** 1.3); w = 1.25 - .95 * u; y = shape(noise(s, r, -2), lambda f, t: peak(f, np.interp(t, g, c), np.interp(t, g, w)), 512) * curve([(0, .25), (.13, 1), (.34, .55), (s, 0)], s, "smooth")[:, None]; y = norm(y); m = y.mean(1); k_ = np.clip(time(s) / s, 0, 1) ** 1.2; y = y * (1 - k_)[:, None] + pan(m, .75 * k_) * k_[:, None]
    tail = strings(r, D4, .42, 5, .02, .3, .4) + strings(r, A4, .42, 5, .02, .3, .4); x = blank(.9); put(x, y, 0, -3); put(x, tail * curve([(0, 1), (.42, 0)], .42)[:, None], 0, -17); put(x, pan((snap(r, 1500, .025, .6, .8) + 0).mean(1), .7), .42, -5); put(x, pan(drum(r, 180, .1, .2, .1, 1, .4).mean(1), .7), .42, -13); return end(echo(x, room(**NEXT), .1), .68, .2)
@sound("hc_live_skip", "hc", loud=-31)
def live_skip(r, k): x = blank(.4); y = shape(static(r, .15, 400, 5000, .3), lambda f, t: 1 / (1 + (f / (5200 * 10 ** (-1.1 * np.clip(t / .15, 0, 1)))) ** 3), 256) * curve([(0, .8), (.02, 1), (.15, 0)], .15)[:, None]; put(x, y, 0, -7); put(x, relay(r, .8, .015), 0, -2); return end(box(low(x, 7500), .08), .27, .17)
@sound("hc_small", "hc", loud=-33)
def small(r, k):
    """Three more stories: two friendly tones out of a loudspeaker as small as a coin."""
    x = blank(1.0)
    for at, p, v in ((0, D5, -2), (.135, A5, 0)): put(x, wing(r, p, .75), at, v); put(x, snap(r, p * 2, .015, .4, .4), at, -16)
    return end(tiny(x, 1.1), .78, .4)
@sound("hc_small_black", "hc", loud=-32)
def small_black(r, k):
    """A little tube dies."""
    s = .34; x = blank(.9); f = curve([(0, 1900), (.08, 1100), (s, 130)], s, "exp") * (1 + .02 * drift(s, 25, r)); y = partials(f, [1, .5, .3, .15], s, r, .6) * .35 + .7 * shape(noise(s, r, -1, False), lambda q, t: peak(q, np.interp(t, time(s), f) * 1.5, .5), 512); put(x, pan(y) * curve([(0, .6), (.05, 1), (s, 0)], s)[:, None], 0, -7); put(x, snap(r, 1300, .02, .7, .8), 0, -5); put(x, struck([(410, .08, 1), (655, .05, .6)], .2, r, .001), .30, -9); return end(tiny(x, 1.5), .72, .3)
@sound("hc_small_taken", "hc", loud=-31)
def small_taken(r, k):
    """A stutter of static in the same little loudspeaker, and a growl that is far too large for it."""
    s = .72; g = np.zeros(n(s))
    for a, b, v in ((0, .05, 1), (.075, .10, .7), (.13, .22, .9), (.25, .27, .6), (.30, .60, .22)): g[n(a):n(b)] = v
    x = blank(1.0); put(x, static(r, s, 380, 4800, 1, 30) * low(g, 700, 1)[:, None], 0, -4); d = growl(r, .62, D2, 1500, 6) * curve([(0, 0), (.05, .8), (.3, 1), (.62, 0)], .62, "smooth")[:, None]; put(x, d, .13, 0); return end(tiny(x, 2.2), .85, .3)
@sound("hc_caption", "hc", loud=-35)
def caption(r, k): x = blank(.6); put(x, snap(r, 390, .05, 1, .35)); put(x, drum(r, 128, .2, .1, .1, 1, .5), 0, -6); put(x, snap(r, 1150, .02, .4, .4), .004, -10); return end(box(echo(low(x, 4200), room(**MARBLE), .07), .1), .45, .3)

# ---------------------------------------------------------------- under a headline that everybody will remember

@sound("hc_news_mourning", "hc", loud=-25)
def mourning(r, k):
    """One deep bell of bronze, in a hall that has been emptied for it."""
    x = blank(4.6); put(x, bell_tone(r, D3, 4.2, 1)); put(x, bell_tone(r, D3 * 1.0035, 3.6, .8), .002, -7); put(x, low(noise(.09, r, -2.5), 700) * decay(.09, .07, .002)[:, None], 0, 5); put(x, struck([(D3 * 8.7, .7, 1), (D3 * 11.3, .45, .7), (D3 * 5.93, 1.3, .9), (D3 * 3.01, 2.2, 1), (D3 * 4.17, 1.7, .9)], 2.4, r, .001, .4), 0, -14); x = shelf(x, 420, 5); return end(box(echo(x, room(3.4, .4, .9, .03, "hc marble"), .35), .06, .9), 3.9, 2.2)
@sound("hc_news_glory", "hc", loud=-24)
def glory(r, k):
    """Brass that stands up in two steps, a drum below it, and the crowd of a whole square."""
    x = blank(3.4)
    for at, chord, d, l in ((0, (F3, A3, D4), .20, .55), (.23, (BB2, F3, BB3, D4, F4, BB4), 1.45, .72)):
        for i, p in enumerate(chord): put(x, horns(r, p, d + (.15 if d < 1 else 0), 3, l, .55, .12 if d < 1 else .5), at, -9 - (4 if at == 0 else 0) + (2 if i == len(chord) - 1 else 0))
    put(x, drum(r, 62, .9, .35, .25, 1, .3), .23, -3); put(x, drum(r, 124, .4, .4, .2, 1, .3), 0, -11); c = crowd(r, 2.6, "cheer", 46) * curve([(0, 0), (.5, .75), (1.2, 1), (2.6, 0)], 2.6, "smooth")[:, None]; put(x, echo(far(norm(c), 45), room(**ARENA), .6), .30, 6); return end(box(echo(x, room(**ARENA), .22), .08, .85), 2.9, 1.2)
@sound("hc_news_alarm", "hc", loud=-24)
def alarm(r, k):
    """Two low strokes, the second a step nearer: skin, bronze, and low strings that shiver at a half tone."""
    x = blank(3.2)
    for at, v, q in ((0, -2, 1), (.62, 0, hz(37) / hz(38))): put(x, drum(r, 66 * q, .8, .6, .3, 1, .6), at, v - 4); put(x, metal(r, 146.8 * q, 1.0, 18, .45, .2, .4, .0012), at, v - 6); put(x, horns(r, D2 * q, .75, 4, 1.3, .4, .45), at, v - 4); put(x, horns(r, A2 * q, .75, 3, 1.0, .4, .45), at, v - 4); put(x, horns(r, D3 * q, .75, 3, .8, .35, .45), at, v - 6)
    put(x, strings(r, D3, 1.9, 8, .5, 1.1, .4, .004, True), .1, -14); put(x, strings(r, EB3, 1.35, 8, .3, 1.0, .4, .004, True), .62, -14); return end(box(echo(x, room(**MARBLE), .26), .08, .85), 2.6, 1.0)
@sound("hc_news_rising", "hc", loud=-24)
def rising(r, k):
    """A hammer falls on rock three times, unhurried, as in a mine at the end of a shift, and the whole gallery hums over it."""
    x = blank(3.8)
    for at, v in ((0, 0), (.98, -2), (1.99, -1)): put(x, stone(r, 205 * r.uniform(.96, 1.04), .10, .2), at, v - 1); put(x, metal(r, 890 * r.uniform(.97, 1.03), .5, 12, .55, .3, .3, .0003), at, v - 9); put(x, drum(r, 82, .28, .6, .3, 1, .7), at, v - 6); put(x, rubble(r, .6, 18, 1500), at + .03, v - 21)
    h = hummed(r, [(0, D4), (1.02, F4), (2.0, D4)], 3.1, 26, .9, .4, .07, "m", .2) * curve([(0, 0), (.6, .8), (2.1, 1), (3.1, 0)], 3.1, "smooth")[:, None]; put(x, h, .12, -8); return end(box(echo(x, room(2.6, .5, .8, .03, "hc tunnel"), .36), .08, .85), 3.4, 1.2)
@sound("hc_news_scandal", "hc", loud=-26)
def scandal(r, k):
    """A sharp breath of one who understands, and then the shutters, from all sides at once."""
    x = blank(2.1); d = .30; a = shape(noise(d, r, -1), lambda f, t: peak(f, 780 + 1500 * t / d, .22) + .8 * peak(f, 1900 + 1300 * t / d, .18) + .5 * peak(f, 3500 + 900 * t / d, .25) + .10 * peak(f, 6500, .5), 512) * curve([(0, .1), (.05, .6), (.2, 1), (.27, .1), (d, 0)], d)[:, None]; put(x, norm(a), 0, -9); at = .27
    while at < 1.42: v = r.uniform(-15, -2) - 9 * max(0, at - .7); w = r.uniform(-.9, .9); q = r.uniform(.8, 1.25); y = blank(.16); put(y, snap(r, 1900 * q, .012, .5, 1)); put(y, band(noise(.028, r, -.5), 1300 * q, 6500) * np.hanning(n(.028))[:, None], .010, -5); put(y, snap(r, 1300 * q, .016, .8, 1), .046 * r.uniform(.8, 1.3), -2); put(x, pan(y.mean(1), w), at, v); at += r.exponential(.032) + .008
    put(x, felt(r, D2, .7, .2), .27, -15); return end(box(echo(x, room(**MARBLE), .12), .08, .9), 1.75, .4)

# ---------------------------------------------------------------- what the news thinks of it, one gesture for each story of the turn

def turned(r, notes, below, last=.62, loud=.5, held=.12):
    """Three horns play a small turn over two held ones."""
    x = blank(1.9)
    for i, p in enumerate(notes): at = held * i; final = i == len(notes) - 1; put(x, horns(r, p, last if final else held + .12, 3, loud, .45, .3 if final else .08), at, 0 if final else -2)
    for p in below: put(x, horns(r, p, last + .12, 2, loud * .7, .5, .35), held * (len(notes) - 1), -9)
    return x
@sound("hc_note_good", "hc", loud=-27)
def note_good(r, k): x = turned(r, (F4, G4, C5), (F3, C4, A4), .6, .55); put(x, bell_tone(r, C6, 1.2, .5), .24, -17); return end(box(echo(x, room(**MARBLE), .22), .08, .8), 1.6, .7)
@sound("hc_note_bad", "hc", loud=-27)
def note_bad(r, k):
    """The same turn, falling, with stopped horns, and it sinks a little at its end."""
    x = turned(r, (C5, BB4, F4), (BB2, F3, hz(61)), .8, .32, .13); x = speed(x, curve([(0, 1), (.55, 1), (1.3, .955), (2.2, .95)], 1.85, "smooth")); put(x, drum(r, 66, .5, .1, .2, 1, .2), .26, -8); return end(box(echo(low(x, 2600, 1), room(**MARBLE), .24), .08, .8), 1.7, .7)
@sound("hc_note_war", "hc", loud=-28)
def note_war(r, k): x = blank(1.4); put(x, drum(r, 88, .55, .8, .3, 1, .9), 0, -3); put(x, drum(r, 191, .3, .9, .2, 1, 1), .001, -1); put(x, struck([(312, .12, 1), (497, .08, .7), (760, .05, .5)], .3, r, .0006, .3), 0, -9); put(x, low(noise(.07, r, -1), 3200) * decay(.07, .045, .0008)[:, None], 0, 8); return end(box(echo(x, room(**STEEL), .12), .1, .8), 1.0, .5)
@sound("hc_note_uneasy", "hc", loud=-28)
def note_uneasy(r, k):
    """Uprisings, mines: something large turns over in its sleep, twice, a half tone apart from itself."""
    x = blank(2.2)
    for at, v in ((0, -1), (.27, -6), (.80, 0), (1.07, -6)): put(x, drum(r, 60, .5, .12, .5, 1, .2), at, v); put(x, low(noise(.09, r, -2), 760) * decay(.09, .08, .004)[:, None], at, v + 6); put(x, struck([(171, .16, 1), (263, .12, .8), (407, .08, .5)], .3, r, .003), at, v - 1)
    for p, v in ((D3, -8), (EB3, -11), (AB2, -12)): put(x, strings(r, p, 1.7, 6, .45, .8, .4, .003), 0, v)
    return end(box(echo(low(x, 2600, 1), room(2.6, .5, .8, .03, "hc tunnel"), .2), .1, .8), 1.75, .7)
@sound("hc_note_calm", "hc", loud=-29)
def note_calm(r, k):
    """A truce, an oath: two calm chords, the second a little lower, like a hand that is laid down."""
    x = blank(2.8)
    for at, d, chord in ((0, .80, (BB2, F3, D4, F4, BB4)), (.66, 1.25, (F2, F3, C4, F4, A4))):
        for i, p in enumerate(chord): put(x, strings(r, p, d, 7, .07, .45, .38, .003), at, -9 + (i == 4) * 2); put(x, pan(voice(r, p * (2 if p < C4 else 1), [(0, "u"), (d, "o")], d, True, .1, .3, .003) * curve([(0, 0), (.16, 1), (d * .6, .8), (d, 0)], d, "smooth"), (i - 2) * .3), at, -17)
        put(x, pluck(r, chord[1], 1.0, .35, .1), at, -14); put(x, glass(r, chord[4], 1.0, .9), at, -19)
    return end(box(echo(x, room(**MARBLE), .26), .06, .85), 2.2, .9)
@sound("hc_note_cold", "hc", loud=-28)
def note_cold(r, k):
    """Betrayal: thin strings, bowed too close to the bridge, slide down by a third and do not arrive together."""
    s = 1.35; m = n(s); t = time(s); x = blank(2.0)
    for i in range(16):
        a, b = [(A5, EB2 * 8), (F5, D5), (A4, AB2 * 4)][i % 3]; late = r.uniform(0, .14); f = curve([(0, a), (.20 + late, a), (.85 + late * 2, b), (3, b)], s, "exp") * (1 + r.normal(0, .003) + .002 * drift(s, 6, r)); y = saw(f, r.random()) * (.55 + .45 * np.abs(np.sin(np.pi * (r.uniform(13, 16) * t + r.random())))) + .35 * band(noise(m, r, 0, False), 2200, 7500); y = bell(bell(high(y, 500), 2900, 7, 1.4), 900, -5, 1); put(x, pan(low(y, 6500, 1), i / 15 * 1.6 - .8), 0, -14 - 4 * (i % 3 == 0))
    x[:m] *= curve([(0, 0), (.03, .8), (.3, 1), (.9, .55), (s, 0)], s, "smooth")[:, None]; put(x, strings(r, D3, 1.2, 6, .04, .7, .2, 0), 0, -19); put(x, drum(r, D2, .5, .1, .1, 1, .2), 0, -17); return end(box(echo(x, room(**MARBLE), .28), .08, .85), 1.7, .6)

# ---------------------------------------------------------------- people who speak, as from a television in the next room

def speech(r, seconds, phrases, pitch=120, lady=False, effort=.3, pace=4.6, tune=2.4, breath_=.12, rough=0.0, crisp=.5, inhale=.25, legato=.5):
    """Somebody speaks and nobody can say what. phrases: [(start, length, last)]: the voice begins each phrase high and lets it sink, leans on every second or third syllable, and at the end falls (last -1) or stays open (+1).
    tune: how much it sings, in half tones. legato: how little the voice stops between syllables. crisp: how loud its hisses are."""
    says, points, env, hiss_ = [(0, "@")], [(0, pitch)], [(0, 0)], []
    for start, long, last in phrases:
        t, stop, lean, i, begin = start, start + long, r.integers(0, 2), 0, r.uniform(.6, 1.25)
        while t < stop - .06:
            u = (t - start) / long; hard = i % 3 == lean or (i > 0 and r.random() < .12); d = 1 / pace * (r.uniform(1.05, 1.5) if hard else r.uniform(.55, .95)) * (1 + .45 * (u > .82)); d = min(d, stop - t); final = t + d > stop - .08
            half = tune * begin * (1.25 - 2.3 * u) + (r.uniform(.7, 1.9) * tune * .7 if hard else r.uniform(-.5, .3) * tune * .5) + ((last * tune + (1.2 * tune if last > 0 else 0)) if final else 0); half = float(np.clip(half, -5.5, 8)); p = pitch * 2 ** (half / 12); a = (1 if hard else r.uniform(.45, .7)) * (1 - .30 * u); v = r.choice(list("aeio@@AOu")); w = r.choice(list("i@uea")) if r.random() < .35 else v; onset = r.choice(["stop", "nasal", "glide", "hiss"], p=[.32, .24, .22, .22]); shut = {"stop": .03, "nasal": .30, "glide": .42, "hiss": .05}[onset] * (.25 + .85 * legato) * a; c = min(.075, d * .34)
            says += [(t, "m" if onset == "nasal" else v), (t + c, v), (t + d * .75, w)]; points += [(t + c, p * (.985 if hard else 1)), (t + d * .55, p * (1.03 if hard else .995))] + ([(t + d, p * 2 ** (last * min(tune, 3) * .5 / 12))] if final else []); env += [(t + .004, shut), (t + c, a * .8), (t + d * .45, a), (t + d * .84, a * (.45 if final else .62))]
            if onset == "hiss": hiss_.append((t - .01, c + r.uniform(.01, .05), r.uniform(2400, 5200)))
            t += d; i += 1
        env += [(t + .03, 0)]; env.append((min([b for b, _, _ in phrases if b > start] + [seconds + 9]) - .01, 0))
    f = curve(points + [(seconds + 99, pitch)], seconds, "smooth"); wobble = np.interp(time(seconds), np.linspace(0, seconds, int(seconds * 130)), r.normal(0, 1, int(seconds * 130))); f = f * (1 + (.0045 + .014 * rough) * wobble); x = voice(r, f, says, seconds, lady, effort, breath_) * low(curve(sorted(env) + [(seconds + 99, 0)], seconds).astype(np.float32), 26, 1)
    if rough: x = x * (1 - rough * .55 * (1 + np.sin(phase(f / 2))) * (.6 + .4 * drift(seconds, 6, r))) + rough * .5 * band(x * noise(len(x), r, 0, False) * 5, 300, 3200)
    for at, d, c in hiss_: put_mono(x, band(noise(d, r, 0, False), c * .75, c * 1.7) * np.hanning(n(d)), at, crisp * .55)
    for start, _, _ in phrases:
        d = min(.34, start * .8)
        if inhale and d > .12: put_mono(x, shape(noise(d, r, -1, False), lambda q, t: peak(q, 1100 + 900 * t / d, .3) + .5 * peak(q, 2900, .3), 512) * np.hanning(n(d)) ** .7, start - d - .03, inhale * .5)
    return norm(squeeze(norm(x, -3), -17, 2.6, .006, .16), -3)
def put_mono(x, y, at, k): i = max(0, n(at)); e = min(len(x), i + len(y)); x[i:e] += y[:max(0, e - i)] * k
def next_room(x, clear=.2):
    """What a wall leaves of a voice: its low part, and a little of the rest through a door that is not quite shut."""
    y = high(low(x, 640, 2) + clear * band(x, 600, 2900, 1), 105, 1); return middle(width(echo(pan(y), room(**NEXT), .36, .9), .5))
def program(x, seconds, f, bed=-26):
    """The voice as a loop. It begins and ends in a pause of the speaker. bed: the breath of the set itself, so that the pauses are not dead."""
    y = wrap(around(wrap(np.pad(stereo(x), ((0, n(1.0)), (0, 0))), seconds), f), seconds); y = norm(y, -6); air = ring(echo(low(band(noise(seconds + 2.5, rng("hc set"), -2), 160, 1500, 1), 1100, 1), room(**NEXT), .3, tail=False), seconds, 2.0); return quietly(y + norm(air, bed - 6), .08)
def talks(name, seconds, phrases, clear=.2, loud=-36, after=None, **who):
    """Signs up one speaker."""
    @sound(name, "hc", loud=loud, loop=True)
    def one(r, k): x = speech(r, seconds, phrases, **who); return program(x if after is None else after(r, x), seconds, lambda y: next_room(y.mean(1), clear))
    one.__doc__ = f"The voice of {name}."; return one

# A calm, warm woman who reads the news: long even phrases, all of them come to rest.
talks("hc_voice_amarant", 11, [(.40, 2.55, -1), (3.35, 1.45, 1), (5.02, 2.30, -1), (7.85, 2.65, -1)], pitch=188, lady=True, effort=.22, pace=4.5, tune=2.2, breath_=.16, legato=.75, crisp=.45, inhale=.2)
# A silky, amused man: he slides, draws out his words, and lets sentences hang in the air.
talks("hc_voice_pell", 11, [(.45, 1.75, 1), (2.65, 2.60, 1), (5.80, 1.15, -1), (7.35, 3.05, 1)], pitch=116, effort=.2, pace=4.1, tune=4.2, breath_=.26, legato=1.0, crisp=.6, inhale=.3)
# Bright, quick, playful.
talks("hc_voice_flamma", 11, [(.30, 1.55, 1), (2.10, 1.05, 1), (3.40, 2.10, -1), (5.95, .75, 1), (6.95, 1.60, 1), (8.85, 1.75, -1)], pitch=236, lady=True, effort=.4, pace=6.3, tune=4.6, breath_=.12, legato=.55, crisp=.6, inhale=.3)
# A dry, exact, older woman: short groups, small steps, every end is an end.
talks("hc_voice_lorne", 11, [(.45, 1.30, -1), (2.20, 1.70, -1), (4.45, .85, -1), (5.85, 1.95, -1), (8.35, 1.15, 1), (9.70, .75, -1)], pitch=163, lady=True, effort=.3, pace=4.7, tune=1.5, breath_=.2, rough=.22, legato=.15, crisp=.8, inhale=.12)
@sound("hc_voice_harrow", "hc", loud=-36, loop=True)
def harrow(r, k):
    """A rough old soldier through the radio of a helmet: the key clicks, the line opens and shuts around his short sentences."""
    s = 11; phrases = [(.55, 1.35, -1), (2.45, 2.15, -1), (5.30, .95, -1), (6.90, 2.75, -1)]; x = speech(r, s, phrases, pitch=96, effort=.6, pace=4.3, tune=2.0, breath_=.2, rough=.6, crisp=.4, legato=.35, inhale=.4); y = radio(pan(x), 260, 2900, 2.2); line_ = norm(static(r, float(s), 420, 3300, .4, 6)); g = np.zeros(n(s))
    for a, d, _ in phrases: g[n(a - .16):n(a + d + .14)] = 1; put(y, radio(snap(r, 1100, .012, .7, 1)), a - .16, -15); put(y, radio(snap(r, 850, .015, .8, 1)), a + d + .14, -13)
    return program(y + line_ * (low(g, 500, 1) * .055)[:, None], s, lambda z: next_room(z.mean(1), .5), -30)
@sound("hc_voice_table", "hc", loud=-36, loop=True)
def at_table(r, k):
    """Four guests at a table, a new one every 2.6 seconds: Gold deep and sure, Copper thin and hurried, White calm, Green bright, and Gold once more. Twice somebody laughs, politely and not for long."""
    s = 13; out = blank(s + 1.2); guests = [(0, -.75, [(.20, 2.05, -1)], dict(pitch=92, effort=.35, pace=3.9, tune=2.0, legato=.8)), (2.6, -.27, [(.12, 1.15, 1), (1.42, .95, 1)], dict(pitch=172, effort=.35, pace=7.0, tune=2.6, legato=.35, breath_=.2)), (5.2, .27, [(.25, 1.95, -1)], dict(pitch=176, lady=True, effort=.12, pace=3.8, tune=1.3, breath_=.25, legato=.9)), (7.8, .75, [(.12, .95, 1), (1.2, 1.15, -1)], dict(pitch=218, lady=True, effort=.45, pace=6.0, tune=4.4)), (10.4, -.75, [(.22, 1.85, -1)], dict(pitch=92, effort=.35, pace=3.9, tune=2.2, legato=.8))]
    for at, side, phrases, who in guests: put(out, pan(high(low(speech(r, 2.6, phrases, **who), 2600, 1), 100), side), at, -9)
    for at, side, base, lady, count in ((4.72, .6, 236, True, 4), (4.83, -.6, 128, False, 3), (9.98, -.2, 185, False, 4), (10.06, .3, 262, True, 3)):
        for i in range(count): d = .085; v = voice(r, base * 2 ** (-1.3 * i / 12) * curve([(0, 1.08), (d, .92)], d), [(0, "@"), (d, "a")], d, lady, .25, .7) * np.hanning(n(d)); put(out, pan(v, side), at + .148 * i + r.uniform(-.008, .008), -17 - 2.2 * i)
    def wall(y): return echo(high(low(y, 720, 2) + .24 * band(y, 600, 2900, 1), 105, 1), room(**NEXT), .4, .95)
    return program(out, s, wall)
@sound("hc_voice_throne", "hc", loud=-36, loop=True)
def throne(r, k):
    """Somebody who has never had to hurry, in a hall so vast that every sentence comes back before the next one."""
    s = 11; x = speech(r, s, [(.60, 2.30, -1), (4.35, 1.55, -1), (7.10, 2.50, -1)], pitch=99, effort=.38, pace=2.9, tune=2.0, breath_=.14, legato=.7, crisp=.4, inhale=0); hall = room(4.2, .45, 1.0, .045, "hc throne")
    def far_off(z): y = echo(z, hall, .55, .75, tail=False); return next_room(low(y, 3200, 1).mean(1), .32)[:len(z)] * .6 + width(low(high(y, 140), 1300, 1), .7) * .35
    return program(x, s, far_off, -34)
@sound("hc_voice_helm", "hc", loud=-34, loop=True)
def helm(r, k):
    """A rebel behind a mask, close to the microphone: a low voice that the machine makes lower still, broken by its own loudness, and between the sentences the breath through the filters."""
    s = 11; phrases = [(.74, 1.85, -1), (3.80, 1.40, -1), (6.20, 2.60, -1)]; x = speech(r, s, phrases, pitch=84, effort=.5, pace=3.7, tune=1.5, breath_=.3, rough=.5, crisp=.5, inhale=0, legato=.5); t = time(s); below = voice(r, 42 * (1 + .01 * drift(s, 3, r)), [(0, "o"), (s, "o")], s, False, .6, .2) * np.sqrt(low(np.abs(x), 14, 1).clip(0)); y = drive(norm(x) * (1 + .22 * np.sin(phase(np.full(len(x), 57.)))) + norm(below) * .5, 3.4)
    for a, d, into in ((.10, .56, 1), (2.67, .30, 0), (3.08, .62, 1), (5.50, .60, 1), (8.90, .75, 0), (9.80, .48, 1), (10.35, .50, 0)): q = shape(noise(d, r, -1.5, False), lambda f, u: peak(f, (760 + 700 * u / d) if into else (900 - 480 * u / d), .32) + .55 * peak(f, 2050 if into else 1450, .16) + .2 * peak(f, 330, .3), 512) * curve([(0, 0), (.3 if into else .1, 1), (.85, .8), (1, 0)], np.linspace(0, 1, n(d))) * (1 + .22 * drift(d, 32, r)); put_mono(y, norm(q), a, .22 if into else .17)
    y = bell(bell(band(y, 120, 3000, 2), 640, 5, 1.6), 1850, 4, 2.2); return program(y, s, lambda z: box(echo(low(z, 2300, 1), room(**GLASS), .3, tail=False), .12, .6), -30)

# ---------------------------------------------------------------- the pictures behind them, 14 seconds each

def bed(f, seconds, over=2.0): """Something that goes on and on. f makes it for a number of seconds."""; return ring(stereo(f(seconds + over + .3)), seconds, over)
def strewn(r, seconds, count, make, quiet=-14, wide=.9, long=5.0):
    """Things that happen now and then: never at even distances, no two of them alike, and none so loud that one waits for it to come again."""
    out = blank(seconds + long); step = seconds / count; first = r.uniform(0, step)
    for i in range(count): put(out, pan(stereo(make(i)).mean(1), r.uniform(-wide, wide)), first + step * (i + r.uniform(-.38, .38)) + step * .4, r.uniform(quiet, 0))
    return wrap(out, seconds)
def scene(place, wet, *layers, top=8500, narrow=.72):
    """Lays the parts of a picture over each other, (sound, level), puts them into one place, evens them out as a broadcast does, and sends them through the box."""
    x = norm(sum(norm(y) * float(db(v)) for y, v in layers), -4); return quietly(around(x, lambda z: box(squeeze(echo(z, room(**place), wet, tail=False), -20, 1.9, .012, .35), .06, narrow, top, 62), 4.0))
CAVE, STREET = dict(t60=2.6, dark=.5, size=.8, before=.03, seed="hc tunnel"), dict(t60=1.1, dark=.6, size=.7, before=.02, seed="hc street")
def boots(r, men=12, gravel=.5, loose=.022):
    """One step of a troop: many soles that nearly meet."""
    x = blank(.3)
    for _ in range(men): w = r.uniform(-.7, .7); at = abs(r.normal(0, loose)); f = r.uniform(.8, 1.25); y = low(noise(.12, r, -2.5, False), 620 * f) * decay(.12, .06, .002) * 3 + struck([(118 * f, .07, .5), (247 * f, .04, .3)], .12, r, .001).mean(1); y[:n(.07)] += gravel * band(noise(.07, r, -1, False), 1300 * f, 4600) * decay(.07, .045, .004) * .6; put(x, pan(y, w), at, r.uniform(-8, 0))
    return norm(x, -2)
def cough(r, lady=False, times=2):
    """Somebody coughs into a sleeve: air that bursts through a throat, with a little voice behind it."""
    x = blank(.32 * times + .3); at = 0
    for i in range(times): d = r.uniform(.13, .22); f = (r.uniform(230, 290) if lady else r.uniform(120, 160)) * curve([(0, 1.15), (d, .7)], d); y = voice(r, f, [(0, "a"), (d * .4, "@"), (d, "o")], d, lady, .8, 2.2); y = y * decay(d, d * 1.5, .004) + .5 * band(noise(d, r, -1, False), 500, 3400) * decay(d, d * .7, .002); put(x, pan(y), at, -3 * i); at += d + r.uniform(.05, .16)
    return low(x, 2600, 1)
def gunfire(r, shots, pace=.1):
    """A gun far away: a row of dull knocks that are never quite even."""
    x = blank(shots * pace + .5); q = r.uniform(.8, 1.3)
    for i in range(shots): d = low(noise(.16, r, -2), 1500 * q) * decay(.16, .10, .002)[:, None] * 3 + struck([(92 * q, .14, 1), (181 * q, .09, .7), (330 * q, .05, .5)], .16, r, .001); put(x, d, i * pace * r.uniform(.96, 1.04), r.uniform(-4, 0))
    return x

@sound("hc_view_battle", "hc", loud=-36, loop=True)
def view_battle(r, k):
    """War below the horizon: the ground shakes, great guns roll, small ones hammer against them."""
    s = 14.0; far_guns = strewn(r, s, 17, lambda i: shelf(low(boom(r, 2.6, r.uniform(50, 76), 1.4, .35, .2, 1, .3, r.uniform(.8, 1.3)), r.uniform(900, 2600), 1), 260, 9), -10); return scene(ARENA, .4, (bed(lambda d: rumble(r, d, 170, 1.6, .9), s), -15), (high(far_guns, 80), 0), (strewn(r, s, 8, lambda i: low(gunfire(r, r.integers(5, 13), r.uniform(.075, .13)), 2600, 1), -8), -2), (bed(lambda d: wind(r, d, 160, 600, .3, .05), s), -20), top=5200)
@sound("hc_view_riot", "hc", loud=-36, loop=True)
def view_riot(r, k):
    """An angry crowd fills a street. Stones strike walls and shields, and two sirens far away do not agree with each other."""
    s = 14.0; t = time(s); siren = 0
    for q, turns, w in ((1, 4, -.5), (.84, 5, .5)): f = 520 * q * (1 + .24 * np.sin(2 * np.pi * turns * t / s + 2 * w)); f *= round(f.sum() / SR) / (f.sum() / SR); siren = siren + pan(low(pulse(f, .4), 1500, 2) * breath(s, r, .1, 1, 1, 4), w)
    hits = strewn(r, s, 15, lambda i: stone(r, r.uniform(210, 420), .06, .3) if i % 3 else metal(r, r.uniform(240, 420), .5, 14, .4, .4), -12); return scene(STREET, .4, (low(bed(lambda d: crowd(r, d, "angry", 54), s), 3000, 1), -1), (low(hits, 4200, 1), 4), (siren, -9), (bed(lambda d: fire(r, d, .4), s), -16), top=5600)
@sound("hc_view_ship", "hc", loud=-36, loop=True)
def view_ship(r, k):
    """A warship from the inside: engines behind the walls, an alarm three corridors away, and somebody who runs over gratings."""
    s = 14.0; horn = blank(s + 3)
    for i in range(7): d = .62; f = curve([(0, 233), (.05, 247), (d, 245)], d); put(horn, low(pan(drive((pulse(f, .35) + .6 * pulse(f * 1.334, .4)) * .5, 2) * curve([(0, 0), (.03, 1), (.5, .9), (d, 0)], d)), 1100, 2), 2.0 * i + .3, (0, -2, -1, -3, 0, -1, -2)[i])
    run = blank(s + 2); at = 0
    for at, count, w in ((1.5, 9, .6), (6.4, 7, -.7), (10.7, 11, .2)):
        for i in range(count): put(run, pan((metal(r, r.uniform(290, 340), .16, 12, .4, .5) * .5 + boots(r, 1, .1)[:n(.16)]).mean(1), w - .1 * i * np.sign(w)), at + i * .30 + r.uniform(-.02, .02), -10 * abs(i / count - .4) - 2)
    groans = strewn(r, s, 5, lambda i: scrape(r, 1.1, r.uniform(120, 190), r.uniform(90, 150), 30, 7) * np.hanning(n(1.1))[:, None], -8); return scene(STEEL, .45, (bed(lambda d: engine(r, d, 41, .75, 0), s) * breath(s, r, .6, 1)[:, None], -10), (wrap(horn, s), -6), (low(wrap(run, s), 3400, 1), -3), (groans, -10), top=5600)
@sound("hc_view_grave", "hc", loud=-38, loop=True)
def view_grave(r, k):
    """Wind over a field where nobody speaks any more, and a bell, twice in sixteen seconds, not at even distances."""
    s = 16.0; b = blank(s + 7)
    for at, v in ((2.9, 0), (10.3, -5)): put(b, low(bell_tone(r, A3 * 1.002, 5.5, 1), 1500, 1), at, v)
    return scene(ARENA, .4, (bed(lambda d: wind(r, d, 150, 720, .22, .35), s, 2.0), 0), (bed(lambda d: hiss(r, d, 1600, 5200, -2) * drift(d, .5, r, .1, 1)[:, None], s), -21), (around(wrap(b, s), lambda y: echo(y, room(3.4, .6, .9, .04, "hc marble"), .7, .5, tail=False), 6), -1), top=5200)
@sound("hc_view_arena", "hc", loud=-37, loop=True)
def view_arena(r, k):
    """Thousands hold their breath around a circle of sand. Two blades feel for each other, feet turn, someone whispers."""
    s = 14.0
    def touch(i):
        x = blank(1.5); at = 0
        for _ in range(r.integers(1, 4)): put(x, clash(r, r.uniform(1250, 1700), r.uniform(.5, .9), .15, .15), at, r.uniform(-9, 0)); at += r.uniform(.13, .34)
        return low(x, 4800, 1)
    feet = strewn(r, s, 11, lambda i: scratch(r, r.uniform(.12, .28), 900), -10); return scene(ARENA, .6, (bed(lambda d: crowd(r, d, "hush", 40), s), -8), (bed(lambda d: shape(noise(d, r, -3), lambda f, t: peak(f, 260, 1.1)), s) * breath(s, r, .5, 1)[:, None], -11), (strewn(r, s, 7, touch, -8, .4), 2), (feet, -9))
@sound("hc_view_parade", "hc", loud=-36, loop=True)
def view_parade(r, k):
    """Legions pass below a balcony: twenty-four steps in the loop, field drums that carry them, and a happy crowd behind."""
    s = 14.0; beat = s / 24; x, y = blank(s + 2), blank(s + 2)
    for i in range(24):
        put(x, boots(r, 26, .5, .02), i * beat + r.normal(0, .006), -2 - 2 * (i % 2)); put(y, low(drum(r, 74, .7, .35, .25, 1, .3), 1600, 1), i * beat, 0 if i % 4 == 0 else -5 if i % 4 == 2 else -30)
        for q, v in ((0, -2), (.5, -7), (.75, -6)) if i % 4 != 3 else ((0, -2), (.25, -7), (.5, -5), (.75, -3)): put(y, field_drum(r), (i + q) * beat + r.normal(0, .005), v + r.uniform(-2, 0))
    return scene(STREET, .5, (low(bed(lambda d: crowd(r, d, "cheer", 50), s), 2300, 1), -7), (wrap(x, s), -3), (low(wrap(y, s), 3600, 1), 0), top=5600)
def field_drum(r): x = drum(r, 185, .22, .7, .1, .6, .5); return put(x, band(noise(.16, r, 0), 900, 5200) * decay(.16, .11, .001)[:, None], 0, -4)
def waltz(r, seconds, bars, tune, players, soft=.4):
    """A small dance of our own, eight bars that go round: a bass on one, chords on two and three, and a tune above. bars: (bass, chord) .., tune: (beat, length, pitch) .."""
    beat = seconds / (3 * len(bars)); x = blank(seconds + 3)
    for i, (low_, chord) in enumerate(bars):
        put(x, pluck(r, low_, 1.2, .3, .1), 3 * i * beat + r.normal(0, .008), -5); put(x, strings(r, low_, beat * 1.4, 2, .04, .4, .3), 3 * i * beat, -12)
        for q in (1, 2):
            for p in chord: put(x, strings(r, p, beat * .62, 2, .03, .25, soft), (3 * i + q) * beat + r.normal(0, .008), -13)
    for at, d, p in tune: put(x, strings(r, p, d * beat + .12, players, .05, .16, soft + .15, .006), at * beat + r.normal(0, .010), -3)
    return wrap(x, seconds)
@sound("hc_view_feast", "hc", loud=-37, loop=True)
def view_feast(r, k):
    """A feast of the Golds: murmur below high ceilings, glasses that touch, and two rooms away a few strings play a slow waltz of eight bars."""
    s = 14.0; G2, E3, CS4 = hz([43, 52, 61]); dance = waltz(r, s, [(D3, (A3, D4, F4)), (G2, (BB3, D4, G4)), (C4 / 2, (C4, E4, G4)), (F2, (A3, C4, F4)), (BB2, (BB3, D4, F4)), (E3, (BB3, D4, G4)), (A2, (A3, CS4, G4)), (D3, (A3, D4, F4))], [(0, 2, A5), (2, 1, F5), (3, 1, G5), (4, 1, BB4 * 2), (5, 1, G5), (6, 2.5, E5), (8.5, .5, F5), (9, 1.5, C5), (10.5, 1.5, F5), (12, 1, D6), (13, 1, C6), (14, 1, BB4 * 2), (15, 2, G5), (17, 1, E5), (18, 1, A4), (19, 1, CS4 * 2), (20, 1, E5), (21, 2.4, D5)], 3)
    glasses = strewn(r, s, 13, lambda i: glass(r, r.uniform(1900, 3300), .7, .2) + np.roll(glass(r, r.uniform(1900, 3300), .7, .3), n(.012), 0) * .7, -14); far_ = around(low(dance, 1900, 1), lambda y: echo(y, room(**MARBLE), .7, .5, tail=False)); return scene(MARBLE, .3, (low(bed(lambda d: crowd(r, d, "murmur", 44), s), 2600, 1), -5), (far_, -2), (glasses, -8))
@sound("hc_view_senate", "hc", loud=-38, loop=True)
def view_senate(r, k):
    """A hall of stone that is too large for the people in it: one voice at its far end, benches, papers, coughs that wander up into the dome."""
    s = 14.0; hall = dict(t60=4.4, dark=.45, size=1.0, before=.045, seed="hc throne"); v = np.pad(speech(r, s - 1.0, [(.8, 2.6, -1), (4.6, 2.9, 1), (8.9, 3.0, -1)], 108, False, .55, 3.4, 2.6, inhale=0), (0, n(1.0))); benches = strewn(r, s, 7, lambda i: snap(r, r.uniform(150, 260), .06, 1, .2) if i % 2 else crumple(r, .35, 14, 900, 4000), -10)
    return scene(hall, .8, (low(pan(v, .15), 1900, 1), -5), (strewn(r, s, 5, lambda i: cough(r, i % 2 == 1, 1 + i % 3), -8), -9), (benches, -15), (bed(lambda d: crowd(r, d, "murmur", 24), s), -17), (bed(lambda d: shape(noise(d, r, -3), lambda f, t: peak(f, 190, 1.0)), s), -17), top=6000)
@sound("hc_view_docks", "hc", loud=-37, loop=True)
def view_docks(r, k):
    """A port in orbit: big engines that idle, a crane that travels, containers that are set down, and chains."""
    s = 14.0; clang = strewn(r, s, 10, lambda i: low(metal(r, r.uniform(110, 260), 1.8, 26, .5, .25) + .5 * np.pad(drum(r, 62, .7, .3, .3), ((0, n(1.8) - n(.7)), (0, 0))), 2600, 1), -11); links = strewn(r, s, 4, lambda i: sum(np.pad(metal(r, r.uniform(900, 1600), .12, 8, .5, .4) * r.uniform(.3, 1), ((n(.055 * j + r.uniform(0, .02)), n(1.1) - n(.055 * j) - n(.02)), (0, 0)))[:n(1.05)] for j in range(14)), -6)
    crane = strewn(r, s, 3, lambda i: low(servo(r, 2.6, 92 + 14 * i, 128 + 10 * i, .4) * np.hanning(n(2.6))[:, None] ** .5, 1300, 1), -4); return scene(dict(t60=2.8, dark=.35, size=.9, before=.03, seed="hc port"), .5, (bed(lambda d: engine(r, d, 37, .8, 0), s) * breath(s, r, .45, 1)[:, None], -3), (clang, 0), (links, -7), (crane, -9), top=5600)
@sound("hc_view_mine", "hc", loud=-37, loop=True)
def view_mine(r, k):
    """Deep below: three drills in three galleries that start and stop, water that falls into the dark, and the slow breath of the shafts."""
    s = 14.0; drills = blank(s + 3)
    for at, d, q, w, v in ((.4, 3.1, 1.0, -.6, 0), (4.6, 2.2, 1.22, .7, -4), (7.3, 3.6, .86, .1, -2), (11.6, 2.5, 1.12, -.3, -6), (2.8, 2.6, 1.31, .4, -8), (9.6, 2.9, 1.05, .8, -7)):
        f = 24 * q * curve([(0, .45), (.5, 1), (d - .5, .95), (d, .3)], d) * (1 + .05 * drift(d, 5, r)); h = np.exp(-((np.cumsum(f) / SR) % 1) * 4.5); y = noise(d, r, -2, False) * h; y = shape(y, lambda g, t: peak(g, 340 * q, .4) + .7 * peak(g, 880 * q, .3) + .35 * peak(g, 1900 * q, .3), 1024) + .10 * partials(f * 8, [1, .6, .5, .3], d, r, .5); put(drills, pan(norm(low(y, 1700, 1)) * curve([(0, 0), (.4, 1), (d - .5, 1), (d, 0)], d, "smooth"), w), at, v)
    drops = strewn(r, s, 15, lambda i: drip(r), -13); return scene(CAVE, .7, (wrap(drills, s), -3), (drops, -2), (bed(lambda d: wind(r, d, 95, 330, .3, .06), s), -5), top=6000)
def drip(r):
    """A drop falls into a pool: a small knock, and a bubble that rises."""
    d = r.uniform(.05, .09); f0 = r.uniform(520, 1250); t = time(.25); x = np.sin(2 * np.pi * (f0 * t + f0 * 2.2 * t * t)) * np.exp(-t / d * 2.2) * np.minimum(1, t / .002); x[:n(.004)] += band(noise(.004, r, 0, False), 1500, 6000) * 2; return pan(x)
@sound("hc_view_ice", "hc", loud=-38, loop=True)
def view_ice(r, k):
    """Wind over ice. It carries dry snow, that hisses when the gusts come."""
    s = 14.0; g = breath(s, r, .12, 1, 1, 6); snow = bed(lambda d: hiss(r, d, 2600, 7600, -1), s) + .6 * bed(lambda d: crackle(r, d, 130, 4200, .0006), s); return scene(ARENA, .2, (bed(lambda d: wind(r, d, 210, 1150, .32, .5), s, 2.2), 0), (snow * (g ** 1.8)[:, None], -15), (bed(lambda d: rumble(r, d, 95, .7, .1), s), -12), top=8000)
@sound("hc_view_ward", "hc", loud=-38, loop=True)
def view_ward(r, k):
    """A long room full of beds: linen that is turned, people who cough behind curtains, a spoon in a cup, and a small tired bell every seven seconds."""
    s = 14.0; b = blank(s + 4)
    for at, v in ((3.0, 0), (10.0, -2)): put(b, low(bell_tone(r, D5 * .998, 2.6, .8), 2200, 1), at, v)
    cloth = strewn(r, s, 12, lambda i: shape(noise(.6, r, -2), lambda f, t: peak(f, 900 + 700 * np.sin(5 * t), .8), 512) * (np.hanning(n(.6)) * (.6 + .4 * drift(.6, 12, r)))[:, None], -10); return scene(dict(t60=1.5, dark=.6, size=.5, before=.012, seed="hc ward"), .5, (cloth, -9), (strewn(r, s, 6, lambda i: cough(r, i % 3 == 1, 1 + (i * 2) % 3), -11), -3), (wrap(b, s), -12), (strewn(r, s, 2, lambda i: metal(r, 2300, .25, 6, .4, .3) * .6, -5), -20), (bed(lambda d: shape(noise(d, r, -3), lambda f, t: peak(f, 230, 1.0)), s), -19), (bed(lambda d: crowd(r, d, "hush", 12), s), -21), top=6000)
@sound("hc_view_market", "hc", loud=-37, loop=True)
def view_market(r, k):
    """Stalls and awnings on a good day: talk and laughter, crates, coins, small bells on a beam, and around the corner somebody plucks a lute."""
    s = 14.0; b = s / 32; lute = blank(s + 3); figure = [F4, A4, C5, A4, D5, C5, A4, F4, G4, BB4, D5, BB4, C5, A4, G4, E4, F4, C5, A4, F4, BB3, D4, F4, BB4, G4, E4, C4, E4, F4, A4, C5, 0]
    for i, p in enumerate(figure): p and put(lute, pluck(r, p, 1.1, .5, .3), i * b + r.normal(0, .012), (-2 if i % 4 else 0) + r.uniform(-3, 0))
    for i, p in enumerate((F3, D3, G3, C4, F3, BB2, C4 / 2 * 1, F2)): put(lute, high(pluck(r, p, 1.5, .5, .2), 170, 1), 4 * i * b, -5)
    things = strewn(r, s, 20, lambda i: (snap(r, r.uniform(240, 420), .06, 1, .5), sum(np.pad(glass(r, r.uniform(2600, 4100), .3, .1), ((n(.05 * j), n(.2) - n(.05 * j)), (0, 0))) for j in range(3)), struck([(r.uniform(1500, 2300), .5, 1), (r.uniform(3600, 5200), .3, .5)], .6, r, .001), stone(r, r.uniform(260, 380), .06))[i % 4], -13); laughs = strewn(r, s, 5, lambda i: laugh(r, i % 2 == 0), -8)
    return scene(STREET, .4, (high(low(bed(lambda d: crowd(r, d, "murmur", 50), s), 3400, 1), 170), -2), (low(wrap(lute, s), 2600, 1), -4), (things, -4), (laughs, -8), top=8000)
def laugh(r, lady=True):
    """A short laugh across a street."""
    count = r.integers(3, 7); d = r.uniform(.12, .15); base = r.uniform(240, 330) if lady else r.uniform(130, 190); x = blank(d * count + .3)
    for i in range(count): y = voice(r, base * 2 ** (-(i * .9) / 12) * curve([(0, 1.1), (d * .8, .9)], d * .8), [(0, "@"), (d * .3, "a"), (d * .8, "@")], d * .8, lady, .5, .6) * np.hanning(n(d * .8)); put(x, pan(y), i * d + r.uniform(-.01, .01), -1.5 * i)
    return low(x, 2400, 1)
@sound("hc_view_works", "hc", loud=-37, loop=True)
def view_works(r, k):
    """A machine that makes air for a world: seven slow strokes of its piston in the loop, valves, a turbine far below, and the wind outside."""
    s = 14.0; x = blank(s + 3)
    for i in range(7): at = 2 * i + r.uniform(-.03, .03); put(x, low(drum(r, 71, .7, .3, .2), 1500, 1), at, r.uniform(-2, 0)); put(x, low(metal(r, 147, 1.0, 18, .4, .3), 2200, 1), at + .02, -4 + r.uniform(-2, 0)); v = shape(noise(.8, r, -1), lambda f, t: peak(f, 2300 - 1500 * np.clip(t / .8, 0, 1), .7), 1024) * curve([(0, 0), (.06, 1), (.8, 0)], .8, "smooth")[:, None]; put(x, norm(v), at + .82 + r.uniform(-.05, .05), -11 + r.uniform(-3, 0)); put(x, low(metal(r, 205, .5, 14, .3, .4), 2200, 1), at + 1.05 + r.uniform(-.05, .05), -9)
    return scene(dict(t60=2.8, dark=.35, size=.9, before=.03, seed="hc port"), .4, (wrap(x, s), -2), (bed(lambda d: engine(r, d, 49, .8, 0), s) * breath(s, r, .6, 1)[:, None], -8), (bed(lambda d: wind(r, d, 180, 800, .3, .25), s), -4), (bed(lambda d: hum(r, d, 98, (1, .6, .5, .2, .2, .1)), s), -20), top=5600)
@sound("hc_view_carrier", "hc", loud=-38, loop=True)
def view_carrier(r, k):
    """The open tone of a transmitter that nobody has permitted: two whistles that drift against each other, the mains below them, and a line full of dust."""
    s = 12.0; t = time(s); y = 0
    for f0, sway, a in ((D5, .020, 1), (D5 * 1.012, .028, .7), (A4, .035, .4), (D5 * 2.02, .030, .2), (D5 * 3.03, .022, .1)): f = f0 * (1 + sway * breath(s, r, -1, 1, 1, 9)); f *= round(f.sum() / SR) / (f.sum() / SR); y = y + a * np.sin(phase(f)) * breath(s, r, .15, 1, 1, 7)
    mains = sum(a * np.sin(2 * np.pi * f * t + r.random() * 6) for f, a in ((50, .5), (100, 1), (150, .5), (200, .6), (300, .4), (400, .25), (700, .12))) * breath(s, r, .6, 1); return scene(GLASS, .1, (pan(drive((y * .3).astype(np.float32), .8)), -9), (high(pan(mains.astype(np.float32)), 140), -23), (bed(lambda d: static(r, d, 320, 4600, .5, 9), s) * breath(s, r, .3, 1, 1, 8)[:, None], -4), top=5200, narrow=.6)
@sound("hc_view_camp", "hc", loud=-37, loop=True)
def view_camp(r, k):
    """A camp of the legions at morning: two troops march past each other, somebody shouts orders, gear is thrown down, an engine warms up."""
    s = 14.0; x = blank(s + 2)
    for steps, w, v in ((25, -.6, 0), (22, .6, -5)):
        for i in range(steps): put(x, pan(boots(r, 14, .7, .022).mean(1), w + .4 * np.sin(2 * np.pi * i / steps)), s * i / steps + (.2 if w > 0 else 0) + r.normal(0, .007), v - 4 - 4 * np.cos(2 * np.pi * i / steps))
    shouts = np.zeros(n(s + 1), np.float32)
    for at, count, base in ((.9, 3, 178), (4.4, 2, 160), (6.8, 4, 185), (10.6, 2, 168), (12.3, 3, 176)):
        for i in range(count): last = i == count - 1; d = r.uniform(.34, .5) if last else r.uniform(.13, .22); v = voice(r, base * curve([(0, .92), (.05, 1.12), (d, .8 if last else 1.0)], d) * (1.12 if last else 1), [(0, r.choice(list("eoa"))), (d, r.choice(list("aA@")))], d, False, 1.0, .35) * curve([(0, 0), (.02, 1), (d * .7, .8), (d, 0)], d); put_mono(shouts, v, at, .8 if last else .5); at += d + r.uniform(.05, .10)
    gear = strewn(r, s, 9, lambda i: metal(r, r.uniform(420, 900), .4, 12, .45, .5) if i % 2 else snap(r, r.uniform(260, 420), .07, 1, .5), -12); return scene(STREET, .45, (high(wrap(x, s), 105), -1), (low(wrap(pan(high(shouts, 220), .25), s), 2000, 2), -4), (low(gear, 4000, 1), -6), (bed(lambda d: engine(r, d, 46, .9, 0), s), -23), (bed(lambda d: wind(r, d, 170, 600, .3, .1), s), -14), top=6500)
