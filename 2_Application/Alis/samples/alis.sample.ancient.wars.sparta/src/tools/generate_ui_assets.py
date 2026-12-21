#!/usr/bin/env python3
"""Generates original procedural UI backgrounds, portraits and icons for the sample.

All artwork is produced procedurally (or reuses the sample's own generated sprites); no pixels
from the reference game are copied. Usage: python3 tools/generate_ui_assets.py
"""
import math
import os
import random
import struct
import sys

sys.dont_write_bytecode = True

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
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
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 470, c("#11202e"), c("#d79a55"))
    img.disc(980, 250, 110, 110, c("#ffd58a", 90), 70)
    img.disc(980, 250, 54, 54, c("#ffe8ad", 200), 180)
    mountains(img, 420, 190, c("#364a55"), 11)
    mountains(img, 470, 120, c("#4f5e5b"), 17)
    img.rect(0, 470, 1280, 90, c("#315d7a"))
    for i in range(28):
        y = 476 + (i % 5) * 14
        img.line(40 + (i * 97) % 1200, y, 100 + (i * 97) % 1200, y, c("#8bb8cf", 100), 2)
    noise_surface(img, 0, 550, 1280, 170, c("#5f7440"), 16, 4)
    img.poly([(0, 560), (520, 515), (900, 590), (1280, 540), (1280, 720), (0, 720)], c("#4e6537"))
    img.poly([(0, 620), (380, 560), (660, 650), (980, 610), (1280, 660), (1280, 720), (0, 720)], c("#6e7d47"))
    temple(img, 330, 390, 1.55, lit=True)
    img.rect(100, 520, 500, 14, c("#8c7d61"))
    for x in [90, 540]:
        tree(img, x, 560, 2.6, c("#2f4c2b"))
    for x in [1210, 1170]:
        tree(img, x, 600, 2.2, c("#2f4c2b"))
    vignette(img, 180)
    img.save_bmp(os.path.join(UI, "ui_bg_main.bmp"))


def make_campaign_background():
    img = Img(1280, 720)
    vgrad(img, 0, 0, 1280, 720, c("#171b1c"), c("#3f3a2d"))
    noise_surface(img, 0, 360, 1280, 360, c("#4a4437"), 12, 8)
    # receding temple hall
    for i, x in enumerate([120, 300, 470, 810, 980, 1160]):
        column(img, x, 120, 58, 430, c("#5f594b"), c("#37322a"))
    img.poly([(0, 120), (640, 20), (1280, 120), (1280, 160), (640, 70), (0, 160)], c("#5a2d25"))
    img.rect(180, 520, 920, 28, c("#2a2822"))
    img.rect(0, 548, 1280, 172, c("#26241e", 210))
    # distant arch and warm fire glow
    img.rect(560, 220, 160, 330, c("#201e1a"))
    img.disc(640, 330, 150, 210, c("#ffbd6b", 35), 50)
    noise_surface(img, 0, 0, 1280, 720, (0, 0, 0, 0), 0, 2)
    vignette(img, 220)
    img.save_bmp(os.path.join(UI, "ui_bg_campaign.bmp"))


