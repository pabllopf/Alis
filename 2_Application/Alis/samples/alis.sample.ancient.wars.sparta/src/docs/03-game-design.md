# 03 — Game design (2D GDD)

> **Validity (20/12/2026):** this GDD began as the initial Phase 0–3 design; some tables and
> states in sections 2–13 have fallen behind the current code. The **real state** is in
> [`02-current-status.md`](02-current-status.md), the **detailed gap versus the original** is in
> [`11-encyclopedia-and-gap.md`](11-encyclopedia-and-gap.md), and the design corrections
> provided by the documentary Encyclopedia are in **annex 14** at the end of this document (which
> takes precedence over specific details in the preceding sections).
> Legend: ✅ already implemented · 🟡 partial · ⬜ planned. Numbers marked as
> "proposal" are starting points for balancing; implemented values live in
> `Assets/Data/gamedata.json`.

<p align="center"><img src="screenshoots/14_gameplay_combat.png" alt="Combat with formations, stances and abilities." width="760"><br><sub>Combat with formations, stances and abilities.</sub></p>


<p align="center"><img src="screenshoots/20_gameplay_unit_designer.png" alt="Unit designer with loadout, cost and loot stock." width="760"><br><sub>Unit designer with loadout, cost and loot stock.</sub></p>


## 1. Game loop

1. **Recruit** workers in the main building.
2. **Gather** gold (mines on deposits), wood (chopping trees) and food (farms and
   hunting animals by ecosystem) and carry it to the Acropolis/warehouses.
3. **Build** economic and military buildings; production buildings need workers
   inside.
4. **Research** technologies and **craft** equipment once; the equipment becomes available to
   the whole army. Alternative: **loot** equipment from corpses.
5. **Train and equip** soldiers (3 classes × 3 slots) and heroes.
6. **Form** the army, choose a stance/formation and **fight** to complete objectives.
7. **Win** by completing the primary objectives; secondary ones give rewards.

## 2. Resources and economy

| Resource | Obtainment | Design notes | State |
|---|---|---|---|
| **Gold** | Mine on a deposit (1×1); workers inside produce +0.55/s each (3 slots). | In the original each race has its building (mine/refinery/sieve). | ✅ Lacedaemonians |
| **Wood** | Helots chop trees (node with 70 wood), carry 10 and unload at the Acropolis/warehouse. | Any number of workers can be sent. | ✅ |
| **Food** | Farms (2×2, 2 slots, +0.95/s per worker). Hunting native fauna by ecosystem (deer, ibex, boar, gazelle, oryx, ostrich) that roams and flees across the map. | The hunter chases the prey; the animal stops when cornered and its meat is taken to the depot. | ✅ farm · ✅ hunting |
| **Storage** | Base capacity 200 per resource + 200 from the Acropolis + 150 per warehouse. | Original: Spartans need a warehouse for all 3 resources; Egyptians/Persians have separate wood and food warehouses. | ✅ global · ⬜ per race |
| **Upkeep** | Each unit consumes food per minute (`upkeep` fields). | | ✅ |
| **Starvation** | If food reaches 0 for >6 s, health drops by 2 % of maximum per second down to 10 %. When food returns the warning clears; health does not regenerate on its own. | Same as the original (10 % floor). | ✅ |
| **Population cap** | Acropolis +25; units and the queue consume population. | Future: buildings that expand the cap. | ✅ |

Starting mission figures: 140 gold, 190 wood, 230 food (cap 400 with the Acropolis).

## 3. Workers

- **Helots** (Lacedaemonians; Slaves in Persians/Egyptians): 50 food, 9 s, 1 population, 70
  health, speed 3.0, sight 5, upkeep 2/min, carry 10, gathering 0.8/s, building 1.0.
  Trained **one at a time** at the Acropolis. ✅
- **Tasks:** chopping (✅), building/finishing works (✅), working on a farm/mine (✅), looting
  corpses (✅), **repairing** buildings and machines (⬜), **hunting** (✅: they chase animals by
  ecosystem, corner them and collect meat), **operating siege machines
  and moving them** (⬜), **picking up weapons and taking them to the main building** (🟡: today looting adds the
  equipment to the global inventory), **building ships** (⬜), **fighting** (⬜: today they do not fight),
  **auto-repair / auto-gather** (⬜; auto-looting exists ✅).
- **Assignment:** when placing a construction the nearest idle helot goes automatically (≤14 tiles); the
  rest are assigned by right-clicking the construction/farm/mine. Farm (2) and mine (3) slots
  are limited; in Phase 4 they will be per race (original: Spartan farm 3, Persian refinery 3,
  Egyptian sieve 4, Egyptian oasis 4, Persian sheepfold 2).
- **Future upgrade (Phase 4):** one worker per research/crafting building (or 2 to
  speed it up).

## 4. Buildings

State: ✅ in the game · 🟡 exists but part of the design is missing · ⬜ planned (Phase 4).

### 4.1 Lacedaemonians

