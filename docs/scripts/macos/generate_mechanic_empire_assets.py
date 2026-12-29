#!/usr/bin/env python3
"""Generate original modern 2D simulator art and audio for MECHANIC EMPIRE.

All artwork is drawn procedurally with gradients, anti-aliased shapes and layered lighting so
the sample owns a complete workshop/vehicle/component/tool pack without external engines or
third-party assets. Uses only the Python standard library.
Usage: python3 docs/scripts/macos/generate_mechanic_empire_assets.py
"""
from __future__ import annotations
import math, os, random, struct, wave

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Mechanic_Empire", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0


def clamp(v, a=0.0, b=1.0):
    return max(a, min(b, v))


def hexc(s, a=255):
    h = s.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mix(c1, c2, t):
    t = clamp(t)
    return tuple(int(round(c1[i] + (c2[i] - c1[i]) * t)) for i in range(4))


def shade(c, k, a=None):
    if k >= 0:
        return (int(c[0] + (255 - c[0]) * k), int(c[1] + (255 - c[1]) * k), int(c[2] + (255 - c[2]) * k), c[3] if a is None else a)
    t = -k
    return (int(c[0] * (1 - t)), int(c[1] * (1 - t)), int(c[2] * (1 - t)), c[3] if a is None else a)


class Canvas:
    def __init__(self, w, h, bg=(0, 0, 0, 0)):
        self.w, self.h = w, h
        self.px = [[bg for _ in range(w)] for _ in range(h)]

    def blend(self, x, y, c, cov=1.0):
        if x < 0 or y < 0 or x >= self.w or y >= self.h or c[3] <= 0 or cov <= 0:
            return
        sa = (c[3] / 255.0) * clamp(cov)
        dr, dg, db, da = self.px[y][x]
        da = da / 255.0
        oa = sa + da * (1 - sa)
        if oa <= 0.0001:
            return
        self.px[y][x] = (
            int(clamp((c[0] * sa + dr * da * (1 - sa)) / oa, 0, 255)),
            int(clamp((c[1] * sa + dg * da * (1 - sa)) / oa, 0, 255)),
            int(clamp((c[2] * sa + db * da * (1 - sa)) / oa, 0, 255)),
            int(oa * 255))

    def rect(self, x, y, w, h, c, radius=0, gradient=None):
        x0, y0, x1, y1 = int(max(0, math.floor(x))), int(max(0, math.floor(y))), int(min(self.w, math.ceil(x + w))), int(min(self.h, math.ceil(y + h)))
        rr = max(0, min(radius, min(w, h) * 0.5))
        for py in range(y0, y1):
            for px in range(x0, x1):
                cx = px + 0.5
                cy = py + 0.5
                dx = max(x + rr - cx, 0, cx - (x + w - rr))
                dy = max(y + rr - cy, 0, cy - (y + h - rr))
                cov = clamp(0.5 + min(0.5, rr - math.sqrt(dx * dx + dy * dy)))
                if cov <= 0:
                    continue
                col = mix(gradient[0], gradient[1], (cy - y) / max(1, h)) if gradient else c
                self.blend(px, py, col, cov)

    def ellipse(self, cx, cy, rx, ry, c, edge=1.0):
        x0, x1 = int(max(0, cx - rx - 1)), int(min(self.w, cx + rx + 1))
        y0, y1 = int(max(0, cy - ry - 1)), int(min(self.h, cy + ry + 1))
        for py in range(y0, y1):
            for px in range(x0, x1):
                dx = (px + 0.5 - cx) / max(rx, 0.01)
                dy = (py + 0.5 - cy) / max(ry, 0.01)
                d = math.sqrt(dx * dx + dy * dy)
                cov = 1.0 if d <= 1 else clamp(1 - (d - 1) * min(rx, ry) / edge)
                if cov > 0:
                    self.blend(px, py, c, cov)

    def line(self, x0, y0, x1, y1, width, c):
        pad = width + 1
        for py in range(int(max(0, min(y0, y1) - pad)), int(min(self.h, max(y0, y1) + pad + 1))):
            for px in range(int(max(0, min(x0, x1) - pad)), int(min(self.w, max(x0, x1) + pad + 1))):
                vx, vy = x1 - x0, y1 - y0
                l2 = vx * vx + vy * vy
                t = clamp(((px + 0.5 - x0) * vx + (py + 0.5 - y0) * vy) / max(l2, 0.001))
                d = math.hypot(px + 0.5 - (x0 + vx * t), py + 0.5 - (y0 + vy * t))
                cov = clamp(width * 0.5 + 0.5 - d)
                if cov > 0:
                    self.blend(px, py, c, cov)

    def poly(self, pts, c, edge=1.0):
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        for py in range(int(max(0, math.floor(min(ys)))), int(min(self.h, math.ceil(max(ys))))):
            for px in range(int(max(0, math.floor(min(xs)))), int(min(self.w, math.ceil(max(xs))))):
                inside = 0
                for sx, sy in ((0.25, 0.25), (0.75, 0.25), (0.25, 0.75), (0.75, 0.75)):
                    x, y = px + sx, py + sy
                    hit = False
                    j = len(pts) - 1
                    for i in range(len(pts)):
                        xi, yi = pts[i]; xj, yj = pts[j]
                        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi):
                            hit = not hit
                        j = i
                    if hit:
                        inside += 1
                if inside:
                    self.blend(px, py, c, inside / 4.0)

    def save(self, path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        data = bytearray()
        for y in range(self.h - 1, -1, -1):
            for x in range(self.w):
                r, g, b, a = self.px[y][x]
                data.extend((b, g, r, a))
        h = bytearray(54)
        h[0:2] = b"BM"
        struct.pack_into("<I", h, 2, 54 + len(data)); struct.pack_into("<I", h, 10, 54)
        struct.pack_into("<I", h, 14, 40); struct.pack_into("<i", h, 18, self.w); struct.pack_into("<i", h, 22, self.h)
        struct.pack_into("<H", h, 26, 1); struct.pack_into("<H", h, 28, 32); struct.pack_into("<I", h, 34, len(data))
        with open(path, "wb") as f:
            f.write(h); f.write(data)


def soft_glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / r) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.25)))


