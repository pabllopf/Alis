#!/usr/bin/env python3
"""Generate original Pac-Man: The Maze Master sprites, backgrounds and synthesized audio."""
from __future__ import annotations
import math, os, random, struct, wave, sys
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, hexc, shade, mix, clamp

_orig_blend = Canvas.blend
def _blend_rgba(self, x, y, c, cov=1.0):
    if len(c) == 3:
        c = (c[0], c[1], c[2], 255)
    _orig_blend(self, x, y, c, cov)
Canvas.blend = _blend_rgba

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "PacMan", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

def save(rel, cv):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cv.save(path)

def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.22)))

def fillpoly(cv, pts, col):
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
    x0, x1 = max(0, int(min(xs)) - 1), min(cv.w - 1, int(max(xs)) + 1)
    y0, y1 = max(0, int(min(ys)) - 1), min(cv.h - 1, int(max(ys)) + 1)
    n = len(pts)
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px, py = x + 0.5, y + 0.5
            inside = False
            j = n - 1
            for i in range(n):
                xi, yi = pts[i]; xj, yj = pts[j]
                if ((yi > py) != (yj > py)) and (px < (xj - xi) * (py - yi) / (yj - yi + 1e-12) + xi):
                    inside = not inside
                j = i
            if inside:
                cv.blend(x, y, col, 1.0)

def draw_pac(cv, direction, mouth_half, radius=29.0, alpha=255):
    angles = {"right": 0.0, "down": math.pi / 2, "left": math.pi, "up": -math.pi / 2}
    d = angles[direction]
    cx = cy = 31.5
    for y in range(cv.h):
        for x in range(cv.w):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            dist = math.hypot(dx, dy)
            if dist > radius or dist < radius - 1.2:
                if dist > radius:
                    continue
            if dist > radius:
                continue
            if mouth_half > 0.01 and dist > 1.5:
                ang = math.atan2(dy, dx)
                diff = abs((ang - d + math.pi) % TAU - math.pi)
                if diff < mouth_half:
                    continue
            edge = clamp((radius - dist) / 1.2)
            col = (255, 226, 42, int(alpha * edge))
            if dist > radius - 3:
                col = (255, 252, 176, int(alpha * edge))
            cv.blend(x, y, col, 1.0)
    # small highlight
    if radius > 12 and alpha > 100:
        cv.ellipse(cx - radius * 0.32, cy - radius * 0.34, radius * 0.16, radius * 0.12, (255, 255, 214, int(alpha * 0.75)))

def draw_ghost_body(cv, color, frame=0, alpha=255):
    pts = []
    # left side and dome
    for i in range(31):
        a = math.pi + i * math.pi / 30.0
        pts.append((31.5 + math.cos(a) * 23.0, 25.0 + math.sin(a) * 21.0))
    pts.append((54.5, 52.0))
    # wavy feet
    foot_y = 55.0 if frame == 0 else 57.0
    notch = 8.0
    pts.append((54.5, foot_y))
    pts.append((43.5, 47.0 + (2.0 if frame else 0.0)))
    pts.append((32.0, foot_y))
    pts.append((21.0, 47.0 + (2.0 if frame else 0.0)))
    pts.append((9.5, foot_y))
    pts.append((9.5, 52.0))
    fillpoly(cv, pts, color + (alpha,))

