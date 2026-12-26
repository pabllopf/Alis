# 11 — Documentary encyclopedia: synthesis, gap, and adjusted plan

> **New source:** `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf` (48 pages,
> revised edition dated 12/20/2026, 46 sections, evidence codes `ED`/`OBS`/`REG`/`ND`).
> Supplements the original manual (`Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`) and the
> Wikipedia article already analyzed in `01-analisis-referencia.md`.
>
> **Criterion:** the encyclopedia is a documentary dossier about the 2006/2007 game; it is **not** an
> implementation specification or an asset source. It is used to contrast mechanics,
> catalogs, functional names, campaign structure, controls, and presentation. Anything shown in
> it as `ND` (not determined) is left open and not invented. The texts, sprites, maps,
> and sounds of our game remain our own; the final game is **top-down 2D** and everything that
> can be adapted will be reworked in 2D without copying protected content.
>
> **Repo status at time of writing:** 170/170 tests on `net8.0` and `net10.0`; 56 tasks done and 45
> pending in `06-hoja-de-ruta.md` (F4 22/53, F5 0/10, F6 0/4 at that cutoff; current status F4 53/53, F5 10/10, F6 1/4).
>
> **Update 2026-12-21:** Phase 4 (53/53) and Phase 5 (10/10) are complete; **561/561 sample tests** + 180 Translator + 151 Dialogue + 693 audio and **98/101 tasks** done (only `F6-02`…`F6-04` remain; `F6-01` network multiplayer completed). Web export (`browser-wasm`, WebGL2/OpenAL/localStorage) has been added as platform support. The inventory and gap matrix below are kept as the initial diagnosis; current status is in `02-estado-actual.md`, `06-hoja-de-ruta.md`, and `15-lanzamiento-v1.md`.
>
> **Expansion of original mechanics (same day):** squads/alliances with vision, auras,
> objectives, AI and shared minimap; naval boarding with marine superiority and prize crew;
> armor aura from stationary shields; hero abilities at levels 4–6
> (power/radius/cooldown/armor); healer's persistent healing camp; AI that uses hero
> abilities and revives fallen units. 1181 trilingual keys and **561/561 sample tests**.
>
> **Siege and fortification expansion (2026-12-22):** crew selectable from the HUD and
> by right-click (workers walk to the machine), embark/mount and disembark with
> contextual buttons, assault ladders with two slots to cross walls, enemy bases in
> campaign and skirmish with a stone wall ring, gate, and two traps, and AI
> crew assignment. Sample suite **561/561**; 1181 EN/ES/FR keys.
>
> **Cinematics expansion (2026-12-22):** 3 campaign prologues + 12 mission cinematics +
> skirmish with 41 trilingual EN/ES/FR lines, neural spoken voice (123 WAV, 24 kHz), subtitles, and
> dynamic camera over the living map; `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`,
> `cinematics.json`, `generate_cinematic_audio.py`, and `CinematicTests`.
>
> **Previous update (2026-12-20):** Step 0 and part of Step 1/AI already executed:
> fixes to slots/support/classes; F4-07 per-race warehouses; F4-09 upgrades/requirements/auras;
> two-handed equipment and loot selling; 3-rank veterans and level-6 heroes; optional
> economic AI and difficulty profiles (F4-52); patrol, Shift queue, and F12 log (F4-65).
> Current counters: **561/561 sample tests** + **1151/1151** `Alis.Extension.Network` (+180 Translator + 151 Dialogue + 693 audio module), **98 tasks done · 3 pending** (`F6-02`…`F6-04`). The
> following tables keep the original diagnosis; current status is in `02`, `06`, and
> `10-registro-de-progreso.md`.

<p align="center"><img src="screenshoots/09_wiki_units.png" alt="In-game encyclopedia: units chapter." width="760"><br><sub>In-game encyclopedia: units chapter.</sub></p>


<p align="center"><img src="screenshoots/12_gameplay_economy.png" alt="Worker, resource, and construction management." width="760"><br><sub>Worker, resource, and construction management.</sub></p>


---

## 1. What the encyclopedia adds or confirms

### 1.1 Identity, modes, and match structure

- **Three playable factions** (Sparta, Persia, Egypt), each with differentiated infrastructure, classes,
  support, animals, and ships.
- **Modes:** campaign (3 independent campaigns), **custom battle** against AI/no
  opposition/open, **LAN and Internet multiplayer** (GameSpy in the international edition; current
  status unverified). Profile with preferences and campaign progress; saves depend on the
  profile; load and delete games.
- **Difficulty:** easy, medium, and hard in mission/AI selection.
- **Defeat by required hero:** in narrative missions the death of an indispensable hero
  can cause defeat (the mission system must support it; we already have `DefeatOnHeroDeath`).
- **Campaigns:** the historical record gives **26 slots**: 9 Spartan, 8 Persian, and 9 Egyptian
  (corroborated by a Russian magazine from February 2007). Promotional figures of "more than 27" or
  "more than 30" are not taken as confirmed. Only 13 titles are linked to recordings of the
  original; the rest are `ND`.
- **Script freedom:** missions can start without a base, impose special victory/defeat
  conditions, and mix base-development, escort, fortification-defense,
  general-elimination, camp-destruction objectives, etc.

### 1.2 Interface, controls, and notifications

- **Main menu:** profile, Single Player (campaign/battle), Multiplayer, Load Game, Options,
  Credits, Quit.
- **HUD:** resources and population (gold, wood, food; workers/warriors), minimap (black unexplored,
  gray explored without vision, active units/buildings/zones; attack, objective, and research
  news markers), selection with name/class/health/attributes, contextual orders according to
  selection (worker, warrior, structure, mount, or ship), hero access with health and icons,
  idle worker access; double-click centers the camera.
- **Notifications:** objectives in yellow, attack in red, research completed in flashing
  green; clicking an event in the panel/list takes you to its location. **Alt** shows health
  bars for units and structures (and helps locate collectible objects according to the Spanish manual).
  Wind indicator in the HUD; objectives button blinks when updated; description panel
  with available requirements in green and pending ones in red; individual health bars and icons
  in multi-selection; individual portrait with XP and orders; building panel with health,
  workers, production, training, research, and upgrades; rally point with pennant;
  blinking border for automations (repair/collect); machine panel with crew;
  hero level-up arrow.
