//  --------------------------------------------------------------------------
//  File:SkirmishPreview.cs
//  Alis Sample RTS - lightweight data for custom-battle map previews
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Resource spot shown in a custom-battle map preview.</summary>
    public sealed class SkirmishPreviewResource
    {
        /// <summary>Resource kind (wood, gold or hunt).</summary>
        public string Kind { get; set; } = "wood";
        /// <summary>Map column.</summary>
        public int Col { get; set; }
        /// <summary>Map row.</summary>
        public int Row { get; set; }
    }

    /// <summary>Starting base footprint shown in a custom-battle map preview.</summary>
    public sealed class SkirmishPreviewBase
    {
        /// <summary>Simulation owner id.</summary>
        public int OwnerId { get; set; }
        /// <summary>Faction definition id of the base owner.</summary>
        public string FactionId { get; set; } = string.Empty;
        /// <summary>True for a human-controlled base.</summary>
        public bool IsHuman { get; set; }
        /// <summary>Top-left map column of the main building footprint.</summary>
        public int Col { get; set; }
        /// <summary>Top-left map row of the main building footprint.</summary>
        public int Row { get; set; }
        /// <summary>Footprint width in cells.</summary>
        public int Width { get; set; }
        /// <summary>Footprint height in cells.</summary>
        public int Height { get; set; }
    }

    /// <summary>Snapshot of a generated skirmish map used by the custom-battle interface.</summary>
    public sealed class SkirmishPreview
    {
        /// <summary>Terrain layout id of the template.</summary>
        public string MapId { get; set; } = string.Empty;
        /// <summary>Map width in cells.</summary>
        public int Width { get; set; }
        /// <summary>Map height in cells.</summary>
        public int Height { get; set; }
        /// <summary>Terrain chunk size in cells, used by the preview grid and ruler.</summary>
        public int ChunkSize { get; set; } = 8;
        /// <summary>Terrain rows using the same symbols as <c>MapGrid</c>.</summary>
        public List<string> Tiles { get; set; } = new List<string>();
        /// <summary>Resource spots present on the map.</summary>
        public List<SkirmishPreviewResource> Resources { get; set; } = new List<SkirmishPreviewResource>();
        /// <summary>Starting main base of each active player, including the human and AI opponents.</summary>
        public List<SkirmishPreviewBase> Bases { get; set; } = new List<SkirmishPreviewBase>();
        /// <summary>Number of wood resource spots.</summary>
        public int WoodNodeCount { get; set; }
        /// <summary>Number of gold resource spots.</summary>
        public int GoldNodeCount { get; set; }
        /// <summary>Number of hunt/food resource spots.</summary>
        public int HuntNodeCount { get; set; }
    }
}
