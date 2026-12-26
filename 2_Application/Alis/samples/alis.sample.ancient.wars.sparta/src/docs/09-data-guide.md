# 09 — Data guide: how to add content

All game content lives in JSON inside `src/Assets/Data/` and is packed into
`assets.pack` (AOT-safe loading with `AssetRegistry` + `Alis.Core.Aspect.Data.Json`, no reflection):

<p align="center"><img src="screenshoots/05_custom_game_preview.png" alt="Maps and data reflected in the tactical preview." width="760"><br><sub>Maps and data reflected in the tactical preview.</sub></p>


<p align="center"><img src="screenshoots/09_wiki_units.png" alt="Wiki generated from the data: units with portrait and stats." width="760"><br><sub>Wiki generated from the data: units with portrait and stats.</sub></p>


- **`gamedata.json`** → `GameDatabase` (factions, equipment, technologies, buildings, units).
- **`mission_thermopylae.json`** → `MissionDef` (one mission).
- **`strings-en.json`**, **`strings-es.json`** and **`strings-fr.json`** → flat
  `key: text` tables for UI, notices, tooltips, help and wiki (`Game/Localization/Loc.cs`, facade of the
  `Alis.Extension.Language.Translator` module with `JsonTranslationProvider`). All three must have
  exactly the same 1181 keys and no empty value.
- **`campaign_dialogues.json`** → stories `lacedaemonian`, `persian`, `egyptian` and `skirmish`,
  each with `id`, `start` and `nodes[]` (`id`, `speaker` as key, `text` as key,
  `options[]` with `text` and `next` = node id or `end`). Resolved with
  `Alis.Extension.Language.Dialogue` from `Game/Missions/CampaignDialogue.cs`.

Visible data texts (`name`, `description`, `motto`, `briefing`, `text`, `abilityName`)
are trilingual objects `{"en": "...", "es": "...", "fr": "..."}` (`LocalizedText`) or texts
backed by a key (`LocalizedText.FromKey("mission.…")`); validation requires the three languages
to be non-empty (or the key to exist in all three tables). English is the default language and the
fallback.

The C# models are in `src/Game/Data/*Def.cs`; the AOT-safe parser is in
`src/Game/Data/GameDataJson.cs` + `src/Game/Core/JsonRead.cs`, and loading, indexes by id and
validation in `src/Game/Data/GameDatabase.cs`. The `.csproj` includes `Assets/**/*` in `assets.pack`
and excludes JSON from `None`; `GameDatabase.ReadEmbeddedResource` reads them by name with
`AssetRegistry` (no `Assembly.GetManifestResourceStream`).

> After touching data: run the data tests (`GameDataTests`) and, if you add playable
> content, add integration tests in `test/Sim` or `test/Data`. Any broken reference
> shows up in `Validate()` / `ValidateMission()`.

> **Update 2026-12-20:** the schema has grown since this guide was first written. The fields
> described here remain valid and the following have been added: `HeroSkillDef[] heroSkills` in units
> (`id`, `level`, `name`, `description`, `effect`, `effectValue`); support ability fields in
> `UnitDef` (`abilityEffect`, `abilityValue`, `abilityStatus`, `abilityStatusValue`,
> `abilityStatusDuration`, `abilityRevealRadius`, `abilitySummon`); `sight` in buildings; nodes
> `hunt`; `MissionDef.triggers[]` (`TriggerDef`), `defeatOnHeroDeath` and objectives `KillHero`,
> `SurviveTime`, `Escort`, `CaptureArea` (with `unit`, `col`, `row`, `radius`, `sequential`);
> embedded missions `mission_persia.json` and `mission_egypt.json`; and the user JSON profile
> (`ProfileStore`, outside `Assets/Data`). The real state and the gap against the documentary
> encyclopedia are in `02-current-status.md` and `11-encyclopedia-and-gap.md`.
>
> **Campaign rewards:** `CampaignRewardCatalog` assigns each faction a special map
> (`special_hot_gates`, `special_royal_road`, `special_nile_delta`), a special unit and a
> unique unit; unit ids must exist in `gamedata.json`, belong to the faction and
> be in its barracks' `trains`. The `mission_special_*.json` templates are loaded via
> `MissionCatalog.SpecialTemplates` and the 9 `mission_custom_*.json` custom templates via
> `MissionCatalog.CustomTemplates`; all of them need their `chunk_<mapId>_r*_c*.bmp` chunks. In
> `Debug` builds, `MissionCatalog.CustomTemplates` and `FrontEndCatalog.DebugMaps` add the
> `mission_testing_grounds.json` template (`testing_grounds`, 72×56, 8 slots), hidden in
> `Release`; `SkirmishBuilder` fills the chosen faction with all its buildings and units,
> crews in machines/ships, 5000 of each resource and free mode without opponents, while
> `RtsGame.ApplyDebugUnlocks` grants all technologies and equipment. The profile
> stores `MissionBestStars`; `CampaignProgress` derives from it the unlock of the next mission
> (≥1 star), special maps/units (campaign complete) and unique units (3
> stars in the 12 missions).


