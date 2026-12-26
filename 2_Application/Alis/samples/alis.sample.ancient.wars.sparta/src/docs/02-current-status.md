# 02 — Current project status

> As-of date: **2026-12-23** (v1.0 update; the detailed inventory below is kept as historical and the current status is summarized in §0). This document describes what exists *today* in the repository, not
> what is planned. The plan is in `06-roadmap.md`; the **detailed gap against the
> Documentary Encyclopedia** (and the adjusted next steps) is in
> [`11-encyclopedia-and-gap.md`](11-encyclopedia-and-gap.md). Before this latest iteration,
> the expanded inventory was kept in `10-progress-log.md`.

<p align="center"><img src="screenshoots/11_gameplay_base.png" alt="Lacedaemonian base at Thermopylae with the gameplay HUD." width="760"><br><sub>Lacedaemonian base at Thermopylae with the gameplay HUD.</sub></p>


<p align="center"><img src="screenshoots/16_gameplay_naval.png" alt="Naval units and coastline with water reflections." width="760"><br><sub>Naval units and coastline with water reflections.</sub></p>


## 0. v1.0 update (2026-12-21)

- **561/561 tests** for the sample on `net8.0` and `net10.0`; **1151/1151** for `Alis.Extension.Network`;
  **4681/4681** for `Alis.Core.Physic`; 180/180 for `Alis.Extension.Language.Translator`;
  151/151 for `Alis.Extension.Language.Dialogue`; 693/693 for the audio module; `osx-arm64` AOT
  verified with a native capture.
- **Content:** 3 factions, 16 equipment items, 14 technologies, 70 buildings, 67 units, 12 missions
  (4 per faction) across 12 unique custom maps, 1181 trilingual EN/ES/FR keys, campaign dialogues with the
  `Dialogue` module, and an expanded bitmap font with French accents and the typographic apostrophe.
- **Systems:** crew/capture, mounts/transport, stationary weapons, walls/gates/
  traps (fortified enemy bases in campaign and skirmish), crew and boarding from the HUD
  and right-click, two-slot siege ladders, naval/coasts, default economic AI +
  adaptive/retreat/support/siege behavior for all 3
  factions, configurable skirmish for 0–8 players according to each map's original capacity
  (Waterway/Thirst 8, Six Roads 6, Oasis/Archipelago/Ancient Sign 4, Over the River/Lake of
  War/Eternal Enmity 2), **network multiplayer for up to 4 players** over `Alis.Extension.Network`
  (WebSocket host/client, room polling, synchronized lobby/chat, and deterministic lockstep
  command sync with All/Allies chat), faction selector before campaign (Spartans/Egyptians/Persians),
  versioned JSON save/load with exact `SimHash` roundtrip,
  options/remap/UI scale/tutorial/autosave, weather/fires, **fire torches
  against buildings and walls with gradual deterioration and repair that extinguishes flames**, sprite tinting,
  **game physics on `Alis.Core.Physic`** (circular dynamic bodies, static bodies for
  terrain/water/walls/gates/buildings/nodes, filters, raycasts, AABB queries, and soft separation
  via sensor), aura caching, and a performance budget of ≤4 ms with 500 units + 200 buildings.
- **Marketing campaign: 6 polished EN/ES trailers (2026-12-23):** a launch campaign
  debuts with **2 spots of 15 s, 2 of 30 s, and 2 of 60 s** (English and
  Spanish versions): `ancient_wars_sparta_trailer_{15,30,60}s_{en,es}.mp4` (1920×1080, 30 fps,
  H.264/AAC `+faststart`). They include localized title cards and end cards, feature
  labels (3 empires, 12 campaigns, 67 units, 70 buildings, complete cities and walls,
  land/naval warfare, economy/diplomacy/formations, 3 languages, and multiplayer
  for up to 4 players), cinematic letterboxing, and **original epic music exclusive to the
  trailer** (`docs/videos/audio/trailer_epic_{15,30,60}s.wav`, synthesized from scratch in
  `docs/scripts/macos/generate_trailer_music.py`, without reusing the menu music). The material is captured
  from the real game with automated scenes (`ALIS_RTS_CAPTURE=1` + `ALIS_RTS_TRAILER_SCENE`:
  `ui`, `city_sparta/persia/egypt`, `units_land`, `units_naval`, `battle_land`, `battle_naval`)
  showing the 3 walled capitals with all their buildings, all 67 units on parade,
  combat with the HUD, and the 4-player lobby; the labels are composited with CoreText/AppKit
  (`docs/scripts/macos/render_trailer_overlays.swift`) and editing is automated with `docs/scripts/macos/generate_trailers.py`.
  The 3 original documentation trailers are kept.
- **Large maps with graphics streaming and culling (2026-12-23):** `ViewSync` stops instancing
  every map chunk at startup and keeps only visible portions active (with 1 chunk
  of prefetch): `SetCameraView`/`SetViewBounds` transmit the camera's visible rectangle and
  `SyncTerrain` creates/releases 8×8 chunk sprites, while `SimWorld` always retains all
  logic, nodes, buildings, units, orders, and AI for the full map. Textures of retired chunks
  are kept in a bounded cache (`MaxInactiveTerrainTextures = 48`) and the oldest
  are released from the GPU with `TextureUploader.ReleaseSpriteTexture`. Coastline
  overlays are also streamed (`SyncWater`), and viewport culling is applied to units, buildings,
  nodes/fauna, corpses/debris, projectiles, effects, particles, and shadows; animations and effects of
  anything off-screen are not updated. In the engine, `Sprite.Visible` allows skipping
  hidden sprites before animating/sorting/drawing, and `GraphicManager.SortSpritesByDepth` uses a
  stable O(n log n) merge sort (previously O(n²) insertion) for large visual batches.
  The HUD pre-culls overlays and lights per viewport and caches minimap terrain spans per
  map (and fog every 0.2 s), avoiding walking the whole map every frame. New tests
  `LargeMapStreamingTests` (2) on a **160×112** map: validate that only nearby chunks are activated,
  that logic and orders remain active off-screen, that the coastline appears when
  panning the camera, and that the retired-texture cache stays bounded (+2; total **561**).
- **Pixel-art terrain with integrated autotiles (2026-12-23):** `docs/scripts/macos/generate_terrain_assets.py`
  replaces straight transitions with a terrain renderer using continuous per-pixel noise
  (grass, dirt/sand, forest, and rock), a soft palette, and deterministic details (tufts, flowers,
  sand ripples, pebbles, leaf litter, mushrooms, cracks, and moss), plus 8-neighbor mask
  autotiles: rounded corners and dithered edges between grass, sand, and forest, wet beach, and
  foam/shallow-water shores in the sea (the sea interior keeps the inherited waves and RNG
  flow), plus rock plateaus with rounded corners, lit bevels, stratified cliffs,
  cast shadows, and boulders. The **748 chunks** of the 25 layouts are regenerated without
  changes to simulation, `SimHash`, or saves.
- **Consistent scale for mounts, chariots, and rams (2026-12-23):** `draw_ram_frame` is redrawn
  on a 64×48 canvas (horned bronze head, long body, ribbed roof, two large
  wheels, crew, and banner), and `draw_chariot_frame` on 72×56 (full-size horses,
  chariot with spoked wheel, driver/archer, and scythes on the battle chariot).
  `ViewSync.UnitBaseVisualScale` applies 1.18× to horses, camels, and steeds (including their shadow)
  before the load modifier, and base sprites, animation sheets, and UI previews are regenerated;
  `ArtScaleTests` and `ViewSyncEventsTests` cover the new proportions.
- **Visible and reactive fauna (2026-12-23):** `AnimalHomeRadius` becomes 13 tiles, roaming uses
  radius 8, and fleeing 4.8; animals start earlier (initial waits 0.15–0.6 s), choose reachable
  targets with `IsAnimalPathClear`, go around obstacles, retry a short step on
  islets/corners, and flee farther. Determinism and saving are preserved; new test
  `AnimalEcologyTests.CampaignAnimalsShouldRoamVisiblyAcrossTheMap` (+1; total **561**).
