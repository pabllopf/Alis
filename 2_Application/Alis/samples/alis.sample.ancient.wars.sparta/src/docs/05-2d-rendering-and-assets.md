# 05 — 2D rendering and assets

The game is **orthographic top-down 2D on a tile grid**. Everything visible are sprites
(`Transform + Sprite` from the Alis ECS) plus the immediate overlay `UiBatch`. There are no models, height
or 3D lighting.

<p align="center"><img src="screenshoots/05_custom_game_preview.png" alt="Tactical preview of the map with terrain, resources and bases." width="760"><br><sub>Tactical preview of the map with terrain, resources and bases.</sub></p>


<p align="center"><img src="screenshoots/15_gameplay_hero_battle.png" alt="Hero and troops in combat with procedural animations." width="760"><br><sub>Hero and troops in combat with procedural animations.</sub></p>


## 1. Coordinate system and camera

| Concept | Value |
|---|---|
| Simulation unit | 1 tile = 1 world unit. Origin top-left, **Y downward** (like the grid). |
| Engine world | X same; **Y inverted**: `engineY = MapHeight − simY`. |
| Art | 32 px per terrain tile. Units 48×48 px (feet at half a tile; elephants 64×64, battering rams 64×48, chariots 72×56, heavy ships 56×48); buildings 32/64/96/128 px according to footprint. Base scale 1.0 and 1.18× for horses/camels/steeds (`ViewSync.UnitBaseVisualScale`). |
| Camera | Center `(CenterX, CenterY)` in simulation coordinates and `Zoom ∈ [0.6 … 2.6]` (default 1.25; the mission starts at 1.6 over the Acropolis). |
| Pixels per tile | `32 × Zoom` logical. At zoom 1 art is shown 1:1; at 2 it is shown double. |
| Visible view | `ViewportWidth / (32·Zoom)` × `ViewportHeight / (32·Zoom)` tiles. At 1280×720 and zoom 1.25 → 32 × 18 tiles. |
| `Camera.Resolution` | `(ViewportWidth / Zoom, ViewportHeight / Zoom)`; the engine draws `32 px` of art as `32·Zoom` logical px. |
| Anchored zoom | `ZoomAt(sx, sy, delta)`: the simulation point under the cursor does not move. |
| Bounds | If the view is smaller than the map, the center is clamped to `[halfW, MapW−halfW]`; if larger, it is centered. |
| Panning | WASD/arrows (15/Zoom tiles/s), middle-button drag (pointer delta / pixels per tile), minimap click/drag. |

Conversions (`CameraRig`): `ScreenToSim(sx, sy) = center + (sx − vw/2, sy − vh/2) / (32·Zoom)`;
`SimToScreen` is the inverse.

## 2. Layers and draw order

The engine sorts sprites by ascending `Sprite.Depth` with a stable order (lower depth is drawn
first). Current convention:

| Layer | `Depth` | Examples |
|---|---|---|
| Terrain | `-100000 + index` | 748 chunks of 8×8 tiles (256×256 px) |
| Corpses | `int(y·100) − 3` | `p_corpse.bmp` |
| Rubble | `int(y·100) − 4` | `p_rubble.bmp` |
| Nodes and props | `int((row+0.98)·100)` | `p_tree.bmp`, `p_gold.bmp` |
| Units | `int(simY·100)` | `u_*.bmp` sprites |
| Buildings | `int((row + height)·100) − 1` | construction sprite or `b_<id>.bmp` |
| Projectiles | `60000` | `p_arrow.bmp` |
| UI overlay (bars, selection, box, ghost, HUD, tooltips) | on top of everything | `UiBatch` after the scene |

Y-sort rule: a unit lower down (larger `simY`) is drawn after (on top of) one that
is higher up; buildings use their bottom edge so that a unit on their near side covers it and one on the far side stays behind it. The overlay draws health/construction bars and selection rings,
so there is no need to duplicate sprites for feedback.

## 3. Map, terrain and props

- **Map format:** `MissionDef.Map` = `width`, `height`, `tileSize` (32), `chunkSize` (8) and
  `tiles` (one string per row). Symbols: `.` grass, `,` dirt/sand (path), `f` forest
  floor, `#` rock (blocks), `~` water (blocks except ships in Phase 4). Each map has its own
  `mapId` and size (40×32, 48×32, 48×40, 56×40 or 72×56 for the Debug-only testing grounds; the
  initial mission is 56×40).