def save_asset(rel, cv):
    cv.save(os.path.join(ASSETS, rel))


def make_logo():
    cv = Canvas(256, 256, (10, 13, 20, 255))
    cv.rect(0, 0, 256, 256, (0, 0, 0, 0), 0, ((18, 26, 38, 255), (6, 8, 14, 255)))
    cv.ellipse(128, 128, 108, 108, (24, 34, 50, 255))
    cv.ellipse(128, 128, 98, 98, (14, 20, 30, 255))
    soft_glow(cv, 128, 102, 92, (255, 150, 50, 180))
    # Gear ring.
    for i in range(16):
        a = i * TAU / 16
        cv.line(128 + math.cos(a) * 92, 128 + math.sin(a) * 92, 128 + math.cos(a) * 106, 128 + math.sin(a) * 106, 11, (192, 136, 62, 255))
    cv.ellipse(128, 128, 88, 88, (164, 112, 48, 255)); cv.ellipse(128, 128, 78, 78, (38, 46, 58, 255))
    cv.line(70, 166, 92, 106, 16, (222, 228, 236, 255)); cv.line(92, 106, 122, 164, 16, (168, 176, 188, 255))
    cv.ellipse(92, 104, 13, 13, (240, 244, 250, 255))
    cv.line(150, 84, 150, 172, 14, (224, 230, 238, 255)); cv.ellipse(150, 82, 18, 14, (255, 148, 52, 255))
    cv.rect(66, 184, 128, 22, (0, 0, 0, 0), 6, ((255, 168, 68, 255), (196, 92, 32, 255)))
    cv.save(os.path.join(ASSETS, "app.bmp"))


def make_workshop_bg():
    cv = Canvas(1280, 720, (17, 20, 27, 255))
    # Back wall with industrial panelling and warm overhead lights.
    cv.rect(0, 0, 1280, 520, (0, 0, 0, 0), 0, ((34, 40, 52, 255), (18, 22, 30, 255)))
    for x in range(0, 1280, 128):
        cv.rect(x, 0, 3, 520, (12, 15, 21, 255))
    for y in range(70, 520, 110):
        cv.rect(0, y, 1280, 3, (18, 22, 30, 220))
    # Floor with perspective lanes.
    cv.rect(0, 500, 1280, 220, (0, 0, 0, 0), 0, ((44, 48, 56, 255), (22, 25, 31, 255)))
    for x in range(-200, 1480, 160):
        cv.line(x, 500, x - 120, 720, 4, (58, 64, 74, 170))
    for y in range(520, 720, 38):
        cv.rect(0, y, 1280, 2, (69, 76, 88, 80))
    # Ceiling lights.
    for cx in (220, 640, 1060):
        soft_glow(cv, cx, 44, 140, (255, 220, 160, 120))
        cv.rect(cx - 78, 24, 156, 22, (0, 0, 0, 0), 8, ((255, 244, 214, 255), (200, 188, 158, 255)))
    # Garage doors and windows.
    for x in (60, 900):
        cv.rect(x, 120, 310, 300, (0, 0, 0, 0), 4, ((20, 24, 32, 255), (30, 34, 42, 255)))
        for sy in range(142, 410, 44):
            cv.rect(x + 14, sy, 282, 5, (54, 60, 72, 220))
        cv.rect(x + 108, 326, 94, 94, (14, 18, 26, 255), 4)
    # Hydraulic lift in the main bay.
    cv.rect(392, 542, 496, 20, (0, 0, 0, 0), 4, ((188, 132, 46, 255), (106, 74, 28, 255)))
    cv.rect(420, 560, 80, 14, (48, 52, 62, 255), 2); cv.rect(780, 560, 80, 14, (48, 52, 62, 255), 2)
    cv.rect(470, 418, 28, 130, (0, 0, 0, 0), 6, ((168, 172, 180, 255), (82, 86, 96, 255)))
    cv.rect(782, 418, 28, 130, (0, 0, 0, 0), 6, ((168, 172, 180, 255), (82, 86, 96, 255)))
    cv.rect(500, 408, 280, 24, (0, 0, 0, 0), 6, ((196, 146, 58, 255), (112, 78, 30, 255)))
    # Tool cabinets and tire racks on sides.
    for idx, x in enumerate((20, 1000, 1130)):
        cv.rect(x, 270, 110, 260, (0, 0, 0, 0), 8, ((78, 34, 32, 255), (42, 18, 18, 255)))
        for y in (286, 348, 410, 472):
            cv.rect(x + 12, y, 86, 44, (82, 38, 36, 255), 4)
            cv.rect(x + 40, y + 17, 30, 7, (214, 184, 122, 255), 3)
    for r in range(4):
        cv.ellipse(1080, 190 + r * 36, 48, 20, (20, 22, 26, 255))
        cv.ellipse(1080, 190 + r * 36, 28, 11, (72, 76, 84, 255))
        cv.ellipse(1080, 190 + r * 36, 12, 5, (150, 154, 160, 255))
    cv.save(os.path.join(ASSETS, "Workshop", "workshop_bg.bmp"))


class Model:
    def __init__(self, mid, brand, name, year, cat, price, hp, weight, color, style):
        self.id, self.brand, self.name, self.year, self.cat = mid, brand, name, year, cat
        self.price, self.hp, self.weight, self.color, self.style = price, hp, weight, color, style


