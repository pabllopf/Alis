# 04 — Technical architecture

> Describes how the game is built **today** and how it must grow for phases 4–6. The
> cited files are under `src/Game/` with namespace
> `Alis.Sample.Ancient.Wars.Sparta.Game.*`.

<p align="center"><img src="screenshoots/11_gameplay_base.png" alt="2D render of the base and immediate HUD over the simulated world." width="760"><br><sub>2D render of the base and immediate HUD over the simulated world.</sub></p>


<p align="center"><img src="screenshoots/18_gameplay_event_log.png" alt="F12 event log in its right column without overlaps." width="760"><br><sub>F12 event log in its right column without overlaps.</sub></p>


## 1. Principles

1. **The simulation is pure C#.** `Game/Sim`, `Game/Ai` and `Game/Missions` do not use OpenGL or the ECS
   (only `System.Numerics`; the data layer uses ALIS JSON
   `Alis.Core.Aspect.Data.Json` through `AlisJson`/`JsonRead`, without `System.Text.Json` or reflection). It runs headless in microseconds per tick and is tested without a window.
2. **Deterministic fixed 30 Hz tick.** `SimWorld.Step()` advances 1/30 s. `RtsGame.OnUpdate` accumulates
   real time and runs 0..16 ticks per frame according to speed (1×/2×/4×), with pause.
   Single thread, stable iteration order (lists + ids), xorshift RNG with a fixed seed
   (`MissionSeed = 20261220`), no system `DateTime`/`Random` in the simulation. `SimHash`
   (FNV-1a over tick, RNG, players, units, buildings, nodes and corpses) allows comparing
   runs.
3. **Commands as data, events as output.** The player and AI generate `SimCommand` objects
   that are applied at the start of the tick; the simulation emits `SimEvent` that presentation and
   missions consume. The UI never mutates simulation state directly.
4. **A single scripted component.** `RtsGame` is the only component with logic in the scene. Units
   and buildings are `GameObject`s with `Transform` + `Sprite` ("dumb" views) created,
   moved and deleted by `ViewSync`. Reason: keyboard event dispatch and the ECS lifecycle
   traverse all entities with `Info` and all their components; with hundreds of
   units that is expensive and non-deterministic. Also, entities created at runtime do not
   receive automatic `Context` injection.
5. **Presentation decoupled by frame phases.** `OnUpdate` (input → simulation → events →
   HUD.Update) and `OnBeforeDraw` (outside `Scene.Update`, where the ECS allows immediate
   structural changes: synchronize views, camera and build the `UiBatch`). Then
   `GraphicManager.OnDraw` paints the scene and overlay.
6. **Validated data.** `GameDatabase.LoadDefault()` reads embedded resources; `Validate()` and
   `ValidateMission()` return lists of errors. Tests check the real data and that
   errors are detected.

## 2. Layers and folders

```text
Game/
├─ RtsGame.cs                # Director: IOnUpdate, IOnBeforeDraw, IOnPressKey/Hold/Release, IHasContext<Context>
├─ Core/SimHash.cs           # FNV-1a state hash
├─ Localization/
│  ├─ Loc.cs                # Facade over Alis.Extension.Language.Translator (strings-en/es/fr.json, EN by default)
│  ├─ LocalizedText.cs      # { en, es, fr } value or translatable key (LocalizedText.FromKey) for data and UI
├─ Data/
│  ├─ Definitions.cs         # POCOs: FactionDef, EquipmentDef, TechDef, BuildingDef, UnitDef, MissionDef…
│  └─ GameDatabase.cs        # Loads embedded JSON, indexes by id, Validate(), ValidateMission()
├─ Sim/
│  ├─ SimTypes.cs            # Enums (ResourceKind, Stance, Formation, UnitState, UnitOrder, AlertKind, ObjectiveState), Loadout, Rng, SimMath, SimConstants
│  ├─ SimEntities.cs         # Unit, Building, ResourceNode, Corpse, PlayerState, QueueItem
│  ├─ SimCommands.cs         # 16 comandos
│  ├─ SimEvents.cs           # 14 eventos
│  ├─ MapGrid.cs             # Terrain, occupancy (buildings + nodes), walkability, cell snapping, traversable line, footprint validation
│  ├─ SimWorld.cs            # State, initialization, Step(), resources, storages, damage calculation, armor, auras
│  ├─ SimWorld.Commands.cs   # ApplyCommands + handlers + SpawnUnit/SpawnBuilding + CompleteBuilding + FindSpotNear…
│  ├─ SimWorld.Movement.cs   # RequestMoveTo, ProcessPathQueue, MoveAlongPath (velocidades), Arrived, OnUnitArrived
│  ├─ SimPhysics.cs          # Adapter over Alis.Core.Physic: WorldPhysic, bodies/fixtures, filters, raycasts, AABB and separation sensor
│  ├─ SimWorld.Economy.cs    # UpdateEconomy (logging, construction, farm/mine, queues), Finish* , UpdateUpkeepAndStarvation
│  └─ SimWorld.Combat.cs     # UpdateCombat, Engage/UpdateEngagement, ExecuteAttack, GrantHeroXp, FindAutoTarget, KillUnit, DestroyBuilding, CleanupDead
├─ Ai/
│  ├─ Pathfinder.cs          # 8-dir A* (no corner cutting, octile), budgeted queue, start/goal snapping, counters
│  ├─ FormationLayouts.cs    # Line/column/free slots
│  └─ AiDirector.cs          # Income, training, waves
├─ Missions/
│  ├─ MissionRuntime.cs      # Objectives, rewards, Finish()
│  ├─ CampaignDialogue.cs    # Campaign dialogue trees over Alis.Extension.Language.Dialogue
│  ├─ CinematicCatalog.cs    # Data-driven catalog of prologues, 12 missions and skirmish (AOT-safe JSON)
│  └─ CinematicDirector.cs   # Playback of shots, subtitles, voices, advance/skip
├─ Audio/                    # AudioCatalog (289 own clips) + GameAudio (adaptive music, SFX, voices and narration)
└─ Presentation/
   ├─ CameraRig.cs           # Center/zoom, ScreenToSim/SimToScreen, ZoomAt, Clamp, Apply to the camera GameObject
   ├─ CinematicCamera.cs     # Semantic anchors, center/zoom interpolation, drift and shot shake
   ├─ ViewSync.cs            # Animated views: terrain, water, nodes, units, buildings, corpses, arrows, effects and attachments; enqueues shadows and particles
   ├─ ParticleEffects.cs     # Dust, smoke, spark, wood, leaf, blood, water and magic emitters on the Graphic module
   ├─ Animation/SpriteAnimation.cs # Sheet clips, player and fx_world atlas
   ├─ SelectionState.cs      # Selected units + selected building, Prune(), OwnUnits/OwnUnitIds
   ├─ HudFrame.cs            # Per-frame snapshot for the HUD
   └─ UiBatch/UiTheme/UiAssets/FrontEndCatalog y HudController.* # complete interface with original art (menus, profiles, options, save, multiplayer, HUD, chat, cinematics and diplomacy)
```

