#!/usr/bin/env python3
"""Generate original Spherical art, backgrounds, textures and synthesized audio."""
from __future__ import annotations
import math, os, random, struct, sys, wave
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, clamp, mix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Spherical", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

def save(rel, cv):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cv.save(path)

def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.2)))

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 32, ((18, 28, 46, 255), (5, 8, 16, 255)))
    glow(cv, 128, 128, 120, (80, 170, 255, 170))
    # orbit rings
    for i, rr in enumerate((105, 88)):
        for k in range(36):
            a0 = k * TAU / 36; a1 = a0 + TAU / 52
            cv.line(128 + math.cos(a0) * rr, 128 + math.sin(a0) * rr * 0.52, 128 + math.cos(a1) * rr, 128 + math.sin(a1) * rr * 0.52, 4, (104, 196, 255, 190) if i == 0 else (255, 186, 84, 170))
    # central shaded sphere
    for r in range(58, 0, -1):
        t = r / 58.0
        col = (int(255 - 96 * t), int(196 - 78 * t), int(92 - 32 * t), 255)
        cv.ellipse(128 - (1 - t) * 10, 128 - (1 - t) * 12, r, r, col)
    cv.ellipse(108, 108, 17, 13, (255, 250, 226, 210))
    cv.ellipse(128, 128, 58, 58, (0, 0, 0, 0))
    # small cube and gear hints
    cv.rect(182, 176, 34, 34, (142, 108, 72, 255), 4); cv.rect(188, 182, 22, 22, (190, 148, 98, 255), 3)
    cv.ellipse(64, 178, 23, 23, (110, 144, 170, 255)); cv.ellipse(64, 178, 10, 10, (28, 40, 56, 255))
    for k in range(8):
        a = k * TAU / 8
        cv.line(64 + math.cos(a) * 20, 178 + math.sin(a) * 20, 64 + math.cos(a) * 28, 178 + math.sin(a) * 28, 7, (154, 190, 214, 255))
    cv.rect(38, 218, 180, 12, (0, 0, 0, 0), 5, ((255, 190, 88, 255), (190, 92, 44, 255)))
    save("app.bmp", cv)

