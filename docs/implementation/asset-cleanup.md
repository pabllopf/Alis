# Repository asset cleanup

## Summary

The repository was audited for tracked media, placeholder packs, documentation images and
generated test artifacts that are no longer referenced by samples, engine code, tests or build
configuration. The cleanup removed **1,212 tracked files (489.58 MB)**, reducing the tracked
working tree from about 1,484.79 MB to 995.21 MB while keeping every asset required at runtime or
by validation tests.

Remaining tracked assets: 3,190 files under `Assets/` (470.73 MB). The bulk of the remaining
volume is required source material: Ancient Wars: Sparta sprites/audio and its referenced sample
documentation (screenshots, trailers and original reference PDFs), native extension runtimes,
and the retained sample/engine asset packs.

## What was removed

| Category | Files | Size |
| --- | ---: | ---: |
| Generated test results and coverage artifacts (`TestResults*`, `coverage-results*`, `CoverageResults*`, `cov*`, `.trx`, `coverage*.xml`); `.gitignore` now also ignores these generated folders/files | 89 | 367.76 MB |
| Unretained files in `alis.sample.inefable` asset pack (868 of 894 files; 26 active assets remain) | 868 | 14.39 MB |
| Unused placeholder packs in non-game samples and tests (`logo.bmp`, `MONO_V5.bmp`, `FontSample.otf`, `tile000.bmp`, duplicate `app.bmp`/`app.ico`) | 119 | 40.62 MB |
| Individual unused legacy/replaced assets (legacy `font/mono.bmp` files, old screenshots, unused Engine Hub bitmaps, obsolete UI icons, unreferenced docs images) | 111 | 61.04 MB |
| Placeholder files in Network client sample asset folders (kept `app.ico`) | 25 | 5.76 MB |

Key per-sample/project cleanup details:

- **Inefable**: kept only the 26 assets loaded by `InefableDirector`/`Program` or referenced by the
  project icon configuration; removed the unused Town/Dungeon/UI/Place/Enemy/Item/Projectile/NPC/
  prefab/controller pack.
- **King Platform**: removed the unused legacy player animation tiles (`tile024`-`tile045` except
  the tiles actually loaded), `screenshot/screen_1.bmp`, `sprite/tilemap/sheet.bmp` and
  `font/mono.bmp`.
- **Tower Defense**: removed five unreferenced UI icons (`ui_air`, `ui_enemy`, `ui_sell`,
  `ui_target`, `ui_upgrade`).
- **Egg**: removed unreferenced legacy `Player/button.bmp`, `Player/clara.bmp`, `Player/yema.bmp`
  and `font/mono.bmp`.
- **Asteroid**: removed unreferenced `Enemy/alien.bmp`, `Logo/app.bmp` and `font/mono.bmp`.
- **Dino / Empty / Flappy Bird / Pong / Rogue / Snake**: removed legacy `font/mono.bmp`; also
  removed unused `dino_assets.bmp` (Dino), `soundtrack.wav` (Empty) and unreferenced Flappy Bird
  `src/Docs` screenshots.
- **Ancient Wars: Sparta**: removed the explicitly unused `font/mono.bmp` and unreferenced
  `src/docs/images/` marketing images; all screenshots, trailers, trailer audio stems and original
  reference PDFs linked from documentation were retained.
- **Engine**: removed unused `Resources/Hub_*.bmp`, `Logo/Hub_logo.bmp`, legacy
  `Logo/Engine_app.bmp`/`Logo/logo.bmp`, and the unused regular Font Awesome icon font. Kept all
  fonts/logos/Info.plist and app icon files referenced by code, packaging or tests.
- **Extension and module samples**: removed unreferenced placeholder asset packs; retained only
  files used by code, build/icon configuration or tests (for example Ui sample fonts, Glfw
  `tile000.bmp`, FFmpeg `sample.mp4`/`tile000.bmp`, Memory sample `app.bmp`/`app.ico`, and network
  client `app.ico` icons).
