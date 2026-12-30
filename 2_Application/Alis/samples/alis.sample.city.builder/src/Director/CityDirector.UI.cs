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
using Alis.Extension.Language.Translator;

namespace Alis.Sample.CityBuilder
{
    /// <summary>
    /// The city director class
    /// </summary>
    public sealed partial class CityDirector
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoldText = new Color(255, 228, 156, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color DimText = new Color(178, 194, 214, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoodGreen = new Color(134, 232, 156, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BadRed = new Color(255, 112, 108, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BlueText = new Color(140, 214, 250, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color VioletText = new Color(202, 172, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color OceanText = new Color(98, 206, 214, 255);

        /// <summary>
        /// The sharp
        /// </summary>
        private static readonly UiWidgetTheme CityTheme = new UiWidgetTheme
        {
            PanelFill = new Color(10, 18, 28, 255),
            PanelRaised = new Color(20, 34, 48, 255),
            Border = new Color(72, 108, 136, 255),
            BorderBright = new Color(246, 208, 122, 255),
            Accent = new Color(246, 208, 122, 255),
            AccentSoft = new Color(94, 204, 194, 255),
            ButtonFill = new Color(20, 34, 48, 255),
            ButtonHover = new Color(30, 52, 68, 255),
            ButtonSelected = new Color(38, 84, 104, 255),
            ButtonDisabled = new Color(18, 24, 32, 255),
            Text = new Color(236, 244, 250, 255),
            MutedText = new Color(164, 186, 210, 255),
            SelectedText = new Color(255, 250, 228, 255),
            Track = new Color(8, 14, 22, 255),
            Positive = new Color(124, 228, 160, 255),
            Negative = new Color(255, 118, 112, 255),
            Shape = UiWidgetShape.Sharp
        };

        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme CityDangerTheme = BuildVariant(new Color(255, 172, 160, 255), new Color(255, 214, 204, 255));
        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme CityPausedTheme = BuildVariant(new Color(255, 146, 140, 255), new Color(255, 196, 186, 255));

        /// <summary>
        /// Builds the variant using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="selectedText">The selected text</param>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildVariant(Color text, Color selectedText)
        {
            UiWidgetTheme theme = CityTheme.Clone();
            theme.Text = text;
            theme.SelectedText = selectedText;
            theme.Accent = new Color(255, 140, 130, 255);
            theme.BorderBright = new Color(255, 160, 150, 255);
            return theme;
        }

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
                    if (_game.ActivePanel != CityPanel.None)
                    {
                        DrawActivePanel(ui);
                    }
                    else
                    {
                        DrawHud(ui);
                        DrawBuildBar(ui);
                        if (_game.SelectedBuilding != null)
                        {
                            DrawBuildingPanel(ui);
                        }

                        DrawNotifications(ui, 80f);
                        if (_game.Debug != null && _game.Debug.Enabled)
                        {
                            DrawDebugOverlay(ui);
                        }
                    }

                    break;
                case CityScreen.Paused:
                    DrawWorld(ui);
                    DrawPauseMenu(ui);
                    DrawNotifications(ui, 438f);
                    break;
            }
        }

        /// <summary>
        /// Ls the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string L(string text)
        {
            return SampleLocalization.Translate(text);
        }

        /// <summary>
        /// Draws the menu backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="dimAlpha">The dim alpha</param>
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
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(4, 8, 14, (int) dimAlpha));
            }
        }

        /// <summary>
        /// Draws the city button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="scale">The scale</param>
        /// <param name="theme">The theme</param>
        private void DrawCityButton(UiBatch ui, CityUiRect rect, string label, bool selected, bool enabled = true,
            float scale = 0.72f, UiWidgetTheme theme = null)
        {
            bool hover = enabled && _mouseValid && rect.Contains(_mouseX, _mouseY);
            UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, selected, hover, theme ?? CityTheme,
                scale, enabled);
        }

