# 09 — Guía de datos: cómo añadir contenido

Todo el contenido de juego vive en JSON dentro de `src/Assets/Data/` y se empaqueta en
`assets.pack` (carga AOT-safe con `AssetRegistry` + `JsonDocument`, sin reflexión):

- **`gamedata.json`** → `GameDatabase` (facciones, equipo, tecnologías, edificios, unidades).
- **`mission_termopilas.json`** → `MissionDef` (una misión).
- **`strings-en.json`** y **`strings-es.json`** → tablas planas `clave: texto` de la UI, avisos,
  tooltips y ayuda (`Game/Localization/Loc.cs`). Ambas deben tener exactamente las mismas claves.

Los textos visibles de datos (`name`, `description`, `motto`, `briefing`, `text`, `abilityName`)
son objetos bilingües `{"en": "...", "es": "..."}` (`LocalizedText`); la validación exige ambos
idiomas no vacíos. El inglés es el idioma por defecto y el idioma de reserva.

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
> misiones embebidas `mission_persas.json` y `mission_egipcios.json`; y el perfil JSON de usuario
> (`ProfileStore`, fuera de `Assets/Data`). El estado real y la brecha frente a la Enciclopedia
> documental están en `02-estado-actual.md` y `11-enciclopedia-y-brecha.md`.


---

## 1. Esquema actual de `gamedata.json`

### 1.1 Facción (`FactionDef`)

```json
{ "id": "lacedemonios", "name": { "en": "Lacedaemonians", "es": "Lacedemonios" }, "color": "#C0392B",
  "motto": { "en": "With the shield or on it", "es": "Con el escudo o sobre él" }, "description": { "en": "…", "es": "…" } }
```

`color` es informativo (el render usa colores de los sprites; no hay tinte por bando todavía).

### 1.2 Equipo (`EquipmentDef`)

```json
{
  "id": "hacha", "name": { "en": "War axe", "es": "Hacha de guerra" }, "kind": "weapon", "description": { "en": "…", "es": "…" },
  "damage": 19, "damageType": "blunt", "range": 0.95, "cooldown": 1.5, "vsBuilding": 0.8,
  "ranged": false, "armorBonus": 0, "initial": false, "hidden": false, "tech": "forja_hachas",
  "costGold": 35, "costWood": 25, "craftSeconds": 12
}
```

| Campo | Reglas |
|---|---|
| `id` | Único; se usa en loadouts y en `tech.unlocks`. |
| `kind` | `weapon` o `shield`. |
| `damage`, `range`, `cooldown` | Obligatorios y > 0 en armas (salvo `hidden`, p. ej. `punos`). |
| `damageType` | `slash` (cortante), `pierce` (perforante), `blunt` (contundente). |
| `vsBuilding` | Multiplicador contra edificios (0–…); el daño a edificios = daño × `vsBuilding` × (1 − armadura del edificio). |
| `ranged` | Arma a distancia: anula el escudo al ser primaria y crea proyectil visual. |
| `armorBonus` | Solo escudos (fracción 0–1). |
| `initial` | Disponible desde el inicio de la partida (no requiere investigación ni fabricación). |
| `hidden` | No aparece en las listas de equipo (armas innatas: `punos`, `ariete`). |
| `tech` | Tecnología que lo desbloquea para fabricar (`forja_hachas`, `arco_largo`). |
| `costGold`, `costWood`, `craftSeconds` | Coste/tiempo de la fabricación única en el Taller. |
| `slot` | Deriva de `kind`: `weapon` se usa en `primary`/`secondary`, `shield` en `shield`. |

### 1.3 Tecnología (`TechDef`)

```json
{ "id": "coraza_bronce", "name": { "en": "Bronze cuirass", "es": "Coraza de bronce" }, "description": { "en": "…", "es": "…" }, "costGold": 60, "costWood": 20,
  "seconds": 18, "unlocks": "", "effect": "armorBonus", "effectValue": 0.08 }
```

- `unlocks`: id de equipo que pasa a ser fabricable (o cadena vacía).
- `effect` + `effectValue`: `armorBonus` (+armadura a todas las unidades del jugador),
  `gatherMultiplier` (+recolección/producción de trabajadores), `damageMultiplier` (+daño global).
- Toda tecnología debe desbloquear equipo **o** tener efecto; `seconds > 0`; costes ≥ 0.

### 1.4 Edificio (`BuildingDef`)