- **Subtle selection indicator hidden under menus (2026-12-23):** the neon-green selection ring
  becomes a subtle double stroke (dark shadow + translucent jade `UiTheme.Selection`
  alpha 190), smaller with a gentle pulse (`DrawUnitSelectionRing`); selected buildings
  use a thin outline with shadow. In addition, `HudController.IsWorldOverlaySuppressed` stops drawing
  all world overlays (rings, bars, pips, order markers, formation preview,
  placement, flags) when pause, help, confirmation, results, designer,
  missions menu, or diplomacy is open, so the menu completely covers the battlefield and
  no green indicator leaks through. New test in `RtsGameStateTests`
  `PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing` (+1; total **561**).
- **Rank-based formations, steerable preview, and global stance (2026-12-23):** `FormationLayouts`
  classifies each unit with `FormationRole` (melee and animals at the front, archers/ranged
  units, artillery/siege, and heroes/helot workers at the end) and distributes rows or columns in
  that order; `MoveCommand.Facing` (also serialized over the network) orients the formation and units
  turn on arrival. Holding the right mouse button on the ground activates a ghost destination
  preview with an orientation arrow that follows the mouse (`RtsGame.BeginFormationDrag`,
  `UpdateFormationDrag`, `CommitFormationDrag`, `HudController.DrawFormationPreview`); releasing confirms
  the movement in that direction. `IssueStance` and `HandleStance` apply the stance to all selected
  units, including mixed groups with helots or inactive units, and buttons are only marked
  active if the entire selection matches. New tests in `FormationTests` (3),
  `OrdersTests` (1), and `RtsGameStateTests` (2); `NetworkProtocolTests` extends the roundtrip of
  `MoveCommand.Facing` (+6; total **561**).
- **Visible slots and dynamic loading on vehicles, animals, and siege (2026-12-23):** `Unit`
  exposes `SlotCapacity`, `OccupiedSlots`, `FreeSlots`, and `HasSlotIndicator` by summing crew and
  passengers (beasts, chariots, ships, and siege weapons). `HudController.DrawUnitSlotPips` draws
  one square per slot above each visible carrier: yellow for occupied and gray for free.
  Occupancy modifies gameplay and presentation: `SimWorld.GetUnitLoadSpeedMultiplier` slows
  movement by up to 18% at full load, `GetUnitLoadDamageMultiplier` adds up to 20% damage
  with passengers, and `GetUnitLoadCooldownMultiplier` reduces reload by up to 15%; ramming gains
  an additional 25% per load. `ViewSync` speeds up the animation of empty carriers and makes it
  heavier with load (1.25×→0.75×), slightly increases their scale and tint, widens their shadow, and
  spaces their footprints. New tests in `TransportAndSiegeTests`, `ViewSyncEventsTests`, and
  `RtsGameStateTests` (+3; total **561**).
- **Testing grounds and playable edges (2026-12-23):** the testing map's camp is
  moved to `(8,8)` (29×23 tiles) with its private dock at `x=36..45`, `y=19..30`; bases,
  units, nodes, and anchors in full mode are kept several tiles away from the edges
  (`SkirmishBuilder.BaseAnchors`, edge margin ≥6, mission, and 63 chunks regenerated). Additionally,
  `CameraRig.SetScreenMargins` with `TopPlayfieldInset=340` and `BottomPlayfieldInset=192` allows panning
  the map edges below/above the HUD so that no tile is trapped in an
  unplayable area. Tests in `TestingGroundsTests` and `CameraRigTests` (without changing the total **561**).
- **Custom upgrade, weapon, and unit icons (2026-12-23):** `docs/scripts/macos/generate_ui_assets.py`
  adds 14 technology icons `ui_i_tech_<id>.bmp`, 67 training previews
  `ui_i_unit_<id>.bmp` with the unit and its armament insignia, and 67 loadout portraits
  `ui_p_unit_<id>.bmp` with loadout icons. The research grid uses each technology's icon, the
  training grid uses each unit's preview (including ships and machines), the
  designer shows the active loadout icons over the portrait, building upgrades use the
  destination building's icon, and the wiki prioritizes custom icons in all categories
  (`unit_<id>`, `b_<id>`, `tech_<id>`, `equip_<id>`) with a loadout portrait in the unit detail.
  New tests in `EquipmentVisualTests` (2) and `RtsGameStateTests` (1), total **561**.
- **HUD in separate columns (2026-12-23):** objectives/alerts are in the left column
  (`HudObjectivesX=56`, responsive width 230–306), tips are in the upper center column
  between them (width up to 640, also visible with the F12 log open), and the event log is
  in the right column (width 300–430); `TryGetHudTutorialBounds`, `HudEventLogWidth/X`, and
  `HudPanelsBottom` recalculate non-overlapping bounds at 1280×720 and 1024×768 and clip rows/alerts
  above the bottom bar. Tactical pause removes the "Campaign" button and the `M` key no longer
  opens quick mission switching (19 remappable actions); tests
  `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated` and
  `PauseMenu_ShouldNotOfferQuickMissionSwitching` (total **561**).
- **Performance and FPS cap (2026-12-23):** OpenGL pointers (`Gl.GetCommand`) are cached,
  sprite textures are shared per resource (`TextureUploader.GetOrCreateSpriteTexture`),
  contiguous `Sprite` passes reuse program/VAO/blend/binding, `UiRenderer` caches
  samplers and `BitmapFont` uses an ASCII table, and `AnimationLibrary` reuses sheet names and clips.
  `ContextHandler` applies a precise limiter with `Stopwatch` and hybrid sleep+spin waiting, reads
  `GraphicSetting.TargetFrames` every frame (30/60/120 FPS), disables vsync on macOS
  (`ISwapIntervalPlatform`), and caps the web loop by rAF. Options → Video lets you choose **30,
  60, or 120 FPS** (default 60) and persists it in `PlayerProfile.FpsLimit`; tests
  `GraphicsOptionsTests.ShouldValidateAndCycleFpsLimits`,
  `ProfileStoreTests`, `AnimationTests.SheetAndClipLookupsShouldReuseCachedInstances`, and
  `RtsGameStateTests` (total **561**).
- **Cursor only for helot actions in gameplay (2026-12-23):** `HudController.DrawCursor`
  ignores hover icons of all UI/menu regions and always draws the default arrow
  in menus, options, wiki, pause, HUD, buttons, and build palette. `GetCursorHint` requires
  your own helots/workers selected and only shows helot action icons in the world
  (chop, hunt, gold, build, repair, crew, board, move, and building placement);
  military selections and enemy targets keep the arrow. Updated tests in
  `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud` and
  `Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked` (total **561**).
- **Gallery, trailers, and reproducible capture (2026-12-23):** **20 captures** of real gameplay in
  [`screenshoots/`](screenshoots/README.md) and **3 trailers** (15 s,
  30 s, and 60 s) in [`videos/`](videos/README.md), encoded at
  1920×1080/30 fps H.264/AAC with the game's original music. Capture uses the new mode
  `ALIS_RTS_TRAILER=1` (60 s script: menus → faction → campaign → cinematic → economy → march
  → combat → naval → diplomacy/log/help/pause) and `ALIS_RTS_RECORD`/`ALIS_RTS_RECORD_FRAMES`
  from `GraphicManager`, which writes raw RGBA frames without relying on system screen capture;
  `ALIS_RTS_CAMERA`, `ALIS_RTS_SELECT_UNIT`/`ALIS_RTS_SELECT_BUILDING`,
  and the `eventlog`/`help` screens are also added for documentation. The initial mission now accepts any
  template from `MissionCatalog.FindTemplate` (including `testing_grounds` in Debug). All
  Markdown documents and READMEs include updated captures.
- **Custom selection voices (2026-12-23):** all **67 units** have their own short clip
  (`voice.unit.<id>`, 0.19–0.43 s, peak 0.60) with a per-faction/class/role profile; on selection
  (click, box, same type, group, idle worker, or hero portrait) they play occasionally
  (~50%, heroes always try) with a global 2.4 s spacing, a 9 s per-unit cooldown,
  one instance, and silence during narration; 289 total WAVs (166 base + 123 narrations) and
  `GameAudioTests` (4 cases).