Allowed dependencies: `Presentation → Sim/Data/Core` (state reading, commands); `Sim → Data/Core`;
`RtsGame → everything`. The simulation **does not** know about `Presentation`, `RtsGame`, ECS or GL.

## 3. Per-frame execution flow

```text
RtsGame.OnUpdate (SceneManager.OnUpdate → Scene.Update):
  1. Lazy initialization (once): loads DB and mission, creates camera and ViewSync, StartMission().
  2. dt = clamp(TimeManager.DeltaTime, 1/60 … 0.1); smoothed FPS.
  3. UpdatePointer(): Context.Pointer (normalized) → logical pixels → _pointerSim with CameraRig.
  4. ProcessPressedKeys(): OnPressKey queue → HandleKey (Esc, pause, speed, stances, formations…).
  5. HandleCameraInput(): WASD/arrows (OnHoldKey), middle-button drag, wheel (anchored zoom),
     minimap drag.
  6. HandleMouse(): HUD click/drag (HudController regions) or world (box, single/double click),
     building placement, attack-move, contextual right-click → commands.
  7. StepSimulation(): accumulator += dt * Speed; while ≥ 1/30 → World.Step() (max. 16).
  8. DrainSimEvents(): Alert → notification/SFX; Attack → projectile or impact + SFX; casualties,
     construction, technology, wave, objectives and mission end → SFX and combat heat.
  9. PruneTransientState(): removes dead units from the selection, validates the building being placed.
 10. _hud.Update(world, dt): expires notifications, estimates income rates every 0.5 s.
 11. UpdateAudio(dt): AudioEngine.Update + MusicDirector.Update; combat heat,
     calm/tense/war band, music state per screen, per-mission ambience and world life
     (visible work/hammering/fire).
 12. UpdateDebug(): F3 text (every 0.2 s). Demo/auto-capture when environment variables are set.
 13. _heldNow.Clear().

RtsGame.OnBeforeDraw (SceneManager.OnBeforeDraw, outside Scene.Update):
  1. _views.Sync(_lastRealDt): creates/updates/deletes sheet-animated sprites (units with a
     canonical 8-direction view + mirror, deterministic 2.5D facade buildings, water, nodes),
     advances transient arrows/effects, attaches statuses/auras/smoke/fire, synchronizes hit/work
     effects with the impact frame, emits particles (footsteps, work, damage, statuses,
     weather/events) and enqueues shadows + particles in `Context.WorldEffects`.
  2. Camera.Apply(_cameraEntity): Transform and Camera.Resolution = viewport / zoom.
  3. _hud.Build(Context.Ui, frame): world overlays (pulsing selection ring, hit flash,
     bars, fog) + panels + modal overlays + tooltips; rebuilds clickable regions.

GraphicManager.OnDraw (4_Operation/Graphic):
  1. platform.PollEvents(); UpdatePointerState(); key dispatch (OnPress/OnHold/OnRelease) → RtsGame.
  2. RenderScene(): sprites sorted by Depth (SortSpritesByDepth) + colliders when Debug;
     `WorldEffectsRenderer` draws batched shadows between background sprites (`Depth < 0`) and
     foreground sprites (`Depth >= 0`), draws particles after all sprites and
     `GraphicManager` clears `Context.WorldEffects`.
  3. RenderUiOverlay(): UiRenderer draws solids + UiBatch text (and clears it).
  4. Frame capture if requested; SwapBuffers.
```

### 3.1 Web export (`browser-wasm`)

The web platform is a thin layer over the same ECS and the same simulation; the game contains no
browser branches except persistence and the title:

- **Build profile:** `src/Alis.Sample.Ancient.Wars.Sparta.csproj` detects
  `RuntimeIdentifier=browser-wasm` and replaces native AOT with Mono WebAssembly + Emscripten
  (`PublishAot=false`, `WasmBuildNative=true`, `EmccFlags` with ES3/WebGL2 —and
  `GL_ENABLE_GET_PROC_ADDRESS` only on .NET 10 because .NET 8's Emscripten 3.1.34 already includes it by
  default— and `EmccExtraLDFlags` with `-lGL -lopenal`, `WasmMainJSPath`/`WasmMainHTMLPath` in
  `src/web/`). The `NativeFileReference`s provide `native/alis_web.c` and the stubs `emscripten.c`,
  `libEGL.c` and `openal32.c` so the runtime's P/Invoke collector generates the tables;
  `.config/Config.props` prevents the .NET 8 web SDK from forcing `OutputType=Exe` on referenced
  libraries. The rest of the RIDs do not enter this block and keep their AOT and desktop backend.