def make_backgrounds():
    specs = [
        ("Backgrounds/bg_menu.bmp", (14, 26, 48), (56, 84, 108), (86, 170, 230), 11),
        ("Backgrounds/bg_valley.bmp", (28, 52, 72), (132, 168, 120), (255, 210, 120), 21),
        ("Backgrounds/bg_industrial.bmp", (28, 26, 34), (86, 70, 56), (244, 136, 64), 31),
        ("Backgrounds/bg_frozen.bmp", (18, 42, 68), (146, 190, 220), (190, 236, 255), 41),
        ("Backgrounds/bg_magnetic.bmp", (22, 16, 42), (70, 52, 116), (190, 120, 255), 51),
        ("Backgrounds/bg_gravity.bmp", (10, 16, 32), (42, 56, 92), (90, 214, 230), 61)
    ]
    for name, top, bottom, accent, seed in specs:
        cv = Canvas(640, 360, (0, 0, 0, 0))
        cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, (top + (255,), bottom + (255,)))
        rng = random.Random(seed)
        glow(cv, 500 if "valley" not in name else 160, 110, 190, accent + (120,))
        # layered parallax mountains / structures
        for layer in range(3):
            base = 250 + layer * 28
            pts = [(0, base)]
            x = 0
            while x < 640:
                x += rng.randint(28, 78)
                pts.append((x, base - rng.randint(20, 110 + layer * 18)))
            pts.append((640, base))
            pts.append((640, 360)); pts.append((0, 360))
            col = tuple(int(c * (0.38 + layer * 0.16)) for c in bottom) + (255,)
            for y in range(0, 360):
                cv.line(0, y, 639, y, 0, (0, 0, 0, 0))
            # simple filled silhouette bands
            for i in range(len(pts) - 1):
                x0, y0 = pts[i]; x1, y1 = pts[i + 1]
                for xx in range(int(x0), min(640, int(x1))):
                    t = (xx - x0) / max(1, x1 - x0)
                    yy = int(y0 + (y1 - y0) * t)
                    cv.rect(xx, yy, 1, 360 - yy, col)
        if "valley" in name:
            for i in range(24):
                x = rng.randint(0, 620); y = rng.randint(110, 260)
                cv.ellipse(x, y, rng.randint(10, 24), rng.randint(6, 14), (28, 86, 52, 130))
            cv.rect(0, 320, 640, 40, (0, 0, 0, 0), 0, ((54, 110, 62, 255), (20, 58, 38, 255)))
        elif "industrial" in name:
            for i in range(10):
                x = 20 + i * 66
                cv.rect(x, 130 + (i % 3) * 28, 36, 200, (24, 26, 34, 255))
                cv.rect(x + 10, 118 + (i % 3) * 28, 12, 30, (70, 62, 54, 255))
                for k in range(4): cv.rect(x + 8, 160 + k * 32, 20, 10, (0, 0, 0, 0), 2, ((86, 72, 58, 200), (34, 30, 28, 200)))
        elif "frozen" in name:
            for i in range(18):
                x = rng.randint(0, 620); h = rng.randint(30, 110)
                cv.rect(x, 340 - h, rng.randint(12, 36), h, (150, 200, 226, 95))
            for i in range(30):
                x = rng.randint(0, 640); y = rng.randint(40, 340); r = rng.randint(1, 3)
                cv.ellipse(x, y, r, r, (230, 246, 255, 150))
        elif "magnetic" in name:
            for i in range(6):
                cv.ellipse(70 + i * 100, 90 + (i % 2) * 60, 34 + i * 3, 34 + i * 3, (0, 0, 0, 0))
                for k in range(28):
                    a = k * TAU / 28
                    cv.line(70 + i * 100 + math.cos(a) * (34 + i * 3), 90 + (i % 2) * 60 + math.sin(a) * (34 + i * 3), 70 + i * 100 + math.cos(a) * (36 + i * 3), 90 + (i % 2) * 60 + math.sin(a) * (36 + i * 3), 2, accent + (150,))
        else:
            for i in range(8):
                cv.ellipse(320 + (i - 4) * 72, 170 + (i % 3) * 22, 30, 30, (0, 0, 0, 0))
                for k in range(30):
                    a = k * TAU / 30
                    cv.line(320 + (i - 4) * 72 + math.cos(a) * (30 + i * 4), 170 + (i % 3) * 22 + math.sin(a) * (30 + i * 4), 320 + (i - 4) * 72 + math.cos(a) * (32 + i * 4), 170 + (i % 3) * 22 + math.sin(a) * (32 + i * 4), 1.5, accent + (110,))
        # ground haze
        cv.rect(0, 310, 640, 50, (0, 0, 0, 0), 0, ((0, 0, 0, 0), (4, 8, 14, 180)))
        save(name, cv)

