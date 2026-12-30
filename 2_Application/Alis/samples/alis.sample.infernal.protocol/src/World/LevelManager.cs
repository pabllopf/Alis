// --------------------------------------------------------------------------
//  File: LevelManager.cs
//  Alis: INFERNAL PROTOCOL - eight campaign levels, arenas, waves and level geometry
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The wave definition class
    /// </summary>
    public sealed class WaveDefinition
    {
        /// <summary>
        /// The kind
        /// </summary>
        public EnemyKind Kind;
        /// <summary>
        /// The count
        /// </summary>
        public int Count;
        /// <summary>
        /// The delay
        /// </summary>
        public float Delay = 0.35f;
        /// <summary>
        /// Initializes a new instance of the <see cref="WaveDefinition"/> class
        /// </summary>
        public WaveDefinition() { }
        /// <summary>
        /// Initializes a new instance of the <see cref="WaveDefinition"/> class
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="count">The count</param>
        /// <param name="delay">The delay</param>
        public WaveDefinition(EnemyKind kind, int count, float delay = 0.35f) { Kind = kind; Count = count; Delay = delay; }
    }

    /// <summary>
    /// The arena definition class
    /// </summary>
    public sealed class ArenaDefinition
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// The width
        /// </summary>
        public int Width;
        /// <summary>
        /// The height
        /// </summary>
        public int Height;
        /// <summary>
        /// The is boss arena
        /// </summary>
        public bool IsBossArena;
        /// <summary>
        /// The boss
        /// </summary>
        public BossKind Boss;
        /// <summary>
        /// The vec
        /// </summary>
        public List<Vec2> SpawnPoints = new List<Vec2>();
        /// <summary>
        /// The wave definition
        /// </summary>
        public List<WaveDefinition> Waves = new List<WaveDefinition>();
        /// <summary>
        /// The list
        /// </summary>
        public List<int> DoorIds = new List<int>();
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The current wave
        /// </summary>
        public int CurrentWave;
        /// <summary>
        /// Gets the value of the center
        /// </summary>
        public Vec2 Center => new Vec2(X + Width * 0.5f, Y + Height * 0.5f);
        /// <summary>
        /// Containses the p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public bool Contains(Vec2 p) => p.X >= X + 0.1f && p.Y >= Y + 0.1f && p.X <= X + Width - 0.1f && p.Y <= Y + Height - 0.1f;
    }

    /// <summary>
    /// The level definition class
    /// </summary>
    public sealed class LevelDefinition
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The empty
        /// </summary>
        public string Code = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Subtitle = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Objective = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Theme = string.Empty;
        /// <summary>
        /// The primary wall
        /// </summary>
        public WallMaterial PrimaryWall;
        /// <summary>
        /// The secondary wall
        /// </summary>
        public WallMaterial SecondaryWall;
        /// <summary>
        /// The primary floor
        /// </summary>
        public FloorMaterial PrimaryFloor;
        /// <summary>
        /// The secondary floor
        /// </summary>
        public FloorMaterial SecondaryFloor;
        /// <summary>
        /// The ceiling
        /// </summary>
        public CeilingMaterial Ceiling;
        /// <summary>
        /// The ceiling height
        /// </summary>
        public float CeilingHeight;
        /// <summary>
        /// The ambient
        /// </summary>
        public float AmbientR;
        /// <summary>
        /// The ambient
        /// </summary>
        public float AmbientG;
        /// <summary>
        /// The ambient
        /// </summary>
        public float AmbientB;
        /// <summary>
        /// The boss
        /// </summary>
        public BossKind Boss;
        /// <summary>
        /// The reward weapon
        /// </summary>
        public WeaponId RewardWeapon;
        /// <summary>
        /// The has reward weapon
        /// </summary>
        public bool HasRewardWeapon;
        /// <summary>
        /// The enemy kind
        /// </summary>
        public EnemyKind[] Roster = new EnemyKind[0];
    }

    /// <summary>
    /// The level runtime class
    /// </summary>
    public sealed class LevelRuntime
    {
        /// <summary>
        /// The definition
        /// </summary>
        public LevelDefinition Definition;
        /// <summary>
        /// The map
        /// </summary>
        public WorldMap Map;
        /// <summary>
        /// The arena definition
        /// </summary>
        public List<ArenaDefinition> Arenas = new List<ArenaDefinition>();
        /// <summary>
        /// The player start
        /// </summary>
        public Vec2 PlayerStart;
        /// <summary>
        /// The start yaw
        /// </summary>
        public float StartYaw;
        /// <summary>
        /// The exit portal
        /// </summary>
        public WorldFeature ExitPortal;
        /// <summary>
        /// The total secrets
        /// </summary>
        public int TotalSecrets;
        /// <summary>
        /// The total pickups
        /// </summary>
        public int TotalPickups;
    }

    /// <summary>Campaign catalog and deterministic level geometry/arena builder.</summary>
    public static class LevelManager
    {
        /// <summary>
        /// The build definitions
        /// </summary>
        private static readonly List<LevelDefinition> Definitions = BuildDefinitions();

        /// <summary>
        /// Gets the value of the levels
        /// </summary>
        public static IReadOnlyList<LevelDefinition> Levels => Definitions;
        /// <summary>
        /// Gets the value of the count
        /// </summary>
        public static int Count => Definitions.Count;

        /// <summary>
        /// Gets the definition using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The level definition</returns>
        public static LevelDefinition GetDefinition(int index)
        {
            int safe = GameConfig.ClampInt(index, 0, Definitions.Count - 1);
            return Definitions[safe];
        }

        /// <summary>
        /// Levels the has boss using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public static bool LevelHasBoss(int index)
        {
            return GetDefinition(index).Boss != BossKind.None;
        }

        /// <summary>
        /// Rewards the weapon for level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The weapon id</returns>
        public static WeaponId RewardWeaponForLevel(int index)
        {
            return GetDefinition(index).RewardWeapon;
        }

        /// <summary>
        /// Builds the definitions
        /// </summary>
        /// <returns>The list</returns>
        private static List<LevelDefinition> BuildDefinitions()
        {
            List<LevelDefinition> list = new List<LevelDefinition>();
            list.Add(new LevelDefinition
            {
                Index = 0, Code = "01", Name = "BROKEN FRONTIER", Subtitle = "MILITARY OUTPOST // OUTER RING",
                Objective = "PUSH THROUGH THE BREACH AND SECURE THE EXTRACTION GATE", Theme = "MILITARY OUTPOST",
                PrimaryWall = WallMaterial.Military, SecondaryWall = WallMaterial.Concrete, PrimaryFloor = FloorMaterial.Concrete,
                SecondaryFloor = FloorMaterial.Grate, Ceiling = CeilingMaterial.Metal, CeilingHeight = 2.85f,
                AmbientR = 0.44f, AmbientG = 0.47f, AmbientB = 0.55f, RewardWeapon = WeaponId.SuperShotgun, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.HellWalker, EnemyKind.Imp }
            });
            list.Add(new LevelDefinition
            {
                Index = 1, Code = "02", Name = "INDUSTRIAL NIGHTMARE", Subtitle = "PROCESSING PLANT // SECTOR 7",
                Objective = "SHUT DOWN THE FOUNDRY LINE AND ESCAPE THE MACHINE FLOOR", Theme = "INDUSTRIAL COMPLEX",
                PrimaryWall = WallMaterial.Industrial, SecondaryWall = WallMaterial.Metal, PrimaryFloor = FloorMaterial.Grate,
                SecondaryFloor = FloorMaterial.Metal, Ceiling = CeilingMaterial.Metal, CeilingHeight = 3.0f,
                AmbientR = 0.53f, AmbientG = 0.43f, AmbientB = 0.31f, RewardWeapon = WeaponId.PlasmaRifle, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.Imp, EnemyKind.HellWalker, EnemyKind.ArmoredBrute }
            });
            list.Add(new LevelDefinition
            {
                Index = 2, Code = "03", Name = "THE BLOOD FOUNDRY", Subtitle = "HELLFORGE // MOLTEN CORE",
                Objective = "PURGE THE BLOOD FORGE AND DESTROY ITS HELLKNIGHT OVERSEERS", Theme = "BLOOD FOUNDRY",
                PrimaryWall = WallMaterial.Flesh, SecondaryWall = WallMaterial.Infernal, PrimaryFloor = FloorMaterial.Blood,
                SecondaryFloor = FloorMaterial.Grate, Ceiling = CeilingMaterial.Hell, CeilingHeight = 2.95f,
                AmbientR = 0.52f, AmbientG = 0.24f, AmbientB = 0.19f, RewardWeapon = WeaponId.RocketLauncher, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.HellKnight, EnemyKind.Imp, EnemyKind.Arachnoid, EnemyKind.HellWalker }
            });
            list.Add(new LevelDefinition
            {
                Index = 3, Code = "04", Name = "ASHEN CATHEDRAL", Subtitle = "RUINED NAVE // CINDER CHOIR",
                Objective = "DESECRATE THE CATHEDRAL AND BREAK THE SUMMONING ALTAR", Theme = "ASHEN CATHEDRAL",
                PrimaryWall = WallMaterial.Cathedral, SecondaryWall = WallMaterial.Rock, PrimaryFloor = FloorMaterial.Ash,
                SecondaryFloor = FloorMaterial.Concrete, Ceiling = CeilingMaterial.Dark, CeilingHeight = 3.35f,
                AmbientR = 0.43f, AmbientG = 0.37f, AmbientB = 0.42f, RewardWeapon = WeaponId.Ballista, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.Summoner, EnemyKind.ArmoredBrute, EnemyKind.Cacodemon, EnemyKind.HellKnight }
            });
            list.Add(new LevelDefinition
            {
                Index = 4, Code = "05", Name = "THE FORGOTTEN CORE", Subtitle = "REACTOR ZERO // UNSTABLE CONTAINMENT",
                Objective = "STABILIZE THE ENERGY CORE AND ELIMINATE THE DREAD LORD", Theme = "FORGOTTEN CORE",
                PrimaryWall = WallMaterial.Core, SecondaryWall = WallMaterial.Energy, PrimaryFloor = FloorMaterial.Tech,
                SecondaryFloor = FloorMaterial.Metal, Ceiling = CeilingMaterial.Energy, CeilingHeight = 3.15f,
                AmbientR = 0.45f, AmbientG = 0.38f, AmbientB = 0.32f, RewardWeapon = WeaponId.Chaingun, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.DreadLord, EnemyKind.Arachnoid, EnemyKind.Cacodemon, EnemyKind.Summoner, EnemyKind.HellKnight }
            });
            list.Add(new LevelDefinition
            {
                Index = 5, Code = "06", Name = "ABYSSAL GATE", Subtitle = "DIMENSIONAL PORTAL // LOWER ABYSS",
                Objective = "SEAL THE ABYSSAL GATE AND SLAY THE ABYSSAL TITAN", Theme = "ABYSSAL GATE",
                PrimaryWall = WallMaterial.Energy, SecondaryWall = WallMaterial.Crystal, PrimaryFloor = FloorMaterial.Obsidian,
                SecondaryFloor = FloorMaterial.Blood, Ceiling = CeilingMaterial.Energy, CeilingHeight = 3.55f,
                AmbientR = 0.30f, AmbientG = 0.25f, AmbientB = 0.48f, Boss = BossKind.AbyssalTitan,
                RewardWeapon = WeaponId.AbyssalCannon, HasRewardWeapon = true,
                Roster = new[] { EnemyKind.Cacodemon, EnemyKind.Summoner, EnemyKind.Imp, EnemyKind.Arachnoid }
            });
            list.Add(new LevelDefinition
            {
                Index = 6, Code = "07", Name = "TITAN'S DOMAIN", Subtitle = "IRON CITADEL // THRONE OF DEVOURERS",
                Objective = "BREAK THE IRON CITADEL AND DESTROY THE IRON DEVOURER", Theme = "TITAN'S DOMAIN",
                PrimaryWall = WallMaterial.Infernal, SecondaryWall = WallMaterial.Metal, PrimaryFloor = FloorMaterial.Blood,
                SecondaryFloor = FloorMaterial.Metal, Ceiling = CeilingMaterial.Hell, CeilingHeight = 3.65f,
                AmbientR = 0.50f, AmbientG = 0.27f, AmbientB = 0.22f, Boss = BossKind.IronDevourer, HasRewardWeapon = false,
                Roster = new[] { EnemyKind.ArmoredBrute, EnemyKind.HellKnight, EnemyKind.DreadLord, EnemyKind.Imp }
            });
            list.Add(new LevelDefinition
            {
                Index = 7, Code = "08", Name = "FINAL EXTINCTION", Subtitle = "VOID SANCTUM // THE LAST HORIZON",
                Objective = "END THE VOID SOVEREIGN AND EXTINGUISH THE INFERNAL PROTOCOL", Theme = "VOID SANCTUM",
                PrimaryWall = WallMaterial.Crystal, SecondaryWall = WallMaterial.Infernal, PrimaryFloor = FloorMaterial.Obsidian,
                SecondaryFloor = FloorMaterial.Tech, Ceiling = CeilingMaterial.Energy, CeilingHeight = 3.8f,
                AmbientR = 0.32f, AmbientG = 0.27f, AmbientB = 0.46f, Boss = BossKind.VoidSovereign, HasRewardWeapon = false,
                Roster = new[] { EnemyKind.DreadLord, EnemyKind.Summoner, EnemyKind.Cacodemon, EnemyKind.HellKnight, EnemyKind.Arachnoid }
            });
            return list;
        }

        /// <summary>
        /// Builds the level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The runtime</returns>
        public static LevelRuntime BuildLevel(int index)
        {
            LevelDefinition def = GetDefinition(index);
            LevelRuntime runtime = new LevelRuntime { Definition = def };
            const int width = 40, height = 36;
            WorldMap map = new WorldMap();
            runtime.Map = map;
            map.Initialize(width, height, def.PrimaryWall, def.PrimaryFloor, def.Ceiling, def.CeilingHeight);
            int[] offsets = { -1, 1, 0, 2, -2, 0, 1, -1 };
            int sy = 17 + offsets[index % offsets.Length];
            int sy1 = sy + (index % 2 == 0 ? 0 : 1);
            int sy2 = sy1 + (index % 3 == 0 ? -1 : 1);
            int sy3 = sy2 + (index % 2 == 0 ? 1 : -1);
            int startX = 2, startY = sy - 2, startW = 4, startH = 5;
            int a1x = 8, a1y = sy1 - 5, a1w = 9, a1h = 11;
            int a2x = 20, a2y = sy2 - 5, a2w = 9, a2h = 11;
            int a3x = 31, a3y = sy3 - 6, a3w = 8, a3h = 13;

            map.CarveRect(startX, startY, startW, startH, def.PrimaryFloor, def.Ceiling, def.CeilingHeight);
            map.CarveRect(a1x, a1y, a1w, a1h, def.PrimaryFloor, def.Ceiling, def.CeilingHeight);
            map.CarveRect(a2x, a2y, a2w, a2h, index % 2 == 0 ? def.PrimaryFloor : def.SecondaryFloor, def.Ceiling, def.CeilingHeight + 0.1f);
            map.CarveRect(a3x, a3y, a3w, a3h, def.SecondaryFloor, def.Ceiling, def.CeilingHeight + (def.Boss != BossKind.None ? 0.35f : 0.15f));

            // opening from start room into arena 1
            for (int y = sy1 - 1; y <= sy1; y++)
            {
                for (int x = 6; x <= 7; x++) map.Carve(x, y, def.PrimaryFloor, def.Ceiling, def.CeilingHeight);
            }

            List<int> door1 = new List<int>();
            for (int y = sy1 - 1; y <= sy1; y++) door1.Add(map.AddDoor(a1x, y, def.PrimaryWall == WallMaterial.Metal ? WallMaterial.DoorMetal : def.Boss != BossKind.None && def.Index >= 5 ? WallMaterial.DoorEnergy : WallMaterial.DoorHell));

            // corridor arena 1 -> arena 2
            for (int y = sy2 - 1; y <= sy2; y++)
            {
                for (int x = a1x + a1w; x < a2x; x++) map.Carve(x, y, def.PrimaryFloor, def.Ceiling, def.CeilingHeight);
            }

            List<int> door2 = new List<int>();
            for (int y = sy2 - 1; y <= sy2; y++) door2.Add(map.AddDoor(a2x, y, def.Boss != BossKind.None ? WallMaterial.DoorHell : WallMaterial.DoorEnergy));

            // corridor arena 2 -> arena 3
            for (int y = sy3 - 1; y <= sy3; y++)
            {
                for (int x = a2x + a2w; x < a3x; x++) map.Carve(x, y, def.SecondaryFloor, def.Ceiling, def.CeilingHeight);
            }

            List<int> door3 = new List<int>();
            for (int y = sy3 - 1; y <= sy3; y++) door3.Add(map.AddDoor(a3x, y, def.Boss != BossKind.None ? WallMaterial.DoorEnergy : WallMaterial.DoorHell));

            // Pillars and themed room cover.
            AddPillars(map, def, a1x, a1y, a1w, a1h, sy1, index, door1);
            AddPillars(map, def, a2x, a2y, a2w, a2h, sy2, index + 3, door2);
            AddPillars(map, def, a3x, a3y, a3w, a3h, sy3, index + 7, door3);

            // Raised platform and traversal features in arenas.
            for (int k = 0; k < 3; k++)
            {
                int rx = k == 0 ? a1x : k == 1 ? a2x : a3x;
                int ry = k == 0 ? a1y : k == 1 ? a2y : a3y;
                int rw = k == 0 ? a1w : k == 1 ? a2w : a3w;
                int rh = k == 0 ? a1h : k == 1 ? a2h : a3h;
                // platform patch on far corner
                for (int py = 0; py < 2; py++)
                {
                    for (int px = 0; px < 2; px++)
                    {
                        int cx = rx + rw - 3 + px;
                        int cy = ry + 1 + py;
                        if (map.IsWalkable(cx, cy)) map.SetFloorMaterial(cx, cy, def.SecondaryFloor, 0.26f);
                    }
                }

                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.Platform, Position = new Vec2(rx + rw - 2.0f, ry + 2.0f), Z = 0.26f,
                    Width = 1.6f, Height = 0.32f, Label = "ELEVATED DECK", Active = true, SpriteResource = "Effects/prop_crate.bmp"
                });
                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.JumpPad, Position = new Vec2(rx + 1.6f, ry + 1.6f), Z = 0f, Radius = 0.7f,
                    Label = "JUMP PAD"
                });
                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.GrapplePoint, Position = new Vec2(rx + rw * 0.5f, ry + rh * 0.45f), Z = 2.15f,
                    Radius = 0.8f, Label = "GRAPPLE ANCHOR", Active = true
                });
                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.SwingBar, Position = new Vec2(rx + rw * 0.5f, ry + rh - 2.0f), Z = 2.0f,
                    Radius = 0.8f, Label = "PENDULUM BAR", Active = true
                });
            }

            // Props, torches, lights, pickups and secrets per room.
            AddRoomDressing(map, def, index, startX, startY, startW, startH, false);
            AddRoomDressing(map, def, index, a1x, a1y, a1w, a1h, true);
            AddRoomDressing(map, def, index + 2, a2x, a2y, a2w, a2h, true);
            AddRoomDressing(map, def, index + 5, a3x, a3y, a3w, a3h, true);

            // Secrets in arena corners.
            WorldFeature secret1 = map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.Secret, Position = new Vec2(a1x + 1.5f, a1y + a1h - 1.5f), Z = 0f, Radius = 0.9f,
                Label = "HIDDEN CACHE", SpriteResource = "Effects/pickup_armor.bmp", Width = 0.7f, Height = 0.7f
            });
            WorldFeature secret2 = map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.Secret, Position = new Vec2(a2x + 1.5f, a2y + a2h - 1.5f), Z = 0f, Radius = 0.9f,
                Label = "LOST SOUL", SpriteResource = "Effects/pickup_fuel.bmp", Width = 0.7f, Height = 0.7f
            });
            runtime.TotalSecrets = 2;

            // Exit portal in final arena.
            Vec2 portalPos = new Vec2(a3x + 2.2f, a3y + a3h * 0.5f);
            WorldFeature portal = map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.ExitPortal, Position = portalPos, Z = 0f, Radius = 1.15f,
                Label = "EXTRACTION GATE", Active = false, SpriteResource = "Effects/prop_core.bmp", Width = 1.4f, Height = 2.1f
            });
            runtime.ExitPortal = portal;
            map.AddLight(portalPos.X, portalPos.Y, 1.4f, 6f, 1f, 0.35f, 0.18f, 1.2f, true);

            // Arenas and waves.
            ArenaDefinition arena1 = CreateArena(0, "BREACH COURTYARD", a1x, a1y, a1w, a1h, door1, map, def, false, BossKind.None);
            ArenaDefinition arena2 = CreateArena(1, "PROCESSING HALL", a2x, a2y, a2w, a2h, door2, map, def, false, BossKind.None);
            bool bossArena = def.Boss != BossKind.None;
            ArenaDefinition arena3 = CreateArena(2, bossArena ? "THRONE ARENA" : "EXTRACTION DECK", a3x, a3y, a3w, a3h, door3, map, def, bossArena, def.Boss);
            runtime.Arenas.Add(arena1);
            runtime.Arenas.Add(arena2);
            runtime.Arenas.Add(arena3);
            runtime.PlayerStart = new Vec2(startX + 1.5f, sy + 0.5f);
            runtime.StartYaw = 0f;
            runtime.TotalPickups = map.Pickups.Count;
            return runtime;
        }

        /// <summary>
        /// Adds the pillars using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        /// <param name="rw">The rw</param>
        /// <param name="rh">The rh</param>
        /// <param name="centerY">The center</param>
        /// <param name="seed">The seed</param>
        /// <param name="doorIds">The door ids</param>
        private static void AddPillars(WorldMap map, LevelDefinition def, int rx, int ry, int rw, int rh, int centerY, int seed, List<int> doorIds)
        {
            bool[,] pattern =
            {
                { true, false, false, true },
                { false, true, true, false },
                { true, true, false, true },
                { false, true, true, false },
                { true, false, true, true },
                { true, true, true, false },
                { false, true, true, true },
                { true, true, false, false }
            };
            int patternRow = Math.Abs(seed) % 8;
            int[,] pts =
            {
                { rx + 2, ry + 2 }, { rx + rw - 3, ry + 2 },
                { rx + 2, ry + rh - 3 }, { rx + rw - 3, ry + rh - 3 },
                { rx + rw / 2, ry + 2 }, { rx + rw / 2, ry + rh - 3 }
            };
            for (int i = 0; i < pts.GetLength(0); i++)
            {
                if (!pattern[patternRow, i % 4]) continue;
                int x = pts[i, 0], y = pts[i, 1];
                if (y >= centerY - 1 && y <= centerY && (x == rx || x == rx + rw - 1)) continue;
                if (x >= rx && x < rx + rw && y >= ry && y < ry + rh)
                {
                    map.SetWall(x, y, def.SecondaryWall);
                }
            }
        }

        /// <summary>
        /// Adds the room dressing using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        /// <param name="seed">The seed</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        /// <param name="rw">The rw</param>
        /// <param name="rh">The rh</param>
        /// <param name="hostileRoom">The hostile room</param>
        private static void AddRoomDressing(WorldMap map, LevelDefinition def, int seed, int rx, int ry, int rw, int rh, bool hostileRoom)
        {
            // torches near top and bottom corners, energy core in larger rooms
            float[] tx = { rx + 0.8f, rx + rw - 0.8f };
            float[] ty = { ry + 0.8f, ry + rh - 0.8f };
            for (int i = 0; i < 4; i++)
            {
                bool top = i < 2;
                float x = tx[i % 2]; float y = top ? ty[0] : ty[1];
                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.Prop, Position = new Vec2(x, y), Z = 0f, Width = 0.45f, Height = 0.85f,
                    SpriteResource = "Effects/prop_torch.bmp", Active = true
                });
                map.AddLight(x, y, 1.1f, 4.2f, 1f, 0.50f, 0.22f, 0.95f, true);
            }

            if (hostileRoom && rw >= 8)
            {
                float cx = rx + rw * 0.5f, cy = ry + rh * 0.5f;
                map.AddFeature(new WorldFeature
                {
                    Kind = WorldFeatureKind.Prop, Position = new Vec2(cx, cy), Z = 0f, Width = 0.7f, Height = 0.95f,
                    SpriteResource = "Effects/prop_core.bmp", Active = true
                });
                map.AddLight(cx, cy, 1.2f, 5.0f, 0.35f, 0.75f, 1f, 0.8f, true);
            }

            map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.Prop, Position = new Vec2(rx + 1.4f, ry + rh - 2.4f), Z = 0f, Width = 0.65f, Height = 0.8f,
                SpriteResource = "Effects/prop_crate.bmp", Active = true
            });
            map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.Prop, Position = new Vec2(rx + rw - 1.5f, ry + 2.6f), Z = 0f, Width = 0.55f, Height = 1.2f,
                SpriteResource = "Effects/prop_pillar.bmp", Active = true
            });

            if (!hostileRoom)
            {
                map.AddPickup(PickupKind.Ammo, rx + rw - 1.3f, ry + 1.4f, 60f);
                map.AddPickup(PickupKind.Health, rx + 1.4f, ry + 1.4f, 25f);
                return;
            }

            int kindBase = (seed + rx) % 4;
            for (int i = 0; i < 3; i++)
            {
                PickupKind kind = (PickupKind)((kindBase + i) % 4);
                float px = rx + 1.5f + i * (rw - 3f) / 2.2f;
                float py = (i % 2 == 0) ? ry + 1.4f : ry + rh - 1.4f;
                map.AddPickup(kind, px, py, kind == PickupKind.Ammo ? 45f : kind == PickupKind.Fuel ? 35f : 25f);
            }
        }

        /// <summary>
        /// Creates the arena using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="doors">The doors</param>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        /// <param name="bossArena">The boss arena</param>
        /// <param name="boss">The boss</param>
        /// <returns>The arena</returns>
        private static ArenaDefinition CreateArena(int id, string name, int x, int y, int w, int h, List<int> doors, WorldMap map, LevelDefinition def, bool bossArena, BossKind boss)
        {
            ArenaDefinition arena = new ArenaDefinition
            {
                Id = id, Name = name, X = x, Y = y, Width = w, Height = h, DoorIds = doors,
                IsBossArena = bossArena, Boss = boss
            };
            Vec2[] candidates =
            {
                new Vec2(x + 2f, y + h - 2.2f), new Vec2(x + w - 2.2f, y + h - 2.2f),
                new Vec2(x + w * 0.5f, y + 2.2f), new Vec2(x + 2.0f, y + 2.0f),
                new Vec2(x + w - 2.0f, y + 2.0f), new Vec2(x + w * 0.5f, y + h - 2.1f),
                new Vec2(x + w * 0.3f, y + h * 0.5f), new Vec2(x + w * 0.72f, y + h * 0.5f)
            };
            foreach (Vec2 p in candidates)
            {
                if (map.IsPanicFreeSpawn(p)) arena.SpawnPoints.Add(p);
            }

            if (arena.SpawnPoints.Count == 0) arena.SpawnPoints.Add(arena.Center);
            if (bossArena) return arena;

            int lvl = def.Index;
            EnemyKind[] roster = def.Roster;
            int waveCount = 2 + (lvl >= 2 ? 1 : 0);
            for (int wv = 0; wv < waveCount; wv++)
            {
                EnemyKind kind = roster[(lvl + id + wv) % roster.Length];
                int count = 1 + ((lvl + wv + id) % 3);
                if (kind == EnemyKind.Summoner || kind == EnemyKind.DreadLord || kind == EnemyKind.ArmoredBrute) count = Math.Max(1, count - 1);
                arena.Waves.Add(new WaveDefinition(kind, count, 0.6f + wv * 0.25f));
            }

            // Mixed second kind in later levels.
            if (roster.Length > 1)
            {
                EnemyKind second = roster[(lvl + id + 1) % roster.Length];
                arena.Waves.Add(new WaveDefinition(second, 1 + (lvl / 3), 0.5f));
            }

            return arena;
        }
    }

    /// <summary>
    /// The world map spawn extensions class
    /// </summary>
    internal static class WorldMapSpawnExtensions
    {
        /// <summary>
        /// Ises the panic free spawn using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public static bool IsPanicFreeSpawn(this WorldMap map, Vec2 p)
        {
            if (!map.IsPositionFree(p, 0.45f)) return false;
            if (map.FloorHeightAt(p) > 0.1f) return false;
            // Avoid door threshold cells.
            for (int y = (int)Math.Floor(p.Y) - 1; y <= (int)Math.Floor(p.Y) + 1; y++)
            {
                for (int x = (int)Math.Floor(p.X) - 1; x <= (int)Math.Floor(p.X) + 1; x++)
                {
                    MapCell c = map.GetCellOrNull(x, y);
                    if (c != null && c.DoorId >= 0) return false;
                }
            }
            return true;
        }
    }
}
