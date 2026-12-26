#!/usr/bin/env python3
"""Captures official marketing footage and renders the localized launch trailers.

Pipeline:
  1. Capture deterministic 2560x1440 raw gameplay scenes through a FIFO into intermediate 1080p clips
     (ALIS_RTS_TRAILER_SCENE + ALIS_RTS_CAPTURE game automation).
  2. Synthesize the exclusive epic trailer score with docs/scripts/macos/generate_trailer_music.py.
  3. Render localized typography cards/overlays with docs/scripts/macos/render_trailer_overlays.swift.
  4. Edit six localized trailers (EN/ES x 15/30/60 s) with ffmpeg into docs/videos/.

Usage:
  python3 docs/scripts/macos/generate_trailers.py               # full pipeline (reuses existing clips/music if present)
  python3 docs/scripts/macos/generate_trailers.py --reuse       # only re-edit trailers from cached clips/music
  python3 docs/scripts/macos/generate_trailers.py --capture ui  # recapture selected scenes
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import wave
from pathlib import Path

TOOLS = Path(__file__).resolve().parent
REPO_ROOT = TOOLS.parents[2]
SAMPLE_ROOT = REPO_ROOT / "2_Application" / "Alis" / "samples" / "alis.sample.ancient.wars.sparta"
ROOT = SAMPLE_ROOT / "src"
WORK = Path(os.environ.get("ALIS_TRAILER_WORK") or Path(tempfile.gettempdir()) / "alis-trailer-work")
CLIPS = WORK / "clips"
OVERLAYS = WORK / "overlays"
DOCS_VIDEOS = ROOT / "docs" / "videos"
AUDIO_DIR = DOCS_VIDEOS / "audio"
DLL = ROOT / "bin" / "Debug" / "lib" / "net8.0" / "Alis.Sample.Ancient.Wars.Sparta.dll"
PROFILE_DIR = Path.home() / "Library" / "Application Support" / "AlisSample" / "AncientWarsSparta"

SCENES = [
    ("ui", 720),
    ("city_sparta", 260),
    ("city_persia", 260),
    ("city_egypt", 260),
    ("units_land", 250),
    ("units_naval", 180),
    ("battle_land", 540),
    ("battle_naval", 420),
]

RAW_W, RAW_H, FPS = 2560, 1440, 30


def run(cmd, **kwargs):
    print("+", " ".join(str(c) for c in cmd[:8]), "..." if len(cmd) > 8 else "")
    return subprocess.run(cmd, check=True, **kwargs)


def backup_profiles():
    WORK.mkdir(parents=True, exist_ok=True)
    for name in ("profile.json", "profiles/profile_player_2.json", "profiles/profile_player.json"):
        src = PROFILE_DIR / name
        if src.exists():
            dst = WORK / ("bak_" + name.replace("/", "_"))
            if not dst.exists():
                shutil.copy2(src, dst)


def restore_profiles():
    for name in ("profile.json", "profiles/profile_player_2.json", "profiles/profile_player.json"):
        bak = WORK / ("bak_" + name.replace("/", "_"))
        if bak.exists():
            dst = PROFILE_DIR / name
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(bak, dst)


def capture_scene(scene, frames, force=False):
    CLIPS.mkdir(parents=True, exist_ok=True)
    out = CLIPS / f"{scene}.mp4"
    if out.exists() and out.stat().st_size > 10000 and not force:
        print(f"  reuse clip {scene} ({frames} frames)")
        return out
    fifo = WORK / f"{scene}.fifo"
    if fifo.exists():
        fifo.unlink()
    os.mkfifo(fifo)
    tmp = CLIPS / f"{scene}.tmp.mp4"
    if tmp.exists():
        tmp.unlink()
    enc = subprocess.Popen([
        "ffmpeg", "-y", "-hide_banner", "-loglevel", "error",
        "-f", "rawvideo", "-pixel_format", "rgba", "-video_size", f"{RAW_W}x{RAW_H}",
        "-framerate", str(FPS), "-i", str(fifo),
        "-vf", f"vflip,scale=1920:1080:flags=fast_bilinear",
        "-c:v", "libx264", "-preset", "ultrafast", "-crf", "13", "-pix_fmt", "yuv420p",
        "-an", str(tmp),
    ])
    env = os.environ.copy()
    env.update({
        "ALIS_RTS_CAPTURE": "1",
        "ALIS_RTS_NO_AUDIO": "1",
        "ALIS_RTS_LANG": "en",
        "ALIS_RTS_TRAILER_SCENE": scene,
        "ALIS_RTS_RECORD": str(fifo),
        "ALIS_RTS_RECORD_FRAMES": str(frames),
    })
    started = time.time()
    with open(WORK / f"capture_{scene}.log", "wb") as log:
        game = subprocess.Popen(["dotnet", str(DLL)], cwd=str(ROOT), env=env, stdout=log, stderr=log)
        try:
            code = game.wait(timeout=240)
        except subprocess.TimeoutExpired:
            game.kill()
            code = game.wait()
    if fifo.exists():
        fifo.unlink()
    try:
        enc_code = enc.wait(timeout=120)
    except subprocess.TimeoutExpired:
        enc.kill()
        enc_code = enc.wait()
    elapsed = time.time() - started
    if code != 0 or enc_code != 0 or not tmp.exists():
        raise RuntimeError(f"capture failed scene={scene} game={code} ffmpeg={enc_code} log={WORK / ('capture_' + scene + '.log')}")
    out = tmp.replace(out)
    print(f"  captured {scene:12s} {frames:4d}f  {elapsed:5.1f}s  {out.stat().st_size / 1e6:5.1f} MB")
    return out


def capture_all(force_scenes=None):
    backup_profiles()
    force = force_scenes is not None and len(force_scenes) > 0
    try:
        for scene, frames in SCENES:
            capture_scene(scene, frames, force=(force_scenes == ["all"]) or (force_scenes is not None and scene in force_scenes))
    finally:
        restore_profiles()


def ensure_overlays():
    OVERLAYS.mkdir(parents=True, exist_ok=True)
    stamp = OVERLAYS / ".rendered"
    swift_src = TOOLS / "render_trailer_overlays.swift"
    if stamp.exists() and stamp.stat().st_mtime >= swift_src.stat().st_mtime:
        return
    run(["swift", str(swift_src), str(OVERLAYS), str(ROOT / "Assets" / "Sprites" / "UI")], cwd=str(ROOT))
    stamp.write_text("ok")


def ensure_music():
    AUDIO_DIR.mkdir(parents=True, exist_ok=True)
    need = [d for d in (15, 30, 60) if not (AUDIO_DIR / f"trailer_epic_{d}s.wav").exists()]
    if need:
        run(["python3", str(TOOLS / "generate_trailer_music.py")] + [str(d) for d in need], cwd=str(ROOT))


# ---------------------------------------------------------------------------
# Trailer edit plans (all source cuts make straight cuts or short dissolves)
# ---------------------------------------------------------------------------
# Each shot is (clip, start_seconds, duration_seconds). Clip times reference the source captures.
SHOTS = {
    "ui_menu": ("ui", 0.0, 2.2),
    "ui_faction_sparta": ("ui", 2.3, 1.6),
    "ui_faction_persia": ("ui", 3.4, 1.3),
    "ui_faction_egypt": ("ui", 4.7, 1.3),
    "ui_campaign_sparta": ("ui", 6.7, 2.0),
    "ui_campaign_persia": ("ui", 8.0, 1.6),
    "ui_campaign_egypt": ("ui", 9.3, 1.6),
    "ui_campaign_coast": ("ui", 10.7, 1.0),
    "ui_lang_es": ("ui", 12.0, 1.8),
    "ui_lang_fr": ("ui", 14.0, 1.8),
    "ui_lang_en": ("ui", 16.0, 1.6),
    "ui_lobby_enter": ("ui", 17.4, 1.7),
    "ui_lobby_host": ("ui", 19.1, 1.4),
    "ui_lobby_4p": ("ui", 21.7, 2.3),
    "city_sparta_close": ("city_sparta", 0.0, 3.0),
    "city_sparta_wide": ("city_sparta", 5.2, 3.4),
    "city_persia_close": ("city_persia", 0.0, 2.5),
    "city_persia_wide": ("city_persia", 5.0, 3.5),
    "city_egypt_close": ("city_egypt", 0.0, 2.5),
    "city_egypt_wide": ("city_egypt", 5.0, 3.5),
    "units_land_a": ("units_land", 0.0, 4.2),
    "units_land_b": ("units_land", 3.6, 4.2),
    "units_naval_a": ("units_naval", 0.0, 3.4),
    "units_naval_b": ("units_naval", 2.4, 3.4),
    "battle_land_hud": ("battle_land", 0.0, 3.0),
    "battle_land_charge": ("battle_land", 2.8, 5.0),
    "battle_land_clash": ("battle_land", 6.0, 5.2),
    "battle_land_wide": ("battle_land", 12.5, 5.2),
    "battle_naval_open": ("battle_naval", 0.0, 4.4),
    "battle_naval_clash": ("battle_naval", 3.5, 5.0),
    "battle_naval_wide": ("battle_naval", 7.4, 5.6),
}


def shot_source_time(name):
    clip, start, dur = SHOTS[name]
    return CLIPS / f"{clip}.mp4", start, dur


def encode_trailer(lang, seconds, shot_list, music_offset=0.0):
    """Renders one localized marketing trailer from a list of (shot_name, caption_key or None)."""
    overlays = OVERLAYS
    title_seconds = min(2.8, 2.3 if seconds <= 15 else 2.6 if seconds <= 30 else 3.4)
    end_seconds = min(3.0, 2.2 if seconds <= 15 else 2.6 if seconds <= 30 else 3.4)
    body_total = seconds - title_seconds - end_seconds
    # Normalize (optional) explicit shot durations to fill the body exactly.
    raw_total = sum((entry[2] if len(entry) > 2 else SHOTS[entry[0]][2]) for entry in shot_list)
    scale = body_total / raw_total
    # Build ffmpeg input list: title image loop, body clips (from source clips with trim), end image loop, overlays/music.
    inputs = []
    filters = []
    # 0: title image (loop)
    inputs += ["-loop", "1", "-framerate", str(FPS), "-t", f"{title_seconds:.3f}", "-i", str(overlays / f"title_{lang}.png")]
    filters.append(f"[0:v]format=rgba,fade=t=in:st=0:d=0.35:alpha=1,fade=t=out:st={max(0, title_seconds - 0.4):.3f}:d=0.4:alpha=1,scale=1920:1080,setsar=1,format=yuv420p[v0]")
    idx = 1
    concat_parts = ["[v0]"]
    for si, entry in enumerate(shot_list):
        sname, caption = entry[0], entry[1]
        clip, start, base_dur = SHOTS[sname]
        dur = (entry[2] if len(entry) > 2 else base_dur) * scale
        src = CLIPS / f"{clip}.mp4"
        inputs += ["-ss", f"{start:.3f}", "-t", f"{dur:.3f}", "-i", str(src)]
        # scale/crop safety + labels
        filters.append(f"[{idx}:v]fps={FPS},scale=1920:1080:flags=lanczos,setsar=1,trim=duration={dur:.3f},setpts=PTS-STARTPTS,format=yuv420p[b{si}]")
        concat_parts.append(f"[b{si}]")
        idx += 1
    body_label = f"[body]"
    filters.append("".join(concat_parts) + f"concat=n={len(shot_list) + 1}:v=1:a=0{body_label}")
    # End card loop
    inputs += ["-loop", "1", "-framerate", str(FPS), "-t", f"{end_seconds:.3f}", "-i", str(overlays / f"end_{lang}.png")]
    filters.append(f"[{idx}:v]format=rgba,fade=t=in:st=0:d=0.45:alpha=1,fade=t=out:st={max(0, end_seconds - 0.35):.3f}:d=0.35:alpha=1,scale=1920:1080,setsar=1,format=yuv420p,trim=duration={end_seconds:.3f},setpts=PTS-STARTPTS[vend]")
    idx += 1
    # Final concat title + body + end
    filters.append(f"[body][vend]concat=n=2:v=1:a=0[vbase]")
    # Overlay watermark + letterbox + captions sequential
    current = "vbase"
    def add_overlay(path, start, dur, fade_in=0.35, fade_out=0.35):
        nonlocal idx, current, inputs
        inputs += ["-loop", "1", "-framerate", str(FPS), "-t", f"{dur:.3f}", "-i", str(path)]
        ov = idx
        idx += 1
        outlabel = f"ov{ov}"
        filters.append(f"[{ov}:v]format=rgba,setpts=PTS-STARTPTS+{start:.3f}/TB,fade=t=in:st={start:.3f}:d={fade_in}:alpha=1,fade=t=out:st={max(start, start + dur - fade_out):.3f}:d={fade_out}:alpha=1[ovl{ov}]")
        filters.append(f"[{current}][ovl{ov}]overlay=0:0:enable='between(t,{start:.3f},{start + dur:.3f})'[{outlabel}]")
        current = outlabel
    # letterbox bars
    add_overlay(overlays / "letterbox_top.png", 0.0, seconds, 0.05, 0.05)
    add_overlay(overlays / "letterbox_bottom.png", 0.0, seconds, 0.05, 0.05)
    add_overlay(overlays / f"watermark_{lang}.png", 0.0, seconds, 0.05, 0.05)
    # Caption overlays timed to each shot
    t = title_seconds
    for entry in shot_list:
        caption = entry[1]
        dur = (entry[2] if len(entry) > 2 else SHOTS[entry[0]][2]) * scale
        if caption:
            dur_cap = min(dur - 0.08, 3.6)
            if dur_cap > 0.55:
                add_overlay(overlays / f"feat_{lang}_{caption}.png", t + 0.1, dur_cap, 0.22, 0.22)
        t += dur
    filters.append(f"[{current}]trim=duration={seconds:.3f},fps={FPS},format=yuv420p[vout]")
    # Audio: theme starts at 0; fade out at end
    music = AUDIO_DIR / f"trailer_epic_{seconds}s.wav"
    a_idx = idx
    inputs += ["-ss", f"{music_offset:.3f}", "-t", f"{seconds:.3f}", "-i", str(music)]
    filters.append(f"[{a_idx}:a]volume=1.0,afade=t=in:st=0:d=0.15,afade=t=out:st={max(0, seconds - 0.9):.3f}:d=0.9[aout]")
    out_name = f"ancient_wars_sparta_trailer_{seconds}s_{lang}.mp4"
    out_path = DOCS_VIDEOS / out_name
    cmd = ["ffmpeg", "-y", "-hide_banner", "-loglevel", "error"] + inputs + [
        "-filter_complex", ";".join(filters),
        "-map", "[vout]", "-map", "[aout]",
        "-c:v", "libx264", "-preset", "medium", "-crf", "19", "-profile:v", "high", "-level", "4.1",
        "-pix_fmt", "yuv420p", "-r", str(FPS), "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2",
        "-movflags", "+faststart", "-shortest", str(out_path),
    ]
    print(f"Rendering {out_name} ({seconds}s, {lang})")
    subprocess.run(cmd, check=True)
    print(f"  -> {out_path} ({out_path.stat().st_size / 1e6:.1f} MB)")


def build_plans():
    # English series: cinematic reveal. Explicit timings (s) keep captions readable in cutdowns.
    en15 = [
        ("city_sparta_wide", "cities", 1.4), ("ui_faction_sparta", "factions", 1.3),
        ("ui_campaign_sparta", "campaigns", 1.2), ("units_land_a", "units", 1.4),
        ("battle_land_charge", "land", 1.3), ("battle_naval_clash", "naval", 1.3),
        ("ui_lang_es", "languages", 1.2), ("ui_lobby_4p", "multiplayer", 1.1),
    ]
    en30 = [
        ("ui_faction_sparta", "factions", 2.0), ("ui_campaign_sparta", "campaigns", 1.8),
        ("city_sparta_wide", "cities", 2.2), ("city_persia_wide", None, 1.4),
        ("city_egypt_wide", None, 1.4), ("units_land_a", "units", 2.0),
        ("units_naval_a", None, 1.6), ("battle_land_hud", "land", 2.0),
        ("battle_land_clash", "mechanics", 2.2), ("battle_naval_clash", "naval", 2.2),
        ("ui_lang_es", "languages", 1.4), ("ui_lang_fr", None, 1.2),
        ("ui_lobby_4p", "multiplayer", 1.8), ("battle_land_wide", None, 1.2),
    ]
    en60 = [
        ("city_sparta_close", "cities", 2.4), ("city_sparta_wide", None, 2.2),
        ("ui_faction_sparta", "factions", 2.0), ("ui_faction_persia", None, 1.2),
        ("ui_faction_egypt", None, 1.2), ("ui_campaign_sparta", "campaigns", 2.2),
        ("ui_campaign_persia", None, 1.2), ("ui_campaign_egypt", None, 1.2),
        ("city_persia_wide", None, 1.8), ("city_egypt_wide", None, 1.8),
        ("units_land_a", "units", 2.8), ("units_land_b", None, 2.2),
        ("units_naval_a", None, 2.2), ("battle_land_hud", "land", 2.4),
        ("battle_land_charge", None, 2.4), ("battle_land_clash", "mechanics", 2.8),
        ("battle_land_wide", None, 2.0), ("battle_naval_open", "naval", 2.4),
        ("battle_naval_clash", None, 2.6), ("battle_naval_wide", None, 2.0),
        ("ui_lang_es", "languages", 1.8), ("ui_lang_fr", None, 1.4),
        ("ui_lang_en", None, 1.2), ("ui_lobby_enter", None, 1.0),
        ("ui_lobby_4p", "multiplayer", 2.2),
    ]
    # Spanish series: feature-driven launch spot with a different opening and rhythm.
    es15 = [
        ("city_egypt_wide", "cities", 1.4), ("ui_faction_persia", "factions", 1.3),
        ("ui_campaign_egypt", "campaigns", 1.2), ("units_land_b", "units", 1.4),
        ("battle_naval_open", "naval", 1.3), ("battle_land_clash", "land", 1.3),
        ("ui_lang_fr", "languages", 1.2), ("ui_lobby_4p", "multiplayer", 1.1),
    ]
    es30 = [
        ("ui_faction_persia", "factions", 2.0), ("ui_campaign_persia", "campaigns", 1.8),
        ("city_persia_close", "cities", 1.6), ("city_persia_wide", None, 1.2),
        ("city_sparta_wide", None, 1.2), ("city_egypt_wide", None, 1.2),
        ("units_naval_a", None, 1.4), ("units_land_b", "units", 2.0),
        ("battle_land_charge", "land", 2.4), ("battle_land_clash", "mechanics", 2.0),
        ("battle_naval_clash", "naval", 2.2), ("ui_lang_es", "languages", 1.3),
        ("ui_lang_fr", None, 1.0), ("ui_lobby_4p", "multiplayer", 1.8),
        ("battle_land_wide", None, 1.3),
    ]
    es60 = [
        ("battle_land_hud", "land", 2.6), ("city_sparta_close", "cities", 2.4),
        ("city_sparta_wide", None, 2.0), ("city_persia_close", None, 1.8),
        ("city_persia_wide", None, 1.8), ("city_egypt_close", None, 1.8),
        ("city_egypt_wide", None, 1.8), ("ui_faction_sparta", "factions", 2.2),
        ("ui_faction_persia", None, 1.2), ("ui_faction_egypt", None, 1.2),
        ("ui_campaign_sparta", "campaigns", 2.2), ("ui_campaign_persia", None, 1.2),
        ("ui_campaign_egypt", None, 1.2), ("units_land_a", "units", 2.6),
        ("units_land_b", None, 2.0), ("units_naval_a", None, 2.0),
        ("battle_land_charge", "mechanics", 2.6), ("battle_land_clash", None, 2.4),
        ("battle_land_wide", None, 2.0), ("battle_naval_open", "naval", 2.4),
        ("battle_naval_clash", None, 2.4), ("battle_naval_wide", None, 1.8),
        ("ui_lang_es", "languages", 1.8), ("ui_lang_fr", None, 1.4),
        ("ui_lang_en", None, 1.2), ("ui_lobby_enter", None, 1.0),
        ("ui_lobby_4p", "multiplayer", 2.0), ("battle_land_wide", None, 1.6),
    ]
    return [
        ("en", 15, en15), ("es", 15, es15),
        ("en", 30, en30), ("es", 30, es30),
        ("en", 60, en60), ("es", 60, es60),
    ]


def main():
    args = sys.argv[1:]
    reuse = "--reuse" in args
    only_scenes = None
    if "--capture" in args:
        idx = args.index("--capture")
        only_scenes = args[idx + 1:] if idx + 1 < len(args) else ["all"]
    DOCS_VIDEOS.mkdir(parents=True, exist_ok=True)
    ensure_music()
    ensure_overlays()
    if only_scenes is not None:
        capture_all(only_scenes)
        return
    if not reuse:
        capture_all()
    for lang, seconds, shots in build_plans():
        encode_trailer(lang, seconds, shots)


if __name__ == "__main__":
    main()
