#!/usr/bin/env python3
"""Generate original modern 2D electronics-lab artwork and audio for CIRCUIT MASTER.

All artwork is drawn procedurally with anti-aliased shapes, gradients, PCB traces and glowing
LEDs using only the Python standard library. Audio cues are synthesized into WAV files.
Usage: python3 docs/scripts/macos/generate_circuit_master_assets.py
"""
from __future__ import annotations
import math, os, random, re, struct, wave

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SAMPLE = os.path.join(ROOT, "2_Application", "Alis", "samples", "Circuit_Master")
ASSETS = os.path.join(SAMPLE, "src", "Assets")
CATALOG = os.path.join(SAMPLE, "src", "Components", "ComponentCatalog.cs")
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
        x0, y0 = int(max(0, math.floor(x))), int(max(0, math.floor(y)))
        x1, y1 = int(min(self.w, math.ceil(x + w))), int(min(self.h, math.ceil(y + h)))
        rr = max(0, min(radius, min(w, h) * 0.5))
        for py in range(y0, y1):
            for px in range(x0, x1):
                cx, cy = px + 0.5, py + 0.5
                dx = max(x + rr - cx, 0, cx - (x + w - rr))
                dy = max(y + rr - cy, 0, cy - (y + h - rr))
                cov = clamp(0.5 + min(0.5, rr - math.sqrt(dx * dx + dy * dy)))
                if cov <= 0:
                    continue
                col = mix(gradient[0], gradient[1], (cy - y) / max(1, h)) if gradient else c
                self.blend(px, py, col, cov)

    def ellipse(self, cx, cy, rx, ry, c):
        x0, x1 = int(max(0, cx - rx - 1)), int(min(self.w, cx + rx + 1))
        y0, y1 = int(max(0, cy - ry - 1)), int(min(self.h, cy + ry + 1))
        for py in range(y0, y1):
            for px in range(x0, x1):
                dx = (px + 0.5 - cx) / max(rx, 0.01)
                dy = (py + 0.5 - cy) / max(ry, 0.01)
                d = math.sqrt(dx * dx + dy * dy)
                cov = 1.0 if d <= 1 else clamp(1 - (d - 1) * min(rx, ry))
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


def glow(cv, cx, cy, r, col):
    for rr in range(int(r), 0, -2):
        cov = (1 - rr / max(1, r)) ** 2
        cv.ellipse(cx, cy, rr, rr, (col[0], col[1], col[2], int(col[3] * cov * 0.22)))


def save_asset(rel, cv):
    cv.save(os.path.join(ASSETS, rel))


def make_logo():
    cv = Canvas(256, 256, (0, 0, 0, 0))
    cv.rect(8, 8, 240, 240, (0, 0, 0, 0), 34, ((16, 24, 36, 255), (5, 8, 14, 255)))
    for i in range(28):
        a = i * TAU / 28
        cv.line(128 + math.cos(a) * 88, 128 + math.sin(a) * 88, 128 + math.cos(a) * 106, 128 + math.sin(a) * 106, 7, (212, 150, 62, 255))
    cv.ellipse(128, 128, 90, 90, (192, 132, 52, 255))
    cv.ellipse(128, 128, 78, 78, (14, 22, 34, 255))
    glow(cv, 128, 128, 78, (64, 214, 255, 180))
    for i in range(4):
        for j in range(4):
            x = 104 + i * 18; y = 104 + j * 18
            on = (i + j) % 3 == 0
            cv.line(x - 10, y, x - 2, y, 3, (233, 184, 96, 255))
            cv.line(x + 2, y, x + 10, y, 3, (233, 184, 96, 255))
            cv.rect(x - 3, y - 3, 7, 7, (72, 206, 255, 255) if on else (30, 44, 62, 255), 1)
    cv.rect(68, 190, 120, 20, (0, 0, 0, 0), 6, ((76, 210, 255, 255), (30, 96, 178, 255)))
    save_asset("app.bmp", cv)


