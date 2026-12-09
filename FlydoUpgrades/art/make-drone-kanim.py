"""Builds the Flydo animation flydoupgrades_drone_kanim: the vanilla Flydo rig and motion with our own parts.

Usage:  python make-drone-kanim.py <swoopy_bot_anim.bytes> [out_dir]     (needs Pillow, numpy, scipy)
        <swoopy_bot_anim.bytes> is the game's Flydo anim, extracted from the game files.
Reads   drone/raw.png        generated sheet: the 16 body parts below on a flat #FF00FF background
        drone/ui.png         icon, composed from the finished parts
        drone-frames.json    frame numbers, durations, pivots and sizes of the game's Flydo build
Writes  <out_dir>/flydoupgrades_drone_0.png, _build.bytes, and _anim.bytes (the game's Flydo anim, unchanged)
Default out_dir: ../anim/assets/flydoupgrades_drone relative to this file.

The game's Flydo only ships with the Bionic Booster Pack, so the mod carries its own copy with a light,
tint-friendly skin. Every build frame keeps the game's pivot and size so the vanilla motion places our
parts where the vanilla parts were. Eyes, face mask and effects are drawn here.
Binary layout follows kanimal-SE (https://github.com/skairunner/kanimal-SE); names are SDBM hashes of the
lowercased string.
"""
import json
import math
import os
import shutil
import struct
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
NAME = "flydoupgrades_drone"
S = 0.5  # texture px per kanim unit
PAD = 2
MARGIN = 2
FRAMES = json.load(open(os.path.join(HERE, "drone-frames.json")))

# Parts of drone/raw.png in reading order.
PARTS = ["body", "body_screen", "screen_full", "screen_low", "screen_dead", "middle",
         "bottom", "bottom_carry", "bottom_side", "ear", "drawerside", "ring",
         "propellerbase", "blade", "blade_tilted", "propeller_spin"]

# symbol -> part per frame slot; None means drawn by draw_symbol, "" means transparent.
SKIN = {
    "top": ["body", "screen_full", "screen_dead", "body_screen"],
    "meter_target": ["body", "screen_full", "screen_low", "screen_dead"],
    "meter_fill": ["screen_full", "screen_low", "screen_dead"],
    "battery_full": ["screen_full"], "battery_low": ["screen_low"], "battery_dead": ["screen_dead"],
    "middle": ["middle"],
    "bottom": ["bottom"] + ["bottom_side"] * 5,
    "bottom_carry": ["bottom_carry"] + ["bottom_side"] * 5,
    "ears": ["ear"] * 4,
    "drawerside": ["drawerside"] * 2,
    "ring": ["ring"],
    "propellerbase": ["propellerbase"],
    "blade": ["blade", "blade_tilted"],
    "propeller_spin": ["propeller_spin"] * 4,
    "eyes": [None] * 7, "mask": [None], "elec3": [None] * 10, "explosion2": [None] * 13, "hit_fx": [None] * 4,
    "snapto_chest": [""], "snapto_pivot": [""], "snapto_thing": [""],
    "ui": ["ui"],
}

# Soft effects keep their quad size but are stored at half the texture density.
SOFT = {"explosion2", "hit_fx"}

GLOW, FACE, DIM = (255, 255, 255), (22, 24, 30), (120, 124, 134)


def sdbm(s):
    h = 0
    for c in s.lower().encode():
        h = (c + (h << 6) + (h << 16) - h) & 0xFFFFFFFF
    return h - (1 << 32) if h >> 31 else h


def wstr(s):
    b = s.encode()
    return struct.pack("<i", len(b)) + b


