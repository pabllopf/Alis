#!/usr/bin/env python3
"""Generates the original soundtrack, ambience beds, sound effects and voice cues.

Every sample is synthesised procedurally from scratch (physical-modelled plucks, additive
horns/reeds/flutes, membrane drums, filtered noise, formant voices). No audio from the
reference game or any third party is copied. Usage:

    python3 docs/scripts/macos/generate_audio_assets.py            # generate everything
    python3 docs/scripts/macos/generate_audio_assets.py music_     # only clips whose name contains prefix
"""
import json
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
AUDIO_ROOT = os.path.join(ROOT, "Assets", "Audio")
MUSIC_DIR = os.path.join(AUDIO_ROOT, "Music")
AMBIENCE_DIR = os.path.join(AUDIO_ROOT, "Ambience")
SFX_DIR = os.path.join(AUDIO_ROOT, "Sfx")
VOICE_DIR = os.path.join(AUDIO_ROOT, "Voice")
VOICE_UNIT_DIR = os.path.join(VOICE_DIR, "Units")

SR = 22050
TAU = math.pi * 2.0
FILTER = sys.argv[1] if len(sys.argv) > 1 else ""

# ---------------------------------------------------------------------------
# Note & general helpers
# ---------------------------------------------------------------------------
_SEMITONES = {
    "C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6,
    "Gb": 6, "G": 7, "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11,
}


def n(name):
    """Returns the MIDI note number of a note name such as D4 or Bb3."""
    if isinstance(name, int):
        return name
    if len(name) >= 2 and name[-1].isdigit():
        return 12 * (int(name[-1]) + 1) + _SEMITONES[name[:-1]]
    raise ValueError("Unknown note " + name)


def nf(name):
    """MIDI note number to frequency in Hz."""
    m = n(name)
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


def clamp(x, lo, hi):
    return lo if x < lo else hi if x > hi else x


def apply_fade(samples, attack=0.004, release=0.01):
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


def mix_mono(buf, start_sec, samples, gain=1.0):
    start = int(round(start_sec * SR))
    if start < 0:
        samples = samples[-start:]
        start = 0
    end = min(len(buf), start + len(samples))
    for i in range(start, end):
        buf[i] += samples[i - start] * gain


def add_mono(left, right, start_sec, samples, gain=1.0, pan=0.0, loop=True):
    length = len(left)
    if length == 0 or not samples:
        return
    pan = clamp(pan, -1.0, 1.0)
    gl = gain * (1.0 - max(0.0, pan))
    gr = gain * (1.0 + min(0.0, pan))
    start = int(round(start_sec * SR))
    count = len(samples)
    if loop:
        start %= length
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
    else:
        if start >= length:
            return
        count = min(count, length - start)
        for i in range(count):
            v = samples[i]
            left[start + i] += v * gl
            right[start + i] += v * gr


