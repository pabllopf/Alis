#!/usr/bin/env python3
"""Generates original procedural UI backgrounds, portraits and icons for the sample.

All artwork is produced procedurally (or reuses the sample's own generated sprites); no pixels
from the reference game are copied. Usage: python3 tools/generate_ui_assets.py
"""
import math
import os
import random
import struct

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
    for x, name, fl in [(360, "u_nubio.bmp", False), (460, "u_guardia_del_faraon.bmp", False),
                        (560, "u_inaros.bmp", True), (660, "u_arquero_egipcio.bmp", False),
                        (760, "u_sacerdote_de_horus.bmp", False), (980, "u_sacerdote_de_anubis.bmp", True)]:
        unit_paste(img, name, x, 640, 3, fl)
    img.rect(0, 0, 1280, 60, (8, 9, 12, 255))
    img.rect(0, 660, 1280, 60, (8, 9, 12, 255))
    vignette(img, 150)
    img.save_bmp(os.path.join(UI, "ui_loading_egipto.bmp"))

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
    for x, name, fl in [(120, "u_inmortal.bmp", False), (270, "u_lancero_persa.bmp", False),
                        (430, "u_arquero_persa.bmp", True), (560, "u_jerjes.bmp", False),
                        (890, "u_inmortal.bmp", True), (1030, "u_esclavo.bmp", False),
                        (1150, "u_inmortal.bmp", False)]:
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
    for x, name, fl in [(580, "u_hoplita.bmp", False), (700, "u_hoplita.bmp", True),
                        (820, "u_leonidas.bmp", False), (940, "u_psilo.bmp", False),
                        (1060, "u_perieco.bmp", True), (1170, "u_arquero_persa.bmp", False)]:
        unit_paste(img, name, x, 650, 3, fl)
    img.rect(0, 0, 1280, 64, (8, 9, 12, 255))
    img.rect(0, 662, 1280, 58, (8, 9, 12, 255))
    vignette(img, 160)
    img.save_bmp(os.path.join(UI, "ui_loading_termopilas.bmp"))