def make_spheres():
    specs = {
        "normal": ((118, 190, 246), (40, 92, 160), (236, 248, 255), "stripes"),
        "heavy": ((128, 136, 152), (46, 52, 66), (214, 222, 236), "rivets"),
        "bouncy": ((255, 150, 198), (156, 38, 98), (255, 232, 244), "rings"),
        "ice": ((168, 230, 250), (48, 118, 162), (240, 254, 255), "cracks"),
        "magnetic": ((170, 126, 244), (62, 34, 128), (236, 220, 255), "bolts"),
        "fire": ((255, 176, 72), (194, 54, 22), (255, 244, 190), "flames"),
        "energy": ((116, 248, 202), (18, 98, 96), (232, 255, 246), "circuit")
    }
    for key, (light, dark, hi, pattern) in specs.items():
        cv = Canvas(64, 64, (0, 0, 0, 0))
        for y in range(64):
            for x in range(64):
                dx, dy = x + 0.5 - 32, y + 0.5 - 32
                d = math.sqrt(dx * dx + dy * dy)
                if d > 29: continue
                # fake sphere lighting from upper-left
                nx, ny = dx / 29.0, dy / 29.0
                nz = math.sqrt(max(0.0, 1.0 - nx * nx - ny * ny))
                lam = max(0.0, -nx * 0.55 - ny * 0.62 + nz * 0.72)
                sh = 0.30 + 0.78 * lam
                col = tuple(int(clamp(dark[i] + (light[i] - dark[i]) * sh, 0, 255)) for i in range(3)) + (255,)
                # rim
                if d > 26.5: col = tuple(int(clamp(c * 0.72, 0, 255)) for c in col[:3]) + (255,)
                cv.blend(x, y, col, 1.0)
        # material patterns clipped to inner disk
        def put(x, y, c, cov=1.0):
            if (x - 32) ** 2 + (y - 32) ** 2 <= 28.5 ** 2: cv.blend(int(x), int(y), c, cov)
        if pattern == "stripes":
            for k in range(5):
                for x in range(8, 56):
                    y = 12 + k * 10 + int(math.sin(x * 0.22 + k) * 3)
                    for th in range(2):
                        put(x, y + th, hi + (120,), 0.7)
        elif pattern == "rivets":
            for ang in range(0, 360, 45):
                a = math.radians(ang)
                put(32 + math.cos(a) * 19, 32 + math.sin(a) * 19, (64, 70, 84, 230), 0.9)
                put(32 + math.cos(a) * 18, 32 + math.sin(a) * 18, hi + (200,), 0.7)
        elif pattern == "rings":
            for rr in (10, 17, 23):
                for k in range(40):
                    a = k * TAU / 40
                    put(32 + math.cos(a) * rr, 32 + math.sin(a) * rr, hi + (160,), 0.8)
        elif pattern == "cracks":
            rng = random.Random(7)
            for _ in range(7):
                x, y = 32 + rng.randint(-12, 12), 32 + rng.randint(-12, 12)
                for _ in range(5):
                    nx, ny = x + rng.randint(-5, 5), y + rng.randint(-5, 5)
                    for k in range(6): put(x + (nx - x) * k / 5, y + (ny - y) * k / 5, (230, 250, 255, 170), 0.8)
                    x, y = nx, ny
        elif pattern == "bolts":
            for k in range(8):
                a = k * TAU / 8
                put(32 + math.cos(a) * 18, 32 + math.sin(a) * 18, hi + (210,), 0.9)
                put(32 + math.cos(a) * 9, 32 + math.sin(a) * 9, dark + (200,), 0.8)
        elif pattern == "flames":
            for k in range(6):
                a = k * TAU / 6 + 0.3
                for r in range(8, 23, 3): put(32 + math.cos(a + r * 0.1) * r, 32 + math.sin(a + r * 0.1) * r, (255, 226, 120, 160), 0.8)
        elif pattern == "circuit":
            for k in range(6):
                y = 18 + k * 5
                for x in range(10, 54):
                    if k % 2 == 0: put(x, y, hi + (130,), 0.8)
                put(32, y, (230, 255, 246, 220), 0.9)
        # specular highlight
        cv.ellipse(22, 21, 8, 5.5, (255, 255, 255, 165))
        cv.ellipse(19, 18, 3, 2.4, (255, 255, 255, 230))
        save(f"Spheres/ball_{key}.bmp", cv)
    # contact shadow
    cv = Canvas(64, 16, (0, 0, 0, 0))
    for y in range(16):
        for x in range(64):
            dx, dy = (x + 0.5 - 32) / 31.0, (y + 0.5 - 8) / 7.5
            d = dx * dx + dy * dy
            if d < 1:
                cv.blend(x, y, (0, 0, 0, 110), (1 - d) ** 1.4)
    save("Spheres/shadow.bmp", cv)

