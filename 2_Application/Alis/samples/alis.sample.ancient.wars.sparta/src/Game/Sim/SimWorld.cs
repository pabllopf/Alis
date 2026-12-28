//  --------------------------------------------------------------------------
//  File:SimWorld.cs
//  Alis Sample RTS - deterministic simulation world: setup, tick loop, queries
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    ///     Owns the complete simulation state (players, units, buildings, nodes, corpses, events)
    ///     and advances it with a fixed tick. It has no dependency on the rendering engine.
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>Game rules database.</summary>
        public GameDatabase Db { get; private set; }

        /// <summary>Mission definition loaded from JSON.</summary>
        public MissionDef MissionDef { get; private set; }

        /// <summary>Grid of terrain, footprints and nodes.</summary>
        public MapGrid Map { get; } = new MapGrid();

        /// <summary>Budgeted grid pathfinder.</summary>
        public Pathfinder Pathfinder { get; private set; }

        /// <summary>Deterministic game physics adapter backed by Alis.Core.Physic.</summary>
        public SimPhysics Physics { get; private set; }

        /// <summary>Deterministic random generator.</summary>
        public Rng Rng { get; private set; }

        /// <summary>Simulated seconds elapsed since the mission started.</summary>
        public float Time { get; private set; }

        /// <summary>Number of ticks simulated.</summary>
        public int Tick { get; private set; }

        /// <summary>Simulation step in seconds.</summary>
        public float Delta { get; private set; } = SimConstants.TickSeconds;

        /// <summary>Players indexed by player id.</summary>
        public List<PlayerState> Players { get; } = new List<PlayerState>();

        /// <summary>Alive (and recently dead, before cleanup) units.</summary>
        public List<Unit> Units { get; } = new List<Unit>();

        /// <summary>Unit lookup by id.</summary>
        public Dictionary<int, Unit> UnitsById { get; } = new Dictionary<int, Unit>();

        /// <summary>Alive buildings.</summary>
        public List<Building> Buildings { get; } = new List<Building>();

        /// <summary>Building lookup by id.</summary>
        public Dictionary<int, Building> BuildingsById { get; } = new Dictionary<int, Building>();

        /// <summary>Resource nodes.</summary>
        public List<ResourceNode> Nodes { get; } = new List<ResourceNode>();

        /// <summary>Node lookup by id.</summary>
        public Dictionary<int, ResourceNode> NodesById { get; } = new Dictionary<int, ResourceNode>();

        /// <summary>Salvageable corpses.</summary>
        public List<Corpse> Corpses { get; } = new List<Corpse>();

        /// <summary>Corpse lookup by id.</summary>
        public Dictionary<int, Corpse> CorpsesById { get; } = new Dictionary<int, Corpse>();

        /// <summary>Active temporary healing camps deployed by support units.</summary>
        public List<HealingZone> HealingZones { get; } = new List<HealingZone>();

        /// <summary>Events emitted since the presentation last drained them.</summary>
        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>Mission runtime: objectives, rewards and end state.</summary>
        public MissionRuntime Mission { get; private set; }

        /// <summary>Enemy AI directors (one per configured AI player).</summary>
        public List<AiDirector> Ais { get; } = new List<AiDirector>();

        /// <summary>Primary enemy AI director (null when the mission has no AI player).</summary>
        public AiDirector Ai => Ais.Count > 0 ? Ais[0] : null;

        /// <summary>Id of the primary human player used by deterministic mission rules (first human seat).</summary>
        public int HumanPlayerId { get; private set; } = -1;

        /// <summary>Id of the locally controlled human player (may differ from <see cref="HumanPlayerId" /> in multiplayer).</summary>
        public int LocalPlayerId { get; private set; } = -1;

        /// <summary>Selects the local player perspective without changing simulation ownership rules.</summary>
        /// <param name="playerId">Existing player id controlled locally.</param>
        public void SetLocalPlayer(int playerId)
        {
            if (playerId < 0 || playerId >= Players.Count || Players[playerId] == null)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            LocalPlayerId = playerId;
        }

        /// <summary>True when the mission ended and the locally controlled player's coalition won.</summary>
        public bool LocalVictory
        {
            get
            {
                if (!Ended)
                {
                    return false;
                }

                if (LocalPlayerId < 0 || HumanPlayerId < 0)
                {
                    return Victory;
                }

                bool alliedWithPrimary = LocalPlayerId == HumanPlayerId || AreAllied(LocalPlayerId, HumanPlayerId);
                return alliedWithPrimary ? Victory : !Victory;
            }
        }

        /// <summary>Per-player fog of war grids, indexed by player id.</summary>
        private readonly List<VisibilityGrid> _visibility = new List<VisibilityGrid>();

        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _auraMultiplierCache = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _commandAuraCache = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _buildingAuraCache = new Dictionary<int, float>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _queryScratch = new List<int>(64);
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _queryScratchB = new List<int>(64);
        /// <summary>
        /// The cache tick
        /// </summary>
        private int _cacheTick = -1;

        /// <summary>Cumulative units killed keyed by "<owner>:<defId>" for mission triggers and objectives.</summary>
        public readonly Dictionary<string, int> UnitDeaths = new Dictionary<string, int>();

        /// <summary>Cumulative buildings destroyed keyed by "<owner>:<defId>" for mission triggers and objectives.</summary>
        public readonly Dictionary<string, int> BuildingDestructions = new Dictionary<string, int>();

        /// <summary>True once the mission ended in victory or defeat.</summary>
        public bool Ended { get; private set; }

        /// <summary>True when the mission ended with a player victory.</summary>
        public bool Victory { get; private set; }

        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;
        /// <summary>
        /// The sim command
        /// </summary>
        private readonly List<SimCommand> _commands = new List<SimCommand>();
        /// <summary>
        /// The path budget per tick
        /// </summary>
        private int _pathBudgetPerTick = 24;

        /// <summary>Number of path requests solved per tick before falling back to next tick.</summary>
        public int PathBudgetPerTick
        {
            get => _pathBudgetPerTick;
            set => _pathBudgetPerTick = Math.Max(1, value);
        }

        /// <summary>Creates and populates a world from a database and mission definition.</summary>
        /// <param name="database">Rules database.</param>
        /// <param name="mission">Mission to load.</param>
        /// <param name="seed">Deterministic seed for the simulation RNG.</param>
        public static SimWorld Create(GameDatabase database, MissionDef mission, ulong seed = 0xC0FFEE1234UL)
        {
            SimWorld world = new SimWorld
            {
                Db = database,
                MissionDef = mission,
                Rng = new Rng(seed)
            };
            world.Initialize();
            return world;
        }

        /// <summary>Loads map, nodes, players, initial buildings and units and creates the mission runtime.</summary>
        private void Initialize()
        {
            Map.Load(MissionDef.Map.Width, MissionDef.Map.Height, MissionDef.Map.Tiles);
            Pathfinder = new Pathfinder(Map);
            Pathfinder.SetPassability(IsCellPassable);

            string ecosystem = AnimalSpecies.EcosystemFor(MissionDef);
            int huntSlot = 0;
            foreach (NodeDef nodeDef in MissionDef.Nodes)
            {
                ResourceNode node = new ResourceNode
                {
                    Id = _nextId++,
                    Kind = nodeDef.Kind,
                    Col = nodeDef.Col,
                    Row = nodeDef.Row,
                    Amount = nodeDef.Amount,
                    MaxAmount = nodeDef.Amount,
                    Center = MapGrid.CellCenter(nodeDef.Col, nodeDef.Row)
                };
                if (node.IsHunt)
                {
                    InitializeAnimalNode(node, ecosystem, huntSlot++, true);
                }

                Nodes.Add(node);
                NodesById[node.Id] = node;
                Map.SetNode(node.Col, node.Row, node.Id);
            }

            foreach (PlayerDef playerDef in MissionDef.Players)
            {
                PlayerState player = new PlayerState
                {
                    Id = playerDef.Id,
                    Name = Localization.Loc.T(playerDef.Name),
                    Faction = playerDef.Faction,
                    IsHuman = playerDef.Human,
                    Team = playerDef.Team,
                    Gold = playerDef.Gold,
                    Wood = playerDef.Wood,
                    Food = playerDef.Food
                };
                if (Db.TryFaction(playerDef.Faction, out FactionDef factionDef))
                {
                    player.GatherMultiplier += factionDef.GatherBonus;
                    player.BuildSpeedBonus += factionDef.BuildSpeedBonus;
                }

                foreach (EquipmentDef equipment in Db.Equipment)
                {
                    if (equipment.Initial)
                    {
                        player.AvailableEquipment.Add(equipment.Id);
                    }
                }

                while (Players.Count <= playerDef.Id)
                {
                    Players.Add(null);
                }

                Players[playerDef.Id] = player;
                if (playerDef.Human && HumanPlayerId < 0)
                {
                    HumanPlayerId = playerDef.Id;
                }
            }

            LocalPlayerId = HumanPlayerId;

            foreach (StartBuildingDef start in MissionDef.InitialBuildings)
            {
                SpawnBuilding(start.Def, start.Owner, start.Col, start.Row, true);
            }

            List<StartUnitDef> initialUnits = MissionDef.InitialUnits ?? new List<StartUnitDef>();
            Unit[] initialSpawned = new Unit[initialUnits.Count];
            for (int i = 0; i < initialUnits.Count; i++)
            {
                StartUnitDef start = initialUnits[i];
                UnitDef def = Db.Unit(start.Def);
                initialSpawned[i] = SpawnUnit(def, start.Owner, new Vector2(start.X, start.Y), false, DefaultLoadout(def, null, Players[start.Owner]));
            }

            for (int i = 0; i < initialUnits.Count; i++)
            {
                StartUnitDef start = initialUnits[i];
                if (start.CarrierIndex < 0 || start.CarrierIndex >= initialSpawned.Length || start.CarrierIndex == i)
                {
                    continue;
                }

                Unit unit = initialSpawned[i];
                Unit carrier = initialSpawned[start.CarrierIndex];
                if (unit == null || carrier == null || unit.OwnerId != carrier.OwnerId)
                {
                    continue;
                }

                if (start.AsCrew)
                {
                    if (carrier.Def.NeedsCrew && carrier.CrewUnitIds.Count < carrier.Def.CrewRequired && unit.Def.IsWorker)
                    {
                        AttachCrewWorker(unit, carrier);
                    }
                }
                else if (carrier.Def.TransportCapacity > 0 && carrier.Passengers.Count < carrier.Def.TransportCapacity)
                {
                    BoardPassenger(unit, carrier);
                }
            }

            _visibility.Clear();
            for (int i = 0; i < Players.Count; i++)
            {
                _visibility.Add(Players[i] != null ? new VisibilityGrid(Map.Width, Map.Height) : null);
            }

            UpdateVisibility();

            Mission = new MissionRuntime(this, MissionDef);
            Ais.Clear();
            List<AiConfig> extraConfigs = MissionDef.Ais ?? new List<AiConfig>();
            foreach (AiConfig config in extraConfigs)
            {
                if (config != null && !string.IsNullOrEmpty(config.Barracks) && MissionDef.Players.Any(p => p.Id == config.Owner))
                {
                    Ais.Add(new AiDirector(this, config));
                }
            }

            if (MissionDef.Ai != null && !string.IsNullOrEmpty(MissionDef.Ai.Barracks) &&
                MissionDef.Players.Any(p => p.Id == MissionDef.Ai.Owner) &&
                !Ais.Exists(ai => ai.OwnerId == MissionDef.Ai.Owner))
            {
                Ais.Add(new AiDirector(this, MissionDef.Ai));
            }

            InitializePhysics();
        }

        /// <summary>Rebuilds the Alis.Core.Physic world from the current map, nodes, buildings and units.</summary>
        private void InitializePhysics()
        {
            Physics = new SimPhysics(this);
            Physics.Rebuild();
        }

        // ------------------------------------------------------------------
        // Fog of war
        // ------------------------------------------------------------------

        /// <summary>Counts how many units of a definition owned by a player have died (any owner when playerId is negative).</summary>
        /// <param name="playerId">Victim owner id, or negative for any owner.</param>
        /// <param name="defId">Unit definition id (empty for any).</param>
        /// <returns>Death count.</returns>
        public int CountUnitDeaths(int playerId, string defId)
        {
            int total = 0;
            foreach (KeyValuePair<string, int> pair in UnitDeaths)
            {
                if (MatchCounterKey(pair.Key, playerId, defId))
                {
                    total += pair.Value;
                }
            }

            return total;
        }

        /// <summary>Counts how many buildings of a definition owned by a player have been destroyed.</summary>
        /// <param name="playerId">Owner id, or negative for any owner.</param>
        /// <param name="defId">Building definition id (empty for any).</param>
        /// <returns>Destruction count.</returns>
        public int CountBuildingDestructions(int playerId, string defId)
        {
            int total = 0;
            foreach (KeyValuePair<string, int> pair in BuildingDestructions)
            {
                if (MatchCounterKey(pair.Key, playerId, defId))
                {
                    total += pair.Value;
                }
            }

            return total;
        }

        /// <summary>
        /// Matches the counter key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="playerId">The player id</param>
        /// <param name="defId">The def id</param>
        /// <returns>The bool</returns>
        private static bool MatchCounterKey(string key, int playerId, string defId)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            int separator = key.IndexOf(':');
            if (separator <= 0)
            {
                return false;
            }

            if (!int.TryParse(key.Substring(0, separator), System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out int owner))
            {
                return false;
            }

            string id = key.Substring(separator + 1);
            return (playerId < 0 || owner == playerId) && (string.IsNullOrEmpty(defId) || id == defId);
        }

        /// <summary>Returns the visibility grid of a player, or null when the player does not exist.</summary>
        /// <param name="playerId">Player id.</param>
        /// <returns>The player's fog of war grid.</returns>
        public VisibilityGrid VisibilityFor(int playerId)
        {
            if (playerId < 0 || playerId >= _visibility.Count)
            {
                return null;
            }

            return _visibility[playerId];
        }

        /// <summary>Recomputes which cells are visible to every player from their units and buildings.</summary>
        public void UpdateVisibility()
        {
            for (int i = 0; i < _visibility.Count; i++)
            {
                _visibility[i]?.ClearVisible();
            }

            foreach (Unit unit in Units)
            {
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || unit.OwnerId < 0 || unit.OwnerId >= _visibility.Count)
                {
                    continue;
                }

                float playerSight = 0f;
                VisibilityGrid grid = _visibility[unit.OwnerId];
                if (grid != null && unit.Def.Sight > 0f)
                {
                    float sight = unit.Def.Sight;
                    playerSight = Players[unit.OwnerId] != null ? Players[unit.OwnerId].SightBonus : 0f;
                    if (playerSight != 0f)
                    {
                        sight *= MathF.Max(0.1f, 1f + playerSight);
                    }

                    grid.Reveal(unit.Pos, sight);
                }
            }

            foreach (Building building in Buildings)
            {
                if (building.IsDead || building.OwnerId < 0 || building.OwnerId >= _visibility.Count)
                {
                    continue;
                }

                VisibilityGrid grid = _visibility[building.OwnerId];
                if (grid == null)
                {
                    continue;
                }

                float radius = building.Complete ? (building.Def.Sight > 0f ? building.Def.Sight : 4f) : 2f;
                grid.Reveal(building.Center, radius);
            }

            for (int i = _visibilityPulses.Count - 1; i >= 0; i--)
            {
                VisibilityPulse pulse = _visibilityPulses[i];
                if (pulse.ExpireTime <= Time)
                {
                    _visibilityPulses.RemoveAt(i);
                    continue;
                }

                if (pulse.OwnerId >= 0 && pulse.OwnerId < _visibility.Count)
                {
                    _visibility[pulse.OwnerId]?.Reveal(pulse.Center, pulse.Radius);
                }
            }
        }

        /// <summary>True when the cell is currently visible to the player.</summary>
        /// <param name="playerId">Viewer player id.</param>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when visible.</returns>
        public bool IsCellVisibleTo(int playerId, int col, int row)
        {
            if (playerId < 0 || playerId >= Players.Count || Players[playerId] == null)
            {
                return true;
            }

            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(playerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                if (_visibility[p].IsVisible(col, row))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the cell is visible or explored by the player.</summary>
        /// <param name="playerId">Viewer player id.</param>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when visible or explored.</returns>
        public bool IsCellExploredTo(int playerId, int col, int row)
        {
            if (playerId < 0 || playerId >= Players.Count || Players[playerId] == null)
            {
                return true;
            }

            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(playerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                if (_visibility[p].IsExplored(col, row))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Combined fog state for a viewer and all its teammates.</summary>
        /// <param name="playerId">Viewer player id.</param>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>Visible when any teammate sees the cell, Explored when only remembered, otherwise Unknown.</returns>
        public VisibilityState GetVisibilityState(int playerId, int col, int row)
        {
            if (playerId < 0 || playerId >= Players.Count || Players[playerId] == null)
            {
                return VisibilityState.Visible;
            }

            bool explored = false;
            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(playerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                VisibilityState state = _visibility[p].StateAt(col, row);
                if (state == VisibilityState.Visible)
                {
                    return VisibilityState.Visible;
                }

                if (state == VisibilityState.Explored)
                {
                    explored = true;
                }
            }

            return explored ? VisibilityState.Explored : VisibilityState.Unknown;
        }

        /// <summary>True when an enemy unit is visible to the viewer; own units are always visible.</summary>
        /// <param name="unit">Target unit.</param>
        /// <param name="viewerId">Viewer player id.</param>
        /// <returns>True when the viewer may see the unit.</returns>
        public bool IsUnitVisibleTo(Unit unit, int viewerId)
        {
            if (unit == null)
            {
                return false;
            }

            if (unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
            {
                return false;
            }

            if (AreAllied(unit.OwnerId, viewerId))
            {
                return true;
            }

            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(viewerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                if (_visibility[p].IsPositionVisible(unit.Pos))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when an enemy building is visible to the viewer; own buildings are always visible.</summary>
        /// <param name="building">Target building.</param>
        /// <param name="viewerId">Viewer player id.</param>
        /// <returns>True when any footprint cell is visible to the viewer.</returns>
        public bool IsBuildingVisibleTo(Building building, int viewerId)
        {
            if (building == null || AreAllied(building.OwnerId, viewerId))
            {
                return true;
            }

            if (viewerId < 0 || viewerId >= Players.Count || Players[viewerId] == null)
            {
                return true;
            }

            int cellCol = (int) MathF.Floor(building.Center.X);
            int cellRow = (int) MathF.Floor(building.Center.Y);
            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(viewerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                VisibilityGrid grid = _visibility[p];
                if (grid.IsVisible(cellCol, cellRow))
                {
                    return true;
                }

                for (int row = building.Row; row < building.Row + building.Height; row++)
                {
                    for (int col = building.Col; col < building.Col + building.Width; col++)
                    {
                        if (grid.IsVisible(col, row))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>True when a simulation position is currently visible to the viewer.</summary>
        /// <param name="position">Position in simulation tiles.</param>
        /// <param name="viewerId">Viewer player id.</param>
        /// <returns>True when visible.</returns>
        public bool IsPositionVisibleTo(Vector2 position, int viewerId)
        {
            if (viewerId < 0 || viewerId >= Players.Count || Players[viewerId] == null)
            {
                return true;
            }

            for (int p = 0; p < _visibility.Count; p++)
            {
                if (!AreAllied(viewerId, p) || _visibility[p] == null)
                {
                    continue;
                }

                if (_visibility[p].IsPositionVisible(position))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Computes the default loadout of a unit, optionally trained at a specific building.</summary>
        /// <param name="def">Unit definition.</param>
        /// <param name="trainedAt">Building where the unit was trained, or null for initial units.</param>
        /// <param name="player">Owner player (used to pick the best available ranged weapon).</param>
        /// <returns>The loadout the unit starts with.</returns>
        public Loadout DefaultLoadout(UnitDef def, BuildingDef trainedAt, PlayerState player)
        {
            if (!def.CanEquipWeapons && !def.CanEquipShield)
            {
                return new Loadout(def.DefaultPrimaryWeapon, def.DefaultSecondaryWeapon, def.DefaultShield);
            }

            string primary = def.DefaultPrimaryWeapon;
            if (trainedAt != null && trainedAt.TrainingMode == "ranged")
            {
                primary = PickBestRangedWeapon(player);
            }

            bool primaryRanged = Db.TryEquipment(primary, out EquipmentDef primaryDef) && primaryDef.Ranged;
            string shield = primaryRanged ? string.Empty : def.DefaultShield;
            if (string.IsNullOrEmpty(shield) || !player.AvailableEquipment.Contains(shield))
            {
                shield = string.Empty;
            }

            string secondary = def.DefaultSecondaryWeapon ?? string.Empty;
            if (!string.IsNullOrEmpty(secondary) && (!player.AvailableEquipment.Contains(secondary) || secondary == primary))
            {
                secondary = string.Empty;
            }

            return new Loadout(primary, secondary, shield);
        }

        /// <summary>Returns the best ranged weapon the player has available, or "short_bow" as fallback.</summary>
        private string PickBestRangedWeapon(PlayerState player)
        {
            string best = "short_bow";
            float bestDamage = 0f;
            foreach (EquipmentDef equipment in Db.Equipment)
            {
                if (equipment.Kind == "weapon" && equipment.Ranged && !equipment.Hidden && equipment.Family != "siege" &&
                    player.AvailableEquipment.Contains(equipment.Id) && equipment.Damage > bestDamage)
                {
                    bestDamage = equipment.Damage;
                    best = equipment.Id;
                }
            }

            return best;
        }

        /// <summary>Enqueues a command to be applied at the start of the next tick.</summary>
        /// <param name="command">The command.</param>
        public void Enqueue(SimCommand command)
        {
            if (command != null)
            {
                _commands.Add(command);
            }
        }

        /// <summary>Adds an event to the output queue.</summary>
        internal void Emit(SimEvent simEvent)
        {
            Events.Add(simEvent);
        }

        /// <summary>Adds a HUD alert event from a localization key.</summary>
        /// <param name="key">Localization key of the message.</param>
        /// <param name="kind">Severity.</param>
        /// <param name="args">Optional format arguments.</param>
        public void Alert(string key, AlertKind kind = AlertKind.Info, params object[] args)
        {
            Emit(new AlertEvent { Key = key, Args = args ?? System.Array.Empty<object>(), Kind = kind });
        }

        /// <summary>Adds a HUD alert event carrying a world position for minimap pings and click-to-jump notifications.</summary>
        /// <param name="position">World position in simulation coordinates.</param>
        /// <param name="key">Localization key of the message.</param>
        /// <param name="kind">Severity.</param>
        /// <param name="args">Optional format arguments.</param>
        public void AlertAt(Vector2 position, string key, AlertKind kind = AlertKind.Info, params object[] args)
        {
            Emit(new AlertEvent
            {
                Key = key,
                Args = args ?? System.Array.Empty<object>(),
                Kind = kind,
                HasWorldPosition = true,
                WorldPosition = position
            });
        }

        /// <summary>Returns and clears every event emitted since the previous call.</summary>
        public List<SimEvent> DrainEvents()
        {
            List<SimEvent> drained = new List<SimEvent>(Events);
            Events.Clear();
            return drained;
        }

        /// <summary>Advances the simulation by one fixed tick.</summary>
        public void Step()
        {
            if (Ended)
            {
                ApplyCommands();
                CleanupDead();
                return;
            }

            float dt = Delta;
            Tick++;
            Time += dt;

            ApplyCommands();
            UpdateRetraining(dt);
            ProcessPathQueue();
            UpdateMovement(dt);
            UpdateAnimals(dt);
            SyncBoardedUnits();
            UpdateTraps();
            for (int i = 0; i < Ais.Count; i++)
            {
                Ais[i].Tick(dt);
            }
            UpdateEconomy(dt);
            UpdateStatuses(dt);
            UpdateHealingZones(dt);
            UpdateFires(dt);
            UpdateBuildingAuras(dt);
            UpdateCombat(dt);
            CleanupDead();
            UpdateUpkeepAndStarvation(dt);
            UpdateVisibility();
            Mission.Tick(dt);

            if (Mission.IsFinished)
            {
                Ended = true;
                Victory = Mission.Victory;
            }
        }

        /// <summary>Advances the simulation by several ticks.</summary>
        /// <param name="ticks">Number of fixed ticks.</param>
        public void StepMany(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                Step();
            }
        }

        /// <summary>Allocates a new unique entity id.</summary>
        public int NextId() => _nextId++;

        // ------------------------------------------------------------------
        // Entity lookup helpers
        // ------------------------------------------------------------------

        /// <summary>Tries to resolve an entity id to a unit.</summary>
        public bool TryGetUnit(int id, out Unit unit) => UnitsById.TryGetValue(id, out unit) && unit != null && !unit.IsDead;

        /// <summary>Tries to resolve an entity id to a living building.</summary>
        public bool TryGetBuilding(int id, out Building building) => BuildingsById.TryGetValue(id, out building) && building != null && !building.IsDead;

        /// <summary>Tries to resolve an entity id to a resource node.</summary>
        public bool TryGetNode(int id, out ResourceNode node) => NodesById.TryGetValue(id, out node) && node != null && !node.Depleted;

        /// <summary>Tries to resolve an entity id to a corpse.</summary>
        public bool TryGetCorpse(int id, out Corpse corpse) => CorpsesById.TryGetValue(id, out corpse) && corpse != null && !corpse.Removed;

        /// <summary>
        ///     Resolves the position, target radius and owner of any entity id (unit, building, node or corpse).
        /// </summary>
        /// <param name="id">Entity id.</param>
        /// <param name="position">Receives the centre position.</param>
        /// <param name="radius">Receives the radius used for range checks.</param>
        /// <param name="ownerId">Receives the owner player id (-1 for neutral).</param>
        /// <param name="isBuilding">True when the id belongs to a building.</param>
        /// <returns>True when the entity exists.</returns>
        public bool TryGetEntity(int id, out Vector2 position, out float radius, out int ownerId, out bool isBuilding)
        {
            if (TryGetUnit(id, out Unit unit))
            {
                if (unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    position = default;
                    radius = 0f;
                    ownerId = -1;
                    isBuilding = false;
                    return false;
                }

                position = unit.Pos;
                radius = SimConstants.UnitRadius;
                ownerId = unit.OwnerId;
                isBuilding = false;
                return true;
            }

            if (TryGetBuilding(id, out Building building))
            {
                position = building.Center;
                radius = MathF.Max(building.Width, building.Height) * 0.5f;
                ownerId = building.OwnerId;
                isBuilding = true;
                return true;
            }

            if (TryGetNode(id, out ResourceNode node))
            {
                position = node.Center;
                radius = 0.35f;
                ownerId = -1;
                isBuilding = false;
                return true;
            }

            if (TryGetCorpse(id, out Corpse corpse))
            {
                position = corpse.Pos;
                radius = 0.3f;
                ownerId = corpse.VictimOwnerId;
                isBuilding = false;
                return true;
            }

            position = default;
            radius = 0f;
            ownerId = -1;
            isBuilding = false;
            return false;
        }

        // ------------------------------------------------------------------
        // Player economy helpers
        // ------------------------------------------------------------------

        /// <summary>Gets the player state by id.</summary>
        public PlayerState Player(int id) => Players[id];

        /// <summary>Largest storage cap among the three resources (compatibility helper).</summary>
        public float GetStorageCap(PlayerState player)
        {
            return MathF.Max(GetStorageCap(player, ResourceKind.Gold),
                MathF.Max(GetStorageCap(player, ResourceKind.Wood), GetStorageCap(player, ResourceKind.Food)));
        }

        /// <summary>True when a building's storage covers the given resource kind.</summary>
        /// <param name="def">Building definition.</param>
        /// <param name="kind">Resource kind.</param>
        /// <returns>True when the building stores that resource.</returns>
        public static bool StorageCovers(BuildingDef def, ResourceKind kind)
        {
            if (def == null)
            {
                return false;
            }

            string room = string.IsNullOrEmpty(def.StorageResource) ? "all" : def.StorageResource;
            switch (room)
            {
                case "all": return true;
                case "gold": return kind == ResourceKind.Gold;
                case "wood": return kind == ResourceKind.Wood;
                case "food": return kind == ResourceKind.Food;
                case "goldWood": return kind == ResourceKind.Gold || kind == ResourceKind.Wood;
                default: return false;
            }
        }

        /// <summary>Storage capacity of a player for one resource kind.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="kind">Resource kind.</param>
        /// <returns>Capacity including base storage and completed buildings that store that resource.</returns>
        public float GetStorageCap(PlayerState player, ResourceKind kind)
        {
            float cap = SimConstants.BaseStorage;
            foreach (Building building in Buildings)
            {
                if (!building.IsDead && building.OwnerId == player.Id && building.Complete && StorageCovers(building.Def, kind))
                {
                    cap += building.Def.StorageBonus;
                }
            }

            return cap;
        }

        /// <summary>Population cap granted by completed buildings.</summary>
        public int GetPopCap(PlayerState player)
        {
            int cap = 0;
            foreach (Building building in Buildings)
            {
                if (!building.IsDead && building.OwnerId == player.Id && building.Complete)
                {
                    cap += building.Def.PopCapBonus;
                }
            }

            return cap;
        }

        /// <summary>Population currently used by alive units plus units reserved in queues.</summary>
        public int GetPopUsed(PlayerState player)
        {
            int used = 0;
            foreach (Unit unit in Units)
            {
                if (!unit.IsDead && unit.OwnerId == player.Id)
                {
                    used += unit.Def.Pop;
                }
            }

            foreach (Building building in Buildings)
            {
                if (building.IsDead || building.OwnerId != player.Id)
                {
                    continue;
                }

                foreach (QueueItem item in building.Queue)
                {
                    if (item.Kind == QueueKind.Unit && Db.TryUnit(item.DefId, out UnitDef def))
                    {
                        used += def.Pop;
                    }
                }
            }

            return used;
        }

        /// <summary>Counts alive buildings of a player with the given definition id.</summary>
        public int CountBuildings(int playerId, string defId, bool includeIncomplete = true)
        {
            int count = 0;
            foreach (Building building in Buildings)
            {
                if (!building.IsDead && building.OwnerId == playerId && (building.DefId == defId || building.BaseDefId == defId) && (includeIncomplete || building.Complete))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>True when two players are allies (same id or sharing a positive team number).</summary>
        /// <param name="playerA">First player id.</param>
        /// <param name="playerB">Second player id.</param>
        /// <returns>True for the same player or teammates.</returns>
        public bool AreAllied(int playerA, int playerB)
        {
            if (playerA < 0 || playerB < 0)
            {
                return false;
            }

            if (playerA == playerB)
            {
                return true;
            }

            if (playerA >= Players.Count || playerB >= Players.Count)
            {
                return false;
            }

            PlayerState a = Players[playerA];
            PlayerState b = Players[playerB];
            return a != null && b != null && a.Team > 0 && a.Team == b.Team;
        }

        /// <summary>True when two owners are hostile (neither identical nor teammates).</summary>
        /// <param name="ownerA">First owner id.</param>
        /// <param name="ownerB">Second owner id.</param>
        /// <returns>True when the players may attack each other.</returns>
        public bool AreHostile(int ownerA, int ownerB) => ownerA >= 0 && ownerB >= 0 && !AreAllied(ownerA, ownerB);

        /// <summary>True when the player can pay the given amounts.</summary>
        public bool CanAfford(PlayerState player, int gold, int wood, int food)
            => player.Gold >= gold && player.Wood >= wood && player.Food >= food;

        /// <summary>Deducts resources when the player can afford them.</summary>
        /// <returns>True when the resources were deducted.</returns>
        public bool Spend(PlayerState player, int gold, int wood, int food)
        {
            if (!CanAfford(player, gold, wood, food))
            {
                return false;
            }

            player.Gold -= gold;
            player.Wood -= wood;
            player.Food -= food;
            return true;
        }

        /// <summary>Adds resources respecting the storage cap and tracks cumulative collection.</summary>
        /// <param name="player">Receiving player.</param>
        /// <param name="kind">Resource kind.</param>
        /// <param name="amount">Amount to add.</param>
        /// <param name="collected">True when the amount counts towards collection objectives.</param>
        /// <returns>The amount actually added.</returns>
        public float AddResource(PlayerState player, ResourceKind kind, float amount, bool collected = true)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            float cap = GetStorageCap(player, kind);
            float current = GetResource(player, kind);
            float added = MathF.Min(amount, MathF.Max(0f, cap - current));
            if (added <= 0f)
            {
                return 0f;
            }

            SetResource(player, kind, current + added);
            if (collected)
            {
                switch (kind)
                {
                    case ResourceKind.Gold:
                        player.TotalGoldCollected += added;
                        break;
                    case ResourceKind.Wood:
                        player.TotalWoodCollected += added;
                        break;
                    case ResourceKind.Food:
                        player.TotalFoodCollected += added;
                        break;
                }
            }

            return added;
        }

        /// <summary>Gives resources ignoring the storage cap (mission rewards and scripted income).</summary>
        public void GrantResource(PlayerState player, ResourceKind kind, float amount, bool collected = false)
        {
            SetResource(player, kind, GetResource(player, kind) + amount);
            if (collected && amount > 0f)
            {
                switch (kind)
                {
                    case ResourceKind.Gold:
                        player.TotalGoldCollected += amount;
                        break;
                    case ResourceKind.Wood:
                        player.TotalWoodCollected += amount;
                        break;
                    case ResourceKind.Food:
                        player.TotalFoodCollected += amount;
                        break;
                }
            }
        }

        /// <summary>Reads a player resource.</summary>
        public float GetResource(PlayerState player, ResourceKind kind) => kind switch
        {
            ResourceKind.Gold => player.Gold,
            ResourceKind.Wood => player.Wood,
            _ => player.Food
        };

        /// <summary>Writes a player resource.</summary>
        public void SetResource(PlayerState player, ResourceKind kind, float value)
        {
            switch (kind)
            {
                case ResourceKind.Gold:
                    player.Gold = value;
                    break;
                case ResourceKind.Wood:
                    player.Wood = value;
                    break;
                default:
                    player.Food = value;
                    break;
            }
        }

        /// <summary>Gold cost to revive a fallen hero at the main building.</summary>
        public static int HeroReviveGold(UnitDef def) => def.Gold * 2;

        /// <summary>Wood cost to revive a fallen hero at the main building.</summary>
        public static int HeroReviveWood(UnitDef def) => def.Wood;

        /// <summary>Food cost to revive a fallen hero at the main building.</summary>
        public static int HeroReviveFood(UnitDef def) => def.Food;

        /// <summary>True when the player can field the equipment (initially, crafted, researched or salvaged stock).</summary>
        public bool IsEquipmentAvailable(PlayerState player, string equipmentId)
            => UnitDesigner.HasAccess(player, equipmentId);

        /// <summary>True when a building can be placed by the player (completed prerequisite building and required technology).</summary>
        /// <param name="player">Player attempting to build.</param>
        /// <param name="def">Building definition.</param>
        /// <returns>True when the building is unlocked.</returns>
        public bool IsBuildingUnlocked(PlayerState player, BuildingDef def)
        {
            return IsBuildingUnlocked(player, def, out _, out _);
        }

        /// <summary>Explains why a building is locked for a player.</summary>
        /// <param name="player">Player attempting to build.</param>
        /// <param name="def">Building definition.</param>
        /// <param name="reasonKey">Localization key of the unmet requirement, or empty when unlocked.</param>
        /// <param name="requirementName">Localized name of the required building or technology.</param>
        /// <returns>True when the building is unlocked.</returns>
        public bool IsBuildingUnlocked(PlayerState player, BuildingDef def, out string reasonKey, out string requirementName)
        {
            reasonKey = string.Empty;
            requirementName = string.Empty;
            if (player == null || def == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(def.RequiresBuilding) && CountBuildings(player.Id, def.RequiresBuilding, false) == 0)
            {
                reasonKey = "place.requires_building";
                requirementName = Db.TryBuilding(def.RequiresBuilding, out BuildingDef required) ? Localization.Loc.T(required.Name) : def.RequiresBuilding;
                return false;
            }

            if (!string.IsNullOrEmpty(def.RequiresTech) && !player.Techs.Contains(def.RequiresTech))
            {
                reasonKey = "place.requires_tech";
                requirementName = Db.TryTech(def.RequiresTech, out TechDef requiredTech) ? Localization.Loc.T(requiredTech.Name) : def.RequiresTech;
                return false;
            }

            return true;
        }

        /// <summary>Returns the buildable buildings of a player's faction that are currently unlocked, in data order.</summary>
        /// <param name="player">Player whose unlock state is queried.</param>
        /// <returns>Unlocked building definitions.</returns>
        public List<BuildingDef> GetUnlockedBuildings(PlayerState player)
        {
            List<BuildingDef> unlocked = new List<BuildingDef>();
            if (player == null)
            {
                return unlocked;
            }

            foreach (BuildingDef def in Db.BuildableBuildings(player.Faction))
            {
                if (IsBuildingUnlocked(player, def))
                {
                    unlocked.Add(def);
                }
            }

            return unlocked;
        }

        /// <summary>True when a unit can be trained by the player, including gated reward units.</summary>
        /// <param name="player">Player attempting to train the unit.</param>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>False when the unit is a reward locked for this player.</returns>
        public bool IsUnitUnlocked(PlayerState player, string unitId)
        {
            if (player == null || !Db.TryUnit(unitId, out UnitDef def))
            {
                return false;
            }

            if (!Missions.CampaignRewardCatalog.IsGatedUnit(def.Id))
            {
                return true;
            }

            return player.UnlockedUnits.Contains(def.Id);
        }

        /// <summary>Unlocks a campaign-reward unit for a player in this match.</summary>
        /// <param name="player">Target player.</param>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>True when the unit was newly unlocked.</returns>
        public bool UnlockUnitForPlayer(PlayerState player, string unitId)
        {
            if (player == null || !Db.TryUnit(unitId, out UnitDef def) || def.Faction != player.Faction ||
                !Missions.CampaignRewardCatalog.IsGatedUnit(def.Id))
            {
                return false;
            }

            return player.UnlockedUnits.Add(def.Id);
        }

        /// <summary>Unlocks several campaign-reward units for a player, ignoring ids of other factions.</summary>
        /// <param name="player">Target player.</param>
        /// <param name="unitIds">Unit ids to unlock.</param>
        /// <returns>Number of newly unlocked units.</returns>
        public int UnlockUnitsForPlayer(PlayerState player, IEnumerable<string> unitIds)
        {
            if (player == null || unitIds == null)
            {
                return 0;
            }

            int added = 0;
            foreach (string unitId in unitIds)
            {
                if (UnlockUnitForPlayer(player, unitId))
                {
                    added++;
                }
            }

            return added;
        }

        /// <summary>True when the equipment is researchable now and has not been crafted yet.</summary>
        public bool CanCraftEquipment(PlayerState player, string equipmentId)
        {
            if (!Db.TryEquipment(equipmentId, out EquipmentDef def) || !def.NeedsCrafting)
            {
                return false;
            }

            return player.Techs.Contains(def.Tech) && !player.CraftedEquipment.Contains(equipmentId);
        }

        /// <summary>
        ///     Debug/testing helper: grants every technology and equipment piece of the catalogue to
        ///     a player, applying each passive technology bonus once. Idempotent.
        /// </summary>
        /// <param name="player">Player to unlock content for.</param>
        /// <returns>Number of newly unlocked technologies and equipment pieces.</returns>
        public int UnlockAllContentForTesting(PlayerState player)
        {
            if (player == null)
            {
                return 0;
            }

            int added = 0;
            foreach (TechDef tech in Db.Techs)
            {
                if (player.Techs.Add(tech.Id))
                {
                    ApplyTechEffect(player, tech);
                    added++;
                }
            }

            foreach (EquipmentDef equipment in Db.Equipment)
            {
                if (player.AvailableEquipment.Add(equipment.Id))
                {
                    added++;
                }

                player.CraftedEquipment.Add(equipment.Id);
            }

            foreach (string unitId in Missions.CampaignRewardCatalog.AllGatedUnitIds())
            {
                if (Db.TryUnit(unitId, out UnitDef def) && def.Faction == player.Faction && player.UnlockedUnits.Add(def.Id))
                {
                    added++;
                }
            }

            return added;
        }

#if DEBUG
        /// <summary>
        ///     Debug/testing helper: reveals the whole map to every human player for a long
        ///     session so late-game content and enemy bases can be inspected immediately.
        /// </summary>
        public void RevealMapForTesting()
        {
            float radius = MathF.Max(Map.Width, Map.Height) * 2f;
            Vector2 center = new Vector2(Map.Width * 0.5f, Map.Height * 0.5f);
            for (int i = 0; i < _visibility.Count; i++)
            {
                if (_visibility[i] != null && i < Players.Count && Players[i] != null && Players[i].IsHuman)
                {
                    RevealPulse(i, center, radius, 86400f);
                }
            }

            UpdateVisibility();
        }

        /// <summary>Debug/testing helper: resolves the mission immediately as victory or defeat.</summary>
        /// <param name="victory">True for a local victory, false for a defeat.</param>
        public void ForceFinishForTesting(bool victory)
        {
            if (Mission == null || Mission.IsFinished)
            {
                return;
            }

            Mission.ForceFinishForTesting(victory);
            Ended = true;
            Victory = Mission.Victory;
        }
#endif

        /// <summary>Makes an equipment type available to a player (crafting or salvage).</summary>
        public void UnlockEquipment(PlayerState player, string equipmentId, string source)
        {
            if (player.AvailableEquipment.Add(equipmentId))
            {
                if (source == "crafted")
                {
                    player.CraftedEquipment.Add(equipmentId);
                }

                Emit(new EquipmentUnlockedEvent { PlayerId = player.Id, EquipmentId = equipmentId, Source = source });
            }
        }

        // ------------------------------------------------------------------
        // Combat stat helpers
        // ------------------------------------------------------------------

        /// <summary>Effective armour fraction (0..0.75) of a unit including shield and technologies.</summary>
        public float GetUnitArmor(Unit unit)
        {
            float armor = unit.Def.Armor + Player(unit.OwnerId).ArmorBonus + unit.SkillArmorBonus;
            if (unit.Loadout.HasShield && Db.TryEquipment(unit.Loadout.Shield, out EquipmentDef shield))
            {
                armor += shield.ArmorBonus;
            }

            armor += GetGuardAuraArmorBonus(unit);
            if (TryGetStatusMagnitude(unit, StatusKind.ArmorBreak, out float armorBreak))
            {
                armor -= armorBreak;
            }

            return SimMath.Clamp(armor, 0f, 0.75f);
        }

        /// <summary>Best passive armour bonus from nearby crewed allied stationary shields.</summary>
        public float GetGuardAuraArmorBonus(Unit unit)
        {
            if (unit == null || unit.IsDead || unit.Def == null)
            {
                return 0f;
            }

            float best = 0f;
            foreach (Unit other in Units)
            {
                if (other == null || other.IsDead || other.Id == unit.Id || other.Def == null ||
                    other.Def.GuardAuraRadius <= 0f || other.Def.GuardAuraArmorBonus <= 0f ||
                    !AreAllied(other.OwnerId, unit.OwnerId) || !HasEnoughCrew(other))
                {
                    continue;
                }

                if (Vector2.DistanceSquared(other.Pos, unit.Pos) <= other.Def.GuardAuraRadius * other.Def.GuardAuraRadius &&
                    other.Def.GuardAuraArmorBonus > best)
                {
                    best = other.Def.GuardAuraArmorBonus;
                }
            }

            return best;
        }

        /// <summary>Total damage multiplier of an attacker: techs, auras, hero level and timed buffs.</summary>
        public float GetUnitDamageMultiplier(Unit attacker)
        {
            float multiplier = Player(attacker.OwnerId).DamageMultiplier;
            if (Time < attacker.BuffDamageUntil)
            {
                multiplier *= attacker.BuffDamageMultiplier;
            }

            if (Time < attacker.AbilityBuffUntil)
            {
                multiplier *= attacker.AbilityBuffMultiplier;
            }

            if (attacker.Def.IsHero)
            {
                multiplier *= 1f + 0.1f * (attacker.Level - 1);
                multiplier *= 1f + attacker.SkillDamageBonus;
            }

            float commandBonus = 0f;
            float buildingAura = 1f;
            float unitAura = 1f;
            if (_cacheTick == Tick && _commandAuraCache.TryGetValue(attacker.Id, out float cachedCommand))
            {
                commandBonus = cachedCommand;
                _buildingAuraCache.TryGetValue(attacker.Id, out buildingAura);
                _auraMultiplierCache.TryGetValue(attacker.Id, out unitAura);
            }
            else
            {
                commandBonus = ComputeCommandAura(attacker);
                buildingAura = ComputeBuildingAura(attacker);
                unitAura = GetAuraMultiplier(attacker);
            }

            if (TryGetStatusMagnitude(attacker, StatusKind.DamageBuff, out float damageBuff))
            {
                multiplier *= 1f + damageBuff;
            }

            if (!attacker.Def.IsHero && attacker.VeteranLevel > 1)
            {
                multiplier *= 1f + 0.08f * (attacker.VeteranLevel - 1);
            }

            multiplier *= 1f + commandBonus;
            multiplier *= buildingAura;
            multiplier *= unitAura;
            multiplier *= GetUnitLoadDamageMultiplier(attacker);
            return multiplier;
        }

        /// <summary>
        /// Computes the command aura using the specified attacker
        /// </summary>
        /// <param name="attacker">The attacker</param>
        /// <returns>The command bonus</returns>
        private float ComputeCommandAura(Unit attacker)
        {
            float commandBonus = 0f;
            foreach (Unit other in Units)
            {
                if (other.IsDead || !AreAllied(other.OwnerId, attacker.OwnerId) || other.SkillAuraBonus <= 0f)
                {
                    continue;
                }

                if (Vector2.Distance(other.Pos, attacker.Pos) <= other.SkillAuraRadius && other.SkillAuraBonus > commandBonus)
                {
                    commandBonus = other.SkillAuraBonus;
                }
            }

            return commandBonus;
        }

        /// <summary>
        /// Computes the building aura using the specified attacker
        /// </summary>
        /// <param name="attacker">The attacker</param>
        /// <returns>The building aura</returns>
        private float ComputeBuildingAura(Unit attacker)
        {
            float buildingAura = 1f;
            foreach (Building building in Buildings)
            {
                if (building.IsDead || !building.Complete || !AreAllied(building.OwnerId, attacker.OwnerId) ||
                    building.Def.AuraRadius <= 0f || building.Def.AuraDamageMultiplier <= 1f)
                {
                    continue;
                }

                if (Vector2.Distance(building.Center, attacker.Pos) <= building.Def.AuraRadius &&
                    building.Def.AuraDamageMultiplier > buildingAura)
                {
                    buildingAura = building.Def.AuraDamageMultiplier;
                }
            }

            return buildingAura;
        }

        /// <summary>Best active damage aura affecting the unit (support units such as the flute player).</summary>
        public float GetAuraMultiplier(Unit unit)
        {
            if (unit != null && _cacheTick == Tick && _auraMultiplierCache.TryGetValue(unit.Id, out float cached))
            {
                return cached;
            }

            float best = 1f;
            foreach (Unit other in Units)
            {
                if (other.IsDead || !AreAllied(other.OwnerId, unit.OwnerId) || other.Def == null || other.Def.Aura <= 0f)
                {
                    continue;
                }

                float distance = Vector2.Distance(other.Pos, unit.Pos);
                if (distance <= other.Def.Aura && other.Def.AuraDamageMultiplier > best)
                {
                    best = other.Def.AuraDamageMultiplier;
                }
            }

            return best;
        }

        /// <summary>Rebuilds per-tick aura caches once before combat queries using physics broadphase queries.</summary>
        private void RefreshCombatCaches()
        {
            if (_cacheTick == Tick || Physics == null)
            {
                return;
            }

            _cacheTick = Tick;
            _auraMultiplierCache.Clear();
            _commandAuraCache.Clear();
            _buildingAuraCache.Clear();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                float buildingAura = 1f;
                for (int b = 0; b < Buildings.Count; b++)
                {
                    Building building = Buildings[b];
                    if (building.IsDead || !building.Complete || !AreAllied(building.OwnerId, unit.OwnerId) ||
                        building.Def.AuraRadius <= 0f || building.Def.AuraDamageMultiplier <= 1f)
                    {
                        continue;
                    }

                    if (building.Def.AuraDamageMultiplier > buildingAura &&
                        Vector2.Distance(building.Center, unit.Pos) <= building.Def.AuraRadius)
                    {
                        buildingAura = building.Def.AuraDamageMultiplier;
                    }
                }

                _auraMultiplierCache[unit.Id] = 1f;
                _commandAuraCache[unit.Id] = 0f;
                _buildingAuraCache[unit.Id] = buildingAura;
            }

            // Only aura providers need a broadphase query; their results update nearby allies.
            for (int i = 0; i < Units.Count; i++)
            {
                Unit provider = Units[i];
                if (provider.IsDead || provider.BoardedIn >= 0 || provider.CrewOf >= 0 || provider.GarrisonBuildingId >= 0 || provider.Def == null)
                {
                    continue;
                }

                float radius = 0f;
                if (provider.Def.Aura > 0f)
                {
                    radius = MathF.Max(radius, provider.Def.Aura);
                }

                if (provider.SkillAuraBonus > 0f && provider.SkillAuraRadius > 0f)
                {
                    radius = MathF.Max(radius, provider.SkillAuraRadius);
                }

                if (radius <= 0f)
                {
                    continue;
                }

                Physics.QueryUnits(provider.Pos, radius, _queryScratch);
                for (int k = 0; k < _queryScratch.Count; k++)
                {
                    if (!TryGetUnit(_queryScratch[k], out Unit other) || other.BoardedIn >= 0 || other.CrewOf >= 0 || other.GarrisonBuildingId >= 0 ||
                        !AreAllied(other.OwnerId, provider.OwnerId))
                    {
                        continue;
                    }

                    float distance = Vector2.Distance(provider.Pos, other.Pos);
                    if (provider.Def.Aura > 0f && distance <= provider.Def.Aura &&
                        provider.Def.AuraDamageMultiplier > _auraMultiplierCache[other.Id])
                    {
                        _auraMultiplierCache[other.Id] = provider.Def.AuraDamageMultiplier;
                    }

                    if (provider.SkillAuraBonus > 0f && distance <= provider.SkillAuraRadius &&
                        provider.SkillAuraBonus > _commandAuraCache[other.Id])
                    {
                        _commandAuraCache[other.Id] = provider.SkillAuraBonus;
                    }
                }
            }
        }

        /// <summary>Computes the damage of one hit of a weapon against a unit.</summary>
        public float ComputeDamageAgainstUnit(Unit attacker, EquipmentDef weapon, Unit target)
        {
            float raw = weapon.Damage * SimMath.DamageTypeMultiplier(weapon.DamageType, target.Def.ArmorType);
            raw *= 1f - GetUnitArmor(target);
            raw *= GetUnitDamageMultiplier(attacker);
            raw *= GetWeaponMultiplier(attacker, weapon);
            return MathF.Max(1f, raw);
        }

        /// <summary>Extra multiplier for a weapon from ranged and siege technologies.</summary>
        /// <param name="attacker">Attacking unit.</param>
        /// <param name="weapon">Weapon used for the hit.</param>
        /// <returns>Combined multiplier.</returns>
        public float GetWeaponMultiplier(Unit attacker, EquipmentDef weapon)
        {
            if (attacker == null || attacker.OwnerId < 0 || attacker.OwnerId >= Players.Count || Players[attacker.OwnerId] == null)
            {
                return 1f;
            }

            PlayerState player = Players[attacker.OwnerId];
            float multiplier = 1f;
            if (weapon != null && weapon.Ranged)
            {
                multiplier *= player.RangedDamageMultiplier;
            }

            if (attacker.Def != null && attacker.Def.Class == "siege")
            {
                multiplier *= player.SiegeDamageMultiplier;
            }

            return multiplier;
        }

        /// <summary>Computes the damage of one hit of a weapon against a building.</summary>
        public float ComputeDamageAgainstBuilding(Unit attacker, EquipmentDef weapon, Building target)
        {
            float raw = weapon.Damage * weapon.VsBuilding;
            raw *= 1f - SimMath.Clamp(target.Def.Armor, 0f, 0.9f);
            raw *= GetUnitDamageMultiplier(attacker);
            raw *= GetWeaponMultiplier(attacker, weapon);
            if (target.Def.FireVulnerable &&
                (weapon.DamageType == "fire" || (attacker.Def != null && attacker.Def.AbilityEffect == "areaDamage")))
            {
                raw *= 2f;
            }

            return MathF.Max(1f, raw);
        }

        /// <summary>Returns the weapon the unit should currently swing at the given target distance.</summary>
        /// <param name="unit">The attacker.</param>
        /// <param name="targetDistance">Edge distance to the target.</param>
        public EquipmentDef PickWeapon(Unit unit, float targetDistance)
        {
            EquipmentDef primary = GetLoadoutWeapon(unit, unit.Loadout.Primary);
            EquipmentDef secondary = unit.Loadout.HasSecondary ? GetLoadoutWeapon(unit, unit.Loadout.Secondary) : null;
            if (secondary == null)
            {
                return primary;
            }

            bool primaryInRange = targetDistance <= primary.Range + SimConstants.RangeTolerance;
            bool secondaryInRange = targetDistance <= secondary.Range + SimConstants.RangeTolerance;
            if (unit.WeaponPreference == WeaponPreference.Primary && primaryInRange)
            {
                return primary;
            }

            if (unit.WeaponPreference == WeaponPreference.Secondary && secondaryInRange)
            {
                return secondary;
            }

            if (!primaryInRange && secondaryInRange)
            {
                return secondary;
            }

            if (primaryInRange && secondaryInRange)
            {
                return primary.Ranged == secondary.Ranged
                    ? (secondary.Damage > primary.Damage ? secondary : primary)
                    : (targetDistance <= 1.6f ? (primary.Ranged ? secondary : primary) : primary);
            }

            return primary;
        }

        /// <summary>
        /// Gets the loadout weapon using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="weaponId">The weapon id</param>
        /// <returns>The equipment def</returns>
        private EquipmentDef GetLoadoutWeapon(Unit unit, string weaponId)
        {
            if (!string.IsNullOrEmpty(weaponId) && Db.TryEquipment(weaponId, out EquipmentDef def) && def.Kind == "weapon")
            {
                return def;
            }

            return Db.EquipmentById(unit.Def.DefaultPrimaryWeapon);
        }

        /// <summary>True when the unit has any weapon able to reach a target at the given edge distance.</summary>
        public bool CanReachWithAnyWeapon(Unit unit, float edgeDistance)
        {
            EquipmentDef primary = PickWeapon(unit, edgeDistance);
            if (edgeDistance <= primary.Range + SimConstants.RangeTolerance)
            {
                return true;
            }

            return false;
        }

        /// <summary>Maximum range of the unit among its current weapons.</summary>
        public float GetMaxWeaponRange(Unit unit)
        {
            EquipmentDef primary = GetLoadoutWeapon(unit, unit.Loadout.Primary);
            float range = primary.Range;
            if (unit.Loadout.HasSecondary)
            {
                EquipmentDef secondary = GetLoadoutWeapon(unit, unit.Loadout.Secondary);
                range = MathF.Max(range, secondary.Range);
            }

            return range;
        }
    }
}