MODELS = [
    Model("vesper_c1", "Lumen", "Vesper C1", 2018, "Compact", 9200, 118, 1180, "#3f78b8", "hatch"),
    Model("vesper_eco", "Lumen", "Vesper Eco", 2021, "Compact", 13800, 104, 1210, "#70b49c", "hatch"),
    Model("alder_240", "Norvik", "Alder 240", 2020, "Sedan", 18600, 162, 1440, "#b8bec8", "sedan"),
    Model("alder_touring", "Norvik", "Alder Touring", 2022, "Sedan", 24800, 184, 1510, "#2e405f", "sedan"),
    Model("falco_gt", "Velocita", "Falco GT", 2021, "Sports", 46500, 328, 1390, "#d33e32", "sports"),
    Model("falco_r", "Velocita", "Falco R", 2023, "Sports", 68900, 412, 1320, "#e8b52f", "sports"),
    Model("trail_4x4", "Ironridge", "Trail 4x4", 2019, "SUV", 32400, 212, 2040, "#546a48", "suv"),
    Model("overland_xl", "Ironridge", "Overland XL", 2021, "SUV", 44200, 248, 2260, "#6d727a", "suv"),
    Model("cargo_9", "Portway", "Cargo 9", 2017, "Van", 16900, 132, 1890, "#d9d9d2", "van"),
    Model("regent_54", "Aurelia", "Regent 54", 1962, "Classic", 28700, 96, 1260, "#7d2b2b", "classic"),
    Model("sovereign_l", "Aurelia", "Sovereign L", 2022, "Luxury", 76500, 286, 2070, "#1c1d24", "luxury"),
    Model("vortex_cup", "Apex", "Vortex Cup", 2024, "Race", 124000, 486, 1050, "#1f9bd1", "race"),
]


def car_side(m):
    cv = Canvas(360, 150)
    col = hexc(m.color)
    body = mix(col, (255, 255, 255, 255), 0.12)
    dark = shade(col, -0.55)
    # shadow and ground reflection
    cv.ellipse(180, 132, 154, 12, (5, 6, 10, 150))
    style = m.style
    if style in ("suv", "van"):
        h = 62 if style == "suv" else 72; base_y = 114
        cv.rect(34, base_y - h, 286, h, (0, 0, 0, 0), 12, (body, dark))
        cv.rect(44, base_y - h - 8, 268, 20, (0, 0, 0, 0), 10, (body, shade(col, -0.15)))
    elif style == "sports":
        cv.poly([(24, 98), (48, 74), (118, 62), (175, 48), (246, 64), (326, 78), (344, 102), (322, 112), (42, 112)], body)
        cv.poly([(68, 96), (100, 72), (118, 70), (118, 96)], dark); cv.poly([(132, 66), (170, 54), (226, 68), (242, 96), (132, 96)], (38, 58, 76, 255))
    elif style == "race":
        cv.poly([(18, 104), (40, 82), (132, 66), (186, 48), (250, 62), (332, 78), (346, 104), (326, 114), (34, 114)], body)
        cv.poly([(60, 96), (106, 70), (132, 68), (132, 96)], dark)
        cv.rect(150, 44, 70, 9, (16, 16, 20, 255), 3); cv.rect(174, 28, 18, 18, shade(col, -0.1), 3)
    elif style == "classic":
        cv.rect(46, 74, 268, 36, (0, 0, 0, 0), 18, (body, shade(col, -0.35)))
        cv.poly([(92, 78), (112, 48), (238, 48), (266, 78)], shade(col, -0.05))
        cv.rect(118, 52, 44, 26, (48, 68, 82, 255), 4); cv.rect(174, 52, 58, 26, (48, 68, 82, 255), 4)
        cv.ellipse(180, 104, 8, 8, (238, 212, 150, 255))
    elif style == "luxury":
        cv.poly([(34, 104), (54, 76), (130, 62), (180, 54), (248, 68), (326, 82), (336, 104), (320, 114), (46, 114)], body)
        cv.poly([(128, 70), (170, 58), (228, 68), (238, 96), (128, 96)], (34, 44, 56, 255))
        cv.rect(42, 98, 270, 4, (224, 190, 120, 255))
    else:
        cv.poly([(38, 108), (52, 80), (126, 68), (174, 54), (246, 68), (310, 82), (330, 106), (314, 116), (50, 116)], body)
        cv.poly([(128, 68), (166, 58), (222, 68), (238, 96), (128, 96)], (38, 58, 76, 255))
    # body highlight and trim
    cv.rect(40, 96, 280, 3, (255, 255, 255, 50), 2)
    if style not in ("suv", "van"):
        cv.poly([(124, 68), (170, 56), (222, 68), (234, 94), (124, 94)], (38, 58, 76, 255))
        cv.line(154, 58, 154, 94, 3, dark)
    # headlights and grille
    cv.ellipse(326, 92 if style != "classic" else 88, 12, 7, (255, 232, 170, 255))
    cv.ellipse(34, 92, 9, 7, (222, 48, 42, 255))
    cv.rect(292, 102, 34, 8, (20, 22, 28, 255), 3)
    # wheels
    for wx in (104, 270):
        cv.ellipse(wx, 118, 31, 31, (10, 11, 15, 255))
        cv.ellipse(wx, 118, 20, 20, (128, 134, 146, 255))
        cv.ellipse(wx, 118, 12, 12, (52, 56, 66, 255))
        for i in range(5):
            a = i * TAU / 5
            cv.line(wx + math.cos(a) * 4, 118 + math.sin(a) * 4, wx + math.cos(a) * 18, 118 + math.sin(a) * 18, 4, (180, 186, 196, 255))
    cv.rect(40, 106, 280, 6, (22, 24, 30, 160), 3)
    return cv


def car_front(m, rear=False):
    cv = Canvas(190, 150)
    col = hexc(m.color); body = mix(col, (255, 255, 255, 255), 0.14); dark = shade(col, -0.5)
    cv.ellipse(95, 138, 72, 9, (5, 6, 10, 150))
    cv.rect(34, 94, 122, 26, (0, 0, 0, 0), 10, (body, dark))
    h = 56 if m.style in ("suv", "van") else 44
    cv.poly([(48, 96), (62, 54), (128, 54), (142, 96)], body)
    cv.rect(68, 60, 54, 26, (38, 58, 76, 255), 5)
    if not rear:
        cv.ellipse(60, 100, 12, 8, (255, 232, 170, 255)); cv.ellipse(130, 100, 12, 8, (255, 232, 170, 255))
        cv.rect(72, 106, 46, 8, (20, 22, 28, 255), 3); cv.rect(84, 108, 22, 4, (188, 194, 204, 255), 2)
    else:
        cv.ellipse(58, 100, 13, 8, (224, 42, 38, 255)); cv.ellipse(132, 100, 13, 8, (224, 42, 38, 255))
        cv.rect(70, 106, 50, 6, (28, 30, 36, 255), 2); cv.rect(86, 90, 18, 5, (230, 230, 236, 255), 2)
    for wx in (48, 142):
        cv.ellipse(wx, 124, 16, 19, (10, 11, 15, 255)); cv.ellipse(wx, 124, 9, 12, (126, 132, 142, 255))
    return cv