- **Chunks and decoration per map:** `docs/scripts/macos/map_layouts.py` defines the **25 unique layouts**
  (12 campaign + 9 custom + 3 special + 1 Debug-only testing grounds) and the deterministic nodes;
  `generate_assets.py` (`mountain_pass`, `persian_heartlands`, `nile_valley`) and
  `generate_campaigns.py` (the other 21 missions/templates + the Debug testing one) write the JSON.
  `docs/scripts/macos/generate_terrain_assets.py` walks the missions and
  generates `chunk_{mapId}_r{row}_c{col}.bmp` (**748 chunks**; 20–35 per map and 63 for the testing
  grounds): paints each tile with continuous 2 px noise and a soft palette (grass, dirt/sand,
  forest and rock), adds autotiles by 8-neighbor mask with rounded corners and dithered borders
  between floors, wet beach and shores with foam/shallow water (preserving deep-sea swell),
  cliffs with strata, cast shadow and boulders, and places **12 themed procedural decorations** per map
  (columns, shields, faction banners, braziers, mosaics, obelisks, palm trees, altars,
  amphorae, weapons, bones, wrecks, reeds, shells or flowers) avoiding bases, units, nodes and
  skirmish anchors; the testing grounds reserve their 29×23-cell parade ground from `(8,8)` (8 tiles from the edge)
  with a basin at `x=36..45`, `y=19..30`, with no decoration in the camp or at the edge margins.
  Outdated chunks are deleted automatically. Each chunk measures 8×8 tiles (256×256 indexed 8-bit BMP,
  palette ≤256 colors, ~65 KB) and the
  partial edges of maps that are not multiples of 8 stay transparent outside the map; the
  `mapId` travels in the mission JSON and `ViewSync` uses `ceil(width/chunk)` × `ceil(height/chunk)`.
- **Terrain streaming for large maps:** although `MissionDef.Map` can declare arbitrarily large
  grids (the generator produces the necessary chunks), `ViewSync` only instances the 8×8 chunks inside
  the visible rectangle of `CameraRig` plus 1 chunk of margin.
  When leaving the camera the sprite is deleted and the texture remains in a bounded cache
  (`MaxInactiveTerrainTextures`, 48 by default) until freed with
  `TextureUploader.ReleaseSpriteTexture`; animated coast overlays and the views of
  units/buildings/nodes/corpses/rubble stream with the same rectangle. The simulation is not chunked:
  all map logic remains active and only what is drawn/updated changes.
- **Props and nodes:** tree (`p_tree.bmp`), gold deposit (`p_gold.bmp`), construction work
  (`p_construction.bmp`, 64×64 stretched to the footprint), rubble (`p_rubble.bmp`), corpse
  (`p_corpse.bmp`), arrow (`p_arrow.bmp`).
- **How to paint a new map:** add a layout function in `docs/scripts/macos/map_layouts.py` (or reuse
  an existing one), give it an entry in `LAYOUTS`, generate the mission JSON with `generate_assets.py` /
  `generate_campaigns.py` and run `generate_terrain_assets.py`; skirmish anchors and base
  zones are reserved so nodes and decoration do not block the game. Future alternative:
  2D map editor.
- **Water and ships (Phase 4):** water is already a tile; for naval there will be a `MapGrid` with
  domain walkability (land/water) and ship sprites with Y-sort over the water.
- **Water animation:** water cells on the coast receive an animated overlay (`p_water_sheet.bmp`,
  4 frames of waves/sparkles); terrain chunks remain static (per-chunk frames are discarded
  for cost reasons).

## 4. Units and buildings

### 4.1 Current state

- **Units:** 48×48 px pixel-art sprites (`u_<id>.bmp`, feet at y=40 to preserve the anchor
  at half a tile; elephants and war elephants 64×64; battering rams 64×48; battle chariots 72×56;
  heavy ships 56×48; panther 48×48). Each unit uses a **6×30** sheet (`u_<id>_sheet.bmp`) with cells of the exact size of its
  base sprite: 6 clips (`idle`, `walk`, `attack`, `work`, `death`, `cast`) × 5 canonical views
  (south, southeast, east, northeast and north). `ViewSync` computes the 8-way direction with
  `AnimationLibrary.UnitDirection(facing)`, selects the canonical row and mirrors horizontally
  (`scale.X = -1`) the southwest/west/northwest views. Side/diagonal views compress the
  silhouette, tilt the top toward the heading and add rim light; the north view overlays
  cape/back and rear helmet; when turning, the frame is preserved with `ReplaceClip`.
