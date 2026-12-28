//  --------------------------------------------------------------------------
//  File:Definitions.cs
//  Alis: Aegean Wars — data definitions deserialized from Assets/Data/*.json
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a playable faction.</summary>
    public sealed class FactionDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the color
        /// </summary>
        public string Color { get; set; } = "#FFFFFF";
        /// <summary>
        /// Gets or sets the value of the motto
        /// </summary>
        public LocalizedText Motto { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>Passive gather rate bonus fraction applied to the faction's workers.</summary>
        public float GatherBonus { get; set; }
        /// <summary>Passive construction and repair speed bonus fraction applied to the faction's workers.</summary>
        public float BuildSpeedBonus { get; set; }
    }
}
