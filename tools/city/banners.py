"""Flags and banners. The cloth has the material "flag": the color and the emblem of the owner, moved by the wind."""
from kit import far, rect


def banner_small(m):
    """A street banner on a wall bracket, 1.2 by 3.5 m. The wall is behind, the top at 0."""
    m.beam((-.8, 0, 0), (.8, 0, 0), .07, "gold")
    m.beam((0, 0, 0), (0, .6, .1), .07, "gold")
    m.flag(1.2, 3.5, 0, -.05, -.05)


def banner_long(m):
    """A great banner for facades, 6 by 24 m, the top at 0."""
    m.beam((-3.4, 0, 0), (3.4, 0, 0), .22, "gold")
    m.flag(6, 24, 0, -.1, -.1)


def flag_pole(m):
    """A flag on a pole of 12 m."""
    m.lathe([(.5, 0), (.4, .4), (.1, .6), (.07, 12)], 8, "steel")
    m.lathe([(0, 11.9), (.2, 12.2), (0, 12.6)], 8, "gold")
    m.flag(4.5, 3, .1, 0, 11.8, drop=False)


def standard(m):
    """A standard for a parade, 5 m, with a hanging cloth."""
    m.lathe([(.2, 0), (.05, .2), (.05, 5)], 6, "gold")
    m.beam((-.6, 0, 4.6), (.6, 0, 4.6), .06, "gold")
    m.lathe([(0, 5), (.25, 5.2), (0, 5.7)], 6, "gold")
    m.flag(1.1, 1.9, 0, -.06, 4.55)


MODELS = dict(banner_small=banner_small, banner_long=banner_long, flag_pole=flag_pole, standard=standard)
