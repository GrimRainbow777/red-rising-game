"""Whoever wears the crown, wants it or loses it: the Triumph, the end of a match, the short calls between the turns and the motifs of the Houses.

One call holds them together. It is the head of SOVEREIGN, D E F and up to A. Who claims the seat blows it and it stays open like a question, end_good answers it in major, end_bad breaks it off at its last tone, and in end_cold others sing: D F E A, the head of RISING.
"""
from book import sound
from score import *
from score import Score as Desk, _tone
from themes import *
import itertools

class Score(Desk):
    """The desk of score.py with a stricter teacher for chords: no hole in the middle of a chord, no thirds in the depth, and no fifths or octaves that run along beside the bass or beside each other. Name the bass where it is not the root, as in D/F#."""
    def voices(s, text, bar=1, low="A3", voices=3, beat=1):
        lines = super().voices(text, bar, low, voices, beat); names = [c for c in (w.split(":")[0] for w in text.split()) if c not in "|-"]; base = midi(low); ways = []
        for c in names:
            have, deep = chord(c); all = [p for p in range(base - 3, base + 6 + 5 * voices) if p % 12 in have]; third = have[1] if len(have) == 3 else -1
            own = lambda v: sum(3 if q == deep else 5 if q == have[-1 if len(have) < 4 else 2] else 9 for q in have[:4] if q not in {p % 12 for p in v}) + 2 * sum(max(0, b - a - 7) + 3 * (b - a < 3) + 4 * (a < 48 and b - a < 5) for a, b in zip(v, v[1:])) + 3 * (sum(p % 12 == third for p in v) > 1) + .8 * abs(sum(v) / voices - base - 2.5 * voices)
            ways.append(sorted(((own(v), v, deep) for v in itertools.combinations(all, voices)), key=lambda w: w[:2])[:40])
        def step(a, b):
            u, v = a[1] + (a[2],), b[1] + (b[2],); return sum(.5 * abs(x - y) + max(0, abs(x - y) - 3) for x, y in zip(a[1], b[1])) + 6 * sum(u[i] != v[i] and u[j] != v[j] and (u[i] - u[j]) % 12 in (0, 7) and (u[i] - u[j]) % 12 == (v[i] - v[j]) % 12 for j in range(1, voices + 1) for i in range(j))
        cost = [w[0] for w in ways[0]]; back = []
        for was, now in zip(ways, ways[1:]):
            best = [min((c + step(a, b), k) for k, (c, a) in enumerate(zip(cost, was))) for b in now]; back.append([k for _, k in best]); cost = [c + b[0] for (c, _), b in zip(best, now)]
        k = cost.index(min(cost)); path = [k]
        for b in reversed(back): k = b[k]; path.append(k)
        for i, (w, k) in enumerate(zip(ways, reversed(path))):
            for l, q in zip(lines, w[k][1]):
                l[i].pitch = q; l[i].tied = False
                if i and abs(l[i - 1].end - l[i].at) < .01: l[i - 1].tied = l[i - 1].pitch == q
        return lines

def _ends(s, seconds, fall, hall=(3.0, .4, .85), clear=0, **o):
    """A short piece has to be over at a certain time, and the hall swallows it instead of a knife. seconds: all of it, fall: how long it dies away before that. clear: so many dB more above 2200 Hz, where only low instruments play."""
    x = s.mix(hall, **o); x = shelf(x, 2200, clear) if clear else x; m = min(len(x), n(seconds)); return x[:m] * curve([(0, 1), (seconds - fall, 1), (seconds, 0)], m / SR, "smooth")[:m, None]

# ---------------------------------------------------------------- the long ones

