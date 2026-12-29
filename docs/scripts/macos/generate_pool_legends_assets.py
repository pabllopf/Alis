#!/usr/bin/env python3
"""Generate original POOL LEGENDS billiards art, ball sprites, cues, tables, effects and audio."""
from __future__ import annotations
import math, os, random, struct, sys, wave
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, clamp, mix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Pool_Legends", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

def save(rel, cv):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cv.save(path)

def bl(a, b, t):
    return tuple(int(max(0, min(255, a[i] + (b[i] - a[i]) * t))) for i in range(min(len(a), len(b))))

def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1.0, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.22)))

# ---------------------------------------------------------------------------
#  Logo and backgrounds
# ---------------------------------------------------------------------------

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 34, ((18, 66, 42, 255), (5, 18, 12, 255)))
    glow(cv, 128, 128, 122, (120, 255, 150, 140))
    # mini table
    cv.rect(34, 62, 188, 132, (0, 0, 0, 0), 16, ((96, 58, 30, 255), (44, 24, 12, 255)))
    cv.rect(44, 72, 168, 112, (0, 0, 0, 0), 10, ((38, 142, 80, 255), (16, 84, 46, 255)))
    for px, py in ((52, 80), (128, 76), (204, 80), (52, 176), (128, 180), (204, 176)):
        cv.ellipse(px, py, 9, 9, (8, 10, 10, 255)); cv.ellipse(px - 2, py - 2, 4, 4, (48, 54, 52, 160))
    # cue ball and 8-ball
    cv.ellipse(92, 128, 22, 22, (242, 238, 222, 255)); cv.ellipse(85, 120, 7, 5, (255, 255, 255, 210))
    cv.ellipse(160, 128, 25, 25, (16, 16, 18, 255)); cv.ellipse(160, 128, 14, 14, (240, 238, 226, 255))
    cv.ellipse(160, 128, 8, 8, (20, 20, 22, 255))
    # cue stick crossing the table
    cv.line(58, 200, 218, 48, 8, (214, 164, 92, 255)); cv.line(58, 200, 84, 176, 8, (238, 236, 224, 255)); cv.line(84, 176, 92, 168, 8, (64, 120, 204, 255))
    cv.line(150, 112, 224, 42, 8, (128, 76, 38, 255))
    # 8-ball triangle
    cv.ellipse(128, 214, 28, 11, (255, 210, 92, 255)); cv.ellipse(128, 211, 28, 8, (255, 236, 164, 220))
    save("app.bmp", cv)