- **Documented controls (English manual):**
  - Camera: middle button/arrows; Insert/PageUp or Ctrl+middle button to rotate; Home/End or wheel
    to zoom. *In 2D there is no camera rotation; the rest is kept.*
  - Selection: click, double-click, Ctrl+click (same type), drag, Shift+click (add/remove),
    Ctrl+Shift+click (add same type), Ctrl+1–9 / 1–9 (assign/recall group).
  - Orders: contextual right-click; **Shift+right-click chains destinations**. Keys
    `A` attack, `M` move, `P` patrol, `S` stop, `K` destroy unit; `B`/`V`/`N`
    military/economic/special construction (and naval); `C` pick up weapons (worker) or designer
    (building); `R` repair; `E` mount/dismount protection or fixed bow, attach/detach ladder,
    unload, operate bridge; `G`/`U` gate or shoot at position/unit, unload all;
    `F` formation, `T` stance, `Esc` cancel. Assignments are contextual and may vary
    in the Spanish FX edition.
- **Options:** resolution, graphics quality (low/medium/high/custom), brightness/contrast,
  shadows/reflections/refraction/lights/trails/smoke/particles, terrain, object,
  and character texture quality; music, voice, and ambience/effects volumes;
  camera sensitivity/speed; network adapter/port.

### 1.3 Economy, workers, and logistics

- **Three resources** (gold, wood, food) and **upkeep**; food can drop health
  down to **10%** of maximum. Worker inventory/carrying determines when resources
  become available.
- **Confirmed exploitation capacities:**

  | Faction | Gold | Food |
  |---|---|---|
  | Sparta | Gold mine (capacity not fixed in the source) | Farm: **3** workers |
  | Persia | Gold refinery: **3** | Sheepfold: **2** |
  | Egypt | Gold sifter: **4** | Oasis: **4** |

- **Workers:** recruited at the main center (Spartan helot; Persian/Egyptian slave),
  have limited combat ability, extract/transport/farm/hunt/build/repair/
  collect equipment; several workers collaborate on works and workshops (**2 speed up the rate**); the
  builder is automatically assigned to the building if it requires a worker; a
  completed building does not imply the building works alone (production/research may require
  staff); Persians build ships and rams with workers after research; some
  operate machines.
- **Per-race warehouses:** Sparta needs warehouses for the three resources (Gold/wood
  warehouse + Granary); Persia and Egypt have separate wood and food warehouses, and their
  gold capacity depends on the main building.
- **Hunting:** workers get food from animals; not all animals are war
  units.

### 1.4 Research, crafting, designer, and loot

- **Knowledge chain:** center upgrades (Acropolis→Palace, Pharaoh's House→Palace;
  Persia: Tachara as center, no upgrade to palace confirmed in this source), technology
  buildings per faction, prior discoveries; workshops/studies usually require staff.
- **Warrior designer:** 3 slots (primary, secondary, shield), one- and two-handed weapons;
  shield incompatible with two-handed weapons according to the Spanish manual; attributes shown
  (min/max damage, melee/ranged combat, armor, health, level, cost, time); the design remains
  as a recruitment template for the corresponding facility.
- **Fallen enemy material:** collected on the field and transported to the center; limited
  inventory with a green/red indicator; another faction's weapon can be equipped without researching it;
  some captured weapons can be superior and not researchable; when the stock runs out and an
  equivalent researched item exists, it is crafted by paying the cost; **selling recovered equipment at half value,
  individually or in batches of five** (Spanish manual).
- **Documentable weapon families:** polearms, swords, projectiles, shields; axes
  are visible in the interface. Values, Spanish names, and the complete parts list are `ND`.
- **Upgrades:** for weapons, armor, shields, abilities, and vehicles; effects are described without
  a universal value table. Technologies named in the source: `Spartiate Mobilization`,
  `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`,
  `Strength of Nile`, `Fire Breath`, `Improved Balance` (some name only, without magnitude).

### 1.5 Documented catalog by faction

#### Sparta

- **Buildings:** Acropolis (→Palace), Farm (3), Gold mine, Granary, Warehouse, Workshop (Workshop:
  research/crafting, 1 worker and another speeds up), Forge (weapon upgrades), Barracks,
  Training camp (ranged), Arena (special equipment: ladders, shields, and stationary bows),
  Machine workshop (chariots, siege tower, catapult), Harbor (barge,
  bireme, trireme; naval research), Stables (horses), Oracle (Mysteries), Gymnasium
  (flautists; military upgrades `Spartiate Mobilization`/`Hoplite Training`), wooden and
  stone walls, stake and stone traps, gate.
- **Units:** Helot; **Psiloi** (light), **Spartiate** (medium), **Hoplite** (heavy);
  **Mystery** (priestess who heals and reveals an area), **Flautist** (morale/coordination/resistance);
  **Leonidas** (documented hero); **Horse**, **Chariot** (2 slots: driver + ranged
  combatant; charge with self-damage), **Battle chariot** (reinforced, blades),
  **Siege tower** (2 operators + 4 passengers; wall access), **Catapult** (2 operators;
  can be operated by workers); **Barge**, **Bireme** (5 occupants), **Trireme**
  (10 occupants + catapult).

#### Persia

- **Buildings:** Tachara (main center; slaves; warehouse/reception), Gold refinery (3),
  Sheepfold (2), Armory (weapon research; requires workers), Smelting
  furnaces (weapon/shield upgrade), Drafting room (engineering, ships, and rams), Stud
  (Racer and horse upgrades), Camel pen (→War animal farm), War
  animal farm (camels/elephants/war elephants depending on upgrades), War school
  (melee, designer), Shooting range (ranged), Healer's hut (Healer), Ritual hall (fire acolyte
  and rituals), Fire altar (→Sanctuary; aura favorable to allies), War house
  (special equipment: ladders, shield, and stationary bow for Kara/Noble/Immortal), Ballista
  (stationary defense that consumes wood per shot), walls/traps/gate. **No harbor:** the
  Persians build ships (and rams) directly on the coast after researching in the Drafting
  room.
