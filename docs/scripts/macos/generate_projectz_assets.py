#!/usr/bin/env python3
"""Generate original Project Z sprites, backdrops, logo and synthesized audio."""
from __future__ import annotations
import math, os, random, struct, sys, wave

sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, clamp, mix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Project_Z", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0


def save(rel, cv):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cv.save(path)


def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.20)))


# ---------------------------------------------------------------------------
# Images
# ---------------------------------------------------------------------------

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 30, ((20, 30, 34, 255), (6, 10, 12, 255)))
    cv.rect(14, 14, 228, 228, (0, 0, 0, 0), 26, ((60, 78, 68, 120), (14, 20, 22, 0)))
    glow(cv, 128, 118, 118, (84, 204, 112, 170))
    # city silhouette
    rng = random.Random(7)
    x = 22
    while x < 234:
        bw = rng.randint(16, 34); bh = rng.randint(36, 96)
        cv.rect(x, 196 - bh, bw, bh, (12, 20, 22, 255))
        for wy in range(196 - bh + 8, 190, 12):
            for wx in range(x + 4, x + bw - 4, 8):
                if rng.random() < 0.35:
                    cv.rect(wx, wy, 4, 5, (236, 190, 74, 210))
        x += bw + rng.randint(2, 8)
    # stylised Z biohazard mark
    cv.rect(64, 66, 128, 22, (238, 246, 232, 255))
    pts = [(192, 88), (66, 172), (192, 172)]
    cv.line(pts[0][0], pts[0][1], pts[1][0], pts[1][1], 24, (214, 236, 196, 255))
    cv.line(pts[1][0], pts[1][1], pts[2][0], pts[2][1], 22, (238, 246, 232, 255))
    cv.ellipse(128, 128, 108, 108, (0, 0, 0, 0))
    for i in range(24):
        a = i * TAU / 24
        x0, y0 = 128 + math.cos(a) * 104, 128 + math.sin(a) * 104
        x1, y1 = 128 + math.cos(a) * 114, 128 + math.sin(a) * 114
        cv.line(x0, y0, x1, y1, 3, (86, 188, 104, 160))
    cv.rect(38, 212, 180, 12, (0, 0, 0, 0), 4, ((198, 58, 48, 255), (112, 26, 22, 255)))
    for tx in (64, 82, 174, 192):
        cv.rect(tx, 214, 4, 8, (230, 222, 196, 240))
    save("app.bmp", cv)
    save("Sprites/logo.bmp", cv)


def make_backgrounds():
    for name, death in (("Backgrounds/bg_menu.bmp", False), ("Backgrounds/bg_death.bmp", True)):
        cv = Canvas(640, 360, (0, 0, 0, 0))
        top = (22, 12, 18, 255) if death else (20, 32, 48, 255)
        bottom = (74, 22, 22, 255) if death else (88, 74, 62, 255)
        cv.rect(0, 0, 640, 360, (0, 0, 0, 0), 0, (top, bottom))
        glow(cv, 480 if death else 500, 96, 170, (220, 62, 48, 150) if death else (240, 164, 86, 130))
        rng = random.Random(19 if not death else 91)
        # distant skyline
        for layer in range(2):
            x = 0
            while x < 640:
                bw = rng.randint(24, 62); bh = rng.randint(50, 170) + layer * 20
                base = 286 + layer * 12
                col = (18, 20, 28, 255) if layer == 0 else (11, 14, 20, 255)
                if death:
                    col = (34, 12, 16, 255) if layer == 0 else (20, 8, 12, 255)
                cv.rect(x, base - bh, bw, bh + 80, col)
                for wy in range(base - bh + 10, base - 12, 14):
                    for wx in range(x + 5, x + bw - 5, 11):
                        if rng.random() < (0.28 if layer == 0 else 0.2):
                            wc = (230, 86, 66, 180) if death else (238, 196, 96, 190)
                            if rng.random() < 0.25: wc = (108, 196, 220, 170) if not death else (180, 80, 70, 160)
                            cv.rect(wx, wy, 5, 7, wc)
                x += bw + rng.randint(3, 12)
        # road and fog
        cv.rect(0, 286, 640, 74, (0, 0, 0, 0), 0, ((28, 30, 36, 255), (12, 13, 18, 255)))
        for i in range(10):
            cv.rect(28 + i * 68, 318, 34, 4, (196, 156, 72, 150))
        for i in range(14):
            yy = 250 + i * 7
            cv.rect(0, yy, 640, 2, (255, 70, 60, 22) if death else (210, 196, 180, 20))
        for i in range(24):
            rx = rng.randint(0, 630); ry = rng.randint(60, 300)
            cv.rect(rx, ry, 2, 10, (160, 190, 220, 50))
        save(name, cv)


