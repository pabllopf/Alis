#!/usr/bin/env python3
"""Generate original Tetris: Block Master logo, backgrounds and synthesized audio."""
from __future__ import annotations
import math, os, random, struct, wave, sys
sys.path.insert(0, os.path.dirname(__file__))
from generate_circuit_master_assets import Canvas, hexc, shade, mix, clamp

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "Tetris", "src", "Assets")
RATE = 22050
TAU = math.pi * 2.0

# Classic piece palette used by the generated art.
COLORS = {
    "I": (34, 212, 252), "O": (250, 208, 46), "T": (170, 88, 246), "S": (70, 214, 110),
    "Z": (244, 66, 78), "J": (58, 112, 246), "L": (252, 140, 42)
}


def save(rel, cv):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cv.save(path)


def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.24)))


def block(cv, x, y, s, col, alpha=255, radius=6, gloss=True):
    """Draws one square arcade block with a 2D bevel, outline and glossy inset."""
    pad = max(1, int(s * 0.045))
    cv.rect(x + 1.5, y + 2.5, s - 1, s - 1, (0, 0, 0, int(90 * alpha / 255)), radius)
    dark = tuple(int(c * 0.34) for c in col)
    light = tuple(min(255, int(c * 1.32 + 30)) for c in col)
    cv.rect(x, y, s, s, (0, 0, 0, alpha), radius, (light + (alpha,), dark + (alpha,)))
    cv.rect(x + pad, y + pad, s - pad * 2, s - pad * 2, (0, 0, 0, 0), max(0, radius - 2), (tuple(min(255, c + 18) for c in light[:3]) + (alpha,), tuple(max(0, c - 16) for c in dark[:3]) + (alpha,)))
    cv.rect(x + pad, y + pad, s - pad * 2, max(2, int(s * 0.10)), (255, 255, 255, int(alpha * 0.38)), 2)
    cv.line(x + pad, y + pad, x + pad, y + s - pad, max(1, int(s * 0.05)), (255, 255, 255, int(alpha * 0.30)))
    cv.line(x + s - pad, y + pad, x + s - pad, y + s - pad, max(1, int(s * 0.05)), (0, 0, 0, int(alpha * 0.42)))
    cv.line(x + pad, y + s - pad, x + s - pad, y + s - pad, max(1, int(s * 0.05)), (0, 0, 0, int(alpha * 0.48)))
    if gloss:
        cv.rect(x + s * 0.24, y + s * 0.22, s * 0.20, s * 0.10, (255, 255, 255, int(alpha * 0.55)), 2)


def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 44, ((18, 24, 64, 255), (4, 6, 20, 255)))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 44, ((2, 4, 16, 230), (2, 4, 16, 230)))
    glow(cv, 128, 128, 120, (54, 190, 255, 130))
    glow(cv, 70, 70, 80, (180, 80, 255, 100))
    # Decorative starfield.
    rng = random.Random(2026)
    for _ in range(34):
        cv.rect(rng.randrange(24, 232), rng.randrange(24, 232), 2, 2, (210, 235, 255, rng.randrange(60, 170)), 0)
    # Centered T tetromino with large beveled blocks, plus two accent blocks.
    s = 48
    origin_x, origin_y = 80, 62
    block(cv, origin_x + s, origin_y, s, COLORS["T"])
    for i in range(3):
        block(cv, origin_x + i * s, origin_y + s, s, COLORS["T"])
    # Small floating blocks suggest the seven-bag variety.
    block(cv, 30, 170, 34, COLORS["I"])
    block(cv, 66, 184, 30, COLORS["O"])
    block(cv, 36, 120, 26, COLORS["L"])
    block(cv, 190, 168, 36, COLORS["Z"])
    block(cv, 158, 190, 28, COLORS["S"])
    block(cv, 196, 116, 26, COLORS["J"])
    # Sparkles around the T.
    for sx, sy in ((76, 56), (180, 58), (128, 196), (50, 90)):
        cv.line(sx - 6, sy, sx + 6, sy, 2, (255, 250, 190, 220))
        cv.line(sx, sy - 6, sx, sy + 6, 2, (255, 250, 190, 220))
    save("app.bmp", cv)