@sound("song_triumph", "music", loud=-17, loop=True)
def song_triumph(r, take):
    """The victor rides through the city. No march: three and three and two, clapped by the whole street, over a bass that comes down the steps of the palace from D to D. In bar 17 a narrow lane with a lute, in bar 25 the great square with SOVEREIGN in major."""
    s = Score(108, 36, seed="triumph", key="D", loop=True); go = lambda *p: " | ".join(f"{a}:1.5' {a}:1.5' {b}:1'" for a, b in p)
    one = "D:4 | C:4 | G/B:4 | D/A:2 G | F#m:4 | Em:4 | A7sus4:2 A | D:4"; two = "Bm:4 | F#m/A:4 | G:4 | D/F#:4 | Em:4 | A:4 | Bb:4 | A7sus4:2 A"; square = "D:4 | Bm:2 F#m | G:2 Em:1 Bm/D | A7sus4:2 A/C# | Bm:3 G:1 | D/F#:2 G | A:4 | Bb:4"; back = "C:4 | G/B:4 | A7sus4:4 | A:4"
    # The procession.
    s.blow("trumpets", "D5:1.5> E5:.5 F#5:1 A5 | G5:2.5> F#5:.5 E5 D5, | D5:1.5> E5:.5 G5:1 D5 | A4:2, D5:.5 E5 F#5 G5 | A5:1.5> B5:.5 A5:1 F#5, | G5:1.5> A5:.5 B5:1 G5, | A5:1.5> G5:.5 F#5 E5 D5 E5 | D5:2.5,", bar=1, level=-20.5, dyn=[(1, .8), (4, .8), (7, .9), (8.6, .7)], send=.4); s.chords("horns", one, bar=1, low="F#3", voices=3, level=-27, dyn=[(1, .7), (4, .55), (7, .8)], send=.45)
    down = go(("D3", "A2"), ("C3", "C3"), ("B2", "B2")) + " | A2:1.5' A2:.5' G2:1.5' G2:.5' | " + go(("F#2", "F#2"), ("E2", "E2"), ("A2", "A2")) + " | D3:1.5' A2:1.5' D3:1'"; s.blow("low_brass", down, bar=1, level=-24, dyn=.75, send=.3); s.machine("bass", down, bar=1, up=-12, level=-28, dyn=.7, name="bass 1", release=.2)
    s.broken("violas", one, "1 2 3 1 2 3 2 3", bar=1, low="F#3", voices=3, level=-29, dyn=.7, how="bow", short=True, name="violas short"); s.pluck("bells", "D4:4 | -:4 | G4:4 | -:4 | F#4:4 | -:4 | E4:4 | D4:4", bar=1, level=-29, dyn=.7, send=.5, pan=-.2)
    # The balconies: horns below, violins above, and for one bar a cloud of B flat.
    s.blow("horns", "F#4:1.5> G4:.5 A4:1 B4 | C#5:2.5> B4:.5 A4:1, | B4:1.5> C#5:.5 D5:1 B4 | A4:3, F#4:.5 G4", bar=9, level=-21, dyn=[(9, .7), (12, .8)], send=.45, name="horns alone"); s.bow("violins", "G5:1.5> A5:.5 B5:1 G5 | A5:1 C#6:1.5 B5:.5 C#6:1, | D6:2.5> C6:.5 Bb5:1 | D6:2 C#6:1 A5,", bar=13, level=-21, dyn=[(13, .65), (16, .85)], send=.4); s.bow("second", "G4:1.5> A4:.5 B4:1 G4 | A4:1 C#5:1.5 B4:.5 C#5:1, | D5:2.5> C5:.5 Bb4:1 | D5:2 C#5:1 A4,", bar=13, level=-26, dyn=.7, send=.4)
    walk = "B2:2 D3:1.5' B2:.5 | A2:2 C#3:1.5' A2:.5 | G2:2 B2:1.5' G2:.5 | F#2:2 A2:1.5' D3:.5 | E3:2 B2:1.5' E2:.5 | A2:2 E3:1.5' A2:.5 | Bb2:2 F3:1.5' D3:.5 | A2:2 E3:1 A2"; s.bow("cellos", walk, bar=9, level=-26, dyn=[(9, .55), (16, .85)], send=.3); s.machine("bass", "B1:4 | A1 | G1 | F#1 | E1 | A1 | Bb1 | A1", bar=9, level=-26, dyn=[(9, .55), (16, .8)], name="bass 2"); s.broken("harp", two, "1 2 3 4 5 4 3 2", bar=9, low="F#3", voices=4, level=-27, dyn=[(9, .5), (16, .75)], send=.35, pan=.25); s.chords("women", "Em:4 | A:4 | Bb:4 | A7sus4:2 A", bar=13, low="G4", voices=3, level=-28, dyn=[(13, .35), (16, .7)], vowel="A", send=.6); s.chords("low_brass", "Bb:4 | A7sus4:2 A", bar=15, low="C3", voices=3, level=-27, dyn=[(15, .4), (17, .85)], name="low brass long")
    # A lane so narrow that only a lute fits into it. The street sings its own tune, which is older than the Society.
    tune = "D5:.5> E5 F#5 D5 A4:1 D5 | E5:.5> D5 C5 D5 E5:1 G4, | B4:.5> C5 D5 B4 G4:1 D5 | D5:.5> C#5 B4 A4 F#4:1 A4"; s.pluck("lute", tune, bar=17, level=-20.5, dyn=.8, send=.25, pan=-.15); s.pluck("pizz", tune, bar=17, up=-12, level=-27, dyn=.7, send=.3, pan=.3); s.blow("oboe", "B4:.5> C5 D5 B4 G4:1 D5 | D5:.5> C#5 B4 A4 F#4:1 A4,", bar=19, level=-24, dyn=[(19, .6), (20, .8), (21, .5)], send=.4); s.sing("women", "-:4 | -:2 G4:1.5 E4:.5 | D4:2 G4 | F#4:4,", bar=17, level=-25, dyn=[(18, .45), (19.5, .65), (21, .4)], vowel="A", send=.6); s.sing("men", "D3:4 | -:4 | D3:4 | -:4", bar=17, level=-28, dyn=.5, vowel="O", send=.5); s.bow("basses", "D2:1.5' A2:1.5' F#2:1' | E2:1.5' G2:1.5' C2:1' | D2:1.5' G2:1.5' B1:1' | D2:1.5' A2:1.5' D2:1'", bar=17, level=-25, dyn=.6, send=.25)
    # And there the square opens.
    s.blow("horns", "F4:1.5> G4:.5 Bb4:1 D5 | E5:2.5> D5:.5 C5:1, | D5:1.5> F5:.5 E5:1 C5 | D5:1.5 E5:.5 C#5:1 A4", bar=21, level=-21.5, dyn=[(21, .64), (24.8, .9)], send=.5, name="horns call"); s.broken("cellos", "Bb:4 | C:4 | Bb:2 C | A7sus4:2 A", "1 2 3 1 2 3 2 3", bar=21, low="A2", voices=3, level=-27, dyn=[(21, .4), (24.9, .95)], how="bow", short=True, name="cellos short"); s.machine("bass", "Bb1:4 | C2 | Bb1:2 C2 | A1:4", bar=21, level=-26, dyn=[(21, .5), (24.9, .9)], name="bass 4"); s.rise(25, 4, -28); s.rise(25, 6, -30, "rumble")
    s.bow("high_violins", "D5:3> E5:1 | F#5:2 A5 | G5:3 F#5:1 | E5:4, | F#5:3 G5:1 | A5:2 D6 | C#6:1.5 B5:.5 A5:1 C#6 | D6:4,", bar=25, level=-20, dyn=[(25, .85), (32, .95), (33, .7)], send=.45); s.blow("horns", "D4:3> E4:1 | F#4:2 A4 | G4:3 F#4:1 | E4:4, | F#4:3 G4:1 | A4:2 D5 | C#5:1.5 B4:.5 A4:1 C#5 | D5:4,", bar=25, level=-22, dyn=.85, send=.45, name="horns below"); s.blow("trumpets", "-:1 A4:.5> D5 F#5:1, -:1 | -:4 | -:1 B4:.5> D5 G5:1, -:1 | -:.5 A4> A4 B4 C#5:1 E5, | -:1 B4:.5> D5 F#5:1, -:1 | -:4 | -:1 A4:.5> C#5 E5:1 E5, | D5:1.5> F5:.5 Bb5:2,", bar=25, level=-22.5, dyn=.85, send=.45, name="trumpets answer")
    s.chords("women", square, bar=25, low="F#4", voices=3, level=-26, dyn=[(25, .7), (32, .85), (33, .5)], vowel="A", send=.6); s.chords("men", square, bar=25, low="D3", voices=3, level=-28, dyn=.7, vowel="O", send=.55); deep = go(("D3", "D3")) + " | B2:1.5' B2:.5' F#2:1.5' F#2:.5' | G2:1.5' G2:.5' E2:1' D2' | A2:1.5' A2:.5' C#3:1.5' C#3:.5' | " + go(("B2", "G2")) + " | F#2:1.5' F#2:.5' G2:1.5' G2:.5' | " + go(("A2", "A2"), ("Bb2", "Bb2")); s.blow("low_brass", deep, bar=25, level=-24, dyn=.85, send=.3); s.machine("bass", deep, bar=25, up=-12, level=-27.5, dyn=.8, name="bass 5", release=.2); s.broken("violas", square, "1 2 3 1 2 3 2 3", bar=25, low="F#3", voices=3, level=-28, dyn=.85, how="bow", short=True, name="violas short 2")
    s.pluck("bells", "D5:1 A4 F#4 D4 | F#4:4 | D5:1 B4 G4 F#4 | A4:4 | D5:1 B4 F#4 B4 | D4:4 | E5:1 C#5 A4 E4 | F4:4", bar=25, level=-28, dyn=.75, send=.5, pan=-.2, name="peal"); s.pluck("timpani", "D3:3 A2:.5 A2 | B2:2 F#2 | G2:2 G2:1 A2:.5 A2 | A2:2 C#3 | B2:3 G2:1 | F#2:2 G2 | A2:3 A2:.5 A2 | Bb2:3 Bb2:.5 Bb2", bar=25, level=-26, dyn=[(25, .85), (33, .95)], send=.4)
    # Round the corner, back to the first street.
    s.blow("trumpets", "G5:1.5> E5:.5 G5:2, | -:4 | D5:1.5> E5:.5 D5:1 E5 | C#5:1.5> E5:.5 A4 B4 C#5 E5", bar=33, level=-22, dyn=[(33, .75), (36.9, .9)], send=.4, name="trumpets turn"); s.blow("horns", "-:4 | B4:1.5> G4:.5 B4:2, | G4:4 | A4:4", bar=33, level=-24, dyn=[(33, .7), (36.9, .85)], send=.45, name="horns turn"); s.blow("low_brass", go(("C3", "C3"), ("B2", "B2"), ("A2", "A2"), ("A2", "A2")), bar=33, level=-24, dyn=[(33, .7), (36.9, .95)], send=.3); s.machine("bass", "C2:4 | B1 | A1 | A1", bar=33, level=-26, dyn=.75, name="bass 6"); s.broken("violas", back, "1 2 3 1 2 3 2 3", bar=33, low="G3", voices=3, level=-29, dyn=[(33, .6), (36.9, 1)], how="bow", short=True, name="violas short 3")
    # Skins and hands.
    s.hits("clap", "X..X..X.|X..X..X.|X..X..X.|X..X.XX.|X..X..X.|X..X..X.|X..X..X.|X..XX.X.|x.....x.|x.....xx|x.....x.|x.....xx|x..x..x.|x..x..x.|x..x..x.|X.X.X.XX|x..x..x.|x..x.xx.|x..x..x.|x.xx.xx.|....|....|x...x...|x.x.xxxx|X..X..X.|X..X.XX.|X..X..X.|X..X.XX.|X..X..X.|X..X.XX.|X..X..X.|X..XX.XX|X..X..X.|X..X..X.|X..X.XX.|X.XX.XXX", level=-27, dyn=[(1, .8), (9, .6), (16, .8), (17, .6), (25, .9), (33, .8)], send=.35)
    s.hits("taiko", "X.....x.|X.....xx|X.....x.|x..x..x.|X.....x.|X.....xx|X.....x.|X..x.xxx|x.......|x.....x.|x.......|x.....xx|x.....x.|x.....x.|X..x....|X...X.xx", level=-23, dyn=[(1, .85), (9, .6), (16, .9)], send=.35); s.hits("taiko", "x.....x.|x..x..x.|x..x..xx|x.xxxxxx|X..x..X.|X.....xx|X..x..X.|X..x.xxx|X..x..X.|X.....xx|X..x..X.|X.......|X.....x.|X..x..xx|X.....X.|X..Xxxxx", bar=21, level=-22.5, dyn=[(21, .4), (24.9, .95), (33, .8), (36.9, 1)], send=.35, name="taiko 2")
    s.hits("hand", "o..xo.x.|o..xo.xx|o..xo.x.|o.xxo.x.", bar=17, level=-27, dyn=.8, send=.25, pan=.3); s.hits("frame", "x..x..x.", times=4, bar=9, level=-29, dyn=.6, send=.3); s.hits("tom", "..x..x.x|........|..x..x.x|....x.xx", times=2, bar=1, level=-29, dyn=.7, send=.3, pan=.25); s.hits("tom", "........|....x.xx|........|.xx.x.xx", times=2, bar=25, level=-30, dyn=.8, send=.3, pan=.25, name="tom 2"); s.hits("low", "X...|....|x...|....|X...|....|x...|....", bar=25, level=-27); s.hits("cymbal", "X...", bar=1, level=-28); s.hits("cymbal", "x...", bar=9, level=-33); s.hits("cymbal", "X...|....|....|....|x...|....|....|X...", bar=25, level=-27); s.rise(37, 3, -31)
    return s.mix(hall=(2.6, .4, .8), air=2)