def make_backgrounds():
    # Dark laboratory / PCB bench tileable-style backdrop.
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((11, 16, 26, 255), (5, 8, 14, 255)))
    rng = random.Random(42)
    for i in range(28):
        x = rng.randrange(0, 320, 8); y = rng.randrange(0, 180, 8)
        x2 = clamp(x + rng.choice([-80, -48, 48, 80]), 0, 319); y2 = clamp(y + rng.choice([-40, -24, 24, 40]), 0, 179)
        col = (26, 58, 76, 160) if i % 3 else (42, 78, 58, 150)
        cv.line(x, y, x2, y, 2, col); cv.line(x2, y, x2, int(y2), 2, col)
        cv.ellipse(x, y, 2.5, 2.5, (80, 198, 240, 190))
        cv.ellipse(x2, int(y2), 2, 2, (80, 198, 240, 160))
    for gx in range(0, 320, 32): cv.line(gx, 0, gx, 180, 1, (28, 44, 64, 100))
    for gy in range(0, 180, 32): cv.line(0, gy, 320, gy, 1, (28, 44, 64, 100))
    save_asset("Lab/workbench_bg.bmp", cv)
    # Menu hero background: electronic lab with glowing traces.
    cv = Canvas(320, 180, (0, 0, 0, 0))
    cv.rect(0, 0, 320, 180, (0, 0, 0, 0), 0, ((16, 24, 38, 255), (4, 6, 12, 255)))
    glow(cv, 245, 78, 130, (56, 170, 240, 160))
    glow(cv, 80, 150, 110, (255, 162, 64, 120))
    for i in range(18):
        y = 20 + i * 9
        cv.line(0, y, 320, y + (i % 2) * 4, 1, (28, 48, 70, 90))
    for i in range(10):
        x = 20 + i * 32
        cv.line(x, 0, x, 180, 1, (28, 48, 70, 80))
    for i in range(8):
        x = 30 + i * 38; y = 30 + (i * 19) % 120
        cv.rect(x, y, 26, 18, (18, 30, 46, 240), 3)
        for k in range(3): cv.line(x - 6, y + 4 + k * 5, x, y + 4 + k * 5, 2, (205, 158, 76, 255))
        glow(cv, x + 18, y + 8, 10, (72, 206, 255, 200))
        cv.ellipse(x + 18, y + 8, 3, 3, (98, 230, 255, 255))
    save_asset("Lab/menu_bg.bmp", cv)


def parse_catalog():
    text = open(CATALOG, encoding="utf-8").read()
    items = []
    for m in re.finditer(r'Add\(list, "([^"]+)", ComponentKind\.(\w+), "([^"]+)"', text):
        items.append((m.group(1), m.group(2), m.group(3)))
    return items


CATEGORY_COLORS = {
    "Gates": ("#2f7c9c", "#4fd0ff"), "Inputs": ("#2e6b4a", "#6ff2a6"), "Outputs": ("#8c3f3c", "#ff8b76"),
    "Combinational": ("#6a4d92", "#c59bff"), "Sequential": ("#8e6b2a", "#ffd05e"), "Memory": ("#3c5a86", "#7cbcff"),
    "Control": ("#7a4a32", "#ffad72"), "Buses": ("#356b74", "#79e2e8"), "Automation": ("#5a4a7a", "#b8a0ff"),
    "Custom": ("#54545c", "#d8d8e2")
}