---

## 1. Current `gamedata.json` schema

### 1.1 Faction (`FactionDef`)

```json
{ "id": "lacedaemonians", "name": { "en": "Lacedaemonians", "es": "Lacedemonios", "fr": "Lacédémoniens" }, "color": "#C0392B",
  "motto": { "en": "With the shield or on it", "es": "Con el escudo o sobre él", "fr": "Avec le bouclier ou sur lui" }, "description": { "en": "…", "es": "…", "fr": "…" } }
```

`color` is informative (rendering uses colors from the sprites; there is no tint per side yet).

### 1.2 Equipment (`EquipmentDef`)

```json
{
  "id": "war_axe", "name": { "en": "War axe", "es": "Hacha de guerra", "fr": "Hache de guerre" }, "kind": "weapon", "description": { "en": "…", "es": "…", "fr": "…" },
  "damage": 19, "damageType": "blunt", "range": 0.95, "cooldown": 1.5, "vsBuilding": 0.8,
  "ranged": false, "armorBonus": 0, "initial": false, "hidden": false, "tech": "axe_forge",
  "costGold": 35, "costWood": 25, "craftSeconds": 12
}
```

| Field | Rules |
|---|---|
| `id` | Unique; used in loadouts and in `tech.unlocks`. |
| `kind` | `weapon` or `shield`. |
| `damage`, `range`, `cooldown` | Required and > 0 on weapons (except `hidden`, e.g. `fists`). |
| `damageType` | `slash` (slashing), `pierce` (piercing), `blunt` (blunt). |
| `vsBuilding` | Multiplier against buildings (0–…); building damage = damage × `vsBuilding` × (1 − building armor). |
| `ranged` | Ranged weapon: cancels the shield when primary and creates a visual projectile. |
| `armorBonus` | Shields only (fraction 0–1). |
| `initial` | Available from the start of the match (does not require research or crafting). |
| `hidden` | Does not appear in equipment lists (innate weapons: `fists`, `battering_ram`). |
| `tech` | Technology that unlocks it for crafting (`axe_forge`, `long_bow`). |
| `costGold`, `costWood`, `craftSeconds` | Cost/time of the one-time crafting in the Workshop. |
| `slot` | Derived from `kind`: `weapon` is used in `primary`/`secondary`, `shield` in `shield`. |

### 1.3 Technology (`TechDef`)

```json
{ "id": "bronze_cuirass", "name": { "en": "Bronze cuirass", "es": "Coraza de bronce", "fr": "Cuirasse de bronze" }, "description": { "en": "…", "es": "…", "fr": "…" }, "costGold": 60, "costWood": 20,
  "seconds": 18, "unlocks": "", "effect": "armorBonus", "effectValue": 0.08 }
```

- `unlocks`: equipment id that becomes craftable (or an empty string).
- `effect` + `effectValue`: `armorBonus` (+armor to all player units),
  `gatherMultiplier` (+gathering/production of workers), `damageMultiplier` (+global damage).
- Every technology must unlock equipment **or** have an effect; `seconds > 0`; costs ≥ 0.

### 1.4 Building (`BuildingDef`)

```json
{
  "id": "farm", "name": { "en": "Farm", "es": "Granja", "fr": "Ferme" }, "faction": "lacedaemonians", "description": { "en": "…", "es": "…", "fr": "…" },
  "wood": 50, "gold": 0, "buildSeconds": 10, "hp": 260, "width": 2, "height": 2, "armor": 0.05,
  "workerSlots": 3, "isDropoff": false, "storageBonus": 0, "popCapBonus": 0,
  "trains": [], "trainingMode": "default", "research": false, "buildable": true, "maxCount": 0,
  "requiresGoldNode": false, "foodPerWorkerSecond": 0.95, "goldPerWorkerSecond": 0
}
```

| Field | Use |
|---|---|
| `faction` | Must exist in `factions`. The HUD shows the player faction's `buildable` ones. |
| `wood`, `gold`, `buildSeconds` | Construction cost and time (0 if not constructible). |
| `hp`, `width`, `height`, `armor` | Health, footprint in tiles and armor (fraction). |
| `workerSlots` | Work slots (farm, mine). With > 0 and rates > 0 it produces. |
| `isDropoff`, `storageBonus` | Wood drop-off point and extra cap per resource. |
| `popCapBonus` | Population cap it provides. |
| `trains` + `trainingMode` | Units it trains (`default`/`melee`/`ranged`). In `ranged` it trains with the best bow available and requires having one. |
| `research` | If `true`, the building opens research and crafting (Workshop). |
| `buildable`, `maxCount`, `requiresGoldNode` | Whether it can be placed, instance limit (0 = no limit) and whether it requires a deposit (1×1 mine). |
| `foodPerWorkerSecond`, `goldPerWorkerSecond` | Production per worker present. |

