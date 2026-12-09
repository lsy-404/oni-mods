# Builds docs/badges/<Content><Yes|No>.png from Steam store capsules and Workshop previews: python docs/make-badges.py
import io
import json
import urllib.parse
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
# Mods big enough to treat like a DLC, keyed by their Workshop item.
WORKSHOP = {
    "IndustrialRevolution": 3557584850,
}
OUT = Path(__file__).resolve().parent / "badges"
SIZE = (231, 87)


def capsule(appid: int) -> Image.Image:
    with urllib.request.urlopen(f"https://store.steampowered.com/api/appdetails?appids={appid}&filters=basic") as r:
        url = json.load(r)[str(appid)]["data"]["capsule_image"]
    with urllib.request.urlopen(url) as r:
        return Image.open(io.BytesIO(r.read())).convert("RGBA")


def workshop_preview(item: int) -> Image.Image:
    data = urllib.parse.urlencode({"itemcount": 1, "publishedfileids[0]": item}).encode()
    with urllib.request.urlopen("https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/", data) as r:
        url = json.load(r)["response"]["publishedfiledetails"][0]["preview_url"]
    with urllib.request.urlopen(url) as r:
        art = Image.open(io.BytesIO(r.read())).convert("RGBA")
    # Center-crop to the capsule aspect so it sits in a row with the DLC badges.
    w, h = art.size
    target = SIZE[0] / SIZE[1]
    if w / h > target:
        cw = int(h * target)
        art = art.crop(((w - cw) // 2, 0, (w - cw) // 2 + cw, h))
    else:
        ch = int(w / target)
        art = art.crop((0, (h - ch) // 2, w, (h - ch) // 2 + ch))
    return art.resize(SIZE, Image.LANCZOS)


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
sources = {name: (lambda appid=appid: capsule(appid)) for name, appid in CONTENT.items()}
sources.update({name: (lambda item=item: workshop_preview(item)) for name, item in WORKSHOP.items()})
for name, load in sources.items():
    art = load()
    for yes in (True, False):
        mark(art, yes).convert("RGB").save(OUT / f"{name}{'Yes' if yes else 'No'}.png", optimize=True)