def component_icon(key, kind, cat):
    base, accent = [hexc(c) for c in CATEGORY_COLORS.get(cat, ("#3c4658", "#bcd4f0"))]
    cv = Canvas(96, 64, (0, 0, 0, 0))
    cv.rect(6, 8, 84, 48, (0, 0, 0, 90), 8)
    cv.rect(5, 5, 86, 48, (0, 0, 0, 0), 7, (shade(base, 0.18), shade(base, -0.4)))
    cv.rect(7, 7, 82, 3, shade(base, 0.35), 1)
    cv.rect(7, 47, 82, 3, shade(base, -0.45), 1)
    # Pins
    for i in range(3):
        y = 14 + i * 11
        cv.line(0, y, 12, y, 3, (202, 168, 92, 255)); cv.line(84, y, 96, y, 3, (202, 168, 92, 255))
    k = kind
    if cat == "Gates":
        cv.ellipse(48, 29, 17, 17, shade(accent, -0.35)); cv.ellipse(48, 29, 13, 13, (18, 26, 38, 255))
        cv.line(28, 21, 48, 21, 3, accent); cv.line(28, 37, 48, 37, 3, accent)
        cv.line(52, 29, 72, 29, 3, accent)
        cv.ellipse(48, 29, 4, 4, accent)
    elif cat == "Outputs":
        if "segment" in key:
            cv.rect(24, 10, 48, 38, (18, 12, 12, 255), 4)
            for x, y, w, h in ((32, 14, 24, 4), (32, 27, 24, 4), (32, 40, 24, 4), (30, 18, 4, 7), (54, 18, 4, 7), (30, 31, 4, 7), (54, 31, 4, 7)):
                cv.rect(x, y, w, h, (255, 92, 72, 255), 1)
        elif "matrix" in key:
            for i in range(4):
                for j in range(4):
                    on = (i + j + 1) % 3 == 0
                    cv.rect(24 + i * 12, 12 + j * 8, 8, 5, (110, 255, 146, 255) if on else (30, 52, 40, 255), 1)
        elif "hex" in key or "binary" in key:
            cv.rect(22, 15, 52, 28, (8, 16, 20, 255), 3)
            for i in range(6): cv.rect(27 + i * 7, 22, 4, 14, accent if i % 2 == 0 else shade(accent, -0.5), 1)
        elif "buzzer" in key:
            cv.ellipse(48, 29, 15, 15, (42, 32, 24, 255)); cv.ellipse(48, 29, 9, 9, (15, 12, 10, 255)); cv.line(48, 29, 60, 20, 3, accent)
        else:
            glow(cv, 48, 29, 22, accent)
            cv.ellipse(48, 29, 11, 11, shade(accent, -0.25)); cv.ellipse(48, 29, 7, 7, accent)
    elif cat == "Inputs":
        cv.rect(28, 15, 40, 28, (18, 26, 34, 255), 4)
        if "clock" in k or "oscillator" in k or "signal" in k or "pulse" in k:
            pts = []
            for i in range(25):
                x = 28 + i * 1.6; y = 36 if (i // 4) % 2 == 0 else 21
                pts.append((x, y))
            for a, b in zip(pts, pts[1:]): cv.line(a[0], a[1], b[0], b[1], 2.5, accent)
        else:
            cv.ellipse(48, 29, 10, 10, (12, 18, 24, 255))
            cv.ellipse(48, 29, 6, 6, accent if "switch" not in k else shade(accent, 0.2))
            if "dip" in k or "selector" in k:
                for i in range(4): cv.rect(35 + i * 7, 20, 4, 10, accent, 1)
    elif cat == "Sequential":
        cv.rect(26, 12, 44, 34, (18, 22, 34, 255), 4)
        cv.line(32, 24, 64, 24, 2, accent); cv.line(32, 34, 58, 34, 2, shade(accent, 0.25))
        cv.ellipse(64, 42, 5, 5, accent); cv.line(64, 42, 70, 35, 2, accent)
    elif cat == "Memory":
        for i in range(4): cv.rect(24 + (i % 2) * 25, 13 + (i // 2) * 18, 21, 14, (18, 28, 44, 255), 2)
        for i in range(2): cv.rect(27 + i * 20, 17, 12, 6, accent, 1)
    elif cat == "Buses":
        for i in range(4): cv.line(22, 18 + i * 7, 74, 18 + i * 7, 3, accent if i % 2 == 0 else shade(accent, -0.35))
        cv.ellipse(20, 18, 3, 3, accent); cv.ellipse(76, 39, 3, 3, accent)
    elif cat == "Automation" or cat == "Control":
        cv.ellipse(48, 29, 15, 15, (16, 22, 34, 255))
        for i in range(6): cv.ellipse(48 + math.cos(i * TAU / 6) * 13, 29 + math.sin(i * TAU / 6) * 13, 3, 3, accent)
        cv.ellipse(48, 29, 6, 6, shade(accent, 0.3))
    else:
        cv.rect(26, 14, 44, 30, (18, 26, 40, 255), 3)
        for i in range(3): cv.line(32, 21 + i * 8, 64, 21 + i * 8, 2, accent)
    return cv


def make_components():
    for key, kind, cat in parse_catalog():
        save_asset("Components/" + key + ".bmp", component_icon(key, kind, {
            "And": "Gates", "Or": "Gates", "Not": "Gates", "Nand": "Gates", "Nor": "Gates", "Xor": "Gates", "Xnor": "Gates", "Buffer": "Gates", "TriStateBuffer": "Gates",
            "Switch": "Inputs", "PushButton": "Inputs", "DipSwitch": "Inputs", "Selector": "Inputs", "DigitalInput": "Inputs", "PulseGenerator": "Inputs", "Clock": "Inputs", "Oscillator": "Inputs", "SignalGenerator": "Inputs",
            "Led": "Outputs", "LedRgb": "Outputs", "Lamp": "Outputs", "Buzzer": "Outputs", "SevenSegment": "Outputs", "LedMatrix": "Outputs", "HexDisplay": "Outputs", "BinaryIndicator": "Outputs", "DigitalOutput": "Outputs",
            "Mux": "Combinational", "Demux": "Combinational", "Encoder": "Combinational", "Decoder": "Combinational", "Comparator": "Combinational", "HalfAdder": "Combinational", "FullAdder": "Combinational", "Adder": "Combinational", "Subtractor": "Combinational", "Alu": "Combinational",
            "SrLatch": "Sequential", "SrFlipFlop": "Sequential", "DFlipFlop": "Sequential", "JkFlipFlop": "Sequential", "TFlipFlop": "Sequential", "DLatch": "Sequential", "Register": "Sequential", "BinaryCounter": "Sequential", "DecadeCounter": "Sequential", "ShiftRegister": "Sequential",
            "MemoryBit": "Memory", "RegisterFile": "Memory", "Ram": "Memory", "Rom": "Memory",
            "Bus4": "Buses", "Bus8": "Buses", "Bus16": "Buses", "BusCustom": "Buses", "BusSplitter": "Buses", "BusMerger": "Buses",
            "Timer": "Control", "ProgrammableCounter": "Control", "TimeComparator": "Control", "SequenceGenerator": "Control", "StateController": "Control", "LogicRelay": "Control", "AutomationModule": "Control",
            "PresenceSensor": "Automation", "TemperatureSensor": "Automation", "Motor": "Automation", "CustomSubcircuit": "Custom"
        }.get(kind, cat)))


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
    wav_write("Audio/sfx_click.wav", s_tone(700, 880, 0.045, 0.26, "square"))
    wav_write("Audio/sfx_place.wav", s_seq(s_tone(420, 520, 0.05, 0.28, "triangle"), s_tone(620, 760, 0.07, 0.24, "sine")))
    wav_write("Audio/sfx_wire.wav", s_mix(s_tone(280, 520, 0.12, 0.22, "triangle"), s_noise(0.08, 0.14, 3)))
    wav_write("Audio/sfx_connect.wav", s_seq(s_tone(880, 990, 0.05, 0.26, "sine"), s_tone(1320, 1320, 0.08, 0.24, "sine")))
    wav_write("Audio/sfx_error.wav", s_tone(240, 130, 0.16, 0.34, "saw"))
    wav_write("Audio/sfx_toggle.wav", s_tone(420, 680, 0.055, 0.28, "square"))
    wav_write("Audio/sfx_success.wav", s_seq(s_tone(660, 660, 0.07, 0.28, "sine"), s_tone(880, 880, 0.07, 0.28, "sine"), s_tone(1320, 1320, 0.14, 0.3, "sine")))
    wav_write("Audio/sfx_fail.wav", s_seq(s_tone(330, 300, 0.14, 0.32, "square"), s_tone(220, 180, 0.2, 0.32, "square")))
    wav_write("Audio/sfx_step.wav", s_tone(980, 980, 0.03, 0.22, "square"))
    wav_write("Audio/sfx_confirm.wav", s_seq(s_tone(600, 760, 0.06, 0.26, "sine"), s_tone(920, 1080, 0.1, 0.28, "sine")))
    wav_write("Audio/sfx_alarm.wav", s_seq(s_tone(880, 880, 0.12, 0.28, "square"), s_tone(660, 660, 0.12, 0.26, "square"), s_tone(880, 880, 0.12, 0.28, "square")))
    n = int(4.0 * RATE); amb = []
    for i in range(n):
        t = i / RATE; p = t / 4.0; edge = min(1, p * 35, (1 - p) * 35)
        amb.append((0.04 * math.sin(TAU * 50 * t) + 0.02 * math.sin(TAU * 100 * t) + 0.012 * math.sin(TAU * 2.5 * t)) * edge)
    wav_write("Audio/ambience_lab.wav", amb)


def main():
    os.makedirs(ASSETS, exist_ok=True)
    make_logo(); make_backgrounds(); make_components(); make_audio()
    print("Generated CIRCUIT MASTER assets in", ASSETS)


if __name__ == "__main__":
    main()
