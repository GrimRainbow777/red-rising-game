#!/usr/bin/env python3
"""Run this after the pictures in assets/worlds change, then let Godot import the project.

It does two things:
1. makes a 1024 pixel wide copy of every planet for the Solar System view (assets/worlds/small),
2. writes a .import file next to every picture that has none, so that Godot filters and compresses it the right way.
   With --force the import files are written again even when they exist.
"""
import pathlib, sys
import numpy as np
from PIL import Image, ImageFilter

root = pathlib.Path(__file__).resolve().parent.parent
worlds = root / "assets" / "worlds"
force = "--force" in sys.argv

SURFACES = ["mars", "luna", "earth", "venus", "mercury", "ceres", "jupiter", "saturn", "uranus", "neptune"]

# mode: 0 lossless, 2 compressed in video memory
TEXTURE = """[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://{path}"

[params]

compress/mode={mode}
compress/high_quality={hq}
compress/lossy_quality=0.7
compress/hdr_compression=1
compress/normal_map={normal}
compress/channel_pack=0
mipmaps/generate={mips}
mipmaps/limit=-1
roughness/mode=0
roughness/src_normal=""
process/fix_alpha_border=false
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=0
"""
# Province numbers must stay exact. They are kept as a plain image, used both for picking and for the map.
IMAGE = """[remap]

importer="image"
type="Image"

[deps]

source_file="res://{path}"

[params]

"""


def settings(name: str, path: str) -> str:
    stem = name.rsplit(".", 1)[0]
    if stem.endswith("_ids"):
        return IMAGE.format(path=path)
    if stem.endswith("_normal"):
        return TEXTURE.format(path=path, mode=2, hq="false", normal=1, mips="true")
    if stem.endswith("_fields"):
        return TEXTURE.format(path=path, mode=0, hq="false", normal=2, mips="false")
    if stem.endswith("_rings"):
        return TEXTURE.format(path=path, mode=0, hq="false", normal=2, mips="true")
    return TEXTURE.format(path=path, mode=2, hq="true", normal=2, mips="true")


def main():
    small = worlds / "small"
    small.mkdir(exist_ok=True)
    for w in SURFACES:
        big = worlds / f"{w}_albedo.webp"
        out = small / f"{w}.webp"
        if big.exists() and (not out.exists() or out.stat().st_mtime < big.stat().st_mtime):
            picture = Image.open(big).convert("RGB").resize((1024, 512), Image.LANCZOS)
            if w == "luna":
                # From far away the city moon is a ball of amber light, so its lamps are part of the small picture.
                glow = Image.open(worlds / "luna_fields.png").convert("RGBA").getchannel("A").resize((1024, 512), Image.BOX); soft = lambda r: np.asarray(glow.filter(ImageFilter.GaussianBlur(r)), np.float32)[..., None] / 255
                shine = np.clip(.9 * soft(1) + 1.1 * soft(14), 0, 1); c = np.asarray(picture, np.float32) / 255; sea = (c[..., 2:] > c[..., :1] * 1.6).astype(np.float32); shine = shine * (1 - .85 * sea)
                picture = Image.fromarray((np.clip(c * (1 - .65 * shine) + np.array([1, .63, .28]) * shine * .85, 0, 1) * 255).astype(np.uint8))
            picture.save(out, quality=92, method=6)
            print("made", out.relative_to(root))
    for f in sorted(worlds.rglob("*")):
        if f.suffix not in (".webp", ".png"):
            continue
        target = f.with_name(f.name + ".import")
        if target.exists() and not force:
            continue
        target.write_text(settings(f.name, f.relative_to(root).as_posix()))
        print("wrote", target.relative_to(root))


if __name__ == "__main__":
    main()
