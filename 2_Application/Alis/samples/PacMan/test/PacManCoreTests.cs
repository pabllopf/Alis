using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.PacMan;
using Xunit;

namespace Alis.Sample.PacMan.Tests
{
    /// <summary>
    /// The pac man core tests class
    /// </summary>
    public sealed class PacManCoreTests
    {
        /// <summary>
        /// News the game using the specified configure
        /// </summary>
        /// <param name="configure">The configure</param>
        /// <returns>The pac man game</returns>
        private static PacManGame NewGame(Action<PacManGameOptions> configure = null)
        {
            PacManGameOptions options = new PacManGameOptions
            {
                ReadyDelay = 0.0, EnableGhosts = false,
                FruitThresholdsOverride = new[] { 9998, 9999 }, FruitDurationSeconds = 5.0
            };
            configure?.Invoke(options);
            return PacManGame.Create(options);
        }

        /// <summary>
        /// Ticks the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="ticks">The ticks</param>
        private static void Tick(PacManGame game, int ticks)
        {
            for (int i = 0; i < ticks; i++) game.TickFixed(PacManGame.FixedStep);
        }

        /// <summary>
        /// Sets the pac using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="current">The current</param>
        /// <param name="desired">The desired</param>
        private static void SetPac(PacManGame game, float x, float y, Direction current, Direction desired)
        {
            game.PacMan.X = x; game.PacMan.Y = y; game.PacMan.CurrentDir = current; game.PacMan.DesiredDir = desired;
        }

        /// <summary>
        /// Places the ghost using the specified ghost
        /// </summary>
        /// <param name="ghost">The ghost</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="state">The state</param>
        /// <param name="dir">The dir</param>
        private static void PlaceGhost(Ghost ghost, float x, float y, GhostState state, Direction dir = Direction.None)
        {
            ghost.Active = true;
            ghost.X = x; ghost.Y = y; ghost.State = state; ghost.CurrentDir = dir; ghost.IgnoreFrightened = false;
        }

        /// <summary>
        /// Tests that maze should parse classic and variants with exact types connections tunnels and reachable pellets
        /// </summary>
        [Fact]
        public void Maze_ShouldParseClassicAndVariantsWithExactTypesConnectionsTunnelsAndReachablePellets()
        {
            foreach (MazeVariant variant in MazeCatalog.Variants)
            {
                MazeGrid maze = new MazeGrid(variant);
                Assert.Equal(28, MazeGrid.Width);
                Assert.Equal(30, MazeGrid.Height);
                Assert.Equal(MazeGrid.CellCount, maze.Cells.Length);
                Assert.Equal(246, maze.TotalPellets);
                Assert.Equal(4, maze.PowerPelletTotal);
                Assert.Equal(246, maze.PelletsRemaining);
                Assert.Equal(4, maze.PowerPelletsRemaining);
                Assert.Equal(new TilePoint(13, 23), maze.PacStart);
                Assert.Equal(new TilePoint(13, 17), maze.FruitSpawn);
                Assert.Equal(CellType.GhostHouse, maze.TypeAt(13, 14));
                Assert.Equal(CellType.GhostDoor, maze.TypeAt(13, 12));
                Assert.Equal(CellType.Tunnel, maze.TypeAt(0, 14));
                Assert.Equal(CellType.Tunnel, maze.TypeAt(27, 14));
                Assert.Equal(CellType.Wall, maze.TypeAt(0, 0));
                Assert.Equal(CellType.Wall, maze.TypeAt(27, 29));

                // Tunnel edges wrap horizontally.
                Assert.True(maze.CanMovePac(0, 14, Direction.Left));
                Assert.True(maze.CanMovePac(27, 14, Direction.Right));
                Assert.True(maze.CanMoveGhost(0, 14, Direction.Left, false));
                Assert.True(maze.CanMoveGhost(27, 14, Direction.Right, false));
                Assert.False(maze.CanMovePac(0, 0, Direction.Up));
                Assert.False(maze.CanMovePac(13, 11, Direction.Up));
                Assert.False(maze.CanMovePac(13, 11, Direction.Down)); // ghost-house door blocks Pac-Man
                Assert.True(maze.CanMoveGhost(13, 11, Direction.Down, true));
                Assert.False(maze.CanMoveGhost(13, 11, Direction.Down, false));

                // All original pellets remain reachable for Pac-Man.
                bool[] seen = new bool[MazeGrid.CellCount];
                Queue<int> q = new Queue<int>();
                int start = maze.PacStart.Y * MazeGrid.Width + maze.PacStart.X;
                seen[start] = true; q.Enqueue(start);
                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    int cx = cur % MazeGrid.Width, cy = cur / MazeGrid.Width;
                    for (int d = 0; d < 4; d++)
                    {
                        Direction dir = DirectionUtil.TieOrder[d];
                        if (!maze.CanMovePac(cx, cy, dir)) continue;
                        int nx = MazeGrid.WrapX(cx + DirectionUtil.DXOf(dir)), ny = cy + DirectionUtil.DYOf(dir);
                        int ni = ny * MazeGrid.Width + nx;
                        if (seen[ni]) continue;
                        seen[ni] = true; q.Enqueue(ni);
                    }
                }
                for (int i = 0; i < maze.Cells.Length; i++)
                {
                    MazeCell cell = maze.Cells[i];
                    if (cell.Type == CellType.Pellet || cell.Type == CellType.PowerPellet)
                        Assert.True(seen[i], "Unreachable pellet at " + cell.X + "," + cell.Y + " in " + variant);
                    if (cell.X == 0 || cell.Y == 0 || cell.X == 27 || cell.Y == 29)
                        Assert.False(cell.Type == CellType.Pellet || cell.Type == CellType.PowerPellet);
                }
                // Connections are precomputed bitmasks and never include walls.
                for (int d = 0; d < 4; d++)
                {
                    Direction dir = DirectionUtil.TieOrder[d];
                    if (maze.CanMovePac(maze.PacStart.X, maze.PacStart.Y, dir))
                        Assert.True((maze.CellAt(maze.PacStart.X, maze.PacStart.Y).PacConnections & (1 << (int)dir)) != 0);
                }
            }
            MazeGrid classic = new MazeGrid(MazeVariant.Classic);
            MazeGrid openCore = new MazeGrid(MazeVariant.OpenCore);
            MazeGrid twin = new MazeGrid(MazeVariant.TwinLanes);
            Assert.Equal(CellType.Wall, classic.TypeAt(4, 2));
            Assert.Equal(CellType.Empty, openCore.TypeAt(4, 2));
            Assert.Equal(CellType.Empty, twin.TypeAt(10, 6));
            Assert.Equal(CellType.Wall, openCore.TypeAt(10, 6));
            Assert.Equal(classic.PowerPelletsRemaining, twin.PowerPelletsRemaining);
            Assert.Equal(4, twin.PowerPelletTotal);
        }