- **Buildings:** `b_<id>.bmp` sprite of the exact size of its footprint (1×1 → 32×32; 2×2 → 64×64;
  3×3 → 96×96; 4×4 → 128×128) centered on the footprint. The **4×8** sheet adds 4 2.5D facades per
  `idle`/`active` clip: front, mirror, compressed oblique and oblique mirror, with volumetric
  upper-left shading and side lighting; `ViewSync.BuildingFacadeDirection` chooses one
  deterministic facade per cell. While under construction `p_construction.bmp` (64×64) is shown
  scaled to the footprint (scale `0.5·w × 0.5·h`); when completed the `Sprite` component is replaced
  by the building sheet and scale 1:1 is restored. Destroyed buildings leave rubble
  (`p_rubble.bmp`) and disappear.
- **Projectiles:** `p_arrow.bmp` (16×6 px) rotates toward its flight direction and moves in a straight line
  for 0.08–0.45 s; arrows have fletching, shaft and metal tip.
- **Team colors:** each faction has its own BMP and palette (Lacedaemonians red/bronze/gold;
  Persians blue/gold; Egyptians cream/gold/blue) with emblems painted on shields, banners and
  building banners; global contrast is applied per shader.

### 4.2 2D target (Phase 4–5)

- **Directions:** **8 directions** implemented for all units via 5 canonical
  rendered views (S, SE, E, NE, N) and mirroring of the western ones (SW, W, NW), with
  rim and back lighting for the north view. Sprite rotation remains available for
  projectiles and effects. Buildings use 4 2.5D facades (mirror/obliqueness/volume) to
  support three-dimensional reading without moving to a 3D engine.
- **Frame animations:** implemented in F4-81 and extended to direction via sheets and `Sprite` UVs
  (`docs/14-animations.md`): units 6×30, buildings 4×8, construction, props, water, arrow and
  `fx_world.bmp` 4×24 effects redrawn. Loose BMP sprites are also used for UI portraits, rubble and corpses;
  per-shader tint is already integrated.
- **Silhouette and readability:** each class reads by silhouette and palette (pelta/round shield with
  emblem, long spear, recurve bow, hero crest, Horus/Anubis/Bastet masks, scepters with
  gem, elephants with war tower, ships with bronze ram and faction sails). Minimum unit
  size 48×48 px; chariots 72×56, elephants 64×64, battering rams 64×48, heavy ships 56×48 and the
  main buildings occupy 4×4 tiles.
- **2D visual effects:** hit flashes (brief rectangle/star over the target), melee attack
  arcs (sprite or overlay line), optional damage numbers, flute player aura (faint circle in overlay),
  Rally circle, construction smoke, walking dust, stylized blood or sparks on death, water splashes,
  shore waves, parabolic trajectory of catapult stones (`offsetY = −h·4t(1−t)`), fire arrows,
  poison clouds (green circle), healing flash. All with `UiBatch` (rects/lines) or temporary sprites from `ViewSync`.
- **2D portraits:** 96×96 px images (`ui_p_*.bmp`) with background, rays, shadow and metal frame
  for the selection panel, group, designer, HUD and wiki (one portrait per unit/hero/building).
  The selection panel and sheet already show them in v1.0.
- **Command, upgrade, unit and building icons:** **244 32×32 icons** (`ui_i_*.bmp`)
  redrawn with 4× supersampling and outline/shadow for resources, orders, stances,
  formations, system and wiki; includes `axe`, `move`, `mount` and `embark` for the contextual
  cursor, `ui_cursor_arrow.bmp`, **14 unique technology icons** (`ui_i_tech_<id>.bmp`)
  for the research grid and wiki, **67 training previews** (`ui_i_unit_<id>.bmp`)
  with the unit and its weapon/shield badges, **70 unique building icons**
  (`ui_i_b_<id>.bmp`) generated from each construction sprite and **16 unique equipment icons**
  (`ui_i_equip_<id>.bmp`) with their own silhouette per weapon/shield (short/long/heavy spear, sword,
  dual swords, axe, bows, shields, battering ram, stone, ram, tusks, ballista, fists).
  In addition, **67 loading portraits** `ui_p_unit_<id>.bmp` 96×96 are generated with the weapon
  icon row; training, designer, workshop, selection and wiki use them to identify each
  unit at a glance. The confirmation icons `ok`/`check`/`cross` are redesigned as circular
  seals with a gold ring, dark field and beveled glyph to remove the wire/shadow look
  and align them with the game's medallions. `UiTheme.DrawIconCell` preserves the square aspect ratio
  of the icons.

