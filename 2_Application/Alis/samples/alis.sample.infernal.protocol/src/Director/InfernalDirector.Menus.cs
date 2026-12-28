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
    public sealed partial class InfernalDirector
    {
        private void DrawMainMenu(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 0f);
            Solid(ui, 0f, 0f, 720f, 620f, new Color(4, 6, 10, 74));
            Sprite(ui, "UI/app.bmp", 54f, 48f, 86f, 86f);
            DrawText(ui, "INFERNAL", 154f, 44f, new Color(255, 230, 196, 255), 2.45f);
            DrawText(ui, "PROTOCOL", 154f, 100f, new Color(255, 92, 48, 255), 1.62f);
            Solid(ui, 62f, 158f, 610f, 3f, new Color(208, 154, 76, 220));
            DrawText(ui, "DOOM-STYLE 2.5D BILLBOARD FPS  //  ALIS ENGINE", 64f, 174f, new Color(218, 224, 236, 245), 0.52f);
            DrawText(ui, "RAYCAST ARENAS  //  MULTI-DIRECTIONAL SPRITES  //  GLORY KILLS  //  THREE BOSSES", 64f, 200f,
                new Color(176, 194, 214, 238), 0.34f);
            DrawText(ui, "A DEMONIC PROTOCOL HAS BROKEN THE FRONTIER.", 64f, 452f, new Color(255, 214, 170, 245), 0.44f);
            DrawText(ui, "FIGHT THROUGH EIGHT SECTORS. END THE VOID SOVEREIGN.", 64f, 476f, new Color(206, 212, 226, 235), 0.34f);
            DrawText(ui, "WASD MOVE  //  MOUSE LOOK  //  LMB FIRE  //  RMB ALT  //  SPACE JUMP", 64f, 650f, new Color(172, 190, 212, 235), 0.31f);
            DrawText(ui, "1-8 WEAPONS  //  R RELOAD  //  E INTERACT / GLORY  //  F CHAINSAW  //  G FLAME  //  F3 DEBUG", 64f, 676f,
                new Color(160, 178, 202, 230), 0.29f);

            InfernalRect panel = InfernalUiLayout.MainMenuPanel;
            Panel(ui, panel, new Color(10, 10, 16, 238), BorderGold, 2.2f);
            DrawText(ui, "PROTOCOL ACCESS", panel.CenterX, panel.Y + 14f, Gold, 0.88f, UiTextAlign.Center);
            for (int i = 0; i < _game.MainMenu.Count; i++)
            {
                InfernalRect rect = MenuItemRect(i, InfernalUiLayout.MainMenuCenterX, InfernalUiLayout.MainMenuTopY,
                    InfernalUiLayout.MainMenuWidth, InfernalUiLayout.MainMenuItemHeight, InfernalUiLayout.MainMenuSpacing,
                    InfernalUiLayout.MainMenuTitleHeight);
                string label = _game.MainMenu[i];
                if (i == 1 && !_game.SaveManager.HasCheckpoint) label += "  [NO CHECKPOINT]";
                DrawButton(ui, rect, label, _game.MainMenu.SelectedIndex == i, new Color(112, 106, 118, 210), 0.58f);
            }

            DrawText(ui, "UP/DOWN SELECT  //  ENTER CONFIRM  //  ESC EXIT", 640f, 666f, TextDim, 0.34f, UiTextAlign.Center);
            DrawText(ui, "ORIGINAL ALIS SAMPLE  //  ALL SPRITES, TEXTURES AND AUDIO GENERATED PROCEDURALLY", 640f, 692f,
                new Color(140, 152, 172, 220), 0.27f, UiTextAlign.Center);
        }

        private void DrawLevelSelect(UiBatch ui)
        {
            DrawMenuBackdrop(ui, 120f);
            InfernalRect panel = InfernalUiLayout.LevelSelectPanel;
            Panel(ui, panel, new Color(9, 10, 15, 240), BorderGold, 2.2f);
            DrawText(ui, "CAMPAIGN // SELECT LEVEL", panel.CenterX, panel.Y + 14f, Gold, 0.98f, UiTextAlign.Center);
            DrawText(ui, "EIGHT SECTORS OF THE INFERNAL PROTOCOL", panel.CenterX, panel.Y + 48f, TextDim, 0.36f, UiTextAlign.Center);
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                LevelDefinition def = LevelManager.GetDefinition(i);
                InfernalRect card = InfernalUiLayout.LevelCard(i);
                bool unlocked = _game.Progress.IsLevelUnlocked(i);
                bool completed = _game.Progress.Completed[i];
                bool selected = _game.LevelCardIndex == i;
                bool hover = Hover(_mouseX, _mouseY, card);
                Panel(ui, card, new Color(16, 16, 22, 238), selected ? Gold : hover ? new Color(220, 188, 132, 215) :
                    unlocked ? new Color(104, 106, 126, 190) : new Color(58, 56, 66, 160), selected ? 2.6f : 1.4f);
                Sprite(ui, "UI/level_" + (i + 1).ToString("00", CultureInfo.InvariantCulture) + ".bmp", card.X + 5f, card.Y + 5f,
                    card.Width - 10f, 112f, unlocked ? new Color(255, 255, 255, 255) : new Color(74, 74, 86, 255));
                Solid(ui, card.X + 4f, card.Y + 114f, card.Width - 8f, 23f, new Color(7, 8, 12, 235));
                DrawText(ui, def.Code + "  " + def.Name, card.X + 8f, card.Y + 116f,
                    unlocked ? (selected ? Gold : TextMain) : new Color(112, 116, 130, 255), 0.29f);
                if (!unlocked)
                {
                    Solid(ui, card.X + 5f, card.Y + 5f, card.Width - 10f, 112f, new Color(6, 6, 10, 155));
                    Sprite(ui, "UI/icon_skull.bmp", card.X + card.Width * 0.5f - 22f, card.Y + 44f, 44f, 44f, new Color(210, 210, 220, 230));
                    DrawText(ui, "LOCKED", card.CenterX, card.Y + 92f, new Color(228, 120, 108, 245), 0.42f, UiTextAlign.Center);
                }
                else if (completed)
                {
                    DrawText(ui, "COMPLETE  " + FormatTime(_game.Progress.BestTime[i]), card.Right - 8f, card.Y + 8f, GoodGreen, 0.24f, UiTextAlign.Right);
                }
                else
                {
                    DrawText(ui, "READY", card.Right - 8f, card.Y + 8f, Gold, 0.25f, UiTextAlign.Right);
                }

                if (selected)
                {
                    DrawText(ui, def.Subtitle, card.CenterX, card.Bottom - 16f, new Color(255, 230, 170, 240), 0.22f, UiTextAlign.Center);
                }
            }

            DrawText(ui, "ARROWS MOVE  //  ENTER DEPLOY  //  ESC BACK", panel.CenterX, panel.Bottom - 34f, TextDim, 0.36f, UiTextAlign.Center);
        }

        private void DrawOptions(UiBatch ui)
        {
            InfernalRect panel = InfernalUiLayout.SettingsPanel;
            Panel(ui, panel, new Color(10, 10, 16, 242), BorderGold, 2.2f);
            DrawText(ui, "SETTINGS", panel.CenterX, panel.Y + 14f, Gold, 0.98f, UiTextAlign.Center);
            for (int i = 0; i < GameSettings.OptionRowCount; i++)
            {
                InfernalRect row = InfernalUiLayout.SettingsRow(i);
                bool selected = _game.OptionsRowIndex == i;
                bool hover = Hover(_mouseX, _mouseY, row);
                Panel(ui, row, selected ? new Color(42, 30, 26, 240) : hover ? new Color(28, 28, 36, 230) : new Color(16, 16, 22, 226),
                    selected ? Gold : new Color(100, 104, 122, 180), selected ? 1.8f : 1.1f);
                DrawText(ui, _game.Settings.GetRowLabel(i), row.X + 14f, row.Y + 9f, selected ? new Color(255, 244, 218, 255) : TextMain, 0.42f);
                if (i <= 3)
                {
                    float value = _game.Settings.GetBarValue(i);
                    Bar(ui, row.X + 330f, row.Y + 13f, 170f, 11f, value, i == 0 ? Gold : i == 1 ? EnergyCyan : i == 2 ? new Color(255, 132, 82, 255) : GoodGreen,
                        new Color(26, 28, 38, 255));
                }

                DrawText(ui, _game.Settings.GetRowValue(i), row.X + 512f, row.Y + 9f, selected ? Gold : TextDim, 0.38f);
                if (i < 8)
                {
                    DrawButton(ui, InfernalUiLayout.SettingsMinusButton(i), "-", false, new Color(108, 110, 128, 200), 0.46f);
                    DrawButton(ui, InfernalUiLayout.SettingsPlusButton(i), "+", false, new Color(108, 110, 128, 200), 0.46f);
                }
                else
                {
                    DrawButton(ui, new InfernalRect(890f, row.Y + 5f, 92f, 28f), "OPEN", false, Gold, 0.36f);
                }
            }

            DrawButton(ui, InfernalUiLayout.SettingsBackButton, "BACK", _game.OptionsRowIndex == 9, new Color(112, 110, 124, 210), 0.52f);
            DrawText(ui, "UP/DOWN SELECT  //  LEFT/RIGHT ADJUST  //  ENTER OPEN  //  ESC BACK", panel.CenterX, panel.Bottom - 26f, TextDim, 0.32f, UiTextAlign.Center);
        }

        private void DrawControls(UiBatch ui)
        {
            InfernalRect panel = InfernalUiLayout.ControlsPanel;
            Panel(ui, panel, new Color(10, 10, 16, 242), BorderGold, 2.2f);
            DrawText(ui, "CONTROLS // REMAP", panel.CenterX, panel.Y + 14f, Gold, 0.92f, UiTextAlign.Center);
            DrawText(ui, _game.AwaitingRebind ? "PRESS A NEW KEY FOR " + PrettyAction(_game.ActionForRow(_game.ControlsRowIndex)) + "  //  ESC CANCEL" :
                "SELECT A BINDING AND PRESS ENTER", panel.CenterX, panel.Y + 48f, _game.AwaitingRebind ? EnergyCyan : TextDim, 0.36f, UiTextAlign.Center);
            for (int i = 0; i < _game.ControlActionCount; i++)
            {
                InfernalRect row = InfernalUiLayout.ControlsRow(i);
                PlayerAction action = _game.ActionForRow(i);
                bool selected = _game.ControlsRowIndex == i;
                bool hover = Hover(_mouseX, _mouseY, row);
                Panel(ui, row, selected ? new Color(40, 30, 28, 240) : hover ? new Color(28, 28, 36, 230) : new Color(16, 16, 22, 226),
                    selected ? Gold : new Color(94, 100, 120, 180), selected ? 1.7f : 1.1f);
                DrawText(ui, PrettyAction(action), row.X + 10f, row.Y + 9f, selected ? new Color(255, 244, 218, 255) : TextMain, 0.36f);
                string keyLabel = selected && _game.AwaitingRebind ? "PRESS KEY..." : _game.Settings.GetKeyLabel(action);
                DrawText(ui, keyLabel, row.Right - 10f, row.Y + 9f,
                    selected && _game.AwaitingRebind ? EnergyCyan : Gold, 0.36f, UiTextAlign.Right);
            }

            DrawButton(ui, InfernalUiLayout.ControlsBackButton, "BACK", false, new Color(112, 110, 124, 210), 0.5f);
            DrawText(ui, "ARROWS SELECT  //  ENTER REBIND  //  F2 RESET DEFAULTS  //  ESC BACK", panel.CenterX, panel.Bottom - 28f,
                TextDim, 0.31f, UiTextAlign.Center);
            _ = (int)panel.Width;
        }

        private void DrawPauseMenu(UiBatch ui)
        {
            Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(3, 4, 8, 155));
            InfernalRect panel = InfernalUiLayout.PausePanel;
            Panel(ui, panel, new Color(10, 10, 16, 242), BorderGold, 2.2f);
            DrawText(ui, "PAUSED", panel.CenterX, panel.Y + 14f, Gold, 1.08f, UiTextAlign.Center);
            if (_game.Level != null)
            {
                DrawText(ui, _game.Level.Definition.Code + " " + _game.Level.Definition.Name, panel.CenterX, panel.Y + 50f,
                    TextDim, 0.34f, UiTextAlign.Center);
            }

            for (int i = 0; i < _game.PauseMenu.Count; i++)
            {
                InfernalRect rect = MenuItemRect(i, InfernalUiLayout.PauseMenuCenterX, InfernalUiLayout.PauseMenuTopY,
                    InfernalUiLayout.PauseMenuWidth, InfernalUiLayout.PauseMenuItemHeight, InfernalUiLayout.PauseMenuSpacing,
                    InfernalUiLayout.PauseMenuTitleHeight);
                DrawButton(ui, rect, _game.PauseMenu[i], _game.PauseMenu.SelectedIndex == i, new Color(108, 106, 118, 200), 0.48f);
            }

            DrawText(ui, "ESC RESUME  //  ENTER SELECT", panel.CenterX, panel.Bottom - 24f, TextDim, 0.32f, UiTextAlign.Center);
        }

        private void DrawResults(UiBatch ui)
        {
            InfernalRect panel = InfernalUiLayout.ResultsPanel;
            Color border = _game.LastVictory ? BorderGold : new Color(176, 54, 48, 232);
            Panel(ui, panel, new Color(10, 10, 16, 242), border, 2.4f);
            DrawText(ui, _game.LastVictory ? "MISSION COMPLETE" : "PROTOCOL FAILURE", panel.CenterX, panel.Y + 18f,
                _game.LastVictory ? Gold : BloodRed, 1.08f, UiTextAlign.Center);
            LevelDefinition def = LevelManager.GetDefinition(_game.LastLevelIndex);
            DrawText(ui, def.Code + "  //  " + def.Name, panel.CenterX, panel.Y + 62f, TextMain, 0.5f, UiTextAlign.Center);
            if (_game.LastVictory && _game.LastFinal)
            {
                DrawText(ui, "CAMPAIGN COMPLETE // THE VOID SOVEREIGN IS EXTINGUISHED", panel.CenterX, panel.Y + 92f, GoodGreen, 0.36f, UiTextAlign.Center);
            }

            DrawText(ui, "TIME  " + FormatTime(_game.LastTime), panel.X + 42f, panel.Y + 130f, TextMain, 0.43f);
            DrawText(ui, "KILLS  " + _game.LastKills, panel.X + 42f, panel.Y + 166f, TextMain, 0.43f);
            DrawText(ui, "ACCURACY  " + ((int)Math.Round(_game.LastAccuracy * 100f)) + "%", panel.X + 42f, panel.Y + 202f, TextMain, 0.43f);
            DrawText(ui, "GLORY KILLS  " + _game.LastGloryKills, panel.X + 312f, panel.Y + 130f, TextMain, 0.43f);
            DrawText(ui, "WEAK POINTS  " + _game.LastWeakPoints, panel.X + 312f, panel.Y + 166f, TextMain, 0.43f);
            DrawText(ui, "SECRETS  " + _game.LastSecrets + "/2", panel.X + 312f, panel.Y + 202f, TextMain, 0.43f);
            DrawText(ui, "SCORE", panel.CenterX, panel.Y + 246f, TextDim, 0.4f, UiTextAlign.Center);
            DrawText(ui, ((int)_game.LastScore).ToString("N0", CultureInfo.InvariantCulture), panel.CenterX, panel.Y + 268f,
                _game.LastVictory ? Gold : BloodRed, 1.3f, UiTextAlign.Center);
            if (_game.LastVictory && def.HasRewardWeapon)
            {
                DrawText(ui, "UNLOCKED: " + WeaponCatalog.Get(def.RewardWeapon).Name + " (+ BOTH MODS)", panel.CenterX, panel.Y + 316f,
                    EnergyCyan, 0.34f, UiTextAlign.Center);
            }

            string[] labels = _game.LastVictory
                ? new[] { _game.LastFinal ? "LEVEL SELECT" : "NEXT LEVEL", "LEVEL SELECT", "MAIN MENU" }
                : new[] { "RETRY LEVEL", "LEVEL SELECT", "MAIN MENU" };
            for (int i = 0; i < 3; i++)
            {
                InfernalRect row = InfernalUiLayout.ResultsRow(i);
                DrawButton(ui, row, labels[i], _game.ResultsMenu.SelectedIndex == i, new Color(108, 106, 120, 200), 0.46f);
            }
        }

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

        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int)Math.Round(seconds));
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
