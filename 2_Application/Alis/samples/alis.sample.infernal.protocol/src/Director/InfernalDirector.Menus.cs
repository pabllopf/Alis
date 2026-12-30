// --------------------------------------------------------------------------
//  File: InfernalDirector.Menus.cs
//  Alis: INFERNAL PROTOCOL - main menu, level select, settings, controls, pause and results screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal director class
    /// </summary>
    public sealed partial class InfernalDirector
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color WarmText = new Color(255, 230, 196, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color EmberText = new Color(255, 104, 54, 255);

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 78f);

            // Left briefing panel keeps the title and premise readable over the artwork.
            WidgetPanel(ui, 40f, 30f, 636f, 588f, false, true);
            HazardStripe(ui, 40f, 30f, 636f, 6f);
            CornerTicks(ui, 40f, 30f, 636f, 588f, new Color(255, 150, 80, 220));
            Sprite(ui, "UI/app.bmp", 62f, 54f, 82f, 82f);
            DrawText(ui, "INFERNAL", 158f, 48f, WarmText, 2.25f);
            DrawText(ui, "PROTOCOL", 158f, 98f, EmberText, 1.5f);
            Solid(ui, 66f, 154f, 580f, 3f, new Color(208, 154, 76, 230));
            DrawText(ui, "DOOM-STYLE 2.5D BILLBOARD FPS  //  ALIS ENGINE", 66f, 168f,
                new Color(230, 234, 242, 255), 0.6f);
            DrawText(ui, "RAYCAST ARENAS  //  MULTI-DIRECTIONAL SPRITES  //  GLORY KILLS  //  THREE BOSSES", 66f, 194f,
                new Color(186, 202, 222, 250), 0.5f);

            RivetRow(ui, 66f, 232f, 560f, new Color(150, 108, 68, 220));
            DrawText(ui, "A DEMONIC PROTOCOL HAS BROKEN THE FRONTIER.", 66f, 386f,
                new Color(255, 216, 174, 252), 0.58f);
            DrawText(ui, "FIGHT THROUGH EIGHT SECTORS. END THE VOID SOVEREIGN.", 66f, 414f,
                new Color(214, 224, 238, 248), 0.5f);
            HazardStripe(ui, 66f, 458f, 580f, 4f);
            DrawText(ui, "WASD MOVE  //  MOUSE LOOK  //  LMB FIRE  //  RMB ALT  //  SPACE JUMP", 66f, 482f,
                new Color(190, 204, 222, 248), 0.5f);
            DrawText(ui, "1-8 WEAPONS  //  R RELOAD  //  E INTERACT / GLORY  //  F CHAINSAW  //  G FLAME  //  F3 DEBUG", 66f, 508f,
                new Color(178, 194, 216, 244), 0.5f);
            WidgetPanel(ui, 66f, 542f, 580f, 46f, false, false);
            DrawText(ui, "SURVIVE THE PROTOCOL", 356f, 557f, Gold, 0.58f, UiTextAlign.Center);

            InfernalRect panel = InfernalUiLayout.MainMenuPanel;
            WidgetPanel(ui, panel, false, true);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, new Color(255, 164, 82, 210));
            DrawText(ui, "PROTOCOL ACCESS", panel.CenterX, panel.Y + 16f, Gold, 0.95f, UiTextAlign.Center);
            Solid(ui, panel.X + 26f, panel.Y + 46f, panel.Width - 52f, 2f, new Color(176, 110, 58, 180));
            RivetRow(ui, panel.X + 40f, panel.Y + 52f, panel.Width - 80f, new Color(150, 100, 64, 190));
            for (int i = 0; i < _game.MainMenu.Count; i++)
            {
                InfernalRect rect = MenuItemRect(i, InfernalUiLayout.MainMenuCenterX, InfernalUiLayout.MainMenuTopY,
                    InfernalUiLayout.MainMenuWidth, InfernalUiLayout.MainMenuItemHeight, InfernalUiLayout.MainMenuSpacing,
                    InfernalUiLayout.MainMenuTitleHeight);
                string label = _game.MainMenu[i];
                if (i == 1 && !_game.SaveManager.HasCheckpoint) label += "  [NO CHECKPOINT]";
                DrawButton(ui, rect, label, _game.MainMenu.SelectedIndex == i, 0.68f);
            }

            DrawText(ui, "UP/DOWN SELECT  //  ENTER CONFIRM  //  ESC EXIT", 640f, 650f, TextDim, 0.56f, UiTextAlign.Center);
            DrawText(ui, "ORIGINAL ALIS SAMPLE  //  ALL SPRITES, TEXTURES AND AUDIO GENERATED PROCEDURALLY", 640f, 676f,
                new Color(150, 162, 182, 235), 0.5f, UiTextAlign.Center);
            DrawText(ui, "F8 LANGUAGE", 640f, 700f, new Color(172, 184, 204, 235), 0.5f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the level select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelSelect(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 150f);
            UiWidgets.ModalScrim(ui, GameConfig.DesignWidth, GameConfig.DesignHeight, 110, new Color(10, 4, 4, 255));
            InfernalRect panel = InfernalUiLayout.LevelSelectPanel;
            WidgetPanel(ui, panel, false, true);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, new Color(255, 164, 82, 210));
            DrawText(ui, "CAMPAIGN // SELECT LEVEL", panel.CenterX, panel.Y + 16f, Gold, 0.95f, UiTextAlign.Center);
            DrawText(ui, "EIGHT SECTORS OF THE INFERNAL PROTOCOL", panel.CenterX, panel.Y + 48f, TextDim, 0.56f, UiTextAlign.Center);
            Solid(ui, panel.X + 40f, panel.Y + 70f, panel.Width - 80f, 2f, new Color(176, 110, 58, 150));

            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                LevelDefinition def = LevelManager.GetDefinition(i);
                InfernalRect card = InfernalUiLayout.LevelCard(i);
                bool unlocked = _game.Progress.IsLevelUnlocked(i);
                bool completed = _game.Progress.Completed[i];
                bool selected = _game.LevelCardIndex == i;
                bool hover = Hover(_mouseX, _mouseY, card);
                WidgetPanel(ui, card, selected || hover, false);
                Sprite(ui, "UI/level_" + (i + 1).ToString("00", CultureInfo.InvariantCulture) + ".bmp", card.X + 6f, card.Y + 6f,
                    card.Width - 12f, 68f, unlocked ? new Color(255, 255, 255, 255) : new Color(78, 78, 90, 255));
                if (!unlocked)
                {
                    Solid(ui, card.X + 6f, card.Y + 6f, card.Width - 12f, 68f, new Color(6, 6, 10, 165));
                    Sprite(ui, "UI/icon_skull.bmp", card.CenterX - 18f, card.Y + 21f, 36f, 36f,
                        new Color(214, 210, 220, 235));
                }

                Color titleColor = unlocked ? (selected ? Gold : TextMain) : new Color(124, 128, 142, 255);
                DrawText(ui, def.Code + "  " + def.Name, card.X + 8f, card.Y + 80f, titleColor, 0.56f);
                string status = !unlocked ? "LOCKED" : completed
                    ? "COMPLETE  " + FormatTime(_game.Progress.BestTime[i]) : "READY";
                Color accent = !unlocked ? BloodRed : completed ? GoodGreen : Gold;
                float statusWidth = GameConfig.Clamp(BitmapFont.MeasureWidth(status, 0.65f) + 24f, 92f, card.Width - 16f);
                UiWidgets.Chip(ui, card.X + 8f, card.Y + 102f, statusWidth, 24f, status, IndustrialTheme, accent, 0.65f);
            }

            LevelDefinition selectedDef = LevelManager.GetDefinition(_game.LevelCardIndex);
            WidgetPanel(ui, panel.X + 40f, panel.Y + 452f, panel.Width - 80f, 60f, false, false);
            DrawText(ui, selectedDef.Code + "  //  " + selectedDef.Name, panel.CenterX, panel.Y + 462f, Gold, 0.58f, UiTextAlign.Center);
            DrawText(ui, selectedDef.Subtitle, panel.CenterX, panel.Y + 486f, new Color(255, 228, 188, 248), 0.56f, UiTextAlign.Center);
            DrawText(ui, "ARROWS MOVE  //  ENTER DEPLOY  //  ESC BACK", panel.CenterX, panel.Bottom - 34f, TextDim, 0.56f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="overWorld">The over world</param>
        private void DrawOptions(UiBatch ui, bool overWorld = false)
        {
            InfernalRect panel = InfernalUiLayout.SettingsPanel;
            WidgetPanel(ui, panel, false, true, overWorld);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, new Color(255, 164, 82, 210));
            DrawText(ui, "SETTINGS", panel.CenterX, panel.Y + 18f, Gold, 0.95f, UiTextAlign.Center);
            Solid(ui, panel.X + 34f, panel.Y + 48f, panel.Width - 68f, 2f, new Color(176, 110, 58, 160));

            for (int i = 0; i < GameSettings.OptionRowCount; i++)
            {
                InfernalRect row = InfernalUiLayout.SettingsRow(i);
                bool selected = _game.OptionsRowIndex == i;
                bool hover = Hover(_mouseX, _mouseY, row);
                WidgetPanel(ui, row, selected || hover, false, overWorld);
                if (i <= 3)
                {
                    DrawSlider(ui, row.X + 16f, row.Y + 5f, 500f, _game.Settings.GetRowLabel(i),
                        _game.Settings.GetBarValue(i), _game.Settings.GetRowValue(i), selected, 0.65f, overWorld);
                }
                else if (i == 6 || i == 7)
                {
                    bool on = i == 6 ? _game.Settings.Fullscreen : _game.Settings.ShiftDashMode;
                    DrawToggle(ui, row.X + 10f, row.Y + 3f, 540f, 32f, _game.Settings.GetRowLabel(i), on,
                        selected, 0.68f, overWorld);
                }
                else
                {
                    DrawText(ui, _game.Settings.GetRowLabel(i), row.X + 16f, row.Y + 13f,
                        selected ? new Color(255, 244, 218, 255) : TextMain, 0.68f);
                    if (i == 4 || i == 5)
                    {
                        Color chipAccent = i == 4 ? BloodRed : EnergyCyan;
                        DrawChip(ui, row.X + 320f, row.Y + 6f, 220f, 26f, _game.Settings.GetRowValue(i),
                            chipAccent, 0.68f, overWorld);
                    }
                    else
                    {
                        DrawButton(ui, new InfernalRect(890f, row.Y + 5f, 92f, 28f), "OPEN", false, 0.65f, true, overWorld);
                    }
                }

                if (i < 8)
                {
                    DrawButton(ui, InfernalUiLayout.SettingsMinusButton(i), "-", false, 0.72f, true, overWorld);
                    DrawButton(ui, InfernalUiLayout.SettingsPlusButton(i), "+", false, 0.72f, true, overWorld);
                }
            }

            DrawButton(ui, InfernalUiLayout.SettingsBackButton, "BACK", _game.OptionsRowIndex == 9, 0.72f, true, overWorld);
            DrawText(ui, "UP/DOWN SELECT  //  LEFT/RIGHT ADJUST  //  ENTER OPEN  //  ESC BACK", panel.CenterX, 558f, TextDim, 0.54f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the controls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="overWorld">The over world</param>
        private void DrawControls(UiBatch ui, bool overWorld = false)
        {
            InfernalRect panel = InfernalUiLayout.ControlsPanel;
            WidgetPanel(ui, panel, false, true, overWorld);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, new Color(255, 164, 82, 210));
            DrawText(ui, "CONTROLS // REMAP", panel.CenterX, panel.Y + 18f, Gold, 0.92f, UiTextAlign.Center);
            DrawText(ui, _game.AwaitingRebind ? "PRESS A NEW KEY FOR " + PrettyAction(_game.ActionForRow(_game.ControlsRowIndex)) + "  //  ESC CANCEL" :
                "SELECT A BINDING AND PRESS ENTER", panel.CenterX, panel.Y + 48f, _game.AwaitingRebind ? EnergyCyan : TextDim, 0.58f, UiTextAlign.Center);
            Solid(ui, panel.X + 30f, panel.Y + 68f, panel.Width - 60f, 2f, new Color(176, 110, 58, 140));
            for (int i = 0; i < _game.ControlActionCount; i++)
            {
                InfernalRect row = InfernalUiLayout.ControlsRow(i);
                PlayerAction action = _game.ActionForRow(i);
                bool selected = _game.ControlsRowIndex == i;
                bool hover = Hover(_mouseX, _mouseY, row);
                WidgetPanel(ui, row, selected || hover, false, overWorld);
                DrawText(ui, PrettyAction(action), row.X + 12f, row.Y + 13f, selected ? new Color(255, 244, 218, 255) : TextMain, 0.6f);
                string keyLabel = selected && _game.AwaitingRebind ? "PRESS KEY..." : _game.Settings.GetKeyLabel(action);
                bool binding = selected && _game.AwaitingRebind;
                DrawChip(ui, row.Right - 128f, row.Y + 6f, 118f, 26f, keyLabel,
                    binding ? EnergyCyan : Gold, 0.65f, overWorld);
            }

            DrawButton(ui, InfernalUiLayout.ControlsBackButton, "BACK", false, 0.72f, true, overWorld);
            DrawText(ui, "ARROWS SELECT  //  ENTER REBIND  //  F2 RESET DEFAULTS  //  ESC BACK", panel.CenterX, 554f, TextDim, 0.54f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the pause menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseMenu(UiBatch ui)
        {
            InfernalRect panel = InfernalUiLayout.PausePanel;
            WidgetPanel(ui, panel, false, true, true);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, new Color(255, 164, 82, 210));
            DrawText(ui, "PAUSED", panel.CenterX, panel.Y + 16f, Gold, 1.0f, UiTextAlign.Center);
            if (_game.Level != null)
            {
                DrawText(ui, _game.Level.Definition.Code + " " + _game.Level.Definition.Name, panel.CenterX, panel.Y + 54f,
                    TextDim, 0.52f, UiTextAlign.Center);
            }

            for (int i = 0; i < _game.PauseMenu.Count; i++)
            {
                InfernalRect rect = MenuItemRect(i, InfernalUiLayout.PauseMenuCenterX, InfernalUiLayout.PauseMenuTopY,
                    InfernalUiLayout.PauseMenuWidth, InfernalUiLayout.PauseMenuItemHeight, InfernalUiLayout.PauseMenuSpacing,
                    InfernalUiLayout.PauseMenuTitleHeight);
                DrawButton(ui, rect, _game.PauseMenu[i], _game.PauseMenu.SelectedIndex == i, 0.68f, true, true);
            }

            DrawText(ui, "ESC RESUME  //  ENTER SELECT", panel.CenterX, 492f, TextDim, 0.52f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the results using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResults(UiBatch ui)
        {
            InfernalRect panel = InfernalUiLayout.ResultsPanel;
            Color borderAccent = _game.LastVictory ? Gold : BloodRed;
            WidgetPanel(ui, panel, false, true);
            HazardStripe(ui, panel.X, panel.Y, panel.Width, 5f);
            CornerTicks(ui, panel.X, panel.Y, panel.Width, panel.Height, borderAccent);
            DrawText(ui, _game.LastVictory ? "MISSION COMPLETE" : "PROTOCOL FAILURE", panel.CenterX, panel.Y + 16f,
                _game.LastVictory ? Gold : BloodRed, 1.0f, UiTextAlign.Center);
            LevelDefinition def = LevelManager.GetDefinition(_game.LastLevelIndex);
            DrawText(ui, def.Code + "  //  " + def.Name, panel.CenterX, panel.Y + 50f, TextMain, 0.58f, UiTextAlign.Center);
            if (_game.LastVictory && _game.LastFinal)
            {
                DrawText(ui, "CAMPAIGN COMPLETE // THE VOID SOVEREIGN IS EXTINGUISHED", panel.CenterX, panel.Y + 74f, GoodGreen, 0.54f, UiTextAlign.Center);
            }

            float cardX = panel.X + 38f;
            float cardY = panel.Y + 98f;
            DrawStatCard(ui, cardX, cardY, 254f, 32f, "TIME", FormatTime(_game.LastTime), Gold);
            DrawStatCard(ui, cardX + 270f, cardY, 254f, 32f, "GLORY KILLS", _game.LastGloryKills.ToString(CultureInfo.InvariantCulture), EmberOrange);
            DrawStatCard(ui, cardX, cardY + 37f, 254f, 32f, "KILLS", _game.LastKills.ToString(CultureInfo.InvariantCulture), BloodRed);
            DrawStatCard(ui, cardX + 270f, cardY + 37f, 254f, 32f, "WEAK POINTS", _game.LastWeakPoints.ToString(CultureInfo.InvariantCulture), EnergyCyan);
            DrawStatCard(ui, cardX, cardY + 74f, 254f, 32f, "ACCURACY", ((int)Math.Round(_game.LastAccuracy * 100f)).ToString(CultureInfo.InvariantCulture) + "%", GoodGreen);
            DrawStatCard(ui, cardX + 270f, cardY + 74f, 254f, 32f, "SECRETS", _game.LastSecrets + "/2", ArmorBlue);

            DrawText(ui, "SCORE", panel.CenterX, panel.Y + 210f, TextDim, 0.54f, UiTextAlign.Center);
            DrawText(ui, ((int)_game.LastScore).ToString("N0", CultureInfo.InvariantCulture), panel.CenterX, panel.Y + 224f,
                _game.LastVictory ? Gold : BloodRed, 0.95f, UiTextAlign.Center);
            if (_game.LastVictory && def.HasRewardWeapon)
            {
                DrawText(ui, "UNLOCKED: " + WeaponCatalog.Get(def.RewardWeapon).Name + " (+ BOTH MODS)", panel.CenterX, panel.Y + 248f,
                    EnergyCyan, 0.54f, UiTextAlign.Center);
            }

            string[] labels = _game.LastVictory
                ? new[] { _game.LastFinal ? "LEVEL SELECT" : "NEXT LEVEL", "LEVEL SELECT", "MAIN MENU" }
                : new[] { "RETRY LEVEL", "LEVEL SELECT", "MAIN MENU" };
            for (int i = 0; i < 3; i++)
            {
                InfernalRect row = InfernalUiLayout.ResultsRow(i);
                DrawButton(ui, row, labels[i], _game.ResultsMenu.SelectedIndex == i, 0.68f);
            }
        }

        /// <summary>
        /// Draws the stat card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="accent">The accent</param>
        private void DrawStatCard(UiBatch ui, float x, float y, float width, float height, string label, string value, Color accent)
        {
            WidgetPanel(ui, x, y, width, height, false, false);
            Solid(ui, x + 5f, y + 7f, 3f, height - 14f, accent);
            DrawText(ui, label, x + 14f, y + 11f, TextDim, 0.56f);
            DrawText(ui, value, x + width - 12f, y + 7f, accent, 0.7f, UiTextAlign.Right);
        }

        /// <summary>
        /// Pretties the action using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The string</returns>
        private static string PrettyAction(PlayerAction action)
        {
            switch (action)
            {
                case PlayerAction.MoveForward: return "MOVE FORWARD";
                case PlayerAction.MoveBackward: return "MOVE BACKWARD";
                case PlayerAction.StrafeLeft: return "STRAFE LEFT";
                case PlayerAction.StrafeRight: return "STRAFE RIGHT";
                case PlayerAction.Fire: return "FIRE";
                case PlayerAction.AltFire: return "ALTERNATE FIRE";
                case PlayerAction.Reload: return "RELOAD";
                case PlayerAction.Interact: return "INTERACT / GLORY";
                case PlayerAction.Chainsaw: return "CHAINSAW";
                case PlayerAction.Flamethrower: return "FLAMETHROWER";
                case PlayerAction.PreviousWeapon: return "PREVIOUS WEAPON";
                case PlayerAction.Sprint: return "SPRINT";
                case PlayerAction.Dash: return "DASH";
                case PlayerAction.Jump: return "JUMP";
                case PlayerAction.Special: return "TOGGLE MOD";
                case PlayerAction.Pause: return "PAUSE";
                default: return action.ToString().ToUpperInvariant();
            }
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int)Math.Round(seconds));
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