def write_wav(path, channels, peak=0.86, peak_limit=None):
    """Normalises one or more float channels jointly and writes 16-bit PCM WAV."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if isinstance(channels[0], (int, float)):
        channels = [channels]
    frames = len(channels[0])
    max_abs = 0.0
    for ch in channels:
        for v in ch:
            av = abs(v)
            if av > max_abs:
                max_abs = av
    scale = (peak / max_abs) if max_abs > 1e-9 else 0.0
    if peak_limit is not None and max_abs > 0:
        scale = min(scale, peak_limit / max_abs)
    interleaved = array("h")
    if len(channels) == 1:
        ch0 = channels[0]
        for i in range(frames):
            s = int(round(ch0[i] * scale * 32767.0))
            interleaved.append(clamp(s, -32767, 32767))
    else:
        ch0, ch1 = channels[0], channels[1]
        for i in range(frames):
            s0 = int(round(ch0[i] * scale * 32767.0))
            s1 = int(round(ch1[i] * scale * 32767.0))
            interleaved.append(clamp(s0, -32767, 32767))
            interleaved.append(clamp(s1, -32767, 32767))
    with wave.open(path, "wb") as wav:
        wav.setnchannels(len(channels))
        wav.setsampwidth(2)
        wav.setframerate(SR)
        wav.writeframes(interleaved.tobytes())
    return frames / float(SR)


def fold_seamless(left, right, total_frames, overlap_frames):
    """Folds a longer buffer into a seamless loop with an equal-power crossfade."""
    out_l = array("f", [0.0]) * total_frames
    out_r = array("f", [0.0]) * total_frames
    for i in range(total_frames):
        if i < overlap_frames:
            t = i / float(overlap_frames)
            a = math.sin(t * math.pi * 0.5)
            b = math.cos(t * math.pi * 0.5)
            out_l[i] = left[i] * a + left[total_frames + i] * b
            out_r[i] = right[i] * a + right[total_frames + i] * b
        else:
            out_l[i] = left[i]
            out_r[i] = right[i]
    return out_l, out_r


# ---------------------------------------------------------------------------
# Instruments & synthesis primitives
# ---------------------------------------------------------------------------
def make_table(harmonics, size=1024):
    table = []
    for i in range(size):
        a = TAU * i / size
        v = 0.0
        for k, amp in enumerate(harmonics, 1):
            v += amp * math.sin(k * a)
        table.append(v)
    peak = max(abs(v) for v in table) or 1.0
    return [v / peak for v in table]


def _table_from_amps(amps):
    return make_table(amps)


TAB_HORN = _table_from_amps([1.0, 0.62, 0.5, 0.34, 0.24, 0.16, 0.11, 0.07, 0.04])
TAB_BRASS = _table_from_amps([0.72, 0.95, 0.68, 0.5, 0.4, 0.28, 0.2, 0.14, 0.09, 0.05])
TAB_REED = _table_from_amps([0.85, 0.75, 0.62, 0.5, 0.38, 0.3, 0.24, 0.18, 0.13, 0.09, 0.06])
TAB_FLUTE = _table_from_amps([1.0, 0.28, 0.14, 0.07, 0.035, 0.015])
TAB_PAD = _table_from_amps([1.0, 0.32, 0.14, 0.06, 0.03])
TAB_BASS = _table_from_amps([1.0, 0.52, 0.26, 0.12, 0.06])
TAB_CHOIR = _table_from_amps([1.0, 0.42, 0.34, 0.2, 0.16, 0.11, 0.07, 0.04])


def render_tone(freq, dur, table, attack=0.02, decay=0.12, sustain=0.78, release=0.09,
                vibrato_rate=5.0, vibrato_depth=0.0035, breath=0.0, seed=0, bend_start=0.0,
                bend_time=0.0, table_mix=None, mix_amount=0.0):
    """Wavetable oscillator with ADSR envelope, vibrato, optional pitch bend and breath noise."""
    count = max(1, int(dur * SR))
    out = array("f", [0.0]) * count
    size = len(table)
    mask = size - 1
    rng = random.Random(seed)
    phase = 0.0
    phase2 = 0.0
    nz = 0.0
    attack = max(0.0005, attack)
    release = max(0.0005, release)
    vr = TAU * vibrato_rate / SR
    for i in range(count):
        t = i / SR
        # ADSR
        if t < attack:
            env = t / attack
        elif t < attack + decay:
            env = 1.0 - (1.0 - sustain) * ((t - attack) / decay)
        elif t < dur - release:
            env = sustain
        else:
            env = max(0.0, sustain * (dur - t) / release)
        vib = 1.0 + vibrato_depth * math.sin(vr * i)
        bend = 1.0
        if bend_time > 0.0 and t < bend_time:
            bend = 1.0 + bend_start * (1.0 - t / bend_time)
        f = freq * vib * bend
        phase += f / SR
        idx = phase * size
        i0 = int(idx) & mask
        frac = idx - int(idx)
        v = table[i0] * (1.0 - frac) + table[(i0 + 1) & mask] * frac
        if table_mix is not None and mix_amount > 0.0:
            phase2 += f * 0.501 / SR
            idx2 = phase2 * size
            j0 = int(idx2) & mask
            frac2 = idx2 - int(idx2)
            v2 = table_mix[j0] * (1.0 - frac2) + table_mix[(j0 + 1) & mask] * frac2
            v = v * (1.0 - mix_amount) + v2 * mix_amount
        if breath > 0.0:
            r = rng.uniform(-1.0, 1.0)
            nz += 0.18 * (r - nz)
            v += nz * breath
        out[i] = v * env
    return out


def render_pluck(freq, dur, seed=0, decay=0.995, bright=0.5, gain=1.0):
    """Karplus-Strong plucked string with a noise excitation and optional pick position."""
    count = max(1, int(dur * SR))
    period = max(2, int(round(SR / freq)))
    rng = random.Random(seed)
    delay = [rng.uniform(-1.0, 1.0) for _ in range(period)]
    # Blend the excitation for brighter/duller attack.
    for _ in range(1 + int((1.0 - bright) * 3)):
        prev = delay[-1]
        for i in range(period):
            cur = delay[i]
            delay[i] = 0.5 * (cur + prev)
            prev = cur
    out = [0.0] * count
    idx = 0
    d = decay
    for i in range(count):
        v = delay[idx]
        nxt = (idx + 1) % period
        delay[idx] = d * ((0.5 * v) + (0.5 * delay[nxt]))
        out[i] = v
        idx = nxt
    apply_fade(out, 0.002, 0.02)
    if gain != 1.0:
        for i in range(count):
            out[i] *= gain
    return out


def render_drum_low(dur=0.45, start_f=115.0, end_f=47.0, decay=0.16, noise=0.35, seed=0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = [0.0] * count
    phase = 0.0
    nz = 0.0
    for i in range(count):
        t = i / SR
        f = end_f + (start_f - end_f) * math.exp(-t / 0.045)
        phase += TAU * f / SR
        env = math.exp(-t / decay)
        r = rng.uniform(-1.0, 1.0)
        nz += 0.25 * (r - nz)
        out[i] = (math.sin(phase) * 0.95 + nz * noise * math.exp(-t / (decay * 0.35))) * env
    apply_fade(out, 0.001, 0.025)
    return out


def render_drum_mid(dur=0.2, freq=185.0, decay=0.075, noise=0.5, seed=0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = [0.0] * count
    phase = 0.0
    nz = 0.0
    for i in range(count):
        t = i / SR
        phase += TAU * (freq * (0.86 + 0.35 * math.exp(-t / 0.02))) / SR
        r = rng.uniform(-1.0, 1.0)
        nz += 0.42 * (r - nz)
        env = math.exp(-t / decay)
        out[i] = (math.sin(phase) * 0.55 + nz * noise) * env
    apply_fade(out, 0.001, 0.02)
    return out


def render_shaker(dur=0.075, seed=0, decay=0.022):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = [0.0] * count
    prev = 0.0
    prev2 = 0.0
    for i in range(count):
        t = i / SR
        r = rng.uniform(-1.0, 1.0)
        hp = r - prev
        prev = r
        hp2 = hp - prev2
        prev2 = hp
        env = min(1.0, t / 0.004) * math.exp(-t / decay)
        out[i] = hp2 * env
    return out


def render_bell(freq, dur=0.8, decay=0.35, partials=(1.0, 2.01, 2.98, 4.2, 5.45), seed=0):
    count = max(1, int(dur * SR))
    out = [0.0] * count
    for j, p in enumerate(partials):
        f = freq * p
        amp = 1.0 / ((j + 1) ** 1.15)
        d = decay / (1.0 + j * 0.55)
        phase = (j * 0.37) % 1.0
        for i in range(count):
            t = i / SR
            out[i] += math.sin(TAU * (f * t + phase)) * amp * math.exp(-t / d)
    apply_fade(out, 0.002, 0.03)
    return out


def render_metal(dur=0.4, base=520.0, seed=0, brightness=1.0):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    ratios = [1.0, 1.41, 2.03, 2.72, 3.56, 4.9, 6.2]
    out = [0.0] * count
    for j, r in enumerate(ratios):
        f = base * r * (0.92 + 0.16 * rng.random())
        amp = (1.0 / ((j + 1) ** 1.05)) * brightness
        d = 0.05 + 0.11 / (1.0 + j * 0.5)
        ph = rng.random() * TAU
        for i in range(count):
            t = i / SR
            out[i] += math.sin(TAU * f * t + ph) * amp * math.exp(-t / d)
    nz_prev = 0.0
    for i in range(min(count, int(0.06 * SR))):
        r = rng.uniform(-1.0, 1.0)
        hp = r - nz_prev
        nz_prev = r
        out[i] += hp * 0.6 * math.exp(-(i / SR) / 0.02)
    apply_fade(out, 0.001, 0.04)
    return out


def render_noise(dur, seed=0, lp=0.08, hp=False, env_fn=None):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = [0.0] * count
    state = 0.0
    for i in range(count):
        r = rng.uniform(-1.0, 1.0)
        state += lp * (r - state)
        v = state
        if hp:
            v = r - state
        e = env_fn(i / SR) if env_fn else 1.0
        out[i] = v * e
    return out


def render_whoosh(dur=0.3, seed=0, lowpass=0.3, shape=0.5):
    count = max(1, int(dur * SR))
    rng = random.Random(seed)
    out = [0.0] * count
    state = 0.0
    for i in range(count):
        t = i / count
        r = rng.uniform(-1.0, 1.0)
        state += lowpass * (r - state)
        env = math.sin(math.pi * t) ** shape
        out[i] = state * env
    return out


# Vowel formant tables for voice-like acknowledgements.
_FORMANTS = {
    "ah": ((800.0, 130.0, 1.0), (1150.0, 160.0, 0.7), (2900.0, 280.0, 0.28)),
    "eh": ((550.0, 110.0, 1.0), (1800.0, 200.0, 0.65), (2600.0, 280.0, 0.25)),
    "oh": ((500.0, 110.0, 1.0), (880.0, 150.0, 0.72), (2500.0, 260.0, 0.22)),
    "oo": ((350.0, 90.0, 1.0), (760.0, 140.0, 0.6), (2300.0, 250.0, 0.18)),
    "ee": ((300.0, 80.0, 1.0), (2150.0, 220.0, 0.6), (3000.0, 300.0, 0.25)),
    "ae": ((680.0, 120.0, 1.0), (1600.0, 190.0, 0.68), (2700.0, 280.0, 0.26)),
}


def voice_table(vowel, f0, max_harm=24):
    """Builds a glottal-pulse wavetable shaped by vowel formant resonances."""
    formants = _FORMANTS[vowel]
    amps = []
    for k in range(1, max_harm + 1):
        f = f0 * k
        if f > 4200.0:
            break
        a = 0.0
        for fc, bw, w in formants:
            a += w * math.exp(-((f - fc) / bw) ** 2)
        amps.append((1.0 / (k ** 0.75)) * (0.12 + a))
    return make_table(amps)


def render_voice(vowel, dur, f0=140.0, pitch_bend=0.0, attack=0.025, release=0.08, seed=0,
                 breath=0.07, vibrato_depth=0.012, table=None):
    tab = table or voice_table(vowel, f0)
    # Pitch contour: optional upward or downward bend across the syllable.
    samples = render_tone(f0, dur, tab, attack=attack, decay=0.08, sustain=0.86, release=release,
                          vibrato_rate=5.6, vibrato_depth=vibrato_depth, breath=breath, seed=seed,
                          bend_start=pitch_bend, bend_time=dur * 0.7)
    return samples


def combine_segments(segments, gap=0.0):
    """Concatenates float sample segments separated by optional silence."""
    gap_n = int(gap * SR)
    out = []
    for idx, seg in enumerate(segments):
        if idx > 0 and gap_n > 0:
            out.extend([0.0] * gap_n)
        out.extend(seg)
    return out


# ---------------------------------------------------------------------------
# Music tracks
# ---------------------------------------------------------------------------
class Track:
    def __init__(self, bpm, bars):
        self.bpm = bpm
        self.bars = bars
        self.beat = 60.0 / bpm
        self.bar = self.beat * 4.0
        self.length = self.bar * bars
        self.frames = int(round(self.length * SR))
        self.left = array("f", [0.0]) * self.frames
        self.right = array("f", [0.0]) * self.frames

    def t(self, bar, beat=0.0):
        return bar * self.bar + beat * self.beat

    def pluck(self, t, note, dur, gain=0.25, pan=0.0, decay=0.994, bright=0.55, seed=1):
        f = nf(note)
        add_mono(self.left, self.right, t, render_pluck(f, dur, seed, decay, bright), gain, pan, True)

    def tone(self, t, note, dur, table, gain=0.2, pan=0.0, attack=0.04, decay=0.12, sustain=0.82,
             release=0.12, vibrato_rate=5.0, vibrato_depth=0.004, breath=0.0, seed=1,
             bend_start=0.0, bend_time=0.0, mix_amount=0.0, table_mix=None):
        f = nf(note)
        samples = render_tone(f, dur, table, attack, decay, sustain, release, vibrato_rate,
                              vibrato_depth, breath, seed, bend_start, bend_time, table_mix, mix_amount)
        add_mono(self.left, self.right, t, samples, gain, pan, True)

    def pad(self, t, notes, dur, gain=0.09, table=TAB_PAD, detune=0.004, pan_spread=0.45, seed=1):
        for j, note in enumerate(notes):
            f = nf(note)
            for k, (ratio, pan) in enumerate(((1.0 - detune, -pan_spread), (1.0 + detune, pan_spread))):
                samples = render_tone(f * ratio, dur, table, 0.35, 0.4, 0.82, 0.5, 4.6 + 0.2 * j,
                                      0.003, 0.01, seed + j * 7 + k)
                add_mono(self.left, self.right, t, samples, gain, pan + (j % 2 - 0.5) * 0.2, True)

    def drum_low(self, t, gain=0.5, pan=0.0, seed=1, start_f=115.0, end_f=47.0, decay=0.16):
        add_mono(self.left, self.right, t, render_drum_low(0.45, start_f, end_f, decay, 0.35, seed), gain, pan, True)

    def drum_mid(self, t, gain=0.3, pan=0.0, seed=1, freq=185.0, decay=0.075):
        add_mono(self.left, self.right, t, render_drum_mid(0.2, freq, decay, 0.5, seed), gain, pan, True)

    def shaker(self, t, gain=0.08, pan=0.25, seed=1):
        add_mono(self.left, self.right, t, render_shaker(0.075, seed), gain, pan, True)

    def bell(self, t, note, gain=0.18, pan=0.0, decay=0.35, dur=1.2, seed=1):
        add_mono(self.left, self.right, t, render_bell(nf(note), dur, decay, seed=seed), gain, pan, True)


def _write_track(name, track, peak=0.84):
    duration = write_wav(os.path.join(MUSIC_DIR, name), [track.left, track.right], peak)
    print("  music  %-28s %6.2fs %4d bars" % (name, duration, track.bars))
    return duration


def build_music_menu():
    tr = Track(84, 8)
    chords = [
        ("D4", ["D3", "F3", "A3", "D4"]),
        ("C4", ["C3", "E3", "G3", "C4"]),
        ("G3", ["G2", "B3", "D4", "G4"]),
        ("D4", ["D3", "F3", "A3", "D4"]),
    ]
    # Sustained pad per two bars.
    for i, (_, chord) in enumerate(chords):
        tr.pad(tr.t(i * 2), chord, tr.bar * 2.05, gain=0.085, seed=10 + i)
    # Bass pulse on beats 1 and 3.
    phase_roots = ["D2", "D2", "C2", "C2", "G2", "G2", "D2", "D2"]
    for bar, root in enumerate(phase_roots):
        tr.pluck(tr.t(bar, 0), root, tr.beat * 2.6, 0.30, -0.05, 0.996, 0.35, 100 + bar)
        tr.pluck(tr.t(bar, 2), root, tr.beat * 1.8, 0.22, -0.05, 0.995, 0.35, 140 + bar)
    # Lyre arpeggio in eighth notes.
    for i, (_, chord) in enumerate(chords):
        seq = [chord[0], chord[2], chord[1], chord[2], chord[3], chord[2], chord[1], chord[2]]
        # transpose two upper notes an octave up for sparkle
        seq = [seq[0], seq[1], seq[1], seq[2], seq[3], seq[2], seq[3], seq[2]]
        for bar in range(2):
            for k in range(8):
                note = seq[(k + bar * 3) % 8]
                tr.pluck(tr.t(i * 2 + bar, k * 0.5), note, tr.beat * 1.6, 0.20 if k else 0.26,
                         -0.28, 0.9935, 0.62, 200 + i * 31 + bar * 11 + k)
    # Flute melody.
    melody = [
        (0, 0, "A4", 1.5), (0, 1.5, "G4", 0.5), (0, 2, "F4", 1.0), (0, 3, "E4", 1.0),
        (1, 0, "D4", 2.5), (1, 2.5, "E4", 0.5), (1, 3, "F4", 1.0),
        (2, 0, "G4", 1.5), (2, 1.5, "A4", 0.5), (2, 2, "B4", 1.0), (2, 3, "G4", 1.0),
        (3, 0, "E4", 2.0), (3, 2, "G4", 1.0), (3, 3, "E4", 1.0),
        (4, 0, "D5", 1.5), (4, 1.5, "C5", 0.5), (4, 2, "B4", 1.0), (4, 3, "A4", 1.0),
        (5, 0, "G4", 2.0), (5, 2, "A4", 1.0), (5, 3, "B4", 1.0),
        (6, 0, "A4", 1.5), (6, 1.5, "G4", 0.5), (6, 2, "F4", 1.0), (6, 3, "D4", 1.0),
        (7, 0, "D4", 2.0), (7, 2, "E4", 0.5), (7, 2.5, "F4", 0.5), (7, 3, "A4", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.03, TAB_FLUTE, 0.22, 0.14, 0.06, 0.12,
                0.8, 0.1, 4.9, 0.007, 0.035, 500 + idx)
    # Horn pedal notes under the second half.
    tr.tone(tr.t(4, 0), "D3", tr.bar * 2.0, TAB_HORN, 0.11, -0.12, 0.3, 0.3, 0.8, 0.5, 4.2, 0.003, 0.02, 600)
    tr.tone(tr.t(6, 0), "D3", tr.bar * 1.9, TAB_HORN, 0.08, 0.12, 0.4, 0.3, 0.75, 0.5, 4.2, 0.003, 0.02, 601)
    # Soft pulse.
    for bar in range(8):
        tr.drum_low(tr.t(bar, 0), 0.30 if bar % 2 == 0 else 0.22, 0.0, 700 + bar, 105.0, 46.0, 0.15)
        if bar >= 4:
            tr.drum_low(tr.t(bar, 2.5), 0.14, 0.0, 720 + bar, 95.0, 48.0, 0.12)
        for k in range(8):
            tr.shaker(tr.t(bar, k * 0.5 + 0.5), 0.045 if k % 2 else 0.03, 0.3, 740 + bar * 8 + k)
    # A single soft bell marks the first bar of the second half.
    tr.bell(tr.t(4, 0), "D5", 0.12, 0.35, 0.5, 1.6, 760)
    return tr


def build_music_campaign():
    tr = Track(92, 8)
    # Low drone.
    tr.tone(0.0, "D2", tr.length - 0.1, TAB_PAD, 0.14, -0.1, 0.4, 0.5, 0.85, 0.6, 3.6, 0.003, 0.01, 800)
    tr.tone(0.0, "A2", tr.length - 0.1, TAB_PAD, 0.10, 0.15, 0.5, 0.5, 0.85, 0.6, 3.9, 0.003, 0.01, 801)
    chords = [
        ["D3", "F3", "A3"], ["D3", "F3", "A3"], ["C3", "E3", "G3"], ["C3", "E3", "G3"],
        ["G2", "B3", "D4"], ["G2", "B3", "D4"], ["D3", "F3", "A3"], ["D3", "F3", "A3"],
    ]
    for bar, chord in enumerate(chords):
        tr.pad(tr.t(bar), chord, tr.bar * 1.03, 0.075, TAB_PAD, 0.004, 0.4, 820 + bar)
    # Plucked ostinato.
    roots = ["D3", "D3", "C3", "C3", "G2", "G2", "D3", "D3"]
    fifths = ["A3", "A3", "G3", "G3", "D3", "D3", "A3", "A3"]
    octs = ["D4", "D4", "C4", "C4", "G3", "G3", "D4", "D4"]
    for bar in range(8):
        pattern = [roots[bar], fifths[bar], octs[bar], fifths[bar], roots[bar], fifths[bar], octs[bar], fifths[bar]]
        for k, note in enumerate(pattern):
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 1.2, 0.18 if k else 0.23, -0.3,
                     0.992, 0.6, 900 + bar * 13 + k)
        tr.pluck(tr.t(bar, 0), roots[bar].replace("3", "2").replace("4", "3"), tr.beat * 1.5, 0.24, 0.0, 0.996, 0.3, 950 + bar)
        tr.drum_low(tr.t(bar, 0), 0.28, 0.0, 960 + bar, 110.0, 46.0, 0.16)
        tr.drum_low(tr.t(bar, 2.5), 0.15, 0.0, 961 + bar, 95.0, 48.0, 0.13)
        for k in range(4):
            tr.shaker(tr.t(bar, k * 0.5 + 0.25), 0.05, 0.35, 970 + bar * 4 + k)
    # Heroic horn call phrases.
    calls = [
        (0, 2, "D4", 1.0), (0, 3, "F4", 0.5), (0, 3.5, "G4", 0.5),
        (1, 0, "A4", 1.5), (1, 1.5, "G4", 0.5), (1, 2, "F4", 1.0), (1, 3, "D4", 1.0),
        (4, 2, "A4", 1.0), (4, 3, "G4", 0.5), (4, 3.5, "A4", 0.5),
        (5, 0, "Bb4", 1.5), (5, 1.5, "A4", 0.5), (5, 2, "G4", 1.0), (5, 3, "E4", 1.0),
        (6, 0, "D4", 2.0), (6, 2, "F4", 0.5), (6, 2.5, "G4", 0.5), (6, 3, "A4", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(calls):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.05, TAB_HORN, 0.22, 0.15, 0.06, 0.1,
                0.82, 0.1, 4.7, 0.005, 0.02, 1000 + idx)
        if idx % 4 == 0:
            tr.tone(tr.t(bar, beat), note[:-1] + str(int(note[-1]) - 1), beats * tr.beat * 1.02,
                    TAB_HORN, 0.12, -0.18, 0.08, 0.1, 0.8, 0.1, 4.7, 0.004, 0.02, 1080 + idx)
    return tr


def build_music_loading_sparta():
    tr = Track(96, 4)
    # War drums and shakers.
    low_pattern = [0.0, 1.5, 2.0, 3.0, 3.5]
    mid_pattern = [0.5, 1.0, 1.75, 2.5, 2.75, 3.25]
    for bar in range(4):
        for j, beat in enumerate(low_pattern):
            tr.drum_low(tr.t(bar, beat), 0.55 if beat in (0.0, 2.0) else 0.34, 0.0, 1100 + bar * 9 + j, 120.0, 44.0, 0.17)
        for j, beat in enumerate(mid_pattern):
            tr.drum_mid(tr.t(bar, beat), 0.28 if j % 2 else 0.38, 0.15, 1130 + bar * 7 + j)
        for k in range(16):
            tr.shaker(tr.t(bar, k * 0.25), 0.07 if k % 4 == 0 else 0.04, 0.3, 1160 + bar * 16 + k)
    # Low drone + choir pad.
    tr.pad(0.0, ["D2", "A2", "D3"], tr.length * 0.98, 0.11, TAB_PAD, 0.005, 0.4, 1200)
    tr.pad(tr.t(2), ["F3", "A3", "D4"], tr.bar * 2.02, 0.075, TAB_CHOIR, 0.004, 0.5, 1210)
    # Lyre ostinato.
    for bar in range(4):
        root = ["D3", "F3", "A3", "D3"][bar]
        notes = [root, "A3", "D4", "A3", "F3", "A3", "D4", "A3"]
        for k, note in enumerate(notes):
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 0.9, 0.17, -0.3, 0.991, 0.62, 1230 + bar * 11 + k)
    # Main horn call.
    melody = [
        (0, 0, "D4", 1.5), (0, 1.5, "F4", 0.5), (0, 2, "G4", 1.0), (0, 3, "A4", 1.0),
        (1, 0, "A4", 1.5), (1, 1.5, "G4", 0.5), (1, 2, "F4", 1.0), (1, 3, "D4", 1.0),
        (2, 0, "F4", 1.0), (2, 1, "A4", 1.0), (2, 2, "Bb4", 1.5), (2, 3.5, "A4", 0.5),
        (3, 0, "G4", 1.0), (3, 1, "F4", 1.0), (3, 2, "D4", 2.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.04, TAB_HORN, 0.31, 0.05, 0.05, 0.1,
                0.84, 0.1, 4.8, 0.006, 0.02, 1300 + idx)
        tr.tone(tr.t(bar, beat), note[:-1] + str(int(note[-1]) - 1), beats * tr.beat * 1.03,
                TAB_HORN, 0.13, -0.25, 0.07, 0.1, 0.8, 0.1, 4.8, 0.005, 0.02, 1350 + idx)
    tr.bell(tr.t(3, 2.0), "D5", 0.12, 0.28, 0.4, 1.4, 1380)
    return tr


def build_music_loading_persia():
    tr = Track(104, 4)
    # Drone on A and E.
    tr.tone(0.0, "A2", tr.length * 0.98, TAB_PAD, 0.15, -0.05, 0.25, 0.4, 0.86, 0.45, 4.2, 0.004, 0.01, 1400)
    tr.tone(0.0, "E3", tr.length * 0.98, TAB_PAD, 0.1, 0.15, 0.3, 0.4, 0.86, 0.45, 4.5, 0.004, 0.01, 1401)
    # Hand drums: dum on 1 and 3.5, tek 16ths.
    for bar in range(4):
        for j, beat in enumerate([0.0, 1.5, 2.5, 3.25]):
            tr.drum_low(tr.t(bar, beat), 0.46 if beat in (0.0, 2.5) else 0.3, -0.05, 1410 + bar * 9 + j, 130.0, 58.0, 0.14)
        for j, beat in enumerate([0.5, 1.0, 2.0, 3.0, 3.5]):
            tr.drum_mid(tr.t(bar, beat), 0.3, 0.2, 1420 + bar * 7 + j, 220.0, 0.06)
        for k in range(16):
            tr.shaker(tr.t(bar, k * 0.25), 0.055 if k % 4 == 0 else 0.03, 0.3, 1430 + bar * 16 + k)
    # Lyre/santur arpeggio.
    for bar in range(4):
        notes = ["A3", "C#4", "E4", "A4", "E4", "C#4", "E4", "A4"]
        for k, note in enumerate(notes):
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 1.0, 0.17, 0.28, 0.992, 0.68, 1450 + bar * 9 + k)
    # Aulos double-reed lead (Hijaz flavour).
    melody = [
        (0, 0, "A4", 0.5), (0, 0.5, "Bb4", 0.5), (0, 1, "C#5", 0.5), (0, 1.5, "D5", 0.5),
        (0, 2, "E5", 1.0), (0, 3, "D5", 0.5), (0, 3.5, "C#5", 0.5),
        (1, 0, "Bb4", 1.0), (1, 1, "A4", 0.5), (1, 1.5, "Bb4", 0.5), (1, 2, "C#5", 1.0), (1, 3, "A4", 1.0),
        (2, 0, "E5", 0.5), (2, 0.5, "F5", 0.5), (2, 1, "E5", 0.5), (2, 1.5, "D5", 0.5),
        (2, 2, "C#5", 1.0), (2, 3, "D5", 0.5), (2, 3.5, "E5", 0.5),
        (3, 0, "D5", 0.5), (3, 0.5, "C#5", 0.5), (3, 1, "Bb4", 0.5), (3, 1.5, "A4", 0.5),
        (3, 2, "G4", 0.5), (3, 2.5, "Bb4", 0.5), (3, 3, "A4", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        dur = beats * tr.beat * 1.04
        tr.tone(tr.t(bar, beat), note, dur, TAB_REED, 0.26, -0.05, 0.025, 0.06, 0.86, 0.06,
                5.6, 0.008, 0.04, 1500 + idx, mix_amount=0.35, table_mix=TAB_FLUTE)
    # Low horn accents on bar starts.
    tr.tone(tr.t(0, 0), "A2", tr.bar * 0.9, TAB_HORN, 0.11, 0.2, 0.08, 0.15, 0.8, 0.2, 4.4, 0.004, 0.02, 1560)
    tr.tone(tr.t(2, 0), "A2", tr.bar * 0.9, TAB_HORN, 0.09, -0.2, 0.08, 0.15, 0.8, 0.2, 4.4, 0.004, 0.02, 1561)
    return tr


def build_music_loading_egypt():
    tr = Track(88, 4)
    tr.tone(0.0, "D2", tr.length * 0.98, TAB_PAD, 0.14, -0.08, 0.3, 0.4, 0.86, 0.5, 3.9, 0.004, 0.01, 1600)
    tr.tone(0.0, "A2", tr.length * 0.98, TAB_PAD, 0.11, 0.12, 0.3, 0.4, 0.86, 0.5, 4.1, 0.004, 0.01, 1601)
    tr.pad(tr.t(1), ["F3", "A3", "D4"], tr.bar * 2.0, 0.06, TAB_CHOIR, 0.004, 0.45, 1602)
    # Harp arpeggio (plucks with longer decay).
    for bar in range(4):
        notes = ["D3", "A3", "D4", "F4", "A4", "F4", "D4", "A3"]
        for k, note in enumerate(notes):
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 1.4, 0.17 if k else 0.22, 0.25, 0.995, 0.5, 1630 + bar * 9 + k)
        for k in range(8):
            tr.shaker(tr.t(bar, k * 0.5), 0.055 if k % 2 else 0.035, -0.25, 1660 + bar * 8 + k)
        for j, beat in enumerate([0.0, 2.0, 2.75]):
            tr.drum_low(tr.t(bar, beat), 0.4 if beat == 0.0 else 0.26, 0.0, 1680 + bar * 5 + j, 120.0, 55.0, 0.14)
        for j, beat in enumerate([0.75, 1.5, 3.25]):
            tr.drum_mid(tr.t(bar, beat), 0.22, 0.18, 1690 + bar * 5 + j, 205.0, 0.065)
    # Reed flute melody.
    melody = [
        (0, 0, "D5", 1.5), (0, 1.5, "C5", 0.5), (0, 2, "A4", 1.0), (0, 3, "G4", 1.0),
        (1, 0, "F4", 1.0), (1, 1, "G4", 0.5), (1, 1.5, "A4", 0.5), (1, 2, "C5", 1.5), (1, 3.5, "A4", 0.5),
        (2, 0, "D5", 1.0), (2, 1, "F5", 0.5), (2, 1.5, "E5", 0.5), (2, 2, "D5", 1.0), (2, 3, "C5", 1.0),
        (3, 0, "A4", 1.0), (3, 1, "G4", 0.5), (3, 1.5, "F4", 0.5), (3, 2, "D4", 2.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.04, TAB_FLUTE, 0.26, -0.12, 0.055, 0.1,
                0.82, 0.09, 5.1, 0.007, 0.04, 1700 + idx, mix_amount=0.3, table_mix=TAB_REED)
    # Gentle bell accents.
    tr.bell(tr.t(0, 0), "A5", 0.09, 0.32, 0.4, 1.2, 1750)
    tr.bell(tr.t(2, 0), "D5", 0.08, -0.3, 0.45, 1.3, 1751)
    return tr


def build_music_calm():
    tr = Track(90, 8)
    roots = ["A2", "A2", "G2", "G2", "D2", "D2", "A2", "A2"]
    chords = [
        ["A2", "E3", "A3", "C4"], ["A2", "E3", "A3", "C4"], ["G2", "D3", "G3", "B3"], ["G2", "D3", "G3", "B3"],
        ["D2", "A2", "D3", "F3"], ["D2", "A2", "D3", "F3"], ["A2", "E3", "A3", "C4"], ["A2", "E3", "A3", "C4"],
    ]
    for bar in range(8):
        tr.tone(tr.t(bar), roots[bar], tr.bar * 1.05, TAB_BASS, 0.22, 0.0, 0.02, 0.15, 0.75, 0.25, 4.0, 0.002, 0.0, 1800 + bar)
        tr.pad(tr.t(bar), chords[bar], tr.bar * 1.04, 0.06, TAB_PAD, 0.004, 0.45, 1810 + bar)
    # Gentle lyre ostinato.
    for bar in range(8):
        seq_idx = [0, 1, 2, 3, 2, 1, 2, 1]
        ch = chords[bar]
        for k in range(8):
            note = ch[seq_idx[k]]
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 1.3, 0.16 if k else 0.21, -0.3, 0.993, 0.56, 1850 + bar * 11 + k)
    # Flute melody.
    melody = [
        (0, 0, "E4", 1.5), (0, 1.5, "G4", 0.5), (0, 2, "A4", 1.5), (0, 3.5, "G4", 0.5),
        (1, 0, "E4", 2.0), (1, 2, "D4", 1.0), (1, 3, "C4", 1.0),
        (2, 0, "D4", 1.5), (2, 1.5, "E4", 0.5), (2, 2, "G4", 1.5), (2, 3.5, "E4", 0.5),
        (3, 0, "D4", 2.5), (3, 2.5, "E4", 0.5), (3, 3, "D4", 1.0),
        (4, 0, "F4", 1.5), (4, 1.5, "A4", 0.5), (4, 2, "C5", 1.5), (4, 3.5, "A4", 0.5),
        (5, 0, "G4", 2.0), (5, 2, "F4", 1.5), (5, 3.5, "E4", 0.5),
        (6, 0, "E4", 1.5), (6, 1.5, "G4", 0.5), (6, 2, "A4", 1.0), (6, 3, "C5", 1.0),
        (7, 0, "A4", 2.0), (7, 2, "G4", 0.5), (7, 2.5, "E4", 0.5), (7, 3, "D4", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.03, TAB_FLUTE, 0.2, 0.16, 0.06, 0.12, 0.8, 0.1,
                4.8, 0.007, 0.032, 1900 + idx)
    # Percussion and a low horn pedal.
    for bar in range(8):
        tr.drum_low(tr.t(bar, 0), 0.25, 0.0, 1930 + bar, 105.0, 46.0, 0.15)
        if bar % 2 == 1:
            tr.drum_low(tr.t(bar, 2.5), 0.13, 0.0, 1940 + bar, 95.0, 48.0, 0.13)
        for k in range(8):
            tr.shaker(tr.t(bar, k * 0.5 + 0.5), 0.04 if k % 2 else 0.025, 0.3, 1950 + bar * 8 + k)
    tr.tone(tr.t(4), "A2", tr.bar * 2.0, TAB_HORN, 0.09, -0.18, 0.3, 0.3, 0.8, 0.4, 4.2, 0.003, 0.02, 1980)
    return tr


def build_music_tense():
    tr = Track(104, 8)
    # Low pulsing bass.
    for bar in range(8):
        root = "D2" if bar % 2 == 0 else "Eb2"
        for k in range(4):
            tr.tone(tr.t(bar, k * 0.5), root, tr.beat * 0.42, TAB_BASS, 0.26, 0.0, 0.01, 0.05, 0.7, 0.05, 0, 0.0, 0.0, 2000 + bar * 5 + k)
        # Staccato lyre ostinato on sixteenths (sparse accents).
        for k in range(8):
            note = ["D3", "D3", "F3", "D3", "Eb3", "D3", "G3", "F3"][(k + bar) % 8]
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 0.45, 0.12 if k % 2 else 0.16, -0.28, 0.989, 0.7, 2050 + bar * 9 + k)
        # Driving frame drums.
        for j, beat in enumerate([0.0, 0.75, 1.5, 2.0, 2.75, 3.5]):
            tr.drum_low(tr.t(bar, beat), 0.45 if beat in (0.0, 2.0) else 0.3, 0.0, 2080 + bar * 7 + j, 112.0, 44.0, 0.14)
        for j, beat in enumerate([0.5, 1.25, 1.75, 2.5, 3.0, 3.25]):
            tr.drum_mid(tr.t(bar, beat), 0.24, 0.18, 2110 + bar * 7 + j, 190.0, 0.06)
        for k in range(16):
            tr.shaker(tr.t(bar, k * 0.25), 0.06 if k % 4 == 0 else 0.032, 0.3, 2140 + bar * 16 + k)
    # Tension pads with phrygian colour.
    tr.pad(0.0, ["D2", "A2"], tr.length * 0.98, 0.1, TAB_PAD, 0.005, 0.4, 2200)
    for bar in range(0, 8, 2):
        tr.pad(tr.t(bar), ["D3", "F3", "A3"], tr.bar * 2.02, 0.07, TAB_CHOIR, 0.004, 0.45, 2210 + bar)
        tr.pad(tr.t(bar + 1), ["Eb3", "G3", "Bb3"], tr.bar * 1.02, 0.055, TAB_CHOIR, 0.004, 0.45, 2220 + bar)
    # Low horn warning motif.
    motif = [
        (0, 0, "D3", 1.5), (0, 1.5, "Eb3", 0.5), (0, 2, "D3", 1.0), (0, 3, "C3", 1.0),
        (2, 0, "D3", 1.5), (2, 1.5, "F3", 0.5), (2, 2, "Eb3", 1.0), (2, 3, "D3", 1.0),
        (4, 0, "G3", 1.0), (4, 1, "F3", 1.0), (4, 2, "Eb3", 1.5), (4, 3.5, "D3", 0.5),
        (6, 0, "D3", 2.0), (6, 2, "Eb3", 0.5), (6, 2.5, "F3", 0.5), (6, 3, "D3", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(motif):
        tr.tone(tr.t(bar, beat), note, beats * tr.beat * 1.02, TAB_HORN, 0.22, 0.12, 0.05, 0.08, 0.8, 0.08,
                4.9, 0.004, 0.02, 2250 + idx)
    # High bowed-string-like tension notes on the last two bars.
    tr.tone(tr.t(6, 0), "A4", tr.bar * 2.0, TAB_BRASS, 0.08, -0.2, 0.5, 0.4, 0.86, 0.4, 5.4, 0.004, 0.015, 2280)
    return tr


def build_music_war():
    tr = Track(132, 8)
    # Fast war drums.
    for bar in range(8):
        for j, beat in enumerate([0.0, 1.5, 2.0, 3.0, 3.5]):
            tr.drum_low(tr.t(bar, beat), 0.58 if beat in (0.0, 2.0) else 0.38, 0.0, 2300 + bar * 9 + j, 128.0, 44.0, 0.15)
        for j, beat in enumerate([0.25, 0.5, 0.75, 1.0, 1.25, 1.75, 2.25, 2.5, 2.75, 3.25]):
            tr.drum_mid(tr.t(bar, beat), 0.24 if j % 2 else 0.32, 0.15, 2340 + bar * 11 + j, 205.0, 0.055)
        for k in range(16):
            tr.shaker(tr.t(bar, k * 0.25), 0.075 if k % 4 == 0 else 0.04, 0.3, 2380 + bar * 16 + k)
    # Bass pulses on eighths.
    for bar in range(8):
        root = ["D2", "D2", "Bb1", "C2", "D2", "D2", "F2", "G2"][bar]
        for k in range(8):
            tr.tone(tr.t(bar, k * 0.5), root, tr.beat * 0.42, TAB_BASS, 0.2 if k % 2 else 0.26, 0.0,
                    0.01, 0.04, 0.72, 0.04, 0.0, 0.0, 0.0, 2400 + bar * 9 + k)
        # Fast lyre ostinato on sixteenths.
        for k in range(16):
            note = ["D3", "A3", "D4", "A3", "F3", "A3", "D4", "A3"][k % 8]
            tr.pluck(tr.t(bar, k * 0.25), note, 0.16, 0.10 if k % 2 else 0.14, -0.3, 0.988, 0.72, 2440 + bar * 17 + k)
    # Choir/brass chords.
    chord_prog = [["D3", "F3", "A3"], ["D3", "F3", "A3"], ["Bb2", "D3", "F3"], ["C3", "E3", "G3"],
                  ["D3", "F3", "A3"], ["D3", "F3", "A3"], ["F3", "A3", "C4"], ["G3", "Bb3", "D4"]]
    for bar in range(8):
        tr.pad(tr.t(bar), chord_prog[bar], tr.bar * 1.02, 0.075, TAB_CHOIR, 0.005, 0.45, 2500 + bar)
        if bar % 4 == 0:
            tr.pad(tr.t(bar), [chord_prog[bar][0][:-1] + str(int(chord_prog[bar][0][-1]) - 1)], tr.bar * 2.0,
                   0.12, TAB_HORN, 0.004, 0.3, 2520 + bar)
    # Brass fanfare melody.
    melody = [
        (0, 0, "D4", 0.5), (0, 0.5, "D4", 0.5), (0, 1, "F4", 0.5), (0, 1.5, "G4", 0.5),
        (0, 2, "A4", 1.0), (0, 3, "G4", 0.5), (0, 3.5, "F4", 0.5),
        (1, 0, "G4", 0.5), (1, 0.5, "A4", 0.5), (1, 1, "Bb4", 1.0), (1, 2, "A4", 1.0), (1, 3, "G4", 0.5), (1, 3.5, "F4", 0.5),
        (2, 0, "D4", 0.5), (2, 0.5, "F4", 0.5), (2, 1, "G4", 0.5), (2, 1.5, "A4", 0.5),
        (2, 2, "Bb4", 1.0), (2, 3, "A4", 0.5), (2, 3.5, "G4", 0.5),
        (3, 0, "A4", 0.5), (3, 0.5, "G4", 0.5), (3, 1, "E4", 0.5), (3, 1.5, "F4", 0.5),
        (3, 2, "E4", 1.0), (3, 3, "C4", 1.0),
        (4, 0, "D4", 0.5), (4, 0.5, "D4", 0.5), (4, 1, "F4", 0.5), (4, 1.5, "G4", 0.5),
        (4, 2, "A4", 1.0), (4, 3, "C5", 0.5), (4, 3.5, "A4", 0.5),
        (5, 0, "Bb4", 0.5), (5, 0.5, "A4", 0.5), (5, 1, "G4", 0.5), (5, 1.5, "F4", 0.5),
        (5, 2, "G4", 1.0), (5, 3, "A4", 1.0),
        (6, 0, "C5", 0.5), (6, 0.5, "A4", 0.5), (6, 1, "F4", 0.5), (6, 1.5, "A4", 0.5),
        (6, 2, "C5", 1.0), (6, 3, "D5", 0.5), (6, 3.5, "C5", 0.5),
        (7, 0, "Bb4", 0.5), (7, 0.5, "A4", 0.5), (7, 1, "G4", 0.5), (7, 1.5, "F4", 0.5),
        (7, 2, "D4", 2.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        dur = beats * tr.beat * 1.03
        tr.tone(tr.t(bar, beat), note, dur, TAB_BRASS, 0.28, 0.08, 0.03, 0.06, 0.85, 0.05,
                5.2, 0.005, 0.02, 2600 + idx, mix_amount=0.25, table_mix=TAB_HORN)
        tr.tone(tr.t(bar, beat), note[:-1] + str(int(note[-1]) - 1), dur, TAB_HORN, 0.12, -0.22,
                0.04, 0.06, 0.82, 0.05, 5.2, 0.004, 0.02, 2660 + idx)
    # Cymbal-like crashes on phrase starts.
    for bar in (0, 4):
        add_mono(tr.left, tr.right, tr.t(bar, 0), render_noise(1.1, 2700 + bar, 0.75, True,
                  env_fn=lambda t: math.exp(-t / 0.28)), 0.2, 0.0, True)
    return tr


def build_music_victory():
    tr = Track(100, 5)
    chords = [["D3", "F#3", "A3", "D4"], ["D3", "F#3", "A3", "D4"], ["G3", "B3", "D4", "G4"],
              ["A3", "C#4", "E4", "A4"], ["D3", "F#3", "A3", "D4"]]
    for bar, chord in enumerate(chords):
        tr.pad(tr.t(bar), chord, tr.bar * 1.02, 0.085, TAB_CHOIR, 0.004, 0.5, 2800 + bar)
        tr.tone(tr.t(bar, 0), chord[0][:-1] + "2", tr.beat * 1.4, TAB_HORN, 0.15, 0.0, 0.03, 0.08, 0.8, 0.08, 4.4, 0.003, 0.02, 2810 + bar)
    # Lyre arpeggio.
    for bar, chord in enumerate(chords):
        seq = [chord[0], chord[1], chord[2], chord[3], chord[2], chord[1], chord[2], chord[1]]
        for k, note in enumerate(seq):
            tr.pluck(tr.t(bar, k * 0.5), note, tr.beat * 1.2, 0.2, -0.3, 0.993, 0.62, 2840 + bar * 9 + k)
    # Fanfare melody.
    melody = [
        (0, 0, "D4", 0.75), (0, 0.75, "F#4", 0.25), (0, 1, "A4", 0.75), (0, 1.75, "F#4", 0.25),
        (0, 2, "D5", 1.0), (0, 3, "C#5", 0.5), (0, 3.5, "D5", 0.5),
        (1, 0, "A4", 1.0), (1, 1, "F#4", 0.5), (1, 1.5, "A4", 0.5), (1, 2, "D5", 1.5), (1, 3.5, "A4", 0.5),
        (2, 0, "B4", 1.0), (2, 1, "D5", 0.5), (2, 1.5, "B4", 0.5), (2, 2, "G4", 1.0), (2, 3, "B4", 1.0),
        (3, 0, "C#5", 1.0), (3, 1, "E5", 1.5), (3, 2.5, "D5", 0.5), (3, 3, "C#5", 0.5), (3, 3.5, "B4", 0.5),
        (4, 0, "D5", 1.0), (4, 1, "A4", 0.5), (4, 1.5, "F#4", 0.5), (4, 2, "D4", 2.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        dur = beats * tr.beat * 1.04
        tr.tone(tr.t(bar, beat), note, dur, TAB_BRASS, 0.3, 0.08, 0.04, 0.08, 0.85, 0.09,
                5.0, 0.005, 0.02, 2900 + idx, mix_amount=0.3, table_mix=TAB_HORN)
        tr.tone(tr.t(bar, beat), note[:-1] + str(int(note[-1]) - 1), dur, TAB_HORN, 0.12, -0.2,
                0.05, 0.08, 0.8, 0.09, 5.0, 0.004, 0.02, 2960 + idx)
    for bar in range(5):
        tr.drum_low(tr.t(bar, 0), 0.42, 0.0, 2980 + bar, 122.0, 48.0, 0.16)
        tr.drum_low(tr.t(bar, 2), 0.3, 0.0, 2990 + bar, 115.0, 48.0, 0.14)
        if bar >= 3:
            tr.drum_mid(tr.t(bar, 1.5), 0.25, 0.15, 3000 + bar)
            tr.drum_mid(tr.t(bar, 3.5), 0.25, -0.15, 3010 + bar)
        for k in range(8):
            tr.shaker(tr.t(bar, k * 0.5 + 0.25), 0.055, 0.3, 3020 + bar * 8 + k)
    return tr


def build_music_defeat():
    tr = Track(66, 4)
    tr.tone(0.0, "D2", tr.length * 0.98, TAB_PAD, 0.16, -0.05, 0.5, 0.5, 0.85, 0.7, 3.2, 0.004, 0.01, 3200)
    tr.tone(0.0, "A2", tr.length * 0.98, TAB_PAD, 0.1, 0.15, 0.5, 0.5, 0.85, 0.7, 3.4, 0.004, 0.01, 3201)
    tr.pad(tr.t(0), ["D3", "F3", "A3"], tr.bar * 2.05, 0.075, TAB_CHOIR, 0.004, 0.45, 3210)
    tr.pad(tr.t(2), ["Bb2", "D3", "F3"], tr.bar * 2.05, 0.065, TAB_CHOIR, 0.004, 0.45, 3211)
    # Slow descending lyre line.
    melody = [
        (0, 0, "D5", 2.0), (0, 2, "C5", 1.0), (0, 3, "Bb4", 1.0),
        (1, 0, "A4", 2.0), (1, 2, "G4", 1.0), (1, 3, "F4", 1.0),
        (2, 0, "E4", 2.0), (2, 2, "D4", 2.0),
        (3, 0, "C4", 1.5), (3, 1.5, "Bb3", 0.5), (3, 2, "A3", 1.0), (3, 3, "D4", 1.0),
    ]
    for idx, (bar, beat, note, beats) in enumerate(melody):
        tr.pluck(tr.t(bar, beat), note, beats * tr.beat * 1.6, 0.24, -0.15, 0.996, 0.42, 3240 + idx)
    # Sombre horn.
    tr.tone(tr.t(0), "D3", tr.beat * 7.5, TAB_HORN, 0.17, 0.18, 0.25, 0.2, 0.8, 0.3, 4.0, 0.007, 0.025, 3260)
    tr.tone(tr.t(2), "A2", tr.beat * 7.5, TAB_HORN, 0.14, -0.2, 0.3, 0.2, 0.78, 0.35, 3.8, 0.007, 0.025, 3261)
    tr.tone(tr.t(3, 2), "D3", tr.beat * 2.2, TAB_HORN, 0.13, 0.05, 0.12, 0.15, 0.78, 0.2, 4.0, 0.005, 0.02, 3262)
    # Distant heartbeat drum.
    for bar in range(4):
        tr.drum_low(tr.t(bar, 0), 0.3, 0.0, 3270 + bar, 82.0, 38.0, 0.22)
        tr.drum_low(tr.t(bar, 0.5), 0.17, 0.0, 3280 + bar, 74.0, 36.0, 0.2)
    tr.bell(tr.t(3, 3), "D4", 0.1, 0.2, 0.7, 2.0, 3290)
    return tr


MUSIC_BUILDERS = [
    ("music_menu.wav", build_music_menu, 0.84),
    ("music_campaign.wav", build_music_campaign, 0.84),
    ("music_loading_sparta.wav", build_music_loading_sparta, 0.86),
    ("music_loading_persia.wav", build_music_loading_persia, 0.86),
    ("music_loading_egypt.wav", build_music_loading_egypt, 0.86),
    ("music_calm.wav", build_music_calm, 0.84),
    ("music_tense.wav", build_music_tense, 0.86),
    ("music_war.wav", build_music_war, 0.88),
    ("music_victory.wav", build_music_victory, 0.88),
    ("music_defeat.wav", build_music_defeat, 0.84),
]


# ---------------------------------------------------------------------------
# Ambience beds
# ---------------------------------------------------------------------------
def build_ambience(name, seconds, builder, peak=0.55):
    total = int(seconds * SR)
    overlap = int(1.5 * SR)
    left = array("f", [0.0]) * (total + overlap)
    right = array("f", [0.0]) * (total + overlap)
    builder(left, right, total, overlap)
    out_l, out_r = fold_seamless(left, right, total, overlap)
    duration = write_wav(os.path.join(AMBIENCE_DIR, name), [out_l, out_r], peak)
    print("  amb    %-28s %6.2fs" % (name, duration))


def _noise_lfo(left, right, frames, seed, lp_l, lp_r, mod_freqs_l, mod_freqs_r, base_gain=1.0, hp=False):
    """Stereo filtered noise with periodic LFO envelopes (periodic over total+overlap fold)."""
    rng_l = random.Random(seed)
    rng_r = random.Random(seed + 7919)
    state_l = 0.0
    state_r = 0.0
    total_seconds = frames / float(SR)
    for i in range(frames):
        t = i / float(SR)
        rl = rng_l.uniform(-1.0, 1.0)
        state_l += lp_l * (rl - state_l)
        vl = (rl - state_l) if hp else state_l
        rr = rng_r.uniform(-1.0, 1.0)
        state_r += lp_r * (rr - state_r)
        vr = (rr - state_r) if hp else state_r
        ml = 0.5
        for amp, cycles, phase in mod_freqs_l:
            ml += amp * math.sin(TAU * cycles * t / total_seconds + phase)
        mr = 0.5
        for amp, cycles, phase in mod_freqs_r:
            mr += amp * math.sin(TAU * cycles * t / total_seconds + phase)
        left[i] += vl * base_gain * max(0.0, ml)
        right[i] += vr * base_gain * max(0.0, mr)


def _bird_chirp(seed=0, base=2600.0, notes=3):
    rng = random.Random(seed)
    out = []
    for k in range(notes):
        f0 = base * (0.85 + 0.3 * rng.random())
        dur = 0.08 + 0.09 * rng.random()
        count = int(dur * SR)
        seg = []
        phase = 0.0
        for i in range(count):
            t = i / SR
            u = i / count
            f = f0 * (1.0 + 0.22 * math.sin(math.pi * u) + 0.05 * math.sin(TAU * 28 * t))
            phase += TAU * f / SR
            env = math.sin(math.pi * u) ** 1.2
            seg.append(math.sin(phase) * env)
        out.extend(seg)
        out.extend([0.0] * int((0.04 + 0.05 * rng.random()) * SR))
    return out


def build_ambience_coast():
    def builder(left, right, total, overlap):
        frames = total + overlap
        # Surf and wind layers.
        _noise_lfo(left, right, frames, 4001, 0.035, 0.03,
                   [(0.34, 2, 0.0), (0.24, 5, 0.9), (0.12, 11, 2.1)],
                   [(0.34, 2, 0.4), (0.24, 5, 1.5), (0.12, 11, 2.8)], 0.5)
        _noise_lfo(left, right, frames, 4021, 0.22, 0.2,
                   [(0.42, 3, 0.2), (0.3, 8, 1.1), (0.14, 17, 0.3)],
                   [(0.42, 3, 0.8), (0.3, 8, 1.9), (0.14, 17, 1.1)], 0.22, hp=True)
        # Low swell rumble.
        _noise_lfo(left, right, frames, 4041, 0.008, 0.007,
                   [(0.45, 1, 0.0), (0.25, 3, 0.5)],
                   [(0.45, 1, 0.3), (0.25, 3, 1.0)], 0.35)
        # Distant gulls.
        for idx, (t, pan, base) in enumerate([(4.0, -0.45, 2500.0), (11.5, 0.55, 2900.0), (17.0, -0.2, 2650.0)]):
            samples = _bird_chirp(4100 + idx, base, 3 + idx % 2)
            add_mono(left, right, t, samples, 0.14, pan, False)
        # Very soft low horn drone from the far shore.
        drone = render_tone(nf("D2"), 8.0, TAB_HORN, 1.5, 0.4, 0.7, 2.0, 3.5, 0.004, 0.01, 4200)
        add_mono(left, right, 6.0, drone, 0.035, 0.2, False)
    build_ambience("amb_coast.wav", 22.0, builder, 0.58)


def build_ambience_desert():
    def builder(left, right, total, overlap):
        frames = total + overlap
        # Dry gusting wind.
        _noise_lfo(left, right, frames, 4301, 0.025, 0.022,
                   [(0.38, 3, 0.0), (0.22, 7, 1.2), (0.15, 13, 2.4)],
                   [(0.38, 3, 0.9), (0.22, 7, 2.0), (0.15, 13, 0.4)], 0.55)
        # Sand hiss.
        _noise_lfo(left, right, frames, 4321, 0.4, 0.36,
                   [(0.5, 5, 0.3), (0.25, 11, 1.7)],
                   [(0.5, 5, 1.1), (0.25, 11, 2.6)], 0.12, hp=True)
        # Low empty drone.
        _noise_lfo(left, right, frames, 4341, 0.006, 0.005,
                   [(0.45, 2, 0.5), (0.25, 5, 1.0)],
                   [(0.45, 2, 1.0), (0.25, 5, 2.1)], 0.35)
        # Distant hawk cries.
        for idx, (t, pan, base) in enumerate([(3.5, -0.35, 1500.0), (12.5, 0.45, 1650.0)]):
            samples = _bird_chirp(4400 + idx, base, 2)
            add_mono(left, right, t, samples, 0.1, pan, False)
        # Far-off low drone note and drum pulse.
        drone = render_tone(nf("A2"), 10.0, TAB_PAD, 2.0, 0.5, 0.8, 2.5, 3.1, 0.004, 0.01, 4500)
        add_mono(left, right, 2.0, drone, 0.07, -0.2, False)
        drone2 = render_tone(nf("E3"), 8.0, TAB_PAD, 2.0, 0.5, 0.8, 2.0, 3.4, 0.004, 0.01, 4501)
        add_mono(left, right, 11.0, drone2, 0.05, 0.2, False)
        for idx, t in enumerate([5.0, 16.5]):
            add_mono(left, right, t, render_drum_low(0.6, 82.0, 40.0, 0.25, 0.2, 4600 + idx), 0.14, 0.0, False)
    build_ambience("amb_desert.wav", 22.0, builder, 0.58)


def build_ambience_nile():
    def builder(left, right, total, overlap):
        frames = total + overlap
        # Flowing river body.
        _noise_lfo(left, right, frames, 4701, 0.11, 0.095,
                   [(0.3, 4, 0.0), (0.2, 9, 0.8), (0.12, 19, 1.6)],
                   [(0.3, 4, 0.7), (0.2, 9, 1.5), (0.12, 19, 2.4)], 0.38)
        # Bubbling mid layer.
        _noise_lfo(left, right, frames, 4721, 0.3, 0.26,
                   [(0.38, 6, 0.3), (0.24, 15, 1.4), (0.12, 27, 2.0)],
                   [(0.38, 6, 1.0), (0.24, 15, 2.2), (0.12, 27, 0.6)], 0.16, hp=True)
        # Reeds wind.
        _noise_lfo(left, right, frames, 4741, 0.02, 0.018,
                   [(0.4, 2, 0.3), (0.22, 5, 1.0)],
                   [(0.4, 2, 1.0), (0.22, 5, 1.8)], 0.4)
        # Birds and frogs.
        for idx, (t, pan, base) in enumerate([(2.5, -0.5, 2800.0), (7.5, 0.4, 3200.0), (13.0, -0.25, 2500.0), (18.5, 0.5, 3000.0)]):
            samples = _bird_chirp(4800 + idx, base, 2 + idx % 2)
            add_mono(left, right, t, samples, 0.12, pan, False)
        # Soft reed flute phrase drifting across the river.
        phrase = [
            ("D4", 0.7), ("F4", 0.4), ("A4", 0.9), ("G4", 0.4), ("F4", 0.6), ("D4", 1.2),
        ]
        cursor = 5.0
        for idx, (note, dur) in enumerate(phrase):
            tone = render_tone(nf(note), dur, TAB_FLUTE, 0.12, 0.1, 0.8, 0.18, 5.0, 0.007, 0.05, 4900 + idx)
            add_mono(left, right, cursor, tone, 0.12, 0.3, False)
            cursor += dur * 0.9
    build_ambience("amb_nile.wav", 22.0, builder, 0.58)


# ---------------------------------------------------------------------------
# Sound effects
# ---------------------------------------------------------------------------
def write_sfx(name, samples, peak=0.88):
    duration = write_wav(os.path.join(SFX_DIR, name), samples, peak)
    print("  sfx    %-28s %6.2fs" % (name, duration))


def sfx_ui_click():
    buf = [0.0] * int(0.09 * SR)
    mix_mono(buf, 0.0, render_metal(0.07, 720.0, 1, 0.35), 0.6)
    mix_mono(buf, 0.0, render_drum_mid(0.09, 150.0, 0.03, 0.25, 2), 0.5)
    apply_fade(buf, 0.001, 0.02)
    return buf


def sfx_ui_hover():
    buf = [0.0] * int(0.045 * SR)
    mix_mono(buf, 0.0, render_shaker(0.035, 3, 0.012), 0.7)
    mix_mono(buf, 0.0, render_bell(1900.0, 0.04, 0.02, (1.0, 2.1), 4), 0.25)
    return buf


def sfx_ui_confirm():
    buf = [0.0] * int(0.6 * SR)
    mix_mono(buf, 0.0, render_pluck(nf("D5"), 0.5, 5, 0.992, 0.7, 1.0), 0.55)
    mix_mono(buf, 0.1, render_pluck(nf("A5"), 0.48, 6, 0.992, 0.7, 1.0), 0.5)
    mix_mono(buf, 0.1, render_bell(nf("A5"), 0.45, 0.16, (1.0, 2.0, 3.0), 7), 0.18)
    return buf


def sfx_ui_cancel():
    buf = [0.0] * int(0.5 * SR)
    mix_mono(buf, 0.0, render_pluck(nf("A4"), 0.45, 8, 0.991, 0.5, 1.0), 0.5)
    mix_mono(buf, 0.11, render_pluck(nf("E4"), 0.4, 9, 0.991, 0.45, 1.0), 0.48)
    mix_mono(buf, 0.0, render_drum_low(0.15, 95.0, 55.0, 0.05, 0.15, 10), 0.25)
    return buf


def sfx_ui_open():
    buf = [0.0] * int(0.42 * SR)
    mix_mono(buf, 0.0, render_whoosh(0.32, 11, 0.12, 0.7), 0.7)
    mix_mono(buf, 0.04, render_noise(0.18, 12, 0.2), 0.35)
    mix_mono(buf, 0.24, render_metal(0.12, 480.0, 13, 0.4), 0.38)
    apply_fade(buf, 0.002, 0.03)
    return buf


def sfx_ui_close():
    buf = [0.0] * int(0.32 * SR)
    mix_mono(buf, 0.0, render_whoosh(0.24, 14, 0.14, 0.6), 0.6)
    mix_mono(buf, 0.0, render_metal(0.1, 420.0, 15, 0.35), 0.45)
    apply_fade(buf, 0.002, 0.03)
    return buf


def sfx_ui_tab():
    buf = [0.0] * int(0.14 * SR)
    mix_mono(buf, 0.0, render_metal(0.1, 620.0, 16, 0.4), 0.45)
    mix_mono(buf, 0.0, render_drum_mid(0.1, 220.0, 0.03, 0.3, 17), 0.5)
    return buf


def sfx_ui_slider():
    buf = [0.0] * int(0.055 * SR)
    mix_mono(buf, 0.0, render_shaker(0.04, 18, 0.012), 0.45)
    mix_mono(buf, 0.0, render_bell(2400.0, 0.045, 0.02, (1.0, 1.6), 19), 0.22)
    return buf


def sfx_ui_error():
    buf = [0.0] * int(0.34 * SR)
    for k, t in enumerate((0.0, 0.11)):
        tone = render_tone(110.0, 0.12, TAB_REED, 0.005, 0.05, 0.6, 0.04, 0.0, 0.0, 0.02, 20 + k)
        mix_mono(buf, t, tone, 0.6)
        mix_mono(buf, t, render_drum_mid(0.12, 90.0, 0.04, 0.4, 22 + k), 0.35)
    return buf


def sfx_ui_toggle():
    buf = [0.0] * int(0.14 * SR)
    mix_mono(buf, 0.0, render_metal(0.08, 760.0, 24, 0.4), 0.45)
    mix_mono(buf, 0.055, render_metal(0.07, 1040.0, 25, 0.4), 0.4)
    return buf


def sfx_alert_info():
    buf = [0.0] * int(0.8 * SR)
    mix_mono(buf, 0.0, render_pluck(nf("D5"), 0.7, 26, 0.994, 0.7), 0.45)
    mix_mono(buf, 0.09, render_bell(nf("A5"), 0.62, 0.24, (1.0, 2.0, 2.9), 27), 0.35)
    return buf


def sfx_alert_warning():
    buf = [0.0] * int(0.72 * SR)
    mix_mono(buf, 0.0, render_tone(nf("D4"), 0.32, TAB_HORN, 0.03, 0.08, 0.85, 0.08, 4.8, 0.005, 0.03, 28), 0.5)
    mix_mono(buf, 0.22, render_tone(nf("A4"), 0.38, TAB_HORN, 0.03, 0.08, 0.85, 0.1, 4.8, 0.005, 0.03, 29), 0.5)
    return buf


def sfx_alert_danger():
    buf = [0.0] * int(0.95 * SR)
    mix_mono(buf, 0.0, render_tone(nf("D3"), 0.55, TAB_HORN, 0.02, 0.1, 0.85, 0.12, 4.6, 0.008, 0.03, 30), 0.55)
    mix_mono(buf, 0.14, render_tone(nf("A3"), 0.5, TAB_BRASS, 0.02, 0.1, 0.82, 0.12, 4.6, 0.008, 0.03, 31), 0.35)
    mix_mono(buf, 0.0, render_drum_low(0.5, 120.0, 42.0, 0.17, 0.4, 32), 0.55)
    mix_mono(buf, 0.35, render_drum_low(0.45, 110.0, 42.0, 0.16, 0.35, 33), 0.4)
    return buf


def sfx_wave_horn():
    buf = [0.0] * int(2.4 * SR)
    for k, note in enumerate(("D2", "A2", "D3")):
        tone = render_tone(nf(note), 2.2, TAB_HORN, 0.22, 0.3, 0.86, 0.4, 4.2 + k * 0.15, 0.007, 0.03, 40 + k)
        mix_mono(buf, 0.05, tone, 0.42 if k == 0 else 0.3)
    tone2 = render_tone(nf("D3"), 2.0, TAB_BRASS, 0.3, 0.3, 0.85, 0.4, 4.6, 0.006, 0.03, 43)
    mix_mono(buf, 0.12, tone2, 0.25)
    mix_mono(buf, 0.0, render_drum_low(0.7, 100.0, 38.0, 0.28, 0.35, 44), 0.4)
    return buf


def sfx_objective_complete():
    buf = [0.0] * int(1.3 * SR)
    notes = [("D4", 0.0), ("A4", 0.12), ("D5", 0.24), ("F#5", 0.36)]
    for k, (note, t) in enumerate(notes):
        mix_mono(buf, t, render_pluck(nf(note), 0.85, 50 + k, 0.995, 0.72), 0.42)
        mix_mono(buf, t, render_bell(nf(note), 0.8, 0.25, (1.0, 2.0, 3.0), 55 + k), 0.16)
    mix_mono(buf, 0.0, render_drum_low(0.6, 120.0, 52.0, 0.15, 0.25, 59), 0.3)
    return buf


def sfx_minimap_ping():
    buf = [0.0] * int(0.4 * SR)
    mix_mono(buf, 0.0, render_bell(nf("A5"), 0.35, 0.11, (1.0, 2.05, 3.1), 60), 0.55)
    apply_fade(buf, 0.001, 0.03)
    return buf


def sfx_select_unit():
    buf = [0.0] * int(0.22 * SR)
    mix_mono(buf, 0.0, render_noise(0.12, 70, 0.35), 0.35)
    mix_mono(buf, 0.03, render_metal(0.1, 680.0, 71, 0.32), 0.35)
    mix_mono(buf, 0.0, render_drum_mid(0.1, 175.0, 0.03, 0.25, 72), 0.3)
    apply_fade(buf, 0.002, 0.03)
    return buf


def sfx_select_building():
    buf = [0.0] * int(0.2 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.18, 130.0, 70.0, 0.05, 0.3, 73), 0.55)
    mix_mono(buf, 0.0, render_noise(0.12, 74, 0.08), 0.45)
    apply_fade(buf, 0.002, 0.03)
    return buf


def sfx_select_hero():
    buf = [0.0] * int(0.45 * SR)
    mix_mono(buf, 0.0, render_pluck(nf("D5"), 0.4, 75, 0.994, 0.72), 0.45)
    mix_mono(buf, 0.07, render_pluck(nf("A5"), 0.36, 76, 0.994, 0.7), 0.38)
    mix_mono(buf, 0.0, render_metal(0.12, 640.0, 77, 0.35), 0.28)
    return buf


def sfx_select_enemy():
    buf = [0.0] * int(0.22 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.2, 105.0, 52.0, 0.06, 0.3, 78), 0.55)
    mix_mono(buf, 0.0, render_tone(120.0, 0.14, TAB_REED, 0.01, 0.05, 0.5, 0.04, 0.0, 0.0, 0.02, 79), 0.28)
    apply_fade(buf, 0.002, 0.03)
    return buf


def sfx_order_move():
    buf = [0.0] * int(0.24 * SR)
    mix_mono(buf, 0.0, render_metal(0.07, 760.0, 80, 0.35), 0.35)
    mix_mono(buf, 0.07, render_metal(0.07, 820.0, 81, 0.35), 0.3)
    mix_mono(buf, 0.0, render_whoosh(0.2, 82, 0.2, 0.5), 0.25)
    return buf


def sfx_order_attack():
    buf = [0.0] * int(0.42 * SR)
    mix_mono(buf, 0.0, render_tone(nf("D3"), 0.35, TAB_BRASS, 0.015, 0.08, 0.75, 0.1, 4.8, 0.006, 0.025, 83), 0.5)
    mix_mono(buf, 0.0, render_metal(0.25, 540.0, 84, 0.8), 0.4)
    mix_mono(buf, 0.0, render_drum_low(0.3, 120.0, 48.0, 0.1, 0.45, 85), 0.45)
    return buf


def sfx_order_patrol():
    buf = [0.0] * int(0.5 * SR)
    mix_mono(buf, 0.0, render_tone(nf("A4"), 0.16, TAB_HORN, 0.02, 0.05, 0.8, 0.05, 4.8, 0.005, 0.025, 86), 0.42)
    mix_mono(buf, 0.12, render_tone(nf("E5"), 0.23, TAB_HORN, 0.02, 0.05, 0.8, 0.08, 4.8, 0.005, 0.025, 87), 0.38)
    return buf


def sfx_order_stop():
    buf = [0.0] * int(0.18 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.16, 120.0, 65.0, 0.045, 0.35, 88), 0.55)
    apply_fade(buf, 0.002, 0.025)
    return buf


def sfx_order_stance():
    buf = [0.0] * int(0.26 * SR)
    mix_mono(buf, 0.0, render_noise(0.22, 89, 0.2), 0.5)
    mix_mono(buf, 0.02, render_metal(0.1, 520.0, 90, 0.3), 0.28)
    apply_fade(buf, 0.004, 0.04)
    return buf


def sfx_order_formation():
    buf = [0.0] * int(0.36 * SR)
    for k, t in enumerate((0.0, 0.08, 0.16)):
        mix_mono(buf, t, render_drum_mid(0.12, 170.0 + k * 15, 0.04, 0.4, 91 + k), 0.45)
        mix_mono(buf, t, render_metal(0.08, 620.0 + k * 40, 94 + k, 0.3), 0.25)
    return buf


def sfx_order_gather():
    buf = [0.0] * int(0.3 * SR)
    mix_mono(buf, 0.0, render_pluck(210.0, 0.22, 97, 0.99, 0.4), 0.5)
    mix_mono(buf, 0.05, render_metal(0.12, 700.0, 98, 0.35), 0.3)
    return buf


def sfx_order_build():
    buf = [0.0] * int(0.36 * SR)
    for k, t in enumerate((0.0, 0.12)):
        mix_mono(buf, t, render_metal(0.12, 500.0 - k * 40, 99 + k, 0.35), 0.32)
        mix_mono(buf, t, render_drum_mid(0.14, 150.0, 0.045, 0.5, 101 + k), 0.5)
    return buf


def sfx_order_rally():
    buf = [0.0] * int(0.55 * SR)
    mix_mono(buf, 0.0, render_whoosh(0.45, 102, 0.15, 0.7), 0.55)
    mix_mono(buf, 0.17, render_tone(nf("D4"), 0.25, TAB_HORN, 0.03, 0.06, 0.8, 0.08, 4.8, 0.005, 0.02, 103), 0.3)
    return buf


def sfx_order_weapon():
    buf = [0.0] * int(0.4 * SR)
    mix_mono(buf, 0.0, render_metal(0.35, 720.0, 104, 0.9), 0.45)
    mix_mono(buf, 0.0, render_whoosh(0.28, 105, 0.4, 0.6), 0.35)
    return buf


def sfx_order_queue():
    buf = [0.0] * int(0.18 * SR)
    mix_mono(buf, 0.0, render_metal(0.07, 800.0, 106, 0.35), 0.35)
    mix_mono(buf, 0.06, render_metal(0.07, 880.0, 107, 0.35), 0.3)
    return buf


def sfx_work_chop(seed=108, variant=False):
    buf = [0.0] * int(0.32 * SR)
    mix_mono(buf, 0.0, render_noise(0.08, seed, 0.5), 0.5)
    mix_mono(buf, 0.0, render_drum_mid(0.18, 150.0 if not variant else 130.0, 0.05, 0.45, seed + 1), 0.65)
    mix_mono(buf, 0.015, render_pluck(190.0 if not variant else 160.0, 0.24, seed + 2, 0.988, 0.35), 0.4)
    apply_fade(buf, 0.001, 0.03)
    return buf


def sfx_work_mine():
    buf = [0.0] * int(0.36 * SR)
    mix_mono(buf, 0.0, render_metal(0.3, 880.0, 110, 0.85), 0.45)
    mix_mono(buf, 0.0, render_drum_mid(0.15, 120.0, 0.05, 0.5, 111), 0.55)
    mix_mono(buf, 0.02, render_noise(0.12, 112, 0.3), 0.3)
    return buf


def sfx_work_farm():
    buf = [0.0] * int(0.28 * SR)
    mix_mono(buf, 0.0, render_noise(0.18, 113, 0.12), 0.55)
    mix_mono(buf, 0.02, render_drum_mid(0.14, 110.0, 0.05, 0.4, 114), 0.45)
    apply_fade(buf, 0.003, 0.04)
    return buf


def sfx_res_gold():
    buf = [0.0] * int(0.42 * SR)
    for k, t in enumerate((0.0, 0.045, 0.09, 0.16, 0.23)):
        f = 1800.0 + (k * 173 % 500)
        mix_mono(buf, t, render_bell(f, 0.22, 0.07 + 0.01 * (k % 3), (1.0, 2.02, 3.1), 120 + k), 0.28)
        mix_mono(buf, t, render_metal(0.1, 900.0 + k * 50, 126 + k, 0.4), 0.16)
    return buf


def sfx_res_wood():
    buf = [0.0] * int(0.28 * SR)
    mix_mono(buf, 0.0, render_pluck(135.0, 0.24, 131, 0.989, 0.3), 0.55)
    mix_mono(buf, 0.02, render_drum_mid(0.15, 110.0, 0.045, 0.35, 132), 0.55)
    mix_mono(buf, 0.06, render_pluck(165.0, 0.2, 133, 0.989, 0.3), 0.4)
    return buf


def sfx_res_food():
    buf = [0.0] * int(0.28 * SR)
    mix_mono(buf, 0.0, render_noise(0.16, 134, 0.16), 0.45)
    mix_mono(buf, 0.02, render_drum_mid(0.16, 130.0, 0.05, 0.25, 135), 0.55)
    apply_fade(buf, 0.004, 0.04)
    return buf


def sfx_build_place():
    buf = [0.0] * int(0.55 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.45, 125.0, 48.0, 0.14, 0.45, 136), 0.65)
    mix_mono(buf, 0.0, render_noise(0.3, 137, 0.12), 0.45)
    mix_mono(buf, 0.08, render_pluck(150.0, 0.3, 138, 0.988, 0.35), 0.3)
    return buf


def sfx_build_hammer(seed=140):
    buf = [0.0] * int(0.27 * SR)
    mix_mono(buf, 0.0, render_metal(0.15, 560.0, seed, 0.45), 0.38)
    mix_mono(buf, 0.0, render_drum_mid(0.16, 145.0, 0.05, 0.5, seed + 1), 0.6)
    mix_mono(buf, 0.0, render_noise(0.08, seed + 2, 0.4), 0.3)
    apply_fade(buf, 0.001, 0.025)
    return buf


def sfx_build_complete():
    buf = [0.0] * int(1.05 * SR)
    mix_mono(buf, 0.0, render_drum_mid(0.2, 150.0, 0.06, 0.5, 150), 0.5)
    mix_mono(buf, 0.0, render_metal(0.15, 600.0, 151, 0.4), 0.3)
    for k, (note, t) in enumerate((("D4", 0.1), ("A4", 0.22), ("D5", 0.34))):
        mix_mono(buf, t, render_pluck(nf(note), 0.65, 152 + k, 0.994, 0.65), 0.42)
        mix_mono(buf, t, render_bell(nf(note), 0.55, 0.2, (1.0, 2.0, 3.0), 156 + k), 0.14)
    return buf


def sfx_building_upgrade():
    buf = [0.0] * int(1.25 * SR)
    mix_mono(buf, 0.0, render_noise(0.7, 160, 0.07), 0.5)
    mix_mono(buf, 0.0, render_metal(0.4, 420.0, 161, 0.5), 0.28)
    for k, (note, t) in enumerate((("D4", 0.2), ("F#4", 0.34), ("A4", 0.48), ("D5", 0.62))):
        mix_mono(buf, t, render_pluck(nf(note), 0.6, 162 + k, 0.994, 0.7), 0.34)
        mix_mono(buf, t, render_bell(nf(note), 0.5, 0.2, (1.0, 2.02, 3.0), 166 + k), 0.12)
    return buf


def sfx_building_destroyed():
    buf = [0.0] * int(1.6 * SR)
    mix_mono(buf, 0.0, render_drum_low(1.2, 110.0, 32.0, 0.4, 0.5, 170), 0.75)
    mix_mono(buf, 0.0, render_noise(1.3, 171, 0.1), 0.55)
    mix_mono(buf, 0.08, render_noise(1.1, 172, 0.3), 0.35)
    for k, t in enumerate((0.15, 0.35, 0.58, 0.8)):
        mix_mono(buf, t, render_drum_mid(0.25, 130.0 - k * 10, 0.07, 0.5, 173 + k), 0.32)
    return buf


def sfx_hit_building():
    buf = [0.0] * int(0.32 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.28, 130.0, 55.0, 0.08, 0.45, 180), 0.65)
    mix_mono(buf, 0.0, render_noise(0.16, 181, 0.3), 0.4)
    mix_mono(buf, 0.0, render_metal(0.16, 460.0, 182, 0.4), 0.2)
    apply_fade(buf, 0.001, 0.03)
    return buf


def sfx_train_start():
    buf = [0.0] * int(0.4 * SR)
    mix_mono(buf, 0.0, render_metal(0.16, 620.0, 183, 0.35), 0.3)
    mix_mono(buf, 0.03, render_tone(nf("D4"), 0.25, TAB_HORN, 0.03, 0.06, 0.8, 0.08, 4.8, 0.005, 0.02, 184), 0.32)
    return buf


def sfx_train_complete():
    buf = [0.0] * int(0.7 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.35, 115.0, 50.0, 0.12, 0.3, 185), 0.45)
    mix_mono(buf, 0.05, render_pluck(nf("D5"), 0.6, 186, 0.994, 0.7), 0.42)
    mix_mono(buf, 0.05, render_bell(nf("A5"), 0.5, 0.2, (1.0, 2.0), 187), 0.18)
    return buf


def sfx_train_cancel():
    buf = [0.0] * int(0.28 * SR)
    mix_mono(buf, 0.0, render_pluck(nf("A4"), 0.22, 188, 0.991, 0.45), 0.42)
    mix_mono(buf, 0.08, render_pluck(nf("E4"), 0.2, 189, 0.991, 0.4), 0.38)
    return buf


def sfx_research_start():
    buf = [0.0] * int(0.42 * SR)
    mix_mono(buf, 0.0, render_noise(0.3, 190, 0.22), 0.45)
    mix_mono(buf, 0.05, render_bell(nf("A5"), 0.35, 0.14, (1.0, 2.0, 3.0), 191), 0.28)
    return buf


def sfx_research_complete():
    buf = [0.0] * int(1.05 * SR)
    for k, (note, t) in enumerate((("A4", 0.0), ("C5", 0.12), ("E5", 0.24), ("A5", 0.36))):
        mix_mono(buf, t, render_bell(nf(note), 0.65, 0.24, (1.0, 2.0, 3.0, 4.2), 192 + k), 0.3)
        mix_mono(buf, t, render_pluck(nf(note), 0.6, 196 + k, 0.994, 0.7), 0.28)
    return buf


def sfx_craft_start():
    buf = [0.0] * int(0.32 * SR)
    mix_mono(buf, 0.0, render_metal(0.28, 700.0, 200, 0.9), 0.55)
    mix_mono(buf, 0.0, render_drum_mid(0.14, 170.0, 0.05, 0.4, 201), 0.35)
    return buf


def sfx_craft_complete():
    buf = [0.0] * int(0.95 * SR)
    mix_mono(buf, 0.0, render_metal(0.5, 760.0, 202, 1.0), 0.5)
    mix_mono(buf, 0.08, render_bell(nf("D5"), 0.7, 0.24, (1.0, 2.0, 3.0), 203), 0.3)
    mix_mono(buf, 0.2, render_bell(nf("A5"), 0.65, 0.22, (1.0, 2.0, 3.0), 204), 0.25)
    return buf


def sfx_sell_loot():
    buf = [0.0] * int(0.42 * SR)
    for k, t in enumerate((0.0, 0.05, 0.11, 0.18)):
        mix_mono(buf, t, render_bell(1700.0 + k * 190, 0.24, 0.08, (1.0, 2.03), 205 + k), 0.3)
    mix_mono(buf, 0.05, render_metal(0.15, 1050.0, 209, 0.45), 0.18)
    return buf


def sfx_salvage():
    buf = [0.0] * int(0.42 * SR)
    mix_mono(buf, 0.0, render_noise(0.26, 210, 0.25), 0.45)
    mix_mono(buf, 0.03, render_metal(0.2, 660.0, 211, 0.5), 0.35)
    mix_mono(buf, 0.11, render_drum_mid(0.12, 150.0, 0.04, 0.35, 212), 0.35)
    return buf


def sfx_revive_hero():
    buf = [0.0] * int(2.1 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.8, 115.0, 40.0, 0.3, 0.35, 213), 0.55)
    for k, note in enumerate(("D2", "A2", "D3", "A3")):
        tone = render_tone(nf(note), 1.75, TAB_HORN, 0.25, 0.25, 0.85, 0.35, 4.6 + k * 0.15, 0.006, 0.025, 214 + k)
        mix_mono(buf, 0.18 + k * 0.03, tone, 0.32 - k * 0.04)
    for k, (note, t) in enumerate((("D4", 0.45), ("A4", 0.65), ("D5", 0.85), ("F#5", 1.05))):
        mix_mono(buf, t, render_pluck(nf(note), 0.9, 218 + k, 0.995, 0.72), 0.3)
        mix_mono(buf, t, render_bell(nf(note), 0.8, 0.28, (1.0, 2.0, 3.0), 222 + k), 0.15)
    mix_mono(buf, 0.75, render_drum_low(0.6, 120.0, 44.0, 0.22, 0.35, 226), 0.45)
    return buf


def sfx_ability_hero():
    buf = [0.0] * int(1.3 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.6, 125.0, 42.0, 0.22, 0.4, 227), 0.55)
    mix_mono(buf, 0.0, render_tone(nf("D3"), 1.0, TAB_HORN, 0.05, 0.15, 0.85, 0.2, 5.0, 0.008, 0.035, 228), 0.48)
    mix_mono(buf, 0.12, render_tone(nf("A3"), 0.85, TAB_BRASS, 0.05, 0.15, 0.85, 0.2, 5.0, 0.008, 0.035, 229), 0.36)
    mix_mono(buf, 0.25, render_voice("ah", 0.55, 150.0, 0.12, 0.03, 0.1, 230, 0.06), 0.28)
    mix_mono(buf, 0.45, render_pluck(nf("D5"), 0.7, 231, 0.995, 0.75), 0.3)
    return buf


def sfx_ability_support():
    buf = [0.0] * int(1.1 * SR)
    mix_mono(buf, 0.0, render_tone(nf("D5"), 0.85, TAB_FLUTE, 0.15, 0.2, 0.8, 0.3, 5.6, 0.01, 0.06, 232), 0.28)
    mix_mono(buf, 0.1, render_tone(nf("A5"), 0.8, TAB_FLUTE, 0.18, 0.2, 0.8, 0.3, 5.9, 0.01, 0.06, 233), 0.22)
    for k, t in enumerate((0.02, 0.2, 0.38, 0.56)):
        mix_mono(buf, t, render_bell(1800.0 + k * 340, 0.45, 0.18, (1.0, 2.0, 3.0), 234 + k), 0.14)
    return buf


def sfx_sword_clash(seed=240, base=560.0):
    buf = [0.0] * int(0.5 * SR)
    mix_mono(buf, 0.0, render_metal(0.45, base, seed, 1.0), 0.65)
    mix_mono(buf, 0.0, render_metal(0.35, base * 1.37, seed + 1, 0.7), 0.35)
    mix_mono(buf, 0.0, render_noise(0.07, seed + 2, 0.6), 0.25)
    return buf


def sfx_sword_hit():
    buf = [0.0] * int(0.28 * SR)
    mix_mono(buf, 0.0, render_drum_mid(0.2, 150.0, 0.06, 0.55, 250), 0.65)
    mix_mono(buf, 0.0, render_metal(0.16, 420.0, 251, 0.5), 0.28)
    mix_mono(buf, 0.0, render_noise(0.12, 252, 0.3), 0.4)
    return buf


def sfx_spear_hit():
    buf = [0.0] * int(0.25 * SR)
    mix_mono(buf, 0.0, render_drum_mid(0.18, 190.0, 0.045, 0.5, 253), 0.6)
    mix_mono(buf, 0.0, render_metal(0.15, 780.0, 254, 0.65), 0.3)
    mix_mono(buf, 0.0, render_noise(0.09, 255, 0.45), 0.45)
    return buf


def sfx_shield_block():
    buf = [0.0] * int(0.23 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.2, 140.0, 75.0, 0.06, 0.35, 256), 0.55)
    mix_mono(buf, 0.0, render_noise(0.12, 257, 0.2), 0.35)
    mix_mono(buf, 0.0, render_pluck(190.0, 0.18, 258, 0.988, 0.3), 0.35)
    return buf


def sfx_arrow_shot():
    buf = [0.0] * int(0.34 * SR)
    mix_mono(buf, 0.0, render_pluck(190.0, 0.25, 259, 0.986, 0.7), 0.5)
    mix_mono(buf, 0.0, render_tone(280.0, 0.12, TAB_BASS, 0.005, 0.05, 0.4, 0.04, 0, 0, 0, 260, -0.15, 0.1), 0.35)
    mix_mono(buf, 0.02, render_whoosh(0.28, 261, 0.35, 0.5), 0.5)
    return buf


def sfx_arrow_hit():
    buf = [0.0] * int(0.22 * SR)
    mix_mono(buf, 0.0, render_drum_mid(0.16, 170.0, 0.035, 0.4, 262), 0.55)
    mix_mono(buf, 0.0, render_pluck(230.0, 0.16, 263, 0.985, 0.35), 0.4)
    mix_mono(buf, 0.0, render_noise(0.07, 264, 0.35), 0.35)
    return buf


def sfx_unit_death(seed=270, pitch=135.0):
    buf = [0.0] * int(0.62 * SR)
    mix_mono(buf, 0.0, render_voice("ah", 0.3, pitch, -0.25, 0.02, 0.12, seed, 0.08), 0.42)
    mix_mono(buf, 0.0, render_drum_mid(0.18, 140.0, 0.05, 0.45, seed + 1), 0.35)
    for k, t in enumerate((0.14, 0.22, 0.3)):
        mix_mono(buf, t, render_metal(0.14, 500.0 + k * 90, seed + 2 + k, 0.4), 0.2)
    buf = [v * 1.0 for v in buf]
    return buf


def sfx_hero_death():
    buf = [0.0] * int(1.5 * SR)
    mix_mono(buf, 0.0, render_voice("oh", 0.75, 108.0, -0.3, 0.03, 0.2, 280, 0.09), 0.5)
    mix_mono(buf, 0.12, render_tone(nf("D2"), 1.2, TAB_HORN, 0.12, 0.25, 0.82, 0.35, 4.0, 0.009, 0.03, 281), 0.42)
    mix_mono(buf, 0.5, render_drum_low(0.8, 100.0, 35.0, 0.3, 0.4, 282), 0.55)
    mix_mono(buf, 0.35, render_metal(0.4, 420.0, 283, 0.5), 0.25)
    return buf


def sfx_siege_ram():
    buf = [0.0] * int(0.8 * SR)
    mix_mono(buf, 0.0, render_drum_low(0.65, 100.0, 36.0, 0.22, 0.45, 284), 0.7)
    mix_mono(buf, 0.0, render_pluck(110.0, 0.5, 285, 0.988, 0.3), 0.35)
    mix_mono(buf, 0.0, render_noise(0.25, 286, 0.12), 0.45)
    mix_mono(buf, 0.12, render_metal(0.3, 360.0, 287, 0.5), 0.25)
    return buf


def sfx_fire_crackle():
    rng = random.Random(290)
    count = int(2.4 * SR)
    buf = [0.0] * count
    lp = 0.0
    for i in range(count):
        r = rng.uniform(-1.0, 1.0)
        lp += 0.05 * (r - lp)
        buf[i] = lp * 0.35
    for k in range(26):
        t = rng.random() * 2.2
        mix_mono(buf, t, render_shaker(rng.uniform(0.02, 0.07), 291 + k, 0.01 + rng.random() * 0.02), rng.uniform(0.2, 0.6))
    apply_fade(buf, 0.02, 0.05)
    return buf


# ---------------------------------------------------------------------------
# Voice cues (non-linguistic formant syllables, original)
# ---------------------------------------------------------------------------
def make_voice_cue(segments, peak=0.78):
    """segments: list of (vowel, dur, f0, pitch_bend, gain)."""
    total_dur = sum(s[1] for s in segments) + 0.05 * (len(segments) - 1)
    buf = [0.0] * int((total_dur + 0.05) * SR)
    cursor = 0.0
    for idx, (vowel, dur, f0, bend, gain) in enumerate(segments):
        samples = render_voice(vowel, dur, f0, bend, min(0.025, dur * 0.2), min(0.08, dur * 0.35), 300 + idx,
                               0.06, 0.015)
        mix_mono(buf, cursor, samples, gain)
        cursor += dur + 0.05
    apply_fade(buf, 0.005, 0.03)
    return buf


def write_voice(name, samples, peak=0.78):
    duration = write_wav(os.path.join(VOICE_DIR, name), samples, peak)
    print("  voice  %-28s %6.2fs" % (name, duration))


def generate_voices():
    cues = {
        "voice_spartan_ack1.wav": [("ah", 0.22, 128.0, 0.12, 1.0)],
        "voice_spartan_ack2.wav": [("eh", 0.17, 140.0, 0.18, 1.0), ("ah", 0.2, 118.0, -0.08, 0.9)],
        "voice_spartan_select.wav": [("eh", 0.2, 132.0, 0.2, 1.0)],
        "voice_spartan_attack.wav": [("ah", 0.2, 150.0, 0.25, 1.0), ("oh", 0.34, 118.0, -0.16, 1.0)],
        "voice_spartan_build.wav": [("oh", 0.24, 112.0, 0.1, 1.0), ("ah", 0.2, 105.0, -0.12, 0.9)],
        "voice_persian_ack1.wav": [("oh", 0.26, 112.0, 0.14, 1.0)],
        "voice_persian_ack2.wav": [("ah", 0.2, 122.0, 0.16, 1.0), ("eh", 0.22, 102.0, -0.1, 0.9)],
        "voice_persian_select.wav": [("oh", 0.22, 108.0, 0.18, 1.0)],
        "voice_persian_attack.wav": [("eh", 0.18, 138.0, 0.22, 1.0), ("ah", 0.36, 108.0, -0.15, 1.0)],
        "voice_egyptian_ack1.wav": [("ee", 0.22, 165.0, 0.14, 1.0)],
        "voice_egyptian_ack2.wav": [("eh", 0.18, 178.0, 0.18, 1.0), ("ah", 0.22, 150.0, -0.1, 0.9)],
        "voice_egyptian_select.wav": [("ee", 0.2, 170.0, 0.16, 1.0)],
        "voice_egyptian_attack.wav": [("eh", 0.18, 190.0, 0.25, 1.0), ("ee", 0.3, 160.0, -0.12, 1.0)],
        "voice_hero_spartan.wav": [("ah", 0.24, 100.0, 0.16, 1.0), ("oh", 0.55, 92.0, -0.12, 1.0)],
        "voice_hero_persian.wav": [("oh", 0.3, 92.0, 0.12, 1.0), ("ah", 0.5, 84.0, -0.14, 1.0)],
        "voice_hero_egyptian.wav": [("eh", 0.26, 130.0, 0.16, 1.0), ("ee", 0.5, 118.0, -0.1, 1.0)],
    }
    for name, segments in cues.items():
        write_voice(name, make_voice_cue(segments))


def _unit_hash(text, salt=0):
    """Small deterministic FNV-style hash used to personalise each unit selection voice."""
    h = 2166136261 ^ (salt & 0xFFFFFFFF)
    for ch in text:
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    return h


def _unit_voice_segments(unit):
    """Builds 1-2 very short formant segments tailored to a unit's id, class and faction."""
    uid = unit.get("id", "")
    faction = unit.get("faction", "lacedaemonians")
    cls = unit.get("class", "light")
    h = _unit_hash(uid)
    h2 = _unit_hash(uid, 7919)
    vowels = ("ah", "eh", "oh", "ee", "oo", "ae")
    base = {"lacedaemonians": 126.0, "persians": 112.0, "egyptians": 148.0}.get(faction, 130.0)
    if uid in ("horse", "racer", "persian_horse", "egyptian_horse"):
        pitch = 310.0 + (h % 5) * 14.0
        vowel = ("ee", "ae", "ee")[h % 3]
        bend = 0.16 + (h2 % 9) * 0.012
        return [(vowel, 0.11 + (h2 % 4) * 0.01, pitch, bend, 1.0, 0.10, 0.02),
                ("eh", 0.12 + (h % 3) * 0.01, pitch * 0.82, -bend * 0.8, 0.9, 0.10, 0.02)]
    if uid == "camel":
        pitch = 132.0 + (h % 20)
        return [("oh", 0.16 + (h2 % 4) * 0.01, pitch, -0.12, 1.0, 0.12, 0.03),
                ("ah", 0.14, pitch * 0.86, 0.08, 0.85, 0.12, 0.025)]
    if uid in ("elephant", "war_elephant"):
        pitch = 74.0 + (h % 12)
        return [("oo", 0.20 + (h2 % 3) * 0.015, pitch, 0.16, 1.0, 0.15, 0.035),
                ("oh", 0.13, pitch * 1.18, -0.10, 0.9, 0.15, 0.03)]
    if uid == "sacred_panther":
        pitch = 86.0 + (h % 14)
        return [("ah", 0.17 + (h2 % 3) * 0.01, pitch, -0.14, 1.0, 0.16, 0.04),
                ("oh", 0.12, pitch * 0.82, 0.10, 0.85, 0.16, 0.035)]
    if unit.get("isAnimal"):
        pitch = 180.0 + (h % 11) * 9.0
        return [(vowels[h % 3], 0.13 + (h2 % 3) * 0.01, pitch, 0.14, 1.0, 0.12, 0.025),
                (vowels[(h2 + 1) % 3], 0.11, pitch * 0.84, -0.10, 0.85, 0.12, 0.02)]
    if unit.get("isHero"):
        pitch = {"lacedaemonians": 98.0, "persians": 90.0, "egyptians": 118.0}.get(faction, 96.0)
        pitch *= 0.94 + ((h % 9) / 40.0)
        vowel = vowels[h % len(vowels)]
        vowel2 = vowels[(h2 + 1) % len(vowels)]
        bend = 0.10 + (h2 % 7) * 0.014
        return [(vowel, 0.20 + (h % 4) * 0.01, pitch, bend, 1.0, 0.08, 0.02),
                (vowel2, 0.15, pitch * 0.88, -bend * 0.7, 0.95, 0.08, 0.018)]

    pitch = base
    if cls == "heavy":
        pitch *= 0.9
    elif cls == "light":
        pitch *= 1.13
    elif cls == "medium":
        pitch *= 1.02
    elif cls == "support":
        pitch *= 1.20
    elif cls == "worker":
        pitch *= 1.18
    elif cls == "siege":
        pitch *= 0.96
    if unit.get("isNaval") or unit.get("isStationary") or unit.get("crewRequired", 0) > 0:
        pitch *= 0.96
    if "priestess" in uid:
        pitch *= 1.45
    elif "priest" in uid:
        pitch *= 1.22
    elif "flute" in uid:
        pitch *= 1.12
    # Give every definition a distinct pitch offset in about a fourth of range.
    pitch *= 2.0 ** (((h % 17) - 8) / 36.0)
    vowel = vowels[h % len(vowels)]
    vowel2 = vowels[(h2 + 2) % len(vowels)]
    bend = (0.10 + (h2 % 6) * 0.018) * (1.0 if (h2 & 1) == 0 else -1.0)
    if cls == "worker" or cls == "light" or (h2 % 5) == 0:
        return [(vowel, 0.16 + (h % 5) * 0.014, pitch, bend, 1.0, 0.055, 0.014)]
    return [(vowel, 0.14 + (h % 4) * 0.012, pitch, bend, 1.0, 0.055, 0.014),
            (vowel2, 0.11 + (h2 % 4) * 0.010, pitch * 0.9, -bend * 0.75, 0.9, 0.055, 0.012)]