@sound("song_victory", "music", loud=-18)
def song_victory(r, take):
    """The match is won. It begins in the light that end_good leaves behind, the horns say SOVEREIGN in major, and after a look over all the land (B flat, and the Neapolitan E flat) everybody says it. The last word has somebody else: three tones of RED, very small, over the B flat that was only a color before."""
    s = Score(76, 32, seed="victory", key="D", tail=6.5, tempo=[(5, 80), (13, 86), (18, 82), (19, 78), (25, 76), (27, 68), (32, 54)])
    # What still hangs in the air.
    s.bow("violins", "F#5:4_ | F#5:2_ G5_ | F#5:2_ D5_ | E5:4", bar=1, level=-31, dyn=[(1, .55), (3, .35), (5, .3)], tremble=True, send=.5); s.bow("second", "A4:4_ | A4:2_ B4_ | B4:4_ | A4:4", bar=1, level=-32, dyn=[(1, .5), (3, .35), (5, .3)], tremble=True, send=.5); s.broken("harp", "D:4 | D:2 G | Bm:4 | A7sus4:2 A", "1 2 3 4 5 6 5 3", bar=1, low="D3", voices=3, level=-28, dyn=[(1, .65), (4, .45)], send=.45, pan=-.2); s.blow("solo_horn", "-:2 D4:1.5 E4:.5 | F#4:1.5 G4:.5 B4:2, | -:1 B4:.5 A4 F#4:1 D4, | -:2 E4:1 A4", bar=1, level=-24, dyn=[(1, .45), (2.5, .6), (5, .5)], send=.55); s.machine("bass", "D2:6 G1:2 | B1:4 | A1", bar=1, level=-31, dyn=[(1, .6), (4, .45)])
    # The horns, and then the violins on their lowest string.
    s.blow("horns", "D4:3 E4:1 | F#4:2 A4 | G4:3 F#4:1 | E4:4,", bar=5, level=-21.5, dyn=[(5, .5), (6.6, .68), (9, .5)], send=.5); s.bow("violins", "F#4:3 G4:1 | A4:2 D5 | C#5:1.5 B4:.5 A4:1 G4 | A4:4,", bar=9, level=-21, dyn=[(9, .5), (11, .72), (13, .5)], send=.4); s.bow("solo_cello", "-:4 | -:4 | -:4 | -:2 A3 | D4:3 E4:1 | C#4:2 B3, | -:4 | -:4", bar=5, level=-26, dyn=[(8, .4), (9.5, .55), (11, .4)], send=.45, pan=.2)
    s.bow("cellos", "D3:4 | F#2 | G2 | A2:2 C#3 | B2:4 | F#2:2 G2 | A2 F#2:1 E2 | A2:4", bar=5, level=-26, dyn=[(5, .4), (11, .65), (13, .5)], send=.35); s.bow("violas", "F#3+A3:4 | A3+D4 | B3+D4 | A3+D4:2_ A3+E4 | B3+D4:4 | A3+C#4:2 B3+D4 | A3+C#4 A3+D4:1 B3+E4 | A3+D4:2_ A3+C#4", bar=5, level=-29, dyn=[(5, .35), (11, .6), (13, .45)]); s.broken("harp", "D:4 | D/F#:4 | G:4 | A7sus4:2 A/C#", "1 3 2 4 3 5 3 2", bar=5, low="D3", voices=3, level=-28, dyn=[(5, .45), (8, .6)], send=.4, pan=-.2, name="harp 2"); s.broken("harp", "Bm:4 | F#m:2 G | A:2 D/F#:1 Em | A7sus4:2 A", "1 3 5 6 0 0 2 0", bar=9, low="D3", voices=3, level=-28, dyn=[(9, .5), (12, .6)], send=.45, pan=-.2, name="harp 3"); s.sing("women", "D4+B4:4 | C#4+A4:2 D4+B4 | E4+A4 F#4+A4:1 E4+G4 | D4+A4:2_ C#4+A4", bar=9, level=-31, dyn=[(9, .3), (11, .5), (13, .4)], vowel="u", send=.65); s.hits("low", "x...|....|x...|....|x...|....|x...|..x.", bar=5, level=-29, dyn=.6, send=.4)
    # Whenever they hold their breath, somebody alone puts in a word: an oboe, and then a flute that already knows of the F.
    s.blow("oboe", "-:1 D5:.5 E5 F#5:1 E5:.5_ C#5 | D5:1.5,", bar=8, level=-24, dyn=[(8, .4), (8.6, .65), (9.3, .35)], send=.5); s.blow("flute", "-:1 D5:.5 E5 G5:1.5 E5:.5_ | F5:2.5,", bar=12, level=-25, dyn=[(12, .4), (12.6, .65), (13.6, .35)], send=.55)
    # From the balcony one sees all of it. It gets darker, and larger.
    s.bow("violas", "D4:3 C4:1 | A3:2 C4 | Bb3:3 D4:1 | C4:2 E4", bar=13, level=-24, dyn=[(13, .45), (17, .7)], send=.4, name="violas sing"); s.bow("violins", "D5:3 C5:1 | A4:2 C5 | Bb4:3 D5:1 | C5:2 E5 | G5:3 F5:1 | E5:1 D5 C#5 E5", bar=13, level=-21, dyn=[(13, .45), (17, .75), (18.8, .82)], send=.45, name="violins 2"); far = "Bb:4 | F/A:4 | Gm:4 | C:4 | Eb/G:4 | A7sus4:2 A"; s.broken("cellos", far, "1 2 3 2 1 2 3 2", bar=13, low="A2", voices=3, level=-28, dyn=[(13, .35), (18.8, .85)], how="bow", short=True, name="cellos short"); s.machine("bass", "Bb1:4 | A1 | G1 | C2 | G1 | A1", bar=13, level=-26, dyn=[(13, .5), (18.8, .85)], name="bass 2"); s.chords("horns", far, bar=13, low="F3", voices=3, level=-28, dyn=[(13, .3), (18.8, .8)], send=.5, name="horns soft"); s.chords("women", "Gm:4 | C:4 | Eb/G:4 | A7sus4:2 A", bar=15, low="F4", voices=3, level=-29, dyn=[(15, .3), (18.8, .75)], vowel="A", send=.65, name="women 2"); s.blow("trumpets", "-:2 Bb4:1.5 Eb5:.5 | E5:3, A4:1", bar=17, level=-25, dyn=[(17, .4), (18.8, .65)], send=.5, name="trumpets far"); s.hits("taiko", "x.......|x.....x.|x..x..x.|x..x.xxx", bar=15, level=-27, dyn=[(15, .3), (18.8, .9)], send=.4); s.pluck("timpani", "A2:.25 " * 16 + "| D3:3 A2:.5 A2 | F#2:2 F2 | G2 D3 | A2:3 A2:.5 A2 | D3:3 D3:1 | C3:2 B2 | A2:3 A2:.5 A2 | Bb2:3 Bb2:.5 Bb2 | D3:4", bar=18, level=-26, dyn=[(18, .15), (18.95, .8), (23, .8), (27, .95)], send=.4); s.rise(19, 5, -29); s.rise(19, 7, -32, "rumble")
    # Everything there is.
    full = "D:4 | D/F#:2 F | G:2 Dsus4:1 D | A7sus4:2 A | D:3 G/D:1 | D/C:2 G/B | A:4 | Bb:4 | D:4"; s.bow("high_violins", "D5:3> E5:1 | F#5:2 A5 | G5:3 F#5:1 | E5:4, | F#5:3> G5:1 | A5:2 D6 | C#6:1.5 B5:.5 A5:1 C#6 | D6:4_ | D6:4,", bar=19, level=-20.5, dyn=[(19, .9), (21, .85), (25, .95), (27, .8), (27.9, .4)], send=.45); s.blow("trumpets", "D4:3> E4:1 | F#4:2 A4 | G4:3 F#4:1 | E4:4, | F#4:3> G4:1 | A4:2 D5 | C#5:1.5 B4:.5 A4:1 C#5 | D5:4_ | D5:3,", bar=19, level=-22.5, dyn=[(19, .8), (25, .92), (27.7, .4)], send=.45); s.blow("horns", "F#4:4 | A3:2 C4 | B3 A3 | A3:1.5> B3:.5 C#4:1 E4, | D4:2 F#4:1 B3 | F#4:2 G4 | E4 G4 | F4:1.5> G4:.5 Bb4:2 | A4:4,", bar=19, level=-25, dyn=[(19, .75), (25, .9), (27.8, .35)], send=.5, name="horns 2")
    s.chords("women", full, bar=19, low="F#4", voices=3, level=-25.5, dyn=[(19, .7), (26, .9), (27.9, .3)], vowel="A", send=.6, name="women 3"); s.chords("men", full, bar=19, low="D3", voices=3, level=-27.5, dyn=[(19, .7), (26, .85), (27.9, .3)], vowel="O", send=.6); s.blow("low_brass", "D3:4> | F#2:2 F2> | G2 D3 | A2:4 | D3 | C3:2 B2 | A2:4 | Bb2 | D3:4,", bar=19, level=-24.5, dyn=[(19, .75), (26, .92), (27.8, .4)]); s.machine("bass", "D2:4 | F#1:2 F1 | G1 D2 | A1:4 | D2:4 | C2:2 B1 | A1:4 | Bb1 | D2:4", bar=19, level=-25.5, dyn=[(19, .8), (27, .8), (28, .4)], name="bass 3"); s.broken("violas", full, "1 2 3 4 3 2 3 2", bar=19, low="D3", voices=4, level=-28, dyn=[(19, .75), (26, .9), (27.8, .3)], how="bow", short=True, name="violas short")
    s.pluck("bells", "D4:4 | -:2 A4 | G4 D4 | A4:4 | D5:1 A4 F#4 B4 | -:2 D5 | A4:4 | Bb4:2 F4 | D4:4", bar=19, level=-27, dyn=[(19, .75), (27, .6)], send=.5, pan=.2); s.hits("taiko", "X..x..x.|X.....x.|X..x..x.|X..x.xxx|X..x..x.|X.....xx|X..x..x.|X..X.xxx|X.......", bar=19, level=-23.5, dyn=[(19, .85), (26.9, 1)], send=.4, name="taiko 2"); s.hits("cymbal", "X...|....|....|....|X...|....|....|x...|X...", bar=19, level=-30); s.hits("boom", "X...", bar=19, level=-28); s.hits("gong", "x...", bar=27, level=-33, send=.5)
    # When everybody has gone home.
    s.broken("harp", "D:4 | D:4", "1 2 3 4 5 6 7 5", bar=27, low="D3", voices=3, level=-27, dyn=[(27, .65), (28.9, .35)], send=.5, pan=-.2, name="harp 4"); s.bow("violins", "-:4 | A4:4_ | Bb4:4_ | A4:4_ | A4:4", bar=27, level=-31, dyn=[(28, .3), (30, .35), (31.2, .2), (31.95, .02)], mute=True, send=.5, name="violins mute"); s.bow("violas", "-:4 | F#4:4 | D4:4_ | D4:4_ | D4:4", bar=27, level=-31, dyn=[(28, .3), (30, .35), (31.2, .2), (31.95, .02)], mute=True, send=.5, name="violas mute"); s.machine("bass", "D2:4 | Bb1:4 | D2:4", bar=28, level=-28, dyn=[(28, .4), (29, .5), (31, .3)], attack=.4, release=2.5, name="bass 4")
    s.sing("solo_woman", "D4:1.5 E4:.5 F4:2,", bar=29, level=-25, dyn=[(29, .4), (29.6, .5), (30, .3)], vowel="mum", send=.6, breath=.18); s.pluck("zither", "D3:2 F3 | -:2 D3 | D2:4", bar=29, level=-28, dyn=[(29, .5), (31, .35)], send=.5, pan=-.15)
    return s.mix(hall=(3.2, .4, .88), glue=1.4, air=2)

