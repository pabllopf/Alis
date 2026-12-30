// --------------------------------------------------------------------------
//  File:TetrisDirector.Render.cs
//  Alis: TETRIS BLOCK MASTER - menus, mode select, challenges, records, statistics, achievements and settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris director class
    /// </summary>
    public sealed partial class TetrisDirector
    {
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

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
        private void DrawWrapped(UiBatch ui, string text, float x, float y, float maxWidth, Color color, float scale, int maxLines)
        {
            string[] words = (text ?? string.Empty).Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string current = string.Empty;
            int lines = 0;
            float lineHeight = 15.5f * Math.Max(0.62f, scale) / 0.72f;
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
        /// <returns>The bool</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true,
            float scale = 0.74f, bool force = false)
        {
            bool clickable = force || !_blockUiInput;
            bool hover = clickable && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.62f, scale), enabled && clickable);
            if (enabled && hover && _leftPressed && clickable)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.55f);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Toggles the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="toggle">The toggle</param>
        /// <param name="force">The force</param>
        /// <returns>The bool</returns>
        private bool ToggleRow(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle, bool force = false)
        {
            bool clickable = force || !_blockUiInput;
            bool hover = clickable && Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, 0.67f);
            if (clickable && hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.5f);
                toggle?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Steps the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="minus">The minus</param>
        /// <param name="plus">The plus</param>
        /// <param name="force">The force</param>
        /// <returns>The changed</returns>
        private bool StepRow(UiBatch ui, float x, float y, float w, float h, string label, string value, Action minus, Action plus, bool force = false)
        {
            ui.Text(label, x + 4f, y + 8f, Col(Palette.Text), 0.7f);
            float buttonSize = h;
            float minusX = x + w - 246f;
            float plusX = x + w - buttonSize;
            bool changed = false;
            if (Button(ui, minusX, y, buttonSize, buttonSize, "<", false, true, 0.76f, force)) { minus?.Invoke(); changed = true; }
            ui.Text(value ?? string.Empty, minusX + buttonSize, y + 8f, Col(Palette.Accent), 0.7f, UiTextAlign.Center);
            if (Button(ui, plusX, y, buttonSize, buttonSize, ">", false, true, 0.76f, force)) { plus?.Invoke(); changed = true; }
            return changed;
        }

        /// <summary>
        /// Draws the slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="valueText">The value text</param>
        /// <param name="force">The force</param>
        private void DrawSlider(UiBatch ui, int id, float x, float y, float w, string label, double value, double min, double max, string valueText, bool force = false)
        {
            ui.Text(label, x, y, Col(Palette.Text), 0.69f);
            ui.Text(valueText, x + w, y, Col(Palette.Accent), 0.69f, UiTextAlign.Right);
            float trackY = y + 27f;
            ui.Rect(x, trackY, w, 13f, Col(Palette.Track));
            float fraction = max > min ? (float)Math.Max(0.0, Math.Min(1.0, (value - min) / (max - min))) : 0f;
            ui.Rect(x + 1f, trackY + 1f, Math.Max(3f, (w - 2f) * fraction), 11f, Col(Palette.AccentSoft));
            ui.Rect(x + (w - 10f) * fraction, trackY - 3f, 10f, 19f, Col(Palette.Text));
            bool clickable = force || !_blockUiInput;
            float hitY = trackY - 9f;
            bool hover = clickable && Hover(x, hitY, w, 30f);
            if (hover) ui.Outline(x - 2f, hitY, w + 4f, 30f, 1f, Col(Palette.BorderBright));
            if (clickable && _leftPressed && Hover(x, hitY, w, 30f))
            {
                _sliderId = id;
                _sliderX = x; _sliderW = w; _sliderMin = min; _sliderMax = max;
                double clicked = min + (max - min) * Math.Max(0.0, Math.Min(1.0, (_mouseX - x) / w));
                ApplySliderValue(id, clicked);
                _leftPressed = false;
            }
            else if (_sliderId == id)
            {
                _sliderX = x; _sliderW = w; _sliderMin = min; _sliderMax = max;
            }
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0) seconds = 0.0;
            int total = (int)Math.Floor(seconds);
            return (total / 60).ToString("00", Inv) + ":" + (total % 60).ToString("00", Inv);
        }

        /// <summary>
        /// Modes the tab name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string ModeTabName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Marathon: return "MARATHON";
                case GameMode.Sprint40: return "SPRINT 40";
                case GameMode.Ultra: return "ULTRA";
                case GameMode.Survival: return "SURVIVAL";
                case GameMode.Master: return "MASTER";
                case GameMode.Custom: return "CUSTOM";
                default: return "CHALLENGE";
            }
        }

        /// <summary>
        /// Modes the short name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string ModeShortName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Marathon: return "Marathon";
                case GameMode.Sprint40: return "Sprint 40";
                case GameMode.Ultra: return "Ultra";
                case GameMode.Survival: return "Survival";
                case GameMode.Master: return "Master";
                case GameMode.Custom: return "Custom";
                default: return "Challenge";
            }
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            bool overlay = _screen == TetrisScreen.Game && _game != null && (_paused || (_game.GameEnded && _resultDelay <= 0f));
            _blockUiInput = overlay;
            string bgName = _config.Settings.BackgroundStyle == 1 ? "Backgrounds/bg_grid.bmp" : _config.Settings.BackgroundStyle == 2 ? "Backgrounds/bg_aurora.bmp" : "Backgrounds/bg_arcade.bmp";
            Image background = GetImage(bgName);
            if (background != null) ui.BackgroundImage(background, 0f, 0f, DesignW, DesignH);
            else ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 2, 255));
            ui.Rect(0f, 0f, DesignW, DesignH, new Color((int)Palette.Backdrop.R, (int)Palette.Backdrop.G, (int)Palette.Backdrop.B, _screen == TetrisScreen.Game ? 128 : 86));
            // ALIS batches rectangles, lines and text in separate layers, so an opaque modal cannot reliably
            // cover text and lines drawn underneath. When a modal is active we draw it over the backdrop only.
            if (!overlay)
            {
                switch (_screen)
                {
                    case TetrisScreen.MainMenu: DrawMainMenu(ui); break;
                    case TetrisScreen.GameModes: DrawGameModes(ui); break;
                    case TetrisScreen.Challenges: DrawChallenges(ui); break;
                    case TetrisScreen.CustomSetup: DrawCustomSetup(ui); break;
                    case TetrisScreen.HighScores: DrawHighScores(ui); break;
                    case TetrisScreen.Statistics: DrawStatistics(ui); break;
                    case TetrisScreen.Achievements: DrawAchievements(ui); break;
                    case TetrisScreen.Settings: DrawSettings(ui); break;
                    case TetrisScreen.Game: DrawGameScreen(ui); break;
                }
            }
            if (_screenFade > 0f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 0, (int)(235f * _screenFade * _screenFade)));
            if (overlay)
            {
                if (_paused) DrawPauseOverlay(ui);
                else if (_game != null && _game.GameEnded) DrawResultOverlay(ui);
            }
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText)) DrawToast(ui);
        }

        /// <summary>
        /// Draws the toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToast(UiBatch ui)
        {
            float w = Math.Min(860f, 78f + BitmapFont.MeasureWidth(_toastText, 0.68f));
            float x = DesignW * 0.5f - w * 0.5f;
            UiWidgets.Panel(ui, x, 682f, w, 30f, Theme, true, true);
            ui.Text(_toastText, DesignW * 0.5f, 690f, Col(Palette.SelectedText), 0.68f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the arcade title using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="scale">The scale</param>
        private void DrawArcadeTitle(UiBatch ui, string text, float x, float y, float scale)
        {
            ui.Text(text, x + 2f, y + 3f, new Color(0, 0, 20, 210), scale, UiTextAlign.Left, false);
            ui.Text(text, x + 4f, y + 5f, new Color(0, 0, 0, 200), scale, UiTextAlign.Left, false);
            ui.Text(text, x, y, Col(Palette.Accent), scale, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the menu header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawMenuHeader(UiBatch ui, string title, string subtitle)
        {
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 24f, 8f, 52f, 52f);
            DrawArcadeTitle(ui, title, 88f, 12f, 1.26f);
            ui.Text(subtitle, 90f, 48f, Col(Palette.MutedText), 0.64f);
            ui.Rect(0f, 68f, DesignW, 2f, Col(Palette.Border));
            ui.Text("HI-SCORE  " + _config.Overall.HighScore.ToString("N0", Inv), 1248f, 24f, Col(Palette.Accent), 0.78f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 34f, 12f, 74f, 74f);
            DrawArcadeTitle(ui, "TETRIS", 122f, 14f, 1.92f);
            ui.Text("BLOCK MASTER", 126f, 72f, Col(Palette.AccentSoft), 0.88f);
            ui.Text("STACK  •  CLEAR  •  SURVIVE", 470f, 32f, Col(Palette.MutedText), 0.68f);
            ui.Text("7-BAG  •  SRS  •  T-SPINS  •  COMBOS", 470f, 54f, Col(Palette.MutedText), 0.64f);
            ui.Text("HI  " + _config.Overall.HighScore.ToString("N0", Inv), 1246f, 26f, Col(Palette.Accent), 0.8f, UiTextAlign.Right);

            UiWidgets.Panel(ui, 32f, 102f, 356f, 574f, Theme, false, true);
            string[] items = { "PLAY", "GAME MODES", "HIGH SCORES", "STATISTICS", "ACHIEVEMENTS", "SETTINGS", "EXIT" };
            for (int i = 0; i < items.Length; i++)
            {
                bool primary = i == 0;
                if (Button(ui, 54f, 122f + i * 68f, 312f, 50f, items[i], primary, true, primary ? 0.96f : 0.82f))
                {
                    switch (i)
                    {
                        case 0: StartMode(GameMode.Marathon); break;
                        case 1: GoToScreen(TetrisScreen.GameModes); break;
                        case 2: GoToScreen(TetrisScreen.HighScores); break;
                        case 3: GoToScreen(TetrisScreen.Statistics); break;
                        case 4: GoToScreen(TetrisScreen.Achievements); break;
                        case 5: GoToScreen(TetrisScreen.Settings); break;
                        default: Context?.Exit(); break;
                    }
                }
            }
            ui.Text("ALIS ARCADE SERIES", 210f, 636f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);

            // Central animated demo board.
            DrawDemoBoard(ui, 512f, 114f, 26f, 0);
            ui.Text("LIVE STACK PREVIEW", 642f, 98f, Col(Palette.AccentSoft), 0.64f, UiTextAlign.Center);
            ui.Text("10 x 20 BOARD  •  120 Hz FIXED TIMERS", 642f, 652f, Col(Palette.MutedText), 0.6f, UiTextAlign.Center);

            UiWidgets.Panel(ui, 902f, 102f, 346f, 574f, Theme, false, true);
            float px = 922f, right = 1228f;
            ui.Text("HIGH SCORE", px, 118f, Col(Palette.MutedText), 0.66f);
            ui.Text(_config.Overall.HighScore.ToString("N0", Inv), px, 140f, Col(Palette.Accent), 1.32f);
            ui.Rect(px, 182f, 306f, 1f, Col(Palette.Border));
            ui.Text("PROFILE", px, 196f, Col(Palette.AccentSoft), 0.68f);
            ui.Text("Games played", px, 222f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Overall.GamesPlayed.ToString("N0", Inv), right, 222f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("Runs completed", px, 246f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Overall.GamesCompleted.ToString("N0", Inv), right, 246f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("Lines cleared", px, 270f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Overall.TotalLines.ToString("N0", Inv), right, 270f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("Tetrises", px, 294f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Overall.Tetrises.ToString("N0", Inv), right, 294f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("T-Spins", px, 318f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Overall.TSpins.ToString("N0", Inv), right, 318f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("Play time", px, 342f, Col(Palette.Text), 0.66f);
            ui.Text(FormatTime(_config.Overall.TotalPlayTime), right, 342f, Col(Palette.Text), 0.66f, UiTextAlign.Right);
            ui.Text("Achievements", px, 366f, Col(Palette.Text), 0.66f);
            ui.Text(_config.Data.UnlockedAchievements.Count + " / " + TetrisAchievementCatalog.All.Count, right, 366f, Col(Palette.Accent), 0.66f, UiTextAlign.Right);
            ui.Rect(px, 394f, 306f, 1f, Col(Palette.Border));
            ui.Text("BEST BY MODE", px, 408f, Col(Palette.AccentSoft), 0.68f);
            string[] bestModes = { "Marathon", "Sprint 40", "Ultra", "Master" };
            GameMode[] bestModeIds = { GameMode.Marathon, GameMode.Sprint40, GameMode.Ultra, GameMode.Master };
            for (int i = 0; i < bestModeIds.Length; i++)
            {
                ui.Text(bestModes[i], px, 434f + i * 22f, Col(Palette.Text), 0.64f);
                ui.Text(_config.GetModeHighScore(bestModeIds[i]).ToString("N0", Inv), right, 434f + i * 22f, Col(Palette.Accent), 0.64f, UiTextAlign.Right);
            }
            ui.Rect(px, 528f, 306f, 1f, Col(Palette.Border));
            ui.Text("HOW TO PLAY", px, 542f, Col(Palette.AccentSoft), 0.68f);
            DrawWrapped(ui, "Fill complete rows to clear them. Clear four at once for a TETRIS. Use X / Z to rotate, SPACE to hard drop and C to hold. Chain combos, T-Spins and back-to-back clears for huge scores before the stack reaches the top.", px, 568f, 304f, Col(Palette.Text), 0.64f, 5);
            if (_toastTimer <= 0f) ui.Text("F11 FULLSCREEN  •  ESC BACK", 642f, 692f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the game modes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameModes(UiBatch ui)
        {
            DrawMenuHeader(ui, "GAME MODES", "Every mode runs on the same deterministic engine. Pick a ruleset and chase a new record.");
            GameMode[] modes = { GameMode.Marathon, GameMode.Sprint40, GameMode.Ultra, GameMode.Survival, GameMode.Master, GameMode.Custom };
            string[] tags =
            {
                "Endless climb  •  +10 lines per level",
                "Goal 40 lines  •  fastest time wins  •  fixed gravity",
                "120-second score attack  •  countdown timer",
                "Starts at level 8  •  level up every 5 lines",
                "Level 10  •  faster gravity  •  0.35 s lock  •  5 resets",
                "Starting level  •  gravity  •  goals  •  time  •  HOLD / Ghost  •  scoring / rotation"
            };
            for (int i = 0; i < modes.Length; i++)
            {
                GameMode mode = modes[i];
                float x = 32f + (i % 2) * 616f;
                float y = 88f + (i / 2) * 162f;
                UiWidgets.Panel(ui, x, y, 600f, 146f, Theme, false, true);
                ui.Text(TetrominoInfo.ModeName(mode).ToUpperInvariant(), x + 18f, y + 10f, Col(Palette.Accent), 0.88f);
                int best = _config.GetModeHighScore(mode);
                UiWidgets.Chip(ui, x + 424f, y + 10f, 158f, 26f, best > 0 ? "BEST " + best.ToString("N0", Inv) : "NO RECORD", Theme, Col(Palette.AccentSoft), 0.6f);
                DrawWrapped(ui, TetrominoInfo.ModeDescription(mode), x + 18f, y + 42f, 564f, Col(Palette.Text), 0.66f, 2);
                ui.Text(tags[i], x + 18f, y + 96f, Col(Palette.MutedText), 0.62f);
                bool goCustom = mode == GameMode.Custom;
                if (Button(ui, x + 448f, y + 102f, 134f, 34f, goCustom ? "SETUP" : "PLAY", true, true, 0.72f))
                {
                    if (goCustom) GoToScreen(TetrisScreen.CustomSetup);
                    else StartMode(mode);
                }
            }

            UiWidgets.Panel(ui, 32f, 574f, 1216f, 78f, Theme, true, true);
            int completed = 0;
            for (int i = 0; i < TetrisChallengeCatalog.All.Count; i++)
            {
                ChallengeProgress cp = _config.GetChallengeProgress(TetrisChallengeCatalog.All[i].Id);
                if (cp != null && cp.Completed) completed++;
            }
            ui.Text("CHALLENGES", 54f, 588f, Col(Palette.Accent), 0.82f);
            ui.Text("Six focused objectives with real rules: no-HOLD clears, consecutive Tetrises, piece budgets, T-Spins and fixed sequences.", 54f, 614f, Col(Palette.Text), 0.66f);
            UiWidgets.Chip(ui, 884f, 590f, 126f, 26f, completed + " / " + TetrisChallengeCatalog.All.Count + " CLEARED", Theme, Col(Palette.Positive), 0.6f);
            if (Button(ui, 1036f, 596f, 190f, 38f, "VIEW CHALLENGES", true, true, 0.72f)) GoToScreen(TetrisScreen.Challenges);
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 692f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the challenges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawChallenges(UiBatch ui)
        {
            DrawMenuHeader(ui, "CHALLENGES", "Each challenge is a real run with a verifiable objective, saved progress and its own record entry.");
            for (int i = 0; i < TetrisChallengeCatalog.All.Count; i++)
            {
                TetrisChallengeDefinition def = TetrisChallengeCatalog.All[i];
                ChallengeProgress cp = _config.GetChallengeProgress(def.Id);
                bool completed = cp != null && cp.Completed;
                float x = 30f + (i % 2) * 620f;
                float y = 86f + (i / 2) * 174f;
                UiWidgets.Panel(ui, x, y, 604f, 162f, Theme, completed, true);
                ui.Text(def.Name.ToUpperInvariant(), x + 18f, y + 12f, Col(completed ? Palette.Positive : Palette.Accent), 0.86f);
                UiWidgets.Chip(ui, x + 440f, y + 10f, 146f, 26f, completed ? "COMPLETED" : "OPEN", Theme, Col(completed ? Palette.Positive : Palette.MutedText), 0.6f);
                DrawWrapped(ui, def.ObjectiveText(), x + 18f, y + 44f, 566f, Col(Palette.Text), 0.68f, 2);
                DrawWrapped(ui, def.Description, x + 18f, y + 78f, 566f, Col(Palette.MutedText), 0.63f, 2);
                string progress = cp == null ? "Not attempted yet" : "Attempts " + cp.Attempts + (cp.BestScore > 0 ? "  •  Best " + cp.BestScore.ToString("N0", Inv) + " pts" : string.Empty) + (cp.BestPieces > 0 ? "  •  Fewest pieces " + cp.BestPieces : string.Empty);
                ui.Text(progress, x + 18f, y + 122f, Col(Palette.AccentSoft), 0.62f);
                if (Button(ui, x + 430f, y + 120f, 156f, 32f, "PLAY CHALLENGE", true, true, 0.68f)) StartChallenge(def);
            }
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 696f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the custom setup using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCustomSetup(UiBatch ui)
        {
            DrawMenuHeader(ui, "CUSTOM MODE", "Build your own ruleset. Every custom run still uses the same 7-bag, collision and rotation engine.");
            TetrisSettings s = _config.Settings;
            UiWidgets.Panel(ui, 32f, 90f, 620f, 582f, Theme, false, true);
            float x = 58f, w = 568f, y = 116f;
            ui.Text("RULES", x, y, Col(Palette.AccentSoft), 0.72f);
            y += 34f;
            StepRow(ui, x, y, w, 36f, "Starting level", _customStartLevel.ToString(Inv),
                () => _customStartLevel = Math.Max(1, _customStartLevel - 1),
                () => _customStartLevel = Math.Min(15, _customStartLevel + 1));
            y += 48f;
            StepRow(ui, x, y, w, 36f, "Gravity speed", CustomGravitySpeeds[_customGravityIndex].ToString("0.00", Inv) + "x",
                () => _customGravityIndex = Math.Max(0, _customGravityIndex - 1),
                () => _customGravityIndex = Math.Min(CustomGravitySpeeds.Length - 1, _customGravityIndex + 1));
            y += 48f;
            StepRow(ui, x, y, w, 36f, "Line goal", _customGoalLines <= 0 ? "None" : _customGoalLines + " lines",
                () => _customGoalLines = Math.Max(0, _customGoalLines - 10),
                () => _customGoalLines = Math.Min(100, _customGoalLines + 10));
            y += 48f;
            StepRow(ui, x, y, w, 36f, "Time limit", _customTimeLimit <= 0 ? "None" : FormatTime(_customTimeLimit),
                () => _customTimeLimit = Math.Max(0, _customTimeLimit - 30),
                () => _customTimeLimit = Math.Min(600, _customTimeLimit + 30));
            y += 48f;
            StepRow(ui, x, y, w, 36f, "Lines per level", CustomLinesPerLevelOptions[_customLplIndex].ToString(Inv),
                () => _customLplIndex = (_customLplIndex + CustomLinesPerLevelOptions.Length - 1) % CustomLinesPerLevelOptions.Length,
                () => _customLplIndex = (_customLplIndex + 1) % CustomLinesPerLevelOptions.Length);
            y += 50f;
            ToggleRow(ui, x, y, w, 34f, "HOLD slot enabled", _customHold, () => _customHold = !_customHold);
            y += 42f;
            ToggleRow(ui, x, y, w, 34f, "Ghost piece enabled", _customGhost, () => _customGhost = !_customGhost);
            y += 42f;
            ToggleRow(ui, x, y, w, 34f, "Modern scoring (combos, back-to-back, T-Spin table)", _customModernScoring, () => _customModernScoring = !_customModernScoring);
            y += 42f;
            ToggleRow(ui, x, y, w, 34f, "SRS wall-kick rotation system", _customSrs, () => _customSrs = !_customSrs);
            y += 46f;
            DrawWrapped(ui, "Lock delay, DAS, ARR and next-preview count come from Settings. Gravity speed 1.00x is the standard curve; higher values fall faster. A goal of None and no time limit means an endless run that ends only at the top out.", x, y, w, Col(Palette.MutedText), 0.63f, 3);

            UiWidgets.Panel(ui, 676f, 90f, 572f, 582f, Theme, false, true);
            ui.Text("LIVE PREVIEW", 700f, 106f, Col(Palette.AccentSoft), 0.72f);
            DrawDemoBoard(ui, 872f, 140f, 18f, 1);
            float gy = 510f;
            string goalText = _customGoalLines > 0 ? "Clear " + _customGoalLines + " lines" : "No line goal";
            string timeText = _customTimeLimit > 0 ? FormatTime(_customTimeLimit) + " limit" : "No time limit";
            ui.Text("GOAL", 704f, gy, Col(Palette.MutedText), 0.6f);
            ui.Text(goalText + "  •  " + timeText, 762f, gy, Col(Palette.Accent), 0.68f);
            ui.Text("RULES", 704f, gy + 26f, Col(Palette.MutedText), 0.6f);
            ui.Text("Level " + _customStartLevel + "  •  Gravity " + CustomGravitySpeeds[_customGravityIndex].ToString("0.00", Inv) + "x  •  " + CustomLinesPerLevelOptions[_customLplIndex] + " lines/level", 762f, gy + 26f, Col(Palette.Text), 0.65f);
            ui.Text("OPTIONS", 704f, gy + 52f, Col(Palette.MutedText), 0.6f);
            ui.Text("HOLD " + (_customHold ? "ON" : "OFF") + "  •  Ghost " + (_customGhost && s.GhostEnabled ? "ON" : "OFF") + "  •  " + (_customModernScoring ? "Modern" : "Classic") + " scoring  •  " + (_customSrs ? "SRS" : "Simple") + " rotation", 762f, gy + 52f, Col(Palette.Text), 0.64f);
            ui.Text("Timing: DAS " + (s.DasSeconds * 1000.0).ToString("0", Inv) + " ms  •  ARR " + (s.ArrSeconds * 1000.0).ToString("0", Inv) + " ms  •  Lock " + s.LockDelay.ToString("0.00", Inv) + " s", 704f, gy + 78f, Col(Palette.MutedText), 0.62f);
            if (Button(ui, 704f, 620f, 168f, 38f, "BACK", false, true, 0.76f)) GoToScreen(TetrisScreen.GameModes);
            if (Button(ui, 1034f, 612f, 192f, 46f, "START RUN", true, true, 0.84f)) StartCustomGame();
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 696f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the high scores using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHighScores(UiBatch ui)
        {
            DrawMenuHeader(ui, "HIGH SCORES", "Local records, top ten per mode. New ties are ordered by the most recent run.");
            string[] tabs = { "ALL", "MARATHON", "SPRINT 40", "ULTRA", "SURVIVAL", "MASTER", "CUSTOM", "CHALLENGE" };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (Button(ui, 32f + i * 154f, 84f, 148f, 34f, tabs[i], _scoreFilter == i - 1, true, 0.66f)) _scoreFilter = i - 1;
            }
            UiWidgets.Panel(ui, 32f, 130f, 1216f, 514f, Theme, false, true);
            float[] colX = { 50f, 108f, 272f, 448f, 528f, 624f, 752f, 850f, 1092f };
            string[] headers = { "RANK", "SCORE", "MODE", "LEVEL", "LINES", "TIME", "PIECES", "RESULT", "DATE (LOCAL)" };
            for (int i = 0; i < headers.Length; i++) ui.Text(headers[i], colX[i], 146f, Col(Palette.MutedText), 0.62f);
            ui.Rect(44f, 168f, 1192f, 1f, Col(Palette.Border));
            List<TetrisScoreEntry> rows = _config.Data.Leaderboard.Where(r => _scoreFilter < 0 || (int)r.Mode == _scoreFilter).Take(10).ToList();
            if (rows.Count == 0)
            {
                ui.Text("NO SCORES YET", 640f, 340f, Col(Palette.MutedText), 1.05f, UiTextAlign.Center);
                ui.Text("Finish a run in any mode to place the first local record.", 640f, 374f, Col(Palette.MutedText), 0.7f, UiTextAlign.Center);
            }
            else
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    TetrisScoreEntry r = rows[i];
                    float y = 178f + i * 44f;
                    if (i % 2 == 0) ui.Rect(44f, y - 3f, 1192f, 40f, new Color((int)Palette.PanelRaised.R, (int)Palette.PanelRaised.G, (int)Palette.PanelRaised.B, 130));
                    ui.Text("#" + (i + 1), colX[0], y + 7f, Col(i == 0 ? Palette.Accent : Palette.Text), 0.74f);
                    ui.Text(r.Score.ToString("N0", Inv), colX[1], y + 3f, Col(Palette.Accent), 0.88f);
                    ui.Text(ModeShortName(r.Mode), colX[2], y + 7f, Col(Palette.Text), 0.68f);
                    ui.Text(r.Level.ToString(Inv), colX[3], y + 7f, Col(Palette.Text), 0.68f);
                    ui.Text(r.Lines.ToString(Inv), colX[4], y + 7f, Col(Palette.Text), 0.68f);
                    ui.Text(FormatTime(r.DurationSeconds), colX[5], y + 7f, Col(Palette.Text), 0.68f);
                    ui.Text(r.PiecesUsed.ToString(Inv), colX[6], y + 7f, Col(Palette.Text), 0.68f);
                    string result = !string.IsNullOrEmpty(r.ChallengeId) ? (TetrisChallengeCatalog.Find(r.ChallengeId)?.Name ?? "Challenge") + (r.Completed ? " - WON" : string.Empty) : r.Completed ? "Completed" : "Top out";
                    ui.Text(result, colX[7], y + 7f, Col(r.Completed ? Palette.Positive : Palette.MutedText), 0.64f);
                    ui.Text(r.DateUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", Inv), colX[8], y + 7f, Col(Palette.MutedText), 0.62f);
                }
            }
            GameMode topMode = GameMode.Marathon;
            int topScore = 0;
            for (int i = 0; i < 7; i++)
            {
                int hs = _config.ModeStats((GameMode)i).HighScore;
                if (hs > topScore) { topScore = hs; topMode = (GameMode)i; }
            }
            ui.Text("OVERALL HIGH  " + _config.Overall.HighScore.ToString("N0", Inv) + "  •  GAMES PLAYED  " + _config.Overall.GamesPlayed + "  •  STRONGEST MODE  " + (topScore > 0 ? ModeShortName(topMode) : "NONE"), 640f, 660f, Col(Palette.MutedText), 0.66f, UiTextAlign.Center);
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 696f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the stats metric using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="accent">The accent</param>
        private void DrawStatsMetric(UiBatch ui, string label, string value, float x, float y, float width, bool accent = false)
        {
            ui.Text(label, x, y, Col(Palette.MutedText), 0.63f);
            ui.Text(value, x + width, y, Col(accent ? Palette.Accent : Palette.Text), 0.72f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the statistics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatistics(UiBatch ui)
        {
            DrawMenuHeader(ui, "STATISTICS", "Lifetime totals stored per mode, including pieces used and how each piece contributes to cleared lines.");
            string[] tabs = { "OVERALL", "MARATHON", "SPRINT 40", "ULTRA", "SURVIVAL", "MASTER", "CUSTOM", "CHALLENGE" };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (Button(ui, 32f + i * 154f, 84f, 148f, 34f, tabs[i], _statsFilter == i - 1, true, 0.66f)) _statsFilter = i - 1;
            }
            TetrisStatsBlock st = _statsFilter < 0 ? _config.Overall : _config.ModeStats((GameMode)_statsFilter);
            string title = _statsFilter < 0 ? "CAREER TOTALS" : ModeTabName((GameMode)_statsFilter) + " TOTALS";

            UiWidgets.Panel(ui, 32f, 130f, 588f, 526f, Theme, false, true);
            ui.Text(title, 54f, 146f, Col(Palette.AccentSoft), 0.72f);
            ui.Rect(54f, 172f, 544f, 1f, Col(Palette.Border));
            string[] labels =
            {
                "Games played", "Runs finished", "Runs completed", "High score", "Highest level", "Highest lines", "Total lines", "Total play time",
                "Total pieces", "HOLD uses", "Tetrises", "T-Spins (Mini / Full)", "Perfect clears", "Best combo", "Best back-to-back", "Soft / hard drop cells"
            };
            string[] values =
            {
                st.GamesPlayed.ToString("N0", Inv), st.GamesFinished.ToString("N0", Inv), st.GamesCompleted.ToString("N0", Inv), st.HighScore.ToString("N0", Inv),
                st.HighestLevel.ToString(Inv), st.HighestLines.ToString("N0", Inv), st.TotalLines.ToString("N0", Inv), FormatTime(st.TotalPlayTime),
                st.PiecesUsed.ToString("N0", Inv), st.HoldUses.ToString("N0", Inv), st.Tetrises.ToString("N0", Inv), st.TSpins + " (" + st.TSpinMinis + " / " + st.TSpinFulls + ")",
                st.PerfectClears.ToString("N0", Inv), "x" + st.MaxCombo.ToString(Inv), "x" + st.MaxBackToBack.ToString(Inv), st.SoftDropCells + " / " + st.HardDropCells
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int col = i / 8;
                int row = i % 8;
                float mx = 54f + col * 268f;
                float my = 186f + row * 48f;
                DrawStatsMetric(ui, labels[i], values[i], mx, my, 248f, i == 3 || i == 0 || i == 2);
                ui.Rect(mx, my + 28f, 248f, 1f, new Color((int)Palette.Border.R, (int)Palette.Border.G, (int)Palette.Border.B, 80));
            }
            ui.Text("A completed run is a Sprint / Ultra / Custom goal or a won challenge. Abandoned runs count as played and appear in history only.", 54f, 614f, Col(Palette.MutedText), 0.6f);

            UiWidgets.Panel(ui, 636f, 130f, 612f, 526f, Theme, false, true);
            ui.Text("LINES BY PIECE", 658f, 146f, Col(Palette.AccentSoft), 0.72f);
            ui.Text("Which piece completed the line", 1226f, 148f, Col(Palette.MutedText), 0.6f, UiTextAlign.Right);
            int totalLines = 0;
            for (int i = 0; i < 7; i++) totalLines += Math.Max(0, st.LinesByPiece[i]);
            for (int i = 0; i < 7; i++)
            {
                TetrominoType type = (TetrominoType)i;
                float y = 178f + i * 32f;
                Color pc = Col(ResolvePieceColor(i));
                ui.Rect(658f, y + 1f, 22f, 22f, pc);
                ui.Text(TetrominoInfo.Name(type), 688f, y + 4f, Col(Palette.Text), 0.66f);
                float pct = totalLines > 0 ? (float)Math.Max(0, st.LinesByPiece[i]) / totalLines : 0f;
                ui.Rect(732f, y + 7f, 300f, 10f, Col(Palette.Track));
                ui.Rect(733f, y + 8f, Math.Max(2f, 298f * pct), 8f, pc);
                ui.Text(st.LinesByPiece[i] + "  (" + (pct * 100f).ToString("0.0", Inv) + "%)", 1226f, y + 4f, Col(Palette.Text), 0.64f, UiTextAlign.Right);
            }
            ui.Rect(658f, 412f, 568f, 1f, Col(Palette.Border));
            ui.Text("PIECE USAGE", 658f, 426f, Col(Palette.AccentSoft), 0.72f);
            ui.Text("Share of all locked pieces", 1226f, 428f, Col(Palette.MutedText), 0.6f, UiTextAlign.Right);
            int totalPieces = 0;
            for (int i = 0; i < 7; i++) totalPieces += Math.Max(0, st.PiecesByType[i]);
            for (int i = 0; i < 7; i++)
            {
                TetrominoType type = (TetrominoType)i;
                float y = 458f + i * 25f;
                Color pc = Col(ResolvePieceColor(i));
                ui.Text(TetrominoInfo.Name(type), 658f, y, Col(Palette.Text), 0.62f);
                float pct = totalPieces > 0 ? (float)Math.Max(0, st.PiecesByType[i]) / totalPieces : 0f;
                ui.Rect(684f, y + 4f, 280f, 8f, Col(Palette.Track));
                ui.Rect(685f, y + 5f, Math.Max(1f, 278f * pct), 6f, pc);
                ui.Text(st.PiecesByType[i] + "  (" + (pct * 100f).ToString("0.0", Inv) + "%)", 1226f, y, Col(Palette.Text), 0.62f, UiTextAlign.Right);
            }
            ui.Text("Line % attributes each cleared line to the piece that locked it. Clearing four lines with I counts four I lines.", 640f, 672f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 696f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the achievements using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAchievements(UiBatch ui)
        {
            int unlocked = _config.Data.UnlockedAchievements.Count;
            DrawMenuHeader(ui, "ACHIEVEMENTS", "Unlocked from real run facts: line clears, combos, spins, completion and perfect clears.");
            ui.Text(unlocked + " / " + TetrisAchievementCatalog.All.Count + " UNLOCKED", 1248f, 48f, Col(Palette.Accent), 0.7f, UiTextAlign.Right);
            for (int i = 0; i < TetrisAchievementCatalog.All.Count; i++)
            {
                TetrisAchievementDefinition def = TetrisAchievementCatalog.All[i];
                bool isUnlocked = _config.Data.UnlockedAchievements.TryGetValue(def.Id, out DateTime unlockedAt);
                float x = 32f + (i % 3) * 412f;
                float y = 92f + (i / 3) * 166f;
                UiWidgets.Panel(ui, x, y, 400f, 152f, Theme, isUnlocked, true);
                Color badgeFill = Col(isUnlocked ? Palette.Accent : Palette.PanelRaised);
                ui.Rect(x + 16f, y + 16f, 46f, 46f, badgeFill);
                ui.Outline(x + 16f, y + 16f, 46f, 46f, 2f, Col(isUnlocked ? Palette.Accent : Palette.Border));
                ui.Text(def.Badge, x + 39f, y + 27f, Col(isUnlocked ? Palette.Backdrop : Palette.MutedText), 0.82f, UiTextAlign.Center);
                ui.Text(def.Name.ToUpperInvariant(), x + 74f, y + 14f, Col(isUnlocked ? Palette.Accent : Palette.Text), 0.76f);
                DrawWrapped(ui, def.Description, x + 74f, y + 40f, 306f, Col(Palette.Text), 0.64f, 2);
                DrawWrapped(ui, def.ConditionText, x + 16f, y + 82f, 366f, Col(Palette.MutedText), 0.61f, 2);
                ui.Text(isUnlocked ? "UNLOCKED " + unlockedAt.ToLocalTime().ToString("yyyy-MM-dd", Inv) : "LOCKED", x + 16f, y + 124f, Col(isUnlocked ? Palette.Positive : Palette.MutedText), 0.62f);
                if (isUnlocked) ui.Text("CLEARED", x + 384f, y + 124f, Col(Palette.Positive), 0.62f, UiTextAlign.Right);
            }
            float progress = TetrisAchievementCatalog.All.Count > 0 ? (float)unlocked / TetrisAchievementCatalog.All.Count : 0f;
            ui.Rect(32f, 606f, 1216f, 12f, Col(Palette.Track));
            ui.Rect(33f, 607f, Math.Max(4f, 1214f * progress), 10f, Col(Palette.Accent));
            ui.Text(unlocked + " of " + TetrisAchievementCatalog.All.Count + " achievements unlocked  •  stored in the local save", 640f, 630f, Col(Palette.MutedText), 0.66f, UiTextAlign.Center);
            if (_toastTimer <= 0f) ui.Text("ESC  BACK", 640f, 696f, Col(Palette.MutedText), 0.64f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawMenuHeader(ui, "SETTINGS", "Tune handling, visuals, audio and controls. Changes apply to the next run; keys and sliders save automatically.");
            string[] tabs = { "GAMEPLAY", "VISUALS", "AUDIO", "CONTROLS" };
            for (int i = 0; i < tabs.Length; i++)
            {
                SettingsTab tab = (SettingsTab)i;
                if (Button(ui, 32f + i * 204f, 82f, 196f, 36f, tabs[i], _settingsTab == tab, true, 0.7f))
                {
                    _settingsTab = tab;
                    _rebindAction = -1;
                    _sliderId = 0;
                }
            }
            UiWidgets.Panel(ui, 32f, 130f, 1216f, 530f, Theme, false, true);
            switch (_settingsTab)
            {
                case SettingsTab.Gameplay: DrawSettingsGameplay(ui); break;
                case SettingsTab.Visuals: DrawSettingsVisuals(ui); break;
                case SettingsTab.Audio: DrawSettingsAudio(ui); break;
                case SettingsTab.Controls: DrawSettingsControls(ui); break;
            }
            if (Button(ui, 32f, 668f, 250f, 34f, "RESTORE DEFAULTS", false, true, 0.68f)) RestoreDefaultSettings();
            if (Button(ui, 1028f, 668f, 220f, 34f, "SAVE & BACK", true, true, 0.74f)) { _config.Save(); GoToScreen(TetrisScreen.MainMenu); }
            if (_toastTimer <= 0f) ui.Text("ESC  SAVE & BACK", 640f, 696f, Col(Palette.MutedText), 0.62f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the settings gameplay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettingsGameplay(UiBatch ui)
        {
            TetrisSettings s = _config.Settings;
            float lx = 58f, lw = 548f;
            ui.Text("DEFAULT MARATHON & DISPLAY", lx, 146f, Col(Palette.AccentSoft), 0.7f);
            StepRow(ui, lx, 176f, lw, 34f, "Default start level (PLAY / Marathon)", s.DefaultStartLevel.ToString(Inv),
                () => s.DefaultStartLevel = Math.Max(1, s.DefaultStartLevel - 1),
                () => s.DefaultStartLevel = Math.Min(15, s.DefaultStartLevel + 1));
            ToggleRow(ui, lx, 224f, lw, 34f, "Ghost piece preview", s.GhostEnabled, () => s.GhostEnabled = !s.GhostEnabled);
            DrawSlider(ui, 6, lx, 270f, lw, "Ghost piece opacity", s.GhostOpacity, 0.10, 0.85, s.GhostOpacity.ToString("0.00", Inv));
            StepRow(ui, lx, 326f, lw, 34f, "Upcoming preview count", s.NextCount.ToString(Inv),
                () => s.NextCount = Math.Max(1, s.NextCount - 1),
                () => s.NextCount = Math.Min(5, s.NextCount + 1));
            string[] sizeNames = { "Compact", "Normal", "Large" };
            StepRow(ui, lx, 372f, lw, 34f, "Board size", sizeNames[Math.Max(0, Math.Min(2, s.BoardSize))],
                () => s.BoardSize = (s.BoardSize + 2) % 3,
                () => s.BoardSize = (s.BoardSize + 1) % 3);
            ToggleRow(ui, lx, 420f, lw, 34f, "Show board grid lines", s.ShowGrid, () => s.ShowGrid = !s.ShowGrid);
            DrawWrapped(ui, "These defaults apply when you press PLAY or start a standard mode. Every mode shares the same settings unless its own rules are stricter; Master keeps its tighter lock delay.", lx, 474f, lw, Col(Palette.MutedText), 0.64f, 4);

            float rx = 654f, rw = 560f;
            ui.Text("INPUT TIMING", rx, 146f, Col(Palette.AccentSoft), 0.7f);
            DrawSlider(ui, 3, rx, 178f, rw, "DAS - delay before auto-repeat", s.DasSeconds, 0.04, 0.30, (s.DasSeconds * 1000.0).ToString("0", Inv) + " ms");
            DrawSlider(ui, 4, rx, 238f, rw, "ARR - interval between repeated steps", s.ArrSeconds, 0.0, 0.15, (s.ArrSeconds * 1000.0).ToString("0", Inv) + " ms");
            DrawSlider(ui, 5, rx, 298f, rw, "Lock delay", s.LockDelay, 0.0, 1.0, s.LockDelay.ToString("0.00", Inv) + " s");
            DrawWrapped(ui, "DAS is the delay before holding Left or Right begins moving. ARR is the interval between repeated steps. Lock Delay is how long a grounded piece may wait before locking; grounded moves and rotations restart it up to the mode's reset cap. Pause freezes every timer.", rx, 362f, rw, Col(Palette.MutedText), 0.64f, 6);
            UiWidgets.Panel(ui, rx, 500f, rw, 126f, Theme, false, false);
            ui.Text("CURRENT HANDLING", rx + 18f, 510f, Col(Palette.AccentSoft), 0.66f);
            DrawStatsMetric(ui, "DAS", (s.DasSeconds * 1000.0).ToString("0", Inv) + " ms", rx + 18f, 540f, 240f, true);
            DrawStatsMetric(ui, "ARR", (s.ArrSeconds * 1000.0).ToString("0", Inv) + " ms", rx + 296f, 540f, 240f, true);
            DrawStatsMetric(ui, "Lock delay", s.LockDelay.ToString("0.00", Inv) + " s", rx + 18f, 574f, 240f, true);
            DrawStatsMetric(ui, "Soft drop", (GravityTable.GetSoftDropSeconds(GravityTable.GetBaseSeconds(1)) * 1000.0).ToString("0", Inv) + " ms at level 1", rx + 296f, 574f, 240f, false);
        }

        /// <summary>
        /// Draws the settings visuals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettingsVisuals(UiBatch ui)
        {
            TetrisSettings s = _config.Settings;
            float lx = 58f, lw = 548f;
            ui.Text("THEME & BLOCKS", lx, 146f, Col(Palette.AccentSoft), 0.7f);
            StepRow(ui, lx, 176f, lw, 34f, "Visual theme", TetrominoInfo.ThemeName(s.Theme),
                () => CycleThemeValue(-1), () => CycleThemeValue(1));
            StepRow(ui, lx, 222f, lw, 34f, "Block style", s.BlockStyle.ToString(),
                () => s.BlockStyle = (BlockStyle)(((int)s.BlockStyle + 2) % 3),
                () => s.BlockStyle = (BlockStyle)(((int)s.BlockStyle + 1) % 3));
            string[] bgNames = { "Arcade Grid", "Dark Grid", "Neon Aurora" };
            StepRow(ui, lx, 268f, lw, 34f, "Background", bgNames[Math.Max(0, Math.Min(2, s.BackgroundStyle))],
                () => s.BackgroundStyle = (s.BackgroundStyle + 2) % 3,
                () => s.BackgroundStyle = (s.BackgroundStyle + 1) % 3);
            ui.Text("PIECE COLORS  (click a swatch to cycle)", lx, 326f, Col(Palette.AccentSoft), 0.68f);
            for (int i = 0; i < 7; i++)
            {
                float bx = lx + i * 78f;
                float by = 352f;
                Rgba pc = ResolvePieceColor(i);
                bool hover = Hover(bx, by, 70f, 46f);
                ui.Rect(bx, by, 70f, 46f, Col(pc));
                ui.Outline(bx, by, 70f, 46f, hover ? 3f : 2f, Col(hover ? Palette.Text : Palette.BorderBright));
                ui.Text(TetrominoInfo.Name((TetrominoType)i), bx + 35f, by + 15f, IsLight(pc) ? new Color(8, 10, 16, 255) : new Color(255, 255, 255, 255), 0.8f, UiTextAlign.Center);
                string colorLabel = s.PieceColorOverrides[i] < 0 ? "AUTO" : "#" + s.PieceColorOverrides[i].ToString("X6", Inv);
                ui.Text(colorLabel, bx + 35f, by + 50f, Col(Palette.MutedText), 0.55f, UiTextAlign.Center);
                if (hover && _leftPressed)
                {
                    _leftPressed = false;
                    int current = Array.IndexOf(CustomColorCycle, s.PieceColorOverrides[i]);
                    s.PieceColorOverrides[i] = CustomColorCycle[(current + 1 + CustomColorCycle.Length) % CustomColorCycle.Length];
                    _config.Save();
                    Sfx("Audio/sfx_button.wav", 0.45f);
                }
            }
            if (Button(ui, lx, 424f, 260f, 32f, "RESET COLORS TO THEME", false, true, 0.66f))
            {
                s.PieceColorOverrides = TetrisSettings.DefaultColorOverrides();
                _config.Save();
                Toast("Piece colors reset to the active theme.");
            }
            DrawWrapped(ui, "Themes recolor panels, board, accents and default piece colors. Block style changes bevels and glow. Backgrounds use the three original generated backdrops. Custom swatches override only their own piece.", lx, 476f, lw, Col(Palette.MutedText), 0.64f, 5);

            float rx = 654f, rw = 560f;
            ui.Text("LIVE PREVIEW", rx, 146f, Col(Palette.AccentSoft), 0.7f);
            DrawThemePreview(ui, rx + 168f, 178f, 22f);
            for (int i = 0; i < 7; i++)
            {
                Rgba pc = ResolvePieceColor(i);
                float bx = rx + 44f + i * 68f;
                ui.Rect(bx, 506f, 52f, 24f, Col(pc));
                ui.Outline(bx, 506f, 52f, 24f, 2f, Col(Palette.Border));
                ui.Text(TetrominoInfo.Name((TetrominoType)i), bx + 26f, 512f, IsLight(pc) ? new Color(8, 10, 16, 255) : new Color(255, 255, 255, 255), 0.66f, UiTextAlign.Center);
            }
            DrawWrapped(ui, "Preview updates instantly: theme " + TetrominoInfo.ThemeName(s.Theme) + ", " + s.BlockStyle + " blocks and " + bgNames[Math.Max(0, Math.Min(2, s.BackgroundStyle))] + " background.", rx + 18f, 552f, rw - 36f, Col(Palette.MutedText), 0.66f, 3);
        }

        /// <summary>
        /// Cycles the theme value using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleThemeValue(int delta)
        {
            TetrisSettings s = _config.Settings;
            s.Theme = (VisualTheme)(((int)s.Theme + delta + 6) % 6);
            _config.Save();
        }

        /// <summary>
        /// Draws the settings audio using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettingsAudio(UiBatch ui)
        {
            TetrisSettings s = _config.Settings;
            float lx = 58f, lw = 552f;
            ui.Text("MUSIC & SOUND", lx, 146f, Col(Palette.AccentSoft), 0.7f);
            ToggleRow(ui, lx, 180f, lw, 36f, "Music enabled", s.MusicEnabled, () => s.MusicEnabled = !s.MusicEnabled);
            DrawSlider(ui, 1, lx, 232f, lw, "Music volume", s.MusicVolume, 0.0, 100.0, s.MusicVolume + "%");
            ToggleRow(ui, lx, 300f, lw, 36f, "Sound effects enabled", s.SfxEnabled, () => s.SfxEnabled = !s.SfxEnabled);
            DrawSlider(ui, 2, lx, 352f, lw, "Effects volume", s.SfxVolume, 0.0, 100.0, s.SfxVolume + "%");
            DrawWrapped(ui, "Music and effects have independent switches and volumes. The menu uses a calm original loop while gameplay uses a faster original arcade loop. Audio failures in headless environments are ignored safely.", lx, 424f, lw, Col(Palette.MutedText), 0.64f, 5);

            float rx = 654f, rw = 560f;
            ui.Text("ORIGINAL AUDIO PACK", rx, 146f, Col(Palette.AccentSoft), 0.7f);
            string[] lines =
            {
                "Move blip  •  Rotate sweep  •  Lock thump",
                "Soft drop tick  •  Hard drop slam  •  HOLD swap",
                "Single line  •  Double line  •  Triple line",
                "TETRIS fanfare  •  T-Spin sparkle",
                "Level up  •  Perfect Clear fanfare",
                "Sprint / Ultra / Challenge completion jingle",
                "Game over descent  •  Menu click",
                "Music: menu loop and gameplay loop (2 tracks)"
            };
            for (int i = 0; i < lines.Length; i++) ui.Text(lines[i], rx + 4f, 184f + i * 30f, Col(Palette.Text), 0.66f);
            ui.Rect(rx + 4f, 444f, rw - 8f, 1f, Col(Palette.Border));
            ui.Text("17 synthesized tracks: 15 sound effects and 2 music loops.", rx + 4f, 458f, Col(Palette.Accent), 0.66f);
            DrawWrapped(ui, "Every clip is generated by docs/scripts/macos/generate_tetris_assets.py from simple oscillators and filtered noise. No commercial Tetris music or copyrighted recordings are used.", rx + 4f, 488f, rw - 8f, Col(Palette.MutedText), 0.64f, 4);
        }

        /// <summary>
        /// Draws the settings controls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettingsControls(UiBatch ui)
        {
            TetrisSettings s = _config.Settings;
            ui.Text("CONTROLS", 58f, 142f, Col(Palette.AccentSoft), 0.7f);
            ui.Text(_rebindAction >= 0 ? "REBINDING " + ActionName((TetrisAction)_rebindAction) + " - PRESS A KEY NOW (ESC CANCELS)" : "Click REBIND, then press the new key. Binding a key already in use swaps the two keys.", 58f, 166f, Col(_rebindAction >= 0 ? Palette.Accent : Palette.MutedText), 0.64f);
            string[] helps =
            {
                "Move left one column; hold for DAS / ARR auto-repeat",
                "Move right one column; hold for DAS / ARR auto-repeat",
                "Hold to fall faster; each cell adds soft-drop points",
                "Clockwise rotation with SRS wall kicks",
                "Counter-clockwise rotation with SRS wall kicks",
                "Drop to the lowest valid row and lock immediately",
                "Store or swap the current piece once per lock",
                "Pause / resume; freezes simulation and timers"
            };
            float rowX = 56f, rowW = 1168f, top = 196f;
            for (int i = 0; i < (int)TetrisAction.Count; i++)
            {
                TetrisAction action = (TetrisAction)i;
                float y = top + i * 46f;
                bool capturing = _rebindAction == i;
                bool alt = i % 2 == 0;
                if (alt) ui.Rect(rowX, y, rowW, 38f, new Color((int)Palette.PanelRaised.R, (int)Palette.PanelRaised.G, (int)Palette.PanelRaised.B, 125));
                ui.Text(ActionName(action), rowX + 16f, y + 11f, Col(Palette.Text), 0.7f);
                UiWidgets.Chip(ui, rowX + 320f, y + 5f, 242f, 28f, capturing ? "PRESS A KEY..." : KeyLabel(s.GetKey(action)), Theme, Col(capturing ? Palette.Accent : Palette.AccentSoft), 0.66f);
                if (Button(ui, rowX + 590f, y + 4f, 152f, 30f, capturing ? "CANCEL" : "REBIND", capturing, true, 0.64f))
                {
                    _rebindAction = capturing ? -1 : i;
                    if (!capturing) Toast("Press a key for " + ActionName(action) + ".");
                }
                ui.Text(helps[i], rowX + 770f, y + 11f, Col(Palette.MutedText), 0.6f);
            }
            DrawWrapped(ui, "Up Arrow also rotates clockwise unless it has been explicitly bound to another action. Mouse-driven menus, F11 fullscreen and pause-overlay shortcuts keep their own keys. Controls, timings and visual preferences are restored to defaults together.", 58f, 582f, 1152f, Col(Palette.MutedText), 0.62f, 3);
        }
    }
}
