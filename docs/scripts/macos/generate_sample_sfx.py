#!/usr/bin/env python3
"""Generate compact deterministic WAV effects for the game samples.

The generator uses only the Python standard library so the new sample feedback
sounds can be reproduced on any machine. Existing soundtrack/voice assets are
left untouched; these files add missing or more expressive gameplay cues for
small samples and selected larger samples.
"""

from __future__ import annotations

import math
import os
import random
import struct
import wave

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
RATE = 22050
TAU = math.pi * 2.0


def _write(path: str, samples: list[float], rate: int = RATE) -> None:
    path = os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = bytearray()
    for sample in samples:
        value = max(-1.0, min(1.0, sample))
        frames.extend(struct.pack("<h", int(round(value * 32767.0))))
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(rate)
        wav.writeframes(bytes(frames))


def _samples(duration: float, rate: int = RATE) -> int:
    return max(1, int(round(duration * rate)))


def _fade(samples: list[float], attack: float = 0.005, release: float = 0.015, rate: int = RATE) -> list[float]:
    n = len(samples)
    a = min(n, max(1, int(attack * rate)))
    r = min(n, max(1, int(release * rate)))
    out = list(samples)
    for i in range(a):
        out[i] *= i / a
    for i in range(r):
        out[n - 1 - i] *= i / r
    return out


def tone(
    start_hz: float,
    end_hz: float,
    duration: float,
    volume: float = 0.55,
    waveform: str = "square",
    attack: float = 0.004,
    release: float = 0.03,
    rate: int = RATE,
) -> list[float]:
    count = _samples(duration, rate)
    out = []
    phase = 0.0
    for i in range(count):
        t = i / max(1, count - 1)
        freq = start_hz + (end_hz - start_hz) * t
        phase += TAU * freq / rate
        if waveform == "square":
            wave_value = 1.0 if math.sin(phase) >= 0.0 else -1.0
        elif waveform == "triangle":
            wave_value = 2.0 / math.pi * math.asin(math.sin(phase))
        elif waveform == "saw":
            wave_value = 2.0 * ((phase / TAU) % 1.0) - 1.0
        else:
            wave_value = math.sin(phase)
        env = min(1.0, t * 30.0) * (1.0 - t) ** 0.45
        out.append(wave_value * env * volume)
    return _fade(out, attack, release, rate)


def noise(
    duration: float,
    volume: float = 0.45,
    low_pass: float = 0.35,
    high_pass: bool = False,
    seed: int = 1,
    attack: float = 0.003,
    release: float = 0.03,
    rate: int = RATE,
) -> list[float]:
    count = _samples(duration, rate)
    rng = random.Random(seed)
    out = []
    filtered = 0.0
    prev = 0.0
    for i in range(count):
        t = i / max(1, count - 1)
        white = rng.uniform(-1.0, 1.0)
        filtered += (white - filtered) * max(0.001, min(1.0, low_pass))
        if high_pass:
            value = white - prev
            prev = white
        else:
            value = filtered
        env = min(1.0, t * 35.0) * (1.0 - t) ** 0.6
        out.append(value * env * volume)
    return _fade(out, attack, release, rate)


def mix(*parts: list[float]) -> list[float]:
    length = max(len(part) for part in parts)
    out = [0.0] * length
    for part in parts:
        for i, sample in enumerate(part):
            out[i] += sample
    peak = max(1.0, max((abs(sample) for sample in out), default=1.0) / 0.95)
    return [sample / peak for sample in out]


def sequence(*parts: list[float]) -> list[float]:
    out: list[float] = []
    for part in parts:
        out.extend(part)
    return out


def arpeggio(notes: list[tuple[float, float]], volume: float = 0.5, waveform: str = "square") -> list[float]:
    return sequence(*[tone(hz, hz, duration, volume, waveform) for hz, duration in notes])