def make_unit_voice(unit):
    """Synthesises one short, softly limited custom selection cue for a unit definition."""
    segments = _unit_voice_segments(unit)
    gap = 0.025
    total_dur = sum(s[1] for s in segments) + gap * (len(segments) - 1)
    buf = [0.0] * int((total_dur + 0.03) * SR)
    cursor = 0.0
    seed = _unit_hash(unit.get("id", "")) % 100000
    for idx, (vowel, dur, f0, bend, gain, breath, vibrato_depth) in enumerate(segments):
        samples = render_voice(vowel, dur, f0, bend, min(0.016, dur * 0.18), min(0.045, dur * 0.30),
                               seed + idx * 37, breath, vibrato_depth)
        mix_mono(buf, cursor, samples, gain)
        cursor += dur + gap
    apply_fade(buf, 0.004, 0.02)
    return buf


def generate_unit_voices():
    """Generates a short custom selection vocalisation for every unit in gamedata.json."""
    data_path = os.path.join(ROOT, "Assets", "Data", "gamedata.json")
    with open(data_path, encoding="utf-8") as handle:
        data = json.load(handle)
    count = 0
    for unit in data["units"]:
        uid = unit.get("id", "")
        if not uid:
            continue
        samples = make_unit_voice(unit)
        write_wav(os.path.join(VOICE_UNIT_DIR, "voice_unit_" + uid + ".wav"), samples, peak=0.60)
        count += 1
    print("  unit voices: %d short custom selection cues" % count)
    return count