- **Connected fortifications (2026-12-23):** ordinary buildings always face the camera
  and walls, gates, and towers use **4×32** link sheets with 16 neighbor masks
  (straight, corners, crossings, and ends) and 2 states; gates open/close on demand with
  `ToggleGateCommand` (pathfinding, physics, saves, `SimHash`, and network), and the 3 wall towers
  (`watchtower`, `persian_watchtower`, `egyptian_watchtower`) are built on their own completed
  segment, house up to 4 units or artillery pieces with `GarrisonCommand`, and fire
  volleys at visible enemies; 7 new tests (`FortificationsTests`, animation, and HUD).
- **Debug/Release build profiles:** in `Debug`, `GameBuild` unlocks all
  missions and campaigns (`MissionCatalog.IsSelectable`), grants the human player all
  technologies and equipment (applying their passive bonuses once), shows a testing-build
  label and the window title `[DEBUG]`, and emits `[ALIS-DEBUG]` traces to the log
  and F3 overlay (startup, profiles, missions, save/load, key events, and periodic
  snapshots). In `Release`, sequential progression, economy, and UI are normal, with no traces
  or unlocks, ready to ship (`dotnet publish -c Release`). Tests: `DebugBuildTests`.
- **Testing grounds only in Debug:** new template `mission_testing_grounds.json`
  (`testing_grounds`, 72×56, 63 custom chunks) visible in Custom Game only when
  compiled in `Debug` (`FrontEndCatalog.DebugMaps`, `MissionCatalog.CustomTemplates`, `[DEBUG]` label
  and note in the preview). When choosing any of the three factions, the map places
  all their buildings and units (with crews in machines and ships and naval hulls in the water),
  grants 5000 gold/wood/food, and, together with the Debug unlock, all technologies and equipment;
  with no rivals it uses a free 24 h mode. In `Release` it disappears from the catalog and `SkirmishBuilder`
  falls back to the normal template. Tests: `TestingGroundsTests` (5 cases),
  `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction`, and naval start
  validation in `GameDataValidationTests`.
- **Ancient Wars: Sparta visual identity:** public title `Ancient Wars: Sparta` in window, menu,
  loading, credits, and metadata; credits mention the **ALIS Engine** graphics engine and
  `https://www.alisengine.com` (trilingual). Custom pixel-art app icon (`Assets/Icon/app.bmp`
  and `app.ico`: beveled bronze frame, black field, and beveled golden lambda, drawn on a 64×64
  logical grid and 4× nearest-neighbor scaled to 256×256), shield emblem with lambda, redesigned
  menu/campaign backgrounds, ornate minimap ring,
  bronze/crimson-framed portraits, and **244 icons** on obsidian plates with bronze bevels and
  redesigned glyphs (lambda coin, amphora with wheat, population helmet, hammer/chisel, scroll
  with quill, classical bust, etc.). `UiTheme` switches to a stone/bronze/gold palette with crimson accents.
- **Cinematics and audiovisual narrative:** 3 campaign prologues + 12 mission cinematics +
  skirmish (41 lines, 3 shots per mission) with trilingual EN/ES/FR script, subtitles, and spoken
  voice in all three languages (`Assets/Audio/Voice/Cinematics/`, 123 WAVs with fluent neural voices
  from `edge-tts` at 24 kHz, per-speaker English casting, and natural pacing/tone direction
  without resampling or clipping), cinematic camera
  over the live map with semantic anchors, zoom, pans, fades, letterboxing, atmosphere, and
  skip/advance controls; details in `04` §4.1 and `12` §5.
- **Campaign stars and rewards:** each campaign mission scores 0 to 3 stars according to
  completed tasks (`MissionStars`: maximum with all tasks, fewer with partial victory,
  zero on defeat; `ProtectBuilding` counts as completed if it survives to the end). The profile saves
  the best score per mission (`MissionBestStars`) and `CampaignProgress` unlocks the next
  mission with at least 1 star. Completing each campaign unlocks a **special map** and a
  **special unit** for its faction; earning 3 stars in all 12 missions unlocks a **unique unit
  per faction** (6 new units, 67 total, trainable in the barracks and locked in
  simulation/HUD until the requirement is met). Three custom special templates (`special_hot_gates`, `special_royal_road`, `special_nile_delta`)
  and nine custom templates (`mission_custom_*.json`), plus the testing template only in
  Debug (`mission_testing_grounds.json`), with their own layout, resources, and themed decoration
  (748 chunks across 25 `mapId`s: 24 public + 1 testing-only Debug) are chosen from Custom
  Game; the campaign selector shows stars/status of
  rewards and results notify unlocks. Tests: `CampaignStarsTests` and
  `CampaignProgress`/profile/simulation.
- **Expanded original mechanics:** teams/alliances in custom battle and local room
  (shared vision, objectives, auras, traps, AI, and allied minimap), **naval boarding** with
  marine infantry superiority and prize crew, armor aura from **stationary shields** with crew,
  hero abilities at **levels 4–6** (power, radius,
  cooldown, and armor) persistent, the healer's temporary **healing camp**, and AI that uses
  hero abilities and revives fallen heroes.
- **Detailed tactical preview in Custom Game:** the setup screen draws
  the actual map of the selected scenario (`SkirmishPreview` from `SkirmishBuilder.BuildPreview`
  with caching per map/factions/rivals and `ChunkSize`): terrain with deterministic procedural
  textures (grass, forest with canopies, speckled sand, faceted rocks, water with waves and
  coastal foam), chunk grid, rulers/ticks on the edges, wood/gold/hunt markers,
  walls/flags and numbered bases, an 8-tile scale bar, and size labels;
  all public maps share scale so their shape and real size can be compared, and the
  72×56 testing grounds fit the frame. Legend with the real resource and base icons;
  updates when changing map or rivals. Tests: `MapPreviewTests` (2),
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend`, and
  `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`.
- **Showcase units in Custom Game:** each participant (human or AI player,
  also in multiplayer) starts with a horse of their faction with a mounted rider, a
  special mount with its riders (Lacedaemonian battle chariot, Persian war elephant, Egyptian
  heavy chariot, with a driver when required), and a siege machine with crew (catapult,
  Persian ram, or stone thrower). `StartUnitDef` supports `carrierIndex`/`asCrew`,
  `SimWorld.Initialize` mounts riders and assigns crew when creating the game, and
  `SkirmishBuilder` places them deterministically; tests: `SkirmishStartingForcesTests` (4).
- **Refined HUD and modal confirmations:** the in-game top bar goes from nine shortcuts to only two applicable toggles (help and audio); Options opened from a battle hides resolution, screen mode, and the Network tab, and Restore Defaults preserves the window. `HudController.Confirm.cs` draws a modal Yes/Cancel dialog before exiting the game, leaving the battle, restarting the scenario, changing mission, loading over the current game, overwriting/deleting slots, deleting the profile, resetting progress, or leaving a multiplayer room; it blocks background input/simulation and destructive actions accept Enter or a safe click. Tests: `RtsGameStateTests` (2 new flows for confirmations and options in game).
- **UI visual polish and opaque tooltips:** `DrawTooltip` uses an opaque `#06080b` background (alpha 255), gold border, shadow, padding, and viewport clamping; `Wrap` splits long words; the main menu places the emblem and title on its own opaque plate below the top band; the idle-worker icon moves over the minimap; F12 log on the right and tutorial hidden only in modal overlays; diplomacy clear of the objectives column; text in Options, Custom Game, Load/Save, Multiplayer, profile, and wiki fits real width or uses `FitText`; opaque `InkSolid`. Tests: `MainMenu_ShouldRenderUnsplitOpaqueTitleAndOpaqueClampedTooltip`, `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated`, and `HudController_Wrap_ShouldSplitLongWords` (3 new; total **561**).
- **Paid, timed retraining:** trained units no longer change equipment for free;
  the selection panel shows equipment read-only and a **Retrain** button that opens the
  designer in retraining mode. Confirming charges resources and loot stock per unit in the
  group atomically, moves units to `UnitState.Retraining` with a timer (immobile,
  no orders or combat, but targetable and mortal) and applies the new loadout only when finished;
  requires a completed owned building that trains the class. Tests: `RetrainingTests` (4),
  `RtsGameStateTests.Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress`,
  `UnitDesignerTests`, and updated `NetworkProtocolTests`; 18 new EN/ES/FR keys (**1181**).
