#!/usr/bin/env python3
"""Generates the original epic score used exclusively by the Ancient Wars: Sparta trailers.

The cue is synthesized from scratch (war drums, low strings, brass, choir formants, risers and
impacts) with the standard library only. Usage:

    python3 docs/scripts/macos/generate_trailer_music.py
"""
import math
import os
import random
import sys
import wave
from array import array

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
OUT_DIR = os.path.join(ROOT, "docs", "videos", "audio")
SR = 44100
TAU = math.pi * 2.0
BPM = 96.0
BEAT = 60.0 / BPM
BAR = BEAT * 4.0

SEMITONES = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5,
             "F#": 6, "Gb": 6, "G": 7, "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}


def nf(name):
    if isinstance(name, (int, float)):
        midi = name
    else:
        midi = 12 * (int(name[-1]) + 1) + SEMITONES[name[:-1]]
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def clamp(x, lo, hi):
    return lo if x < lo else hi if x > hi else x


def apply_fade(samples, attack=0.004, release=0.02):
    count = len(samples)
    if count == 0:
        return samples
    a = min(count // 2, int(attack * SR))
    r = min(count // 2, int(release * SR))
    for i in range(a):
        samples[i] *= i / max(1, a)
    for i in range(r):
        samples[count - 1 - i] *= i / max(1, r)
    return samples


def add_mono(left, right, start_sec, samples, gain=1.0, pan=0.0):
    length = len(left)
    if length == 0 or not samples:
        return
    pan = clamp(pan, -1.0, 1.0)
    gl = gain * (1.0 - max(0.0, pan))
    gr = gain * (1.0 + min(0.0, pan))
    start = int(round(start_sec * SR)) % length
    count = len(samples)
    first = min(count, length - start)
    for i in range(first):
        v = samples[i]
        left[start + i] += v * gl
        right[start + i] += v * gr
    rest = count - first
    for i in range(rest):
        v = samples[first + i]
        left[i] += v * gl
        right[i] += v * gr


def write_wav(path, left, right, peak=0.92):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = len(left)
    max_abs = 0.0
    for ch in (left, right):
        for v in ch:
            av = abs(v)
            if av > max_abs:
                max_abs = av
    scale = (peak / max_abs) if max_abs > 1e-9 else 0.0
    out = array("h")
    for i in range(frames):
        s0 = clamp(int(round(left[i] * scale * 32767.0)), -32767, 32767)
        s1 = clamp(int(round(right[i] * scale * 32767.0)), -32767, 32767)
        out.append(s0)
        out.append(s1)
    with wave.open(path, "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(SR)
        wav.writeframes(out.tobytes())
    return frames / float(SR)


def make_table(amps, size=1024):
    table = []
    for i in range(size):
        a = TAU * i / size
        v = 0.0
        for k, amp in enumerate(amps, 1):
            v += amp * math.sin(k * a)
        table.append(v)
    peak = max(abs(v) for v in table) or 1.0
    return [v / peak for v in table]


TAB_BRASS = make_table([0.68, 1.0, 0.78, 0.56, 0.44, 0.32, 0.23, 0.16, 0.1, 0.06])
TAB_HORN = make_table([1.0, 0.66, 0.52, 0.36, 0.25, 0.17, 0.11, 0.07, 0.04])
TAB_STRINGS = make_table([0.9, 0.62, 0.46, 0.34, 0.25, 0.18, 0.13, 0.09, 0.06, 0.04])
TAB_CHOIR = make_table([1.0, 0.44, 0.36, 0.23, 0.18, 0.13, 0.09, 0.06, 0.04])
TAB_BASS = make_table([1.0, 0.46, 0.24, 0.12, 0.06, 0.03])
TAB_ANVIL = make_table([1.0, 0.5, 0.75, 0.3, 0.55, 0.2, 0.35, 0.12])


def render_tone(freq, dur, table, attack=0.02, decay=0.12, sustain=0.78, release=0.12,
                vibrato_rate=5.0, vibrato_depth=0.003, breath=0.0, seed=0, glide=0.0):
    count = max(1, int(dur * SR))
    out = array("f", [0.0]) * count
    size = len(table)
    mask = size - 1
    rng = random.Random(seed)
    phase = 0.0
    nz = 0.0
    vr = TAU * vibrato_rate / SR
    attack = max(0.0005, attack)
    release = max(0.0005, release)
    for i in range(count):
        t = i / SR
        if t < attack:
            env = t / attack
        elif t < attack + decay:
            env = 1.0 - (1.0 - sustain) * ((t - attack) / decay)
        elif t < dur - release:
            env = sustain
        else:
            env = max(0.0, sustain * (dur - t) / release)
        f = freq * (1.0 + vibrato_depth * math.sin(vr * i))
        if glide:
            f *= 1.0 + glide * max(0.0, 1.0 - t / max(0.001, dur * 0.4))
        phase += f / SR
        idx = phase * size
        i0 = int(idx) & mask
        frac = idx - int(idx)
        v = table[i0] * (1.0 - frac) + table[(i0 + 1) & mask] * frac
        if breath > 0.0:
            r = rng.uniform(-1.0, 1.0)
            nz += 0.16 * (r - nz)
            v += nz * breath
        out[i] = v * env
    return out


def render_drum_low(dur=0.55, start_f=112.0, end_f=44.0, decay=0.19, noise=0.4, seed=0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = array("f", [0.0]) * count
    phase = 0.0
    nz = 0.0
    for i in range(count):
        t = i / SR
        f = end_f + (start_f - end_f) * math.exp(-t / 0.05)
        phase += TAU * f / SR
        env = math.exp(-t / decay)
        r = rng.uniform(-1.0, 1.0)
        nz += 0.24 * (r - nz)
        out[i] = (math.sin(phase) * 0.95 + nz * noise * math.exp(-t / (decay * 0.3))) * env
    apply_fade(out, 0.001, 0.03)
    return out


def render_drum_mid(dur=0.22, freq=182.0, decay=0.075, noise=0.5, seed=0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = array("f", [0.0]) * count
    phase = 0.0
    nz = 0.0
    for i in range(count):
        t = i / SR
        phase += TAU * (freq * (0.86 + 0.35 * math.exp(-t / 0.02))) / SR
        r = rng.uniform(-1.0, 1.0)
        nz += 0.4 * (r - nz)
        env = math.exp(-t / decay)
        out[i] = (math.sin(phase) * 0.55 + nz * noise) * env
    apply_fade(out, 0.001, 0.02)
    return out


def render_cymbal(dur=2.2, seed=0, decay=0.9, hp=True):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = array("f", [0.0]) * count
    lp = 0.0
    prev = 0.0
    prev2 = 0.0
    for i in range(count):
        t = i / SR
        r = rng.uniform(-1.0, 1.0)
        lp += 0.55 * (r - lp)
        hp1 = r - lp
        hp2 = hp1 - prev
        prev = hp1
        if hp:
            hp2 = hp2 - prev2
            prev2 = hp1
        env = min(1.0, t / 0.012) * math.exp(-t / decay)
        out[i] = hp2 * env
    apply_fade(out, 0.002, 0.08)
    return out


def render_riser(dur=3.0, seed=0, start_f=110.0, end_f=880.0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = array("f", [0.0]) * count
    lp = 0.0
    phase = 0.0
    for i in range(count):
        t = i / count
        f = start_f + (end_f - start_f) * (t * t)
        phase += TAU * f / SR
        r = rng.uniform(-1.0, 1.0)
        cutoff = 0.02 + 0.35 * t
        lp += cutoff * (r - lp)
        env = (t ** 1.7) * (1.0 - max(0.0, (t - 0.94) / 0.06))
        out[i] = (lp * 0.6 + math.sin(phase) * 0.35) * env
    return out


def render_impact(dur=2.4, seed=0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = array("f", [0.0]) * count
    phase = 0.0
    nz = 0.0
    for i in range(count):
        t = i / SR
        f = 42.0 + 55.0 * math.exp(-t / 0.09)
        phase += TAU * f / SR
        r = rng.uniform(-1.0, 1.0)
        nz += 0.08 * (r - nz)
        env = math.exp(-t / 0.55)
        out[i] = (math.sin(phase) * 0.85 + nz * 0.8 * math.exp(-t / 0.16)) * env
    apply_fade(out, 0.002, 0.1)
    return out


class Track:
    def __init__(self, bars):
        self.bars = bars
        self.length = self.bars * BAR
        self.frames = int(round(self.length * SR))
        self.left = array("f", [0.0]) * self.frames
        self.right = array("f", [0.0]) * self.frames

    def t(self, bar, beat=0.0):
        return bar * BAR + beat * BEAT

    def note(self, time, name, dur, table, gain=0.2, pan=0.0, attack=0.03, decay=0.1, sustain=0.82,
             release=0.12, vibrato_rate=5.0, vibrato_depth=0.003, breath=0.0, seed=1, glide=0.0, echo=0.0):
        samples = render_tone(nf(name), dur, table, attack, decay, sustain, release, vibrato_rate,
                              vibrato_depth, breath, seed, glide)
        add_mono(self.left, self.right, time, samples, gain, pan)
        if echo > 0.0:
            add_mono(self.left, self.right, time + 0.32, samples, gain * 0.34, -pan * 0.8)
            add_mono(self.left, self.right, time + 0.61, samples, gain * 0.16, pan * 0.6)

    def chord(self, time, names, dur, table=TAB_CHOIR, gain=0.08, attack=0.4, release=0.5, spread=0.5, seed=1):
        for j, name in enumerate(names):
            for k, det in enumerate((-0.0035, 0.0035)):
                samples = render_tone(nf(name) * (1.0 + det), dur, table, attack, 0.3, 0.84, release,
                                      4.6 + j * 0.15, 0.003, 0.03, seed + j * 13 + k)
                add_mono(self.left, self.right, time, samples, gain, (-spread if k == 0 else spread) + (j - 1) * 0.16)

    def horn(self, time, name, dur, gain=0.2, pan=0.0, seed=1, echo=0.4):
        self.note(time, name, dur, TAB_BRASS, gain, pan, 0.08, 0.18, 0.86, 0.24, 4.8, 0.004, 0.02, seed, 0.0, echo)
        self.note(time + 0.02, name, dur, TAB_HORN, gain * 0.5, -pan, 0.1, 0.2, 0.84, 0.25, 4.6, 0.004, 0.02, seed + 3)

    def bass(self, time, name, dur, gain=0.3, pan=0.0):
        self.note(time, name, dur, TAB_BASS, gain, pan, 0.01, 0.06, 0.72, 0.12, 2.0, 0.001, 0.0, int(time * 100) + 7)

    def low_drum(self, time, gain=0.55, pan=0.0, seed=1, start_f=112.0, end_f=44.0):
        add_mono(self.left, self.right, time, render_drum_low(0.55, start_f, end_f, 0.19, 0.42, seed), gain, pan)

    def mid_drum(self, time, gain=0.24, pan=0.0, seed=1, freq=185.0):
        add_mono(self.left, self.right, time, render_drum_mid(0.22, freq, 0.075, 0.52, seed), gain, pan)

    def cymbal(self, time, gain=0.17, pan=0.0, seed=1, dur=2.2, decay=0.9):
        add_mono(self.left, self.right, time, render_cymbal(dur, seed, decay), gain, pan)

    def riser(self, time, dur, gain=0.22, pan=0.0, seed=1):
        add_mono(self.left, self.right, time, render_riser(dur, seed, 90.0, 780.0), gain, pan)

    def impact(self, time, gain=0.6, pan=0.0, seed=1):
        add_mono(self.left, self.right, time, render_impact(2.4, seed), gain, pan)


def build_epic_score(seconds):
    """24-bar (60 s), 12-bar (30 s) or 6-bar (15 s) epic trailer cue."""
    bars = int(round(seconds / BAR))
    tr = Track(bars)
    rng = random.Random(20261223 + bars)

    # D minor epic progression: Dm - Bb - F - C - Gm - Dm - Bb - A.
    roots = ["D2", "Bb1", "F2", "C2", "G1", "D2", "Bb1", "A1"]
    chords = [
        ["D3", "F3", "A3", "D4"], ["Bb2", "D3", "F3", "Bb3"], ["F2", "A2", "C3", "F3"],
        ["C3", "E3", "G3", "C4"], ["G2", "Bb2", "D3", "G3"], ["D3", "F3", "A3", "D4"],
        ["Bb2", "D3", "F3", "Bb3"], ["A2", "C#3", "E3", "A3"]
    ]
    scale = ["D4", "F4", "G4", "A4", "Bb4", "C5", "D5", "E5", "F5"]

    # Structural plan per duration.
    if seconds <= 16:
        build_start, theme_start, climax_start, final_bar = 0, 0, 3, bars - 1
        intro = 0
    elif seconds <= 31:
        build_start, theme_start, climax_start, final_bar = 0, 3, 8, bars - 1
        intro = 2
    else:
        build_start, theme_start, climax_start, final_bar = 0, 6, 14, bars - 1
        intro = 4

    # Opening atmosphere: low drone + distant horn call + soft cymbal.
    tr.bass(0.0, "D1", BAR * (intro + 2) if intro else BAR * 2.2, 0.28, 0.0)
    tr.chord(0.0, ["D3", "A3", "D4"], BAR * (intro + 2) if intro else BAR * 2.0, TAB_STRINGS, 0.06, 0.9, 0.8)
    tr.cymbal(0.0, 0.10, -0.2, 3, 3.0, 1.4)
    if seconds >= 30:
        tr.horn(0.05, "D3", 2.4, 0.18, -0.15, 11, 0.8)
        tr.horn(1.35, "A3", 2.2, 0.17, 0.15, 13, 0.8)
        tr.horn(2.65, "F4", 2.4, 0.19, -0.05, 17, 0.8)
        if seconds >= 55:
            tr.horn(4.0, "D4", 2.2, 0.16, 0.1, 19, 0.7)
            tr.horn(5.25, "C4", 2.8, 0.18, -0.1, 23, 0.7)
            tr.riser(8.6, 2.0, 0.16, 0.1, 29)
            tr.cymbal(10.5, 0.14, 0.15, 31, 2.4, 1.0)

    # Entries, drums and ostinato.
    for bar in range(bars):
        t0 = tr.t(bar)
        active = bar >= max(0, intro - 1)
        climax = bar >= climax_start
        final = bar == final_bar
        root = roots[bar % len(roots)]
        chord = chords[bar % len(chords)]

        if final:
            tr.impact(t0, 0.65, 0.0, 101 + bar)
            tr.low_drum(t0, 0.75, 0.0, 200 + bar, 105.0, 38.0)
            tr.chord(t0, chord, min(2.1, tr.length - t0), TAB_CHOIR, 0.12, 0.06, 1.2, 0.55, 300 + bar)
            tr.horn(t0, "D4", min(2.0, tr.length - t0), 0.26, 0.0, 400 + bar, 0.5)
            tr.horn(t0, "D3", min(2.0, tr.length - t0), 0.22, -0.1, 410 + bar, 0.5)
            tr.cymbal(t0, 0.2, 0.0, 500 + bar, 2.4, 1.2)
            break

        if active:
            # Driving low-string ostinato in eighth notes.
            pattern = [root, root, root, root, root, root, root, root]
            if bar % 4 == 1:
                pattern = [root, root, root, root, "F2", "F2", root, root]
            elif bar % 4 == 2:
                pattern = [root, root, root, root, "A2", "A2", "G2", "G2"]
            elif bar % 4 == 3:
                pattern = [root, root, "C2", "C2", root, root, "D2", "D2"]
            for step, note_name in enumerate(pattern):
                vel = 0.22 if step % 4 == 0 else 0.15
                if climax:
                    vel *= 1.22
                tr.note(t0 + step * BEAT * 0.5, note_name, BEAT * 0.68, TAB_STRINGS, vel, -0.25 + (step % 2) * 0.12,
                        0.008, 0.035, 0.66, 0.07, 2.0, 0.001, 0.02, 600 + bar * 17 + step)
            # Eighth-note string pulse for movement.
            if bar >= theme_start:
                for step in range(8):
                    n = chord[1 + (step % 3)]
                    tr.note(t0 + step * BEAT * 0.25, n, BEAT * 0.3, TAB_STRINGS, 0.075,
                            -0.45 if step % 2 == 0 else 0.45, 0.01, 0.03, 0.5, 0.06, 2.0, 0.001, 0.02,
                            700 + bar * 31 + step)
            # War drums.
            if bar >= build_start:
                tr.low_drum(t0, 0.52 if not climax else 0.68, 0.0, 800 + bar, 112.0, 44.0)
                tr.low_drum(t0 + BEAT * 2.0, 0.36, 0.0, 815 + bar, 106.0, 46.0)
                if bar >= theme_start:
                    for step in range(8):
                        if step in (0, 4):
                            continue
                        g = 0.16 if step % 2 else 0.2
                        pan = -0.35 if step % 2 == 0 else 0.35
                        if climax and step in (2, 6):
                            g += 0.12
                        tr.mid_drum(t0 + step * BEAT * 0.5, g * (1.18 if climax else 1.0), pan, 900 + bar * 11 + step,
                                    168.0 + (step % 3) * 22.0)
                if climax:
                    for step in range(16):
                        if step % 2 == 1:
                            tr.mid_drum(t0 + step * BEAT * 0.25, 0.07, 0.45 if step % 4 == 1 else -0.45,
                                        950 + bar * 13 + step, 240.0 + (step % 4) * 18.0)
                    tr.cymbal(t0, 0.11, 0.2, 980 + bar, 1.8, 0.7)
            # Choir + strings harmony.
            if bar >= theme_start:
                chord_gain = 0.075 if not climax else 0.1
                tr.chord(t0, chord, BAR * 0.98, TAB_CHOIR, chord_gain, 0.12 if climax else 0.25, 0.22, 0.5, 1000 + bar)
                tr.chord(t0, [chord[0], chord[2], chord[3]], BAR * 0.98, TAB_STRINGS, 0.05,
                         0.2, 0.35, 0.45, 1100 + bar)
            # Low brass pedal.
            tr.bass(t0, root, BAR * 0.92, 0.22 if not climax else 0.28, 0.0)
            if climax:
                tr.horn(t0, chord[3], BAR * 0.92, 0.085, 0.25, 1200 + bar, 0.3)
        else:
            # Slow intro pulse.
            tr.low_drum(t0, 0.22, 0.0, 1300 + bar, 96.0, 42.0)

    # Heroic theme phrases.
    theme_a = [
        ("D4", 1.5), ("F4", 0.5), ("A4", 1.0), ("G4", 0.5), ("F4", 0.5), ("E4", 1.0), ("D4", 1.0),
        ("F4", 0.5), ("G4", 0.5), ("A4", 1.0), ("C5", 1.0), ("Bb4", 0.5), ("A4", 0.5), ("G4", 1.0), ("A4", 1.0),
        ("D4", 0.5), ("F4", 0.5), ("A4", 1.0), ("Bb4", 1.0), ("A4", 0.5), ("G4", 0.5), ("F4", 1.0), ("E4", 0.5), ("D4", 1.5)
    ]
    theme_b = [
        ("A4", 1.0), ("C5", 0.5), ("D5", 1.5), ("C5", 0.5), ("Bb4", 0.5), ("A4", 0.5), ("G4", 1.0), ("A4", 1.5),
        ("F4", 0.5), ("G4", 0.5), ("A4", 1.0), ("Bb4", 0.5), ("C5", 0.5), ("D5", 1.0), ("C5", 0.5), ("Bb4", 0.5), ("A4", 1.0)
    ]

    def play_phrase(phrase, start_bar, start_beat, gain, transpose=0, climax=False):
        beat_pos = start_beat
        for idx, (note_name, length) in enumerate(phrase):
            t = tr.t(start_bar, beat_pos)
            if t >= tr.length - 0.1:
                return
            dur = length * BEAT * 0.94
            midi = 12 * (int(note_name[-1]) + 1) + SEMITONES[note_name[:-1]] + transpose
            tr.horn(t, midi, dur, gain * (1.12 if climax else 1.0), -0.18 if idx % 2 == 0 else 0.18,
                    1500 + start_bar * 37 + idx, 0.38)
            # Octave sparkle / choir vowel reinforcement in climax.
            if climax:
                tr.note(t, midi + 12, dur, TAB_STRINGS, gain * 0.25, 0.35, 0.05, 0.15, 0.7, 0.16, 4.5, 0.003, 0.03,
                        1700 + idx)
            beat_pos += length
            while beat_pos >= 4.0:
                beat_pos -= 4.0
                start_bar += 1

    if theme_start < final_bar:
        # First statement.
        phrase_start_bar = theme_start
        play_phrase(theme_a, phrase_start_bar, 0.0, 0.17)
        if seconds >= 30:
            play_phrase(theme_b, phrase_start_bar + 4, 0.0, 0.18)
        if seconds >= 55:
            play_phrase(theme_a, phrase_start_bar + 8, 0.0, 0.19, climax=True)
            play_phrase(theme_b, phrase_start_bar + 12, 0.0, 0.2, transpose=0, climax=True)
        elif seconds >= 30:
            # Keep the second half strong for 30 s edits.
            play_phrase(theme_a, phrase_start_bar + 8 if phrase_start_bar + 8 < final_bar else phrase_start_bar, 0.0, 0.16, climax=True)

    # Climax impact, cymbal swells and risers.
    if climax_start < bars:
        tc = tr.t(climax_start)
        tr.riser(max(0.0, tc - 2.2), 2.2, 0.24, 0.1, 1800)
        tr.impact(tc, 0.55, 0.0, 1801)
        tr.cymbal(tc, 0.22, -0.15, 1803, 3.0, 1.2)
        if climax_start + 4 < bars:
            tr.impact(tr.t(climax_start + 4), 0.4, 0.0, 1805)
            tr.cymbal(tr.t(climax_start + 4), 0.16, 0.2, 1807, 2.4, 0.9)

    if seconds >= 55:
        # Grand final lift into the last bar.
        tr.riser(tr.t(bars - 1) - 2.6, 2.6, 0.26, -0.1, 1901)

    # Soft master fades to avoid clicks.
    fade_in = int(0.05 * SR)
    fade_out = int(0.65 * SR)
    for i in range(fade_in):
        g = i / fade_in
        tr.left[i] *= g
        tr.right[i] *= g
    for i in range(fade_out):
        g = i / fade_out
        idx = tr.frames - 1 - i
        tr.left[idx] *= g
        tr.right[idx] *= g
    return tr


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    durations = (15, 30, 60)
    if len(sys.argv) > 1:
        durations = tuple(float(v) if "." in v or v not in ("15", "30", "60") else int(v) for v in sys.argv[1:])
    for seconds in durations:
        track = build_epic_score(float(seconds))
        label = ("%g" % seconds)
        path = os.path.join(OUT_DIR, "trailer_epic_%ss.wav" % label)
        length = write_wav(path, track.left, track.right, 0.92)
        print("trailer music %-8s %6.2fs  %s" % (label + "s", length, os.path.basename(path)))


if __name__ == "__main__":
    main()