# ---------------------------------------------------------------- curtains

def _bell(pitch, force=.8): return _tone("bells", midi(pitch), force, 0)
def _cloth(r, seconds, a, b, c, at): return tones.whoosh(r, seconds, a, b, c, at, .8, -4, .1, (-.4, .4))

@sound("veil", "theme", loud=-18)
def veil(r, take):
    """The curtain between the menu and a match: the strings come together from above and below until nothing is left between them but a fifth, and a bell says that this is final."""
    s = Score(60, 3, beats=1, seed="veil", key="Dm", tail=2)
    s.bow("violas", "A4:.26_ G4_ F4_ D4:.22_ | A3:1.1", level=-22.5, dyn=[(1, .9), (2, .6), (3, .2)], send=.4, attack=.03, bright=.15); s.bow("cellos", "D2:.26_ E2_ F2_ A2:.22_ | D3:1.1", level=-21, dyn=[(1, .85), (2, .6), (3, .2)], send=.35, attack=.03, pan=-.4); s.machine("bass", "D2:1 | D2:1", bar=1, level=-27, dyn=[(1, .3), (2, .7), (3, .3)], attack=.3, release=.8); s.add("cloth", _cloth(r, 1.25, 3800, 1300, 260, .4), -27, send=.35); s.add("bell", _bell("D3", 1), -20.5, send=.45, at=.98); s.add("bell above", _bell("A4"), -31, send=.6, at=.99); s.hits("low", ".|x", level=-30, send=.4)
    return width(_ends(s, 2.95, 1.3, (2.4, .5, .8), clear=3), .6)

