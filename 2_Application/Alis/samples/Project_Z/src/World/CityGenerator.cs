// --------------------------------------------------------------------------
//  File:CityGenerator.cs
//  Alis: PROJECT Z - seeded open-world city generator with 15 districts, roads, explorable buildings, interiors, loot, zombies, survivors and vehicles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The city generator class
    /// </summary>
    public static class CityGenerator
    {
        /// <summary>
        /// The forest
        /// </summary>
        public static readonly District[,] Layout =
        {
            { District.Forest, District.Rural, District.Farm, District.Farm, District.Forest, District.Military, District.Rural, District.Forest },
            { District.Residential, District.Residential, District.School, District.Residential, District.Commercial, District.Industrial, District.Industrial, District.Rural },
            { District.Residential, District.Abandoned, District.Commercial, District.Hospital, District.Commercial, District.Warehouse, District.Industrial, District.Rural },
            { District.Commercial, District.Commercial, District.Police, District.Downtown, District.Downtown, District.GasStation, District.Warehouse, District.Rural },
            { District.Abandoned, District.Residential, District.Supermarket, District.Downtown, District.Downtown, District.Commercial, District.Warehouse, District.Farm },
            { District.Residential, District.Residential, District.School, District.Commercial, District.Downtown, District.Commercial, District.Industrial, District.Farm },
            { District.Rural, District.Farm, District.Farm, District.Warehouse, District.Residential, District.Abandoned, District.Industrial, District.Forest },
            { District.Forest, District.Rural, District.Farm, District.Forest, District.Residential, District.Abandoned, District.Rural, District.Forest }
        };

        /// <summary>
        /// The start block
        /// </summary>
        private static readonly (int X, int Y) StartBlock = (1, 1);

        /// <summary>
        /// Districts the at block using the specified bx
        /// </summary>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The district</returns>
        public static District DistrictAtBlock(int bx, int by)
        {
            if (bx < 0 || by < 0 || bx >= ProjectZConstants.BlocksPerSide || by >= ProjectZConstants.BlocksPerSide) return District.Rural;
            return Layout[bx, by];
        }

        /// <summary>
        /// Districts the for tile using the specified tx
        /// </summary>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The district</returns>
        public static District DistrictForTile(int tx, int ty)
        {
            return DistrictAtBlock(tx / ProjectZConstants.BlockSize, ty / ProjectZConstants.BlockSize);
        }

        /// <summary>
        /// Generates the rules
        /// </summary>
        /// <param name="rules">The rules</param>
        /// <param name="seed">The seed</param>
        /// <param name="worldName">The world name</param>
        /// <returns>The world state</returns>
        public static WorldState Generate(ProjectZRules rules, ulong seed, string worldName = "Willow Creek")
        {
            return Generate(rules, seed, worldName, "Alex", ProfessionType.Unemployed, null);
        }

        /// <summary>
        /// Generates the rules
        /// </summary>
        /// <param name="rules">The rules</param>
        /// <param name="seed">The seed</param>
        /// <param name="worldName">The world name</param>
        /// <param name="playerName">The player name</param>
        /// <param name="profession">The profession</param>
        /// <param name="traits">The traits</param>
        /// <returns>The </returns>
        public static WorldState Generate(ProjectZRules rules, ulong seed, string worldName, string playerName, ProfessionType profession, List<TraitType> traits)
        {
            if (rules == null) rules = new ProjectZRules();
            WorldState w = new WorldState
            {
                Seed = seed, Rng = new Rng(seed), Rules = rules, WorldName = string.IsNullOrWhiteSpace(worldName) ? "Willow Creek" : worldName,
                Width = ProjectZConstants.WorldSize, Height = ProjectZConstants.WorldSize, Tiles = new Tile[ProjectZConstants.WorldSize * ProjectZConstants.WorldSize]
            };
            for (int i = 0; i < w.Tiles.Length; i++) w.Tiles[i] = new Tile { Kind = TileKind.Grass, BuildingId = -1, RoomId = -1 };
            w.Time = new WorldTimeState { TotalHours = 8.0 };
            w.Weather = new WeatherState();
            w.Radio = new RadioState();
            w.Utilities = new UtilitiesState();
            WeatherSystem.Initialize(w);
            UtilitiesSystem.Initialize(w);
            GenerateBlocks(w);
            GenerateStartCharacter(w, playerName, profession, traits);
            PlaceSurvivors(w);
            PlaceVehicles(w);
            PlaceZombies(w);
            EnsureStarterHouse(w);
            EventSystem.Initialize(w);
            w.Rules = rules;
            MarkInitialChunks(w);
            return w;
        }

        /// <summary>
        /// Generates the blocks using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void GenerateBlocks(WorldState w)
        {
            for (int by = 0; by < ProjectZConstants.BlocksPerSide; by++)
            {
                for (int bx = 0; bx < ProjectZConstants.BlocksPerSide; bx++)
                {
                    District district = Layout[bx, by];
                    int blockX = bx * ProjectZConstants.BlockSize, blockY = by * ProjectZConstants.BlockSize;
                    for (int ly = 0; ly < ProjectZConstants.BlockSize; ly++)
                    {
                        for (int lx = 0; lx < ProjectZConstants.BlockSize; lx++)
                        {
                            Tile tile = w.TileAt(blockX + lx, blockY + ly);
                            if (tile == null) continue;
                            if (lx < 2 || ly < 2) tile.Kind = TileKind.Road;
                            else if (lx < 4 || ly < 4) tile.Kind = TileKind.Sidewalk;
                            else
                            {
                                if (district == District.Downtown || district == District.Commercial || district == District.Hospital || district == District.Police || district == District.GasStation || district == District.Supermarket || district == District.Warehouse || district == District.School || district == District.Military)
                                    tile.Kind = TileKind.Concrete;
                                else tile.Kind = TileKind.Grass;
                            }
                        }
                    }
                    BuildingType? type = ChooseBuildingType(district, bx, by, w.Rng, out int bw, out int bh);
                    if (type.HasValue) AddBuilding(w, district, type.Value, blockX, blockY, bw, bh, bx, by);
                    DecorateLot(w, district, blockX, blockY, bx, by);
                }
            }
        }

        /// <summary>
        /// Chooses the building type using the specified district
        /// </summary>
        /// <param name="district">The district</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <param name="rng">The rng</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The building type</returns>
        private static BuildingType? ChooseBuildingType(District district, int bx, int by, Rng rng, out int width, out int height)
        {
            width = 8; height = 7;
            switch (district)
            {
                case District.Residential: width = 8; height = 7; return BuildingType.House;
                case District.Abandoned: width = 8; height = 7; return BuildingType.House;
                case District.Downtown: width = 10; height = 9; return (bx + by) % 2 == 0 ? BuildingType.Office : BuildingType.Apartment;
                case District.Commercial: width = 10; height = 8; return (bx + by) % 2 == 0 ? BuildingType.Shop : BuildingType.Restaurant;
                case District.Hospital: width = 10; height = 10; return BuildingType.Hospital;
                case District.Police: width = 10; height = 9; return BuildingType.PoliceStation;
                case District.Industrial: width = 10; height = 9; return (bx + by) % 2 == 0 ? BuildingType.Workshop : BuildingType.Garage;
                case District.GasStation: width = 10; height = 8; return BuildingType.GasStation;
                case District.Supermarket: width = 10; height = 9; return BuildingType.Supermarket;
                case District.Warehouse: width = 10; height = 10; return BuildingType.Warehouse;
                case District.School: width = 10; height = 10; return BuildingType.School;
                case District.Farm: width = (bx + by) % 2 == 0 ? 8 : 10; height = (bx + by) % 2 == 0 ? 7 : 8; return (bx + by) % 2 == 0 ? BuildingType.Farmhouse : BuildingType.Barn;
                case District.Rural: width = 7; height = 6; return rng.Chance(0.35f) ? BuildingType.Farmhouse : BuildingType.Cabin;
                case District.Forest: if ((bx * 3 + by) % 2 == 0) { width = 7; height = 6; return BuildingType.Cabin; } return null;
                case District.Military: width = 10; height = 10; return BuildingType.Military;
                default: return null;
            }
        }

        /// <summary>
        /// Adds the building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="district">The district</param>
        /// <param name="type">The type</param>
        /// <param name="blockX">The block</param>
        /// <param name="blockY">The block</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The </returns>
        private static Building AddBuilding(WorldState w, District district, BuildingType type, int blockX, int blockY, int width, int height, int bx, int by)
        {
            int lotX = blockX + 4, lotY = blockY + 4;
            int x0 = lotX + (12 - width) / 2, y0 = lotY + (12 - height) / 2;
            Building b = new Building
            {
                Id = w.NextId(), Type = type, District = district, X = x0, Y = y0, W = width, H = height,
                Name = MakeBuildingName(type, w.Buildings.Count + 1), Discovered = false, Visited = false
            };
            for (int ly = 0; ly < height; ly++)
            {
                for (int lx = 0; lx < width; lx++)
                {
                    Tile tile = w.TileAt(x0 + lx, y0 + ly);
                    if (tile == null) continue;
                    bool border = lx == 0 || ly == 0 || lx == width - 1 || ly == height - 1;
                    tile.Kind = border ? TileKind.Wall : TileKind.Floor;
                    tile.BuildingId = b.Id; tile.RoomId = border ? -1 : 1; tile.Prop = PropKind.None; tile.ContainerId = -1; tile.Open = false; tile.Locked = false; tile.Broken = false; tile.PlayerBuilt = false;
                    tile.MaxStructureHp = 0f; tile.StructureHp = 0f; tile.MaxBarricadeHp = 0f; tile.BarricadeHp = 0f;
                }
            }
            int partX = width / 2;
            int gapY = height / 2;
            bool thirdRoom = height >= 9;
            int partY = thirdRoom ? height / 2 + 1 : height / 2;
            int gapX = partX + 1 + ((width - 2) - (partX + 1)) / 2;
            // Assign room ids to floors and build the partition walls.
            for (int ly = 1; ly < height - 1; ly++)
            {
                for (int lx = 1; lx < width - 1; lx++)
                {
                    Tile tile = w.TileAt(x0 + lx, y0 + ly);
                    if (tile == null) continue;
                    if (ly < partY || !thirdRoom) tile.RoomId = lx < partX ? 1 : 2;
                    else if (ly == partY) tile.RoomId = lx < partX ? 1 : (lx == gapX ? 3 : -1);
                    else tile.RoomId = lx < partX ? 1 : 3;
                }
            }
            // Vertical partition with a door gap.
            for (int ly = 1; ly < height - 1; ly++)
            {
                if (ly == gapY) continue;
                Tile tile = w.TileAt(x0 + partX, y0 + ly);
                if (tile == null) continue;
                tile.Kind = TileKind.Wall; tile.RoomId = -1;
            }
            if (thirdRoom)
            {
                for (int lx = partX + 1; lx < width - 1; lx++)
                {
                    if (lx == gapX) continue;
                    Tile tile = w.TileAt(x0 + lx, y0 + partY);
                    if (tile == null) continue;
                    tile.Kind = TileKind.Wall; tile.RoomId = -1;
                }
            }
            // Main entrance on the south wall into the lower-right room.
            int doorLocalX = partX + 1 + ((width - 2) - (partX + 1)) / 2;
            int doorLocalY = height - 1;
            Tile door = w.TileAt(x0 + doorLocalX, y0 + doorLocalY);
            if (door != null)
            {
                door.Kind = TileKind.Door; door.Open = false; door.Locked = false; door.BuildingId = b.Id; door.RoomId = -1;
                door.MaxStructureHp = 92f + w.Rng.NextFloat() * 26f; door.StructureHp = door.MaxStructureHp;
                if (type == BuildingType.Military || type == BuildingType.PoliceStation) door.Locked = w.Rng.Chance(0.40f);
                else if (type != BuildingType.House && type != BuildingType.Cabin && type != BuildingType.Apartment) door.Locked = w.Rng.Chance(0.10f);
                b.DoorX = x0 + doorLocalX; b.DoorY = y0 + doorLocalY;
            }
            else { b.DoorX = x0 + doorLocalX; b.DoorY = y0 + doorLocalY; }
            // Windows on outer walls, with a modest durability so they can be broken for entry or noise.
            for (int lx = 1; lx < width - 1; lx++)
            {
                if (lx != doorLocalX)
                {
                    if (lx % 2 == 0) MakeWindow(w, x0 + lx, y0, b.Id);
                    if (lx % 2 == 0) MakeWindow(w, x0 + lx, y0 + height - 1, b.Id);
                }
            }
            for (int ly = 1; ly < height - 1; ly++)
            {
                if (ly % 2 == 0 || ly == gapY)
                {
                    MakeWindow(w, x0, y0 + ly, b.Id);
                    MakeWindow(w, x0 + width - 1, y0 + ly, b.Id);
                }
            }
            // Room labels.
            b.Rooms.Add(new RoomInfo { Id = 1, Name = RoomName(type, 1), X = x0 + 1, Y = y0 + 1, W = partX - 1, H = height - 2 });
            if (thirdRoom)
            {
                b.Rooms.Add(new RoomInfo { Id = 2, Name = RoomName(type, 2), X = x0 + partX + 1, Y = y0 + 1, W = width - partX - 2, H = partY - 1 });
                b.Rooms.Add(new RoomInfo { Id = 3, Name = RoomName(type, 3), X = x0 + partX + 1, Y = y0 + partY + 1, W = width - partX - 2, H = height - partY - 2 });
            }
            else
            {
                b.Rooms.Add(new RoomInfo { Id = 2, Name = RoomName(type, 2), X = x0 + partX + 1, Y = y0 + 1, W = width - partX - 2, H = height - 2 });
            }
            b.RoomCount = b.Rooms.Count;
            b.HasAlarm = (type == BuildingType.Shop || type == BuildingType.Office || type == BuildingType.Supermarket || type == BuildingType.Warehouse || type == BuildingType.School || type == BuildingType.PoliceStation || type == BuildingType.Hospital || type == BuildingType.Military || type == BuildingType.GasStation || type == BuildingType.Workshop || type == BuildingType.Garage) && ((b.Id + bx * 3 + by * 5) % 3 == 0);
            w.Buildings.Add(b);
            var reserved = BuildReservedSet(w, b, doorLocalX, doorLocalY, partX, gapY, thirdRoom, partY, gapX);
            PlaceProps(w, b, reserved, doorLocalX, doorLocalY);
            return b;
        }

        /// <summary>
        /// Makes the window using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="buildingId">The building id</param>
        private static void MakeWindow(WorldState w, int tx, int ty, int buildingId)
        {
            Tile tile = w.TileAt(tx, ty);
            if (tile == null || tile.BuildingId != buildingId) return;
            tile.Kind = TileKind.Window; tile.Open = false; tile.Locked = false; tile.Broken = false;
            tile.MaxStructureHp = 38f + w.Rng.NextFloat() * 14f; tile.StructureHp = tile.MaxStructureHp; tile.RoomId = -1;
        }

        /// <summary>
        /// Makes the building name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="index">The index</param>
        /// <returns>The string</returns>
        private static string MakeBuildingName(BuildingType type, int index)
        {
            switch (type)
            {
                case BuildingType.Hospital: return "St. Mercy Hospital";
                case BuildingType.PoliceStation: return "Precinct " + (10 + index % 8);
                case BuildingType.School: return "Maple Hill School";
                case BuildingType.Military: return "National Guard Compound";
                case BuildingType.Supermarket: return "FreshMart Supermarket";
                case BuildingType.Warehouse: return "Riverside Warehouse " + (index % 5 + 1);
                case BuildingType.GasStation: return "Last Stop Gas Station";
                case BuildingType.Farmhouse: return "Farmhouse " + index;
                case BuildingType.Barn: return "Barn " + index;
                case BuildingType.Cabin: return "Ranger Cabin " + index;
                case BuildingType.House: return "House " + index;
                case BuildingType.Apartment: return "Parkview Apartments";
                case BuildingType.Office: return "Civic Office " + (index % 6 + 1);
                case BuildingType.Shop: return "Corner Store " + (index % 5 + 1);
                case BuildingType.Restaurant: return "Railway Diner";
                case BuildingType.Workshop: return "Miller Workshop";
                case BuildingType.Garage: return "Municipal Garage";
                default: return EnumNames.BuildingName(type) + " " + index;
            }
        }

        /// <summary>
        /// Rooms the name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="roomId">The room id</param>
        /// <returns>The string</returns>
        private static string RoomName(BuildingType type, int roomId)
        {
            switch (type)
            {
                case BuildingType.Hospital: return roomId == 1 ? "Emergency Ward" : roomId == 2 ? "Pharmacy" : "Recovery Room";
                case BuildingType.PoliceStation: return roomId == 1 ? "Holding Area" : roomId == 2 ? "Briefing Room" : "Armoury";
                case BuildingType.School: return roomId == 1 ? "Classroom A" : roomId == 2 ? "Library" : "Cafeteria";
                case BuildingType.Supermarket: return roomId == 1 ? "Stockroom" : roomId == 2 ? "Produce Aisles" : "Checkouts";
                case BuildingType.Warehouse: return roomId == 1 ? "Loading Bay" : roomId == 2 ? "Dry Storage" : "Office";
                case BuildingType.Military: return roomId == 1 ? "Barracks" : roomId == 2 ? "Command Post" : "Armoury";
                case BuildingType.Restaurant: return roomId == 1 ? "Kitchen" : "Dining Area";
                case BuildingType.Workshop: return roomId == 1 ? "Machine Bay" : "Parts Room";
                case BuildingType.Garage: return roomId == 1 ? "Service Bay" : "Tool Room";
                case BuildingType.House:
                case BuildingType.Cabin:
                case BuildingType.Apartment:
                case BuildingType.Farmhouse: return roomId == 1 ? "Kitchen" : roomId == 2 ? "Living Room" : "Bedroom";
                case BuildingType.Barn: return roomId == 1 ? "Stables" : "Feed Store";
                default: return roomId == 1 ? "Back Room" : "Front Room";
            }
        }

        /// <summary>
        /// Builds the reserved set using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="doorLocalX">The door local</param>
        /// <param name="doorLocalY">The door local</param>
        /// <param name="partX">The part</param>
        /// <param name="gapY">The gap</param>
        /// <param name="thirdRoom">The third room</param>
        /// <param name="partY">The part</param>
        /// <param name="gapX">The gap</param>
        /// <returns>The reserved</returns>
        private static HashSet<int> BuildReservedSet(WorldState w, Building b, int doorLocalX, int doorLocalY, int partX, int gapY, bool thirdRoom, int partY, int gapX)
        {
            HashSet<int> reserved = new HashSet<int>();
            void Res(int lx, int ly)
            {
                if (lx <= 0 || ly <= 0 || lx >= b.W - 1 || ly >= b.H - 1) return;
                Tile floor = w.TileAt(b.X + lx, b.Y + ly);
                if (floor == null || floor.Kind != TileKind.Floor) return;
                reserved.Add((b.Y + ly) * ProjectZConstants.WorldSize + (b.X + lx));
            }
            Res(doorLocalX, doorLocalY - 1);
            Res(doorLocalX, doorLocalY - 2);
            Res(partX, gapY); Res(partX - 1, gapY); Res(partX + 1, gapY);
            if (thirdRoom) { Res(gapX, partY); Res(gapX, partY - 1); Res(gapX, partY + 1); }
            // Also reserve the interior cell just inside the door and a small clear corridor toward the partition gap.
            Res(doorLocalX - 1, doorLocalY - 1);
            return reserved;
        }

        /// <summary>
        /// Propses the for using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The prop kind array</returns>
        private static PropKind[] PropsFor(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.House: return new[] { PropKind.Fridge, PropKind.Bed, PropKind.Wardrobe, PropKind.Table, PropKind.Drawer, PropKind.Stove, PropKind.Shelf, PropKind.Sink };
                case BuildingType.Apartment: return new[] { PropKind.Fridge, PropKind.Bed, PropKind.Wardrobe, PropKind.Table, PropKind.Drawer, PropKind.Shelf, PropKind.Stove };
                case BuildingType.Shop: return new[] { PropKind.Shelf, PropKind.Shelf, PropKind.Counter, PropKind.Locker, PropKind.Drawer, PropKind.Shelf };
                case BuildingType.Office: return new[] { PropKind.Drawer, PropKind.Table, PropKind.Computer, PropKind.Shelf, PropKind.Locker, PropKind.Drawer };
                case BuildingType.Hospital: return new[] { PropKind.Fridge, PropKind.Shelf, PropKind.Locker, PropKind.Drawer, PropKind.Bed, PropKind.Bed, PropKind.Drawer, PropKind.Sink };
                case BuildingType.PoliceStation: return new[] { PropKind.Locker, PropKind.Locker, PropKind.Crate, PropKind.Drawer, PropKind.Table, PropKind.Shelf };
                case BuildingType.Garage: return new[] { PropKind.Workbench, PropKind.Shelf, PropKind.Crate, PropKind.Crate, PropKind.Drawer, PropKind.Locker };
                case BuildingType.Workshop: return new[] { PropKind.Workbench, PropKind.Shelf, PropKind.Shelf, PropKind.Crate, PropKind.Crate, PropKind.Drawer, PropKind.Locker };
                case BuildingType.Warehouse: return new[] { PropKind.Crate, PropKind.Crate, PropKind.Crate, PropKind.Crate, PropKind.Shelf, PropKind.Shelf, PropKind.Workbench };
                case BuildingType.Restaurant: return new[] { PropKind.Fridge, PropKind.Stove, PropKind.Sink, PropKind.Counter, PropKind.Table, PropKind.Shelf, PropKind.Drawer };
                case BuildingType.School: return new[] { PropKind.Locker, PropKind.Locker, PropKind.Shelf, PropKind.Shelf, PropKind.Table, PropKind.Drawer, PropKind.Computer };
                case BuildingType.Farmhouse: return new[] { PropKind.Fridge, PropKind.Stove, PropKind.Sink, PropKind.Bed, PropKind.Wardrobe, PropKind.Table, PropKind.Drawer, PropKind.Crate };
                case BuildingType.Barn: return new[] { PropKind.Crate, PropKind.Crate, PropKind.Crate, PropKind.Shelf, PropKind.Workbench };
                case BuildingType.Cabin: return new[] { PropKind.Bed, PropKind.Table, PropKind.Drawer, PropKind.Crate, PropKind.Shelf, PropKind.Stove };
                case BuildingType.Military: return new[] { PropKind.Crate, PropKind.Crate, PropKind.Crate, PropKind.Locker, PropKind.Locker, PropKind.Shelf, PropKind.Table };
                case BuildingType.GasStation: return new[] { PropKind.Shelf, PropKind.Shelf, PropKind.Counter, PropKind.Drawer, PropKind.Crate, PropKind.Shelf };
                case BuildingType.Supermarket: return new[] { PropKind.Shelf, PropKind.Shelf, PropKind.Shelf, PropKind.Shelf, PropKind.Fridge, PropKind.Counter, PropKind.Crate, PropKind.Fridge };
                default: return new[] { PropKind.Shelf, PropKind.Table, PropKind.Drawer };
            }
        }

        /// <summary>
        /// Containers the for using the specified prop
        /// </summary>
        /// <param name="prop">The prop</param>
        /// <returns>The container kind</returns>
        private static ContainerKind? ContainerFor(PropKind prop)
        {
            switch (prop)
            {
                case PropKind.Fridge: return ContainerKind.Fridge;
                case PropKind.Wardrobe: return ContainerKind.Wardrobe;
                case PropKind.Drawer: return ContainerKind.Drawer;
                case PropKind.Shelf: return ContainerKind.Shelf;
                case PropKind.Crate: return ContainerKind.Crate;
                case PropKind.Locker: return ContainerKind.Locker;
                case PropKind.Counter: return ContainerKind.Counter;
                default: return null;
            }
        }

        /// <summary>
        /// Places the props using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="reserved">The reserved</param>
        /// <param name="doorLocalX">The door local</param>
        /// <param name="doorLocalY">The door local</param>
        private static void PlaceProps(WorldState w, Building b, HashSet<int> reserved, int doorLocalX, int doorLocalY)
        {
            PropKind[] props = PropsFor(b.Type);
            int entryX = b.X + doorLocalX, entryY = b.Y + doorLocalY - 1;
            List<TilePoint> candidates = new List<TilePoint>();
            for (int ly = 1; ly < b.H - 1; ly++)
                for (int lx = 1; lx < b.W - 1; lx++)
                {
                    Tile t = w.TileAt(b.X + lx, b.Y + ly);
                    if (t == null || t.Kind != TileKind.Floor || reserved.Contains((b.Y + ly) * ProjectZConstants.WorldSize + (b.X + lx))) continue;
                    candidates.Add(new TilePoint(b.X + lx, b.Y + ly));
                }
            // Shuffle, then prefer cells adjacent to walls/partitions so rooms remain navigable.
            w.Rng.Shuffle(candidates);
            candidates.Sort((a, c) => WallAdjacency(w, b, c).CompareTo(WallAdjacency(w, b, a)));
            int placed = 0;
            for (int p = 0; p < props.Length && placed < props.Length; p++)
            {
                PropKind prop = props[p];
                bool done = false;
                for (int i = 0; i < candidates.Count && !done; i++)
                {
                    Tile tile = w.TileAt(candidates[i].X, candidates[i].Y);
                    if (tile == null || tile.Kind != TileKind.Floor) continue;
                    if (!WouldLeaveInteriorConnected(w, b, candidates[i].X, candidates[i].Y, entryX, entryY, reserved)) continue;
                    tile.Kind = TileKind.Furniture; tile.Prop = prop; tile.Open = false;
                    ContainerKind? ck = ContainerFor(prop);
                    if (ck.HasValue)
                    {
                        WorldContainer container = new WorldContainer
                        {
                            Id = w.NextId(), TileX = candidates[i].X, TileY = candidates[i].Y, Kind = ck.Value, Name = ContainerName(ck.Value),
                            BuildingId = b.Id, CapacityKg = LootSystem.CapacityFor(ck.Value), Searched = false
                        };
                        w.Containers.Add(container);
                        tile.ContainerId = container.Id;
                        LootSystem.FillContainer(w, container, b.Type, b.District);
                    }
                    placed++;
                    done = true;
                }
            }
        }

        /// <summary>
        /// Containers the name using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string ContainerName(ContainerKind kind)
        {
            switch (kind)
            {
                case ContainerKind.Fridge: return "Fridge";
                case ContainerKind.Wardrobe: return "Wardrobe";
                case ContainerKind.Drawer: return "Drawer";
                case ContainerKind.Shelf: return "Shelf";
                case ContainerKind.Crate: return "Crate";
                case ContainerKind.Locker: return "Locker";
                case ContainerKind.Trash: return "Trash Can";
                default: return "Counter";
            }
        }

        /// <summary>
        /// Walls the adjacency using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="p">The </param>
        /// <returns>The count</returns>
        private static int WallAdjacency(WorldState w, Building b, TilePoint p)
        {
            int count = 0;
            int[] dx = { 0, 1, 0, -1 }, dy = { -1, 0, 1, 0 };
            for (int d = 0; d < 4; d++)
            {
                Tile t = w.TileAt(p.X + dx[d], p.Y + dy[d]);
                if (t == null) continue;
                if (t.Kind == TileKind.Wall || t.Kind == TileKind.Window || t.Kind == TileKind.Door || (t.BuildingId == b.Id && t.Kind == TileKind.Furniture)) count++;
                if (t.BuildingId != b.Id) count++;
            }
            return count;
        }

        /// <summary>
        /// Woulds the leave interior connected using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="blockX">The block</param>
        /// <param name="blockY">The block</param>
        /// <param name="entryX">The entry</param>
        /// <param name="entryY">The entry</param>
        /// <param name="reserved">The reserved</param>
        /// <returns>The new accessible</returns>
        private static bool WouldLeaveInteriorConnected(WorldState w, Building b, int blockX, int blockY, int entryX, int entryY, HashSet<int> reserved)
        {
            int width = b.W, height = b.H, size = width * height;
            bool[] blocked = new bool[size];
            for (int ly = 0; ly < height; ly++)
                for (int lx = 0; lx < width; lx++)
                {
                    Tile t = w.TileAt(b.X + lx, b.Y + ly);
                    bool solid = t == null || t.Kind == TileKind.Wall || t.Kind == TileKind.Window || t.Kind == TileKind.Door || t.Kind == TileKind.Furniture;
                    blocked[ly * width + lx] = solid;
                }
            int testLx = blockX - b.X, testLy = blockY - b.Y;
            if (testLx < 0 || testLy < 0 || testLx >= width || testLy >= height) return false;
            blocked[testLy * width + testLx] = true;
            int ex = entryX - b.X, ey = entryY - b.Y;
            if (ex < 0 || ey < 0 || ex >= width || ey >= height || blocked[ey * width + ex]) return false;
            bool[] reachable = new bool[size];
            Queue<int> q = new Queue<int>();
            int start = ey * width + ex; reachable[start] = true; q.Enqueue(start);
            int[] dx = { 0, 1, 0, -1 }, dy = { -1, 0, 1, 0 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue(); int cx = cur % width, cy = cur / width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int ni = ny * width + nx;
                    if (blocked[ni] || reachable[ni]) continue;
                    Tile nt = w.TileAt(b.X + nx, b.Y + ny);
                    if (nt == null || nt.Kind != TileKind.Floor) continue;
                    reachable[ni] = true; q.Enqueue(ni);
                }
            }
            // All reserved interior cells must stay reachable.
            foreach (int idx in reserved)
            {
                int lx = idx % ProjectZConstants.WorldSize - b.X, ly = idx / ProjectZConstants.WorldSize - b.Y;
                if (lx < 0 || ly < 0 || lx >= width || ly >= height) continue;
                int local = ly * width + lx;
                if (!reachable[local]) return false;
            }
            // Every existing container must have at least one reachable adjacent cell.
            for (int i = 0; i < w.Containers.Count; i++)
            {
                WorldContainer c = w.Containers[i];
                if (c.BuildingId != b.Id) continue;
                int lx = c.TileX - b.X, ly = c.TileY - b.Y;
                bool accessible = false;
                for (int d = 0; d < 4; d++)
                {
                    int nx = lx + dx[d], ny = ly + dy[d];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    if (reachable[ny * width + nx]) { accessible = true; break; }
                }
                if (!accessible) return false;
            }
            // The new prop itself must be usable from an adjacent reachable cell.
            int pLocalX = blockX - b.X, pLocalY = blockY - b.Y;
            bool newAccessible = false;
            for (int d = 0; d < 4; d++)
            {
                int nx = pLocalX + dx[d], ny = pLocalY + dy[d];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                if (reachable[ny * width + nx]) { newAccessible = true; break; }
            }
            return newAccessible;
        }

        /// <summary>
        /// Decorates the lot using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="district">The district</param>
        /// <param name="blockX">The block</param>
        /// <param name="blockY">The block</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        private static void DecorateLot(WorldState w, District district, int blockX, int blockY, int bx, int by)
        {
            float treeChance = district == District.Forest ? 0.42f : district == District.Rural ? 0.13f : district == District.Residential || district == District.Abandoned ? 0.045f : district == District.Farm ? 0.025f : district == District.Hospital ? 0.0f : 0.01f;
            for (int ly = 4; ly < ProjectZConstants.BlockSize; ly++)
            {
                for (int lx = 4; lx < ProjectZConstants.BlockSize; lx++)
                {
                    int tx = blockX + lx, ty = blockY + ly;
                    Tile tile = w.TileAt(tx, ty);
                    if (tile == null) continue;
                    if (tile.Kind == TileKind.Grass && district == District.Farm && ((lx + ly) % 3 == 0) && tile.BuildingId < 0 && !NearBuildingDoor(w, tx, ty, 3))
                    {
                        tile.Kind = TileKind.Farmland;
                        continue;
                    }
                    if (tile.Kind != TileKind.Grass || tile.BuildingId >= 0) continue;
                    if (NearBuildingDoor(w, tx, ty, 4)) continue;
                    if (w.Rng.Chance(treeChance)) tile.Kind = TileKind.Tree;
                }
            }
        }

        /// <summary>
        /// Nears the building door using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private static bool NearBuildingDoor(WorldState w, int tx, int ty, int radius)
        {
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                Building b = w.Buildings[i];
                if (Math.Abs(b.DoorX - tx) <= radius && Math.Abs(b.DoorY - ty) <= radius) return true;
            }
            return false;
        }

        /// <summary>
        /// Generates the start character using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="playerName">The player name</param>
        /// <param name="profession">The profession</param>
        /// <param name="traits">The traits</param>
        private static void GenerateStartCharacter(WorldState w, string playerName, ProfessionType profession, List<TraitType> traits)
        {
            int blockX = StartBlock.X * ProjectZConstants.BlockSize, blockY = StartBlock.Y * ProjectZConstants.BlockSize;
            Building start = null;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                Building b = w.Buildings[i];
                if (b.X >= blockX && b.X < blockX + ProjectZConstants.BlockSize && b.Y >= blockY && b.Y < blockY + ProjectZConstants.BlockSize) { start = b; break; }
            }
            if (start == null) start = w.Buildings.Count > 0 ? w.Buildings[0] : null;
            List<TraitType> chosenTraits = traits != null ? new List<TraitType>(traits) : new List<TraitType>();
            string chosenName = string.IsNullOrWhiteSpace(playerName) ? "Alex" : playerName.Trim();
            CharacterState p = CharacterFactory.Create(chosenName, profession, chosenTraits, true);
            if (start != null)
            {
                int ix = start.DoorX, iy = start.DoorY - 1;
                Tile inside = w.TileAt(ix, iy);
                if (inside == null || inside.Kind != TileKind.Floor) { TilePoint spot = GridNavigation.FindNearestWalkable(w, ix, iy, 5, true); ix = spot.X; iy = spot.Y; }
                p.X = (ix + 0.5f) * ProjectZConstants.TileSize; p.Y = (iy + 0.5f) * ProjectZConstants.TileSize; p.FacingX = 0f; p.FacingY = -1f;
                start.Discovered = true; start.Visited = true;
            }
            else
            {
                p.X = (blockX + 8 * ProjectZConstants.TileSize); p.Y = (blockY + 8 * ProjectZConstants.TileSize);
            }
            w.Player = p;
        }

        /// <summary>
        /// Ensures the starter house using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void EnsureStarterHouse(WorldState w)
        {
            Building start = null;
            for (int i = 0; i < w.Buildings.Count; i++) if (w.Buildings[i].Visited) { start = w.Buildings[i]; break; }
            if (start == null) return;
            WorldContainer target = null;
            for (int i = 0; i < w.Containers.Count; i++) if (w.Containers[i].BuildingId == start.Id) { target = w.Containers[i]; break; }
            if (target != null)
            {
                InventorySystem.AddItems(target.Items, "water_bottle", 1);
                InventorySystem.AddItems(target.Items, "canned_soup", 1);
                InventorySystem.AddItems(target.Items, "baseball_bat", 1, 0.78f);
                InventorySystem.AddItems(target.Items, "bandage", 1);
                target.Searched = false;
            }
            else
            {
                void Drop(string id, int qty)
                {
                    ItemStack stack = InventorySystem.MakeStack(id, qty);
                    if (stack != null) w.GroundItems.Add(new GroundItem { Id = w.NextId(), X = w.Player.X + w.Rng.Range(-18f, 18f), Y = w.Player.Y + w.Rng.Range(-12f, 12f), Stack = stack });
                }
                Drop("water_bottle", 1); Drop("canned_soup", 1); Drop("baseball_bat", 1);
            }
            // A readable map and a little starting context make the first session legible.
            if (!InventorySystem.HasItem(w.Player, "city_map")) InventorySystem.AddToCharacter(w.Player, "city_map", 1);
        }

        /// <summary>
        /// Places the survivors using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void PlaceSurvivors(WorldState w)
        {
            // A friendly doctor in the next residential block gives the player an early social option.
            Building anchor = FindBuildingInBlock(w, 2 * ProjectZConstants.BlockSize, 1 * ProjectZConstants.BlockSize);
            if (anchor != null)
            {
                TilePoint spot = FindInteriorOrNearSpot(w, anchor);
                SurvivorSystem.CreateSurvivor(w, "Maya", 34, ProfessionType.Doctor, SurvivorPersonality.Kind, spot.X, spot.Y, 0, false);
            }
            for (int i = 0; i < 5; i++)
            {
                Building b = w.Buildings[w.Rng.NextInt(0, w.Buildings.Count)];
                TilePoint spot = FindInteriorOrNearSpot(w, b);
                ProfessionType prof = ProfessionDatabase.SelectableProfessions[1 + w.Rng.NextInt(0, ProfessionDatabase.SelectableProfessions.Length - 1)];
                SurvivorPersonality personality = (SurvivorPersonality)w.Rng.NextInt(0, 8);
                SurvivorSystem.CreateSurvivor(w, SurvivorSystem.RandomName(w), 19 + w.Rng.NextInt(0, 40), prof, personality, spot.X, spot.Y, 0, false);
            }
        }

        /// <summary>
        /// Finds the building in block using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="blockX">The block</param>
        /// <param name="blockY">The block</param>
        /// <returns>The building</returns>
        private static Building FindBuildingInBlock(WorldState w, int blockX, int blockY)
        {
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                Building b = w.Buildings[i];
                if (b.X >= blockX && b.X < blockX + ProjectZConstants.BlockSize && b.Y >= blockY && b.Y < blockY + ProjectZConstants.BlockSize) return b;
            }
            return null;
        }

        /// <summary>
        /// Finds the interior or near spot using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <returns>The tile point</returns>
        private static TilePoint FindInteriorOrNearSpot(WorldState w, Building b)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                int lx = w.Rng.NextInt(1, b.W - 1), ly = w.Rng.NextInt(1, b.H - 1);
                Tile t = w.TileAt(b.X + lx, b.Y + ly);
                if (t != null && t.Kind == TileKind.Floor) return new TilePoint(b.X + lx, b.Y + ly);
            }
            return GridNavigation.FindNearestWalkable(w, b.DoorX, b.DoorY + 1, 5, true);
        }

        /// <summary>
        /// Places the vehicles using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void PlaceVehicles(WorldState w)
        {
            for (int by = 0; by < ProjectZConstants.BlocksPerSide; by++)
            {
                for (int bx = 0; bx < ProjectZConstants.BlocksPerSide; bx++)
                {
                    District d = Layout[bx, by];
                    if (d == District.Forest || d == District.Farm || d == District.Rural) continue;
                    int blockX = bx * ProjectZConstants.BlockSize, blockY = by * ProjectZConstants.BlockSize;
                    if (w.Rng.Chance(0.42f))
                    {
                        float tx = blockX + 1.0f, ty = blockY + 6f + w.Rng.NextFloat() * 5f;
                        if (!GridNavigation.IsVehicleBlockingTile(w, (int)Math.Floor(tx), (int)Math.Floor(ty)))
                        {
                            VehicleType type = PickVehicleType(d, w.Rng);
                            Vehicle v = VehicleSystem.SpawnVehicle(w, type, tx, ty, (float)(Math.PI * 0.5), null);
                            if (d == District.Hospital && type == VehicleType.Ambulance) v.HasKeys = true;
                            LootSystem.FillVehicleCargo(w, v, 0.6f);
                        }
                    }
                    if (w.Rng.Chance(0.24f))
                    {
                        float tx = blockX + 8f + w.Rng.NextFloat() * 4f, ty = blockY + 1.0f;
                        if (!GridNavigation.IsVehicleBlockingTile(w, (int)Math.Floor(tx), (int)Math.Floor(ty)))
                        {
                            VehicleType type = PickVehicleType(d, w.Rng);
                            Vehicle v = VehicleSystem.SpawnVehicle(w, type, tx, ty, 0f, null);
                            LootSystem.FillVehicleCargo(w, v, 0.5f);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Picks the vehicle type using the specified district
        /// </summary>
        /// <param name="district">The district</param>
        /// <param name="rng">The rng</param>
        /// <returns>The vehicle type</returns>
        private static VehicleType PickVehicleType(District district, Rng rng)
        {
            double r = rng.NextDouble();
            if (district == District.Police && r < 0.65) return VehicleType.PoliceCar;
            if (district == District.Hospital && r < 0.65) return VehicleType.Ambulance;
            if ((district == District.Industrial || district == District.Warehouse) && r < 0.45) return r < 0.25 ? VehicleType.Truck : VehicleType.Van;
            if (district == District.GasStation && r < 0.4) return VehicleType.Pickup;
            if (r < 0.36) return VehicleType.Car;
            if (r < 0.52) return VehicleType.Van;
            if (r < 0.69) return VehicleType.Pickup;
            if (r < 0.78) return VehicleType.Ambulance;
            if (r < 0.88) return VehicleType.PoliceCar;
            return VehicleType.Truck;
        }

        /// <summary>
        /// Places the zombies using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void PlaceZombies(WorldState w)
        {
            float ts = ProjectZConstants.TileSize;
            float startX = w.Player.X, startY = w.Player.Y;
            float pop = Math.Max(0f, w.Rules.ZombiePopulationMultiplier);
            for (int by = 0; by < ProjectZConstants.BlocksPerSide; by++)
            {
                for (int bx = 0; bx < ProjectZConstants.BlocksPerSide; bx++)
                {
                    District d = Layout[bx, by];
                    int count = BaseZombieCount(d);
                    count = (int)Math.Round(count * pop * (0.82f + w.Rng.NextFloat() * 0.36f));
                    int blockX = bx * ProjectZConstants.BlockSize, blockY = by * ProjectZConstants.BlockSize;
                    for (int i = 0; i < count; i++)
                    {
                        for (int attempt = 0; attempt < 16; attempt++)
                        {
                            int tx = blockX + w.Rng.NextInt(0, ProjectZConstants.BlockSize), ty = blockY + w.Rng.NextInt(0, ProjectZConstants.BlockSize);
                            if (!GridNavigation.IsPassableForZombie(w, tx, ty, false)) continue;
                            float sx = (tx + 0.5f) * ts + w.Rng.Range(-10f, 10f), sy = (ty + 0.5f) * ts + w.Rng.Range(-10f, 10f);
                            if (GridNavigation.DistanceTiles(sx, sy, startX, startY) < 8.5f * ts) continue;
                            if (!GridNavigation.IsPassableForZombie(w, tx, ty, false)) continue;
                            Tile tile = w.TileAt(tx, ty);
                            int homeBuilding = tile != null && tile.BuildingId >= 0 ? tile.BuildingId : -1;
                            ZombieType type = PickZombieType(d, w.Rng);
                            Zombie z = ZombieSystem.CreateZombie(w, type, sx, sy, homeBuilding);
                            z.State = z.IsCrawling ? ZombieState.Idle : (w.Rng.Chance(0.18f) && homeBuilding >= 0 ? ZombieState.Patrol : ZombieState.Idle);
                            w.Zombies.Add(z);
                            break;
                        }
                    }
                }
            }
            // A couple of infected in the starting neighbourhood, far enough away to give the player a first choice.
            for (int i = 0; i < 2; i++)
            {
                int tx = StartBlock.X * ProjectZConstants.BlockSize + (i == 0 ? 11 : 3), ty = StartBlock.Y * ProjectZConstants.BlockSize + (i == 0 ? 9 : 13);
                TilePoint spot = GridNavigation.FindNearestWalkable(w, tx, ty, 6, false);
                if (GridNavigation.DistanceTiles((spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, startX, startY) < 6f * ts) continue;
                Zombie z = ZombieSystem.CreateZombie(w, i == 0 ? ZombieType.Standard : ZombieType.Deteriorated, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts);
                z.State = ZombieState.Wander; z.LastKnownX = startX + (i == 0 ? 4f : -4f) * ts; z.LastKnownY = startY + 5f * ts;
                w.Zombies.Add(z);
            }
        }

        /// <summary>
        /// Bases the zombie count using the specified district
        /// </summary>
        /// <param name="district">The district</param>
        /// <returns>The int</returns>
        private static int BaseZombieCount(District district)
        {
            switch (district)
            {
                case District.Forest: return 1;
                case District.Farm: return 2;
                case District.Rural: return 2;
                case District.Residential: return 2;
                case District.Abandoned: return 3;
                case District.Commercial: return 3;
                case District.Industrial: return 3;
                case District.Police: return 3;
                case District.GasStation: return 4;
                case District.Supermarket: return 4;
                case District.Warehouse: return 4;
                case District.School: return 4;
                case District.Downtown: return 5;
                case District.Hospital: return 5;
                default: return 6;
            }
        }

        /// <summary>
        /// Picks the zombie type using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="rng">The rng</param>
        /// <returns>The zombie type</returns>
        private static ZombieType PickZombieType(District d, Rng rng)
        {
            double r = rng.NextDouble();
            if (d == District.Military || d == District.Industrial)
            {
                if (r < 0.08) return ZombieType.Brute;
                if (r < 0.22) return ZombieType.Runner;
                if (r < 0.32) return ZombieType.Crawler;
                if (r < 0.38) return ZombieType.RecentlyInfected;
                if (r < 0.52) return ZombieType.Deteriorated;
                return ZombieType.Standard;
            }
            if (d == District.Hospital)
            {
                if (r < 0.04) return ZombieType.Brute;
                if (r < 0.16) return ZombieType.Runner;
                if (r < 0.26) return ZombieType.Crawler;
                if (r < 0.42) return ZombieType.RecentlyInfected;
                if (r < 0.52) return ZombieType.Deteriorated;
                return ZombieType.Standard;
            }
            if (d == District.Downtown || d == District.Commercial)
            {
                if (r < 0.03) return ZombieType.Brute;
                if (r < 0.19) return ZombieType.Runner;
                if (r < 0.26) return ZombieType.Crawler;
                if (r < 0.34) return ZombieType.RecentlyInfected;
                if (r < 0.46) return ZombieType.Deteriorated;
                return ZombieType.Standard;
            }
            if (d == District.Abandoned)
            {
                if (r < 0.02) return ZombieType.Brute;
                if (r < 0.10) return ZombieType.Runner;
                if (r < 0.28) return ZombieType.Crawler;
                if (r < 0.34) return ZombieType.RecentlyInfected;
                if (r < 0.60) return ZombieType.Deteriorated;
                return ZombieType.Standard;
            }
            if (r < 0.02) return ZombieType.Brute;
            if (r < 0.11) return ZombieType.Runner;
            if (r < 0.18) return ZombieType.Crawler;
            if (r < 0.24) return ZombieType.RecentlyInfected;
            if (r < 0.36) return ZombieType.Deteriorated;
            return ZombieType.Standard;
        }

        /// <summary>
        /// Marks the initial chunks using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void MarkInitialChunks(WorldState w)
        {
            int cx = w.Player.TileX / ProjectZConstants.ChunkSize, cy = w.Player.TileY / ProjectZConstants.ChunkSize;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = cx + ox, y = cy + oy;
                    if (x >= 0 && y >= 0 && x < ProjectZConstants.BlocksPerSide && y < ProjectZConstants.BlocksPerSide) w.ChunkExplored[y * ProjectZConstants.BlocksPerSide + x] = true;
                }
            // Buildings close to the starting point are visible on the map from day one.
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                Building b = w.Buildings[i];
                if (!b.Discovered && GridNavigation.DistanceTiles((b.X + b.W * 0.5f) * ProjectZConstants.TileSize, (b.Y + b.H * 0.5f) * ProjectZConstants.TileSize, w.Player.X, w.Player.Y) <= 10f * ProjectZConstants.TileSize)
                    b.Discovered = true;
            }
        }
    }
}
