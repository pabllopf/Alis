# Trailers — Ancient Wars: Sparta

Promotional videos generated from real game frames at **1920×1080 ·
30 fps · H.264/AAC · `+faststart`**, with typography and marketing plates rendered separately and
an **exclusive original epic soundtrack composed just for the trailers** (does not use the menu music):
`audio/trailer_epic_15s.wav`, `audio/trailer_epic_30s.wav`, and `audio/trailer_epic_60s.wav`.

## Launch campaign — 6 localized spots (EN / ES)

Two language versions (English and Spanish) per duration: cinematic reveal in English and
feature spot in Spanish. All show the 3 factions, walled cities with
all buildings of each faction, the parade of the 67 units (58 land + 9 naval),
land and naval combat, campaigns, the 3 languages, and multiplayer for up to 4 players.

| Video | Duration | Language | Focus |
|---|---|---|---|
| [`ancient_wars_sparta_trailer_15s_en.mp4`](ancient_wars_sparta_trailer_15s_en.mp4) | 15 s | English | Quick spot: cities and walls, factions, 67 units, land/naval battle, 3 languages, and 4p multiplayer. |
| [`ancient_wars_sparta_trailer_15s_es.mp4`](ancient_wars_sparta_trailer_15s_es.mp4) | 15 s | Spanish | Quick spot: walled Egyptian city, factions, campaigns, 67 units, naval/land warfare, languages, and 4 players. |
| [`ancient_wars_sparta_trailer_30s_en.mp4`](ancient_wars_sparta_trailer_30s_en.mp4) | 30 s | English | Reveal: factions and 12 campaigns, the 3 walled cities, units and fleets, battle with HUD, mechanics, naval, languages, and 4p lobby. |
| [`ancient_wars_sparta_trailer_30s_es.mp4`](ancient_wars_sparta_trailer_30s_es.mp4) | 30 s | Spanish | Feature spot: factions and campaigns, capitals of the 3 factions, 67 units, battles, languages, and 4p multiplayer. |
| [`ancient_wars_sparta_trailer_60s_en.mp4`](ancient_wars_sparta_trailer_60s_en.mp4) | 60 s | English | Full epic trailer: cities and walls, 3 factions, 12 campaigns, 67 units, land/naval battles, languages, and 4p multiplayer. |
| [`ancient_wars_sparta_trailer_60s_es.mp4`](ancient_wars_sparta_trailer_60s_es.mp4) | 60 s | Spanish | Full epic trailer in Spanish with the same coverage and own editing. |

## Original trailers (documentation)

| Video | Duration | Summary |
|---|---|---|
| [`ancient_wars_sparta_trailer_15s.mp4`](ancient_wars_sparta_trailer_15s.mp4) | 15 s | Quick edit: title, cinematic, base, march, combat, and fleet. |
| [`ancient_wars_sparta_trailer_30s.mp4`](ancient_wars_sparta_trailer_30s.mp4) | 30 s | Menus, factions, campaign, cinematic, economy, battle, naval, and diplomacy. |
| [`ancient_wars_sparta_trailer_60s.mp4`](ancient_wars_sparta_trailer_60s.mp4) | 60 s | Complete walkthrough of the game with the game's own original music. |

Captures extracted from the same material in [`../screenshoots/`](../screenshoots/README.md).

## Play

```bash
# macOS
open ancient_wars_sparta_trailer_60s_en.mp4
# Cualquier sistema con ffplay
ffplay ancient_wars_sparta_trailer_60s_es.mp4
```

## How they were generated

The 6 new spots can be fully regenerated with:

```bash
python3 docs/scripts/macos/generate_trailers.py                 # capture + music + overlays + editing
python3 docs/scripts/macos/generate_trailers.py --reuse         # only re-edits from cached clips/music
python3 docs/scripts/macos/generate_trailers.py --capture all   # only recaptures scenes from the game
```

Intermediate clips and overlays are saved in the system temporary folder (can be changed with
`ALIS_TRAILER_WORK=/path`); `--reuse` reuses already generated clips and music for faster re-editing.

1. **Real game capture** (`ALIS_RTS_CAPTURE=1`, `ALIS_RTS_TRAILER_SCENE=...`,
   `ALIS_RTS_RECORD=<fifo>`, `ALIS_RTS_RECORD_FRAMES=<n>`): native 2560×1440 render piped
   to `ffmpeg` to produce 1920×1080 intermediate clips. Available scenes:
   `ui` (menu/factions/campaigns/EN-ES-FR switch/4p lobby), `city_sparta`, `city_persia`,
   `city_egypt` (all buildings of the faction + complete wall, gate, and towers),
   `units_land` (the 58 land units), `units_naval` (the 9 ships), `battle_land`, and
   `battle_naval` (HUD and real combat). Game logic runs normally; only
   camera, selection, waves, and staging are directed.
2. **Original trailer music:** `docs/scripts/macos/generate_trailer_music.py` synthesizes from scratch
   three epic cues at 96 BPM (`15 s`, `30 s`, `60 s`) with war drums, low strings,
   brass, choir, and risers; they are saved in `audio/`.
3. **Typography and plates:** `docs/scripts/macos/render_trailer_overlays.swift` composes with CoreText/AppKit
   covers, back covers, localized EN/ES feature labels, watermarks, and
   cinematic letterbox at 1920×1080 with transparency.
4. **Editing:** `docs/scripts/macos/generate_trailers.py` cuts the shots, applies fades and labels, and
   mixes the music with `ffmpeg` (`libx264`, `yuv420p`, AAC 48 kHz, `+faststart`).
