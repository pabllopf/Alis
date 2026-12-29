#!/usr/bin/env python3
"""Generate original chess pieces, board themes, icons, backgrounds, sound effects and ambient music."""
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
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Grandmaster_Chess", "src", "Assets")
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
    x0, x1 = max(0, int(min(xs))), min(cv.w - 1, int(max(xs)))
    y0, y1 = max(0, int(min(ys))), min(cv.h - 1, int(max(ys)))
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

def outline(cv, pts, width, col, closed=True):
    for i in range(len(pts) - (0 if closed else 1)):
        a = pts[i]; b = pts[(i + 1) % len(pts)]
        cv.line(a[0], a[1], b[0], b[1], width, col)

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(6, 6, 244, 244, (0, 0, 0, 0), 38, ((30, 24, 18, 255), (8, 8, 12, 255)))
    for i in range(4):
        for j in range(4):
            light = (i + j) % 2 == 0
            cv.rect(58 + i * 35, 72 + j * 35, 35, 35, (236, 216, 176, 255) if light else (116, 78, 48, 255), 0)
    cv.rect(54, 68, 144, 144, (0, 0, 0, 0), 4)
    cv.rect(54, 68, 144, 144, (0, 0, 0, 0), 4)
    for k in range(4):
        cv.rect(54, 68 + k * 35, 144, 2, (28, 20, 14, 255), 0)
    for k in range(4):
        cv.rect(54 + k * 35, 68, 2, 144, (28, 20, 14, 255), 0)
    glow(cv, 128, 140, 75, (244, 194, 86, 110))
    # Crown and king silhouette.
    fillpoly(cv, [(104, 184), (96, 116), (114, 138), (128, 94), (142, 138), (160, 116), (152, 184)], (246, 206, 106, 255))
    outline(cv, [(104, 184), (96, 116), (114, 138), (128, 94), (142, 138), (160, 116), (152, 184)], 4, (74, 44, 20, 255))
    cv.ellipse(128, 178, 30, 10, (246, 206, 106, 255))
    cv.rect(120, 66, 16, 46, (250, 224, 144, 255), 4)
    cv.rect(106, 78, 44, 14, (250, 224, 144, 255), 4)
    save("app.bmp", cv)

def make_backgrounds():
    themes = {
        "wood": ((44, 30, 18), (58, 38, 22), (224, 172, 86), (90, 58, 32)),
        "marble": ((48, 56, 68), (70, 80, 92), (188, 214, 238), (96, 108, 122)),
        "dark": ((16, 18, 30), (24, 28, 42), (255, 190, 88), (56, 62, 84)),
        "blue": ((8, 24, 52), (12, 40, 78), (86, 196, 255), (30, 70, 118)),
        "emerald": ((8, 34, 24), (14, 52, 36), (118, 226, 162), (30, 86, 60)),
        "gold": ((30, 14, 36), (48, 22, 50), (244, 194, 86), (86, 48, 82)),
    }
    for name, (a, b, accent, pattern) in themes.items():
        cv = Canvas(320, 180, (0, 0, 0, 0))
        cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, (a + (255,), b + (255,)))
        glow(cv, 52, 38, 120, accent + (66,))
        glow(cv, 262, 148, 130, pattern + (95,))
        for r in range(6):
            for c in range(10):
                if (r + c) % 2 == 0:
                    cv.rect(c * 34 + 6, r * 32 + 4, 28, 26, pattern + (20,), 2)
        for i in range(22):
            rng = random.Random(100 + i)
            x, y = rng.randrange(0, 320), rng.randrange(0, 180)
            cv.rect(x, y, 2, 2, (255, 245, 220, 65), 0)
        cv.rect(0, 0, 320, 16, (0, 0, 0, 95))
        cv.line(0, 164, 320, 164, 2, accent + (45,))
        save("Backgrounds/bg_" + name + ".bmp", cv)
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((14, 14, 24, 255), (4, 5, 10, 255)))
    glow(cv, 250, 64, 155, (224, 168, 74, 72))
    glow(cv, 70, 150, 125, (66, 122, 188, 62))
    for r in range(8):
        for c in range(14):
            if (r + c) % 2 == 0:
                cv.rect(c * 30 - 60, r * 28 + 4, 28, 26, (236, 220, 186, 15), 2)
            elif (r * 7 + c * 3) % 17 == 0:
                cv.rect(c * 30 - 60, r * 28 + 4, 28, 26, (224, 168, 74, 26), 2)
    save("Backgrounds/bg_menu.bmp", cv)

