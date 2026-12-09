# Writes workshop/preview.jpg from the Bionic Booster Pack store art: python art/compose-cover.py
import io
import json
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SIZE = 640


def store_art(appid: int) -> Image.Image:
    with urllib.request.urlopen(f"https://store.steampowered.com/api/appdetails?appids={appid}&filters=basic") as r:
        url = json.load(r)[str(appid)]["data"]["header_image"]
    with urllib.request.urlopen(url) as r:
        return Image.open(io.BytesIO(r.read())).convert("RGB")


def font(size: int) -> ImageFont.FreeTypeFont:
    for name in ("msyhbd.ttc", "msyh.ttc", "arialbd.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


art = store_art(3302470)
scale = SIZE / art.height
bg = art.resize((int(art.width * scale), SIZE), Image.LANCZOS)
left = (bg.width - SIZE) // 2
bg = bg.crop((left, 0, left + SIZE, SIZE)).filter(ImageFilter.GaussianBlur(3))
shade = Image.new("RGB", bg.size, (20, 16, 40))
cover = Image.blend(bg, shade, 0.45)

draw = ImageDraw.Draw(cover)
colors = [(80, 170, 255), (255, 170, 60), (120, 230, 120)]
for i, color in enumerate(colors):
    x = 120 + i * 200
    draw.ellipse((x - 70, 250, x + 70, 390), outline=color, width=10)
    draw.polygon([(x - 35, 300), (x + 35, 300), (x, 350)], fill=color)

def centered(text: str, y: int, size: int):
    f = font(size)
    w = draw.textlength(text, font=f)
    draw.text(((SIZE - w) / 2, y), text, font=f, fill=(255, 255, 255), stroke_width=4, stroke_fill=(10, 10, 20))

centered("Flydo Upgrades", 70, 74)
centered("飞寻机升级", 160, 64)
centered("Waterproof · Heavy · Fast · Loading Station", 450, 26)
cover.save(ROOT / "workshop" / "preview.jpg", quality=90)
