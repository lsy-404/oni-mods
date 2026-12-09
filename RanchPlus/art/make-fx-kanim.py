"""Builds ranchplus_fx_kanim: small animated working parts that RanchPlus lays over its buildings.

Usage:  python make-fx-kanim.py [out_dir]     (needs Pillow, numpy, scipy)
Writes  <out_dir>/ranchplus_fx_0.png, _build.bytes and _anim.bytes
Default out_dir: ../anim/assets/ranchplus_fx relative to this file.

Every sprite is drawn here; the motion comes from the anim file, which moves a few sprites per frame
with a 2x3 matrix and an alpha instead of drawing many frames (the monitor line is the one symbol with
baked frames, because a scrolling line needs clipping). Each bank is a seamless 30 fps loop.
Binary layout follows kanimal-SE (https://github.com/skairunner/kanimal-SE); names are SDBM hashes of the
lowercased string. The game reads an element's colour only as one alpha, so fades are written as (1, a, a, a).
"""
import math
import os
import struct
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
NAME = "ranchplus_fx"
S = 0.5  # texture px per kanim unit
SS = 2  # drawing px per kanim unit before the final downscale
PAD = 2
RATE = 30.0

INK = (28, 26, 26)
BONE, SAND, BRASS, SAGE = (226, 208, 170), (194, 171, 126), (190, 152, 84), (103, 132, 132)
OLIVE, RUST, MUD, STEEL = (118, 118, 105), (197, 105, 85), (118, 103, 86), (166, 172, 170)
MILK, MIST, GLOWC, LEAF = (236, 232, 218), (190, 214, 208), (232, 176, 92), (126, 158, 92)
SCREEN, TRACE, DEEP = (38, 48, 48), (150, 200, 160), (62, 54, 48)


def sdbm(s):
    h = 0
    for c in s.lower().encode():
        h = (c + (h << 6) + (h << 16) - h) & 0xFFFFFFFF
    return h - (1 << 32) if h >> 31 else h


def wstr(s):
    b = s.encode()
    return struct.pack("<i", len(b)) + b


# ------------------------------------------------------------------ drawing
class Pen:
    """Draws in kanim units with the origin at the sprite anchor."""

    def __init__(self, im, ox, oy):
        self.d = ImageDraw.Draw(im, "RGBA")
        self.ox, self.oy = ox, oy

    def p(self, x, y):
        return (self.ox + x * SS, self.oy + y * SS)

    def ell(self, cx, cy, rx, ry, fill):
        self.d.ellipse((*self.p(cx - rx, cy - ry), *self.p(cx + rx, cy + ry)), fill=fill)

    def poly(self, pts, fill):
        self.d.polygon([self.p(*q) for q in pts], fill=fill)

    def line(self, pts, w, fill):
        pp = [self.p(*q) for q in pts]
        self.d.line(pp, fill=fill, width=max(1, round(w * SS)), joint="curve")
        for q in (pp[0], pp[-1]):
            r = w * SS / 2
            self.d.ellipse((q[0] - r, q[1] - r, q[0] + r, q[1] + r), fill=fill)

    def rect(self, x0, y0, x1, y1, fill, r=0):
        a, b = self.p(x0, y0), self.p(x1, y1)
        if r:
            self.d.rounded_rectangle((*a, *b), radius=r * SS, fill=fill)
        else:
            self.d.rectangle((*a, *b), fill=fill)


def shift(m, dx, dy):
    return np.roll(np.roll(m, dy, axis=0), dx, axis=1)


