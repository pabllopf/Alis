# Living plan — Ancient Wars: Sparta (2D real-time management RTS)

> **Project:** `src/Alis.Sample.Ancient.Wars.Sparta.csproj`
> **Tests:** `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`
> **Sample folder:** `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/`
> **Study reference:** *Ancient Wars: Sparta* (2006, World Forge / Playlogic).
> Original manual in [`original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`](original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf),
> **Documentary encyclopedia** in [`original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`](original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf)
> (48 pp., edition 2026-12-20: mechanics, catalogs, campaigns, interface, audio and sources)
> and the Wikipedia article provided by the user (modes, economy, combat, campaigns, reception).

This directory is the **complete, living plan** for the game. Everything that needs to be built, what
is already done and what is missing lives here in Markdown, separated by areas. **This plan is updated
as work progresses**: each completed task is marked in `06-hoja-de-ruta.md`, logged in
`10-registro-de-progreso.md` and, if code or architecture changes, reflected in
`02-estado-actual.md`.

---

## Gallery and trailers

Trailers in [`videos/`](videos/): launch campaign with 6 EN/ES spots of 15/30/60 s
([EN 15 s](videos/ancient_wars_sparta_trailer_15s_en.mp4) · [ES 15 s](videos/ancient_wars_sparta_trailer_15s_es.mp4) ·
[EN 30 s](videos/ancient_wars_sparta_trailer_30s_en.mp4) · [ES 30 s](videos/ancient_wars_sparta_trailer_30s_es.mp4) ·
[EN 60 s](videos/ancient_wars_sparta_trailer_60s_en.mp4) · [ES 60 s](videos/ancient_wars_sparta_trailer_60s_es.mp4))
with exclusive original epic music, plus the 3 original documentation trailers.
All screenshots are in [`screenshoots/README.md`](screenshoots/README.md) (20 real gameplay images).

| | |
|---|---|
| <img src="screenshoots/01_main_menu.png" alt="Main menu" width="420"> | <img src="screenshoots/02_faction_select.png" alt="Faction selector" width="420"> |
| <img src="screenshoots/04_loading_cinematic.png" alt="Loading cinematic" width="420"> | <img src="screenshoots/05_custom_game_preview.png" alt="Map preview" width="420"> |
| <img src="screenshoots/06_options_video_fps.png" alt="Video options with FPS" width="420"> | <img src="screenshoots/09_wiki_units.png" alt="Unit wiki" width="420"> |
| <img src="screenshoots/11_gameplay_base.png" alt="Base and HUD" width="420"> | <img src="screenshoots/14_gameplay_combat.png" alt="Combat" width="420"> |
| <img src="screenshoots/16_gameplay_naval.png" alt="Naval" width="420"> | <img src="screenshoots/20_gameplay_unit_designer.png" alt="Unit designer" width="420"> |

---

## Document index