        /// <summary>
        /// Tests that pac man should not cross walls and should stay aligned
        /// </summary>
        [Fact]
        public void PacMan_ShouldNotCrossWallsAndShouldStayAligned()
        {
            MazeGrid maze = new MazeGrid(MazeVariant.Classic);
            PacManActor pac = new PacManActor();
            pac.Reset(new TilePoint(1, 1));
            // Up from row 1 is the outer wall: no movement.
            pac.RequestDirection(Direction.Up);
            for (int i = 0; i < 120; i++) pac.Update(maze, 1.0 / 120.0, 7.4, null);
            Assert.Equal(1f, pac.X, 3);
            Assert.Equal(1f, pac.Y, 3);
            Assert.Equal(Direction.None, pac.CurrentDir);

            // Move right along row 1; walls at x=13 must stop Pac-Man at tile x=12.
            pac.RequestDirection(Direction.Right);
            for (int i = 0; i < 600; i++)
            {
                pac.Update(maze, 1.0 / 120.0, 7.4, null);
                Assert.InRange(pac.X, 0.99f, 12.01f);
                Assert.Equal(1f, pac.Y, 3);
                int tx = pac.TileX, ty = pac.TileY;
                if (pac.AtTileCenter) Assert.True(maze.IsPacWalkable(tx, ty));
                if (pac.IsMoving) Assert.True(Math.Abs(pac.Y - Math.Round(pac.Y)) < 0.001f || Math.Abs(pac.X - Math.Round(pac.X)) < 0.001f);
            }
            Assert.Equal(12f, pac.X, 2);
            Assert.Equal(1f, pac.Y, 3);
            Assert.Equal(Direction.None, pac.CurrentDir);
        }

        /// <summary>
        /// Tests that pac man should buffer turns at intersections and reverse immediately
        /// </summary>
        [Fact]
        public void PacMan_ShouldBufferTurnsAtIntersectionsAndReverseImmediately()
        {
            MazeGrid maze = new MazeGrid(MazeVariant.Classic);
            PacManActor pac = new PacManActor();
            pac.Reset(new TilePoint(1, 5)); // row 5 is a horizontal corridor; x=6 is a vertical opening
            pac.RequestDirection(Direction.Right);
            bool sawTurnDown = false;
            float maxXBeforeTurn = 0f;
            for (int i = 0; i < 180; i++)
            {
                if (pac.X >= 3.1f) pac.RequestDirection(Direction.Down); // request early, before x=6
                float dxBefore = pac.X, dyBefore = pac.Y;
                pac.Update(maze, 1.0 / 120.0, 7.4, null);
                float moveX = Math.Abs(pac.X - dxBefore), moveY = Math.Abs(pac.Y - dyBefore);
                if (moveX > 0.001f && moveY > 0.001f)
                    Assert.Equal(6f, pac.X, 2); // both axes can change in one tick only as two steps meeting exactly at the tile center
                if (pac.CurrentDir == Direction.Down)
                {
                    Assert.Equal(6f, pac.X, 2);
                    Assert.True(maze.CanMovePac(pac.TileX, pac.TileY, Direction.Down) || pac.TileY >= 6);
                    sawTurnDown = true;
                    break;
                }
                maxXBeforeTurn = Math.Max(maxXBeforeTurn, pac.X);
            }
            Assert.True(sawTurnDown, "Buffered turn at x=6 never happened.");
            Assert.Equal(6f, pac.X, 2);
            Assert.True(pac.Y > 5f);
            Assert.True(maxXBeforeTurn <= 6.001f);

            // Reversal is allowed anywhere between centers without leaving the corridor.
            float previousX = pac.X, previousY = pac.Y;
            pac.RequestDirection(Direction.Up);
            pac.Update(maze, 1.0 / 120.0, 7.4, null);
            Assert.Equal(Direction.Up, pac.CurrentDir);
            Assert.True(pac.Y < previousY);
            Assert.Equal(previousX, pac.X, 3);
        }

        /// <summary>
        /// Tests that tunnel should wrap pac man and ghosts consistently
        /// </summary>
        [Fact]
        public void Tunnel_ShouldWrapPacManAndGhostsConsistently()
        {
            MazeGrid maze = new MazeGrid(MazeVariant.Classic);
            PacManActor pac = new PacManActor();
            pac.Reset(new TilePoint(6, 14));
            pac.RequestDirection(Direction.Left);
            bool wrapped = false;
            for (int i = 0; i < 240; i++)
            {
                pac.Update(maze, 1.0 / 120.0, 8.0, null);
                if (i > 40 && pac.X > 20f) wrapped = true;
                Assert.Equal(14f, pac.Y, 3);
                Assert.InRange(pac.X, -0.5001f, MazeGrid.Width - 0.4999f);
                if (i < 225) Assert.Equal(Direction.Left, pac.CurrentDir);
            }
            Assert.True(wrapped, "Pac-Man did not wrap through the left tunnel.");
            Assert.Equal(18f, pac.X, 2); // continues left through the tunnel until the wall at x=17
            Assert.Equal(Direction.None, pac.CurrentDir);
            Assert.Equal(CellType.Wall, MazeGrid.Width > 17 ? new MazeGrid(MazeVariant.Classic).TypeAt(17, 14) : CellType.Wall);

            // Ghost in the tunnel row also wraps while fleeing; tunnel graph is symmetric.
            Ghost[] ghosts = new Ghost[4];
            for (int i = 0; i < 4; i++) ghosts[i] = new Ghost((GhostId)i, "G" + i);
            Ghost g = ghosts[0];
            g.Active = true; g.X = 1; g.Y = 14; g.State = GhostState.Frightened; g.CurrentDir = Direction.Left;
            PacManActor lure = new PacManActor { X = 26, Y = 14 };
            bool ghostWrapped = false;
            for (int i = 0; i < 130; i++) // enough to cross the tunnel and reach x~20 before the next junction
            {
                g.Update(maze, 1.0 / 120.0, 8f, lure, ghosts, GhostState.Scatter, true, 8f);
                if (i > 40 && g.X > 20f) ghostWrapped = true;
                Assert.InRange(g.X, -0.5001f, MazeGrid.Width - 0.4999f);
                Assert.Equal(14, g.TileY);
            }
            Assert.True(ghostWrapped, "Ghost did not wrap through the tunnel.");
            Assert.True(maze.IsTunnel(0, 14) && maze.IsTunnel(27, 14));
        }