def finish(im, ow, shade=True):
    """Ink outline around the drawn shape plus a soft top-left highlight and bottom-right shade."""
    arr = np.asarray(im).astype(float)
    alpha = arr[..., 3] / 255.0
    mask = alpha > 0.5
    dist = ndimage.distance_transform_edt(~mask)
    ring = np.clip(ow * SS + 0.5 - dist, 0, 1) * (~mask)
    rgb = arr[..., :3].copy()
    if shade:
        hw = max(2, int(5 * SS))
        hl = ndimage.gaussian_filter((mask & ~shift(mask, hw, hw)).astype(float), hw * 0.6)
        sh = ndimage.gaussian_filter((mask & ~shift(mask, -hw, -hw)).astype(float), hw * 0.6)
        rgb = rgb * (1 - 0.18 * sh[..., None] * mask[..., None])
        rgb = rgb + (255 - rgb) * (0.42 * np.clip(hl, 0, 1) * mask)[..., None]
    out_a = np.where(mask, alpha, ring)
    out_rgb = np.where(mask[..., None], rgb, np.array(INK, float))
    # edge pixels of the shape blend into the ink instead of a dark halo
    edge = (alpha > 0) & (alpha <= 0.5)
    out_rgb[edge] = np.array(INK, float)
    out_a[edge] = np.maximum(out_a[edge], ring[edge])
    return Image.fromarray(np.dstack([np.clip(out_rgb, 0, 255), np.clip(out_a, 0, 1) * 255]).astype(np.uint8), "RGBA")


def sprite(bounds, draw, ow=7, outline=True):
    """bounds are (x0, y0, x1, y1) in units around the anchor; returns (image at SS, pivot x, pivot y, w, h)."""
    pad = (ow + 3) if outline else 3
    x0, y0, x1, y1 = bounds[0] - pad, bounds[1] - pad, bounds[2] + pad, bounds[3] + pad
    w, h = math.ceil(x1 - x0), math.ceil(y1 - y0)
    im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    draw(Pen(im, -x0 * SS, -y0 * SS))
    if outline:
        im = finish(im, ow)
    return im, (x0 + x1) / 2, (y0 + y1) / 2, w, h


def soft(r, color, peak=1.0, power=1.6):
    """Round gradient without outline."""
    w = math.ceil(2 * r)
    y, x = np.mgrid[0:w * SS, 0:w * SS]
    d = np.hypot(x - w * SS / 2 + 0.5, y - w * SS / 2 + 0.5) / (w * SS / 2)
    a = np.clip(1 - d, 0, 1) ** power * peak
    im = np.dstack([np.full(a.shape + (3,), color, float), a * 255.0])
    return Image.fromarray(im.astype(np.uint8), "RGBA"), 0.0, 0.0, w, w


# ------------------------------------------------------------------ sprites
def d_brush(p):
    p.ell(0, 0, 50, 50, SAND)
    for k in range(16):
        a = 2 * math.pi * k / 16
        c = RUST if k == 0 else (BONE if k % 2 else SAND)
        p.line([(30 * math.cos(a), 30 * math.sin(a)), (49 * math.cos(a), 49 * math.sin(a))], 7, c)
    p.ell(0, 0, 31, 31, MUD)
    p.ell(0, 0, 20, 20, BRASS)
    p.ell(0, 0, 8, 8, DEEP)


def d_bubble(p):
    p.ell(0, 0, 13, 13, MIST)
    p.ell(-4, -4, 3.5, 3.5, (255, 255, 255, 255))


def d_sparkle(p):
    pts = []
    for k in range(8):
        a = math.pi / 4 * k - math.pi / 2
        r = 20 if k % 2 == 0 else 6
        pts.append((r * math.cos(a), r * math.sin(a)))
    p.poly(pts, (240, 224, 170, 255))


def d_blade(sign):
    def draw(p):
        # sign flips the half so the two meet at the screw
        s = sign
        p.poly([(-6, -8 * s), (70, -9 * s), (94, 0), (70, 3 * s), (-6, 8 * s)], STEEL)
        p.line([(-4, 2 * s), (-40, 24 * s)], 11, STEEL)
        p.ell(-58, 34 * s, 19, 15, BRASS)
        p.ell(-58, 34 * s, 9, 6, DEEP)
    return draw