@sound("hand_over", "theme", loud=-18)
def hand_over(r, take):
    """The same curtain, backwards: the bell comes before it is struck, and the fifth opens to both sides. After 1.2 seconds a House wants to speak, so by then there is only the hall."""
    s = Score(60, 3, beats=1, seed="hand over", key="Dm", tail=2); b = _bell("D3")[:n(.55)][::-1]
    s.add("bell back", fade(b, .3, .015), -25, send=.35); s.bow("violas", "A3:.3_ D4:.16_ F4_ A4:.55", level=-21.5, dyn=[(1, .45), (1.6, .85), (2.1, .3)], send=.35, attack=.05, pan=-.25); s.bow("cellos", "D3:.3_ C3:.16_ A2_ D2:.5", level=-24, dyn=[(1, .4), (1.6, .75), (2.1, .3)], send=.3, attack=.05); s.machine("bass", "-:.6 D2:.32", level=-28, dyn=.6, release=.3); s.pluck("harp", "-:.3 D4:.08 A4 D5 F5 A5 D6", level=-25.5, dyn=.6, send=.45); s.add("cloth", _cloth(r, 1.0, 160, 1500, 700, .6), -31, send=.3)
    return _ends(s, 2.8, 1.9, (2.6, .4, .8))

# ---------------------------------------------------------------- what has happened in this turn

@sound("fallen", "theme", loud=-16)
def fallen(r, take):
    """A House is no more. A gong, and the first three tones of the throne, but downwards, over the oldest cadence there is, whose last chord nobody has filled."""
    s = Score(54, 2, seed="fallen", key="Dm", tail=4)
    s.hits("gong", "X...", level=-22, send=.5); s.hits("cymbal", "x...", level=-33, send=.6); s.hits("taiko", "X..x.x..|X.......", level=-24, send=.45); s.hits("low", "X...|X...", level=-31, send=.4); s.blow("low_brass", "-:1 F3+D3+Bb1:1.4_ E3+C#3+A1:1.6, | D3+A2+D2:2.4", level=-20, dyn=[(1.2, .88), (1.9, .65), (2.05, .75), (2.6, .3)], send=.45, bright=.6); s.hits("chain", "....|x...", level=-33, send=.6, pan=.3); s.machine("bass", "-:1 Bb1:1.4 A1:1.6 | D2:3", level=-26, dyn=[(1, .8), (2, .6), (2.6, .3)], release=1); s.sing("men", "-:1 F3:1.4_ E3:1.6, | D3:2.4", level=-26, dyn=[(1.2, .6), (2, .4), (2.6, .2)], vowel="O", send=.7)
    return _ends(s, 7.4, 2.4, (3.6, .45, .9), clear=3)

@sound("fare_claim", "theme", loud=-15)
def fare_claim(r, take):
    """Somebody says: that seat is mine. The horns blow the call, the trumpets lift it one step too high, and the fourth below them does not come down."""
    s = Score(92, 3, seed="claim", key="Dm", tail=4)
    s.blow("horns", "D4:.75> D4:.25' E4:.5> F4:.5 A4:1, Bb4:.5 G4 | A4:4_ | A4:1.5", level=-20.5, dyn=[(1, .8), (1.9, .85), (2.3, .7), (3.3, .3)], send=.45); s.blow("trumpets", "-:2 A4:.5> C5 D5:1 | E5:4_ | E5:1.5", level=-20, dyn=[(1.5, .75), (2, .95), (2.5, .7), (3.3, .3)], send=.45, pan=-.15); s.blow("low_brass", "D3+D2:2> C3+F2:1 F3+Bb2 | E3+A2:4_ | E3+A2:1.5", level=-23, dyn=[(1, .8), (2, .85), (3.3, .3)], send=.35)
    s.chords("violins", "A7sus4:4 | A7sus4:1.5", bar=2, low="G4", voices=3, level=-26, dyn=[(2, .85), (2.6, .5), (3.3, .2)], tremble=True, send=.45); s.machine("bass", "D2:2 F2:1 Bb1 | A1:5.5", level=-25, dyn=[(1, .7), (2, .9), (3.3, .3)], release=.8); s.hits("taiko", "X..xx.xx|X.......", level=-23, send=.35); s.hits("cymbal", "....|X...", level=-26); s.hits("boom", "....|X...", level=-33)
    return _ends(s, 6.3, 2.2)