def make_tiles():
    specs = {
        "stone": ((108, 112, 118), (72, 76, 84), (150, 154, 160)),
        "wood": ((146, 104, 62), (100, 68, 38), (190, 144, 90)),
        "metal": ((104, 118, 132), (64, 74, 88), (160, 176, 190)),
        "ice": ((152, 214, 236), (102, 168, 202), (230, 248, 255)),
        "crystal": ((176, 132, 224), (104, 64, 154), (238, 210, 255)),
        "rubber": ((196, 74, 92), (120, 34, 54), (255, 132, 146)),
        "sand": ((198, 172, 112), (144, 118, 72), (230, 208, 150)),
        "gel": ((88, 206, 164), (36, 128, 104), (182, 255, 226)),
        "adhesive": ((186, 128, 72), (112, 64, 34), (226, 176, 114)),
        "magnetic": ((136, 104, 202), (76, 48, 132), (206, 178, 255)),
        "platform": ((92, 108, 128), (54, 66, 82), (168, 188, 208)),
        "hazard": ((176, 52, 52), (104, 24, 24), (255, 126, 92))
    }
    for key, (base, shade, light) in specs.items():
        cv = Canvas(32, 32, (0, 0, 0, 0))
        cv.rect(0, 0, 32, 32, base + (255,))
        rng = random.Random(key)
        if key in ("stone",):
            for i in range(14):
                x, y = rng.randint(0, 30), rng.randint(0, 30)
                cv.rect(x, y, rng.randint(3, 8), 2, shade + (150,))
        elif key == "wood":
            for y in (5, 13, 21, 28): cv.line(0, y, 31, y + rng.randint(-1, 1), 1.5, shade + (170,))
            cv.rect(14, 0, 2, 32, shade + (100,))
        elif key == "metal":
            cv.rect(0, 0, 32, 3, light + (170,)); cv.rect(0, 29, 32, 3, shade + (170,))
            for x, y in ((4, 4), (27, 4), (4, 27), (27, 27)):
                cv.ellipse(x, y, 1.8, 1.8, light + (230,)); cv.ellipse(x, y, 0.8, 0.8, shade + (255,))
        elif key == "ice":
            for i in range(5):
                x = rng.randint(0, 30); y = rng.randint(0, 30)
                cv.line(x, y, x + rng.randint(-10, 10), y + rng.randint(4, 12), 1.2, light + (150,))
            cv.rect(0, 0, 32, 2, light + (160,))
        elif key == "crystal":
            for i in range(4):
                x = rng.randint(2, 26); y = rng.randint(2, 26)
                cv.line(x, y, x + 7, y + 11, 2, light + (150,))
                cv.line(x, y, x + 11, y - 4, 2, light + (150,))
        elif key == "rubber":
            for rx in (4, 12, 20, 28):
                cv.line(rx, 0, rx, 31, 2, shade + (140,))
            cv.rect(0, 0, 32, 2, light + (170,))
        elif key == "sand":
            for i in range(42): cv.rect(rng.randint(0, 31), rng.randint(0, 31), 1, 1, light + (130,))
        elif key == "gel":
            cv.rect(2, 2, 13, 6, light + (150,), 3); cv.rect(20, 18, 7, 4, light + (110,), 2)
        elif key == "adhesive":
            for y in range(3, 32, 6):
                for x in range(3, 32, 6):
                    cv.ellipse(x, y, 1.8, 1.8, light + (160,))
        elif key == "magnetic":
            for k in range(5):
                cv.line(4 + k * 6, 0, 4 + k * 6, 31, 1.5, light + (110,))
                cv.line(0, 4 + k * 6, 31, 4 + k * 6, 1.5, light + (90,))
        elif key == "platform":
            cv.rect(0, 0, 32, 3, light + (180,)); cv.rect(0, 28, 32, 4, shade + (180,))
            cv.line(8, 8, 24, 8, 1.5, light + (110,)); cv.line(24, 8, 24, 24, 1.5, shade + (130,))
        else:
            for x in range(-16, 32, 10):
                cv.line(x, 0, x + 16, 16, 3, shade + (160,)); cv.line(x + 16, 0, x, 16, 3, shade + (160,))
        save(f"Tiles/{key}.bmp", cv)

