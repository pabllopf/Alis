// --------------------------------------------------------------------------
//  File:Ghost.cs
//  Alis: PAC-MAN THE MAZE MASTER - ghost state and center-aligned movement
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.PacMan
{
    /// <summary>One ghost's state and movement. Decisions are delegated to GhostAI and MazeNavigation.</summary>
    public sealed class Ghost
    {
        public const float RespawnSeconds = 1.1f;
        public GhostId Id;
        public string Name = string.Empty;
        public float X;
        public float Y;
        public Direction CurrentDir = Direction.None;
        public GhostState State = GhostState.Home;
        public float ReleaseTimer;
        public float StateTimer;
        public bool IgnoreFrightened;
        public bool Active = true;

        public int TileX => MazeMath.TileX(X);
        public int TileY => MazeMath.TileY(Y, MazeGrid.Height);
        public bool AtTileCenter => MazeMath.AtCenter(X, Y);
        public bool IsHarmful => State == GhostState.Scatter || State == GhostState.Chase || State == GhostState.Exiting;
        public bool IsEdible => State == GhostState.Frightened;

        public Ghost() { }

        public Ghost(GhostId id, string name)
        {
            Id = id;
            Name = name;
        }

        public void ResetForLevel(MazeGrid maze, double releaseDelay, bool active)
        {
            Active = active;
            IgnoreFrightened = false;
            StateTimer = 0f;
            CurrentDir = Direction.None;
            TilePoint start = maze.GhostStarts[(int)Id];
            X = start.X;
            Y = start.Y;
            ReleaseTimer = (float)Math.Max(0.0, releaseDelay);
            if (Id == GhostId.Blinky)
            {
                X = maze.GhostExit.X;
                Y = maze.GhostExit.Y;
                State = GhostState.Scatter;
                ReleaseTimer = 0f;
            }
            else State = GhostState.Home;
        }

        public void ResetForRespawn(MazeGrid maze)
        {
            CurrentDir = Direction.None;
            State = GhostState.Respawning;
            StateTimer = RespawnSeconds;
            IgnoreFrightened = true;
            X = maze.GhostHome.X;
            Y = maze.GhostHome.Y;
        }

        public void EnterHouseAndRespawn(MazeGrid maze)
        {
            X = maze.GhostHome.X;
            Y = maze.GhostHome.Y;
            CurrentDir = Direction.None;
            State = GhostState.Respawning;
            StateTimer = RespawnSeconds;
            IgnoreFrightened = true;
        }

        /// <summary>Reverses at mode transitions when a legal behind tile exists.</summary>
        public void Reverse(MazeGrid maze)
        {
            if (CurrentDir == Direction.None) return;
            if (State != GhostState.Scatter && State != GhostState.Chase && State != GhostState.Frightened) return;
            Direction reverse = DirectionUtil.Opposite(CurrentDir);
            if (!AtTileCenter || maze.CanMoveGhost(TileX, TileY, reverse, false))
                CurrentDir = reverse;
        }

        /// <summary>Moves a ghost for a fixed simulation step at the supplied speed (tiles per second).</summary>
        public void Update(MazeGrid maze, double seconds, float speedTilesPerSecond, PacManActor pac, Ghost[] ghosts,
            GhostState globalMode, bool frightenedActive, float clydeDistance)
        {
            if (!Active || seconds <= 0.0) return;
            if (State == GhostState.Home)
            {
                ReleaseTimer -= (float)seconds;
                if (ReleaseTimer <= 0f) { State = GhostState.Exiting; CurrentDir = Direction.None; }
                return;
            }
            if (State == GhostState.Respawning)
            {
                StateTimer -= (float)seconds;
                if (StateTimer <= 0f) { State = GhostState.Exiting; CurrentDir = Direction.None; }
                return;
            }

            float remaining = speedTilesPerSecond * (float)seconds;
            int guard = 0;
            while (remaining > 0.00001f && guard++ < 128)
            {
                if (AtTileCenter)
                {
                    if (State == GhostState.Eaten && TileX == maze.GhostHome.X && TileY == maze.GhostHome.Y)
                    {
                        EnterHouseAndRespawn(maze);
                        return;
                    }
                    if (State == GhostState.Exiting && TileX == maze.GhostExit.X && TileY == maze.GhostExit.Y)
                    {
                        if (IgnoreFrightened)
                        {
                            State = globalMode;
                            IgnoreFrightened = false;
                        }
                        else if (frightenedActive) State = GhostState.Frightened;
                        else State = globalMode;
                    }
                    Direction next = ChooseDirection(maze, pac, ghosts, clydeDistance);
                    if (next == Direction.None) return;
                    CurrentDir = next;
                }
                if (CurrentDir == Direction.None) return;

                float dist = MazeMath.DistanceToNextCenter(X, Y, CurrentDir);
                float move = Math.Min(remaining, dist);
                X += DirectionUtil.DXOf(CurrentDir) * move;
                Y += DirectionUtil.DYOf(CurrentDir) * move;
                remaining -= move;
                bool arrived = move >= dist - 0.00002f;
                if (arrived)
                {
                    if (Math.Abs(DirectionUtil.DXOf(CurrentDir)) > 0) X = (float)Math.Round(X);
                    else Y = (float)Math.Round(Y);
                }
                X = MazeMath.NormalizeX(X);
            }
        }

        private Direction ChooseDirection(MazeGrid maze, PacManActor pac, Ghost[] ghosts, float clydeDistance)
        {
            int tx = TileX, ty = TileY;
            if (State == GhostState.Exiting || State == GhostState.Eaten)
                return GhostAI.ChooseDirection(maze, tx, ty, CurrentDir, State, default(TilePoint), pac.TileX, pac.TileY);
            TilePoint target;
            if (State == GhostState.Scatter) target = GhostAI.ScatterTarget(Id, MazeGrid.Width, MazeGrid.Height);
            else if (State == GhostState.Frightened) target = default(TilePoint);
            else
            {
                Ghost blinky = ghosts[(int)GhostId.Blinky];
                target = GhostAI.ChaseTarget(Id, pac.TileX, pac.TileY, pac.CurrentDir, blinky.TileX, blinky.TileY, tx, ty, MazeGrid.Width, MazeGrid.Height, clydeDistance);
            }
            return GhostAI.ChooseDirection(maze, tx, ty, CurrentDir, State, target, pac.TileX, pac.TileY);
        }
    }
}
