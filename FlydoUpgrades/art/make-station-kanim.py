"""Packs the station part sprites into symbol-override builds.

Usage:  python make-station-kanim.py [out_root]     (needs Pillow)
Reads   stations/<building>/<symbol>_f<slot>.png   (made by make-station-parts.py, 1 px per kanim unit)
Writes  <out_root>/flydoupgrades_<building>/flydoupgrades_<building>_0.png, _build.bytes, _anim.bytes
Default out_root: ../anim/assets relative to this file.

Every symbol is named like the vanilla symbol it replaces and lists its frames in the vanilla slot
order with the vanilla pivot and size, so SymbolOverrideControllerUtil.AddBuildOverride drops each
part exactly where the vanilla part was. Slots without art are a transparent pixel.
The anim file holds only a "ui" animation; the game reads just the build of an override.
Binary layout as in make-drone-kanim.py (kanimal-SE).
"""
import os
import struct
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SCALE = 0.5  # texture px per kanim unit, as in the vanilla textures
PAD = 2
HIDDEN = None

# building -> symbol -> slots; a slot is (pivot x, pivot y, width, height) in kanim units, or HIDDEN
CHASSIS = (-30.7, -31.71, 474, 484)
BUILDS = {
    "radbolt": {
        "body": [(-0.4, -0.01, 651, 650)],
        "hinge": [(-0.05, 0.03, 77, 300)],
        "input_frame": [(-2.37, 6.25, 228, 246)],
        "input_cross": [(0.05, -0.73, 202, 202)],
        "input_center": [(0.0, 0.0, 113, 114)],
        "spout": [(-0.03, 0.03, 201, 263)],
        "pump_casing": [(-0.06, -0.01, 199, 99)],
        "pump_backing": [(0.32, 0.38, 192, 162)],
        "meter_bracket": [(-0.01, 0.05, 92, 124), (-0.01, 0.05, 92, 124)],
        "place": [(-0.05, 0.03, 683, 673)],
        "ui": [(2.04, -114.5, 276, 247)],
    },
    "refuel": {
        "u0h_body": [(1.8, -69.85, 262, 174), HIDDEN],
        "u0h_bodyback": [(-2.02, -68.96, 198, 171)],
        "u2h_meter_tank": [(-1.22, -122.1, 174, 268)],
        "tankbg": [(0.07, 0.0, 157, 198)],
        "u1h_exhaust": [(0.0, -64.9, 144, 146), (-0.95, -35.47, 216, 117)],
        "u2h_tubing": [(33.58, -38.8, 115, 151), HIDDEN],
        "u0h_leg": [(-4.02, -14.77, 49, 47), (-2.5, -9.02, 51, 38), (0.88, -13.43, 53, 47)],
        "place": [(0.03, -181.88, 443, 380)],
        "ui": [(19.92, -106.38, 280, 254)],
    },
    "powerbank": {
        # Slot 15 is the chassis in on/off, slot 0 the same chassis in working_*; the other slots are
        # vanilla dial and wire pieces that the chassis art already contains.
        "body": [CHASSIS] + [HIDDEN] * 14 + [CHASSIS],
        "glass_dome_fg": [(88.01, -83.54, 259, 273)],
        "electrobank_l": [(0.95, 2.24, 96, 155)],
        "place": [(-15.82, -31.71, 504, 484)],
        "ui": [(-7.05, 12.96, 238, 239)],
    },
}
# Slots that reuse the art of another slot of the same symbol.
SAME_ART = {("powerbank", "body", 0): 15}


def sdbm(s):
    h = 0
    for ch in s.lower():
        h = (ord(ch) + (h << 6) + (h << 16) - h) & 0xFFFFFFFF
    return h - (1 << 32) if h >= 1 << 31 else h


def wstr(s):
    b = s.encode()
    return struct.pack("<i", len(b)) + b


