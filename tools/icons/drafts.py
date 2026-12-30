"""Good beginnings that are not in use yet. Nobody imports this file: copy what you need into your own set."""
from motifs import *


def letter():
    """A rolled letter with the seal of a House and two ribbons. It was the second choice for influence."""
    roll = rect(6, 34, 90, 62); seal = disc(48, 48, 19); sign = tri(48, 42, 14, True); ribbons = join(poly((40, 48), (48, 48), (44, 94), (36, 86), (28, 92)), poly((48, 48), (58, 48), (68, 92), (59, 87), (52, 94)))
    r = cut(roll, seal) - rect(14, 0, 18.5, 96) - rect(77.5, 0, 82, 96); two = (r & rect(0, 0, 96, 50)) | (seal - sign), (r & rect(0, 50, 96, 96)) | cut(ribbons, seal, roll)
    return tuple(turn(move(s, 0, -8), 30) for s in two)
