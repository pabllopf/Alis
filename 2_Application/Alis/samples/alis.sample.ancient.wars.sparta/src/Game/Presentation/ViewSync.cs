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

        private const int MaxTransientEffects = 72;

        private readonly Context _context;
        private readonly Scene _scene;
        private readonly GameDatabase _database;

        private readonly Dictionary<int, AnimatedView> _unitViews = new Dictionary<int, AnimatedView>();
        private readonly Dictionary<int, AnimatedView> _buildingViews = new Dictionary<int, AnimatedView>();
        private readonly Dictionary<int, string> _buildingSpriteName = new Dictionary<int, string>();
        private readonly Dictionary<int, AnimatedView> _nodeViews = new Dictionary<int, AnimatedView>();
        private readonly Dictionary<int, GameObject> _corpseViews = new Dictionary<int, GameObject>();
        private readonly List<ProjectileView> _projectiles = new List<ProjectileView>();
        private readonly List<TransientView> _transientViews = new List<TransientView>();
        private readonly Dictionary<string, AttachedEffect> _attachedEffects = new Dictionary<string, AttachedEffect>(StringComparer.Ordinal);
        private readonly List<string> _staleAttachmentKeys = new List<string>();
        private readonly List<GameObject> _rubble = new List<GameObject>();
        private readonly List<GameObject> _terrainViews = new List<GameObject>();
        private readonly List<AnimatedView> _waterViews = new List<AnimatedView>();
        private readonly List<Vector2F> _waterBasePositions = new List<Vector2F>();
        private readonly List<int> _staleIds = new List<int>();
        private readonly ParticleEffects _particles = new ParticleEffects();

        private SimWorld _world;
        private float _mapHeight;
        private int _attachmentSerial;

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

        /// <summary>Shadow quality: "low" disables ground shadows, "medium" softens them, "high" is full.</summary>
        public string ShadowsQuality { get; set; } = "high";

        /// <summary>True to render animated water reflection overlays.</summary>
        public bool WaterReflections { get; set; } = true;

        /// <summary>True to animate shoreline refraction sway on water overlays.</summary>
        public bool WaterRefraction { get; set; } = true;

        /// <summary>Number of animated shoreline water overlays created for the bound map.</summary>
        public int WaterViewCount => _waterViews.Count;

        /// <summary>Number of ground shadows queued during the last sync.</summary>
        public int LastShadowCount { get; private set; }

        /// <summary>True when the first shore water overlay is currently rendered (diagnostics/tests).</summary>
        public bool FirstWaterOverlayVisible
        {
            get
            {
                if (_waterViews.Count == 0)
                {
                    return false;
                }

                ref Transform transform = ref _waterViews[0].Transform;
                return transform.Scale.X > 0.01f && transform.Scale.Y > 0.01f;
            }
        }

        /// <summary>Rotation in degrees applied to the first water overlay by refraction sway.</summary>
        public float FirstWaterOverlayRotation => _waterViews.Count > 0 ? _waterViews[0].Transform.Rotation : 0f;

        /// <summary>Binds a new simulation world, deleting every view of the previous one.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="mapHeight">Map height in tiles for the simulation to engine Y conversion.</param>
        public void Bind(SimWorld world, float mapHeight)
        {
            ClearAll();
            _world = world;
            _mapHeight = mapHeight;
            _particles.Bind(mapHeight);
            CreateTerrainViews();
            CreateWaterViews();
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
            int columns = (map.Width + chunk - 1) / chunk;
            int rows = (map.Height + chunk - 1) / chunk;
            string mapId = string.IsNullOrWhiteSpace(map.MapId) ? "mountain_pass" : map.MapId;
            int index = 0;
            for (int cr = 0; cr < rows; cr++)
            {
                for (int cc = 0; cc < columns; cc++)
                {
                    float centerX = cc * chunk + chunk * 0.5f;
                    float centerY = cr * chunk + chunk * 0.5f;
                    GameObject view = _scene.Create<Transform, Sprite>(
                        new Transform(new Vector2F(centerX, _mapHeight - centerY), 0f, new Vector2F(SpriteScale, SpriteScale)),
                        new Sprite(_context, $"chunk_{mapId}_r{cr}_c{cc}.bmp", -100000 + index));
                    _terrainViews.Add(view);
                    index++;
                }
            }
        }

        /// <summary>Creates animated ripple overlays on shoreline water cells for living terrain.</summary>
        private void CreateWaterViews()
        {
            if (_world?.Map == null)
            {
                return;
            }

            SpriteAnimationClip clip = AnimationLibrary.Ambient("p_water_sheet.bmp");
            int width = _world.Map.Width;
            int height = _world.Map.Height;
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

                    float centerX = col + 0.5f;
                    float centerY = row + 0.5f;
                    Vector2F waterPos = new Vector2F(centerX, _mapHeight - centerY);
                    AnimatedView view = AnimatedView.Create(_scene, _context, clip.Resource, clip.Name, clip,
                        waterPos, 1f, 1f, -90000 + row * width + col);
                    _waterViews.Add(view);
                    _waterBasePositions.Add(waterPos);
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
            foreach (GameObject go in _rubble) DeleteView(go);
            foreach (GameObject go in _terrainViews) DeleteView(go);
            foreach (AnimatedView water in _waterViews) DeleteView(water.GameObject);
            _waterBasePositions.Clear();
            _unitViews.Clear();
            _buildingViews.Clear();
            _buildingSpriteName.Clear();
            _nodeViews.Clear();
            _corpseViews.Clear();
            _projectiles.Clear();
            _transientViews.Clear();
            _attachedEffects.Clear();
            _staleAttachmentKeys.Clear();
            _rubble.Clear();
            _terrainViews.Clear();
            _waterViews.Clear();
            _staleIds.Clear();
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
            if (_projectiles.Count > 150 || Vector2.DistanceSquared(from, to) < 0.25f)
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
            GameObject view = _scene.Create<Transform, Sprite>(
                new Transform(new Vector2F(center.X, _mapHeight - center.Y), 0f, new Vector2F(SpriteScale * width * 0.9f, SpriteScale * height * 0.9f)),
                new Sprite(_context, "p_rubble.bmp", (int) (center.Y * 100f) - 4));
            _rubble.Add(view);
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
            if (_world == null || _transientViews.Count >= MaxTransientEffects)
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
            _particles.EmitDust(simPosition, count);
        }

        /// <summary>Emits weapon impact particles at a melee or siege hit.</summary>
        /// <param name="simPosition">Impact position in simulation coordinates.</param>
        /// <param name="damageType">Damage type (slash, pierce, blunt or fire).</param>
        /// <param name="targetBuilding">True when the hit target is a building.</param>
        /// <param name="heavy">True for heavy impacts (siege, elephants or rams).</param>
        public void AddAttackParticles(Vector2 simPosition, string damageType, bool targetBuilding, bool heavy = false)
        {
            _particles.EmitMeleeImpact(simPosition, damageType ?? string.Empty, targetBuilding, heavy);
        }

        /// <summary>Emits a large dust, debris, spark or fire burst for an area effect.</summary>
        /// <param name="simPosition">Centre in simulation coordinates.</param>
        /// <param name="radius">Area radius in tiles.</param>
        /// <param name="fire">True for fire/orb effects, false for stone and dust.</param>
        public void AddAreaParticles(Vector2 simPosition, float radius, bool fire = false)
        {
            _particles.EmitAreaImpact(simPosition, radius, fire);
        }

        /// <summary>Adds dust, impact and smoke bursts where a building collapsed.</summary>
        /// <param name="center">Building centre in simulation coordinates.</param>
        /// <param name="width">Footprint width in tiles.</param>
        /// <param name="height">Footprint height in tiles.</param>
        public void AddBuildingCollapse(Vector2 center, int width, int height)
        {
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
            if (ParticlesEnabled)
            {
                _particles.SetWind(_world.WindX, _world.WindY);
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

        /// <summary>Syncs and animates unit views, spawns death/work/attack effects and attachments.</summary>
        private void SyncUnits(float dt)
        {
            int humanId = _world.LocalPlayerId;
            _staleIds.Clear();
            foreach (KeyValuePair<int, AnimatedView> pair in _unitViews)
            {
                if (!_world.UnitsById.TryGetValue(pair.Key, out Unit unit) || unit.IsDead ||
                    unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 ||
                    (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)))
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
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 ||
                    (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)))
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
                if (!_world.BuildingsById.TryGetValue(pair.Key, out Building building) || building.IsDead ||
                    (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)))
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
                if (building.IsDead || (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)))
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
                if (!_world.NodesById.TryGetValue(pair.Key, out ResourceNode node) || node.Depleted || node.Covered ||
                    (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)))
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
                if (node.Depleted || node.Covered || (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)))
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

        /// <summary>Advances animated shoreline water overlays and applies reflection/refraction settings.</summary>
        private void SyncWater(float dt)
        {
            for (int i = 0; i < _waterViews.Count; i++)
            {
                AnimatedView water = _waterViews[i];
                ref Transform transform = ref water.Transform;
                if (!WaterReflections)
                {
                    transform.Scale = new Vector2F(0f, 0f);
                    continue;
                }

                water.Update(dt);
                Vector2F basePos = i < _waterBasePositions.Count ? _waterBasePositions[i] : transform.Position;
                if (WaterRefraction)
                {
                    float phase = i * 0.73f + _world.Time * 1.4f;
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
            foreach (AnimatedView view in _unitViews.Values)
            {
                InvalidateSprite(view.GameObject);
                if (view.WeaponOverlay != null) InvalidateSprite(view.WeaponOverlay.GameObject);
                if (view.ShieldOverlay != null) InvalidateSprite(view.ShieldOverlay.GameObject);
            }

            foreach (AnimatedView view in _buildingViews.Values) InvalidateSprite(view.GameObject);
            foreach (AnimatedView view in _nodeViews.Values) InvalidateSprite(view.GameObject);
            foreach (AnimatedView view in _waterViews) InvalidateSprite(view.GameObject);
            foreach (TransientView transient in _transientViews) InvalidateSprite(transient.View.GameObject);
            foreach (AttachedEffect attached in _attachedEffects.Values) InvalidateSprite(attached.View.GameObject);
            foreach (ProjectileView projectile in _projectiles) InvalidateSprite(projectile.View.GameObject);
            foreach (GameObject go in _corpseViews.Values) InvalidateSprite(go);
            foreach (GameObject go in _terrainViews) InvalidateSprite(go);
            foreach (GameObject go in _rubble) InvalidateSprite(go);
        }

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
            if (_world == null || _transientViews.Count >= MaxTransientEffects || string.IsNullOrEmpty(defId))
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

            float opacityScale = medium ? 0.72f : 1f;
            int humanId = _world.LocalPlayerId;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                Unit unit = _world.Units[i];
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || unit.Def == null || unit.Def.IsNaval ||
                    (humanId >= 0 && unit.OwnerId != humanId && !_world.IsUnitVisibleTo(unit, humanId)))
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

                float baseShadow = UnitBaseVisualScale(unit.Def);
                width *= baseShadow;
                height *= baseShadow;
                if (unit.HasSlotIndicator)
                {
                    float loadShadow = 1f + 0.12f * unit.SlotLoadFraction;
                    width *= loadShadow;
                    height *= loadShadow;
                }

                _context.WorldEffects.Shadow(new Vector2F(unit.Pos.X, _mapHeight - unit.Pos.Y - 0.3f), width, height,
                    0f, opacity * opacityScale, 0.92f, null, (int) (unit.Pos.Y * 100f) - 8);
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                Building building = _world.Buildings[i];
                if (building.IsDead || (humanId >= 0 && building.OwnerId != humanId && !_world.IsBuildingVisibleTo(building, humanId)))
                {
                    continue;
                }

                float width = MathF.Max(0.9f, building.Width * 1.08f);
                float height = MathF.Max(0.4f, building.Height * 0.58f);
                _context.WorldEffects.Shadow(new Vector2F(building.Center.X, _mapHeight - (building.Center.Y + building.Height * 0.36f)),
                    width, height, 0f, 0.46f * opacityScale, 0.95f, null, (int) ((building.Row + building.Height) * 100f) - 6);
            }

            for (int i = 0; i < _world.Nodes.Count; i++)
            {
                ResourceNode node = _world.Nodes[i];
                if (node.Depleted || node.Covered || (humanId >= 0 && !_world.IsCellExploredTo(humanId, node.Col, node.Row)))
                {
                    continue;
                }

                float width = node.IsGold ? 0.52f : node.IsHunt ? AnimalSpecies.Resolve(node.Species).ShadowWidth : 0.66f;
                float height = node.IsGold ? 0.2f : node.IsHunt ? AnimalSpecies.Resolve(node.Species).ShadowHeight : 0.24f;
                _context.WorldEffects.Shadow(new Vector2F(node.Center.X, _mapHeight - node.Center.Y - (node.IsHunt ? 0.36f : 0.35f)), width, height,
                    0f, 0.32f * opacityScale, 0.92f, null, (int) ((node.Row + 0.98f) * 100f) - 8);
            }

            if (high)
            {
                for (int i = 0; i < _world.Corpses.Count; i++)
                {
                    Corpse corpse = _world.Corpses[i];
                    if (corpse.Removed)
                    {
                        continue;
                    }

                    _context.WorldEffects.Shadow(new Vector2F(corpse.Pos.X, _mapHeight - corpse.Pos.Y - 0.18f), 0.52f, 0.18f,
                        0f, 0.24f, 0.9f, null, (int) (corpse.Pos.Y * 100f) - 5);
                }
            }

            LastShadowCount = _context.WorldEffects.Shadows.Count - before;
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
            public GameObject GameObject;
            public readonly SpriteAnimationPlayer Player = new SpriteAnimationPlayer();
            public string SheetResource = string.Empty;
            public string ClipName = string.Empty;
            public AnimatedView WeaponOverlay;
            public AnimatedView ShieldOverlay;
            public string WeaponSheet = string.Empty;
            public string ShieldSheet = string.Empty;
            public float CastTimer;
            public float PrevAttackWindup;
            public float FxTimer;
            public float StatusFxTimer;

            public ref Transform Transform => ref GameObject.Get<Transform>();

            public ref Sprite Sprite => ref GameObject.Get<Sprite>();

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

            public void Update(float dt)
            {
                Player.Update(dt);
                Apply();
            }

            public void Apply()
            {
                ref Sprite sprite = ref GameObject.Get<Sprite>();
                Player.Apply(ref sprite);
            }
        }

        /// <summary>Attached looping effect (smoke, fire, status, carry bundle, aura).</summary>
        private sealed class AttachedEffect
        {
            public AnimatedView View;
            public int SeenSerial;
        }

        /// <summary>Temporary effect or death animation with a lifetime.</summary>
        private sealed class TransientView
        {
            public AnimatedView View;
            public float Duration;
            public float Life;
        }

        /// <summary>Tracked data of a flying arrow.</summary>
        private sealed class ProjectileView
        {
            public AnimatedView View;
            public Vector2 From;
            public Vector2 To;
            public float Duration;
            public float Elapsed;
            public float TrailTimer;
            public bool Torch;
        }
    }
}
