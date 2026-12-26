# 07 — Test plan

## 1. Strategy

<p align="center"><img src="screenshoots/20_gameplay_unit_designer.png" alt="Unit designer covered by presentation tests." width="760"><br><sub>Unit designer covered by presentation tests.</sub></p>


<p align="center"><img src="screenshoots/13_gameplay_marching_army.png" alt="Marching army during the automated screenshot gameplay session." width="760"><br><sub>Marching army during the automated screenshot gameplay session.</sub></p>


| Level | What it covers | Where | When |
|---|---|---|---|
| **Data unit tests** | Loading of `gamedata.json` and of the mission, indexes, validations (duplicates, broken references, ranges, map, objectives, AI). | `test/Data/GameDataTests.cs` | Whenever data or validators change. |
| **Simulation unit tests** | Each system in `Game/Sim` and `Game/Ai` separately, in minimal worlds (`TestWorld.FlatMission`). | `test/Sim/*`, `test/Ai/*` | With every new system or rule change. |
| **Headless integration** | Several systems together (gather → build → train → fight → win/lose; real mission of 100 s with AI). | `test/Sim/*`, `test/Ai/AiDirectorTests.cs` | With every gameplay flow. |
| **Determinism** | Replay of the real mission (3000 ticks with AI and scripted commands) comparing `SimHash`; RNG sequences. | `test/Sim/DeterminismTests.cs` | With every simulation change. |
| **Presentation without GL** | Camera (`CameraRig`), immediate UI (`UiBatch`/`BitmapFont`/`UiRenderer` vertices). | `test/Presentation/*`, `test/Ui/*` | With every camera or HUD change. |
| **Localization** | EN=ES=FR keys with no empty values and the same `{n}` placeholders, resolution in English/default, hot switching, key and translation fallback, trilingual data/mission texts and campaign dialogues. | `test/Localization/LocTests.cs`, `test/Missions/CampaignDialogueTests.cs`, Translator/Dialogue modules | With every new text, key or datum. |
| **Engine (Phase 0)** | `PointerState`, pointer refresh in `GraphicManager`, `Depth` ordering, `WriteBmp`, `Sprite` culling. | `2_Application/Alis/test/...` | With every engine change. |
| **Visual / automated manual** | Real launch, frame capture with `ALIS_RTS_SHOT` and demo with `ALIS_RTS_DEMO`; review of screenshots. | `src/` + environment variables | When closing each milestone. |
| **AOT and analyzers** | Zero `ALIS001`–`ALIS010` and .NET `IL` diagnostics with `RunAnalyzersDuringBuild=true` and `EnableAotAnalyzer=true`; `dotnet publish -c Release -f net10.0 -r <rid>` and launch of the native binary with a screenshot. | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` + `publish` command | Every data, input/output or release change. |
| **Web (browser-wasm)** | `GlWebGLModeTests` (5, GLSL ES 3.00 adaptation), `BrowserPlayerLoopSemanticsTests` (2, voice cleanup) and `PersistentStorageTests` (3, desktop branch); smoke tests in headless Chrome of the `AppBundle/` bundle (WebGL2, canvas fitted to the viewport with DPR 1×/2× and live resize, scaled clicks, input, audio, `localStorage`, `F5` and wiki) at 900×600, 1920×1080 and 1280×720. | `4_Operation/Graphic/test`, `4_Operation/Audio/test`, `test/Persistence`, `src/web/` | Every platform, audio, persistence or web release change. |
| **Performance** | Headless scenarios with many units (time per tick) and FPS in a real run. | `test/` (to create `PerformanceTests`) + F3 | Phases 4–5 (budget in `04-arquitectura-tecnica.md` §8). |

Conventions (per `docs/testing-conventions.md` in the repository): xUnit, names
`Should<Result>When<Condition>`, `[Theory]`/`[InlineData]` for boundaries, one behavior per
test, no `Thread.Sleep`/`DateTime.Now`, injected time and randomness (fixed tick and seeded `Rng`).
Tests live in `test/` (outside `src/`), which the game `.csproj` excludes from compilation.

## 2. Current catalog — 561 sample tests (net8.0 and net10.0) + 1151 from the network module

| File | Cases | What it covers |
|---|---|---|
| `test/Localization/LocTests.cs` | 9 | Same EN/ES/FR keys with no empty values and same `{n}` placeholders; language switching (EN/ES/FR) and argument formatting; unknown key (`!key`) and unknown language code → English; `Toggle` EN→ES→FR→EN; `LocalizedText` with fallback and `FromKey`; `AlertEvent` resolves when read; data and 12 missions with text in the three languages. |
| `test/Missions/CampaignDialogueTests.cs` | 5 | Campaign and skirmish stories loaded, speaker/text/option resolution in EN/ES/FR, advancement via `NextDialogId` to `end`, option validation and cancellation. |
| `test/Sim/UnitDesignerTests.cs` | 10 | Variable cost/time per loadout, restock of researched pieces, loot stock, consumption on queueing/equipping, invalid/atomic retraining, validation and spawn with the designed loadout. |
| `test/Sim/RetrainingTests.cs` | 4 | Retraining with cost/time, blocking of orders and combat, attack/death during training, cost/stock planning for groups (`PlanRetrain`) and save roundtrip with identical `SimHash`. |
| `test/Presentation/AnimalArtTests.cs` | 1 | The 6 base 64×48 sprites and the 4×1 fauna sheets are unique and have visible pixels; coherent scales and flee speeds. |
| `test/Presentation/EquipmentVisualTests.cs` | 5 | Unique 32×32 icons per equipment and their use in the wiki, **unique technology icons with their wiki entry**, **unique training previews and loading portraits per unit with their weapons**, unique 6×30 animation sheets per weapon/shield and the 14 humanoid military units with loadout overlays. |
| `test/Sim/AnimalEcologyTests.cs` | 5 | Ecosystem→native species per mission, deterministic roaming inside the expanded territory with synchronized cell, hunting of fleeing animals, save roundtrip with `SimHash` and visible fauna roaming in campaign (`CampaignAnimalsShouldRoamVisiblyAcrossTheMap`). |
| `test/Sim/ManagementTests.cs` | 4 | Workshops with workers (1×/1.5×), repair with wood, auto-repair and hunting with food drop-off. |
| `test/Sim/TorchSiegeTests.cs` | 5 | Every unit attacking a wooden wall, stone wall or building throws a torch (`AttackEvent.Torch`), fire gradually damages it without repair, the repairing worker smothers the flames and restores health, and the burning state survives the save roundtrip with identical `SimHash`. |
| `test/Sim/UnlockProgressionTests.cs` | 4 | Buildings unlock only upon completing the prerequisite building or researching the required technology; wall chains, upgrades (`palace`, `sanctuary`, `palace_of_the_pharaoh`) and technologies work; blocked placement emits `place.requires_tech`; each faction starts with a basic subset. |
| `test/Sim/FogOfWarTests.cs` | 5 | Own vision, remembered explored cells, enemy concealment, conditioned acquisition, grid limits. |
| `test/Sim/HeroSkillTests.cs` | 3 | Skill choice on level-up, permanent effects, command aura and data validation. |
| `test/Sim/SupportAbilityTests.cs` | 5 | Healer (heal/vision pulse), area damage + burn, blindness/poison/armor break, heal+summon and statuses/slowing. |
| `test/Sim/ReviveHeroTests.cs` | 3 | Hero fall, revive with cost at the main building, rejections and defeat upon hero death. |
| `test/Presentation/SelectionGroupsTests.cs` | 4 | Ctrl+1-9 groups, additive selection, pruning of dead/enemies, toggling with Shift. |
| `test/Sim/MissionTriggerTests.cs` | 5 | Triggers by time/area/kills/state, actions (spawn, message, reward, add objective, end), sequential SurviveTime/CaptureArea/Escort/KillHero objectives and validation. |
| `test/Missions/MapPreviewTests.cs` | 2 | The skirmish preview matches the generated map (terrain, resources and bases) on all custom maps (including the Debug-only testing grounds), and adds deterministic bases when changing the number of rivals. |
| `test/Missions/TestingGroundsTests.cs` | 5 | The testing grounds only appear and load in Debug (in Release they are hidden and fall back to the normal template); each faction receives all its buildings, units and options, with ships on water and full crews; free mode without opponents is deterministic and the map supports up to 8 slots. |
| `test/Missions/SkirmishStartingForcesTests.cs` | 4 | Each faction starts in Custom Game with a horse with rider, its special mount with riders and driver, and a crewed siege machine; all multiplayer slots receive their faction's showcase group. |
| `test/Missions/SkirmishGoldDistributionTests.cs` | 2 | Each base on each custom map receives a nearby gold deposit without overlaps, and the economic AI builds its mine on a deposit closer to its base than to the player's. |
| `test/Missions/MapLayoutTests.cs` | 3 | The 12 campaign maps, the 12 public custom/special maps and the Debug-only testing grounds have minimum dimensions by capacity, unique `mapId`/grid, enough wood/gold/hunt nodes and varied terrain; the 748 256×256 chunks (685 in Release) exist in `assets.pack` for the 25 `mapId`s (24 in Release) and opposing bases are connected by walkable land on all maps (fords and causeways included). |
| `test/Missions/MissionCatalogTests.cs` | 5 | The 12 missions load, validate and fortify their enemy bases with walls, gate and traps; playable rosters for the 3 factions (workers, heroes, support, workshops and slots); skirmishes fortified up to the map's maximum capacity. |
| `test/Sim/QueueAndFeedbackTests.cs` | 3 | Queue cancellation with resource and stock refunds, and alerts with position for the minimap. |
| `test/Persistence/ProfileStoreTests.cs` | 4 | JSON roundtrip of the profile (name, language, difficulty, 5 volumes + mutes, brightness, camera, quality, bars, `FpsLimit`, `MissionBestStars`), legacy profile without mix fields (completed → 1 star), fallback on missing/corrupt file and normalization of stars/FPS. |
| `test/Audio/GameAudioTests.cs` | 4 | Catalog of 289 clips (10 looping music tracks, 3 ambiences, 70 SFX, 206 voices = 83 unit cues + 123 cinematic narrations, unique resources and mission/faction helpers); `GameAudio` facade (profile→mixer, music state change with crossfade, ambience, mutes, voices, narration `PlayNarration`/`StopNarration` and stop); 67 unique, short `voice.unit.<id>` voices (0.08–0.5 s), paired with `gamedata.json`, and `PlayUnitSelectVoice` with a global 2.4 s interval and silence during narration; disabled mode (`ALIS_RTS_NO_AUDIO`). |
| `test/Missions/CinematicTests.cs` | 4 | Cinematic catalog (3 campaigns, 12 missions and skirmish, unique lines, 3 languages with subtitle and voice WAVs present in `assets.pack`), playback/prologue/localization/auto-advance/skip, semantic anchors and camera interpolation, and subtitle reveal/fade helpers. |
| `test/Presentation/AnimationTests.cs` | 9 | Names of `u_*`/`b_*_sheet.bmp` sheets, 6×30 unit clips (5 canonical views × 8 directions with mirroring), 4×8 buildings (2 clips × 4 2.5D facades), 4×32 fortifications (16 neighbor masks × 2 states), props/water/arrow/construction, 24-effect atlas and `SpriteAnimationPlayer` logic (loop, one-shot end, dt advance, frame UVs and `ReplaceClip`); cached reuse of sheet names and clips. |
| `test/Sim/FortificationsTests.cs` | 5 | Wall connection masks (straights, corners, crosses, isolated, enemy non-connection); open/closed gates in pathfinding, physics, `ToggleGateCommand` and saving; towers only on own completed wall with segment replacement; garrison that hides/immobilizes units, fires volleys, releases and survives deterministic saving; tower destruction releasing the garrison. |
| `test/Sim/StorageTests.cs` | 3 | Storage capacities per resource/race, separate warehouses and drop-off point selection per resource. |
| `test/Sim/UpgradeTests.cs` | 4 | Acropolis→Palace upgrade with cost/time/objective identity, building requirements, Altar→Sanctuary aura and Pharaoh's House→Palace. |
| `test/Ai/AiEconomyAndDifficultyTests.cs` | 2 | Difficulty profiles (income/wave delay) and economic mode with real workers without magical income. |
| `test/Sim/VeterancyTests.cs` | 2 | Level 6 heroes without stuck choices and 3-rank veterans for warriors. |
| `test/Sim/OrdersTests.cs` | 3 | Patrol back and forth, Shift-queued destinations and facing movement with turn on arrival and save roundtrip. |
| `test/Data/GameDataTests.cs` | 12 | Default load (3 factions, 16 equipment, 14 technologies, 70 buildings, 67 units), resolution by English id of key definitions, coherent references, buildings constructible per faction, valid embedded mission (56×40, 22 trees, 7 gold deposits, 9 hunt nodes, 3 objectives), broken mission detected, duplicates, unknown unit, invalid weapon (damage/type), technology without effect, negative cost. |
| `test/Persistence/ProfileStoreTests.cs` + `LocTests` + `GameDataTests` | — | Implicitly cover AOT-safe loading with ALIS JSON (`Alis.Core.Aspect.Data.Json`) and `AssetRegistry` (data, missions, strings and profile). |
| `test/Ai/PathfinderTests.cs` | 10 | Straight path, detour without cutting corners or stepping on obstacles, unreachable goal, goal and start snapping when blocked, same cell → empty list, diagonal between two obstacles forbidden, request budget per call, duplicates/cancellation, reset. |
| `test/Ai/FormationTests.cs` | 11 | Free formation (all to the destination), single unit in any formation, line (lateral spacing), column (behind the destination), wrapping to a second row with >8, empty/null group, mixed group by ranks (melee/animals, ranged, siege, helots) in line and column, and explicit line facing. |
| `test/Ai/AiDirectorTests.cs` | 1 | Real mission headless: the AI trains reinforcements, launches at least one wave in 100 s, emits `WaveEvent` and an alert, and its units leave the camp toward the Acropolis. |
| `test/Sim/EconomyTests.cs` | 15 | Wood chopping and drop-off, tree depletion and cell release, farm only produces with a worker inside, mine only on a deposit and produces with a worker, slot limits, placement rejection (overlap, water, out of map, resources) without charging, training with cost/population/event, population cap, unique hero, research→crafting→equipment (including bow/shield restrictions and unavailable equipment), archers only with a bow available, technology effects (gathering, armor), famine down to 10 %, food upkeep, corpse loot and auto-looting. |
| `test/Sim/CombatTests.cs` | 24 | Complete damage matrix (9 cases), damage with armor/shield/technology, armor cap and minimum damage, hold position does not pursue, aggressive pursues, defensive returns to its anchor, passive does not initiate but counterattacks, archer attacks at range without moving, secondary weapon choice by range, hero XP and level-up, War Cry (radius, multiplier, cooldown, expiration), piper aura, ram siege damage against hoplite, victory upon destroying the Tachara, defeat upon losing the Acropolis. |
| `test/Sim/DeterminismTests.cs` | 3 | Replay of 3000 ticks of the real mission with commands and AI → equal hashes every 300 ticks; different commands → different hashes; RNG with different seeds. |
| `test/Presentation/FrontEndCatalogTests.cs` | 2 | Campaigns→missions, faction and banner order, nine documented maps + three special locked without campaign + Debug-only testing grounds and difficulty cycle. |
| `test/Presentation/ParticlesAndShadowsTests.cs` | 7 | Particle emitters (dust, work, impacts, areas, collapse, statuses, abilities, footsteps), seeded determinism, `ViewSync` shadow/particle queues, disabling particles while keeping shadows, shadow quality (`low`/`medium`/`high`) and water reflections/refraction (hiding and sway). |
| `test/Persistence/MultiProfileAndOptionsTests.cs` | 4 | Roundtrip and normalization of extended video/network/camera options (including `Windowed`), `2560x1440` resolution and `custom` quality, and creation, listing, switching and deletion of local profiles preserving progress. |
| `test/Presentation/ScreenLayoutTests.cs` | 28 | 16:9/4:3/ultrawide canvas, readable minimums with UI scale, front-end letterbox, pointer conversion roundtrip, the 6 supported resolutions, irregular metrics (ultrawide, 800×600, 640×360) and strict resolution parsing. |
| `test/Presentation/GraphicsOptionsTests.cs` | 7 | `high`/`medium`/`low` presets over shadows, water, lights, footprints, particles and textures; quality and resolution cycles; texture scale per resource (terrain/water, actor, object); FPS limits 30/60/120, normalization and wrap-around cycle. |
| `test/Ui/TextureQualityTests.cs` | 2 | `TextureUploader.Downscale` with alpha-weighted average and no-reduction/null cases. |
| `test/Presentation/ArtScaleTests.cs` | 4 | Each of the 67 units has a base sprite ≥48 px and a 6×30 sheet (6 clips × 5 canonical views) with cells of its size; war elephant, horse, trireme, battle chariot (72×56), ram (64×48) and camel keep their relative scale; the 70 buildings occupy exactly their footprint (32/64/96/128 px) with 58 4×8 sheets (2 clips × 4 2.5D facades) and 12 4×32 fortification sheets (16 masks × 2 states) consistent; refined props (`p_tree` 48×56, `p_gold`/`p_hunt` 48×40, `p_construction` 64×64, `p_arrow` 16×6) and matching ambient sheets; directional views, 2.5D facades, wall masks and open/closed gate have distinct pixels. |
| `test/Persistence/SaveMetadataUiTests.cs` | 1 | Save name and factions per opponent in metadata/slots, reconstruction of the saved skirmish. |
| `test/Presentation/LocalLobbyTests.cs` | 4 | Host room with AI slots up to capacity 4, race/color/team/map cycles; guests, `LobbyRoomState` snapshots, local index by id, teams, Ready state, chat, trimming and capacity limits. |
| `test/Sim/TransferResourcesTests.cs` | 2 | Valid transfer of gold/wood/food between players and safe rejection of invalid transfers or transfers without resources. |
| `test/Ui/TextInputBufferTests.cs` | 3 | Keyboard editing (letters, digits, space, delete/backspace), Shift, length limit, leading spaces and punctuation `:`, `/`, `?`, `+`, `=`, `;` for WebSocket addresses. |
| `test/Missions/CampaignStarsTests.cs` | 7 | `MissionStars` (0/1/2/3 stars, `ProtectBuilding` survivor, end event), sequential unlocking with ≥1 star, special map/unit upon completing the campaign, unique units with 3 stars in all missions, 3 special templates + 9 public custom ones (+1 Debug-only testing grounds) and 12 distinct public custom maps (13 in Debug), unit locking in `SimWorld`, unlocking save and `SimHash`. |
| `test/Missions/CampaignTests.cs` (extended) | 10 | Missions for 1–4 humans and up to 8 seats (humans + AI) on the 12 public custom maps (13 in Debug), 12 unique campaign layouts and larger maps, ProtectBuilding/DestroyAll/SurviveTime objectives by teams, bases/barracks and deterministic simulations; argument validation. |
| `test/Multiplayer/NetworkProtocolTests.cs` | 4 | AOT-safe roundtrip of requests, room states, summaries, actions, chat, errors and match configuration; the 35 `SimCommand`s (including `Loadout`, `ToggleGateCommand` and `GarrisonCommand`), malformed/unknown inputs and `NetworkSerializer`. |
| `test/Multiplayer/NetworkAddressTests.cs` | 10 | Valid forms (`host:port`, `ws`, `wss`, `http(s)`) and rejection of empty values, unsupported schemes, invalid hosts/URLs and ports. |
| `test/Multiplayer/NetworkMultiplayerSessionTests.cs` | 3 | Real loopback with 4 players: polling, joining, fifth player rejected, guest's own mutations, Ready, chat, match start, map capacity 2, disconnect/rejoin and polling/join errors. |
| `test/Multiplayer/NetworkLockstepMatchTests.cs` | 1 | Four real deterministic worlds over WebSocket: each owner's commands, identical `SimHash` hashes, All/Allies chat, guest exit and lockstep continuation. |
| `test/Multiplayer/NetworkSessionRobustnessTests.cs` | 1 | Invalid/duplicate/out-of-session join requests, spoofed or unknown actions, malformed/empty chat and unjoined clients blocked. |
| `test/Multiplayer/NetworkSessionBranchTests.cs` | 1 | `AttachMatchWorld`/advance/turn guards, validated local owner, malformed/duplicate/stale guest messages and chat from an unknown sender. |
| `test/Presentation/WikiCatalogTests.cs` | 4 | Coverage of the 7 chapters and 193 entries (67/70/14/16/3/12/11), texts without unresolved keys, descriptions/stats/abilities/objectives/AI, EN/ES/FR switching and existing icons/portraits (units, buildings, technologies and equipment with their custom icons). |
| `test/Ui/ImageLoadingTests.cs` | 2 | BMP reading from `pixelDataOffset` without per-row shift, and loading of `guide`/`keys`/`tech`/`faction` icons from `assets.pack`. |
| `test/Presentation/CameraRigTests.cs` | 10 | Screen↔simulation roundtrip, limits when panning, centering when the map fits, cursor-anchored zoom, zoom limits, resize to a new mission, visible size vs. zoom. |
| `test/Ui/UiBatchTests.cs` | 39 | `UiBatch` (invalid rects, bordered panels, lines, texts, clearing), `Scale`/`Transform` (scale and translation of all commands), `BitmapFont` (metrics, 128×126 atlas, known/unknown glyphs and French glyphs `àâèêëîïôùûÿœŒ’°`), `UiRenderer.BuildVertexData` (rect, line, text vertices with shadow/alignment/multiline) and layered image commands. |

### Sample coverage extension (2026-12-21)

Added **93 cases** (74 methods, including theories) in 13 new files and 2 existing suites to cover error branches,
boundaries and states without rendering:

| File | What it covers |
|---|---|
| `test/Core/JsonReadTests.cs` | AOT-safe JSON helpers: exact/case-insensitive lookup and rejection of non-objects, string/bool/int/float reading with fallback, string lists, localized values, comments/trailing commas and property enumeration. |
| `test/Core/DebugValidationTests.cs` | 4 | Debug validation panel: 15 checks (data, 25 missions, factions, rewards, localization 1246 keys, wiki, maps, testing grounds, determinism, saving, audio, inputs, graphics, network and cinematics) green only in Debug, panel rendering and quick actions, scrim closing and full campaign persistence. |
| `test/Data/GameDataValidationTests.cs` | Validation of `GameDatabase` and missions: factions/equipment/technologies, buildings, units, map/nodes/players/start (including ships only on water and land units on land), objectives, triggers/weather/AI and AI buildings; queries with fallback and errors. |
| `test/Persistence/PersistenceEdgeTests.cs` | Boundaries of `PersistentStorage` (empty operations and wildcard patterns), `ProfileStore` (missing/legacy fields) and `SaveStore` (free slots, cached/corrupt metadata, invalid versions and skirmish reconstruction). |
| `test/Presentation/LocalLobbyEdgeTests.cs` | 1 | Fallback color/faction of the fourth human, map capacities 2/8, create/browser transitions and room reset. |
| `test/Presentation/RtsGameStateTests.cs` | Crew/disembark orders from selection, **responsive non-overlapping columns for objectives/tips/event log (tip visible next to the log) and pause without quick mission switching (19 remappable actions)**, **wall segment tower placement validation, open/closed gate button, tower garrison/release and rendering of its command card**, **contextual cursor only for helot actions in the world (default arrow on HUD, menus and UI)**, **modal confirmations with opaque panel and full-screen scrim**, **training/research grids with `unit_<id>` previews and `tech_<id>` icons**, **orientable formation preview with right click and occupied/free slot pips above carriers**, **stance applied to the whole mixed selection**, and top bar reduced to help/audio, build palette with unique icons that updates when buildings unlock, detailed tactical preview at scale (textured terrain, chunk grid, rules, scale bar, icons and bases) that updates when changing map/rivals, **Debug-only testing grounds with label/note and selection of all three factions**, **main menu with opaque title plaque under the strip and clamped opaque tooltip**, **non-overlapping overlays with objectives and hidden tutorial**, headless menu navigation, campaign stars/special maps and progress restart with confirmation, faction selector prior to campaign and safe return, **modal confirmation dialogs** to exit/abandon/restart/change mission/load/overwrite/delete/progress and room, **in-game Options without resolution/display mode/Network and Reset keeping the window**, **30/60/120 FPS limit in Options → Video applied live to `GraphicSetting.TargetFrames` and persisted**, skirmish (capacities 2–8, AI rival cycles/open slots and teams 1–4), credits/loading, tabs and options (volumes, video, quality, display mode with `Windowed` persistence, FPS limit, network, keys, persisted reset), real host/guest rooms over loopback (create/join/Ready/chat/leave), address validation, disconnect and wiki with links/history. |
| `test/Presentation/SelectionStateTests.cs` | Simple/additive/toggle selection, clearing and pruning of dead units, filtering by owner/role and destroyed buildings. |
| `test/Presentation/UiThemeAndHudTests.cs` | Loading/caching of UI art and rejection of missing resources, contextual cursor icon mapping (`axe`, `hunt`, `attack`, `repair`, `build`, `move`, `mount`, `embark`, `worker`) and pointer art, unique icons for the 60 buildable buildings (`ui_i_b_<id>.bmp`), panel/button/icon/bar/portrait pixel-art experience star queue (`ExperienceStars_ShouldUseHeroLevelsVeteranRanksAndDrawYellowPixelStars`), `UiTheme.FitText` with width/scale truncation, HUD timers/minimap, short building names, **wrapping long words in `Wrap`, **opaque palette and panels with alpha 255**, **building icons in the wiki** and wiki line/link adjustment. |
| `test/Presentation/LargeMapStreamingTests.cs` | 2 | On a 160×112 map, checks that `ViewSync` only activates chunks/coasts/units/nodes near the camera, that full-map logic and orders remain active off-screen, that the coast activates when scrolling the view and that the cache of retired chunk textures stays bounded (`MaxInactiveTerrainTextures`). |
| `test/Presentation/ViewSyncEventsTests.cs` | Deterministic translation of simulation events to effects, projectiles, casts, statuses and deaths; carrier animation scale, size and shadow according to occupancy. |
| `test/Sim/MapGridAndVisibilityTests.cs` | `MapGrid` (malformed rows, terrain/occupancy, cells/centers, nearest free cell and placement), `VisibilityGrid` (reveal/clear/restore) and `SimPhysics` (dynamic bodies, AABB query, result clearing and external position synchronization). |
| `test/Sim/SimPhysicsTests.cs` | 4 | Filtered raycasts of walls/gates/wall crossing, water-land domain for ships/land units, soft separation via sensor and synchronization of node/building colliders. |
| `test/Sim/SimModelHelpersTests.cs` | `SimMath` (distances, clamp, movement, normalization/rotation and damage triangle), deterministic `Rng` with state, `Loadout` (normalization/format), `UnitTrainPlan` and status rules/queries. |
| `test/Sim/SimWorldAuraAndStatsTests.cs` | Strongest aura independent of order, guard aura with allied squires, weapon choice by range, damage multipliers for ranged/siege/fire and loadout/designer validation. |
| `test/Sim/SimWorldQueryEdgeTests.cs` | Counters with malformed keys, allied/explored/buildings/embarked units visibility, entity resolution, capped resources, warehouses, affiliation and crafting/equipment. |
| `test/Sim/SimWorldStatusEffectsTests.cs` | Status application/renewal/event, damage/healing/expiration, temporary vision pulse, building healing aura and enemy radius slowing. |

Production defects fixed when adding these tests: strongest aura selection is no longer
lost when a weaker allied aura with a larger radius appears earlier in the list; `LocalLobby.SetLocalName`
computes the index before changing the local name; `GameDatabase.Try*` rejects null/empty ids;
`PersistentStorage.GetFiles` normalizes null/empty patterns; and `SimWorld` counters ignore
malformed keys without throwing. Suites run: **561/561** on `net8.0` and `net10.0`,
Debug and Release.

### Engine tests added in Phase 0

| File | What it covers |
|---|---|
| `2_Application/Alis/test/Core/Ecs/Systems/Input/PointerStateTests.cs` | Deltas, press/release edges, wheel, normalized coordinates, button helpers, reset. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerPointerTests.cs` | `UpdatePointerState` with a fake platform: position, buttons, wheel, viewport, motion and edges between frames, case without platform. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerOverlaySupportTests.cs` | Stable `Sprite.Depth` ordering (including ties and boundary cases) and writing a valid BMP with RGBA→BGRA. |
| `2_Application/Alis/test/.../Render/SpriteCoverageTest.cs` and `SpriteEnhancedCoverageTests.cs` (updated) | Culling with the correct half-extent. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerViewportTests.cs` | Window/framebuffer metrics and `ViewportChangeSerial`, `ResizeWindow` with a fake platform, size clamping and fallback to the configured `WindowSize`; `SpriteGlCoverageTests`/`SpriteIsSpriteVisibleTest` updated for tint/contrast and effective camera resolution. |

