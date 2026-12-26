# 01 — Analysis of the reference and translation to 2D

Sources studied:

<p align="center"><img src="screenshoots/02_faction_select.png" alt="Faction selector: Lacedaemonians, Persians and Egyptians." width="760"><br><sub>Faction selector: Lacedaemonians, Persians and Egyptians.</sub></p>


<p align="center"><img src="screenshoots/03_campaign_select.png" alt="Campaign and mission selector with progress and stars." width="760"><br><sub>Campaign and mission selector with progress and stars.</sub></p>


- **Original manual** (`original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`, 28 pages):
  «The Main Screen», «Units» (1. Unit control, 2. Battles, 3. Formations, 4. Unit producing,
  5. Heroes, 6. Siege weapons / War animals / Stationary weapons, 7. Ships, 8. Workers), «Controls»,
  and the faction chapters: **Sparta** (buildings, units and ships), **Persians** and **Egyptians**.
- **Documentary encyclopedia** (`original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`,
  48 pages, revised edition 20/12/2026): dossier with 46 sections on identity, modes,
  interface, controls, economy, buildings, units, equipment, combat, heroes, siege, animals,
  naval, environment, faction catalogs, campaigns (26 positions and 13 titles) and presentation/audio;
  it distinguishes manual evidence, screenshot evidence and external records, and marks what is undetermined (`ND`). The
  synthesis, the gap against our 2D version and the adjusted plan are in
  [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md).
- **Wikipedia article** provided by the user: fact sheet, game modes, resources and workers,
  combat, the three campaigns, development, legal dispute and **reception/reviews** (Metacritic 59,
  Eurogamer 4/10, GameSpot 6.3/10, IGN 5.8–6/10, GamesRadar 2/5).

> This document summarizes **how the original works** in order to extract mechanics and lessons. It is not a
> copy specification: our game is 2D and has its own content. At the end it states what is
> adopted now, what is adapted and what is discarded.

---

## 1. Game modes

| Original mode | Description | Our 2D adaptation |
|---|---|---|
| **Campaign** | 26 missions in total: 9 Egyptian, 8 Persian, 9 Spartan. Campaigns are independent of each other (playable in any order); within each one, missions are linear and unlock by completing the previous one. Primary objectives (sometimes sequential) and optional secondary objectives that grant troops or resources. | 3 campaigns of 3–5 missions initially (final goal: 9/8/9), with primary/secondary objectives and rewards, mission selection and persistent progress. Phase 4. |
| **Skirmish** | Choose a map and type: «No other players» (no opposition), «AI» (only against AI) or «Open» (mix of humans and AI). | Configurable skirmish: map, faction, 1–4 players, AI difficulty, no humans (0–N AIs). Phase 4. |
| **Multiplayer** | Up to 4 players via LAN or internet (GameSpy). | ✅ Implemented with `Alis.Extension.Network` (host/guest WebSocket rooms, synchronized lobby/chat and deterministic lockstep; `F6-01`). |

## 2. Resources, economy and workers

- **Three resources:** gold, wood and food. Gold and wood are spent on buildings, research,
  weaponry and war machines; food sustains the army and the workers.
- **Famine:** if food reaches zero, the health of all combat units drops
  progressively down to **10%** of their maximum.
- **Obtaining:** gold by building mines/refineries on deposits; wood by chopping down forests;
  food with buildings (farms, pens, oases) or by hunting animals.
- **Workers** (slaves in Egypt and Persia, helots in Sparta):
  - Recruited **one at a time** at the main building.
  - They build, repair, chop, extract gold, farm, hunt, collect weapons from the battlefield,
    build ships and machines and, if needed, fight.
  - **They occupy buildings** to make them work: farms and mines have a limited number of
    slots (e.g. Spartan farm 3; Persian refinery 3; Egyptian sieve 4; Egyptian oasis 4; Persian pen
    2). Surplus workers remain idle.
  - **They transport** resources from their source (mine, forest, farm) to the main building
    or a warehouse; there is no need to transport to construction sites, research workshops or manufacturing facilities.
  - The worker who builds an economic building is automatically assigned to it.
  - **Automations:** buttons so nearby workers automatically repair or collect weapons.
- **Warehouses per race:** Spartans need warehouses for all three resources; Egyptians and
  Persians only for food and wood (wood warehouse, food warehouse).

