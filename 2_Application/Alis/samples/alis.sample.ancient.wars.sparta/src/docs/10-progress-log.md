# 10 — Progress log

Log of the plan's progress. Each entry states the date, what was done, key files/tests and the
next step. Concrete tasks and their checkbox live in `06-roadmap.md`.

<p align="center"><img src="screenshoots/06_options_video_fps.png" alt="Selectable FPS limit in Options → Video." width="760"><br><sub>Selectable FPS limit in Options → Video.</sub></p>


<p align="center"><img src="screenshoots/17_gameplay_diplomacy.png" alt="In-game diplomacy with a dedicated modal panel." width="760"><br><sub>In-game diplomacy with a dedicated modal panel.</sub></p>


Overall progress as of the latest date: **98 tasks done · 3 pending (post-1.0)**
(F0: 8/8 · F1: 12/12 · F2: 7/7 · F3: 7/7 · F4: 53/53 · F5: 10/10 · F6: 1/4).

---

## 2026-12-20 — Initial implementation (Phases 0–3 and Phase 4 foundation)

Project then in `samples/alis.sample.rts` (now renamed, see next entry).

- **Phase 0 — Engine:** `PointerState` in `Context.Pointer`; macOS mouse to window coordinates
  with drags/middle button; UI overlay `UiBatch` + `BitmapFont` (embedded 115-glyph atlas) +
  `UiRenderer` + `Context.Ui`; sprite ordering by `Sprite.Depth`; fix for `Sprite` culling;
  frame capture to BMP; extra keys polled. New tests in
  `2_Application/Alis/test` and `test/Ui/UiBatchTests.cs`; culling tests updated.
- **Phase 1 — Simulation:** `gamedata.json` + `mission_thermopylae.json` with validation; `SimWorld`
  with fixed tick, 16 commands and 14 events; `MapGrid` + A* `Pathfinder` with budget; movement
  and separation; economy (chopping, farms/mines with slots, construction, queues); research, one-time crafting
  and equipment; loot; combat (damage matrix, stances, leash, siege); hero with XP/levels and
  War Cry; piper aura; famine; objectives and victory/defeat; wave AI; `SimHash` and
  deterministic replay.
- **Phase 2 — Vertical slice:** chunked map, camera with anchored zoom and limits, selection
  (click/box/double click), full HUD (resources with rates, objectives, notices, minimap, selection,
  commands, tooltips, help, debug, mission end), placement with ghost, pause and
  speeds, visual automation (`ALIS_RTS_DEMO`, `ALIS_RTS_SHOT`).
- **Phase 3 — Combat and army:** psiloi/perioeci/hoplite, barracks and archery range, equipment with slot
  cycling, loot and auto-looting, stances/formations, Leonidas, piper, ram, arrows,
  health/construction bars, debris.
- **Data/art:** `docs/scripts/macos/generate_assets.py` generates the mission, 102 terrain chunks and the
  unit, building and prop sprites (56 BMP). Sample `README.md` with guide and architecture.
- **Verification:** 117/117 sample tests on `net8.0` and `net10.0`; real run with screenshots
  (cover, economy demo, pass battle). `0` Debug compilation errors.
- **Issues resolved during implementation:** sprite culling discarded the outer half of the screen
  (incorrect half-extent); `Sprite.Render` duplicated the position offset
  relative to size (world scale adjusted to 1.0 and `32·zoom` px/tile); traffic jam from
  overly strong separation (limited to 0.03 tiles/unit/tick); `AttackTimer` was not
  decremented (blocked target re-acquisition); the embedded JSON required enabling
  `System.Text.Json` reflection; gold/people nodes needed loot counting from fixed
  enemy units (any non-worker/non-siege unit leaves a corpse).

## 2026-12-20 — Project rename and test repair

- The sample moved to `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` with the project in
  `src/Alis.Sample.Ancient.Wars.Sparta.csproj` and the tests in
  `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`; namespaces
  `Alis.Sample.Ancient.Wars.Sparta[.Game.*]`. Change made outside this iteration.
- The rename left several `using` directives in `test/` outdated (`CS0246` errors: `Unit`,
  `Formation`, `UiTextAlign`, `Color`, `SimWorld`…). The missing `using` directives were restored in
  `test/Ai/*`, `test/Sim/*`, `test/Data/*`, `test/Ui/*`, `test/Presentation/*`.
- **Verification:** `117/117` on `net10.0` and `net8.0`; Debug build (`0` errors); real launch
  and capture with `ALIS_RTS_SHOT` using the renamed binary.
- **Note:** sprites folders unrelated to the current game appeared in `src/Assets/Sprites/` (`UI`,
  `Enemys`, `Town`, `Dungeons`, `Items`, `NPCs`, `Pets`, `Places`, `Players`, `Projectiles`,
  `Company`, `Lights`; ~580 BMP) and `src/Assets/Sounds/{Effect,Extra,MainMenu,PauseMenu}`. The code does not
  reference them; they are left untouched and their review is noted as task F4-83.

## 2026-12-20 — Living plan in `src/docs/`

- Created the documentation for the complete plan of the **2D** game: vision and scope, analysis of the
  reference (original manual in `docs/original_game/` + Wikipedia article) with translation of
  each system to 2D, current code status, GDD, technical architecture, 2D rendering and assets, roadmap
  with checkboxes, test plan, risks/decisions, data guide and this log.
- Roadmap created with 34 completed tasks (F0–F3) and 67 pending (F4: 53, F5: 10, F6: 4).
- **Recommended next step:** F4-90 (Shift/Ctrl/Alt modifiers in the engine) → F4-01/F4-02/F4-03
  (unit designer with variable cost and limited loot stock with transport) → F4-30 (2D fog
  of war) → F4-20/F4-21 (playable Persians and Egyptians).

## 2026-12-20 — Bilingual localization (EN/ES) and code in English

- **Tasks:** F4-66 completed (marked in `06-roadmap.md`). Language persistence
  in options is noted for F5-02.
- **What was done:**
  - Localization core: `Game/Localization/LocalizedText.cs` (`{ en, es }` with resolution and
    fallback) and `Game/Localization/Loc.cs` (`Language`, `Current`, `SetLanguage`, `Toggle`,
    `Loc.T(key, args)`, `HasKey`, embedded EN/ES tables). English default/fallback; codes
    `en`/`es`; unknown key → `!key`.
  - UI tables in `Assets/Data/strings-en.json` and `strings-es.json` (238 keys each):
    HUD, command card, equipment, help, tips, notices, costs, statuses, stances,
    formations, damage, armor, mission-end reasons.
  - `gamedata.json` and `mission_thermopylae.json` converted to bilingual texts (factions, equipment,
    technologies, buildings, units, mission, briefing, players and objectives).
    `docs/scripts/macos/generate_assets.py` now emits the mission with `{ en, es }` objects.
  - Validation (`GameDatabase.Validate`/`ValidateMission`) with messages in English and requiring
    both languages in data/mission texts.
  - Simulation and presentation without literals: `AlertEvent` stores key + arguments and resolves
    `Text` when read; `MissionEndedEvent` stores reason key; `RtsGame` and `HudController`
    emit keys, tooltips, help texts and placement reasons (`MapGrid.PlacementErrorKey`).
  - Hot language switching: `ES`/`EN` button in the top bar, `L` key and variable
    `ALIS_RTS_LANG=en|es`; HUD notifications are localized when drawn.
  - Code, comments, validation messages and test messages translated to English; documentation
    (`src/docs/` and `src/README.md`) remains in Spanish.
- **Key files:** `Game/Localization/*`, `Assets/Data/strings-*.json`, `Assets/Data/gamedata.json`,
  `Assets/Data/mission_thermopylae.json`, `Game/Data/*`, `Game/Sim/*`, `Game/Ai/AiDirector.cs`,
  `Game/Missions/MissionRuntime.cs`, `Game/Presentation/HudController.cs`, `Game/RtsGame.cs`,
  `Program.cs`, `docs/scripts/macos/generate_assets.py`, `test/Localization/LocTests.cs` and adjusted tests.
- **Tests:** 117 → **125** (8 new in `LocTests`: EN=ES keys with no empty values, language switching and
  formatting, unknown key/language with fallback, `Toggle`, `LocalizedText`, `AlertEvent` when
  read and bilingual texts for all data/mission). Green on `net10.0` and `net8.0`.
- **Manual verification:** Debug build with no errors; real captures with `ALIS_RTS_DEMO=1` and
  `ALIS_RTS_SHOT` in English (default) and in Spanish (`ALIS_RTS_LANG=es`), with localized HUD, help,
  command card and construction bars.
- **Issues / decisions:** the `strings.en.json`/`strings.es.json` resources collided with the SDK's
  satellite `.resources`; they were renamed to `strings-en.json`/`strings-es.json` (D-13).
  An explicit `EmbeddedResource` for data was added in the sample `.csproj`.
- **Next step:** F4-90 (Shift/Ctrl/Alt modifiers in the engine) and then F4-01/F4-02/F4-03
  (unit designer with variable cost and loot stock), as the backlog already marked.

## 2026-12-20 — Faithful management, fog, hero, support, statuses and groups

- **Tasks:** F4-01, F4-02, F4-03, F4-04, F4-05, F4-06, F4-10, F4-11, F4-30, F4-31, F4-32, F4-34, F4-61 and F4-90 completed. F4-33 and F4-62 partial. F4-07/08/09/20/21 and the rest of F4/F5/F6 pending.
- **What was done:**
  - **Management:** modal unit designer (3 slots, variable cost/time, stock, validation); `LootStock` per equipment with saving/consumption and researched fallback; workshops with workers (1×/1.5×); repair with wood + auto-repair; `hunt` nodes with `HuntCommand`, food drop-off and `p_hunt.bmp` sprite; Tab/idle counter.
  - **Advanced combat:** manual weapon preference (V); `HeroSkillDef` with 6 abilities and choice on level-up; hero revive with cost at the main building and `DefeatOnHeroDeath`; temporary statuses (poison, burn, blindness, slowing, armor break, damage buff, regeneration); generic support abilities (heal, area, blindness/burn, armor/poison, heal+summon, vision pulse) and Lacedaemonian `sanador` unit.
  - **Fog and input:** `VisibilityGrid` per player, vision by units/buildings (`sight` in data), acquisition/click limited by visibility, world overlay and minimap; `KeyModifiers` in the engine (macOS/Linux/Win32) and `Context.Modifiers`; Shift/Ctrl selection, same type, Alt for health bars, Ctrl+1-9 groups with clickable bar.
  - **Engine:** `KeyEventInfo.Modifiers`, `IModifierKeySource`, `Context.Modifiers`; engine tests for modifiers.
- **Key files:** `Game/Sim/{UnitDesigner,VisibilityGrid,StatusEffects,SimWorld.Statuses}.cs`, `Game/Presentation/SelectionGroups.cs`, `Game/Game/Data/GameDatabase.cs`, `Game/Sim/*`, `Game/RtsGame.cs`, `Game/Presentation/{HudController,ViewSync,SelectionState}.cs`, `Assets/Data/{gamedata,mission_termopilas,strings-*}.json`, `docs/scripts/macos/generate_assets.py`, `test/Sim/{UnitDesignerTests,ManagementTests,FogOfWarTests,HeroSkillTests,SupportAbilityTests,ReviveHeroTests}.cs`, `test/Presentation/SelectionGroupsTests.cs`, engine in `6_Ideation/Fluent`, `4_Operation/Graphic`, `2_Application/Alis`.
- **Tests:** 125 → **157** (12 new in data/localization adjustments + 32 for management, fog, hero, support, statuses, groups and combat). Green on `net10.0` and `net8.0`; 47 filtered engine tests on `net8.0`.
- **Manual verification:** Debug build of the sample and captures with `ALIS_RTS_DEMO=1`/`ALIS_RTS_SHOT` (final visual review of the new overlays pending).
- **Issues / decisions:** workshops require a worker and validation guarantees it; hunt nodes are added to the generated mission (5 nodes); the fallen hero state is stored in `PlayerState.FallenHeroes` for hashes and mission.
- **Next step:** add the support units of Persians/Egypt and playable factions (F4-20/F4-21), triggers/objectives/campaigns (F4-40…F4-45), economic/military AI (F4-50…F4-53), full UI (F4-60/F4-62…F4-65), audio and Phase 5.

## 2026-12-20 — Triggers, playable factions, missions, queue and profile