### 1.5 Unit (`UnitDef`)

```json
{
  "id": "hoplite", "name": { "en": "Hoplite", "es": "Hoplita", "fr": "Hoplite" }, "faction": "lacedaemonians", "class": "heavy", "description": { "en": "…", "es": "…", "fr": "…" },
  "food": 80, "gold": 35, "wood": 0, "trainSeconds": 20, "hp": 175, "speed": 2.35, "armor": 0.1,
  "armorType": "heavy", "sight": 7, "pop": 1, "upkeep": 5, "carryCapacity": 0, "gatherRate": 0,
  "buildPower": 0, "defaultPrimaryWeapon": "long_spear", "defaultSecondaryWeapon": "", "defaultShield": "aspis",
  "canEquipWeapons": true, "canEquipShield": true, "aura": 0, "auraDamageMultiplier": 1.0,
  "isHero": false, "abilityId": "", "abilityCooldown": 0, "abilityDuration": 0,
  "abilityRadius": 0, "abilityMultiplier": 1.0, "sprite": "u_hoplite.bmp"
}
```

| Field | Use |
|---|---|
| `class` | `worker`, `light`, `medium`, `heavy`, `hero`, `support`, `siege`. `worker` works; the rest (`IsMilitary`) fight. |
| `armorType` | `light`/`medium`/`heavy` (damage matrix column). |
| `sight` | Target acquisition radius. |
| `pop`, `upkeep` | Population and food per minute. |
| `carryCapacity`, `gatherRate`, `buildPower` | Chopping/carrying, gathering rate and construction speed (workers). |
| `defaultPrimaryWeapon` / `defaultSecondaryWeapon` / `defaultShield` | Starting loadout. For workers/support with `canEquip* = false` they are their fixed equipment. |
| `canEquipWeapons`, `canEquipShield` | Enable the slots and equipment retraining in the HUD. |
| `aura`, `auraDamageMultiplier` | Damage aura (Piper: radius 5.5, ×1.2). |
| `isHero`, `ability*` | Hero active ability (War Cry: id `warcry`, radius 6, ×1.3, 10 s, 45 s). A hero must have `abilityId` and a trilingual `abilityName`. |
| `sprite` | BMP file name in `Assets/Sprites/units/` (by convention `u_<id>.bmp`). Its animated sheet is `u_<id>_sheet.bmp` (6 columns × 6 rows: idle, walk, attack, work, death, cast), generated by `docs/scripts/macos/generate_animation_assets.py`. |

Units that do not appear in any building's `trains` cannot be trained (today the piper
is trained at the Acropolis). Armor classes, damage and costs must match the matrix in
`03-game-design.md`.

### 1.6 Current validation rules (`GameDatabase.Validate`)

- Unique and non-empty ids in all collections; correct equipment `kind`; positive damage/range/cooldown
  on weapons; non-negative costs/times.
- Technologies: `unlocks` must exist in equipment; `effect` in the allowed list; it cannot be
  empty of both; `equipment.tech` must exist.
- Buildings: existing faction, health/footprint > 0, costs/times ≥ 0, `workerSlots ≥ 0`; if it produces
  with workers it must have slots; `trains` must reference units of the same faction;
  `trainingMode == "ranged"` requires the `short_bow` equipment to exist.
- Units: existing faction, health/speed/time > 0, valid `armorType`, `pop ≥ 1`, costs
  ≥ 0, default weapons/shield existing and of the correct type, hero with `abilityId` and
  `abilityName`.
- Texts: every `name`, `description`, `motto`, `abilityName`, `briefing` and `objectives[].text`
  must have non-empty `en`, `es` and `fr` (or a valid key in all three tables).
- Validation error messages are in English (they are for developers); the text of each
  `AlertEvent`/`MissionEndedEvent` is a key resolved in the active language.

## 2. Current mission schema (`mission_thermopylae.json`)