@sound("fare_conquest", "theme", loud=-15)
def fare_conquest(r, take):
    """A film has ended well for the player. One chord from outside, a C, and the door is open."""
    s = Score(112, 2, seed="conquest", key="D", tail=4)
    s.blow("trumpets", "D5:.5> A4:.25' A4' D5:.5> F#5 E5> G5 B5:1> | A5:3,", level=-20, dyn=[(1, .8), (2, 1), (2.45, .95), (2.8, .5)], send=.4); s.blow("horns", "A4:.5> F#4:.25' F#4' A4:.5> D5 C5> E5 D5:1> | D5+F#4:3,", level=-23, dyn=[(1, .8), (2, .95), (2.45, .9), (2.8, .45)], send=.45); s.blow("low_brass", "D3+A2:1.5' D3+A2:.5' C3+G2:1' G2+D3:1' | D3+D2:3,", level=-22.5, dyn=[(1, .8), (2, 1), (2.45, .95), (2.8, .45)], send=.35); s.blow("trombones", "F#3+A3:1.5' F#3+A3:.5' E3+G3:1' G3+B3:1' | F#3+A3:3,", level=-23, dyn=[(1, .8), (2, .9), (2.8, .4)], send=.4); s.machine("bass", "D2:1.5' D2:.5' C2:1' G1:1' | D2:3", level=-25, dyn=[(1, .8), (2, .95), (2.8, .35)], release=.3); s.bow("violins", "-:4 | D4+F#4+D5+F#5:3", level=-25.5, dyn=[(2, .9), (2.7, .3)], tremble=True, send=.4)
    s.hits("taiko", "X.xxX.X.|X..x.x..", level=-21.5, send=.35); s.hits("cymbal", "....|X...", level=-25); s.hits("low", "X...|X...", level=-28)
    return _ends(s, 4.6, 1.8, (2.4, .4, .75))

@sound("fare_standing", "theme", loud=-17)
def fare_standing(r, take):
    """One place higher among the Houses, counted in provinces: the horns go up four steps in thirds, the harp is already upstairs."""
    s = Score(104, 2, seed="standing", key="D", tail=3)
    s.blow("horns", "D4+A3:.5 E4+C#4 F#4+D4 G4+E4 A4+F#4:2.5,", level=-20.5, dyn=[(1, .55), (1.5, .85), (2.1, .3)], send=.5, pan=-.25); s.blow("low_brass", "D3:.5 C#3 B2 A2 D3+D2:2.5,", level=-21.5, dyn=[(1, .5), (1.5, .75), (2.1, .3)], send=.4); s.pluck("harp", "D3:.25 A3 C#4 E4 F#4 B4 A4 C#5 D5 F#5 A5 D6:1.25", level=-23, dyn=[(1, .6), (1.6, .9)], send=.45, pan=-.2); s.bow("violins", "-:2 D5+A5:2,", level=-28, dyn=[(1.5, .6), (2, .3)], send=.5); s.machine("bass", "D2:.5 C#2 B1 A1 D2:2", level=-24, dyn=[(1, .5), (1.5, .8), (2, .3)], release=.6); s.hits("taiko", "..x.X...", level=-27, send=.35); s.hits("cymbal", "..x.", level=-31, send=.45); s.pluck("glock", "-:2.75 D6:1.25", level=-38, dyn=.6, send=.5)
    return _ends(s, 3.7, 1.5, (2.4, .4, .75))

@sound("fare_loss", "theme", loud=-17)
def fare_loss(r, take):
    """A film has ended badly for the player. It goes down, step by step, with a straight back."""
    s = Score(80, 2, seed="loss", key="Dm", tail=3)
    s.blow("solo_horn", "A4:.75> G4:.25 F4:.75, E4:.25 C#4:.5_ D4:1.5,", level=-20.5, dyn=[(1, .8), (1.6, .65), (2.1, .35)], send=.5, pan=-.45, bright=.15)
    s.bow("cellos", "D3:1> Bb2 A2:.5 D3:1.5,", level=-20.5, dyn=[(1, .85), (1.6, .7), (2.1, .3)], send=.35, attack=.06, pan=-.35, bright=.15); s.bow("violas", "F3+A3:1> D3+F3 E3+G3:.5 D3+A3:1.5,", level=-26, dyn=[(1, .85), (1.6, .7), (2.1, .3)], send=.35, attack=.06, pan=-.5, bright=.2); s.bow("basses", "D2:1> Bb1 A1:.5 D2:1.5,", level=-25, dyn=[(1, .8), (2.1, .35)], send=.3, attack=.06); s.hits("taiko", "X.x.xx..", level=-26, send=.4); s.hits("low", "X...", level=-35, send=.4)
    return _ends(s, 4.6, 1.6, (2.8, .4, .8), clear=3, air=4)

@sound("fare_rising", "theme", loud=-16)
def fare_rising(r, take):
    """The Rising is no longer a secret. Nobody plays a fanfare for that: frame drums, four hummed tones that climb, and a street full of people behind the wall."""
    s = Score(96, 3, seed="rising call", key="Dm", tail=3)
    s.sing("men", "D3:1 F3 E3 A3:4,", level=-22.5, dyn=[(1, .6), (2, .75), (2.8, .35)], vowel="uuuO", send=.45, back=.1); s.sing("women", "D4:1 F4 E4 A4:4,", level=-22, dyn=[(1, .5), (2, .7), (2.8, .3)], vowel="mmuu", send=.5, back=.1); s.hits("frame", "X..x..x.|X..x.x..", level=-21, dyn=[(1, .9), (2.5, .5)], send=.3); s.hits("stamp", "X...|X...", level=-25, send=.35); s.hits("low", "X...|x...", level=-33); s.pluck("zither", "D3:.5 A3 D4 -:.5 A3:.5 D4 A4 -:.5 | D4:4", level=-26, dyn=.65, send=.35, pan=-.3)
    c = tones.crowd(r, 5.0, "cheer", 40); s.add("crowd", band(c, 350, 2600, 1) * curve([(0, 0), (1.6, .25), (3.2, 1), (5, 0)], 5.0, "smooth")[:, None], -29, send=.6, back=.6)
    return _ends(s, 5.7, 2.0, (2.6, .5, .8))

# ---------------------------------------------------------------- the last page

