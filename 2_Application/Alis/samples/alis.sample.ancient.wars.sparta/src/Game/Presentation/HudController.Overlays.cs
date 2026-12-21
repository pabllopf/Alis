//  --------------------------------------------------------------------------
//  File:HudController.Overlays.cs
//  Alis: Guerras del Egeo — pause, help, event log, designer and result overlays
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
    public sealed partial class HudController
    {
        private void DrawPauseOverlay(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            ui.Rect(0f, 0f, w, h, new Color(4, 6, 8, 176));
            BlockRegion(w, h, () => { });
            float pw = 380f;
            float ph = 478f;
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f;
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("pause.title"), x + pw * 0.5f, y + 20f, UiTheme.GoldBright, 1.5f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 36f, y + 50f, pw - 72f, UiTheme.GoldDim);

            float bx = x + 42f;
            float sx = x + 42f;
            float bw = pw - 84f;
            float by = y + 72f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.resume"), _game.ResumeFromPauseMenu, "play", false, true, Loc.T("tip.pause"));
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.options"), _game.OpenOptions, "options", false, true);
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.missions"), _game.OpenCampaignSelectFromGame, "missions", false, true);
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.wiki"), _game.OpenWiki, "guide", false, true, Loc.T("wiki.open_tip"));
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("menu.load_game"), _game.OpenLoadGame, "load", false, true);
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.main_menu"), _game.ReturnToMainMenu, "back", false, true);
            by += 46f;
            MenuButton(ui, bx, by, bw, 36f, Loc.T("pause.exit"), _game.ExitGame, "exit", false, true);
        }

        private void DrawEndOverlayHud(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            ui.Rect(0f, 0f, w, h, new Color(4, 6, 8, 188));
            BlockRegion(w, h, () => { });
            float pw = 560f;
            float ph = 330f;
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f - 10f;
            bool victory = world.Mission.Victory;
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T(victory ? "end.victory" : "end.defeat"), x + pw * 0.5f, y + 24f, victory ? UiTheme.GoldBright : UiTheme.Danger, 2.2f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 48f, y + 68f, pw - 96f, victory ? UiTheme.Gold : UiTheme.Danger);
            string reason = Loc.T(victory ? "end.victory_reason" : "end.defeat_reason");
            int line = 0;
            foreach (string wrapped in Wrap(reason, 64).ToList())
            {
                ui.Text(wrapped, x + pw * 0.5f, y + 86f + line * 16f, UiTheme.Parchment, 1f, UiTextAlign.Center, false);
                line++;
            }

            ui.Text(Loc.T("end.mission_time", FormatTime(world.Time)), x + pw * 0.5f, y + 148f, UiTheme.Gold, 1.15f, UiTextAlign.Center, true);
            ui.Text(Loc.T("end.restart_hint"), x + pw * 0.5f, y + 172f, UiTheme.Dim, 1f, UiTextAlign.Center, false);
            int completed = 0;
            foreach (ObjectiveRuntime objective in world.Mission.Objectives)
            {
                if (objective.State == ObjectiveState.Completed) completed++;
            }

            ui.Text(Loc.T("hud.objectives") + ": " + completed + "/" + world.Mission.Objectives.Count, x + pw * 0.5f, y + 194f, UiTheme.Parchment, 1f, UiTextAlign.Center, false);
            MenuButton(ui, x + 70f, y + ph - 66f, 190f, 38f, Loc.T("end.play_again"), _game.RestartMission, "play", false, true, Loc.T("tip.play_again"));
            MenuButton(ui, x + pw - 260f, y + ph - 66f, 190f, 38f, Loc.T("end.main_menu"), _game.ReturnToMainMenu, "back", false, true);
        }

        private void DrawHelpOverlay(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            ui.Rect(0f, 0f, w, h, new Color(4, 6, 8, 150));
            float pw = 680f;
            float ph = 470f;
            float x = (w - pw) * 0.5f;
            float y = MathF.Max(HudTopHeight + 14f, (h - ph) * 0.5f);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = 0f, Y = 0f, W = w, H = h, OnClick = _game.ToggleHelp });
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("help.title"), x + pw * 0.5f, y + 16f, UiTheme.GoldBright, 1.35f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 34f, y + 44f, pw - 68f, UiTheme.GoldDim);
            string[] keys =
            {
                "help.l1", "help.l2", "help.l3", "help.l4", "help.l5", "help.l6", "help.l7", "help.l8",
                "help.l9", "help.l10", "help.l11", "help.l12", "help.l13", "help.tips_title",
                "help.tip1", "help.tip2", "help.tip3", "help.tip4", "help.tip5", "help.tip6", "help.tip7"
            };
            float lineY = y + 56f;
            foreach (string key in keys)
            {
                bool header = key == "help.tips_title";
                foreach (string wrapped in Wrap(Loc.T(key), 96).ToList())
                {
                    ui.Text((header ? "" : "  ") + wrapped, x + 28f, lineY, header ? UiTheme.Gold : UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                    lineY += 16f;
                }
            }

            ui.Text(Loc.T("tip.help"), x + pw * 0.5f, y + ph - 26f, UiTheme.Dim, 1f, UiTextAlign.Center, false);
        }

        private void DrawEventLogOverlay(UiBatch ui, HudFrame frame)
        {
            int shown = Math.Min(12, _eventLog.Count);
            float width = 470f;
            float height = 40f + Math.Max(1, shown) * 16f;
            float x = 56f;
            float y = HudTopHeight + 12f;
            UiTheme.DrawPanel(ui, x, y, width, height, true);
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
            ui.Text(Loc.T("hud.event_log_title"), x + 12f, y + 8f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            if (shown == 0)
            {
                ui.Text(Loc.T("hud.event_log_empty"), x + 12f, y + 28f, UiTheme.Muted, 1f, UiTextAlign.Left, false);
                return;
            }

            for (int i = 0; i < shown; i++)
            {
                EventLogEntry entry = _eventLog[_eventLog.Count - 1 - i];
                float rowY = y + 28f + i * 16f;
                Color color = entry.Kind == AlertKind.Danger ? UiTheme.Danger : entry.Kind == AlertKind.Warning ? UiTheme.Warning : entry.Kind == AlertKind.Success ? UiTheme.Good : UiTheme.Info;
                string text = entry.Resolve();
                if (text.Length > 66) text = text.Substring(0, 65) + "...";
                UiTheme.DrawDiamond(ui, x + 13f, rowY + 5f, 2.5f, color);
                ui.Text(text, x + 22f, rowY, color, 1f, UiTextAlign.Left, false);
                if (entry.HasJump)
                {
                    float jx = entry.JumpX;
                    float jy = entry.JumpY;
                    _regions.Add(new Region
                    {
                        X = x + 4f, Y = rowY - 1f, W = width - 8f, H = 15f,
                        OnClick = () =>
                        {
                            _game.Camera.MoveTo(jx, jy);
                            _game.Audio?.PlayUi("minimap.ping", 0.65f);
                        }
                    });
                }
            }
        }

        private void DrawDesignerOverlay(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (world.HumanPlayerId < 0 || !world.Db.TryUnit(_game.DesignerUnitId, out UnitDef def) ||
                !world.TryGetBuilding(_game.DesignerBuildingId, out Building building))
            {
                return;
            }

            PlayerState player = world.Player(world.HumanPlayerId);
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float pw = 580f;
            float ph = 316f;
            float x = (w - pw) * 0.5f;
            float y = MathF.Max(HudTopHeight + 20f, h - HudBarHeight - ph - 10f);
            BlockRegion(w, h, () => { });
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Rect(x + 6f, y + 6f, pw - 12f, 1f, UiTheme.GoldDim);
            ui.Text(Loc.T("hud.designer_title", def.Name), x + pw * 0.5f, y + 12f, UiTheme.GoldBright, 1.15f, UiTextAlign.Center, true);

            // Portrait and stats.
            UiTheme.DrawPortrait(ui, UiAssets.Portrait(def.Sprite), x + 18f, y + 36f, 112f, 112f, -1f, true);
            float sx = x + 148f;
            ui.Text(Loc.T(def.Name), sx, y + 36f, UiTheme.Gold, 1.25f, UiTextAlign.Left, true);
            ui.Text("HP " + def.Hp.ToString("0") + " | Armor " + (def.Armor * 100f).ToString("0") + "% | Speed " + def.Speed.ToString("0.#") + " | Sight " + def.Sight.ToString("0.#"), sx, y + 58f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            ui.Text("Pop " + def.Pop + " | Upkeep " + def.Upkeep.ToString("0.#") + " | Time " + def.TrainSeconds.ToString("0.#") + "s", sx, y + 74f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            if (!string.IsNullOrEmpty(def.AbilityId))
            {
                ui.Text(Loc.T(def.AbilityName), sx, y + 90f, UiTheme.Info, 1f, UiTextAlign.Left, true);
            }

            if (def.Description != null && !string.IsNullOrEmpty(Loc.T(def.Description)))
            {
                int line = 0;
                foreach (string wrapped in Wrap(Loc.T(def.Description), 52).ToList())
                {
                    if (line >= 2) break;
                    ui.Text(wrapped, sx, y + 106f + line * 12f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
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

            UnitTrainPlan plan = UnitDesigner.Plan(world.Db, player, def, building.Def, _game.DesignerLoadout, true);
            float summaryY = y + ph - 66f;
            if (plan.IsValid)
            {
                bool affordable = world.CanAfford(player, plan.Gold, plan.Wood, plan.Food);
                ui.Text(Loc.T("hud.designer_cost", CostFull(plan.Gold, plan.Wood, plan.Food), plan.Seconds), x + 20f, summaryY, affordable ? UiTheme.Good : UiTheme.Danger, 1f, UiTextAlign.Left, false);
            }
            else
            {
                ui.Text(Loc.T(plan.ErrorKey), x + 20f, summaryY, UiTheme.Danger, 1f, UiTextAlign.Left, false);
            }

            bool canTrain = plan.IsValid && world.CanAfford(player, plan.Gold, plan.Wood, plan.Food);
            MenuButton(ui, x + 18f, y + ph - 42f, 176f, 30f, Loc.T("hud.designer_train"), _game.ConfirmUnitDesign, "train", false, canTrain,
                Loc.T("cmd.train_tip", def.Name, def.Description, plan.IsValid ? CostFull(plan.Gold, plan.Wood, plan.Food) : Loc.T("common.none"), plan.Seconds));
            MenuButton(ui, x + pw - 146f, y + ph - 42f, 128f, 30f, Loc.T("hud.designer_cancel"), _game.CloseUnitDesigner, "back", false, true,
                Loc.T("tip.cancel", Loc.T("hud.designer_cancel")));
        }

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
            ui.Rect(boxX, y, MathF.Max(40f, boxW), 24f, new Color(26, 30, 35, 245));
            ui.Rect(boxX, y, MathF.Max(40f, boxW), 1f, UiTheme.Bronze);
            ui.Rect(boxX, y + 23f, MathF.Max(40f, boxW), 1f, UiTheme.SteelDeep);
            string name = string.IsNullOrEmpty(currentId) ? Loc.T("hud.designer_empty") : EquipmentLabel(world, currentId);
            string stockText = stock > 0 ? " | " + Loc.T("hud.designer_stock", stock) : string.Empty;
            ui.Text(name + stockText, boxX + 6f, y + 5f, stock > 0 ? UiTheme.Good : UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            if (sellable && world.Db.TryEquipment(currentId, out EquipmentDef sellDef))
            {
                int sellGold = UnitDesigner.SellValue(sellDef);
                string itemId = currentId;
                MenuButton(ui, sell1X, y, 25f, 24f, "x1", () => _game.SellLoot(itemId, 1), null, false, true, Loc.T("tip.sell_loot", sellDef.Name, sellGold));
                MenuButton(ui, sell5X, y, 25f, 24f, "x5", () => _game.SellLoot(itemId, 5), null, false, true, Loc.T("tip.sell_loot", sellDef.Name, sellGold * 5));
            }

            MenuIconButton(ui, prevX, y, 24f, 24f, "arrow_left", () => _game.CycleDesignerSlot(slot, -1), Loc.T("tip.equip_prev"));
            MenuIconButton(ui, nextX, y, 24f, 24f, "arrow_right", () => _game.CycleDesignerSlot(slot, 1), Loc.T("tip.equip_next"));
        }
    }
}