```json
{
  "id": "thermopylae", "name": { "en": "The Pass of Thermopylae", "es": "La Garganta de las Termópilas", "fr": "Le défilé des Thermopyles" },
  "briefing": { "en": "…", "es": "…", "fr": "…" },
  "map": { "width": 56, "height": 40, "tileSize": 32, "chunkSize": 8, "mapId": "mountain_pass", "tiles": ["####…", "…"] },
  "nodes": [ { "kind": "wood", "col": 6, "row": 20, "amount": 70 }, { "kind": "gold", "col": 2, "row": 27, "amount": 999999 } ],
  "players": [ { "id": 0, "name": { "en": "Lacedaemonians", "es": "Lacedemonios", "fr": "Lacédémoniens" }, "faction": "lacedaemonians", "human": true, "gold": 140, "wood": 190, "food": 230 },
               { "id": 1, "name": { "en": "Persians", "es": "Persas", "fr": "Perses" }, "faction": "persians", "human": false, "gold": 400, "wood": 400, "food": 3000 } ],
  "initialBuildings": [ { "def": "acropolis", "owner": 0, "col": 3, "row": 13 }, "…" ],
  "initialUnits": [ { "def": "helot", "owner": 0, "x": 8.5, "y": 14.5 }, "…" ],
  "objectives": [
    { "id": "take_camp", "primary": true, "kind": "DestroyAll", "building": "tachara", "owner": 1,
      "text": { "en": "Destroy the Persian palace (Tachara)", "es": "Destruye el palacio persa (Tachara)", "fr": "Détruire le palais perse (Tachara)" }, "reward": null },
    { "id": "gather_gold", "primary": false, "kind": "CollectResource", "resource": "gold", "amount": 250,
      "text": { "en": "Gather 250 gold (optional)", "es": "Recauda 250 de oro (opcional)", "fr": "Récolter 250 d’or (facultatif)" }, "reward": { "food": 120, "wood": 60 } },
    { "id": "defend_acropolis", "primary": true, "kind": "ProtectBuilding", "building": "acropolis", "owner": 0,
      "text": { "en": "Do not lose the Acropolis", "es": "No pierdas la Acrópolis", "fr": "Ne perdez pas l’Acropole" }, "reward": null }
  ],
  "ai": { "owner": 1, "incomePerSecond": { "gold": 1.6, "food": 3.2, "wood": 0.5 }, "barracks": "persian_barracks",
          "composition": ["persian_archer", "persian_archer", "persian_spearman", "immortal", "persian_archer", "immortal"],
          "maxUnits": 26, "garrison": 3, "waveFirstSeconds": 75, "waveIntervalSeconds": 55,
          "waveBaseSize": 4, "waveSizeGrowth": 2, "rallyX": 41.5, "rallyY": 23.5 }
}
```

- **`map.tiles`**: exactly `height` strings of `width` characters from the set `. , f # ~`.
  `mapId` identifies the terrain layout (default `mountain_pass`) and selects the chunks
  `chunk_{mapId}_r{row}_c{col}.bmp`; `ViewSync` rounds up (`ceil`) and edge chunks are
  transparent outside the map, so `width`/`height` no longer need to be multiples of
  `chunkSize`; the 25 current layouts measure 56×40, 48×40, 48×32, 40×32 or 72×56
  (the Debug-only testing grounds).
- **`nodes`**: `kind` `wood`, `gold` or `hunt`; inside the map; on walkable terrain; `amount > 0`.
  Gold nodes are covered when a mine is built on top.
- **`players`**: must include player `0` (human in the current UI); existing faction; resources
  ≥ 0. The player with `"human": true` defines `HumanPlayerId`.
- **`initialBuildings` / `initialUnits`**: existing definitions, valid owner, inside the map and
  on walkable terrain.
- **`objectives`**: `DestroyAll` and `ProtectBuilding` require `building` and `owner`; `CollectResource`
  requires `resource` (`gold`/`wood`/`food`) and `amount > 0`; at least one primary `DestroyAll`
  (victory) and one `ProtectBuilding` (defeat). Optional `reward` (`gold`/`wood`/`food`).
- **`ai`** (optional): existing `barracks` that trains the units in `composition`; existing `owner`;
  positive intervals and sizes.

## 3. Step-by-step recipes

### 3.1 Add a technology and a craftable equipment item

1. Add the entry in `equipment` with `initial: false`, `hidden: false`, `tech: "<tech_id>"`,
   costs and `craftSeconds` (weapon: `damage`, `damageType`, `range`, `cooldown`, `vsBuilding`,
   `ranged`; shield: `armorBonus`).
2. Add the technology in `techs` with `unlocks: "<equipment_id>"` and `effect: ""`, cost and `seconds`.
3. `Validate()` will check cross-references (`tech.unlocks` ↔ `equipment.tech`).
4. Add tests in `GameDataTests`/`EconomyTests` if needed (e.g. that it cannot be
   crafted before researching and that after crafting it can be equipped).

### 3.2 Add a unit

1. Add the entry in `units` (see §1.5) with an existing or new `sprite`.
2. Add it to the `trains` of the corresponding building (`barracks`, `archery_range`, `acropolis`,
   `siege_workshop`, etc.). For archers, the building must have `trainingMode: "ranged"` and the best
   available bow will be used; do not set `defaultPrimaryWeapon` to a melee weapon if the
   building is a shooting range (the loadout is computed in `SimWorld.DefaultLoadout`).