- **Equipment icons and animations:** each of the 16 items in `gamedata.json` has a unique
  32×32 icon (`ui_i_equip_<id>.bmp` with its own silhouette: weapons, shields, ram, stone,
  ram, tusks, crossbow, gauntlets) used in the selection panel, designer rows,
  workshop, and wiki entries (`WikiCatalog`), and its own directional 6×30 animation sheet
  (`e_<id>_sheet.bmp`) with distinct motion per weapon/shield. The 14 humanoid military units
  use body sheets without baked-in equipment, and `ViewSync` composes weapon and
  shield layers from the live loadout in idle/walk/attack/work. Tests: `EquipmentVisualTests` (5)
  and updated `ImageLoadingTests`/`AnimationTests`/`WikiCatalogTests`.
- **Ecosystem-specific hunting animals:** each map assigns native fauna by ecosystem
  (`highlands`: ibex/deer; `plains`: deer/boar; `desert`: gazelle/oryx/ostrich; `nile` and
  `wetlands`: gazelle/oryx/ostrich; `coast`: boar/deer; `islands`: ibex/boar) via
  `AnimalSpecies`. Hunt nodes (`p_animal_<species>` 64×48 + 4×1 sheet) roam their
  territory, flee from workers, stop when cornered, are chased and harvested until
  meat is exhausted; their position, cell, home, target, and timers are saved and included in
  `SimHash`. Tests: `AnimalEcologyTests` (4) and `AnimalArtTests` (1).
- **Larger, unique, decorated maps:** each of the 12 campaign missions, the 9 custom
  templates, the 3 special templates, and the Debug-only testing template has its own `mapId`, grid, and
  size (from 40×32 to 72×56; campaign 48×40/56×40). `docs/scripts/macos/map_layouts.py` defines 25 themed layouts
  (24 public + testing grounds) with rivers, fords, islands with
  causeways, passes, oases, and more nodes (`wood`/`gold`/`hunt`); `generate_terrain_assets.py` adds
  shore/forest transitions and 12 procedural themed decorations per map (columns, shields,
  banners, braziers, obelisks, palms, altars, amphorae, siege gear, and wrecks) without cluttering
  the terrain or touching simulation. Tests: `MapLayoutTests` (3) and updated counts in
  `GameDataTests`/`CampaignTests`.
- **Fair gold mines in Custom Game:** `SkirmishBuilder.EnsureBaseGoldNodes` adds
  an owned gold deposit near each participant's base (human or AI) without overlapping
  buildings, walls, or units, and `AiDirector.FindOwnGoldNode` picks the deposit closest to its
  base that is not closer to another base, preventing the AI from building its mine next to the
  player's; tests: `SkirmishGoldDistributionTests` (2).
- **Art/audio:** refined pixel-art sprites (outline, material shading, faction
  emblems, and readable scale) for all **67 units** (48×48; elephants 64×64; rams 64×48;
  chariots 72×56; heavy ships 56×48; mounts and steeds at 1.18×), **70 buildings** at
  32/64/96/128 px according to footprint, props (tree 48×56,
  gold/hunt 48×40, scaffold 64×64), and a redrawn 24-effect atlas; **165 animation sheets**
  directional: units **6×30** (6 clips × 5 canonical views S/SE/E/NE/N, mirrored for
  western views → **8 directions**, edge light, and rear view with layer), buildings **4×8** (2
  clips × 4 2.5D facades with volume); autotiled pixel-art terrain (seamless ground,
  rounded corners, integrated cliffs and shores);
  **460 UI BMPs** (244 32×32 icons, 204 96×96 portraits, 8 backgrounds/frames/halo, and ornate
  minimap ring), **6 hunting fauna species** with 64×48 BMPs and their own 4×1 sheet,
  **procedural particles and shadows** (`Effects/`), **748 terrain
  chunks**, and 289 custom WAVs; inherited unlicensed assets removed from the sample (D-20).
- **Responsive resolution and real graphics options:** the game starts by default in **full
  screen** (`Windowed=false`) via `IWindowModePlatform`/`GraphicManager.SetFullscreen`
  (macOS `toggleFullScreen:`, borderless on the monitor on Windows, Linux EWMH, web Fullscreen API);
  Options → Video includes **Screen Mode** (Fullscreen / Window) persisted in the
  profile. In windowed mode, 6 4:3/16:9 resolutions are used, persisted and forceable with
  `ALIS_RTS_RESOLUTION`; front-end on a 1280×720 logical canvas with letterboxing and gameplay with
  a logical viewport based on window and UI scale (`ScreenLayout`, pointer converted to logical
  coordinates, `UiBatch.Transform`, `CameraRig.SetViewportSize`).
  Global contrast in shaders (`Sprite`/`WorldEffectsRenderer`), texture quality with
  `TextureUploader.ResourceScaleProvider`/`Downscale` and sprite reload, shadows/water/lights/
  footprints/particles governed by `ViewSync`/`HudController`, and Options panel reorganized into
  cards with window/framebuffer/scale information. The **frame limit** (30/60/120
  FPS) is chosen in Options → Video, applied live to `GraphicSetting.TargetFrames`, and saved
  in the profile (`FpsLimit`).
- **Interface and navigation:** all framed screens use a title plate, Greek key
  (meander) on panels, beveled buttons with rivets, and a bronze/gold/stone palette; menu
  panels, popups, confirmations, HUD, and overlays are **opaque** (alpha 255) with a dark modal scrim and
  high-contrast buttons so the background never makes text transparent; `UiTheme.FitText`
  keeps labels and buttons from overflowing their box (also in French), descriptions
  wrap, and text fields show the cursor at the end. The in-game HUD is close to the
  original capture: floating opaque panels without full-width opaque bands, objectives panel
  with parchment, ornate circular minimap, framed resource strip, and
  orders grid with Greek-key frame; the selection panel is capped at 780 logical px for ultrawide and
  pause/help/designer/chat/diplomacy adapt to logical height (including 1.3× UI scale). The
  contextual cursor replaces the system pointer with action icons (axe for chopping, bow for hunting,
  sword for attacking, hammer for building/repairing, etc.) both over the orders grid and menus
  and over world targets. Gameplay tips can be enabled/disabled from the card itself or Options → Game,
  with a persistent preference (`ShowTutorialHints`).
  On macOS, the window is clamped and centered within the visible desktop when changing resolution.
  Reference and details in `12-original-interface.md`.
- **Web export (`browser-wasm`):** the sample is also published as a static bundle
  (`index.html`, `main.js`, `_framework/`, `app.ico`, and `app.bmp`) with Mono + Emscripten/WebGL2 and
  OpenAL. The `browser-wasm` profile is enabled only with `RuntimeIdentifier=browser-wasm` and does not touch
  desktop AOT. `WebAssemblyPlatform` uses `[UnmanagedCallersOnly]` callbacks and an
  `emscripten_set_main_loop_arg` loop; `Gl.WebGLMode` adapts shaders to GLSL ES 3.00;
  `BrowserPlayer` shares the OpenAL context and applies gain via `alisSetSourceGain`;
  `PersistentStorage` maps profiles and games to `localStorage` (`alis:`) while keeping normal files
  on desktop. `Debug` preserves unlocks and `[ALIS-DEBUG]` traces in the browser;
  `Release` keeps normal progression. The canvas fills the browser viewport and synchronizes
  the backing store with `devicePixelRatio` (cap 2×), so GL resolution, layout, and
  clicks match at any window size and when resizing/entering fullscreen.
  Verified in headless Chrome with captures of menu, campaign, gameplay, and wiki at 900×600, 1920×1080,
  and 1280×720 at DPR 2×, live resizing, input, audio, persistence, `F5`, and Debug/Release
  startup (`net10.0` and `net8.0`).
- **Encyclopedia and visual fix:** `GameScreen.Wiki` screen (F2, main menu, pause, and HUD)
  with 7 chapters and 193 trilingual entries generated from data (units, buildings, technologies,
  equipment, factions, 12 missions, and 11 guides), searchable scrollable list, detail card with portrait,
  stats/requirements/rewards, **clickable cross-links** between entries (units,
  buildings, technologies, equipment, factions, missions, and guides) with Back/Forward history
  (buttons, Backspace, and Alt+arrows), and keyboard/mouse navigation. `Image.LoadFromStream` jumps
  to the BMP's `pixelDataOffset` (previously it read 20 header bytes and shifted each row by 5 px with
  wrap), eliminating crooked clipping of sprites, icons, and terrain text; chunks use
  `chunk_{mapId}_r{row}_c{col}.bmp`.