def d_screw(p):
    p.ell(0, 0, 9, 9, BRASS)
    p.line([(-5, 0), (5, 0)], 3, DEEP)


def d_tuft(p):
    for cx, cy, r in [(0, 2, 15), (-14, -3, 11), (13, -5, 12), (3, -13, 11), (-6, 10, 9)]:
        p.ell(cx, cy, r, r, (236, 226, 204, 255))


def d_drop(p):
    p.poly([(0, 0), (-9, 20), (9, 20)], MILK)
    p.ell(0, 24, 14, 14, MILK)
    p.ell(-4, 21, 3.5, 5, (255, 255, 255, 255))


def d_spout(p):
    p.rect(-18, -26, 18, -6, BRASS, 5)
    p.poly([(-10, -6), (10, -6), (6, 3), (-6, 3)], STEEL)


def d_gauge(p):
    p.ell(0, 0, 36, 36, BRASS)
    p.ell(0, 0, 29, 29, BONE)
    p.ell(0, 0, 21, 21, (232, 224, 198, 255))
    for k in range(7):
        a = math.radians(-210 + 40 * k)
        p.line([(22 * math.cos(a), 22 * math.sin(a)), (28 * math.cos(a), 28 * math.sin(a))], 3, INK)
    for k in range(5, 7):
        a = math.radians(-210 + 40 * k)
        p.line([(18 * math.cos(a), 18 * math.sin(a)), (27 * math.cos(a), 27 * math.sin(a))], 4, RUST)


def d_needle(p):
    p.poly([(-3, 0), (3, 0), (0, -25)], RUST)
    p.ell(0, 0, 6, 6, BRASS)


def d_pellet_a(p):
    p.rect(-12, -8, 12, 8, SAND, 8)
    p.line([(-4, -5), (-4, 5)], 2.5, MUD)


def d_pellet_b(p):
    p.ell(0, 0, 10, 9, (166, 120, 88, 255))
    p.ell(-3, -3, 3, 2.5, BONE)


def d_chute(p):
    p.poly([(-34, -16), (34, -16), (22, 6), (-22, 6)], STEEL)
    p.rect(-38, -24, 38, -14, BRASS, 4)


def d_heart(p):
    pts = []
    for k in range(40):
        t = 2 * math.pi * k / 40
        pts.append((17 * 16 * math.sin(t) ** 3 / 16, -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * 1.1))
    p.poly(pts, (206, 112, 98, 255))


def d_puff(p):
    for cx, cy, r in [(0, 0, 24), (-22, 6, 17), (22, 4, 18), (-8, -14, 17), (10, 12, 15)]:
        p.ell(cx, cy, r, r, (200, 192, 150, 255))


def d_speck(p):
    p.ell(0, 0, 6, 6, LEAF)


def d_gear(p):
    for k in range(8):
        a = 2 * math.pi * k / 8
        ca, sa = math.cos(a), math.sin(a)
        cx, cy = 40 * ca, 40 * sa
        px, py = -sa, ca
        p.poly([(cx + px * 9 - ca * 7, cy + py * 9 - sa * 7), (cx - px * 9 - ca * 7, cy - py * 9 - sa * 7),
                (cx - px * 7 + ca * 6, cy - py * 7 + sa * 6), (cx + px * 7 + ca * 6, cy + py * 7 + sa * 6)], BRASS)
    p.ell(0, 0, 36, 36, BRASS)
    p.ell(0, 0, 24, 24, (208, 176, 112, 255))
    p.ell(0, 0, 11, 11, DEEP)


def d_sickle(p):
    # crescent of radius 24 centred 62 units above the anchor, which is the orbit centre
    p.ell(0, -62, 26, 26, STEEL)
    p.d.ellipse((*p.p(7 - 22, -57 - 22), *p.p(7 + 22, -57 + 22)), fill=(0, 0, 0, 0))