3. If it is a hero (`isHero: true`), define `abilityId`, `abilityName`, radii/times/multiplier;
   remember the limit of one per type already implemented.
4. Create the sprite (`Assets/Sprites/units/u_<id>.bmp`, 32×32) or add its painting in
   `docs/scripts/macos/generate_assets.py` (`build_unit_sprites`).
5. Add tests: it trains (cost, time, population), correct starting loadout, combat if
   applicable.

### 3.3 Add a building

1. Entry in `buildings` (§1.4) with `buildable: true` and the corresponding `faction`. The UI will
   automatically show it in the worker construction palette.
2. Sprite `b_<id>.bmp` with size `32·width × 32·height`; its animated sheet `b_<id>_sheet.bmp` (4 columns × 2 rows: idle/active) is generated with `docs/scripts/macos/generate_animation_assets.py` (or add its painting in
   `docs/scripts/macos/generate_assets.py` → `build_building_sprites` / `build_building_sprites` uses
   `paint_*`).
3. Check `HudController.ShortBuildingName` if the name does not fit on the button (13 characters);
   add a case if necessary.
4. If it has special logic (e.g. research, training, slots), it is already covered by
   `research`, `trains` or `workerSlots`; if it needs a new rule (e.g. building aura),
   add it in `SimWorld` + command/validation + tests.

### 3.4 Add a playable faction

1. `factions`: new entry.
2. `buildings` and `units`: playable HQ (`buildable: false`, `maxCount: 1`, `popCapBonus`, `isDropoff`,
   `trains` with worker + hero…), constructible buildings (`buildable: true`), complete roster and
   sprites (`u_*`, `b_*`, props).
3. `GameDatabase.Validate()` and `ValidateMission()` do not assume specific ids except `acropolis`/
   `tachara` in the AI and mission logic; if you add missions for the faction, use its own ids.
4. `HudController`: it has no hardcoded game texts (everything comes from `strings-*.json`, data or
   mission). The general help texts mention Acropolis/Tachara because today there is a single
   mission; when adding more missions, it is convenient to parameterize them by mission data.
5. Tests: data validation, faction economy (recruit worker, farm/mine, train
   classes) and a mission/AI if applicable.

### 3.5 Add a mission or a map

1. Create the map: define limits/zones in `docs/scripts/macos/generate_assets.py`/`docs/scripts/macos/generate_campaigns.py`
   (or paint the grid by hand), add `mapId` to the mission JSON and run
   `python3 docs/scripts/macos/generate_terrain_assets.py` to generate its chunks
   (`chunk_{mapId}_r*_c*.bmp`, 256×256 for `chunkSize: 8`; 748 chunks in total for the 25 unique layouts: 24 public + 1 Debug testing map).
2. Add the JSON in `Assets/Data/`: the `.csproj` target includes it in `assets.pack` and the
   AOT-safe parser (`GameDataJson` + `JsonRead`) must map its fields (no `JsonSerializer`).
3. Load the mission: today `GameDatabase.LoadDefaultMission()` reads `mission_thermopylae.json`; to
   support multiple missions, refactor to `LoadMission(id)` with an index (Phase 4.4) and add the
   selection screen.
4. Add a test that calls `ValidateMission()` on the new mission and, if possible, a headless test
   that plays it for a few ticks (pattern of `DeterminismTests`/`AiDirectorTests`).

### 3.6 Add new schema fields (Phase 4+)

When a new system needs data, first add the property to the corresponding POCO in
`Game/Data/*Def.cs` (with a default value), the mapping in `GameDataJson.cs`, then to the JSON and
finally the validation in `GameDatabase.Validate*` and its tests. Do not use `JsonSerializer`: the
project requires AOT compatibility (D-16). Planned fields (indicative):

| Area | Planned fields |
|---|---|
| Buildings | `requiresBuilding`, `requiresTech`, `upgradeTo`, `upgradeCost…`, `aura`, `vision`, `storageByResource`, `garrisonSlots`, `isWall`, `isGate`, `isTrap`, `trainsSiege` |
| Units | `crewRequired`, `crewSlots`, `canMount`, `mountSlots`, `vision`, `naval`, `heroSkills[]`, `abilities[]`, `isSupport`, `weaponsAllowed[]`, `upkeepByFoodType` |
| Equipment | `stockMax` (loot), `craftBuilding`, `researchBuilding`, `requiresTech`, `mountable` |
| Technologies | `requiresTechs[]`, `effects[]` (multiple), `unlocksUnits`, `unlocksBuildings` |
| Mission | `triggers[]`, `dialogues[]`, `objectives[].sequential`, `difficulty`, `maxPlayers`, `weather` |
| Faction | `storageModel`, `workerName`, `uniqueMechanics` |
| AI | `buildOrder[]`, `difficultyProfiles`, `scouting` |

