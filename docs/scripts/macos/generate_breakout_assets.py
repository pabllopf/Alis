#!/usr/bin/env python3
"""Generate original rad arcade art and synthesized audio for BREAKOUT Ultimate Arcade Edition."""
from __future__ import annotations
import math, os, random, struct, wave, sys
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, hexc, shade, mix, clamp

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Breakout", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

def save(rel, cv):
    cv.save(os.path.join(ASSETS, rel))

def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.24)))

def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 34, ((18, 10, 36, 255), (5, 6, 16, 255)))
    glow(cv, 128, 120, 100, (64, 214, 255, 160))
    palette = [(255, 82, 148, 255), (255, 190, 72, 255), (112, 240, 156, 255), (78, 214, 255, 255), (172, 128, 255, 255)]
    for row in range(3):
        for col in range(5):
            c = palette[(row + col) % len(palette)]
            cv.rect(54 + col * 30, 42 + row * 22, 26, 17, c, 4)
            cv.rect(57 + col * 30, 45 + row * 22, 20, 4, shade(c, 0.35), 1)
    glow(cv, 128, 166, 42, (78, 214, 255, 220))
    cv.ellipse(128, 166, 11, 11, (255, 255, 255, 255))
    cv.rect(72, 198, 112, 18, (0, 0, 0, 0), 9, ((94, 226, 255, 255), (40, 112, 255, 255)))
    save("app.bmp", cv)

def make_backgrounds():
    styles = {
        "neon": ((12, 14, 36), (26, 12, 52), (58, 220, 255)),
        "sunset": ((28, 10, 26), (72, 24, 34), (255, 132, 86)),
        "ocean": ((6, 20, 36), (8, 42, 64), (74, 224, 206)),
        "forest": ((8, 22, 18), (14, 44, 32), (142, 240, 128)),
        "void": ((10, 8, 18), (24, 16, 38), (182, 132, 255)),
    }
    for name, (a, b, accent) in styles.items():
        cv = Canvas(320, 180, (0, 0, 0, 0))
        cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, (a + (255,), b + (255,)))
        rng = random.Random(hash(name) & 0xFFFF)
        for i in range(70):
            x = rng.randrange(0, 320); y = rng.randrange(0, 180); s = 1 if i % 5 else 2
            cv.rect(x, y, s, s, (220, 232, 255, rng.randrange(50, 170)), 0)
        for i in range(9):
            y = 96 + i * 9
            cv.line(0, y, 320, y, 1, (accent[0], accent[1], accent[2], 22 + i * 3))
        for i in range(12):
            x = i * 29
            cv.line(x, 62, x, 180, 1, (accent[0], accent[1], accent[2], 20))
        glow(cv, 250, 40, 100, accent + (90,))
        glow(cv, 60, 140, 90, accent + (60,))
        cv.rect(0, 0, 320, 12, (0, 0, 0, 120))
        save("Backgrounds/bg_" + name + ".bmp", cv)

