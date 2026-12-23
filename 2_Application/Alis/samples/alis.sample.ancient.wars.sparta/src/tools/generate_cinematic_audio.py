#!/usr/bin/env python3
"""Generates localized voice-over WAV clips for every cinematic shot.

Each shot in `Assets/Data/cinematics.json` references a localization key. The script resolves
the English, Spanish and French strings and synthesises one original narration clip per
language under `Assets/Audio/Voice/Cinematics/` as 16-bit mono PCM WAV (16 kHz).
On macOS it uses the built-in `say` voices and normalises/trims the result with the standard
`wave` module; no third-party packages are required.

Usage (from the sample directory):
    python3 tools/generate_cinematic_audio.py [--update-durations] [substring-filter]
"""
import json
import math
import os
import re
import shutil
import subprocess
import sys
import wave

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DATA = os.path.join(ROOT, "Assets", "Data")
OUT_DIR = os.path.join(ROOT, "Assets", "Audio", "Voice", "Cinematics")

# Per-language narrator candidates (first installed voice wins) and dramatic pacing.
# The speech is pitched down and shaped with a warm chest EQ, gentle compression and a subtle
# hall tail so the narration reads as a film-trailer voice instead of a flat system TTS.
LANGUAGES = (
    ("en", "en", 158, (
        ("Daniel (Inglés (RU))", 0.90),
        ("Daniel", 0.90),
        ("Reed (Inglés (RU))", 0.91),
        ("Grandpa (Inglés (RU))", 0.93),
    )),
    ("es", "es", 158, (
        ("Reed (Español (España))", 0.90),
        ("Eddy (Español (España))", 0.90),
        ("Grandpa (Español (España))", 0.93),
        ("Mónica (Español (España))", 0.85),
        ("Mónica", 0.85),
        ("Paulina", 0.85),
    )),
    ("fr", "fr", 158, (
        ("Thomas (Francés (Francia))", 0.90),
        ("Thomas", 0.90),
        ("Jacques", 0.90),
        ("Grandpa (Francés (Francia))", 0.93),
    )),
)

args = [a for a in sys.argv[1:] if not a.startswith("--")]
FILTER = args[0].lower() if args else ""
UPDATE_DURATIONS = "--update-durations" in sys.argv
SAMPLE_RATE = 16000


def load_json(name):
    with open(os.path.join(DATA, name), "r", encoding="utf-8") as fh:
        return json.load(fh)


def all_shots(catalog):
    for campaign in catalog.get("campaigns", []):
        for shot in campaign.get("shots", []):
            yield shot
    for mission in catalog.get("missions", []):
        for shot in mission.get("shots", []):
            yield shot
    skirmish = catalog.get("skirmish")
    if skirmish:
        for shot in skirmish.get("shots", []):
            yield shot


def parse_wav(path):
    with wave.open(path, "rb") as wav:
        if wav.getnchannels() != 1 or wav.getsampwidth() != 2:
            raise RuntimeError("Expected 16-bit mono WAV: " + path)
        rate = wav.getframerate()
        raw = wav.readframes(wav.getnframes())
    samples = []
    for i in range(0, len(raw), 2):
        value = raw[i] | (raw[i + 1] << 8)
        if value >= 0x8000:
            value -= 0x10000
        samples.append(value)
    return rate, samples


