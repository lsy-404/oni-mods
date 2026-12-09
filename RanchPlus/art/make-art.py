"""Turns the generated part sheets into symbol-override builds for the RanchPlus buildings.

Usage:  python make-art.py cut  [--list]   (needs Pillow, numpy, scipy)
        python make-art.py pack [out_root]  (needs Pillow)

cut   reads raw/<sheet>.png (parts on a flat #FF00FF background, see ranch_parts.py), finds the parts in
      reading order and writes parts/<build>/<symbol>_f<slot>.png at 1 px per kanim unit, stretched to the
      vanilla frame they replace (vanilla-frames.json).
pack  writes <out_root>/ranchplus_<build>/ranchplus_<build>_0.png, _build.bytes and _anim.bytes
      (default out_root: ../anim/assets). Every replaced symbol keeps the vanilla frame numbers, pivots and
      sizes, so SymbolOverrideController.AddBuildOverride drops each part where the vanilla part was;
      frames without a part are a transparent pixel. place_f0.png and ui_f0.png are composed from the
      finished parts. The anim file holds only a "ui" animation, used for the icon.
Binary layout as in FlydoUpgrades/art/make-station-kanim.py (kanimal-SE).
"""
import json
import os
import struct
import sys

from PIL import Image

from ranch_parts import BUILDS, REUSE, SHEETS

HERE = os.path.dirname(os.path.abspath(__file__))
FRAMES = json.load(open(os.path.join(HERE, "vanilla-frames.json")))
SCALE = 0.5  # texture px per kanim unit, as in the vanilla textures
PAD = 2
MARGIN = 2
MIN_AREA = 400
JOIN_PX = 6


def part_path(build, symbol, slot):
    return os.path.join(HERE, "parts", build, "%s_f%d.png" % (symbol, slot))


def vanilla(build):
    return FRAMES[BUILDS[build]]


# ---------------------------------------------------------------- cut

def components(sheet):
    import numpy as np
    from scipy import ndimage

    rgb = np.asarray(Image.open(os.path.join(HERE, "raw", sheet + ".png")).convert("RGB")).astype(float)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    solid = ~((np.minimum(r, b) - g > 60) & (r > 150) & (b > 150))
    joined, _ = ndimage.label(ndimage.binary_dilation(solid, iterations=JOIN_PX))
    found = []
    for i, s in enumerate(ndimage.find_objects(joined)):
        mask = (joined == i + 1) & solid
        if mask.sum() >= MIN_AREA:
            found.append((s, mask))
    # a highlight floating inside a glass part belongs to that part
    merged = []
    for s, mask in sorted(found, key=lambda c: -(c[0][0].stop - c[0][0].start) * (c[0][1].stop - c[0][1].start)):
        host = next((m for m in merged if m[0][0].start <= s[0].start and s[0].stop <= m[0][0].stop
                     and m[0][1].start <= s[1].start and s[1].stop <= m[0][1].stop), None)
        if host is None:
            merged.append((s, mask))
        else:
            host[1][...] |= mask
    found = merged
    # reading order: rows by vertical overlap with the row's first part, then left to right
    found.sort(key=lambda c: c[0][0].start)
    rows = []
    for c in found:
        cy = (c[0][0].start + c[0][0].stop) / 2
        if rows and rows[-1][0][0][0].start <= cy <= rows[-1][0][0][0].stop:
            rows[-1].append(c)
        else:
            rows.append([c])
    ordered = [c for row in rows for c in sorted(row, key=lambda c: c[0][1].start)]
    return rgb, ordered


def key(rgb):
    """Alpha from how magenta a pixel is, then un-mix the magenta from the semi-transparent edge."""
    import numpy as np

    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    alpha = 1.0 - np.clip((np.minimum(r, b) - g - 60.0) / 110.0, 0.0, 1.0)
    a = np.maximum(alpha, 1e-3)[..., None]
    col = (rgb - (1.0 - alpha)[..., None] * np.array([255.0, 0.0, 255.0])) / a
    out = np.dstack([np.clip(col, 0, 255), alpha * 255.0])
    out[alpha <= 0.0] = 0.0
    return out


def cut_part(rgb, comp):
    import numpy as np
    from scipy import ndimage

    s, mask = comp
    crop = key(rgb[s])
    keep = ndimage.binary_dilation(mask[s], iterations=2)
    crop[~keep] = 0.0
    return Image.fromarray(crop.astype(np.uint8), "RGBA")


def fit(part, w, h):
    w, h = max(1, round(w)), max(1, round(h))
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    inner = part.resize((max(1, w - 2 * MARGIN), max(1, h - 2 * MARGIN)), Image.LANCZOS)
    canvas.paste(inner, (MARGIN, MARGIN))
    return canvas


def cut(list_only):
    for sheet, (_palette, parts) in SHEETS.items():
        if not os.path.exists(os.path.join(HERE, "raw", sheet + ".png")):
            print(sheet, "missing raw sheet")
            continue
        rgb, comps = components(sheet)
        if list_only or len(comps) != len(parts):
            print(sheet, "found", len(comps), "parts, expected", len(parts))
            for i, (s, _m) in enumerate(comps, 1):
                print("  %2d x %4d y %4d w %4d h %4d" % (i, s[1].start, s[0].start, s[1].stop - s[1].start, s[0].stop - s[0].start))
            continue
        for (build, symbol, slot, _desc), comp in zip(parts, comps):
            _idx, _dur, _px, _py, w, h = vanilla(build)[symbol][slot]
            os.makedirs(os.path.dirname(part_path(build, symbol, slot)), exist_ok=True)
            fit(cut_part(rgb, comp), w, h).save(part_path(build, symbol, slot), optimize=True)
        print(sheet, len(parts), "parts")


