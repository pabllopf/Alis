//  --------------------------------------------------------------------------
//  File:UnitDesigner.cs
//  Alis Sample RTS - unit designer loadout validation, variable costs and loot stock
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    ///     Pure rules for the unit designer: which loadouts are legal, how loot stock discounts them and
    ///     how equipment adds cost and time. Shared by the simulation and the HUD preview.
    /// </summary>
    public static class UnitDesigner
    {
        /// <summary>Fraction of the equipment gold cost added when using a researched (non-stock) piece.</summary>
        public const float GoldSurchargeFactor = 0.5f;

        /// <summary>Fraction of the equipment wood cost added when using a researched (non-stock) piece.</summary>
        public const float WoodSurchargeFactor = 0.5f;

        /// <summary>Fraction of the equipment crafting time added when using a researched (non-stock) piece.</summary>
        public const float TimeSurchargeFactor = 0.25f;

        /// <summary>True when the unit type supports choosing equipment in the designer.</summary>
        /// <param name="def">Unit definition.</param>
        /// <returns>True when weapons or a shield can be configured.</returns>
        public static bool CanDesign(UnitDef def) => def != null && (def.CanEquipWeapons || def.CanEquipShield);

        /// <summary>True when the player can field a piece: researched/initial, crafted or available as loot stock.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="equipmentId">Equipment id.</param>
        /// <returns>True when the piece is usable at least once.</returns>
        public static bool HasAccess(PlayerState player, string equipmentId)
        {
            if (player == null || string.IsNullOrEmpty(equipmentId))
            {
                return false;
            }

            return player.AvailableEquipment.Contains(equipmentId) || player.LootStockOf(equipmentId) > 0;
        }

        /// <summary>Plans a training order, validating the loadout and calculating its variable cost and time.</summary>
        /// <param name="db">Game database.</param>
        /// <param name="player">Player paying for the unit.</param>
        /// <param name="def">Unit definition.</param>
        /// <param name="building">Building that trains the unit (may be null for previews).</param>
        /// <param name="loadout">Requested loadout.</param>
        /// <param name="custom">False to use the unchanged default training cost and time.</param>
        /// <returns>The plan with cost, time, stock usage or the first validation error.</returns>
        public static UnitTrainPlan Plan(GameDatabase db, PlayerState player, UnitDef def, BuildingDef building, Loadout loadout, bool custom)
        {
            return PlanCopies(db, player, def, building, loadout, custom, 1);
        }

        /// <summary>
        ///     Plans a retraining order for existing units. Each copy pays the training cost and the
        ///     shape is trained in parallel; stock pieces are consumed per copy and researched pieces
        ///     add their surcharge to every copy that cannot use loot stock.
        /// </summary>
        /// <param name="db">Game database.</param>
        /// <param name="player">Player paying for the retraining.</param>
        /// <param name="def">Unit definition being retrained.</param>
        /// <param name="building">Training building performing the order.</param>
        /// <param name="loadout">New loadout.</param>
        /// <param name="copies">Number of selected units to retrain.</param>
        /// <returns>The combined plan with cost, time, stock usage or the first validation error.</returns>
        public static UnitTrainPlan PlanRetrain(GameDatabase db, PlayerState player, UnitDef def, BuildingDef building, Loadout loadout, int copies)
        {
            if (copies < 1)
            {
                return UnitTrainPlan.Invalid("alert.retrain_no_units");
            }

            return PlanCopies(db, player, def, building, loadout, true, copies);
        }

        /// <summary>
        /// Plans the copies using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="player">The player</param>
        /// <param name="def">The def</param>
        /// <param name="building">The building</param>
        /// <param name="loadout">The loadout</param>
        /// <param name="custom">The custom</param>
        /// <param name="copies">The copies</param>
        /// <returns>The plan</returns>
        private static UnitTrainPlan PlanCopies(GameDatabase db, PlayerState player, UnitDef def, BuildingDef building, Loadout loadout, bool custom, int copies)
        {
            int safeCopies = Math.Max(1, copies);
            UnitTrainPlan plan = new UnitTrainPlan
            {
                Gold = def.Gold * safeCopies,
                Wood = def.Wood * safeCopies,
                Food = def.Food * safeCopies,
                Seconds = def.TrainSeconds,
                ErrorKey = string.Empty,
                StockPieces = Array.Empty<string>()
            };
            if (!custom)
            {
                return plan;
            }

            if (!CanDesign(def))
            {
                plan.ErrorKey = "alert.loadout_not_editable";
                return plan;
            }

            string primary = loadout.Primary ?? string.Empty;
            string secondary = loadout.Secondary ?? string.Empty;
            string shield = loadout.Shield ?? string.Empty;

            if (def.CanEquipWeapons && string.IsNullOrEmpty(primary))
            {
                plan.ErrorKey = "alert.loadout_primary_required";
                return plan;
            }

            if (!def.CanEquipWeapons && (!string.IsNullOrEmpty(primary) || !string.IsNullOrEmpty(secondary)))
            {
                plan.ErrorKey = "alert.loadout_not_editable";
                return plan;
            }

            if (!def.CanEquipShield && !string.IsNullOrEmpty(shield))
            {
                plan.ErrorKey = "alert.loadout_not_editable";
                return plan;
            }

            EquipmentDef primaryDef = null;
            if (!string.IsNullOrEmpty(primary))
            {
                if (!TryValidPiece(db, primary, "weapon", out primaryDef) || primary == "fists")
                {
                    plan.ErrorKey = "alert.equipment_not_available";
                    return plan;
                }

                if (building != null && building.TrainingMode == "ranged" && !primaryDef.Ranged)
                {
                    plan.ErrorKey = "alert.ranged_loadout_required";
                    return plan;
                }
            }

            if (primaryDef != null && primaryDef.Ranged && !string.IsNullOrEmpty(shield))
            {
                plan.ErrorKey = "alert.no_shield_with_bow";
                return plan;
            }

            if (primaryDef != null && primaryDef.TwoHanded && !primaryDef.Ranged && !string.IsNullOrEmpty(shield))
            {
                plan.ErrorKey = "alert.no_shield_with_two_handed";
                return plan;
            }

            EquipmentDef secondaryDef = null;
            if (!string.IsNullOrEmpty(secondary))
            {
                if (!TryValidPiece(db, secondary, "weapon", out secondaryDef) || secondary == "fists")
                {
                    plan.ErrorKey = "alert.equipment_not_available";
                    return plan;
                }

                if (secondary == primary)
                {
                    plan.ErrorKey = "alert.weapon_two_slots";
                    return plan;
                }

                if (secondaryDef.TwoHanded && !string.IsNullOrEmpty(shield))
                {
                    plan.ErrorKey = "alert.no_shield_with_two_handed";
                    return plan;
                }
            }

            EquipmentDef shieldDef = null;
            if (!string.IsNullOrEmpty(shield))
            {
                if (!TryValidPiece(db, shield, "shield", out shieldDef))
                {
                    plan.ErrorKey = "alert.equipment_not_available";
                    return plan;
                }
            }

            List<string> stockPieces = new List<string>();
            if (!AddPieceCost(player, primaryDef, ref plan, stockPieces, safeCopies))
            {
                return plan;
            }

            if (!AddPieceCost(player, secondaryDef, ref plan, stockPieces, safeCopies))
            {
                return plan;
            }

            if (!AddPieceCost(player, shieldDef, ref plan, stockPieces, safeCopies))
            {
                return plan;
            }

            plan.StockPieces = stockPieces.ToArray();
            return plan;
        }

        /// <summary>Consumes the loot pieces reserved by a valid plan.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="plan">Previously validated plan.</param>
        public static void ConsumeStock(PlayerState player, UnitTrainPlan plan)
        {
            if (player == null || plan.StockPieces == null)
            {
                return;
            }

            for (int i = 0; i < plan.StockPieces.Length; i++)
            {
                ConsumeOne(player, plan.StockPieces[i]);
            }
        }

        /// <summary>Consumes one salvaged copy of an equipment piece, if present.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="equipmentId">Equipment id.</param>
        public static void ConsumeOne(PlayerState player, string equipmentId)
        {
            if (player == null || string.IsNullOrEmpty(equipmentId))
            {
                return;
            }

            int count = player.LootStockOf(equipmentId);
            if (count <= 0)
            {
                return;
            }

            if (count == 1)
            {
                player.LootStock.Remove(equipmentId);
            }
            else
            {
                player.LootStock[equipmentId] = count - 1;
            }
        }

        /// <summary>Gold received when selling one salvaged copy of an equipment piece (half its value).</summary>
        /// <param name="def">Equipment definition.</param>
        /// <returns>Gold gained per sold item.</returns>
        public static int SellValue(EquipmentDef def)
        {
            if (def == null)
            {
                return 0;
            }

            int baseValue = def.Value > 0 ? def.Value : def.CostGold;
            return Math.Max(0, baseValue / 2);
        }

        /// <summary>Adds one salvaged piece to the player's loot stock.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="equipmentId">Equipment id.</param>
        public static void AddStock(PlayerState player, string equipmentId)
        {
            if (player == null || string.IsNullOrEmpty(equipmentId))
            {
                return;
            }

            player.LootStock[equipmentId] = player.LootStockOf(equipmentId) + 1;
        }

        /// <summary>
        /// Tries the valid piece using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="equipmentId">The equipment id</param>
        /// <param name="kind">The kind</param>
        /// <param name="def">The def</param>
        /// <returns>The bool</returns>
        private static bool TryValidPiece(GameDatabase db, string equipmentId, string kind, out EquipmentDef def)
        {
            def = null;
            return db.TryEquipment(equipmentId, out def) && def.Kind == kind && !def.Hidden;
        }

        /// <summary>
        /// Adds the piece cost using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="piece">The piece</param>
        /// <param name="plan">The plan</param>
        /// <param name="stockPieces">The stock pieces</param>
        /// <param name="copies">The copies</param>
        /// <returns>The bool</returns>
        private static bool AddPieceCost(PlayerState player, EquipmentDef piece, ref UnitTrainPlan plan, List<string> stockPieces, int copies)
        {
            if (piece == null)
            {
                return true;
            }

            int useStock = Math.Min(player.LootStockOf(piece.Id), Math.Max(1, copies));
            for (int i = 0; i < useStock; i++)
            {
                stockPieces.Add(piece.Id);
            }

            int researched = Math.Max(0, copies - useStock);
            if (researched > 0)
            {
                if (!player.AvailableEquipment.Contains(piece.Id))
                {
                    plan.ErrorKey = "alert.equipment_not_available";
                    return false;
                }

                plan.Gold += (int) MathF.Ceiling(piece.CostGold * GoldSurchargeFactor) * researched;
                plan.Wood += (int) MathF.Ceiling(piece.CostWood * WoodSurchargeFactor) * researched;
                plan.Seconds += piece.CraftSeconds * TimeSurchargeFactor;
            }

            return true;
        }
    }
}
