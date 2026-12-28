//  --------------------------------------------------------------------------
//  File:ViewSync.cs
//  Alis Sample RTS - creates, updates and removes the animated ECS sprite views
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Keeps the render scene in sync with the simulation: one pooled animated sprite view per
    ///     unit, building, resource node, corpse and water shoreline cell, plus short lived
    ///     projectiles, impact/tool effects, status overlays and death animations. Must be called
    ///     outside the scene update cycle (from OnBeforeDraw) so structural changes are applied
    ///     immediately and visible in the same frame.
    /// </summary>
    public sealed class ViewSync
    {
        /// <summary>World sprites are drawn at their native pixel size: 32 px of art equals one tile.</summary>
        public const float SpriteScale = 1.0f;

        /// <summary>
        /// The max transient effects
        /// </summary>
        private const int MaxTransientEffects = 72;

        /// <summary>Number of off-screen terrain chunk textures kept cached for fast panning.</summary>
        public const int DefaultMaxInactiveTerrainTextures = 48;

        /// <summary>
        /// The terrain chunk margin
        /// </summary>
        private const int TerrainChunkMargin = 1;
        /// <summary>
        /// The entity view margin tiles
        /// </summary>
        private const float EntityViewMarginTiles = 2.5f;

        /// <summary>
        /// The context
        /// </summary>
        private readonly Context _context;
        /// <summary>
        /// The scene
        /// </summary>
        private readonly Scene _scene;
        /// <summary>
        /// The database
        /// </summary>
        private readonly GameDatabase _database;

        /// <summary>
        /// The animated view
        /// </summary>
        private readonly Dictionary<int, AnimatedView> _unitViews = new Dictionary<int, AnimatedView>();
        /// <summary>
        /// The animated view
        /// </summary>
        private readonly Dictionary<int, AnimatedView> _buildingViews = new Dictionary<int, AnimatedView>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, string> _buildingSpriteName = new Dictionary<int, string>();
        /// <summary>
        /// The animated view
        /// </summary>
        private readonly Dictionary<int, AnimatedView> _nodeViews = new Dictionary<int, AnimatedView>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _corpseViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The projectile view
        /// </summary>
        private readonly List<ProjectileView> _projectiles = new List<ProjectileView>();
        /// <summary>
        /// The transient view
        /// </summary>
        private readonly List<TransientView> _transientViews = new List<TransientView>();
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, AttachedEffect> _attachedEffects = new Dictionary<string, AttachedEffect>(StringComparer.Ordinal);
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _staleAttachmentKeys = new List<string>();
        /// <summary>
        /// The rubble entry
        /// </summary>
        private readonly List<RubbleEntry> _rubbleEntries = new List<RubbleEntry>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _rubbleViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _terrainViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The water overlay view
        /// </summary>
        private readonly Dictionary<int, WaterOverlayView> _waterViews = new Dictionary<int, WaterOverlayView>();
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly HashSet<string> _activeTerrainTextures = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _inactiveTerrainTextures = new List<string>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _staleTerrainKeys = new List<int>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _staleWaterKeys = new List<int>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _staleIds = new List<int>();
        /// <summary>
        /// The particle effects
        /// </summary>
        private readonly ParticleEffects _particles = new ParticleEffects();
        /// <summary>
        /// The particle density
        /// </summary>
        private float _particleDensity = 1f;
        /// <summary>
        /// The particle size
        /// </summary>
        private float _particleSize = 1f;
        /// <summary>
        /// The particle lifetime
        /// </summary>
        private float _particleLifetime = 1f;
        /// <summary>
        /// The particle speed
        /// </summary>
        private float _particleSpeed = 1f;
        /// <summary>
        /// The particle opacity
        /// </summary>
        private float _particleOpacity = 1f;
        /// <summary>
        /// The default particle budget
        /// </summary>
        private int _particleBudget = ParticleEffects.DefaultParticleBudget;
        /// <summary>
        /// The particle wind
        /// </summary>
        private float _particleWind = 1f;

        /// <summary>
        /// The world
        /// </summary>
        private SimWorld _world;
        /// <summary>
        /// The map height
        /// </summary>
        private float _mapHeight;
        /// <summary>
        /// The attachment serial
        /// </summary>
        private int _attachmentSerial;

        /// <summary>
        /// The has view bounds
        /// </summary>
        private bool _hasViewBounds;
        /// <summary>
        /// The view min
        /// </summary>
        private float _viewMinX;
        /// <summary>
        /// The view min
        /// </summary>
        private float _viewMinY;
        /// <summary>
        /// The view max
        /// </summary>
        private float _viewMaxX;
        /// <summary>
        /// The view max
        /// </summary>
        private float _viewMaxY;

        /// <summary>
        /// The has terrain layout
        /// </summary>
        private bool _hasTerrainLayout;
        /// <summary>
        /// The empty
        /// </summary>
        private string _terrainMapId = string.Empty;
        /// <summary>
        /// The terrain chunk size
        /// </summary>
        private int _terrainChunkSize = 8;
        /// <summary>
        /// The terrain columns
        /// </summary>
        private int _terrainColumns;
        /// <summary>
        /// The terrain rows
        /// </summary>
        private int _terrainRows;
        /// <summary>
        /// The terrain map width
        /// </summary>
        private int _terrainMapWidth;
        /// <summary>
        /// The terrain map height
        /// </summary>
        private int _terrainMapHeight;
        /// <summary>
        /// The terrain activations
        /// </summary>
        private int _terrainActivations;
        /// <summary>
        /// The terrain deactivations
        /// </summary>
        private int _terrainDeactivations;
        /// <summary>
        /// The terrain texture evictions
        /// </summary>
        private int _terrainTextureEvictions;
        /// <summary>
        /// The water built all
        /// </summary>
        private bool _waterBuiltAll;

        /// <summary>Maximum number of retired terrain chunk textures kept before GPU eviction.</summary>
        public int MaxInactiveTerrainTextures { get; set; } = DefaultMaxInactiveTerrainTextures;

        /// <summary>Creates the sync helper for a scene.</summary>
        /// <param name="context">Game context (sprite components need it).</param>
        /// <param name="scene">Scene where view entities are created.</param>
        /// <param name="database">Database used to read unit sprite names.</param>
        public ViewSync(Context context, Scene scene, GameDatabase database)
        {
            _context = context;
            _scene = scene;
            _database = database;
        }

        /// <summary>Number of active unit views (for debug overlays and tests).</summary>
        public int UnitViewCount => _unitViews.Count;

        /// <summary>Number of active building views.</summary>
        public int BuildingViewCount => _buildingViews.Count;

        /// <summary>Number of active transient world effects.</summary>
        public int TransientEffectCount => _transientViews.Count;

        /// <summary>Number of currently live world particles.</summary>
        public int ParticleCount => _particles.ActiveCount;

        /// <summary>Particle helper used for bursts, trails and ambient emitters.</summary>
        public ParticleEffects Particles => _particles;

        /// <summary>Master switch for procedural particles and weather-born effects.</summary>
        public bool ParticlesEnabled { get; set; } = true;

        /// <summary>True to emit footsteps, ship wakes and gathering dust.</summary>
        public bool FootprintsEnabled { get; set; } = true;

        /// <summary>Particle emission density multiplier in [0.25, 2].</summary>
        public float ParticleDensity
        {
            get => _particleDensity;
            set
            {
                _particleDensity = Math.Clamp(value, GraphicsOptions.ParticleDensityMin, GraphicsOptions.ParticleDensityMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Particle diameter multiplier in [0.5, 2].</summary>
        public float ParticleSize
        {
            get => _particleSize;
            set
            {
                _particleSize = Math.Clamp(value, GraphicsOptions.ParticleSizeMin, GraphicsOptions.ParticleSizeMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Particle lifetime multiplier in [0.5, 2].</summary>
        public float ParticleLifetime
        {
            get => _particleLifetime;
            set
            {
                _particleLifetime = Math.Clamp(value, GraphicsOptions.ParticleLifetimeMin, GraphicsOptions.ParticleLifetimeMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Particle initial speed multiplier in [0.5, 2].</summary>
        public float ParticleSpeed
        {
            get => _particleSpeed;
            set
            {
                _particleSpeed = Math.Clamp(value, GraphicsOptions.ParticleSpeedMin, GraphicsOptions.ParticleSpeedMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Particle opacity multiplier in [0.2, 1.5].</summary>
        public float ParticleOpacity
        {
            get => _particleOpacity;
            set
            {
                _particleOpacity = Math.Clamp(value, GraphicsOptions.ParticleOpacityMin, GraphicsOptions.ParticleOpacityMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Maximum live particles in [200, 5000].</summary>
        public int ParticleBudget
        {
            get => _particleBudget;
            set
            {
                _particleBudget = Math.Clamp(value, GraphicsOptions.ParticleBudgetMin, GraphicsOptions.ParticleBudgetMax);
                ApplyParticleStyle();
            }
        }

        /// <summary>Wind influence multiplier in [0, 2] applied to particle acceleration.</summary>
        public float ParticleWind
        {
            get => _particleWind;
            set => _particleWind = Math.Clamp(value, GraphicsOptions.ParticleWindMin, GraphicsOptions.ParticleWindMax);
        }

        /// <summary>Ground shadow opacity multiplier in [0.2, 2].</summary>
        public float ShadowOpacity { get; set; } = 1f;

        /// <summary>Ground shadow softness multiplier in [0.25, 2].</summary>
        public float ShadowSoftness { get; set; } = 1f;

        /// <summary>Ground shadow size multiplier in [0.5, 2].</summary>
        public float ShadowSize { get; set; } = 1f;

        /// <summary>Horizontal sun/shadow offset in [-1, 1] as a fraction of shadow width.</summary>
        public float ShadowOffsetX { get; set; }

        /// <summary>Vertical sun/shadow offset in [-1, 1] as a fraction of shadow height.</summary>
        public float ShadowOffsetY { get; set; }

        /// <summary>Shadow quality: "low" disables ground shadows, "medium" softens them, "high" is full.</summary>
        public string ShadowsQuality { get; set; } = "high";

        /// <summary>True to render animated water reflection overlays.</summary>
        public bool WaterReflections { get; set; } = true;

        /// <summary>True to animate shoreline refraction sway on water overlays.</summary>
        public bool WaterRefraction { get; set; } = true;

        /// <summary>Number of animated shoreline water overlays currently active for the view.</summary>
        public int WaterViewCount => _waterViews.Count;

        /// <summary>Number of terrain chunk sprites currently instantiated near the camera.</summary>
        public int ActiveTerrainChunkCount => _terrainViews.Count;

        /// <summary>Total number of logical 8x8 terrain chunks of the bound map.</summary>
        public int TotalTerrainChunkCount => _hasTerrainLayout ? _terrainColumns * _terrainRows : 0;

        /// <summary>Cumulative terrain chunk views created while streaming the current map.</summary>
        public int TerrainChunkActivations => _terrainActivations;

        /// <summary>Cumulative terrain chunk views released while streaming the current map.</summary>
        public int TerrainChunkDeactivations => _terrainDeactivations;

        /// <summary>Number of off-screen terrain chunk textures released from the bounded GPU cache.</summary>
        public int TerrainTextureEvictions => _terrainTextureEvictions;

        /// <summary>Number of recently retired terrain textures still kept warm for fast panning.</summary>
        public int InactiveTerrainTextureCount => _inactiveTerrainTextures.Count;

        /// <summary>Number of active resource-node/animal views (near the camera).</summary>
        public int NodeViewCount => _nodeViews.Count;

        /// <summary>True when viewport-based graphics streaming is active.</summary>
        public bool ViewStreamingEnabled => _hasViewBounds;

        /// <summary>Number of ground shadows queued during the last sync.</summary>
        public int LastShadowCount { get; private set; }

        /// <summary>True when the first shore water overlay is currently rendered (diagnostics/tests).</summary>
        public bool FirstWaterOverlayVisible
        {
            get
            {
                foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews)
                {
                    ref Transform transform = ref pair.Value.View.Transform;
                    return transform.Scale.X > 0.01f && transform.Scale.Y > 0.01f;
                }

                return false;
            }
        }

        /// <summary>Rotation in degrees applied to the first water overlay by refraction sway.</summary>
        public float FirstWaterOverlayRotation
        {
            get
            {
                foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews)
                {
                    return pair.Value.View.Transform.Rotation;
                }

                return 0f;
            }
        }

        /// <summary>
        ///     Sets the visible simulation-space rectangle. Terrain, shoreline overlays, nodes,
        ///     units, buildings and transient sprites outside this rectangle (plus a margin) are
        ///     deactivated at the graphics layer; the simulation remains fully active.
        /// </summary>
        /// <param name="minX">Left edge in simulation tiles.</param>
        /// <param name="minY">Top edge in simulation tiles.</param>
        /// <param name="maxX">Right edge in simulation tiles.</param>
        /// <param name="maxY">Bottom edge in simulation tiles.</param>
        public void SetViewBounds(float minX, float minY, float maxX, float maxY)
        {
            if (maxX < minX)
            {
                (minX, maxX) = (maxX, minX);
            }

            if (maxY < minY)
            {
                (minY, maxY) = (maxY, minY);
            }

            _viewMinX = minX;
            _viewMinY = minY;
            _viewMaxX = maxX;
            _viewMaxY = maxY;
            _hasViewBounds = true;
        }

        /// <summary>Copies the visible rectangle of the RTS camera into the streaming viewport.</summary>
        /// <param name="camera">Camera rig controlling the battlefield.</param>
        public void SetCameraView(CameraRig camera)
        {
            if (camera == null)
            {
                ClearViewBounds();
                return;
            }

            float halfW = camera.VisibleWidth * 0.5f;
            float halfH = camera.VisibleHeight * 0.5f;
            SetViewBounds(camera.CenterX - halfW, camera.CenterY - halfH, camera.CenterX + halfW, camera.CenterY + halfH);
        }

        /// <summary>Disables viewport culling and keeps every view active (tests/headless tooling).</summary>
        public void ClearViewBounds()
        {
            _hasViewBounds = false;
            _waterBuiltAll = false;
        }

        /// <summary>
        /// Ises the point in view using the specified sim x
        /// </summary>
        /// <param name="simX">The sim</param>
        /// <param name="simY">The sim</param>
        /// <param name="margin">The margin</param>
        /// <returns>The bool</returns>
        private bool IsPointInView(float simX, float simY, float margin)
        {
            if (!_hasViewBounds)
            {
                return true;
            }

            return simX >= _viewMinX - margin && simX <= _viewMaxX + margin &&
                   simY >= _viewMinY - margin && simY <= _viewMaxY + margin;
        }

        /// <summary>
        /// Ises the segment in view using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="margin">The margin</param>
        /// <returns>The bool</returns>
        private bool IsSegmentInView(Vector2 from, Vector2 to, float margin)
        {
            if (!_hasViewBounds)
            {
                return true;
            }

            float minX = MathF.Min(from.X, to.X) - margin;
            float maxX = MathF.Max(from.X, to.X) + margin;
            float minY = MathF.Min(from.Y, to.Y) - margin;
            float maxY = MathF.Max(from.Y, to.Y) + margin;
            return maxX >= _viewMinX && minX <= _viewMaxX && maxY >= _viewMinY && minY <= _viewMaxY;
        }

        /// <summary>Binds a new simulation world, deleting every view of the previous one.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="mapHeight">Map height in tiles for the simulation to engine Y conversion.</param>
        public void Bind(SimWorld world, float mapHeight)
        {
            ClearAll();
            _world = world;
            _mapHeight = mapHeight;
            _particles.Bind(mapHeight);
            SetupTerrainLayout();
            SyncTerrain();
            SyncWater(0f);
        }

        /// <summary>Reads the map chunk layout without creating graphics for the whole map.</summary>
        private void SetupTerrainLayout()
        {
            _hasTerrainLayout = false;
            _terrainMapId = string.Empty;
            _terrainColumns = 0;
            _terrainRows = 0;
            _terrainActivations = 0;
            _terrainDeactivations = 0;
            _terrainTextureEvictions = 0;
            _waterBuiltAll = false;
            if (_world?.MissionDef?.Map == null)
            {
                return;
            }

            MapDef map = _world.MissionDef.Map;
            _terrainMapId = string.IsNullOrWhiteSpace(map.MapId) ? "mountain_pass" : map.MapId;
            _terrainChunkSize = Math.Max(1, map.ChunkSize);
            _terrainMapWidth = Math.Max(0, map.Width);
            _terrainMapHeight = Math.Max(0, map.Height);
            _terrainColumns = (_terrainMapWidth + _terrainChunkSize - 1) / _terrainChunkSize;
            _terrainRows = (_terrainMapHeight + _terrainChunkSize - 1) / _terrainChunkSize;
            _hasTerrainLayout = _terrainColumns > 0 && _terrainRows > 0;
        }

        /// <summary>
        /// Terrains the chunk resource name using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The string</returns>
        private string TerrainChunkResourceName(int key)
        {
            int row = key / _terrainColumns;
            int col = key % _terrainColumns;
            return $"chunk_{_terrainMapId}_r{row}_c{col}.bmp";
        }

        /// <summary>Streams terrain chunks around the visible rectangle with one chunk of prefetch.</summary>
        private void SyncTerrain()
        {
            if (!_hasTerrainLayout)
            {
                return;
            }

            int minCol = 0;
            int maxCol = _terrainColumns - 1;
            int minRow = 0;
            int maxRow = _terrainRows - 1;
            if (_hasViewBounds)
            {
                float chunk = _terrainChunkSize;
                minCol = Math.Clamp((int) MathF.Floor(_viewMinX / chunk) - TerrainChunkMargin, 0, _terrainColumns - 1);
                maxCol = Math.Clamp((int) MathF.Floor((_viewMaxX - 0.001f) / chunk) + TerrainChunkMargin, 0, _terrainColumns - 1);
                minRow = Math.Clamp((int) MathF.Floor(_viewMinY / chunk) - TerrainChunkMargin, 0, _terrainRows - 1);
                maxRow = Math.Clamp((int) MathF.Floor((_viewMaxY - 0.001f) / chunk) + TerrainChunkMargin, 0, _terrainRows - 1);
            }

            _staleTerrainKeys.Clear();
            foreach (int key in _terrainViews.Keys)
            {
                int row = key / _terrainColumns;
                int col = key % _terrainColumns;
                if (col < minCol || col > maxCol || row < minRow || row > maxRow)
                {
                    _staleTerrainKeys.Add(key);
                }
            }

            for (int i = 0; i < _staleTerrainKeys.Count; i++)
            {
                int key = _staleTerrainKeys[i];
                if (!_terrainViews.TryGetValue(key, out GameObject view))
                {
                    continue;
                }

                _terrainViews.Remove(key);
                DeleteView(view);
                string resourceName = TerrainChunkResourceName(key);
                _activeTerrainTextures.Remove(resourceName);
                _inactiveTerrainTextures.Add(resourceName);
                _terrainDeactivations++;
            }

            while (_inactiveTerrainTextures.Count > Math.Max(0, MaxInactiveTerrainTextures))
            {
                string oldest = _inactiveTerrainTextures[0];
                _inactiveTerrainTextures.RemoveAt(0);
                if (_activeTerrainTextures.Contains(oldest))
                {
                    continue;
                }

                TextureUploader.ReleaseSpriteTexture(oldest);
                _terrainTextureEvictions++;
            }

            for (int cr = minRow; cr <= maxRow; cr++)
            {
                for (int cc = minCol; cc <= maxCol; cc++)
                {
                    int key = cr * _terrainColumns + cc;
                    if (_terrainViews.ContainsKey(key))
                    {
                        continue;
                    }

                    float centerX = cc * _terrainChunkSize + _terrainChunkSize * 0.5f;
                    float centerY = cr * _terrainChunkSize + _terrainChunkSize * 0.5f;
                    string resourceName = TerrainChunkResourceName(key);
                    GameObject view = _scene.Create<Transform, Sprite>(
                        new Transform(new Vector2F(centerX, _mapHeight - centerY), 0f, new Vector2F(SpriteScale, SpriteScale)),
                        new Sprite(_context, resourceName, -100000 + key));
                    _terrainViews[key] = view;
                    _activeTerrainTextures.Add(resourceName);
                    _inactiveTerrainTextures.Remove(resourceName);
                    _terrainActivations++;
                }
            }
        }

        /// <summary>Deletes every view entity and clears all tracking collections.</summary>
        public void ClearAll()
        {
            foreach (AnimatedView view in _unitViews.Values) DeleteUnitView(view);
            foreach (AnimatedView view in _buildingViews.Values) DeleteView(view.GameObject);
            foreach (AnimatedView view in _nodeViews.Values) DeleteView(view.GameObject);
            foreach (GameObject go in _corpseViews.Values) DeleteView(go);
            foreach (ProjectileView projectile in _projectiles) DeleteView(projectile.View.GameObject);
            foreach (TransientView transient in _transientViews) DeleteView(transient.View.GameObject);
            foreach (AttachedEffect attached in _attachedEffects.Values) DeleteView(attached.View.GameObject);
            foreach (GameObject go in _rubbleViews.Values) DeleteView(go);
            foreach (KeyValuePair<int, GameObject> pair in _terrainViews)
            {
                DeleteView(pair.Value);
                string resourceName = TerrainChunkResourceName(pair.Key);
                _activeTerrainTextures.Remove(resourceName);
                TextureUploader.ReleaseSpriteTexture(resourceName);
            }

            foreach (string resourceName in _inactiveTerrainTextures)
            {
                _activeTerrainTextures.Remove(resourceName);
                TextureUploader.ReleaseSpriteTexture(resourceName);
            }

            foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews) DeleteView(pair.Value.View.GameObject);
            _unitViews.Clear();
            _buildingViews.Clear();
            _buildingSpriteName.Clear();
            _nodeViews.Clear();
            _corpseViews.Clear();
            _projectiles.Clear();
            _transientViews.Clear();
            _attachedEffects.Clear();
            _staleAttachmentKeys.Clear();
            _rubbleEntries.Clear();
            _rubbleViews.Clear();
            _terrainViews.Clear();
            _activeTerrainTextures.Clear();
            _inactiveTerrainTextures.Clear();
            _waterViews.Clear();
            _staleIds.Clear();
            _staleTerrainKeys.Clear();
            _staleWaterKeys.Clear();
            _hasTerrainLayout = false;
            _terrainColumns = 0;
            _terrainRows = 0;
            _waterBuiltAll = false;
            _particles.Clear();
            _context.WorldEffects.Clear();
        }

        /// <summary>Registers a ranged attack so an animated arrow flies between the two points.</summary>
        /// <param name="from">Origin in simulation coordinates.</param>
        /// <param name="to">Target in simulation coordinates.</param>
        public void AddProjectile(Vector2 from, Vector2 to)
        {
            AddProjectile(from, to, false);
        }

        /// <summary>Registers a thrown fire torch flying from attacker to structure.</summary>
        /// <param name="from">Origin in simulation coordinates.</param>
        /// <param name="to">Target in simulation coordinates.</param>
        public void AddTorchProjectile(Vector2 from, Vector2 to)
        {
            AddProjectile(from, to, true);
        }

        /// <summary>Registers a flying projectile, either an arrow or a fire torch.</summary>
        /// <param name="from">Origin in simulation coordinates.</param>
        /// <param name="to">Target in simulation coordinates.</param>
        /// <param name="torch">True for a fire torch, false for an arrow.</param>
        private void AddProjectile(Vector2 from, Vector2 to, bool torch)
        {
            if (_projectiles.Count > 150 || Vector2.DistanceSquared(from, to) < 0.25f ||
                !IsSegmentInView(from, to, 1.5f))
            {
                return;
            }

            float distance = Vector2.Distance(from, to);
            float duration = torch
                ? Math.Clamp(distance * 0.04f, 0.1f, 0.5f)
                : Math.Clamp(distance * 0.035f, 0.08f, 0.45f);
            SpriteAnimationClip clip = torch ? AnimationLibrary.TorchProjectile() : AnimationLibrary.Projectile();
            float scale = torch ? SpriteScale * 0.85f : SpriteScale;
            AnimatedView view = AnimatedView.Create(_scene, _context, clip.Resource, clip.Name, clip,
                new Vector2F(from.X, _mapHeight - from.Y + 0.3f), scale, scale, 60000);
            _projectiles.Add(new ProjectileView { View = view, From = from, To = to, Duration = duration, Torch = torch });
        }

        /// <summary>Adds a permanent rubble sprite where a building was destroyed.</summary>
        /// <param name="center">Building centre in simulation coordinates.</param>
        /// <param name="width">Footprint width in tiles.</param>
        /// <param name="height">Footprint height in tiles.</param>
        public void AddRubble(Vector2 center, int width, int height)
        {
            _rubbleEntries.Add(new RubbleEntry { Center = center, Width = width, Height = height });
            SyncRubbleViews();
        }

        /// <summary>Streams static rubble sprites for destroyed buildings around the visible rectangle.</summary>
        private void SyncRubbleViews()
        {
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _rubbleViews)
            {
                if (pair.Key < 0 || pair.Key >= _rubbleEntries.Count || !IsRubbleInView(_rubbleEntries[pair.Key]))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                DeleteView(_rubbleViews[id]);
                _rubbleViews.Remove(id);
            }

            for (int i = 0; i < _rubbleEntries.Count; i++)
            {
                if (_rubbleViews.ContainsKey(i) || !IsRubbleInView(_rubbleEntries[i]))
                {
                    continue;
                }

                RubbleEntry entry = _rubbleEntries[i];
                GameObject view = _scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(entry.Center.X, _mapHeight - entry.Center.Y), 0f,
                        new Vector2F(SpriteScale * entry.Width * 0.9f, SpriteScale * entry.Height * 0.9f)),
                    new Sprite(_context, "p_rubble.bmp", (int) (entry.Center.Y * 100f) - 4));
                _rubbleViews[i] = view;
            }
        }

        /// <summary>
        /// Ises the rubble in view using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <returns>The bool</returns>
        private bool IsRubbleInView(RubbleEntry entry)
        {
            return IsPointInView(entry.Center.X, entry.Center.Y, MathF.Max(entry.Width, entry.Height) * 0.5f + 1.5f);
        }

        /// <summary>Spawns a short-lived world effect from the <c>fx_world.bmp</c> atlas.</summary>
        /// <param name="effectName">Effect row name (slash, thrust, chop, smoke, fire, heal...).</param>
        /// <param name="position">Centre in simulation coordinates.</param>
        /// <param name="scale">Uniform sprite scale.</param>
        /// <param name="rotation">Rotation in engine degrees.</param>
        /// <param name="durationOverride">Optional lifetime in seconds; zero uses the clip duration.</param>
        /// <param name="flipX">True to mirror horizontally.</param>
        public void AddEffect(string effectName, Vector2 position, float scale = 1f, float rotation = 0f,
            float durationOverride = 0f, bool flipX = false)
        {
            if (_world == null || _transientViews.Count >= MaxTransientEffects ||
                !IsPointInView(position.X, position.Y, 2f))
            {
                return;
            }

            SpriteAnimationClip clip = AnimationLibrary.Effect(effectName);
            float signedScale = flipX ? -scale : scale;
            AnimatedView view = AnimatedView.Create(_scene, _context, clip.Resource, clip.Name, clip,
                new Vector2F(position.X, _mapHeight - position.Y), signedScale, scale, (int) (position.Y * 100f) + 12);
            if (MathF.Abs(rotation) > 0.001f)
            {
                view.Transform.Rotation = rotation;
            }

            _transientViews.Add(new TransientView
            {
                View = view,
                Duration = durationOverride > 0f ? durationOverride : clip.Duration,
                Life = durationOverride > 0f ? durationOverride : clip.Duration
            });
        }

        /// <summary>Emits dust particles around a construction site or spawning point.</summary>
        /// <param name="simPosition">Centre in simulation coordinates.</param>
        /// <param name="count">Number of dust puffs.</param>
        public void AddDustParticles(Vector2 simPosition, int count = 4)
        {
            if (!IsPointInView(simPosition.X, simPosition.Y, 2f))
            {
                return;
            }

            _particles.EmitDust(simPosition, count);
        }

        /// <summary>Emits weapon impact particles at a melee or siege hit.</summary>
        /// <param name="simPosition">Impact position in simulation coordinates.</param>
        /// <param name="damageType">Damage type (slash, pierce, blunt or fire).</param>
        /// <param name="targetBuilding">True when the hit target is a building.</param>
        /// <param name="heavy">True for heavy impacts (siege, elephants or rams).</param>
        public void AddAttackParticles(Vector2 simPosition, string damageType, bool targetBuilding, bool heavy = false)
        {
            if (!IsPointInView(simPosition.X, simPosition.Y, 2f))
            {
                return;
            }

            _particles.EmitMeleeImpact(simPosition, damageType ?? string.Empty, targetBuilding, heavy);
        }

        /// <summary>Emits a large dust, debris, spark or fire burst for an area effect.</summary>
        /// <param name="simPosition">Centre in simulation coordinates.</param>
        /// <param name="radius">Area radius in tiles.</param>
        /// <param name="fire">True for fire/orb effects, false for stone and dust.</param>
        public void AddAreaParticles(Vector2 simPosition, float radius, bool fire = false)
        {
            if (!IsPointInView(simPosition.X, simPosition.Y, radius + 1f))
            {
                return;
            }

            _particles.EmitAreaImpact(simPosition, radius, fire);
        }

        /// <summary>Adds dust, impact and smoke bursts where a building collapsed.</summary>
        /// <param name="center">Building centre in simulation coordinates.</param>
        /// <param name="width">Footprint width in tiles.</param>
        /// <param name="height">Footprint height in tiles.</param>
        public void AddBuildingCollapse(Vector2 center, int width, int height)
        {
            if (!IsPointInView(center.X, center.Y, MathF.Max(width, height) + 1f))
            {
                return;
            }

            float size = MathF.Max(1f, MathF.Min(width, height) * 0.5f);
            Vector2 basePos = center + new Vector2(0f, height * 0.15f);
            AddEffect("dust", basePos + new Vector2(-0.3f, 0f), size * 1.5f, 0f, 0.7f);
            AddEffect("dust", basePos + new Vector2(0.35f, 0.1f), size * 1.35f, 0f, 0.85f, true);
            AddEffect("impact", basePos, size, 0f, 0.4f);
            AddEffect("smoke", basePos + new Vector2(-0.2f, -0.25f), size, 0f, 1.5f);
            AddEffect("fire", basePos + new Vector2(0.2f, -0.1f), size * 0.8f, 0f, 1.2f);
            _particles.EmitBuildingCollapse(center, width, height);
        }

        /// <summary>Plays a cast/ability pose on a unit and a golden aura ring.</summary>
        /// <param name="unitId">Caster unit id.</param>
        public void NotifyCast(int unitId)
        {
            if (!_unitViews.TryGetValue(unitId, out AnimatedView view))
            {
                return;
            }

            view.CastTimer = 0.6f;
            Vector2F position = view.Transform.Position;
            Vector2 sim = new Vector2(position.X, _mapHeight - position.Y);
            AddEffect("aura", sim, 1.8f, 0f, 0.9f);
            AddEffect("orb", sim + new Vector2(0.2f, -0.3f), 1.1f, 0f, 0.7f);
            string abilityEffect = _world.UnitsById.TryGetValue(unitId, out Unit caster) && caster.Def != null
                ? caster.Def.AbilityEffect
                : string.Empty;
            _particles.EmitAbility(sim, abilityEffect);
        }

        /// <summary>Plays a short status burst at a unit position.</summary>
        /// <param name="position">Centre in simulation coordinates.</param>
        /// <param name="kind">Applied status kind.</param>
        public void AddStatusEffect(Vector2 position, StatusKind kind)
        {
            if (!IsPointInView(position.X, position.Y, 2f))
            {
                return;
            }

            _particles.EmitStatus(position, kind);
            switch (kind)
            {
                case StatusKind.Poison:
                    AddEffect("poison", position + new Vector2(0f, -0.35f), 1f, 0f, 0.8f);
                    break;
                case StatusKind.Burn:
                    AddEffect("burn", position, 1.1f, 0f, 0.8f);
                    break;
                case StatusKind.Blindness:
                    AddEffect("stun", position + new Vector2(0f, -0.5f), 1f, 0f, 0.8f);
                    break;
                case StatusKind.ArmorBreak:
                    AddEffect("armor_break", position, 1.1f, 0f, 0.7f);
                    break;
                case StatusKind.DamageBuff:
                    AddEffect("aura", position, 1.5f, 0f, 0.9f);
                    break;
                case StatusKind.Regen:
                case StatusKind.Slow:
                    AddEffect(kind == StatusKind.Regen ? "heal" : "dust", position, 1.2f, 0f, 0.8f);
                    break;
            }
        }

        /// <summary>Synchronizes every view with the current simulation state.</summary>
        /// <param name="dt">Real frame time in seconds, used for animations, projectiles and effects.</param>
        public void Sync(float dt)
        {
            if (_world == null)
            {
                return;
            }

            _context.WorldEffects.Clear();
            SyncTerrain();
            if (ParticlesEnabled)
            {
                _particles.SetWind(_world.WindX * _particleWind, _world.WindY * _particleWind);
                _particles.Update(dt);
            }
            else
            {
                _particles.Clear();
            }

            _attachmentSerial++;
            SyncUnits(dt);
            SyncBuildings(dt);
            SyncNodes(dt);
            SyncCorpses();
            SyncRubbleViews();
            SyncProjectiles(dt);
            SyncTransientViews(dt);
            SyncWater(dt);
            QueueWorldShadows();
            if (ParticlesEnabled)
            {
                _particles.Queue(_context.WorldEffects);
            }

            CleanupAttachments();
        }

        /// <summary>
        /// Ises the unit view eligible using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="humanId">The human id</param>
        /// <returns>The bool</returns>
        private bool IsUnitViewEligible(Unit unit, int humanId)
        {
            if (unit == null || unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
            {
                return false;
            }

            if (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId))
            {
                return false;
            }

            return IsPointInView(unit.Pos.X, unit.Pos.Y, EntityViewMarginTiles);
        }

        /// <summary>
        /// Ises the building view eligible using the specified building
        /// </summary>
        /// <param name="building">The building</param>
        /// <param name="humanId">The human id</param>
        /// <returns>The bool</returns>
        private bool IsBuildingViewEligible(Building building, int humanId)
        {
            if (building == null || building.IsDead)
            {
                return false;
            }

            if (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId))
            {
                return false;
            }

            float margin = MathF.Max(building.Width, building.Height) * 0.5f + EntityViewMarginTiles;
            return IsPointInView(building.Center.X, building.Center.Y, margin);
        }

        /// <summary>
        /// Ises the node view eligible using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="humanId">The human id</param>
        /// <returns>The bool</returns>
        private bool IsNodeViewEligible(ResourceNode node, int humanId)
        {
            if (node == null || node.Depleted || node.Covered)
            {
                return false;
            }

            if (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row))
            {
                return false;
            }

            return IsPointInView(node.Center.X, node.Center.Y, EntityViewMarginTiles);
        }

        /// <summary>Syncs and animates unit views, spawns death/work/attack effects and attachments.</summary>
        private void SyncUnits(float dt)
        {
            int humanId = _world.LocalPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, AnimatedView> pair in _unitViews)
            {
                if (!_world.UnitsById.TryGetValue(pair.Key, out Unit unit) || !IsUnitViewEligible(unit, humanId))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                DeleteUnitView(_unitViews[id]);
                _unitViews.Remove(id);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                Unit unit = _world.Units[i];
                if (!IsUnitViewEligible(unit, humanId))
                {
                    continue;
                }

                string sheet = AnimationLibrary.UnitSheet(unit.Def.Sprite);
                int direction = AnimationLibrary.UnitDirection(unit.Facing);
                bool mirror = AnimationLibrary.DirectionNeedsMirror(direction);
                float flip = mirror ? -1f : 1f;
                if (!_unitViews.TryGetValue(unit.Id, out AnimatedView view))
                {
                    SpriteAnimationClip idle = AnimationLibrary.UnitClip(sheet, "idle", direction);
                    view = AnimatedView.Create(_scene, _context, sheet, idle.Name, idle,
                        new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y), SpriteScale * flip, SpriteScale,
                        (int) (unit.Pos.Y * 100f));
                    _unitViews[unit.Id] = view;
                }

                view.CastTimer = MathF.Max(0f, view.CastTimer - dt);
                bool attackNow = unit.AttackWindup > 0f;
                string desired;
                if (attackNow)
                {
                    desired = "attack";
                }
                else if (unit.State == UnitState.Moving || unit.State == UnitState.Returning)
                {
                    desired = "walk";
                }
                else if (unit.State == UnitState.Gathering || unit.State == UnitState.Building ||
                         unit.State == UnitState.Working || unit.State == UnitState.Salvaging)
                {
                    desired = "work";
                }
                else if (view.CastTimer > 0f)
                {
                    desired = "cast";
                }
                else
                {
                    desired = "idle";
                }

                SpriteAnimationClip clip = AnimationLibrary.UnitClip(sheet, desired, direction);
                bool startAttack = desired == "attack" && view.PrevAttackWindup <= 0f && view.ClipName != "attack";
                view.PlayClip(clip, startAttack);

                int baseDepth = (int) (unit.Pos.Y * 100f);
                bool overlayUnit = AnimationLibrary.UsesEquipmentOverlay(unit.DefId);
                string weaponSheet = string.Empty;
                string shieldSheet = string.Empty;
                if (overlayUnit)
                {
                    if (!string.IsNullOrEmpty(unit.Loadout.Primary) && _database != null && _database.TryEquipment(unit.Loadout.Primary, out _))
                    {
                        weaponSheet = AnimationLibrary.EquipmentSheet(unit.Loadout.Primary);
                    }

                    if (!string.IsNullOrEmpty(unit.Loadout.Shield) && _database != null && _database.TryEquipment(unit.Loadout.Shield, out _))
                    {
                        shieldSheet = AnimationLibrary.EquipmentSheet(unit.Loadout.Shield);
                    }
                }

                SyncEquipmentOverlay(unit, ref view.WeaponOverlay, ref view.WeaponSheet, weaponSheet, desired, direction, startAttack, baseDepth + 1, flip, dt);
                SyncEquipmentOverlay(unit, ref view.ShieldOverlay, ref view.ShieldSheet, shieldSheet, desired, direction, startAttack, baseDepth + 2, flip, dt);

                int previousFrame = view.Player.Frame;
                string previousClip = view.ClipName;
                view.Update(dt * UnitAnimationSpeedFor(unit));
                ApplyUnitTint(unit, view);
                ApplyOverlayTint(unit, view.WeaponOverlay);
                ApplyOverlayTint(unit, view.ShieldOverlay);
                view.PrevAttackWindup = unit.AttackWindup;
                view.FxTimer -= dt;
                if (desired == "walk" && view.FxTimer <= 0f)
                {
                    bool heavy = unit.Def.Class == "heavy" || unit.Def.IsHero || unit.Def.Class == "siege" || unit.Def.IsAnimal ||
                                 (unit.HasSlotIndicator && unit.SlotLoadFraction > 0.5f);
                    if (FootprintsEnabled)
                    {
                        _particles.EmitFootstep(unit.Pos, unit.Def.IsNaval, heavy);
                    }

                    float loadPace = unit.HasSlotIndicator ? 1f + 0.35f * unit.SlotLoadFraction : 1f;
                    view.FxTimer = (unit.Def.IsNaval ? 0.2f + (unit.Id % 5) * 0.02f : (heavy ? 0.3f : 0.36f) + (unit.Id % 5) * 0.015f) * loadPace;
                }
                if (view.ClipName == "work" && view.Player.Frame == 2 && previousFrame != 2)
                {
                    SpawnWorkEffect(unit);
                }
                else if (view.ClipName == "attack" && view.Player.Frame == 2 && previousFrame != 2 && previousClip == "attack")
                {
                    SpawnAttackEffect(unit);
                }

                ref Transform transform = ref view.Transform;
                transform.Position = new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y);
                float slotScale = UnitVisualScaleFor(unit);
                transform.Scale = new Vector2F(SpriteScale * flip * slotScale, SpriteScale * slotScale);
                transform.Rotation = 0f;
                view.Sprite.Depth = baseDepth;
                UpdateUnitAttachments(unit, view, dt);
            }
        }

        /// <summary>
        ///     Front facade orientation for ordinary placed buildings. Buildings always keep their
        ///     authored front facade so doors, gates and courtyards face the camera consistently;
        ///     walls, gates and towers instead select connection-aware link clips from their neighbours.
        /// </summary>
        /// <param name="col">Building left tile column.</param>
        /// <param name="row">Building top tile row.</param>
        /// <returns>Facade index 0 (front-facing).</returns>
        internal static int BuildingFacadeDirection(int col, int row)
        {
            return 0;
        }

        /// <summary>Syncs building views with idle/active sheet animations and damage overlays.</summary>
        private void SyncBuildings(float dt)
        {
            int humanId = _world.LocalPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, AnimatedView> pair in _buildingViews)
            {
                if (!_world.BuildingsById.TryGetValue(pair.Key, out Building building) || !IsBuildingViewEligible(building, humanId))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                DeleteView(_buildingViews[id].GameObject);
                _buildingViews.Remove(id);
                _buildingSpriteName.Remove(id);
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                Building building = _world.Buildings[i];
                if (!IsBuildingViewEligible(building, humanId))
                {
                    continue;
                }

                string desiredSheet = building.Complete ? AnimationLibrary.BuildingSheet(building.DefId) : "p_construction_sheet.bmp";
                int baseDepth = (int) ((building.Row + building.Height) * 100f) - 1;
                if (_buildingViews.TryGetValue(building.Id, out AnimatedView view) &&
                    _buildingSpriteName.TryGetValue(building.Id, out string currentSheet) && currentSheet != desiredSheet)
                {
                    DeleteView(view.GameObject);
                    _buildingViews.Remove(building.Id);
                    _buildingSpriteName.Remove(building.Id);
                    view = null;
                }

                bool active = building.Complete &&
                              (building.Queue.Count > 0 || building.Workers.Count > 0 || !string.IsNullOrEmpty(building.UpgradingTo));
                SpriteAnimationClip clip;
                if (!building.Complete)
                {
                    clip = AnimationLibrary.Construction();
                }
                else if (AnimationLibrary.UsesFortificationSheet(building.DefId))
                {
                    int mask = _world.WallConnectionMask(building);
                    int state = building.Def.IsGate ? (building.GateOpen ? 1 : 0)
                        : building.Def.IsTower ? (building.Garrison.Count > 0 ? 1 : 0) : 0;
                    clip = AnimationLibrary.FortificationClip(desiredSheet, mask, state);
                }
                else
                {
                    int facade = BuildingFacadeDirection(building.Col, building.Row);
                    clip = AnimationLibrary.BuildingClip(desiredSheet, active, facade);
                }
                if (view == null)
                {
                    float scaleX = building.Complete ? SpriteScale : SpriteScale * building.Width * 0.5f;
                    float scaleY = building.Complete ? SpriteScale : SpriteScale * building.Height * 0.5f;
                    view = AnimatedView.Create(_scene, _context, desiredSheet, clip.Name, clip,
                        new Vector2F(building.Center.X, _mapHeight - building.Center.Y), scaleX, scaleY, baseDepth);
                    _buildingViews[building.Id] = view;
                    _buildingSpriteName[building.Id] = desiredSheet;
                }
                else
                {
                    view.PlayClip(clip, false);
                }

                view.Update(dt);
                view.FxTimer -= dt;
                ref Transform transform = ref view.Transform;
                transform.Position = new Vector2F(building.Center.X, _mapHeight - building.Center.Y);
                float scaleXCurrent = building.Complete ? SpriteScale : SpriteScale * building.Width * 0.5f;
                float scaleYCurrent = building.Complete ? SpriteScale : SpriteScale * building.Height * 0.5f;
                transform.Scale = new Vector2F(scaleXCurrent, scaleYCurrent);
                view.Sprite.Depth = baseDepth;

                float health = building.MaxHp > 0f ? building.Hp / building.MaxHp : 1f;
                bool burning = building.BurnTime > 0f;
                if (building.Complete && (health < 0.55f || burning))
                {
                    Vector2 smokePos = building.Center + new Vector2(0f, -building.Height * 0.24f);
                    TouchAttachment($"b{building.Id}:smoke", "smoke", smokePos, MathF.Max(1f, building.Width * 0.45f),
                        baseDepth + 25, dt);
                    bool heavyFire = burning || health < 0.28f;
                    if (heavyFire)
                    {
                        Vector2 firePos = building.Center + new Vector2(building.Width * 0.16f, -building.Height * 0.1f);
                        TouchAttachment($"b{building.Id}:fire", "fire", firePos, MathF.Max(0.9f, building.Width * 0.38f),
                            baseDepth + 30, dt);
                    }

                    if (view.FxTimer <= 0f)
                    {
                        _particles.EmitBuildingDamage(smokePos, heavyFire);
                        view.FxTimer = heavyFire ? 0.1f : 0.19f;
                    }
                }
            }
        }

        /// <summary>Syncs animated resource nodes (trees swaying, gold glinting, animals grazing).</summary>
        private void SyncNodes(float dt)
        {
            int humanId = _world.LocalPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, AnimatedView> pair in _nodeViews)
            {
                if (!_world.NodesById.TryGetValue(pair.Key, out ResourceNode node) || !IsNodeViewEligible(node, humanId))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                DeleteView(_nodeViews[_staleIds[i]].GameObject);
                _nodeViews.Remove(_staleIds[i]);
            }

            for (int i = 0; i < _world.Nodes.Count; i++)
            {
                ResourceNode node = _world.Nodes[i];
                if (!IsNodeViewEligible(node, humanId))
                {
                    continue;
                }

                if (!_nodeViews.TryGetValue(node.Id, out AnimatedView view))
                {
                    string resource = node.IsGold ? "p_gold_sheet.bmp"
                        : node.IsHunt ? AnimalSpecies.Resolve(AnimalSpecies.SpeciesOf(node)).Sheet
                        : "p_tree_sheet.bmp";
                    SpriteAnimationClip clip = AnimationLibrary.Ambient(resource);
                    float nodeScale = node.IsHunt ? AnimalSpecies.Resolve(node.Species).Scale : 1f;
                    int depth = node.IsHunt ? (int) (node.Center.Y * 100f) - 2 : (int) ((node.Row + 0.98f) * 100f);
                    view = AnimatedView.Create(_scene, _context, resource, clip.Name, clip,
                        new Vector2F(node.Center.X, _mapHeight - node.Center.Y), SpriteScale * nodeScale, SpriteScale * nodeScale,
                        depth);
                    _nodeViews[node.Id] = view;
                }

                if (node.IsHunt)
                {
                    AnimalSpeciesDef species = AnimalSpecies.Resolve(node.Species);
                    bool mirror = MathF.Cos(node.Facing) < -0.01f;
                    ref Transform animalTransform = ref view.Transform;
                    animalTransform.Position = new Vector2F(node.Center.X, _mapHeight - node.Center.Y);
                    animalTransform.Scale = new Vector2F(mirror ? -SpriteScale * species.Scale : SpriteScale * species.Scale, SpriteScale * species.Scale);
                    animalTransform.Rotation = 0f;
                    view.Sprite.Depth = (int) (node.Center.Y * 100f) - 2;
                    view.Update(node.IsAnimalMoving ? dt * 1.35f : dt * 0.55f);
                }
                else
                {
                    view.Update(dt);
                }
            }
        }

        /// <summary>Syncs the static corpse marker sprites.</summary>
        private void SyncCorpses()
        {
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _corpseViews)
            {
                if (!_world.CorpsesById.TryGetValue(pair.Key, out Corpse corpse) || corpse.Removed ||
                    !IsPointInView(corpse.Pos.X, corpse.Pos.Y, EntityViewMarginTiles))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                DeleteView(_corpseViews[_staleIds[i]]);
                _corpseViews.Remove(_staleIds[i]);
            }

            for (int i = 0; i < _world.Corpses.Count; i++)
            {
                Corpse corpse = _world.Corpses[i];
                if (corpse.Removed || _corpseViews.ContainsKey(corpse.Id) ||
                    !IsPointInView(corpse.Pos.X, corpse.Pos.Y, EntityViewMarginTiles))
                {
                    continue;
                }

                GameObject view = _scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(corpse.Pos.X, _mapHeight - corpse.Pos.Y), 0f, new Vector2F(SpriteScale, SpriteScale)),
                    new Sprite(_context, "p_corpse.bmp", (int) (corpse.Pos.Y * 100f) - 3));
                _corpseViews[corpse.Id] = view;
            }
        }

        /// <summary>Moves and animates flying arrows, spawning an impact when they land.</summary>
        private void SyncProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileView projectile = _projectiles[i];
                projectile.Elapsed += dt;
                projectile.View.Update(dt);
                float t = projectile.Duration <= 0f ? 1f : Math.Clamp(projectile.Elapsed / projectile.Duration, 0f, 1f);
                if (t >= 1f)
                {
                    if (projectile.Torch)
                    {
                        AddEffect("fire", projectile.To, 1.1f, 0f, 0.8f);
                        AddEffect("smoke", projectile.To + new Vector2(0f, -0.18f), 0.9f, 0f, 1.1f);
                        _particles.EmitTorchImpact(projectile.To);
                    }
                    else
                    {
                        AddEffect("impact", projectile.To, 0.7f, 0f, 0.25f);
                        _particles.EmitArrow(projectile.To, true);
                    }

                    DeleteView(projectile.View.GameObject);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                Vector2 position = Vector2.Lerp(projectile.From, projectile.To, t);
                projectile.TrailTimer -= dt;
                if (projectile.TrailTimer <= 0f)
                {
                    if (projectile.Torch)
                    {
                        _particles.EmitTorchTrail(position);
                    }
                    else
                    {
                        _particles.EmitArrow(position, false);
                    }

                    projectile.TrailTimer = projectile.Torch ? 0.05f : 0.035f;
                }

                ref Transform transform = ref projectile.View.Transform;
                transform.Position = new Vector2F(position.X, _mapHeight - position.Y + 0.35f);
                if (!projectile.Torch)
                {
                    float angle = MathF.Atan2(-(projectile.To.Y - projectile.From.Y), projectile.To.X - projectile.From.X) * (180f / MathF.PI);
                    transform.Rotation = angle;
                }
            }
        }

        /// <summary>Advances transient effects and removes finished ones.</summary>
        private void SyncTransientViews(float dt)
        {
            for (int i = _transientViews.Count - 1; i >= 0; i--)
            {
                TransientView transient = _transientViews[i];
                transient.Life -= dt;
                if (transient.Life <= 0f)
                {
                    DeleteView(transient.View.GameObject);
                    _transientViews.RemoveAt(i);
                    continue;
                }

                transient.View.Update(dt);
            }
        }

        /// <summary>Creates an animated shoreline overlay for one water cell.</summary>
        private void CreateWaterView(int col, int row, int mapWidth)
        {
            SpriteAnimationClip clip = AnimationLibrary.Ambient("p_water_sheet.bmp");
            float centerX = col + 0.5f;
            float centerY = row + 0.5f;
            Vector2F waterPos = new Vector2F(centerX, _mapHeight - centerY);
            int key = row * mapWidth + col;
            AnimatedView view = AnimatedView.Create(_scene, _context, clip.Resource, clip.Name, clip,
                waterPos, 1f, 1f, -90000 + key);
            _waterViews[key] = new WaterOverlayView
            {
                View = view,
                BasePosition = waterPos,
                Phase = col * 0.73f + row * 1.37f
            };
        }

        /// <summary>
        ///     Streams shoreline water overlays around the visible rectangle and advances their
        ///     reflection/refraction sway only while active.
        /// </summary>
        private void SyncWater(float dt)
        {
            if (_world?.Map == null)
            {
                return;
            }

            int width = _world.Map.Width;
            int height = _world.Map.Height;
            bool fullMap = !_hasViewBounds;
            if (fullMap)
            {
                if (_waterBuiltAll)
                {
                    UpdateWaterViews(dt);
                    return;
                }

                for (int row = 0; row < height; row++)
                {
                    for (int col = 0; col < width; col++)
                    {
                        if (_world.Map.TerrainAt(col, row) != '~')
                        {
                            continue;
                        }

                        bool shoreline = _world.Map.TerrainAt(col - 1, row) != '~' ||
                                         _world.Map.TerrainAt(col + 1, row) != '~' ||
                                         _world.Map.TerrainAt(col, row - 1) != '~' ||
                                         _world.Map.TerrainAt(col, row + 1) != '~';
                        if (!shoreline || ((col + row) & 1) != 0)
                        {
                            continue;
                        }

                        int key = row * width + col;
                        if (!_waterViews.ContainsKey(key))
                        {
                            CreateWaterView(col, row, width);
                        }
                    }
                }

                _waterBuiltAll = true;
                UpdateWaterViews(dt);
                return;
            }

            _waterBuiltAll = false;
            int minCol = Math.Clamp((int) MathF.Floor(_viewMinX) - 1, 0, width - 1);
            int maxCol = Math.Clamp((int) MathF.Floor((_viewMaxX - 0.001f)) + 1, 0, width - 1);
            int minRow = Math.Clamp((int) MathF.Floor(_viewMinY) - 1, 0, height - 1);
            int maxRow = Math.Clamp((int) MathF.Floor((_viewMaxY - 0.001f)) + 1, 0, height - 1);

            _staleWaterKeys.Clear();
            foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews)
            {
                int col = pair.Key % width;
                int row = pair.Key / width;
                if (col < minCol || col > maxCol || row < minRow || row > maxRow)
                {
                    _staleWaterKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleWaterKeys.Count; i++)
            {
                int key = _staleWaterKeys[i];
                if (_waterViews.TryGetValue(key, out WaterOverlayView stale))
                {
                    DeleteView(stale.View.GameObject);
                    _waterViews.Remove(key);
                }
            }

            for (int row = minRow; row <= maxRow; row++)
            {
                for (int col = minCol; col <= maxCol; col++)
                {
                    if (_world.Map.TerrainAt(col, row) != '~')
                    {
                        continue;
                    }

                    bool shoreline = _world.Map.TerrainAt(col - 1, row) != '~' ||
                                     _world.Map.TerrainAt(col + 1, row) != '~' ||
                                     _world.Map.TerrainAt(col, row - 1) != '~' ||
                                     _world.Map.TerrainAt(col, row + 1) != '~';
                    if (!shoreline || ((col + row) & 1) != 0)
                    {
                        continue;
                    }

                    int key = row * width + col;
                    if (!_waterViews.ContainsKey(key))
                    {
                        CreateWaterView(col, row, width);
                    }
                }
            }

            UpdateWaterViews(dt);
        }

        /// <summary>Advances only the currently active shoreline overlays.</summary>
        private void UpdateWaterViews(float dt)
        {
            foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews)
            {
                WaterOverlayView overlay = pair.Value;
                AnimatedView water = overlay.View;
                ref Transform transform = ref water.Transform;
                if (!WaterReflections)
                {
                    transform.Scale = new Vector2F(0f, 0f);
                    continue;
                }

                water.Update(dt);
                Vector2F basePos = overlay.BasePosition;
                if (WaterRefraction)
                {
                    float phase = overlay.Phase + _world.Time * 1.4f;
                    transform.Position = new Vector2F(basePos.X + MathF.Sin(phase) * 0.03f, basePos.Y + MathF.Cos(phase * 0.8f) * 0.015f);
                    transform.Scale = new Vector2F(1f + MathF.Sin(phase * 1.7f) * 0.025f, 1f + MathF.Cos(phase * 1.2f) * 0.02f);
                    transform.Rotation = MathF.Sin(phase * 1.3f) * 2.4f;
                }
                else
                {
                    transform.Position = basePos;
                    transform.Scale = new Vector2F(1f, 1f);
                    transform.Rotation = 0f;
                }
            }
        }

        /// <summary>
        ///     Invalidates every cached sprite texture so the next render uploads it again using the
        ///     current texture-quality provider. Called when texture quality options change.
        /// </summary>
        public void RefreshSpriteTextures()
        {
            TextureUploader.ClearSpriteTextureCache();
            _inactiveTerrainTextures.Clear();
            foreach (AnimatedView view in _unitViews.Values)
            {
                InvalidateSprite(view.GameObject);
                if (view.WeaponOverlay != null) InvalidateSprite(view.WeaponOverlay.GameObject);
                if (view.ShieldOverlay != null) InvalidateSprite(view.ShieldOverlay.GameObject);
            }

            foreach (AnimatedView view in _buildingViews.Values) InvalidateSprite(view.GameObject);
            foreach (AnimatedView view in _nodeViews.Values) InvalidateSprite(view.GameObject);
            foreach (KeyValuePair<int, WaterOverlayView> pair in _waterViews) InvalidateSprite(pair.Value.View.GameObject);
            foreach (TransientView transient in _transientViews) InvalidateSprite(transient.View.GameObject);
            foreach (AttachedEffect attached in _attachedEffects.Values) InvalidateSprite(attached.View.GameObject);
            foreach (ProjectileView projectile in _projectiles) InvalidateSprite(projectile.View.GameObject);
            foreach (GameObject go in _corpseViews.Values) InvalidateSprite(go);
            foreach (GameObject go in _terrainViews.Values) InvalidateSprite(go);
            foreach (GameObject go in _rubbleViews.Values) InvalidateSprite(go);
        }

        /// <summary>
        /// Invalidates the sprite using the specified game object
        /// </summary>
        /// <param name="gameObject">The game object</param>
        private static void InvalidateSprite(GameObject gameObject)
        {
            if (gameObject.IsNull || !gameObject.IsAlive || !gameObject.Has<Sprite>())
            {
                return;
            }

            ref Sprite sprite = ref gameObject.Get<Sprite>();
            sprite.InvalidateTexture();
        }

        /// <summary>Creates, updates or reuses an attached looping effect for the current frame.</summary>
        private void TouchAttachment(string key, string effectName, Vector2 simPosition, float scale, int depth, float dt)
        {
            if (!_attachedEffects.TryGetValue(key, out AttachedEffect attached))
            {
                SpriteAnimationClip clip = AnimationLibrary.Effect(effectName);
                AnimatedView view = AnimatedView.Create(_scene, _context, clip.Resource, clip.Name, clip,
                    new Vector2F(simPosition.X, _mapHeight - simPosition.Y), scale, scale, depth);
                attached = new AttachedEffect { View = view };
                _attachedEffects[key] = attached;
            }
            else if (attached.View.ClipName != effectName)
            {
                attached.View.PlayClip(AnimationLibrary.Effect(effectName), false);
            }

            attached.SeenSerial = _attachmentSerial;
            ref Transform transform = ref attached.View.Transform;
            transform.Position = new Vector2F(simPosition.X, _mapHeight - simPosition.Y);
            transform.Scale = new Vector2F(scale, scale);
            attached.View.Sprite.Depth = depth;
            attached.View.Update(dt);
        }

        /// <summary>Deletes attached effects that were not requested during the current sync.</summary>
        private void CleanupAttachments()
        {
            _staleAttachmentKeys.Clear();
            foreach (KeyValuePair<string, AttachedEffect> pair in _attachedEffects)
            {
                if (pair.Value.SeenSerial != _attachmentSerial)
                {
                    _staleAttachmentKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleAttachmentKeys.Count; i++)
            {
                AttachedEffect attached = _attachedEffects[_staleAttachmentKeys[i]];
                DeleteView(attached.View.GameObject);
                _attachedEffects.Remove(_staleAttachmentKeys[i]);
            }
        }

        /// <summary>Updates carry bundles, status overlays and buff/ability auras for a unit.</summary>
        private void UpdateUnitAttachments(Unit unit, AnimatedView unitView, float dt)
        {
            int baseDepth = (int) (unit.Pos.Y * 100f);
            if (unit.CarryAmount > 0.5f && unit.Def.IsWorker)
            {
                string carry = "carry_wood";
                if (unit.CarryNodeId >= 0 && _world.TryGetNode(unit.CarryNodeId, out ResourceNode carried))
                {
                    carry = carried.IsGold ? "carry_gold" : carried.IsHunt ? "carry_food" : "carry_wood";
                }
                else if (unit.ReturnNodeId >= 0 && _world.TryGetNode(unit.ReturnNodeId, out ResourceNode returnNode))
                {
                    carry = returnNode.IsGold ? "carry_gold" : returnNode.IsHunt ? "carry_food" : "carry_wood";
                }

                TouchAttachment($"u{unit.Id}:carry", carry, unit.Pos + new Vector2(0f, -0.62f), 0.72f, baseDepth + 18, dt);
            }

            StatusKind? shown = null;
            for (int i = 0; i < unit.Statuses.Count; i++)
            {
                StatusKind kind = unit.Statuses[i].Kind;
                if (shown == null || StatusPriority(kind) > StatusPriority(shown.Value))
                {
                    shown = kind;
                }
            }

            if (shown.HasValue)
            {
                unitView.StatusFxTimer -= dt;
                if (unitView.StatusFxTimer <= 0f)
                {
                    _particles.EmitStatus(unit.Pos, shown.Value);
                    unitView.StatusFxTimer = 0.55f;
                }

                string effect;
                switch (shown.Value)
                {
                    case StatusKind.Poison: effect = "poison"; break;
                    case StatusKind.Burn: effect = "burn"; break;
                    case StatusKind.Blindness: effect = "stun"; break;
                    case StatusKind.ArmorBreak: effect = "armor_break"; break;
                    case StatusKind.Regen: effect = "heal"; break;
                    case StatusKind.DamageBuff: effect = "aura"; break;
                    default: effect = "stun"; break;
                }

                Vector2 offset = effect == "aura" ? new Vector2(0f, 0f) : new Vector2(0f, -0.78f);
                float scale = effect == "aura" ? 1.55f : 0.72f;
                TouchAttachment($"u{unit.Id}:status", effect, unit.Pos + offset, scale, baseDepth + 16, dt);
            }

            if (_world.Time < unit.AbilityBuffUntil || _world.Time < unit.BuffDamageUntil)
            {
                TouchAttachment($"u{unit.Id}:buff", "aura", unit.Pos, 1.75f, baseDepth - 6, dt);
            }
        }

        /// <summary>
        /// Statuses the priority using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The int</returns>
        private static int StatusPriority(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Burn: return 7;
                case StatusKind.Poison: return 6;
                case StatusKind.Blindness: return 5;
                case StatusKind.ArmorBreak: return 4;
                case StatusKind.Regen: return 3;
                case StatusKind.DamageBuff: return 2;
                default: return 1;
            }
        }

        /// <summary>Plays the death animation of a unit at its final simulation position.</summary>
        /// <param name="defId">Unit definition id.</param>
        /// <param name="position">Position in simulation coordinates.</param>
        public void AddUnitDeath(string defId, Vector2 position)
        {
            if (_world == null || _transientViews.Count >= MaxTransientEffects || string.IsNullOrEmpty(defId) ||
                !IsPointInView(position.X, position.Y, 2f))
            {
                return;
            }

            string sheet = AnimationLibrary.UnitSheet("u_" + defId + ".bmp");
            SpriteAnimationClip death = AnimationLibrary.UnitClip(sheet, "death");
            AnimatedView view = AnimatedView.Create(_scene, _context, sheet, death.Name, death,
                new Vector2F(position.X, _mapHeight - position.Y), SpriteScale, SpriteScale,
                (int) (position.Y * 100f) + 2);
            _transientViews.Add(new TransientView { View = view, Duration = death.Duration, Life = death.Duration });
            AddEffect("dust", position, 0.9f, 0f, 0.55f);
            bool naval = false;
            bool heavy = false;
            bool hero = false;
            if (_world.Db.TryUnit(defId, out UnitDef unitDef))
            {
                naval = unitDef.IsNaval;
                hero = unitDef.IsHero;
                heavy = unitDef.Class == "siege" || unitDef.IsAnimal || unitDef.Id == "war_elephant";
            }

            _particles.EmitUnitDeath(position, naval, hero, heavy);
        }

        /// <summary>
        /// Applies the particle style
        /// </summary>
        private void ApplyParticleStyle()
        {
            _particles.SetStyle(_particleDensity, _particleSize, _particleLifetime, _particleSpeed,
                _particleOpacity, _particleBudget);
        }

        /// <summary>Queues soft procedural ground shadows for visible units, buildings, nodes and corpses.</summary>
        private void QueueWorldShadows()
        {
            LastShadowCount = 0;
            int before = _context.WorldEffects.Shadows.Count;
            bool medium = string.Equals(ShadowsQuality, "medium", StringComparison.OrdinalIgnoreCase);
            bool high = string.Equals(ShadowsQuality, "high", StringComparison.OrdinalIgnoreCase);
            if (!high && !medium)
            {
                return;
            }

            float opacityScale = (medium ? 0.72f : 1f) * Math.Clamp(ShadowOpacity, GraphicsOptions.ShadowOpacityMin, GraphicsOptions.ShadowOpacityMax);
            float shadowSize = Math.Clamp(ShadowSize, GraphicsOptions.ShadowSizeMin, GraphicsOptions.ShadowSizeMax);
            float shadowSoftness = Math.Clamp(ShadowSoftness, GraphicsOptions.ShadowSoftnessMin, GraphicsOptions.ShadowSoftnessMax);
            float offsetX = Math.Clamp(ShadowOffsetX, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            float offsetY = Math.Clamp(ShadowOffsetY, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            int humanId = _world.LocalPlayerId;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                Unit unit = _world.Units[i];
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || unit.Def == null || unit.Def.IsNaval ||
                    (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)) ||
                    !IsPointInView(unit.Pos.X, unit.Pos.Y, EntityViewMarginTiles))
                {
                    continue;
                }

                float width;
                float height;
                float opacity;
                if (unit.Def.IsAnimal || unit.Def.Id == "elephant" || unit.Def.Id == "war_elephant")
                {
                    width = unit.Def.Id == "war_elephant" ? 1.25f : 1.05f;
                    height = unit.Def.Id == "war_elephant" ? 0.42f : 0.34f;
                    opacity = 0.36f;
                }
                else if (unit.Def.Class == "siege")
                {
                    width = 1.15f;
                    height = 0.38f;
                    opacity = 0.42f;
                }
                else if (unit.Def.IsHero)
                {
                    width = 0.9f;
                    height = 0.32f;
                    opacity = 0.42f;
                }
                else if (unit.Def.Class == "heavy")
                {
                    width = 0.84f;
                    height = 0.3f;
                    opacity = 0.42f;
                }
                else if (unit.Def.Class == "medium")
                {
                    width = 0.74f;
                    height = 0.27f;
                    opacity = 0.4f;
                }
                else
                {
                    width = 0.66f;
                    height = 0.25f;
                    opacity = 0.36f;
                }

                float baseShadow = UnitBaseVisualScale(unit.Def) * shadowSize;
                width *= baseShadow;
                height *= baseShadow;
                if (unit.HasSlotIndicator)
                {
                    float loadShadow = 1f + 0.12f * unit.SlotLoadFraction;
                    width *= loadShadow;
                    height *= loadShadow;
                }

                _context.WorldEffects.Shadow(ShadowAnchor(unit.Pos.X, _mapHeight - unit.Pos.Y - 0.3f, width, height),
                    width, height, 0f, opacity * opacityScale, ShadowSoftnessValue(0.92f), null, (int) (unit.Pos.Y * 100f) - 8);
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                Building building = _world.Buildings[i];
                if (building.IsDead || (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)) ||
                    !IsPointInView(building.Center.X, building.Center.Y, MathF.Max(building.Width, building.Height) * 0.5f + EntityViewMarginTiles))
                {
                    continue;
                }

                float width = MathF.Max(0.9f, building.Width * 1.08f) * shadowSize;
                float height = MathF.Max(0.4f, building.Height * 0.58f) * shadowSize;
                _context.WorldEffects.Shadow(ShadowAnchor(building.Center.X, _mapHeight - (building.Center.Y + building.Height * 0.36f), width, height),
                    width, height, 0f, 0.46f * opacityScale, ShadowSoftnessValue(0.95f), null, (int) ((building.Row + building.Height) * 100f) - 6);
            }

            for (int i = 0; i < _world.Nodes.Count; i++)
            {
                ResourceNode node = _world.Nodes[i];
                if (node.Depleted || node.Covered || (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)) ||
                    !IsPointInView(node.Center.X, node.Center.Y, EntityViewMarginTiles))
                {
                    continue;
                }

                float width = (node.IsGold ? 0.52f : node.IsHunt ? AnimalSpecies.Resolve(node.Species).ShadowWidth : 0.66f) * shadowSize;
                float height = (node.IsGold ? 0.2f : node.IsHunt ? AnimalSpecies.Resolve(node.Species).ShadowHeight : 0.24f) * shadowSize;
                _context.WorldEffects.Shadow(ShadowAnchor(node.Center.X, _mapHeight - node.Center.Y - (node.IsHunt ? 0.36f : 0.35f), width, height),
                    width, height, 0f, 0.32f * opacityScale, ShadowSoftnessValue(0.92f), null, (int) ((node.Row + 0.98f) * 100f) - 8);
            }

            if (high)
            {
                for (int i = 0; i < _world.Corpses.Count; i++)
                {
                    Corpse corpse = _world.Corpses[i];
                    if (corpse.Removed || !IsPointInView(corpse.Pos.X, corpse.Pos.Y, EntityViewMarginTiles))
                    {
                        continue;
                    }

                    float width = 0.52f * shadowSize;
                    float height = 0.18f * shadowSize;
                    _context.WorldEffects.Shadow(ShadowAnchor(corpse.Pos.X, _mapHeight - corpse.Pos.Y - 0.18f, width, height),
                        width, height, 0f, 0.24f * opacityScale, ShadowSoftnessValue(0.9f), null, (int) (corpse.Pos.Y * 100f) - 5);
                }
            }

            LastShadowCount = _context.WorldEffects.Shadows.Count - before;
        }

        /// <summary>
        /// Shadows the anchor using the specified sim x
        /// </summary>
        /// <param name="simX">The sim</param>
        /// <param name="worldY">The world</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The vector</returns>
        private Vector2F ShadowAnchor(float simX, float worldY, float width, float height)
        {
            float offsetX = Math.Clamp(ShadowOffsetX, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            float offsetY = Math.Clamp(ShadowOffsetY, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            return new Vector2F(simX + offsetX * width, worldY - offsetY * height);
        }

        /// <summary>
        /// Shadows the softness value using the specified authored
        /// </summary>
        /// <param name="authored">The authored</param>
        /// <returns>The float</returns>
        private float ShadowSoftnessValue(float authored)
        {
            float scale = Math.Clamp(ShadowSoftness, GraphicsOptions.ShadowSoftnessMin, GraphicsOptions.ShadowSoftnessMax);
            return Math.Clamp(authored * scale, 0.02f, 1f);
        }

        /// <summary>Spawns the matching tool/impact effect at a worker's action point.</summary>
        private void SpawnWorkEffect(Unit unit)
        {
            if (!unit.Def.IsWorker)
            {
                return;
            }

            string effect = "chop";
            if (unit.State == UnitState.Building)
            {
                effect = "hammer";
            }
            else if (unit.State == UnitState.Salvaging)
            {
                effect = "chop";
            }
            else
            {
                int nodeId = unit.CarryNodeId >= 0 ? unit.CarryNodeId : unit.ReturnNodeId;
                if (nodeId >= 0 && _world.TryGetNode(nodeId, out ResourceNode node))
                {
                    effect = node.IsGold ? "mine" : "chop";
                }
                else if (unit.WorkBuildingId >= 0 && _world.TryGetBuilding(unit.WorkBuildingId, out Building workplace) && workplace.Def != null)
                {
                    effect = WorkEffectForKey(workplace.Def.Id);
                }
                else if (unit.TargetId >= 0 && _world.TryGetBuilding(unit.TargetId, out Building target) && target.Def != null)
                {
                    effect = WorkEffectForKey(target.Def.Id);
                }
                else if (unit.Def.Id == "persian_slave")
                {
                    effect = "mine";
                }
                else if (unit.Def.Id == "nubian_mercenary")
                {
                    effect = "hoe";
                }
            }

            Vector2 forward = new Vector2(MathF.Cos(unit.Facing), MathF.Sin(unit.Facing));
            Vector2 pos = unit.Pos + forward * 0.62f;
            AddEffect(effect, pos, 0.9f, -unit.Facing * 180f / MathF.PI, 0f, MathF.Cos(unit.Facing) < -0.05f);
            if (effect == "chop")
            {
                _particles.EmitGather(pos, false, true);
            }
            else if (effect == "mine")
            {
                _particles.EmitGather(pos, true, false);
            }
            else
            {
                _particles.EmitWorkDust(pos, effect == "hammer" ? 2 : 1);
            }
        }

        /// <summary>
        /// Works the effect for key using the specified def id
        /// </summary>
        /// <param name="defId">The def id</param>
        /// <returns>The string</returns>
        private static string WorkEffectForKey(string defId)
        {
            string lower = (defId ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("farm") || lower.Contains("oasis") || lower.Contains("sheepfold") || lower.Contains("pinfold") ||
                lower.Contains("healers_hut"))
            {
                return "hoe";
            }

            if (lower.Contains("gold_mine") || lower.Contains("gold_refinery") || lower.Contains("gold_sieve"))
            {
                return "mine";
            }

            if (lower.Contains("workshop") || lower.Contains("hall_of_records") || lower.Contains("house_of_knowledge") ||
                lower.Contains("barracks") || lower.Contains("acropolis") || lower.Contains("palace") ||
                lower.Contains("temple") || lower.Contains("oracle") || lower.Contains("sanctuary") ||
                lower.Contains("altar") || lower.Contains("storehouse") || lower.Contains("granary") ||
                lower.Contains("ritual_hall"))
            {
                return "hammer";
            }

            return "chop";
        }

        /// <summary>Spawns the weapon/tool attack effect when the attack animation reaches its strike frame.</summary>
        private void SpawnAttackEffect(Unit unit)
        {
            string effect;
            Vector2 forward = new Vector2(MathF.Cos(unit.Facing), MathF.Sin(unit.Facing));
            string primary = unit.Loadout.Primary ?? string.Empty;
            if (unit.Def.Id == "battering_ram")
            {
                effect = "impact";
            }
            else if (_world.Db.TryEquipment(primary, out EquipmentDef equipment))
            {
                if (equipment.Ranged)
                {
                    effect = "bow";
                }
                else if (equipment.DamageType == "slash")
                {
                    effect = "slash";
                }
                else if (equipment.DamageType == "blunt")
                {
                    effect = equipment.Id == "war_axe" ? "chop" : "impact";
                }
                else
                {
                    effect = "thrust";
                }
            }
            else
            {
                effect = unit.Def.IsWorker ? "chop" : "thrust";
            }

            float reach = effect == "bow" ? 0.85f : 1.0f;
            Vector2 pos = unit.Pos + forward * reach;
            float rotation = -unit.Facing * 180f / MathF.PI;
            float scale = unit.Def.IsHero ? 1.2f : unit.DefId == "battering_ram" ? 1.4f : 0.95f;
            AddEffect(effect, pos, scale, rotation, effect == "impact" ? 0.35f : 0f, MathF.Cos(unit.Facing) < -0.05f);
        }

        /// <summary>Keeps one weapon or shield overlay view in sync with the unit's live loadout and clip.</summary>
        private void SyncEquipmentOverlay(Unit unit, ref AnimatedView overlay, ref string currentSheet, string sheet,
            string desired, int direction, bool startAttack, int depth, float flip, float dt)
        {
            if (string.IsNullOrEmpty(sheet))
            {
                if (overlay != null)
                {
                    DeleteView(overlay.GameObject);
                    overlay = null;
                }

                currentSheet = string.Empty;
                return;
            }

            if (overlay == null || !string.Equals(currentSheet, sheet, StringComparison.Ordinal))
            {
                if (overlay != null)
                {
                    DeleteView(overlay.GameObject);
                }

                SpriteAnimationClip initial = AnimationLibrary.EquipmentClip(sheet, desired, direction);
                overlay = AnimatedView.Create(_scene, _context, sheet, initial.Name, initial,
                    new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y), SpriteScale * flip, SpriteScale, depth);
                currentSheet = sheet;
            }
            else
            {
                SpriteAnimationClip clip = AnimationLibrary.EquipmentClip(sheet, desired, direction);
                overlay.PlayClip(clip, startAttack);
            }

            overlay.Update(dt);
            ref Transform transform = ref overlay.Transform;
            transform.Position = new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y);
            transform.Scale = new Vector2F(SpriteScale * flip, SpriteScale);
            transform.Rotation = 0f;
            overlay.Sprite.Depth = depth;
        }

        /// <summary>Animation playback multiplier for the current crew and passenger load.</summary>
        /// <param name="unit">Unit to inspect.</param>
        /// <returns>1 for ordinary units; empty slot carriers move briskly and loaded ones are heavier.</returns>
        internal static float UnitAnimationSpeedFor(Unit unit)
        {
            return unit != null && unit.HasSlotIndicator ? 1.25f - 0.5f * unit.SlotLoadFraction : 1f;
        }

        /// <summary>Base visual scale that keeps mounts, beasts and vehicles coherent with infantry.</summary>
        /// <param name="def">Unit definition to inspect.</param>
        /// <returns>Base multiplier applied before the crew/passenger load scale.</returns>
        internal static float UnitBaseVisualScale(UnitDef def)
        {
            if (def == null)
            {
                return 1f;
            }

            switch (def.Id)
            {
                case "horse":
                case "persian_horse":
                case "egyptian_horse":
                case "racer":
                case "armoured_racer":
                case "camel":
                    return 1.18f;
                default:
                    return 1f;
            }
        }

        /// <summary>Sprite scale multiplier combining coherent base size and current crew/passenger load.</summary>
        /// <param name="unit">Unit to inspect.</param>
        /// <returns>Base visual scale; loaded vehicles and animals look slightly bulkier.</returns>
        internal static float UnitVisualScaleFor(Unit unit)
        {
            if (unit == null)
            {
                return 1f;
            }

            float scale = UnitBaseVisualScale(unit.Def);
            return unit.HasSlotIndicator ? scale * (1f + 0.06f * unit.SlotLoadFraction) : scale;
        }

        /// <summary>Copies hit flash, pending-skill and load tint from a unit to its body view.</summary>
        private static void ApplyUnitTint(Unit unit, AnimatedView view)
        {
            if (view == null)
            {
                return;
            }

            if (unit.HitFlash > 0f)
            {
                view.Sprite.SetTint(1f, 0.72f, 0.65f, 1f);
            }
            else if (unit.Def.IsHero && unit.PendingSkillPicks > 0)
            {
                view.Sprite.SetTint(1f, 0.97f, 0.78f, 1f);
            }
            else if (unit.HasSlotIndicator && unit.SlotLoadFraction > 0.01f)
            {
                float load = unit.SlotLoadFraction;
                view.Sprite.SetTint(1f, 1f - 0.06f * load, 1f - 0.12f * load, 1f);
            }
            else
            {
                view.Sprite.ResetTint();
            }
        }

        /// <summary>Copies hit flash and pending-skill tint from a unit to an equipment overlay.</summary>
        private static void ApplyOverlayTint(Unit unit, AnimatedView overlay)
        {
            ApplyUnitTint(unit, overlay);
        }

        /// <summary>Deletes a unit view together with its weapon and shield overlays.</summary>
        private void DeleteUnitView(AnimatedView view)
        {
            if (view == null)
            {
                return;
            }

            if (view.WeaponOverlay != null)
            {
                DeleteView(view.WeaponOverlay.GameObject);
                view.WeaponOverlay = null;
            }

            if (view.ShieldOverlay != null)
            {
                DeleteView(view.ShieldOverlay.GameObject);
                view.ShieldOverlay = null;
            }

            DeleteView(view.GameObject);
        }

        /// <summary>Deletes the view using the specified view</summary>
        private void DeleteView(GameObject view)
        {
            if (!view.IsNull && view.IsAlive)
            {
                view.Delete();
            }
        }

        /// <summary>Animated view wrapper binding a GameObject, its palette sheet and playback player.</summary>
        private sealed class AnimatedView
        {
            /// <summary>
            /// The game object
            /// </summary>
            public GameObject GameObject;
            /// <summary>
            /// The sprite animation player
            /// </summary>
            public readonly SpriteAnimationPlayer Player = new SpriteAnimationPlayer();
            /// <summary>
            /// The empty
            /// </summary>
            public string SheetResource = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string ClipName = string.Empty;
            /// <summary>
            /// The weapon overlay
            /// </summary>
            public AnimatedView WeaponOverlay;
            /// <summary>
            /// The shield overlay
            /// </summary>
            public AnimatedView ShieldOverlay;
            /// <summary>
            /// The empty
            /// </summary>
            public string WeaponSheet = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string ShieldSheet = string.Empty;
            /// <summary>
            /// The cast timer
            /// </summary>
            public float CastTimer;
            /// <summary>
            /// The prev attack windup
            /// </summary>
            public float PrevAttackWindup;
            /// <summary>
            /// The fx timer
            /// </summary>
            public float FxTimer;
            /// <summary>
            /// The status fx timer
            /// </summary>
            public float StatusFxTimer;

            /// <summary>
            /// Gets the value of the transform
            /// </summary>
            public ref Transform Transform => ref GameObject.Get<Transform>();

            /// <summary>
            /// Gets the value of the sprite
            /// </summary>
            public ref Sprite Sprite => ref GameObject.Get<Sprite>();

            /// <summary>
            /// Creates the scene
            /// </summary>
            /// <param name="scene">The scene</param>
            /// <param name="context">The context</param>
            /// <param name="sheet">The sheet</param>
            /// <param name="clipName">The clip name</param>
            /// <param name="clip">The clip</param>
            /// <param name="position">The position</param>
            /// <param name="scaleX">The scale</param>
            /// <param name="scaleY">The scale</param>
            /// <param name="depth">The depth</param>
            /// <returns>The animated</returns>
            public static AnimatedView Create(Scene scene, Context context, string sheet, string clipName,
                SpriteAnimationClip clip, Vector2F position, float scaleX, float scaleY, int depth)
            {
                GameObject gameObject = scene.Create<Transform, Sprite>(
                    new Transform(position, 0f, new Vector2F(scaleX, scaleY)),
                    new Sprite(context, sheet, depth));
                AnimatedView animated = new AnimatedView
                {
                    GameObject = gameObject,
                    SheetResource = sheet,
                    ClipName = clipName
                };
                animated.Player.Play(clip, true);
                animated.Apply();
                return animated;
            }

            /// <summary>
            /// Plays the clip using the specified clip
            /// </summary>
            /// <param name="clip">The clip</param>
            /// <param name="restart">The restart</param>
            public void PlayClip(SpriteAnimationClip clip, bool restart)
            {
                if (clip == null)
                {
                    return;
                }

                if (!restart && ClipName == clip.Name && Player.HasClip)
                {
                    if (Player.Clip != null && Player.Clip.StartFrame == clip.StartFrame &&
                        Player.Clip.Columns == clip.Columns && Player.Clip.Rows == clip.Rows)
                    {
                        return;
                    }

                    if (Player.ReplaceClip(clip))
                    {
                        ClipName = clip.Name;
                        Apply();
                    }

                    return;
                }

                if (Player.Play(clip, true))
                {
                    ClipName = clip.Name;
                    Apply();
                }
            }

            /// <summary>
            /// Updates the dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public void Update(float dt)
            {
                Player.Update(dt);
                Apply();
            }

            /// <summary>
            /// Applies this instance
            /// </summary>
            public void Apply()
            {
                ref Sprite sprite = ref GameObject.Get<Sprite>();
                Player.Apply(ref sprite);
            }
        }

        /// <summary>Attached looping effect (smoke, fire, status, carry bundle, aura).</summary>
        private sealed class AttachedEffect
        {
            /// <summary>
            /// The view
            /// </summary>
            public AnimatedView View;
            /// <summary>
            /// The seen serial
            /// </summary>
            public int SeenSerial;
        }

        /// <summary>Active shoreline overlay view with its base position and refraction phase.</summary>
        private sealed class WaterOverlayView
        {
            /// <summary>
            /// The view
            /// </summary>
            public AnimatedView View;
            /// <summary>
            /// The base position
            /// </summary>
            public Vector2F BasePosition;
            /// <summary>
            /// The phase
            /// </summary>
            public float Phase;
        }

        /// <summary>Persistent rubble metadata streamed into a sprite when near the camera.</summary>
        private struct RubbleEntry
        {
            /// <summary>
            /// The center
            /// </summary>
            public Vector2 Center;
            /// <summary>
            /// The width
            /// </summary>
            public int Width;
            /// <summary>
            /// The height
            /// </summary>
            public int Height;
        }

        /// <summary>Temporary effect or death animation with a lifetime.</summary>
        private sealed class TransientView
        {
            /// <summary>
            /// The view
            /// </summary>
            public AnimatedView View;
            /// <summary>
            /// The duration
            /// </summary>
            public float Duration;
            /// <summary>
            /// The life
            /// </summary>
            public float Life;
        }

        /// <summary>Tracked data of a flying arrow.</summary>
        private sealed class ProjectileView
        {
            /// <summary>
            /// The view
            /// </summary>
            public AnimatedView View;
            /// <summary>
            /// The from
            /// </summary>
            public Vector2 From;
            /// <summary>
            /// The to
            /// </summary>
            public Vector2 To;
            /// <summary>
            /// The duration
            /// </summary>
            public float Duration;
            /// <summary>
            /// The elapsed
            /// </summary>
            public float Elapsed;
            /// <summary>
            /// The trail timer
            /// </summary>
            public float TrailTimer;
            /// <summary>
            /// The torch
            /// </summary>
            public bool Torch;
        }
    }
}