def make_sprites():
    cv = Canvas(128, 28, (0, 0, 0, 0))
    cv.rect(4, 8, 120, 12, (0, 0, 0, 120), 6)
    cv.rect(4, 6, 120, 14, (0, 0, 0, 0), 7, ((118, 232, 255, 255), (38, 106, 255, 255)))
    cv.rect(14, 9, 100, 3, (230, 250, 255, 230), 2)
    save("Sprites/paddle.bmp", cv)
    cv = Canvas(32, 32, (0, 0, 0, 0))
    glow(cv, 16, 16, 16, (255, 200, 86, 220))
    cv.ellipse(16, 16, 8, 8, (255, 244, 210, 255))
    cv.ellipse(13, 13, 3, 3, (255, 255, 255, 255))
    save("Sprites/ball.bmp", cv)
    blocks = {
        "basic": ("#3ad0ff", "rect"), "resistant": ("#ff5ca8", "double"), "armored": ("#c2d2e8", "rivet"),
        "explosive": ("#ff7a30", "core"), "indestructible": ("#6c788c", "lock"), "bonus": ("#ffd858", "star"),
        "powerup": ("#ff58c4", "capsule"), "regenerative": ("#68e89c", "cross"), "electric": ("#ffe854", "bolt"),
        "multicolor": ("#b07cff", "rainbow")
    }
    for name, (col, kind) in blocks.items():
        c = hexc(col)
        cv = Canvas(64, 28, (0, 0, 0, 0))
        cv.rect(2, 4, 60, 22, (0, 0, 0, 110), 5)
        cv.rect(1, 1, 62, 24, (0, 0, 0, 0), 5, (shade(c, 0.25), shade(c, -0.42)))
        cv.rect(4, 4, 56, 3, shade(c, 0.5), 1)
        if kind == "double": cv.rect(6, 15, 52, 2, shade(c, 0.35), 1); cv.rect(6, 19, 52, 2, shade(c, -0.35), 1)
        elif kind == "rivet":
            for rx in (8, 56):
                for ry in (8, 18): cv.ellipse(rx, ry, 2, 2, shade(c, 0.55))
        elif kind == "core": cv.ellipse(32, 13, 7, 5, (255, 236, 170, 255)); cv.ellipse(32, 13, 3, 2, (255, 92, 42, 255))
        elif kind == "lock": cv.rect(25, 12, 14, 9, (30, 36, 48, 255), 2); cv.line(27, 12, 27, 8, 3, (180, 196, 220, 255)); cv.line(27, 8, 37, 8, 3, (180, 196, 220, 255)); cv.line(37, 8, 37, 12, 3, (180, 196, 220, 255))
        elif kind == "star":
            for i in range(5): cv.line(32, 13, 32 + math.cos(i * TAU / 5) * 9, 13 + math.sin(i * TAU / 5) * 9, 2, (150, 92, 20, 255))
            cv.ellipse(32, 13, 4, 4, (255, 250, 220, 255))
        elif kind == "capsule": cv.rect(22, 9, 20, 8, (255, 240, 252, 255), 4); cv.rect(22, 9, 10, 8, (255, 110, 208, 255), 4)
        elif kind == "cross": cv.rect(28, 7, 8, 14, (226, 255, 236, 255), 1); cv.rect(24, 12, 16, 5, (226, 255, 236, 255), 1)
        elif kind == "bolt":
            points = [(34, 5), (26, 14), (32, 14), (28, 22), (40, 11), (33, 11), (38, 5)]
            for a, b in zip(points, points[1:]): cv.line(a[0], a[1], b[0], b[1], 3, (255, 250, 196, 255))
        elif kind == "rainbow":
            cols = ["#ff5c94", "#ffd05c", "#7ee89c", "#56d8ff"]
            for i, cc in enumerate(cols): cv.rect(7 + i * 13, 8, 10, 12, hexc(cc), 2)
        save("Sprites/block_" + name + ".bmp", cv)
    powerups = {
        "expand": ("#54e2ff", "-"), "shrink": ("#ff8060", "+"), "multiball": ("#ffd452", "3"), "slow": ("#6e9cff", "S"),
        "fast": ("#ff56a8", "F"), "fireball": ("#ff6a34", "O"), "laser": ("#ff4060", "L"), "life": ("#70f09c", "+1"),
        "magnet": ("#c47cff", "M"), "shield": ("#4ed6ff", "U"), "bonus": ("#ffdc70", "$")
    }
    for name, (col, glyph) in powerups.items():
        c = hexc(col)
        cv = Canvas(64, 64, (0, 0, 0, 0))
        glow(cv, 32, 32, 30, c + (210,))
        cv.ellipse(32, 32, 22, 22, shade(c, -0.45))
        cv.ellipse(32, 32, 17, 17, shade(c, 0.08))
        for i in range(8):
            a = i * TAU / 8
            cv.rect(32 + math.cos(a) * 17 - 2, 32 + math.sin(a) * 17 - 2, 4, 4, (255, 255, 255, 230), 1)
        cv.line(22, 22, 42, 22, 3, shade(c, 0.55)); cv.line(22, 40, 42, 40, 3, shade(c, 0.55))
        if glyph == "-": cv.line(22, 32, 42, 32, 5, (255, 255, 255, 255))
        elif glyph == "+": cv.line(22, 32, 42, 32, 5, (255, 255, 255, 255)); cv.line(32, 22, 32, 42, 5, (255, 255, 255, 255))
        elif glyph == "O": cv.ellipse(32, 32, 8, 8, (255, 242, 204, 255)); cv.ellipse(32, 32, 4, 4, (255, 96, 42, 255))
        elif glyph == "M": cv.line(24, 38, 24, 26, 4, (255, 255, 255, 255)); cv.line(24, 26, 32, 34, 4, (255, 255, 255, 255)); cv.line(32, 34, 40, 26, 4, (255, 255, 255, 255)); cv.line(40, 26, 40, 38, 4, (255, 255, 255, 255))
        elif glyph == "U": cv.line(23, 24, 23, 36, 4, (255, 255, 255, 255)); cv.line(23, 38, 32, 33, 4, (255, 255, 255, 255)); cv.line(32, 33, 41, 38, 4, (255, 255, 255, 255)); cv.line(41, 36, 41, 24, 4, (255, 255, 255, 255))
        elif glyph == "L": cv.rect(27, 23, 4, 18, (255, 255, 255, 255)); cv.rect(37, 23, 4, 18, (255, 255, 255, 255)); cv.rect(27, 36, 14, 5, (255, 255, 255, 255))
        else:
            cv.ellipse(32, 32, 12, 12, (24, 18, 36, 170))
            for i in range(len(glyph)):
                cv.rect(24 + i * 6, 28, 4, 8, (255, 255, 255, 255))
        save("Sprites/powerup_" + name + ".bmp", cv)

