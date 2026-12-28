// --------------------------------------------------------------------------
//  File:BeatDirector.Drawing.cs
//  Alis: NEON RAMPAGE - world, sprite, effects, HUD, menus and debug rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Shapes.Rectangle;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.BeatEmUp
{
    public sealed partial class BeatDirector
    {
        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">Immediate-mode UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case BeatScreen.Title:
                    DrawTitleScreen(ui);
                    return;
                case BeatScreen.Story:
                    DrawStoryScreen(ui);
                    return;
                case BeatScreen.CharacterSelect:
                    DrawCharacterSelectScreen(ui);
                    return;
                case BeatScreen.Options:
                    DrawOptionsScreen(ui);
                    return;
            }

            DrawWorld(ui);
            DrawHud(ui);
            if (_game.DebugEnabled && (_game.Screen == BeatScreen.Playing || _game.Screen == BeatScreen.Paused))
            {
                DrawDebugOverlay(ui);
            }

            switch (_game.Screen)
            {
                case BeatScreen.Paused:
                    DrawPauseOverlay(ui);
                    break;
                case BeatScreen.LevelComplete:
                    DrawLevelCompleteOverlay(ui);
                    break;
                case BeatScreen.GameOver:
                    DrawGameOverOverlay(ui);
                    break;
                case BeatScreen.Victory:
                    DrawVictoryOverlay(ui);
                    break;
            }
        }

        private void DrawWorld(UiBatch ui)
        {
            DrawBackground(ui);
            DrawShadowsAndEntities(ui);
            DrawHeldProp(ui);
            DrawParticles(ui);
            DrawFloatingTexts(ui);
            DrawForeground(ui);
        }

        private void DrawBackground(UiBatch ui)
        {
            LevelDef level = _game.CurrentLevel;
            Color baseColor = ThemeBaseColor(level.Theme);
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, baseColor);
            Image background = GetImage(level.BackgroundResource);
            if (background != null)
            {
                float parallax = 0.55f;
                float offset = -((_game.Camera.X * parallax) % BeatConfig.DesignWidth);
                if (offset > 0f)
                {
                    offset -= BeatConfig.DesignWidth;
                }

                float y = -8f - _game.Camera.Y * 0.5f;
                for (float x = offset - BeatConfig.DesignWidth; x < BeatConfig.DesignWidth; x += BeatConfig.DesignWidth)
                {
                    ui.ImageRegion(background, x, y, BeatConfig.DesignWidth, 736f, 0f, 0f,
                        background.Width, background.Height);
                }
            }
            else
            {
                ui.Rect(0f, 0f, BeatConfig.DesignWidth, 438f, new Color(12, 16, 32, 255));
                ui.Rect(0f, 438f, BeatConfig.DesignWidth, 282f, new Color(28, 30, 44, 255));
            }

            // Subtle atmospheric tint matching the zone accent.
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight,
                new Color((int) level.Accent.R, (int) level.Accent.G, (int) level.Accent.B, 12));
        }

        private void DrawShadowsAndEntities(UiBatch ui)
        {
            _drawEntries.Clear();
            _drawEntries.Add(new DepthEntry { Target = _game.Player, Y = _game.Player.Y, Layer = 2, Id = _game.Player.Id });
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy enemy = _game.Enemies[i];
                _drawEntries.Add(new DepthEntry { Target = enemy, Y = enemy.Y, Layer = 2, Id = enemy.Id });
            }

            for (int i = 0; i < _game.Props.Count; i++)
            {
                Prop prop = _game.Props[i];
                if (prop.Alive && !prop.Held)
                {
                    _drawEntries.Add(new DepthEntry { Target = prop, Y = prop.Y, Layer = prop.Z > 4f ? 3 : 1, Id = prop.Id });
                }
            }

            for (int i = 0; i < _game.Pickups.Count; i++)
            {
                Pickup pickup = _game.Pickups[i];
                if (pickup.IsActive)
                {
                    _drawEntries.Add(new DepthEntry { Target = pickup, Y = pickup.Y, Layer = 0, Id = pickup.Id });
                }
            }

            DepthSorter.Sort(_drawEntries);
            for (int i = 0; i < _drawEntries.Count; i++)
            {
                object target = _drawEntries[i].Target;
                if (target is Player player)
                {
                    DrawPlayer(ui, player);
                }
                else if (target is Boss boss)
                {
                    DrawEnemy(ui, boss);
                }
                else if (target is Enemy enemy)
                {
                    DrawEnemy(ui, enemy);
                }
                else if (target is Prop prop)
                {
                    DrawProp(ui, prop);
                }
                else if (target is Pickup pickup)
                {
                    DrawPickup(ui, pickup);
                }
            }

            // Breath of depth: draw boss telegraph markers above the ground but below particles.
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy enemy = _game.Enemies[i];
                if (enemy.IsAlive && enemy.IsTelegraphing && enemy.CurrentAttack != null)
                {
                    DrawTelegraph(ui, enemy, enemy.CurrentAttack);
                }
            }
        }

        private void DrawPlayer(UiBatch ui, Player player)
        {
            if (player.AwaitingRespawn && player.State == FighterState.Dead)
            {
                DrawFighterSprite(ui, player, false);
                return;
            }

            DrawFighterSprite(ui, player, false);

            float sx = player.X - _game.Camera.X + _game.Camera.ShakeX;
            float feetY = player.Y - player.Z - _game.Camera.Y + _game.Camera.ShakeY;
            if (player.State == FighterState.Blocking)
            {
                float glow = 2f + (float) Math.Sin(_time * 9f) * 1.5f;
                ui.Outline(sx - 30f + player.Facing * 8f, feetY - 116f, 56f, 102f, glow,
                    new Color(110, 230, 255, 190));
            }

            if (player.State == FighterState.Grabbed)
            {
                DrawSmallLabel(ui, "MASH!", sx, feetY - 176f, new Color(255, 220, 140, 255));
            }
        }

        private void DrawEnemy(UiBatch ui, Enemy enemy)
        {
            DrawFighterSprite(ui, enemy, enemy.IsBoss);
            if (!enemy.IsAlive)
            {
                return;
            }

            float sx = enemy.X - _game.Camera.X + _game.Camera.ShakeX;
            float feetY = enemy.Y - enemy.Z - _game.Camera.Y + _game.Camera.ShakeY;
            if (enemy is Boss boss)
            {
                if (boss.Phase >= 3)
                {
                    int alpha = 110 + (int) (Math.Sin(_time * 8f) * 50f);
                    ui.Outline(sx - 62f, feetY - 206f, 124f, 206f, 3f, new Color(255, 76, 64, alpha));
                }

                if (boss.RageFlashTimer > 0f)
                {
                    ui.Outline(sx - 78f, feetY - 224f, 156f, 224f, 4f, new Color(255, 224, 120, 220));
                }

                if (enemy.IsTelegraphing && enemy.CurrentAttack != null)
                {
                    DrawSmallLabel(ui, "!", sx, feetY - 246f, new Color(255, 120, 90, 255));
                }

                return;
            }

            float ratio = enemy.HealthRatio;
            if (ratio < 0.999f)
            {
                float barW = 46f;
                float barY = feetY - 140f;
                ui.Rect(sx - barW * 0.5f, barY, barW, 5f, new Color(22, 14, 20, 220));
                ui.Rect(sx - barW * 0.5f, barY, barW * ratio, 5f,
                    ratio > 0.5f ? new Color(118, 230, 140, 255) : ratio > 0.25f ? new Color(255, 202, 84, 255) : new Color(255, 92, 96, 255));
                ui.Outline(sx - barW * 0.5f, barY, barW, 5f, 1f, new Color(255, 255, 255, 110));
            }

            if (enemy.IsTelegraphing)
            {
                DrawSmallLabel(ui, "!", sx, feetY - 176f, new Color(255, 190, 110, 255));
            }
        }

        private void DrawFighterSprite(UiBatch ui, Fighter fighter, bool boss)
        {
            AnimationClip clip = fighter.Animation.Current;
            float drawWidth = boss ? BeatConfig.BossDrawWidth : BeatConfig.FighterDrawWidth;
            float drawHeight = boss ? BeatConfig.BossDrawHeight : BeatConfig.FighterDrawHeight;
            float feetX = fighter.X - _game.Camera.X + _game.Camera.ShakeX;
            float feetY = fighter.Y - fighter.Z - _game.Camera.Y + _game.Camera.ShakeY;

            // Ground shadow.
            if (fighter.Z < 90f && fighter.State != FighterState.Dead)
            {
                float shadowAlpha = 90f * Math.Max(0.25f, 1f - fighter.Z / 120f);
                float shadowW = boss ? 96f : 58f;
                ui.Rect(feetX - shadowW * 0.5f, feetY - 4f, shadowW, 9f, new Color(0, 0, 0, (int) shadowAlpha));
            }

            if (clip == null)
            {
                ui.Rect(feetX - 20f, feetY - 110f, 40f, 110f, new Color(200, 200, 210, 255));
                return;
            }

            Image sheet = GetImage(clip.SheetResource);
            int frame = Math.Max(0, Math.Min(clip.FrameCount - 1, fighter.Animation.Frame));
            float sourceY = fighter.Facing < 0 ? clip.FrameHeight : 0f;
            float sourceX = frame * clip.FrameWidth;
            float baseline = clip.FrameHeight - (boss ? 8f : 6f);
            float feetOffset = baseline * (drawHeight / clip.FrameHeight);
            float x = feetX - drawWidth * 0.5f;
            float y = feetY - feetOffset;
            Color tint = new Color(255, 255, 255, 255);
            if (fighter.HitFlashTimer > 0f)
            {
                tint = new Color(255, 224, 224, 255);
            }
            else if (fighter.InvulnerableTimer > 0f && fighter.State != FighterState.Dead &&
                     ((int) (_time * 22f) & 1) == 0)
            {
                tint = new Color(255, 255, 255, 155);
            }
            else if (fighter.State == FighterState.Blocking)
            {
                tint = new Color(190, 232, 255, 255);
            }
            else if (fighter is Boss bossFighter && bossFighter.Phase >= 3)
            {
                tint = new Color(255, 212, 212, 255);
            }

            if (sheet != null)
            {
                ui.ImageRegion(sheet, x, y, drawWidth, drawHeight, sourceX, sourceY,
                    clip.FrameWidth, clip.FrameHeight, tint);
            }
            else
            {
                ui.Rect(x + drawWidth * 0.22f, y + drawHeight * 0.18f, drawWidth * 0.56f, drawHeight * 0.72f,
                    fighter.IsPlayer ? new Color(70, 220, 240, 255) : new Color(220, 90, 110, 255));
            }
        }

        private void DrawProp(UiBatch ui, Prop prop)
        {
            float sx = prop.X - _game.Camera.X + _game.Camera.ShakeX;
            float feetY = prop.Y - prop.Z - _game.Camera.Y + _game.Camera.ShakeY;
            if (!prop.Thrown)
            {
                ui.Rect(sx - prop.Width * 0.42f, feetY - 4f, prop.Width * 0.84f, 8f, new Color(0, 0, 0, 80));
            }

            Image image = GetImage(prop.SpriteResource);
            float rotation = prop.Thrown ? _time * 720f * Math.Sign(prop.VelocityX) : 0f;
            float y = feetY - prop.Height;
            if (image != null)
            {
                ui.Image(image, sx - prop.Width * 0.5f, y, prop.Width, prop.Height, new Color(255, 255, 255, 255), rotation);
            }
            else
            {
                ui.Rect(sx - prop.Width * 0.5f, y, prop.Width, prop.Height, new Color(150, 104, 62, 255));
            }

            if (prop.Thrown)
            {
                ui.Outline(sx - prop.Width * 0.5f, y, prop.Width, prop.Height, 2f, new Color(255, 224, 150, 200));
            }
        }

        private void DrawPickup(UiBatch ui, Pickup pickup)
        {
            float bob = (float) Math.Sin(pickup.Age * 5f) * 4f;
            float sx = pickup.X - _game.Camera.X + _game.Camera.ShakeX;
            float sy = pickup.Y - _game.Camera.Y + _game.Camera.ShakeY - 30f + bob;
            float size = 32f;
            Color tint = new Color(255, 255, 255, 255);
            if (pickup.Life - pickup.Age < 3f && ((int) (_time * 16f) & 1) == 0)
            {
                tint = new Color(255, 255, 255, 120);
            }

            ui.Rect(sx - 18f, sy + 12f, 36f, 8f, new Color(0, 0, 0, 70));
            Image image = GetImage(pickup.SpriteResource);
            if (image != null)
            {
                ui.Image(image, sx - size * 0.5f, sy - size * 0.5f, size, size, tint);
            }
            else
            {
                ui.Rect(sx - 10f, sy - 10f, 20f, 20f, new Color(255, 220, 120, 255));
            }

            ui.Outline(sx - size * 0.5f, sy - size * 0.5f, size, size, 1f, new Color(255, 255, 255, 100));
        }

        private void DrawHeldProp(UiBatch ui)
        {
            Prop held = _game.Player.HeldProp;
            if (held == null || !held.Alive)
            {
                return;
            }

            float sx = _game.Player.X - _game.Camera.X + _game.Camera.ShakeX;
            float sy = _game.Player.Y - held.Z - _game.Camera.Y + _game.Camera.ShakeY;
            Image image = GetImage(held.SpriteResource);
            if (image != null)
            {
                ui.Image(image, sx - held.Width * 0.5f, sy - held.Height * 0.5f, held.Width, held.Height);
            }
            else
            {
                ui.Rect(sx - held.Width * 0.5f, sy - held.Height * 0.5f, held.Width, held.Height, new Color(170, 120, 70, 255));
            }
        }

        private void DrawParticles(UiBatch ui)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                float sx = p.Position.X - _game.Camera.X + _game.Camera.ShakeX;
                float sy = p.Position.Y - _game.Camera.Y + _game.Camera.ShakeY;
                if (sx < -80f || sx > BeatConfig.DesignWidth + 80f || sy < -80f || sy > BeatConfig.DesignHeight + 80f)
                {
                    continue;
                }

                float size = Math.Max(1f, p.CurrentSize);
                Color color = p.CurrentColor;
                if (color.A < 4)
                {
                    continue;
                }

                switch (p.Shape)
                {
                    case ParticleShape.Ring:
                        ui.Outline(sx - size * 0.5f, sy - size * 0.5f, size, size, 2.2f, color);
                        break;
                    case ParticleShape.Spark:
                    {
                        float vx = p.Velocity.X;
                        float vy = p.Velocity.Y;
                        float speed = (float) Math.Sqrt(vx * vx + vy * vy);
                        if (speed > 1f)
                        {
                            float len = size * 1.9f;
                            ui.Line(sx, sy, sx - vx / speed * len, sy - vy / speed * len, Math.Max(1f, size * 0.35f), color);
                        }
                        else
                        {
                            ui.Rect(sx - size * 0.3f, sy - size * 0.3f, size * 0.6f, size * 0.6f, color);
                        }

                        break;
                    }
                    case ParticleShape.Debris:
                    {
                        float rad = p.Rotation * 0.01745329f;
                        float dx = (float) Math.Cos(rad) * size * 0.85f;
                        float dy = (float) Math.Sin(rad) * size * 0.85f;
                        ui.Line(sx - dx, sy - dy, sx + dx, sy + dy, Math.Max(1.5f, size * 0.38f), color);
                        break;
                    }
                    default:
                        ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, color);
                        break;
                }
            }
        }

        private void DrawFloatingTexts(UiBatch ui)
        {
            IReadOnlyList<FloatingTextEntry> texts = _game.Effects.FloatingTexts;
            for (int i = 0; i < texts.Count; i++)
            {
                FloatingTextEntry entry = texts[i];
                float progress = entry.MaxLife > 0f ? 1f - entry.Life / entry.MaxLife : 1f;
                float sx = entry.X - _game.Camera.X + _game.Camera.ShakeX;
                float sy = entry.Y - entry.Z - _game.Camera.Y + _game.Camera.ShakeY - progress * 34f;
                int alpha = (int) (255f * Math.Max(0.2f, 1f - progress * progress));
                Color color = new Color((int) entry.Color.R, (int) entry.Color.G, (int) entry.Color.B, alpha);
                ui.Text(entry.Text, sx, sy, color, entry.Scale, UiTextAlign.Center);
            }
        }

        private void DrawTelegraph(UiBatch ui, Enemy enemy, AttackDefinition attack)
        {
            RectangleF hb = attack.GetHitbox(enemy.X, enemy.Y, enemy.Z, enemy.Facing);
            float x = hb.X - _game.Camera.X + _game.Camera.ShakeX;
            float y = hb.Y - _game.Camera.Y + _game.Camera.ShakeY;
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 14f);
            int alpha = 90 + (int) (90f * pulse);
            ui.Rect(x, y, hb.W, hb.H, new Color(255, 70, 60, 45 + (int) (40f * pulse)));
            ui.Outline(x, y, hb.W, hb.H, 2.5f, new Color(255, 104, 84, alpha));
            float dirX = x + (enemy.Facing > 0 ? hb.W : 0f);
            float dirY = y + hb.H * 0.5f;
            ui.Line(dirX, dirY, dirX + enemy.Facing * 26f, dirY, 3f, new Color(255, 200, 120, 220));
            ui.Line(dirX + enemy.Facing * 26f, dirY, dirX + enemy.Facing * 14f, dirY - 8f, 2f, new Color(255, 200, 120, 220));
            ui.Line(dirX + enemy.Facing * 26f, dirY, dirX + enemy.Facing * 14f, dirY + 8f, 2f, new Color(255, 200, 120, 220));
        }

        private void DrawForeground(UiBatch ui)
        {
            LevelDef level = _game.CurrentLevel;
            if (level.Rainy)
            {
                for (int i = 0; i < 78; i++)
                {
                    float x = (i * 97f + _time * 420f) % 1340f - 30f;
                    float y = (i * 53f + _time * 900f) % 780f - 30f;
                    int alpha = i % 3 == 0 ? 105 : 62;
                    ui.Line(x, y, x - 5f, y + 19f, 1.2f, new Color(170, 214, 255, alpha));
                }
            }

            ui.Rect(0f, 0f, BeatConfig.DesignWidth, 54f, new Color(4, 6, 14, 58));
            ui.Rect(0f, BeatConfig.DesignHeight - 74f, BeatConfig.DesignWidth, 74f, new Color(4, 6, 14, 72));
            ui.Rect(0f, 0f, 26f, BeatConfig.DesignHeight, new Color(4, 6, 14, 48));
            ui.Rect(BeatConfig.DesignWidth - 26f, 0f, 26f, BeatConfig.DesignHeight, new Color(4, 6, 14, 48));

            if (_game.ArenaActive)
            {
                float lockMin = _game.ActiveArena.LockMinX - _game.Camera.X;
                float lockMax = _game.ActiveArena.LockMaxX - _game.Camera.X;
                ui.Rect(lockMin - 28f, 0f, 8f, BeatConfig.DesignHeight, new Color(255, 76, 100, 60));
                ui.Rect(lockMax + 20f, 0f, 8f, BeatConfig.DesignHeight, new Color(255, 76, 100, 60));
            }

            if (_game.GoPromptTimer > 0f)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 9f);
                int alpha = 170 + (int) (85f * pulse);
                ui.Text("GO! >>", BeatConfig.DesignWidth - 150f, 360f, new Color(255, 232, 130, alpha), 1.8f,
                    UiTextAlign.Center);
            }
        }

        private void DrawHud(UiBatch ui)
        {
            Color accent = _game.CurrentLevel.Accent;
            ui.Panel(20f, 14f, 476f, 98f, new Color(10, 14, 24, 224), new Color((int) accent.R, (int) accent.G, (int) accent.B, 180), 2f);
            Image portrait = GetImage("ryan_idle.bmp");
            if (portrait != null)
            {
                ui.ImageRegion(portrait, 30f, 24f, 48f, 72f, 0f, 0f, 48f, 72f);
            }

            ui.Text("RYAN", 88f, 20f, new Color(255, 238, 190, 255), 1.25f);
            ui.Text("x" + _game.Player.Lives.ToString(CultureInfo.InvariantCulture), 462f, 24f,
                new Color(255, 190, 190, 255), 1.0f, UiTextAlign.Right);

            float hpRatio = _game.Player.MaxHealth > 0f ? _game.Player.Health / _game.Player.MaxHealth : 0f;
            DrawHudBar(ui, 88f, 46f, 360f, 20f, hpRatio, new Color(236, 76, 80, 255),
                new Color(52, 18, 24, 255), "HP " + (int) Math.Ceiling(_game.Player.Health) + "/" +
                (int) _game.Player.MaxHealth);
            float enRatio = _game.Player.MaxEnergy > 0f ? _game.Player.Energy / _game.Player.MaxEnergy : 0f;
            DrawHudBar(ui, 88f, 72f, 288f, 13f, enRatio, new Color(64, 204, 238, 255),
                new Color(18, 38, 56, 255), "EN " + (int) _game.Player.Energy + "/" + (int) _game.Player.MaxEnergy);
            ui.Text("STREET BRAWLER", 88f, 90f, new Color(150, 174, 206, 255), 0.8f);

            ui.Panel(944f, 14f, 316f, 98f, new Color(10, 14, 24, 224), new Color((int) accent.R, (int) accent.G, (int) accent.B, 180), 2f);
            ui.Text("SCORE", 960f, 22f, new Color(150, 174, 206, 255), 0.82f);
            ui.Text(_game.Score.ToString("000000", CultureInfo.InvariantCulture), 1244f, 20f,
                new Color(255, 232, 150, 255), 1.35f, UiTextAlign.Right);
            ui.Text("ENEMIES " + _game.DefeatedEnemies.ToString(CultureInfo.InvariantCulture), 960f, 52f,
                new Color(220, 232, 246, 255), 0.88f);
            ui.Text("TIME " + FormatTime(_game.RunTime), 1244f, 52f, new Color(220, 232, 246, 255), 0.88f,
                UiTextAlign.Right);
            ui.Text("ZONE " + _game.CurrentLevel.Number + "/" + LevelCatalog.All.Count + "  " + _game.CurrentLevel.Name,
                960f, 78f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 255), 0.8f);
            ui.Text("WAVE " + (_game.CurrentWaveIndex + 1).ToString(CultureInfo.InvariantCulture) +
                    "  REMAINING " + _game.RemainingEnemies.ToString(CultureInfo.InvariantCulture),
                1244f, 78f, new Color(190, 208, 232, 255), 0.78f, UiTextAlign.Right);

            if (_game.Combo.IsActive)
            {
                float pulse = 1f + _game.Combo.Pulse * 0.35f;
                float y = 166f - _game.Combo.Pulse * 10f;
                ui.Text("COMBO x" + _game.Combo.Hits.ToString(CultureInfo.InvariantCulture), 1244f, y,
                    new Color(255, 220, 120, 255), 1.55f * pulse, UiTextAlign.Right);
                ui.Text("SCORE x" + _game.Combo.Multiplier.ToString("0.0", CultureInfo.InvariantCulture), 1244f, y + 34f,
                    new Color(255, 152, 206, 255), 1.0f, UiTextAlign.Right);
            }

            Boss boss = _game.ActiveBoss;
            if (boss != null)
            {
                float ratio = boss.HealthRatio;
                float x = 360f;
                float y = 122f;
                float w = 560f;
                ui.Panel(x - 12f, y - 26f, w + 24f, 58f, new Color(12, 10, 18, 226), new Color(255, 110, 90, 200), 2f);
                ui.Text("THE EXECUTIONER  " + boss.PhaseLabel, x, y - 20f, new Color(255, 206, 150, 255), 0.95f);
                DrawHudBar(ui, x, y, w, 16f, ratio, new Color(255, 130, 74, 255), new Color(50, 20, 20, 255), string.Empty);
            }

            string controls = "MOVE " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.MoveUp)) + "/" +
                              InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.MoveLeft)) + "/" +
                              InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.MoveDown)) + "/" +
                              InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.MoveRight)) +
                              "  LIGHT " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.LightAttack)) +
                              "  HEAVY " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.HeavyAttack)) +
                              "  DASH " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.Dash)) +
                              "  JUMP " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.Jump)) +
                              "  BLOCK " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.Block)) +
                              "  USE " + InputBindings.KeyLabel(_game.Settings.Bindings.GetKey(BeatInputAction.Interact)) +
                              "  ESC PAUSE  F3 DEBUG";
            ui.Text(controls, BeatConfig.DesignWidth * 0.5f, 692f, new Color(186, 204, 228, 225), 0.78f,
                UiTextAlign.Center);

            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float alpha = Math.Min(1f, _game.BannerTimer * 2f);
                int a = (int) (255f * alpha);
                ui.Rect(0f, 224f, BeatConfig.DesignWidth, 86f, new Color(6, 8, 16, (int) (150f * alpha)));
                ui.Text(_game.BannerText, BeatConfig.DesignWidth * 0.5f, 238f,
                    new Color(255, 232, 150, a), 2.25f, UiTextAlign.Center);
            }
        }

        private static void DrawHudBar(UiBatch ui, float x, float y, float width, float height, float ratio,
            Color fill, Color background, string label)
        {
            float clamped = BeatGeometry.Clamp(ratio, 0f, 1f);
            ui.Rect(x, y, width, height, background);
            ui.Rect(x, y, width * clamped, height, fill);
            if (height >= 10f)
            {
                ui.Rect(x, y + 2f, width * clamped, Math.Max(1f, height * 0.32f),
                    new Color(255, 255, 255, 42));
                for (float sx = x + 36f; sx < x + width; sx += 36f)
                {
                    ui.Line(sx, y, sx, y + height, 1f, new Color(0, 0, 0, 65));
                }
            }

            ui.Outline(x, y, width, height, 1.5f, new Color(230, 238, 250, 150));
            if (!string.IsNullOrEmpty(label))
            {
                ui.Text(label, x + 8f, y + Math.Max(1f, (height - 12f) * 0.5f), new Color(255, 255, 255, 235),
                    height >= 18f ? 0.88f : 0.72f);
            }
        }

        private void DrawPauseOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(0, 0, 0, 170));
            _game.PauseMenu.Draw(ui, BeatConfig.DesignWidth * 0.5f, PauseMenuTopY, "PAUSED");
            ui.Text("SCORE " + _game.Score + "   ZONE " + _game.CurrentLevel.Number + "   TIME " + FormatTime(_game.RunTime),
                BeatConfig.DesignWidth * 0.5f, 624f, new Color(220, 232, 246, 255), 0.95f, UiTextAlign.Center);
            ui.Text("ARROWS / WASD SELECT   ENTER CONFIRM   ESC RESUME", BeatConfig.DesignWidth * 0.5f, 656f,
                new Color(150, 176, 206, 255), 0.85f, UiTextAlign.Center);
        }

        private void DrawLevelCompleteOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(4, 10, 16, 188));
            ui.Text("ZONE CLEAR!", BeatConfig.DesignWidth * 0.5f, 84f, new Color(255, 228, 142, 255), 3.0f,
                UiTextAlign.Center);
            ui.Text(_game.CurrentLevel.Name, BeatConfig.DesignWidth * 0.5f, 160f, new Color(190, 230, 246, 255), 1.4f,
                UiTextAlign.Center);
            ui.Text("SCORE " + _game.Score + "   ENEMIES " + _game.DefeatedEnemies + "   TIME " + FormatTime(_game.RunTime),
                BeatConfig.DesignWidth * 0.5f, 214f, new Color(220, 232, 246, 255), 1.0f, UiTextAlign.Center);
            ui.Text("BEST COMBO x" + _game.BestCombo, BeatConfig.DesignWidth * 0.5f, 246f,
                new Color(255, 170, 214, 255), 1.0f, UiTextAlign.Center);
            if (_game.CurrentLevelIndex + 1 < LevelCatalog.All.Count)
            {
                LevelDef next = LevelCatalog.Get(_game.CurrentLevelIndex + 1);
                ui.Text("NEXT: ZONE " + next.Number + " - " + next.Name, BeatConfig.DesignWidth * 0.5f, 300f,
                    new Color(255, 224, 150, 255), 1.25f, UiTextAlign.Center);
            }

            _game.LevelCompleteMenu.Draw(ui, BeatConfig.DesignWidth * 0.5f, ResultMenuTopY, "CONTINUE?");
        }

        private void DrawGameOverOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(16, 2, 6, 190));
            ui.Text("GAME OVER", BeatConfig.DesignWidth * 0.5f, 96f, new Color(255, 110, 120, 255), 3.3f,
                UiTextAlign.Center);
            ui.Text("THE STREETS CLAIMED RYAN...", BeatConfig.DesignWidth * 0.5f, 170f,
                new Color(210, 170, 180, 255), 1.05f, UiTextAlign.Center);
            ui.Text("FINAL SCORE  " + _game.Score, BeatConfig.DesignWidth * 0.5f, 232f,
                new Color(255, 232, 170, 255), 1.5f, UiTextAlign.Center);
            ui.Text("ENEMIES DEFEATED " + _game.DefeatedEnemies + "   TIME " + FormatTime(_game.RunTime) +
                    "   BEST COMBO x" + _game.BestCombo, BeatConfig.DesignWidth * 0.5f, 278f,
                new Color(220, 232, 246, 255), 1.0f, UiTextAlign.Center);
            _game.GameOverMenu.Draw(ui, BeatConfig.DesignWidth * 0.5f, ResultMenuTopY, "RETRY?");
        }

        private void DrawVictoryOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(4, 14, 12, 188));
            ui.Text("YOU WIN!", BeatConfig.DesignWidth * 0.5f, 84f, new Color(255, 228, 142, 255), 3.5f,
                UiTextAlign.Center);
            ui.Text("NEON CITY IS FREE", BeatConfig.DesignWidth * 0.5f, 166f, new Color(150, 238, 244, 255), 1.35f,
                UiTextAlign.Center);
            ui.Text("FINAL SCORE  " + _game.Score, BeatConfig.DesignWidth * 0.5f, 224f,
                new Color(255, 232, 170, 255), 1.5f, UiTextAlign.Center);
            ui.Text("ENEMIES DEFEATED " + _game.DefeatedEnemies + "   TIME " + FormatTime(_game.RunTime) +
                    "   BEST COMBO x" + _game.BestCombo, BeatConfig.DesignWidth * 0.5f, 270f,
                new Color(220, 232, 246, 255), 1.0f, UiTextAlign.Center);
            ui.Text("THE EXECUTIONER HAS FALLEN", BeatConfig.DesignWidth * 0.5f, 312f,
                new Color(255, 170, 214, 255), 1.05f, UiTextAlign.Center);
            _game.VictoryMenu.Draw(ui, BeatConfig.DesignWidth * 0.5f, ResultMenuTopY, "THE END?");
        }

        private void DrawTitleScreen(UiBatch ui)
        {
            DrawTitleBackdrop(ui, 0.45f);
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 2.6f);
            ui.Text("ALIS ENGINE PRESENTS", BeatConfig.DesignWidth * 0.5f, 32f, new Color(150, 176, 206, 220), 0.9f,
                UiTextAlign.Center);
            ui.Text("NEON RAMPAGE", BeatConfig.DesignWidth * 0.5f - 5f, 88f + 4f,
                new Color(255, 64, 160, 190), 5.1f, UiTextAlign.Center);
            ui.Text("NEON RAMPAGE", BeatConfig.DesignWidth * 0.5f + 5f, 88f - 4f,
                new Color(64, 230, 244, 190), 5.1f, UiTextAlign.Center);
            ui.Text("NEON RAMPAGE", BeatConfig.DesignWidth * 0.5f, 88f,
                new Color(255, 246, 214, 255), 5.1f, UiTextAlign.Center);
            ui.Text("THE STREETS HAVE NO MERCY", BeatConfig.DesignWidth * 0.5f, 218f,
                new Color((int) (180 + 70 * pulse), 210, 244, 255), 1.35f, UiTextAlign.Center);

            Image ryan = GetImage("ryan_idle.bmp");
            if (ryan != null)
            {
                ui.ImageRegion(ryan, 1000f, 330f, 192f, 288f, 0f, 0f, 48f, 72f);
                ui.Outline(1010f, 374f, 172f, 230f, 2f, new Color(64, 230, 244, 110));
            }

            _game.TitleMenu.Draw(ui, TitleMenuCenterX, TitleMenuTopY, "MAIN MENU");
            ui.Text("ARROWS / WASD: SELECT    ENTER: CONFIRM    F11: FULLSCREEN", BeatConfig.DesignWidth * 0.5f, 684f,
                new Color(170, 194, 222, 235), 0.88f, UiTextAlign.Center);
            ui.Text("v1.0 - FIVE ZONES - ONE SYNDICATE", BeatConfig.DesignWidth * 0.5f, 704f,
                new Color(116, 138, 168, 220), 0.72f, UiTextAlign.Center);
        }

        private void DrawStoryScreen(UiBatch ui)
        {
            DrawTitleBackdrop(ui, 0.72f);
            ui.Panel(140f, 96f, 1000f, 520f, new Color(8, 12, 22, 240),
                new Color(64, 230, 244, 190), 2f);
            ui.Text("NEON CITY - 2089", BeatConfig.DesignWidth * 0.5f, 126f, new Color(255, 228, 142, 255), 2.4f,
                UiTextAlign.Center);
            ui.Rect(360f, 184f, 560f, 2f, new Color(255, 88, 170, 190));
            string[] lines =
            {
                "BLACK VEIL owns the streets of Neon City.",
                "Five districts. One syndicate. No law.",
                "",
                "RYAN is a street brawler with nothing left to lose.",
                "He steps off the last train with wrapped fists",
                "and a simple plan: take the city back, block by block.",
                "",
                "Dodge the grab. Break the guards. Finish the combo.",
                "The Executioner is waiting on the rooftop."
            };
            float y = 214f;
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrEmpty(lines[i]))
                {
                    y += 14f;
                    continue;
                }

                Color color = i >= lines.Length - 2 ? new Color(255, 206, 136, 255) : new Color(214, 228, 246, 255);
                ui.Text(lines[i], BeatConfig.DesignWidth * 0.5f, y, color, 1.05f, UiTextAlign.Center);
                y += 30f;
            }

            float blink = 0.55f + 0.45f * (float) Math.Sin(_time * 5f);
            ui.Text("PRESS ENTER / SPACE TO CHOOSE YOUR FIGHTER", BeatConfig.DesignWidth * 0.5f, 558f,
                new Color(255, 232, 150, (int) (255f * blink)), 1.05f, UiTextAlign.Center);
        }

        private void DrawCharacterSelectScreen(UiBatch ui)
        {
            DrawTitleBackdrop(ui, 0.62f);
            ui.Text("CHOOSE YOUR FIGHTER", 430f, 62f, new Color(255, 228, 142, 255), 2.1f, UiTextAlign.Center);
            ui.Panel(96f, 128f, 664f, 492f, new Color(8, 12, 22, 236), new Color(64, 230, 244, 190), 2f);

            int selected = _game.CharacterMenu.SelectedIndex;
            if (selected == 0)
            {
                Image ryan = GetImage("ryan_idle.bmp");
                if (ryan != null)
                {
                    ui.ImageRegion(ryan, 148f, 176f, 192f, 288f, 0f, 0f, 48f, 72f);
                }

                ui.Text("RYAN", 470f, 168f, new Color(255, 238, 190, 255), 2.2f);
                ui.Text("STREET BRAWLER", 470f, 208f, new Color(64, 230, 244, 255), 1.05f);
                DrawStatRow(ui, "POWER", 0.74f, 470f, 254f);
                DrawStatRow(ui, "SPEED", 0.72f, 470f, 292f);
                DrawStatRow(ui, "DEFENSE", 0.52f, 470f, 330f);
                ui.Text("Balanced fighter with fast light combos,", 148f, 502f, new Color(206, 222, 242, 255), 0.92f);
                ui.Text("an uppercut launcher and a reliable heavy finisher.", 148f, 524f,
                    new Color(206, 222, 242, 255), 0.92f);
                ui.Text("SPECIAL: Dash-through with brief invulnerability.", 148f, 558f,
                    new Color(255, 214, 136, 255), 0.92f);
            }
            else
            {
                string name = selected == 1 ? "MAYA" : "ZERO";
                ui.Text("?", 360f, 230f, new Color(80, 96, 124, 255), 5f, UiTextAlign.Center);
                ui.Text(name, 470f, 168f, new Color(170, 184, 206, 255), 2.2f);
                ui.Text("LOCKED FIGHTER", 470f, 208f, new Color(255, 120, 120, 255), 1.05f);
                ui.Text("This fighter is not available in the demo.", 148f, 502f,
                    new Color(170, 184, 206, 255), 0.95f);
                ui.Text("Choose RYAN to start the fight for Neon City.", 148f, 528f,
                    new Color(170, 184, 206, 255), 0.95f);
            }

            _game.CharacterMenu.Draw(ui, CharacterMenuCenterX, CharacterMenuTopY, "FIGHTER SELECT");
            ui.Text("ARROWS / WASD: SELECT    ENTER: CONFIRM    ESC: BACK", BeatConfig.DesignWidth * 0.5f, 660f,
                new Color(170, 194, 222, 235), 0.9f, UiTextAlign.Center);
            if (_game.CharacterLockedNotice)
            {
                ui.Text("LOCKED - ONLY RYAN IS PLAYABLE", BeatConfig.DesignWidth * 0.5f, 690f,
                    new Color(255, 130, 130, 240), 0.95f, UiTextAlign.Center);
            }
        }

        private static void DrawStatRow(UiBatch ui, string label, float ratio, float x, float y)
        {
            ui.Text(label, x, y, new Color(190, 208, 232, 255), 0.88f);
            ui.Rect(x + 118f, y + 4f, 180f, 12f, new Color(26, 34, 50, 255));
            ui.Rect(x + 118f, y + 4f, 180f * ratio, 12f, new Color(255, 196, 96, 255));
            ui.Outline(x + 118f, y + 4f, 180f, 12f, 1f, new Color(210, 224, 244, 120));
        }

        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawTitleBackdrop(ui, 0.72f);
            const float panelX = 330f;
            const float panelY = 62f;
            const float panelW = 620f;
            const float panelH = 604f;
            ui.Panel(panelX, panelY, panelW, panelH, new Color(8, 12, 22, 242), new Color(64, 230, 244, 190), 2f);
            ui.Text("OPTIONS", BeatConfig.DesignWidth * 0.5f, 78f, new Color(255, 228, 142, 255), 2.0f,
                UiTextAlign.Center);
            ui.Rect(panelX + 40f, 122f, panelW - 80f, 2f, new Color(255, 88, 170, 160));

            const float rowStartY = 146f;
            const float rowHeight = 31f;
            for (int i = 0; i < _game.OptionsRowCount; i++)
            {
                float y = rowStartY + i * rowHeight;
                bool selected = i == _game.OptionsSelectedIndex;
                if (selected)
                {
                    ui.Rect(panelX + 18f, y - 4f, panelW - 36f, rowHeight - 3f, new Color(36, 54, 82, 235));
                    ui.Outline(panelX + 18f, y - 4f, panelW - 36f, rowHeight - 3f, 1.5f, new Color(255, 214, 128, 235));
                }

                Color labelColor = selected ? new Color(255, 244, 214, 255) : new Color(200, 216, 236, 255);
                Color valueColor = selected ? new Color(255, 214, 128, 255) : new Color(160, 210, 240, 255);
                ui.Text(_game.GetOptionsLabel(i), panelX + 34f, y, labelColor, 0.92f);
                ui.Text(_game.GetOptionsValue(i), panelX + panelW - 34f, y, valueColor, 0.92f, UiTextAlign.Right);
            }

            ui.Text("ARROWS / WASD: NAVIGATE   LEFT / RIGHT: ADJUST VOLUME", BeatConfig.DesignWidth * 0.5f, 676f,
                new Color(170, 194, 222, 235), 0.82f, UiTextAlign.Center);
            ui.Text("ENTER: REBIND KEY OR CONFIRM   ESC: BACK", BeatConfig.DesignWidth * 0.5f, 698f,
                new Color(170, 194, 222, 235), 0.82f, UiTextAlign.Center);
            if (_game.OptionsCapturingKey)
            {
                ui.Panel(390f, 310f, 500f, 96f, new Color(14, 18, 30, 248), new Color(255, 214, 128, 255), 2f);
                ui.Text("PRESS A KEY TO BIND", BeatConfig.DesignWidth * 0.5f, 330f,
                    new Color(255, 238, 190, 255), 1.35f, UiTextAlign.Center);
                ui.Text("ESC CANCELS", BeatConfig.DesignWidth * 0.5f, 368f, new Color(170, 194, 222, 255), 0.9f,
                    UiTextAlign.Center);
            }
        }

        private void DrawTitleBackdrop(UiBatch ui, float dimAlpha)
        {
            Image background = GetImage("bg_title.bmp");
            if (background != null)
            {
                ui.Image(background, 0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(8, 8, 24, 255));
            }

            // Animated neon sweep and rain on the title backdrop.
            for (int i = 0; i < 52; i++)
            {
                float x = (i * 127f + _time * 380f) % 1340f - 30f;
                float y = (i * 71f + _time * 820f) % 780f - 30f;
                ui.Line(x, y, x - 5f, y + 18f, 1.1f, new Color(170, 214, 255, i % 2 == 0 ? 95 : 50));
            }

            float sweepX = (_time * 120f) % 1500f - 200f;
            ui.Rect(sweepX, 0f, 90f, BeatConfig.DesignHeight, new Color(64, 230, 244, 14));
            ui.Rect(0f, 0f, BeatConfig.DesignWidth, BeatConfig.DesignHeight, new Color(4, 6, 16, (int) (255f * dimAlpha)));
        }

        private void DrawDebugOverlay(UiBatch ui)
        {
            List<string> lines = new List<string>
            {
                "FPS " + _smoothedFps.ToString("0", CultureInfo.InvariantCulture) + "  DT " + DeltaTime.ToString("0.0000", CultureInfo.InvariantCulture),
                "PLAYER " + _game.Player.State + "  X:" + _game.Player.X.ToString("0", CultureInfo.InvariantCulture) +
                " Y:" + _game.Player.Y.ToString("0", CultureInfo.InvariantCulture) +
                " Z:" + _game.Player.Z.ToString("0", CultureInfo.InvariantCulture),
                "ANIM " + _game.Player.Animation.CurrentId + " F" + _game.Player.Animation.Frame +
                "  ATTACK " + _game.Player.LastAttack,
                "COMBO x" + _game.Combo.Hits + "  HITSTOP " + _game.Hitstop.Remaining.ToString("0.00", CultureInfo.InvariantCulture) +
                "  HITS/F " + _game.LastFrameHitCount,
                "ENEMIES " + _game.Enemies.Count + "  ACTIVE " + _game.RemainingEnemies +
                "  ARENA " + (_game.CurrentArenaIndex + 1) + "/" + _game.CurrentLevel.Arenas.Count +
                "  WAVE " + (_game.CurrentWaveIndex + 1),
                "CAMERA X " + _game.Camera.X.ToString("0", CultureInfo.InvariantCulture) +
                " Y " + _game.Camera.Y.ToString("0.0", CultureInfo.InvariantCulture) +
                "  SHAKE " + _game.Camera.ShakeIntensity.ToString("0.0", CultureInfo.InvariantCulture),
                "DEBUG: F3  |  RED=HITBOX GREEN=HURTBOX CYAN=BODY"
            };

            int enemyRows = 0;
            for (int i = 0; i < _game.Enemies.Count && enemyRows < 8; i++)
            {
                Enemy enemy = _game.Enemies[i];
                float dist = BeatGeometry.Distance(enemy.X, enemy.Y, _game.Player.X, _game.Player.Y);
                lines.Add(enemy.DebugLabel() + " HP " + (int) Math.Ceiling(enemy.Health) +
                          " d" + dist.ToString("0", CultureInfo.InvariantCulture) +
                          (enemy.HasAttackToken ? " TOKEN" : string.Empty) +
                          (enemy.IsTelegraphing ? " TELE" : string.Empty));
                enemyRows++;
            }

            float panelHeight = lines.Count * 16f + 22f;
            ui.Panel(18f, 124f, 610f, panelHeight, new Color(4, 6, 12, 215), new Color(90, 230, 255, 150), 1.5f);
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(lines[i], 28f, 134f + i * 16f, new Color(180, 242, 255, 245), 0.78f);
            }

            // Collision shapes in world space.
            DrawDebugShape(ui, _game.Player.Hurtbox, new Color(90, 255, 150, 200), false);
            DrawDebugBody(ui, _game.Player.X, _game.Player.Y, _game.Player.BodyRadius);
            if (_game.Player.HitboxActive && _game.Player.CurrentAttack != null)
            {
                DrawDebugShape(ui, _game.Player.ActiveHitbox, new Color(255, 70, 70, 235), true);
                DrawDebugDirection(ui, _game.Player.X, _game.Player.Y, _game.Player.Facing, _game.Player.CurrentAttack);
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                DrawDebugShape(ui, enemy.Hurtbox, new Color(90, 255, 150, 185), false);
                DrawDebugBody(ui, enemy.X, enemy.Y, enemy.BodyRadius);
                if (enemy.HitboxActive && enemy.CurrentAttack != null)
                {
                    DrawDebugShape(ui, enemy.ActiveHitbox, new Color(255, 70, 70, 235), true);
                    DrawDebugDirection(ui, enemy.X, enemy.Y, enemy.Facing, enemy.CurrentAttack);
                }

                if (_game.Player.AttackHitTargets.Contains(enemy.Id))
                {
                    float sx = enemy.X - _game.Camera.X + _game.Camera.ShakeX;
                    float sy = enemy.Y - enemy.Z - 78f - _game.Camera.Y + _game.Camera.ShakeY;
                    ui.Line(sx - 8f, sy - 8f, sx + 8f, sy + 8f, 2.5f, new Color(255, 232, 90, 240));
                    ui.Line(sx + 8f, sy - 8f, sx - 8f, sy + 8f, 2.5f, new Color(255, 232, 90, 240));
                }

                float labelX = enemy.X - _game.Camera.X + _game.Camera.ShakeX;
                float labelY = enemy.Y - enemy.Z - _game.Camera.Y + _game.Camera.ShakeY - (enemy.IsBoss ? 248f : 176f);
                ui.Text(enemy.AiState + (enemy.HasAttackToken ? "*" : string.Empty), labelX, labelY,
                    new Color(255, 244, 170, 235), 0.72f, UiTextAlign.Center);
            }

            for (int i = 0; i < _game.Props.Count; i++)
            {
                Prop prop = _game.Props[i];
                if (!prop.Alive)
                {
                    continue;
                }

                DrawDebugShape(ui, prop.Hurtbox, new Color(255, 170, 90, 170), false);
                if (prop.Thrown && prop.ThrownHitboxActive)
                {
                    DrawDebugShape(ui, prop.ThrowHitbox, new Color(255, 232, 90, 220), true);
                }
            }
        }

        private void DrawDebugShape(UiBatch ui, RectangleF worldRect, Color color, bool fill)
        {
            if (worldRect.W <= 0f || worldRect.H <= 0f)
            {
                return;
            }

            float x = worldRect.X - _game.Camera.X + _game.Camera.ShakeX;
            float y = worldRect.Y - _game.Camera.Y + _game.Camera.ShakeY;
            if (fill)
            {
                ui.Rect(x, y, worldRect.W, worldRect.H, new Color((int) color.R, (int) color.G, (int) color.B, 42));
            }

            ui.Outline(x, y, worldRect.W, worldRect.H, 1.6f, color);
        }

        private void DrawDebugBody(UiBatch ui, float worldX, float worldY, float radius)
        {
            float sx = worldX - _game.Camera.X + _game.Camera.ShakeX;
            float sy = worldY - _game.Camera.Y + _game.Camera.ShakeY;
            ui.Outline(sx - radius, sy - radius, radius * 2f, radius * 2f, 1.4f, new Color(80, 220, 255, 165));
            ui.Line(sx - radius, sy, sx + radius, sy, 1f, new Color(80, 220, 255, 110));
            ui.Line(sx, sy - radius, sx, sy + radius, 1f, new Color(80, 220, 255, 110));
        }

        private void DrawDebugDirection(UiBatch ui, float worldX, float worldY, int facing, AttackDefinition attack)
        {
            float sx = worldX - _game.Camera.X + _game.Camera.ShakeX;
            float sy = worldY - _game.Camera.Y + _game.Camera.ShakeY - attack.HitboxOffsetY;
            ui.Line(sx, sy, sx + facing * (attack.HitboxWidth * 0.5f + 26f), sy, 2.4f,
                new Color(255, 232, 90, 235));
            ui.Line(sx + facing * (attack.HitboxWidth * 0.5f + 26f), sy,
                sx + facing * (attack.HitboxWidth * 0.5f + 14f), sy - 7f, 2f, new Color(255, 232, 90, 235));
            ui.Line(sx + facing * (attack.HitboxWidth * 0.5f + 26f), sy,
                sx + facing * (attack.HitboxWidth * 0.5f + 14f), sy + 7f, 2f, new Color(255, 232, 90, 235));
        }

        private static void DrawSmallLabel(UiBatch ui, string text, float centerX, float y, Color color)
        {
            ui.Text(text, centerX, y, color, 1.2f, UiTextAlign.Center);
        }

        private static Color ThemeBaseColor(BeatTheme theme)
        {
            switch (theme)
            {
                case BeatTheme.UndergroundSubway:
                    return new Color(8, 14, 22, 255);
                case BeatTheme.IndustrialDistrict:
                    return new Color(20, 18, 18, 255);
                case BeatTheme.BlackVeilHeadquarters:
                    return new Color(12, 10, 26, 255);
                case BeatTheme.RooftopShowdown:
                    return new Color(8, 8, 24, 255);
                default:
                    return new Color(10, 12, 30, 255);
            }
        }

        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int) seconds);
            return (total / 60).ToString("00", CultureInfo.InvariantCulture) + ":" +
                   (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