| Building | Cost (gold/wood) | Time | Footprint | Slots / function | State |
|---|---|---|---|---|---|
| **Acropolis** (→ Palace) | initial | — | 4×4 | Trains helot, Leonidas, flute player; dropoff; +200 storage; +25 pop. | ✅ · ⬜ upgrade to Palace |
| **Warehouse** | 40 wood | 8 s | 2×2 | +150 storage; dropoff | 🟡 (in the original there are separate gold and wood warehouses) |
| **Farm** | 50 wood | 10 s | 2×2 | 2 slots (original 3); +0.95 food/s per helot | ✅ |
| **Gold Mine** | 60 wood | 12 s | 1×1 on deposit | 3 slots; +0.55 gold/s per helot | ✅ |
| **Barracks** | 70 wood + 20 gold | 14 s | 3×3 | Trains psilos, perioikos and hoplite with melee weapon | ✅ |
| **Archery Range** | 70 wood + 20 gold | 14 s | 3×3 | Trains the 3 classes as archers (requires bow available) | ✅ |
| **Workshop** | 90 wood + 40 gold | 16 s | 3×3 | Researches the 5 technologies and crafts researched equipment | 🟡 (in the original Weapon Workshop + Forge + 1–2 workers; today it requires no worker) |
| **Siege Workshop** | 100 wood + 50 gold | 18 s | 3×3 | Trains battering ram | 🟡 (chariot, battle chariot, siege tower, catapult are missing) |
| **Gymnasium** | proposal | | 2×2 | Flute players, support upgrades | ⬜ |
| **Oracle** | proposal | | 2×2 | Mysteries (healer/seer) | ⬜ |
| **Stables** | proposal | | 2×2 | Horse breeding | ⬜ |
| **Harbor** | proposal, next to water | | 3×3 | Bireme, trireme, barge; naval research | ⬜ |
| **Wooden / stone wall**, **traps** | proposal | | 1×1 | Grid blocking / damage | ⬜ |
| **Palace** (Acropolis upgrade) | proposal | | 4×4 | New buildings, units and research | ⬜ |

### 4.2 Persians (playable base implemented; documented catalog pending)

| Building | Function (per manual) | State |
|---|---|---|
| **Tachara** (→ Palace) | Main building; slaves; dropoff for everything | 🟡 (only objective building; no slave training) |
| **Persian Barracks** | Trains spearman/immortal/archer (today) | 🟡 (in the original: melee War School + Archery Range) |
| **Gold Refinery** | 3 slaves extract gold | ⬜ |
| **Sheepfold** | 2 slaves produce food | ⬜ |
| **Armory** | Researches weapons (with a slave) | ⬜ |
| **Foundries** | Weapon and shield upgrades | ⬜ |
| **Drafting Room** | Research for ships and battering rams | ⬜ |
| **Ritual Hall** | Fire acolytes; upgrade ceremonies | ⬜ |
| **Fire Altar** (→ Sanctuary) | Upgrade aura for nearby warriors | ⬜ |
| **Camel Pinfold** (→ War Animal Farm) | Camels, elephants, war elephants | ⬜ |
| **Stud** | Racers / horses | ⬜ |
| **Healer's Hut** | Healers | ⬜ |
| **War House** | Equipment: ladders, shields and stationary bows | ⬜ |
| **Ballista** | Stationary tower that consumes wood | ⬜ |
| **Walls and traps** | Defense | ⬜ |

### 4.3 Egyptians (playable base implemented; documented catalog pending)

| Building | Function | State |
|---|---|---|
| **House of the Pharaoh** (→ Palace of the Pharaoh) | Main building; slaves; dropoff | ⬜ |
| **Wood Warehouse / Food Warehouse** | Separate warehouses | ⬜ |
| **Gold Sieve** | 4 slaves extract gold | ⬜ |
| **Oasis** | 4 slaves produce food | ⬜ |
| **Temple** | Horus, Anubis and Bast + research | ⬜ |
| **House of Weapons** | Researches weapons and shields | ⬜ |
| **House of Knowledge** | Upgrades shields and damage | ⬜ |
| **Stable** | Horses and chariots | ⬜ |
| **Barracks / Archery Range** | Melee / ranged training | ⬜ |
| **Assault Camp** | Siege equipment (ladders, stationary bows/shields) | ⬜ |
| **Siege Workshop** | Heavy battle chariot, launching machine, battering ram | ⬜ |
| **Shipyard** | Ships (next to water) | ⬜ |
| **Obelisk** | Slows nearby enemies | ⬜ |

Common building rules: grid footprint, terrain/occupancy validation, progressive construction
with workers, health and armor, technology requirements, destruction → rubble. In Phase 4:
**construction requirements** (some buildings require another building or a technology), **upgrades**
(Acropolis→Palace, altar→sanctuary, etc.) and **gates/walls** that modify the grid.

## 5. Units

### 5.1 Base classes (3 per faction)

| Class | Role | Lacedaemonians | Persians | Egyptians |
|---|---|---|---|---|
| **Light** | Fast, cheap, low armor; good as archer or skirmisher | Psilos ✅ | Kara Warrior ⬜ | Nubian Mercenary ⬜ |
| **Medium** | Balanced melee/ranged | Perioikos ✅ | Noble ⬜ (today `lancero_persa` 🟡) | Mighty Nadsez ⬜ |
| **Heavy** | Slow, very tough shield wall | Hoplite ✅ | Immortal ✅ | Pharaoh's Guard ⬜ |