def d_lamp(p):
    p.ell(0, 0, 20, 20, BRASS)
    p.ell(0, 0, 14, 14, (96, 70, 60, 255))
    p.ell(-4, -4, 4, 4, (170, 140, 120, 255))


def d_lamp_on(p):
    p.ell(0, 0, 14, 14, (240, 190, 110, 255))
    p.ell(-4, -4, 5, 5, (255, 244, 214, 255))


def d_ring(p):
    # the ring is the difference of two discs
    p.ell(0, 0, 54, 54, MIST)
    p.d.ellipse((*p.p(-46, -46), *p.p(46, 46)), fill=(0, 0, 0, 0))


def ecg_y(x, period=60.0):
    u = (x % period) / period
    pts = [(0.0, 0), (0.12, 0), (0.18, -5), (0.24, 0), (0.34, 0), (0.38, 8), (0.44, -34), (0.50, 14), (0.55, 0),
           (0.68, 0), (0.76, -9), (0.84, 0), (1.0, 0)]
    for (u0, y0), (u1, y1) in zip(pts, pts[1:]):
        if u0 <= u <= u1:
            return y0 + (y1 - y0) * (u - u0) / (u1 - u0)
    return 0


MON_W, MON_H, MON_FRAMES = 124, 84, 24


def monitor_frame(i):
    """Screen with the trace shifted by one beat over MON_FRAMES frames."""
    def draw(p):
        p.rect(-MON_W / 2, -MON_H / 2, MON_W / 2, MON_H / 2, SAGE, 12)
        p.rect(-MON_W / 2 + 9, -MON_H / 2 + 9, MON_W / 2 - 9, MON_H / 2 - 9, SCREEN, 6)
    im, px, py, w, h = sprite((-MON_W / 2, -MON_H / 2, MON_W / 2, MON_H / 2), draw, ow=7)
    inner = Image.new("RGBA", im.size, (0, 0, 0, 0))
    p = Pen(inner, im.width / 2, im.height / 2)
    for gy in (-12, 12):
        p.line([(-MON_W / 2 + 12, gy), (MON_W / 2 - 12, gy)], 1.5, (60, 76, 74, 255))
    xs = np.arange(-MON_W / 2 + 12, MON_W / 2 - 11, 1.0)
    shiftx = i / MON_FRAMES * 60.0
    pts = [(float(x), 2 + 0.8 * ecg_y(x + shiftx)) for x in xs]
    p.line(pts, 4, TRACE)
    p.ell(pts[-1][0], pts[-1][1], 5, 5, (232, 244, 224, 255))
    im.alpha_composite(inner)
    return im, px, py, w, h


SPRITES = {
    "brush": ((-50, -50, 50, 50), d_brush, 7),
    "bubble": ((-13, -13, 13, 13), d_bubble, 5),
    "sparkle": ((-20, -20, 20, 20), d_sparkle, 5),
    "blade_a": ((-77, -9, 94, 49), d_blade(1), 6),
    "blade_b": ((-77, -49, 94, 9), d_blade(-1), 6),
    "screw": ((-9, -9, 9, 9), d_screw, 5),
    "tuft": ((-25, -24, 26, 21), d_tuft, 5),
    "drop": ((-14, 0, 14, 38), d_drop, 5),
    "spout": ((-18, -26, 18, 3), d_spout, 6),
    "gauge": ((-36, -36, 36, 36), d_gauge, 6),
    "needle": ((-6, -25, 6, 6), d_needle, 4),
    "pellet_a": ((-12, -8, 12, 8), d_pellet_a, 5),
    "pellet_b": ((-10, -9, 10, 9), d_pellet_b, 5),
    "chute": ((-38, -24, 38, 6), d_chute, 6),
    "heart": ((-17, -17, 17, 15), d_heart, 6),
    "puff": ((-40, -30, 40, 28), d_puff, 6),
    "speck": ((-6, -6, 6, 6), d_speck, 4),
    "gear": ((-49, -49, 49, 49), d_gear, 6),
    "sickle": ((-26, -88, 26, -36), d_sickle, 6),
    "lamp": ((-20, -20, 20, 20), d_lamp, 6),
    "lamp_on": ((-14, -14, 14, 14), d_lamp_on, 0),
    "ring": ((-54, -54, 54, 54), d_ring, 5),
}