```json
{
  "id": "granja", "name": { "en": "Farm", "es": "Granja" }, "faction": "lacedemonios", "description": { "en": "…", "es": "…" },
  "wood": 50, "gold": 0, "buildSeconds": 10, "hp": 260, "width": 2, "height": 2, "armor": 0.05,
  "workerSlots": 2, "isDropoff": false, "storageBonus": 0, "popCapBonus": 0,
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
  "id": "hoplita", "name": { "en": "Hoplite", "es": "Hoplita" }, "faction": "lacedemonios", "class": "heavy", "description": { "en": "…", "es": "…" },
  "food": 80, "gold": 35, "wood": 0, "trainSeconds": 20, "hp": 175, "speed": 2.35, "armor": 0.1,
  "armorType": "heavy", "sight": 7, "pop": 1, "upkeep": 5, "carryCapacity": 0, "gatherRate": 0,
  "buildPower": 0, "defaultPrimaryWeapon": "lanza", "defaultSecondaryWeapon": "", "defaultShield": "aspis",
  "canEquipWeapons": true, "canEquipShield": true, "aura": 0, "auraDamageMultiplier": 1.0,
  "isHero": false, "abilityId": "", "abilityCooldown": 0, "abilityDuration": 0,
  "abilityRadius": 0, "abilityMultiplier": 1.0, "sprite": "u_hoplita.bmp"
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
| `canEquipWeapons`, `canEquipShield` | Habilitan las ranuras y el ciclo de equipo en el HUD. |
| `aura`, `auraDamageMultiplier` | Aura de daño (Flautista: radio 5,5, ×1,2). |
| `isHero`, `ability*` | Habilidad activa del héroe (Arenga: id `arenga`, radio 6, ×1,3, 10 s, 45 s). Un héroe debe tener `abilityId` y `abilityName` bilingüe. |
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
  `trainingMode == "ranged"` exige que exista el equipo `arco`.
- Unidades: facción existente, vida/velocidad/tiempo > 0, `armorType` válido, `pop ≥ 1`, costes
  ≥ 0, armas/escudo por defecto existentes y del tipo correcto, héroe con `abilityId` y
  `abilityName`.
- Textos: todo `name`, `description`, `motto`, `abilityName`, `briefing` y `objectives[].text`
  debe tener `en` y `es` no vacíos (`LocalizedText`).
- Los mensajes de error de validación están en inglés (son para desarrolladores); el texto de cada
  `AlertEvent`/`MissionEndedEvent` es una clave que se resuelve en el idioma activo.

## 2. Esquema actual de misión (`mission_termopilas.json`)

```json
{
  "id": "termopilas", "name": { "en": "The Pass of Thermopylae", "es": "La Garganta de las Termópilas" },
  "briefing": { "en": "…", "es": "…" },
  "map": { "width": 48, "height": 40, "tileSize": 32, "chunkSize": 8, "mapId": "desfiladero", "tiles": ["####…", "…"] },
  "nodes": [ { "kind": "wood", "col": 6, "row": 20, "amount": 70 }, { "kind": "gold", "col": 2, "row": 27, "amount": 999999 } ],
  "players": [ { "id": 0, "name": { "en": "Lacedaemonians", "es": "Lacedemonios" }, "faction": "lacedemonios", "human": true, "gold": 140, "wood": 190, "food": 230 },
               { "id": 1, "name": { "en": "Persians", "es": "Persas" }, "faction": "persas", "human": false, "gold": 400, "wood": 400, "food": 3000 } ],
  "initialBuildings": [ { "def": "acropolis", "owner": 0, "col": 3, "row": 13 }, "…" ],
  "initialUnits": [ { "def": "ilota", "owner": 0, "x": 8.5, "y": 14.5 }, "…" ],
  "objectives": [
    { "id": "tomar_campamento", "primary": true, "kind": "DestroyAll", "building": "tachara", "owner": 1,
      "text": { "en": "Destroy the Persian palace (Tachara)", "es": "Destruye el palacio persa (Tachara)" }, "reward": null },
    { "id": "recaudar_oro", "primary": false, "kind": "CollectResource", "resource": "gold", "amount": 250,
      "text": { "en": "Gather 250 gold (optional)", "es": "Recauda 250 de oro (opcional)" }, "reward": { "food": 120, "wood": 60 } },
    { "id": "defender_acropolis", "primary": true, "kind": "ProtectBuilding", "building": "acropolis", "owner": 0,
      "text": { "en": "Do not lose the Acropolis", "es": "No pierdas la Acrópolis" }, "reward": null }
  ],
  "ai": { "owner": 1, "incomePerSecond": { "gold": 1.6, "food": 3.2, "wood": 0.5 }, "barracks": "cuartel_persa",
          "composition": ["arquero_persa", "arquero_persa", "lancero_persa", "inmortal", "arquero_persa", "inmortal"],
          "maxUnits": 26, "garrison": 3, "waveFirstSeconds": 75, "waveIntervalSeconds": 55,
          "waveBaseSize": 4, "waveSizeGrowth": 2, "rallyX": 41.5, "rallyY": 23.5 }
}
```

- **`map.tiles`**: exactamente `height` cadenas de `width` caracteres del conjunto `. , f # ~`.
  `mapId` identifica el layout de terreno (por defecto `desfiladero`) y selecciona los chunks
  `chunk_{mapId}_r{fila}_c{col}.bmp`; `ViewSync` redondea hacia arriba (`ceil`) y los chunks de
  borde son transparentes fuera del mapa, por lo que `width`/`height` ya no necesitan ser
  múltiplos de `chunkSize` (los 5 layouts actuales son 48×40, 36×28 y 32×24).
