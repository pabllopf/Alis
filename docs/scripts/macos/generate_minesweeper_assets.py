#!/usr/bin/env python3
"""Generate original Minesweeper Evolution art and synthesized audio assets."""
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
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Minesweeper", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

THEMES = {
    "classic": {
        "bg": ((86, 108, 138), (40, 58, 86)), "hidden": (188, 190, 186), "hidden_hi": (238, 238, 234),
        "hidden_lo": (112, 116, 112), "revealed": (204, 200, 190), "revealed_alt": (190, 186, 176),
        "edge": (50, 54, 60), "accent": (196, 62, 52), "flag": (210, 50, 44), "mine": (28, 30, 36),
        "question": (30, 70, 160), "exploded": (230, 74, 46),
    },
    "modern": {
        "bg": ((30, 38, 56), (12, 18, 30)), "hidden": (52, 66, 94), "hidden_hi": (92, 112, 150),
        "hidden_lo": (26, 34, 52), "revealed": (22, 30, 46), "revealed_alt": (26, 36, 54),
        "edge": (120, 160, 220), "accent": (86, 180, 255), "flag": (255, 96, 118), "mine": (236, 242, 255),
        "question": (255, 192, 82), "exploded": (255, 92, 80),
    },
    "dark": {
        "bg": ((26, 26, 34), (8, 8, 14)), "hidden": (48, 50, 66), "hidden_hi": (82, 86, 114),
        "hidden_lo": (24, 24, 34), "revealed": (16, 16, 24), "revealed_alt": (20, 20, 30),
        "edge": (74, 76, 104), "accent": (168, 142, 255), "flag": (255, 82, 108), "mine": (222, 226, 248),
        "question": (104, 198, 255), "exploded": (255, 78, 62),
    },
    "neon": {
        "bg": ((22, 10, 46), (6, 4, 18)), "hidden": (44, 22, 92), "hidden_hi": (116, 64, 230),
        "hidden_lo": (20, 10, 42), "revealed": (10, 8, 26), "revealed_alt": (14, 12, 36),
        "edge": (72, 238, 255), "accent": (255, 62, 194), "flag": (255, 66, 162), "mine": (84, 246, 255),
        "question": (255, 224, 80), "exploded": (255, 72, 92),
    },
    "retro": {
        "bg": ((46, 64, 48), (16, 24, 18)), "hidden": (138, 148, 126), "hidden_hi": (206, 216, 190),
        "hidden_lo": (68, 78, 62), "revealed": (168, 174, 148), "revealed_alt": (158, 164, 138),
        "edge": (24, 30, 24), "accent": (230, 190, 70), "flag": (214, 68, 48), "mine": (22, 24, 20),
        "question": (44, 104, 88), "exploded": (226, 86, 42),
    },
    "highcontrast": {
        "bg": ((0, 0, 0), (0, 0, 0)), "hidden": (30, 36, 46), "hidden_hi": (255, 255, 255),
        "hidden_lo": (10, 12, 16), "revealed": (0, 0, 0), "revealed_alt": (8, 10, 14),
        "edge": (255, 255, 255), "accent": (255, 230, 0), "flag": (255, 70, 70), "mine": (255, 255, 255),
        "question": (0, 230, 255), "exploded": (255, 120, 0),
    },
}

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

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(6, 6, 244, 244, (0, 0, 0, 0), 40, ((28, 34, 56, 255), (6, 8, 18, 255)))
    glow(cv, 128, 128, 110, (86, 180, 255, 120))
    for i in range(4):
        for j in range(4):
            x, y = 44 + i * 43, 44 + j * 43
            cv.rect(x, y, 38, 38, (54, 72, 108, 255) if (i + j) % 2 else (34, 46, 76, 255), 7)
            cv.rect(x + 3, y + 3, 32, 5, (104, 132, 188, 200), 3)
    # stylized mine in the centre
    glow(cv, 128, 128, 48, (255, 96, 118, 210))
    for a in range(8):
        ang = a * TAU / 8
        cv.line(128 + math.cos(ang) * 18, 128 + math.sin(ang) * 18, 128 + math.cos(ang) * 44, 128 + math.sin(ang) * 44, 8, (248, 240, 228, 255))
    cv.ellipse(128, 128, 29, 29, (250, 244, 232, 255))
    cv.ellipse(128, 128, 24, 24, (36, 40, 56, 255))
    cv.ellipse(118, 116, 7, 7, (238, 242, 255, 235))
    # flag pennant
    cv.rect(154, 88, 7, 74, (240, 232, 214, 255), 3)
    fillpoly(cv, [(161, 92), (206, 108), (161, 128)], (255, 86, 110, 255))
    cv.rect(70, 216, 116, 18, (0, 0, 0, 0), 8, ((86, 180, 255, 255), (48, 96, 220, 255)))
    save("app.bmp", cv)

