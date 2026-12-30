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
        /// <summary>
        /// The type
        /// </summary>
        public TetrominoType Type;
        /// <summary>
        /// The spawn
        /// </summary>
        public RotationState Rotation = RotationState.Spawn;
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// The last action was rotation
        /// </summary>
        public bool LastActionWasRotation;
        /// <summary>
        /// The last kick
        /// </summary>
        public int LastKickX;
        /// <summary>
        /// The last kick
        /// </summary>
        public int LastKickY;
        /// <summary>
        /// The last kick index
        /// </summary>
        public int LastKickIndex;

        /// <summary>
        /// Initializes a new instance of the <see cref="ActivePiece"/> class
        /// </summary>
        public ActivePiece() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ActivePiece"/> class
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public ActivePiece(TetrominoType type, int x, int y)
        {
            Type = type; X = x; Y = y; Rotation = RotationState.Spawn;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The active piece</returns>
        public ActivePiece Clone() => new ActivePiece
        {
            Type = Type, Rotation = Rotation, X = X, Y = Y, LastActionWasRotation = LastActionWasRotation,
            LastKickX = LastKickX, LastKickY = LastKickY, LastKickIndex = LastKickIndex
        };

        /// <summary>
        /// Copies the from using the specified other
        /// </summary>
        /// <param name="other">The other</param>
        public void CopyFrom(ActivePiece other)
        {
            Type = other.Type; Rotation = other.Rotation; X = other.X; Y = other.Y;
            LastActionWasRotation = other.LastActionWasRotation; LastKickX = other.LastKickX; LastKickY = other.LastKickY; LastKickIndex = other.LastKickIndex;
        }

        /// <summary>
        /// Gets the absolute blocks using the specified destination
        /// </summary>
        /// <param name="destination">The destination</param>
        public void GetAbsoluteBlocks(BlockOffset[] destination)
        {
            Tetromino.GetAbsoluteBlocks(Type, Rotation, X, Y, destination);
        }
    }
}