All classes can be trained as melee (barracks) or as archers (archery range)
and customized with equipment. Current stats for the Lacedaemonian classes: psilos (80 health, speed 3.1,
armor 0, light), perioikos (120, 2.7, 0.05, medium), hoplite (175, 2.35, 0.10, heavy). Costs and
times in `gamedata.json` (45/15 food/gold 11 s; 60/25 15 s; 80/35 20 s).

### 5.2 Heroes

- **Leonidas** (Lacedaemonians) ✅: 330 health, speed 2.8, heavy armor 0.12, 2 population,
  35 s, unique. Active ability **Rally!**: +30 % damage to allied soldiers within 6 tiles
  for 10 s, 45 s cooldown. Gains XP by fighting and levels up to level 5 (+30 max health and +10 % damage
  per level).
- **Phase 4 plan (faithful to the original):** when leveling up the hero offers **choosing 1 of 3
  abilities** that become active; heroes can be **revived** at the main building for a
  cost if the mission does not require them to survive; heroes per faction: Xerxes, Mardonius, Demaratus
  (Persians), Inaros, Megabizus (Egyptians)… with their own perks. Missions with "if the hero dies, defeat".

### 5.3 Support units

| Faction | Unit | Abilities (original) | State |
|---|---|---|---|
| Lacedaemonians | **Flute Player** | Morale aura: +20 % damage to allied soldiers within 5.5 tiles | ✅ |
| Lacedaemonians | **Mystery** (priestess) | Heals wounded units; vision through fog; upgrades at the Oracle | ⬜ |
| Persians | **Fire Acolyte** | Throws fire orbs at range (area damage); research at Ritual Hall | ⬜ |
| Persians | **Healer** | Places healing tents on the field; hawk that reveals fog | ⬜ |
| Egyptians | **Priest of Horus** | Blinds enemies; with research, burning fire breath | ⬜ |
| Egyptians | **Priest of Anubis** | Strikes with hooks; shout that reduces armor; with research, poison | ⬜ |
| Egyptians | **Priestess of Bast** | Heals allies; with research, summons a panther | ⬜ |

### 5.4 Siege machines, stationary weapons and mounts

| Element | Original rules | Our 2D plan | State |
|---|---|---|---|
| **Battering Ram** | Siege vehicle with shields that protect the operators; needs operators; capturable | Already exists as an autonomous siege unit (Lacedaemonians). Phase 4: requires crew and can be captured | 🟡 |
| **Catapult / launching machine** | Throws stones or a rain of arrows in an area; requires 2 operators (one moves/operates it) | 2D projectile with parabola and area damage | ⬜ |
| **Siege Tower** | Lets infantry cross walls; 2 operators, 4 passengers | Machine that lets units cross walls; large 2D sprites | ⬜ |
| **Chariot / battle chariot** | Fast, 1 driver + 1–2 ranged warriors; rams with self-damage | 2D vehicle with passengers | ⬜ |
| **Ballista / stationary weapons** | Ballistas, shields and stationary bows; mount/dismount; consume wood per shot | Fixed or transportable building/entity that shoots | ⬜ |
| **Siege ladders** | Equipment to cross walls | Assault equipment item | ⬜ |
| **Animals** | Horse (1), camel (2), elephant (2), war elephant (4); ram; when an elephant dies it damages nearby units | "Mount" entities with slots; a warrior right-clicks to mount; capturable | ⬜ |
| **Loot weapons** | Equipment from the fallen, with limited stock | See §6 | 🟡 |

### 5.5 Hunting animals by ecosystem

- **Native species:** `deer`, `ibex`, `boar`, `gazelle`,
  `oryx` and `ostrich`. `AnimalSpecies.EcosystemFor` classifies each map
  (`highlands`, `desert`, `nile`, `wetlands`, `coast`, `islands`, `forest`, `plains`) by
  `mapId`, climate and terrain mix; each `hunt` node receives a deterministic native species and
  biomes mix at least two species.
- **Movement:** each animal has a territory (`Home`, radius 13 tiles), alternates grazing and
  deterministic random wandering (radius 8) across walkable cells with path checking
  (`IsAnimalPathClear`) and obstacle avoidance, and updates its map cell/occupancy; if a
  worker or soldier approaches (≤4.8 tiles) it flees farther and faster, and when cornered
  (≤2.25) it stops so it can be hunted. `UpdateAnimals` runs every tick at 30 Hz and
  its state travels in saves and `SimHash`.
- **Hunting:** the worker chases the animal if it moves more than 1.75 tiles away, skins it
  while in range and returns the meat to the depot; when the node is exhausted the animal
  disappears and frees its cell. Visual scale 64×48 per species (`p_animal_<id>.bmp` and a 4-frame
  sheet `p_animal_<id>_sheet.bmp`), with horizontal mirroring according to `Facing` and a matching soft shadow.

### 5.6 Ships (Phase 4)

| Ship | Crew / function | Available at |
|---|---|---|
| **Bireme / light ship** | 5 crew, fast, no onboard weapons, can ram (with self-damage) and board | Harbor (Lacedaemonians/Egyptians) or directly on the shore (Persians) |
| **Trireme / heavy ship** | 10 crew, catapult/onboard weapons | Harbor / shore |
| **Barge** | Slow, spacious transport for troops, animals and machines | Harbor / shore |

