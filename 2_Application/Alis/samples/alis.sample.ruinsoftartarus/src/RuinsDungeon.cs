// --------------------------------------------------------------------------
//  File:RuinsDungeon.cs
//  Alis: Ruins of Tartarus - dungeon catalog, layouts and map generation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Extension.Math.ProceduralDungeon;
using Alis.Extension.Math.ProceduralDungeon.Interfaces;
using Alis.Extension.Math.ProceduralDungeon.Models;
using Alis.Extension.Math.ProceduralDungeon.Services;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>Small deterministic LCG used by dungeon generation.</summary>
    internal struct RuinsRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private uint _state;

        /// <summary>Initializes the generator.</summary>
        /// <param name="seed">Seed value.</param>
        public RuinsRandom(uint seed)
        {
            _state = seed == 0u ? 0x7A272025u : seed;
        }

        /// <summary>Returns the next 32-bit value.</summary>
        /// <returns>Random value.</returns>
        public uint Next()
        {
            _state = _state * 1664525u + 1013904223u;
            return _state;
        }

        /// <summary>Returns a value in the half-open range.</summary>
        /// <param name="minInclusive">Inclusive lower bound.</param>
        /// <param name="maxExclusive">Exclusive upper bound.</param>
        /// <returns>Random integer.</returns>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            return minInclusive + (int) ((Next() >> 16) % (uint) (maxExclusive - minInclusive));
        }
    }

    /// <summary>Catalog of the five playable dungeons.</summary>
    public static class RuinsDungeonCatalog
    {
        /// <summary>
        /// The seed
        /// </summary>
        private static readonly RuinsDungeonDef[] Dungeons =
        {
            new RuinsDungeonDef
            {
                Number = 1,
                Name = "SUNKEN COURTYARD",
                Subtitle = "Moss swallows the forgotten stones.",
                IntroText = "DUNGEON 1 - SUNKEN COURTYARD",
                FloorResource = "Sprites/Board/Floor/Floor-001.bmp",
                WallResource = "Sprites/Board/Wall/Wall-005.bmp",
                FloorTint = new Color(146, 190, 154, 255),
                WallTint = new Color(224, 255, 238, 255),
                Accent = new Color(120, 236, 190, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Anchor-002.bmp", "Sprites/Decoration/Barrel-001.bmp", "Sprites/Decoration/Coconut-003.bmp", "Sprites/Decoration/Conch-001.bmp",
                    "Sprites/Decoration/Cup-003.bmp", "Sprites/Decoration/Plate-002.bmp", "Sprites/Decoration/Rock-001.bmp", "Sprites/Decoration/Rock-002.bmp",
                    "Sprites/Decoration/Rock-006.bmp", "Sprites/Decoration/Rock-008.bmp", "Sprites/Decoration/Rock-014.bmp", "Sprites/Decoration/Rock-019.bmp",
                    "Sprites/Decoration/Seaweed-001.bmp", "Sprites/Decoration/Seaweed-004.bmp", "Sprites/Decoration/Seaweed-007.bmp", "Sprites/Decoration/Seaweed-010.bmp",
                    "Sprites/Decoration/Seaweed-017.bmp", "Sprites/Decoration/Seaweed-023.bmp"
                },
                EnemyPool = new[] { RuinsEnemyKind.Mushroom, RuinsEnemyKind.Bat },
                Rounds = 2,
                Seed = 0x51A7C0DEu
            },
            new RuinsDungeonDef
            {
                Number = 2,
                Name = "ROOTED HALLS",
                Subtitle = "The roots remember every intruder.",
                IntroText = "DUNGEON 2 - ROOTED HALLS",
                FloorResource = "Sprites/Board/Floor/Floor-004.bmp",
                WallResource = "Sprites/Board/Wall/Wall-001.bmp",
                FloorTint = new Color(162, 166, 128, 255),
                WallTint = new Color(190, 214, 196, 255),
                Accent = new Color(178, 226, 118, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Barrel-002.bmp", "Sprites/Decoration/Barrel-003.bmp", "Sprites/Decoration/Coconut-001.bmp", "Sprites/Decoration/Coconut-005.bmp",
                    "Sprites/Decoration/Plate-004.bmp", "Sprites/Decoration/Potatos-001.bmp", "Sprites/Decoration/Rock-007.bmp", "Sprites/Decoration/Rock-009.bmp",
                    "Sprites/Decoration/Rock-013.bmp", "Sprites/Decoration/Rock-018.bmp", "Sprites/Decoration/Seaweed-005.bmp", "Sprites/Decoration/Seaweed-011.bmp",
                    "Sprites/Decoration/Seaweed-012.bmp", "Sprites/Decoration/Seaweed-016.bmp", "Sprites/Decoration/Seaweed-018.bmp", "Sprites/Decoration/Seaweed-024.bmp",
                    "Sprites/Decoration/Skull-001.bmp", "Sprites/Decoration/Tools-002.bmp", "Sprites/Decoration/Vase-001.bmp"
                },
                EnemyPool = new[] { RuinsEnemyKind.Mushroom, RuinsEnemyKind.Bat, RuinsEnemyKind.Slime },
                Rounds = 2,
                Seed = 0xBADC0FFEu
            },
            new RuinsDungeonDef
            {
                Number = 3,
                Name = "FLOODED VAULT",
                Subtitle = "Cold water hides watching eyes.",
                IntroText = "DUNGEON 3 - FLOODED VAULT",
                FloorResource = "Sprites/Board/Floor/Floor-005.bmp",
                WallResource = "Sprites/Board/Wall/Wall-003.bmp",
                FloorTint = new Color(164, 206, 238, 255),
                WallTint = new Color(196, 226, 255, 255),
                Accent = new Color(106, 202, 255, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Anchor-001.bmp", "Sprites/Decoration/Barrel-005.bmp", "Sprites/Decoration/Bottle-001.bmp", "Sprites/Decoration/Bottle-003.bmp",
                    "Sprites/Decoration/Bottle-004.bmp", "Sprites/Decoration/Conch-001.bmp", "Sprites/Decoration/Cup-001.bmp", "Sprites/Decoration/Cup-002.bmp",
                    "Sprites/Decoration/Pearl-001.bmp", "Sprites/Decoration/Plate-001.bmp", "Sprites/Decoration/Plate-006.bmp", "Sprites/Decoration/Rock-011.bmp",
                    "Sprites/Decoration/Rock-016.bmp", "Sprites/Decoration/Seaweed-002.bmp", "Sprites/Decoration/Seaweed-006.bmp", "Sprites/Decoration/Seaweed-013.bmp",
                    "Sprites/Decoration/Seaweed-019.bmp", "Sprites/Decoration/Seaweed-025.bmp"
                },
                EnemyPool = new[] { RuinsEnemyKind.Bat, RuinsEnemyKind.Eye, RuinsEnemyKind.Slime },
                Rounds = 2,
                Seed = 0x0F100DEDu
            },
            new RuinsDungeonDef
            {
                Number = 4,
                Name = "CATACOMBS OF ASH",
                Subtitle = "Every urn holds a name. Every name is angry.",
                IntroText = "DUNGEON 4 - CATACOMBS OF ASH",
                FloorResource = "Sprites/Board/Floor/Floor-003.bmp",
                WallResource = "Sprites/Board/Wall/Wall-004.bmp",
                FloorTint = new Color(224, 176, 152, 255),
                WallTint = new Color(255, 220, 196, 255),
                Accent = new Color(255, 150, 88, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Barrel-004.bmp", "Sprites/Decoration/Coconut-004.bmp", "Sprites/Decoration/Cup-005.bmp", "Sprites/Decoration/Flag-001.bmp",
                    "Sprites/Decoration/Plate-005.bmp", "Sprites/Decoration/Poster-001.bmp", "Sprites/Decoration/Poster-002.bmp", "Sprites/Decoration/Rock-012.bmp",
                    "Sprites/Decoration/Rock-017.bmp", "Sprites/Decoration/Seaweed-003.bmp", "Sprites/Decoration/Seaweed-009.bmp", "Sprites/Decoration/Seaweed-015.bmp",
                    "Sprites/Decoration/Seaweed-022.bmp", "Sprites/Decoration/Skull-002.bmp", "Sprites/Decoration/Skull-003.bmp", "Sprites/Decoration/Tap-001.bmp",
                    "Sprites/Decoration/Tap-002.bmp", "Sprites/Decoration/Vase-002.bmp"
                },
                EnemyPool = new[] { RuinsEnemyKind.Mushroom, RuinsEnemyKind.Eye, RuinsEnemyKind.Slime, RuinsEnemyKind.Bat },
                Rounds = 2,
                Seed = 0xCA7AC0DEu
            },
            new RuinsDungeonDef
            {
                Number = 5,
                Name = "THRONE OF TARTARUS",
                Subtitle = "The Ruin Warden waits at the bottom.",
                IntroText = "DUNGEON 5 - THRONE OF TARTARUS",
                FloorResource = "Sprites/Board/Floor/Floor-002.bmp",
                WallResource = "Sprites/Board/Wall/Wall-002.bmp",
                FloorTint = new Color(172, 136, 214, 255),
                WallTint = new Color(204, 132, 154, 255),
                Accent = new Color(255, 92, 150, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Bottle-002.bmp", "Sprites/Decoration/Cauldron-001.bmp", "Sprites/Decoration/Coconut-002.bmp", "Sprites/Decoration/Cup-004.bmp",
                    "Sprites/Decoration/Flag-002.bmp", "Sprites/Decoration/Plate-003.bmp", "Sprites/Decoration/Rock-003.bmp", "Sprites/Decoration/Rock-010.bmp",
                    "Sprites/Decoration/Rock-015.bmp", "Sprites/Decoration/Rock-020.bmp", "Sprites/Decoration/Seaweed-008.bmp", "Sprites/Decoration/Seaweed-014.bmp",
                    "Sprites/Decoration/Seaweed-020.bmp", "Sprites/Decoration/Seaweed-021.bmp", "Sprites/Decoration/Skull-004.bmp", "Sprites/Decoration/Tools-001.bmp",
                    "Sprites/Decoration/Vase-003.bmp", "Sprites/Decoration/Window-001.bmp", "Sprites/Decoration/Window-002.bmp"
                },
                EnemyPool = new[]
                {
                    RuinsEnemyKind.Mushroom, RuinsEnemyKind.Bat, RuinsEnemyKind.Eye, RuinsEnemyKind.Slime,
                    RuinsEnemyKind.Boss
                },
                Rounds = 3,
                Seed = 0xDEADBEEFu
            }
        };

        /// <summary>Gets all dungeons.</summary>
        public static IReadOnlyList<RuinsDungeonDef> All => Dungeons;

        /// <summary>Gets the number of dungeons.</summary>
        public static int Count => Dungeons.Length;

        /// <summary>Gets a dungeon definition by zero-based index.</summary>
        /// <param name="index">Dungeon index.</param>
        /// <returns>Dungeon definition.</returns>
        public static RuinsDungeonDef Get(int index)
        {
            return Dungeons[Math.Max(0, Math.Min(Dungeons.Length - 1, index))];
        }
    }

    /// <summary>Generated dungeon grid, rooms, obstacles, decor and breakables.</summary>
    public sealed class RuinsDungeonMap
    {
        /// <summary>Gets or sets the dungeon definition.</summary>
        public RuinsDungeonDef Definition { get; set; }

        /// <summary>Gets or sets walls in grid cells (true = solid).</summary>
        public bool[,] Walls { get; set; }

        /// <summary>Gets or sets grid width.</summary>
        public int GridWidth { get; set; }

        /// <summary>Gets or sets grid height.</summary>
        public int GridHeight { get; set; }

        /// <summary>Gets or sets tile size in pixels.</summary>
        public float TileSize { get; set; }

        /// <summary>Gets or sets board left offset.</summary>
        public float BoardX { get; set; }

        /// <summary>Gets or sets board top offset.</summary>
        public float BoardY { get; set; }

        /// <summary>Gets or sets all rooms in generation order.</summary>
        public List<RuinsRoom> Rooms { get; set; } = new List<RuinsRoom>();

        /// <summary>Gets or sets the start room.</summary>
        public RuinsRoom StartRoom { get; set; }

        /// <summary>Gets or sets the exit portal room.</summary>
        public RuinsRoom ExitRoom { get; set; }

        /// <summary>Gets or sets rooms that trigger enemy rounds.</summary>
        public List<RuinsRoom> EncounterRooms { get; set; } = new List<RuinsRoom>();

        /// <summary>Gets or sets safe rooms after rounds (treasure/rest).</summary>
        public List<RuinsRoom> SafeRooms { get; set; } = new List<RuinsRoom>();

        /// <summary>Gets or sets static pillar obstacles.</summary>
        public List<RuinsObstacle> Obstacles { get; set; } = new List<RuinsObstacle>();

        /// <summary>Gets or sets decorative sprites.</summary>
        public List<RuinsDecor> Decorations { get; set; } = new List<RuinsDecor>();

        /// <summary>Gets or sets destructible barrels and vases.</summary>
        public List<RuinsBreakable> Breakables { get; set; } = new List<RuinsBreakable>();

        /// <summary>Gets or sets the raw data produced by the ALIS procedural dungeon extension.</summary>
        public DungeonData ExtensionData { get; set; }

        /// <summary>Gets or sets the extension board square types before wall simplification.</summary>
        public BoardSquareType[,] BoardTypes { get; set; }

        /// <summary>Gets the exit portal world X.</summary>
        public float ExitWorldX => ExitRoom != null ? ExitRoom.CenterWorldX : BoardX;

        /// <summary>Gets the exit portal world Y.</summary>
        public float ExitWorldY => ExitRoom != null ? ExitRoom.CenterWorldY : BoardY;

        /// <summary>Gets the player start world X.</summary>
        public float StartWorldX => StartRoom != null ? StartRoom.CenterWorldX : BoardX + TileSize;

        /// <summary>Gets the player start world Y.</summary>
        public float StartWorldY => StartRoom != null ? StartRoom.CenterWorldY : BoardY + TileSize;

        /// <summary>Returns true when a grid cell is a wall or out of bounds.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>True when solid.</returns>
        public bool IsWall(int x, int y)
        {
            return x < 0 || y < 0 || x >= GridWidth || y >= GridHeight || Walls[x, y];
        }

        /// <summary>Returns true when a world point is on a floor tile.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>True when floor.</returns>
        public bool IsFloorWorld(float worldX, float worldY)
        {
            int cellX = (int) Math.Floor((worldX - BoardX) / TileSize);
            int cellY = (int) Math.Floor((worldY - BoardY) / TileSize);
            return !IsWall(cellX, cellY);
        }

        /// <summary>Finds the room containing a world point, or null.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Room or null.</returns>
        public RuinsRoom FindRoom(float worldX, float worldY)
        {
            for (int i = 0; i < Rooms.Count; i++)
            {
                if (Rooms[i].Contains(worldX, worldY))
                {
                    return Rooms[i];
                }
            }

            return null;
        }
    }

    /// <summary>Deterministic xorshift random source consumed by the ALIS dungeon extension.</summary>
    internal sealed class RuinsDungeonRandom : IRandomNumberGenerator
    {
        /// <summary>
        /// The state
        /// </summary>
        private uint _state;

        /// <summary>Initializes the deterministic generator.</summary>
        /// <param name="seed">Non-zero seed value.</param>
        public RuinsDungeonRandom(uint seed)
        {
            _state = seed == 0u ? 0x9E3779B9u : seed;
        }

        /// <summary>Returns the next 32-bit xorshift value.</summary>
        /// <returns>Random value.</returns>
        private uint NextRaw()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Returns a value in the half-open range.</summary>
        /// <param name="minValue">Inclusive lower bound.</param>
        /// <param name="maxValue">Exclusive upper bound.</param>
        /// <returns>Random integer.</returns>
        public int Next(int minValue, int maxValue)
        {
            if (maxValue <= minValue)
            {
                return minValue;
            }

            return minValue + (int) (NextRaw() % (uint) (maxValue - minValue));
        }

        /// <summary>Returns a value in [0, maxValue).</summary>
        /// <param name="maxValue">Exclusive upper bound.</param>
        /// <returns>Random integer.</returns>
        public int Next(int maxValue)
        {
            return maxValue <= 0 ? 0 : Next(0, maxValue);
        }

        /// <summary>Returns a random byte.</summary>
        /// <returns>Random byte.</returns>
        public byte NextByte()
        {
            return (byte) (NextRaw() & 0xFFu);
        }
    }

    /// <summary>
    ///     Generates dungeon maps by configuring the ALIS procedural dungeon extension with
    ///     deterministic seeds and adapting its rooms, corridors and board into the sample grid.
    /// </summary>
    public static class RuinsDungeonGenerator
    {
        /// <summary>
        /// The room count
        /// </summary>
        private const int RoomCount = 5;
        /// <summary>
        /// The max attempts
        /// </summary>
        private const int MaxAttempts = 2048;

        /// <summary>Generates the complete map for a dungeon using the ALIS dungeon extension.</summary>
        /// <param name="def">Dungeon definition.</param>
        /// <param name="gridWidth">Grid width in cells.</param>
        /// <param name="gridHeight">Grid height in cells.</param>
        /// <param name="tileSize">Tile size in pixels.</param>
        /// <param name="boardX">Board left offset.</param>
        /// <param name="boardY">Board top offset.</param>
        /// <returns>Generated map.</returns>
        public static RuinsDungeonMap Generate(RuinsDungeonDef def, int gridWidth, int gridHeight, float tileSize,
            float boardX, float boardY)
        {
            if (def == null)
            {
                throw new ArgumentNullException(nameof(def));
            }

            DungeonConfiguration configuration = CreateConfiguration(def, gridWidth, gridHeight);
            DungeonData lastData = null;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                uint seed = def.Seed + (uint) attempt * 0x9E3779B1u;
                DungeonGenerator generator = new DungeonGenerator(
                    configuration,
                    new RoomFactory(),
                    new CorridorFactory(new RuinsDungeonRandom(seed)),
                    new BoardBuilder());
                DungeonData data;
                try
                {
                    data = generator.Generate();
                }
                catch (InvalidOperationException)
                {
                    // The extension validates room positions; reject out-of-bounds layouts and retry.
                    continue;
                }

                lastData = data;
                RuinsDungeonMap candidate = TryBuildMap(def, data, gridWidth, gridHeight, tileSize, boardX, boardY);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            if (lastData == null)
            {
                throw new InvalidOperationException("The dungeon extension could not produce a valid layout.");
            }

            return BuildFallbackMap(def, lastData, gridWidth, gridHeight, tileSize, boardX, boardY);
        }

        /// <summary>
        /// Creates the configuration using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <returns>The dungeon configuration</returns>
        private static DungeonConfiguration CreateConfiguration(RuinsDungeonDef def, int gridWidth, int gridHeight)
        {
            int maxRoomWidth = Math.Max(2, gridWidth - 4);
            int maxRoomHeight = Math.Max(2, gridHeight - 4);
            int firstWidth = Math.Min(5, maxRoomWidth);
            int firstHeight = Math.Min(4, maxRoomHeight);
            int roomWidth = Math.Min(4, maxRoomWidth);
            int roomHeight = Math.Min(4, maxRoomHeight);
            int bossWidth = Math.Min(5, maxRoomWidth);
            int bossHeight = Math.Min(4, maxRoomHeight);
            int corridorWidth = 1;
            int corridorHeight = 1;

            switch (def.Number)
            {
                case 2:
                    roomWidth = Math.Min(3, maxRoomWidth);
                    roomHeight = Math.Min(3, maxRoomHeight);
                    corridorWidth = gridWidth >= 20 ? 2 : 1;
                    corridorHeight = gridHeight >= 12 ? 2 : 1;
                    break;
                case 3:
                    firstWidth = Math.Min(4, maxRoomWidth);
                    firstHeight = Math.Min(4, maxRoomHeight);
                    break;
                case 4:
                    firstHeight = Math.Min(3, maxRoomHeight);
                    roomWidth = Math.Min(3, maxRoomWidth);
                    roomHeight = Math.Min(3, maxRoomHeight);
                    break;
                case 5:
                    bossHeight = Math.Min(5, maxRoomHeight);
                    break;
            }

            return new DungeonConfiguration(gridWidth, gridHeight, RoomCount,
                firstWidth, firstHeight, roomWidth, roomHeight, bossWidth, bossHeight,
                corridorWidth, corridorHeight);
        }

        /// <summary>
        /// Tries the build map using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="data">The data</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <param name="tileSize">The tile size</param>
        /// <param name="boardX">The board</param>
        /// <param name="boardY">The board</param>
        /// <returns>The ruins dungeon map</returns>
        private static RuinsDungeonMap TryBuildMap(RuinsDungeonDef def, DungeonData data, int gridWidth,
            int gridHeight, float tileSize, float boardX, float boardY)
        {
            if (data == null || data.Rooms.Count != RoomCount)
            {
                return null;
            }

            bool[,] floor = BuildFloorMask(data, gridWidth, gridHeight);
            List<RuinsRoom> rooms = ConvertRooms(data, gridWidth, gridHeight, tileSize, boardX, boardY);
            if (rooms == null)
            {
                return null;
            }

            if (!data.Rooms[data.Rooms.Count - 1].IsBossRoom)
            {
                return null;
            }

            RuinsRoom start = rooms[0];
            if ((start.X < 1) || floor[start.X - 1, start.CenterY])
            {
                return null;
            }

            if (!IsConnectedFloor(floor, rooms, gridWidth, gridHeight))
            {
                return null;
            }

            return CreateMap(def, data, rooms, floor, gridWidth, gridHeight, tileSize, boardX, boardY);
        }

        /// <summary>
        /// Builds the fallback map using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="data">The data</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <param name="tileSize">The tile size</param>
        /// <param name="boardX">The board</param>
        /// <param name="boardY">The board</param>
        /// <returns>The ruins dungeon map</returns>
        private static RuinsDungeonMap BuildFallbackMap(RuinsDungeonDef def, DungeonData data, int gridWidth,
            int gridHeight, float tileSize, float boardX, float boardY)
        {
            bool[,] floor = BuildFloorMask(data, gridWidth, gridHeight);
            List<RuinsRoom> rooms = ConvertRooms(data, gridWidth, gridHeight, tileSize, boardX, boardY);
            if (rooms == null || rooms.Count < 2)
            {
                return CreateMap(def, data, new List<RuinsRoom>(), floor, gridWidth, gridHeight, tileSize, boardX, boardY);
            }

            return CreateMap(def, data, rooms, floor, gridWidth, gridHeight, tileSize, boardX, boardY);
        }

        /// <summary>
        /// Builds the floor mask using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <returns>The floor</returns>
        private static bool[,] BuildFloorMask(DungeonData data, int gridWidth, int gridHeight)
        {
            bool[,] floor = new bool[gridWidth, gridHeight];
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    BoardSquare square = data.Board[x, y];
                    bool inside = x > 0 && y > 0 && x < gridWidth - 1 && y < gridHeight - 1;
                    floor[x, y] = inside && square != null && square.Type != BoardSquareType.Empty;
                }
            }

            return floor;
        }

        /// <summary>
        /// Converts the rooms using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <param name="tileSize">The tile size</param>
        /// <param name="boardX">The board</param>
        /// <param name="boardY">The board</param>
        /// <returns>The rooms</returns>
        private static List<RuinsRoom> ConvertRooms(DungeonData data, int gridWidth, int gridHeight, float tileSize,
            float boardX, float boardY)
        {
            List<RuinsRoom> rooms = new List<RuinsRoom>();
            for (int i = 0; i < data.Rooms.Count; i++)
            {
                RoomData roomData = data.Rooms[i];
                if (roomData.XPos < 1 || roomData.YPos < 1 ||
                    roomData.XPos + roomData.Width > gridWidth - 1 ||
                    roomData.YPos + roomData.Height > gridHeight - 1 ||
                    roomData.Width < 3 || roomData.Height < 3)
                {
                    return null;
                }

                RuinsRoom room = new RuinsRoom
                {
                    X = roomData.XPos,
                    Y = roomData.YPos,
                    Width = roomData.Width,
                    Height = roomData.Height,
                    WorldX = boardX + roomData.XPos * tileSize,
                    WorldY = boardY + roomData.YPos * tileSize,
                    WorldWidth = roomData.Width * tileSize,
                    WorldHeight = roomData.Height * tileSize
                };
                for (int r = 0; r < rooms.Count; r++)
                {
                    RuinsRoom other = rooms[r];
                    bool overlaps = room.X < other.X + other.Width && other.X < room.X + room.Width &&
                                    room.Y < other.Y + other.Height && other.Y < room.Y + room.Height;
                    if (overlaps)
                    {
                        return null;
                    }
                }

                rooms.Add(room);
            }

            return rooms;
        }

        /// <summary>
        /// Ises the connected floor using the specified floor
        /// </summary>
        /// <param name="floor">The floor</param>
        /// <param name="rooms">The rooms</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <returns>The bool</returns>
        private static bool IsConnectedFloor(bool[,] floor, List<RuinsRoom> rooms, int gridWidth, int gridHeight)
        {
            if (rooms.Count == 0 || !floor[rooms[0].CenterX, rooms[0].CenterY])
            {
                return false;
            }

            int floorCount = 0;
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    if (floor[x, y])
                    {
                        floorCount++;
                    }
                }
            }

            if (floorCount < 40)
            {
                return false;
            }

            bool[,] visited = new bool[gridWidth, gridHeight];
            Queue<(int X, int Y)> queue = new Queue<(int X, int Y)>();
            queue.Enqueue((rooms[0].CenterX, rooms[0].CenterY));
            visited[rooms[0].CenterX, rooms[0].CenterY] = true;
            int visitedCount = 1;
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                (int x, int y) = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + dx[d];
                    int ny = y + dy[d];
                    if (nx < 0 || ny < 0 || nx >= gridWidth || ny >= gridHeight || visited[nx, ny] ||
                        !floor[nx, ny])
                    {
                        continue;
                    }

                    visited[nx, ny] = true;
                    visitedCount++;
                    queue.Enqueue((nx, ny));
                }
            }

            if (visitedCount != floorCount)
            {
                return false;
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                RuinsRoom room = rooms[i];
                if (!visited[room.CenterX, room.CenterY])
                {
                    return false;
                }

                for (int y = room.Y; y < room.Y + room.Height; y++)
                {
                    for (int x = room.X; x < room.X + room.Width; x++)
                    {
                        if (!floor[x, y])
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Creates the map using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="data">The data</param>
        /// <param name="rooms">The rooms</param>
        /// <param name="floor">The floor</param>
        /// <param name="gridWidth">The grid width</param>
        /// <param name="gridHeight">The grid height</param>
        /// <param name="tileSize">The tile size</param>
        /// <param name="boardX">The board</param>
        /// <param name="boardY">The board</param>
        /// <returns>The map</returns>
        private static RuinsDungeonMap CreateMap(RuinsDungeonDef def, DungeonData data, List<RuinsRoom> rooms,
            bool[,] floor, int gridWidth, int gridHeight, float tileSize, float boardX, float boardY)
        {
            RuinsDungeonMap map = new RuinsDungeonMap
            {
                Definition = def,
                ExtensionData = data,
                BoardTypes = new BoardSquareType[gridWidth, gridHeight],
                GridWidth = gridWidth,
                GridHeight = gridHeight,
                TileSize = tileSize,
                BoardX = boardX,
                BoardY = boardY,
                Walls = new bool[gridWidth, gridHeight]
            };

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    map.Walls[x, y] = !floor[x, y];
                    map.BoardTypes[x, y] = data != null && data.Board[x, y] != null
                        ? data.Board[x, y].Type
                        : BoardSquareType.Empty;
                }
            }

            map.Rooms = rooms;
            if (rooms.Count > 0)
            {
                map.StartRoom = rooms[0];
                map.ExitRoom = rooms[rooms.Count - 1];
                int rounds = Math.Max(1, Math.Min(def.Rounds, rooms.Count - 2));
                for (int i = 0; i < rounds; i++)
                {
                    map.EncounterRooms.Add(rooms[i + 1]);
                }

                for (int i = 1 + rounds; i < rooms.Count - 1; i++)
                {
                    map.SafeRooms.Add(rooms[i]);
                }

                BuildObstacles(map);
                BuildDecorations(map, def, new RuinsRandom(def.Seed ^ 0x9E3779B9u));
                BuildBreakables(map, def, new RuinsRandom(def.Seed ^ 0xABCDEF01u));
            }

            return map;
        }

        /// <summary>
        /// Builds the obstacles using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        private static void BuildObstacles(RuinsDungeonMap map)
        {
            for (int i = 0; i < map.Rooms.Count && i < 5; i++)
            {
                RuinsRoom room = map.Rooms[i];
                int cellX = i % 2 == 0 ? room.X : room.X + room.Width - 1;
                int cellY = room.Y;
                float worldX = map.BoardX + cellX * map.TileSize + 4f;
                float worldY = map.BoardY + cellY * map.TileSize + 4f;
                map.Obstacles.Add(new RuinsObstacle
                {
                    X = worldX,
                    Y = worldY,
                    Width = map.TileSize - 8f,
                    Height = map.TileSize - 8f
                });
            }
        }

        /// <summary>
        /// Builds the decorations using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        /// <param name="random">The random</param>
        private static void BuildDecorations(RuinsDungeonMap map, RuinsDungeonDef def, RuinsRandom random)
        {
            HashSet<int> usedCells = new HashSet<int>();
            CircleMarkRoomCenter(usedCells, map, map.StartRoom);
            CircleMarkRoomCenter(usedCells, map, map.ExitRoom);
            for (int o = 0; o < map.Obstacles.Count; o++)
            {
                RuinsObstacle obstacle = map.Obstacles[o];
                usedCells.Add(WorldCellKey(map, obstacle.CenterX, obstacle.CenterY));
            }

            if (def.DecorPool.Length == 0)
            {
                return;
            }

            int decorIndex = 0;
            for (int r = 0; r < map.Rooms.Count; r++)
            {
                RuinsRoom room = map.Rooms[r];
                int decorCount = 4;
                for (int i = 0; i < decorCount; i++)
                {
                    for (int attempt = 0; attempt < 28; attempt++)
                    {
                        int cellX = room.X + random.Range(0, room.Width);
                        int cellY = room.Y + random.Range(0, room.Height);
                        int key = cellY * map.GridWidth + cellX;
                        if (usedCells.Contains(key) || map.Walls[cellX, cellY])
                        {
                            continue;
                        }

                        usedCells.Add(key);
                        map.Decorations.Add(new RuinsDecor
                        {
                            X = map.BoardX + (cellX + 0.5f) * map.TileSize + random.Range(-7, 8),
                            Y = map.BoardY + (cellY + 0.5f) * map.TileSize + random.Range(-7, 8),
                            SpriteResource = def.DecorPool[decorIndex % def.DecorPool.Length],
                            Scale = 1.1f + random.Range(0, 4) * 0.1f,
                            Tint = new Color(255, 255, 255, 210),
                            Phase = random.Range(0, 628) / 100f
                        });
                        decorIndex++;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Builds the breakables using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        /// <param name="random">The random</param>
        private static void BuildBreakables(RuinsDungeonMap map, RuinsDungeonDef def, RuinsRandom random)
        {
            int[] roomIndexes = { 1, 2, 3 };
            for (int i = 0; i < roomIndexes.Length && roomIndexes[i] < map.Rooms.Count - 1; i++)
            {
                RuinsRoom room = map.Rooms[roomIndexes[i]];
                int cellX = room.X;
                int cellY = room.Y + room.Height - 1;
                bool potion = i == 1;
                RuinsBreakable breakable = new RuinsBreakable
                {
                    Id = i + 1,
                    X = map.BoardX + (cellX + 0.5f) * map.TileSize,
                    Y = map.BoardY + (cellY + 0.5f) * map.TileSize,
                    Radius = 14f,
                    Health = 2,
                    MaxHealth = 2,
                    SpriteResource = i % 2 == 0
                        ? "Sprites/Decoration/Barrel-001.bmp"
                        : "Sprites/Decoration/Vase-001.bmp",
                    CanDropPotion = potion,
                    DropKind = i == 0 ? RuinsPickupKind.Heart : potion ? RuinsPickupKind.Potion : RuinsPickupKind.Coin,
                    ScoreValue = 10 + def.Number * 5
                };
                map.Breakables.Add(breakable);
            }
        }

        /// <summary>
        /// Circles the mark room center using the specified used
        /// </summary>
        /// <param name="used">The used</param>
        /// <param name="map">The map</param>
        /// <param name="room">The room</param>
        private static void CircleMarkRoomCenter(HashSet<int> used, RuinsDungeonMap map, RuinsRoom room)
        {
            if (room == null)
            {
                return;
            }

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = room.CenterX + dx;
                    int cy = room.CenterY + dy;
                    if (!map.IsWall(cx, cy))
                    {
                        used.Add(cy * map.GridWidth + cx);
                    }
                }
            }
        }

        /// <summary>
        /// Worlds the cell key using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The int</returns>
        private static int WorldCellKey(RuinsDungeonMap map, float worldX, float worldY)
        {
            int cx = (int) Math.Floor((worldX - map.BoardX) / map.TileSize);
            int cy = (int) Math.Floor((worldY - map.BoardY) / map.TileSize);
            return cy * map.GridWidth + cx;
        }
    }
}
