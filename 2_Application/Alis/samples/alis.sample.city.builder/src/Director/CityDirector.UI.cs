// --------------------------------------------------------------------------
//  File: CityDirector.UI.cs
//  Alis: METROPOLIS - CITY ARCHITECT - HUD, build bar, panels, menus and debug overlay
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CityBuilder
{
    public sealed partial class CityDirector
    {
        private static readonly Color PanelDark = new Color(10, 16, 24, 236);
        private static readonly Color PanelMid = new Color(20, 30, 42, 234);
        private static readonly Color BorderGold = new Color(208, 176, 104, 225);
        private static readonly Color GoldText = new Color(255, 228, 156, 255);
        private static readonly Color DimText = new Color(178, 194, 214, 255);
        private static readonly Color GoodGreen = new Color(134, 232, 156, 255);
        private static readonly Color BadRed = new Color(255, 112, 108, 255);
        private static readonly Color BlueText = new Color(140, 214, 250, 255);
        private static readonly Color VioletText = new Color(202, 172, 255, 255);

        /// <summary>Draws the active screen.</summary>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case CityScreen.MainMenu:
                    DrawMainMenu(ui);
                    break;
                case CityScreen.LoadGame:
                    DrawLoadGame(ui);
                    break;
                case CityScreen.Options:
                    DrawOptions(ui);
                    break;
                case CityScreen.Playing:
                    DrawWorld(ui);
                    DrawHud(ui);
                    DrawBuildBar(ui);
                    if (_game.SelectedBuilding != null)
                    {
                        DrawBuildingPanel(ui);
                    }

                    if (_game.ActivePanel != CityPanel.None)
                    {
                        DrawActivePanel(ui);
                    }

                    DrawNotifications(ui);
                    if (_game.Debug != null && _game.Debug.Enabled)
                    {
                        DrawDebugOverlay(ui);
                    }

                    break;
                case CityScreen.Paused:
                    DrawWorld(ui);
                    DrawPauseMenu(ui);
                    DrawNotifications(ui);
                    break;
            }
        }

        private void DrawMenuBackdrop(UiBatch ui, float dimAlpha = 90f)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(14, 24, 36, 255));
            }

            if (dimAlpha > 0f)
            {
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(4, 8, 14, (int)dimAlpha));
            }
        }

        private void DrawButton(UiBatch ui, CityUiRect rect, string label, bool selected, bool enabled,
            Color textColor, float scale = 0.46f)
        {
            bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
            Color fill = selected ? new Color(42, 54, 72, 244) : hover ? new Color(30, 42, 56, 240) :
                new Color(16, 24, 34, 232);
            Color border = selected ? GoldText : hover ? new Color(220, 202, 156, 230) :
                enabled ? new Color(126, 142, 162, 205) : new Color(76, 82, 96, 180);
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.6f : 1f);
            ui.Text(label, rect.CenterX, rect.CenterY - 6f * scale, textColor, scale, UiTextAlign.Center);
        }

        private static string FitText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= maxChars ? text : text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }

        private static string Money(float value)
        {
            return "$" + ((int)Math.Round(value)).ToString("N0", CultureInfo.InvariantCulture);
        }

        private void DrawMainMenu(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 0f);
            ui.Rect(0f, 0f, 500f, 540f, new Color(6, 10, 18, 86));
            ui.Text("METROPOLIS", 244f, 92f, new Color(255, 240, 188, 255), 3.2f, UiTextAlign.Center);
            ui.Text("CITY ARCHITECT", 244f, 168f, new Color(148, 228, 192, 255), 1.05f, UiTextAlign.Center);
            ui.Rect(54f, 198f, 380f, 2f, new Color(208, 176, 104, 180));
            ui.Text("BUILD ROADS  •  ZONE DISTRICTS  •  POWER THE CITY", 244f, 212f,
                new Color(214, 226, 242, 240), 0.46f, UiTextAlign.Center);
            ui.Text("BALANCE TAXES  •  MANAGE TRAFFIC  •  GROW A METROPOLIS", 244f, 230f,
                new Color(180, 198, 222, 225), 0.42f, UiTextAlign.Center);
            // Decorative skyline silhouettes.
            for (int i = 0; i < 12; i++)
            {
                float bx = 20f + i * 38f;
                float bh = 38f + ((i * 47) % 76);
                ui.Rect(bx, 520f - bh, 28f, bh, new Color(16, 24, 36, 190));
                for (int w = 0; w < 3; w++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        if (((i + w + k) % 3) != 0)
                        {
                            ui.Rect(bx + 4f + w * 7f, 526f - bh + k * 12f, 3f, 4f,
                                new Color(255, 224, 136, 150));
                        }
                    }
                }
            }

            float cx = CityUiLayout.MainMenuCenterX;
            float top = CityUiLayout.MainMenuTopY;
            UiMenu menu = _game.MainMenu;
            ui.Panel(cx - CityUiLayout.MainMenuWidth * 0.5f, top, CityUiLayout.MainMenuWidth,
                44f + menu.Count * 40f + (menu.Count - 1) * 8f + 16f, new Color(10, 14, 22, 238), BorderGold, 2f);
            ui.Text("CITY HALL", cx, top + 10f, GoldText, 1.15f, UiTextAlign.Center);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, cx, top, CityUiLayout.MainMenuWidth,
                    CityUiLayout.MainMenuItemHeight, CityUiLayout.MainMenuSpacing, CityUiLayout.MainMenuTitleHeight);
                CityUiRect rect = new CityUiRect(item.X, item.Y, item.Width, item.Height);
                DrawButton(ui, rect, menu.Items[i], menu.SelectedIndex == i, true,
                    menu.SelectedIndex == i ? new Color(255, 246, 218, 255) : DimText, 0.62f);
            }

            ui.Text("ALIS CITY SIMULATION  •  ISOMETRIC PIXEL ART", 480f, 516f, new Color(176, 198, 224, 230), 0.4f,
                UiTextAlign.Center);
            DrawNotifications(ui);
        }

        private void DrawLoadGame(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 150f);
            CityUiRect panel = CityUiLayout.LoadPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, PanelDark, BorderGold, 2f);
            ui.Text("LOAD CITY", 480f, panel.Y + 12f, GoldText, 1.2f, UiTextAlign.Center);
            for (int i = 0; i <= CitySaveManager.MaxSlot; i++)
            {
                CityUiRect row = CityUiLayout.LoadSlotRow(i);
                CitySaveInfo info = _game.GetSaveInfo(i);
                bool selected = _game.LoadSlotIndex == i;
                DrawButton(ui, row, string.Empty, selected, true, DimText);
                ui.Text(info.Title, row.X + 10f, row.Y + 6f, selected ? GoldText : BlueText, 0.48f);
                ui.Text(info.Exists ? info.Summary : "EMPTY SLOT", row.X + 10f, row.Y + 23f,
                    info.Exists ? new Color(218, 232, 248, 240) : new Color(126, 134, 150, 230), 0.34f);
            }

            DrawButton(ui, CityUiLayout.LoadBackButton, "BACK", false, true, DimText, 0.5f);
            ui.Text("UP/DOWN SELECT   ENTER LOAD   ESC BACK   CLICK A SLOT TO LOAD", 480f, 470f,
                new Color(190, 206, 228, 230), 0.4f, UiTextAlign.Center);
            DrawNotifications(ui);
        }

        private void DrawOptions(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 130f);
            CityUiRect panel = CityUiLayout.OptionsPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, PanelDark, BorderGold, 2f);
            ui.Text("OPTIONS", 480f, panel.Y + 14f, GoldText, 1.35f, UiTextAlign.Center);
            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME" };
            for (int row = 0; row < 3; row++)
            {
                CityUiRect rect = CityUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(38, 50, 68, 240) : new Color(16, 24, 34, 226),
                    selected ? GoldText : new Color(110, 124, 144, 180), selected ? 1.5f : 1f);
                ui.Text(labels[row], rect.X + 8f, rect.Y + 9f, selected ? new Color(255, 246, 218, 255) : DimText, 0.44f);
                float value = _game.Settings.GetVolume(row);
                float barX = 468f;
                float barY = rect.Y + 10f;
                ui.Rect(barX, barY, 104f, 10f, new Color(24, 28, 40, 255));
                ui.Rect(barX, barY, 104f * value, 10f, row == 0 ? GoldText : row == 1 ? BlueText :
                    new Color(238, 152, 110, 255));
                ui.Outline(barX, barY, 104f, 10f, 1f, new Color(212, 220, 238, 160));
                ui.Text(((int)Math.Round(value * 100f)).ToString(CultureInfo.InvariantCulture) + "%", 548f,
                    rect.Y + 10f, new Color(244, 246, 252, 255), 0.36f, UiTextAlign.Center);
                DrawButton(ui, CityUiLayout.OptionMinusButton(row), "-", false, true, GoldText, 0.55f);
                DrawButton(ui, CityUiLayout.OptionPlusButton(row), "+", false, true, GoldText, 0.55f);
            }

            DrawButton(ui, CityUiLayout.OptionsBackButton, "BACK", _game.OptionsRowIndex == 3, true,
                _game.OptionsRowIndex == 3 ? new Color(255, 246, 218, 255) : DimText, 0.54f);
            ui.Text("UP/DOWN SELECT   LEFT/RIGHT ADJUST   ESC BACK", 480f, 452f,
                new Color(190, 206, 228, 230), 0.4f, UiTextAlign.Center);
            DrawNotifications(ui);
        }

        private void DrawHud(UiBatch ui)
        {
            ui.Panel(0f, 0f, CityConfig.DesignWidth, 38f, new Color(8, 14, 22, 238),
                new Color(126, 146, 172, 180), 1f);
            EconomyManager eco = _game.Economy;
            int population = _game.Population.Population;
            float happiness = _game.Happiness.AverageHappiness;
            string modeText = ModeLabel(_game.Time.Speed);
            string line1 = Money(eco.Money) + "   POP " + population + "   HAPPY " + happiness.ToString("0", CultureInfo.InvariantCulture) +
                           "%   POWER " + _game.Electricity.TotalDemand.ToString("0", CultureInfo.InvariantCulture) + "/" +
                           _game.Electricity.TotalProduction.ToString("0", CultureInfo.InvariantCulture) + " MW   WATER " +
                           _game.Water.TotalDemand.ToString("0", CultureInfo.InvariantCulture) + "/" +
                           _game.Water.TotalProduction.ToString("0", CultureInfo.InvariantCulture);
            string line2 = _game.Time.FormattedTime + "   SPEED " + modeText + "   " +
                           _game.Weather.Label.ToUpperInvariant() + "   R/C/I DEMAND " +
                           _game.Population.ResidentialDemand.ToString("0.00", CultureInfo.InvariantCulture) + "/" +
                           _game.Population.CommercialDemand.ToString("0.00", CultureInfo.InvariantCulture) + "/" +
                           _game.Population.IndustrialDemand.ToString("0.00", CultureInfo.InvariantCulture) +
                           "   VC " + _game.Traffic.ActiveVehicleCount;
            ui.Text(line1, 8f, 4f, new Color(244, 234, 198, 255), 0.34f);
            ui.Text(line2, 8f, 20f, new Color(188, 208, 232, 250), 0.29f);
            for (int i = 0; i < CityUiLayout.HudButtonCount; i++)
            {
                CityUiRect rect = CityUiLayout.HudButtonRect(i);
                bool active = (i == 0 && _game.ActivePanel == CityPanel.Economy) ||
                              (i == 1 && _game.ActivePanel == CityPanel.Population) ||
                              (i == 2 && _game.ActivePanel == CityPanel.Statistics) ||
                              (i == 3 && _game.ActivePanel == CityPanel.Objectives) ||
                              (i == 4 && _game.ActivePanel == CityPanel.InformationLayers);
                string label = CityUiLayout.HudButtonLabel(i);
                if (i == 5)
                {
                    label = _game.Time.Speed == GameSpeed.Paused ? "PAUSED" :
                        _game.Time.Speed == GameSpeed.Fast ? "FAST" :
                        _game.Time.Speed == GameSpeed.VeryFast ? "V.FAST" : "NORMAL";
                }

                DrawButton(ui, rect, label, active, true,
                    _game.Time.Speed == GameSpeed.Paused && i == 5 ? BadRed :
                    active ? GoldText : new Color(206, 220, 240, 245), 0.31f);
            }
        }

        private static string ModeLabel(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Paused: return "PAUSED";
                case GameSpeed.Fast: return "FAST";
                case GameSpeed.VeryFast: return "VERY FAST";
                default: return "NORMAL";
            }
        }

        private void DrawBuildBar(UiBatch ui)
        {
            ui.Panel(0f, 424f, CityConfig.DesignWidth, 116f, new Color(8, 14, 22, 240),
                new Color(126, 146, 172, 185), 1f);
            List<BuildMenuItem> items = _game.GetBuildMenuItems();
            for (int i = 0; i < items.Count && i < CityUiLayout.VisibleBuildItems; i++)
            {
                BuildMenuItem item = items[i];
                CityUiRect rect = CityUiLayout.BuildItemButton(i);
                bool selected = _game.SelectedBuildItemId == item.Id;
                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                Color fill = selected ? new Color(42, 56, 76, 245) : hover ? new Color(28, 40, 54, 240) :
                    new Color(16, 24, 34, 232);
                Color border = selected ? GoldText : hover ? new Color(220, 202, 156, 230) :
                    new Color(104, 118, 138, 195);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.5f : 1f);
                Image icon = GetImage(item.IconResource);
                if (icon != null)
                {
                    ui.Image(icon, rect.X + 3f, rect.Y + 7f, 20f, 20f);
                }

                string label = FitText(ShortItemName(item), 12);
                ui.Text(label, rect.X + 25f, rect.Y + 3f, selected ? new Color(255, 246, 218, 255) :
                    new Color(196, 212, 236, 248), 0.22f);
                if (item.Cost > 0)
                {
                    ui.Text("$" + item.Cost.ToString(CultureInfo.InvariantCulture), rect.X + 25f, rect.Y + 18f,
                        _game.Economy.Money >= item.Cost ? new Color(250, 224, 152, 245) : BadRed, 0.24f);
                }
                else
                {
                    ui.Text(item.Kind == BuildToolKind.Zone ? "ZONE" : "-", rect.X + 25f, rect.Y + 18f,
                        BlueText, 0.24f);
                }
            }

            for (int i = 0; i < CityUiLayout.CategoryCount; i++)
            {
                CityUiRect tab = CityUiLayout.CategoryTab(i);
                bool selected = (int)_game.SelectedCategory == i;
                DrawButton(ui, tab, CityUiLayout.CategoryLabel(i), selected, true,
                    selected ? new Color(255, 246, 218, 255) : new Color(190, 206, 228, 240), 0.27f);
            }

            ui.Text("BRUSH", 654f, 513f, DimText, 0.27f);
            DrawButton(ui, CityUiLayout.BrushMinusButton, "-", false, true, GoldText, 0.45f);
            ui.Text(_game.ZoneBrushSize.ToString(CultureInfo.InvariantCulture), 689f, 514f, GoldText, 0.34f,
                UiTextAlign.Center);
            DrawButton(ui, CityUiLayout.BrushPlusButton, "+", false, true, GoldText, 0.45f);

            string selectedInfo = "SELECT A CATEGORY AND TOOL";
            BuildMenuItem selectedItem = null;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id == _game.SelectedBuildItemId)
                {
                    selectedItem = items[i];
                    break;
                }
            }

            if (_game.ToolKind != BuildToolKind.None && selectedItem != null)
            {
                selectedInfo = selectedItem.DisplayName + (selectedItem.Cost > 0 ? "  $" + selectedItem.Cost : string.Empty);
            }
            else if (_game.SelectedBuilding != null)
            {
                selectedInfo = "SELECTED: " + _game.SelectedBuilding.Definition.Name;
            }

            ui.Text(selectedInfo, 744f, 513f, new Color(214, 228, 246, 240), 0.28f);
            if (selectedItem != null && !string.IsNullOrEmpty(selectedItem.Description))
            {
                ui.Text(FitText(selectedItem.Description, 54), 8f, 536f, new Color(150, 170, 194, 225), 0.19f);
            }
            else
            {
                ui.Text("LMB BUILD / SELECT   RMB CANCEL   WHEEL/MIDDLE CAMERA   SPACE PAUSE   T SPEED   TAB LAYERS   F3 DEBUG",
                    8f, 536f, new Color(150, 170, 194, 225), 0.19f);
            }
        }

        private static string ShortItemName(BuildMenuItem item)
        {
            if (item.Kind == BuildToolKind.Zone)
            {
                return "ZONE " + item.DisplayName.Replace("Zone: ", string.Empty).ToUpperInvariant();
            }

            return item.DisplayName.ToUpperInvariant();
        }

        private void DrawBuildingPanel(UiBatch ui)
        {
            Building b = _game.SelectedBuilding;
            if (b == null)
            {
                return;
            }

            CityUiRect panel = CityUiLayout.BuildingPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, 286f, PanelDark, BorderGold, 1.6f);
            float x = panel.X + 8f;
            float y = panel.Y + 6f;
            ui.Text(FitText(b.Definition.Name.ToUpperInvariant(), 26), x, y, GoldText, 0.42f);
            y += 15f;
            ui.Text(b.Definition.Category + "  LV." + b.Level + "  " + b.StateLabel, x, y, DimText, 0.29f);
            y += 13f;
            ui.Text("COST " + Money(b.Definition.Cost) + "  MAINT " + Money(b.Definition.Maintenance) + "/h", x, y,
                new Color(216, 226, 242, 240), 0.27f);
            y += 13f;
            ui.Text("POWER: " + b.PowerState + "  WATER: " + b.WaterState, x, y,
                b.PowerState == PowerState.Powered && (b.WaterState == WaterState.Connected || !b.Definition.RequiresWater)
                    ? GoodGreen : BadRed, 0.27f);
            y += 13f;
            ui.Text("ROAD: " + (b.HasRoadAccess ? "YES" : "NO") + "  EFF " +
                   (b.Efficiency * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", x, y,
                b.HasRoadAccess ? GoodGreen : BadRed, 0.27f);
            y += 13f;
            if (b.Definition.ResidentCapacity > 0)
            {
                ui.Text("RESIDENTS " + b.Occupants + "/" + b.ResidentCapacity.ToString("0", CultureInfo.InvariantCulture), x, y, DimText, 0.27f);
                y += 12f;
            }

            if (b.Definition.JobCapacity > 0)
            {
                ui.Text("WORKERS " + b.Workers + "/" + b.JobCapacity.ToString("0", CultureInfo.InvariantCulture) +
                       "  JOBS", x, y, DimText, 0.27f);
                y += 12f;
            }

            if (b.Definition.StudentCapacity > 0)
            {
                ui.Text("STUDENTS " + b.Students + "/" + b.StudentCapacity.ToString("0", CultureInfo.InvariantCulture), x, y, DimText, 0.27f);
                y += 12f;
            }

            if (b.Definition.PatientCapacity > 0)
            {
                ui.Text("PATIENTS " + b.Patients + "/" + b.PatientCapacity.ToString("0", CultureInfo.InvariantCulture), x, y, DimText, 0.27f);
                y += 12f;
            }

            if (b.Definition.PowerOutput > 0 || b.Definition.PowerConsumption > 0 ||
                b.Definition.WaterOutput > 0 || b.Definition.WaterConsumption > 0)
            {
                ui.Text("PROD " + b.PowerOutput.ToString("0", CultureInfo.InvariantCulture) + " MW/" +
                       b.WaterOutput.ToString("0", CultureInfo.InvariantCulture) + " W  CONS " +
                       b.PowerConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                       b.WaterConsumption.ToString("0", CultureInfo.InvariantCulture), x, y,
                    new Color(190, 216, 242, 240), 0.25f);
                y += 12f;
            }

            if (b.Definition.InfluenceRadius > 0)
            {
                ui.Text("COVERAGE R" + b.Definition.InfluenceRadius + "  SERVICE " +
                       (b.ServiceCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", x, y, DimText, 0.26f);
                y += 12f;
            }

            if (b.IsUpgrading)
            {
                ui.Text("UPGRADING " + b.UpgradeHoursRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "h", x, y,
                    BlueText, 0.27f);
            }
            else if (b.Level < 3)
            {
                ui.Text("NEXT LV." + (b.Level + 1) + "  " + Money(b.UpgradeCost) + "  " +
                       b.UpgradeHours.ToString("0.0", CultureInfo.InvariantCulture) + "h", x, y,
                    new Color(214, 226, 242, 235), 0.26f);
            }
            else
            {
                ui.Text("MAXIMUM LEVEL", x, y, GoodGreen, 0.27f);
            }

            string[] actions =
            {
                b.Level >= 3 ? "MAX LEVEL" : "UPGRADE " + Money(b.UpgradeCost),
                b.Enabled ? "DISABLE" : "ENABLE",
                b.State == BuildingState.Damaged ? "REPAIR" : "REPAIR -",
                "DEMOLISH +" + Money(b.RefundValue),
                "STATS"
            };
            for (int i = 0; i < actions.Length; i++)
            {
                CityUiRect rect = CityUiLayout.BuildingActionButton(i);
                DrawButton(ui, rect, actions[i], false, true,
                    i == 3 ? new Color(255, 168, 152, 250) : new Color(216, 228, 244, 245), 0.27f);
            }
        }

        private void DrawActivePanel(UiBatch ui)
        {
            CityUiRect panel = CityUiLayout.ModalPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, PanelDark, BorderGold, 2f);
            DrawButton(ui, CityUiLayout.ModalCloseButton, "X", false, true, GoldText, 0.45f);
            switch (_game.ActivePanel)
            {
                case CityPanel.Economy: DrawEconomyPanel(ui, panel); break;
                case CityPanel.Population: DrawPopulationPanel(ui, panel); break;
                case CityPanel.Statistics: DrawStatisticsPanel(ui, panel); break;
                case CityPanel.Objectives: DrawObjectivesPanel(ui, panel); break;
                case CityPanel.InformationLayers: DrawInfoLayersPanel(ui, panel); break;
            }
        }

        private void DrawEconomyPanel(UiBatch ui, CityUiRect panel)
        {
            EconomyManager eco = _game.Economy;
            ui.Text("ECONOMY & TAXES", panel.CenterX, panel.Y + 10f, GoldText, 0.95f, UiTextAlign.Center);
            float x = panel.X + 20f;
            float y = panel.Y + 42f;
            ui.Text("TREASURY " + Money(eco.Money) + "   DEBT " + Money(eco.Debt), x, y, GoldText, 0.4f);
            y += 16f;
            ui.Text("INCOME " + Money(eco.LastIncome) + "/h   EXPENSES " + Money(eco.LastExpenses) +
                   "/h   BALANCE " + Money(eco.LastBalance) + "/h", x, y,
                eco.LastBalance >= 0f ? GoodGreen : BadRed, 0.34f);
            y += 18f;
            for (int row = 0; row < 3; row++)
            {
                CityUiRect rect = CityUiLayout.TaxRow(row);
                bool selected = false;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, new Color(16, 24, 34, 230),
                    new Color(104, 120, 142, 190), 1f);
                ui.Text(_game.Economy.Tax.GetLabel(row), rect.X + 8f, rect.Y + 9f, DimText, 0.36f);
                ui.Text((_game.Economy.Tax.GetTax(row) * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                    580f, rect.Y + 8f, GoldText, 0.42f, UiTextAlign.Center);
                DrawButton(ui, CityUiLayout.TaxMinusButton(row), "-", false, true, GoldText, 0.46f);
                DrawButton(ui, CityUiLayout.TaxPlusButton(row), "+", false, true, GoldText, 0.46f);
                _ = selected;
            }

            float by = panel.Y + 276f;
            ui.Text("REV  RES " + Money(eco.LastResidentialTaxRevenue) + "  COM " + Money(eco.LastCommercialTaxRevenue) +
                   "  IND " + Money(eco.LastIndustrialTaxRevenue) + "  OTHER " + Money(eco.LastOtherIncome),
                x, by, new Color(190, 218, 244, 240), 0.28f);
            ui.Text("EXP  MAINT " + Money(eco.LastMaintenanceCosts) + "  SERVICE " + Money(eco.LastServiceCosts) +
                   "  SALARY " + Money(eco.LastSalaryCosts) + "  INFRA " + Money(eco.LastInfrastructureCosts),
                x, by + 14f, new Color(216, 200, 180, 240), 0.27f);
            ui.Text("REPAIR " + Money(eco.LastRepairCosts) + "  TRANSPORT " + Money(eco.LastTransportCosts) +
                   "  PERIODS " + eco.BudgetPeriods + "   (AUTO BUDGET EVERY GAME HOUR)",
                x, by + 28f, new Color(188, 202, 224, 235), 0.26f);
        }

        private void DrawPopulationPanel(UiBatch ui, CityUiRect panel)
        {
            PopulationManager p = _game.Population;
            ui.Text("POPULATION & DEMAND", panel.CenterX, panel.Y + 10f, GoldText, 0.95f, UiTextAlign.Center);
            float x = panel.X + 24f;
            float y = panel.Y + 44f;
            ui.Text("CITIZENS " + p.Population + "   HOUSING " + p.HousingOccupied + "/" + p.HousingCapacity.ToString("0", CultureInfo.InvariantCulture) +
                   "   GROWTH " + p.LastGrowth.ToString("+0;-0;0", CultureInfo.InvariantCulture), x, y, GoldText, 0.4f);
            y += 20f;
            ui.Text("WORKFORCE " + p.Workforce + "   EMPLOYED " + p.EmployedCount + "   UNEMPLOYMENT " +
                   (p.UnemploymentRate * 100f).ToString("0.0", CultureInfo.InvariantCulture) + "%", x, y, DimText, 0.36f);
            y += 18f;
            ui.Text("AVG INCOME " + Money(p.AverageIncome) + "/h   HEALTH " + p.AverageHealth.ToString("0", CultureInfo.InvariantCulture) +
                   "%   EDUCATION " + (p.AverageEducation * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", x, y, DimText, 0.36f);
            y += 18f;
            ui.Text("HAPPINESS " + p.AverageHappiness.ToString("0", CultureInfo.InvariantCulture) + "%   SATISFACTION " +
                   p.AverageSatisfaction.ToString("0", CultureInfo.InvariantCulture) + "%   BIRTHS " + p.Births +
                   "   IN/OUT " + p.TotalMovedIn + "/" + p.TotalMovedOut, x, y, DimText, 0.34f);
            y += 24f;
            DrawDemandBar(ui, x, y, "RESIDENTIAL DEMAND", p.ResidentialDemand, new Color(92, 224, 140, 240));
            y += 24f;
            DrawDemandBar(ui, x, y, "COMMERCIAL DEMAND", p.CommercialDemand, new Color(92, 176, 246, 240));
            y += 24f;
            DrawDemandBar(ui, x, y, "INDUSTRIAL DEMAND", p.IndustrialDemand, new Color(246, 198, 82, 240));
            y += 28f;
            ui.Text("JOBS " + p.JobsFilled + "/" + p.JobCapacity + "   (COM " + _game.Employment.CommercialJobs +
                   "  IND " + _game.Employment.IndustrialJobs + "  SVC " + _game.Employment.ServiceJobs + ")", x, y,
                new Color(192, 212, 238, 240), 0.34f);
            ui.Text("SCHOOL AGE " + p.SchoolAgePopulation + "   UNIVERSITY AGE " + p.UniversityAgePopulation +
                   "   VISUAL AGENTS " + _game.Population.ActiveVisualAgents, x, y + 16f,
                new Color(172, 196, 224, 235), 0.32f);
        }

        private static void DrawDemandBar(UiBatch ui, float x, float y, string label, float value, Color color)
        {
            ui.Text(label, x, y, DimText, 0.34f);
            float barX = 430f;
            ui.Rect(barX, y + 4f, 260f, 9f, new Color(22, 28, 40, 255));
            ui.Rect(barX, y + 4f, 260f * CityConfig.Clamp(value, 0f, 1f), 9f, color);
            ui.Outline(barX, y + 4f, 260f, 9f, 1f, new Color(190, 204, 226, 150));
            ui.Text((value * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", 716f, y, GoldText, 0.34f,
                UiTextAlign.Right);
        }

        private void DrawStatisticsPanel(UiBatch ui, CityUiRect panel)
        {
            StatisticsManager stats = _game.Statistics;
            CityStatisticsSnapshot latest = stats.Latest;
            ui.Text("CITY STATISTICS", panel.CenterX, panel.Y + 10f, GoldText, 0.95f, UiTextAlign.Center);
            float x = panel.X + 20f;
            float y = panel.Y + 40f;
            if (latest == null)
            {
                ui.Text("NO SNAPSHOTS YET - ADVANCE TIME TO RECORD STATISTICS", panel.CenterX, y + 20f, DimText, 0.42f,
                    UiTextAlign.Center);
                return;
            }

            ui.Text("POP " + latest.Population + "  GROWTH " + latest.GrowthRate.ToString("+0.0%;-0.0%;0.0%", CultureInfo.InvariantCulture) +
                   "  UNEMP " + (latest.Unemployment * 100f).ToString("0.0", CultureInfo.InvariantCulture) +
                   "%  HAPPY " + latest.Happiness.ToString("0", CultureInfo.InvariantCulture) + "%", x, y, GoldText, 0.32f);
            y += 14f;
            ui.Text("INC " + Money(latest.Income) + "/h  EXP " + Money(latest.Expenses) + "/h  BAL " + Money(latest.Balance) +
                   "/h  MONEY " + Money(latest.Money), x, y, new Color(192, 218, 244, 240), 0.3f);
            y += 14f;
            ui.Text("POWER " + latest.PowerConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                   latest.PowerProduction.ToString("0", CultureInfo.InvariantCulture) + " MW  WATER " +
                   latest.WaterConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                   latest.WaterProduction.ToString("0", CultureInfo.InvariantCulture) +
                   "  TRAFFIC " + (latest.Traffic * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", x, y,
                new Color(182, 208, 228, 240), 0.3f);
            y += 14f;
            ui.Text("CRIME " + (latest.Crime * 100f).ToString("0", CultureInfo.InvariantCulture) +
                   "%  POLLUTION " + latest.Pollution.ToString("0", CultureInfo.InvariantCulture) +
                   "  HEALTH COV " + (latest.HealthCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) +
                   "%  EDUCATION COV " + (latest.EducationCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) +
                   "%  SNAPSHOTS " + stats.SnapshotCount, x, y, new Color(188, 206, 232, 235), 0.27f);

            float graphY = panel.Y + 144f;
            DrawHistoryGraph(ui, panel.X + 18f, graphY, 274f, 150f, "POPULATION", s => s.Population, 1f, GoodGreen);
            DrawHistoryGraph(ui, panel.X + 302f, graphY, 274f, 150f, "HAPPINESS", s => s.Happiness, 100f, GoldText);
            DrawHistoryGraph(ui, panel.X + 18f, graphY + 158f, 274f, 34f, "BALANCE", s => s.Balance, 200f, BlueText);
            DrawHistoryGraph(ui, panel.X + 302f, graphY + 158f, 274f, 34f, "TRAFFIC", s => s.Traffic * 100f, 100f,
                new Color(244, 146, 96, 240));
        }

        private void DrawHistoryGraph(UiBatch ui, float x, float y, float width, float height, string label,
            Func<CityStatisticsSnapshot, float> selector, float maxValue, Color color)
        {
            ui.Panel(x, y, width, height, new Color(12, 20, 30, 220), new Color(92, 112, 138, 180), 1f);
            ui.Text(label, x + 6f, y + 4f, color, 0.28f);
            IReadOnlyList<CityStatisticsSnapshot> history = _game.Statistics.History;
            if (history.Count < 2)
            {
                return;
            }

            float min = float.MaxValue;
            float max = 0f;
            for (int i = 0; i < history.Count; i++)
            {
                float v = selector(history[i]);
                if (v < min) min = v;
                if (v > max) max = v;
            }

            if (max <= min) max = min + 1f;
            if (maxValue > 0f && max < maxValue * 0.5f && label == "HAPPINESS") max = maxValue;
            float plotX = x + 6f;
            float plotY = y + 17f;
            float plotW = width - 12f;
            float plotH = height - 23f;
            Vector2F previous = Vec.Zero;
            for (int i = 0; i < history.Count; i++)
            {
                float value = selector(history[i]);
                float t = history.Count == 1 ? 0f : i / (float)(history.Count - 1);
                float px = plotX + t * plotW;
                float py = plotY + plotH - CityConfig.Clamp((value - min) / (max - min), 0f, 1f) * plotH;
                if (i > 0)
                {
                    ui.Line(previous.X, previous.Y, px, py, 1.4f, color);
                }

                previous = new Vector2F(px, py);
            }
        }

        private void DrawObjectivesPanel(UiBatch ui, CityUiRect panel)
        {
            ui.Text("CITY OBJECTIVES", panel.CenterX, panel.Y + 10f, GoldText, 0.95f, UiTextAlign.Center);
            float y = panel.Y + 44f;
            IReadOnlyList<CityGoal> goals = _game.Goals.Goals;
            for (int i = 0; i < goals.Count; i++)
            {
                CityGoal g = goals[i];
                bool current = _game.Goals.CurrentGoal == g;
                Color color = g.Completed ? GoodGreen : current ? GoldText : DimText;
                if (current)
                {
                    ui.Panel(panel.X + 16f, y - 4f, panel.Width - 32f, 31f, new Color(32, 44, 62, 230),
                        new Color(200, 174, 106, 200), 1f);
                }

                string prefix = g.Completed ? "[X] " : "[ ] ";
                ui.Text(prefix + g.Description, panel.X + 26f, y, color, 0.38f);
                string detail = g.Completed ? "COMPLETED  +$" + g.RewardMoney :
                    "REWARD $" + g.RewardMoney + (g.TargetValue > 0 ? "   PROGRESS " + g.Progress.ToString("0", CultureInfo.InvariantCulture) + "/" + g.TargetValue.ToString("0", CultureInfo.InvariantCulture) : string.Empty);
                ui.Text(detail, panel.Right - 28f, y + 2f, g.Completed ? GoodGreen : new Color(170, 192, 220, 235),
                    0.29f, UiTextAlign.Right);
                y += 35f;
            }

            ui.Text("GOALS GUIDE GROWTH AND GRANT CASH REWARDS WHEN COMPLETED", panel.CenterX, panel.Bottom - 24f,
                new Color(170, 190, 216, 230), 0.32f, UiTextAlign.Center);
        }

        private void DrawInfoLayersPanel(UiBatch ui, CityUiRect panel)
        {
            ui.Text("INFORMATION MAP LAYERS", panel.CenterX, panel.Y + 10f, GoldText, 0.95f, UiTextAlign.Center);
            string[] labels = { "NORMAL", "ELECTRICITY", "WATER", "TRAFFIC", "POLLUTION", "HAPPINESS", "SECURITY", "HEALTH", "EDUCATION" };
            Color[] colors =
            {
                new Color(200, 210, 224, 255), new Color(255, 224, 104, 255), new Color(88, 196, 255, 255),
                new Color(246, 150, 72, 255), new Color(232, 120, 72, 255), new Color(120, 232, 146, 255),
                new Color(110, 144, 246, 255), new Color(246, 112, 164, 255), new Color(246, 194, 88, 255)
            };
            for (int i = 0; i < labels.Length; i++)
            {
                CityUiRect rect = CityUiLayout.InfoLayerButton(i);
                DrawButton(ui, rect, labels[i], (int)_game.CurrentInfoLayer == i, true, colors[i], 0.4f);
            }

            ui.Text("TAB ALSO CYCLES LAYERS   CLOSE WITH X OR ESC", panel.CenterX, panel.Bottom - 24f,
                new Color(170, 190, 216, 230), 0.32f, UiTextAlign.Center);
        }

        private void DrawPauseMenu(UiBatch ui)
        {
            ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(4, 8, 16, 150));
            float cx = CityUiLayout.PauseMenuCenterX;
            float top = CityUiLayout.PauseMenuTopY;
            UiMenu menu = _game.PauseMenu;
            ui.Panel(cx - CityUiLayout.PauseMenuWidth * 0.5f, top, CityUiLayout.PauseMenuWidth,
                CityUiLayout.PauseMenuTitleHeight + menu.Count * CityUiLayout.PauseMenuItemHeight +
                (menu.Count - 1) * CityUiLayout.PauseMenuSpacing + 20f, PanelDark, BorderGold, 2f);
            ui.Text("PAUSED", cx, top + 10f, GoldText, 1.2f, UiTextAlign.Center);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, cx, top, CityUiLayout.PauseMenuWidth,
                    CityUiLayout.PauseMenuItemHeight, CityUiLayout.PauseMenuSpacing, CityUiLayout.PauseMenuTitleHeight);
                DrawButton(ui, new CityUiRect(item.X, item.Y, item.Width, item.Height), menu.Items[i],
                    menu.SelectedIndex == i, true,
                    menu.SelectedIndex == i ? new Color(255, 246, 218, 255) : DimText, 0.56f);
            }

            ui.Text("POP " + _game.Population.Population + "   " + Money(_game.Economy.Money) + "   " +
                   _game.Time.FormattedTime, cx, top + 286f, new Color(190, 214, 240, 235), 0.36f, UiTextAlign.Center);
            ui.Text("ESC RESUME   ENTER SELECT   F3 DEBUG   F11 FULLSCREEN", 480f, 462f,
                new Color(170, 190, 216, 225), 0.38f, UiTextAlign.Center);
        }

        private void DrawNotifications(UiBatch ui)
        {
            IReadOnlyList<CityNotification> notifications = _game.Notifications;
            float y = 42f;
            for (int i = 0; i < notifications.Count; i++)
            {
                CityNotification n = notifications[i];
                Color accent = n.Type == NotificationType.Positive ? GoodGreen :
                    n.Type == NotificationType.Warning ? new Color(255, 212, 108, 255) :
                    n.Type == NotificationType.Danger ? BadRed : BlueText;
                float fade = CityConfig.Clamp(n.RemainingSeconds / 0.35f, 0f, 1f);
                float w = CityConfig.Clamp(34f + n.Text.Length * 4.1f, 120f, 520f);
                ui.Panel(480f - w * 0.5f, y, w, 18f, new Color(10, 14, 22, (int)(220 * fade)),
                    new Color(accent.R, accent.G, accent.B, (int)(220 * fade)), 1f);
                ui.Text(n.Text, 480f, y + 3f, new Color(accent.R, accent.G, accent.B, (int)(255 * fade)), 0.34f,
                    UiTextAlign.Center);
                y += 20f;
            }
        }

        private void DrawDebugOverlay(UiBatch ui)
        {
            List<string> lines = _game.Debug.BuildStatsLines(_game, _smoothedFps, _lastDelta);
            CityUiRect debugPanel = CityUiLayout.DebugPanel;
            ui.Panel(debugPanel.X, debugPanel.Y, debugPanel.Width, debugPanel.Height,
                new Color(4, 10, 16, 226), new Color(96, 196, 236, 190), 1.1f);
            ui.Text("F3 DEBUG  (CLICK LAYERS)", 10f, 48f, new Color(156, 236, 255, 255), 0.34f);
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(lines[i], 10f, 64f + i * 13f, new Color(190, 224, 238, 240), 0.25f);
            }

            for (int i = 0; i < CityDebug.AllFlags.Length; i++)
            {
                CityUiRect row = CityUiLayout.DebugFlagRow(i);
                bool on = _game.Debug.IsEnabled(CityDebug.AllFlags[i]);
                bool hover = _mouseValid && row.Contains(_mouseX, _mouseY);
                if (hover)
                {
                    ui.Rect(row.X, row.Y, row.Width, row.Height, new Color(28, 52, 70, 170));
                }

                ui.Rect(row.X + 2f, row.Y + 3f, 8f, 8f, on ? new Color(110, 238, 206, 255) :
                    new Color(30, 36, 46, 255));
                ui.Outline(row.X + 2f, row.Y + 3f, 8f, 8f, 1f, new Color(156, 196, 214, 210));
                ui.Text(CityDebug.AllFlags[i].ToString().ToUpperInvariant(), row.X + 14f, row.Y, on ?
                    new Color(214, 246, 255, 250) : new Color(118, 128, 142, 225), 0.27f);
            }
        }
    }
}
