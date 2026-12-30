// --------------------------------------------------------------------------
//  File:SurvivorSystem.cs
//  Alis: PROJECT Z - autonomous survivors, tasks, groups, trust, trade, combat and community
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The survivor system class
    /// </summary>
    public static class SurvivorSystem
    {
        /// <summary>
        /// The names
        /// </summary>
        public static readonly string[] Names = { "Maya", "Daniel", "Iris", "Owen", "Nora", "Victor", "Lena", "Sam", "Rosa", "Theo", "June", "Miles" };

        /// <summary>
        /// Creates the survivor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="name">The name</param>
        /// <param name="age">The age</param>
        /// <param name="profession">The profession</param>
        /// <param name="personality">The personality</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="groupId">The group id</param>
        /// <param name="hostile">The hostile</param>
        /// <returns>The sv</returns>
        public static Survivor CreateSurvivor(WorldState world, string name, int age, ProfessionType profession, SurvivorPersonality personality, int tileX, int tileY, int groupId = 0, bool hostile = false)
        {
            List<TraitType> traits = new List<TraitType>();
            if (personality == SurvivorPersonality.Brave) traits.Add(TraitType.Resilient);
            else if (personality == SurvivorPersonality.Nervous) traits.Add(TraitType.Anxious);
            else if (personality == SurvivorPersonality.Practical) traits.Add(TraitType.Organized);
            CharacterState c = CharacterFactory.Create(name, profession, traits, false);
            c.X = (tileX + 0.5f) * ProjectZConstants.TileSize; c.Y = (tileY + 0.5f) * ProjectZConstants.TileSize;
            Survivor sv = new Survivor
            {
                Id = world.NextId(), Character = c, Personality = personality, Task = SurvivorTask.Idle, GroupId = groupId,
                Hostile = hostile, Age = age, Trust = hostile ? 0f : 28f + world.Rng.NextFloat() * 22f,
                Morale = 45f + world.Rng.NextFloat() * 30f, ThinkTimer = 1f + world.Rng.NextFloat() * 3f,
                SayTimer = 2f + world.Rng.NextFloat() * 5f, Goal = "Getting bearings", FollowX = c.X, FollowY = c.Y,
                ProfessionLabel = EnumNames.ProfessionName(profession)
            };
            world.Survivors.Add(sv);
            return sv;
        }

        /// <summary>
        /// Randoms the name using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The string</returns>
        public static string RandomName(WorldState world)
        {
            int idx = world.Rng.NextInt(0, Names.Length);
            for (int attempt = 0; attempt < Names.Length; attempt++)
            {
                string candidate = Names[(idx + attempt) % Names.Length];
                bool used = false;
                for (int i = 0; i < world.Survivors.Count; i++) if (world.Survivors[i].Character.Name == candidate) { used = true; break; }
                if (!used) return candidate;
            }
            return "Survivor " + (world.Survivors.Count + 1);
        }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        /// <param name="events">The events</param>
        public static void Update(WorldState world, float deltaSeconds, List<GameEvent> events = null)
        {
            if (world == null || deltaSeconds <= 0f) return;
            float dt = Math.Min(deltaSeconds, 0.2f);
            for (int i = 0; i < world.Survivors.Count; i++)
            {
                Survivor sv = world.Survivors[i];
                if (sv == null || sv.Character == null) continue;
                CharacterState c = sv.Character;
                if (c.IsDead)
                {
                    if (!sv.DeathProcessed)
                    {
                        sv.DeathProcessed = true;
                        DropAllItems(world, c);
                        world.Corpses.Add(new Corpse { X = c.X, Y = c.Y, IsSurvivor = true, Name = c.Name, AgeHours = 0f });
                        if (events != null) events.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " has died.", X = c.X, Y = c.Y, Success = false });
                    }
                    continue;
                }
                if (sv.AttackCooldown > 0f) sv.AttackCooldown = Math.Max(0f, sv.AttackCooldown - dt);
                if (c.AttackCooldown > 0f) c.AttackCooldown = Math.Max(0f, c.AttackCooldown - dt);
                if (sv.SayTimer > 0f) sv.SayTimer -= dt;
                sv.TaskTimer += dt;
                sv.InteractionTimer = Math.Max(0f, sv.InteractionTimer - dt);
                if (sv.Hostile)
                {
                    UpdateHostile(world, sv, dt, events);
                    continue;
                }
                if (c.Survival.IsSleeping && sv.Task != SurvivorTask.Rest)
                {
                    // Woken by danger, orders or full rest.
                    c.Survival.IsSleeping = false;
                }
                switch (sv.Task)
                {
                    case SurvivorTask.Follow: UpdateFollow(world, sv, dt, events); break;
                    case SurvivorTask.Scavenge: UpdateScavenge(world, sv, dt, events); break;
                    case SurvivorTask.GatherWater: UpdateGatherWater(world, sv, dt, events); break;
                    case SurvivorTask.Rest: UpdateRest(world, sv, dt, events); break;
                    case SurvivorTask.Defend: UpdateDefend(world, sv, dt, events); break;
                    case SurvivorTask.Build: UpdateBuild(world, sv, dt, events); break;
                    case SurvivorTask.Repair: UpdateRepair(world, sv, dt, events); break;
                    case SurvivorTask.Cook: UpdateCook(world, sv, dt, events); break;
                    default: UpdateIdle(world, sv, dt, events); break;
                }
                if (!c.Survival.IsSleeping)
                {
                    if (c.Survival.Fear > 55f) SurvivalSystem.AddStress(c, 0.15f);
                    c.Survival.Stamina = Math.Min(SurvivalSystem.MaxStamina(c), c.Survival.Stamina + 0.6f * dt);
                }
            }
        }

        /// <summary>
        /// Drops the all items using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        private static void DropAllItems(WorldState world, CharacterState c)
        {
            for (int i = c.Inventory.Items.Count - 1; i >= 0; i--)
            {
                ItemStack stack = c.Inventory.Items[i];
                if (stack == null) continue;
                world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X + world.Rng.Range(-14f, 14f), Y = c.Y + world.Rng.Range(-8f, 8f), Stack = stack.Clone() });
            }
            c.Inventory.Items.Clear();
            foreach (ItemStack eq in c.Equipment.All())
            {
                if (eq == null) continue;
                world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X + world.Rng.Range(-14f, 14f), Y = c.Y + world.Rng.Range(-8f, 8f), Stack = eq.Clone() });
            }
        }

        /// <summary>
        /// Updates the idle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateIdle(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            c.Animation = "idle";
            sv.ThinkTimer -= dt;
            if (sv.ThinkTimer > 0f) return;
            sv.ThinkTimer = 2.5f + world.Rng.NextFloat() * 3.5f;
            // Autonomous need-driven decisions depend on personality.
            Zombie nearestZombie = FindNearestZombie(world, c, 10f);
            if (nearestZombie != null && (sv.Personality == SurvivorPersonality.Brave || sv.Personality == SurvivorPersonality.Practical || c.Survival.Fear < 40f) && !c.Survival.IsSleeping)
            {
                if (sv.Personality == SurvivorPersonality.Brave || c.Equipment.Weapon != null) { sv.Task = SurvivorTask.Defend; sv.TaskTimer = 0f; sv.Goal = "Defending against the infected"; return; }
            }
            if (c.Survival.Sleepiness > 62f || (TimeSystem.IsNight(world) && c.Survival.Sleepiness > 42f && nearestZombie == null))
            {
                sv.Task = SurvivorTask.Rest; sv.TaskTimer = 0f; sv.Goal = "Sleeping"; return;
            }
            if (world.Player != null && !world.Player.IsDead && sv.MetPlayer && sv.Trust >= 58f && sv.GroupId == 1 && sv.Personality != SurvivorPersonality.Loner)
            {
                sv.Task = SurvivorTask.Follow; sv.TaskTimer = 0f; sv.Goal = "Following the group"; return;
            }
            if (c.Survival.Thirst > 35f || c.Survival.Hunger > 38f)
            {
                int cid = FindBestContainer(world, sv, true);
                if (cid >= 0) { sv.Task = SurvivorTask.Scavenge; sv.ClaimedContainerId = cid; sv.TaskTimer = 0f; sv.Goal = "Searching for supplies"; return; }
                if (c.Survival.Thirst > 45f && FindNearestWater(world, c, 28f, out float wx, out float wy)) { sv.Task = SurvivorTask.GatherWater; sv.TaskTimer = 0f; sv.Goal = "Looking for water"; sv.PathGoalValid = false; return; }
            }
            if (sv.Personality != SurvivorPersonality.Loner || sv.Trust > 65f)
            {
                int cid = FindBestContainer(world, sv, false);
                if (cid >= 0) { sv.Task = SurvivorTask.Scavenge; sv.ClaimedContainerId = cid; sv.TaskTimer = 0f; sv.Goal = "Scavenging nearby buildings"; return; }
            }
            if (sv.Personality == SurvivorPersonality.Nervous && nearestZombie != null)
            {
                // Retreat behind the nearest cover or toward other survivors.
                sv.Task = SurvivorTask.Rest; sv.TaskTimer = 0f; sv.Goal = "Hiding"; return;
            }
            if (sv.Personality == SurvivorPersonality.Kind && c.Survival.Sleepiness < 55f)
            {
                sv.Goal = "Keeping watch";
            }
        }

        /// <summary>
        /// Finds the nearest zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="maxTiles">The max tiles</param>
        /// <returns>The found</returns>
        private static Zombie FindNearestZombie(WorldState world, CharacterState c, float maxTiles)
        {
            float best = maxTiles * ProjectZConstants.TileSize, bestDist = best;
            Zombie found = null;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead) continue;
                float dx = z.X - c.X, dy = z.Y - c.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < bestDist) { bestDist = d; found = z; }
            }
            return found;
        }

        /// <summary>
        /// Updates the follow using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateFollow(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character, p = world.Player;
            c.Survival.IsSleeping = false;
            if (p == null || p.IsDead)
            {
                sv.Task = SurvivorTask.Idle; return;
            }
            float ts = ProjectZConstants.TileSize;
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, p.X, p.Y);
            if (dist > 2.2f * ts)
            {
                float speed = (dist > 7f * ts ? 3.2f : 2.3f) * SurvivalSystem.GetMoveSpeedMultiplier(world, c);
                MoveToward(world, sv, p.X, p.Y, speed, dt);
                sv.Goal = "Following " + p.Name;
            }
            else
            {
                c.Animation = "idle";
                Face(c, p.X, p.Y);
            }
            // Fight anything that gets within melee reach of the group.
            Zombie threat = FindNearestZombie(world, c, 2.6f);
            if (threat != null && c.AttackCooldown <= 0f && c.Survival.Stamina > 10f)
            {
                CombatSystem.Attack(world, c, threat.X, threat.Y, events);
            }
            // Share food, water and bandages with a needy player.
            sv.SupplyShareTimer -= dt;
            if (sv.SupplyShareTimer <= 0f && dist <= 3.2f * ts)
            {
                sv.SupplyShareTimer = 18f;
                if (sv.GroupId == 1) ShareSupplies(world, sv, events);
            }
        }

        /// <summary>
        /// Shares the supplies using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="events">The events</param>
        private static void ShareSupplies(WorldState world, Survivor sv, List<GameEvent> events)
        {
            CharacterState c = sv.Character, p = world.Player;
            if (p == null || p.IsDead) return;
            string give = string.Empty;
            if (p.Survival.Thirst > 48f)
            {
                if (InventorySystem.HasItem(c, "water_bottle")) give = "water_bottle";
                else if (InventorySystem.HasItem(c, "clean_water")) give = "clean_water";
            }
            if (give.Length == 0 && p.Survival.Hunger > 48f)
            {
                if (InventorySystem.HasItem(c, "canned_beans")) give = "canned_beans";
                else if (InventorySystem.HasItem(c, "canned_soup")) give = "canned_soup";
                else if (InventorySystem.HasItem(c, "mre")) give = "mre";
            }
            if (give.Length == 0) return;
            // Find the player's low-health or bleeding injuries too; bandages are shared when possible.
            if (InventorySystem.HasItem(p, "bandage") == false && InventorySystem.HasItem(c, "bandage") && HealthSystem.OverallHealthPercent(p) < 90f) give = "bandage";
            if (InventorySystem.TransferToCharacter(p, c.Inventory, FindStackById(c.Inventory, give), 1) > 0)
            {
                sv.Trust = Math.Min(100f, sv.Trust + 2f);
                sv.Morale = Math.Min(100f, sv.Morale + 2f);
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " shared " + (ItemDatabase.Get(give)?.Name ?? give) + " with you.", X = c.X, Y = c.Y, Success = true });
            }
        }

        /// <summary>
        /// Finds the stack by id using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <param name="id">The id</param>
        /// <returns>The item stack</returns>
        private static ItemStack FindStackById(Inventory inv, string id)
        {
            for (int i = 0; i < inv.Items.Count; i++) if (inv.Items[i].ItemId == id) return inv.Items[i];
            return null;
        }

        /// <summary>
        /// Finds the best container using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="needsSuppliesOnly">The needs supplies only</param>
        /// <returns>The best</returns>
        private static int FindBestContainer(WorldState world, Survivor sv, bool needsSuppliesOnly)
        {
            float ts = ProjectZConstants.TileSize;
            int best = -1; float bestScore = float.MaxValue;
            for (int i = 0; i < world.Containers.Count; i++)
            {
                WorldContainer container = world.Containers[i];
                if (container == null || container.IsVehicleTrunk) continue;
                if (container.Searched && (container.Items == null || container.Items.Count == 0)) continue;
                bool claimed = false;
                for (int s = 0; s < world.Survivors.Count; s++)
                    if (world.Survivors[s] != sv && world.Survivors[s].ClaimedContainerId == container.Id) { claimed = true; break; }
                if (claimed) continue;
                if (needsSuppliesOnly && !ContainerHasNeeds(container)) continue;
                float dx = (container.TileX + 0.5f) * ts - sv.Character.X, dy = (container.TileY + 0.5f) * ts - sv.Character.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > 34f * ts) continue;
                float score = dist - (container.Searched ? 180f : 0f);
                if (score < bestScore) { bestScore = score; best = container.Id; }
            }
            return best;
        }

        /// <summary>
        /// Containers the has needs using the specified container
        /// </summary>
        /// <param name="container">The container</param>
        /// <returns>The bool</returns>
        private static bool ContainerHasNeeds(WorldContainer container)
        {
            for (int i = 0; i < container.Items.Count; i++)
            {
                ItemDefinition def = ItemDatabase.Get(container.Items[i].ItemId);
                if (def == null) continue;
                if (def.IsFood || def.Category == ItemCategory.Medical || def.Category == ItemCategory.Tool || def.IsMeleeWeapon || def.IsFirearm) return true;
            }
            return false;
        }

        /// <summary>
        /// Ises the useful loot using the specified stack
        /// </summary>
        /// <param name="stack">The stack</param>
        /// <returns>The bool</returns>
        private static bool IsUsefulLoot(ItemStack stack)
        {
            if (stack == null) return false;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            if (def == null) return false;
            return def.IsFood || def.Category == ItemCategory.Medical || def.Category == ItemCategory.Ammo || def.Category == ItemCategory.Tool || def.IsMeleeWeapon || def.IsFirearm || def.Category == ItemCategory.Material || def.Category == ItemCategory.Electronic || def.Category == ItemCategory.Mechanical || def.Category == ItemCategory.Special;
        }

        /// <summary>
        /// Updates the scavenge using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateScavenge(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            WorldContainer container = world.GetContainer(sv.ClaimedContainerId);
            if (container == null)
            {
                int cid = FindBestContainer(world, sv, false);
                if (cid < 0) { sv.Task = SurvivorTask.Idle; sv.Goal = "Nothing left to scavenge"; sv.TaskTimer = 0f; return; }
                sv.ClaimedContainerId = cid; sv.TaskTimer = 0f; sv.PathGoalValid = false; container = world.GetContainer(cid);
            }
            float ts = ProjectZConstants.TileSize;
            float cx = (container.TileX + 0.5f) * ts, cy = (container.TileY + 0.5f) * ts;
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, cx, cy);
            if (dist > 1.55f * ts)
            {
                TilePoint stand = FindStandSpotNear(world, container.TileX, container.TileY);
                MoveToward(world, sv, (stand.X + 0.5f) * ts, (stand.Y + 0.5f) * ts, 2.2f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                sv.Goal = "Scavenging " + container.Name;
                if (sv.TaskTimer > 40f) { sv.ClaimedContainerId = -1; sv.Task = SurvivorTask.Idle; sv.TaskTimer = 0f; }
                return;
            }
            c.Animation = "pickup"; Face(c, cx, cy);
            if (!container.Searched)
            {
                if (sv.TaskTimer < 2.4f) { sv.Goal = "Searching " + container.Name; return; }
                container.Searched = true;
                sv.TaskTimer = 0f;
                SkillSystem.GainXp(c, SkillType.Foraging, 10f);
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " searched " + container.Name, X = c.X, Y = c.Y });
                return;
            }
            if (sv.TaskTimer < 0.7f) return;
            sv.TaskTimer = 0f;
            int takenKinds = 0;
            for (int i = container.Items.Count - 1; i >= 0 && takenKinds < 4; i--)
            {
                ItemStack stack = container.Items[i];
                if (!IsUsefulLoot(stack)) continue;
                int moved = InventorySystem.TransferToCharacter(c, container.Items, stack, stack.Quantity);
                if (moved > 0)
                {
                    takenKinds++;
                    world.TotalItemsLooted += moved;
                    events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " took " + ItemDatabase.Get(stack.ItemId).Name, X = c.X, Y = c.Y });
                }
            }
            bool remainingUseful = false;
            for (int i = 0; i < container.Items.Count; i++) if (IsUsefulLoot(container.Items[i])) { remainingUseful = true; break; }
            if (!remainingUseful || takenKinds == 0)
            {
                sv.ClaimedContainerId = -1;
                sv.Task = SurvivorTask.Idle; sv.TaskTimer = 0f; sv.ThinkTimer = 1.5f;
                sv.Goal = "Supplies collected";
                SkillSystem.GainXp(c, SkillType.Foraging, 14f);
            }
        }

        /// <summary>
        /// Finds the stand spot near using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The tile point</returns>
        private static TilePoint FindStandSpotNear(WorldState world, int tx, int ty)
        {
            int[] dx = { 0, -1, 1, 0, 0, -1, 1, -1, 1 };
            int[] dy = { 1, 0, 0, -1, 2, 1, 1, 2, 2 };
            for (int i = 0; i < dx.Length; i++)
            {
                int x = tx + dx[i], y = ty + dy[i];
                if (GridNavigation.IsPassableForPlayer(world, x, y, true)) return new TilePoint(x, y);
            }
            return new TilePoint(tx, ty + 1);
        }

        /// <summary>
        /// Finds the nearest water using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="maxTiles">The max tiles</param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <returns>The found</returns>
        private static bool FindNearestWater(WorldState world, CharacterState c, float maxTiles, out float wx, out float wy)
        {
            float ts = ProjectZConstants.TileSize;
            wx = wy = 0f;
            float best = maxTiles * ts;
            bool found = false;
            for (int i = 0; i < world.Utilities.Collectors.Count; i++)
            {
                WaterCollectorState col = world.Utilities.Collectors[i];
                float x = (col.TileX + 0.5f) * ts, y = (col.TileY + 0.5f) * ts;
                float d = GridNavigation.DistanceTiles(c.X, c.Y, x, y);
                if (col.WaterLiters >= 0.5f && d < best) { best = d; wx = x; wy = y; found = true; }
            }
            // Buildings with mains water sinks are also water sources.
            for (int y = Math.Max(0, c.TileY - 30); y < Math.Min(world.Height, c.TileY + 30) && !found; y++)
            {
                for (int x = Math.Max(0, c.TileX - 30); x < Math.Min(world.Width, c.TileX + 30); x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t == null || t.Kind != TileKind.Furniture || t.Prop != PropKind.Sink) continue;
                    if (!world.Utilities.WaterOn) continue;
                    float px = (x + 0.5f) * ts, py = (y + 0.5f) * ts;
                    float d = GridNavigation.DistanceTiles(c.X, c.Y, px, py);
                    if (d < best) { best = d; wx = px; wy = py; found = true; }
                }
            }
            if (found) return true;
            for (int y = Math.Max(0, c.TileY - 26); y < Math.Min(world.Height, c.TileY + 26); y++)
            {
                for (int x = Math.Max(0, c.TileX - 26); x < Math.Min(world.Width, c.TileX + 26); x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t == null || t.Kind != TileKind.Water) continue;
                    float px = (x + 0.5f) * ts, py = (y + 0.5f) * ts;
                    float d = GridNavigation.DistanceTiles(c.X, c.Y, px, py);
                    if (d < best) { best = d; wx = px; wy = py; found = true; }
                }
            }
            return found;
        }

        /// <summary>
        /// Updates the gather water using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateGatherWater(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            float ts = ProjectZConstants.TileSize;
            if (!InventorySystem.HasItem(c, "empty_bottle", 1))
            {
                sv.Task = SurvivorTask.Idle; sv.Goal = "No empty bottle"; sv.TaskTimer = 0f; return;
            }
            if (!FindNearestWater(world, c, 32f, out float wx, out float wy))
            {
                sv.Task = SurvivorTask.Idle; sv.Goal = "No water source"; sv.TaskTimer = 0f; return;
            }
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, wx, wy);
            if (dist > 1.65f * ts)
            {
                MoveToward(world, sv, wx, wy, 2.2f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                sv.Goal = "Heading to water";
                if (sv.TaskTimer > 45f) { sv.Task = SurvivorTask.Idle; sv.TaskTimer = 0f; }
                return;
            }
            if (sv.TaskTimer < 1.6f) { sv.Goal = "Filling bottle"; return; }
            bool got = false;
            for (int i = 0; i < world.Utilities.Collectors.Count && !got; i++)
            {
                WaterCollectorState col = world.Utilities.Collectors[i];
                if (col.WaterLiters < 0.5f) continue;
                float cx = (col.TileX + 0.5f) * ts, cy = (col.TileY + 0.5f) * ts;
                if (GridNavigation.DistanceTiles(c.X, c.Y, cx, cy) <= 1.8f * ts)
                {
                    if (InventorySystem.HasItem(c, "empty_bottle", 1))
                    {
                        InventorySystem.ConsumeItem(c, "empty_bottle", 1);
                        col.WaterLiters = Math.Max(0f, col.WaterLiters - 0.5f);
                        InventorySystem.AddToCharacter(c, "dirty_water", 1);
                        got = true;
                    }
                }
            }
            if (!got)
            {
                int tx = (int)Math.Floor(wx / ts), ty = (int)Math.Floor(wy / ts);
                Tile tile = world.TileAt(tx, ty);
                if (tile != null && tile.Kind == TileKind.Water && InventorySystem.HasItem(c, "empty_bottle", 1) && InventorySystem.CanCarry(c, 0.5f))
                {
                    InventorySystem.ConsumeItem(c, "empty_bottle", 1);
                    InventorySystem.AddToCharacter(c, "dirty_water", 1);
                    got = true;
                }
                else if (tile != null && tile.Kind == TileKind.Furniture && tile.Prop == PropKind.Sink && world.Utilities.WaterOn && InventorySystem.HasItem(c, "empty_bottle", 1))
                {
                    InventorySystem.ConsumeItem(c, "empty_bottle", 1);
                    InventorySystem.AddToCharacter(c, "water_bottle", 1);
                    got = true;
                }
            }
            if (got)
            {
                SkillSystem.GainXp(c, SkillType.Foraging, 10f);
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " collected water.", X = c.X, Y = c.Y });
                sv.Task = sv.GroupId == 1 ? SurvivorTask.Follow : SurvivorTask.Idle; sv.TaskTimer = 0f; sv.Goal = "Water collected";
            }
            else if (sv.TaskTimer > 10f) { sv.Goal = "Cannot reach water cleanly"; }
        }

        /// <summary>
        /// Updates the rest using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateRest(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            if (world.Player != null && !world.Player.IsDead)
            {
                float d = GridNavigation.DistanceTiles(c.X, c.Y, world.Player.X, world.Player.Y);
                if (d < 5f * ProjectZConstants.TileSize && FindNearestZombie(world, c, 4.5f) != null && sv.Personality != SurvivorPersonality.Nervous)
                {
                    c.Survival.IsSleeping = false;
                    sv.Task = SurvivorTask.Defend; sv.TaskTimer = 0f; return;
                }
            }
            if (!c.Survival.IsSleeping)
            {
                c.Survival.IsSleeping = true;
                c.Animation = "sleep";
                sv.TaskTimer = 0f;
                sv.Goal = "Sleeping";
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " lies down to rest.", X = c.X, Y = c.Y });
            }
            if (sv.TaskTimer > 36f || c.Survival.Sleepiness <= 8f)
            {
                c.Survival.IsSleeping = false;
                c.Survival.Stamina = SurvivalSystem.MaxStamina(c);
                sv.Task = sv.GroupId == 1 ? SurvivorTask.Follow : SurvivorTask.Idle;
                sv.TaskTimer = 0f; sv.ThinkTimer = 2f; sv.Goal = "Rested";
            }
        }

        /// <summary>
        /// Updates the defend using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateDefend(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            float ts = ProjectZConstants.TileSize;
            Zombie target = FindNearestZombie(world, c, 13f);
            if (target == null)
            {
                if (sv.GroupId == 1 && world.Player != null && !world.Player.IsDead)
                {
                    float d = GridNavigation.DistanceTiles(c.X, c.Y, world.Player.X, world.Player.Y);
                    if (d > 3.0f * ts) MoveToward(world, sv, world.Player.X, world.Player.Y, 2.2f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                    else c.Animation = "idle";
                    sv.Goal = "Guarding the group";
                }
                else { sv.Task = SurvivorTask.Idle; sv.TaskTimer = 0f; sv.Goal = "Area clear"; }
                return;
            }
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, target.X, target.Y);
            float reach = (CombatSystem.GetMeleeProfile(c).RangeTiles + target.Radius + 0.25f) * ts;
            if (dist > reach)
            {
                float speed = (sv.Personality == SurvivorPersonality.Brave ? 2.6f : 2.2f) * SurvivalSystem.GetMoveSpeedMultiplier(world, c) * (sv.Personality == SurvivorPersonality.Nervous ? 0.88f : 1f);
                MoveToward(world, sv, target.X, target.Y, speed, dt);
                sv.Goal = "Engaging infected";
            }
            else
            {
                Face(c, target.X, target.Y);
                if (c.AttackCooldown <= 0f && c.Survival.Stamina > 8f)
                {
                    CombatSystem.Attack(world, c, target.X, target.Y, events);
                }
            }
        }

        /// <summary>
        /// Finds the nearest damaged structure using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="rangeTiles">The range tiles</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="tile">The tile</param>
        /// <returns>The bool</returns>
        private static bool FindNearestDamagedStructure(WorldState world, CharacterState c, float rangeTiles, out int tx, out int ty, out Tile tile)
        {
            tx = ty = -1; tile = null;
            float ts = ProjectZConstants.TileSize;
            int r = (int)Math.Ceiling(rangeTiles);
            float best = rangeTiles * ts;
            for (int y = c.TileY - r; y <= c.TileY + r; y++)
                for (int x = c.TileX - r; x <= c.TileX + r; x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t == null) continue;
                    bool damaged = (t.HasBarricade && t.BarricadeHp < t.MaxBarricadeHp - 0.5f)
                                   || ((t.Kind == TileKind.Wall || t.Kind == TileKind.Door || t.Kind == TileKind.Window || t.Kind == TileKind.Fence) && t.MaxStructureHp > 0f && t.StructureHp < t.MaxStructureHp - 0.5f && t.StructureHp > 0f && (t.PlayerBuilt || t.Kind == TileKind.Door || t.Kind == TileKind.Window));
                    if (!damaged) continue;
                    float d = GridNavigation.DistanceTiles(c.X, c.Y, (x + 0.5f) * ts, (y + 0.5f) * ts);
                    if (d < best) { best = d; tx = x; ty = y; tile = t; }
                }
            return tile != null;
        }

        /// <summary>
        /// Updates the build using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateBuild(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            float ts = ProjectZConstants.TileSize;
            if (!FindNearestDamagedStructure(world, c, 8f, out int tx, out int ty, out Tile tile))
            {
                sv.Task = SurvivorTask.Idle; sv.TaskTimer = 0f; sv.ThinkTimer = 2f; sv.Goal = "No repairs needed"; return;
            }
            float txp = (tx + 0.5f) * ts, typ = (ty + 0.5f) * ts;
            if (GridNavigation.DistanceTiles(c.X, c.Y, txp, typ) > 2.1f * ts)
            {
                MoveToward(world, sv, txp, typ, 2.2f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                sv.Goal = "Repairing defences"; return;
            }
            if (sv.TaskTimer < 1.6f) { sv.Goal = "Hammering barricade"; return; }
            sv.TaskTimer = 0f;
            if (!InventorySystem.HasToolTag(c, "hammer") || InventorySystem.CountItem(c.Inventory, "planks") < 1 || InventorySystem.CountItem(c.Inventory, "nails") < 1)
            {
                sv.Goal = "Needs hammer, planks and nails"; return;
            }
            InventorySystem.RemoveItem(c.Inventory, "planks", 1);
            InventorySystem.RemoveItem(c.Inventory, "nails", 1);
            float repair = 14f + c.Skills.Level(SkillType.Carpentry) * 2.5f;
            if (tile.HasBarricade && tile.BarricadeHp < tile.MaxBarricadeHp)
            {
                if (tile.MaxBarricadeHp <= 0f) tile.MaxBarricadeHp = 320f;
                tile.BarricadeHp = Math.Min(tile.MaxBarricadeHp, tile.BarricadeHp + repair);
            }
            if (tile.MaxStructureHp > 0f && tile.StructureHp < tile.MaxStructureHp) tile.StructureHp = Math.Min(tile.MaxStructureHp, tile.StructureHp + repair * 0.8f);
            SkillSystem.GainXp(c, SkillType.Carpentry, 12f);
            SurvivalSystem.RecordExertion(c, 4f, 2f);
            ZombieSystem.EmitNoise(world, txp, typ, 3.5f, 0.45f, NoiseType.Melee, 0.2f);
            events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " repaired the defences.", X = txp, Y = typ, Success = true });
            sv.Goal = "Fortifying the shelter";
        }

        /// <summary>
        /// Updates the repair using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateRepair(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            float ts = ProjectZConstants.TileSize;
            Vehicle target = null; float best = 9f * ts;
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle v = world.Vehicles[i];
                if (v.BodyHealth >= 99f && v.EngineHealth >= 99f) continue;
                float d = GridNavigation.DistanceTiles(c.X, c.Y, v.X, v.Y);
                if (d < best) { best = d; target = v; }
            }
            if (target == null)
            {
                UpdateBuild(world, sv, dt, events);
                return;
            }
            if (best > 3.6f * ts)
            {
                MoveToward(world, sv, target.X, target.Y, 2.2f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                sv.Goal = "Repairing " + target.Name; return;
            }
            if (sv.TaskTimer < 2.0f) { sv.Goal = "Repairing " + target.Name; return; }
            sv.TaskTimer = 0f;
            if (InventorySystem.HasToolTag(c, "wrench") && InventorySystem.CountItem(c.Inventory, "duct_tape") >= 1)
            {
                InventorySystem.RemoveItem(c.Inventory, "duct_tape", 1);
                if (InventorySystem.CountItem(c.Inventory, "metal_parts") >= 1 && target.BodyHealth < 99f)
                {
                    InventorySystem.RemoveItem(c.Inventory, "metal_parts", 1);
                    target.BodyHealth = Math.Min(100f, target.BodyHealth + 12f);
                }
                else target.EngineHealth = Math.Min(100f, target.EngineHealth + 12f);
                SkillSystem.GainXp(c, SkillType.Mechanics, 12f);
                SurvivalSystem.RecordExertion(c, 4f, 2f);
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " repaired " + target.Name, X = target.X, Y = target.Y, Success = true });
            }
            else sv.Goal = "Needs wrench, metal parts and duct tape";
        }

        /// <summary>
        /// Updates the cook using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateCook(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character;
            c.Survival.IsSleeping = false;
            if (sv.TaskTimer < 3.0f) { sv.Goal = "Preparing a meal"; return; }
            sv.TaskTimer = 0f;
            if (FoodSystem.CanCook(world, c, FoodSystem.GetCookingRecipe("hot_soup")))
            {
                if (FoodSystem.Cook(world, c, "hot_soup", out string msg))
                    events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " cooked hot soup.", X = c.X, Y = c.Y, Success = true });
            }
            else if (FoodSystem.CanCook(world, c, FoodSystem.GetCookingRecipe("cook_meat")))
            {
                if (FoodSystem.Cook(world, c, "cook_meat", out string msg))
                    events?.Add(new GameEvent { Type = GameEventType.Npc, Message = c.Name + " cooked meat.", X = c.X, Y = c.Y, Success = true });
            }
            else
            {
                sv.Task = sv.GroupId == 1 ? SurvivorTask.Follow : SurvivorTask.Idle; sv.Goal = "No cooking ingredients"; sv.TaskTimer = 0f;
            }
        }

        /// <summary>
        /// Updates the hostile using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateHostile(WorldState world, Survivor sv, float dt, List<GameEvent> events)
        {
            CharacterState c = sv.Character, p = world.Player;
            if (p == null || p.IsDead) { sv.Task = SurvivorTask.Defend; UpdateDefend(world, sv, dt, null); return; }
            float ts = ProjectZConstants.TileSize;
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, p.X, p.Y);
            sv.ThinkTimer -= dt;
            if (dist <= 9f * ts && GridNavigation.HasLineOfSight(world, c.X, c.Y, p.X, p.Y))
            {
                if (dist > 1.5f * ts) MoveToward(world, sv, p.X, p.Y, 2.35f * SurvivalSystem.GetMoveSpeedMultiplier(world, c), dt);
                else
                {
                    Face(c, p.X, p.Y);
                    if (sv.AttackCooldown <= 0f)
                    {
                        sv.AttackCooldown = 1.35f;
                        c.Animation = "attack";
                        if (p.IsInVehicle) { sv.Goal = "Dragging driver out impossible"; return; }
                        float hit = Math.Max(0.25f, 0.72f + c.Skills.Level(SkillType.Melee) * 0.02f - (p.HasTrait(TraitType.Agile) ? 0.08f : 0f));
                        if (world.Rng.Chance(hit))
                        {
                            BodyPart part = world.Rng.Chance(0.5f) ? BodyPart.Torso : BodyPart.LeftArm;
                            InjuryType type = c.Equipment.Weapon != null ? InjuryType.Cut : InjuryType.Bruise;
                            HealthSystem.AddInjury(p, part, type, 0.32f + world.Rng.NextFloat() * 0.22f, false);
                            SurvivalSystem.AddFear(p, 12f);
                            events?.Add(new GameEvent { Type = GameEventType.Injury, Message = "Hostile survivor " + c.Name + " attacked you!", X = p.X, Y = p.Y, Success = true });
                        }
                        else events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Hostile survivor missed you.", X = p.X, Y = p.Y, Success = false });
                    }
                }
                sv.Goal = "Hostile - driving you off";
            }
            else
            {
                // Patrol around the camp and occasionally return to it.
                if (sv.PathRefreshTimer <= 0f)
                {
                    sv.PathRefreshTimer = 4f + (sv.Id % 3);
                    float ang = world.Rng.NextFloat() * (float)(Math.PI * 2.0);
                    sv.FollowX = c.X + (float)Math.Cos(ang) * 2.2f * ts; sv.FollowY = c.Y + (float)Math.Sin(ang) * 2.2f * ts;
                }
                sv.PathRefreshTimer -= dt;
                MoveToward(world, sv, sv.FollowX, sv.FollowY, 1.1f, dt);
                sv.Goal = "Guarding hostile camp";
            }
        }

        /// <summary>
        /// Moves the toward using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="sv">The sv</param>
        /// <param name="goalX">The goal</param>
        /// <param name="goalY">The goal</param>
        /// <param name="speedTiles">The speed tiles</param>
        /// <param name="dt">The dt</param>
        private static void MoveToward(WorldState world, Survivor sv, float goalX, float goalY, float speedTiles, float dt)
        {
            CharacterState c = sv.Character;
            float ts = ProjectZConstants.TileSize;
            float distGoal = GridNavigation.DistanceTiles(c.X, c.Y, goalX, goalY);
            if (distGoal <= ts * 0.28f) { c.Animation = "idle"; sv.Path.Clear(); return; }
            sv.PathRefreshTimer -= dt;
            int ctx = c.TileX, cty = c.TileY;
            int gtx = (int)Math.Floor(goalX / ts), gty = (int)Math.Floor(goalY / ts);
            bool goalMoved = !sv.PathGoalValid || GridNavigation.DistanceTiles(sv.PathGoalX, sv.PathGoalY, goalX, goalY) > ts * 0.9f;
            if (goalMoved || sv.PathRefreshTimer <= 0f || sv.PathIndex >= sv.Path.Count)
            {
                sv.Path = GridNavigation.FindPath(world, ctx, cty, gtx, gty, true);
                sv.PathIndex = 0; sv.PathGoalX = goalX; sv.PathGoalY = goalY; sv.PathGoalValid = true; sv.PathRefreshTimer = 0.55f;
            }
            float wx = goalX, wy = goalY;
            if (sv.PathIndex < sv.Path.Count)
            {
                TilePoint next = sv.Path[sv.PathIndex];
                Tile t = world.TileAt(next.X, next.Y);
                if (t != null)
                {
                    if (t.Kind == TileKind.Door && !t.Open)
                    {
                        float d = GridNavigation.DistanceTiles(c.X, c.Y, (next.X + 0.5f) * ts, (next.Y + 0.5f) * ts);
                        if (d <= 1.35f * ts)
                        {
                            if (!t.Locked && !t.HasBarricade)
                            {
                                t.Open = true;
                                ZombieSystem.EmitNoise(world, (next.X + 0.5f) * ts, (next.Y + 0.5f) * ts, 3.2f, 0.35f, NoiseType.Door, 0.2f);
                            }
                            else { c.Animation = "idle"; return; }
                        }
                    }
                    else if ((t.Kind == TileKind.Window && !t.Broken) || t.Kind == TileKind.Fence || (t.Kind == TileKind.Wall && !t.PlayerBuilt) || t.Kind == TileKind.Furniture)
                    {
                        c.Animation = "idle"; return;
                    }
                }
                wx = (next.X + 0.5f) * ts; wy = (next.Y + 0.5f) * ts;
                if (GridNavigation.DistanceTiles(c.X, c.Y, wx, wy) <= 0.18f * ts) { sv.PathIndex++; sv.PathRefreshTimer = Math.Min(sv.PathRefreshTimer, 0.2f); }
            }
            float dx = wx - c.X, dy = wy - c.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            c.FacingX = dx / len; c.FacingY = dy / len;
            float step = speedTiles * ts * dt;
            float vx = dx / len * step, vy = dy / len * step;
            // Avoid stacking on top of other survivors or the player.
            vx += SeparateX(world, c) * step; vy += SeparateY(world, c) * step;
            bool moved = GridNavigation.MoveCharacter(world, c, vx, vy, 0.28f, true);
            if (!moved)
            {
                moved = GridNavigation.MoveCharacter(world, c, vx, 0f, 0.28f, true) || GridNavigation.MoveCharacter(world, c, 0f, vy, 0.28f, true);
                if (!moved) sv.PathRefreshTimer = 0f;
            }
            c.Animation = moved ? "walk" : "idle";
            c.AnimTime += dt;
        }

        /// <summary>
        /// Separates the x using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The sep</returns>
        private static float SeparateX(WorldState world, CharacterState c)
        {
            float sep = 0f; float min = 0.8f * ProjectZConstants.TileSize;
            for (int i = 0; i < world.Survivors.Count; i++)
            {
                CharacterState o = world.Survivors[i].Character;
                if (o == c || o.IsDead) continue;
                float dx = c.X - o.X, dy = c.Y - o.Y; float d2 = dx * dx + dy * dy;
                if (d2 > 0.001f && d2 < min * min) { float d = (float)Math.Sqrt(d2); sep += dx / d * (min - d) / min * 0.45f; }
            }
            CharacterState p = world.Player;
            if (p != null && !p.IsDead && p != c)
            {
                float dx = c.X - p.X, dy = c.Y - p.Y; float d2 = dx * dx + dy * dy;
                if (d2 > 0.001f && d2 < min * min) { float d = (float)Math.Sqrt(d2); sep += dx / d * (min - d) / min * 0.45f; }
            }
            return sep;
        }

        /// <summary>
        /// Separates the y using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The sep</returns>
        private static float SeparateY(WorldState world, CharacterState c)
        {
            float sep = 0f; float min = 0.8f * ProjectZConstants.TileSize;
            for (int i = 0; i < world.Survivors.Count; i++)
            {
                CharacterState o = world.Survivors[i].Character;
                if (o == c || o.IsDead) continue;
                float dx = c.X - o.X, dy = c.Y - o.Y; float d2 = dx * dx + dy * dy;
                if (d2 > 0.001f && d2 < min * min) { float d = (float)Math.Sqrt(d2); sep += dy / d * (min - d) / min * 0.45f; }
            }
            CharacterState p = world.Player;
            if (p != null && !p.IsDead && p != c)
            {
                float dx = c.X - p.X, dy = c.Y - p.Y; float d2 = dx * dx + dy * dy;
                if (d2 > 0.001f && d2 < min * min) { float d = (float)Math.Sqrt(d2); sep += dy / d * (min - d) / min * 0.45f; }
            }
            return sep;
        }

        /// <summary>
        /// Faces the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private static void Face(CharacterState c, float x, float y)
        {
            float dx = x - c.X, dy = y - c.Y; float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 0.001f) { c.FacingX = dx / len; c.FacingY = dy / len; }
        }

        /// <summary>
        /// Assigns the task using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="survivor">The survivor</param>
        /// <param name="task">The task</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool AssignTask(WorldState world, Survivor survivor, SurvivorTask task, List<GameEvent> events = null)
        {
            if (world == null || survivor == null || survivor.Character == null || survivor.Character.IsDead || survivor.Hostile) return false;
            if (survivor.GroupId != 1)
            {
                survivor.GroupId = 1; survivor.MetPlayer = true; survivor.Task = task; survivor.Trust = Math.Max(survivor.Trust, 45f);
            }
            survivor.Task = task; survivor.TaskTimer = 0f; survivor.PathGoalValid = false; survivor.ClaimedContainerId = -1;
            survivor.Character.Survival.IsSleeping = task == SurvivorTask.Rest;
            events?.Add(new GameEvent { Type = GameEventType.Npc, Message = survivor.Character.Name + " assigned: " + task, X = survivor.Character.X, Y = survivor.Character.Y, Success = true });
            return true;
        }

        /// <summary>Talk to a nearby survivor. Trust grows with each conversation and can recruit them into the player's community.</summary>
        public static string Talk(WorldState world, Survivor survivor, List<GameEvent> events = null)
        {
            if (world == null || survivor == null || survivor.Character == null || survivor.Character.IsDead) return string.Empty;
            if (survivor.Hostile)
            {
                survivor.LastDialogue = "Stay back! This is our camp.";
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = survivor.Character.Name + ": " + survivor.LastDialogue, X = survivor.Character.X, Y = survivor.Character.Y, Success = false });
                return survivor.LastDialogue;
            }
            bool first = !survivor.MetPlayer;
            survivor.MetPlayer = true;
            float gain = survivor.Personality == SurvivorPersonality.Kind ? 12f : survivor.Personality == SurvivorPersonality.Loner ? 6f : survivor.Personality == SurvivorPersonality.Greedy ? 8f : 9f;
            survivor.Trust = Math.Min(100f, survivor.Trust + (first ? gain : 3f));
            survivor.Morale = Math.Min(100f, survivor.Morale + 3f);
            survivor.LastDialogue = first
                ? "I thought I was the only one left. Name's " + survivor.Character.Name + ", " + survivor.ProfessionLabel.ToLowerInvariant() + "."
                : "Still breathing. Stay close and we might see tomorrow.";
            if (survivor.GroupId == 0 && survivor.Trust >= 55f)
            {
                survivor.GroupId = 1; survivor.Task = SurvivorTask.Follow; survivor.TaskTimer = 0f;
                survivor.LastDialogue = "I'll stick with you. We survive together.";
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = survivor.Character.Name + " joined your community!", X = survivor.Character.X, Y = survivor.Character.Y, Success = true });
            }
            events?.Add(new GameEvent { Type = GameEventType.Npc, Message = survivor.Character.Name + ": " + survivor.LastDialogue, X = survivor.Character.X, Y = survivor.Character.Y, Success = true });
            if (!string.IsNullOrEmpty(survivor.LastDialogue)) world.Radio.Messages.Add(new RadioMessage { Id = "talk_" + survivor.Id + "_" + (int)world.Time.TotalHours, Frequency = "Local", Title = survivor.Character.Name + " (in person)", Text = survivor.LastDialogue, Kind = RadioMessageKind.Survivor, ReceivedAtHours = (float)world.Time.TotalHours, Read = true });
            return survivor.LastDialogue;
        }

        /// <summary>
        /// Gives the item using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="survivor">The survivor</param>
        /// <param name="itemId">The item id</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool GiveItem(WorldState world, Survivor survivor, string itemId, List<GameEvent> events = null)
        {
            if (world == null || survivor == null || survivor.Character == null || survivor.Character.IsDead || survivor.Hostile) return false;
            CharacterState p = world.Player;
            if (p == null || !InventorySystem.HasItem(p, itemId, 1)) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(p.X, p.Y, survivor.Character.X, survivor.Character.Y) > 3.0f * ts) return false;
            ItemStack stack = FindStackById(p.Inventory, itemId);
            if (stack == null) return false;
            int moved = InventorySystem.TransferToCharacter(survivor.Character, p.Inventory, stack, 1);
            if (moved <= 0) return false;
            ItemDefinition def = ItemDatabase.Get(itemId);
            float gain = 5f + (def != null ? Math.Min(12f, def.Value * 0.25f) : 0f) + (survivor.Personality == SurvivorPersonality.Greedy ? 4f : 0f);
            survivor.Trust = Math.Min(100f, survivor.Trust + gain);
            survivor.Morale = Math.Min(100f, survivor.Morale + 4f);
            events?.Add(new GameEvent { Type = GameEventType.Npc, Message = "Gave " + (def?.Name ?? itemId) + " to " + survivor.Character.Name, X = survivor.Character.X, Y = survivor.Character.Y, Success = true });
            if (survivor.GroupId == 0 && survivor.Trust >= 55f)
            {
                survivor.GroupId = 1; survivor.Task = SurvivorTask.Follow;
                events?.Add(new GameEvent { Type = GameEventType.Npc, Message = survivor.Character.Name + " joined your community!", X = survivor.Character.X, Y = survivor.Character.Y, Success = true });
            }
            return true;
        }

        /// <summary>
        /// Communities the morale using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        public static float CommunityMorale(WorldState world)
        {
            int count = 0; float sum = 0f;
            for (int i = 0; i < world.Survivors.Count; i++)
                if (world.Survivors[i].GroupId == 1 && !world.Survivors[i].Hostile && !world.Survivors[i].Character.IsDead) { sum += world.Survivors[i].Morale; count++; }
            return count > 0 ? sum / count : 0f;
        }
    }
}
