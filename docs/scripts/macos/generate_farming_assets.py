#!/usr/bin/env python3
"""Generate original Farming Simulator 2D art, crops, animals, vehicles, buildings and audio."""
from __future__ import annotations
import math, os, random, struct, sys, wave
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, clamp, mix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Farming_Simulator", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

_orig_blend = Canvas.blend
def _blend_rgba(self, x, y, c, cov=1.0):
    if len(c) == 3:
        c = (c[0], c[1], c[2], 255)
    _orig_blend(self, x, y, c, cov)
Canvas.blend = _blend_rgba

def save(rel, cv):
    p = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(p), exist_ok=True); cv.save(p)

def bl(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))

def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        a = (1 - rr / max(1, r)) ** 2; cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * a * 0.2)))

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 30, ((38, 74, 44, 255), (12, 28, 18, 255)))
    glow(cv, 128, 128, 116, (130, 220, 110, 150))
    # sun
    cv.ellipse(188, 68, 30, 30, (255, 214, 92, 255)); cv.ellipse(178, 60, 10, 8, (255, 246, 200, 180))
    # fields
    for i in range(5):
        y = 150 + i * 16
        cv.rect(24, y, 208, 13, (int(84 + i * 8), int(148 - i * 6), 62, 255), 2)
        for k in range(22): cv.line(28 + k * 10, y + 1, 28 + k * 10, y + 12, 1.5, (44, 102, 44, 150))
    # wheat stalks
    for k in range(5):
        x = 44 + k * 14
        cv.line(x, 212, x + (k % 2) * 3, 132, 3, (210, 172, 66, 255))
        for j in range(5): cv.ellipse(x + 3, 140 + j * 11, 4, 6, (246, 206, 96, 255))
    # barn
    cv.rect(108, 120, 86, 82, (168, 54, 46, 255), 4); cv.line(108, 120, 151, 82, 9, (192, 70, 58, 255)); cv.line(194, 120, 151, 82, 9, (192, 70, 58, 255))
    cv.rect(128, 158, 46, 44, (112, 38, 34, 255)); cv.line(128, 158, 174, 202, 4, (224, 210, 188, 255)); cv.line(174, 158, 128, 202, 4, (224, 210, 188, 255))
    cv.rect(36, 212, 184, 12, (0, 0, 0, 0), 5, ((250, 204, 92, 255), (188, 116, 44, 255)))
    save("app.bmp", cv)

def make_backgrounds():
    for name, sky1, sky2, field, accent, seed in [
        ("bg_menu", (94, 162, 214), (226, 224, 168), (106, 158, 74), (255, 210, 96), 11),
        ("bg_farm_spring", (120, 184, 226), (218, 232, 186), (110, 170, 82), (255, 214, 112), 12),
        ("bg_farm_summer", (74, 152, 218), (244, 226, 162), (136, 174, 66), (255, 196, 74), 13),
        ("bg_farm_autumn", (148, 136, 104), (232, 184, 118), (176, 142, 64), (226, 108, 54), 14),
        ("bg_farm_winter", (152, 184, 212), (228, 240, 248), (202, 216, 224), (188, 228, 250), 15)]:
        cv = Canvas(640, 360, (0, 0, 0, 0))
        cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, (sky1 + (255,), sky2 + (255,)))
        rng = random.Random(seed)
        glow(cv, 530, 80, 120, accent + (110,))
        cv.ellipse(530, 80, 34, 34, accent + (255,))
        for i in range(3):
            x = rng.randint(40, 540); y = rng.randint(40, 130)
            for k in range(4): cv.ellipse(x + k * 26, y + (k % 2) * 5, 28, 15, (250, 250, 250, 170))
        # hills
        for layer in range(2):
            base = 210 + layer * 28
            pts = [0, base]
            x = 0
            while x < 640:
                x += rng.randint(50, 110); pts += [x, base - rng.randint(20, 70)]
            pts += [640, 360, 0, 360]
            col = tuple(int(c * (0.58 + layer * 0.16)) for c in field) + (255,)
            for i in range(0, len(pts) - 2, 2):
                x0, y0 = pts[i], pts[i + 1]; x1, y1 = pts[i + 2], pts[i + 3]
                for xx in range(int(x0), min(640, int(x1))):
                    t = (xx - x0) / max(1, x1 - x0); yy = int(y0 + (y1 - y0) * t); cv.rect(xx, yy, 1, 360 - yy, col)
        cv.rect(0, 270, 640, 90, (0, 0, 0, 0), 0, (field + (255,), tuple(int(c * 0.6) for c in field) + (255,)))
        for k in range(18):
            cv.line(10 + k * 38, 275, 10 + k * 38 + 26, 360, 2, tuple(int(c * 0.72) for c in field) + (255,))
        # barn and silo
        cv.rect(90, 238, 76, 52, (160, 58, 48, 255)); cv.line(90, 238, 128, 212, 6, (184, 72, 60, 255)); cv.line(166, 238, 128, 212, 6, (184, 72, 60, 255))
        cv.rect(114, 258, 28, 32, (100, 40, 36, 255))
        cv.rect(180, 208, 30, 82, (188, 194, 200, 255)); cv.ellipse(195, 208, 15, 8, (220, 224, 228, 255)); cv.rect(180, 222, 30, 4, (128, 136, 144, 255))
        cv.rect(0, 340, 640, 20, (0, 0, 0, 0), 0, ((86, 78, 64, 255), (48, 44, 38, 255)))
        save("Backgrounds/" + name + ".bmp", cv)