- **Tasks:** F4-20, F4-21, F4-33, F4-40, F4-41, F4-62 and F4-64 completed (F4-34 and F4-32 already were). Partial: F4-22, F4-23, F4-42, F4-43, F4-45, F4-63, F4-65, F5-02.
- **What was done:**
  - **Missions:** `TriggerDef` (time, areaEntered, unitKilled, buildingDestroyed, objectiveState; actions spawnUnits, message, reward, addObjective, completeObjective, endMission), KillHero/SurviveTime/Escort/CaptureArea objectives and sequential chains; kill/destruction counters; full validation.
  - **Factions:** Egyptians added; Persians and Egyptians playable with their own buildings (pen, refinery, scriptorium, Persian temple; Pharaoh's palace, oasis, gold sieve, Egyptian barracks/archery range, house of knowledge, Egyptian temple), heroes Xerxes and Inaros with abilities, and all support units (Mystery, Fire Acolyte, Healer, Horus, Anubis, Bastet) with generated sprites. Three missions (`thermopylae`, `persia`, `egypt`), catalog, mission menu (M) and `ALIS_RTS_MISSION`.
  - **UI/feedback:** queue cancellation with resource/stock refund and buttons in the building panel; alerts with position, minimap pings, objective markers, idle-worker dots, clickable notifications to jump the camera, order markers in the world and contextual cursor hints.
  - **Profile:** `ProfileStore` JSON with language, last mission, completed missions and volumes; pause menu (Esc) with resume, missions, language and exit; the won mission is marked as completed.
  - **Key files:** `Game/Missions/{MissionRuntime,MissionCatalog}.cs`, `Game/Missions/*`, `Game/Persistence/ProfileStore.cs`, `Game/Data/{Definitions,GameDatabase}.cs`, `Game/Sim/*`, `Game/Presentation/HudController.cs`, `Game/RtsGame.cs`, `Assets/Data/{gamedata,mission_*.json,strings-*}.json`, `Assets/Sprites/*`, `docs/scripts/macos/generate_assets.py`, `test/Sim/{MissionTriggerTests,QueueAndFeedbackTests}.cs`, `test/Missions/MissionCatalogTests.cs`, `test/Persistence/ProfileStoreTests.cs`.
  - **Tests:** 157 → **170** (13 new) on `net10.0` and `net8.0`.
  - **Manual verification:** Debug build and real launch with capture for `ALIS_RTS_MISSION=persia` and `ALIS_RTS_MISSION=egipto` (no errors); final visual review pending.
  - **Issues / decisions:** the AI of the new missions reuses the wave director with the enemy faction's barracks; sequential objectives only chain with other prior sequential objectives; the new missions share the pass map (F4-45 partial).
- **Next step:** economic/military AI by workers (F4-50…F4-53), machines/mounts/walls/naval (F4-35…F4-39), campaigns and custom maps (F4-42/F4-45), full screens (F4-60/F4-63), audio (F4-70…F4-72), saving (F5-01), options (F5-02) and release polish (F5-03…F5-10).

## 2026-12-20 — Integration of the documentary encyclopedia and adjusted plan

- **Source:** added `src/docs/original_game/Ancient_Wars_Sparta_Documentary_Encyclopedia.pdf`
  (48 pp., edition 2026-12-20). Its documentary content was extracted (without copying texts, art or
  audio) and compared with the real code state and the plan.
- **New document:** `docs/11-encyclopedia-and-gap.md` with synthesis of the source (modes,
  interface/controls, exact economy and slots, faction catalogs, designer/loot, heroes and
  veterans, machines/mounts/defenses/naval, environment, campaigns 9/8/9 with 13 titles, audio and
  sources), inventory of what we already have, detected deviations and **detailed gap matrix
  + next steps adjusted into 7 steps (Step 0 to Step 6)**.
- **Findings that change the plan:**
  - Documented slots: Spartan farm 3 (today 2), Egyptian sieve 4 (today 3), pen 2, oasis 4,
    refinery 3; warehouses per race; fix in F4-07/F4-08.
  - Support: Mystery belongs to Sparta (Oracle), Healer and Fire Acolyte to Persia, Horus/Anubis/
    Bast to Egypt; today they are provisionally in other factions (reassign).
  - Base classes: Spartiate and Mighty Nadsez documented; `perieco` maps to Spartiate.
  - Only Leonidas and Xerxes are confirmed as playable heroes; Inaros is our own addition (D-15).
  - 6-level heroes and 3-level veterans; two-handed weapons incompatible with a shield;
    loot selling at half value (individual or lots of 5).
  - Campaigns: 26 documented positions (9/8/9), 13 titles; keep 3–5 per faction as minimum
    v1.0; custom maps and skirmish pending.
- **Updated documents:** `01-reference-analysis.md` (source and real coverage matrix),
  `02-current-status.md` (rewritten with the real state at 170 tests and three factions),
  `03-game-design.md` (validity notice + annex 14 with encyclopedia adjustments),
  `06-roadmap.md` (tasks annotated with documented details + backlog and next step
  adjusted), `07-test-plan.md` (future test priorities), `08-risks-and-decisions.md`
  (D-06 updated, D-14 documentary reference, D-15 own Inaros, scope/evidence risk),
  `09-data-guide.md` (current schema notice and planned fields), `docs/README.md` (index and
  snapshot). No code changes in this iteration: **170/170 tests remain green**.
- **Next step:** Step 0 of `11` (fix slots, reassign support, rename classes, register
  D-15), then F4-07/F4-09/F4-01-03 and complete the Persia/Egypt catalogs before siege/naval,
  campaigns, AI and screens.

## 2026-12-20 — Execution of the adjusted plan: faithful management, equipment, veterans, AI and orders

- **Completed tasks:** F4-07, F4-08, F4-09, F4-22, F4-52, F4-65 (F4-50/51/53 partial; Step 0 applied).
- **What was done:**
  - **Data/encyclopedia:** farm 3 slots and Egyptian sieve 4; Mystery moved to the Lacedaemonian Oracle, Healer to the Persian healer's hut and Persian temple renamed Ritual Hall (Acolyte only); middle class `perieco` renamed Spartiate; Egyptian Mighty Nadsez added with sprite.
  - **Warehouses (F4-07/F4-08):** `storageResource` per resource; Spartan Warehouse (gold/wood) + Granary (food); Persia/Egypt with main center for gold (600) and separate wood/food warehouses (+250); drop-off chosen by resource; Persian/Egyptian missions with initial warehouses; HUD with caps per resource.
  - **Upgrades and requirements (F4-09):** `UpgradeBuildingCommand` with cost/time, definition and sprite change, `BaseDefId` for objectives; chains Acropolis→Palace, Pharaoh's House→Pharaoh's Palace, Fire Altar→Sanctuary (aura 1.10→1.15), Camel Corral→War Animal Farm; `RequiresBuilding` (siege workshop requires barracks) and upgrade button/progress; construction palette pagination.
  - **Equipment (F4-01/02/03):** `twoHanded` and `value` in equipment; two-handed weapons incompatible with shield (designer/equipping); `SellLootCommand` and x1/x5 buttons in the designer (half value).
  - **Heroes/veterans:** heroes up to level 6 with bounded skill choices; veterans 1–3 for ordinary warriors with +8 % health/damage per rank and notice.
  - **AI (F4-50/52):** easy/normal/hard profiles (income, waves, cadence, cap); optional economic mode with workers that train, build warehouses/farm/mine/barracks, assign slots and gather without magical income.
  - **Orders/feedback (F4-65):** `PatrolCommand`/Patrol button; `MoveCommand.Queue` with Shift+right click and queued destinations; clickable F12 event log; F5–F12 keys in the engine.
  - **Engine:** added F5–F12 to `GraphicManager.allKeys`.
- **Tests:** 170 → **186** (Breakdown: new StorageTests 3, UpgradeTests 4, AiEconomyAndDifficultyTests 2, VeterancyTests 2, OrdersTests 2, UnitDesignerTests +2, MissionCatalogTests +1; Economy/Data/Loc adjustments). Green on `net10.0` and `net8.0`.
- **Verification:** Debug build 0 errors; sample suite 186/186 on both TFMs; filtered engine tests for keys/modifiers green (final capture after these changes still pending).
- **Next step:** F4-35/F4-37/F4-38 (crewed machines, stationary, walls/gates/traps), F4-36/F4-39 (mounts and naval), F4-42…F4-45 + F4-63/F5-01 (campaigns, skirmish, maps, screens, saving), F4-50/51/53 (adaptive and default AI), audio/art and F5 release.

## 2026-12-20 — Fix of macOS mouse events and HUD overlays

- **Problem:** keyboard worked but mouse click, wheel, selection and buttons did not respond.
- **Root cause (engine):** `MacNativePlatform.UpdateMousePosition` treated the return of
  `locationInWindow` as a pointer when it is an `NSPoint` by value; the pointer got stuck at
  `(0, height)`, over the bottom HUD bar. In addition, `PollEvents` only processed one event per
  frame (movement queued clicks), the wheel overwrote the delta and `MacWindow.GetFrame`
  repeated the same struct error.
- **What was done:**
  - `MacNativePlatform`: position read with `objc_msgSend_NSPoint`; `PollEvents` drains motion,
    drag and wheel and stops after one button/key transition per frame to preserve
    press edges; the wheel accumulates deltas between events.
  - `MacWindow.GetFrame` delegates to `ObjectiveCInterop.GetWindowFrame`.
  - Sample: `HudController.HandleClick` synchronizes the pressed position for the minimap; `IsPointerOverHud`
    includes all HUD regions (objectives, notices, F12 log, groups…); right click and minimap drag
    are blocked by modal overlays; Esc and click close help; the top bar buttons are no longer
    covered by the help panel.
- **Verification:** real run on macOS moving the cursor with `CGWarpMouseCursorPosition` (the
  pointer follows the correct window coordinate); Debug build with no errors; **186/186** sample
  tests on `net10.0` and `net8.0`; **36** engine pointer/event tests; **41 + 23**
  macOS platform tests (with runsettings without hook due to the known `StartupHook` failure); real captures
  of `thermopylae`, `persia` and `egypt` without exceptions.
- **Next step:** the backlog of `11`/`06` continues (siege, mounts, naval, campaigns, screens and saving).

## 2026-12-20 — AOT compatibility requirement and reflection-free data loading

- **Added requirement (D-16):** the game must be published with `PublishAot` without dynamic reflection or
  reflective serializers; the ALIS analyzers (`ALIS001`–`ALIS010`) and the .NET AOT analyzer must have
  zero errors and every release must verify the native binary.
- **What was done:**
  - **Sample:** new `Game/Core/JsonRead.cs` and `Game/Data/GameDataJson.cs` based on
    `JsonDocument` for `GameDatabase` and missions; `Loc` reads the tables with `JsonDocument`;
    `ProfileStore` reads with `JsonDocument` and writes with `Utf8JsonWriter`; the switches
    `JsonSerializer.IsReflectionEnabledByDefault` and `JsonOptions`/`DefaultJsonTypeInfoResolver` were removed.
  - **Resources:** `GameDatabase.ReadEmbeddedResource` uses `AssetRegistry` from the generated `assets.pack`
    (no `Assembly.GetManifestResource*`); the duplicate `EmbeddedResource` for
    `Assets/Data/**/*.json` was removed.
  - **Game project:** `RunAnalyzersDuringBuild=true` and `EnableAotAnalyzer=true` so that ALIS and AOT
    diagnostics (`ALIS007`, etc.) are build errors.
  - **Engine:** `Component.ResetForTests` recreates factories with saved generic delegates (no
    `MakeGenericType`/`Activator`), `WebAssemblyPlatform` uses `Enum.GetValues<TEnum>()` on modern .NET
    and the aggregate project `Alis.csproj` allows `unsafe` blocks for the generated COM interop of
    `WindowsPlayer`.
- **Verification:** Debug build `net10.0` with no ALIS/IL errors; **186/186** sample tests on
  `net8.0` and `net10.0`; **84** filtered component registry tests in `Alis.Core.Ecs.Test`
  green; `dotnet publish -c Release -f net10.0 -r osx-arm64` completed; the native binary
  `publish/Alis.Sample.Ancient.Wars.Sparta` launched with `ALIS_RTS_MISSION=egipto`, `ALIS_RTS_DEMO=1`
  and generated a 14,745,654-byte BMP capture without exceptions.
- **Next step:** keep the AOT rules in all new content and continue the backlog of
  `11-encyclopedia-and-gap.md`.

## 2026-12-20 — Clone of the original interface and own procedural art

- **Completed task:** F4-63 (screens and interface); F4-44/F4-43 remain partial (the nine custom maps reuse the three mission templates and the campaigns still have one playable episode per faction).
- **What was done:**
  - **Engine:** `UiBatch` supports `BackgroundImage` and `Image` with tint and layer; `UiRenderer` adds an image shader, texture cache and background → solids/lines → images → text order; image command tests.
  - **Own art:** `docs/scripts/macos/generate_ui_assets.py` generates 119 BMPs in `Assets/Sprites/UI/ui_*.bmp` (menu/campaign backgrounds, three loading illustrations, emblem, minimap ring, resource/command/stance/formation/equipment icons and portraits derived from the own sprites).
  - **Screens:** `FrontEndCatalog`/`GameScreen` and `RtsGame` incorporate main menu, profile, campaign/mission selector with illustration/story/difficulty, narrative loading, custom game with the 9 documented maps, options (video/audio/game/controls), load, credits, multiplayer room, tactical pause, help, F12 log and results. `HudController` is split into partials (`FrontEnd`, `Skin`, `Overlays`) with `UiTheme`/`UiAssets`; the HUD becomes a top bar with hero/shortcuts/speed/resources, objectives and notices, circular minimap, portrait/stats/equipment/experience/queue, group portraits and 4×3 command grid; bottom designer; selection with green ring.
  - **Profile/options:** `PlayerProfile` adds name, difficulty, always-visible health bars, brightness, camera speed and quality; `ProfileStore` persists them with the AOT-safe parser. `ALIS_RTS_SCREEN` allows capturing each screen.
  - **Texts:** 429 bilingual EN/ES keys (previously 300) with parity checked by `LocTests`.
- **Verification:** build with no ALIS/IL errors; **190/190 sample tests** on `net8.0` and `net10.0`; real captures of `main`, `profile`, `campaign`, `loading`, `custom`, `options`, `load`, `credits`, `multiplayer`, `game`, `pause` and `designer` (visually reviewed); AOT publication `osx-arm64` with no ALIS/IL diagnostics and launch of the native binary with a capture of the campaign screen (`ALIS_RTS_SCREEN=campaign`).
- **Next step:** continue systems from the original (machines/crew, mounts, defenses/naval, campaigns/maps), real saving F5-01, remap F5-07 and audio/animations.

## 2026-12-20 — Soundtrack, SFX, voices, ambiences and reusable audio system

- **Completed tasks:** F4-70, F4-71 and F4-72 (audio from the original; without copying OST/voices).
- **What was done:**
  - **Engine (`Alis.Core.Audio`):** new `AudioMixer` (master/music/ambience/effects/voices buses with volume and *mute*), `AudioClip`, `AudioLibrary`, `AudioEngine` (voice pool over `IPlayer`, handles, cooldowns, instance limit, priority stealing, positional `smoothstep` attenuation, loop refresh, fault tolerance) and `MusicDirector` (music states with 0.8 s crossfade and retry). 10 new tests in `4_Operation/Audio/test/AudioEngineTests.cs`; module suite **691/691** on `net8.0`.
  - **Own sound art:** `docs/scripts/macos/generate_audio_assets.py` (standard Python, deterministic) synthesizes **166 base WAVs (~21 MB)** in `Assets/Audio/{Music,Ambience,Sfx,Voice}`: 10 tracks (menu, campaign, 3 loading tracks per faction, calm, tension, war, victory, defeat), 3 ambiences (coast/desert/Nile) and 70 SFX + 83 unit formant voices. Karplus-Strong synthesis, additive tables for horns/auloi/flutes/choirs/basses, membrane drums, inharmonic metals and formant voices; circular/seamless loops.
  - **Sample integration:** `Game/Audio/AudioCatalog.cs` (289 clips with bus/gain/cooldown/priority) and `Game/Audio/GameAudio.cs` (facade). `RtsGame.UpdateAudio` adapts music by screen and **combat heat** (calm/tension/war with hysteresis), starts per-mission ambiences, stops ambience on pause and plays SFX for simulation events (attacks, projectiles, kills, construction, destruction, technology, crafting, wave, objectives, alerts, looting). Selection/order/economy/combat sounds, confirmation/attack/selection voices by faction and visible activity (chopping/mine/farm/firing/crackling fire).
  - **Interface and options:** **Audio** tab with 5 sliders (master/music/ambience/effects/voices), 5 mutes per category, "Test audio" and note; `N` key and speaker button in the HUD top bar (`ui_i_sound/mute/audio.bmp` icons, 207 UI BMPs); clicks/confirmations/cancellations/tabs/sliders on screens and HUD. `PlayerProfile` adds `MasterVolume`, `AmbienceVolume`, `VoicesVolume`, `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted` (plus the previous ones), persisted and normalized in `ProfileStore` with legacy profile compatibility.
  - **Texts:** 439 bilingual EN/ES keys (+10) with parity in `LocTests`.
  - **Automation:** `ALIS_RTS_NO_AUDIO=1` (silent mode without players) and `ALIS_RTS_OPTIONS_TAB=1` to capture the Audio tab.
- **Key files:** `4_Operation/Audio/src/{AudioMixer,AudioClip,AudioLibrary,AudioEngine,MusicDirector}.cs`, `4_Operation/Audio/test/AudioEngineTests.cs`, `src/Game/Audio/{AudioCatalog,GameAudio}.cs`, `docs/scripts/macos/generate_audio_assets.py`, `src/Assets/Audio/**`, `src/Game/Persistence/{PlayerProfile,ProfileStore}.cs`, `src/Game/RtsGame.cs`, `src/Game/Presentation/{HudController.FrontEnd,HudController.Skin,HudController.Overlays}.cs`, `test/Audio/GameAudioTests.cs`, `test/Persistence/ProfileStoreTests.cs`, `docs/13-audio.md`.
- **Tests:** 190 → **194** in the sample (4 new: legacy profile + 3 from `GameAudioTests`), green on `net8.0` and `net10.0`; 681 → **691** in `Alis.Core.Audio.Test`.
- **Verification:** build with no ALIS/AOT errors; reviewed captures of Options→Audio in English and Spanish and of the menu in Spanish; AOT publication `osx-arm64` (~26 MB binary) and native launch with active audio capturing `main` and `options`; in a real run two simultaneous `afplay` processes were observed (music + ambience) with the correct effective volume and none remained alive after exiting cleanly.
- **Issues / decisions:** D-18 (own audio + reusable module); the legacy WAVs in `Assets/Sounds/` are still unused; the process backend is kept behind `IPlayer`; at that point there was no spoken voice-over (current cinematics add EN/ES/FR narration + subtitles).
- **Next step:** continue systems from the original (machines/crew, mounts, defenses/naval, custom campaigns/maps), real saving F5-01, remap F5-07 and art/animations.

## 2026-12-20 — UV sheet animation system for units, buildings, tools and effects

- **Completed task:** F4-81 (frame animations); F4-91 remains partial (UV rect in `Sprite`
  implemented, shader tint pending). F4-82 advances with impacts/smoke/fire/auras/statuses.
- **What was done:**
  - **Engine (`Sprite`):** UV region (`UvOffsetX/Y`, `UvScaleX/Y`, `SetUvRect`, `ResetUvRect`,
    `SetSheetFrame`), shader with `uvOffset`/`uvScale` compatible with `flip` and visible size based
    on the frame (a 32×32 cell in a 192×192 sheet still occupies one tile). 4 new
    `SpriteUvAnimationTests` tests.
  - **Sample system:** `Game/Presentation/Animation/SpriteAnimation.cs` with
    `SpriteAnimationClip`, `SpriteAnimationPlayer` (loop, one-shot, real dt, UV application) and
    `AnimationLibrary` (units 6×6: idle/walk/attack/work/death/cast; buildings 4×2: idle/active;
    construction/props/water/arrow 4×1; `fx_world.bmp` atlas 4×24 with 21 effects).
  - **Procedural art:** `docs/scripts/macos/generate_animation_assets.py` generates **134 BMP sheets (~31 MB)**:
    24 units (humanoids with weapons/tools/shields/crests, 48×32 ram and panther),
    34 buildings (waving faction banner, torches/braziers, chimney smoke, forge with
    sparks, crops/animals, oasis with ripples, mines with lantern/gleams, arrows in archery
    ranges, barracks and sanctuaries), `p_construction_sheet`, `p_tree/p_gold/p_hunt/p_water/p_arrow_sheet` and
    `fx/fx_world.bmp` (slash, thrust, chop, mine, hammer, hoe, block, impact, dust, smoke, fire,
    heal, poison, burn, stun, armor_break, aura, bow and carry_wood/gold/food bundles).
  - **`ViewSync`:** animated views for units, buildings, nodes, coast water and arrows;
    clip selection by state/`AttackWindup`/casting; effects synchronized with frame 2 of
    attack/work; death animations on receiving `UnitDiedEvent`; transient effects (72 max.)
    and keyed attachments for bundles, statuses, auras, smoke (<55 % health) and fire (<28 %); building collapse
    with dust/impact/smoke/fire. The HUD adds a pulsing selection ring and a hit flash
    (`HitFlash`).
  - **Event integration:** `UnitDiedEvent` → `AddUnitDeath`; `StatusAppliedEvent` →
    `AddStatusEffect`; `AreaDamageEvent`, construction placed/completed/destroyed, queue spawn and
    abilities (`NotifyCast`) → effects.
- **Key files:** `2_Application/Alis/src/Core/Ecs/Components/Render/Sprite.cs`,
  `2_Application/Alis/test/Core/Ecs/Components/Render/SpriteUvAnimationTests.cs`,
  `src/Game/Presentation/Animation/SpriteAnimation.cs`, `src/Game/Presentation/ViewSync.cs`,
  `src/Game/Presentation/HudController.cs`, `src/Game/RtsGame.cs`,
  `docs/scripts/macos/generate_animation_assets.py`, `src/Assets/Sprites/**/*_sheet.bmp`,
  `src/Assets/Sprites/fx/fx_world.bmp`, `test/Presentation/AnimationTests.cs`, `docs/14-animations.md`.
- **Tests:** 194 → **199** in the sample (+5 from `AnimationTests`), green on `net8.0` and
  `net10.0`; 4 new `Sprite` UV tests in `Alis.Test` (25/25 filtered sprite tests); 691/691
  audio without regressions.
- **Verification:** build with no ALIS/AOT errors; real captures of the moving demo
  (frames 90/150/220) reviewed with animated units, farm with banner/crops,
  water ripples and combat; `SimHash`/determinism intact (presentation only); AOT publication
  `osx-arm64` (~26 MB binary) and native launch with captures of `main`, `options` and the moving
  demo (active audio, no exceptions or leftover `afplay` processes).
- **Issues / decisions:** D-19 (procedural UV sheets; no bones or subframes; no shader tint
  yet). The engine's previous `Animator` was not modified; the sample player uses
  `Sprite.SetSheetFrame` and does not reload textures per frame.
- **Next step:** continue systems from the original (machines/crew, mounts, defenses/
  naval, custom campaigns/maps), real saving F5-01, remap F5-07 and expand sheets/animations
  when those mechanics exist; shader tint F4-91.

---

## Template for new entries

```markdown
## YYYY-MM-DD — Brief title

- **Tasks:** F4-XX, F4-YY (marked in `06-roadmap.md`).
- **What was done:** …
- **Key files:** …
- **Tests:** count before → count after (TFM); new tests: …
- **Manual verification:** capture/run…
- **Issues / decisions:** (link with `08-risks-and-decisions.md` if it is a decision).
- **Next step:** …
```

---

## Iteration 2026-12-21 — closure of Phase 4 and Phase 5 (v1.0)

- **Data and factions (F4-20/21/22/23):** complete documented catalog: 3 factions, **16 equipment**
  (spear/sword/projectile/shield/axe/siege families, two-handed weapons), **14 technologies**
  (the 9 named ones: `spartiate_mobilization`, `hoplite_training`, `sharpshooting`,
  `dual_sword_combat`, `aishma`, `cambio_de_espiritu`, `fuerza_del_nilo`, `fire_breath`,
  `equilibrio_mejorado`), **70 buildings** and **61 units** with EN/ES names/descriptions and
  strict validation. New technology effects (ranged damage, speed, vision,
  abilities, siege, construction, upkeep), faction passives (Sparta +15 % construction;
  Persia +10 % gathering; Egypt +5 % gathering and +5 % construction), Sanctuary aura
  (damage + healing) and Obelisk slowing.
- **Siege, animals, defenses and naval (F4-35…39):** crew (`CrewCommand`, inert/capturable
  machines without operators), capture of wounded machines/ships/animals,
  `MountCommand`/`DismountCommand`, `EmbarkCommand`/`DisembarkCommand`, transport capacity,
  charge (`ChargeDamage`), death with area damage (elephants), stationary machines with
  wood consumption (ballista), catapult and launcher with area damage affecting
  allies, wooden/stone walls with fire vulnerability, gates passable by their
  owner, stake/stone traps, owner/water/wall-aware pathfinding, ships only on
  water, coastal construction (Harbor/Shipyard) and Persian coast (`sala_de_trazado`).
- **Campaigns, maps and modes (F4-42…45):** **12 missions** (4 per faction) in chains with
  sequential unlocking, **5 own layouts** (pass, coast, desert, plain, islands)
  generated by `docs/scripts/macos/generate_campaigns.py`, configurable skirmish for 0–4 players
  (`SkirmishBuilder`: faction, map, difficulty, AI rivals and open slots) and selection
  screens with lock/progress.
- **AI (F4-50/51/53):** economic mode enabled in the 12 missions (no magical income), rational
  distribution of workers between production/gathering, construction of warehouses/farms/mines/
  barracks/support/siege, headquarters upgrade, machine crewing, adaptive composition
  according to enemy armor, use of support abilities, withdrawal of wounded units,
  alternating formations and attack on the enemy headquarters for multiple AIs.
- **Saving and options (F5-01/02/07):** versioned v1 JSON `SaveStore` with 6 slots, quick save
  in pause, load/delete from the menu and optional autosave on victory; exact roundtrip
  of `SimHash` and same evolution. Profile expanded with remap of 19 actions, UI scaling
  (0.8–1.3×, engine `UiBatch.Scale`), tutorial tips, pause on focus loss and video options.
- **Presentation and engine (F4-60/80/82/83/91/92/93, F5-05/06):** procedural sprites/sheets/portraits
  for all new content (61 units, 70 buildings, 207 UI BMPs), effect atlas of
  **24 rows** (`stone`, `orb`, `wreck`), rain/snow/dust weather + day-night cycle + wind,
  fire and wood propagation, multiplicative tint in `Sprite`, `UiBatch.Scale`, removal of
  legacy unlicensed assets (D-20), `ClearAll` of views on exit, spatial hash for
  separation/acquisition and per-tick aura cache.
- **Quality and release (F5-03/04/08/09/10):** `BalanceTelemetry` (headless matches, CSV, mirrors
  per faction), budget test **500 units + 200 buildings with average tick ≤ 4 ms**, cross-platform CI
  (`net8.0`/`net10.0` + AOT linux/windows/macos), fixed application icon,
  manual/checklist in `15-v1-release.md`.
- **Tests:** **246/246** on `net8.0` and `net10.0` (+41 since 199) and 691/691 audio. Only
  `F6-02`…`F6-04` remain (post-1.0; `F6-01` was completed later).

---

## Iteration 2026-12-21 — wiki, icons and BMP decoder fix

- **Wiki / Encyclopedia:** `GameScreen.Wiki` + `HudController.Wiki.cs` + `Game/Wiki/WikiCatalog.cs`;
  7 chapters (Units, Buildings, Technologies, Equipment, Factions, Missions, Guide), 184 entries
  bilingual from 12 missions / 61 units / 70 buildings / 14 technologies / 16 equipment / 3 factions
  / 11 guides, with descriptions, costs, stats, weapons, abilities, requirements, bonuses,
  starting forces, objectives/rewards, AI composition and waves. Keyboard navigation
  (arrows, PgUp/PgDn, Home/End, F2/Esc), mouse (tabs, rows, wheel, Back) and access from the
  main menu, pause, HUD and `F2`; automated captures with `ALIS_RTS_SCREEN=wiki`,
  `ALIS_RTS_WIKI_CAT`, `ALIS_RTS_WIKI_ENTRY`.
- **Icons/portraits:** `docs/scripts/macos/generate_ui_assets.py` redraws the 72 32×32 icons with 4× supersampled
  vector surface (outlines, shadows, highlights and new `keys`, `faction`,
  `tech`, `guide` icons), 128 96×96 portraits with background/rays/metal frame and redesigned emblem; total
  **207 UI BMPs** (`ui_*.bmp`, 72 icons + 128 portraits + 7 backgrounds/frames).
- **BMP render bug (skewed sprites/animations):** `Image.LoadFromStream` read pixels from
  offset 34 (header) in uncompressed BMP instead of `pixelDataOffset`, shifting each row
  5 px to the right and making the cut edge reappear on the left; fixed with
  `Seek(pixelDataOffset)` and regressions in `ImagePixelOffsetTests` /
  `ImageLoadingTests.LoadShouldNotShiftRowsWhenHeaderHasExtraBytes`. All sprites, icons,
  portraits and chunks are now aligned.
- **Per-map terrain:** `generate_terrain_assets.py` + `mapId` in `MapDef`/JSON + `ViewSync` with
  `ceil` generate **102 chunks** for the 5 layouts (30 pass, 20 coast, 20 desert, 20 islands,
  12 plain); the 30 old chunks without `mapId` are removed.
- **Tests:** 240 → **246** on `net8.0` and `net10.0` (+4 `WikiCatalogTests`, +2 `ImageLoadingTests`);
  691/691 audio; 5/5 filtered `Sprite` UV/tint tests; AOT `osx-arm64` and native captures of menu,
  wiki EN/ES, `thermopylae` and `sparta_coast` verified.

## 2026-12-21 — Three languages (EN/ES/FR), English ids/assets and campaign dialogues

- **English-only in code, ids and assets:** **479 files** in `Assets/` were renamed (sprites,
  sheets, portraits, UI, terrain, mission JSON and audio as applicable) and all faction,
  unit, building, technology, equipment, ability, map, mission, player and trigger ids to English
  (`lacedaemonians`, `persians`, `egyptians`, `thermopylae`, `mountain_pass`,
  `spartiate`, `hoplite`, `barracks`, `siege_workshop`, `p_tree`, `p_gold`, `p_hunt`, etc.).
  References in `gamedata.json`, the 12 missions, catalogs, HUD, AI, tests and
  generators were updated; `Program.cs` switches to English names and the documentation keeps Spanish.
- **EN/ES/FR translation:** `strings-fr.json` and `fr` fields in `gamedata.json` and the 12 missions;
  `LocalizedText` supports `{ en, es, fr }` or a key (`FromKey`) and validation requires all three
  languages. `Loc` is now a facade over `Alis.Extension.Language.Translator` with
  `JsonTranslationProvider` (flat AOT-safe JSON with `JsonDocument`), English fallback, EN→ES→FR cycle,
  `HasKey`/`Table`/`Raw`; the profile persists `en`, `es` or `fr`. **929 identical keys**
  in the three tables, including new ones for missions, campaigns, maps, skirmish and dialogue.
- **Generic modules expanded with tests:** `JsonTranslationProvider` and
  `TranslationManager.GetKeys/HasLanguage` (Translator: **180/180** tests); `DialogManager`
  with text resolver (`SetTextResolver`, `ResolveText`, `CurrentText`,
  `GetAvailableOptionTexts`), `DialogOption.NextDialogId` (`end` closes), `DialogManager.Reset`
  (Dialogue: **151/151** tests). Backward-compatible APIs and no reflection.
- **Campaign dialogues:** `Assets/Data/campaign_dialogues.json` defines the stories
  `lacedaemonian`, `persian`, `egyptian` and `skirmish`; `Game/Missions/CampaignDialogue.cs` loads them
  and drives them with `DialogManager`. The loading screen shows translated speaker, text and options
  (click, `Intro`/`Space` chooses the first; `Esc` enters battle). New tests in
  `CampaignDialogueTests` (5 cases).
- **Bitmap font:** `BitmapFontData` goes from 115 to **141 glyphs** to draw all French
  (`àâèêëîïôùûÿœÀÂÈÊËÎÏÔÙÛŸŒ`, typographic apostrophe `’` and `°`) without `?` signs; glyph test
  extended in `UiBatchTests`.
- **Deterministic generators:** `generate_assets.py` and `generate_campaigns.py` emit trilingual
  missions with clean texts, English ids/names and no obsolete chunks; `paint_archery_range`/
  `paint_siege_workshop`, faction walls (`b_persian_*`, `b_egyptian_*`) and mine animation
  (`_building_kind`) were fixed; the rest of the generators reproduce the current assets
  byte for byte.
- **Verification:** **255/255** sample tests on `net8.0` and `net10.0`; 180/180 Translator;
  151/151 Dialogue; 691/691 audio; AOT `osx-arm64` published with no `ALIS`/`IL` diagnostics; native
  captures of the menu and narrative loading in EN/ES/FR and of the Persian campaign in French, without
  substituted characters.

## 2026-12-21 — Procedural particles and shadows in the graphics module

- **`Alis.Core.Graphic` module (`4_Operation/Graphic/src/Effects/`):**
  - `ParticleSystem`, `ParticleEmitter`, `Particle` and `ParticleShape` (`Soft`, `Spark`, `Smoke`,
    `Debris`, `Ring`): deterministic simulation with xorshift and seed, acceleration, exponential
    drag, rotation/angular velocity, size/color interpolation, limited capacity and
    `Clear()` that resets the random stream.
  - `WorldEffectsBatch` and `Context.WorldEffects`: queue of soft shadows and particles per frame.
  - `WorldEffectsRenderer`: GL 330 shaders for elliptical shadows with opacity/softness/rotation and
    procedural particles, drawn in batches; vertex builders without GL for tests.
- **Engine:** `GraphicManager` renders shadows between background sprites (`Depth < 0`) and foreground
  sprites (`Depth >= 0`), particles after sprites and empties the batch.
- **Game:** `Game/Presentation/ParticleEffects.cs` defines its own emitters (footstep dust, ship wake,
  chips/leaves/gold, sparks/blood/chunks, arrows, fire/stone area, smoke/embers,
  collapses, deaths, statuses and abilities); `ViewSync` queues shadows for units, buildings,
  nodes and corpses when visible and triggers particles from events, work, movement and statuses.
  `RtsGame` connects melee impacts, areas, spawns, construction and gathering. Everything is presentation
  (no changes to `SimHash`).
- **Tests:** 8 new in `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` and 4 in
  `test/Presentation/ParticlesAndShadowsTests.cs`; sample **270/270** (`net8.0` and `net10.0`).
  Native demo captures verified with shadows under units/buildings and combat/construction particles.

## 2026-12-21 — Full replication of the original interface

- **Main menu and profiles:** menu with emblem, title, active profile strip and panel of nine
  entries (Single Player, Custom Game, Multiplayer, Load, Options, Players, Wiki,
  Credits, Exit); quick access to language/wiki/audio. **Players** window with list of local
  active profiles, keyboard text field, Create/Use/Delete (minimum one), Reset progress and
  card with the 12 missions. `ProfileStore` archives each identity in `profiles/` and
  `ProfileStore.ListProfiles/CreateProfile/SelectProfile/DeleteProfile` manage the switch without
  losing progress.
- **Selectors and custom game:** campaign selector with arrows, list with locks/OK,
  description, preview, scrollable story, difficulty and OK/Back; narrative loading with dialogue/options panel,
  emblem, title, progress and skip notice. Custom game with the
  nine maps in `(slots) Name` format, Player/Race/Color/Team table with human row and
  cyclic AI rows (faction/color/team), AI/open-slot counters, difficulty and
  preview; `SkirmishBuilder.Build` accepts factions per opponent and they are persisted in the save
  metadata.
- **Full options:** five Video/Audio/Game/Network/Controls tabs. Video adds resolution,
  contrast, shadow quality, terrain/object/actor textures, reflections, refraction, lights,
  footprints and particles; Game adds keyboard camera speed, mouse sensitivity;
  Network adds adapter and port; Controls keeps the remap of 19 actions. `PlayerProfile` and
  `ProfileStore` persist and normalize all fields; brightness/contrast, speeds/mouse,
  particles/footprints and audio are applied live.
- **Named saving and loading:** new `GameScreen.SaveGame` screen accessible from pause
  (and `F5` for quick save) with six slots, editable name, time and `SimHash`; pause
  adds Save game and Restart scenario. `SaveMetadata.Name` and
  `SkirmishOpponentFactions` are read/written with backward compatibility.
- **Local LAN-style multiplayer (historical):** `LocalLobby` model with browser, host form,
  list of found games and room with cycleable race/color/team, addable/removable AI,
  Ready state and chat; later replaced by real WebSocket rooms over
  `Alis.Extension.Network` (`F6-01`).
- **HUD, chat and diplomacy:** wind indicator with arrow; circular minimap with camera
  trapezoid, optional terrain, army/allied-enemy color mode and six ring buttons
  (camera to main building, terrain, colors, chat, diplomacy, hide panels); yellow worker
  pips; unit level and veteran stars; rally banner in the
  world; overlaid All/Allies chat and local history; diplomacy panel with recipient and
  real resource transfer via `TransferCommand` (gold/wood/food) with alert;
  `TransferCommand` integrated into the deterministic command loop.
- **Text input:** `TextInputBuffer` (AOT-safe) maps letter/digit/space keys/
  backspace for profile/save names, room chat and in-game chat.
- **Art:** 11 new icons generated by `docs/scripts/macos/generate_ui_assets.py` (`chat`, `diplomacy`,
  `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile`, `team`);
  total **207 UI BMPs** (72 icons, 128 portraits, 7 backgrounds/frames).
- **Localization:** **929 identical EN/ES/FR keys** (new keys for profiles, options,
  saving, multiplayer, chat, diplomacy, wind and transfer notices).
- **Tests:** 5 new files (10 cases) + 1 case in `ParticlesAndShadowsTests`; sample
  **270/270** on `net8.0` and `net10.0`, Translator 180/180, Dialogue 151/151, Audio 691/691,
  `WorldEffectsTests` 8/8, AOT `osx-arm64` with no ALIS/IL diagnostics and native captures of all
  the new screens.

## 2026-12-21 — Adaptive resolution, real graphics options and technical polish

- **Resolution-independent layout:** new `Game/Presentation/ScreenLayout.cs`
  (`ScreenLayout`, `ScreenLayoutCalculator.FrontEnd/Gameplay/TryParseResolution`): front-end on a
  centered logical 1280×720 canvas with letterbox; gameplay filling the window with a logical viewport
  derived from height and `UiScale` (readable minimums 1000×620). `RtsGame` updates layout and
  camera (`CameraRig.SetViewportSize`), maps the window pointer to logical coordinates and applies
  `UiBatch.Transform(scale, offsetX, offsetY)` to the HUD. `HudFrame` adds window bounds and the
  HUD paints letterbox bands of the background color.
- **Window/engine metrics:** `GraphicManager` exposes `WindowWidth/Height`,
  `FramebufferWidth/Height`, `ViewportChangeSerial`, `RefreshViewportMetrics`, `ResizeWindow` and
  applies `GlViewport` with the real framebuffer; `MacWindow.SetSize` uses `setContentSize:` and
  `RefreshSize` reads the view's `frame`. `GraphicManagerViewportTests` (3 cases) covers metrics,
  resizing, clamps and fallback. The tests `SpriteGlCoverageTests`
  (missing `glUniform4f` in the fake table) and `SpriteIsSpriteVisibleTest` (position outside the
  real camera half-extent) were also fixed.
- **Graphics options connected to rendering:** `Sprite.GlobalContrast` and
  `WorldEffectsRenderer.GlobalContrast` are sent as the `contrast` uniform in their shaders;
  `TextureUploader.ResourceScaleProvider` + `Downscale` reduce textures by resource name
  (`chunk_`/water → terrain, `u_` → actors, rest → objects) and `Sprite.InvalidateTexture` +
  `ViewSync.RefreshSpriteTextures` reload textures when quality changes. `ViewSync` governs
  shadow quality, water reflections/refraction; `HudController.DrawDynamicLights` draws halos
  with `ui_light_glow.bmp` (211 UI BMPs, generated by `docs/scripts/macos/generate_ui_assets.py`);
  footprints/particles are turned off in their emitters. `GraphicsOptions` defines
  `high`/`medium`/`low`/`custom` presets, cycles and 6 resolutions (1024×768, 1280×720, 1366×768,
  1600×900, 1920×1080, 2560×1440); `ProfileStore` normalizes the new resolutions/`custom` and
  `ALIS_RTS_RESOLUTION` forces the initial size.
- **Options panel:** `HudController.FrontEnd.cs` reorganizes the five tabs into cards with
  profile header, icons, styled rows/controls, status footer and window/
  framebuffer/render scale card; new EN/ES/FR texts (total **1037 identical keys**) and no
  glyphs unsupported by the bitmap font in the labels.
- **Tests and verification:** 30 new tests in the sample (`ScreenLayoutTests` 18,
  `GraphicsOptionsTests` 6, `TextureQualityTests` 2, `UiBatchTests.Transform`,
  `ParticlesAndShadowsTests` shadows/water +2, `MultiProfileAndOptionsTests` custom/2560x1440 +1)
  → **300/300** on `net8.0` and `net10.0`; `Alis.Test` **1010/1014** (4 skipped),
  `Alis.Core.Ecs.Test` **3191/3191**, `Alis.Core.Graphic.Test` **1578/2191** (613 skipped) with
  empty `--settings` and `WorldEffectsTests` 9/9. Native validation with `ALIS_RTS_RESOLUTION` at
  1024×768 and 1600×900 (screen captures of menu and gameplay, Retina 2× framebuffer) and comparison of
  `low`/`high` profiles; AOT publication `osx-arm64` with no ALIS/IL diagnostics.

## 2026-12-21 — Pixel-art pass: units, animals, buildings, props and effects

- **New renderer `docs/scripts/macos/game_art.py`:** deterministic procedural art with 1 px outline,
  material shading, blocks/roofs/columns, armors, faction-emblem shields,
  divine masks, animals, ships, machines and props. `generate_assets.py` delegates sprite
  generation to it; `generate_animation_assets.py` reuses the new renderer for sheets and
  effect atlases; `generate_ui_assets.py` rescales portraits and loading screens.
- **Scale:** 61 units on 48×48 canvases (feet at y=40, half-tile anchor preserved),
  elephants 64×64, rams and heavy ships 56×48, triremes/heavy ships 56×48; 70 buildings with
  the exact footprint (32/64/96/128) and props tree 48×56, gold/hunt 48×40, construction 64×64, debris/
  corpse 32×32, arrow 16×6. The HUD health bar rises to `0.74` of the tile so as not to cover the
  new crests.
- **Visual content:** hoplites/Spartiates/Leonidas with Corinthian helmet, crest and lambda shield;
  Persian Immortals/spearmen/nobles with tiara, scales and winged sun; Pharaoh's guard and priests
  with nemes and masks of Horus/Anubis/Bastet; heroes with cape and gold; horses with bridle and blanket;
  camels with packsaddle; elephants with tusks and war tower with archers; panther with golden
  collar; chariots with horses/serpents; rams covered with bronze ram; catapults, siege tower,
  ballista, ladders and stationary weapons; 9 ships with oars, bronze ram and faction sails.
  Buildings: Acropolis/Palace, Tachara, Pharaoh's House/Palace, 3×3 military/workshops/
  harbor/shipyard/stables, 2×2 farms/pens/oases/healer's tent/fire temples/Egyptian temple/
  oracle/forge/foundry, 1×1 mines/refinery/sieve/walls/gates/traps/obelisk.
  Props and `fx_world.bmp` 4×24 redrawn; 96×96 portraits (72 px fit) and loading screens (sprites at 2×)
  regenerated.
- **Animations:** the unit sheet was fixed so that the 6 rows are `idle`, `walk`,
  `attack`, `work`, `death` and `cast` (previously `cast` was overwritten with `death`); the cells of the
  134 sheets use the base sprite size (48/56/64 px) and `build_generic_unit_sheets` no longer forces
  32×32. Prop sheets use the new dimensions (tree 192×56, gold/hunt 192×40).
- **Tests and verification:** `test/Presentation/ArtScaleTests.cs` (3 cases) validates 61 units,
  70 buildings, 134 sheets and props → sample **322/322** on `net8.0` and `net10.0`; real captures of
  `thermopylae`, demo, `persia` and `egypt`, portraits and loading screens visually reviewed; the pipeline
  `generate_assets.py` → `generate_animation_assets.py` → `generate_ui_assets.py` ran without
  changes to data/missions.


## 2026-12-21 — Original mechanics: teams, boarding, auras and progression

- **Teams and alliances:** `PlayerDef.Team`/`PlayerState.Team` (0 = free-for-all; equal positive
  teams = allies), persisted in saves and passed from `SkirmishBuilder`,
  `RtsGame` (custom battle) and `LocalLobby`. `SimWorld.AreAllied`/`AreHostile` govern
  acquisition and attack, shared visibility and fog (including minimap and cursor), capture,
  traps, gates, command/building/healer/slowing auras, mission objectives and AI;
  `SkirmishBuilder` omits objectives against allied opponents. Allied minimap color and
  vision, allied attack, trap and objective tests.
- **Naval boarding:** a war ship with embarked infantry can hook and board an adjacent
  enemy ship if its marines outnumber the defenders (or tie with the ship at 45 % health or
  less), eliminating enemy crew/passengers and capturing the hull with one prize marine;
  unarmed barges and invalid conditions do not board. Own trilingual notices
  (`alert.boarding_captured`/`alert.boarding_lost`) and updated wiki naval guide.
- **Stationary shields:** `GuardAuraRadius`/`GuardAuraArmorBonus` in `UnitDef` and data; a
  crewed shield grants +8 % armor to allies within 4 tiles (not to enemies); the
  bonus enters `GetUnitArmor` and is reflected in the wiki and the card.
- **Heroes levels 4–6:** new per-level abilities (Leonidas 9 in total; Xerxes and Inaros 6)
  with `abilityPower`, `abilityRadius`, `abilityCooldown` and `armorBonus` effects, applied to the
  active ability, radius/cooldown, armor and persisted in saves; the wiki shows them with
  trilingual effect keys.
- **Persistent healing:** `HealingZone` + `UnitDef.AbilityZone*`; the healer deploys a
  temporary camp of 4.5 tiles, 8 s and 5 HP/s that heals allies (not enemies), is drawn in
  the HUD and saved/restored with `HealingZoneSave`.
- **AI:** `TryUseSupportAbilities` also uses active hero abilities (without depending on
  `AbilityEffect`) when there are troops and enemies nearby; `TryReviveFallenHero` revives fallen heroes
  with resources and main barracks, with a persisted timer.
- **Tests and verification:** 13 new tests (`AllianceTests` 3, `NavalBoardingTests` 2,
  `GuardAuraTests` 2, `HeroSkillTests` +2, `SupportAbilityTests` +1, `ReviveHeroTests` +2,
  `SaveStoreTests` +1) → sample **322/322** on `net8.0` and `net10.0`; 1037 identical EN/ES/FR keys;
  updated `SimHash`, `SaveStore`/`SaveState`, data validation and documentation.


## 2026-12-21 — Build profiles: Debug unlocked with traces, Release normal

- **`Game/Core/GameBuild.cs`:** build flag `IsDebug`/`UnlockAllContent` (`true` in
  `Debug`, `false` in `Release`), recent trace buffer and `Trace`/`TraceWarning` with
  `[Conditional("DEBUG")]` (in `Release` the compiler removes calls; log and overlay
  receive no development traces).
- **Debug unlocked:** `RtsGame.IsMissionUnlocked` and the campaign selector use
  `MissionCatalog.IsSelectable(unlockAll, ...)`; in `Debug` all missions and campaigns are
  available without completing the previous one. When starting or loading a game, the human player
  receives all technologies and equipment via `SimWorld.UnlockAllContentForTesting` (idempotent:
  applies each passive technology bonus only once and marks equipment as crafted);
  the UI shows the trilingual `debug.build_banner` label and the title `Ancient Wars: Sparta [DEBUG]`.
- **Special Debug traces:** `[ALIS-DEBUG]` in the log for startup/environment, profiles, mission selection
  and loading, unlock override, match start, save/load/delete, key
  events (objectives, waves, technology, equipment, captures, mission end) and snapshots every 5 s with
  the F3 overlay visible; the last 12 traces are also shown inside the debug overlay.
- **Release ready to ship:** no mission override, no gifted technologies/equipment,
  no Debug label/traces and with the normal title; sequential progress and economy are preserved.
  `Program.cs` changes the window title according to `#if DEBUG` and uses no reflection or non-AOT-safe APIs.
- **Tests and verification:** `test/Sim/DebugBuildTests.cs` (3 cases) covers the selection override
  and configuration flags, idempotent unlocking of technologies/equipment with passive bonuses
  and the conditional trace buffer. Sample **322/322** on `net8.0` and `net10.0` in both
  `Debug` and `Release`; 1037 identical EN/ES/FR keys; Debug/Release visual verification and
  final AOT publication.


## 2026-12-21 — Ancient Wars: Sparta identity and new interface art

- **Public name:** `Program.cs`, menu, loading screen, credits, assembly metadata and
  macOS bundle use **Ancient Wars: Sparta**; "Alis" is removed from the title and tagline. The menu
  shows `ANCIENT WARS` + `SPARTA` with the new emblem; the macOS bundle is published as
  `AncientWarsSparta.app` (display name `Ancient Wars: Sparta`).
- **Credits and engine:** the trilingual credits indicate **ALIS Engine - https://www.alisengine.com**
  and the tech stack (Alis ECS, OpenGL 3.3, immediate UI, packed assets); the rest of the
  interface does not use the Alis brand as the game title.
- **Own icon and emblem:** `docs/scripts/macos/generate_ui_assets.py` generates `Assets/Icon/app.bmp` and
  `Assets/Icon/app.ico` (embedded 256×256 RGBA PNG) with an original design: bronze frame with
  rivets, red Spartan shield with golden lambda, Corinthian helmet with crimson plume and crossed
  spears; `ui_emblem.bmp` is the new circular shield with lambda and rivets (replaces the
  previous emblem). The design does not reuse any pixel from the previous icon or from the original game.
- **Interface closer to the original:** `UiTheme` moves to a dark stone, bronze, antique gold and crimson
  palette; the **72 `ui_i_*.bmp` icons** are redrawn on beveled obsidian plaques with
  bronze frame and new classical glyphs (coin with lambda, amphora and wheat ears,
  Corinthian helmet of population, hammer and chisel, heroic bust, etc.).
  The **128 portraits** are regenerated with crimson/amber background and bronze frame, the menu backgrounds
  (temple, hoplites, ships, banners) and campaign backgrounds (colonnade, meanders, banners, medallions),
  the minimap ring with rivets and cardinal points, and the existing loading screens.
- **Tests and verification:** 2 new tests (`LocTests` for brand/credits and URL;
  `ImageLoadingTests` for emblem, backgrounds and ring) → sample **322/322** on `net8.0` and `net10.0`;
  **1037 identical EN/ES/FR keys**; real captures of menu, credits, campaign and gameplay;
  AOT publication `osx-arm64` with bundle `AncientWarsSparta.app` and new `.icns` icon.


## 2026-12-21 — Navigable wiki: cross-links and history

- **Automatic cross-links:** `WikiCatalog` builds a localized index of entries by
  name and faction alias (`Sparta`/`Esparta`/`Sparte`, `Persia`, `Egipto`…) and highlights
  mentions inside the lines of all entries (units, buildings, technologies, equipment,
  factions, missions and guides). `WikiLine.Links` stores position, length, category, id and target
  name; links do not overlap, respect word boundaries, support EN/ES/FR plurals and
  omit self-links.
- **Clickable rendering:** `HudController.Wiki` draws each segment with a monospaced font
  (`BitmapFont.Advance`), gold underline, hover highlight and tooltip "Open: …";
  on click it calls `RtsGame.NavigateWikiLink(category, id)`. Line wrapping preserves and
  trims link intervals per visual line (`BuildWikiDisplayLines`).
- **History and convenient navigation:** Back/Forward stacks (up to 64 positions) with buttons in the
  bottom bar, `Backspace` to go back and `Alt+Left`/`Alt+Right` (in addition to tabs,
  list, arrows, PgUp/PgDn and F2/Esc). History updates when changing category,
  entry or link and clears when opening the wiki from outside.
- **Texts and tests:** new trilingual keys `wiki.link_tip`, `wiki.history_back`,
  `wiki.history_forward` and updated `wiki.hint` hint (total **1037 identical keys**).
  `WikiCatalogTests` validates expected links, existing targets, ranges, non-overlap,
  line wrapping and ES localization; sample **322/322** on `net8.0` and `net10.0`. Real capture of
  the wiki verified with underlined links and history buttons.


## 2026-12-21 — Web export (`browser-wasm`): WebGL2, OpenAL and browser persistence

- **Sample web profile:** `Alis.Sample.Ancient.Wars.Sparta.csproj` enables a block only for
  `RuntimeIdentifier=browser-wasm`: Mono WebAssembly without desktop AOT, `WasmBuildNative=true`,
  `EmccFlags` with `FULL_ES3`/WebGL2 (`MAX_WEBGL_VERSION=2`, `MIN_WEBGL_VERSION=2` and
  `GL_ENABLE_GET_PROC_ADDRESS=1` in .NET 10), `-lGL -lopenal` linking and the files in `src/web/`
  (`index.html`, `main.js` and the `NativeFileReference`s of `alis_web.c`, `emscripten.c`, `libEGL.c`
  and `openal32.c` with `ScanForPInvokes`). `.config/Config.props` limits the list of
  `RuntimeIdentifiers` when there is already an RID and prevents the .NET 8 web SDK from forcing `OutputType=Exe`
  in referenced libraries; native Windows/Linux/macOS profiles do not change.
- **Host and native bridge:** `src/web/index.html` contains the 1280×720 canvas, loading screen and
  error overlay; `src/web/main.js` loads `_framework/dotnet.js` with `withModuleConfig({ canvas })`,
  calls `runtime.runMain(getConfig().mainAssemblyName, queryArgs)` (compatible with the .NET 8
  and .NET 10 API) and keeps keyboard focus; `src/web/native/alis_web.c` implements with
  `EM_JS` the HTML5 events, console, title/icon, fullscreen, pointer lock, vibration and
  `localStorage`. The `emscripten.c`, `libEGL.c` and `openal32.c` stubs allow the runtime to build
  the P/Invoke tables of the Emscripten libraries (`emscripten`, `libEGL`, `openal32`).
- **Loop and input:** `ContextHandler` detects `OperatingSystem.IsBrowser()` and starts
  `Emscripten.SetMainLoopArg` with an `[UnmanagedCallersOnly]` callback and a `GCHandle`; on finish
  it cancels the loop and runs `OnStop`/`OnExit` once, without `Thread.Sleep` in `browserwasm`.
  `WebAssemblyPlatform` registers `[UnmanagedCallersOnly]` callbacks (no
  `Marshal.GetFunctionPointerForDelegate`), translates CSS coordinates to logical pixels, preserves
  modifiers (`getModifierFlags` → `IModifierKeySource`), buttons and wheel (`PollEvents` +
  `ConsumeMouseWheel`) and connects focus/close/gamepads. `GraphicManager` selects
  `WebAssemblyPlatform` in `browserwasm` and uses the icon served by the host (`app.ico`).
- **WebGL2:** `Gl.WebGLMode` and `Gl.AdaptShaderForWebGL` convert GLSL 330/150 into GLSL ES 3.00
  (`#version 300 es` on the first line and `highp` precision); `Sprite` and `BoxCollider` generate their
  ES shaders and `Sprite.InitializeSharedResources` links the program before `GlUniform1I` (avoids
  the first-frame `0x502`). BMP capture, UI overlay, particles/shadows and Wiki are preserved.
- **Audio:** `Player.CheckOs()` uses `BrowserPlayer` in the browser; it shares a single device and
  OpenAL context, creates/frees `source`/`buffer` in `Stop`, supports pause/resume/loop/volume
  and queries `AL_SOURCE_STATE` for `Playing`. In `browserwasm` gain is applied with
  `alisSetSourceGain(uint, int)` (avoids the interpreter's float P/Invoke) and on desktop it keeps
  `alSourcef` and the immediate playback-end event; `WindowsPlayer` excludes its
  COM/WASAPI interfaces from the web build because the .NET 8 P/Invoke table generator does not accept its generated
  COM names.
- **Persistence:** `PersistentStorage` keeps `File`/`Directory` on desktop and in the browser uses
  `window.localStorage` with the `alis:` prefix (`alisStorageGet/Set/Remove/Keys` and freeing with
  `alisStorageFree`). `ProfileStore`, `SaveStore` and multiple profiles read/write through
  it; the default web profile is `/alis/AncientWarsSparta/profile.json`. They survive reloads,
  language changes and `F5`.
- **New tests:** `4_Operation/Graphic/test/GlWebGLModeTests.cs` (5 GLSL ES adaptation cases),
  `4_Operation/Audio/test/Players/BrowserPlayerLoopSemanticsTests.cs` (2 release and
  pause cases) and `test/Persistence/PersistentStorageTests.cs` (3 cases for the desktop branch);
  `GlWebGLModeTests` included in `Alis.Core.Graphic.Test` (**1583/2196**, 613 skipped), audio
  **693/693** and sample **459/459** on `net8.0` and `net10.0` (Debug and Release; the performance budget
  ran in isolation due to machine load).
- **Browser verification:** `dotnet publish -c Release -f net10.0 -r browser-wasm` (and
  `-f net8.0`) generates `src/bin/Release/<tfm>/browser-wasm/AppBundle/` and, served over HTTP in headless Chrome
  with SwiftShader, starts WebGL2 and ES shaders, paints menu/gameplay/wiki, handles
  mouse/keyboard/`F5`, plays OpenAL audio without errors, persists `alis:` keys in `localStorage`
  (`profile.json`, `profiles/profile_player.json`, `saves/slot1.json`) and emits no
  `[ALIS-DEBUG]` traces in Release; the Debug build keeps unlocking and traces. Only expected warning:
  `AudioContext` before the user's first gesture.
- **Next step:** keep web compatibility when adding systems (test input,
  audio and persistence changes with the `browser-wasm` bundle) and keep native AOT publication as
  the desktop release gate.

## 2026-12-21 — Expansion of sample unit tests and boundary-branch fixes

- **93 new cases in 13 files** (`test/Core/JsonReadTests.cs`, `test/Data/GameDataValidationTests.cs`,
  `test/Persistence/PersistenceEdgeTests.cs`, `test/Presentation/{LocalLobbyEdgeTests,RtsGameStateTests,SelectionStateTests,UiThemeAndHudTests,ViewSyncEventsTests}.cs`
  and `test/Sim/{MapGridAndVisibilityTests,SimModelHelpersTests,SimWorldAuraAndStatsTests,SimWorldQueryEdgeTests,SimWorldStatusEffectsTests}.cs`):
  cover data and mission validation, AOT-safe JSON reading, fog/`MapGrid`/`SimPhysics`,
  economy/resources/entities, auras and stats, statuses and pulses, selection/groups, lobby,
  HUD/theme/UI without GL, menu/options/wiki navigation, `ViewSync` events and persistence with
  corrupt or empty cases. Details in `07-test-plan.md`.
- **Fixed defects:** `SimWorld.GetAuraMultiplier`/`RefreshCombatCaches` keep the strongest
  aura even if a weaker one with a larger radius appears earlier; `LocalLobby.SetLocalName` computes the
  local player index before modifying the name; `GameDatabase.TryBuilding/TryUnit/TryEquipment/TryTech`
  reject null or empty ids; `PersistentStorage.GetFiles` normalizes null/empty patterns; and
  `SimWorld.MatchCounterKey` ignores malformed keys without throwing.
- **Verification:** sample suite **459/459** on `net8.0` and `net10.0`, Debug and Release (with
  `/tmp/alis_seq.runsettings` to isolate the performance budget under load); web `browser-wasm`
  and AOT `osx-arm64` revalidated after the changes.


## 2026-12-21 — Fix of resolution, DPR and clicks in the web build

- **Symptom:** on Retina screens (DPR 2×) the 1280×720 canvas was drawn with a 2560×1440 GL viewport,
  so the game appeared enlarged/cropped; in addition, the canvas did not adapt to the actual browser
  size on resize and clicks depended on a fixed logical size.
- **Changes:** `index.html` makes `#canvas` occupy `100vw×100vh`. `alis_web.c` adds
  `syncCanvasToViewport`, `getViewportWidth/Height` and `getCanvasPixelWidth/Height`: the *backing
  store* is adjusted to `innerWidth×innerHeight × min(devicePixelRatio, 2)`, CSS to the viewport and the `resize`
  event is registered. `WebAssemblyPlatform` synchronizes the canvas on initialization,
  `SetSize`, resize and `GetWindowMetrics`, informing `GraphicManager` of the real CSS and
  physical dimensions. The pointer bridge updates `g_windowWidth/g_windowHeight` on sync,
  so clicks/wheel/conversion to logical coordinates match at any size and DPR.
  In the browser, the resolution profile does not force a canvas larger than the window.
- **Verification:** `dotnet publish -c Release -f net10.0 -r browser-wasm` and tests in Chrome
  headless with `900×600` DPR 1×, `1920×1080` DPR 1× and `1280×720` DPR 2×: sharp captures without
  cropping, canvas equal to the viewport (`900×600`, `1920×1080`, `2560×1440` physical at DPR 2×),
  navigation to campaign/wiki and EN→ES→FR switching with scaled clicks, live resize
  (`900×600→720×510`, `1280×720→1024×612`) with canvas and layout updated, match + `F5`,
  saving in `localStorage` and 0 `[ALIS-DEBUG]` traces in Release. Sample suite **459/459** on
  `net8.0`/`net10.0` Debug/Release and `WebAssembly`/`EmscriptenWeb` graphics engine tests
  green (407/407 executed, 584 skipped by platform).


## 2026-12-21 — Intuitive, non-overlapping interface polish (reference PDF pp. 49–64)

- **Full visual review:** all screens were captured and reviewed (`main`, `profile`,
  `campaign`, `loading`, `custom`, `options`, `load`, `save`, `credits`, `multiplayer`,
  `mp-create`, `mp-join`, `mp-room`, `game`, `pause`, `designer`, `wiki`, `chat`, `diplomacy`,
  `hidden`) in Spanish, English and French, plus gameplay/pause/designer at 1024×768 and 1920×1080, and
  the web bundle was validated in headless Chrome (900×600 and 1280×720 at DPR 2×).
- **Layout fixes:** title plaque safe above the frieze; footers and buttons
  above the bottom frieze; `UiTheme.FitText` applied to buttons and cells; `DrawTextInput`
  with horizontal tail offset; campaign with subtitle in its panel and inner scroll;
  custom game with table, controls and summary without overflow in French; options with
  tabs and resolution note on two lines; save/load with separate columns; credits
  centered; multiplayer and wiki with adjusted rows/panels; bottom HUD dynamically enlarged,
  portrait titles centered, complete instructions, wrapped tutorial notice and
  two-column help; pause and designer inside the playable area without covering the HUD.
- **Tests and verification:** new case `UiTheme_FitText_ShouldTruncateToAvailableWidth`; sample
  suite **459/459** on `net8.0` and `net10.0`, Debug and Release. Final captures without text
  cut outside a panel or overlaps; web Release compiled and checked with building selection,
  F1 help, campaign and scaled clicks.


## 2026-12-21 — Custom game for up to 8 players according to the map's original capacity

- **Map analysis:** the capacities documented in the original PDF were kept:
  `waterway`/The Waterway 8, `thirst`/Thirst 8, `six_roads`/Six Roads 6, `oasis`/Oasis 4,
  `archipelago`/Archipelago 4, `ancient_sign`/Ancient Sign 4, `over_the_river`/Over the River 2,
  `lake_of_war`/Lake of War 2 and `eternal_enmity`/Eternal Enmity 2. The Custom Game screen now
  limits AI rivals and open slots to `capacity − 1` (up to 7) and
  shows one row per map seat (1 human + up to 7 AI/open), instead of staying
  at 4 players.
- **Skirmish generator:** `SkirmishBuilder.MaxPlayers` becomes 8; contenders are
  distributed over 8 anchors around the map (corners, side midpoints and axes), with space reservation,
  guaranteed base and barracks for all active players and expanded barracks search
  if the short radius is occupied. The default faction selector was also fixed
  so it does not loop when exceeding three opponents (repeated factions are allowed when the
  three are already present). Custom mode teams cycle 1–4.
- **New/updated tests:** `CampaignTests` validates missions for all combinations of
  capacity (2–8), factions, AI and open slots, builds a battle with all seats
  AI for each of the 9 maps, checks base and barracks per player and runs an 8-player world;
  `RtsGameStateTests` covers cycles of 0–7 rivals, open slots, teams 1–4 and
  trimming when switching to lower-capacity maps. Sample suite **459/459** on `net8.0` and
  `net10.0`, Debug and Release.
- **Web verification:** `browser-wasm` Release bundle published and tested in headless Chrome:
  Waterway shows 8 seats and allows configuring 7 AI rivals; selecting Over the River reduces the
  table to 2 seats; switching back to Waterway with 7 AI starts the 8-player battle
  with objectives for the 7 enemy barracks, without errors or `[ALIS-DEBUG]` traces.

## 2026-12-21 — Network multiplayer for up to 4 players over Alis.Extension.Network (`F6-01`)

- **Generic module:** `NetworkServerManager` and its interface were extended with real sessions
  (`JoinSessionAsync`, `LeaveSessionAsync`, `GetSessionPlayers`, `BroadcastToSessionAsync`),
  message routing by `SenderId`/connection, notice and automatic cleanup of disconnections,
  safe sending in client/transport with host resolution (`localhost`, IPv4/IPv6), fragment size
  and AOT-safe `NetworkPayloadMessage`. Real unit and loopback integration tests were added
  (1151/1151 in `Alis.Extension.Network`) covering sessions, closed/full sessions,
  disconnections, fragmentation, concurrency, DNS resolution and errors.
- **Sample:** references `1_Presentation/Extension/Network/src/Alis.Extension.Network.csproj`
  and adds `NetworkProtocol`, `NetworkAddress`, `NetworkMultiplayerSession`, synchronized `LocalLobby`
  (up to 4 simultaneous slots), `SkirmishBuilder.BuildMultiplayer` (1–8 seats,
  humans + AI, ProtectBuilding/DestroyAll/SurviveTime objectives by teams, base and barracks for
  each) and `SimWorld.LocalPlayerId`/`LocalVictory` (the simulation always uses the first human
  as deterministic `HumanPlayerId`). `RtsGame` integrates the network pump, creates the battle in all
  peers and queues local commands in a 30 Hz lockstep; in-game chat travels over the
  same network with All/Allies channel and disconnection is reflected in the UI.
- **UI and texts:** browser and creation form with editable listen address, join
  screen with server address, Refresh/Search button and list of real rooms, room with
  `players/maximum` counter, chat and network notes; new EN/ES/FR keys (1037 identical keys),
  truncation fixes in cards and `TextInputBuffer` accepts `:`, `/`, `?`, `=`, `+`.
- **Tests:** sample **459/459** on `net8.0` and `net10.0` (Debug and Release), including real
  loopback tests with 4 sessions, polling/join, rejection of the fifth player, capacity 2,
  disconnect and rejoin, mutations/chat/Ready, 4-world lockstep with equal `SimHash`,
  chat, guest exit and continuation, malformed messages and error branches. Added
  `Multiplayer/*Tests` and updated `LocalLobbyTests`, `LocalLobbyEdgeTests`, `CampaignTests`,
  `RtsGameStateTests` and `TextInputBufferTests`.
- **Verification:** native Debug captures in Spanish of `multiplayer`, `mp-create`, `mp-join` and
  `mp-room`; two-process test (host `mp-room` + guest `mp-join`) with a real room
  discovered and shown in the list; `browser-wasm` Release and AOT `osx-arm64` publication
  correct with no ALIS/IL diagnostics or `[ALIS-DEBUG]` traces in Release. In the browser, the
  network mode shows the listening-socket limitation notice and single-player mode remains operational.

## 2026-12-22 — Faction selector before the campaign menus

- **Requested flow:** "Single Player" (`OpenCampaignSelect`) and the missions icon or `M` in
  gameplay (`OpenCampaignSelectFromGame`) first show `GameScreen.FactionSelect` with three
  banners in the original game order: **Spartans, Egyptians, Persians** (internal indices
  0/2/1 according to `FrontEndCatalog.Campaigns`), and choosing a faction opens the existing mission selector
  (`GameScreen.CampaignSelect`) with its arrows, list, story, difficulty and
  OK/Back buttons. `ChooseFaction` keeps the profile's preferred mission or the current one if it belongs to the
  chosen faction and, otherwise, selects the first of its chain.
- **Return:** `GoBackFromFrontEnd` distinguishes whether the selector was opened from the main menu
  (returns to `MainMenu`) or from gameplay (returns to `InGame` with pause visible); `M` toggles between
  gameplay and faction selector and `ResolveMusicState` keeps campaign music also in
  `FactionSelect`.
- **Art and interface:** `docs/scripts/macos/generate_ui_assets.py` adds `make_faction_banners()` with own
  procedural medallions and generates `ui_faction_lacedaemonian.bmp`, `ui_faction_egyptian.bmp` and
  `ui_faction_persian.bmp` (280×500, display order Spartans/Egyptians/Persians).
  `DrawFactionSelect` draws campaign background, frame, title plaque, banners with hover/selection
  highlight, localized name and subtitle and Back button; supports click, `←`/`→`,
  `1`–`3` and `Intro`.
- **Data and automation:** five new EN/ES/FR keys (`faction.select_title`,
  `faction.select.lacedaemonian`, `faction.select.egyptian`, `faction.select.persian`,
  `faction.back`) up to **1037 identical keys**; `ALIS_RTS_SCREEN=campaign` (and alias
  `faction`/`factions`/`missions`) opens the faction selector and
  `campaign-missions`/`campaign-select`/`mission-select` opens the mission selector directly.
- **Tests and verification:** `FrontEndCatalogTests` covers order, keys and banners;
  `RtsGameStateTests` adds `FactionSelector_ShouldPrecedeCampaignMissionMenuAndReturnSafely` and
  adapts navigation; sample suite **459/459** on `net8.0` and `net10.0`, Debug and Release.
  Native AOT captures EN/ES/FR (`campaign` and `campaign-missions`, 1024×768, 1280×720 and
  1920×1080) reviewed without overlaps; `browser-wasm` Release publication compiled and tested in
  headless Chrome without errors; AOT `osx-arm64` with no ALIS/IL diagnostics.

## 2026-12-22 — Pixel-art application icon with bronze frame and lambda

- **Icon redesign:** the helmet, shield and spears icon is replaced by a composition
  faithful to the supplied reference: black field, beveled bronze frame and large centered golden
  lambda. To preserve the pixel-art style it is drawn on a logical 64×64 grid
  with dark outline, light bevel top/left and shadow bottom/right, and scaled 4× by
  nearest neighbor to 256×256, without smoothing or foreign pixels.
- **Generation:** `docs/scripts/macos/generate_ui_assets.py` (`make_app_icon`) regenerates
  `Assets/Icon/app.bmp` and `Assets/Icon/app.ico` (embedded 256×256 RGBA PNG); the helper functions of the previous design
  (`draw_spear` and `draw_app_helmet`) are removed. The resulting icon
  propagates to `ApplicationIcon`, macOS bundle (`app.icns`) and web bundle (`app.ico`/`app.bmp`).
- **Verification:** `app.bmp` and `app.ico` validated as 256×256 RGBA; visual review at 32, 64 and
  256 px and successful AOT `osx-arm64` + `browser-wasm` publications.

## 2026-12-22 — Game physics over Alis.Core.Physic

- **Module analysis:** `4_Operation/Physic/src/Alis.Core.Physic.csproj` (Box2D 2D with
  `WorldPhysic`, `Body`, `Fixture`, circle/polygon shapes, category filters, contacts,
  joints, controllers, dynamic tree broadphase, AABB queries and raycasts) was validated with
  **4681/4681** tests on `net8.0` before integrating it; it required no API changes.
- **Replacement:** `Game/Sim/SpatialGrid.cs`, the `_unitGrid`/`_separationGrid` grid
  and `ApplySeparation`/`TryPush` were removed; `SimWorld.Physics` uses `SimPhysics`, a deterministic adapter that
  maintains all existing use cases.
- **Bodies and statics:** living units as dynamic bodies with radius 0.32 circle,
  `FixedRotation`, `IgnoreGravity`, linear velocity set per tick and resolved position written back to
  `Unit.Pos`; terrain/water/rocks with rectangular fixtures merged by rows and outer frame;
  one static body per building (blocking/wall/gate according to definition) and per node, updated
  on building, destroying, upgrading, covering or depleting nodes. Traps still do not block.
- **Filters and mechanics:** categories `Cat1`–`Cat8` for players, `Cat9`–`Cat16` for gates,
  `Cat17`–`Cat21` for water/land/rock/building/wall and `Cat22` for the unit-unit sensor; wall
  crossing by ladders/towers, gates for owner/allies, water-only navigation
  for ships and land-only terrain are preserved. `IsLineWalkableFor` uses `WorldPhysic.RayCast` with a
  contextual filter; target acquisition and auras use `QueryAabb` (auras only query
  from providers to keep the budget); a sensor fixture with `OnCollision` applies
  soft pushing of up to 0.03 tiles/unit/tick without blocking corridors or gates.
- **Saving and determinism:** `CreateSaveState` and `FromSave` rebuild the cold physics world in
  the same body order (terrain, nodes, buildings, units), so the `SaveStoreTests` roundtrip preserves `SimHash` exactly and
  the 3000 iterations of `DeterminismTests` and multiplayer lockstep remain identical. In Debug it references
  `Alis.Core.Physic.csproj`; in Release/AOT the `4_Operation` sources come in via `Config.props`
  in `Alis`, so the conditional reference avoids `CS0433` from duplicate types.
- **Tests and verification:** new `test/Sim/SimPhysicsTests.cs` (4: wall/gate/wall-crossing raycasts,
  water-land domain, soft sensor separation and synchronization of node/building colliders) and
  adaptation of `MapGridAndVisibilityTests`/`PerformanceBudgetTests` to the physics broadphase;
  sample **459/459** on `net8.0`/`net10.0` Debug and Release, physics module
  **4681/4681**, budget of 500 units + 200 buildings ≈2.7 ms in Debug. AOT publication
  `osx-arm64` with no ALIS/IL diagnostics with a native gameplay capture and `browser-wasm`
  Release bundle compiled and tested in headless Chrome.

## 2026-12-22 — Yellow experience stars above units

- **Visual indicator:** new `UiTheme.DrawStar`/`DrawStarRow` primitive with a 7×7 yellow pixel-art star
  (`StarYellow`) and dark shadow; `HudController.ExperienceStarCount` shows 1–3
  stars according to `VeteranLevel` for veteran warriors (light/medium/heavy classes) and 1–6
  according to `Level` for heroes; workers, support, siege and the dead show no stars.
- **Rendering:** stars are always drawn above visible units (own and enemy
  with fog visibility) in a pass independent of health bars, scaled with
  zoom between 5 and 9 logical px; the old diamond indicator is removed and the hero
  level text is kept above its star row.
- **Tests and verification:** `ExperienceStars_ShouldUseHeroLevelsVeteranRanksAndDrawYellowPixelStars`
  covers veteran/hero counts, limits, dead/null and pixel-art drawing; sample suite
  **459/459** on `net10.0`; native Debug capture reviewed in gameplay with stars above units.

## 2026-12-22 — Siege, crews and fortified bases

- **Crew usable by the player:** `CrewCommand` now orders distant workers to walk (`UnitOrder.Crew`)
  and adds them to the machine on arrival; right-clicking with workers on an own
  machine/stationary weapon crews it, right-clicking with land units on a ship/tower/ladder/chariot embarks (`EmbarkCommand`) or mounts (`MountCommand`), and
  the command card offers `Crew x/y`, `Disembark (n)` and `Dismount (n)`; the selection
  card and the contextual cursor show crew/slots and the available action.
- **Assault ladders:** the three ladders (`siege_ladders`, `persian_siege_ladders`,
  `egyptian_siege_ladders`) gain two passenger slots, keep one operator and cross walls;
  they disembark troops on the other side (wall-crossing test with two hoplites).
- **Fortified bases:** the 12 campaign missions and skirmish AI bases include a
  stone wall ring (27 walls, 26 on islands), gate and two traps in front of the southern access,
  generated by `SkirmishBuilder.FortifyBase`, `generate_campaigns.py` and `generate_assets.py`; the
  player keeps construction/repair of their own defenses.
- **AI:** assigns the nearest free workers (radius 20) to uncrewed machines,
  counts operators on the way and avoids resending the order every tick; Egypt also trains
  heavy chariot and launcher in its siege workshop.
- **Tests and verification:** new tests for walking to crew, ladders with two passengers,
  campaign/skirmish fortification and player orders; sample suite **459/459** on
  `net8.0` and `net10.0` (Debug and Release), AOT `osx-arm64` and `browser-wasm` verified.


## 2026-12-22 — Per-campaign and mission cinematics with EN/ES/FR voice and subtitles

- **Script and data:** new `Assets/Data/cinematics.json` with 3 campaign prologues, 12 mission
  sequences (3 shots each) and one skirmish sequence: 41 original lines translated into
  English, Spanish and French (47 new keys in the three tables, total **1037 keys**).
  `CinematicCatalog` parses the JSON with `JsonDocument` (AOT-safe), resolves prologues in the first
  episode of each campaign and exposes the line ids used to register the voices.
- **Camera and staging:** `CinematicCamera` resolves semantic anchors over the live world
  (`player_hq`, `player_hero`, `player_army`, `enemy_hq`, `enemy_gate`, `enemy_wall`, `enemy_army`,
  `map_overview`, `tile:x:y`), interpolates center/zoom with easing curves and adds camera
  drift and decaying shake per effect (`dawn`, `battle`, `storm`, `sea`, `sand`, `smoke`,
  `march`). The loading HUD (`GameScreen.Loading`) draws the live map with letterbox, vignette,
  tint and procedural particles, title card, shot counter, progressive-reveal subtitles,
  segmented bar and `Next shot`/`Skip` buttons.
- **Localized voice:** `docs/scripts/macos/generate_cinematic_audio.py` generates 123 mono 16 kHz WAVs (~32 MB) in
  `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` with the macOS system voices
  (`Daniel`, `Reed`, `Thomas`), theatrical pauses, lowered pitch by resampling, chest EQ,
  compression, room reverb and adjusted duration of each shot. `AudioCatalog` registers the 123 clips (total catalog **289**, 206 on the voice bus) and
  `GameAudio.PlayNarration`/`StopNarration` play the active line; `RtsGame` changes it when
  advancing a shot, repeats it if `L` is pressed during the cinematic and stops the voice on skip or
  finish. `LoadingMusicState` recognizes the mission ids of the 12 missions and skirmish uses the music
  of the chosen faction.
- **Flow:** `RtsGame` turns the old loading sequence with `CampaignDialogue` into a cinematic
  that can auto-advance and be controlled (click/`Intro`/`Space` next shot, `Esc`/right click skip);
  on finish it restores the camera on the player's own base (`FocusCameraOnHome`, now valid for all three
  factions) and starts the battle. `CampaignDialogue` is kept for the existing dialogue catalog
  and its tests.
- **Tests and verification:** `test/Missions/CinematicTests.cs` (4 cases) covers catalog,
  localization/voice resource in the three languages, playback/prologue/advance/skip, anchors and
  camera interpolation and fade/subtitle helpers; `GameAudioTests` verifies the 289 clips and
  the narration. Sample suite **459/459** on `net8.0` and `net10.0` (Debug and Release), AOT
  `osx-arm64` and `browser-wasm` verified; native capture of `loading` reviewed in Spanish.

## 2026-12-22 — Campaign stars, special maps and unlockable units

- **Star scoring:** new `Game/Missions/MissionStars.cs` (maximum 3; 0 on defeat,
  proportional to completed tasks on victory, 2 with partial victory and 3 only with all
  tasks; `ProtectBuilding` counts as completed if the building survives). `MissionRuntime` exposes
  `Stars`/`CompletedTasks`/`TotalTasks` and `MissionEndedEvent` includes them; the next mission of
  a campaign only unlocks with at least 1 star (`MissionCatalog.IsUnlocked(profile, id)`).
- **Profile and unlocks:** `PlayerProfile.MissionBestStars` stores the best 0–3 rating per mission;
  `ProfileStore` serializes it with ALIS JSON (`Alis.Core.Aspect.Data.Json`, AOT-safe), normalizes values and
  maintains compatibility with old profiles (`CompletedMissions` receives 1 star). `CampaignProgress`
  records victories without lowering the best rating and computes unlocks; `CampaignRewardCatalog`
  defines per faction a special map, a special unit (campaign complete) and a unique unit
  (3 stars in the 12 missions). Progress reset also clears the stars.
- **New content:** 6 units (`spartan_royal_guard`, `spartan_myrmidon`,
  `persian_royal_cavalry`, `persian_savaran`, `egyptian_nile_guard`, `egyptian_royal_medjay`) with
  EN/ES/FR names/descriptions, sprites, 6×6 sheets and own procedural portraits (total
  **67 units**, 140 sheets, 137 portraits, 217 UI BMPs); they are trained in their faction's barracks
  and remain locked in simulation/HUD until the requirement is met. Three own special templates
  (`mission_special_hot_gates.json`, `mission_special_royal_road.json`,
  `mission_special_nile_delta.json`, mirrors/rotations of own maps with weather and nodes
  adjusted) and 52 new terrain chunks (`special_hot_gates`, `special_royal_road`,
  `special_nile_delta`; total **154 chunks**), selectable in Custom Game upon completing
  the corresponding campaign (3 special maps, 12 maps in total).
- **Interface and flow:** `RtsGame` applies profile unlocks when creating/loading the game,
  records the campaign victory, saves the profile and announces new maps/units/missions;
  `FrontEndCatalog` adds `SpecialMaps`/`AllMaps`; the campaign selector shows stars and a rewards
  panel; results show stars, tasks and unlocks; the barracks force list indicates locked units
  and their requirement; Custom Game shows the 12 maps with a special/locked
  label. New EN/ES/FR keys (**1068 identical keys**).
- **Persistence/determinism:** `PlayerState.UnlockedUnits` (reward units of the faction only)
  is applied to human players in local games; training orders for a locked
  unit are rejected with `alert.unit_locked`; `SaveState`/`SaveStore` and `SimHash` include
  the ordered set for exact roundtrip; in network play, local profile unlocks are not applied.
- **Tests and verification:** new `test/Missions/CampaignStarsTests.cs` (7 cases) and expansion of
  `ProfileStoreTests`, `FrontEndCatalogTests` and `RtsGameStateTests`; sample suite **467/467** on
  `net8.0` and `net10.0` (Debug and Release), AOT `osx-arm64` and `browser-wasm` verified; native captures
  reviewed of the campaign selector (stars and rewards) and of Custom Game
  (12 maps with locked/unlocked special maps) and web smoke test in headless Chrome.

## 2026-12-22 — Complete migration of the sample to ALIS JSON

- **No `System.Text.Json`:** removed `using System.Text.Json;` from all sample code and
  its tests. Reading uses `Alis.Core.Aspect.Data.Json.JsonNativeAot`
  (`ParseJsonToDictionary`/`ParseStringDictionary`) through `Game/Core/AlisJson.cs`
  (`JsonDocument`, `JsonElement`, `JsonValueKind`, `JsonProperty`) and `Game/Core/JsonRead.cs`; writing
  uses `JsonWriter`/`JsonWriterOptions` from the same AOT-safe helper (no reflection or
  `System.Text.Json` serializer). Comments, trailing commas, escapes, lists,
  nested objects and compatibility with profile/save/network/data/mission/cinematic JSON are preserved.
- **Migrated files:** `Core/JsonRead.cs`, `Core/AlisJson.cs` (new), `Data/GameDataJson.cs`,
  `Missions/CampaignDialogue.cs`, `Missions/CinematicCatalog.cs`,
  `Persistence/ProfileStore.cs`, `Persistence/SaveStore.cs`,
  `Multiplayer/NetworkProtocol.cs` and `test/Core/JsonReadTests.cs`.
- **Verification:** sample suite **467/467** on `net8.0`/`net10.0` (Debug and Release), AOT
  `osx-arm64` and `browser-wasm`; documentation updated to reflect mandatory use of
  `Alis.Core.Aspect.Data.Json`.

## 2026-12-22 — 2.5D units in 8 directions, building facades and HUD faithful to the original

- **Directional units (2D with 3D effect):** the 67 unit sheets move from a single
  front/mirrored view to **6×30** (6 clips × 5 canonical views: south, southeast, east, northeast and north).
  `AnimationLibrary.UnitDirection(facing)` converts the simulation heading into one of the 8
  directions (0=S, 1=SE, 2=E, 3=NE, 4=N, 5=NW, 6=W, 7=SW); western ones are mirrored in
  `ViewSync` and when turning the current frame is kept with `SpriteAnimationPlayer.ReplaceClip`. The
  lateral/diagonal views apply silhouette compression, tilt, rim light and thermal shading;
  the north view overlays back/cloak and rear helmet. It affects infantry, heroes,
  workers, horses, camels, elephants, chariots, ships, machines and the panther.
- **Buildings and terrain:** the 67 building sheets move to **4×8** (idle/active × 4 2.5D facades:
  front, mirror, compressed oblique and mirrored oblique with volumetric shading and side light);
  `ViewSync.BuildingFacadeDirection` chooses a deterministic facade by position to
  give variety to the settlement. Terrain is repainted with a muted earth/rock palette, more layers
  of grain, grass, cracks, rock veins, waves and foam; the minimap ring is redesigned with a
  meander band, golden rivets, cardinal medallions and transparent outer background.
- **Interface close to the original capture:** `UiTheme` incorporates a Greek meander (`DrawMeander`),
  ornate corners, double bronze/gold-framed panels and buttons with rivets/bevel; the gameplay HUD
  stops using full-width opaque bands and moves to **translucent floating panels**:
  objectives with parchment icon, ornate circular minimap without a square background, framed
  resource strip, side strip of minimap buttons and 4×3 order grid with meander frame and
  beveled slots. The selection panel is limited to 780 logical px on ultra-wide screens
  so it does not stretch.
- **Resolutions and options without breakage:** `MacWindow.SetSize` clamps and recenters the window inside
  the visible desktop (`NSScreen.visibleFrame`), preventing choosing 2560×1440 on a 1920×1080 screen
  from leaving controls outside; pause, results and diplomacy calculate their height/position according to
  the available logical area (tested with UI scale 1.3×). Real captures were reviewed in the 6
  resolutions (1024×768, 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440) of options,
  custom game, missions, pause, demo gameplay and HUD, checking panels, minimap,
  directional units, buildings, shadows, edges and frames.
- **Tests and verification:** `AnimationTests` (8-direction mapping, mirroring, facades and
  `ReplaceClip`), `ArtScaleTests` (6×30/4×8 sheets and distinct pixels per direction/facade),
  `ScreenLayoutTests` (the 6 resolutions, irregular metrics and UI scale) and the rest of the suite:
  **480/480** tests on `net8.0`/`net10.0` (Debug and Release), AOT `osx-arm64` and `browser-wasm`.

## 2026-12-22 — Closable and persistent campaign objectives panel

- **Gameplay HUD:** the campaign objectives panel adds a `panel_hide` button in its
  header to hide it when the player needs to clear the view. When hidden, a compact `OBJECTIVES`
  tab (`panel_show`) remains in the top-left corner to show it again with a
  click; notices/alerts remain visible below that tab. The state is
  exposed as `RtsGame.ObjectivesHudVisible` and `ToggleObjectivesHud()` saves the preference in the
  profile (`PlayerProfile.ShowObjectivesHud`, default `true`, compatible with old profiles and
  restored by `ResetOptions`).
- **Options:** new "Show objectives panel" row in the Game tab, with the same persistent
  state; it is applied immediately when switching profile or language. Three new trilingual keys
  (`options.objectives_hud`, `hud.hide_objectives_tip`, `hud.show_objectives_tip`), total
  **1071 EN/ES/FR keys**.
- **Tests and verification:** `RtsGameStateTests.ObjectivesHud_ShouldTogglePersistAndResetVisibility`
  and the `ShowObjectivesHud` roundtrip in `OptionsAndRemapTests`; suite **481/481** on `net10.0`
  Debug; real captures of gameplay with objectives visible/hidden and of Options → Game reviewed.

## 2026-12-22 — Gameplay tips that can be enabled and disabled live

- **Gameplay HUD:** new lightbulb button in the top bar (`ui_i_tips.bmp`, original procedural
  icon) that toggles `ShowTutorialHints` live; the tip card itself also includes a
  `panel_hide` button to hide it instantly. The state is exposed as
  `RtsGame.TutorialHintsVisible` and `ToggleTutorialHints()` saves the preference in the profile
  (`PlayerProfile.ShowTutorialHints`, default `true`) and plays an open/close notice.
- **Options:** the Game tab row is renamed "Gameplay tips" (EN "Gameplay
  tips", FR "Conseils de jeu") and follows the same persistent state; they are restored enabled with
  `ResetOptions`. Two new keys (`hud.hide_tips_tip`, `hud.show_tips_tip`) and 1073 identical
  EN/ES/FR keys; the top row moves to nine 23 px icons to fit the new button
  without overlapping the wind.
- **Tests and verification:** `RtsGameStateTests.TutorialHints_ShouldTogglePersistAndResetVisibility`
  and `ShowTutorialHints` roundtrip in `OptionsAndRemapTests`; suite **482/482** on `net10.0`
  Debug; real captures of gameplay with tips visible/hidden and of Options → Game reviewed.

## 2026-12-22 — Fire torches against buildings and walls, deterioration and repair

- **Combat against structures:** every unit attacking a building or wall now throws a
  fire torch (`AttackEvent.Torch`); the impact inflicts the weapon damage and sets the
  structure alight (`Building.IsBurning`, `BurnTime` with `SimConstants.TorchBurnSeconds = 120 s`).
  `ViewSync.AddTorchProjectile` uses the `fire` clip of `fx_world.bmp` with ember and smoke trail
  (`ParticleEffects.EmitTorchTrail`) and fiery impact (`EmitTorchImpact`), and `RtsGame` plays
  `hit.building` + `fire.crackle`. Building views show fire and smoke while burning,
  even when health is high.
- **Gradual deterioration and repair:** `UpdateFires` applies 1 HP/s (×1.6 on structures vulnerable
  to fire, ×0.5 with rain) while the structure keeps burning; `UpdateRepair`, `TryAutoRepair`
  and `HandleRepair` accept burning buildings even at full health, extinguish the fire on arrival
  of the worker (`ExtinguishBuilding`) and restore health with wood. The state still uses
  `Building.BurnTime` (no schema changes; saving and `SimHash` remain compatible).
- **Texts and tests:** `wiki.guide.defenses.body` updated in EN/ES/FR (1073 identical keys);
  new `test/Sim/TorchSiegeTests.cs` (5 cases: wooden wall, stone wall and building with
  torch and deterioration; repair that smothers and heals; save roundtrip with active fire) and
  checks of `TorchProjectile`/`AddTorchProjectile` in `AnimationTests` and
  `ViewSyncEventsTests`. Suite **487/487** on `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64`
  and `browser-wasm` verified.

## 2026-12-22 — Contextual cursor with action icons

- **Own pointer:** the system pointer is hidden when the game draws the cursor
  (optional `ICursorVisibilityPlatform` in `INativePlatform` + `GraphicManager.SetCursorVisible`,
  implemented on macOS/CoreGraphics, Windows/`ShowCursor`, Linux/X11 and web/canvas). `HudController`
  draws `ui_cursor_arrow.bmp` or the action icon under the mouse and exposes `CurrentCursorIcon`.
- **Covered actions:** the world resolves `axe` when chopping trees, `hunt` when hunting, `attack` when
  pointing at enemies, `repair` on damaged buildings, `build` on construction/placement, `move` when moving,
  `worker` to assign crew and `mount`/`embark` for transport; the 4×3 grid, menus,
  options, wiki, overlays and text fields attach their icon to each hover `Region`. Added
  `ui_i_axe.bmp`, `ui_i_move.bmp`, `ui_i_mount.bmp`, `ui_i_embark.bmp` and `ui_cursor_arrow.bmp`
  (223 UI BMPs, 77 icons), generated by `docs/scripts/macos/generate_ui_assets.py`; no new text keys
  (1073 EN/ES/FR keys) and no simulation, saving or `SimHash` changes.
- **Tests and verification:** `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud`
  and `UiThemeAndHudTests.ContextualCursorIcons_ShouldMapActionsAndExposeArtwork`; suite
  **489/489** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`.
## 2026-12-22 — Building icons, visual fixes and logical unlocking of constructions

- **Unique construction icons:** `docs/scripts/macos/generate_ui_assets.py` now generates 70 unique
  32×32 icons (`ui_i_b_<id>.bmp`) from each building sprite, with silhouette, shadow and
  obsidian/bronze frame. The helots' palette (`DrawBuildGridHud`) stops using generic
  portraits and shows these icons; the cursor uses the same unique icon when hovering over each
  construction. `UiTheme.DrawIconCell` preserves the square aspect ratio and reserves space for the
  cost label, avoiding deformed icons.
- **Fixed icons:** `gather` (harvest basket with wheat ears), `sell` (coins with
  green profit arrow) and `train` (helmet with crest and green plate) are redesigned, clearer at 32 px;
  `axe`, `move`, `mount`, `embark` and the rest of the action icons are kept.
- **Logical unlocking:** `SimWorld.IsBuildingUnlocked` checks that the prerequisite building
  is **completed** (`requiresBuilding`, including upgraded forms `palace`, `sanctuary` and
  `palace_of_the_pharaoh`) and that the technology is researched (`requiresTech`).
  `GetUnlockedBuildings` feeds the helots' palette, which only shows the available
  constructions; `RtsGame.IsPlacementValid`, `BeginPlacement`, AI and alerts use the same
  predicate. `gamedata.json` defines chains per faction: basic economy, barracks/archery range,
  workshop, stone walls after barracks, gates/traps after stone wall, siege after siege
  workshop, forge/arena/gymnasium with technologies (`discipline`, `spartiate_mobilization`),
  cavalry/shipyards after previous buildings and advanced Persian/Egyptian buildings after
  technologies (`dual_sword_combat`, `aishma`, `spirit_shift`, `improved_balance`,
  `strength_of_the_nile`). The research grid filters faction technologies and marks
  those that still require another technology.
- **Tests and verification:** new `test/Sim/UnlockProgressionTests.cs` (4 cases),
  `UiThemeAndHudTests.BuildingIcons_ShouldProvideUniqueArtworkForEveryBuildableStructure` and
  `RtsGameStateTests.Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`;
  suite **495/495** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`;
  290 UI BMPs (144 icons, including 67 building icons).

## 2026-12-22 — Tactical map preview in Custom Game

- **Preview data:** `SkirmishBuilder.BuildPreview` reuses the deterministic placement
  of `Build` and returns `SkirmishPreview` (`SkirmishPreview.cs`) with terrain, nodes, initial bases
  per player and wood/gold/food counters; it does not modify the simulation or
  saving.
- **Interface:** `HudController.MapPreview.cs` draws the real map with terrain colors, nodes,
  numbered bases with the configured color and a resources/bases legend; `DrawCustomGame` also shows
  size in tiles, description and difficulty in a non-overlapping layout. The preview is
  cached per map/factions/rivals and updates when the configuration changes.
- **Texts, tests and verification:** 5 new EN/ES/FR keys (1078 identical); new
  `test/Missions/MapPreviewTests.cs` (2) and
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend`; suite
  **498/498** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`;
  native capture of `custom` reviewed.

## 2026-12-22 — Fullscreen by default and Window option

- **Engine:** new optional contract `IWindowModePlatform` (`SetFullscreen`/`IsFullscreen`) and
  `GraphicManager.SetFullscreen`/`IsFullscreen`; implemented on macOS (`toggleFullScreen:` with
  transition handling), Windows (`WS_POPUP` window over `rcMonitor`), Linux (EWMH message
  `_NET_WM_STATE_FULLSCREEN`) and web (Fullscreen API).
- **Game:** `PlayerProfile.Windowed` (false by default) and persistence in `ProfileStore`;
  `RtsGame.ApplyResolutionFromProfile` opens fullscreen unless `Windowed=true`, and
  `ToggleWindowMode` in Options → Video → Display mode toggles and saves the preference. On
  macOS the window resolution is applied after completing the fullscreen exit.
- **Texts, tests and verification:** 4 new EN/ES/FR keys (1082 identical); persistence and
  toggling tests in `MultiProfileAndOptionsTests`/`RtsGameStateTests`; suite
  **498/498** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`;
  verified default fullscreen launch (3840×2160 framebuffer) and `Windowed=true` profile
  at 1280×720, with native capture of Options.

## 2026-12-22 — Showcase units in Custom Game

- **Starting composition:** each participant (human or AI, also in multiplayer) receives, in addition
  to its workers and soldiers, a horse of its faction with rider, a special mount with its
  riders (Lacedaemonian battle chariot, Persian war elephant or Egyptian heavy chariot, with
  driver when required) and a siege machine with crew (catapult, Persian ram or
  stone thrower).
- **Data and simulation:** `StartUnitDef` adds `carrierIndex` and `asCrew` (parsed in
  `GameDataJson` and validated in `GameDatabase.ValidateMission`); `SimWorld.Initialize` mounts
  riders and assigns crew after creating the initial units, preserving saving and
  `SimHash`; `SkirmishBuilder.FindUnitSpot` searches rings up to radius 12 to place the
  groups without overlaps.
- **Tests and verification:** new `test/Missions/SkirmishStartingForcesTests.cs` (4 cases:
  3 factions + multiplayer); suite **502/502** on `net8.0`/`net10.0` Debug and Release, AOT
  `osx-arm64` and `browser-wasm`; 1082 EN/ES/FR keys unchanged.

## 2026-12-22 — Construction palette with visible locked items

- **Helots' palette:** `DrawBuildGridHud` and the legacy palette show the entire buildable catalog
  of the faction with its unique icons: first the unlocked constructions and
  then the dimmed locked ones with a `LOCK` label, own cursor and tooltip with the required building or
  technology; locked ones do not start placement. `CycleBuildPalette` pages the complete
  catalog.
- **Tests and verification:** extended
  `RtsGameStateTests.Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`
  to check the locked icon, `LOCK` label and rejected click; suite **502/502** on
  `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`.

## 2026-12-22 — Gold deposit next to each base in Custom Game

- **Custom maps:** `SkirmishBuilder.EnsureBaseGoldNodes` adds an own `gold` node
  near each participant's base (human or AI, also in multiplayer) in the first free
  cell closest to that seat than to any other, without overlapping buildings, walls or
  units; the tactical preview reflects the new nodes.
- **Fair AI:** `AiDirector.FindOwnGoldNode` chooses the deposit closest to the AI's seat and
  discards those closer to another base, preventing it from building the mine next to the player's
  base; support for campaign maps with more distant deposits is kept.
- **Tests and verification:** new `test/Missions/SkirmishGoldDistributionTests.cs` (2 cases:
  own node per base on all maps/capacities and AI mine far from the human base);
  suite **504/504** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`;
  1082 EN/ES/FR keys unchanged.

## 2026-12-22 — Larger, unique and decorated maps

- **Own layouts:** new `docs/scripts/macos/map_layouts.py` with **25 deterministic layouts** (24 public + 1 Debug-only testing
  field) and safe zones for bases/anchors. The **12 campaign missions** have their own map and `mapId`: `mountain_pass`,
  `persian_heartlands` and `nile_valley` (56×40) and the nine `sparta_*`/`persia_*`/`egypt_*` missions
  (48×40). The **9 custom maps** stop reusing campaign templates: each uses
  `mission_custom_*.json` with `mapId` `custom_*` and its own size (Waterway/Thirst 56×40, Six Roads
  48×40, Oasis/Archipelago/Ancient Sign 48×32, Over the River/Lake of War/Eternal Enmity 40×32);
  the **3 special templates** (`special_hot_gates`, `special_royal_road`, `special_nile_delta`)
  have their own layout of 48×32/48×40. `MissionCatalog.CustomTemplates` +
  `FindCustomTemplate`/`FindTemplate`, `GameDatabase.LoadMission` and `FrontEndCatalog.Maps` use
  their own templates; the tactical preview and `SkirmishBuilder` work on the real maps.
- **More depth without clutter:** rivers with fords, deltas, coasts, oases/wells, islands with causeways,
  passes and ridges; more nodes per map (16–22 wood, 4–7 gold and 5–9 hunt) placed
  deterministically away from buildings, units, walls and anchors; `prepare_bases` only replaces rock/water
  with walkable terrain. Opposing bases are connected by walkable land on the 25 maps (24 public + 1 Debug testing map).
- **Terrain and thematic decoration:** `docs/scripts/macos/generate_terrain_assets.py` adds shore and
  forest-edge transitions, blended shadows and **12 thematic procedural decorations per map**
  (columns, shields, faction banners, braziers, mosaics, obelisks, palms, altars,
  amphorae, bones, shipwrecks, reeds, shells or flowers), avoiding bases, nodes and anchors. Chunks are
  written as **8-bit indexed BMPs** (≤256 colors, ~65 KB) to keep the repository and
  packing lightweight: **748 chunks** for the 25 `mapId`s (24 public + 1 Debug testing map; 72 obsolete chunks from
  `coast`/`desert`/`plain`/`islands` are removed). `generate_assets.py` also enriches the base tiles of
  grass, sand, water, rock and forest.
- **Texts and data:** 11 new `wiki.map.*` keys per language (**1093 identical EN/ES/FR keys**)
  for the campaign `mapId`s; `mission_thermopylae/persia/egypt` regenerated with their 56×40 maps.
- **Tests and verification:** new `test/Missions/MapLayoutTests.cs` (3 cases: sizes/uniqueness/
  nodes, existence of the 748 256×256 chunks in `assets.pack`, base connectivity) and updated counts
  in `GameDataTests`/`CampaignTests`/`CampaignStarsTests`; suite **507/507** on
  `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and `browser-wasm` published; native AOT
  captures of Custom Game (Waterway 56×40 with 8 slots and preview) and of `sparta_coast` reviewed.

## 2026-12-22 — Polished gameplay HUD and confirmations before exiting or abandoning

- **Clean top bar:** `HudController.Skin.cs` reduces the nine gameplay shortcuts to
  only the two that apply inside the battle: **help** and **mute/audio** (hero portrait
  included). Campaign/missions, options, language, debug, event log, wiki and tips
  no longer appear in the top bar; they remain accessible from pause, Options or their keys
  (`M`, `F1`, `F2`, `F3`, `F12`).
- **Options without window changes in gameplay:** when Options is opened from a battle,
  resolution, display mode and the Network tab are hidden (only Video/Audio/Game/Controls remain),
  a note is shown indicating that display mode and resolution are managed from the main
  menu, and **Restore values** keeps `Resolution`/`Windowed` and does not call
  `ApplyResolutionFromProfile`.
- **Modal confirmations:** new `ConfirmDialogVisible` state in `RtsGame` (`AskConfirmation`,
  `AcceptConfirmation`, `CancelConfirmation`, `HasUnfinishedBattle`) and `HudController.Confirm.cs`
  which draws a centered panel over any screen, clears the lower regions, blocks
  background clicks/keyboard and pauses the simulation (also the network). Confirmation is requested with
  Yes/Cancel (Intro/Esc) before: exiting the game (menu/pause/Esc), abandoning to the main menu,
  restarting the scenario, changing mission/Campaign, loading over an unsaved battle,
  overwriting an occupied slot, deleting a slot, deleting a profile, resetting progress or leaving
  a multiplayer room. Direct low-level actions use internal `...Now` methods to avoid
  duplicating dialogs.
- **Texts, tests and verification:** 34 new EN/ES/FR keys (`confirm.*` and
  `options.in_game_window_note`; **1127 identical keys**). New tests in
  `RtsGameStateTests` for abandoning/exiting/restarting/changing mission with cancellation and acceptance,
  dialog rendering, slot overwrite/deletion/loading, in-game options and reset without
  changing window; top bar cursor updated to help/audio. Suite **512/512** on
  `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and `browser-wasm` published; native AOT
  capture of gameplay reviewed with the clean top bar.

## 2026-12-23 — Global UI polish: opaque tooltips, no overlaps and fitted texts

- **Legible tooltips:** `HudController.DrawTooltip` changes the translucent background for an **opaque**
  one (`Color(6, 8, 11, 255)`) with golden border, inner line, shadow and 10 px padding; wraps
  text at 46 columns, splits long words in `Wrap` and keeps the box inside the viewport.
- **Main menu without a split title:** the emblem and title (`ANCIENT WARS` / `SPARTA` /
  subtitle) live on their own **opaque plaque** with frame, line and ornament, placed **below**
  the top strip (`y = 74`), with `FitText` for the three languages; the 104×104 emblem and
  texts no longer cross the menu line.
- **No overlaps in HUD and overlays:** the idle workers icon leaves the side column of the
  minimap and is placed above it; the F12 log is drawn on the right (without covering objectives
  or notices) and before pause/end; the diplomacy panel moves to leave the objectives column
  free; the tutorial tip is hidden when there is any modal or game overlay (chat,
  diplomacy, log, designer, confirmation); `InkSolid` moves to alpha 255 so solid panels do not
  show the background through.
- **Texts and icons inside their cell:** real widths in pixels for descriptions/notes of
  Options, Custom Game, Load/Save, Multiplayer (create/join), profiles and credits;
  `FitText` in session rows, room map, profile achievements, status notices and wiki and
  cinematic help; designer name/team texts and the Custom Game hint are separated from the edge;
  building upgrade tooltips use the localized name; the Join room list shows at most 5
  rows centered on the selection.
- **Tests and verification:** new tests `MainMenu_ShouldRenderUnsplitOpaqueTitleAndOpaqueClampedTooltip`,
  `HudOverlays_ShouldHideTutorialAndAvoidObjectivesColumn` (RtsGameStateTests) and
  `HudController_Wrap_ShouldSplitLongWords` (UiThemeAndHudTests); suite **512/512** on
  `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and `browser-wasm` published; native AOT
  captures reviewed of the main menu, Custom Game ES, diplomacy FR and Debug captures ES/FR
  of all screens. No changes to the 1127 EN/ES/FR keys.

## 2026-12-23 — Paid and timed equipment retraining

- **Simulation rule:** changing the loadout of an already trained unit is no longer free.
  `EquipCommand` is replaced by `RetrainUnitCommand` (`buildingId`, `unitIds`, `unitDefId`,
  `loadout`); `SimWorld.HandleRetrainUnit` requires an own complete building that trains the class,
  validates and atomically charges resources and loot stock per copy with
  `UnitDesigner.PlanRetrain`, and blocks the units in `UnitState.Retraining` with a timer.
  `UpdateRetraining` applies the loadout only on completion; meanwhile units ignore
  orders and do not fight, but remain attackable and can die without applying the change.
  `FindRetrainBuilding` prioritizes the appropriate building (barracks/school for melee, archery range
  for archers).
- **Persistence, network and saving:** retraining fields (`IsRetraining`,
  `RetrainRemaining`, `RetrainTotal`, `RetrainLoadout`, `RetrainBuildingId`) are saved in
  `SaveState`/`SaveStore`, included in `SimHash`, cleared on death or capture and travel
  over `NetworkProtocol` (`RetrainUnitCommand` replaces `EquipCommand`).
- **Interface:** the selection panel shows equipment as informative rows with its icon and a
  **Retrain** button; the designer opens in `DesignerRetraining` mode with title, hint and aggregate
  group cost, and units in training show status/progress in the world and a reduced
  order grid. New EN/ES/FR texts (`cmd.retrain*`, `tip.retrain`,
  `hud.retrain*`, `hud.retraining*`, `state.retraining`, `alert.retrain_*`; 1181 keys).
- **Tests:** `RetrainingTests` (4: cost/time/blocking, vulnerability and death, group price
  with stock/research, save roundtrip), `UnitDesignerTests` (10), `EconomyTests`,
  `NetworkProtocolTests` and `RtsGameStateTests.Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress`.
- **Verification:** suite **521/521** on `net8.0`/`net10.0` Debug and Release (includes the tests of
  equipment icons/animations from the next section); AOT `osx-arm64` and `browser-wasm`
  published; native/Debug captures reviewed of the retraining designer EN/ES/FR.

## 2026-12-23 — Own icons and animations per weapon and equipment

- **Unique icons (16):** `generate_ui_assets.py` generates `ui_i_equip_<id>.bmp` (32×32) for each
  piece of `gamedata.json` with a distinctive silhouette (fists, short/long/heavy spears, sword,
  dual swords, war axe, short/long bows, pelta, aspis, ram, catapult stone,
  naval ram, tusks and ballista). `UiAssets.EquipmentIcon` exposes them and they are used in the selection
  panel, designer/retraining rows, workshop crafting grid and
  wiki (`WikiCatalog.BuildEquipment` uses `equip_<id>` instead of a generic icon).
- **Animations per weapon/equipment (16 sheets):** `generate_animation_assets.py` adds
  `e_<id>_sheet.bmp` (6×30, 48×48 cells, 5 canonical views) with drawing and attack differentiated
  per piece (`game_art.py`: thrusts, slashes, chops, bows with draw, dual swords,
  shields, ram, stone, ram, tusks, ballista). The 14 humanoid military units are
  generated with a body sheet without baked-in weapon/shield; `AnimationLibrary.EquipmentSheet`/
  `EquipmentClip`/`UsesEquipmentOverlay` and `ViewSync` create and synchronize the
  `WeaponOverlay`/`ShieldOverlay` layers of the live loadout (direction, mirroring, clip, hit tint and
  cleanup on death/recapture).
- **Art and documentation:** 312 UI BMPs (163 icons), 165 animation sheets (67 units + 16
  equipment + 6 fauna + 70 buildings + 6 props), docs updated in `03`, `04`, `05`, `09`, `12`, `14` and
  `README`.
- **Tests and verification:** `EquipmentVisualTests` (3: unique icons + wiki, unique 6×30 sheets
  and 14 units with overlay), `AnimationTests`/`ImageLoadingTests`/`WikiCatalogTests`; suite
  **521/521** on `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and `browser-wasm` published;
  reviewed captures of selection with icons, retraining designer EN/ES and equipment wiki.

## 2026-12-23 — Hidden system mouse and reduced game pointer

- **Cursor size:** in `HudController.Cursor.cs` contextual icons go from 30 to 22 px and
  the default `ui_cursor_arrow.bmp` arrow from 28 to 20 px, with hotspot at the tip and adjusted shadow;
  they no longer cover equipment icons.
- **Hide the system mouse:** `RtsGame.OnUpdate` forces `SetCursorVisible(false)` on every
  active frame; `MacNativePlatform` adds `NSCursor.hide`/`unhide` alongside
  `CGDisplayHideCursor` and `WinNativePlatform` uses `ShowCursor`, `SetCursor(NULL)` and a
  `WM_SETCURSOR` guard that returns 1 while the cursor is hidden (restores the arrow on exit).
- **Verification:** sample suite on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and
  `browser-wasm` published; Debug captures of selection/designer/wiki reviewed.

## 2026-12-23 — Ecosystem hunting fauna with movement, fleeing and improved scale

- **Species and ecosystems:** new `Game/Sim/AnimalSpecies.cs` with 6 native species — deer
  (`deer`), ibex (`ibex`), boar (`boar`), gazelle (`gazelle`), oryx (`oryx`) and ostrich
  (`ostrich`)— and deterministic classification of the 25 templates (24 public + 1 Debug testing map) by `mapId`, weather and terrain
  (`highlands`, `plains`, `forest`, `desert`, `nile`, `wetlands`, `coast`, `islands`). Each
  `hunt` node receives a native species and biomes mix at least two.
- **Behavior:** `Game/Sim/SimWorld.Animals.cs` moves animals each tick inside their
  territory (`Home`, radius ~6 tiles), with deterministic roaming/grazing, fleeing when a
  worker or soldier approaches and cornering at close range; they update their cell and occupancy of
  `MapGrid`/`SimPhysics`. `UpdateHunting` chases and harvests moving animals until meat is depleted
  and returned to the drop-off. The full state (`Species`, position, home, target,
  timer and orientation) enters `NodeSave`/`SaveStore` and `SimHash`.
- **Art and scale:** new `docs/scripts/macos/animal_art.py` draws 6 base 64×48 BMPs and 6 4×1 stride/grazing
  sheets (deer with antlers, ibex with curved horns, boar with bristles and tusks,
  gazelle with lateral stripe, oryx with straight horns and ostrich with neck/pink legs). In
  `ViewSync` uses `p_animal_<species>_sheet.bmp`, mirrored according to `Facing`, faster animation
  when moving, proportional shadow and depth by `Y`.
- **Tests and documentation:** `AnimalEcologyTests` (4: ecosystems/species, deterministic roaming
  and cells, hunting fleeing prey, saving with `SimHash`) and `AnimalArtTests` (1: unique art and
  scale); sample suite **545/545** on `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and
  `browser-wasm` published; docs `03`, `04`, `05`, `07`, `09`, `14`, `README` updated and
  total sheets **165** (67 units + 16 equipment + 6 fauna + 70 buildings + 6 props).

## 2026-12-23 — Epic cinematic narration (movie-trailer narrator voices)

- **Voices:** `generate_cinematic_audio.py` chooses per language the best installed male voice
  (`Daniel` in English, `Reed` in Spanish, `Thomas` in French; with alternatives and fallback
  `Mónica`/`Paulina`), at ~158 words/min and with theatrical pauses (`[[slnc]]`) after sentences and
  clauses, instead of flat reading at 170–174 wpm.
- **Cinematic post-processing (standard Python):** pitch resampling ×0.90 (~-1.8
  semitones and ~11 % slower), 68 Hz high-pass, 165 Hz chest boost (+3.6 dB), presence EQ
  330 Hz/+1.4 dB and 3.1 kHz/-2 dB, air 6.2 kHz/+1.2 dB, soft compressor, warm
  saturation and three-line room reverb with 0.32 s tail; normalization to -0.5 dBFS.
- **Assets:** the **123 WAVs** are regenerated (`Assets/Audio/Voice/Cinematics/`, 16 kHz mono,
  ~32 MB) and the durations of the 41 shots in `cinematics.json` are updated to accommodate the
  pauses and slower pacing; the catalog stays at 289 WAVs (~54 MB).
- **Documentation and tests:** `13-audio.md`, `05-2d-rendering-and-assets.md`, `02-current-status.md`
  and this log updated; sample suite on `net8.0`/`net10.0` Debug and Release, AOT
  `osx-arm64` and `browser-wasm` published.

## 2026-12-23 — Debug-only testing map with full roster per faction

- **Debug/Release catalog:** `MissionCatalog.TestingGroundsId`, the tenth conditional entry of
  `MissionCatalog.CustomTemplates` and `FrontEndCatalog.DebugMaps` (with `CustomMapInfo.IsDebugOnly`)
  add `testing_grounds`, visible in Custom Game only when compiled in `Debug` with the
  `[DEBUG]` label, note in the preview and a thirteenth row with reduced padding to
  fit in the panel. In `Release`, `DebugMaps` is empty, `FindMapByTemplate`/`FindCustomTemplate`/
  `HasTemplate` do not expose it and `SkirmishBuilder` falls back to the normal template.
- **Map and art:** `docs/scripts/macos/map_layouts.py` and `docs/scripts/macos/generate_campaigns.py` generate
  `mission_testing_grounds.json` (`custom_testing_grounds`, 72×56, 8 slots, 63 chunks, 29×23
  esplanade reserved for the camp and private dock for harbors/ships);
  `docs/scripts/macos/generate_terrain_assets.py` and the tests update the total to **25 layouts / 748 chunks**
  (24 public / 685 in Release).
- **Testing experience:** with `testing_grounds`, `SkirmishBuilder` places all buildings and
  units of the chosen human faction (Lacedaemonians, Persians or Egyptians), provides 5000 of
  gold/wood/food, crews machines and ships, places ships on water, offers a free mode of
  24 h without rivals and supports up to 7 AIs. `GameDatabase.ValidateMission` allows initial naval
  units only on water (and land units only on land) and the Debug unlock grants all
  technologies and equipment.
- **Tests and documentation:** `TestingGroundsTests` (5 cases: Debug/Release availability, complete
  roster and options per faction, deterministic sandbox and 8-slot battle),
  `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction`,
  `GameDataValidationTests.ValidateMission_ShouldRequireNavalStartsOnWaterAndLandStartsOnLand` and
  conditional Debug/Release counts in `FrontEndCatalogTests`, `MapLayoutTests`, `CampaignTests`,
  `CampaignStarsTests` and `SkirmishGoldDistributionTests`; 1181 EN/ES/FR keys; sample suite
  **545/545** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm` published;
  Debug capture of Custom Game reviewed with the `(8) The Testing Grounds [DEBUG]` row.

## 2026-12-23 — Detailed, at-scale map preview for Custom Game

- **Board and scale:** `HudController.MapPreview.cs` draws the real map on a board with a
  faint grid, bronze frame with rivets and shadow; public maps share a common scale
  (56×40 reference) so that shapes and sizes are comparable at a glance, while the
  72×56 Debug testing field fits the frame. Rulers are added every 4 tiles (major ones
  every chunk), chunk grid (`SkirmishPreview.ChunkSize`), size labels and an 8-tile
  scale bar.
- **Terrain detail and markers:** hash-deterministic procedural textures for grass,
  forest canopies, sand specks, rock facets, waves and foam/sand on coasts; wood/gold/hunt
  nodes with their own symbols (canopy/trunk, gold coin, horned prey), bases with
  wall, battlements, flag and number (gold frame for the human player) and legend with the real
  `ui_i_wood/gold/food.bmp` icons.
- **Texts and tests:** new `custom.map_scale` key EN/ES/FR (**1181 identical keys**);
  `MapPreviewTests` checks `ChunkSize` and the new test
  `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`
  validates size/scale bar, terrain rect density and legend icons; sample suite
  **545/545** on `net8.0`/`net10.0` Debug and Release; AOT `osx-arm64` and `browser-wasm`
  published; Debug capture of Custom Game reviewed with the new tactical board.

## 2026-12-23 — Connected walls, hinged gates and garrisoned wall towers

- **Stable orientation and joints:** `ViewSync.BuildingFacadeDirection` always returns the front facade
  (0) so that gates, courtyards and entrances face the camera; walls, gates and towers
  use **4×32** connection sheets with **16 neighbor masks** (N/E/S/W) and **2 states**
  (closed/open gate or inactive/occupied tower), drawing straight segments, corners, crosses and
  end caps without gaps. `SimWorld.WallConnectionMask` connects only completed fortifications of the
  same owner; `AnimationLibrary.FortificationClip`/`UsesFortificationSheet` select the clip.
- **On-demand gates:** new `Building.GateOpen` property, `ToggleGateCommand` command
  (network, saving and `SimHash`), button on the building card and EN/ES/FR notices. When closed, the
  gate blocks enemies in pathfinding and physics while its owner and allies pass; when
  open it removes the static fixture and lets everyone through, showing the dark opening, raised portcullis
  and folded leaves in the animation sheet.
- **Wall towers:** three new definitions (`watchtower`, `persian_watchtower`,
  `egyptian_watchtower`, 1×1, 4 garrison slots, 8 tiles of range, 10 damage and 1.5 s
  cooldown) are built only on an own completed wall segment, replace it,
  are completed with a helot and house up to 4 land units or artillery pieces via
  `GarrisonCommand` (right click on the tower with selected units or release-garrison
  button). Garrisoned units remain hidden, immobile and invulnerable to orders,
  leave physics and rendering, and the tower fires arrow volleys at visible enemies;
  when releasing or destroying the tower the garrison reappears in adjacent free cells. State,
  cooldown and garrison are saved, hashed and serialized over the network.
- **Data, art and UI:** `gamedata.json` moves to **70 buildings** (21 Lacedaemonian buildable ones),
  28 new EN/ES/FR keys on top of **1181** total, 70 base building sprites and **70 building
  sheets** (58 standard 4×8 + 12 fortification 4×32); total **165 `*_sheet.bmp` sheets**,
  **312 UI BMPs** and **163 icons** (3 new tower icons). The building card and panel
  show gate or garrison status, the contextual cursor indicates garrison over a tower and the
  wiki adds tower and hinged gate labels.
- **Tests and verification:** `FortificationsTests` (5: masks and corners, opening/closing with
  movement, physics and saving, validation and wall replacement, garrison/volley/saving
  and release upon destruction), `AnimationTests.FortificationClipsShouldCoverEveryMaskAndState`,
  `RtsGameStateTests.FortificationControls_ShouldValidatePlacementToggleGatesAndGarrisonTowers`,
  extensions of `ArtScaleTests`/`NetworkProtocolTests`/`GameDataTests`/`WikiCatalogTests` and
  sample suite **545/545** on `net8.0`/`net10.0` Debug and Release, with AOT `osx-arm64` and
  `browser-wasm` published.

## 2026-12-23 — Short custom selection voices for the 67 units

- **67 own voices:** `docs/scripts/macos/generate_audio_assets.py` adds `generate_unit_voices`/`make_unit_voice`,
  which read `gamedata.json` and synthesize a short, distinct vocalization per unit in
  `Assets/Audio/Voice/Units/voice_unit_<id>.wav` (22.05 kHz mono 16-bit, normalized peak 0.60,
  duration **0.19–0.43 s**, 67 unique files, ~0.9 MB). The profile derives from faction, class and role:
  deeper for heroes/heavy, higher for light, workers, priests and priestesses, and
  own calls for horses, camels, elephants and panther; siege and ships receive a brief
  crew vocalization.
- **Catalog and occasional playback:** `AudioCatalog.UnitVoiceIds`/`UnitVoiceId`/`UnitVoiceResource`
  register the 67 `voice.unit.<id>` clips on the `Voices` bus (gain 0.5, 9 s cooldown, 1
  instance); `AudioCatalog` totals **289 clips** (10 music, 3 ambience, 70 SFX, 206 voices = 83
  unit cues + 123 narrations) and **289 WAVs (~54 MB)**. `GameAudio.PlayUnitSelectVoice` imposes
  a global interval of **2.4 s** (`UnitSelectVoiceGap`), ignores requests during narration and
  falls back to the faction voice if the clip were missing. `RtsGame.PlayUnitSelectVoice` alternates selections
  (heroes always try) and is invoked on individual click, box, same type, group, idle worker
  or hero portrait, in addition to keeping the short `select.unit`/`select.hero` click; worker
  units are no longer excluded.
- **No saturation:** peaks limited per clip, minimum durations, a single instance per voice,
  9 s cooldown per unit, 2.4 s between selection voices, ~50 % spoken selections and
  silence during cinematics; volume still passes through the `Voices` bus and the profile mix.
- **Tests and documentation:** `GameAudioTests` (4 cases: 289/206 catalog, 67 unique voices
  paired with `gamedata.json` and duration ≤0.5 s in `assets.pack`, global interval and suppression
  during narration); `13-audio.md`, `07-test-plan.md`, `02-current-status.md`, `05-2d-rendering-and-assets.md`,
  `09-data-guide.md`, `11-encyclopedia-and-gap.md`, `15-v1-release.md`, `README.md` and this
  log updated; sample suite **545/545** on `net8.0`/`net10.0` Debug and Release, AOT
  `osx-arm64` and `browser-wasm` published.
## 2026-12-23 — HUD in non-overlapping columns and pause without quick mission switching

- **Separate responsive columns:** `HudController` computes shared bounds
  (`HudObjectivesWidth`, `HudEventLogWidth/X`, `HudPanelsBottom`,
  `TryGetHudTutorialBounds`): objectives and notices stay in the left column (`x=56`, width
  230–306), tips in the upper center column between both (width up to 640, fitted text and still
  visible when the F12 log is open) and the event log in the right
  column (width 300–430). Notifications and the log clip text/rows and
  stop above the bottom bar; at 1280×720 and 1024×768 the three panels do not overlap
  when opening/closing objectives, tips or log. Modal overlays (diplomacy, help, pause,
  designer, confirmation) still hide the tip.
- **No quick mission switching:** the "Campaign" button is removed from tactical pause
  (now 8 buttons), the `M` key/`mission_menu` leaves `KeyBindingCatalog` and gameplay key handling
  (19 remappable actions); the EN/ES/FR tips and wiki are updated so they
  no longer announce `M`.
- **Tests and documentation:** `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated`
  (checks bounds and absence of overlaps at 1280×720 and 1024×768, tip visible next to the
  log and hidden in diplomacy) and `PauseMenu_ShouldNotOfferQuickMissionSwitching` (pause without
  "Campaign" and unbound action); `12-original-interface.md`, `02-current-status.md`,
  `07-test-plan.md`, `11-encyclopedia-and-gap.md`, `15-v1-release.md`, `README.md` and
  this log updated; sample suite **545/545** on `net8.0`/`net10.0` Debug and Release,
  AOT `osx-arm64` and `browser-wasm` published.

## 2026-12-23 — Render/UI optimization and selectable 30/60/120 FPS limit

- **OpenGL pointers and shared textures:** `Gl.GetCommand` caches native delegates per
  resolver generation (previously every GL call ran `dlsym` and created a new marshalling stub; the
  real profile went from ~24 FPS to ~60 FPS with this cache alone). `TextureUploader`
  adds `GetOrCreateSpriteTexture`/`ClearSpriteTextureCache` to share one GPU texture per
  resource among all views (units, water, effects) instead of uploading one copy per sprite;
  `Sprite.BeginRenderPass`/`EndRenderPass` reuse program, VAO, blend and texture binding in
  contiguous passes, and `ViewSync.RefreshSpriteTextures` invalidates the cache when quality changes.
- **Less per-frame work in UI and animation:** `UiRenderer` caches sampler locations
  (`uFont`/`uImage`) and `GlBufferDataSpan` fixes the span without copying to `ArrayPool`; `BitmapFont`
  uses a direct ASCII table for glyphs; `AnimationLibrary` caches sheet names and clips for
  unit/building/fortification/ambient/effect to avoid allocating objects or concatenating strings per
  entity and frame.
- **Selectable FPS limit:** new `PlayerProfile.FpsLimit` (default **60**, valid
  **30/60/120**) persisted in JSON and normalized; `GraphicsOptions.FpsLimits`,
  `IsSupportedFpsLimit`, `NormalizeFpsLimit` and `CycleFpsLimit`; `RtsGame.CycleFpsLimit`/
  `ApplyFpsLimit` push the value to `GraphicSetting.TargetFrames` live and Options → Video adds
  the "Frame limit" row with `options.fps_applied` status (EN/ES/FR, **1181 keys**).
  `ContextHandler` reads the target on each frame, uses `Stopwatch` + hybrid wait sleep/spin
  (`ResolveTargetFrameDuration`/`WaitForFrameDeadline`) to sustain 30/60/120 FPS, disables
  driver vsync on macOS via `ISwapIntervalPlatform` (`NSOpenGLContext setValues:forParameter:`)
  and limits the web loop by skipping extra `requestAnimationFrame` callbacks.
- **Tests and documentation:** `GraphicsOptionsTests.ShouldValidateAndCycleFpsLimits`,
  `AnimationTests.SheetAndClipLookupsShouldReuseCachedInstances`, extensions of
  `ProfileStoreTests` (`FpsLimit` roundtrip/legacy/invalid) and `RtsGameStateTests` (in-game Options and
  main menu show the limit, `ApplyFpsLimit` updates `TargetFrames` and Reset
  returns to 60); `04-technical-architecture.md`, `02-current-status.md`, `06-roadmap.md`,
  `07-test-plan.md`, `11-encyclopedia-and-gap.md`, `12-original-interface.md`,
  `15-v1-release.md`, `README.md` and this log updated; sample suite **545/545**
  on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm` published.

## 2026-12-23 — Screenshots, trailers and README with complete gallery

- **Reproducible capture in the engine:** `GraphicManager` adds `RecordRawPath`,
  `RecordFrameLimit`, `ExitAfterRecord` and `ProcessRawRecording`, which read the back buffer
  (`glReadPixels`, RGBA) before `SwapBuffers` and write it to a file or FIFO; `RtsGame` enables it
  with `ALIS_RTS_RECORD`/`ALIS_RTS_RECORD_FRAMES` and adds `ALIS_RTS_TRAILER=1` with a 60 s
  script (main menu → faction selector → campaign → cinematic → base/economy → march →
  battle with reinforcements → fleet → diplomacy → F12 log → help → pause → final battle).
  Also added: `ALIS_RTS_CAMERA=x,y[,zoom]`, `ALIS_RTS_SELECT_UNIT`/
  `ALIS_RTS_SELECT_BUILDING`, `eventlog`/`help` screens and resolution of `ALIS_RTS_MISSION`
  via `MissionCatalog.FindTemplate` (missions, custom, special and Debug `testing_grounds`).
  No changes to rules, simulation, `SimHash`, saving or network.
- **20 screenshots and 3 trailers:** `screenshoots/` gathers 20 1280×720 PNGs of real gameplay (menu,
  faction, campaign, cinematic, custom game, Video/Audio/Controls Options, wiki,
  save, base, economy, march, combat, hero, naval, diplomacy, F12 log, pause and
  designer) with an index in `screenshoots/README.md`; `videos/` contains
  `ancient_wars_sparta_trailer_15s.mp4`, `_30s.mp4` and `_60s.mp4` (1920×1080, 30 fps, H.264/AAC,
  original `music_war.wav` music) with an index in `videos/README.md`. All documents in
  `src/docs/`, the sample README and the root README include the screenshots and trailer links;
  the root README adds a complete Ancient Wars: Sparta section with features, content
  and gallery. Sample suite **545/545** unchanged and AOT/web verification maintained.

## 2026-12-23 — Centered testing field and camera with safe HUD margins

- **Testing map:** `docs/scripts/macos/map_layouts.py` shifts the `custom_testing_grounds` camp from
  `(2,2)` to `(8,8)` (29×23 tiles), its private dock from `x=30..39/y=13..24` to
  `x=36..45/y=19..30`, the road and the decoration; `base_coords` for `custom_testing_grounds`
  uses `p_main=(8,8)`, `e_main=(60,8)`, `p_base=(12,12)`. `SkirmishBuilder` updates
  `TestingCampMinCol/Row=8`, `TestingCampMaxColExclusive=37`, `TestingCampMaxRowExclusive=31`,
  adds `BaseAnchors` with an 8-tile margin for the 8 bases of the testing map (also in
  multiplayer) and limits land units to the camp and naval ones to water with margin 6.
  `generate_campaigns.py`/`generate_terrain_assets.py` reserve the new camp, the anchors and
  a 6-tile border ring for nodes/decoration; `mission_testing_grounds.json` and the 63
  `custom_testing_grounds` chunks are regenerated (47 modified BMPs).
- **No unplayable zones under the HUD:** `CameraRig` adds `SetScreenMargins` and `Clamp` widens the pan
  range in logical pixels: `RtsGame` sets `TopPlayfieldInset=340` and
  `BottomPlayfieldInset=192` when creating/readjusting the camera, allowing the map's top edge to be brought to
  `y≥340` (below the top bar, heroes, objectives/notices, tutorial and F12 log) and
  the bottom edge to `y≤528` (above the bottom bar and the floating idle-workers button). Any tile or unit can
  be moved by pan/zoom outside the HUD overlays and remains interactive.
- **Tests and documentation:** `TestingGroundsTests` validates margins ≥6 for human buildings, units and
  nodes of the testing field and ≥4 for the bases of the 8-player mode;
  `CameraRigTests.ShouldClampCenterWhenZoomedIn` validates the `340/192` margins (without changing the
  total count **561**). `02-current-status.md`, `05-2d-rendering-and-assets.md`,
  `12-original-interface.md` and `README.md` updated; no string changes (1181).

## 2026-12-23 — Redesign of confirmation icons (ok, check, cross)

- **From thin stroke to seal:** in `docs/scripts/macos/generate_ui_assets.py` the `ok`, `check` and `cross` cases of
  `draw_icon` abandon the polygonal check with an inner line (which looked like a thread/shadow) and become
  32×32 medallions with a gold/bronze ring, rivets, dark field (crimson/green/red) and thick central
  glyph with dark outline and beveled highlight. They keep their names
  (`ui_i_ok.bmp`, `ui_i_check.bmp`, `ui_i_cross.bmp`) and are used in confirmation dialogs,
  accept/cancel buttons, Options toggles and lists.
- **Tests and documents:** `UiThemeAndHudTests` verifies the 32×32 loading of the three icons;
  `12-original-interface.md` and `05-2d-rendering-and-assets.md` describe the redesign. No changes in
  strings (1181 keys) or test count (561).

## 2026-12-23 — Custom icons for upgrades, weapons and unit previews

- **Upgrade icons per faction:** `docs/scripts/macos/generate_ui_assets.py` adds `draw_tech_icon` and
  `make_tech_icons`, which generate **14 unique icons** `ui_i_tech_<id>.bmp` (axe forge, long
  bow, bronze cuirass, logistics, Spartan discipline, Spartiate mobilization, hoplite
  training, sharpshooting, dual sword combat, Aishma, spirit shift, strength of the Nile,
  fire breath and improved balance). The research grid uses
  `UiAssets.TechIconName(techId)` and the wiki sets `entry.Icon = "tech_" + id`; building
  upgrade buttons use the `b_<id>` icon of the target construction.
- **Unit and weapon previews:** `make_unit_previews` generates for the 67 units a 32×32 icon
  `ui_i_unit_<id>.bmp` (unit sprite with primary, secondary and shield weapon badges) and a 96×96
  portrait `ui_p_unit_<id>.bmp` with the icon row of its loadout (plus a deterministic accent
  per unit to distinguish even shared sprites such as `racer` and
  `persian_horse`). The training grid shows `unit_<id>` instead of the generic portrait;
  the designer overlays the active loadout icons on the portrait; the selection card and the
  workshop already showed the `equip_<id>` icons of the 16 weapons/shields.
- **Wiki and tests:** the wiki first uses `entry.Icon` (unit `unit_<id>`, building `b_<id>`,
  technology `tech_<id>`, equipment `equip_<id>`) and the unit detail uses the loading portrait
  `ui_p_unit_<id>.bmp`; `WikiCatalog.BuildBuilding` emits `b_<id>`. New tests
  `EquipmentVisualTests.EveryTechnologyShouldHaveAUniqueRepresentativeIconAndWikiIcon` and
  `EveryUnitShouldHaveAUniqueTrainingPreviewIconAndLoadoutPortrait` (uniqueness/hash of 14 techs, 67
  icons and 67 portraits) and `RtsGameStateTests.Hud_TrainingAndResearchGrids_ShouldUseCustomUnitAndTechIconArtwork`
  (3 new tests; total **561**). Assets: **460 UI BMPs** (244 icons, 204 portraits); no
  string changes (1181 keys).

## 2026-12-23 — Opaque panels and popups for a professional UI

- **End of transparency in menus and overlays:** `UiTheme` makes `Ink`, `InkSolid`, `Panel`
  and `PanelLight` opaque (alpha 255) and `DrawPanel`/`DrawButton`/`DrawIconCell` use opaque fills;
  outer shadows are reinforced and bronze/gold frames are kept. `HudController` makes
  `PanelFill` and `PanelSolid` opaque, and removes partial alphas from objectives, notices, tutorial,
  top bar, resource boxes, selection card, minimap, hero cards, construction palette,
  wiki/options/profiles/save lists and chat/diplomacy/designer panels.
- **Confirmations and popups:** `HudController.Confirm.cs` uses a fully opaque `InkSolid` panel
  and a dark `ModalScrim` (alpha 230) over the background, with shadowed message and opaque high-contrast
  buttons; pause, mission end, help, designer and diplomacy share the same
  modal scrim. `DrawPanel` with `solid` and without `solid` never lets the world or the
  menu behind show through.
- **Tests:** `UiThemeAndHudTests` verifies alpha 255 in the palette and solid panel fill;
  `RtsGameStateTests.ConfirmationDialogs_ShouldGuardLeavingAndDiscardingBattle` checks that the
  popup queues the opaque `InkSolid` panel and the full-screen scrim. No string changes
  (1181 keys) or count changes (545 tests); `12-original-interface.md`, `02-current-status.md` and
  `README.md` updated.

## 2026-12-23 — Smooth neural voices for cinematics

- **Neural TTS instead of `say`:** `docs/scripts/macos/generate_cinematic_audio.py` regenerates the **123 WAVs**
  of narration (41 lines × EN/ES/FR) with `edge-tts` (Microsoft Edge neural voices) and
  `ffmpeg`, at 24 kHz mono 16-bit, removing the pitch resampling, compression/saturation and
  reverb that made the previous voice-over sound robotic. Casting uses `en-US-ChristopherNeural`
  (narrator), `Guy` (Leonidas), `Andrew` (Xerxes) and `Eric` (Inaros) in English, `es-ES-AlvaroNeural`
  in Spanish and `fr-FR-YvesNeural` in French, with natural rhythm/pitch direction per speaker.
- **Mastering and dependencies:** silence trimming, DC removal, brief fades and
  peak normalization to 0.91; `docs/scripts/macos/requirements-cinematic-voice.txt` pins `edge-tts>=7.4.2` and
  `ffmpeg` is used to decode the neural MP3. The 123 WAVs (~45 MB) are
  versioned and require no network at runtime; `--update-durations` recalculates the 41 shots of
  `cinematics.json`. `13-audio.md`, `02-current-status.md`, `05-2d-rendering-and-assets.md`,
  `06-roadmap.md`, `08-risks-and-decisions.md`, `09-data-guide.md`,
  `11-encyclopedia-and-gap.md`, `docs/README.md` and `README.md` updated.

## 2026-12-23 — Cursor only changes in gameplay for helot actions

- **No cursor changes in menus or UI:** `HudController.DrawCursor` no longer reads
  `Region.CursorIcon`; any HUD region, button, construction palette, menu, options,
  wiki, pause, chat, diplomacy or overlay keeps the default arrow
  `ui_cursor_arrow.bmp` even when the pointer is over it. Regions keep their icon data
  for tooltips/art, but they do not affect the pointer.
- **Only helot actions in the world:** `GetCursorHint` requires at least one own selected helot/worker
  that can act. It shows contextual icons only for worker actions:
  wood/gold/hunt (`axe`, `build`, `hunt`), construction (`build`), repair (`repair`),
  crew (`worker`), embark (`embark`), move (`move`) and building placement (`build`).
  Exclusively military selections do not change the cursor, and enemy targets,
  own buildings in production, garrison or mount show at most their text hint with
  the default arrow. `AttackMoveArmed`/`PatrolArmed` do not change the icon either.
- **Updated tests:** `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud`
  covers helots (axe/repair/move), military selection without icon, HUD regions and main menu with
  default arrow; `Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`
  checks that the helot palette does not alter the cursor. No string changes (1181 keys) or
  test count changes (545/545); `12-original-interface.md`, `02-current-status.md`,
  `05-2d-rendering-and-assets.md`, `07-test-plan.md`, `08-risks-and-decisions.md` and `README.md`
  updated.

## 2026-12-23 — Rank formations, orientable preview and stance for the whole selection

- **Rank ordering:** `FormationLayouts` adds `FormationRole` (Front, Ranged, Siege, Worker) and
  reorders mixed selections from front to back: melee and animals, archers/ranged units,
  artillery/siege and heroes/helots at the end. In Line each rank occupies its row band
  (up to 8 per row) and in Column it is placed in that order behind the destination. The calculation uses the
  effective loadout range (`SimWorld.GetMaxWeaponRange`).
- **Preview and orientation:** `MoveCommand.Facing` (serialized in `NetworkProtocol`) and the
  `FormationLayouts.ComputeSlots(..., Vector2 facing)` overload orient the formation; units turn
  toward that direction when completing movement via `Unit.FormationFacing`/`HasFormationFacing`
  (included in saving and `SimHash`). In `RtsGame`, holding the right button on the ground starts
  `BeginFormationDrag`, updates the preview with `UpdateFormationDrag` and confirms with
  `CommitFormationDrag`; `HudController` draws the ghost destinations, the anchor and the orientation arrow.
- **Uniform stance:** `RtsGame.IssueStance` sends all own selected units and
  `SimWorld.HandleStance` resolves them even if they are idle; the grid's stance and
  formation buttons are marked active only when the whole selection matches.
- **Tests:** 3 in `FormationTests` (line/column ranks and orientation), 1 in `OrdersTests`
  (turn on arrival and saving/`SimHash`), 2 in `RtsGameStateTests` (preview/render/confirmation and
  global stance) and an extension of `NetworkProtocolTests` for `MoveCommand.Facing`; total **561**.

## 2026-12-23 — Visible slots and dynamic load in vehicles, animals and siege

- **Slot indicator:** `Unit.SlotCapacity` adds `CrewRequired + TransportCapacity`,
  `OccupiedSlots` counts actual crew and passengers, and `FreeSlots`/`HasSlotIndicator` feed
  `HudController.DrawUnitSlotPips`: a row of small squares above each visible carrier with
  yellow for occupied slots and gray for free ones.
- **Load mechanics:** `SimWorld.GetUnitLoadSpeedMultiplier` slows up to 18 % at full load,
  `GetUnitLoadDamageMultiplier` adds up to 20 % damage with passengers and
  `GetUnitLoadCooldownMultiplier` reduces cooldown by up to 15 %; charging adds an extra 25 %
  per passenger load. Values derive from already saved, deterministic lists.
- **Presentation:** `ViewSync` scales animation speed (1.25× empty → 0.75× full), sprite
  size (up to +6 %), warm tint, shadow (up to +12 %) and footprint interval according to `SlotLoadFraction`;
  carriers without slots do not change.
- **Tests:** `TransportAndSiegeTests.LoadedCarriers_ShouldUseSlotOccupancyAndModifyLoadStats`,
  `ViewSyncEventsTests.ViewSync_ShouldScaleCarrierAnimationAndVisualsWithOccupancy` and
  `RtsGameStateTests.Hud_ShouldDrawOccupiedAndFreeSlotPipsAboveCarriers` (+3; total **561**).
  Siege/mounts/naval wiki strings and crew hint updated in EN/ES/FR (1181
  keys with no count change).

## 2026-12-23 — Subtle selection indicator and overlays hidden under menus

- **Professional selection ring:** `UiTheme.Selection` drops to translucent jade (alpha 190) and
  `SelectionShadow` is added; `HudController.DrawUnitSelectionRing` draws a thin double stroke with
  shadow, reduced radius and soft pulse. The selected building outline becomes 1.5 px with
  shadow and the hit flash is toned down.
- **Clean menu layer:** `HudController.IsWorldOverlaySuppressed` avoids drawing world overlays
  when pause, help, confirmation, results, designer, mission menu or diplomacy
  are open; thus the scrim and opaque panels cover the battlefield without leaking
  green rings, bars, pips, order markers or previews.
- **Test:** `RtsGameStateTests.PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing`
  (+1; total **561**). Documentation and counts updated.

## 2026-12-23 — Autotiled pixel-art terrain, vehicle scale and visible fauna

- **Terrain with integrated autotiles:** `docs/scripts/macos/generate_terrain_assets.py` replaces straight
  transitions with continuous 2 px noise floors (grass, dirt/sand, forest and rock)
  with a soft palette and deterministic details, and applies 8-neighbor masks for rounded corners
  and cross-hatched edges between grass/sand/forest, wet beach and sea shores with
  foam and shallow water (deep swell keeps the inherited RNG flow), plus rock plateaus with lit bevel,
  cliffs with strata, cast shadow and boulders. The **748 chunks** of the 25 layouts are regenerated.
- **Rams, chariots and mounts at coherent scale:** `draw_ram_frame` becomes 64×48 and
  `draw_chariot_frame` becomes 72×56 (full horses, spoked chariot, crew and scythes);
  `ViewSync.UnitBaseVisualScale` applies 1.18× to horses, camels and steeds also to their shadow;
  base sprites, animation sheets and UI previews are regenerated; `ArtScaleTests` and
  `ViewSyncEventsTests` updated.
- **Visible and reactive fauna:** territory of 13 tiles, roaming radius 8, flee at 4.8, shorter
  initial waits, reachable targets with `IsAnimalPathClear`, obstacle avoidance and
  retry in corners; new test
  `AnimalEcologyTests.CampaignAnimalsShouldRoamVisiblyAcrossTheMap` (+1; total **561**).
- **Verification:** 561/561 in `Debug net8.0`, `Debug net10.0`, `Release net10.0` and
  `Release net8.0`; AOT `osx-arm64` publication and `browser-wasm` bundle reviewed. Documentation,
  counts and EN/ES/FR parity (1181 keys) updated.

## 2026-12-23 — Large maps: graphics streaming, culling and render optimization

- **Terrain and coast streaming:** `ViewSync` activates the 8×8 chunks and coast overlays on demand
  within the `CameraRig` viewport (with prefetch margin) and frees sprites outside the camera;
  retired textures go through a bounded cache (`MaxInactiveTerrainTextures = 48`) that calls
  `TextureUploader.ReleaseSpriteTexture` when exceeding the limit. Simulation (`SimWorld`), nodes,
  buildings, units, orders, AI, physics, saving and `SimHash` remain active for the whole map.
- **World and engine culling:** units, buildings, nodes/fauna, corpses, projectiles, effects,
  particles, shadows and HUD lights are filtered by the visible rectangle; animations of non-visible
  things are not updated. `Sprite.Visible` lets the renderer discard hidden sprites
  before animating/sorting/drawing and `GraphicManager.SortSpritesByDepth` uses an O(n log n)
  stable merge sort instead of O(n²) insertion. `TextureUploader` exposes the cached
  texture count and individual release.
- **HUD:** the minimap caches terrain segments once per map and recalculates fog segments
  every 0.2 s; bars, stars, auras and world light overlays pre-discard entities off-screen.
- **Tests and verification:** `LargeMapStreamingTests` (2) on a 160×112 map validate
  chunk activation/deactivation, logic active off-screen, coast streaming and retired texture quota
  (+2; total **561**). EN/ES/FR parity maintained (1181 keys).

## 2026-12-23 — Launch campaign: 6 EN/ES trailers with original epic music

- **Spots:** `ancient_wars_sparta_trailer_{15,30,60}s_{en,es}.mp4` (1920×1080, 30 fps,
  H.264/AAC 48 kHz, `+faststart`), 2 per duration and 2 languages, with cover, end card,
  localized captions, letterbox and call to action. They cover the 3 factions, 12 campaigns,
  walled cities with all buildings of each faction, complete walls with gate and
  towers, the 67 units (58 land and 9 naval), land battles with HUD and naval battles,
  the 3 languages and multiplayer for up to 4 players.
- **Original trailer music:** `docs/scripts/macos/generate_trailer_music.py` composes and synthesizes three
  exclusive epic cues (96 BPM, war drums, strings, brass, choir, risers and impacts) in
  `docs/videos/audio/trailer_epic_{15,30,60}s.wav`; it does not reuse `music_menu.wav` or the rest of
  the game soundtrack.
- **Automation:** new capture scenes in `RtsGame` (`ALIS_RTS_CAPTURE=1` +
  `ALIS_RTS_TRAILER_SCENE=ui|city_sparta|city_persia|city_egypt|units_land|units_naval|battle_land|battle_naval`)
  with hideable cinematic HUD (`HideGameplayHud`), construction of complete cities and
  waves; PNG typography rendered with `docs/scripts/macos/render_trailer_overlays.swift` and assembled with
  `docs/scripts/macos/generate_trailers.py` (FIFO capture 2560×1440→1080p, cropping, fades, overlays and mixing).
- **Verification:** source clips captured from real scenes, 6 final MP4s validated with
  `ffprobe` (durations 15/30/60 s, 1920×1080, 30 fps, stereo 48 kHz audio) and frame samples
  reviewed; documentation, gallery and README updated.

## 2026-12-26 — Debug validation mode for the sample

- **Full coverage in Debug:** `Game/Core/DebugValidation.cs` runs 15 checks
  (data, 25 mission templates, faction rosters, campaign rewards, EN/ES/FR localization
  with 1246 keys, 193-entry wiki, custom maps, testing grounds,
  determinism, save roundtrip, 289-clip audio, shortcuts, graphics, network and
  cinematics/dialogues). In `Release` the panel and actions are not exposed.
- **Modal panel (F4 / DEBUG button in the menu):** lists the 15 checks with detail in the tooltip
  and offers real actions to unlock everything + resources, reveal the map, complete the campaign
  with 3 stars, start the testing grounds, resolve victory/defeat, open Options, Wiki,
  Custom Game and Load, toggle F3, cycle quality/FPS and close. It replaces the underlying
  screen to avoid text/image overlaps and blocks world input.
- **Debug actions:** `SimWorld.RevealMapForTesting`/`ForceFinishForTesting`,
  `MissionRuntime.ForceFinishForTesting`, `RtsGame.DebugApplyFullContent`/`DebugRevealMap`/
  `DebugCompleteCampaignProgress`/`DebugStartTestingGrounds`/`DebugFinishBattle(bool)` and
  `RunDebugValidation`; variables `ALIS_RTS_DEBUG_PANEL=1` and `ALIS_RTS_DEBUG_VALIDATE=1`.
- **Verification:** `DebugValidationTests` (4) + full suite **563/563** in `Debug` and
  `Release` × `net8.0` and `net10.0`; real capture of the panel with `15/15` checks green
  (`ALIS_RTS_DEBUG_VALIDATE=1 ALIS_RTS_SHOT=...`); Debug build without new warnings.

## 2026-12-26 — Fully customizable particles, shadows and lights

- **Effects tab:** 16 new persistent, live settings (particles: density, size,
  duration, speed, opacity, budget, wind; shadows: opacity, softness, size,
  sun direction X/Y; lights: intensity, radius, flicker, nighttime darkness) alongside the existing
  switches; quality presets and reset updated.
- **Rendering:** `ParticleSystem` gains global style and active budget (deterministic fractional
  emission, size/life/speed/alpha scaling and independent cap on capacity);
  `ParticleEffects`/`ViewSync` apply configurable density, wind and shadows; HUD lights and
  the night layer scale with intensity/radius/flicker/darkness.
- **Verification:** `EffectsOptionsTests` (3), `GraphicsOptionsTests` (+1), `MultiProfileAndOptionsTests`
  (+1), `WorldEffectsTests` (+1); **568/568** sample tests in `Debug`/`Release` × `net8.0`/
  `net10.0`; `Alis.Core.Graphic` Release `netstandard2.0` correct; capture of the Effects tab
  (`ALIS_RTS_SCREEN=options ALIS_RTS_OPTIONS_TAB=5`) reviewed; EN/ES/FR keys: 1246.