- **Host:** `src/web/index.html` (canvas adapting to the browser viewport, loading screen and
  error overlay),
  `src/web/main.js` (loads `dotnet.js`, `withModuleConfig({ canvas })`,
  `runMain(getConfig().mainAssemblyName, queryArgs)` compatible with .NET 8/10 and focus) and
  `src/web/native/alis_web.c` (`EM_JS` for console, title, icon, fullscreen/pointer lock,
  `localStorage` and HTML5 events). The published bundle (`AppBundle/`) contains `index.html`,
  `main.js`, `_framework/`, `app.ico` and `app.bmp`; it is served over HTTP(s), never `file://`.
- **Loop:** `ContextHandler` checks `OperatingSystem.IsBrowser()` and calls
  `Emscripten.SetMainLoopArg` with an `[UnmanagedCallersOnly]` callback and a `GCHandle` to the handler.
  Each `requestAnimationFrame` runs one frame (`RunFrame`) unless the configured FPS limit
  (`GraphicSetting.TargetFrames`, 30/60/120) asks to skip that callback for arriving too early;
  when the game ends it cancels the loop and runs `OnStop`/`OnExit` once. There is no
  `Thread.Sleep` or blocking loop: the JavaScript/Mono runtime returns control to the browser
  between frames.
- **Input:** `WebAssemblyPlatform` registers callbacks via `[UnmanagedCallersOnly]` pointers
  (avoiding `Marshal.GetFunctionPointerForDelegate`, which fails in wasm) and keeps the current
  instance in `s_current`. `alis_web.c` registers Emscripten listeners on `#canvas`/window,
  converts the canvas CSS coordinates to the game's logical pixels, keeps the modifier
  flags (`getModifierFlags` → `IModifierKeySource`, exposed in `PointerState`), translates
  buttons and accumulates the wheel; latching `PollEvents` and `ConsumeMouseWheel` deliver a single delta
  per frame even if the ECS queries the platform several times. Focus, blur, resize, close and
  gamepads are connected through the same bridge.
- **Web resolution and input:** `#canvas` fills the whole viewport (`100vw×100vh`); on each
  `GetWindowMetrics`/resize, `alis_web.c` resizes the *backing store* to
  `innerWidth×innerHeight × min(devicePixelRatio, 2)`, sets the CSS to the window size and
  `WebAssemblyPlatform` publishes those logical/physical dimensions. Thus the GL framebuffer matches
  the real canvas on Retina screens (previously the 1280×720 buffer was drawn with a 2× viewport
  and looked enlarged/cropped), the front-end and gameplay layout is recalculated when the
  window changes and `to_logical_x/y` translates clicks without offsets; the resolution profile does not force
  a size larger than the browser.
- **WebGL2 render:** `GraphicManager.CreateNativePlatform()` returns `WebAssemblyPlatform` under
  `browserwasm`/`webassembly`/`browser`; `GraphicManager` uses the icon path served by the host
  in the browser. `Gl.WebGLMode` is enabled when creating the context and `Gl.ShaderSource` calls
  `AdaptShaderForWebGL` (moves `#version` to the first line, changes it to `#version 300 es` and
  injects `highp float/int` if missing); `Sprite` and `BoxCollider` emit GLSL ES 3.00 directly,
  and `Sprite.InitializeSharedResources` links the program before setting `glUniform1i` to avoid
  the first frame's `GL_INVALID_OPERATION` (0x502).
- **Audio:** `Player.CheckOs()` chooses `BrowserPlayer` in the browser. All players share
  a single OpenAL device/context (created under lock and activated with `alcMakeContextCurrent`),
  each voice owns its `source`/`buffer` and frees them in `Stop`; `Playing` queries
  `alGetSourcei(AL_SOURCE_STATE)`; `Pause`/`Resume` use `alSourcePause`/`alSourcePlay` and `PlayLoop`
  sets `AL_LOOPING`. Gain is applied with `alisSetSourceGain(uint, int)` (clamped to 0..100 in
  C) in `browserwasm`, because the interpreter was unable to correctly bind a P/Invoke to
  `alSourcef` with `float`; on desktop `alSourcef` and the immediate end-of-playback event that
  native tests expect are kept. The user's first gesture is required for the
  browser to allow the `AudioContext`.
- **Persistence:** `PersistentStorage` centralizes file access: on desktop it delegates to
  `System.IO.File`/`Directory` and in the browser it calls `alisStorageGet/Set/Remove/Keys`, which use
  `window.localStorage` with the `alis:` prefix and return `malloc`-allocated strings freed by
  `alisStorageFree`. `ProfileStore` uses `/alis/AncientWarsSparta/profile.json` as the default web path
  and both it and `SaveStore` and multiple profiles read/write through the
  abstraction. The rest of serialization uses ALIS JSON (`Alis.Core.Aspect.Data.Json` and the `AlisJson`
  tree/writer), without `System.Text.Json` or reflection so as not to break AOT on desktop.

## 4. Simulation systems (order inside `SimWorld.Step`)

| # | System | Where | What it does |
|---|---|---|---|
| 1 | Commands | `SimWorld.Commands.cs` | `ApplyCommands()` dispatches queued commands; validates ownership, costs, queue, population, equipment… |
| 2 | Pathfinding | `SimWorld.Movement.cs`, `Pathfinder.cs` | `Pathfinder.ProcessQueue(PathBudgetPerTick=24, …)`; creates `unit.Path` or marks `DirectMove`; if it fails, cancels the order. |
| 3 | Movement and physics | `SimWorld.Movement.cs`, `SimPhysics.cs` | `PrevPos = Pos`; sets each body's linear velocity in `WorldPhysic.Step(1/30)` to follow waypoints or the straight line; the solver resolves collisions with static bodies and the sensor applies soft separation; `OnUnitArrived` switches to Gathering/Building/Salvaging/Working or returns to Idle. |
| 4 | AI | `AiDirector.cs` | Income, training (every 2.5 s), wave timer; queues `MoveCommand` with attack-move. |
| 5 | Economy | `SimWorld.Economy.cs` | Chopping (0.8/s × multiplier, carry 10), unloading at dropoff, construction (progress/health), workers on farms/mines (+0.95/+0.55 per worker), unit/technology/crafting queues, looting (1.5 s) and auto-looting. |
| 6 | Combat | `SimWorld.Combat.cs` | Timers; acquisition; chase with stance/leash; attack (melee or ranged) with damage, events, XP; passive retaliation; death → corpse; destroyed building → free grid. |
| 7 | Cleanup | `SimWorld.Combat.cs` | Removes dead units, destroyed buildings, expired corpses and exhausted nodes. |
| 8 | Upkeep | `SimWorld.Economy.cs` | Food consumption per unit; starvation after 6 s (2 %/s down to 10 %). |
| 9 | Mission | `MissionRuntime.Tick` | Evaluates pending objectives, grants rewards, decides victory/defeat; at the end `Ended/Victory`. |