- **Units:** Slave; **Kara Warrior** (light, `Sharpshooting`), **Noble** (medium,
  `Dual-sword Combat`), **Immortal** (heavy, `Aishma`); **Fire acolyte** (fire orb),
  **Healer** (healing tent, animal healing, scout hawk); **Xerxes** (confirmed
  hero); **Racer** and **Armored Racer** (horses), **Camel** (2: driver + ranged
  combatant; charge with self-damage and to the target), **Elephant** (2 occupants; charge; on
  death affects those nearby), **War elephant** (4 occupants, armored), **Ram**,
  **Barge**, **Light ship** (5 occupants), **Heavy ship** (10 + mounted weapon), **Ballista**
  fixed.

#### Egypt

- **Buildings:** Pharaoh's House (→Pharaoh's Palace), Gold sifter (4), Oasis (4), Food
  warehouse, Wood warehouse, House of arms (equipment research), House of knowledge
  (shield and damage upgrade; 1–2 workers), Horse shed, Temple (Horus, Anubis,
  Bast; research), Barracks, Shooting range, Assault camp (ladders, shields, and stationary
  bows), Siege workshop (heavy battle chariot, launcher machine, rams, and
  upgrades), Shipyard (barges, light/heavy ships, and naval research), Obelisk
  (slows nearby enemy units), walls/traps/gate.
- **Units:** Slave; **Nubian mercenary** (light, `Spirit Shift`), **Mighty Nadsez** (medium),
  **Pharaoh's Guard** (heavy, `Strength of Nile`); **Horus** (blinds; `Fire Breath`),
  **Anubis** (hooks; scream reduces protection; poison upgrade), **Bast** (heals; summons
  **Panther**); **Horse**, **Heavy battle chariot** (3 slots: driver + 2 ranged;
  charge with damage to the chariot), **Ram** (`Improved Balance`), **Launcher machine** (area
  projectiles that can damage anyone), **Barge**, **Light ship** (5), **Heavy ship** (10 +
  weapon). The dossier does not confirm Inaros as a playable hero; he is a character in the narrative.

### 1.6 Combat, heroes, siege, animals, naval, and environment

- **Stances:** Aggressive, Defensive (default; pursues and returns to its position), Hold
  Position (does not pursue), Passive (does not initiate combat; responds if attacked). **Formations:**
  Line, Column, Free. Melee and ranged combat; chariot/ship occupants can
  shoot if allowed; damage interval and armor shown in panel without a public formula.
- **Experience:** **3 veteran levels** for ordinary warriors; **6 hero levels** with
  abilities that progress on level-up; the Spanish manual describes choosing a new ability
  or available upgrade, and the FX manual cites three abilities per hero and upgrades (exact
  distribution `ND`). Leonidas: example of +10% melee damage to nearby troops; "Perseus's Arrow" is cited
  as an example of an ability without an assigned hero. Heroes: main center can
  recruit/recover them for a cost when the mission does not require them to survive. Narrative
  characters ≠ confirmed playable heroes (only Leonidas and Xerxes are confirmed as heroes).
- **Machines and animals:** minimum crew to function; if the operators are eliminated the
  machine is left empty and can be captured by the other player; animals are mounted/dismounted
  and admit 1–4 occupants depending on type; charges with self-damage; elephant on death damages
  those nearby; ram protects its operators; Egyptian launcher machine can damage allies.
- **Defenses:** wooden walls (vulnerable to fire), stone walls, gates passable by
  the owner, stake and stone traps, ladders and siege tower to cross fortifications,
  stationary shields/bows, Persian ballista that consumes wood per shot.
- **Naval:** transport barges (troops, animals, and suitable machines), light ships (5, no
  fixed weapon, embarked archers), heavy ships (10 + weapon/catapult); construction at Harbor
  (Sparta/Egypt) or coast (Persia after Drafting room); embark/disembark on a suitable coast;
  boarding (crew/experience superiority), ramming (damage to both), fire that can
  spread with wind, naval research.
- **Environment:** known/visible/unknown fog of war; water impassable to land;
  official weather (rain, snow, wind, day/night cycles) depending on scenario; fire on
  buildings/objects with wind-based spread, wooden walls vulnerable; destruction with
  debris/physics (in our 2D: no 3D physics).

### 1.7 Presentation, audio, and sources

- **AWE** 3D engine (Windows 2000/XP; DirectX 9.0c; historical requirements); 3D cannot and
  is not intended to be replicated: our game is top-down 2D.
- **Original music:** Dynamedion (Alex Pfeffer, Alexander Röder, Markus Schmidt); commercial
  album KeepMoving Records KMRCD 013 with **27 tracks** (~65:44), without confirmed
  track→mission correspondence and without audio in the dossier. **No tracks or voices are copied**; our game will use
  its own composition/SFX.
- **Audio:** music, voices (orders, responses, scenes), and ambience/effects with separate
  volumes; international dubbing Toninton and Spanish edition FX/DL Multimedia; international
  interface languages (English, French, German; Spanish in the FX edition; Italian/Russian depending on
  edition, coverage varies by channel).
- **Other:** interface observed in screenshots; main menu and contextual panels described;
  reviews/critiques of the original helped set pacing and readability goals.

---

## 2. What we already have in the game (current inventory)

- **Engine:** deterministic 30 Hz simulation (`Game/Sim`), embedded and validated data, strict
  English/Spanish/French trilingual support, own HUD (`UiBatch`/`BitmapFont`), BMP capture,
  Shift/Ctrl/Alt modifiers, and `Context.Modifiers`.
- **Management:** 3 resources, upkeep, and famine at 10%, workers gathering wood,
  food, and hunting (`hunt`), loading/unloading, construction with auto-assignment, **repair with wood
  and auto-repair**, **auto-salvage**, **unit designer** with 3 slots, variable cost/time,
  **limited loot stock** that lowers cost and is consumed, fallback to researched part, manual
  weapon change (`V`), research/craft once, **workshops requiring workers (1–2, 1.5×)**,
  queue with progress and cancellation with refund.