def make_backgrounds():
    for name, t in THEMES.items():
        cv = Canvas(320, 180, (0, 0, 0, 0))
        cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, (t["bg"][0] + (255,), t["bg"][1] + (255,)))
        glow(cv, 64, 36, 130, t["hidden_hi"] + (55,))
        glow(cv, 270, 150, 140, t["accent"] + (45,))
        for gy in range(0, 180, 20):
            for gx in range(0, 320, 20):
                if (gx // 20 + gy // 20) % 2 == 0:
                    cv.rect(gx + 3, gy + 3, 14, 14, t["hidden"] + (18,), 3)
        cv.line(0, 160, 320, 160, 2, t["accent"] + (50,))
        cv.rect(0, 0, 320, 14, (0, 0, 0, 95))
        save("Backgrounds/bg_" + name + ".bmp", cv)

def hidden_base(cv, t, margin=2):
    cv.rect(margin, margin, 64 - margin * 2, 64 - margin * 2, t["hidden"], 9)
    cv.rect(margin + 2, margin + 2, 64 - margin * 2 - 4, 9, t["hidden_hi"], 4)
    cv.rect(margin + 2, 64 - margin - 11, 64 - margin * 2 - 4, 9, t["hidden_lo"], 4)
    cv.rect(margin, margin, 64 - margin * 2, 64 - margin * 2, (0, 0, 0, 0), 9)
    for i in range(58):
        a = i * TAU / 58
        cv.ellipse(32 + math.cos(a) * (30 - margin), 32 + math.sin(a) * (30 - margin), 1.2, 1.2, t["edge"] + (190,))

def revealed_base(cv, t, margin=2):
    cv.rect(margin, margin, 64 - margin * 2, 64 - margin * 2, t["revealed"], 4)
    cv.rect(margin, margin, 64 - margin * 2, 64 - margin * 2, (0, 0, 0, 0), 4)
    cv.rect(margin + 2, margin + 2, 64 - margin * 2 - 4, 2, t["hidden_hi"] + (35,), 1)
    cv.rect(margin + 2, 64 - margin - 4, 64 - margin * 2 - 4, 2, t["hidden_lo"] + (80,), 1)

def draw_mine(cv, cx, cy, r, col, spike_col):
    for a in range(8):
        ang = a * TAU / 8
        cv.line(cx + math.cos(ang) * r * 0.6, cy + math.sin(ang) * r * 0.6, cx + math.cos(ang) * r * 1.55, cy + math.sin(ang) * r * 1.55, max(3, int(r * 0.28)), spike_col)
    cv.ellipse(cx, cy, r, r, col)
    cv.ellipse(cx - r * 0.3, cy - r * 0.3, r * 0.28, r * 0.28, (255, 255, 255, 190))

def make_cell_sprites():
    for name, t in THEMES.items():
        for state in ("hidden", "revealed", "flag", "question", "mine", "exploded", "wrong"):
            cv = Canvas(64, 64, (0, 0, 0, 0))
            if state in ("hidden", "flag", "question"):
                hidden_base(cv, t)
            else:
                revealed_base(cv, t)
                if state != "revealed":
                    cv.rect(2, 2, 60, 60, t["revealed_alt"], 4)
            if state == "flag":
                cv.rect(30, 14, 4, 36, (240, 232, 214, 255), 2)
                fillpoly(cv, [(34, 16), (54, 24), (34, 34)], t["flag"] + (255,))
                cv.line(20, 50, 44, 50, 4, t["edge"] + (255,))
                cv.ellipse(38, 23, 2, 2, (255, 255, 255, 220))
            elif state == "question":
                cv.line(22, 22, 30, 15, 6, t["question"] + (255,))
                cv.line(30, 15, 42, 18, 6, t["question"] + (255,))
                cv.line(42, 18, 42, 28, 6, t["question"] + (255,))
                cv.line(42, 28, 32, 36, 6, t["question"] + (255,))
                cv.line(32, 36, 32, 43, 6, t["question"] + (255,))
                cv.ellipse(32, 52, 4, 4, t["question"] + (255,))
            elif state == "mine":
                draw_mine(cv, 32, 32, 13, t["mine"] + (255,), t["mine"] + (255,))
            elif state == "exploded":
                glow(cv, 32, 32, 30, t["exploded"] + (240,))
                cv.rect(2, 2, 60, 60, t["exploded"] + (235,), 4)
                draw_mine(cv, 32, 32, 14, (255, 238, 190, 255), (255, 244, 220, 255))
                for a in range(12):
                    ang = a * TAU / 12
                    cv.line(32 + math.cos(ang) * 19, 32 + math.sin(ang) * 19, 32 + math.cos(ang) * 28, 32 + math.sin(ang) * 28, 3, (255, 248, 220, 255))
            elif state == "wrong":
                draw_mine(cv, 32, 32, 12, (150, 156, 170, 255), (150, 156, 170, 255))
                cv.line(14, 14, 50, 50, 6, t["flag"] + (255,))
                cv.line(50, 14, 14, 50, 6, t["flag"] + (255,))
            save("Cells/" + name + "_" + state + ".bmp", cv)

def make_icons():
    icons = {
        "flag": ("#ff5a78", "flag"), "mine": ("#d9e4ff", "mine"), "clock": ("#6cc8ff", "clock"),
        "trophy": ("#ffd060", "trophy"), "hint": ("#c49cff", "hint"), "chart": ("#8ee6a6", "chart"),
    }
    for name, (col, kind) in icons.items():
        c = hexc(col)
        cv = Canvas(64, 64, (0, 0, 0, 0))
        glow(cv, 32, 32, 30, c + (150,))
        cv.ellipse(32, 32, 24, 24, shade(c, -0.58))
        cv.ellipse(32, 32, 21, 21, (20, 24, 38, 255))
        if kind == "flag":
            cv.line(26, 36, 26, 18, 4, (244, 238, 224, 255)); cv.line(26, 36, 40, 36, 4, (244, 238, 224, 255))
            fillpoly(cv, [(27, 19), (45, 25), (27, 33)], c + (255,))
        elif kind == "mine":
            draw_mine(cv, 32, 32, 10, c + (255,), c + (255,))
        elif kind == "clock":
            for a in range(40):
                ang = a * TAU / 40; cv.ellipse(32 + math.cos(ang) * 14, 32 + math.sin(ang) * 14, 1.4, 1.4, c)
            cv.line(32, 32, 32, 22, 3, (250, 248, 236, 255)); cv.line(32, 32, 41, 36, 3, c); cv.ellipse(32, 32, 2.5, 2.5, (255, 255, 255, 255))
        elif kind == "trophy":
            cv.rect(22, 17, 20, 18, c, 3); cv.rect(26, 35, 12, 6, shade(c, -0.35), 2); cv.rect(22, 41, 20, 5, c, 2)
            cv.line(22, 21, 16, 21, 3, c); cv.line(16, 21, 17, 29, 3, c); cv.line(42, 21, 48, 21, 3, c); cv.line(48, 21, 47, 29, 3, c)
        elif kind == "hint":
            cv.ellipse(32, 27, 12, 13, c); cv.ellipse(27, 22, 4, 4, (255, 255, 255, 210))
            cv.rect(28, 37, 8, 7, shade(c, -0.4), 2); cv.rect(27, 43, 10, 4, c, 2)
            for a in (0, 45, 90, 135, 180, 225, 270, 315):
                ang = a * TAU / 360; cv.line(32 + math.cos(ang) * 17, 27 + math.sin(ang) * 17, 32 + math.cos(ang) * 21, 27 + math.sin(ang) * 21, 2, c)
        else:
            cv.line(16, 46, 48, 46, 3, (240, 238, 224, 255)); cv.line(16, 46, 16, 22, 3, (240, 238, 224, 255))
            for i, h in enumerate((8, 14, 20, 26)):
                cv.rect(21 + i * 7, 46 - h, 5, h, c if i == 3 else shade(c, -0.2), 2)
        save("Icons/icon_" + name + ".bmp", cv)

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)