After the mission ends, `Step()` keeps applying commands and cleaning up, but does not advance systems.

### 4.1 Cinematics (`CinematicCatalog`, `CinematicDirector`, `CinematicCamera`)

- **Data:** `src/Assets/Data/cinematics.json` (AOT-safe with `Alis.Core.Aspect.Data.Json`) contains 3 campaign
  sequences, 12 mission sequences and 1 skirmish sequence; each shot declares `id`, `speaker`, `text`,
  `from`/`to`, `zoomFrom`/`zoomTo`, `duration`, `easing` and `effect`. Speaker/text keys
  live in the three `strings-{en,es,fr}.json` tables; voice clips are derived by convention
  (`Audio/Voice/Cinematics/cine_<id>_<lang>.wav`).
- **Playback:** `CinematicDirector` advances shots in real time, supports `Advance`/`Skip`,
  exposes localized speaker/text/clip and resets per mission; for the first episode of each
  campaign it prepends the campaign prologue. `RtsGame` drives it from `GameScreen.Loading`
  (also with `ALIS_RTS_SCREEN=loading`), plays narration with `GameAudio.PlayNarration`,
  repeats the voiceover if the language changes and calls `FocusCameraOnHome` when entering battle.
- **Camera:** `CinematicCamera.Evaluate/Apply` resolves semantic anchors against the real world
  (`player_hq`, `player_hero`, `player_army`, `enemy_hq`, `enemy_gate`, `enemy_wall`, `enemy_army`,
  `map_overview`, `tile:x:y`) and applies interpolation with easing curves, camera drift,
  per-effect shake and `CameraRig` limits. The loading HUD draws letterbox, vignette,
  procedural atmosphere, progressively revealed subtitles and `Next`/`Skip` buttons over the
  live map; `ViewSync`/camera stay synchronized even if the simulation is paused.
- **Tests:** `test/Missions/CinematicTests.cs` (catalog/resources in 3 languages, advancement and
  voice localization, camera anchors/interpolation, subtitle/fade helpers).

### 4.2 Physics and collisions (`Alis.Core.Physic`)

- **Module:** `Game/Sim/SimPhysics.cs` wraps `Alis.Core.Physic.Dynamics.WorldPhysic` (a 2D Box2D
  world without gravity) and is the only game physics layer; `Game/Sim/SpatialGrid.cs` and
  `ApplySeparation` were removed from the sample.
- **Units:** one dynamic body per living unit, a circle of radius 0.32 with density 1 and fixed
  rotation (`FixedRotation`, `IgnoreGravity`). `BeginMovement` synchronizes teleports/state, updates
  filters and zeroes velocity; `MoveAlongPath` sets the desired velocity and `Step` writes
  the resolved position back into `Unit.Pos`. Working/building units, immobile units,
  embarked units, crew members or dead units do not generate active bodies.
- **Statics:** one terrain body with rectangular fixtures merged by row for water,
  land and rock (plus an outer frame), one body per building (blocking, wall or gate according to
  `BuildingDef`) and one per living node. They are updated when building, destroying, upgrading, covering or exhausting
  nodes; traps do not block and buildings under construction block just like finished ones.
- **Category filtering:** players 0–7 (`Cat1`–`Cat8`), owner gates (`Cat9`–`Cat16`),
  water/land/rock/building/wall (`Cat17`–`Cat21`) and unit-unit sensor (`Cat22`). The
  categories and masks reproduce `MapGrid` rules: ships only on water, land units only on
  land, impassable walls except `CanCrossWalls`, gates permeable to owner/allies and
  blocking to enemies (open gates have no fixture and let everyone through), solid towers and
  nodes/buildings solid for everyone; units garrisoned in towers do not generate a body.
- **Soft separation:** each unit also carries a sensor fixture with `OnCollision` that returns
  `false` (no solver blocking) and applies a push velocity of up to 0.03 tiles per
  tick to each member of the pair, respecting deterministic id order. Thus units can
  pass through each other in corridors and gates as before, without jams, while statics remain
  solid.
- **Raycasts and queries:** `IsLineWalkableFor` casts a `WorldPhysic.RayCast` against statics
  with the owner/naval/walls filter; `SimPhysics.QueryUnits` uses `QueryAabb` on the broadphase
  for target acquisition and auras (only aura providers query, F4-92 optimization).
- **Save and determinism:** `CreateSaveState` and `FromSave` rebuild the physics world from
  scratch with the same body order (terrain, nodes, buildings, units), removing cached contacts
  and impulses; the roundtrip keeps `SimHash` exact and a 3000-tick replay is
  deterministic.
- **Animations:** `AnimationLibrary`/`SpriteAnimationPlayer` play 6×30 sheets per unit and **16 equipment overlay sheets**
  (`e_<id>_sheet.bmp`) that `ViewSync` composites over the 14 humanoid military units according to their loadout,
  plus buildings, props and `fx_world.bmp`.
- **Fauna simulation:** `AnimalSpecies` defines 6 native species and `SimWorld.Animals.cs` updates each tick their territorial wandering, fleeing/cornering, cell occupancy and physics; `hunt` nodes store `Species`, `Center`, `Home`, `MoveTarget`, `IdleTimer` and `Facing` in `NodeSave`/`SaveStore` and `SimHash`; `ViewSync` chooses `p_animal_<species>_sheet.bmp`, mirrors it according to `Facing` and adjusts shadow/height. `UpdateHunting` chases and skins moving animals.
- **Performance:** the budget of 500 units + 200 buildings stays ≤ 4 ms/tick (measured ~2.7 ms
  in Debug in the `PerformanceBudgetTests` suite).
