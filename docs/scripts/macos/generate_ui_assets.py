#!/usr/bin/env python3
"""Generates original procedural UI backgrounds, portraits and icons for the sample.

All artwork is produced procedurally (or reuses the sample's own generated sprites); no pixels
from the reference game are copied. Usage: python3 docs/scripts/macos/generate_ui_assets.py
"""
import hashlib
import json
import math
import os
import random
import struct
import sys
import zlib

sys.dont_write_bytecode = True

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
ASSETS = os.path.join(ROOT, "Assets")
UI = os.path.join(ASSETS, "Sprites", "UI")


class Img:
    def __init__(self, w, h, fill=(0, 0, 0, 0)):
        self.w, self.h = w, h
        self.px = [[fill for _ in range(w)] for _ in range(h)]

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = c

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y][x]
        return (0, 0, 0, 0)

    def rect(self, x, y, w, h, c):
        c = norm(c)
        if c[3] < 255:
            for yy in range(max(0, int(y)), min(self.h, int(y + h))):
                for xx in range(max(0, int(x)), min(self.w, int(x + w))):
                    self.blend(xx, yy, c, c[3])
            return
        for yy in range(max(0, int(y)), min(self.h, int(y + h) + 1)):
            row = self.px[yy]
            for xx in range(max(0, int(x)), min(self.w, int(x + w) + 1)):
                row[xx] = c

    def blend(self, x, y, c, a=None):
        c = norm(c)
        if 0 <= x < self.w and 0 <= y < self.h:
            if a is None:
                a = c[3]
            if a <= 0:
                return
            if a >= 255:
                self.px[y][x] = (c[0], c[1], c[2], c[3])
                return
            d = self.px[y][x]
            f = a / 255.0
            self.px[y][x] = (int(d[0] * (1 - f) + c[0] * f), int(d[1] * (1 - f) + c[1] * f),
                             int(d[2] * (1 - f) + c[2] * f), max(d[3], int(255 * f)))

    def disc(self, cx, cy, rx, ry, c, a=255):
        c = norm(c)
        for yy in range(int(cy - ry), int(cy + ry) + 1):
            for xx in range(int(cx - rx), int(cx + rx) + 1):
                if ((xx - cx) / max(rx, 0.001)) ** 2 + ((yy - cy) / max(ry, 0.001)) ** 2 <= 1.0:
                    self.blend(xx, yy, c, a)

    def line(self, x0, y0, x1, y1, c, width=1):
        c = norm(c)
        x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
        dx, dy = abs(x1 - x0), abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx - dy
        while True:
            for oy in range(width):
                for ox in range(width):
                    self.blend(x0 + ox, y0 + oy, c, c[3])
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 > -dy:
                err -= dy
                x0 += sx
            if e2 < dx:
                err += dx
                y0 += sy

    def poly(self, pts, c, a=255):
        c = norm(c)
        if a > c[3]:
            a = c[3]
        ys = [p[1] for p in pts]
        for y in range(max(0, int(min(ys))), min(self.h - 1, int(max(ys))) + 1):
            xs = []
            for i in range(len(pts)):
                x1, y1 = pts[i]
                x2, y2 = pts[(i + 1) % len(pts)]
                if y1 == y2:
                    continue
                if (y1 <= y < y2) or (y2 <= y < y1):
                    xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for x in range(int(math.floor(xs[i])), int(math.ceil(xs[i + 1])) + 1):
                    self.blend(x, y, c, a)

    def paste_scaled(self, src, dx, dy, dw, dh):
        for y in range(dh):
            sy = min(src.h - 1, int(y * src.h / max(dh, 1)))
            for x in range(dw):
                sx = min(src.w - 1, int(x * src.w / max(dw, 1)))
                c = src.px[sy][sx]
                if c[3] > 0:
                    self.blend(int(dx) + x, int(dy) + y, c, c[3])

    def save_bmp(self, path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        row_size = self.w * 4
        pixel_size = row_size * self.h
        out = bytearray()
        out += b"BM" + struct.pack("<IHHI", 54 + pixel_size, 0, 0, 54)
        out += struct.pack("<IiiHHIIiiII", 40, self.w, self.h, 1, 32, 0, pixel_size, 2835, 2835, 0, 0)
        for y in range(self.h - 1, -1, -1):
            row = self.px[y]
            for x in range(self.w):
                r, g, b, a = row[x]
                out += bytes((b, g, r, a))
        with open(path, "wb") as f:
            f.write(out)


def png_bytes(img):
    """Encodes an Img as an RGBA PNG (used for the multi-platform app icon)."""
    w, h = img.w, img.h
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        for x in range(w):
            r, g, b, a = img.px[y][x]
            raw += bytes((r, g, b, a))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    out = b"\x89PNG\r\n\x1a\n"
    out += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    out += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    out += chunk(b"IEND", b"")
    return out


def save_ico(path, img):
    """Writes a 32-bit ICO containing a PNG-compressed 256x256 image."""
    data = png_bytes(img)
    header = struct.pack("<HHH", 0, 1, 1)
    entry = struct.pack("<BBBBHHII", 0, 0, 0, 0, 1, 32, len(data), 22)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(header + entry + data)


def load_bmp(path):
    data = open(path, "rb").read()
    off = struct.unpack("<I", data[10:14])[0]
    w, h = struct.unpack("<ii", data[18:26])
    flip = h > 0
    h = abs(h)
    img = Img(w, h)
    row = w * 4
    for y in range(h):
        src_y = (h - 1 - y) if flip else y
        base = off + src_y * row
        for x in range(w):
            b, g, r, a = data[base + x * 4:base + x * 4 + 4]
            img.px[y][x] = (r, g, b, a)
    return img


def norm(col):
    return col if len(col) == 4 else (col[0], col[1], col[2], 255)


def c(hexs, a=255):
    s = hexs.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def vgrad(img, x, y, w, h, top, bottom):
    for yy in range(int(y), int(y + h)):
        f = (yy - y) / max(1, h - 1)
        col = (int(top[0] + (bottom[0] - top[0]) * f), int(top[1] + (bottom[1] - top[1]) * f),
               int(top[2] + (bottom[2] - top[2]) * f), 255)
        img.rect(x, yy, w, 0, col)


def soft_glow(img, cx, cy, rx, ry, col, strength=80, steps=10):
    """Draws a smooth radial glow from nested translucent ellipses."""
    col = norm(col)
    per = int(round(255.0 * (1.0 - (1.0 - min(245, strength) / 255.0) ** (1.0 / max(1, steps)))))
    for i in range(steps, 0, -1):
        f = i / float(steps)
        img.disc(cx, cy, max(0.5, rx * f), max(0.5, ry * f), (col[0], col[1], col[2], per), per)


def vignette(img, strength=160):
    cx, cy = img.w / 2, img.h / 2
    maxd = math.sqrt(cx * cx + cy * cy)
    for y in range(img.h):
        for x in range(img.w):
            d = math.sqrt((x - cx) ** 2 + (y - cy) ** 2) / maxd
            a = int(max(0, (d - 0.35)) * strength)
            if a > 0:
                p = img.px[y][x]
                img.px[y][x] = (int(p[0] * (1 - a / 255)), int(p[1] * (1 - a / 255)),
                                int(p[2] * (1 - a / 255)), p[3])


def noise_surface(img, x, y, w, h, base, amp, seed):
    rng = random.Random(seed)
    for yy in range(int(y), int(y + h)):
        for xx in range(int(x), int(x + w)):
            n = rng.randint(-amp, amp)
            img.blend(xx, yy, (max(0, min(255, base[0] + n)), max(0, min(255, base[1] + n)),
                               max(0, min(255, base[2] + n)), base[3]), base[3])


def column(img, x, y, w, h, stone, shade, cap=True):
    img.rect(x, y, w, h, stone)
    img.rect(x + w - max(2, w // 4), y, max(2, w // 4), h, shade)
    for i in range(0, h, 18):
        img.rect(x, y + i, w, 1, shade)
    if cap:
        img.rect(x - 4, y - 5, w + 8, 6, stone)
        img.rect(x - 2, y + h, w + 4, 5, shade)


def temple(img, cx, cy, scale, stone=(196, 184, 154), shade=(122, 108, 84), roof=(150, 48, 38),
           columns_count=6, lit=False):
    w = int(240 * scale)
    h = int(120 * scale)
    x = int(cx - w / 2)
    y = int(cy)
    img.poly([(x - 30, y + 32), (x + w // 2, y - h // 2), (x + w + 30, y + 32)], roof)
    img.poly([(x - 16, y + 28), (x + w // 2, y - h // 2 + 12), (x + w + 16, y + 28)], shade)
    img.rect(x, y + 30, w, int(10 * scale), stone)
    col_w = max(5, int(16 * scale))
    for i in range(columns_count):
        px = x + int((i + 0.25) * (w - col_w) / max(1, columns_count - 1))
        column(img, px, y + 38, col_w, int(92 * scale), stone, shade)
    img.rect(x - 8, y + 38 + int(90 * scale), w + 16, int(10 * scale), stone)
    img.rect(x - 20, y + 38 + int(98 * scale), w + 40, int(8 * scale), shade)
    if lit:
        img.disc(cx, y + 150 * scale, 120 * scale, 45 * scale, (255, 190, 90, 90), 90)


def mountains(img, base_y, height, color, seed, rough=0.55):
    rng = random.Random(seed)
    pts = [(-10, img.h), (-10, base_y)]
    x = -10
    while x < img.w + 20:
        y = base_y - rng.randint(10, max(20, height))
        pts.append((x, y))
        x += rng.randint(50, 130)
    pts += [(img.w + 20, base_y), (img.w + 20, img.h)]
    img.poly(pts, color)


def tree(img, x, y, s, col=(38, 74, 42), trunk=(72, 48, 28)):
    img.rect(x - 2 * s, y, 4 * s, 36 * s, trunk)
    for i in range(4):
        cy = y - i * 14 * s
        r = (30 - i * 5) * s
        img.disc(x, cy, r, r * 0.85, col, 245)


def palm(img, x, y, s, trunk=(112, 82, 46), leaf=(50, 110, 50)):
    for i in range(int(50 * s)):
        img.rect(x + i * 0.12 * s, y - i * s, 4 * s, 2 * s, trunk)
    topx, topy = x + 6 * s, y - 50 * s
    for ang in [-2.6, -2.1, -1.5, -0.9, -0.4, 0.2, 2.8]:
        ex = topx + math.cos(ang) * 34 * s
        ey = topy + math.sin(ang) * 18 * s
        img.line(topx, topy, ex, ey, leaf, max(2, int(4 * s)))


def ship(img, x, y, s, hull=(74, 48, 30), sail=(218, 208, 184), stripe=(170, 48, 42)):
    img.poly([(x - 70 * s, y), (x + 80 * s, y), (x + 52 * s, y + 24 * s), (x - 46 * s, y + 24 * s)], hull)
    img.line(x - 20 * s, y, x - 30 * s, y - 90 * s, hull, max(2, int(3 * s)))
    img.poly([(x - 28 * s, y - 84 * s), (x - 26 * s, y - 20 * s), (x + 34 * s, y - 28 * s)], sail)
    img.line(x - 26 * s, y - 52 * s, x + 8 * s, y - 56 * s, stripe, max(2, int(5 * s)))
    for i in range(8):
        img.line(x - 60 * s + i * 16 * s, y + 4 * s, x - 50 * s + i * 16 * s, y + 18 * s, (35, 30, 28), max(1, int(1.5 * s)))


def make_main_background():
    """Epic bronze-age battlefield menu backdrop in the spirit of Ancient Wars: Sparta."""
    img = Img(1280, 720)
    # Dramatic dusk sky: deep Aegean slate fading to burning bronze.
    vgrad(img, 0, 0, 1280, 260, c("#07111d"), c("#23384a"))
    vgrad(img, 0, 260, 1280, 225, c("#23384a"), c("#c96f39"))
    soft_glow(img, 690, 246, 155, 155, c("#ffd18a"), 118, 14)
    img.disc(690, 246, 60, 60, c("#ffe0a6", 165), 140)
    img.disc(690, 246, 48, 48, c("#fff0c4", 220), 205)
    # Wind-blown cloud bands.
    for cx, cy, rx, ry, col, a in (
            (180, 150, 230, 34, c("#0c1824"), 150),
            (420, 205, 190, 30, c("#d98c54"), 55),
            (830, 120, 240, 36, c("#09131e"), 150),
            (1020, 235, 210, 34, c("#f0a45f"), 55),
            (620, 310, 270, 26, c("#ffb36f"), 45)):
        soft_glow(img, cx, cy, rx, ry, col, a, 6)
    # Layered mountains and the pass.
    mountains(img, 425, 195, c("#293b47"), 11)
    mountains(img, 462, 145, c("#394b4c"), 17)
    mountains(img, 500, 95, c("#4b5b4d"), 23)
    img.poly([(0, 470), (300, 430), (520, 455), (760, 420), (1000, 460), (1280, 430), (1280, 505), (0, 505)], c("#233c43"))
    # Sea with sun path and waves.
    vgrad(img, 0, 485, 1280, 150, c("#24526b"), c("#0c2535"))
    for i in range(16):
        y = 492 + i * 8
        half = 26 + i * 11
        img.line(690 - half * 0.45, y, 690 + half * 0.45, y, c("#ffd28a", 55), 2)
    for i in range(36):
        y = 500 + (i % 8) * 14
        x = (i * 113 + 40) % 1160
        img.line(x, y, x + 70 + (i % 4) * 15, y, c("#a8d3df", 78), 2)
    # Greek warships crossing the bay.
    ship(img, 520, 540, 1.15, hull=c("#3f2a1b"), sail=c("#ecdfc1"), stripe=c("#b23a2b"))
    ship(img, 255, 562, 0.85, hull=c("#332317"), sail=c("#e2d2b0"), stripe=c("#a62f23"))
    ship(img, 765, 512, 0.62, hull=c("#3b281a"), sail=c("#eadec4"), stripe=c("#9c2d22"))
    # Foreground hills, rocks and the acropolis shelf.
    noise_surface(img, 0, 560, 1280, 160, c("#3d3a29"), 13, 4)
    img.poly([(0, 565), (310, 535), (620, 575), (900, 548), (1280, 575), (1280, 720), (0, 720)], c("#343623"))
    img.poly([(0, 625), (360, 570), (660, 640), (1030, 605), (1280, 650), (1280, 720), (0, 720)], c("#4c472d"))
    img.poly([(55, 585), (68, 486), (110, 468), (548, 468), (588, 488), (600, 585)], c("#5b5341"))
    img.rect(68, 468, 520, 14, c("#9a8a6a"))
    img.rect(64, 486, 528, 8, c("#74684f"))
    for i in range(7):
        x = 96 + i * 78
        img.rect(x, 500, 9, 72, c("#83745a"))
        img.rect(x + 2, 500, 3, 72, c("#b5a17c"))
        img.rect(x - 4, 494, 17, 7, c("#9d8b68"))
        img.rect(x - 4, 570, 17, 8, c("#72664f"))
    # Great temple on the acropolis.
    temple(img, 316, 360, 1.46, stone=c("#d3c4a0"), shade=c("#897a5d"), roof=c("#a5382b"), columns_count=6, lit=True)
    # Crimson Spartan banners with gold lambdas.
    for bx in (78, 560):
        img.rect(bx, 332, 9, 148, c("#5d4226"))
        img.rect(bx - 15, 350, 39, 92, c("#8e241c"))
        img.rect(bx - 15, 350, 39, 4, c("#e0b357"))
        img.rect(bx - 15, 438, 39, 4, c("#e0b357"))
        img.line(bx - 9, 425, bx + 4, 372, c("#e8bd5c"), 3)
        img.line(bx + 4, 372, bx + 17, 425, c("#e8bd5c"), 3)
        img.disc(bx + 4, 340, 3, 3, c("#f4d27b"))
    # Torches and warm glow.
    for tx, ty in ((130, 512), (520, 512)):
        img.rect(tx - 2, ty, 4, 32, c("#4e3720"))
        soft_glow(img, tx, ty - 5, 26, 34, c("#ffb04e"), 150, 8)
        img.disc(tx, ty - 4, 5, 8, c("#ffe29a", 210), 200)
    # Foreground hoplites guarding the pass.
    for x, y, name, scale, flip in (
            (172, 692, "u_hoplite.bmp", 2.6, False),
            (286, 680, "u_spartiate.bmp", 2.5, True),
            (406, 704, "u_leonidas.bmp", 2.9, False),
            (538, 684, "u_psiloi.bmp", 2.3, False),
            (642, 694, "u_hoplite.bmp", 2.4, True),
            (768, 682, "u_spartiate.bmp", 2.4, False)):
        img.disc(x, y - 8, 34, 10, (0, 0, 0, 95), 95)
        unit_paste(img, name, x, y, scale, flip)
    # Framing olive trees and rocks.
    tree(img, 26, 610, 3.0, c("#2e4a2b"))
    tree(img, 870, 625, 2.6, c("#2c4629"))
    tree(img, 1238, 620, 2.3, c("#2a4227"))
    img.poly([(0, 690), (150, 655), (290, 720), (0, 720)], c("#25261b"))
    img.poly([(850, 720), (1040, 655), (1280, 700), (1280, 720)], c("#23241a"))
    vignette(img, 185)
    img.save_bmp(os.path.join(UI, "ui_bg_main.bmp"))


def make_campaign_background():
    """Bronze-and-stone campaign hall with meander friezes and Spartan banners."""
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 720, c("#100d0b"), c("#342b20"))
    # Stone block wall texture.
    for row in range(0, 720, 46):
        img.rect(0, row, 1280, 2, (10, 8, 7, 90))
        offset = 0 if (row // 46) % 2 == 0 else 48
        for x in range(offset, 1280, 96):
            img.rect(x, row, 2, 46, (10, 8, 7, 70))
    noise_surface(img, 0, 0, 1280, 720, c("#4a3d2c", 38), 38, 8)
    # Warm torch pools and deep vignette walls.
    soft_glow(img, 210, 250, 380, 320, c("#ff9c45"), 55, 8)
    soft_glow(img, 1070, 250, 380, 320, c("#ff9c45"), 55, 8)
    # Top and bottom meander friezes.
    for band_y in (34, 664):
        img.rect(0, band_y, 1280, 22, c("#1b1611"))
        img.rect(0, band_y, 1280, 3, c("#b48645"))
        img.rect(0, band_y + 19, 1280, 3, c("#4f3b22"))
        for x in range(12, 1260, 34):
            img.rect(x, band_y + 6, 18, 2, c("#c79b55"))
            img.rect(x + 16, band_y + 6, 2, 10, c("#c79b55"))
            img.rect(x + 4, band_y + 14, 14, 2, c("#c79b55"))
            img.rect(x - 4, band_y + 6, 2, 10, c("#7c5a30"))
    # Receding colonnade.
    for i, x in enumerate((70, 230, 390, 760, 920, 1080)):
        shade = 0.82 + (i % 3) * 0.08
        stone = (int(118 * shade), int(103 * shade), int(80 * shade))
        dark = (int(66 * shade), int(56 * shade), int(42 * shade))
        column(img, x, 96, 62, 500, stone, dark)
        img.rect(x - 10, 88, 82, 14, (154, 132, 91))
        img.rect(x - 10, 88, 82, 3, (205, 176, 113))
        img.rect(x - 10, 586, 82, 16, (85, 70, 50))
    # Crimson banners with gold lambdas between columns.
    for bx in (318, 836):
        img.rect(bx, 120, 74, 300, c("#701b16"))
        img.rect(bx, 120, 74, 8, c("#d4a654"))
        img.rect(bx, 412, 74, 8, c("#d4a654"))
        img.rect(bx + 4, 130, 3, 282, c("#9f2c22"))
        img.poly([(bx + 37, 182), (bx + 65, 400), (bx + 49, 400), (bx + 37, 276), (bx + 25, 400), (bx + 9, 400)], c("#d9ad58"))
        img.line(bx + 34, 202, bx + 14, 388, c("#f3d486"), 3)
        img.disc(bx + 37, 152, 6, 6, c("#efc66d"))
    # Central dark arch and brazier glow.
    img.rect(548, 190, 184, 410, c("#17130f"))
    img.poly([(548, 190), (640, 112), (732, 190)], c("#241c14"))
    img.poly([(566, 194), (640, 132), (714, 194)], c("#2e2318"))
    soft_glow(img, 640, 350, 130, 195, c("#ffad55"), 68, 10)
    img.rect(618, 412, 44, 188, c("#3a2b1b"))
    soft_glow(img, 640, 398, 64, 42, c("#ffb756"), 120, 8)
    img.disc(640, 390, 22, 20, c("#ffe19a", 190), 175)
    # Polished dark floor.
    img.rect(0, 606, 1280, 114, c("#1a1612"))
    img.rect(0, 606, 1280, 3, c("#86683d"))
    for x in range(0, 1280, 160):
        img.line(x, 610, x - 190, 720, c("#2d241a"), 2)
    for x in range(80, 1280, 160):
        img.line(x, 610, x + 190, 720, c("#2d241a"), 2)
    # Side bronze shields as wall medallions.
    for sx in (80, 1200):
        img.disc(sx, 310, 58, 58, c("#0f0c09"))
        img.disc(sx, 308, 53, 53, c("#b0803a"))
        img.disc(sx, 308, 45, 45, c("#7a1e18"))
        img.poly([(sx, 268), (sx + 24, 354), (sx + 8, 354), (sx, 306), (sx - 8, 354), (sx - 24, 354)], c("#d9ad58"))
    vignette(img, 225)
    img.save_bmp(os.path.join(UI, "ui_bg_campaign.bmp"))


def unit_paste(img, name, x, y, scale=3, flip=False):
    path = os.path.join(ASSETS, "Sprites", "units", name)
    if not os.path.exists(path):
        return
    src = load_bmp(path)
    tw = max(1, int(round(src.w * scale)))
    th = max(1, int(round(src.h * scale)))
    temp = Img(tw, th)
    temp.paste_scaled(src, 0, 0, tw, th)
    if flip:
        temp.px = [list(reversed(row)) for row in temp.px]
    for yy in range(temp.h):
        row = temp.px[yy]
        for xx in range(temp.w):
            p = row[xx]
            if p[3] > 0:
                img.blend(int(x) - temp.w // 2 + xx, int(y) - temp.h + yy, p, p[3])


def building_paste(img, name, x, y, dw=180, dh=180):
    path = os.path.join(ASSETS, "Sprites", "buildings", name)
    if not os.path.exists(path):
        return
    src = load_bmp(path)
    img.paste_scaled(src, x, y, dw, dh)


def make_loading_missions():
    # Egypt: Nile dawn with palace, palms and Egyptian troops
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 500, c("#384b68"), c("#e4b26c"))
    img.disc(1000, 180, 90, 90, c("#ffe6a8", 170), 130)
    mountains(img, 390, 130, c("#7d6f5a"), 31)
    # pyramids
    img.poly([(60, 460), (250, 250), (430, 460)], c("#b88d57"))
    img.poly([(250, 250), (430, 460), (330, 460)], c("#8e6a44"))
    img.poly([(180, 460), (330, 300), (510, 460)], c("#c89b61"))
    img.poly([(330, 300), (510, 460), (420, 460)], c("#9a744a"))
    noise_surface(img, 0, 440, 1280, 280, c("#b58c56"), 14, 9)
    # Nile
    img.poly([(0, 520), (1280, 470), (1280, 560), (0, 610)], c("#3d7a85"))
    for i in range(24):
        img.line(i * 70, 515 + (i % 4) * 16, i * 70 + 50, 513 + (i % 4) * 16, c("#9ac9c9", 110), 2)
    # palace / temple
    temple(img, 880, 250, 1.55, stone=c("#c7ad7a"), shade=c("#8a714d"), roof=c("#b7a06a"), columns_count=5)
    img.rect(760, 506, 320, 10, c("#6e5a3e"))
    img.rect(820, 500, 200, 8, c("#5d4c35"))
    palm(img, 70, 620, 2.1)
    palm(img, 1170, 650, 2.4)
    palm(img, 1220, 590, 1.7)
    for x, name, fl in [(360, "u_nubian_mercenary.bmp", False), (460, "u_pharaohs_guard.bmp", False),
                        (560, "u_inaros.bmp", True), (660, "u_egyptian_archer.bmp", False),
                        (760, "u_priest_of_horus.bmp", False), (980, "u_priest_of_anubis.bmp", True)]:
        unit_paste(img, name, x, 640, 2, fl)
    img.rect(0, 0, 1280, 60, (8, 9, 12, 255))
    img.rect(0, 660, 1280, 60, (8, 9, 12, 255))
    vignette(img, 150)
    img.save_bmp(os.path.join(UI, "ui_loading_egypt.bmp"))

    # Persia: desert sunset with Tachara and Immortals
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 520, c("#28384b"), c("#eaa25d"))
    img.disc(280, 200, 80, 80, c("#ffe0a0", 160), 120)
    mountains(img, 430, 125, c("#796247"), 41)
    noise_surface(img, 0, 420, 1280, 300, c("#ad814d"), 15, 14)
    img.poly([(0, 580), (600, 500), (1280, 560), (1280, 720), (0, 720)], c("#946c3e"))
    building_paste(img, "b_tachara.bmp", 720, 250, 360, 310)
    img.rect(760, 560, 290, 12, c("#6d5332"))
    palm(img, 120, 600, 1.8)
    palm(img, 1210, 620, 1.9)
    for x, name, fl in [(120, "u_immortal.bmp", False), (270, "u_persian_spearman.bmp", False),
                        (430, "u_persian_archer.bmp", True), (560, "u_xerxes.bmp", False),
                        (890, "u_immortal.bmp", True), (1030, "u_persian_slave.bmp", False),
                        (1150, "u_immortal.bmp", False)]:
        unit_paste(img, name, x, 650, 2, fl)
    img.rect(0, 0, 1280, 64, (8, 9, 12, 255))
    img.rect(0, 662, 1280, 58, (8, 9, 12, 255))
    vignette(img, 150)
    img.save_bmp(os.path.join(UI, "ui_loading_persia.bmp"))

    # Sparta: coast with ships, cliffs, temple and red-crested soldiers
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 420, c("#132436"), c("#d58c54"))
    img.disc(1020, 170, 80, 80, c("#ffdd9a", 150), 120)
    mountains(img, 390, 160, c("#34444b"), 51)
    img.rect(0, 410, 1280, 150, c("#2e5d7b"))
    for i in range(30):
        y = 425 + (i % 6) * 16
        img.line((i * 113) % 1200, y, ((i * 113) % 1200) + 90, y, c("#9bc5d8", 95), 2)
    ship(img, 210, 470, 1.25)
    ship(img, 520, 455, 0.9)
    noise_surface(img, 0, 540, 1280, 180, c("#6b6847"), 14, 21)
    img.poly([(0, 560), (390, 505), (760, 590), (1280, 525), (1280, 720), (0, 720)], c("#56543b"))
    img.poly([(430, 520), (900, 520), (1280, 620), (1280, 720), (520, 720)], c("#8e7a58"))
    temple(img, 1030, 280, 1.25, stone=c("#c2b694"), shade=c("#7f755e"), roof=c("#a63a2f"), columns_count=5)
    for x, y in [(760, 540), (850, 600), (610, 620)]:
        img.rect(x, y, 140, 9, c("#4d3b28"))
        img.rect(x + 15, y - 8, 8, 8, c("#ba5a31"))
        img.rect(x + 113, y - 8, 8, 8, c("#ba5a31"))
    for x, name, fl in [(580, "u_hoplite.bmp", False), (700, "u_hoplite.bmp", True),
                        (820, "u_leonidas.bmp", False), (940, "u_psiloi.bmp", False),
                        (1060, "u_spartiate.bmp", True), (1170, "u_persian_archer.bmp", False)]:
        unit_paste(img, name, x, 650, 2, fl)
    img.rect(0, 0, 1280, 64, (8, 9, 12, 255))
    img.rect(0, 662, 1280, 58, (8, 9, 12, 255))
    vignette(img, 160)
    img.save_bmp(os.path.join(UI, "ui_loading_thermopylae.bmp"))


def make_portraits():
    os.makedirs(UI, exist_ok=True)
    for folder, prefix in (("units", "u_"), ("buildings", "b_")):
        base = os.path.join(ASSETS, "Sprites", folder)
        for fn in sorted(os.listdir(base)):
            if not fn.endswith(".bmp") or fn.startswith("ui_") or fn.endswith("_sheet.bmp"):
                continue
            src = load_bmp(os.path.join(base, fn))
            size = 96
            img = Img(size, size)
            # Deep umber-crimson gradient with a bronze sunburst behind the subject.
            vgrad(img, 0, 0, size, size, c("#3b2019"), c("#0d0a08"))
            cx = cy = size / 2.0
            for i in range(18):
                ang = i * math.pi / 9.0
                ex = cx + math.cos(ang) * 92
                ey = cy + math.sin(ang) * 92
                img.poly([(cx, cy), (cx + math.cos(ang - 0.10) * 92, cy + math.sin(ang - 0.10) * 92), (ex, ey)], c("#e3b45c", 18), 18)
            img.disc(cx, cy + 2, 46, 46, c("#120d0b", 200), 200)
            for y in range(size):
                for x in range(size):
                    d = math.sqrt((x - cx + 0.5) ** 2 + (y - cy + 0.5) ** 2)
                    if d <= 40:
                        img.blend(x, y, c("#7a2319", 95), int(95 * (1 - d / 40.0)))
                    elif 42.0 <= d <= 44.5:
                        img.blend(x, y, c("#d9aa52", 165), 165)
                    elif 44.5 < d <= 46.5:
                        img.blend(x, y, c("#5e3d1d", 180), 180)
            # Subtle marble floor band under the subject.
            img.rect(8, 78, size - 16, 14, c("#100b08", 155))
            img.rect(8, 78, size - 16, 1, c("#8a6535", 150))
            fit = 72
            ratio = fit / float(max(src.w, src.h))
            dw, dh = max(1, int(round(src.w * ratio))), max(1, int(round(src.h * ratio)))
            dx, dy = (size - dw) // 2, (size - dh) // 2
            # Drop shadow behind the sprite.
            for y in range(dh):
                for x in range(dw):
                    csrc = src.px[min(src.h - 1, int(y * src.h / dh))][min(src.w - 1, int(x * src.w / dw))]
                    if csrc[3] > 0:
                        img.blend(dx + x + 2, dy + y + 2, (0, 0, 0, 105), 105)
            img.paste_scaled(src, dx, dy, dw, dh)
            # Layered bronze/gold frame with corner rivets and a crimson inner bevel.
            img.rect(0, 0, size, 5, c("#5b3c1d"))
            img.rect(0, 1, size, 3, c("#c8964a"))
            img.rect(1, 1, size - 2, 1, c("#f4d896"))
            img.rect(0, size - 5, size, 5, c("#2a1c0f"))
            img.rect(0, size - 3, size, 2, c("#735126"))
            img.rect(0, 0, 5, size, c("#6b4823"))
            img.rect(1, 1, 3, size - 2, c("#b88743"))
            img.rect(1, 1, 1, size - 2, c("#e4c17c"))
            img.rect(size - 5, 0, 5, size, c("#2c1e10"))
            img.rect(size - 3, 0, 2, size, c("#755226"))
            img.rect(size - 1, 0, 1, size, c("#120d08"))
            img.rect(5, 4, size - 10, 1, c("#0b0705", 175))
            img.rect(5, size - 6, size - 10, 1, c("#c28d43", 160))
            img.rect(4, 5, 1, size - 10, c("#0b0705", 150))
            img.rect(size - 6, 5, 1, size - 10, c("#d7a75b", 130))
            for rx, ry in ((2, 2), (size - 6, 2), (2, size - 6), (size - 6, size - 6)):
                img.rect(rx, ry, 4, 4, c("#3a2713"))
                img.rect(rx, ry, 3, 3, c("#f0ce84"))
                img.rect(rx + 1, ry + 1, 1, 1, c("#7b5628"))
            img.save_bmp(os.path.join(UI, "ui_p_" + fn))


class IconPen:
    """Supersampled vector-style drawing surface for procedural icons and emblems."""

    def __init__(self, logical_size=32, scale=4):
        self.logical_size = logical_size
        self.SCALE = scale
        self.size = self.logical_size * self.SCALE
        self.img = Img(self.size, self.size)

    def _color(self, col, a=255):
        col = norm(col)
        return (col[0], col[1], col[2], min(col[3], a) if a < 255 else col[3])

    def _blend_px(self, x, y, col):
        if x < 0 or y < 0 or x >= self.size or y >= self.size:
            return
        sr, sg, sb, sa = col
        if sa <= 0:
            return
        if sa >= 255:
            self.img.px[y][x] = (sr, sg, sb, 255)
            return
        dr, dg, db, da = self.img.px[y][x]
        sf = sa / 255.0
        df = da / 255.0
        oa = sf + df * (1.0 - sf)
        if oa <= 0.0001:
            return
        r = (sr * sf + dr * df * (1.0 - sf)) / oa
        g = (sg * sf + dg * df * (1.0 - sf)) / oa
        b = (sb * sf + db * df * (1.0 - sf)) / oa
        self.img.px[y][x] = (int(round(r)), int(round(g)), int(round(b)), int(round(oa * 255)))

    def _s(self, v):
        return v * self.SCALE

    def rect(self, x, y, w, h, col, radius=0.0):
        col = norm(col)
        if w <= 0 or h <= 0:
            return
        x0, y0, x1, y1 = self._s(x), self._s(y), self._s(x + w), self._s(y + h)
        r = self._s(min(radius, w * 0.5, h * 0.5))
        ix0, iy0, ix1, iy1 = int(math.floor(x0)), int(math.floor(y0)), int(math.ceil(x1)), int(math.ceil(y1))
        for py in range(max(0, iy0), min(self.size, iy1)):
            cy = py + 0.5
            for px in range(max(0, ix0), min(self.size, ix1)):
                cx = px + 0.5
                if cx < x0 or cx > x1 or cy < y0 or cy > y1:
                    continue
                if r > 0:
                    qx = min(max(cx, x0 + r), x1 - r)
                    qy = min(max(cy, y0 + r), y1 - r)
                    if (cx - qx) ** 2 + (cy - qy) ** 2 > r * r:
                        continue
                self._blend_px(px, py, col)

    def disc(self, cx, cy, rx, ry, col, a=255):
        col = self._color(col, a)
        cx, cy, rx, ry = self._s(cx), self._s(cy), self._s(rx), self._s(ry)
        if rx <= 0 or ry <= 0:
            return
        for py in range(max(0, int(math.floor(cy - ry))), min(self.size, int(math.ceil(cy + ry)) + 1)):
            yy = (py + 0.5 - cy) / ry
            for px in range(max(0, int(math.floor(cx - rx))), min(self.size, int(math.ceil(cx + rx)) + 1)):
                xx = (px + 0.5 - cx) / rx
                if xx * xx + yy * yy <= 1.0:
                    self._blend_px(px, py, col)

    def ring(self, cx, cy, r, thick, col, a=255, start=0.0, end=360.0):
        col = self._color(col, a)
        cx, cy, r, thick = self._s(cx), self._s(cy), self._s(r), self._s(thick)
        inner = max(0.0, r - thick * 0.5)
        outer = r + thick * 0.5
        full = abs((end - start) - 360.0) < 0.01
        for py in range(max(0, int(math.floor(cy - outer))), min(self.size, int(math.ceil(cy + outer)) + 1)):
            for px in range(max(0, int(math.floor(cx - outer))), min(self.size, int(math.ceil(cx + outer)) + 1)):
                dx = px + 0.5 - cx
                dy = py + 0.5 - cy
                d = math.sqrt(dx * dx + dy * dy)
                if d < inner or d > outer:
                    continue
                if not full:
                    ang = math.degrees(math.atan2(dy, dx)) % 360.0
                    lo = start % 360.0
                    span = (end - start) % 360.0
                    rel = (ang - lo) % 360.0
                    if rel > span:
                        continue
                self._blend_px(px, py, col)

    def line(self, x0, y0, x1, y1, width, col, a=255):
        col = self._color(col, a)
        ax, ay, bx, by, hw = self._s(x0), self._s(y0), self._s(x1), self._s(y1), self._s(width) * 0.5
        dx, dy = bx - ax, by - ay
        length2 = dx * dx + dy * dy
        for py in range(max(0, int(math.floor(min(ay, by) - hw - 1))), min(self.size, int(math.ceil(max(ay, by) + hw + 1)))):
            for px in range(max(0, int(math.floor(min(ax, bx) - hw - 1))), min(self.size, int(math.ceil(max(ax, bx) + hw + 1)))):
                cx, cy = px + 0.5, py + 0.5
                t = 0.0 if length2 == 0 else max(0.0, min(1.0, ((cx - ax) * dx + (cy - ay) * dy) / length2))
                qx, qy = ax + t * dx, ay + t * dy
                if (cx - qx) ** 2 + (cy - qy) ** 2 <= hw * hw:
                    self._blend_px(px, py, col)

    def polyline(self, pts, width, col):
        for i in range(len(pts) - 1):
            self.line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], width, col)
        if len(pts) > 2:
            self.line(pts[-1][0], pts[-1][1], pts[0][0], pts[0][1], width, col)

    def poly(self, pts, col, a=255):
        col = self._color(col, a)
        spts = [(self._s(px), self._s(py)) for px, py in pts]
        ys = [p[1] for p in spts]
        for py in range(max(0, int(math.floor(min(ys)))), min(self.size, int(math.ceil(max(ys))) + 1)):
            cy = py + 0.5
            xs = []
            for i in range(len(spts)):
                x1, y1 = spts[i]
                x2, y2 = spts[(i + 1) % len(spts)]
                if (y1 <= cy < y2) or (y2 <= cy < y1):
                    xs.append(x1 + (cy - y1) * (x2 - x1) / (y2 - y1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for px in range(max(0, int(math.floor(xs[i]))), min(self.size, int(math.ceil(xs[i + 1])) + 1)):
                    if xs[i] <= px + 0.5 <= xs[i + 1]:
                        self._blend_px(px, py, col)

    def shape(self, pts, fill, outline=None, outline_width=1.0):
        if outline is not None:
            # Draw a slightly expanded silhouette first so the shape reads cleanly on any background.
            cx = sum(p[0] for p in pts) / len(pts)
            cy = sum(p[1] for p in pts) / len(pts)
            outer = []
            for x, y in pts:
                dx, dy = x - cx, y - cy
                d = max(0.001, math.hypot(dx, dy))
                outer.append((x + dx / d * outline_width, y + dy / d * outline_width))
            self.poly(outer, outline)
            self.polyline(outer, outline_width, outline)
        self.poly(pts, fill)

    def star(self, cx, cy, points, outer, inner, col, rotation=-90.0, outline=None):
        pts = []
        for i in range(points * 2):
            ang = math.radians(rotation + i * 180.0 / points)
            r = outer if i % 2 == 0 else inner
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        self.shape(pts, col, outline, 1.0 if outline else 0.0)

    def finish(self):
        out = Img(self.logical_size, self.logical_size)
        s = self.SCALE
        for by in range(self.logical_size):
            for bx in range(self.logical_size):
                ra = ga = ba = aa = 0.0
                for yy in range(s):
                    row = self.img.px[by * s + yy]
                    for xx in range(s):
                        r, g, b, a = row[bx * s + xx]
                        if a:
                            af = a / 255.0
                            ra += r * af
                            ga += g * af
                            ba += b * af
                            aa += af
                if aa > 0.0001:
                    out.px[by][bx] = (int(round(ra / aa)), int(round(ga / aa)), int(round(ba / aa)), int(round(aa * 255.0 / (s * s))))
                else:
                    out.px[by][bx] = (0, 0, 0, 0)
        return out


def draw_icon(name, p):
    # Ancient Wars palette: antique gold/bronze, crimson lacquer, dark iron and parchment.
    gold = c("#f5c84f"); gold_hi = c("#fff2b2"); gold_dk = c("#a9701b"); gold_sh = c("#4a2e0a")
    bronze = c("#c18e47"); bronze_dk = c("#735023"); bronze_hi = c("#f0cb88")
    wood = c("#b97838"); wood_dk = c("#673c18"); wood_hi = c("#e6ad6c")
    steel = c("#d3dce2"); steel_hi = c("#f8fcff"); steel_dk = c("#6d7d88"); steel_sh = c("#252e36")
    cream = c("#f7eed9"); parchment = c("#e7d6b2"); parch_dk = c("#ac966d")
    blue = c("#3d78b8"); blue_hi = c("#92c8f4"); blue_dk = c("#1e426b"); blue_sh = c("#102338")
    red = c("#c93629"); red_hi = c("#ff8464"); red_dk = c("#741c16"); red_sh = c("#3b0e0b")
    green = c("#64ad55"); green_hi = c("#b7e69b"); green_dk = c("#346a30")
    ink = c("#17110c"); shadow = (0, 0, 0, 140)

    def sword(cx, cy, length=19.0, angle=-45.0, blade_w=3.4, guard=7.0, grip=6.0, blade=steel, hilt=gold, outline=steel_sh):
        a = math.radians(angle)
        dx, dy = math.cos(a), math.sin(a)
        nx, ny = -dy, dx
        tip = (cx + dx * length * 0.55, cy + dy * length * 0.55)
        base = (cx - dx * length * 0.38, cy - dy * length * 0.38)
        w = blade_w * 0.5
        pts = [tip,
               (base[0] + nx * w, base[1] + ny * w),
               (base[0] - nx * w, base[1] - ny * w)]
        p.shape(pts, blade, outline, 0.9)
        p.line(base[0] + nx * w * 0.55, base[1] + ny * w * 0.55, tip[0] - dx * 1.2, tip[1] - dy * 1.2, 0.8, steel_hi)
        guard_base = (base[0] - dx * 0.3, base[1] - dy * 0.3)
        p.line(guard_base[0] + nx * guard * 0.5, guard_base[1] + ny * guard * 0.5,
               guard_base[0] - nx * guard * 0.5, guard_base[1] - ny * guard * 0.5, 2.3, outline)
        p.line(guard_base[0] + nx * guard * 0.5, guard_base[1] + ny * guard * 0.5,
               guard_base[0] - nx * guard * 0.5, guard_base[1] - ny * guard * 0.5, 1.4, hilt)
        grip_end = (guard_base[0] - dx * grip, guard_base[1] - dy * grip)
        p.line(guard_base[0], guard_base[1], grip_end[0], grip_end[1], 2.5, ink)
        p.line(guard_base[0], guard_base[1], grip_end[0], grip_end[1], 1.5, wood)
        p.disc(grip_end[0], grip_end[1], 1.7, 1.7, hilt)
        p.disc(grip_end[0] - dx * 0.5, grip_end[1] - dy * 0.5, 0.7, 0.7, gold_hi)

    def shield(cx, cy, w=17.0, h=19.0, fill=blue, edge=bronze, boss=gold, emblem=None):
        top = cy - h * 0.5
        pts = [(cx - w * 0.5, top + 1.0), (cx, top), (cx + w * 0.5, top + 1.0),
               (cx + w * 0.46, cy + h * 0.12), (cx, cy + h * 0.5), (cx - w * 0.46, cy + h * 0.12)]
        p.shape(pts, edge, ink, 1.2)
        inner = [(cx - w * 0.37, top + 2.4), (cx, top + 1.5), (cx + w * 0.37, top + 2.4),
                 (cx + w * 0.32, cy + h * 0.10), (cx, cy + h * 0.39), (cx - w * 0.32, cy + h * 0.10)]
        p.poly(inner, fill)
        p.line(cx - w * 0.30, top + 3.2, cx - w * 0.26, cy + h * 0.06, 0.8, (255, 255, 255, 70))
        p.disc(cx, cy - h * 0.02, 3.1, 3.1, gold_sh)
        p.disc(cx, cy - h * 0.05, 2.6, 2.6, boss)
        p.disc(cx - 0.8, cy - h * 0.09, 0.9, 0.9, gold_hi)
        if emblem == "lambda":
            p.line(cx - 2.4, cy + 3.4, cx, cy - 3.0, 1.7, cream)
            p.line(cx, cy - 3.0, cx + 2.6, cy + 3.4, 1.7, cream)

    def filled_disc_badge(cx, cy, r, fill, edge, light=None, dark=None):
        p.disc(cx + 0.5, cy + 0.8, r + 0.7, r + 0.7, shadow)
        p.disc(cx, cy, r + 1.0, r + 1.0, edge)
        p.disc(cx, cy, r, r, fill)
        if dark:
            p.ring(cx, cy, r - 1.5, 1.5, dark, 180, 25, 165)
        if light:
            p.disc(cx - r * 0.34, cy - r * 0.36, r * 0.28, r * 0.22, light, 150)

    # ---- Resources -------------------------------------------------------
    if name == "gold":
        # Struck Spartan gold coin with embossed lambda and beaded rim.
        filled_disc_badge(16, 16, 12.8, gold, gold_sh, gold_hi, gold_dk)
        p.ring(16, 16, 10.9, 1.1, gold_dk, 235)
        p.ring(16, 16, 9.0, 0.6, gold_hi, 185, 200, 340)
        p.poly([(16.0, 10.2), (19.8, 21.6), (17.7, 21.6), (16.0, 15.8), (14.3, 21.6), (12.2, 21.6)], gold_dk)
        p.polyline([(15.6, 11.8), (12.7, 20.4)], 0.8, gold_hi)
        p.polyline([(16.4, 11.8), (18.9, 20.0)], 0.7, c("#7b4e12"))
        for a in range(0, 360, 45):
            ang = math.radians(a + 22.5)
            p.disc(16 + math.cos(ang) * 11.9, 16 + math.sin(ang) * 11.9, 0.75, 0.75, gold_hi, 220)
    elif name == "wood":
        # Stacked logs with end rings.
        for yy, off in ((22.0, 0.0), (16.4, 1.2), (20.0, -7.0)):
            p.rect(6.0 + off, yy - 3.2, 19.0, 6.4, wood_dk, 3.0)
            p.rect(6.5 + off, yy - 2.7, 18.0, 4.9, wood, 2.4)
            p.rect(8.0 + off, yy - 2.3, 14.0, 1.1, wood_hi, 0.5)
            p.disc(6.9 + off, yy, 3.2, 3.2, wood_dk)
            p.disc(6.9 + off, yy, 2.3, 2.3, wood_hi)
            p.ring(6.9 + off, yy, 1.1, 0.55, wood_dk)
    elif name == "food":
        # Terracotta amphora with golden wheat sprigs.
        p.line(24.0, 27.0, 22.2, 7.0, 1.3, gold_sh)
        p.line(24.0, 27.0, 22.2, 7.0, 0.8, gold_dk)
        for i in range(5):
            yy = 9.5 + i * 3.2
            p.disc(20.8 - i * 0.15, yy, 1.6, 0.9, gold)
            p.disc(23.4 - i * 0.15, yy + 1.4, 1.6, 0.9, gold_hi)
        p.disc(22.2, 6.0, 1.1, 1.7, gold_hi)
        body = [(10.0, 11.0), (20.0, 11.0), (21.6, 13.8), (20.2, 16.6), (22.0, 22.0),
                (20.0, 26.4), (17.4, 28.0), (12.6, 28.0), (10.0, 26.4), (8.0, 22.0),
                (9.8, 16.6), (8.4, 13.8)]
        p.shape(body, c("#b85d35"), ink, 1.1)
        p.poly([(10.8, 12.5), (13.2, 12.5), (12.2, 25.4), (10.4, 25.2), (9.3, 21.4), (11.0, 16.5)], c("#e28d5b"), 160)
        p.poly([(17.6, 12.8), (20.0, 14.4), (19.2, 21.4), (17.4, 25.6), (15.4, 25.6), (18.0, 18.2)], c("#7b331b"), 135)
        p.rect(8.6, 8.8, 12.8, 3.0, ink, 1.1)
        p.rect(9.5, 9.2, 11.0, 1.9, bronze_hi, 0.8)
        p.rect(10.0, 26.4, 12.0, 2.8, ink, 0.9)
        p.rect(10.9, 26.7, 10.2, 1.8, bronze, 0.6)
        p.ring(8.4, 15.4, 3.0, 1.5, ink, 255, 115, 265)
        p.ring(8.4, 15.4, 3.0, 0.8, bronze, 255, 115, 265)
        p.ring(21.6, 15.4, 3.0, 1.5, ink, 255, 275, 425)
        p.ring(21.6, 15.4, 3.0, 0.8, bronze, 255, 275, 425)
        p.line(10.2, 20.0, 19.8, 20.0, 0.9, gold)
    elif name == "pop":
        # Crested hoplite helmet badge for population.
        filled_disc_badge(16, 16, 12.7, blue_dk, blue_sh, None, blue_sh)
        p.ring(16, 16, 10.6, 0.8, bronze)
        p.shape([(13.6, 5.0), (17.0, 3.8), (20.5, 5.4), (22.0, 9.0), (20.0, 11.0),
                 (18.0, 8.0), (13.6, 8.0), (10.5, 10.6), (9.0, 8.4), (10.5, 6.0)], red, red_sh, 0.8)
        p.polyline([(11.4, 7.6), (14.0, 5.6), (18.0, 5.2), (20.5, 8.0)], 0.9, red_hi)
        p.shape([(10.0, 12.0), (16.0, 8.0), (22.0, 12.0), (24.2, 17.0), (22.5, 23.0),
                 (19.0, 26.0), (17.5, 21.0), (16.0, 19.0), (14.5, 21.0), (13.0, 26.0),
                 (9.5, 23.0), (7.8, 17.0)], ink, ink, 1.0)
        p.shape([(11.0, 12.4), (16.0, 9.0), (21.0, 12.4), (22.9, 17.0), (21.5, 22.0),
                 (19.3, 24.2), (18.0, 19.5), (16.0, 17.3), (14.0, 19.5), (12.7, 24.2),
                 (10.5, 22.0), (9.1, 17.0)], bronze, bronze_dk, 0.8)
        p.poly([(11.5, 12.5), (16.0, 9.5), (15.0, 15.5), (10.4, 16.5)], bronze_hi, 160)
        p.poly([(20.0, 13.0), (22.0, 17.5), (21.0, 22.0), (18.5, 18.5)], bronze_dk, 110)
        p.poly([(12.4, 15.3), (15.0, 15.8), (14.2, 17.8), (11.0, 17.0)], ink)
        p.poly([(19.6, 15.3), (17.0, 15.8), (17.8, 17.8), (21.0, 17.0)], ink)
        p.line(16.0, 15.8, 16.0, 21.0, 1.5, ink)
        p.line(15.0, 10.0, 15.8, 15.0, 0.7, gold_hi, 150)

    # ---- Combat and orders ----------------------------------------------
    elif name == "attack":
        sword(16.0, 16.0, 21.0, -45.0, 3.8, 7.6, 5.0)
        p.line(5.0, 21.0, 9.0, 25.0, 1.3, red, )
        p.line(8.0, 26.5, 13.0, 26.5, 1.2, red_hi, )
    elif name == "attack_move":
        p.line(4.0, 25.5, 12.0, 25.5, 2.2, red)
        p.shape([(12.5, 21.0), (20.0, 25.5), (12.5, 30.0)], red, red_sh, 0.8)
        sword(17.5, 13.5, 17.0, -50.0, 3.2, 6.4, 4.4)
    elif name == "stop":
        p.rect(5.5, 5.5, 21.0, 21.0, red_sh, 5.0)
        p.rect(6.5, 6.0, 19.0, 19.0, red_dk, 4.5)
        p.rect(8.0, 7.0, 16.0, 15.5, red, 3.5)
        p.rect(9.0, 8.0, 14.0, 2.0, red_hi, 1.0, )
        p.rect(11.2, 11.0, 9.6, 9.6, ink, 1.5)
        p.rect(12.4, 12.2, 7.2, 7.2, cream, 1.0)
    elif name == "patrol":
        # Looping route arrows with waypoint dots.
        p.ring(16, 16, 9.0, 2.4, gold_sh)
        p.ring(16, 16, 9.0, 1.4, gold)
        p.ring(16, 16, 9.0, 0.5, gold_hi, 120, 190, 320)
        p.shape([(14.0, 17.0), (20.5, 14.4), (18.2, 21.4)], gold, gold_sh, 0.9)
        p.shape([(18.0, 15.0), (11.5, 17.6), (13.8, 10.6)], blue, blue_sh, 0.9)
        p.disc(8.0, 22.5, 2.1, 2.1, ink)
        p.disc(8.0, 22.5, 1.5, 1.5, cream)
        p.disc(24.0, 9.5, 2.1, 2.1, ink)
        p.disc(24.0, 9.5, 1.5, 1.5, cream)
    elif name.startswith("stance"):
        if name.endswith("aggressive"):
            shield(16, 16, 17.0, 19.0, red, bronze, gold)
            p.line(11.0, 21.0, 21.0, 10.0, 2.2, cream)
            p.shape([(19.0, 8.0), (24.5, 10.0), (21.0, 14.0)], cream, ink, 0.7)
            p.line(9.0, 12.0, 12.0, 15.0, 1.0, red_hi, )
        elif name.endswith("defensive"):
            shield(16, 16, 17.0, 19.0, blue, bronze, gold)
            p.line(16.0, 8.5, 16.0, 22.0, 1.4, cream, 180)
            p.line(10.8, 13.0, 21.2, 13.0, 1.4, cream, 180)
        elif name.endswith("hold"):
            # Fortified tower: hold the position.
            p.rect(7.0, 12.0, 18.0, 15.0, gold_sh, 1.5)
            p.rect(8.5, 13.0, 15.0, 12.5, bronze, 1.0)
            for i in range(3):
                p.rect(8.5 + i * 6.0, 8.0, 4.2, 5.2, gold_sh, 0.6)
                p.rect(9.2 + i * 6.0, 8.6, 2.8, 4.2, gold, 0.4)
            p.rect(9.0, 14.5, 14.0, 2.0, bronze_hi, 0.6)
            p.rect(13.0, 19.0, 6.0, 6.5, ink, 1.5)
            p.rect(14.0, 20.0, 4.0, 5.5, wood_dk, 1.0)
            p.line(16.0, 8.0, 16.0, 5.0, 1.4, gold)
            p.shape([(16.0, 3.0), (22.0, 4.6), (16.0, 7.4)], red, red_sh, 0.7)
        else:
            # Passive: muted shield with a lowered blade and green leaf.
            shield(16, 16, 17.0, 19.0, steel_dk, bronze_dk, bronze)
            p.line(10.5, 16.0, 21.5, 16.0, 2.2, ink, )
            p.line(10.5, 16.0, 21.5, 16.0, 1.3, cream, )
            p.line(12.0, 23.5, 24.0, 23.5, 1.5, green_dk)
            p.shape([(19.0, 23.0), (22.0, 18.0), (25.0, 23.0)], green, green_dk, 0.7)
    elif name.startswith("formation"):
        if name.endswith("line"):
            for x in (7.0, 13.0, 19.0, 25.0):
                p.disc(x, 15.5, 3.6, 3.6, gold_sh)
                p.disc(x, 15.0, 2.9, 2.9, gold)
                p.disc(x - 0.8, 14.2, 0.9, 0.9, gold_hi)
            p.line(4.5, 22.5, 27.5, 22.5, 2.2, ink)
            p.line(4.5, 22.0, 27.5, 22.0, 1.4, cream)
        elif name.endswith("column"):
            for y in (7.0, 13.0, 19.0, 25.0):
                p.disc(16.0, y, 3.6, 3.6, gold_sh)
                p.disc(16.0, y - 0.4, 2.9, 2.9, gold)
                p.disc(15.2, y - 1.2, 0.9, 0.9, gold_hi)
            p.line(8.0, 4.5, 8.0, 27.5, 2.2, ink)
            p.line(7.5, 4.5, 7.5, 27.5, 1.4, cream)
        else:
            p.ring(16, 16, 11.2, 1.2, ink, 160)
            p.ring(16, 16, 11.2, 0.7, bronze)
            for x, y in ((8.5, 9.0), (16.0, 6.0), (23.5, 10.5), (10.0, 20.0), (17.5, 16.5), (23.0, 22.5)):
                p.disc(x, y, 2.5, 2.5, gold_sh)
                p.disc(x, y - 0.3, 1.9, 1.9, gold)
                p.disc(x - 0.5, y - 0.8, 0.6, 0.6, gold_hi)

    # ---- Economy and production actions ---------------------------------
    elif name == "build":
        # Hammer over foundation stones.
        p.line(15.5, 26.5, 24.0, 14.0, 3.6, ink)
        p.line(15.5, 26.5, 24.0, 14.0, 2.3, wood)
        p.shape([(15.0, 8.5), (22.0, 5.0), (28.0, 10.0), (23.0, 15.5), (18.5, 13.0)], steel, steel_sh, 1.0)
        p.line(18.0, 8.5, 24.5, 11.5, 1.0, steel_hi)
        p.rect(4.5, 24.0, 12.0, 4.2, ink, 1.2)
        p.rect(5.5, 23.2, 10.2, 3.0, bronze)
        p.rect(11.0, 20.0, 8.0, 3.2, ink, 0.9)
        p.rect(11.8, 19.2, 6.4, 2.3, bronze_hi)
    elif name == "repair":
        # Stone block, wooden mallet, iron chisel and green repair plus.
        p.shape([(5.0, 21.8), (18.0, 19.4), (27.0, 21.4), (15.0, 24.4)], ink, ink, 0.8)
        p.poly([(6.5, 21.8), (18.0, 20.2), (25.5, 21.6), (15.0, 23.7)], parchment)
        p.poly([(6.5, 21.8), (15.0, 23.7), (15.0, 27.0), (6.5, 25.0)], parch_dk)
        p.poly([(15.0, 23.7), (25.5, 21.6), (25.5, 25.0), (15.0, 27.0)], bronze_dk)
        p.line(6.5, 25.0, 15.0, 27.0, 0.7, cream, 170)
        p.line(15.0, 27.0, 25.5, 25.0, 0.7, cream, 120)
        p.line(10.0, 22.0, 20.5, 5.0, 3.2, ink)
        p.line(10.0, 22.0, 20.5, 5.0, 1.8, wood)
        p.line(10.4, 21.2, 20.4, 5.6, 0.6, wood_hi, 170)
        p.shape([(17.5, 3.5), (24.5, 2.0), (27.0, 7.5), (20.5, 10.5)], steel, steel_sh, 1.0)
        p.line(19.0, 5.0, 24.5, 3.8, 0.7, steel_hi)
        p.line(7.0, 16.0, 16.5, 25.0, 3.0, ink)
        p.line(7.0, 16.0, 16.5, 25.0, 1.6, steel)
        p.shape([(14.0, 23.0), (18.0, 27.0), (20.0, 25.0), (16.0, 21.0)], gold, gold_sh, 0.8)
        p.disc(7.5, 10.0, 5.0, 5.0, ink)
        p.disc(7.5, 10.0, 4.2, 4.2, green)
        p.rect(6.7, 7.7, 1.8, 4.6, cream, 0.4)
        p.rect(5.3, 9.1, 4.6, 1.8, cream, 0.4)
    elif name == "gather":
        # Woven harvest basket with ripe wheat stalks.
        for dx, top_y in ((10.5, 8.0), (16.0, 5.0), (21.5, 7.5)):
            p.line(16.0, 18.0, dx, top_y, 2.0, ink)
            p.line(16.0, 18.0, dx, top_y, 1.1, gold_dk)
            for i in range(4):
                yy = top_y + 1.5 + i * 2.7
                xx = 16.0 + (dx - 16.0) * (i / 4.0)
                p.disc(xx - 1.4, yy, 1.6, 0.85, gold)
                p.disc(xx + 1.4, yy + 0.9, 1.6, 0.85, gold_hi)
        p.shape([(6.0, 16.5), (26.0, 16.5), (23.0, 27.0), (9.0, 27.0)], wood_dk, ink, 1.2)
        p.shape([(7.4, 17.8), (24.6, 17.8), (22.2, 25.8), (9.8, 25.8)], wood)
        p.rect(7.6, 18.2, 16.8, 2.0, wood_hi, 0.6)
        for xx in (10.0, 13.0, 16.0, 19.0, 22.0):
            p.line(xx, 20.8, xx + 0.6, 25.2, 0.7, wood_dk, 190)
        p.rect(6.4, 16.0, 19.2, 2.0, bronze, 0.7)
        p.rect(7.2, 16.2, 17.6, 0.8, bronze_hi)
    elif name == "hunt":
        # Bow, string and arrow.
        p.ring(10.5, 16.0, 10.0, 2.2, ink, 255, 285, 75)
        p.ring(10.5, 16.0, 10.0, 1.2, wood)
        p.line(13.0, 8.0, 13.0, 24.0, 0.7, cream, )
        p.line(4.0, 16.0, 26.0, 16.0, 2.2, ink)
        p.line(4.0, 16.0, 26.0, 16.0, 1.4, cream)
        p.shape([(26.0, 16.0), (21.0, 12.8), (21.5, 16.0), (21.0, 19.2)], red, red_sh, 0.8)
        p.line(4.0, 16.0, 7.5, 13.2, 1.2, blue)
        p.line(4.0, 16.0, 7.5, 18.8, 1.2, blue)
    elif name == "axe":
        # Woodcutter axe with a steel bearded blade and wooden haft.
        p.line(6.5, 27.5, 22.0, 7.0, 4.6, ink)
        p.line(6.5, 27.5, 22.0, 7.0, 2.9, wood)
        p.line(7.6, 25.9, 21.2, 7.8, 0.9, wood_hi, 180)
        p.shape([(18.6, 3.6), (27.0, 5.2), (29.4, 14.0), (24.6, 20.4), (20.4, 15.2), (22.4, 9.0)], steel_sh, ink, 1.1)
        p.shape([(20.0, 5.5), (25.8, 6.8), (27.6, 13.4), (24.2, 17.8), (21.7, 14.0), (23.3, 9.5)], steel)
        p.poly([(24.8, 8.0), (26.4, 12.2), (24.5, 15.4), (23.1, 10.5)], steel_hi, 150)
        p.line(20.1, 5.5, 26.0, 6.8, 0.9, steel_hi)
    elif name == "move":
        # Four-way movement compass arrows.
        p.line(16.0, 5.5, 16.0, 26.5, 4.4, ink)
        p.line(5.5, 16.0, 26.5, 16.0, 4.4, ink)
        p.line(16.0, 5.5, 16.0, 26.5, 2.5, gold)
        p.line(5.5, 16.0, 26.5, 16.0, 2.5, gold)
        p.shape([(16.0, 2.0), (21.0, 8.0), (16.0, 6.5), (11.0, 8.0)], gold, gold_sh, 0.8)
        p.shape([(16.0, 30.0), (21.0, 24.0), (16.0, 25.5), (11.0, 24.0)], gold, gold_sh, 0.8)
        p.shape([(2.0, 16.0), (8.0, 11.0), (6.5, 16.0), (8.0, 21.0)], gold, gold_sh, 0.8)
        p.shape([(30.0, 16.0), (24.0, 11.0), (25.5, 16.0), (24.0, 21.0)], gold, gold_sh, 0.8)
        p.disc(16.0, 16.0, 3.0, 3.0, ink)
        p.disc(16.0, 16.0, 2.0, 2.0, gold_hi)
    elif name == "mount":
        # Horse head with mane and golden bridle.
        p.shape([(8.5, 27.0), (9.5, 17.0), (12.0, 9.5), (13.0, 3.8), (15.6, 8.6), (17.2, 4.4), (20.2, 9.8), (24.8, 14.0), (26.2, 20.0), (25.0, 25.0), (20.0, 22.0), (16.0, 20.0), (13.8, 27.0)], ink, ink, 1.0)
        p.shape([(10.2, 25.8), (11.0, 17.5), (13.2, 11.2), (13.8, 6.8), (15.0, 9.4), (17.6, 11.0), (23.2, 15.0), (24.4, 19.6), (23.4, 22.6), (19.2, 20.6), (14.5, 18.8), (12.5, 25.8)], wood)
        p.polyline([(13.6, 9.4), (12.4, 14.0), (12.8, 19.0), (15.0, 22.0)], 1.7, wood_dk)
        p.poly([(14.0, 10.0), (14.8, 14.2), (13.2, 16.5), (12.3, 12.6)], wood_hi, 150)
        p.disc(21.2, 16.2, 1.25, 1.25, ink)
        p.disc(21.2, 16.2, 0.62, 0.62, cream)
        p.line(17.2, 19.4, 23.4, 20.6, 1.0, gold)
        p.line(17.8, 21.0, 22.8, 23.0, 0.8, gold_dk)
    elif name == "embark":
        # Ship hull, sail and boarding arrow.
        p.shape([(4.0, 20.8), (27.0, 20.8), (23.6, 27.4), (8.0, 27.4)], wood_dk, ink, 1.2)
        p.shape([(5.9, 21.8), (25.1, 21.8), (22.6, 26.1), (9.1, 26.1)], wood)
        p.line(16.2, 6.5, 16.2, 21.0, 2.8, ink)
        p.line(16.2, 6.5, 16.2, 21.0, 1.6, wood)
        p.shape([(17.2, 7.2), (25.5, 14.7), (17.2, 14.7)], cream, ink, 0.9)
        p.poly([(18.2, 8.7), (23.0, 13.7), (18.2, 13.7)], parchment)
        p.line(4.8, 16.2, 12.8, 10.2, 3.4, ink)
        p.line(4.8, 16.2, 12.8, 10.2, 2.0, gold)
        p.shape([(14.6, 8.6), (9.0, 7.6), (12.0, 12.1)], gold, ink, 0.8)
    elif name == "salvage":
        # Recycling arrows around a coin.
        p.ring(16, 16, 9.2, 2.2, ink, 255, 20, 160)
        p.ring(16, 16, 9.2, 1.3, green, 255, 20, 160)
        p.ring(16, 16, 9.2, 2.2, ink, 255, 200, 340)
        p.ring(16, 16, 9.2, 1.3, gold, 255, 200, 340)
        p.shape([(6.0, 12.0), (10.5, 10.2), (10.8, 15.0)], green, ink, 0.8)
        p.shape([(26.0, 20.0), (21.5, 21.8), (21.2, 17.0)], gold, ink, 0.8)
        p.disc(16, 16, 4.8, 4.8, ink)
        p.disc(16, 16, 3.9, 3.9, gold)
        p.ring(16, 16, 2.6, 0.7, gold_dk)
        p.disc(14.7, 14.6, 1.1, 0.8, gold_hi)
    elif name == "rally":
        p.line(9.0, 28.0, 9.0, 5.0, 2.8, ink)
        p.line(9.0, 28.0, 9.0, 5.0, 1.5, wood)
        p.disc(9.0, 4.2, 2.1, 2.1, ink)
        p.disc(9.0, 4.2, 1.4, 1.4, gold)
        p.shape([(10.5, 6.0), (26.0, 8.0), (21.0, 13.0), (26.0, 18.0), (10.5, 20.0)], red, red_sh, 1.0)
        p.poly([(11.5, 8.0), (22.0, 9.4), (11.5, 11.0)], red_hi, 160)
        p.line(10.5, 20.0, 10.5, 23.5, 1.2, gold)
        p.disc(14.0, 26.0, 1.6, 1.6, ink)
        p.disc(14.0, 26.0, 1.0, 1.0, cream)
    elif name == "research":
        # Parchment scroll with a glowing blue star and quill.
        p.shape([(5.0, 9.0), (20.0, 7.0), (22.0, 24.0), (7.0, 26.0)], parch_dk, ink, 1.1)
        p.shape([(6.5, 10.0), (19.0, 8.2), (20.6, 22.8), (8.2, 24.6)], parchment)
        for yy in (13.0, 16.5, 20.0):
            p.line(9.0, yy, 17.5, yy - 1.0, 0.7, parch_dk)
        p.rect(4.5, 7.8, 16.0, 2.2, ink, 1.0)
        p.rect(5.2, 8.0, 14.6, 1.4, bronze)
        p.rect(6.5, 24.2, 16.0, 2.2, ink, 1.0)
        p.rect(7.2, 24.4, 14.6, 1.4, bronze)
        p.disc(14.5, 15.5, 4.2, 4.2, blue_sh)
        p.ring(14.5, 15.5, 4.2, 0.8, gold)
        p.star(14.5, 15.5, 4, 3.4, 1.2, blue_hi, -90)
        p.line(19.5, 23.5, 27.0, 6.0, 2.6, ink)
        p.line(19.5, 23.5, 27.0, 6.0, 1.4, cream)
        p.shape([(24.0, 6.0), (28.5, 2.5), (29.5, 8.0), (25.0, 11.0)], cream, ink, 0.7)
        p.line(23.8, 10.0, 27.0, 12.0, 0.8, parch_dk)
    elif name == "craft":
        # Anvil with hammer and golden spark.
        p.shape([(6.0, 21.0), (24.0, 21.0), (22.0, 25.5), (16.5, 25.5), (15.0, 29.0), (10.0, 29.0), (11.0, 24.0), (5.0, 23.0)], steel_dk, ink, 1.0)
        p.rect(10.5, 25.0, 7.5, 2.2, steel)
        p.line(10.0, 19.5, 21.0, 7.0, 3.0, ink)
        p.line(10.0, 19.5, 21.0, 7.0, 1.8, wood)
        p.shape([(18.0, 4.5), (24.0, 3.0), (26.0, 8.0), (20.5, 10.5)], gold, gold_sh, 0.9)
        p.star(26.0, 19.0, 4, 3.4, 1.1, gold_hi)
        p.star(8.0, 9.0, 4, 2.6, 0.9, gold)
    elif name == "train":
        # Crested Corinthian helmet with a green recruit badge.
        filled_disc_badge(15.0, 16.0, 11.0, blue_dk, blue_sh, None, blue_sh)
        p.ring(15.0, 16.0, 9.0, 0.9, gold_dk, 220)
        p.shape([(14.0, 4.0), (19.5, 3.5), (22.5, 8.0), (21.0, 11.0), (18.5, 8.5), (11.0, 8.5), (8.5, 11.0), (7.0, 8.0)], red, ink, 0.9)
        p.polyline([(9.0, 8.5), (14.5, 6.5), (20.5, 8.5)], 0.9, red_hi)
        p.shape([(7.0, 13.0), (15.0, 8.5), (23.0, 13.0), (24.5, 18.5), (22.0, 23.0), (18.0, 24.5), (17.0, 19.0), (15.0, 17.5), (13.0, 19.0), (12.0, 24.5), (8.0, 23.0), (5.5, 18.5)], bronze, ink, 1.1)
        p.poly([(10.5, 13.5), (15.0, 10.5), (14.2, 16.0), (9.2, 16.8)], bronze_hi, 160)
        p.poly([(11.5, 15.3), (14.0, 15.6), (13.5, 17.8), (10.6, 17.0)], ink)
        p.poly([(18.5, 15.3), (16.0, 15.6), (16.5, 17.8), (19.4, 17.0)], ink)
        p.line(15.0, 16.0, 15.0, 21.5, 1.3, ink)
        p.line(10.0, 20.5, 12.5, 22.5, 0.8, bronze_dk)
        p.line(20.0, 20.5, 17.5, 22.5, 0.8, bronze_dk)
        p.disc(25.5, 24.5, 5.0, 5.0, ink)
        p.disc(25.5, 24.5, 4.1, 4.1, green)
        p.rect(24.6, 21.9, 1.8, 5.2, cream, 0.4)
        p.rect(23.2, 23.3, 4.6, 1.8, cream, 0.4)
    elif name == "upgrade":
        p.shape([(16.0, 4.0), (27.0, 14.5), (21.0, 14.5), (21.0, 22.0), (11.0, 22.0), (11.0, 14.5), (5.0, 14.5)], gold, gold_sh, 1.2)
        p.poly([(16.0, 6.5), (23.5, 13.0), (18.5, 13.0), (16.0, 10.5)], gold_hi, 170)
        p.rect(10.0, 24.0, 12.0, 3.5, ink, 0.8)
        p.rect(10.8, 24.0, 10.4, 2.5, bronze)
        p.star(25.5, 8.0, 4, 3.6, 1.1, gold_hi)
    elif name == "sell":
        # Stacked gold coins with an outgoing green profit arrow.
        p.disc(12.0, 20.0, 8.4, 8.4, ink)
        p.disc(12.0, 20.0, 7.6, 7.6, gold_dk)
        p.disc(12.0, 19.5, 6.8, 6.8, gold)
        p.ring(12.0, 19.5, 5.0, 0.8, gold_dk)
        p.disc(10.5, 17.8, 1.2, 0.9, gold_hi)
        p.disc(7.5, 12.0, 5.8, 5.8, ink)
        p.disc(7.5, 12.0, 5.0, 5.0, gold_dk)
        p.disc(7.5, 11.6, 4.3, 4.3, gold)
        p.disc(6.5, 10.2, 0.9, 0.7, gold_hi)
        p.line(14.0, 12.0, 26.0, 12.0, 4.2, ink)
        p.line(14.0, 12.0, 25.0, 12.0, 2.4, green)
        p.shape([(29.0, 12.0), (23.5, 7.8), (24.8, 12.0), (23.5, 16.2)], green, ink, 0.9)
        p.line(15.0, 11.2, 23.0, 11.2, 0.8, green_hi)
    # ---- Ability / skills / equipment ------------------------------------
    elif name == "ability":
        filled_disc_badge(16, 16, 11.5, blue_dk, blue_sh, None, blue_sh)
        p.star(16, 16, 4, 8.6, 2.8, gold, -90)
        p.star(16, 16, 4, 5.6, 1.7, gold_hi, -90)
        p.disc(16, 16, 1.7, 1.7, cream)
        for a in range(0, 360, 45):
            ang = math.radians(a + 22.5)
            p.disc(16 + math.cos(ang) * 9.3, 16 + math.sin(ang) * 9.3, 0.8, 0.8, cream, 210)
    elif name == "skill":
        # Medal with ribbon and star.
        p.shape([(10.0, 3.0), (15.0, 3.0), (17.0, 13.0), (13.5, 16.0), (9.0, 11.0)], red, red_sh, 0.9)
        p.shape([(17.0, 3.0), (22.0, 3.0), (23.0, 11.0), (18.5, 16.0), (15.0, 13.0)], blue, blue_sh, 0.9)
        filled_disc_badge(16.0, 19.0, 8.0, gold, gold_sh, gold_hi, gold_dk)
        p.star(16.0, 19.0, 5, 5.6, 2.4, cream, -90)
        p.disc(16.0, 19.0, 1.4, 1.4, gold_dk)
    elif name == "weapon":
        sword(15.0, 17.0, 23.0, -45.0, 4.2, 8.4, 5.5)
        p.line(24.5, 4.0, 27.0, 6.5, 1.0, steel_hi)
        p.line(22.0, 5.5, 24.5, 8.0, 0.8, gold_hi)
    elif name == "shield":
        shield(16.0, 16.0, 20.0, 22.0, blue, bronze, gold, "lambda")
        p.line(8.0, 9.0, 9.0, 17.0, 0.9, (255, 255, 255, 80))
    # ---- System / UI -----------------------------------------------------
    elif name == "pause":
        p.rect(7.0, 6.0, 7.0, 20.0, ink, 2.0)
        p.rect(18.0, 6.0, 7.0, 20.0, ink, 2.0)
        p.rect(8.0, 6.5, 5.0, 18.0, cream, 1.5)
        p.rect(19.0, 6.5, 5.0, 18.0, cream, 1.5)
        p.rect(8.5, 7.5, 1.6, 15.0, steel_hi, 0.6)
        p.rect(19.5, 7.5, 1.6, 15.0, steel_hi, 0.6)
    elif name == "play":
        p.shape([(8.0, 5.5), (27.0, 16.0), (8.0, 26.5)], gold, gold_sh, 1.4)
        p.shape([(10.0, 8.0), (23.0, 16.0), (10.0, 23.5)], gold_hi)
        p.poly([(10.0, 8.0), (23.0, 16.0), (10.0, 16.0)], gold)
    elif name == "speed":
        for off, col in ((0.0, gold), (9.0, gold_hi)):
            p.shape([(4.0 + off, 6.0), (14.0 + off, 16.0), (4.0 + off, 26.0), (9.0 + off, 16.0)], col, gold_sh, 1.0)
        p.line(2.0, 16.0, 6.0, 16.0, 1.4, gold_hi, )
    elif name == "help":
        filled_disc_badge(16, 16, 12.2, blue, blue_sh, blue_hi, blue_dk)
        p.ring(16, 16, 10.2, 0.8, gold, 200)
        p.ring(16, 16, 6.3, 3.4, cream, 255, 190, 420)
        p.line(16.0, 14.0, 16.0, 19.0, 3.4, cream)
        p.disc(16.0, 23.8, 2.1, 2.1, cream)
        p.disc(14.8, 8.8, 1.2, 0.8, (255, 255, 255, 170))
    elif name == "debug":
        # Green beetle with six legs and antennae.
        for yy, sx in ((12.0, 1.0), (16.0, 0.7), (20.0, 1.0)):
            p.line(16.0 - 4.0 * sx, yy, 4.0, yy - 2.5, 2.0, ink)
            p.line(16.0 + 4.0 * sx, yy, 28.0, yy - 2.5, 2.0, ink)
            p.line(16.0 - 4.0 * sx, yy, 4.0, yy - 2.5, 0.9, green_dk)
            p.line(16.0 + 4.0 * sx, yy, 28.0, yy - 2.5, 0.9, green_dk)
        p.line(13.0, 8.0, 10.0, 4.0, 1.5, ink)
        p.line(19.0, 8.0, 22.0, 4.0, 1.5, ink)
        p.disc(16.0, 11.0, 5.6, 4.6, ink)
        p.disc(16.0, 11.0, 4.9, 4.0, green_dk)
        p.disc(16.0, 11.0, 4.1, 3.3, green)
        p.disc(16.0, 18.0, 7.2, 8.6, ink)
        p.disc(16.0, 18.0, 6.4, 7.8, green_dk)
        p.disc(16.0, 18.0, 5.6, 7.0, green)
        p.line(16.0, 13.0, 16.0, 25.0, 1.1, ink, )
        p.disc(13.5, 9.8, 1.0, 1.0, cream)
        p.disc(18.5, 9.8, 1.0, 1.0, cream)
        p.disc(13.0, 15.5, 1.4, 1.8, green_hi, 170)
    elif name == "missions" or name == "guide":
        # Open book / scroll with a red seal; guide adds a glowing gold star bookmark.
        p.shape([(4.0, 8.0), (15.0, 6.0), (16.0, 24.0), (5.0, 26.0)], parch_dk, ink, 1.2)
        p.shape([(28.0, 8.0), (17.0, 6.0), (16.0, 24.0), (27.0, 26.0)], parch_dk, ink, 1.2)
        p.shape([(5.5, 9.0), (14.7, 7.3), (15.2, 22.6), (6.5, 24.2)], cream)
        p.shape([(26.5, 9.0), (17.3, 7.3), (16.8, 22.6), (25.5, 24.2)], parchment)
        for yy in (11.5, 15.0, 18.5):
            p.line(7.5, yy, 13.4, yy - 1.1, 0.8, parch_dk)
            p.line(18.6, yy - 1.1, 24.5, yy, 0.8, parch_dk)
        p.line(16.0, 6.5, 16.0, 23.5, 1.3, wood_dk)
        if name == "missions":
            p.disc(21.5, 19.5, 3.2, 3.2, red_sh)
            p.disc(21.5, 19.5, 2.5, 2.5, red)
            p.disc(21.0, 19.0, 0.8, 0.8, red_hi)
            p.line(20.0, 22.0, 18.5, 27.5, 1.2, red, )
            p.line(23.0, 22.0, 24.5, 27.5, 1.2, red, )
        else:
            p.shape([(16.0, 2.0), (18.0, 6.0), (22.5, 6.5), (19.0, 9.5), (20.0, 14.0), (16.0, 11.6), (12.0, 14.0), (13.0, 9.5), (9.5, 6.5), (14.0, 6.0)], gold, gold_sh, 0.9)
            p.disc(16.0, 7.5, 1.2, 1.2, gold_hi)
            p.line(7.0, 6.0, 9.5, 3.0, 0.8, gold_hi, )
            p.line(25.0, 6.0, 22.5, 3.0, 0.8, gold_hi, )
    elif name == "save":
        # Floppy disk with downward arrow.
        p.rect(4.0, 4.0, 24.0, 24.0, ink, 3.0)
        p.rect(5.0, 5.0, 22.0, 22.0, steel_dk, 2.5)
        p.rect(6.5, 6.5, 19.0, 19.0, blue, 1.5)
        p.rect(10.0, 5.5, 13.0, 7.5, steel_sh, 0.8)
        p.rect(12.0, 6.5, 7.0, 5.0, steel, 0.6)
        p.rect(9.0, 17.0, 14.0, 8.0, cream, 1.0)
        p.rect(11.0, 19.0, 10.0, 1.2, parch_dk)
        p.line(16.0, 19.5, 16.0, 25.5, 2.6, ink, )
        p.line(16.0, 19.5, 16.0, 24.5, 1.5, gold)
        p.shape([(12.0, 23.0), (16.0, 27.0), (20.0, 23.0)], gold, ink, 0.7)
    elif name == "load":
        # Open folder with upward arrow.
        p.shape([(4.0, 8.0), (12.0, 8.0), (14.5, 11.0), (27.0, 11.0), (27.0, 26.0), (4.0, 26.0)], gold_dk, ink, 1.2)
        p.shape([(5.5, 12.5), (26.0, 12.5), (26.0, 24.5), (5.5, 24.5)], c("#d9a441"))
        p.shape([(6.0, 14.0), (28.0, 16.0), (25.0, 27.0), (4.0, 25.0)], gold, gold_sh, 1.0)
        p.line(11.5, 15.0, 23.5, 16.4, 0.8, gold_hi)
        p.line(16.0, 24.0, 16.0, 18.0, 2.8, ink, )
        p.line(16.0, 24.0, 16.0, 18.5, 1.6, blue)
        p.shape([(11.5, 19.0), (16.0, 15.0), (20.5, 19.0)], blue, blue_sh, 0.8)
    elif name == "language":
        filled_disc_badge(16, 16, 12.0, blue_dk, blue_sh, None, None)
        p.disc(16, 16, 10.2, 10.2, blue)
        p.poly([(6.8, 12.0), (25.2, 12.0), (24.0, 19.5), (8.0, 19.5)], blue_hi, 130)
        p.ring(16, 16, 10.2, 1.2, ink, 255)
        p.ring(16, 16, 10.2, 0.6, cream, 180)
        p.ring(16, 16, 4.3, 1.2, cream, 220)
        p.line(5.8, 16.0, 26.2, 16.0, 1.2, cream, 220)
        p.line(16.0, 5.8, 16.0, 26.2, 1.2, cream, 220)
        p.ring(16, 16, 6.5, 1.0, blue_sh, 170, 40, 140)
        p.disc(13.0, 10.0, 1.7, 1.1, (255, 255, 255, 140))
    elif name == "exit":
        p.rect(4.0, 5.0, 13.0, 23.0, ink, 1.6)
        p.rect(5.0, 6.0, 11.0, 21.0, wood_dk, 1.2)
        p.rect(6.2, 7.2, 8.6, 18.6, red_dk, 0.9)
        p.rect(7.2, 8.2, 6.6, 8.0, red, 0.6)
        p.disc(13.2, 16.5, 1.0, 1.0, gold)
        p.line(14.0, 16.0, 27.0, 16.0, 4.0, ink)
        p.line(14.0, 16.0, 26.0, 16.0, 2.4, gold)
        p.shape([(23.0, 9.5), (30.0, 16.0), (23.0, 22.5)], gold, ink, 1.0)
        p.line(17.0, 15.0, 25.0, 15.0, 0.8, gold_hi)
    elif name == "options":
        # Gear.
        for a in range(0, 360, 45):
            ang = math.radians(a)
            cx, cy = 16 + math.cos(ang) * 10.2, 16 + math.sin(ang) * 10.2
            p.disc(cx, cy, 2.4, 2.4, ink)
        for a in range(0, 360, 45):
            ang = math.radians(a)
            cx, cy = 16 + math.cos(ang) * 10.0, 16 + math.sin(ang) * 10.0
            p.disc(cx, cy, 1.9, 1.9, gold_dk)
            p.disc(cx, cy, 1.4, 1.4, bronze)
        filled_disc_badge(16, 16, 8.4, bronze, ink, bronze_hi, bronze_dk)
        p.ring(16, 16, 6.2, 1.0, gold_dk, 220)
        p.disc(16, 16, 3.8, 3.8, ink)
        p.disc(16, 16, 2.8, 2.8, steel_dk)
        p.disc(16, 16, 1.2, 1.2, ink)
    elif name == "back":
        p.shape([(4.0, 16.0), (13.0, 7.0), (13.0, 12.5), (27.0, 12.5), (27.0, 19.5), (13.0, 19.5), (13.0, 25.0)], gold, gold_sh, 1.3)
        p.shape([(6.5, 16.0), (12.0, 10.5), (12.0, 14.0), (25.5, 14.0), (25.5, 18.0), (12.0, 18.0), (12.0, 21.5)], gold_hi)
    elif name == "arrow_left" or name == "arrow_right":
        if name == "arrow_left":
            pts = [(4.0, 16.0), (13.0, 7.0), (16.5, 10.5), (10.5, 14.0), (28.0, 14.0), (28.0, 18.0), (10.5, 18.0), (16.5, 21.5), (13.0, 25.0)]
        else:
            pts = [(28.0, 16.0), (19.0, 7.0), (15.5, 10.5), (21.5, 14.0), (4.0, 14.0), (4.0, 18.0), (21.5, 18.0), (15.5, 21.5), (19.0, 25.0)]
        p.shape(pts, cream, ink, 1.5)
        p.polyline(pts[:5] if name == "arrow_left" else pts[:5], 1.0, gold)
    elif name == "ok" or name == "check":
        # Bold beveled checkmark on a bronze-rimmed heraldic seal matching the game's medallions.
        is_check = name == "check"
        seal_ring = green_dk if is_check else gold_dk
        seal_field = c("#10200f") if is_check else c("#2a140d")
        seal_edge = gold_sh
        glyph = green if is_check else gold
        glyph_hi = green_hi if is_check else gold_hi
        filled_disc_badge(16, 16, 12.7, seal_ring, seal_edge, glyph_hi, gold_sh)
        p.ring(16, 16, 11.4, 1.3, gold, 255)
        p.ring(16, 16, 10.2, 0.8, gold_sh, 255)
        p.disc(16, 16, 9.8, 9.8, seal_field)
        p.ring(16, 16, 9.8, 0.6, seal_ring, 235)
        for a in range(0, 360, 90):
            ang = math.radians(a + 45)
            rx = 16 + math.cos(ang) * 11.5
            ry = 16 + math.sin(ang) * 11.5
            p.disc(rx, ry, 0.85, 0.85, gold_sh)
            p.disc(rx - 0.2, ry - 0.2, 0.5, 0.5, gold_hi)
        p.line(9.9, 16.3, 13.4, 20.5, 6.2, ink)
        p.line(13.4, 20.5, 21.6, 10.8, 6.2, ink)
        p.line(9.9, 16.3, 13.4, 20.5, 4.2, glyph)
        p.line(13.4, 20.5, 21.6, 10.8, 4.2, glyph)
        p.line(10.6, 15.7, 13.5, 19.1, 1.2, glyph_hi)
        p.line(14.2, 19.5, 21.0, 11.2, 1.2, glyph_hi)
        p.disc(14.0, 20.8, 1.3, 1.3, glyph, 210)
    elif name == "cross":
        # Bold red X carved on the same bronze-rimmed seal for cancel/off actions.
        filled_disc_badge(16, 16, 12.7, red_dk, gold_sh, red_hi, red_sh)
        p.ring(16, 16, 11.4, 1.3, gold, 255)
        p.ring(16, 16, 10.2, 0.8, gold_sh, 255)
        p.disc(16, 16, 9.8, 9.8, c("#1d0d0b"))
        p.ring(16, 16, 9.8, 0.6, red_dk, 235)
        for a in range(0, 360, 90):
            ang = math.radians(a + 45)
            rx = 16 + math.cos(ang) * 11.5
            ry = 16 + math.sin(ang) * 11.5
            p.disc(rx, ry, 0.85, 0.85, gold_sh)
            p.disc(rx - 0.2, ry - 0.2, 0.5, 0.5, gold_hi)
        p.line(10.2, 10.2, 21.8, 21.8, 6.2, ink)
        p.line(21.8, 10.2, 10.2, 21.8, 6.2, ink)
        p.line(10.2, 10.2, 21.8, 21.8, 4.2, red)
        p.line(21.8, 10.2, 10.2, 21.8, 4.2, red)
        p.line(10.8, 9.8, 14.0, 13.0, 1.1, red_hi)
        p.line(21.2, 9.8, 18.0, 13.0, 1.1, red_hi)
        p.disc(10.2, 21.8, 1.2, 1.2, red_hi, 180)
        p.disc(21.8, 21.8, 1.2, 1.2, red_hi, 180)
    elif name == "scroll_up" or name == "scroll_down":
        if name == "scroll_up":
            pts = [(16.0, 5.0), (28.0, 19.0), (24.0, 23.0), (16.0, 13.5), (8.0, 23.0), (4.0, 19.0)]
        else:
            pts = [(16.0, 27.0), (28.0, 13.0), (24.0, 9.0), (16.0, 18.5), (8.0, 9.0), (4.0, 13.0)]
        p.shape(pts, cream, ink, 1.4)
        p.polyline([pts[0], pts[1], pts[2]], 1.0, gold)
    elif name == "sound" or name == "mute":
        p.shape([(3.0, 12.0), (8.0, 12.0), (14.0, 6.5), (14.0, 25.5), (8.0, 20.0), (3.0, 20.0)], steel, ink, 1.3)
        p.poly([(5.0, 13.2), (8.2, 13.2), (12.5, 9.0), (12.5, 14.0), (5.0, 14.0)], steel_hi, 180)
        if name == "sound":
            p.ring(14.5, 16.0, 4.0, 2.0, gold_sh, 255, 310, 50)
            p.ring(14.5, 16.0, 4.0, 1.0, gold, 255, 310, 50)
            p.ring(14.5, 16.0, 8.0, 2.2, gold_sh, 255, 315, 45)
            p.ring(14.5, 16.0, 8.0, 1.1, gold, 255, 315, 45)
            p.ring(14.5, 16.0, 11.8, 1.8, gold_dk, 220, 325, 35)
        else:
            p.line(18.0, 10.5, 27.0, 21.5, 5.0, ink)
            p.line(27.0, 10.5, 18.0, 21.5, 5.0, ink)
            p.line(18.0, 10.5, 27.0, 21.5, 2.8, red)
            p.line(27.0, 10.5, 18.0, 21.5, 2.8, red)
            p.line(18.5, 10.5, 26.0, 19.5, 0.8, red_hi)
    elif name == "audio":
        # Beamed eighth notes.
        p.poly([(11.0, 7.0), (27.0, 4.0), (27.0, 10.0), (11.0, 13.0)], ink)
        p.poly([(12.0, 7.6), (26.0, 5.0), (26.0, 9.0), (12.0, 11.6)], gold)
        p.poly([(14.0, 8.6), (24.0, 6.5), (24.0, 7.6), (14.0, 9.7)], gold_hi, 160)
        p.line(11.0, 11.0, 11.0, 22.0, 3.8, ink)
        p.line(11.0, 11.0, 11.0, 22.0, 2.2, gold)
        p.line(25.0, 8.5, 25.0, 19.5, 3.8, ink)
        p.line(25.0, 8.5, 25.0, 19.5, 2.2, gold)
        p.disc(8.0, 23.0, 5.0, 3.8, ink, )
        p.disc(8.0, 22.5, 4.2, 3.1, gold)
        p.disc(22.0, 20.5, 5.0, 3.8, ink)
        p.disc(22.0, 20.0, 4.2, 3.1, gold)
        p.disc(6.8, 21.5, 1.3, 0.8, gold_hi)
        p.disc(20.8, 19.0, 1.3, 0.8, gold_hi)
    elif name == "keys":
        # Bronze key.
        p.ring(10.0, 11.0, 6.0, 3.8, ink, 255)
        p.ring(10.0, 11.0, 6.0, 2.6, gold)
        p.ring(10.0, 11.0, 6.8, 0.7, gold_hi, 160, 200, 320)
        p.line(13.0, 14.5, 27.0, 27.5, 4.6, ink)
        p.line(13.0, 14.5, 27.0, 27.5, 3.0, gold)
        p.line(21.0, 21.0, 18.5, 24.0, 3.4, ink)
        p.line(21.0, 21.0, 18.5, 24.0, 2.2, gold)
        p.line(24.0, 24.0, 21.5, 27.0, 3.4, ink)
        p.line(24.0, 24.0, 21.5, 27.0, 2.2, gold)
        p.disc(7.8, 8.5, 1.2, 0.8, gold_hi, 160)
    elif name == "lock":
        p.ring(16.0, 11.5, 7.0, 4.0, ink, 255, 180, 360)
        p.ring(16.0, 11.5, 6.4, 2.4, steel, 255, 180, 360)
        p.rect(5.0, 13.0, 22.0, 15.0, ink, 3.0)
        p.rect(6.0, 14.0, 20.0, 13.0, gold_dk, 2.5)
        p.rect(7.0, 14.5, 18.0, 11.5, gold, 2.0)
        p.rect(8.0, 15.5, 16.0, 1.6, gold_hi, 0.8)
        p.disc(16.0, 19.5, 2.3, 2.3, gold_sh)
        p.rect(14.8, 19.5, 2.4, 4.0, gold_sh, 0.8)
        p.disc(15.4, 19.0, 0.7, 0.7, gold_hi)
    elif name == "hero":
        # Crested Corinthian helmet.
        p.shape([(14.0, 3.5), (19.0, 3.0), (24.5, 7.0), (25.5, 13.0), (21.0, 15.0), (18.5, 11.0), (13.5, 11.0), (11.0, 15.0), (6.5, 13.0), (7.5, 7.0)], red, red_sh, 1.1)
        p.polyline([(9.0, 7.5), (15.0, 5.5), (22.0, 8.0)], 1.2, red_hi)
        p.shape([(8.0, 12.0), (16.0, 7.5), (24.0, 12.0), (24.5, 22.0), (19.0, 28.5), (16.0, 23.0), (13.0, 28.5), (7.5, 22.0)], bronze, bronze_dk, 1.3)
        p.poly([(10.0, 13.0), (16.0, 9.7), (22.0, 13.0), (22.0, 20.0), (19.0, 24.5), (18.5, 17.0), (13.5, 17.0), (13.0, 24.5), (10.0, 20.0)], gold_dk)
        p.poly([(11.0, 13.2), (16.0, 10.7), (15.4, 15.5), (11.5, 15.5)], bronze_hi)
        p.rect(12.6, 16.2, 2.0, 1.8, ink)
        p.rect(17.4, 16.2, 2.0, 1.8, ink)
        p.line(16.0, 17.0, 16.0, 22.0, 1.6, ink)
        p.polyline([(13.0, 25.0), (16.0, 21.5), (19.0, 25.0)], 0.9, gold_hi)
    elif name == "worker":
        # Worker bust with a broad hat and a pick over the shoulder.
        p.line(5.5, 22.0, 21.5, 6.5, 3.6, ink)
        p.line(5.5, 22.0, 21.5, 6.5, 2.2, wood)
        p.shape([(17.0, 3.0), (26.0, 4.0), (28.0, 9.0), (21.0, 8.5)], steel, steel_sh, 1.0)
        p.disc(13.0, 13.0, 4.7, 4.7, ink)
        p.disc(13.0, 12.8, 3.9, 3.9, c("#e5b68b"))
        p.shape([(6.0, 11.0), (13.0, 5.5), (20.0, 11.0), (13.0, 9.8)], wood, wood_dk, 0.9)
        p.rect(5.0, 10.3, 16.0, 1.6, wood_dk, 0.7)
        p.poly([(7.0, 29.0), (9.0, 18.5), (17.0, 18.5), (19.0, 29.0)], ink)
        p.poly([(7.8, 28.0), (9.6, 19.3), (16.4, 19.3), (18.2, 28.0)], c("#a87845"))
        p.line(13.0, 19.3, 13.0, 28.0, 1.0, wood_dk)
        p.line(9.6, 20.0, 10.4, 27.0, 0.8, cream, 100)
    elif name == "soldier":
        # Round hoplite shield with lambda and a spear behind it.
        p.line(4.5, 28.0, 27.0, 4.5, 3.2, ink)
        p.line(4.5, 28.0, 27.0, 4.5, 1.9, wood)
        p.shape([(24.5, 2.0), (30.0, 3.5), (27.5, 8.5), (25.5, 6.0)], steel, steel_sh, 0.9)
        filled_disc_badge(14.5, 17.5, 10.2, red, ink, None, red_dk)
        p.ring(14.5, 17.5, 7.6, 1.3, gold_dk, 240)
        p.ring(14.5, 17.5, 6.9, 0.7, gold, 210)
        p.line(11.5, 22.5, 14.5, 12.5, 2.0, cream)
        p.line(14.5, 12.5, 18.0, 22.5, 2.0, cream)
        p.disc(12.0, 12.0, 1.2, 0.8, (255, 255, 255, 100))
    elif name == "building":
        # Greek temple front with pediment, columns and steps.
        p.shape([(3.0, 12.0), (16.0, 4.0), (29.0, 12.0)], red, red_sh, 1.1)
        p.polyline([(6.0, 11.0), (16.0, 5.5), (26.0, 11.0)], 1.0, red_hi)
        p.rect(4.0, 12.0, 24.0, 3.0, parchment, 0.4)
        for x in (6.0, 11.3, 16.6, 21.9):
            p.rect(x, 15.0, 3.6, 11.0, parch_dk, 0.4)
            p.rect(x + 0.5, 15.0, 1.3, 11.0, cream, 0.3)
            p.rect(x - 0.6, 14.5, 4.8, 1.6, cream, 0.4)
            p.rect(x - 0.6, 25.5, 4.8, 1.5, parch_dk, 0.4)
        p.rect(4.0, 26.5, 24.0, 2.2, parch_dk, 0.4)
        p.rect(3.0, 28.2, 26.0, 1.8, cream, 0.4)
    elif name == "faction":
        # Three faction banners on poles.
        for x, col, hi, dk in ((7.0, red, red_hi, red_dk), (16.0, gold, gold_hi, gold_dk), (25.0, blue, blue_hi, blue_dk)):
            p.line(x, 28.0, x, 5.0, 2.2, ink)
            p.line(x, 28.0, x, 5.0, 1.1, wood)
            p.shape([(x - 4.4, 7.0), (x + 4.4, 7.0), (x + 4.4, 18.0), (x, 21.5), (x - 4.4, 18.0)], col, ink, 0.9)
            p.poly([(x - 3.2, 8.0), (x - 0.5, 8.0), (x - 0.5, 18.5), (x - 3.2, 17.0)], hi, 150)
            p.disc(x, 13.5, 1.7, 1.7, dk)
            p.disc(x - 0.5, 13.0, 0.6, 0.6, hi)
    elif name == "tech":
        # Gold cog with a glowing blue crystal core.
        for a in range(0, 360, 60):
            ang = math.radians(a)
            cx, cy = 16 + math.cos(ang) * 10.1, 16 + math.sin(ang) * 10.1
            p.disc(cx, cy, 2.7, 2.7, ink)
        for a in range(0, 360, 60):
            ang = math.radians(a)
            cx, cy = 16 + math.cos(ang) * 9.9, 16 + math.sin(ang) * 9.9
            p.disc(cx, cy, 2.1, 2.1, gold_dk)
            p.disc(cx - 0.3, cy - 0.3, 1.3, 1.3, bronze_hi)
        filled_disc_badge(16, 16, 8.2, gold_dk, ink, None, None)
        p.ring(16, 16, 6.6, 1.4, gold, 230)
        p.disc(16, 16, 4.7, 4.7, blue_sh)
        p.ring(16, 16, 4.2, 1.4, blue, 230)
        p.shape([(16.0, 11.0), (20.0, 16.0), (16.0, 21.5), (12.0, 16.0)], blue_hi, blue_sh, 0.8)
        p.poly([(16.0, 12.6), (18.4, 16.0), (16.0, 16.0)], cream, 180)
        p.star(23.0, 7.5, 4, 2.6, 0.8, cream)
    elif name == "chat":
        p.shape([(4.5, 6.5), (27.5, 6.5), (27.5, 21.0), (16.5, 21.0), (11.0, 27.0), (12.0, 21.0), (4.5, 21.0)], blue_dk, ink, 1.2)
        p.shape([(6.0, 8.0), (26.0, 8.0), (26.0, 19.5), (15.8, 19.5), (13.4, 22.4), (13.6, 19.5), (6.0, 19.5)], blue)
        p.poly([(6.5, 8.5), (25.5, 8.5), (25.5, 11.0), (6.5, 11.0)], blue_hi, 100)
        for cx in (11.0, 16.0, 21.0):
            p.disc(cx, 15.0, 1.9, 1.9, cream)
        p.disc(10.2, 14.2, 0.7, 0.7, (255, 255, 255, 180))
    elif name == "diplomacy":
        shield(10.5, 15.5, 12.5, 15.0, red, bronze, gold)
        shield(21.5, 15.5, 12.5, 15.0, blue, bronze, gold)
        p.ring(16.0, 16.0, 5.0, 1.7, ink)
        p.ring(16.0, 16.0, 5.0, 0.9, gold)
        p.disc(16.0, 16.0, 2.0, 2.0, gold_hi)
    elif name == "home":
        p.shape([(3.5, 15.0), (16.0, 5.0), (28.5, 15.0), (26.0, 15.0), (26.0, 27.0), (6.0, 27.0), (6.0, 15.0)], ink, ink, 1.0)
        p.poly([(5.5, 14.6), (16.0, 6.8), (26.5, 14.6), (24.4, 14.6), (24.4, 25.6), (7.6, 25.6), (7.6, 14.6)], parchment)
        p.poly([(3.5, 15.0), (16.0, 4.5), (28.5, 15.0), (25.5, 15.0), (16.0, 7.5), (6.5, 15.0)], red)
        p.rect(13.8, 18.0, 4.4, 7.6, ink, 1.0)
        p.rect(14.5, 18.7, 3.0, 6.9, wood_dk, 0.6)
        p.rect(9.0, 16.0, 2.8, 2.8, blue, 0.5)
        p.rect(20.2, 16.0, 2.8, 2.8, blue, 0.5)
    elif name == "map":
        p.shape([(4.0, 8.0), (12.0, 5.5), (20.0, 8.0), (28.0, 5.5), (28.0, 24.0), (20.0, 26.5), (12.0, 24.0), (4.0, 26.5)], ink, ink, 1.0)
        p.shape([(5.4, 9.0), (11.6, 7.2), (12.6, 22.8), (6.4, 24.6)], parch_dk)
        p.shape([(12.6, 7.2), (19.4, 9.0), (20.4, 24.6), (13.6, 22.8)], c("#6f8e55"))
        p.shape([(20.4, 9.0), (26.6, 7.2), (26.6, 22.8), (21.4, 24.6)], c("#c39a59"))
        p.line(15.0, 10.5, 18.0, 20.5, 1.0, blue)
        p.disc(22.5, 15.0, 2.0, 2.0, red)
    elif name == "color":
        filled_disc_badge(10.5, 10.0, 6.5, red, red_sh, red_hi, red_dk)
        filled_disc_badge(21.5, 10.0, 6.5, blue, blue_sh, blue_hi, blue_dk)
        filled_disc_badge(16.0, 21.0, 6.5, gold, gold_sh, gold_hi, gold_dk)
        p.ring(16.0, 14.0, 12.5, 0.7, cream, 150)
    elif name == "tips":
        # Golden lightbulb with warm rays and a bronze base for gameplay tips.
        for a in range(0, 360, 45):
            ang = math.radians(a)
            x0 = 16.0 + math.cos(ang) * 7.4
            y0 = 12.5 + math.sin(ang) * 7.4
            x1 = 16.0 + math.cos(ang) * 10.6
            y1 = 12.5 + math.sin(ang) * 10.6
            p.line(x0, y0, x1, y1, 1.8, ink)
            p.line(x0, y0, x1, y1, 0.9, gold_hi)
        p.disc(16.0, 12.5, 7.6, 7.6, ink)
        p.disc(16.0, 12.5, 6.6, 6.6, gold)
        p.disc(14.4, 11.0, 3.3, 2.8, gold_hi, 170)
        p.ring(16.0, 12.5, 5.4, 0.7, gold_dk, 150)
        p.rect(12.5, 19.5, 7.0, 4.2, ink, 1.2)
        p.rect(13.2, 19.9, 5.6, 3.4, bronze, 0.8)
        p.rect(13.8, 23.6, 4.4, 2.2, ink, 0.6)
        p.rect(14.4, 23.9, 3.2, 1.4, bronze_hi, 0.4)
        p.line(16.0, 15.0, 16.0, 20.5, 1.3, ink)
        p.line(14.4, 17.0, 17.6, 17.0, 1.1, ink)
    elif name == "panel_hide":
        p.rect(4.5, 6.5, 23.0, 19.0, ink, 2.0)
        p.rect(6.2, 8.2, 19.6, 15.6, steel_dk, 1.2)
        p.rect(8.0, 10.0, 16.0, 3.0, bronze)
        for yy in (15.0, 18.0):
            p.rect(8.0, yy, 16.0, 1.8, steel_dk, 0.5)
        p.shape([(16.0, 12.8), (22.0, 19.0), (16.0, 19.0), (10.0, 19.0)], gold, gold_sh, 0.9)
        p.line(16.0, 14.8, 16.0, 21.6, 1.6, gold_hi)
        p.shape([(16.0, 24.6), (13.0, 21.0), (19.0, 21.0)], gold_hi, gold_sh, 0.7)
    elif name == "panel_show":
        p.rect(4.5, 6.5, 23.0, 19.0, ink, 2.0)
        p.rect(6.2, 8.2, 19.6, 15.6, steel_dk, 1.2)
        p.rect(8.0, 10.0, 16.0, 3.0, bronze)
        for yy in (15.0, 18.0):
            p.rect(8.0, yy, 16.0, 1.8, steel_dk, 0.5)
        p.shape([(16.0, 22.6), (10.0, 14.8), (22.0, 14.8)], gold, gold_sh, 0.9)
        p.line(16.0, 16.5, 16.0, 21.0, 1.6, gold_hi)
    elif name == "wind":
        p.line(4.0, 12.0, 21.0, 12.0, 2.6, ink)
        p.line(4.0, 12.0, 21.0, 12.0, 1.5, cream)
        p.ring(21.0, 9.0, 3.2, 2.4, ink, 255, 270, 450)
        p.ring(21.0, 9.0, 3.2, 1.3, steel_hi, 255, 270, 450)
        p.line(6.0, 17.5, 25.0, 17.5, 2.4, ink)
        p.line(6.0, 17.5, 25.0, 17.5, 1.3, gold)
        p.ring(25.0, 20.6, 3.0, 2.2, ink, 255, 90, 270)
        p.ring(25.0, 20.6, 3.0, 1.2, gold_hi, 255, 90, 270)
        p.line(4.0, 23.0, 17.0, 23.0, 2.2, ink)
        p.line(4.0, 23.0, 17.0, 23.0, 1.1, cream)
    elif name == "network":
        p.disc(16.0, 16.0, 11.2, 11.2, ink)
        p.disc(16.0, 16.0, 10.0, 10.0, blue_dk)
        p.disc(16.0, 16.0, 9.2, 9.2, blue)
        p.ring(16.0, 16.0, 9.2, 0.9, blue_hi)
        p.ring(16.0, 16.0, 4.6, 0.8, cream)
        p.line(16.0, 6.8, 16.0, 25.2, 0.8, cream)
        p.line(6.8, 16.0, 25.2, 16.0, 0.8, cream)
        p.ring(16.0, 16.0, 8.6, 0.9, cream, 170, 300, 420)
        p.disc(22.0, 10.0, 3.0, 3.0, gold)
        p.disc(21.4, 9.4, 1.0, 1.0, gold_hi)
    elif name == "profile":
        # Framed classical hero bust with bronze helmet crest.
        p.rect(4.0, 4.0, 24.0, 24.0, ink, 4.0)
        p.rect(5.5, 5.5, 21.0, 21.0, bronze_dk, 3.0)
        p.rect(7.0, 7.0, 18.0, 18.0, blue_dk, 2.0)
        p.poly([(8.5, 24.0), (11.0, 17.5), (21.0, 17.5), (23.5, 24.0)], ink)
        p.poly([(9.5, 23.2), (11.6, 18.3), (20.4, 18.3), (22.5, 23.2)], red)
        p.poly([(16.0, 18.3), (13.0, 23.2), (19.0, 23.2)], red_hi, 120)
        p.disc(16.0, 12.6, 4.0, 4.4, ink)
        p.disc(16.0, 12.6, 3.4, 3.8, bronze)
        p.poly([(12.5, 12.2), (16.0, 7.6), (19.5, 12.2), (20.0, 16.0), (17.8, 14.6),
                (16.0, 16.4), (14.2, 14.6), (12.0, 16.0)], bronze_hi)
        p.poly([(12.8, 12.4), (16.0, 8.6), (19.2, 12.4), (18.0, 13.8), (16.0, 12.2), (14.0, 13.8)], gold)
        p.line(13.0, 9.2, 16.0, 5.8, 1.5, red)
        p.line(16.0, 5.8, 19.0, 9.2, 1.5, red)
        p.line(13.6, 9.4, 16.0, 6.5, 0.8, red_hi)
        p.disc(14.4, 14.0, 0.7, 0.6, ink)
        p.disc(17.6, 14.0, 0.7, 0.6, ink)
        p.line(16.0, 14.8, 16.0, 18.0, 0.9, ink)
        for rx, ry in ((6.0, 6.0), (26.0, 6.0), (6.0, 26.0), (26.0, 26.0)):
            p.disc(rx, ry, 1.0, 1.0, gold)
    elif name == "team":
        shield(10.0, 15.5, 13.0, 15.5, red, bronze, gold)
        shield(22.0, 15.5, 13.0, 15.5, blue, bronze, gold)
        p.line(14.0, 10.0, 18.0, 10.0, 1.6, cream)
        p.line(14.0, 21.0, 18.0, 21.0, 1.6, cream)
    else:
        filled_disc_badge(16, 16, 11.0, gold, gold_sh, gold_hi, gold_dk)
        p.ring(16, 16, 7.5, 1.0, gold_dk, 220)


def _icon_inside_tile(x, y):
    if x < 0 or y < 0 or x > 31 or y > 31:
        return False
    r = 3.8
    x0, y0, x1, y1 = 1.0, 1.0, 31.0, 31.0
    qx = min(max(x + 0.5, x0 + r), x1 - r)
    qy = min(max(y + 0.5, y0 + r), y1 - r)
    return (x + 0.5 - qx) ** 2 + (y + 0.5 - qy) ** 2 <= r * r or (x0 + r <= x + 0.5 <= x1 - r and y0 <= y + 0.5 <= y1) or (y0 + r <= y + 0.5 <= y1 - r and x0 <= x + 0.5 <= x1)


def style_icon(name, icon):
    """Sets the icon on a beveled obsidian/crimson tile with antique bronze rim."""
    out = Img(32, 32)
    seed = sum(ord(ch) for ch in name)
    mask = [[_icon_inside_tile(x, y) for x in range(32)] for y in range(32)]
    for y in range(32):
        for x in range(32):
            if not mask[y][x]:
                continue
            edge = any(not (0 <= x + dx < 32 and 0 <= y + dy < 32 and mask[y + dy][x + dx]) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            inner = any(not (0 <= x + dx < 32 and 0 <= y + dy < 32 and mask[y + dy][x + dx]) for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)))
            if edge:
                col = (255, 205, 120, 255) if (x <= 1 or y <= 1) else (86, 59, 29, 255)
            elif inner:
                col = (172, 125, 60, 255) if (x <= 2 or y <= 2) else (49, 34, 18, 255)
            else:
                dx = (x + 0.5 - 16.0) / 16.0
                dy = (y + 0.5 - 16.0) / 16.0
                d = min(1.0, math.sqrt(dx * dx + dy * dy))
                glow = max(0.0, 1.0 - d * 1.12) ** 1.5
                noise = ((x * 37 + y * 17 + seed * 13) % 9) - 4
                r = int(12 + glow * 39 + noise * 0.7)
                g = int(10 + glow * 22 + noise * 0.5)
                b = int(9 + glow * 14 + noise * 0.4)
                col = (r, g, b, 255)
            out.px[y][x] = col
    # Paste the original icon over the tile interior.
    for y in range(32):
        for x in range(32):
            if not mask[y][x]:
                continue
            edge = any(not (0 <= x + dx < 32 and 0 <= y + dy < 32 and mask[y + dy][x + dx]) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            inner = any(not (0 <= x + dx < 32 and 0 <= y + dy < 32 and mask[y + dy][x + dx]) for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)))
            if edge or inner:
                continue
            sr, sg, sb, sa = icon.px[y][x]
            if sa <= 0:
                continue
            dr, dg, db, _ = out.px[y][x]
            f = sa / 255.0
            out.px[y][x] = (int(dr * (1 - f) + sr * f), int(dg * (1 - f) + sg * f), int(db * (1 - f) + sb * f), 255)
    return out



def _faction_medallion(key):
    """Draws an original round faction medallion (192x192) for the faction selector."""
    pen = IconPen(48, 4)
    if key == "lacedaemonian":
        q = ScaledPen(pen, 48.0 / 100.0)
        draw_spartan_shield(q, 50.0, 50.0, 43.0, True, -0.33)
        return pen.finish()

    # Shared bronze/gold studded rim for the Egyptian and Persian medallions.
    pen.disc(24.5, 25.0, 23.3, 23.3, (0, 0, 0, 145), 145)
    pen.disc(24.0, 24.0, 22.9, 22.9, c("#1b120b"))
    pen.disc(24.0, 24.0, 22.1, 22.1, c("#a97833"))
    pen.disc(24.0, 23.6, 21.3, 21.3, c("#edc777"))
    pen.disc(24.0, 23.6, 20.2, 20.2, c("#62431f"))
    for a in range(0, 360, 30):
        ang = math.radians(a + 15)
        sx = 24.0 + math.cos(ang) * 21.1
        sy = 24.0 + math.sin(ang) * 21.1
        pen.disc(sx, sy, 0.75, 0.75, c("#3b2410"))
        pen.disc(sx - 0.15, sy - 0.15, 0.45, 0.45, c("#ffe3a2"))
    if key == "egyptian":
        pen.disc(24.0, 23.6, 19.2, 19.2, c("#143f4c"))
        pen.disc(24.0, 23.6, 17.8, 17.8, c("#1d5a67"))
        pen.ring(24.0, 23.6, 17.0, 0.7, c("#d2a646"), 235)
        # Winged sun above two original geometric pyramids.
        for side in (-1, 1):
            for row in range(4):
                y0 = 17.4 + row * 1.8
                length = 13.5 - row * 1.6
                x0 = 24.0 + side * 3.2
                x1 = x0 + side * length
                layer = (c("#f5d67c"), c("#d9ac4f"), c("#b98a37"), c("#936a28"))[row]
                pen.shape([(x0, y0), (x1, y0 - 0.6), (x1 + side * 1.0, y0 + 1.2), (x0, y0 + 2.0)], layer, c("#3a2814"), 0.22)
        pen.disc(24.0, 18.6, 4.4, 4.4, c("#6e4518"))
        pen.disc(23.7, 18.2, 3.9, 3.9, c("#f7d47a"))
        pen.disc(23.0, 17.5, 1.8, 1.8, c("#fff0b3"))
        pen.ring(24.0, 18.4, 4.2, 0.55, c("#fff0b0"), 210, 200, 340)
        pen.shape([(11.0, 35.6), (19.5, 25.7), (28.0, 35.6)], c("#e8bd55"), c("#3b2913"), 0.45)
        pen.poly([(19.5, 25.7), (28.0, 35.6), (21.4, 35.6)], c("#ad7c2d"), 220)
        pen.line(19.5, 26.4, 19.5, 35.2, 0.5, c("#ffe5a6"), 200)
        pen.shape([(25.8, 36.6), (31.2, 29.7), (36.6, 36.6)], c("#d8aa45"), c("#3b2913"), 0.40)
        pen.poly([(31.2, 29.7), (36.6, 36.6), (32.8, 36.6)], c("#9d6f27"), 220)
        pen.rect(10.0, 36.0, 28.0, 0.9, c("#e9c46b"), 0.4)
    else:
        pen.disc(24.0, 23.6, 19.2, 19.2, c("#102a4a"))
        pen.disc(24.0, 23.6, 17.8, 17.8, c("#1b4675"))
        pen.ring(24.0, 23.6, 17.0, 0.7, c("#d3ad59"), 235)
        # Stylised original Persian archer bow and arrow on a lapis field.
        for side in (-1, 1):
            for row in range(3):
                y0 = 20.4 + row * 2.0
                length = 11.5 - row * 1.8
                x0 = 24.0 + side * 6.0
                x1 = x0 + side * length
                pen.shape([(x0, y0), (x1, y0 - 0.4), (x1 + side * 0.8, y0 + 1.0), (x0, y0 + 1.6)],
                          c("#d7b15d") if row == 1 else c("#a98643"), c("#17263b"), 0.18)
        top = (24.0 + math.cos(math.radians(-68)) * 12.2, 23.6 + math.sin(math.radians(-68)) * 12.2)
        bottom = (24.0 + math.cos(math.radians(68)) * 12.2, 23.6 + math.sin(math.radians(68)) * 12.2)
        pen.ring(24.0, 23.6, 12.2, 1.8, c("#4a2d16"))
        pen.ring(24.0, 23.6, 12.2, 1.15, c("#e8c46c"), 255, -68, 68)
        pen.line(top[0], top[1], bottom[0], bottom[1], 0.45, c("#f5e3a8"), 230)
        pen.line(12.2, 23.6, 36.8, 23.6, 1.25, c("#372113"))
        pen.line(12.2, 23.6, 37.0, 23.6, 0.75, c("#f0da9c"))
        pen.shape([(39.0, 23.6), (35.2, 21.3), (36.0, 23.6), (35.2, 25.9)], c("#f6df9e"), c("#2c1b0e"), 0.32)
        for k in range(3):
            pen.line(11.2 - k * 0.7, 23.6, 8.6 - k * 0.7, 22.4 + k * 1.2, 0.55, c("#d8ad55"))
            pen.line(11.2 - k * 0.7, 23.6, 8.6 - k * 0.7, 24.8 - k * 1.2, 0.55, c("#d8ad55"))
        pen.disc(24.0, 23.6, 2.2, 2.2, c("#6b431d"))
        pen.disc(23.6, 23.2, 1.6, 1.6, c("#e6bd64"))
    return pen.finish()


def make_faction_banners():
    """Generates three original ribbon banners with medallions for the faction selection screen."""
    specs = (
        ("lacedaemonian", "#8a241d", "#5d1612", "#40100d", "#ddb057", "#f4d891", "meander"),
        ("egyptian", "#c3972c", "#977018", "#6d500f", "#2a606c", "#f0cb73", "stripes"),
        ("persian", "#24558c", "#173c68", "#102b4a", "#d8b15b", "#f3d691", "diamonds"),
    )
    for key, base, dark, deep, trim, trim_hi, pattern in specs:
        img = Img(280, 500)
        shadow = [(64, 172), (240, 172), (240, 416), (152, 496), (56, 416)]
        img.poly(shadow, (0, 0, 0, 145), 145)
        img.poly([(52, 158), (232, 158), (232, 410), (142, 486), (48, 410)], (22, 16, 11, 255), 255)
        img.poly([(58, 164), (226, 164), (226, 404), (140, 474), (58, 404)], c(base), 255)
        img.poly([(58, 164), (94, 164), (94, 434), (58, 404)], c(deep, 95), 95)
        img.poly([(190, 164), (226, 164), (226, 404), (190, 438)], c(dark, 145), 145)
        img.poly([(122, 164), (158, 164), (158, 454), (140, 474), (122, 454)], (255, 255, 255, 22), 22)
        # Trim edges and pointed tail.
        for pts in ([(58, 164), (58, 404), (140, 474)], [(226, 164), (226, 404), (140, 474)]):
            for i in range(len(pts) - 1):
                img.line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], c("#2a1b0e"), 5)
                img.line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], c(trim), 2)
        img.line(62, 408, 140, 470, c(trim_hi, 210), 1)
        img.line(222, 408, 140, 470, c(trim_hi, 210), 1)
        # Ornamental patterns along both ribbon edges.
        for side_x in (72, 208):
            if pattern == "meander":
                for y in range(184, 396, 24):
                    img.line(side_x - 6, y, side_x + 6, y, c(trim, 225), 2)
                    img.line(side_x + 6, y, side_x + 6, y + 10, c(trim, 225), 2)
                    img.line(side_x + 6, y + 10, side_x - 2, y + 10, c(trim, 225), 2)
                    img.line(side_x - 2, y + 10, side_x - 2, y + 5, c(trim, 225), 2)
            elif pattern == "stripes":
                for y in range(184, 396, 20):
                    img.rect(side_x - 7, y, 14, 8, c(trim, 215))
                    img.rect(side_x - 4, y + 2, 8, 4, c(trim_hi, 210))
                    img.rect(side_x - 1, y - 3, 2, 2, c(trim_hi, 220))
            else:
                for y in range(184, 398, 22):
                    img.poly([(side_x, y), (side_x + 5, y + 6), (side_x, y + 12), (side_x - 5, y + 6)], c(trim, 225), 225)
                    img.disc(side_x, y + 6, 1.9, 1.9, c(deep))
                    img.disc(side_x - 0.4, y + 5.6, 0.9, 0.9, c(trim_hi, 230), 230)
        medallion = _faction_medallion(key)
        img.paste_scaled(medallion, 44, 4, 192, 192)
        img.save_bmp(os.path.join(UI, "ui_faction_" + key + ".bmp"))

def make_icons():
    names = ["gold", "wood", "food", "pop", "attack", "attack_move", "stop", "patrol", "stance_aggressive",
             "stance_defensive", "stance_hold", "stance_passive", "formation_line", "formation_column",
             "formation_free", "build", "repair", "gather", "hunt", "salvage", "rally", "research", "craft",
             "train", "upgrade", "sell", "ability", "skill", "weapon", "shield", "pause", "play", "speed",
             "help", "debug", "missions", "save", "load", "language", "exit", "options", "back", "ok", "lock",
             "hero", "worker", "soldier", "building", "check", "cross", "arrow_left", "arrow_right",
             "scroll_up", "scroll_down", "sound", "mute", "audio", "keys", "faction", "tech", "guide",
             "chat", "diplomacy", "home", "map", "color", "panel_hide", "panel_show", "wind", "network", "profile", "team", "tips",
             "axe", "move", "mount", "embark"]
    for name in names:
        pen = IconPen()
        draw_icon(name, pen)
        style_icon(name, pen.finish()).save_bmp(os.path.join(UI, "ui_i_" + name + ".bmp"))


def draw_equipment_icon(eid, p):
    """Draws one distinct, representative 32x32 icon for an equipment id."""
    gold = c("#f5c84f"); gold_hi = c("#fff2b2"); gold_dk = c("#a9701b"); gold_sh = c("#4a2e0a")
    bronze = c("#c18e47"); bronze_dk = c("#735023"); bronze_hi = c("#f0cb88")
    wood = c("#b97838"); wood_dk = c("#673c18"); wood_hi = c("#e6ad6c")
    steel = c("#d3dce2"); steel_hi = c("#f8fcff"); steel_dk = c("#6d7d88"); steel_sh = c("#252e36")
    cream = c("#f7eed9"); parchment = c("#e7d6b2"); parch_dk = c("#ac966d")
    blue = c("#3d78b8"); blue_hi = c("#92c8f4"); blue_dk = c("#1e426b")
    red = c("#c93629"); red_hi = c("#ff8464"); red_dk = c("#741c16")
    wicker = c("#d8b06b"); wicker_dk = c("#9a6b2f"); wicker_hi = c("#f2d79a")
    ivory = c("#f4e8cf"); ivory_dk = c("#b9a27a")
    stone = c("#918b7e"); stone_hi = c("#c7c0b0"); stone_dk = c("#5d584e")
    ink = c("#17110c"); shadow = (0, 0, 0, 140)

    def blade(cx, cy, length, angle, width, fill=steel, hi=steel_hi, hilt=gold, guard=7.0, grip=5.0, out=steel_sh):
        a = math.radians(angle)
        dx, dy = math.cos(a), math.sin(a)
        nx, ny = -dy, dx
        tip = (cx + dx * length * 0.55, cy + dy * length * 0.55)
        base = (cx - dx * length * 0.38, cy - dy * length * 0.38)
        w = width * 0.5
        p.shape([tip, (base[0] + nx * w, base[1] + ny * w), (base[0] - nx * w, base[1] - ny * w)], fill, out, 0.9)
        p.line(base[0] + nx * w * 0.55, base[1] + ny * w * 0.55, tip[0] - dx * 1.2, tip[1] - dy * 1.2, 0.8, hi)
        gb = (base[0] - dx * 0.3, base[1] - dy * 0.3)
        p.line(gb[0] + nx * guard * 0.5, gb[1] + ny * guard * 0.5,
               gb[0] - nx * guard * 0.5, gb[1] - ny * guard * 0.5, 2.5, ink)
        p.line(gb[0] + nx * guard * 0.5, gb[1] + ny * guard * 0.5,
               gb[0] - nx * guard * 0.5, gb[1] - ny * guard * 0.5, 1.5, hilt)
        ge = (gb[0] - dx * grip, gb[1] - dy * grip)
        p.line(gb[0], gb[1], ge[0], ge[1], 2.6, ink)
        p.line(gb[0], gb[1], ge[0], ge[1], 1.6, wood_dk)
        p.disc(ge[0], ge[1], 1.7, 1.7, hilt)
        p.disc(ge[0] - dx * 0.5, ge[1] - dy * 0.5, 0.7, 0.7, gold_hi)

    def spear(x0, y0, x1, y1, shaft_w, head_len, head_w, shaft=wood, head=steel, bands=False, butt=False, broad=False):
        p.line(x0 + 0.7, y0 + 0.9, x1 + 0.7, y1 + 0.9, shaft_w + 1.2, ink)
        p.line(x0, y0, x1, y1, shaft_w, shaft)
        p.line(x0 + 0.6, y0 - 0.4, x1 + 0.6, y1 - 0.4, max(0.6, shaft_w * 0.35), wood_hi)
        dx, dy = x1 - x0, y1 - y0
        d = max(0.001, math.hypot(dx, dy))
        dx, dy = dx / d, dy / d
        nx, ny = -dy, dx
        base = (x1 - dx * 1.2, y1 - dy * 1.2)
        tip = (x1 + dx * head_len, y1 + dy * head_len)
        hw = head_w * 0.5
        if broad:
            pts = [tip, (base[0] + nx * hw, base[1] + ny * hw), (base[0] - nx * hw, base[1] - ny * hw)]
            p.shape(pts, head, ink, 1.0)
            p.line(base[0], base[1], tip[0] - dx * 1.0, tip[1] - dy * 1.0, 0.7, steel_hi)
            p.line(base[0] - nx * hw, base[1] - ny * hw, base[0] + nx * hw, base[1] + ny * hw, 1.6, bronze_dk)
        else:
            pts = [tip, (base[0] + nx * hw, base[1] + ny * hw), (base[0] - nx * hw, base[1] - ny * hw)]
            p.shape(pts, head, ink, 0.8)
            p.line(base[0], base[1], tip[0] - dx * 0.8, tip[1] - dy * 0.8, 0.6, steel_hi)
            p.line(base[0] + nx * hw * 0.7, base[1] + ny * hw * 0.7, base[0] - nx * hw * 0.7, base[1] - ny * hw * 0.7, 1.3, bronze_dk)
        if bands:
            for t in (0.12, 0.28):
                bx = x1 - dx * (d * t)
                by = y1 - dy * (d * t)
                p.line(bx + nx * shaft_w * 0.8, by + ny * shaft_w * 0.8, bx - nx * shaft_w * 0.8, by - ny * shaft_w * 0.8, 1.5, gold_dk)
        if butt:
            p.disc(x0, y0, 1.7, 1.7, bronze_dk)
            p.disc(x0 - 0.4, y0 - 0.4, 0.8, 0.8, bronze_hi)

    def shield_round(cx, cy, r, fill, rim, emblem=None, wicker_weave=False):
        p.disc(cx + 0.6, cy + 0.8, r + 0.8, r + 0.8, shadow)
        p.disc(cx, cy, r + 1.0, r + 1.0, rim)
        p.disc(cx, cy, r, r, fill)
        p.ring(cx, cy, r - 1.2, 1.3, shade_icon(rim, 0.72), 220, 25, 170)
        p.ring(cx, cy, r - 1.2, 1.1, shade_icon(rim, 1.25), 190, 200, 335)
        if wicker_weave:
            for off in (-r * 0.55, -r * 0.2, r * 0.2, r * 0.55):
                span = math.sqrt(max(0.0, (r - 1.6) ** 2 - off ** 2))
                p.line(cx - span, cy + off, cx + span, cy + off, 0.7, wicker_dk, 180)
                p.line(cx + off, cy - span, cx + off, cy + span, 0.7, wicker_hi, 150)
        if emblem == "lambda":
            p.line(cx - 2.7, cy + 3.8, cx, cy - 3.6, 1.8, gold_hi)
            p.line(cx, cy - 3.6, cx + 2.8, cy + 3.8, 1.8, gold_hi)
            p.line(cx - 2.9, cy + 4.2, cx - 0.2, cy - 3.4, 0.7, gold_dk)
        p.disc(cx, cy, r * 0.24, r * 0.24, gold_sh)
        p.disc(cx, cy - 0.2, r * 0.2, r * 0.2, gold)
        p.disc(cx - 0.6, cy - 0.7, r * 0.08, r * 0.08, gold_hi)
        p.disc(cx - r * 0.45, cy - r * 0.48, 0.9, 0.9, cream, 200)

    def shade_icon(col, factor):
        return (max(0, min(255, int(col[0] * factor))), max(0, min(255, int(col[1] * factor))),
                max(0, min(255, int(col[2] * factor))), col[3])

    if eid == "fists":
        # Raised gauntleted fist and bronze wrist bracer.
        p.rect(9.5, 12.5, 13.0, 11.5, ink, 4.0)
        p.rect(10.2, 13.2, 11.6, 10.1, c("#d39a6c"), 3.4)
        for i in range(4):
            p.line(12.2 + i * 2.5, 14.0, 12.2 + i * 2.5, 17.8, 0.8, c("#8a5a35"), 220)
        p.line(11.6, 18.4, 20.6, 18.4, 0.9, c("#f1c49d"), 200)
        p.rect(10.4, 21.4, 11.2, 4.8, ink, 2.0)
        p.rect(11.0, 21.8, 10.0, 3.9, bronze, 1.8)
        p.line(12.0, 22.8, 20.0, 22.8, 0.8, gold_hi, 190)
        p.rect(20.8, 15.4, 3.0, 4.6, c("#d39a6c"), 1.5)
    elif eid == "short_spear":
        spear(7.0, 25.0, 23.5, 9.0, 1.9, 4.2, 4.4, shaft=wood, bands=False)
        p.line(10.6, 21.4, 13.0, 23.0, 1.3, red_dk)
        p.disc(8.2, 24.2, 1.2, 1.2, bronze_dk)
    elif eid == "sword":
        blade(15.0, 16.5, 22.0, -48.0, 4.0, guard=7.4, grip=5.0)
        p.star(10.3, 22.8, 4, 2.0, 0.8, gold_hi, rotation=-20)
    elif eid == "long_spear":
        spear(5.0, 27.0, 24.5, 7.5, 2.0, 4.6, 3.9, shaft=wood_dk, bands=True, butt=True)
        p.line(13.0, 19.0, 15.0, 21.4, 1.4, gold)
    elif eid == "short_bow":
        # Compact recurve bow facing right with a short arrow.
        for i in range(-9, 10):
            t = i / 9.0
            x = 13.0 + math.cos(t * math.pi / 2) * 6.4 - abs(t) * 2.0
            y = 16.0 + t * 9.0
            p.line(x, y, x + 0.9, y + 0.4, 2.0, wood if abs(i) < 7 else bronze)
        p.line(13.4, 9.0, 13.4, 23.0, 0.8, cream, 220)
        p.line(11.0, 16.0, 25.0, 16.0, 1.2, wood_hi)
        p.poly([(24.0, 14.6), (27.0, 16.0), (24.0, 17.4)], steel, 255)
        p.line(8.0, 16.0, 13.0, 16.0, 0.9, red, 220)
    elif eid == "war_axe":
        # Long two-handed bearded axe with dark steel head.
        p.line(8.5, 26.0, 20.5, 6.0, 3.3, ink)
        p.line(8.5, 26.0, 20.5, 6.0, 2.1, wood)
        p.line(9.2, 25.6, 21.0, 6.4, 0.7, wood_hi, 190)
        for y in (18.5, 21.5, 24.0):
            p.line(8.0, y, 13.0, y - 2.0, 1.6, red_dk)
        p.shape([(18.0, 8.6), (21.0, 4.6), (26.5, 6.0), (25.6, 12.2), (22.2, 15.0), (19.0, 12.8)], steel, ink, 1.2)
        p.line(21.2, 6.2, 25.2, 7.2, 0.8, steel_hi)
        p.line(22.4, 12.4, 25.0, 8.4, 0.8, steel_dk)
        p.rect(18.7, 9.2, 3.0, 3.6, bronze_dk, 1.0)
        p.disc(20.5, 6.0, 1.4, 1.4, bronze)
    elif eid == "long_bow":
        # Tall composite bow with gold tips and a long nocked arrow.
        for i in range(-12, 13):
            t = i / 12.0
            x = 13.5 + math.cos(t * math.pi / 2) * 8.0 - abs(t) * 2.6
            y = 16.0 + t * 12.0
            col = gold if abs(i) > 9 else wood_dk
            p.line(x, y, x + 1.0, y + 0.4, 2.2, col)
        p.line(13.2, 4.4, 13.2, 27.6, 0.8, cream, 230)
        p.line(9.0, 16.0, 26.0, 16.0, 1.3, wood_hi)
        p.poly([(25.2, 14.5), (28.0, 16.0), (25.2, 17.5)], steel_hi, 255)
        p.line(10.0, 16.0, 13.2, 16.0, 0.9, gold, 240)
        p.disc(10.0, 16.0, 1.0, 1.0, blue_hi)
    elif eid == "battering_ram":
        # Wheeled timber ram with bronze ram head.
        p.rect(5.0, 14.0, 23.0, 3.0, ink, 1.2)
        p.rect(5.6, 14.5, 21.8, 2.0, wood_dk, 0.9)
        p.line(6.0, 17.0, 6.0, 22.0, 1.4, wood_dk)
        p.line(26.5, 17.0, 26.5, 22.0, 1.4, wood_dk)
        p.rect(9.0, 17.0, 15.5, 5.0, ink, 2.2)
        p.rect(9.6, 17.5, 14.3, 4.0, wood, 1.8)
        p.line(10.5, 18.6, 22.5, 18.6, 0.8, wood_hi, 200)
        p.rect(19.5, 15.8, 2.6, 7.4, bronze_dk, 0.8)
        p.shape([(23.0, 15.6), (28.6, 17.0), (28.6, 21.6), (23.0, 22.4), (21.8, 19.0)], bronze, ink, 1.1)
        p.line(24.0, 17.2, 27.2, 17.8, 0.8, gold_hi, 220)
        for cx in (11.2, 22.0):
            p.disc(cx, 23.4, 3.3, 3.3, ink)
            p.disc(cx, 23.4, 2.5, 2.5, wood_dk)
            p.disc(cx, 23.4, 1.1, 1.1, bronze)
    elif eid == "pelta":
        # Light wicker crescent-round peltast shield.
        shield_round(16.0, 16.2, 9.8, wicker, bronze_dk, emblem=None, wicker_weave=True)
        p.ring(16.0, 16.2, 7.4, 1.0, wicker_hi, 220, 190, 340)
        p.poly([(10.0, 19.0), (12.0, 22.5), (16.0, 24.8), (20.0, 22.5), (22.0, 19.0), (18.5, 22.2), (16.0, 23.4), (13.5, 22.2)], wicker_dk, 190)
    elif eid == "aspis":
        shield_round(16.0, 16.0, 12.0, red, bronze, emblem="lambda")
        p.ring(16.0, 16.0, 9.8, 0.7, gold_hi, 160, 200, 330)
    elif eid == "dual_swords":
        blade(10.8, 18.6, 19.2, -52.0, 3.4, hilt=gold, guard=6.0, grip=4.2)
        blade(21.2, 18.6, 19.2, -128.0, 3.4, hilt=gold, guard=6.0, grip=4.2)
        p.line(10.5, 24.0, 8.2, 26.4, 1.8, red_dk)
        p.line(21.5, 24.0, 23.8, 26.4, 1.8, red_dk)
        p.disc(16.0, 25.0, 1.4, 1.4, gold_dk)
    elif eid == "catapult_stone":
        # Hurled stone with trails and a small bronze band.
        p.disc(17.0, 16.5, 8.8, 8.8, ink)
        p.disc(16.6, 16.0, 7.8, 7.8, stone)
        p.disc(14.0, 13.4, 3.0, 3.0, stone_hi, 190)
        p.disc(19.2, 18.6, 2.2, 2.2, stone_dk, 180)
        p.line(12.0, 18.0, 19.0, 12.0, 1.5, bronze_dk)
        p.line(12.0, 18.0, 19.0, 12.0, 0.7, bronze_hi)
        for k in range(3):
            p.line(2.0 + k, 12.0 + k * 4.0, 8.0 + k * 0.5, 12.2 + k * 3.4, 1.4, cream, 170 - k * 25)
            p.disc(4.0 + k * 1.2, 12.0 + k * 4.0, 0.7, 0.7, gold_hi, 180)
    elif eid == "naval_ram":
        # Bronze warship beak over a small wave.
        p.line(4.0, 20.0, 26.0, 13.0, 3.0, wood_dk)
        p.line(4.0, 19.2, 25.0, 12.4, 1.0, wood_hi, 190)
        p.shape([(23.0, 10.5), (29.0, 14.5), (25.5, 18.0), (21.5, 17.0), (20.0, 13.2)], bronze, ink, 1.2)
        p.line(23.5, 12.0, 27.0, 14.2, 0.8, gold_hi, 230)
        p.disc(23.2, 14.6, 1.0, 1.0, ink)
        p.rect(7.0, 16.0, 5.0, 5.0, red_dk, 1.0)
        p.line(9.5, 17.0, 9.5, 12.0, 1.2, wood_dk)
        p.shape([(9.5, 12.0), (15.0, 13.6), (9.5, 15.4)], cream, ink, 0.8)
        for k in range(3):
            p.ring(7.0 + k * 8.0, 25.0 - (k % 2), 4.2 - k * 0.3, 1.0, blue_hi, 210 - k * 25, 200, 340)
    elif eid == "tusks":
        # Two curved ivory tusks, ivory elevated and outlined.
        for x, flip in ((11.2, -1), (20.8, 1)):
            pts = [(x, 25.0), (x + flip * 0.2, 18.0), (x + flip * 2.5, 12.0), (x + flip * 6.0, 8.6),
                   (x + flip * 3.8, 13.6), (x + flip * 2.4, 19.0), (x + flip * 2.2, 25.0)]
            p.shape(pts, ivory, ink, 1.1)
            p.line(x + flip * 1.0, 21.0, x + flip * 3.2, 12.2, 0.8, ivory_dk, 210)
            p.line(x + flip * 0.4, 20.0, x + flip * 1.6, 14.0, 0.6, cream, 220)
        p.rect(9.4, 23.6, 13.4, 2.8, bronze_dk, 1.0)
        p.line(10.5, 24.8, 21.8, 24.8, 0.8, gold_hi, 200)
        p.disc(16.0, 25.2, 1.5, 1.5, gold)
    elif eid == "bolt_thrower":
        # Mounted heavy crossbow with loaded bolt.
        p.rect(13.8, 18.0, 4.4, 8.0, ink, 1.2)
        p.rect(14.4, 18.4, 3.2, 7.2, wood)
        p.rect(10.0, 23.8, 12.0, 2.8, wood_dk, 1.0)
        p.line(8.0, 11.0, 24.0, 11.0, 2.6, ink)
        p.line(8.0, 11.0, 24.0, 11.0, 1.6, wood_hi)
        p.polyline([(8.0, 10.0), (6.0, 16.0), (8.0, 21.0)], 1.6, wood)
        p.polyline([(24.0, 10.0), (26.0, 16.0), (24.0, 21.0)], 1.6, wood)
        p.line(6.0, 16.0, 16.0, 16.0, 0.8, cream, 220)
        p.line(16.0, 16.0, 26.0, 16.0, 0.8, cream, 220)
        p.line(6.0, 22.0, 26.0, 22.0, 0.8, cream, 200)
        p.line(15.0, 16.0, 27.0, 16.0, 1.8, wood_dk)
        p.poly([(26.0, 14.2), (29.0, 16.0), (26.0, 17.8)], steel_hi, 255)
        p.rect(15.6, 9.5, 3.2, 2.8, bronze, 0.8)
        p.disc(13.8, 16.0, 1.4, 1.4, gold_dk)
        p.disc(13.8, 16.0, 0.8, 0.8, gold_hi)
    elif eid == "heavy_spear":
        # Thick two-handed war spear with broad bronze-collared head.
        spear(6.0, 26.5, 23.0, 8.5, 2.8, 5.6, 6.2, shaft=wood_dk, bands=True, butt=True, broad=True)
        p.line(18.8, 12.0, 21.4, 14.4, 1.7, gold)
        p.line(17.6, 13.4, 20.2, 15.8, 1.4, bronze_dk)
        p.rect(7.0, 22.4, 5.5, 3.0, red_dk, 1.0)
        p.line(8.4, 24.0, 12.0, 21.2, 0.7, red_hi, 190)
    else:
        # Deterministic fallback emblem for future equipment ids.
        shield_round(16.0, 16.0, 9.5, wicker, bronze_dk)
        p.star(16.0, 16.0, 5, 5.0, 2.2, gold)


def make_equipment_icons():
    """Generates one unique 32x32 representative icon per equipment entry."""
    with open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8") as fh:
        equipment = json.load(fh).get("equipment", [])
    for item in equipment:
        eid = str(item.get("id", "")).strip()
        if not eid:
            continue
        pen = IconPen()
        draw_equipment_icon(eid, pen)
        style_icon("equip_" + eid, pen.finish()).save_bmp(os.path.join(UI, "ui_i_equip_" + eid + ".bmp"))


def _downscale_area(src, dw, dh):
    """Area-averaged downscale that preserves alpha and avoids noisy pixel skipping."""
    out = Img(dw, dh)
    for y in range(dh):
        sy0 = y * src.h / float(dh)
        sy1 = (y + 1) * src.h / float(dh)
        iy0 = max(0, int(math.floor(sy0)))
        iy1 = min(src.h, int(math.ceil(sy1)))
        for x in range(dw):
            sx0 = x * src.w / float(dw)
            sx1 = (x + 1) * src.w / float(dw)
            ix0 = max(0, int(math.floor(sx0)))
            ix1 = min(src.w, int(math.ceil(sx1)))
            ra = ga = ba = aa = weight_sum = 0.0
            for sy in range(iy0, iy1):
                wy = min(sy1, sy + 1.0) - max(sy0, float(sy))
                if wy <= 0.0:
                    continue
                for sx in range(ix0, ix1):
                    wx = min(sx1, sx + 1.0) - max(sx0, float(sx))
                    if wx <= 0.0:
                        continue
                    r, g, b, a = src.px[sy][sx]
                    if a <= 0:
                        continue
                    w = wx * wy
                    af = a / 255.0
                    ra += r * af * w
                    ga += g * af * w
                    ba += b * af * w
                    aa += af * w
                    weight_sum += w
            if aa > 0.0001:
                out.px[y][x] = (int(round(ra / aa)), int(round(ga / aa)), int(round(ba / aa)),
                                int(round(255.0 * aa / max(weight_sum, 0.0001))))
    return out


def make_building_icons():
    """Generates one unique 32x32 command icon for every building sprite."""
    base = os.path.join(ASSETS, "Sprites", "buildings")
    for fn in sorted(os.listdir(base)):
        if not fn.startswith("b_") or not fn.endswith(".bmp") or fn.endswith("_sheet.bmp"):
            continue
        building_id = fn[2:-4]
        src = load_bmp(os.path.join(base, fn))
        fit = 25
        ratio = min(fit / float(max(1, src.w)), fit / float(max(1, src.h)))
        dw = max(1, int(round(src.w * ratio)))
        dh = max(1, int(round(src.h * ratio)))
        small = _downscale_area(src, dw, dh)
        icon = Img(32, 32)
        dx = (32 - dw) // 2
        dy = (32 - dh) // 2
        for y in range(dh):
            for x in range(dw):
                r, g, b, a = small.px[y][x]
                if a <= 0:
                    continue
                icon.blend(dx + x + 1, dy + y + 2, (0, 0, 0, int(a * 0.42)), int(a * 0.42))
                icon.px[dy + y][dx + x] = (r, g, b, a)
        style_icon("b_" + building_id, icon).save_bmp(os.path.join(UI, "ui_i_b_" + building_id + ".bmp"))


def draw_tech_icon(tid, p):
    """Draws one distinct 32x32 emblem for every technology/upgrade."""
    gold = c("#f5c84f"); gold_hi = c("#fff2b2"); gold_dk = c("#a9701b"); gold_sh = c("#4a2e0a")
    bronze = c("#c18e47"); bronze_dk = c("#735023"); bronze_hi = c("#f0cb88")
    wood = c("#b97838"); wood_dk = c("#673c18"); wood_hi = c("#e6ad6c")
    steel = c("#d3dce2"); steel_hi = c("#f8fcff"); steel_dk = c("#6d7d88"); steel_sh = c("#252e36")
    cream = c("#f7eed9"); parchment = c("#e7d6b2"); parch_dk = c("#ac966d")
    blue = c("#3d78b8"); blue_hi = c("#92c8f4"); blue_dk = c("#1e426b"); blue_sh = c("#102338")
    red = c("#c93629"); red_hi = c("#ff8464"); red_dk = c("#741c16"); red_sh = c("#3b0e0b")
    green = c("#64ad55"); green_hi = c("#b7e69b"); green_dk = c("#346a30")
    orange = c("#e58a28"); orange_hi = c("#ffd168")
    ivory = c("#f4e8cf"); ivory_dk = c("#b9a27a")
    stone = c("#918b7e"); stone_hi = c("#c7c0b0"); stone_dk = c("#5d584e")
    ink = c("#17110c"); shadow = (0, 0, 0, 140)

    def blade(cx, cy, length, angle, width=3.4, hilt=gold):
        a = math.radians(angle)
        dx, dy = math.cos(a), math.sin(a)
        nx, ny = -dy, dx
        tip = (cx + dx * length * 0.55, cy + dy * length * 0.55)
        base = (cx - dx * length * 0.38, cy - dy * length * 0.38)
        w = width * 0.5
        p.shape([tip, (base[0] + nx * w, base[1] + ny * w), (base[0] - nx * w, base[1] - ny * w)], steel, ink, 0.9)
        p.line(base[0] + nx * w * 0.55, base[1] + ny * w * 0.55, tip[0] - dx * 1.2, tip[1] - dy * 1.2, 0.8, steel_hi)
        gb = (base[0] - dx * 0.3, base[1] - dy * 0.3)
        p.line(gb[0] + nx * 3.5, gb[1] + ny * 3.5, gb[0] - nx * 3.5, gb[1] - ny * 3.5, 2.2, ink)
        p.line(gb[0] + nx * 3.2, gb[1] + ny * 3.2, gb[0] - nx * 3.2, gb[1] - ny * 3.2, 1.3, hilt)
        ge = (gb[0] - dx * 4.2, gb[1] - dy * 4.2)
        p.line(gb[0], gb[1], ge[0], ge[1], 2.3, ink)
        p.line(gb[0], gb[1], ge[0], ge[1], 1.3, wood_dk)
        p.disc(ge[0], ge[1], 1.5, 1.5, hilt)
        p.disc(ge[0] - dx * 0.4, ge[1] - dy * 0.4, 0.6, 0.6, gold_hi)

    def shield(cx, cy, r, fill, rim=gold, emblem=True):
        p.disc(cx + 0.5, cy + 0.7, r + 0.8, r + 0.8, shadow)
        p.disc(cx, cy, r + 1.0, r + 1.0, rim)
        p.disc(cx, cy, r, r, fill)
        p.ring(cx, cy, r - 1.1, 1.0, gold_hi, 200, 200, 335)
        if emblem:
            p.line(cx - 2.2, cy + 3.4, cx, cy - 3.4, 1.7, gold_hi)
            p.line(cx, cy - 3.4, cx + 2.3, cy + 3.4, 1.7, gold_hi)
            p.disc(cx, cy, 1.0, 1.0, gold_sh)

    if tid == "axe_forge":
        # Crossed war axe and forge hammer over an anvil, with sparks.
        p.line(8.5, 27.0, 22.0, 7.0, 3.0, ink)
        p.line(8.5, 27.0, 22.0, 7.0, 1.7, wood)
        p.line(9.2, 26.5, 22.5, 7.0, 0.6, wood_hi)
        p.shape([(19.4, 7.6), (22.0, 3.8), (27.4, 5.2), (26.4, 11.0), (23.2, 13.6), (20.0, 11.2)], steel, ink, 1.1)
        p.line(22.2, 5.4, 26.0, 6.2, 0.8, steel_hi)
        p.line(7.2, 8.0, 14.2, 17.0, 2.5, ink)
        p.line(7.2, 8.0, 14.2, 17.0, 1.4, wood_hi)
        p.rect(4.4, 5.8, 6.8, 4.6, ink, 1.2)
        p.rect(5.0, 6.4, 5.6, 3.4, bronze, 0.8)
        p.line(6.0, 7.2, 9.6, 7.2, 0.6, gold_hi)
        p.shape([(5.6, 22.0), (26.4, 22.0), (22.8, 18.0), (10.2, 18.0)], steel_dk, ink, 1.0)
        p.rect(8.0, 17.0, 16.0, 3.0, steel)
        p.rect(13.0, 22.0, 6.0, 4.4, steel_dk)
        p.rect(10.0, 26.0, 12.0, 2.0, ink)
        for sx, sy in ((11.0, 12.2), (17.0, 13.5), (20.5, 10.5)):
            p.star(sx, sy, 4, 2.0, 0.7, gold_hi)
    elif tid == "long_bow":
        # Tall composite bow, long nocked arrow and range chevrons.
        for i in range(-12, 13):
            t = i / 12.0
            x = 14.0 + math.cos(t * math.pi / 2.0) * 7.4 - abs(t) * 2.2
            y = 16.0 + t * 11.8
            p.line(x, y, x + 0.9, y + 0.3, 2.0, gold if abs(i) > 9 else wood_dk)
        p.line(13.4, 4.4, 13.4, 27.6, 0.8, cream, 230)
        p.line(9.0, 16.0, 25.5, 16.0, 1.8, ink)
        p.line(9.0, 16.0, 25.5, 16.0, 1.0, wood_hi)
        p.shape([(24.4, 13.8), (28.2, 16.0), (24.4, 18.2)], steel_hi, ink, 0.6)
        p.line(10.0, 16.0, 13.4, 16.0, 1.0, gold, 240)
        for cx, cy in ((4.0, 11.2), (6.8, 16.0), (4.0, 20.8)):
            p.line(cx - 1.2, cy - 1.5, cx + 1.2, cy, 1.0, gold_hi)
            p.line(cx + 1.2, cy, cx - 1.2, cy + 1.5, 1.0, gold_hi)
    elif tid == "bronze_cuirass":
        # Hammered bronze breastplate with a golden lambda.
        pts = [(9.0, 7.0), (13.0, 5.2), (16.0, 8.0), (19.0, 5.2), (23.0, 7.0), (25.0, 12.2), (21.8, 15.0),
               (22.6, 25.8), (9.4, 25.8), (10.2, 15.0), (7.0, 12.2)]
        p.shape(pts, bronze, ink, 1.2)
        p.shape([(10.4, 9.0), (13.0, 7.6), (16.0, 10.2), (19.0, 7.6), (21.6, 9.0), (20.6, 13.6), (16.0, 16.8), (11.4, 13.6)], bronze_hi, bronze_dk, 0.6)
        p.line(16.0, 10.5, 13.4, 22.8, 1.8, gold_hi)
        p.line(16.0, 10.5, 18.6, 22.8, 1.8, gold_hi)
        p.line(10.4, 23.6, 21.6, 23.6, 1.2, red_dk)
        p.disc(12.0, 20.2, 0.6, 0.6, gold_hi)
        p.disc(20.0, 20.2, 0.6, 0.6, gold_hi)
    elif tid == "logistics":
        # Supply crate, gold coin, route arrow and wagon wheel.
        p.rect(4.8, 16.4, 14.4, 10.4, ink, 1.4)
        p.rect(5.6, 17.2, 12.8, 8.8, wood, 1.0)
        p.line(5.8, 21.4, 18.2, 21.4, 0.8, wood_dk)
        p.line(12.0, 17.4, 12.0, 25.8, 0.8, wood_dk)
        p.rect(6.6, 18.2, 2.0, 2.0, gold)
        p.rect(14.6, 18.2, 2.0, 2.0, gold)
        p.disc(23.0, 9.6, 5.0, 5.0, ink)
        p.disc(22.8, 9.4, 4.2, 4.2, gold)
        p.ring(22.8, 9.4, 2.9, 0.8, gold_hi, 210)
        p.line(15.6, 15.2, 20.2, 12.2, 1.2, gold_hi)
        p.poly([(20.0, 10.0), (23.4, 12.0), (20.2, 14.2)], gold_hi, 255)
        p.ring(8.2, 26.4, 2.8, 1.1, bronze_dk)
        p.disc(8.2, 26.4, 1.0, 1.0, gold)
    elif tid == "discipline":
        # Red Spartan shield and upright spear.
        p.line(24.8, 5.0, 24.8, 27.8, 2.4, ink)
        p.line(24.8, 5.0, 24.8, 27.8, 1.2, wood_hi)
        p.shape([(23.2, 6.0), (24.8, 3.8), (26.4, 6.0)], steel_hi, ink, 0.6)
        shield(14.8, 17.2, 8.6, red, gold)
        p.line(9.0, 15.0, 14.8, 8.8, 1.4, red_hi, 190)
    elif tid == "spartiate_mobilization":
        # Crimson war banner with lambda, mustering spears behind.
        p.line(8.2, 5.0, 8.2, 27.6, 2.4, ink)
        p.line(8.2, 5.0, 8.2, 27.6, 1.2, wood_hi)
        p.shape([(9.0, 7.0), (26.4, 7.8), (24.0, 12.0), (26.4, 16.4), (9.0, 17.2)], red, ink, 1.0)
        p.line(9.4, 8.0, 24.8, 8.7, 0.8, gold_hi, 200)
        p.line(15.0, 15.4, 17.6, 9.6, 1.5, gold_hi)
        p.line(17.6, 9.6, 20.2, 15.4, 1.5, gold_hi)
        p.line(25.2, 6.0, 25.2, 26.0, 2.0, ink)
        p.line(25.2, 6.0, 25.2, 26.0, 1.0, gold_dk)
        p.shape([(24.0, 6.8), (25.2, 4.2), (26.4, 6.8)], steel_hi, ink, 0.5)
    elif tid == "hoplite_training":
        # Crossed drill spear and aspis shield.
        p.line(6.0, 26.5, 25.0, 6.0, 3.0, ink)
        p.line(6.0, 26.5, 25.0, 6.0, 1.6, wood_hi)
        p.shape([(23.4, 7.2), (26.2, 3.2), (28.2, 4.4), (26.0, 8.2)], steel_hi, ink, 0.7)
        p.line(7.4, 25.2, 11.4, 21.0, 1.2, red_dk)
        p.line(7.4, 25.2, 11.4, 21.0, 0.6, red_hi)
        shield(15.2, 17.4, 8.8, red, gold)
    elif tid == "sharpshooting":
        # Target rings pierced by a precise arrow.
        p.disc(16.4, 17.0, 10.4, 10.4, ink)
        p.disc(16.0, 16.6, 9.6, 9.6, cream)
        p.disc(16.0, 16.6, 7.4, 7.4, blue_dk)
        p.disc(16.0, 16.6, 5.2, 5.2, cream)
        p.disc(16.0, 16.6, 3.2, 3.2, red)
        p.disc(16.0, 16.6, 1.2, 1.2, gold_hi)
        p.line(4.0, 4.4, 16.0, 16.4, 2.2, ink)
        p.line(4.0, 4.4, 16.0, 16.4, 1.1, wood_hi)
        p.shape([(15.0, 14.2), (18.2, 15.8), (16.2, 17.8)], steel_hi, ink, 0.5)
        p.line(4.0, 4.4, 7.0, 4.4, 0.9, red_hi)
        p.line(4.0, 4.4, 4.0, 7.4, 0.9, red_hi)
    elif tid == "dual_sword_combat":
        # Twin blades crossed over a crimson knot.
        blade(13.2, 17.4, 20.0, -52.0, 3.2)
        blade(18.8, 17.4, 20.0, -128.0, 3.2)
        p.line(10.0, 23.8, 7.4, 26.6, 1.6, red_dk)
        p.line(22.0, 23.8, 24.6, 26.6, 1.6, red_dk)
        p.disc(16.0, 24.4, 1.8, 1.8, gold_dk)
        p.disc(15.8, 24.2, 1.0, 1.0, gold_hi)
    elif tid == "aishma":
        # Persian winged royal emblem with a blue jewel and curved guards.
        for side in (-1, 1):
            for row in range(3):
                y0 = 10.0 + row * 2.5
                x0 = 16.0 + side * 5.2
                length = 9.6 - row * 1.8
                p.line(x0, y0, x0 + side * length, y0 - 1.4 + row * 1.2, 1.8, ink if row == 2 else bronze_dk)
                p.line(x0, y0 - 0.2, x0 + side * length, y0 - 1.6 + row * 1.2, 1.0, gold if row < 2 else bronze)
        p.disc(16.0, 12.2, 5.4, 5.4, ink)
        p.disc(16.0, 12.2, 4.5, 4.5, gold)
        p.ring(16.0, 12.2, 3.2, 0.8, gold_hi, 220)
        p.shape([(16.0, 8.6), (19.0, 12.2), (16.0, 15.8), (13.0, 12.2)], blue_hi, blue_sh, 0.6)
        p.star(21.6, 6.4, 4, 2.2, 0.7, cream)
        p.line(7.0, 23.4, 12.0, 26.0, 1.8, ink)
        p.line(25.0, 23.4, 20.0, 26.0, 1.8, ink)
        p.line(7.4, 23.2, 12.0, 25.4, 1.0, orange_hi)
        p.line(24.6, 23.2, 20.0, 25.4, 1.0, orange_hi)
    elif tid == "spirit_shift":
        # Winged sandal carried by swift blue wind arcs.
        for cy, alpha in ((9.0, 180), (15.0, 220), (21.0, 190)):
            p.ring(16.0, cy, 11.0, 1.3, blue_hi, alpha, 205, 340)
            p.ring(16.0, cy, 8.6, 0.8, cream, alpha - 60, 205, 330)
        p.shape([(8.0, 22.6), (20.4, 20.8), (23.8, 22.4), (22.4, 25.6), (8.4, 26.2)], gold, ink, 0.9)
        p.line(12.0, 22.2, 15.2, 18.8, 1.2, gold_hi)
        p.line(16.2, 21.6, 19.2, 18.2, 1.2, gold_hi)
        for i in range(3):
            p.shape([(19.2 + i * 1.8, 20.0 - i * 0.5), (28.6 - i * 0.6, 12.0 + i * 3.0), (24.0 + i * 1.0, 20.0 + i * 0.6)], cream if i < 2 else gold_hi, bronze_dk, 0.5)
    elif tid == "strength_of_the_nile":
        # Blue river waves beneath the golden ankh of the Nile.
        for row, y in enumerate((22.8, 25.2, 27.4)):
            for k in range(4):
                x0 = 4.0 + k * 6.2
                p.ring(x0 + 3.0, y, 3.0, 1.0, blue if row < 2 else blue_hi, 220 - row * 30, 190, 350)
        p.ring(16.0, 9.6, 3.5, 1.8, gold, 255, 0, 360)
        p.line(16.0, 13.0, 16.0, 23.4, 2.2, ink)
        p.line(16.0, 13.0, 16.0, 23.2, 1.3, gold)
        p.line(11.2, 16.8, 20.8, 16.8, 2.2, ink)
        p.line(11.4, 16.8, 20.6, 16.8, 1.2, gold_hi)
        p.disc(16.0, 9.6, 1.1, 1.1, blue_hi)
        p.star(24.4, 7.4, 4, 2.4, 0.8, gold_hi)
    elif tid == "fire_breath":
        # Brazier flame with crimson mantle, gold body and bright core.
        p.rect(8.4, 25.0, 15.2, 3.4, ink, 1.0)
        p.rect(9.2, 25.2, 13.6, 2.4, bronze_dk, 0.8)
        p.line(11.0, 24.8, 9.4, 20.2, 1.4, bronze)
        p.line(21.0, 24.8, 22.6, 20.2, 1.4, bronze)
        p.shape([(16.0, 3.6), (21.0, 11.4), (22.8, 18.8), (19.2, 24.8), (12.8, 24.8), (9.4, 18.4), (11.8, 13.2), (13.8, 16.0), (15.4, 10.2)], red, ink, 1.0)
        p.shape([(16.0, 9.0), (19.2, 14.6), (20.0, 19.8), (17.6, 24.2), (14.2, 24.2), (11.8, 19.4), (13.6, 15.4), (14.8, 17.2)], orange, None)
        p.shape([(16.0, 15.0), (18.0, 18.6), (17.4, 22.8), (14.8, 22.8), (14.0, 18.8)], orange_hi, None)
        p.poly([(16.0, 18.2), (16.8, 20.8), (16.0, 22.4), (15.2, 20.8)], cream, 230)
        for sx, sy in ((10.4, 9.4), (22.0, 7.8), (23.2, 13.2)):
            p.star(sx, sy, 4, 1.8, 0.7, gold_hi)
    elif tid == "improved_balance":
        # Counterweight balance scale weighing a siege stone.
        p.rect(10.4, 25.8, 11.2, 2.4, ink, 0.6)
        p.rect(11.2, 25.8, 9.6, 1.6, bronze)
        p.line(16.0, 6.0, 16.0, 26.0, 2.6, ink)
        p.line(16.0, 6.0, 16.0, 25.6, 1.4, gold)
        p.disc(16.0, 5.8, 2.0, 2.0, gold_dk)
        p.disc(15.8, 5.6, 1.1, 1.1, gold_hi)
        p.line(5.6, 10.4, 26.4, 12.2, 2.2, ink)
        p.line(5.8, 10.1, 26.2, 11.9, 1.2, gold_hi)
        p.line(6.2, 11.0, 4.0, 17.4, 1.0, bronze_dk)
        p.line(6.2, 11.0, 8.6, 17.4, 1.0, bronze_dk)
        p.shape([(3.2, 17.6), (10.0, 17.6), (8.6, 20.4), (4.8, 20.4)], bronze, ink, 0.7)
        p.line(26.0, 12.4, 22.4, 18.6, 1.0, bronze_dk)
        p.line(26.0, 12.4, 28.0, 18.6, 1.0, bronze_dk)
        p.shape([(21.4, 18.8), (28.8, 18.8), (27.2, 21.8), (23.0, 21.8)], bronze, ink, 0.7)
        p.disc(25.0, 16.8, 4.0, 4.0, ink)
        p.disc(24.8, 16.5, 3.3, 3.3, stone)
        p.disc(23.8, 15.4, 1.3, 1.3, stone_hi, 190)
    else:
        # Generic gear for future technology ids.
        for a in range(0, 360, 60):
            ang = math.radians(a)
            cx, cy = 16 + math.cos(ang) * 9.6, 16 + math.sin(ang) * 9.6
            p.disc(cx, cy, 2.4, 2.4, ink)
            p.disc(cx, cy, 1.8, 1.8, bronze_hi)
        p.disc(16, 16, 8.0, 8.0, gold_dk)
        p.ring(16, 16, 6.4, 1.5, gold)
        p.shape([(16.0, 11.0), (20.0, 16.0), (16.0, 21.5), (12.0, 16.0)], blue_hi, blue_sh, 0.8)


def make_tech_icons():
    """Generates one unique 32x32 icon per technology/upgrade entry."""
    with open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8") as fh:
        techs = json.load(fh).get("techs", [])
    for tech in techs:
        tid = str(tech.get("id", "")).strip()
        if not tid:
            continue
        pen = IconPen()
        draw_tech_icon(tid, pen)
        style_icon("tech_" + tid, pen.finish()).save_bmp(os.path.join(UI, "ui_i_tech_" + tid + ".bmp"))


def _crop_opaque(img, threshold=12):
    min_x, min_y, max_x, max_y = img.w, img.h, -1, -1
    for y in range(img.h):
        for x in range(img.w):
            if img.px[y][x][3] > threshold:
                min_x = min(min_x, x); min_y = min(min_y, y)
                max_x = max(max_x, x); max_y = max(max_y, y)
    if max_x < min_x or max_y < min_y:
        return img
    out = Img(max_x - min_x + 1, max_y - min_y + 1)
    for y in range(out.h):
        for x in range(out.w):
            out.px[y][x] = img.px[min_y + y][min_x + x]
    return out


def _paste_small(dst, src, x, y, w, h, backing=True):
    small = _downscale_area(src, w, h)
    if backing:
        dst.rect(x - 1, y - 1, w + 2, h + 2, (8, 6, 5, 255))
    for yy in range(h):
        for xx in range(w):
            r, g, b, a = small.px[yy][xx]
            if a > 0:
                dst.blend(x + xx, y + yy, (r, g, b, a), a)


def _unit_loadout(unit, equipment_ids):
    ids = []
    for field in ("defaultPrimaryWeapon", "defaultSecondaryWeapon", "defaultShield"):
        eid = str(unit.get(field, "") or "").strip()
        if eid and eid in equipment_ids and eid not in ids:
            ids.append(eid)
    return ids


def _unit_accent(unit_id):
    digest = hashlib.sha256(("alis-unit-" + unit_id).encode("utf-8")).digest()
    return (72 + digest[0] % 176, 72 + digest[1] % 176, 72 + digest[2] % 176, 255)


def make_unit_previews():
    """Generates a custom 32x32 training icon and 96x96 loadout preview per unit."""
    with open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8") as fh:
        data = json.load(fh)
    units = data.get("units", [])
    equipment_ids = {str(item.get("id", "")).strip() for item in data.get("equipment", [])}
    for unit in units:
        uid = str(unit.get("id", "")).strip()
        sprite = str(unit.get("sprite", "")).strip()
        if not uid or not sprite:
            continue
        loadout = _unit_loadout(unit, equipment_ids)
        sprite_path = os.path.join(ASSETS, "Sprites", "units", sprite)
        icon = Img(32, 32)
        if os.path.exists(sprite_path):
            silhouette = _crop_opaque(load_bmp(sprite_path))
            fit = 22
            ratio = min(fit / float(max(1, silhouette.w)), fit / float(max(1, silhouette.h)))
            dw = max(1, int(round(silhouette.w * ratio)))
            dh = max(1, int(round(silhouette.h * ratio)))
            small = _downscale_area(silhouette, dw, dh)
            dx = 1 + (22 - dw) // 2
            dy = 1 + (22 - dh) // 2
            for yy in range(dh):
                for xx in range(dw):
                    r, g, b, a = small.px[yy][xx]
                    if a > 0:
                        icon.blend(dx + xx + 1, dy + yy + 1, (0, 0, 0, int(a * 0.5)), int(a * 0.5))
            for yy in range(dh):
                for xx in range(dw):
                    r, g, b, a = small.px[yy][xx]
                    if a > 0:
                        icon.blend(dx + xx, dy + yy, (r, g, b, a), a)
        if loadout:
            equip = load_bmp(os.path.join(UI, "ui_i_equip_" + loadout[0] + ".bmp"))
            _paste_small(icon, equip, 15, 15, 13, 13)
        if len(loadout) > 1:
            equip = load_bmp(os.path.join(UI, "ui_i_equip_" + loadout[1] + ".bmp"))
            _paste_small(icon, equip, 4, 18, 10, 10)
        if len(loadout) > 2:
            equip = load_bmp(os.path.join(UI, "ui_i_equip_" + loadout[2] + ".bmp"))
            _paste_small(icon, equip, 18, 3, 10, 10)
        accent = _unit_accent(uid)
        icon.rect(3, 3, 4, 4, (10, 8, 7, 255))
        icon.rect(4, 4, 2, 2, accent)
        style_icon("unit_" + uid, icon).save_bmp(os.path.join(UI, "ui_i_unit_" + uid + ".bmp"))

        portrait_path = os.path.join(UI, "ui_p_" + sprite)
        if not os.path.exists(portrait_path):
            continue
        portrait = load_bmp(portrait_path)
        accent = _unit_accent(uid)
        portrait.rect(7, 7, 8, 8, (10, 8, 7, 255))
        portrait.rect(8, 8, 6, 6, accent)
        portrait.rect(9, 9, 4, 4, (247, 238, 217, 220))
        portrait.rect(10, 10, 2, 2, accent)
        portrait.rect(6, 64, 84, 26, (8, 6, 5, 236))
        portrait.rect(6, 64, 84, 1, accent)
        badge_ids = loadout[:3]
        if badge_ids:
            size = 22
            gap = 4
            total = len(badge_ids) * size + (len(badge_ids) - 1) * gap
            start_x = (96 - total) // 2
            for i, eid in enumerate(badge_ids):
                equip = load_bmp(os.path.join(UI, "ui_i_equip_" + eid + ".bmp"))
                _paste_small(portrait, equip, start_x + i * (size + gap), 67, size, size, backing=False)
        portrait.save_bmp(os.path.join(UI, "ui_p_unit_" + uid + ".bmp"))


def make_cursor_arrow():
    """Generates the transparent default pointer sprite with the hotspot near the top-left corner."""
    pen = IconPen()
    outline = [(3.0, 2.0), (3.0, 24.0), (9.4, 18.5), (14.4, 28.4), (19.0, 26.4), (14.0, 16.5), (23.0, 16.5)]
    shadow = [(x + 1.2, y + 1.6) for x, y in outline]
    pen.poly(shadow, (0, 0, 0, 155))
    pen.shape(outline, (247, 238, 217, 255), (23, 17, 12, 255), 1.8)
    pen.poly([(5.0, 6.0), (5.0, 18.8), (9.0, 15.4), (12.0, 22.2), (14.3, 21.1), (11.4, 14.4), (17.0, 14.4)], (231, 214, 178, 255))
    pen.line(4.3, 4.4, 4.3, 16.8, 0.9, (255, 242, 178, 225))
    pen.line(15.2, 17.8, 18.5, 25.0, 0.7, (255, 242, 178, 150))
    pen.finish().save_bmp(os.path.join(UI, "ui_cursor_arrow.bmp"))


class ScaledPen:
    """Wraps IconPen with a logical coordinate scale (lets emblems be drawn in 0..100 space)."""

    def __init__(self, pen, scale):
        self.pen = pen
        self.s = scale

    def rect(self, x, y, w, h, col, radius=0.0):
        self.pen.rect(x * self.s, y * self.s, w * self.s, h * self.s, col, radius * self.s)

    def disc(self, cx, cy, rx, ry, col, a=255):
        self.pen.disc(cx * self.s, cy * self.s, rx * self.s, ry * self.s, col, a)

    def ring(self, cx, cy, r, thick, col, a=255, start=0.0, end=360.0):
        self.pen.ring(cx * self.s, cy * self.s, r * self.s, thick * self.s, col, a, start, end)

    def line(self, x0, y0, x1, y1, width, col, a=255):
        self.pen.line(x0 * self.s, y0 * self.s, x1 * self.s, y1 * self.s, width * self.s, col, a)

    def polyline(self, pts, width, col):
        self.pen.polyline([(x * self.s, y * self.s) for x, y in pts], width * self.s, col)

    def poly(self, pts, col, a=255):
        self.pen.poly([(x * self.s, y * self.s) for x, y in pts], col, a)

    def shape(self, pts, fill, outline=None, outline_width=1.0):
        self.pen.shape([(x * self.s, y * self.s) for x, y in pts], fill, outline, outline_width * self.s)

    def star(self, cx, cy, points, outer, inner, col, rotation=-90.0, outline=None):
        self.pen.star(cx * self.s, cy * self.s, points, outer * self.s, inner * self.s, col, rotation, outline)



def draw_spartan_shield(q, cx, cy, r, laurel=True, lambda_top=-0.32):
    """Draws the red-and-gold Spartan lambda aspis in 0..100 emblem space."""
    q.disc(cx + r * 0.035, cy + r * 0.07, r + r * 0.075, r + r * 0.075, (0, 0, 0, 155), 155)
    q.disc(cx, cy, r + r * 0.055, r + r * 0.055, c("#120b07"))
    q.disc(cx, cy - r * 0.015, r, r, c("#6f4c26"))
    q.disc(cx, cy - r * 0.035, r * 0.955, r * 0.955, c("#bb8a3f"))
    q.disc(cx, cy - r * 0.055, r * 0.89, r * 0.89, c("#e8bd62"))
    q.disc(cx, cy - r * 0.06, r * 0.80, r * 0.80, c("#57140f"))
    q.disc(cx, cy - r * 0.07, r * 0.735, r * 0.735, c("#a82a20"))
    q.disc(cx - r * 0.12, cy - r * 0.20, r * 0.55, r * 0.55, c("#c33a2c", 55), 55)
    q.ring(cx, cy - r * 0.07, r * 0.68, r * 0.035, c("#6f1711"), 230, 5, 175)
    q.ring(cx, cy - r * 0.07, r * 0.68, r * 0.025, c("#ff8c68"), 135, 190, 345)
    q.ring(cx, cy - r * 0.07, r * 0.56, r * 0.022, c("#6a471c"), 210)
    # Studded bronze rim.
    for a in range(0, 360, 30):
        ang = math.radians(a + 15)
        sx = cx + math.cos(ang) * (r * 0.885)
        sy = cy - r * 0.045 + math.sin(ang) * (r * 0.885)
        q.disc(sx, sy, r * 0.050, r * 0.050, c("#3a230d"))
        q.disc(sx - r * 0.008, sy - r * 0.008, r * 0.030, r * 0.030, c("#f7da93"))
    if laurel:
        for side in (-1, 1):
            branch = []
            for i in range(7):
                ang = math.radians(90 + side * (16 + i * 14))
                rr = r * 0.615
                branch.append((cx + math.cos(ang) * rr, cy - r * 0.06 + math.sin(ang) * rr))
            q.polyline(branch, max(0.45, r * 0.026), c("#c39342"))
            for i, (bx, by) in enumerate(branch):
                ang = math.radians(90 + side * (16 + i * 14))
                tx, ty = -math.sin(ang), math.cos(ang)
                rx, ry = math.cos(ang), math.sin(ang)
                L = r * 0.085
                W = r * 0.032
                leaf = [
                    (bx - tx * L, by - ty * L),
                    (bx + rx * W - tx * L * 0.2, by + ry * W - ty * L * 0.2),
                    (bx + tx * L, by + ty * L),
                    (bx - rx * W - tx * L * 0.2, by - ry * W - ty * L * 0.2),
                ]
                q.poly(leaf, c("#d9ad55") if i % 2 == 0 else c("#b88538"))
    apex_y = cy + r * lambda_top
    foot = cy + r * 0.58
    ow = r * 0.445
    iw = r * 0.255
    inner_apex_y = apex_y + r * 0.40
    pts = [
        (cx, apex_y),
        (cx + ow, foot),
        (cx + iw, foot),
        (cx, inner_apex_y),
        (cx - iw, foot),
        (cx - ow, foot),
    ]
    shadow = [(x + r * 0.032, y + r * 0.050) for x, y in pts]
    q.poly(shadow, (0, 0, 0, 130), 130)
    q.shape(pts, c("#e7ba52"), c("#2a1908"), max(0.55, r * 0.040))
    q.line(pts[0][0] + r * 0.010, pts[0][1] + r * 0.050, pts[5][0] + r * 0.030, pts[5][1] - r * 0.030, max(0.45, r * 0.022), c("#fff0b0"))
    q.line(pts[0][0] - r * 0.010, pts[0][1] + r * 0.050, pts[1][0] - r * 0.025, pts[1][1] - r * 0.030, max(0.45, r * 0.022), c("#a66e1c"))
    q.line(pts[3][0] + r * 0.02, pts[3][1] + r * 0.02, pts[2][0] + r * 0.03, pts[2][1], max(0.35, r * 0.015), c("#7a4d13"))




def make_app_icon():
    """Generates the pixel-art Ancient Wars: Sparta app icon (BMP + multi-platform ICO)."""
    grid = 64
    pixels = [[c("#0b0a09") for _ in range(grid)] for _ in range(grid)]
    outline = c("#1a0e07")
    for i in range(grid):
        pixels[0][i] = pixels[grid - 1][i] = pixels[i][0] = pixels[i][grid - 1] = outline

    # Beveled bronze frame with light top/left edges and dark bottom/right edges.
    top = (c("#f2d182"), c("#d9aa54"), c("#bb8739"), c("#9d6b2d"))
    bottom = (c("#bd8a3c"), c("#a7742d"), c("#8b5a22"), c("#704318"))
    left = (c("#edc776"), c("#d0a04c"), c("#b17e35"), c("#95642a"))
    right = (c("#bc893c"), c("#a3702d"), c("#875720"), c("#6d4218"))
    for i in range(1, grid - 1):
        for k in range(4):
            pixels[1 + k][i] = top[k]
            pixels[grid - 5 + k][i] = bottom[k]
            pixels[i][1 + k] = left[k]
            pixels[i][grid - 5 + k] = right[k]
    pixels[1][1] = c("#ffe8aa")
    pixels[1][grid - 2] = c("#e4b862")
    pixels[grid - 2][1] = c("#c69242")
    pixels[grid - 2][grid - 2] = c("#7e4f1d")
    pixels[2][2] = c("#f7dc95")
    pixels[2][grid - 3] = c("#c89542")
    pixels[grid - 3][2] = c("#b17f37")
    pixels[grid - 3][grid - 3] = c("#8a5a24")
    for i in range(5, grid - 5):
        pixels[5][i] = pixels[i][5] = c("#2a1709")
        pixels[grid - 6][i] = pixels[i][grid - 6] = c("#241307")
    for y in range(6, grid - 6):
        for x in range(6, grid - 6):
            if x + y < 26:
                pixels[y][x] = c("#100f0c")

    # Crisp low-resolution lambda: two thick diagonal legs joined by a pointed apex.
    def segment_distance(px, py, x0, y0, x1, y1):
        dx = x1 - x0
        dy = y1 - y0
        t = max(0.0, min(1.0, ((px - x0) * dx + (py - y0) * dy) / (dx * dx + dy * dy)))
        return math.hypot(px - (x0 + dx * t), py - (y0 + dy * t))

    def inside_triangle(px, py, points):
        (x0, y0), (x1, y1), (x2, y2) = points
        d1 = (px - x1) * (y0 - y1) - (x0 - x1) * (py - y1)
        d2 = (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2)
        d3 = (px - x0) * (y2 - y0) - (x2 - x0) * (py - y0)
        return not (((d1 < 0) or (d2 < 0) or (d3 < 0)) and ((d1 > 0) or (d2 > 0) or (d3 > 0)))

    apex_triangle = ((32.0, 9.0), (27.5, 17.0), (36.5, 17.0))
    mask = [[False] * grid for _ in range(grid)]
    for y in range(grid):
        for x in range(grid):
            px = x + 0.5
            py = y + 0.5
            if 9.5 <= py <= 54.0:
                if (segment_distance(px, py, 32.0, 14.0, 17.0, 53.5) <= 3.75 or
                        segment_distance(px, py, 32.0, 14.0, 47.0, 53.5) <= 3.75 or
                        inside_triangle(px, py, apex_triangle)):
                    mask[y][x] = True

    # Dark pixel outline around the lambda and a hand-shaded bevel inside it.
    for y in range(grid):
        for x in range(grid):
            if mask[y][x]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx = x + dx
                ny = y + dy
                if 0 <= nx < grid and 0 <= ny < grid and mask[ny][nx]:
                    pixels[y][x] = c("#301a09")
                    break

    for y in range(grid):
        for x in range(grid):
            if not mask[y][x]:
                continue
            up = y > 0 and mask[y - 1][x]
            down = y < grid - 1 and mask[y + 1][x]
            left_edge = x > 0 and mask[y][x - 1]
            right = x < grid - 1 and mask[y][x + 1]
            up2 = y > 1 and mask[y - 2][x]
            left2 = x > 1 and mask[y][x - 2]
            down2 = y < grid - 2 and mask[y + 2][x]
            right2 = x < grid - 2 and mask[y][x + 2]
            if not up or not left_edge:
                shade = c("#fae6aa") if not left_edge else c("#f3d78f")
            elif not up2 or not left2:
                shade = c("#e6c171") if not left2 else c("#eccb7e")
            elif not down2 or not right2:
                shade = c("#a5732f") if not right2 else c("#b17e35")
            elif not down or not right:
                shade = c("#936228") if not right else c("#9f6d2c")
            else:
                shade = c("#d5a650") if x < 33 else c("#cfa04b")
            pixels[y][x] = shade

    # Nearest-neighbour 4x upscale keeps every logical pixel crisp at 256x256.
    scale = 4
    img = Img(grid * scale, grid * scale)
    for y in range(img.h):
        for x in range(img.w):
            img.px[y][x] = pixels[y // scale][x // scale]
    img.save_bmp(os.path.join(ASSETS, "Icon", "app.bmp"))
    save_ico(os.path.join(ASSETS, "Icon", "app.ico"), img)


def make_minimap_ring():
    """Ornate bronze/gold Mediterranean ring for the circular HUD minimap."""
    size = 152
    bg = (0, 0, 0, 0)
    img = Img(size, size, bg)
    cx = cy = 76.0
    for y in range(size):
        for x in range(size):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            d = math.sqrt(dx * dx + dy * dy)
            ang = math.atan2(dy, dx)
            if d < 61.4:
                img.px[y][x] = (0, 0, 0, 0)
            elif d < 64.2:
                # Inner shadow/bevel around the transparent map opening.
                img.px[y][x] = (15, 10, 6, 255)
            elif d < 68.6:
                # Greek-key inspired alternating bronze band.
                wave = math.sin(ang * 24.0)
                notch = 1 if wave > 0.25 else (0.72 if wave < -0.25 else 0.9)
                base = (176, 128, 62) if wave > 0.25 else (128, 88, 38)
                img.px[y][x] = (int(base[0] * notch), int(base[1] * notch), int(base[2] * notch), 255)
            elif d < 71.8:
                # Bright gold rim with a soft cylindrical highlight.
                light = 0.76 + 0.24 * math.cos(ang - 2.35) + 0.08 * math.sin(ang * 8.0)
                light = max(0.45, min(1.08, light))
                img.px[y][x] = (int(min(255, 238 * light)), int(min(255, 196 * light)), int(min(255, 108 * light)), 255)
            elif d < 73.5:
                img.px[y][x] = (72, 47, 21, 255)
            elif d < 75.0:
                img.px[y][x] = (34, 24, 15, 230)
            else:
                img.px[y][x] = bg
    # Repeating meander studs and small rosette dots on the bronze band.
    for a in range(0, 360, 20):
        r = math.radians(a + 10)
        px = int(round(cx + math.cos(r) * 66.4 - 0.5))
        py = int(round(cy + math.sin(r) * 66.4 - 0.5))
        img.disc(px, py, 1.8, 1.8, (50, 32, 14, 255))
        img.disc(px, py, 1.0, 1.0, (247, 216, 138, 255))
    for a in range(0, 360, 30):
        r = math.radians(a + 15)
        px = int(round(cx + math.cos(r) * 69.8 - 0.5))
        py = int(round(cy + math.sin(r) * 69.8 - 0.5))
        img.disc(px, py, 1.1, 1.1, (255, 231, 166, 255))
    # Four cardinal medallions (north, east, south, west).
    for a in (0, 90, 180, 270):
        r = math.radians(a)
        px = int(round(cx + math.cos(r) * 70.4))
        py = int(round(cy + math.sin(r) * 70.4))
        img.disc(px, py, 4.2, 4.2, (40, 25, 11, 255))
        img.disc(px, py, 3.2, 3.2, (207, 159, 79, 255))
        img.disc(px - 0.6, py - 0.6, 2.0, 2.0, (255, 231, 163, 255))
        img.disc(px, py, 1.0, 1.0, (92, 56, 24, 255))
    # Subtle outer drop shadow arc at the bottom-right.
    for y in range(size):
        for x in range(size):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            d = math.sqrt(dx * dx + dy * dy)
            if 74.0 <= d <= 76.0 and dx + dy > 40.0:
                r, g, b, a = img.px[y][x]
                a = max(a, 0)
                img.px[y][x] = (int(r * 0.35), int(g * 0.35), int(b * 0.35), 210)
    img.save_bmp(os.path.join(UI, "ui_minimap_ring.bmp"))


def make_emblem():
    """Generates the circular Spartan lambda-shield emblem used across menus and loading screens."""
    size = 160
    pen = IconPen(size, 3)
    q = ScaledPen(pen, size / 100.0)
    draw_spartan_shield(q, 50.0, 50.0, 43.5, False, lambda_top=-0.33)
    img = pen.finish()
    img.save_bmp(os.path.join(UI, "ui_emblem.bmp"))


def make_light_glow():
    size = 96
    img = Img(size, size)
    cx = cy = size / 2.0
    for y in range(size):
        for x in range(size):
            dx = (x + 0.5 - cx) / (size * 0.5)
            dy = (y + 0.5 - cy) / (size * 0.5)
            d = math.sqrt(dx * dx + dy * dy)
            if d >= 1.0:
                continue
            falloff = (1.0 - d) ** 2.2
            core = max(0.0, 1.0 - d * 2.2) ** 2.0
            a = int(min(255, 235 * falloff + 120 * core))
            r = int(255)
            g = int(208 + 36 * core)
            b = int(138 + 80 * core)
            img.px[y][x] = (r, g, b, a)
    img.save_bmp(os.path.join(UI, "ui_light_glow.bmp"))


def main():
    os.makedirs(UI, exist_ok=True)
    make_main_background()
    make_campaign_background()
    make_loading_missions()
    make_portraits()
    make_icons()
    make_equipment_icons()
    make_tech_icons()
    make_building_icons()
    make_unit_previews()
    make_cursor_arrow()
    make_minimap_ring()
    make_emblem()
    make_faction_banners()
    make_app_icon()
    make_light_glow()
    print("UI assets generated under", UI)


if __name__ == "__main__":
    main()
