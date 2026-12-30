using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Math.ProceduralDungeon;
using Xunit;

namespace Alis.Sample.RuinsOfTartarus.Test
{
    /// <summary>
    ///     Verifies Ruins of Tartarus dungeon generation, movement/physics, combat abilities,
    ///     enemy archetypes, round locking, exit unlocking, pickups, boss phases and menus.
    /// </summary>
    public class RuinsGameTests
    {
        /// <summary>
        /// Steps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="input">The input</param>
        /// <param name="deltaTime">The delta time</param>
        private static void Step(RuinsGame game, float seconds, RuinsInput input, float deltaTime = 0.02f)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / deltaTime));
            for (int i = 0; i < frames; i++)
            {
                game.Update(deltaTime, input);
                if (game.Screen != RuinsScreen.Playing)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Steps the idle using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="deltaTime">The delta time</param>
        private static void StepIdle(RuinsGame game, float seconds, float deltaTime = 0.02f)
        {
            Step(game, seconds, default, deltaTime);
        }

        /// <summary>Verifies five unique themed dungeons reference valid assets and enemy pools.</summary>
        [Fact]
        public void DungeonCatalog_ShouldProvideFiveUniqueThemesAndEnemyPools()
        {
            Assert.Equal(5, RuinsDungeonCatalog.Count);
            HashSet<uint> seeds = new HashSet<uint>();
            HashSet<string> names = new HashSet<string>();
            bool hasBoss = false;
            for (int i = 0; i < RuinsDungeonCatalog.Count; i++)
            {
                RuinsDungeonDef def = RuinsDungeonCatalog.Get(i);
                Assert.Equal(i + 1, def.Number);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.True(names.Add(def.Name));
                Assert.True(seeds.Add(def.Seed));
                Assert.StartsWith("Sprites/Board/Floor/", def.FloorResource);
                Assert.StartsWith("Sprites/Board/Wall/", def.WallResource);
                Assert.NotEmpty(def.DecorPool);
                Assert.NotEmpty(def.EnemyPool);
                Assert.InRange(def.Rounds, 2, 3);
                foreach (RuinsEnemyKind kind in def.EnemyPool)
                {
                    hasBoss |= kind == RuinsEnemyKind.Boss;
                }
            }

            Assert.True(hasBoss);
            Assert.Contains(RuinsDungeonCatalog.All, d => d.Name == "SUNKEN COURTYARD");
            Assert.Contains(RuinsDungeonCatalog.All, d => d.Name == "THRONE OF TARTARUS");
        }

        /// <summary>Verifies every generated dungeon is a connected layout with encounters, decor and breakables.</summary>
        [Fact]
        public void Generate_ShouldCreateConnectedRoomsObstaclesDecorAndBreakables()
        {
            for (int i = 0; i < RuinsDungeonCatalog.Count; i++)
            {
                RuinsDungeonDef def = RuinsDungeonCatalog.Get(i);
                RuinsDungeonMap map = RuinsDungeonGenerator.Generate(def, RuinsGame.GridWidth, RuinsGame.GridHeight,
                    RuinsGame.TileSize, RuinsGame.BoardX, RuinsGame.BoardY);

                Assert.Equal(5, map.Rooms.Count);
                Assert.Equal(def.Rounds, map.EncounterRooms.Count);
                Assert.NotNull(map.StartRoom);
                Assert.NotNull(map.ExitRoom);
                Assert.NotSame(map.StartRoom, map.ExitRoom);
                Assert.Equal(5, map.Obstacles.Count);
                Assert.True(map.Decorations.Count >= def.DecorPool.Length,
                    "Dungeon " + def.Number + " placed only " + map.Decorations.Count + " of " +
                    def.DecorPool.Length + " decoration sprites: " +
                    string.Join("; ", map.Rooms.Select((room, index) =>
                        index + ":" + room.X + "," + room.Y + " " + room.Width + "x" + room.Height + " decor=" +
                        map.Decorations.Count(d => room.Contains(d.X, d.Y)))));
                HashSet<string> placedDecor = map.Decorations.Select(d => d.SpriteResource).ToHashSet();
                Assert.All(def.DecorPool, decor =>
                    Assert.True(placedDecor.Contains(decor), "Dungeon " + def.Number + " missing decor " + decor));
                Assert.True(map.Breakables.Count >= 3);
                Assert.True(map.Breakables.Any(b => b.CanDropPotion));

                foreach (RuinsRoom room in map.Rooms)
                {
                    Assert.InRange(room.X, 1, RuinsGame.GridWidth - 2);
                    Assert.InRange(room.Y, 1, RuinsGame.GridHeight - 2);
                    Assert.True(room.X + room.Width <= RuinsGame.GridWidth - 1);
                    Assert.True(room.Y + room.Height <= RuinsGame.GridHeight - 1);
                    Assert.True(map.IsFloorWorld(room.CenterWorldX, room.CenterWorldY));
                }

                // Boundary cells must remain solid.
                for (int x = 0; x < RuinsGame.GridWidth; x++)
                {
                    Assert.True(map.IsWall(x, 0));
                    Assert.True(map.IsWall(x, RuinsGame.GridHeight - 1));
                }

                for (int y = 0; y < RuinsGame.GridHeight; y++)
                {
                    Assert.True(map.IsWall(0, y));
                    Assert.True(map.IsWall(RuinsGame.GridWidth - 1, y));
                }

                // BFS must reach every floor cell from the start room center.
                int floorCount = 0;
                for (int y = 0; y < map.GridHeight; y++)
                {
                    for (int x = 0; x < map.GridWidth; x++)
                    {
                        if (!map.Walls[x, y])
                        {
                            floorCount++;
                        }
                    }
                }

                HashSet<int> visited = new HashSet<int>();
                Queue<(int X, int Y)> queue = new Queue<(int X, int Y)>();
                (int sx, int sy) = (map.StartRoom.CenterX, map.StartRoom.CenterY);
                queue.Enqueue((sx, sy));
                visited.Add(sy * map.GridWidth + sx);
                int[] dx = { 1, -1, 0, 0 };
                int[] dy = { 0, 0, 1, -1 };
                while (queue.Count > 0)
                {
                    (int cx, int cy) = queue.Dequeue();
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + dx[d];
                        int ny = cy + dy[d];
                        if (map.IsWall(nx, ny))
                        {
                            continue;
                        }

                        int key = ny * map.GridWidth + nx;
                        if (visited.Add(key))
                        {
                            queue.Enqueue((nx, ny));
                        }
                    }
                }

                Assert.Equal(floorCount, visited.Count);
                Assert.Contains(map.ExitRoom.CenterY * map.GridWidth + map.ExitRoom.CenterX, visited);
            }
        }

        /// <summary>Verifies maps are generated through the ALIS procedural dungeon extension and differ per theme.</summary>
        [Fact]
        public void Generate_ShouldUseProceduralDungeonExtensionAndVaryThemes()
        {
            HashSet<string> signatures = new HashSet<string>();
            for (int i = 0; i < RuinsDungeonCatalog.Count; i++)
            {
                RuinsDungeonDef def = RuinsDungeonCatalog.Get(i);
                RuinsDungeonMap map = RuinsDungeonGenerator.Generate(def, RuinsGame.GridWidth, RuinsGame.GridHeight,
                    RuinsGame.TileSize, RuinsGame.BoardX, RuinsGame.BoardY);

                Assert.NotNull(map.ExtensionData);
                Assert.Equal(RuinsGame.GridWidth, map.ExtensionData.Width);
                Assert.Equal(RuinsGame.GridHeight, map.ExtensionData.Height);
                Assert.Equal(5, map.ExtensionData.Rooms.Count);
                Assert.Equal(5, map.ExtensionData.Corridors.Count);
                Assert.NotNull(map.BoardTypes);
                Assert.Equal(RuinsGame.GridWidth, map.BoardTypes.GetLength(0));
                Assert.Equal(RuinsGame.GridHeight, map.BoardTypes.GetLength(1));
                Assert.NotEqual(BoardSquareType.Empty,
                    map.BoardTypes[map.StartRoom.CenterX, map.StartRoom.CenterY]);
                Assert.True(map.ExtensionData.Rooms[map.ExtensionData.Rooms.Count - 1].IsBossRoom);

                // All extension floor squares inside the playable frame are walkable in the adapted map.
                for (int x = 1; x < RuinsGame.GridWidth - 1; x++)
                {
                    for (int y = 1; y < RuinsGame.GridHeight - 1; y++)
                    {
                        bool extensionFloor = map.BoardTypes[x, y] != BoardSquareType.Empty;
                        if (extensionFloor)
                        {
                            Assert.False(map.Walls[x, y]);
                        }
                    }
                }

                // Every decoration in each themed pool is representable: validate resource paths.
                Assert.All(def.DecorPool, decor => Assert.False(string.IsNullOrWhiteSpace(decor)));
                Assert.True(def.DecorPool.Length >= 18);
                signatures.Add(BuildSignature(map));
            }

            Assert.Equal(RuinsDungeonCatalog.Count, signatures.Count);
        }

        /// <summary>
        /// Builds the signature using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <returns>The string</returns>
        private static string BuildSignature(RuinsDungeonMap map)
        {
            char[] cells = new char[map.GridWidth * map.GridHeight];
            for (int y = 0; y < map.GridHeight; y++)
            {
                for (int x = 0; x < map.GridWidth; x++)
                {
                    cells[y * map.GridWidth + x] = map.Walls[x, y] ? '#' : '.';
                }
            }

            return new string(cells);
        }

        /// <summary>Verifies generation is deterministic for the same dungeon seed.</summary>
        [Fact]
        public void Generate_ShouldBeDeterministicForSameSeed()
        {
            RuinsDungeonDef def = RuinsDungeonCatalog.Get(1);
            RuinsDungeonMap a = RuinsDungeonGenerator.Generate(def, RuinsGame.GridWidth, RuinsGame.GridHeight,
                RuinsGame.TileSize, RuinsGame.BoardX, RuinsGame.BoardY);
            RuinsDungeonMap b = RuinsDungeonGenerator.Generate(def, RuinsGame.GridWidth, RuinsGame.GridHeight,
                RuinsGame.TileSize, RuinsGame.BoardX, RuinsGame.BoardY);

            for (int y = 0; y < RuinsGame.GridHeight; y++)
            {
                for (int x = 0; x < RuinsGame.GridWidth; x++)
                {
                    Assert.Equal(a.Walls[x, y], b.Walls[x, y]);
                }
            }

            Assert.Equal(a.Decorations.Count, b.Decorations.Count);
            for (int i = 0; i < a.Decorations.Count; i++)
            {
                Assert.Equal(a.Decorations[i].SpriteResource, b.Decorations[i].SpriteResource);
                Assert.Equal(a.Decorations[i].X, b.Decorations[i].X);
                Assert.Equal(a.Decorations[i].Y, b.Decorations[i].Y);
            }

            Assert.Equal(a.Breakables.Count, b.Breakables.Count);
            Assert.Equal(a.Obstacles[0].X, b.Obstacles[0].X);
        }

        /// <summary>Verifies starting a run initializes dungeon one at the start room without an active round.</summary>
        [Fact]
        public void StartGame_ShouldInitializeFirstDungeonAtStartRoom()
        {
            RuinsGame game = new RuinsGame();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
            Assert.Equal(5, game.DungeonCount);
            game.StartGame();

            Assert.Equal(RuinsScreen.Playing, game.Screen);
            Assert.Equal(1, game.DungeonNumber);
            Assert.Equal(1, game.Wave);
            Assert.Equal(2, game.TotalRounds);
            Assert.Equal(0, game.ClearedRounds);
            Assert.False(game.RoundActive);
            Assert.False(game.ExitOpen);
            Assert.Equal(RuinsGame.MaxHealth, game.Health);
            Assert.Equal(RuinsGame.MaxEnergy, game.Energy, 2);
            Assert.Equal(1, game.Potions);
            Assert.Equal(5, game.Obstacles.Count);
            Assert.NotEmpty(game.Decorations);
            Assert.Empty(game.Enemies);
            Assert.True(game.Map.StartRoom.Contains(game.PlayerX, game.PlayerY));
            Assert.Contains(game.SoundEvents, e => e == "Portal-001");
        }

        /// <summary>Verifies walking moves the player through open floor.</summary>
        [Fact]
        public void Update_Movement_ShouldMovePlayerAcrossFloor()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            float startX = game.PlayerX;
            game.Update(0.05f, new RuinsInput { MoveX = 1f });
            StepIdle(game, 0.2f);
            Step(game, 0.2f, new RuinsInput { MoveX = 1f });
            Assert.True(game.PlayerX > startX + 20f);
            Assert.False(game.IsColliding(game.PlayerX, game.PlayerY, RuinsGame.PlayerRadius));
            Assert.True(game.PlayerMoving || game.PlayerX > startX + 20f);
        }

        /// <summary>Verifies walls block movement without allowing the player to clip through.</summary>
        [Fact]
        public void Update_Movement_ShouldBeBlockedByRoomWall()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsRoom start = game.Map.StartRoom;
            float startX = start.WorldX + RuinsGame.PlayerRadius + 2f;
            game.SetPlayerForTest(startX, start.CenterWorldY);
            Step(game, 0.6f, new RuinsInput { MoveX = -1f });
            Assert.True(game.PlayerX >= start.WorldX + RuinsGame.PlayerRadius - 0.01f);
            Assert.True(game.PlayerX <= startX + 0.01f);
            Assert.False(game.IsColliding(game.PlayerX, game.PlayerY, RuinsGame.PlayerRadius));
        }

        /// <summary>Verifies ruin pillars block player movement.</summary>
        [Fact]
        public void Update_Movement_ShouldBeBlockedByPillar()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsObstacle pillar = game.Obstacles[0];
            float startY = pillar.Y + pillar.Height + RuinsGame.PlayerRadius + 2f;
            game.SetPlayerForTest(pillar.CenterX, startY);
            Step(game, 0.5f, new RuinsInput { MoveY = -1f });
            Assert.True(game.PlayerY >= pillar.Y + pillar.Height + RuinsGame.PlayerRadius - 0.01f);
            Assert.True(game.PlayerY <= startY + 0.01f);
        }

        /// <summary>Verifies arcane bolts defeat enemies, award score and drop loot.</summary>
        [Fact]
        public void TryShoot_ShouldDefeatEnemyAndDropLoot()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1, 0f);
            Assert.True(game.TryShoot());
            Assert.Single(game.Shots);
            game.Update(0.1f, new RuinsInput());
            Assert.Equal(15, game.Score);
            Assert.NotEmpty(game.Pickups);
            Assert.NotEmpty(game.Effects.FloatingTexts);
        }

        /// <summary>Verifies the arcane bolt respects its cooldown and cycles projectile sprites.</summary>
        [Fact]
        public void TryShoot_ShouldRespectCooldown()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            HashSet<int> sprites = new HashSet<int>();
            for (int i = 0; i < 6; i++)
            {
                Assert.True(game.TryShoot());
                sprites.Add(game.Shots[game.Shots.Count - 1].SpriteIndex);
                game.Update(0.3f, new RuinsInput());
            }

            Assert.Contains(1, sprites);
            Assert.Contains(2, sprites);
            Assert.Contains(3, sprites);
            Assert.Contains(4, sprites);
            Assert.Contains(5, sprites);
        }

        /// <summary>Verifies arcane bolts are stopped by walls and obstacles.</summary>
        [Fact]
        public void Shots_ShouldBeDestroyedByObstacles()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsObstacle pillar = game.Obstacles[0];
            game.SetPlayerForTest(pillar.CenterX, pillar.Y + pillar.Height + 60f, 0f, -1f);
            Assert.True(game.TryShoot());
            StepIdle(game, 0.4f);
            Assert.Empty(game.Shots);
        }

        /// <summary>Verifies the sword hits enemies inside the swing arc and awards score.</summary>
        [Fact]
        public void SwordAttack_ShouldDamageEnemyInArcAndAwardScore()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            RuinsEnemy enemy = game.AddEnemyForTest(RuinsEnemyKind.Mushroom, 650f, 500f, 1);
            game.Update(0.02f, new RuinsInput { AttackPressed = true });
            Assert.True(game.IsAttacking);
            Assert.Equal(1, game.AttackStep);
            Assert.True(game.AttackRange > 50f);
            Assert.True(game.AttackArc > 90f);
            int frames = 0;
            while (game.Score == 0 && frames < 12)
            {
                game.Update(0.02f, new RuinsInput());
                frames++;
            }

            Assert.True(game.Score >= 15);
            Assert.True(game.ComboHits >= 1);
            Assert.True(game.Effects.ParticleCount > 0);
            Assert.NotEmpty(game.Pickups);
            Assert.False(enemy.IsAlive);
        }

        /// <summary>Verifies the sword combo chains through three distinct swings.</summary>
        [Fact]
        public void SwordAttack_ShouldChainThreeHitCombo()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(640f, 480f, 1f, 0f);
            HashSet<int> stepsSeen = new HashSet<int>();
            float maxArc = 0f;
            for (int i = 0; i < 90; i++)
            {
                bool press = i % 10 == 0;
                game.Update(0.02f, new RuinsInput { AttackPressed = press });
                if (game.IsAttacking)
                {
                    stepsSeen.Add(game.AttackStep);
                    maxArc = Math.Max(maxArc, game.AttackArc);
                }
            }

            Assert.Contains(1, stepsSeen);
            Assert.Contains(2, stepsSeen);
            Assert.Contains(3, stepsSeen);
            Assert.True(maxArc >= 170f);
        }

        /// <summary>Verifies whirlwind spends energy and damages every nearby enemy once.</summary>
        [Fact]
        public void Whirlwind_ShouldHitMultipleNearbyEnemies()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(640f, 480f, 1f, 0f);
            RuinsEnemy a = game.AddEnemyForTest(RuinsEnemyKind.Mushroom, 690f, 480f, 2);
            RuinsEnemy b = game.AddEnemyForTest(RuinsEnemyKind.Mushroom, 640f, 430f, 2);
            game.Update(0.02f, new RuinsInput { HeavyPressed = true });
            Assert.True(game.WhirlwindActive);
            Assert.True(game.Energy < RuinsGame.MaxEnergy);
            StepIdle(game, 0.5f);
            Assert.False(game.WhirlwindActive);
            Assert.False(a.IsAlive);
            Assert.False(b.IsAlive);
            Assert.True(game.Score >= 30);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        /// <summary>Verifies dash costs energy, grants invulnerability and moves quickly.</summary>
        [Fact]
        public void Dash_ShouldMovePlayerAndGrantInvulnerability()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsRoom start = game.Map.StartRoom;
            game.SetPlayerForTest(start.CenterWorldX - 40f, start.CenterWorldY);
            float startX = game.PlayerX;
            game.Update(0.016f, new RuinsInput { MoveX = 1f, DashPressed = true });
            Assert.True(game.DashActive);
            Assert.True(game.InvulnerableSeconds > 0f);
            Assert.True(game.DashCooldownRemaining > 0f);
            Assert.True(game.Energy < RuinsGame.MaxEnergy);
            StepIdle(game, 0.25f, 0.016f);
            Assert.False(game.DashActive);
            Assert.True(game.PlayerX > startX + 40f);
        }

        /// <summary>Verifies contact damage triggers invulnerability frames and repeated hits end the run.</summary>
        [Fact]
        public void EnemyContact_ShouldDamageOncePerInvulnerabilityWindowAndGameOver()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f);
            game.AddEnemy(600f, 500f, 1, 0f);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsGame.MaxHealth - 1, game.Health);
            // Immediate contact next frame is ignored thanks to invulnerability frames.
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsGame.MaxHealth - 1, game.Health);

            for (int i = 1; i < RuinsGame.MaxHealth; i++)
            {
                game.ClearEnemiesForTest();
                game.Update(1.2f, new RuinsInput());
                if (game.Screen == RuinsScreen.Playing)
                {
                    game.SetPlayerForTest(600f, 500f);
                    game.AddEnemy(600f, 500f, 1, 0f);
                    game.Update(0.016f, new RuinsInput());
                }
            }

            Assert.Equal(RuinsScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Health);
        }

        /// <summary>Verifies entering an encounter room seals it and spawns an enemy round.</summary>
        [Fact]
        public void EnteringEncounterRoom_ShouldSealRoomAndSpawnEnemies()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsRoom room = game.Map.EncounterRooms[0];
            game.SetPlayerForTest(room.CenterWorldX, room.CenterWorldY);
            game.Update(0.016f, new RuinsInput());
            Assert.True(game.RoundActive);
            Assert.Same(room, game.ActiveRoom);
            Assert.Equal(1, game.Wave);
            Assert.NotEmpty(game.PendingSpawns);
            Assert.Contains("ROUND 1/2", game.BannerText);
            Assert.Contains("Round-001", game.SoundEvents);

            StepIdle(game, 1.4f, 0.05f);
            Assert.NotEmpty(game.Enemies);
            Assert.True(game.RoundActive);
        }

        /// <summary>Verifies the active encounter room clamps the player inside until cleared.</summary>
        [Fact]
        public void ActiveRound_ShouldLockPlayerInsideEncounterRoom()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.StartRoundForTest(0);
            RuinsRoom room = game.ActiveRoom;
            Assert.NotNull(room);
            game.SetPlayerForTest(room.WorldRight - RuinsGame.PlayerRadius - 4f, room.CenterWorldY);
            for (int i = 0; i < 10; i++)
            {
                game.Update(0.016f, new RuinsInput { MoveX = 1f });
            }

            Assert.True(game.RoundActive);
            Assert.True(game.PlayerX <= room.WorldRight - RuinsGame.PlayerRadius - 1.9f);
            Assert.True(game.PlayerY >= room.WorldY && game.PlayerY <= room.WorldBottom);
        }

        /// <summary>Verifies clearing every round opens the exit portal only after the final round.</summary>
        [Fact]
        public void ClearedRounds_ShouldOpenExitAfterAllRounds()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsRoom first = game.Map.EncounterRooms[0];
            game.SetPlayerForTest(first.CenterWorldX, first.CenterWorldY);
            game.Update(0.016f, new RuinsInput());
            Assert.True(game.RoundActive);
            game.ClearEnemiesForTest();
            game.Update(0.016f, new RuinsInput());
            Assert.False(game.RoundActive);
            Assert.Equal(1, game.ClearedRounds);
            Assert.False(game.ExitOpen);
            Assert.NotEmpty(game.Pickups);
            Assert.Contains("ROUND CLEARED", game.BannerText);

            RuinsRoom second = game.Map.EncounterRooms[1];
            game.SetPlayerForTest(second.CenterWorldX, second.CenterWorldY);
            game.Update(0.016f, new RuinsInput());
            Assert.True(game.RoundActive);
            game.ClearEnemiesForTest();
            game.Update(0.016f, new RuinsInput());
            Assert.False(game.RoundActive);
            Assert.Equal(2, game.ClearedRounds);
            Assert.True(game.ExitOpen);
            Assert.Contains("EXIT PORTAL IS OPEN", game.BannerText);
            Assert.Contains("Portal-001", game.SoundEvents);
        }

        /// <summary>Verifies a sealed exit notifies the player and does not advance the dungeon.</summary>
        [Fact]
        public void SealedExit_ShouldNotAdvanceDungeon()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            Assert.False(game.ExitOpen);
            Assert.Contains("SEALED", game.BannerText);
            Assert.Contains("Cancel-001", game.SoundEvents);
        }

        /// <summary>Verifies touching the open exit clears the dungeon and advances to the next one.</summary>
        [Fact]
        public void OpenExit_ShouldCompleteDungeonAndAdvanceToNextDungeon()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.DamagePlayerForTest(2);
            game.Update(1.2f, new RuinsInput());
            Assert.Equal(RuinsGame.MaxHealth - 2, game.Health);
            int potions = game.Potions + 1;
            game.AddPickupForTest(RuinsPickupKind.Potion, game.PlayerX, game.PlayerY);
            StepIdle(game, 0.1f);
            game.ClearEnemiesForTest();
            game.OpenExitForTest();
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsScreen.DungeonClear, game.Screen);
            Assert.True(game.LastClearBonus > 0);
            Assert.True(game.Score >= game.LastClearBonus);
            Assert.Equal(2, game.Potions);

            int scoreBefore = game.Score;
            game.AdvanceDungeon();
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            Assert.Equal(2, game.DungeonNumber);
            Assert.Equal(1, game.DungeonIndex);
            Assert.Equal(0, game.ClearedRounds);
            Assert.False(game.RoundActive);
            Assert.False(game.ExitOpen);
            Assert.Equal(scoreBefore, game.Score);
            Assert.True(game.Health >= RuinsGame.MaxHealth - 1);
            Assert.Equal(2, game.Potions);
            Assert.True(game.Map.StartRoom.Contains(game.PlayerX, game.PlayerY));
        }

        /// <summary>Verifies completing the fifth dungeon shows the victory screen.</summary>
        [Fact]
        public void CompletingFinalDungeon_ShouldWinRun()
        {
            RuinsGame game = new RuinsGame();
            game.LoadDungeonForTest(4);
            Assert.Equal(5, game.DungeonNumber);
            game.OpenExitForTest();
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsScreen.Victory, game.Screen);
            Assert.True(game.Score > 0);
            Assert.Equal(game.Score, game.BestScore);
        }

        /// <summary>Verifies ranged eyes telegraph and fire hostile projectiles.</summary>
        [Fact]
        public void EyeEnemy_ShouldTelegraphAndFireHostileProjectile()
        {
            RuinsGame game = new RuinsGame();
            game.LoadDungeonForTest(2);
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f);
            RuinsEnemy eye = game.AddEnemyForTest(RuinsEnemyKind.Eye, 700f, 500f);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsEnemyState.Windup, eye.State);
            Assert.True(eye.IsTelegraphing);
            StepIdle(game, 0.5f, 0.05f);
            Assert.Contains(game.Shots, s => s.Hostile && s.SpriteIndex == 7);
        }

        /// <summary>Verifies mushrooms telegraph and lunge at nearby targets.</summary>
        [Fact]
        public void MushroomEnemy_ShouldTelegraphAndLunge()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f);
            RuinsEnemy mushroom = game.AddEnemyForTest(RuinsEnemyKind.Mushroom, 650f, 500f);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsEnemyState.Windup, mushroom.State);
            bool sawAttack = false;
            for (int i = 0; i < 30; i++)
            {
                game.Update(0.02f, new RuinsInput());
                sawAttack |= mushroom.State == RuinsEnemyState.Attack;
            }

            Assert.True(sawAttack);
        }

        /// <summary>Verifies bats chase and move quickly through the room.</summary>
        [Fact]
        public void BatEnemy_ShouldChasePlayerDynamically()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(640f, 480f);
            RuinsEnemy bat = game.AddEnemyForTest(RuinsEnemyKind.Bat, 760f, 480f);
            StepIdle(game, 0.4f);
            float moved = Math.Abs(bat.X - 760f) + Math.Abs(bat.Y - 480f);
            Assert.True(moved > 20f);
            Assert.True(bat.IsAlive);
            Assert.NotEqual(RuinsEnemyState.Dead, bat.State);
        }

        /// <summary>Verifies slimes hop and split into two small slimes when defeated.</summary>
        [Fact]
        public void SlimeEnemy_ShouldHopAndSplitIntoSmallSlimes()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemyForTest(RuinsEnemyKind.Slime, 700f, 500f, 1);
            Assert.True(game.TryShoot());
            game.Update(0.1f, new RuinsInput());
            Assert.Equal(25, game.Score);
            Assert.Equal(2, game.Enemies.Count(e => e.IsSmall && e.Kind == RuinsEnemyKind.Slime));
            game.Update(0.016f, new RuinsInput());
            RuinsEnemy small = game.Enemies.First(e => e.IsSmall);
            Assert.False(small.CanSplit);
            small.InvulnerableTimer = 0f;
            Assert.True(game.DamageEnemyForTest(small, 1));
            game.Update(0.016f, new RuinsInput());
            Assert.Single(game.Enemies.Where(e => e.IsSmall));
        }

        /// <summary>Verifies the boss transitions through three phases and its defeat opens the final exit.</summary>
        [Fact]
        public void Boss_ShouldChangePhasesAndUnlockFinalExitWhenDefeated()
        {
            RuinsGame game = new RuinsGame();
            game.LoadDungeonForTest(4);
            game.StartRoundForTest(2);
            Assert.True(game.RoundActive);
            RuinsRoom room = game.ActiveRoom;
            Assert.NotNull(room);
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(room.CenterWorldX - 70f, room.CenterWorldY);
            RuinsEnemy boss = game.AddEnemyForTest(RuinsEnemyKind.Boss, room.CenterWorldX, room.CenterWorldY, 100);
            Assert.Same(boss, game.Boss);

            game.Update(0.016f, new RuinsInput());
            Assert.Equal(1, boss.BossPhase);
            Assert.True(game.DamageEnemyForTest(boss, 40));
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(2, boss.BossPhase);
            Assert.Contains("PHASE 2", game.BannerText);
            Assert.True(game.DamageEnemyForTest(boss, 30));
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(3, boss.BossPhase);
            Assert.Contains("ENRAGED", game.BannerText);

            Assert.True(game.DamageEnemyForTest(boss, 999));
            Assert.True(game.HitstopRemaining > 0f);
            StepIdle(game, 0.3f, 0.016f);
            Assert.Null(game.Boss);
            Assert.True(game.ExitOpen);
            Assert.Equal(3, game.ClearedRounds);
            Assert.Contains("EXIT PORTAL IS OPEN", game.BannerText);
            Assert.True(game.Score >= 500);
            Assert.NotEmpty(game.Pickups);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        /// <summary>Verifies coins, hearts and potions magnetize to the player and apply their effects.</summary>
        [Fact]
        public void Pickups_ShouldMagnetizeAndApplyEffects()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.ClearPickupsForTest();
            game.DamagePlayerForTest(2);
            game.SetPlayerForTest(640f, 480f);
            game.AddPickupForTest(RuinsPickupKind.Coin, 700f, 480f);
            game.AddPickupForTest(RuinsPickupKind.Heart, 660f, 500f);
            game.AddPickupForTest(RuinsPickupKind.Potion, 600f, 500f);
            StepIdle(game, 1.5f, 0.05f);
            Assert.Empty(game.Pickups);
            Assert.Equal(10, game.Score);
            Assert.Equal(RuinsGame.MaxHealth - 1, game.Health);
            Assert.Equal(2, game.Potions);
        }

        /// <summary>Verifies potions heal and cannot be used at full health or with none left.</summary>
        [Fact]
        public void Potion_ShouldHealOnlyWhenInjured()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            Assert.False(game.UsePotion());
            game.DamagePlayerForTest(3);
            Assert.Equal(RuinsGame.MaxHealth - 3, game.Health);
            Assert.True(game.UsePotion());
            Assert.Equal(RuinsGame.MaxHealth - 1, game.Health);
            Assert.Equal(0, game.Potions);
            Assert.False(game.UsePotion());
        }

        /// <summary>Verifies destructible props break and drop their configured loot.</summary>
        [Fact]
        public void Breakables_ShouldTakeDamageBreakAndDropLoot()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.ClearPickupsForTest();
            RuinsBreakable breakable = game.Breakables[0];
            Assert.True(breakable.Alive);
            Assert.Equal(2, breakable.Health);
            Assert.True(game.HitBreakableForTest(breakable, 1));
            Assert.True(breakable.Alive);
            Assert.Equal(1, breakable.Health);
            Assert.True(game.HitBreakableForTest(breakable, 1));
            Assert.False(breakable.Alive);
            Assert.Equal(0, breakable.Health);
            Assert.True(game.Score >= breakable.ScoreValue);
            Assert.Contains(game.Pickups, p => p.Kind == RuinsPickupKind.Heart);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        /// <summary>Verifies the effects facade emits particles and floating text on the ALIS ParticleSystem.</summary>
        [Fact]
        public void Effects_ShouldEmitParticlesAndFloatingText()
        {
            RuinsGame game = new RuinsGame();
            RuinsEffects effects = game.Effects;
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);
            Assert.IsType<ParticleSystem>(effects.Particles);
            Color accent = new Color(120, 236, 190, 255);
            effects.HitSpark(100f, 100f, 35f, 1.2f, accent);
            effects.SlashArc(100f, 100f, 0f, 120f, accent);
            effects.Dust(100f, 100f);
            effects.DashTrail(100f, 100f, 1f, 0f, accent);
            effects.DeathBurst(100f, 100f, accent, 1.5f);
            effects.Shockwave(100f, 100f, 60f, accent);
            effects.PortalSparkle(100f, 100f, accent, 1f);
            effects.AmbientMote(100f, 100f, accent);
            effects.FloatingText(100f, 100f, "TEST", accent);
            Assert.True(effects.ParticleCount > 10);
            Assert.Single(effects.FloatingTexts);
            effects.Update(0.2f);
            Assert.True(effects.ParticleCount > 0);
            effects.Update(3f);
            Assert.Empty(effects.FloatingTexts);
        }

        /// <summary>Verifies pause, resume, menus and invalid transitions behave correctly.</summary>
        [Fact]
        public void MenusPauseAndTransitions_ShouldWork()
        {
            RuinsGame game = new RuinsGame();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
            Assert.Contains("Enter Dungeon", game.MainMenu.Items);
            Assert.Contains("Descend Deeper", game.DungeonClearMenu.Items);
            game.AdvanceDungeon();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
            game.StartGame();
            game.Pause();
            Assert.Equal(RuinsScreen.Paused, game.Screen);
            float before = game.Elapsed;
            game.Update(1f, new RuinsInput { MoveX = 1f });
            Assert.Equal(before, game.Elapsed);
            game.Resume();
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            game.Pause();
            game.ReturnToMenu();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
        }

        /// <summary>Verifies every screen renders without throwing, including the F3 debug overlay.</summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenAndDebugOverlay()
        {
            RuinsDirector director = new RuinsDirector();
            RuinsGame game = director.Game;

            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsRoom room = game.Map.StartRoom;
            game.AddEnemyForTest(RuinsEnemyKind.Mushroom, room.CenterWorldX + 50f, room.CenterWorldY, 2);
            game.AddEnemyForTest(RuinsEnemyKind.Bat, room.CenterWorldX - 50f, room.CenterWorldY, 1);
            game.AddEnemyForTest(RuinsEnemyKind.Eye, room.CenterWorldX, room.CenterWorldY + 60f, 2);
            game.AddEnemyForTest(RuinsEnemyKind.Slime, room.CenterWorldX, room.CenterWorldY - 60f, 2);
            game.AddEnemyForTest(RuinsEnemyKind.Boss, room.CenterWorldX + 70f, room.CenterWorldY + 40f, 20);
            game.AddEnemyForTest(RuinsEnemyKind.Slime, room.CenterWorldX - 70f, room.CenterWorldY - 40f, 1);
            game.AddPickupForTest(RuinsPickupKind.Coin, room.CenterWorldX + 30f, room.CenterWorldY);
            game.Update(0.02f, new RuinsInput { AttackPressed = true });

            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            director.DebugOverlay = true;
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            director.DebugOverlay = false;

            game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Resume();

            game.OpenExitForTest();
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsScreen.DungeonClear, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.AdvanceDungeon();
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.DamagePlayerForTest(99);
            Assert.Equal(RuinsScreen.GameOver, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.LoadDungeonForTest(4);
            game.OpenExitForTest();
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, new RuinsInput());
            Assert.Equal(RuinsScreen.Victory, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
        }

        /// <summary>Verifies director renders loaded backgrounds, sprite frames, HUD icons and the F1 help codex.</summary>
        [Fact]
        public void Director_ShouldRenderLoadedArtAndHelpOverlay()
        {
            _ = typeof(RuinsGame).Assembly;
            RuinsDirector director = new RuinsDirector();
            director.StartForTest();
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.Contains(ui.Images, image => image.Image.Width == 1024 && image.Image.Height == 768);
            Assert.True(ui.Images.Count >= 14);
            Assert.All(ui.Images, image => Assert.NotNull(image.Image));

            director.Game.StartGame();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Images.Count > 80);
            Assert.All(ui.Images, image => Assert.NotNull(image.Image));
            Assert.Contains(ui.Images, image => image.SourceWidth == 16f && image.SourceHeight == 16f);
            Assert.Contains(ui.Images, image => image.SourceWidth == 32f && image.SourceHeight == 32f);

            director.HelpOverlay = true;
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Images.Count > 100);
            Assert.All(ui.Images, image => Assert.NotNull(image.Image));
            Assert.Contains(ui.Texts, text => text.Text == "INPUT GUIDE & ASSET CODEX");
            director.HelpOverlay = false;
        }

        /// <summary>Verifies every referenced sprite, tile, decoration and sound exists in the embedded asset pack.</summary>
        [Fact]
        public void Assets_ShouldContainAllReferencedResourcesInEmbeddedPack()
        {
            using Stream archiveStream = typeof(RuinsGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(archiveStream);
            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string full = entry.FullName.Replace('\\', '/');
                names.Add(full);
                names.Add(entry.Name);
            }

            void Require(string resource)
            {
                string fileName = Path.GetFileName(resource);
                Assert.True(names.Contains(resource) || names.Contains(fileName), "Missing asset: " + resource);
            }

            foreach (RuinsDungeonDef def in RuinsDungeonCatalog.All)
            {
                Require(def.FloorResource);
                Require(def.WallResource);
                foreach (string decor in def.DecorPool)
                {
                    Require(decor);
                }
            }

            Require("Sprites/Players/Blacksmith-001/Blacksmith-001.bmp");
            Require("Sprites/Enemys/Mushroom-001.bmp");
            Require("Sprites/Pets/Bat-001/Bat-001.bmp");
            Require("Sprites/Pets/Eye-001/Eye-001.bmp");
            Require("Sprites/Pets/Slime-001/Slime-001.bmp");
            Require("Sprites/Pets/Slime-002/Slime-002.bmp");
            Require("Sprites/Weapons/Sword-001.bmp");
            Require("Sprites/Items/Coin-001.bmp");
            Require("Sprites/Items/Heart-001.bmp");
            Require("Sprites/Items/Potion-001.bmp");
            Require("Sprites/Decoration/Start-001.bmp");
            Require("Sprites/Decoration/Start-002.bmp");
            Require("Sprites/Decoration/Barrel-001.bmp");
            Require("Sprites/Decoration/Vase-001.bmp");
            Require("Sprites/Background/Frame001.bmp");
            Require("Sprites/Background/Frame002.bmp");
            for (int i = 1; i <= 7; i++)
            {
                Require("Sprites/Bullets/Bullet-00" + i + ".bmp");
            }

            foreach (string sound in RuinsAssetCatalog.Sounds)
            {
                Require(sound);
            }
        }

        /// <summary>Verifies the catalog covers every embedded asset exactly once.</summary>
        [Fact]
        public void AssetCatalog_ShouldCoverEveryEmbeddedFileExactlyOnce()
        {
            Assert.Equal(RuinsAssetCatalog.AllImageResources.Length,
                RuinsAssetCatalog.AllImageResources.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(RuinsAssetCatalog.Sounds.Length,
                RuinsAssetCatalog.Sounds.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(232, RuinsAssetCatalog.AllImageResources.Length);
            Assert.Equal(16, RuinsAssetCatalog.Sounds.Length);

            using Stream archiveStream = typeof(RuinsGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(archiveStream);
            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            List<string> embedded = archive.Entries
                .Where(entry => !string.IsNullOrEmpty(entry.Name))
                .Select(entry => entry.FullName.Replace('\\', '/'))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            List<string> catalog = RuinsAssetCatalog.AllImageResources
                .Concat(RuinsAssetCatalog.Sounds)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            Assert.Equal(embedded, catalog);
        }

        /// <summary>Verifies every catalog sprite decodes through AssetRegistry, including RLE8 backgrounds and walls.</summary>
        [Fact]
        public void Assets_ShouldDecodeAllCatalogImagesThroughAssetRegistry()
        {
            _ = typeof(RuinsGame).Assembly;
            foreach (string resource in RuinsAssetCatalog.AllImageResources)
            {
                Image image = Image.LoadImageFromResources(resource);
                Assert.NotNull(image);
                Assert.True(image.Width > 0, resource);
                Assert.True(image.Height > 0, resource);
                Assert.Equal(image.Width * image.Height * 4, image.Data.Length);
                Assert.True(image.Data.Length >= 4);
            }

            Image menuBackground = Image.LoadImageFromResources("Sprites/Background/Frame001.bmp");
            Assert.Equal(1024, menuBackground.Width);
            Assert.Equal(768, menuBackground.Height);
            Assert.True(menuBackground.Data.Length > 3_000_000);
            Assert.True(menuBackground.Data.Where((value, index) => index % 4 == 0).Any(value => value > 0));

            Image wall = Image.LoadImageFromResources("Sprites/Board/Wall/Wall-002.bmp");
            Assert.Equal(32, wall.Width);
            Assert.Equal(32, wall.Height);
        }
    }
}