def make_props():
    def saveprop(name, w, h, painter):
        cv = Canvas(w, h, (0, 0, 0, 0)); painter(cv); save(f"Props/{name}.bmp", cv)
    def crate(cv):
        cv.rect(4, 4, 32, 32, (0, 0, 0, 90), 3); cv.rect(3, 2, 34, 34, (160, 116, 66, 255), 3)
        cv.rect(7, 6, 26, 26, (118, 82, 44, 255), 2)
        cv.line(7, 7, 33, 31, 3, (96, 64, 34, 255)); cv.line(33, 7, 7, 31, 3, (96, 64, 34, 255))
        for x, y in ((7, 6), (32, 6), (7, 30), (32, 30)): cv.rect(x, y, 2, 2, (220, 212, 190, 255))
    saveprop("crate", 40, 40, crate)
    def barrel(cv):
        cv.ellipse(18, 36, 14, 4, (0, 0, 0, 90))
        cv.rect(5, 6, 26, 32, (132, 68, 46, 255), 6)
        for y in (10, 20, 30): cv.rect(4, y, 28, 4, (78, 84, 92, 255), 2)
        cv.rect(9, 8, 5, 26, (190, 116, 80, 150), 2)
        cv.ellipse(18, 7, 13, 4, (154, 88, 60, 255))
    saveprop("barrel", 36, 40, barrel)
    def weight(cv):
        cv.rect(4, 10, 36, 24, (0, 0, 0, 90), 4); cv.rect(3, 8, 38, 24, (92, 102, 116, 255), 4)
        cv.rect(7, 11, 30, 5, (154, 168, 186, 255), 2)
        cv.ellipse(16, 8, 6, 6, (0, 0, 0, 0)); cv.ellipse(16, 8, 6, 6, (44, 50, 62, 255))
        cv.ellipse(16, 8, 3, 3, (150, 166, 184, 255))
        cv.rect(26, 16, 10, 9, (38, 44, 54, 255), 1); cv.rect(28, 18, 6, 5, (230, 194, 84, 255), 1)
    saveprop("weight", 44, 36, weight)
    def boulder(cv):
        cv.ellipse(20, 37, 16, 4, (0, 0, 0, 90))
        for r in range(17, 0, -1):
            t = r / 17.0
            cv.ellipse(20 - (1 - t) * 3, 20 - (1 - t) * 4, r, r * 0.88, (int(96 + 78 * (1 - t)), int(100 + 76 * (1 - t)), int(104 + 68 * (1 - t)), 255))
        cv.ellipse(14, 13, 5, 3.5, (230, 234, 238, 120))
        cv.line(10, 24, 22, 28, 2, (70, 74, 80, 160))
    saveprop("boulder", 40, 40, boulder)
    def gear(cv):
        for k in range(12):
            a = k * TAU / 12
            cv.line(32 + math.cos(a) * 20, 32 + math.sin(a) * 20, 32 + math.cos(a) * 28, 32 + math.sin(a) * 28, 8, (150, 166, 184, 255))
        cv.ellipse(32, 32, 23, 23, (104, 120, 138, 255)); cv.ellipse(32, 32, 17, 17, (64, 76, 92, 255))
        for k in range(5):
            a = k * TAU / 5
            cv.ellipse(32 + math.cos(a) * 11, 32 + math.sin(a) * 11, 3.5, 3.5, (206, 220, 234, 210))
        cv.ellipse(32, 32, 5, 5, (24, 30, 40, 255))
    saveprop("gear", 64, 64, gear)
    def saw(cv):
        for k in range(14):
            a = k * TAU / 14
            pts = [(28 + math.cos(a) * 16, 28 + math.sin(a) * 16), (28 + math.cos(a + 0.2) * 26, 28 + math.sin(a + 0.2) * 26), (28 + math.cos(a + 0.4) * 16, 28 + math.sin(a + 0.4) * 16)]
            for i in range(3):
                cv.line(pts[i][0], pts[i][1], pts[(i + 1) % 3][0], pts[(i + 1) % 3][1], 5, (188, 196, 206, 255))
        cv.ellipse(28, 28, 17, 17, (148, 158, 172, 255)); cv.ellipse(28, 28, 8, 8, (52, 60, 72, 255))
        cv.ellipse(25, 24, 5, 3, (236, 242, 250, 150))
    saveprop("saw", 56, 56, saw)
    def spikes(cv):
        for i in range(6):
            x = 2 + i * 7.5
            for y in range(4, 24):
                half = (y - 4) * 0.20
                cv.line(x + 3.5 - half, y, x + 3.5 + half, y, 1, (196, 204, 214, 255))
            cv.line(x + 3.5, 4, x + 3.5, 23, 1, (234, 240, 248, 190))
        cv.rect(0, 21, 48, 3, (92, 100, 112, 255))
    saveprop("spikes", 48, 24, spikes)
    def spring(cv):
        cv.rect(4, 18, 32, 5, (92, 100, 114, 255), 2)
        for y in (6, 10, 14): cv.line(8, y, 32, y + 3, 2, (214, 190, 120, 255))
        cv.rect(6, 3, 28, 4, (232, 72, 82, 255), 2)
    saveprop("spring", 40, 24, spring)
    def door(cv):
        cv.rect(1, 1, 30, 62, (0, 0, 0, 100), 2); cv.rect(2, 2, 28, 60, (86, 114, 148, 255), 3)
        cv.rect(4, 4, 24, 56, (112, 148, 188, 255), 2)
        for y in (12, 32, 52): cv.rect(4, y, 24, 4, (54, 76, 102, 180))
        cv.ellipse(22, 34, 3, 3, (255, 204, 92, 255))
    saveprop("door", 32, 64, door)
    def portal(cv):
        glow(cv, 36, 36, 36, (86, 220, 255, 170))
        for r in (28, 22, 16):
            for k in range(28):
                a = k * TAU / 28
                cv.line(36 + math.cos(a) * r, 36 + math.sin(a) * r, 36 + math.cos(a + TAU / 28) * r, 36 + math.sin(a + TAU / 28) * r, 4, (118, 222, 255, 210) if r != 22 else (255, 206, 118, 220))
        cv.ellipse(36, 36, 12, 12, (210, 248, 255, 230))
    saveprop("portal", 72, 72, portal)
    def checkpoint(cv):
        cv.rect(14, 10, 4, 36, (100, 112, 128, 255)); cv.ellipse(16, 45, 10, 3, (0, 0, 0, 100))
        cv.poly = None
        for i in range(10):
            cv.rect(18, 10 + i * 2, 14 - i, 5, (86, 206, 138, 220) if i < 6 else (168, 236, 196, 220))
    saveprop("checkpoint", 36, 48, checkpoint)
    def orb(cv):
        glow(cv, 12, 12, 12, (90, 240, 230, 190)); cv.ellipse(12, 12, 7, 7, (168, 255, 244, 255)); cv.ellipse(10, 10, 3, 2.5, (250, 255, 255, 240))
    saveprop("orb", 24, 24, orb)
    def golden(cv):
        glow(cv, 14, 14, 14, (255, 200, 82, 180))
        for r in range(10, 0, -1):
            t = r / 10.0
            cv.ellipse(14 - (1 - t) * 2, 14 - (1 - t) * 2, r, r, (int(180 + 75 * (1 - t)), int(122 + 96 * (1 - t)), int(30 + 60 * (1 - t)), 255))
        cv.ellipse(10, 10, 3, 2, (255, 250, 214, 220))
    saveprop("golden_sphere", 28, 28, golden)
    def key(cv):
        glow(cv, 12, 12, 11, (255, 208, 86, 150))
        cv.ellipse(7, 12, 5, 5, (0, 0, 0, 0)); cv.ellipse(7, 12, 5, 5, (246, 204, 94, 255)); cv.ellipse(7, 12, 2, 2, (60, 46, 26, 255))
        cv.rect(11, 10, 12, 4, (246, 204, 94, 255), 1); cv.rect(19, 14, 3, 5, (246, 204, 94, 255)); cv.rect(15, 14, 3, 4, (246, 204, 94, 255))
    saveprop("key", 26, 24, key)
    def fan(cv):
        cv.rect(4, 4, 40, 28, (44, 52, 66, 255), 5); cv.ellipse(24, 18, 12, 12, (0, 0, 0, 0))
        for k in range(5):
            a = k * TAU / 5
            cv.line(24, 18, 24 + math.cos(a) * 17, 18 + math.sin(a) * 17, 5, (132, 154, 178, 230))
        cv.ellipse(24, 18, 4, 4, (224, 234, 246, 255))
    saveprop("fan", 48, 36, fan)
    def magnet(cv):
        cv.rect(4, 8, 12, 22, (196, 62, 62, 255), 4); cv.rect(20, 8, 12, 22, (196, 62, 62, 255), 4)
        cv.rect(4, 8, 12, 8, (196, 200, 210, 255), 2); cv.rect(20, 8, 12, 8, (196, 200, 210, 255), 2)
        cv.rect(16, 24, 4, 10, (150, 44, 44, 255))
    saveprop("magnet", 36, 36, magnet)
    def flame(cv):
        glow(cv, 14, 22, 20, (255, 128, 42, 160))
        for i in range(13):
            y = 34 - i
            half = max(1, int(6 * math.sin(i / 14.0 * 2.2)))
            cv.ellipse(14 + int(math.sin(i * 0.5) * 2), y, half, 2.6, (255, 214, 92, 230) if i < 8 else (242, 98, 32, 230))
    saveprop("flame", 28, 36, flame)
    def emitter(cv):
        cv.rect(4, 8, 16, 12, (70, 82, 102, 255), 3); cv.ellipse(20, 14, 4, 5, (255, 82, 82, 255)); cv.ellipse(20, 14, 2, 2, (255, 232, 200, 255))
    saveprop("emitter", 24, 24, emitter)
    def conveyor(cv):
        cv.rect(0, 2, 32, 12, (56, 64, 78, 255), 3)
        for x in range(2, 62, 9):
            cv.ellipse(x % 32, 8, 3, 3, (132, 148, 168, 255))
        cv.rect(4, 5, 8, 2, (224, 190, 92, 200))
    saveprop("conveyor", 32, 16, conveyor)
    def piston(cv):
        cv.rect(2, 7, 14, 8, (74, 86, 102, 255), 2); cv.rect(14, 9, 26, 4, (166, 182, 200, 255), 1); cv.rect(38, 4, 5, 14, (232, 88, 78, 255), 2)
    saveprop("piston", 44, 20, piston)

