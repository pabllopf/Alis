// --------------------------------------------------------------------------
//  File:ActivePiece.cs
//  Alis: TETRIS BLOCK MASTER - falling piece state and absolute block helper
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Tetris
{
    /// <summary>Mutable active tetromino state independent from rendering.</summary>
    public sealed class ActivePiece
    {
        public TetrominoType Type;
        public RotationState Rotation = RotationState.Spawn;
        public int X;
        public int Y;
        public bool LastActionWasRotation;
        public int LastKickX;
        public int LastKickY;
        public int LastKickIndex;

        public ActivePiece() { }

        public ActivePiece(TetrominoType type, int x, int y)
        {
            Type = type; X = x; Y = y; Rotation = RotationState.Spawn;
        }

        public ActivePiece Clone() => new ActivePiece
        {
            Type = Type, Rotation = Rotation, X = X, Y = Y, LastActionWasRotation = LastActionWasRotation,
            LastKickX = LastKickX, LastKickY = LastKickY, LastKickIndex = LastKickIndex
        };

        public void CopyFrom(ActivePiece other)
        {
            Type = other.Type; Rotation = other.Rotation; X = other.X; Y = other.Y;
            LastActionWasRotation = other.LastActionWasRotation; LastKickX = other.LastKickX; LastKickY = other.LastKickY; LastKickIndex = other.LastKickIndex;
        }

        public void GetAbsoluteBlocks(BlockOffset[] destination)
        {
            Tetromino.GetAbsoluteBlocks(Type, Rotation, X, Y, destination);
        }
    }
}
