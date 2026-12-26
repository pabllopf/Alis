#!/usr/bin/env python3
"""Generates localized cinematic voice-over WAV clips with neural voices.

Each shot in `Assets/Data/cinematics.json` references a localization key. The script resolves
the English, Spanish and French strings and synthesises one narration clip per language under
`Assets/Audio/Voice/Cinematics/` as 16-bit mono PCM WAV (24 kHz).

Voices come from Microsoft Edge's neural TTS service through the `edge-tts` package
(`pip install edge-tts`), decoded and normalised with `ffmpeg` and the standard `wave` module.
Unlike macOS `say`, these voices are transformer neural voices: they keep natural prosody,
pronunciation and formants, and slow down/pitch down without resampling artefacts. Requests
need network access while regenerating assets; the committed WAV files are offline at runtime.

Usage (from the repository root):
    python3 docs/scripts/macos/generate_cinematic_audio.py [--update-durations] [--out-dir DIR] [substring-filter]
"""
import argparse
import asyncio
import json
import math
import os
import shutil
import subprocess
import sys
import tempfile
import time
import wave

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
DATA = os.path.join(ROOT, "Assets", "Data")
OUT_DIR = os.path.join(ROOT, "Assets", "Audio", "Voice", "Cinematics")
SAMPLE_RATE = 24000
TARGET_PEAK = 0.91

# Per-language neural voices and per-speaker delivery. English has a full cast; Spanish and
# French expose a single masculine Spain/France voice in the neural catalogue, so their
# characters share the voice with subtle pitch/pace direction instead of robotic formant shifts.
LANGUAGE_VOICES = {
    "en": {
        "narrator": "en-US-ChristopherNeural",
        "leonidas": "en-US-GuyNeural",
        "xerxes": "en-US-AndrewNeural",
        "inaros": "en-US-EricNeural",
    },
    "es": {
        "narrator": "es-ES-AlvaroNeural",
        "leonidas": "es-ES-AlvaroNeural",
        "xerxes": "es-ES-AlvaroNeural",
        "inaros": "es-ES-AlvaroNeural",
    },
    "fr": {
        "narrator": "fr-FR-YvesNeural",
        "leonidas": "fr-FR-YvesNeural",
        "xerxes": "fr-FR-YvesNeural",
        "inaros": "fr-FR-YvesNeural",
    },
}
LANGUAGES = ("en", "es", "fr")
SPEAKER_DELIVERY = {
    "narrator": ("-8%", "-3Hz"),
    "leonidas": ("-6%", "-5Hz"),
    "xerxes": ("-9%", "-5Hz"),
    "inaros": ("-7%", "-2Hz"),
}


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


def speaker_key(speaker):
    if not speaker:
        return "narrator"
    key = speaker.rsplit(".", 1)[-1].strip().lower()
    return key if key in SPEAKER_DELIVERY else "narrator"


def voice_for(language, speaker):
    voices = LANGUAGE_VOICES[language]
    return voices.get(speaker_key(speaker), voices["narrator"])


def delivery_for(speaker):
    return SPEAKER_DELIVERY[speaker_key(speaker)]


def is_neural_wav(path):
    try:
        with wave.open(path, "rb") as wav:
            return (wav.getnchannels() == 1 and wav.getsampwidth() == 2
                    and wav.getframerate() == SAMPLE_RATE and wav.getnframes() > 0)
    except (OSError, EOFError, wave.Error):
        return False


def wave_duration(path):
    with wave.open(path, "rb") as wav:
        return wav.getnframes() / float(wav.getframerate())


def read_wav(path):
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
        samples.append(value / 32768.0)
    return rate, samples