# ---------------------------------------------------------------- pack

def replaced(build):
    """symbol -> {slot: part image path} for every symbol of the build that has art."""
    out = {}
    for _palette, parts in SHEETS.values():
        for b, symbol, slot, _desc in parts:
            if b == build:
                out.setdefault(symbol, {})[slot] = part_path(b, symbol, slot)
    for (b, symbol, slot), (sb, ssym, sslot) in REUSE.items():
        if b == build:
            out.setdefault(symbol, {})[slot] = part_path(sb, ssym, sslot)
    for symbol in ("place", "ui"):
        out[symbol] = {0: part_path(build, symbol, 0)}
    return out


def sdbm(s):
    h = 0
    for ch in s.lower():
        h = (ord(ch) + (h << 6) + (h << 16) - h) & 0xFFFFFFFF
    return h - (1 << 32) if h >= 1 << 31 else h


def wstr(s):
    b = s.encode()
    return struct.pack("<i", len(b)) + b


def load_images(build):
    images = {}
    frames = vanilla(build)
    for symbol, slots in replaced(build).items():
        for slot, path in slots.items():
            w, h = frames[symbol][slot][4:6]
            img = Image.open(path).convert("RGBA")
            images[(symbol, slot)] = img.resize((max(1, round(w * SCALE)), max(1, round(h * SCALE))), Image.LANCZOS)
    return images


def pack_atlas(images):
    """Shelf packing, tallest first; the first cell is a transparent 2x2 for frames without art."""
    order = sorted(images, key=lambda k: -images[k].height)
    for size in (256, 512, 1024, 2048):
        pos, x, y, row = {}, PAD + 2 + PAD, PAD, 0
        ok = True
        for k in order:
            w, h = images[k].size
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
                atlas.paste(images[k], (x, y))
            return atlas, pos
    raise SystemExit("parts do not fit in 2048x2048")


def write_build(name, build, pos, tex):
    frames = vanilla(build)
    symbols = sorted(replaced(build))
    total = sum(len(frames[s]) for s in symbols)
    out = b"BILD" + struct.pack("<iii", 10, len(symbols), total) + wstr(name)
    for symbol in symbols:
        h = sdbm(symbol)
        out += struct.pack("<iiiii", h, h, 0, 0, len(frames[symbol]))
        for slot, (idx, dur, px, py, w, hh) in enumerate(frames[symbol]):
            if (symbol, slot) in pos:
                x, y, pw, ph = pos[(symbol, slot)]
            else:
                px, py, w, hh = 0.0, 0.0, 1.0, 1.0
                x, y, pw, ph = PAD, PAD, 2, 2
            out += struct.pack("<iii", idx, dur, 0) + struct.pack("<8f", px, py, w, hh, x / tex, y / tex, (x + pw) / tex, (y + ph) / tex)
    out += struct.pack("<i", len(symbols))
    for symbol in symbols:
        out += struct.pack("<i", sdbm(symbol)) + wstr(symbol)
    return out


def write_anim(name, build):
    root, ui = sdbm(name), sdbm("ui")
    idx, _dur, px, py, w, h = vanilla(build)["ui"][0]
    element = struct.pack("<iiii", ui, idx, ui, 0) + struct.pack("<4f", 1, 1, 1, 1) + struct.pack("<6f", 1, 0, 0, 1, 0, 0) + struct.pack("<f", 0)
    bank = wstr("ui") + struct.pack("<ifi", root, 30.0, 1) + struct.pack("<4fi", px, py, w, h, 1) + element
    names = struct.pack("<i", root) + wstr(name) + struct.pack("<i", ui) + wstr("ui")
    return b"ANIM" + struct.pack("<iiii", 5, 1, 1, 1) + bank + struct.pack("<ii", 1, 2) + names


def verify(data, build, name):
    p = 4

    def i32():
        nonlocal p
        p += 4
        return struct.unpack_from("<i", data, p - 4)[0]

    def text():
        nonlocal p
        n = i32()
        p += n
        return data[p - n:p].decode()

    assert data[:4] == b"BILD" and i32() == 10
    count, _frames, got = i32(), i32(), text()
    assert got == name
    counts = {}
    for _ in range(count):
        h, _path, _c, _flags, n = i32(), i32(), i32(), i32(), i32()
        p += n * (12 + 32)
        counts[h] = n
    names = {}
    for _ in range(i32()):
        h = i32()
        names[text()] = counts[h]
    assert p == len(data)
    assert names == {s: len(vanilla(build)[s]) for s in replaced(build)}


def pack(root):
    for build in BUILDS:
        name = "ranchplus_" + build
        out = os.path.join(root, name)
        os.makedirs(out, exist_ok=True)
        atlas, pos = pack_atlas(load_images(build))
        atlas.save(os.path.join(out, name + "_0.png"), optimize=True)
        data = write_build(name, build, pos, atlas.width)
        open(os.path.join(out, name + "_build.bytes"), "wb").write(data)
        open(os.path.join(out, name + "_anim.bytes"), "wb").write(write_anim(name, build))
        verify(data, build, name)
        print(name, atlas.size, len(replaced(build)), "symbols")


if __name__ == "__main__":
    if sys.argv[1:2] == ["cut"]:
        cut("--list" in sys.argv)
    elif sys.argv[1:2] == ["pack"]:
        pack(sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "anim", "assets"))
    else:
        raise SystemExit(__doc__)
