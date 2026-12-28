"""The surfaces that all city models share, in the order of the texture array.

name: (width in m, height in m, windows across, floors, kind)
A wall that uses a layer with windows is stretched a little so that whole windows fit on it.
kind: w = the light channel marks windows that are lit at random, l = lamps that always glow by night, "" = no light.
"""
LAYERS = {
    "marble": (8, 8, 0, 0, ""), "ashlar": (6, 6, 0, 0, ""), "gold": (4, 4, 0, 0, ""), "palace": (9, 11.2, 2, 2, "w"),
    "curtain": (14, 16, 8, 4, "w"), "grid": (14, 15, 4, 4, "w"), "strip": (16, 15, 4, 4, "w"), "panel": (14, 15, 4, 4, "w"),
    "roof": (12, 12, 0, 0, ""), "steel": (8, 8, 0, 0, ""), "rust": (6, 6, 0, 0, ""), "slum": (13, 13, 4, 4, "w"),
    "patch": (13, 13, 4, 4, "w"), "corrugated": (4, 4, 0, 0, ""), "concrete": (9, 9, 0, 0, ""), "shops": (15, 4.6, 3, 1, "w"),
    "armor": (12, 12, 0, 0, ""), "vent": (4, 4, 0, 0, ""), "tiles": (5, 5, 0, 0, ""), "paving": (8, 8, 0, 0, ""),
    "mosaic": (12, 12, 0, 0, ""), "crops": (9, 9, 0, 0, ""), "rock": (14, 14, 0, 0, ""), "leaf": (4, 4, 0, 0, ""),
    "pad": (1, 1, 0, 0, "l"), "lamp": (4, 4, 0, 0, "l"), "lampcool": (4, 4, 0, 0, "l"), "lampred": (4, 4, 0, 0, "l"),
    "paint": (6, 6, 0, 0, ""), "cloth": (4, 4, 0, 0, ""), "signs": (12, 12, 4, 4, "l"), "macro": (1, 1, 0, 0, ""),
}
INDEX = {n: i for i, n in enumerate(LAYERS)}
