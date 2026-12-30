// --------------------------------------------------------------------------
//  File:MinesweeperDirector.Render.cs
//  Alis: MINESWEEPER EVOLUTION - menus, difficulty, modes, daily, custom, statistics, achievements, records and settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The minesweeper director class
    /// </summary>
    public sealed partial class MinesweeperDirector
    {
        /// <summary>
        /// Gets the value of the pal
        /// </summary>
        private MinesweeperPalette Pal => BoardThemes.Get(_config.Settings.Theme);

        /// <summary>
        /// Labels the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="align">The align</param>
        /// <param name="translate">The translate</param>
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.72f, UiTextAlign align = UiTextAlign.Left, bool translate = true)
        {
            ui.Text(translate ? T(text) : text, x, y, color, Math.Max(0.62f, scale), align);
        }

        /// <summary>
        /// Draws the wrapped using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="maxWidth">The max width</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="maxLines">The max lines</param>
        /// <param name="translate">The translate</param>
        private void DrawWrapped(UiBatch ui, string text, float x, float y, float maxWidth, Color color, float scale, int maxLines, bool translate = true)
        {
            string input = translate ? T(text ?? string.Empty) : (text ?? string.Empty);
            string[] words = input.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string current = string.Empty;
            int lines = 0;
            float lineHeight = 15.5f * Math.Max(0.7f, scale) / 0.72f;
            foreach (string word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (BitmapFont.MeasureWidth(candidate, scale) <= maxWidth || current.Length == 0) current = candidate;
                else
                {
                    ui.Text(current, x, y + lines * lineHeight, color, scale);
                    lines++;
                    current = word;
                    if (lines >= maxLines) return;
                }
            }
            if (current.Length > 0 && lines < maxLines) ui.Text(current, x, y + lines * lineHeight, color, scale);
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float w, float h)
        {
            return _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= y && _mouseY <= y + h;
        }

        /// <summary>
        /// Buttons the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="scale">The scale</param>
        /// <param name="force">The force</param>
        /// <param name="translate">The translate</param>
        /// <returns>The bool</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true,
            float scale = 0.72f, bool force = false, bool translate = true)
        {
            bool clickable = force || !_blockUiInput;
            bool hover = clickable && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, translate ? T(label) : label, selected, hover && enabled, GetUiTheme(), Math.Max(0.65f, scale), enabled && clickable);
            if (enabled && hover && _leftPressed && clickable)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_click.wav", 0.55f, true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Cards the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool Card(UiBatch ui, float x, float y, float w, float h, bool selected)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, GetUiTheme(), selected || hover, false);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_click.wav", 0.5f, true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            MinesweeperPalette pal = Pal;
            bool overlay = _screen == AppScreen.Game && _session != null &&
                           (_paused || _confirmRestart || (_session.IsFinished && !_resultDismissed));
            _blockUiInput = overlay;
            ui.Rect(0f, 0f, 1280f, 720f, ToColor(pal.BackgroundBottom));
            Image bg = GetImage(pal.BackgroundImage);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, 1280f, 720f);
            ui.Rect(0f, 0f, 1280f, 720f, ToColor(pal.BackgroundBottom, 70));

            switch (_screen)
            {
                case AppScreen.MainMenu: DrawMainMenu(ui); break;
                case AppScreen.Difficulty: DrawDifficulty(ui); break;
                case AppScreen.GameModes: DrawGameModes(ui); break;
                case AppScreen.Daily: DrawDaily(ui); break;
                case AppScreen.Custom: DrawCustom(ui); break;
                case AppScreen.Statistics: DrawStatistics(ui); break;
                case AppScreen.Achievements: DrawAchievements(ui); break;
                case AppScreen.Records: DrawRecords(ui); break;
                case AppScreen.Settings: DrawSettings(ui); break;
                case AppScreen.Game: DrawGameScreen(ui); break;
            }

            if (_screenFade > 0f) ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, (int)(235f * _screenFade * _screenFade)));
            if (overlay)
            {
                if (_confirmRestart) DrawRestartConfirmOverlay(ui);
                else if (_paused) DrawPauseOverlay(ui);
                else if (_session != null && _session.IsFinished && !_resultDismissed) DrawResultOverlay(ui);
            }
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText)) DrawToast(ui);
        }

        /// <summary>
        /// Draws the toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToast(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            float w = Math.Min(1000f, 80f + BitmapFont.MeasureWidth(T(_toastText), 0.68f));
            float x = Math.Max(12f, 640f - w * 0.5f);
            UiWidgets.Panel(ui, x, 14f, w, 38f, GetUiTheme(), true, true);
            Label(ui, _toastText, 640f, 25f, ToColor(pal.SelectedText), 0.68f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the menu header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawMenuHeader(UiBatch ui, string title, string subtitle)
        {
            MinesweeperPalette pal = Pal;
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 28f, 14f, 56f, 56f);
            Label(ui, title, 96f, 16f, ToColor(pal.Accent), 1.42f, UiTextAlign.Left, true);
            Label(ui, subtitle, 98f, 54f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, true);
            Label(ui, "F8 " + SampleLocalization.CurrentLanguageName + "   F11", 1240f, 32f, ToColor(pal.MutedText), 0.63f, UiTextAlign.Right, false);
        }

        /// <summary>
        /// Draws the mini cell using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="state">The state</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="alpha">The alpha</param>
        private void DrawMiniCell(UiBatch ui, string state, float x, float y, float size, int alpha = 255)
        {
            Image sprite = GetImage("Cells/" + Pal.Key + "_" + state + ".bmp");
            if (sprite != null) ui.Image(sprite, x, y, size, size, new Color(255, 255, 255, alpha));
            else
            {
                MinesweeperPalette pal = Pal;
                Rgba fill = state == "hidden" || state == "flag" || state == "question" ? pal.Hidden : pal.Revealed;
                ui.Rect(x + 1f, y + 1f, size - 2f, size - 2f, ToColor(fill, alpha));
            }
        }

        /// <summary>
        /// Draws the demo board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        private void DrawDemoBoard(UiBatch ui, float x, float y, float cell)
        {
            MinesweeperPalette pal = Pal;
            int n = 7;
            float size = cell * n;
            ui.Rect(x - 8f, y - 8f, size + 16f, size + 16f, new Color(0, 0, 0, 90));
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float cx = x + c * cell, cy = y + r * cell;
                    bool revealed = (r + c) % 3 != 0;
                    if (!revealed) { DrawMiniCell(ui, "hidden", cx, cy, cell); }
                    else if ((r == 1 && c == 2) || (r == 5 && c == 4)) DrawMiniCell(ui, "flag", cx, cy, cell);
                    else if (r == 3 && c == 5) DrawMiniCell(ui, "question", cx, cy, cell);
                    else if (r == 4 && c == 1) DrawMiniCell(ui, "mine", cx, cy, cell);
                    else
                    {
                        DrawMiniCell(ui, "revealed", cx, cy, cell);
                        int number = ((r * 3 + c * 5) % 5);
                        if (number == 0) number = 8;
                        if ((r + c) % 4 == 0) number = 0;
                        if (number > 0)
                        {
                            Rgba col = pal.Numbers[Math.Min(8, Math.Max(1, number))];
                            ui.Text(number.ToString(CultureInfo.InvariantCulture), cx + cell * 0.5f, cy + cell * 0.25f, ToColor(col), cell >= 34f ? 0.82f : 0.7f, UiTextAlign.Center);
                        }
                    }
                }
            }
            ui.Outline(x, y, size, size, 2f, ToColor(pal.Frame));
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 34f, 18f, 68f, 68f);
            Label(ui, "MINESWEEPER", 114f, 18f, ToColor(pal.Accent), 1.72f, UiTextAlign.Left, false);
            Label(ui, "EVOLUTION", 118f, 60f, ToColor(pal.AccentSoft), 0.88f, UiTextAlign.Left, false);
            Label(ui, "DEDUCE. FLAG. CLEAR.", 424f, 46f, ToColor(pal.MutedText), 0.7f, UiTextAlign.Left, false);
            Label(ui, "F8 " + SampleLocalization.CurrentLanguageName + "   F11", 1242f, 34f, ToColor(pal.MutedText), 0.63f, UiTextAlign.Right, false);

            UiWidgets.Panel(ui, 36f, 108f, 384f, 580f, GetUiTheme(), false, true);
            string[] items =
            {
                "PLAY", "DIFFICULTY", "GAME MODES", "DAILY CHALLENGE", "CUSTOM GAME",
                "STATISTICS", "ACHIEVEMENTS", "RECORDS", "SETTINGS", "EXIT"
            };
            for (int i = 0; i < items.Length; i++)
            {
                bool isPlay = i == 0;
                if (Button(ui, 56f, 124f + i * 48f, 344f, 38f, items[i], isPlay, true, isPlay ? 0.86f : 0.76f))
                {
                    switch (i)
                    {
                        case 0: StartSelectedClassic(); break;
                        case 1: GoToScreen(AppScreen.Difficulty); break;
                        case 2: GoToScreen(AppScreen.GameModes); break;
                        case 3: GoToScreen(AppScreen.Daily); break;
                        case 4: EnterCustomScreen(); break;
                        case 5: GoToScreen(AppScreen.Statistics); break;
                        case 6: GoToScreen(AppScreen.Achievements); break;
                        case 7: GoToScreen(AppScreen.Records); break;
                        case 8: GoToScreen(AppScreen.Settings); break;
                        default: Context?.Exit(); break;
                    }
                }
            }
            if (Button(ui, 56f, 636f, 344f, 36f, "CONTINUE", false, _config.HasContinue, 0.76f) && _config.HasContinue) OpenContinue();

            UiWidgets.Panel(ui, 444f, 108f, 424f, 344f, GetUiTheme(), false, true);
            DifficultyDefinition diff = DifficultyCatalog.Get(_selectedDifficulty);
            Label(ui, "CURRENT DIFFICULTY", 466f, 124f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            Label(ui, diff.Name, 466f, 152f, ToColor(pal.SelectedText), 1.0f, UiTextAlign.Left, false);
            Label(ui, diff.Width + " x " + diff.Height + "  •  " + diff.Mines + " mines  •  " + (diff.Density * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% density", 466f, 184f, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            DrawWrapped(ui, diff.Description, 466f, 212f, 380f, ToColor(pal.MutedText), 0.66f, 3, false);
            PlayerStats overall = _config.Data.Overall;
            ui.Rect(466f, 274f, 380f, 1f, ToColor(pal.Border, 120));
            Label(ui, "PROFILE", 466f, 286f, ToColor(pal.Accent), 0.66f, UiTextAlign.Left, false);
            Label(ui, overall.Wins + " wins  •  " + overall.Losses + " losses  •  " + overall.WinRate.ToString("0.0", CultureInfo.InvariantCulture) + "%", 466f, 312f, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            Label(ui, "Best time  " + (overall.BestTime < 0 ? "--:--" : TimerFormat.Format(overall.BestTime)) + "  •  Streak " + overall.BestStreak, 466f, 338f, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            Label(ui, "Achievements  " + _config.Data.Achievements.Count + " / " + AchievementCatalog.All.Count, 466f, 364f, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            DateTime today = DateTime.UtcNow;
            DailyRecord daily = _config.GetDailyRecord(today, _selectedDifficulty);
            string dailyText = daily == null ? "Not attempted today" : daily.Completed ? "Completed today" + (daily.BestTime >= 0 ? "  •  best " + TimerFormat.Format(daily.BestTime) : string.Empty) : "Attempted " + daily.Attempts + " time(s)";
            Label(ui, "Daily " + SeedService.DailyKey(today) + ": " + dailyText, 466f, 394f, ToColor(daily != null && daily.Completed ? pal.Success : pal.MutedText), 0.66f, UiTextAlign.Left, false);
            Label(ui, "Daily seed  " + SeedService.DailySeed(today, _selectedDifficulty).ToString("X16"), 466f, 420f, ToColor(pal.MutedText), 0.62f, UiTextAlign.Left, false);

            UiWidgets.Panel(ui, 884f, 108f, 360f, 344f, GetUiTheme(), false, true);
            Label(ui, "TODAY'S BOARD", 902f, 122f, ToColor(pal.Accent), 0.66f, UiTextAlign.Left, false);
            DrawDemoBoard(ui, 950f, 154f, 40f);
            Label(ui, "FIRST CLICK ALWAYS SAFE", 902f, 438f, ToColor(pal.MutedText), 0.58f, UiTextAlign.Center, false);

            UiWidgets.Panel(ui, 444f, 468f, 800f, 220f, GetUiTheme(), false, true);
            Label(ui, "HOW TO PLAY", 466f, 482f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            string[] tips =
            {
                "Left click reveals. Right click places a flag, then an optional question mark.",
                "Middle click or double click a revealed number to chord when its flags match.",
                "Keyboard: arrows select, Enter reveals, F flags, Q questions, R restarts, Esc pauses.",
                "H hints (not in Hardcore/Daily), +/- zoom, WASD pan, 0 resets view.",
                "Numbers count mines in the eight surrounding cells. Flags never change real mines.",
                "Optional logical solver reports safe moves or whether guessing may be required."
            };
            for (int i = 0; i < tips.Length; i++) Label(ui, tips[i], 466f, 510f + i * 27f, ToColor(pal.Text), 0.66f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the difficulty using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDifficulty(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DrawMenuHeader(ui, "DIFFICULTY", "Five predefined boards. Choosing a difficulty sets the board used by Play and most modes.");
            IReadOnlyList<DifficultyDefinition> all = DifficultyCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                DifficultyDefinition d = all[i];
                float x = 44f + (i % 2) * 608f;
                float y = 110f + (i / 2) * 118f;
                bool selected = _selectedDifficulty == d.Level;
                if (Card(ui, x, y, 588f, 102f, selected))
                {
                    _selectedDifficulty = d.Level;
                }
                Label(ui, d.Name.ToUpperInvariant(), x + 20f, y + 12f, ToColor(selected ? pal.SelectedText : pal.Accent), 0.9f, UiTextAlign.Left, false);
                Label(ui, d.Width + " x " + d.Height + "  •  " + d.Mines + " mines", x + 20f, y + 42f, ToColor(pal.Text), 0.72f, UiTextAlign.Left, false);
                DrawWrapped(ui, d.Description, x + 20f, y + 66f, 390f, ToColor(pal.MutedText), 0.62f, 2, false);
                PlayerStats stats = _config.Data.Buckets.TryGetValue(ModeRules.BucketKey(GameMode.Classic, d.Level, d.ToConfig()), out PlayerStats st) ? st : null;
                string best = stats != null && stats.BestTime >= 0 ? TimerFormat.Format(stats.BestTime) : "--:--";
                string record = "Best " + best + "   Wins " + (stats != null ? stats.Wins : 0) + "/" + (stats != null ? stats.GamesPlayed : 0);
                Label(ui, record, x + 568f, y + 18f, ToColor(selected ? pal.Accent : pal.MutedText), 0.62f, UiTextAlign.Right, false);
                if (stats != null) UiWidgets.ProgressBar(ui, x + 430f, y + 48f, 138f, 8f, (float)(stats.WinRate / 100.0), ToColor(pal.Accent), GetUiTheme());
            }
            Label(ui, "Time Attack limit: " + DifficultyCatalog.Get(_selectedDifficulty).TimeAttackSeconds + "s  •  Par time: " + DifficultyCatalog.Get(_selectedDifficulty).ParTimeSeconds + "s", 46f, 486f, ToColor(pal.MutedText), 0.68f, UiTextAlign.Left, false);
            DrawDemoBoard(ui, 820f, 486f, 22f);
            if (Button(ui, 46f, 640f, 280f, 40f, "PLAY CLASSIC", true, true, 0.84f)) StartSelectedClassic();
            if (Button(ui, 342f, 640f, 220f, 40f, "BACK", false, true, 0.78f)) GoToScreen(AppScreen.MainMenu);
        }

        /// <summary>
        /// Draws the game modes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameModes(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DrawMenuHeader(ui, "GAME MODES", "Selected difficulty: " + DifficultyCatalog.Get(_selectedDifficulty).Name + ". Daily Challenge and Custom Game live in their own menu entries.");
            GameMode[] modes = { GameMode.Classic, GameMode.TimeAttack, GameMode.Survival, GameMode.Hardcore };
            for (int i = 0; i < modes.Length; i++)
            {
                GameMode mode = modes[i];
                float x = 44f + (i % 2) * 608f;
                float y = 112f + (i / 2) * 250f;
                UiWidgets.Panel(ui, x, y, 588f, 224f, GetUiTheme(), false, true);
                Label(ui, DifficultyCatalog.ModeName(mode).ToUpperInvariant(), x + 20f, y + 14f, ToColor(pal.Accent), 0.94f, UiTextAlign.Left, false);
                DrawWrapped(ui, DifficultyCatalog.ModeDescription(mode), x + 20f, y + 48f, 548f, ToColor(pal.Text), 0.68f, 4, false);
                string detail = ModeDetailText(mode);
                if (!string.IsNullOrEmpty(detail)) Label(ui, detail, x + 20f, y + 148f, ToColor(pal.MutedText), 0.64f, UiTextAlign.Left, false);
                if (Button(ui, x + 20f, y + 174f, 220f, 36f, "START " + DifficultyCatalog.ModeName(mode).ToUpperInvariant(), true, true, 0.66f))
                    StartNewGame(mode, _selectedDifficulty);
            }
            if (Button(ui, 44f, 636f, 240f, 40f, "BACK", false, true, 0.78f)) GoToScreen(AppScreen.MainMenu);
            if (Button(ui, 300f, 636f, 280f, 40f, "CHANGE DIFFICULTY", false, true, 0.72f)) GoToScreen(AppScreen.Difficulty);
            if (Button(ui, 596f, 636f, 250f, 40f, "DAILY CHALLENGE", false, true, 0.72f)) GoToScreen(AppScreen.Daily);
        }

        /// <summary>
        /// Modes the detail text using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private string ModeDetailText(GameMode mode)
        {
            DifficultyDefinition def = DifficultyCatalog.Get(_selectedDifficulty);
            if (mode == GameMode.TimeAttack)
                return "Countdown: " + ModeRules.TimeLimitSeconds(GameMode.TimeAttack, def, 1) + "s  •  Hint penalty: " + _config.Settings.TimeAttackPenaltySeconds + "s";
            if (mode == GameMode.Survival)
                return "Level 1 limit: " + ModeRules.TimeLimitSeconds(GameMode.Survival, def, 1) + "s  •  Each clear grows the board and adds mines";
            if (mode == GameMode.Hardcore)
            {
                BoardConfig cfg = ModeRules.HardcoreConfig(def, false);
                return "Hardcore board: " + cfg.Width + " x " + cfg.Height + " with " + cfg.Mines + " mines  •  No hints, no question marks";
            }
            return "Board: " + def.Width + " x " + def.Height + " with " + def.Mines + " mines  •  No timer";
        }

        /// <summary>
        /// Draws the daily using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDaily(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DateTime now = DateTime.UtcNow;
            string dateKey = SeedService.DailyKey(now);
            ulong seed = SeedService.DailySeed(now, _selectedDifficulty);
            DifficultyDefinition def = DifficultyCatalog.Get(_selectedDifficulty);
            DrawMenuHeader(ui, "DAILY CHALLENGE", "A deterministic UTC date seed. Same date, difficulty and configuration produce the same board for everyone.");
            UiWidgets.Panel(ui, 44f, 112f, 620f, 480f, GetUiTheme(), false, true);
            Label(ui, "TODAY'S CHALLENGE", 66f, 128f, ToColor(pal.Accent), 0.72f, UiTextAlign.Left, false);
            Label(ui, dateKey, 66f, 166f, ToColor(pal.SelectedText), 1.5f, UiTextAlign.Left, false);
            Label(ui, "UTC date seed  " + seed.ToString("X16"), 66f, 214f, ToColor(pal.Text), 0.74f, UiTextAlign.Left, false);
            Label(ui, "Configuration: " + def.Name + "  •  " + def.Width + " x " + def.Height + "  •  " + def.Mines + " mines", 66f, 246f, ToColor(pal.Text), 0.7f, UiTextAlign.Left, false);
            Label(ui, "Rules: safe first click, flags allowed, hints disabled. Deterministic mine layout.", 66f, 276f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, false);
            DailyRecord record = _config.GetDailyRecord(now, _selectedDifficulty);
            ui.Rect(66f, 312f, 576f, 1f, ToColor(pal.Border, 140));
            Label(ui, "YOUR RESULT FOR THIS DATE", 66f, 326f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            if (record == null) Label(ui, "No attempt recorded yet.", 66f, 358f, ToColor(pal.MutedText), 0.72f, UiTextAlign.Left, false);
            else
            {
                Label(ui, (record.Completed ? "Completed" : "Not completed") + "  •  Attempts: " + record.Attempts, 66f, 358f, ToColor(record.Completed ? pal.Success : pal.Warning), 0.76f, UiTextAlign.Left, false);
                Label(ui, "Best time: " + (record.BestTime >= 0 ? TimerFormat.Format(record.BestTime) : "--:--"), 66f, 390f, ToColor(pal.Text), 0.72f, UiTextAlign.Left, false);
                Label(ui, "Recorded seed: " + record.Seed.ToString("X16"), 66f, 420f, ToColor(pal.MutedText), 0.64f, UiTextAlign.Left, false);
            }
            Label(ui, "Change the difficulty for today:", 66f, 470f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, false);
            for (int i = 0; i < DifficultyCatalog.All.Count; i++)
            {
                DifficultyDefinition option = DifficultyCatalog.All[i];
                if (Button(ui, 66f + i * 113f, 498f, 106f, 34f, option.ShortName, _selectedDifficulty == option.Level, true, 0.62f))
                    _selectedDifficulty = option.Level;
            }
            if (Button(ui, 66f, 540f, 260f, 40f, "START DAILY CHALLENGE", true, true, 0.74f)) StartDaily();
            if (Button(ui, 344f, 540f, 180f, 40f, "BACK", false, true, 0.76f)) GoToScreen(AppScreen.MainMenu);
            UiWidgets.Panel(ui, 684f, 112f, 552f, 480f, GetUiTheme(), false, true);
            Label(ui, "DAILY HISTORY", 706f, 128f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            List<DailyRecord> records = _config.Data.Daily.Values.OrderByDescending(d => d.DateKey, StringComparer.Ordinal).Take(8).ToList();
            if (records.Count == 0) DrawWrapped(ui, "No daily records yet. Finish or lose a Daily Challenge and the attempt is stored here.", 706f, 164f, 500f, ToColor(pal.MutedText), 0.7f, 3, false);
            for (int i = 0; i < records.Count; i++)
            {
                DailyRecord dr = records[i];
                float y = 162f + i * 42f;
                Label(ui, dr.DateKey + "  •  " + DifficultyCatalog.Name(dr.Difficulty), 706f, y, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
                Label(ui, (dr.Completed ? "Completed" : "Failed") + "  •  " + dr.Attempts + " attempt" + (dr.Attempts == 1 ? "" : "s") + (dr.BestTime >= 0 ? "  •  best " + TimerFormat.Format(dr.BestTime) : ""), 706f, y + 20f, ToColor(dr.Completed ? pal.Success : pal.Warning), 0.62f, UiTextAlign.Left, false);
            }
        }

        /// <summary>
        /// Draws the custom using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCustom(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            ClampCustomValuesSilently();
            DrawMenuHeader(ui, "CUSTOM GAME", "Design your own board. First-click cell protection is always on; everything else is configurable.");
            UiWidgets.Panel(ui, 44f, 108f, 600f, 584f, GetUiTheme(), false, true);
            Label(ui, "BOARD SIZE AND MINES", 66f, 124f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            if (Button(ui, 66f, 154f, 38f, 34f, "-", false, _customWidth > 4, 0.8f, false, false)) { _customWidth--; _customMines = Math.Min(_customMines, _customWidth * _customHeight - 1); }
            Label(ui, "Width  " + _customWidth, 116f, 162f, ToColor(pal.Text), 0.76f, UiTextAlign.Left, false);
            if (Button(ui, 252f, 154f, 38f, 34f, "+", false, _customWidth < 40, 0.8f, false, false)) _customWidth++;
            if (Button(ui, 320f, 154f, 38f, 34f, "-", false, _customHeight > 4, 0.8f, false, false)) { _customHeight--; _customMines = Math.Min(_customMines, _customWidth * _customHeight - 1); }
            Label(ui, "Height  " + _customHeight, 370f, 162f, ToColor(pal.Text), 0.76f, UiTextAlign.Left, false);
            if (Button(ui, 506f, 154f, 38f, 34f, "+", false, _customHeight < 30, 0.8f, false, false)) _customHeight++;
            if (Button(ui, 66f, 200f, 38f, 34f, "-", false, _customMines > 1, 0.8f, false, false)) _customMines--;
            Label(ui, "Mines  " + _customMines, 116f, 208f, ToColor(pal.Text), 0.76f, UiTextAlign.Left, false);
            if (Button(ui, 252f, 200f, 38f, 34f, "+", false, _customMines < _customWidth * _customHeight - 1, 0.8f, false, false)) _customMines++;
            Label(ui, "Density  " + ((double)_customMines / (_customWidth * _customHeight) * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%  •  " + (_customWidth * _customHeight) + " cells", 320f, 208f, ToColor(pal.MutedText), 0.68f, UiTextAlign.Left, false);
            Label(ui, "First-click cell protection: ALWAYS ON", 66f, 252f, ToColor(pal.Success), 0.68f, UiTextAlign.Left, false);
            DrawToggle(ui, 66f, 282f, 268f, 32f, "Protect all 8 neighbours", _customProtectNeighbors, () => _customProtectNeighbors = !_customProtectNeighbors);
            DrawToggle(ui, 346f, 282f, 268f, 32f, "Question marks allowed", _customQuestions, () => _customQuestions = !_customQuestions);
            DrawToggle(ui, 66f, 324f, 548f, 32f, "No-guess generation (bounded attempts, verified by solver)", _customNoGuessing, () => _customNoGuessing = !_customNoGuessing);
            Label(ui, "Seed: " + _customSeed.ToString("X16"), 66f, 380f, ToColor(pal.Text), 0.72f, UiTextAlign.Left, false);
            if (Button(ui, 376f, 370f, 238f, 34f, "NEW SEED", false, true, 0.7f)) _customSeed = SeedService.NewSeed();
            DrawWrapped(ui, "A fixed seed recreates the same board. No-guess generation tries up to " + ModeRules.MaxNoGuessAttempts + " candidates; if none is proven solvable the game says so and uses a normal layout.", 66f, 420f, 548f, ToColor(pal.MutedText), 0.66f, 4, false);
            BoardConfig preview = BuildCustomConfig();
            string validity = preview.Validate(out string error) ? "Configuration valid: " + preview.Signature + "." : "Invalid configuration: " + error;
            Label(ui, validity, 66f, 520f, ToColor(preview.Validate(out _) ? pal.Success : pal.Danger), 0.68f, UiTextAlign.Left, false);
            if (Button(ui, 66f, 560f, 280f, 42f, "START CUSTOM GAME", true, true, 0.8f)) StartCustom();
            if (Button(ui, 362f, 560f, 180f, 42f, "BACK", false, true, 0.76f)) GoToScreen(AppScreen.MainMenu);

            UiWidgets.Panel(ui, 664f, 108f, 572f, 584f, GetUiTheme(), false, true);
            Label(ui, "LIVE PREVIEW", 686f, 124f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            DrawPreviewBoard(ui, 686f, 162f, 528f, 330f, preview);
            Label(ui, preview.Width + " x " + preview.Height + "  •  " + preview.Mines + " mines  •  " + ((double)preview.Mines / preview.CellCount * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%", 686f, 514f, ToColor(pal.Text), 0.74f, UiTextAlign.Left, false);
            DrawWrapped(ui, "Custom rules: safe first click, " + (preview.ProtectNeighbors ? "neighbourhood protected when capacity allows" : "only the clicked cell protected") +
                        ", " + (preview.AllowQuestionMarks ? "question marks enabled" : "flags only") + ", " + (preview.NoGuessing ? "bounded no-guess generation" : "standard random generation") + ".", 686f, 548f, 520f, ToColor(pal.MutedText), 0.66f, 3, false);
        }

        /// <summary>
        /// Clamps the custom values silently
        /// </summary>
        private void ClampCustomValuesSilently()
        {
            _customWidth = Math.Max(4, Math.Min(40, _customWidth));
            _customHeight = Math.Max(4, Math.Min(30, _customHeight));
            int max = Math.Max(1, _customWidth * _customHeight - 1);
            _customMines = Math.Max(1, Math.Min(max, _customMines));
        }

        /// <summary>
        /// Draws the preview board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="cfg">The cfg</param>
        private void DrawPreviewBoard(UiBatch ui, float x, float y, float w, float h, BoardConfig cfg)
        {
            MinesweeperPalette pal = Pal;
            float cell = Math.Max(4f, Math.Min(w / cfg.Width, h / cfg.Height));
            float bw = cell * cfg.Width, bh = cell * cfg.Height;
            float sx = x + (w - bw) * 0.5f, sy = y + (h - bh) * 0.5f;
            ui.Rect(x, y, w, h, ToColor(pal.Panel, 170));
            if (cell >= 10f)
            {
                DeterministicRandom rng = new DeterministicRandom(_customSeed ^ 0xD1B54A32D192ED03UL);
                for (int r = 0; r < cfg.Height; r++)
                {
                    for (int c = 0; c < cfg.Width; c++)
                    {
                        float cx = sx + c * cell, cy = sy + r * cell;
                        int roll = rng.NextInt(10);
                        string state = roll == 0 ? "flagged" : roll == 1 ? "question" : "hidden";
                        if (state == "hidden") DrawMiniCell(ui, "hidden", cx, cy, cell);
                        else if (state == "flagged") DrawMiniCell(ui, "flag", cx, cy, cell);
                        else DrawMiniCell(ui, "question", cx, cy, cell);
                    }
                }
                ui.Outline(sx, sy, bw, bh, 1.5f, ToColor(pal.Frame));
            }
            else Label(ui, "Board too large for a live preview (" + cfg.Signature + ")", x + 12f, y + h * 0.5f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the statistics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatistics(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DrawMenuHeader(ui, "STATISTICS", "Detailed records per mode and difficulty. Averages and win rates are computed from saved games.");
            PlayerStats overall = _config.Data.Overall;
            UiWidgets.Panel(ui, 40f, 104f, 1200f, 140f, GetUiTheme(), false, true);
            DrawMetricCard(ui, "GAMES", overall.GamesPlayed.ToString(CultureInfo.InvariantCulture), 62f, 122f, 150f);
            DrawMetricCard(ui, "WINS", overall.Wins.ToString(CultureInfo.InvariantCulture), 220f, 122f, 150f);
            DrawMetricCard(ui, "LOSSES", overall.Losses.ToString(CultureInfo.InvariantCulture), 378f, 122f, 150f);
            DrawMetricCard(ui, "WIN RATE", overall.WinRate.ToString("0.0", CultureInfo.InvariantCulture) + "%", 536f, 122f, 170f);
            DrawMetricCard(ui, "BEST TIME", overall.BestTime < 0 ? "--:--" : TimerFormat.Format(overall.BestTime), 720f, 122f, 170f);
            DrawMetricCard(ui, "BEST STREAK", overall.BestStreak.ToString(CultureInfo.InvariantCulture), 900f, 122f, 150f);
            DrawMetricCard(ui, "PERFECT", overall.PerfectGames.ToString(CultureInfo.InvariantCulture), 1060f, 122f, 150f);
            UiWidgets.ProgressBar(ui, 62f, 206f, 1150f, 14f, (float)(overall.WinRate / 100.0), ToColor(pal.Accent), GetUiTheme());
            Label(ui, "Flags placed " + overall.FlagsPlaced + "  •  Mistakes " + overall.Mistakes + "  •  Total time " + FormatDuration(overall.TotalTime) + "  •  Best Survival level " + overall.BestSurvivalLevel, 62f, 224f, ToColor(pal.MutedText), 0.62f, UiTextAlign.Left, false);

            UiWidgets.Panel(ui, 40f, 258f, 1200f, 408f, GetUiTheme(), false, true);
            Label(ui, "BREAKDOWN BY MODE / DIFFICULTY", 62f, 272f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            string[] columns = { "MODE / DIFFICULTY", "PLAYED", "WINS", "LOSSES", "WIN%", "BEST", "AVG", "STREAK", "MINES", "FLAGS", "MISTAKES", "PERFECT" };
            float[] xs = { 62f, 432f, 502f, 562f, 622f, 686f, 762f, 838f, 902f, 962f, 1026f, 1106f };
            for (int c = 0; c < columns.Length; c++) Label(ui, columns[c], xs[c], 302f, ToColor(pal.MutedText), 0.6f, c == 0 ? UiTextAlign.Left : UiTextAlign.Left, false);
            List<KeyValuePair<string, PlayerStats>> buckets = _config.Data.Buckets.OrderBy(b => ModeRules.BucketLabel(b.Key), StringComparer.OrdinalIgnoreCase).ToList();
            int perPage = 9;
            int pages = Math.Max(1, (buckets.Count + perPage - 1) / perPage);
            _statsPage = Math.Max(0, Math.Min(pages - 1, _statsPage));
            if (buckets.Count == 0)
                Label(ui, "No games recorded yet. Play any mode to populate the tables and graphs.", 62f, 344f, ToColor(pal.MutedText), 0.72f, UiTextAlign.Left, true);
            for (int i = 0; i < perPage; i++)
            {
                int index = _statsPage * perPage + i;
                if (index >= buckets.Count) break;
                KeyValuePair<string, PlayerStats> pair = buckets[index];
                PlayerStats st = pair.Value;
                float y = 332f + i * 31f;
                if ((i & 1) == 0) ui.Rect(54f, y - 3f, 1168f, 28f, new Color(255, 255, 255, 10));
                Label(ui, ModeRules.BucketLabel(pair.Key), xs[0], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.GamesPlayed.ToString(CultureInfo.InvariantCulture), xs[1], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.Wins.ToString(CultureInfo.InvariantCulture), xs[2], y, ToColor(pal.Success), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.Losses.ToString(CultureInfo.InvariantCulture), xs[3], y, ToColor(pal.Danger), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.WinRate.ToString("0", CultureInfo.InvariantCulture) + "%", xs[4], y, ToColor(pal.Accent), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.BestTime < 0 ? "--:--" : TimerFormat.Format(st.BestTime), xs[5], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.AverageTime <= 0 ? "--:--" : TimerFormat.Format(st.AverageTime), xs[6], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.BestStreak.ToString(CultureInfo.InvariantCulture), xs[7], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.MaxMinesIdentified.ToString(CultureInfo.InvariantCulture), xs[8], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.FlagsPlaced.ToString(CultureInfo.InvariantCulture), xs[9], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.Mistakes.ToString(CultureInfo.InvariantCulture), xs[10], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
                Label(ui, st.PerfectGames.ToString(CultureInfo.InvariantCulture), xs[11], y, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
            }
            if (Button(ui, 870f, 622f, 120f, 32f, "< PREV", false, _statsPage > 0, 0.64f)) _statsPage--;
            Label(ui, "Page " + (_statsPage + 1) + " / " + pages + "  •  " + buckets.Count + " buckets", 1010f, 630f, ToColor(pal.MutedText), 0.62f, UiTextAlign.Center, false);
            if (Button(ui, 1120f, 622f, 100f, 32f, "NEXT >", false, _statsPage < pages - 1, 0.64f)) _statsPage++;
            if (Button(ui, 44f, 672f, 170f, 34f, "BACK", false, true, 0.72f)) GoToScreen(AppScreen.MainMenu);
        }

        /// <summary>
        /// Draws the metric card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        private void DrawMetricCard(UiBatch ui, string label, string value, float x, float y, float w)
        {
            MinesweeperPalette pal = Pal;
            UiWidgets.Panel(ui, x, y, w, 70f, GetUiTheme(), false, false);
            Label(ui, label, x + 12f, y + 8f, ToColor(pal.MutedText), 0.58f, UiTextAlign.Left, false);
            Label(ui, value, x + 12f, y + 30f, ToColor(pal.SelectedText), 0.96f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Formats the duration using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatDuration(double seconds)
        {
            if (seconds < 60) return ((int)seconds) + "s";
            int total = (int)seconds;
            int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
            return h > 0 ? h + "h " + m + "m" : m + "m " + s + "s";
        }

        /// <summary>
        /// Draws the achievements using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAchievements(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DrawMenuHeader(ui, "ACHIEVEMENTS", _config.Data.Achievements.Count + " / " + AchievementCatalog.All.Count + " unlocked from real recorded outcomes.");
            IReadOnlyList<AchievementDefinition> all = AchievementCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                AchievementDefinition def = all[i];
                bool unlocked = _config.Data.Achievements.Contains(def.Id);
                float x = 44f + (i % 2) * 608f;
                float y = 112f + (i / 2) * 110f;
                UiWidgets.Panel(ui, x, y, 588f, 96f, GetUiTheme(), unlocked, false);
                Image icon = GetImage("Icons/icon_trophy.bmp");
                if (icon != null) ui.Image(icon, x + 16f, y + 22f, 48f, 48f, new Color(255, 255, 255, unlocked ? 255 : 80));
                Label(ui, def.Title, x + 78f, y + 14f, ToColor(unlocked ? pal.Accent : pal.MutedText), 0.82f, UiTextAlign.Left, false);
                DrawWrapped(ui, def.Description, x + 78f, y + 42f, 380f, ToColor(unlocked ? pal.Text : pal.MutedText), 0.64f, 2, false);
                Label(ui, unlocked ? "UNLOCKED" : "LOCKED", x + 562f, y + 20f, ToColor(unlocked ? pal.Success : pal.MutedText), 0.62f, UiTextAlign.Right, false);
            }
            if (Button(ui, 44f, 672f, 180f, 34f, "BACK", false, true, 0.72f)) GoToScreen(AppScreen.MainMenu);
        }

        /// <summary>
        /// Draws the records using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRecords(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            DrawMenuHeader(ui, "RECORDS", "Local leaderboard, recent game history and completed daily challenges, all stored on this device.");
            UiWidgets.Panel(ui, 40f, 104f, 590f, 382f, GetUiTheme(), false, true);
            Label(ui, "LOCAL LEADERBOARD (FASTEST WINS)", 60f, 118f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            List<ScoreEntry> scores = _config.Data.Leaderboard.Take(11).ToList();
            if (scores.Count == 0) Label(ui, "No wins recorded yet.", 60f, 156f, ToColor(pal.MutedText), 0.7f, UiTextAlign.Left, true);
            for (int i = 0; i < scores.Count && i < 11; i++)
            {
                ScoreEntry r = scores[i];
                float y = 148f + i * 29f;
                if (i == 10) break;
                if ((i & 1) == 0) ui.Rect(52f, y - 3f, 566f, 27f, new Color(255, 255, 255, 10));
                Label(ui, (i + 1).ToString("00", CultureInfo.InvariantCulture), 60f, y, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
                Label(ui, TimerFormat.Format(r.TimeSeconds), 106f, y, ToColor(pal.SelectedText), 0.72f, UiTextAlign.Left, false);
                Label(ui, DifficultyCatalog.ModeName(r.Mode) + " / " + (r.Difficulty == DifficultyLevel.Custom ? "Custom" : DifficultyCatalog.Name(r.Difficulty)), 196f, y, ToColor(pal.Text), 0.62f, UiTextAlign.Left, false);
                Label(ui, r.BoardLabel + "  •  " + r.DateUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (r.HintsUsed > 0 ? "  •  " + r.HintsUsed + " hints" : ""), 426f, y, ToColor(pal.MutedText), 0.58f, UiTextAlign.Left, false);
            }

            UiWidgets.Panel(ui, 650f, 104f, 590f, 382f, GetUiTheme(), false, true);
            Label(ui, "RECENT GAME HISTORY", 670f, 118f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            List<HistoryEntry> history = _config.Data.History.AsEnumerable().Reverse().Take(11).ToList();
            if (history.Count == 0) Label(ui, "No games finished yet.", 670f, 156f, ToColor(pal.MutedText), 0.7f, UiTextAlign.Left, true);
            for (int i = 0; i < history.Count && i < 10; i++)
            {
                HistoryEntry h = history[i];
                float y = 148f + i * 31f;
                if ((i & 1) == 0) ui.Rect(662f, y - 3f, 566f, 28f, new Color(255, 255, 255, 10));
                Rgba resultColor = h.Won ? pal.Success : pal.Danger;
                Label(ui, h.Won ? "WIN " : "LOSS", 670f, y, ToColor(resultColor), 0.66f, UiTextAlign.Left, false);
                Label(ui, TimerFormat.Format(h.TimeSeconds), 742f, y, ToColor(pal.SelectedText), 0.68f, UiTextAlign.Left, false);
                Label(ui, DifficultyCatalog.ModeName(h.Mode) + " / " + (h.Difficulty == DifficultyLevel.Custom ? "Custom" : DifficultyCatalog.Name(h.Difficulty)), 824f, y, ToColor(pal.Text), 0.6f, UiTextAlign.Left, false);
                Label(ui, h.BoardLabel + "  •  " + h.DateUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture) + (h.Mode == GameMode.Survival ? "  •  lvl " + h.SurvivalLevel : string.Empty), 1016f, y, ToColor(pal.MutedText), 0.56f, UiTextAlign.Left, false);
            }

            UiWidgets.Panel(ui, 40f, 498f, 1200f, 150f, GetUiTheme(), false, true);
            Label(ui, "DAILY CHALLENGE RECORDS", 60f, 512f, ToColor(pal.Accent), 0.68f, UiTextAlign.Left, false);
            List<DailyRecord> daily = _config.Data.Daily.Values.OrderByDescending(d => d.DateKey, StringComparer.Ordinal).ThenBy(d => (int)d.Difficulty).Take(7).ToList();
            if (daily.Count == 0) Label(ui, "No daily attempts recorded yet.", 60f, 548f, ToColor(pal.MutedText), 0.68f, UiTextAlign.Left, true);
            for (int i = 0; i < daily.Count; i++)
            {
                DailyRecord r = daily[i];
                float x = 60f + (i % 2) * 584f;
                float y = 544f + (i / 2) * 26f;
                Label(ui, r.DateKey + "  " + DifficultyCatalog.Name(r.Difficulty) + "  " + (r.Completed ? "Completed" : "Failed") + "  •  " + r.Attempts + " attempt" + (r.Attempts == 1 ? "" : "s") + (r.BestTime >= 0 ? "  •  " + TimerFormat.Format(r.BestTime) : ""), x, y, ToColor(r.Completed ? pal.Success : pal.Warning), 0.62f, UiTextAlign.Left, false);
            }
            Label(ui, "History keeps the latest 100 games. Leaderboard keeps the 50 fastest wins.", 60f, 726f - 90f, ToColor(pal.MutedText), 0.6f, UiTextAlign.Left, false);
            if (Button(ui, 44f, 668f, 180f, 34f, "BACK", false, true, 0.72f)) GoToScreen(AppScreen.MainMenu);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            MinesweeperSettings s = _config.Settings;
            DrawMenuHeader(ui, "SETTINGS", "Themes, audio, accessibility, controls and persistence preferences.");
            UiWidgets.Panel(ui, 40f, 106f, 592f, 584f, GetUiTheme(), false, true);
            Label(ui, "VISUAL THEME & AUDIO", 62f, 120f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            if (Button(ui, 62f, 148f, 44f, 36f, "<", false, true, 0.82f, false, false)) s.Theme = BoardThemes.Previous(s.Theme);
            Label(ui, pal.Name, 122f, 156f, ToColor(pal.SelectedText), 0.92f, UiTextAlign.Left, false);
            if (Button(ui, 562f, 148f, 44f, 36f, ">", false, true, 0.82f, false, false)) s.Theme = BoardThemes.Next(s.Theme);
            DrawThemePreview(ui, 62f, 196f, 548f, 92f);
            DrawWrapped(ui, pal.Description, 62f, 298f, 548f, ToColor(pal.MutedText), 0.64f, 2, false);
            Label(ui, "CELL SIZE", 62f, 338f, ToColor(pal.MutedText), 0.64f, UiTextAlign.Left, false);
            if (Button(ui, 62f, 362f, 172f, 34f, "COMPACT", s.CellSize == CellSizeOption.Compact, true, 0.68f)) s.CellSize = CellSizeOption.Compact;
            if (Button(ui, 250f, 362f, 172f, 34f, "NORMAL", s.CellSize == CellSizeOption.Normal, true, 0.68f)) s.CellSize = CellSizeOption.Normal;
            if (Button(ui, 438f, 362f, 172f, 34f, "LARGE", s.CellSize == CellSizeOption.Large, true, 0.68f)) s.CellSize = CellSizeOption.Large;
            DrawVolumeSlider(ui, 62f, 412f, 494f, "Music volume", s.MusicVolume, 1);
            DrawVolumeSlider(ui, 62f, 468f, 494f, "Effects volume", s.SfxVolume, 2);
            DrawToggle(ui, 62f, 520f, 268f, 32f, "Board animations", s.Animations, () => s.Animations = !s.Animations);
            DrawToggle(ui, 342f, 520f, 268f, 32f, "Particles", s.Particles, () => s.Particles = !s.Particles);
            DrawToggle(ui, 62f, 560f, 268f, 32f, "Reduce motion", s.ReducedMotion, () => s.ReducedMotion = !s.ReducedMotion);
            DrawToggle(ui, 342f, 560f, 268f, 32f, "Interaction sounds", s.InteractionSounds, () => s.InteractionSounds = !s.InteractionSounds);
            DrawWrapped(ui, "High Contrast theme maximizes digit contrast and adds bold symbols. Reduced motion disables animations and particles while preserving all rules.", 62f, 608f, 548f, ToColor(pal.MutedText), 0.64f, 3, false);

            UiWidgets.Panel(ui, 648f, 106f, 592f, 584f, GetUiTheme(), false, true);
            Label(ui, "CONTROLS & ACCESSIBILITY", 670f, 120f, ToColor(pal.Accent), 0.7f, UiTextAlign.Left, false);
            DrawToggle(ui, 670f, 150f, 268f, 32f, "Confirm restart", s.ConfirmRestart, () => s.ConfirmRestart = !s.ConfirmRestart);
            DrawToggle(ui, 950f, 150f, 268f, 32f, "Question marks", s.QuestionMarksEnabled, () => s.QuestionMarksEnabled = !s.QuestionMarksEnabled);
            DrawToggle(ui, 670f, 190f, 268f, 32f, "Keyboard cursor", s.KeyboardCursor, () => s.KeyboardCursor = !s.KeyboardCursor);
            DrawToggle(ui, 950f, 190f, 268f, 32f, "Swap mouse buttons", s.LeftHandedMouse, () => s.LeftHandedMouse = !s.LeftHandedMouse);
            DrawToggle(ui, 670f, 230f, 268f, 32f, "No-guess by default", s.NoGuessing, () => s.NoGuessing = !s.NoGuessing);
            DrawToggle(ui, 950f, 230f, 268f, 32f, "Solver status", s.ShowSolverStatus, () => s.ShowSolverStatus = !s.ShowSolverStatus);
            Label(ui, "Time Attack hint penalty", 670f, 286f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, false);
            if (Button(ui, 890f, 278f, 34f, 30f, "-", false, s.TimeAttackPenaltySeconds > 0, 0.8f, false, false)) s.TimeAttackPenaltySeconds = Math.Max(0, s.TimeAttackPenaltySeconds - 1);
            Label(ui, s.TimeAttackPenaltySeconds + "s", 938f, 286f, ToColor(pal.SelectedText), 0.76f, UiTextAlign.Center, false);
            if (Button(ui, 976f, 278f, 34f, 30f, "+", false, s.TimeAttackPenaltySeconds < 60, 0.8f, false, false)) s.TimeAttackPenaltySeconds = Math.Min(60, s.TimeAttackPenaltySeconds + 1);
            Label(ui, "Language: " + SampleLocalization.CurrentLanguageName + "  (F8 to change)", 670f, 328f, ToColor(pal.AccentSoft), 0.68f, UiTextAlign.Left, false);
            Label(ui, "MOUSE", 670f, 370f, ToColor(pal.Accent), 0.66f, UiTextAlign.Left, false);
            string[] mouse =
            {
                "Left click: reveal a hidden cell.",
                "Right click: flag, then question mark when enabled, then clear.",
                "Middle click or double click: chord a revealed number.",
                "Wheel: zoom the board when the pointer is over it."
            };
            for (int i = 0; i < mouse.Length; i++) Label(ui, mouse[i], 670f, 396f + i * 25f, ToColor(pal.Text), 0.66f, UiTextAlign.Left, false);
            Label(ui, "KEYBOARD", 670f, 508f, ToColor(pal.Accent), 0.66f, UiTextAlign.Left, false);
            string[] keys = { "Arrows select  •  Enter/Space reveal", "F flag  •  Q question  •  H hint  •  R restart", "Esc pause  •  +/- zoom  •  WASD pan  •  0 reset", "F8 language  •  F11 fullscreen" };
            for (int i = 0; i < keys.Length; i++) Label(ui, keys[i], 670f, 534f + i * 25f, ToColor(pal.Text), 0.66f, UiTextAlign.Left, false);
            if (Button(ui, 670f, 642f, 260f, 34f, "RESTORE DEFAULTS", false, true, 0.68f))
            {
                _config.Data.Settings = new MinesweeperSettings();
                Toast("Default settings restored.");
            }
            if (Button(ui, 946f, 642f, 272f, 34f, "SAVE & BACK", true, true, 0.76f)) { _config.Save(); GoToScreen(AppScreen.MainMenu); }
            if (Button(ui, 44f, 696f - 28f, 150f, 30f, "BACK", false, true, 0.66f)) { _config.Save(); GoToScreen(AppScreen.MainMenu); }
        }

        /// <summary>
        /// Draws the theme preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawThemePreview(UiBatch ui, float x, float y, float w, float h)
        {
            MinesweeperPalette pal = Pal;
            float cell = Math.Min(h / 2f, w / 8f);
            float totalW = cell * 8f;
            float ox = x + (w - totalW) * 0.5f;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    float cx = ox + c * cell, cy = y + r * cell;
                    if (r == 0)
                    {
                        if (c == 6) DrawMiniCell(ui, "flag", cx, cy, cell);
                        else if (c == 7) DrawMiniCell(ui, "question", cx, cy, cell);
                        else DrawMiniCell(ui, "hidden", cx, cy, cell);
                    }
                    else
                    {
                        int number = c + 1;
                        DrawMiniCell(ui, "revealed", cx, cy, cell);
                        ui.Text(number.ToString(CultureInfo.InvariantCulture), cx + cell * 0.5f, cy + cell * 0.18f, ToColor(pal.Numbers[number]), cell >= 38f ? 0.94f : 0.72f, UiTextAlign.Center);
                    }
                }
            }
            ui.Outline(ox, y, totalW, cell * 2f, 2f, ToColor(pal.Frame));
        }

        /// <summary>
        /// Draws the volume slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="dragKind">The drag kind</param>
        private void DrawVolumeSlider(UiBatch ui, float x, float y, float w, string label, int value, int dragKind)
        {
            MinesweeperPalette pal = Pal;
            Label(ui, label, x, y, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            Label(ui, value + "%", x + w, y, ToColor(pal.Accent), 0.68f, UiTextAlign.Right, false);
            float trackY = y + 28f;
            ui.Rect(x, trackY, w, 12f, ToColor(pal.BackgroundBottom));
            float fraction = Math.Max(0f, Math.Min(1f, value / 100f));
            ui.Rect(x + 1f, trackY + 1f, Math.Max(3f, (w - 2f) * fraction), 10f, ToColor(dragKind == 1 ? pal.AccentSoft : pal.Accent));
            ui.Rect(x + (w - 10f) * fraction, trackY - 3f, 10f, 18f, ToColor(pal.SelectedText));
            if ((_leftPressed || _leftDown) && Hover(x, trackY - 8f, w, 28f))
            {
                _volumeDrag = dragKind;
                _volumeX = x; _volumeW = w;
                int v = (int)Math.Round(Math.Max(0f, Math.Min(1f, (_mouseX - x) / w)) * 100f);
                if (dragKind == 1) _config.Settings.MusicVolume = v; else _config.Settings.SfxVolume = v;
                _leftPressed = false;
            }
            if (Button(ui, x + w + 10f, y - 2f, 28f, 26f, "-", false, true, 0.72f, false, false))
            {
                if (dragKind == 1) _config.Settings.MusicVolume = Math.Max(0, _config.Settings.MusicVolume - 5);
                else _config.Settings.SfxVolume = Math.Max(0, _config.Settings.SfxVolume - 5);
            }
            if (Button(ui, x + w + 42f, y - 2f, 28f, 26f, "+", false, true, 0.72f, false, false))
            {
                if (dragKind == 1) _config.Settings.MusicVolume = Math.Min(100, _config.Settings.MusicVolume + 5);
                else _config.Settings.SfxVolume = Math.Min(100, _config.Settings.SfxVolume + 5);
            }
        }

        /// <summary>
        /// Draws the toggle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="toggle">The toggle</param>
        private void DrawToggle(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, T(label), on, hover, GetUiTheme(), 0.66f);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_click.wav", 0.5f, true);
                toggle?.Invoke();
            }
        }
    }
}