There are also UI tests in the sample project (`test/Ui/UiBatchTests.cs`, 39 cases)
because the overlay is part of the contract used by the game.

Execution status: **561/561 green** on `net8.0` and `net10.0` for the sample and
**4681/4681** in `Alis.Core.Physic` (net8.0); `Alis.Test`
**1010/1014** (4 skipped), `Alis.Core.Ecs.Test` **3191/3191**, `Alis.Core.Graphic.Test`
**1583/2196** (613 skipped) and `WorldEffectsTests` **9/9** running with
`--settings /tmp/empty.runsettings` on macOS (the inherited `StartupHook` fails with the default
runsettings); **180/180** Translator, **151/151** Dialogue and **693/693** `4_Operation/Audio/test` (10 from
`AudioEngineTests` + 2 from `BrowserPlayerLoopSemanticsTests`). `GlWebGLModeTests` (5) adds to
`Alis.Core.Graphic.Test`; the desktop branch of `PersistentStorageTests` (3) is in the sample.
Web export is validated with `dotnet publish -c Release -f net10.0 -r browser-wasm` and a smoke test
in headless Chrome over `AppBundle/` (`http://127.0.0.1:8765/index.html`).

## 3. Tests to add by phase

### Phase 4 — Management (4.1)

- Unit designer: cost/time calculation per loadout; default loadout by building;
  restrictions (bow+shield, duplicate weapons, unavailable pieces); training with chosen
  loadout; spawn with that loadout; no money means no queueing.