def car_top(m):
    cv = Canvas(190, 300)
    col = hexc(m.color); body = mix(col, (255, 255, 255, 255), 0.12); dark = shade(col, -0.42)
    cv.ellipse(95, 155, 74, 132, (6, 8, 12, 90))
    cv.rect(42, 26, 106, 248, (0, 0, 0, 0), 38, (body, shade(col, -0.25)))
    cv.rect(52, 28, 86, 34, (0, 0, 0, 0), 14, (shade(col, 0.08), dark))
    cv.rect(58, 100, 74, 64, (34, 52, 70, 255), 14)
    cv.rect(54, 106, 82, 52, (38, 58, 78, 255), 10)
    cv.rect(58, 190, 74, 54, (38, 58, 78, 255), 10)
    cv.rect(60, 34, 70, 10, (255, 238, 190, 160), 4)
    cv.rect(60, 254, 70, 8, (230, 54, 48, 200), 4)
    for wx in (40, 150):
        cv.rect(wx - 7, 66, 14, 48, (10, 11, 14, 255), 5); cv.rect(wx - 5, 74, 10, 32, (120, 126, 136, 255), 4)
        cv.rect(wx - 7, 186, 14, 48, (10, 11, 14, 255), 5); cv.rect(wx - 5, 196, 10, 32, (120, 126, 136, 255), 4)
    return cv


def make_vehicles():
    for m in MODELS:
        save_asset("Vehicles/" + m.id + "_side.bmp", car_side(m))
        save_asset("Vehicles/" + m.id + "_front.bmp", car_front(m, False))
        save_asset("Vehicles/" + m.id + "_rear.bmp", car_front(m, True))
        save_asset("Vehicles/" + m.id + "_top.bmp", car_top(m))
    # Engine bay background.
    cv = Canvas(640, 360, (12, 14, 18, 255))
    cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, ((26, 30, 38, 255), (12, 14, 18, 255)))
    cv.rect(28, 26, 584, 308, (0, 0, 0, 0), 20, ((48, 52, 60, 255), (23, 26, 32, 255)))
    cv.rect(44, 42, 552, 276, (0, 0, 0, 0), 16, ((17, 20, 26, 255), (28, 32, 40, 255)))
    for i in range(10):
        cv.line(60 + i * 58, 48, 60 + i * 58, 330, 2, (48, 52, 62, 110))
    cv.save(os.path.join(ASSETS, "Vehicles", "engine_bay.bmp"))
    # Underside.
    cv = Canvas(640, 360, (8, 9, 12, 255))
    cv.rect(40, 70, 560, 220, (0, 0, 0, 0), 24, ((42, 44, 50, 255), (18, 19, 24, 255)))
    cv.rect(110, 150, 420, 34, (0, 0, 0, 0), 8, ((76, 80, 90, 255), (38, 40, 48, 255)))
    for wx in (150, 490):
        cv.ellipse(wx, 120, 46, 15, (24, 26, 32, 255)); cv.ellipse(wx, 242, 46, 15, (24, 26, 32, 255))
    cv.save(os.path.join(ASSETS, "Vehicles", "underside.bmp"))
    # Interior.
    cv = Canvas(640, 360, (18, 16, 18, 255))
    cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, ((38, 34, 36, 255), (16, 14, 16, 255)))
    cv.rect(56, 72, 528, 84, (32, 36, 44, 255), 22)
    cv.ellipse(160, 114, 54, 34, (20, 22, 28, 255)); cv.ellipse(480, 114, 54, 34, (20, 22, 28, 255))
    cv.ellipse(320, 210, 180, 48, (66, 54, 44, 255)); cv.ellipse(320, 210, 80, 34, (26, 24, 26, 255))
    cv.ellipse(320, 156, 36, 68, (28, 26, 28, 255)); cv.ellipse(320, 160, 24, 48, (82, 62, 44, 255))
    cv.save(os.path.join(ASSETS, "Vehicles", "interior.bmp"))
    # Test track.
    cv = Canvas(1280, 720, (22, 30, 24, 255))
    cv.rect(0, 0, 1280, 720, (0, 0, 0, 0), 0, ((44, 72, 48, 255), (16, 34, 22, 255)))
    for y in range(0, 720, 90):
        cv.rect(0, y, 1280, 2, (36, 62, 42, 120))
    cv.rect(90, 120, 1100, 480, (0, 0, 0, 0), 70, ((42, 44, 50, 255), (22, 24, 28, 255)))
    cv.rect(150, 165, 980, 390, (0, 0, 0, 0), 50, ((36, 68, 40, 255), (24, 50, 30, 255)))
    for x in range(180, 1120, 74):
        cv.rect(x, 118, 42, 8, (238, 236, 220, 230))
        cv.rect(x, 594, 42, 8, (238, 236, 220, 230))
    for x in range(160, 1140, 90):
        cv.rect(x, 348, 46, 6, (232, 218, 130, 180))
    cv.save(os.path.join(ASSETS, "Vehicles", "test_track.bmp"))