def make_tiles():
    specs = {"grass": ((102, 158, 74), (68, 118, 52), (154, 202, 104)), "soil": ((128, 96, 64), (86, 62, 40), (168, 128, 86)),
             "plowed": ((104, 72, 46), (62, 42, 26), (148, 104, 66)), "water": ((64, 142, 190), (30, 86, 128), (152, 214, 244)),
             "road": ((92, 94, 98), (58, 60, 64), (150, 152, 156)), "forest": ((44, 96, 54), (24, 62, 34), (82, 142, 78)),
             "hill": ((116, 136, 90), (74, 94, 60), (162, 178, 120)), "concrete": ((150, 154, 158), (100, 104, 108), (202, 206, 210))}
    for key, (base, dark, light) in specs.items():
        cv = Canvas(32, 32, (0, 0, 0, 0)); cv.rect(0, 0, 32, 32, base + (255,)); rng = random.Random(key)
        if key == "grass":
            for _ in range(20): cv.line(rng.randint(0, 31), rng.randint(4, 31), rng.randint(0, 31), rng.randint(0, 27), 1, light + (140,))
        elif key in ("soil", "plowed"):
            for y in range(4, 32, 8): cv.line(0, y, 31, y + rng.randint(-1, 1), 2, dark + (170,))
            if key == "plowed":
                for x in range(3, 32, 7): cv.line(x, 2, x, 30, 2, dark + (130,))
        elif key == "water":
            for k in range(4): cv.line(2 + rng.randint(0, 8), 6 + k * 7, 22 + rng.randint(0, 6), 6 + k * 7, 2, light + (150,))
        elif key == "road":
            cv.rect(14, 6, 4, 12, light + (190,)); cv.rect(0, 0, 32, 2, dark + (170,))
        elif key == "forest":
            for k in range(3): cv.ellipse(8 + k * 8, 12 + (k % 2) * 8, 8, 9, dark + (170,)); cv.ellipse(7 + k * 8, 10 + (k % 2) * 8, 4, 4, light + (120,))
        elif key == "hill":
            for k in range(3): cv.ellipse(6 + k * 10, 21, 10, 8, dark + (120,))
        elif key == "concrete":
            cv.line(0, 16, 31, 16, 1, dark + (150,)); cv.line(16, 0, 16, 31, 1, dark + (150,))
        save("Tiles/" + key + ".bmp", cv)

