// --------------------------------------------------------------------------
//  File:ChunkManager.cs
//  Alis: PROJECT Z - sector/chunk streaming around the player without destroying world state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The chunk manager class
    /// </summary>
    public sealed class ChunkManager
    {
        /// <summary>
        /// The radius
        /// </summary>
        public const int Radius = 2;
        /// <summary>
        /// The blocks per side
        /// </summary>
        private readonly bool[] _loaded = new bool[ProjectZConstants.BlocksPerSide * ProjectZConstants.BlocksPerSide];
        /// <summary>
        /// Gets or sets the value of the center chunk x
        /// </summary>
        public int CenterChunkX { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the center chunk y
        /// </summary>
        public int CenterChunkY { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the loaded count
        /// </summary>
        public int LoadedCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last transition count
        /// </summary>
        public int LastTransitionCount { get; private set; }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="focusTileX">The focus tile</param>
        /// <param name="focusTileY">The focus tile</param>
        /// <param name="radius">The radius</param>
        public void Update(WorldState world, int focusTileX, int focusTileY, int radius = Radius)
        {
            if (world == null) return;
            int cx = Math.Max(0, Math.Min(ProjectZConstants.BlocksPerSide - 1, focusTileX / ProjectZConstants.ChunkSize));
            int cy = Math.Max(0, Math.Min(ProjectZConstants.BlocksPerSide - 1, focusTileY / ProjectZConstants.ChunkSize));
            CenterChunkX = cx; CenterChunkY = cy;
            bool[] next = new bool[_loaded.Length];
            int count = 0;
            for (int oy = -radius; oy <= radius; oy++)
                for (int ox = -radius; ox <= radius; ox++)
                {
                    int x = cx + ox, y = cy + oy;
                    if (x < 0 || y < 0 || x >= ProjectZConstants.BlocksPerSide || y >= ProjectZConstants.BlocksPerSide) continue;
                    next[y * ProjectZConstants.BlocksPerSide + x] = true;
                    count++;
                }
            int transitions = 0;
            for (int i = 0; i < _loaded.Length; i++)
            {
                if (_loaded[i] != next[i]) transitions++;
                _loaded[i] = next[i];
            }
            LastTransitionCount = transitions;
            LoadedCount = count;
        }

        /// <summary>
        /// Ises the chunk loaded using the specified cx
        /// </summary>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <returns>The bool</returns>
        public bool IsChunkLoaded(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= ProjectZConstants.BlocksPerSide || cy >= ProjectZConstants.BlocksPerSide) return false;
            return _loaded[cy * ProjectZConstants.BlocksPerSide + cx];
        }

        /// <summary>
        /// Ises the tile loaded using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool IsTileLoaded(int tileX, int tileY)
        {
            if (tileX < 0 || tileY < 0) return false;
            return IsChunkLoaded(tileX / ProjectZConstants.ChunkSize, tileY / ProjectZConstants.ChunkSize);
        }

        /// <summary>
        /// Wases the chunk explored using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <returns>The bool</returns>
        public bool WasChunkExplored(WorldState world, int cx, int cy)
        {
            if (world?.ChunkExplored == null || cx < 0 || cy < 0 || cx >= ProjectZConstants.BlocksPerSide || cy >= ProjectZConstants.BlocksPerSide) return false;
            return world.ChunkExplored[cy * ProjectZConstants.BlocksPerSide + cx];
        }

        /// <summary>Marks the chunk containing the player and its adjacent chunks as explored for the map UI.</summary>
        public int MarkExplored(WorldState world, int focusTileX, int focusTileY)
        {
            if (world?.ChunkExplored == null) return 0;
            int cx = Math.Max(0, Math.Min(ProjectZConstants.BlocksPerSide - 1, focusTileX / ProjectZConstants.ChunkSize));
            int cy = Math.Max(0, Math.Min(ProjectZConstants.BlocksPerSide - 1, focusTileY / ProjectZConstants.ChunkSize));
            int changed = 0;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = cx + ox, y = cy + oy;
                    if (x < 0 || y < 0 || x >= ProjectZConstants.BlocksPerSide || y >= ProjectZConstants.BlocksPerSide) continue;
                    int idx = y * ProjectZConstants.BlocksPerSide + x;
                    if (!world.ChunkExplored[idx]) { world.ChunkExplored[idx] = true; changed++; }
                }
            return changed;
        }
    }
}
