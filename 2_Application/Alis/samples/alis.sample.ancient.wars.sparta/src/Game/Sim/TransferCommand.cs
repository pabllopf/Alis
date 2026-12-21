//  --------------------------------------------------------------------------
//  File:TransferCommand.cs
//  Alis Sample RTS - diplomacy gift/transfer of resources to another player
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Transfers gold, wood and food from the issuing player to another player.</summary>
    public sealed class TransferCommand : SimCommand
    {
        /// <summary>Recipient player id.</summary>
        public int TargetPlayerId { get; set; } = -1;
        /// <summary>Gold amount to send.</summary>
        public int Gold { get; set; }
        /// <summary>Wood amount to send.</summary>
        public int Wood { get; set; }
        /// <summary>Food amount to send.</summary>
        public int Food { get; set; }
    }
}