Rules: water is terrain walkable only for ships; embark/disembark with right-click
(only on flat shores); **boarding** when approaching a damaged enemy ship and eliminating its
crew to capture it; ships are built at the harbor (or on the shore for Persians) and
can be attacked with long-range machines.

## 6. Equipment and unit designer

### 6.1 Rules (design target)

- **Three slots:** primary, secondary, shield. The **training building** determines the
  primary weapon: barracks/war school → the class's default melee weapon; archery range →
  bow (the best available ranged weapon).
- **Restrictions:** a ranged weapon as **primary** prevents carrying a shield; a weapon cannot
  occupy both slots; the shield depends on the weapon combination; only some classes can
  equip weapons/shields (workers and support no; battering ram neither).
- **Combat switching:** a unit with a secondary weapon automatically chooses the suitable one according to
  distance (and a manual switch button can be added).
- **Research + single crafting:** a technology unlocks the piece; it is crafted once in
  the workshop (one-time cost and time) and becomes available to all units. The starting
  pieces (short spear, sword, spear, bow, pelta, aspis) are available from the start.
- **Variable cost:** the cost/time to train a unit depends on the chosen equipment (more equipment
  = more expensive/slower). ✅
- **Unit designer (UI):** before training you choose class + equipment in a window with the
  three slots and the list of available equipment, with total cost and stock. ✅
- **Retraining with cost and time:** an already trained unit **does not change equipment for free**.
  From the selection panel the same designer opens in retraining mode: choosing a different loadout
  immediately charges the resources and loot stock for each unit in the group (all or
  nothing) and locks it in `UnitState.Retraining` for a time proportional to the change. While
  retraining it stays immobile, ignores orders and does not fight, but can still be attacked and can
  die; the new loadout is only applied when the timer finishes. Requires a completed own
  building that trains that class (barracks/school for melee, archery range for
  archers). ✅
- **Visual identification:** each equipment piece has a **unique representative icon**
  (`ui_i_equip_<id>.bmp`) visible in the selection panel, the designer/retraining rows,
  the workshop and the wiki, and each weapon/shield has its own **directional animation sheet**
  (`e_<id>_sheet.bmp`) composited onto the unit according to its live loadout (different attack for
  spear, sword, axes, bows, dual swords, shields, etc.). ✅
- **Weapon loot (Phase 4):** weapons from the fallen are collected (today they unlock
  globally and for free 🟡). The target faithful to the original is a **limited stock per piece** (e.g.
  "axe ×3"), which makes the unit cheaper and does not require research, and is depleted; if it is depleted and not
  researched, it cannot be equipped (shown in red). Workers carry the loot to the
  main building.

### 6.2 Current equipment catalog

| Equipment | Type | Damage | Damage type | Range | Cd | Vs building | Notes |
|---|---|---|---|---|---|---|---|
| Fists (`fists`, hidden) | weapon | 4 | piercing | 0.9 | 1.2 | 0.1 | Workers/support only |
| Short Spear | weapon | 12 | piercing | 1.05 | 1.1 | 0.4 | Starting (psilos) |
| Sword (xiphos) | weapon | 14 | slashing | 0.95 | 1.0 | 0.4 | Starting (Spartiate/Leonidas) |
| Long Spear (dory) | weapon | 16 | piercing | 1.35 | 1.25 | 0.45 | Starting (hoplite) |
| Short Bow | weapon | 11 | piercing | 5.5 | 1.6 | 0.15 | Starting, ranged, no shield |
| War Axe | weapon | 19 | blunt | 0.95 | 1.5 | 0.8 | Requires `axe_forge`; craft 35 gold + 25 wood, 12 s |
| Long Bow | weapon | 15 | piercing | 6.5 | 1.65 | 0.15 | Requires `long_bow`; craft 30 gold + 40 wood, 14 s |
| Ram (hidden) | weapon | 55 | blunt | 1.7 | 2.5 | 3.5 | `battering_ram` unit only |
| Pelta | shield | — | — | — | — | — | +0.06 armor, starting |
| Aspis | shield | — | — | — | — | — | +0.14 armor, starting |

**Damage matrix** (multiplier by damage type × target armor class):

| Damage \ Armor | Light | Medium | Heavy |
|---|---|---|---|
| **Slashing** (sword) | 1.5 | 1.0 | 0.75 |
| **Piercing** (spear, bow) | 0.75 | 1.5 | 1.0 |
| **Blunt** (axe, ram) | 1.0 | 0.75 | 1.5 |

Damage = weapon damage × multiplier × (1 − effective armor) × attacker multipliers
(technologies, aura, buffs, hero level), minimum 1. Effective armor = base armor + shield +
technology, cap 75 %. Against buildings: damage × `vsBuilding` × (1 − building armor).

### 6.3 Current technologies (Workshop)

