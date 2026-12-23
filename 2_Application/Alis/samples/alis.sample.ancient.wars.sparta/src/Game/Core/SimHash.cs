//  --------------------------------------------------------------------------
//  File:SimHash.cs
//  Alis Sample RTS - stable hash of the simulation state for determinism checks
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>
    ///     Computes a stable 64-bit FNV-1a hash over the relevant simulation state. Two runs with
    ///     the same seed and commands must produce the same hash on every tick.
    /// </summary>
    public static class SimHash
    {
        /// <summary>
        /// The fnv offset
        /// </summary>
        private const ulong FnvOffset = 14695981039346656037UL;
        /// <summary>
        /// The fnv prime
        /// </summary>
        private const ulong FnvPrime = 1099511628211UL;

        /// <summary>Hashes tick, RNG state, players, units, buildings, nodes and corpses.</summary>
        /// <param name="world">World to hash.</param>
        /// <returns>The 64-bit state hash.</returns>
        public static ulong Compute(SimWorld world)
        {
            ulong hash = FnvOffset;
            hash = Mix(hash, world.Tick);
            hash = Mix(hash, BitConverter.SingleToInt32Bits(world.Time));
            hash = Mix(hash, world.Rng.State);

            foreach (PlayerState player in world.Players)
            {
                if (player == null) continue;
                hash = Mix(hash, player.Id);
                hash = Mix(hash, player.Team);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(player.Gold));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(player.Wood));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(player.Food));
                hash = Mix(hash, player.TotalGoldCollected.GetHashCode());
                hash = Mix(hash, player.Techs.Count);
                hash = Mix(hash, player.AvailableEquipment.Count);
                hash = Mix(hash, player.AutoRepair ? 1 : 0);
                List<string> stockKeys = new List<string>(player.LootStock.Keys);
                stockKeys.Sort(StringComparer.Ordinal);
                hash = Mix(hash, stockKeys.Count);
                for (int i = 0; i < stockKeys.Count; i++)
                {
                    hash = MixString(hash, stockKeys[i]);
                    hash = Mix(hash, player.LootStock[stockKeys[i]]);
                }

                List<string> fallenKeys = new List<string>(player.FallenHeroes);
                fallenKeys.Sort(StringComparer.Ordinal);
                hash = Mix(hash, fallenKeys.Count);
                for (int i = 0; i < fallenKeys.Count; i++)
                {
                    hash = MixString(hash, fallenKeys[i]);
                }

                List<string> unlockedKeys = new List<string>(player.UnlockedUnits);
                unlockedKeys.Sort(StringComparer.Ordinal);
                hash = Mix(hash, unlockedKeys.Count);
                for (int i = 0; i < unlockedKeys.Count; i++)
                {
                    hash = MixString(hash, unlockedKeys[i]);
                }
            }

            foreach (Unit unit in world.Units)
            {
                hash = Mix(hash, unit.Id);
                hash = Mix(hash, unit.OwnerId);
                hash = MixString(hash, unit.DefId);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Pos.X));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Pos.Y));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Hp));
                hash = Mix(hash, (int) unit.State);
                hash = Mix(hash, (int) unit.Order);
                hash = Mix(hash, unit.TargetId);
                hash = Mix(hash, (int) unit.Stance);
                hash = Mix(hash, unit.HasFormationFacing ? 1 : 0);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.FormationFacing));
                hash = Mix(hash, unit.Level);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Xp));
                hash = Mix(hash, unit.PendingSkillPicks);
                hash = Mix(hash, unit.VeteranLevel);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.VeterancyXp));
                hash = Mix(hash, unit.LearnedHeroSkills.Count);
                hash = Mix(hash, unit.QueuedMoves != null ? unit.QueuedMoves.Count : 0);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillDamageBonus));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillAuraBonus));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillAuraRadius));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillArmorBonus));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillAbilityRadiusBonus));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillCooldownReduction));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.SkillAbilityPowerBonus));
                hash = MixString(hash, unit.Loadout.Primary);
                hash = MixString(hash, unit.Loadout.Secondary);
                hash = MixString(hash, unit.Loadout.Shield);
                hash = Mix(hash, unit.IsRetraining ? 1 : 0);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.RetrainRemaining));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.RetrainTotal));
                hash = Mix(hash, unit.RetrainBuildingId);
                hash = MixString(hash, unit.RetrainLoadout.Primary ?? string.Empty);
                hash = MixString(hash, unit.RetrainLoadout.Secondary ?? string.Empty);
                hash = MixString(hash, unit.RetrainLoadout.Shield ?? string.Empty);
                hash = Mix(hash, unit.GarrisonBuildingId);
                hash = Mix(hash, unit.Statuses.Count);
                for (int i = 0; i < unit.Statuses.Count; i++)
                {
                    hash = Mix(hash, (int) unit.Statuses[i].Kind);
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Statuses[i].TimeLeft));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(unit.Statuses[i].Magnitude));
                }
            }

            foreach (Building building in world.Buildings)
            {
                hash = Mix(hash, building.Id);
                hash = Mix(hash, building.OwnerId);
                hash = MixString(hash, building.DefId);
                hash = Mix(hash, building.Col);
                hash = Mix(hash, building.Row);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(building.Hp));
                hash = Mix(hash, building.Complete ? 1 : 0);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(building.BuildProgress));
                hash = Mix(hash, building.Queue.Count);
                hash = Mix(hash, building.Workers.Count);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(building.BurnTime));
                hash = Mix(hash, building.GateOpen ? 1 : 0);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(building.AttackCooldown));
                hash = Mix(hash, building.Garrison.Count);
                for (int i = 0; i < building.Garrison.Count; i++)
                {
                    hash = Mix(hash, building.Garrison[i]);
                }
            }

            foreach (ResourceNode node in world.Nodes)
            {
                hash = Mix(hash, node.Id);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Amount));
                hash = Mix(hash, node.Depleted ? 1 : 0);
                if (node.IsHunt)
                {
                    hash = MixString(hash, node.Species ?? string.Empty);
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Center.X));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Center.Y));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Home.X));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Home.Y));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.MoveTarget.X));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.MoveTarget.Y));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.IdleTimer));
                    hash = Mix(hash, BitConverter.SingleToInt32Bits(node.Facing));
                }
            }

            foreach (Corpse corpse in world.Corpses)
            {
                hash = Mix(hash, corpse.Id);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(corpse.Pos.X));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(corpse.Pos.Y));
            }

            foreach (HealingZone zone in world.HealingZones)
            {
                hash = Mix(hash, zone.Id);
                hash = Mix(hash, zone.OwnerId);
                hash = Mix(hash, BitConverter.SingleToInt32Bits(zone.Pos.X));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(zone.Pos.Y));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(zone.Radius));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(zone.TimeLeft));
                hash = Mix(hash, BitConverter.SingleToInt32Bits(zone.HealPerSecond));
            }

            return hash;
        }

        /// <summary>Returns the hash formatted as 16 hexadecimal digits.</summary>
        /// <param name="world">World to hash.</param>
        public static string ComputeHex(SimWorld world) => Compute(world).ToString("X16", CultureInfo.InvariantCulture);

        /// <summary>
        /// Mixes the hash
        /// </summary>
        /// <param name="hash">The hash</param>
        /// <param name="value">The value</param>
        /// <returns>The ulong</returns>
        private static ulong Mix(ulong hash, ulong value)
        {
            hash ^= value;
            return hash * FnvPrime;
        }

        /// <summary>
        /// Mixes the hash
        /// </summary>
        /// <param name="hash">The hash</param>
        /// <param name="value">The value</param>
        /// <returns>The ulong</returns>
        private static ulong Mix(ulong hash, int value)
        {
            hash ^= (uint) value;
            return hash * FnvPrime;
        }

        /// <summary>
        /// Mixes the string using the specified hash
        /// </summary>
        /// <param name="hash">The hash</param>
        /// <param name="value">The value</param>
        /// <returns>The hash</returns>
        private static ulong MixString(ulong hash, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return Mix(hash, 0x7FFF);
            }

            byte[] bytes = Encoding.UTF8.GetBytes(value);
            for (int i = 0; i < bytes.Length; i++)
            {
                hash ^= bytes[i];
                hash *= FnvPrime;
            }

            return hash;
        }
    }
}
