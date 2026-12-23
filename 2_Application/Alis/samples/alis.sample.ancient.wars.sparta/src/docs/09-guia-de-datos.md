# 09 — Guía de datos: cómo añadir contenido

Todo el contenido de juego vive en JSON dentro de `src/Assets/Data/` y se empaqueta en
`assets.pack` (carga AOT-safe con `AssetRegistry` + `Alis.Core.Aspect.Data.Json`, sin reflexión):

<p align="center"><img src="screenshoots/05_custom_game_preview.png" alt="Mapas y datos reflejados en la vista previa táctica." width="760"><br><sub>Mapas y datos reflejados en la vista previa táctica.</sub></p>


<p align="center"><img src="screenshoots/09_wiki_units.png" alt="Wiki generada desde los datos: unidades con retrato y estadísticas." width="760"><br><sub>Wiki generada desde los datos: unidades con retrato y estadísticas.</sub></p>


- **`gamedata.json`** → `GameDatabase` (facciones, equipo, tecnologías, edificios, unidades).
- **`mission_thermopylae.json`** → `MissionDef` (una misión).
- **`strings-en.json`**, **`strings-es.json`** y **`strings-fr.json`** → tablas planas
  `clave: texto` de la UI, avisos, tooltips, ayuda y wiki (`Game/Localization/Loc.cs`, fachada del
  módulo `Alis.Extension.Language.Translator` con `JsonTranslationProvider`). Las tres deben tener
  exactamente las mismas 1181 claves y ningún valor vacío.
- **`campaign_dialogues.json`** → historias `lacedaemonian`, `persian`, `egyptian` y `skirmish`,
  cada una con `id`, `start` y `nodes[]` (`id`, `speaker` como clave, `text` como clave,
  `options[]` con `text` y `next` = id de nodo o `end`). Se resuelve con
  `Alis.Extension.Language.Dialogue` desde `Game/Missions/CampaignDialogue.cs`.

Los textos visibles de datos (`name`, `description`, `motto`, `briefing`, `text`, `abilityName`)
son objetos trilingües `{"en": "...", "es": "...", "fr": "..."}` (`LocalizedText`) o textos
respaldados por clave (`LocalizedText.FromKey("mission.…")`); la validación exige los tres idiomas
no vacíos (o que la clave exista en las tres tablas). El inglés es el idioma por defecto y el de
reserva.

Los modelos C# están en `src/Game/Data/*Def.cs`; el parser AOT-safe está en
`src/Game/Data/GameDataJson.cs` + `src/Game/Core/JsonRead.cs`, y la carga, los índices por id y la
validación en `src/Game/Data/GameDatabase.cs`. El `.csproj` incluye `Assets/**/*` en `assets.pack`
y excluye los JSON de `None`; `GameDatabase.ReadEmbeddedResource` los lee por nombre con
`AssetRegistry` (sin `Assembly.GetManifestResourceStream`).

> Después de tocar datos: ejecuta las pruebas de datos (`GameDataTests`) y, si añades contenido
> jugable, añade pruebas de integración en `test/Sim` o `test/Data`. Cualquier referencia rota
> aparece en `Validate()` / `ValidateMission()`.

> **Actualización 20/12/2026:** el esquema creció desde la redacción inicial de esta guía. Siguen
> vigentes los campos aquí descritos y se han añadido: `HeroSkillDef[] heroSkills` en unidades
> (`id`, `level`, `name`, `description`, `effect`, `effectValue`); campos de habilidad de apoyo en
> `UnitDef` (`abilityEffect`, `abilityValue`, `abilityStatus`, `abilityStatusValue`,
> `abilityStatusDuration`, `abilityRevealRadius`, `abilitySummon`); `sight` en edificios; nodos
> `hunt`; `MissionDef.triggers[]` (`TriggerDef`), `defeatOnHeroDeath` y objetivos `KillHero`,
> `SurviveTime`, `Escort`, `CaptureArea` (con `unit`, `col`, `row`, `radius`, `sequential`);
> misiones embebidas `mission_persia.json` y `mission_egypt.json`; y el perfil JSON de usuario
> (`ProfileStore`, fuera de `Assets/Data`). El estado real y la brecha frente a la Enciclopedia
> documental están en `02-estado-actual.md` y `11-enciclopedia-y-brecha.md`.
>
> **Recompensas de campaña:** `CampaignRewardCatalog` asigna a cada facción un mapa especial
> (`special_hot_gates`, `special_royal_road`, `special_nile_delta`), una unidad especial y una
> unidad única; los ids de unidad deben existir en `gamedata.json`, pertenecer a la facción y
> estar en `trains` de su cuartel. Las plantillas `mission_special_*.json` se cargan mediante
> `MissionCatalog.SpecialTemplates` y las 9 plantillas personalizadas `mission_custom_*.json` mediante
> `MissionCatalog.CustomTemplates`; todas necesitan sus chunks `chunk_<mapId>_r*_c*.bmp`. En
> compilación `Debug`, `MissionCatalog.CustomTemplates` y `FrontEndCatalog.DebugMaps` añaden la
> plantilla `mission_testing_grounds.json` (`testing_grounds`, 72×56, 8 plazas), oculta en
> `Release`; `SkirmishBuilder` rellena la facción elegida con todos sus edificios y unidades,
> tripulación en máquinas/naves, 5000 de cada recurso y modo libre sin oponentes, mientras
> `RtsGame.ApplyDebugUnlocks` concede todas las tecnologías y equipos. El perfil
> guarda `MissionBestStars`; `CampaignProgress` deriva de ahí el desbloqueo de la siguiente misión
> (≥1 estrella), los mapas/unidades especiales (campaña completa) y las unidades únicas (3
> estrellas en las 12 misiones).