### 4.3 Game art state v1.0

| Category | State |
|---|---|
| Units | ✅ **67/67** with original pixel-art: infantry and workers of the 3 factions, heroes, Egyptian priests/masks, battering ram, panther, horses, camels, elephants, chariots, siege machines, stationary weapons and 9 ship classes. |
| Buildings | ✅ **70/70** with distinct architecture per faction and type: 4×4 centers (Acropolis/Palace, Tachara, House/Palace of the Pharaoh), 3×3 military/workshops/harbors/stables, 2×2 farms/sheepfolds/oases/temples/forges, 1×1 mines/walls/gates/wall towers/traps/obelisk. |
| Props and effects | ✅ 48×56 tree, 48×40 gold/hunting, 64×64 construction, **6 fauna species** 64×48 with 4×1 sheet (`p_animal_*`, `docs/scripts/macos/animal_art.py`), rubble, corpse, 16×6 arrow and `fx_world.bmp` 4×24 atlas redrawn with the new palette. |
| Portraits and icons | ✅ **460 UI BMPs**: 244 32×32 icons, `ui_cursor_arrow.bmp` for the contextual pointer, 204 96×96 portraits generated from the new sprites (72 px fit), 3 faction banners 280×500, updated backgrounds/loading and `ui_light_glow.bmp`. |
| Animations | ✅ **165 animation sheets** with cells adapted to the sprite (48/56/64 px) and life effects on buildings. |

> **Extra present resources:** `src/Assets/Sprites/` contains folders from another style/game
> (`UI/`, `Enemys/`, `Town/`, `Dungeons/`, `Items/`, `NPCs/`, `Pets/`, `Places/`, `Players/`,
> `Projectiles/`, `Company/`, `Lights/`, ~580 BMPs) and `src/Assets/Sounds/{Effect,Extra,MainMenu,PauseMenu}`.
> They are not referenced by code or data. Before Phase 4 a decision must be made whether to reuse
> them as a UI/icons/effects base (reviewing style and license) or remove them from the sample. They remain
> listed in the risks table and decision D-07.

## 5. 2D HUD and screens

- **System:** `UiBatch` with coordinates in logical pixels, origin top-left. Primitives:
  `Rect`, `Panel(fill+border)`, `Outline`, `Line`, `Text` (bitmap font 6 px advance per
  character, height 13/14 px, integer scales, left/center/right alignment, shadow,
  multiline). Palette: dark blue-gray panels, bronze border, gold for titles/emphasis, cream text,
  green/amber/red for states, Lacedaemonian red and Persian blue for teams.
- **Current layout (1280×720):** 32 px top bar; objectives panel (304 px wide) top left;
  notifications (286 px) top right; 152 px bottom bar with minimap
  (132 px), selection panel (up to ~834 px) and command card (282 px); modal overlays
  (help, debug, pause, mission end).
- **Clickable regions:** each button/panel registers rect + callback + tooltip during `Build`; the
  click is resolved on the next `OnUpdate` (regions from the last built frame).
- **Pending screens:** title with background, campaign/mission selection (progress map),
  skirmish setup, loading, options (audio, video, keys), pause with menu, results
  with statistics, tabbed help. All will be built with the same `UiBatch` (or a `Screen`
  layer that uses it) without touching GL.
- **Internationalization:** done in F4-66 and extended to three languages. UI texts, notifications,
  help, tooltips and wiki are in `Assets/Data/strings-{en,es,fr}.json` (1181 identical keys in all
  three) and resolved with `Loc.T(key, args)` over the
  `Alis.Extension.Language.Translator` module (`JsonTranslationProvider` + `TranslationManager`); data and mission
  texts are `LocalizedText` (`{ "en": …, "es": …, "fr": … }`) or
  `LocalizedText.FromKey(key)` for missions, maps, skirmish and code. English by default and fallback; hot-switching
  with `EN`/`ES`/`FR` buttons, the `L` key (cycle) or the `ALIS_RTS_LANG` variable;
  the language is persisted in the profile. Narrative dialogues use
  `Alis.Extension.Language.Dialogue` and `campaign_dialogues.json`.