- **Pending:** only `F6-02`…`F6-04` (editor, more content, and mods), post-1.0; `F6-01`
  (network multiplayer) is complete. Details and checklist in `15-v1-release.md` and
  `06-roadmap.md`.

## 1. Snapshot

| Aspect | Status |
|---|---|
| Sample path | `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` |
| Game project | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` (`net8.0;net10.0`, Exe output) |
| Test project | `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (`net8.0;net10.0`, xUnit) |
| Namespaces | `Alis.Sample.Ancient.Wars.Sparta[.Game.*]` (game) and `...Test.*` (tests) |
| Visible game name | **Ancient Wars: Sparta** (single title in window, menu, dialog, macOS bundle, and credits; no "Alis" in the title); sample `Ancient.Wars.Sparta`; credits with **ALIS Engine - https://www.alisengine.com** |
| Debug build | ✅ 0 errors on `net8.0` and `net10.0`; ALIS and AOT analyzers active in the game project |
| AOT publish | ✅ `dotnet publish -c Release -f net10.0 -r osx-arm64` with no ALIS/IL errors; native binary launched and captured |
| Web export | ✅ `dotnet publish -c Release -f net10.0 -r browser-wasm` generates `AppBundle/` with WebGL2/OpenAL; canvas fitted to browser viewport with DPR 1×/2×, live resize, scaled clicks, menu, gameplay, wiki, audio, `F5`, and `localStorage` verified in headless Chrome (900×600, 1920×1080, and 1280×720); also `net8.0` and `Debug` |
| Sample tests | ✅ **561/561** on `net8.0` and `net10.0`; **1151/1151** for `Alis.Extension.Network` |
| Related engine tests | ✅ **4681/4681** for `Alis.Core.Physic` + 50 filtered on `net8.0` + **180/180** for `Alis.Extension.Language.Translator` + **151/151** for `Alis.Extension.Language.Dialogue` + **693/693** for the `Alis.Core.Audio` module + **1010/1014** for `Alis.Test` (4 skipped), **3191/3191** for `Alis.Core.Ecs.Test`, and **1583/2196** (613 skipped) for `Alis.Core.Graphic.Test`, with viewport/resize, `UiBatch.Transform`, `Downscale`, and effect contrast |
| Real execution | ✅ Default launch in fullscreen (macOS AOT 1920×1080 logical / 3840×2160 framebuffer; Window option persisted in profile) and resizable window (1024×768, 1280×720, 1600×900 with `ALIS_RTS_RESOLUTION`); mouse and keyboard validated on macOS; native captures verified for menu, options (5 tabs), wiki, narrative loading (EN/ES/FR), gameplay, and maps |
| Factions | **3**: Lacedaemonians, Persians, and Egyptians (all playable) |
| Playable missions | **12** (4 per faction) on 12 custom maps + **12 public custom maps** (9 documented and 3 special) + **1 Debug-only testing grounds** with its own template; `MissionCatalog` with stars, unlocks, and campaigns |
| Data | 3 factions · 16 equipment items · 14 technologies · 70 buildings · 67 units · 12 missions |
| Languages | English (default), Spanish, and French; code, identifiers, assets, and source data in English; documentation in Spanish |
| Profile | `ProfileStore` JSON: language, last mission, completed missions, **best 0–3 star score per mission (`MissionBestStars`)**, mixer, video/game options (**`Windowed` false = fullscreen by default**, **FPS limit 30/60/120 (`FpsLimit`)**), **19-key remap, UI scale, tutorial, autosave, focus pause**; **v1 save/load in 6 slots (`SaveStore`)** |
| Active art | 67 unit BMPs + 70 building BMPs + props + **748 terrain chunks** + **165 animation sheets** + `fx_world.bmp` 4×24 atlas + **460 UI BMPs** (244 icons, 204 portraits, 7 backgrounds/frames, and 3 faction banners) + **289 audio WAVs**; inherited assets removed (D-20) |
| Documentation | `src/README.md` + `src/docs/` (Spanish) |
| Original references | PDF manual + **Documentary Encyclopedia PDF** + Wikipedia article (in `original_game/` and `01`/`11`) |

## 2. Code map

```text
src/
├─ Program.cs                      # Composes settings/scene with RtsGame
├─ Assets/
│  ├─ Data/gamedata.json           # Factions, equipment, technologies, buildings, units (texts {en,es,fr})
│  ├─ Data/strings-{en,es,fr}.json  # 1181 identical keys for UI, alerts, help, tooltips, and wiki
│  ├─ Audio/{Music,Ambience,Sfx,Voice}/       # Original WAV music, ambience, SFX, and voices
│  ├─ Data/mission_*.json · mission_custom_*.json · mission_special_*.json · mission_testing_grounds.json  # 12 missions + 9 custom + 3 special + 1 Debug-only testing
│  ├─ Data/campaign_dialogues.json # Dialogue trees for the 3 campaigns and skirmish
│  ├─ Sprites/…                    # Base BMPs, 748 terrain chunks (25 layouts, 24 public + 1 Debug-only), 165 *_sheet.bmp sheets, and fx_world.bmp 4×24
│  └─ font/ · Icon/
├─ web/
│  ├─ index.html · main.js         # Browser host (canvas, dotnet.js loading, error feedback)
│  └─ native/                      # alis_web.c (EM_JS, events, storage, audio) + emscripten.c/libEGL.c/openal32.c stubs
└─ Game/
   ├─ RtsGame.cs                   # Single director: input with modifiers, ticks, events, camera, HUD, audio, profile
   ├─ Audio/                       # AudioCatalog (289 clips), GameAudio (mixer, adaptive music, SFX, voices)
   ├─ Core/SimHash.cs              # FNV-1a state hash (determinism)
   ├─ Localization/                # Loc over Translator (EN/ES/FR, fallback), LocalizedText
   ├─ Persistence/ProfileStore.cs  # JSON profile (options/progress)
   ├─ Persistence/PersistentStorage.cs # Files on desktop or localStorage in browser (alis:)
   ├─ Data/                        # POCO definitions + GameDatabase (loading/validation)
   ├─ Sim/                         # Pure deterministic simulation at 30 Hz:
   │  ├─ SimTypes/SimCommands/SimEvents/SimEntities/MapGrid
   │  ├─ SimPhysics.cs             # Deterministic adapter over Alis.Core.Physic (bodies, statics, filters, queries, raycasts, separation)
   │  ├─ SimWorld*.cs              # Core, commands, movement, economy, combat, states/vision
   │  ├─ UnitDesigner.cs           # Variable cost/time, loot stock, loadout validation
   │  ├─ VisibilityGrid.cs         # Per-player fog (unknown/explored/visible)
   │  └─ StatusEffects.cs          # Temporary states and queries
   ├─ Ai/                          # Budgeted A* pathfinder, formations, wave-based AiDirector
   ├─ Missions/                    # MissionCatalog + MissionRuntime (objectives, triggers, victory/defeat) + CampaignDialogue (Dialogue module)
   └─ Presentation/                # CameraRig, ViewSync (animated views and effects), SelectionState/Groups,
                                   # HudFrame, HudController, Animation/SpriteAnimation.cs
```


Shared deterministic generators and trailer tools live in the repository root at `docs/scripts/macos/`.
## 3. What is implemented

### 3.1 Data and content

- **Factions:** Lacedaemonians, Persians, and Egyptians, with buildable buildings, main center,
  worker, infantry classes, hero, and support units. Descriptions, names, and
  abilities are in `gamedata.json` in English, Spanish, and French; data ids are stable
  and in English.