### 3.9 Cinematics (`cinematics.json`)

- `campaigns[]`: `id` (`lacedaemonian`/`persian`/`egyptian`), `title`/`subtitle` (text keys),
  `music`, `art` and `shots[]`. Its prologue is prepended to the first episode of the campaign
  (`MissionCatalog.Find(id).Order == 0`).
- `missions[]`: `id` (mission id), `campaign`, `title`, `subtitle` and three `shots[]` with
  their own narration. `skirmish`: two-shot sequence for custom games.
- Each `shot`: unique `id` (also forms the WAV name), `speaker` and `text` (EN/ES/FR keys),
  `from`/`to` (semantic anchors or `tile:x:y`), `zoomFrom`/`zoomTo`, `duration` in seconds,
  `easing` (`linear`, `easeIn`, `easeOut`, `easeInOut`, `smooth`) and `effect` (`dawn`, `battle`,
  `storm`, `sea`, `sand`, `smoke`, `march`).
- Voice WAVs are stored in `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` (24 kHz
  mono 16-bit) and regenerated with `docs/scripts/macos/generate_cinematic_audio.py` using `edge-tts` and
  `ffmpeg` (install `docs/scripts/macos/requirements-cinematic-voice.txt`; network only when regenerating);
  `--update-durations` adjusts each shot's duration to the longest narration + margin.

## 4. Texts and language

- **Data:** names, descriptions, mottos, hero ability, mission name/briefing and objective texts
  use `LocalizedText` (`{"en": "...", "es": "...", "fr": "..."}`) in `gamedata.json`
  and in missions, or `LocalizedText.FromKey("key")` for missions, maps, skirmish and
  code. The code resolves them with `Loc.T(text)` in the active language. Validation requires all
  three fields (or the key in all three tables).
- **UI:** buttons, panels, tooltips, help, notices and victory/defeat reasons live in
  `Assets/Data/strings-en.json`, `strings-es.json` and `strings-fr.json` (1181 identical keys in all
  three). In code they are used with `Loc.T("key", args...)`. If a key is missing, `!key` is shown
  (and tests check same keys, no empty value and same `{n}` placeholders).
- **Alerts and events:** `AlertEvent` and `MissionEndedEvent` store the key (and arguments) and
  resolve `Text`/`Reason` in the active language when read; HUD notifications do too.
  Thus, switching language updates even the notices on screen.
- **Language switching:** English by default; `EN`/`ES`/`FR` buttons in the top bar and menu,
  `L` key (cycle English → Spanish → French) or `ALIS_RTS_LANG=en|es|fr` variable at launch
  (`Loc.SetLanguage`/`Loc.Toggle`). The language is stored in the profile (`ProfileStore`).
- **Code in English:** identifiers, comments, validation messages, tests and asset names/ids are
  in English; documentation (`src/docs/`) is kept in Spanish.
- **Character rules:** the embedded bitmap font covers printable ASCII, Spanish accents
  (`áéíóúüñÁÉÍÓÚÜÑ¿¡ºªçÇ`) and French accents (`àâèêëîïôùûÿœÀÂÈÊËÎÏÔÙÛŸŒ`), the typographic apostrophe `’` and
  `°` (141 glyphs). Avoid `·`, `—`, `…`, `×` and emojis in HUD texts (they are replaced by `|` and
  `-`; unsupported characters are drawn as `?`). If you need more glyphs, extend
  `4_Operation/Graphic/src/Ui/BitmapFontData.cs`.

## 5. Asset tool (`docs/scripts/macos/generate_assets.py`)

- Usage: `python3 docs/scripts/macos/generate_assets.py` from the repository root.
- Generates: `Assets/Data/mission_thermopylae.json` (`mountain_pass`), `mission_persia.json`
  (`persian_heartlands`) and `mission_egypt.json` (`nile_valley`) with `{ en, es, fr }` texts,
  `Assets/Sprites/units/*.bmp`, `Assets/Sprites/buildings/*.bmp` and `Assets/Sprites/props/*.bmp`
  (`p_tree`, `p_gold`, `p_hunt`, `p_water`, `p_construction`, `p_rubble`, `p_corpse`, `p_arrow`,
  `p_animal_{deer,ibex,boar,gazelle,oryx,ostrich}`).
  `docs/scripts/macos/map_layouts.py` defines the 25 unique layouts and the nodes; `docs/scripts/macos/generate_campaigns.py`
  generates the other 9 campaign missions, the 9 custom templates, the 3 special ones and the
  testing template `mission_testing_grounds.json` (only exposed in Debug); and
  `docs/scripts/macos/generate_terrain_assets.py` generates the 748 8-bit indexed BMP chunks for the 25
  `mapId`s with transitions and 12 thematic decorations per map (`chunk_{mapId}_r{r}_c{c}.bmp`). Animations are generated
  separately with `docs/scripts/macos/generate_animation_assets.py`: 165 `*_sheet.bmp` sheets (67 unit, 16 equipment, 70 building, 6 prop/construction/water/arrow and 6 animal species) and
  `b_*_sheet.bmp` (70: 58 standard 4×8 and 12 wall/gate/tower 4×32) and `p_{tree,gold,hunt,water,arrow,construction}_sheet.bmp`, plus
  `Assets/Sprites/fx/fx_world.bmp` (4×24), plus **16 equipment overlay sheets** `e_*_sheet.bmp`
  (6×30 of 48×48, weapons and shields) that `ViewSync` composites over the body of humanoid
  military units according to their live loadout. The UI (460 BMP, 244 icons, 204 portraits, 3 faction banners, backgrounds and ornate minimap ring) and the base
  audio (166 WAV) and cinematic narration (123 WAV) have their own scripts
  (`generate_ui_assets.py`, `generate_audio_assets.py`, `generate_cinematic_audio.py`).