def board_tiles():
    cols = {
        "wood": ((238, 217, 181), (154, 104, 62), (92, 58, 32)),
        "marble": ((238, 238, 234), (126, 136, 148), (74, 86, 102)),
        "dark": ((132, 144, 160), (58, 66, 84), (26, 30, 44)),
        "blue": ((214, 230, 246), (72, 114, 164), (24, 48, 82)),
        "emerald": ((226, 236, 218), (76, 124, 92), (24, 62, 42)),
        "gold": ((246, 232, 200), (122, 82, 128), (58, 30, 58)),
    }
    for name, (light, dark, edge) in cols.items():
        cv = Canvas(160, 160, (0, 0, 0, 0))
        for r in range(2):
            for c in range(2):
                col = light if (r + c) % 2 == 0 else dark
                cv.rect(c * 80, r * 80, 80, 80, col + (255,), 0)
                cv.rect(c * 80 + 3, r * 80 + 3, 74, 74, (0, 0, 0, 0), 3)
        cv.rect(0, 0, 160, 160, (0, 0, 0, 0), 0)
        for k in range(4):
            cv.line(0, k * 40, 160, k * 40, 1, edge + (28,))
            cv.line(k * 40, 0, k * 40, 160, 1, edge + (28,))
        save("Boards/board_" + name + ".bmp", cv)