- Loot stock: collection and transport to the main building; stock increase per piece;
  consumption when equipping; green/red according to stock; mixing loot/researched; reduced cost with loot.
- Research/crafting with workers: no progress without a worker; faster with 2; worker
  released on completion.
- Repair: cost/time, health cap, only damaged buildings/machines, auto-repair.
- Hunting: node with quantity, depletion, food drop-off.
- Warehouses/slots per race; building upgrades (cost, requirements, effects, only once);
  construction requirements.

### Phase 4 — Factions (4.2)

- Data validation for Persians and Egyptians (complete roster, references, training, slots).
- Integration tests per faction: their economy works (slaves → food/gold), they train their
  classes, their heroes have abilities, their distinctive buildings apply effects.
- Balance comparison: cost/effectiveness of equivalent units within a band.

### Phase 4 — Advanced combat (4.3)

- Fog: visibility by radius, remembered exploration, hiding enemies, acquisition only with
  visibility, revealing units, rendering (visible cell logic on screen).
- Heroes: XP → level → offer of 3 abilities → choose one → permanent effect; revive (cost,
  blocking, "must not die" mission).
- Support and statuses: blindness (does not attack), burn/poison (damage per tick), armor reduction,
  healing, tent, summoned panther, aura, slowing; area damage with center/radius/limits.