- **Playable factions:** Lacedaemonians, Persians, and Egyptians with data, constructible buildings,
  workers, heroes, support units (Healer, Mystery, Acolyte, Horus, Anubis, Bast),
  states (poison, burn, blindness, slow, armor break, buffs, regeneration),
  support abilities (heal, area, blind/burn, armor/poison, heal+summon, vision pulse), auras,
  hero levels with ability choice, hero revival, and defeat by hero.
- **Missions:** catalog of 3 missions (Thermopylae, Persia, Egypt) with 3 human factions;
  triggers (time, zone, casualty, destruction, objective state), actions (spawn, message,
  reward, add/complete objective, end), objectives `KillHero`, `SurviveTime`, `Escort`,
  `CaptureArea`, and sequential objectives; mission validation.
- **Interface:** top bar, objectives, notifications with camera jump, minimap with fog,
  objective/attack/idle markers, pings, building queue with cancellation, selection panel
  with stats/equipment, contextual command card, Ctrl+1–9 groups and bar, selection with
  Shift/Ctrl/Alt, Alt = health bars, Tab = idle workers, missions menu (`M`), pause menu
  (`Esc`), help (`F1`), debug (`F3`), persistent profile (language, last mission, completed missions,
  volumes), `ALIS_RTS_MISSION`, `ALIS_RTS_LANG`, `ALIS_RTS_PROFILE`.
- **Audio:** **implemented (F4-70…F4-72)** — 289 original WAVs (~20.6 MB): 10 tracks with adaptive
  music (menu, campaign, per-faction loading, calm/tense/war, victory/defeat), 3
  per-mission ambiences, 70 SFX, 83 formant unit voices, and 123 EN/ES/FR cinematic narrations;
  5-bus mixer with persistent volumes/mutes,
  Audio tab, `N` key, and HUD button; reusable module `Alis.Core.Audio`
  (see `13-audio.md`).
- **Art/animations:** 95 base world sprites + **165 procedural animation sheets**
  units 6×30 (6 clips × 5 canonical views; 8 directions with mirroring), buildings 4×8 (2 clips × 4 2.5D facades), construction/props/water/arrow, and `fx_world.bmp` 4×24 for
  tools/effects/states; 460 UI BMPs; see `05-render-2d-y-assets.md` and
  `14-animaciones.md`.
- **Tests:** 199 sample tests on `net8.0` and `net10.0` + 693 audio module tests + engine
  tests (including `Sprite` UV).

### 2.1 Deviations and debt detected by contrasting with the encyclopedia

| Item | Documented in the encyclopedia | Current status | Proposed action |
|---|---|---|---|
| Food/gold slots | Spartan farm 3; oasis 4; Egyptian sifter 4; Persian refinery 3; Persian sheepfold 2 | Farm 2; sifter 3; oasis 4; refinery 3; sheepfold 2 | Fix data and tests (F4-08) |
| Per-race warehouses | Sparta: gold/wood warehouse + granary; Persia/Egypt: separate wood and food warehouses; gold capacity from main building | Global capacity per resource; Tachara/Palace with storage 9999 | Implement F4-07 (per-resource/race warehouses) and adjust 9999 |
| Support by faction | Mystery→Spartan Oracle; Healer and Acolyte→Persia; Horus/Anubis/Bast→Egypt | `healer` is in Lacedaemonians; `mystery`/`fire_acolyte` in Persians | Reassign and add correct buildings (F4-20/F4-21/F4-33) |
| Base classes | Sparta: Psiloi/Spartiate/Hoplite; Persia: Kara/Noble/Immortal; Egypt: Nubian/Mighty Nadsez/Pharaoh's Guard | Sparta: psilo/perieco/hoplite; Persia: archer/spearman/immortal; Egypt: nubian/guard/archer | Map/rename and complete middle class (F4-20/F4-21/F4-23) |
| Faction buildings | Broad catalogs (workshops, forges, armories, stud, pinfold, stables, harbor/shipyard, arena, etc.) | Playable subset: 1-2 buildings per role | Complete catalog by phases (F4-07/08/09/20/21/35/36/38/39) |
| Building upgrades | Acropolis→Palace; Pharaoh's House→Palace; Altar→Sanctuary; Pinfold→war farm | Upgrades do not exist | Implement `UpgradeBuildingCommand` and requirements (F4-09) |
| Heroes | 6 levels; progressive abilities; 3 abilities per hero according to FX manual; only Leonidas and Xerxes confirmed as heroes | Max level 5; abilities at levels 2 and 3; Xerxes/Inaros/Leonidas with 3-6 abilities | Raise to 6 levels, abilities per level, clarify Inaros as our own addition (F4-22) |
| Veterans | 3 levels for ordinary warriors | Does not exist | Add XP/ranks to non-heroes (F4-31/F4-22) |
| Two-handed weapons | Shield incompatible with two-handed weapons | Only bow+shield | Add `TwoHanded` to `EquipmentDef` and validation (F4-01/02) |
| Loot selling | Half value, individually or in batches of 5 | Does not exist | Add command/sale in HUD (F4-03) |
| Machines and crew | Catapult, tower, chariot, battle chariot, ram with operators, capture | Ram as a unit without crew | Implement crew/capture (F4-35) |
| Mounts/animals | Horse, Racer, Armored Racer, Camel, Elephant, War elephant; charges and elephant death | Do not exist | Implement F4-36 |
| Stationary weapons | Persian ballista (wood per shot), fixed shields/bows, ladders, gates | Do not exist | Implement F4-37/F4-38 |
| Naval | Barge, light ship (5), heavy ship (10), Persian harbor/shipyard/coast, boarding/ramming | ✅ Implemented (`F4-39`): embark/disembark, ramming, capture of empty ships, and boarding with marine superiority + prize crew | Keep and add naval weather/fire if expanded |
| Campaigns | 26 slots (9/8/9), 13 documented titles | 3 standalone missions on the same map | Design per-faction campaigns (F4-42) and own maps (F4-45) |
| Skirmish and modes | Custom battle, maps with original capacity 2–8 players, AI/open slots, teams 1–4, alliances, difficulty, and multiplayer | ✅ Custom Game screen with 9 documented maps + 3 special, each with its own layout and decoration, plus the Debug-only testing ground (72×56, 8 slots, all buildings/units/options of the chosen faction), up to 7 AI rivals, and difficulty; teams/alliances applied to players, AI, vision, objectives, and minimap; **WebSocket network multiplayer of up to 4 players** with lockstep, synchronized lobby/chat, and real polling (`F6-01`) | ✅ |
| Save/load | Saves per profile, load/delete | Only options/progress profile | Implement `SaveGame` (F5-01) and loading screen |
| Screens/options | Main menu, Single/Multiplayer, Load, Options, Credits, pause with save/load | Full screen and HUD clone with own art; real saving and remap pending | F5-01/F5-02/F5-07 |
| Controls | Complete documented map (A/M/P/S/K, B/V/N, C/R, E, G/U, F/T…); Shift+right-click chains | Q/E/R/F stances, Z/X/C formations, V weapon, etc.; no Shift queue or patrol | Add compatibility/remap and remaining actions (F4-65/F4-61/F5-07) |
| Audio/art | Own 27-track music (not to use), voices/SFX, animations, weather, fire, particles | **Complete audio** (adaptive music, ambiences, SFX, and own voices, reusable module) and **sheet animations** for all units, buildings, tools, props, and effects; animations for future systems missing | F4-80/F4-82/F4-83, F5-06 |
| Environment | Fog, water, weather (rain/snow/wind/day-night), wind-spread fire | Fog and blocking water; no weather/fire | Add simple 2D weather/fire (F4-34/F4-38/F5-06) |
| Performance/scale | Larger maps/objectives, 500 units + 200 buildings (our F5-04 budget) | O(n²) in separation/aura; unoptimized | F4-92/F4-93/F5-04 |

