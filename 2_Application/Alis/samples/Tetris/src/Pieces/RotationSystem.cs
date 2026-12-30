// --------------------------------------------------------------------------
//  File:RotationSystem.cs
//  Alis: TETRIS BLOCK MASTER - SRS wall kick tables and rotation validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The rotation result
    /// </summary>
    public struct RotationResult
    {
        /// <summary>
        /// The success
        /// </summary>
        public bool Success;
        /// <summary>
        /// The clockwise
        /// </summary>
        public bool Clockwise;
        /// <summary>
        /// The from
        /// </summary>
        public RotationState From;
        /// <summary>
        /// The to
        /// </summary>
        public RotationState To;
        /// <summary>
        /// The kick
        /// </summary>
        public int KickX;
        /// <summary>
        /// The kick
        /// </summary>
        public int KickY;
        /// <summary>
        /// The kick index
        /// </summary>
        public int KickIndex;
        /// <summary>
        /// The final
        /// </summary>
        public int FinalX;
        /// <summary>
        /// The final
        /// </summary>
        public int FinalY;
    }

    /// <summary>
    /// Super Rotation System wall kicks plus an optional no-kick Simple rule for Custom mode.
    /// Kick tables follow the official SRS convention where positive Y points up. The rotation
    /// code negates Y so the tables can be applied directly to a row-down board.
    /// </summary>
    public static class RotationSystem
    {
        // Indexed by [fromState][toState]. Only 90-degree neighbours are used.
        /// <summary>
        /// The build jlstz
        /// </summary>
        private static readonly int[][][][] JLSTZ = BuildJlstz();
        /// <summary>
        /// The build
        /// </summary>
        private static readonly int[][][][] I = BuildI();
        /// <summary>
        /// The no kick
        /// </summary>
        private static readonly int[][] NoKick = { new[] { 0, 0 } };

        /// <summary>
        /// Builds the jlstz
        /// </summary>
        /// <returns>The </returns>
        private static int[][][][] BuildJlstz()
        {
            int[][][][] t = new int[4][][][];
            for (int f = 0; f < 4; f++)
            {
                t[f] = new int[4][][];
                for (int to = 0; to < 4; to++) t[f][to] = NoKick;
            }
            t[0][1] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, -2 }, new[] { -1, -2 } };
            t[1][0] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, 2 }, new[] { 1, 2 } };
            t[1][2] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, 2 }, new[] { 1, 2 } };
            t[2][1] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, -2 }, new[] { -1, -2 } };
            t[2][3] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 0, -2 }, new[] { 1, -2 } };
            t[3][2] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, -1 }, new[] { 0, 2 }, new[] { -1, 2 } };
            t[3][0] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, -1 }, new[] { 0, 2 }, new[] { -1, 2 } };
            t[0][3] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 0, -2 }, new[] { 1, -2 } };
            return t;
        }

        /// <summary>
        /// Builds the i
        /// </summary>
        /// <returns>The </returns>
        private static int[][][][] BuildI()
        {
            int[][][][] t = new int[4][][][];
            for (int f = 0; f < 4; f++)
            {
                t[f] = new int[4][][];
                for (int to = 0; to < 4; to++) t[f][to] = NoKick;
            }
            t[0][1] = new[] { new[] { 0, 0 }, new[] { -2, 0 }, new[] { 1, 0 }, new[] { -2, -1 }, new[] { 1, 2 } };
            t[1][0] = new[] { new[] { 0, 0 }, new[] { 2, 0 }, new[] { -1, 0 }, new[] { 2, 1 }, new[] { -1, -2 } };
            t[1][2] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { 2, 0 }, new[] { -1, 2 }, new[] { 2, -1 } };
            t[2][1] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { -2, 0 }, new[] { 1, -2 }, new[] { -2, 1 } };
            t[2][3] = new[] { new[] { 0, 0 }, new[] { 2, 0 }, new[] { -1, 0 }, new[] { 2, 1 }, new[] { -1, -2 } };
            t[3][2] = new[] { new[] { 0, 0 }, new[] { -2, 0 }, new[] { 1, 0 }, new[] { -2, -1 }, new[] { 1, 2 } };
            t[3][0] = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { -2, 0 }, new[] { 1, -2 }, new[] { -2, 1 } };
            t[0][3] = new[] { new[] { 0, 0 }, new[] { -1, 0 }, new[] { 2, 0 }, new[] { -1, 2 }, new[] { 2, -1 } };
            return t;
        }

        /// <summary>Returns the official SRS wall-kick test list for a piece and rotation transition.</summary>
        public static int[][] GetKickTests(TetrominoType type, RotationState from, RotationState to)
        {
            if (from == to) return NoKick;
            int f = (int)from, t = (int)to;
            if (type == TetrominoType.O) return NoKick;
            int[][] table = type == TetrominoType.I ? I[f][t] : JLSTZ[f][t];
            return table ?? NoKick;
        }

        /// <summary>Attempts a rotation, including SRS wall kicks (or no kicks when rule is Simple).</summary>
        public static RotationResult TryRotate(TetrisBoard board, ActivePiece piece, bool clockwise, RotationRule rule)
        {
            RotationResult result = new RotationResult
            {
                Success = false, Clockwise = clockwise, From = piece.Rotation,
                To = Tetromino.Rotate(piece.Rotation, clockwise ? 1 : -1),
                FinalX = piece.X, FinalY = piece.Y
            };
            int[][] tests = rule == RotationRule.Simple ? NoKick : GetKickTests(piece.Type, result.From, result.To);
            for (int i = 0; i < tests.Length; i++)
            {
                int dx = tests[i][0];
                int dy = -tests[i][1]; // convert official +Y-up table into board +Y-down rows
                int nx = piece.X + dx, ny = piece.Y + dy;
                if (!board.IsValid(piece.Type, result.To, nx, ny)) continue;
                result.Success = true;
                result.KickX = dx;
                result.KickY = dy;
                result.KickIndex = i;
                result.FinalX = nx;
                result.FinalY = ny;
                return result;
            }
            return result;
        }

        /// <summary>Convenience for gameplay and tests: applies the rotation result to a piece when successful.</summary>
        public static bool Apply(TetrisBoard board, ActivePiece piece, bool clockwise, RotationRule rule)
        {
            RotationResult result = TryRotate(board, piece, clockwise, rule);
            if (!result.Success) return false;
            piece.Rotation = result.To;
            piece.X = result.FinalX;
            piece.Y = result.FinalY;
            piece.LastActionWasRotation = true;
            piece.LastKickX = result.KickX;
            piece.LastKickY = result.KickY;
            piece.LastKickIndex = result.KickIndex;
            return true;
        }
    }
}
