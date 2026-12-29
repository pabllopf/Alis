// --------------------------------------------------------------------------
//  File:TetrisBoard.cs
//  Alis: TETRIS BLOCK MASTER - 10 x 22 playfield matrix, collision, lock and line clearing
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    public sealed class BoardCell
    {
        public bool Occupied;
        public TetrominoType Type;
        public int VisualState;
    }

    /// <summary>Pure playfield matrix: 10 columns, 20 visible rows plus 2 hidden spawn rows.</summary>
    public sealed class TetrisBoard
    {
        public const int Width = 10;
        public const int VisibleHeight = 20;
        public const int HiddenRows = 2;
        public const int TotalHeight = VisibleHeight + HiddenRows;
        public const int CellCount = Width * TotalHeight;

        private readonly BoardCell[] _cells = new BoardCell[CellCount];

        public TetrisBoard()
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i] = new BoardCell();
        }

        public BoardCell CellAt(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= TotalHeight) return null;
            return _cells[y * Width + x];
        }

        public bool IsOccupied(int x, int y)
        {
            if (y < 0) return false;
            BoardCell cell = CellAt(x, y);
            return cell != null && cell.Occupied;
        }

        public void SetCell(int x, int y, TetrominoType type)
        {
            if (x < 0 || x >= Width || y < 0 || y >= TotalHeight) return;
            BoardCell cell = _cells[y * Width + x];
            cell.Occupied = true;
            cell.Type = type;
            cell.VisualState = 0;
        }

        public void ClearCell(int x, int y)
        {
            BoardCell cell = CellAt(x, y);
            if (cell == null) return;
            cell.Occupied = false;
            cell.Type = TetrominoType.I;
            cell.VisualState = 0;
        }

        public void Clear()
        {
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i].Occupied = false;
                _cells[i].Type = TetrominoType.I;
                _cells[i].VisualState = 0;
            }
        }

        /// <summary>True when every block is inside the 10x22 matrix and does not overlap a locked block. The two hidden rows are rows 0 and 1.</summary>
        public bool IsValid(TetrominoType type, RotationState rotation, int x, int y)
        {
            BlockOffset[] blocks = Tetromino.GetBlocks(type, rotation);
            for (int i = 0; i < 4; i++)
            {
                int bx = x + blocks[i].X;
                int by = y + blocks[i].Y;
                if (bx < 0 || bx >= Width) return false;
                if (by < 0 || by >= TotalHeight) return false;
                BoardCell cell = _cells[by * Width + bx];
                if (cell.Occupied) return false;
            }
            return true;
        }

        public bool IsValid(ActivePiece piece) => piece != null && IsValid(piece.Type, piece.Rotation, piece.X, piece.Y);

        /// <summary>Maximum number of rows a piece can fall before colliding.</summary>
        public int GetDropDistance(TetrominoType type, RotationState rotation, int x, int y)
        {
            int distance = 0;
            while (IsValid(type, rotation, x, y + distance + 1)) distance++;
            return distance;
        }

        public int GetDropY(ActivePiece piece) => piece.Y + GetDropDistance(piece.Type, piece.Rotation, piece.X, piece.Y);

        /// <summary>Copies the active piece into the matrix. Returns true when every block locked above the visible playfield (lock out).</summary>
        public bool LockPiece(ActivePiece piece)
        {
            bool allAboveVisible = true;
            BlockOffset[] blocks = Tetromino.GetBlocks(piece.Type, piece.Rotation);
            for (int i = 0; i < 4; i++)
            {
                int bx = piece.X + blocks[i].X;
                int by = piece.Y + blocks[i].Y;
                if (by >= HiddenRows) allAboveVisible = false;
                if (by < 0 || by >= TotalHeight || bx < 0 || bx >= Width) continue;
                BoardCell cell = _cells[by * Width + bx];
                cell.Occupied = true;
                cell.Type = piece.Type;
                cell.VisualState = 0;
            }
            return allAboveVisible;
        }

        private bool IsRowFull(int y)
        {
            if (y < 0 || y >= TotalHeight) return false;
            int offset = y * Width;
            for (int x = 0; x < Width; x++) if (!_cells[offset + x].Occupied) return false;
            return true;
        }

        private bool IsRowEmpty(int y)
        {
            if (y < 0 || y >= TotalHeight) return true;
            int offset = y * Width;
            for (int x = 0; x < Width; x++) if (_cells[offset + x].Occupied) return false;
            return true;
        }

        /// <summary>Removes full rows, shifts everything above down and returns the count plus original row indices.</summary>
        public int ClearFullLines(out List<int> clearedRows)
        {
            clearedRows = new List<int>(4);
            for (int y = 0; y < TotalHeight; y++) if (IsRowFull(y)) clearedRows.Add(y);
            if (clearedRows.Count == 0) return 0;
            bool[] full = new bool[TotalHeight];
            for (int i = 0; i < clearedRows.Count; i++) full[clearedRows[i]] = true;
            int writeY = TotalHeight - 1;
            for (int readY = TotalHeight - 1; readY >= 0; readY--)
            {
                if (full[readY]) continue;
                if (writeY != readY)
                {
                    int src = readY * Width, dst = writeY * Width;
                    for (int x = 0; x < Width; x++)
                    {
                        BoardCell s = _cells[src + x], d = _cells[dst + x];
                        d.Occupied = s.Occupied;
                        d.Type = s.Type;
                        d.VisualState = s.VisualState;
                    }
                }
                writeY--;
            }
            for (int y = 0; y <= writeY; y++)
            {
                int offset = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    _cells[offset + x].Occupied = false;
                    _cells[offset + x].Type = TetrominoType.I;
                }
            }
            return clearedRows.Count;
        }

        public bool IsEmpty()
        {
            for (int i = 0; i < _cells.Length; i++) if (_cells[i].Occupied) return false;
            return true;
        }

        public int CountOccupiedCells()
        {
            int count = 0;
            for (int i = 0; i < _cells.Length; i++) if (_cells[i].Occupied) count++;
            return count;
        }

        public int HighestOccupiedRow()
        {
            for (int y = 0; y < TotalHeight; y++)
                for (int x = 0; x < Width; x++)
                    if (_cells[y * Width + x].Occupied) return y;
            return TotalHeight;
        }

        public TetrisBoard Clone()
        {
            TetrisBoard copy = new TetrisBoard();
            for (int i = 0; i < _cells.Length; i++)
            {
                copy._cells[i].Occupied = _cells[i].Occupied;
                copy._cells[i].Type = _cells[i].Type;
                copy._cells[i].VisualState = _cells[i].VisualState;
            }
            return copy;
        }

        /// <summary>Stores the visible and hidden matrix as a compact 220-character string of digits (0 empty, 1-7 piece types).</summary>
        public string EncodeCells()
        {
            char[] data = new char[CellCount];
            for (int i = 0; i < CellCount; i++) data[i] = _cells[i].Occupied ? (char)('1' + (int)_cells[i].Type) : '0';
            return new string(data);
        }

        public bool DecodeCells(string data, out string error)
        {
            error = string.Empty;
            if (data == null || data.Length != CellCount) { error = "Board cell data has the wrong length."; return false; }
            Clear();
            for (int i = 0; i < CellCount; i++)
            {
                char c = data[i];
                if (c < '0' || c > '7') { error = "Board cell data contains an invalid digit."; return false; }
                if (c == '0') continue;
                _cells[i].Occupied = true;
                _cells[i].Type = (TetrominoType)(c - '1');
            }
            return true;
        }
    }
}