---

## 3. Detailed gap matrix

Legend: ✅ done · 🟡 partial · ⬜ pending.

### 3.1 Modes, campaigns, profile, and saving

| Original element | 2D status | Gap / task |
|---|---|---|
| 3-faction campaign with progress | 🟡 | There are 3 missions (one per faction) and the last/completed ones are saved; minimum 3–5 mission campaigns missing (goal 9/8/9) and sequential unlocking (`F4-42`, `F4-43`) |
| Custom battle (map/faction/color/teams/AI/difficulty) | ⬜ | `F4-44`; reuse `SimWorld.Create(MissionDef)` with missions generated at runtime and a configuration screen |
| Easy/medium/hard difficulty | ⬜ | `F4-52` (income, reaction time, aggressiveness, and wave size multipliers) |
| Persistent profile and options | 🟡 | `ProfileStore` saves language, last mission, completed missions, and volumes; options panel and key/resolution/quality persistence missing (`F5-02`, `F5-07`) |
| Save/load/delete games | ⬜ | `F5-01`: versioned serialization of `SimWorld`, mission state, and profile; load/save UI in pause and menu |
| LAN/Internet multiplayer | ✅ | Real host/guest rooms over `Alis.Extension.Network` for up to 4 players, lobby/chat, and deterministic lockstep (`F6-01`); browser warns of the socket limitation |

### 3.2 Interface, controls, and screens

| Element | 2D status | Gap / task |
|---|---|---|
| Resources, population, time, wave, objectives, notifications HUD | ✅ | Keep; add wind indicator if weather is implemented (`F5-06`) |
| Minimap: fog, objective/attack/idle markers, pings, click to move camera | ✅ | Add research event markers (green) and clickable event list (partially today with positioned notifications) (`F4-62`) |
| Selection, Ctrl+1–9 groups, Shift/Ctrl/Alt, double-click, box | ✅ | Add Ctrl+Shift+click to add same type and Shift+right-click to chain destinations (`F4-61`, `F4-65`) |
| Hero portrait/icons, unit icons in multi-selection, individual bars | 🟡 | Stats and bars exist; portrait and icons missing (`F4-60`) |
| Unit designer | ✅ | Loot selling and two-handed weapons/fine restrictions missing (`F4-03/F4-01`) |
| Building panel with queue/progress/cancel | ✅ | Viewing building upgrades and requirements in green/red missing (`F4-09`, `F4-64`) |
| Rally point with pennant | 🟡 | Logical rally exists and is marked with an order, not a permanent pennant |
| Repair/collect automations with blinking border | 🟡 | Auto-repair/auto-salvage exists in simulation and buttons; visual indicator in world missing |
| Main menu, Load, Options, Credits | ✅ | Visual clone with own procedural art, profile, and navigation (`12-interfaz-original.md`) |
| Pause with save/load/restart/options/exit | 🟡 | Tactical pause with resume, save, load, restart, options, wiki, main menu, and exit (no quick mission change); real saving F5-01 missing |
| Event list/history (F12) | ✅ | Clickable F12 log with jump to position and original style |
| Original controls (A/M/P/S/K, B/V/N, C/R, E, G/U, F/T) and remap | 🟡 | Current own shortcuts; add patrol, Shift queue, mount/embark, etc. and make them configurable (`F4-65`, `F5-07`) |
| Hero portrait/orders with level-up arrow | 🟡 | Pending ability notice exists in command card; hero portrait/panel missing (`F4-60`) |

### 3.3 Economy and logistics

| Element | 2D status | Gap / task |
|---|---|---|
| 3 resources, famine at 10%, upkeep | ✅ | Adjust curves with telemetry (`F5-03`) |
| Wood gathering/transport; gold and food directly to warehouse | 🟡 | Implement per-race transport/warehouses (`F4-07`), idle task queue/priorities (`F4-11`) |
| Per-faction worker capacities | 🟡 | Fix farm 2→3 and sifter 3→4; document/adjust Spartan mine (`F4-08`) |
| Construction with several workers; 2 speed up workshops | ✅ | Building upgrade/construction and prerequisites (`F4-09`) |
| Building and machine repair; automation | 🟡 | Today repairs buildings; repairing machines/vehicles and configurable automatic priority missing (`F4-05/F4-11/F4-35`) |
| Hunting | ✅ | `hunt` nodes in mission and sprite; optional: animals with own behavior/fleeing (`F4-06` expansion) |
| Abandoned equipment and selling (individual/batch of 5) | 🟡 | Stock and corpse looting; ground object separately, selling at half value, and batches missing (`F4-03`) |
| Workers build Persian ships/rams on coast | ⬜ | Depends on `F4-39` and `F4-35` |
| Buildings requiring a worker to research/produce | ✅ | Workshops; extend to more faction buildings (Forge, Armory, etc.) |

