"""Brings finished pictures into the game: python3 install.py [FROM=/tmp/v6_heads/final] ; then `godot --headless --path . --import` and commit assets/people.

Copies what is new or different and writes the import settings beside it: lossy, with mipmaps, never larger than 768 pixels."""
import filecmp, os, shutil, sys
SET = """[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://assets/people/{n}"

[params]

compress/mode=1
compress/high_quality=false
compress/lossy_quality=0.86
mipmaps/generate=true
mipmaps/limit=-1
process/fix_alpha_border=true
process/size_limit=768
detect_3d/compress_to=0
"""
def main(src="/tmp/v6_heads/final"):
    to = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../assets/people"); os.makedirs(to, exist_ok=True); k = 0
    for n in sorted(os.listdir(src)):
        if not n.endswith(".webp"): continue
        a, b = f"{src}/{n}", f"{to}/{n}"
        if not os.path.exists(b) or not filecmp.cmp(a, b, shallow=False): shutil.copyfile(a, b); k += 1
        if not os.path.exists(b + ".import"): open(b + ".import", "w").write(SET.format(n=n))
    print(k, "new pictures,", len([n for n in os.listdir(to) if n.endswith(".webp")]), "in all")
if __name__ == "__main__": main(*sys.argv[1:])