def unit_paste(img, name, x, y, scale=3, flip=False):
    path = os.path.join(ASSETS, "Sprites", "units", name)
    if not os.path.exists(path):
        return
    src = load_bmp(path)
    temp = Img(src.w * scale, src.h * scale)
    temp.paste_scaled(src, 0, 0, temp.w, temp.h)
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
        unit_paste(img, name, x, 640, 3, fl)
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
        unit_paste(img, name, x, 650, 3, fl)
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
        unit_paste(img, name, x, 650, 3, fl)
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
            # Deep slate gradient with a subtle warm sunburst behind the portrait.
            vgrad(img, 0, 0, size, size, c("#24364a"), c("#0b1017"))
            cx = cy = size / 2.0
            for i in range(16):
                ang = i * math.pi / 8.0
                ex = cx + math.cos(ang) * 90
                ey = cy + math.sin(ang) * 90
                img.poly([(cx, cy), (cx + math.cos(ang - 0.11) * 90, cy + math.sin(ang - 0.11) * 90), (ex, ey)], c("#e0b45a", 16), 16)
            img.disc(cx, cy + 2, 45, 45, c("#101a24", 190), 190)
            for y in range(size):
                for x in range(size):
                    d = math.sqrt((x - cx + 0.5) ** 2 + (y - cy + 0.5) ** 2)
                    if d <= 41:
                        img.blend(x, y, c("#315a72", 90), int(90 * (1 - d / 41.0)))
                    elif 43.5 <= d <= 45.0:
                        img.blend(x, y, c("#c69a52", 120), 120)
            img.rect(8, 78, size - 16, 14, c("#0a0f14", 120))
            fit = 80
            if max(src.w, src.h) > fit:
                ratio = fit / float(max(src.w, src.h))
                dw, dh = max(1, int(round(src.w * ratio))), max(1, int(round(src.h * ratio)))
            else:
                scale = max(1, fit // max(src.w, src.h))
                dw, dh = src.w * scale, src.h * scale
            dx, dy = (size - dw) // 2, (size - dh) // 2
            # Soft drop shadow behind the sprite.
            for y in range(dh):
                for x in range(dw):
                    csrc = src.px[min(src.h - 1, int(y * src.h / dh))][min(src.w - 1, int(x * src.w / dw))]
                    if csrc[3] > 0:
                        img.blend(dx + x + 2, dy + y + 2, (0, 0, 0, 95), 95)
            img.paste_scaled(src, dx, dy, dw, dh)
            # Layered metal frame with rivets and corner highlights.
            img.rect(0, 0, size, 4, c("#b08d57"))
            img.rect(0, 0, size, 1, c("#ecd39a"))
            img.rect(0, size - 4, size, 4, c("#3a3024"))
            img.rect(0, size - 1, size, 1, c("#14100c"))
            img.rect(0, 0, 4, size, c("#94794e"))
            img.rect(0, 0, 1, size, c("#d8b878"))
            img.rect(size - 4, 0, 4, size, c("#33291f"))
            img.rect(size - 1, 0, 1, size, c("#14100c"))
            img.rect(4, 4, size - 8, 1, c("#0b0f14", 150))
            for rx, ry in ((2, 2), (size - 6, 2), (2, size - 6), (size - 6, size - 6)):
                img.rect(rx, ry, 4, 4, c("#e8c77e"))
                img.rect(rx + 1, ry + 1, 2, 2, c("#7b5a2c"))
            img.save_bmp(os.path.join(UI, "ui_p_" + fn))


class IconPen:
    """Supersampled vector-style drawing surface for 32x32 procedural icons."""

    SIZE = 32
    SCALE = 4

    def __init__(self):
        self.size = self.SIZE * self.SCALE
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
        out = Img(self.SIZE, self.SIZE)
        s = self.SCALE
        for by in range(self.SIZE):
            for bx in range(self.SIZE):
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
    # Shared palette: warm bronze/gold, cold steel, parchment cream and faction colours.
    gold = c("#f0c04a"); gold_hi = c("#fff0a6"); gold_dk = c("#9c6a1c"); gold_sh = c("#4a300c")
    bronze = c("#b58a4d"); bronze_dk = c("#6b4b28"); bronze_hi = c("#e2c187")
    wood = c("#b97a3c"); wood_dk = c("#6b411e"); wood_hi = c("#e0a564")
    steel = c("#d7e0e6"); steel_hi = c("#f7fbfd"); steel_dk = c("#748490"); steel_sh = c("#2a343d")
    cream = c("#f3ead4"); parchment = c("#e3d4b2"); parch_dk = c("#ad9a72")
    blue = c("#3f7fc2"); blue_hi = c("#8ac4f2"); blue_dk = c("#214a77"); blue_sh = c("#122840")
    red = c("#cc4a3d"); red_hi = c("#f58a78"); red_dk = c("#83271f"); red_sh = c("#42130f")
    green = c("#62b05c"); green_hi = c("#a3dd8f"); green_dk = c("#356e35")
    ink = c("#17130f"); shadow = (0, 0, 0, 120)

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
        filled_disc_badge(16, 16, 11.2, gold, gold_sh, gold_hi, gold_dk)
        p.ring(16, 16, 8.4, 1.1, gold_dk, 220)
        p.rect(13.4, 10.5, 5.2, 11.0, gold_hi, 1.5)
        p.rect(15.0, 10.5, 2.0, 11.0, gold_dk, 0.4)
        p.disc(12.3, 11.8, 1.3, 1.0, (255, 255, 255, 170))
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
        # Bread loaf and a bowl of grain.
        p.disc(16, 21.5, 11.5, 5.2, ink)
        p.poly([(5.0, 20.0), (27.0, 20.0), (24.0, 27.0), (8.0, 27.0)], bronze_dk)
        p.poly([(6.2, 20.5), (25.8, 20.5), (23.4, 25.8), (8.6, 25.8)], wood)
        p.disc(16, 15.0, 8.6, 6.6, gold_sh)
        p.disc(16, 14.2, 8.0, 6.0, c("#cf8c42"))
        p.disc(16, 12.9, 6.5, 4.2, c("#efb66f"))
        p.disc(12.5, 12.0, 2.8, 1.5, c("#ffe0a8"), 180)
        for sx in (11.5, 16.0, 20.5):
            p.line(sx - 1.5, 11.0, sx + 1.2, 16.0, 0.9, wood_dk)
        p.line(9.0, 22.8, 23.0, 22.8, 0.8, gold_hi, )
    elif name == "pop":
        filled_disc_badge(16, 16, 12.2, blue_dk, blue_sh, None, None)
        p.disc(16, 11.0, 5.2, 5.2, ink)
        p.disc(16, 10.7, 4.5, 4.5, c("#e8b98e"))
        p.disc(14.7, 9.8, 1.8, 1.4, c("#ffe0bd"), 170)
        p.poly([(6.0, 28.0), (9.4, 17.5), (22.6, 17.5), (26.0, 28.0)], ink)
        p.poly([(7.5, 27.2), (10.2, 18.6), (21.8, 18.6), (24.5, 27.2)], blue)
        p.poly([(16.0, 18.6), (12.0, 27.2), (20.0, 27.2)], blue_hi, 150)
        p.line(10.2, 18.6, 21.8, 18.6, 1.2, gold)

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
        # Wrench with a green plus badge.
        p.line(9.0, 22.5, 20.5, 10.5, 4.6, ink)
        p.line(9.0, 22.5, 20.5, 10.5, 3.0, steel)
        p.ring(22.5, 8.5, 5.2, 3.0, steel_sh)
        p.ring(22.5, 8.5, 4.2, 2.0, steel)
        p.poly([(19.5, 6.0), (23.0, 4.0), (25.0, 7.0), (22.0, 9.0)], (0, 0, 0, 0))
        p.disc(8.5, 23.5, 4.2, 4.2, ink)
        p.disc(8.5, 23.5, 3.4, 3.4, green)
        p.rect(7.5, 20.7, 2.0, 5.6, cream, 0.4)
        p.rect(6.0, 22.2, 5.0, 2.0, cream, 0.4)
    elif name == "gather":
        # Sickle and wheat bundle.
        p.line(7.0, 26.0, 13.0, 20.0, 3.4, ink)
        p.line(7.0, 26.0, 13.0, 20.0, 2.0, wood)
        p.ring(17.5, 12.0, 7.2, 3.4, ink, 255, 185, 350)
        p.ring(17.5, 12.0, 6.6, 2.0, steel, 255, 185, 350)
        p.ring(17.5, 12.0, 7.8, 0.8, steel_hi, 200, 220, 330)
        for dx, dy in ((21.5, 22.0), (24.0, 20.0), (22.5, 25.0)):
            p.line(dx, dy, dx + 2.0, dy - 5.5, 1.2, gold_dk)
        p.disc(23.0, 15.0, 2.2, 3.4, gold)
        p.disc(25.2, 17.2, 1.4, 2.4, gold_hi)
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
        filled_disc_badge(13.0, 13.0, 9.0, blue, blue_sh, blue_hi, None)
        p.star(13.0, 13.0, 4, 5.2, 1.8, cream, -90)
        p.line(19.0, 19.0, 26.0, 26.0, 4.0, ink)
        p.line(19.0, 19.0, 26.0, 26.0, 2.4, gold)
        p.line(20.0, 19.6, 25.2, 24.8, 0.8, gold_hi)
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
        # Corinthian-style helmet with a gold plus (train troops).
        filled_disc_badge(14.0, 15.0, 10.5, blue_dk, blue_sh, None, None)
        p.disc(14.0, 14.0, 7.0, 7.5, gold_sh)
        p.disc(14.0, 13.5, 6.2, 6.8, bronze)
        p.poly([(9.0, 13.0), (14.0, 7.5), (19.0, 13.0), (19.0, 20.0), (16.5, 17.5), (16.5, 22.5), (11.5, 22.5), (11.5, 17.5), (9.0, 20.0)], gold_sh)
        p.poly([(10.0, 13.2), (14.0, 9.0), (18.0, 13.2), (18.0, 18.5), (15.8, 16.5), (15.8, 21.0), (12.2, 21.0), (12.2, 16.5), (10.0, 18.5)], bronze_hi)
        p.rect(12.8, 13.0, 2.4, 2.4, ink)
        p.disc(24.0, 23.5, 5.0, 5.0, ink)
        p.disc(24.0, 23.5, 4.2, 4.2, green)
        p.rect(23.1, 20.8, 1.8, 5.4, cream, 0.4)
        p.rect(21.6, 22.3, 4.8, 1.8, cream, 0.4)
    elif name == "upgrade":
        p.shape([(16.0, 4.0), (27.0, 14.5), (21.0, 14.5), (21.0, 22.0), (11.0, 22.0), (11.0, 14.5), (5.0, 14.5)], gold, gold_sh, 1.2)
        p.poly([(16.0, 6.5), (23.5, 13.0), (18.5, 13.0), (16.0, 10.5)], gold_hi, 170)
        p.rect(10.0, 24.0, 12.0, 3.5, ink, 0.8)
        p.rect(10.8, 24.0, 10.4, 2.5, bronze)
        p.star(25.5, 8.0, 4, 3.6, 1.1, gold_hi)
    elif name == "sell":
        filled_disc_badge(16, 15.5, 10.5, gold, gold_sh, gold_hi, gold_dk)
        p.rect(14.6, 9.5, 2.8, 12.0, gold_dk, 0.8)
        p.rect(15.7, 9.5, 0.8, 12.0, gold_hi, 0.2)
        p.line(11.0, 19.0, 16.0, 24.0, 2.4, ink)
        p.line(21.0, 19.0, 16.0, 24.0, 2.4, ink)
        p.line(11.0, 19.0, 16.0, 24.0, 1.3, red)
        p.line(21.0, 19.0, 16.0, 24.0, 1.3, red)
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
        col = green if name == "check" else gold
        hi = green_hi if name == "check" else gold_hi
        p.shape([(4.0, 16.5), (8.0, 12.0), (13.5, 17.5), (23.0, 5.5), (28.5, 9.0), (14.0, 27.0)], col, ink, 1.5)
        p.polyline([(6.5, 16.5), (8.8, 14.0), (13.5, 19.5), (24.0, 7.8)], 1.2, hi)
    elif name == "cross":
        p.line(7.0, 7.0, 25.0, 25.0, 6.2, ink)
        p.line(25.0, 7.0, 7.0, 25.0, 6.2, ink)
        p.line(7.0, 7.0, 25.0, 25.0, 3.8, red)
        p.line(25.0, 7.0, 7.0, 25.0, 3.8, red)
        p.line(7.5, 7.0, 23.0, 22.5, 1.0, red_hi)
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
        p.shape([(5.0, 5.0), (27.0, 5.0), (27.0, 27.0), (5.0, 27.0)], ink, ink, 1.0)
        p.rect(6.8, 6.8, 18.4, 18.4, steel_dk, 1.4)
        p.rect(8.5, 8.5, 15.0, 6.0, blue_dk)
        p.rect(8.5, 8.5, 15.0, 1.2, blue_hi)
        p.disc(16.0, 14.2, 3.0, 3.0, cream)
        p.rect(11.5, 17.5, 9.0, 4.8, bronze, 2.0)
        p.rect(12.5, 18.5, 7.0, 2.8, blue)
    elif name == "team":
        shield(10.0, 15.5, 13.0, 15.5, red, bronze, gold)
        shield(22.0, 15.5, 13.0, 15.5, blue, bronze, gold)
        p.line(14.0, 10.0, 18.0, 10.0, 1.6, cream)
        p.line(14.0, 21.0, 18.0, 21.0, 1.6, cream)
    else:
        filled_disc_badge(16, 16, 11.0, gold, gold_sh, gold_hi, gold_dk)
        p.ring(16, 16, 7.5, 1.0, gold_dk, 220)


def make_icons():
    names = ["gold", "wood", "food", "pop", "attack", "attack_move", "stop", "patrol", "stance_aggressive",
             "stance_defensive", "stance_hold", "stance_passive", "formation_line", "formation_column",
             "formation_free", "build", "repair", "gather", "hunt", "salvage", "rally", "research", "craft",
             "train", "upgrade", "sell", "ability", "skill", "weapon", "shield", "pause", "play", "speed",
             "help", "debug", "missions", "save", "load", "language", "exit", "options", "back", "ok", "lock",
             "hero", "worker", "soldier", "building", "check", "cross", "arrow_left", "arrow_right",
             "scroll_up", "scroll_down", "sound", "mute", "audio", "keys", "faction", "tech", "guide",
             "chat", "diplomacy", "home", "map", "color", "panel_hide", "panel_show", "wind", "network", "profile", "team"]
    for name in names:
        pen = IconPen()
        draw_icon(name, pen)
        pen.finish().save_bmp(os.path.join(UI, "ui_i_" + name + ".bmp"))


def make_minimap_ring():
    size = 152
    img = Img(size, size, (22, 25, 29, 255))
    cx = cy = size / 2.0
    for y in range(size):
        for x in range(size):
            d = math.sqrt((x - cx + 0.5) ** 2 + (y - cy + 0.5) ** 2)
            if d < 64:
                img.px[y][x] = (0, 0, 0, 0)
            elif d < 68:
                img.px[y][x] = (34, 39, 45, 255)
            elif d < 72:
                shade = 0.65 + 0.35 * math.sin(math.atan2(y - cy, x - cx) * 18.0)
                img.px[y][x] = (int(178 * shade), int(146 * shade), int(88 * shade), 255)
            elif d < 75:
                img.px[y][x] = (46, 52, 58, 255)
    # small rivets around the ring
    for a in range(0, 360, 30):
        r = math.radians(a)
        px = int(cx + math.cos(r) * 70)
        py = int(cy + math.sin(r) * 70)
        img.disc(px, py, 2.4, 2.4, (235, 205, 130, 255))
    img.save_bmp(os.path.join(UI, "ui_minimap_ring.bmp"))


def make_emblem():
    size = 160
    img = Img(size, size)
    cx = cy = size / 2.0
    # Outer bronze ring and dark field.
    for yy in range(size):
        for xx in range(size):
            d = math.sqrt((xx - cx + 0.5) ** 2 + (yy - cy + 0.5) ** 2)
            if d > 77:
                continue
            if d > 71:
                col = c("#5d4524")
                if abs(d - 74) < 0.8:
                    col = c("#f1d38f")
            elif d > 67:
                col = c("#8e241d")
            elif d > 63:
                col = c("#d8aa4b")
            elif d > 58:
                col = c("#7b1f19")
            else:
                col = c("#9f2f25")
            img.px[yy][xx] = (col[0], col[1], col[2], 255)
    # Subtle inner rim and rim studs.
    for i in range(24):
        ang = i * math.pi / 12.0
        sx = int(round(cx + math.cos(ang) * 74 - 2))
        sy = int(round(cy + math.sin(ang) * 74 - 2))
        img.rect(sx, sy, 4, 4, c("#4a3518"))
        img.rect(sx + 1, sy + 1, 2, 2, c("#f4d995"))
    # Bronze lambda with a bright edge and cast shadow.
    lam = [(84, 25), (110, 132), (91, 132), (82, 88), (73, 132), (52, 132)]
    shadow_lam = [(x + 3, y + 4) for x, y in lam]
    img.poly(shadow_lam, (0, 0, 0, 130), 130)
    img.poly(lam, c("#7b521c"))
    inner = [(80, 34), (101, 122), (94, 122), (80, 72), (66, 122), (59, 122)]
    img.poly(inner, c("#e2b453"))
    img.poly([(80, 34), (85, 52), (78, 72), (73, 60)], c("#f9e3a4"), 190)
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
    make_minimap_ring()
    make_emblem()
    make_light_glow()
    print("UI assets generated under", UI)


if __name__ == "__main__":
    main()