### 3.4 Technology, equipment, and upgrades

| Element | 2D status | Gap / task |
|---|---|---|
| Research → craft once → globally available | ✅ | Add chains/requirements per building and technology (e.g. `Fire Breath`, `Improved Balance`) (`F4-09`, `F4-20/21`) |
| 3-slot designer, variable cost/time/stock | ✅ | Two-handed weapon restriction and more families (polearm/sword/projectile/shield/axe) (`F4-01/02`) |
| Named technologies and their effects | 🟡 | 5 generic technologies exist; documented ones and `ND` magnitudes missing, to be defined as our own (`F4-22/F4-23`) |
| Building upgrades (center, altars, breeding grounds) | ⬜ | `F4-09/F4-20/21/23` |
| Loot selling at half price | ⬜ | `F4-03` |
| Stationary equipment/ladders as siege equipment | ⬜ | `F4-37/F4-38` |

### 3.5 Factions: buildings and units catalog

| Faction | Already implemented | Missing (according to encyclopedia) |
|---|---|---|
| **Sparta/Lacedaemonians** | Acropolis, Warehouse, Farm, Mine, Barracks, Shooting range, Workshop (2 slots), Siege workshop (ram), Helot, Psiloi, Perioeci (→Spartiate), Hoplite, Flautist, Healer (move to Persia), Leonidas, No wall | Palace (upgrade), Granary, Forge, Arena, Machine workshop, Harbor, Stables, Oracle, Gymnasium, walls/gates/traps; Mystery priestess (today in Persia); horse, chariots, siege tower, catapult, ships |
| **Persia** | Tachara, Persian barracks, Sheepfold, Refinery, Drafting room, Persian temple (Mystery/Acolyte), Slave, Archer/Spearman/Immortal, Xerxes, Mystery, Acolyte | Armory, Smelting furnaces, Stud, Camel pen→War animal farm, War school vs Shooting range, Healer's hut (move Healer), Ritual hall, Altar→Sanctuary, War house, Ballista, walls/traps; Kara, Noble, Racer/Armored Racer, Camel, Elephant, War elephant, ram with crew, ships (coast) |
| **Egypt** | Pharaoh's House/Palace (use House as base and Palace as upgrade), Oasis, Sifter, Barracks, Shooting range, House of knowledge, Temple, Nubian, Pharaoh's Guard, Egyptian archer (variant), Inaros (own hero), Horus, Anubis, Bast, Panther | Food/wood warehouses, House of arms, Horse shed, Assault camp, Siege workshop, Shipyard, Obelisk, walls/traps; Mighty Nadsez, horse, heavy chariot, ram with crew, launcher machine, ships |

> **Intellectual property note:** the names of factions, buildings, and units from the original are
> used as functional reference in this documentation; the game keeps its own texts, descriptions, and
> art, and the visible name remains "Ancient Wars: Sparta". Historical
> characters are in the public domain; texts from the manual or the encyclopedia are not copied.

### 3.6 Combat, support, experience, and heroes

| Element | 2D status | Gap / task |
|---|---|---|
| 4 stances and 3 formations | ✅ | Align shortcuts/indicators with the manual and add Shift queue (`F4-65`) |
| Damage matrix, armor, shields, ranged attack | ✅ | Two-handed weapons, documented damage types, and balance (`F4-01/F5-03`) |
| Veterans (3 levels) and heroes (6 levels, abilities) | 🟡 | Heroes reach level 5; only abilities at levels 2/3; no veterans (`F4-22/F4-31`) |
| Support units: heal, vision, area, blind/burn, armor/poison, summon | ✅ | Reassign to correct faction/building and add upgrades/tents/hawk (`F4-33`) |
| Confirmed heroes (Leonidas, Xerxes) and narrative ones | 🟡 | Inaros is our own decision as an Egyptian hero (mark as own content, not documented fidelity); do not turn all characters into heroes (`F4-22`) |
| Revive heroes and defeat by required hero | ✅ | Revive UI already in fallen hero row; add more mission cases (`F4-32/F4-42`) |
| Machines with crew, capture, stationary weapons, and mounts | 🟡 / ⬜ | `F4-35`, `F4-36`, `F4-37`, `F4-38` |
| Naval and transport | ⬜ | `F4-39` |
| Fire/states/weather in combat | 🟡 | States exist; wind-spread fire, weather, and vulnerable wooden walls missing (`F4-34/F4-38/F5-06`) |

### 3.7 Campaigns, maps, AI, and game mode

| Element | 2D status | Gap / task |
|---|---|---|
| 26 campaign slots (9/8/9) and 13 documented titles | 🟡 | Only 3 missions; plan minimum 3–5 per faction and reuse documented titles/structure without copying scripts (`F4-42/F4-45`) |
| Varied triggers and objectives | ✅ | Expand with more triggers/actions (portrait dialogues, trigger waves, hero conditions) (`F4-40/F4-41`) |
| Varied playable 2D maps (land, coast, water, desert, snow/rain) | ✅ | 12 unique campaign maps + 9 custom + 3 special + 1 Debug-only testing ground with sizes 40×32–72×56 (24 public up to 56×40), nodes, fords/causeways, procedural themed decoration (`map_layouts.py`, `MapLayoutTests`) |
| Economic AI through workers | ⬜ | `F4-50`: train workers, assign resources, build/upgrade, no magic income |
| Adaptive military AI | 🟡 | `F4-51`: composition/stances/formations/retreat/siege/support |
| Difficulties and scripting | ⬜ | `F4-52`; `F4-53` for the 3 factions |

### 3.8 Presentation, audio, art, and environment

