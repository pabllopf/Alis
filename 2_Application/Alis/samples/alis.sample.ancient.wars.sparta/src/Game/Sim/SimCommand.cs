//  --------------------------------------------------------------------------
//  File:SimCommands.cs
//  Alis Sample RTS - player and AI commands applied at the start of a tick
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Base class of every command accepted by the simulation.</summary>
    public abstract class SimCommand
    {
        /// <summary>Player issuing the command.</summary>
        public int PlayerId { get; set; }
    }
}