def loopable(samples: list[float], fade_seconds: float = 0.08, rate: int = RATE) -> list[float]:
    """Crossfade the tail into the head so looped effects do not click."""
    fade = min(len(samples) // 3, max(1, int(fade_seconds * rate)))
    if fade <= 0:
        return samples
    out = list(samples[:-fade])
    for i in range(fade):
        blend = i / fade
        out[i] = samples[i] * blend + samples[-fade + i] * (1.0 - blend)
    return out


def generate() -> None:
    # Dino endless runner cues
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_jump.wav",
           tone(360.0, 760.0, 0.17, 0.55, "square"))
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_land.wav",
           mix(tone(130.0, 62.0, 0.13, 0.55, "sine"), noise(0.11, 0.25, 0.22, seed=11)))
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_score.wav",
           sequence(tone(880.0, 880.0, 0.07, 0.45, "square"), tone(1320.0, 1320.0, 0.11, 0.42, "square")))
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_speedup.wav",
           arpeggio([(660.0, 0.06), (880.0, 0.06), (1100.0, 0.11)], 0.42))
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_hit.wav",
           mix(tone(290.0, 90.0, 0.34, 0.6, "saw"), noise(0.3, 0.4, 0.45, seed=17)))
    _write("2_Application/Alis/samples/alis.sample.dino/src/Assets/sfx_select.wav",
           tone(520.0, 620.0, 0.06, 0.38, "square"))

    # Egg kitchen cues
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/sizzle_loop.wav",
           loopable(mix(noise(1.25, 0.18, 0.22, seed=23), noise(1.25, 0.07, 0.55, True, seed=29))))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/crack.wav",
           mix(tone(760.0, 240.0, 0.09, 0.5, "square"), noise(0.14, 0.55, 0.8, True, seed=31)))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/pickup.wav",
           sequence(tone(920.0, 1100.0, 0.06, 0.45, "triangle"), tone(1320.0, 1480.0, 0.13, 0.4, "triangle")))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/perfect.wav",
           arpeggio([(523.25, 0.09), (659.25, 0.09), (783.99, 0.09), (1046.5, 0.22)], 0.5, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/good.wav",
           arpeggio([(523.25, 0.08), (659.25, 0.16)], 0.45, "square"))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/burn.wav",
           mix(tone(210.0, 85.0, 0.42, 0.55, "saw"), noise(0.38, 0.35, 0.35, seed=37)))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/order.wav",
           arpeggio([(440.0, 0.08), (554.37, 0.08), (659.25, 0.16)], 0.45, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/life_lost.wav",
           sequence(tone(440.0, 300.0, 0.15, 0.5, "square"), tone(250.0, 170.0, 0.24, 0.45, "square")))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/select.wav",
           tone(520.0, 660.0, 0.06, 0.4, "square"))
    _write("2_Application/Alis/samples/alis.sample.egg/src/Assets/Sounds/pan_move.wav",
           noise(0.09, 0.18, 0.35, seed=41))

    # Flappy Bird cues
    _write("2_Application/Alis/samples/alis.sample.flappy.bird/src/Assets/audio/swoosh.wav",
           mix(noise(0.17, 0.35, 0.45, seed=43), tone(520.0, 820.0, 0.14, 0.2, "sine")))
    _write("2_Application/Alis/samples/alis.sample.flappy.bird/src/Assets/audio/hit.wav",
           mix(tone(190.0, 70.0, 0.22, 0.65, "square"), noise(0.24, 0.5, 0.55, seed=47)))
    _write("2_Application/Alis/samples/alis.sample.flappy.bird/src/Assets/audio/milestone.wav",
           arpeggio([(783.99, 0.07), (987.77, 0.07), (1174.66, 0.18)], 0.42, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.flappy.bird/src/Assets/audio/menu.wav",
           tone(560.0, 660.0, 0.06, 0.38, "square"))

    # King Platform cues
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_jump.wav",
           tone(300.0, 640.0, 0.16, 0.5, "square"))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_land.wav",
           mix(tone(140.0, 70.0, 0.11, 0.5, "sine"), noise(0.1, 0.2, 0.35, seed=51)))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_coin.wav",
           sequence(tone(988.0, 988.0, 0.055, 0.42, "square"), tone(1319.0, 1319.0, 0.15, 0.42, "square")))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_stomp.wav",
           mix(tone(150.0, 62.0, 0.14, 0.6, "sine"), noise(0.1, 0.25, 0.5, seed=53)))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_hurt.wav",
           mix(tone(310.0, 105.0, 0.3, 0.58, "saw"), noise(0.2, 0.25, 0.35, seed=59)))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_level_complete.wav",
           arpeggio([(392.0, 0.10), (523.25, 0.10), (659.25, 0.10), (783.99, 0.26)], 0.46, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_victory.wav",
           arpeggio([(392.0, 0.10), (523.25, 0.10), (659.25, 0.10), (783.99, 0.12),
                     (1046.5, 0.36)], 0.5, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_game_over.wav",
           arpeggio([(392.0, 0.14), (311.13, 0.14), (261.63, 0.14), (196.0, 0.34)], 0.48, "square"))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_menu_move.wav",
           tone(440.0, 500.0, 0.05, 0.32, "square"))
    _write("2_Application/Alis/samples/alis.sample.king.platform/src/Assets/audio/sfx_menu_select.wav",
           tone(620.0, 820.0, 0.09, 0.4, "square"))

    # Pong cues
    _write("2_Application/Alis/samples/alis.sample.pong/src/Assets/sfx_paddle.wav",
           tone(520.0, 520.0, 0.075, 0.48, "square"))
    _write("2_Application/Alis/samples/alis.sample.pong/src/Assets/sfx_wall.wav",
           tone(330.0, 330.0, 0.055, 0.4, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.pong/src/Assets/sfx_score.wav",
           sequence(tone(660.0, 520.0, 0.1, 0.45, "square"), tone(390.0, 300.0, 0.16, 0.4, "square")))
    _write("2_Application/Alis/samples/alis.sample.pong/src/Assets/sfx_win.wav",
           arpeggio([(523.25, 0.08), (659.25, 0.08), (783.99, 0.08), (1046.5, 0.28)], 0.5, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.pong/src/Assets/sfx_menu.wav",
           tone(480.0, 620.0, 0.06, 0.36, "square"))

    # Rogue cues
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_attack.wav",
           mix(noise(0.12, 0.35, 0.55, True, seed=61), tone(620.0, 250.0, 0.1, 0.35, "saw")))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_hit.wav",
           mix(tone(180.0, 85.0, 0.12, 0.55, "square"), noise(0.1, 0.35, 0.65, seed=67)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_enemy_die.wav",
           mix(tone(330.0, 95.0, 0.25, 0.45, "saw"), noise(0.24, 0.3, 0.35, seed=71)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_hurt.wav",
           tone(230.0, 96.0, 0.24, 0.55, "saw"))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_pickup.wav",
           sequence(tone(880.0, 1174.66, 0.07, 0.42, "triangle"), tone(1318.5, 1318.5, 0.12, 0.38, "triangle")))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_potion.wav",
           mix(tone(420.0, 880.0, 0.22, 0.4, "sine"), noise(0.18, 0.12, 0.4, seed=73)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_levelup.wav",
           arpeggio([(440.0, 0.08), (554.37, 0.08), (659.25, 0.08), (880.0, 0.25)], 0.46, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_ability.wav",
           mix(tone(740.0, 220.0, 0.23, 0.4, "triangle"), noise(0.2, 0.25, 0.35, seed=79)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_stairs.wav",
           mix(tone(260.0, 540.0, 0.28, 0.4, "sine"), noise(0.24, 0.18, 0.45, seed=83)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_chest.wav",
           sequence(tone(180.0, 260.0, 0.12, 0.35, "triangle"), tone(660.0, 990.0, 0.16, 0.42, "triangle")))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_boss.wav",
           mix(tone(110.0, 72.0, 0.52, 0.55, "saw"), noise(0.5, 0.3, 0.22, seed=89)))
    _write("2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/sfx_select.wav",
           tone(560.0, 660.0, 0.055, 0.34, "square"))

    # Snake cues
    _write("2_Application/Alis/samples/alis.sample.snake/src/Assets/sfx_eat.wav",
           sequence(tone(620.0, 860.0, 0.055, 0.42, "square"), tone(1040.0, 1040.0, 0.09, 0.36, "square")))
    _write("2_Application/Alis/samples/alis.sample.snake/src/Assets/sfx_turn.wav",
           tone(400.0, 440.0, 0.045, 0.26, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.snake/src/Assets/sfx_die.wav",
           arpeggio([(360.0, 0.1), (280.0, 0.1), (210.0, 0.1), (140.0, 0.28)], 0.5, "saw"))
    _write("2_Application/Alis/samples/alis.sample.snake/src/Assets/sfx_speedup.wav",
           arpeggio([(523.25, 0.05), (659.25, 0.05), (783.99, 0.12)], 0.4, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.snake/src/Assets/sfx_menu.wav",
           tone(500.0, 620.0, 0.055, 0.35, "square"))

    # Space simulator cues and ambient bed
    ambient = []
    count = _samples(6.0)
    for i in range(count):
        t = i / RATE
        env = 0.5 + 0.5 * math.sin(TAU * t / 6.0)
        pad = (math.sin(TAU * 55.0 * t) * 0.08 +
               math.sin(TAU * 82.5 * t + 0.7) * 0.045 +
               math.sin(TAU * 110.0 * t + 1.1) * 0.025)
        ambient.append(pad * (0.75 + 0.25 * env))
    _write("2_Application/Alis/samples/alis.sample.space.simulator/src/Assets/ambient_space.wav",
           loopable(ambient, 0.45))
    _write("2_Application/Alis/samples/alis.sample.space.simulator/src/Assets/sfx_add.wav",
           arpeggio([(523.25, 0.06), (783.99, 0.06), (1046.5, 0.12)], 0.4, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.space.simulator/src/Assets/sfx_remove.wav",
           arpeggio([(783.99, 0.06), (523.25, 0.06), (349.23, 0.13)], 0.36, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.space.simulator/src/Assets/sfx_toggle.wav",
           tone(620.0, 700.0, 0.055, 0.32, "square"))
    _write("2_Application/Alis/samples/alis.sample.space.simulator/src/Assets/sfx_run.wav",
           tone(330.0, 390.0, 0.1, 0.32, "sine"))

    # Split Camera additional cues
    _write("2_Application/Alis/samples/alis.sample.splitcamera/src/Assets/audio/sfx/dash.wav",
           mix(noise(0.15, 0.35, 0.55, True, seed=97), tone(700.0, 320.0, 0.13, 0.28, "sine")))
    _write("2_Application/Alis/samples/alis.sample.splitcamera/src/Assets/audio/sfx/revive.wav",
           arpeggio([(523.25, 0.08), (659.25, 0.08), (880.0, 0.2)], 0.42, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.splitcamera/src/Assets/audio/sfx/combo.wav",
           tone(980.0, 1180.0, 0.065, 0.32, "square"))
    _write("2_Application/Alis/samples/alis.sample.splitcamera/src/Assets/audio/sfx/select.wav",
           tone(520.0, 640.0, 0.055, 0.34, "square"))

    # Asteroid shield cue
    _write("2_Application/Alis/samples/alis.sample.asteroid/src/Assets/Sounds/shield_hit.wav",
           mix(tone(880.0, 440.0, 0.2, 0.35, "triangle"), noise(0.22, 0.35, 0.75, True, seed=101)))

    # Inefable extra character cues
    _write("2_Application/Alis/samples/alis.sample.inefable/src/Assets/Sounds/Effect/Extra/Dash.wav",
           mix(noise(0.2, 0.35, 0.55, True, seed=103), tone(540.0, 220.0, 0.18, 0.3, "sine")))
    _write("2_Application/Alis/samples/alis.sample.inefable/src/Assets/Sounds/Effect/Extra/EnemyDeath.wav",
           mix(tone(280.0, 90.0, 0.22, 0.45, "saw"), noise(0.24, 0.35, 0.4, seed=107)))
    _write("2_Application/Alis/samples/alis.sample.inefable/src/Assets/Sounds/Effect/Extra/WaveStart.wav",
           arpeggio([(392.0, 0.09), (523.25, 0.09), (659.25, 0.2)], 0.42, "triangle"))
    _write("2_Application/Alis/samples/alis.sample.inefable/src/Assets/Sounds/Effect/Extra/BossRoar.wav",
           mix(tone(130.0, 72.0, 0.58, 0.55, "saw"), noise(0.55, 0.32, 0.2, seed=109)))
    _write("2_Application/Alis/samples/alis.sample.inefable/src/Assets/Sounds/Effect/Extra/GameOver.wav",
           arpeggio([(392.0, 0.13), (311.13, 0.13), (246.94, 0.13), (196.0, 0.34)], 0.48, "square"))


if __name__ == "__main__":
    generate()
    print("Sample SFX generated.")
