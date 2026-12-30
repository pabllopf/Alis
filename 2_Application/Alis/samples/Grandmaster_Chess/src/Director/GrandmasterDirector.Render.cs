// --------------------------------------------------------------------------
//  File:GrandmasterDirector.Render.cs
//  Alis: GRANDMASTER CHESS - menus, setup, puzzles, training, openings, stats, options and editor screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The grandmaster director class
    /// </summary>
    public sealed partial class GrandmasterDirector
    {
        /// <summary>
        /// Returns the color using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The color</returns>
        private static Color ToColor(Rgba c) => new Color(c.R, c.G, c.B, c.A);
        /// <summary>
        /// Returns the color using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ToColor(Rgba c, int alpha) => new Color(c.R, c.G, c.B, alpha);
        /// <summary>
        /// Gets the value of the text main
        /// </summary>
        private static Color TextMain => new Color(238, 236, 228, 255);
        /// <summary>
        /// Gets the value of the text muted
        /// </summary>
        private static Color TextMuted => new Color(160, 158, 150, 255);
        /// <summary>
        /// Gets the value of the accent gold
        /// </summary>
        private static Color AccentGold => new Color(228, 178, 86, 255);
        /// <summary>
        /// Gets the value of the accent blue
        /// </summary>
        private static Color AccentBlue => new Color(92, 178, 226, 255);
        /// <summary>
        /// Gets the value of the positive green
        /// </summary>
        private static Color PositiveGreen => new Color(112, 214, 150, 255);
        /// <summary>
        /// Gets the value of the negative red
        /// </summary>
        private static Color NegativeRed => new Color(230, 88, 92, 255);

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            BoardPalette palette = _config.Palette;
            bool overlay = _screen == ChessScreen.Game && _match != null &&
                           (_paused || (_match.IsFinished && _match.ViewingLivePosition && !_resultDismissed) || _promotionMoves.Count > 0);
            _blockUiInput = overlay;

            string bgName = _screen == ChessScreen.MainMenu ? "Backgrounds/bg_menu.bmp" : palette.BackgroundImage;
            Image bg = GetImage(bgName);
            ui.Rect(0f, 0f, 1280f, 720f, new Color((int)palette.BackgroundBottom.R, (int)palette.BackgroundBottom.G, (int)palette.BackgroundBottom.B, 255));
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, 1280f, 720f);
            ui.Rect(0f, 0f, 1280f, 720f, new Color((int)palette.BackgroundBottom.R / 3, (int)palette.BackgroundBottom.G / 3, (int)palette.BackgroundBottom.B / 3, _screen == ChessScreen.MainMenu ? 70 : 150));

            switch (_screen)
            {
                case ChessScreen.MainMenu: DrawMainMenu(ui); break;
                case ChessScreen.PlaySetup: DrawPlaySetup(ui); break;
                case ChessScreen.Game: DrawGameScreen(ui); break;
                case ChessScreen.Puzzles:
                case ChessScreen.Training: DrawPuzzleScreen(ui); break;
                case ChessScreen.Analysis: DrawGameScreen(ui); break;
                case ChessScreen.Openings: DrawOpeningsScreen(ui); break;
                case ChessScreen.Statistics: DrawStatistics(ui); break;
                case ChessScreen.Options: DrawOptions(ui); break;
                case ChessScreen.SavedGames: DrawSavedGames(ui); break;
                case ChessScreen.Editor: DrawEditor(ui); break;
            }

            if (_screenFade > 0f) ui.Rect(0f, 0f, 1280f, 720f, new Color(4, 5, 10, (int)(230f * _screenFade * _screenFade)));
            if (overlay)
            {
                if (_promotionMoves.Count > 0) DrawPromotionOverlay(ui);
                else if (_paused) DrawPauseOverlay(ui);
                else if (_match != null && _match.IsFinished && _match.ViewingLivePosition && !_resultDismissed) DrawResultOverlay(ui);
            }
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText)) DrawToast(ui);
        }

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
            float lineHeight = 16f * Math.Max(0.7f, scale) / 0.72f;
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
            UiWidgets.Button(ui, x, y, w, h, translate ? T(label) : label, selected, hover && enabled, Theme, Math.Max(0.65f, scale), enabled && clickable);
            if (enabled && hover && _leftPressed && clickable)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_toggle.wav", 0.55f);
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
            bool clickable = !_blockUiInput;
            bool hover = clickable && Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, Theme, selected || hover, false);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_toggle.wav", 0.5f);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Draws the toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToast(UiBatch ui)
        {
            float w = Math.Min(980f, 80f + BitmapFont.MeasureWidth(T(_toastText), 0.7f));
            float x = 640f - w * 0.5f;
            UiWidgets.Panel(ui, x, 664f, w, 40f, Theme, true, true);
            Label(ui, _toastText, 640f, 676f, new Color(255, 244, 214, 255), 0.7f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the decorative board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        private void DrawDecorativeBoard(UiBatch ui, float x, float y, float size)
        {
            BoardPalette pal = _config.Palette;
            float cell = size / 8f;
            ui.Rect(x - 8f, y - 8f, size + 16f, size + 16f, new Color(10, 10, 16, 190));
            UiWidgets.Panel(ui, x - 8f, y - 8f, size + 16f, size + 16f, Theme, false, true);
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    ui.Rect(x + c * cell, y + r * cell, cell, cell, ToColor(((r + c) & 1) == 0 ? pal.Light : pal.Dark));
            string[] setup =
            {
                "rnbqkbnr", "pppppppp", "........", "........", "........", "........", "PPPPPPPP", "RNBQKBNR"
            };
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (Piece.TryFromChar(setup[r][c], out Piece p))
                        DrawPiece(ui, p, x + c * cell + cell * 0.08f, y + r * cell + cell * 0.06f, cell * 0.86f, 240, 1f);
                }
            }
            // Gentle animated golden pulse to make the decorative board feel alive.
            float pulse = 0.14f + 0.08f * (float)Math.Sin(_time * 1.3f);
            ui.Rect(x + 4 * cell, y + 4 * cell, cell, cell, new Color(228, 178, 86, (int)(90 * pulse)));
            ui.Rect(x + 4 * cell, y + 6 * cell, cell, cell, new Color(228, 178, 86, (int)(90 * pulse)));
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Label(ui, "GRANDMASTER CHESS", 46f, 28f, AccentGold, 1.72f, UiTextAlign.Left, false);
            Label(ui, "OFFICIAL RULES  •  ENGINE AI  •  CLOCKS  •  PUZZLES  •  ANALYSIS", 50f, 86f, TextMuted, 0.68f, UiTextAlign.Left, false);

            string[] items =
            {
                "PLAY VS AI", "TWO PLAYERS", "FREE PLAY", "ANALYSIS BOARD", "PUZZLES",
                "TRAINING", "OPENINGS", "STATISTICS", "OPTIONS"
            };
            UiWidgets.Panel(ui, 40f, 120f, 382f, 568f, Theme, false, true);
            Label(ui, "PLAY", 58f, 134f, AccentGold, 0.66f, UiTextAlign.Left, false);
            for (int i = 0; i < items.Length; i++)
            {
                if (Button(ui, 58f, 158f + i * 44f, 346f, 36f, items[i], false, true, 0.78f))
                {
                    switch (i)
                    {
                        case 0: StartSetup(GameSetupMode.PlayVsAI); break;
                        case 1: StartSetup(GameSetupMode.LocalTwoPlayers); break;
                        case 2: StartSetup(GameSetupMode.FreePlay); break;
                        case 3: StartSetup(GameSetupMode.AnalysisBoard); break;
                        case 4: StartPuzzle(0, false); break;
                        case 5: StartPuzzle(0, true); break;
                        case 6: StartOpening(OpeningManager.All[0], 0); break;
                        case 7: GoToScreen(ChessScreen.Statistics); break;
                        default: GoToScreen(ChessScreen.Options); break;
                    }
                }
            }
            if (Button(ui, 58f, 626f, 168f, 34f, "EXIT", false, true, 0.7f)) Context?.Exit();
            Label(ui, "F8 " + SampleLocalization.CurrentLanguageName, 214f, 638f, TextMuted, 0.62f, UiTextAlign.Right, false);

            UiWidgets.Panel(ui, 440f, 120f, 286f, 568f, Theme, false, true);
            Label(ui, "LIBRARY & TOOLS", 458f, 134f, AccentGold, 0.66f, UiTextAlign.Left, false);
            SavedGame recent = _config.MostRecentSaved();
            if (Button(ui, 458f, 160f, 250f, 36f, "CONTINUE", false, recent != null, 0.75f) && recent != null) LoadSavedGame(recent.Id);
            Label(ui, recent != null ? recent.Name : "No saved game yet", 458f, 202f, TextMuted, 0.62f, UiTextAlign.Left, false);
            if (Button(ui, 458f, 236f, 250f, 36f, "SAVED GAMES", false, true, 0.75f)) GoToScreen(ChessScreen.SavedGames);
            if (Button(ui, 458f, 282f, 250f, 36f, "IMPORT PGN / FEN", false, true, 0.75f)) OpenImportScreen();
            if (Button(ui, 458f, 328f, 250f, 36f, "POSITION EDITOR", false, true, 0.75f))
            {
                _editorPosition = ChessPosition.StartPosition();
                _editorMessage = EditorValidationText();
                _textBuffer = FENManager.ToFen(_editorPosition);
                GoToScreen(ChessScreen.Editor);
            }
            Label(ui, "Current profile", 458f, 392f, AccentGold, 0.66f, UiTextAlign.Left, false);
            Label(ui, "Estimated rating  " + _config.Stats.EstimatedRating, 458f, 416f, TextMain, 0.7f, UiTextAlign.Left, false);
            Label(ui, "Wins " + _config.Stats.Wins + "   Losses " + _config.Stats.Losses + "   Draws " + _config.Stats.Draws, 458f, 442f, TextMain, 0.66f, UiTextAlign.Left, false);
            Label(ui, "Puzzles solved  " + _config.Stats.PuzzlesSolved + " / " + PuzzleManager.All.Count, 458f, 468f, TextMain, 0.66f, UiTextAlign.Left, false);
            Label(ui, "Games saved  " + _config.Data.SavedGames.Count + " / 12", 458f, 494f, TextMain, 0.66f, UiTextAlign.Left, false);
            Label(ui, "Theme: " + _config.Palette.Name, 458f, 520f, AccentBlue, 0.66f, UiTextAlign.Left, false);
            DrawWrapped(ui, "Estimated rating is an orientation value calculated from games against the AI; it is not an official FIDE rating.", 458f, 552f, 250f, TextMuted, 0.62f, 4, false);

            DrawDecorativeBoard(ui, 780f, 142f, 424f);
            Label(ui, "GRANDMASTER CHESS", 780f, 586f, AccentGold, 0.9f, UiTextAlign.Left, false);
            Label(ui, "Mouse: select, drag or drop. Keys: arrows review, Esc pause/menu, F8 language, F11 fullscreen.", 780f, 616f, TextMuted, 0.62f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the play setup using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlaySetup(UiBatch ui)
        {
            Label(ui, "NEW GAME", 46f, 28f, AccentGold, 1.45f);
            Label(ui, "Configure the mode, side, engine level, clock and starting position.", 48f, 76f, TextMuted, 0.7f);

            UiWidgets.Panel(ui, 40f, 108f, 560f, 584f, Theme, false, true);
            Label(ui, "GAME MODE", 62f, 124f, AccentGold, 0.68f);
            string[] modes = { "PLAY VS AI", "TWO PLAYERS", "FREE PLAY", "ANALYSIS BOARD" };
            for (int i = 0; i < modes.Length; i++)
            {
                bool sel = (int)_setupMode == i;
                if (Button(ui, 62f + i * 128f, 150f, 120f, 34f, modes[i], sel, true, 0.66f))
                    _setupMode = (GameSetupMode)i;
            }

            Label(ui, "PLAY AS", 62f, 204f, AccentGold, 0.68f);
            bool colorRelevant = _setupMode == GameSetupMode.PlayVsAI;
            if (Button(ui, 62f, 230f, 148f, 36f, "WHITE", _setupColor == PieceColor.White, colorRelevant, 0.72f)) _setupColor = PieceColor.White;
            if (Button(ui, 222f, 230f, 148f, 36f, "BLACK", _setupColor == PieceColor.Black, colorRelevant, 0.72f)) _setupColor = PieceColor.Black;
            if (Button(ui, 382f, 230f, 148f, 36f, "RANDOM", _setupColor == PieceColor.None, colorRelevant, 0.72f)) _setupColor = PieceColor.None;

            Label(ui, "ENGINE DIFFICULTY", 62f, 284f, AccentGold, 0.68f);
            for (int i = 0; i < 6; i++)
            {
                DifficultyLevel lvl = (DifficultyLevel)(i + 1);
                bool sel = _setupDifficulty == lvl;
                if (Button(ui, 62f + i * 84f, 310f, 78f, 34f, EngineName(lvl), sel, _setupMode == GameSetupMode.PlayVsAI, 0.65f))
                    _setupDifficulty = lvl;
            }
            EngineProfile profile = ChessEngine.GetProfile(_setupDifficulty);
            DrawWrapped(ui, profile.Description, 62f, 354f, 490f, TextMuted, 0.64f, 2, false);

            Label(ui, "TIME CONTROL", 62f, 398f, AccentGold, 0.68f);
            bool timeRelevant = _setupMode == GameSetupMode.PlayVsAI || _setupMode == GameSetupMode.LocalTwoPlayers;
            if (Button(ui, 62f, 424f, 44f, 34f, "<", false, timeRelevant && _setupTimeIndex > 0, 0.8f, false, false)) _setupTimeIndex--;
            Label(ui, PresetTimeNames[Math.Max(0, Math.Min(PresetTimeNames.Length - 1, _setupTimeIndex))], 118f, 433f, TextMain, 0.78f, UiTextAlign.Left, false);
            if (Button(ui, 470f, 424f, 44f, 34f, ">", false, timeRelevant && _setupTimeIndex < PresetTimeNames.Length - 1, 0.8f, false, false)) _setupTimeIndex++;
            if (_setupTimeIndex == PresetTimeNames.Length - 1)
            {
                Label(ui, "Minutes", 62f, 474f, TextMuted, 0.66f);
                if (Button(ui, 160f, 466f, 32f, 28f, "-", false, true, 0.8f, false, false)) _customMinutes = Math.Max(1, _customMinutes - 1);
                Label(ui, _customMinutes.ToString(CultureInfo.InvariantCulture), 198f, 472f, TextMain, 0.72f, UiTextAlign.Center, false);
                if (Button(ui, 232f, 466f, 32f, 28f, "+", false, true, 0.8f, false, false)) _customMinutes = Math.Min(180, _customMinutes + 1);
                Label(ui, "Increment (s)", 290f, 474f, TextMuted, 0.66f);
                if (Button(ui, 404f, 466f, 32f, 28f, "-", false, true, 0.8f, false, false)) _customIncrement = Math.Max(0, _customIncrement - 1);
                Label(ui, _customIncrement.ToString(CultureInfo.InvariantCulture), 442f, 472f, TextMain, 0.72f, UiTextAlign.Center, false);
                if (Button(ui, 476f, 466f, 32f, 28f, "+", false, true, 0.8f, false, false)) _customIncrement = Math.Min(60, _customIncrement + 1);
            }
            else DrawWrapped(ui, TimeDescription(_setupTimeIndex), 62f, 470f, 490f, TextMuted, 0.64f, 2, false);

            Label(ui, "STARTING POSITION", 62f, 528f, AccentGold, 0.68f);
            if (Button(ui, 62f, 554f, 150f, 32f, "STANDARD", !_setupCustomFen, true, 0.68f)) { _setupCustomFen = false; _setupFen = FENManager.StartFen; }
            if (Button(ui, 222f, 554f, 150f, 32f, "CUSTOM FEN", _setupCustomFen, true, 0.68f))
            { _setupCustomFen = true; if (string.IsNullOrWhiteSpace(_textBuffer)) _textBuffer = _setupFen; }
            if (Button(ui, 382f, 554f, 150f, 32f, "EDIT FEN", false, _setupCustomFen, 0.68f))
            { _textFocus = TextFocus.SetupFen; _textBuffer = _setupFen; _shift = false; }
            string shownFen = _setupCustomFen ? (_textFocus == TextFocus.SetupFen ? _textBuffer : _setupFen) : FENManager.StartFen;
            DrawWrapped(ui, shownFen, 62f, 596f, 490f, TextMuted, 0.62f, 2, false);

            if (Button(ui, 62f, 642f, 246f, 38f, "START GAME", true, true, 0.84f)) StartSetupGame();
            if (Button(ui, 324f, 642f, 236f, 38f, "BACK", false, true, 0.78f)) GoToScreen(ChessScreen.MainMenu);

            UiWidgets.Panel(ui, 620f, 108f, 620f, 584f, Theme, false, true);
            Label(ui, "SELECTED CONFIGURATION", 644f, 124f, AccentGold, 0.7f);
            Label(ui, ModeDisplayName(_setupMode), 644f, 156f, TextMain, 0.95f, UiTextAlign.Left, false);
            Label(ui, "AI: " + EngineName(_setupDifficulty) + "  •  " + (colorRelevant ? (_setupColor == PieceColor.None ? "Random color" : _setupColor == PieceColor.White ? "White" : "Black") : "Local control"), 644f, 194f, TextMuted, 0.68f, UiTextAlign.Left, false);
            Label(ui, "Clock: " + (timeRelevant ? SelectedTimeControl().ToString() : "No clock"), 644f, 222f, TextMuted, 0.68f, UiTextAlign.Left, false);
            Label(ui, "FEN: " + (string.IsNullOrEmpty(shownFen) ? "-" : shownFen), 644f, 250f, TextMuted, 0.58f, UiTextAlign.Left, false);
            DrawWrapped(ui, SetupHelp(_setupMode), 644f, 292f, 560f, TextMain, 0.72f, 6, false);
            DrawDecorativeBoard(ui, 716f, 376f, 400f);
        }

        /// <summary>
        /// Engines the name using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        private static string EngineName(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.Beginner: return "Beginner";
                case DifficultyLevel.Easy: return "Easy";
                case DifficultyLevel.Normal: return "Normal";
                case DifficultyLevel.Hard: return "Hard";
                case DifficultyLevel.Expert: return "Expert";
                default: return "Master";
            }
        }

        /// <summary>
        /// Modes the display name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string ModeDisplayName(GameSetupMode mode)
        {
            switch (mode)
            {
                case GameSetupMode.PlayVsAI: return "Player vs AI";
                case GameSetupMode.LocalTwoPlayers: return "Local multiplayer";
                case GameSetupMode.AnalysisBoard: return "Analysis board";
                default: return "Free play";
            }
        }

        /// <summary>
        /// Times the description using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The string</returns>
        private static string TimeDescription(int index)
        {
            switch (index)
            {
                case 0: return "No clock. Take as long as you like.";
                case 1: return "Bullet 1+0: one minute each, no increment.";
                case 2: return "Blitz 3+2: three minutes each with a two-second increment.";
                case 3: return "Blitz 5+0: five minutes each, no increment.";
                case 4: return "Rapid 10+5: ten minutes each with a five-second increment.";
                case 5: return "Rapid 15+10: fifteen minutes each with a ten-second increment.";
                case 6: return "Classical 30+0: thirty minutes each, no increment.";
                default: return "Custom clock: choose minutes and increment below.";
            }
        }

        /// <summary>
        /// Setup the help using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string SetupHelp(GameSetupMode mode)
        {
            switch (mode)
            {
                case GameSetupMode.PlayVsAI:
                    return "Choose your color, engine difficulty and clock. The engine searches in a background task using iterative deepening alpha-beta, quiescence and a transposition table. Its evaluation is an estimate, not mathematical truth.";
                case GameSetupMode.LocalTwoPlayers:
                    return "Two players share the same board. Click or drag pieces to move, undo in the bottom bar and use the clocks to control the game. Every legal rule, including castling, en passant, promotion and draw claims, is enforced by the engine.";
                case GameSetupMode.AnalysisBoard:
                    return "Explore any position freely for both sides. The evaluation bar and engine suggestions are estimates. Navigate history with arrow keys or bottom-bar buttons and classify moves by comparing them with the engine's choice.";
                default:
                    return "Free play starts from the chosen position with no clocks and no AI. Undo and arbitrary moves are allowed for study, experiments or casual play.";
            }
        }

        /// <summary>
        /// Draws the puzzle screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPuzzleScreen(UiBatch ui)
        {
            if (_puzzle == null || _match == null) { GoToScreen(ChessScreen.MainMenu); return; }
            bool lesson = _screen == ChessScreen.Training;
            Label(ui, lesson ? "TRAINING ROOM" : "PUZZLE CHALLENGE", 40f, 22f, AccentGold, 1.25f, UiTextAlign.Left, false);
            Label(ui, lesson ? _activeLesson?.Title ?? "Training" : _puzzle.Puzzle.CategoryName + "  •  " + _puzzle.Puzzle.Difficulty + "/5", 40f, 54f, TextMuted, 0.7f, UiTextAlign.Left, false);
            DrawBoard(ui, false, false);
            DrawPuzzlePanel(ui, lesson);
        }

        /// <summary>
        /// Draws the puzzle panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lesson">The lesson</param>
        private void DrawPuzzlePanel(UiBatch ui, bool lesson)
        {
            UiWidgets.Panel(ui, PanelX, PanelY, PanelW, PanelH, Theme, false, true);
            PuzzleDefinition p = _puzzle.Puzzle;
            Label(ui, lesson ? _activeLesson.Title : p.Title, PanelX + 20f, PanelY + 14f, AccentGold, 0.95f, UiTextAlign.Left, false);
            Label(ui, p.CategoryName + "  •  " + p.Difficulty + "/5  •  " + p.Points + " pts", PanelX + 20f, PanelY + 44f, AccentBlue, 0.7f, UiTextAlign.Left, false);
            Color sideColor = _match.SideToMove == PieceColor.White ? new Color(245, 240, 225, 255) : new Color(180, 190, 205, 255);
            Label(ui, (lesson ? "TASK" : "SIDE TO MOVE") + ": " + (_match.SideToMove == PieceColor.White ? "White" : "Black"), PanelX + 20f, PanelY + 70f, sideColor, 0.72f, UiTextAlign.Left, false);
            if (lesson) DrawWrapped(ui, _activeLesson.Concept, PanelX + 20f, PanelY + 96f, PanelW - 40f, TextMain, 0.72f, 3, false);
            else DrawWrapped(ui, "Find the right continuation. Only legal moves are accepted; incorrect attempts can be restarted without penalty.", PanelX + 20f, PanelY + 96f, PanelW - 40f, TextMuted, 0.68f, 3, false);

            float fy = PanelY + 150f;
            UiWidgets.Panel(ui, PanelX + 14f, fy, PanelW - 28f, 132f, Theme, false, false);
            Color feedbackColor = _puzzle.Solved ? PositiveGreen : _puzzle.Failed ? NegativeRed : TextMain;
            Label(ui, _puzzle.Solved ? "PUZZLE SOLVED" : _puzzle.Failed ? "TRY AGAIN" : "POSITION", PanelX + 28f, fy + 10f, feedbackColor, 0.72f, UiTextAlign.Left, false);
            DrawWrapped(ui, _puzzle.Feedback, PanelX + 28f, fy + 34f, PanelW - 56f, feedbackColor, 0.68f, 5, false);
            if (_puzzle.Solved)
                Label(ui, "Earned points: " + _puzzle.EarnedPoints() + "   Best: " + (_config.Data.PuzzleScores.TryGetValue(p.Id, out int best) ? best : 0), PanelX + 28f, fy + 114f, AccentGold, 0.65f, UiTextAlign.Left, false);

            if (Button(ui, PanelX + 16f, fy + 140f, 132f, 36f, "HINT", false, !_puzzle.Solved && !_puzzle.Failed, 0.72f)) ShowPuzzleHint();
            if (Button(ui, PanelX + 160f, fy + 140f, 132f, 36f, "RESTART", false, true, 0.72f)) RestartPuzzle();
            if (Button(ui, PanelX + 304f, fy + 140f, 160f, 36f, "NEXT PUZZLE", false, true, 0.72f)) NextPuzzle();
            if (Button(ui, PanelX + 476f, fy + 140f, 116f, 36f, "BACK", false, true, 0.7f)) GoToScreen(ChessScreen.MainMenu);

            float ly = fy + 188f;
            Label(ui, lesson ? "LESSON LIBRARY" : "PUZZLE LIBRARY", PanelX + 20f, ly, AccentGold, 0.68f, UiTextAlign.Left, false);
            ly += 22f;
            if (!lesson)
            {
                IReadOnlyList<PuzzleDefinition> all = PuzzleManager.All;
                for (int i = 0; i < all.Count; i++)
                {
                    int col = i % 2, row = i / 2;
                    float bx = PanelX + 16f + col * 292f, by = ly + row * 32f;
                    bool completed = _config.Data.CompletedPuzzles.Contains(all[i].Id);
                    string label = (i + 1).ToString("00", CultureInfo.InvariantCulture) + "  " + all[i].CategoryName + (completed ? "  ✓" : string.Empty);
                    if (Button(ui, bx, by, 284f, 28f, label, i == _puzzleIndex, true, 0.62f, false, false)) StartPuzzle(i, false);
                }
            }
            else
            {
                IReadOnlyList<TrainingLesson> all = TrainingManager.All;
                for (int i = 0; i < all.Count; i++)
                {
                    int col = i % 2, row = i / 2;
                    bool completed = _config.Data.CompletedLessons.Contains(all[i].Exercise.Id);
                    string label = all[i].Title + (completed ? " ✓" : string.Empty);
                    if (Button(ui, PanelX + 16f + col * 292f, ly + row * 36f, 284f, 32f, label, i == _puzzleIndex, true, 0.63f, false, false)) StartPuzzle(i, true);
                }
                if (_puzzle != null)
                    Label(ui, "Solved lessons: " + _config.Data.CompletedLessons.Count + " / " + TrainingManager.All.Count, PanelX + 20f, ly + 124f, TextMuted, 0.66f, UiTextAlign.Left, false);
            }
        }

        /// <summary>
        /// Draws the statistics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatistics(UiBatch ui)
        {
            Label(ui, "STATISTICS & PROGRESSION", 44f, 28f, AccentGold, 1.4f);
            Label(ui, "All values are stored locally. The rating is an orientation estimate, not an official FIDE rating.", 46f, 76f, TextMuted, 0.7f);
            PlayerStatistics st = _config.Stats;

            UiWidgets.Panel(ui, 40f, 108f, 560f, 580f, Theme, false, true);
            Label(ui, "PLAYER PROFILE", 62f, 124f, AccentGold, 0.76f);
            DrawStatRow(ui, "Estimated rating", st.EstimatedRating.ToString(CultureInfo.InvariantCulture), 62f, 160f);
            DrawStatRow(ui, "Games played", st.GamesPlayed.ToString(CultureInfo.InvariantCulture), 62f, 194f);
            DrawStatRow(ui, "Wins / Losses / Draws", st.Wins + " / " + st.Losses + " / " + st.Draws, 62f, 228f);
            DrawStatRow(ui, "Win rate", st.WinRate.ToString("0.0", CultureInfo.InvariantCulture) + "%", 62f, 262f);
            DrawStatRow(ui, "Total play time", FormatDuration(st.ElapsedSeconds), 62f, 296f);
            DrawStatRow(ui, "Moves played", st.MovesPlayed.ToString(CultureInfo.InvariantCulture), 62f, 330f);
            DrawStatRow(ui, "Puzzles solved", st.PuzzlesSolved + " / " + PuzzleManager.All.Count, 62f, 364f);
            DrawStatRow(ui, "Puzzle points", st.PuzzlePoints.ToString(CultureInfo.InvariantCulture), 62f, 398f);
            DrawStatRow(ui, "Puzzle streak (best)", st.CurrentPuzzleStreak + " / " + st.BestPuzzleStreak, 62f, 432f);
            DrawStatRow(ui, "Highest difficulty beaten", st.HighestDifficultyBeaten <= 0 ? "-" : EngineName((DifficultyLevel)st.HighestDifficultyBeaten), 62f, 466f);
            DrawStatRow(ui, "Lessons completed", _config.Data.CompletedLessons.Count + " / " + TrainingManager.All.Count, 62f, 500f);
            Label(ui, "WIN RATE", 62f, 544f, TextMuted, 0.66f);
            UiWidgets.ProgressBar(ui, 62f, 568f, 490f, 14f, (float)(st.WinRate / 100.0), AccentGold, Theme);
            Label(ui, "RATING TREND (ORIENTATION)", 62f, 596f, TextMuted, 0.62f);
            DrawRatingTrend(ui, 62f, 620f, 490f, 34f, st);
            Label(ui, StatisticsManager.ProgressSummary(st), 62f, 660f, TextMain, 0.62f, UiTextAlign.Left, false);

            UiWidgets.Panel(ui, 620f, 108f, 620f, 580f, Theme, false, true);
            Label(ui, "ACHIEVEMENTS  " + st.Achievements.Count + " / " + SaveManager.Achievements.Length, 644f, 124f, AccentGold, 0.76f);
            for (int i = 0; i < SaveManager.Achievements.Length; i++)
            {
                AchievementDefinition a = SaveManager.Achievements[i];
                bool unlocked = st.Achievements.Contains(a.Id);
                float y = 162f + i * 54f;
                UiWidgets.Panel(ui, 642f, y, 576f, 46f, Theme, unlocked, false);
                Image icon = GetImage("Icons/icon_trophy.bmp");
                if (icon != null) ui.Image(icon, 650f, y + 5f, 34f, 34f, new Color(255, 255, 255, unlocked ? 255 : 80));
                Label(ui, a.Title, 696f, y + 5f, unlocked ? AccentGold : TextMuted, 0.7f, UiTextAlign.Left, false);
                Label(ui, unlocked ? a.Description : "Locked - " + a.Description, 696f, y + 24f, unlocked ? TextMain : TextMuted, 0.62f, UiTextAlign.Left, false);
            }
            if (Button(ui, 1082f, 24f, 154f, 36f, "BACK", false, true, 0.74f)) GoToScreen(ChessScreen.MainMenu);
        }

        /// <summary>
        /// Draws the rating trend using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="st">The st</param>
        private void DrawRatingTrend(UiBatch ui, float x, float y, float w, float h, PlayerStatistics st)
        {
            ui.Rect(x, y, w, h, new Color(8, 9, 14, 210));
            if (st.RatingHistory.Count < 2)
            {
                Label(ui, st.RatingHistory.Count == 1 ? "First rated game: " + st.RatingHistory[0] : "Play games against the AI to build a trend.", x + 8f, y + 9f, TextMuted, 0.62f, UiTextAlign.Left, false);
                return;
            }
            int min = int.MaxValue, max = int.MinValue;
            for (int i = 0; i < st.RatingHistory.Count; i++) { min = Math.Min(min, st.RatingHistory[i]); max = Math.Max(max, st.RatingHistory[i]); }
            if (max - min < 40) { int mid = (min + max) / 2; min = mid - 20; max = mid + 20; }
            float px = 0f, py = 0f;
            for (int i = 0; i < st.RatingHistory.Count; i++)
            {
                float nx = x + 8f + (w - 16f) * (st.RatingHistory.Count == 1 ? 0f : (float)i / (st.RatingHistory.Count - 1));
                float ny = y + h - 5f - (h - 10f) * ((st.RatingHistory[i] - min) / (float)(max - min));
                if (i > 0) ui.Line(px, py, nx, ny, 2f, AccentBlue);
                ui.Rect(nx - 2f, ny - 2f, 4f, 4f, i == st.RatingHistory.Count - 1 ? AccentGold : AccentBlue);
                px = nx; py = ny;
            }
            Label(ui, max.ToString(CultureInfo.InvariantCulture), x + w - 6f, y + 2f, TextMuted, 0.55f, UiTextAlign.Right, false);
            Label(ui, min.ToString(CultureInfo.InvariantCulture), x + w - 6f, y + h - 14f, TextMuted, 0.55f, UiTextAlign.Right, false);
        }

        /// <summary>
        /// Draws the stat row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawStatRow(UiBatch ui, string label, string value, float x, float y)
        {
            ui.Rect(x, y + 26f, 492f, 1f, new Color(255, 255, 255, 20));
            Label(ui, label, x, y + 2f, TextMuted, 0.68f, UiTextAlign.Left, false);
            Label(ui, value, x + 492f, y + 2f, TextMain, 0.7f, UiTextAlign.Right, false);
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
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptions(UiBatch ui)
        {
            Label(ui, "OPTIONS & ACCESSIBILITY", 44f, 28f, AccentGold, 1.4f);
            Label(ui, "Visual themes, independent audio volumes, board helpers and board interaction settings.", 46f, 76f, TextMuted, 0.7f);
            ChessSettings s = _config.Settings;

            UiWidgets.Panel(ui, 40f, 108f, 592f, 580f, Theme, false, true);
            Label(ui, "VISUAL THEME", 62f, 124f, AccentGold, 0.72f);
            if (Button(ui, 62f, 150f, 46f, 36f, "<", false, true, 0.85f, false, false)) s.Theme = BoardThemes.Previous(s.Theme);
            Label(ui, _config.Palette.Name, 122f, 158f, TextMain, 0.86f, UiTextAlign.Left, false);
            if (Button(ui, 528f, 150f, 46f, 36f, ">", false, true, 0.85f, false, false)) s.Theme = BoardThemes.Next(s.Theme);
            DrawThemePreview(ui, 62f, 198f, 510f, 130f);

            Label(ui, "AUDIO", 62f, 348f, AccentGold, 0.72f);
            DrawVolumeSlider(ui, 62f, 376f, 456f, "Music volume", s.MusicVolume, SliderDrag.Music);
            DrawVolumeSlider(ui, 62f, 428f, 456f, "Sound effects volume", s.SfxVolume, SliderDrag.Sfx);
            if (Button(ui, 536f, 376f, 28f, 26f, "-", false, true, 0.75f, false, false)) s.MusicVolume = Math.Max(0, s.MusicVolume - 5);
            if (Button(ui, 536f, 428f, 28f, 26f, "-", false, true, 0.75f, false, false)) s.SfxVolume = Math.Max(0, s.SfxVolume - 5);
            DrawWrapped(ui, "Volume sliders update music and effects independently. Click or drag the track, or use minus/plus buttons.", 62f, 482f, 510f, TextMuted, 0.64f, 2, false);

            Label(ui, "BOARD HELPERS", 62f, 524f, AccentGold, 0.72f);
            DrawToggle(ui, 62f, 550f, 246f, 30f, "Coordinates", s.ShowCoordinates);
            DrawToggle(ui, 320f, 550f, 246f, 30f, "Legal move dots", s.ShowLegalMoves);
            DrawToggle(ui, 62f, 588f, 246f, 30f, "Evaluation bar", s.ShowEvaluation);
            DrawToggle(ui, 320f, 588f, 246f, 30f, "Piece animations", s.Animations);
            DrawToggle(ui, 62f, 626f, 246f, 30f, "Auto-promote to queen", s.AutoPromoteQueen);
            DrawToggle(ui, 320f, 626f, 246f, 30f, "Training hints", s.ShowHints);

            UiWidgets.Panel(ui, 652f, 108f, 588f, 580f, Theme, false, true);
            Label(ui, "GAMEPLAY & LANGUAGE", 674f, 124f, AccentGold, 0.72f);
            Label(ui, "Default AI difficulty", 674f, 160f, TextMuted, 0.68f);
            if (Button(ui, 674f, 186f, 44f, 34f, "<", false, true, 0.82f, false, false)) s.DefaultDifficulty = (DifficultyLevel)Math.Max(1, (int)s.DefaultDifficulty - 1);
            Label(ui, EngineName(s.DefaultDifficulty), 734f, 194f, TextMain, 0.8f, UiTextAlign.Center, false);
            if (Button(ui, 824f, 186f, 44f, 34f, ">", false, true, 0.82f, false, false)) s.DefaultDifficulty = (DifficultyLevel)Math.Min(6, (int)s.DefaultDifficulty + 1);
            Label(ui, "Language: " + SampleLocalization.CurrentLanguageName + "  (F8 to change)", 674f, 238f, AccentBlue, 0.68f, UiTextAlign.Left, false);
            DrawWrapped(ui, "Grandmaster Chess includes six visual board themes, coordinate and legal-move indicators, piece animation toggle, auto-queen promotion and independent music/SFX volumes. All settings persist between sessions.", 674f, 276f, 532f, TextMain, 0.7f, 5, false);

            if (Button(ui, 674f, 382f, 252f, 38f, "RESTORE DEFAULTS", false, true, 0.7f))
            {
                _config.Data.Settings = new ChessSettings();
                Toast("Default settings restored.");
            }
            if (Button(ui, 942f, 382f, 252f, 38f, "SAVE & BACK", true, true, 0.78f))
            {
                _config.Save();
                GoToScreen(ChessScreen.MainMenu);
            }
            Label(ui, "Controls", 674f, 446f, AccentGold, 0.72f, UiTextAlign.Left, false);
            string[] help =
            {
                "Mouse: click a piece, then a destination, or drag and drop it.",
                "Arrow Left / Right: browse history or the current opening.",
                "U: undo in a game    F: offer or claim a draw.",
                "F5: save game    H: hint in puzzles    R: restart puzzle.",
                "Escape: cancel selection, pause or return to the menu.",
                "F8: English / Español / Français     F11: fullscreen."
            };
            for (int i = 0; i < help.Length; i++) Label(ui, help[i], 674f, 474f + i * 30f, TextMain, 0.68f, UiTextAlign.Left, false);
            if (Button(ui, 674f, 650f, 180f, 36f, "BACK", false, true, 0.75f)) { _config.Save(); GoToScreen(ChessScreen.MainMenu); }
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
            BoardPalette pal = _config.Palette;
            string[] rows = { "rnbqkbnr", "pppppppp", "........", "........", "........", "........", "PPPPPPPP", "RNBQKBNR" };
            float cell = h / 8f * 0.92f;
            float totalW = cell * 8f;
            float offsetX = x + (w - totalW) * 0.5f;
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    ui.Rect(offsetX + c * cell, y + r * cell, cell, cell, ToColor(((r + c) & 1) == 0 ? pal.Light : pal.Dark));
                    if (Piece.TryFromChar(rows[r][c], out Piece p))
                        DrawPiece(ui, p, offsetX + c * cell + 1f, y + r * cell + 1f, cell - 2f, 245, 1f);
                }
            ui.Outline(offsetX, y, totalW, h * 0.92f, 2f, ToColor(pal.Frame));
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
        /// <param name="kind">The kind</param>
        private void DrawVolumeSlider(UiBatch ui, float x, float y, float w, string label, int value, SliderDrag kind)
        {
            _sliderX = x; _sliderW = w;
            float trackY = y + 30f;
            Label(ui, label, x, y, TextMain, 0.7f, UiTextAlign.Left, false);
            Label(ui, value.ToString(CultureInfo.InvariantCulture) + "%", x + w, y, AccentGold, 0.7f, UiTextAlign.Right, false);
            ui.Rect(x, trackY, w, 12f, new Color(8, 9, 14, 255));
            float fraction = Math.Max(0f, Math.Min(1f, value / 100f));
            ui.Rect(x + 1f, trackY + 1f, Math.Max(3f, (w - 2f) * fraction), 10f, kind == SliderDrag.Music ? AccentBlue : AccentGold);
            ui.Rect(x + (w - 10f) * fraction, trackY - 3f, 10f, 18f, new Color(255, 255, 255, 235));
            if ((_leftPressed || _leftDown) && _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= trackY - 8f && _mouseY <= trackY + 20f)
            {
                _sliderDrag = kind;
                int v = (int)Math.Round(Math.Max(0f, Math.Min(1f, (_mouseX - x) / w)) * 100f);
                if (kind == SliderDrag.Music) _config.Settings.MusicVolume = v; else _config.Settings.SfxVolume = v;
                _leftPressed = false;
            }
            if (Button(ui, x + w + 28f, y + 8f, 28f, 26f, "+", false, true, 0.72f, false, false))
            {
                if (kind == SliderDrag.Music) _config.Settings.MusicVolume = Math.Min(100, _config.Settings.MusicVolume + 5);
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
        private void DrawToggle(UiBatch ui, float x, float y, float w, float h, string label, bool on)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, 0.66f);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_toggle.wav", 0.5f);
                ToggleSetting(label);
            }
        }

        /// <summary>
        /// Toggles the setting using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        private void ToggleSetting(string label)
        {
            ChessSettings s = _config.Settings;
            switch (label)
            {
                case "Coordinates": s.ShowCoordinates = !s.ShowCoordinates; break;
                case "Legal move dots": s.ShowLegalMoves = !s.ShowLegalMoves; break;
                case "Evaluation bar": s.ShowEvaluation = !s.ShowEvaluation; break;
                case "Piece animations": s.Animations = !s.Animations; break;
                case "Auto-promote to queen": s.AutoPromoteQueen = !s.AutoPromoteQueen; break;
                default: s.ShowHints = !s.ShowHints; break;
            }
        }

        /// <summary>
        /// Draws the saved games using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSavedGames(UiBatch ui)
        {
            Label(ui, "SAVED GAMES & IMPORT / EXPORT", 44f, 26f, AccentGold, 1.36f);
            Label(ui, "Load a saved game, import PGN/FEN text or files, and export the current game.", 46f, 72f, TextMuted, 0.68f);

            UiWidgets.Panel(ui, 40f, 102f, 590f, 586f, Theme, false, true);
            Label(ui, "SAVED GAMES (" + _config.Data.SavedGames.Count + "/12)", 60f, 116f, AccentGold, 0.7f, UiTextAlign.Left, false);
            for (int i = 0; i < _config.Data.SavedGames.Count && i < 12; i++)
            {
                SavedGame g = _config.Data.SavedGames[i];
                float y = 146f + i * 32f;
                if (Button(ui, 58f, y, 466f, 27f, g.Name + "  •  " + g.SavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), false, true, 0.62f, false, false))
                    LoadSavedGame(g.Id);
                if (Button(ui, 530f, y, 76f, 27f, "DELETE", false, true, 0.62f)) _config.DeleteSaved(g.Id);
            }
            if (_config.Data.SavedGames.Count == 0)
                DrawWrapped(ui, "No saved games yet. Start a game, save it with F5 or the SAVE button, and it will appear here and in Continue.", 60f, 154f, 540f, TextMuted, 0.68f, 3, false);

            Label(ui, "EXPORT CURRENT", 60f, 552f, AccentGold, 0.68f, UiTextAlign.Left, false);
            bool hasExportable = _match != null && _match.Mode != GameMode.Opening;
            if (Button(ui, 60f, 578f, 190f, 34f, "EXPORT PGN", false, hasExportable, 0.68f)) ExportCurrent("pgn");
            if (Button(ui, 262f, 578f, 190f, 34f, "EXPORT FEN", false, hasExportable, 0.68f)) ExportCurrent("fen");
            Label(ui, hasExportable ? "Current: " + _match.WhiteName + " vs " + _match.BlackName : "Open a game to export it.", 60f, 622f, TextMuted, 0.62f, UiTextAlign.Left, false);
            Label(ui, "Exported files", 60f, 650f, TextMuted, 0.62f, UiTextAlign.Left, false);
            List<string> exports = SaveManager.ListExports(_config.Directory);

            UiWidgets.Panel(ui, 650f, 102f, 590f, 586f, Theme, false, true);
            Label(ui, "IMPORT PGN / FEN", 670f, 116f, AccentGold, 0.7f, UiTextAlign.Left, false);
            DrawTextInput(ui, 670f, 148f, 548f, 196f, _textFocus == TextFocus.Import, true);
            DrawWrapped(ui, "Click the text box and type or paste-free edit with the keyboard. Use TAB or SHIFT to switch letter case. Enter on a FEN box loads it; PGN import uses the button below.", 670f, 354f, 548f, TextMuted, 0.62f, 3, false);
            if (Button(ui, 670f, 414f, 130f, 34f, "SHIFT", _shift, _textFocus == TextFocus.Import, 0.7f, false, false)) _shift = !_shift;
            if (Button(ui, 812f, 414f, 120f, 34f, "CLEAR", false, _textFocus == TextFocus.Import, 0.7f)) { _textBuffer = string.Empty; _textFocus = TextFocus.Import; }
            if (Button(ui, 670f, 458f, 260f, 38f, "IMPORT PGN", true, true, 0.72f)) ImportFromText(true);
            if (Button(ui, 946f, 458f, 272f, 38f, "IMPORT FEN", false, true, 0.72f)) ImportFromText(false);

            Label(ui, "EXPORTED FILES IN SAVE FOLDER", 670f, 514f, AccentGold, 0.68f, UiTextAlign.Left, false);
            if (exports.Count == 0) Label(ui, "No exported PGN/FEN files yet.", 670f, 542f, TextMuted, 0.64f, UiTextAlign.Left, false);
            for (int i = 0; i < exports.Count && i < 4; i++)
            {
                string path = exports[i];
                string name = Path.GetFileName(path);
                if (Button(ui, 670f, 538f + i * 28f, 548f, 25f, "LOAD  " + name, false, true, 0.63f, false, false)) ImportFile(path);
            }
            if (Button(ui, 670f, 650f, 180f, 34f, "BACK", false, true, 0.72f)) GoToScreen(ChessScreen.MainMenu);
        }

        /// <summary>
        /// Draws the text input using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="focused">The focused</param>
        /// <param name="forceClick">The force click</param>
        private void DrawTextInput(UiBatch ui, float x, float y, float w, float h, bool focused, bool forceClick)
        {
            UiWidgets.Panel(ui, x, y, w, h, Theme, focused, false);
            bool hover = Hover(x, y, w, h);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                _textFocus = TextFocus.Import;
                _shift = false;
            }
            string display = focused ? _textBuffer : string.Empty;
            if (!focused) Label(ui, "Click here to type FEN or PGN...", x + 12f, y + 12f, TextMuted, 0.68f, UiTextAlign.Left, false);
            else
            {
                string text = display + (((int)(_time * 2.5f)) % 2 == 0 ? "_" : " ");
                DrawWrapped(ui, text, x + 12f, y + 12f, w - 24f, TextMain, 0.62f, (int)((h - 20f) / 22f), false);
            }
            if (focused) Label(ui, "TAB: " + (_shift ? "UPPER" : "lower") + "  •  ENTER: apply  •  ESC: stop typing", x + 12f, y + h - 22f, AccentBlue, 0.58f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the editor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEditor(UiBatch ui)
        {
            Label(ui, "POSITION EDITOR", 40f, 22f, AccentGold, 1.25f, UiTextAlign.Left, false);
            Label(ui, "Click a palette piece, then click board squares to place or erase pieces.", 40f, 54f, TextMuted, 0.68f, UiTextAlign.Left, false);
            DrawBoard(ui, true, false);
            UiWidgets.Panel(ui, PanelX, PanelY, PanelW, PanelH, Theme, false, true);
            Label(ui, "PIECE PALETTE", PanelX + 20f, PanelY + 12f, AccentGold, 0.7f);
            PieceType[] types = { PieceType.Pawn, PieceType.Knight, PieceType.Bishop, PieceType.Rook, PieceType.Queen, PieceType.King };
            for (int i = 0; i < 6; i++)
            {
                Piece white = new Piece(types[i], PieceColor.White);
                Piece black = new Piece(types[i], PieceColor.Black);
                bool selW = !_editorErase && _editorBrush.Equals(white);
                bool selB = !_editorErase && _editorBrush.Equals(black);
                float bx = PanelX + 20f + (i % 3) * 190f;
                float by = PanelY + 40f + (i / 3) * 58f;
                if (Card(ui, bx, by, 180f, 50f, selW || selB))
                {
                    bool clickLeftHalf = _mouseX < bx + 90f;
                    _editorBrush = clickLeftHalf ? white : black;
                    _editorErase = false;
                }
                DrawPiece(ui, white, bx + 12f, by + 6f, 38f, selW ? 255 : 150, 1f);
                DrawPiece(ui, black, bx + 96f, by + 6f, 38f, selB ? 255 : 150, 1f);
                Label(ui, types[i].ToString(), bx + 134f, by + 18f, TextMuted, 0.56f, UiTextAlign.Left, false);
            }
            if (Button(ui, PanelX + 20f, PanelY + 166f, 160f, 32f, "ERASE", _editorErase, true, 0.68f)) { _editorErase = true; }

            PieceColor side = _editorPosition.SideToMove;
            Label(ui, "SIDE TO MOVE", PanelX + 200f, PanelY + 160f, AccentGold, 0.64f);
            if (Button(ui, PanelX + 200f, PanelY + 184f, 130f, 32f, "WHITE", side == PieceColor.White, true, 0.68f)) { _editorPosition.SideToMove = PieceColor.White; _editorPosition.ResetHistoryFromCurrent(); }
            if (Button(ui, PanelX + 340f, PanelY + 184f, 130f, 32f, "BLACK", side == PieceColor.Black, true, 0.68f)) { _editorPosition.SideToMove = PieceColor.Black; _editorPosition.ResetHistoryFromCurrent(); }

            Label(ui, "CASTLING RIGHTS", PanelX + 200f, PanelY + 232f, AccentGold, 0.64f);
            string[] castleNames = { "White O-O", "White O-O-O", "Black O-O", "Black O-O-O" };
            int[] castleBits = { ChessPosition.CastleWhiteKing, ChessPosition.CastleWhiteQueen, ChessPosition.CastleBlackKing, ChessPosition.CastleBlackQueen };
            for (int i = 0; i < 4; i++)
            {
                bool on = (_editorPosition.CastlingRights & castleBits[i]) != 0;
                if (Button(ui, PanelX + 200f + (i % 2) * 196f, PanelY + 258f + (i / 2) * 38f, 186f, 32f, castleNames[i], on, true, 0.62f, false, false))
                {
                    _editorPosition.CastlingRights ^= castleBits[i];
                    _editorPosition.ResetHistoryFromCurrent();
                }
            }

            Label(ui, "EN PASSANT", PanelX + 200f, PanelY + 342f, AccentGold, 0.64f);
            string epName = _editorPosition.EnPassantSquare < 0 ? "none" : ChessMove.SquareName(_editorPosition.EnPassantSquare);
            if (Button(ui, PanelX + 200f, PanelY + 368f, 36f, 30f, "<", false, true, 0.8f, false, false)) CycleEditorEnPassant(-1);
            Label(ui, epName, PanelX + 248f, PanelY + 374f, TextMain, 0.72f, UiTextAlign.Center, false);
            if (Button(ui, PanelX + 310f, PanelY + 368f, 36f, 30f, ">", false, true, 0.8f, false, false)) CycleEditorEnPassant(1);

            Label(ui, "HALFMOVE CLOCK", PanelX + 390f, PanelY + 342f, AccentGold, 0.62f);
            if (Button(ui, PanelX + 390f, PanelY + 368f, 32f, 30f, "-", false, true, 0.8f, false, false)) _editorPosition.HalfmoveClock = Math.Max(0, _editorPosition.HalfmoveClock - 1);
            Label(ui, _editorPosition.HalfmoveClock.ToString(CultureInfo.InvariantCulture), PanelX + 434f, PanelY + 374f, TextMain, 0.7f, UiTextAlign.Center, false);
            if (Button(ui, PanelX + 480f, PanelY + 368f, 32f, 30f, "+", false, true, 0.8f, false, false)) _editorPosition.HalfmoveClock++;

            Label(ui, "MOVE NUMBER", PanelX + 390f, PanelY + 408f, AccentGold, 0.62f);
            if (Button(ui, PanelX + 390f, PanelY + 432f, 32f, 30f, "-", false, true, 0.8f, false, false)) _editorPosition.FullmoveNumber = Math.Max(1, _editorPosition.FullmoveNumber - 1);
            Label(ui, _editorPosition.FullmoveNumber.ToString(CultureInfo.InvariantCulture), PanelX + 434f, PanelY + 438f, TextMain, 0.7f, UiTextAlign.Center, false);
            if (Button(ui, PanelX + 480f, PanelY + 432f, 32f, 30f, "+", false, true, 0.8f, false, false)) _editorPosition.FullmoveNumber++;

            Label(ui, "FEN", PanelX + 20f, PanelY + 444f, AccentGold, 0.64f);
            UiWidgets.Panel(ui, PanelX + 20f, PanelY + 468f, PanelW - 40f, 66f, Theme, _textFocus == TextFocus.EditorFen, false);
            if (Hover(PanelX + 20f, PanelY + 468f, PanelW - 40f, 66f) && _leftPressed)
            {
                _leftPressed = false;
                _textFocus = TextFocus.EditorFen;
                _textBuffer = FENManager.ToFen(_editorPosition);
            }
            string shown = _textFocus == TextFocus.EditorFen ? _textBuffer : FENManager.ToFen(_editorPosition);
            DrawWrapped(ui, shown, PanelX + 30f, PanelY + 478f, PanelW - 62f, TextMain, 0.58f, 3, false);
            if (Button(ui, PanelX + 20f, PanelY + 544f, 130f, 30f, "EDIT FEN", _textFocus == TextFocus.EditorFen, true, 0.64f)) { _textFocus = TextFocus.EditorFen; _textBuffer = FENManager.ToFen(_editorPosition); _shift = false; }
            if (Button(ui, PanelX + 162f, PanelY + 544f, 130f, 30f, "SHIFT", _shift, _textFocus == TextFocus.EditorFen, 0.64f, false, false)) _shift = !_shift;
            if (Button(ui, PanelX + 304f, PanelY + 544f, 130f, 30f, "LOAD FEN", false, true, 0.64f)) { if (_textFocus == TextFocus.EditorFen) { EditorApplyFen(_textBuffer); _textFocus = TextFocus.None; } else EditorApplyFen(FENManager.ToFen(_editorPosition)); }
            if (Button(ui, PanelX + 446f, PanelY + 544f, 140f, 30f, "BACK", false, true, 0.64f)) GoToScreen(ChessScreen.MainMenu);
            Color msgColor = _editorMessage.StartsWith("Position is valid", StringComparison.Ordinal) ? PositiveGreen : TextMuted;
            DrawWrapped(ui, string.IsNullOrEmpty(_editorMessage) ? EditorValidationText() : _editorMessage, PanelX + 20f, PanelY + 584f, PanelW - 40f, msgColor, 0.62f, 2, false);
            if (Button(ui, PanelX + 20f, PanelY + 612f, 270f, 26f, "START FREE PLAY", true, true, 0.64f)) EditorStart(false);
            if (Button(ui, PanelX + 302f, PanelY + 612f, 288f, 26f, "START ANALYSIS", false, true, 0.64f)) EditorStart(true);
        }

        /// <summary>
        /// Cycles the editor en passant using the specified dir
        /// </summary>
        /// <param name="dir">The dir</param>
        private void CycleEditorEnPassant(int dir)
        {
            int current = _editorPosition.EnPassantSquare;
            if (current < 0)
            {
                _editorPosition.EnPassantSquare = dir > 0 ? 16 : 40;
            }
            else
            {
                int rankBase = current < 24 ? 16 : 40;
                int file = current & 7;
                file += dir;
                if (file > 7) { file = 0; rankBase = rankBase == 16 ? 40 : -1; }
                if (file < 0) { file = 7; rankBase = rankBase == 40 ? 16 : -1; }
                _editorPosition.EnPassantSquare = rankBase < 0 ? -1 : rankBase + file;
            }
            _editorPosition.ResetHistoryFromCurrent();
        }

        /// <summary>
        /// Draws the openings screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOpeningsScreen(UiBatch ui)
        {
            if (_match == null || _opening == null) { GoToScreen(ChessScreen.MainMenu); return; }
            Label(ui, "OPENING LIBRARY", 40f, 22f, AccentGold, 1.25f, UiTextAlign.Left, false);
            Label(ui, _opening.Name + "  •  ECO " + _opening.Eco, 40f, 54f, TextMuted, 0.7f, UiTextAlign.Left, false);
            DrawBoard(ui, false, false);
            UiWidgets.Panel(ui, PanelX, PanelY, PanelW, PanelH, Theme, false, true);
            Label(ui, "KNOWN OPENINGS", PanelX + 20f, PanelY + 12f, AccentGold, 0.7f);
            IReadOnlyList<OpeningDefinition> all = OpeningManager.All;
            for (int i = 0; i < all.Count; i++)
            {
                int col = i % 2, row = i / 2;
                float bx = PanelX + 16f + col * 292f, btnY = PanelY + 40f + row * 32f;
                if (Button(ui, bx, btnY, 284f, 28f, all[i].Name, all[i].Id == _opening.Id, true, 0.6f, false, false)) StartOpening(all[i], 0);
            }
            float y = PanelY + 218f;
            UiWidgets.Panel(ui, PanelX + 14f, y, PanelW - 28f, 176f, Theme, false, false);
            Label(ui, _opening.Name, PanelX + 28f, y + 10f, AccentGold, 0.82f, UiTextAlign.Left, false);
            DrawWrapped(ui, _opening.Description, PanelX + 28f, y + 40f, PanelW - 56f, TextMain, 0.68f, 4, false);
            Label(ui, "MAIN LINE", PanelX + 28f, y + 108f, AccentBlue, 0.62f, UiTextAlign.Left, false);
            string moves = string.Empty;
            int cursor = _match.History.CurrentPly;
            for (int i = 0; i < _opening.MovesSan.Count; i++)
            {
                string prefix = (i % 2 == 0) ? (i / 2 + 1) + ". " : string.Empty;
                string token = prefix + _opening.MovesSan[i];
                moves += (i == cursor ? "[" + token + "] " : token + " ");
            }
            DrawWrapped(ui, moves, PanelX + 28f, y + 128f, PanelW - 56f, TextMain, 0.65f, 2, false);

            y += 188f;
            Label(ui, "VARIATIONS", PanelX + 20f, y, AccentGold, 0.68f);
            for (int i = 0; i < _opening.Variations.Count; i++)
                DrawWrapped(ui, "• " + _opening.Variations[i], PanelX + 22f, y + 26f + i * 38f, PanelW - 44f, TextMuted, 0.64f, 2, false);
            y += 118f;
            Label(ui, "RESULTING FEN", PanelX + 20f, y, AccentGold, 0.68f);
            DrawWrapped(ui, _opening.ResultingFen, PanelX + 20f, y + 24f, PanelW - 40f, TextMuted, 0.58f, 2, false);

            float by = PanelY + PanelH - 44f;
            if (Button(ui, PanelX + 16f, by, 86f, 38f, "|<", false, cursor > 0, 0.8f, false, false)) JumpToPly(0);
            if (Button(ui, PanelX + 110f, by, 86f, 38f, "<", false, cursor > 0, 0.8f, false, false)) OpeningStep(-1);
            if (Button(ui, PanelX + 204f, by, 120f, 38f, "NEXT >", false, cursor < _opening.MovesSan.Count || cursor < _match.History.TotalPlies, 0.72f)) OpeningStep(1);
            if (Button(ui, PanelX + 332f, by, 86f, 38f, ">|", false, _match.History.TotalPlies > 0, 0.8f, false, false)) JumpToPly(_match.History.TotalPlies);
            if (Button(ui, PanelX + 426f, by, 168f, 38f, "BACK", false, true, 0.72f)) GoToScreen(ChessScreen.MainMenu);
            Label(ui, "You can also move either side's pieces to explore alternative continuations.", PanelX + 20f, by - 20f, TextMuted, 0.6f, UiTextAlign.Left, false);
        }
    }
}