def build_images():
    """symbol -> list of (image at SS, pivot x, pivot y, w, h)"""
    out = {}
    for name, (bounds, draw, ow) in SPRITES.items():
        out[name] = [sprite(bounds, draw, ow, outline=(ow > 0))]
    out["glow"] = [soft(100, GLOWC, 0.8)]
    out["halo"] = [soft(46, GLOWC, 0.9, 1.3)]
    out["monitor"] = [monitor_frame(i) for i in range(MON_FRAMES)]
    return out


# ------------------------------------------------------------------ motion
def mat(tx=0.0, ty=0.0, rot=0.0, sx=1.0, sy=None):
    sy = sx if sy is None else sy
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    return np.array([[c * sx, -s * sy, tx], [s * sx, c * sy, ty], [0, 0, 1]])


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


def fade(t, a, b, c, d):
    """0 before a, rises to 1 at b, holds to c, falls to 0 at d."""
    return smooth((t - a) / (b - a)) * (1 - smooth((t - c) / (d - c)))


def el(symbol, m, alpha=1.0, frame=0):
    return (symbol, frame, alpha, m)


def bank_groom(t):
    out = [el("sparkle", mat(46, -30, 0, 0.55 + 0.45 * abs(math.sin(2 * math.pi * t * 2))), fade(t % 0.5 * 2, 0, 0.3, 0.6, 1)),
           el("sparkle", mat(-50, -64, 0, 0.5 + 0.4 * abs(math.sin(2 * math.pi * (t * 2 + 0.25)))), fade((t + 0.25) % 0.5 * 2, 0, 0.3, 0.6, 1))]
    xs = [-26, 20, -6, 32, -34]
    for k in range(5):
        ph = (t + k / 5.0) % 1.0
        x = xs[k] + 10 * math.sin(2 * math.pi * (ph * 1.5 + k * 0.3))
        out.append(el("bubble", mat(x, 30 - 150 * ph, 0, 0.5 + 0.6 * ph), 0.95 * fade(ph, 0, 0.15, 0.55, 1)))
    out.append(el("brush", mat(0, 50, 360 * t)))
    return out


def bank_shear(t):
    open_ = (1 + math.cos(2 * math.pi * 2 * t)) / 2
    th = 3 + 20 * open_
    g = mat(-12, 0, -28)
    out = [el("screw", g)]
    out.append(el("blade_a", g @ mat(0, 0, -th)))
    out.append(el("blade_b", g @ mat(0, 0, th)))
    for k in range(4):
        ph = (t * 2 + k / 4.0) % 1.0
        x0 = 40 + 8 * k
        x = x0 + 20 * math.sin(2 * math.pi * (ph + k * 0.2)) + 25 * ph
        out.append(el("tuft", mat(x, 22 + 105 * ph, 70 * math.sin(2 * math.pi * (ph + k * 0.25)), 0.55 + 0.35 * ph), fade(ph, 0, 0.12, 0.55, 1)))
    return out


