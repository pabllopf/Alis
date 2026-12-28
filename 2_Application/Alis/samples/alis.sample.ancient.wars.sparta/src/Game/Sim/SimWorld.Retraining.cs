//  --------------------------------------------------------------------------
//  File:SimWorld.Retraining.cs
//  Alis Sample RTS - paid retraining of existing units under a new loadout
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>Finds the completed owned building that should retrain a unit type for the requested loadout.</summary>
        /// <param name="playerId">Owner player id.</param>
        /// <param name="unitDefId">Unit definition id.</param>
        /// <param name="loadout">Requested loadout.</param>
        /// <returns>A matching training building, or null when none is available.</returns>
        public Building FindRetrainBuilding(int playerId, string unitDefId, Loadout loadout)
        {
            if (playerId < 0 || playerId >= Players.Count || Players[playerId] == null || string.IsNullOrEmpty(unitDefId))
            {
                return null;
            }

            bool primaryRanged = Db.TryEquipment(loadout.Primary ?? string.Empty, out EquipmentDef primary) && primary != null && primary.Ranged;
            Building fallback = null;
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building == null || building.IsDead || building.OwnerId != playerId || !building.Complete ||
                    building.Def == null || !building.Def.Trains.Contains(unitDefId))
                {
                    continue;
                }

                bool rangedBuilding = building.Def.TrainingMode == "ranged";
                if (rangedBuilding == primaryRanged)
                {
                    return building;
                }

                if (fallback == null)
                {
                    fallback = building;
                }
            }

            return fallback;
        }

        /// <summary>Starts a paid retraining order that blocks the unit until the new loadout is ready.</summary>
        /// <param name="command">Retraining command.</param>
        private void HandleRetrainUnit(RetrainUnitCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!Db.TryUnit(command.UnitDefId, out UnitDef def))
            {
                return;
            }

            string defName = Localization.Loc.T(def.Name);
            if (!UnitDesigner.CanDesign(def))
            {
                if (player.IsHuman) Alert("alert.loadout_not_editable", AlertKind.Warning);
                return;
            }

            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id ||
                !building.Complete || building.Def == null || !building.Def.Trains.Contains(def.Id))
            {
                if (player.IsHuman) Alert("alert.retrain_needs_building", AlertKind.Warning, defName);
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            units.RemoveAll(u => u.DefId != def.Id);
            if (units.Count == 0)
            {
                if (player.IsHuman) Alert("alert.retrain_no_units", AlertKind.Warning);
                return;
            }

            Loadout requested = new Loadout(command.Loadout.Primary, command.Loadout.Secondary, command.Loadout.Shield);
            units.RemoveAll(u => u.Loadout.Equals(requested));
            if (units.Count == 0)
            {
                if (player.IsHuman) Alert("alert.retrain_same_loadout", AlertKind.Info);
                return;
            }

            UnitTrainPlan plan = UnitDesigner.PlanRetrain(Db, player, def, building.Def, requested, units.Count);
            if (!plan.IsValid)
            {
                if (player.IsHuman) Alert(plan.ErrorKey, AlertKind.Warning);
                return;
            }

            if (!Spend(player, plan.Gold, plan.Wood, plan.Food))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources", AlertKind.Warning);
                return;
            }

            UnitDesigner.ConsumeStock(player, plan);
            float duration = MathF.Max(0.1f, plan.Seconds);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Retraining;
                unit.IsRetraining = true;
                unit.RetrainRemaining = duration;
                unit.RetrainTotal = duration;
                unit.RetrainLoadout = requested;
                unit.RetrainBuildingId = building.Id;
                unit.Anchor = unit.Pos;
                unit.HasAnchor = true;
                unit.QueuedMoves.Clear();
                unit.ChargeTravel = 0f;
                unit.HasPath = false;
                unit.Path = null;
                unit.DirectMove = false;
                unit.PathPending = false;
                Physics?.SetUnitVelocity(unit, Vector2.Zero);
            }

            if (player.IsHuman)
            {
                Alert("alert.retrain_started", AlertKind.Info, defName, duration);
            }
        }

        /// <summary>Advances active retraining orders and applies finished loadouts.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateRetraining(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || !unit.IsRetraining)
                {
                    continue;
                }

                unit.RetrainRemaining -= dt;
                if (unit.RetrainRemaining > 0f)
                {
                    continue;
                }

                unit.Loadout = unit.RetrainLoadout;
                unit.IsRetraining = false;
                unit.RetrainRemaining = 0f;
                unit.RetrainTotal = 0f;
                unit.RetrainLoadout = new Loadout(string.Empty, string.Empty, string.Empty);
                unit.RetrainBuildingId = -1;
                unit.WeaponPreference = WeaponPreference.Auto;
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.QueuedMoves.Clear();
                if (unit.State == UnitState.Retraining)
                {
                    unit.State = UnitState.Idle;
                }

                if (unit.OwnerId == HumanPlayerId)
                {
                    AlertAt(unit.Pos, "alert.retrain_completed", AlertKind.Success, unit.Def.Name);
                }
            }
        }
    }
}
