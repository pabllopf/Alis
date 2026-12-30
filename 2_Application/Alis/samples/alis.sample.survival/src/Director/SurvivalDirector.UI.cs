// --------------------------------------------------------------------------
//  File:SurvivalDirector.UI.cs
//  Alis: WILDERNESS - The Last Survivor - menus, HUD, hotbar, minimap and panels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival director class
    /// </summary>
    public sealed partial class SurvivalDirector
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoldText = new Color(246, 204, 112, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color DimText = new Color(190, 184, 154, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoodGreen = new Color(150, 226, 142, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BadRed = new Color(244, 112, 104, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BlueText = new Color(144, 200, 238, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextColor = new Color(244, 238, 214, 255);

        /// <summary>
        /// The beveled
        /// </summary>
        private static readonly UiWidgetTheme Theme = new UiWidgetTheme
        {
            PanelFill = new Color(18, 20, 14, 255),
            PanelRaised = new Color(32, 36, 24, 255),
            Border = new Color(122, 104, 66, 255),
            BorderBright = new Color(248, 206, 118, 255),
            Accent = new Color(246, 204, 112, 255),
            AccentSoft = new Color(150, 190, 120, 255),
            ButtonFill = new Color(34, 38, 24, 255),
            ButtonHover = new Color(54, 60, 38, 255),
            ButtonSelected = new Color(92, 88, 44, 255),
            ButtonDisabled = new Color(26, 28, 22, 255),
            Text = new Color(244, 238, 214, 255),
            MutedText = new Color(170, 166, 142, 255),
            SelectedText = new Color(255, 250, 226, 255),
            Track = new Color(10, 12, 10, 255),
            Positive = new Color(150, 226, 142, 255),
            Negative = new Color(244, 112, 104, 255),
            Shape = UiWidgetShape.Beveled
        };

        /// <summary>
        /// The build hover theme
        /// </summary>
        private static readonly UiWidgetTheme HoverTheme = BuildHoverTheme();
        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme SlotTheme = BuildSlotTheme(new Color(20, 22, 16, 255),
            new Color(88, 78, 54, 255));
        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme HotbarSlotTheme = BuildSlotTheme(new Color(26, 28, 20, 255),
            new Color(120, 104, 68, 255));
        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme HoverSlotTheme = BuildSlotTheme(new Color(44, 48, 32, 255),
            new Color(196, 176, 118, 255));
        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme SelectedSlotTheme = BuildSlotTheme(new Color(64, 62, 38, 255),
            new Color(255, 236, 170, 255));
        /// <summary>
        /// The build debug theme
        /// </summary>
        private static readonly UiWidgetTheme DebugTheme = BuildDebugTheme();

        /// <summary>
        /// Builds the hover theme
        /// </summary>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildHoverTheme()
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.PanelFill = new Color(32, 36, 24, 255);
            theme.Border = new Color(150, 190, 120, 255);
            return theme;
        }

        /// <summary>
        /// Builds the slot theme using the specified fill
        /// </summary>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildSlotTheme(Color fill, Color border)
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.PanelFill = fill;
            theme.PanelRaised = fill;
            theme.Border = border;
            return theme;
        }

        /// <summary>
        /// Builds the debug theme
        /// </summary>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildDebugTheme()
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.Shape = UiWidgetShape.CutCorner;
            theme.PanelFill = new Color(8, 14, 16, 255);
            theme.PanelRaised = new Color(16, 26, 30, 255);
            theme.Border = new Color(96, 198, 214, 255);
            theme.Accent = new Color(150, 244, 255, 255);
            theme.AccentSoft = new Color(120, 200, 180, 255);
            theme.Text = new Color(214, 244, 246, 255);
            theme.MutedText = new Color(150, 190, 196, 255);
            return theme;
        }

        /// <summary>Draws the active screen and overlays.</summary>
        /// <param name="ui">Batch.</param>
        /// <param name="viewport">Viewport.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case SurvivalScreen.MainMenu:
                    DrawMainMenu(ui);
                    return;
                case SurvivalScreen.Options:
                    DrawOptionsScreen(ui);
                    return;
            }

            if (_game.Screen == SurvivalScreen.Playing && _game.Panel == SurvivalPanel.None)
            {
                DrawWorldWorld(ui);
                DrawHud(ui);
                DrawHotbar(ui);
                DrawBannerAndNotice(ui);
            }
            else if (_game.Screen == SurvivalScreen.Playing)
            {
                // Modal panels replace the world so sprites and world text cannot bleed through.
                DrawBackdropImage(ui, 80);
                UiWidgets.ModalScrim(ui, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, 182);
                DrawPanel(ui);
            }
            else if (_game.Screen == SurvivalScreen.Paused)
            {
                DrawBackdropImage(ui, 70);
                UiWidgets.ModalScrim(ui, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, 150);
                DrawPauseOverlay(ui);
            }
            else if (_game.Screen == SurvivalScreen.Death)
            {
                DrawBackdropImage(ui, 60);
                UiWidgets.ModalScrim(ui, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, 180,
                    new Color(26, 4, 10, 255));
                DrawDeathOverlay(ui);
            }

            if (_stormFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(206, 226, 255, (int) Math.Min(110f, _stormFlash * 260f)));
            }

            if (_pickupFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(255, 228, 148, (int) Math.Min(46f, _pickupFlash * 200f)));
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(96f, _hurtFlash * 330f)));
            }
        }

        /// <summary>
        /// Draws the backdrop image using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alphaOverride">The alpha override</param>
        private void DrawBackdropImage(UiBatch ui, float alphaOverride = 255)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color((int) alphaOverride, (int) alphaOverride, (int) alphaOverride, 255));
            }
            else
            {
                int shade = Math.Max(0, Math.Min(255, (int) alphaOverride + 8));
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(shade, shade + 6, shade + 14, 255));
            }
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                // Keep the pixel-art panorama on its native 640x360 grid so nearest sampling does
                // not duplicate or drop rows and columns while the menu animates.
                ui.BackgroundImage(background, 0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(16, 24, 38, 255));
            }

            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(6, 8, 14, 105));
            ui.Rect(0f, 0f, 330f, 120f, new Color(4, 6, 12, 120));
            ui.Rect(0f, SurvivalConfig.DesignHeight - 34f, SurvivalConfig.DesignWidth, 34f,
                new Color(4, 6, 12, 190));

            // Animated fireflies / sea sparkle over the panorama.
            for (int i = 0; i < 16; i++)
            {
                float fx = 28f + (i * 89 % 420);
                float fy = 112f + (i * 47 % 220) + (float) Math.Sin(_time * (0.8f + i * 0.06f) + i) * 8f;
                float fx2 = fx + (float) Math.Sin(_time * 0.6f + i * 1.4f) * 12f;
                int alpha = 90 + (int) (110f * (0.5f + 0.5f * Math.Sin(_time * 2f + i * 1.1f)));
                ui.Rect(fx2, fy, 2f, 2f, new Color(255, 240, 168, alpha));
            }

            DrawWildernessEmblem(ui, 178f, 24f, 8f, GoldText, new Color(150, 190, 120, 255));
            ui.Text("WILDERNESS", 178f, 34f, new Color(255, 244, 204, 255), 2.15f, UiTextAlign.Center);
            ui.Text("THE LAST SURVIVOR", 178f, 74f, new Color(170, 228, 196, 255), 0.82f, UiTextAlign.Center);
            ui.Line(58f, 92f, 298f, 92f, 1.5f, new Color(208, 176, 104, 170));
            DrawDiamond(ui, 178f, 92f, 4f, GoldText);
            ui.Text("EXPLORE  •  CRAFT  •  BUILD  •  SURVIVE", 178f, 102f, new Color(224, 228, 214, 255), 0.65f,
                UiTextAlign.Center);
            UiWidgets.Chip(ui, 124f, 126f, 108f, 18f, SampleLocalization.LanguageHint, Theme,
                new Color(150, 190, 120, 255), 0.65f);

            DrawThemedMenu(ui, _game.MainMenu, SurvivalUiLayout.MenuCenterX(SurvivalScreen.MainMenu),
                SurvivalUiLayout.MenuTopY(SurvivalScreen.MainMenu), "MAIN MENU");

            ui.Text("ARROWS / WASD SELECT   ENTER CONFIRM   F11 FULLSCREEN", 320f, 335f,
                new Color(224, 226, 210, 255), 0.65f, UiTextAlign.Center);
            ui.Text("PROCEDURAL ISLAND  •  5 BIOMES  •  CRAFTING  •  BUILDING  •  DAY/NIGHT  •  WEATHER  •  SAVE/LOAD",
                320f, 348f, new Color(176, 188, 168, 240), 0.65f, UiTextAlign.Center);

            if (_game.NoticeTimer > 0f)
            {
                float w = Math.Min(300f, Math.Max(160f, BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.NoticeText), 0.68f) + 24f));
                UiWidgets.Panel(ui, 178f - w * 0.5f, 278f, w, 22f, Theme, true, true);
                ui.Text(_game.NoticeText, 178f, 283f, new Color(255, 214, 190, 255), 0.68f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the options screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawBackdropImage(ui, 90);
            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(6, 8, 16, 140));
            SurvivalUiRect panel = SurvivalUiLayout.OptionsPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, Theme, false, true);
            ui.Text("OPTIONS", panel.CenterX, panel.Y + 10f, GoldText, 1.35f, UiTextAlign.Center);
            DrawPanelDivider(ui, panel, panel.Y + 34f);
            string optionsSubtitle = "AUDIO & WORLD GENERATION";
            float subtitleWidth = Math.Min(360f, Math.Max(190f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(optionsSubtitle), 0.65f) + 18f));
            UiWidgets.Chip(ui, panel.CenterX - subtitleWidth * 0.5f, panel.Y + 36f, subtitleWidth, 16f,
                optionsSubtitle, Theme, GoldText, 0.65f);

            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME", "WORLD SEED" };
            for (int row = 0; row < 4; row++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                bool hover = rect.Contains(_mouseX, _mouseY);
                DrawRowPanel(ui, rect, selected, hover);
                if (row <= 2)
                {
                    float volume = _game.Settings.GetVolume(row);
                    Color accent = row == 0 ? GoldText : row == 1 ? BlueText : new Color(236, 146, 104, 255);
                    UiWidgetTheme sliderTheme = BuildAccentTheme(accent);
                    UiWidgets.Slider(ui, 170f, rect.Y + 3f, 292f, labels[row], volume,
                        ((int) Math.Round(volume * 100f)) + "%", sliderTheme, selected || hover, 0.72f);
                }
                else
                {
                    ui.Text(labels[row], 170f, rect.Y + 12f, selected ? TextColor : DimText, 0.72f);
                    SurvivalUiRect valueRect = new SurvivalUiRect(288f, rect.Y + 7f, 174f, 22f);
                    UiWidgets.Panel(ui, valueRect.X, valueRect.Y, valueRect.Width, valueRect.Height, HoverTheme,
                        selected, false);
                    ui.Text(_game.SelectedSeed.ToString(CultureInfo.InvariantCulture), 375f, rect.Y + 11f,
                        GoldText, 0.78f, UiTextAlign.Center);
                }

                DrawWidgetButton(ui, SurvivalUiLayout.OptionMinus(row), "-", true, false,
                    SurvivalUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY), 0.85f);
                DrawWidgetButton(ui, SurvivalUiLayout.OptionPlus(row), "+", true, false,
                    SurvivalUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY), 0.85f);
            }

            bool backSelected = _game.OptionsRowIndex == 4;
            DrawWidgetButton(ui, SurvivalUiLayout.OptionsBackButton, "BACK", true, backSelected,
                SurvivalUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY), 0.8f);
            ui.Text("ARROWS SELECT / ADJUST   ENTER CONFIRM   ESC BACK", panel.CenterX, panel.Y + 260f,
                new Color(184, 196, 172, 255), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Builds the accent theme using the specified accent
        /// </summary>
        /// <param name="accent">The accent</param>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildAccentTheme(Color accent)
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.Accent = accent;
            theme.BorderBright = accent;
            return theme;
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            DrawThemedMenu(ui, _game.PauseMenu, SurvivalUiLayout.MenuCenterX(SurvivalScreen.Paused),
                SurvivalUiLayout.MenuTopY(SurvivalScreen.Paused), "PAUSED");
            UiWidgets.Panel(ui, 176f, 302f, 288f, 48f, Theme, false, false);
            string info = "DAY " + _game.Clock.DayNumber + "  " + _game.Clock.TimeLabel + "   BIOME " +
                          _game.CurrentBiome + "   " + _game.Weather.WeatherName;
            ui.Text(info, 320f, 306f, new Color(224, 234, 214, 255), 0.65f, UiTextAlign.Center);
            ui.Text("TIER " + _game.Progression.TierLabel + "   ENEMIES " + _game.EnemiesDefeated +
                    "   GATHERED " + _game.ResourcesGathered, 320f, 318f, new Color(190, 206, 180, 255), 0.65f,
                UiTextAlign.Center);
            string saveHint = "F5 QUICK SAVE   •   ESC RESUME";
            float saveWidth = Math.Min(264f, Math.Max(160f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(saveHint), 0.65f) + 18f));
            UiWidgets.Chip(ui, 320f - saveWidth * 0.5f, 330f, saveWidth, 16f, saveHint, Theme,
                new Color(150, 190, 120, 255), 0.65f);
        }

        /// <summary>
        /// Draws the death overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDeathOverlay(UiBatch ui)
        {
            ui.Text("YOU DIED", 320f, 16f, new Color(255, 104, 108, 255), 2.15f, UiTextAlign.Center);
            string deathSubtitle = "THE ISLAND CLAIMED ANOTHER SURVIVOR";
            float deathChipWidth = Math.Min(420f, Math.Max(220f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(deathSubtitle), 0.68f) + 24f));
            UiWidgets.Chip(ui, 320f - deathChipWidth * 0.5f, 52f, deathChipWidth, 18f, deathSubtitle, Theme,
                new Color(244, 112, 104, 255), 0.68f);
            SurvivalUiRect stats = new SurvivalUiRect(150f, 74f, 340f, 84f);
            UiWidgets.Panel(ui, stats.X, stats.Y, stats.Width, stats.Height, Theme, false, true);
            DrawStatRow(ui, 82f, "DAYS SURVIVED", _game.DaysSurvived.ToString(CultureInfo.InvariantCulture), GoldText);
            DrawStatRow(ui, 95f, "ENEMIES DEFEATED", _game.EnemiesDefeated.ToString(CultureInfo.InvariantCulture),
                TextColor);
            DrawStatRow(ui, 108f, "RESOURCES GATHERED",
                _game.ResourcesGathered.ToString(CultureInfo.InvariantCulture), new Color(170, 232, 186, 255));
            DrawStatRow(ui, 121f, "ANIMALS HUNTED", _game.AnimalsHunted.ToString(CultureInfo.InvariantCulture),
                new Color(240, 214, 170, 255));
            DrawStatRow(ui, 134f, "PROGRESSION", _game.Progression.TierLabel, BlueText);

            DrawThemedMenu(ui, _game.DeathMenu, SurvivalUiLayout.MenuCenterX(SurvivalScreen.Death),
                SurvivalUiLayout.MenuTopY(SurvivalScreen.Death), "WHAT NOW?");
            if (_game.NoticeTimer > 0f)
            {
                ui.Text(_game.NoticeText, 320f, 161f, new Color(255, 186, 160, 255), 0.65f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the stat row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="valueColor">The value color</param>
        private static void DrawStatRow(UiBatch ui, float y, string label, string value, Color valueColor)
        {
            ui.Text(label, 164f, y, DimText, 0.65f);
            ui.Text(value, 476f, y, valueColor, 0.65f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            SurvivalPlayer p = _game.Player;
            // Vitals panel.
            UiWidgets.Panel(ui, 4f, 4f, 218f, 64f, Theme, false, false);
            DrawVitalRow(ui, 8f, "ui_health.bmp", "HP", p.Health, SurvivalConfig.MaxHealth,
                new Color(234, 78, 84, 255));
            DrawVitalRow(ui, 22f, "ui_hunger.bmp", "FOOD", p.Hunger, SurvivalConfig.MaxHunger,
                new Color(238, 170, 82, 255));
            DrawVitalRow(ui, 36f, "ui_thirst.bmp", "WATER", p.Thirst, SurvivalConfig.MaxThirst,
                new Color(88, 184, 242, 255));
            DrawVitalRow(ui, 50f, "ui_energy.bmp", "STAM", p.Energy, SurvivalConfig.MaxEnergy,
                new Color(144, 222, 118, 255));

            Color statusColor = StatusColor(p.Status);
            string statusText = "STATUS: " + p.Status.ToString().ToUpperInvariant();
            float statusWidth = Math.Min(210f, Math.Max(150f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(statusText), 0.65f) + 18f));
            UiWidgets.Chip(ui, 4f, 72f, statusWidth, 18f, statusText, Theme, statusColor, 0.65f);

            // Clock / weather panel.
            UiWidgets.Panel(ui, 234f, 4f, 172f, 46f, Theme, false, false);
            ui.Text("DAY " + _game.Clock.DayNumber + "   " + _game.Clock.TimeLabel, 320f, 8f,
                new Color(246, 242, 220, 255), 0.72f, UiTextAlign.Center);
            Color phaseColor = _game.Clock.IsNight ? new Color(170, 180, 255, 255) :
                _game.Clock.Phase == TimePhase.Sunset ? new Color(255, 168, 104, 255) :
                _game.Clock.Phase == TimePhase.Dawn ? new Color(255, 214, 156, 255) :
                new Color(180, 232, 156, 255);
            ui.Text(_game.Clock.Phase.ToString().ToUpperInvariant() + "   " + _game.Weather.WeatherName, 320f, 20f,
                phaseColor, 0.65f, UiTextAlign.Center);
            UiWidgets.ProgressBar(ui, 244f, 33f, 152f, 7f, _game.Clock.NormalizedTime,
                new Color(255, 214, 132, 235), Theme);

            // Small minimap.
            DrawMiniMap(ui);

            if (_game.CraftingInProgress && _game.ActiveCraftRecipe != null)
            {
                UiWidgets.Panel(ui, 234f, 54f, 172f, 32f, Theme, false, false);
                ui.Text("CRAFT " + Fit(_game.ActiveCraftRecipe.Name, 22), 320f, 58f,
                    new Color(232, 240, 250, 255), 0.65f, UiTextAlign.Center);
                UiWidgets.ProgressBar(ui, 244f, 72f, 152f, 6f, _game.CraftingProgress, GoodGreen, Theme);
            }

            // Interaction prompt + progress.
            if (!_game.PlacementActive && !string.IsNullOrEmpty(_game.InteractionPrompt))
            {
                float w = Math.Min(540f, Math.Max(120f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.InteractionPrompt), 0.68f) + 26f));
                UiWidgets.Panel(ui, 320f - w * 0.5f, 284f, w, 18f, Theme, false, false);
                ui.Text(_game.InteractionPrompt, 320f, 288f, new Color(255, 242, 214, 255), 0.68f,
                    UiTextAlign.Center);
                if (_game.IsInteractHolding && _game.InteractionProgress > 0f)
                {
                    UiWidgets.ProgressBar(ui, 270f, 303f, 100f, 4f, _game.InteractionProgress,
                        new Color(255, 216, 120, 255), Theme);
                }
            }
        }

        /// <summary>
        /// Draws the vital row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        /// <param name="iconResource">The icon resource</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="max">The max</param>
        /// <param name="fillColor">The fill color</param>
        private void DrawVitalRow(UiBatch ui, float y, string iconResource, string label, float value, float max,
            Color fillColor)
        {
            Image icon = GetImage("UI/" + iconResource);
            if (icon != null)
            {
                ui.ImageRegion(icon, 7f, y - 1f, 12f, 12f, 0f, 0f, icon.Width, icon.Height);
            }

            ui.Text(label, 22f, y, new Color(214, 214, 190, 255), 0.65f);
            float ratio = max <= 0f ? 0f : Math.Max(0f, Math.Min(1f, value / max));
            UiWidgets.ProgressBar(ui, 48f, y + 1f, 120f, 8f, ratio, fillColor, Theme);
            ui.Text(((int) Math.Ceiling(value)).ToString(CultureInfo.InvariantCulture), 214f, y,
                new Color(244, 240, 222, 255), 0.65f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the hotbar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHotbar(UiBatch ui)
        {
            SurvivalPlayer p = _game.Player;
            // Left bottom: tier & armor.
            UiWidgets.Panel(ui, 4f, 318f, 180f, 38f, Theme, false, false);
            ui.Text("TIER: " + _game.Progression.TierLabel, 10f, 323f, GoldText, 0.65f);
            string armorText = p.ArmorSlot.IsEmpty
                ? "ARMOR: NONE"
                : "ARMOR: " + p.ArmorSlot.Def.Name + " " + (int) p.ArmorSlot.Durability + "/" +
                  (int) (p.ArmorSlot.Def != null ? p.ArmorSlot.Def.MaxDurability : 0f);
            ui.Text(Fit(armorText, 32), 10f, 336f, new Color(206, 214, 196, 255), 0.65f);

            // Hotbar slots.
            for (int i = 0; i < SurvivalConfig.HotbarSlots; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.HotbarSlot(i);
                InventorySlot slot = p.Inventory.GetSlot(i);
                bool selected = p.SelectedHotbar == i;
                bool hover = rect.Contains(_mouseX, _mouseY) && _game.Panel == SurvivalPanel.None;
                DrawSlot(ui, rect, slot, selected, true, hover, 20f);
                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 2f, rect.Y + 2f,
                    selected ? new Color(255, 246, 214, 255) : new Color(160, 164, 140, 255), 0.65f);
            }

            // Selected item label and job/objective panel.
            ItemDef selectedDef = p.SelectedItemDef;
            string selText;
            if (selectedDef == null)
            {
                selText = "EMPTY HAND";
            }
            else
            {
                InventorySlot selSlot = p.SelectedSlot;
                selText = selectedDef.Name;
                if (selectedDef.MaxDurability > 0f && selSlot != null)
                {
                    selText += "  " + (int) selSlot.Durability + "/" + (int) selectedDef.MaxDurability;
                }
                else if (selectedDef.WaterCapacity > 0 && selSlot != null)
                {
                    selText += "  WATER " + selSlot.Charges + "/" + selectedDef.WaterCapacity +
                               (selSlot.Contaminated ? " (DIRTY)" : string.Empty);
                }
            }

            selText = Fit(selText, 44);
            float labelWidth = Math.Min(264f, Math.Max(110f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(selText), 0.68f) + 24f));
            UiWidgets.Panel(ui, 320f - labelWidth * 0.5f, 307f, labelWidth, 16f, Theme, false, false);
            ui.Text(selText, 320f, 311f, new Color(250, 242, 216, 255), 0.68f, UiTextAlign.Center);

            UiWidgets.Panel(ui, 456f, 318f, 180f, 38f, Theme, false, false);
            ui.Text("SEED " + _game.Seed.ToString(CultureInfo.InvariantCulture), 462f, 323f,
                new Color(190, 204, 180, 255), 0.65f);
            ui.Text("I INV  C CRAFT  B BUILD  M MAP", 462f, 336f, new Color(200, 210, 190, 255), 0.65f);
        }

        /// <summary>
        /// Draws the mini map using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMiniMap(UiBatch ui)
        {
            UiWidgets.Panel(ui, 524f, 4f, 112f, 112f, Theme, false, false);
            float mapX = 528f;
            float mapY = 8f;
            float size = 104f;
            ui.Rect(mapX, mapY, size, size, new Color(30, 74, 108, 255));
            int chunks = _game.Chunks.ChunkCount;
            float cell = size / chunks;
            for (int cy = 0; cy < chunks; cy++)
            {
                for (int cx = 0; cx < chunks; cx++)
                {
                    if (!_game.IsChunkDiscovered(cx, cy))
                    {
                        continue;
                    }

                    int tx = Math.Min(_game.Map.WidthTiles - 1, cx * SurvivalConfig.ChunkTiles + 8);
                    int ty = Math.Min(_game.Map.HeightTiles - 1, cy * SurvivalConfig.ChunkTiles + 8);
                    TileType tile = _game.Map.GetTile(tx, ty);
                    Color color = MinimapTileColor(tile, _game.Map.GetBiome(tx, ty));
                    ui.Rect(mapX + cx * cell, mapY + cy * cell, cell + 0.3f, cell + 0.3f, color);
                }
            }

            for (int i = 0; i < _game.Map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _game.Map.PointsOfInterest[i];
                if (!poi.Discovered)
                {
                    continue;
                }

                float px = mapX + poi.X / _game.Map.PixelWidth * size;
                float py = mapY + poi.Y / _game.Map.PixelHeight * size;
                ui.Rect(px - 1.5f, py - 1.5f, 3f, 3f, new Color(255, 220, 112, 255));
            }

            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity structure = _game.Structures[i];
                float px = mapX + structure.X / _game.Map.PixelWidth * size;
                float py = mapY + structure.Y / _game.Map.PixelHeight * size;
                ui.Rect(px - 1.5f, py - 1.5f, 3f, 3f, new Color(255, 170, 96, 255));
            }

            float playerX = mapX + _game.Player.X / _game.Map.PixelWidth * size;
            float playerY = mapY + _game.Player.Y / _game.Map.PixelHeight * size;
            ui.Rect(playerX - 2f, playerY - 2f, 4f, 4f, new Color(255, 255, 255, 255));
            ui.Outline(playerX - 3f, playerY - 3f, 6f, 6f, 1f, new Color(120, 240, 255, 230));
            ui.Outline(mapX, mapY, size, size, 1f, new Color(190, 214, 240, 180));
        }

        /// <summary>
        /// Minimaps the tile color using the specified tile
        /// </summary>
        /// <param name="tile">The tile</param>
        /// <param name="biome">The biome</param>
        /// <returns>The color</returns>
        private static Color MinimapTileColor(TileType tile, BiomeType biome)
        {
            switch (tile)
            {
                case TileType.Water:
                    return new Color(32, 76, 118, 255);
                case TileType.ShallowWater:
                    return new Color(54, 122, 160, 255);
                case TileType.Sand:
                    return new Color(206, 188, 128, 255);
                case TileType.Rock:
                    return new Color(122, 126, 136, 255);
                case TileType.Snow:
                    return new Color(216, 226, 236, 255);
                case TileType.Mud:
                    return new Color(92, 76, 58, 255);
                case TileType.DarkGrass:
                    return biome == BiomeType.AncientRuins ? new Color(78, 108, 118, 255) :
                        new Color(48, 88, 62, 255);
                default:
                    return biome == BiomeType.AncientRuins ? new Color(96, 124, 128, 255) :
                        new Color(72, 124, 78, 255);
            }
        }

        /// <summary>
        /// Draws the banner and notice using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBannerAndNotice(UiBatch ui)
        {
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float w = Math.Min(560f, Math.Max(200f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.BannerText), 0.72f) + 36f));
                UiWidgets.Panel(ui, 320f - w * 0.5f, 92f, w, 22f, Theme, true, true);
                ui.Text(_game.BannerText, 320f, 96f, new Color(255, 242, 204, 255), 0.72f, UiTextAlign.Center);
            }

            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                float w = Math.Min(560f, Math.Max(120f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.NoticeText), 0.68f) + 28f));
                UiWidgets.Panel(ui, 320f - w * 0.5f, 262f, w, 18f, Theme, false, false);
                ui.Text(_game.NoticeText, 320f, 266f, new Color(255, 214, 190, 255), 0.68f, UiTextAlign.Center);
            }
        }

        // ------------------------------------------------------------------
        // Panels
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPanel(UiBatch ui)
        {
            switch (_game.Panel)
            {
                case SurvivalPanel.Inventory:
                    DrawInventoryPanel(ui);
                    break;
                case SurvivalPanel.Crafting:
                    DrawCraftingPanel(ui);
                    break;
                case SurvivalPanel.Build:
                    DrawBuildPanel(ui);
                    break;
                case SurvivalPanel.Map:
                    DrawMapPanel(ui);
                    break;
                case SurvivalPanel.Storage:
                    DrawStoragePanel(ui);
                    break;
                case SurvivalPanel.Campfire:
                case SurvivalPanel.Furnace:
                    DrawStationPanel(ui);
                    break;
            }
        }

        /// <summary>
        /// Draws the panel frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="title">The title</param>
        private void DrawPanelFrame(UiBatch ui, SurvivalUiRect rect, string title)
        {
            UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, Theme, false, true);
            ui.Text(title, rect.CenterX, rect.Y + 9f, GoldText, 1.05f, UiTextAlign.Center);
            DrawPanelDivider(ui, rect, rect.Y + 29f);
            SurvivalUiRect close = SurvivalUiLayout.CloseButton(rect);
            DrawWidgetButton(ui, close, "X", true, false, close.Contains(_mouseX, _mouseY), 0.8f);
            DrawWildernessCorner(ui, rect.X + 10f, rect.Bottom - 10f, GoldText);
            DrawWildernessCorner(ui, rect.Right - 10f, rect.Bottom - 10f, GoldText);
        }

        /// <summary>
        /// Draws the panel divider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="y">The </param>
        private static void DrawPanelDivider(UiBatch ui, SurvivalUiRect rect, float y)
        {
            ui.Line(rect.X + 16f, y, rect.CenterX - 58f, y, 1.1f, new Color(160, 140, 92, 160));
            ui.Line(rect.CenterX + 58f, y, rect.Right - 16f, y, 1.1f, new Color(160, 140, 92, 160));
            DrawDiamond(ui, rect.CenterX, y, 3.5f, GoldText);
        }

        /// <summary>
        /// Draws the inventory panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInventoryPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.InventoryPanel;
            DrawPanelFrame(ui, panel, "INVENTORY & EQUIPMENT");
            SurvivalPlayer p = _game.Player;
            for (int i = 0; i < p.Inventory.Capacity; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.InventorySlot(i);
                InventorySlot slot = p.Inventory.GetSlot(i);
                bool selected = _game.SelectedInventorySlot == i;
                bool hover = rect.Contains(_mouseX, _mouseY);
                DrawSlot(ui, rect, slot, selected, i < SurvivalConfig.HotbarSlots, hover, 28f);
                if (i < SurvivalConfig.HotbarSlots)
                {
                    ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 3f, rect.Y + 2f,
                        new Color(170, 172, 148, 255), 0.65f);
                }
            }

            ui.Text("ARMOR", 476f, 68f, new Color(206, 208, 184, 255), 0.68f);
            DrawSlot(ui, SurvivalUiLayout.ArmorSlotRect, p.ArmorSlot, false, false,
                SurvivalUiLayout.ArmorSlotRect.Contains(_mouseX, _mouseY), 28f);
            DrawWidgetButton(ui, SurvivalUiLayout.InventoryUseButton, "USE", !p.Inventory.GetSlot(
                Math.Max(0, _game.SelectedInventorySlot)).IsEmpty, false,
                SurvivalUiLayout.InventoryUseButton.Contains(_mouseX, _mouseY), 0.65f);
            DrawWidgetButton(ui, SurvivalUiLayout.InventoryDropButton, "DROP", true, false,
                SurvivalUiLayout.InventoryDropButton.Contains(_mouseX, _mouseY), 0.65f);
            DrawWidgetButton(ui, SurvivalUiLayout.InventoryRepairButton, "REPAIR", true, false,
                SurvivalUiLayout.InventoryRepairButton.Contains(_mouseX, _mouseY), 0.65f);
            DrawWidgetButton(ui, SurvivalUiLayout.InventoryUnequipButton, "UNEQUIP", !p.ArmorSlot.IsEmpty, false,
                SurvivalUiLayout.InventoryUnequipButton.Contains(_mouseX, _mouseY), 0.65f);

            int sel = _game.SelectedInventorySlot;
            InventorySlot selSlot = sel >= 0 ? p.Inventory.GetSlot(sel) : null;
            float detailY = 256f;
            ui.Line(90f, detailY - 6f, 550f, detailY - 6f, 1f, new Color(140, 132, 100, 150));
            if (selSlot != null && !selSlot.IsEmpty && selSlot.Def != null)
            {
                ItemDef def = selSlot.Def;
                ui.Text(def.Name + "  x" + selSlot.Count, 92f, detailY, GetCategoryColor(def.Category), 0.72f);
                string meta = def.Category.ToString().ToUpperInvariant() +
                              (def.MaxDurability > 0f ? "   DURABILITY " + (int) selSlot.Durability + "/" +
                                                        (int) def.MaxDurability : string.Empty) +
                              (def.WaterCapacity > 0 ? "   WATER " + selSlot.Charges + "/" + def.WaterCapacity +
                                                        (selSlot.Contaminated ? " DIRTY" : string.Empty) : string.Empty) +
                              (def.SpoilageSeconds > 0f ? "   AGE " + (int) selSlot.Age + "s" : string.Empty);
                ui.Text(Fit(meta, 82), 92f, detailY + 13f, new Color(194, 204, 182, 255), 0.65f);
                ui.Text(Fit(def.Description, 82), 92f, detailY + 26f, new Color(220, 224, 206, 255), 0.65f);
                if (def.HungerRestore > 0f || def.ThirstRestore > 0f || def.HealthRestore > 0f || def.CuresPoison)
                {
                    string effects = "USE:";
                    if (def.HungerRestore > 0f) effects += " +" + (int) def.HungerRestore + " FOOD";
                    if (def.ThirstRestore > 0f) effects += " +" + (int) def.ThirstRestore + " WATER";
                    if (def.HealthRestore > 0f) effects += " +" + (int) def.HealthRestore + " HP";
                    if (def.CuresPoison) effects += " CURES POISON";
                    if (def.PoisonChance > 0f) effects += "  POISON RISK " + (int) (def.PoisonChance * 100f) + "%";
                    ui.Text(Fit(effects, 82), 92f, detailY + 40f, new Color(206, 232, 174, 255), 0.65f);
                }
                else if (def.AttackDamage > 0f)
                {
                    string weapon = "WEAPON: " + (int) def.AttackDamage + " DMG  REACH " + (int) def.AttackRange +
                                    "  SPEED " + (def.AttackCooldown > 0f
                                        ? (1f / def.AttackCooldown).ToString("0.0", CultureInfo.InvariantCulture)
                                        : "0") + "/s" +
                                    (def.GatherEfficiency > 1.01f
                                        ? "  GATHER x" + def.GatherEfficiency.ToString("0.0", CultureInfo.InvariantCulture)
                                        : string.Empty) +
                                    (def.ToolKind != ToolKind.None
                                        ? "  TYPE " + def.ToolKind.ToString().ToUpperInvariant()
                                        : string.Empty);
                    ui.Text(Fit(weapon, 82), 92f, detailY + 40f, new Color(206, 232, 174, 255), 0.65f);
                }
                else if (def.ArmorReduction > 0f)
                {
                    ui.Text("ARMOR: REDUCES DAMAGE BY " + (int) (def.ArmorReduction * 100f) + "%", 92f,
                        detailY + 40f, new Color(206, 232, 174, 255), 0.65f);
                }
            }
            else
            {
                ui.Text("SELECT A SLOT TO USE OR MOVE IT. RIGHT CLICK SPLITS A STACK.", 320f, detailY + 2f,
                    new Color(206, 212, 190, 255), 0.65f, UiTextAlign.Center);
                ui.Text("USE: ENTER/F/CLICK   DROP: X   REPAIR: R   CLOSE: I / ESC", 320f, detailY + 16f,
                    new Color(206, 190, 140, 255), 0.65f, UiTextAlign.Center);
            }

            string slotsText = "SLOTS " + p.Inventory.UsedSlots + "/" + p.Inventory.Capacity + "   HOTBAR SLOT " +
                               (p.SelectedHotbar + 1);
            float slotsWidth = Math.Min(320f, Math.Max(150f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(slotsText), 0.65f) + 18f));
            UiWidgets.Chip(ui, 548f - slotsWidth, 314f, slotsWidth, 17f, slotsText, Theme, GoldText, 0.65f);
        }

        /// <summary>
        /// Draws the slot using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="slot">The slot</param>
        /// <param name="selected">The selected</param>
        /// <param name="hotbarSlot">The hotbar slot</param>
        /// <param name="hovered">The hovered</param>
        /// <param name="iconSize">The icon size</param>
        private void DrawSlot(UiBatch ui, SurvivalUiRect rect, InventorySlot slot, bool selected, bool hotbarSlot,
            bool hovered, float iconSize)
        {
            UiWidgetTheme slotTheme = selected ? SelectedSlotTheme : hovered ? HoverSlotTheme :
                hotbarSlot ? HotbarSlotTheme : SlotTheme;
            UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, slotTheme, selected, false);
            if (slot == null || slot.IsEmpty)
            {
                return;
            }

            ItemDef def = slot.Def;
            Image icon = def != null ? GetImage(def.IconResource) : null;
            float drawWidth = iconSize;
            float drawHeight = iconSize;
            if (icon != null && icon.Width > 0 && icon.Height > 0)
            {
                int scaleX = Math.Max(1, (int) ((rect.Width - 4f) / icon.Width));
                int scaleY = Math.Max(1, (int) ((rect.Height - 4f) / icon.Height));
                int scale = Math.Max(1, Math.Min(scaleX, scaleY));
                drawWidth = icon.Width * scale;
                drawHeight = icon.Height * scale;
            }

            float iconX = (float) Math.Round(rect.CenterX - drawWidth * 0.5f);
            float iconY = (float) Math.Round(rect.CenterY - drawHeight * 0.5f - 1f);
            if (icon != null)
            {
                ui.ImageRegion(icon, iconX, iconY, drawWidth, drawHeight, 0f, 0f, icon.Width, icon.Height);
            }
            else
            {
                ui.Rect(iconX + 4f, iconY + 4f, Math.Max(4f, drawWidth - 8f), Math.Max(4f, drawHeight - 8f),
                    def != null ? GetCategoryColor(def.Category) : GoldText);
            }

            if (slot.Count > 1)
            {
                ui.Text(slot.Count.ToString(CultureInfo.InvariantCulture), rect.Right - 3f, rect.Bottom - 11f,
                    new Color(255, 248, 226, 255), 0.65f, UiTextAlign.Right);
            }

            if (def != null && def.MaxDurability > 0f)
            {
                float ratio = Math.Max(0f, Math.Min(1f, slot.Durability / def.MaxDurability));
                ui.Rect(rect.X + 3f, rect.Bottom - 5f, rect.Width - 6f, 2.5f, new Color(30, 22, 24, 255));
                ui.Rect(rect.X + 3f, rect.Bottom - 5f, (rect.Width - 6f) * ratio, 2.5f,
                    ratio > 0.45f ? GoodGreen : ratio > 0.2f ? GoldText : BadRed);
            }

            if (def != null && def.WaterCapacity > 0)
            {
                for (int i = 0; i < def.WaterCapacity; i++)
                {
                    Color pip = i < slot.Charges
                        ? (slot.Contaminated ? new Color(186, 128, 242, 255) : BlueText)
                        : new Color(62, 70, 86, 255);
                    ui.Rect(rect.X + 3f + i * 5f, rect.Bottom - 6f, 3f, 3f, pip);
                }
            }

            if (def != null && def.IsFood && def.SpoilageSeconds > 0f && slot.Age > def.SpoilageSeconds * 0.8f)
            {
                ui.Rect(rect.X + 2f, rect.Y + 2f, 3f, 3f, new Color(196, 230, 102, 255));
            }
        }

        /// <summary>
        /// Gets the category color using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        /// <returns>The color</returns>
        private static Color GetCategoryColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Resources:
                    return new Color(206, 214, 190, 255);
                case ItemCategory.Tools:
                    return new Color(196, 230, 160, 255);
                case ItemCategory.Weapons:
                    return new Color(255, 186, 142, 255);
                case ItemCategory.Food:
                    return new Color(255, 214, 136, 255);
                case ItemCategory.Consumables:
                    return new Color(194, 238, 214, 255);
                case ItemCategory.Equipment:
                    return new Color(156, 210, 250, 255);
                default:
                    return new Color(224, 224, 234, 255);
            }
        }

        /// <summary>
        /// Draws the crafting panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCraftingPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.CraftingPanel;
            DrawPanelFrame(ui, panel, "CRAFTING");
            string[] tabLabels = { "MATERIALS", "TOOLS", "CONSUMABLES" };
            for (int i = 0; i < 3; i++)
            {
                SurvivalUiRect tab = SurvivalUiLayout.CraftCategoryTab(i);
                bool active = (int) _game.CraftingCategory == i;
                DrawWidgetButton(ui, tab, tabLabels[i], true, active, tab.Contains(_mouseX, _mouseY), 0.65f);
            }

            int scroll = GetRecipeScrollOffset();
            IReadOnlyList<RecipeDef> recipes = _game.DisplayedRecipes;
            if (recipes.Count == 0)
            {
                ui.Text("NO RECIPES IN THIS CATEGORY", 178f, 150f, DimText, 0.68f, UiTextAlign.Center);
            }

            for (int row = 0; row < 9; row++)
            {
                int index = scroll + row;
                if (index >= recipes.Count)
                {
                    break;
                }

                RecipeDef recipe = recipes[index];
                SurvivalUiRect rect = SurvivalUiLayout.CraftRecipeRow(row);
                bool selected = _game.SelectedRecipeIndex == index;
                bool unlocked = _game.Progression.IsTierUnlocked(recipe.RequiredTier);
                bool craftable = unlocked && _game.HasIngredients(recipe) &&
                                 (recipe.RequiredStation != StationType.Workbench || _game.IsNearWorkbench());
                Color textColor = !unlocked ? new Color(140, 134, 124, 255) : craftable ? GoodGreen :
                    new Color(228, 214, 190, 255);
                DrawRowPanel(ui, rect, selected, rect.Contains(_mouseX, _mouseY));
                ui.Text(Fit((unlocked ? string.Empty : "LOCK  ") + recipe.Name, 28), rect.X + 6f, rect.Y + 6f,
                    textColor, 0.65f);
                if (recipe.RequiredTier != ProgressionTier.Primitive)
                {
                    string tierLabel = recipe.RequiredTier.ToString().ToUpperInvariant();
                    float chipW = Math.Max(48f,
                        BitmapFont.MeasureWidth(SampleLocalization.Translate(tierLabel), 0.65f) + 16f);
                    UiWidgets.Chip(ui, rect.Right - chipW - 3f, rect.Y + 3f, chipW, 15f, tierLabel, Theme,
                        unlocked ? BlueText : BadRed, 0.65f);
                }
            }

            if (recipes.Count > 9)
            {
                ui.Text("SCROLL " + (scroll + 1) + "-" + Math.Min(recipes.Count, scroll + 9) + "/" + recipes.Count,
                    178f, 310f, new Color(176, 190, 172, 255), 0.65f, UiTextAlign.Center);
            }

            RecipeDef selectedRecipe = _game.SelectedRecipeIndex >= 0 &&
                                       _game.SelectedRecipeIndex < recipes.Count
                ? recipes[_game.SelectedRecipeIndex]
                : null;
            ui.Line(306f, 52f, 306f, 324f, 1f, new Color(120, 114, 84, 150));
            if (selectedRecipe != null)
            {
                ui.Text(selectedRecipe.Name, 318f, 56f, GoldText, 0.85f);
                ui.Text(Fit(selectedRecipe.Description, 48), 318f, 74f, new Color(204, 212, 192, 255), 0.65f);
                ui.Text("TIER: " + selectedRecipe.RequiredTier.ToString().ToUpperInvariant(), 318f, 88f,
                    _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) ? GoodGreen : BadRed, 0.65f);
                ui.Text("STATION: " + (selectedRecipe.RequiredStation == StationType.Workbench
                    ? (_game.IsNearWorkbench() ? "WORKBENCH (NEARBY)" : "WORKBENCH (NOT NEARBY)")
                    : "HAND CRAFTING"), 318f, 100f,
                    selectedRecipe.RequiredStation == StationType.Workbench && !_game.IsNearWorkbench()
                        ? BadRed
                        : new Color(190, 212, 238, 255), 0.65f);
                ui.Text("INGREDIENTS", 318f, 116f, new Color(214, 216, 192, 255), 0.68f);
                float iy = 130f;
                for (int i = 0; i < selectedRecipe.Ingredients.Length; i++)
                {
                    ItemRequirement req = selectedRecipe.Ingredients[i];
                    ItemDef ingDef = ItemDatabase.Get(req.ItemId);
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    bool enough = have >= req.Count;
                    ui.Text((ingDef != null ? ingDef.Name : req.ItemId) + "  " + have + "/" + req.Count,
                        322f, iy, enough ? GoodGreen : BadRed, 0.65f);
                    iy += 12f;
                }

                ui.Text(Fit("RESULT: " + selectedRecipe.ResultCount + "x " +
                            (ItemDatabase.Get(selectedRecipe.ResultItemId) != null
                                ? ItemDatabase.Get(selectedRecipe.ResultItemId).Name
                                : selectedRecipe.ResultItemId), 48), 318f, iy + 4f,
                    new Color(230, 236, 214, 255), 0.65f);
                ui.Text("CRAFT TIME: " + selectedRecipe.CraftSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    318f, iy + 17f, DimText, 0.65f);
            }

            if (_game.CraftingInProgress && _game.ActiveCraftRecipe != null)
            {
                ui.Text("CRAFTING " + Fit(_game.ActiveCraftRecipe.Name, 26), 318f, 212f, GoldText, 0.68f);
                UiWidgets.ProgressBar(ui, 318f, 226f, 250f, 9f, _game.CraftingProgress, GoodGreen, Theme);
                ui.Text("CRAFTING CONTINUES WHEN THIS PANEL CLOSES", 318f, 240f,
                    new Color(190, 204, 184, 255), 0.65f);
            }

            bool canCraft = selectedRecipe != null && !_game.CraftingInProgress &&
                            _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) &&
                            (selectedRecipe.RequiredStation != StationType.Workbench || _game.IsNearWorkbench()) &&
                            _game.HasIngredients(selectedRecipe) &&
                            _game.Player.Inventory.CanAdd(selectedRecipe.ResultItemId, selectedRecipe.ResultCount);
            DrawWidgetButton(ui, SurvivalUiLayout.CraftButton, "CRAFT", canCraft, false,
                SurvivalUiLayout.CraftButton.Contains(_mouseX, _mouseY), 0.75f);
            ui.Text("UP/DOWN RECIPE   LEFT/RIGHT CATEGORY   ENTER CRAFT   ESC CLOSE", 320f, 331f,
                new Color(176, 188, 168, 255), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the build panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBuildPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.BuildPanel;
            DrawPanelFrame(ui, panel, "BUILD STRUCTURES");
            for (int i = 0; i < StructureCatalog.Order.Length; i++)
            {
                StructureKind kind = StructureCatalog.Order[i];
                StructureDef def = StructureCatalog.Get(kind);
                RecipeDef recipe = RecipeDatabase.GetForStructure(kind);
                SurvivalUiRect rect = SurvivalUiLayout.BuildRow(i);
                bool selected = _game.SelectedBuildStructureIndex == i;
                bool unlocked = recipe == null || _game.Progression.IsTierUnlocked(recipe.RequiredTier);
                bool affordable = recipe == null || _game.HasIngredients(recipe);
                Color textColor = !unlocked ? new Color(140, 134, 124, 255) : affordable ? GoodGreen :
                    new Color(228, 214, 190, 255);
                DrawRowPanel(ui, rect, selected, rect.Contains(_mouseX, _mouseY));
                ui.Text(Fit((unlocked ? string.Empty : "LOCK  ") + def.Name, 30), rect.X + 6f, rect.Y + 6f,
                    textColor, 0.65f);
            }

            StructureKind selectedKind = _game.GetSelectedBuildStructure();
            StructureDef selectedDef = StructureCatalog.Get(selectedKind);
            RecipeDef selectedRecipe = RecipeDatabase.GetForStructure(selectedKind);
            ui.Line(306f, 52f, 306f, 324f, 1f, new Color(120, 114, 84, 150));
            Image icon = GetImage(selectedDef.SpriteResource);
            if (icon != null)
            {
                float previewW = icon.Width * 2f;
                float previewH = icon.Height * 2f;
                float previewX = (float) Math.Round(552f - previewW * 0.5f);
                float previewY = (float) Math.Round(92f - previewH);
                ui.ImageRegion(icon, previewX, previewY, previewW, previewH, 0f, 0f, icon.Width, icon.Height);
            }

            ui.Text(Fit(selectedDef.Name, 24), 318f, 56f, GoldText, 0.85f);
            ui.Text(Fit(selectedDef.Description, 38), 318f, 74f, new Color(204, 212, 192, 255), 0.65f);
            if (selectedRecipe != null)
            {
                ui.Text("TIER: " + selectedRecipe.RequiredTier.ToString().ToUpperInvariant(), 318f, 90f,
                    _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) ? GoodGreen : BadRed, 0.65f);
                ui.Text("MATERIALS", 318f, 108f, new Color(214, 216, 192, 255), 0.68f);
                float y = 122f;
                for (int i = 0; i < selectedRecipe.Ingredients.Length; i++)
                {
                    ItemRequirement req = selectedRecipe.Ingredients[i];
                    ItemDef ingDef = ItemDatabase.Get(req.ItemId);
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    bool enough = have >= req.Count;
                    ui.Text((ingDef != null ? ingDef.Name : req.ItemId) + "  " + have + "/" + req.Count,
                        322f, y, enough ? GoodGreen : BadRed, 0.65f);
                    y += 13f;
                }
            }

            bool hasHammer = _game.HasWoodenHammer();
            string hammerText = hasHammer ? "WOODEN HAMMER: READY" : "WOODEN HAMMER REQUIRED";
            float hammerWidth = Math.Min(266f, Math.Max(160f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(hammerText), 0.65f) + 18f));
            UiWidgets.Chip(ui, 318f, 166f, hammerWidth, 16f, hammerText, Theme,
                hasHammer ? GoodGreen : BadRed, 0.65f);
            ui.Text("PLACE MODE: MOUSE SNAPS TO GRID", 318f, 188f, new Color(194, 210, 192, 255), 0.65f);
            ui.Text("R ROTATE   LEFT CLICK CONFIRM", 318f, 201f, new Color(194, 210, 192, 255), 0.65f);
            ui.Text("RIGHT CLICK / ESC CANCEL", 318f, 214f, new Color(194, 210, 192, 255), 0.65f);
            bool canPlace = hasHammer && selectedRecipe != null &&
                            _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) &&
                            _game.HasIngredients(selectedRecipe);
            DrawWidgetButton(ui, SurvivalUiLayout.BuildPlaceButton, "PLACE", canPlace, false,
                SurvivalUiLayout.BuildPlaceButton.Contains(_mouseX, _mouseY), 0.75f);
            ui.Text("UP/DOWN SELECT   ENTER PLACE   ESC CLOSE", 320f, 331f, new Color(176, 188, 168, 255), 0.65f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the map panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMapPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.MapPanel;
            DrawPanelFrame(ui, panel, "ISLAND MAP");
            float mapX = 46f;
            float mapY = 50f;
            float mapSize = 280f;
            ui.Rect(mapX, mapY, mapSize, mapSize, new Color(24, 64, 96, 255));
            int chunks = _game.Chunks.ChunkCount;
            float chunkPixels = mapSize / chunks;
            for (int cy = 0; cy < chunks; cy++)
            {
                for (int cx = 0; cx < chunks; cx++)
                {
                    if (!_game.IsChunkDiscovered(cx, cy))
                    {
                        continue;
                    }

                    float cell = chunkPixels / 4f;
                    for (int sy = 0; sy < 4; sy++)
                    {
                        for (int sx = 0; sx < 4; sx++)
                        {
                            int tx = cx * SurvivalConfig.ChunkTiles + sx * 4 + 2;
                            int ty = cy * SurvivalConfig.ChunkTiles + sy * 4 + 2;
                            TileType tile = _game.Map.GetTile(tx, ty);
                            Color color = MinimapTileColor(tile, _game.Map.GetBiome(tx, ty));
                            color = new Color(Math.Min(255, color.R + 8 * sx), Math.Min(255, color.G + 6 * sy),
                                color.B, 255);
                            ui.Rect(mapX + cx * chunkPixels + sx * cell, mapY + cy * chunkPixels + sy * cell,
                                cell + 0.4f, cell + 0.4f, color);
                        }
                    }
                }
            }

            for (int i = 0; i < _game.Map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _game.Map.PointsOfInterest[i];
                if (!poi.Discovered)
                {
                    continue;
                }

                float px = mapX + poi.X / _game.Map.PixelWidth * mapSize;
                float py = mapY + poi.Y / _game.Map.PixelHeight * mapSize;
                ui.Rect(px - 2f, py - 2f, 4f, 4f, new Color(255, 220, 112, 255));
                ui.Text(poi.Kind, px + 4f, py - 5f, new Color(255, 230, 160, 255), 0.65f);
            }

            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity s = _game.Structures[i];
                float px = mapX + s.X / _game.Map.PixelWidth * mapSize;
                float py = mapY + s.Y / _game.Map.PixelHeight * mapSize;
                ui.Rect(px - 2f, py - 2f, 4f, 4f, new Color(255, 164, 86, 255));
            }

            float playerX = mapX + _game.Player.X / _game.Map.PixelWidth * mapSize;
            float playerY = mapY + _game.Player.Y / _game.Map.PixelHeight * mapSize;
            ui.Rect(playerX - 2.5f, playerY - 2.5f, 5f, 5f, new Color(255, 255, 255, 255));
            ui.Outline(playerX - 4f, playerY - 4f, 8f, 8f, 1f, new Color(120, 240, 255, 230));
            ui.Outline(mapX, mapY, mapSize, mapSize, 1.2f, new Color(200, 220, 240, 190));

            float ix = 334f;
            ui.Text("ISLAND OF THE LOST", ix, 52f, GoldText, 0.8f);
            UiWidgets.Chip(ui, ix, 68f, 224f, 16f, "SEED " + _game.Seed.ToString(CultureInfo.InvariantCulture),
                Theme, GoldText, 0.65f);
            ui.Text("BIOME " + _game.CurrentBiome, ix, 90f, new Color(194, 232, 198, 255), 0.65f);
            ui.Text("CHUNKS " + _game.Chunks.PlayerChunkX + "," + _game.Chunks.PlayerChunkY +
                    "  ACTIVE " + _game.Chunks.ActiveChunkCount, ix, 103f, new Color(186, 210, 230, 255), 0.65f);
            ui.Text("LEGEND", ix, 120f, new Color(226, 226, 202, 255), 0.7f);
            ui.Rect(ix, 135f, 6f, 6f, new Color(255, 255, 255, 255));
            ui.Text("ALEX", ix + 12f, 131f, DimText, 0.65f);
            ui.Rect(ix, 147f, 6f, 6f, new Color(255, 164, 86, 255));
            ui.Text("STRUCTURES / BASE", ix + 12f, 143f, DimText, 0.65f);
            ui.Rect(ix, 159f, 6f, 6f, new Color(255, 220, 112, 255));
            ui.Text("RUINS / CAVE / WRECK", ix + 12f, 155f, DimText, 0.65f);
            ui.Text("DISCOVERED BIOMES", ix, 172f, new Color(226, 226, 202, 255), 0.68f);
            float by = 187f;
            foreach (BiomeType biome in Enum.GetValues(typeof(BiomeType)))
            {
                bool discovered = _game.IsBiomeDiscovered(biome);
                ui.Text((discovered ? "" : "? ") + biome.ToString().ToUpperInvariant(), ix, by,
                    discovered ? GoodGreen : new Color(130, 134, 124, 255), 0.65f);
                by += 13f;
            }

            ui.Text("UNDISCOVERED AREAS STAY FOGGED", ix, 262f, new Color(176, 190, 174, 255), 0.65f);
            ui.Text("TOP-LEFT MINIMAP SHOWS THE SAME MAP", ix, 275f, new Color(176, 190, 174, 255), 0.65f);
            ui.Text("M / ESC CLOSE", 320f, 334f, new Color(176, 188, 168, 255), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the storage panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStoragePanel(UiBatch ui)
        {
            StructureEntity chest = _game.OpenStructure;
            SurvivalUiRect panel = SurvivalUiLayout.StoragePanel;
            DrawPanelFrame(ui, panel, "WOODEN CHEST");
            if (chest == null || chest.Storage == null)
            {
                return;
            }

            ui.Text("CHEST STORAGE", 82f, 58f, GoldText, 0.7f);
            ui.Text("ALEX INVENTORY", 258f, 58f, GoldText, 0.7f);
            for (int i = 0; i < chest.Storage.Capacity && i < SurvivalConfig.ChestSlots; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.ChestSlot(i);
                DrawSlot(ui, rect, chest.Storage.GetSlot(i), false, false, rect.Contains(_mouseX, _mouseY), 24f);
            }

            for (int i = 0; i < _game.Player.Inventory.Capacity; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.StorageInventorySlot(i);
                DrawSlot(ui, rect, _game.Player.Inventory.GetSlot(i), false,
                    i < SurvivalConfig.HotbarSlots, rect.Contains(_mouseX, _mouseY), 19f);
            }

            ui.Line(82f, 244f, 558f, 244f, 1f, new Color(140, 132, 100, 140));
            ui.Text("CLICK A CHEST SLOT TO TAKE THE STACK", 82f, 252f, new Color(214, 220, 198, 255), 0.65f);
            ui.Text("CLICK AN INVENTORY SLOT TO STORE THE STACK", 82f, 265f, new Color(214, 220, 198, 255), 0.65f);
            ui.Text("CHEST SLOTS " + chest.Storage.UsedSlots + "/" + chest.Storage.Capacity +
                    "   INVENTORY SLOTS " + _game.Player.Inventory.UsedSlots + "/" + _game.Player.Inventory.Capacity,
                82f, 281f, new Color(186, 202, 184, 255), 0.65f);
            string closeHint = "E / ESC CLOSE - CONTENTS ARE KEPT";
            float closeWidth = Math.Min(340f, Math.Max(200f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(closeHint), 0.65f) + 18f));
            UiWidgets.Chip(ui, 82f, 294f, closeWidth, 16f, closeHint, Theme, GoldText, 0.65f);
        }

        /// <summary>
        /// Draws the station panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStationPanel(UiBatch ui)
        {
            StructureEntity station = _game.OpenStructure;
            SurvivalUiRect panel = SurvivalUiLayout.StationPanel;
            string title = _game.Panel == SurvivalPanel.Campfire ? "CAMPFIRE COOKING" : "FURNACE SMELTING";
            DrawPanelFrame(ui, panel, title);
            if (station == null)
            {
                return;
            }

            if (station.Kind == StructureKind.Campfire)
            {
                string fireText = station.Lit ? "FIRE: LIT - READY TO COOK" :
                    "FIRE: OUT - CLOSE AND RELIGHT WITH WOOD";
                float fireWidth = Math.Min(348f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(fireText), 0.65f) + 18f);
                UiWidgets.Chip(ui, 320f - fireWidth * 0.5f, 74f, fireWidth, 16f, fireText, Theme,
                    station.Lit ? GoodGreen : BadRed, 0.65f);
            }
            else
            {
                string smeltText = "SMELTS ORE INTO IRON INGOTS";
                float smeltWidth = Math.Min(340f, Math.Max(170f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(smeltText), 0.65f) + 18f));
                UiWidgets.Chip(ui, 320f - smeltWidth * 0.5f, 74f, smeltWidth, 16f, smeltText, Theme,
                    BlueText, 0.65f);
            }

            for (int i = 0; i < _game.StationRecipes.Count; i++)
            {
                RecipeDef recipe = _game.StationRecipes[i];
                SurvivalUiRect rect = SurvivalUiLayout.StationRecipeRow(i);
                bool selected = _game.SelectedStationRecipeIndex == i;
                bool ready = _game.HasIngredients(recipe) &&
                             _game.Progression.IsTierUnlocked(recipe.RequiredTier) &&
                             (station.Kind != StructureKind.Campfire || station.Lit) && !station.HasActiveJob;
                DrawRowPanel(ui, rect, selected, rect.Contains(_mouseX, _mouseY));
                string ingredients = string.Empty;
                for (int k = 0; k < recipe.Ingredients.Length; k++)
                {
                    ItemRequirement req = recipe.Ingredients[k];
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    if (k > 0) ingredients += "  ";
                    ingredients += req.ItemId.Replace("_", " ").ToUpperInvariant() + " " + have + "/" + req.Count;
                }

                ui.Text(Fit(recipe.Name + "  -  " + ingredients, 52), rect.X + 6f, rect.Y + 8f,
                    ready ? GoodGreen : new Color(230, 218, 196, 255), 0.65f);
            }

            if (station.HasActiveJob)
            {
                RecipeDef active = RecipeDatabase.Get(station.JobRecipeId);
                ui.Text("PROCESSING: " + Fit(active != null ? active.Name : station.JobRecipeId, 30), 320f, 218f,
                    GoldText, 0.68f, UiTextAlign.Center);
                UiWidgets.ProgressBar(ui, 180f, 232f, 280f, 8f, station.JobProgress,
                    new Color(255, 196, 96, 255), Theme);
                ui.Text(station.JobTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s remaining", 320f, 244f,
                    new Color(214, 224, 204, 255), 0.65f, UiTextAlign.Center);
            }
            else
            {
                ui.Text("PROCESSING CONTINUES WHILE YOU EXPLORE", 320f, 228f, new Color(190, 206, 186, 255), 0.65f,
                    UiTextAlign.Center);
            }

            bool canStart = !station.HasActiveJob && _game.SelectedStationRecipeIndex >= 0 &&
                            _game.SelectedStationRecipeIndex < _game.StationRecipes.Count;
            if (canStart)
            {
                RecipeDef selected = _game.StationRecipes[_game.SelectedStationRecipeIndex];
                canStart = _game.HasIngredients(selected) && _game.Progression.IsTierUnlocked(selected.RequiredTier) &&
                           (station.Kind != StructureKind.Campfire || station.Lit);
            }

            DrawWidgetButton(ui, SurvivalUiLayout.StationStartButton, "START", canStart, false,
                SurvivalUiLayout.StationStartButton.Contains(_mouseX, _mouseY), 0.75f);
            ui.Text("UP/DOWN RECIPE   ENTER START   ESC CLOSE", 320f, 293f, new Color(176, 188, 168, 255), 0.65f,
                UiTextAlign.Center);
        }

        // ------------------------------------------------------------------
        // Shared themed widgets and ornaments
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the themed menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="title">The title</param>
        private void DrawThemedMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title)
        {
            if (menu == null)
            {
                return;
            }

            float width = SurvivalUiLayout.MenuWidth;
            float itemHeight = SurvivalUiLayout.MenuItemHeight;
            float spacing = SurvivalUiLayout.MenuSpacing;
            float titleHeight = SurvivalUiLayout.MenuTitleHeight;
            float panelX = centerX - width * 0.5f;
            float panelHeight = menu.GetPanelHeight(itemHeight, spacing, titleHeight);
            UiWidgets.Panel(ui, panelX, topY, width, panelHeight, Theme, false, true);
            if (!string.IsNullOrEmpty(title))
            {
                ui.Text(title, centerX, topY + 10f, GoldText, 0.95f, UiTextAlign.Center);
            }

            ui.Line(panelX + 18f, topY + titleHeight - 6f, panelX + width - 18f, topY + titleHeight - 6f, 1.1f,
                new Color(160, 140, 92, 150));
            DrawDiamond(ui, centerX, topY + titleHeight - 6f, 3f, GoldText);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                bool selected = i == menu.SelectedIndex;
                bool hover = _mouseX >= rect.X && _mouseX <= rect.X + rect.Width &&
                             _mouseY >= rect.Y && _mouseY <= rect.Y + rect.Height;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected, hover, Theme,
                    0.85f, true);
            }
        }

        /// <summary>
        /// Draws the widget button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="selected">The selected</param>
        /// <param name="hovered">The hovered</param>
        /// <param name="scale">The scale</param>
        private void DrawWidgetButton(UiBatch ui, SurvivalUiRect rect, string label, bool enabled, bool selected,
            bool hovered, float scale)
        {
            UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, selected, hovered, Theme, scale,
                enabled);
        }

        /// <summary>
        /// Draws the row panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="selected">The selected</param>
        /// <param name="hovered">The hovered</param>
        private static void DrawRowPanel(UiBatch ui, SurvivalUiRect rect, bool selected, bool hovered)
        {
            UiWidgetTheme rowTheme = selected ? Theme : hovered ? HoverTheme : Theme;
            UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, rowTheme, selected, false);
            if (selected)
            {
                ui.Rect(rect.X + 4f, rect.Y + 4f, 3f, rect.Height - 8f, GoldText);
            }
        }

        /// <summary>
        /// Draws the diamond using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawDiamond(UiBatch ui, float cx, float cy, float radius, Color color)
        {
            ui.Rect(cx - radius, cy - 1f, radius * 2f, 2f, color);
            ui.Rect(cx - 1f, cy - radius, 2f, radius * 2f, color);
            ui.Rect(cx - radius * 0.5f, cy - radius * 0.5f, radius, radius, color);
        }

        /// <summary>
        /// Draws the wilderness corner using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        private static void DrawWildernessCorner(UiBatch ui, float x, float y, Color color)
        {
            ui.Line(x - 4f, y, x + 4f, y, 1f, color);
            ui.Line(x, y - 4f, x, y + 4f, 1f, color);
        }

        /// <summary>
        /// Draws the wilderness emblem using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="gold">The gold</param>
        /// <param name="leaf">The leaf</param>
        private static void DrawWildernessEmblem(UiBatch ui, float cx, float cy, float radius, Color gold,
            Color leaf)
        {
            DrawDiamond(ui, cx, cy, radius, gold);
            ui.Rect(cx - radius - 8f, cy - 1f, radius + 2f, 1f, leaf);
            ui.Rect(cx + 6f, cy - 1f, radius + 2f, 1f, leaf);
            ui.Rect(cx - radius - 6f, cy - 4f, 4f, 3f, leaf);
            ui.Rect(cx + radius + 2f, cy - 4f, 4f, 3f, leaf);
            ui.Rect(cx - 1f, cy - 1f, 2f, 2f, new Color(255, 255, 255, 230));
        }

        /// <summary>
        /// Statuses the color using the specified status
        /// </summary>
        /// <param name="status">The status</param>
        /// <returns>The color</returns>
        private static Color StatusColor(PlayerStatus status)
        {
            switch (status)
            {
                case PlayerStatus.Normal:
                    return new Color(150, 224, 168, 255);
                case PlayerStatus.Hungry:
                    return new Color(244, 188, 96, 255);
                case PlayerStatus.Thirsty:
                    return new Color(112, 202, 246, 255);
                case PlayerStatus.Exhausted:
                    return new Color(226, 218, 128, 255);
                case PlayerStatus.Injured:
                    return new Color(255, 132, 124, 255);
                case PlayerStatus.Poisoned:
                    return new Color(180, 232, 104, 255);
                default:
                    return new Color(255, 96, 104, 255);
            }
        }

        /// <summary>
        /// Fits the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>The string</returns>
        private static string Fit(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (text.Length <= maxChars)
            {
                return text;
            }

            return text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }
    }
}