def tone(f0, f1, dur, vol=0.32, kind="sine", attack=0.008):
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

def noise(dur, vol=0.25, seed=1):
    rng = random.Random(seed); n = max(1, int(dur * RATE)); out = []; last = 0.0
    for i in range(n):
        r = rng.uniform(-1, 1); last = r * 0.32 + last * 0.68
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
    wav_write("Audio/sfx_reveal.wav", mix_tracks(tone(620, 720, 0.055, 0.25, "sine"), noise(0.03, 0.06, 2)))
    wav_write("Audio/sfx_flag.wav", seq(tone(520, 520, 0.05, 0.25, "tri"), tone(760, 760, 0.07, 0.26, "sine")))
    wav_write("Audio/sfx_unflag.wav", seq(tone(700, 700, 0.05, 0.22, "tri"), tone(440, 440, 0.06, 0.2, "sine")))
    wav_write("Audio/sfx_question.wav", seq(tone(480, 560, 0.07, 0.22, "tri"), tone(620, 520, 0.06, 0.2, "sine")))
    wav_write("Audio/sfx_empty.wav", seq(tone(420, 620, 0.09, 0.24, "sine"), tone(620, 880, 0.12, 0.24, "sine"), tone(880, 1040, 0.16, 0.2, "sine")))
    wav_write("Audio/sfx_explode.wav", mix_tracks(noise(0.42, 0.42, 7), tone(150, 42, 0.42, 0.38, "square")))
    wav_write("Audio/sfx_win.wav", seq(tone(523, 523, 0.11, 0.27, "sine"), tone(659, 659, 0.11, 0.27, "sine"), tone(784, 784, 0.11, 0.28, "sine"), tone(1047, 1047, 0.32, 0.32, "sine")))
    wav_write("Audio/sfx_lose.wav", seq(tone(392, 330, 0.16, 0.28, "sine"), tone(330, 262, 0.18, 0.28, "sine"), tone(220, 165, 0.38, 0.3, "sine")))
    wav_write("Audio/sfx_click.wav", tone(840, 960, 0.04, 0.2, "sine"))
    wav_write("Audio/sfx_hint.wav", seq(tone(880, 880, 0.06, 0.22, "sine"), tone(1100, 1100, 0.09, 0.24, "sine")))
    wav_write("Audio/sfx_warning.wav", seq(tone(300, 300, 0.07, 0.24, "square"), tone(220, 220, 0.09, 0.22, "square")))

    def music(name, bpm, bass, chords, melody, kind):
        beat = 60.0 / bpm
        total = int(8 * beat * RATE)
        out = [0.0] * total
        for ci, chord in enumerate(chords):
            start = int(ci * 2 * beat * RATE)
            for note in chord:
                tr = tone(note, note, 2 * beat, 0.05, "sine", 0.2)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v * (0.72 if i < RATE * 0.7 else 0.4)
            for bi in range(2):
                tr = tone(bass[ci], bass[ci], beat, 0.13, "tri", 0.02)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
            for mi, note in enumerate(melody[ci]):
                st = start + int(mi * 0.5 * beat * RATE)
                tr = tone(note, note, 0.5 * beat, 0.065, kind, 0.04)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
        wav_write("Audio/" + name, out)

    music("music_menu.wav", 72, [130.8, 110.0, 98.0, 87.3], [[261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [174.6, 220.0, 261.6]],
          [[392, 329.6, 392, 440], [329.6, 293.7, 261.6, 293.7], [293.7, 329.6, 392, 349.2], [261.6, 293.7, 329.6, 392]], "sine")
    music("music_game.wav", 64, [110.0, 98.0, 87.3, 98.0], [[220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [174.6, 220.0, 261.6], [196.0, 246.9, 293.7]],
          [[329.6, 392, 440, 392], [293.7, 329.6, 261.6, 329.6], [261.6, 329.6, 349.2, 261.6], [293.7, 392, 440, 329.6]], "tri")

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_cell_sprites(); make_icons(); make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Minesweeper Evolution assets generated:", count)

if __name__ == "__main__":
    main()