## 6. 2D fog of war (Phase 4)

- **Simulation:** `VisibilityGrid` per player (`width×height` byte matrix with
  `Unknown/Explored/Visible`). Each tick (or every 6 ticks) the visible area is cleared and
  disks of `sight` radius are marked for the player's units and buildings. Output: `byte[,]` queryable by
  `SimWorld` (target acquisition) and by presentation.
- **World render:** option A: black (alpha 230) and gray (alpha 130) rectangles per cell in
  `UiBatch` only on cells visible on screen (low cost clipped to the view); option B:
  black sprite per regenerated chunk. Option A requires no assets or engine changes.
  Alternative: mask texture generated on CPU (`Image.FromRgba`) and a 2D shader that multiplies
  → more efficient, requires an engine extension.
- **Entity visibility:** `ViewSync` hides (deletes or disables) the views of enemy units and
  buildings in non-visible cells; structures in explored zones are shown dimmed/as memory. Minimap:
  unexplored terrain in black; enemies only in visible zones.
- **Units that see through fog:** Mysteries, Healers with hawk, etc., expand vision;
  buildings such as the Oracle/watchtower could provide extra vision.

## 7. Asset pipeline

- **Format:** uncompressed 32-bit BMP (BGRA with alpha channel, bottom-up rows). The engine
  (`Image.LoadFromStream`) supports 24/32-bit BMP, RLE8/RLE4 and palette. Current sprites are
  generated as standard 32bpp BMP. **v1.0 fix:** the decoder does `Seek(pixelDataOffset)`
  before reading pixels (previously it read 20 header bytes as if they were pixels and shifted each
  row 5 px to the right, with the cut piece reappearing on the left in sprites, icons,
  portraits and chunks); covered by `ImageLoadingTests.LoadShouldNotShiftRowsWhenHeaderHasExtraBytes`
  and `ImagePixelOffsetTests.Load_ShouldReadPixelsStartingAtDeclaredOffset`.
- **Loading:** files in `Assets/` are packed into `obj/assets.pack` at build time and embedded;
  `Sprite` loads the texture lazily the first time it is drawn (`Image.LoadImageFromResources`).
  They are identified by filename (`u_hoplite.bmp`, `b_tachara.bmp`…), without paths.
- **Naming conventions:** `chunk_{mapId}_r<row>_c<col>.bmp` (terrain), `b_<defId>.bmp` (buildings),
  `u_<defId>.bmp` (units), `p_<name>.bmp` (props/effects: `p_tree`, `p_gold`, `p_construction`,
  `p_rubble`, `p_corpse`, `p_arrow`). New assets must follow `<prefix>_<id>.bmp` and be
  referenced from data (`sprite` field of `UnitDef`, `b_<id>` convention for buildings).
- **Generator `docs/scripts/macos/generate_animation_assets.py`:** imports the palette, the utilities from
  `generate_assets.py` and the renderer `docs/scripts/macos/game_art.py`; deterministically generates the
  **165 animation sheets (~185 MB in BMP before compression into `assets.pack`)**:
  67 units (6×30 with 5 canonical views/mirror to 8 directions, cells of 48×48, battering ram
  64×48, chariots 72×56, elephants 64×64, ships 48/56×48), 16 equipment overlay sheets `e_*_sheet.bmp` (6×30 of
  48×48, weapons/shields), 70 buildings: 58 standard 4×8 (4 2.5D facades) and 12
  fortification sheets 4×32 (16 neighbor masks × 2 states) with 32×32 cells, `p_construction_sheet`
  (64×64) and props/water/arrow
  (`p_tree` 48×56, `p_gold` 48×40, `p_water`/`p_arrow`, 4×1), **6 BMPs + 6 fauna 4×1 sheets**
  (`p_animal_<species>.bmp` / `p_animal_<species>_sheet.bmp`, 64×48, `docs/scripts/macos/animal_art.py`) plus the
  redrawn atlas `Assets/Sprites/fx/fx_world.bmp` (24 rows × 4 frames of 32×32).