def draw_human(cv, dirn, frame, palette, zombie=False, kind="standard"):
    skin, shirt, pants, accent = palette
    cx = 16.0
    bob = -1.0 if frame == 1 else 0.0
    # shadow
    cv.ellipse(16, 29, 10, 3.5, (0, 0, 0, 90))
    if kind == "brute":
        body_w, body_h = 24, 18
    elif kind == "crawler":
        body_w, body_h = 20, 9
    elif zombie and kind == "runner":
        body_w, body_h = 13, 17
    else:
        body_w, body_h = 16, 15
    by = (18 if kind != "crawler" else 23) + bob
    # legs / feet
    if kind != "crawler":
        stride = 2 if frame == 1 else -2
        if dirn in ("left", "right"):
            cv.rect(14 + stride, 22, 5, 8, pants); cv.rect(19 - stride, 22, 5, 8, pants)
        else:
            cv.rect(10, 22 + (1 if frame else 0), 5, 7, pants); cv.rect(18, 22 + (0 if frame else 1), 5, 7, pants)
    # torso
    cv.rect(cx - body_w / 2, by, body_w, body_h, shirt, 3)
    if not zombie:
        cv.rect(cx - body_w / 2 + 2, by + 2, body_w - 4, body_h - 4, accent, 2)
    else:
        for tx in range(int(cx - body_w / 2 + 2), int(cx + body_w / 2 - 2), 4):
            cv.rect(tx, by + 2 + (tx % 3), 2, 4, (86, 36, 34, 190))
    # arms
    arm_col = skin if zombie else shirt
    if dirn == "left":
        cv.rect(cx - body_w / 2 - 5, by + 3, 7, 4, arm_col, 2)
        if zombie: cv.rect(cx - body_w / 2 - 9, by + 2 + (1 if frame else 0), 5, 4, skin, 2)
    elif dirn == "right":
        cv.rect(cx + body_w / 2 - 2, by + 3, 7, 4, arm_col, 2)
        if zombie: cv.rect(cx + body_w / 2 + 4, by + 2 + (1 if frame else 0), 5, 4, skin, 2)
    elif dirn == "up":
        cv.rect(cx - body_w / 2 - 3, by + 3, 4, 10, arm_col, 2); cv.rect(cx + body_w / 2 - 1, by + 3, 4, 10, arm_col, 2)
    else:
        cv.rect(cx - body_w / 2 - 3, by + 3, 4, 10, arm_col, 2); cv.rect(cx + body_w / 2 - 1, by + 3, 4, 10, arm_col, 2)
    # head
    hy = by - 9 + (0 if dirn != "up" else 0)
    cv.ellipse(cx, hy + 4, 7, 7.5, skin)
    if not zombie and dirn == "up":
        cv.rect(cx - 6, hy, 12, 9, (48, 38, 30, 255), 3)
    elif not zombie:
        cv.rect(cx - 6, hy - 1, 12, 4, (48, 38, 30, 255), 2)
        if dirn == "left":
            cv.rect(cx - 5, hy + 5, 2, 2, (24, 26, 32, 255)); cv.rect(cx - 1, hy + 5, 2, 2, (24, 26, 32, 255))
        elif dirn == "right":
            cv.rect(cx + 3, hy + 5, 2, 2, (24, 26, 32, 255)); cv.rect(cx - 1, hy + 5, 2, 2, (24, 26, 32, 255))
        else:
            cv.rect(cx - 4, hy + 5, 2, 2, (24, 26, 32, 255)); cv.rect(cx + 2, hy + 5, 2, 2, (24, 26, 32, 255))
    else:
        # zombie eyes glow red and jaw torn
        eye = (232, 54, 44, 255) if kind != "old" else (188, 198, 128, 255)
        if dirn == "left":
            cv.rect(cx - 5, hy + 4, 3, 2, eye)
        elif dirn == "right":
            cv.rect(cx + 2, hy + 4, 3, 2, eye)
        elif dirn == "up":
            cv.rect(cx - 4, hy + 1, 8, 3, (40, 46, 34, 255))
        else:
            cv.rect(cx - 4, hy + 4, 3, 2, eye); cv.rect(cx + 2, hy + 4, 3, 2, eye)
            cv.rect(cx - 2, hy + 9, 5, 2, (96, 22, 22, 255))
        if kind == "fresh":
            cv.rect(cx + 3, hy + 8, 3, 3, (150, 22, 26, 200))
    if kind == "brute":
        cv.rect(cx - 13, by + 1, 4, 12, (64, 86, 58, 255), 2); cv.rect(cx + 9, by + 1, 4, 12, (64, 86, 58, 255), 2)
    if kind == "runner":
        cv.rect(cx - 2, by - 2, 4, 4, (188, 52, 42, 220))