| Technology | Cost | Time | Effect |
|---|---|---|---|
| Axe Forge | 40 gold, 25 wood | 14 s | Unlocks crafting of `war_axe` |
| Long Bow | 45 gold, 35 wood | 16 s | Unlocks crafting of `long_bow` |
| Bronze Cuirass | 60 gold, 20 wood | 18 s | +8 % armor for all units |
| Campaign Logistics | 50 gold, 40 wood | 16 s | +15 % worker gathering and production |
| Spartan Discipline | 70 gold, 30 wood | 20 s | +10 % damage for all units |

Phase 4: prerequisites between technologies, more technologies per faction (class upgrades such as
"Sharpshooting", "Dual-sword Combat", "Strength of Nile", mobilization, navigation, siege upgrades,
etc.) and building upgrades.

## 7. Combat

- **Stances** (Defensive by default): Aggressive (chases without limit), Defensive (chases up to
  6 tiles from its anchor and returns), Hold Position (does not chase; only what is in range),
  Passive (does not initiate; responds if attacked). ✅
- **Group formations:** Line (up to 8 per row, then wraps), Column (behind the destination),
  Free (all to the point). Mixed selections are ordered by rank: melee and animals
  in front, archers/ranged units, artillery/siege and heroes/helots at the end. Holding
  right-click on the ground previews the slots and lets you orient the formation with the mouse
  before releasing. The combat stance is applied to all selected units. ✅
- **Auto-acquisition:** every 0.2 s within sight radius (`sight`); the battering ram prioritizes
  buildings. ✅
- **Buffs/states:** flute player aura, hero Rally. Phase 4: healing, blindness, burn,
  poison, armor reduction, slowing (Obelisk), building auras (Altar/Sanctuary),
  summons (panther) and **area damage** from catapults/launching machines.
- **Fortification siege (Phase 4):** wooden walls (weak to fire) and stone; gates;
  ladders and towers to cross; traps (stakes/stone). When attacking any building or wall,
  units throw a fire torch: the structure burns, loses health gradually while
  not repaired and is shown with fire/smoke; when a worker arrives to repair it the flames are smothered
  and it regains health with wood.
- **Construction progression:** the helots' palette shows all of the faction's
  constructions with their unique icon: first the unlocked ones and then the locked ones
  dimmed with a `LOCK` label and their requirements in the tooltip (without allowing clicks). They
  unlock by completing prerequisite buildings (barracks → siege workshop,
  workshop → forge, stone wall → gate/trap, etc.) or by researching technology upgrades
  (`discipline` → arena, `spartiate_mobilization` → gymnasium, etc.) and by upgrading the main seat
  or altars (`palace`, `sanctuary`, `palace_of_the_pharaoh`). Each construction has a unique
  icon in the palette and on the cursor.
- **Crew and capture (Phase 4):** machines need operators (e.g. catapult 2, battering ram
  with operators protected by shields); without operators they do not work; if the enemy
  operators die, the machine can be crewed by the player. Same for animals and ships.
- **Death and corpses:** non-worker, non-siege military units leave a corpse with their
  loadout; corpses can be looted and expire after 90 s. Fallen heroes: alert; Phase 4:
  revive.
- **Victory/defeat conditions:** per mission (`DestroyAll`, `CollectResource`,
  `ProtectBuilding`; Phase 4: `KillHero`, `SurviveTime`, `Escort`, `CaptureArea`, triggers).

## 8. Fog of war and vision (Phase 4)

- **2D visibility grid per player** with three states: unknown (black), explored (gray,
  no enemy units visible) and visible (color).
- Each unit/building provides a sight radius (`sight`/building vision); support units
  can expand or see through the fog (Mysteries, Healers with hawk).
- Render: cell-based darkening overlay in the world (or mask texture) and minimap with
  black/gray zones. Enemy units outside sight are not drawn and cannot be
  selected; explored structures are remembered.
- Impact on simulation: acquiring enemy targets requires visibility; the AI
  remembers explored positions with hysteresis.

## 9. Missions, campaigns and modes

- **Mission structure (`MissionDef`):** map, nodes, players, starting buildings/units,
  objectives (primary/secondary with reward) and AI configuration. Validated on load. ✅
- **Current objectives:** `DestroyAll`, `CollectResource`, `ProtectBuilding`. ✅
- **Phase 4 expansion:** triggers by time/zone/death/construction/objective with actions
  (wave, message/dialogue with portrait, reward, new objective, victory/defeat), sequential
  objectives, `KillHero`, `SurviveTime`, `Escort`, `CaptureArea`.
- **Campaigns (v1.0):** 3 campaigns independent of each other (Egypt, Persia, Sparta), **4 playable missions each (12 total)** across 5 own maps and with sequential unlocking; originally planned design:
- **Campaigns (base design):** 3 campaigns independent of each other (Egypt, Persia, Sparta), linear within themselves:
  - **Minimum v1.0 plan:** 3–5 missions per faction (9–15 total).
  - **Final goal:** 9 Egyptian, 8 Persian, 9 Spartan (26, like the original).
  - Historical inspiration: Inaros' Egyptian rebellion; the rise of Xerxes, Thermopylae, Salamis and
    Plataea; Leonidas' defense and Pausanias' leadership. Own texts and dialogues.
  - **Persistent progress:** unlocked missions, results, profile (campaign gold/medals).