def bank_milk(t):
    sway = 16 * math.sin(2 * math.pi * 2 * t) + 5 * math.sin(2 * math.pi * 5 * t)
    out = [el("needle", mat(-62, -4, 10 + sway)), el("gauge", mat(-62, -4))]
    grow, fall = 0.55, 0.86
    if t < grow:
        k = t / grow
        out.append(el("drop", mat(34, 2, 0, 0.25 + 0.75 * smooth(k), 0.2 + 0.85 * smooth(k)), 1.0))
    elif t < fall:
        k = (t - grow) / (fall - grow)
        out.append(el("drop", mat(34, 2 + 130 * k * k, 0, 1 - 0.1 * k, 1 + 0.35 * k), 1.0))
    else:
        k = (t - fall) / (1 - fall)
        out.append(el("drop", mat(34, 132, 0, 1 + 0.9 * k, 0.5 * (1 - k)), 1 - k))
    out.append(el("spout", mat(34, 2)))
    return out


def bank_feed(t):
    out = [el("chute", mat(0, -58))]
    for k in range(3):
        ph = (t * 3 + k / 3.0) % 1.0
        sym = "pellet_b" if k == 1 else "pellet_a"
        out.append(el(sym, mat(-14 + 14 * k + 4 * math.sin(6 * ph + k), -48 + 140 * ph * ph, 220 * ph * (1 if k % 2 else -1), 0.7 + 0.3 * smooth(ph * 3)), fade(ph, 0, 0.08, 0.85, 1)))
    return out


def bank_incubate(t):
    c = 2 * math.pi * t
    beat = max(smooth(1 - abs(((t * 2) % 1.0) - 0.08) / 0.1), 0.65 * smooth(1 - abs(((t * 2) % 1.0) - 0.30) / 0.1))
    pulse = 0.5 + 0.5 * math.sin(c)
    return [el("heart", mat(0, 6, 0, 0.8 + 0.28 * beat)),
            el("glow", mat(0, 0, 0, 0.8 + 0.28 * pulse), 0.45 + 0.4 * pulse)]


def bank_fertilize(t):
    out = []
    for k in range(4):
        ph = (t + k / 4.0) % 1.0
        side = (-1) ** k
        out.append(el("puff", mat(side * 30 * ph + 8 * k - 12, 20 - 95 * ph, 0, 0.3 + 0.9 * ph), 0.9 * fade(ph, 0, 0.18, 0.5, 1)))
    for k in range(3):
        ph = (t * 2 + k / 3.0) % 1.0
        out.append(el("speck", mat(-30 + 30 * k + 14 * math.sin(2 * math.pi * ph), 28 - 80 * ph, 0, 0.7), fade(ph, 0, 0.1, 0.6, 1)))
    return out


def bank_harvest(t):
    return [el("gear", mat(0, 0, 360 * t)), el("sickle", mat(0, 0, -360 * t))]


def bank_scan(t):
    blink = max(smooth(1 - abs(t - 0.12) / 0.08), smooth(1 - abs(t - 0.34) / 0.08))
    out = [el("lamp_on", mat(), blink), el("lamp", mat())]
    for k in range(2):
        ph = (t + k / 2.0) % 1.0
        out.append(el("ring", mat(0, 0, 0, 0.25 + 1.25 * ph), 0.9 * fade(ph, 0, 0.1, 0.35, 1)))
    out.append(el("halo", mat(0, 0, 0, 0.7 + 0.4 * blink), 0.65 * blink))
    return out


def bank_blink(t):
    b = smooth(1 - abs(t - 0.5) / 0.28)
    return [el("lamp_on", mat(), b), el("lamp", mat()), el("halo", mat(0, 0, 0, 0.6 + 0.3 * b), 0.55 * b)]


def bank_idle(t):
    b = 0.5 + 0.5 * math.sin(2 * math.pi * t)
    return [el("lamp_on", mat(0, 0, 0, 0.75), 0.18 + 0.12 * b), el("lamp", mat(0, 0, 0, 0.75))]


BANKS = [
    ("off", 1, lambda t: []),
    ("idle", 48, bank_idle),
    ("blink_idle", 48, bank_blink),
    ("groom_loop", 36, bank_groom),
    ("shear_loop", 36, bank_shear),
    ("milk_loop", 48, bank_milk),
    ("feed_loop", 36, bank_feed),
    ("incubate_loop", 48, bank_incubate),
    ("fertilize_loop", 36, bank_fertilize),
    ("harvest_loop", 36, bank_harvest),
    ("scan_loop", 48, bank_scan),
]