def make_pieces():
    light_fill, light_hi, light_line = (248, 242, 226), (255, 252, 244), (46, 38, 34)
    dark_fill, dark_hi, dark_line = (38, 40, 50), (86, 90, 108), (206, 178, 126)
    for color in ("white", "black"):
        fill = light_fill if color == "white" else dark_fill
        hi = light_hi if color == "white" else dark_hi
        line = light_line if color == "white" else dark_line
        for kind in ("pawn", "knight", "bishop", "rook", "queen", "king"):
            cv = Canvas(128, 128, (0, 0, 0, 0))
            cv.ellipse(64, 112, 43, 8, (0, 0, 0, 70))
            def base():
                cv.rect(26, 99, 76, 14, fill, 6)
                cv.rect(32, 95, 64, 8, fill, 4)
                cv.ellipse(48, 103, 3, 3, hi); cv.ellipse(64, 103, 3, 3, hi); cv.ellipse(80, 103, 3, 3, hi)
            if kind == "pawn":
                base()
                body = [(46, 95), (51, 65), (77, 65), (82, 95)]
                fillpoly(cv, body, fill); outline(cv, body, 3, line)
                cv.ellipse(64, 48, 18, 18, fill); cv.ellipse(64, 48, 18, 18, (0, 0, 0, 0))
                for a in range(60):
                    ang = a * TAU / 60
                    cv.ellipse(64 + math.cos(ang) * 17, 48 + math.sin(ang) * 17, 1.6, 1.6, line)
                cv.ellipse(58, 42, 5, 5, hi)
                cv.ellipse(64, 64, 16, 5, fill); cv.ellipse(64, 64, 16, 5, fill)
            elif kind == "rook":
                base()
                body = [(42, 96), (45, 51), (83, 51), (86, 96)]
                fillpoly(cv, body, fill); outline(cv, body, 3, line)
                crown = [(34, 51), (34, 24), (46, 24), (46, 34), (58, 34), (58, 24), (70, 24), (70, 34), (82, 34), (82, 24), (94, 24), (94, 51)]
                fillpoly(cv, crown, fill); outline(cv, crown, 3, line)
                cv.rect(42, 56, 8, 34, hi, 3)
                cv.rect(58, 62, 3, 28, line, 1); cv.rect(70, 62, 3, 28, line, 1)
            elif kind == "knight":
                base()
                head = [(39, 96), (43, 78), (51, 64), (44, 53), (45, 42), (57, 32), (62, 17), (68, 15), (72, 28),
                        (85, 35), (91, 50), (86, 61), (76, 69), (88, 82), (94, 96)]
                fillpoly(cv, head, fill); outline(cv, head, 3, line)
                fillpoly(cv, [(66, 28), (84, 38), (87, 49), (72, 39), (64, 41)], fill)
                cv.ellipse(73, 39, 4, 4, line); cv.ellipse(74, 38, 1.5, 1.5, hi)
                cv.line(49, 47, 57, 41, 3, line); cv.line(63, 20, 65, 15, 4, line)
                cv.line(76, 74, 87, 87, 4, hi)
            elif kind == "bishop":
                base()
                body = [(46, 96), (53, 66), (75, 66), (82, 96)]
                fillpoly(cv, body, fill); outline(cv, body, 3, line)
                mitre = [(64, 18), (81, 40), (77, 62), (51, 62), (47, 40)]
                fillpoly(cv, mitre, fill); outline(cv, mitre, 3, line)
                cv.ellipse(64, 14, 6, 6, fill); cv.ellipse(64, 14, 6, 6, (0, 0, 0, 0))
                for a in range(28):
                    ang = a * TAU / 28
                    cv.ellipse(64 + math.cos(ang) * 5.5, 14 + math.sin(ang) * 5.5, 1.2, 1.2, line)
                cv.line(64, 31, 73, 52, 4, line); cv.line(58, 35, 64, 28, 3, hi)
                cv.ellipse(64, 65, 18, 5, fill); cv.ellipse(43, 68, 2.5, 5, hi)
            elif kind == "queen":
                base()
                body = [(41, 96), (48, 62), (38, 44), (42, 34), (54, 47), (64, 24), (74, 47), (86, 34), (90, 44), (80, 62), (87, 96)]
                fillpoly(cv, body, fill); outline(cv, body, 3, line)
                for cx, cy in ((40, 32), (52, 27), (64, 17), (76, 27), (88, 32)):
                    cv.ellipse(cx, cy, 6, 6, fill)
                    for a in range(20):
                        ang = a * TAU / 20
                        cv.ellipse(cx + math.cos(ang) * 5.5, cy + math.sin(ang) * 5.5, 1.1, 1.1, line)
                for k in range(3):
                    cv.line(54 + k * 10, 56, 54 + k * 10, 82, 2.5, line)
                cv.line(53, 68, 60, 40, 3, hi)
            else:
                base()
                body = [(40, 96), (47, 64), (37, 48), (42, 38), (54, 50), (64, 30), (74, 50), (86, 38), (91, 48), (81, 64), (88, 96)]
                fillpoly(cv, body, fill); outline(cv, body, 3, line)
                cv.rect(60, 8, 8, 28, fill, 2); cv.rect(51, 16, 26, 8, fill, 2)
                cv.rect(60, 8, 8, 28, fill, 2); cv.rect(51, 16, 26, 8, fill, 2)
                cv.rect(61, 9, 2, 25, hi, 1); cv.rect(52, 17, 22, 2, hi, 1)
                cv.line(56, 66, 61, 44, 3, hi); cv.line(64, 58, 64, 84, 3, line); cv.line(72, 58, 72, 84, 3, line)
            # base outline and accents
            if kind != "pawn":
                cv.rect(26, 99, 76, 14, (0, 0, 0, 0), 6)
                cv.line(28, 108, 100, 108, 2, line)
            else:
                cv.line(29, 108, 99, 108, 2, line)
            save("Pieces/" + color + "_" + kind + ".bmp", cv)

