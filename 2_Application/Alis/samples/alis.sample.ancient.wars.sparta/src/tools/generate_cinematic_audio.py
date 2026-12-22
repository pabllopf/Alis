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
import shutil
import subprocess
import sys
import tempfile
import wave

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DATA = os.path.join(ROOT, "Assets", "Data")
OUT_DIR = os.path.join(ROOT, "Assets", "Audio", "Voice", "Cinematics")

LANGUAGES = (
    ("en", "Daniel", 172),
    ("es", "Mónica", 174),
    ("fr", "Thomas", 170),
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


def normalise_and_trim(path):
    rate, samples = parse_wav(path)
    if rate != SAMPLE_RATE:
        raise RuntimeError("Unexpected TTS sample rate %d in %s" % (rate, path))
    if not samples:
        raise RuntimeError("Empty TTS clip: " + path)
    # Trim silence while keeping short natural breath margins.
    threshold = 260
    start = 0
    while start < len(samples) and abs(samples[start]) < threshold:
        start += 1
    end = len(samples) - 1
    while end > start and abs(samples[end]) < threshold:
        end -= 1
    margin = int(0.08 * rate)
    start = max(0, start - margin)
    end = min(len(samples) - 1, end + margin)
    samples = samples[start:end + 1]
    # Short fades and peak normalisation to a consistent narration level.
    fade = int(0.015 * rate)
    peak = max(abs(s) for s in samples) or 1
    gain = (0.86 * 32767.0) / peak
    count = len(samples)
    for i, s in enumerate(samples):
        v = s * gain
        if i < fade:
            v *= i / max(1, fade)
        if i >= count - fade:
            v *= (count - 1 - i) / max(1, fade)
        samples[i] = v
    write_wav(path, rate, samples)
    return count / float(rate)


def synthesize(text, language, voice, rate, output_path):
    if not shutil.which("say"):
        raise RuntimeError("macOS `say` is required to regenerate cinematic voice clips.")
    # stderr is captured so missing voices or failed synthesis fail loudly.
    result = subprocess.run(
        ["say", "-v", voice, "-r", str(rate), "--file-format=WAVE",
         "--data-format=LEI16@%d" % SAMPLE_RATE, "-o", output_path, text],
        stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    if result.returncode != 0 or not os.path.exists(output_path):
        raise RuntimeError("say failed for %s: %s" % (language, result.stderr.strip()))
    return normalise_and_trim(output_path)


def main():
    catalog = load_json("cinematics.json")
    strings = {lang: load_json("strings-%s.json" % lang) for lang, _, _ in LANGUAGES}
    os.makedirs(OUT_DIR, exist_ok=True)
    generated = 0
    durations = {}
    for shot in all_shots(catalog):
        shot_id = shot["id"]
        text_key = shot["text"]
        if FILTER and FILTER not in shot_id.lower():
            continue
        max_duration = 0.0
        for lang, voice, rate in LANGUAGES:
            text = strings[lang].get(text_key)
            if not text:
                raise RuntimeError("Missing translation %s for %s" % (text_key, lang))
            output_path = os.path.join(OUT_DIR, "cine_%s_%s.wav" % (shot_id, lang))
            duration = synthesize(text, lang, voice, rate, output_path)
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