- **Generators `docs/scripts/macos/map_layouts.py`, `generate_assets.py`, `generate_campaigns.py` and
  `generate_terrain_assets.py`:** dependency-free Python 3. `map_layouts.py` contains the 25 unique
  layouts, base safe zones and deterministic node placement; `generate_assets.py`
  keeps the RGBA mini-library (`Img`: rect, disc, ellipse, line, poly, save_bmp), the 3
  initial missions (`thermopylae`, `persia`, `egypt`) and delegates art to `game_art.py` and
  `animal_art.py` (**67 units**, **70 buildings**, **7 base props** and **6 fauna species**);
  `generate_campaigns.py` generates the other
  9 campaign missions, 9 custom templates, 3 special and the Debug-only testing template
  (`mission_testing_grounds.json`); `generate_terrain_assets.py`
  paints the **748 chunks** with terrain autotiles, rock lighting and themed decoration;
  `generate_trailer_music.py`, `render_trailer_overlays.swift` and `generate_trailers.py`
  produce the original soundtrack, titles and the 6 EN/ES promotional spots.
  All are deterministic
  (fixed seeds) and reproduce the English asset names, ids and data. When adding procedural
  art, extend the corresponding script and its tests.
- **Fonts:** the HUD uses the engine-embedded `BitmapFont` (7×13 glyphs, **141 characters**:
  ASCII, Spanish and French accents, `ñÑ¿¡`, `œŒ` ligatures, typographic apostrophe `’` and `°`);
  `BitmapFontData` was extended so French renders without replacement signs. The
  `Assets/font/mono.bmp` file inherited from the engine was removed by the repository asset
  cleanup because the game uses the engine-embedded `BitmapFont` and no runtime reference uses it.
- **Audio:** **289 original WAVs (~68 MB) in `Assets/Audio/{Music,Ambience,Sfx,Voice}`**
  (166 from the base catalog + 123 EN/ES/FR cinematic narrations in `Voice/Cinematics`, 24 kHz),
  with `edge-tts` neural voices for the latter,
  generated by `docs/scripts/macos/generate_audio_assets.py` (16-bit PCM WAV 22.050 Hz; stereo for music and
  ambience, mono for SFX/voices) and loaded via `AssetRegistry` by `Alis.Core.Audio`. The game
  uses `Game/Audio/GameAudio.cs` + `AudioCatalog.cs`; the legacy WAVs in `Assets/Sounds/` remain
  unused. Detail in `13-audio.md`.

## 8. Visual performance and known limitations

- One `glDrawArrays` per sprite (no instancing or atlas): hundreds of sprites per frame are
  affordable on GPU, but large art (256×256 chunks) should be reduced to a tilemap or
  atlas if scaling up to 96×96+ maps.
- Engine culling is conservative (draws off-screen sprites); `Sprite.Render` still
  clips. The half-extent was fixed so sprites are not lost at the edges.
- Sprite textures are shared per resource in `TextureUploader.GetOrCreateSpriteTexture`
  (a single GPU upload per sheet/resource, freed when quality changes or the world closes) and
  `Sprite.BeginRenderPass`/`EndRenderPass` reuse program, VAO, blending and texture binding in
  contiguous passes; OpenGL pointers are cached in `Gl.GetCommand` and clip/sheet names
  in `AnimationLibrary`. Known remaining limits are drawing one `glDrawElements` per sprite
  (without instancing or an atlas of all sheets) and the engine's conservative culling.
- Frame capture (`CaptureFramePath`): reads the back buffer with `glReadPixels` and writes BMP;
  on Retina screens the capture comes out at the real framebuffer size (e.g. 2560×1440). It is a
  QA/documentation tool.
- Smooth animations and dense particles remain for Phase 4–5; current art is functional but
  deliberately simple.


---

## 7.1 Procedural particles and shadows (`Alis.Core.Graphic` module)

The engine includes in `4_Operation/Graphic/src/Effects/` a reusable 2D effects system
without new textures:

- **`ParticleSystem` + `ParticleEmitter`**: deterministic simulation with xorshift and fixed seed,
  up to 2048 particles, velocity/acceleration/exponential drag, rotation/angular velocity,
  interpolated size/color, bounded capacity and `Clear()` that restarts the flow. Shapes:
  `Soft`, `Spark`, `Smoke`, `Debris` and `Ring`.
- **`WorldEffectsBatch` (`Context.WorldEffects`)**: per-frame queue with `Shadow` (center,
  width/height in world units, rotation, color, opacity, `Softness` and `Depth`) and `ParticleEffect`.
- **`WorldEffectsRenderer`**: GL 330 shaders for soft elliptical shadows and particles; one call
  per shadow batch and another for all particles, without reflection or external resources. Shadows
  are drawn between background sprites (`Depth < 0`: terrain/water) and foreground ones;
  particles on top of the sprites. It exposes `BuildShadowVertexData` and
  `BuildParticleVertexData` for tests without GL.
