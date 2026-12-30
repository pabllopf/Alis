// --------------------------------------------------------------------------
//  File:TowerGame.Build.cs
//  Alis: Tower Defense - Last Bastion - building, upgrades, selling and targeting UI state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    /// The tower game class
    /// </summary>
    public sealed partial class TowerGame
    {
        /// <summary>Validates a potential tower placement without modifying state.</summary>
        /// <param name="kind">Tower kind to build.</param>
        /// <param name="cellX">Target cell X.</param>
        /// <param name="cellY">Target cell Y.</param>
        /// <returns>Validation result with player-facing reason.</returns>
        public BuildValidation EvaluateBuild(TowerKind kind, int cellX, int cellY)
        {
            TowerDef def = TowerCatalog.Get(kind);
            int cost = def.Cost;
            bool canAfford = Gold >= cost;
            if (Screen != TowerScreen.Playing)
            {
                return new BuildValidation(false, BuildBlockReason.InvalidTerrain, cost, canAfford, "NOT IN GAME");
            }

            if (!Map.IsInside(cellX, cellY))
            {
                return new BuildValidation(false, BuildBlockReason.OutOfBounds, cost, canAfford, "OUT OF BOUNDS");
            }

            GridCell cell = Map.GetCell(cellX, cellY);
            if (cell.Terrain != TileTerrain.Buildable)
            {
                return new BuildValidation(false, BuildBlockReason.InvalidTerrain, cost, canAfford,
                    "CAN'T BUILD ON " + TerrainLabel(cell.Terrain));
            }

            if (cell.Occupied)
            {
                return new BuildValidation(false, BuildBlockReason.Occupied, cost, canAfford, "CELL OCCUPIED");
            }

            if (HasGroundEnemyInCell(cellX, cellY))
            {
                return new BuildValidation(false, BuildBlockReason.Occupied, cost, canAfford, "ENEMY IN THE WAY");
            }

            if (_towers.Count >= TowerConfig.MaxTowers)
            {
                return new BuildValidation(false, BuildBlockReason.TowerLimit, cost, canAfford, "TOWER LIMIT REACHED");
            }

            if (!canAfford)
            {
                return new BuildValidation(false, BuildBlockReason.InsufficientGold, cost, false, "NOT ENOUGH GOLD");
            }

            if (!Map.CanAllSpawnsReachBase(cellX, cellY))
            {
                return new BuildValidation(false, BuildBlockReason.WouldBlockPath, cost, true,
                    "WOULD BLOCK THE ONLY ROUTE");
            }

            return new BuildValidation(true, BuildBlockReason.None, cost, true, "PLACE " + def.ShortName);
        }

        /// <summary>Selects a tower archetype for placement mode.</summary>
        /// <param name="kind">Tower kind.</param>
        /// <returns>True when placement mode started (requires enough gold).</returns>
        public bool SelectBuild(TowerKind kind)
        {
            if (Screen != TowerScreen.Playing)
            {
                return false;
            }

            TowerDef def = TowerCatalog.Get(kind);
            if (Gold < def.Cost)
            {
                ShowNotice("NOT ENOUGH GOLD - " + def.ShortName + " COSTS " + def.Cost, 1.7f);
                QueueSound("sfx_ui_deny");
                return false;
            }

            _selectedBuildKind = kind;
            _selectedTower = null;
            QueueSound("sfx_ui_click");
            return true;
        }

        /// <summary>Cancels placement mode.</summary>
        public void CancelBuild()
        {
            _selectedBuildKind = null;
        }

        /// <summary>Clears the selected tower panel.</summary>
        public void DeselectTower()
        {
            _selectedTower = null;
        }

        /// <summary>Attempts to build a tower on a cell after full validation.</summary>
        /// <param name="kind">Tower kind.</param>
        /// <param name="cellX">Cell X.</param>
        /// <param name="cellY">Cell Y.</param>
        /// <returns>True when built.</returns>
        public bool TryBuildTower(TowerKind kind, int cellX, int cellY)
        {
            BuildValidation validation = EvaluateBuild(kind, cellX, cellY);
            if (!validation.Valid)
            {
                ShowNotice(validation.Message, 1.6f);
                QueueSound("sfx_ui_deny");
                return false;
            }

            if (!TrySpendGold(validation.Cost))
            {
                ShowNotice("NOT ENOUGH GOLD", 1.6f);
                QueueSound("sfx_ui_deny");
                return false;
            }

            TowerEntity tower = new TowerEntity
            {
                Id = _nextTowerId++,
                Kind = kind,
                CellX = cellX,
                CellY = cellY,
                WorldX = Map.CellCenterX(cellX),
                WorldY = Map.CellCenterY(cellY),
                Level = 1,
                TotalInvested = validation.Cost,
                Targeting = TargetingMode.First,
                State = TowerState.Idle
            };
            Map.PlaceTower(cellX, cellY, tower.Id);
            _towers.Add(tower);
            _towerById[tower.Id] = tower;
            TowersBuilt++;
            _selectedBuildKind = null;
            _selectedTower = tower;
            RefreshEnemyPaths();
            _effects.BuildDust(tower.WorldX, tower.WorldY + 3f);
            _effects.FloatingText(tower.WorldX, tower.WorldY - 14f, "-" + validation.Cost + " GOLD",
                new Color(255, 214, 120, 255), 0.65f, 0.7f);
            QueueSound("sfx_build");
            return true;
        }

        /// <summary>Selects an existing tower at a grid cell.</summary>
        /// <param name="cellX">Cell X.</param>
        /// <param name="cellY">Cell Y.</param>
        /// <returns>True when a tower was selected.</returns>
        public bool SelectTowerAtCell(int cellX, int cellY)
        {
            GridCell cell = Map.GetCell(cellX, cellY);
            if (cell == null || !cell.Occupied || !_towerById.TryGetValue(cell.TowerId, out TowerEntity tower))
            {
                return false;
            }

            _selectedTower = tower;
            _selectedBuildKind = null;
            QueueSound("sfx_ui_click");
            return true;
        }

        /// <summary>Selects a tower at a world position.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>True when selected.</returns>
        public bool SelectTowerAtWorld(float worldX, float worldY)
        {
            return Map.WorldToCell(worldX, worldY, out int x, out int y) && SelectTowerAtCell(x, y);
        }

        /// <summary>Upgrades the selected tower if it is below level three and gold is sufficient.</summary>
        /// <returns>True when upgraded.</returns>
        public bool UpgradeSelectedTower()
        {
            TowerEntity tower = _selectedTower;
            if (tower == null)
            {
                return false;
            }

            if (tower.IsMaxLevel)
            {
                ShowNotice("TOWER IS AT MAXIMUM LEVEL", 1.4f);
                QueueSound("sfx_ui_deny");
                return false;
            }

            int cost = tower.UpgradeCost;
            if (Gold < cost)
            {
                ShowNotice("NOT ENOUGH GOLD TO UPGRADE", 1.5f);
                QueueSound("sfx_ui_deny");
                return false;
            }

            if (!TrySpendGold(cost))
            {
                return false;
            }

            tower.Level++;
            tower.TotalInvested += cost;
            tower.UpgradeFlashTimer = 0.55f;
            tower.State = TowerState.Upgrade;
            TowersUpgraded++;
            _effects.UpgradePulse(tower.WorldX, tower.WorldY, tower.Level);
            _effects.FloatingText(tower.WorldX, tower.WorldY - 18f, "LEVEL " + tower.Level + "!",
                new Color(255, 236, 150, 255), 0.78f, 0.85f);
            QueueSound("sfx_upgrade");
            return true;
        }

        /// <summary>Sells the selected tower for the configured refund ratio.</summary>
        /// <returns>Gold refunded, or 0 when nothing was sold.</returns>
        public int SellSelectedTower()
        {
            TowerEntity tower = _selectedTower;
            if (tower == null || Screen != TowerScreen.Playing)
            {
                return 0;
            }

            int refund = tower.GetSellRefund(SellRefundRatio);
            tower.State = TowerState.Destroyed;
            Map.RemoveTower(tower.CellX, tower.CellY, tower.Id);
            _towers.Remove(tower);
            _towerById.Remove(tower.Id);
            _selectedTower = null;
            AddGold(refund);
            TowersSold++;
            RefreshEnemyPaths();
            _effects.SellDust(tower.WorldX, tower.WorldY + 2f);
            _effects.FloatingText(tower.WorldX, tower.WorldY - 14f, "+" + refund + " GOLD",
                new Color(255, 228, 132, 255), 0.68f, 0.8f);
            QueueSound("sfx_sell");
            return refund;
        }

        /// <summary>Cycles the selected tower's targeting priority.</summary>
        /// <returns>New targeting mode, or null when no tower selected.</returns>
        public TargetingMode? CycleSelectedTargeting()
        {
            TowerEntity tower = _selectedTower;
            if (tower == null)
            {
                return null;
            }

            int next = ((int) tower.Targeting + 1) % 4;
            tower.Targeting = (TargetingMode) next;
            if (tower.CurrentTargetId != 0)
            {
                tower.CurrentTargetId = 0;
            }

            QueueSound("sfx_ui_click");
            return tower.Targeting;
        }

        /// <summary>Sets the selected tower's targeting priority directly.</summary>
        /// <param name="mode">Priority mode.</param>
        public void SetSelectedTargeting(TargetingMode mode)
        {
            if (_selectedTower != null)
            {
                _selectedTower.Targeting = mode;
                _selectedTower.CurrentTargetId = 0;
            }
        }

        /// <summary>Gets the next upgrade cost for a tower.</summary>
        /// <param name="tower">Tower or null.</param>
        /// <returns>Upgrade cost or 0.</returns>
        public int GetUpgradeCost(TowerEntity tower)
        {
            return tower == null ? 0 : tower.UpgradeCost;
        }

        /// <summary>Gets the sell value of a tower using the current refund ratio.</summary>
        /// <param name="tower">Tower or null.</param>
        /// <returns>Gold refund.</returns>
        public int GetSellValue(TowerEntity tower)
        {
            return tower == null ? 0 : tower.GetSellRefund(SellRefundRatio);
        }

        /// <summary>
        /// Hases the ground enemy in cell using the specified cell x
        /// </summary>
        /// <param name="cellX">The cell</param>
        /// <param name="cellY">The cell</param>
        /// <returns>The bool</returns>
        private bool HasGroundEnemyInCell(int cellX, int cellY)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity enemy = _enemies[i];
                if (!enemy.IsAlive || enemy.IsFlying)
                {
                    continue;
                }

                if (Map.WorldToCell(enemy.X, enemy.Y, out int ex, out int ey) && ex == cellX && ey == cellY)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Terrains the label using the specified terrain
        /// </summary>
        /// <param name="terrain">The terrain</param>
        /// <returns>The string</returns>
        private static string TerrainLabel(TileTerrain terrain)
        {
            switch (terrain)
            {
                case TileTerrain.Path:
                    return "THE ROAD";
                case TileTerrain.Grass:
                    return "GRASS";
                case TileTerrain.Water:
                    return "WATER";
                case TileTerrain.Rock:
                    return "ROCK";
                case TileTerrain.Blocked:
                    return "TREES";
                case TileTerrain.Base:
                    return "THE FORTRESS";
                default:
                    return "THIS TERRAIN";
            }
        }

        /// <summary>
        /// Sets the gold for test using the specified gold
        /// </summary>
        /// <param name="gold">The gold</param>
        internal void SetGoldForTest(int gold)
        {
            Gold = Math.Max(0, gold);
        }

        /// <summary>
        /// Grants the gold for test using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        internal void GrantGoldForTest(int amount)
        {
            AddGold(amount);
        }

        /// <summary>
        /// Sets the base health for test using the specified health
        /// </summary>
        /// <param name="health">The health</param>
        internal void SetBaseHealthForTest(int health)
        {
            BaseHealth = Math.Max(0, Math.Min(BaseMaxHealth, health));
        }
    }
}
