//  --------------------------------------------------------------------------
//  File:HudController.Skin.cs
//  Alis: Aegean Wars — original-style in-game HUD, designer and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>
        /// The hud bar height
        /// </summary>
        private const float HudBarHeight = 152f;
        /// <summary>
        /// The hud top height
        /// </summary>
        private const float HudTopHeight = 42f;
        /// <summary>
        /// The hud objectives
        /// </summary>
        internal const float HudObjectivesX = 56f;
        /// <summary>
        /// The hud top panel
        /// </summary>
        internal const float HudTopPanelY = 50f;
        /// <summary>
        /// The hud panel gap
        /// </summary>
        internal const float HudPanelGap = 12f;

        /// <summary>Responsive width of the left objectives/notifications column.</summary>
        /// <param name="frame">Current HUD frame.</param>
        /// <returns>Width in logical pixels.</returns>
        internal static float HudObjectivesWidth(HudFrame frame)
        {
            return Math.Clamp(frame.ViewportWidth * 0.24f, 230f, 306f);
        }

        /// <summary>Responsive width of the right-side F12 event log panel.</summary>
        /// <param name="frame">Current HUD frame.</param>
        /// <returns>Width in logical pixels.</returns>
        internal static float HudEventLogWidth(HudFrame frame)
        {
            return Math.Clamp(frame.ViewportWidth * 0.34f, 300f, 430f);
        }

        /// <summary>Left edge of the right-side F12 event log panel.</summary>
        /// <param name="frame">Current HUD frame.</param>
        /// <returns>X position in logical pixels.</returns>
        internal static float HudEventLogX(HudFrame frame)
        {
            return frame.ViewportWidth - HudEventLogWidth(frame) - HudPanelGap;
        }

        /// <summary>Bottom edge allowed for floating HUD panels above the bottom bar.</summary>
        /// <param name="frame">Current HUD frame.</param>
        /// <returns>Y limit in logical pixels.</returns>
        internal static float HudPanelsBottom(HudFrame frame)
        {
            return frame.ViewportHeight - HudBarHeight - 8f;
        }

        /// <summary>
        ///     Computes the dedicated top-centre tutorial column between the objectives/notifications
        ///     column and the right event log, so none of the three panels can overlap.
        /// </summary>
        /// <param name="frame">Current HUD frame.</param>
        /// <param name="eventLogVisible">True when the F12 event log occupies the right column.</param>
        /// <param name="x">Receives the left edge.</param>
        /// <param name="y">Receives the top edge.</param>
        /// <param name="width">Receives the available width.</param>
        /// <returns>True when at least 220 logical pixels remain for the hint.</returns>
        internal static bool TryGetHudTutorialBounds(HudFrame frame, bool eventLogVisible, out float x, out float y, out float width)
        {
            y = HudTopPanelY;
            float left = HudObjectivesX + HudObjectivesWidth(frame) + HudPanelGap;
            float right = (eventLogVisible ? HudEventLogX(frame) : frame.ViewportWidth - HudPanelGap) - HudPanelGap;
            float available = right - left;
            if (available < 220f)
            {
                x = 0f;
                width = 0f;
                return false;
            }

            width = MathF.Min(640f, available);
            x = left + (available - width) * 0.5f;
            return true;
        }

        /// <summary>
        /// Huds the action cell using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="icon">The icon</param>
        /// <param name="portraitSprite">The portrait sprite</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="onClick">The on click</param>
        /// <param name="active">The active</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="label">The label</param>
        /// <param name="progress">The progress</param>
        private void HudActionCell(UiBatch ui, float x, float y, float w, float h, string icon, string portraitSprite, string tooltip, Action onClick,
            bool active = false, bool enabled = true, string label = null, float progress = -1f)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            var portrait = !string.IsNullOrEmpty(portraitSprite) ? UiAssets.Portrait(portraitSprite) : null;
            if (portrait != null)
            {
                Color fill = active ? new Color(112, 80, 40, 255) : hovered && enabled ? new Color(72, 86, 98, 255) : new Color(30, 34, 39, 255);
                ui.Rect(x, y, w, h, fill);
                ui.Rect(x, y, w, 1f, active ? UiTheme.GoldBright : hovered ? UiTheme.SteelLight : UiTheme.Bronze);
                ui.Rect(x, y + h - 1f, w, 1f, UiTheme.SteelDeep);
                ui.Rect(x, y, 1f, h, new Color(92, 82, 62, 230));
                ui.Rect(x + w - 1f, y, 1f, h, UiTheme.SteelDeep);
                float imgH = string.IsNullOrEmpty(label) ? h - 6f : h - 14f;
                float imgW = Math.Min(w - 6f, imgH);
                ui.Image(portrait, x + (w - imgW) * 0.5f, y + 2f, imgW, imgH, enabled ? new Color(255, 255, 255, 255) : new Color(120, 120, 120, 180));
            }
            else
            {
                UiTheme.DrawIconCell(ui, x, y, w, h, icon, hovered, active, enabled, progress, string.IsNullOrEmpty(label) ? 0f : 10f);
            }

            if (!string.IsNullOrEmpty(label))
            {
                const float labelScale = 0.86f;
                ui.Text(UiTheme.FitText(label, w - 4f, labelScale), x + w * 0.5f, y + h - 12f, enabled ? (active ? UiTheme.GoldBright : UiTheme.Parchment) : UiTheme.Muted, labelScale, UiTextAlign.Center, true);
            }

            _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip, CursorIcon = icon, OnClick = enabled ? onClick : null });
        }

        // ------------------------------------------------------------------
        // Top HUD: hero access, menu shortcuts, speed and resources
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the top hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawTopHud(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            // Original-style floating medallions instead of a full-width opaque slab.
            ui.Rect(4f, 3f, 102f, 34f, new Color(10, 12, 15, 255));
            ui.Rect(4f, 3f, 102f, 1f, UiTheme.Bronze);
            ui.Rect(4f, 3f, 1f, 34f, UiTheme.Bronze);
            ui.Rect(4f, 36f, 102f, 1f, new Color(30, 23, 16, 220));
            UiTheme.DrawCornerOrnaments(ui, 4f, 3f, 102f, 34f, new Color(180, 136, 72, 220));
            float speedPanelX = w * 0.5f - 92f;
            float windPanelX = w * 0.5f - 224f;
            ui.Rect(windPanelX, 4f, 132f, 32f, new Color(10, 13, 16, 255));
            ui.Rect(windPanelX, 4f, 132f, 1f, new Color(184, 140, 74, 220));
            ui.Rect(windPanelX, 35f, 132f, 1f, new Color(30, 22, 15, 230));
            ui.Rect(speedPanelX, 4f, 148f, 32f, new Color(10, 13, 16, 255));
            ui.Rect(speedPanelX, 4f, 148f, 1f, new Color(184, 140, 74, 220));
            ui.Rect(speedPanelX, 35f, 148f, 1f, new Color(30, 22, 15, 230));
            UiTheme.DrawCornerOrnaments(ui, speedPanelX, 4f, 148f, 32f, new Color(180, 136, 72, 200));
            int humanId = world.LocalPlayerId;
            if (humanId < 0)
            {
                return;
            }

            PlayerState player = world.Player(humanId);
            Unit hero = null;
            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == humanId && unit.Def.IsHero)
                {
                    hero = unit;
                    break;
                }
            }

            // Top-left portrait and only the in-battle toggles that apply during a match.
            var heroPortrait = hero != null ? UiAssets.Portrait(hero.Def.Sprite) : null;
            UiTheme.DrawPortrait(ui, heroPortrait, 8f, 4f, 36f, 34f, hero != null ? hero.Hp / MathF.Max(1f, hero.MaxHp) : -1f, false);
            MenuIconButton(ui, 48f, 7f, 23f, 26f, "help", _game.ToggleHelp, Loc.T("tip.help"), _game.HelpVisible);
            MenuIconButton(ui, 73f, 7f, 23f, 26f, _game.Profile.Muted ? "mute" : "sound", _game.ToggleMute, Loc.T("tip.mute"), _game.Profile.Muted);

            // Wind direction indicator left of the centre controls.
            DrawWindIndicator(ui, frame, world);

            // Speed controls in the upper centre.
            float speedX = w * 0.5f - 86f;
            MenuIconButton(ui, speedX, 7f, 28f, 26f, _game.Paused ? "play" : "pause", _game.TogglePause, Loc.T("tip.pause"), _game.Paused);
            speedX += 34f;
            int[] speeds = { 1, 2, 4 };
            foreach (int sp in speeds)
            {
                int value = sp;
                bool active = !_game.Paused && _game.Speed == sp;
                MenuButton(ui, speedX, 6f, 32f, 28f, sp + "x", () => _game.SetSpeed(value), null, active, true, Loc.T("tip.speed"), 1f, "speed");
                speedX += 36f;
            }

            // Resource counters on the right.
            float goldCap = world.GetStorageCap(player, ResourceKind.Gold);
            float woodCap = world.GetStorageCap(player, ResourceKind.Wood);
            float foodCap = world.GetStorageCap(player, ResourceKind.Food);
            int popCap = world.GetPopCap(player);
            int popUsed = world.GetPopUsed(player);
            float boxW = 104f;
            float rx = w - boxW * 4f - 12f;
            DrawResourceBox(ui, rx, 5f, boxW - 4f, "gold", UiTheme.Gold, $"{MathF.Floor(player.Gold):0}/{goldCap:0}", "+" + _rateGold.ToString("0.0"));
            DrawResourceBox(ui, rx + boxW, 5f, boxW - 4f, "wood", new Color(198, 156, 104, 255), $"{MathF.Floor(player.Wood):0}/{woodCap:0}", "+" + _rateWood.ToString("0.0"));
            DrawResourceBox(ui, rx + boxW * 2f, 5f, boxW - 4f, "food", new Color(150, 200, 110, 255), $"{MathF.Floor(player.Food):0}/{foodCap:0}", "+" + _rateFood.ToString("0.0"));
            DrawResourceBox(ui, rx + boxW * 3f, 5f, boxW - 4f, "pop", popUsed >= popCap && popCap > 0 ? UiTheme.Danger : UiTheme.Info, $"{popUsed}/{popCap}", world.Ai != null ? "W" + world.Ai.WaveNumber : "");

            // Hero quick-access column down the left edge.
            float quickY = 50f;
            int heroIndex = 0;
            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.OwnerId != humanId || !unit.Def.IsHero)
                {
                    continue;
                }

                if (heroIndex >= 3)
                {
                    break;
                }

                float qy = quickY + heroIndex * 46f;
                var port = UiAssets.Portrait(unit.Def.Sprite);
                bool selected = _game.Selection.UnitIds.Contains(unit.Id);
                UiTheme.DrawPortrait(ui, port, 8f, qy, 38f, 40f, unit.Hp / MathF.Max(1f, unit.MaxHp), selected);
                Unit captured = unit;
                _regions.Add(new Region
                {
                    X = 8f, Y = qy, W = 38f, H = 40f, Tooltip = Loc.T(unit.Def.Name),
                    OnClick = () =>
                    {
                        _game.Selection.SetUnits(new[] { captured.Id }, false);
                        _game.Camera.MoveTo(captured.Pos.X, captured.Pos.Y);
                        _game.Audio?.PlayUi("select.hero");
                        _game.PlayUnitSelectVoice(captured);
                    }
                });
                ui.Text("L" + unit.Level, 10f, qy + 25f, UiTheme.GoldBright, 1f, UiTextAlign.Left, true);
                heroIndex++;
            }

            // Idle worker counter just under the heroes/at the minimap edge.
            int idleWorkers = 0;
            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && unit.GarrisonBuildingId < 0 && unit.OwnerId == humanId && unit.Def.IsWorker && unit.Order == UnitOrder.None && unit.State == UnitState.Idle)
                {
                    idleWorkers++;
                }
            }

            MenuIconButton(ui, 8f, frame.ViewportHeight - HudBarHeight - 30f, 28f, 28f, "worker", _game.SelectNextIdleWorker, Loc.T("tip.idle_workers"));
            if (idleWorkers > 0)
            {
                ui.Text(idleWorkers.ToString(), 40f, frame.ViewportHeight - HudBarHeight - 23f, UiTheme.GoldBright, 1f, UiTextAlign.Left, true);
            }
        }

        /// <summary>
        /// Draws the wind indicator using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawWindIndicator(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float panelW = 132f;
            float x = frame.ViewportWidth * 0.5f - 224f;
            float y = 5f;
            ui.Rect(x + 6f, y + 27f, panelW - 12f, 1f, new Color(104, 78, 42, 140));
            var icon = UiAssets.Icon("wind");
            if (icon != null)
            {
                ui.Image(icon, x + 4f, y + 4f, 24f, 24f);
            }

            ui.Text(Loc.T("hud.wind"), x + 32f, y + 3f, UiTheme.Gold, 0.85f, UiTextAlign.Left, true);
            float wx = world.WindX;
            float wy = world.WindY;
            float length = MathF.Sqrt(wx * wx + wy * wy);
            if (length < 0.05f)
            {
                ui.Text(Loc.T("hud.calm"), x + 32f, y + 17f, UiTheme.Dim, 0.85f, UiTextAlign.Left, false);
            }
            else
            {
                float nx = wx / length;
                float ny = wy / length;
                float cx = x + 100f;
                float cy = y + 17f;
                float half = 10f;
                float sx = cx - nx * half;
                float sy = cy - ny * half;
                float ex = cx + nx * half;
                float ey = cy + ny * half;
                ui.Line(sx, sy, ex, ey, 2f, UiTheme.GoldBright);
                float head = 5f;
                ui.Line(ex, ey, ex - nx * head - ny * head * 0.6f, ey - ny * head + nx * head * 0.6f, 2f, UiTheme.GoldBright);
                ui.Line(ex, ey, ex - nx * head + ny * head * 0.6f, ey - ny * head - nx * head * 0.6f, 2f, UiTheme.GoldBright);
                ui.Rect(sx - 1.5f, sy - 1.5f, 3f, 3f, UiTheme.Bronze);
            }

            _regions.Add(new Region { X = x, Y = y, W = panelW, H = 32f, Tooltip = Loc.T("hud.wind_tip"), OnClick = () => { } });
        }

        /// <summary>
        /// Draws the resource box using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="icon">The icon</param>
        /// <param name="accent">The accent</param>
        /// <param name="value">The value</param>
        /// <param name="extra">The extra</param>
        private void DrawResourceBox(UiBatch ui, float x, float y, float w, string icon, Color accent, string value, string extra)
        {
            ui.Rect(x + 3f, y + 3f, w, 32f, new Color(0, 0, 0, 110));
            ui.Rect(x, y, w, 32f, new Color(12, 15, 18, 255));
            ui.Rect(x, y, w, 2f, new Color(180, 136, 72, 240));
            ui.Rect(x, y + 30f, w, 2f, new Color(38, 27, 17, 245));
            ui.Rect(x, y, 2f, 32f, new Color(108, 84, 48, 230));
            ui.Rect(x + w - 2f, y, 2f, 32f, new Color(30, 24, 18, 245));
            ui.Rect(x + 3f, y + 4f, w - 6f, 1f, new Color(226, 190, 112, 90));
            ui.Rect(x + 4f, y + 27f, 2f, 2f, UiTheme.GoldDim);
            ui.Rect(x + w - 6f, y + 27f, 2f, 2f, UiTheme.GoldDim);
            var img = UiAssets.Icon(icon);
            if (img != null)
            {
                ui.Image(img, x + 4f, y + 5f, 21f, 21f);
            }

            ui.Text(UiTheme.FitTextExact(value, w - 30f, 0.95f), x + 27f, y + 2f, accent, 0.95f, UiTextAlign.Left, true);
            if (!string.IsNullOrEmpty(extra))
            {
                ui.Text(UiTheme.FitTextExact(extra, w - 30f, 0.9f), x + 27f, y + 17f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            }
        }

        // ------------------------------------------------------------------
        // Objectives and notifications (left side)
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the objectives hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawObjectivesHud(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (world.Mission == null)
            {
                return;
            }

            float x = HudObjectivesX;
            float y = HudTopPanelY;
            float width = HudObjectivesWidth(frame);
            float bottomLimit = HudPanelsBottom(frame);
            if (!_game.ObjectivesHudVisible)
            {
                MenuButton(ui, x, y, 142f, 28f, Loc.T("hud.objectives"), _game.ToggleObjectivesHud, "panel_show", false, true,
                    Loc.T("hud.show_objectives_tip"), 0.82f);
                DrawNotificationsHudAt(ui, frame, x, y + 36f, width);
                return;
            }

            List<string> lines = new List<string>();
            List<Color> colors = new List<Color>();
            lines.Add(Loc.T("hud.objectives"));
            colors.Add(UiTheme.Gold);
            int objectiveWrapChars = Math.Clamp((int) ((width - 42f) / BitmapFont.Advance), 22, 32);
            foreach (ObjectiveRuntime objective in world.Mission.Objectives)
            {
                Color color = objective.State == ObjectiveState.Completed ? UiTheme.Good : objective.State == ObjectiveState.Failed ? UiTheme.Danger : (objective.Def.Primary ? UiTheme.Parchment : UiTheme.Dim);
                string marker = objective.State == ObjectiveState.Completed ? "[OK] " : objective.State == ObjectiveState.Failed ? "[X] " : "";
                string text = marker + Loc.T(objective.Def.Text);
                if (objective.Def.Kind == "CollectResource" && objective.State == ObjectiveState.Pending)
                {
                    text += Loc.T("hud.objective_progress", MathF.Floor(objective.Progress), objective.Def.Amount);
                }

                foreach (string wrapped in Wrap(text, objectiveWrapChars))
                {
                    lines.Add(wrapped);
                    colors.Add(color);
                }
            }

            float height = MathF.Min(lines.Count * 14f + 14f, MathF.Max(28f, bottomLimit - y));
            ui.Rect(x + 3f, y + 4f, width, height, new Color(0, 0, 0, 135));
            ui.Rect(x, y, width, height, new Color(10, 12, 16, 255));
            ui.Rect(x, y, width, 2f, new Color(168, 128, 68, 235));
            ui.Rect(x, y + height - 2f, width, 2f, new Color(44, 31, 19, 235));
            ui.Rect(x, y, 3f, height, UiTheme.Bronze);
            ui.Rect(x + 3f, y + 3f, width - 6f, 1f, new Color(226, 190, 112, 105));
            UiTheme.DrawCornerOrnaments(ui, x, y, width, height, new Color(196, 150, 78, 220));
            var scroll = UiAssets.Icon("missions");
            if (scroll != null)
            {
                ui.Image(scroll, x + 6f, y + 5f, 14f, 14f);
            }

            for (int i = 0; i < lines.Count; i++)
            {
                float lineY = y + 4f + i * 14f;
                if (lineY + 13f > y + height)
                {
                    break;
                }

                if (i > 0)
                {
                    UiTheme.DrawDiamond(ui, x + 28f, y + 10f + i * 14f, 2.5f, colors[i]);
                }

                ui.Text(lines[i], x + 34f, lineY, colors[i], 1f, UiTextAlign.Left, true);
            }

            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
            MenuIconButton(ui, x + width - 30f, y + 3f, 22f, 22f, "panel_hide", _game.ToggleObjectivesHud, Loc.T("hud.hide_objectives_tip"));
            float notifyY = y + height + 8f;
            DrawNotificationsHudAt(ui, frame, x, notifyY, width);
        }

        /// <summary>
        /// Draws the notifications hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawNotificationsHud(UiBatch ui, HudFrame frame)
        {
            // Notifications are drawn under the objectives panel by DrawObjectivesHud.
        }

        /// <summary>
        /// Draws the notifications hud at using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawNotificationsHudAt(UiBatch ui, HudFrame frame, float x, float y, float width)
        {
            int shown = Math.Min(4, _notifications.Count);
            float bottomLimit = HudPanelsBottom(frame);
            int wrapChars = Math.Clamp((int) ((width - 32f) / BitmapFont.Advance), 20, 34);
            for (int i = 0; i < shown; i++)
            {
                Notification notification = _notifications[_notifications.Count - 1 - i];
                string text = notification.Resolve();
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                List<string> wrapped = Wrap(text, wrapChars).ToList();
                float h = wrapped.Count * 14f + 7f;
                if (y + h > bottomLimit)
                {
                    break;
                }

                Color accent = notification.Kind == AlertKind.Danger ? UiTheme.Danger : notification.Kind == AlertKind.Warning ? UiTheme.Warning : notification.Kind == AlertKind.Success ? UiTheme.Good : UiTheme.Info;
                ui.Rect(x + 2f, y + 2f, width, h, new Color(0, 0, 0, 95));
                ui.Rect(x, y, width, h, new Color(10, 12, 16, 255));
                ui.Rect(x, y, 3f, h, accent);
                ui.Rect(x + 3f, y, width - 3f, 1f, new Color(146, 112, 62, 115));
                UiTheme.DrawDiamond(ui, x + 15f, y + 10f, 3f, accent);
                for (int j = 0; j < wrapped.Count; j++)
                {
                    ui.Text(UiTheme.FitTextExact(wrapped[j], width - 34f, 1f), x + 26f, y + 3f + j * 14f, notification.Kind == AlertKind.Danger ? UiTheme.Danger : UiTheme.Parchment, 1f, UiTextAlign.Left, true);
                }

                if (notification.HasJump)
                {
                    float jx = notification.JumpX;
                    float jy = notification.JumpY;
                    _regions.Add(new Region
                    {
                        X = x, Y = y, W = width, H = h,
                        OnClick = () =>
                        {
                            _game.Camera.MoveTo(jx, jy);
                            _game.Audio?.PlayUi("minimap.ping", 0.65f);
                        }
                    });
                }
                else
                {
                    _regions.Add(new Region { X = x, Y = y, W = width, H = h, OnClick = () => { } });
                }

                y += h + 3f;
            }
        }

        // ------------------------------------------------------------------
        // Bottom HUD: circular minimap, portrait, info, group portraits, grid
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the bottom hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawBottomHud(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float bottom = h - HudBarHeight;
            if (_game.BottomHudHidden)
            {
                ui.Rect(0f, bottom + HudBarHeight - 8f, w, 12f, new Color(12, 15, 18, 240));
                DrawMinimapHud(ui, frame, world, bottom);
                MenuButton(ui, w - 178f, bottom + 104f, 164f, 32f, Loc.T("hud.show_panels"), _game.ToggleBottomHud, "panel_show", false, true, Loc.T("hud.show_panels_tip"), 0.82f);
                return;
            }

            // Floating ornate panels leave the battlefield visible like the original HUD.
            ui.Rect(0f, bottom, w, 32f, new Color(5, 8, 10, 235));
            ui.Rect(0f, bottom + 32f, w, 64f, new Color(5, 8, 10, 235));
            ui.Rect(0f, bottom + 96f, w, HudBarHeight + 4f - 96f, new Color(5, 8, 10, 242));

            DrawMinimapHud(ui, frame, world, bottom);

            int humanId = world.LocalPlayerId;
            List<Unit> ownUnits = _game.Selection.OwnUnits(world, humanId);
            Building ownBuilding = _game.Selection.OwnBuilding(world, humanId);
            Unit inspected = null;
            if (ownUnits.Count == 0 && ownBuilding == null && _game.Selection.UnitIds.Count > 0)
            {
                world.TryGetUnit(_game.Selection.UnitIds[0], out inspected);
            }

            float gridPanelX = w - 228f;
            float infoRight = gridPanelX - 8f;
            float portraitX = 208f;
            float portraitY = bottom + 10f;
            float portraitW = 96f;
            float portraitH = 132f;
            float infoX = 312f;
            float infoY = bottom + 10f;
            float infoH = 132f;
            float availableInfo = MathF.Min(780f, MathF.Max(140f, infoRight - infoX));
            bool multiple = ownUnits.Count > 1;
            float groupW = 0f;
            float infoW;
            if (multiple)
            {
                groupW = Math.Clamp(availableInfo * 0.35f, 110f, 360f);
                if (availableInfo - groupW - 8f < 320f)
                {
                    groupW = MathF.Max(100f, availableInfo - 328f);
                }

                infoW = MathF.Max(200f, availableInfo - groupW - 8f);
                if (groupW < 44f)
                {
                    groupW = 0f;
                    infoW = availableInfo;
                }
            }
            else
            {
                infoW = availableInfo;
            }

            UiTheme.DrawPanel(ui, portraitX, portraitY, portraitW, portraitH, true);
            _regions.Add(new Region { X = portraitX, Y = portraitY, W = portraitW, H = portraitH, OnClick = () => { } });
            DrawSelectionInfoHud(ui, world, humanId, ownUnits, ownBuilding, inspected, portraitX, portraitY, portraitW, portraitH, infoX, infoY, infoW, infoH);

            // Group portraits fill the space between the selection info and the command grid.
            float groupX = infoX + infoW + 8f;
            if (groupW > 44f && multiple)
            {
                UiTheme.DrawPanel(ui, groupX, bottom + 10f, groupW, 132f, true);
                _regions.Add(new Region { X = groupX, Y = bottom + 10f, W = groupW, H = 132f, OnClick = () => { } });
                int maxPortraits = Math.Max(1, (int) ((groupW - 16f) / 46f));
                int shown = Math.Min(ownUnits.Count, maxPortraits * 2);
                for (int i = 0; i < shown; i++)
                {
                    Unit unit = ownUnits[i];
                    int col = i % maxPortraits;
                    int row = i / maxPortraits;
                    float px = groupX + 8f + col * 46f;
                    float py = bottom + 18f + row * 62f;
                    UiTheme.DrawPortrait(ui, UiAssets.Portrait(unit.Def.Sprite), px, py, 40f, 50f, unit.Hp / MathF.Max(1f, unit.MaxHp), unit.VeteranLevel > 1);
                    Unit captured = unit;
                    _regions.Add(new Region
                    {
                        X = px, Y = py, W = 40f, H = 50f, Tooltip = Loc.T(unit.Def.Name),
                        OnClick = () =>
                        {
                            _game.Selection.SetUnits(new[] { captured.Id }, false);
                            _game.Audio?.PlayUi("select.unit");
                        }
                    });
                }

                if (ownUnits.Count > shown)
                {
                    ui.Text("+" + (ownUnits.Count - shown), groupX + groupW - 8f, bottom + 124f, UiTheme.GoldBright, 0.95f, UiTextAlign.Right, true);
                }
            }

            DrawCommandGridHud(ui, world, humanId, ownUnits, ownBuilding, inspected, gridPanelX, bottom + 6f, 224f, 140f);
        }

        /// <summary>
        /// Draws the minimap hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        /// <param name="bottom">The bottom</param>
        private void DrawMinimapHud(UiBatch ui, HudFrame frame, SimWorld world, float bottom)
        {
            MapGrid map = world.Map;
            float mx = MinimapX;
            float my = bottom + MinimapYOffset;
            float mw = MinimapWidth;
            float mh = MinimapHeight;
            float cellW = mw / map.Width;
            float cellH = mh / map.Height;
            ui.Rect(28f, bottom + 16f, 136f, 136f, new Color(0, 0, 0, 100));

            int humanId = world.LocalPlayerId;
            if (_game.MinimapShowTerrain)
            {
                EnsureMinimapTerrainRuns(map);
                for (int i = 0; i < _minimapTerrainRuns.Count; i++)
                {
                    MinimapTerrainRun run = _minimapTerrainRuns[i];
                    ui.Rect(mx + run.Start * cellW, my + run.Row * cellH, (run.End - run.Start) * cellW + 0.6f, cellH + 0.6f,
                        MinimapTerrainColor(run.Terrain));
                }
            }
            else
            {
                ui.Rect(mx, my, mw, mh, new Color(26, 31, 36, 255));
            }

            foreach (ResourceNode node in world.Nodes)
            {
                if (node.Depleted || node.Covered || !world.IsCellExploredTo(humanId, node.Col, node.Row)) continue;
                Color nodeColor = node.IsGold ? UiTheme.Gold : node.IsHunt ? new Color(206, 132, 74, 255) : new Color(60, 116, 58, 255);
                ui.Rect(mx + node.Col * cellW, my + node.Row * cellH, 1.6f, 1.6f, nodeColor);
            }

            foreach (Building building in world.Buildings)
            {
                if (building.IsDead || !world.IsBuildingVisibleTo(building, humanId)) continue;
                Color color = _game.MinimapAllyColors
                    ? world.AreAllied(building.OwnerId, humanId) ? UiTheme.Good : UiTheme.Danger
                    : MinimapArmyColor(building.OwnerId);
                ui.Rect(mx + building.Col * cellW, my + building.Row * cellH, building.Width * cellW, building.Height * cellH, color);
            }

            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || !world.IsUnitVisibleTo(unit, humanId)) continue;
                bool idleWorker = unit.OwnerId == humanId && unit.Def.IsWorker && unit.Order == UnitOrder.None && unit.State == UnitState.Idle;
                Color color = idleWorker ? UiTheme.GoldBright
                    : _game.MinimapAllyColors ? world.AreAllied(unit.OwnerId, humanId) ? UiTheme.Good : UiTheme.Danger
                    : MinimapArmyColor(unit.OwnerId);
                float size = unit.Def.IsHero || idleWorker ? 3.4f : 2.5f;
                ui.Rect(mx + unit.Pos.X * cellW - size * 0.5f, my + unit.Pos.Y * cellH - size * 0.5f, size, size, color);
            }

            VisibilityGrid fog = world.VisibilityFor(humanId);
            if (fog != null)
            {
                EnsureMinimapFogRuns(world, humanId);
                Color unknown = new Color(5, 7, 10, 238);
                Color explored = new Color(5, 7, 10, 118);
                for (int i = 0; i < _minimapFogRuns.Count; i++)
                {
                    MinimapFogRun run = _minimapFogRuns[i];
                    ui.Rect(mx + run.Start * cellW, my + run.Row * cellH, (run.End - run.Start) * cellW + 0.6f, cellH + 0.6f,
                        run.State == VisibilityState.Unknown ? unknown : explored);
                }
            }

            foreach (MinimapPing ping in _pings)
            {
                float alpha = MathF.Min(1f, ping.TimeLeft / 1.5f);
                Color pingColor = new Color(ping.Color.R, ping.Color.G, ping.Color.B, (int) (255 * Math.Clamp(alpha, 0.25f, 1f)));
                ui.Rect(mx + ping.X * cellW - 2f, my + ping.Y * cellH - 2f, 4f, 4f, pingColor);
            }

            CameraRig camera = _game.Camera;
            float vx = (camera.CenterX - camera.VisibleWidth * 0.5f) / map.Width * mw;
            float vy = (camera.CenterY - camera.VisibleHeight * 0.5f) / map.Height * mh;
            float vw = MathF.Max(4f, camera.VisibleWidth / map.Width * mw);
            float vh = MathF.Max(4f, camera.VisibleHeight / map.Height * mh);
            vx = Math.Clamp(vx, 0f, mw - 1f);
            vy = Math.Clamp(vy, 0f, mh - 1f);
            float topLeftX = mx + vx + vw * 0.08f;
            float topRightX = mx + vx + vw * 0.92f;
            float bottomLeftX = mx + vx;
            float bottomRightX = mx + vx + vw;
            float topY = my + vy;
            float bottomY = my + vy + vh;
            Color frustum = new Color(245, 238, 210, 230);
            ui.Line(topLeftX, topY, topRightX, topY, 1.4f, frustum);
            ui.Line(topRightX, topY, bottomRightX, bottomY, 1.4f, frustum);
            ui.Line(bottomRightX, bottomY, bottomLeftX, bottomY, 1.4f, frustum);
            ui.Line(bottomLeftX, bottomY, topLeftX, topY, 1.4f, frustum);

            var ring = UiAssets.Load("ui_minimap_ring.bmp");
            if (ring != null)
            {
                ui.Image(ring, 20f, bottom, 152f, 152f);
            }

            _regions.Add(new Region
            {
                X = 22f,
                Y = bottom + 2f,
                W = 148f,
                H = 148f,
                Tooltip = Loc.T("tip.minimap"),
                OnClick = () =>
                {
                    if (TryMinimapToSim(_pointerX, _pointerY, map, out float simX, out float simY))
                    {
                        _game.Camera.MoveTo(simX, simY);
                        _game.Audio?.PlayUi("ui.click", 0.6f);
                    }
                }
            });

            float bx = 178f;
            float bh = 22f;
            ui.Rect(bx - 3f, bottom + 2f, 30f, 148f, new Color(8, 10, 13, 255));
            ui.Rect(bx - 3f, bottom + 2f, 30f, 1f, new Color(168, 128, 68, 230));
            ui.Rect(bx - 3f, bottom + 2f, 1f, 148f, new Color(168, 128, 68, 200));
            ui.Rect(bx - 3f, bottom + 149f, 30f, 1f, new Color(40, 28, 18, 230));
            string[] sideIcons = { "home", "map", "color", "chat", "diplomacy", "panel_hide" };
            string[] sideTips =
            {
                Loc.T("hud.home_tip"), Loc.T("hud.minimap_terrain_tip"), Loc.T("hud.minimap_color_tip"),
                Loc.T("hud.chat_tip"), Loc.T("hud.diplomacy_tip"), Loc.T("hud.hide_panels_tip")
            };
            Action[] sideActions =
            {
                _game.ResetCameraToBase, _game.ToggleMinimapTerrain, _game.ToggleMinimapColorMode,
                _game.ToggleChat, _game.ToggleDiplomacy, _game.ToggleBottomHud
            };
            bool[] sideActive =
            {
                false, _game.MinimapShowTerrain, _game.MinimapAllyColors, _game.ChatVisible, _game.DiplomacyVisible, false
            };
            for (int i = 0; i < sideIcons.Length; i++)
            {
                MenuIconButton(ui, bx, bottom + 4f + i * 23f, 24f, bh, sideIcons[i], sideActions[i], sideTips[i], sideActive[i]);
            }
        }

        /// <summary>
        /// Minimaps the army color using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <returns>The color</returns>
        private static Color MinimapArmyColor(int playerId)
        {
            switch (((playerId % 3) + 3) % 3)
            {
                case 1: return new Color(98, 148, 224, 255);
                case 2: return new Color(224, 190, 98, 255);
                default: return new Color(226, 96, 78, 255);
            }
        }

        /// <summary>
        /// Minimaps the terrain color using the specified terrain
        /// </summary>
        /// <param name="terrain">The terrain</param>
        /// <returns>The color</returns>
        private static Color MinimapTerrainColor(char terrain)
        {
            switch (terrain)
            {
                case '~': return new Color(30, 70, 104, 255);
                case '#': return new Color(76, 72, 68, 255);
                case ',': return new Color(168, 146, 102, 255);
                case 'f': return new Color(46, 82, 42, 255);
                default: return new Color(76, 112, 54, 255);
            }
        }

        /// <summary>
        /// Draws the selection info hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="humanId">The human id</param>
        /// <param name="ownUnits">The own units</param>
        /// <param name="ownBuilding">The own building</param>
        /// <param name="inspected">The inspected</param>
        /// <param name="portraitX">The portrait</param>
        /// <param name="portraitY">The portrait</param>
        /// <param name="portraitW">The portrait</param>
        /// <param name="portraitH">The portrait</param>
        /// <param name="infoX">The info</param>
        /// <param name="infoY">The info</param>
        /// <param name="infoW">The info</param>
        /// <param name="infoH">The info</param>
        private void DrawSelectionInfoHud(UiBatch ui, SimWorld world, int humanId, List<Unit> ownUnits, Building ownBuilding, Unit inspected,
            float portraitX, float portraitY, float portraitW, float portraitH, float infoX, float infoY, float infoW, float infoH)
        {
            ui.Rect(infoX + 3f, infoY + 4f, infoW, infoH, new Color(0, 0, 0, 130));
            ui.Rect(infoX, infoY, infoW, infoH, new Color(12, 15, 19, 255));
            ui.Rect(infoX, infoY, infoW, 2f, new Color(176, 134, 70, 238));
            ui.Rect(infoX, infoY + infoH - 2f, infoW, 2f, new Color(40, 28, 18, 240));
            ui.Rect(infoX, infoY, 2f, infoH, new Color(108, 84, 48, 230));
            ui.Rect(infoX + infoW - 2f, infoY, 2f, infoH, new Color(30, 24, 18, 240));
            ui.Rect(infoX + 4f, infoY + 4f, infoW - 8f, 1f, new Color(226, 190, 112, 85));
            UiTheme.DrawCornerOrnaments(ui, infoX, infoY, infoW, infoH, new Color(186, 142, 74, 210));
            _regions.Add(new Region { X = infoX, Y = infoY, W = infoW, H = infoH, OnClick = () => { } });

            float textMax = MathF.Max(80f, infoW - 20f);
            if (ownUnits.Count > 0)
            {
                Unit first = ownUnits[0];
                UiTheme.DrawPortrait(ui, UiAssets.Portrait(first.Def.Sprite), portraitX + 8f, portraitY + 8f, 80f, 80f, first.Hp / MathF.Max(1f, first.MaxHp), true);
                string title = ownUnits.Count > 1 ? Loc.T("hud.selected_forces") + " x" + ownUnits.Count : Loc.T(first.Def.Name);
                ui.Text(UiTheme.FitTextExact(title, portraitW - 8f, 0.84f), portraitX + portraitW * 0.5f, portraitY + 96f, UiTheme.Gold, 0.84f, UiTextAlign.Center, true);
                string levelLine = Loc.T("hud.unit_level", first.Level) + (first.VeteranLevel > 1 ? "  V" + first.VeteranLevel : "");
                ui.Text(UiTheme.FitTextExact(levelLine, portraitW - 8f, 0.8f), portraitX + portraitW * 0.5f, portraitY + 113f, UiTheme.Dim, 0.8f, UiTextAlign.Center, false);

                ui.Text(UiTheme.FitTextExact(Loc.T(first.Def.Name), textMax, 1.05f), infoX + 10f, infoY + 7f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                EquipmentDef primary = world.Db.EquipmentById(first.Loadout.Primary);
                string statsLine = Loc.T("hud.unit_stats_compact", first.Hp.ToString("0"), first.MaxHp.ToString("0"), primary.Damage.ToString("0.#"), DamageTypeName(primary.DamageType), primary.Range.ToString("0.#"));
                ui.Text(UiTheme.FitTextExact(statsLine, textMax, 0.95f), infoX + 10f, infoY + 24f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
                string statusLine = Loc.T("hud.unit_status_compact", (world.GetUnitArmor(first) * 100f).ToString("0"), first.Def.Speed.ToString("0.#"), StanceName(first.Stance), FormationName(first.Formation));
                ui.Text(UiTheme.FitTextExact(statusLine, textMax, 0.92f), infoX + 10f, infoY + 38f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                if (first.IsRetraining)
                {
                    string retraining = Loc.T("hud.retraining_status", (int) MathF.Ceiling(first.RetrainRemaining));
                    ui.Text(UiTheme.FitTextExact(retraining, textMax, 0.95f), infoX + 10f, infoY + 53f, UiTheme.Warning, 0.95f, UiTextAlign.Left, false);
                    float fraction = first.RetrainTotal > 0f ? 1f - first.RetrainRemaining / first.RetrainTotal : 1f;
                    UiTheme.DrawBar(ui, infoX + 10f, infoY + 68f, MathF.Min(180f, infoW - 24f), 5f, fraction, UiTheme.Info);
                }
                else if (first.Def.IsHero)
                {
                    int xp = (int) MathF.Round(first.Xp);
                    ui.Text(UiTheme.FitTextExact(Loc.T("hud.xp") + " " + xp + "  " + Loc.T("hud.hero_level", first.Level), textMax, 0.95f), infoX + 10f, infoY + 53f, UiTheme.GoldBright, 0.95f, UiTextAlign.Left, false);
                    int maxXp = first.Level >= 6 ? 1000 : 1000;
                    UiTheme.DrawBar(ui, infoX + 10f, infoY + 68f, MathF.Min(180f, infoW - 24f), 5f, Math.Clamp(first.Xp / MathF.Max(1f, maxXp), 0f, 1f), UiTheme.Gold);
                }
                else if (first.Def.IsWorker)
                {
                    string job = first.State == UnitState.Working && first.WorkBuildingId >= 0 && world.TryGetBuilding(first.WorkBuildingId, out Building work)
                        ? Loc.T("hud.working_at", work.Def.Name) : StateName(first);
                    string carry = first.CarryAmount > 0.5f ? Loc.T("hud.carry_wood", first.CarryAmount.ToString("0"), first.Def.CarryCapacity) : Loc.T("hud.carry_empty");
                    ui.Text(UiTheme.FitTextExact(job + "  " + carry, textMax, 0.92f), infoX + 10f, infoY + 53f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                }
                else
                {
                    ui.Text(UiTheme.FitTextExact(StateName(first), textMax, 0.95f), infoX + 10f, infoY + 53f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
                }

                bool sameType = ownUnits.TrueForAll(u => u.DefId == first.DefId);
                bool designable = UnitDesigner.CanDesign(first.Def);
                bool showRetrainButton = designable && sameType && !first.IsRetraining;
                float retrainButtonW = 132f;
                float retrainX = infoX + infoW - retrainButtonW - 10f;
                float equipWidth = showRetrainButton ? infoW - 16f - retrainButtonW - 16f : infoW - 16f;
                float rowY = infoY + 72f;
                if (first.Def.CanEquipWeapons)
                {
                    DrawHudEquipRow(ui, world, Loc.T("equip.primary"), first.Loadout.Primary, infoX + 8f, equipWidth, rowY);
                    rowY += 16f;
                    DrawHudEquipRow(ui, world, Loc.T("equip.secondary"), first.Loadout.Secondary, infoX + 8f, equipWidth, rowY);
                    rowY += 16f;
                }

                if (first.Def.CanEquipShield)
                {
                    DrawHudEquipRow(ui, world, Loc.T("equip.shield"), first.Loadout.Shield, infoX + 8f, equipWidth, rowY);
                }
                else if (first.Def.IsWorker)
                {
                    MenuIconButton(ui, infoX + infoW - 36f, infoY + 80f, 26f, 24f, "repair", _game.ToggleAutoRepair, Loc.T("tip.auto_repair"), _game.AutoRepair);
                }

                if (showRetrainButton)
                {
                    MenuButton(ui, retrainX, infoY + 70f, retrainButtonW, 44f, Loc.T("cmd.retrain"), _game.OpenRetrainDesigner, "train", false, true, Loc.T("tip.retrain"), 0.82f);
                }
            }
            else if (ownBuilding != null)
            {
                UiTheme.DrawPortrait(ui, UiAssets.Portrait("b_" + ownBuilding.DefId + ".bmp"), portraitX + 8f, portraitY + 8f, 80f, 80f, ownBuilding.Hp / MathF.Max(1f, ownBuilding.MaxHp), true);
                ui.Text(UiTheme.FitTextExact(Loc.T(ownBuilding.Def.Name), portraitW - 8f, 0.84f), portraitX + portraitW * 0.5f, portraitY + 96f, UiTheme.Gold, 0.84f, UiTextAlign.Center, true);
                string buildState = ownBuilding.Complete ? Loc.T("hud.health") : Loc.T("hud.work_progress", (int) (ownBuilding.BuildProgress * 100f));
                ui.Text(UiTheme.FitTextExact(buildState, portraitW - 8f, 0.8f), portraitX + portraitW * 0.5f, portraitY + 113f, UiTheme.Dim, 0.8f, UiTextAlign.Center, false);

                ui.Text(UiTheme.FitTextExact(Loc.T(ownBuilding.Def.Name), textMax, 1.05f), infoX + 10f, infoY + 7f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                string health = ownBuilding.Complete
                    ? Loc.T("hud.building_health", ownBuilding.Hp, ownBuilding.MaxHp)
                    : Loc.T("hud.building_construction", (int) (ownBuilding.BuildProgress * 100f), ownBuilding.Hp, ownBuilding.MaxHp);
                ui.Text(UiTheme.FitTextExact(health, textMax, 0.95f), infoX + 10f, infoY + 24f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
                if (ownBuilding.Complete && ownBuilding.Def.WorkerSlots > 0)
                {
                    string workers = Loc.T("hud.workers_label") + " " + ownBuilding.Workers.Count + "/" + ownBuilding.Def.WorkerSlots;
                    ui.Text(UiTheme.FitTextExact(workers, textMax - 110f, 0.92f), infoX + 10f, infoY + 38f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                    int slots = Math.Min(8, ownBuilding.Def.WorkerSlots);
                    for (int wi = 0; wi < slots; wi++)
                    {
                        float px = infoX + infoW - 12f - (slots - wi) * 11f;
                        bool occupied = wi < ownBuilding.Workers.Count;
                        ui.Rect(px, infoY + 39f, 8f, 8f, occupied ? UiTheme.GoldBright : new Color(22, 26, 30, 255));
                        ui.Rect(px, infoY + 39f, 8f, 1f, occupied ? UiTheme.Gold : UiTheme.Bronze);
                        ui.Rect(px, infoY + 46f, 8f, 1f, UiTheme.SteelDeep);
                    }
                }

                if (!string.IsNullOrEmpty(ownBuilding.UpgradingTo))
                {
                    string upgrading = Loc.T("hud.building_upgrading", ownBuilding.UpgradingTo, (int) ((1f - ownBuilding.UpgradeRemaining / MathF.Max(0.01f, ownBuilding.UpgradeTotal)) * 100f), (int) MathF.Ceiling(ownBuilding.UpgradeRemaining));
                    ui.Text(UiTheme.FitTextExact(upgrading, textMax, 0.92f), infoX + 10f, infoY + 53f, UiTheme.Warning, 0.92f, UiTextAlign.Left, false);
                    UiTheme.DrawBar(ui, infoX + 10f, infoY + 68f, MathF.Min(180f, infoW - 24f), 5f, 1f - ownBuilding.UpgradeRemaining / MathF.Max(0.01f, ownBuilding.UpgradeTotal), UiTheme.Warning);
                }
                else if (ownBuilding.Queue.Count > 0)
                {
                    QueueItem head = ownBuilding.Queue[0];
                    ui.Text(UiTheme.FitTextExact(Loc.T("hud.queue_progress", QueueName(world, head), (int) MathF.Ceiling(head.Remaining)), textMax, 0.92f), infoX + 10f, infoY + 53f, UiTheme.Info, 0.92f, UiTextAlign.Left, false);
                    int rows = Math.Min(2, ownBuilding.Queue.Count);
                    float qy = infoY + 70f;
                    for (int qi = 0; qi < rows; qi++)
                    {
                        int index = qi;
                        string rowText = Loc.T("hud.queue_row", qi + 1, QueueName(world, ownBuilding.Queue[qi]), (int) MathF.Ceiling(ownBuilding.Queue[qi].Remaining));
                        ui.Text(UiTheme.FitTextExact(rowText, textMax - 34f, 0.92f), infoX + 10f, qy, qi == 0 ? UiTheme.Parchment : UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                        MenuIconButton(ui, infoX + infoW - 32f, qy - 3f, 22f, 18f, "cross", () => _game.CancelQueue(ownBuilding.Id, index), Loc.T("tip.cancel_queue"));
                        qy += 17f;
                    }
                }
                else
                {
                    string hint = !ownBuilding.Complete ? Loc.T("cmd.site_1")
                        : ownBuilding.Def.IsGate ? Loc.T(ownBuilding.GateOpen ? "hud.gate_open" : "hud.gate_closed")
                        : ownBuilding.Def.IsTower ? Loc.T("hud.tower_garrison", ownBuilding.Garrison.Count, ownBuilding.Def.GarrisonCapacity)
                        : ownBuilding.Def.WorkerSlots > 0 ? Loc.T("hud.building_hint_workers")
                        : ownBuilding.Def.Trains.Count > 0 || ownBuilding.Def.Research ? Loc.T("hud.building_hint_production")
                        : Loc.T("cmd.no_commands_line");
                    int wrapChars = Math.Clamp((int) ((infoW - 24f) / BitmapFont.Advance), 32, 72);
                    int line = 0;
                    foreach (string wrapped in Wrap(hint, wrapChars))
                    {
                        if (line >= 3) break;
                        ui.Text(UiTheme.FitTextExact(wrapped, infoW - 24f, 0.92f), infoX + 10f, infoY + 54f + line * 15f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                        line++;
                    }
                }
            }
            else if (inspected != null)
            {
                UiTheme.DrawPortrait(ui, UiAssets.Portrait(inspected.Def.Sprite), portraitX + 8f, portraitY + 8f, 80f, 80f, inspected.Hp / MathF.Max(1f, inspected.MaxHp), false);
                ui.Text(UiTheme.FitTextExact(Loc.T(inspected.Def.Name), portraitW - 8f, 0.84f), portraitX + portraitW * 0.5f, portraitY + 96f, UiTheme.Danger, 0.84f, UiTextAlign.Center, true);
                ui.Text(UiTheme.FitTextExact(Loc.T(inspected.Def.Name) + Loc.T("hud.enemy"), textMax, 1.05f), infoX + 10f, infoY + 7f, UiTheme.Danger, 1.05f, UiTextAlign.Left, true);
                string enemyInfo = Loc.T("hud.enemy_unit_info", inspected.Hp, inspected.MaxHp, ArmorTypeName(inspected.Def.ArmorType), world.GetUnitArmor(inspected) * 100f);
                ui.Text(UiTheme.FitTextExact(enemyInfo, textMax, 0.92f), infoX + 10f, infoY + 24f, UiTheme.Parchment, 0.92f, UiTextAlign.Left, false);
                int wrapChars = Math.Clamp((int) ((infoW - 24f) / BitmapFont.Advance), 32, 72);
                int line = 0;
                foreach (string wrapped in Wrap(Loc.T(inspected.Def.Description), wrapChars))
                {
                    if (line >= 4) break;
                    ui.Text(UiTheme.FitTextExact(wrapped, infoW - 24f, 0.92f), infoX + 10f, infoY + 44f + line * 15f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
                    line++;
                }

                ui.Text(UiTheme.FitTextExact(Loc.T("hud.enemy_unit_hint"), textMax, 0.92f), infoX + 10f, infoY + 112f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
            }
            else
            {
                UiTheme.DrawPortrait(ui, null, portraitX + 8f, portraitY + 8f, 80f, 80f, -1f, false);
                ui.Text(Loc.T("hud.no_selection"), infoX + 10f, infoY + 8f, UiTheme.Gold, 1f, UiTextAlign.Left, false);
                int wrapChars = Math.Clamp((int) ((infoW - 24f) / BitmapFont.Advance), 32, 74);
                int line = 0;
                foreach (string raw in new[] { Loc.T("hud.no_selection_1"), Loc.T("hud.no_selection_2"), Loc.T("hud.no_selection_3"), Loc.T("hud.no_selection_4") })
                {
                    foreach (string wrapped in Wrap(raw, wrapChars))
                    {
                        if (line >= 6) break;
                        ui.Text(UiTheme.FitTextExact(wrapped, infoW - 24f, 0.95f), infoX + 10f, infoY + 26f + line * 15f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
                        line++;
                    }

                    if (line >= 6) break;
                }

                if (line < 7)
                {
                    ui.Text(UiTheme.FitTextExact(Loc.T("hud.no_selection_5"), infoW - 24f, 0.95f), infoX + 10f, infoY + 26f + line * 15f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
                }
            }
        }

        /// <summary>
        /// Draws the hud equip row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="label">The label</param>
        /// <param name="equipmentId">The equipment id</param>
        /// <param name="x">The </param>
        /// <param name="width">The width</param>
        /// <param name="y">The </param>
        private void DrawHudEquipRow(UiBatch ui, SimWorld world, string label, string equipmentId, float x, float width, float y)
        {
            if (!string.IsNullOrEmpty(equipmentId))
            {
                var icon = UiAssets.EquipmentIcon(equipmentId);
                if (icon != null)
                {
                    ui.Image(icon, x, y - 2f, 16f, 16f);
                }
            }

            ui.Text(UiTheme.FitTextExact(label + ":", 66f, 0.82f), x + 18f, y + 1f, UiTheme.Dim, 0.82f, UiTextAlign.Left, false);
            string name = string.IsNullOrEmpty(equipmentId) ? Loc.T("hud.designer_empty") : EquipmentLabel(world, equipmentId);
            ui.Text(UiTheme.FitTextExact(name, MathF.Max(24f, width - 90f), 0.88f), x + 88f, y + 1f, string.IsNullOrEmpty(equipmentId) ? UiTheme.Dim : UiTheme.Parchment, 0.88f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the retraining grid hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="unit">The unit</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawRetrainingGridHud(UiBatch ui, Unit unit, float x, float y, float w, float h)
        {
            float gx = x + 12f;
            float gy = y + 12f;
            float innerW = w - 24f;
            ui.Text(UiTheme.FitTextExact(Loc.T("hud.retraining_title"), innerW, 1f), gx, gy, UiTheme.Info, 1f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitTextExact(Loc.T("hud.retraining_target", Loc.T(unit.Def.Name)), innerW, 0.86f), gx, gy + 17f, UiTheme.Parchment, 0.86f, UiTextAlign.Left, false);
            float fraction = unit.RetrainTotal > 0f ? Math.Clamp(1f - unit.RetrainRemaining / unit.RetrainTotal, 0f, 1f) : 1f;
            UiTheme.DrawBar(ui, gx, gy + 36f, innerW, 8f, fraction, UiTheme.Info);
            ui.Text(UiTheme.FitTextExact(Loc.T("hud.retraining_remaining", (int) MathF.Ceiling(unit.RetrainRemaining)), innerW, 0.9f), gx, gy + 50f, UiTheme.GoldBright, 0.9f, UiTextAlign.Left, true);
            int chars = Math.Clamp((int) (innerW / (BitmapFont.Advance * 0.86f)), 24, 60);
            int line = 0;
            foreach (string wrapped in Wrap(Loc.T("hud.retraining_hint"), chars))
            {
                if (line >= 3) break;
                ui.Text(UiTheme.FitTextExact(wrapped, innerW, 0.86f), gx, gy + 68f + line * 14f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
                line++;
            }
        }

        /// <summary>
        /// Draws the command grid hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="humanId">The human id</param>
        /// <param name="ownUnits">The own units</param>
        /// <param name="ownBuilding">The own building</param>
        /// <param name="inspected">The inspected</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawCommandGridHud(UiBatch ui, SimWorld world, int humanId, List<Unit> ownUnits, Building ownBuilding, Unit inspected, float x, float y, float w, float h)
        {
            UiTheme.DrawPanel(ui, x, y, w, h, true);
            _regions.Add(new Region { X = x, Y = y, W = w, H = h, OnClick = () => { } });
            if (ownUnits.Count > 0 && ownUnits.TrueForAll(u => u.IsRetraining))
            {
                DrawRetrainingGridHud(ui, ownUnits[0], x, y, w, h);
                return;
            }

            if (ownUnits.Count > 0)
            {
                ownUnits = ownUnits.FindAll(u => !u.IsRetraining);
                if (ownUnits.Count == 0)
                {
                    return;
                }
            }

            float gx = x + 10f;
            float gy = y + 10f;
            float cw = 48f;
            float ch = 36f;
            float gap = 4f;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    float ex = gx + col * (cw + gap);
                    float ey = gy + row * (ch + gap);
                    ui.Rect(ex, ey, cw, ch, new Color(9, 12, 16, 255));
                    ui.Rect(ex, ey, cw, 2f, new Color(102, 84, 52, 238));
                    ui.Rect(ex, ey, 2f, ch, new Color(94, 76, 46, 220));
                    ui.Rect(ex + cw - 1f, ey, 1f, ch, new Color(28, 20, 13, 240));
                    ui.Rect(ex, ey + ch - 1f, cw, 1f, new Color(28, 20, 13, 240));
                    ui.Rect(ex + 3f, ey + 3f, cw - 6f, 1f, new Color(255, 234, 184, 36));
                }
            }

            int cell = 0;
            Action<int, string, string, string, Action, bool, bool, float, string> add = (index, icon, portrait, tooltip, action, active, enabled, progress, label) =>
            {
                int col = index % 4;
                int row = index / 4;
                float px = gx + col * (cw + gap);
                float py = gy + row * (ch + gap);
                HudActionCell(ui, px, py, cw, ch, icon, portrait, tooltip, action, active, enabled, label, progress);
            };

            if (ownUnits.Count > 0)
            {
                Unit pendingHero = ownUnits.Find(u => u.Def.IsHero && u.PendingSkillPicks > 0);
                if (pendingHero != null)
                {
                    List<HeroSkillDef> choices = world.GetHeroSkillChoices(pendingHero);
                    for (int i = 0; i < choices.Count && i < 3; i++)
                    {
                        HeroSkillDef skill = choices[i];
                        string skillId = skill.Id;
                        int heroId = pendingHero.Id;
                        string skillName = Loc.T(skill.Name);
                        add(cell++, "skill", null, Loc.T("cmd.hero_skill_tip", skill.Name, skill.Level, skill.Description), () => _game.ChooseHeroSkill(heroId, skillId), false, true, -1f, skillName.Length > 7 ? skillName.Substring(0, 7) : skillName);
                    }

                    return;
                }

                bool hasWorker = ownUnits.Exists(u => u.Def.IsWorker);
                bool hasMilitary = ownUnits.Exists(u => u.Def.IsMilitary);
                if (hasWorker && !hasMilitary)
                {
                    DrawBuildGridHud(world, humanId, add);
                    return;
                }

                Unit first = ownUnits[0];
                Unit abilityUnit = ownUnits.Find(u => u.Def.IsHero || !string.IsNullOrEmpty(u.Def.AbilityEffect));
                Stance[] stances = { Stance.Aggressive, Stance.Defensive, Stance.HoldGround, Stance.Passive };
                string[] stanceIcons = { "stance_aggressive", "stance_defensive", "stance_hold", "stance_passive" };
                string[] stanceTips = { Loc.T("tip.stance_aggressive"), Loc.T("tip.stance_defensive"), Loc.T("tip.stance_hold"), Loc.T("tip.stance_passive") };
                for (int i = 0; i < 4; i++)
                {
                    Stance stance = stances[i];
                    add(cell++, stanceIcons[i], null, stanceTips[i], () => _game.IssueStance(stance), ownUnits.TrueForAll(u => u.Stance == stance), true, -1f, null);
                }

                Formation[] formations = { Formation.Line, Formation.Column, Formation.Free };
                string[] formationIcons = { "formation_line", "formation_column", "formation_free" };
                string[] formationTips = { Loc.T("tip.formation_line"), Loc.T("tip.formation_column"), Loc.T("tip.formation_free") };
                for (int i = 0; i < 3; i++)
                {
                    Formation form = formations[i];
                    add(cell++, formationIcons[i], null, formationTips[i], () => _game.IssueFormation(form), ownUnits.TrueForAll(u => u.Formation == form), true, -1f, null);
                }

                add(cell++, "attack_move", null, Loc.T("tip.attack_move"), _game.ToggleAttackMove, _game.AttackMoveArmed, true, -1f, null);
                add(cell++, "stop", null, Loc.T("tip.stop"), _game.IssueStop, false, true, -1f, null);
                add(cell++, "patrol", null, Loc.T("tip.patrol"), _game.TogglePatrol, _game.PatrolArmed, true, -1f, null);
                if (abilityUnit != null)
                {
                    float cd = abilityUnit.AbilityCooldownLeft;
                    float progress = cd <= 0f ? -1f : 1f - Math.Clamp(cd / MathF.Max(0.01f, abilityUnit.Def.AbilityCooldown), 0f, 1f);
                    string tip = abilityUnit.Def.IsHero
                        ? Loc.T("tip.ability", abilityUnit.Def.AbilityName, (abilityUnit.Def.AbilityMultiplier - 1f) * 100f, abilityUnit.Def.AbilityRadius, abilityUnit.Def.AbilityDuration, abilityUnit.Def.AbilityCooldown)
                        : Loc.T("tip.support_ability", abilityUnit.Def.AbilityName, abilityUnit.Def.AbilityRadius, abilityUnit.Def.AbilityCooldown);
                    add(cell++, "ability", null, tip, _game.IssueUnitAbility, cd <= 0.01f, true, progress, null);
                }
                else
                {
                    add(cell++, "weapon", null, Loc.T("tip.weapon_toggle"), _game.IssueToggleWeapon, first.WeaponPreference != WeaponPreference.Auto, true, -1f, null);
                }
            }
            else if (ownBuilding != null)
            {
                DrawBuildingGridHud(world, ownBuilding, add, ref cell);
            }
        }

        /// <summary>
        /// Draws the build grid hud using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="humanId">The human id</param>
        /// <param name="add">The add</param>
        private void DrawBuildGridHud(SimWorld world, int humanId, Action<int, string, string, string, Action, bool, bool, float, string> add)
        {
            PlayerState player = world.Player(humanId);
            List<BuildingDef> buildings = new List<BuildingDef>();
            List<BuildingDef> lockedBuildings = new List<BuildingDef>();
            foreach (BuildingDef candidate in world.Db.BuildableBuildings(player.Faction))
            {
                if (world.IsBuildingUnlocked(player, candidate))
                {
                    buildings.Add(candidate);
                }
                else
                {
                    lockedBuildings.Add(candidate);
                }
            }

            buildings.AddRange(lockedBuildings);
            int pages = Math.Max(1, (buildings.Count + 8) / 9);
            int page = Math.Clamp(_game.BuildPalettePage, 0, pages - 1);
            int start = page * 9;
            int count = Math.Min(9, buildings.Count - start);
            for (int i = 0; i < count; i++)
            {
                BuildingDef def = buildings[start + i];
                string defId = def.Id;
                bool unlocked = world.IsBuildingUnlocked(player, def);
                string tooltip = Loc.T("cmd.build_tip", def.Name, def.Description, CostFull(def.Gold, def.Wood, 0), def.BuildSeconds, def.Hp);
                if (!unlocked)
                {
                    if (!string.IsNullOrEmpty(def.RequiresBuilding) && world.Db.TryBuilding(def.RequiresBuilding, out BuildingDef required))
                    {
                        tooltip += "\n" + Loc.T("place.requires_building", required.Name);
                    }

                    if (!string.IsNullOrEmpty(def.RequiresTech) && world.Db.TryTech(def.RequiresTech, out TechDef requiredTech))
                    {
                        tooltip += "\n" + Loc.T("place.requires_tech", def.Name, requiredTech.Name);
                    }
                }

                string cost = unlocked ? CostShort(def.Gold, def.Wood, 0) : Loc.T("hud.cost_locked");
                add(i, "b_" + def.Id, null, tooltip, () => _game.BeginPlacement(defId), _game.PlacingDefId == def.Id, unlocked && world.CanAfford(player, def.Gold, def.Wood, 0), -1f, cost);
            }

            // Fourth column holds paging and worker automation toggles.
            if (pages > 1)
            {
                add(9, "arrow_left", null, Loc.T("hud.page", page + 1, pages), () => _game.CycleBuildPalette(-1), false, true, -1f, null);
                add(10, "arrow_right", null, Loc.T("hud.page", page + 1, pages), () => _game.CycleBuildPalette(1), false, true, -1f, null);
            }

            add(11, "salvage", null, Loc.T("tip.auto_salvage"), _game.ToggleAutoSalvage, _game.AutoSalvage, true, -1f, null);
        }

        /// <summary>
        /// Draws the building grid hud using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="building">The building</param>
        /// <param name="add">The add</param>
        /// <param name="cell">The cell</param>
        private void DrawBuildingGridHud(SimWorld world, Building building, Action<int, string, string, string, Action, bool, bool, float, string> add, ref int cell)
        {
            if (!building.Complete)
            {
                return;
            }

            PlayerState player = world.Player(building.OwnerId);
            if (building.Def.IsGate)
            {
                int gateId = building.Id;
                add(cell++, "b_" + building.Def.Id, null, Loc.T("tip.gate_toggle"),
                    () => _game.IssueToggleGate(gateId), building.GateOpen, true, -1f,
                    Loc.T(building.GateOpen ? "cmd.gate_close_short" : "cmd.gate_open_short"));
                return;
            }

            if (building.Def.IsTower)
            {
                int towerId = building.Id;
                if (building.Garrison.Count > 0)
                {
                    add(cell++, "b_" + building.Def.Id, null, Loc.T("tip.tower_ungarrison"),
                        () => _game.IssueUngarrison(towerId), false, true, -1f,
                        Loc.T("cmd.tower_ungarrison_short"));
                }

                return;
            }

            if (building.Def.Trains.Count > 0)
            {
                for (int i = 0; i < building.Def.Trains.Count && i < 12; i++)
                {
                    UnitDef def = world.Db.Unit(building.Def.Trains[i]);
                    bool unlocked = world.IsUnitUnlocked(player, def.Id);
                    bool fallenHero = def.IsHero && player.FallenHeroes.Contains(def.Id);
                    int reviveGold = SimWorld.HeroReviveGold(def);
                    int reviveWood = SimWorld.HeroReviveWood(def);
                    int reviveFood = SimWorld.HeroReviveFood(def);
                    bool editable = unlocked && UnitDesigner.CanDesign(def);
                    bool affordable = unlocked && (fallenHero ? world.CanAfford(player, reviveGold, reviveWood, reviveFood) : world.CanAfford(player, def.Gold, def.Wood, def.Food));
                    bool rangedUnavailable = unlocked && !fallenHero && building.Def.TrainingMode == "ranged" && !_game.HasAvailableRangedWeapon(player);
                    string defId = def.Id;
                    string tooltip = !unlocked
                        ? Loc.T("tip.unit_locked", UnitUnlockRequirement(def.Id))
                        : fallenHero ? Loc.T("tip.revive_hero", def.Name, CostFull(reviveGold, reviveWood, reviveFood))
                            : Loc.T("cmd.train_tip", def.Name, def.Description, CostFull(def.Gold, def.Wood, def.Food), def.TrainSeconds);
                    if (editable && !fallenHero)
                    {
                        tooltip += "\n" + Loc.T("cmd.design_tip", def.Name);
                    }

                    if (rangedUnavailable)
                    {
                        tooltip += "\n" + Loc.T("cmd.ranged_requires_bow");
                    }

                    int buildingId = building.Id;
                    Action click = () =>
                    {
                        if (!unlocked) return;
                        if (fallenHero) _game.ReviveHero(defId);
                        else if (editable) _game.OpenUnitDesigner(buildingId, defId);
                        else _game.IssueTrain(buildingId, defId);
                    };
                    string cost = !unlocked ? Loc.T("cmd.unit_locked") : fallenHero ? CostShort(reviveGold, reviveWood, reviveFood) : CostShort(def.Gold, def.Wood, def.Food);
                    add(cell++, UiAssets.UnitPreviewIconName(def.Id), null, tooltip, click, false, affordable && !rangedUnavailable, -1f, cost);
                }

                if (building.Complete && !string.IsNullOrEmpty(building.Def.UpgradesTo) && string.IsNullOrEmpty(building.UpgradingTo) && cell < 12)
                {
                    string tooltip = Loc.T("tip.upgrade_building",
                        world.Db.TryBuilding(building.Def.UpgradesTo, out BuildingDef upgradeTarget) ? Loc.T(upgradeTarget.Name) : building.Def.UpgradesTo,
                        CostFull(building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0), building.Def.UpgradeSeconds);
                    int buildingId = building.Id;
                    string upgradeIcon = UiAssets.BuildingIconName(building.Def.UpgradesTo);
                    add(cell++, string.IsNullOrEmpty(upgradeIcon) ? "upgrade" : upgradeIcon, null, tooltip, () => _game.UpgradeBuilding(buildingId), false,
                        world.CanAfford(player, building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0), -1f, null);
                }

                return;
            }

            if (building.Def.Research)
            {
                foreach (TechDef tech in world.Db.Techs)
                {
                    if (cell >= 12) break;
                    if (!string.IsNullOrEmpty(tech.Faction) && tech.Faction != player.Faction) continue;
                    bool done = player.Techs.Contains(tech.Id);
                    bool queued = IsQueued(world, player.Id, QueueKind.Tech, tech.Id);
                    bool prerequisiteMet = string.IsNullOrEmpty(tech.RequiresTech) || player.Techs.Contains(tech.RequiresTech);
                    bool affordable = world.CanAfford(player, tech.CostGold, tech.CostWood, 0);
                    string techId = tech.Id;
                    int buildingId = building.Id;
                    string tooltip = Loc.T("cmd.tech_tip", tech.Name, tech.Description, CostFull(tech.CostGold, tech.CostWood, 0), tech.Seconds);
                    if (!prerequisiteMet && world.Db.TryTech(tech.RequiresTech, out TechDef requiredTech))
                    {
                        tooltip += "\n" + Loc.T("cmd.requires_tech", requiredTech.Name);
                    }

                    string cost = done ? Loc.T("hud.cost_ok") : !prerequisiteMet ? Loc.T("hud.cost_locked") : CostShort(tech.CostGold, tech.CostWood, 0);
                    add(cell++, UiAssets.TechIconName(techId), null, tooltip, () => _game.IssueResearch(buildingId, techId), done || queued, !done && prerequisiteMet && affordable, -1f, cost);
                }

                foreach (EquipmentDef equipment in world.Db.Equipment)
                {
                    if (!equipment.NeedsCrafting || cell >= 12)
                    {
                        continue;
                    }

                    bool crafted = player.AvailableEquipment.Contains(equipment.Id);
                    bool queued = IsQueued(world, player.Id, QueueKind.Craft, equipment.Id);
                    bool unlocked = player.Techs.Contains(equipment.Tech);
                    bool affordable = world.CanAfford(player, equipment.CostGold, equipment.CostWood, 0);
                    string equipmentId = equipment.Id;
                    int buildingId = building.Id;
                    string tooltip = Loc.T("cmd.equip_tip", equipment.Name, equipment.Description,
                        string.IsNullOrEmpty(equipment.Tech) ? Loc.T("common.none") : Loc.T(world.Db.Tech(equipment.Tech).Name),
                        CostFull(equipment.CostGold, equipment.CostWood, 0), equipment.CraftSeconds);
                    add(cell++, UiAssets.EquipmentIconName(equipment.Id), null, tooltip, () => _game.IssueCraft(buildingId, equipmentId), crafted || queued, !crafted && unlocked && affordable, -1f, crafted ? Loc.T("hud.cost_ok") : !unlocked ? Loc.T("hud.cost_locked") : CostShort(equipment.CostGold, equipment.CostWood, 0));
                }

                return;
            }

            if (building.Complete && !string.IsNullOrEmpty(building.Def.UpgradesTo) && string.IsNullOrEmpty(building.UpgradingTo))
            {
                string tooltip = Loc.T("tip.upgrade_building",
                    world.Db.TryBuilding(building.Def.UpgradesTo, out BuildingDef upgradeDef) ? Loc.T(upgradeDef.Name) : building.Def.UpgradesTo,
                    CostFull(building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0), building.Def.UpgradeSeconds);
                int buildingId = building.Id;
                string upgradeIcon = UiAssets.BuildingIconName(building.Def.UpgradesTo);
                add(cell++, string.IsNullOrEmpty(upgradeIcon) ? "upgrade" : upgradeIcon, null, tooltip, () => _game.UpgradeBuilding(buildingId), false,
                    world.CanAfford(player, building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0), -1f, null);
            }
        }
    }
}