- **Tests**: removed unused placeholder asset folders that were only embedded incidentally by the
  shared asset-pack MSBuild target; retained every asset referenced directly by tests (for example
  Glfw/Sdl2/Sfml test assets, FFmpeg `horse.mp3`/`horse.ogg`, Audio `sample_1.wav`/`sample_2.wav`,
  and `2_Application/Alis/test/Assets/dino_assets.bmp`).
- **Docs**: removed unreferenced `docs/logo/` files; kept documentation images referenced by
  `readme.md`/`README.md`.

## Important retained assets

Several asset groups look unreferenced under a naive filename scan but are required by dynamic
loaders or exact-pack tests, so they were retained:

- `3_Structuration/Core/sample/Assets/` (`logo.bmp`, `tile000.bmp`, `MONO_V5.bmp`,
  `FontSample.otf`) — asserted by `GraphicValidator` and `MemoryValidator`.
- `alis.sample.beatemup` enemy animation sheets — built from `prefix + "_state.bmp"`.
- `alis.sample.city.builder` road textures — built from road type plus connectivity mask.
- `alis.sample.egg` cooked egg frames — built from egg type plus doneness stage.
- `alis.sample.survival` water tiles — selected by animated variant index.
- `alis.sample.ruinsoftartarus` button/keycap glyphs — built from `RuinsAssetCatalog`.
- `alis.sample.splitcamera` player frames — built from prefix/index patterns and asserted by
  asset count tests.
- `alis.sample.ancient.wars.sparta` cinematic voices and generated UI/equipment/fauna sheets — built
  from `cinematics.json`, game data and catalog conventions.
- `alis.sample.city.builder`, `alis.sample.infernal.protocol`, `alis.sample.rope.physics`,
  `alis.sample.space.simulator`, `alis.sample.survival` and `alis.sample.ruinsoftartarus` packs —
  covered by exact-count/complete-decode asset tests.
- `alis.sample.splitcamera`, `alis.sample.space.simulator` and `alis.sample.ruinsoftartarus`
  `font/mono.bmp` — explicitly loaded/asserted by tests or catalogs.
- `4_Operation/Graphic/sample/Assets/font/mono.bmp` — used by legacy `FontManager` sample examples;
  `tile000.bmp` is also loaded by the texture sample.
- `1_Presentation/Extension/Graphic/Ui/sample/Assets/Fonts/Jetbrains/JetBrainsMonoNL-Regular.ttf`
  — loaded by the Ui test suite via the sample folder path.

## Verification

- `dotnet build alis.sln -c Debug --no-restore`: **0 warnings, 0 errors**.
- All 20 game sample test projects pass on `net8.0` and `net10.0`.
- Engine test suite: **2,398 passed**.
- Affected extension/module test suites pass: Ui (10,527), Sdl2 (742), FFmpeg (1,779), Audio (697),
  Ecs (3,191), Memory (106), Data (921), GoogleAds (143), DropBox (111), GoogleDrive (110),
  Stripe (425), Updater (419), FileDialog (321 + 15 skipped), Dialogue (151), Translator (180),
  ProceduralDungeon (448), HighSpeedPriorityQueue (194), Profile (275), Security (198),
  Thread (216), Network (1,151), Ai.Agent (27) and Core (2).
- On macOS, `Alis.Core.Graphic.Test`, Glfw and Sfml tests must bypass the documented broken
  `StartupHook` with an empty `--settings` file. With that workaround Graphic (2,129 passed,
  613 skipped) and Glfw (621 passed) pass; Sfml passes 2,051 tests with 4
  `TextureWindowUpdateCoverageTests` failing on window creation in this headless environment.
- `2_Application/Alis/test` passes 1,014 tests with 4 skipped; the two pre-existing
  `ApplicationCatalogGeneratorTest` namespace assertions (expecting `Alis.Test.CatalogTestGame`
  while the generated type is `Alis.Test.Generator.CatalogTestGame`) are unrelated to assets.