def make_icons():
    specs = {
        "eval": (hexc("#e8c060"), "bars"), "clock": (hexc("#6cc8ff"), "clock"), "trophy": (hexc("#ffd060"), "cup"),
        "puzzle": (hexc("#8ee6a6"), "puzzle"), "undo": (hexc("#ff9c72"), "arrow"), "hint": (hexc("#c49cff"), "bulb"),
    }
    for name, (c, kind) in specs.items():
        cv = Canvas(64, 64, (0, 0, 0, 0))
        glow(cv, 32, 32, 30, c + (150,))
        cv.ellipse(32, 32, 23, 23, shade(c, -0.55))
        cv.ellipse(32, 32, 20, 20, (22, 26, 38, 255))
        cv.ellipse(32, 32, 17, 17, (0, 0, 0, 0))
        if kind == "bars":
            for i, h in enumerate((10, 18, 26, 14, 22)):
                cv.rect(18 + i * 6, 44 - h, 4, h, c if i < 3 else (240, 236, 220, 255), 1)
        elif kind == "clock":
            for a in range(40):
                ang = a * TAU / 40
                cv.ellipse(32 + math.cos(ang) * 14, 32 + math.sin(ang) * 14, 1.4, 1.4, c)
            cv.line(32, 32, 32, 21, 3, (250, 248, 236, 255)); cv.line(32, 32, 41, 36, 3, c); cv.ellipse(32, 32, 2.5, 2.5, (255, 255, 255, 255))
        elif kind == "cup":
            cv.rect(22, 17, 20, 18, c, 3); cv.rect(26, 35, 12, 6, shade(c, -0.35), 2); cv.rect(22, 41, 20, 5, c, 2)
            cv.line(22, 21, 16, 21, 3, c); cv.line(16, 21, 17, 29, 3, c); cv.line(42, 21, 48, 21, 3, c); cv.line(48, 21, 47, 29, 3, c)
        elif kind == "puzzle":
            cv.rect(21, 22, 22, 22, (0, 0, 0, 0), 4, (c, shade(c, -0.35)))
            cv.ellipse(22, 28, 5, 5, c); cv.ellipse(42, 37, 5, 5, c); cv.ellipse(34, 21, 5, 5, c); cv.ellipse(28, 45, 5, 5, c)
        elif kind == "arrow":
            cv.line(20, 38, 42, 38, 4, c); cv.line(42, 38, 34, 30, 4, c); cv.line(42, 38, 34, 46, 4, c)
            cv.line(20, 38, 20, 26, 4, (240, 236, 220, 255)); cv.line(20, 26, 14, 26, 4, (240, 236, 220, 255))
        else:
            cv.ellipse(32, 27, 12, 13, c); cv.ellipse(27, 22, 4, 4, (255, 255, 255, 210))
            cv.rect(28, 37, 8, 7, shade(c, -0.4), 2); cv.rect(27, 43, 10, 4, c, 2)
            for a in (0, 45, 90, 135, 180, 225, 270, 315):
                ang = a * TAU / 360
                cv.line(32 + math.cos(ang) * 17, 27 + math.sin(ang) * 17, 32 + math.cos(ang) * 21, 27 + math.sin(ang) * 21, 2, c)
        save("Icons/icon_" + name + ".bmp", cv)

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)

def tone(f0, f1, dur, vol=0.35, kind="sine", attack=0.01):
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
        r = rng.uniform(-1, 1); last = r * 0.3 + last * 0.7
        t = i / max(1, n - 1)
        out.append(last * math.sin(math.pi * t) * vol)
    return out

def pad_to_length(track, length):
    out = list(track)
    if len(out) < length:
        out.extend([0.0] * (length - len(out)))
    return out[:length]

def mix_tracks(*tracks):
    n = max(len(t) for t in tracks)
    out = [0.0] * n
    for tr in tracks:
        for i, v in enumerate(tr): out[i] += v
    return [max(-1.0, min(1.0, v)) for v in out]

def seq(*parts):
    out = []
    for p in parts: out.extend(p)
    return out

