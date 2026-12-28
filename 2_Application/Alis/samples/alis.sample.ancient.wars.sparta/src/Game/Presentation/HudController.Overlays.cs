//  --------------------------------------------------------------------------
//  File:HudController.Overlays.cs
//  Alis: Aegean Wars — pause, help, event log, designer and result overlays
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
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawPauseOverlay(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            UiTheme.DrawModalScrim(ui, w, h);
            BlockRegion(w, h, () => { });
            float pw = MathF.Min(384f, w - 48f);
            float availableTop = HudTopHeight + 8f;
            float availableBottom = h - HudBarHeight - 8f;
            float available = MathF.Max(260f, availableBottom - availableTop);
            int panes = 8;
            float gap = Math.Clamp((available - 92f - panes * 30f) / MathF.Max(1, panes - 1), 3f, 8f);
            float buttonH = Math.Clamp((available - 92f - gap * (panes - 1)) / panes, 24f, 36f);
            float ph = MathF.Min(500f, 54f + panes * buttonH + (panes - 1) * gap + 40f);
            float x = (w - pw) * 0.5f;
            float y = MathF.Max(availableTop, (availableTop + availableBottom - ph) * 0.5f);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(UiTheme.FitTextExact(Loc.T("pause.title"), pw - 40f, 1.4f), x + pw * 0.5f, y + 14f, UiTheme.GoldBright, 1.4f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 36f, y + 38f, pw - 72f, UiTheme.GoldDim);

            float bx = x + 42f;
            float bw = pw - 84f;
            float by = y + 48f;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.resume"), _game.ResumeFromPauseMenu, "play", false, true, Loc.T("tip.pause"));
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.save_game"), _game.OpenSaveGame, "save", false, true, Loc.T("save.info"));
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("menu.load_game"), _game.OpenLoadGame, "load", false, true);
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.restart"), _game.RestartMission, "upgrade", false, true);
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.options"), _game.OpenOptions, "options", false, true);
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.wiki"), _game.OpenWiki, "guide", false, true, Loc.T("wiki.open_tip"));
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.main_menu"), _game.ReturnToMainMenu, "back", false, true);
            by += buttonH + gap;
            MenuButton(ui, bx, by, bw, buttonH, Loc.T("pause.exit"), _game.ExitGame, "exit", false, true);
            string status = !string.IsNullOrEmpty(_game.SaveStatus) ? _game.SaveStatus : _game.FrontEndStatus;
            if (!string.IsNullOrEmpty(status))
            {
                ui.Text(UiTheme.FitTextExact(status, pw - 48f, 0.9f), x + pw * 0.5f, y + ph - 42f, UiTheme.Gold, 0.9f, UiTextAlign.Center, true);
            }

            ui.Text(UiTheme.FitTextExact(Loc.T("pause.quick_hint"), pw - 48f, 0.9f), x + pw * 0.5f, y + ph - 24f, UiTheme.Dim, 0.9f, UiTextAlign.Center, true);
        }

        /// <summary>
        /// Draws the end overlay hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawEndOverlayHud(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            UiTheme.DrawModalScrim(ui, w, h);
            BlockRegion(w, h, () => { });
            bool victory = world.LocalVictory;
            bool campaign = !_game.CurrentIsSkirmish && MissionCatalog.Find(_game.CurrentMissionId) != null;
            List<string> unlocks = victory && campaign ? BuildUnlockLines(_game.LastUnlocks) : new List<string>();
            float pw = 560f;
            float ph = victory && unlocks.Count > 0 ? 404f : 340f;
            float availableTop = HudTopHeight + 6f;
            float availableBottom = h - HudBarHeight - 6f;
            float x = (w - pw) * 0.5f;
            float y = Math.Clamp((h - ph) * 0.5f - 10f, availableTop, MathF.Max(availableTop, availableBottom - ph));
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T(victory ? "end.victory" : "end.defeat"), x + pw * 0.5f, y + 20f, victory ? UiTheme.GoldBright : UiTheme.Danger, 2.2f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 48f, y + 64f, pw - 96f, victory ? UiTheme.Gold : UiTheme.Danger);
            string reason = Loc.T(victory ? "end.victory_reason" : "end.defeat_reason");
            int line = 0;
            foreach (string wrapped in Wrap(reason, 60).ToList())
            {
                ui.Text(UiTheme.FitTextExact(wrapped, pw - 48f, 1f), x + pw * 0.5f, y + 78f + line * 16f, UiTheme.Parchment, 1f, UiTextAlign.Center, false);
                line++;
            }

            float statsY = y + 120f;
            if (victory && campaign)
            {
                int stars = Math.Clamp(_game.LastMissionStars > 0 ? _game.LastMissionStars : world.Mission.Stars, 0, MissionStars.Max);
                int completed = MissionStars.CompletedTasks(true, world.Mission.Objectives);
                ui.Text(Loc.T("end.stars_value", stars, MissionStars.Max) + "   [" + MissionStars.Glyphs(stars) + "]", x + pw * 0.5f, statsY, UiTheme.GoldBright, 1.3f, UiTextAlign.Center, true);
                ui.Text(Loc.T("end.tasks_completed", completed, world.Mission.Objectives.Count), x + pw * 0.5f, statsY + 24f, UiTheme.Parchment, 1f, UiTextAlign.Center, false);
                ui.Text(Loc.T("end.mission_time", FormatTime(world.Time)), x + pw * 0.5f, statsY + 44f, UiTheme.Gold, 1.08f, UiTextAlign.Center, true);
                ui.Text(Loc.T("end.restart_hint"), x + pw * 0.5f, statsY + 64f, UiTheme.Dim, 0.95f, UiTextAlign.Center, false);
            }
            else
            {
                ui.Text(Loc.T("end.mission_time", FormatTime(world.Time)), x + pw * 0.5f, statsY, UiTheme.Gold, 1.15f, UiTextAlign.Center, true);
                ui.Text(Loc.T("end.restart_hint"), x + pw * 0.5f, statsY + 24f, UiTheme.Dim, 1f, UiTextAlign.Center, false);
                int completed = MissionStars.CompletedTasks(victory && !campaign, world.Mission.Objectives);
                ui.Text(Loc.T("end.tasks_completed", completed, world.Mission.Objectives.Count), x + pw * 0.5f, statsY + 48f, UiTheme.Parchment, 1f, UiTextAlign.Center, false);
            }

            if (unlocks.Count > 0)
            {
                float unlockY = y + 218f;
                ui.Text(Loc.T("end.unlocked_title"), x + pw * 0.5f, unlockY, UiTheme.Gold, 1.05f, UiTextAlign.Center, true);
                for (int i = 0; i < unlocks.Count && i < 5; i++)
                {
                    ui.Text(UiTheme.FitTextExact(unlocks[i], pw - 56f, 0.96f), x + pw * 0.5f, unlockY + 20f + i * 17f, UiTheme.Good, 0.96f, UiTextAlign.Center, true);
                }
            }

            MenuButton(ui, x + 70f, y + ph - 62f, 190f, 38f, Loc.T("end.play_again"), _game.RestartMission, "play", false, true, Loc.T("tip.play_again"));
            MenuButton(ui, x + pw - 260f, y + ph - 62f, 190f, 38f, Loc.T("end.main_menu"), _game.ReturnToMainMenu, "back", false, true);
        }

        /// <summary>
        /// Builds the unlock lines using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <returns>The lines</returns>
        private List<string> BuildUnlockLines(CampaignUnlockResult result)
        {
            List<string> lines = new List<string>();
            if (result == null)
            {
                return lines;
            }

            for (int i = 0; i < result.UnlockedSpecialMapIds.Count; i++)
            {
                CustomMapInfo map = FrontEndCatalog.FindMapByTemplate(result.UnlockedSpecialMapIds[i]);
                if (map != null)
                {
                    lines.Add(Loc.T("end.unlocked_map", Loc.T(map.Name)));
                }
            }

            for (int i = 0; i < result.UnlockedSpecialUnitIds.Count; i++)
            {
                if (_game.Database != null && _game.Database.TryUnit(result.UnlockedSpecialUnitIds[i], out UnitDef unit))
                {
                    lines.Add(Loc.T("end.unlocked_special_unit", Loc.T(unit.Name)));
                }
            }

            for (int i = 0; i < result.UnlockedUniqueUnitIds.Count; i++)
            {
                if (_game.Database != null && _game.Database.TryUnit(result.UnlockedUniqueUnitIds[i], out UnitDef unit))
                {
                    lines.Add(Loc.T("end.unlocked_unique_unit", Loc.T(unit.Name)));
                }
            }

            if (!string.IsNullOrEmpty(result.NextMissionId))
            {
                Missions.MissionInfo next = MissionCatalog.Find(result.NextMissionId);
                if (next != null)
                {
                    lines.Add(Loc.T("end.next_mission_unlocked", Loc.T(next.Name)));
                }
            }

            return lines;
        }

        /// <summary>
        /// Draws the help overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawHelpOverlay(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            UiTheme.DrawModalScrim(ui, w, h);
            const int wrapChars = 45;
            string[] controlKeys =
            {
                "help.l1", "help.l2", "help.l3", "help.l4", "help.l5", "help.l6", "help.l7",
                "help.l8", "help.l9", "help.l10", "help.l11", "help.l12", "help.l13"
            };
            string[] tipKeys = { "help.tip1", "help.tip2", "help.tip3", "help.tip4", "help.tip5", "help.tip6", "help.tip7" };
            List<string> leftLines = new List<string>();
            foreach (string key in controlKeys)
            {
                leftLines.AddRange(Wrap(Loc.T(key), wrapChars));
            }

            List<string> rightLines = new List<string>();
            foreach (string key in tipKeys)
            {
                rightLines.AddRange(Wrap(Loc.T(key), wrapChars));
            }

            int maxLines = Math.Max(1, Math.Max(leftLines.Count, rightLines.Count));
            float availableBottom = h - HudBarHeight - 8f;
            float maxPh = MathF.Max(300f, availableBottom - (HudTopHeight + 8f));
            float neededH = 70f + maxLines * 15f + 38f;
            float ph = MathF.Min(neededH, maxPh);
            float lineStep = 15f;
            if (neededH > ph)
            {
                lineStep = MathF.Max(13f, (ph - 108f) / maxLines);
            }

            float pw = 800f;
            float x = (w - pw) * 0.5f;
            float y = MathF.Max(HudTopHeight + 8f, (HudTopHeight + availableBottom - ph) * 0.5f);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = 0f, Y = 0f, W = w, H = h, OnClick = _game.ToggleHelp });
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("help.title"), x + pw * 0.5f, y + 14f, UiTheme.GoldBright, 1.35f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 34f, y + 40f, pw - 68f, UiTheme.GoldDim);

            float colGap = 18f;
            float colW = (pw - 44f - colGap) * 0.5f;
            float leftX = x + 22f;
            float rightX = leftX + colW + colGap;
            ui.Text(Loc.T("options.section.bindings"), leftX, y + 50f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Text(Loc.T("help.tips_title"), rightX, y + 50f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Rect(rightX - colGap * 0.5f, y + 48f, 1f, ph - 92f, new Color(88, 74, 52, 150));

            for (int i = 0; i < leftLines.Count; i++)
            {
                float ly = y + 68f + i * lineStep;
                if (ly + 11f > y + ph - 28f)
                {
                    break;
                }

                ui.Text(UiTheme.FitTextExact(leftLines[i], colW, 0.94f), leftX, ly, UiTheme.Parchment, 0.94f, UiTextAlign.Left, false);
            }

            for (int i = 0; i < rightLines.Count; i++)
            {
                float ly = y + 68f + i * lineStep;
                if (ly + 11f > y + ph - 28f)
                {
                    break;
                }

                ui.Text(UiTheme.FitTextExact(rightLines[i], colW, 0.94f), rightX, ly, UiTheme.Parchment, 0.94f, UiTextAlign.Left, false);
            }

            ui.Text(UiTheme.FitTextExact(Loc.T("tip.help"), pw - 48f, 0.9f), x + pw * 0.5f, y + ph - 24f, UiTheme.Dim, 0.9f, UiTextAlign.Center, false);
        }

        /// <summary>
        /// Draws the event log overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawEventLogOverlay(UiBatch ui, HudFrame frame)
        {
            float width = HudEventLogWidth(frame);
            float x = HudEventLogX(frame);
            float y = HudTopPanelY;
            float bottomLimit = HudPanelsBottom(frame);
            int maxRows = Math.Max(1, (int) MathF.Floor((bottomLimit - y - 40f) / 16f));
            int shown = Math.Min(Math.Min(12, _eventLog.Count), maxRows);
            float height = 40f + Math.Max(1, shown) * 16f;
            UiTheme.DrawPanel(ui, x, y, width, height, true);
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
            ui.Text(Loc.T("hud.event_log_title"), x + 12f, y + 8f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            if (shown == 0)
            {
                ui.Text(Loc.T("hud.event_log_empty"), x + 12f, y + 28f, UiTheme.Muted, 1f, UiTextAlign.Left, false);
                return;
            }

            int maxChars = Math.Clamp((int) ((width - 34f) / BitmapFont.Advance), 24, 54);
            for (int i = 0; i < shown; i++)
            {
                EventLogEntry entry = _eventLog[_eventLog.Count - 1 - i];
                float rowY = y + 28f + i * 16f;
                Color color = entry.Kind == AlertKind.Danger ? UiTheme.Danger : entry.Kind == AlertKind.Warning ? UiTheme.Warning : entry.Kind == AlertKind.Success ? UiTheme.Good : UiTheme.Info;
                string text = entry.Resolve();
                if (text.Length > maxChars) text = text.Substring(0, maxChars - 1) + "...";
                UiTheme.DrawDiamond(ui, x + 13f, rowY + 5f, 2.5f, color);
                ui.Text(text, x + 22f, rowY, color, 1f, UiTextAlign.Left, false);
                if (entry.HasJump)
                {
                    float jx = entry.JumpX;
                    float jy = entry.JumpY;
                    _regions.Add(new Region
                    {
                        X = x + 4f, Y = rowY - 1f, W = width - 8f, H = 15f, CursorIcon = "missions",
                        OnClick = () =>
                        {
                            _game.Camera.MoveTo(jx, jy);
                            _game.Audio?.PlayUi("minimap.ping", 0.65f);
                        }
                    });
                }
            }
        }

        /// <summary>
        /// Draws the designer overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawDesignerOverlay(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (world.LocalPlayerId < 0 || !world.Db.TryUnit(_game.DesignerUnitId, out UnitDef def) ||
                !world.TryGetBuilding(_game.DesignerBuildingId, out Building building))
            {
                return;
            }

            PlayerState player = world.Player(world.LocalPlayerId);
            bool retraining = _game.DesignerRetraining;
            int copies = retraining ? Math.Max(1, _game.DesignerRetrainUnitCount) : 1;
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float pw = 600f;
            float ph = retraining ? 348f : 324f;
            float x = (w - pw) * 0.5f;
            float y = MathF.Max(HudTopHeight + 20f, h - HudBarHeight - ph - 10f);
            BlockRegion(w, h, () => { });
            UiTheme.DrawModalScrim(ui, w, h);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Rect(x + 6f, y + 6f, pw - 12f, 1f, UiTheme.GoldDim);
            string designerTitle = retraining
                ? Loc.T("hud.retrain_title", Loc.T(def.Name))
                : Loc.T("hud.designer_title", Loc.T(def.Name));
            ui.Text(UiTheme.FitTextExact(designerTitle, pw - 36f, 1.12f), x + pw * 0.5f, y + 12f, UiTheme.GoldBright, 1.12f, UiTextAlign.Center, true);

            // Portrait and stats; weapon/shield icons preview the active loadout.
            UiTheme.DrawPortrait(ui, UiAssets.Portrait(def.Sprite), x + 18f, y + 36f, 112f, 112f, -1f, true);
            DrawDesignerLoadoutBadges(ui, x + 18f, y + 36f, 112f, 112f, _game.DesignerLoadout.Primary, _game.DesignerLoadout.Secondary, _game.DesignerLoadout.Shield);
            float sx = x + 148f;
            float statsW = pw - 148f - 18f;
            ui.Text(UiTheme.FitTextExact(Loc.T(def.Name), statsW, 1.22f), sx, y + 36f, UiTheme.Gold, 1.22f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitTextExact(Loc.T("hud.designer_unit_stats", def.Hp.ToString("0"), (def.Armor * 100f).ToString("0"), def.Speed.ToString("0.#"), def.Sight.ToString("0.#")), statsW, 0.95f), sx, y + 58f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            ui.Text(UiTheme.FitTextExact(Loc.T("hud.designer_unit_costs", def.Pop, def.Upkeep.ToString("0.#"), def.TrainSeconds.ToString("0.#")), statsW, 0.95f), sx, y + 74f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
            if (!string.IsNullOrEmpty(def.AbilityId))
            {
                ui.Text(UiTheme.FitTextExact(Loc.T(def.AbilityName), statsW, 0.95f), sx, y + 90f, UiTheme.Info, 0.95f, UiTextAlign.Left, true);
            }

            if (def.Description != null && !string.IsNullOrEmpty(Loc.T(def.Description)))
            {
                int line = 0;
                int descChars = Math.Clamp((int) (statsW / (BitmapFont.Advance * 0.95f)), 36, 64);
                foreach (string wrapped in Wrap(Loc.T(def.Description), descChars).ToList())
                {
                    if (line >= 2) break;
                    ui.Text(UiTheme.FitTextExact(wrapped, statsW, 0.95f), sx, y + 106f + line * 14f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
                    line++;
                }
            }

            float rowY = y + 158f;
            if (def.CanEquipWeapons)
            {
                DrawDesignerRowHud(ui, world, player, "primary", Loc.T("equip.primary"), _game.DesignerLoadout.Primary, x + 16f, rowY, pw - 32f);
                rowY += 28f;
                DrawDesignerRowHud(ui, world, player, "secondary", Loc.T("equip.secondary"), _game.DesignerLoadout.Secondary, x + 16f, rowY, pw - 32f);
                rowY += 28f;
            }

            if (def.CanEquipShield)
            {
                DrawDesignerRowHud(ui, world, player, "shield", Loc.T("equip.shield"), _game.DesignerLoadout.Shield, x + 16f, rowY, pw - 32f);
            }

            if (retraining)
            {
                int hintChars = Math.Clamp((int) ((pw - 40f) / (BitmapFont.Advance * 0.88f)), 32, 120);
                int hintLine = 0;
                foreach (string wrapped in Wrap(Loc.T("hud.retrain_hint"), hintChars))
                {
                    if (hintLine >= 2) break;
                    ui.Text(UiTheme.FitTextExact(wrapped, pw - 40f, 0.88f), x + 20f, y + 246f + hintLine * 14f, UiTheme.Warning, 0.88f, UiTextAlign.Left, false);
                    hintLine++;
                }
            }

            UnitTrainPlan plan;
            if (retraining)
            {
                plan = _game.DesignerRetrainHasChanges
                    ? UnitDesigner.PlanRetrain(world.Db, player, def, building.Def, _game.DesignerLoadout, copies)
                    : UnitTrainPlan.Invalid("alert.retrain_same_loadout");
            }
            else
            {
                plan = UnitDesigner.Plan(world.Db, player, def, building.Def, _game.DesignerLoadout, true);
            }

            float summaryY = y + ph - 68f;
            if (plan.IsValid)
            {
                bool affordable = world.CanAfford(player, plan.Gold, plan.Wood, plan.Food);
                string summary = retraining
                    ? Loc.T("hud.retrain_cost", copies, CostFull(plan.Gold, plan.Wood, plan.Food), plan.Seconds)
                    : Loc.T("hud.designer_cost", CostFull(plan.Gold, plan.Wood, plan.Food), plan.Seconds);
                ui.Text(UiTheme.FitTextExact(summary, pw - 40f, 0.95f), x + 20f, summaryY, affordable ? UiTheme.Good : UiTheme.Danger, 0.95f, UiTextAlign.Left, false);
            }
            else
            {
                ui.Text(UiTheme.FitTextExact(Loc.T(plan.ErrorKey), pw - 40f, 0.95f), x + 20f, summaryY, UiTheme.Danger, 0.95f, UiTextAlign.Left, false);
            }

            bool canConfirm = plan.IsValid && world.CanAfford(player, plan.Gold, plan.Wood, plan.Food) &&
                              (!retraining || _game.DesignerRetrainHasChanges);
            string confirmLabel = retraining ? Loc.T("hud.retrain_confirm") : Loc.T("hud.designer_train");
            string confirmTip;
            if (retraining)
            {
                string targetLoadout = EquipmentLabel(world, _game.DesignerLoadout.Primary) + " | " +
                                       EquipmentLabel(world, _game.DesignerLoadout.Secondary) + " | " +
                                       EquipmentLabel(world, _game.DesignerLoadout.Shield);
                confirmTip = Loc.T("cmd.retrain_tip", Loc.T(def.Name), copies, targetLoadout,
                    plan.IsValid ? CostFull(plan.Gold, plan.Wood, plan.Food) : Loc.T("common.none"), plan.Seconds);
            }
            else
            {
                confirmTip = Loc.T("cmd.train_tip", def.Name, def.Description, plan.IsValid ? CostFull(plan.Gold, plan.Wood, plan.Food) : Loc.T("common.none"), plan.Seconds);
            }

            MenuButton(ui, x + 18f, y + ph - 42f, 176f, 30f, confirmLabel, _game.ConfirmUnitDesign, "train", false, canConfirm, confirmTip);
            MenuButton(ui, x + pw - 146f, y + ph - 42f, 128f, 30f, Loc.T("hud.designer_cancel"), _game.CloseUnitDesigner, "back", false, true,
                Loc.T("tip.cancel", Loc.T("hud.designer_cancel")));
        }

        /// <summary>
        /// Draws the designer loadout badges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="primary">The primary</param>
        /// <param name="secondary">The secondary</param>
        /// <param name="shield">The shield</param>
        private void DrawDesignerLoadoutBadges(UiBatch ui, float x, float y, float w, float h, string primary, string secondary, string shield)
        {
            List<string> ids = new List<string>();
            AddBadgeId(ids, primary);
            AddBadgeId(ids, secondary);
            AddBadgeId(ids, shield);
            if (ids.Count == 0)
            {
                return;
            }

            float stripH = 27f;
            float stripY = y + h - stripH - 5f;
            ui.Rect(x + 6f, stripY, w - 12f, stripH, new Color(8, 6, 5, 245));
            ui.Rect(x + 6f, stripY, w - 12f, 1f, new Color(222, 184, 106, 230));
            const float iconSize = 21f;
            const float gap = 4f;
            float total = ids.Count * iconSize + (ids.Count - 1) * gap;
            float startX = x + (w - total) * 0.5f;
            for (int i = 0; i < ids.Count; i++)
            {
                var icon = UiAssets.EquipmentIcon(ids[i]);
                if (icon != null)
                {
                    ui.Image(icon, startX + i * (iconSize + gap), stripY + 3f, iconSize, iconSize);
                }
            }
        }

        /// <summary>
        /// Adds the badge id using the specified ids
        /// </summary>
        /// <param name="ids">The ids</param>
        /// <param name="equipmentId">The equipment id</param>
        private static void AddBadgeId(List<string> ids, string equipmentId)
        {
            if (!string.IsNullOrWhiteSpace(equipmentId) && !ids.Contains(equipmentId))
            {
                ids.Add(equipmentId);
            }
        }

        /// <summary>
        /// Draws the designer row hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="player">The player</param>
        /// <param name="slot">The slot</param>
        /// <param name="label">The label</param>
        /// <param name="currentId">The current id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawDesignerRowHud(UiBatch ui, SimWorld world, PlayerState player, string slot, string label, string currentId, float x, float y, float width)
        {
            ui.Text(label, x, y + 5f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            float boxX = x + 84f;
            float nextX = x + width - 30f;
            float prevX = nextX - 28f;
            float sell5X = prevX - 52f;
            float sell1X = sell5X - 28f;
            int stock = player.LootStockOf(currentId);
            bool sellable = stock > 0 && !string.IsNullOrEmpty(currentId) && world.Db.TryEquipment(currentId, out _);
            float boxW = (sellable ? sell1X - 4f : prevX - 4f) - boxX;
            ui.Rect(boxX, y, MathF.Max(40f, boxW), 24f, new Color(26, 30, 35, 255));
            ui.Rect(boxX, y, MathF.Max(40f, boxW), 1f, UiTheme.Bronze);
            ui.Rect(boxX, y + 23f, MathF.Max(40f, boxW), 1f, UiTheme.SteelDeep);
            string name = string.IsNullOrEmpty(currentId) ? Loc.T("hud.designer_empty") : EquipmentLabel(world, currentId);
            string stockText = stock > 0 ? " | " + Loc.T("hud.designer_stock", stock) : string.Empty;
            if (!string.IsNullOrEmpty(currentId))
            {
                var icon = UiAssets.EquipmentIcon(currentId);
                if (icon != null)
                {
                    ui.Image(icon, boxX + 4f, y + 3f, 18f, 18f);
                }
            }

            ui.Text(UiTheme.FitTextExact(name + stockText, boxW - 30f, 0.9f), boxX + 26f, y + 5f, stock > 0 ? UiTheme.Good : UiTheme.Parchment, 0.9f, UiTextAlign.Left, false);
            if (sellable && world.Db.TryEquipment(currentId, out EquipmentDef sellDef))
            {
                int sellGold = UnitDesigner.SellValue(sellDef);
                string itemId = currentId;
                MenuButton(ui, sell1X, y, 25f, 24f, "x1", () => _game.SellLoot(itemId, 1), null, false, true, Loc.T("tip.sell_loot", sellDef.Name, sellGold), 0.9f, "sell");
                MenuButton(ui, sell5X, y, 25f, 24f, "x5", () => _game.SellLoot(itemId, 5), null, false, true, Loc.T("tip.sell_loot", sellDef.Name, sellGold * 5), 0.9f, "sell");
            }

            MenuIconButton(ui, prevX, y, 24f, 24f, "arrow_left", () => _game.CycleDesignerSlot(slot, -1), Loc.T("tip.equip_prev"));
            MenuIconButton(ui, nextX, y, 24f, 24f, "arrow_right", () => _game.CycleDesignerSlot(slot, 1), Loc.T("tip.equip_next"));
        }

        /// <summary>
        /// Draws the chat overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawChatOverlay(UiBatch ui, HudFrame frame)
        {
            float h = frame.ViewportHeight;
            float panelW = 372f;
            float panelH = 218f;
            float x = 212f;
            float y = MathF.Max(54f, h - BottomBarHeight - panelH - 8f);
            UiTheme.DrawPanel(ui, x, y, panelW, panelH, true);
            _regions.Add(new Region { X = x, Y = y, W = panelW, H = panelH, OnClick = () => { } });
            ui.Text(Loc.T("chat.title"), x + 14f, y + 10f, UiTheme.GoldBright, 1.1f, UiTextAlign.Left, true);
            MenuButton(ui, x + 98f, y + 7f, 108f, 24f, Loc.T(_game.ChatAlliesOnly ? "chat.allies" : "chat.all"), _game.ToggleChatChannel, "chat", _game.ChatAlliesOnly, true, Loc.T("chat.all"), 0.82f);
            MenuIconButton(ui, x + panelW - 34f, y + 7f, 24f, 24f, "cross", _game.CloseChat, Loc.T("chat.hint"));

            ui.Rect(x + 12f, y + 38f, panelW - 24f, 112f, new Color(10, 13, 16, 255));
            IReadOnlyList<string> log = _game.ChatLog;
            if (log.Count == 0)
            {
                ui.Text(Loc.T("chat.empty"), x + 20f, y + 46f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
            }
            else
            {
                int shown = Math.Min(7, log.Count);
                for (int i = 0; i < shown; i++)
                {
                    string line = log[log.Count - shown + i];
                    ui.Text(UiTheme.FitTextExact(line, panelW - 44f, 0.92f), x + 20f, y + 44f + i * 15f, UiTheme.Parchment, 0.92f, UiTextAlign.Left, false);
                }
            }

            DrawTextInput(ui, x + 12f, y + 158f, panelW - 98f, 32f, _game.ChatInput.Text, true);
            _regions.Add(new Region { X = x + 12f, Y = y + 158f, W = panelW - 98f, H = 32f, OnClick = () => { } });
            MenuButton(ui, x + panelW - 80f, y + 158f, 68f, 32f, Loc.T("chat.send"), _game.SendChatMessage, "ok", false, true, Loc.T("chat.hint"), 0.84f);
            ui.Text(UiTheme.FitTextExact(Loc.T("chat.hint"), panelW - 28f, 0.86f), x + 14f, y + panelH - 22f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the diplomacy overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawDiplomacyOverlay(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (world == null)
            {
                return;
            }

            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            UiTheme.DrawModalScrim(ui, w, h);
            float pw = MathF.Min(580f, w - 48f);
            float availableTop = HudTopHeight + 6f;
            float availableBottom = h - HudBarHeight - 6f;
            float ph = MathF.Min(410f, MathF.Max(300f, availableBottom - availableTop));
            // Keep clear of the objectives/notifications column on the left edge.
            float x = MathF.Min(MathF.Max(374f, (w - pw) * 0.5f), MathF.Max(12f, w - pw - 12f));
            float y = MathF.Max(availableTop, (availableTop + availableBottom - ph) * 0.5f);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            BlockRegion(w, h, _game.ToggleDiplomacy);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("diplo.title"), x + pw * 0.5f, y + 16f, UiTheme.GoldBright, 1.4f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 36f, y + 44f, pw - 72f, UiTheme.GoldDim);

            int humanId = world.LocalPlayerId;
            if (humanId < 0 || world.Players.Count <= 1)
            {
                ui.Text(Loc.T("diplo.no_targets"), x + pw * 0.5f, y + 120f, UiTheme.Dim, 1f, UiTextAlign.Center, false);
                MenuButton(ui, x + pw * 0.5f - 100f, y + ph - 58f, 200f, 36f, Loc.T("diplo.close"), _game.ToggleDiplomacy, "back", false, true);
                return;
            }

            int targetIndex = Math.Clamp(_game.DiplomacyTargetIndex, 0, world.Players.Count - 1);
            if (targetIndex == humanId)
            {
                targetIndex = (humanId + 1) % world.Players.Count;
            }

            PlayerState recipient = world.Players[targetIndex];
            PlayerState human = world.Players[humanId];
            ui.Text(Loc.T("diplo.recipient"), x + 34f, y + 66f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            MenuIconButton(ui, x + 34f, y + 90f, 30f, 30f, "arrow_left", () => _game.CycleDiplomacyTarget(-1), Loc.T("campaign.campaign_prev"));
            ui.Rect(x + 70f, y + 90f, 440f, 30f, new Color(18, 22, 26, 255));
            string faction = Loc.T(world.Db.Faction(recipient.Faction).Name);
            ui.Text(UiTheme.FitTextExact(Loc.T("diplo.recipient_line", Loc.T(recipient.Name), faction), 420f, 0.94f), x + 82f, y + 97f, UiTheme.Parchment, 0.94f, UiTextAlign.Left, true);
            MenuIconButton(ui, x + pw - 64f, y + 90f, 30f, 30f, "arrow_right", () => _game.CycleDiplomacyTarget(1), Loc.T("campaign.campaign_next"));
            ui.Text(UiTheme.FitTextExact(Loc.T("diplo.resources", MathF.Floor(human.Gold).ToString("0"), MathF.Floor(human.Wood).ToString("0"), MathF.Floor(human.Food).ToString("0")), pw - 68f, 0.9f), x + 34f, y + 134f, UiTheme.Info, 0.9f, UiTextAlign.Left, false);

            DrawDiplomacyResource(ui, x + 34f, y + 166f, Loc.T("hud.gold"), _game.DiplomacyGold, 0);
            DrawDiplomacyResource(ui, x + 34f, y + 204f, Loc.T("hud.wood"), _game.DiplomacyWood, 1);
            DrawDiplomacyResource(ui, x + 34f, y + 242f, Loc.T("hud.food"), _game.DiplomacyFood, 2);
            int noteLine = 0;
            foreach (string wrapped in Wrap(Loc.T("diplo.note"), 68))
            {
                if (noteLine >= 2) break;
                ui.Text(UiTheme.FitTextExact(wrapped, pw - 68f, 0.88f), x + 34f, y + 282f + noteLine * 14f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
                noteLine++;
            }

            MenuButton(ui, x + 34f, y + ph - 58f, 260f, 36f, Loc.T("diplo.send"), _game.ConfirmDiplomacyTransfer, "ok", false, true);
            MenuButton(ui, x + pw - 194f, y + ph - 58f, 160f, 36f, Loc.T("diplo.close"), _game.ToggleDiplomacy, "back", false, true);
        }

        /// <summary>
        /// Draws the diplomacy resource using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="resource">The resource</param>
        private void DrawDiplomacyResource(UiBatch ui, float x, float y, string label, int value, int resource)
        {
            ui.Text(label, x, y + 7f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            MenuButton(ui, x + 132f, y, 62f, 30f, "-50", () => _game.AdjustDiplomacyAmount(resource, -50), null, false, true, label, 0.86f, "diplomacy");
            ui.Rect(x + 202f, y, 104f, 30f, new Color(14, 18, 22, 255));
            ui.Rect(x + 202f, y, 104f, 1f, UiTheme.Bronze);
            ui.Text(value.ToString(), x + 254f, y + 8f, UiTheme.GoldBright, 1f, UiTextAlign.Center, true);
            MenuButton(ui, x + 314f, y, 62f, 30f, "+50", () => _game.AdjustDiplomacyAmount(resource, 50), null, false, true, label, 0.86f, "diplomacy");
        }
    }
}
