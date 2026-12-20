//  --------------------------------------------------------------------------
//  File:StatusEffects.cs
//  Alis Sample RTS - timed statuses and area damage/support abilities
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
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
}
