"""Builds the fonts of the interface from open ones (npm packages of Fontsource).

usage: python make_fonts.py path/to/node_modules path/to/assets/fonts
needs: pip install fonttools brotli, and npm i @fontsource-variable/montserrat @fontsource-variable/archivo @fontsource/libre-baskerville

Aureate is our own cut for titles, lettered like the charts in the books: the A has no bar, the N is an arch, and there are only capitals.
It is made from Montserrat, so it carries another name, as the license asks. The A is a V turned upside down and the N a U.
Archivo is a variable font. The game takes one narrow width for text and a condensed one for numbers.
"""
import pathlib, shutil, sys
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

src, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])


def rename(font, family, style):
    for n in font["name"].names:
        full = f"{family} {style}"
        if n.nameID in (1, 16): n.string = family
        elif n.nameID in (2, 17): n.string = style
        elif n.nameID in (3, 4): n.string = full
        elif n.nameID == 6: n.string = full.replace(" ", "")


def save(font, name): font.flavor = "woff2"; font.save(out / name); print(name)


def aureate(weight, style, tracking=78):
    font = instancer.instantiateVariableFont(TTFont(src / "@fontsource-variable/montserrat/files/montserrat-latin-wght-normal.woff2"), {"wght": weight})
    glyphs, table, wide = font.getGlyphSet(), font["glyf"], font["hmtx"]
    drawn = {}
    for new, old in (("A", "V"), ("N", "U")):
        advance = wide[old][0]; box = BoundsPen(glyphs); glyphs[old].draw(box); top = box.bounds[3]
        shape = DecomposingRecordingPen(glyphs); glyphs[old].draw(shape); pen = TTGlyphPen(None)
        shape.replay(TransformPen(pen, (-1, 0, 0, -1, advance, top))); drawn[new] = (pen.glyph(), advance)
    for name, (glyph, advance) in drawn.items(): table[name] = glyph; glyph.recalcBounds(table); wide[name] = (advance, glyph.xMin)
    # Capitals only: small letters show the large ones. Kerning was made for the old shapes, and the wide spacing does not need it.
    for sub in font["cmap"].tables:
        for code, name in list(sub.cmap.items()):
            up = chr(code).upper()
            if len(up) == 1 and ord(up) in sub.cmap: sub.cmap[code] = sub.cmap[ord(up)]
    for t in ("GPOS", "GSUB", "GDEF"):
        if t in font: del font[t]
    for name in font.getGlyphOrder():
        a, left = wide[name]
        if a > 0: wide[name] = (a + tracking, left + tracking // 2); g = table[name]; g.expand(table); shift(g, tracking // 2, table)
    rename(font, "Aureate", style); save(font, f"aureate-{weight}.woff2")


def shift(glyph, by, table):
    if glyph.numberOfContours == 0: return
    if glyph.isComposite(): glyph.recalcBounds(table); return    # its parts have been moved already
    glyph.coordinates.translate((by, 0)); glyph.recalcBounds(table)


def archivo(width, weight, name):
    font = instancer.instantiateVariableFont(TTFont(src / "@fontsource-variable/archivo/files/archivo-latin-standard-normal.woff2"), {"wdth": width, "wght": weight})
    rename(font, "Archivo" if width > 80 else "Archivo Condensed", str(weight)); save(font, name)


out.mkdir(parents=True, exist_ok=True)
aureate(600, "SemiBold"); aureate(700, "Bold")
for weight in (400, 500, 600, 700): archivo(93, weight, f"archivo-{weight}.woff2")
for weight in (500, 600, 700): archivo(76, weight, f"archivo-condensed-{weight}.woff2")
for style in ("normal", "italic"): shutil.copy(src / f"@fontsource/libre-baskerville/files/libre-baskerville-latin-400-{style}.woff2", out / f"baskerville-400{'-italic' if style == 'italic' else ''}.woff2")
for name, package in (("Aureate-from-Montserrat", "@fontsource-variable/montserrat"), ("Archivo", "@fontsource-variable/archivo"), ("LibreBaskerville", "@fontsource/libre-baskerville")): shutil.copy(src / package / "LICENSE", out / f"LICENSE-{name}.txt")
