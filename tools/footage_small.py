#!/usr/bin/env python3
"""Makes small copies of the footage of the HC, 384 x 216, for the small HC on the main screen and the screens in the cities.
Run it after new pictures have come into assets/footage. It only makes what is missing or older than the large picture."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parent.parent / "assets" / "footage"
small = root / "small"
small.mkdir(parents=True, exist_ok=True)
made = 0
for big in sorted(root.glob("*.webp")):
    if big.stem.endswith("_near"):
        continue
    to = small / big.name
    if to.exists() and to.stat().st_mtime >= big.stat().st_mtime:
        continue
    Image.open(big).convert("RGB").resize((384, 216), Image.LANCZOS).save(to, quality=82, method=6)
    made += 1
print(f"{made} small pictures made, {len(list(small.glob('*.webp')))} in all")
