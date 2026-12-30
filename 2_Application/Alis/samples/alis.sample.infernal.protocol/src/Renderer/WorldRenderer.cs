// --------------------------------------------------------------------------
//  File: WorldRenderer.cs
//  Alis: INFERNAL PROTOCOL - layered 2.5D world renderer: floor/ceiling, walls, billboards, lights and numbers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The world renderer class
    /// </summary>
    public sealed class WorldRenderer
    {
        /// <summary>
        /// The lighting renderer
        /// </summary>
        private readonly LightingRenderer _lighting = new LightingRenderer();
        /// <summary>
        /// The floor renderer
        /// </summary>
        private readonly FloorCeilingRenderer _floorRenderer;
        /// <summary>
        /// The wall renderer
        /// </summary>
        private readonly WallRenderer _wallRenderer;
        /// <summary>
        /// The billboard renderer
        /// </summary>
        private readonly BillboardRenderer _billboardRenderer = new BillboardRenderer();
        /// <summary>
        /// The billboard item
        /// </summary>
        private readonly List<BillboardItem> _items = new List<BillboardItem>(256);
        /// <summary>
        /// The ray column count
        /// </summary>
        private readonly float[] _wallDepth = new float[GameConfig.RayColumnCount];
        /// <summary>
        /// The active game
        /// </summary>
        private InfernalGame _activeGame;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorldRenderer"/> class
        /// </summary>
        public WorldRenderer()
        {
            _floorRenderer = new FloorCeilingRenderer(_lighting);
            _wallRenderer = new WallRenderer(_lighting);
        }

        /// <summary>
        /// Gets the value of the lighting
        /// </summary>
        public LightingRenderer Lighting => _lighting;
        /// <summary>
        /// Gets the value of the wall depth
        /// </summary>
        public float[] WallDepth => _wallDepth;
        /// <summary>
        /// Gets or sets the value of the last billboard count
        /// </summary>
        public int LastBillboardCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last occluded column count
        /// </summary>
        public int LastOccludedColumnCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last floor band count
        /// </summary>
        public int LastFloorBandCount { get; private set; }

        /// <summary>
        /// Renders the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="game">The game</param>
        /// <param name="resolve">The resolve</param>
        public void Render(UiBatch ui, InfernalGame game, Func<string, Image> resolve)
        {
            if (ui == null || game == null || game.Level == null || game.Map == null || game.Player == null || resolve == null) return;
            Image white = resolve("Effects/white.bmp");
            if (white == null) return;
            PlayerController player = game.Player;
            _activeGame = game;
            WorldMap map = game.Map;
            _floorRenderer.Render(ui, game, white, resolve);
            LastFloorBandCount = (int)(GameConfig.DesignHeight / 4f);
            _wallRenderer.Render(ui, game, resolve, _wallDepth);
            LastOccludedColumnCount = 0;
            for (int i = 0; i < _wallDepth.Length; i++) if (_wallDepth[i] < 1000f) LastOccludedColumnCount++;
            _items.Clear();
            int key = 0;

            // World lights as soft additive-looking glow billboards.
            for (int i = 0; i < map.Lights.Count; i++)
            {
                LightSource l = map.Lights[i];
                if (l == null || !l.Active || !l.ShowGlow) continue;
                float intensity = l.Intensity;
                if (l.Flicker)
                {
                    intensity *= 0.78f + 0.22f * (float)Math.Sin(game.Time * 9.4f + l.Phase) *
                        (0.7f + 0.3f * (float)Math.Sin(game.Time * 23.1f + l.Phase * 1.7f));
                }

                AddGlow(player, l.Position, l.Z, l.Radius * 1.35f, new Color32((int)(l.R * 255f), (int)(l.G * 255f), (int)(l.B * 255f)), intensity * 0.30f, key++);
            }

            if (game.Effects != null && game.Effects.Lighting != null)
            {
                var dynamicLights = game.Effects.Lighting.DynamicLights;
                for (int i = 0; i < dynamicLights.Count; i++)
                {
                    DynamicLight dl = dynamicLights[i];
                    if (!dl.Active || dl.Light == null) continue;
                    AddGlow(player, dl.Light.Position, dl.Light.Z, dl.Light.Radius, new Color32((int)(dl.Light.R * 255f), (int)(dl.Light.G * 255f), (int)(dl.Light.B * 255f)), dl.Light.Intensity * 0.33f, key++);
                }
            }

            // Props, secrets, traversals and portal.
            for (int i = 0; i < map.Features.Count; i++)
            {
                WorldFeature f = map.Features[i];
                if (!f.Active) continue;
                switch (f.Kind)
                {
                    case WorldFeatureKind.Prop:
                    {
                        Color tint = SpriteTint(game, f.Position, f.Z + f.Height * 0.5f, 2f);
                        AddSpriteFit(player, resolve, f.Position, f.Z, f.Width, f.Height, f.SpriteResource, tint, 1f, key++);
                        break;
                    }
                    case WorldFeatureKind.Platform:
                    {
                        Color tint = SpriteTint(game, f.Position, 0.4f, 1.5f);
                        AddSprite(player, resolve, f.Position, 0.02f, f.Width, 0.42f, "Effects/prop_crate.bmp", 0, 0, 0, 0, new Color((int)(tint.R * 0.85f), (int)(tint.G * 0.85f), (int)(tint.B * 0.9f), 255), 1f, key++);
                        break;
                    }
                    case WorldFeatureKind.JumpPad:
                    {
                        float pulse = 0.65f + 0.35f * (float)Math.Sin(game.Time * 5.5f + f.Id);
                        AddCenteredGlow(player, f.Position, 0.35f, 1.3f, 1.3f, new Color32(80, 220, 255), 0.42f * pulse, key++);
                        AddSprite(player, resolve, f.Position, 0.05f, 0.7f, 0.22f, "Effects/prop_core.bmp", 0, 0, 0, 0, new Color(160, 235, 255, 235), 1f, key++);
                        break;
                    }
                    case WorldFeatureKind.GrapplePoint:
                    {
                        float pulse = 0.6f + 0.4f * (float)Math.Sin(game.Time * 4.2f + f.Id);
                        AddCenteredGlow(player, f.Position, f.Z, 0.7f, 0.7f, new Color32(255, 204, 90), 0.55f * pulse, key++);
                        AddSprite(player, resolve, f.Position, f.Z - 0.2f, 0.26f, 0.42f, "Effects/prop_torch.bmp", 0, 0, 0, 0, new Color(255, 230, 160, 255), 1f, key++);
                        break;
                    }
                    case WorldFeatureKind.SwingBar:
                    {
                        float pulse = 0.5f + 0.5f * (float)Math.Sin(game.Time * 3.6f + f.Id);
                        AddCenteredGlow(player, f.Position, f.Z, 0.9f, 0.45f, new Color32(120, 225, 255), 0.36f * pulse, key++);
                        break;
                    }
                    case WorldFeatureKind.Secret:
                    {
                        if (f.Collected) break;
                        float bob = 0.28f + (float)Math.Sin(game.Time * 2.7f + f.Id) * 0.08f;
                        AddCenteredGlow(player, f.Position, 0.55f, 1.3f, 1.3f, new Color32(255, 194, 90), 0.30f, key++);
                        AddSpriteFit(player, resolve, f.Position, bob, 0.68f, 0.82f, f.SpriteResource,
                            new Color(255, 244, 214, 255), 1f, key++);
                        break;
                    }
                    case WorldFeatureKind.ExitPortal:
                    {
                        float pulse = 0.7f + 0.3f * (float)Math.Sin(game.Time * 4.5f);
                        if (f.Active) AddCenteredGlow(player, f.Position, 1.2f, 4.6f, 4.6f, new Color32(255, 110, 42), 0.40f * pulse, key++);
                        Color tint = f.Active ? new Color(255, 226, 190, 255) : new Color(110, 104, 118, 230);
                        AddSprite(player, resolve, f.Position, 0f, 1.65f, 2.35f, "Effects/prop_core.bmp", 0, 0, 0, 0, tint, f.Active ? 1f : 0.75f, key++);
                        break;
                    }
                }
            }

            // Pickups.
            for (int i = 0; i < map.Pickups.Count; i++)
            {
                PickupEntity p = map.Pickups[i];
                if (!p.Active) continue;
                string resource = p.Kind == PickupKind.Health ? "Effects/pickup_health.bmp" :
                    p.Kind == PickupKind.Armor ? "Effects/pickup_armor.bmp" :
                    p.Kind == PickupKind.Ammo ? "Effects/pickup_ammo.bmp" : "Effects/pickup_fuel.bmp";
                float bob = 0.22f + (float)Math.Sin(game.Time * 3.1f + p.BobPhase) * 0.06f;
                Color32 glowColor = p.Kind == PickupKind.Health ? new Color32(90, 255, 150) :
                    p.Kind == PickupKind.Armor ? new Color32(100, 190, 255) :
                    p.Kind == PickupKind.Ammo ? new Color32(255, 220, 110) : new Color32(255, 150, 72);
                AddCenteredGlow(player, p.Position, 0.45f, 0.95f, 0.95f, glowColor, 0.24f, key++);
                AddSpriteFit(player, resolve, p.Position, MapFloor(map, p.Position) + bob, 0.52f, 0.68f, resource,
                    new Color(255, 250, 238, 255), 1f, key++);
            }

            // Enemies and bosses with multi-directional sprite sheet cells.
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (e.IsDead && e.DeathTimer > 2.1f) continue;
                if (e.SpawnTimer > 0f) continue;
                Image sheet = resolve(e.Sheet);
                if (sheet == null || sheet.Width < 8 || sheet.Height < 8) continue;
                int cellW = sheet.Width / 8;
                int cellH = sheet.Height / 8;
                int col = EnemyOrientationSystem.Column(e.Orientation);
                int row = EnemyAnimation.RowFor(e);
                e.LastRenderedOrientation = e.Orientation;
                e.LastAnimationRow = row;
                float drawWidth = e.Height * cellW / Math.Max(1f, cellH);
                if (!e.IsAlive)
                {
                    DrawEnemyDeath(player, resolve, e, sheet, cellW, cellH, col, drawWidth, key);
                    key += 2;
                    continue;
                }

                float bob = e.Stats != null && e.Stats.Flying ? 0f :
                    (float)Math.Sin(e.AnimTime * (row == EnemyAnimation.RowIdle ? 2.2f : 7.2f) + e.RuntimeId * 0.7f) * 0.022f;
                float drawZ = e.Z + bob;
                AddEnemyShadow(player, e.Position, e.Z + 0.01f, drawWidth, e.Height, key++);
                Color tint = EnemyTint(game, e, out float alpha);
                AddSprite(player, resolve, e.Position, drawZ, drawWidth, e.Height, e.Sheet, col * cellW, row * cellH, cellW, cellH, tint, alpha, key++);
            }

            // Projectiles.
            if (game.Projectiles != null)
            {
                foreach (Projectile p in game.Projectiles.ActiveProjectiles())
                {
                    string resource;
                    float width, height;
                    Color tint = new Color(255, 255, 255, 255);
                    switch (p.Kind)
                    {
                        case ProjectileKind.Plasma: resource = "Effects/plasma_bolt.bmp"; width = 0.68f; height = 0.25f; break;
                        case ProjectileKind.Rocket: resource = "Effects/rocket.bmp"; width = 0.66f; height = 0.36f; break;
                        case ProjectileKind.MicroMissile: resource = "Effects/rocket.bmp"; width = 0.38f; height = 0.22f; break;
                        case ProjectileKind.Ballista: resource = "Effects/plasma_bolt.bmp"; width = 0.85f; height = 0.24f; tint = new Color(160, 220, 255, 255); break;
                        case ProjectileKind.AbyssalCannon: resource = "Effects/fireball.bmp"; width = 1.05f; height = 1.05f; tint = new Color(218, 170, 255, 255); break;
                        case ProjectileKind.Grenade: resource = "Effects/prop_core.bmp"; width = 0.36f; height = 0.36f; tint = new Color(255, 220, 160, 255); break;
                        default:
                            resource = "Effects/fireball.bmp";
                            width = p.ExplosiveRadius >= 1.4f ? 0.78f : 0.46f;
                            height = width;
                            tint = p.Homing ? new Color(180, 200, 255, 255) : new Color(255, 224, 198, 255);
                            break;
                    }

                    if (p.Kind == ProjectileKind.Plasma || p.Kind == ProjectileKind.EnemyFire ||
                        p.Kind == ProjectileKind.AbyssalCannon)
                    {
                        float pulse = 1f + 0.08f * (float)Math.Sin(game.Time * 22f + p.Id * 1.7f);
                        width *= pulse;
                        height *= pulse;
                    }

                    AddSprite(player, resolve, p.Position, p.Z - height * 0.5f, width, height, resource, 0, 0, 0, 0, tint, 1f, key++);
                }
            }

            // World effects and explosions.
            if (game.Effects != null)
            {
                for (int i = 0; i < game.Effects.WorldEffects.Count; i++)
                {
                    WorldEffect fx = game.Effects.WorldEffects[i];
                    if (!fx.Active) continue;
                    float t = GameConfig.Clamp(fx.Age / Math.Max(0.01f, fx.Duration), 0f, 1f);
                    float alpha = 1f - t * 0.85f;
                    float size = fx.Size;
                    Color32 c = fx.Color;
                    Color tint = new Color((int)c.R, (int)c.G, (int)c.B, 255);
                    switch (fx.Kind)
                    {
                        case WorldEffectKind.Explosion:
                        {
                            Image sheet = resolve("Effects/explosion.bmp");
                            if (sheet == null) break;
                            int frameW = Math.Max(1, sheet.Width / 8);
                            int frame = GameConfig.ClampInt((int)(t * 8f), 0, 7);
                            float worldH = Math.Max(1.2f, size * 2.0f);
                            AddSprite(player, resolve, fx.Position, fx.Z - worldH * 0.45f, worldH, worldH, "Effects/explosion.bmp",
                                frame * frameW, 0, frameW, sheet.Height, new Color(255, 255, 255, 255), alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Muzzle:
                        {
                            float worldH = size * 0.95f;
                            AddSprite(player, resolve, fx.Position, fx.Z - worldH * 0.5f, worldH, worldH, "Effects/muzzle_flash.bmp",
                                0, 0, 0, 0, new Color(255, 240, 200, 255), alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Portal:
                        {
                            float h = size * 1.65f;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.1f, size * 1.05f, h, "Effects/glow.bmp",
                                0, 0, 0, 0, tint, alpha * 0.9f, key++);
                            break;
                        }
                        case WorldEffectKind.Spark:
                        {
                            float h = size * 0.95f;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.5f, h, h, "Effects/spark.bmp",
                                0, 0, 0, 0, tint, alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Blood:
                        {
                            float h = size * 0.95f;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.5f, h, h, "Effects/blood.bmp",
                                0, 0, 0, 0, tint, alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Slash:
                        {
                            float w = size * 1.8f;
                            float h = size * 0.85f;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.5f, w, h, "Effects/spark.bmp",
                                0, 0, 0, 0, tint, alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Chainsaw:
                        {
                            float h = size * 1.1f;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.5f, h, h, "Effects/blood.bmp",
                                0, 0, 0, 0, tint, alpha, key++);
                            break;
                        }
                        case WorldEffectKind.Flame:
                        {
                            float h = size;
                            AddSprite(player, resolve, fx.Position, fx.Z - h * 0.5f, h, h, "Effects/fireball.bmp",
                                0, 0, 0, 0, new Color(255, 220, 170, 255), alpha * 0.9f, key++);
                            break;
                        }
                    }
                }
            }

            DepthSorter.SortFarToNear(_items);
            LastBillboardCount = _items.Count;
            _billboardRenderer.Render(ui, _items, _wallDepth, resolve);
            DrawParticles(ui, game, resolve);

            // Enemy health bars (only when center column is not occluded by a wall).
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (!e.IsAlive || e.IsBoss || e.Health >= e.MaxHealth - 0.5f) continue;
                ProjectedBillboard p = ProjectionSystem.ProjectBillboard(player, e.Position, e.Z, e.Width, e.Height);
                if (!p.Visible) continue;
                int col = GameConfig.ClampInt((int)((p.ScreenX + p.Width * 0.5f) / GameConfig.RayColumnWidth), 0, _wallDepth.Length - 1);
                if (p.Depth > _wallDepth[col] + 0.05f) continue;
                float barW = GameConfig.Clamp(p.Width * 0.55f, 26f, 96f);
                float barH = 5f;
                float bx = p.ScreenX + p.Width * 0.5f - barW * 0.5f;
                float by = Math.Max(46f, p.Top - 12f);
                ui.Image(white, bx - 1f, by - 1f, barW + 2f, barH + 2f, new Color(6, 8, 12, 210));
                bool stagger = e.IsStaggered;
                Color fill = stagger ? new Color(255, 206, 86, 240) : new Color(232, 66, 54, 235);
                ui.Image(white, bx, by, barW * e.HealthRatio, barH, fill);
                if (stagger)
                {
                    Color outline = new Color(255, 228, 120, 235);
                    ui.Image(white, bx - 3f, by - 5f, barW + 6f, 2f, outline);
                    ui.Image(white, bx - 3f, by + barH + 3f, barW + 6f, 2f, outline);
                    ui.Image(white, bx - 3f, by - 3f, 2f, barH + 6f, outline);
                    ui.Image(white, bx + barW + 1f, by - 3f, 2f, barH + 6f, outline);
                }
            }

            // Floating damage numbers.
            if (game.Effects != null)
            {
                for (int i = 0; i < game.Effects.FloatingNumbers.Count; i++)
                {
                    FloatingNumber n = game.Effects.FloatingNumbers[i];
                    if (!n.Active) continue;
                    if (!Raycaster.ProjectPoint(player, n.Position, n.Z, out float depth, out float sx, out float sy, out float scale)) continue;
                    if (depth > 26f || sx < 40f || sx > GameConfig.DesignWidth - 40f || sy < 48f || sy > GameConfig.DesignHeight - 140f) continue;
                    float alpha = 1f - GameConfig.Clamp(n.Age / n.Duration, 0f, 1f);
                    Color c = new Color(n.Color.R, n.Color.G, n.Color.B, GameConfig.ClampInt((int)(alpha * 255f), 0, 255));
                    ui.Text(n.Text, sx, sy, c, 0.46f, UiTextAlign.Center);
                    _ = scale;
                }
            }
        }

        /// <summary>
        /// Maps the floor using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="pos">The pos</param>
        /// <returns>The float</returns>
        private static float MapFloor(WorldMap map, Vec2 pos) => map.FloorHeightAt(pos);

        /// <summary>
        /// Draws the enemy death using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="resolve">The resolve</param>
        /// <param name="e">The </param>
        /// <param name="sheet">The sheet</param>
        /// <param name="cellW">The cell</param>
        /// <param name="cellH">The cell</param>
        /// <param name="col">The col</param>
        /// <param name="drawWidth">The draw width</param>
        /// <param name="sortKey">The sort key</param>
        private void DrawEnemyDeath(PlayerController player, Func<string, Image> resolve, Enemy e, Image sheet,
            int cellW, int cellH, int col, float drawWidth, int sortKey)
        {
            float deathTime = e.DeathTimer;
            float puddleAlpha = e.State == EnemyAIState.Dead
                ? GameConfig.Clamp(1f - (deathTime - 1.55f) / 0.55f, 0f, 1f)
                : GameConfig.Clamp(deathTime / 0.2f, 0f, 1f);
            if (puddleAlpha > 0.01f)
            {
                Color puddleTint = new Color(218, 196, 196, 255);
                AddSprite(player, resolve, e.Position, e.Z - e.Height * 0.04f, drawWidth * 1.08f, e.Height * 0.34f, e.Sheet,
                    col * cellW, EnemyAnimation.RowDeath * cellH, cellW, cellH, puddleTint, puddleAlpha, sortKey);
            }

            if (e.State == EnemyAIState.Dying && deathTime < 0.22f)
            {
                float t = GameConfig.Clamp(deathTime / 0.22f, 0f, 1f);
                float collapseHeight = e.Height * (1f - 0.58f * t);
                float collapseWidth = drawWidth * (1f + 0.10f * t);
                Color tint = EnemyTint(_activeGame, e, out _);
                AddSprite(player, resolve, e.Position, e.Z, collapseWidth, collapseHeight, e.Sheet,
                    col * cellW, EnemyAnimation.RowStagger * cellH, cellW, cellH, tint, 1f - t * 0.4f, sortKey + 1);
            }
        }

        /// <summary>
        /// Adds the enemy shadow using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="position">The position</param>
        /// <param name="floorZ">The floor</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="sortKey">The sort key</param>
        private void AddEnemyShadow(PlayerController player, Vec2 position, float floorZ, float width, float height, int sortKey)
        {
            const float shadowHeight = 0.18f;
            ProjectedBillboard p = ProjectionSystem.ProjectBillboard(player, position, floorZ - shadowHeight * 0.5f,
                width * 0.94f, shadowHeight);
            if (!p.Visible) return;
            _items.Add(new BillboardItem
            {
                Depth = p.Depth + 0.01f, SortKey = sortKey, Resource = "Effects/glow.bmp",
                SourceX = 0f, SourceY = 0f, SourceWidth = 128f, SourceHeight = 128f,
                ScreenX = p.ScreenX, Top = p.Top, Width = p.Width, Height = Math.Max(10f, p.Height * 1.45f),
                Tint = new Color(6, 6, 10, 255), Alpha = 0.58f
            });
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="game">The game</param>
        /// <param name="resolve">The resolve</param>
        private void DrawParticles(UiBatch ui, InfernalGame game, Func<string, Image> resolve)
        {
            if (game.Effects == null || game.Effects.Particles == null) return;
            IReadOnlyList<Particle> particles = game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                Color color = p.CurrentColor;
                if (color.A <= 2) continue;
                float size = p.CurrentSize;
                if (size <= 0.35f) continue;
                string resource;
                switch (p.Shape)
                {
                    case ParticleShape.Spark:
                        resource = "Effects/spark.bmp";
                        size *= 1.25f;
                        break;
                    case ParticleShape.Smoke:
                        resource = "Effects/smoke.bmp";
                        size *= 1.45f;
                        break;
                    case ParticleShape.Debris:
                        resource = "Effects/shard.bmp";
                        size *= 1.15f;
                        break;
                    default:
                        resource = "Effects/glow.bmp";
                        size *= 1.65f;
                        break;
                }

                Image image = resolve(resource);
                if (image == null) continue;
                float x = p.Position.X - size * 0.5f;
                float y = p.Position.Y - size * 0.5f;
                if (x + size < 0f || x > GameConfig.DesignWidth || y + size < 0f || y > GameConfig.DesignHeight) continue;
                ui.Image(image, x, y, size, size, color, p.Rotation);
            }
        }

        /// <summary>
        /// Adds the sprite fit using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="resolve">The resolve</param>
        /// <param name="position">The position</param>
        /// <param name="baseZ">The base</param>
        /// <param name="boxWidth">The box width</param>
        /// <param name="boxHeight">The box height</param>
        /// <param name="resource">The resource</param>
        /// <param name="tint">The tint</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="sortKey">The sort key</param>
        private void AddSpriteFit(PlayerController player, Func<string, Image> resolve, Vec2 position, float baseZ,
            float boxWidth, float boxHeight, string resource, Color tint, float alpha, int sortKey)
        {
            if (string.IsNullOrEmpty(resource)) return;
            Image img = resolve(resource);
            if (img == null || img.Width <= 0 || img.Height <= 0) return;
            float aspect = img.Width / (float)img.Height;
            float width = boxWidth;
            float height = boxHeight;
            if (width / Math.Max(0.001f, height) > aspect) width = height * aspect;
            else height = width / Math.Max(0.001f, aspect);
            AddSprite(player, resolve, position, baseZ, width, height, resource, 0, 0, 0, 0, tint, alpha, sortKey);
        }

        /// <summary>
        /// Adds the sprite using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="resolve">The resolve</param>
        /// <param name="position">The position</param>
        /// <param name="baseZ">The base</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="resource">The resource</param>
        /// <param name="srcX">The src</param>
        /// <param name="srcY">The src</param>
        /// <param name="srcW">The src</param>
        /// <param name="srcH">The src</param>
        /// <param name="tint">The tint</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="sortKey">The sort key</param>
        private void AddSprite(PlayerController player, Func<string, Image> resolve, Vec2 position, float baseZ, float width,
            float height, string resource, float srcX, float srcY, float srcW, float srcH, Color tint, float alpha, int sortKey)
        {
            if (string.IsNullOrEmpty(resource)) return;
            Image img = resolve(resource);
            if (img == null || img.Width <= 0 || img.Height <= 0) return;
            ProjectedBillboard p = ProjectionSystem.ProjectBillboard(player, position, baseZ, width, height);
            if (!p.Visible) return;
            _items.Add(new BillboardItem
            {
                Depth = p.Depth, SortKey = sortKey, Resource = resource,
                SourceX = srcX, SourceY = srcY, SourceWidth = srcW <= 0f ? img.Width : srcW, SourceHeight = srcH <= 0f ? img.Height : srcH,
                ScreenX = p.ScreenX, Top = p.Top, Width = p.Width, Height = p.Height, Tint = tint, Alpha = alpha
            });
        }

        /// <summary>
        /// Adds the glow using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="position">The position</param>
        /// <param name="centerZ">The center</param>
        /// <param name="worldSize">The world size</param>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="sortKey">The sort key</param>
        private void AddGlow(PlayerController player, Vec2 position, float centerZ, float worldSize, Color32 color, float alpha, int sortKey)
        {
            if (alpha <= 0.005f || worldSize <= 0.05f) return;
            float h = worldSize;
            float baseZ = centerZ - h * 0.5f;
            ProjectedBillboard p = ProjectionSystem.ProjectBillboard(player, position, baseZ, h, h);
            if (!p.Visible) return;
            _items.Add(new BillboardItem
            {
                Depth = p.Depth, SortKey = sortKey, Resource = "Effects/glow.bmp", SourceX = 0f, SourceY = 0f, SourceWidth = 128f,
                SourceHeight = 128f, ScreenX = p.ScreenX, Top = p.Top, Width = p.Width, Height = p.Height,
                Tint = new Color((int)color.R, (int)color.G, (int)color.B, 255), Alpha = GameConfig.Clamp(alpha, 0f, 0.65f)
            });
        }

        /// <summary>
        /// Adds the centered glow using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="position">The position</param>
        /// <param name="centerZ">The center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="sortKey">The sort key</param>
        private void AddCenteredGlow(PlayerController player, Vec2 position, float centerZ, float width, float height, Color32 color, float alpha, int sortKey)
        {
            if (alpha <= 0.005f) return;
            ProjectedBillboard p = ProjectionSystem.ProjectBillboard(player, position, centerZ - height * 0.5f, width, height);
            if (!p.Visible) return;
            _items.Add(new BillboardItem
            {
                Depth = p.Depth, SortKey = sortKey, Resource = "Effects/glow.bmp", SourceX = 0f, SourceY = 0f, SourceWidth = 128f,
                SourceHeight = 128f, ScreenX = p.ScreenX, Top = p.Top, Width = p.Width, Height = p.Height,
                Tint = new Color((int)color.R, (int)color.G, (int)color.B, 255), Alpha = GameConfig.Clamp(alpha, 0f, 0.6f)
            });
        }

        /// <summary>
        /// Sprites the tint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="distanceEstimate">The distance estimate</param>
        /// <returns>The color</returns>
        private Color SpriteTint(InfernalGame game, Vec2 position, float z, float distanceEstimate)
        {
            LightingSample light = _lighting.Sample(game.Level.Definition, game.Map, game.Effects, game.Time, position, z);
            Color baseTint = LightingRenderer.ToTint(light, Math.Max(1f, distanceEstimate), 1f);
            return ReadableTint(baseTint, distanceEstimate, 16f);
        }

        /// <summary>
        /// Readables the tint using the specified raw tint
        /// </summary>
        /// <param name="rawTint">The raw tint</param>
        /// <param name="distance">The distance</param>
        /// <param name="boost">The boost</param>
        /// <returns>The color</returns>
        private static Color ReadableTint(Color rawTint, float distance, float boost = 0f)
        {
            float fog = LightingRenderer.FogFactor(distance);
            float visibility = 0.74f + 0.26f * fog;
            int r = Math.Min(255, (int)((150f + rawTint.R * 0.55f) * visibility + boost));
            int g = Math.Min(255, (int)((150f + rawTint.G * 0.55f) * visibility + boost));
            int b = Math.Min(255, (int)((150f + rawTint.B * 0.55f) * visibility + boost));
            return new Color(r, g, b, 255);
        }

        /// <summary>
        /// Enemies the tint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="e">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private Color EnemyTint(InfernalGame game, Enemy e, out float alpha)
        {
            alpha = e.State == EnemyAIState.Dying ? GameConfig.Clamp(1.35f - e.DeathTimer * 0.65f, 0.08f, 1f) : 1f;
            LightingSample light = _lighting.Sample(game.Level.Definition, game.Map, game.Effects, game.Time, e.Position, e.Z + e.Height * 0.5f);
            float distance = Vec2.Distance(game.Player.Position, e.Position);
            Color baseTint = LightingRenderer.ToTint(light, distance, 1f);
            Color readable = ReadableTint(baseTint, distance, 18f);
            int r = readable.R, g = readable.G, b = readable.B;
            float flash = GameConfig.Clamp(e.HitFlash, 0f, 1f);
            if (flash > 0f)
            {
                r = (int)(r + (255 - r) * flash * 0.7f);
                g = (int)(g + (235 - g) * flash * 0.55f);
                b = (int)(b + (210 - b) * flash * 0.4f);
            }

            if (e.BurnTimer > 0f)
            {
                r = Min255(r + 30);
                g = (int)(g * 0.82f);
                b = (int)(b * 0.62f);
            }

            if (e.IsStaggered)
            {
                r = Min255(r + 35);
                g = Min255(g + 30);
            }

            if (e.Shield > 0f)
            {
                b = Min255(b + 42);
                g = Min255(g + 16);
            }

            return new Color(r, g, b, 255);
        }

        /// <summary>
        /// Mins the 255 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The int</returns>
        private static int Min255(int value) => value > 255 ? 255 : value < 0 ? 0 : value;
    }
}