---

## 1. Esquema actual de `gamedata.json`

### 1.1 Facción (`FactionDef`)

```json
{ "id": "lacedaemonians", "name": { "en": "Lacedaemonians", "es": "Lacedemonios", "fr": "Lacédémoniens" }, "color": "#C0392B",
  "motto": { "en": "With the shield or on it", "es": "Con el escudo o sobre él", "fr": "Avec le bouclier ou sur lui" }, "description": { "en": "…", "es": "…", "fr": "…" } }
```

`color` es informativo (el render usa colores de los sprites; no hay tinte por bando todavía).

### 1.2 Equipo (`EquipmentDef`)

```json
{
  "id": "war_axe", "name": { "en": "War axe", "es": "Hacha de guerra", "fr": "Hache de guerre" }, "kind": "weapon", "description": { "en": "…", "es": "…", "fr": "…" },
  "damage": 19, "damageType": "blunt", "range": 0.95, "cooldown": 1.5, "vsBuilding": 0.8,
  "ranged": false, "armorBonus": 0, "initial": false, "hidden": false, "tech": "axe_forge",
  "costGold": 35, "costWood": 25, "craftSeconds": 12
}
```

| Campo | Reglas |
|---|---|
| `id` | Único; se usa en loadouts y en `tech.unlocks`. |
| `kind` | `weapon` o `shield`. |
| `damage`, `range`, `cooldown` | Obligatorios y > 0 en armas (salvo `hidden`, p. ej. `fists`). |
| `damageType` | `slash` (cortante), `pierce` (perforante), `blunt` (contundente). |
| `vsBuilding` | Multiplicador contra edificios (0–…); el daño a edificios = daño × `vsBuilding` × (1 − armadura del edificio). |
| `ranged` | Arma a distancia: anula el escudo al ser primaria y crea proyectil visual. |
| `armorBonus` | Solo escudos (fracción 0–1). |
| `initial` | Disponible desde el inicio de la partida (no requiere investigación ni fabricación). |
| `hidden` | No aparece en las listas de equipo (armas innatas: `fists`, `battering_ram`). |
| `tech` | Tecnología que lo desbloquea para fabricar (`axe_forge`, `long_bow`). |
| `costGold`, `costWood`, `craftSeconds` | Coste/tiempo de la fabricación única en el Taller. |
| `slot` | Deriva de `kind`: `weapon` se usa en `primary`/`secondary`, `shield` en `shield`. |

### 1.3 Tecnología (`TechDef`)

```json
{ "id": "bronze_cuirass", "name": { "en": "Bronze cuirass", "es": "Coraza de bronce", "fr": "Cuirasse de bronze" }, "description": { "en": "…", "es": "…", "fr": "…" }, "costGold": 60, "costWood": 20,
  "seconds": 18, "unlocks": "", "effect": "armorBonus", "effectValue": 0.08 }
```

- `unlocks`: id de equipo que pasa a ser fabricable (o cadena vacía).
- `effect` + `effectValue`: `armorBonus` (+armadura a todas las unidades del jugador),
  `gatherMultiplier` (+recolección/producción de trabajadores), `damageMultiplier` (+daño global).
- Toda tecnología debe desbloquear equipo **o** tener efecto; `seconds > 0`; costes ≥ 0.

### 1.4 Edificio (`BuildingDef`)

```json
{
  "id": "farm", "name": { "en": "Farm", "es": "Granja", "fr": "Ferme" }, "faction": "lacedaemonians", "description": { "en": "…", "es": "…", "fr": "…" },
  "wood": 50, "gold": 0, "buildSeconds": 10, "hp": 260, "width": 2, "height": 2, "armor": 0.05,
  "workerSlots": 3, "isDropoff": false, "storageBonus": 0, "popCapBonus": 0,
  "trains": [], "trainingMode": "default", "research": false, "buildable": true, "maxCount": 0,
  "requiresGoldNode": false, "foodPerWorkerSecond": 0.95, "goldPerWorkerSecond": 0
}
```