COMPONENTS = {
    "engine_block": ("Engine Block", "#6c7480", "engine"), "cylinder_head": ("Cylinder Head", "#9aa2ac", "engine"),
    "pistons": ("Pistons", "#bec6ce", "engine"), "connecting_rods": ("Connecting Rods", "#8e96a0", "engine"),
    "crankshaft": ("Crankshaft", "#7a828c", "engine"), "camshaft": ("Camshaft", "#aab2bc", "engine"),
    "valves": ("Valves", "#c2cad2", "engine"), "timing_belt": ("Timing Belt", "#2c2e34", "engine"),
    "timing_chain": ("Timing Chain", "#9098a0", "engine"), "oil_pump": ("Oil Pump", "#76808a", "engine"),
    "oil_filter": ("Oil Filter", "#3f74b8", "engine"), "air_filter": ("Air Filter", "#c8a45a", "engine"),
    "spark_plugs": ("Spark Plugs", "#d4d8de", "engine"), "ignition_coils": ("Ignition Coils", "#8a3444", "engine"),
    "injectors": ("Fuel Injectors", "#4c6c9c", "engine"), "turbo": ("Turbocharger", "#b06a3c", "engine"),
    "starter_motor": ("Starter Motor", "#646c78", "engine"), "intake_manifold": ("Intake Manifold", "#8c96a2", "engine"),
    "exhaust_manifold": ("Exhaust Manifold", "#70483e", "engine"),
    "clutch": ("Clutch", "#988a78", "transmission"), "gearbox": ("Gearbox", "#74808c", "transmission"),
    "gears": ("Gear Set", "#a2aab4", "transmission"), "axle_shafts": ("Axle Shafts", "#8c949e", "transmission"),
    "differential": ("Differential", "#7a828c", "transmission"), "half_shafts": ("Half Shafts", "#9ca4ae", "transmission"),
    "gaskets": ("Gasket Set", "#b64c3c", "transmission"), "flywheel": ("Flywheel", "#6c727c", "transmission"),
    "brake_discs": ("Brake Discs", "#a8b0ba", "brakes"), "brake_pads": ("Brake Pads", "#3c4048", "brakes"),
    "brake_calipers": ("Brake Calipers", "#b4563c", "brakes"), "brake_pump": ("Brake Master Cylinder", "#7c8490", "brakes"),
    "brake_lines": ("Brake Lines", "#66707c", "brakes"), "brake_fluid": ("Brake Fluid Reservoir", "#d6b45c", "brakes"),
    "abs_module": ("ABS Module", "#404852", "brakes"), "brake_sensors": ("Brake Sensors", "#7088a8", "brakes"),
    "shocks": ("Shock Absorbers", "#4c6a9c", "suspension"), "springs": ("Coil Springs", "#9c4a42", "suspension"),
    "control_arms": ("Control Arms", "#6e7680", "suspension"), "ball_joints": ("Ball Joints", "#88909a", "suspension"),
    "bushings": ("Bushings", "#2e3238", "suspension"), "anti_roll_bar": ("Anti-Roll Bar", "#7c848e", "suspension"),
    "wheel_bearings": ("Wheel Bearings", "#a0a8b2", "suspension"),
    "battery": ("Battery", "#363c46", "electrical"), "alternator": ("Alternator", "#9aa2ac", "electrical"),
    "fuses": ("Fuse Box", "#2e5a44", "electrical"), "relays": ("Relays", "#2c3a56", "electrical"),
    "wiring_harness": ("Wiring Harness", "#b05a3c", "electrical"), "electrical_sensors": ("Sensors", "#5c78a0", "electrical"),
    "ecu": ("ECU", "#404a58", "electrical"),
    "radiator": ("Radiator", "#7c8892", "cooling"), "cooling_fans": ("Cooling Fans", "#50565e", "cooling"),
    "thermostat": ("Thermostat", "#b48a4a", "cooling"), "water_pump": ("Water Pump", "#8c949e", "cooling"),
    "coolant_hoses": ("Coolant Hoses", "#2c2e34", "cooling"), "expansion_tank": ("Expansion Tank", "#c8d0d6", "cooling"),
    "hood": ("Hood", "#52606c", "body"), "doors": ("Doors", "#52606c", "body"), "bumpers": ("Bumpers", "#3c444e", "body"),
    "fenders": ("Fenders", "#52606c", "body"), "roof": ("Roof", "#52606c", "body"), "trunk": ("Trunk", "#52606c", "body"),
    "glass": ("Glass", "#6c9ab0", "body"), "headlights": ("Headlights", "#f0e0a8", "body"), "mirrors": ("Mirrors", "#58606a", "body"),
    "seats": ("Seats", "#6c5440", "interior"), "dashboard": ("Dashboard", "#3c3a40", "interior"),
    "steering_wheel": ("Steering Wheel", "#2c2a2e", "interior"), "pedals": ("Pedals", "#7c8490", "interior"),
    "instrument_cluster": ("Instrument Cluster", "#34465c", "interior"), "console": ("Center Console", "#4c4644", "interior"),
    "upholstery": ("Upholstery", "#8c6c4c", "interior"),
}

TOOLS = {
    "wrench_set": ("Wrench Set", "hand"), "socket_set": ("Socket Set", "hand"), "ratchet": ("Ratchet", "hand"),
    "screwdriver": ("Screwdrivers", "hand"), "pliers": ("Pliers", "hand"), "hammer": ("Hammer", "hand"),
    "puller": ("Bearing Puller", "hand"), "torque_wrench": ("Torque Wrench", "hand"),
    "impact_gun": ("Impact Gun", "electric"), "drill": ("Drill", "electric"), "grinder": ("Angle Grinder", "electric"),
    "sander": ("Sander", "electric"), "welder": ("Welder", "electric"), "lift": ("Hydraulic Lift", "machine"),
    "engine_crane": ("Engine Crane", "machine"), "compressor": ("Air Compressor", "machine"),
    "jack": ("Hydraulic Jack", "machine"), "press": ("Hydraulic Press", "machine"),
    "tire_machine": ("Tire Changer", "machine"), "balancer": ("Wheel Balancer", "machine"),
    "obd_scanner": ("OBD Scanner", "diagnostic"), "multimeter": ("Multimeter", "diagnostic"),
    "battery_tester": ("Battery Tester", "diagnostic"), "pressure_gauge": ("Pressure Gauge", "diagnostic"),
    "compression_tester": ("Compression Tester", "diagnostic"), "thermometer": ("Thermometer", "diagnostic"),
    "coolant_tester": ("Coolant Pressure Tester", "diagnostic"),
}


