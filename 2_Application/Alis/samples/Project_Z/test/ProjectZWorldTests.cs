using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project world tests class
    /// </summary>
    public sealed class ProjectZWorldTests
    {
        /// <summary>
        /// Tests that city generation contains all fifteen districts and a connected road network
        /// </summary>
        [Fact]
        public void CityGeneration_ContainsAllFifteenDistrictsAndAConnectedRoadNetwork()
        {
            ProjectZGame game = TestSupport.NewCityGame(o => o.ZombiePopulationMultiplier = 0.15f);
            WorldState w = game.World;
            Assert.Equal(ProjectZConstants.WorldSize, w.Width);
            Assert.Equal(ProjectZConstants.WorldSize, w.Height);
            Assert.Equal(ProjectZConstants.WorldSize * ProjectZConstants.WorldSize, w.Tiles.Length);
            HashSet<District> districts = new HashSet<District>();
            int roadTiles = 0, sidewalkTiles = 0;
            for (int y = 0; y < w.Height; y++)
                for (int x = 0; x < w.Width; x++)
                {
                    Tile t = w.TileAt(x, y);
                    Assert.NotNull(t);
                    if (t.Kind == TileKind.Road) roadTiles++;
                    if (t.Kind == TileKind.Sidewalk) sidewalkTiles++;
                }
            for (int by = 0; by < 8; by++) for (int bx = 0; bx < 8; bx++) districts.Add(CityGenerator.DistrictAtBlock(bx, by));
            Assert.Equal(15, districts.Count);
            Assert.All(Enum.GetValues(typeof(District)).Cast<District>(), d => Assert.Contains(d, districts));
            Assert.True(roadTiles > 1500);
            Assert.True(sidewalkTiles > 1500);

            // Every road tile is reachable through the road network.
            int start = -1;
            for (int i = 0; i < w.Tiles.Length && start < 0; i++) if (w.Tiles[i].Kind == TileKind.Road) start = i;
            bool[] seen = new bool[w.Tiles.Length];
            Queue<int> q = new Queue<int>();
            seen[start] = true; q.Enqueue(start);
            int reached = 0;
            while (q.Count > 0)
            {
                int cur = q.Dequeue(); reached++;
                int cx = cur % w.Width, cy = cur / w.Width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w.Width || ny >= w.Height) continue;
                    int ni = ny * w.Width + nx;
                    if (seen[ni] || w.Tiles[ni].Kind != TileKind.Road) continue;
                    seen[ni] = true; q.Enqueue(ni);
                }
            }
            Assert.Equal(roadTiles, reached);
        }

        /// <summary>
        /// Tests that city generation buildings have explorable interiors doors windows containers and loot
        /// </summary>
        [Fact]
        public void CityGeneration_BuildingsHaveExplorableInteriorsDoorsWindowsContainersAndLoot()
        {
            WorldState w = TestSupport.NewCityGame(o => { o.ZombiePopulationMultiplier = 0.1f; o.LootAbundance = 1.4f; }).World;
            Assert.True(w.Buildings.Count >= 35, "Expected a dense city, found " + w.Buildings.Count + " buildings.");
            HashSet<BuildingType> types = new HashSet<BuildingType>(w.Buildings.Select(b => b.Type));
            foreach (BuildingType required in new[] { BuildingType.House, BuildingType.Hospital, BuildingType.PoliceStation, BuildingType.Supermarket, BuildingType.Warehouse, BuildingType.School, BuildingType.Restaurant, BuildingType.GasStation, BuildingType.Military, BuildingType.Farmhouse, BuildingType.Cabin })
                Assert.Contains(required, types);
            Assert.True(types.Contains(BuildingType.Apartment) || types.Contains(BuildingType.Office));
            Assert.True(types.Contains(BuildingType.Workshop) || types.Contains(BuildingType.Garage));
            HashSet<string> allLootIds = new HashSet<string>();
            int emptyContainers = 0, stockedContainers = 0, totalContainers = 0;
            for (int bi = 0; bi < w.Buildings.Count; bi++)
            {
                Building b = w.Buildings[bi];
                Assert.True(b.W > 5 && b.H > 4);
                Assert.True(b.Rooms.Count >= 2);
                Tile door = w.TileAt(b.DoorX, b.DoorY);
                Assert.Equal(TileKind.Door, door.Kind);
                Assert.Equal(b.Id, door.BuildingId);
                Assert.True(door.MaxStructureHp > 0f);
                int windows = 0, floorCells = 0;
                for (int y = b.Y; y < b.Y + b.H; y++)
                    for (int x = b.X; x < b.X + b.W; x++)
                    {
                        Tile t = w.TileAt(x, y);
                        Assert.Equal(b.Id, t.BuildingId);
                        if (t.Kind == TileKind.Window) windows++;
                        if (t.Kind == TileKind.Floor) floorCells++;
                    }
                Assert.True(windows >= 2, b.Name + " should have windows.");
                Assert.True(b.Rooms.Sum(r => r.W * r.H) >= 14 && floorCells >= 8, b.Name + " should have a real interior.");
                // Entry interior tile must be reachable and free.
                Tile inside = w.TileAt(b.DoorX, b.DoorY - 1);
                Assert.True(inside.Kind == TileKind.Floor, b.Name + " entry interior is blocked by " + inside.Kind + "/" + inside.Prop);
                List<WorldContainer> containers = w.Containers.Where(c => c.BuildingId == b.Id).ToList();
                Assert.True(containers.Count > 0, b.Name + " " + b.Type + " rect " + b.X + "," + b.Y + " " + b.W + "x" + b.H + " door " + b.DoorX + "," + b.DoorY + " has no containers.");
                HashSet<int> reachable = ReachableInteriorCells(w, b);
                foreach (WorldContainer c in containers)
                {
                    totalContainers++;
                    if (c.Items.Count == 0) emptyContainers++; else stockedContainers++;
                    foreach (ItemStack stack in c.Items) { Assert.True(ItemDatabase.Exists(stack.ItemId), "Invalid loot id " + stack.ItemId); allLootIds.Add(stack.ItemId); }
                    bool adjacentReachable = false;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = c.TileX + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = c.TileY + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < b.X || ny < b.Y || nx >= b.X + b.W || ny >= b.Y + b.H) continue;
                        if (reachable.Contains(ny * 1000 + nx)) { adjacentReachable = true; break; }
                    }
                    if (!adjacentReachable)
                    {
                        string detail = b.Name + " rect " + b.X + "," + b.Y + " " + b.W + "x" + b.H + " door " + b.DoorX + "," + b.DoorY + " container " + c.Name + " at " + c.TileX + "," + c.TileY + " neighbors:";
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = c.TileX + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = c.TileY + (d == 2 ? 1 : d == 3 ? -1 : 0);
                            Tile nt = w.TileAt(nx, ny);
                            detail += " [" + nx + "," + ny + " " + nt?.Kind + "/" + nt?.Prop + (reachable.Contains(ny * 1000 + nx) ? " R" : " -") + "]";
                        }
                        Assert.True(false, detail);
                    }
                }
            }
            Assert.True(totalContainers >= 150);
            Assert.True(stockedContainers > emptyContainers, "Loot abundance should leave more stocked than empty containers.");
            Assert.True(emptyContainers > 5, "Some containers should be empty.");
            foreach (string item in new[] { "bandage", "planks", "canned_beans", "water_bottle", "ammo_9mm", "seeds" })
                Assert.Contains(item, allLootIds);
        }

        /// <summary>
        /// Reachables the interior cells using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <returns>The seen</returns>
        private static HashSet<int> ReachableInteriorCells(WorldState w, Building b)
        {
            HashSet<int> seen = new HashSet<int>();
            Queue<int> q = new Queue<int>();
            int sx = b.DoorX, sy = b.DoorY - 1;
            Tile start = w.TileAt(sx, sy);
            if (start == null || start.Kind != TileKind.Floor) return seen;
            seen.Add(sy * 1000 + sx); q.Enqueue(sy * 1000 + sx);
            int[] dx = { 0, 1, 0, -1 }, dy = { -1, 0, 1, 0 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue(); int cx = cur % 1000, cy = cur / 1000;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx <= b.X || ny <= b.Y || nx >= b.X + b.W - 1 || ny >= b.Y + b.H - 1) continue;
                    int key = ny * 1000 + nx;
                    if (seen.Contains(key)) continue;
                    Tile t = w.TileAt(nx, ny);
                    if (t == null || t.Kind != TileKind.Floor) continue;
                    seen.Add(key); q.Enqueue(key);
                }
            }
            return seen;
        }

        /// <summary>
        /// Tests that city generation is deterministic by seed and varies between seeds
        /// </summary>
        [Fact]
        public void CityGeneration_IsDeterministicBySeedAndVariesBetweenSeeds()
        {
            ProjectZGame a = TestSupport.NewCityGame(o => { o.Seed = 9001UL; o.ZombiePopulationMultiplier = 0.25f; });
            ProjectZGame b = TestSupport.NewCityGame(o => { o.Seed = 9001UL; o.ZombiePopulationMultiplier = 0.25f; });
            ProjectZGame c = TestSupport.NewCityGame(o => { o.Seed = 9002UL; o.ZombiePopulationMultiplier = 0.25f; });
            Assert.Equal(a.World.Buildings.Count, b.World.Buildings.Count);
            Assert.Equal(a.World.Zombies.Count, b.World.Zombies.Count);
            Assert.Equal(a.World.Vehicles.Count, b.World.Vehicles.Count);
            Assert.Equal(a.World.Containers.Count, b.World.Containers.Count);
            for (int i = 0; i < a.World.Buildings.Count; i++) Assert.Equal(a.World.Buildings[i].Name, b.World.Buildings[i].Name);
            for (int i = 0; i < a.World.Zombies.Count; i++)
            {
                Assert.Equal(a.World.Zombies[i].X, b.World.Zombies[i].X, 3);
                Assert.Equal(a.World.Zombies[i].Y, b.World.Zombies[i].Y, 3);
            }
            for (int i = 0; i < 500; i++) Assert.Equal(a.World.Tiles[i].Kind, b.World.Tiles[i].Kind);
            Assert.NotEqual(a.World.Player.X, c.World.Player.X + 100000f); // sanity that player exists
            bool differs = a.World.Buildings.Count != c.World.Buildings.Count || a.World.Zombies.Count != c.World.Zombies.Count || a.World.Vehicles.Count != c.World.Vehicles.Count;
            if (!differs)
            {
                for (int i = 0; i < a.World.Zombies.Count; i++)
                    if (Math.Abs(a.World.Zombies[i].X - c.World.Zombies[i].X) > 0.01f) { differs = true; break; }
            }
            Assert.True(differs, "Different seeds should produce different worlds.");
        }

        /// <summary>
        /// Tests that city generation start house has supplies vehicle survivors and no immediate zombie
        /// </summary>
        [Fact]
        public void CityGeneration_StartHouseHasSuppliesVehicleSurvivorsAndNoImmediateZombie()
        {
            WorldState w = TestSupport.NewCityGame(o => { o.Seed = 31337UL; o.ZombiePopulationMultiplier = 0.8f; }).World;
            Building start = w.Buildings.FirstOrDefault(b => b.Visited);
            Assert.NotNull(start);
            Assert.True(start.Discovered);
            Tile under = w.TileAt(w.Player.TileX, w.Player.TileY);
            Assert.Equal(TileKind.Floor, under.Kind);
            Assert.Equal(start.Id, under.BuildingId);
            Assert.True(InventorySystem.HasItem(w.Player, "battery_radio"));
            Assert.True(InventorySystem.HasItem(w.Player, "walkie_talkie"));
            Assert.True(InventorySystem.HasItem(w.Player, "water_bottle"));
            Assert.True(InventorySystem.HasItem(w.Player, "city_map"));
            Assert.NotNull(w.Player.Equipment.Bag);
            Assert.NotNull(w.Player.Equipment.Light);
            List<WorldContainer> starters = w.Containers.Where(c => c.BuildingId == start.Id).ToList();
            Assert.NotEmpty(starters);
            bool hasBat = starters.Any(c => c.Items.Any(i => i.ItemId == "baseball_bat"));
            bool hasFood = starters.Any(c => c.Items.Any(i => i.ItemId == "canned_soup" || i.ItemId == "canned_beans"));
            Assert.True(hasBat);
            Assert.True(hasFood);
            Assert.True(w.Vehicles.Count >= 8, "Expected usable vehicles in the city, found " + w.Vehicles.Count);
            Assert.True(w.Survivors.Count >= 5);
            Assert.Equal(w.Survivors.Count, w.Survivors.Select(s => s.Character.Name).Distinct().Count());
            Assert.True(w.Zombies.Count > 30);
            float ts = ProjectZConstants.TileSize;
            foreach (Zombie z in w.Zombies)
                Assert.True(GridNavigation.DistanceTiles(z.X, z.Y, w.Player.X, w.Player.Y) >= 5.5f * ts, "Zombie spawned on top of the player.");
            foreach (Vehicle v in w.Vehicles)
            {
                Tile t = w.TileAtPixel(v.X, v.Y);
                Assert.NotNull(t);
                Assert.True(t.Kind == TileKind.Road || t.Kind == TileKind.Sidewalk, "Vehicle should be parked on a road or driveway, found " + t.Kind);
            }
        }

        /// <summary>
        /// Tests that chunks load unload and keep world changes across visits
        /// </summary>
        [Fact]
        public void Chunks_LoadUnloadAndKeepWorldChangesAcrossVisits()
        {
            ProjectZGame game = TestSupport.NewCityGame();
            WorldState w = game.World;
            ChunkManager chunks = new ChunkManager();
            int startTx = w.Player.TileX, startTy = w.Player.TileY;
            chunks.Update(w, startTx, startTy, 2);
            Assert.Equal(ExpectedLoadedChunks(startTx / 16, startTy / 16, 2), chunks.LoadedCount);
            Assert.True(chunks.IsChunkLoaded(startTx / 16, startTy / 16));
            // Change a tile inside the loaded chunk.
            int tx = startTx + 1, ty = startTy + 1;
            Tile modified = w.TileAt(tx, ty);
            modified.Kind = TileKind.Rubble; modified.PlayerBuilt = true; modified.BarricadeHp = 77f;
            // Move far away so the original chunk is outside the active radius.
            int farX = 116, farY = 116;
            chunks.Update(w, farX, farY, 2);
            Assert.False(chunks.IsChunkLoaded(startTx / 16, startTy / 16));
            Assert.True(chunks.IsChunkLoaded(7, 7));
            Assert.True(chunks.LastTransitionCount > 0);
            // Return: tile state was never destroyed with the chunk.
            chunks.Update(w, startTx, startTy, 2);
            Tile again = w.TileAt(tx, ty);
            Assert.Equal(TileKind.Rubble, again.Kind);
            Assert.True(again.PlayerBuilt);
            Assert.Equal(77f, again.BarricadeHp);
            Assert.Equal(ExpectedLoadedChunks(startTx / 16, startTy / 16, 2), chunks.LoadedCount);
            int changed = chunks.MarkExplored(w, 72, 72);
            Assert.True(changed > 0);
            Assert.True(chunks.WasChunkExplored(w, 4, 4));
        }

        /// <summary>
        /// Tests that loot tables fill containers with valid district specific items and variable states
        /// </summary>
        [Fact]
        public void LootTables_FillContainersWithValidDistrictSpecificItemsAndVariableStates()
        {
            WorldState w = TestSupport.FlatWorld(false);
            WorldContainer hospital = new WorldContainer { Id = w.NextId(), Kind = ContainerKind.Shelf, CapacityKg = 60f };
            WorldContainer police = new WorldContainer { Id = w.NextId(), Kind = ContainerKind.Locker, CapacityKg = 60f };
            WorldContainer market = new WorldContainer { Id = w.NextId(), Kind = ContainerKind.Fridge, CapacityKg = 60f };
            WorldContainer workshop = new WorldContainer { Id = w.NextId(), Kind = ContainerKind.Crate, CapacityKg = 60f };
            HashSet<string> hospitalItems = new HashSet<string>(), policeItems = new HashSet<string>(), marketItems = new HashSet<string>(), workshopItems = new HashSet<string>();
            for (int i = 0; i < 60; i++)
            {
                LootSystem.FillContainer(w, hospital, BuildingType.Hospital, District.Hospital, 1.6f);
                LootSystem.FillContainer(w, police, BuildingType.PoliceStation, District.Police, 1.6f);
                LootSystem.FillContainer(w, market, BuildingType.Supermarket, District.Supermarket, 1.6f);
                LootSystem.FillContainer(w, workshop, BuildingType.Workshop, District.Industrial, 1.6f);
                foreach (ItemStack s in hospital.Items) hospitalItems.Add(s.ItemId);
                foreach (ItemStack s in police.Items) policeItems.Add(s.ItemId);
                foreach (ItemStack s in market.Items) marketItems.Add(s.ItemId);
                foreach (ItemStack s in workshop.Items) workshopItems.Add(s.ItemId);
            }
            Assert.Contains(hospitalItems, id => ItemDatabase.Get(id).Category == ItemCategory.Medical);
            Assert.Contains("bandage", hospitalItems);
            Assert.Contains(policeItems, id => ItemDatabase.Get(id).IsFirearm);
            Assert.Contains("ammo_9mm", policeItems);
            Assert.Contains(marketItems, id => ItemDatabase.Get(id).IsFood || ItemDatabase.Get(id).Category == ItemCategory.Drink);
            Assert.Contains(workshopItems, id => ItemDatabase.Get(id).Category == ItemCategory.Tool || id == "fuel_can" || id == "engine_part");
            // Perishables carry freshness state, gear carries variable condition.
            LootSystem.FillContainer(w, market, BuildingType.Supermarket, District.Supermarket, 4f);
            for (int attempt = 0; attempt < 25; attempt++)
            {
                LootSystem.FillContainer(w, hospital, BuildingType.Hospital, District.Hospital, 5f);
                foreach (ItemStack s in hospital.Items)
                {
                    ItemDefinition def = ItemDatabase.Get(s.ItemId);
                    Assert.InRange(s.Condition, 0.2f, 1f);
                    if (def.IsPerishable) Assert.InRange(s.Freshness, 0.2f, 1f);
                }
            }
        }

        /// <summary>
        /// Tests that world doors windows and vaulting stay consistent
        /// </summary>
        [Fact]
        public void World_DoorsWindowsAndVaultingStayConsistent()
        {
            ProjectZGame game = TestSupport.NewCityGame();
            // Move the player to an actual door in the city and test opening/closing.
            Building b = game.World.Buildings.First();
            Tile door = game.World.TileAt(b.DoorX, b.DoorY);
            door.Open = false; door.Locked = false; door.BarricadeHp = 0f;
            game.World.Player.X = (b.DoorX + 0.5f) * TestSupport.Ts; game.World.Player.Y = (b.DoorY + 0.9f) * TestSupport.Ts;
            Assert.False(GridNavigation.IsPassableForPlayer(game.World, b.DoorX, b.DoorY, true));
            Assert.True(game.ToggleDoorAt(b.DoorX, b.DoorY));
            Assert.True(door.Open);
            Assert.True(GridNavigation.IsPassableForPlayer(game.World, b.DoorX, b.DoorY, true));
            Assert.True(game.ToggleDoorAt(b.DoorX, b.DoorY));
            Assert.False(door.Open);
            // Locked door with no crowbar fails, with crowbar succeeds.
            door.Locked = true;
            Assert.False(game.ToggleDoorAt(b.DoorX, b.DoorY));
            Assert.True(door.Locked);
            Assert.True(InventorySystem.HasToolTag(game.World.Player, "crowbar") == false);
            TestSupport.Give(game.World.Player, "crowbar", 1);
            Assert.True(game.ToggleDoorAt(b.DoorX, b.DoorY));
            Assert.False(door.Locked);
            // Find a window and break it. Broken windows are passable (slow vault) but still block sight.
            Tile window = null; int wx = 0, wy = 0;
            for (int y = b.Y; y < b.Y + b.H && window == null; y++)
                for (int x = b.X; x < b.X + b.W && window == null; x++)
                    if (game.World.TileAt(x, y).Kind == TileKind.Window) { window = game.World.TileAt(x, y); wx = x; wy = y; }
            Assert.NotNull(window);
            window.Broken = false; window.MaxStructureHp = 40f; window.StructureHp = 40f; window.BarricadeHp = 0f;
            // Make sure a free tile exists beside the window for the interaction range.
            int sx = wx + 1, sy = wy;
            Tile side = game.World.TileAt(sx, sy);
            if (side == null || side.IsSolidForPlayer()) { sx = wx - 1; side = game.World.TileAt(sx, sy); }
            game.World.Player.X = (sx + 0.5f) * TestSupport.Ts; game.World.Player.Y = (sy + 0.5f) * TestSupport.Ts;
            Assert.False(GridNavigation.CanOccupyForCharacter(game.World, (wx + 0.5f) * TestSupport.Ts, (wy + 0.5f) * TestSupport.Ts, 0.3f));
            int noiseBefore = game.World.Noises.Count;
            Assert.True(game.BreakWindowAt(wx, wy));
            Assert.True(window.Broken);
            Assert.True(GridNavigation.CanOccupyForCharacter(game.World, (wx + 0.5f) * TestSupport.Ts, (wy + 0.5f) * TestSupport.Ts, 0.3f));
            Assert.True(window.BlocksSight());
            Assert.True(game.World.Noises.Count > noiseBefore);
        }

        /// <summary>
        /// Expecteds the loaded chunks using the specified cx
        /// </summary>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <returns>The count</returns>
        private static int ExpectedLoadedChunks(int cx, int cy, int radius)
        {
            int count = 0;
            for (int y = cy - radius; y <= cy + radius; y++)
                for (int x = cx - radius; x <= cx + radius; x++)
                    if (x >= 0 && y >= 0 && x < ProjectZConstants.BlocksPerSide && y < ProjectZConstants.BlocksPerSide) count++;
            return count;
        }
    }
}