# ---------------------------------------------------------------------------
# SFX table & entry point
# ---------------------------------------------------------------------------
SFX_GENERATORS = {
    "ui_click.wav": sfx_ui_click,
    "ui_hover.wav": sfx_ui_hover,
    "ui_confirm.wav": sfx_ui_confirm,
    "ui_cancel.wav": sfx_ui_cancel,
    "ui_open.wav": sfx_ui_open,
    "ui_close.wav": sfx_ui_close,
    "ui_tab.wav": sfx_ui_tab,
    "ui_slider.wav": sfx_ui_slider,
    "ui_error.wav": sfx_ui_error,
    "ui_toggle.wav": sfx_ui_toggle,
    "alert_info.wav": sfx_alert_info,
    "alert_warning.wav": sfx_alert_warning,
    "alert_danger.wav": sfx_alert_danger,
    "wave_horn.wav": sfx_wave_horn,
    "objective_complete.wav": sfx_objective_complete,
    "minimap_ping.wav": sfx_minimap_ping,
    "select_unit.wav": sfx_select_unit,
    "select_building.wav": sfx_select_building,
    "select_hero.wav": sfx_select_hero,
    "select_enemy.wav": sfx_select_enemy,
    "order_move.wav": sfx_order_move,
    "order_attack.wav": sfx_order_attack,
    "order_patrol.wav": sfx_order_patrol,
    "order_stop.wav": sfx_order_stop,
    "order_stance.wav": sfx_order_stance,
    "order_formation.wav": sfx_order_formation,
    "order_gather.wav": sfx_order_gather,
    "order_build.wav": sfx_order_build,
    "order_rally.wav": sfx_order_rally,
    "order_weapon.wav": sfx_order_weapon,
    "order_queue.wav": sfx_order_queue,
    "work_chop.wav": lambda: sfx_work_chop(108, False),
    "work_chop2.wav": lambda: sfx_work_chop(118, True),
    "work_mine.wav": sfx_work_mine,
    "work_farm.wav": sfx_work_farm,
    "res_gold.wav": sfx_res_gold,
    "res_wood.wav": sfx_res_wood,
    "res_food.wav": sfx_res_food,
    "build_place.wav": sfx_build_place,
    "build_hammer.wav": lambda: sfx_build_hammer(140),
    "build_hammer2.wav": lambda: sfx_build_hammer(145),
    "build_complete.wav": sfx_build_complete,
    "building_upgrade.wav": sfx_building_upgrade,
    "building_destroyed.wav": sfx_building_destroyed,
    "hit_building.wav": sfx_hit_building,
    "train_start.wav": sfx_train_start,
    "train_complete.wav": sfx_train_complete,
    "train_cancel.wav": sfx_train_cancel,
    "research_start.wav": sfx_research_start,
    "research_complete.wav": sfx_research_complete,
    "craft_start.wav": sfx_craft_start,
    "craft_complete.wav": sfx_craft_complete,
    "sell_loot.wav": sfx_sell_loot,
    "salvage.wav": sfx_salvage,
    "revive_hero.wav": sfx_revive_hero,
    "ability_hero.wav": sfx_ability_hero,
    "ability_support.wav": sfx_ability_support,
    "sword_clash1.wav": lambda: sfx_sword_clash(240, 560.0),
    "sword_clash2.wav": lambda: sfx_sword_clash(244, 640.0),
    "sword_clash3.wav": lambda: sfx_sword_clash(248, 490.0),
    "sword_hit.wav": sfx_sword_hit,
    "spear_hit.wav": sfx_spear_hit,
    "shield_block.wav": sfx_shield_block,
    "arrow_shot.wav": sfx_arrow_shot,
    "arrow_hit.wav": sfx_arrow_hit,
    "unit_death1.wav": lambda: sfx_unit_death(270, 135.0),
    "unit_death2.wav": lambda: sfx_unit_death(275, 118.0),
    "hero_death.wav": sfx_hero_death,
    "siege_ram.wav": sfx_siege_ram,
    "fire_crackle.wav": sfx_fire_crackle,
}