def make_backgrounds():
    # 0 - Arcade blue grid with neon corner lights.
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((8, 14, 38, 255), (2, 3, 12, 255)))
    glow(cv, 34, 26, 150, (34, 92, 220, 85))
    glow(cv, 288, 154, 150, (120, 44, 200, 70))
    for x in range(0, 321, 16):
        cv.line(x, 0, x, 180, 1, (28, 52, 112, 32))
    for y in range(0, 181, 16):
        cv.line(0, y, 320, y, 1, (28, 52, 112, 32))
    rng = random.Random(101)
    for _ in range(70):
        cv.rect(rng.randrange(0, 320), rng.randrange(0, 180), 1, 1, (190, 220, 255, rng.randrange(40, 140)), 0)
    for bx, by, c in ((34, 130, 0), (252, 30, 1), (286, 122, 2), (14, 44, 4), (186, 6, 0), (112, 156, 3)):
        col = list(COLORS.values())[c]
        cv.rect(bx, by, 16, 16, (col[0], col[1], col[2], 22), 3)
        cv.rect(bx + 4, by + 4, 8, 8, (col[0], col[1], col[2], 28), 2)
    save("Backgrounds/bg_arcade.bmp", cv)

    # 1 - Dark graphite with fine technical grid and warm highlights.
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((20, 22, 32, 255), (6, 7, 12, 255)))
    glow(cv, 260, 28, 130, (252, 150, 50, 50))
    glow(cv, 40, 160, 140, (54, 170, 255, 44))
    for x in range(0, 321, 10):
        cv.line(x, 0, x, 180, 1, (255, 255, 255, 10 if x % 50 else 20))
    for y in range(0, 181, 10):
        cv.line(0, y, 320, y, 1, (255, 255, 255, 10 if y % 50 else 20))
    for i in range(7):
        cv.line(0, 26 + i * 22, 320, 26 + i * 22, 2, (0, 0, 0, 18))
    save("Backgrounds/bg_grid.bmp", cv)

    # 2 - Deep violet aurora with flowing neon ribbons.
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((26, 10, 54, 255), (4, 3, 16, 255)))
    glow(cv, 62, 42, 150, (255, 60, 190, 54))
    glow(cv, 250, 130, 160, (48, 210, 255, 60))
    for k in range(5):
        pts = []
        for x in range(0, 321, 8):
            y = 34 + k * 28 + math.sin((x + k * 37) / 44.0) * 12
            pts.append((x, y))
        for i in range(len(pts) - 1):
            col = (60 + k * 28, 200 - k * 18, 255, 62 - k * 6)
            cv.line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], 2, col)
    rng = random.Random(303)
    for _ in range(46):
        sx, sy = rng.randrange(0, 320), rng.randrange(0, 180)
        cv.rect(sx, sy, 1, 1, (230, 230, 255, rng.randrange(50, 160)), 0)
    save("Backgrounds/bg_aurora.bmp", cv)