@sound("end_good", "theme", loud=-14)
def end_good(r, take):
    """Won. The call in major, and it does not stay open any more: F, B flat, C, and then D with every voice, every bell and every skin in the house."""
    s = Score(88, 3, seed="end good", key="D", tail=6); c = "D:2 Bm:1 F | Bb:1 C D:2 | D:2"; w = [(1, .7), (2, .88), (2.45, .92), (2.5, 1), (3, .95), (3.5, .35)]
    s.blow("trumpets", "D5:1.5> E5:.5 F#5:1> A5 | F5:1> G5 F#5:2_ | F#5:1.8,", level=-20, dyn=w, send=.4); s.blow("horns", "D4:1.5> E4:.5 F#4:1> A4 | D5:1> C5 A4:2_ | A4:1.8,", level=-22, dyn=w, send=.45); s.bow("high_violins", "D5:1.5> E5:.5 F#5:1> A5 | D6:1> E6 D6:2_ | D6:1.8,", level=-21.5, dyn=w, send=.45); s.blow("low_brass", "D3+D2:2> B2+F#3:1 F3+F2 | Bb2+F3:1> C3+E3 D3+D2:2_ | D3+D2:1.8,", level=-22, dyn=w, send=.35)
    s.chords("trombones", c, low="D3", voices=3, level=-26, dyn=w, send=.4); s.chords("women", c, low="F#4", voices=3, level=-24, dyn=w, vowel="A", send=.6); s.chords("men", c, low="D3", voices=3, level=-26, dyn=w, vowel="A", send=.6); s.machine("bass", "D2:2 B1:1 F1 | Bb1 C2 D2:3.8", level=-24, dyn=w, release=1.0); s.bow("violins", "D4+A4:2 D4+F#4:1 C4+F4 | F4+Bb4:1 E4+G4 D4+F#4:2_ | D4+F#4:1.8", level=-26, dyn=w, tremble=True, send=.4)
    s.hits("taiko", "X..xX.xx|X.X.X.xx|X.......", level=-21.5, dyn=1, send=.35); s.hits("cymbal", "X...|..X.", level=-27, dyn=1); s.hits("boom", "X...|..X.", level=-24, dyn=1); s.pluck("bells", "D4:4 | -:2 D5:.5 A4 F#4 D4", level=-25, dyn=.9, send=.5); s.pluck("harp", "-:2 D3:.125 A3 D4 F#4 A4 D5 F#5 A5 D6:1", bar=2, level=-27, dyn=.9, send=.4)
    return _ends(s, 8.6, 3.2, (3.4, .38, .9))

@sound("end_bad", "theme", loud=-15)
def end_bad(r, take):
    """Lost. The call begins as always. The fourth tone comes half a step too low, and that was it. What is left is a half tone in the depth that settles, and a cello that finishes the sentence for itself."""
    s = Score(76, 3, seed="end bad", key="Dm", tail=5)
    s.blow("trumpets", "D5:1.5> E5:.5 F5:1> Ab5:.45'", level=-21, dyn=[(1, .8), (1.7, .95)], send=.5); s.blow("horns", "D4:1.5> E4:.5 F4:1> Ab4:.45'", level=-21.5, dyn=[(1, .8), (1.7, .95)], send=.5); s.blow("low_brass", "D3+D2:2> Bb2+F3:1> B2+D3:.45'", level=-22, dyn=[(1, .8), (1.7, .95)], send=.45); s.bow("violins", "D4+A4:2 D4+F4:1 D4+F4:.45'", level=-26, dyn=[(1, .7), (1.7, .9)], tremble=True, send=.4)
    s.hits("taiko", "X..x..xx|X.......", level=-22, send=.4); s.hits("boom", "....|X...", level=-23, send=.4); s.hits("gong", "....|x...", level=-29, send=.5); s.hits("cymbal", "....|x...", level=-31, send=.5); s.bow("basses", "Eb2:1.5> D2:3,", bar=2, level=-23, dyn=[(2, .85), (2.6, .5), (3.1, .2)], send=.4, attack=.05); s.bow("cellos", "Bb2:1.5> A2:3,", bar=2, level=-25, dyn=[(2, .8), (2.6, .45), (3.1, .2)], send=.4, attack=.05, pan=-.5); s.bow("solo_cello", "-:1.5 F3:.75 E3:.25_ D3:1.7,", bar=2, level=-22, dyn=[(2.3, .55), (2.6, .6), (3.1, .2)], send=.5, pan=-.3)
    return _ends(s, 8.4, 2.6, (3.4, .42, .9))

@sound("end_cold", "theme", loud=-15)
def end_cold(r, take):
    """The Golds are gone. No harmony, for there is nobody left who would write one: voices and drums on the same four tones, and after that a wind through open doors."""
    s = Score(72, 3, seed="end cold", key="Dm", tail=5); w = [(1, .75), (1.8, .95), (2, .9), (2.5, .35)]
    s.sing("men", "D3:1> F3> E3> A3:2.6,", level=-20, dyn=w, vowel="AOOA", send=.45, back=.1); s.sing("women", "D4:1> F4> E4> A4:2.6,", level=-21, dyn=w, vowel="AOOA", send=.45, back=.1); s.blow("low_brass", "D2:1> F2 E2 A2:2.4,", level=-26, dyn=w, send=.4); s.hits("stamp", "X.X.X.X.|....", level=-21, dyn=1, send=.35); s.hits("taiko", "X.X.X.X.|....", level=-21, dyn=1, send=.35); s.hits("low", "X...|x...", level=-32); s.pluck("zither", "D3+D4:1 F3+F4 E3+E4 A3+A4:3", level=-26, dyn=.8, send=.4)
    s.add("wind", tones.wind(r, 6.5, 200, 750, .35, .45) * curve([(0, 0), (1.6, .6), (3.0, 1), (6.5, .3)], 6.5, "smooth")[:, None], -28, send=.35, at=2.4); s.pluck("zither", "A3:1 D3", bar=2, beat=4, level=-32, dyn=.35, send=.6, name="zither far")
    return _ends(s, 8.6, 2.4, (3.4, .5, .9))

# ---------------------------------------------------------------- the Houses

@sound("house_augustus", "theme", loud=-18)
def house_augustus(r, take):
    """The lion: bright brass on the fifth, and then on the octave, as if there had never been a doubt."""
    m, c, k = HOUSES["augustus"]; s = Score(108, 2, seed="augustus", key=k, tail=4); w = [(1, .75), (2, .92), (2.7, .4)]
    s.blow("trumpets", m, level=-20, dyn=w, send=.4); s.blow("trombones", m, up=-12, level=-23, dyn=w, send=.35); s.chords("horns", c, low="D3", voices=3, level=-23.5, dyn=w, send=.45, pan=-.15); s.bow("cellos", "F#3+A3:4> | G3+B3:1 F#3+A3:2.5,", level=-23.5, dyn=w, send=.35, pan=-.2); s.machine("bass", "D2:4 | G1:1 D2:2.5", level=-26, dyn=w, release=.6); s.bow("violins", "-:2 A4:2 | B4+D5:1 A4+D5:2.5", level=-28, dyn=w, tremble=True, send=.4); s.hits("taiko", "X..x..xx|X...x...", level=-24, send=.35); s.hits("cymbal", "....|X...", level=-27); s.hits("low", "x...|X...", level=-30)
    return _ends(s, 4.7, 1.8, (2.4, .4, .75))