## 3. Buildings and roster of the original (manual summary)

### 3.1 Sparta (Sparta)

Buildings: **Acropolis** (main; upgraded to **Palace**), **Warehouse** (gold/wood), **Farm**
(3 helots), **Gold mine** (on deposit), **Barracks** (melee), **Archery range**
(Training Camp, archers), **Workshop** (researches weapons; 1–2 helots), **Forge**
(technologies and weapon upgrades; 1 helot), **Gymnasium** (flute players, mobilization/training
improvements and technologies), **Oracle** (Mysteries and their abilities), **Stables** (horses),
**Machine workshop** (chariots, battle chariots, siege tower, catapult), **Port** (bireme,
trireme, barge; naval research), **Wooden wall**, **Stone wall**,
**Stake trap**, **Stone trap**.

Units: **Helot** (worker), **Psiloi** (light unarmored, dedicated to ranged combat), **Spartiate**
(medium, melee and ranged), **Hoplite** (heavy, melee, spearhead of the army),
**Flute player** (support: morale/consistency), **Mystery** (support: healing and ranged vision),
**Leonidas** and heroes; **Chariot**, **Battle chariot**, **Siege tower**, **Catapult**;
**Horse** (mount for 1 rider); ships **Bireme** (light, 5 crew), **Trireme** (heavy,
onboard catapult, 10 warriors) and **Barge** (slow, roomy transport).

### 3.2 Persians (Persians)

Buildings: **Tachara** (main; slaves; upgraded to Palace), **Stud** (racers/horses),
**Armory** (researches weapons with slaves), **Camel pinfold** (upgraded to war animal
farm), **Drafting room** (research for ships and battering rams), **War animal farm**
(camels, elephants, war elephants), **Archery range**, **Fire altar** (aura;
upgraded to **Sanctuary** with greater aura), **Sheep pen** (2 slaves), **War school**
(melee), **Healer's hut**, **War house** (combat equipment: ladders, stationary shields and bows),
**Gold refinery** (3 slaves), **Foundries** (weapon and shield research), **Ritual hall**
(upgrade ceremonies and fire acolytes), **Ballista** (stationary siege tower that consumes wood per shot),
**Walls and traps**.

Units: **Slave**, **Kara Warrior** (light), **Noble** (medium), **Immortal** (heavy elite),
**Fire acolyte** (launches fire orbs), **Healer** (healing tents; hawk that reveals
an area), **Racer**, **Armored racer**, **Camel** (2 riders; can charge), **Elephant**
(2 ranged crew; charges; on death tramples nearby units), **War elephant**
(4 crew, armored), **Battering ram** (with shields protecting the operators), **Barge**,
**Light bireme** and **Heavy warship** (10 crew, onboard weapons). Persians
build ships **directly on the shore**, without a port.

### 3.3 Egyptians (Egyptians)