- **Projectiles:** damage is **instantaneous** on the attack tick; the visual projectile of ranged
  weapons flies only in presentation (0.08–0.45 s).

## 5. Commands and events

### 5.1 Current commands (`SimCommands.cs`)

`MoveCommand` (destination, `AttackMove`, `Formation`), `AttackCommand` (targetId), `StopCommand`,
`GatherCommand` (nodeId), `BuildCommand` (buildingId), `SalvageCommand` (corpseId),
`AssignWorkerCommand` (buildingId), `PlaceBuildingCommand` (defId, col, row), `TrainUnitCommand`
(buildingId, unitDefId), `ResearchCommand` (buildingId, techId), `CraftCommand` (buildingId,
equipmentId), `RetrainUnitCommand` (buildingId, unitIds, unitDefId, loadout), `StanceCommand`, `FormationCommand`,
`HeroAbilityCommand` (unitId), `RallyCommand` (buildingId, destination). All carry `PlayerId`.

`RetrainUnitCommand` replaces the old `EquipCommand`: it validates that the building belongs to the
player, is complete and trains the class; charges resources and loot stock for each unit
(`UnitDesigner.PlanRetrain`) atomically; switches units to `UnitState.Retraining` with a
timer, blocks them from orders/combat and keeps them attackable; on completion
`UpdateRetraining` applies the loadout. Retraining fields are saved, hashed (`SimHash`)
and travel over the network.

Invalid commands from the human player generate `AlertEvent` (insufficient resource, queue full,
no bow, population, hero/building cap…).

### 5.2 Planned commands (Phase 4+)

| Command | Use |
|---|---|
| `RepairCommand` | Worker repairs a damaged building/machine. |
| `ToggleAutoRepairCommand` / `ToggleAutoLootCommand` | Worker automations (auto-looting already exists as a player preference in `PlayerState.AutoSalvage`). |
| `HuntCommand` | Workers hunt a hunting node. |
| `CrewCommand` | Assign operators to a siege machine or ship; distant workers walk to it (`UnitOrder.Crew`) and join on arrival. |
| `MountCommand` / `DismountCommand` | Warrior mounts/dismounts an animal. |
| `EmbarkCommand` / `DisembarkCommand` / `DismountCommand` / `MountCommand` | Embark on ships/towers/ladders/chariots, disembark, mount and naval boarding. |
| `ChooseHeroSkillCommand` / `ReviveHeroCommand` | Hero abilities on leveling up and revival. |
| `SetRallyPointCommand` is already `RallyCommand`; `PatrolCommand` | Patrol between two points. |
| `QueueOrderCommand` (or `Shift` in `MoveCommand`) | Shift order queue. |
| `UseAbilityCommand` | Support unit abilities (heal, blind, tent, panther…). |

### 5.3 Current events (`SimEvents.cs`)

`UnitSpawnedEvent`, `UnitDiedEvent`, `BuildingPlacedEvent`, `BuildingCompletedEvent`,
`BuildingDestroyedEvent`, `AttackEvent` (attacker, owner, origin/destination, `Ranged`, damage, `Killed`,
building/hero target, `DamageType`), `CorpseSpawnedEvent`, `CorpseRemovedEvent`,
`EquipmentUnlockedEvent`, `TechResearchedEvent`, `AlertEvent` (key + arguments; `Text` is
resolved in the active language, severity, optional position), `WaveEvent`, `ObjectiveEvent`,
`MissionEndedEvent` (translatable reason key).

Planned: `ProjectileImpactEvent`/`AreaDamageEvent`, `StatusAppliedEvent` (poison, blindness,
burn, healing), `ShipBoardedEvent`, `CaptureEvent` (machines/animals/ships),
`HeroLevelUpEvent`/`SkillChosenEvent`, `TriggerFiredEvent`, `DialogueEvent` (text and portrait).

## 6. Data

- **`Assets/Data/gamedata.json`** → `GameDatabase`. `GameDataJson` + `JsonRead` parse it with
  a typed tree over `Alis.Core.Aspect.Data.Json.JsonNativeAot` (`Game/Core/AlisJson.cs`:
  case-insensitive properties, comments and trailing commas tolerated) and build the
  POCOs; `System.Text.Json` and reflective `JsonSerializer` are never used. Validation and in-memory indexes;
  see full schema in `09-data-guide.md`.
- **`Assets/Data/mission_*.json`** → `MissionDef` with the same AOT-safe parser.
  `ValidateMission()` covers map (dimensions, rows, characters), nodes, players,
  starting buildings/units, objectives (with trilingual text or key), triggers and the `ai` block.
- **`Assets/Data/cinematics.json`** → `CinematicCatalog`: `campaigns`/`missions` /
  `skirmish` sequences with shots (`id`, `speaker`, `text`, anchors, zoom, duration, easing and effect). The
  texts are resolved with `Loc`; voice clips live in `Assets/Audio/Voice/Cinematics/`.
- **`Assets/Data/strings-en.json`**, **`strings-es.json`** and **`strings-fr.json`** → flat tables
  of 1181 identical keys loaded by `Loc` via `JsonTranslationProvider` (AOT-safe with
  `JsonNativeAot` from `Alis.Core.Aspect.Data.Json`) inside `Alis.Extension.Language.Translator`. Data and mission texts are
  `LocalizedText` (`{ "en": …, "es": …, "fr": … }`); code, mission, map,
  skirmish and dialogue texts use `LocalizedText.FromKey(key)`. All three languages are validated in
  `GameDatabase`/`LocTests`.