- Machines: minimum crew, machine without crew is inert, capture when crew is eliminated,
  tower allows crossing walls, charge with damage to the attacker, elephant death with nearby damage.
- Animals: mount/dismount, slots per animal, weapons not allowed on horseback, capture.
- Walls/gates/traps: pathfinding goes around walls, own gates are crossed, traps deal damage, siege
  against walls.
- Naval: ships only on water, embark/disembark on shores, boarding/capture, attacks on ships.

### Phase 4 — Missions, AI and UI (4.4–4.6)

- Triggers: every condition and action; sequential objectives; `KillHero`, `SurviveTime`, `Escort`,
  `CaptureArea`; rewards; validation of broken missions.
- Campaigns: linear unlocking, persistent progress, mission loading by id.
- Skirmish: 0–8 players according to the map's original capacity (2–8) and teams 1–4.
- Economic AI: grows, spends, replaces workers, does not run out of resources; military AI: attacks,
  defends, uses stances; difficulties.
- UI: regions and clicks of each new screen (without GL, with simulated `HudFrame`), keyboard
  modifiers (`KeyEventInfo`), groups, minimap with fog.

### Phase 5

- Saving: `SaveGame` roundtrip (equal hash, equal evolution); versions and migration; loading a
  corrupt file → controlled error.