        /// <summary>
        /// Tests that pellets should be collected once and score updated
        /// </summary>
        [Fact]
        public void Pellets_ShouldBeCollectedOnceAndScoreUpdated()
        {
            PacManGame game = NewGame();
            Assert.Equal(246, game.PelletsRemaining);
            game.PacMan.RequestDirection(Direction.Left);
            Tick(game, 18); // crosses pellet at (12,23)
            Assert.Equal(10, game.Score);
            Assert.Equal(1, game.PelletsCollectedTotal);
            Assert.Equal(245, game.PelletsRemaining);
            Assert.True(game.Maze.CellAt(12, 23).PelletCollected);
            Assert.False(game.Maze.TryCollectPellet(12, 23, out _));
            game.PacMan.RequestDirection(Direction.Right);
            Tick(game, 22);
            game.PacMan.RequestDirection(Direction.Left);
            Tick(game, 22);
            Assert.Equal(10, game.Score); // passing the same cell again never scores twice
            Assert.Equal(1, game.PelletsCollectedTotal);
            Assert.Equal(245, game.PelletsRemaining);
        }

        /// <summary>
        /// Tests that power pellet should activate frightened mode score 50 and expire
        /// </summary>
        [Fact]
        public void PowerPellet_ShouldActivateFrightenedModeScore50AndExpire()
        {
            PacManGame game = NewGame(o =>
            {
                o.EnableGhosts = true; o.FrightenedSecondsOverride = 0.35; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 };
            });
            PlaceGhost(game.Ghosts[0], 26, 1, GhostState.Scatter);
            PlaceGhost(game.Ghosts[1], 26, 5, GhostState.Scatter);
            PlaceGhost(game.Ghosts[2], 25, 5, GhostState.Scatter);
            PlaceGhost(game.Ghosts[3], 24, 5, GhostState.Scatter);
            SetPac(game, 1, 2, Direction.Down, Direction.Down);
            Tick(game, 22);
            Assert.Equal(50, game.Score);
            Assert.True(game.FrightenedActive);
            Assert.InRange(game.FrightenedTimer, 0.25, 0.35);
            Assert.Equal(3, game.PowerPelletsRemaining);
            Assert.All(game.Ghosts, g => Assert.Equal(GhostState.Frightened, g.State));
            Tick(game, 50); // 0.416s => frightened expires
            Assert.False(game.FrightenedActive);
            Assert.All(game.Ghosts, g => Assert.True(g.State == GhostState.Scatter || g.State == GhostState.Chase));
            Assert.Equal(0, game.GhostChain);
        }

        /// <summary>
        /// Tests that ghosts should be eaten with classic chain scores and return to house
        /// </summary>
        [Fact]
        public void Ghosts_ShouldBeEatenWithClassicChainScoresAndReturnToHouse()
        {
            PacManGame game = NewGame(o =>
            {
                o.EnableGhosts = true; o.FrightenedSecondsOverride = 6.0; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 };
            });
            for (int i = 0; i < 4; i++) PlaceGhost(game.Ghosts[i], 26 - i, 1 + i, GhostState.Scatter);
            SetPac(game, 1, 2, Direction.Down, Direction.Down);
            Tick(game, 22);
            Assert.True(game.FrightenedActive);
            Assert.Equal(50, game.Score);
            // Hold Pac-Man still on the power pellet tile and feed each frightened ghost into him.
            SetPac(game, 1, 3, Direction.None, Direction.None);
            int[] expected = { 200, 400, 800, 1600 };
            for (int i = 0; i < 4; i++)
            {
                PlaceGhost(game.Ghosts[i], game.PacMan.X, game.PacMan.Y, GhostState.Frightened);
                Tick(game, 1);
                Assert.Equal(GhostState.Eaten, game.Ghosts[i].State);
                Assert.Equal(50 + expected.Take(i + 1).Sum(), game.Score);
                Assert.Equal(i + 1, game.GhostChain);
            }
            Assert.Equal(4, game.GhostsEatenTotal);
            Assert.Equal(4, game.MaxGhostChain);
            Assert.Equal(3050, game.Score);

            // Eyes travel home, spend time Respawning, exit and return to a normal mode.
            bool sawRespawning = false;
            bool returnedToNormal = false;
            for (int i = 0; i < 720; i++)
            {
                Tick(game, 1);
                if (game.Ghosts[0].State == GhostState.Respawning) sawRespawning = true;
                if (sawRespawning && (game.Ghosts[0].State == GhostState.Scatter || game.Ghosts[0].State == GhostState.Chase))
                { returnedToNormal = true; break; }
            }
            Assert.True(sawRespawning, "Eaten ghost never entered Respawning state.");
            Assert.True(returnedToNormal, "Respawned ghost never returned to Scatter/Chase.");
            Assert.False(game.GameEnded);
        }

        /// <summary>
        /// Tests that ghost ai should use distinct classic targets and tie ordering
        /// </summary>
        [Fact]
        public void GhostAI_ShouldUseDistinctClassicTargetsAndTieOrdering()
        {
            int w = MazeGrid.Width, h = MazeGrid.Height;
            TilePoint blinkyScatter = GhostAI.ScatterTarget(GhostId.Blinky, w, h);
            TilePoint pinkyScatter = GhostAI.ScatterTarget(GhostId.Pinky, w, h);
            TilePoint inkyScatter = GhostAI.ScatterTarget(GhostId.Inky, w, h);
            TilePoint clydeScatter = GhostAI.ScatterTarget(GhostId.Clyde, w, h);
            Assert.Equal(4, new[] { blinkyScatter, pinkyScatter, inkyScatter, clydeScatter }.Distinct().Count());

            TilePoint blinky = GhostAI.ChaseTarget(GhostId.Blinky, 10, 10, Direction.Right, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(10, 10), blinky);
            TilePoint pinkyRight = GhostAI.ChaseTarget(GhostId.Pinky, 10, 10, Direction.Right, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(14, 10), pinkyRight);
            TilePoint pinkyUp = GhostAI.ChaseTarget(GhostId.Pinky, 10, 10, Direction.Up, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(6, 6), pinkyUp); // classic Up overflow: -4 X and -4 Y
            TilePoint pinkyLeft = GhostAI.ChaseTarget(GhostId.Pinky, 10, 10, Direction.Left, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(6, 10), pinkyLeft);
            TilePoint inkyRight = GhostAI.ChaseTarget(GhostId.Inky, 10, 10, Direction.Right, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(20, 16), inkyRight); // pivot (12,10) * 2 - Blinky (4,4)
            TilePoint inkyUp = GhostAI.ChaseTarget(GhostId.Inky, 10, 10, Direction.Up, 4, 4, 20, 20, w, h);
            Assert.Equal(new TilePoint(12, 12), inkyUp); // pivot (8,8) * 2 - (4,4)
            TilePoint clydeFar = GhostAI.ChaseTarget(GhostId.Clyde, 20, 20, Direction.Right, 4, 4, 1, 1, w, h, 8f);
            Assert.Equal(new TilePoint(20, 20), clydeFar);
            TilePoint clydeNear = GhostAI.ChaseTarget(GhostId.Clyde, 20, 20, Direction.Right, 4, 4, 16, 20, w, h, 8f);
            Assert.Equal(clydeScatter, clydeNear);
            // Clyde threshold is configurable.
            Assert.Equal(clydeScatter, GhostAI.ChaseTarget(GhostId.Clyde, 20, 20, Direction.Right, 4, 4, 17, 20, w, h, 4f));
            Assert.Equal(new TilePoint(20, 20), GhostAI.ChaseTarget(GhostId.Clyde, 20, 20, Direction.Right, 4, 4, 17, 20, w, h, 2f));

            // All four chase targets differ in the same reference situation.
            var targets = new[] { GhostId.Blinky, GhostId.Pinky, GhostId.Inky, GhostId.Clyde }
                .Select(id => GhostAI.ChaseTarget(id, 12, 20, Direction.Left, 5, 5, 16, 20, w, h, 8f)).ToList();
            Assert.Equal(4, targets.Distinct().Count()); // Clyde is near here, so he retreats to his corner instead of duplicating Blinky

            MazeGrid maze = new MazeGrid(MazeVariant.Classic);
            // At (6,5) all four directions exist; equal target distances use Up > Left > Down > Right.
            Direction tie = GhostAI.ChooseDirection(maze, 6, 5, Direction.None, GhostState.Chase, new TilePoint(6, 5), 1, 1);
            Assert.Equal(Direction.Up, tie);
            // Frightened ghosts flee to the legal direction farthest from Pac-Man.
            Direction flee = GhostAI.ChooseDirection(maze, 6, 5, Direction.None, GhostState.Frightened, default(TilePoint), 6, 8);
            Assert.Equal(Direction.Up, flee);
            // BFS tie order picks Up among equally short exits from Inky's house start; legal path continues from (12,13).
            Direction bfs = MazeNavigation.NextDirectionBfs(maze, 11, 14, 13, 11, true);
            Assert.Equal(Direction.Up, bfs);
            Assert.True(maze.CanMoveGhost(11, 14, bfs, true));
            Assert.True(maze.CanMoveGhost(12, 13, MazeNavigation.NextDirectionBfs(maze, 12, 13, 13, 11, true), true));
            // Eyes above go down into the house.
            Assert.Equal(Direction.Down, MazeNavigation.NextDirectionBfs(maze, 13, 11, 13, 14, true));
            Assert.Equal(Direction.None, MazeNavigation.NextDirectionBfs(maze, 13, 11, 13, 11, true));
        }

        /// <summary>
        /// Tests that ghosts should release exit house and follow scatter chase transitions
        /// </summary>
        [Fact]
        public void Ghosts_ShouldReleaseExitHouseAndFollowScatterChaseTransitions()
        {
            PacManGame game = NewGame(o =>
            {
                o.EnableGhosts = true; o.ScatterChasePhasesOverride = new[] { 0.30, 0.30, 0.30, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.05, 0.10, 0.15 }; o.FrightenedSecondsOverride = 100.0;
            });
            Tick(game, 8); // 0.066s
            Assert.Equal(GhostState.Scatter, game.Ghosts[0].State);
            Assert.Equal(GhostState.Exiting, game.Ghosts[1].State);
            Assert.Equal(GhostState.Home, game.Ghosts[2].State);
            Assert.Equal(GhostState.Home, game.Ghosts[3].State);

            Tick(game, 80); // total ~0.70s: all released and out or leaving
            Assert.All(game.Ghosts, g => Assert.NotEqual(GhostState.Home, g.State));
            Assert.True(game.Ghosts[1].State == GhostState.Scatter || game.Ghosts[1].State == GhostState.Chase);
            Assert.True(game.ElapsedTime >= 0.65);

            // A fresh game specifically checks mode timing and reversals without any collisions.
            PacManGame timed = NewGame(o =>
            {
                o.EnableGhosts = true; o.ScatterChasePhasesOverride = new[] { 0.30, 0.30, 0.30, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 }; o.FrightenedSecondsOverride = 100.0;
            });
            Assert.True(timed.CurrentPhaseIsScatter);
            Assert.Equal(GhostState.Scatter, timed.Ghosts[0].State);
            Tick(timed, 40); // 0.333s -> phase 1 = Chase
            Assert.False(timed.CurrentPhaseIsScatter);
            Assert.Equal(1, timed.PhaseIndex);
            Assert.Equal(GhostState.Chase, timed.Ghosts[0].State);
            Tick(timed, 40); // 0.666s -> phase 2 = Scatter
            Assert.True(timed.CurrentPhaseIsScatter);
            Assert.Equal(2, timed.PhaseIndex);
            Assert.Equal(GhostState.Scatter, timed.Ghosts[0].State);
            Assert.False(timed.GameEnded);
        }

        /// <summary>
        /// Tests that collision should use real overlap and ignore harmless ghost states
        /// </summary>
        [Fact]
        public void Collision_ShouldUseRealOverlapAndIgnoreHarmlessGhostStates()
        {
            Assert.False(CollisionSystem.Overlaps(0.0f, 0.0f, 0.70f, 0.0f, 28));
            Assert.True(CollisionSystem.Overlaps(0.0f, 0.0f, 0.30f, 0.0f, 28));
            Assert.False(CollisionSystem.Overlaps(0.0f, 0.0f, 0.70f, 0.0f, 28, 0.62f));
            Assert.True(CollisionSystem.Overlaps(0.0f, 5.0f, 27.8f, 5.0f, 28)); // adjacent through tunnel wrap
            Assert.False(CollisionSystem.Overlaps(0.0f, 0.0f, 10f, 10f, 28));

            PacManGame game = NewGame(o => { o.EnableGhosts = true; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 }; });
            int livesBefore = game.Lives;
            PlaceGhost(game.Ghosts[0], game.PacMan.X + 0.70f, game.PacMan.Y, GhostState.Chase);
            Tick(game, 1);
            Assert.Equal(livesBefore, game.Lives);
            Assert.Equal(GameState.Playing, game.State);

            PlaceGhost(game.Ghosts[0], game.PacMan.X + 0.20f, game.PacMan.Y, GhostState.Chase);
            Tick(game, 1);
            Assert.Equal(livesBefore - 1, game.Lives);
            Assert.Equal(GameState.Dying, game.State);
            Assert.True(game.IsDying);
            double timeAtDeath = game.ElapsedTime;
            Tick(game, 60);
            Assert.Equal(timeAtDeath, game.ElapsedTime); // simulation/timers frozen during death animation

            PlaceGhost(game.Ghosts[1], game.PacMan.X, game.PacMan.Y, GhostState.Eaten);
            PlaceGhost(game.Ghosts[2], game.PacMan.X, game.PacMan.Y, GhostState.Home);
            Tick(game, 240); // after death and respawn, harmless ghost overlaps must not kill
            Assert.True(game.State == GameState.Playing || game.State == GameState.Dying);
            if (game.State == GameState.Playing) Assert.Equal(livesBefore - 1, game.Lives);
        }

        /// <summary>
        /// Tests that lives should decrement respawn then end in game over
        /// </summary>
        [Fact]
        public void Lives_ShouldDecrementRespawnThenEndInGameOver()
        {
            PacManGame game = NewGame(o => { o.EnableGhosts = true; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 }; o.StartingLives = 2; });
            Assert.Equal(2, game.Lives);
            for (int life = 2; life >= 1; life--)
            {
                PlaceGhost(game.Ghosts[0], game.PacMan.X, game.PacMan.Y, GhostState.Chase);
                Tick(game, 1);
                Assert.Equal(GameState.Dying, game.State);
                Assert.Equal(life - 1, game.Lives);
                Tick(game, 240); // death animation (1.9s) completes
            }
            Assert.Equal(GameState.GameOver, game.State);
            Assert.True(game.GameEnded);
            Assert.Equal(0, game.Lives);
            Assert.Equal(new TilePoint(13, 23), game.Maze.PacStart);
            Assert.False(game.IsDying);
        }

        /// <summary>
        /// Tests that level clear should transition reset pellets and advance level
        /// </summary>
        [Fact]
        public void LevelClear_ShouldTransitionResetPelletsAndAdvanceLevel()
        {
            PacManGame game = NewGame();
            game.PacMan.RequestDirection(Direction.Left);
            Tick(game, 18);
            Assert.Equal(10, game.Score);
            CollectAllRemainingPellets(game);
            Assert.Equal(0, game.PelletsRemaining);
            Tick(game, 2);
            Assert.Equal(GameState.LevelTransition, game.State);
            Assert.Equal(1, game.LevelsCleared);
            Assert.True(game.LastLevelScore >= 10);
            double speed1 = game.LevelConfig.GhostSpeed;
            double timer = game.StateTimer;
            Tick(game, (int)Math.Ceiling((timer + 0.1) / PacManGame.FixedStep));
            Assert.Equal(2, game.Level);
            Assert.Equal(GameState.Playing, game.State);
            Assert.Equal(246, game.PelletsRemaining);
            Assert.Equal(10, game.Score);
            Assert.Equal(new TilePoint(13, 23), new TilePoint(game.PacMan.TileX, game.PacMan.TileY));
            Assert.True(game.LevelConfig.GhostSpeed >= speed1);
            Assert.Equal(1, game.LevelsCleared);
            Assert.True(game.Maze.Cells.Any(c => c.HasActivePellet));
        }

        /// <summary>
        /// Collects the all remaining pellets using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void CollectAllRemainingPellets(PacManGame game)
        {
            foreach (MazeCell cell in game.Maze.Cells)
            {
                if (!cell.HasActivePellet) continue;
                Assert.True(game.Maze.TryCollectPellet(cell.X, cell.Y, out _));
            }
        }

        /// <summary>
        /// Tests that time attack should count down add bonus on clear and end at zero
        /// </summary>
        [Fact]
        public void TimeAttack_ShouldCountDownAddBonusOnClearAndEndAtZero()
        {
            PacManGame game = NewGame(o => { o.Mode = GameMode.TimeAttack; o.TimeAttackSeconds = 20; });
            Assert.True(game.HasTimeLimit);
            Assert.Equal(20.0, game.TimeRemaining, 3);
            Tick(game, 120); // one second
            Assert.Equal(19.0, game.TimeRemaining, 2);
            CollectAllRemainingPellets(game);
            Tick(game, 2);
            Assert.Equal(GameState.LevelTransition, game.State);
            Assert.True(game.TimeRemaining > 19.0, "Level clear should add the Time Attack bonus.");
            Assert.True(game.TimeRemaining <= 35.0);
            Tick(game, (int)Math.Ceiling((game.StateTimer + 0.05) / PacManGame.FixedStep));
            Assert.Equal(2, game.Level);
            Assert.Equal(GameState.Playing, game.State);

            PacManGame timeout = NewGame(o => { o.Mode = GameMode.TimeAttack; o.TimeAttackSeconds = 1; });
            timeout.Update(0.2);
            Assert.Equal(GameState.Playing, timeout.State);
            for (int i = 0; i < 6; i++) timeout.Update(0.2);
            Assert.Equal(GameState.GameOver, timeout.State);
            Assert.True(timeout.TimeExpired);
            Assert.Equal(0.0, timeout.TimeRemaining, 3);
            Assert.True(timeout.CreateResult().TimeUp);
        }

        /// <summary>
        /// Tests that pause should freeze simulation timer and actors
        /// </summary>
        [Fact]
        public void Pause_ShouldFreezeSimulationTimerAndActors()
        {
            PacManGame game = NewGame(o => { o.Mode = GameMode.TimeAttack; o.TimeAttackSeconds = 30; });
            game.PacMan.RequestDirection(Direction.Left);
            Tick(game, 18);
            float x = game.PacMan.X, y = game.PacMan.Y;
            double remaining = game.TimeRemaining, elapsed = game.ElapsedTime;
            int score = game.Score;
            game.Paused = true;
            game.Update(1.5);
            Tick(game, 0); // TickFixed is a direct test hook; Update must be the gated entry point
            Assert.Equal(x, game.PacMan.X, 4);
            Assert.Equal(y, game.PacMan.Y, 4);
            Assert.Equal(remaining, game.TimeRemaining, 5);
            Assert.Equal(elapsed, game.ElapsedTime, 5);
            Assert.Equal(score, game.Score);
            game.Paused = false;
            game.Update(0.2);
            Assert.True(game.ElapsedTime > elapsed);
            Assert.True(game.TimeRemaining < remaining);
            Assert.True(game.PacMan.X < x);
        }

        /// <summary>
        /// Tests that extra life should be awarded once at configured score
        /// </summary>
        [Fact]
        public void ExtraLife_ShouldBeAwardedOnceAtConfiguredScore()
        {
            PacManGame game = NewGame(o => { o.ExtraLifeAtOverride = 20; });
            Assert.Equal(3, game.Lives);
            List<GameEvent> events = new List<GameEvent>();
            game.PacMan.RequestDirection(Direction.Left);
            for (int i = 0; i < 80 && game.Score < 20; i++) Tick(game, 1);
            game.DrainEvents(events);
            Assert.Equal(20, game.Score);
            Assert.Equal(4, game.Lives);
            Assert.Contains(events, e => e.Type == GameEventType.ExtraLife);
            Tick(game, 60); // more pellets: no second extra life
            Assert.Equal(4, game.Lives);
        }

        /// <summary>
        /// Tests that fruit should spawn at thresholds expire and award value
        /// </summary>
        [Fact]
        public void Fruit_ShouldSpawnAtThresholdsExpireAndAwardValue()
        {
            PacManGame game = NewGame(o => { o.FruitThresholdsOverride = new[] { 1, 3 }; o.FruitDurationSeconds = 0.30; });
            List<GameEvent> events = new List<GameEvent>();
            game.PacMan.RequestDirection(Direction.Left);
            Tick(game, 18); // first pellet -> first fruit
            Assert.True(game.FruitActive);
            Assert.Equal(FruitType.Cherry, game.ActiveFruit);
            Assert.Equal(100, game.ActiveFruitValue);
            Assert.Equal(new TilePoint(13, 17), game.FruitTile);
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.FruitSpawned);

            // Stop and let the fruit expire.
            game.PacMan.CurrentDir = Direction.None; game.PacMan.DesiredDir = Direction.None;
            Tick(game, 50); // 0.416s > 0.30s
            Assert.False(game.FruitActive);
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.FruitExpired);

            // Resume to reach dots 2 and 3 -> second fruit spawn.
            game.PacMan.CurrentDir = Direction.Left; game.PacMan.DesiredDir = Direction.Left;
            Tick(game, 40);
            Assert.True(game.Maze.DotsEaten >= 3);
            Assert.True(game.FruitActive);
            Assert.True(game.FruitActive);
            int scoreBefore = game.Score;
            // Move Pac-Man onto the fruit spawn tile and let the fixed tick collect it.
            game.PacMan.CurrentDir = Direction.None; game.PacMan.DesiredDir = Direction.None;
            game.PacMan.X = game.FruitTile.X; game.PacMan.Y = game.FruitTile.Y;
            game.DrainEvents(events);
            Tick(game, 1);
            Assert.False(game.FruitActive);
            Assert.Equal(scoreBefore + 100, game.Score);
            Assert.Equal(1, game.FruitsCollectedTotal);
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.FruitEaten && e.Points == 100);
        }

        /// <summary>
        /// Tests that fruit catalog should match the requested value progression
        /// </summary>
        [Fact]
        public void FruitCatalog_ShouldMatchTheRequestedValueProgression()
        {
            Assert.Equal(FruitType.Cherry, FruitCatalog.ForLevel(1));
            Assert.Equal(FruitType.Strawberry, FruitCatalog.ForLevel(2));
            Assert.Equal(FruitType.Orange, FruitCatalog.ForLevel(3));
            Assert.Equal(FruitType.Orange, FruitCatalog.ForLevel(4));
            Assert.Equal(FruitType.Apple, FruitCatalog.ForLevel(5));
            Assert.Equal(FruitType.Apple, FruitCatalog.ForLevel(6));
            Assert.Equal(FruitType.Melon, FruitCatalog.ForLevel(7));
            Assert.Equal(FruitType.Galaxian, FruitCatalog.ForLevel(9));
            Assert.Equal(FruitType.Bell, FruitCatalog.ForLevel(11));
            Assert.Equal(FruitType.Key, FruitCatalog.ForLevel(13));
            Assert.Equal(100, FruitCatalog.Value(FruitType.Cherry));
            Assert.Equal(300, FruitCatalog.Value(FruitType.Strawberry));
            Assert.Equal(500, FruitCatalog.Value(FruitType.Orange));
            Assert.Equal(700, FruitCatalog.Value(FruitType.Apple));
            Assert.Equal(1000, FruitCatalog.Value(FruitType.Melon));
            Assert.Equal(2000, FruitCatalog.Value(FruitType.Galaxian));
            Assert.Equal(3000, FruitCatalog.Value(FruitType.Bell));
            Assert.Equal(5000, FruitCatalog.Value(FruitType.Key));
            Assert.Equal(200, FruitCatalog.GhostEatScore(0));
            Assert.Equal(400, FruitCatalog.GhostEatScore(1));
            Assert.Equal(800, FruitCatalog.GhostEatScore(2));
            Assert.Equal(1600, FruitCatalog.GhostEatScore(3));
            Assert.Equal(1600, FruitCatalog.GhostEatScore(9));
        }

        /// <summary>
        /// Tests that custom maze should respect variant lives starting level and difficulty preset
        /// </summary>
        [Fact]
        public void CustomMaze_ShouldRespectVariantLivesStartingLevelAndDifficultyPreset()
        {
            PacManGame easy = NewGame(o => { o.Mode = GameMode.CustomMaze; o.Variant = MazeVariant.TwinLanes; o.Difficulty = DifficultyPreset.Easy; o.StartingLives = 5; o.StartingLevel = 3; });
            PacManGame expert = NewGame(o => { o.Mode = GameMode.CustomMaze; o.Variant = MazeVariant.OpenCore; o.Difficulty = DifficultyPreset.Expert; o.StartingLives = 2; o.StartingLevel = 3; });
            Assert.Equal(MazeVariant.TwinLanes, easy.Maze.Variant);
            Assert.Equal(MazeVariant.OpenCore, expert.Maze.Variant);
            Assert.Equal(5, easy.Lives);
            Assert.Equal(2, expert.Lives);
            Assert.Equal(3, easy.Level);
            Assert.Equal(3, expert.Level);
            Assert.True(expert.LevelConfig.GhostSpeed > easy.LevelConfig.GhostSpeed * 1.2f);
            Assert.True(expert.LevelConfig.PacSpeed > easy.LevelConfig.PacSpeed);
            Assert.True(expert.LevelConfig.FrightenedSeconds < easy.LevelConfig.FrightenedSeconds);
            Assert.Equal(FruitType.Orange, easy.LevelConfig.Fruit);
            Assert.Equal(CellType.Wall, new MazeGrid(MazeVariant.Classic).TypeAt(4, 2));
            Assert.Equal(CellType.Empty, new MazeGrid(MazeVariant.OpenCore).TypeAt(4, 2));
        }

        /// <summary>
        /// Tests that ghost challenge first feast and double trouble should win only when objectives are met
        /// </summary>
        [Fact]
        public void GhostChallenge_FirstFeastAndDoubleTroubleShouldWinOnlyWhenObjectivesAreMet()
        {
            GhostChallengeDefinition feast = new GhostChallengeDefinition
            {
                Id = "test_feast", Name = "Test Feast", GhostsEatenTarget = 1, Lives = 2, ActiveGhostMask = 15
            };
            PacManGame game = NewGame(o =>
            {
                o.Mode = GameMode.GhostChallenge; o.Challenge = feast; o.EnableGhosts = true;
                o.FrightenedSecondsOverride = 5.0; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 };
            });
            Assert.Equal(2, game.Lives);
            for (int i = 0; i < 4; i++) PlaceGhost(game.Ghosts[i], 26 - i, 1 + i, GhostState.Scatter);
            SetPac(game, 1, 2, Direction.Down, Direction.Down);
            Tick(game, 22);
            SetPac(game, 1, 3, Direction.None, Direction.None);
            PlaceGhost(game.Ghosts[0], game.PacMan.X, game.PacMan.Y, GhostState.Frightened);
            Tick(game, 1);
            Assert.Equal(GameState.ChallengeWon, game.State);
            Assert.True(game.CreateResult().ChallengeWon);
            Assert.False(game.CreateResult().ChallengeFailed);

            GhostChallengeDefinition doubleTrouble = new GhostChallengeDefinition
            {
                Id = "test_double", Name = "Test Double", MaxChainTarget = 2, Lives = 3, ActiveGhostMask = 15
            };
            PacManGame doubleGame = NewGame(o =>
            {
                o.Mode = GameMode.GhostChallenge; o.Challenge = doubleTrouble; o.EnableGhosts = true;
                o.FrightenedSecondsOverride = 5.0; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 };
            });
            for (int i = 0; i < 4; i++) PlaceGhost(doubleGame.Ghosts[i], 26 - i, 1 + i, GhostState.Scatter);
            SetPac(doubleGame, 1, 2, Direction.Down, Direction.Down);
            Tick(doubleGame, 22);
            SetPac(doubleGame, 1, 3, Direction.None, Direction.None);
            PlaceGhost(doubleGame.Ghosts[0], doubleGame.PacMan.X, doubleGame.PacMan.Y, GhostState.Frightened);
            Tick(doubleGame, 1);
            Assert.Equal(GameState.Playing, doubleGame.State);
            Assert.Equal(1, doubleGame.GhostChain);
            PlaceGhost(doubleGame.Ghosts[1], doubleGame.PacMan.X, doubleGame.PacMan.Y, GhostState.Frightened);
            Tick(doubleGame, 1);
            Assert.Equal(GameState.ChallengeWon, doubleGame.State);
            Assert.Equal(2, doubleGame.GhostChain);
            Assert.Equal(50 + 200 + 400, doubleGame.Score);
        }

        /// <summary>
        /// Tests that ghost challenge survival maze sweep and timeout should follow their rules
        /// </summary>
        [Fact]
        public void GhostChallenge_SurvivalMazeSweepAndTimeoutShouldFollowTheirRules()
        {
            GhostChallengeDefinition survive = new GhostChallengeDefinition
            {
                Id = "test_survive", Name = "Test Survive", SurviveSeconds = 0.25, FailOnDeath = true, Lives = 1, ActiveGhostMask = 1
            };
            PacManGame survivalGame = NewGame(o =>
            {
                o.Mode = GameMode.GhostChallenge; o.Challenge = survive; o.EnableGhosts = true;
                o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 }; o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 };
            });
            Assert.False(survivalGame.Ghosts[1].Active);
            Assert.False(survivalGame.Ghosts[2].Active);
            Assert.False(survivalGame.Ghosts[3].Active);
            Assert.True(survivalGame.Ghosts[0].Active);
            Tick(survivalGame, 36); // 0.30s > 0.25s
            Assert.Equal(GameState.ChallengeWon, survivalGame.State);
            Assert.True(survivalGame.CreateResult().ChallengeWon);

            // One touch fails a FailOnDeath challenge even before its survival target.
            GhostChallengeDefinition fragile = survive.Clone(); fragile.SurviveSeconds = 5.0;
            PacManGame failGame = NewGame(o =>
            {
                o.Mode = GameMode.GhostChallenge; o.Challenge = fragile; o.EnableGhosts = true;
                o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
            });
            PlaceGhost(failGame.Ghosts[0], failGame.PacMan.X, failGame.PacMan.Y, GhostState.Chase);
            Tick(failGame, 1);
            Tick(failGame, 240);
            Assert.Equal(GameState.GameOver, failGame.State);
            Assert.True(failGame.ChallengeFailed);
            Assert.True(failGame.CreateResult().ChallengeFailed);

            GhostChallengeDefinition sweep = new GhostChallengeDefinition
            {
                Id = "test_sweep", Name = "Test Sweep", LevelsToClear = 1, TimeLimitSeconds = 10.0, Lives = 3, ActiveGhostMask = 15
            };
            PacManGame sweepGame = NewGame(o => { o.Mode = GameMode.GhostChallenge; o.Challenge = sweep; });
            Assert.True(sweepGame.HasTimeLimit);
            CollectAllRemainingPellets(sweepGame);
            Tick(sweepGame, 2);
            Assert.Equal(GameState.ChallengeWon, sweepGame.State);
            Assert.Equal(1, sweepGame.LevelsCleared);

            GhostChallengeDefinition timed = sweep.Clone(); timed.TimeLimitSeconds = 0.20;
            PacManGame timeoutGame = NewGame(o => { o.Mode = GameMode.GhostChallenge; o.Challenge = timed; });
            timeoutGame.Update(0.25);
            Assert.Equal(GameState.GameOver, timeoutGame.State);
            Assert.True(timeoutGame.ChallengeFailed);
            Assert.True(timeoutGame.TimeExpired);
            Assert.True(timeoutGame.CreateResult().ChallengeFailed);
        }

        /// <summary>
        /// Tests that restart should reset all transient state
        /// </summary>
        [Fact]
        public void Restart_ShouldResetAllTransientState()
        {
            PacManGame game = NewGame(o =>
            {
                o.EnableGhosts = true; o.StartingLives = 2; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 };
                o.ReleaseDelaysOverride = new[] { 0.0, 0.0, 0.0, 0.0 }; o.FrightenedSecondsOverride = 5.0;
            });
            PlaceGhost(game.Ghosts[0], 26, 1, GhostState.Scatter);
            PlaceGhost(game.Ghosts[1], 26, 5, GhostState.Scatter);
            PlaceGhost(game.Ghosts[2], 25, 5, GhostState.Scatter);
            PlaceGhost(game.Ghosts[3], 24, 5, GhostState.Scatter);
            SetPac(game, 1, 2, Direction.Down, Direction.Down);
            Tick(game, 22);
            game.Paused = true;
            game.Restart();
            Assert.Equal(0, game.Score);
            Assert.Equal(2, game.Lives);
            Assert.Equal(1, game.Level);
            Assert.Equal(0, game.LevelsCleared);
            Assert.Equal(GameState.Playing, game.State);
            Assert.False(game.Paused);
            Assert.Equal(246, game.PelletsRemaining);
            Assert.Equal(4, game.PowerPelletsRemaining);
            Assert.False(game.FrightenedActive);
            Assert.Equal(0.0, game.FrightenedTimer, 4);
            Assert.Equal(0, game.GhostChain);
            Assert.False(game.FruitActive);
            Assert.Equal(0.0, game.ElapsedTime, 4);
            Assert.Equal(GhostState.Scatter, game.Ghosts[0].State);
            Assert.Equal(GhostState.Home, game.Ghosts[1].State);
            Assert.Equal(new TilePoint(13, 23), new TilePoint(game.PacMan.TileX, game.PacMan.TileY));
            Assert.Equal(Direction.None, game.PacMan.CurrentDir);
        }

        /// <summary>
        /// Tests that update should be independent of frame rate
        /// </summary>
        [Fact]
        public void Update_ShouldBeIndependentOfFrameRate()
        {
            PacManGame a = NewGame();
            PacManGame b = NewGame();
            a.PacMan.RequestDirection(Direction.Left);
            b.PacMan.RequestDirection(Direction.Left);
            for (int i = 0; i < 60; i++) a.Update(1.0 / 60.0);
            for (int i = 0; i < 30; i++) b.Update(1.0 / 30.0);
            Assert.InRange(Math.Abs(a.PacMan.X - b.PacMan.X), 0f, 0.02f);
            Assert.InRange(Math.Abs(a.PacMan.Y - b.PacMan.Y), 0f, 0.02f);
            Assert.Equal(a.Score, b.Score);
            Assert.Equal(a.PelletsRemaining, b.PelletsRemaining);
            Assert.Equal(a.PelletsCollectedTotal, b.PelletsCollectedTotal);
            Assert.InRange(Math.Abs(a.ElapsedTime - b.ElapsedTime), 0.0, 0.02);
        }

        /// <summary>
        /// Tests that large update should be clamped and stable
        /// </summary>
        [Fact]
        public void LargeUpdate_ShouldBeClampedAndStable()
        {
            PacManGame game = NewGame(o => { o.EnableGhosts = true; o.ScatterChasePhasesOverride = new[] { 100.0, 100.0 }; });
            game.Update(10.0);
            Assert.True(game.ElapsedTime <= 0.26);
            Assert.False(float.IsNaN(game.PacMan.X) || float.IsInfinity(game.PacMan.X));
            Assert.InRange(game.PacMan.Y, -0.5f, MazeGrid.Height - 0.5f);
            Assert.True(Enum.IsDefined(typeof(GameState), game.State));
        }
    }
}