| Document | What it contains |
|---|---|
| [`00-vision-y-alcance.md`](00-vision-y-alcance.md) | 2D game vision, design pillars, scope by version, what is out of scope and intellectual property policy. |
| [`01-analisis-referencia.md`](01-analisis-referencia.md) | Analysis of the original game (manual + Wikipedia): modes, economy, workers, buildings, units, equipment, combat, campaigns, UI and criticism. **Translation of each system to 2D** and what we adopt. |
| [`02-estado-actual.md`](02-estado-actual.md) | Real current state of the project: what is implemented, code map, data, tests, how to run it and gaps against the full design. |
| [`03-diseno-juego.md`](03-diseno-juego.md) | Operational 2D GDD: loop, resources, workers, buildings, units, unit designer, combat, heroes, support, siege, mounts, naval, fog, campaigns, AI, HUD and controls. |
| [`04-arquitectura-tecnica.md`](04-arquitectura-tecnica.md) | Software architecture: deterministic simulation, fixed tick, commands/events, AOT-safe JSON data, decoupled presentation, performance and planned extensions. |
| [`05-render-2d-y-assets.md`](05-render-2d-y-assets.md) | How the game looks and is drawn in 2D: camera, tiles, sprites, Y-sort, animations, HUD, 2D fog, asset pipeline and art gap. |
| [`06-hoja-de-ruta.md`](06-hoja-de-ruta.md) | **Living roadmap** by phases with `[x]`/`[ ]` checkboxes and prioritized backlog. This is the document that is updated most often. |
| [`07-plan-de-pruebas.md`](07-plan-de-pruebas.md) | Test strategy, current catalog, tests to add by phase and acceptance criteria. |
| [`08-riesgos-y-decisiones.md`](08-riesgos-y-decisiones.md) | Design decisions already made (summarized ADRs), risks and open questions. |
| [`09-guia-de-datos.md`](09-guia-de-datos.md) | Current and future JSON schema, how to add buildings, units, equipment, technologies, missions, maps and factions. |
| [`10-registro-de-progreso.md`](10-registro-de-progreso.md) | Chronological log of plan progress and recommended next step. |
| [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md) | **Synthesis of the documentary encyclopedia, inventory of what we have, detailed gap against the original and next steps adjusted to 2D** (source of truth for prioritizing F4/F5). |
| [`12-interfaz-original.md`](12-interfaz-original.md) | **Clone of the original interface**: inventory of screens, visual fidelity, own procedural art, navigation and automated screenshots. |
| [`13-audio.md`](13-audio.md) | **Audio**: reusable `Alis.Core.Audio` module, 289-clip catalog, adaptive music, ambiences, SFX, unit voices and EN/ES/FR cinematic narration, mix options, sound art and validation. |
| [`14-animaciones.md`](14-animaciones.md) | **Animations**: sprite UVs and tint in the engine, 6×30 unit sheets (5 canonical views → 8 directions with mirroring), 4×8 building sheets (4 2.5D facades), props/construction/water, 24-effect atlas and tools, states/attachments and validation. |
| [`15-lanzamiento-v1.md`](15-lanzamiento-v1.md) | **v1.0 release**: condensed manual, success criteria checklist, balance telemetry, packaging/AOT/CI and post-1.0 debt. |

The original documents of the reference game are in `original_game/` and **are not modified**.

---

## Status legend

| Symbol | Meaning |
|---|---|
| ✅ | Done, tested and running in the current game. |
| 🟡 | Partial: a foundation or part exists, but the design behavior is still missing. |
| ⬜ | Pending: does not exist yet. |
| 🧪 | Pending specific test or manual verification. |

In `06-hoja-de-ruta.md` tasks use Markdown checkboxes (`- [x]` / `- [ ]`) and identifiers
`F4-03`, `F5-01`, etc. so they can be referenced from commits, issues and the progress log.

---

## Status snapshot (last updated: 2026-12-22)

- **Builds** on `net8.0` and `net10.0` (Debug). The aggregate project `Alis.csproj` allows `unsafe`
  blocks for the generated COM interop of `WindowsPlayer`, so `Release` and `PublishAot`
  build without manual overrides.