def write_wav(path, rate, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(rate)
        raw = bytearray()
        for sample in samples:
            value = max(-32767, min(32767, int(round(sample * 32767.0))))
            raw.append(value & 0xFF)
            raw.append((value >> 8) & 0xFF)
        wav.writeframes(bytes(raw))


def trim_silence(samples, rate=SAMPLE_RATE, threshold=0.006, start_margin=0.08, end_margin=0.12):
    start = 0
    while start < len(samples) and abs(samples[start]) < threshold:
        start += 1
    end = len(samples) - 1
    while end > start and abs(samples[end]) < threshold:
        end -= 1
    if end <= start:
        raise RuntimeError("Neural TTS returned an empty or silent clip.")
    start = max(0, start - int(start_margin * rate))
    end = min(len(samples), end + 1 + int(end_margin * rate))
    return samples[start:end]


def master_voice(samples, rate):
    """Keeps the neural voice untouched apart from DC removal, fades and consistent peak level."""
    samples = list(samples)
    mean = sum(samples) / max(1, len(samples))
    samples = [s - mean for s in samples]
    fade_in = min(len(samples), int(0.025 * rate))
    fade_out = min(len(samples), int(0.09 * rate))
    for i in range(fade_in):
        samples[i] *= i / max(1, fade_in)
    for i in range(fade_out):
        samples[len(samples) - 1 - i] *= i / max(1, fade_out)
    peak = max(abs(s) for s in samples) or 1.0
    scale = TARGET_PEAK / peak
    return [max(-1.0, min(1.0, s * scale)) for s in samples]


async def _synthesize_edge(text, voice, rate, pitch, mp3_path):
    import edge_tts

    communicate = edge_tts.Communicate(
        text,
        voice,
        rate=rate,
        pitch=pitch,
        connect_timeout=20,
        receive_timeout=120,
        max_retries=4,
        retry_delay=2.0,
    )
    await communicate.save(mp3_path)


def synthesize(text, language, speaker, output_path):
    try:
        import edge_tts  # noqa: F401
    except ImportError as exc:
        raise RuntimeError("Install `edge-tts` to regenerate neural narration: pip install edge-tts") from exc
    if not shutil.which("ffmpeg"):
        raise RuntimeError("`ffmpeg` is required to decode the neural TTS stream.")
    voice = voice_for(language, speaker)
    rate, pitch = delivery_for(speaker)
    with tempfile.TemporaryDirectory(prefix="alis_voice_") as tmp:
        mp3_path = os.path.join(tmp, "voice.mp3")
        raw_wav = os.path.join(tmp, "voice.wav")
        last_error = None
        for attempt in range(4):
            try:
                if os.path.exists(mp3_path):
                    os.remove(mp3_path)
                asyncio.run(_synthesize_edge(text.replace("\u2026", "..."), voice, rate, pitch, mp3_path))
                if not os.path.exists(mp3_path) or os.path.getsize(mp3_path) < 1000:
                    raise RuntimeError("edge-tts returned an empty stream for %s (%s)" % (language, voice))
                last_error = None
                break
            except Exception as exc:  # transient service disconnects and throttling
                last_error = exc
                if attempt == 3:
                    break
                time.sleep(2.0 * (attempt + 1))
        if last_error is not None:
            raise last_error
        subprocess.run(
            ["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", mp3_path,
             "-ac", "1", "-ar", str(SAMPLE_RATE), "-c:a", "pcm_s16le", raw_wav],
            check=True,
        )
        rate_hz, raw = read_wav(raw_wav)
        if rate_hz != SAMPLE_RATE or not raw:
            raise RuntimeError("Unexpected decoded sample rate %d." % rate_hz)
        samples = trim_silence(raw, rate_hz)
        samples = master_voice(samples, rate_hz)
        tmp_out = output_path + ".tmp.wav"
        write_wav(tmp_out, rate_hz, samples)
        os.replace(tmp_out, output_path)
        return len(samples) / float(rate_hz)


def main():
    parser = argparse.ArgumentParser(description="Regenerate neural cinematic voice clips.")
    parser.add_argument("filter", nargs="?", default="", help="optional shot id substring filter")
    parser.add_argument("--update-durations", action="store_true", help="update cinematics.json shot durations")
    parser.add_argument("--out-dir", default=OUT_DIR, help="output directory for generated WAV files")
    parser.add_argument("--resume", action="store_true", help="skip clips that already have the 24 kHz neural format")
    options = parser.parse_args()
    substring = options.filter.lower()
    out_dir = os.path.abspath(options.out_dir)

    catalog = load_json("cinematics.json")
    strings = {lang: load_json("strings-%s.json" % lang) for lang in LANGUAGES}
    os.makedirs(out_dir, exist_ok=True)
    generated = 0
    durations = {}
    for shot in all_shots(catalog):
        shot_id = shot["id"]
        text_key = shot["text"]
        if substring and substring not in shot_id.lower():
            continue
        speaker = shot.get("speaker", "dialogue.speaker.narrator")
        max_duration = 0.0
        for lang in LANGUAGES:
            text = strings[lang].get(text_key)
            if not text:
                raise RuntimeError("Missing translation %s for %s" % (text_key, lang))
            output_path = os.path.join(out_dir, "cine_%s_%s.wav" % (shot_id, lang))
            if options.resume and is_neural_wav(output_path):
                duration = wave_duration(output_path)
                max_duration = max(max_duration, duration)
                print("  %-26s %s %s %6.2fs (kept)" % (shot_id, lang, voice_for(lang, speaker), duration), flush=True)
                continue
            duration = synthesize(text, lang, speaker, output_path)
            max_duration = max(max_duration, duration)
            generated += 1
            print("  %-26s %s %s %6.2fs" % (shot_id, lang, voice_for(lang, speaker), duration), flush=True)
            time.sleep(0.25)
        durations[shot_id] = max_duration
    if options.update_durations:
        for shot in all_shots(catalog):
            if shot["id"] in durations:
                shot["duration"] = round(max(5.0, math.ceil((durations[shot["id"]] + 0.9) * 10.0) / 10.0), 1)
        with open(os.path.join(DATA, "cinematics.json"), "w", encoding="utf-8") as fh:
            json.dump(catalog, fh, ensure_ascii=False, indent=2)
            fh.write("\n")
        print("updated cinematic durations")
    print("Done: %d neural cinematic voice clips." % generated)


if __name__ == "__main__":
    main()