def make_characters():
    dirs = ("down", "up", "left", "right")
    for d in dirs:
        for f in (0, 1):
            cv = Canvas(32, 32, (0, 0, 0, 0))
            draw_human(cv, d, f, ((226, 190, 156, 255), (56, 112, 168, 255), (44, 52, 68, 255), (88, 150, 206, 255)), False)
            save(f"Sprites/player_{d}_{f}.bmp", cv)
            cv = Canvas(32, 32, (0, 0, 0, 0))
            draw_human(cv, d, f, ((220, 184, 150, 255), (132, 104, 64, 255), (62, 54, 44, 255), (176, 142, 82, 255)), False)
            save(f"Sprites/survivor_{d}_{f}.bmp", cv)
    zombie_sets = {
        "standard": (((152, 172, 132, 255), (74, 92, 70, 255), (48, 56, 48, 255), (110, 126, 96, 255)), "standard"),
        "runner": (((178, 154, 112, 255), (132, 54, 48, 255), (58, 46, 42, 255), (152, 72, 58, 255)), "runner"),
        "brute": (((120, 150, 100, 255), (66, 84, 60, 255), (42, 50, 40, 255), (92, 112, 78, 255)), "brute"),
        "crawler": (((160, 166, 126, 255), (88, 82, 66, 255), (52, 48, 42, 255), (126, 114, 82, 255)), "crawler"),
        "fresh": (((214, 196, 168, 255), (118, 96, 88, 255), (64, 54, 52, 255), (170, 126, 116, 255)), "fresh"),
        "old": (((112, 134, 106, 255), (62, 66, 58, 255), (38, 42, 38, 255), (86, 96, 78, 255)), "old")
    }
    for key, (palette, kind) in zombie_sets.items():
        for d in dirs:
            for f in (0, 1):
                cv = Canvas(32, 32, (0, 0, 0, 0))
                draw_human(cv, d, f, palette, True, kind)
                save(f"Sprites/zombie_{key}_{d}_{f}.bmp", cv)