- **Skirmish:** choose map, faction, number of opponents (AI/human), difficulty and type ("no
  opponents", "AI only", "open"). Each participant (player or AI) starts with workers and
  basic soldiers plus a showcase group: 1 horse of their faction with rider, 1 special
  mount (battle chariot / war elephant / Egyptian heavy chariot) with its riders and its
  driver when needed, and 1 siege machine with crew. Each base has its own gold deposit nearby
  and the AI builds its mine on the deposit closest to its seat, never on another base's. ✅
- **Networked multiplayer (✅ `F6-01`):** up to 4 simultaneous players over WebSocket with host/guest rooms, synchronized lobby/chat and deterministic lockstep over `Alis.Extension.Network`; in the browser a warning is shown about the listening sockets limitation.

## 10. Artificial intelligence

- **Current mission AI (`AiDirector`):** scripted income, continuous training at the Persian
  barracks with fixed composition, unit cap, garrison and periodic growing waves toward the
  Acropolis. ✅
- **Target AI (Phase 4):**
  - **Economic:** recruits workers, assigns resources by dynamic priorities, builds and
    expands according to a build order, manages upkeep and starvation.
  - **Military:** chooses composition and equipment based on what it sees (scouting), groups, uses stances and
    formations, defends key points, attacks when it has superiority, manages waves and
    reinforcements with difficulty (easy/normal/hard: income multipliers, reaction time
    and aggressiveness).
  - **Mission scripting:** triggers for waves, ambushes, reinforcements by zone/time, dialogues.
- **Unit AI:** the current one (acquisition, stances, leash, siege priority) is extended with
  crews, mounts, naval, healing and support abilities.

## 11. Interface and controls (2D)

### 11.1 Current HUD

- Top bar: gold/wood/food (stock/cap and rate +X/s), population, time, wave countdown,
  Pause/Speed/Debug/Help/Exit buttons.
- Objectives with status `[ ]`/`[OK]`/`[X]`, progress and rewards.
- Stacked notifications colored by severity and expiring.
- Minimap with terrain, nodes, buildings, units and camera rectangle; click/drag moves the
  camera.
- Selection panel: title, health, combat stats, stance/formation/state, worker load,
  read-only equipment rows with a **Retrain** button (or retraining state and progress);
  enemy inspection; building with progress, queue, workers and
  description.
- Contextual command card: construction palette (workers), military orders
  (stances, formations, attack-move, stop, Rally, auto-loot), train (buildings with
  queue), research and craft (workshop).
- World overlays: health bars, construction bars + build %, selection outline,
  selection box, placement ghost with validity/reason, attack-move mode notice.
- Tooltips, help (F1), debug (F3), pause and victory/defeat screen with restart.

### 11.2 Target HUD and UX (Phase 4–5)

- 2D portrait of the selected unit and building; sheet with stats and equipment.
- **Unit designer** integrated into the training card (class + 3 slots + total cost
  + loot stock) and reused in **retraining** mode from the selection panel.
- **Groups:** Ctrl+1…9 to create, 1…9 to select, Shift/Ctrl/Alt+click to add/remove; group
  bar.
- **Alt** to show all health bars; **Tab** to cycle idle units.
- Minimap with fog of war, objective markers (yellow), events (green), attacks
  (red) and clickable notifications that jump to the event location.
- Screens: main menu, campaign/mission selection, skirmish, loading, options
  (audio/video/keys), pause, results; save/load.
- Visual technology tree and in-progress research/crafting feedback.
- Order markers in the world (destination, attack, gather, build) and contextual cursors.
- Building health bar with name and state (under construction, damaged, attacked).

### 11.3 Controls (current and target)

| Action | Current | Target |
|---|---|---|
| Select / box / double click | ✅ | ✅ + Shift/Ctrl/Alt + Ctrl+1–9 groups |
| Move / attack / gather / build / assign / loot / rally | ✅ right click | ✅ + Shift order queue |
| Camera | WASD, arrows, middle button, minimap, wheel (zoom) | ✅ + optional screen edges |
| Stances / formations | Q/E/R/F · Z/X/C | ✅ + buttons |
| Attack-move / stop | A / S | ✅ |
| Pause / speed | Space, P / T | ✅ + buttons |
| Help / debug | F1 / F3 | ✅ |
| Cancel / deselect | Esc | ✅ |
| Restart | Enter / button | ✅ |
| Hero abilities | Rally button | + skill tree and keys |
| Patrol, repair, pick up weapons, mount, embark, disembark, board | ⬜ | ⬜ Phase 4 |

## 12. Audio (Phase 4–5) — implemented

- **Adaptive music:** menu theme, campaign theme, per-faction narrative load (Sparta, Persia,
  Egypt), calm/tense/war gameplay layers based on combat heat and victory/defeat themes.
- **Per-mission ambience:** coast (Thermopylae), desert (Persia) and Nile (Egypt), with waves, wind,
  sand, water, birds and distant echoes; visible activity of work, hammering and fire on damaged
  buildings.
- **SFX:** UI, selection, orders (faction ack), sword/spear/shield/bow, deaths and hero,
  construction, work completed, resource gathering, research/crafting, sale/looting,
  hero/support ability, wave horn, objectives and alerts.
- **Mixing:** master/music/ambience/effects/voices buses with their own volume and mute; pause without
  simulation SFX; persistence in the profile; Audio tab and `N` key. Implementation in
  `Alis.Core.Audio` + `Game/Audio` and full detail in [`13-audio.md`](13-audio.md).

### 12.1 Animations (F4-81) — implemented

- **Units:** 6×30 sheets (6 clips × 5 canonical views = 8 mirrored directions) with idle, walk, attack, work (chop/mine/farm/hammer),
  die and cast; weapons, shields, capes, crests and tools drawn per pose; battering ram with
  wheels/ram head and quadruped panther.
- **Buildings:** 4×8 sheets (2 clips × 4 2.5D facades) idle/active with faction banners, torches, smoke, forge, crops,
  animals, oasis water, archery range arrows and sanctuary orbs; construction work
  animated; smoke/fire on damaged buildings.
- **Tools and effects:** `fx_world.bmp` atlas 4×24 (sword/spear/axe/pick/hammer/
  hoe/bow/shield hits, impacts, dust, smoke, fire, healing, poison, burn, stun, armor
  break, aura and resource bundles) synchronized with the impact frame; torches
  against buildings and walls use the `fire` row as a projectile with ember/smoke trail and
  fiery impact, and burning buildings show fire/smoke even while keeping high health. Pulsing selection
  and hit flash in the HUD. Implementation in `Game/Presentation/Animation/SpriteAnimation.cs`,
  `ViewSync` and `docs/scripts/macos/generate_animation_assets.py`; detail in [`14-animations.md`](14-animations.md).

## 13. Pacing and balance: acceptance targets

- First trainable unit in < 30 s; first military building in 2–3 min; 15–30 min game.
- With a stable economy of 4–5 helots, the player can sustain an army of 10–15 units
  without starvation and with net growth.
- In a battle of 6 units versus 6 of similar cost, changing stance/formation/composition
  must change the winner (design test in `07-test-plan.md`).
- Persian waves must be a growing but beatable challenge with the starting economy +
  reinforcements (to be validated with headless simulations and game telemetry).


---

## 14. Annex — Design adjustments according to the documentary Encyclopedia (20/12/2026)

This annex summarizes what the new source confirms or corrects regarding the initial GDD. The full
comparison and tasks are in [`11-encyclopedia-and-gap.md`](11-encyclopedia-and-gap.md).

### 14.1 Economy, slots and warehouses

- **Documented slots:** Sparta Farm **3**; Persia Sheepfold **2** and Gold Refinery **3**;
  Egypt Oasis **4** and Gold Sieve **4**. The Spartan Gold Mine has no fixed figure in the
  source. Our current value must be corrected: `farm` 2→3 and `gold_sieve` 3→4.
- **Per-race warehouses:** Sparta uses Warehouse (gold/wood) + Granary; Persia and Egypt have
  separate Wood Warehouse and Food Warehouse, with gold capacity depending on the main center.
  Our `storageBonus = 9999` in Tachara/Palace is a simplification to replace.
- **Workers:** recruited one at a time at the main center; several collaborate on constructions and
  two speed up workshops/research; the builder is auto-assigned if the building requires
  staff; repairing/gathering can be automated; Persians build ships and battering rams on the
  coast using workers after researching.
- **Hunting and loot:** hunting gives food (`hunt` nodes already implemented); equipment from the fallen goes to
  inventory with green/red stock, makes the design cheaper, can be foreign/not researchable and can
  **be sold at half value (individually or in batches of 5)**.

### 14.2 Designer, equipment and technology

- Three slots (primary, secondary, shield). Weapons can be **one- or two-handed**; the
  shield is incompatible with two-handed weapons (`TwoHanded` implemented).
- Changing the loadout after training requires **paid, timed retraining** in an own training
  building (`RetrainUnitCommand`, `UnitState.Retraining`); it is not changed for free from
  the selection panel. Attributes shown: min./max. damage, melee/ranged, armor,
  health, level, cost and time. The design remains as the facility's recruitment template.
- Documented families: shafted weapons, swords, projectiles, shields and axes (observed); values and
  full list `ND`.
- Knowledge chains: center upgrades (Acropolis→Palace, House of the Pharaoh→Palace),
  per-faction workshops and prior discoveries. Named technologies: `Spartiate Mobilization`,
  `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`,
  `Strength of Nile`, `Fire Breath`, `Improved Balance` (some only by name; magnitudes to be
  defined as our own balance values).

### 14.3 Buildings and units per faction (reference catalog)

- **Sparta:** Acropolis→Palace, Farm (3), Granary, Warehouse, Gold Mine, Workshop (1–2
  workers), Forge, Barracks, Training Camp, Arena (stationary ladders/shields/bows),
  Machine Workshop (chariots, tower, catapult), Harbor (barge/bireme/trireme),
  Stables, Oracle (Mysteries), Gymnasium (flute players and upgrades), walls/traps. Units: Helot,
  Psiloi, **Spartiate** (medium class; replaces our "perioikos" as the documented name),
  Hoplite, Mystery, Flute Player, Leonidas, horse, chariot, battle chariot, siege tower,
  catapult, barge, bireme (5), trireme (10 + catapult).
- **Persia:** Tachara, Refinery (3), Sheepfold (2), Armory, Smelting Furnaces, Drafting Room,
  Stud, Camel Pen→War Animal Farm, War School, Archery Range, Healer's
  Hut, Ritual Hall, Fire Altar→Sanctuary, War House, stationary Ballista, walls and
  traps; no harbor (coastal construction). Units: Slave, **Kara** (light), **Noble**
  (medium), Immortal (heavy), Fire Acolyte, **Healer**, Xerxes, Racer/Armored Racer, Camel
  (2), Elephant (2), War Elephant (4), battering ram, barge, light ship (5), heavy ship (10),
  ballista.
- **Egypt:** House of the Pharaoh→Palace of the Pharaoh, Gold Sieve (4), Oasis (4), Food
  and wood warehouses, House of Weapons, House of Knowledge (1–2 workers), Horse Shed, Temple
  (Horus, Anubis, Bast), Barracks, Archery Range, Assault Camp, Siege Workshop,
  Shipyard, Obelisk (slows enemies), walls/traps. Units: Slave, Nubian Mercenary,
  **Mighty Nadsez** (medium; missing from our data), Pharaoh's Guard, Horus, Anubis, Bast,
  Panther, horse, heavy battle chariot (3), battering ram, launching machine (area, friendly fire),
  barge, light ship (5), heavy ship (10).
- **Heroes:** only **Leonidas** and **Xerxes** are confirmed as playable heroes in the source;
  other characters (Pausanias, Demaratus, Mardonius, Inaros, Megabizus, etc.) are narrative or do not
  have a confirmed playable role. Our Egyptian **Inaros** is our own decision to give the faction a hero;
  document it as original content and not as documented fidelity. Heroes: **6
  levels** (today 5), abilities/upgrades on leveling up; ordinary veterans: **3 levels** (not
  implemented); example Leonidas +10 % melee damage; "Arrow of Perseus" is an example of an ability without a
  confirmed hero.
- **Pending support reassignment:** Mystery → Spartan Oracle; Healer and Fire Acolyte →
  Persia (Healer's Hut / Ritual Hall); Horus, Anubis and Bast → Egyptian Temple.

### 14.4 Machines, animals, defenses and naval (rules summary)

- **Crewed machines:** catapult (2), siege tower (2 operators + 4 passengers, crosses
  walls), chariot (driver + 1 ranged), battle chariot (reinforced; Egypt: driver + 2
  ranged), battering ram (protects operators), Egyptian launching machine (area, can damage allies).
  Without operators the machine is inert and **capturable** if the enemy crew is eliminated.
- **Slots and load:** each carrier shows one square per slot above it (yellow occupied, gray
  free). More occupancy reduces speed by up to 18 %, while passengers increase damage
  by up to 20 %, speed up reloading by up to 15 % and strengthen rams by 25 %; animation,
  scale, tint and shadow change with the load.
- **Animals/mounts:** horse/racer (1), armored racer, camel (2, ram with self-damage),
  elephant (2, ram, area damage on death), war elephant (4, armored). Weapons allowed
  per mount; some animals are capturable.
- **Defenses and stationary:** wooden wall (vulnerable to fire), stone wall, gate
  passable for the owner, stake/stone traps, ladders, siege tower, stationary shield and bow,
  Persian ballista that consumes wood per shot.
- **Naval:** transport barge (suitable troops/animals/machines), light ship (5, no fixed weapon,
  embarked archers), heavy ship (10 + weapon/catapult); shipyard/harbor (Sparta/Egypt) or
  coastal construction after Drafting Room (Persia); embark/disembark on suitable shoreline;
  boarding, ramming, spread fire and wind effect.

### 14.5 Environment, modes and presentation

- **Terrain and weather:** three-state fog (✅), water impassable for land units (✅), rain,
  snow, wind and day/night cycle per scenario (⬜), fires spread by wind (⬜),
  destruction → rubble (✅ basic).
- **Modes:** 3-faction campaign with 26 documented positions (9 Sparta, 8 Persia, 9 Egypt)
  and 13 identified titles; custom battle with AI/human slots, faction, color and teams
  (in Debug it includes the testing grounds with all buildings/units/options of the chosen faction);
  easy/medium/hard difficulty; networked multiplayer for up to 4 players with `Alis.Extension.Network` (`F6-01`). Profile and saves per
  profile. In our game: 3 standalone missions, options/completed profile; the rest is missing.
- **Reference controls:** camera with middle button/arrows/wheel; selection and groups as we already
  have; **Shift+right-click chains destinations**; `A/M/P/S/K` attack/move/patrol/stop/
  destroy; `B/V/N` build military/economic/special; `C/R` gather/repair or designer;
  `E` mount/dismount/ladders/unload; `G/U` gate/fire; `F/T/Esc` formation/stance/
  cancel. Adding these actions (or configurable aliases) is part of F4-65/F5-07.
- **Audio and art:** the original's music is by Dynamedion and its album has 27 tracks; **no
  tracks, voices or graphic resources are copied**. Our plan is original music/SFX, procedural
  sprites/original art, frame animations and 2D portraits/icons.