| Campo | Uso |
|---|---|
| `faction` | Debe existir en `factions`. El HUD muestra las `buildable` de la facción del jugador. |
| `wood`, `gold`, `buildSeconds` | Coste y tiempo de obra (0 si no es construible). |
| `hp`, `width`, `height`, `armor` | Vida, huella en tiles y armadura (fracción). |
| `workerSlots` | Plazas de trabajo (granja, mina). Con > 0 y tasas > 0 produce. |
| `isDropoff`, `storageBonus` | Punto de descarga de madera y tope extra por recurso. |
| `popCapBonus` | Tope de población que aporta. |
| `trains` + `trainingMode` | Unidades que entrena (`default`/`melee`/`ranged`). En `ranged` se entrena con el mejor arco disponible y exige tener uno. |
| `research` | Si `true`, el edificio abre investigación y fabricación (Taller). |
| `buildable`, `maxCount`, `requiresGoldNode` | Si se puede colocar, límite de instancias (0 = sin límite) y si exige yacimiento (mina 1×1). |
| `foodPerWorkerSecond`, `goldPerWorkerSecond` | Producción por trabajador presente. |

### 1.5 Unidad (`UnitDef`)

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

| Campo | Uso |
|---|---|
| `class` | `worker`, `light`, `medium`, `heavy`, `hero`, `support`, `siege`. `worker` trabaja; el resto (`IsMilitary`) combate. |
| `armorType` | `light`/`medium`/`heavy` (columna de la matriz de daño). |
| `sight` | Radio de adquisición de objetivos. |
| `pop`, `upkeep` | Población y alimento por minuto. |
| `carryCapacity`, `gatherRate`, `buildPower` | Tala/carga, ritmo de recolección y velocidad de construcción (trabajadores). |
| `defaultPrimaryWeapon` / `defaultSecondaryWeapon` / `defaultShield` | Loadout inicial. Para trabajadores/apoyo con `canEquip* = false` son su equipo fijo. |
| `canEquipWeapons`, `canEquipShield` | Habilitan las ranuras y el reentrenamiento de equipo en el HUD. |
| `aura`, `auraDamageMultiplier` | Aura de daño (Flautista: radio 5,5, ×1,2). |
| `isHero`, `ability*` | Habilidad activa del héroe (Arenga: id `warcry`, radio 6, ×1,3, 10 s, 45 s). Un héroe debe tener `abilityId` y `abilityName` trilingüe. |
| `sprite` | Nombre de archivo BMP en `Assets/Sprites/units/` (por convención `u_<id>.bmp`). Su hoja animada es `u_<id>_sheet.bmp` (6 columnas × 6 filas: idle, walk, attack, work, death, cast), generada por `tools/generate_animation_assets.py`. |

Las unidades que no aparecen en `trains` de ningún edificio no se pueden entrenar (hoy el flautista
se entrena en la Acrópolis). Las clases de armadura, daño y costes deben cuadrar con la matriz de
`03-diseno-juego.md`.

### 1.6 Reglas de validación actuales (`GameDatabase.Validate`)

- Ids únicos y no vacíos en todas las colecciones; `kind` de equipo correcto; daño/alcance/cooldown
  positivos en armas; costes/tiempos no negativos.
- Tecnologías: `unlocks` debe existir en equipos; `effect` en la lista permitida; no puede estar
  vacía de ambos; `equipment.tech` debe existir.
- Edificios: facción existente, vida/huella > 0, costes/tiempos ≥ 0, `workerSlots ≥ 0`; si produce
  con trabajadores debe tener plazas; `trains` debe referenciar unidades de su misma facción;
  `trainingMode == "ranged"` exige que exista el equipo `short_bow`.
- Unidades: facción existente, vida/velocidad/tiempo > 0, `armorType` válido, `pop ≥ 1`, costes
  ≥ 0, armas/escudo por defecto existentes y del tipo correcto, héroe con `abilityId` y
  `abilityName`.
- Textos: todo `name`, `description`, `motto`, `abilityName`, `briefing` y `objectives[].text`
  debe tener `en`, `es` y `fr` no vacíos (o una clave válida en las tres tablas).
- Los mensajes de error de validación están en inglés (son para desarrolladores); el texto de cada
  `AlertEvent`/`MissionEndedEvent` es una clave que se resuelve en el idioma activo.

## 2. Esquema actual de misión (`mission_thermopylae.json`)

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