def component_icon(cid, name, color, sub):
    cv = Canvas(96, 96, (0, 0, 0, 0))
    c = hexc(color)
    soft_glow(cv, 48, 50, 44, (120, 160, 200, 40))
    if cid in ("battery",):
        cv.rect(14, 28, 68, 46, (0, 0, 0, 0), 7, (shade(c, 0.18), shade(c, -0.35)))
        cv.rect(22, 21, 13, 10, (190, 196, 204, 255), 2); cv.rect(61, 21, 13, 10, (190, 196, 204, 255), 2)
        cv.rect(26, 42, 12, 14, (230, 70, 60, 255), 2); cv.rect(58, 42, 12, 14, (60, 130, 230, 255), 2)
        cv.rect(22, 32, 52, 4, (236, 202, 92, 255), 2)
    elif cid in ("radiator", "cooling_fans"):
        cv.rect(16, 24, 64, 48, (0, 0, 0, 0), 5, (shade(c, 0.16), shade(c, -0.35)))
        for x in range(24, 74, 9):
            cv.line(x, 29, x, 67, 3, (176, 184, 194, 255))
        if cid == "cooling_fans":
            cv.ellipse(48, 50, 22, 22, (32, 34, 40, 255)); cv.ellipse(48, 50, 6, 6, (180, 186, 196, 255))
            for i in range(5): cv.ellipse(48 + math.cos(i * TAU / 5) * 13, 50 + math.sin(i * TAU / 5) * 13, 7, 4, (120, 126, 136, 255))
    elif cid in ("alternator", "starter_motor", "oil_pump", "water_pump", "gearbox", "differential"):
        cv.ellipse(48, 50, 31, 27, shade(c, 0.12)); cv.ellipse(48, 50, 19, 16, shade(c, -0.35)); cv.ellipse(48, 50, 8, 7, (188, 194, 202, 255))
        cv.rect(66, 42, 14, 12, (156, 162, 172, 255), 3); cv.rect(14, 34, 12, 8, (190, 196, 204, 255), 2)
    elif cid in ("brake_discs", "flywheel", "clutch"):
        cv.ellipse(48, 48, 33, 33, shade(c, -0.15)); cv.ellipse(48, 48, 22, 22, shade(c, 0.18)); cv.ellipse(48, 48, 9, 9, (30, 32, 38, 255))
        for i in range(10): cv.ellipse(48 + math.cos(i * TAU / 10) * 27, 48 + math.sin(i * TAU / 10) * 27, 2, 2, (202, 210, 220, 255))
    elif cid in ("brake_pads",):
        cv.rect(22, 28, 52, 18, (0, 0, 0, 0), 5, (shade(c, 0.12), shade(c, -0.5))); cv.rect(30, 52, 36, 18, (0, 0, 0, 0), 4, (shade(c, 0.08), shade(c, -0.5))); cv.rect(22, 36, 52, 5, (204, 160, 72, 255), 2)
    elif cid in ("spark_plugs", "injectors", "ignition_coils", "valves", "sensors"):
        for i in range(3):
            x = 26 + i * 20
            cv.rect(x, 18, 10, 34, (0, 0, 0, 0), 3, (shade(c, 0.2), shade(c, -0.35))); cv.rect(x + 2, 52, 6, 22, (190, 196, 204, 255), 2)
            cv.rect(x - 3, 16, 16, 8, (220, 224, 230, 255), 2)
    elif cid in ("hood", "doors", "roof", "trunk", "fenders", "bumpers", "mirrors"):
        cv.rect(12, 24, 72, 46, (0, 0, 0, 0), 10, (shade(c, 0.22), shade(c, -0.35)))
        cv.rect(18, 28, 60, 4, (255, 255, 255, 70), 2)
        if cid == "hood":
            cv.line(24, 52, 72, 42, 2, shade(c, -0.45)); cv.line(24, 58, 72, 48, 2, shade(c, -0.45))
    elif cid in ("seats", "dashboard", "steering_wheel", "console", "upholstery", "instrument_cluster"):
        if cid == "steering_wheel":
            cv.ellipse(48, 46, 29, 25, (0, 0, 0, 0)); cv.ellipse(48, 46, 28, 24, shade(c, 0.16)); cv.ellipse(48, 46, 17, 14, (0, 0, 0, 0))
            cv.rect(45, 42, 6, 24, shade(c, -0.2), 2); cv.rect(31, 45, 34, 6, shade(c, -0.2), 2)
        elif cid == "instrument_cluster":
            cv.rect(14, 28, 68, 40, (0, 0, 0, 0), 7, (shade(c, 0.18), shade(c, -0.4)))
            cv.ellipse(33, 48, 12, 12, (24, 28, 34, 255)); cv.ellipse(63, 48, 12, 12, (24, 28, 34, 255))
            cv.line(33, 48, 39, 41, 2, (255, 164, 64, 255)); cv.line(63, 48, 68, 42, 2, (110, 190, 255, 255))
        else:
            cv.rect(16, 26, 64, 44, (0, 0, 0, 0), 9, (shade(c, 0.2), shade(c, -0.4)))
            cv.rect(22, 32, 52, 10, shade(c, 0.3), 4)
    elif cid in ("timing_belt", "timing_chain", "coolant_hoses", "wiring_harness", "brake_lines"):
        cv.ellipse(34, 48, 21, 21, (0, 0, 0, 0)); cv.ellipse(34, 48, 18, 18, shade(c, 0.1)); cv.ellipse(34, 48, 10, 10, (0, 0, 0, 0))
        cv.ellipse(68, 42, 12, 12, shade(c, 0.1)); cv.ellipse(68, 42, 6, 6, (0, 0, 0, 0))
        if cid in ("coolant_hoses", "wiring_harness", "brake_lines"):
            cv.ellipse(68, 42, 12, 12, (0, 0, 0, 0)); cv.line(20, 68, 74, 68, 9, shade(c, -0.1))
    elif cid in ("pistons", "connecting_rods", "crankshaft", "camshaft", "axle_shafts", "half_shafts", "shocks", "springs", "control_arms", "anti_roll_bar"):
        cv.rect(26, 18, 18, 34, (0, 0, 0, 0), 4, (shade(c, 0.22), shade(c, -0.4))); cv.rect(32, 48, 6, 34, (150, 156, 166, 255), 2)
        cv.ellipse(35, 82, 9, 5, shade(c, 0.2))
        if cid in ("crankshaft", "camshaft", "axle_shafts", "half_shafts"):
            cv.line(16, 56, 80, 36, 8, shade(c, 0.12)); cv.ellipse(18, 56, 8, 8, shade(c, -0.2)); cv.ellipse(78, 36, 8, 8, shade(c, -0.2))
        if cid == "springs":
            for k in range(6): cv.ellipse(36, 26 + k * 9, 18, 7, (0, 0, 0, 0)) if False else cv.line(22, 26 + k * 9, 52, 31 + k * 9, 5, shade(c, 0.1))
    elif cid in ("oil_filter", "air_filter", "expansion_tank", "fuses", "relays", "ecu", "abs_module", "thermostat", "gaskets", "bushings", "pedals", "brake_calipers", "brake_pump", "brake_fluid", "headlights", "glass", "turbo", "intake_manifold", "exhaust_manifold"):
        cv.rect(20, 22, 56, 50, (0, 0, 0, 0), 8, (shade(c, 0.2), shade(c, -0.4)))
        cv.rect(28, 30, 40, 16, shade(c, 0.34), 5); cv.ellipse(48, 58, 12, 8, shade(c, -0.3))
        if cid == "turbo":
            cv.ellipse(34, 48, 17, 17, (0, 0, 0, 0)) if False else cv.ellipse(34, 50, 16, 16, shade(c, 0.15)); cv.ellipse(64, 48, 12, 12, shade(c, -0.25))
            cv.ellipse(34, 50, 7, 7, (40, 42, 48, 255)); cv.ellipse(64, 48, 5, 5, (40, 42, 48, 255))
    else:
        cv.rect(18, 22, 60, 52, (0, 0, 0, 0), 9, (shade(c, 0.18), shade(c, -0.4)))
        cv.rect(28, 32, 40, 14, shade(c, 0.32), 5); cv.ellipse(48, 58, 10, 8, shade(c, -0.3))
    return cv


