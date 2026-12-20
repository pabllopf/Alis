//  --------------------------------------------------------------------------
//  File:StatusEffects.cs
//  Alis Sample RTS - timed statuses and area damage/support abilities
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Kinds of timed statuses a support ability or area attack can apply.</summary>
    public enum StatusKind
    {
        /// <summary>Deals damage over time.</summary>
        Poison,
        /// <summary>Deals fire damage over time.</summary>
        Burn,
        /// <summary>The unit cannot attack or acquire targets.</summary>
        Blindness,
        /// <summary>Reduces movement speed by the magnitude fraction.</summary>
        Slow,
        /// <summary>Reduces armour by the magnitude fraction.</summary>
        ArmorBreak,
        /// <summary>Increases outgoing damage by the magnitude fraction.</summary>
        DamageBuff,
        /// <summary>Restores health over time at the magnitude per second.</summary>
        Regen
    }

    /// <summary>One active timed status on a unit.</summary>
    public sealed class StatusEffect
    {
        /// <summary>Status kind.</summary>
        public StatusKind Kind;
        /// <summary>Seconds left before the status expires.</summary>
        public float TimeLeft;
        /// <summary>Magnitude: DPS, speed factor, armour fraction or damage bonus depending on kind.</summary>
        public float Magnitude;
        /// <summary>Owner of the source unit that applied the status.</summary>
        public int SourceOwnerId;
    }

    /// <summary>Parses status identifiers used in data files.</summary>
    public static class StatusRules
    {
        /// <summary>Maps a data string to a status kind.</summary>
        /// <param name="id">Status id (poison, burn, blindness, slow, armorBreak, damageBuff, regen).</param>
        /// <param name="kind">Receives the parsed kind.</param>
        /// <returns>True when the id is valid.</returns>
        public static bool TryParseStatus(string id, out StatusKind kind)
        {
            switch (id)
            {
                case "poison": kind = StatusKind.Poison; return true;
                case "burn": kind = StatusKind.Burn; return true;
                case "blindness": kind = StatusKind.Blindness; return true;
                case "slow": kind = StatusKind.Slow; return true;
                case "armorBreak": kind = StatusKind.ArmorBreak; return true;
                case "damageBuff": kind = StatusKind.DamageBuff; return true;
                case "regen": kind = StatusKind.Regen; return true;
                default: kind = StatusKind.Poison; return false;
            }
        }
    }

    /// <summary>Timed visibility pulse created by scrying/support abilities.</summary>
    public sealed class VisibilityPulse
    {
        /// <summary>Player that receives the vision.</summary>
        public int OwnerId;
        /// <summary>Centre of the pulse in simulation coordinates.</summary>
        public Vector2 Center;
        /// <summary>Vision radius in tiles.</summary>
        public float Radius;
        /// <summary>Simulation time at which the pulse expires.</summary>
        public float ExpireTime;
    }

    /// <summary>Status storage helpers shared by units and abilities (kept on the unit itself).</summary>
    public static class StatusQueries
    {
        /// <summary>True when the unit has at least one active status of the given kind.</summary>
        public static bool Has(Unit unit, StatusKind kind)
        {
            if (unit?.Statuses == null)
            {
                return false;
            }

            for (int i = 0; i < unit.Statuses.Count; i++)
            {
                if (unit.Statuses[i].Kind == kind && unit.Statuses[i].TimeLeft > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets the strongest magnitude of a status kind on the unit.</summary>
        public static bool TryGetMagnitude(Unit unit, StatusKind kind, out float magnitude)
        {
            magnitude = 0f;
            if (unit?.Statuses == null)
            {
                return false;
            }

            bool found = false;
            for (int i = 0; i < unit.Statuses.Count; i++)
            {
                StatusEffect status = unit.Statuses[i];
                if (status.Kind == kind && status.TimeLeft > 0f && (!found || status.Magnitude > magnitude))
                {
                    magnitude = status.Magnitude;
                    found = true;
                }
            }

            return found;
        }
    }
}
