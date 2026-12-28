using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission map descriptor.</summary>
    public sealed class MapDef
    {
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; }
        /// <summary>
        /// Gets or sets the value of the tile size
        /// </summary>
        public int TileSize { get; set; } = 32;
        /// <summary>
        /// Gets or sets the value of the chunk size
        /// </summary>
        public int ChunkSize { get; set; } = 8;
        /// <summary>Terrain layout id used to select pre-rendered chunk assets.</summary>
        public string MapId { get; set; } = "mountain_pass";
        /// <summary>
        /// Gets or sets the value of the tiles
        /// </summary>
        public List<string> Tiles { get; set; } = new List<string>();
    }
}