//  --------------------------------------------------------------------------
//  File:ViewSync.cs
//  Alis Sample RTS - creates, updates and removes the ECS sprite views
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
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Keeps the render scene in sync with the simulation: one pooled sprite GameObject per
    ///     unit, building, resource node and corpse, plus short lived projectiles and rubble.
    ///     Must be called outside the scene update cycle (from OnBeforeDraw) so structural
    ///     changes are applied immediately and visible in the same frame.
    /// </summary>
    public sealed class ViewSync
    {
        /// <summary>World sprites are drawn at their native pixel size: 32 px of art equals one tile.</summary>
        public const float SpriteScale = 1.0f;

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
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _unitViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _buildingViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, bool> _buildingSpriteComplete = new Dictionary<int, bool>();
        private readonly Dictionary<int, string> _buildingSpriteName = new Dictionary<int, string>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _nodeViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _corpseViews = new Dictionary<int, GameObject>();
        /// <summary>
        /// The projectile view
        /// </summary>
        private readonly List<ProjectileView> _projectiles = new List<ProjectileView>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly List<GameObject> _rubble = new List<GameObject>();
        /// <summary>
        /// The game object
        /// </summary>
        private readonly List<GameObject> _terrainViews = new List<GameObject>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _staleIds = new List<int>();

        /// <summary>
        /// The world
        /// </summary>
        private SimWorld _world;
        /// <summary>
        /// The map height
        /// </summary>
        private float _mapHeight;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;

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

        /// <summary>Binds a new simulation world, deleting every view of the previous one.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="mapHeight">Map height in tiles for the simulation to engine Y conversion.</param>
        public void Bind(SimWorld world, float mapHeight)
        {
            ClearAll();
            _world = world;
            _mapHeight = mapHeight;
            _time = 0f;
            CreateTerrainViews();
        }

        /// <summary>Creates one sprite per 8x8 chunk of pre-rendered terrain.</summary>
        private void CreateTerrainViews()
        {
            if (_world?.MissionDef?.Map == null)
            {
                return;
            }

            MapDef map = _world.MissionDef.Map;
            int chunk = Math.Max(1, map.ChunkSize);
            int columns = map.Width / chunk;
            int rows = map.Height / chunk;
            int index = 0;
            for (int cr = 0; cr < rows; cr++)
            {
                for (int cc = 0; cc < columns; cc++)
                {
                    float centerX = cc * chunk + chunk * 0.5f;
                    float centerY = cr * chunk + chunk * 0.5f;
                    GameObject view = _scene.Create<Transform, Sprite>(
                        new Transform(new Vector2F(centerX, _mapHeight - centerY), 0f, new Vector2F(SpriteScale, SpriteScale)),
                        new Sprite(_context, $"chunk_r{cr}_c{cc}.bmp", -100000 + index));
                    _terrainViews.Add(view);
                    index++;
                }
            }
        }

        /// <summary>Deletes every view entity and clears all tracking collections.</summary>
        public void ClearAll()
        {
            foreach (GameObject go in _unitViews.Values) DeleteView(go);
            foreach (GameObject go in _buildingViews.Values) DeleteView(go);
            foreach (GameObject go in _nodeViews.Values) DeleteView(go);
            foreach (GameObject go in _corpseViews.Values) DeleteView(go);
            foreach (ProjectileView projectile in _projectiles) DeleteView(projectile.View);
            foreach (GameObject go in _rubble) DeleteView(go);
            foreach (GameObject go in _terrainViews) DeleteView(go);
            _unitViews.Clear();
            _buildingViews.Clear();
            _buildingSpriteComplete.Clear();
            _buildingSpriteName.Clear();
            _nodeViews.Clear();
            _corpseViews.Clear();
            _projectiles.Clear();
            _rubble.Clear();
            _terrainViews.Clear();
            _staleIds.Clear();
        }

        /// <summary>Registers a ranged attack so a visual arrow flies between the two points.</summary>
        /// <param name="from">Origin in simulation coordinates.</param>
        /// <param name="to">Target in simulation coordinates.</param>
        public void AddProjectile(Vector2 from, Vector2 to)
        {
            if (_projectiles.Count > 150 || Vector2.DistanceSquared(from, to) < 0.25f)
            {
                return;
            }

            float distance = Vector2.Distance(from, to);
            float duration = Math.Clamp(distance * 0.035f, 0.08f, 0.45f);
            GameObject view = _scene.Create<Transform, Sprite>(
                new Transform(new Vector2F(from.X, _mapHeight - from.Y + 0.3f), 0f, new Vector2F(SpriteScale, SpriteScale)),
                new Sprite(_context, "p_flecha.bmp", 60000));
            _projectiles.Add(new ProjectileView { View = view, From = from, To = to, Duration = duration });
        }

        /// <summary>Adds a permanent rubble sprite where a building was destroyed.</summary>
        /// <param name="center">Building centre in simulation coordinates.</param>
        /// <param name="width">Footprint width in tiles.</param>
        /// <param name="height">Footprint height in tiles.</param>
        public void AddRubble(Vector2 center, int width, int height)
        {
            GameObject view = _scene.Create<Transform, Sprite>(
                new Transform(new Vector2F(center.X, _mapHeight - center.Y), 0f, new Vector2F(SpriteScale * width * 0.9f, SpriteScale * height * 0.9f)),
                new Sprite(_context, "p_rubble.bmp", (int) (center.Y * 100f) - 4));
            _rubble.Add(view);
        }

        /// <summary>Synchronizes every view with the current simulation state.</summary>
        /// <param name="dt">Real frame time in seconds, used only for visual projectiles.</param>
        public void Sync(float dt)
        {
            if (_world == null)
            {
                return;
            }

            _time += dt;
            SyncUnits();
            SyncBuildings();
            SyncNodes();
            SyncCorpses();
            SyncProjectiles(dt);
        }

        /// <summary>
        /// Syncs the units
        /// </summary>
        private void SyncUnits()
        {
            int humanId = _world.HumanPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _unitViews)
            {
                if (!_world.UnitsById.TryGetValue(pair.Key, out Unit unit) || unit.IsDead ||
                    (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                DeleteView(_unitViews[_staleIds[i]]);
                _unitViews.Remove(_staleIds[i]);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                Unit unit = _world.Units[i];
                if (unit.IsDead || (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)))
                {
                    continue;
                }

                if (!_unitViews.TryGetValue(unit.Id, out GameObject view))
                {
                    view = _scene.Create<Transform, Sprite>(
                        new Transform(new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y), 0f, new Vector2F(SpriteScale, SpriteScale)),
                        new Sprite(_context, unit.Def.Sprite, (int) (unit.Pos.Y * 100f)));
                    _unitViews[unit.Id] = view;
                }

                ref Transform transform = ref view.Get<Transform>();
                float bob = unit.State == UnitState.Moving ? MathF.Sin(unit.AnimPhase * 14f) * 0.035f : 0f;
                float attackLunge = unit.AttackWindup > 0f ? MathF.Sin(unit.AttackWindup * 11f) * 0.06f : 0f;
                Vector2 forward = new Vector2(MathF.Cos(unit.Facing), MathF.Sin(unit.Facing));
                transform.Position = new Vector2F(unit.Pos.X + forward.X * attackLunge, _mapHeight - unit.Pos.Y + bob - forward.Y * attackLunge);
                float flip = MathF.Cos(unit.Facing) < -0.05f ? -1f : 1f;
                transform.Scale = new Vector2F(SpriteScale * flip, SpriteScale);
                ref Sprite sprite = ref view.Get<Sprite>();
                sprite.Depth = (int) (unit.Pos.Y * 100f);
            }
        }

        /// <summary>
        /// Syncs the buildings
        /// </summary>
        private void SyncBuildings()
        {
            int humanId = _world.HumanPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _buildingViews)
            {
                if (!_world.BuildingsById.TryGetValue(pair.Key, out Building building) || building.IsDead ||
                    (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                DeleteView(_buildingViews[_staleIds[i]]);
                _buildingViews.Remove(_staleIds[i]);
                _buildingSpriteComplete.Remove(_staleIds[i]);
                _buildingSpriteName.Remove(_staleIds[i]);
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                Building building = _world.Buildings[i];
                if (building.IsDead || (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)))
                {
                    continue;
                }

                if (!_buildingViews.TryGetValue(building.Id, out GameObject view))
                {
                    string spriteName = building.Complete ? "b_" + building.DefId + ".bmp" : "p_obra.bmp";
                    Vector2F scale = building.Complete
                        ? new Vector2F(SpriteScale, SpriteScale)
                        : new Vector2F(SpriteScale * building.Width * 0.5f, SpriteScale * building.Height * 0.5f);
                    view = _scene.Create<Transform, Sprite>(
                        new Transform(new Vector2F(building.Center.X, _mapHeight - building.Center.Y), 0f, scale),
                        new Sprite(_context, spriteName, (int) ((building.Row + building.Height) * 100f) - 1));
                    _buildingViews[building.Id] = view;
                    _buildingSpriteComplete[building.Id] = building.Complete;
                    _buildingSpriteName[building.Id] = spriteName;
                }
                else
                {
                    string desiredSprite = building.Complete ? "b_" + building.DefId + ".bmp" : "p_obra.bmp";
                    if (_buildingSpriteComplete[building.Id] != building.Complete ||
                        !_buildingSpriteName.TryGetValue(building.Id, out string currentSprite) || currentSprite != desiredSprite)
                    {
                        // Swap construction/finished/upgraded sprite.
                        _buildingSpriteComplete[building.Id] = building.Complete;
                        _buildingSpriteName[building.Id] = desiredSprite;
                        view.Remove<Sprite>();
                        view.Add(new Sprite(_context, desiredSprite, (int) ((building.Row + building.Height) * 100f) - 1));
                    }
                }

                ref Transform transform = ref view.Get<Transform>();
                transform.Position = new Vector2F(building.Center.X, _mapHeight - building.Center.Y);
                transform.Scale = building.Complete
                    ? new Vector2F(SpriteScale, SpriteScale)
                    : new Vector2F(SpriteScale * building.Width * 0.5f, SpriteScale * building.Height * 0.5f);
            }
        }

        /// <summary>
        /// Syncs the nodes
        /// </summary>
        private void SyncNodes()
        {
            int humanId = _world.HumanPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _nodeViews)
            {
                if (!_world.NodesById.TryGetValue(pair.Key, out ResourceNode node) || node.Depleted || node.Covered ||
                    (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)))
                {
                    _staleIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleIds.Count; i++)
            {
                DeleteView(_nodeViews[_staleIds[i]]);
                _nodeViews.Remove(_staleIds[i]);
            }

            for (int i = 0; i < _world.Nodes.Count; i++)
            {
                ResourceNode node = _world.Nodes[i];
                if (node.Depleted || node.Covered || _nodeViews.ContainsKey(node.Id) ||
                    (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)))
                {
                    continue;
                }

                string spriteName = node.IsGold ? "p_oro.bmp" : node.IsHunt ? "p_caza.bmp" : "p_arbol.bmp";
                GameObject view = _scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(node.Center.X, _mapHeight - node.Center.Y), 0f, new Vector2F(SpriteScale, SpriteScale)),
                    new Sprite(_context, spriteName, (int) ((node.Row + 0.98f) * 100f)));
                _nodeViews[node.Id] = view;
            }
        }

        /// <summary>
        /// Syncs the corpses
        /// </summary>
        private void SyncCorpses()
        {
            _staleIds.Clear();
            foreach (KeyValuePair<int, GameObject> pair in _corpseViews)
            {
                if (!_world.CorpsesById.TryGetValue(pair.Key, out Corpse corpse) || corpse.Removed)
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
                if (corpse.Removed || _corpseViews.ContainsKey(corpse.Id))
                {
                    continue;
                }

                GameObject view = _scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(corpse.Pos.X, _mapHeight - corpse.Pos.Y), 0f, new Vector2F(SpriteScale, SpriteScale)),
                    new Sprite(_context, "p_cadaver.bmp", (int) (corpse.Pos.Y * 100f) - 3));
                _corpseViews[corpse.Id] = view;
            }
        }

        /// <summary>
        /// Syncs the projectiles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void SyncProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileView projectile = _projectiles[i];
                projectile.Elapsed += dt;
                float t = projectile.Duration <= 0f ? 1f : Math.Clamp(projectile.Elapsed / projectile.Duration, 0f, 1f);
                if (t >= 1f)
                {
                    DeleteView(projectile.View);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                Vector2 position = Vector2.Lerp(projectile.From, projectile.To, t);
                ref Transform transform = ref projectile.View.Get<Transform>();
                transform.Position = new Vector2F(position.X, _mapHeight - position.Y + 0.35f);
                float angle = MathF.Atan2(-(projectile.To.Y - projectile.From.Y), projectile.To.X - projectile.From.X) * (180f / MathF.PI);
                transform.Rotation = angle;
            }
        }

        /// <summary>
        /// Deletes the view using the specified view
        /// </summary>
        /// <param name="view">The view</param>
        private void DeleteView(GameObject view)
        {
            if (!view.IsNull && view.IsAlive)
            {
                view.Delete();
            }
        }

        /// <summary>Tracked data of a flying arrow.</summary>
        private sealed class ProjectileView
        {
            /// <summary>
            /// The view
            /// </summary>
            public GameObject View;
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
        }
    }
}
