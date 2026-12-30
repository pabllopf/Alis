// --------------------------------------------------------------------------
//  File:ConstructionSystem.cs
//  Alis: PROJECT Z - building, barricades, furniture, storage, generators, traps, water collectors, moving furniture and disassembly
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The construction definition class
    /// </summary>
    public sealed class ConstructionDefinition
    {
        /// <summary>
        /// The type
        /// </summary>
        public ConstructionType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, int> Materials = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The empty
        /// </summary>
        public string[] Tools = Array.Empty<string>();
        /// <summary>
        /// The carpentry
        /// </summary>
        public SkillType Skill = SkillType.Carpentry;
        /// <summary>
        /// The min skill
        /// </summary>
        public int MinSkill;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds = 8f;
    }

    /// <summary>
    /// The construction catalog class
    /// </summary>
    public static class ConstructionCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<ConstructionType, ConstructionDefinition> Map = Build();

        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The construction definition</returns>
        public static ConstructionDefinition Get(ConstructionType type) => Map[type];
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<ConstructionType, ConstructionDefinition> All => Map;
        /// <summary>
        /// The water collector
        /// </summary>
        public static readonly ConstructionType[] BuildableTypes =
        {
            ConstructionType.Wall, ConstructionType.Floor, ConstructionType.Door, ConstructionType.Window, ConstructionType.Barricade,
            ConstructionType.Fence, ConstructionType.Storage, ConstructionType.Table, ConstructionType.Bed, ConstructionType.Generator,
            ConstructionType.Trap, ConstructionType.Stairs, ConstructionType.WaterCollector
        };

        /// <summary>
        /// Adds the m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="d">The </param>
        private static void Add(Dictionary<ConstructionType, ConstructionDefinition> m, ConstructionDefinition d) { m[d.Type] = d; }
        /// <summary>
        /// Ms the pairs
        /// </summary>
        /// <param name="pairs">The pairs</param>
        /// <returns>The </returns>
        private static Dictionary<string, int> M(params object[] pairs)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = Convert.ToInt32(pairs[i + 1]);
            return d;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<ConstructionType, ConstructionDefinition> Build()
        {
            Dictionary<ConstructionType, ConstructionDefinition> m = new Dictionary<ConstructionType, ConstructionDefinition>();
            Add(m, new ConstructionDefinition { Type = ConstructionType.Wall, Name = "Wooden Wall", Description = "A solid plank wall that blocks movement, sight and the infected.", Materials = M("planks", 4, "nails", 10), Tools = new[] { "hammer" }, MinSkill = 1, TimeSeconds = 12f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Floor, Name = "Wooden Floor", Description = "Makes muddy ground clean, walkable and suitable for furniture.", Materials = M("planks", 2, "nails", 4), Tools = new[] { "hammer" }, MinSkill = 0, TimeSeconds = 6f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Door, Name = "Wooden Door", Description = "A closeable door. Barricade it to slow the dead.", Materials = M("planks", 3, "nails", 6, "metal_parts", 1), Tools = new[] { "hammer" }, MinSkill = 2, TimeSeconds = 14f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Window, Name = "Window Frame", Description = "A breakable window that lets light and sight through the wall line.", Materials = M("planks", 2, "nails", 4), Tools = new[] { "hammer" }, MinSkill = 2, TimeSeconds = 12f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Barricade, Name = "Plank Barricade", Description = "Nails boards across a door or window. Zombies must smash through it first.", Materials = M("planks", 3, "nails", 8), Tools = new[] { "hammer" }, MinSkill = 0, TimeSeconds = 8f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Fence, Name = "Wooden Fence", Description = "A low barrier for yards and chokepoints. Slows the dead; blocks movement.", Materials = M("planks", 4, "nails", 8), Tools = new[] { "hammer" }, MinSkill = 1, TimeSeconds = 12f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Storage, Name = "Storage Crate", Description = "A 40 kg crate that keeps its own inventory and contents.", Materials = M("planks", 5, "nails", 10, "metal_parts", 1), Tools = new[] { "hammer" }, MinSkill = 2, TimeSeconds = 15f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Table, Name = "Table", Description = "A simple work surface. Can be pushed to block or organise a room.", Materials = M("planks", 3, "nails", 6), Tools = new[] { "hammer" }, MinSkill = 1, TimeSeconds = 10f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Bed, Name = "Bed", Description = "A proper bed improves sleep recovery and can be moved little.", Materials = M("planks", 3, "cloth", 3, "nails", 4), Tools = new[] { "hammer" }, MinSkill = 1, TimeSeconds = 12f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Generator, Name = "Generator", Description = "Burns fuel to power nearby fridges, lights and stoves when the grid fails.", Materials = M("engine_part", 1, "electronics", 2, "wire", 3, "metal_parts", 3), Tools = new[] { "screwdriver" }, Skill = SkillType.Electrical, MinSkill = 2, TimeSeconds = 30f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Trap, Name = "Spike Trap", Description = "Place a crafted spike trap on a walkable tile. It damages the first zombies that step on it.", Materials = M("spike_trap", 1), Tools = Array.Empty<string>(), MinSkill = 0, TimeSeconds = 5f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.Stairs, Name = "Stairs Marker", Description = "A sturdy stair frame marking future roof access and storage planning.", Materials = M("planks", 6, "nails", 12, "metal_parts", 2), Tools = new[] { "hammer" }, MinSkill = 3, TimeSeconds = 25f });
            Add(m, new ConstructionDefinition { Type = ConstructionType.WaterCollector, Name = "Rain Collector", Description = "A tarpaulin funnel that gathers rainwater. The water must still be boiled or purified.", Materials = M("planks", 2, "tarp", 1, "metal_parts", 1), Tools = new[] { "hammer" }, MinSkill = 1, TimeSeconds = 12f });
            return m;
        }
    }

    /// <summary>
    /// The construction system class
    /// </summary>
    public static class ConstructionSystem
    {
        /// <summary>
        /// Hases the materials using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="def">The def</param>
        /// <returns>The bool</returns>
        public static bool HasMaterials(CharacterState c, ConstructionDefinition def)
        {
            if (c == null || def == null) return false;
            foreach (KeyValuePair<string, int> kv in def.Materials)
                if (InventorySystem.CountItem(c.Inventory, kv.Key) < kv.Value) return false;
            return true;
        }

        /// <summary>
        /// Hases the tools using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="def">The def</param>
        /// <returns>The bool</returns>
        public static bool HasTools(CharacterState c, ConstructionDefinition def)
        {
            if (c == null || def == null) return false;
            for (int i = 0; i < def.Tools.Length; i++)
                if (!InventorySystem.HasToolTag(c, def.Tools[i])) return false;
            return true;
        }

        /// <summary>
        /// Cans the build using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="type">The type</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanBuild(WorldState world, CharacterState c, ConstructionType type, int tileX, int tileY, out string reason)
        {
            reason = string.Empty;
            if (world == null || c == null || c.IsDead) { reason = "No builder."; return false; }
            ConstructionDefinition def = ConstructionCatalog.Get(type);
            Tile tile = world.TileAt(tileX, tileY);
            if (tile == null) { reason = "Outside the world."; return false; }
            float ts = ProjectZConstants.TileSize;
            float dx = (tileX + 0.5f) * ts - c.X, dy = (tileY + 0.5f) * ts - c.Y;
            if (Math.Sqrt(dx * dx + dy * dy) > 2.35f * ts) { reason = "Too far away."; return false; }
            if (!HasMaterials(c, def))
            {
                foreach (KeyValuePair<string, int> kv in def.Materials)
                    if (InventorySystem.CountItem(c.Inventory, kv.Key) < kv.Value) { reason = "Need " + (ItemDatabase.Get(kv.Key)?.Name ?? kv.Key) + " x" + kv.Value; return false; }
            }
            if (!HasTools(c, def))
            {
                for (int i = 0; i < def.Tools.Length; i++) if (!InventorySystem.HasToolTag(c, def.Tools[i])) { reason = "Need tool: " + def.Tools[i]; return false; }
            }
            if (c.Skills.Level(def.Skill) < def.MinSkill) { reason = "Requires " + EnumNames.SkillName(def.Skill) + " " + def.MinSkill; return false; }
            if (type == ConstructionType.Barricade)
            {
                if (tile.Kind != TileKind.Door && tile.Kind != TileKind.Window) { reason = "Barricades go on doors or windows."; return false; }
                if (tile.BarricadeHp >= 319f) { reason = "Barricade already fully reinforced."; return false; }
                return true;
            }
            if (GridNavigation.IsVehicleBlockingTile(world, tileX, tileY)) { reason = "A vehicle blocks that tile."; return false; }
            bool emptyBuildable = IsEmptyBuildTile(tile);
            if (!emptyBuildable) { reason = "Tile is occupied or unsuitable."; return false; }
            if (type == ConstructionType.Floor && tile.Kind == TileKind.Floor) { reason = "Already a finished floor."; return false; }
            if (type == ConstructionType.Trap)
            {
                if (tile.Kind == TileKind.Water || tile.Kind == TileKind.Door || tile.Kind == TileKind.Window) { reason = "Cannot place a trap there."; return false; }
            }
            if (type == ConstructionType.Wall && c.TileX == tileX && c.TileY == tileY) { reason = "You are standing there."; return false; }
            return true;
        }

        /// <summary>
        /// Ises the empty build tile using the specified tile
        /// </summary>
        /// <param name="tile">The tile</param>
        /// <returns>The bool</returns>
        private static bool IsEmptyBuildTile(Tile tile)
        {
            switch (tile.Kind)
            {
                case TileKind.Grass:
                case TileKind.Dirt:
                case TileKind.Rubble:
                case TileKind.Concrete:
                case TileKind.Sidewalk:
                case TileKind.Road:
                case TileKind.Floor:
                    return tile.ContainerId < 0 && !tile.HasBarricade && tile.Prop == PropKind.None;
                default: return false;
            }
        }

        /// <summary>
        /// Consumes the materials using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="def">The def</param>
        private static void ConsumeMaterials(CharacterState c, ConstructionDefinition def)
        {
            foreach (KeyValuePair<string, int> kv in def.Materials) InventorySystem.RemoveItem(c.Inventory, kv.Key, kv.Value);
        }

        /// <summary>
        /// Adds the record using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="type">The type</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="health">The health</param>
        /// <param name="label">The label</param>
        /// <param name="containerId">The container id</param>
        /// <param name="generatorId">The generator id</param>
        /// <param name="collectorId">The collector id</param>
        private static void AddRecord(WorldState world, ConstructionType type, int tx, int ty, float health, string label, int containerId = -1, int generatorId = -1, int collectorId = -1)
        {
            world.Constructions.Add(new ConstructionRecord
            {
                Id = world.NextId(), Type = type, TileX = tx, TileY = ty, Health = health, Label = label ?? string.Empty,
                ContainerId = containerId, GeneratorId = generatorId, CollectorId = collectorId
            });
        }

        /// <summary>
        /// Removes the record using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="typeFilter">The type filter</param>
        public static void RemoveRecord(WorldState world, int tx, int ty, ConstructionType? typeFilter = null)
        {
            if (world == null) return;
            for (int i = world.Constructions.Count - 1; i >= 0; i--)
            {
                ConstructionRecord r = world.Constructions[i];
                if (r.TileX != tx || r.TileY != ty) continue;
                if (typeFilter.HasValue && r.Type != typeFilter.Value) continue;
                world.Constructions.RemoveAt(i);
            }
        }

        /// <summary>
        /// Finds the record using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The construction record</returns>
        public static ConstructionRecord FindRecord(WorldState world, int tx, int ty)
        {
            for (int i = world.Constructions.Count - 1; i >= 0; i--)
                if (world.Constructions[i].TileX == tx && world.Constructions[i].TileY == ty) return world.Constructions[i];
            return null;
        }

        /// <summary>Applies a build instantly (after the timed action completes in gameplay) and modifies the tile grid, containers or utilities.</summary>
        public static bool Build(WorldState world, CharacterState c, ConstructionType type, int tileX, int tileY, List<GameEvent> events = null)
        {
            if (!CanBuild(world, c, type, tileX, tileY, out string reason))
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = reason, X = c != null ? c.X : 0f, Y = c != null ? c.Y : 0f });
                return false;
            }
            ConstructionDefinition def = ConstructionCatalog.Get(type);
            Tile tile = world.TileAt(tileX, tileY);
            ConsumeMaterials(c, def);
            int skillLevel = c.Skills.Level(def.Skill);
            int carpentry = c.Skills.Level(SkillType.Carpentry);
            float ts = ProjectZConstants.TileSize;
            float cx = (tileX + 0.5f) * ts, cy = (tileY + 0.5f) * ts;
            switch (type)
            {
                case ConstructionType.Wall:
                    tile.Kind = TileKind.Wall; tile.PlayerBuilt = true; tile.Prop = PropKind.None; tile.Open = false;
                    tile.MaxStructureHp = 180f + carpentry * 22f; tile.StructureHp = tile.MaxStructureHp;
                    AddRecord(world, type, tileX, tileY, tile.StructureHp, def.Name);
                    break;
                case ConstructionType.Floor:
                    tile.Kind = TileKind.Floor; tile.PlayerBuilt = true; tile.Prop = PropKind.None;
                    if (tile.BuildingId < 0) tile.BuildingId = -1;
                    AddRecord(world, type, tileX, tileY, 60f, def.Name);
                    break;
                case ConstructionType.Door:
                    tile.Kind = TileKind.Door; tile.Open = false; tile.Locked = false; tile.PlayerBuilt = true; tile.Broken = false;
                    tile.Prop = PropKind.None; tile.ContainerId = -1;
                    tile.MaxStructureHp = 110f + carpentry * 12f; tile.StructureHp = tile.MaxStructureHp;
                    AddRecord(world, type, tileX, tileY, tile.StructureHp, def.Name);
                    break;
                case ConstructionType.Window:
                    tile.Kind = TileKind.Window; tile.Open = false; tile.Locked = false; tile.PlayerBuilt = true; tile.Broken = false;
                    tile.Prop = PropKind.None; tile.ContainerId = -1;
                    tile.MaxStructureHp = 50f + carpentry * 6f; tile.StructureHp = tile.MaxStructureHp;
                    AddRecord(world, type, tileX, tileY, tile.StructureHp, def.Name);
                    break;
                case ConstructionType.Barricade:
                    if (tile.Kind == TileKind.Door) tile.Open = false;
                    float add = 140f + carpentry * 12f;
                    tile.MaxBarricadeHp = 320f;
                    tile.BarricadeHp = Math.Min(tile.MaxBarricadeHp, tile.BarricadeHp + add);
                    ConstructionRecord existing = FindRecord(world, tileX, tileY);
                    if (existing != null && existing.Type == ConstructionType.Barricade) existing.Health = tile.BarricadeHp;
                    else AddRecord(world, type, tileX, tileY, tile.BarricadeHp, def.Name);
                    break;
                case ConstructionType.Fence:
                    tile.Kind = TileKind.Fence; tile.PlayerBuilt = true; tile.Prop = PropKind.None; tile.Open = false;
                    tile.MaxStructureHp = 95f + carpentry * 10f; tile.StructureHp = tile.MaxStructureHp;
                    AddRecord(world, type, tileX, tileY, tile.StructureHp, def.Name);
                    break;
                case ConstructionType.Storage:
                {
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.Crate; tile.PlayerBuilt = true;
                    WorldContainer container = new WorldContainer
                    {
                        Id = world.NextId(), TileX = tileX, TileY = tileY, Kind = ContainerKind.Crate, Name = "Storage Crate",
                        BuildingId = tile.BuildingId, CapacityKg = 40f, Searched = true
                    };
                    world.Containers.Add(container);
                    tile.ContainerId = container.Id;
                    tile.MaxStructureHp = 90f; tile.StructureHp = 90f;
                    AddRecord(world, type, tileX, tileY, 90f, def.Name, container.Id);
                    break;
                }
                case ConstructionType.Table:
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.Table; tile.PlayerBuilt = true;
                    tile.MaxStructureHp = 45f; tile.StructureHp = 45f;
                    AddRecord(world, type, tileX, tileY, 45f, def.Name);
                    break;
                case ConstructionType.Bed:
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.Bed; tile.PlayerBuilt = true;
                    tile.MaxStructureHp = 55f; tile.StructureHp = 55f;
                    AddRecord(world, type, tileX, tileY, 55f, def.Name);
                    break;
                case ConstructionType.Generator:
                {
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.Generator; tile.PlayerBuilt = true;
                    GeneratorState generator = UtilitiesSystem.AddGenerator(world, tileX, tileY, tile.BuildingId, true, 0f);
                    tile.ContainerId = -1; tile.MaxStructureHp = 120f; tile.StructureHp = 120f;
                    AddRecord(world, type, tileX, tileY, 120f, def.Name, -1, generator.Id);
                    break;
                }
                case ConstructionType.Trap:
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.Trap; tile.PlayerBuilt = true;
                    tile.MaxStructureHp = 55f; tile.StructureHp = 4f; // StructureHp stores remaining trigger charges for traps.
                    AddRecord(world, type, tileX, tileY, 4f, def.Name);
                    break;
                case ConstructionType.Stairs:
                    tile.Kind = TileKind.Floor; tile.Prop = PropKind.None; tile.PlayerBuilt = true;
                    AddRecord(world, type, tileX, tileY, 80f, def.Name);
                    break;
                case ConstructionType.WaterCollector:
                {
                    tile.Kind = TileKind.Furniture; tile.Prop = PropKind.WaterCollector; tile.PlayerBuilt = true;
                    WaterCollectorState collector = UtilitiesSystem.AddWaterCollector(world, tileX, tileY, true);
                    AddRecord(world, type, tileX, tileY, 60f, def.Name, -1, -1, collector.Id);
                    break;
                }
            }
            SkillSystem.GainXp(c, def.Skill, type == ConstructionType.Barricade ? 16f : 34f);
            if (def.Skill != SkillType.Carpentry) SkillSystem.GainXp(c, SkillType.Carpentry, 6f);
            SkillSystem.GainXp(c, SkillType.Strength, 3f);
            SurvivalSystem.RecordExertion(c, 6f, 3f);
            world.TotalBuilt++;
            ZombieSystem.EmitNoise(world, cx, cy, type == ConstructionType.Barricade ? 5f : 7f, 0.55f, NoiseType.Melee, 0.25f);
            events?.Add(new GameEvent { Type = GameEventType.Built, Message = def.Name + " built", X = cx, Y = cy, Success = true });
            return true;
        }

        /// <summary>Disassembles a player-made structure or crafted furniture and recovers part of its materials. Tools and skill improve the yield.</summary>
        public static bool Disassemble(WorldState world, CharacterState c, int tileX, int tileY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead) return false;
            Tile tile = world.TileAt(tileX, tileY);
            if (tile == null) return false;
            float ts = ProjectZConstants.TileSize;
            float dx = (tileX + 0.5f) * ts - c.X, dy = (tileY + 0.5f) * ts - c.Y;
            if (Math.Sqrt(dx * dx + dy * dy) > 2.2f * ts) return false;
            ConstructionRecord record = FindRecord(world, tileX, tileY);
            if (record == null) return false;
            void Give(string itemId, int qty)
            {
                int added = InventorySystem.AddToCharacter(c, itemId, qty);
                if (added < qty)
                {
                    ItemStack stack = InventorySystem.MakeStack(itemId, qty - added);
                    if (stack != null) world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X, Y = c.Y, Stack = stack });
                }
            }
            int carp = c.Skills.Level(SkillType.Carpentry);
            int elec = c.Skills.Level(SkillType.Electrical);
            bool bonus = carp >= 3;
            switch (record.Type)
            {
                case ConstructionType.Wall: Give("planks", bonus ? 3 : 2); Give("nails", 3); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.PlayerBuilt = false; tile.MaxStructureHp = 0; tile.StructureHp = 0; break;
                case ConstructionType.Floor: Give("planks", 1); if (tile.BuildingId < 0) tile.Kind = TileKind.Grass; break;
                case ConstructionType.Door: Give("planks", bonus ? 3 : 2); Give("nails", 3); Give("metal_parts", 1); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Open = false; break;
                case ConstructionType.Window: Give("planks", bonus ? 2 : 1); Give("nails", 2); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; break;
                case ConstructionType.Barricade: Give("planks", bonus ? 2 : 1); Give("nails", 3); tile.BarricadeHp = 0; tile.MaxBarricadeHp = 0; break;
                case ConstructionType.Fence: Give("planks", bonus ? 3 : 2); Give("nails", 3); tile.Kind = TileKind.Grass; break;
                case ConstructionType.Storage:
                {
                    WorldContainer container = world.GetContainer(tile.ContainerId);
                    if (container != null)
                    {
                        for (int i = 0; i < container.Items.Count; i++)
                        {
                            ItemStack stack = container.Items[i];
                            if (stack == null) continue;
                            world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = (tileX + 0.5f) * ts + world.Rng.Range(-8f, 8f), Y = (tileY + 1.0f) * ts, Stack = stack.Clone() });
                        }
                        world.Containers.Remove(container);
                    }
                    Give("planks", bonus ? 4 : 3); Give("nails", 4); Give("metal_parts", 1);
                    tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None; tile.ContainerId = -1;
                    break;
                }
                case ConstructionType.Table: Give("planks", bonus ? 3 : 2); Give("nails", 2); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None; break;
                case ConstructionType.Bed: Give("planks", 2); Give("cloth", 2); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None; break;
                case ConstructionType.Generator:
                {
                    Give("engine_part", 1); Give("electronics", bonus && elec >= 2 ? 2 : 1); Give("wire", 2); Give("metal_parts", 2);
                    for (int i = world.Utilities.Generators.Count - 1; i >= 0; i--)
                        if (world.Utilities.Generators[i].Id == record.GeneratorId) world.Utilities.Generators.RemoveAt(i);
                    tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None;
                    break;
                }
                case ConstructionType.Trap:
                    Give("nails", 2); Give("metal_parts", 1); if (tile.StructureHp >= 1f) Give("spike_trap", 1);
                    tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None; tile.StructureHp = 0; tile.MaxStructureHp = 0;
                    break;
                case ConstructionType.Stairs: Give("planks", 4); Give("nails", 6); Give("metal_parts", 1); tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.PlayerBuilt = false; break;
                case ConstructionType.WaterCollector:
                    Give("planks", 1); Give("tarp", 1); Give("metal_parts", 1);
                    for (int i = world.Utilities.Collectors.Count - 1; i >= 0; i--)
                        if (world.Utilities.Collectors[i].Id == record.CollectorId) world.Utilities.Collectors.RemoveAt(i);
                    tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass; tile.Prop = PropKind.None;
                    break;
            }
            world.Constructions.Remove(record);
            SkillSystem.GainXp(c, record.Type == ConstructionType.Generator ? SkillType.Electrical : SkillType.Carpentry, 14f);
            world.TotalCrafted++;
            events?.Add(new GameEvent { Type = GameEventType.Crafted, Message = "Disassembled " + record.Label, X = (tileX + 0.5f) * ts, Y = (tileY + 0.5f) * ts, Success = true });
            return true;
        }

        /// <summary>Pushes a lightweight movable furniture piece (table, chair, couch) one tile in the supplied direction.</summary>
        public static bool MoveFurniture(WorldState world, CharacterState c, int fromX, int fromY, int dirX, int dirY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead) return false;
            if (Math.Abs(dirX) + Math.Abs(dirY) != 1) return false;
            Tile from = world.TileAt(fromX, fromY);
            if (from == null || from.Kind != TileKind.Furniture) return false;
            bool movable = from.Prop == PropKind.Table || from.Prop == PropKind.Chair || from.Prop == PropKind.Couch;
            if (!movable) return false;
            int toX = fromX + dirX, toY = fromY + dirY;
            Tile to = world.TileAt(toX, toY);
            if (to == null || !IsEmptyBuildTile(to) || GridNavigation.IsVehicleBlockingTile(world, toX, toY)) return false;
            float ts = ProjectZConstants.TileSize;
            float dx = (fromX + 0.5f) * ts - c.X, dy = (fromY + 0.5f) * ts - c.Y;
            if (Math.Sqrt(dx * dx + dy * dy) > 2.0f * ts) return false;
            if (c.Survival.Stamina < 8f) return false;
            float strength = c.Skills.Level(SkillType.Strength) * 0.08f + (c.HasTrait(TraitType.Strong) ? 0.2f : 0f) - (c.HasTrait(TraitType.Weak) ? 0.18f : 0f);
            if (!world.Rng.Chance(Math.Max(0.35f, Math.Min(0.98f, 0.72f + strength)))) { SurvivalSystem.DrainStamina(c, 5f); return false; }
            PropKind prop = from.Prop;
            from.Kind = from.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass;
            from.Prop = PropKind.None;
            to.Kind = TileKind.Furniture; to.Prop = prop;
            ConstructionRecord record = FindRecord(world, fromX, fromY);
            if (record != null) { record.TileX = toX; record.TileY = toY; }
            SurvivalSystem.RecordExertion(c, 9f, 4f);
            SkillSystem.GainXp(c, SkillType.Strength, 8f);
            ZombieSystem.EmitNoise(world, (fromX + 0.5f) * ts, (fromY + 0.5f) * ts, 2.5f, 0.4f, NoiseType.ItemDrop, 0.2f);
            events?.Add(new GameEvent { Type = GameEventType.Info, Message = "Moved " + prop, X = (toX + 0.5f) * ts, Y = (toY + 0.5f) * ts, Success = true });
            return true;
        }

        /// <summary>Called by the zombie update when a zombie stands on a trap tile. Deals damage, uses a charge and removes the trap when exhausted.</summary>
        public static bool TryTriggerTrap(WorldState world, Zombie zombie, List<GameEvent> events = null)
        {
            if (world == null || zombie == null || zombie.IsDead) return false;
            Tile tile = world.TileAt(zombie.TileX(), zombie.TileY());
            if (tile == null || tile.Kind != TileKind.Furniture || tile.Prop != PropKind.Trap || tile.StructureHp <= 0f) return false;
            float damage = Math.Max(20f, tile.MaxStructureHp);
            tile.StructureHp -= 1f;
            CombatSystem.ApplyZombieDamage(world, zombie, damage, HitZone.Leg, null, null, false, 0.75f, events);
            ZombieSystem.EmitNoise(world, (tile.Kind == TileKind.Furniture ? zombie.X : zombie.X), zombie.Y, 5.5f, 0.7f, NoiseType.Trap, 0.25f);
            events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Spike trap tore into a zombie", X = zombie.X, Y = zombie.Y, Success = true });
            if (tile.StructureHp <= 0f)
            {
                tile.StructureHp = 0f; tile.MaxStructureHp = 0f; tile.Prop = PropKind.None;
                tile.Kind = tile.BuildingId >= 0 ? TileKind.Floor : TileKind.Grass;
                ConstructionRecord record = FindRecord(world, zombie.TileX(), zombie.TileY());
                if (record != null && record.Type == ConstructionType.Trap) world.Constructions.Remove(record);
            }
            return true;
        }
    }

    /// <summary>
    /// The zombie tile extensions class
    /// </summary>
    internal static class ZombieTileExtensions
    {
        /// <summary>
        /// Tiles the x using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <returns>The int</returns>
        public static int TileX(this Zombie z) => (int)Math.Floor(z.X / ProjectZConstants.TileSize);
        /// <summary>
        /// Tiles the y using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <returns>The int</returns>
        public static int TileY(this Zombie z) => (int)Math.Floor(z.Y / ProjectZConstants.TileSize);
    }
}