# ------------------------------------------------------------------ parts from the sheet
def key(rgb):
    """Alpha from how magenta a pixel is, then un-mix the magenta from the semi-transparent edge."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    alpha = 1.0 - np.clip((np.minimum(r, b) - g - 60.0) / 110.0, 0.0, 1.0)
    a = np.maximum(alpha, 1e-3)[..., None]
    col = (rgb - (1.0 - alpha)[..., None] * np.array([255.0, 0.0, 255.0])) / a
    out = np.dstack([np.clip(col, 0, 255), alpha * 255.0])
    out[alpha <= 0.0] = 0.0
    return out


def cut_parts():
    rgb = np.asarray(Image.open(os.path.join(HERE, "drone", "raw.png")).convert("RGB")).astype(float)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    solid = ~((np.minimum(r, b) - g > 60) & (r > 150) & (b > 150))
    joined, _ = ndimage.label(ndimage.binary_dilation(solid, iterations=3))
    comps = [(s, (joined == i + 1)) for i, s in enumerate(ndimage.find_objects(joined))
             if ((joined[s] == i + 1) & solid[s]).sum() >= 300]
    comps.sort(key=lambda c: c[0][0].start)
    rows = []
    for c in comps:
        cy = (c[0][0].start + c[0][0].stop) / 2
        if rows and rows[-1][0][0][0].start <= cy <= rows[-1][0][0][0].stop:
            rows[-1].append(c)
        else:
            rows.append([c])
    comps = [c for row in rows for c in sorted(row, key=lambda c: c[0][1].start)]
    if len(comps) != len(PARTS):
        raise SystemExit("drone/raw.png has %d parts, expected %d" % (len(comps), len(PARTS)))
    parts = {}
    for name, (s, mask) in zip(PARTS, comps):
        crop = key(rgb[s])
        crop[~mask[s]] = 0.0
        parts[name] = Image.fromarray(crop.astype(np.uint8), "RGBA")
    parts["ui"] = Image.open(os.path.join(HERE, "drone", "ui.png")).convert("RGBA")
    return parts


def fit(part, w, h):
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(part.resize((max(1, w - 2 * MARGIN), max(1, h - 2 * MARGIN)), Image.LANCZOS), (MARGIN, MARGIN))
    return canvas


# ------------------------------------------------------------------ drawn symbols
def draw_symbol(name, i, w, h, d):
    if name == "mask":
        d.ellipse((4, 4, w - 4, h - 4), fill=FACE)
    elif name == "eyes":
        cx, cy, rx = w / 2, h / 2, w * 0.13
        for sgn in (-1, 1):
            x = cx + sgn * w * 0.24
            if i in (0, 3, 6):  # open; 3 and 6 are the tall versions
                ry = h * (0.42 if i else 0.36)
                d.ellipse((x - rx, cy - ry, x + rx, cy + ry), fill=GLOW)
            elif i == 1:  # half closed
                d.ellipse((x - rx, cy - h * 0.1, x + rx, cy + h * 0.38), fill=GLOW)
            elif i == 2:  # closed
                d.line((x - rx, cy, x + rx, cy), fill=GLOW, width=max(3, h // 6))
            elif i == 4:  # happy squint
                d.arc((x - rx, cy - h * 0.2, x + rx, cy + h * 0.5), 200, 340, fill=GLOW, width=max(3, h // 6))
            else:  # dim, unpowered
                d.ellipse((x - rx, cy - h * 0.3, x + rx, cy + h * 0.3), fill=DIM)
    elif name == "elec3":
        cy = h // 2
        pts = [(4 + (w - 8) * k / 6, cy + ((-1) ** k) * (h // 2 - 4) * (0.4 + 0.15 * ((i * 3 + k) % 4))) for k in range(7)]
        d.line(pts, fill=(255, 250, 190), width=4)
        d.line(pts, fill=(255, 255, 255), width=1)
    elif name == "explosion2":
        t = i / 12.0
        a = int(230 * (1 - t))
        for k, (ox, oy, r) in enumerate([(0, 0, .5), (-.28, .12, .33), (.3, -.1, .3), (.05, -.3, .26), (-.1, .3, .28)]):
            R = r * min(w, h) * (0.3 + 0.45 * math.sin(math.pi * min(1, t * 1.2)))
            d.ellipse((w / 2 + ox * w - R, h / 2 + oy * h - R, w / 2 + ox * w + R, h / 2 + oy * h + R),
                      fill=((255, 232, 90, a) if k == 0 else ((255, 140, 30, int(a * .9)) if k % 2 else (255, 190, 50, int(a * .9)))))
    elif name == "hit_fx":
        cx, cy, n = w / 2, h / 2, 10
        for k in range(n):
            ang = 2 * math.pi * k / n + i * 0.2
            r0, r1 = 14 + 6 * i, min(w, h) / 2 - 8 - (4 - i) * 3
            d.line((cx + r0 * math.cos(ang), cy + r0 * math.sin(ang), cx + r1 * math.cos(ang), cy + r1 * math.sin(ang)),
                   fill=(255, 255, 255, 230), width=max(1, 7 - i))


# ------------------------------------------------------------------ build
def images():
    parts = cut_parts()
    out = {}
    for symbol, slots in SKIN.items():
        for i, src in enumerate(slots):
            _idx, _dur, _px, _py, w, h = FRAMES[symbol][i]
            w, h = max(1, round(w)), max(1, round(h))
            if src == "":
                continue
            if src is None:
                im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
                draw_symbol(symbol, i, w, h, ImageDraw.Draw(im, "RGBA"))
            else:
                im = fit(parts[src], w, h)
            scale = S * (0.5 if symbol in SOFT else 1.0)
            out[(symbol, i)] = im.resize((max(1, round(w * scale)), max(1, round(h * scale))), Image.LANCZOS)
    return out


def pack(imgs):
    order = sorted(imgs, key=lambda k: -imgs[k].height)
    for size in (512, 1024, 2048):
        pos, x, y, row, ok = {}, PAD + 2 + PAD, PAD, 0, True
        for k in order:
            w, h = imgs[k].size
            if x + w + PAD > size:
                x, y, row = PAD, y + row + PAD, 0
            if y + h + PAD > size:
                ok = False
                break
            pos[k] = (x, y, w, h)
            x += w + PAD
            row = max(row, h)
        if ok:
            atlas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
            for k, (x, y, _, _) in pos.items():
                atlas.paste(imgs[k], (x, y))
            return atlas, pos
    raise SystemExit("parts do not fit in 2048x2048")


def write_build(pos, tex):
    symbols = sorted(SKIN)
    total = sum(len(FRAMES[s]) for s in symbols)
    out = b"BILD" + struct.pack("<iii", 10, len(symbols), total) + wstr(NAME)
    for symbol in symbols:
        h = sdbm(symbol)
        out += struct.pack("<iiiii", h, h, 0, 0, len(FRAMES[symbol]))
        for i, (idx, dur, px, py, w, hh) in enumerate(FRAMES[symbol]):
            if (symbol, i) in pos:
                x, y, pw, ph = pos[(symbol, i)]
            else:
                px, py, w, hh = 0.0, 0.0, 1.0, 1.0
                x, y, pw, ph = PAD, PAD, 2, 2
            out += struct.pack("<iii", idx, dur, 0) + struct.pack("<8f", px, py, w, hh, x / tex, y / tex, (x + pw) / tex, (y + ph) / tex)
    out += struct.pack("<i", len(symbols))
    for symbol in symbols:
        out += struct.pack("<i", sdbm(symbol)) + wstr(symbol)
    return out


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "anim", "assets", NAME)
    os.makedirs(out, exist_ok=True)
    assert set(SKIN) == set(FRAMES), set(SKIN) ^ set(FRAMES)
    atlas, pos = pack(images())
    atlas.save(os.path.join(out, NAME + "_0.png"), optimize=True)
    open(os.path.join(out, NAME + "_build.bytes"), "wb").write(write_build(pos, atlas.width))
    shutil.copyfile(sys.argv[1], os.path.join(out, NAME + "_anim.bytes"))
    print(NAME, atlas.size, len(pos), "frames")


if __name__ == "__main__":
    main()