- **Wiki/Encyclopedia:** `GameScreen.Wiki` (F2, menu, pause and HUD) with 7 chapters and 193 trilingual entries, redrawn 96×96 portraits and 32×32 icons (460 UI BMPs); 748 terrain chunks for 25 unique maps (24 public + Debug-only testing grounds) and fixed BMP decoder (`pixelDataOffset`).
- **Translation, dialogues and cinematics:** three languages EN/ES/FR (1181 identical keys) over `Alis.Extension.Language.Translator`; campaign dialogues over `Alis.Extension.Language.Dialogue` (`campaign_dialogues.json`, `CampaignDialogue`) and **3-shot cinematics for the 12 missions + campaign prologue + skirmish** (`cinematics.json`, `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`) with the camera over the live map, subtitles and 123 neural spoken-narration WAVs in EN/ES/FR (`Voice/Cinematics`, 24 kHz).
- **Effects, particles and shadows:** `Alis.Core.Graphic` adds `ParticleSystem`/`ParticleEmitter`, `WorldEffectsBatch` (`Context.WorldEffects`) and `WorldEffectsRenderer` with procedural shaders for soft shadows and particles (`Soft/Spark/Smoke/Debris/Ring`); the sample uses them in `ViewSync`/`ParticleEffects` for footsteps, wakes, work, impacts, areas, smoke, collapses, statuses and abilities.
- **Pixel-art pass:** `tools/game_art.py` redesigns the **67 units** (48×48; elephants 64×64; rams/heavy ships 56×48), **70 buildings** (exact footprint 32/64/96/128, Greek/Persian/Egyptian architecture), props (tree 48×56, gold/hunt 48×40, construction 64×64), 165 animation sheets with adapted cells, redrawn `fx_world.bmp` atlas, 204 96×96 portraits and 3 regenerated loading screens; `ArtScaleTests` (4 cases) protects scale, cells and directional variety.
- **Adaptive resolution and real graphics options:** the game starts **fullscreen** by default (`Windowed=false`, unless Options → Video → Display mode saves Windowed), with `IWindowModePlatform`/`GraphicManager.SetFullscreen` on macOS/Windows/Linux/web; in windowed mode it uses 6 4:3/16:9 resolutions (`ALIS_RTS_RESOLUTION`), a front-end on a 1280×720 canvas with letterbox and gameplay with adapted logical viewport/HUD/pointer (`ScreenLayout`, `UiBatch.Transform`, `CameraRig.SetViewportSize`, `GraphicManager`/`MacWindow` metrics). The Video options act on rendering: contrast in shaders (`Sprite`/`WorldEffectsRenderer`), shadow quality, water reflections/refraction, dynamic lights (`ui_light_glow.bmp`), footprints/particles and texture quality (`TextureUploader.Downscale` with sprite reload); `high`/`medium`/`low`/`custom` presets, a panel with window/framebuffer/scale information in cards and an **FPS limit of 30/60/120** applied live with precise pacing (`ContextHandler`) and driver vsync disabled on macOS. Rendering shares sprite textures per resource, reuses GL state in contiguous passes and caches OpenGL pointers, samplers/glyphs and animation clips.
- **Web export (`browser-wasm`):** the sample is published as a static bundle (`index.html`,
  `main.js`, `_framework/`, `app.ico`, `app.bmp`) with WebGL2 (`libGL`/`libEGL`), OpenAL and
  `localStorage`; the host and native bridge live in `src/web/` (`native/alis_web.c` and stubs).
  `WebAssemblyPlatform` uses the `emscripten_set_main_loop_arg` loop and
  `[UnmanagedCallersOnly]` callbacks, `Gl.WebGLMode` translates shaders to GLSL ES 3.00, `BrowserPlayer` shares
  the OpenAL context and `PersistentStorage` keeps profiles/saves (`alis:`). The canvas fills the
  viewport with a *backing store* adjusted to `devicePixelRatio` (capped at 2×), resize and clicks in logical
  coordinates. Verified in headless Chrome (menu, match, wiki, input, audio, persistence, `F5`,
  DPR 1×/2× and resizing); native builds keep AOT and the desktop backend. Details in
  `../README.md` and `04-arquitectura-tecnica.md` §3.1.
- **Unique custom maps and decorations:** 12 campaign maps, 9 custom, 3 special and 1 Debug-only testing ground (25 layouts from 40×32 to 72×56; 24 public) with rivers, fords, islands with causeways, passes, oases, expanded nodes and 12 thematic procedural decorations per map (`tools/map_layouts.py` + `generate_terrain_assets.py`, 748 chunks); `MapLayoutTests` tests.
- **Clean HUD and confirmations:** the in-game bar only shows hero, help and audio (everything else lives in pause/keybindings); in-game Options hides resolution/display mode/Network and keeps the window when restoring values; exiting, abandoning, restarting, changing mission, loading, overwriting/deleting slots/profiles/progress or leaving a room request modal confirmation (`HudController.Confirm.cs`).
- **Full replicated interface:** main menu with emblem and title on an opaque plaque below the top strip, **Players** with multiple profiles, faction selector before the campaign (Spartans/Egyptians/Persians), campaign/mission selector, narrative loading, custom game with per-participant rows and detailed tactical map preview at map scale (textured terrain, grid, rules, scale, resources and bases), 5-tab options (Video/Audio/Game/Network/Controls), save/load with name and `F5`, network multiplayer for up to 4 players over `Alis.Extension.Network` (host/guest rooms, polling, chat and lockstep), chat and diplomacy (`TransferCommand`), HUD with wind/trapezoid minimap/pips/stars/banner, opaque tooltips clamped to the viewport, pause with save and restart, wiki and results. **460 UI BMPs** and 1181 EN/ES/FR keys; details in `12-interfaz-original.md`.
- **HUD without overlaps and pause without quick mission switching:** objectives/alerts, tips and event log occupy separate responsive columns (left, center and right) that recalculate when opened/closed without overlapping; the tip stays visible with the F12 log open. Tactical pause removes "Campaign" and the `M` key no longer opens quick mission switching (19 remappable actions).
- **Per-unit selection voices:** each of the **67 units** has its own short clip
  (`voice.unit.<id>`, 0.19–0.43 s) with a profile by faction/class/role; on selection it plays only
  sometimes (~50 %, heroes always try) with a global 2.4 s interval, 9 s per-unit cooldown and silence during narration; `AudioCatalog` gathers **289 clips / 289 WAVs** (83 unit cues + 123 narrations) and `GameAudioTests` covers catalog, duration and throttling.