CROPS = {
    "wheat": ((214, 182, 84), (150, 124, 52)), "barley": ((198, 170, 92), (140, 118, 58)), "corn": ((206, 190, 68), (108, 156, 62)),
    "sunflower": ((250, 204, 62), (126, 102, 50)), "soybean": ((138, 176, 86), (84, 124, 54)), "potato": ((154, 120, 78), (94, 146, 72)),
    "sugar_beet": ((190, 94, 112), (96, 148, 72)), "rice": ((146, 176, 84), (82, 130, 58)), "cotton": ((236, 234, 220), (104, 142, 82)),
    "oats": ((196, 176, 104), (116, 140, 70)), "tomato": ((224, 74, 58), (82, 140, 62)), "lettuce": ((124, 192, 88), (78, 146, 62)),
    "carrot": ((232, 132, 46), (88, 154, 72)), "strawberry": ((224, 62, 72), (72, 142, 66)), "grape": ((126, 76, 158), (76, 132, 62))
}
def make_crops():
    for key, (fruit, leaf) in CROPS.items():
        for stage in range(5):
            cv = Canvas(32, 32, (0, 0, 0, 0))
            if stage == 0:
                for k in range(4): cv.ellipse(8 + k * 5, 28, 2, 1.5, (92, 68, 42, 255))
            elif stage == 1:
                for k in range(3):
                    x = 9 + k * 6; cv.line(x, 29, x + 2, 21, 2, leaf + (255,)); cv.ellipse(x + 3, 20, 3, 2, leaf + (255,))
            elif stage == 2:
                for k in range(3):
                    x = 8 + k * 7; cv.line(x, 29, x + 1, 15, 3, leaf + (255,)); cv.ellipse(x + 4, 17, 4, 2.5, leaf + (255,))
            elif stage == 3:
                for k in range(4):
                    x = 6 + k * 6; cv.line(x, 29, x + (k % 2) * 3, 8, 3, leaf + (255,)); cv.ellipse(x + 2, 14 + k * 2, 4, 3, leaf + (255,))
                cv.ellipse(16, 16, 6, 4, bl(leaf, fruit, 0.35) + (220,))
            else:
                for k in range(5):
                    x = 4 + k * 5; cv.line(x, 29, x + (k % 2) * 3, 5, 3, leaf + (255,))
                    cv.ellipse(x + 2, 7 + (k % 3) * 5, 4, 6, fruit + (255,))
                cv.ellipse(16, 12, 8, 5, fruit + (180,))
            # shadow base
            cv.ellipse(16, 30, 10, 2, (0, 0, 0, 55))
            save(f"Crops/{key}_{stage}.bmp", cv)

def make_animals():
    specs = {"cow": ((238, 236, 226), (42, 42, 44), 1.0), "sheep": ((236, 232, 220), (78, 68, 64), 0.8), "pig": ((240, 166, 168), (168, 96, 104), 0.8),
             "chicken": ((244, 240, 228), (214, 120, 60), 0.55), "goat": ((214, 208, 196), (122, 108, 92), 0.78), "horse": ((156, 110, 70), (76, 50, 32), 1.1)}
    for key, (body, dark, scale) in specs.items():
        for frame in (0, 1):
            cv = Canvas(44, 34, (0, 0, 0, 0)); cv.ellipse(22, 30, 15, 3, (0, 0, 0, 70))
            bw, bh = int(26 * scale), int(15 * scale); y = 8 + (0 if frame == 0 else 1)
            cv.ellipse(21, y + bh * 0.5, bw * 0.55, bh * 0.55, body + (255,), )
            # head
            hx = 34 if key != "chicken" else 33; hy = y + 3
            cv.ellipse(hx, hy + 2, 6 * scale + 1, 5 * scale + 1, body + (255,))
            cv.ellipse(hx + 4 * scale, hy + 3, 2, 2, dark + (255,))
            if key in ("cow", "sheep"): cv.rect(hx - 3, hy, 5, 4, dark + (210,), 1)
            if key == "pig": cv.ellipse(hx + 5, hy + 4, 3, 2, (220, 126, 134, 255))
            if key == "chicken": cv.ellipse(hx, hy - 4, 3, 2, (220, 64, 52, 255)); cv.ellipse(hx + 4, hy + 4, 2, 1.5, (234, 170, 62, 255))
            if key in ("goat", "horse"): cv.line(hx - 1, hy - 3, hx - 2, hy - 8, 2, dark + (255,)); cv.line(hx + 2, hy - 3, hx + 3, hy - 8, 2, dark + (255,))
            if key == "cow": cv.ellipse(14, y + 7, 5, 4, dark + (180,)); cv.rect(hx - 4, hy - 4, 2, 5, dark + (255,)); cv.rect(hx + 2, hy - 4, 2, 5, dark + (255,))
            # legs
            for k in range(4): cv.rect(10 + k * 6 + (1 if frame and k % 2 else 0), y + bh - 1, 3, 9, dark + (255,), 1)
            if key == "chicken": cv.ellipse(12, y + bh, 8, 4, body + (255,))
            save(f"Animals/{key}_{frame}.bmp", cv)