- **`map.tiles`**: exactamente `height` cadenas de `width` caracteres del conjunto `. , f # ~`.
  `mapId` identifica el layout de terreno (por defecto `mountain_pass`) y selecciona los chunks
  `chunk_{mapId}_r{fila}_c{col}.bmp`; `ViewSync` redondea hacia arriba (`ceil`) y los chunks de
  borde son transparentes fuera del mapa, por lo que `width`/`height` ya no necesitan ser
  múltiplos de `chunkSize`; los 25 layouts actuales miden 56×40, 48×40, 48×32, 40×32 o 72×56
  (el campo de pruebas solo Debug).
- **`nodes`**: `kind` `wood`, `gold` o `hunt`; dentro del mapa; sobre terreno transitable; `amount > 0`.
  Los nodos de oro se cubren al construir una mina encima.
- **`players`**: deben incluir el jugador `0` (humano en la UI actual); facción existente; recursos
  ≥ 0. El jugador con `"human": true` define `HumanPlayerId`.
- **`initialBuildings` / `initialUnits`**: definiciones existentes, dueño válido, dentro del mapa y
  sobre terreno transitable.
- **`objectives`**: `DestroyAll` y `ProtectBuilding` requieren `building` y `owner`; `CollectResource`
  requiere `resource` (`gold`/`wood`/`food`) y `amount > 0`; al menos un `DestroyAll` primario
  (victoria) y un `ProtectBuilding` (derrota). `reward` opcional (`gold`/`wood`/`food`).
- **`ai`** (opcional): `barracks` existente que entrene las unidades de `composition`; `owner`
  existente; intervalos y tamaños positivos.

## 3. Recetas paso a paso

### 3.1 Añadir una tecnología y un equipo fabricable

1. Añade la entrada en `equipment` con `initial: false`, `hidden: false`, `tech: "<id_tech>"`,
   costes y `craftSeconds` (arma: `damage`, `damageType`, `range`, `cooldown`, `vsBuilding`,
   `ranged`; escudo: `armorBonus`).
2. Añade la tecnología en `techs` con `unlocks: "<id_equipo>"` y `effect: ""`, coste y `seconds`.
3. `Validate()` comprobará referencias cruzadas (`tech.unlocks` ↔ `equipment.tech`).
4. Añade pruebas en `GameDataTests`/`EconomyTests` si lo necesitas (p. ej. que no se puede
   fabricar antes de investigar y que tras fabricar se puede equipar).

### 3.2 Añadir una unidad

1. Añade la entrada en `units` (ver §1.5) con un `sprite` existente o nuevo.
2. Añádela a `trains` del edificio correspondiente (`barracks`, `archery_range`, `acropolis`,
   `siege_workshop`, etc.). Para arqueros, el edificio debe tener `trainingMode: "ranged"` y se
   usará el mejor arco disponible; no pongas `defaultPrimaryWeapon` a un arma cuerpo a cuerpo si el
   edificio es de tiro (el loadout se calcula en `SimWorld.DefaultLoadout`).
3. Si es héroe (`isHero: true`), define `abilityId`, `abilityName`, radios/tiempos/multiplicador;
   recuerda el límite de uno por tipo ya implementado.
4. Crea el sprite (`Assets/Sprites/units/u_<id>.bmp`, 32×32) o añade su pintado en
   `tools/generate_assets.py` (`build_unit_sprites`).
5. Añade pruebas: se entrena (coste, tiempo, población), loadout inicial correcto, combate si
   aplica.

### 3.3 Añadir un edificio

1. Entrada en `buildings` (§1.4) con `buildable: true` y `faction` correspondiente. La UI lo
   mostrará automáticamente en la paleta de construcción de trabajadores.
2. Sprite `b_<id>.bmp` con el tamaño `32·width × 32·height`; su hoja animada `b_<id>_sheet.bmp` (4 columnas × 2 filas: idle/active) se genera con `tools/generate_animation_assets.py` (o añade su pintado en
   `tools/generate_assets.py` → `build_building_sprites` / `build_building_sprites` usa
   `paint_*`).
3. Revisa `HudController.ShortBuildingName` si el nombre no cabe en el botón (13 caracteres);
   añade un caso si es necesario.
4. Si tiene lógica especial (p. ej. investigación, entrenamiento, plazas), ya está cubierta por
   `research`, `trains` o `workerSlots`; si necesita una regla nueva (p. ej. aura de edificio),
   añádela en `SimWorld` + comando/validación + pruebas.

### 3.4 Añadir una facción jugable

1. `factions`: nueva entrada.
2. `buildings` y `units`: HQ jugable (`buildable: false`, `maxCount: 1`, `popCapBonus`, `isDropoff`,
   `trains` con trabajador + héroe…), edificios construibles (`buildable: true`), roster completo y
   sprites (`u_*`, `b_*`, props).
3. `GameDatabase.Validate()` y `ValidateMission()` no asumen ids concretos salvo `acropolis`/
   `tachara` en la lógica de IA y misiones; si añades misiones para la facción, usa sus propios ids.
