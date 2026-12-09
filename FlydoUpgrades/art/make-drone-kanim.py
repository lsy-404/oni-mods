"""Generates the original Flydo replacement animation flydoupgrades_drone_kanim.

Usage:  python make-drone-kanim.py [out_dir]     (needs Pillow)
Writes  <out_dir>/flydoupgrades_drone_0.png, _build.bytes, _anim.bytes and re-reads them to verify.
Default out_dir: ../anim/assets/flydoupgrades_drone relative to this file.

Binary layout follows kanimal-SE (BuildReader/AnimReader, https://github.com/skairunner/kanimal-SE),
validated against the game's own swoopy_bot_kanim files; names are hashed with SDBM over the lowercased string.
Anim space is y-down, 200 units = 1 cell (KBatchedAnimController.animScale = 0.005).
"""
import math
import os
import struct
import sys

from PIL import Image, ImageDraw

NAME = "flydoupgrades_drone"
RATE = 30.0
TEX = 1024
S = 0.5  # texture pixels per logical unit
HUB = (0.0, -60.0)

# symbol -> (frame count, logical size of each frame)
SYMBOLS = {
    "battery_dead": [(120, 68)], "battery_full": [(120, 68)], "battery_low": [(120, 68)],
    "blade": [(115, 39), (201, 65)],
    "bottom": [(193, 73)] * 6, "bottom_carry": [(213, 80)] * 6,
    "drawerside": [(61, 77), (62, 76)],
    "ears": [(80, 44), (80, 44), (60, 40), (60, 40)],
    "elec3": [(54 + 11 * i, 27 + 2 * i) for i in range(10)],
    "explosion2": [(150 + 18 * i if i < 7 else 150 + 18 * (12 - i), 170 + 20 * i if i < 7 else 170 + 20 * (12 - i)) for i in range(13)],
    "eyes": [(72, 38)] * 7,
    "hit_fx": [(180, 140), (230, 180), (260, 200), (200, 150)],
    "mask": [(129, 63)],
    "meter_fill": [(120, 68)] * 3,
    "meter_target": [(8, 4), (120, 68), (120, 68), (120, 68)],
    "middle": [(217, 108)],
    "propeller_spin": [(224, 52), (214, 54), (200, 40), (224, 46)],
    "propellerbase": [(62, 71)],
    "ring": [(202, 43)],
    "snapto_chest": [(140, 141)], "snapto_pivot": [(65, 65)], "snapto_thing": [(140, 141)],
    "top": [(234, 105), (120, 68), (234, 105), (234, 105)],
    "ui": [(281, 254)],
}
BANKS = {  # name -> frame count, as in swoopy_bot_kanim
    "idle_loop": 60, "hover_hover_1_0_pre": 4, "hover_hover_1_0_loop": 20, "hover_hover_1_0_pst": 4,
    "power_down_pre": 6, "power_down_loop": 16, "power_down_pst": 37, "dead_battery": 12, "in_storage": 12,
    "pickup_pre": 11, "pickup_loop": 25, "pickup_pst": 16, "deposit": 36, "battery_change_fly": 32,
    "battery_change_dead": 32, "power_up": 33, "meter_full": 7, "meter_low_battery": 12, "meter_dead": 8,
    "ui": 6, "drown_pre": 11, "drown_loop": 28, "idle_dead": 66, "hit": 12, "build_pre": 20,
    "build_loop": 36, "build_pst": 15,
}

WHITE, LIGHT, MID, DARK, LINE, FACE = (246, 247, 249), (224, 226, 230), (190, 194, 201), (140, 145, 154), (18, 20, 26), (52, 56, 64)
GLOW = (255, 255, 255)


def sdbm(s):
    h = 0
    for c in s.lower().encode():
        h = (c + (h << 6) + (h << 16) - h) & 0xFFFFFFFF
    return h - (1 << 32) if h >> 31 else h