- **Debug/Release map catalog:** `FrontEndCatalog.DebugMaps` and the extra entry in
  `MissionCatalog.CustomTemplates` (`testing_grounds`, `mission_testing_grounds.json`) are only compiled in
  `DEBUG`; Custom Game shows them with `[DEBUG]` and `SkirmishBuilder` places
  all buildings/units of the chosen faction with test resources. In `Release` the
  catalog keeps 12 public custom maps and `HasTemplate("testing_grounds")` is false.
- **`Assets/Data/campaign_dialogues.json`** → dialogue stories (`lacedaemonian`, `persian`,
  `egyptian`, `skirmish`) with nodes, speaker, text, options and `next` (another node or `end`). The
  reusable module `Alis.Extension.Language.Dialogue` provides `DialogManager.SetTextResolver`,
  `CurrentText`, `GetAvailableOptionTexts`, `DialogOption.NextDialogId` and `Reset`; the sample
  uses it in `Game/Missions/CampaignDialogue.cs` and on the loading screen.
- **Assets and data** → `assets.pack` generated by the `.csproj` target and embedded by the
  resource generator; `AssetRegistry` resolves names (`gamedata.json`, missions, strings,
  icons…) from the pack. JSON files are excluded from `None` to avoid duplicating them as resources.
- **Large map rendering:** `ViewSync.SetCameraView(CameraRig)` limits graphic work to the
  simulation viewport; `SyncTerrain` and `SyncWater` create/recycle visible chunks and coast
  overlays, off-camera entities do not update animations/effects and
  `TextureUploader.ReleaseSpriteTexture` returns distant chunk textures to the GPU. Logical
  state (units, buildings, nodes, AI, physics, orders, saves and `SimHash`) never depends on
  graphic streaming. `Sprite.Visible` and stable O(n log n) sorting in `GraphicManager`
  reduce the cost of active sprites; the HUD caches minimap segments.
- **User profile** (`ProfileStore`): read/write with ALIS JSON
  (`Alis.Core.Aspect.Data.Json` + `AlisJson`; indented JSON format, stable property
  names, normalization on load).
- **Physics:** the reusable `Alis.Core.Physic` module (`4_Operation/Physic/src`) provides the
  2D Box2D engine (bodies, fixtures, dynamic tree, contacts, joints, controllers, AABB queries and
  raycasts, 4681/4681 tests). The sample uses it via `Game/Sim/SimPhysics.cs`; in Debug
  `Alis.Core.Physic.csproj` is referenced and in Release/AOT the `4_Operation` sources already enter via
  `Config.props` in `Alis`, so the conditional reference avoids `CS0433` from duplicate
  types.
- **Audio:** the reusable `Alis.Core.Audio` module (`4_Operation/Audio/src`) adds
  `AudioMixer` (master/music/ambience/effects/voices buses), `AudioClip`/`AudioLibrary`,
  `AudioEngine` (injectable `IPlayer` pool, cooldowns, limits/priority, positional attenuation,
  handles and loop refresh) and `MusicDirector` (overlapping transitions with retry). The sample
  wraps them in `Game/Audio/AudioCatalog.cs` (289 own clips) and `GameAudio.cs`, updated
  every frame from `RtsGame.UpdateAudio` (adaptive music by combat heat, ambience per
  mission, SFX/voices/events and persistent options). No reflection; see `13-audio.md`.

### 6.1 AOT compatibility (mandatory requirement)

The game must be compatible with **Ahead-of-Time** compilation (`PublishAot`, `SelfContained`,
`IlcDisableReflection`). Rules for any future change:

1. **No reflective serialization or `System.Text.Json`.** Forbidden: `using System.Text.Json`,
   `JsonSerializer`, `Newtonsoft.Json`, `BinaryFormatter`, `XmlSerializer` or serializers that
   resolve metadata via reflection. JSON is read with ALIS JSON
   (`Alis.Core.Aspect.Data.Json.JsonNativeAot`) and written with the sample's AOT-safe writer
   (`Game/Core/AlisJson.cs`), with helpers in `Game/Core/JsonRead.cs` and `Game/Data/GameDataJson.cs`.
2. **No dynamic reflection.** Do not use `Type.GetType`, `Assembly.Load/GetManifestResource*`,
   `Activator.CreateInstance`, `MakeGenericType`, `MethodInfo.Invoke`, `dynamic`,
   `Expression.Compile` or `RuntimeHelpers` unsupported by AOT. Resources are read from
   `assets.pack` with `AssetRegistry` (the generator produces the static loader).
3. **Analyzers active and at zero.** The game's `.csproj` sets
   `RunAnalyzersDuringBuild=true` and `EnableAotAnalyzer=true`; ALIS diagnostics (`ALIS001`–
   `ALIS010`; e.g. `ALIS007` for reflective serializers) and .NET `IL` warnings/errors
   are build errors.
4. **Verified native publishing.** Reference command (macOS Apple Silicon):
   `dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64`
   and launching the binary `publish/Alis.Sample.Ancient.Wars.Sparta` with an `ALIS_RTS_SHOT` capture.
5. **Engine:** engine paths used by the game also respect AOT (no `MakeGenericType`/
   `Activator` in component registration; `Enum.GetValues<TEnum>()` on modern platforms;
   `unsafe` blocks allowed in the aggregate project for generated COM interop from
   `WindowsPlayer`).

## 7. Presentation and bridge to the engine

- **Scene:** `Program.cs` creates the `VideoGame` with initial resolution 1280×720, background `(10,14,20)`,
  no gravity or debug physics, and a "Battle" scene with a single "RtsGame" `GameObject` that
  carries the `RtsGame` component. `RtsGame.ApplyResolutionFromProfile` applies the saved mode:
  fullscreen by default (`PlayerProfile.Windowed=false`) with
  `GraphicManager.SetFullscreen(true)` or a resizable window with the profile resolution;
  on macOS exiting fullscreen waits for AppKit to finish the transition before
  restoring the window size.
- **Camera:** `CameraRig` keeps `CenterX/CenterY` in simulation coordinates and `Zoom`. In
  `Apply()` it writes the camera's `Transform` (inverted Y: `MapHeight − CenterY`) and
  `Camera.Resolution = (ViewportWidth/Zoom, ViewportHeight/Zoom)`. `32 × zoom` logical px per tile.