4. `HudController`: no tiene textos de juego incrustados (todo sale de `strings-*.json`, datos o
   misión). Los textos generales de ayuda mencionan Acrópolis/Tachara porque hoy hay una sola
   misión; al añadir más misiones, conviene parametrizarlos por datos de misión.
5. Pruebas: validación de datos, economía de la facción (reclutar trabajador, granja/mina, entrenar
   clases) y una misión/IA si aplica.

### 3.5 Añadir una misión o un mapa

1. Crea el mapa: define límites/zonas en `tools/generate_assets.py`/`tools/generate_campaigns.py`
   (o pinta la rejilla a mano), añade `mapId` al JSON de misión y ejecuta
   `python3 tools/generate_terrain_assets.py` para generar sus chunks
   (`chunk_{mapId}_r*_c*.bmp`, 256×256 para `chunkSize: 8`; 748 chunks en total para los 25 layouts únicos: 24 públicos + 1 de pruebas Debug).
2. Añade el JSON en `Assets/Data/`: el target del `.csproj` lo incluye en `assets.pack` y el
   parser AOT-safe (`GameDataJson` + `JsonRead`) debe mapear sus campos (sin `JsonSerializer`).
3. Carga la misión: hoy `GameDatabase.LoadDefaultMission()` lee `mission_thermopylae.json`; para
   soportar varias misiones, refactoriza a `LoadMission(id)` con un índice (Fase 4.4) y añade la
   pantalla de selección.
4. Añade un test que llame a `ValidateMission()` sobre la nueva misión y, si puedes, un test
   headless que la juegue unos ticks (patrón de `DeterminismTests`/`AiDirectorTests`).

### 3.6 Añadir campos nuevos al esquema (Fase 4+)

Cuando un sistema nuevo necesite datos, añade primero la propiedad al POCO correspondiente en
`Game/Data/*Def.cs` (con valor por defecto), el mapeo en `GameDataJson.cs`, luego al JSON y por
último la validación en `GameDatabase.Validate*` y sus pruebas. No uses `JsonSerializer`: el
proyecto exige compatibilidad AOT (D-16). Campos previstos (orientativos):

| Área | Campos previstos |
|---|---|
| Edificios | `requiresBuilding`, `requiresTech`, `upgradeTo`, `upgradeCost…`, `aura`, `vision`, `storageByResource`, `garrisonSlots`, `isWall`, `isGate`, `isTrap`, `trainsSiege` |
| Unidades | `crewRequired`, `crewSlots`, `canMount`, `mountSlots`, `vision`, `naval`, `heroSkills[]`, `abilities[]`, `isSupport`, `weaponsAllowed[]`, `upkeepByFoodType` |
| Equipo | `stockMax` (botín), `craftBuilding`, `researchBuilding`, `requiresTech`, `mountable` |
| Tecnologías | `requiresTechs[]`, `effects[]` (múltiples), `unlocksUnits`, `unlocksBuildings` |
| Misión | `triggers[]`, `dialogues[]`, `objectives[].sequential`, `difficulty`, `maxPlayers`, `weather` |
| Facción | `storageModel`, `workerName`, `uniqueMechanics` |
| IA | `buildOrder[]`, `difficultyProfiles`, `scouting` |

### 3.9 Cinemáticas (`cinematics.json`)

- `campaigns[]`: `id` (`lacedaemonian`/`persian`/`egyptian`), `title`/`subtitle` (claves de texto),
  `music`, `art` y `shots[]`. Su prólogo se antepone al primer episodio de la campaña
  (`MissionCatalog.Find(id).Order == 0`).
- `missions[]`: `id` (id de misión), `campaign`, `title`, `subtitle` y tres `shots[]` con
  narración propia. `skirmish`: secuencia de dos planos para partidas personalizadas.
- Cada `shot`: `id` único (también forma el nombre del WAV), `speaker` y `text` (claves EN/ES/FR),
  `from`/`to` (anclas semánticas o `tile:x:y`), `zoomFrom`/`zoomTo`, `duration` en segundos,
  `easing` (`linear`, `easeIn`, `easeOut`, `easeInOut`, `smooth`) y `effect` (`dawn`, `battle`,
  `storm`, `sea`, `sand`, `smoke`, `march`).
- Los WAV de voz se guardan en `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` (24 kHz
  mono 16 bits) y se regeneran con `tools/generate_cinematic_audio.py` usando `edge-tts` y
  `ffmpeg` (instalar `tools/requirements-cinematic-voice.txt`; red solo al regenerar);
  `--update-durations` ajusta la duración de cada plano a la locución más larga + margen.

## 4. Textos e idioma

