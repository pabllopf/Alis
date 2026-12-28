// --------------------------------------------------------------------------
//  File: WorldRenderer.cs
//  Alis: INFERNAL PROTOCOL - layered 2.5D world renderer: floor/ceiling, walls, billboards, lights and numbers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class WorldRenderer
    {
        private readonly LightingRenderer _lighting = new LightingRenderer();
        private readonly FloorCeilingRenderer _floorRenderer;
        private readonly WallRenderer _wallRenderer;
        private readonly BillboardRenderer _billboardRenderer = new BillboardRenderer();
        private readonly List<BillboardItem> _items = new List<BillboardItem>(256);
        private readonly float[] _wallDepth = new float[GameConfig.RayColumnCount];

        public WorldRenderer()
        {
            _floorRenderer = new FloorCeilingRenderer(_lighting);
            _wallRenderer = new WallRenderer(_lighting);
        }

        public LightingRenderer Lighting => _lighting;
        public float[] WallDepth => _wallDepth;
        public int LastBillboardCount { get; private set; }
        public int LastOccludedColumnCount { get; private set; }
        public int LastFloorBandCount { get; private set; }

        public void Render(UiBatch ui, InfernalGame game, Func<string, Image> resolve)
        {
            if (ui == null || game == null || game.Level == null || game.Map == null || game.Player == null || resolve == null) return;
            Image white = resolve("Effects/white.bmp");
            if (white == null) return;
            PlayerController player = game.Player;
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
                        AddSprite(player, resolve, f.Position, f.Z, f.Width, f.Height, f.SpriteResource, 0, 0, 0, 0, tint, 1f, key++);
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
                        AddSprite(player, resolve, f.Position, bob, 0.68f, 0.82f, f.SpriteResource, 0, 0, 0, 0, new Color(255, 244, 214, 255), 1f, key++);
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
                AddSprite(player, resolve, p.Position, MapFloor(map, p.Position) + bob, 0.52f, 0.68f, resource, 0, 0, 0, 0,
                    new Color(255, 250, 238, 255), 1f, key++);
            }

            // Enemies and bosses with multi-directional sprite sheet cells.
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (e.IsDead) continue;
                Image sheet = resolve(e.Sheet);
                if (sheet == null || sheet.Width < 8 || sheet.Height < 8) continue;
                int cellW = sheet.Width / 8;
                int cellH = sheet.Height / 8;
                int col = EnemyOrientationSystem.Column(e.Orientation);
                int row = EnemyAnimation.RowFor(e);
                float alpha = e.State == EnemyAIState.Dying ? GameConfig.Clamp(1.35f - e.DeathTimer * 0.65f, 0.08f, 1f) : 1f;
                Color tint = EnemyTint(game, e, out alpha);
                AddSprite(player, resolve, e.Position, e.Z, e.Width, e.Height, e.Sheet, col * cellW, row * cellH, cellW, cellH, tint, alpha, key++);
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

        private static float MapFloor(WorldMap map, Vec2 pos) => map.FloorHeightAt(pos);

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

        private Color SpriteTint(InfernalGame game, Vec2 position, float z, float distanceEstimate)
        {
            LightingSample light = _lighting.Sample(game.Level.Definition, game.Map, game.Effects, game.Time, position, z);
            Color baseTint = LightingRenderer.ToTint(light, Math.Max(1f, distanceEstimate), 1f);
            return new Color(Min255(baseTint.R + 34), Min255(baseTint.G + 34), Min255(baseTint.B + 34), 255);
        }

        private Color EnemyTint(InfernalGame game, Enemy e, out float alpha)
        {
            alpha = e.State == EnemyAIState.Dying ? GameConfig.Clamp(1.35f - e.DeathTimer * 0.65f, 0.08f, 1f) : 1f;
            LightingSample light = _lighting.Sample(game.Level.Definition, game.Map, game.Effects, game.Time, e.Position, e.Z + e.Height * 0.5f);
            float distance = Vec2.Distance(game.Player.Position, e.Position);
            Color baseTint = LightingRenderer.ToTint(light, distance, 1f);
            int r = Min255(baseTint.R + 30), g = Min255(baseTint.G + 30), b = Min255(baseTint.B + 30);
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

        private static int Min255(int value) => value > 255 ? 255 : value < 0 ? 0 : value;
    }
}