def make_components():
    for cid, (name, col, sub) in COMPONENTS.items():
        save_asset("Components/" + cid + ".bmp", component_icon(cid, name, col, sub))


def tool_icon(tid, name, kind):
    cv = Canvas(96, 96, (0, 0, 0, 0))
    soft_glow(cv, 48, 50, 42, (120, 170, 220, 38))
    metal = (178, 186, 196, 255); dark = (60, 64, 72, 255); accent = (224, 150, 54, 255)
    if kind == "hand":
        if tid in ("wrench_set", "torque_wrench", "ratchet"):
            cv.line(18, 76, 72, 22, 10, metal); cv.ellipse(76, 18, 13, 13, (0, 0, 0, 0)); cv.ellipse(76, 18, 12, 12, metal)
            cv.rect(16, 68, 16, 16, accent, 4); cv.ellipse(76, 18, 5, 5, (24, 26, 32, 255))
            if tid == "socket_set":
                pass
        elif tid == "socket_set":
            for i in range(3):
                x = 18 + i * 22
                cv.rect(x, 28, 16, 42, (0, 0, 0, 0), 4, (shade(metal, 0.15), shade(dark, 0.15))); cv.ellipse(x + 8, 34, 8, 5, (32, 34, 40, 255))
        elif tid in ("screwdriver", "puller"):
            cv.line(20, 76, 62, 34, 8, metal); cv.ellipse(68, 28, 8, 8, metal); cv.rect(14, 66, 20, 18, accent, 5)
            if tid == "puller":
                cv.line(30, 30, 70, 72, 7, metal); cv.rect(24, 22, 18, 12, accent, 3)
        elif tid == "pliers":
            cv.line(24, 76, 48, 28, 8, metal); cv.line(72, 76, 48, 28, 8, metal); cv.ellipse(48, 24, 12, 16, (0, 0, 0, 0)); cv.ellipse(48, 24, 10, 14, metal)
            cv.rect(34, 68, 12, 16, accent, 4); cv.rect(50, 68, 12, 16, accent, 4)
        else:
            cv.line(18, 72, 54, 20, 11, metal); cv.rect(48, 12, 30, 22, (0, 0, 0, 0), 4, (shade(metal, 0.2), shade(dark, 0.16))); cv.rect(14, 66, 20, 16, accent, 4)
    elif kind == "electric":
        cv.rect(20, 42, 50, 24, (0, 0, 0, 0), 8, (shade(metal, 0.15), shade(dark, 0.18)))
        cv.rect(64, 48, 20, 12, accent, 3); cv.line(24, 70, 28, 84, 9, dark); cv.ellipse(48, 54, 10, 10, (40, 44, 52, 255)); cv.ellipse(48, 54, 4, 4, (210, 216, 224, 255))
        if tid == "welder":
            cv.rect(18, 24, 42, 22, (0, 0, 0, 0), 5, (shade(metal, 0.1), dark)); cv.line(60, 42, 82, 68, 5, accent)
    else:
        cv.rect(14, 34, 68, 36, (0, 0, 0, 0), 8, (shade(metal, 0.12), shade(dark, 0.12)))
        cv.ellipse(34, 52, 13, 13, (38, 42, 50, 255)); cv.ellipse(64, 52, 13, 13, (38, 42, 50, 255)); cv.ellipse(34, 52, 7, 7, metal); cv.ellipse(64, 52, 7, 7, metal)
        cv.rect(26, 24, 44, 12, (0, 0, 0, 0), 4, (accent, shade(accent, -0.3)))
        if tid in ("obd_scanner", "multimeter", "battery_tester", "pressure_gauge", "compression_tester", "thermometer", "coolant_tester"):
            cv.rect(24, 20, 48, 54, (0, 0, 0, 0), 8, ((34, 42, 54, 255), (16, 22, 30, 255)))
            cv.rect(31, 28, 34, 22, (84, 162, 146, 255), 3); cv.rect(35, 34, 26, 3, (200, 255, 238, 255), 1)
            cv.ellipse(34, 62, 5, 5, (226, 116, 68, 255)); cv.ellipse(48, 62, 5, 5, (126, 190, 116, 255)); cv.ellipse(62, 62, 5, 5, (108, 168, 232, 255))
    return cv


