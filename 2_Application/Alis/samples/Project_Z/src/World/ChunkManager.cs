// --------------------------------------------------------------------------
//  File:ChunkManager.cs
//  Alis: PROJECT Z - sector/chunk streaming around the player without destroying world state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    public sealed class ChunkManager
    {
        public const int Radius = 2;
        private readonly bool[] _loaded = new bool[ProjectZConstants.BlocksPerSide * ProjectZConstants.BlocksPerSide];
        public int CenterChunkX { get; private set; } = -1;
        public int CenterChunkY { get; private set; } = -1;
        public int LoadedCount { get; private set; }
        public int LastTransitionCount { get; private set; }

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

        public bool IsChunkLoaded(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= ProjectZConstants.BlocksPerSide || cy >= ProjectZConstants.BlocksPerSide) return false;
            return _loaded[cy * ProjectZConstants.BlocksPerSide + cx];
        }

        public bool IsTileLoaded(int tileX, int tileY)
        {
            if (tileX < 0 || tileY < 0) return false;
            return IsChunkLoaded(tileX / ProjectZConstants.ChunkSize, tileY / ProjectZConstants.ChunkSize);
        }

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