@sound("house_bellona", "theme", loud=-18)
def house_bellona(r, take):
    """The eagle: strings that march, climb, hang in the air for a moment, and fall on something."""
    m, c, k = HOUSES["bellona"]; s = Score(112, 2, seed="bellona", key=k, tail=4); w = [(1, .85), (2, .95), (2.6, .5)]
    s.bow("violins", m, level=-20.5, dyn=w, attack=.03, send=.35, bright=.15); s.bow("cellos", m, up=-12, level=-23.5, dyn=w, attack=.03, send=.3); s.bow("violas", "D4:.5' D4' G4' D4' G4:1.5> G4:.5 | Bb4+D4:1.4", level=-26, dyn=w, attack=.03, send=.3); s.bow("second", "-:1 F5:.25 Eb5 D5 C5 Bb4 A4 G4 D4 G3:1>", bar=2, level=-24, dyn=[(2, .7), (2.75, 1)], short=True, send=.3, name="dive"); s.blow("low_brass", "G2:.5' -:.5 G2' -:.5 Eb3+Eb2:2> | G2+D3:1.5, -:1.5 G2:1>", level=-25, dyn=w, send=.35); s.hits("taiko", "x.x.X..x|X.....X.", level=-23.5, send=.35); s.hits("low", "....|x..X", level=-28); s.hits("stick", "xoxoX.xo|X.......", level=-34, dyn=.7, send=.4, pan=-.3)
    return _ends(s, 4.6, 1.6, (2.2, .42, .7))

@sound("house_julii", "theme", loud=-18)
def house_julii(r, take):
    """Silk and silver: a harp that has never had to raise its voice."""
    m, c, k = HOUSES["julii"]; s = Score(104, 2, seed="julii", key=k, tail=4)
    s.pluck("harp", m, level=-20, dyn=.62, send=.35, pan=-.2); s.machine("bass", "F2:2 Bb1 | F2:3", level=-30, dyn=[(1, .5), (2.7, .25)], attack=.05, release=.6); s.pluck("celesta", m, level=-25, dyn=.7, send=.45, pan=.25); s.broken("harp", "Fmaj7:2 Bb6 | Fmaj7:3", "1 3 2 4", bar=1, low="F3", voices=4, level=-25, dyn=[(1, .5), (2.6, .35)], send=.35, name="harp low"); s.chords("second", c, low="A3", voices=3, level=-27, dyn=[(1, .35), (2, .55), (2.8, .25)], mute=True, send=.45); s.bow("cellos", "F2:2 Bb2 | F2:3,", level=-26, dyn=[(1, .4), (2, .5), (2.7, .25)], send=.35); s.pluck("glass", "-:1 C6:.5 E6 A6:1.5", bar=2, level=-29, dyn=.5, send=.55)
    return _ends(s, 4.8, 1.8, (2.6, .35, .75), clear=4, air=4)

@sound("house_lune", "theme", loud=-18)
def house_lune(r, take):
    """The moon: glass, and voices that come from far away and have been correct all their lives."""
    m, c, k = HOUSES["lune"]; s = Score(100, 2, seed="lune", key=k, tail=4)
    s.pluck("glass", m, up=12, level=-23, dyn=.6, send=.45); s.sing("women", "B4:2 F#5:1 E5 | C#5:3,", level=-22, dyn=[(1, .45), (1.6, .6), (2.7, .3)], vowel="u", send=.65, breath=.18, pan=-.1); s.machine("glass", "B3+F#4:2 F#3+A4 | A3+E4:3", level=-28, dyn=[(1, .5), (2, .55), (2.7, .3)], attack=.12, send=.45); s.pluck("celesta", "-:.5 F#5 -:1.5 C#6:.5 -:1 | -:.5 E5 F#5 A5 -:2", level=-30, dyn=.5, send=.5, pan=.3); s.bow("cellos", "B2:2 D3 | A2:3,", level=-24.5, dyn=[(1, .4), (2, .5), (2.7, .2)], mute=True, send=.45, pan=-.6); s.machine("bass", "B1:2 D2 | A1:3", level=-29, dyn=.5, attack=.08, release=.8)
    return _ends(s, 4.9, 1.8, (3.4, .3, .9))

@sound("house_telemanus", "theme", loud=-18)
def house_telemanus(r, take):
    """A hunt, and the whole family has come along: horns, hide drums and the uncles."""
    m, c, k = HOUSES["telemanus"]; s = Score(112, 2, seed="telemanus", key=k, tail=4); w = [(1, .7), (2, .85), (2.7, .4)]
    s.blow("horns", m, level=-20, dyn=w, send=.45, pan=-.35, bright=.5); s.blow("trombones", "-:1 F3:.5 G3 A3:1 G3 | F3+C3:3,", level=-25, dyn=w, send=.4, bright=.4); s.bow("cellos", "F2:1.5' F2:.5' F2:1' E2' | F2:3,", level=-26, dyn=w, attack=.03, send=.3, pan=-.4); s.sing("men", "-:4 | F3+A3+C4:3,", level=-24, dyn=[(2, .7), (2.7, .3)], vowel="O", send=.5); s.machine("bass", "F2:3 E2:1 | F2:3", level=-27, dyn=w, release=.6); s.hits("tom", "X.xxX.xx|X..x..x.", level=-23.5, dyn=[(1, .9), (3, .6)], send=.3); s.hits("frame", "..x..x.x|..x..x..", level=-27, send=.3, pan=.3); s.hits("low", "X...|X...", level=-31); s.hits("cymbal", "....|x...", level=-31, send=.4); s.bow("violins", "-:4 | A4+C5:3,", level=-28, dyn=w, tremble=True, send=.45)
    return _ends(s, 4.7, 1.8, (2.2, .4, .7), clear=5)

@sound("house_raa", "theme", loud=-18)
def house_raa(r, take):
    """Dust and ice: few strings, no hall to flatter them, and a half tone that never settles."""
    m, c, k = HOUSES["raa"]; s = Score(96, 2, seed="raa", key=k, tail=3)
    s.bow("solo_viola", "E4:2 F4:1/ E4:1, | B3:3.2,", level=-20.5, dyn=[(1, .5), (1.55, .75), (2.2, .5), (2.8, .2)], send=.2, bright=.15); s.bow("cellos", "E3:4_ | E3:3.2,", level=-28, dyn=[(1, .35), (1.6, .6), (2.7, .2)], players=3, send=.2, vibrato=.2); s.bow("basses", "E2:4 | E2:3.2", level=-24.5, dyn=[(1, .4), (1.6, .55), (2.7, .2)], players=2, send=.2, vibrato=.2); s.bow("violas", "-:2.5 F4:.5' E4' E4' | B3:.5' -:3.5", level=-27, dyn=.6, short=True, players=4, send=.2, name="violas short"); s.hits("frame", "x.....o.|x.......", level=-25, dyn=.7, send=.2); s.add("dust", tones.wind(r, 5.0, 500, 2200, .5, .1) * curve([(0, .3), (2, 1), (5, .2)], 5.0)[:, None], -36, send=.2)
    return _ends(s, 4.7, 1.5, (1.3, .6, .45))
