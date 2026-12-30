// --------------------------------------------------------------------------
//  File: InfernalDirector.Hud.cs
//  Alis: INFERNAL PROTOCOL - foreground weapon animation, HUD, boss bar, notifications and debug overlay
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal director class
    /// </summary>
    public sealed partial class InfernalDirector
    {
        /// <summary>
        /// Draws the weapon using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWeapon(UiBatch ui)
        {
            if (_game.Level == null || _game.Player == null) return;
            if (_game.Glory.Active)
            {
                Image arms = GetImage("Player/glory_arms.bmp");
                if (arms != null)
                {
                    int frameW = arms.Width / 4;
                    int gloryFrame = GameConfig.ClampInt((int)(_game.Glory.Timer / GameConfig.GloryDuration * 4f), 0, 3);
                    float shake = (float)Math.Sin(_time * 58f) * (gloryFrame == 2 ? 10f : 4f);
                    float w = 980f, h = 612f;
                    ui.ImageRegion(arms, GameConfig.DesignWidth * 0.5f - w * 0.5f + shake, 720f - h + 32f, w, h,
                        gloryFrame * frameW, 0f, frameW, arms.Height, new Color(255, 255, 255, 255), (gloryFrame - 1.5f) * 2f);
                }

                return;
            }

            PlayerController player = _game.Player;
            WeaponRuntime runtime = _game.Weapons.CurrentRuntime;
            string resource = _game.Weapons.Definition.SpriteSheet;
            int frame = runtime.FrameIndex;
            float stateProgress = runtime.StateProgress;
            string overrideResource = null;
            int overrideFrame = 0;
            float extraShakeX = 0f;
            if (_game.Chainsaw.Active || _game.Chainsaw.Equipped)
            {
                overrideResource = "Weapons/chainsaw.bmp";
                overrideFrame = _game.Chainsaw.Active ? 1 : 0;
                if (_game.Chainsaw.Active) extraShakeX = (float)Math.Sin(_time * 74f) * 7f;
            }
            else if (_game.Flamethrower.Equipped || _game.Flamethrower.Held)
            {
                overrideResource = "Weapons/flamethrower.bmp";
                overrideFrame = _game.Flamethrower.Held ? 1 : 0;
            }
            else
            {
                resource = _game.Flamethrower.IsActive ? "Weapons/flamethrower.bmp" : resource;
            }

            Image sheet = GetImage(overrideResource ?? resource);
            if (sheet == null) return;
            int cellW = sheet.Width / 4;
            int cellH = sheet.Height;
            int useFrame = overrideResource != null ? overrideFrame : frame;
            float speed = player.HorizontalVelocity.Length;
            float bobFactor = GameConfig.Clamp(speed / GameConfig.MoveSpeed, 0f, 1.5f);
            float offX = (float)Math.Sin(player.BobPhase) * 15f * bobFactor - player.KickYaw * 240f;
            float offY = Math.Abs((float)Math.Sin(player.BobPhase * 2f)) * 9f * bobFactor + player.KickPitch * 260f +
                         (float)Math.Sin(_time * 1.7f) * 2.2f;
            float rotation = 0f;
            if (overrideResource == null)
            {
                switch (runtime.State)
                {
                    case WeaponAnimState.Firing:
                        offX += 9f * (1f - stateProgress);
                        offY += 17f * (1f - stateProgress);
                        rotation += -1.6f * (1f - stateProgress);
                        break;
                    case WeaponAnimState.Recoil:
                        offY += 15f * (1f - stateProgress);
                        rotation += -1.2f * (1f - stateProgress);
                        break;
                    case WeaponAnimState.Reloading:
                        offY += 58f * (float)Math.Sin(Math.Min(1f, stateProgress * 1.2f) * Math.PI * 0.6f) + 16f * (1f - stateProgress);
                        rotation += 11f * (float)Math.Sin(Math.Min(1f, stateProgress * 1.2f) * Math.PI * 0.6f);
                        offX += 16f * (1f - stateProgress);
                        break;
                    case WeaponAnimState.Equipping:
                        float eased = 1f - (1f - stateProgress) * (1f - stateProgress);
                        offY += (1f - eased) * 190f;
                        rotation += -12f * (1f - eased);
                        offX += 30f * (1f - eased);
                        break;
                    case WeaponAnimState.Unequipping:
                        offY += stateProgress * 180f;
                        rotation += 10f * stateProgress;
                        break;
                    case WeaponAnimState.AltFire:
                        offY += 14f * (1f - stateProgress);
                        rotation += 4.5f * (1f - stateProgress);
                        break;
                    case WeaponAnimState.Special:
                        offX += (float)Math.Sin(_time * 38f) * 4f;
                        offY += 9f * (1f - stateProgress);
                        break;
                }
            }
            else if (overrideResource == "Weapons/chainsaw.bmp")
            {
                offX += _game.Chainsaw.Active ? (float)Math.Sin(_time * 64f) * 12f : 0f;
                rotation += _game.Chainsaw.Active ? (float)Math.Sin(_time * 52f) * 2.2f : 0f;
            }
            else if (overrideResource == "Weapons/flamethrower.bmp")
            {
                offX += _game.Flamethrower.Held ? (float)Math.Sin(_time * 46f) * 4f : 0f;
            }

            if (player.Dashing) offX -= 26f;
            if (player.VelocityZ > 0.1f) offY -= player.VelocityZ * 3.8f;
            else if (player.VelocityZ < -0.1f) offY += Math.Min(42f, -player.VelocityZ * 3.2f);
            if (player.IsDead) offY += GameConfig.Clamp(player.DeathTimer / 0.55f, 0f, 1f) * 280f;
            float destW = 760f;
            float destH = 434f;
            float baseX = GameConfig.DesignWidth * 0.5f - destW * 0.32f + offX + extraShakeX;
            float baseY = GameConfig.DesignHeight - destH + 38f + offY;
            Color tint = player.IsDead ? new Color(150, 150, 160, 235) : new Color(255, 255, 255, 255);
            if (runtime.FireCooldown > 0f && runtime.LastFireAge < 0.08f && overrideResource == null)
            {
                tint = new Color(255, 244, 220, 255);
            }

            ui.ImageRegion(sheet, baseX, baseY, destW, destH, useFrame * cellW, 0f, cellW, cellH, tint, rotation);

            bool firingFlash = overrideResource == null &&
                               (runtime.State == WeaponAnimState.Firing || runtime.State == WeaponAnimState.AltFire ||
                                runtime.State == WeaponAnimState.Special) &&
                               stateProgress < 0.62f;
            bool flameFlash = _game.Flamethrower.Held;
            if ((firingFlash || flameFlash) && !player.IsDead)
            {
                Color flashTint = _game.Weapons.Current == WeaponId.PlasmaRifle || _game.Weapons.Current == WeaponId.Ballista
                    ? new Color(130, 226, 255, 255)
                    : _game.Weapons.Current == WeaponId.AbyssalCannon ? new Color(200, 140, 255, 255)
                    : flameFlash ? new Color(255, 158, 72, 255) : new Color(255, 238, 190, 255);
                float flashSize = flameFlash ? 250f : 235f + (float)Math.Sin(_time * 90f) * 24f;
                float fx = baseX + destW * 0.24f - flashSize * 0.5f;
                float fy = baseY + destH * 0.31f - flashSize * 0.5f;
                Image flash = GetImage("Effects/muzzle_flash.bmp");
                if (flash != null)
                {
                    float alpha = flameFlash ? 0.9f : (1f - stateProgress * 0.7f);
                    ui.Image(flash, fx, fy, flashSize, flashSize, new Color((int)flashTint.R, (int)flashTint.G, (int)flashTint.B, (int)(alpha * 255f)),
                        _time * 160f);
                    ui.Image(flash, fx + 10f, fy + 6f, flashSize * 0.7f, flashSize * 0.7f, new Color(255, 255, 255, (int)(alpha * 190f)),
                        -_time * 110f);
                }
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            if (_game.Level == null) return;
            DrawHudTop(ui);
            DrawBossBar(ui);
            DrawHudBottom(ui);
            DrawHudPrompts(ui);
        }

        /// <summary>
        /// Draws the hud top using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHudTop(UiBatch ui)
        {
            InfernalRect obj = InfernalUiLayout.ObjectivePanel;
            WidgetPanel(ui, obj, false, false, true);
            Solid(ui, obj.X + 8f, obj.Bottom - 4f, obj.Width - 16f, 2f, new Color(176, 108, 54, 180));
            DrawText(ui, _game.Level.Definition.Code + "  //  " + _game.Level.Definition.Name, obj.X + 14f, obj.Y + 7f, Gold, 0.54f);
            DrawText(ui, _game.ObjectiveText, obj.X + 14f, obj.Y + 31f, TextMain, 0.5f);
            string secrets = "SECRETS " + _game.Statistics.SecretsFound + "/" + _game.Level.TotalSecrets;
            float secretsWidth = GameConfig.Clamp(BitmapFont.MeasureWidth(secrets, 0.65f) + 24f, 96f, 150f);
            DrawChip(ui, obj.Right - secretsWidth - 10f, obj.Y + 6f, secretsWidth, 22f, secrets,
                ArmorBlue, 0.65f, true);

            InfernalRect info = InfernalUiLayout.CombatStatsPanel;
            WidgetPanel(ui, info, false, false, true);
            int minutes = (int)(_game.Statistics.TimeSeconds / 60f);
            int seconds = (int)(_game.Statistics.TimeSeconds % 60f);
            DrawText(ui, "KILLS " + _game.Statistics.Kills + "   WAVE " + _game.CombatDirector.ActiveWaveNumber,
                info.X + 12f, info.Y + 8f, TextMain, 0.52f);
            DrawText(ui, _game.CombatDirector.IsCombatActive ? "ARENA " + _game.CombatDirector.CurrentArenaName : "EXPLORING",
                info.X + 12f, info.Y + 32f, _game.CombatDirector.IsCombatActive ? BloodRed : TextDim, 0.5f);
            DrawText(ui, (minutes < 10 ? "0" : "") + minutes + ":" + (seconds < 10 ? "0" : "") + seconds,
                info.Right - 12f, info.Y + 7f, Gold, 0.62f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the boss bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBossBar(UiBatch ui)
        {
            if (!_game.Bosses.IsBossActive) return;
            Enemy boss = _game.Bosses.ActiveBoss;
            if (boss == null) return;
            InfernalRect bar = InfernalUiLayout.BossBar;
            WidgetPanel(ui, bar.X - 8f, bar.Y - 26f, bar.Width + 16f, 62f, false, false, true);
            Solid(ui, bar.X - 4f, bar.Y - 3f, 4f, 20f, BloodRed);
            DrawText(ui, boss.Name, bar.X, bar.Y - 22f, new Color(255, 220, 194, 255), 0.54f);
            DrawText(ui, "PHASE " + boss.Phase + "  //  WEAK POINT " + boss.BossStats.WeakPoint + (boss.Shield > 0f ? "  //  SHIELD ACTIVE" : string.Empty),
                bar.Right, bar.Y - 20f, boss.Shield > 0f ? ArmorBlue : Gold, 0.5f, UiTextAlign.Right);
            DrawBar(ui, bar.X, bar.Y + 2f, bar.Width, 16f, boss.HealthRatio,
                new Color(214, 54, 44, 255), 10, true);
            if (boss.Shield > 0f)
            {
                float shieldRatio = boss.MaxShield > 0f ? boss.Shield / boss.MaxShield : GameConfig.Clamp(boss.Shield / 180f, 0f, 1f);
                DrawBar(ui, bar.X, bar.Y + 19f, bar.Width, 6f, shieldRatio,
                    new Color(96, 190, 255, 235), 0, true);
            }

            if (boss.PhaseBannerTimer > 0f)
            {
                float a = GameConfig.Clamp(boss.PhaseBannerTimer / 2.4f, 0f, 1f);
                DrawText(ui, "PHASE " + boss.Phase + "  //  " + boss.Name, 640f, 188f, new Color(255, 110, 74, (int)(a * 255f)), 1.05f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the hud bottom using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHudBottom(UiBatch ui)
        {
            // Bottom-left: health & armor.
            InfernalRect left = InfernalUiLayout.HealthPanel;
            WidgetPanel(ui, left, false, false, true);
            Solid(ui, left.X + 5f, left.Y + 10f, 3f, left.Height - 20f, BloodRed);
            Sprite(ui, "UI/icon_health.bmp", left.X + 14f, left.Y + 13f, 46f, 46f);
            float health = _game.Resources.Health;
            Color healthColor = health < 30f ? BloodRed : new Color(124, 242, 168, 255);
            DrawText(ui, ((int)Math.Ceiling(health)).ToString(CultureInfo.InvariantCulture), left.X + 70f, left.Y + 8f, healthColor, 1.12f);
            DrawText(ui, "HEALTH", left.X + 196f, left.Y + 18f, TextDim, 0.5f);
            DrawBar(ui, left.X + 70f, left.Y + 54f, 230f, 12f,
                health / Math.Max(1f, _game.Resources.MaxHealth), healthColor, 10, true);
            Sprite(ui, "UI/icon_armor.bmp", left.X + 14f, left.Y + 74f, 20f, 20f);
            DrawText(ui, "ARMOR " + ((int)Math.Floor(_game.Resources.Armor)), left.X + 70f, left.Y + 72f, ArmorBlue, 0.5f);
            DrawBar(ui, left.X + 182f, left.Y + 78f, 118f, 10f,
                _game.Resources.Armor / Math.Max(1f, _game.Resources.MaxArmor), ArmorBlue, 0, true);

            // Bottom-center: weapon, ammo and alternate fire mod.
            InfernalRect center = InfernalUiLayout.WeaponPanel;
            WidgetPanel(ui, center, false, false, true);
            Solid(ui, center.X + 5f, center.Y + 8f, 3f, center.Height - 16f, Gold);
            WeaponDefinition def = _game.Weapons.Definition;
            Image sheet = GetImage(def.SpriteSheet);
            if (sheet != null)
            {
                int cellW = sheet.Width / 4;
                ui.ImageRegion(sheet, center.X + 8f, center.Y + 14f, 102f, 56f, 0f, 0f, cellW, sheet.Height, new Color(255, 255, 255, 238));
            }

            DrawText(ui, def.Name, center.X + 122f, center.Y + 7f, Gold, 0.54f);
            WeaponRuntime rt = _game.Weapons.CurrentRuntime;
            string ammo = rt.MagazineAmmo.ToString("00", CultureInfo.InvariantCulture) + " / " +
                          ((int)_game.Resources.Ammo).ToString("000", CultureInfo.InvariantCulture);
            DrawChip(ui, center.Right - 146f, center.Y + 6f, 134f, 24f, ammo,
                rt.MagazineAmmo == 0 ? BloodRed : Gold, 0.68f, true);
            DrawText(ui, "ALT: " + _game.CurrentModName(), center.X + 122f, center.Y + 41f, EnergyCyan, 0.5f);
            DrawText(ui, _game.Weapons.IsReloading ? "RELOADING" : _game.Weapons.IsSwitching ? "SWITCHING" : "LMB FIRE  [RMB] ALT",
                center.Right - 12f, center.Y + 42f, _game.Weapons.IsReloading ? Gold : TextDim, 0.5f, UiTextAlign.Right);
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                bool unlocked = _game.Resources.HasWeapon((WeaponId)i);
                bool current = (int)_game.Weapons.Current == i;
                Color pip = current ? Gold : unlocked ? new Color(140, 150, 166, 230) : new Color(54, 58, 68, 200);
                Solid(ui, center.X + 10f + i * 52f, center.Bottom - 10f, 44f, current ? 6f : 4f, pip);
            }

            // Bottom-right: equipment, fuel and ability chips.
            InfernalRect right = InfernalUiLayout.EquipmentPanel;
            WidgetPanel(ui, right, false, false, true);
            Solid(ui, right.X + 5f, right.Y + 10f, 3f, right.Height - 20f, EnergyCyan);
            Sprite(ui, "UI/icon_fuel.bmp", right.X + 14f, right.Y + 12f, 26f, 26f);
            DrawText(ui, "FUEL " + ((int)_game.Resources.Fuel), right.X + 50f, right.Y + 16f, new Color(255, 172, 94, 255), 0.52f);
            DrawBar(ui, right.X + 160f, right.Y + 18f, 144f, 10f,
                _game.Resources.Fuel / Math.Max(1f, _game.Resources.MaxFuel), new Color(255, 132, 54, 255), 0, true);
            Solid(ui, right.X + 12f, right.Y + 46f, right.Width - 24f, 1f, new Color(96, 150, 190, 110));

            DrawChip(ui, right.X + 10f, right.Y + 58f, 140f, 28f, "GRENADE " + _game.Resources.Grenades,
                EmberOrange, 0.65f, true);
            string ability = _game.Weapons.ShieldActive
                ? "SHIELD " + _game.Weapons.ShieldTimer.ToString("0.0", CultureInfo.InvariantCulture)
                : _game.Player.DashReady ? "DASH READY" : "DASH " + _game.Player.DashCooldownTimer.ToString("0.0", CultureInfo.InvariantCulture);
            DrawChip(ui, right.X + 162f, right.Y + 58f, 146f, 28f, ability,
                _game.Weapons.ShieldActive ? EnergyCyan : _game.Player.DashReady ? GoodGreen : MutedTrack, 0.65f, true);
        }

        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color MutedTrack = new Color(150, 170, 192, 255);

        /// <summary>
        /// Draws the hud prompts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHudPrompts(UiBatch ui)
        {
            if (!string.IsNullOrEmpty(_game.InteractionPrompt))
            {
                const float scale = 0.6f;
                float w = GameConfig.Clamp(BitmapFont.MeasureWidth(_game.InteractionPrompt, scale) + 56f, 240f, 900f);
                float y = 446f;
                WidgetPanel(ui, 640f - w * 0.5f, y, w, 38f, true, false, true);
                DrawText(ui, _game.InteractionPrompt, 640f, y + (38f - BitmapFont.LineHeight * scale) * 0.5f,
                    new Color(255, 242, 194, 255), scale, UiTextAlign.Center);
            }

            if (_game.Glory.PromptVisible && _game.Glory.PromptTarget != null)
            {
                Enemy target = _game.Glory.PromptTarget;
                WidgetPanel(ui, 474f, 494f, 332f, 48f, true, false, true);
                DrawText(ui, "GLORY KILL  //  " + target.Name, 640f, 500f, new Color(255, 234, 166, 255), 0.56f, UiTextAlign.Center);
                DrawText(ui, "E // EXECUTE   +" + (int)GameConfig.GloryHeal + " HEALTH", 640f, 518f, TextDim, 0.5f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the notifications using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNotifications(UiBatch ui)
        {
            float y = _game.Bosses.IsBossActive ? 152f : 92f;
            IReadOnlyList<GameNotification> notifications = _game.Notifications;
            for (int i = 0; i < notifications.Count; i++)
            {
                GameNotification n = notifications[i];
                Color accent = n.Severity == NotificationSeverity.Positive ? GoodGreen :
                    n.Severity == NotificationSeverity.Warning ? new Color(255, 208, 100, 255) :
                    n.Severity == NotificationSeverity.Danger ? BloodRed : EnergyCyan;
                float fade = GameConfig.Clamp(n.RemainingSeconds / 0.35f, 0f, 1f);
                const float scale = 0.52f;
                float w = GameConfig.Clamp(BitmapFont.MeasureWidth(n.Text, scale) + 58f, 260f, 900f);
                WidgetPanel(ui, 640f - w * 0.5f, y, w, 30f, false, false, true);
                Solid(ui, 640f - w * 0.5f, y, 4f, 30f, new Color((int)accent.R, (int)accent.G, (int)accent.B, (int)(255f * fade)));
                DrawText(ui, n.Text, 640f, y + (30f - BitmapFont.LineHeight * scale) * 0.5f,
                    new Color((int)accent.R, (int)accent.G, (int)accent.B, (int)(255f * fade)), scale, UiTextAlign.Center);
                y += 34f;
            }
        }

        /// <summary>
        /// Draws the debug overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDebugOverlay(UiBatch ui)
        {
            float x = 24f, y = 156f;
            const int width = 500;
            WidgetPanel(ui, x, y, width, 198f, false, false, true);
            DrawText(ui, "F3 DEBUG  //  INFERNAL PROTOCOL", x + 12f, y + 8f, new Color(150, 236, 255, 255), 0.52f);
            string[] lines =
            {
                "FPS " + _smoothedFps.ToString("0.0", CultureInfo.InvariantCulture) + "  DT " + (_lastDelta * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms",
                "LEVEL " + _game.CurrentLevelIndex + "  SCREEN " + _game.Screen + "  DIFFICULTY " + _game.Settings.Difficulty,
                "POS " + _game.Player.Position.X.ToString("0.00", CultureInfo.InvariantCulture) + ", " + _game.Player.Position.Y.ToString("0.00", CultureInfo.InvariantCulture) +
                    "  Z " + _game.Player.Z.ToString("0.00", CultureInfo.InvariantCulture) + "  YAW " + (_game.Player.Yaw * 57.2958f).ToString("0.0", CultureInfo.InvariantCulture),
                "PITCH " + (_game.Player.EffectivePitch * 57.2958f).ToString("0.0", CultureInfo.InvariantCulture) + "  GROUND " + (_game.Player.OnGround ? "YES" : "NO") +
                    "  DASH " + (_game.Player.DashReady ? "READY" : "CD"),
                "ENEMIES " + _game.Enemies.AliveCount + "/" + _game.Enemies.Enemies.Count + "  BOSS " + (_game.Bosses.IsBossActive ? _game.Bosses.Phase.ToString() : "-") +
                    "  PROJECTILES " + _game.Projectiles.ActiveCount,
                "PARTICLES " + _game.Effects.ParticleCount + "  EFFECTS " + _game.Effects.ActiveWorldEffects,
                "WALL COLS " + _worldRenderer.LastOccludedColumnCount + "  BILLBOARDS " + _worldRenderer.LastBillboardCount,
                "ARENA " + (_game.CombatDirector.ActiveArena != null ? _game.CombatDirector.ActiveArena.Name : "-") +
                    "  COMPLETED " + _game.CombatDirector.CompletedArenas + "/" + _game.CombatDirector.TotalArenas,
                "MUSIC " + (_audio != null ? _audio.CurrentMusic : "-") + "  AUDIO " + (_audio != null ? _audio.PlayedSfxCount.ToString(CultureInfo.InvariantCulture) : "0")
            };
            for (int i = 0; i < lines.Length; i++)
            {
                DrawText(ui, lines[i], x + 12f, y + 32f + i * 16f, new Color(198, 230, 242, 248), 0.5f);
            }
        }
    }
}
