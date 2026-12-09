# Builds workshop/preview.jpg from the generated art: python art/compose-cover.py
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
root = Path(__file__).resolve().parent.parent
src, out = root / "art" / "cover-art.png", root / "workshop" / "preview.jpg"
im = Image.open(src).convert("RGBA")
W, H = im.size
# Darken the top band so the title stays readable over the art.
shade = Image.new("RGBA", (W, H), (0, 0, 0, 0))
d = ImageDraw.Draw(shade)
for y in range(0, 380):
    d.line([(0, y), (W, y)], fill=(8, 20, 18, int(200 * (1 - y / 380) ** 1.3)))
im = Image.alpha_composite(im, shade)
zh = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 150)
en = ImageFont.truetype("C:/Windows/Fonts/seguibl.ttf", 76)
def centered(text, font, y, fill):
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    w = ld.textlength(text, font=font)
    x = (W - w) / 2
    ld.text((x, y), text, font=font, fill=(0, 0, 0, 255), stroke_width=10, stroke_fill=(10, 24, 20, 255))
    glow = layer.filter(ImageFilter.GaussianBlur(10))
    base = Image.alpha_composite(glow, layer)
    ImageDraw.Draw(base).text((x, y), text, font=font, fill=fill)
    return base
im = Image.alpha_composite(im, centered("养殖革命", zh, 40, (250, 238, 190, 255)))
im = Image.alpha_composite(im, centered("Ranching Revolution", en, 225, (150, 225, 130, 255)))
# Steam rejects preview images over 1 MB.
im.convert("RGB").save(out, quality=90, optimize=True, progressive=True)