- **`nodes`**: `kind` `wood` o `gold`; dentro del mapa; sobre terreno transitable; `amount > 0`.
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
2. Añádela a `trains` del edificio correspondiente (`cuartel`, `campo_de_tiro`, `acropolis`,
   `taller_de_asedio`, etc.). Para arqueros, el edificio debe tener `trainingMode: "ranged"` y se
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
   (`chunk_{mapId}_r*_c*.bmp`, 256×256 para `chunkSize: 8`; 102 chunks en total para los 5 layouts).
2. Añade el JSON en `Assets/Data/`: el target del `.csproj` lo incluye en `assets.pack` y el
   parser AOT-safe (`GameDataJson` + `JsonRead`) debe mapear sus campos (sin `JsonSerializer`).
3. Carga la misión: hoy `GameDatabase.LoadDefaultMission()` lee `mission_termopilas.json`; para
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

## 4. Textos e idioma

- **Datos:** nombres, descripciones, lemas, habilidad de héroe, nombre/briefing de misión y textos
  de objetivos usan `LocalizedText` (`{"en": "...", "es": "..."}`) en `gamedata.json` y en la
  misión. El código los resuelve con `Loc.T(texto)` en el idioma activo. `LocalizedText` acepta
  también una cadena simple al deserializar (se usa como texto en ambos idiomas), pero la
  validación exige `en` y `es`.
- **UI:** botones, paneles, tooltips, ayuda, avisos y motivos de victoria/derrota viven en
  `Assets/Data/strings-en.json` y `Assets/Data/strings-es.json` (mismas claves en ambos). En el
  código se usan con `Loc.T("clave", args...)`. Si falta una clave se muestra `!clave` (y las
  pruebas vigilan que las tablas tengan las mismas claves y ningún valor vacío).
- **Alertas y eventos:** `AlertEvent` y `MissionEndedEvent` guardan la clave (y argumentos) y
  resuelven `Text`/`Reason` en el idioma activo al leerse; las notificaciones del HUD también.
  Así, cambiar de idioma actualiza incluso los avisos en pantalla.
- **Cambio de idioma:** inglés por defecto; botón `ES`/`EN` en la barra superior, tecla `L` o
  variable `ALIS_RTS_LANG=es|en` al arrancar (`Loc.SetLanguage`/`Loc.Toggle`). La persistencia en
  opciones queda para F5-02.
- **Código en inglés:** identificadores, comentarios, mensajes de validación y de pruebas están en
  inglés; la documentación (`src/docs/`) se mantiene en español.
- **Reglas de caracteres:** la fuente bitmap embebida cubre ASCII imprimible +
  `áéíóúüñÁÉÍÓÚÜÑ¿¡ºªçÇ`. No uses `·`, `—`, `…`, `×` ni emojis en textos que pase al HUD (se
  sustituyeron por `|` y `-`; los caracteres no soportados se dibujan como `?`). Si necesitas más
  glifos, regenera `BitmapFontData.cs` con la herramienta usada o amplía `BitmapFont`.

## 5. Herramienta de assets (`tools/generate_assets.py`)