def wav_write(rel, values):
    path = os.path.join(ASSETS, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = b"".join(struct.pack("<h", int(round(max(-1.0, min(1.0, v)) * 32767))) for v in values)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(frames)


def tone(f0, f1, dur, vol=0.3, kind="sine", attack=0.008, release=0.7):
    n = max(1, int(dur * RATE)); out = []; ph = 0.0
    for i in range(n):
        t = i / max(1, n - 1); f = f0 + (f1 - f0) * t; ph += TAU * f / RATE
        if kind == "sine": v = math.sin(ph)
        elif kind == "square": v = 1.0 if math.sin(ph) >= 0 else -1.0
        elif kind == "tri": v = 2.0 * abs(2.0 * ((ph / TAU) % 1.0) - 1.0) - 1.0
        else: v = 2.0 * ((ph / TAU) % 1.0) - 1.0
        env = min(1.0, t / max(0.001, attack)) * (1.0 - t) ** release
        out.append(v * env * vol)
    return out


def noise(dur, vol=0.2, seed=1):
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


def arp(notes, note_dur, vol=0.25, kind="tri"):
    return seq(*[tone(n, n, note_dur, vol, kind) for n in notes])


def make_audio():
    wav_write("Audio/sfx_move.wav", tone(185, 150, 0.028, 0.20, "square", 0.002))
    wav_write("Audio/sfx_rotate.wav", seq(tone(360, 470, 0.035, 0.20, "tri", 0.002), tone(470, 560, 0.035, 0.17, "tri", 0.002)))
    wav_write("Audio/sfx_lock.wav", mix_tracks(tone(170, 75, 0.075, 0.32, "square", 0.002), noise(0.045, 0.12, 2)))
    wav_write("Audio/sfx_softdrop.wav", tone(220, 190, 0.02, 0.10, "sine", 0.002))
    wav_write("Audio/sfx_harddrop.wav", mix_tracks(tone(560, 90, 0.13, 0.30, "tri", 0.002), noise(0.09, 0.20, 3)))
    wav_write("Audio/sfx_hold.wav", seq(tone(330, 330, 0.045, 0.18, "tri"), tone(494, 494, 0.07, 0.20, "tri", 0.003)))
    wav_write("Audio/sfx_line.wav", arp([523.3, 659.3, 784.0], 0.055, 0.25, "tri"))
    wav_write("Audio/sfx_double.wav", arp([523.3, 659.3, 784.0, 1046.5], 0.06, 0.25, "tri"))
    wav_write("Audio/sfx_triple.wav", arp([523.3, 659.3, 784.0, 1046.5, 1318.5], 0.06, 0.25, "tri"))
    wav_write("Audio/sfx_tetris.wav", mix_tracks(
        arp([523.3, 659.3, 784.0, 1046.5, 1318.5, 1568.0, 2093.0], 0.075, 0.24, "square"),
        arp([261.6, 329.6, 392.0, 523.3, 659.3, 784.0, 1046.5], 0.075, 0.16, "sine")))
    wav_write("Audio/sfx_tspin.wav", seq(tone(440, 440, 0.05, 0.22, "tri"), tone(554.4, 554.4, 0.05, 0.22, "tri"),
                                         tone(659.3, 659.3, 0.05, 0.24, "tri"), tone(554.4, 554.4, 0.05, 0.20, "tri"),
                                         tone(880, 1320, 0.16, 0.26, "sine", 0.005)))
    wav_write("Audio/sfx_levelup.wav", arp([392.0, 523.3, 659.3, 784.0, 1046.5], 0.085, 0.25, "square"))
    wav_write("Audio/sfx_complete.wav", mix_tracks(
        arp([523.3, 659.3, 784.0, 1046.5, 1318.5, 1568.0, 2093.0], 0.095, 0.24, "tri"),
        arp([261.6, 329.6, 392.0, 523.3, 659.3, 784.0, 1046.5], 0.095, 0.18, "sine")))
    wav_write("Audio/sfx_gameover.wav", seq(tone(392, 392, 0.2, 0.26, "square"), tone(329.6, 329.6, 0.2, 0.26, "square"),
                                            tone(261.6, 261.6, 0.22, 0.26, "square"), tone(196, 82, 0.62, 0.30, "tri", 0.01)))
    wav_write("Audio/sfx_button.wav", tone(880, 1180, 0.045, 0.18, "sine", 0.002))

    def loop_music(name, bpm, beats, bass, chords, melody, kind):
        beat = 60.0 / bpm
        total = int(beats * beat * RATE)
        out = [0.0] * total
        bars = len(chords)
        for ci in range(bars):
            chord = chords[ci]
            start = int(ci * 2 * beat * RATE)
            for note in chord:
                tr = tone(note, note, 2 * beat, 0.040, "sine", 0.12, 1.2)
                for i, v in enumerate(tr):
                    if start + i < total: out[start + i] += v * (0.70 if i < RATE * 0.55 else 0.42)
            for bi in range(2):
                note = bass[ci % len(bass)]
                tr = tone(note, note, beat * 0.96, 0.13, "tri", 0.012, 1.4)
                st = start + int(bi * beat * RATE)
                for i, v in enumerate(tr):
                    if st + i < total: out[st + i] += v
            if ci < len(melody):
                for mi, note in enumerate(melody[ci]):
                    st = start + int(mi * 0.5 * beat * RATE)
                    if st >= total: break
                    tr = tone(note, note, 0.5 * beat * 0.92, 0.075, kind, 0.012, 1.4)
                    for i, v in enumerate(tr):
                        if st + i < total: out[st + i] += v
        # Gentle promise that this is an original loop: a short fade at the tail avoids clicks.
        fade = min(total, int(0.04 * RATE))
        for i in range(fade):
            out[total - 1 - i] *= i / max(1, fade)
        wav_write("Audio/" + name, out)

    # Menu: calm 84 BPM synthwave loop (8 bars, 16 beats). Game: driving 132 BPM arcade loop (16 bars, 32 beats).
    loop_music("music_menu.wav", 84, 16,
               [130.8, 130.8, 110.0, 110.0, 98.0, 98.0, 110.0, 110.0],
               [[261.6, 329.6, 392.0], [261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [220.0, 261.6, 329.6],
                [196.0, 246.9, 293.7], [196.0, 246.9, 293.7], [220.0, 261.6, 329.6], [246.9, 293.7, 329.6]],
               [[392.0, 493.9, 587.3, 493.9], [440.0, 493.9, 587.3, 440.0], [349.2, 440.0, 523.3, 440.0],
                [329.6, 392.0, 440.0, 392.0], [293.7, 392.0, 493.9, 587.3], [392.0, 493.9, 587.3, 493.9],
                [440.0, 523.3, 659.3, 523.3], [493.9, 587.3, 659.3, 587.3]], "tri")
    loop_music("music_game.wav", 132, 32,
               [98.0, 98.0, 110.0, 130.8, 98.0, 98.0, 146.8, 130.8, 98.0, 98.0, 110.0, 130.8, 123.5, 110.0, 98.0, 110.0],
               [[196.0, 246.9, 293.7], [196.0, 246.9, 293.7], [220.0, 261.6, 329.6], [261.6, 329.6, 392.0],
                [196.0, 246.9, 293.7], [196.0, 246.9, 293.7], [293.7, 349.2, 440.0], [261.6, 329.6, 392.0],
                [196.0, 246.9, 293.7], [196.0, 246.9, 293.7], [220.0, 261.6, 329.6], [261.6, 329.6, 392.0],
                [246.9, 293.7, 369.9], [220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [220.0, 277.2, 329.6]],
               [[392, 392, 493.9, 392], [440, 493.9, 392, 329.6], [392, 440, 523.3, 440], [523.3, 493.9, 440, 392],
                [392, 392, 493.9, 587.3], [523.3, 493.9, 440, 392], [440, 523.3, 587.3, 523.3], [493.9, 440, 392, 329.6],
                [392, 493.9, 587.3, 493.9], [440, 493.9, 392, 329.6], [523.3, 523.3, 659.3, 523.3], [493.9, 523.3, 440, 392],
                [493.9, 587.3, 739.9, 587.3], [493.9, 440, 392, 329.6], [392, 493.9, 587.3, 493.9], [440, 523.3, 493.9, 440]], "square")


def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo()
    make_backgrounds()
    make_audio()
    count = sum(len(files) for _, _, files in os.walk(ASSETS))
    print("Tetris Block Master assets generated:", count)


if __name__ == "__main__":
    main()
