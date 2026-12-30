"""Draws the icons of the interface. Every file set_*.py in this folder holds some of them in a list ICONS, and the name of the function is the name of the file.

usage: python draw.py path/to/assets/icons [name ...]     writes all icons, or only those named. The Sigils of the Colors go to the folder sigils beside it
"""
import importlib, pathlib, sys
from pen import *

SIGILS = "gold silver white copper blue yellow green violet orange gray brown obsidian pink red".split()


def every():
    """All icons: the name, the lit plane and the shaded one."""
    here = pathlib.Path(__file__).parent; sys.path.insert(0, str(here)); out = {}
    for f in sorted(here.glob("set_*.py")):
        for draw in importlib.import_module(f.stem).ICONS:
            if draw.__name__ in out: raise SystemExit(f"{draw.__name__} is drawn twice")
            lit, shade = draw(); out[draw.__name__] = lit, shade - lit
    return out


if __name__ == "__main__":
    to = pathlib.Path(sys.argv[1]); to.mkdir(parents=True, exist_ok=True); only = sys.argv[2:]
    for name, (lit, shade) in every().items():
        if not only or name in only: (to.parent / "sigils" / f"{name}.svg" if name in SIGILS else to / f"{name}.svg").write_text(svg(lit, shade))