def make_props():
    # Tree
    cv = Canvas(40, 48, (0, 0, 0, 0))
    cv.ellipse(20, 44, 12, 3, (0, 0, 0, 80))
    cv.rect(17, 28, 6, 16, (84, 58, 36, 255), 2)
    cv.rect(15, 30, 2, 12, (62, 42, 26, 200))
    for cx, cy, r, col in ((20, 18, 15, (34, 82, 44, 255)), (12, 24, 10, (40, 96, 52, 255)), (28, 24, 10, (38, 90, 48, 255)), (20, 11, 10, (52, 116, 62, 255))):
        cv.ellipse(cx, cy, r, r * 0.9, col)
    cv.ellipse(16, 12, 5, 3, (78, 146, 82, 180))
    save("Sprites/tree.bmp", cv)
    # Crate
    cv = Canvas(32, 32, (0, 0, 0, 0))
    cv.rect(3, 5, 26, 23, (0, 0, 0, 90))
    cv.rect(4, 4, 24, 23, (156, 116, 68, 255), 2)
    cv.rect(6, 6, 20, 19, (122, 88, 50, 255), 1)
    cv.line(6, 7, 26, 24, 3, (100, 70, 38, 255)); cv.line(26, 7, 6, 24, 3, (100, 70, 38, 255))
    for nx, ny in ((7, 6), (24, 6), (7, 22), (24, 22)):
        cv.rect(nx, ny, 2, 2, (212, 206, 188, 255))
    cv.rect(12, 12, 8, 6, (72, 54, 34, 255), 1)
    save("Sprites/crate.bmp", cv)
    # Bed
    cv = Canvas(32, 32, (0, 0, 0, 0))
    cv.rect(2, 12, 28, 16, (0, 0, 0, 80), 4)
    cv.rect(3, 8, 26, 20, (120, 86, 54, 255), 4)
    cv.rect(5, 13, 22, 13, (166, 78, 84, 255), 3)
    cv.rect(6, 9, 10, 7, (232, 226, 210, 255), 3)
    cv.rect(5, 13, 22, 3, (198, 110, 112, 200), 1)
    save("Sprites/bed.bmp", cv)
    # Generator
    cv = Canvas(32, 32, (0, 0, 0, 0))
    cv.rect(4, 8, 24, 18, (0, 0, 0, 90), 3)
    cv.rect(4, 7, 24, 18, (112, 122, 72, 255), 3)
    cv.rect(7, 10, 9, 10, (62, 68, 46, 255), 2)
    cv.rect(18, 10, 7, 5, (222, 208, 92, 255), 1)
    cv.rect(18, 18, 7, 2, (54, 58, 42, 255))
    cv.rect(26, 12, 4, 6, (84, 90, 84, 255), 1)
    cv.ellipse(12, 24, 2, 2, (216, 60, 52, 255))
    save("Sprites/generator.bmp", cv)
    # Corpse
    cv = Canvas(40, 28, (0, 0, 0, 0))
    cv.ellipse(20, 19, 18, 6, (74, 14, 18, 180))
    cv.ellipse(17, 15, 12, 5, (70, 84, 60, 255))
    cv.ellipse(28, 12, 5, 5, (124, 136, 108, 255))
    cv.rect(8, 17, 8, 3, (112, 92, 66, 255), 1)
    cv.rect(15, 10, 6, 3, (52, 44, 38, 255), 1)
    save("Sprites/corpse.bmp", cv)
    # Loot bag
    cv = Canvas(24, 24, (0, 0, 0, 0))
    cv.ellipse(12, 13, 9, 8, (0, 0, 0, 80))
    cv.ellipse(12, 11, 8, 7, (218, 178, 86, 255))
    cv.rect(8, 4, 8, 5, (192, 148, 66, 255), 2)
    cv.line(9, 6, 15, 6, 2, (98, 70, 32, 255))
    cv.ellipse(9, 9, 3, 2, (252, 226, 150, 180))
    save("Sprites/loot_bag.bmp", cv)


