// --------------------------------------------------------------------------
//  File:BeatGame.Menus.cs
//  Alis: NEON RAMPAGE - title, story, character select, options, pause and result menus
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>Gets the title menu.</summary>
        public UiMenu TitleMenu { get; private set; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; private set; }

        /// <summary>Gets the character select menu.</summary>
        public UiMenu CharacterMenu { get; private set; }

        /// <summary>Gets the game over menu.</summary>
        public UiMenu GameOverMenu { get; private set; }

        /// <summary>Gets the level complete menu.</summary>
        public UiMenu LevelCompleteMenu { get; private set; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; private set; }

        /// <summary>Gets or sets the selected options row.</summary>
        public int OptionsSelectedIndex { get; private set; }

        /// <summary>Gets whether the options screen is waiting for a key to bind.</summary>
        public bool OptionsCapturingKey { get; private set; }

        /// <summary>Gets the screen options returns to.</summary>
        public BeatScreen OptionsReturnScreen { get; private set; } = BeatScreen.Title;

        /// <summary>Gets the total number of options rows.</summary>
        public int OptionsRowCount => 14;

        /// <summary>Gets whether the character select requested a locked fighter.</summary>
        public bool CharacterLockedNotice { get; private set; }

        /// <summary>
        /// Builds the menus
        /// </summary>
        private void BuildMenus()
        {
            TitleMenu = new UiMenu(new[] { "START GAME", "CHARACTER SELECT", "OPTIONS", "EXIT" });
            CharacterMenu = new UiMenu(new[] { "RYAN - STREET BRAWLER", "MAYA - LOCKED", "ZERO - LOCKED", "BACK" });
            PauseMenu = new UiMenu(new[] { "RESUME", "RESTART LEVEL", "OPTIONS", "MAIN MENU" });
            GameOverMenu = new UiMenu(new[] { "TRY AGAIN", "MAIN MENU" });
            LevelCompleteMenu = new UiMenu(new[] { "CONTINUE", "MAIN MENU" });
            VictoryMenu = new UiMenu(new[] { "PLAY AGAIN", "MAIN MENU" });
        }

        /// <summary>Shows the narrative intro screen.</summary>
        public void OpenStory()
        {
            Screen = BeatScreen.Story;
        }

        /// <summary>Advances from story to character select.</summary>
        public void AdvanceStory()
        {
            if (Screen != BeatScreen.Story)
            {
                return;
            }

            Screen = BeatScreen.CharacterSelect;
            CharacterLockedNotice = false;
            CharacterMenu.Select(0);
        }

        /// <summary>Opens options from a return screen.</summary>
        /// <param name="returnScreen">Screen to return to when closing options.</param>
        public void OpenOptions(BeatScreen returnScreen)
        {
            OptionsReturnScreen = returnScreen;
            OptionsSelectedIndex = 0;
            OptionsCapturingKey = false;
            Screen = BeatScreen.Options;
        }

        /// <summary>Closes the options screen.</summary>
        public void CloseOptions()
        {
            if (Screen != BeatScreen.Options)
            {
                return;
            }

            OptionsCapturingKey = false;
            Screen = OptionsReturnScreen;
            if (Screen == BeatScreen.Title)
            {
                TitleMenu.Select(2);
            }
            else if (Screen == BeatScreen.Paused)
            {
                PauseMenu.Select(2);
            }
        }

        /// <summary>Navigates in the menu belonging to the current screen.</summary>
        /// <param name="delta">Negative for up, positive for down.</param>
        public void MenuMove(int delta)
        {
            UiMenu menu = GetActiveMenu();
            if (menu != null)
            {
                menu.MoveSelection(delta);
                EnqueueSound("sfx_ui_move", 0.35f);
            }
        }

        /// <summary>Activates the selected entry of the current menu.</summary>
        public void MenuActivate()
        {
            switch (Screen)
            {
                case BeatScreen.Title:
                    ActivateTitleMenu();
                    break;
                case BeatScreen.CharacterSelect:
                    ActivateCharacterMenu();
                    break;
                case BeatScreen.Paused:
                    ActivatePauseMenu();
                    break;
                case BeatScreen.GameOver:
                    ActivateGameOverMenu();
                    break;
                case BeatScreen.LevelComplete:
                    ActivateLevelCompleteMenu();
                    break;
                case BeatScreen.Victory:
                    ActivateVictoryMenu();
                    break;
            }
        }

        /// <summary>Gets the active UI menu for the current screen, or null.</summary>
        /// <returns>Active menu.</returns>
        public UiMenu GetActiveMenu()
        {
            switch (Screen)
            {
                case BeatScreen.Title:
                    return TitleMenu;
                case BeatScreen.CharacterSelect:
                    return CharacterMenu;
                case BeatScreen.Paused:
                    return PauseMenu;
                case BeatScreen.GameOver:
                    return GameOverMenu;
                case BeatScreen.LevelComplete:
                    return LevelCompleteMenu;
                case BeatScreen.Victory:
                    return VictoryMenu;
                default:
                    return null;
            }
        }

        /// <summary>Handles navigation for a menu screen; returns true when consumed.</summary>
        /// <param name="key">Pressed key.</param>
        /// <returns>True when the key was handled.</returns>
        public bool HandleMenuKey(ConsoleKey key)
        {
            if (Screen == BeatScreen.Options)
            {
                HandleOptionsKey(key);
                return true;
            }

            if (Screen == BeatScreen.Story)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar || key == ConsoleKey.Escape)
                {
                    AdvanceStory();
                    EnqueueSound("sfx_ui_confirm", 0.55f);
                }

                return true;
            }

            UiMenu menu = GetActiveMenu();
            if (menu == null)
            {
                return false;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
                EnqueueSound("sfx_ui_move", 0.35f);
                return true;
            }

            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
                EnqueueSound("sfx_ui_move", 0.35f);
                return true;
            }

            if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                EnqueueSound("sfx_ui_confirm", 0.6f);
                MenuActivate();
                return true;
            }

            if (key == ConsoleKey.Escape)
            {
                if (Screen == BeatScreen.Title)
                {
                    MarkExitRequested();
                    return true;
                }

                if (Screen == BeatScreen.CharacterSelect)
                {
                    Screen = BeatScreen.Title;
                    TitleMenu.Select(0);
                    return true;
                }

                if (Screen == BeatScreen.Paused)
                {
                    Resume();
                    return true;
                }

                if (Screen == BeatScreen.GameOver || Screen == BeatScreen.LevelComplete || Screen == BeatScreen.Victory)
                {
                    ReturnToTitle();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Activates the title menu
        /// </summary>
        private void ActivateTitleMenu()
        {
            switch (TitleMenu.SelectedIndex)
            {
                case 0:
                    OpenStory();
                    break;
                case 1:
                    Screen = BeatScreen.CharacterSelect;
                    CharacterLockedNotice = false;
                    CharacterMenu.Select(0);
                    break;
                case 2:
                    OpenOptions(BeatScreen.Title);
                    break;
                case 3:
                    MarkExitRequested();
                    break;
            }
        }

        /// <summary>
        /// Activates the character menu
        /// </summary>
        private void ActivateCharacterMenu()
        {
            switch (CharacterMenu.SelectedIndex)
            {
                case 0:
                    StartNewRun();
                    break;
                case 1:
                case 2:
                    CharacterLockedNotice = true;
                    EnqueueSound("sfx_block", 0.45f);
                    break;
                case 3:
                    Screen = BeatScreen.Title;
                    TitleMenu.Select(0);
                    break;
            }
        }

        /// <summary>
        /// Activates the pause menu
        /// </summary>
        private void ActivatePauseMenu()
        {
            switch (PauseMenu.SelectedIndex)
            {
                case 0:
                    Resume();
                    break;
                case 1:
                    RestartCurrentLevel();
                    break;
                case 2:
                    OpenOptions(BeatScreen.Paused);
                    break;
                case 3:
                    ReturnToTitle();
                    break;
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            if (GameOverMenu.SelectedIndex == 0)
            {
                StartNewRun();
            }
            else
            {
                ReturnToTitle();
            }
        }

        /// <summary>
        /// Activates the level complete menu
        /// </summary>
        private void ActivateLevelCompleteMenu()
        {
            if (LevelCompleteMenu.SelectedIndex == 0)
            {
                AdvanceToNextLevel();
            }
            else
            {
                ReturnToTitle();
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            if (VictoryMenu.SelectedIndex == 0)
            {
                StartNewRun();
            }
            else
            {
                ReturnToTitle();
            }
        }

        /// <summary>Selects an options row directly (used by pointer input).</summary>
        /// <param name="row">Zero-based row index.</param>
        public void SelectOptionsRow(int row)
        {
            if (row >= 0 && row < OptionsRowCount)
            {
                OptionsSelectedIndex = row;
                OptionsCapturingKey = false;
            }
        }

        /// <summary>Handles one key press on the options screen.</summary>
        /// <param name="key">Pressed key.</param>
        public void HandleOptionsKey(ConsoleKey key)
        {
            if (Screen != BeatScreen.Options)
            {
                return;
            }

            if (OptionsCapturingKey)
            {
                if (key == ConsoleKey.Escape)
                {
                    OptionsCapturingKey = false;
                    return;
                }

                if (OptionsSelectedIndex >= 3 && OptionsSelectedIndex < 3 + InputBindings.AllActions.Length)
                {
                    BeatInputAction action = InputBindings.AllActions[OptionsSelectedIndex - 3];
                    Settings.Bindings.Rebind(action, key);
                    OptionsCapturingKey = false;
                    EnqueueSound("sfx_ui_confirm", 0.5f);
                }

                return;
            }

            if (key == ConsoleKey.Escape)
            {
                CloseOptions();
                return;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                OptionsSelectedIndex = (OptionsSelectedIndex - 1 + OptionsRowCount) % OptionsRowCount;
                EnqueueSound("sfx_ui_move", 0.35f);
                return;
            }

            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                OptionsSelectedIndex = (OptionsSelectedIndex + 1) % OptionsRowCount;
                EnqueueSound("sfx_ui_move", 0.35f);
                return;
            }

            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                if (OptionsSelectedIndex < 3)
                {
                    Settings.AdjustVolume(OptionsSelectedIndex, -0.1f);
                    EnqueueSound("sfx_ui_move", 0.3f);
                }

                return;
            }

            if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                if (OptionsSelectedIndex < 3)
                {
                    Settings.AdjustVolume(OptionsSelectedIndex, 0.1f);
                    EnqueueSound("sfx_ui_move", 0.3f);
                }

                return;
            }

            if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                if (OptionsSelectedIndex < 3)
                {
                    Settings.AdjustVolume(OptionsSelectedIndex, 0.1f);
                    EnqueueSound("sfx_ui_confirm", 0.4f);
                }
                else if (OptionsSelectedIndex < 3 + InputBindings.AllActions.Length)
                {
                    OptionsCapturingKey = true;
                    EnqueueSound("sfx_ui_confirm", 0.4f);
                }
                else
                {
                    CloseOptions();
                }
            }
        }

        /// <summary>Gets the display label for one options row.</summary>
        /// <param name="row">Zero-based row index.</param>
        /// <returns>Localized row label.</returns>
        public string GetOptionsLabel(int row)
        {
            switch (row)
            {
                case 0:
                    return "MASTER VOLUME";
                case 1:
                    return "MUSIC VOLUME";
                case 2:
                    return "SFX VOLUME";
                case 13:
                    return "BACK";
                default:
                    BeatInputAction action = InputBindings.AllActions[row - 3];
                    return InputBindings.ActionLabel(action).ToUpperInvariant();
            }
        }

        /// <summary>Gets the value column text for one options row.</summary>
        /// <param name="row">Zero-based row index.</param>
        /// <returns>Value text.</returns>
        public string GetOptionsValue(int row)
        {
            switch (row)
            {
                case 0:
                    return (int) Math.Round(Settings.MasterVolume * 100f) + "%";
                case 1:
                    return (int) Math.Round(Settings.MusicVolume * 100f) + "%";
                case 2:
                    return (int) Math.Round(Settings.SfxVolume * 100f) + "%";
                case 13:
                    return string.Empty;
                default:
                    if (OptionsCapturingKey && OptionsSelectedIndex == row)
                    {
                        return "PRESS A KEY... (ESC CANCEL)";
                    }

                    BeatInputAction action = InputBindings.AllActions[row - 3];
                    return InputBindings.KeyLabel(Settings.Bindings.GetKey(action));
            }
        }
    }
}