| Element | 2D status | Gap / task |
|---|---|---|
| Own sprites and icon; 56+ procedural BMPs | ✅ | Final art and portraits/icons (`F4-60/F4-80`) |
| Frame animations (idle/walk/attack/die/gather/build) | ✅ | `F4-81`: 165 procedural UV sheets (units, buildings, construction, props, water, arrows, and 24 effects/tools/states); `14-animaciones.md` |
| Visual effects (impacts, arcs, auras, smoke, fire, poison, healing, projectiles) | 🟡 | Impacts, arcs, auras, smoke, fire, poison, healing, animated arrow, and collapse implemented; stone/orb/naval wreckage and weather missing (`F4-82`) |
| Weather/water/snow/day-night/fires | ⬜ | Light 2D adaptation (`F5-06`) |
| Original music and own SFX | ✅ | `F4-70`…`F4-72`: `Alis.Core.Audio` (mixer, catalog, voice pool, music director), 289 own WAVs, 5 persistent buses, Audio tab, adaptive music, and per-mission ambiences; **without copying the original OST** (`13-audio.md`) |
| Extra third-party assets in `src/Assets/Sprites/{UI,Town,…}` and `Sounds` | 🟡 | `F4-83`: decide whether to reuse/remove and document license; new audio lives in `Assets/Audio/` and does not use `Assets/Sounds/` |
| Trilingual EN/ES/FR | ✅ | Expand new texts and maintain key parity (`LocTests`) |

### 3.9 Engine, performance, release, and post-1.0

| Element | 2D status | Gap / task |
|---|---|---|
| Keyboard modifiers and UI overlay | ✅ | `F4-91` partial: per-frame UV rect ✅ in `Sprite`; shader tint missing |
| Performance/optimization | ✅ | `F4-92/F4-93`, `F5-04`: budget 500 units + 200 buildings, tick ≤ 4 ms, selectable FPS limit 30/60/120, cache of OpenGL pointers/textures/clips, and precise pacing |
| Save/load game | ⬜ | `F5-01` (versioned JSON, roundtrip with `SimHash` and same evolution) |
| Options and profile | 🟡 | `F5-02` (key remap and more settings); audio/video/game/language/progress already persist in the profile |
| Texture/GL error management | ✅ | `F5-05`: sprite textures shared per resource, cache invalidated on quality change, and release when deleting views/exiting |
| Visual polish/accessibility/quality of life | ⬜ | `F5-06/F5-07` |
| Packaging/CI/final docs/release | ⬜ | `F5-08/F5-09/F5-10` |
| Cloned original interface | ✅ | Screens and HUD with own procedural art (`12-interfaz-original.md`, D-17) |
| AOT analyzer compatibility | ✅ | `PublishAot` verified on `osx-arm64`; `ALIS001`–`ALIS010` and `IL` at zero; data/profile with ALIS JSON (`Alis.Core.Aspect.Data.Json`) and resources via `assets.pack`/`AssetRegistry` (D-16) |
| Multiplayer, editor, more content, mods | 🟡 | `F6-01` network multiplayer completed; `F6-02`…`F6-04` (editor, more content, mods) pending |

---

## 4. Adjusted next steps (recommended order)

The order prioritizes what adds the most fidelity with the least technical risk and lays the groundwork
for the rest. Each step must end with green tests (`net8.0` and `net10.0`), validated data, and
updated documentation.

### Step 0 — Immediate fidelity fixes (1 short iteration)