def make_vehicles():
    specs = {"tractor_compact": ((188, 56, 48), (62, 66, 72), 0.75), "tractor_utility": ((72, 122, 178), (52, 56, 62), 0.85),
             "tractor_medium": ((64, 146, 82), (48, 52, 58), 0.95), "tractor_heavy": ((206, 142, 42), (44, 48, 54), 1.05),
             "tractor_articulated": ((116, 84, 168), (38, 42, 48), 1.18), "harvester_grain": ((220, 190, 62), (66, 68, 72), 1.2),
             "harvester_corn": ((188, 108, 46), (62, 62, 66), 1.2), "harvester_potato": ((154, 106, 70), (58, 60, 64), 1.15),
             "harvester_beet": ((176, 68, 98), (58, 60, 64), 1.15), "harvester_cotton": ((226, 230, 234), (72, 76, 82), 1.2),
             "truck": ((70, 108, 154), (48, 52, 58), 1.1), "trailer": ((146, 112, 72), (74, 76, 80), 0.95)}
    for key, (body, dark, scale) in specs.items():
        cv = Canvas(72, 44, (0, 0, 0, 0)); cv.ellipse(36, 38, 30, 4, (0, 0, 0, 70))
        l = int(54 * scale); h = int(18 * scale); x = 36 - l // 2; y = 10 + (18 - h) // 2
        cv.rect(x, y, l, h, body + (255,), 4)
        if key.startswith("harvester"):
            cv.rect(x - 8, y - 2, 12, h + 4, (210, 214, 220, 255), 2)
            for k in range(4): cv.line(x - 14 + k * 3, y + 2, x - 14 + k * 3, y + h - 2, 2, (120, 126, 134, 255))
            cv.rect(x + l - 26, y - 4, 20, 8, (70, 76, 84, 255), 2)
        elif key == "trailer":
            cv.rect(x + 4, y + 3, l - 8, h - 6, (108, 80, 52, 255), 2)
            for k in range(4): cv.line(x + 8 + k * (l - 16) // 3, y + 4, x + 8 + k * (l - 16) // 3, y + h - 4, 1, (78, 56, 34, 180))
        elif key == "truck":
            cv.rect(x + l - 20, y - 6, 18, h + 6, (210, 216, 222, 255), 2); cv.rect(x + l - 17, y - 2, 11, h - 4, (122, 184, 218, 255), 2)
        else:
            cv.rect(x + l // 2 - 5, y - 9, 16, 12, (196, 204, 210, 255), 2); cv.rect(x + l // 2 - 2, y - 7, 8, 7, (108, 164, 198, 255), 1)
        wheelR = 8 if key.startswith("tractor") or key.startswith("harvester") else 7
        for wx in (x + 10, x + l - 12):
            cv.ellipse(wx, y + h, wheelR, wheelR, (28, 30, 34, 255)); cv.ellipse(wx, y + h, wheelR * 0.45, wheelR * 0.45, (178, 180, 184, 255))
        cv.rect(x + 2, y + 2, l - 4, 3, (255, 255, 255, 70), 1)
        save(f"Vehicles/{key}.bmp", cv)
    impls = ["plow", "cultivator", "subsoiler", "leveler", "seed_drill", "planter", "sprayer", "spreader", "trailer", "tanker", "baler", "mower", "rake", "tedder", "forage", "shredder", "loader", "excavator", "telehandler"]
    for key in impls:
        cv = Canvas(56, 30, (0, 0, 0, 0)); cv.ellipse(28, 25, 22, 3, (0, 0, 0, 65))
        col = (176, 78, 58, 255) if key in ("plow", "cultivator", "subsoiler") else (86, 142, 86, 255) if key in ("seed_drill", "planter", "sprayer", "spreader", "tanker") else (150, 128, 92, 255)
        cv.rect(12, 10, 32, 12, col, 3); cv.rect(6, 14, 10, 4, (86, 92, 98, 255), 1)
        if key in ("plow", "cultivator", "subsoiler"): cv.line(12, 8, 40, 8, 3, (122, 128, 136, 255)); cv.line(18, 6, 18, 16, 2, (208, 212, 218, 255)); cv.line(30, 6, 30, 16, 2, (208, 212, 218, 255))
        elif key in ("seed_drill", "planter"): cv.rect(16, 5, 22, 6, (74, 108, 160, 255), 1)
        elif key in ("sprayer", "tanker"): cv.rect(15, 5, 24, 8, (196, 206, 214, 255), 2)
        elif key == "spreader": cv.rect(18, 4, 18, 8, (132, 164, 78, 255), 2)
        elif key in ("baler", "mower", "rake", "tedder"): cv.ellipse(28, 14, 9, 7, (204, 178, 84, 255)); cv.ellipse(28, 14, 4, 3, (112, 96, 48, 255))
        else: cv.rect(34, 4, 12, 10, (58, 68, 82, 255), 2); cv.line(44, 6, 52, 0, 3, (226, 182, 72, 255))
        for wx in (18, 38): cv.ellipse(wx, 23, 4, 4, (40, 42, 46, 255))
        save(f"Implements/{key}.bmp", cv)

def make_buildings():
    defs = [("farmhouse", (228, 210, 176), (148, 64, 52)), ("garage", (182, 190, 198), (76, 86, 98)), ("barn", (166, 56, 48), (120, 40, 36)),
            ("silo", (196, 202, 208), (132, 140, 148)), ("stable", (154, 104, 64), (96, 62, 38)), ("coop", (206, 158, 96), (146, 108, 62)),
            ("pigsty", (164, 122, 98), (102, 74, 58)), ("sheepfold", (188, 172, 142), (124, 108, 86)), ("workshop", (126, 140, 154), (70, 82, 96)),
            ("mill", (206, 188, 154), (116, 88, 58)), ("bakery", (214, 174, 126), (146, 88, 52)), ("dairy", (210, 222, 232), (112, 146, 178)),
            ("creamery", (232, 218, 160), (146, 126, 68)), ("feed_factory", (156, 164, 122), (86, 96, 64)), ("oil_plant", (180, 164, 96), (104, 92, 48)),
            ("packaging", (174, 190, 206), (88, 104, 124)), ("winery", (144, 78, 96), (86, 42, 58)), ("sawmill", (152, 118, 82), (96, 70, 46)),
            ("warehouse", (142, 156, 170), (78, 90, 104)), ("fuel_tank", (196, 82, 70), (120, 46, 42)), ("water_tank", (92, 154, 204), (48, 92, 136)),
            ("market", (224, 196, 132), (148, 104, 58))]
    for key, wall, roof in defs:
        cv = Canvas(72, 60, (0, 0, 0, 0)); cv.ellipse(36, 55, 30, 5, (0, 0, 0, 70))
        if key in ("silo", "fuel_tank", "water_tank"):
            cv.rect(22, 12, 28, 42, wall, 6); cv.ellipse(36, 12, 14, 7, bl(wall, (255, 255, 255), 0.35) + (255,))
            for y in (24, 38): cv.rect(22, y, 28, 3, roof, 1)
            if key == "silo": cv.rect(34, 34, 4, 20, roof, 1)
        else:
            cv.rect(12, 28, 48, 28, wall, 3)
            cv.line(8, 28, 36, 10, 7, roof); cv.line(64, 28, 36, 10, 7, roof)
            cv.rect(30, 38, 12, 18, roof, 2); cv.rect(17, 34, 8, 8, (136, 194, 222, 255), 1); cv.rect(47, 34, 8, 8, (136, 194, 222, 255), 1)
            if key == "barn": cv.line(30, 38, 42, 56, 2, (232, 220, 196, 255)); cv.line(42, 38, 30, 56, 2, (232, 220, 196, 255))
            if key == "mill":
                cv.line(36, 14, 36, 28, 3, roof); cv.line(36, 20, 54, 12, 2, (232, 226, 206, 255)); cv.line(36, 20, 18, 12, 2, (232, 226, 206, 255))
                cv.line(36, 20, 54, 28, 2, (232, 226, 206, 255)); cv.line(36, 20, 18, 28, 2, (232, 226, 206, 255))
            if key in ("feed_factory", "oil_plant", "packaging", "warehouse", "dairy", "creamery", "winery", "sawmill", "workshop"):
                cv.rect(46, 8, 8, 22, roof, 2); cv.rect(16, 10, 7, 20, roof, 2)
        save(f"Buildings/{key}.bmp", cv)

def make_props():
    defs = {"tree": ((46, 104, 58), (94, 58, 36), 1.0), "rock": ((132, 136, 142), (86, 90, 96), 1.0), "fence": ((158, 122, 78), (106, 78, 48), 0.8),
            "well": ((150, 156, 166), (112, 76, 54), 0.9), "scarecrow": ((212, 170, 92), (118, 84, 54), 0.9)}
    for key, (c1, c2, s) in defs.items():
        cv = Canvas(48, 56, (0, 0, 0, 0)); cv.ellipse(24, 51, 18, 4, (0, 0, 0, 60))
        if key == "tree":
            cv.rect(21, 28, 7, 23, c2, 2); cv.ellipse(24, 22, 18, 16, c1); cv.ellipse(16, 26, 12, 11, bl(c1, (100, 180, 90), 0.3) + (255,)); cv.ellipse(32, 18, 11, 10, bl(c1, (20, 80, 40), 0.3) + (255,))
        elif key == "rock":
            cv.ellipse(24, 38, 18, 13, c1); cv.ellipse(18, 32, 10, 8, (178, 182, 188, 255)); cv.ellipse(30, 44, 9, 5, c2)
        elif key == "fence":
            for k in range(3): cv.rect(8 + k * 14, 24, 5, 28, c2, 1)
            cv.rect(4, 30, 40, 4, c1); cv.rect(4, 40, 40, 4, c1)
        elif key == "well":
            cv.ellipse(24, 48, 16, 5, c2); cv.rect(14, 30, 20, 18, c1, 2); cv.ellipse(24, 30, 10, 4, (62, 116, 156, 255)); cv.rect(12, 10, 4, 22, c2); cv.rect(32, 10, 4, 22, c2); cv.line(9, 12, 24, 5, 3, (142, 72, 58, 255)); cv.line(39, 12, 24, 5, 3, (142, 72, 58, 255))
        else:
            cv.line(24, 20, 24, 50, 4, c2); cv.rect(8, 22, 32, 5, c2); cv.rect(15, 12, 18, 15, c1, 3); cv.ellipse(24, 8, 9, 8, (226, 190, 120, 255)); cv.ellipse(21, 7, 2, 2, (40, 34, 28, 255)); cv.ellipse(27, 7, 2, 2, (40, 34, 28, 255))
        save(f"Props/{key}.bmp", cv)
    for name, w, h in (("spark", 12, 12), ("dot", 8, 8), ("rain", 6, 18)):
        cv = Canvas(w, h, (0, 0, 0, 0))
        if name == "spark":
            for y in range(h):
                for x in range(w):
                    d = math.hypot(x + 0.5 - w / 2, y + 0.5 - h / 2) / (w / 2)
                    if d < 1: cv.blend(x, y, (255, 255, 255, 255), (1 - d) ** 1.8)
        elif name == "dot": cv.ellipse(4, 4, 3.5, 3.5, (255, 255, 255, 255))
        else: cv.line(1, 1, 5, 16, 2, (210, 234, 250, 220))
        save(f"Props/{name}.bmp", cv)

def wav_write(rel, values):
    p = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(p), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
    with wave.open(p, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)

def tone(f0, f1, dur, vol=0.3, kind="sine", attack=0.008):
    n = max(1, int(dur * RATE)); out = []; ph = 0.0
    for i in range(n):
        t = i / max(1, n - 1); f = f0 + (f1 - f0) * t; ph += TAU * f / RATE
        if kind == "sine": v = math.sin(ph)
        elif kind == "square": v = 1.0 if math.sin(ph) >= 0 else -1.0
        elif kind == "tri": v = 2.0 * abs(2.0 * ((ph / TAU) % 1.0) - 1.0) - 1.0
        else: v = 2.0 * ((ph / TAU) % 1.0) - 1.0
        env = min(1.0, t / max(0.001, attack)) * (1.0 - t) ** 0.7
        out.append(v * env * vol)
    return out

def noise(dur, vol=0.22, seed=1, decay=0.7):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * (1 - decay) + last * decay
        out.append(last * math.sin(math.pi * i / max(1, n - 1)) * vol)
    return out

def mix_tracks(*tracks):
    n = max(len(t) for t in tracks); out = [0.0] * n
    for tr in tracks:
        for i, v in enumerate(tr): out[i] += v
    return [max(-1.0, min(1.0, v)) for v in out]

def seq(*parts):
    out = []
    for p in parts: out.extend(p)
    return out

def make_audio():
    wav_write("Audio/ui_button.wav", tone(620, 860, 0.05, 0.22, "sine"))
    wav_write("Audio/error.wav", tone(240, 150, 0.2, 0.26, "square"))
    wav_write("Audio/pickup.wav", seq(tone(540, 540, 0.06, 0.2, "sine"), tone(760, 760, 0.1, 0.22, "sine")))
    wav_write("Audio/coin.wav", seq(tone(880, 880, 0.06, 0.2, "square"), tone(1180, 1180, 0.12, 0.22, "sine")))
    wav_write("Audio/build.wav", seq(tone(200, 150, 0.1, 0.28, "tri"), noise(0.08, 0.18, 2), tone(220, 160, 0.1, 0.26, "tri")))
    wav_write("Audio/sell.wav", seq(tone(660, 660, 0.07, 0.2, "sine"), tone(880, 880, 0.07, 0.2, "sine"), tone(1100, 1100, 0.16, 0.22, "sine")))
    wav_write("Audio/win.wav", seq(tone(523, 523, 0.12, 0.22, "square"), tone(659, 659, 0.12, 0.22, "square"), tone(784, 784, 0.12, 0.22, "square"), tone(1046, 1046, 0.35, 0.26, "sine")))
    wav_write("Audio/lose.wav", seq(tone(392, 392, 0.16, 0.24, "tri"), tone(311, 311, 0.18, 0.24, "tri"), tone(196, 120, 0.55, 0.28, "tri")))
    wav_write("Audio/engine_idle.wav", tone(58, 70, 0.6, 0.22, "saw", 0.05))
    wav_write("Audio/engine_work.wav", mix_tracks(tone(82, 104, 0.5, 0.22, "saw", 0.05), noise(0.4, 0.08, 4, 0.8)))
    wav_write("Audio/engine_harvester.wav", mix_tracks(tone(96, 118, 0.5, 0.24, "square", 0.05), noise(0.4, 0.1, 5, 0.75)))
    wav_write("Audio/engine_truck.wav", tone(70, 88, 0.55, 0.22, "saw", 0.06))
    wav_write("Audio/work_plow.wav", mix_tracks(noise(0.18, 0.26, 6, 0.5), tone(150, 100, 0.18, 0.16, "tri")))
    wav_write("Audio/work_seed.wav", noise(0.15, 0.16, 7, 0.8))
    wav_write("Audio/work_harvest.wav", seq(noise(0.12, 0.22, 8, 0.5), tone(180, 140, 0.12, 0.18, "tri")))
    wav_write("Audio/work_spray.wav", noise(0.25, 0.14, 9, 0.88))
    wav_write("Audio/animal_cow.wav", tone(128, 96, 0.5, 0.26, "saw", 0.06))
    wav_write("Audio/animal_chicken.wav", seq(tone(720, 880, 0.08, 0.22, "square"), tone(620, 780, 0.08, 0.2, "square")))
    wav_write("Audio/rain.wav", noise(0.5, 0.2, 10, 0.86))
    wav_write("Audio/wind.wav", noise(0.6, 0.16, 11, 0.9))
    wav_write("Audio/thunder.wav", mix_tracks(noise(0.45, 0.34, 12, 0.55), tone(90, 40, 0.4, 0.24, "saw")))
    def music(name, bpm, bass, chords, melody, kind):
        beat = 60.0 / bpm; total = int(8 * beat * RATE); out = [0.0] * total
        for ci, chord in enumerate(chords):
            start = int(ci * 2 * beat * RATE)
            for note in chord:
                tr = tone(note, note, 2 * beat, 0.03, "sine", 0.3)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v
            for bi in range(2):
                btr = tone(bass[ci], bass[ci], beat, 0.09, "tri", 0.02)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(btr):
                    if st + i < total: out[st + i] += v
            for mi, note in enumerate(melody[ci]):
                st = start + int(mi * 0.5 * beat * RATE)
                mtr = tone(note, note, 0.5 * beat, 0.045, kind, 0.02)
                for i, v in enumerate(mtr):
                    if st + i < total: out[st + i] += v
        wav_write("Audio/" + name, out)
    music("music_menu.wav", 82, [98.0, 110.0, 130.8, 98.0], [[146.8, 185.0, 220.0], [164.8, 196.0, 246.9], [196.0, 246.9, 293.7], [146.8, 185.0, 220.0]], [[293.7, 329.6, 392, 329.6], [329.6, 392, 440, 392], [392, 440, 493.9, 440], [329.6, 293.7, 246.9, 293.7]], "sine")
    music("music_farm.wav", 92, [65.4, 73.4, 87.3, 65.4], [[130.8, 164.8, 196.0], [146.8, 174.6, 220.0], [174.6, 220.0, 261.6], [130.8, 164.8, 196.0]], [[392, 440, 523, 440], [440, 523, 587, 523], [523, 587, 659, 587], [494, 440, 392, 440]], "tri")
    music("music_winter.wav", 72, [73.4, 65.4, 55.0, 73.4], [[146.8, 185.0, 220.0], [130.8, 164.8, 196.0], [110.0, 138.6, 164.8], [146.8, 185.0, 220.0]], [[587, 523, 440, 523], [493.9, 440, 392, 440], [329.6, 392, 440, 392], [523, 587, 493.9, 440]], "sine")
    music("music_market.wav", 108, [87.3, 98.0, 110.0, 98.0], [[174.6, 220.0, 261.6], [196.0, 246.9, 293.7], [220.0, 277.2, 329.6], [196.0, 246.9, 293.7]], [[523, 587, 659, 587], [587, 659, 784, 659], [659, 784, 880, 784], [587, 523, 493.9, 523]], "square")

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_tiles(); make_crops(); make_animals(); make_vehicles(); make_buildings(); make_props(); make_audio()
    count = sum(len(f) for _, _, f in os.walk(ASSETS)); print("Farming assets generated:", count)
if __name__ == "__main__":
    main()
