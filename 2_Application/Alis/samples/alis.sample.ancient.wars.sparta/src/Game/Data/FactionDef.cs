//  --------------------------------------------------------------------------
//  File:Definitions.cs
//  Alis: Guerras del Egeo — data definitions deserialized from Assets/Data/*.json
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a playable faction.</summary>
    public sealed class FactionDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Color { get; set; } = "#FFFFFF";
        public LocalizedText Motto { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
    }
}