- **Connected fortifications and wall towers:** regular buildings keep their front facade and walls, gates and towers use 4×32 connection sheets with 16 neighbor masks (straights, corners, crosses and end caps) and 2 states; gates open or close on demand (`ToggleGateCommand`, affecting pathfinding, physics, saving, `SimHash` and network) and the 3 wall towers (`watchtower`, `persian_watchtower`, `egyptian_watchtower`) are built on an own completed wall segment, replace it, house up to 4 units or artillery pieces with `GarrisonCommand` and fire volleys at visible enemies; `FortificationsTests` (5) and animation/HUD tests cover the flow.
- **Debug-only testing grounds:** Custom Game shows an extra map `[DEBUG]` (`The Testing Grounds`, 72×56, 8 slots) only in `Debug` builds; choosing Lacedaemonians, Persians or Egyptians places every building and unit of that faction, with crews and ships on water, abundant resources and all technologies/equipment unlocked, plus a free mode without opponents. In `Release` the catalog does not expose it; `TestingGroundsTests` (5) and `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction`.
- **Sample tests: 561/561 green** on `net8.0` and `net10.0` (includes data, trilingual localization, dialogues, fog, designer, game physics over `Alis.Core.Physic` (`SimPhysicsTests`), faithful economy, economic/adaptive AI and the 3 factions, campaigns/maps/skirmish, save/load with `SimHash`, multiple profiles, `PersistentStorageTests` 3, extended options, network multiplayer for up to 4 players, transfers, keyboard text input, audio, animations, particles/shadows, weather/fire, layout/resolution (`ScreenLayoutTests` 28), presets/quality (`GraphicsOptionsTests` 7, `TextureQualityTests` 2), art scale and directionality (`ArtScaleTests` 4), unique map layouts/decorations (`MapLayoutTests` 3), `RetrainingTests` 4, `EquipmentVisualTests` 5, `TestingGroundsTests` 5 and performance budget). The Network (**1151/1151**), `Alis.Core.Physic` (**4681/4681**), Translator (**180/180**), Dialogue (**151/151**) and `Alis.Core.Audio` (**693/693**, including `BrowserPlayerLoopSemanticsTests` 2) modules add their own suites; `Alis.Test` (**1010/1014**), `Alis.Core.Ecs.Test` (**3191/3191**) and `Alis.Core.Graphic.Test` (**1583/2196**, 613 skipped, with `GlWebGLModeTests` 5) cover viewport/resizing, `UiBatch.Transform`, `TextureUploader.Downscale`, contrast and `WorldEffectsTests` (9/9).
- **Mandatory AOT compatibility:** ALIS/AOT analyzers active in the game project and
  native publication `osx-arm64` (`dotnet publish -c Release -f net10.0 -r osx-arm64`) verified
  with no ALIS/IL diagnostics; native binary launched with a real screenshot. See D-16 and `04` §6.1.