Buildings: **House of the Pharaoh** (main; upgraded to **Pharaoh's Palace**), **Wood
warehouse**, **Food warehouse**, **Gold sieve** (4 slaves), **Temple** (priests of Horus,
Anubis and Bast and their research), **House of arms** (weapon and shield research),
**Oasis** (4 slaves, food), **House of knowledge** (shield and damage upgrade; 1–2
slaves), **Stable** (horses and chariots), **Barracks** (melee), **Archery range**, **Assault
camp** (equipment: ladders, stationary bows and shields), **Siege workshop** (heavy
battle chariots, launching machines, battering rams), **Shipyard** (by the water: light, heavy ships
and barges), **Obelisk** (slows nearby enemies) and **walls/traps**.

Units: **Slave**, **Nubian mercenary** (light), **Mighty Nadsez** (medium), **Pharaoh's
Guard** (heavy), **Priest of Horus** (blinds; with research burns with fire), **Priest
of Anubis** (hooks; shout that reduces armor; with research poisons), **Priestess of
Bast** (heals; with research summons a panther), mountable **Horse**, **Heavy battle
chariot** (3 units: driver + 2 archers; charges), **Battering ram**, **Launching machine**
(area arrow rain), **Barge**, **Light ship** (5 crew, fast, can ram),
**Heavy ship** (10 crew, onboard weapons).

### 3.4 Equipment, unit design and loot (manual pp. 8–9)

- **3 slots per unit:** primary weapon, secondary weapon and shield (the shield depends on the
  chosen weapons).
- **Unit designer:** before training, equipment is chosen; cost and training time
  increase with equipment. The building where training takes place (barracks/war school versus
  archery range) determines which weapon is the **primary** one.
- **Research + single crafting:** each weapon/upgrade must be researched in one building and
  crafted in another; once done, it becomes available to all units without repeating the expense.
  Some weapons require prior technologies.
- **Weapons collected on the field:** workers collect weapons from the fallen and carry them to
  the main building. These weapons:
  - **do not** require research or crafting;
  - are better than the basic ones;
  - have a **limited quantity** (stock shown in the designer; green if available, red if
    depleted);
  - reduce the cost of the unit;
  - if depleted and the own version has not been researched, that equipment cannot be equipped.
- **Weapon switching in combat:** units with more than one weapon can switch between them.
- **Heroes:** more health and attack, golden glow, gain experience and levels; when leveling up
  choose **1 of 3 abilities** that remain active forever (e.g. Leonidas: +10% melee damage
  to normal troops). If a hero dies: in missions where they must survive, the mission is
  lost; in others they can be **revived** at the main building for a cost.
- **Machines, animals and stationary weapons:** crafted in specific buildings and requiring
  **operators** (a battering ram or catapult does not work alone). If the enemy operators are eliminated,
  the machine can be **captured**. Animals are not standalone units: a warrior mounts
  them (horse 1 rider, camel 2, elephant 2–4). Enemies can also capture
  yours.
- **Ships:** three classes (fast light ship, transport barge, heavy with catapult/weapons).
  Embarking/disembarking (only on flat beaches) and **boarding** (approach, damage, eliminate the
  crew and take the ship). They can be attacked with long-range machines or ram (taking
  damage themselves).
- **Stationary weapons:** ballistae, stationary shields and bows, siege ladders in the
  «Warfare House» / «Assault Camp»; they require setup/teardown and protection.

## 4. Combat, stances and formations

- **Stances** (chosen in the orders menu; **Defensive** by default):
  - **Aggressive:** attacks on detection and pursues the enemy without limit.
  - **Defensive:** attacks on detection, but pursues only within a radius and returns to its
    formation.
  - **Hold position:** defends its position and does not pursue.
  - **Passive:** does not attack unless attacked first.
- **Formations:** line, column and free.
- **Orders:** attack (click the «Attack» icon and then click the target), move, patrol, stop,
  collect weapons, repair, stances, formation changes and race-specific orders.
- **Heroes and support:** active abilities and auras; healers/healing tents; priests that
  blind, burn, poison, reduce armor or summon animals; building auras (Fire
  altar/Sanctuary) and unit auras (Flute player, Mysteries).
- **Walls and siege:** wooden walls (weak to fire) and stone; traps; siege towers with
  ladders; catapults and battering rams to knock down fortifications.

## 5. Interface and controls of the original (manual pp. 7–14)

- **Main screen:** minimap (unexplored areas in black, unit and
  building markers, objectives in yellow, events in intermittent green, attacks in red), portrait of the
  selected character, selection panel (unit/building), orders panel, resources,
  clickable news/events (they take you to the event location), heroes accessible with one click, idle
  worker warning, army groups at the top.
- **Selection:** left click; drag for a box; double click or Ctrl+click = same type;
  Shift+click = add/remove; Ctrl+Shift+click = add same type; Ctrl+1…9 = create group;
  1…9 = select group; **Alt** = show health bars for everything.
- **Camera:** arrows, middle button, wheel (zoom), Home/End (zoom), Ins/PgUp (rotate), Ctrl+MMB
  (rotate). *(In 2D there will be no camera rotation; see §7.)*
- **Building placement:** ghost that turns red if it does not fit; the wheel rotates it before
  placing.
- **Other:** rally point per building marked with a pennant; health bars and states.

## 6. Original campaigns (plot summary, without copying text)

- **Egypt (485–… BC):** Egypt under Persian rule; Xerxes sends Megabizus; Inaros (grandson of the
  last pharaoh) rebels after the destruction of his village and the capture of his beloved; he defeats a
  Persian camp, recruits Nubians on the Nile and Libyans, allies with Leonidas and takes Memphis.
- **Persia:** Xerxes secures the throne with the help of Demaratus and Mardonius, quells the Egyptian rebellion,
  invades India, and clashes with Greece: Thermopylae, Salamis and Plataea; Xerxes dies drowned.
- **Sparta:** Leonidas defends Thermopylae with a small force; his nephew Pausanias hesitates, and
  Leonidas tells him his own story (the exile of Demaratus, the rebellion of Helos, the betrayal and
  the siege of Sparta). After the death of Leonidas, Pausanias leads the Greeks at Salamis and
  Plataea.

These plots serve as **historical inspiration** for our 2D missions; the texts, dialogues and
specific characters will be written anew (and with their own arcs).

## 7. Translation to a 2D game

Our game is **2D**: top-down orthographic projection, tile grid, sprites, depth
sorting (Y-sort) and layers. Each system of the original is adapted as follows:

| Original system | Original (3D) | Our 2D version |
|---|---|---|
| Map | 3D terrain with elevation changes | Tile grid 48×40 or larger: `#` rock, `~` water, `.` grass, `,` dirt, `f` forest floor. One tile = one world unit = 32 px of art. |
| Camera | Orbital with rotation and elevation | Top-down with pan (WASD/arrows/middle drag), **cursor-anchored zoom** and map bounds. No rotation (optional Phase 4: 4 fixed orientations). |
| Selection | 3D raycast | Screen point → simulation coordinates; selection by distance/rectangle and by footprint cell. |
| Buildings | 3D models, free rotation | `w×h` tile sprites centered on their footprint; green/red ghost; grid placement (no rotation in v1; 2 optional orientations). |
| Units | Models with 3D animation | 2D 32 px (1 tile) sprites with horizontal flip according to orientation; frame animation (idle/walk/attack/…) in Phase 4–5; for now procedural tilt/lunge. |
| Mounts and machines | 3D animals/vehicles with passengers | 2D sprites with crew slots: the unit "drives" a mount/machine drawn beneath it; when the operators die the machine is left empty and capturable. |
| Projectiles | 3D physics / parabola | Arrows as a rotated sprite traveling in a straight 2D line for 0.08–0.45 s; catapult stones with a parabola simulated on screen (vertical offset `-h·4t(1−t)`). Damage is instant on firing or on impact (decision in `04-arquitectura-tecnica.md`). |
| Walls, gates, ladders | Walkable 3D geometry | Walls = 1-cell buildings that block the grid; gates = cell traversable for the owner; ladders/towers = machines that allow crossing walls; all validated in `MapGrid`. |
| Naval | 3D water with buoyancy | Water is a terrain type; ships and barges move through water cells with their own cost/pathfinding; embark when stepping on the shore. |
| Fog of war | Volumetric | 2D per-player visibility grid (3 states: unknown / explored / visible); sprites and enemy units are hidden outside sight; dark cell overlay on screen and minimap. |
| Hunting | 3D animals with AI | 2D hunting nodes (deer/boars) with a food amount; the worker approaches and "hunts" as one more node (equivalent to chopping wood). |
| Siege engines and area projectiles | Physics | Area of effect as a 2D circle over the grid; 2D game physics uses `Alis.Core.Physic` (no 3D physics). |
| Effects (fire, poison, healing) | 3D particles | 2D overlays: semi-transparent colored sprite/aura, icon over the unit and bars; no dynamic lighting. |
| Minimap | 3D render to texture | 2D grid drawn with `UiBatch` (queue of rectangles per terrain + unit/building points + camera rectangle + fog). |
| Lighting/shadows | AWE engine (bloom, bump, etc.) | Simple 2D shadow under sprites (semi-transparent ellipse generated or included in the sprite), no lighting shaders. |

**Projection decision:** top-down orthographic on a grid (not isometric) because the engine draws
axis-aligned quads and sorts by `Depth`; a 2:1 isometric view would be possible later with
diamond sprites and a draw offset, but it multiplies the art and selection rules. It is left
as a future aesthetic option (see `08-riesgos-y-decisiones.md`, D-02).

## 8. Lessons from reviews of the original (what to avoid)

| Criticism received (Wikipedia/reviews) | Our design response |
|---|---|
| **Slow pacing**: resource production and construction/research/training times too long (IGN, GamesRadar, Eurogamer). | Short times (unit 9–22 s, buildings 8–18 s, technologies 14–20 s), speeds 1×/2×/4×, queues and automatic assignment. Goal: action in the first minute. |
| **Strategy-free combat**: «mass, mindless brawls», everything is resolved by amassing units (IGN, Eurogamer). | Real damage matrix (slashing/piercing/blunt), stances with consequences, formations, auras, hero ability with radius/duration, siege with ×3.5 bonus. Tests demonstrating that composition and orders change the outcome. |
| **Tedious and outdated micromanagement** (GamesRadar). | Workers with auto-assignment when building, optional auto-looting, production queues, rally point, clear building upgrades. Depth comes from decisions, not repeated clicks. |
| **Little originality / generic** (GameSpot, IGN, GamesRadar). | Own identity: readable top-down 2D, original content and texts, focus on management clarity + tactics; the sample also serves as a showcase for the Alis engine. |
| **Poor narrative, voices and script** (all reviews). | No voices: brief text dialogues with a 2D portrait and clear objectives; own, sober script. |
| **Very linear missions** (Eurogamer). | Primary/secondary objectives with rewards, varied triggers (waves, zones, timers, escorts) and configurable skirmish. |
| **High/unfair difficulty** (GameSpot). | AI difficulties (easy/normal/hard), wave warnings with countdown, clear attack and famine alerts. |

## 9. Coverage matrix reference → our game (updated 2026-12-20)

Legend: ✅ implemented · 🟡 partial · ⬜ pending. Details of each gap, with tasks and implementation
order, are in [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md).

| Original system | Current 2D status |
|---|---|
| 3 resources + upkeep + famine at 10% | ✅ |
| Workers recruited one by one at the main center | ✅ (helot/slave/Nubian) |
| Buildings that require workers; 2 speed up workshops | ✅ (workshops require 1–2) |
| Wood transport and loot collection at the center | ✅ wood/loot; 🟡 gold/food directly to the warehouse |
| Warehouses per race (Sparta 3 resources; Persia/Egypt separate wood/food) | ⬜ |
| Slots per race (farm 3, pen 2, oasis 4, refinery 3, sieve 4) | 🟡 (farm 2 and sieve 3 to fix; rest OK) |
| Repair / hunt / auto-repair / auto-collect | ✅ (building repair; machines missing) |
| Unit designer with variable cost/time, 3 slots and stock | ✅; ⬜ loot sale and two-handed weapons |
| Research + craft once + equip | ✅ |
| Weapon loot with limited stock and researched fallback | ✅ |
| Stances (4) and formations (3) | ✅ |
| Heroes with XP, levels and abilities | 🟡 (current level 5 vs. documented 6; 3-level veterans missing) |
| Revive heroes and defeat due to required hero | ✅ |
| Support units (Mystery, Flute player, Healer, Acolyte, Horus, Anubis, Bast) | ✅ mechanics; 🟡 reassign Mystery/Healer/Acolyte to their documented faction |
| States and area abilities | ✅ |
| Siege machines with crew and capture | 🟡 (ram as a unit without crew; catapult, tower, chariot, launching machine missing) |
| Mount and capture animals (horse, racer, camel, elephant...) | ✅ |
| Stationary weaponry (ballista, shields, bows, ladders) | ✅ |
| Walls, gates, traps | ✅ |
| Naval, embark and boarding | ✅ |
| 2D fog of war | ✅ |
| 3 playable factions | ✅ (Lacedaemonians, Persians, Egyptians; building/class catalog still partial) |
| Campaigns and progression (26 documented positions) | 🟡 (3 missions on one map; completed profile) |
| Configurable skirmish and difficulty | ⬜ |
| Original-style HUD (minimap with markers, cancellable queue, groups, Alt, clickable notifications, feedback) | ✅ (portrait/icons, F12, Shift queue, patrol and audio integrated) |
| Screens: main menu, loading, options, credits, results | ✅ (full clone with own procedural art; see `12-interfaz-original.md`) |
| Save/load and persistent options | 🟡 (JSON profile of language/mission/completed/volumes; game save missing) |
| Audio and music | ✅ (289 own WAVs: adaptive music, 3 ambiences, 70 SFX, 206 voices; `Alis.Core.Audio` + persistent options; see `13-audio.md`) |
| 2D animations and effects | 🟡 (static sprites, markers/projectiles; frames and effects missing) |
| Multiplayer and editor/mods | 🟡 Networked multiplayer ✅ (`F6-01`); editor/mods pending (`F6-02`…`F6-04`) |