def make_vehicle(name, length, body, stripe=None, kind="car"):
    cv = Canvas(96, 48, (0, 0, 0, 0))
    y = 8; h = 32
    cv.rect(5, y + 4, 86, h, (0, 0, 0, 95), 10)
    if kind == "truck":
        cv.rect(4, y + 2, 58, h - 4, body, 5)
        cv.rect(62, y + 4, 28, h - 8, (84, 102, 118, 255), 4)
        cv.rect(70, y + 8, 14, h - 16, (154, 202, 226, 255), 3)
        cv.rect(60, y + 5, 4, h - 10, (42, 46, 52, 255))
    else:
        cv.rect(4, y, 88, h, body, 12)
        if stripe: cv.rect(8, y + h * 0.42, 80, 6, stripe, 2)
        cabin = 26 if kind in ("car", "police") else 34
        cx = 32 if kind != "van" else 26
        cv.rect(cx, y + 5, cabin, h - 10, (40, 58, 72, 255), 6)
        cv.rect(cx + 3, y + 8, cabin - 6, h - 16, (132, 190, 216, 255), 4)
        if kind == "police":
            cv.rect(38, y - 3, 14, 5, (228, 70, 66, 255), 2); cv.rect(48, y - 3, 14, 5, (70, 120, 230, 255), 2)
        if kind == "ambulance":
            cv.rect(26, y + 13, 22, 6, (204, 58, 54, 255), 1)
            cv.rect(33, y + 8, 6, 16, (204, 58, 54, 255), 1)
        if kind == "pickup":
            cv.rect(6, y + 3, 22, h - 6, (74, 60, 46, 255), 3)
            for tx in range(10, 26, 6): cv.rect(tx, y + 7, 2, h - 14, (52, 42, 32, 200))
    # wheels
    for wx in (16, 72):
        cv.rect(wx, 3, 13, 7, (22, 24, 28, 255), 2)
        cv.rect(wx, 39, 13, 7, (22, 24, 28, 255), 2)
    # headlights / tail
    cv.rect(90, 10, 3, 7, (255, 240, 172, 255), 1); cv.rect(90, 31, 3, 7, (255, 240, 172, 255), 1)
    cv.rect(3, 10, 3, 6, (214, 68, 60, 255), 1); cv.rect(3, 32, 3, 6, (214, 68, 60, 255), 1)
    save(f"Sprites/vehicle_{name}.bmp", cv)


def make_vehicles():
    make_vehicle("car", 96, (132, 82, 62, 255), None, "car")
    make_vehicle("van", 96, (168, 176, 180, 255), (88, 130, 158, 255), "van")
    make_vehicle("pickup", 96, (96, 132, 96, 255), None, "pickup")
    make_vehicle("ambulance", 96, (236, 238, 236, 255), (204, 58, 54, 255), "ambulance")
    make_vehicle("police", 96, (42, 62, 108, 255), (226, 228, 232, 255), "police")
    make_vehicle("truck", 96, (84, 96, 108, 255), None, "truck")


# ---------------------------------------------------------------------------
# Audio
# ---------------------------------------------------------------------------

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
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


