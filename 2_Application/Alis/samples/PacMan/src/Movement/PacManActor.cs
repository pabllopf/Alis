// --------------------------------------------------------------------------
//  File:PacManActor.cs
//  Alis: PAC-MAN THE MAZE MASTER - grid-aligned continuous player movement with buffered turns
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.PacMan
{
    /// <summary>Pac-Man movement independent from rendering and frame rate.</summary>
    public sealed class PacManActor
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The none
        /// </summary>
        public Direction CurrentDir = Direction.None;
        /// <summary>
        /// The none
        /// </summary>
        public Direction DesiredDir = Direction.None;
        /// <summary>
        /// The animation distance
        /// </summary>
        public float AnimationDistance;
        /// <summary>
        /// The last distance moved
        /// </summary>
        public float LastDistanceMoved;

        /// <summary>
        /// Gets the value of the tile x
        /// </summary>
        public int TileX => MazeMath.TileX(X);
        /// <summary>
        /// Gets the value of the tile y
        /// </summary>
        public int TileY => MazeMath.TileY(Y, MazeGrid.Height);
        /// <summary>
        /// Gets the value of the is moving
        /// </summary>
        public bool IsMoving => CurrentDir != Direction.None;
        /// <summary>
        /// Gets the value of the at tile center
        /// </summary>
        public bool AtTileCenter => MazeMath.AtCenter(X, Y);

        /// <summary>
        /// Resets the start
        /// </summary>
        /// <param name="start">The start</param>
        public void Reset(TilePoint start)
        {
            X = start.X;
            Y = start.Y;
            CurrentDir = Direction.None;
            DesiredDir = Direction.None;
            LastDistanceMoved = 0f;
        }

        /// <summary>
        /// Resets the for respawn using the specified start
        /// </summary>
        /// <param name="start">The start</param>
        public void ResetForRespawn(TilePoint start)
        {
            X = start.X;
            Y = start.Y;
            CurrentDir = Direction.None;
            DesiredDir = Direction.None;
            LastDistanceMoved = 0f;
        }

        /// <summary>
        /// Requests the direction using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        public void RequestDirection(Direction direction)
        {
            if (direction != Direction.None) DesiredDir = direction;
        }

        /// <summary>
        ///     Advances by distance = speed * seconds in center-to-center steps. Turns are accepted at exact tile centers;
        ///     opposite directions may reverse immediately. onCenterTile fires whenever Pac-Man reaches a new tile center
        ///     (except the initial tile) so collectibles are handled once per cell.
        /// </summary>
        public void Update(MazeGrid maze, double seconds, double speedTilesPerSecond, Action<int> onCenterTile)
        {
            LastDistanceMoved = 0f;
            if (seconds <= 0.0 || speedTilesPerSecond <= 0.0) return;
            float remaining = (float)(speedTilesPerSecond * seconds);
            if (remaining <= 0f) return;

            if (DesiredDir != Direction.None && CurrentDir != Direction.None && DesiredDir == DirectionUtil.Opposite(CurrentDir))
            {
                bool canReverse = !AtTileCenter || maze.CanMovePac(TileX, TileY, DesiredDir);
                if (canReverse) CurrentDir = DesiredDir;
            }

            int guard = 0;
            while (remaining > 0.00001f && guard++ < 128)
            {
                if (CurrentDir == Direction.None)
                {
                    ChooseDirectionAtCenter(maze);
                    if (CurrentDir == Direction.None) break;
                }

                float dist = MazeMath.DistanceToNextCenter(X, Y, CurrentDir);
                float move = Math.Min(remaining, dist);
                X += DirectionUtil.DXOf(CurrentDir) * move;
                Y += DirectionUtil.DYOf(CurrentDir) * move;
                remaining -= move;
                LastDistanceMoved += move;
                AnimationDistance += move;

                bool arrived = move >= dist - 0.00002f;
                if (arrived)
                {
                    if (Math.Abs(DirectionUtil.DXOf(CurrentDir)) > 0) X = (float)Math.Round(X);
                    else Y = (float)Math.Round(Y);
                }
                X = MazeMath.NormalizeX(X);

                if (arrived)
                {
                    int tileIndex = TileY * MazeGrid.Width + TileX;
                    onCenterTile?.Invoke(tileIndex);
                    ChooseDirectionAtCenter(maze);
                    if (CurrentDir == Direction.None) break;
                }
            }
        }

        /// <summary>
        /// Chooses the direction at center using the specified maze
        /// </summary>
        /// <param name="maze">The maze</param>
        private void ChooseDirectionAtCenter(MazeGrid maze)
        {
            int tx = TileX, ty = TileY;
            if (DesiredDir != Direction.None && maze.CanMovePac(tx, ty, DesiredDir))
            {
                CurrentDir = DesiredDir;
                return;
            }
            if (CurrentDir != Direction.None && !maze.CanMovePac(tx, ty, CurrentDir))
                CurrentDir = Direction.None;
        }
    }
}
