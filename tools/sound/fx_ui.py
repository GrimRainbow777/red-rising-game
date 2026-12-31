"""The clicks of the interface. They are heard thousands of times, so they are short, dry, soft and never bright: metal riders, stone and glass, like the instruments on the desk of a Gold."""
from book import sound
from tones import *

DESK = dict(t60=.35, dark=.6, size=.08, before=.002, seed="desk")
def desk(x, wet=.22): return echo(x, room(**DESK), wet)
def tick(r, pitch, seconds=.05, wood=.4, skin=.5):
    """A small thing that clicks into its place: a touch of noise, a bit of metal, a bit of wood."""
    x = struck([(pitch, seconds, 1), (pitch * 2.76, seconds * .5, .35), (pitch * 5.4, seconds * .25, .12), (pitch * .31, seconds * 1.4, wood)], seconds * 2.5, r, .0007); c = band(noise(.006, r, -1), pitch * .8, min(pitch * 5, 16000)) * decay(.006, .005, .0004)[:, None]; put(x, c, 0, todb(skin)); return x

@sound("ui_hover", "ui", loud=-45, takes=3)
def hover(r, k): return desk(low(tick(r, 1450 * 2 ** ((k - 1) / 24), .022, .15, .2), 6500), .12)
@sound("ui_click", "ui", loud=-31, takes=3)
def click(r, k): x = tick(r, 980 * 2 ** ((k - 1) / 24), .045, .7, .6); put(x, tick(r, 1650, .02, .1, .3) * .35, .034); return desk(low(x, 9000))
@sound("ui_door", "ui", loud=-27)
def door(r, k):
    """One of the ways into the game, or a card that is chosen: a stone bolt with a breath of a hall behind it."""
    x = blank(.5); put(x, tick(r, 520, .09, 1, .6)); put(x, drum(r, 95, .3, .2, .2, 1, .1), .004, -7); put(x, tick(r, 1220, .05, .2, .3), .05, -8); return echo(low(x, 7500), room(1.1, .5, .35, .012, "gallery"), .16)
@sound("ui_order", "ui", loud=-28, takes=2)
def order(r, k):
    """An order lies on the table: a metal tag that is set down."""
    x = blank(.4); put(x, tick(r, 760 * (1 + .04 * k), .06, 1, .7)); put(x, metal(r, 1900, .22, 7, .35, .4, .2) * .22, .012); put(x, tick(r, 1380, .03, .3, .4) * .5, .062 + .006 * k); return desk(low(x, 9500), .3)
@sound("ui_undo", "ui", loud=-30)
def undo(r, k):
    """The tag is lifted and slides back."""
    x = blank(.45); s = band(noise(.16, r, -2), 900, 5200) * np.hanning(n(.16))[:, None]; put(x, s, .01, -6); put(x, tick(r, 1150, .03, .3, .4)); put(x, tick(r, 640, .06, .9, .6), .15, -2); return desk(low(x, 8000), .3)
@sound("ui_refuse", "ui", loud=-31)
def refuse(r, k):
    """A bolt that does not move. Two dull knocks, no buzzer."""
    x = blank(.35)
    for at, v in ((0, 0), (.085, -3)): put(x, tick(r, 235, .06, 1, .25), at, v); put(x, drum(r, 130, .12, .1, .1, 1, .4), at, v - 8)
    return desk(low(x, 2600), .25)
@sound("ui_page", "ui", loud=-34)
def page(r, k):
    """One page of the menu gives way to the next."""
    x = whoosh(r, .55, 240, 900, 300, .4, .9, -4, .1, (-.35, .35)); put(x, tick(r, 410, .08, 1, .2), .30, -16); return echo(x, room(1.4, .5, .4, .01, "gallery"), .25)
@sound("ui_open", "ui", loud=-29)
def open_(r, k):
    """A window opens: a plate of stone glides in and stops."""
    x = blank(.7); s = shape(noise(.3, r, -3), lambda f, t: peak(f, 340 + 900 * t, .8)) * np.hanning(n(.3))[:, None] ** .7; put(x, norm(s), 0, -9); put(x, tick(r, 330, .12, 1, .5), .17, -3); put(x, drum(r, 74, .35, .15, .15, 1, 0), .172, -8); put(x, glass(r, 1320, .5, .9), .18, -27); return echo(low(x, 7000), room(1.2, .5, .35, .01, "gallery"), .22)
@sound("ui_close", "ui", loud=-31)
def close(r, k): x = blank(.5); s = shape(noise(.2, r, -3), lambda f, t: peak(f, 800 - 1900 * t, .8)) * np.hanning(n(.2))[:, None] ** .7; put(x, norm(s), 0, -9); put(x, tick(r, 270, .1, 1, .4), .12, -3); put(x, drum(r, 68, .25, .1, .1, 1, 0), .12, -9); return echo(low(x, 5000), room(1.0, .6, .3, .01, "gallery"), .18)
