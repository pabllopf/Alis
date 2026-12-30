// --------------------------------------------------------------------------
//  File:TowerDefenseTests.cs
//  Alis: Tower Defense - Last Bastion - gameplay, navigation, economy, UI and asset tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.TowerDefense.Test
{
    /// <summary>
    ///     Comprehensive deterministic tests for LAST BASTION covering grid/terrain, A* pathfinding,
    ///     build validation, economy, upgrades/selling, targeting, damage resistance, every tower
    ///     and enemy archetype, wave flow, game speed, audio mixer, effects, UI rendering and assets.
    /// </summary>
    public class TowerDefenseTests
    {
        /// <summary>
        /// News the sandbox
        /// </summary>
        /// <returns>The game</returns>
        private static TowerGame NewSandbox()
        {
            TowerGame game = new TowerGame();
            game.StartGame();
            game.SetWavePrepForTest(999f);
            return game;
        }

        /// <summary>
        /// Steps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void Step(TowerGame game, float seconds, float dt = 0.05f)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                game.Update(dt);
                if (game.Screen != TowerScreen.Playing)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Makes the target using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="health">The health</param>
        /// <param name="progress">The progress</param>
        /// <returns>The enemy entity</returns>
        private static EnemyEntity MakeTarget(TowerGame game, EnemyKind kind, int id, float x, float y,
            float health = 100f, float progress = 0f)
        {
            EnemyDef def = EnemyCatalog.Get(kind);
            return new EnemyEntity
            {
                Id = id,
                Kind = kind,
                X = x,
                Y = y,
                Health = health,
                MaxHealth = Math.Max(health, def.MaxHealth),
                BaseSpeed = def.MoveSpeed,
                Radius = def.Radius,
                IsFlying = def.IsFlying,
                State = EnemyState.Walking,
                RouteProgress = progress
            };
        }

        // ------------------------------------------------------------------
        // Catalogs
        // ------------------------------------------------------------------

        /// <summary>Verifies tower, enemy and wave catalogs expose the complete campaign data.</summary>
        [Fact]
        public void Catalogs_ShouldExposeFiveTowersSevenEnemiesAndTenWaves()
        {
            Assert.Equal(5, TowerCatalog.Count);
            Assert.Equal(5, TowerCatalog.All.Select(t => t.Kind).Distinct().Count());
            Assert.Equal(7, EnemyCatalog.Count);
            Assert.Equal(7, EnemyCatalog.All.Select(e => e.Kind).Distinct().Count());
            Assert.Equal(10, WaveCatalog.Count);

            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                TowerDef def = TowerCatalog.Get(kind);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.True(def.Cost > 0);
                Assert.True(def.UpgradeCost2 > 0 && def.UpgradeCost3 > 0);
                TowerStats l1 = TowerCatalog.GetStats(kind, 1);
                TowerStats l2 = TowerCatalog.GetStats(kind, 2);
                TowerStats l3 = TowerCatalog.GetStats(kind, 3);
                Assert.True(l2.Damage > l1.Damage);
                Assert.True(l3.Damage > l2.Damage);
                Assert.True(l2.Range > l1.Range);
                Assert.True(l3.Range > l2.Range);
                Assert.True(l2.FireInterval <= l1.FireInterval);
                Assert.True(l3.FireInterval <= l2.FireInterval);
                Assert.True(def.Cost < def.Cost + def.UpgradeCost2 + def.UpgradeCost3);
                Assert.True(l1.Damage > 0f && l1.Range > 0f && l1.FireInterval > 0f);
            }

            Assert.False(TowerCatalog.Get(TowerKind.Cannon).CanTargetAir);
            Assert.True(TowerCatalog.Get(TowerKind.Archer).CanTargetAir);
            Assert.True(TowerCatalog.Get(TowerKind.Magic).CanTargetAir);
            Assert.True(TowerCatalog.Get(TowerKind.Ice).CanTargetAir);
            Assert.True(TowerCatalog.Get(TowerKind.Lightning).CanTargetAir);
            Assert.True(TowerCatalog.GetStats(TowerKind.Ice, 1).SlowFactor > 0f);
            Assert.Equal(3, TowerCatalog.GetStats(TowerKind.Lightning, 1).ChainTargets);
            Assert.Equal(5, TowerCatalog.GetStats(TowerKind.Lightning, 3).ChainTargets);
            Assert.True(TowerCatalog.GetStats(TowerKind.Cannon, 3).SplashRadius >
                        TowerCatalog.GetStats(TowerKind.Cannon, 1).SplashRadius);

            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                EnemyDef def = EnemyCatalog.Get(kind);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.True(def.MaxHealth > 0f);
                Assert.True(def.MoveSpeed > 0f);
                Assert.True(def.Reward > 0);
                Assert.True(def.BaseDamage > 0);
                Assert.True(def.Radius > 0f);
                Assert.False(string.IsNullOrWhiteSpace(def.SpriteResource));
            }

            Assert.True(EnemyCatalog.Get(EnemyKind.FlyingBat).IsFlying);
            Assert.True(EnemyCatalog.Get(EnemyKind.Boss).IsBoss);
            Assert.True(EnemyCatalog.Get(EnemyKind.Tank).LightProjectileResist > 0.2f);
            Assert.True(EnemyCatalog.Get(EnemyKind.Tank).PhysicalArmor > 0.4f);
            Assert.True(EnemyCatalog.Get(EnemyKind.DarkMage).MagicResist > 0.4f);
            Assert.True(EnemyCatalog.Get(EnemyKind.Boss).MaxHealth > EnemyCatalog.Get(EnemyKind.Tank).MaxHealth);
            Assert.True(EnemyCatalog.Get(EnemyKind.Runner).MoveSpeed > EnemyCatalog.Get(EnemyKind.Orc).MoveSpeed);

            Assert.Equal(6, WaveCatalog.Get(0).TotalEnemies);
            Assert.All(WaveCatalog.Get(0).Groups, g => Assert.Equal(EnemyKind.Goblin, g.Kind));
            Assert.True(WaveCatalog.Get(4).HasBoss);
            Assert.True(WaveCatalog.Get(9).HasBoss);
            Assert.True(WaveCatalog.Get(9).TotalEnemies > WaveCatalog.Get(0).TotalEnemies);
            Assert.True(WaveCatalog.Get(9).HealthMultiplier > WaveCatalog.Get(0).HealthMultiplier);
            HashSet<EnemyKind> allKinds = new HashSet<EnemyKind>();
            for (int i = 0; i < WaveCatalog.Count; i++)
            {
                WaveDef wave = WaveCatalog.Get(i);
                Assert.Equal(i + 1, wave.Number);
                Assert.NotEmpty(wave.Groups);
                Assert.True(wave.CompletionBonus > 0);
                Assert.True(wave.PreparationSeconds > 0f);
                foreach (WaveEnemyGroup group in wave.Groups)
                {
                    Assert.True(group.Count > 0);
                    Assert.True(group.Interval > 0f);
                    Assert.InRange(group.SpawnPoint, 0, 1);
                    allKinds.Add(group.Kind);
                }
            }

            Assert.Equal(7, allKinds.Count);
        }

        // ------------------------------------------------------------------
        // Grid and pathfinding
        // ------------------------------------------------------------------

        /// <summary>Verifies grid cell terrain, metadata, occupancy and bridge flags.</summary>
        [Fact]
        public void GridMap_ShouldExposeAllTerrainTypesAndOccupancyMetadata()
        {
            TowerGridMap map = new TowerGridMap();
            Assert.Equal(32, map.Columns);
            Assert.Equal(13, map.Rows);
            Assert.Equal(20f, map.TileSize);
            Assert.Equal(640f, map.Width);
            Assert.Equal(260f, map.Height);

            HashSet<TileTerrain> terrains = new HashSet<TileTerrain>();
            int buildable = 0;
            int bridgeCount = 0;
            for (int y = 0; y < map.Rows; y++)
            {
                for (int x = 0; x < map.Columns; x++)
                {
                    GridCell cell = map.Cells[x, y];
                    Assert.NotNull(cell);
                    Assert.Equal(x, cell.X);
                    Assert.Equal(y, cell.Y);
                    terrains.Add(cell.Terrain);
                    if (cell.Terrain == TileTerrain.Buildable)
                    {
                        buildable++;
                        Assert.True(cell.IsBuildable);
                        Assert.False(cell.NavigationBlocked);
                        Assert.False(cell.Occupied);
                        Assert.Equal(-1, cell.TowerId);
                    }

                    if (cell.IsBridge)
                    {
                        bridgeCount++;
                        Assert.Equal(TileTerrain.Path, cell.Terrain);
                    }
                }
            }

            foreach (TileTerrain terrain in Enum.GetValues(typeof(TileTerrain)))
            {
                Assert.Contains(terrain, terrains);
            }

            Assert.True(buildable >= 50);
            Assert.True(bridgeCount >= 2);
            Assert.Equal(2, map.SpawnPoints.Count);
            Assert.Equal(new GridPoint(0, 3), map.SpawnPoints[0]);
            Assert.Equal(new GridPoint(17, 0), map.SpawnPoints[1]);
            Assert.True(map.Cells[0, 3].IsSpawn);
            Assert.True(map.Cells[17, 0].IsSpawn);
            Assert.Equal(TileTerrain.Path, map.Cells[0, 3].Terrain);
            Assert.Equal(16, map.BaseCells.Count);
            Assert.Equal(24, map.BaseEntrance.X);
            Assert.Equal(7, map.BaseEntrance.Y);
            Assert.Equal(TileTerrain.Path, map.GetCell(map.BaseEntrance.X, map.BaseEntrance.Y).Terrain);
            Assert.True(map.BaseWidth > 0f && map.BaseHeight > 0f);
            Assert.True(map.BaseCenterX > map.BaseLeft && map.BaseCenterY > map.BaseTop);
            Assert.NotEmpty(map.Decorations);
            Assert.Contains(map.Decorations, d => d.Tag == "tree");
            Assert.Contains(map.Decorations, d => d.Tag == "rock");
            Assert.Contains(map.Decorations, d => d.Tag == "flower" || d.Tag == "bush");

            Assert.True(map.WorldToCell(map.CellCenterX(7), map.CellCenterY(5), out int cx, out int cy));
            Assert.Equal(7, cx);
            Assert.Equal(5, cy);
            Assert.False(map.WorldToCell(-1f, 0f, out _, out _));
            Assert.Equal(map.CellCenter(4, 4), map.CellCenter(4, 4));

            int version = map.NavigationVersion;
            Assert.True(map.PlaceTower(16, 3, 42));
            Assert.True(map.Cells[16, 3].Occupied);
            Assert.Equal(42, map.Cells[16, 3].TowerId);
            Assert.False(map.Cells[16, 3].IsWalkable);
            Assert.True(map.NavigationVersion > version);
            Assert.False(map.PlaceTower(16, 3, 43));
            Assert.True(map.RemoveTower(17, 3) == false);
            Assert.True(map.RemoveTower(16, 3, 42));
            Assert.False(map.Cells[16, 3].Occupied);
            Assert.True(map.Cells[16, 3].IsWalkable);
        }

        /// <summary>Verifies A* connects both spawns, avoids blocked cells and updates when towers occupy cells.</summary>
        [Fact]
        public void Pathfinding_ShouldConnectSpawnsRespectBlockingAndRecalculate()
        {
            TowerGridMap map = new TowerGridMap();
            for (int s = 0; s < map.SpawnPoints.Count; s++)
            {
                GridPoint spawn = map.SpawnPoints[s];
                List<GridPoint> path = map.FindPathCells(spawn.X, spawn.Y, map.BaseEntrance.X, map.BaseEntrance.Y);
                Assert.NotEmpty(path);
                Assert.Equal(spawn, path[0]);
                Assert.Equal(map.BaseEntrance, path[path.Count - 1]);
                foreach (GridPoint p in path)
                {
                    GridCell cell = map.GetCell(p.X, p.Y);
                    Assert.NotNull(cell);
                    Assert.True(cell.IsWalkable);
                    Assert.True(cell.Terrain == TileTerrain.Path || cell.Terrain == TileTerrain.Buildable);
                }

                List<Vector2F> world = map.FindPathToBaseWorld(spawn.X, spawn.Y);
                Assert.True(world.Count >= 2);
                Assert.True(map.IsWalkableWorld(world[world.Count - 1].X, world[world.Count - 1].Y));
            }

            // The north pass has a two-cell buildable gate at (16,3) and (17,3).
            Assert.True(map.CanAllSpawnsReachBase());
            Assert.True(map.CanAllSpawnsReachBase(16, 3));
            Assert.True(map.CanAllSpawnsReachBase(17, 3));
            List<GridPoint> viaOtherGate = map.FindPathCells(17, 0, map.BaseEntrance.X, map.BaseEntrance.Y, 16, 3);
            Assert.NotEmpty(viaOtherGate);
            Assert.Contains(new GridPoint(17, 3), viaOtherGate);
            List<GridPoint> viaFirstGate = map.FindPathCells(17, 0, map.BaseEntrance.X, map.BaseEntrance.Y, 17, 3);
            Assert.NotEmpty(viaFirstGate);
            Assert.Contains(new GridPoint(16, 3), viaFirstGate);

            Assert.True(map.PlaceTower(16, 3, 1));
            Assert.True(map.CanAllSpawnsReachBase());
            List<GridPoint> afterOne = map.FindPathCells(17, 0, map.BaseEntrance.X, map.BaseEntrance.Y);
            Assert.NotEmpty(afterOne);
            Assert.DoesNotContain(new GridPoint(16, 3), afterOne);
            Assert.True(map.PlaceTower(17, 3, 2));
            Assert.False(map.CanAllSpawnsReachBase());
            Assert.Empty(map.FindPathCells(17, 0, map.BaseEntrance.X, map.BaseEntrance.Y));
            Assert.NotEmpty(map.FindPathCells(map.SpawnPoints[0].X, map.SpawnPoints[0].Y, map.BaseEntrance.X,
                map.BaseEntrance.Y));

            Assert.True(map.RemoveTower(17, 3, 2));
            Assert.True(map.CanAllSpawnsReachBase());
            Assert.NotEmpty(map.FindPathCells(17, 0, map.BaseEntrance.X, map.BaseEntrance.Y));
            Assert.True(TowerPathfinder.PathCost(map,
                map.FindPathCells(0, 3, map.BaseEntrance.X, map.BaseEntrance.Y)) > 0f);
            Assert.False(map.GetTraversalCost(-1, 0) > 0f);
        }

        // ------------------------------------------------------------------
        // Building, economy, upgrades and selling
        // ------------------------------------------------------------------

        /// <summary>Verifies terrain, occupancy, gold and route validation rules.</summary>
        [Fact]
        public void Building_ShouldValidateTerrainOccupancyGoldAndRoute()
        {
            TowerGame game = NewSandbox();
            Assert.Equal(300, game.Gold);

            Assert.Equal(BuildBlockReason.OutOfBounds, game.EvaluateBuild(TowerKind.Archer, -1, 3).Reason);
            Assert.Equal(BuildBlockReason.OutOfBounds, game.EvaluateBuild(TowerKind.Archer, 32, 3).Reason);
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 5, 6).Reason); // path
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 10, 5).Reason); // water
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 27, 2).Reason); // rock
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 0, 0).Reason); // blocked
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 26, 6).Reason); // base
            Assert.Equal(BuildBlockReason.InvalidTerrain, game.EvaluateBuild(TowerKind.Archer, 2, 5).Reason); // grass

            BuildValidation valid = game.EvaluateBuild(TowerKind.Archer, 7, 5);
            Assert.True(valid.Valid);
            Assert.Equal(TowerKind.Archer, TowerCatalog.Get(TowerKind.Archer).Kind);
            Assert.Equal(70, valid.Cost);
            Assert.True(valid.CanAfford);
            Assert.True(game.TryBuildTower(TowerKind.Archer, 7, 5));
            Assert.Equal(230, game.Gold);
            Assert.Single(game.Towers);
            Assert.True(game.Map.GetCell(7, 5).Occupied);
            Assert.Same(game.Towers[0], game.SelectedTower);
            Assert.Null(game.SelectedBuildKind);
            Assert.Equal(1, game.TowersBuilt);
            Assert.Contains("sfx_build", game.SoundEvents);

            Assert.Equal(BuildBlockReason.Occupied, game.EvaluateBuild(TowerKind.Cannon, 7, 5).Reason);
            Assert.False(game.TryBuildTower(TowerKind.Cannon, 7, 5));
            Assert.Equal(230, game.Gold);

            // Occupied buildable gate cells cannot disconnect the north spawn until both are blocked.
            game.GrantGoldForTest(1000);
            Assert.True(game.TryBuildTower(TowerKind.Archer, 16, 3));
            BuildValidation blocksRoute = game.EvaluateBuild(TowerKind.Archer, 17, 3);
            Assert.False(blocksRoute.Valid);
            Assert.Equal(BuildBlockReason.WouldBlockPath, blocksRoute.Reason);
            Assert.Contains("ROUTE", blocksRoute.Message);
            int goldBefore = game.Gold;
            Assert.False(game.TryBuildTower(TowerKind.Archer, 17, 3));
            Assert.Equal(goldBefore, game.Gold);
            Assert.False(game.Map.GetCell(17, 3).Occupied);
            Assert.Contains("ROUTE", game.NoticeText);
            Assert.Contains("sfx_ui_deny", game.SoundEvents);

            // Selling the first gate tower reopens a valid placement on the other gate cell.
            while (game.SelectedTower != null && game.SelectedTower.CellX != 16)
            {
                game.DeselectTower();
                game.SelectTowerAtCell(16, 3);
            }

            game.SelectTowerAtCell(16, 3);
            Assert.True(game.SellSelectedTower() > 0);
            Assert.Equal(BuildBlockReason.None, game.EvaluateBuild(TowerKind.Archer, 17, 3).Reason);

            // Insufficient gold feedback.
            game.SetGoldForTest(10);
            BuildValidation poor = game.EvaluateBuild(TowerKind.Cannon, 8, 5);
            Assert.Equal(BuildBlockReason.InsufficientGold, poor.Reason);
            Assert.False(poor.CanAfford);
            Assert.False(game.SelectBuild(TowerKind.Archer));
            Assert.Contains("NOT ENOUGH GOLD", game.NoticeText);
            Assert.Equal(10, game.Gold);
            Assert.False(game.TryBuildTower(TowerKind.Archer, 8, 5));
            Assert.Equal(10, game.Gold);
        }

        /// <summary>Verifies towers cannot be built on cells occupied by ground enemies.</summary>
        [Fact]
        public void Building_ShouldRejectCellWithGroundEnemy()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            float cx = game.Map.CellCenterX(16);
            float cy = game.Map.CellCenterY(3);
            EnemyEntity enemy = game.SpawnEnemyAtForTest(EnemyKind.Goblin, cx, cy);
            Assert.True(enemy.IsAlive);
            BuildValidation validation = game.EvaluateBuild(TowerKind.Archer, 16, 3);
            Assert.False(validation.Valid);
            Assert.Equal(BuildBlockReason.Occupied, validation.Reason);
            Assert.Contains("ENEMY", validation.Message);
            int gold = game.Gold;
            Assert.False(game.TryBuildTower(TowerKind.Archer, 16, 3));
            Assert.Equal(gold, game.Gold);
            Assert.Empty(game.Towers);
        }

        /// <summary>Verifies gold accounting, no-negative rule and tower upgrade/sell economics.</summary>
        [Fact]
        public void EconomyUpgradeAndSell_ShouldRespectCostsRefundsAndMaxLevel()
        {
            TowerGame game = NewSandbox();
            Assert.Equal(300, game.Gold);
            Assert.Equal(0, game.GoldEarned);
            Assert.Equal(0, game.GoldSpent);
            Assert.False(game.TrySpendGold(301));
            Assert.Equal(300, game.Gold);
            game.AddGold(50);
            Assert.Equal(350, game.Gold);
            Assert.Equal(50, game.GoldEarned);
            Assert.True(game.TrySpendGold(70));
            Assert.Equal(280, game.Gold);
            Assert.Equal(70, game.GoldSpent);
            game.AddGold(-20);
            Assert.Equal(280, game.Gold);

            game.SetGoldForTest(1000);
            Assert.True(game.TryBuildTower(TowerKind.Archer, 7, 5));
            TowerEntity tower = game.SelectedTower;
            Assert.NotNull(tower);
            Assert.Equal(1, tower.Level);
            Assert.Equal(70, tower.TotalInvested);
            Assert.Equal(9f, tower.Stats.Damage, 1);
            float damage1 = tower.Stats.Damage;
            float range1 = tower.Stats.Range;

            Assert.Equal(90, tower.UpgradeCost);
            Assert.True(game.UpgradeSelectedTower());
            Assert.Equal(2, tower.Level);
            Assert.Equal(160, tower.TotalInvested);
            Assert.True(tower.Stats.Damage > damage1);
            Assert.True(tower.Stats.Range > range1);
            Assert.Equal(1, game.TowersUpgraded);
            Assert.Contains("sfx_upgrade", game.SoundEvents);
            Assert.True(tower.UpgradeFlashTimer > 0f);
            Assert.True(game.Effects.ParticleCount > 0);

            Assert.Equal(150, tower.UpgradeCost);
            Assert.True(game.UpgradeSelectedTower());
            Assert.Equal(3, tower.Level);
            Assert.Equal(310, tower.TotalInvested);
            Assert.True(tower.IsMaxLevel);
            float damage3 = tower.Stats.Damage;
            int goldBeforeMax = game.Gold;
            Assert.False(game.UpgradeSelectedTower());
            Assert.Equal(goldBeforeMax, game.Gold);
            Assert.Equal(3, tower.Level);
            Assert.True(damage3 > damage1);

            int expectedRefund = (int) Math.Floor(310 * game.SellRefundRatio);
            Assert.Equal(expectedRefund, game.GetSellValue(tower));
            int goldBeforeSell = game.Gold;
            int refund = game.SellSelectedTower();
            Assert.Equal(expectedRefund, refund);
            Assert.Equal(goldBeforeSell + refund, game.Gold);
            Assert.Null(game.SelectedTower);
            Assert.Empty(game.Towers);
            Assert.False(game.Map.GetCell(7, 5).Occupied);
            Assert.Equal(1, game.TowersSold);
            Assert.Equal(0, game.SellSelectedTower());

            // Configurable sell ratio and insufficient upgrade funds.
            game.SellRefundRatio = 0.5f;
            game.SetGoldForTest(1000);
            Assert.True(game.TryBuildTower(TowerKind.Ice, 8, 5));
            TowerEntity ice = game.SelectedTower;
            game.SetGoldForTest(50);
            Assert.False(game.UpgradeSelectedTower());
            Assert.Equal(1, ice.Level);
            Assert.Equal(50, game.Gold);
            game.SetGoldForTest(1000);
            ice.TotalInvested = 85;
            Assert.Equal(42, ice.GetSellRefund(0.5f));
        }

        /// <summary>Verifies target priority cycling and direct selection of towers.</summary>
        [Fact]
        public void TowerSelection_ShouldSelectDeselectAndCycleTargeting()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(1000);
            Assert.False(game.SelectTowerAtCell(7, 5));
            Assert.True(game.TryBuildTower(TowerKind.Cannon, 7, 5));
            game.DeselectTower();
            Assert.Null(game.SelectedTower);
            Assert.True(game.SelectTowerAtWorld(game.Map.CellCenterX(7), game.Map.CellCenterY(5)));
            TowerEntity tower = game.SelectedTower;
            Assert.Equal(TargetingMode.First, tower.Targeting);
            Assert.Equal(TargetingMode.Last, game.CycleSelectedTargeting());
            Assert.Equal(TargetingMode.Closest, game.CycleSelectedTargeting());
            Assert.Equal(TargetingMode.Strongest, game.CycleSelectedTargeting());
            Assert.Equal(TargetingMode.First, game.CycleSelectedTargeting());
            game.SetSelectedTargeting(TargetingMode.Strongest);
            Assert.Equal(TargetingMode.Strongest, tower.Targeting);
            Assert.True(game.SelectBuild(TowerKind.Magic));
            Assert.Equal(TowerKind.Magic, game.SelectedBuildKind);
            Assert.Null(game.SelectedTower);
            game.CancelBuild();
            Assert.Null(game.SelectedBuildKind);
        }

        // ------------------------------------------------------------------
        // Targeting and damage
        // ------------------------------------------------------------------

        /// <summary>Verifies all four targeting priorities, range checks, air restrictions and chain selection.</summary>
        [Fact]
        public void Targeting_ShouldSupportPrioritiesRangeAirRulesAndChainSelection()
        {
            TowerGame game = new TowerGame();
            EnemyEntity a = MakeTarget(game, EnemyKind.Goblin, 1, 310f, 200f, 50f, 0.2f);
            EnemyEntity b = MakeTarget(game, EnemyKind.Goblin, 2, 350f, 200f, 30f, 0.8f);
            EnemyEntity c = MakeTarget(game, EnemyKind.Goblin, 3, 305f, 200f, 35f, 0.5f);
            List<EnemyEntity> enemies = new List<EnemyEntity> { a, b, c };
            TowerEntity tower = new TowerEntity { Kind = TowerKind.Archer, WorldX = 300f, WorldY = 200f, Level = 1 };
            tower.Targeting = TargetingMode.First;
            Assert.Same(b, TargetingSystem.SelectTarget(tower, enemies));
            tower.Targeting = TargetingMode.Last;
            Assert.Same(a, TargetingSystem.SelectTarget(tower, enemies));
            tower.Targeting = TargetingMode.Closest;
            Assert.Same(c, TargetingSystem.SelectTarget(tower, enemies));
            tower.Targeting = TargetingMode.Strongest;
            Assert.Same(a, TargetingSystem.SelectTarget(tower, enemies));

            Assert.True(TargetingSystem.IsInRange(c, tower.Stats, tower.WorldX, tower.WorldY));
            EnemyEntity far = MakeTarget(game, EnemyKind.Goblin, 4, 500f, 200f, 10f, 0.99f);
            enemies.Add(far);
            tower.Targeting = TargetingMode.First;
            Assert.Same(b, TargetingSystem.SelectTarget(tower, enemies));
            b.State = EnemyState.Dead;
            Assert.Same(c, TargetingSystem.SelectTarget(tower, enemies));
            b.State = EnemyState.Walking;

            // Air rules.
            EnemyEntity bat = MakeTarget(game, EnemyKind.FlyingBat, 5, 310f, 200f, 28f, 0.4f);
            List<EnemyEntity> onlyBat = new List<EnemyEntity> { bat };
            tower.Kind = TowerKind.Archer;
            Assert.Same(bat, TargetingSystem.SelectTarget(tower, onlyBat));
            tower.Kind = TowerKind.Cannon;
            Assert.Null(TargetingSystem.SelectTarget(tower, onlyBat));
            tower.Kind = TowerKind.Magic;
            Assert.Same(bat, TargetingSystem.SelectTarget(tower, onlyBat));

            // Lightning chain order avoids duplicates and respects jump radius.
            TowerEntity lightning = new TowerEntity
            {
                Kind = TowerKind.Lightning, WorldX = 300f, WorldY = 200f, Level = 1
            };
            TowerStats lightningStats = lightning.Stats;
            EnemyEntity n1 = MakeTarget(game, EnemyKind.Orc, 11, 320f, 200f, 100f, 0.5f);
            EnemyEntity n2 = MakeTarget(game, EnemyKind.Orc, 12, 360f, 200f, 100f, 0.4f);
            EnemyEntity n3 = MakeTarget(game, EnemyKind.Orc, 13, 400f, 200f, 100f, 0.3f);
            EnemyEntity n4 = MakeTarget(game, EnemyKind.Orc, 14, 500f, 200f, 100f, 0.2f);
            List<EnemyEntity> chainPool = new List<EnemyEntity> { n1, n2, n3, n4 };
            List<EnemyEntity> chain = TargetingSystem.SelectChainTargets(lightning, n1, chainPool, 3,
                lightningStats.ChainRange);
            Assert.Equal(3, chain.Count);
            Assert.Same(n1, chain[0]);
            Assert.Same(n2, chain[1]);
            Assert.Equal(3, chain.Distinct().Count());
            Assert.DoesNotContain(n4, chain);
        }

        /// <summary>Verifies centralized resistance formula, armor bypass, light projectile resistance and minimum damage.</summary>
        [Fact]
        public void DamageSystem_ShouldApplyResistancesAndMinimumDamage()
        {
            TowerGame game = new TowerGame();
            EnemyEntity tank = MakeTarget(game, EnemyKind.Tank, 1, 0f, 0f, 1000f);
            DamageRequest arrow = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Physical, SourceTower = TowerKind.Archer,
                Projectile = ProjectileKind.Arrow, Modifier = 1f
            };
            int arrowDamage = DamageSystem.CalculateDamage(tank, arrow, out float arrowResistance);
            Assert.Equal(29, arrowDamage);
            Assert.InRange(arrowResistance, 0.70f, 0.71f);
            DamageRequest magic = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Magical, SourceTower = TowerKind.Magic,
                Projectile = ProjectileKind.MagicOrb, Modifier = 1f
            };
            Assert.Equal(100, DamageSystem.CalculateDamage(tank, magic, out _));
            DamageRequest explosive = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Explosive, SourceTower = TowerKind.Cannon,
                Projectile = ProjectileKind.Cannonball, Modifier = 1f
            };
            Assert.Equal(75, DamageSystem.CalculateDamage(tank, explosive, out _));
            DamageRequest electric = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Electric, SourceTower = TowerKind.Lightning,
                Projectile = ProjectileKind.Lightning, Modifier = 1f
            };
            Assert.Equal(85, DamageSystem.CalculateDamage(tank, electric, out _));

            EnemyEntity mage = MakeTarget(game, EnemyKind.DarkMage, 2, 0f, 0f, 500f);
            DamageRequest mageMagic = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Magical, Projectile = ProjectileKind.MagicOrb, Modifier = 1f
            };
            Assert.Equal(45, DamageSystem.CalculateDamage(mage, mageMagic, out _));
            DamageRequest tiny = new DamageRequest
            {
                BaseDamage = 1f, Type = DamageType.Physical, Projectile = ProjectileKind.Arrow, Modifier = 1f
            };
            Assert.Equal(1, DamageSystem.CalculateDamage(tank, tiny, out _));
            DamageRequest zero = new DamageRequest { BaseDamage = 0f, Type = DamageType.Physical, Modifier = 1f };
            Assert.Equal(0, DamageSystem.CalculateDamage(tank, zero, out _));

            tank.Health = 100f;
            DamageResult result = DamageSystem.Apply(tank, arrow);
            Assert.False(result.Killed);
            Assert.Equal(29, result.Damage);
            Assert.Equal(71f, tank.Health, 2);
            Assert.True(tank.HitFlashTimer > 0f);
            Assert.True(tank.HurtTimer > 0f);

            EnemyEntity boss = MakeTarget(game, EnemyKind.Boss, 3, 0f, 0f, 50f);
            DamageRequest bossMagic = new DamageRequest
            {
                BaseDamage = 100f, Type = DamageType.Magical, Projectile = ProjectileKind.MagicOrb, Modifier = 1f
            };
            DamageResult bossResult = DamageSystem.Apply(boss, bossMagic);
            Assert.True(bossResult.Killed);
            Assert.Equal(0f, boss.Health);
            Assert.Equal(0f, boss.HurtTimer);
            DamageResult deadResult = DamageSystem.Apply(boss, bossMagic);
            Assert.Equal(0, deadResult.Damage);
        }

        // ------------------------------------------------------------------
        // Towers and projectiles
        // ------------------------------------------------------------------

        /// <summary>Verifies an archer tower fires projectiles at its configured cadence and damages enemies.</summary>
        [Fact]
        public void ArcherTower_ShouldFireProjectilesAtConfiguredCadence()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            Assert.True(game.TryBuildTower(TowerKind.Archer, 7, 5));
            TowerEntity tower = game.SelectedTower;
            EnemyEntity tank = game.SpawnEnemyAtForTest(EnemyKind.Tank, 150f, 164f);
            tank.BaseSpeed = 0f;
            tank.Health = 2000f;
            tank.MaxHealth = 2000f;
            bool sawArrow = false;
            for (int i = 0; i < 60; i++)
            {
                game.Update(0.05f);
                for (int p = 0; p < game.Projectiles.Count; p++)
                {
                    if (game.Projectiles[p].Kind == ProjectileKind.Arrow)
                    {
                        sawArrow = true;
                    }
                }
            }

            Assert.True(sawArrow);
            Assert.InRange(tower.ShotsFired, 4, 7);
            Assert.True(tank.Health < 2000f);
            Assert.Contains("sfx_arrow", game.SoundEvents);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        /// <summary>Verifies enemy kills award gold/statistics and dead enemies cannot be rewarded twice.</summary>
        [Fact]
        public void EnemyKill_ShouldAwardGoldAndRemoveEnemy()
        {
            TowerGame game = NewSandbox();
            Assert.True(game.TryBuildTower(TowerKind.Archer, 7, 5));
            EnemyEntity goblin = game.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            goblin.BaseSpeed = 0f;
            goblin.Health = 1f;
            int goldBefore = game.Gold;
            Step(game, 1.2f);
            Assert.Equal(1, game.EnemiesDefeated);
            Assert.Equal(goldBefore + 10, game.Gold);
            Assert.Equal(10, game.GoldEarned);
            Assert.True(goblin.State == EnemyState.Dead || game.Enemies.Count == 0);
            DamageRequest duplicate = new DamageRequest
            {
                BaseDamage = 50f, Type = DamageType.Physical, SourceTower = TowerKind.Archer,
                Projectile = ProjectileKind.Arrow, Modifier = 1f
            };
            Assert.False(game.ApplyDamageForTest(goblin, duplicate));
            Assert.Equal(goldBefore + 10, game.Gold);
        }

        /// <summary>Verifies cannon explosions damage all ground enemies inside the blast once and ignore air.</summary>
        [Fact]
        public void CannonTower_ShouldSplashGroundEnemiesOnceAndIgnoreFlyingTargets()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            Assert.True(game.TryBuildTower(TowerKind.Cannon, 7, 5));
            TowerEntity cannon = game.SelectedTower;
            EnemyEntity a = game.SpawnEnemyAtForTest(EnemyKind.Orc, 150f, 164f);
            EnemyEntity b = game.SpawnEnemyAtForTest(EnemyKind.Orc, 157f, 164f);
            EnemyEntity c = game.SpawnEnemyAtForTest(EnemyKind.Orc, 150f, 170f);
            foreach (EnemyEntity enemy in new[] { a, b, c })
            {
                enemy.BaseSpeed = 0f;
                enemy.Health = 300f;
                enemy.MaxHealth = 300f;
            }

            EnemyEntity bat = game.SpawnEnemyAtForTest(EnemyKind.FlyingBat, 150f, 130f);
            bat.BaseSpeed = 0f;
            bool sawCannonball = false;
            for (int i = 0; i < 12; i++)
            {
                game.Update(0.05f);
                for (int p = 0; p < game.Projectiles.Count; p++)
                {
                    if (game.Projectiles[p].Kind == ProjectileKind.Cannonball)
                    {
                        sawCannonball = true;
                    }
                }
            }

            Assert.True(sawCannonball);
            Assert.True(cannon.ShotsFired >= 1);
            int damageA = 300 - (int) a.Health;
            int damageB = 300 - (int) b.Health;
            int damageC = 300 - (int) c.Health;
            Assert.True(damageA > 0);
            Assert.Equal(damageA, damageB);
            Assert.Equal(damageA, damageC);
            Assert.Equal(23, damageA); // 26 explosive * (1 - 0.10 orc explosive resistance) = 23.4 -> 23
            Assert.Equal(bat.MaxHealth, bat.Health, 1); // cannon cannot target air
            Assert.Contains("sfx_explosion", game.SoundEvents);
        }

        /// <summary>Verifies magic towers use homing magical orbs that bypass physical tank armor.</summary>
        [Fact]
        public void MagicTower_ShouldUseMagicalDamageAgainstTank()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            Assert.True(game.TryBuildTower(TowerKind.Magic, 7, 5));
            EnemyEntity tank = game.SpawnEnemyAtForTest(EnemyKind.Tank, 150f, 164f);
            tank.BaseSpeed = 0f;
            tank.Health = 210f;
            tank.MaxHealth = 210f;
            bool sawOrb = false;
            for (int i = 0; i < 30; i++)
            {
                game.Update(0.05f);
                for (int p = 0; p < game.Projectiles.Count; p++)
                {
                    if (game.Projectiles[p].Kind == ProjectileKind.MagicOrb)
                    {
                        sawOrb = true;
                    }
                }
            }

            Assert.True(sawOrb);
            Assert.True(tank.Health <= 210f - 18f + 0.01f);
            Assert.Contains("sfx_magic", game.SoundEvents);
        }

        /// <summary>Verifies ice towers slow enemies and repeated slows never stack past the cap.</summary>
        [Fact]
        public void IceTower_ShouldSlowAndRespectDurationCap()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            Assert.True(game.TryBuildTower(TowerKind.Ice, 7, 5));
            EnemyEntity orc = game.SpawnEnemyAtForTest(EnemyKind.Orc, 150f, 164f);
            orc.BaseSpeed = 100f;
            orc.Health = 500f;
            orc.MaxHealth = 500f;
            bool sawShard = false;
            for (int i = 0; i < 20; i++)
            {
                game.Update(0.05f);
                for (int p = 0; p < game.Projectiles.Count; p++)
                {
                    if (game.Projectiles[p].Kind == ProjectileKind.IceShard)
                    {
                        sawShard = true;
                    }
                }

                if (orc.SlowTimer > 0f)
                {
                    break;
                }
            }

            Assert.True(sawShard);
            Assert.True(orc.SlowTimer > 0f);
            Assert.True(orc.SlowFactor > 0f);
            Assert.True(orc.EffectiveSpeed < orc.BaseSpeed);
            Assert.Contains("sfx_ice", game.SoundEvents);

            float cappedFactor = orc.SlowFactor;
            for (int i = 0; i < 20; i++)
            {
                orc.ApplySlow(0.35f, 1.4f);
            }

            Assert.Equal(cappedFactor, orc.SlowFactor, 3);
            Assert.True(orc.SlowTimer <= TowerConfig.MaxSlowDuration + 0.001f);
            Assert.True(orc.SlowTimer > 1f);
            orc.X = 600f;
            orc.Y = 280f;
            orc.SlowFactor = 0.35f * (1f - orc.Def.SlowResist);
            orc.SlowTimer = 0.1f;
            Step(game, 0.4f);
            Assert.Equal(0f, orc.SlowTimer, 3);
            Assert.Equal(0f, orc.SlowFactor, 3);
            Assert.True(orc.EffectiveSpeed >= 100f * 0.999f);
        }

        /// <summary>Verifies lightning towers hit chained targets with electric damage and spawn a lightning visual.</summary>
        [Fact]
        public void LightningTower_ShouldChainAcrossMultipleEnemies()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(500);
            Assert.True(game.TryBuildTower(TowerKind.Lightning, 7, 5));
            TowerEntity tower = game.SelectedTower;
            EnemyEntity[] orcs =
            {
                game.SpawnEnemyAtForTest(EnemyKind.Orc, 130f, 164f),
                game.SpawnEnemyAtForTest(EnemyKind.Orc, 150f, 164f),
                game.SpawnEnemyAtForTest(EnemyKind.Orc, 170f, 164f),
                game.SpawnEnemyAtForTest(EnemyKind.Orc, 195f, 164f)
            };
            foreach (EnemyEntity orc in orcs)
            {
                orc.BaseSpeed = 0f;
                orc.Health = 200f;
                orc.MaxHealth = 200f;
            }

            bool sawLightning = false;
            for (int i = 0; i < 6; i++)
            {
                game.Update(0.05f);
                for (int p = 0; p < game.Projectiles.Count; p++)
                {
                    if (game.Projectiles[p].Kind == ProjectileKind.Lightning)
                    {
                        sawLightning = true;
                    }
                }
            }

            Assert.True(sawLightning);
            Assert.True(tower.ShotsFired >= 1);
            int damaged = orcs.Count(o => o.Health < 200f);
            Assert.Equal(3, damaged);
            Assert.All(orcs.Where(o => o.Health < 200f), o => Assert.Equal(180f, o.Health, 0));
            Assert.Contains("sfx_lightning", game.SoundEvents);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        // ------------------------------------------------------------------
        // Enemies and base
        // ------------------------------------------------------------------

        /// <summary>Verifies ground enemies smoothly follow their waypoints and damage the base at the end.</summary>
        [Fact]
        public void GroundEnemy_ShouldFollowPathAndDamageBase()
        {
            TowerGame game = NewSandbox();
            EnemyEntity goblin = game.SpawnEnemyForTest(EnemyKind.Goblin, 0);
            Assert.Equal(EnemyState.Idle, goblin.State);
            Assert.NotEmpty(goblin.Path);
            Step(game, 0.3f);
            Assert.Equal(EnemyState.Walking, goblin.State);
            float startX = goblin.X;
            float startY = goblin.Y;
            for (int i = 0; i < 20; i++)
            {
                game.Update(0.05f);
                if (game.Screen != TowerScreen.Playing)
                {
                    break;
                }

                GridCell cell = game.Map.GetCellAtWorld(goblin.X, goblin.Y);
                Assert.NotNull(cell);
                Assert.True(cell.IsWalkable || cell.Terrain == TileTerrain.Path);
                Assert.True(goblin.X >= 0f && goblin.X <= game.Map.Width);
                Assert.True(goblin.Y >= 0f && goblin.Y <= game.Map.Height);
            }

            Assert.True(Math.Abs(goblin.X - startX) + Math.Abs(goblin.Y - startY) > 10f);
            Assert.True(goblin.RouteProgress >= 0f && goblin.RouteProgress <= 1f);

            // Teleport near the gate and let it attack the fortress.
            EnemyEntity orc = game.SpawnEnemyAtForTest(EnemyKind.Orc, game.Map.CellCenterX(24),
                game.Map.CellCenterY(7));
            orc.BaseSpeed = 0f;
            int healthBefore = game.BaseHealth;
            Step(game, 0.9f);
            Assert.Equal(healthBefore - 3, game.BaseHealth);
            Assert.Equal(1, game.EnemiesLeaked);
            Assert.Contains("sfx_base_hit", game.SoundEvents);
            Assert.True(game.Effects.ParticleCount > 0);
        }

        /// <summary>Verifies flying enemies use direct flight paths, ignore ground obstacles and require anti-air towers.</summary>
        [Fact]
        public void FlyingBat_ShouldFlyDirectlyAndRequireAntiAirTower()
        {
            TowerGame game = NewSandbox();
            game.GrantGoldForTest(1000);
            Assert.True(game.TryBuildTower(TowerKind.Cannon, 7, 5));
            TowerEntity cannon = game.SelectedTower;
            EnemyEntity bat = game.SpawnEnemyAtForTest(EnemyKind.FlyingBat, 150f, 164f);
            Assert.True(bat.IsFlying);
            Assert.Equal(2, bat.Path.Count);
            bat.BaseSpeed = 0f;
            Step(game, 0.5f);
            Assert.Equal(0, cannon.ShotsFired);
            Assert.Equal(bat.MaxHealth, bat.Health, 1);

            Assert.True(game.TryBuildTower(TowerKind.Archer, 8, 5));
            TowerEntity archer = game.SelectedTower;
            Step(game, 1.2f);
            Assert.True(archer.ShotsFired >= 1);
            Assert.True(bat.Health < bat.MaxHealth);
        }

        /// <summary>Verifies enemy separation splits stacked enemies and reduces overlap.</summary>
        [Fact]
        public void EnemySeparation_ShouldSpreadStackedEnemies()
        {
            TowerGame game = NewSandbox();
            EnemyEntity a = game.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            EnemyEntity b = game.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            a.BaseSpeed = 0f;
            b.BaseSpeed = 0f;
            float initialDistance = Distance(a, b);
            Assert.Equal(0f, initialDistance, 3);
            Step(game, 0.15f);
            float after = Distance(a, b);
            Assert.True(after > 2f);
            Assert.True(after <= (a.Radius + b.Radius) * 1.2f + 0.5f);
        }

        /// <summary>Verifies dark mages curse the fortress and the curse amplifies subsequent damage until it expires.</summary>
        [Fact]
        public void DarkMage_ShouldCurseBaseAndAmplifyDamage()
        {
            TowerGame game = NewSandbox();
            game.SetBaseHealthForTest(15);
            game.SpawnEnemyAtForTest(EnemyKind.DarkMage, game.Map.CellCenterX(24), game.Map.CellCenterY(7));
            Step(game, 0.75f);
            Assert.Equal(12, game.BaseHealth);
            Assert.True(game.BaseCursed);
            Assert.True(game.BaseCurseRemaining > 5f);
            Assert.Contains("sfx_curse", game.SoundEvents);

            game.SpawnEnemyAtForTest(EnemyKind.Orc, game.Map.CellCenterX(24), game.Map.CellCenterY(7));
            Step(game, 0.75f);
            Assert.Equal(7, game.BaseHealth); // Orc 3 * 1.5 = 4.5 -> 5
            Step(game, 6.4f, 0.2f);
            Assert.False(game.BaseCursed);
            Assert.Equal(0f, game.BaseCurseRemaining, 2);
        }

        /// <summary>Verifies fortress destruction triggers Game Over, stops simulation and allows restart.</summary>
        [Fact]
        public void BaseDestruction_ShouldGameOverAndRestart()
        {
            TowerGame game = NewSandbox();
            game.SetBaseHealthForTest(2);
            game.SpawnEnemyAtForTest(EnemyKind.Orc, game.Map.CellCenterX(24), game.Map.CellCenterY(7));
            Step(game, 0.75f);
            Assert.Equal(TowerScreen.GameOver, game.Screen);
            Assert.Equal(0, game.BaseHealth);
            Assert.Equal("TRY AGAIN", game.GameOverMenu.SelectedItem);
            Assert.Contains("sfx_defeat", game.SoundEvents);
            float time = game.RunTime;
            game.Update(1f);
            Assert.Equal(time, game.RunTime);
            game.MenuActivate();
            Assert.Equal(TowerScreen.Playing, game.Screen);
            Assert.Equal(game.BaseMaxHealth, game.BaseHealth);
            Assert.Equal(300, game.Gold);
            Assert.Equal(0, game.EnemiesDefeated);
        }

        /// <summary>Verifies the boss roar disables nearby towers and boss kills award the special reward.</summary>
        [Fact]
        public void Boss_ShouldStunNearbyTowersAndAwardSpecialReward()
        {
            TowerGame stunGame = NewSandbox();
            stunGame.GrantGoldForTest(500);
            Assert.True(stunGame.TryBuildTower(TowerKind.Archer, 7, 5));
            TowerEntity nearTower = stunGame.SelectedTower;
            EnemyEntity boss = stunGame.SpawnEnemyAtForTest(EnemyKind.Boss, 150f, 164f);
            boss.BaseSpeed = 0f;
            boss.SpecialTimer = 0f;
            boss.Health = 500f;
            boss.MaxHealth = 500f;
            stunGame.Update(0.05f);
            Assert.True(nearTower.IsStunned);
            Assert.Contains("ROAR", stunGame.NoticeText);
            Assert.Contains("sfx_boss_roar", stunGame.SoundEvents);
            Assert.Contains("sfx_stun", stunGame.SoundEvents);
            Assert.Equal(0, nearTower.ShotsFired);
            Step(stunGame, 0.8f);
            Assert.Equal(0, nearTower.ShotsFired);
            Step(stunGame, 1.1f);
            Assert.False(nearTower.IsStunned);
            Assert.True(nearTower.ShotsFired >= 1);

            TowerGame killGame = NewSandbox();
            killGame.GrantGoldForTest(500);
            Assert.True(killGame.TryBuildTower(TowerKind.Archer, 7, 5));
            EnemyEntity victim = killGame.SpawnEnemyAtForTest(EnemyKind.Boss, 150f, 164f);
            victim.BaseSpeed = 0f;
            victim.Health = 1f;
            victim.SpecialTimer = 99f;
            int goldBefore = killGame.Gold;
            Step(killGame, 1.5f);
            Assert.Equal(1, killGame.EnemiesDefeated);
            Assert.Equal(goldBefore + 150, killGame.Gold);
            Assert.Contains("WARLORD FALLS", killGame.BannerText);
        }

        // ------------------------------------------------------------------
        // Waves, game speed and menus
        // ------------------------------------------------------------------

        /// <summary>Verifies preparation, manual start, spawning, wave completion, automatic next wave and victory.</summary>
        [Fact]
        public void Waves_ShouldPrepareSpawnClearAdvanceAndWin()
        {
            TowerGame game = new TowerGame();
            game.StartGame();
            Assert.Equal(TowerScreen.Playing, game.Screen);
            Assert.True(game.IsPreparing);
            Assert.Equal(1, game.WaveNumber);
            Assert.Equal(10, game.TotalWaves);
            Assert.Equal(10f, game.PreparationRemaining, 2);
            Assert.Equal(0, game.PendingSpawnCount);
            game.Update(0.5f);
            Assert.Equal(9.5f, game.PreparationRemaining, 2);

            Assert.True(game.StartWaveNow());
            Assert.False(game.IsPreparing);
            Assert.True(game.WaveInProgress);
            Assert.False(game.StartWaveNow());
            Assert.Equal(6, game.PendingSpawnCount);
            Assert.Contains("WAVE 1", game.BannerText);
            Assert.Contains("sfx_wave_start", game.SoundEvents);
            game.Update(0.05f);
            Assert.Equal(1, game.Enemies.Count);
            Assert.Equal(EnemyKind.Goblin, game.Enemies[0].Kind);
            Assert.Equal(0, game.Enemies[0].SpawnIndex);
            Assert.Equal(5, game.PendingSpawnCount);
            Assert.Equal(1, game.AliveEnemyCount);
            Step(game, 1.05f);
            Assert.True(game.Enemies.Count >= 2);

            // Finish wave one cleanly.
            game.ClearEnemiesForTest();
            game.ClearSpawnQueueForTest();
            int goldBeforeClear = game.Gold;
            game.Update(0.02f);
            Assert.Equal(1, game.WavesCleared);
            Assert.False(game.WaveInProgress);
            Assert.True(game.IsPreparing);
            Assert.Equal(2, game.WaveNumber);
            Assert.Equal(9f, game.PreparationRemaining, 2);
            Assert.Equal(goldBeforeClear + WaveCatalog.Get(0).CompletionBonus, game.Gold);
            Assert.Contains("WAVE 1 CLEARED", game.BannerText);
            Assert.Contains("sfx_wave_clear", game.SoundEvents);

            // Manual start of wave two and automatic start after the prep timer.
            Assert.True(game.StartWaveNow());
            Assert.Equal(WaveCatalog.Get(1).TotalEnemies, game.PendingSpawnCount);
            game.ClearSpawnQueueForTest();
            game.Update(20f);
            Assert.Equal(2, game.WavesCleared);
            Assert.True(game.IsPreparing);
            Assert.Equal(3, game.WaveNumber);
            game.Update(20f);
            Assert.False(game.IsPreparing);
            Assert.Equal(3, game.WaveNumber);
            Assert.True(game.WaveInProgress);

            // Final wave victory.
            TowerGame finalGame = NewSandbox();
            finalGame.JumpToWaveForTest(WaveCatalog.Count - 1, true);
            Assert.Equal(10, finalGame.WaveNumber);
            Assert.True(finalGame.CurrentWave.HasBoss);
            finalGame.ClearEnemiesForTest();
            finalGame.ClearSpawnQueueForTest();
            int gold = finalGame.Gold;
            finalGame.Update(0.02f);
            Assert.Equal(TowerScreen.Victory, finalGame.Screen);
            Assert.True(finalGame.AllWavesComplete);
            Assert.Equal(10, finalGame.WavesCleared);
            Assert.Equal(gold + WaveCatalog.Get(9).CompletionBonus, finalGame.Gold);
            Assert.Contains("sfx_victory", finalGame.SoundEvents);
            Assert.Equal("PLAY AGAIN", finalGame.VictoryMenu.SelectedItem);
        }

        /// <summary>Verifies a scripted defense of wave one completes through real spawning and tower combat.</summary>
        [Fact]
        public void WaveOne_ShouldBeDefeatableByPlacedTowers()
        {
            TowerGame game = new TowerGame();
            game.StartGame();
            Assert.True(game.TryBuildTower(TowerKind.Archer, 1, 2));
            Assert.True(game.TryBuildTower(TowerKind.Archer, 3, 2));
            Assert.True(game.TryBuildTower(TowerKind.Archer, 4, 4));
            Assert.True(game.TryBuildTower(TowerKind.Archer, 6, 5));
            Assert.Equal(20, game.Gold);
            game.SetGameSpeed(3);
            Assert.True(game.StartWaveNow());
            for (int i = 0; i < 900 && game.Screen == TowerScreen.Playing && game.WavesCleared == 0; i++)
            {
                game.Update(0.05f);
            }

            Assert.Equal(TowerScreen.Playing, game.Screen);
            Assert.Equal(1, game.WavesCleared);
            Assert.Equal(6, game.EnemiesDefeated);
            Assert.Equal(0, game.EnemiesLeaked);
            Assert.Equal(game.BaseMaxHealth, game.BaseHealth);
            Assert.Equal(110, game.Gold);
            Assert.Equal(90, game.GoldEarned);
            Assert.Equal(0, game.EnemiesRemaining);
            Assert.True(game.IsPreparing);
            Assert.Equal(2, game.WaveNumber);
        }

        /// <summary>Verifies game speed cycles 1x/2x/3x and scales timers, movement and effects consistently.</summary>
        [Fact]
        public void GameSpeed_ShouldScaleTimersMovementAndEffects()
        {
            TowerGame slow = NewSandbox();
            TowerGame fast = NewSandbox();
            slow.SetWavePrepForTest(100f);
            fast.SetWavePrepForTest(100f);
            fast.SetGameSpeed(3);
            Assert.Equal(1f, slow.GameSpeed);
            Assert.Equal(3f, fast.GameSpeed);
            Assert.Equal(3, fast.GameSpeedLevel);
            EnemyEntity slowEnemy = slow.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            EnemyEntity fastEnemy = fast.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            float slowStartX = slowEnemy.X;
            float fastStartX = fastEnemy.X;
            slow.Effects.FloatingText(0f, 0f, "slow", Color.White, 1f, 2f);
            fast.Effects.FloatingText(0f, 0f, "fast", Color.White, 1f, 2f);
            for (int i = 0; i < 4; i++)
            {
                slow.Update(0.05f);
                fast.Update(0.05f);
            }

            float slowMove = Math.Abs(slowEnemy.X - slowStartX) + Math.Abs(slowEnemy.Y - 164f);
            float fastMove = Math.Abs(fastEnemy.X - fastStartX) + Math.Abs(fastEnemy.Y - 164f);
            Assert.True(slowMove > 0.5f);
            Assert.InRange(fastMove / slowMove, 2.6f, 3.4f);
            Assert.Equal(100f - 0.2f, slow.PreparationRemaining, 2);
            Assert.Equal(100f - 0.6f, fast.PreparationRemaining, 2);
            Assert.Equal(1.8f, slow.Effects.FloatingTexts[0].Life, 2);
            Assert.Equal(1.4f, fast.Effects.FloatingTexts[0].Life, 2);

            slow.CycleGameSpeed();
            Assert.Equal(2, slow.GameSpeedLevel);
            slow.CycleGameSpeed();
            Assert.Equal(3, slow.GameSpeedLevel);
            slow.CycleGameSpeed();
            Assert.Equal(1, slow.GameSpeedLevel);
            slow.SetGameSpeed(99);
            Assert.Equal(3, slow.GameSpeedLevel);
            slow.SetGameSpeed(-5);
            Assert.Equal(1, slow.GameSpeedLevel);
        }

        /// <summary>Verifies screens, menus, pause/restart, options and exit request flows.</summary>
        [Fact]
        public void MenusAndOptions_ShouldWorkEndToEnd()
        {
            TowerGame game = new TowerGame();
            Assert.Equal(TowerScreen.MainMenu, game.Screen);
            Assert.Equal(new[] { "PLAY", "HOW TO PLAY", "OPTIONS", "EXIT" }, game.MainMenu.Items);
            Assert.Equal(new[] { "RESUME", "RESTART", "OPTIONS", "MAIN MENU" }, game.PauseMenu.Items);
            Assert.Equal(new[] { "TRY AGAIN", "MAIN MENU" }, game.GameOverMenu.Items);
            Assert.Equal(new[] { "PLAY AGAIN", "MAIN MENU" }, game.VictoryMenu.Items);
            Assert.False(game.DebugEnabled);
            game.ToggleDebug();
            Assert.True(game.DebugEnabled);
            game.ToggleDebug();
            Assert.False(game.DebugEnabled);

            game.MainMenu.Select(1);
            Assert.Equal("HOW TO PLAY", game.MainMenu.SelectedItem);
            game.MenuActivate();
            Assert.Equal(TowerScreen.HowToPlay, game.Screen);
            game.MenuBack();
            Assert.Equal(TowerScreen.MainMenu, game.Screen);

            game.MainMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(TowerScreen.Options, game.Screen);
            game.AdjustOption(0, 0.5f);
            Assert.Equal(1f, game.Settings.MasterVolume);
            game.AdjustOption(0, -2f);
            Assert.Equal(0f, game.Settings.MasterVolume);
            game.AdjustOption(1, -2f);
            Assert.Equal(0f, game.Settings.MusicVolume);
            game.AdjustOption(2, -2f);
            Assert.Equal(0f, game.Settings.SfxVolume);
            Assert.Equal(0f, game.Settings.MasterVolume);
            game.MoveOptionsRow(1);
            Assert.Equal(1, game.OptionsRowIndex);
            game.SelectOptionsRow(3);
            game.ActivateOptionsRow();
            Assert.Equal(TowerScreen.MainMenu, game.Screen);

            game.MainMenu.Select(3);
            game.MenuActivate();
            Assert.True(game.ExitRequested);

            game = new TowerGame();
            game.MainMenu.Select(0);
            game.MenuActivate();
            Assert.Equal(TowerScreen.Playing, game.Screen);
            game.Pause();
            Assert.Equal(TowerScreen.Paused, game.Screen);
            float time = game.RunTime;
            game.Update(1f);
            Assert.Equal(time, game.RunTime);
            game.PauseMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(TowerScreen.Options, game.Screen);
            game.MenuBack();
            Assert.Equal(TowerScreen.Paused, game.Screen);
            game.PauseMenu.Select(1);
            game.MenuActivate();
            Assert.Equal(TowerScreen.Playing, game.Screen);
            Assert.Equal(300, game.Gold);
            Assert.Equal(game.BaseMaxHealth, game.BaseHealth);
            game.Pause();
            game.PauseMenu.Select(3);
            game.MenuActivate();
            Assert.Equal(TowerScreen.MainMenu, game.Screen);

            Assert.True(TowerUiLayout.BuildButton(0).Contains(10f, 300f));
            Assert.Equal(0, TowerUiLayout.HitTestBuildButton(10f, 300f));
            Assert.Equal(4, TowerUiLayout.HitTestBuildButton(310f, 300f));
            Assert.Equal(-1, TowerUiLayout.HitTestBuildButton(320f, 100f));
        }

        // ------------------------------------------------------------------
        // Audio, effects, rendering and assets
        // ------------------------------------------------------------------

        /// <summary>Verifies independent master/music/SFX buses and the complete clip catalog.</summary>
        [Fact]
        public void Audio_ShouldConfigureIndependentBusesAndRegisterAllClips()
        {
            TowerSettings settings = new TowerSettings();
            settings.SetMasterVolume(0.5f);
            settings.SetMusicVolume(0.4f);
            settings.SetSfxVolume(0.25f);
            using TowerAudio audio = new TowerAudio(null, false);
            audio.ApplySettings(settings);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.125f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            settings.AdjustVolume(1, 1f);
            Assert.Equal(1f, settings.MusicVolume);
            settings.AdjustVolume(0, -10f);
            Assert.Equal(0f, settings.MasterVolume);
            audio.ApplySettings(settings);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);

            Assert.True(audio.Library.Count >= 25);
            foreach (string id in new[]
                     {
                         "music_menu", "music_battle", "sfx_build", "sfx_upgrade", "sfx_sell", "sfx_arrow",
                         "sfx_cannon", "sfx_magic", "sfx_ice", "sfx_lightning", "sfx_hit", "sfx_explosion",
                         "sfx_enemy_death", "sfx_wave_start", "sfx_wave_clear", "sfx_base_hit",
                         "sfx_base_critical", "sfx_victory", "sfx_defeat", "sfx_boss_roar", "sfx_curse",
                         "sfx_stun", "sfx_ui_click", "sfx_ui_hover", "sfx_ui_deny"
                     })
            {
                Assert.True(audio.Library.TryGet(id, out Alis.Core.Audio.AudioClip clip), "Missing clip " + id);
                Assert.NotNull(clip);
                if (id.StartsWith("music", StringComparison.Ordinal))
                {
                    Assert.Equal(AudioBus.Music, clip.Bus);
                    Assert.True(clip.Loop);
                }
                else
                {
                    Assert.Equal(AudioBus.Effects, clip.Bus);
                    Assert.False(clip.Loop);
                }
            }

            audio.Update(0.1f);
            audio.PlaySfx("sfx_build");
            audio.Dispose();
        }

        /// <summary>Verifies the effects facade emits bounded particles and floating text on ALIS ParticleSystem.</summary>
        [Fact]
        public void Effects_ShouldEmitAllParticleFamiliesAndRespectLimits()
        {
            TowerGame game = new TowerGame();
            TowerEffects effects = game.Effects;
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);
            Assert.IsType<ParticleSystem>(effects.Particles);
            Color accent = new Color(120, 220, 160, 255);
            effects.ImpactSpark(100f, 100f, 30f, accent);
            effects.MuzzleFlash(100f, 100f, 0f, accent);
            effects.Explosion(100f, 100f, 42f);
            effects.MagicBurst(100f, 100f);
            effects.IceBurst(100f, 100f);
            effects.ElectricSparks(100f, 100f);
            effects.EnemyDeath(100f, 100f, accent);
            effects.BuildDust(100f, 100f);
            effects.UpgradePulse(100f, 100f, 2);
            effects.SellDust(100f, 100f);
            effects.BaseHit(100f, 100f, true);
            effects.CurseBurst(100f, 100f);
            effects.StunShock(100f, 100f, 72f);
            effects.ProjectileTrail(ProjectileKind.Arrow, 100f, 100f);
            effects.ProjectileTrail(ProjectileKind.Cannonball, 100f, 100f);
            effects.ProjectileTrail(ProjectileKind.MagicOrb, 100f, 100f);
            effects.ProjectileTrail(ProjectileKind.IceShard, 100f, 100f);
            effects.WaterSparkle(100f, 100f);
            effects.AmbientMote(100f, 100f, new Color(255, 200, 120, 255));
            Assert.True(effects.ParticleCount > 100);
            effects.FloatingText(100f, 100f, "TEST", accent, 0.7f, 1f);
            Assert.Single(effects.FloatingTexts);
            effects.Update(0.2f);
            Assert.True(effects.ParticleCount > 0);
            effects.Update(3f);
            Assert.Empty(effects.FloatingTexts);

            for (int i = 0; i < 300; i++)
            {
                effects.FloatingText(1f, 1f, i.ToString(), accent);
                effects.Explosion(100f, 100f, 20f);
            }

            Assert.True(effects.FloatingTexts.Count <= TowerConfig.MaxFloatingTexts);
            Assert.True(effects.ParticleCount <= TowerConfig.ParticleCapacity);
        }

        /// <summary>Verifies every screen and gameplay visualization renders without throwing.</summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenWorldAndDebugWithoutThrowing()
        {
            TowerDirector director = new TowerDirector();
            TowerGame game = director.Game;
            Assert.True(director.HasImageForTest("Tiles/grass_1.bmp"));
            Assert.True(director.HasImageForTest("Towers/archer_idle_l1.bmp"));
            Assert.True(director.HasImageForTest("Enemies/boss.bmp"));
            Assert.True(director.HasImageForTest("UI/bg_title.bmp"));
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.MainMenu.Select(1);
            game.MenuActivate();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.MenuBack();

            game.MainMenu.Select(2);
            game.MenuActivate();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.CloseOptions();

            game.StartGame();
            game.SetWavePrepForTest(999f);
            game.GrantGoldForTest(2000);
            game.TryBuildTower(TowerKind.Archer, 7, 5);
            game.TryBuildTower(TowerKind.Cannon, 8, 5);
            game.TryBuildTower(TowerKind.Magic, 6, 5);
            game.TryBuildTower(TowerKind.Ice, 4, 5);
            game.TryBuildTower(TowerKind.Lightning, 3, 6);
            game.SpawnEnemyAtForTest(EnemyKind.Goblin, 150f, 164f);
            game.SpawnEnemyAtForTest(EnemyKind.Runner, 170f, 164f);
            game.SpawnEnemyAtForTest(EnemyKind.Orc, 130f, 164f);
            game.SpawnEnemyAtForTest(EnemyKind.Tank, 190f, 164f);
            game.SpawnEnemyAtForTest(EnemyKind.FlyingBat, 150f, 124f);
            game.SpawnEnemyAtForTest(EnemyKind.DarkMage, 110f, 164f);
            game.SpawnEnemyAtForTest(EnemyKind.Boss, 210f, 164f);
            game.SelectTowerAtCell(7, 5);
            game.CycleSelectedTargeting();

            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.SelectBuild(TowerKind.Magic);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.CancelBuild();

            game.SetDebug(true);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.SetDebug(false);

            game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Resume();

            game.JumpToWaveForTest(WaveCatalog.Count - 1, true);
            game.ClearEnemiesForTest();
            game.ClearSpawnQueueForTest();
            game.Update(0.02f);
            Assert.Equal(TowerScreen.Victory, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.StartGame();
            game.SetBaseHealthForTest(1);
            game.SpawnEnemyAtForTest(EnemyKind.Goblin, game.Map.CellCenterX(24), game.Map.CellCenterY(7));
            Step(game, 0.7f);
            Assert.Equal(TowerScreen.GameOver, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
        }

        /// <summary>Verifies every referenced sprite, tile, decoration, UI, enemy sheet and sound is in the embedded pack.</summary>
        [Fact]
        public void Assets_ShouldContainAllReferencedResourcesInEmbeddedPack()
        {
            using Stream stream = typeof(TowerGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                names.Add(entry.FullName.Replace('\\', '/'));
                names.Add(entry.Name);
            }

            void Require(string resource)
            {
                string file = Path.GetFileName(resource);
                Assert.True(names.Contains(resource) || names.Contains(file), "Missing asset: " + resource);
            }

            for (int i = 1; i <= 4; i++)
            {
                Require("Tiles/grass_" + i + ".bmp");
            }

            Require("Tiles/forest.bmp");
            Require("Tiles/buildable.bmp");
            Require("Tiles/water_1.bmp");
            Require("Tiles/water_2.bmp");
            Require("Tiles/bridge.bmp");
            Require("Tiles/base_floor.bmp");
            for (int i = 0; i < 16; i++)
            {
                Require("Tiles/path_mask_" + i + ".bmp");
            }

            foreach (string decor in new[]
                     {
                         "tree_1.bmp", "tree_2.bmp", "bush.bmp", "rock_1.bmp", "rock_2.bmp", "flower_1.bmp",
                         "flower_2.bmp", "flower_3.bmp", "lilypad.bmp", "reeds.bmp", "stump.bmp", "torch_1.bmp",
                         "torch_2.bmp"
                     })
            {
                Require("Decor/" + decor);
            }

            string[] towerKeys = { "archer", "cannon", "magic", "ice", "lightning" };
            foreach (string key in towerKeys)
            {
                for (int level = 1; level <= 3; level++)
                {
                    Require("Towers/" + key + "_idle_l" + level + ".bmp");
                    Require("Towers/" + key + "_attack_l" + level + ".bmp");
                }
            }

            foreach (EnemyDef enemy in EnemyCatalog.All)
            {
                Require(enemy.SpriteResource);
            }

            Require("Projectiles/arrow.bmp");
            Require("Projectiles/cannonball.bmp");
            Require("Projectiles/magic_orb.bmp");
            Require("Projectiles/ice_shard.bmp");
            Require("Effects/spawn_portal_1.bmp");
            Require("Effects/spawn_portal_2.bmp");
            Require("Base/bastion.bmp");
            Require("Base/bastion_cracks.bmp");
            Require("Base/core_1.bmp");
            Require("Base/core_2.bmp");
            Require("UI/app.bmp");
            Require("UI/bg_title.bmp");
            Require("UI/ui_gold.bmp");
            Require("UI/ui_core.bmp");
            Require("UI/ui_wave.bmp");

            AudioLibrary library = TowerAudioCatalog.BuildLibrary();
            foreach (Alis.Core.Audio.AudioClip clip in library.Clips)
            {
                Require(clip.Resource);
            }
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(EnemyEntity a, EnemyEntity b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