def make_backgrounds():
    specs = [
        ("Backgrounds/bg_menu.bmp", (7, 20, 18), (24, 62, 44), (86, 232, 134), (255, 206, 110), 7, "menu"),
        ("Backgrounds/bg_hall.bmp", (8, 12, 18), (30, 44, 42), (92, 210, 128), (255, 204, 118), 11, "hall"),
        ("Backgrounds/bg_tournament.bmp", (10, 14, 28), (34, 46, 88), (116, 180, 255), (255, 196, 96), 17, "arena"),
        ("Backgrounds/bg_practice.bmp", (18, 14, 12), (68, 46, 32), (255, 186, 96), (255, 224, 168), 23, "club"),
    ]
    for name, top, bottom, accent, warm, seed, kind in specs:
        cv = Canvas(640, 360, (0, 0, 0, 0))
        cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, (top + (255,), bottom + (255,)))
        rng = random.Random(seed)
        if kind in ("menu", "hall", "arena"):
            # back wall panels
            for i in range(9):
                x = i * 76 - 12
                cv.rect(x, 30, 58, 250, (0, 0, 0, 0), 2, (bl(top, bottom, 0.18) + (150,), bl(top, bottom, 0.06) + (170,)))
            # hanging lamps with warm cones
            lamp_count = 3 if kind != "arena" else 4
            for i in range(lamp_count):
                lx = 110 + i * (420 // max(1, lamp_count - 1))
                cv.line(lx, 0, lx, 44 + (i % 2) * 10, 2, (40, 40, 44, 255))
                cv.rect(lx - 26, 44, 52, 12, (0, 0, 0, 0), 5, ((64, 56, 44, 255), (26, 22, 18, 255)))
                cv.ellipse(lx, 60, 22, 8, warm + (235,))
                for rr in range(70, 0, -4):
                    a = int(26 * (1 - rr / 70.0) ** 1.4)
                    cv.ellipse(lx, 200, rr * 1.5, rr * 2.0, (warm[0], warm[1], warm[2], a))
            # distant billiard tables
            for i in range(4):
                tx = 30 + i * 160 + rng.randint(-14, 14); ty = 230 + (i % 2) * 20
                cv.rect(tx - 18, ty - 8, 126, 58, (6, 8, 8, 150), 12)
                cv.rect(tx - 12, ty - 4, 114, 50, (0, 0, 0, 0), 8, ((46, 118, 74, 180), (14, 46, 30, 190)))
                for k in range(4):
                    cv.ellipse(tx + 12 + k * 27, ty + 20 + (k % 2) * 7, 4, 4, (210, 206, 190, 130))
        elif kind == "club":
            # warm wood wall and shelves
            for i in range(14):
                x = i * 48
                cv.rect(x, 0, 42, 300, (0, 0, 0, 0), 0, (bl(top, bottom, 0.32) + (160,), bl(top, bottom, 0.18) + (170,)))
            for sy in (92, 160, 228):
                cv.rect(0, sy, 640, 8, (46, 26, 14, 255))
                for k in range(10):
                    cx = 28 + k * 62 + rng.randint(-8, 8)
                    ch = rng.randint(26, 42)
                    col = (rng.randint(60, 150), rng.randint(40, 92), rng.randint(24, 58), 255)
                    cv.rect(cx, sy - ch, 18, ch, col, 4)
                    cv.ellipse(cx + 9, sy - ch, 9, 12, col)
            cv.ellipse(520, 70, 76, 76, (0, 0, 0, 0))
            glow(cv, 520, 80, 110, warm + (150,))
            cv.ellipse(520, 80, 46, 46, (0, 0, 0, 0))
            for k in range(32):
                a = k * TAU / 32
                cv.line(520 + math.cos(a) * 48, 80 + math.sin(a) * 48, 520 + math.cos(a) * 54, 80 + math.sin(a) * 54, 3, (76, 44, 22, 220))
        # floor haze and vignette
        cv.rect(0, 300, 640, 60, (0, 0, 0, 0), 0, ((0, 0, 0, 0), (2, 4, 4, 190)))
        for i in range(8):
            cv.rect(i * 4, 0, 4, 360, (0, 0, 0, int(8 + (7 - i) * 7)))
            cv.rect(640 - (i + 1) * 4, 0, 4, 360, (0, 0, 0, int(8 + (7 - i) * 7)))
        save(name, cv)

# ---------------------------------------------------------------------------
#  Felt textures
# ---------------------------------------------------------------------------

def make_felts():
    specs = {
        "classic": ((24, 122, 68), (14, 84, 46), (70, 178, 106)),
        "blue": ((28, 86, 158), (14, 52, 108), (82, 150, 224)),
        "red": ((142, 36, 42), (86, 18, 24), (212, 92, 92)),
        "dark": ((28, 38, 42), (12, 18, 22), (66, 86, 92)),
        "luxury": ((44, 78, 86), (18, 38, 44), (112, 182, 172)),
    }
    for key, (base, dark, light) in specs.items():
        cv = Canvas(256, 128, base + (255,))
        rng = random.Random(key + "felt")
        for y in range(128):
            for x in range(256):
                n = rng.uniform(-1, 1)
                vx = (x - 128) / 128.0; vy = (y - 64) / 64.0
                vig = clamp(1.0 - (vx * vx * 0.16 + vy * vy * 0.20), 0.62, 1.0)
                if (x + y) % 2 == 0:
                    c = bl(base, light, 0.10 + n * 0.025)
                else:
                    c = bl(base, dark, 0.10 + n * 0.025)
                col = (int(c[0] * vig), int(c[1] * vig), int(c[2] * vig), 255)
                cv.px[y][x] = col
        # woven fibers and tiny creases
        for _ in range(440):
            x = rng.randint(2, 250); y = rng.randint(2, 124)
            col = light + (rng.randint(16, 42),) if rng.random() < 0.5 else dark + (rng.randint(18, 46),)
            cv.line(x, y, x + rng.randint(-4, 4), y + rng.randint(-3, 3), 1, col)
        save("Tables/felt_" + key + ".bmp", cv)

# ---------------------------------------------------------------------------
#  Balls and number badges
# ---------------------------------------------------------------------------

BALL_COLORS = {
    0: ((242, 238, 222), (188, 182, 164), "cue"),
    1: ((242, 198, 42), (168, 112, 16), "solid"),
    2: ((40, 84, 190), (16, 40, 104), "solid"),
    3: ((214, 42, 44), (128, 18, 22), "solid"),
    4: ((104, 52, 168), (54, 22, 92), "solid"),
    5: ((236, 118, 32), (154, 62, 12), "solid"),
    6: ((34, 152, 76), (14, 86, 38), "solid"),
    7: ((132, 32, 44), (72, 12, 20), "solid"),
    8: ((18, 18, 22), (4, 4, 6), "eight"),
    9: ((242, 198, 42), (168, 112, 16), "stripe"),
    10: ((40, 84, 190), (16, 40, 104), "stripe"),
    11: ((214, 42, 44), (128, 18, 22), "stripe"),
    12: ((104, 52, 168), (54, 22, 92), "stripe"),
    13: ((236, 118, 32), (154, 62, 12), "stripe"),
    14: ((34, 152, 76), (14, 86, 38), "stripe"),
    15: ((132, 32, 44), (72, 12, 20), "stripe"),
}

def make_balls():
    for num in range(16):
        base, dark, kind = BALL_COLORS[num]
        cv = Canvas(64, 64, (0, 0, 0, 0))
        cx, cy, rad = 32.0, 32.0, 27.0
        for py in range(64):
            for px in range(64):
                dx = (px + 0.5 - cx) / rad; dy = (py + 0.5 - cy) / rad
                d = math.sqrt(dx * dx + dy * dy)
                if d > 1.06:
                    continue
                cov = clamp((1.02 - d) / 0.05)
                nz = math.sqrt(max(0.0, 1.0 - min(1.0, d * d)))
                # Choose surface colour
                if kind == "stripe":
                    white = (242, 240, 230)
                    # band around the middle third of the sphere
                    if abs(dy) < 0.43:
                        c = base
                    else:
                        c = white
                    if abs(dy) > 0.37 and abs(dy) < 0.43:
                        c = mix(base + (0,), white + (0,),) if False else bl(base + (255,), white + (255,), 0.5)
                elif kind == "cue":
                    c = base
                elif kind == "eight":
                    c = base
                    # small white area behind badge is provided by the badge sprite
                else:
                    c = base
                # lighting from upper-left
                light = 0.56 + nz * 0.34 - dx * 0.24 - dy * 0.30
                light = clamp(light, 0.28, 1.24)
                r = int(clamp(c[0] * light, 0, 255)); g = int(clamp(c[1] * light, 0, 255)); b = int(clamp(c[2] * light, 0, 255))
                # rim darkening
                if d > 0.86:
                    k = (d - 0.86) / 0.16
                    r = int(r * (1 - k * 0.32)); g = int(g * (1 - k * 0.32)); b = int(b * (1 - k * 0.32))
                # specular gloss
                hx, hy = dx + 0.30, dy + 0.34
                spec = math.exp(-(hx * hx + hy * hy) / 0.045) * 0.78 + math.exp(-(hx * hx + hy * hy) / 0.20) * 0.16
                r = int(clamp(r + 255 * spec, 0, 255)); g = int(clamp(g + 250 * spec, 0, 255)); b = int(clamp(b + 242 * spec, 0, 255))
                # soft bounce light bottom right
                bx, by = dx - 0.34, dy - 0.42
                bounce = math.exp(-(bx * bx + by * by) / 0.12) * 0.10
                r = int(clamp(r + c[0] * bounce, 0, 255)); g = int(clamp(g + c[1] * bounce, 0, 255)); b = int(clamp(b + c[2] * bounce, 0, 255))
                cv.px[py][px] = (r, g, b, int(255 * cov))
        # Cue ball rotation dot / object-ball subtle rotation marks
        if num == 0:
            cv.ellipse(42.5, 22.5, 3.2, 3.2, (206, 46, 46, 235))
            cv.ellipse(41.5, 21.5, 1.2, 1.2, (255, 190, 180, 180))
        else:
            # subtle crescent/rotation tick near upper-right edge, rotates with the sprite
            for k in range(8):
                a = -0.55 + k * 0.06
                px = int(round(cx + math.cos(a) * 19.5)); py = int(round(cy + math.sin(a) * 19.5))
                if 0 <= px < 64 and 0 <= py < 64:
                    r, g, b, a0 = cv.px[py][px]
                    if a0 > 0:
                        cv.px[py][px] = (min(255, r + 44), min(255, g + 44), min(255, b + 44), a0)
        save("Balls/ball_%d.bmp" % num, cv)

DIGITS = {
    "0": ["111", "101", "101", "101", "111"],
    "1": ["010", "110", "010", "010", "111"],
    "2": ["111", "001", "111", "100", "111"],
    "3": ["111", "001", "111", "001", "111"],
    "4": ["101", "101", "111", "001", "001"],
    "5": ["111", "100", "111", "001", "111"],
    "6": ["111", "100", "111", "101", "111"],
    "7": ["111", "001", "010", "010", "010"],
    "8": ["111", "101", "111", "101", "111"],
    "9": ["111", "101", "111", "001", "111"],
}

def draw_digits(cv, text, cx, cy, scale, color):
    total_w = len(text) * 4 * scale - scale
    start_x = cx - total_w * 0.5
    for i, ch in enumerate(text):
        rows = DIGITS.get(ch, DIGITS["0"])
        for ry, row in enumerate(rows):
            for rx, bit in enumerate(row):
                if bit == "1":
                    x = start_x + i * 4 * scale + rx * scale
                    y = cy - 2.5 * scale + ry * scale
                    cv.rect(x, y, scale + 0.3, scale + 0.3, color)

def make_numbers():
    for num in range(1, 16):
        cv = Canvas(28, 28, (0, 0, 0, 0))
        cv.ellipse(14, 14, 12.2, 12.2, (12, 12, 14, 190))
        cv.ellipse(14, 13.5, 11.0, 11.0, (246, 244, 236, 255))
        cv.ellipse(14, 13.5, 9.6, 9.6, (240, 238, 228, 255))
        cv.ellipse(10.5, 9.5, 3.0, 2.0, (255, 255, 255, 210))
        text = str(num)
        scale = 1.55 if num < 10 else 1.25
        draw_digits(cv, text, 14, 14, scale, (22, 22, 26, 255))
        save("Balls/num_%d.bmp" % num, cv)

# ---------------------------------------------------------------------------
#  Cues
# ---------------------------------------------------------------------------

def make_cues():
    specs = {
        "traditional": ((176, 112, 58), (108, 62, 28), (232, 198, 146), (60, 34, 16), (58, 126, 206)),
        "professional": ((40, 42, 48), (16, 18, 22), (226, 192, 96), (212, 162, 62), (66, 148, 224)),
        "fibre": ((38, 78, 118), (16, 38, 66), (176, 214, 236), (74, 148, 196), (230, 230, 230)),
        "special": ((76, 38, 104), (38, 16, 58), (244, 202, 98), (166, 92, 214), (70, 178, 232)),
    }
    for key, (shaft, dark, light, wrap, ferrule) in specs.items():
        cv = Canvas(220, 20, (0, 0, 0, 0))
        # shadow line underneath
        cv.line(18, 14.5, 216, 14.5, 1.2, (0, 0, 0, 90))
        # shaft tapered from thin tip to thicker butt
        for x in range(8, 216):
            t = (x - 8) / 208.0
            half = 1.6 + t * 3.6
            shade = bl(shaft + (255,), light + (255,), 0.22) if t < 0.55 else bl(shaft + (255,), dark + (255,), 0.25)
            # upper highlight / lower shadow
            cv.line(x, 10 - half, x, 10 + half, 1, shade + (255,))
            if t < 0.55:
                cv.line(x, 10 - half * 0.45, x, 10 - half * 0.15, 1, light + (150,))
        # wrap / butt section
        bx0 = 140
        cv.rect(bx0, 5, 68, 10, (0, 0, 0, 0), 3, (bl(wrap + (255,), dark + (255,), 0.35), wrap + (255,)))
        for k in range(bx0 + 3, 206, 7):
            cv.line(k, 6, k, 14, 1, dark + (150,))
        cv.rect(207, 4, 7, 12, (0, 0, 0, 0), 2, (light + (255,), dark + (255,)))
        # ferrule and tip
        cv.rect(10, 7, 8, 6, (238, 234, 220, 255), 2)
        cv.rect(7, 8, 5, 4, (0, 0, 0, 0), 1, (ferrule + (255,), bl(ferrule + (255,), dark + (255,), 0.35)))
        cv.rect(5, 8.5, 2.2, 3, (52, 110, 176, 255), 1)
        # decorative rings
        for rx in (118, 132, 148, 200):
            cv.line(rx, 6, rx, 14, 1.4, light + (190,))
        save("Cues/cue_" + key + ".bmp", cv)

# ---------------------------------------------------------------------------
#  Props and effects
# ---------------------------------------------------------------------------

def make_props():
    # Pocket: smooth dark circular cup with a subtle leather/brass rim.
    cv = Canvas(64, 64, (0, 0, 0, 0))
    for py in range(64):
        for px in range(64):
            dx = px + 0.5 - 32.0; dy = py + 0.5 - 32.0
            d = math.sqrt(dx * dx + dy * dy)
            if d > 30.5:
                continue
            cov = clamp((30.5 - d) / 1.5)
            if d > 26.5:
                # outer dark leather rim
                t = clamp((d - 26.5) / 4.0)
                c = bl((96, 66, 36, 255), (42, 28, 16, 255), t)
            elif d > 22.5:
                # subtle brass ring highlight
                t = (d - 22.5) / 4.0
                c = bl((170, 126, 66, 255), (84, 58, 30, 255), t)
            else:
                # deep dark pocket cup with soft inner gradient
                t = d / 22.5
                shade = int(3 + (1 - t) * 20)
                c = (shade, shade + 2, shade + 2, 255)
            cv.px[py][px] = (c[0], c[1], c[2], int(c[3] * cov))
    # faint top-left rim glint
    for a in range(28):
        ang = -2.45 + a * 0.035
        cv.line(32 + math.cos(ang) * 27.0, 32 + math.sin(ang) * 27.0, 32 + math.cos(ang + 0.03) * 29.0, 32 + math.sin(ang + 0.03) * 29.0, 1.4, (228, 196, 126, 170))
    save("Props/pocket.bmp", cv)
    # Ball shadow
    cv = Canvas(64, 64, (0, 0, 0, 0))
    for py in range(64):
        for px in range(64):
            dx = (px + 0.5 - 32) / 27.0; dy = (py + 0.5 - 32) / 27.0
            d = math.sqrt(dx * dx + dy * dy)
            if d < 1.0:
                cv.px[py][px] = (0, 0, 0, int(150 * (1 - d) ** 1.6))
    save("Props/ball_shadow.bmp", cv)
    # Diamond rail marker
    cv = Canvas(12, 12, (0, 0, 0, 0))
    for py in range(12):
        for px in range(12):
            if abs(px + 0.5 - 6) + abs(py + 0.5 - 6) <= 4.6:
                cv.px[py][px] = (238, 228, 198, 235)
    save("Props/diamond.bmp", cv)
    # Spot
    cv = Canvas(12, 12, (0, 0, 0, 0))
    cv.ellipse(6, 6, 4.5, 4.5, (0, 0, 0, 90)); cv.ellipse(6, 6, 3.2, 3.2, (236, 234, 220, 235))
    save("Props/spot.bmp", cv)
    # Ghost ball
    cv = Canvas(64, 64, (0, 0, 0, 0))
    for py in range(64):
        for px in range(64):
            dx = (px + 0.5 - 32) / 27.0; dy = (py + 0.5 - 32) / 27.0
            d = math.sqrt(dx * dx + dy * dy)
            if 0.80 <= d <= 1.0:
                cv.px[py][px] = (250, 244, 214, int(170 * clamp((1.0 - d) / 0.2 + 0.3)))
            elif d < 0.80:
                cv.px[py][px] = (250, 244, 214, 22)
    cv.ellipse(32, 32, 4, 4, (255, 244, 200, 200))
    save("Props/ghost_ball.bmp", cv)
    # Sparks and chalk particles
    cv = Canvas(16, 16, (0, 0, 0, 0))
    for py in range(16):
        for px in range(16):
            d = math.hypot(px + 0.5 - 8, py + 0.5 - 8) / 7.0
            if d < 1:
                a = int(255 * (1 - d) ** 2)
                cv.px[py][px] = (255, 246, 210, a)
    save("Props/particle_spark.bmp", cv)
    cv = Canvas(12, 12, (0, 0, 0, 0))
    for py in range(12):
        for px in range(12):
            d = math.hypot(px + 0.5 - 6, py + 0.5 - 6) / 5.0
            if d < 1:
                cv.px[py][px] = (120, 178, 222, int(210 * (1 - d) ** 1.5))
    save("Props/particle_chalk.bmp", cv)
    # Aim marker
    cv = Canvas(24, 24, (0, 0, 0, 0))
    cv.ellipse(12, 12, 9, 9, (0, 0, 0, 0))
    for a in range(24):
        ang = a * TAU / 24
        cv.line(12 + math.cos(ang) * 6.5, 12 + math.sin(ang) * 6.5, 12 + math.cos(ang) * 10, 12 + math.sin(ang) * 10, 2, (255, 230, 150, 230))
    save("Props/aim_marker.bmp", cv)
    # Table light overlay
    cv = Canvas(640, 360, (0, 0, 0, 0))
    for py in range(360):
        for px in range(640):
            dx = (px + 0.5 - 320) / 320.0; dy = (py + 0.5 - 180) / 180.0
            d = math.sqrt(dx * dx * 0.75 + dy * dy)
            if d < 1.0:
                a = int(40 * (1 - d) ** 2.2)
                cv.px[py][px] = (255, 246, 214, a)
    save("Effects/table_light.bmp", cv)

# ---------------------------------------------------------------------------
#  Audio synthesis
# ---------------------------------------------------------------------------

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1.0, min(1.0, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)

def tone(f0, f1, dur, vol=0.3, kind="sine", attack=0.006, decay=0.7):
    n = max(1, int(dur * RATE)); out = []; ph = 0.0
    for i in range(n):
        t = i / max(1, n - 1); f = f0 + (f1 - f0) * t; ph += TAU * f / RATE
        if kind == "sine": v = math.sin(ph)
        elif kind == "tri": v = 2.0 * abs(2.0 * ((ph / TAU) % 1.0) - 1.0) - 1.0
        elif kind == "square": v = 1.0 if math.sin(ph) >= 0 else -1.0
        else: v = 2.0 * ((ph / TAU) % 1.0) - 1.0
        env = min(1.0, t / max(0.001, attack)) * (1.0 - t) ** decay
        out.append(v * env * vol)
    return out

def noise(dur, vol=0.22, seed=1, decay=0.6, lowpass=0.75):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * (1 - lowpass) + last * lowpass
        env = min(1.0, i / max(1.0, 0.004 * RATE)) * (1 - i / n) ** decay
        out.append(last * env * vol)
    return out

def seq(*parts):
    out = []
    for p in parts: out.extend(p)
    return out

def pad_mix(parts, total_dur):
    n = int(total_dur * RATE); out = [0.0] * n
    for start, values, gain in parts:
        off = int(start * RATE)
        for i, v in enumerate(values):
            if 0 <= off + i < n:
                out[off + i] += v * gain
    return [max(-1.0, min(1.0, v)) for v in out]

def music_loop(notes, beat, total, lead_vol=0.15, bass_notes=None, noise_hits=None, seed=1):
    parts = []
    for i, midi in enumerate(notes):
        f = 440.0 * (2 ** ((midi - 69) / 12.0))
        parts.append((i * beat, tone(f, f, beat * 0.85, lead_vol, "tri", 0.01, 0.9), 1.0))
        parts.append((i * beat + beat * 0.5, tone(f * 2, f * 2, beat * 0.3, lead_vol * 0.25, "sine", 0.005, 1.0), 1.0))
    if bass_notes:
        for i, midi in enumerate(bass_notes):
            f = 440.0 * (2 ** ((midi - 69) / 12.0))
            parts.append((i * beat * 2, tone(f, f, beat * 1.7, 0.13, "sine", 0.01, 0.8), 1.0))
    if noise_hits:
        for t in noise_hits:
            parts.append((t, noise(0.05, 0.08, seed + int(t * 10), 0.8, 0.8), 1.0))
    out = pad_mix(parts, total)
    # gentle fade at loop boundary
    fade = min(len(out) // 10, int(0.08 * RATE))
    for i in range(fade):
        k = i / max(1, fade)
        out[i] *= k; out[len(out) - 1 - i] *= k
    return out

def make_audio():
    # UI and cue/ball sounds
    wav_write("Audio/ui_button.wav", tone(640, 820, 0.055, 0.22, "sine"))
    wav_write("Audio/menu_back.wav", tone(460, 300, 0.07, 0.2, "sine"))
    wav_write("Audio/cue_prepare.wav", tone(180, 140, 0.09, 0.12, "tri", 0.01, 1.1))
    wav_write("Audio/aim_tick.wav", tone(900, 980, 0.025, 0.10, "sine", 0.002, 1.5))
    wav_write("Audio/power_adjust.wav", tone(520, 600, 0.04, 0.14, "tri"))
    wav_write("Audio/spin_adjust.wav", tone(760, 700, 0.05, 0.13, "sine"))
    wav_write("Audio/cue_hit.wav", seq(tone(290, 110, 0.10, 0.52, "sine", 0.001, 1.5), noise(0.06, 0.26, 3, 1.2, 0.55)))
    wav_write("Audio/ball_hit.wav", seq(tone(980, 520, 0.07, 0.38, "sine", 0.001, 1.6), tone(2100, 1400, 0.035, 0.16, "sine", 0.001, 2.0)))
    wav_write("Audio/cushion_hit.wav", seq(tone(150, 82, 0.11, 0.36, "sine", 0.002, 1.5), noise(0.07, 0.18, 7, 1.4, 0.7)))
    wav_write("Audio/pocket_drop.wav", seq(noise(0.20, 0.27, 9, 1.2, 0.55), tone(120, 58, 0.26, 0.44, "sine", 0.005, 1.6), tone(440, 320, 0.08, 0.10, "tri", 0.01, 1.7)))
    wav_write("Audio/ball_place.wav", seq(tone(430, 270, 0.07, 0.20, "sine", 0.002, 1.5), noise(0.04, 0.10, 13, 1.5, 0.8)))
    wav_write("Audio/break_rack.wav", seq(noise(0.34, 0.38, 15, 1.1, 0.45), tone(190, 64, 0.32, 0.42, "sine", 0.001, 1.4), tone(880, 540, 0.12, 0.22, "sine", 0.001, 2.0)))
    wav_write("Audio/turn_change.wav", seq(tone(440, 440, 0.10, 0.16, "sine"), tone(554, 554, 0.12, 0.16, "sine")))
    wav_write("Audio/foul.wav", seq(tone(260, 150, 0.28, 0.30, "tri", 0.01, 1.1), tone(180, 110, 0.30, 0.24, "sine", 0.01, 1.2)))
    wav_write("Audio/win.wav", seq(tone(523, 523, 0.16, 0.25, "tri"), tone(659, 659, 0.16, 0.25, "tri"), tone(784, 784, 0.18, 0.25, "tri"), tone(1046, 1046, 0.42, 0.26, "tri", 0.01, 0.8)))
    wav_write("Audio/lose.wav", seq(tone(392, 370, 0.22, 0.22, "tri"), tone(330, 310, 0.22, 0.22, "tri"), tone(247, 190, 0.48, 0.24, "sine", 0.01, 1.0)))
    wav_write("Audio/challenge_pass.wav", seq(tone(660, 660, 0.12, 0.22, "sine"), tone(880, 880, 0.12, 0.22, "sine"), tone(1174, 1174, 0.30, 0.22, "sine", 0.01, 0.9)))
    wav_write("Audio/tournament_win.wav", seq(tone(523, 523, 0.14, 0.24, "tri"), tone(659, 659, 0.14, 0.24, "tri"), tone(784, 784, 0.14, 0.24, "tri"), tone(1046, 1046, 0.20, 0.24, "tri"), tone(1318, 1318, 0.44, 0.22, "sine", 0.01, 0.8)))
    # Music loops
    wav_write("Audio/music_menu.wav", music_loop([60, 64, 67, 72, 71, 67, 64, 62, 60, 64, 67, 74, 72, 67, 64, 60], 0.30, 4.8,
                                                 0.13, [36, 36, 41, 43, 36, 36, 43, 41], [0.0, 0.6, 1.2, 1.8, 2.4, 3.0, 3.6, 4.2], 31))
    wav_write("Audio/music_match.wav", music_loop([57, 60, 64, 69, 67, 64, 62, 60, 57, 60, 64, 72, 69, 67, 64, 60, 62, 64, 67, 69, 67, 64, 60, 57], 0.26, 6.24,
                                                 0.12, [33, 33, 40, 38, 33, 33, 40, 36, 33, 33, 40, 38], [0.0, 0.52, 1.04, 1.56, 2.08, 2.6, 3.12, 3.64, 4.16, 4.68, 5.2, 5.72], 37))
    wav_write("Audio/music_tournament.wav", music_loop([64, 67, 71, 76, 74, 71, 69, 67, 64, 67, 71, 79, 76, 74, 71, 69], 0.28, 4.48,
                                                       0.13, [40, 40, 45, 43, 40, 40, 45, 47], [0.0, 0.56, 1.12, 1.68, 2.24, 2.8, 3.36, 3.92], 43))
    wav_write("Audio/music_practice.wav", music_loop([62, 65, 69, 74, 72, 69, 67, 65, 62, 65, 69, 76, 74, 72, 69, 67], 0.32, 5.12,
                                                     0.11, [38, 38, 43, 45, 38, 38, 43, 41], [0.0, 0.64, 1.28, 1.92, 2.56, 3.2, 3.84, 4.48], 53))

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_felts(); make_balls(); make_numbers(); make_cues(); make_props(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Generated", count, "Pool Legends assets in", ASSETS)

if __name__ == "__main__":
    main()