1. **Fix data and nomenclature against the encyclopedia** (`F4-08`, `F4-20/F4-21`):
   - Spartan Farm to **3** slots; Egyptian Sifter to **4** slots.
   - Reassign support: **Mystery** → Sparta (Oracle); **Healer** and **Fire acolyte** →
     Persia (Healer's hut / Ritual hall); Egypt already has Horus/Anubis/Bast.
   - Rename the Spartan middle class `perieco` → `spartiate` (already applied as English id) and add the Egyptian middle class `Mighty Nadsez`; document that Persian archers
     are design variants of Kara/Noble/Immortal and that Inaros is our own hero.
   - Fix data/count tests and maintain EN/ES/FR parity.
2. **Document our own decisions in `08-riesgos-y-decisiones.md`**: Inaros as an Egyptian hero
   (not confirmed in the original), our own data names/ids, and 2D simplifications.

### Step 1 — Faithful management and faction chains (P0/P1)

- **F4-07 Warehouses per race** and **F4-08 slots per race**: separate warehouses for Persia/Egypt
  (food/wood) and warehouse/granary for Sparta; gold capacity from the main center;
  remove the global `9999`; deposit/delivery tests per resource.
- **F4-09 Building upgrades and requirements**: `UpgradeBuildingCommand` (Acropolis→Palace, Pharaoh's
  House→Palace, Fire altar→Sanctuary, camel pen→war animal farm),
  costs/times, technology/building requirements, new footprint; panel UI with requirements in
  green/red.
- **F4-01/02/03 expansions**: `TwoHanded` in equipment (shield incompatible), weapon families
  (polearm/sword/projectile/shield/axe), loot selling at half value individually or in batches of 5,
  and "weapon on the ground" state or lootable corpse.
- **F4-04/05/06/11**: repair of vehicles/machines when they exist; configurable
  auto-assignment priorities and quick access to idle workers/heroes.
- **F4-20/21/22/23**: complete documented per-faction buildings and rosters (start with those that
  unlock systems: Oracle, Healer's hut, Ritual hall, Forge/Armory, House of arms,
  Arena/Assault camp, horse studies), documented technologies, 3-level veterans,
  and 6-level heroes with abilities per level. Do **not** invent unconfirmed heroes
  without marking them as original content.

### Step 2 — Siege, animals, defenses, and naval (P1/P2, large systems)

- **F4-35 Machines with crew**: `CrewRequired`, operators who mount/dismount the machine,
  machine without crew inert and capturable; catapult (2), siege tower (2+4 passengers,
  crosses walls), chariots (driver + passengers, charge), ram protecting its operators;
  Egyptian launcher machine with area damage (can damage allies).
- **F4-36 Animals/mounts**: horse, racer, armored racer, camel, elephant, war elephant;
  occupant slots, allowed weapons, charge, elephant death with nearby damage,
  capture; breeding grounds (Stud, camel pen, animal farm, stables, shed).
- **F4-37/38 Defenses and stationary weapons**: ballista (consumes wood), stationary
  shields/bows, ladders; wooden walls (weak to fire) and stone as grid buildings; gates
  passable by the owner; stake/stone traps; wall attack and siege tower.
- **F4-39 Naval**: barges/light/heavy ships (slots 5/10), shipyard/harbor, Persian construction
  on the coast after Drafting room, embark/disembark on coast, boarding, ramming, heavy
  weapon/catapult, wind (simple 2D modifier), fire on ships.

### Step 3 — Modes, campaigns, and maps (P1)

- **F4-42 Campaigns**: three campaigns (Sparta 9, Persia 8, Egypt 9 documented slots; minimum
  playable 3–5 per faction before completing all 26). Reuse the 13 documented titles and
  create our own texts/dialogues; varied objectives with existing triggers and new ones
  (portrait dialogue, trigger wave, capture/escort zone). Missions must be able to
  start without a base and combine objectives.
- **F4-43 Profile/progress**: sequential unlocking per campaign, statistics, persistent profile
  (extend `ProfileStore`), and **F5-01 save/load** versioned games with `SimHash`
  roundtrip.
- **F4-44 Configurable skirmish**: map, faction, color, 0–8 slots depending on map capacity (AI/open), teams 1–4,
  difficulty; `MissionDef` generated at runtime and validated.
- **F4-45 Maps**: ✅ 25 unique layouts (12 campaign, 9 custom, 3 special, and 1 Debug-only
  testing ground) in `tools/map_layouts.py` with sizes 40×32–72×56 (24 public up to 56×40),
  forest/gold/hunt nodes, fords/causeways, and
  procedural themed decoration; 748 indexed 8-bit chunks.

### Step 4 — AI and difficulty (P1/P2)

- **F4-50 Economic AI**: AI players recruit workers at their center, assign resources,
  build farms/mines/workshops, and upgrade without magic income; headless economic growth
  tests (keep the current mode as an option or migrate it after validating times).
- **F4-51 Military AI**: adaptive composition, stances/formations, retreat/fallback, use of
  support/siege/machines/mounts, defense of key points.
- **F4-52 Difficulties**: easy/medium/hard with income, reaction time,
  aggressiveness, and wave multipliers; messages/notifications to the player.
- **F4-53 AI for the 3 factions**: per-faction data, tests that Lacedaemonians, Persians, and
  Egyptians train, build, and attack correctly.

### Step 5 — Screens, remaining HUD, audio, art, and environment (P2)

- **F4-60 Portrait and icons**: 2D portrait per unit/hero/building (own), resource,
  equipment, and command icons, individual bars in multi-selection, hero icons with health,
  rally pennant.
- **F4-63 Screens**: main menu (profile, single player, multiplayer disabled, load,
  options, credits, exit), campaign/mission selection, skirmish, options (audio/video/
  keys), load/save, results with statistics, help.
- **F4-64/F4-65**: visual technology tree with states/requirements; Shift+right-click queue,
  patrol (`P`), F12 history, order feedback, and contextual cursors; manual shortcut
  compatibility and remap.
- **F4-70…F4-72 Audio**: ✅ implemented — category-based audio system with persistent
  volumes (music, own voices, ambience, SFX), player pool, no simulation SFX
  while paused; 10 tracks, 3 ambiences, 70 SFX, 83 unit cues (16 faction/hero and 67 custom
  selection voices), and 123 cinematic narrations
  **our own** (without copying the 27 tracks of the
  OST), mixer/queue/volume tests, and native AOT validation (`13-audio.md`).
- **F4-80…F4-83 Art**: sprites for the entire new catalog, frame animations (**F4-81 ✅
  implemented**: 165 procedural sheets for units/buildings/tools/props/effects), 2D effects
  (partial), portraits/icons, and final decision on the existing extra assets.
- **F5-06 / environment**: light 2D weather (rain/snow/wind/day-night as mission state and
  overlay), fire/wind-spread, simple water/reflections, visual polish.

### Step 6 — Options, performance, release, and post-1.0

- **F5-02 Complete options** and **F5-07 accessibility/quality of life** (remap, UI scaling,
  tutorial, pause on focus loss, optional autosave); persist in `ProfileStore`.
- **F4-91/F4-92/F4-93 and F5-04**: sprite tinting (UV rect already done), `Alis.Core.Physic` physics/broadphase and aura cache, tick
  measurement and budget of 500 units + 200 buildings, tick ≤4 ms, 60 FPS; texture management
  `F5-05`.
- **F5-03 telemetry-based balance**, **F5-08 packaging/CI**, **F5-09 final documentation**,
  **F5-10 release criteria**.
- **F6-02…F6-04** (post-1.0): map/mission editor, more content, and mods; `F6-01` (network multiplayer of up to 4 players) is already implemented.

### Fidelity criteria for deciding what to replicate

| Priority | Criterion |
|---|---|
| **P0** | Systems that define the original's identity and have clear evidence: economy with workers/transport/warehouses, warrior designer + loot, heroes/levels, 3 factions with their base buildings/classes, fog, basic siege, campaigns/missions, and key controls. |
| **P1** | Systems very present in the catalog and screenshots: machines with crew and capture, animals/mounts, defenses, naval and transport, AI through workers, difficulty, skirmish, saving, and screens. |
| **P2** | Everything else that enriches without blocking v1.0: weather/fires, portraits, original audio and animations for new systems, polish, and optimizations. |
| **Out of 2D scope / do not copy** | AWE 3D, camera rotation, real 3D physics, original voices/OST, original graphic assets, and literal texts from the manual/encyclopedia. |

---

## 5. Source traceability

- Original manual: `original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf` (28 pp.).
- **Documentary encyclopedia:** `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`
  (48 pp., edition 12/20/2026, with primary and secondary sources cited on pp. 45–48:
  EN/ES/DE manuals, website and gallery of World Forge, Steam, MobyGames, 3DJuegos/VidaExtra/Vandal,
  GryOnline, WorthPlaying, Game-Over, PCGamingWiki, KeepMoving album catalog, SteamDB,
  Strana Igr magazine no. 2 (227), etc.).
- Wikipedia article provided by the user (modes, economy, campaigns, reception).
- Actual code and test status: `02-estado-actual.md`, `06-hoja-de-ruta.md`,
  `10-registro-de-progreso.md` (170/170 tests on `net8.0` and `net10.0`).