def mix_tracks(*tracks):
    n = max(len(t) for t in tracks); out = [0.0] * n
    for tr in tracks:
        for i, v in enumerate(tr): out[i] += v
    return [max(-1.0, min(1.0, v)) for v in out]

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1.0, min(1.0, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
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

def seq(*parts):
    out = []
    for p in parts: out.extend(p)
    return out

def make_audio():
    wav_write("Audio/ui_button.wav", tone(620, 880, 0.05, 0.22, "sine"))
    wav_write("Audio/jump.wav", tone(300, 560, 0.18, 0.3, "sine"))
    wav_write("Audio/land.wav", mix_tracks(noise(0.1, 0.28, 2, 0.55), tone(110, 70, 0.1, 0.22, "tri")))
    wav_write("Audio/bounce.wav", seq(tone(240, 520, 0.1, 0.3, "tri"), tone(520, 760, 0.12, 0.22, "sine")))
    wav_write("Audio/hit.wav", mix_tracks(noise(0.12, 0.34, 3, 0.4), tone(160, 80, 0.1, 0.3, "tri")))
    wav_write("Audio/switch.wav", seq(tone(520, 520, 0.05, 0.24, "square"), tone(780, 780, 0.08, 0.24, "square")))
    wav_write("Audio/door.wav", mix_tracks(tone(180, 130, 0.4, 0.24, "tri", 0.05), noise(0.25, 0.12, 4, 0.8)))
    wav_write("Audio/platform.wav", mix_tracks(tone(84, 96, 0.35, 0.22, "saw", 0.08), noise(0.15, 0.08, 5, 0.85)))
    wav_write("Audio/pickup.wav", seq(tone(660, 660, 0.07, 0.22, "sine"), tone(990, 990, 0.12, 0.24, "sine")))
    wav_write("Audio/hazard.wav", seq(noise(0.14, 0.34, 6, 0.3), tone(260, 60, 0.3, 0.32, "saw")))
    wav_write("Audio/victory.wav", seq(tone(523, 523, 0.12, 0.24, "square"), tone(659, 659, 0.12, 0.24, "square"), tone(784, 784, 0.12, 0.24, "square"), tone(1046, 1046, 0.34, 0.28, "sine")))
    wav_write("Audio/defeat.wav", seq(tone(392, 392, 0.16, 0.26, "tri"), tone(311, 311, 0.18, 0.26, "tri"), tone(196, 120, 0.5, 0.3, "tri")))
    wav_write("Audio/mechanism.wav", mix_tracks(tone(130, 170, 0.28, 0.2, "square", 0.05), noise(0.18, 0.09, 8, 0.8)))
    wav_write("Audio/spring.wav", seq(tone(180, 520, 0.1, 0.28, "tri"), tone(520, 920, 0.16, 0.22, "sine")))
    wav_write("Audio/break.wav", mix_tracks(noise(0.2, 0.3, 9, 0.4), tone(420, 180, 0.16, 0.2, "square")))
    # rolling loops per material family
    def loop(name, base, noise_amt, seed):
        dur = 0.6; n = int(dur * RATE); out = []
        rng = random.Random(seed); last = 0.0
        for i in range(n):
            t = i / RATE
            wob = math.sin(TAU * base * t) * 0.6 + math.sin(TAU * base * 1.5 * t) * 0.25
            r = rng.uniform(-1, 1); last = r * 0.25 + last * 0.75
            env = 0.55 + 0.45 * math.sin(TAU * 2.5 * t) ** 2
            out.append((wob * 0.22 + last * noise_amt) * env)
        wav_write("Audio/" + name, out)
    loop("roll_stone.wav", 62, 0.32, 11)
    loop("roll_metal.wav", 110, 0.18, 12)
    loop("roll_ice.wav", 420, 0.10, 13)
    loop("roll_wood.wav", 86, 0.26, 14)
    loop("roll_soft.wav", 48, 0.16, 15)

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
    music("music_menu.wav", 76, [65.4, 73.4, 87.3, 82.4], [[130.8, 164.8, 196.0], [146.8, 174.6, 220.0], [174.6, 220.0, 261.6], [164.8, 196.0, 246.9]], [[392, 440, 523, 440], [440, 523, 587, 523], [523, 587, 659, 587], [494, 440, 392, 440]], "tri")
    music("music_valley.wav", 72, [98.0, 110.0, 130.8, 98.0], [[146.8, 185.0, 220.0], [164.8, 196.0, 246.9], [196.0, 246.9, 293.7], [146.8, 185.0, 220.0]], [[293.7, 329.6, 392, 329.6], [329.6, 392, 440, 392], [392, 440, 493.9, 440], [329.6, 293.7, 246.9, 293.7]], "sine")
    music("music_industrial.wav", 88, [55.0, 55.0, 61.7, 49.0], [[110.0, 130.8, 164.8], [110.0, 130.8, 164.8], [123.5, 146.8, 185.0], [98.0, 123.5, 146.8]], [[220, 220, 246.9, 220], [196, 220, 246.9, 261.6], [246.9, 261.6, 293.7, 261.6], [220, 196, 164.8, 196]], "square")
    music("music_frozen.wav", 68, [73.4, 65.4, 55.0, 73.4], [[146.8, 185.0, 220.0], [130.8, 164.8, 196.0], [110.0, 138.6, 164.8], [146.8, 185.0, 220.0]], [[587, 523, 440, 523], [493.9, 440, 392, 440], [329.6, 392, 440, 392], [523, 587, 493.9, 440]], "sine")
    music("music_magnetic.wav", 82, [49.0, 55.0, 61.7, 49.0], [[98.0, 146.8, 196.0], [110.0, 164.8, 220.0], [123.5, 185.0, 246.9], [98.0, 146.8, 196.0]], [[392, 349.2, 392, 466.2], [440, 392, 349.2, 329.6], [466.2, 440, 392, 349.2], [392, 440, 523, 440]], "tri")
    music("music_gravity.wav", 64, [36.7, 43.6, 49.0, 41.2], [[73.4, 110.0, 146.8], [87.3, 130.8, 174.6], [98.0, 146.8, 196.0], [82.4, 123.5, 164.8]], [[293.7, 440, 587, 440], [349.2, 523, 698, 523], [392, 587, 784, 587], [329.6, 493.9, 659, 493.9]], "sine")

def make_particles():
    cv = Canvas(12, 12, (0, 0, 0, 0))
    for y in range(12):
        for x in range(12):
            d = math.hypot(x + 0.5 - 6, y + 0.5 - 6) / 6.0
            if d < 1: cv.blend(x, y, (255, 255, 255, 255), (1 - d) ** 1.8)
    save("Props/spark.bmp", cv)
    cv = Canvas(8, 8, (0, 0, 0, 0)); cv.ellipse(4, 4, 3.5, 3.5, (255, 255, 255, 255)); save("Props/dot.bmp", cv)

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_spheres(); make_tiles(); make_props(); make_particles(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Spherical assets generated:", count)

if __name__ == "__main__":
    main()