- **Sprite scale:** `ViewSync.SpriteScale = 1.0`; 32 px art occupies one tile. The engine
  places sprites with `ndcOffset = 2·(pos − camPos)/(res/ppm)` and `ndcScale = (size/ppm·scale)/(res/ppm)`
  (see `05-2d-rendering-and-assets.md`).
- **HUD and screens:** `HudController.Build(ui, frame)` writes to `Context.Ui` (`UiBatch`:
  `Rect`, `Panel`, `Outline`, `Line`, `Text`, `BackgroundImage`, `Image`) and rebuilds
  `_regions` (rect + callback + tooltip). `HudController` is split into partials
  (`FrontEnd`, `Skin`, `Overlays`) with `UiTheme`/`UiAssets`/`FrontEndCatalog`. It adds multiple
  profile windows (`ProfileStore` with a file per identity), named saving
  (`GameScreen.SaveGame`), five-tab options, networked multiplayer (`LocalLobby`, `NetworkProtocol` and
  `NetworkMultiplayerSession` over `Alis.Extension.Network`), chat and
  diplomacy (`TransferCommand`), text input `TextInputBuffer`, minimap with trapezoid and
  ring buttons, wind, worker pips, yellow pixel-art experience stars over units (`UiTheme.DrawStarRow`)
  and rally banner. `UiRenderer` draws
  backgrounds, solids/lines, portraits/icons and text (with texture cache) and clears the batch.
  `RtsGame.Screen` decides between front-end screens and gameplay; `ALIS_RTS_SCREEN` allows capturing
  each screen (see `12-original-interface.md`).
- **Keyboard events:** `IOnPressKey`/`IOnHoldKey`/`IOnReleaseKey` in `RtsGame`. Pressed keys
  are queued and processed on the next `OnUpdate`; held keys are used for panning.
  **Limitation:** `KeyEventInfo` does not include modifiers (Shift/Ctrl/Alt); for additive selection,
  groups and Alt-health bars the engine will have to be extended (`KeyEventInfo.Modifiers` or querying the platform).

## 8. Performance

Target budgets:

| Metric | Target | Notes |
|---|---|---|
| Simulation | ≤ 4 ms/tick at 500 units + 200 buildings | Measure with a headless scenario; per-system profiling. |
| Pathfinding | ≤ 1 ms/tick average | Budget 24 requests/tick; A* up to 3000 expansions; straight-line cache. |
| Render | 30/60/120 selectable FPS (up to 300 units and low zoom) | Precise limiter with `Stopwatch` and hybrid wait; shared GL state in contiguous sprite passes, sprite textures shared per resource and UI batched (solids/text/images). |
| Memory | No per-tick allocations in the hot loop | Avoid LINQ/`new` in `UpdateCombat/Movement/Economy` (today there are temporary `List`s in some handlers and `GetAuraMultiplier` scans all units per attack). |

Optimizations applied in the render and presentation loop: `Gl.GetCommand` resolves each
OpenGL pointer once per resolver generation (previously every call did `dlsym` and created
a new delegate); `TextureUploader.GetOrCreateSpriteTexture` shares sprite textures per
resource (unit/water sheets are no longer uploaded once per view); `Sprite.BeginRenderPass`/
`EndRenderPass` reuse program, VAO, blending and texture binding in contiguous passes;
`UiRenderer` caches sampler locations and `BitmapFont` uses a direct ASCII table;
`AnimationLibrary` caches sheet names and clips to avoid allocating per entity and frame; and
`ViewSync.RefreshSpriteTextures` frees the shared cache when texture quality changes.
`ContextHandler` reads `GraphicSetting.TargetFrames` every frame and waits with `Stopwatch` +
short sleep + fine spin (`ResolveTargetFrameDuration`/`WaitForFrameDeadline`) to sustain 30, 60
or 120 FPS; on macOS it disables context vsync (`ISwapIntervalPlatform`) so the game's limit
controls the pace, and on the web it skips surplus rAF callbacks. Known remaining points
are `GetAuraMultiplier` (already cached per tick in F4-92), list creation in some command
handlers and terrain chunks as up to 35 sprites per map (a `Tilemap`/instancing would be more
efficient).

## 9. Save and load (Phase 5)

Does not exist yet. Proposed design:

- `SaveGame` (versioned JSON) with: `version`, `missionId`, `seed`, `rngState`, `tick`, `time`,
  each `PlayerState` (resources, totals, technologies, equipment, mods), list of `Unit`
  (definition, owner, pos, hp, loadout, order, state, carry, xp/level, buffs, relevant timers),
  `Building` (def, owner, col/row, hp, complete, progress, queue, workers, rally, gold node),
  nodes (amount, covered), corpses, objectives (state, progress), fired triggers, AI
  (timers, composition index, wave), and optional selection/placement state.
- Loading = rebuilding `SimWorld` without running the generic `Initialize`: a new constructor/factory
  `SimWorld.FromSave(database, mission, save)` that fills everything and rebuilds `MapGrid`/pathfinder.
- Views are regenerated from scratch with `ViewSync.Bind`.
- Roundtrip test: save at tick N, reload and compare `SimHash` and the evolution of
  M additional ticks against the original game.
- Profile/options persistence: JSON in the user data directory (campaign progress,
  volume, quality, keys).

## 10. AI and pathfinding (design and extension)

- **Pathfinder:** grid A* with cost 1 / √2, no corner cutting, octile heuristic,
  snapping of start and goal to the nearest walkable cell, per-tick budget and
  `Cancel(entityId)`. For large groups (≥ 30 units) and waves a **flow field** toward
  the common destination is planned; for ships, a second navigation layer (only water cells) and
  `MapGrid` with cost per terrain type.
- **Formations:** `FormationLayouts.ComputeSlots(units, destination, formation)`; applied in
  `HandleMove` and used when resuming after an attack-move. In Phase 4: orientation according to the direction
  of advance (already done), configurable width and archers formation behind infantry.
