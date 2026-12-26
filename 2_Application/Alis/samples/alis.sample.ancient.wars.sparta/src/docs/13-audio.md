# 13 — Audio: soundtrack, SFX, voices, and mixer

> References from the original PDF: **pp. 39–40** (music, voices, effects, ambience, and album
> index), **pp. 98–104** (mixing and configuration, combat and destruction, ambience/economy/notifications,
> voiceover and adaptive music), and **pp. 107–108** (options). No audio, voice, spoken text,
> or score from the original is copied: all material is synthesized from scratch.

<p align="center"><img src="screenshoots/07_options_audio.png" alt="Options → Audio: five volumes, per-category mutes, and test." width="760"><br><sub>Options → Audio: five volumes, per-category mutes, and test.</sub></p>


## 1. What the original calls for and how it is covered

| Documentary source | Original | Our implementation |
|---|---|---|
| p. 100 §98 | Independent voice, music, and ambience/effects channels; option to mute categories. | `AudioMixer` with `Master`, `Music`, `Ambience`, `Effects`, and `Voices` buses; independent volume and *mute* per bus, persisted in the profile. |
| p. 104 §102 | Adaptive music that changes according to match action. | `MusicDirector` + combat intensity in `RtsGame`: `calm` → `tense` → `war` states with hysteresis, plus `menu`, `campaign`, `loading.*`, `victory`, and `defeat`. |
| p. 39 §37 | Music tracks, voices (orders, responses, narration), and combat/activity/destruction effects. | 10 original tracks, 3 ambiences, 70 effects, 83 faction and selection voice cues synthesized with formants, and **123 spoken cinematic narrations with neural voices in EN/ES/FR**. |
| pp. 101–102 §99–100 | Metal clashes, ranged/siege weapons, impacts, collapse, work (chopping, mining, farming), building, and notifications. | Positional catalog with attenuation, *cooldowns*, instance limit, and priority stealing; periodic work and hammering sounds in the visible world. |
| pp. 98, 102 | Momentary notifications/objectives, minimap signals, color, and aural readability. | `alert.*`, `objective.complete`, `minimap.ping`, `wave.horn`, and per-faction confirmation/attack voices. |
| pp. 107–108 | Options screen with audio. | **Audio** tab of `GameScreen.Options` with 5 sliders, 5 mute switches, audio test, and JSON persistence. |

## 2. Reusable module `Alis.Core.Audio`

The engine module (`4_Operation/Audio/src`) keeps `IPlayer`/`Player` and the per-platform
players (process `afplay` on macOS, MCI/WASAPI on Windows, Unix player on Linux, browser),
and adds a facade reusable by any game:

- **`AudioMixer`**: master/music/ambience/effects/voices buses, volumes 0..1, *mute* per bus,
  effective volume (`master × bus` or 0 if muted), atomic `Configure(...)`, and `Changed` event.
- **`AudioClip`**: immutable metadata of a clip (id, resource, bus, loop, base gain,
  *cooldown*, max instances, priority).
- **`AudioLibrary`**: case-insensitive catalog with registration, lookup, and duplicate rejection.
- **`AudioEngine`** (implements `IDisposable`):
  - voice pool over `IPlayer` with an injectable factory for tests;
  - `Play`/`PlayAt` (smooth `smoothstep` positional attenuation and max radius) and `StartLoop`;
  - handles to stop specific voices (`StopHandle`), per clip (`Stop`), per bus, or all;
  - per-clip *cooldown*, instance limit, and stealing of the lowest-priority voice when the pool is full
    (music/ambience tracks have priority 90–100);
  - effective volume computed per bus and loop refresh (`RefreshLoopVolumes`) when the
    mixer changes without restarting short effects;
  - tolerance to player failures and release of finished voices in `Update(dt)`.
- **`MusicDirector`**: reusable music state machine; maps logical states to looping clips
  and transitions with overlap (`overlapSeconds`, default 0.75 s) stopping the
  outgoing loop by its *handle*. Retries after a 1.5 s wait if a state fails or is interrupted.