- Options/profile: writing/reading, default values.
- Performance: 300–500 units (average tick time, maximums), massive pathfinding, stable
  memory in long games.
- Data tests for all final content and for every mission.

### Test priorities after the documentary encyclopedia (2026-12-20)

- **Data/management:** exact slots (farm 3, pen 2, refinery 3, oasis 4, sieve 4), warehouses
  separated by race/resource, building upgrades (Acropolis→Palace, Pharaoh's House→Palace,
  Altar→Sanctuary, corral→war animal farm), loot selling (half value, lots of 5), two-handed
  weapons incompatible with a shield, support reassignment by faction. Data validation and
  headless economy.
- **Heroes/units:** 3-rank veterans, level 6 heroes and abilities per level, documented base
  classes (Spartiate, Mighty Nadsez, Kara, Noble) and their equipment variants.
- **Siege/mounts/naval:** minimum crew and machine capture; mount/dismount and
  charges/damage when an elephant dies; walls/gates/traps/ladders; ships on water, embarking on
  shore, boarding, wind/fire; pathfinding and combat tests.
- **Missions/campaigns:** additional triggers (dialogue, wave by trigger), campaigns of 3–5
  missions per faction, persistent unlocking, configurable skirmish and 12 unique custom maps + 12 custom ones;
  validation of every mission and headless simulation.
