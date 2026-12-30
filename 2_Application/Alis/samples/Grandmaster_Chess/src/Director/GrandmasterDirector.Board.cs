// --------------------------------------------------------------------------
//  File:GrandmasterDirector.Board.cs
//  Alis: GRANDMASTER CHESS - board rendering, animations, game HUD, evaluation bar and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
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
        /// The bottom
        /// </summary>
        private const float BottomY = 670f;
        /// <summary>
        /// The bottom
        /// </summary>
        private const float BottomH = 44f;

        /// <summary>
        /// Squares the xy using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void SquareXY(int square, out float x, out float y)
        {
            int file = square & 7;
            int rank = square >> 3;
            if (_flipBoard) { file = 7 - file; rank = 7 - rank; }
            x = BoardX + file * Cell;
            y = BoardY + rank * Cell;
        }

        /// <summary>
        /// Draws the piece using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="piece">The piece</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="scale">The scale</param>
        private void DrawPiece(UiBatch ui, Piece piece, float x, float y, float size, int alpha = 255, float scale = 1f)
        {
            if (piece.IsNone) return;
            float drawSize = size * scale;
            float ox = x + (size - drawSize) * 0.5f;
            float oy = y + (size - drawSize) * 0.5f;
            Image img = GetImage(piece.SpriteName());
            Color tint = new Color(255, 255, 255, Math.Max(0, Math.Min(255, alpha)));
            if (img != null) ui.Image(img, ox, oy, drawSize, drawSize, tint);
            else
            {
                ui.Rect(ox + drawSize * 0.22f, oy + drawSize * 0.22f, drawSize * 0.56f, drawSize * 0.56f,
                    piece.Color == PieceColor.White ? new Color(240, 236, 224, alpha) : new Color(38, 40, 50, alpha));
                ui.Text(piece.ToChar().ToString(), ox + drawSize * 0.5f, oy + drawSize * 0.35f,
                    piece.Color == PieceColor.White ? new Color(20, 18, 16, alpha) : new Color(250, 246, 236, alpha), 1.15f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Hiddens the by animation using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The bool</returns>
        private bool HiddenByAnimation(int square)
        {
            for (int i = 0; i < _animations.Count; i++)
            {
                MoveAnimation a = _animations[i];
                if (a.Elapsed >= a.Duration) continue;
                if (a.Move.To == square) return true;
                if (a.IsCastle && a.RookTo == square) return true;
            }
            return false;
        }

        /// <summary>
        /// Draws the board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="editor">The editor</param>
        /// <param name="showEvalBar">The show eval bar</param>
        private void DrawBoard(UiBatch ui, bool editor, bool showEvalBar)
        {
            BoardPalette pal = _config.Palette;
            ChessPosition position = editor ? _editorPosition : _match?.Position;
            bool draggingPiece = !editor && _match != null && _dragging && _selectedSquare >= 0 && CanInteractWithBoard();

            ui.Rect(BoardX - 16f, BoardY - 12f, BoardSize + 32f, BoardSize + 26f, new Color(0, 0, 0, 110));
            UiWidgets.Panel(ui, BoardX - 14f, BoardY - 12f, BoardSize + 28f, BoardSize + 24f, Theme, false, true);
            for (int row = 0; row < 8; row++)
                for (int col = 0; col < 8; col++)
                {
                    bool light = ((row + col) & 1) == 0;
                    ui.Rect(BoardX + col * Cell, BoardY + row * Cell, Cell, Cell, ToColor(light ? pal.Light : pal.Dark));
                }

            if (_match != null && !editor)
            {
                MoveRecord last = _match.History.CurrentPly > 0 ? _match.History.Records[_match.History.CurrentPly - 1] : null;
                if (last != null)
                {
                    DrawSquareTint(ui, last.Move.From, ToColor(pal.LastMove));
                    DrawSquareTint(ui, last.Move.To, ToColor(pal.LastMove));
                }
                if (_selectedSquare >= 0)
                {
                    DrawSquareTint(ui, _selectedSquare, ToColor(pal.Select));
                    ui.Outline(BoardX + SquareCol(_selectedSquare) * Cell + 2f, BoardY + SquareRow(_selectedSquare) * Cell + 2f, Cell - 4f, Cell - 4f, 3f, new Color(255, 226, 132, 235));
                }
                if (_config.Settings.ShowLegalMoves && _selectedSquare >= 0)
                {
                    for (int i = 0; i < _selectedMoves.Count; i++)
                    {
                        ChessMove m = _selectedMoves[i];
                        float cx = BoardX + SquareCol(m.To) * Cell + Cell * 0.5f;
                        float cy = BoardY + SquareRow(m.To) * Cell + Cell * 0.5f;
                        if (m.IsCapture)
                        {
                            float sx = BoardX + SquareCol(m.To) * Cell + 5f, sy = BoardY + SquareRow(m.To) * Cell + 5f;
                            ui.Outline(sx, sy, Cell - 10f, Cell - 10f, 4f, ToColor(pal.Legal));
                        }
                        else
                        {
                            ui.Rect(cx - 9f, cy - 9f, 18f, 18f, ToColor(pal.Legal));
                            ui.Rect(cx - 5f, cy - 5f, 10f, 10f, ToColor(pal.Legal.WithAlpha(235)));
                        }
                    }
                }
                if (MoveGenerator.InCheck(position, position.SideToMove))
                {
                    int king = position.FindKing(position.SideToMove);
                    if (king >= 0)
                    {
                        float pulse = 0.68f + 0.2f * (float)Math.Sin(_time * 5.2f);
                        DrawSquareTint(ui, king, ToColor(pal.Check, (int)(180 * pulse)));
                        ui.Outline(BoardX + SquareCol(king) * Cell + 2f, BoardY + SquareRow(king) * Cell + 2f, Cell - 4f, Cell - 4f, 4f, ToColor(pal.Check, 245));
                    }
                }
            }

            // Coordinates.
            if (_config.Settings.ShowCoordinates)
            {
                string files = _flipBoard ? "hgfedcba" : "abcdefgh";
                for (int col = 0; col < 8; col++)
                {
                    bool lightBottom = (((7 + col) & 1) == 0) ^ _flipBoard;
                    Color c = ToColor(lightBottom ? pal.Dark : pal.Light, 210);
                    ui.Text(files[col].ToString(), BoardX + col * Cell + 4f, BoardY + BoardSize - 17f, c, 0.58f, UiTextAlign.Left, false);
                    bool lightTop = ((col & 1) == 0) ^ _flipBoard;
                    ui.Text(files[col].ToString(), BoardX + col * Cell + 4f, BoardY + 3f, ToColor(lightTop ? pal.Dark : pal.Light, 185), 0.55f, UiTextAlign.Left, false);
                }
                for (int row = 0; row < 8; row++)
                {
                    int rankDisplay = _flipBoard ? row + 1 : 8 - row;
                    bool lightLeft = ((row & 1) == 0) ^ _flipBoard;
                    ui.Text(rankDisplay.ToString(CultureInfo.InvariantCulture), BoardX + BoardSize - 13f, BoardY + row * Cell + 4f, ToColor(lightLeft ? pal.Dark : pal.Light, 210), 0.58f, UiTextAlign.Right, false);
                }
            }

            if (position != null)
            {
                for (int sq = 0; sq < 64; sq++)
                {
                    Piece piece = position.Get(sq);
                    if (piece.IsNone) continue;
                    if (!editor && HiddenByAnimation(sq)) continue;
                    if (draggingPiece && sq == _selectedSquare) continue;
                    SquareXY(sq, out float x, out float y);
                    DrawPiece(ui, piece, x + Cell * 0.04f, y + Cell * 0.03f, Cell * 0.92f, 255, 1f);
                }
            }

            if (!editor)
            {
                for (int i = 0; i < _animations.Count; i++)
                {
                    MoveAnimation a = _animations[i];
                    if (a.Delay > 0f) continue;
                    float t = Math.Max(0f, Math.Min(1f, a.Elapsed / Math.Max(0.01f, a.Duration)));
                    float ease = t * t * (3f - 2f * t);
                    if (!a.Captured.IsNone)
                    {
                        SquareXY(a.CapturedSquare, out float cx, out float cy);
                        int alpha = (int)(255 * Math.Max(0f, 1f - t * 1.25f));
                        if (alpha > 3)
                            DrawPiece(ui, a.Captured, cx + Cell * 0.04f, cy + Cell * 0.03f + t * 10f, Cell * 0.92f, alpha, 1f - t * 0.18f);
                    }
                    SquareXY(a.Move.From, out float fx, out float fy);
                    SquareXY(a.Move.To, out float tx, out float ty);
                    float px = fx + (tx - fx) * ease;
                    float py = fy + (ty - fy) * ease;
                    Piece movingPiece = a.Moved;
                    if (a.Move.IsPromotion && a.Move.Promotion != PieceType.None && t > 0.62f)
                        movingPiece = new Piece(a.Move.Promotion, a.Moved.Color);
                    float lift = (float)Math.Sin(Math.PI * t) * 7f;
                    ui.Rect(px + Cell * 0.18f, py + Cell * 0.74f + lift, Cell * 0.64f, Cell * 0.16f, new Color(0, 0, 0, (int)(48 * (1f - t * 0.5f))));
                    DrawPiece(ui, movingPiece, px + Cell * 0.02f, py + Cell * 0.01f - lift, Cell * 0.96f, 255, 1f + 0.05f * (float)Math.Sin(Math.PI * t));
                    if (a.IsCastle && !a.RookPiece.IsNone)
                    {
                        SquareXY(a.RookFrom, out float rfx, out float rfy);
                        SquareXY(a.RookTo, out float rtx, out float rty);
                        DrawPiece(ui, a.RookPiece, rfx + (rtx - rfx) * ease + Cell * 0.04f, rfy + (rty - rfy) * ease + Cell * 0.03f, Cell * 0.92f, 255, 1f);
                    }
                }
                if (draggingPiece && position != null)
                {
                    Piece piece = position.Get(_selectedSquare);
                    if (!piece.IsNone)
                    {
                        ui.Outline(_mouseX - Cell * 0.44f, _mouseY - Cell * 0.44f, Cell * 0.88f, Cell * 0.88f, 2f, new Color(255, 226, 132, 150));
                        DrawPiece(ui, piece, _mouseX - Cell * 0.5f, _mouseY - Cell * 0.54f, Cell * 1.04f, 255, 1.04f);
                    }
                }
            }

            ui.Outline(BoardX - 1f, BoardY - 1f, BoardSize + 2f, BoardSize + 2f, 2.5f, ToColor(pal.Frame));
            if (showEvalBar && _match != null) DrawEvaluationBar(ui);
        }

        /// <summary>
        /// Squares the col using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The int</returns>
        private int SquareCol(int square)
        {
            int file = square & 7;
            return _flipBoard ? 7 - file : file;
        }

        /// <summary>
        /// Squares the row using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The int</returns>
        private int SquareRow(int square)
        {
            int rank = square >> 3;
            return _flipBoard ? 7 - rank : rank;
        }

        /// <summary>
        /// Draws the square tint using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="square">The square</param>
        /// <param name="color">The color</param>
        private void DrawSquareTint(UiBatch ui, int square, Color color)
        {
            ui.Rect(BoardX + SquareCol(square) * Cell, BoardY + SquareRow(square) * Cell, Cell, Cell, color);
        }

        /// <summary>
        /// Currents the white evaluation using the specified mate
        /// </summary>
        /// <param name="mate">The mate</param>
        /// <param name="mateIn">The mate in</param>
        /// <returns>The int</returns>
        private int CurrentWhiteEvaluation(out bool mate, out int mateIn)
        {
            mate = false;
            mateIn = 0;
            if (_match == null) return 0;
            if (_screen == ChessScreen.Analysis && _analysisResult != null && _analysisFen == _match.Fen && _analysisResult.LegalFound)
            {
                int white = ChessEngine.WhiteScore(_analysisResult, _match.SideToMove);
                if (Math.Abs(_analysisResult.Score) > ChessEngine.MateThreshold)
                {
                    mate = true;
                    mateIn = _analysisResult.MateIn;
                    white = white > 0 ? 1200 : -1200;
                }
                return white;
            }
            return Evaluation.EvaluateWhite(_match.Position);
        }

        /// <summary>
        /// Draws the evaluation bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEvaluationBar(UiBatch ui)
        {
            BoardPalette pal = _config.Palette;
            int whiteScore = CurrentWhiteEvaluation(out bool mate, out int mateIn);
            float x = EvalX, y = BoardY, w = 11f, h = BoardSize;
            ui.Rect(x - 2f, y - 2f, w + 4f, h + 4f, new Color(6, 7, 11, 235));
            ui.Rect(x, y, w, h, new Color(24, 26, 34, 255));
            float fraction = 0.5f + Math.Max(-1100f, Math.Min(1100f, whiteScore)) / 2200f;
            float whiteHeight = Math.Max(3f, Math.Min(h - 3f, h * fraction));
            ui.Rect(x, y + h - whiteHeight, w, whiteHeight, new Color(240, 236, 224, 255));
            ui.Rect(x, y + h - whiteHeight, w, 2f, AccentGold);
            ui.Rect(x + 1f, y + h * 0.5f - 1f, w - 2f, 2f, new Color(228, 178, 86, 170));
            if (mate) ui.Text("M" + Math.Abs(mateIn), x + w * 0.5f, y - 14f, AccentGold, 0.55f, UiTextAlign.Center, false);
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        /// <param name="showPause">The show pause</param>
        private void DrawTopBar(UiBatch ui, string title, string subtitle, bool showPause)
        {
            UiWidgets.Panel(ui, 0f, 0f, 1280f, 58f, Theme, false, false);
            Label(ui, title, 34f, 12f, AccentGold, 1.08f, UiTextAlign.Left, false);
            Label(ui, subtitle, 270f, 22f, TextMuted, 0.66f, UiTextAlign.Left, false);
            Label(ui, "F8 " + SampleLocalization.CurrentLanguageName + "   F11", 1010f, 23f, TextMuted, 0.6f, UiTextAlign.Left, false);
            if (showPause && Button(ui, 1174f, 12f, 86f, 34f, "PAUSE", false, _screen == ChessScreen.Game && !_paused && _match != null && !_match.IsFinished, 0.68f))
            {
                _paused = true;
                CancelAi();
            }
        }

        /// <summary>
        /// Draws the game screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameScreen(UiBatch ui)
        {
            if (_match == null) { GoToScreen(ChessScreen.MainMenu); return; }
            bool analysis = _screen == ChessScreen.Analysis;
            string subtitle = analysis ? "Analysis board (estimates only)" : ModeHeader(_match);
            DrawTopBar(ui, analysis ? "ANALYSIS" : "GRANDMASTER CHESS", subtitle, !analysis);
            DrawBoard(ui, false, _config.Settings.ShowEvaluation);
            DrawGameSidePanel(ui, analysis);
            DrawBottomBar(ui, analysis);
        }

        /// <summary>
        /// Modes the header using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <returns>The string</returns>
        private static string ModeHeader(ChessMatch match)
        {
            if (match == null) return string.Empty;
            if (match.Mode == GameMode.VsAI) return "Player vs AI  •  " + EngineName(match.Difficulty);
            if (match.Mode == GameMode.Local) return "Local two players";
            if (match.Mode == GameMode.FreePlay) return "Free play";
            if (match.Mode == GameMode.Analysis) return "Analysis board";
            return match.Mode.ToString();
        }

        /// <summary>
        /// Draws the game side panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="analysis">The analysis</param>
        private void DrawGameSidePanel(UiBatch ui, bool analysis)
        {
            BoardPalette pal = _config.Palette;
            UiWidgets.Panel(ui, PanelX, PanelY, PanelW, 592f, Theme, false, true);
            float cardX = PanelX + 14f, cardW = PanelW - 28f;
            DrawPlayerCard(ui, PieceColor.White, cardX, PanelY + 12f, cardW, 64f, pal);
            DrawPlayerCard(ui, PieceColor.Black, cardX, PanelY + 80f, cardW, 64f, pal);

            // Status strip.
            float statusY = PanelY + 150f;
            UiWidgets.Panel(ui, cardX, statusY, cardW, 36f, Theme, false, false);
            Color statusColor = TextMain;
            string status;
            if (_match.IsFinished && _match.ViewingLivePosition && _match.Outcome != null)
            {
                status = _match.Outcome.Result.ResultText() + "  " + _match.Outcome.Summary;
                statusColor = AccentGold;
            }
            else if (_match.IsFinished && !_match.ViewingLivePosition)
            {
                status = "Reviewing ply " + _match.History.CurrentPly + " of " + _match.History.TotalPlies + " (finished game)";
                statusColor = AccentGold;
            }
            else if (_match.Mode == GameMode.VsAI && _match.IsAiTurn)
            {
                int dots = ((int)(_time * 3f)) % 4;
                status = "Engine is thinking" + new string('.', dots);
                statusColor = AccentBlue;
            }
            else
            {
                status = (_match.SideToMove == PieceColor.White ? "White" : "Black") + " to move";
                if (MoveGenerator.InCheck(_match.Position, _match.SideToMove)) { status += "  •  CHECK"; statusColor = NegativeRed; }
                if (_match.Mode == GameMode.VsAI && _match.SideToMove == _match.HumanColor) status += "  •  Your move";
            }
            Label(ui, status, cardX + 12f, statusY + 10f, statusColor, 0.67f, UiTextAlign.Left, false);
            if (!_match.ViewingLivePosition)
            {
                if (Button(ui, cardX + cardW - 112f, statusY + 5f, 100f, 26f, "LIVE >", true, !analysis && _screen == ChessScreen.Game, 0.62f, false, false))
                    JumpToPly(_match.History.TotalPlies);
            }
            else if (analysis && _match.History.TotalPlies != _match.History.CurrentPly)
                Label(ui, "Use arrows to replay", cardX + cardW - 14f, statusY + 11f, TextMuted, 0.6f, UiTextAlign.Right, false);

            DrawHistoryPanel(ui, cardX, PanelY + 194f, cardW, 292f, analysis, pal);
            DrawEvaluationPanel(ui, cardX, PanelY + 494f, cardW, 86f, analysis, pal);
        }

        /// <summary>
        /// Draws the player card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="color">The color</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="pal">The pal</param>
        private void DrawPlayerCard(UiBatch ui, PieceColor color, float x, float y, float w, float h, BoardPalette pal)
        {
            bool active = _match.SideToMove == color && !_match.IsFinished && _match.ViewingLivePosition;
            UiWidgets.Panel(ui, x, y, w, h, Theme, active, false);
            if (active) ui.Rect(x, y, 4f, h, AccentGold);
            string name = color == PieceColor.White ? _match.WhiteName : _match.BlackName;
            if (_match.Mode == GameMode.VsAI)
            {
                bool human = _match.HumanColor == color;
                name = human ? (string.IsNullOrEmpty(name) ? "Player" : name) : "Engine (" + EngineName(_match.Difficulty) + ")";
            }
            if (_match.Mode == GameMode.Analysis) name = color == PieceColor.White ? "White pieces" : "Black pieces";
            Label(ui, name, x + 14f, y + 7f, active ? AccentGold : TextMain, 0.76f, UiTextAlign.Left, false);
            Label(ui, color == PieceColor.White ? "WHITE" : "BLACK", x + 14f, y + 32f, color == PieceColor.White ? new Color(242, 238, 226, 220) : new Color(166, 178, 200, 230), 0.6f, UiTextAlign.Left, false);
            Image king = GetImage(color == PieceColor.White ? "Pieces/white_king.bmp" : "Pieces/black_king.bmp");
            if (king != null) ui.Image(king, x + 68f, y + 20f, 38f, 38f, new Color(255, 255, 255, active ? 255 : 155));

            CapturedSet captured = color == PieceColor.White ? _match.CapturedByWhite : _match.CapturedByBlack;
            float capX = x + 116f;
            for (int i = 0; i < captured.Pieces.Count && i < 12; i++)
            {
                PieceType t = captured.Pieces[i];
                Piece p = new Piece(t, color == PieceColor.White ? PieceColor.Black : PieceColor.White);
                DrawPiece(ui, p, capX + i * 19f, y + 17f, 30f, 230, 1f);
            }
            int diff = _match.CapturedByWhite.MaterialValue() - _match.CapturedByBlack.MaterialValue();
            if ((color == PieceColor.White && diff > 0) || (color == PieceColor.Black && diff < 0))
                Label(ui, "+" + (Math.Abs(diff) / 100.0).ToString("0.#", CultureInfo.InvariantCulture), x + 116f + Math.Min(12, captured.Pieces.Count) * 19f + 4f, y + 22f, PositiveGreen, 0.62f, UiTextAlign.Left, false);

            if (_match.Clocks.Enabled)
            {
                string clock = ClockManager.Format(_match.Clocks.Remaining(color));
                bool low = _match.Clocks.Remaining(color) < 20000.0;
                Color clockColor = low ? NegativeRed : active ? AccentGold : TextMain;
                Label(ui, clock, x + w - 14f, y + 16f, clockColor, 1.14f, UiTextAlign.Right, false);
            }
            else
            {
                Label(ui, "No clock", x + w - 14f, y + 24f, TextMuted, 0.64f, UiTextAlign.Right, false);
            }
            if (captured.Pieces.Count == 0) Label(ui, "No captures", x + 116f, y + 44f, TextMuted, 0.56f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the history panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="analysis">The analysis</param>
        /// <param name="pal">The pal</param>
        private void DrawHistoryPanel(UiBatch ui, float x, float y, float w, float h, bool analysis, BoardPalette pal)
        {
            UiWidgets.Panel(ui, x, y, w, h, Theme, false, false);
            Label(ui, "MOVE HISTORY", x + 14f, y + 8f, AccentGold, 0.68f, UiTextAlign.Left, false);
            Label(ui, "Click a move to review  •  arrows step", x + w - 14f, y + 10f, TextMuted, 0.58f, UiTextAlign.Right, false);
            int total = _match.History.TotalPlies;
            int cursor = _match.History.CurrentPly;
            const int maxRows = 13;
            int totalRows = Math.Max(1, (total + 1) / 2);
            int cursorRow = cursor <= 0 ? 0 : (cursor - 1) / 2;
            int top = Math.Max(0, Math.Min(Math.Max(0, totalRows - maxRows), cursorRow - maxRows / 2));
            float rowY = y + 34f;
            for (int r = 0; r < maxRows; r++)
            {
                int row = top + r;
                if (row >= totalRows) break;
                float ry = rowY + r * 19f;
                if ((row & 1) == 0) ui.Rect(x + 8f, ry, w - 16f, 18f, new Color(255, 255, 255, 8));
                Label(ui, (row + 1).ToString(CultureInfo.InvariantCulture) + ".", x + 16f, ry + 1f, TextMuted, 0.62f, UiTextAlign.Left, false);
                for (int half = 0; half < 2; half++)
                {
                    int ply = row * 2 + half + 1;
                    if (ply > total) continue;
                    MoveRecord rec = _match.History.Records[ply - 1];
                    float mx = x + 62f + half * 256f;
                    bool selected = cursor == ply;
                    if (selected) ui.Rect(mx - 5f, ry, 236f, 18f, ToColor(pal.Select, 85));
                    Color sanColor = selected ? AccentGold : TextMain;
                    if (rec.IsCheckmate) sanColor = NegativeRed;
                    Label(ui, rec.San, mx, ry + 1f, sanColor, 0.65f, UiTextAlign.Left, false);
                    if (rec.Analysis != null)
                    {
                        Color qc = QualityColor(rec.Analysis.Quality);
                        ui.Rect(mx + 222f, ry + 5f, 8f, 8f, qc);
                    }
                }
            }
            // Clickable overlay zones are handled by rect hit checks so the text keeps crisp layout.
            if (_leftPressed && _mouseValid && _mouseX >= x + 8f && _mouseX <= x + w - 8f && _mouseY >= rowY && _mouseY < rowY + maxRows * 19f)
            {
                int row = top + (int)((_mouseY - rowY) / 19f);
                int half = _mouseX >= x + 300f ? 1 : 0;
                int ply = row * 2 + half + 1;
                if (ply <= total && (_screen == ChessScreen.Analysis || _screen == ChessScreen.Game))
                {
                    _leftPressed = false;
                    JumpToPly(ply);
                    if (_screen == ChessScreen.Analysis) ScheduleMoveAnalysis(ply);
                }
            }
        }

        /// <summary>
        /// Qualities the color using the specified quality
        /// </summary>
        /// <param name="quality">The quality</param>
        /// <returns>The color</returns>
        private static Color QualityColor(MoveQuality quality)
        {
            switch (quality)
            {
                case MoveQuality.Excellent: return new Color(96, 214, 144, 255);
                case MoveQuality.Good: return new Color(152, 208, 130, 255);
                case MoveQuality.Inaccuracy: return new Color(238, 204, 92, 255);
                case MoveQuality.Mistake: return new Color(240, 142, 72, 255);
                default: return new Color(230, 82, 88, 255);
            }
        }

        /// <summary>
        /// Draws the evaluation panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="analysis">The analysis</param>
        /// <param name="pal">The pal</param>
        private void DrawEvaluationPanel(UiBatch ui, float x, float y, float w, float h, bool analysis, BoardPalette pal)
        {
            UiWidgets.Panel(ui, x, y, w, h, Theme, false, false);
            int whiteEval = CurrentWhiteEvaluation(out bool mate, out int mateIn);
            string scoreText = mate ? "M" + Math.Abs(mateIn) : (whiteEval >= 0 ? "+" : string.Empty) + (whiteEval / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            Label(ui, "ENGINE ESTIMATE", x + 14f, y + 7f, AccentGold, 0.62f, UiTextAlign.Left, false);
            Label(ui, scoreText, x + w - 14f, y + 5f, whiteEval >= 0 ? TextMain : AccentBlue, 0.78f, UiTextAlign.Right, false);
            int shownEval = mate ? (whiteEval > 0 ? 600 : -600) : whiteEval;
            Label(ui, ChessEngine.EvaluationSummary(shownEval, true), x + 14f, y + 26f, TextMain, 0.62f, UiTextAlign.Left, false);
            if (_analysisRunning)
                Label(ui, "Estimating position...", x + 14f, y + 46f, AccentBlue, 0.6f, UiTextAlign.Left, false);
            else if (analysis && _analysisResult != null && _analysisFen == _match.Fen)
            {
                string moves = string.Empty;
                for (int i = 0; i < _analysisResult.RootMoves.Count && i < 3; i++)
                    moves += (i > 0 ? "  |  " : string.Empty) + _analysisResult.RootMoves[i].San;
                if (moves.Length == 0) moves = "-";
                Label(ui, "Engine candidates: " + moves + "  •  depth " + _analysisResult.Depth + "  •  " + _analysisResult.Nodes.ToString("N0", CultureInfo.InvariantCulture) + " nodes", x + 14f, y + 46f, TextMuted, 0.56f, UiTextAlign.Left, false);
            }
            else
                Label(ui, "Estimates come from the engine evaluation, not mathematical truth.", x + 14f, y + 46f, TextMuted, 0.56f, UiTextAlign.Left, false);

            int cursor = _match.History.CurrentPly;
            MoveRecord rec = cursor > 0 ? _match.History.Records[cursor - 1] : null;
            if (rec != null && rec.Analysis != null)
            {
                string line = "Move " + rec.San + ": " + ChessEngine.QualityName(rec.Analysis.Quality) + "  (best " + rec.Analysis.BestSan + ", loss " + rec.Analysis.CentipawnLoss + " cp)";
                Label(ui, line, x + 14f, y + 64f, QualityColor(rec.Analysis.Quality), 0.6f, UiTextAlign.Left, false);
            }
            else if (analysis && cursor > 0 && !_match.IsFinished)
            {
                if (Button(ui, x + 14f, y + 62f, 150f, 21f, "ANALYSE MOVE", false, _moveAnalysisTask == null, 0.58f, false, false))
                    ScheduleMoveAnalysis(cursor);
                Label(ui, "Classifies the selected move against the engine's alternative.", x + 174f, y + 66f, TextMuted, 0.56f, UiTextAlign.Left, false);
            }
            else if (rec == null)
                Label(ui, "History and captured pieces appear here as the game progresses.", x + 14f, y + 66f, TextMuted, 0.56f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the bottom bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="analysis">The analysis</param>
        private void DrawBottomBar(UiBatch ui, bool analysis)
        {
            if (_match == null) return;
            UiWidgets.Panel(ui, 32f, BottomY, 1228f, BottomH, Theme, false, true);
            float y = BottomY + 6f, h = 30f;
            if (!analysis)
            {
                float bw = 164f, gap = 10f, x = 40f;
                if (Button(ui, x, y, bw, h, "UNDO", false, _match.AllowUndo, 0.68f)) UndoMove();
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "RESTART", false, true, 0.68f)) RestartMatch();
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "RESIGN", false, !_match.IsFinished, 0.68f)) ResignGame();
                x += bw + gap;
                bool claim = !_match.IsFinished && ChessRules.CanClaimDraw(_match.Position);
                if (Button(ui, x, y, bw, h, claim ? "CLAIM DRAW" : "OFFER DRAW", false, !_match.IsFinished, 0.66f)) OfferOrClaimDraw();
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "SAVE", false, !_match.IsFinished, 0.68f)) SaveCurrentGame();
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "PAUSE", false, !_match.IsFinished, 0.68f)) { _paused = true; CancelAi(); }
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "MENU", false, true, 0.68f)) GoToScreen(ChessScreen.MainMenu);
            }
            else
            {
                float bw = 144f, gap = 8f, x = 40f;
                if (Button(ui, x, y, bw, h, "|<", false, _match.History.CurrentPly > 0, 0.8f, false, false)) JumpToPly(0);
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "< PREV", false, _match.History.CurrentPly > 0, 0.68f)) JumpToPly(_match.History.CurrentPly - 1);
                x += bw + gap;
                if (Button(ui, x, y, bw, h, _analysisAutoPlay ? "STOP" : "PLAY", _analysisAutoPlay, true, 0.7f))
                {
                    _analysisAutoPlay = !_analysisAutoPlay;
                    _analysisAutoTimer = 0f;
                    if (_analysisAutoPlay && _match.History.CurrentPly >= _match.History.TotalPlies)
                    {
                        JumpToPly(0);
                        _analysisAutoPlay = true;
                        _analysisAutoTimer = 0f;
                    }
                }
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "NEXT >", false, _match.History.CurrentPly < _match.History.TotalPlies, 0.68f)) JumpToPly(_match.History.CurrentPly + 1);
                x += bw + gap;
                if (Button(ui, x, y, bw, h, ">|", false, _match.History.CurrentPly < _match.History.TotalPlies, 0.8f, false, false)) JumpToPly(_match.History.TotalPlies);
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "UNDO", false, _match.History.CurrentPly > 0, 0.68f)) UndoMove();
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "FLIP", _flipBoard, true, 0.68f)) _flipBoard = !_flipBoard;
                x += bw + gap;
                if (Button(ui, x, y, bw, h, "MENU", false, true, 0.68f)) GoToScreen(ChessScreen.MainMenu);
            }
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, 1280f, 720f, 175, new Color(4, 5, 10, 255));
            float x = 420f, y = 140f, w = 440f, h = 418f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "PAUSED", x + 28f, y + 20f, AccentGold, 1.3f, UiTextAlign.Left, false);
            Label(ui, "Clocks and the board are frozen while paused.", x + 28f, y + 60f, TextMuted, 0.64f, UiTextAlign.Left, false);
            float by = y + 92f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "RESUME", true, true, 0.82f, true)) { _paused = false; StartAiIfNeeded(); if (_screen == ChessScreen.Analysis) ScheduleAnalysis(); }
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "RESTART", false, true, 0.78f, true)) { _paused = false; RestartMatch(); }
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "SAVE GAME", false, _match != null && !_match.IsFinished, 0.78f, true)) SaveCurrentGame();
            by += 48f;
            if (Button(ui, x + 28f, by, (w - 68f) * 0.5f, 38f, "EXPORT PGN", false, true, 0.7f, true)) ExportCurrent("pgn");
            if (Button(ui, x + 40f + (w - 68f) * 0.5f, by, (w - 68f) * 0.5f, 38f, "EXPORT FEN", false, true, 0.7f, true)) ExportCurrent("fen");
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "MAIN MENU", false, true, 0.78f, true)) { _paused = false; GoToScreen(ChessScreen.MainMenu); }
        }

        /// <summary>
        /// Draws the promotion overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPromotionOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, 1280f, 720f, 165, new Color(4, 5, 10, 255));
            float x = 380f, y = 216f, w = 520f, h = 268f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "CHOOSE PROMOTION", x + 26f, y + 18f, AccentGold, 1.05f, UiTextAlign.Left, false);
            Label(ui, "Select the piece for the pawn on " + ChessMove.SquareName(_promotionTo) + ". Keys: Q R B N", x + 26f, y + 52f, TextMuted, 0.64f, UiTextAlign.Left, false);
            PieceType[] options = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };
            string[] labels = { "QUEEN", "ROOK", "BISHOP", "KNIGHT" };
            PieceColor color = _match.Position.SideToMove;
            for (int i = 0; i < options.Length; i++)
            {
                float bx = x + 18f + i * 122f;
                bool hover = Hover(bx, y + 86f, 112f, 116f);
                UiWidgets.Panel(ui, bx, y + 86f, 112f, 116f, Theme, hover, false);
                DrawPiece(ui, new Piece(options[i], color), bx + 14f, y + 94f, 84f, 255, 1f);
                Label(ui, labels[i], bx + 56f, y + 178f, hover ? AccentGold : TextMain, 0.62f, UiTextAlign.Center, false);
                if (hover && _leftPressed) { _leftPressed = false; CompletePromotion(options[i]); return; }
            }
            if (Button(ui, x + 180f, y + 216f, 160f, 32f, "CANCEL", false, true, 0.68f, true))
            {
                _promotionMoves.Clear();
                ClearSelection();
            }
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            if (_match == null || _match.Outcome == null) return;
            GameOutcome outcome = _match.Outcome;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 178, new Color(4, 5, 10, 255));
            float x = 372f, y = 128f, w = 536f, h = 460f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            string title;
            Color titleColor = AccentGold;
            if (_match.Mode == GameMode.VsAI)
            {
                if (outcome.Result == GameResultKind.Draw) title = "DRAW";
                else if (outcome.PlayerWon) title = "VICTORY";
                else { title = "DEFEAT"; titleColor = NegativeRed; }
            }
            else
            {
                if (outcome.Result == GameResultKind.WhiteWins) title = "WHITE WINS";
                else if (outcome.Result == GameResultKind.BlackWins) title = "BLACK WINS";
                else title = "DRAW";
            }
            Label(ui, title, x + 28f, y + 18f, titleColor, 1.55f, UiTextAlign.Left, false);
            Label(ui, outcome.Result.ResultText() + "  •  " + ChessRules.ReasonText(outcome.Reason), x + 28f, y + 66f, TextMain, 0.78f, UiTextAlign.Left, false);
            DrawWrapped(ui, outcome.Summary, x + 28f, y + 96f, w - 56f, TextMuted, 0.68f, 2, false);
            float ly = y + 140f;
            UiWidgets.Panel(ui, x + 22f, ly, w - 44f, 136f, Theme, false, false);
            DrawResultLine(ui, "Moves played", _match.MovesPlayedTotal.ToString(CultureInfo.InvariantCulture), x + 36f, ly + 12f, w - 72f);
            DrawResultLine(ui, "Duration", FormatDuration(_match.ElapsedSeconds), x + 36f, ly + 40f, w - 72f);
            DrawResultLine(ui, "Final position", _match.Fen.Length > 44 ? _match.Fen.Substring(0, 44) + "..." : _match.Fen, x + 36f, ly + 68f, w - 72f);
            if (_match.Mode == GameMode.VsAI && outcome.RatingAfter > 0)
                DrawResultLine(ui, "Estimated rating", outcome.RatingBefore + " -> " + outcome.RatingAfter + (outcome.RatingAfter >= outcome.RatingBefore ? "  (+" + (outcome.RatingAfter - outcome.RatingBefore) + ")" : "  (" + (outcome.RatingAfter - outcome.RatingBefore) + ")"), x + 36f, ly + 96f, w - 72f);
            else
                DrawResultLine(ui, "Engine note", "Estimates are informational, not official ratings.", x + 36f, ly + 96f, w - 72f);
            Label(ui, "Result saved to progression when applicable.", x + 28f, y + 284f, TextMuted, 0.6f, UiTextAlign.Left, false);

            float by = y + 314f;
            if (Button(ui, x + 24f, by, 236f, 38f, "REMATCH", true, true, 0.8f, true)) { _resultDismissed = false; RestartMatch(); }
            if (Button(ui, x + 276f, by, 236f, 38f, "REVIEW BOARD", false, true, 0.76f, true)) _resultDismissed = true;
            by += 46f;
            if (Button(ui, x + 24f, by, (w - 60f) * 0.5f, 34f, "EXPORT PGN", false, true, 0.68f, true)) ExportCurrent("pgn");
            if (Button(ui, x + 36f + (w - 60f) * 0.5f, by, (w - 60f) * 0.5f, 34f, "EXPORT FEN", false, true, 0.68f, true)) ExportCurrent("fen");
            by += 42f;
            if (Button(ui, x + 24f, by, w - 48f, 34f, "MAIN MENU", false, true, 0.72f, true)) GoToScreen(ChessScreen.MainMenu);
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
            Label(ui, label, x, y, TextMuted, 0.65f, UiTextAlign.Left, false);
            Label(ui, value, x + width, y, TextMain, 0.65f, UiTextAlign.Right, false);
        }
    }
}