def wav_write(rel, values):
    path = os.path.join(ASSETS, rel); os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1, min(1, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)

def tone(f0, f1, dur, vol=0.35, wave_type="sine"):
    n = max(1, int(dur * RATE)); out = []; ph = 0.0
    for i in range(n):
        t = i / max(1, n - 1); f = f0 + (f1 - f0) * t; ph += TAU * f / RATE
        v = math.sin(ph) if wave_type == "sine" else (1.0 if math.sin(ph) >= 0 else -1.0) if wave_type == "square" else 2.0 * ((ph / TAU) % 1.0) - 1.0
        env = min(1.0, t * 40.0) * (1.0 - t) ** 0.6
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
    for t in tracks:
        for i, v in enumerate(t): out[i] += v
    peak = max(1.0, max(abs(v) for v in out) * 1.05)
    return [v / peak for v in out]

def seq(*tracks):
    out = []
    for t in tracks: out.extend(t)
    return out

def make_audio():
    wav_write("Audio/sfx_bounce_wall.wav", tone(360, 280, 0.07, 0.24, "square"))
    wav_write("Audio/sfx_bounce_paddle.wav", tone(220, 320, 0.09, 0.32, "triangle"))
    wav_write("Audio/sfx_block_hit.wav", mix_tracks(tone(520, 440, 0.05, 0.24, "square"), noise(0.04, 0.12, 2)))
    wav_write("Audio/sfx_block_break.wav", mix_tracks(seq(tone(640, 900, 0.05, 0.24, "triangle"), tone(980, 1320, 0.08, 0.2, "sine")), noise(0.1, 0.16, 3)))
    wav_write("Audio/sfx_explosion.wav", mix_tracks(tone(120, 48, 0.32, 0.48, "saw"), noise(0.34, 0.4, 4)))
    wav_write("Audio/sfx_powerup.wav", seq(tone(520, 640, 0.06, 0.24, "sine"), tone(660, 880, 0.06, 0.24, "sine"), tone(880, 1180, 0.12, 0.26, "sine")))
    wav_write("Audio/sfx_life_lost.wav", seq(tone(420, 300, 0.14, 0.34, "saw"), tone(280, 140, 0.26, 0.35, "saw")))
    wav_write("Audio/sfx_level_complete.wav", seq(tone(523, 523, 0.1, 0.28, "square"), tone(659, 659, 0.1, 0.28, "square"), tone(784, 784, 0.1, 0.28, "square"), tone(1046, 1046, 0.22, 0.3, "square")))
    wav_write("Audio/sfx_game_over.wav", seq(tone(330, 294, 0.18, 0.32, "square"), tone(294, 247, 0.18, 0.32, "square"), tone(247, 165, 0.36, 0.34, "square")))
    wav_write("Audio/sfx_record.wav", seq(tone(784, 988, 0.08, 0.25, "square"), tone(988, 1318, 0.08, 0.25, "square"), tone(1318, 1568, 0.2, 0.27, "square")))
    wav_write("Audio/sfx_laser.wav", tone(920, 260, 0.11, 0.28, "saw"))
    wav_write("Audio/sfx_launch.wav", tone(380, 760, 0.11, 0.3, "triangle"))
    wav_write("Audio/sfx_shield.wav", seq(tone(300, 600, 0.08, 0.24, "sine"), tone(600, 900, 0.12, 0.22, "sine")))
    wav_write("Audio/sfx_toggle.wav", tone(760, 920, 0.045, 0.24, "square"))
    # Original 8-second looping arcade synth track (bass + arpeggio + hi-hat).
    n = int(8.0 * RATE); music = []
    scale = [261.63, 329.63, 392.0, 523.25, 440.0, 349.23, 293.66, 392.0]
    for i in range(n):
        t = i / RATE; p = t / 8.0; edge = min(1.0, p * 40.0, (1.0 - p) * 40.0)
        beat = int(t * 4) % 8
        bass = 0.12 * math.sin(TAU * (65.4 if (int(t * 2) % 4) < 2 else 73.4) * t)
        arp_f = scale[int(t * 8) % len(scale)]
        arp = 0.09 * (1.0 if math.sin(TAU * arp_f * t) >= 0 else -1.0) * (0.6 if (int(t * 16) % 2) == 0 else 1.0)
        hat_phase = (t * 4) % 1.0
        hat = 0.035 * math.sin(TAU * 4000 * t) * max(0.0, 1.0 - hat_phase * 5.0)
        music.append((bass + arp + hat) * edge)
    wav_write("Audio/music_arcade.wav", music)

def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_sprites(); make_audio()
    print("Generated BREAKOUT assets in", ASSETS)

if __name__ == "__main__":
    main()