- It is deterministic (fixed seeds). If you change the map, the chunks and
  nodes are regenerated too; run the data tests (the embedded mission changes).
- To add art: create `paint_*`/`sprite` functions following the existing ones; use the palette already
  defined (constants `GRASS_A`, `STONE`, `RED`, `BLUE`, `GOLD`, …) to keep 2D coherence.
- Do not confuse with the `Assets/Sprites/{UI,Enemys,Town,…}` and `Assets/Sounds/` folders: this script
  does not generate them and the game does not use them (see D-07/F4-83).

## 6. Common errors

| Symptom | Probable cause |
|---|---|
| `GameDataException` with a list of errors on launch | `Validate()` detected duplicate ids, references to nonexistent units/equipment/technology or negative values. |
| A unit does not appear on the train card | It is not in the selected building's `trains`, or the building is `ranged` and no bow is available (the button shows this in red). |
| A building card does not show research buttons | `research` is `false`, or the building is not complete yet. |
| `BitmapFont` draws `?` | Character outside the supported set (replace with `|`, `-`, `...`). |
| A building cannot be placed and it is not clear why | The ghost shows the reason (`IsPlacementValid`): missing completed prerequisite building or researched technology (`place.requires_building`/`place.requires_tech`), out of map, unbuildable terrain, occupied space, resources on the terrain, deposit only or insufficient resources. |
| The AI does not launch waves | `ai` missing/invalid, not enough units above the garrison or no live human target; the HUD shows the countdown. |
| Tests do not compile after moving/renaming | Check `using Alis.Sample.Ancient.Wars.Sparta.Game.*` in the `test/` files. |

---

## 6. Schema additions after the documentary encyclopedia (pending implementation)

The following fields are those that comparison with the documentary encyclopedia (`11`) requires adding
in upcoming iterations (they will be documented here when implemented):

| Area | Planned fields |
|---|---|
| Buildings | `upgradesTo`, `upgradeCostGold/Wood`, `upgradeTime`, `requiresBuilding`, `requiresTech`, `storageResource` (warehouses per race), `aura`/`auraValue` (Altar/Sanctuary, Obelisk), `isWall`/`isGate`/`isTrap`, `isDropoffResource` |
| Equipment | `twoHanded`, `family` (spear/sword/projectile/shield/axe), `sellValue` (half value), `capturable`, `requiresTech` for foreign pieces |
| Units | `crewRequired`, `crewSlots`, `vehicleKind` (chariot/battle chariot/tower/catapult/launcher/ram), `mountSlots`, `mountable`, `weaponsAllowed[]`, `veteranLevels`, `heroMaxLevel` (6), `summonUnit` |
| Heroes | `heroSkills` per level with up to 3 options; 3-level veterans; documented own abilities with `ND` values defined as own balance |
| Missions | `triggers[]` extended (dialogue with portrait, wave by trigger, hero conditions), `campaignId`/`order`, `difficulty`, `weather`/`wind`, `allowsNoBaseStart` |
| Profile/save | Versioned `SaveGame` (`F5-01`) with full `SimWorld` state, mission and profile; persistent video/audio/key options (`F5-02`). Current profile (`profile.json`): `ProfileName`, `Language`, `Difficulty`, `AlwaysShowHealthBars`, `Brightness`, `CameraPanSpeed`, `Quality`, `Resolution`, `Windowed` (false = fullscreen by default), `SelectedMission`, `CompletedMissions[]`, `MissionBestStars{id:0..3}`, `MasterVolume`, `MusicVolume`, `AmbienceVolume`, `SfxVolume`, `VoicesVolume`, `Muted`, `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted` (volumes in `[0,1]`, stars 1–3 normalized, missing keys take the default value; old profiles with `CompletedMissions` receive 1 star) |
| Campaigns | 3 campaigns × 9/8/9 positions (26) and 13 documented titles as reference; custom map data (`F4-45`) |