def draw_ghost_eyes(cv, direction, frightened=False, blink=False, eyes_only=False, alpha=255):
    dx = {"right": 2.6, "left": -2.6, "up": 0.0, "down": 0.0}[direction]
    dy = {"right": 0.0, "left": 0.0, "up": -2.5, "down": 2.5}[direction]
    if frightened:
        eye_col = (255, 72, 72, alpha) if blink else (246, 246, 255, alpha)
        for ex in (22, 42):
            cv.ellipse(ex, 25, 4.2, 4.2, eye_col)
        mouth = (255, 72, 72, alpha) if blink else (246, 246, 255, alpha)
        pts = [(17, 40), (22, 35), (27, 40), (32, 35), (37, 40), (42, 35), (47, 40)]
        for a, b in zip(pts, pts[1:]):
            cv.line(a[0], a[1], b[0], b[1], 2.4, mouth)
        return
    for ex in (22, 42):
        cv.ellipse(ex, 25, 7.0, 8.5, (246, 248, 255, alpha))
        cv.ellipse(ex + dx, 25 + dy, 3.4, 3.8, (32, 74, 214, alpha))
        cv.ellipse(ex + dx - 1.0, 25 + dy - 1.2, 1.2, 1.2, (255, 255, 255, alpha))

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(6, 6, 244, 244, (0, 0, 0, 0), 40, ((12, 16, 44, 255), (2, 3, 10, 255)))
    glow(cv, 128, 128, 118, (46, 90, 255, 160))
    for y in range(3):
        for x in range(3):
            cv.rect(42 + x * 58, 42 + y * 58, 52, 52, (16, 24, 64, 255), 8)
            cv.rect(42 + x * 58, 42 + y * 58, 52, 52, (0, 0, 0, 0), 8)
    # Mini maze lines
    for y in (48, 102, 156, 210):
        for x in (48, 102, 156, 210):
            cv.line(x, y, x + 30, y, 4, (44, 92, 255, 255))
            cv.line(x, y, x, y + 24, 4, (44, 92, 255, 255))
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(6, 6, 244, 244, (0, 0, 0, 0), 40, ((14, 18, 50, 255), (3, 4, 12, 255)))
    glow(cv, 128, 128, 125, (44, 92, 255, 150))
    for i in range(6):
        for j in range(6):
            cv.rect(40 + i * 30, 40 + j * 30, 26, 26, (14, 24, 64, 255), 5)
    # Pac
    glow(cv, 96, 122, 62, (255, 226, 42, 170))
    for y in range(256):
        for x in range(256):
            dx, dy = x + 0.5 - 96, y + 0.5 - 122
            dist = math.hypot(dx, dy)
            if dist > 50: continue
            ang = math.atan2(dy, dx)
            if abs((ang + math.pi) % TAU - math.pi) > 0.01:
                pass
            diff = abs((ang - 0.0 + math.pi) % TAU - math.pi)
            if diff < 0.62: continue
            edge = clamp((50 - dist) / 2.0)
            cv.blend(x, y, (255, 226, 42, int(255 * edge)), 1.0)
    cv.ellipse(82, 106, 8, 6, (255, 255, 214, 210))
    # Ghost
    col = (255, 84, 112)
    pts = [(132, 176), (132, 118)]
    for i in range(31):
        a = math.pi + i * math.pi / 30.0
        pts.append((164 + math.cos(a) * 32, 106 + math.sin(a) * 30))
    pts += [(196, 118), (196, 176), (178, 166), (164, 176), (150, 166), (132, 176)]
    fillpoly(cv, pts, col + (255,))
    for ex in (150, 178):
        cv.ellipse(ex, 112, 9, 11, (246, 248, 255, 255))
        cv.ellipse(ex + 2, 112, 4.2, 4.8, (32, 74, 214, 255))
    cv.rect(70, 200, 116, 18, (0, 0, 0, 0), 8, ((78, 196, 255, 255), (40, 92, 236, 255)))
    save("app.bmp", cv)