- **Buildings (34):** Lacedaemonians — Acropolis→Palace, Warehouse, Granary, Farm (3), Mine,
  Barracks, Shooting Range, Workshop (2 slots), Siege Workshop (requires barracks), Oracle; Persians —
  Tachara, Persian Barracks, Pen (2), Refinery (3), Planning Hall, Ritual Hall, Healer's
  Hut, Wood and Food Storage, Fire Altar→Sanctuary, Camel Corral→War Animal
  Farm; Egyptians — Pharaoh's House→Pharaoh's Palace, Oasis (4), Gold Sieve (4),
  Egyptian Barracks, Egyptian Shooting Range, House of Knowledge, Egyptian Temple, Wood and
  Food Storage. Storage/capacities per resource and race; timed upgrades with cost.
- **Units (24):** Lacedaemonians — Helot, Psiloi, Spartiate (id `spartiate`), Hoplite, Leonidas,
  Flutist, Mystery, Ram; Persians — Slave, Persian Archer, Persian Spearman, Immortal, Xerxes,
  Healer, Fire Acolyte; Egyptians — Nubian, Mighty Nadsez, Pharaoh's Guard, Egyptian Archer,
  Inaros (custom hero D-15), Priest of Horus, Priest of Anubis, Priestess of Bast,
  Panther. Level 6 heroes with abilities; 3-rank veterans for ordinary warriors.
- **AOT-safe loading:** `GameDataJson` and `JsonRead` build POCOs with the AOT-safe JSON tree
  over `Alis.Core.Aspect.Data.Json.JsonNativeAot` (`Game/Core/AlisJson.cs`), without
  `System.Text.Json` or reflective `JsonSerializer`; `ProfileStore` reads and writes with the same
  ALIS JSON; `Loc` tables and data/mission JSONs are read from `assets.pack` with
  `AssetRegistry`.
- **Equipment (10):** 3 slots, variable cost/time, limited loot stock, selling loot
  individually or in batches of 5 at half value, two-handed weapons incompatible with shields,
  research/crafting, and **paid, timed retraining** (already trained units
  do not change loadout for free; during training they are immobile, ignore orders, do not
  fight, and remain targetable). **Technologies (5)**, hero/support abilities, states, and triggers
  described in `09-data-guide.md` and `11-encyclopedia-and-gap.md`.
- **Missions (3):** `mission_thermopylae.json`, `mission_persia.json`, `mission_egypt.json`;
  56×40 map with 8×8 tiles per chunk, 22 trees, 7 gold deposits, and 9 hunt nodes; players,
  starting buildings/units, primary/secondary objectives, and AI configuration.

### 3.2 Simulation (`Game/Sim`, `Game/Ai`, `Game/Missions`)

- **Fixed 30 Hz tick**, deterministic, with no render dependencies; commands applied at the start of the
  tick; events drained by presentation/missions.
- **Commands:** move/attack-move, attack, stop, gather, hunt, build, repair,
  loot, assign worker, place building, train (with optional designer `Loadout`),
  research, craft, equip, stance, formation, toggle weapon (`ToggleWeaponCommand`),
  hero ability, support ability (`UseAbilityCommand`), rally point, choose hero
  ability (`ChooseHeroSkillCommand`), revive hero (`ReviveHeroCommand`), cancel queue
  (`CancelQueueCommand`).
- **Economy:** wood (chop/carry/unload), gold from mine/refinery/sieve with slots, food from
  farm/pen/oasis and hunting (`hunt`), global storage with cap, upkeep and starvation at
  10%; construction with auto-assignment; **workshops requiring 1–2 workers** (1.5× with two);
  **repair with wood cost**, auto-repair, and auto-loot; **unit designer** with
  variable cost/time and **limited loot stock** (`LootStock`) consumed when queuing/equipping;
  cancellable queue with resource and stock refund.
- **Combat and support:** damage matrix, armor, stances, and formations, acquisition limited by
  fog (`VisibilityGrid`), 3-rank veterans for warriors; hero with XP, levels
  (thresholds 100/250/450/700), **hero ability choice**, and command auras, Rallying Cry,
  hero revival with cost and `DefeatOnHeroDeath`; temporary states (poison, burn, blindness,
  slow, armor break, damage buff, regeneration); support abilities: heal +
  vision pulse, area damage + state, blindness/burn, armor/poison, and heal + summon.
- **Missions:** `MissionRuntime` evaluates objectives `DestroyAll`, `ProtectBuilding`,
  `CollectResource`, `KillHero`, `SurviveTime`, `Escort`, `CaptureArea` (sequential via
  `Sequential`), fires triggers (`time`, `areaEntered`, `unitKilled`, `buildingDestroyed`,
  `objectiveState`) with actions (`spawnUnits`, `message`, `reward`, `addObjective`,
  `completeObjective`, `endMission`), grants rewards, and decides victory/defeat.
- **AI (`AiDirector`):** default scripted mode (income per second, training by
  composition, waves); easy/normal/hard difficulty profiles; **optional economic mode**
  (`EconomicMode`) with no magical income: trains workers, builds warehouses/farm/mine/
  barracks, assigns workers, and gathers. **Pending:** enable economy in missions by
  default, adaptive military AI (F4-51), and validation of all 3 factions (F4-53).

### 3.3 Presentation, HUD, and experience

- **Top-down 2D camera** (`CameraRig`): WASD/arrows/middle-button/minimap panning, cursor-anchored
  zoom, map bounds, startup centered on the base.
- **World:** `ViewSync` synchronizes terrain sprites by chunks, units, buildings, nodes
  (tree/gold/hunt), corpses, arrows, animated hunting fauna (`p_animal_*`), and debris; hides enemies and nodes not visible/explored
  by fog; flipping and procedural tilt/charge.
- **Fog:** world and minimap overlay; unknown/explored/visible states; enemy acquisition,
  clicking, and selection limited; temporary vision pulses.
- **HUD:** clean top bar (hero portrait, Help and Audio toggles, wind, pause/speed 1x/2x/4x, and resources/population/wave; campaign/options/wiki/language/log/debug screens no longer mix into it and are accessed via pause or keys), objectives with progress/rewards,
  clickable notifications with camera jump, minimap with nodes/units/buildings/pings/
  objective markers/idle points, clickable group bar, selection panel with
  stats/read-only equipment/Retrain button/retraining progress/cancellable queues, contextual command card (construction, orders,
  stances/formations, weapon, hero/support ability, train, research/craft, designer,
  hero ability choice, revive hero), tooltips, F1 help, F3 debug, pause,
  missions menu (`M`), pause menu (`Esc`), mission end.
- **Feedback:** world order markers, contextual cursor hints, minimap pings,
  health bars with Alt for everything visible, positioned notifications.
- **Trilingual:** `Loc` is a facade over `Alis.Extension.Language.Translator` with
  `strings-{en,es,fr}.json` tables (1181 identical keys, English default and fallback); buttons
  `EN`/`ES`/`FR`, key `L` (cycle English → Spanish → French), and variable `ALIS_RTS_LANG`; events
  store key + arguments and resolve when read; all data/mission texts and dialogues
  are in all three languages. `LocTests` requires matching keys, no gaps, and matching format
  placeholders.
- **Interface cloned from the original:** main menu with profile and sidebar of buttons; faction
  selector with three banners and custom medallions (Spartans/Egyptians/Persians) before the
  campaign/missions selector with list, illustration, scrollable story, and difficulty; loading screen
  with a cinematic over the live map (camera shots, subtitles, and EN/ES/FR voice) and campaign
  prologue; custom game with the nine documented maps, three unlockable special maps, and,
  in Debug, the testing grounds; options
  (video/audio/game/controls); load, credits, and multiplayer room; HUD with hero portrait,
  shortcuts, resource counters, circular minimap, selection/equipment/queue panel,
  group portraits, and 4×3 orders grid with custom icons; bottom designer; tactical pause,
  help, F12 log, results, and **Wiki/Encyclopedia** (7 chapters, 193 entries, F2, portraits,
  and full EN/ES/FR entries). Original procedural art (460 BMPs in `Assets/Sprites/UI/ui_*.bmp`, 244
  32×32 icons, 204 96×96 portraits, and 3 faction banners) and image rendering in `UiBatch`/`UiRenderer`. Details in
  `12-original-interface.md`.
