"""Cuts the station part sprites out of the generated sprite sheets.

Usage:  python make-station-parts.py      (needs Pillow, numpy, scipy)
Reads   stations/raw/<building>.png   generated sheets: parts on a flat #FF00FF background
Writes  stations/<building>/<symbol>_f<slot>.png, one per part, at 1 px per kanim unit and the
        exact canvas size of the vanilla frame it replaces (see parts-spec.md).

Parts are picked by the connected-component labels the sheet produces (listed with --list).
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "stations", "raw")
MARGIN = 2

# building -> [(symbol, slot, canvas w, canvas h, labels of the sheet components that form the part)]
PARTS = {
    "radbolt": [
        ("body", 0, 651, 650, [3]),
        ("hinge", 0, 77, 300, [1]),
        ("input_frame", 0, 228, 246, [2]),
        ("input_cross", 0, 202, 202, [4]),
        ("input_center", 0, 113, 114, [5]),
        ("spout", 0, 201, 263, [6]),
        ("pump_casing", 0, 199, 99, [10]),
        ("pump_backing", 0, 192, 162, [7]),
        ("meter_bracket", 0, 92, 124, [9]),
        ("meter_bracket", 1, 92, 124, [8]),
    ],
    "refuel": [
        ("u0h_body", 0, 262, 174, [2]),
        ("u0h_bodyback", 0, 198, 171, [3]),
        ("u2h_meter_tank", 0, 174, 268, [1, 5, 6]),
        ("tankbg", 0, 157, 198, [4]),
        ("u1h_exhaust", 0, 144, 146, [8]),
        ("u1h_exhaust", 1, 216, 117, [10]),
        ("u2h_tubing", 0, 115, 151, [9]),
        ("u0h_leg", 0, 49, 47, [12]),
        ("u0h_leg", 1, 51, 38, [13]),
        ("u0h_leg", 2, 53, 47, [11]),
    ],
    "powerbank": [
        ("body", 15, 474, 484, [1]),
        ("glass_dome_fg", 0, 259, 273, [2, 3, 4, 11]),
        ("electrobank_l", 0, 96, 155, [13]),
    ],
}


def load(building):
    rgb = np.asarray(Image.open(os.path.join(RAW, building + ".png")).convert("RGB")).astype(float)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    labels, _ = ndimage.label(~((r > 200) & (b > 200) & (g < 80)))
    return rgb, labels


def key(rgb):
    """Alpha from how magenta a pixel is, then un-mix the magenta from the semi-transparent edge."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    m = np.minimum(r, b) - g
    alpha = 1.0 - np.clip((m - 60.0) / 110.0, 0.0, 1.0)
    magenta = np.array([255.0, 0.0, 255.0])
    a = np.maximum(alpha, 1e-3)[..., None]
    col = (rgb - (1.0 - alpha)[..., None] * magenta) / a
    out = np.dstack([np.clip(col, 0, 255), alpha * 255.0])
    out[alpha <= 0.0] = 0.0
    return out


def cut(rgb, labels, wanted):
    mask = np.isin(labels, wanted)
    ys, xs = np.nonzero(mask)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    crop = key(rgb[y0:y1, x0:x1])
    other = (labels[y0:y1, x0:x1] > 0) & ~mask[y0:y1, x0:x1]
    crop[other] = 0.0
    return Image.fromarray(crop.astype(np.uint8), "RGBA")


def fit(part, w, h):
    inner = part.resize((w - 2 * MARGIN, h - 2 * MARGIN), Image.LANCZOS)
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(inner, (MARGIN, MARGIN))
    return canvas


def main():
    if "--list" in sys.argv:
        for building in PARTS:
            _, labels = load(building)
            for i, s in enumerate(ndimage.find_objects(labels)):
                if s is not None and (labels[s] == i + 1).sum() >= 500:
                    print(building, i + 1, "x", s[1].start, "y", s[0].start, "w", s[1].stop - s[1].start, "h", s[0].stop - s[0].start)
        return
    for building, parts in PARTS.items():
        rgb, labels = load(building)
        out = os.path.join(HERE, "stations", building)
        os.makedirs(out, exist_ok=True)
        for symbol, slot, w, h, wanted in parts:
            fit(cut(rgb, labels, wanted), w, h).save(os.path.join(out, "%s_f%d.png" % (symbol, slot)), optimize=True)
        print(building, len(parts), "parts")


if __name__ == "__main__":
    main()