# ------------------------------------------------------------------ sprites
def pad(d, w, h, state):
    d.rounded_rectangle((6, 6, w - 6, h - 6), 14, fill=FACE, outline=LINE, width=6)
    col, bars = {"full": ((90, 220, 120), 4), "low": ((240, 180, 50), 1), "dead": ((220, 70, 60), 0), "idle": (MID, 3)}[state]
    for i in range(4):
        x = 18 + i * 24
        d.rounded_rectangle((x, 20, x + 18, h - 20), 4, fill=col if i < bars else (86, 90, 98))
    if state == "dead":
        d.line((30, 20, w - 30, h - 20), fill=col, width=6)
        d.line((30, h - 20, w - 30, 20), fill=col, width=6)


def draw_symbol(name, i, w, h, d):
    inner = (4, 4, w - 4, h - 4)
    if name.startswith("battery_"):
        pad(d, w, h, name[8:])
    elif name == "meter_fill":
        pad(d, w, h, ("full", "low", "dead")[i])
    elif name == "meter_target":
        if i:
            pad(d, w, h, "idle")
    elif name == "top":
        if i == 1:
            pad(d, w, h, "idle")
            return
        d.ellipse((4, 4, w - 4, 2 * h - 10), fill=(LIGHT, 0, MID, LIGHT)[i], outline=LINE, width=6)
        d.rectangle((6, h - 22, w - 6, h - 5), fill=MID, outline=LINE, width=5)
        d.arc((26, 16, w - 26, 2 * h - 60), 200, 300, fill=WHITE, width=7)
        d.line((w // 2, 8, w // 2, h - 22), fill=DARK, width=2)
        for x in (60, w - 60):
            d.line((x, h - 22, x, h - 8), fill=LINE, width=5)
    elif name == "middle":
        d.rounded_rectangle(inner, 34, fill=LIGHT, outline=LINE, width=6)
        d.rounded_rectangle((10, h - 40, w - 10, h - 6), 20, fill=MID)
        d.line((18, h // 2, w - 18, h // 2), fill=DARK, width=2)
        for x in (24, w - 24):
            d.ellipse((x - 5, 16, x + 5, 26), fill=DARK)
    elif name == "mask":
        d.rounded_rectangle(inner, 26, fill=FACE, outline=LINE, width=6)
        d.arc((16, 10, w - 16, h - 10), 200, 250, fill=(120, 126, 138), width=4)
    elif name == "eyes":
        cx, cy = w // 2, h // 2
        for sgn in (-1, 1):
            x = cx + sgn * 20
            if i == 0:
                d.ellipse((x - 11, cy - 13, x + 11, cy + 13), fill=GLOW)
            elif i == 1:
                d.ellipse((x - 11, cy - 7, x + 11, cy + 13), fill=GLOW)
            elif i == 2:
                d.line((x - 11, cy + 3, x + 11, cy + 3), fill=GLOW, width=5)
            elif i == 3:
                d.arc((x - 11, cy - 6, x + 11, cy + 14), 200, 340, fill=GLOW, width=5)
            elif i == 4:
                d.ellipse((x - 9, cy - 9, x + 9, cy + 9), fill=GLOW)
                d.ellipse((x - 3, cy - 3, x + 3, cy + 3), fill=FACE)
            elif i == 5:
                d.line((x - 9, cy - 9, x + 9, cy + 9), fill=GLOW, width=5)
                d.line((x - 9, cy + 9, x + 9, cy - 9), fill=GLOW, width=5)
            else:
                d.ellipse((x - 7, cy - 4, x + 7, cy + 4), fill=(110, 116, 128))
    elif name == "ears":
        left = i % 2 == 0
        pts = [(w - 6, h // 2), (10, 8), (10, h - 8)] if left else [(6, h // 2), (w - 10, 8), (w - 10, h - 8)]
        d.polygon(pts, fill=LIGHT)
        d.line(pts + [pts[0]], fill=LINE, width=6)
    elif name in ("bottom", "bottom_carry"):
        carry = name == "bottom_carry"
        g = i / 5.0
        d.rounded_rectangle((w // 2 - 70, 6, w // 2 + 70, h - 24), 22, fill=MID, outline=LINE, width=6)
        d.rectangle((w // 2 - 46, h - 26, w // 2 + 46, h - 8), fill=DARK, outline=LINE, width=5)
        for sgn in (-1, 1):  # gripper claws swing outward with i; carry claws curl inward
            x0 = w // 2 + sgn * 70
            x1 = x0 + sgn * (6 + 18 * g) * (-1 if carry else 1)
            d.line((x0, 22, x1, h - 10), fill=LINE, width=16)
            d.line((x0, 22, x1, h - 10), fill=LIGHT, width=8)
    elif name == "ring":
        d.ellipse((6, 8, w - 6, h - 8), outline=(235, 244, 255, 190), width=7)
        d.ellipse((24, 14, w - 24, h - 14), outline=(255, 255, 255, 110), width=4)
    elif name == "propellerbase":
        d.polygon([(14, h - 6), (w - 14, h - 6), (w - 24, 18), (24, 18)], fill=MID)
        d.line([(14, h - 6), (w - 14, h - 6), (w - 24, 18), (24, 18), (14, h - 6)], fill=LINE, width=6)
        d.ellipse((w // 2 - 14, 4, w // 2 + 14, 32), fill=DARK, outline=LINE, width=5)
    elif name == "propeller_spin":
        alpha = (150, 110, 190, 90)[i]
        d.ellipse((6, h // 2 - 6 - i, w - 6, h // 2 + 6 + i), fill=(150, 156, 166, alpha))
        d.ellipse((w // 2 - 70, h // 2 - 5, w // 2 + 70, h // 2 + 5), fill=(230, 232, 238, 230))
        if i == 3:
            d.rounded_rectangle((8, h // 2 - 7, 70, h // 2 + 7), 7, fill=LIGHT, outline=LINE, width=5)
            d.rounded_rectangle((w - 70, h // 2 - 7, w - 8, h // 2 + 7), 7, fill=LIGHT, outline=LINE, width=5)
    elif name == "blade":
        d.ellipse((6, 8, w - 6, h - 8), fill=LIGHT, outline=LINE, width=6)
    elif name == "drawerside":
        d.rounded_rectangle(inner, 8, fill=MID, outline=LINE, width=6)
        d.rounded_rectangle((16, h // 2 - 8, w - 16, h // 2 + 8), 6, fill=DARK)
        if i:
            d.rectangle((8, 8, 20, h - 8), fill=FACE)
    elif name == "elec3":
        cy = h // 2
        pts = [(8 + (w - 16) * k / 6, cy + ((-1) ** k) * (h // 2 - 8) * (0.4 + 0.15 * ((i * 3 + k) % 4))) for k in range(7)]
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
                   fill=(255, 255, 255, 230), width=7 - i)
    elif name == "ui":
        d.ellipse((50, 8, w - 50, 2 * 110), fill=LIGHT, outline=LINE, width=7)  # dome
        d.rounded_rectangle((40, 108, w - 40, 214), 38, fill=LIGHT, outline=LINE, width=7)
        d.rounded_rectangle((70, 130, w - 70, 190), 28, fill=FACE, outline=LINE, width=6)
        for x in (w // 2 - 28, w // 2 + 28):
            d.ellipse((x - 11, 148, x + 11, 172), fill=GLOW)
        d.rounded_rectangle((w // 2 - 70, 212, w // 2 + 70, 246), 16, fill=MID, outline=LINE, width=6)
        d.rectangle((w // 2 - 7, 0, w // 2 + 7, 24), fill=DARK)
        d.ellipse((20, 2, w - 20, 20), fill=(170, 176, 186, 170))
        d.polygon([(10, 100), (62, 80), (62, 124)], fill=MID)
        d.line([(10, 100), (62, 80), (62, 124), (10, 100)], fill=LINE, width=5)
        d.polygon([(w - 10, 100), (w - 62, 80), (w - 62, 124)], fill=MID)
        d.line([(w - 10, 100), (w - 62, 80), (w - 62, 124), (w - 10, 100)], fill=LINE, width=5)
    # snapto_* stay transparent


def build_atlas():
    jobs = []
    for sym, frames in SYMBOLS.items():
        for i, (w, h) in enumerate(frames):
            im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
            draw_symbol(sym, i, w, h, ImageDraw.Draw(im, "RGBA"))
            tw, th = max(2, round(w * S)), max(2, round(h * S))
            jobs.append((sym, i, w, h, im.resize((tw, th), Image.LANCZOS)))
    jobs.sort(key=lambda j: -j[4].height)
    atlas, x, y, row, pos = Image.new("RGBA", (TEX, TEX), (0, 0, 0, 0)), 2, 2, 0, {}
    for sym, i, w, h, im in jobs:
        if x + im.width + 2 > TEX:
            x, y, row = 2, y + row + 2, 0
        assert y + im.height + 2 <= TEX, "atlas overflow"
        atlas.paste(im, (x, y))
        pos[(sym, i)] = (x, y, im.width, im.height)
        x += im.width + 2
        row = max(row, im.height)
    return atlas, pos


# ------------------------------------------------------------------ poses
def P(**kw):
    p = dict(dx=0, dy=0, rot=0, sx=1, sy=1, topdy=0, prop=0, eyes=0, grip=0, ring=1, fold=0, earrot=0,
             drawer=0.0, elec=0, hit=-1, expl=-1)
    p.update(kw)
    return p


def blend(a, b, t):
    t = max(0.0, min(1.0, t))
    return {k: (a[k] * (1 - t) + b[k] * t if isinstance(a[k], float) or isinstance(b[k], float) or k in ("dx", "dy", "rot", "sx", "sy", "topdy", "earrot")
               else (a[k] if t < 0.5 else b[k])) for k in a}


def ease(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def hover(f, n, **kw):
    t = 2 * math.pi * f / n
    blink = 2 if int(n * .66) <= f % n < int(n * .66) + 2 else 0
    return P(dy=-5 * math.sin(t), rot=1.5 * math.sin(t + 1), prop=f % 4, eyes=blink, earrot=4 * math.sin(2 * t), **kw)


SLUMP = P(dy=16, rot=9, topdy=14, prop=-1, eyes=6, ring=0, fold=1, earrot=0)


def sparks(p, f, on):
    p["elec"] = 1 if on else 0
    return p


def pose(bank, f):
    n = BANKS[bank]
    u = f / max(1, n - 1)
    if bank == "idle_loop":
        return hover(f, n)
    if bank == "hover_hover_1_0_pre":
        return blend(hover(0, 20), hover(0, 20, ) | dict(rot=8, dy=-4), ease(u))
    if bank == "hover_hover_1_0_loop":
        p = hover(f, n)
        p["rot"] = 8 + 1.5 * math.sin(2 * math.pi * f / n)
        return p
    if bank == "hover_hover_1_0_pst":
        return blend(hover(0, 20) | dict(rot=8, dy=-4), hover(0, 20), ease(u))
    if bank == "power_down_pre":
        p = blend(hover(f, 20), SLUMP | dict(dy=0, rot=6, topdy=0, prop=3, fold=0, ring=1, eyes=6), ease(u))
        return sparks(p, f, f in (2, 4))
    if bank == "power_down_loop":
        p = SLUMP | dict(dy=0, rot=10 * math.sin(2 * math.pi * f / n), topdy=-6, eyes=6 if f % 6 < 3 else 5, fold=0,
                         earrot=-35 + 8 * math.sin(4 * math.pi * f / n))
        return sparks(p, f, f % 5 == 1)
    if bank == "power_down_pst":
        fall = SLUMP | dict(dy=0, rot=0, topdy=-6, fold=0, earrot=-35, eyes=6)
        sq = math.sin(math.pi * max(0.0, min(1.0, (f - 5) / 10)))
        bounce = -16 * math.sin(math.pi * max(0.0, min(1.0, (f - 10) / 12)))
        p = blend(fall, SLUMP, ease((f - 4) / 26))
        p.update(sy=1 - 0.2 * sq, sx=1 + 0.1 * sq, dy=p["dy"] + bounce)
        return sparks(p, f, 20 <= f <= 30 and f % 3 == 0)
    if bank in ("dead_battery", "in_storage"):
        p = SLUMP | dict(topdy=14 + (1.5 * math.sin(2 * math.pi * f / n) if bank == "dead_battery" else 0))
        return sparks(p, f, bank == "dead_battery" and f in (5, 6))
    if bank in ("pickup_pre", "pickup_loop", "pickup_pst"):
        low = dict(dy=10, eyes=4)
        if bank == "pickup_pre":
            p = blend(hover(f, 60), hover(f, 60) | low, ease(u))
            p["grip"] = round(5 * ease(u))
        elif bank == "pickup_loop":
            p = hover(f, n) | dict(dy=10 + 2 * math.sin(2 * math.pi * f / n * 2), eyes=4, grip=5)
        else:
            p = blend(hover(f, 60) | low, hover(f, 60), ease(u))
            p["grip"] = 5 - round(5 * ease(u * 1.3))
        return p
    if bank == "deposit":
        dip = math.sin(math.pi * u)
        g = 5 * ease((f - 10) / 8) if f < 22 else 5 * (1 - ease((f - 24) / 8))
        return hover(f, n) | dict(dy=hover(f, n)["dy"] + 8 * dip, grip=round(g), eyes=0 if 12 < f < 28 else hover(f, n)["eyes"])
    if bank in ("battery_change_fly", "battery_change_dead"):
        base = hover(f, n) if bank == "battery_change_fly" else SLUMP | dict(topdy=14 + math.sin(2 * math.pi * f / n))
        d = ease((f - 4) / 6) * (1 - ease((f - 22) / 6))
        p = base | dict(drawer=d)
        return sparks(p, f, f in (13, 14, 16))
    if bank == "power_up":
        p = blend(SLUMP, hover(f, 60), ease((f - 12) / 18))
        p["eyes"] = 6 if f < 10 else (5 if f % 4 < 2 and f < 16 else (1 if f < 20 else 0))
        p["prop"] = (f % 4) if f > 18 else -1
        p["ring"] = 1 if f > 20 else 0
        p["fold"] = 1 if f < 12 else 0
        p["rot"] = p["rot"] + (2 * math.sin(f * 2) if f < 14 else 0)
        return sparks(p, f, f < 10 and f % 2 == 0)
    if bank == "drown_pre":
        return sparks(blend(hover(f, 20), SLUMP | dict(dy=6, rot=14, prop=3, ring=0, eyes=5), ease(u)), f, f > 3)
    if bank == "drown_loop":
        return sparks(SLUMP | dict(dy=8 + 4 * math.sin(2 * math.pi * f / n), rot=12 + 5 * math.sin(4 * math.pi * f / n),
                                   eyes=5 if f % 6 < 3 else 6, fold=0, earrot=-20, topdy=8), f, f % 4 != 3)
    if bank == "idle_dead":
        shake = 2.5 * math.sin(f * 1.7) * (1 if 24 <= f < 46 else 0)
        p = blend(SLUMP | dict(dy=6, rot=5, fold=0, prop=3, eyes=5), SLUMP | dict(eyes=5), ease((f - 10) / 40))
        p.update(dx=shake)
        p = sparks(p, f, f < 44 and f % 3 != 2)
        if 46 <= f <= 58:
            p["expl"] = f - 46
        if f >= 59:
            p["eyes"] = 5
        return p
    if bank == "hit":
        k = math.sin(math.pi * u)
        return hover(f, n) | dict(dx=-18 * k, rot=-8 * k, eyes=5 if f < 6 else 4, hit=min(3, f // 3))
    if bank == "build_pre":
        return blend(hover(f, 36), hover(f, 36) | dict(rot=10, dy=6, eyes=4), ease(u))
    if bank == "build_loop":
        return hover(f, n) | dict(rot=10 + 1.5 * math.sin(2 * math.pi * f / n * 3), dy=6 + 3 * math.sin(2 * math.pi * f / n * 3), eyes=4)
    if bank == "build_pst":
        return blend(hover(f, 36) | dict(rot=10, dy=6, eyes=4), hover(f, 36), ease(u))
    raise KeyError(bank)


def rig(p):
    """Front-to-back list of (symbol, frame, x, y, rot_deg, sx, sy) for one pose."""
    th = math.radians(p["rot"])
    c, s = math.cos(th), math.sin(th)

    def place(sym, fr, cx, cy, rot=0.0, sx=1.0, sy=1.0, top=0.0):
        x, y = cx - HUB[0], cy + top - HUB[1]
        y *= p["sy"]
        x *= p["sx"]
        return (sym, fr, HUB[0] + c * x - s * y + p["dx"], HUB[1] + s * x + c * y + p["dy"], p["rot"] + rot, sx * p["sx"], sy * p["sy"])

    t, e = p["topdy"], p["fold"] * 2
    out = []
    if p["expl"] >= 0:
        out.append(place("explosion2", p["expl"], 0, -80))
    if p["hit"] >= 0:
        out.append(place("hit_fx", p["hit"], 0, -90))
    out += [place("ears", 0 + e, -112, -112, p["earrot"], top=t), place("ears", 1 + e, 112, -112, -p["earrot"], top=t)]
    if p["drawer"] > 0:
        out.append(place("drawerside", 1 if p["drawer"] > .5 else 0, 112 + 34 * p["drawer"], -50))
    out += [place("meter_target", 1, 0, -132, sx=.6, sy=.6, top=t),
            place("eyes", p["eyes"], 0, -54), place("mask", 0, 0, -52),
            place("top", 2 if p["topdy"] > 8 else 0, 0, -128, top=t)]
    if p["prop"] >= 0:
        out.append(place("propeller_spin", p["prop"], 0, -196, top=t))
    else:
        out += [place("blade", 0, -52, -184, 6 - p["rot"], top=t), place("blade", 0, 52, -184, -6 - p["rot"], top=t)]  # world angle stays within +-8 degrees of horizontal
    out.append(place("propellerbase", 0, 0, -168, top=t))
    if p["ring"]:
        out.append(place("ring", 0, 0, 24))
    out += [place("bottom_carry", p["grip"], 0, -4), place("bottom", p["grip"], 0, -4), place("middle", 0, 0, -62),
            place("snapto_chest", 0, 0, 30), place("snapto_thing", 0, 0, 30), place("snapto_pivot", 0, 0, 20)]
    return out


def frame_elements(bank, f):
    n = BANKS[bank]
    if bank in ("meter_full", "meter_low_battery", "meter_dead"):
        k = 1 + 0.04 * math.sin(2 * math.pi * f / n)
        return [("meter_fill", {"meter_full": 0, "meter_low_battery": 1, "meter_dead": 2}[bank], 0, 0, 0, k, k)]
    if bank == "ui":
        return [("ui", 0, 0, -118 + 2 * math.sin(2 * math.pi * f / n), 0, 1, 1)]
    p = pose(bank, f)
    els = rig(p)
    if p["elec"]:  # sparks hop around the body, frame index cycles
        els.insert(0, ("elec3", f % 10, ((f * 53) % 160) - 80 + p["dx"], -130 + (f * 37) % 110 + p["dy"], 0, 1, 1))
    return els


# ------------------------------------------------------------------ binary writers
def wstr(s):
    b = s.encode()
    return struct.pack("<i", len(b)) + b


def write_build(pos):
    syms = sorted(SYMBOLS)  # the game sorts symbols by name hash lookup tables; any order is valid
    out = b"BILD" + struct.pack("<iii", 10, len(syms), sum(len(v) for v in SYMBOLS.values())) + wstr(NAME)
    for s in syms:
        h = sdbm(s)
        out += struct.pack("<iiiii", h, h, 0, 0, len(SYMBOLS[s]))
        for i, (w, hh) in enumerate(SYMBOLS[s]):
            x, y, pw, ph = pos[(s, i)]
            out += struct.pack("<iii", i, 1, 0) + struct.pack("<8f", 0.0, 0.0, w, hh, x / TEX, y / TEX, (x + pw) / TEX, (y + ph) / TEX)
    out += struct.pack("<i", len(syms))
    for s in syms:
        out += struct.pack("<i", sdbm(s)) + wstr(s)
    return out


def write_anim():
    root = sdbm("drone")
    names = {root: "drone"}
    anims, ne, nf, maxvis = b"", 0, 0, 0
    for bank, n in BANKS.items():
        anims += wstr(bank) + struct.pack("<ifi", root, RATE, n)
        for f in range(n):
            els = frame_elements(bank, f)
            corners = []
            body = b""
            for sym, fr, x, y, rot, sx, sy in els:
                w, h = SYMBOLS[sym][fr]
                r = math.radians(rot)
                a, b, c, d = math.cos(r) * sx, math.sin(r) * sx, -math.sin(r) * sy, math.cos(r) * sy
                hs = sdbm(sym)
                names[hs] = sym
                body += struct.pack("<iiii", hs, fr, hs, 0) + struct.pack("<4f", 1, 1, 1, 1) + struct.pack("<6f", a, b, c, d, x, y) + struct.pack("<f", 0)
                if not sym.startswith("snapto"):
                    for cx, cy in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)):
                        corners.append((a * cx + c * cy + x, b * cx + d * cy + y))
            if corners:
                xs, ys = [p[0] for p in corners], [p[1] for p in corners]
                box = ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, max(xs) - min(xs), max(ys) - min(ys))
            else:
                box = (0, 0, 0, 0)
            anims += struct.pack("<4fi", *box, len(els)) + body
            ne += len(els)
            nf += 1
            maxvis = max(maxvis, len(els))
    out = b"ANIM" + struct.pack("<iiii", 5, ne, nf, len(BANKS)) + anims + struct.pack("<ii", maxvis, len(names))
    for h, s in names.items():
        out += struct.pack("<i", h) + wstr(s)
    return out


# ------------------------------------------------------------------ read-back check
class Reader:
    def __init__(self, b):
        self.b, self.p = b, 0

    def i(self):
        self.p += 4
        return struct.unpack_from("<i", self.b, self.p - 4)[0]

    def f(self):
        self.p += 4
        return struct.unpack_from("<f", self.b, self.p - 4)[0]

    def s(self):
        n = self.i()
        self.p += n
        return self.b[self.p - n:self.p].decode()


def verify(build, anim):
    r = Reader(build)
    assert build[:4] == b"BILD"
    r.p = 4
    assert r.i() == 10
    ns, nfr, name = r.i(), r.i(), r.s()
    assert name == NAME
    got = {}
    hashes = {}
    for _ in range(ns):
        h, path, _c, _fl, fc = r.i(), r.i(), r.i(), r.i(), r.i()
        for _ in range(fc):
            r.p += 12 + 32
        hashes[h] = fc
    for _ in range(r.i()):
        h, s = r.i(), r.s()
        assert sdbm(s) == h
        got[s] = hashes[h]
    assert r.p == len(build) and nfr == sum(got.values())
    assert got == {k: len(v) for k, v in SYMBOLS.items()}, "symbol frame counts differ"
    for must in ("snapto_pivot", "snapto_thing", "snapto_chest", "bottom", "bottom_carry", "meter_target",
                 "battery_full", "battery_low", "battery_dead"):
        assert must in got
    r = Reader(anim)
    assert anim[:4] == b"ANIM"
    r.p = 4
    assert r.i() == 5
    ne, nf, na = r.i(), r.i(), r.i()
    banks = {}
    seen = set()
    for _ in range(na):
        bank, _root, rate, fc = r.s(), r.i(), r.f(), r.i()
        assert rate == RATE
        for _ in range(fc):
            r.p += 16
            for _ in range(r.i()):
                h, fr = r.i(), r.i()
                r.p += 8 + 16 + 24 + 4
                seen.add(h)
                assert h in hashes and fr < hashes[h]
        banks[bank] = fc
    r.i()
    for _ in range(r.i()):
        r.i(), r.s()
    assert r.p == len(anim) and banks == BANKS and ne > 0 and nf == sum(BANKS.values())
    return banks, got


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "anim", "assets", NAME)
    os.makedirs(out, exist_ok=True)
    atlas, pos = build_atlas()
    atlas.save(os.path.join(out, NAME + "_0.png"), optimize=True)
    build, anim = write_build(pos), write_anim()
    open(os.path.join(out, NAME + "_build.bytes"), "wb").write(build)
    open(os.path.join(out, NAME + "_anim.bytes"), "wb").write(anim)
    banks, syms = verify(build, anim)
    print("ok:", len(banks), "banks,", len(syms), "symbols,", len(build), "+", len(anim), "bytes")


if __name__ == "__main__":
    main()