- **Audio:** reusable `Alis.Core.Audio` module (`AudioMixer`, `AudioLibrary`, `AudioEngine`,
  `MusicDirector`) integrated with `GameAudio`/`AudioCatalog`: 10 original tracks with adaptive
  music (menu, campaign, load per faction, calm/tension/war, victory/defeat), 3
  ambiences per mission, 70 SFX (interface, selection, orders, economy, construction, combat,
  alerts), 83 formant voices (16 faction/hero and 67 custom selections), 123 cinematic narrations in EN/ES/FR, and sounds of
  visible activity (work, hammering,
  fire in damaged buildings). Audio tab with 5 volumes + 5 mutes + audio test,
  key `N`, and speaker button in the HUD. Details in `13-audio.md`.
- **Profile:** `ProfileStore` saves language, last mission, completed missions, best
  stars per mission (`MissionBestStars`, with compatibility for old profiles), video/game options,
  and mixer (`MasterVolume`, `MusicVolume`, `AmbienceVolume`, `SfxVolume`,
  `VoicesVolume`, `Muted`, and per-category mutes) in user JSON; updated when changing
  language/mission/options or winning.
- **Game physics (`Alis.Core.Physic`):** `Game/Sim/SimPhysics.cs` integrates the 4_Operation/Physic module into the deterministic simulation: `WorldPhysic` world without gravity, circular dynamic bodies with fixed rotation for units, merged static fixtures for terrain/water/rocks and per building/node, categories per owner and naval/walls/gates rules, raycasts for `IsLineWalkableFor`, AABB queries for acquisition and auras, and a soft separation sensor (0.03 tiles/unit/tick). Save/load rebuilds both worlds from cold state and preserves `SimHash`; details in `04-technical-architecture.md` §4.1.
- **Effects, particles, and shadows:** `Alis.Core.Graphic.Effects` adds deterministic particle simulation, soft shadows, and batched GL rendering; `ViewSync`/`ParticleEffects` use them for footsteps, trails, work, impacts, areas, smoke/embers, collapses, deaths, states, and abilities on top of the animated sheets. Details in `05-2d-rendering-and-assets.md` §7.1.
- **Animations:** the engine's `Sprite` supports UV regions (`SetSheetFrame`/`SetUvRect`) and the sample uses
  `AnimationLibrary`/`SpriteAnimationPlayer` + `ViewSync` to play **165 procedural sheets**:
  67 units 6×30 (6 clips × 5 canonical views; 8 directions with mirroring) with 48/56/64 px cells (`idle`, `walk`, `attack`, `work`, `death`,
  full `cast`), **16 equipment overlay sheets** `e_<id>_sheet.bmp` composited by `ViewSync` over the 14 humanoid military units according to loadout (weapons and shields animated per piece), **6 4×1 fauna sheets** `p_animal_<species>_sheet.bmp` (64×48) animated and oriented by `Facing`, 70 buildings 4×8 (2 clips × 4 2.5D facades) (`idle`/`active` with banners, torches, smoke, forge,
  crops, oasis, arrows…), scaffold, trees 48×56, gold 48×40, water and arrow in 4×1 sheets, and
  the `fx_world.bmp` atlas
  4×24 with hits, tools (`slash`, `thrust`, `chop`, `mine`, `hammer`, `hoe`, `bow`,
  `block`), impacts, dust, smoke, fire, states (`heal`, `poison`, `burn`, `stun`,
  `armor_break`, `aura`), bundles (`carry_*`), `stone`, `orb`, and `wreck`. `ViewSync` chooses the clip per simulation state,
  synchronizes effects with the impact frame, animates death/cast, attaches states/auras/smoke/fire
  to entities, and the HUD draws a pulsing selection and hit flash. Details in `14-animations.md`.

## 4. Tests and verification

- **561/561** sample xUnit tests on `net8.0` and `net10.0` (includes game physics with `Alis.Core.Physic` validated by `SimPhysicsTests`, network multiplayer with real WebSocket sessions and 4-player lockstep, particles/shadows, campaign dialogues,
  French glyphs, trilingual localization, data/mission validation, AOT-safe JSON,
  aura/stats/states, fog/entities, HUD without GL, selection, lobby, options, wiki, and
  `PersistentStorageTests`; 93 new cases on top of the historical breakdown of 199 and the art pass);
  the historical breakdown of 199 tests was:
  data (12), localization (8), pathfinding (10), formations (8), AI (1), determinism (3),
  designer (9), management (4), fog (5), hero abilities (3), support/states (5), hero revival
  (3), selection groups (4), triggers/missions (5), mission catalog (3), queue/
  feedback (3), profile (4), economy (15), combat (24), camera (10), UI (37), storage (3),
  upgrades (4), veterancy (2), economy/difficulty AI (2), orders (2), front-end catalog (2),
  sample audio (3), animations (5) — total 199. The `Alis.Core.Audio` module adds
  **693/693** tests (including 10 from `AudioEngineTests` and 2 from `BrowserPlayerLoopSemanticsTests`), `Alis.Test` covers `Sprite` UV/tint/contrast
  and **3 new cases for `GraphicManagerViewportTests`** (metrics, resizing, and
  fallback), `Alis.Core.Ecs.Test` is at **3191/3191**, and `Alis.Core.Graphic.Test` at
  **1583/2196** (613 skipped by platform) with `WorldEffectsTests` at **9/9**.
- **Art pass (3 new tests, total 322):** `ArtScaleTests` verifies the scale of all 67
  units, the exact footprint of the 70 buildings, the consistency of the 165 sheets, and prop
  sizes; real captures of `thermopylae`, `persia`, `egypt`, and demo on `net10.0`.
- **New technical pass tests (40):** `ScreenLayoutTests` (28: 16:9, 4:3/ultrawide, the 6 supported resolutions and irregular metrics,
  UI scale, letterbox, pointer roundtrip, and resolution parsing), `GraphicsOptionsTests`
  (6: presets, cycles, per-resource texture scale, and resolutions), `TextureQualityTests` (2:
  `Downscale` with alpha), `UiBatchTests.Transform`, 2 from `ParticlesAndShadowsTests` (shadow and water
  quality), and 1 for profiles (`custom`/`2560x1440`).
- **50 filtered engine tests** on `net8.0`: `KeyEventInfo`/`KeyModifiers`, `PointerState`,
  pointer refresh, modifiers, overlay, and sprite ordering/clipping.
- **Real captures:** `ALIS_RTS_SHOT` + `ALIS_RTS_DEMO` on `thermopylae`, `persia`, and `egypt`
  (English, Spanish, and French), plus captures of all screens with `ALIS_RTS_SCREEN=main|profile|campaign|
  loading|custom|options|load|credits|multiplayer|game|pause|designer` and of the Audio tab
  (`ALIS_RTS_OPTIONS_TAB=1`) in EN/ES/FR, reviewed without exceptions; with audio active, simultaneous
  music/ambience playback and process cleanup on exit were verified; initial `OpenGL error
  0x502` is a known warning in the macOS environment. `ALIS_RTS_NO_AUDIO=1` allows captures
  without audio.
- **AOT verification:** `dotnet publish -c Release -f net10.0 -r osx-arm64` with
  `RunAnalyzersDuringBuild=true` and `EnableAotAnalyzer=true` produces the native binary without
  ALIS/IL diagnostics; the `publish/Alis.Sample.Ancient.Wars.Sparta` binary launches and generates a
  real capture (`ALIS_RTS_DEMO=1`, `ALIS_RTS_SHOT`).
- Quick commands: see `README.md` in `src/` and `07-test-plan.md`.

## 5. Known limitations today

The exhaustive gap listing against the original is in
[`11-encyclopedia-and-gap.md`](11-encyclopedia-and-gap.md). Summary of what does **not** exist yet:

- **Long campaigns:** v1.0 includes 12 missions (4 per faction) on 12 unique custom maps and
  12 custom maps; the original documents 26 positions (9 Sparta, 8 Persia, 9 Egypt), of
  which 13 have an identified title, so the remaining positions are missing.
- **Game save/load** (`F5-01`): only an options/progress profile exists.
- **Complete screens:** they already exist and are navigable (main menu, profile, campaign/missions,
  loading, custom game, options, load, credits, network multiplayer, pause, help, F12,
  designer, and results); still missing are real game saving (F5-01), key remapping (F5-07), and
  content for the nine custom maps on custom maps (today they reuse custom templates)
  and the status of the three unlockable special maps already implemented.