def make_portraits():
    os.makedirs(UI, exist_ok=True)
    for folder, prefix in (("units", "u_"), ("buildings", "b_")):
        base = os.path.join(ASSETS, "Sprites", folder)
        for fn in sorted(os.listdir(base)):
            if not fn.endswith(".bmp") or fn.startswith("ui_") or fn.endswith("_sheet.bmp"):
                continue
            src = load_bmp(os.path.join(base, fn))
            size = 64
            img = Img(size, size)
            vgrad(img, 0, 0, size, size, c("#243445"), c("#10151c"))
            # subtle vignette glow
            img.disc(32, 32, 28, 28, c("#d5a75a", 28), 30)
            fit = 50 if folder == "units" else 56
            scale = max(1, min(fit // src.w, fit // src.h))
            dw, dh = src.w * scale, src.h * scale
            if dw > fit or dh > fit:
                dw, dh = fit, fit
            img.paste_scaled(src, (size - dw) // 2, (size - dh) // 2, dw, dh)
            # metal frame
            img.rect(0, 0, size, 3, c("#9c8760"))
            img.rect(0, size - 3, size, 3, c("#4a3d2b"))
            img.rect(0, 0, 3, size, c("#7c6b4e"))
            img.rect(size - 3, 0, 3, size, c("#3a3024"))
            img.save_bmp(os.path.join(UI, "ui_p_" + fn))


def icon_canvas():
    return Img(32, 32)


def draw_icon(name, img):
    g = c("#d9b25a"); gd = c("#8d6d31"); w = c("#e8e2d2"); red = c("#c74b3a"); bl = c("#4e84c4")
    br = c("#b08d57"); dk = c("#1a1712")
    def line(x0, y0, x1, y1, col=g, th=3): img.line(x0, y0, x1, y1, col, th)
    if name == "gold":
        img.disc(16, 16, 11, 11, gd); img.disc(16, 16, 9, 9, g); img.disc(13, 12, 3, 3, c("#fff0b0")); img.rect(14, 10, 4, 12, gd)
    elif name == "wood":
        img.rect(5, 11, 22, 12, c("#8a5a2e")); img.disc(6, 17, 6, 6, c("#b07a42")); img.disc(26, 17, 6, 6, c("#b07a42")); img.disc(6, 17, 3, 3, c("#5f3c1c")); img.disc(26, 17, 3, 3, c("#5f3c1c"))
    elif name == "food":
        img.disc(16, 17, 10, 9, c("#b9773e")); img.disc(16, 14, 7, 5, c("#deb071")); line(7, 27, 25, 27, w, 3)
    elif name == "pop":
        img.disc(16, 10, 5, 5, w); img.poly([(7, 28), (16, 17), (25, 28)], bl)
    elif name == "attack" or name == "attack_move":
        line(9, 24, 24, 7, w, 3); line(20, 6, 25, 6, g, 3); line(25, 6, 25, 11, g, 3); line(8, 23, 13, 27, gd, 3)
        if name == "attack_move":
            line(5, 24, 12, 24, red, 3); line(9, 21, 12, 24, red, 2); line(9, 27, 12, 24, red, 2)
    elif name == "stop":
        img.rect(8, 8, 16, 16, red); img.rect(11, 11, 10, 10, c("#7a1f18"))
    elif name == "patrol":
        img.disc(8, 22, 4, 4, w); img.disc(24, 10, 4, 4, w); line(8, 22, 24, 22, g, 2); line(24, 22, 24, 10, g, 2); line(8, 22, 8, 10, g, 2); line(8, 10, 24, 10, g, 2)
    elif name.startswith("stance"):
        if name.endswith("aggressive"):
            line(8, 25, 24, 7, red, 3); line(8, 25, 16, 25, red, 2); line(8, 25, 8, 17, red, 2)
        elif name.endswith("defensive"):
            img.poly([(16, 5), (26, 10), (24, 23), (16, 28), (8, 23), (6, 10)], bl); img.poly([(16, 8), (23, 12), (21, 21), (16, 25), (11, 21), (9, 12)], c("#9fc2eb"))
        elif name.endswith("hold"):
            img.rect(12, 12, 8, 14, g); img.disc(16, 10, 6, 6, g); img.rect(10, 24, 12, 3, gd)
        else:
            line(10, 16, 22, 16, w, 3); img.disc(16, 16, 11, 11, c("#2f6f95", 90), 90)
    elif name.startswith("formation"):
        if name.endswith("line"):
            for x in [7, 13, 19, 25]: img.disc(x, 16, 3, 3, w)
        elif name.endswith("column"):
            for y in [7, 13, 19, 25]: img.disc(16, y, 3, 3, w)
        else:
            for x, y in [(8, 8), (16, 12), (24, 9), (11, 22), (21, 22)]: img.disc(x, y, 3, 3, w)
    elif name == "build" or name == "repair":
        line(9, 25, 22, 10, c("#a67743"), 4); img.poly([(18, 5), (27, 5), (27, 14)], c("#d7cbb8"))
        if name == "repair": img.disc(16, 16, 13, 13, c("#6fa86b", 150), 140)
    elif name == "gather":
        line(8, 25, 23, 8, c("#a67743"), 3); img.poly([(21, 4), (29, 11), (23, 13), (18, 9)], c("#cfd6dc"))
    elif name == "hunt":
        line(5, 21, 27, 21, c("#84613b"), 2); line(16, 21, 8, 5, w, 2); line(16, 21, 24, 5, w, 2); img.disc(16, 21, 3, 3, red)
    elif name == "salvage":
        line(8, 24, 24, 8, br, 3); img.disc(9, 9, 5, 5, g); img.disc(23, 23, 5, 5, g); img.rect(13, 13, 6, 6, gd)
    elif name == "rally":
        line(10, 27, 10, 5, w, 3); img.poly([(11, 6), (27, 10), (11, 17)], red)
    elif name == "research":
        img.disc(14, 14, 8, 8, c("#a8c7e8", 220), 220); img.disc(14, 14, 4, 4, c("#244b73")); line(19, 19, 27, 27, g, 4)
    elif name == "craft":
        line(7, 23, 23, 7, g, 3); line(23, 23, 7, 7, g, 3); img.disc(16, 16, 4, 4, w)
    elif name == "train":
        img.disc(16, 9, 5, 5, w); img.poly([(7, 27), (16, 15), (25, 27)], bl); line(7, 27, 25, 27, g, 2)
    elif name == "upgrade":
        img.poly([(16, 4), (27, 16), (8, 16)], g); img.rect(12, 16, 8, 10, gd); line(6, 27, 26, 27, w, 2)
    elif name == "sell":
        img.disc(16, 16, 10, 10, g); img.rect(9, 15, 14, 3, gd); line(10, 10, 22, 22, red, 2)
    elif name == "ability" or name == "skill":
        for a in range(0, 360, 45):
            r = math.radians(a); line(16, 16, 16 + math.cos(r) * 11, 16 + math.sin(r) * 11, g, 2)
        img.disc(16, 16, 4, 4, w)
    elif name == "weapon":
        line(7, 25, 25, 7, w, 3); line(7, 25, 13, 27, gd, 3); line(11, 21, 20, 11, gd, 2)
    elif name == "shield":
        img.poly([(16, 4), (27, 9), (24, 24), (16, 29), (8, 24), (5, 9)], bl); img.disc(16, 16, 4, 4, g)
    elif name == "pause":
        img.rect(9, 7, 5, 18, w); img.rect(18, 7, 5, 18, w)
    elif name == "play":
        img.poly([(10, 7), (25, 16), (10, 25)], g)
    elif name == "speed":
        line(6, 10, 16, 16, g, 3); line(16, 16, 6, 22, g, 3); line(16, 10, 26, 16, w, 3); line(26, 16, 16, 22, w, 3)
    elif name == "help":
        img.disc(16, 16, 12, 12, c("#31546d")); img.disc(16, 16, 9, 9, c("#5b84a3"));
        # question mark drawn with blocks
        img.rect(13, 8, 7, 3, w); img.rect(18, 10, 3, 5, w); img.rect(15, 15, 6, 3, w); img.rect(15, 20, 3, 3, w); img.rect(15, 25, 3, 3, g)
    elif name == "debug":
        img.disc(16, 16, 10, 8, c("#5ba85b")); line(16, 6, 16, 26, dk, 2)
    elif name == "missions" or name == "save" or name == "load":
        img.rect(6, 6, 20, 22, c("#d7c9a7")); img.rect(9, 6, 14, 5, c("#7b5a36")); img.rect(9, 17, 14, 8, c("#c9b88e"));
    elif name == "language":
        img.disc(16, 16, 12, 12, c("#3c6d8f")); img.disc(16, 16, 7, 7, c("#7fb3d6")); line(4, 16, 28, 16, w, 2); line(16, 4, 16, 28, w, 2)
    elif name == "exit":
        img.rect(5, 7, 12, 18, c("#6b3a2e")); line(15, 16, 28, 16, g, 3); line(22, 10, 28, 16, g, 3); line(22, 22, 28, 16, g, 3)
    elif name == "options":
        img.disc(16, 16, 10, 10, gd); img.disc(16, 16, 6, 6, c("#5d6066")); img.disc(16, 16, 3, 3, dk)
    elif name == "back":
        line(24, 16, 8, 16, g, 4); line(8, 16, 15, 9, g, 4); line(8, 16, 15, 23, g, 4)
    elif name == "ok":
        line(7, 17, 13, 24, g, 4); line(13, 24, 26, 7, g, 4)
    elif name == "lock":
        img.rect(8, 14, 16, 13, gd); img.rect(10, 14, 12, 11, g); img.disc(16, 11, 5, 5, c("#101010")); img.disc(16, 11, 3, 3, g)
    elif name == "hero" or name == "worker" or name == "soldier" or name == "building":
        if name == "hero": img.poly([(16, 4), (27, 9), (25, 24), (16, 29), (7, 24), (5, 9)], g)
        elif name == "worker": line(7, 25, 23, 8, c("#a67743"), 4); img.poly([(21, 4), (29, 11), (23, 13), (18, 9)], c("#cfd6dc"))
        elif name == "soldier": line(8, 26, 24, 6, w, 3); img.poly([(7, 27), (17, 15), (14, 27)], bl)
        else: img.poly([(4, 26), (16, 7), (28, 26)], br); img.rect(8, 19, 16, 7, c("#d7c9a7"))
    elif name == "check":
        line(7, 16, 14, 24, g, 4); line(14, 24, 26, 6, g, 4)
    elif name == "cross":
        line(8, 8, 24, 24, red, 4); line(24, 8, 8, 24, red, 4)
    elif name == "arrow_left":
        line(24, 16, 8, 16, w, 4); line(8, 16, 14, 10, w, 4); line(8, 16, 14, 22, w, 4)
    elif name == "arrow_right":
        line(8, 16, 24, 16, w, 4); line(24, 16, 18, 10, w, 4); line(24, 16, 18, 22, w, 4)
    elif name == "scroll_up":
        line(8, 22, 16, 10, w, 4); line(16, 10, 24, 22, w, 4)
    elif name == "scroll_down":
        line(8, 10, 16, 22, w, 4); line(16, 22, 24, 10, w, 4)
    elif name == "sound":
        img.poly([(5, 12), (10, 12), (16, 6), (16, 26), (10, 20), (5, 20)], w)
        line(20, 11, 23, 16, g, 2); line(23, 16, 20, 21, g, 2); line(24, 8, 28, 16, gd, 2); line(28, 16, 24, 24, gd, 2)
    elif name == "mute":
        img.poly([(5, 12), (10, 12), (16, 6), (16, 26), (10, 20), (5, 20)], w)
        line(21, 11, 28, 21, red, 3); line(28, 11, 21, 21, red, 3)
    elif name == "audio":
        img.disc(11, 23, 5, 4, g); img.rect(14, 8, 2, 15, g); img.poly([(14, 8), (26, 5), (26, 10), (14, 13)], g)
        img.disc(23, 19, 5, 4, g); img.rect(26, 5, 2, 14, g)
    else:
        img.disc(16, 16, 8, 8, g)
    # subtle dark rim
    img.rect(0, 0, 32, 1, (0, 0, 0, 70)); img.rect(0, 31, 32, 1, (0, 0, 0, 90))


def make_icons():
    names = ["gold", "wood", "food", "pop", "attack", "attack_move", "stop", "patrol", "stance_aggressive",
             "stance_defensive", "stance_hold", "stance_passive", "formation_line", "formation_column",
             "formation_free", "build", "repair", "gather", "hunt", "salvage", "rally", "research", "craft",
             "train", "upgrade", "sell", "ability", "skill", "weapon", "shield", "pause", "play", "speed",
             "help", "debug", "missions", "save", "load", "language", "exit", "options", "back", "ok", "lock",
             "hero", "worker", "soldier", "building", "check", "cross", "arrow_left", "arrow_right",
             "scroll_up", "scroll_down", "sound", "mute", "audio"]
    for name in names:
        img = icon_canvas()
        draw_icon(name, img)
        img.save_bmp(os.path.join(UI, "ui_i_" + name + ".bmp"))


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
    img = Img(160, 160)
    img.disc(80, 80, 72, 72, c("#7b1f18"))
    img.disc(80, 80, 64, 64, c("#b23a2f"))
    img.disc(80, 80, 56, 56, c("#d6a94c"))
    img.disc(80, 80, 50, 50, c("#8a241d"))
    # lambda
    img.poly([(80, 28), (104, 124), (88, 124), (80, 86), (72, 124), (56, 124)], c("#f2d48a"))
    img.disc(80, 80, 74, 74, (0, 0, 0, 0), 0)
    img.save_bmp(os.path.join(UI, "ui_emblem.bmp"))


def main():
    os.makedirs(UI, exist_ok=True)
    make_main_background()
    make_campaign_background()
    make_loading_missions()
    make_portraits()
    make_icons()
    make_minimap_ring()
    make_emblem()
    print("UI assets generated under", UI)


if __name__ == "__main__":
    main()