- **AI:** economic growth without magical income per faction, adaptive composition,
  easy/medium/hard difficulty, defense/retreat.
- **Interface/services:** main menu, persistent options (video/audio/keys), save/load
  with `SimHash` roundtrip, Shift queue, patrol, F12 history, portraits/icons and 2D art/animations.
  **Animations covered:** `Sprite` UVs, clip catalog 6×30/4×8/4×1/4×24, loop and
  one-shot, and visual validation with moving demo screenshots. **Audio already covered:** 5-bus mixer,
  289-clip catalog, adaptive music with crossfade/retry, per-mission ambiences,
  positional SFX with cooldowns, faction voices and legacy profile; manual validation with screenshots
  of the Audio tab EN/ES/FR and a real run with
  simultaneous `afplay` and clean exit.

## 4. Acceptance criteria (Definition of Done)

A roadmap task is considered done when:

1. The new logic is in the right layer (`Sim` pure if it is a game rule; `Presentation` if it is
   view/UI) and does not break determinism.
2. There are new tests that fail before and pass after (unit + integration where applicable).
3. The sample's `dotnet test` is green on `net8.0` and `net10.0`.
4. If a datum changes or content is added, `Validate()`/`ValidateMission()` covers it and
   `GameDataTests` passes.
5. The game launches and is playable (or at least a screen is captured with `ALIS_RTS_SHOT` if it is
   visual); no new console errors.