def bank_vitals(t):
    return [el("monitor", mat(), 1.0, int(t * 48) // 2)]


BANKS.append(("vitals_loop", 48, bank_vitals))


# ------------------------------------------------------------------ files
def pack(imgs):
    flat = [(n, i, im) for n, frames in imgs.items() for i, im in enumerate(frames)]
    scaled = {}
    for n, i, (im, px, py, w, h) in flat:
        scaled[(n, i)] = im.resize((max(1, round(w * S)), max(1, round(h * S))), Image.LANCZOS)
    order = sorted(scaled, key=lambda k: -scaled[k].height)
    for size in (256, 512, 1024):
        pos, x, y, row, ok = {}, PAD, PAD, 0, True
        for k in order:
            w, h = scaled[k].size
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
                atlas.paste(scaled[k], (x, y))
            return atlas, pos
    raise SystemExit("sprites do not fit in 1024x1024")


def write_build(imgs, pos, tex):
    symbols = sorted(imgs)
    total = sum(len(imgs[s]) for s in symbols)
    out = b"BILD" + struct.pack("<iii", 10, len(symbols), total) + wstr(NAME)
    for symbol in symbols:
        h = sdbm(symbol)
        out += struct.pack("<iiiii", h, h, 0, 0, len(imgs[symbol]))
        for i, (_im, px, py, w, hh) in enumerate(imgs[symbol]):
            x, y, pw, ph = pos[(symbol, i)]
            out += struct.pack("<iii", i, 1, 0) + struct.pack("<8f", px, py, w, hh, x / tex, y / tex, (x + pw) / tex, (y + ph) / tex)
    out += struct.pack("<i", len(symbols))
    for symbol in symbols:
        out += struct.pack("<i", sdbm(symbol)) + wstr(symbol)
    return out


def write_anim(imgs):
    root = sdbm(NAME)
    banks, total_frames, total_elements, max_vis = b"", 0, 0, 1
    for name, n, fn in BANKS:
        frames = b""
        for f in range(n):
            els = fn(f / n)
            max_vis = max(max_vis, len(els))
            total_elements += len(els)
            frames += struct.pack("<4fi", 0.0, 0.0, 400.0, 400.0, len(els))
            for symbol, frame, alpha, m in els:
                h = sdbm(symbol)
                a = float(alpha)
                frames += struct.pack("<iiii", h, frame, h, 0) + struct.pack("<4f", 1.0, a, a, a)
                frames += struct.pack("<6f", m[0, 0], m[1, 0], m[0, 1], m[1, 1], m[0, 2], m[1, 2]) + struct.pack("<f", 0.0)
        total_frames += n
        banks += wstr(name) + struct.pack("<ifi", root, RATE, n) + frames
    names = [NAME] + [b[0] for b in BANKS] + sorted(imgs)
    table = struct.pack("<ii", max_vis, len(names)) + b"".join(struct.pack("<i", sdbm(s)) + wstr(s) for s in names)
    return b"ANIM" + struct.pack("<iiii", 5, total_elements, total_frames, len(BANKS)) + banks + table


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "anim", "assets", NAME)
    os.makedirs(out, exist_ok=True)
    imgs = build_images()
    atlas, pos = pack(imgs)
    atlas.save(os.path.join(out, NAME + "_0.png"), optimize=True)
    open(os.path.join(out, NAME + "_build.bytes"), "wb").write(write_build(imgs, pos, atlas.width))
    open(os.path.join(out, NAME + "_anim.bytes"), "wb").write(write_anim(imgs))
    print(NAME, atlas.size, len(pos), "frames", len(BANKS), "banks")


if __name__ == "__main__":
    main()
