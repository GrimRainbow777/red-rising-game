"""Lays small prints of all place pictures side by side on one sheet, assets/footage/contact.webp, for the lists of provinces.
Run it from the folder of the game after a place picture has changed: python3 tools/footage/contact.py"""
from PIL import Image, ImageFilter
import glob, re
W, H, ACROSS = 104, 56, 8
places = {int(re.search(r"place_(\d+)", f)[1]): f for f in glob.glob("assets/footage/place_*.webp")}
sheet = Image.new("RGB", (W * ACROSS, H * -(-(max(places) + 1) // ACROSS)))
for i, f in places.items():
    im = Image.open(f).convert("RGB"); w, h = im.size; high = w * H / W * .82; wide = w * .82; top = h * .40 - high / 2
    sheet.paste(im.crop((round((w - wide) / 2), round(top), round((w + wide) / 2), round(top + high))).resize((W, H), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 60, 1)), (i % ACROSS * W, i // ACROSS * H))
sheet.save("assets/footage/contact.webp", quality=92, method=6)
