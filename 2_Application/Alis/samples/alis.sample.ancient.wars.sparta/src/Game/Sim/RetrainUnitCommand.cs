//  --------------------------------------------------------------------------
//  File:RetrainUnitCommand.cs
//  Alis Sample RTS - retrain existing units with a new equipment loadout
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Retrains owned units under a new loadout at a training building.</summary>
    public sealed class RetrainUnitCommand : SimCommand
    {
        /// <summary>Building that performs the retraining.</summary>
        public int BuildingId { get; set; } = -1;

        /// <summary>Ids of the owned units to retrain.</summary>
        public int[] UnitIds { get; set; }

        /// <summary>Unit definition id shared by every retrained unit.</summary>
        public string UnitDefId { get; set; } = string.Empty;

        /// <summary>New equipment loadout applied when retraining finishes.</summary>
        public Loadout Loadout { get; set; }
    }
}