- Uso: `python3 tools/generate_assets.py` desde `src/`.
- Genera: `Assets/Data/mission_termopilas.json`, `Assets/Sprites/units/*.bmp`,
  `Assets/Sprites/buildings/*.bmp`, `Assets/Sprites/props/*.bmp` (`p_arbol`, `p_oro`, `p_obra`,
  `p_rubble`, `p_cadaver`, `p_flecha`) y los chunks base del desfiladero
  (`chunk_desfiladero_r{r}_c{c}.bmp`, 6×5). Los demás mapas salen de
  `tools/generate_campaigns.py` y `tools/generate_terrain_assets.py` (102 chunks en total).
  Las animaciones se generan aparte con `tools/generate_animation_assets.py`: 134 hojas
  `u_*_sheet.bmp` (61), `b_*_sheet.bmp` (67) y `p_{arbol,oro,caza,agua,flecha,obra}_sheet.bmp`,
  más `Assets/Sprites/fx/fx_world.bmp` (4×24). El UI (196 BMP, 61 iconos, 128 retratos y fondos)
  y el audio (99 WAV) tienen sus propios scripts (`generate_ui_assets.py`,
  `generate_audio_assets.py`).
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
| Un edificio no se puede colocar y no se sabe por qué | El fantasma muestra el motivo (`IsPlacementValid`): fuera del mapa, terreno no edificable, espacio ocupado, recursos en el terreno, solo sobre yacimiento o recursos insuficientes. |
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
| Perfil/guardado | `SaveGame` versionado (`F5-01`) con estado completo de `SimWorld`, misión y perfil; opciones de vídeo/audio/teclas persistentes (`F5-02`). Perfil actual (`profile.json`): `ProfileName`, `Language`, `Difficulty`, `AlwaysShowHealthBars`, `Brightness`, `CameraPanSpeed`, `Quality`, `SelectedMission`, `CompletedMissions[]`, `MasterVolume`, `MusicVolume`, `AmbienceVolume`, `SfxVolume`, `VoicesVolume`, `Muted`, `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted` (volúmenes en `[0,1]`, normalizados al cargar; claves ausentes toman el valor por defecto) |
| Campañas | 3 campañas × 9/8/9 posiciones (26) y 13 títulos documentados como referencia; datos de mapas propios (`F4-45`) |


---

## 7. Esquema ampliado v1.0 (2026-12-21)

- **Facción:** `gatherBonus`, `buildSpeedBonus` (fracciones pasivas).
- **Equipo:** `family` (`spear|sword|projectile|shield|axe|blunt|siege|unarmed`); tipos de daño
  `slash|pierce|blunt` (+ `fire` reservado a efectos); `twoHanded` incompatible con escudo.
- **Tecnología:** `faction`, `requiresTech`, `unlocks` (equipo) o `effect`
  (`armorBonus|gatherMultiplier|damageMultiplier|rangedDamageMultiplier|speedBonus|sightBonus|abilityBonus|siegeDamageMultiplier|buildSpeedBonus|upkeepReduction`) + `effectValue`.
- **Edificio:** `requiresTech`, `requiresCoast`, `buildsShipsOnCoast`, `isWall`, `isGate`,
  `isTrap`, `trapDamage`, `trapRadius`, `fireVulnerable`, `auraEnemySlow`, `auraHealPerSecond`
  (además de `auraRadius`, `auraDamageMultiplier`).
- **Unidad:** `crewRequired`, `transportCapacity`, `isNaval`, `isStationary`, `isAnimal`,
  `woodPerShot`, `chargeDamage`, `splashDamage`, `splashRadius`, `deathSplashDamage`,
  `deathSplashRadius`, `canCrossWalls`, `captureable`.
- **Misión:** `weather` (`clear|rain|snow|dust`), `windX`, `windY`, `ais[]` (varias IA con
  `owner`, `composition`, `supportBuilding/supportUnits`, `siegeBuilding/siegeUnits`,
  `economicMode`, `difficulty`). Las misiones se registran en `MissionCatalog` (`File`, `Campaign`,
  `Order`) y nuevas misiones se generan con `tools/generate_campaigns.py`.
- **Perfil (`ProfileStore`):** añade `UiScale`, `ShowTutorialHints`, `AutoSaveOnVictory`,
  `PauseOnFocusLost` y `KeyBindings` (acción → nombre de `ConsoleKey`; catálogo en
  `KeyBindingCatalog`).
- **Guardado (`SaveStore`, versión 1):** archivo `{"Version":1,"Metadata":{…},"State":{…}}` con
  `SimWorld.CreateSaveState()/FromSave`; incluye jugadores, unidades (incluidas tripulación/
  pasajeros/estados/loadout), edificios (cola, `burnTime`, mejoras), nodos, cadáveres, visibilidad,
  peticiones de pathfinding, objetivos/triggers, contadores de bajas y estado de todas las IA.
- **Mapas propios:** `costa`, `desierto`, `llanura` e `islas` (36×28 / 32×24) junto al
  `desfiladero` 48×40 existente; cada uno con nodos `wood`/`gold`/`hunt` validados.
