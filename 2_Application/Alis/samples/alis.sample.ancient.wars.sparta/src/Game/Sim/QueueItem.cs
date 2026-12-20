//  --------------------------------------------------------------------------
//  File:SimEntities.cs
//  Alis Sample RTS - mutable simulation entities and player state
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>One entry of a building production/research/craft queue.</summary>
    public sealed class QueueItem
    {
        /// <summary>Kind of work performed by this entry.</summary>
        public QueueKind Kind { get; set; }

        /// <summary>Unit, technology or equipment id depending on <see cref="Kind" />.</summary>
        public string DefId { get; set; } = string.Empty;

        /// <summary>Seconds left before completion.</summary>
        public float Remaining { get; set; }

        /// <summary>Total seconds of the task, used for progress bars.</summary>
        public float Total { get; set; }

        /// <summary>True when the unit was designed with an explicit loadout.</summary>
        public bool HasCustomLoadout { get; set; }

        /// <summary>Loadout chosen in the unit designer (used when <see cref="HasCustomLoadout" /> is true).</summary>
        public Loadout Loadout { get; set; }

        /// <summary>Gold refunded if this queue entry is cancelled.</summary>
        public int RefundGold { get; set; }
        /// <summary>Wood refunded if this queue entry is cancelled.</summary>
        public int RefundWood { get; set; }
        /// <summary>Food refunded if this queue entry is cancelled.</summary>
        public int RefundFood { get; set; }
        /// <summary>Loot stock pieces consumed for this entry and restored on cancellation.</summary>
        public string[] StockPieces { get; set; }

        /// <summary>Creates a queue entry.</summary>
        public QueueItem(QueueKind kind, string defId, float total)
        {
            Kind = kind;
            DefId = defId;
            Total = total;
            Remaining = total;
        }
    }
}
