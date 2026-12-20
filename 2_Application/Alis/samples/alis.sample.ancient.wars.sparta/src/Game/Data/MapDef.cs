using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission map descriptor.</summary>
    public sealed class MapDef
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int TileSize { get; set; } = 32;
        public int ChunkSize { get; set; } = 8;
        public List<string> Tiles { get; set; } = new List<string>();
    }
}