def make_background():
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((6, 8, 24, 255), (0, 0, 4, 255)))
    glow(cv, 60, 30, 130, (24, 56, 180, 80))
    glow(cv, 270, 150, 140, (70, 30, 150, 60))
    for y in range(0, 180, 20):
        for x in range(0, 320, 20):
            if (x // 20 + y // 20) % 2 == 0:
                cv.rect(x + 4, y + 4, 12, 12, (18, 36, 98, 28), 2)
    rng = random.Random(77)
    for i in range(50):
        cv.rect(rng.randrange(0, 320), rng.randrange(0, 180), 1, 1, (200, 220, 255, rng.randrange(40, 150)), 0)
    save("Backgrounds/bg_arcade.bmp", cv)

def make_pellets_and_fruits():
    cv = Canvas(16, 16, (0, 0, 0, 0)); glow(cv, 8, 8, 7, (255, 214, 150, 190)); cv.ellipse(8, 8, 3.6, 3.6, (255, 236, 196, 255)); save("Sprites/pellet.bmp", cv)
    cv = Canvas(32, 32, (0, 0, 0, 0)); glow(cv, 16, 16, 15, (255, 206, 96, 230)); cv.ellipse(16, 16, 9, 9, (255, 228, 146, 255)); cv.ellipse(16, 16, 5.5, 5.5, (255, 252, 224, 255)); save("Sprites/power_pellet.bmp", cv)

    def fruit(name, fn):
        cv = Canvas(64, 64, (0, 0, 0, 0)); fn(cv); save("Sprites/fruit_" + name + ".bmp", cv)

    def cherry(cv):
        cv.ellipse(20, 42, 12, 12, (238, 42, 62, 255)); cv.ellipse(45, 44, 12, 12, (220, 32, 54, 255))
        cv.ellipse(16, 38, 4, 4, (255, 160, 170, 210)); cv.ellipse(41, 40, 4, 4, (255, 150, 160, 200))
        cv.line(20, 32, 32, 12, 3, (74, 178, 82, 255)); cv.line(45, 34, 36, 12, 3, (74, 178, 82, 255)); cv.line(28, 14, 46, 10, 3, (112, 218, 104, 255))
    def strawberry(cv):
        fillpoly(cv, [(32, 54), (12, 30), (16, 16), (32, 20), (48, 16), (52, 30)], (238, 46, 70, 255))
        fillpoly(cv, [(22, 16), (28, 8), (32, 14), (38, 6), (42, 16), (32, 20)], (70, 188, 84, 255))
        for x, y in ((22, 28), (34, 24), (42, 32), (28, 40)): cv.ellipse(x, y, 2, 2, (255, 220, 160, 255))
    def orange(cv):
        cv.ellipse(32, 34, 22, 21, (250, 150, 34, 255)); cv.ellipse(24, 26, 6, 5, (255, 206, 112, 200))
        cv.line(32, 14, 34, 8, 3, (82, 160, 64, 255)); cv.ellipse(42, 12, 8, 4, (90, 190, 82, 255))
    def apple(cv):
        cv.ellipse(24, 36, 15, 17, (226, 42, 54, 255)); cv.ellipse(42, 36, 15, 17, (210, 32, 46, 255))
        cv.ellipse(19, 28, 4, 6, (255, 166, 166, 190)); cv.line(33, 22, 36, 10, 3, (112, 78, 40, 255)); cv.ellipse(44, 14, 7, 4, (94, 190, 84, 255))
    def melon(cv):
        cv.ellipse(32, 36, 24, 20, (74, 192, 92, 255))
        for i in range(5):
            cv.line(14 + i * 9, 22, 20 + i * 7, 52, 2, (186, 238, 126, 210))
        cv.line(32, 18, 36, 10, 3, (92, 152, 66, 255)); cv.ellipse(44, 12, 7, 4, (120, 210, 96, 255))
    def galaxian(cv):
        fillpoly(cv, [(32, 8), (42, 28), (32, 24), (22, 28)], (82, 226, 255, 255))
        fillpoly(cv, [(20, 26), (8, 50), (30, 42)], (255, 214, 64, 255)); fillpoly(cv, [(44, 26), (56, 50), (34, 42)], (255, 214, 64, 255))
        cv.ellipse(32, 36, 8, 10, (255, 76, 132, 255)); cv.ellipse(32, 30, 4, 4, (255, 246, 200, 255))
    def bell(cv):
        cv.ellipse(32, 28, 20, 18, (250, 206, 62, 255)); fillpoly(cv, [(12, 30), (52, 30), (56, 48), (8, 48)], (246, 196, 48, 255))
        cv.rect(8, 46, 48, 6, (255, 226, 112, 255), 3); cv.ellipse(32, 55, 6, 5, (224, 162, 32, 255)); cv.ellipse(26, 20, 5, 7, (255, 240, 164, 200))
    def key(cv):
        cv.ellipse(32, 18, 12, 12, (250, 214, 76, 255)); cv.ellipse(32, 18, 5.5, 5.5, (0, 0, 0, 0))
        cv.rect(29, 28, 6, 28, (246, 204, 60, 255), 2); cv.rect(35, 42, 10, 5, (246, 204, 60, 255), 1); cv.rect(35, 51, 12, 6, (246, 204, 60, 255), 1)
    fruit("cherry", cherry); fruit("strawberry", strawberry); fruit("orange", orange); fruit("apple", apple)
    fruit("melon", melon); fruit("galaxian", galaxian); fruit("bell", bell); fruit("key", key)

def make_pac():
    dirs = ("right", "left", "up", "down")
    half = (0.02, 0.28, 0.62, 0.28)
    for d in dirs:
        for f in range(4):
            cv = Canvas(64, 64, (0, 0, 0, 0))
            draw_pac(cv, d, half[f], 29.0)
            save("Sprites/pac_" + d + "_" + str(f) + ".bmp", cv)
    for f in range(8):
        cv = Canvas(64, 64, (0, 0, 0, 0))
        radius = 29.0 if f < 6 else 22.0
        alpha = 255 if f < 6 else (150 if f == 6 else 80)
        mouth = 0.02 + f * 0.34
        draw_pac(cv, "up", min(math.pi * 0.97, mouth), radius, alpha)
        save("Sprites/pac_death_" + str(f) + ".bmp", cv)

def make_ghosts():
    colors = {"blinky": (255, 54, 62), "pinky": (255, 156, 220), "inky": (62, 224, 246), "clyde": (255, 164, 54)}
    dirs = ("right", "left", "up", "down")
    for name, col in colors.items():
        for d in dirs:
            for f in range(2):
                cv = Canvas(64, 64, (0, 0, 0, 0))
                draw_ghost_body(cv, col, f)
                draw_ghost_eyes(cv, d, False, False, False)
                save("Sprites/ghost_" + name + "_" + d + "_" + str(f) + ".bmp", cv)
    for f in range(2):
        cv = Canvas(64, 64, (0, 0, 0, 0)); draw_ghost_body(cv, (42, 82, 232), f); draw_ghost_eyes(cv, "right", True, False, False); save("Sprites/ghost_frightened_" + str(f) + ".bmp", cv)
        cv = Canvas(64, 64, (0, 0, 0, 0)); draw_ghost_body(cv, (246, 246, 255), f); draw_ghost_eyes(cv, "right", True, True, False); save("Sprites/ghost_frightened_blink_" + str(f) + ".bmp", cv)
    for d in dirs:
        cv = Canvas(64, 64, (0, 0, 0, 0)); draw_ghost_eyes(cv, d, False, False, True); save("Sprites/ghost_eyes_" + d + ".bmp", cv)

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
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

def noise(dur, vol=0.22, seed=1):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * 0.35 + last * 0.65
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
    wav_write("Audio/sfx_chomp1.wav", tone(360, 220, 0.07, 0.26, "square"))
    wav_write("Audio/sfx_chomp2.wav", tone(220, 360, 0.07, 0.26, "square"))
    wav_write("Audio/sfx_power.wav", seq(tone(220, 440, 0.12, 0.26, "tri"), tone(440, 660, 0.12, 0.28, "tri"), tone(660, 880, 0.16, 0.26, "sine")))
    wav_write("Audio/sfx_ghost_eaten.wav", seq(tone(440, 660, 0.08, 0.28, "square"), tone(660, 880, 0.08, 0.28, "square"), tone(880, 1320, 0.14, 0.28, "sine")))
    wav_write("Audio/sfx_fruit.wav", seq(tone(660, 660, 0.09, 0.26, "sine"), tone(880, 880, 0.09, 0.26, "sine"), tone(1180, 1180, 0.2, 0.28, "sine")))
    wav_write("Audio/sfx_death.wav", mix_tracks(tone(620, 80, 0.9, 0.32, "tri"), noise(0.35, 0.18, 5)))
    wav_write("Audio/sfx_extra_life.wav", seq(tone(523, 523, 0.1, 0.26, "square"), tone(659, 659, 0.1, 0.26, "square"), tone(784, 784, 0.1, 0.26, "square"), tone(1047, 1047, 0.26, 0.28, "sine")))
    wav_write("Audio/sfx_level_start.wav", seq(tone(392, 392, 0.12, 0.26, "square"), tone(523, 523, 0.12, 0.26, "square"), tone(659, 659, 0.12, 0.26, "square"), tone(784, 784, 0.12, 0.28, "square"), tone(659, 659, 0.1, 0.24, "square"), tone(1047, 1047, 0.3, 0.3, "sine")))
    wav_write("Audio/sfx_game_over.wav", seq(tone(392, 392, 0.2, 0.28, "square"), tone(330, 330, 0.2, 0.28, "square"), tone(262, 262, 0.2, 0.28, "square"), tone(196, 130, 0.55, 0.32, "tri")))
    wav_write("Audio/sfx_button.wav", tone(780, 980, 0.045, 0.22, "sine"))
    wav_write("Audio/sfx_level_complete.wav", seq(tone(523, 523, 0.1, 0.26, "square"), tone(659, 659, 0.1, 0.26, "square"), tone(784, 784, 0.1, 0.26, "square"), tone(1047, 1047, 0.16, 0.28, "square"), tone(1319, 1319, 0.3, 0.3, "sine")))

    def music(name, bpm, bass, chords, melody, kind):
        beat = 60.0 / bpm
        total = int(8 * beat * RATE)
        out = [0.0] * total
        for ci, chord in enumerate(chords):
            start = int(ci * 2 * beat * RATE)
            for note in chord:
                tr = tone(note, note, 2 * beat, 0.045, "sine", 0.15)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v * (0.72 if i < RATE * 0.6 else 0.42)
            for bi in range(2):
                tr = tone(bass[ci], bass[ci], beat, 0.14, "tri", 0.02)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
            for mi, note in enumerate(melody[ci]):
                st = start + int(mi * 0.5 * beat * RATE)
                tr = tone(note, note, 0.5 * beat, 0.07, kind, 0.02)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
        wav_write("Audio/" + name, out)

    music("music_intro.wav", 84, [130.8, 110.0, 98.0, 110.0], [[261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [220.0, 261.6, 329.6]],
          [[392, 494, 587, 494], [440, 523, 659, 523], [392, 494, 587, 659], [440, 523, 659, 784]], "square")
    music("music_game.wav", 76, [98.0, 98.0, 110.0, 130.8], [[196.0, 246.9, 293.7], [196.0, 246.9, 293.7], [220.0, 261.6, 329.6], [261.6, 329.6, 392.0]],
          [[392, 349.2, 392, 440], [392, 349.2, 329.6, 293.7], [329.6, 392, 440, 392], [392, 329.6, 293.7, 392]], "tri")

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_background(); make_pellets_and_fruits(); make_pac(); make_ghosts(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Pac-Man Maze Master assets generated:", count)

if __name__ == "__main__":
    main()