6. `02-estado-actual.md`, `06-hoja-de-ruta.md` (checkbox) and `10-registro-de-progreso.md` are updated.
7. If applicable, `09-guia-de-datos.md` and/or `05-render-2d-y-assets.md` are updated.

### Manual checklist per milestone (smoke test)

- [ ] Launches on macOS (and on Windows/Linux when possible) without exceptions.
- [ ] The full map is visible and the camera responds (WASD, center, wheel, minimap).
- [ ] Selection by click, box and double click; right click on tree, construction, farm, enemy, ground and corpse.
- [ ] Build farm/mine/barracks/archery range/workshop; see progress and completion.
- [ ] Train units, research and craft equipment, equip and see changes in the panel.
- [ ] Stances and formations change visible behavior.
- [ ] Announced Persian wave approaches and fights; victory upon destroying the Tachara; defeat if the Acropolis falls.
- [ ] Pause, speeds, restart; end screen and button.
- [ ] `ALIS_RTS_DEMO=1` with captures at several frames without errors.

## 5. Useful commands

```bash
# Sample suite (both TFMs)
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0

# A specific filter
dotnet test ... --filter "FullyQualifiedName~CombatTests"

# Physics module

dotnet test 4_Operation/Physic/test/Alis.Core.Physic.Test.csproj -c Debug -f net8.0

# Phase 0 engine tests
dotnet test 2_Application/Alis/test/Alis.Test.csproj -f net8.0 \
  --filter "FullyQualifiedName~PointerStateTests|FullyQualifiedName~GraphicManagerPointerTests|FullyQualifiedName~GraphicManagerOverlaySupportTests"

# Automated visual capture
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/batalla.bmp ALIS_RTS_SHOT_FRAME=230 dotnet bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll

# Debug validation panel (Debug build only): 15 checks + capture
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_SCREEN=main ALIS_RTS_DEBUG_VALIDATE=1 ALIS_RTS_NO_AUDIO=1 \
  ALIS_RTS_SHOT=/tmp/debug_panel.bmp ALIS_RTS_SHOT_FRAME=30 \
  dotnet bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll

# Native AOT publish and launch test (macOS Apple Silicon)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/aot.bmp ALIS_RTS_SHOT_FRAME=50 bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```