def wanted(name):
    return not FILTER or FILTER.lower() in name.lower()


def main():
    print("Generating original audio assets into", AUDIO_ROOT)
    music_count = 0
    for name, builder, peak in MUSIC_BUILDERS:
        if not wanted(name):
            continue
        track = builder()
        _write_track(name, track, peak)
        music_count += 1
    amb_count = 0
    if wanted("amb_coast"):
        build_ambience_coast()
        amb_count += 1
    if wanted("amb_desert"):
        build_ambience_desert()
        amb_count += 1
    if wanted("amb_nile"):
        build_ambience_nile()
        amb_count += 1
    sfx_count = 0
    for name, factory in SFX_GENERATORS.items():
        if not wanted(name):
            continue
        write_sfx(name, factory())
        sfx_count += 1
    voice_count = 0
    if not FILTER or "voice" in FILTER.lower() or "unit" in FILTER.lower():
        generate_voices()
        voice_count = 16
    unit_voice_count = 0
    if not FILTER or "voice" in FILTER.lower() or "unit" in FILTER.lower():
        unit_voice_count = generate_unit_voices()
    print("Done: %d music, %d ambience, %d sfx, %d voice cues, %d unit voices." %
          (music_count, amb_count, sfx_count, voice_count, unit_voice_count))


if __name__ == "__main__":
    main()
