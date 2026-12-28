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
    public sealed partial class InfernalDirector
    {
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

        private void DrawHud(UiBatch ui)
        {
            if (_game.Level == null) return;
            DrawHudTop(ui);
            DrawBossBar(ui);
            DrawHudBottom(ui);
            DrawHudPrompts(ui);
        }

        private void DrawHudTop(UiBatch ui)
        {
            InfernalRect obj = InfernalUiLayout.ObjectivePanel;
            Panel(ui, obj, new Color(10, 12, 18, 218), new Color(176, 132, 72, 190), 1.4f);
            DrawText(ui, _game.Level.Definition.Code + "  //  " + _game.Level.Definition.Name, obj.X + 12f, obj.Y + 7f, Gold, 0.48f);
            DrawText(ui, _game.ObjectiveText, obj.X + 12f, obj.Y + 31f, TextMain, 0.34f);
            DrawText(ui, "SECRETS " + _game.Statistics.SecretsFound + "/" + _game.Level.TotalSecrets, obj.Right - 10f, obj.Y + 7f,
                TextDim, 0.32f, UiTextAlign.Right);
            InfernalRect info = InfernalUiLayout.CombatStatsPanel;
            Panel(ui, info, new Color(10, 12, 18, 218), new Color(108, 110, 126, 180), 1.4f);
            int minutes = (int)(_game.Statistics.TimeSeconds / 60f);
            int seconds = (int)(_game.Statistics.TimeSeconds % 60f);
            DrawText(ui, "KILLS " + _game.Statistics.Kills + "   WAVE " + _game.CombatDirector.ActiveWaveNumber, info.X + 10f, info.Y + 7f,
                TextMain, 0.34f);
            DrawText(ui, _game.CombatDirector.IsCombatActive ? "ARENA " + _game.CombatDirector.CurrentArenaName : "EXPLORING", info.X + 10f, info.Y + 27f,
                _game.CombatDirector.IsCombatActive ? BloodRed : TextDim, 0.30f);
            DrawText(ui, (minutes < 10 ? "0" : "") + minutes + ":" + (seconds < 10 ? "0" : "") + seconds, info.Right - 10f, info.Y + 7f,
                Gold, 0.34f, UiTextAlign.Right);
        }

        private void DrawBossBar(UiBatch ui)
        {
            if (!_game.Bosses.IsBossActive) return;
            Enemy boss = _game.Bosses.ActiveBoss;
            if (boss == null) return;
            InfernalRect bar = InfernalUiLayout.BossBar;
            Panel(ui, bar.X - 8f, bar.Y - 26f, bar.Width + 16f, 62f, new Color(12, 6, 8, 226), new Color(190, 60, 48, 220), 1.6f);
            DrawText(ui, boss.Name, bar.X, bar.Y - 21f, new Color(255, 216, 188, 255), 0.44f);
            DrawText(ui, "PHASE " + boss.Phase + "  //  WEAK POINT " + boss.BossStats.WeakPoint + (boss.Shield > 0f ? "  //  SHIELD ACTIVE" : string.Empty),
                bar.Right, bar.Y - 19f, boss.Shield > 0f ? ArmorBlue : Gold, 0.28f, UiTextAlign.Right);
            Bar(ui, bar.X, bar.Y + 2f, bar.Width, 16f, boss.HealthRatio, new Color(214, 54, 44, 255), new Color(34, 10, 10, 255));
            if (boss.Shield > 0f)
            {
                float shieldRatio = boss.MaxShield > 0f ? boss.Shield / boss.MaxShield : GameConfig.Clamp(boss.Shield / 180f, 0f, 1f);
                Bar(ui, bar.X, bar.Y + 19f, bar.Width, 5f, shieldRatio, new Color(96, 190, 255, 230), new Color(10, 20, 36, 230));
            }

            if (boss.PhaseBannerTimer > 0f)
            {
                float a = GameConfig.Clamp(boss.PhaseBannerTimer / 2.4f, 0f, 1f);
                DrawText(ui, "PHASE " + boss.Phase + "  //  " + boss.Name, 640f, 184f, new Color(255, 110, 74, (int)(a * 255f)), 1.15f, UiTextAlign.Center);
            }
        }

        private void DrawHudBottom(UiBatch ui)
        {
            // Bottom-left: health & armor.
            InfernalRect left = InfernalUiLayout.HealthPanel;
            Panel(ui, left, new Color(11, 12, 18, 224), new Color(148, 58, 48, 210), 1.7f);
            Sprite(ui, "UI/icon_health.bmp", left.X + 12f, left.Y + 16f, 44f, 44f);
            float health = _game.Resources.Health;
            Color healthColor = health < 30f ? BloodRed : new Color(124, 242, 168, 255);
            DrawText(ui, ((int)Math.Ceiling(health)).ToString(CultureInfo.InvariantCulture), left.X + 68f, left.Y + 7f, healthColor, 1.12f);
            DrawText(ui, "HEALTH", left.X + 174f, left.Y + 9f, TextDim, 0.32f);
            Bar(ui, left.X + 68f, left.Y + 55f, 232f, 12f, health / Math.Max(1f, _game.Resources.MaxHealth), healthColor, new Color(30, 14, 16, 255));
            Sprite(ui, "UI/icon_armor.bmp", left.X + 10f, left.Y + 66f, 16f, 16f);
            Sprite(ui, "UI/icon_shield.bmp", left.X + 26f, left.Y + 66f, 16f, 16f, new Color(255, 255, 255, 0));
            DrawText(ui, "ARMOR " + ((int)Math.Floor(_game.Resources.Armor)), left.X + 68f, left.Y + 73f, ArmorBlue, 0.34f);
            Bar(ui, left.X + 174f, left.Y + 81f, 126f, 7f, _game.Resources.Armor / Math.Max(1f, _game.Resources.MaxArmor), ArmorBlue, new Color(10, 20, 30, 255));

            // Bottom-center: weapon, ammo and alternate fire mod.
            InfernalRect center = InfernalUiLayout.WeaponPanel;
            Panel(ui, center, new Color(11, 12, 18, 228), new Color(176, 142, 82, 205), 1.7f);
            WeaponDefinition def = _game.Weapons.Definition;
            Image sheet = GetImage(def.SpriteSheet);
            if (sheet != null)
            {
                int cellW = sheet.Width / 4;
                ui.ImageRegion(sheet, center.X + 6f, center.Y + 12f, 104f, 58f, 0f, 0f, cellW, sheet.Height, new Color(255, 255, 255, 235));
            }

            DrawText(ui, def.Name, center.X + 120f, center.Y + 7f, Gold, 0.48f);
            WeaponRuntime rt = _game.Weapons.CurrentRuntime;
            DrawText(ui, rt.MagazineAmmo.ToString("00", CultureInfo.InvariantCulture) + " / " + ((int)_game.Resources.Ammo).ToString("000", CultureInfo.InvariantCulture),
                center.Right - 12f, center.Y + 12f, rt.MagazineAmmo == 0 ? BloodRed : TextMain, 0.78f, UiTextAlign.Right);
            DrawText(ui, "ALT: " + _game.CurrentModName(), center.X + 120f, center.Y + 42f, EnergyCyan, 0.30f);
            DrawText(ui, _game.Weapons.IsReloading ? "RELOADING" : _game.Weapons.IsSwitching ? "SWITCHING" : "LMB FIRE  [RMB] ALT",
                center.Right - 12f, center.Y + 43f, _game.Weapons.IsReloading ? Gold : TextDim, 0.26f, UiTextAlign.Right);
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                bool unlocked = _game.Resources.HasWeapon((WeaponId)i);
                bool current = (int)_game.Weapons.Current == i;
                Color pip = current ? Gold : unlocked ? new Color(140, 150, 166, 230) : new Color(54, 58, 68, 200);
                Solid(ui, center.X + 10f + i * 52f, center.Bottom - 10f, 44f, 4f, pip);
            }

            // Bottom-right: equipment and abilities.
            InfernalRect right = InfernalUiLayout.EquipmentPanel;
            Panel(ui, right, new Color(11, 12, 18, 224), new Color(60, 116, 156, 205), 1.7f);
            Sprite(ui, "UI/icon_armor.bmp", right.X + 12f, right.Y + 13f, 42f, 42f);
            DrawText(ui, ((int)Math.Floor(_game.Resources.Armor)).ToString(CultureInfo.InvariantCulture), right.X + 60f, right.Y + 7f, ArmorBlue, 0.95f);
            DrawText(ui, "ARMOR", right.X + 166f, right.Y + 10f, TextDim, 0.30f);
            Bar(ui, right.X + 60f, right.Y + 46f, 246f, 8f, _game.Resources.Armor / Math.Max(1f, _game.Resources.MaxArmor), ArmorBlue, new Color(10, 20, 30, 255));

            Sprite(ui, "UI/icon_fuel.bmp", right.X + 10f, right.Y + 59f, 28f, 28f);
            Sprite(ui, "UI/icon_flame.bmp", right.X + 38f, right.Y + 59f, 28f, 28f);
            Sprite(ui, "UI/icon_chainsaw.bmp", right.X + 66f, right.Y + 59f, 28f, 28f);
            DrawText(ui, "FUEL " + ((int)_game.Resources.Fuel), right.X + 100f, right.Y + 62f, new Color(255, 162, 82, 255), 0.32f);
            Bar(ui, right.X + 190f, right.Y + 68f, 62f, 7f, _game.Resources.Fuel / Math.Max(1f, _game.Resources.MaxFuel), new Color(255, 132, 54, 255), new Color(34, 16, 8, 255));
            DrawText(ui, "G " + _game.Resources.Grenades + "   " + (_game.Weapons.ShieldActive ? "SHIELD " + _game.Weapons.ShieldTimer.ToString("0.0", CultureInfo.InvariantCulture) : _game.Player.DashReady ? "DASH READY" : "DASH " + _game.Player.DashCooldownTimer.ToString("0.0", CultureInfo.InvariantCulture)),
                right.Right - 10f, right.Y + 84f, _game.Weapons.ShieldActive ? EnergyCyan : TextDim, 0.27f, UiTextAlign.Right);
            DrawText(ui, _game.Resources.MaxArmor > 0f ? "GRENADE " + _game.Resources.Grenades : string.Empty, right.X + 100f, right.Y + 80f, TextDim, 0.26f);
        }

        private void DrawHudPrompts(UiBatch ui)
        {
            if (!string.IsNullOrEmpty(_game.InteractionPrompt))
            {
                float y = 452f;
                float w = Math.Max(220f, 56f + _game.InteractionPrompt.Length * 9.2f);
                Panel(ui, 640f - w * 0.5f, y, w, 34f, new Color(12, 10, 14, 228), Gold, 1.5f);
                DrawText(ui, _game.InteractionPrompt, 640f, y + 7f, new Color(255, 240, 188, 255), 0.54f, UiTextAlign.Center);
            }

            if (_game.Glory.PromptVisible && _game.Glory.PromptTarget != null)
            {
                Enemy target = _game.Glory.PromptTarget;
                Panel(ui, 486f, 496f, 308f, 44f, new Color(30, 14, 8, 226), new Color(255, 200, 96, 235), 1.8f);
                DrawText(ui, "GLORY KILL  //  " + target.Name, 640f, 503f, new Color(255, 232, 160, 255), 0.48f, UiTextAlign.Center);
                DrawText(ui, "E // EXECUTE   +" + (int)GameConfig.GloryHeal + " HEALTH", 640f, 523f, TextDim, 0.27f, UiTextAlign.Center);
            }

        }

        private void DrawNotifications(UiBatch ui)
        {
            float y = _game.Bosses.IsBossActive ? 164f : 92f;
            IReadOnlyList<GameNotification> notifications = _game.Notifications;
            for (int i = 0; i < notifications.Count; i++)
            {
                GameNotification n = notifications[i];
                Color accent = n.Severity == NotificationSeverity.Positive ? GoodGreen :
                    n.Severity == NotificationSeverity.Warning ? new Color(255, 208, 100, 255) :
                    n.Severity == NotificationSeverity.Danger ? BloodRed : EnergyCyan;
                float fade = GameConfig.Clamp(n.RemainingSeconds / 0.35f, 0f, 1f);
                float w = GameConfig.Clamp(90f + n.Text.Length * 8.8f, 240f, 760f);
                Panel(ui, 640f - w * 0.5f, y, w, 30f, new Color(8, 9, 14, (int)(220f * fade)),
                    new Color((int)accent.R, (int)accent.G, (int)accent.B, (int)(220f * fade)), 1.3f);
                DrawText(ui, n.Text, 640f, y + 6f, new Color((int)accent.R, (int)accent.G, (int)accent.B, (int)(255f * fade)), 0.44f, UiTextAlign.Center);
                y += 34f;
            }
        }

        private void DrawDebugOverlay(UiBatch ui)
        {
            float x = 24f, y = 88f;
            int secondsWidth = 370;
            Panel(ui, x, y, secondsWidth, 198f, new Color(4, 8, 12, 224), new Color(82, 194, 232, 210), 1.4f);
            DrawText(ui, "F3 DEBUG  //  INFERNAL PROTOCOL", x + 10f, y + 7f, new Color(150, 236, 255, 255), 0.36f);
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
                DrawText(ui, lines[i], x + 10f, y + 32f + i * 17f, new Color(192, 226, 238, 245), 0.30f);
            }
        }
    }
}