---

## v1.0 update (2026-12-21)

The executable catalog totals **561 sample tests** (including the 4 in `CinematicTests`, the 7 in `CampaignStarsTests`, the 3 in `MapLayoutTests` and the 5 in `TestingGroundsTests`) on `net8.0` and `net10.0` (+ **1151/1151** from the `Alis.Extension.Network` module, with real loopback session integration and disconnect + **4681/4681** from `Alis.Core.Physic`): includes `SimPhysicsTests` (bodies, filters, raycasts, water/land and separation), `ParticlesAndShadowsTests` (particles, shadows and water settings), `LocTests`/`CampaignDialogueTests` (EN/ES/FR parity and dialogues), `WikiCatalogTests` (coverage of the 193 entries, trilingual parity, icons/portraits), `ImageLoadingTests` (BMP pixel offset and icon loading),
`FactionDifferentialTests`, `TransportAndSiegeTests` (includes workers walking to crew
a machine and ladders that cross walls with two passengers), `CampaignTests`, `AiAdaptiveTests`,
`SaveStoreTests`, `OptionsAndRemapTests`, `BalanceTelemetryTests`, `WeatherAndEffectsTests`,
`PerformanceBudgetTests` (500 units + 200 buildings, average tick ≤ 4 ms), extension of
`AnimationTests` (24 effects), `UiBatchTests.Scale`/`Transform`, `ScreenLayoutTests` (28),
`GraphicsOptionsTests` (6), `TextureQualityTests` (2) and `ArtScaleTests` (3, scale and cells of all game art); the engine adds tests for `Sprite` tint/contrast,
viewport/resizing (`GraphicManagerViewportTests`), `UiBatch.Transform`,
`TextureUploader.Downscale` and `WorldEffectsRenderer` contrast, and the `Alis.Core.Audio` module
keeps 693/693. Native AOT publication and screenshots (including 1024×768,
1280×720 and 1600×900) are validated in the CI job and manually before each release.

## Update 2026-12-26 — Effects options

- `test/Presentation/EffectsOptionsTests.cs` (3): adjustment, limits, persistence and reset of the 16
  particle/shadow/light controls; localized rendering of the **Effects** tab; propagation
  of particle style (density/size/life/speed/opacity/budget/wind) and shadows
  (opacity/softness/size/offset) to `ViewSync`.
- `test/Presentation/GraphicsOptionsTests.cs` (+1): ranges, normalization, slider fractions and quality
  presets with the new values.
- `test/Persistence/MultiProfileAndOptionsTests.cs` (+1): JSON roundtrip and normalization of the
  new options; `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (+1): global style and
  active budget of `ParticleSystem`.
- Sample suite: **568/568** in `Debug` and `Release` × `net8.0` and `net10.0`; EN/ES/FR keys:
  **1246** identical. Real capture of `ALIS_RTS_SCREEN=options ALIS_RTS_OPTIONS_TAB=5` reviewed.