- **Playable:** three factions (Lacedaemonians, Persians and Egyptians) and three complete missions
  (`thermopylae`, `persia`, `egypt`) with victory/defeat/restart, economy, construction,
  unit designer with variable cost and loot stock, training, research/crafting,
  repair, hunting, workshops with workers, stances, formations, heroes with abilities and
  revive, support units with statuses/area, fog of war, triggers/objectives, cancellable
  queue, circular minimap with markers, persistent profile and **clone of the original interface**:
  main menu, profile, campaign/mission selector, narrative loading, custom game,
  options, load, credits, multiplayer (room), tactical pause, help, F12 log, designer and
  results, **voiced and subtitled EN/ES/FR cinematics**, and **complete original audio**
  (10 adaptive tracks, 3 ambiences, 70 SFX, 206 voices = 83 unit cues + 123 narrations, persistent mixer
  and Audio tab) and **procedural animations** (165 frame
  sheets for units, buildings, tools, props and effects). Unit confirmations are
  non-linguistic formant cues; cinematic narration is spoken and subtitled in the
  three languages. The complete gap is in `11-enciclopedia-y-brecha.md`, screen details
  in `12-interfaz-original.md`, audio in `13-audio.md` and animations in
  `14-animaciones.md`.
- **Languages:** the game is in **English (default), Spanish and French**; `EN`/`ES`/`FR` buttons
  in the top bar and menu, `L` key (cycle English → Spanish → French) or variable
  `ALIS_RTS_LANG=en|es|fr`. Code, identifiers and assets are in English; documentation
  (this `docs/`) is in Spanish. Texts live in
  `src/Assets/Data/strings-{en,es,fr}.json` (1181 keys) and in the trilingual fields
  `{ "en": …, "es": …, "fr": … }` of `gamedata.json`/missions; dialogues in
  `campaign_dialogues.json`.
- **Phase 4 status:** basic faithful management (unit designer, variable cost, loot stock, workshops with workers, repair and hunting), 2D fog of war, hero abilities, statuses/area damage, all support units, selection groups/modifiers, manual weapon mode, **three playable factions** (Lacedaemonians, Persians, Egyptians) with their own missions, new triggers/objectives, queue with cancellation/refund, minimap with fog/markers, persistent profile and mission/pause menus. After the documentary encyclopedia, the adjusted order (faithful slots/storage, complete faction catalogs, building upgrades, machines/mounts/naval, campaigns/maps, worker AI, screens/saving, audio/art) is in `11-enciclopedia-y-brecha.md` §4 and in the backlog of `06`. Audio (F4-70…F4-72) is already implemented and validated.
- **Complete design coverage:** Phases 0–3 complete; Phase 4 (content and systems from the original:
  3 playable factions, unit designer, fog, full support, mounts, naval, campaigns) and
  **v1.0 completed** (98/101 tasks; the remaining 4 are F6 post-1.0): documented catalog of 3 factions, siege/crewing/naval/mounts, 12-mission campaigns, 0–8 player skirmish according to map capacity, economic/adaptive AI, save/load, options/remap, weather/fire, performance and release. Details in `06-hoja-de-ruta.md` and `15-lanzamiento-v1.md`.

### How to run and test

```bash
# From the Alis repository root
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0

dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0

# Web export (serve AppBundle over HTTP and open in a browser with WebGL2)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765
```

Game guide, controls and condensed architecture: [`../README.md`](../README.md).

---

## How to maintain this plan

1. **When finishing a task** from the roadmap: mark `[x]` in `06-hoja-de-ruta.md` and add a dated
   entry in `10-registro-de-progreso.md` (what was done, key files, tests).
2. **If the technical status changes** (new systems, files, test counts, data): update
   `02-estado-actual.md` and, if applicable, `04-arquitectura-tecnica.md` or `05-render-2d-y-assets.md`.
3. **If a design decision is made** (for example: isometric vs. top-down, limited loot weapon
   stock, number of missions): note it in `08-riesgos-y-decisiones.md` and adjust
   `03-diseno-juego.md`.
4. **If content is added or the JSON schema changes**: update `09-guia-de-datos.md`.
5. **New tests**: add them to the catalog in `07-plan-de-pruebas.md`.
6. The snapshot in this README (date, number of tests, current phase) is updated on every iteration.

> **Status notes:** the sample was renamed and moved to `alis.sample.ancient.wars.sparta/src`
> (namespace `Alis.Sample.Ancient.Wars.Sparta`); the `using` directives left outdated
> in `test/` were restored. The visible game name is **Ancient Wars: Sparta** in window,
> menu, loading, credits and bundle; credits cite **ALIS Engine - https://www.alisengine.com**.
> Code, ids and assets are in English and the game is trilingual English/Spanish/French
> (see `10-registro-de-progreso.md`).