---

## 7. Expanded v1.0 schema (2026-12-21)

- **Faction:** `gatherBonus`, `buildSpeedBonus` (passive fractions).
- **Equipment:** `family` (`spear|sword|projectile|shield|axe|blunt|siege|unarmed`); damage types
  `slash|pierce|blunt` (+ `fire` reserved for effects); `twoHanded` incompatible with a shield.
- **Technology:** `faction`, `requiresTech`, `unlocks` (equipment) or `effect`
  (`armorBonus|gatherMultiplier|damageMultiplier|rangedDamageMultiplier|speedBonus|sightBonus|abilityBonus|siegeDamageMultiplier|buildSpeedBonus|upkeepReduction`) + `effectValue`.
- **Building:** `requiresTech`, `requiresCoast`, `buildsShipsOnCoast`, `isWall`, `isGate`,
  `isTower`, `garrisonCapacity`, `towerRange`, `towerDamage`, `towerCooldown`, `isTrap`,
  `trapDamage`, `trapRadius`, `fireVulnerable`, `auraEnemySlow`, `auraHealPerSecond`
  (in addition to `auraRadius`, `auraDamageMultiplier`). Gates support `GateOpen` at runtime
  (`ToggleGateCommand`) and towers are built on an own completed wall segment,
  replace it and house units/artillery (`GarrisonCommand`).
- **Building unlocking:** `requiresBuilding` requires the prerequisite building to be
  **completed** (including its upgraded form `palace`, `sanctuary` or `palace_of_the_pharaoh`) and
  `requiresTech` the researched technology. `SimWorld.IsBuildingUnlocked`/`GetUnlockedBuildings`
  feed the helots' palette (which shows unlocked ones first and then the dimmed locked
  ones with `LOCK` and requirements), placement validation, AI
  and alerts; every constructible building has a unique 32×32 icon `ui_i_b_<id>.bmp`.
- **Unit:** `crewRequired`, `transportCapacity`, `isNaval`, `isStationary`, `isAnimal`,
  `woodPerShot`, `chargeDamage`, `splashDamage`, `splashRadius`, `deathSplashDamage`,
  `deathSplashRadius`, `canCrossWalls`, `captureable`.
- **Mission:** `weather` (`clear|rain|snow|dust`), `windX`, `windY`, `ais[]` (multiple AIs with
  `owner`, `composition`, `supportBuilding/supportUnits`, `siegeBuilding/siegeUnits`,
  `economicMode`, `difficulty`). Missions are registered in `MissionCatalog` (`File`, `Campaign`,
  `Order`) and new missions are generated with `docs/scripts/macos/generate_campaigns.py`. Each `initialUnits[]`
  (`StartUnitDef`) supports `carrierIndex` and `asCrew` so that riders (passengers) or workers
  (crew) start mounted or serving an animal, chariot or machine; `SkirmishBuilder`
  automatically generates a horse with rider, the faction's special mount with its riders
  and a siege machine with crew per participant in Custom Game. It also adds
  an own `gold` node near each base (looking for the nearest free cell to that base than to
  any other) and `AiDirector.FindOwnGoldNode` limits the AI's mine to the deposit closest to
  its headquarters that is not closer to another base.
- **Profile (`ProfileStore`):** adds `UiScale`, `ShowTutorialHints`, `AutoSaveOnVictory`,
  `PauseOnFocusLost`, `Windowed` (false by default: fullscreen) and `KeyBindings` (action →
  `ConsoleKey` name; catalog in `KeyBindingCatalog`).
- **Save (`SaveStore`, version 1):** file `{"Version":1,"Metadata":{…},"State":{…}}` with
  `SimWorld.CreateSaveState()/FromSave`; includes players, units (including crew/
  passengers/statuses/loadout), buildings (queue, `burnTime`, upgrades), nodes, corpses, visibility,
  pathfinding requests, objectives/triggers, kill counters and the state of all AIs.
- **Custom maps:** 25 unique layouts (12 campaign, 9 custom, 3 special and 1 Debug-only testing
  ground) generated by `docs/scripts/macos/map_layouts.py`: `mountain_pass`, `persian_heartlands`
  and `nile_valley` (56×40); campaign `sparta_*`/`persia_*`/`egypt_*` (48×40); custom
  `custom_*` of 56×40 (8 slots), 48×40 (6 slots), 48×32 (4 slots) and 40×32 (2 slots);
  `custom_testing_grounds` (72×56, 8 slots, Debug only); and `special_*` (48×32/48×40);
  each with validated `wood`/`gold`/`hunt` nodes and thematic procedural decoration.
