# Builds docs/badges/<Content><Yes|No>.png from the Steam store capsules: python docs/make-badges.py
import io
import json
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw

CONTENT = {
    "Base": 457140,
    "SpacedOut": 1452490,
    "Frosty": 2952300,
    "Bionic": 3302470,
    "Prehistoric": 3655420,
    "Aquatic": 4310080,
}
OUT = Path(__file__).resolve().parent / "badges"


def capsule(appid: int) -> Image.Image:
    with urllib.request.urlopen(f"https://store.steampowered.com/api/appdetails?appids={appid}&filters=basic") as r:
        url = json.load(r)[str(appid)]["data"]["capsule_image"]
    with urllib.request.urlopen(url) as r:
        return Image.open(io.BytesIO(r.read())).convert("RGBA")


def mark(image: Image.Image, yes: bool) -> Image.Image:
    out = image.copy()
    if not yes:
        out = Image.blend(out, Image.new("RGBA", out.size, (30, 30, 30, 255)), 0.55)
    draw = ImageDraw.Draw(out)
    h = out.height
    if yes:
        points = [(h * 0.18, h * 0.52), (h * 0.40, h * 0.76), (h * 0.86, h * 0.22)]
        color = (90, 220, 70, 255)
    else:
        points = None
        color = (235, 60, 50, 255)
    for width, fill in ((int(h * 0.22), (20, 20, 20, 255)), (int(h * 0.13), color)):
        if points:
            draw.line(points, fill=fill, width=width, joint="curve")
        else:
            draw.line([(h * 0.2, h * 0.2), (h * 0.8, h * 0.8)], fill=fill, width=width)
            draw.line([(h * 0.2, h * 0.8), (h * 0.8, h * 0.2)], fill=fill, width=width)
    return out


OUT.mkdir(exist_ok=True)
for name, appid in CONTENT.items():
    art = capsule(appid)
    for yes in (True, False):
        mark(art, yes).convert("RGB").save(OUT / f"{name}{'Yes' if yes else 'No'}.png", optimize=True)