def write_wav(path, rate, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(rate)
        raw = bytearray()
        for s in samples:
            s = max(-32767, min(32767, int(round(s))))
            raw.append(s & 0xFF)
            raw.append((s >> 8) & 0xFF)
        wav.writeframes(bytes(raw))


def available_voices():
    if not shutil.which("say"):
        raise RuntimeError("macOS `say` is required to regenerate cinematic voice clips.")
    listed = subprocess.run(["say", "-v", "?"], stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    names = set()
    for line in listed.stdout.splitlines():
        match = re.search(r"\s+[a-z]{2}_[A-Z]{2}\s+#", line)
        if match:
            names.add(line[:match.start()].strip())
    return names


def resolve_voice(language, candidates, installed):
    for name, pitch in candidates:
        if name in installed:
            return name, pitch
    # Short aliases such as "Daniel" or "Thomas" are accepted by `say -v` even when the
    # locale-qualified display name is missing from the listing.
    for name, pitch in candidates:
        if "(" not in name:
            probe = subprocess.run(["say", "-v", name, "-o", os.devnull, "ok"],
                                   stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            if probe.returncode == 0:
                return name, pitch
    raise RuntimeError("No narration voice available for %s." % language)


def dramatic_text(text):
    """Adds film-trailer breathing room after sentence and clause punctuation."""
    text = text.replace("\u2026", "...")
    text = re.sub(r"([.!?])\s+", lambda m: m.group(1) + " [[slnc 280]] ", text)
    text = re.sub(r"([;:])\s+", lambda m: m.group(1) + " [[slnc 130]] ", text)
    return text


def trim_silence(samples, rate=16000, threshold=0.008, margin_seconds=0.09):
    start = 0
    while start < len(samples) and abs(samples[start]) < threshold:
        start += 1
    end = len(samples) - 1
    while end > start and abs(samples[end]) < threshold:
        end -= 1
    margin = int(margin_seconds * rate)
    start = max(0, start - margin)
    end = min(len(samples) - 1, end + margin)
    if end <= start:
        return list(samples)
    return list(samples[start:end + 1])


def resample_pitch(samples, factor):
    """Resamples by lowering playback speed/pitch while preserving harmonics (movie-trailer gravitas)."""
    if len(samples) < 2 or abs(factor - 1.0) < 1e-4:
        return list(samples)
    out_length = max(1, int(round(len(samples) / factor)))
    last = len(samples) - 1
    out = [0.0] * out_length
    pos = 0.0
    for i in range(out_length):
        idx = int(pos)
        if idx > last:
            idx = last
        frac = pos - idx
        nxt = idx + 1 if idx < last else idx
        out[i] = samples[idx] + (samples[nxt] - samples[idx]) * frac
        pos += factor
    return out


def biquad(samples, b0, b1, b2, a1, a2):
    x1 = x2 = y1 = y2 = 0.0
    out = [0.0] * len(samples)
    for i, x in enumerate(samples):
        y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1 = x1, x
        y2, y1 = y1, y
        out[i] = y
    return out


def highpass(samples, rate, freq, q=0.707):
    w0 = 2.0 * math.pi * freq / rate
    cosw = math.cos(w0)
    alpha = math.sin(w0) / (2.0 * q)
    a0 = 1.0 + alpha
    return biquad(samples, ((1.0 + cosw) * 0.5) / a0, (-(1.0 + cosw)) / a0, ((1.0 + cosw) * 0.5) / a0,
                  (-2.0 * cosw) / a0, (1.0 - alpha) / a0)


def low_shelf(samples, rate, freq, gain_db, slope=0.85):
    amp = 10.0 ** (gain_db / 40.0)
    w0 = 2.0 * math.pi * freq / rate
    cosw, sinw = math.cos(w0), math.sin(w0)
    alpha = sinw / 2.0 * math.sqrt((amp + 1.0 / amp) * (1.0 / slope - 1.0) + 2.0)
    root = 2.0 * math.sqrt(amp) * alpha
    a0 = (amp + 1.0) + (amp - 1.0) * cosw + root
    b0 = amp * ((amp + 1.0) - (amp - 1.0) * cosw + root)
    b1 = 2.0 * amp * ((amp - 1.0) - (amp + 1.0) * cosw)
    b2 = amp * ((amp + 1.0) - (amp - 1.0) * cosw - root)
    a1 = -2.0 * ((amp - 1.0) + (amp + 1.0) * cosw)
    a2 = (amp + 1.0) + (amp - 1.0) * cosw - root
    return biquad(samples, b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0)


def peaking_eq(samples, rate, freq, gain_db, q=1.0):
    amp = 10.0 ** (gain_db / 40.0)
    w0 = 2.0 * math.pi * freq / rate
    cosw, sinw = math.cos(w0), math.sin(w0)
    alpha = sinw / (2.0 * q)
    a0 = 1.0 + alpha / amp
    return biquad(samples,
                  (1.0 + alpha * amp) / a0, (-2.0 * cosw) / a0, (1.0 - alpha * amp) / a0,
                  (-2.0 * cosw) / a0, (1.0 - alpha / amp) / a0)


def compress_voice(samples, rate, threshold=0.14, ratio=2.6, attack_ms=12.0, release_ms=180.0, makeup=1.45):
    attack = math.exp(-1.0 / (rate * attack_ms / 1000.0))
    release = math.exp(-1.0 / (rate * release_ms / 1000.0))
    envelope = 0.0
    out = [0.0] * len(samples)
    for i, sample in enumerate(samples):
        level = abs(sample)
        if level > envelope:
            envelope = attack * envelope + (1.0 - attack) * level
        else:
            envelope = release * envelope + (1.0 - release) * level
        gain = 1.0 if envelope <= threshold or envelope <= 1e-9 else (threshold + (envelope - threshold) / ratio) / envelope
        out[i] = sample * gain * makeup
    return out


def hall_reverb(samples, rate, mix=0.13, tail_seconds=0.32):
    """Lightweight three-line damped feedback hall for cinematic space."""
    delays = (int(rate * 0.049), int(rate * 0.077), int(rate * 0.121))
    tails = [[0.0] * d for d in delays]
    positions = [0, 0, 0]
    damped = [0.0, 0.0, 0.0]
    weights = (0.52, 0.31, 0.17)
    feedback = (0.29, 0.25, 0.21)
    tail = int(rate * tail_seconds)
    out = [0.0] * (len(samples) + tail)
    for n in range(len(out)):
        x = samples[n] if n < len(samples) else 0.0
        wet = 0.0
        for k in range(3):
            line = tails[k]
            pos = positions[k]
            tap = line[pos]
            damped[k] = 0.72 * tap + 0.28 * damped[k]
            line[pos] = x + damped[k] * feedback[k]
            positions[k] = pos + 1 if pos + 1 < delays[k] else 0
            wet += tap * weights[k]
        out[n] = x + wet * mix
    return out


def master_voice(samples, rate, pitch_factor):
    # Resample down for a deeper, slower narrator; EQ warm chest, tame sibilance, add hall.
    samples = resample_pitch(samples, pitch_factor)
    samples = highpass(samples, rate, 68.0)
    samples = low_shelf(samples, rate, 165.0, 3.6)
    samples = peaking_eq(samples, rate, 330.0, 1.4, 0.9)
    samples = peaking_eq(samples, rate, 3100.0, -2.0, 1.15)
    samples = peaking_eq(samples, rate, 6200.0, 1.2, 1.0)
    samples = compress_voice(samples, rate)
    samples = hall_reverb(samples, rate)
    peak = max(abs(s) for s in samples) or 1.0
    scale = 0.9 / peak
    samples = [max(-1.0, min(1.0, s * scale)) for s in samples]
    # Soft saturation rounds harsh digital peaks without audible clipping.
    drive = 1.12
    norm = math.tanh(drive)
    samples = [math.tanh(s * drive) / norm for s in samples]
    fade_in = int(0.025 * rate)
    fade_out = int(0.09 * rate)
    count = len(samples)
    for i in range(min(fade_in, count)):
        samples[i] *= i / max(1, fade_in)
    for i in range(min(fade_out, count)):
        samples[count - 1 - i] *= i / max(1, fade_out)
    return samples


def normalise_and_trim(path, pitch_factor=0.9):
    rate, raw = parse_wav(path)
    if rate != SAMPLE_RATE:
        raise RuntimeError("Unexpected TTS sample rate %d in %s" % (rate, path))
    if not raw:
        raise RuntimeError("Empty TTS clip: " + path)
    samples = [v / 32768.0 for v in raw]
    samples = trim_silence(samples, rate)
    samples = master_voice(samples, rate, pitch_factor)
    peak = max(abs(s) for s in samples) or 1.0
    pcm = [int(round(s / peak * 0.94 * 32767.0)) for s in samples]
    write_wav(path, rate, pcm)
    return len(samples) / float(rate)


def synthesize(text, language, voice, rate, pitch_factor, output_path):
    if not shutil.which("say"):
        raise RuntimeError("macOS `say` is required to regenerate cinematic voice clips.")
    spoken = dramatic_text(text)
    result = subprocess.run(
        ["say", "-v", voice, "-r", str(rate), "--file-format=WAVE",
         "--data-format=LEI16@%d" % SAMPLE_RATE, "-o", output_path, spoken],
        stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    if result.returncode != 0 or not os.path.exists(output_path):
        raise RuntimeError("say failed for %s: %s" % (language, result.stderr.strip()))
    return normalise_and_trim(output_path, pitch_factor)


def main():
    catalog = load_json("cinematics.json")
    strings = {lang: load_json("strings-%s.json" % lang) for lang, _, _, _ in LANGUAGES}
    installed = available_voices()
    voices = {}
    for lang, locale, rate, candidates in LANGUAGES:
        voice, pitch = resolve_voice(lang, candidates, installed)
        voices[lang] = (voice, rate, pitch)
        print("voice %s: %s (rate %d, pitch x%.2f)" % (lang, voice, rate, pitch))
    os.makedirs(OUT_DIR, exist_ok=True)
    generated = 0
    durations = {}
    for shot in all_shots(catalog):
        shot_id = shot["id"]
        text_key = shot["text"]
        if FILTER and FILTER not in shot_id.lower():
            continue
        max_duration = 0.0
        for lang, locale, rate, candidates in LANGUAGES:
            text = strings[lang].get(text_key)
            if not text:
                raise RuntimeError("Missing translation %s for %s" % (text_key, lang))
            voice, voice_rate, pitch = voices[lang]
            output_path = os.path.join(OUT_DIR, "cine_%s_%s.wav" % (shot_id, lang))
            duration = synthesize(text, lang, voice, voice_rate, pitch, output_path)
            max_duration = max(max_duration, duration)
            generated += 1
            print("  %-26s %s %6.2fs" % (shot_id, lang, duration))
        durations[shot_id] = max_duration
    if UPDATE_DURATIONS:
        for shot in all_shots(catalog):
            if shot["id"] in durations:
                shot["duration"] = round(max(5.0, math.ceil((durations[shot["id"]] + 0.9) * 10.0) / 10.0), 1)
        with open(os.path.join(DATA, "cinematics.json"), "w", encoding="utf-8") as fh:
            json.dump(catalog, fh, ensure_ascii=False, indent=2)
            fh.write("\n")
        print("updated cinematic durations")
    print("Done: %d cinematic voice clips." % generated)


if __name__ == "__main__":
    main()