def make_audio():
    wav_write("Audio/sfx_select.wav", tone(780, 1040, 0.07, 0.28, "sine"))
    wav_write("Audio/sfx_move.wav", mix_tracks(tone(260, 180, 0.09, 0.3, "tri"), noise(0.05, 0.12, 2)))
    wav_write("Audio/sfx_capture.wav", mix_tracks(tone(190, 90, 0.16, 0.36, "square"), noise(0.14, 0.26, 3)))
    wav_write("Audio/sfx_castle.wav", seq(tone(300, 300, 0.07, 0.26, "tri"), tone(420, 420, 0.08, 0.26, "tri")))
    wav_write("Audio/sfx_promote.wav", seq(tone(440, 440, 0.08, 0.26, "sine"), tone(554, 554, 0.08, 0.26, "sine"), tone(659, 659, 0.08, 0.28, "sine"), tone(880, 880, 0.16, 0.3, "sine")))
    wav_write("Audio/sfx_check.wav", mix_tracks(tone(760, 920, 0.16, 0.32, "sine"), tone(380, 460, 0.16, 0.2, "tri")))
    wav_write("Audio/sfx_checkmate.wav", seq(tone(520, 520, 0.12, 0.28, "sine"), tone(390, 390, 0.12, 0.28, "sine"), tone(260, 260, 0.34, 0.32, "sine")))
    wav_write("Audio/sfx_illegal.wav", mix_tracks(tone(160, 110, 0.15, 0.3, "square"), tone(120, 90, 0.15, 0.18, "square")))
    wav_write("Audio/sfx_clock.wav", seq(tone(1100, 1100, 0.05, 0.3, "square"), tone(1100, 1100, 0.05, 0.22, "square")))
    wav_write("Audio/sfx_victory.wav", seq(tone(523, 523, 0.13, 0.28, "sine"), tone(659, 659, 0.13, 0.28, "sine"), tone(784, 784, 0.13, 0.3, "sine"), tone(1047, 1047, 0.36, 0.34, "sine")))
    wav_write("Audio/sfx_defeat.wav", seq(tone(440, 392, 0.18, 0.28, "sine"), tone(349, 311, 0.18, 0.28, "sine"), tone(262, 196, 0.42, 0.32, "sine")))
    wav_write("Audio/sfx_toggle.wav", tone(620, 820, 0.06, 0.24, "tri"))

    def music(name, bpm, bass, chords, melody, kind):
        beat = 60.0 / bpm
        total = int(8 * beat * RATE)
        out = [0.0] * total
        for ci, chord in enumerate(chords):
            start = int(ci * 2 * beat * RATE)
            dur = 2 * beat
            for note in chord:
                tr = tone(note, note, dur, 0.055, "sine", 0.15)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v * (0.7 if i < RATE * 0.6 else 0.45)
            for bi in range(2):
                tr = tone(bass[ci], bass[ci], beat, 0.14, "tri", 0.02)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
            for mi, note in enumerate(melody[ci]):
                st = start + int(mi * 0.5 * beat * RATE)
                tr = tone(note, note, 0.5 * beat, 0.085, kind, 0.03)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
        wav_write("Audio/" + name, out)

    music("music_menu.wav", 76, [130.8, 110.0, 87.3, 98.0], [[261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [174.6, 220.0, 261.6], [196.0, 246.9, 293.7]],
          [[392, 329.6, 392, 440], [329.6, 293.7, 261.6, 293.7], [261.6, 329.6, 349.2, 261.6], [293.7, 329.6, 392, 493.9]], "sine")
    music("music_train.wav", 88, [110.0, 98.0, 87.3, 98.0], [[220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [174.6, 220.0, 261.6], [196.0, 246.9, 329.6]],
          [[329.6, 392, 440, 392], [293.7, 329.6, 493.9, 329.6], [261.6, 329.6, 392, 349.2], [293.7, 392, 440, 329.6]], "tri")

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); board_tiles(); make_pieces(); make_icons(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Grandmaster Chess assets generated:", count)

if __name__ == "__main__":
    main()