def make_tools():
    for tid, (name, kind) in TOOLS.items():
        save_asset("Tools/" + tid + ".bmp", tool_icon(tid, name, kind))


def make_character(idx):
    palettes = [("#f0c6a0", "#5c3b2a", "#3f6f9c"), ("#d6a278", "#2c2420", "#8c3e3a"), ("#f2d0b0", "#a86c3c", "#48684a"),
                ("#9c6b4c", "#241a18", "#744a8c"), ("#e8b890", "#7a5038", "#b07a30"), ("#c8946c", "#2e2a2a", "#3c7c86")]
    skin, hair, shirt = [hexc(p) for p in palettes[idx % len(palettes)]]
    cv = Canvas(80, 80, (0, 0, 0, 0))
    cv.ellipse(40, 42, 35, 35, (20, 26, 36, 255)); cv.ellipse(40, 42, 32, 32, (36, 48, 64, 255))
    cv.ellipse(40, 38, 14, 15, skin); cv.ellipse(40, 25, 16, 9, hair)
    cv.ellipse(46, 37, 2, 2, (28, 24, 24, 255)); cv.ellipse(34, 37, 2, 2, (28, 24, 24, 255))
    cv.line(39, 42, 41, 43, 1.5, shade(skin, -0.35)); cv.rect(24, 53, 32, 22, (0, 0, 0, 0), 8, (shade(shirt, 0.18), shade(shirt, -0.45)))
    cv.rect(18, 58, 10, 22, shade(shirt, 0.08), 4); cv.rect(52, 58, 10, 22, shade(shirt, 0.08), 4)
    return cv


def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)


def s_tone(f0, f1, dur, vol=0.4, shape="sine"):
    n = max(1, int(dur * RATE)); out = []; ph = 0.0
    for i in range(n):
        t = i / max(1, n - 1); f = f0 + (f1 - f0) * t; ph += TAU * f / RATE
        v = math.sin(ph) if shape == "sine" else (1.0 if math.sin(ph) >= 0 else -1.0) if shape == "square" else 2.0 * ((ph / TAU) % 1.0) - 1.0
        out.append(v * (1 - t) ** 0.6 * min(1, t * 25) * vol)
    return out


def s_noise(dur, vol=0.25, seed=1):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * 0.4 + last * 0.6
        out.append(last * math.sin(math.pi * i / max(1, n - 1)) * vol)
    return out


def s_mix(*tracks):
    n = max(len(t) for t in tracks); out = [0.0] * n
    for t in tracks:
        for i, v in enumerate(t): out[i] += v
    p = max(1.0, max(abs(v) for v in out) * 1.05)
    return [v / p for v in out]


def s_seq(*tracks):
    out = []
    for t in tracks: out.extend(t)
    return out


def make_audio():
    wav_write("Audio/sfx_click.wav", s_tone(620, 780, 0.05, 0.3, "square"))
    wav_write("Audio/sfx_confirm.wav", s_seq(s_tone(520, 660, 0.07, 0.3, "sine"), s_tone(780, 990, 0.12, 0.32, "sine")))
    wav_write("Audio/sfx_error.wav", s_tone(220, 130, 0.18, 0.36, "saw"))
    wav_write("Audio/sfx_ratchet.wav", s_noise(0.16, 0.3, 11))
    wav_write("Audio/sfx_impact.wav", s_mix(s_tone(150, 70, 0.15, 0.45, "square"), s_noise(0.12, 0.25, 12)))
    wav_write("Audio/sfx_scan.wav", s_seq(s_tone(880, 880, 0.05, 0.25, "sine"), s_tone(1320, 1320, 0.1, 0.24, "sine")))
    wav_write("Audio/sfx_repair.wav", s_mix(s_noise(0.3, 0.22, 13), s_tone(320, 620, 0.26, 0.2, "triangle")))
    wav_write("Audio/sfx_cash.wav", s_seq(s_tone(1040, 1320, 0.06, 0.26, "triangle"), s_tone(1560, 1560, 0.12, 0.25, "triangle")))
    wav_write("Audio/sfx_car_start.wav", s_mix(s_tone(64, 116, 0.5, 0.42, "saw"), s_noise(0.48, 0.2, 14)))
    wav_write("Audio/sfx_lift.wav", s_tone(98, 174, 0.35, 0.3, "saw"))
    wav_write("Audio/sfx_drain.wav", s_noise(0.4, 0.22, 15))
    wav_write("Audio/sfx_spray.wav", s_noise(0.45, 0.26, 16))
    # Looping ambience and engine beds (4 seconds).
    amb = []; eng = []
    n = int(4.0 * RATE)
    for i in range(n):
        t = i / RATE; p = t / 4.0; edge = min(1, p * 35, (1 - p) * 35)
        amb.append((0.045 * math.sin(TAU * 55 * t) + 0.02 * math.sin(TAU * 110 * t) + 0.015 * math.sin(TAU * 3 * t)) * edge)
        eng.append((0.18 * math.sin(TAU * 42 * t) + 0.08 * math.sin(TAU * 84 * t) + 0.035 * math.sin(TAU * 126 * t + 0.4)) * edge)
    wav_write("Audio/ambience_workshop.wav", amb)
    wav_write("Audio/engine_loop.wav", eng)


def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_workshop_bg(); make_vehicles(); make_components(); make_tools()
    for i in range(8):
        save_asset("Characters/portrait_" + str(i) + ".bmp", make_character(i))
    make_audio()
    print("Generated MECHANIC EMPIRE assets in", ASSETS)


if __name__ == "__main__":
    main()