- **Mission AI:** see `03-game-design.md` §10. Future AI must make decisions using only
  commands (never mutating state), which guarantees that an AI-controlled player is
  indistinguishable from a human one in the simulation. Economic AI assigns the nearest free
  workers (up to 20 tiles) to its unmanned machines and avoids re-sending orders to operators
  already walking toward it.
- **Fortifications:** campaign missions and skirmish enemy bases add a ring of
  stone wall, gate and two traps (`SkirmishBuilder.FortifyBase` and the generators
  `generate_campaigns.py`/`generate_assets.py`); `Pathfinder` and `SimPhysics` apply the
  owner/alliance wall/gate rules. Ladders and siege towers cross walls (`CanCrossWalls`)
  and ladders carry up to two passengers in addition to their operator.
- **Triggers:** extended mission system (`TriggerDef`: conditions `time`, `areaEntered`,
  `unitKilled`, `buildingDestroyed`, `objectiveState`; actions `spawnWave`, `message`, `reward`,
  `addObjective`, `completeObjective`, `endMission`). Deterministic evaluation once per tick.

## 11. Engine extensions needed or recommended

| Game need | Engine state | Proposal |
|---|---|---|
| Mouse (position, buttons, wheel) | ✅ `PointerState` in `Context.Pointer` | — |
| UI overlay and text | ✅ `UiBatch`/`UiRenderer`/`BitmapFont` | — |
| Depth sorting | ✅ `Sprite.Depth` + `SortSpritesByDepth` | — |
| Frame capture | ✅ `CaptureFramePath`/`WriteBmp` | — |
| Keyboard modifiers (Shift/Ctrl/Alt) | ⬜ | Add modifiers to `KeyEventInfo` and platform polling. |
| Digit and keypad shortcuts | 🟡 (`allKeys` extended to D0–D9, F1–F4, arrows, Tab, +/−) | Verify digit mapping on macOS/Windows/Linux. |
| Texture subrects / atlas / `Tint` | ✅ per-frame UV (`Sprite.SetUvRect`/`SetSheetFrame`, shader `uvOffset`/`uvScale`) and per-shader multiplicative tint (`Sprite.Tint`/`TintR,G,B,A`, uniform `tint`) | — |
| Efficient frame animations | ✅ UV sheets with `AnimationLibrary`/`SpriteAnimationPlayer` and `ViewSync` (165 procedural sheets) | No texture reload per frame (the atlas is uploaded once); the engine `Animator` remains available for other uses. |
| `Tilemap` / faster terrain rendering | ⬜ (up to 35 chunk sprites per map) | Optional if 300+ units or 96×96 maps require it. |
| 2D particles/decals | ✅ `Alis.Core.Graphic.Effects`: `ParticleSystem`, `WorldEffectsBatch`, `WorldEffectsRenderer` (procedural shapes, soft shadows and GL batches) | — |
| Audio | ✅ `Alis.Core.Audio`: `AudioMixer`, `AudioLibrary`, `AudioEngine`, `MusicDirector`; 693 tests | `IPlayer` per process as the current backend (pool of up to 28 voices in the sample) |
| Fog of war | ✅ `VisibilityGrid` in simulation + fog overlay in `HudController` (no engine changes) | — |
| Adaptive resolution, fullscreen and resizable window | ✅ `GraphicManager` exposes `WindowWidth/Height`, `FramebufferWidth/Height`, `ViewportChangeSerial`, `ResizeWindow`, `SetFullscreen`/`IsFullscreen` and implements optional `IWindowModePlatform` on macOS (`toggleFullScreen:`), Windows (`WS_POPUP` style over the monitor), Linux X11 (EWMH `_NET_WM_STATE_FULLSCREEN`) and web (`requestFullscreen`); `MacWindow.SetSize`/`RefreshSize` read `setContentSize:` and the view `frame`; `UiBatch.Transform(scale, offsetX, offsetY)` | The sample adds `ScreenLayout`/`ScreenLayoutCalculator` (1280×720 canvas with letterbox in the front-end and logical viewport with UI scale in gameplay), `CameraRig.SetViewportSize` and pointer-to-logical-coordinate conversion; it starts fullscreen unless `PlayerProfile.Windowed=true` (Options → Video → Screen Mode). |
| Graphic options applied to rendering | ✅ global contrast in shaders (`Sprite.GlobalContrast`, `WorldEffectsRenderer.GlobalContrast`); `TextureUploader.ResourceScaleProvider` + `Downscale` to calibrate textures by resource name; `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures` reload textures when quality changes | The sample connects shadow quality, water reflections/refraction, dynamic lights, trails and particles in `ViewSync`/`HudController`; presets and UI live in `GraphicsOptions`/`HudController.FrontEnd.cs`. |
| `StartupHook` of `Alis.Core.Graphic.Test` | 🟡 the suite requires an empty `--settings` on macOS (the inherited `StartupHook` fails with the default runsettings) | Run with `dotnet test 4_Operation/Graphic/test/Alis.Core.Graphic.Test.csproj -f net8.0 --settings /tmp/empty.runsettings`; revisit the hook in another task. |

## 12. Code and testing conventions

- C# 13, `Nullable disable`, block namespaces, XML comments on public members,
  file name = main type. GPLv3 license in the header.
- Documentation of relevant types and methods; mechanics comments live in this
  `docs/` and in `README.md`.
- xUnit tests in the sibling project `test/` (not inside `src/`): `Should<Result>When<Condition>`,
  no `Thread.Sleep`/`DateTime.Now`, `[Theory]`/`[InlineData]` for boundaries, one behavior per
  test. Simulation tests use `TestWorld.FlatMission()`, `TestWorld.Create()`,
  `TestWorld.AddUnit()`, `TestWorld.Run()`/`RunUntil()` and `TestWorld.Database()`.
- Each new command/system must bring at least: a unit test of the system, a headless integration
  test when it crosses several systems and, if it touches data, validation in
  `GameDataTests`.