- **Sample integration:** `ViewSync` queues shadows for visible units, buildings, nodes and corpses;
  `ParticleEffects` defines emitters for footstep dust, ship wakes, chips/grass/
  gold when gathering, impacts (sparks, blood, dust, debris), arrows, fire/stone areas,
  smoke/embers from damaged buildings, collapses, deaths, states and abilities. Everything is presentation:
  it does not touch `SimHash` or simulation determinism. `GlobalContrast` is applied as a uniform
  in both shaders; shadow quality (`low` skips them, `medium` softens them) and the water
  reflections/refraction, dynamic lights, trails and particles switches are applied in the render.
- **Tests:** `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (9) and
  `test/Presentation/ParticlesAndShadowsTests.cs` (7) in the sample.

---

## 7.2 Complete interface and UI assets

The interface is drawn with `UiBatch`/`UiRenderer` using **460 own BMPs** in
`Assets/Sprites/UI/ui_*.bmp`: 244 32×32 icons supersampled 4× (added `chat`,
`diplomacy`, `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile`,
`team`, `axe`, `move`, `mount` and `embark`), `ui_cursor_arrow.bmp` for the contextual pointer, 204 96×96 portraits, 3 faction banners 280×500 (`ui_faction_lacedaemonian.bmp`,
`ui_faction_egyptian.bmp` and `ui_faction_persian.bmp` with procedural medallion and ornament), menu/campaign/loading
backgrounds, emblem, minimap ring and `ui_light_glow.bmp` (soft halo for dynamic
lights). The new screens and overlays
(profiles, named save, five-tab options, networked multiplayer, chat, diplomacy,
expanded pause, minimap with trapezoid and ring buttons) are documented in
`12-original-interface.md`.

---

## 7.3 Adaptive resolution and graphic options

- **Logical canvas and viewport:** `ScreenLayout`/`ScreenLayoutCalculator` (in the sample) convert
  window size ↔ logical coordinates. On front-end screens the 1280×720 design is centered with
  letterbox bands (`OffsetX/OffsetY`); in gameplay the logical viewport is derived from the height and
  `Profile.UiScale` with readable minimums (1000×620). `RtsGame` applies `UiBatch.Transform` to the
  HUD batch, calls `CameraRig.SetViewportSize` and maps the pointer with `ScreenLayout.ToLogical`.
- **Real window:** `GraphicManager` reads window and framebuffer metrics (`GetWindowMetrics`),
  increments `ViewportChangeSerial`, updates `GlViewport` and allows `ResizeWindow`; on macOS
  `MacWindow.SetSize` uses `setContentSize:` and `RefreshSize` queries the view's real `frame`
  (detecting manual resizes and Retina scaling).
- **Effects connected to options:** global contrast (`Sprite.GlobalContrast`,
  `WorldEffectsRenderer.GlobalContrast`), shadow quality, water reflections/refraction
  (`ViewSync`), dynamic lights (`HudController.DrawDynamicLights` with `ui_light_glow.bmp`),
  trails/particles (`ParticleEffects`) and texture quality (`TextureUploader.Downscale` with
  `ResourceScaleProvider` by `chunk_`/water, `u_`, `b_`/`p_`/effects prefix) with reload on
  demand via `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures`. The
  `high`/`medium`/`low` presets of `GraphicsOptions` set all dependent options and the profile
  keeps `custom` if one is edited separately.

---

## 7.4 Pixel-art pass for units, animals, buildings and props

The game art was redesigned in `docs/scripts/macos/game_art.py` keeping the deterministic pipeline and no
external dependencies, but replacing the flat 32×32 sprites with pixel art with outline,
volume and materials:

- **Scale and anchoring:** humanoid units 48×48 (feet at y=40, +0.5 tile from the center to preserve
  selection and health bars; these were raised to `0.74` of the tile above the center);
  elephants/war elephant 64×64; battering rams 64×48; chariots 72×56; heavy ships 56×48; horses,
  camels, machines and stationary weapons 48×48 (horses, camels and steeds are drawn at 1.18×
  in `ViewSync.UnitBaseVisualScale`). Buildings keep exactly the simulated footprint
  (32/64/96/128 px) and props gain presence: 48×56 tree, 48×40 gold and hunting, 64×64 construction.
- **Units:** soldiers with muscled or scale armor, round shields with lambda/sun/ankh,
  Corinthian helmets with waving crest, Persian tiaras/crowns, striped Egyptian nemes, masks of
  Horus (falcon), Anubis (jackal) and Bastet (cat), spears, swords, recurve bows with quiver,
  gem scepters and casting effects. Workers with axe/pick/hoe; heroes with long cape, gold and
  emblems; full 6×30 animation (including the `cast` row, previously covered by `death`).
- **Animals and machines:** horses with bridle/blanket/musculature and armored variants; camels with
  packsaddle and tassels; elephants with tusks, harness and war tower with archers; black panther with
  gold collar; chariots 72×56 with complete horses, spoked wheel and crew; battering ram 64×48
  with large wheels, roof, shields, crew and bronze ram head; catapults, siege towers,
  ballistas, ladders and stationary shields/bow; ships
  (barge, bireme, trireme, light/heavy) with bronze ram, oars, striped sails/emblem and
  banner.
- **Buildings:** Greek Acropolis/Palace with colonnade, pediment, tiled roof and statues; Persian
  Tachara with terrace, staircase, columns with bull capitals, blue/gold tiles and winged
  disc; House/Palace of the Pharaoh with battered pylons, hieroglyphs, winged disc, sphinxes,
  obelisks, lotus pond and palm trees; 3×3 military, archery ranges, workshops, harbors,
  shipyards and stables with unique details; 2×2 farms, sheepfolds, oases, healer tents,
  fire temples, Egyptian temple, Greek oracle, forge and foundry; 1×1 mines/refineries/gold sieves,
  walls, gates, traps and obelisk with per-faction variants.
- **Props and effects:** leafy tree with roots and olives, deposit with shiny veins, ibex
  with horns, ruins with charred beams, corpse with shield/spear, construction with scaffolding, tarp, pulley
  and tools, detailed arrow and redrawn `fx_world.bmp` atlas (arcs, thrusts, tools,
  block, impacts, smoke, fire, healing, poison, states, bundles, stone, orb and debris).
- **Portraits and screens:** `generate_ui_assets.py` fits the new sprites to the 96×96 frame
  (72 px of art) and loading screens use the new sprites at 2× (96 px) keeping the
  composition. The UI keeps **460 BMPs** and the **1181 EN/ES/FR texts**.
- **Tests:** `test/Presentation/ArtScaleTests.cs` (4 cases) checks the 67 units, the 70
  buildings (including 12 4×32 fortification sheets with different masks and states), the 165
  sheets and the props; the sample stands at **561/561** tests on `net8.0` and
  `net10.0`.

---

## v1.0 note (2026-12-21)

Active assets: 67 unit BMPs + 67 6×30 sheets (6 clips × 5 canonical views), **16 `e_*_sheet.bmp` sheets** for equipment overlay (weapons/shields), 70 building BMPs + 70 sheets (58 standard 4×8 with 2 clips × 4 2.5D facades and 12 fortification 4×32 with 16 neighbor masks and 2 states), 6 sheets
for props/construction/water/arrow, redrawn `fx_world.bmp` 4×24 (includes `stone`, `orb`, `wreck`),
**748 terrain chunks** (25 layouts: 24 public + 1 Debug-only testing grounds), **460 UI BMPs** (244 32×32 icons + 204 96×96 portraits
+ 3 faction banners + 8 backgrounds/frames/emblem/halo) and 289 WAVs. Totals: 165 `*_sheet.bmp` sheets. Assets
inherited without origin/license (`Assets/Sounds`, `Sprites/{Company,Dungeons,Enemys,…}` and
old subfolders of `Sprites/UI`) were **removed** (D-20); all art is generated with
`docs/scripts/macos/generate_assets.py` (+ `docs/scripts/macos/game_art.py`, `docs/scripts/macos/animal_art.py`), `generate_animation_assets.py` and
`generate_ui_assets.py` and `generate_cinematic_audio.py` for the cinematic voices.
**Later update:** localization moves to EN/ES/FR (1181 keys),
ids/assets/data use English names and campaign dialogues are resolved with
`Alis.Extension.Language.Dialogue`. The technical pass adds 460 UI BMPs (with `ui_light_glow.bmp`),
6 supported resolutions, graphic options connected to rendering; the art pass refines all
game sprites (units 48/56/64 px, faction-detailed buildings, props and effects) and leaves
**561 sample tests** green.