- New tests in `4_Operation/Audio/test/AudioEngineTests.cs`: **10 tests** for mixer,
  catalog, *cooldowns*, voice limits/stealing, muting, stops, positional attenuation, failures, and
  music director. In addition `Players/BrowserPlayerLoopSemanticsTests.cs` adds **2 tests** for
  *source*/*buffer* cleanup and `BrowserPlayer` pause in the browser. Module suite:
  **693/693** on `net8.0` (the previous 681 remain green). The browser backend
  (`BrowserPlayer`) shares a single OpenAL device/context, releases resources in `Stop`,
  queries `AL_SOURCE_STATE` for `Playing`, supports pause/resume/loop/volume, and uses the
  integer bridge `alisSetSourceGain` in `browserwasm` (on desktop it keeps `alSourcef`). The
  browser `AudioContext` activates after the first user gesture.

## 3. Game integration

### 3.1 Catalog and facade

- `Game/Audio/AudioCatalog.cs`: **289 clips** — 10 tracks (`music.*`), 3 ambiences (`amb.*`),
  70 effects (`Audio/Sfx`), 83 unit voices (`voice.*`), and 123 neural cinematic narrations
  (`cinematic.<line>.<en|es|fr>`). Each clip declares bus, base gain, *cooldown*, max
  instances, and priority. Utilities: `LoadingMusicState(missionId)`,
  `LoadingMusicStateForCampaign(factionIndex)`, `AmbienceForMission(missionId)`
  (`thermopylae→amb.coast`, `persia→amb.desert`, `egypt→amb.nile`), and
  `VoiceSuffix(factionIndex)` (`spartan`/`persian`/`egyptian`), plus `UnitVoiceIds`/`UnitVoiceId`/
  `UnitVoiceResource` for the 67 custom voices `voice.unit.<id>`.
- `Game/Audio/GameAudio.cs`: creates `AudioEngine` (28-voice pool) + `MusicDirector`, applies the
  profile with `ApplyProfile`, manages the ambience loop and active narration (`PlayNarration`,
  `StopNarration`, `IsNarrationPlaying`), exposes `PlayUi`, `PlayAt`,
  `PlayAck`/`PlaySelectVoice`/`PlayUnitSelectVoice`/`PlayAttackVoice`, and releases in `Dispose`.
  `PlayUnitSelectVoice` picks `voice.unit.<id>`, respects a global interval of **2.4 s**
  (`GameAudio.UnitSelectVoiceGap`), a 9 s *cooldown* per unit, a single instance per clip, and
  does not play if a cinematic narration is active.
- `RtsGame` owns the facade (`RtsGame.Audio`), updates it every frame, and destroys it in
  `ExitGame`/`OnExit`.

### 3.2 Adaptive music

| State | Screen / situation | Clip |
|---|---|---|
| `menu` | Main menu, profile, credits, load/multiplayer | `music.menu` |
| `campaign` | Campaign selector, custom game, menu options | `music.campaign` |
| `loading.thermopylae` / `.persia` / `.egypt` | Narrative loading by mission | `music.loading.sparta/persia/egypt` |
| `calm` | Game with low combat pressure | `music.calm` |
| `tense` | Medium combat heat (`≥ 0.28`; returns to calm `< 0.16`) | `music.tense` |
| `war` | Intense combat (`≥ 0.62`; drops to tense `< 0.46`) | `music.war` |
| `victory` / `defeat` | End of mission | `music.victory` / `music.defeat` |

**Combat heat** (`_combatHeat`) rises with attacks, deaths, destructions, waves, and
enemies near own buildings (checked every 0.5 s) and falls ~0.03/s; band changes use
hysteresis to avoid oscillation. Options opened from pause keep the game state.
In pause/pause menu ambience stops and simulation events are not processed
(no game SFX play); music continues and interface clicks still respond.

### 3.2.1 Trailer soundtrack (exclusive)

`docs/scripts/macos/generate_trailer_music.py` synthesizes from scratch three epic *cues* of **15, 30, and 60 s**
(96 BPM, war drums, low strings, brass, choir, risers, and impacts) for the marketing
campaign, versioned separately in `docs/videos/audio/trailer_epic_{15,30,60}s.wav`. They are not loaded
in game or substituted for `music_menu.wav` or the rest of the game's soundtrack.

### 3.3 Ambience and world life

- Looping ambience per mission (`amb_coast` waves/wind/gulls; `amb_desert` dry wind/sand;
  `amb_nile` river/birds/distant flute) and in menu/credits (`amb_coast`).
- Every ~1.15 s, if there is visible activity near the camera, an attenuated sound plays:
  hammering at a building under construction, worker chopping/mining/farming, or crackling fire in
  own buildings that are severely damaged (`fire.crackle`).

### 3.4 Simulation events → audio

| Event (`DrainSimEvents`) | Audio |
|---|---|
| `AttackEvent` melee | `sword.clash1..3`, `sword.hit`, `spear.hit`, `shield.block`, or `hit.building` depending on damage/target |
| `AttackEvent` ranged | `arrow.shot` at origin + `arrow.hit` at destination |
| `UnitSpawnedEvent` (queue, player) | `train.complete` |
| `UnitDiedEvent` | `unit.death1/2`; `hero.death` if it was a hero |
| `BuildingPlacedEvent` (construction) | `build.place` |
| `BuildingCompletedEvent` | `build.complete` |
| `BuildingDestroyedEvent` | `building.destroyed` |
| `TechResearchedEvent` / `EquipmentUnlockedEvent` | `research.complete` / `craft.complete` (if `crafted`) |
| `WaveEvent` | `wave.horn` + heat increase |
| `ObjectiveEvent` | `objective.complete` / `alert.danger` |
| `CorpseRemovedEvent` (looted) | `salvage` |
| `MissionEndedEvent` | `objective.complete` or `alert.danger`; victory/defeat music |
| `AlertEvent` | `alert.danger`, `alert.warning`, or `alert.info` (positional if it has a position) |

### 3.5 Interface, orders, and voices

- **Selection:** click/double-click/box/group/hero and group portraits/minimap/notifications/F12
  emit `select.unit`, `select.building`, `select.hero`, `select.enemy`, or `minimap.ping`; own unit
  selections occasionally include their **custom short voice**
  `voice.unit.<id>`: `RtsGame.PlayUnitSelectVoice` alternates selections (heroes always try),
  so roughly one in two selections speaks, and `GameAudio` enforces
  the global 2.4 s interval and the 9 s *cooldown* per unit so it never saturates. It is also
  used when selecting by box, same type, group, idle worker, and hero portrait; the short
  interface sound always still plays. Worker units also have their own voice.
- **Orders:** movement (`order.move`, `order.queue` with Shift), attack (`order.attack`), patrol
  (`order.patrol`), stop (`order.stop`), stances/formations/weapon (`order.stance`,
  `order.formation`, `order.weapon`), gathering/construction/repair/assignment/rally
  (`order.gather`, `order.build`, `order.rally`), and training/research/
  crafting/selling/upgrading/cancellation confirmations (`train.*`, `research.*`, `craft.*`, `sell.loot`).
  Orders to own units play faction confirmations (`PlayAck`, alternate and hero/worker variants),
  and attacks use `voice.<faction>.attack`.
- **Abilities:** `ability.hero` / `ability.support`; fallen hero `hero.death`; resurrection
  `revive.hero` (on completion as `train.complete`).
- **Navigation:** all `RtsGame` actions play `ui.click`, `ui.open`, `ui.close`,
  `ui.tab`, `ui.toggle`, `ui.confirm`, `ui.cancel`, `ui.slider`, or `ui.error` as appropriate,
  including tabs, sliders, story scrolling, pause, help, F12, and designer.
- **Synthetic unit voices:** 83 non-linguistic cues (5 Spartan, 4 Persian, 4 Egyptian,
  3 hero, and **67 custom selection voices**, one per `gamedata.json` definition)
  made with a harmonic table shaped by vowel formants (`ah`, `eh`, `oh`, `ee`, `oo`,
  `ae`) and pitch variation; they are language-independent. The 67 custom voices live in
  `Assets/Audio/Voice/Units/voice_unit_<id>.wav` (22.05 kHz mono, normalized to 0.60 peak, between
  **0.19 and 0.43 s**), with a distinct profile per faction/class/role: low for heroes and heavies,
  higher for lights, workers, priests, and priestesses, and own short calls for
  horses, camels, elephants, and panther; siege and ship crews receive a short crew
  vocalization. They are generated deterministically in
  `docs/scripts/macos/generate_audio_assets.py` (`generate_unit_voices`/`make_unit_voice`).
- **Cinematic narration:** 123 spoken clips with neural voices (41 lines × 3 languages) in
  `Voice/Cinematics/` at 24 kHz; the equivalent text is always shown as translated subtitles and
  is hot-switched with `L` (`en`/`es`/`fr`).

### 3.6 Cinematics and localized narration

- **Source:** `src/Assets/Data/cinematics.json` defines 41 lines (3 campaign prologues, 36 lines
  from the 12 missions, and 2 from the skirmish), grouped into 41 shots with camera, subtitle, and
  text key. Each line has its spoken version in English, Spanish, and French in
  `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` (**123 16-bit mono PCM WAVs at 24 kHz,
  ~45 MB**).
- **Generation:** `docs/scripts/macos/generate_cinematic_audio.py` uses `edge-tts` (Microsoft Edge neural voices)
  and `ffmpeg`; install the dependency with `pip install -r docs/scripts/macos/requirements-cinematic-voice.txt`
  and network access is only needed when regenerating. Per-speaker casting chooses natural voices: in English
  `en-US-ChristopherNeural` (narrator), `Guy` (Leonidas), `Andrew` (Xerxes), and `Eric` (Inaros); in
  Spanish `es-ES-AlvaroNeural`; in French `fr-FR-YvesNeural`, with gentle rate and pitch direction
  (`-6..-9 %`, `-2..-5 Hz`) per character. Silences and DC are removed, short fades and
  peak normalization to 0.91 are applied without pitch resampling, saturation, or artificial reverb, to
  preserve fluid prosody and neural formants. `--update-durations` adjusts the
  durations of the 41 shots (`cinematics.json`). The resulting WAVs are versioned in the repo; no
  TTS or network is needed at runtime.
- **Playback:** `RtsGame` starts the active line's clip with `GameAudio.PlayNarration`
  when entering each shot, stops the previous one when advancing or skipping, and plays it again if
  the language is changed with `L` during the cinematic. Subtitles are resolved with `Loc.T` and
  revealed progressively over the map.

### 3.7 Audio options and profile

`PlayerProfile` persists in JSON (AOT-safe with ALIS JSON `Alis.Core.Aspect.Data.Json`):

- `MasterVolume` (0.9 by default), `MusicVolume` (0.8), `AmbienceVolume` (0.75),
  `SfxVolume` (0.8), `VoicesVolume` (0.85), all in `[0, 1]`.
- `Muted` (master) and `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted`.
- Old profiles without these fields load with default values; out-of-range values are
  normalized. `ResetOptions` restores all values.
- **Audio** tab (`options` / `ALIS_RTS_OPTIONS_TAB=1`): 5 sliders, 5 On/Off switches,
  **Test audio** button, and informative note; every change is applied instantly and saved.
- **N** key (menu and game) and speaker button in the top HUD bar toggle master mute;
  the icon switches between `ui_i_sound.bmp` and `ui_i_mute.bmp`.
- New interface clips: `ui_i_sound.bmp`, `ui_i_mute.bmp`, and `ui_i_audio.bmp` (460 UI BMPs in
  total); texts expanded to **1181 keys** EN/ES/FR.

## 4. Original sound art

The base catalog (166 WAV) is generated deterministically with `docs/scripts/macos/generate_audio_assets.py`
(standard Python, no dependencies); cinematic narration (123 WAV) is generated with
`docs/scripts/macos/generate_cinematic_audio.py` using `edge-tts` neural voices, `ffmpeg`, and a
clean master of silence trimming, fades, and peak normalization:

- **Synthesis:** Karplus-Strong plucked strings (lyre/cithara), additive wavetables for
  horns, trumpets, double-reed aulos, flutes, choirs, and basses; membrane drums with pitch
  drop and filtered noise; noise percussion; bells and inharmonic metals; formant voices.
- **Composition:** 10 original tracks in Dorian/Phrygian modes with original melodies (menu 22.9 s,
  campaign 20.9 s, Sparta/Persia/Egypt loading 10/9.2/10.9 s, calm 21.3 s, tension 18.5 s,
  war 14.5 s, victory 12 s, defeat 14.5 s), 3 seamless-looping 22 s ambiences
  (folded with crossfade), 70 effects, 83 formant unit voice cues (16 faction/hero and 67
  custom short selections), and 123 cinematic narrations.
- **Format:** 16-bit PCM WAV; the base catalog uses 22.050 Hz (music/ambiences in stereo,
  SFX/voices in mono), and narration uses 24 kHz mono. Total **289 files / ~68 MB** in
  `Assets/Audio/{Music,Ambience,Sfx,Voice}` (includes `Voice/Cinematics/`).
- Music loops are written with circular mixing (tails wrap to the beginning), and
  ambiences are folded with equal-power crossfade to avoid clicks at the seam.
- The script accepts a prefix to regenerate only part of it (`python3 docs/scripts/macos/generate_audio_assets.py music_`).

## 5. Automation variables and validation

| Variable | Effect |
|---|---|
| `ALIS_RTS_NO_AUDIO=1` | Disables the audio facade (creates no players or processes); useful for deterministic captures. |
| `ALIS_RTS_OPTIONS_TAB=0..4` | Initial Options tab when using `ALIS_RTS_SCREEN=options` (0 = Video, 1 = Audio, 2 = Game, 3 = Network, 4 = Controls). |
| `ALIS_RTS_SCREEN=...` / `ALIS_RTS_SHOT` | Existing per-screen captures; with audio active the process exits cleanly and stops its `afplay` processes. |

Validation performed:

- **Sample:** **561/561** tests on `net8.0` and `net10.0` (at audio close it was 199; today it includes
  trilingual localization, dialogues, and French glyphs). `LocTests` requires parity of the 1181 keys.
- **Audio engine:** 693/693 tests on `net8.0` (+10 from `AudioEngineTests` and +2 from
  `BrowserPlayerLoopSemanticsTests`).
- **Build:** no `ALIS`/AOT errors in `Alis.Core.Audio` or the sample.
- **Web:** `browserwasm` creates `BrowserPlayer`; music/SFX/ambiences play in headless Chrome
  (with the expected `AudioContext` warning before the first gesture) without OpenAL/MONO errors
  and stop on exit.
- **Reviewed captures:** Options Audio tab, main menu, and cinematic screen in
  English, Spanish, and French; the cinematic shows live map, camera shots, subtitles, and
  localized voice.
- **AOT:** `dotnet publish -c Release -f net10.0 -r osx-arm64` succeeds and native startup with
  captures of `main`, `options` (Audio tab), and `loading` with audio enabled, with no exceptions or
  residual `afplay` processes after exit.
- **Real playback test:** with the game running, two `afplay` processes were observed
  simultaneously (menu music and coastal ambience) with the computed effective volumes
  (`-v 0.45` and `-v 0.38`), and they stopped on clean exit.

## 6. Limits and next steps

- Unit confirmations remain non-linguistic formant voice cues; cinematic narration
  is spoken with neural voices and subtitled in EN/ES/FR. Regenerating those
  WAVs requires `edge-tts`, `ffmpeg`, and a connection (current files are versioned and
  offline at runtime).
- The process-based backend (`afplay`/MCI) is the engine's existing one; the engine already abstracts the pool and
  mixer, so a native mixing backend could replace it without changing the game.
- Pending from other systems: richer weather/fire sounds tied to future mechanics,
  more musical variants per faction, and true stereo positional mixing when the backend allows it.
