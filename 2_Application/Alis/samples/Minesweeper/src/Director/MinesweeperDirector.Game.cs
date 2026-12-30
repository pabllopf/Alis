// --------------------------------------------------------------------------
//  File:MinesweeperDirector.Game.cs
//  Alis: MINESWEEPER EVOLUTION - board renderer, cell states, HUD, animations and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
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
        /// Draws the game screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameScreen(UiBatch ui)
        {
            if (_session == null) { GoToScreen(AppScreen.MainMenu); return; }
            DrawBoard(ui);
            DrawTopBar(ui);
            DrawSidePanel(ui);
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            UiWidgets.Panel(ui, 0f, 0f, 1280f, 68f, GetUiTheme(), false, false);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 10f, 6f, 54f, 54f);
            Label(ui, "MINESWEEPER", 72f, 10f, ToColor(pal.Accent), 1.02f, UiTextAlign.Left, false);
            Label(ui, "EVOLUTION", 74f, 38f, ToColor(pal.AccentSoft), 0.6f, UiTextAlign.Left, false);
            string modeLabel = _session.ModeLabel;
            if (_session.Mode == GameMode.Survival) modeLabel += "  L" + _session.SurvivalLevel;
            UiWidgets.Chip(ui, 258f, 16f, 178f, 34f, T(modeLabel), GetUiTheme(), ToColor(pal.Accent), 0.66f);
            UiWidgets.Chip(ui, 446f, 16f, 202f, 34f, T(_session.DifficultyLabel), GetUiTheme(), ToColor(pal.AccentSoft), 0.66f);

            Image flagIcon = GetImage("Icons/icon_flag.bmp");
            if (flagIcon != null) ui.Image(flagIcon, 666f, 10f, 42f, 42f);
            Label(ui, "MINES LEFT", 714f, 8f, ToColor(pal.MutedText), 0.57f, UiTextAlign.Left, false);
            int remaining = _session.Board.MinesRemaining;
            Color mineColor = remaining < 0 ? ToColor(pal.Danger) : remaining == 0 ? ToColor(pal.Success) : ToColor(pal.SelectedText);
            Label(ui, remaining.ToString(CultureInfo.InvariantCulture), 714f, 25f, mineColor, 1.04f, UiTextAlign.Left, false);
            if (remaining < 0) Label(ui, "surplus", 770f, 36f, ToColor(pal.Danger), 0.56f, UiTextAlign.Left, false);

            Image clockIcon = GetImage("Icons/icon_clock.bmp");
            if (clockIcon != null) ui.Image(clockIcon, 832f, 10f, 42f, 42f);
            Label(ui, _session.HasTimeLimit ? "TIME LEFT" : "TIME", 880f, 8f, ToColor(pal.MutedText), 0.57f, UiTextAlign.Left, false);
            Color timeColor = _session.HasTimeLimit && _session.TimeRemaining <= 15.0 ? ToColor(pal.Danger) : ToColor(pal.SelectedText);
            Label(ui, TimerFormat.Format(_session.DisplayTime), 880f, 27f, timeColor, 1.0f, UiTextAlign.Left, false);

            if (Button(ui, 1012f, 16f, 112f, 36f, "RESTART", false, _session != null, 0.66f)) RequestRestart(false);
            if (_session.IsFinished && _resultDismissed)
            {
                if (Button(ui, 1132f, 16f, 130f, 36f, "RESULT", true, true, 0.68f)) _resultDismissed = false;
            }
            else
            {
                if (Button(ui, 1132f, 16f, 130f, 36f, _paused ? "PAUSED" : "PAUSE", _paused, _session != null && !_session.IsFinished, 0.68f)) PauseGame();
            }
        }

        /// <summary>
        /// Cells the state for using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="isNumber">The is number</param>
        /// <param name="number">The number</param>
        /// <returns>The string</returns>
        private string CellStateFor(int index, out bool isNumber, out int number)
        {
            isNumber = false;
            number = 0;
            MinesweeperBoard board = _session.Board;
            if (board.Status == BoardStatus.Lost)
            {
                if (board.DetonatedIndex == index) return "exploded";
                if (board.IsMineAt(index))
                {
                    if (board.IsFlagged(index)) return "flag";
                    if (_cellAnims.TryGetValue(index, out CellAnimation mineAnim) && mineAnim.Type == CellAnimationType.MineReveal && mineAnim.Delay > 0f) return "hidden";
                    return "mine";
                }
                if (board.IsFlagged(index)) return "wrong";
                if (board.IsRevealedAt(index)) { isNumber = board.AdjacentAt(index) > 0; number = board.AdjacentAt(index); return "revealed"; }
                return "hidden";
            }
            if (board.Status == BoardStatus.Won && board.IsMineAt(index)) return "flag";
            MarkState mark = board.MarkAt(index);
            if (mark == MarkState.Flag) return "flag";
            if (mark == MarkState.Question) return "question";
            if (board.IsRevealedAt(index)) { isNumber = board.AdjacentAt(index) > 0; number = board.AdjacentAt(index); return "revealed"; }
            return "hidden";
        }

        /// <summary>
        /// Draws the cell sprite using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="state">The state</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        /// <param name="scale">The scale</param>
        /// <param name="alpha">The alpha</param>
        private void DrawCellSprite(UiBatch ui, string state, float x, float y, float cell, float scale, int alpha)
        {
            MinesweeperPalette pal = Pal;
            Image sprite = GetImage("Cells/" + pal.Key + "_" + state + ".bmp");
            float size = cell * scale;
            float ox = x + (cell - size) * 0.5f, oy = y + (cell - size) * 0.5f;
            if (sprite != null)
            {
                ui.Image(sprite, ox, oy, size, size, new Color(255, 255, 255, alpha));
                return;
            }
            Rgba fill;
            switch (state)
            {
                case "revealed": fill = pal.Revealed; break;
                case "mine": case "wrong": fill = pal.RevealedAlt; break;
                case "exploded": fill = pal.Exploded; break;
                default: fill = pal.Hidden; break;
            }
            ui.Rect(ox + 1f, oy + 1f, size - 2f, size - 2f, ToColor(fill, alpha));
            if (state == "flag" || state == "wrong") ui.Text(state == "wrong" ? "X" : "F", ox + size * 0.25f, oy + size * 0.2f, ToColor(state == "wrong" ? pal.Danger : pal.Flag, alpha), Math.Max(0.62f, size / 42f), UiTextAlign.Left, false);
            else if (state == "question") ui.Text("?", ox + size * 0.3f, oy + size * 0.2f, ToColor(pal.Question, alpha), Math.Max(0.62f, size / 40f), UiTextAlign.Left, false);
            else if (state == "mine" || state == "exploded") ui.Text("*", ox + size * 0.3f, oy + size * 0.2f, ToColor(pal.Mine, alpha), Math.Max(0.62f, size / 36f), UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBoard(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            MinesweeperBoard board = _session.Board;
            BoardPaletteBackground(ui, pal);
            GetBoardLayout(out float cell, out float startX, out float startY);
            int width = _session.Config.Width, height = _session.Config.Height;
            int colMin = Math.Max(0, (int)Math.Floor((AreaX - startX) / cell));
            int colMax = Math.Min(width - 1, (int)Math.Floor((AreaX + AreaW - startX) / cell));
            int rowMin = Math.Max(0, (int)Math.Floor((AreaY - startY) / cell));
            int rowMax = Math.Min(height - 1, (int)Math.Floor((AreaY + AreaH - startY) / cell));
            if (colMax < colMin) colMax = colMin;
            if (rowMax < rowMin) rowMax = rowMin;

            for (int row = rowMin; row <= rowMax; row++)
            {
                for (int col = colMin; col <= colMax; col++)
                {
                    int index = row * width + col;
                    float x = startX + col * cell;
                    float y = startY + row * cell;
                    string state = CellStateFor(index, out bool isNumber, out int number);
                    float scale = 1f;
                    int alpha = 255;
                    _cellAnims.TryGetValue(index, out CellAnimation anim);
                    if (anim != null && anim.Delay <= 0f)
                    {
                        float p = Math.Max(0f, Math.Min(1f, anim.Elapsed / Math.Max(0.01f, anim.Duration)));
                        switch (anim.Type)
                        {
                            case CellAnimationType.Reveal: scale = 1.06f - 0.06f * p; break;
                            case CellAnimationType.Flag: case CellAnimationType.Question: scale = 1f + 0.16f * (float)Math.Sin(Math.PI * p); break;
                            case CellAnimationType.Unflag: scale = 1f - 0.1f * p; break;
                            case CellAnimationType.MineReveal: scale = 0.62f + 0.38f * p; break;
                            case CellAnimationType.Exploded: scale = 1f + 0.28f * (float)Math.Sin(Math.PI * Math.Min(1f, p * 1.2f)); break;
                        }
                    }
                    DrawCellSprite(ui, state, x, y, cell, scale, alpha);
                    if (state == "revealed" && isNumber)
                    {
                        Rgba numberColor = pal.Numbers[Math.Max(1, Math.Min(8, number))];
                        float textScale = cell >= 56f ? 1.22f : cell >= 40f ? 0.98f : cell >= 28f ? 0.82f : 0.66f;
                        float textHeight = BitmapFont.LineHeight * textScale;
                        ui.Text(number.ToString(CultureInfo.InvariantCulture), x + cell * 0.5f, y + (cell - textHeight) * 0.5f, ToColor(numberColor), textScale, UiTextAlign.Center, true);
                    }
                    bool interactive = board.Status == BoardStatus.Ready || board.Status == BoardStatus.Playing;
                    if (index == _hover && interactive)
                    {
                        ui.Rect(x + 1f, y + 1f, cell - 2f, cell - 2f, new Color(255, 255, 255, 26));
                        ui.Outline(x + 1f, y + 1f, cell - 2f, cell - 2f, 2f, ToColor(pal.Accent, 210));
                    }
                    if (index == _selected && _config.Settings.KeyboardCursor && !_paused && !_confirmRestart)
                    {
                        ui.Outline(x + 1f, y + 1f, cell - 2f, cell - 2f, 2.5f, ToColor(pal.SelectedText, 230));
                        float corner = Math.Max(4f, cell * 0.2f);
                        ui.Rect(x + 2f, y + 2f, corner, 2f, ToColor(pal.SelectedText));
                        ui.Rect(x + 2f, y + 2f, 2f, corner, ToColor(pal.SelectedText));
                    }
                    if (index == _hintCell && _hintTimer > 0f && interactive)
                    {
                        float pulse = 0.55f + 0.35f * (float)Math.Sin(_time * 5.5f);
                        ui.Outline(x + 1f, y + 1f, cell - 2f, cell - 2f, 3f, ToColor(pal.Warning, (int)(255 * pulse)));
                    }
                }
            }

            // Particles are purely visual.
            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                float alpha = Math.Max(0f, Math.Min(1f, p.Life / Math.Max(0.01f, p.MaxLife)));
                ui.Rect(p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size, ToColor(p.Color, (int)(255 * alpha)));
            }

            ui.Outline(AreaX, AreaY, AreaW, AreaH, 1.5f, ToColor(pal.Frame, 120));
            if (_flash > 0f) ui.Rect(AreaX, AreaY, AreaW, AreaH, ToColor(pal.Exploded, (int)(Math.Min(0.7f, _flash) * 190f)));
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                float widthPx = BitmapFont.MeasureWidth(_bannerText, 0.86f) + 56f;
                float bx = AreaX + (AreaW - widthPx) * 0.5f, by = AreaY + 14f;
                UiWidgets.Panel(ui, bx, by, widthPx, 42f, GetUiTheme(), true, true);
                Label(ui, _bannerText, AreaX + AreaW * 0.5f, by + 12f, ToColor(pal.SelectedText), 0.86f, UiTextAlign.Center, false);
            }
        }

        /// <summary>
        /// Boards the palette background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="pal">The pal</param>
        private void BoardPaletteBackground(UiBatch ui, MinesweeperPalette pal)
        {
            ui.Rect(AreaX - 4f, AreaY - 4f, AreaW + 8f, AreaH + 8f, ToColor(pal.Panel, 150));
            ui.Outline(AreaX - 4f, AreaY - 4f, AreaW + 8f, AreaH + 8f, 1.5f, ToColor(pal.Border, 130));
        }

        /// <summary>
        /// Draws the side panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSidePanel(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            MinesweeperBoard board = _session.Board;
            UiWidgets.Panel(ui, PanelX, PanelY, PanelW, PanelH, GetUiTheme(), false, true);
            float x = PanelX + 16f;
            Label(ui, "STATUS", x, PanelY + 12f, ToColor(pal.MutedText), 0.58f, UiTextAlign.Left, false);
            string status;
            Rgba statusCol = pal.SelectedText;
            if (board.Status == BoardStatus.Ready) status = "Ready - click a cell";
            else if (board.Status == BoardStatus.Playing) status = _session.Paused ? "Paused" : "Playing";
            else if (board.Status == BoardStatus.Won) { status = "Board cleared!"; statusCol = pal.Success; }
            else if (board.LossReason == LossReason.Timeout) { status = "Time expired"; statusCol = pal.Danger; }
            else { status = "Mine detonated"; statusCol = pal.Danger; }
            Label(ui, status, x, PanelY + 30f, ToColor(statusCol), 0.82f, UiTextAlign.Left, false);
            string sub = _session.ModeLabel + "  •  " + _session.DifficultyLabel;
            if (_session.Mode == GameMode.Survival) sub = "Level " + _session.SurvivalLevel + "  •  cleared " + _session.LevelsCleared;
            else if (_session.Mode == GameMode.DailyChallenge) sub = "Daily " + _session.DailyKey;
            Label(ui, sub, x, PanelY + 54f, ToColor(pal.MutedText), 0.6f, UiTextAlign.Left, false);
            ui.Rect(x, PanelY + 76f, PanelW - 32f, 1f, ToColor(pal.Border, 130));

            Image flag = GetImage("Icons/icon_flag.bmp");
            if (flag != null) ui.Image(flag, x, PanelY + 84f, 30f, 30f);
            Label(ui, "MINES LEFT", x + 34f, PanelY + 82f, ToColor(pal.MutedText), 0.54f, UiTextAlign.Left, false);
            int remaining = board.MinesRemaining;
            Label(ui, remaining.ToString(CultureInfo.InvariantCulture), x + 34f, PanelY + 98f, ToColor(remaining < 0 ? pal.Danger : remaining == 0 ? pal.Success : pal.SelectedText), 1.12f, UiTextAlign.Left, false);
            Image clock = GetImage("Icons/icon_clock.bmp");
            float cx = PanelX + 124f;
            if (clock != null) ui.Image(clock, cx, PanelY + 84f, 30f, 30f);
            Label(ui, _session.HasTimeLimit ? "TIME LEFT" : "TIME", cx + 34f, PanelY + 82f, ToColor(pal.MutedText), 0.54f, UiTextAlign.Left, false);
            Color timeCol = _session.HasTimeLimit && _session.TimeRemaining <= 15.0 ? ToColor(pal.Danger) : ToColor(pal.SelectedText);
            Label(ui, TimerFormat.Format(_session.DisplayTime), cx + 34f, PanelY + 98f, timeCol, 1.02f, UiTextAlign.Left, false);
            ui.Rect(x, PanelY + 134f, PanelW - 32f, 1f, ToColor(pal.Border, 130));

            bool hintEnabled = _session.HintsAllowed && !board.Status.Equals(BoardStatus.Won) && !board.Status.Equals(BoardStatus.Lost);
            if (Button(ui, x, PanelY + 144f, PanelW - 32f, 34f, _session.HintsAllowed ? "HINT" : "HINTS OFF", false, hintEnabled, 0.72f)) RequestHint();
            if (!string.IsNullOrEmpty(_hintMessage))
                DrawWrapped(ui, _hintMessage, x, PanelY + 184f, PanelW - 32f, ToColor(pal.Warning), 0.6f, 4, false);
            else
                DrawWrapped(ui, _session.HintsAllowed ? "Hints highlight a logically proven cell and explain the deduction." : "Hints are disabled in " + _session.ModeLabel + ".", x, PanelY + 184f, PanelW - 32f, ToColor(pal.MutedText), 0.6f, 3, false);

            if (_config.Settings.ShowSolverStatus)
            {
                ui.Rect(x, PanelY + 242f, PanelW - 32f, 1f, ToColor(pal.Border, 130));
                Label(ui, "SOLVER STATUS", x, PanelY + 250f, ToColor(pal.MutedText), 0.56f, UiTextAlign.Left, false);
                DrawWrapped(ui, _solverText, x, PanelY + 268f, PanelW - 32f, ToColor(_solverHasLogical ? pal.Success : pal.Warning), 0.6f, 3, false);
            }

            float viewY = PanelY + 318f;
            Label(ui, "VIEW", x, viewY, ToColor(pal.MutedText), 0.56f, UiTextAlign.Left, false);
            if (Button(ui, x, viewY + 18f, 64f, 30f, "ZOOM -", false, _zoom > 0.81f, 0.6f)) AdjustZoom(-1);
            if (Button(ui, x + 70f, viewY + 18f, 64f, 30f, "ZOOM +", false, _zoom < 1.99f, 0.6f)) AdjustZoom(1);
            if (Button(ui, x + 140f, viewY + 18f, PanelW - 32f - 140f, 30f, "RESET", false, true, 0.6f)) ResetView();
            if (Button(ui, x, viewY + 54f, 48f, 28f, "<", false, true, 0.68f, false, false)) PanBy(60f, 0f);
            if (Button(ui, x + 54f, viewY + 54f, 48f, 28f, "^", false, true, 0.68f, false, false)) PanBy(0f, 60f);
            if (Button(ui, x + 108f, viewY + 54f, 48f, 28f, "v", false, true, 0.68f, false, false)) PanBy(0f, -60f);
            if (Button(ui, x + 162f, viewY + 54f, 48f, 28f, ">", false, true, 0.68f, false, false)) PanBy(-60f, 0f);

            float btnY = PanelY + 420f;
            if (Button(ui, x, btnY, 98f, 34f, "PAUSE", _paused, !board.Status.Equals(BoardStatus.Won) && !board.Status.Equals(BoardStatus.Lost), 0.66f)) PauseGame();
            if (Button(ui, x + 108f, btnY, 98f, 34f, "RESTART", false, true, 0.66f)) RequestRestart(false);
            if (Button(ui, x, btnY + 42f, 98f, 34f, "SAVE", false, !_session.IsFinished, 0.66f)) { SaveAndExit(); return; }
            if (Button(ui, x + 108f, btnY + 42f, 98f, 34f, "MENU", false, true, 0.66f)) { GoToScreen(AppScreen.MainMenu); return; }

            float infoY = PanelY + 510f;
            ui.Rect(x, infoY - 8f, PanelW - 32f, 1f, ToColor(pal.Border, 130));
            Label(ui, "SEED " + _session.Board.Seed.ToString("X16"), x, infoY, ToColor(pal.MutedText), 0.54f, UiTextAlign.Left, false);
            if (_session.Config.NoGuessing)
            {
                string proof = !board.Generated ? "No-guess: pending first click" : board.NoGuessProven ? "No-guess: proven solvable" : "No-guess: fallback (not proven)";
                Label(ui, proof, x, infoY + 18f, ToColor(!board.Generated ? pal.MutedText : board.NoGuessProven ? pal.Success : pal.Warning), 0.56f, UiTextAlign.Left, false);
            }
            else Label(ui, "Standard generation", x, infoY + 18f, ToColor(pal.MutedText), 0.56f, UiTextAlign.Left, false);
            Label(ui, "Hints " + _session.HintsUsed + "  •  Mistakes " + _session.Mistakes + "  •  Flags " + _session.FlagsPlacedTotal, x, infoY + 36f, ToColor(pal.MutedText), 0.54f, UiTextAlign.Left, false);
            DrawWrapped(ui, "Arrows select • Enter reveal • F flag • Q question • H hint • R restart • Esc pause • +/- zoom • WASD pan", x, infoY + 58f, PanelW - 32f, ToColor(pal.MutedText), 0.57f, 4, false);
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 170, new Color(0, 0, 0, 255));
            float x = 408f, y = 150f, w = 464f, h = 404f;
            UiWidgets.Panel(ui, x, y, w, h, GetUiTheme(), true, true);
            Label(ui, "PAUSED", x + 28f, y + 20f, ToColor(pal.Accent), 1.28f, UiTextAlign.Left, false);
            Label(ui, "Timer and board are frozen. Pause never changes the board state.", x + 28f, y + 60f, ToColor(pal.MutedText), 0.62f, UiTextAlign.Left, true);
            Label(ui, _session.ModeLabel + "  •  " + _session.DifficultyLabel + "  •  " + TimerFormat.Format(_session.DisplayTime), x + 28f, y + 88f, ToColor(pal.Text), 0.68f, UiTextAlign.Left, false);
            float by = y + 124f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "RESUME", true, true, 0.8f, true)) ResumeGame();
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "RESTART", false, true, 0.76f, true)) RequestRestart(true);
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "SAVE & EXIT", false, !_session.IsFinished, 0.76f, true)) { SaveAndExit(); return; }
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "QUIT TO MENU", false, true, 0.76f, true)) { GoToScreen(AppScreen.MainMenu); return; }
            Label(ui, "Esc resume  •  R restart  •  S save & exit", x + 28f, y + 360f, ToColor(pal.MutedText), 0.6f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the restart confirm overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRestartConfirmOverlay(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 180, new Color(0, 0, 0, 255));
            float x = 408f, y = 196f, w = 464f, h = 276f;
            UiWidgets.Panel(ui, x, y, w, h, GetUiTheme(), true, true);
            Label(ui, "RESTART GAME?", x + 28f, y + 20f, ToColor(pal.Accent), 1.1f, UiTextAlign.Left, true);
            DrawWrapped(ui, "The current board and its progress will be discarded. This action cannot be undone.", x + 28f, y + 64f, w - 56f, ToColor(pal.Text), 0.72f, 3, false);
            Label(ui, "Current time: " + TimerFormat.Format(_session.DisplayTime), x + 28f, y + 128f, ToColor(pal.MutedText), 0.66f, UiTextAlign.Left, false);
            if (Button(ui, x + 28f, y + 174f, w - 56f, 38f, "CONFIRM RESTART", true, true, 0.78f, true)) ConfirmRestartNow();
            if (Button(ui, x + 28f, y + 222f, w - 56f, 36f, "CANCEL", false, true, 0.74f, true)) CancelRestart();
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            MinesweeperPalette pal = Pal;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 172, new Color(0, 0, 0, 255));
            float x = 360f, y = 96f, w = 560f, h = 532f;
            UiWidgets.Panel(ui, x, y, w, h, GetUiTheme(), true, true);
            bool won = _lastWon;
            Label(ui, won ? "BOARD CLEARED!" : _session.LossReason == LossReason.Timeout ? "TIME EXPIRED" : "MINE DETONATED", x + 28f, y + 18f, ToColor(won ? pal.Success : pal.Danger), 1.32f, UiTextAlign.Left, false);
            Label(ui, won ? "VICTORY" : "DEFEAT", x + 28f, y + 58f, ToColor(pal.Accent), 0.82f, UiTextAlign.Left, true);
            SessionOutcome outcome = _session.CreateOutcome();
            PlayerStats bucket = _config.Data.GetBucket(_session.BucketKey);
            float ly = y + 94f;
            UiWidgets.Panel(ui, x + 22f, ly, w - 44f, 224f, GetUiTheme(), false, false);
            float lx = x + 36f, lw = w - 72f;
            DrawResultLine(ui, "Time", TimerFormat.Format(_session.FinalTimeSeconds) + (_session.PenaltySeconds > 0 ? "  (incl. " + _session.PenaltySeconds.ToString("0.#", CultureInfo.InvariantCulture) + "s penalty)" : string.Empty), lx, ly + 12f, lw);
            DrawResultLine(ui, "Difficulty", _session.DifficultyLabel, lx, ly + 40f, lw);
            DrawResultLine(ui, "Board", _session.Config.Signature + "  •  " + _session.Config.Mines + " mines", lx, ly + 68f, lw);
            if (won)
            {
                DrawResultLine(ui, "Record result", _newBest ? "NEW BEST TIME!" : "Best: " + (bucket.BestTime >= 0 ? TimerFormat.Format(bucket.BestTime) : "--:--"), lx, ly + 96f, lw);
                DrawResultLine(ui, "Flags / hints", _session.FlagsPlacedTotal + " placed  •  " + _session.HintsUsed + " hints", lx, ly + 124f, lw);
                DrawResultLine(ui, "Perfect sweep", outcome.Perfect ? "Yes - no wrong flags, mistakes or hints" : "No", lx, ly + 152f, lw);
            }
            else
            {
                string detonated = _session.LossReason == LossReason.Timeout ? "Time expired (no detonated cell)" : _session.Board.DetonatedIndex >= 0 ? _session.Board.CoordinateName(_session.Board.DetonatedIndex) : "-";
                DrawResultLine(ui, "Detonated cell", detonated, lx, ly + 96f, lw);
                DrawResultLine(ui, "Mines / correct flags", _session.Config.Mines + "  •  " + outcome.CorrectFlags + " correct", lx, ly + 124f, lw);
                DrawResultLine(ui, "Wrong flags", outcome.IncorrectFlags.ToString(CultureInfo.InvariantCulture), lx, ly + 152f, lw);
                DrawResultLine(ui, "Detonated mines are shown on the board", "Flags + mines revealed", lx, ly + 180f, lw);
            }
            if (_session.Mode == GameMode.DailyChallenge)
                Label(ui, "Daily " + _session.DailyKey + " recorded in Daily history.", x + 28f, y + 326f, ToColor(pal.Text), 0.64f, UiTextAlign.Left, false);
            else if (!won && _session.Mode == GameMode.Survival)
                Label(ui, "Survival run ended at level " + _session.SurvivalLevel + " after clearing " + _session.LevelsCleared + ".", x + 28f, y + 326f, ToColor(pal.Text), 0.66f, UiTextAlign.Left, false);
            else
                Label(ui, won ? "Mines correctly avoided and all safe cells revealed." : "All mines are displayed: correct flags stay, wrong flags are crossed out.", x + 28f, y + 326f, ToColor(pal.MutedText), 0.62f, UiTextAlign.Left, false);
            if (_lastUnlocked.Count > 0)
            {
                string names = string.Empty;
                for (int i = 0; i < _lastUnlocked.Count; i++)
                {
                    AchievementDefinition def = AchievementCatalog.Get(_lastUnlocked[i]);
                    if (def != null) names += (names.Length > 0 ? ", " : string.Empty) + def.Title;
                }
                DrawWrapped(ui, "Achievements unlocked: " + names, x + 28f, y + 350f, w - 56f, ToColor(pal.Warning), 0.64f, 2, false);
            }
            float by = y + 404f;
            if (Button(ui, x + 24f, by, 244f, 40f, "PLAY AGAIN", true, true, 0.82f, true)) { RestartCurrent(); return; }
            if (Button(ui, x + 292f, by, 244f, 40f, "MAIN MENU", false, true, 0.78f, true)) { GoToScreen(AppScreen.MainMenu); return; }
            by += 48f;
            if (Button(ui, x + 24f, by, 244f, 36f, "REVIEW BOARD", false, true, 0.74f, true)) _resultDismissed = true;
            if (Button(ui, x + 292f, by, 244f, 36f, won ? "NEXT CHALLENGE" : "CHANGE MODE", false, true, 0.72f, true))
            {
                bool wasDaily = _session.Mode == GameMode.DailyChallenge;
                GoToScreen(wasDaily ? AppScreen.Daily : AppScreen.GameModes);
            }
        }

        /// <summary>
        /// Draws the result line using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawResultLine(UiBatch ui, string label, string value, float x, float y, float width)
        {
            MinesweeperPalette pal = Pal;
            Label(ui, label, x, y, ToColor(pal.MutedText), 0.64f, UiTextAlign.Left, false);
            Label(ui, value, x + width, y, ToColor(pal.SelectedText), 0.66f, UiTextAlign.Right, false);
        }
    }
}