- **Datos:** nombres, descripciones, lemas, habilidad de héroe, nombre/briefing de misión y textos
  de objetivos usan `LocalizedText` (`{"en": "...", "es": "...", "fr": "..."}`) en `gamedata.json`
  y en las misiones, o `LocalizedText.FromKey("clave")` para misiones, mapas, escaramuza y
  código. El código los resuelve con `Loc.T(texto)` en el idioma activo. La validación exige los
  tres campos (o la clave en las tres tablas).
- **UI:** botones, paneles, tooltips, ayuda, avisos y motivos de victoria/derrota viven en
  `Assets/Data/strings-en.json`, `strings-es.json` y `strings-fr.json` (1181 claves idénticas en los
  tres). En el código se usan con `Loc.T("clave", args...)`. Si falta una clave se muestra
  `!clave` (y las pruebas vigilan mismas claves, ningún valor vacío y mismos marcadores `{n}`).
- **Alertas y eventos:** `AlertEvent` y `MissionEndedEvent` guardan la clave (y argumentos) y
  resuelven `Text`/`Reason` en el idioma activo al leerse; las notificaciones del HUD también.
  Así, cambiar de idioma actualiza incluso los avisos en pantalla.
- **Cambio de idioma:** inglés por defecto; botones `EN`/`ES`/`FR` en la barra superior y el menú,
  tecla `L` (ciclo inglés → español → francés) o variable `ALIS_RTS_LANG=en|es|fr` al arrancar
  (`Loc.SetLanguage`/`Loc.Toggle`). El idioma se guarda en el perfil (`ProfileStore`).
- **Código en inglés:** identificadores, comentarios, mensajes de validación, pruebas y nombres de
  assets/ids están en inglés; la documentación (`src/docs/`) se mantiene en español.
- **Reglas de caracteres:** la fuente bitmap embebida cubre ASCII imprimible, acentos españoles
  (`áéíóúüñÁÉÍÓÚÜÑ¿¡ºªçÇ`) y franceses (`àâèêëîïôùûÿœÀÂÈÊËÎÏÔÙÛŸŒ`), apóstrofo tipográfico `’` y
  `°` (141 glifos). Evita `·`, `—`, `…`, `×` y emojis en textos del HUD (se sustituyen por `|` y
  `-`; los caracteres no soportados se dibujan como `?`). Si necesitas más glifos, amplía
  `4_Operation/Graphic/src/Ui/BitmapFontData.cs`.

## 5. Herramienta de assets (`tools/generate_assets.py`)

- Uso: `python3 tools/generate_assets.py` desde `src/`.
- Genera: `Assets/Data/mission_thermopylae.json` (`mountain_pass`), `mission_persia.json`
  (`persian_heartlands`) y `mission_egypt.json` (`nile_valley`) con textos `{ en, es, fr }`,
  `Assets/Sprites/units/*.bmp`, `Assets/Sprites/buildings/*.bmp` y `Assets/Sprites/props/*.bmp`
  (`p_tree`, `p_gold`, `p_hunt`, `p_water`, `p_construction`, `p_rubble`, `p_corpse`, `p_arrow`,
  `p_animal_{deer,ibex,boar,gazelle,oryx,ostrich}`).
  `tools/map_layouts.py` define los 25 layouts únicos y los nodos; `tools/generate_campaigns.py`
  genera las otras 9 misiones de campaña, las 9 plantillas personalizadas, las 3 especiales y la
  plantilla de pruebas `mission_testing_grounds.json` (solo expuesta en Debug); y
  `tools/generate_terrain_assets.py` genera los 748 chunks BMP indexados de 8 bits de los 25
  `mapId` con transiciones y 12 decoraciones temáticas por mapa (`chunk_{mapId}_r{r}_c{c}.bmp`). Las animaciones se generan
  aparte con `tools/generate_animation_assets.py`: 165 hojas `*_sheet.bmp` (67 de unidades, 16 de equipo, 70 de edificios, 6 de props/obra/agua/flecha y 6 de especies animales) y
  `b_*_sheet.bmp` (70: 58 estándar 4×8 y 12 de muralla/puerta/torre 4×32) y `p_{tree,gold,hunt,water,arrow,construction}_sheet.bmp`, más
  `Assets/Sprites/fx/fx_world.bmp` (4×24), más **16 hojas de overlay de equipo** `e_*_sheet.bmp`
  (6×30 de 48×48, armas y escudos) que `ViewSync` compone sobre el cuerpo de las unidades
  militares humanoides según su loadout vivo. El UI (460 BMP, 244 iconos, 204 retratos, 3 estandartes de facción, fondos y anillo de minimapa ornamentado) y el
  audio base (166 WAV) y la narración de cinemáticas (123 WAV) tienen sus propios scripts
  (`generate_ui_assets.py`, `generate_audio_assets.py`, `generate_cinematic_audio.py`).