def noise(dur, vol=0.22, seed=1, decay=0.68):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * (1.0 - decay) + last * decay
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
    wav_write("Audio/sfx_button.wav", tone(680, 920, 0.05, 0.22, "sine"))
    wav_write("Audio/sfx_step.wav", mix_tracks(noise(0.06, 0.12, 3, 0.8), tone(110, 80, 0.05, 0.10, "tri")))
    wav_write("Audio/sfx_hit.wav", mix_tracks(tone(150, 55, 0.18, 0.4, "tri"), noise(0.16, 0.32, 5, 0.5)))
    wav_write("Audio/sfx_gunshot.wav", mix_tracks(noise(0.26, 0.6, 9, 0.25), tone(180, 40, 0.22, 0.34, "square")))
    wav_write("Audio/sfx_zombie.wav", mix_tracks(tone(96, 64, 0.55, 0.28, "saw", 0.08), noise(0.4, 0.16, 11, 0.85)))
    wav_write("Audio/sfx_pickup.wav", seq(tone(520, 520, 0.06, 0.2, "sine"), tone(780, 780, 0.08, 0.22, "sine")))
    wav_write("Audio/sfx_build.wav", seq(tone(220, 160, 0.08, 0.3, "tri"), noise(0.05, 0.2, 4), tone(240, 170, 0.08, 0.28, "tri")))
    wav_write("Audio/sfx_craft.wav", seq(tone(360, 520, 0.08, 0.24, "tri"), tone(520, 760, 0.1, 0.24, "sine")))
    wav_write("Audio/sfx_eat.wav", seq(noise(0.07, 0.25, 21, 0.5), noise(0.07, 0.22, 22, 0.5)))
    wav_write("Audio/sfx_drink.wav", seq(tone(260, 320, 0.09, 0.2, "sine"), tone(300, 360, 0.09, 0.2, "sine")))
    wav_write("Audio/sfx_door.wav", mix_tracks(tone(170, 130, 0.28, 0.26, "tri", 0.05), noise(0.2, 0.12, 14, 0.8)))
    wav_write("Audio/sfx_vehicle.wav", mix_tracks(tone(72, 96, 0.5, 0.24, "saw", 0.15), tone(144, 190, 0.5, 0.1, "square", 0.15)))
    wav_write("Audio/sfx_radio.wav", mix_tracks(noise(0.22, 0.18, 31, 0.55), tone(880, 880, 0.12, 0.14, "sine")))
    wav_write("Audio/sfx_death.wav", mix_tracks(tone(320, 70, 0.75, 0.36, "tri"), noise(0.35, 0.2, 17, 0.6)))
    wav_write("Audio/sfx_heal.wav", seq(tone(523, 523, 0.1, 0.18, "sine"), tone(659, 659, 0.1, 0.2, "sine"), tone(784, 784, 0.18, 0.22, "sine")))
    wav_write("Audio/sfx_levelup.wav", seq(tone(440, 440, 0.08, 0.2, "square"), tone(554, 554, 0.08, 0.2, "square"), tone(659, 659, 0.08, 0.2, "square"), tone(880, 880, 0.2, 0.22, "sine")))

    def ambient(name, bpm, bass, chords, melody, kind):
        beat = 60.0 / bpm
        total = int(8 * beat * RATE)
        out = [0.0] * total
        for ci, chord in enumerate(chords):
            start = int(ci * 2 * beat * RATE)
            for note in chord:
                tr = tone(note, note, 2 * beat, 0.033, "sine", 0.35)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v
            for bi in range(2):
                btr = tone(bass[ci], bass[ci], beat, 0.09, "tri", 0.03)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(btr):
                    if st + i < total: out[st + i] += v
            for mi, note in enumerate(melody[ci]):
                st = start + int(mi * 0.5 * beat * RATE)
                mtr = tone(note, note, 0.5 * beat, 0.05, kind, 0.03)
                for i, v in enumerate(mtr):
                    if st + i < total: out[st + i] += v
        wav_write("Audio/" + name, out)

    ambient("music_menu.wav", 70, [98.0, 87.3, 98.0, 110.0], [[146.8, 174.6, 220.0], [130.8, 164.8, 196.0], [146.8, 174.6, 220.0], [146.8, 185.0, 220.0]],
            [[293.7, 349.2, 440.0, 349.2], [261.6, 329.6, 392.0, 329.6], [293.7, 349.2, 440.0, 523.3], [293.7, 370.0, 440.0, 349.2]], "tri")
    ambient("music_game.wav", 64, [73.4, 73.4, 82.4, 65.4], [[146.8, 174.6, 220.0], [146.8, 174.6, 246.9], [164.8, 196.0, 246.9], [130.8, 164.8, 196.0]],
            [[293.7, 293.7, 349.2, 329.6], [293.7, 261.6, 246.9, 293.7], [329.6, 293.7, 246.9, 220.0], [261.6, 293.7, 329.6, 293.7]], "sine")


def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_characters(); make_props(); make_vehicles(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Project Z assets generated:", count)


if __name__ == "__main__":
    main()
