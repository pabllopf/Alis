using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Coordinate layout used by a tile map.</summary>
    public enum TileMapOrientation
    {
        /// <summary>
        /// The orthogonal tile map orientation
        /// </summary>
        Orthogonal,
        /// <summary>
        /// The isometric tile map orientation
        /// </summary>
        Isometric,
        /// <summary>
        /// The hex tile map orientation
        /// </summary>
        Hex
    }

    /// <summary>Source rectangle in pixels inside a tileset atlas.</summary>
    public readonly struct TileSourceRect
    {
        /// <summary>Initializes a source rectangle.</summary>
        public TileSourceRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets the left pixel coordinate.</summary>
        public int X { get; }

        /// <summary>Gets the top pixel coordinate.</summary>
        public int Y { get; }

        /// <summary>Gets the width in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the height in pixels.</summary>
        public int Height { get; }
    }

    /// <summary>Typed, texture-independent gameplay data attached to a tile definition.</summary>
    public sealed class TileData
    {
        /// <summary>Gets or sets the movement cost.</summary>
        public int Cost { get; set; } = 1;

        /// <summary>Gets or sets the damage value.</summary>
        public float Damage { get; set; }

        /// <summary>Gets or sets the surface material name.</summary>
        public string Surface { get; set; } = string.Empty;

        /// <summary>Gets or sets the spawn identifier associated with the tile.</summary>
        public string SpawnId { get; set; } = string.Empty;

        /// <summary>Gets or sets the interaction identifier.</summary>
        public string Interaction { get; set; } = string.Empty;

        /// <summary>Gets or sets the audio clip identifier.</summary>
        public string AudioClip { get; set; } = string.Empty;

        /// <summary>Gets or sets the tags attached to the tile.</summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>Creates a deep copy of the tile data.</summary>
        public TileData Clone()
        {
            TileData clone = new TileData
            {
                Cost = Cost,
                Damage = Damage,
                Surface = Surface,
                SpawnId = SpawnId,
                Interaction = Interaction,
                AudioClip = AudioClip,
                Tags = new List<string>(Tags != null ? Tags.Count : 0)
            };
            if (Tags != null)
            {
                for (int i = 0; i < Tags.Count; i++)
                {
                    clone.Tags.Add(Tags[i]);
                }
            }

            return clone;
        }
    }

    /// <summary>An animated frame reference to another tile id.</summary>
    public sealed class TileFrame
    {
        /// <summary>Gets or sets the tile id rendered for this frame.</summary>
        public int TileId { get; set; }

        /// <summary>Gets or sets the frame duration in seconds.</summary>
        public float Duration { get; set; } = 0.1f;

        /// <summary>Creates a copy of the frame.</summary>
        public TileFrame Clone() => new TileFrame { TileId = TileId, Duration = Duration };
    }

    /// <summary>A weighted visual alternative for a tile.</summary>
    public sealed class TileVariant
    {
        /// <summary>Gets or sets the alternative tile id.</summary>
        public int TileId { get; set; }

        /// <summary>Gets or sets the positive selection weight.</summary>
        public float Weight { get; set; } = 1f;

        /// <summary>Creates a copy of the variant.</summary>
        public TileVariant Clone() => new TileVariant { TileId = TileId, Weight = Weight };
    }

    /// <summary>A tile descriptor with atlas cell, gameplay data, variants and animation frames.</summary>
    public sealed class TileDefinition
    {
        /// <summary>Gets or sets the stable tile identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Tile";

        /// <summary>Gets or sets the zero-based atlas column.</summary>
        public int Column { get; set; }

        /// <summary>Gets or sets the zero-based atlas row.</summary>
        public int Row { get; set; }

        /// <summary>Gets or sets the tags assigned to the tile.</summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>Gets or sets the terrain group identifier, zero for none.</summary>
        public int TerrainId { get; set; }

        /// <summary>Gets or sets whether the tile is solid.</summary>
        public bool Solid { get; set; }

        /// <summary>Gets or sets whether the tile is a one-way platform.</summary>
        public bool OneWay { get; set; }

        /// <summary>Gets or sets the surface friction.</summary>
        public float Friction { get; set; } = 0.5f;

        /// <summary>Gets or sets the surface restitution.</summary>
        public float Restitution { get; set; } = 0.1f;

        /// <summary>Gets or sets the gameplay data.</summary>
        public TileData Data { get; set; } = new TileData();

        /// <summary>Gets or sets the base selection weight used by deterministic scatter.</summary>
        public float Weight { get; set; } = 1f;

        /// <summary>Gets or sets the animation frames; empty for static tiles.</summary>
        public List<TileFrame> AnimationFrames { get; set; } = new List<TileFrame>();

        /// <summary>Gets or sets whether animation phase is synchronized across the map.</summary>
        public bool AnimateSynchronized { get; set; } = true;

        /// <summary>Gets or sets the weighted visual variants.</summary>
        public List<TileVariant> Variants { get; set; } = new List<TileVariant>();

        /// <summary>Creates a deep copy of the tile definition.</summary>
        public TileDefinition Clone()
        {
            TileDefinition clone = new TileDefinition
            {
                Id = Id,
                Name = Name,
                Column = Column,
                Row = Row,
                Tags = new List<string>(Tags != null ? Tags.Count : 0),
                TerrainId = TerrainId,
                Solid = Solid,
                OneWay = OneWay,
                Friction = Friction,
                Restitution = Restitution,
                Data = Data != null ? Data.Clone() : new TileData(),
                Weight = Weight,
                AnimationFrames = new List<TileFrame>(AnimationFrames != null ? AnimationFrames.Count : 0),
                AnimateSynchronized = AnimateSynchronized,
                Variants = new List<TileVariant>(Variants != null ? Variants.Count : 0)
            };
            if (Tags != null)
            {
                for (int i = 0; i < Tags.Count; i++)
                {
                    clone.Tags.Add(Tags[i]);
                }
            }

            if (AnimationFrames != null)
            {
                for (int i = 0; i < AnimationFrames.Count; i++)
                {
                    clone.AnimationFrames.Add(AnimationFrames[i].Clone());
                }
            }

            if (Variants != null)
            {
                for (int i = 0; i < Variants.Count; i++)
                {
                    clone.Variants.Add(Variants[i].Clone());
                }
            }

            return clone;
        }
    }

    /// <summary>Maps a four-neighbour connection bitmask (N=1,E=2,S=4,W=8) to a terrain tile id.</summary>
    public sealed class TileAutotileRule
    {
        /// <summary>Gets or sets the terrain group identifier.</summary>
        public int TerrainId { get; set; }

        /// <summary>Gets the mask-to-tile lookup table indexed from 0 to 15.</summary>
        public int[] MaskToTileIds { get; } = new int[16];

        /// <summary>Registers a tile id for a connection mask.</summary>
        public TileAutotileRule SetMask(int mask, int tileId)
        {
            MaskToTileIds[mask & 15] = tileId;
            return this;
        }

        /// <summary>Creates a copy of the rule.</summary>
        public TileAutotileRule Clone()
        {
            TileAutotileRule clone = new TileAutotileRule { TerrainId = TerrainId };
            for (int i = 0; i < 16; i++)
            {
                clone.MaskToTileIds[i] = MaskToTileIds[i];
            }

            return clone;
        }
    }

    /// <summary>Tile atlas descriptor, tile definitions and optional terrain rules.</summary>
    public sealed class TileSet
    {
        /// <summary>
        /// The tile definition
        /// </summary>
        private readonly Dictionary<int, TileDefinition> _tilesById = new Dictionary<int, TileDefinition>();
        /// <summary>
        /// The tile autotile rule
        /// </summary>
        private readonly Dictionary<int, TileAutotileRule> _terrainRules = new Dictionary<int, TileAutotileRule>();

        /// <summary>Gets or sets the stable tileset identifier.</summary>
        public string Id { get; set; } = "tileset";

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "TileSet";

        /// <summary>Gets or sets the atlas texture path or logical asset id.</summary>
        public string TexturePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the tile width in pixels.</summary>
        public int TileWidth { get; set; } = 32;

        /// <summary>Gets or sets the tile height in pixels.</summary>
        public int TileHeight { get; set; } = 32;

        /// <summary>Gets or sets the atlas column count.</summary>
        public int Columns { get; set; } = 4;

        /// <summary>Gets or sets the atlas row count.</summary>
        public int Rows { get; set; } = 4;

        /// <summary>Gets or sets the outer atlas margin in pixels.</summary>
        public int Margin { get; set; }

        /// <summary>Gets or sets the spacing between tiles in pixels.</summary>
        public int Spacing { get; set; }

        /// <summary>Gets the tile definitions in registration order.</summary>
        public List<TileDefinition> Tiles { get; } = new List<TileDefinition>();

        /// <summary>Gets the terrain rules in registration order.</summary>
        public List<TileAutotileRule> TerrainRules { get; } = new List<TileAutotileRule>();

        /// <summary>Registers or replaces a tile definition by its stable id.</summary>
        public bool RegisterTile(TileDefinition tile, out string error)
        {
            error = string.Empty;
            if (tile == null || tile.Id <= 0)
            {
                error = "Tile requires a positive id.";
                return false;
            }

            if (tile.Column < 0 || tile.Row < 0 || tile.Column >= Columns || tile.Row >= Rows)
            {
                error = "Tile atlas cell out of range for tile " + tile.Id + ".";
                return false;
            }

            if (_tilesById.TryGetValue(tile.Id, out TileDefinition existing))
            {
                int index = Tiles.IndexOf(existing);
                TileDefinition copy = tile.Clone();
                Tiles[index] = copy;
                _tilesById[tile.Id] = copy;
                return true;
            }

            TileDefinition created = tile.Clone();
            Tiles.Add(created);
            _tilesById[tile.Id] = created;
            return true;
        }

        /// <summary>Gets a copy of a tile definition.</summary>
        public TileDefinition Find(int tileId)
        {
            return _tilesById.TryGetValue(tileId, out TileDefinition tile) ? tile.Clone() : null;
        }

        /// <summary>Gets a tile definition including runtime data without copying.</summary>
        public TileDefinition GetDefinition(int tileId)
        {
            return _tilesById.TryGetValue(tileId, out TileDefinition tile) ? tile : null;
        }

        /// <summary>Replaces atlas metadata while preserving all tile ids and references.</summary>
        public void ReplaceAtlas(string texturePath, int columns, int rows)
        {
            TexturePath = texturePath ?? string.Empty;
            Columns = EngineMath.Max(1, columns);
            Rows = EngineMath.Max(1, rows);
        }

        /// <summary>Gets the atlas source pixel rectangle for a tile.</summary>
        public bool TryGetSourceRect(int tileId, out TileSourceRect rect)
        {
            rect = default;
            if (!_tilesById.TryGetValue(tileId, out TileDefinition tile))
            {
                return false;
            }

            rect = new TileSourceRect(
                Margin + tile.Column * (TileWidth + Spacing),
                Margin + tile.Row * (TileHeight + Spacing),
                TileWidth,
                TileHeight);
            return true;
        }

        /// <summary>Registers or replaces an autotile rule for a terrain group.</summary>
        public void RegisterTerrainRule(TileAutotileRule rule)
        {
            if (rule == null)
            {
                return;
            }

            for (int i = 0; i < TerrainRules.Count; i++)
            {
                if (TerrainRules[i].TerrainId == rule.TerrainId)
                {
                    TerrainRules[i] = rule.Clone();
                    _terrainRules[rule.TerrainId] = TerrainRules[i];
                    return;
                }
            }

            TileAutotileRule copy = rule.Clone();
            TerrainRules.Add(copy);
            _terrainRules[rule.TerrainId] = copy;
        }

        /// <summary>Gets an autotile rule by terrain id.</summary>
        public TileAutotileRule GetTerrainRule(int terrainId)
        {
            return _terrainRules.TryGetValue(terrainId, out TileAutotileRule rule) ? rule : null;
        }

        /// <summary>Creates a deep copy of the tileset.</summary>
        public TileSet Clone()
        {
            TileSet clone = new TileSet
            {
                Id = Id,
                Name = Name,
                TexturePath = TexturePath,
                TileWidth = TileWidth,
                TileHeight = TileHeight,
                Columns = Columns,
                Rows = Rows,
                Margin = Margin,
                Spacing = Spacing
            };
            for (int i = 0; i < Tiles.Count; i++)
            {
                if (Tiles[i] == null)
                {
                    continue;
                }

                TileDefinition copy = Tiles[i].Clone();
                clone.Tiles.Add(copy);
                clone._tilesById[copy.Id] = copy;
            }

            for (int i = 0; i < TerrainRules.Count; i++)
            {
                if (TerrainRules[i] != null)
                {
                    clone.RegisterTerrainRule(TerrainRules[i]);
                }
            }

            return clone;
        }
    }

    /// <summary>One cell in a tile layer.</summary>
    public struct TileCell : IEquatable<TileCell>
    {
        /// <summary>Gets or sets the tile id; zero means empty.</summary>
        public int TileId;

        /// <summary>Gets or sets whether the cell is flipped horizontally.</summary>
        public bool FlipX;

        /// <summary>Gets or sets whether the cell is flipped vertically.</summary>
        public bool FlipY;

        /// <summary>Gets or sets the rotation in degrees (normalized to 0/90/180/270).</summary>
        public int Rotation;

        /// <summary>Gets whether the cell references a tile.</summary>
        public bool IsEmpty => TileId <= 0;

        /// <summary>Creates an empty cell.</summary>
        public static TileCell Empty => default;

        /// <summary>Creates a tile cell with normalized rotation.</summary>
        public static TileCell Create(int tileId, bool flipX = false, bool flipY = false, int rotation = 0)
        {
            int steps = ((rotation / 90) % 4 + 4) % 4;
            return new TileCell
            {
                TileId = EngineMath.Max(0, tileId),
                FlipX = flipX,
                FlipY = flipY,
                Rotation = steps * 90
            };
        }

        /// <inheritdoc />
        public bool Equals(TileCell other) =>
            TileId == other.TileId && FlipX == other.FlipX && FlipY == other.FlipY && Rotation == other.Rotation;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is TileCell other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(TileId, FlipX, FlipY, Rotation);

        /// <summary>Compares two cells for equality.</summary>
        public static bool operator ==(TileCell left, TileCell right) => left.Equals(right);

        /// <summary>Compares two cells for inequality.</summary>
        public static bool operator !=(TileCell left, TileCell right) => !left.Equals(right);
    }

    /// <summary>A sparse square chunk storing non-empty cells.</summary>
    public sealed class TileChunk
    {
        /// <summary>Gets or sets the chunk coordinate on the X axis.</summary>
        public int X { get; internal set; }

        /// <summary>Gets or sets the chunk coordinate on the Y axis.</summary>
        public int Y { get; internal set; }

        /// <summary>Gets the non-empty cells keyed by local index (localX + localY * chunkSize).</summary>
        public Dictionary<int, TileCell> Cells { get; } = new Dictionary<int, TileCell>();

        /// <summary>Gets the number of non-empty cells.</summary>
        public int Count => Cells.Count;
    }

    /// <summary>A visual layer in a tile map.</summary>
    public sealed class TileLayer
    {
        /// <summary>
        /// The tile chunk
        /// </summary>
        internal readonly Dictionary<long, TileChunk> Chunks = new Dictionary<long, TileChunk>();

        /// <summary>Gets or sets the layer name.</summary>
        public string Name { get; set; } = "Layer";

        /// <summary>Gets or sets whether the layer renders.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>Gets or sets the layer opacity in 0..1.</summary>
        public float Opacity { get; set; } = 1f;

        /// <summary>Gets or sets the layer sort order.</summary>
        public int Order { get; set; }

        /// <summary>Gets the number of loaded chunks.</summary>
        public int ChunkCount => Chunks.Count;

        /// <summary>Gets the chunks in the layer.</summary>
        public IEnumerable<TileChunk> LoadedChunks => Chunks.Values;
    }

    /// <summary>Identifies a dirty chunk for incremental render/collision/nav updates.</summary>
    public readonly struct TileChunkPosition : IEquatable<TileChunkPosition>
    {
        /// <summary>Initializes a dirty chunk position.</summary>
        public TileChunkPosition(int layerIndex, int chunkX, int chunkY)
        {
            LayerIndex = layerIndex;
            ChunkX = chunkX;
            ChunkY = chunkY;
        }

        /// <summary>Gets the layer index.</summary>
        public int LayerIndex { get; }

        /// <summary>Gets the chunk X coordinate.</summary>
        public int ChunkX { get; }

        /// <summary>Gets the chunk Y coordinate.</summary>
        public int ChunkY { get; }

        /// <inheritdoc />
        public bool Equals(TileChunkPosition other) =>
            LayerIndex == other.LayerIndex && ChunkX == other.ChunkX && ChunkY == other.ChunkY;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is TileChunkPosition other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(LayerIndex, ChunkX, ChunkY);
    }

    /// <summary>A resolved visual query result for a cell.</summary>
    public readonly struct TileCellView
    {
        /// <summary>Initializes a cell view.</summary>
        public TileCellView(int layerIndex, int x, int y, TileCell cell)
        {
            LayerIndex = layerIndex;
            X = x;
            Y = y;
            Cell = cell;
        }

        /// <summary>Gets the layer index.</summary>
        public int LayerIndex { get; }

        /// <summary>Gets the cell X coordinate.</summary>
        public int X { get; }

        /// <summary>Gets the cell Y coordinate.</summary>
        public int Y { get; }

        /// <summary>Gets the cell payload.</summary>
        public TileCell Cell { get; }
    }

    /// <summary>Sparse chunked tile map supporting negative cells, layers, autotiling and orientation transforms.</summary>
    public sealed class TileMap
    {
        /// <summary>Maximum number of decoded layers accepted from one map document.</summary>
        private const int MaxDecodedLayers = 256;
        /// <summary>Maximum number of decoded chunks accepted per layer.</summary>
        private const int MaxDecodedChunksPerLayer = 65536;
        /// <summary>Maximum total number of decoded cells accepted from one map document.</summary>
        private const int MaxDecodedCells = 1000000;
        /// <summary>
        /// The tile chunk position
        /// </summary>
        private readonly HashSet<TileChunkPosition> _dirtyChunks = new HashSet<TileChunkPosition>();

        /// <summary>Gets or sets the map name.</summary>
        public string Name { get; set; } = "TileMap";

        /// <summary>Gets or sets the tileset used by this map.</summary>
        public TileSet TileSet { get; set; } = new TileSet();

        /// <summary>Gets or sets the coordinate orientation.</summary>
        public TileMapOrientation Orientation { get; set; } = TileMapOrientation.Orthogonal;

        /// <summary>Gets or sets the chunk size in cells (1..256).</summary>
        public int ChunkSize { get; set; } = 16;

        /// <summary>Gets or sets the world-space origin of cell (0,0).</summary>
        public Vector2F Origin { get; set; }

        /// <summary>Gets or sets the deterministic seed used by variants and animation phase.</summary>
        public int Seed { get; set; } = 1337;

        /// <summary>Gets the content revision incremented on structural/tile changes.</summary>
        public int Revision { get; private set; }

        /// <summary>Gets the layers in render order as configured by callers.</summary>
        public List<TileLayer> Layers { get; } = new List<TileLayer>();

        /// <summary>Gets the current dirty chunks.</summary>
        public IReadOnlyCollection<TileChunkPosition> DirtyChunks => _dirtyChunks;

        /// <summary>Gets the number of dirty chunks without consuming them.</summary>
        public int DirtyChunkCount => _dirtyChunks.Count;

        /// <summary>Adds a new layer and returns its index.</summary>
        public int AddLayer(string name, int order = 0, bool visible = true, float opacity = 1f)
        {
            TileLayer layer = new TileLayer
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Layer" : name,
                Order = order,
                Visible = visible,
                Opacity = EngineMath.Clamp(opacity, 0f, 1f)
            };
            Layers.Add(layer);
            Revision++;
            return Layers.Count - 1;
        }

        /// <summary>Removes a layer and marks its chunks dirty for consumers to clear.</summary>
        public bool RemoveLayer(int layerIndex)
        {
            if (layerIndex < 0 || layerIndex >= Layers.Count)
            {
                return false;
            }

            TileLayer layer = Layers[layerIndex];
            foreach (TileChunk chunk in layer.Chunks.Values)
            {
                _dirtyChunks.Add(new TileChunkPosition(layerIndex, chunk.X, chunk.Y));
            }

            Layers.RemoveAt(layerIndex);
            Revision++;
            return true;
        }

        /// <summary>Gets a layer by index or null.</summary>
        public TileLayer GetLayer(int layerIndex) =>
            layerIndex >= 0 && layerIndex < Layers.Count ? Layers[layerIndex] : null;

        /// <summary>Gets the chunk count of a layer.</summary>
        public int GetLoadedChunkCount(int layerIndex) => GetLayer(layerIndex)?.ChunkCount ?? 0;

        /// <summary>Copies and clears the dirty chunk list.</summary>
        public void ConsumeDirtyChunks(List<TileChunkPosition> destination)
        {
            if (destination == null)
            {
                _dirtyChunks.Clear();
                return;
            }

            foreach (TileChunkPosition position in _dirtyChunks)
            {
                destination.Add(position);
            }

            _dirtyChunks.Clear();
        }

        /// <summary>Clears every layer, chunk and dirty marker.</summary>
        public void Clear()
        {
            foreach (TileLayer layer in Layers)
            {
                foreach (TileChunk chunk in layer.Chunks.Values)
                {
                    _dirtyChunks.Add(new TileChunkPosition(Layers.IndexOf(layer), chunk.X, chunk.Y));
                }

                layer.Chunks.Clear();
            }

            Revision++;
        }

        /// <summary>Computes floor division for negative and positive cell coordinates.</summary>
        public static int FloorDiv(int value, int divisor)
        {
            if (divisor <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(divisor));
            }

            int quotient = value / divisor;
            int remainder = value % divisor;
            if (remainder < 0)
            {
                quotient--;
            }

            return quotient;
        }

        /// <summary>Computes a non-negative modulo for negative coordinates.</summary>
        public static int PositiveMod(int value, int divisor)
        {
            if (divisor <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(divisor));
            }

            int remainder = value % divisor;
            return remainder < 0 ? remainder + divisor : remainder;
        }

        /// <summary>Gets the effective chunk size clamped to 1..256.</summary>
        public int EffectiveChunkSize => EngineMath.Clamp(ChunkSize, 1, 256);

        /// <summary>Converts a cell coordinate to its chunk coordinate and non-negative local cell.</summary>
        public void CellToChunk(int x, int y, out int chunkX, out int chunkY, out int localX, out int localY)
        {
            int size = EffectiveChunkSize;
            chunkX = FloorDiv(x, size);
            chunkY = FloorDiv(y, size);
            localX = PositiveMod(x, size);
            localY = PositiveMod(y, size);
        }

        /// <summary>Gets a copy of the cell at the given layer and coordinates.</summary>
        public TileCell GetTile(int layerIndex, int x, int y)
        {
            TileLayer layer = GetLayer(layerIndex);
            if (layer == null)
            {
                return TileCell.Empty;
            }

            int size = EffectiveChunkSize;
            CellToChunk(x, y, out int chunkX, out int chunkY, out int localX, out int localY);
            if (!layer.Chunks.TryGetValue(ChunkKey(chunkX, chunkY), out TileChunk chunk))
            {
                return TileCell.Empty;
            }

            return chunk.Cells.TryGetValue(localY * size + localX, out TileCell cell) ? cell : TileCell.Empty;
        }

        /// <summary>Returns whether a layer cell references a tile.</summary>
        public bool HasTile(int layerIndex, int x, int y) => !GetTile(layerIndex, x, y).IsEmpty;

        /// <summary>Sets a tile cell by tile id, applying flips/rotation and terrain autotiling.</summary>
        public bool SetTile(int layerIndex, int x, int y, int tileId, bool flipX = false, bool flipY = false,
            int rotation = 0, bool applyAutotile = true)
        {
            return SetTile(layerIndex, x, y, TileCell.Create(tileId, flipX, flipY, rotation), applyAutotile);
        }

        /// <summary>Sets a cell, updates sparse chunks, dirty regions and optional terrain neighbours.</summary>
        public bool SetTile(int layerIndex, int x, int y, TileCell cell, bool applyAutotile = true)
        {
            TileLayer layer = GetLayer(layerIndex);
            if (layer == null)
            {
                return false;
            }

            int size = EffectiveChunkSize;
            CellToChunk(x, y, out int chunkX, out int chunkY, out int localX, out int localY);
            long key = ChunkKey(chunkX, chunkY);
            layer.Chunks.TryGetValue(key, out TileChunk chunk);
            TileCell previous = TileCell.Empty;
            if (chunk != null)
            {
                chunk.Cells.TryGetValue(localY * size + localX, out previous);
            }

            if (previous == cell)
            {
                return false;
            }

            if (cell.IsEmpty)
            {
                if (chunk != null)
                {
                    chunk.Cells.Remove(localY * size + localX);
                    if (chunk.Cells.Count == 0)
                    {
                        layer.Chunks.Remove(key);
                    }
                }
            }
            else
            {
                if (chunk == null)
                {
                    chunk = new TileChunk { X = chunkX, Y = chunkY };
                    layer.Chunks[key] = chunk;
                }

                chunk.Cells[localY * size + localX] = cell;
            }

            MarkDirtyAround(layerIndex, x, y);
            Revision++;
            if (applyAutotile && TileSet != null)
            {
                RefreshAutotileAround(layerIndex, x, y);
            }

            return true;
        }

        /// <summary>Erases a cell.</summary>
        public bool EraseTile(int layerIndex, int x, int y, bool applyAutotile = true) =>
            SetTile(layerIndex, x, y, TileCell.Empty, applyAutotile);

        /// <summary>Gets a copy of gameplay data for the tile at a cell.</summary>
        public TileData GetTileData(int layerIndex, int x, int y)
        {
            TileCell cell = GetTile(layerIndex, x, y);
            if (cell.IsEmpty || TileSet == null)
            {
                return null;
            }

            TileDefinition definition = TileSet.GetDefinition(cell.TileId);
            return definition?.Data != null ? definition.Data.Clone() : null;
        }

        /// <summary>Gets a tile definition at a cell.</summary>
        public TileDefinition GetTileDefinition(int layerIndex, int x, int y)
        {
            TileCell cell = GetTile(layerIndex, x, y);
            if (cell.IsEmpty || TileSet == null)
            {
                return null;
            }

            return TileSet.Find(cell.TileId);
        }

        /// <summary>Finds cells whose tile has the given tag, optionally restricted to a layer.</summary>
        public List<TileCellView> FindTilesByTag(int layerIndex, string tag, int maxResults = 256)
        {
            List<TileCellView> results = new List<TileCellView>();
            if (maxResults <= 0 || string.IsNullOrWhiteSpace(tag))
            {
                return results;
            }

            int start = layerIndex < 0 ? 0 : layerIndex;
            int end = layerIndex < 0 ? Layers.Count : EngineMath.Min(Layers.Count, layerIndex + 1);
            for (int l = start; l < end && results.Count < maxResults; l++)
            {
                int size = EffectiveChunkSize;
                foreach (TileChunk chunk in Layers[l].Chunks.Values)
                {
                    foreach (KeyValuePair<int, TileCell> pair in chunk.Cells)
                    {
                        TileDefinition definition = TileSet?.GetDefinition(pair.Value.TileId);
                        if (definition == null || !HasTag(definition, tag))
                        {
                            continue;
                        }

                        int localX = pair.Key % size;
                        int localY = pair.Key / size;
                        results.Add(new TileCellView(l, chunk.X * size + localX, chunk.Y * size + localY,
                            pair.Value));
                        if (results.Count >= maxResults)
                        {
                            return results;
                        }
                    }
                }
            }

            return results;
        }

        /// <summary>Resolves deterministic variant and animation frame selection for a cell at the given time.</summary>
        public TileCell GetResolvedVisualTile(int layerIndex, int x, int y, float time = 0f)
        {
            TileCell cell = GetTile(layerIndex, x, y);
            if (cell.IsEmpty || TileSet == null)
            {
                return cell;
            }

            uint hash = DeterministicHash(x, y, Seed);
            TileDefinition definition = TileSet.GetDefinition(cell.TileId);
            if (definition == null)
            {
                return cell;
            }

            int selectedTileId = cell.TileId;
            if (definition.Variants != null && definition.Variants.Count > 0)
            {
                float totalWeight = 0f;
                for (int i = 0; i < definition.Variants.Count; i++)
                {
                    totalWeight += EngineMathF.Max(0f, definition.Variants[i].Weight);
                }

                if (totalWeight > 0f)
                {
                    float roll = (hash & 0xFFFF) / 65536f * totalWeight;
                    float cursor = 0f;
                    int selectedVariant = definition.Variants.Count - 1;
                    for (int i = 0; i < definition.Variants.Count; i++)
                    {
                        cursor += EngineMathF.Max(0f, definition.Variants[i].Weight);
                        if (roll <= cursor && (i == 0 || selectedVariant == definition.Variants.Count - 1))
                        {
                            selectedVariant = i;
                        }
                    }

                    selectedTileId = definition.Variants[selectedVariant].TileId;
                }
            }

            TileDefinition selected = TileSet.GetDefinition(selectedTileId) ?? definition;
            if (selected.AnimationFrames != null && selected.AnimationFrames.Count > 0)
            {
                float cycle = 0f;
                for (int i = 0; i < selected.AnimationFrames.Count; i++)
                {
                    cycle += EngineMathF.Max(0.001f, selected.AnimationFrames[i].Duration);
                }

                float localTime = selected.AnimateSynchronized
                    ? time
                    : time + (hash & 0xFFFF) / 65536f * cycle;
                float phase = localTime % cycle;
                if (phase < 0f)
                {
                    phase += cycle;
                }

                float cursor = 0f;
                for (int i = 0; i < selected.AnimationFrames.Count; i++)
                {
                    cursor += EngineMathF.Max(0.001f, selected.AnimationFrames[i].Duration);
                    if (phase <= cursor)
                    {
                        selectedTileId = selected.AnimationFrames[i].TileId;
                        break;
                    }
                }
            }

            cell.TileId = selectedTileId;
            return cell;
        }

        /// <summary>Gets the world-space center of a cell for the configured orientation.</summary>
        public Vector2F CellToWorldCenter(int x, int y)
        {
            float width = TileSet != null ? EngineMath.Max(1, TileSet.TileWidth) : 32f;
            float height = TileSet != null ? EngineMath.Max(1, TileSet.TileHeight) : 32f;
            switch (Orientation)
            {
                case TileMapOrientation.Isometric:
                    return new Vector2F(
                        Origin.X + (x - y) * (width * 0.5f),
                        Origin.Y + (x + y) * (height * 0.5f));
                case TileMapOrientation.Hex:
                    return new Vector2F(
                        Origin.X + width * (x + y * 0.5f),
                        Origin.Y + height * 0.75f * y);
                default:
                    return new Vector2F(
                        Origin.X + (x + 0.5f) * width,
                        Origin.Y + (y + 0.5f) * height);
            }
        }

        /// <summary>Converts a world point to a cell deterministically for the configured orientation.</summary>
        public void WorldToCell(Vector2F world, out int x, out int y)
        {
            float width = TileSet != null ? EngineMath.Max(1, TileSet.TileWidth) : 32f;
            float height = TileSet != null ? EngineMath.Max(1, TileSet.TileHeight) : 32f;
            float wx = world.X - Origin.X;
            float wy = world.Y - Origin.Y;
            switch (Orientation)
            {
                case TileMapOrientation.Isometric:
                {
                    float u = wx / (width * 0.5f);
                    float v = wy / (height * 0.5f);
                    x = (int)EngineMathF.Floor((u + v) * 0.5f + 0.5f);
                    y = (int)EngineMathF.Floor((v - u) * 0.5f + 0.5f);
                    break;
                }
                case TileMapOrientation.Hex:
                {
                    float q = wx / width - wy / (height * 1.5f);
                    float r = wy / (height * 0.75f);
                    CubeRound(q, r, out x, out y);
                    break;
                }
                default:
                    x = (int)EngineMathF.Floor(wx / width);
                    y = (int)EngineMathF.Floor(wy / height);
                    break;
            }
        }

        /// <summary>Returns the axis-aligned world bounds of an orthogonal cell.</summary>
        public Bounds2D GetCellBounds(int x, int y)
        {
            Vector2F center = CellToWorldCenter(x, y);
            float width = TileSet != null ? EngineMath.Max(1, TileSet.TileWidth) : 32f;
            float height = TileSet != null ? EngineMath.Max(1, TileSet.TileHeight) : 32f;
            switch (Orientation)
            {
                case TileMapOrientation.Isometric:
                    return new Bounds2D(
                        new Vector2F(center.X - width * 0.5f, center.Y - height * 0.5f),
                        new Vector2F(center.X + width * 0.5f, center.Y + height * 0.5f));
                case TileMapOrientation.Hex:
                    return new Bounds2D(
                        new Vector2F(center.X - width * 0.5f, center.Y - height * 0.5f),
                        new Vector2F(center.X + width * 0.5f, center.Y + height * 0.5f));
                default:
                    return Bounds2D.FromMinAndSize(
                        new Vector2F(Origin.X + x * width, Origin.Y + y * height),
                        new Vector2F(width, height));
            }
        }

        /// <summary>Enumerates non-empty cells in loaded chunks whose world center lies in the bounds.</summary>
        public List<TileCellView> GetCellsInBounds(int layerIndex, Bounds2D worldBounds,
            bool resolveVisuals = false, float time = 0f)
        {
            List<TileCellView> results = new List<TileCellView>();
            TileLayer layer = GetLayer(layerIndex);
            if (layer == null || !layer.Visible && resolveVisuals)
            {
                return results;
            }

            int size = EffectiveChunkSize;
            foreach (TileChunk chunk in layer.Chunks.Values)
            {
                int baseX = chunk.X * size;
                int baseY = chunk.Y * size;
                Vector2F c00 = CellToWorldCenter(baseX, baseY);
                Vector2F c10 = CellToWorldCenter(baseX + size - 1, baseY);
                Vector2F c01 = CellToWorldCenter(baseX, baseY + size - 1);
                Vector2F c11 = CellToWorldCenter(baseX + size - 1, baseY + size - 1);
                Vector2F stepX = CellToWorldCenter(baseX + 1, baseY) - c00;
                Vector2F stepY = CellToWorldCenter(baseX, baseY + 1) - c00;
                float margin = EngineMathF.Abs(stepX.X) + EngineMathF.Abs(stepX.Y) +
                               EngineMathF.Abs(stepY.X) + EngineMathF.Abs(stepY.Y) + 0.001f;
                float chunkMinX = EngineMathF.Min(EngineMathF.Min(c00.X, c10.X), EngineMathF.Min(c01.X, c11.X)) - margin;
                float chunkMinY = EngineMathF.Min(EngineMathF.Min(c00.Y, c10.Y), EngineMathF.Min(c01.Y, c11.Y)) - margin;
                float chunkMaxX = EngineMathF.Max(EngineMathF.Max(c00.X, c10.X), EngineMathF.Max(c01.X, c11.X)) + margin;
                float chunkMaxY = EngineMathF.Max(EngineMathF.Max(c00.Y, c10.Y), EngineMathF.Max(c01.Y, c11.Y)) + margin;
                if (chunkMaxX < worldBounds.Min.X || chunkMinX > worldBounds.Max.X ||
                    chunkMaxY < worldBounds.Min.Y || chunkMinY > worldBounds.Max.Y)
                {
                    continue;
                }

                foreach (KeyValuePair<int, TileCell> pair in chunk.Cells)
                {
                    int localX = pair.Key % size;
                    int localY = pair.Key / size;
                    int x = baseX + localX;
                    int y = baseY + localY;
                    Vector2F center = CellToWorldCenter(x, y);
                    if (!worldBounds.Contains(center))
                    {
                        continue;
                    }

                    results.Add(new TileCellView(layerIndex, x, y,
                        resolveVisuals ? GetResolvedVisualTile(layerIndex, x, y, time) : pair.Value));
                }
            }

            return results;
        }

        /// <summary>Serializes the map to deterministic JSON preserving layers, chunks and negative cells.</summary>
        public string Serialize()
        {
            StringBuilder builder = new StringBuilder(1024);
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Name", Name);
            AppendInt(builder, ref first, "Orientation", (int)Orientation);
            AppendInt(builder, ref first, "ChunkSize", EffectiveChunkSize);
            AppendInt(builder, ref first, "Seed", Seed);
            AppendFloat(builder, ref first, "OriginX", Origin.X);
            AppendFloat(builder, ref first, "OriginY", Origin.Y);
            AppendString(builder, ref first, "TexturePath", TileSet != null ? TileSet.TexturePath : string.Empty);
            AppendInt(builder, ref first, "TileWidth", TileSet != null ? TileSet.TileWidth : 32);
            AppendInt(builder, ref first, "TileHeight", TileSet != null ? TileSet.TileHeight : 32);
            AppendName(builder, ref first, "Layers");
            builder.Append('[');
            for (int l = 0; l < Layers.Count; l++)
            {
                if (l > 0)
                {
                    builder.Append(',');
                }

                TileLayer layer = Layers[l];
                builder.Append('{');
                bool layerFirst = true;
                AppendString(builder, ref layerFirst, "Name", layer.Name);
                AppendBool(builder, ref layerFirst, "Visible", layer.Visible);
                AppendFloat(builder, ref layerFirst, "Opacity", layer.Opacity);
                AppendInt(builder, ref layerFirst, "Order", layer.Order);
                AppendName(builder, ref layerFirst, "Chunks");
                builder.Append('[');
                List<TileChunk> chunks = new List<TileChunk>(layer.Chunks.Values);
                chunks.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
                for (int c = 0; c < chunks.Count; c++)
                {
                    if (c > 0)
                    {
                        builder.Append(',');
                    }

                    TileChunk chunk = chunks[c];
                    builder.Append('{');
                    bool chunkFirst = true;
                    AppendInt(builder, ref chunkFirst, "X", chunk.X);
                    AppendInt(builder, ref chunkFirst, "Y", chunk.Y);
                    AppendName(builder, ref chunkFirst, "Cells");
                    builder.Append('[');
                    List<int> keys = new List<int>(chunk.Cells.Keys);
                    keys.Sort();
                    for (int k = 0; k < keys.Count; k++)
                    {
                        if (k > 0)
                        {
                            builder.Append(',');
                        }

                        TileCell cell = chunk.Cells[keys[k]];
                        builder.Append('{');
                        bool cellFirst = true;
                        AppendInt(builder, ref cellFirst, "Key", keys[k]);
                        AppendInt(builder, ref cellFirst, "TileId", cell.TileId);
                        AppendBool(builder, ref cellFirst, "FlipX", cell.FlipX);
                        AppendBool(builder, ref cellFirst, "FlipY", cell.FlipY);
                        AppendInt(builder, ref cellFirst, "Rotation", cell.Rotation);
                        builder.Append('}');
                    }

                    builder.Append("]}");
                }

                builder.Append("]}");
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Deserializes a tile map into a map using the supplied tileset.</summary>
        public static bool TryDeserialize(string json, TileSet tileSet, out TileMap map, out string error)
        {
            map = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Tile map JSON is empty.";
                return false;
            }

            if (json.Length > 64 * 1024 * 1024)
            {
                error = "Tile map JSON is too large.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = JsonSimple.ParseObject(json);
                TileMap result = new TileMap
                {
                    TileSet = tileSet ?? new TileSet(),
                    Name = GetString(root, "Name", "TileMap"),
                    Orientation = (TileMapOrientation)GetInt(root, "Orientation", 0),
                    ChunkSize = EngineMath.Clamp(GetInt(root, "ChunkSize", 16), 1, 256),
                    Seed = GetInt(root, "Seed", 1337),
                    Origin = new Vector2F(GetFloat(root, "OriginX", 0f), GetFloat(root, "OriginY", 0f))
                };
                if (result.TileSet != null)
                {
                    if (root.TryGetValue("TexturePath", out string texture))
                    {
                        result.TileSet.TexturePath = texture;
                    }

                    result.TileSet.TileWidth = EngineMath.Max(1, GetInt(root, "TileWidth", result.TileSet.TileWidth));
                    result.TileSet.TileHeight = EngineMath.Max(1, GetInt(root, "TileHeight", result.TileSet.TileHeight));
                }

                if (root.TryGetValue("Layers", out string layersRaw))
                {
                    List<string> layerObjects = SplitArray(layersRaw);
                    if (layerObjects.Count > MaxDecodedLayers)
                    {
                        error = "Tile map has too many layers.";
                        return false;
                    }

                    int totalCells = 0;
                    for (int l = 0; l < layerObjects.Count; l++)
                    {
                        Dictionary<string, string> layerData = JsonSimple.ParseObject(layerObjects[l]);
                        int layerIndex = result.AddLayer(GetString(layerData, "Name", "Layer"),
                            GetInt(layerData, "Order", 0), GetBool(layerData, "Visible", true),
                            GetFloat(layerData, "Opacity", 1f));
                        if (layerData.TryGetValue("Chunks", out string chunksRaw))
                        {
                            List<string> chunkObjects = SplitArray(chunksRaw);
                            if (chunkObjects.Count > MaxDecodedChunksPerLayer)
                            {
                                error = "Tile map layer has too many chunks.";
                                return false;
                            }

                            for (int c = 0; c < chunkObjects.Count; c++)
                            {
                                Dictionary<string, string> chunkData = JsonSimple.ParseObject(chunkObjects[c]);
                                if (!chunkData.TryGetValue("Cells", out string cellsRaw))
                                {
                                    continue;
                                }

                                List<string> cellObjects = SplitArray(cellsRaw);
                                int size = result.EffectiveChunkSize;
                                int cellsPerChunk = size * size;
                                if (cellObjects.Count > cellsPerChunk)
                                {
                                    error = "Tile chunk has too many cells.";
                                    return false;
                                }

                                totalCells += cellObjects.Count;
                                if (totalCells > MaxDecodedCells)
                                {
                                    error = "Tile map has too many cells.";
                                    return false;
                                }

                                int chunkX = GetInt(chunkData, "X", 0);
                                int chunkY = GetInt(chunkData, "Y", 0);
                                for (int k = 0; k < cellObjects.Count; k++)
                                {
                                    Dictionary<string, string> cellData = JsonSimple.ParseObject(cellObjects[k]);
                                    int key = GetInt(cellData, "Key", -1);
                                    if (key < 0 || key >= cellsPerChunk)
                                    {
                                        error = "Tile cell local key out of range: " + key;
                                        return false;
                                    }

                                    long globalXLong = (long)chunkX * size + (key % size);
                                    long globalYLong = (long)chunkY * size + (key / size);
                                    if (globalXLong < int.MinValue || globalXLong > int.MaxValue ||
                                        globalYLong < int.MinValue || globalYLong > int.MaxValue)
                                    {
                                        error = "Tile cell coordinate overflows the supported range.";
                                        return false;
                                    }

                                    int globalX = (int)globalXLong;
                                    int globalY = (int)globalYLong;
                                    result.SetTile(layerIndex, globalX, globalY,
                                        TileCell.Create(GetInt(cellData, "TileId", 0),
                                            GetBool(cellData, "FlipX", false), GetBool(cellData, "FlipY", false),
                                            GetInt(cellData, "Rotation", 0)), false);
                                }
                            }
                        }
                    }
                }

                result.ConsumeDirtyChunks(null);
                map = result;
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Marks the dirty around using the specified layer index
        /// </summary>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void MarkDirtyAround(int layerIndex, int x, int y)
        {
            int size = EffectiveChunkSize;
            CellToChunk(x, y, out int cx, out int cy, out int lx, out int ly);
            _dirtyChunks.Add(new TileChunkPosition(layerIndex, cx, cy));
            if (lx == 0)
            {
                _dirtyChunks.Add(new TileChunkPosition(layerIndex, cx - 1, cy));
            }
            else if (lx == size - 1)
            {
                _dirtyChunks.Add(new TileChunkPosition(layerIndex, cx + 1, cy));
            }

            if (ly == 0)
            {
                _dirtyChunks.Add(new TileChunkPosition(layerIndex, cx, cy - 1));
            }
            else if (ly == size - 1)
            {
                _dirtyChunks.Add(new TileChunkPosition(layerIndex, cx, cy + 1));
            }
        }

        /// <summary>
        /// Refreshes the autotile around using the specified layer index
        /// </summary>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void RefreshAutotileAround(int layerIndex, int x, int y)
        {
            RefreshAutotileCell(layerIndex, x, y);
            RefreshAutotileCell(layerIndex, x + 1, y);
            RefreshAutotileCell(layerIndex, x - 1, y);
            RefreshAutotileCell(layerIndex, x, y + 1);
            RefreshAutotileCell(layerIndex, x, y - 1);
        }

        /// <summary>
        /// Refreshes the autotile cell using the specified layer index
        /// </summary>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void RefreshAutotileCell(int layerIndex, int x, int y)
        {
            TileCell cell = GetTile(layerIndex, x, y);
            if (cell.IsEmpty)
            {
                return;
            }

            TileDefinition definition = TileSet.GetDefinition(cell.TileId);
            if (definition == null || definition.TerrainId <= 0)
            {
                return;
            }

            TileAutotileRule rule = TileSet.GetTerrainRule(definition.TerrainId);
            if (rule == null)
            {
                return;
            }

            int mask = 0;
            if (HasTerrain(layerIndex, x, y - 1, definition.TerrainId))
            {
                mask |= 1;
            }

            if (HasTerrain(layerIndex, x + 1, y, definition.TerrainId))
            {
                mask |= 2;
            }

            if (HasTerrain(layerIndex, x, y + 1, definition.TerrainId))
            {
                mask |= 4;
            }

            if (HasTerrain(layerIndex, x - 1, y, definition.TerrainId))
            {
                mask |= 8;
            }

            int resolvedId = rule.MaskToTileIds[mask];
            if (resolvedId <= 0 || resolvedId == cell.TileId)
            {
                return;
            }

            cell.TileId = resolvedId;
            SetTileRaw(layerIndex, x, y, cell);
        }

        /// <summary>
        /// Sets the tile raw using the specified layer index
        /// </summary>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        private void SetTileRaw(int layerIndex, int x, int y, TileCell cell)
        {
            int size = EffectiveChunkSize;
            CellToChunk(x, y, out int cx, out int cy, out int lx, out int ly);
            if (!Layers[layerIndex].Chunks.TryGetValue(ChunkKey(cx, cy), out TileChunk chunk))
            {
                chunk = new TileChunk { X = cx, Y = cy };
                Layers[layerIndex].Chunks[ChunkKey(cx, cy)] = chunk;
            }

            chunk.Cells[ly * size + lx] = cell;
            Revision++;
            MarkDirtyAround(layerIndex, x, y);
        }

        /// <summary>
        /// Hases the terrain using the specified layer index
        /// </summary>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="terrainId">The terrain id</param>
        /// <returns>The bool</returns>
        private bool HasTerrain(int layerIndex, int x, int y, int terrainId)
        {
            TileCell cell = GetTile(layerIndex, x, y);
            if (cell.IsEmpty)
            {
                return false;
            }

            TileDefinition definition = TileSet.GetDefinition(cell.TileId);
            return definition != null && definition.TerrainId == terrainId;
        }

        /// <summary>
        /// Chunks the key using the specified chunk x
        /// </summary>
        /// <param name="chunkX">The chunk</param>
        /// <param name="chunkY">The chunk</param>
        /// <returns>The long</returns>
        private static long ChunkKey(int chunkX, int chunkY) => ((long)chunkX << 32) ^ (uint)chunkY;

        /// <summary>
        /// Hases the tag using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
        /// <param name="tag">The tag</param>
        /// <returns>The bool</returns>
        private static bool HasTag(TileDefinition definition, string tag)
        {
            if (definition.Tags == null)
            {
                return false;
            }

            for (int i = 0; i < definition.Tags.Count; i++)
            {
                if (string.Equals(definition.Tags[i], tag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Deterministics the hash using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The uint</returns>
        private static uint DeterministicHash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B9u;
                h ^= (uint)x * 0x85EBCA6Bu;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE35u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                return h;
            }
        }

        /// <summary>
        /// Cubes the round using the specified q
        /// </summary>
        /// <param name="q">The </param>
        /// <param name="r">The </param>
        /// <param name="outQ">The out</param>
        /// <param name="outR">The out</param>
        private static void CubeRound(float q, float r, out int outQ, out int outR)
        {
            float s = -q - r;
            float rq = EngineMathF.Round(q);
            float rr = EngineMathF.Round(r);
            float rs = EngineMathF.Round(s);
            float qDiff = EngineMathF.Abs(rq - q);
            float rDiff = EngineMathF.Abs(rr - r);
            float sDiff = EngineMathF.Abs(rs - s);
            if (qDiff > rDiff && qDiff > sDiff)
            {
                rq = -rr - rs;
            }
            else if (rDiff > sDiff)
            {
                rr = -rq - rs;
            }

            outQ = (int)rq;
            outR = (int)rr;
        }

        /// <summary>
        /// Appends the name using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AppendQuoted(builder, name);
            builder.Append(':');
        }

        /// <summary>
        /// Appends the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            AppendQuoted(builder, value);
        }

        /// <summary>
        /// Appends the int using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the float using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the bool using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }

        /// <summary>
        /// Appends the quoted using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        private static void AppendQuoted(StringBuilder builder, string value)
        {
            builder.Append('"');
            string safe = value ?? string.Empty;
            for (int i = 0; i < safe.Length; i++)
            {
                char c = safe[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\u");
                            builder.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        /// <summary>
        /// Gets the string using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string GetString(Dictionary<string, string> data, string key, string fallback) =>
            data.TryGetValue(key, out string value) ? value : fallback;

        /// <summary>
        /// Gets the int using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int GetInt(Dictionary<string, string> data, string key, int fallback) =>
            data.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the float using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float GetFloat(Dictionary<string, string> data, string key, float fallback) =>
            data.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the bool using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        private static bool GetBool(Dictionary<string, string> data, string key, bool fallback) =>
            data.TryGetValue(key, out string value) && bool.TryParse(value, out bool parsed) ? parsed : fallback;

        /// <summary>
        /// Splits the array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The items</returns>
        private static List<string> SplitArray(string raw)
        {
            List<string> items = new List<string>();
            string text = raw.Trim();
            if (text.Length < 2 || text[0] != '[' || text[text.Length - 1] != ']')
            {
                return items;
            }

            int depth = 0;
            bool inString = false;
            bool escaped = false;
            int start = 1;
            for (int i = 1; i < text.Length - 1; i++)
            {
                char c = text[i];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                }
                else if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                }
                else if (c == ',' && depth == 0)
                {
                    items.Add(text.Substring(start, i - start).Trim());
                    start = i + 1;
                }
            }

            string last = text.Substring(start, text.Length - 1 - start).Trim();
            if (last.Length > 0)
            {
                items.Add(last);
            }

            return items;
        }
    }

    /// <summary>Cell transform helpers used by brushes, copy/paste and authoring tools.</summary>
    public static class TileCellTransform
    {
        /// <summary>Rotates a cell clockwise by 90 degrees while preserving flips semantics.</summary>
        public static TileCell RotateClockwise(TileCell cell)
        {
            if (cell.IsEmpty)
            {
                return cell;
            }

            int rotation = (cell.Rotation + 90) % 360;
            bool flipX = cell.FlipX;
            bool flipY = cell.FlipY;
            if (cell.Rotation == 90)
            {
                flipX = cell.FlipY;
                flipY = !cell.FlipX;
            }
            else if (cell.Rotation == 270)
            {
                flipX = !cell.FlipY;
                flipY = cell.FlipX;
            }

            cell.Rotation = rotation;
            cell.FlipX = flipX;
            cell.FlipY = flipY;
            return cell;
        }

        /// <summary>Toggles horizontal flip on a cell.</summary>
        public static TileCell FlipHorizontal(TileCell cell)
        {
            cell.FlipX = !cell.FlipX;
            return cell;
        }

        /// <summary>Toggles vertical flip on a cell.</summary>
        public static TileCell FlipVertical(TileCell cell)
        {
            cell.FlipY = !cell.FlipY;
            return cell;
        }
    }

    /// <summary>A copied rectangular tile selection with relative cell offsets.</summary>
    public sealed class TileClipboard
    {
        /// <summary>Gets or sets the selection width.</summary>
        public int Width { get; set; }

        /// <summary>Gets or sets the selection height.</summary>
        public int Height { get; set; }

        /// <summary>Gets the cells keyed by relative x/y pair (relativeX, relativeY, cell).</summary>
        public List<TileClipboardCell> Cells { get; } = new List<TileClipboardCell>();
    }

    /// <summary>A cell stored in a <see cref="TileClipboard" />.</summary>
    public readonly struct TileClipboardCell
    {
        /// <summary>Initializes a clipboard cell.</summary>
        public TileClipboardCell(int x, int y, TileCell cell)
        {
            X = x;
            Y = y;
            Cell = cell;
        }

        /// <summary>Gets the relative x offset.</summary>
        public int X { get; }

        /// <summary>Gets the relative y offset.</summary>
        public int Y { get; }

        /// <summary>Gets the cell payload.</summary>
        public TileCell Cell { get; }
    }

    /// <summary>Interactive tile authoring operations with bounded flood fill and undo/redo per gesture.</summary>
    public sealed class SceneTilemapEditor
    {
        /// <summary>
        /// The tile edit operation
        /// </summary>
        private readonly List<TileEditOperation> _undo = new List<TileEditOperation>();
        /// <summary>
        /// The tile edit operation
        /// </summary>
        private readonly List<TileEditOperation> _redo = new List<TileEditOperation>();

        /// <summary>Initializes the editor around a tile map.</summary>
        public SceneTilemapEditor(TileMap map, int layerIndex = 0)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            LayerIndex = layerIndex;
            Brush = TileCell.Create(1);
        }

        /// <summary>Gets the edited tile map.</summary>
        public TileMap Map { get; }

        /// <summary>Gets or sets the active layer index.</summary>
        public int LayerIndex { get; set; }

        /// <summary>Gets or sets the brush cell.</summary>
        public TileCell Brush { get; set; }

        /// <summary>Gets whether an undo operation is available.</summary>
        public bool CanUndo => _undo.Count > 0;

        /// <summary>Gets whether a redo operation is available.</summary>
        public bool CanRedo => _redo.Count > 0;

        /// <summary>Gets the number of stored undo operations.</summary>
        public int UndoCount => _undo.Count;

        /// <summary>Applies the current brush to one cell.</summary>
        public bool Paint(int x, int y) => PaintCell(x, y, Brush);

        /// <summary>Erases one cell.</summary>
        public bool Erase(int x, int y) => PaintCell(x, y, TileCell.Empty);

        /// <summary>Paints a rectangular area inclusively, rejecting excessively large regions.</summary>
        public bool PaintRectangle(int x0, int y0, int x1, int y1, int maxCells = 65536)
        {
            long minX = EngineMath.Min(x0, x1);
            long maxX = EngineMath.Max(x0, x1);
            long minY = EngineMath.Min(y0, y1);
            long maxY = EngineMath.Max(y0, y1);
            long width = maxX - minX + 1;
            long height = maxY - minY + 1;
            if (width <= 0 || height <= 0 || maxCells < 0 ||
                width > maxCells || height > maxCells || width * height > maxCells)
            {
                return false;
            }

            List<TilePaint> paints = new List<TilePaint>((int)(width * height));
            for (long y = minY; y <= maxY; y++)
            {
                for (long x = minX; x <= maxX; x++)
                {
                    paints.Add(new TilePaint((int)x, (int)y, Brush));
                }
            }

            return ApplyPaints(paints);
        }

        /// <summary>Paints a Bresenham line inclusively.</summary>
        public bool PaintLine(int x0, int y0, int x1, int y1)
        {
            List<TilePaint> paints = new List<TilePaint>();
            int dx = EngineMath.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -EngineMath.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            int x = x0;
            int y = y0;
            int guard = EngineMath.Max(EngineMath.Abs(x1 - x0), EngineMath.Abs(y1 - y0)) + 2;
            while (guard-- > 0)
            {
                paints.Add(new TilePaint(x, y, Brush));
                if (x == x1 && y == y1)
                {
                    break;
                }

                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x += sx;
                }

                if (e2 <= dx)
                {
                    err += dx;
                    y += sy;
                }
            }

            return ApplyPaints(paints);
        }

        /// <summary>Flood fills a contiguous region, rolling back if the configured cell limit is exceeded.</summary>
        public bool TryFloodFill(int startX, int startY, TileCell replacement, int maxCells, out string error)
        {
            error = string.Empty;
            if (maxCells <= 0)
            {
                error = "Flood fill requires a positive cell limit.";
                return false;
            }

            TileCell target = Map.GetTile(LayerIndex, startX, startY);
            if (target == replacement)
            {
                return true;
            }

            List<TilePaint> region = new List<TilePaint>();
            HashSet<long> visited = new HashSet<long>();
            Queue<(int X, int Y)> queue = new Queue<(int X, int Y)>();
            queue.Enqueue((startX, startY));
            while (queue.Count > 0)
            {
                (int x, int y) = queue.Dequeue();
                long key = ((long)x << 32) ^ (uint)y;
                if (!visited.Add(key))
                {
                    continue;
                }

                TileCell current = Map.GetTile(LayerIndex, x, y);
                if (current != target)
                {
                    continue;
                }

                if (region.Count >= maxCells)
                {
                    error = "Flood fill exceeded the limit of " + maxCells + " cells.";
                    return false;
                }

                region.Add(new TilePaint(x, y, replacement));
                queue.Enqueue((x + 1, y));
                queue.Enqueue((x - 1, y));
                queue.Enqueue((x, y + 1));
                queue.Enqueue((x, y - 1));
            }

            return ApplyPaints(region);
        }

        /// <summary>Copies a rectangular selection into a clipboard.</summary>
        public TileClipboard CopyRegion(int x, int y, int width, int height)
        {
            TileClipboard clipboard = new TileClipboard
            {
                Width = EngineMath.Max(0, width),
                Height = EngineMath.Max(0, height)
            };
            for (int oy = 0; oy < clipboard.Height; oy++)
            {
                for (int ox = 0; ox < clipboard.Width; ox++)
                {
                    clipboard.Cells.Add(new TileClipboardCell(ox, oy,
                        Map.GetTile(LayerIndex, x + ox, y + oy)));
                }
            }

            return clipboard;
        }

        /// <summary>Pastes a clipboard at a destination cell, applying optional rotation and flips.</summary>
        public bool Paste(TileClipboard clipboard, int x, int y, int rotationSteps = 0, bool flipX = false,
            bool flipY = false)
        {
            if (clipboard == null || clipboard.Cells.Count == 0)
            {
                return false;
            }

            List<TilePaint> paints = new List<TilePaint>(clipboard.Cells.Count);
            int width = clipboard.Width;
            int height = clipboard.Height;
            for (int i = 0; i < clipboard.Cells.Count; i++)
            {
                TileClipboardCell entry = clipboard.Cells[i];
                TileCell cell = entry.Cell;
                int steps = ((rotationSteps % 4) + 4) % 4;
                for (int r = 0; r < steps; r++)
                {
                    cell = TileCellTransform.RotateClockwise(cell);
                }

                if (flipX)
                {
                    cell = TileCellTransform.FlipHorizontal(cell);
                }

                if (flipY)
                {
                    cell = TileCellTransform.FlipVertical(cell);
                }

                int ox = flipX ? width - 1 - entry.X : entry.X;
                int oy = flipY ? height - 1 - entry.Y : entry.Y;
                paints.Add(new TilePaint(x + ox, y + oy, cell));
            }

            return ApplyPaints(paints);
        }

        /// <summary>Returns the eyedropper cell at a coordinate.</summary>
        public TileCell Pick(int x, int y) => Map.GetTile(LayerIndex, x, y);

        /// <summary>Reverts the last operation.</summary>
        public bool Undo()
        {
            if (_undo.Count == 0)
            {
                return false;
            }

            TileEditOperation operation = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            for (int i = operation.Changes.Count - 1; i >= 0; i--)
            {
                TileCellChange change = operation.Changes[i];
                Map.SetTile(change.LayerIndex, change.X, change.Y, change.Previous);
            }

            _redo.Add(operation);
            return true;
        }

        /// <summary>Reapplies the last undone operation.</summary>
        public bool Redo()
        {
            if (_redo.Count == 0)
            {
                return false;
            }

            TileEditOperation operation = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            for (int i = 0; i < operation.Changes.Count; i++)
            {
                TileCellChange change = operation.Changes[i];
                Map.SetTile(change.LayerIndex, change.X, change.Y, change.Next);
            }

            _undo.Add(operation);
            return true;
        }

        /// <summary>
        /// Paints the cell using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        /// <returns>The bool</returns>
        private bool PaintCell(int x, int y, TileCell cell) =>
            ApplyPaints(new List<TilePaint> { new TilePaint(x, y, cell) });

        /// <summary>
        /// Applies the paints using the specified paints
        /// </summary>
        /// <param name="paints">The paints</param>
        /// <returns>The bool</returns>
        private bool ApplyPaints(List<TilePaint> paints)
        {
            if (Map == null || Map.GetLayer(LayerIndex) == null)
            {
                return false;
            }

            TileEditOperation operation = new TileEditOperation();
            for (int i = 0; i < paints.Count; i++)
            {
                TilePaint paint = paints[i];
                TileCell current = Map.GetTile(LayerIndex, paint.X, paint.Y);
                if (current == paint.Cell || !Map.SetTile(LayerIndex, paint.X, paint.Y, paint.Cell))
                {
                    continue;
                }

                operation.Changes.Add(new TileCellChange(LayerIndex, paint.X, paint.Y, current, paint.Cell));
            }

            if (operation.Changes.Count == 0)
            {
                return false;
            }

            _undo.Add(operation);
            _redo.Clear();
            return true;
        }

        /// <summary>
        /// The tile paint
        /// </summary>
        private readonly struct TilePaint
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TilePaint"/> class
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="cell">The cell</param>
            public TilePaint(int x, int y, TileCell cell)
            {
                X = x;
                Y = y;
                Cell = cell;
            }

            /// <summary>
            /// Gets the value of the x
            /// </summary>
            public int X { get; }
            /// <summary>
            /// Gets the value of the y
            /// </summary>
            public int Y { get; }
            /// <summary>
            /// Gets the value of the cell
            /// </summary>
            public TileCell Cell { get; }
        }

        /// <summary>
        /// The tile edit operation class
        /// </summary>
        private sealed class TileEditOperation
        {
            /// <summary>
            /// Gets the value of the changes
            /// </summary>
            public List<TileCellChange> Changes { get; } = new List<TileCellChange>();
        }

        /// <summary>
        /// The tile cell change
        /// </summary>
        private readonly struct TileCellChange
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TileCellChange"/> class
            /// </summary>
            /// <param name="layerIndex">The layer index</param>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="previous">The previous</param>
            /// <param name="next">The next</param>
            public TileCellChange(int layerIndex, int x, int y, TileCell previous, TileCell next)
            {
                LayerIndex = layerIndex;
                X = x;
                Y = y;
                Previous = previous;
                Next = next;
            }

            /// <summary>
            /// Gets the value of the layer index
            /// </summary>
            public int LayerIndex { get; }
            /// <summary>
            /// Gets the value of the x
            /// </summary>
            public int X { get; }
            /// <summary>
            /// Gets the value of the y
            /// </summary>
            public int Y { get; }
            /// <summary>
            /// Gets the value of the previous
            /// </summary>
            public TileCell Previous { get; }
            /// <summary>
            /// Gets the value of the next
            /// </summary>
            public TileCell Next { get; }
        }
    }

    /// <summary>Optional bridge that materializes solid tiles as static scene collider objects per chunk.</summary>
    public sealed class TileCollisionAdapter
    {
        /// <summary>
        /// The list
        /// </summary>
        private readonly Dictionary<(int LayerIndex, int ChunkX, int ChunkY), List<int>> _objectsByChunk =
            new Dictionary<(int LayerIndex, int ChunkX, int ChunkY), List<int>>();

        /// <summary>Gets the number of tracked collision scene objects.</summary>
        public int ColliderCount
        {
            get
            {
                int count = 0;
                foreach (List<int> list in _objectsByChunk.Values)
                {
                    count += list.Count;
                }

                return count;
            }
        }

        /// <summary>Synchronizes every loaded chunk of a layer.</summary>
        public int SyncLayer(SceneDocument scene, TileMap map, int layerIndex)
        {
            if (scene == null || map == null)
            {
                return 0;
            }

            TileLayer layer = map.GetLayer(layerIndex);
            if (layer == null)
            {
                return 0;
            }

            List<TileChunk> chunks = new List<TileChunk>(layer.LoadedChunks);
            int total = 0;
            for (int i = 0; i < chunks.Count; i++)
            {
                total += SyncChunk(scene, map, layerIndex, chunks[i].X, chunks[i].Y);
            }

            return total;
        }

        /// <summary>Rebuilds merged static colliders for one chunk, updating scene objects before the next step.</summary>
        public int SyncChunk(SceneDocument scene, TileMap map, int layerIndex, int chunkX, int chunkY)
        {
            if (scene == null || map == null || map.TileSet == null)
            {
                return 0;
            }

            TileLayer layer = map.GetLayer(layerIndex);
            if (layer == null)
            {
                return 0;
            }

            (int, int, int) key = (layerIndex, chunkX, chunkY);
            if (_objectsByChunk.TryGetValue(key, out List<int> oldIds))
            {
                for (int i = 0; i < oldIds.Count; i++)
                {
                    SceneObject old = scene.FindObject(oldIds[i]);
                    if (old != null)
                    {
                        scene.Objects.Remove(old);
                    }
                }

                _objectsByChunk.Remove(key);
            }

            List<int> createdIds = new List<int>();
            int size = map.EffectiveChunkSize;
            int startX = chunkX * size;
            int startY = chunkY * size;
            if (map.Orientation == TileMapOrientation.Orthogonal)
            {
                int tileWidth = EngineMath.Max(1, map.TileSet.TileWidth);
                int tileHeight = EngineMath.Max(1, map.TileSet.TileHeight);
                for (int ly = 0; ly < size; ly++)
                {
                    int runStart = int.MinValue;
                    int runLength = 0;
                    int runTileId = 0;
                    for (int lx = 0; lx <= size; lx++)
                    {
                        int tileId = 0;
                        if (lx < size)
                        {
                            TileCell cell = map.GetTile(layerIndex, startX + lx, startY + ly);
                            TileDefinition definition = cell.IsEmpty ? null : map.TileSet.GetDefinition(cell.TileId);
                            if (definition != null && (definition.Solid || definition.OneWay))
                            {
                                tileId = cell.TileId;
                            }
                        }

                        if (tileId > 0 && runLength > 0 && tileId == runTileId)
                        {
                            runLength++;
                            continue;
                        }

                        if (runLength > 0)
                        {
                            CreateCollider(scene, map, layerIndex, startX + runStart + runLength * 0.5f,
                                startY + ly + 0.5f, runLength * tileWidth, tileHeight, runTileId, createdIds);
                            runLength = 0;
                            runStart = int.MinValue;
                        }

                        if (tileId > 0)
                        {
                            runTileId = tileId;
                            runStart = lx;
                            runLength = 1;
                        }
                    }
                }
            }
            else
            {
                for (int ly = 0; ly < size; ly++)
                {
                    for (int lx = 0; lx < size; lx++)
                    {
                        int x = startX + lx;
                        int y = startY + ly;
                        TileCell cell = map.GetTile(layerIndex, x, y);
                        TileDefinition definition = cell.IsEmpty ? null : map.TileSet.GetDefinition(cell.TileId);
                        if (definition == null || (!definition.Solid && !definition.OneWay))
                        {
                            continue;
                        }

                        Vector2F center = map.CellToWorldCenter(x, y);
                        CreateColliderCentered(scene, map, layerIndex, center,
                            EngineMath.Max(1, map.TileSet.TileWidth), EngineMath.Max(1, map.TileSet.TileHeight), cell.TileId,
                            createdIds);
                    }
                }
            }

            if (createdIds.Count > 0)
            {
                _objectsByChunk[key] = createdIds;
            }

            return createdIds.Count;
        }

        /// <summary>Removes all colliders owned by this adapter from a scene.</summary>
        public void Clear(SceneDocument scene)
        {
            if (scene == null)
            {
                return;
            }

            {
                foreach (List<int> ids in _objectsByChunk.Values)
                {
                    for (int i = 0; i < ids.Count; i++)
                    {
                        SceneObject obj = scene.FindObject(ids[i]);
                        if (obj != null)
                        {
                            scene.Objects.Remove(obj);
                        }
                    }
                }
            }

            _objectsByChunk.Clear();
        }

        /// <summary>Returns whether the tile at a world point is solid (optionally including one-way tiles).</summary>
        public static bool IsSolidAtWorld(TileMap map, int layerIndex, Vector2F world, bool includeOneWay = true)
        {
            if (map == null || map.TileSet == null)
            {
                return false;
            }

            map.WorldToCell(world, out int x, out int y);
            TileCell cell = map.GetTile(layerIndex, x, y);
            if (cell.IsEmpty)
            {
                return false;
            }

            TileDefinition definition = map.TileSet.GetDefinition(cell.TileId);
            return definition != null && (definition.Solid || (includeOneWay && definition.OneWay));
        }

        /// <summary>
        /// Creates the collider using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="map">The map</param>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="cellCenterX">The cell center</param>
        /// <param name="cellCenterY">The cell center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tileId">The tile id</param>
        /// <param name="createdIds">The created ids</param>
        private static void CreateCollider(SceneDocument scene, TileMap map, int layerIndex, float cellCenterX,
            float cellCenterY, float width, float height, int tileId, List<int> createdIds)
        {
            float tileWidth = EngineMath.Max(1, map.TileSet.TileWidth);
            float tileHeight = EngineMath.Max(1, map.TileSet.TileHeight);
            Vector2F center = new Vector2F(
                map.Origin.X + cellCenterX * tileWidth,
                map.Origin.Y + cellCenterY * tileHeight);
            CreateColliderCentered(scene, map, layerIndex, center, width, height, tileId, createdIds);
        }

        /// <summary>
        /// Creates the collider centered using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="map">The map</param>
        /// <param name="layerIndex">The layer index</param>
        /// <param name="center">The center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tileId">The tile id</param>
        /// <param name="createdIds">The created ids</param>
        private static void CreateColliderCentered(SceneDocument scene, TileMap map, int layerIndex, Vector2F center,
            float width, float height, int tileId, List<int> createdIds)
        {
            TileDefinition definition = map.TileSet.GetDefinition(tileId);
            SceneObject collider = new SceneObject
            {
                Id = scene.NextId++,
                Name = "TileCollider " + (definition != null ? definition.Name : tileId.ToString(CultureInfo.InvariantCulture)),
                Shape = SceneShapeKind.Rectangle,
                Position = center,
                Size = new Vector2F(width, height),
                Color = new Vector4F(0f, 0f, 0f, 0f),
                Static = true,
                PhysicsEnabled = true,
                Locked = true,
                Tag = definition != null && definition.OneWay ? "TileOneWay" : "TileCollision",
                Layer = layerIndex,
                Friction = definition != null ? definition.Friction : 0.5f,
                Restitution = definition != null ? definition.Restitution : 0.1f
            };
            scene.Objects.Add(collider);
            createdIds.Add(collider.Id);
        }

    }
}