- Es determinista (semillas fijas). Si cambias el mapa, se regeneran también los chunks y los
  nodos; ejecuta los tests de datos (la misión embebida cambia).
- Para añadir arte: crear funciones `paint_*`/`sprite` siguiendo las existentes; usar la paleta ya
  definida (constantes `GRASS_A`, `STONE`, `RED`, `BLUE`, `GOLD`, …) para mantener coherencia 2D.
- No confundir con las carpetas de `Assets/Sprites/{UI,Enemys,Town,…}` y `Assets/Sounds/`: no las
  genera este script ni las usa el juego (ver D-07/F4-83).

## 6. Errores comunes

| Síntoma | Causa probable |
|---|---|
| `GameDataException` con lista de errores al arrancar | `Validate()` detectó ids duplicados, referencias a unidades/equipo/tecnología inexistentes o valores negativos. |
| Una unidad no aparece en la tarjeta de entrenar | No está en `trains` del edificio seleccionado, o el edificio es `ranged` y no hay ningún arco disponible (el botón lo indica en rojo). |
| La tarjeta de un edificio no muestra botones de investigación | `research` es `false`, o el edificio aún no está completo. |
| El `BitmapFont` dibuja `?` | Carácter fuera del conjunto soportado (sustituir por `|`, `-`, `...`). |
| Un edificio no se puede colocar y no se sabe por qué | El fantasma muestra el motivo (`IsPlacementValid`): falta el edificio prerrequisito completado o la tecnología investigada (`place.requires_building`/`place.requires_tech`), fuera del mapa, terreno no edificable, espacio ocupado, recursos en el terreno, solo sobre yacimiento o recursos insuficientes. |
| La IA no lanza oleadas | `ai` ausente/inválida, sin unidades suficientes por encima de la guarnición o sin objetivo humano vivo; el HUD muestra la cuenta atrás. |
| Las pruebas de test no compilan tras mover/renombrar | Revisar `using Alis.Sample.Ancient.Wars.Sparta.Game.*` en los ficheros de `test/`. |

---

## 6. Añadidos del esquema tras la Enciclopedia documental (pendientes de implementar)

Los siguientes campos son los que el contraste con la Enciclopedia documental (`11`) exige añadir
en las próximas iteraciones (se documentarán aquí al implementarse):

| Área | Campos previstos |
|---|---|
| Edificios | `upgradesTo`, `upgradeCostGold/Wood`, `upgradeTime`, `requiresBuilding`, `requiresTech`, `storageResource` (almacenes por raza), `aura`/`auraValue` (Altar/Santuario, Obelisco), `isWall`/`isGate`/`isTrap`, `isDropoffResource` |
| Equipo | `twoHanded`, `family` (asta/espada/proyectil/escudo/hacha), `sellValue` (mitad de valor), `capturable`, `requiresTech` para piezas ajenas |
| Unidades | `crewRequired`, `crewSlots`, `vehicleKind` (carro/carro de batalla/torre/catapulta/máquina lanzadora/ariete), `mountSlots`, `mountable`, `weaponsAllowed[]`, `veteranLevels`, `heroMaxLevel` (6), `summonUnit` |
| Héroes | `heroSkills` por nivel con hasta 3 opciones; veteranos con 3 niveles; habilidades propias documentadas con valores `ND` definidos como balance propio |
| Misiones | `triggers[]` ampliados (diálogo con retrato, oleada por trigger, condiciones de héroe), `campaignId`/`order`, `difficulty`, `weather`/`wind`, `allowsNoBaseStart` |
| Perfil/guardado | `SaveGame` versionado (`F5-01`) con estado completo de `SimWorld`, misión y perfil; opciones de vídeo/audio/teclas persistentes (`F5-02`). Perfil actual (`profile.json`): `ProfileName`, `Language`, `Difficulty`, `AlwaysShowHealthBars`, `Brightness`, `CameraPanSpeed`, `Quality`, `Resolution`, `Windowed` (falso = pantalla completa por defecto), `SelectedMission`, `CompletedMissions[]`, `MissionBestStars{id:0..3}`, `MasterVolume`, `MusicVolume`, `AmbienceVolume`, `SfxVolume`, `VoicesVolume`, `Muted`, `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted` (volúmenes en `[0,1]`, estrellas 1–3 normalizadas, claves ausentes toman el valor por defecto; perfiles antiguos con `CompletedMissions` reciben 1 estrella) |
| Campañas | 3 campañas × 9/8/9 posiciones (26) y 13 títulos documentados como referencia; datos de mapas propios (`F4-45`) |


---

## 7. Esquema ampliado v1.0 (2026-12-21)