def load_images(building):
    images = {}
    for symbol, slots in BUILDS[building].items():
        for i, slot in enumerate(slots):
            if slot is HIDDEN:
                continue
            src = SAME_ART.get((building, symbol, i), i)
            img = Image.open(os.path.join(HERE, "stations", building, "%s_f%d.png" % (symbol, src))).convert("RGBA")
            images[(symbol, i)] = img.resize((max(1, round(slot[2] * SCALE)), max(1, round(slot[3] * SCALE))), Image.LANCZOS)
    return images


def pack(images):
    """Shelf packing, tallest first; the first cell is a transparent 2x2 for hidden slots."""
    order = sorted(images, key=lambda k: -images[k].height)
    for size in (512, 1024, 2048):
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


def write_build(name, building, pos, tex):
    symbols = BUILDS[building]
    frames = sum(len(v) for v in symbols.values())
    out = b"BILD" + struct.pack("<iii", 10, len(symbols), frames) + wstr(name)
    for symbol in sorted(symbols):
        h = sdbm(symbol)
        slots = symbols[symbol]
        out += struct.pack("<iiiii", h, h, 0, 0, len(slots))
        for i, slot in enumerate(slots):
            if slot is HIDDEN:
                px, py, w, hh = 0.0, 0.0, 1.0, 1.0
                x, y, pw, ph = PAD, PAD, 2, 2
            else:
                px, py, w, hh = slot
                x, y, pw, ph = pos[(symbol, i)]
            out += struct.pack("<iii", i, 1, 0) + struct.pack("<8f", px, py, w, hh, x / tex, y / tex, (x + pw) / tex, (y + ph) / tex)
    out += struct.pack("<i", len(symbols))
    for symbol in sorted(symbols):
        out += struct.pack("<i", sdbm(symbol)) + wstr(symbol)
    return out


def write_anim(name, building):
    """One "ui" animation showing the icon symbol, so the file is a valid, drawable kanim."""
    root, ui = sdbm(name), sdbm("ui")
    px, py, w, h = BUILDS[building]["ui"][0]
    element = struct.pack("<iiii", ui, 0, ui, 0) + struct.pack("<4f", 1, 1, 1, 1) + struct.pack("<6f", 1, 0, 0, 1, 0, 0) + struct.pack("<f", 0)
    bank = wstr("ui") + struct.pack("<ifi", root, 30.0, 1) + struct.pack("<4fi", px, py, w, h, 1) + element
    names = struct.pack("<i", root) + wstr(name) + struct.pack("<i", ui) + wstr("ui")
    return b"ANIM" + struct.pack("<iiii", 5, 1, 1, 1) + bank + struct.pack("<ii", 1, 2) + names


def verify(build, building, name):
    p = 4

    def i32():
        nonlocal p
        p += 4
        return struct.unpack_from("<i", build, p - 4)[0]

    def text():
        nonlocal p
        n = i32()
        p += n
        return build[p - n:p].decode()

    assert build[:4] == b"BILD" and i32() == 10
    count, _frames, got_name = i32(), i32(), text()
    assert got_name == name
    counts = {}
    for _ in range(count):
        h, _path, _c, _flags, n = i32(), i32(), i32(), i32(), i32()
        p += n * (12 + 32)
        counts[h] = n
    names = {}
    for _ in range(i32()):
        h = i32()
        names[text()] = counts[h]
    assert p == len(build)
    assert names == {k: len(v) for k, v in BUILDS[building].items()}


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "anim", "assets")
    for building in BUILDS:
        name = "flydoupgrades_" + building
        out = os.path.join(root, name)
        os.makedirs(out, exist_ok=True)
        atlas, pos = pack(load_images(building))
        atlas.save(os.path.join(out, name + "_0.png"), optimize=True)
        build = write_build(name, building, pos, atlas.width)
        open(os.path.join(out, name + "_build.bytes"), "wb").write(build)
        open(os.path.join(out, name + "_anim.bytes"), "wb").write(write_anim(name, building))
        verify(build, building, name)
        print(name, atlas.size, len(BUILDS[building]), "symbols")


if __name__ == "__main__":
    main()