        /// <summary>
        /// Fits the text using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>The string</returns>
        private static string FitText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= maxChars ? text : text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }

        /// <summary>
        /// Fits the width using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxWidth">The max width</param>
        /// <param name="scale">The scale</param>
        /// <returns>The string</returns>
        private static string FitWidth(string text, float maxWidth, float scale)
        {
            if (string.IsNullOrEmpty(text) || scale <= 0f)
            {
                return string.Empty;
            }

            int maxChars = Math.Max(1, (int) (maxWidth / (BitmapFont.Advance * scale)));
            return FitText(text, maxChars);
        }

        /// <summary>
        /// Moneys the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Money(float value)
        {
            return "$" + ((int) Math.Round(value)).ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Alphas the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color Alpha(Color color, int alpha)
        {
            return new Color(color.R, color.G, color.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 0f);
            ui.Rect(0f, 0f, 520f, 540f, new Color(6, 12, 20, 110));
            ui.Rect(520f, 0f, 440f, 540f, new Color(6, 12, 20, 46));
            ui.Rect(520f, 0f, 2f, 540f, new Color(246, 208, 122, 90));

            // Civic skyline motif.
            for (int i = 0; i < 13; i++)
            {
                float bx = 16f + i * 39f;
                float bh = 44f + ((i * 47) % 76);
                ui.Rect(bx, 520f - bh, 29f, bh, new Color(14, 24, 38, 220));
                ui.Rect(bx, 520f - bh, 29f, 2f, new Color(94, 204, 194, 70));
                for (int w = 0; w < 3; w++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        if (((i + w + k) % 3) != 0)
                        {
                            ui.Rect(bx + 5f + w * 7f, 526f - bh + k * 12f, 3f, 4f,
                                new Color(255, 224, 136, 150));
                        }
                    }
                }
            }

            ui.Text(L("METROPOLIS"), 258f, 74f, new Color(255, 240, 188, 255), 3.0f, UiTextAlign.Center);
            ui.Text(L("CITY ARCHITECT"), 258f, 146f, new Color(148, 228, 208, 255), 1.0f, UiTextAlign.Center);
            ui.Rect(64f, 174f, 388f, 2f, new Color(246, 208, 122, 190));
            ui.Rect(64f, 208f, 388f, 1f, new Color(246, 208, 122, 70));
            ui.Text(L("BUILD ROADS  •  ZONE DISTRICTS  •  POWER THE CITY"), 258f, 186f,
                new Color(222, 234, 246, 245), 0.68f, UiTextAlign.Center);
            ui.Text(L("BALANCE TAXES  •  MANAGE TRAFFIC  •  GROW A METROPOLIS"), 258f, 218f,
                new Color(188, 208, 228, 235), 0.65f, UiTextAlign.Center);

            // Decorative municipal dashboard chips.
            float chipX = 52f;
            DrawChipLocalized(ui, ref chipX, 252f, L("BUDGET") + "  " + L("BALANCE"), OceanText, 0.65f);
            DrawChipLocalized(ui, ref chipX, 276f, L("POWER") + "  " + L("WATER") + "  " + L("TRAFFIC"), GoldText, 0.65f);

            float cx = CityUiLayout.MainMenuCenterX;
            float top = CityUiLayout.MainMenuTopY;
            UiMenu menu = _game.MainMenu;
            float panelHeight = CityUiLayout.MainMenuTitleHeight + menu.Count * CityUiLayout.MainMenuItemHeight +
                                (menu.Count - 1) * CityUiLayout.MainMenuSpacing + 18f;
            UiWidgets.Panel(ui, cx - CityUiLayout.MainMenuWidth * 0.5f, top, CityUiLayout.MainMenuWidth, panelHeight,
                CityTheme, true, true);
            ui.Text(L("CITY HALL"), cx, top + 12f, GoldText, 1.0f, UiTextAlign.Center);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, cx, top, CityUiLayout.MainMenuWidth,
                    CityUiLayout.MainMenuItemHeight, CityUiLayout.MainMenuSpacing, CityUiLayout.MainMenuTitleHeight);
                CityUiRect rect = new CityUiRect(item.X, item.Y, item.Width, item.Height);
                DrawCityButton(ui, rect, menu.Items[i], menu.SelectedIndex == i, true, 0.78f);
            }

            ui.Text(L("ALIS CITY SIMULATION  •  ISOMETRIC PIXEL ART"), 480f, 514f,
                new Color(176, 198, 224, 235), 0.65f, UiTextAlign.Center);
            DrawNotifications(ui, 24f);
        }

        /// <summary>
        /// Draws the load game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLoadGame(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 170f);
            CityUiRect panel = CityUiLayout.LoadPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, CityTheme, true, true);
            ui.Text(L("LOAD CITY"), panel.CenterX, panel.Y + 14f, GoldText, 1.1f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 40f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            for (int i = 0; i <= CitySaveManager.MaxSlot; i++)
            {
                CityUiRect row = CityUiLayout.LoadSlotRow(i);
                CitySaveInfo info = _game.GetSaveInfo(i);
                bool selected = _game.LoadSlotIndex == i;
                bool hover = _mouseValid && row.Contains(_mouseX, _mouseY);
                UiWidgets.Panel(ui, row.X, row.Y, row.Width, row.Height, CityTheme, selected || hover, false);
                ui.Rect(row.X + 10f, row.Y + 10f, 4f, row.Height - 20f,
                    selected ? CityTheme.Accent : CityTheme.AccentSoft);
                ui.Text(L(info.Title), row.X + 22f, row.Y + 9f, selected ? GoldText : BlueText, 0.76f);
                string summary = FitWidth(L(info.Exists ? info.Summary : "EMPTY SLOT"), row.Width - 40f, 0.68f);
                ui.Text(summary, row.X + 22f, row.Y + 29f,
                    info.Exists ? new Color(218, 232, 248, 245) : new Color(132, 144, 160, 235), 0.68f);
            }

            DrawCityButton(ui, CityUiLayout.LoadBackButton, L("BACK"), false, true, 0.78f);
            ui.Text(L("UP/DOWN SELECT   ENTER LOAD   ESC BACK   CLICK A SLOT TO LOAD"), panel.CenterX,
                panel.Y + panel.Height - 18f, new Color(190, 206, 228, 240), 0.65f, UiTextAlign.Center);
            DrawNotifications(ui, 48f);
        }

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptions(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 160f);
            CityUiRect panel = CityUiLayout.OptionsPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, CityTheme, true, true);
            ui.Text(L("OPTIONS"), panel.CenterX, panel.Y + 14f, GoldText, 1.1f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 40f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME" };
            Color[] fills = { GoldText, OceanText, new Color(244, 162, 120, 255) };
            for (int row = 0; row < 3; row++)
            {
                CityUiRect rect = CityUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, CityTheme, selected || hover, false);
                float value = _game.Settings.GetVolume(row);
                string valueText = ((int) Math.Round(value * 100f)).ToString(CultureInfo.InvariantCulture) + "%";
                DrawLocalSlider(ui, rect.X + 12f, rect.Y + 5f, 360f, L(labels[row]), value, valueText, fills[row],
                    selected, 0.7f);
                DrawCityButton(ui, CityUiLayout.OptionMinusButton(row), "-", selected, true, 0.84f);
                DrawCityButton(ui, CityUiLayout.OptionPlusButton(row), "+", selected, true, 0.84f);
            }

            DrawCityButton(ui, CityUiLayout.OptionsBackButton, L("BACK"), _game.OptionsRowIndex == 3, true, 0.78f);
            ui.Text(L("UP/DOWN SELECT   LEFT/RIGHT ADJUST   ESC BACK"), panel.CenterX,
                panel.Y + panel.Height - 26f, new Color(190, 206, 228, 240), 0.65f, UiTextAlign.Center);
            DrawNotifications(ui, 54f);
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, CityUiLayout.HudBar.X, CityUiLayout.HudBar.Y, CityUiLayout.HudBar.Width,
                CityUiLayout.HudBar.Height, CityTheme, false, false);
            ui.Rect(0f, 44f, CityConfig.DesignWidth, 2f, Alpha(CityTheme.AccentSoft, 110));
            EconomyManager eco = _game.Economy;
            PopulationManager pop = _game.Population;
            int population = pop.Population;
            float happiness = _game.Happiness.AverageHappiness;
            Color budgetColor = eco.Money >= 0f ? CityTheme.Accent : CityTheme.Negative;
            DrawStatTile(ui, 8f, 5f, 136f, 36f, "BUDGET", Money(eco.Money),
                CityConfig.Clamp(eco.Money / 250000f, 0f, 1f), budgetColor);
            DrawStatTile(ui, 148f, 5f, 116f, 36f, "POPULATION",
                population.ToString(CultureInfo.InvariantCulture) + "/1000",
                CityConfig.Clamp(population / 1000f, 0f, 1f), CityTheme.Positive);
            float powerDemand = _game.Electricity.TotalDemand;
            float powerProd = _game.Electricity.TotalProduction;
            Color powerColor = powerDemand <= powerProd
                ? (powerProd > 0f || powerDemand > 0f ? CityTheme.Positive : DimText)
                : CityTheme.Negative;
            DrawStatTile(ui, 268f, 5f, 124f, 36f, "POWER",
                powerDemand.ToString("0", CultureInfo.InvariantCulture) + "/" +
                powerProd.ToString("0", CultureInfo.InvariantCulture) + " MW",
                powerProd > 0f ? CityConfig.Clamp(powerDemand / powerProd, 0f, 1f) : (powerDemand > 0f ? 1f : 0f),
                powerColor);
            float waterDemand = _game.Water.TotalDemand;
            float waterProd = _game.Water.TotalProduction;
            Color waterColor = waterDemand <= waterProd
                ? (waterProd > 0f || waterDemand > 0f ? CityTheme.Positive : DimText)
                : CityTheme.Negative;
            DrawStatTile(ui, 396f, 5f, 122f, 36f, "WATER",
                waterDemand.ToString("0", CultureInfo.InvariantCulture) + "/" +
                waterProd.ToString("0", CultureInfo.InvariantCulture) + "/h",
                waterProd > 0f ? CityConfig.Clamp(waterDemand / waterProd, 0f, 1f) : (waterDemand > 0f ? 1f : 0f),
                waterColor);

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

                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, active, hover,
                    i == 5 && _game.Time.Speed == GameSpeed.Paused ? CityPausedTheme : CityTheme, 0.66f, true);
            }

            float chipX = 8f;
            DrawChipLocalized(ui, ref chipX, 52f, _game.Time.FormattedTime, OceanText, 0.66f);
            DrawChipLocalized(ui, ref chipX, 52f, L(_game.Weather.Label).ToUpperInvariant(),
                new Color(124, 196, 240, 255), 0.66f);
            string happyText = L("HAPPY ") + happiness.ToString("0", CultureInfo.InvariantCulture) + "%";
            Color happyColor = happiness >= 60f ? CityTheme.Positive : happiness >= 35f ? CityTheme.Accent : CityTheme.Negative;
            DrawChipLocalized(ui, ref chipX, 52f, happyText, happyColor, 0.66f);
            string demandText = "R/C/I " + pop.ResidentialDemand.ToString("0.00", CultureInfo.InvariantCulture) + "/" +
                                pop.CommercialDemand.ToString("0.00", CultureInfo.InvariantCulture) + "/" +
                                pop.IndustrialDemand.ToString("0.00", CultureInfo.InvariantCulture);
            DrawChipLocalized(ui, ref chipX, 52f, demandText, CityTheme.Accent, 0.66f);
        }

        /// <summary>
        /// Draws the stat tile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="ratio">The ratio</param>
        /// <param name="fill">The fill</param>
        private void DrawStatTile(UiBatch ui, float x, float y, float width, float height, string label,
            string value, float ratio, Color fill)
        {
            ui.Rect(x, y, width, height, new Color(16, 28, 42, 255));
            ui.Rect(x, y, width, 1f, new Color(96, 134, 160, 190));
            ui.Rect(x, y + height - 1f, width, 1f, new Color(6, 12, 20, 220));
            ui.Rect(x, y + 2f, 3f, height - 4f, fill);
            ui.Text(L(label), x + 9f, y + 4f, DimText, 0.66f);
            ui.Text(value, x + width - 6f, y + 4f, fill, 0.68f, UiTextAlign.Right);
            UiWidgets.ProgressBar(ui, x + 9f, y + height - 12f, width - 15f, 7f, ratio, fill, CityTheme);
        }

        /// <summary>
        /// Draws the chip localized using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="accent">The accent</param>
        /// <param name="scale">The scale</param>
        private void DrawChipLocalized(UiBatch ui, ref float x, float y, string label, Color accent,
            float scale = 0.66f)
        {
            float width = Math.Max(52f, label.Length * BitmapFont.Advance * scale + 18f);
            UiWidgets.Chip(ui, x, y, width, 20f, label, CityTheme, accent, scale);
            x += width + 6f;
        }

        /// <summary>
        /// Draws the local slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="valueText">The value text</param>
        /// <param name="fill">The fill</param>
        /// <param name="focused">The focused</param>
        /// <param name="scale">The scale</param>
        private void DrawLocalSlider(UiBatch ui, float x, float y, float width, string label, float value,
            string valueText, Color fill, bool focused, float scale)
        {
            float normalized = CityConfig.Clamp(value, 0f, 1f);
            ui.Text(label, x, y, focused ? CityTheme.SelectedText : CityTheme.Text, scale);
            ui.Text(valueText, x + width, y, fill, scale, UiTextAlign.Right);
            float trackY = y + BitmapFont.LineHeight * scale + 8f;
            const float trackHeight = 10f;
            ui.Rect(x, trackY, width, trackHeight, CityTheme.Track);
            ui.Rect(x + 1f, trackY + 1f, width - 2f, 2f, new Color(255, 255, 255, 18));
            float fillWidth = Math.Max(trackHeight, width * normalized);
            ui.Rect(x, trackY, fillWidth, trackHeight, fill);
            ui.Rect(x + 1f, trackY + 1f, Math.Max(0f, fillWidth - 2f), 2f, new Color(255, 255, 255, 56));
            for (int i = 1; i < 4; i++)
            {
                float tickX = x + width * i / 4f;
                ui.Rect(tickX, trackY - 2f, 1f, trackHeight + 4f, Alpha(CityTheme.Border, 170));
            }

            float knobX = x + (width - 14f) * normalized;
            ui.Rect(knobX + 1f, trackY - 4f, 14f, 18f, new Color(0, 0, 0, 110));
            ui.Rect(knobX, trackY - 5f, 14f, 18f, focused ? CityTheme.BorderBright : CityTheme.Border);
            ui.Rect(knobX + 2f, trackY - 2f, 10f, 12f, CityTheme.PanelRaised);
            ui.Rect(knobX + 4f, trackY + 1f, 6f, 5f, fill);
            ui.Outline(x, trackY, width, trackHeight, 1.5f, focused ? CityTheme.BorderBright : Alpha(CityTheme.Border, 210));
        }

        /// <summary>
        /// Draws the build bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBuildBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, CityUiLayout.BuildBar.X, CityUiLayout.BuildBar.Y, CityUiLayout.BuildBar.Width,
                CityUiLayout.BuildBar.Height, CityTheme, false, false);
            ui.Rect(0f, 404f, CityConfig.DesignWidth, 2f, Alpha(CityTheme.AccentSoft, 110));
            List<BuildMenuItem> items = _game.GetBuildMenuItems();
            for (int i = 0; i < items.Count && i < CityUiLayout.VisibleBuildItems; i++)
            {
                BuildMenuItem item = items[i];
                CityUiRect rect = CityUiLayout.BuildItemButton(i);
                bool selected = _game.SelectedBuildItemId == item.Id;
                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, CityTheme, selected || hover, false);
                Image icon = GetImage(item.IconResource);
                if (icon != null)
                {
                    ui.Image(icon, rect.X + 4f, rect.Y + 17f, 11f, 11f);
                }

                string label = FitWidth(L(ShortItemName(item)), 50f, 0.68f);
                ui.Text(label, rect.X + 17f, rect.Y + 9f, selected ? CityTheme.SelectedText : CityTheme.Text, 0.68f);
                if (item.Cost > 0)
                {
                    ui.Text("$" + item.Cost.ToString(CultureInfo.InvariantCulture), rect.X + 17f, rect.Y + 23f,
                        _game.Economy.Money >= item.Cost ? GoldText : BadRed, 0.68f);
                }
                else
                {
                    ui.Text(L(item.Kind == BuildToolKind.Zone ? "ZONE" : "-"), rect.X + 17f, rect.Y + 23f,
                        OceanText, 0.68f);
                }
            }

            for (int i = 0; i < CityUiLayout.CategoryCount; i++)
            {
                CityUiRect tab = CityUiLayout.CategoryTab(i);
                bool selected = (int) _game.SelectedCategory == i;
                DrawCityButton(ui, tab, CityUiLayout.CategoryLabel(i), selected, true, 0.7f);
            }

            ui.Text(L("BRUSH"), 604f, 515f, DimText, 0.7f);
            DrawCityButton(ui, CityUiLayout.BrushMinusButton, "-", false, true, 0.84f);
            ui.Text(_game.ZoneBrushSize.ToString(CultureInfo.InvariantCulture), 686f, 514f, GoldText, 0.8f,
                UiTextAlign.Center);
            DrawCityButton(ui, CityUiLayout.BrushPlusButton, "+", false, true, 0.84f);

            string selectedInfo = L("SELECT A CATEGORY AND TOOL");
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
                selectedInfo = L(selectedItem.DisplayName) +
                               (selectedItem.Cost > 0 ? "  $" + selectedItem.Cost.ToString(CultureInfo.InvariantCulture) : string.Empty);
            }
            else if (_game.SelectedBuilding != null)
            {
                selectedInfo = L("SELECTED: ") + L(_game.SelectedBuilding.Definition.Name);
            }

            UiWidgets.Chip(ui, 736f, 507f, 220f, 26f, FitWidth(selectedInfo, 200f, 0.68f), CityTheme,
                CityTheme.AccentSoft, 0.68f);
        }

        /// <summary>
        /// Shorts the item name using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <returns>The string</returns>
        private static string ShortItemName(BuildMenuItem item)
        {
            switch (item.Id)
            {
                case "DirtRoad": return "DIRT RD";
                case "SmallRoad": return "SMALL RD";
                case "MainRoad": return "MAIN RD";
                case "Highway": return "HIGHWAY";
                case "DEMOLISH": return "DEMOLISH";
                case "ZONE_Residential": return "ZONE RES";
                case "ZONE_Commercial": return "ZONE COM";
                case "ZONE_Industrial": return "ZONE IND";
                case "SMALL_HOUSE": return "SM HOUSE";
                case "FAMILY_HOUSE": return "FAM HSE";
                case "APARTMENT": return "APT";
                case "LARGE_APARTMENT": return "LG APT";
                case "SKYSCRAPER": return "TOWER";
                case "SHOP": return "SHOP";
                case "SUPERMARKET": return "SUPERMKT";
                case "RESTAURANT": return "DINER";
                case "SHOPPING_CENTER": return "MALL";
                case "OFFICE_BUILDING": return "OFFICE";
                case "COMMERCIAL_TOWER": return "COM TWR";
                case "SMALL_FACTORY": return "SM FACT";
                case "FACTORY": return "FACTORY";
                case "WAREHOUSE": return "DEPOT";
                case "POWER_PLANT": return "COAL PWR";
                case "RECYCLING_PLANT": return "RECYCLE";
                case "POLICE_STATION": return "POLICE";
                case "FIRE_STATION": return "FIRE";
                case "HOSPITAL": return "HOSPITAL";
                case "CLINIC": return "CLINIC";
                case "MEDICAL_CENTER": return "MED CTR";
                case "SCHOOL": return "SCHOOL";
                case "HIGH_SCHOOL": return "HIGH SCH";
                case "UNIVERSITY": return "UNIV";
                case "PARK": return "PARK";
                case "PLAYGROUND": return "PLAYGRND";
                case "LARGE_PARK": return "LG PARK";
                case "PLAZA": return "PLAZA";
                case "BOTANICAL_GARDEN": return "BOTANIC";
                case "SPORTS_CENTER": return "SPORTS";
                case "BUS_STATION": return "BUS STA";
                case "TRAIN_STATION": return "TRAIN";
                case "WATER_TOWER": return "H2O TWR";
                case "WATER_PUMP": return "H2O PUMP";
                case "WATER_TREATMENT_PLANT": return "H2O TRT";
                case "WATER_PIPE": return "H2O PIPE";
                case "POWER_SUBSTATION": return "SUBSTN";
                case "SOLAR_PLANT": return "SOLAR";
                case "WIND_TURBINE": return "WIND";
                case "TREE": return "TREE";
                case "BENCH": return "BENCH";
                case "LAMP": return "LAMP";
                case "FOUNTAIN": return "FOUNTAIN";
                case "GARDEN": return "GARDEN";
                case "PATH": return "PATH";
                default: return item.DisplayName.ToUpperInvariant();
            }
        }

        /// <summary>
        /// Draws the building panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBuildingPanel(UiBatch ui)
        {
            Building b = _game.SelectedBuilding;
            if (b == null)
            {
                return;
            }

            CityUiRect panel = CityUiLayout.BuildingPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, CityTheme, true, true);
            float x = panel.X + 8f;
            float y = panel.Y + 8f;
            ui.Text(FitWidth(L(b.Definition.Name).ToUpperInvariant(), panel.Width - 16f, 0.82f), x, y, GoldText, 0.82f);
            y += 17f;
            string sub = L(b.Definition.Category.ToString()).ToUpperInvariant() + "  LV." + b.Level + "  " +
                         L(b.StateLabel);
            ui.Text(FitWidth(sub, panel.Width - 16f, 0.68f), x, y, DimText, 0.68f);
            y += 17f;
            ui.Rect(panel.X + 8f, y - 3f, panel.Width - 16f, 1f, Alpha(CityTheme.Border, 140));
            y += 6f;

            void Info(string text, Color color)
            {
                ui.Text(FitWidth(text, panel.Width - 16f, 0.68f), x, y, color, 0.68f);
                y += 16f;
            }

            Info(L("COST ") + Money(b.Definition.Cost) + L("  MAINT ") + Money(b.Definition.Maintenance) + "/h",
                new Color(216, 226, 242, 245));
            bool servicesOk = b.PowerState == PowerState.Powered &&
                              (b.WaterState == WaterState.Connected || !b.Definition.RequiresWater);
            Info(L("POWER: ") + b.PowerState + L("  WATER: ") + b.WaterState,
                servicesOk ? GoodGreen : BadRed);
            Info(L("ROAD: ") + L(b.HasRoadAccess ? "YES" : "NO") + L("  EFF ") +
                 (b.Efficiency * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                b.HasRoadAccess ? GoodGreen : BadRed);
            if (b.Definition.ResidentCapacity > 0)
            {
                Info(L("RESIDENTS ") + b.Occupants + "/" +
                     b.ResidentCapacity.ToString("0", CultureInfo.InvariantCulture), DimText);
            }

            if (b.Definition.JobCapacity > 0)
            {
                Info(L("WORKERS ") + b.Workers + "/" +
                     b.JobCapacity.ToString("0", CultureInfo.InvariantCulture) + L("  JOBS"), DimText);
            }

            if (b.Definition.StudentCapacity > 0)
            {
                Info(L("STUDENTS ") + b.Students + "/" +
                     b.StudentCapacity.ToString("0", CultureInfo.InvariantCulture), DimText);
            }

            if (b.Definition.PatientCapacity > 0)
            {
                Info(L("PATIENTS ") + b.Patients + "/" +
                     b.PatientCapacity.ToString("0", CultureInfo.InvariantCulture), DimText);
            }

            if (b.Definition.PowerOutput > 0 || b.Definition.PowerConsumption > 0 ||
                b.Definition.WaterOutput > 0 || b.Definition.WaterConsumption > 0)
            {
                Info(L("PROD ") + b.PowerOutput.ToString("0", CultureInfo.InvariantCulture) + L(" MW/") +
                     b.WaterOutput.ToString("0", CultureInfo.InvariantCulture) + L(" W  CONS ") +
                     b.PowerConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                     b.WaterConsumption.ToString("0", CultureInfo.InvariantCulture),
                    new Color(190, 216, 242, 245));
            }

            if (b.Definition.InfluenceRadius > 0)
            {
                Info(L("COVERAGE R") + b.Definition.InfluenceRadius + L("  SERVICE ") +
                     (b.ServiceCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", DimText);
            }

            if (b.IsUpgrading)
            {
                Info(L("UPGRADING ") + b.UpgradeHoursRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "h",
                    BlueText);
            }
            else if (b.Level < 3)
            {
                Info(L("NEXT LV.") + (b.Level + 1) + "  " + Money(b.UpgradeCost) + "  " +
                     b.UpgradeHours.ToString("0.0", CultureInfo.InvariantCulture) + "h",
                    new Color(214, 226, 242, 240));
            }
            else
            {
                Info(L("MAXIMUM LEVEL"), GoodGreen);
            }

            ui.Rect(panel.X + 8f, 284f, panel.Width - 16f, 1f, Alpha(CityTheme.Border, 140));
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
                DrawCityButton(ui, rect, actions[i], false, true, 0.66f,
                    i == 3 ? CityDangerTheme : CityTheme);
            }
        }

        /// <summary>
        /// Draws the active panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawActivePanel(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, CityConfig.DesignWidth, CityConfig.DesignHeight, 205, new Color(4, 10, 18, 255));
            CityUiRect panel = CityUiLayout.ModalPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, CityTheme, true, true);
            DrawCityButton(ui, CityUiLayout.ModalCloseButton, "X", false, true, 0.82f);
            switch (_game.ActivePanel)
            {
                case CityPanel.Economy: DrawEconomyPanel(ui, panel); break;
                case CityPanel.Population: DrawPopulationPanel(ui, panel); break;
                case CityPanel.Statistics: DrawStatisticsPanel(ui, panel); break;
                case CityPanel.Objectives: DrawObjectivesPanel(ui, panel); break;
                case CityPanel.InformationLayers: DrawInfoLayersPanel(ui, panel); break;
            }
        }

        /// <summary>
        /// Draws the economy panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="panel">The panel</param>
        private void DrawEconomyPanel(UiBatch ui, CityUiRect panel)
        {
            EconomyManager eco = _game.Economy;
            ui.Text(L("ECONOMY & TAXES"), panel.CenterX, panel.Y + 10f, GoldText, 1.05f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 36f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            UiWidgets.Panel(ui, panel.X + 24f, panel.Y + 44f, panel.Width - 48f, 54f, CityTheme, false, false);
            float x = panel.X + 38f;
            float y = panel.Y + 52f;
            ui.Text(L("TREASURY ") + Money(eco.Money) + L("   DEBT ") + Money(eco.Debt), x, y, GoldText, 0.78f);
            y += 20f;
            ui.Text(L("INCOME ") + Money(eco.LastIncome) + L("/h   EXPENSES ") + Money(eco.LastExpenses) +
                    L("/h   BALANCE ") + Money(eco.LastBalance) + "/h", x, y,
                eco.LastBalance >= 0f ? GoodGreen : BadRed, 0.68f);

            for (int row = 0; row < 3; row++)
            {
                CityUiRect rect = CityUiLayout.TaxRow(row);
                bool selected = false;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, new Color(16, 28, 42, 255),
                    new Color(80, 110, 136, 210), 1f);
                ui.Text(L(_game.Economy.Tax.GetLabel(row)), rect.X + 14f, rect.Y + 17f, DimText, 0.78f);
                float rate = _game.Economy.Tax.GetTax(row);
                float normalized = CityConfig.Clamp(rate / CityConfig.MaxTaxRate, 0f, 1f);
                float barX = rect.X + 230f;
                UiWidgets.ProgressBar(ui, barX, rect.Y + 19f, 270f, 10f, normalized,
                    row == 0 ? GoodGreen : row == 1 ? BlueText : GoldText, CityTheme, 3);
                ui.Text((rate * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                    rect.Right - 94f, rect.Y + 16f, GoldText, 0.82f, UiTextAlign.Right);
                DrawCityButton(ui, CityUiLayout.TaxMinusButton(row), "-", selected, true, 0.84f);
                DrawCityButton(ui, CityUiLayout.TaxPlusButton(row), "+", selected, true, 0.84f);
            }

            float by = panel.Y + 280f;
            ui.Text(L("REV  RES ") + Money(eco.LastResidentialTaxRevenue) + L("  COM ") +
                    Money(eco.LastCommercialTaxRevenue) + L("  IND ") + Money(eco.LastIndustrialTaxRevenue) +
                    L("  OTHER ") + Money(eco.LastOtherIncome),
                x, by, new Color(190, 218, 244, 245), 0.68f);
            ui.Text(L("EXP  MAINT ") + Money(eco.LastMaintenanceCosts) + L("  SERVICE ") +
                    Money(eco.LastServiceCosts) + L("  SALARY ") + Money(eco.LastSalaryCosts) + L("  INFRA ") +
                    Money(eco.LastInfrastructureCosts),
                x, by + 20f, new Color(220, 206, 190, 245), 0.68f);
            ui.Text(L("REPAIR ") + Money(eco.LastRepairCosts) + L("  TRANSPORT ") + Money(eco.LastTransportCosts) +
                    L("  PERIODS ") + eco.BudgetPeriods + L("   (AUTO BUDGET EVERY GAME HOUR)"),
                x, by + 40f, new Color(188, 202, 224, 240), 0.66f);
        }

        /// <summary>
        /// Draws the population panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="panel">The panel</param>
        private void DrawPopulationPanel(UiBatch ui, CityUiRect panel)
        {
            PopulationManager p = _game.Population;
            ui.Text(L("POPULATION & DEMAND"), panel.CenterX, panel.Y + 10f, GoldText, 1.05f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 36f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            float x = panel.X + 24f;
            float y = panel.Y + 44f;
            ui.Text(L("CITIZENS ") + p.Population + L("   HOUSING ") + p.HousingOccupied + "/" +
                    p.HousingCapacity.ToString("0", CultureInfo.InvariantCulture) + L("   GROWTH ") +
                    p.LastGrowth.ToString("+0;-0;0", CultureInfo.InvariantCulture), x, y, GoldText, 0.82f);
            y += 22f;
            ui.Text(L("WORKFORCE ") + p.Workforce + L("   EMPLOYED ") + p.EmployedCount + L("   UNEMPLOYMENT ") +
                    (p.UnemploymentRate * 100f).ToString("0.0", CultureInfo.InvariantCulture) + "%",
                x, y, DimText, 0.68f);
            y += 18f;
            ui.Text(L("AVG INCOME ") + Money(p.AverageIncome) + L("/h   HEALTH ") +
                    p.AverageHealth.ToString("0", CultureInfo.InvariantCulture) + L("%   EDUCATION ") +
                    (p.AverageEducation * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                x, y, DimText, 0.68f);
            y += 18f;
            ui.Text(L("HAPPINESS ") + p.AverageHappiness.ToString("0", CultureInfo.InvariantCulture) +
                    L("%   SATISFACTION ") + p.AverageSatisfaction.ToString("0", CultureInfo.InvariantCulture) +
                    L("%   BIRTHS ") + p.Births + L("   IN/OUT ") + p.TotalMovedIn + "/" + p.TotalMovedOut,
                x, y, DimText, 0.68f);

            float barX = panel.X + 24f;
            float barW = panel.Width - 48f;
            float by = panel.Y + 168f;
            DrawDemandBar(ui, x, by, barX, barW, "RESIDENTIAL DEMAND", p.ResidentialDemand,
                new Color(92, 224, 140, 255));
            DrawDemandBar(ui, x, by + 38f, barX, barW, "COMMERCIAL DEMAND", p.CommercialDemand,
                new Color(92, 176, 246, 255));
            DrawDemandBar(ui, x, by + 76f, barX, barW, "INDUSTRIAL DEMAND", p.IndustrialDemand,
                new Color(246, 198, 82, 255));

            float infoY = panel.Y + 286f;
            ui.Text(L("JOBS ") + p.JobsFilled + "/" + p.JobCapacity + L("   (COM ") +
                    _game.Employment.CommercialJobs + L("  IND ") + _game.Employment.IndustrialJobs + L("  SVC ") +
                    _game.Employment.ServiceJobs + ")", x, infoY, new Color(192, 212, 238, 245), 0.68f);
            ui.Text(L("SCHOOL AGE ") + p.SchoolAgePopulation + L("   UNIVERSITY AGE ") +
                    p.UniversityAgePopulation + L("   VISUAL AGENTS ") + _game.Population.ActiveVisualAgents,
                x, infoY + 20f, new Color(172, 196, 224, 240), 0.68f);
            float occupancy = p.HousingCapacity > 0f ? CityConfig.Clamp(p.HousingOccupied / p.HousingCapacity, 0f, 1f) : 0f;
            ui.Text(L("HOUSING") + "  " + p.HousingOccupied + "/" +
                    p.HousingCapacity.ToString("0", CultureInfo.InvariantCulture), x, infoY + 44f, DimText, 0.68f);
            UiWidgets.ProgressBar(ui, barX, infoY + 60f, barW, 10f, occupancy, OceanText, CityTheme, 4);
        }

        /// <summary>
        /// Draws the demand bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="labelX">The label</param>
        /// <param name="y">The </param>
        /// <param name="barX">The bar</param>
        /// <param name="barW">The bar</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="color">The color</param>
        private void DrawDemandBar(UiBatch ui, float labelX, float y, float barX, float barW, string label,
            float value, Color color)
        {
            ui.Text(L(label), labelX, y, DimText, 0.72f);
            ui.Text((value * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                labelX + barW, y, color, 0.74f, UiTextAlign.Right);
            UiWidgets.ProgressBar(ui, barX, y + 15f, barW, 11f, CityConfig.Clamp(value, 0f, 1f), color, CityTheme, 4);
        }

        /// <summary>
        /// Draws the statistics panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="panel">The panel</param>
        private void DrawStatisticsPanel(UiBatch ui, CityUiRect panel)
        {
            StatisticsManager stats = _game.Statistics;
            CityStatisticsSnapshot latest = stats.Latest;
            ui.Text(L("CITY STATISTICS"), panel.CenterX, panel.Y + 10f, GoldText, 1.05f, UiTextAlign.Center);
            float x = panel.X + 20f;
            float y = panel.Y + 42f;
            if (latest == null)
            {
                ui.Text(L("NO SNAPSHOTS YET - ADVANCE TIME TO RECORD STATISTICS"), panel.CenterX, y + 20f,
                    DimText, 0.75f, UiTextAlign.Center);
                return;
            }

            ui.Text(L("POP ") + latest.Population + L("  GROWTH ") +
                    latest.GrowthRate.ToString("+0.0%;-0.0%;0.0%", CultureInfo.InvariantCulture) +
                    L("  UNEMP ") + (latest.Unemployment * 100f).ToString("0.0", CultureInfo.InvariantCulture) +
                    L("%  HAPPY ") + latest.Happiness.ToString("0", CultureInfo.InvariantCulture) + "%",
                x, y, GoldText, 0.74f);
            y += 20f;
            ui.Text(L("INC ") + Money(latest.Income) + L("/h  EXP ") + Money(latest.Expenses) + L("/h  BAL ") +
                    Money(latest.Balance) + L("/h  MONEY ") + Money(latest.Money), x, y,
                new Color(192, 218, 244, 245), 0.68f);
            y += 18f;
            ui.Text(L("POWER ") + latest.PowerConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                    latest.PowerProduction.ToString("0", CultureInfo.InvariantCulture) + L(" MW  WATER ") +
                    latest.WaterConsumption.ToString("0", CultureInfo.InvariantCulture) + "/" +
                    latest.WaterProduction.ToString("0", CultureInfo.InvariantCulture) + L("  TRAFFIC ") +
                    (latest.Traffic * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", x, y,
                new Color(182, 208, 228, 245), 0.68f);
            y += 18f;
            ui.Text(L("CRIME ") + (latest.Crime * 100f).ToString("0", CultureInfo.InvariantCulture) +
                    L("%  POLLUTION ") + latest.Pollution.ToString("0", CultureInfo.InvariantCulture) +
                    L("  HEALTH COV ") + (latest.HealthCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) +
                    L("%  EDUCATION COV ") + (latest.EducationCoverage * 100f).ToString("0", CultureInfo.InvariantCulture) +
                    L("%  SNAPSHOTS ") + stats.SnapshotCount, x, y,
                new Color(188, 206, 232, 240), 0.66f);

            float graphY = panel.Y + 132f;
            float graphW = (panel.Width - 44f) * 0.5f;
            DrawHistoryGraph(ui, panel.X + 18f, graphY, graphW, 132f, "POPULATION", s => s.Population, 1f, GoodGreen);
            DrawHistoryGraph(ui, panel.X + 26f + graphW, graphY, graphW, 132f, "HAPPINESS", s => s.Happiness, 100f, GoldText);
            DrawHistoryGraph(ui, panel.X + 18f, graphY + 140f, graphW, 76f, "BALANCE", s => s.Balance, 200f, BlueText);
            DrawHistoryGraph(ui, panel.X + 26f + graphW, graphY + 140f, graphW, 76f, "TRAFFIC", s => s.Traffic * 100f, 100f,
                new Color(244, 146, 96, 240));
        }

        /// <summary>
        /// Draws the history graph using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="selector">The selector</param>
        /// <param name="maxValue">The max value</param>
        /// <param name="color">The color</param>
        private void DrawHistoryGraph(UiBatch ui, float x, float y, float width, float height, string label,
            Func<CityStatisticsSnapshot, float> selector, float maxValue, Color color)
        {
            UiWidgets.Panel(ui, x, y, width, height, CityTheme, false, false);
            ui.Text(L(label), x + 8f, y + 6f, color, 0.68f);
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
            float plotX = x + 8f;
            float plotY = y + 22f;
            float plotW = width - 16f;
            float plotH = height - 30f;
            ui.Rect(plotX, plotY + plotH, plotW, 1f, Alpha(CityTheme.Border, 160));
            Vector2F previous = Vec.Zero;
            for (int i = 0; i < history.Count; i++)
            {
                float value = selector(history[i]);
                float t = history.Count == 1 ? 0f : i / (float) (history.Count - 1);
                float px = plotX + t * plotW;
                float py = plotY + plotH - CityConfig.Clamp((value - min) / (max - min), 0f, 1f) * plotH;
                if (i > 0)
                {
                    ui.Line(previous.X, previous.Y, px, py, 1.6f, color);
                }

                previous = new Vector2F(px, py);
            }
        }

        /// <summary>
        /// Draws the objectives panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="panel">The panel</param>
        private void DrawObjectivesPanel(UiBatch ui, CityUiRect panel)
        {
            ui.Text(L("CITY OBJECTIVES"), panel.CenterX, panel.Y + 10f, GoldText, 1.05f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 36f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            float y = panel.Y + 40f;
            IReadOnlyList<CityGoal> goals = _game.Goals.Goals;
            for (int i = 0; i < goals.Count; i++)
            {
                CityGoal g = goals[i];
                bool current = _game.Goals.CurrentGoal == g;
                Color color = g.Completed ? GoodGreen : current ? GoldText : DimText;
                if (current)
                {
                    UiWidgets.Panel(ui, panel.X + 16f, y - 2f, panel.Width - 32f, 36f, CityTheme, true, false);
                }

                float rowX = panel.X + 26f;
                ui.Rect(rowX, y + 8f, 14f, 14f, g.Completed ? CityTheme.Positive :
                    new Color(18, 28, 42, 255));
                ui.Outline(rowX, y + 8f, 14f, 14f, 1.5f, g.Completed ? CityTheme.Positive : CityTheme.Border);
                if (g.Completed)
                {
                    ui.Rect(rowX + 3f, y + 11f, 8f, 2f, new Color(10, 22, 26, 255));
                    ui.Rect(rowX + 8f, y + 9f, 3f, 6f, new Color(10, 22, 26, 255));
                }

                ui.Text(FitWidth(L(g.Description), panel.Width - 300f, 0.72f), rowX + 24f, y + 4f, color, 0.72f);
                string detail = g.Completed ? L("COMPLETED  +$") + g.RewardMoney :
                    L("REWARD $") + g.RewardMoney +
                    (g.TargetValue > 0
                        ? L("   PROGRESS ") + g.Progress.ToString("0", CultureInfo.InvariantCulture) + "/" +
                          g.TargetValue.ToString("0", CultureInfo.InvariantCulture)
                        : string.Empty);
                ui.Text(FitWidth(detail, panel.Width - 80f, 0.66f), panel.Right - 28f, y + 20f,
                    g.Completed ? GoodGreen : new Color(178, 198, 224, 240), 0.66f, UiTextAlign.Right);
                y += 38f;
            }

            ui.Text(L("GOALS GUIDE GROWTH AND GRANT CASH REWARDS WHEN COMPLETED"), panel.CenterX,
                panel.Bottom - 24f, new Color(170, 190, 216, 235), 0.66f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the info layers panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="panel">The panel</param>
        private void DrawInfoLayersPanel(UiBatch ui, CityUiRect panel)
        {
            ui.Text(L("INFORMATION MAP LAYERS"), panel.CenterX, panel.Y + 10f, GoldText, 1.05f, UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 36f, panel.Width - 48f, 1f, Alpha(CityTheme.Accent, 110));
            string[] labels =
            {
                "NORMAL", "ELECTRICITY", "WATER", "TRAFFIC", "POLLUTION", "HAPPINESS", "SECURITY", "HEALTH",
                "EDUCATION"
            };
            Color[] colors =
            {
                new Color(200, 210, 224, 255), new Color(255, 224, 104, 255), new Color(88, 196, 255, 255),
                new Color(246, 150, 72, 255), new Color(232, 120, 72, 255), new Color(120, 232, 146, 255),
                new Color(110, 144, 246, 255), new Color(246, 112, 164, 255), new Color(246, 194, 88, 255)
            };
            for (int i = 0; i < labels.Length; i++)
            {
                CityUiRect rect = CityUiLayout.InfoLayerButton(i);
                bool selected = (int) _game.CurrentInfoLayer == i;
                DrawCityButton(ui, rect, labels[i], selected, true, 0.76f);
                ui.Rect(rect.X + 12f, rect.CenterY - 7f, 14f, 14f, colors[i]);
                ui.Outline(rect.X + 12f, rect.CenterY - 7f, 14f, 14f, 1.5f,
                    new Color(255, 255, 255, 130));
            }

            ui.Text(L("TAB ALSO CYCLES LAYERS   CLOSE WITH X OR ESC"), panel.CenterX, panel.Bottom - 24f,
                new Color(170, 190, 216, 235), 0.66f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the pause menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseMenu(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, CityConfig.DesignWidth, CityConfig.DesignHeight, 195, new Color(4, 10, 18, 255));
            float cx = CityUiLayout.PauseMenuCenterX;
            float top = CityUiLayout.PauseMenuTopY;
            UiMenu menu = _game.PauseMenu;
            float panelHeight = CityUiLayout.PauseMenuTitleHeight + menu.Count * CityUiLayout.PauseMenuItemHeight +
                                (menu.Count - 1) * CityUiLayout.PauseMenuSpacing + 20f;
            UiWidgets.Panel(ui, cx - CityUiLayout.PauseMenuWidth * 0.5f, top, CityUiLayout.PauseMenuWidth,
                panelHeight, CityTheme, true, true);
            ui.Text(L("PAUSED"), cx, top + 12f, GoldText, 1.05f, UiTextAlign.Center);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, cx, top, CityUiLayout.PauseMenuWidth,
                    CityUiLayout.PauseMenuItemHeight, CityUiLayout.PauseMenuSpacing, CityUiLayout.PauseMenuTitleHeight);
                DrawCityButton(ui, new CityUiRect(item.X, item.Y, item.Width, item.Height), menu.Items[i],
                    menu.SelectedIndex == i, true, 0.78f);
            }

            float chipX = 312f;
            DrawChipLocalized(ui, ref chipX, 410f, L("POPULATION") + " " + _game.Population.Population,
                CityTheme.Positive, 0.68f);
            DrawChipLocalized(ui, ref chipX, 410f, L("BUDGET") + " " + Money(_game.Economy.Money),
                CityTheme.Accent, 0.68f);
            DrawChipLocalized(ui, ref chipX, 410f, _game.Time.FormattedTime, OceanText, 0.68f);
            ui.Text(L("ESC RESUME   ENTER SELECT   F3 DEBUG   F11 FULLSCREEN"), cx, 470f,
                new Color(180, 198, 222, 235), 0.68f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the notifications using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="startY">The start</param>
        private void DrawNotifications(UiBatch ui, float startY)
        {
            IReadOnlyList<CityNotification> notifications = _game.Notifications;
            float y = startY;
            for (int i = 0; i < notifications.Count; i++)
            {
                CityNotification n = notifications[i];
                Color accent = n.Type == NotificationType.Positive ? GoodGreen :
                    n.Type == NotificationType.Warning ? new Color(255, 212, 108, 255) :
                    n.Type == NotificationType.Danger ? BadRed : BlueText;
                float fade = CityConfig.Clamp(n.RemainingSeconds / 0.35f, 0f, 1f);
                int alpha = (int) (255f * fade);
                string text = FitWidth(L(n.Text), 380f, 0.68f);
                float w = CityConfig.Clamp(34f + text.Length * BitmapFont.Advance * 0.68f, 140f, 400f);
                UiWidgets.Panel(ui, 480f - w * 0.5f, y, w, 24f,
                    new UiWidgetTheme
                    {
                        PanelFill = new Color(10, 18, 28, 255),
                        PanelRaised = new Color(20, 34, 48, 255),
                        Border = Alpha(accent, alpha),
                        BorderBright = Alpha(accent, alpha),
                        Accent = Alpha(accent, alpha),
                        AccentSoft = Alpha(accent, alpha),
                        Shape = UiWidgetShape.Sharp
                    }, true, false);
                ui.Rect(480f - w * 0.5f + 4f, y + 4f, 4f, 16f, Alpha(accent, alpha));
                ui.Text(text, 480f, y + 7f, Alpha(accent, alpha), 0.68f, UiTextAlign.Center);
                y += 28f;
            }
        }

        /// <summary>
        /// Draws the debug overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDebugOverlay(UiBatch ui)
        {
            List<string> lines = _game.Debug.BuildStatsLines(_game, _smoothedFps, _lastDelta);
            CityUiRect debugPanel = CityUiLayout.DebugPanel;
            UiWidgets.Panel(ui, debugPanel.X, debugPanel.Y, debugPanel.Width, debugPanel.Height, CityTheme, false, true);
            ui.Text(L("F3 DEBUG  (CLICK LAYERS)"), debugPanel.X + 10f, debugPanel.Y + 8f,
                new Color(156, 236, 255, 255), 0.72f);
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(FitWidth(L(lines[i]), debugPanel.Width - 20f, 0.65f), debugPanel.X + 10f,
                    debugPanel.Y + 26f + i * 14f, new Color(190, 224, 238, 245), 0.65f);
            }

            ui.Rect(debugPanel.X + 8f, debugPanel.Y + 128f, debugPanel.Width - 16f, 1f, Alpha(CityTheme.AccentSoft, 110));
            for (int i = 0; i < CityDebug.AllFlags.Length; i++)
            {
                CityUiRect row = CityUiLayout.DebugFlagRow(i);
                bool on = _game.Debug.IsEnabled(CityDebug.AllFlags[i]);
                bool hover = _mouseValid && row.Contains(_mouseX, _mouseY);
                UiWidgets.Toggle(ui, row.X, row.Y, row.Width, row.Height,
                    CityDebug.AllFlags[i].ToString().ToUpperInvariant(), on, hover, CityTheme, 0.65f);
            }
        }
    }
}
