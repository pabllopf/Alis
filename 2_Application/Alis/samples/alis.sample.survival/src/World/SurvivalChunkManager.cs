// --------------------------------------------------------------------------
//  File:SurvivalChunkManager.cs
//  Alis: WILDERNESS - The Last Survivor - chunk streaming and procedural content
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Persistent data and active entities of one world chunk.</summary>
    public sealed class ChunkState
    {
        /// <summary>Gets or sets chunk X.</summary>
        public int Cx { get; set; }

        /// <summary>Gets or sets chunk Y.</summary>
        public int Cy { get; set; }

        /// <summary>Gets or sets whether content has been generated.</summary>
        public bool Generated { get; set; }

        /// <summary>Gets or sets whether the chunk is active.</summary>
        public bool Active { get; set; }

        /// <summary>Gets chunk resource nodes (kept across unload/reload).</summary>
        public List<ResourceNode> Resources { get; } = new List<ResourceNode>();

        /// <summary>Gets chunk animal entities (kept across unload/reload).</summary>
        public List<AnimalEntity> Animals { get; } = new List<AnimalEntity>();
    }

    /// <summary>
    ///     Streams deterministic chunks around the player. Terrain/biomes live in
    ///     <see cref="SurvivalWorldMap" />; chunks generate resource nodes and wild animals once
    ///     from a seed-derived RNG, keep their state when unloaded, and activate only within the
    ///     configured ring around the player chunk.
    /// </summary>
    public sealed class SurvivalChunkManager
    {
        /// <summary>
        /// The chunk state
        /// </summary>
        private readonly Dictionary<int, ChunkState> _chunks = new Dictionary<int, ChunkState>();
        /// <summary>
        /// The chunk state
        /// </summary>
        private readonly List<ChunkState> _activeChunks = new List<ChunkState>();
        /// <summary>
        /// The chunk state
        /// </summary>
        private readonly List<ChunkState> _neededScratch = new List<ChunkState>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _neededKeys = new HashSet<int>();
        /// <summary>
        /// The next animal id
        /// </summary>
        private int _nextAnimalId = 1;
        /// <summary>
        /// The min value
        /// </summary>
        private int _lastPlayerCx = int.MinValue;
        /// <summary>
        /// The min value
        /// </summary>
        private int _lastPlayerCy = int.MinValue;

        /// <summary>Initializes the chunk manager.</summary>
        /// <param name="map">Generated world map.</param>
        /// <param name="activeRadius">Chunk ring kept active around the player chunk.</param>
        public SurvivalChunkManager(SurvivalWorldMap map, int activeRadius = SurvivalConfig.ActiveChunkRadius)
        {
            Map = map;
            ActiveRadius = Math.Max(1, activeRadius);
            ChunkSize = SurvivalConfig.ChunkTiles;
            ChunkCount = (map.WidthTiles + ChunkSize - 1) / ChunkSize;
        }

        /// <summary>Gets the world map.</summary>
        public SurvivalWorldMap Map { get; }

        /// <summary>Gets chunk size in tiles.</summary>
        public int ChunkSize { get; }

        /// <summary>Gets chunk grid width/height.</summary>
        public int ChunkCount { get; }

        /// <summary>Gets active chunk ring radius.</summary>
        public int ActiveRadius { get; }

        /// <summary>Gets active chunks.</summary>
        public IReadOnlyList<ChunkState> ActiveChunks => _activeChunks;

        /// <summary>Gets active chunk count.</summary>
        public int ActiveChunkCount => _activeChunks.Count;

        /// <summary>Gets total number of generated chunk states tracked.</summary>
        public int GeneratedChunkCount
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, ChunkState> pair in _chunks)
                {
                    if (pair.Value.Generated)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets last refreshed player chunk X.</summary>
        public int PlayerChunkX => _lastPlayerCx;

        /// <summary>Gets last refreshed player chunk Y.</summary>
        public int PlayerChunkY => _lastPlayerCy;

        /// <summary>Gets chunk key.</summary>
        /// <param name="cx">Chunk X.</param>
        /// <param name="cy">Chunk Y.</param>
        /// <returns>Unique key.</returns>
        public int Key(int cx, int cy)
        {
            return cy * ChunkCount + cx;
        }

        /// <summary>Checks whether chunk coordinates are in bounds.</summary>
        /// <param name="cx">Chunk X.</param>
        /// <param name="cy">Chunk Y.</param>
        /// <returns>True when inside.</returns>
        public bool IsInside(int cx, int cy)
        {
            return cx >= 0 && cy >= 0 && cx < ChunkCount && cy < ChunkCount;
        }

        /// <summary>Gets or creates a chunk state (generating content once).</summary>
        /// <param name="cx">Chunk X.</param>
        /// <param name="cy">Chunk Y.</param>
        /// <returns>Chunk state or null when out of bounds.</returns>
        public ChunkState GetChunk(int cx, int cy)
        {
            if (!IsInside(cx, cy))
            {
                return null;
            }

            int key = Key(cx, cy);
            if (_chunks.TryGetValue(key, out ChunkState state))
            {
                if (!state.Generated)
                {
                    GenerateChunk(state);
                }

                return state;
            }

            state = new ChunkState { Cx = cx, Cy = cy };
            _chunks[key] = state;
            GenerateChunk(state);
            return state;
        }

        /// <summary>Gets the chunk containing a world position, or null outside bounds.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Chunk or null.</returns>
        public ChunkState GetChunkAtWorld(float worldX, float worldY)
        {
            int cx = (int) Math.Floor(worldX / SurvivalConfig.ChunkPixels);
            int cy = (int) Math.Floor(worldY / SurvivalConfig.ChunkPixels);
            return GetChunk(cx, cy);
        }

        /// <summary>Refreshes active chunks around a world position with load/unload callbacks.</summary>
        /// <param name="playerX">Player world X.</param>
        /// <param name="playerY">Player world Y.</param>
        /// <param name="onLoad">Callback when a chunk becomes active.</param>
        /// <param name="onUnload">Callback when a chunk becomes inactive.</param>
        /// <returns>True when the player changed chunk and streaming ran.</returns>
        public bool RefreshAround(float playerX, float playerY, Action<ChunkState> onLoad, Action<ChunkState> onUnload)
        {
            int pcx = Math.Max(0, Math.Min(ChunkCount - 1, (int) Math.Floor(playerX / SurvivalConfig.ChunkPixels)));
            int pcy = Math.Max(0, Math.Min(ChunkCount - 1, (int) Math.Floor(playerY / SurvivalConfig.ChunkPixels)));
            if (pcx == _lastPlayerCx && pcy == _lastPlayerCy && _activeChunks.Count > 0)
            {
                return false;
            }

            _lastPlayerCx = pcx;
            _lastPlayerCy = pcy;
            _neededScratch.Clear();
            _neededKeys.Clear();
            for (int dy = -ActiveRadius; dy <= ActiveRadius; dy++)
            {
                for (int dx = -ActiveRadius; dx <= ActiveRadius; dx++)
                {
                    int cx = pcx + dx;
                    int cy = pcy + dy;
                    if (!IsInside(cx, cy))
                    {
                        continue;
                    }

                    ChunkState needed = GetChunk(cx, cy);
                    _neededScratch.Add(needed);
                    _neededKeys.Add(Key(cx, cy));
                }
            }

            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                ChunkState chunk = _activeChunks[i];
                if (!_neededKeys.Contains(Key(chunk.Cx, chunk.Cy)))
                {
                    chunk.Active = false;
                    _activeChunks.RemoveAt(i);
                    onUnload?.Invoke(chunk);
                }
            }

            for (int i = 0; i < _neededScratch.Count; i++)
            {
                ChunkState chunk = _neededScratch[i];
                if (!chunk.Active)
                {
                    chunk.Active = true;
                    _activeChunks.Add(chunk);
                    onLoad?.Invoke(chunk);
                }
            }

            return true;
        }

        /// <summary>Removes an animal from its persistent chunk list (used on death).</summary>
        /// <param name="animal">Animal to remove.</param>
        public void RemoveAnimal(AnimalEntity animal)
        {
            if (animal == null)
            {
                return;
            }

            ChunkState chunk = GetChunk(animal.ChunkX, animal.ChunkY);
            if (chunk != null)
            {
                chunk.Animals.Remove(animal);
            }
        }

        /// <summary>Gets how many resources have been generated across all tracked chunks (diagnostics/tests).</summary>
        /// <returns>Resource count.</returns>
        public int TotalGeneratedResources
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, ChunkState> pair in _chunks)
                {
                    count += pair.Value.Resources.Count;
                }

                return count;
            }
        }

        /// <summary>Gets how many animals have been generated across all tracked chunks.</summary>
        public int TotalGeneratedAnimals
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, ChunkState> pair in _chunks)
                {
                    count += pair.Value.Animals.Count;
                }

                return count;
            }
        }

        /// <summary>
        /// Generates the chunk using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        private void GenerateChunk(ChunkState chunk)
        {
            chunk.Generated = true;
            int cx = chunk.Cx;
            int cy = chunk.Cy;
            uint seed = unchecked((uint) Map.Seed * 2654435761u ^ (uint) (cx * 73856093) ^ (uint) (cy * 19349663));
            SurvivalRandom rng = new SurvivalRandom(seed == 0u ? 17u : seed);
            int minTileX = cx * ChunkSize;
            int minTileY = cy * ChunkSize;
            float spawnX = Map.FindSpawnPoint().X;
            float spawnY = Map.FindSpawnPoint().Y;

            // Landmarks from map points of interest lying inside this chunk.
            for (int i = 0; i < Map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = Map.PointsOfInterest[i];
                int tx = (int) Math.Floor(poi.X / Map.TileSize);
                int ty = (int) Math.Floor(poi.Y / Map.TileSize);
                if (tx < minTileX || ty < minTileY || tx >= minTileX + ChunkSize || ty >= minTileY + ChunkSize)
                {
                    continue;
                }

                ResourceKind kind = poi.Kind == "CAVE" ? ResourceKind.CaveEntrance :
                    poi.Kind == "WRECK" ? ResourceKind.Shipwreck : ResourceKind.TreasureChest;
                AddResource(chunk, kind, tx, ty, 0f, 0f, rng);
            }

            // Random resources following biome rules.
            int attempts = 26;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                int tx = minTileX + rng.Range(0, ChunkSize);
                int ty = minTileY + rng.Range(0, ChunkSize);
                TileType tile = Map.GetTile(tx, ty);
                if (!SurvivalWorldMap.IsWalkableTile(tile) || tile == TileType.ShallowWater)
                {
                    continue;
                }

                BiomeType biome = Map.GetBiome(tx, ty);
                ResourceKind kind = ChooseResourceKind(biome, ref rng);
                float x = Map.TileCenterX(tx) + rng.Range(-4f, 4f);
                float y = Map.TileCenterY(ty) + rng.Range(-4f, 4f);
                if (DistanceSq(x, y, spawnX, spawnY) < 30f * 30f)
                {
                    continue;
                }

                if (TooCloseToResource(chunk, x, y, 12f))
                {
                    continue;
                }

                AddResource(chunk, kind, tx, ty, x - Map.TileCenterX(tx), y - Map.TileCenterY(ty), rng);
            }

            // Wild animals according to biome.
            BiomeType chunkBiome = Map.GetBiome(Math.Min(Map.WidthTiles - 1, minTileX + ChunkSize / 2),
                Math.Min(Map.HeightTiles - 1, minTileY + ChunkSize / 2));
            int animalAttempts = 3 + rng.Range(0, 2);
            for (int attempt = 0; attempt < animalAttempts; attempt++)
            {
                AnimalKind kind = ChooseAnimalKind(chunkBiome, ref rng);
                if (kind == AnimalKind.Fish)
                {
                    if (TryFindWaterTile(chunk, ref rng, out int wx, out int wy))
                    {
                        AddAnimal(chunk, kind, Map.TileCenterX(wx) + rng.Range(-3f, 3f),
                            Map.TileCenterY(wy) + rng.Range(-3f, 3f), rng);
                    }

                    continue;
                }

                if (TryFindLandTile(chunk, ref rng, out int lx, out int ly))
                {
                    float ax = Map.TileCenterX(lx) + rng.Range(-4f, 4f);
                    float ay = Map.TileCenterY(ly) + rng.Range(-4f, 4f);
                    if (DistanceSq(ax, ay, spawnX, spawnY) < 42f * 42f)
                    {
                        continue;
                    }

                    AddAnimal(chunk, kind, ax, ay, rng);
                }
            }

            // Swamp and beach chunks often contain fish in their waters.
            if ((chunkBiome == BiomeType.SandyBeach || chunkBiome == BiomeType.DarkSwamp) && rng.NextFloat() < 0.65f)
            {
                if (TryFindWaterTile(chunk, ref rng, out int fx, out int fy))
                {
                    AddAnimal(chunk, AnimalKind.Fish, Map.TileCenterX(fx), Map.TileCenterY(fy), rng);
                }
            }
        }

        /// <summary>
        /// Adds the resource using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        /// <param name="kind">The kind</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="offX">The off</param>
        /// <param name="offY">The off</param>
        /// <param name="rng">The rng</param>
        private void AddResource(ChunkState chunk, ResourceKind kind, int tileX, int tileY, float offX, float offY,
            SurvivalRandom rng)
        {
            ResourceDef def = ResourceCatalog.Get(kind);
            ResourceNode node = new ResourceNode
            {
                Id = chunk.Cx + "," + chunk.Cy + "," + chunk.Resources.Count,
                Kind = kind,
                X = Map.TileCenterX(tileX) + offX,
                Y = Map.TileCenterY(tileY) + offY,
                MaxYields = def.MaxYields,
                YieldsRemaining = def.MaxYields,
                ChunkX = chunk.Cx,
                ChunkY = chunk.Cy,
                Variant = rng.Range(0, 4)
            };
            chunk.Resources.Add(node);
        }

        /// <summary>
        /// Adds the animal using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="rng">The rng</param>
        private void AddAnimal(ChunkState chunk, AnimalKind kind, float x, float y, SurvivalRandom rng)
        {
            AnimalDef def = AnimalCatalog.Get(kind);
            AnimalEntity animal = new AnimalEntity
            {
                Id = _nextAnimalId++,
                Kind = kind,
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                TargetX = x,
                TargetY = y,
                Health = def.MaxHealth,
                MaxHealth = def.MaxHealth,
                State = AnimalState.Idle,
                StateTimer = rng.Range(0.4f, 2.4f),
                Facing = (FacingDirection) rng.Range(0, 4),
                AnimationTime = rng.Range(0f, 5f),
                ChunkX = chunk.Cx,
                ChunkY = chunk.Cy
            };
            chunk.Animals.Add(animal);
        }

        /// <summary>
        /// Tries the find land tile using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        /// <param name="rng">The rng</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        private bool TryFindLandTile(ChunkState chunk, ref SurvivalRandom rng, out int tileX, out int tileY)
        {
            int minX = chunk.Cx * ChunkSize;
            int minY = chunk.Cy * ChunkSize;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                int x = minX + rng.Range(0, ChunkSize);
                int y = minY + rng.Range(0, ChunkSize);
                TileType tile = Map.GetTile(x, y);
                if (SurvivalWorldMap.IsWalkableTile(tile) && tile != TileType.ShallowWater)
                {
                    tileX = x;
                    tileY = y;
                    return true;
                }
            }

            tileX = minX;
            tileY = minY;
            return false;
        }

        /// <summary>
        /// Tries the find water tile using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        /// <param name="rng">The rng</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        private bool TryFindWaterTile(ChunkState chunk, ref SurvivalRandom rng, out int tileX, out int tileY)
        {
            int minX = chunk.Cx * ChunkSize;
            int minY = chunk.Cy * ChunkSize;
            for (int attempt = 0; attempt < 22; attempt++)
            {
                int x = minX + rng.Range(0, ChunkSize);
                int y = minY + rng.Range(0, ChunkSize);
                TileType tile = Map.GetTile(x, y);
                if (tile == TileType.Water || tile == TileType.ShallowWater)
                {
                    tileX = x;
                    tileY = y;
                    return true;
                }
            }

            tileX = minX;
            tileY = minY;
            return false;
        }

        /// <summary>
        /// Tooes the close to resource using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="minDistance">The min distance</param>
        /// <returns>The bool</returns>
        private static bool TooCloseToResource(ChunkState chunk, float x, float y, float minDistance)
        {
            float minSq = minDistance * minDistance;
            for (int i = 0; i < chunk.Resources.Count; i++)
            {
                ResourceNode node = chunk.Resources[i];
                if (DistanceSq(node.X, node.Y, x, y) < minSq)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Chooses the resource kind using the specified biome
        /// </summary>
        /// <param name="biome">The biome</param>
        /// <param name="rng">The rng</param>
        /// <returns>The resource kind</returns>
        private static ResourceKind ChooseResourceKind(BiomeType biome, ref SurvivalRandom rng)
        {
            float r = rng.NextFloat();
            switch (biome)
            {
                case BiomeType.SandyBeach:
                    if (r < 0.30f) return ResourceKind.PalmTree;
                    if (r < 0.50f) return ResourceKind.Shell;
                    if (r < 0.66f) return ResourceKind.FiberPlant;
                    if (r < 0.82f) return ResourceKind.Rock;
                    if (r < 0.91f) return ResourceKind.HerbPlant;
                    return ResourceKind.Shipwreck;
                case BiomeType.RockyMountains:
                    if (r < 0.32f) return ResourceKind.Rock;
                    if (r < 0.52f) return ResourceKind.IronVein;
                    if (r < 0.68f) return ResourceKind.CoalVein;
                    if (r < 0.78f) return ResourceKind.CrystalCluster;
                    if (r < 0.92f) return ResourceKind.PineTree;
                    return ResourceKind.HerbPlant;
                case BiomeType.DarkSwamp:
                    if (r < 0.24f) return ResourceKind.DeadTree;
                    if (r < 0.46f) return ResourceKind.Mushroom;
                    if (r < 0.60f) return ResourceKind.HerbPlant;
                    if (r < 0.72f) return ResourceKind.FiberPlant;
                    if (r < 0.82f) return ResourceKind.Rock;
                    if (r < 0.90f) return ResourceKind.BerryBush;
                    return ResourceKind.CoalVein;
                case BiomeType.AncientRuins:
                    if (r < 0.06f) return ResourceKind.TreasureChest;
                    if (r < 0.24f) return ResourceKind.Rock;
                    if (r < 0.38f) return ResourceKind.DeadTree;
                    if (r < 0.50f) return ResourceKind.Tree;
                    if (r < 0.64f) return ResourceKind.Mushroom;
                    if (r < 0.76f) return ResourceKind.FiberPlant;
                    if (r < 0.86f) return ResourceKind.BerryBush;
                    if (r < 0.94f) return ResourceKind.HerbPlant;
                    return ResourceKind.IronVein;
                default:
                    if (r < 0.34f) return ResourceKind.Tree;
                    if (r < 0.44f) return ResourceKind.AppleTree;
                    if (r < 0.56f) return ResourceKind.BerryBush;
                    if (r < 0.70f) return ResourceKind.FiberPlant;
                    if (r < 0.78f) return ResourceKind.HerbPlant;
                    if (r < 0.84f) return ResourceKind.Mushroom;
                    if (r < 0.94f) return ResourceKind.Rock;
                    return ResourceKind.PineTree;
            }
        }

        /// <summary>
        /// Chooses the animal kind using the specified biome
        /// </summary>
        /// <param name="biome">The biome</param>
        /// <param name="rng">The rng</param>
        /// <returns>The animal kind</returns>
        private static AnimalKind ChooseAnimalKind(BiomeType biome, ref SurvivalRandom rng)
        {
            float r = rng.NextFloat();
            switch (biome)
            {
                case BiomeType.SandyBeach:
                    if (r < 0.55f) return AnimalKind.Fish;
                    if (r < 0.78f) return AnimalKind.Rabbit;
                    return AnimalKind.Deer;
                case BiomeType.RockyMountains:
                    if (r < 0.45f) return AnimalKind.Wolf;
                    if (r < 0.70f) return AnimalKind.Boar;
                    return AnimalKind.Deer;
                case BiomeType.DarkSwamp:
                    if (r < 0.30f) return AnimalKind.Fish;
                    if (r < 0.55f) return AnimalKind.Boar;
                    if (r < 0.75f) return AnimalKind.Wolf;
                    return AnimalKind.Fish;
                case BiomeType.AncientRuins:
                    if (r < 0.45f) return AnimalKind.Wolf;
                    if (r < 0.65f) return AnimalKind.Boar;
                    return AnimalKind.Rabbit;
                default:
                    if (r < 0.50f) return AnimalKind.Rabbit;
                    if (r < 0.78f) return AnimalKind.Deer;
                    if (r < 0.92f) return AnimalKind.Wolf;
                    return AnimalKind.Boar;
            }
        }

        /// <summary>
        /// Distances the sq using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float DistanceSq(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return dx * dx + dy * dy;
        }
    }
}