- **Facción:** `gatherBonus`, `buildSpeedBonus` (fracciones pasivas).
- **Equipo:** `family` (`spear|sword|projectile|shield|axe|blunt|siege|unarmed`); tipos de daño
  `slash|pierce|blunt` (+ `fire` reservado a efectos); `twoHanded` incompatible con escudo.
- **Tecnología:** `faction`, `requiresTech`, `unlocks` (equipo) o `effect`
  (`armorBonus|gatherMultiplier|damageMultiplier|rangedDamageMultiplier|speedBonus|sightBonus|abilityBonus|siegeDamageMultiplier|buildSpeedBonus|upkeepReduction`) + `effectValue`.
- **Edificio:** `requiresTech`, `requiresCoast`, `buildsShipsOnCoast`, `isWall`, `isGate`,
  `isTower`, `garrisonCapacity`, `towerRange`, `towerDamage`, `towerCooldown`, `isTrap`,
  `trapDamage`, `trapRadius`, `fireVulnerable`, `auraEnemySlow`, `auraHealPerSecond`
  (además de `auraRadius`, `auraDamageMultiplier`). Las puertas admiten `GateOpen` en runtime
  (`ToggleGateCommand`) y las torres se construyen sobre un tramo de muralla propio completado,
  lo sustituyen y alojan unidades/artillería (`GarrisonCommand`).
- **Desbloqueo de edificios:** `requiresBuilding` exige que el edificio prerrequisito esté
  **completado** (incluida su forma mejorada `palace`, `sanctuary` o `palace_of_the_pharaoh`) y
  `requiresTech` la tecnología investigada. `SimWorld.IsBuildingUnlocked`/`GetUnlockedBuildings`
  alimentan la paleta de los ilotas (que muestra primero las desbloqueadas y luego las
  bloqueadas atenuadas con `LOCK` y requisitos), la validación de colocación, la IA
  y las alertas; cada edificio construible tiene un icono 32×32 único `ui_i_b_<id>.bmp`.
- **Unidad:** `crewRequired`, `transportCapacity`, `isNaval`, `isStationary`, `isAnimal`,
  `woodPerShot`, `chargeDamage`, `splashDamage`, `splashRadius`, `deathSplashDamage`,
  `deathSplashRadius`, `canCrossWalls`, `captureable`.
- **Misión:** `weather` (`clear|rain|snow|dust`), `windX`, `windY`, `ais[]` (varias IA con
  `owner`, `composition`, `supportBuilding/supportUnits`, `siegeBuilding/siegeUnits`,
  `economicMode`, `difficulty`). Las misiones se registran en `MissionCatalog` (`File`, `Campaign`,
  `Order`) y nuevas misiones se generan con `tools/generate_campaigns.py`. Cada `initialUnits[]`
  (`StartUnitDef`) admite `carrierIndex` y `asCrew` para que jinetes (pasajeros) o trabajadores
  (tripulación) empiecen montados o sirviendo a un animal, carro o máquina; `SkirmishBuilder`
  genera automáticamente un caballo con jinete, la montura especial de la facción con sus jinetes
  y una máquina de asedio con tripulación por participante en Partida personalizada. Además añade
  un nodo `gold` propio cerca de cada base (buscando una celda libre más próxima a esa base que a
  cualquier otra) y `AiDirector.FindOwnGoldNode` limita la mina de la IA al depósito más cercano a
  su sede que no esté más cerca de otra base.
- **Perfil (`ProfileStore`):** añade `UiScale`, `ShowTutorialHints`, `AutoSaveOnVictory`,
  `PauseOnFocusLost`, `Windowed` (falso por defecto: pantalla completa) y `KeyBindings` (acción →
  nombre de `ConsoleKey`; catálogo en `KeyBindingCatalog`).
- **Guardado (`SaveStore`, versión 1):** archivo `{"Version":1,"Metadata":{…},"State":{…}}` con
  `SimWorld.CreateSaveState()/FromSave`; incluye jugadores, unidades (incluidas tripulación/
  pasajeros/estados/loadout), edificios (cola, `burnTime`, mejoras), nodos, cadáveres, visibilidad,
  peticiones de pathfinding, objetivos/triggers, contadores de bajas y estado de todas las IA.
- **Mapas propios:** 25 layouts únicos (12 campaña, 9 personalizados, 3 especiales y 1 campo de
  pruebas solo Debug) generados por `tools/map_layouts.py`: `mountain_pass`, `persian_heartlands`
  y `nile_valley` (56×40); `sparta_*`/`persia_*`/`egypt_*` de campaña (48×40); personalizados
  `custom_*` de 56×40 (8 plazas), 48×40 (6 plazas), 48×32 (4 plazas) y 40×32 (2 plazas);
  `custom_testing_grounds` (72×56, 8 plazas, solo Debug); y `special_*` (48×32/48×40);
  cada uno con nodos `wood`/`gold`/`hunt` validados y decoración procedural temática.