- **Faithful faction catalog:** Oracle, Healer's Hut, Ritual Hall, Altar/Sanctuary,
  Egyptian storage, Acropolis→Palace upgrades, Pharaoh's House→Palace, and reassignment of supports/
  classes are already present; some documented buildings are still missing (Gymnasium, Forge, Arena, Port, Stables;
  Armory, Kilns, Stud, War House, Crossbow; Armory, Shed, Assault Camp,
  Siege Workshop, Shipyard, Obelisk) and some technologies (see doc 11).
- **Crewed machines and capture, mounts/animals, stationary weapons, walls/gates/
  wall towers, traps, ladders, and naval:** implemented (including connected walls with
  corners, lowering gates, and towers with garrison and volleys); variants and balance polishing
  remain per documentation.
- **Heroes:** max level 6 and 3-rank veterans are already implemented; more per-level
  abilities and documented details are missing; Inaros is a custom Egyptian hero not confirmed in the original.
- **Economy/logistics:** corrected farm/sieve slots, per-race storage, loot selling
  (half value, individual or batches of 5), and two-handed weapons implemented; the rest of the
  documented logistics is missing (transport/chariots if applicable, capture, etc.).
- **AI:** optional worker economic mode and easy/normal/hard profiles implemented;
  pending: enable economic mode by default in new missions and adaptive military AI.
- **Audio:** implemented (adaptive music, ambiences, 70 SFX, 206 synthetic voices, and mixer);
  missing: spoken narration dubbing, more music variants, and sounds specific to future
  systems (weather, siege/naval/mounts).
- **Animations:** implemented via procedural frame sheets for all units,
  buildings, tools, props, water, projectiles, and effects; missing: animations for crewed
  machines, mounts, and naval (they do not exist yet), shader tinting (F4-91), and animated portraits
  in dialogues. **Weather/propagated fire** remain pending.
- **Polish and release:** no saving, performance/optimizations F4-92/93/F5-04, texture
  management, packaging, accessibility/full remap, or editor/mods (F6-02…F6-04); network
  multiplayer (`F6-01`) is implemented and tested with `Alis.Extension.Network`.

### Closing update (same date)

Already implemented since the previous snapshot: slot/support/class fixes (F4-08/F4-33
and Step 0), per-race storage (F4-07), building upgrades and requirements (F4-09), loot selling and
two-handed weapons, 3-rank veterans and level 6 heroes, optional economic AI and difficulty
profiles (F4-52), Shift/F12 patrol/queue (F4-65). **Fixed mouse input on macOS:**
`locationInWindow` is read as `NSPoint`, movement/wheel is drained, and button/key edges are preserved;
in the HUD, overlays block right-click/minimap and help closes with click/Esc.
**AOT requirement built in (D-16):** reflection-free data/profile loading, resources via
`assets.pack`, active ALIS/AOT analyzers in the project, and verified native publishing.
**Cloned interface (F4-63):** all screens and the HUD follow the original visual language with
custom procedural art and full navigation. **Audio (F4-70…F4-72):** reusable engine in
`Alis.Core.Audio`, 289 original WAVs (166 base + 123 cinematic narrations), adaptive music,
ambiences, SFX, voices, persistent mix options, and subtitles/cinematic camera; AOT/native validation
repeated with audio active. **Animations (F4-81):** sprite UVs in the engine, 165 original sheets
(units, equipment, fauna, buildings, scaffold, props, water, arrows), and a
24-effect atlas, attached states/auras, and effects synchronized with attack/work; AOT validation and
in-motion captures.
Updated total: **98 tasks done · 3 pending post-1.0**, **561/561 sample tests**, and **1151/1151 for the network module**; see §0 and `15-v1-release.md`. What
remains pending is listed in `11` §4 and in the `06` backlog.

## 2026-12-26 — Debug validation mode with all features

- **`DebugValidation`** (`Game/Core/DebugValidation.cs`): 15 checks in `Debug` build
  covering data catalog, 25 mission templates, rosters for all 3 factions, rewards, and
  special maps/units, EN/ES/FR localization parity (1246 keys), encyclopedia (193
  entries), custom maps, testing grounds (72×56 with all buildings/units and
  full technology/equipment unlock), determinism (30 ticks with the same `SimHash`),
  JSON save roundtrip + 10 ticks, audio catalog (289 clips and 5 buses), shortcuts,
  graphics options, network protocol, and cinematics/dialogues. In `Release` it returns an empty
  list so as not to expose test content.
- **Modal `F4` panel / `DEBUG` button in the main menu** (`HudController.Debug.cs`): shows
  a summary, list of checks with technical tooltips, and quick actions to run checks,
  unlock content + resources, reveal the map, complete the campaign with 3 stars, start
  the testing grounds, resolve victory/defeat, open Options/Wiki/Custom
  Game/Load, toggle F3, cycle quality/FPS, and close. Blocks world mouse/keyboard input
  while open and replaces the underlying screen to avoid overlapping text/images.
- **Debug actions and utilities:** `RtsGame.DebugApplyFullContent`, `DebugRevealMap`,
  `DebugCompleteCampaignProgress`, `DebugStartTestingGrounds`, `DebugFinishBattle(bool)`, and
  `RunDebugValidation`; `SimWorld.RevealMapForTesting`/`ForceFinishForTesting` and
  `MissionRuntime.ForceFinishForTesting` under `#if DEBUG`. Variables
  `ALIS_RTS_DEBUG_PANEL=1` and `ALIS_RTS_DEBUG_VALIDATE=1` to open/run the panel on
  startup; real capture verified of the panel with 15/15 checks green.
- **Tests:** `test/Core/DebugValidationTests.cs` (4 cases) validates catalog/results in
  Debug and empty in Release, panel rendering and actions, scrim/main-button closing, and
  persistence of the full campaign; `DebugBuildTests`/`LocTests`/`TestingGroundsTests`
  remain green. **563/563 sample tests** in `Debug`/`Release` × `net8.0`/`net10.0`.

## 2026-12-26 — Advanced particle, shadow, and light customization

- **Options → Effects tab:** new sixth tab (`OptionsTab = 5`, also visible in
  gameplay) with **16 controls** applied live:
  - **Particles:** enable/disable, density (`0.25–2×`), size (`0.5–2×`), lifetime
    (`0.5–2×`), speed (`0.5–2×`), opacity (`0.2–1.5×`), active budget (`200–5000`,
    steps of 100), wind influence (`0–2×`), and footprints/trails.
  - **Shadows:** quality (low/medium/high), opacity (`0.2–2×`), softness (`0.25–2×`), size
    (`0.5–2×`), and sun direction X/Y (`-1..1`) that offsets the projected shadow.
  - **Lights:** enable/disable dynamics, intensity (`0.25–2.5×`), radius (`0.5–2×`),
    flicker (`0–2×`), and night darkness (`0–2×`).
- **Engine (`ParticleSystem`):** configurable global style (`Density`, `SizeScale`, `LifeScale`,
  `SpeedScale`, `OpacityScale`, `ActiveLimit`) with deterministic fractional emission, an active limit
  in addition to fixed capacity, and scaled alpha; `ParticleEffects.SetStyle` and `ViewSync` propagate
  profile values (including the wind multiplier) without clearing live particles.
- **Lights and weather:** `DrawDynamicLights` scales size/alpha/pulse with intensity, radius, flicker,
  and night; the night layer and darkness multiplier scale together.
- **Profiles:** the 16 options are serialized to JSON with backward compatibility, normalized
  to valid ranges, and quality presets (`low`/`medium`/`high`) configure them
  coherently; `ResetOptions` restores the original values.
- **Tests:** `EffectsOptionsTests` (3: adjustment/limit/persistence/reset, full rendering of the
  tab, particle/shadow style in `ViewSync`), expansion of `GraphicsOptionsTests`,
  `MultiProfileAndOptionsTests`, and `WorldEffectsTests` (style and budget of `ParticleSystem`);
  **568/568 sample tests** in `Debug`/`Release` × `net8.0`/`net10.0`, 10/10 in
  `WorldEffectsTests`, and `Alis.Core.Graphic` `netstandard2.0` build passing.
