// --------------------------------------------------------------------------
//  File:RuinsDungeon.cs
//  Alis: Ruins of Tartarus - dungeon catalog, layouts and map generation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>Small deterministic LCG used by dungeon generation.</summary>
    internal struct RuinsRandom
    {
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

            return minInclusive + (int) (Next() % (uint) (maxExclusive - minInclusive));
        }
    }

    /// <summary>Catalog of the five playable dungeons.</summary>
    public static class RuinsDungeonCatalog
    {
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
                    "Sprites/Decoration/Seaweed-001.bmp", "Sprites/Decoration/Seaweed-007.bmp",
                    "Sprites/Decoration/Rock-001.bmp", "Sprites/Decoration/Rock-006.bmp",
                    "Sprites/Decoration/Conch-001.bmp", "Sprites/Decoration/Barrel-001.bmp"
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
                FloorResource = "Sprites/Board/Floor/Floor-001.bmp",
                WallResource = "Sprites/Board/Wall/Wall-001.bmp",
                FloorTint = new Color(162, 166, 128, 255),
                WallTint = new Color(190, 214, 196, 255),
                Accent = new Color(178, 226, 118, 255),
                DecorPool = new[]
                {
                    "Sprites/Decoration/Seaweed-012.bmp", "Sprites/Decoration/Seaweed-016.bmp",
                    "Sprites/Decoration/Skull-001.bmp", "Sprites/Decoration/Rock-009.bmp",
                    "Sprites/Decoration/Vase-001.bmp", "Sprites/Decoration/Barrel-002.bmp"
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
                    "Sprites/Decoration/Bottle-001.bmp", "Sprites/Decoration/Bottle-003.bmp",
                    "Sprites/Decoration/Cup-002.bmp", "Sprites/Decoration/Conch-001.bmp",
                    "Sprites/Decoration/Anchor-001.bmp", "Sprites/Decoration/Pearl-001.bmp"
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
                    "Sprites/Decoration/Skull-002.bmp", "Sprites/Decoration/Skull-003.bmp",
                    "Sprites/Decoration/Vase-002.bmp", "Sprites/Decoration/Barrel-004.bmp",
                    "Sprites/Decoration/Flag-001.bmp", "Sprites/Decoration/Tap-001.bmp",
                    "Sprites/Decoration/Poster-001.bmp"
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
                    "Sprites/Decoration/Skull-004.bmp", "Sprites/Decoration/Cauldron-001.bmp",
                    "Sprites/Decoration/Flag-002.bmp", "Sprites/Decoration/Window-001.bmp",
                    "Sprites/Decoration/Vase-003.bmp", "Sprites/Decoration/Seaweed-020.bmp"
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

    /// <summary>Generates dungeon maps from deterministic room layouts.</summary>
    public static class RuinsDungeonGenerator
    {
        private static readonly int[][][] Layouts =
        {
            new[]
            {
                new[] { 1, 1, 6, 4 }, new[] { 8, 1, 6, 4 }, new[] { 15, 1, 5, 4 },
                new[] { 2, 6, 7, 4 }, new[] { 12, 6, 7, 4 }
            },
            new[]
            {
                new[] { 1, 1, 5, 4 }, new[] { 7, 1, 7, 4 }, new[] { 15, 1, 5, 4 },
                new[] { 1, 6, 6, 4 }, new[] { 9, 6, 8, 4 }
            },
            new[]
            {
                new[] { 1, 1, 7, 4 }, new[] { 10, 1, 5, 4 }, new[] { 16, 1, 5, 4 },
                new[] { 2, 6, 6, 4 }, new[] { 10, 6, 7, 4 }
            }
        };

        /// <summary>Generates the complete map for a dungeon.</summary>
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
            RuinsDungeonMap map = new RuinsDungeonMap
            {
                Definition = def,
                GridWidth = gridWidth,
                GridHeight = gridHeight,
                TileSize = tileSize,
                BoardX = boardX,
                BoardY = boardY,
                Walls = new bool[gridWidth, gridHeight]
            };

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    map.Walls[x, y] = true;
                }
            }

            int layoutIndex = Math.Abs(def.Number - 1) % Layouts.Length;
            int[][] layout = Layouts[layoutIndex];
            for (int i = 0; i < layout.Length; i++)
            {
                int[] spec = layout[i];
                RuinsRoom room = new RuinsRoom
                {
                    X = spec[0],
                    Y = spec[1],
                    Width = spec[2],
                    Height = spec[3],
                    WorldX = boardX + spec[0] * tileSize,
                    WorldY = boardY + spec[1] * tileSize,
                    WorldWidth = spec[2] * tileSize,
                    WorldHeight = spec[3] * tileSize
                };
                map.Rooms.Add(room);
                for (int y = room.Y; y < room.Y + room.Height; y++)
                {
                    for (int x = room.X; x < room.X + room.Width; x++)
                    {
                        map.Walls[x, y] = false;
                    }
                }
            }

            for (int i = 1; i < map.Rooms.Count; i++)
            {
                ConnectRooms(map, map.Rooms[i - 1], map.Rooms[i], i % 2 == 1);
            }

            if (map.Rooms.Count > 2)
            {
                // Optional loop gives an alternate route through the ruin.
                CarveHorizontal(map, map.Rooms[0].CenterX, map.Rooms[2].CenterX, map.Rooms[0].CenterY);
            }

            map.StartRoom = map.Rooms[0];
            int rounds = Math.Max(1, Math.Min(def.Rounds, map.Rooms.Count - 2));
            for (int i = 0; i < rounds; i++)
            {
                map.EncounterRooms.Add(map.Rooms[i + 1]);
            }

            for (int i = 1 + rounds; i < map.Rooms.Count - 1; i++)
            {
                map.SafeRooms.Add(map.Rooms[i]);
            }

            map.ExitRoom = map.Rooms[map.Rooms.Count - 1];
            BuildObstacles(map);
            BuildDecorations(map, def, new RuinsRandom(def.Seed ^ 0x9E3779B9u));
            BuildBreakables(map, def, new RuinsRandom(def.Seed ^ 0xABCDEF01u));
            return map;
        }

        private static void ConnectRooms(RuinsDungeonMap map, RuinsRoom from, RuinsRoom to, bool horizontalFirst)
        {
            if (horizontalFirst)
            {
                CarveHorizontal(map, from.CenterX, to.CenterX, from.CenterY);
                CarveVertical(map, from.CenterY, to.CenterY, to.CenterX);
            }
            else
            {
                CarveVertical(map, from.CenterY, to.CenterY, from.CenterX);
                CarveHorizontal(map, from.CenterX, to.CenterX, to.CenterY);
            }
        }

        private static void CarveHorizontal(RuinsDungeonMap map, int x1, int x2, int y)
        {
            int min = Math.Min(x1, x2);
            int max = Math.Max(x1, x2);
            for (int x = Math.Max(1, min); x <= Math.Min(map.GridWidth - 2, max); x++)
            {
                map.Walls[x, y] = false;
            }
        }

        private static void CarveVertical(RuinsDungeonMap map, int y1, int y2, int x)
        {
            int min = Math.Min(y1, y2);
            int max = Math.Max(y1, y2);
            for (int y = Math.Max(1, min); y <= Math.Min(map.GridHeight - 2, max); y++)
            {
                map.Walls[x, y] = false;
            }
        }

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

            for (int r = 0; r < map.Rooms.Count; r++)
            {
                RuinsRoom room = map.Rooms[r];
                int decorCount = r == 0 || r == map.Rooms.Count - 1 ? 2 : 3;
                for (int i = 0; i < decorCount; i++)
                {
                    for (int attempt = 0; attempt < 20; attempt++)
                    {
                        int cellX = room.X + random.Range(0, room.Width);
                        int cellY = room.Y + random.Range(0, room.Height);
                        int key = cellY * map.GridWidth + cellX;
                        if (usedCells.Contains(key) || map.Walls[cellX, cellY] || def.DecorPool.Length == 0)
                        {
                            continue;
                        }

                        usedCells.Add(key);
                        map.Decorations.Add(new RuinsDecor
                        {
                            X = map.BoardX + (cellX + 0.5f) * map.TileSize + random.Range(-7, 8),
                            Y = map.BoardY + (cellY + 0.5f) * map.TileSize + random.Range(-7, 8),
                            SpriteResource = def.DecorPool[random.Range(0, def.DecorPool.Length)],
                            Scale = 1.4f + random.Range(0, 5) * 0.1f,
                            Tint = new Color(255, 255, 255, 210),
                            Phase = random.Range(0, 628) / 100f
                        });
                        break;
                    }
                }
            }
        }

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

        private static int WorldCellKey(RuinsDungeonMap map, float worldX, float worldY)
        {
            int cx = (int) Math.Floor((worldX - map.BoardX) / map.TileSize);
            int cy = (int) Math.Floor((worldY - map.BoardY) / map.TileSize);
            return cy * map.GridWidth + cx;
        }
    }
}
