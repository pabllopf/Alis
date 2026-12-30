// --------------------------------------------------------------------------
//  File:LevelTests.cs
//  Alis: ROPEBOUND - Physics Adventure - campaign, puzzle and progress tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>Structural, solvability, puzzle, save and performance tests for all eight levels.</summary>
    public class LevelTests
    {
        /// <summary>
        /// The test save class
        /// </summary>
        /// <seealso cref="IDisposable"/>
        private sealed class TestSave : IDisposable
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TestSave"/> class
            /// </summary>
            public TestSave()
            {
                Directory = Path.Combine(Path.GetTempPath(), "alis-ropebound-tests", Guid.NewGuid().ToString("N"));
                FilePath = Path.Combine(Directory, "progress.txt");
            }

            /// <summary>
            /// Gets the value of the directory
            /// </summary>
            public string Directory { get; }

            /// <summary>
            /// Gets the value of the file path
            /// </summary>
            public string FilePath { get; }

            /// <summary>
            /// Disposes this instance
            /// </summary>
            public void Dispose()
            {
                try
                {
                    if (System.IO.Directory.Exists(Directory))
                    {
                        System.IO.Directory.Delete(Directory, true);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>
        /// Steps the game using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void StepGame(RopeGame game, float seconds, float dt = RopeConfig.FixedDeltaTime)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                game.Update(dt);
            }
        }

        /// <summary>
        /// Teleports the player using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private static void TeleportPlayer(RopeGame game, float x, float y)
        {
            PhysicsBody body = game.PlayerBody;
            body.Position = new Vector2F(x, y);
            body.PreviousPosition = body.Position;
            body.Angle = 0f;
            body.PreviousAngle = 0f;
            body.Stop();
            game.Player.Grab.Release();
        }

        /// <summary>
        /// Tests that level catalog should define eight complete distinct physical puzzles
        /// </summary>
        [Fact]
        public void LevelCatalog_ShouldDefineEightCompleteDistinctPhysicalPuzzles()
        {
            Assert.Equal(RopeConfig.LevelCount, LevelCatalog.Count);
            Assert.Equal(8, LevelCatalog.All.Count);
            Assert.Null(LevelCatalog.Get(-1));
            Assert.Null(LevelCatalog.Get(8));
            List<LevelTheme> themes = new List<LevelTheme>();
            List<PuzzleKind> puzzles = new List<PuzzleKind>();
            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                LevelDefinition def = LevelCatalog.Get(i);
                Assert.NotNull(def);
                Assert.Equal(i, def.Index);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.False(string.IsNullOrWhiteSpace(def.Subtitle));
                Assert.False(string.IsNullOrWhiteSpace(def.Hint));
                Assert.True(def.Width >= RopeConfig.DesignWidth);
                Assert.True(def.Height >= RopeConfig.DesignHeight);
                Assert.True(def.Spawn.X > 0f && def.Spawn.X < def.Width);
                Assert.True(def.Spawn.Y > 0f && def.Spawn.Y < def.DeathY);
                Assert.NotNull(def.Build);
                Assert.NotNull(def.PuzzleCheck);
                themes.Add(def.Theme);
                puzzles.Add(def.Puzzle);
            }

            Assert.Equal(8, themes.Distinct().Count());
            Assert.Equal(8, puzzles.Distinct().Count());

            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                PhysicsWorld world = new PhysicsWorld();
                RopeManager ropes = new RopeManager(world, world.Constraints);
                LevelRuntime runtime = LevelLoader.Load(LevelCatalog.Get(i), world, ropes);
                Assert.NotNull(runtime);
                Assert.Equal(i, runtime.Index);
                Assert.NotNull(runtime.Definition);
                Assert.NotNull(runtime.Goal);
                Assert.True(runtime.Checkpoints.Count >= 2, "Level " + i + " needs checkpoints");
                Assert.True(runtime.Anchors.Count >= 1, "Level " + i + " needs anchors");
                Assert.True(ropes.Ropes.Count >= 1, "Level " + i + " needs ropes");
                Assert.True(world.Colliders.Count >= 1, "Level " + i + " needs platforms");
                Assert.True(world.Bodies.Count >= 1, "Level " + i + " needs physical bodies");
                Assert.False(runtime.PuzzleSolved);
                Assert.False(runtime.Completed);
                for (int r = 0; r < ropes.Ropes.Count; r++)
                {
                    Assert.True(Vec.IsFinite(ropes.Ropes[r].Particles[0].Position));
                }

                for (int b = 0; b < world.Bodies.Count; b++)
                {
                    Assert.True(Vec.IsFinite(world.Bodies[b].Position));
                }
            }

            // Specific content profile per level.
            LevelRuntime l0 = Load(0, out PhysicsWorld w0, out RopeManager r0);
            Assert.True(r0.Ropes.Count >= 2);
            Assert.True(w0.Bodies.Any(b => b.Tag == "crate"));
            Assert.NotEmpty(l0.Hazards);
            LevelRuntime l1 = Load(1, out PhysicsWorld w1, out RopeManager r1);
            Assert.Single(l1.Plates);
            Assert.Single(l1.Gates);
            Assert.Empty(l1.Pendulums);
            Assert.Equal(PuzzleKind.HeavyBox, l1.Definition.Puzzle);
            Assert.NotNull(l1.GetTrackedBody("crate"));
            LevelRuntime l2 = Load(2, out PhysicsWorld w2, out RopeManager r2);
            Assert.Single(l2.Pendulums);
            Assert.Single(l2.Breakables);
            Assert.Equal(PuzzleKind.Pendulum, l2.Definition.Puzzle);
            LevelRuntime l3 = Load(3, out PhysicsWorld w3, out RopeManager r3);
            Assert.Single(l3.Bridges);
            Assert.True(l3.Bridges[0].Planks.Count >= 12);
            LevelRuntime l4 = Load(4, out PhysicsWorld w4, out RopeManager r4);
            Assert.Single(l4.Pulleys);
            Assert.Single(l4.InteractiveLinks);
            Assert.NotNull(l4.GetTrackedBody("lift"));
            Assert.NotNull(l4.GetTrackedBody("counterweight"));
            LevelRuntime l5 = Load(5, out PhysicsWorld w5, out RopeManager r5);
            Assert.Single(l5.Pulleys);
            Assert.Single(l5.InteractiveLinks);
            Assert.NotNull(l5.GetTrackedBody("gate"));
            Assert.NotNull(l5.GetTrackedBody("counterweight"));
            Assert.Empty(l5.Bridges);
            LevelRuntime l6 = Load(6, out PhysicsWorld w6, out RopeManager r6);
            Assert.Single(l6.InteractiveLinks);
            Assert.Equal(0, l6.InteractiveLinks[0].RopeId);
            Assert.True(r6.Ropes.Any(r => r.Name == "BROKEN ROPE STUB"));
            LevelRuntime l7 = Load(7, out PhysicsWorld w7, out RopeManager r7);
            Assert.Single(l7.Pendulums);
            Assert.Single(l7.Breakables);
            Assert.Empty(l7.Bridges);
            Assert.Contains(r7.Ropes, r => r.Name == "MOVING ROPE" && r.Type == RopeType.MovingAnchor);
            Assert.Contains(r7.Ropes, r => r.Name == "EXIT CLIMB ROPE");
            Assert.NotNull(l7.GetTrackedBody("movingPlatform"));
            Assert.Equal("THE FIRST ROPE", l0.Name);
            Assert.Equal("THE FINAL SWING", l7.Name);
        }

        /// <summary>
        /// Loads the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="world">The world</param>
        /// <param name="ropes">The ropes</param>
        /// <returns>The level runtime</returns>
        private static LevelRuntime Load(int index, out PhysicsWorld world, out RopeManager ropes)
        {
            world = new PhysicsWorld();
            ropes = new RopeManager(world, world.Constraints);
            return LevelLoader.Load(LevelCatalog.Get(index), world, ropes);
        }

        /// <summary>
        /// Tests that level two heavy box should drag crate onto plate and open gate
        /// </summary>
        [Fact]
        public void LevelTwo_HeavyBox_ShouldDragCrateOntoPlateAndOpenGate()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(1);
            StepGame(game, 0.5f);
            LevelRuntime level = game.CurrentLevel;
            PressurePlate plate = level.Plates[0];
            Gate gate = level.Gates[0];
            PhysicsBody crate = level.GetTrackedBody("crate");
            Assert.NotNull(crate);
            Assert.False(plate.Activated);
            Assert.False(gate.IsOpen);
            Assert.False(game.PuzzleSolved);
            Rope drag = game.Ropes.Ropes.First(r => r.Name == "DRAG ROPE");
            Assert.Null(drag.StartAnchor);
            Assert.NotNull(drag.EndAnchor);
            Assert.Same(crate, drag.EndAnchor.Body);
            PhysicsParticle freeEnd = drag.Particles[0];
            Assert.False(freeEnd.Pinned);

            // Stand next to the loose rope end and grab it.
            TeleportPlayer(game, freeEnd.Position.X, Math.Min(freeEnd.Position.Y + 6f, 269f));
            game.UpdateInteractionPrompt();
            Assert.True(game.HasGripCandidate,
                "Grip candidate missing; freeEnd=" + freeEnd.Position.X + "," + freeEnd.Position.Y + " player=" +
                game.PlayerBody.Position.X + "," + game.PlayerBody.Position.Y + " ropeCount=" + game.Ropes.Ropes.Count);
            Assert.True(game.InteractionPrompt.Contains("GRAB"));
            Assert.True(game.TryInteract());
            Assert.True(game.Grab.IsGrabbing);
            Assert.Same(drag, game.Grab.CurrentRope);

            // Walk left dragging the crate across the floor onto the pressure plate.
            int guard = 0;
            while (crate.Position.X > 252f && guard < 1400 && !game.Player.IsDead)
            {
                game.SetMoveInput(game.PlayerBody.Position.X > 96f ? -1f : 0f, 0f);
                game.Update(RopeConfig.FixedDeltaTime);
                guard++;
            }

            game.SetMoveInput(0f, 0f);
            Assert.True(plate.Activated,
                "Crate should be dragged onto plate; crateX=" + crate.Position.X + " playerX=" +
                game.PlayerBody.Position.X + " ropeEndX=" + freeEnd.Position.X + " guard=" + guard);
            Assert.True(crate.Position.X < 320f);
            Assert.True(game.PuzzleSolved);
            StepGame(game, 0.8f);
            Assert.True(gate.IsOpen, "plate=" + plate.Activated + " load=" + plate.CurrentLoad + " crate=" +
                crate.Position.X + "," + crate.Position.Y + " gateProgress=" + gate.Progress + " powered=" +
                gate.Powered + " player=" + game.PlayerBody.Position.X + "," + game.PlayerBody.Position.Y);
            Assert.False(gate.Collider.Enabled);
            Assert.True(gate.Progress > 0.8f);
            Assert.Contains("mechanism", game.DrainSoundCues());
            Assert.True(Vec.IsFinite(game.PlayerBody.Position));
        }

        /// <summary>
        /// Tests that level three pendulum should shatter barrier and puzzle solve
        /// </summary>
        [Fact]
        public void LevelThree_Pendulum_ShouldShatterBarrierAndPuzzleSolve()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(2);
            StepGame(game, 0.3f);
            LevelRuntime level = game.CurrentLevel;
            Assert.Single(level.Pendulums);
            Assert.Single(level.Breakables);
            BreakableBarrier barrier = level.Breakables[0];
            Pendulum pendulum = level.Pendulums[0];
            Assert.False(barrier.Broken);
            Assert.True(pendulum.CanSmashObstacles);
            game.DrainSoundCues();
            int guard = 0;
            while (!barrier.Broken && guard < 720)
            {
                game.Update(RopeConfig.FixedDeltaTime);
                guard++;
            }

            Assert.True(barrier.Broken, "Pendulum should shatter barrier; angle=" + pendulum.Angle + " guard=" + guard);
            Assert.False(barrier.Collider.Enabled);
            Assert.True(game.PuzzleSolved);
            Assert.True(game.BannerText.Contains("PUZZLE") || game.NoticeText.Contains("BARRIER"));
            List<string> cues = game.DrainSoundCues();
            Assert.Contains("break", cues);
            Assert.True(game.Effects.ParticleCount >= 0);
            for (int i = 0; i < game.World.Bodies.Count; i++)
            {
                Assert.True(Vec.IsFinite(game.World.Bodies[i].Position));
            }
        }

        /// <summary>
        /// Tests that level four bridge should support player crossing safely
        /// </summary>
        [Fact]
        public void LevelFour_Bridge_ShouldSupportPlayerCrossingSafely()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(3);
            StepGame(game, 1.6f);
            LevelRuntime level = game.CurrentLevel;
            Bridge bridge = level.Bridges[0];
            Assert.True(bridge.CenterDeflection > 4f);
            Assert.True(bridge.MaxDeflection > 8f);
            Assert.True(game.PuzzleSolved);

            TeleportPlayer(game, 236f, 249f);
            StepGame(game, 0.25f);
            game.SetMoveInput(1f, 0f);
            game.SetRunHeld(true);
            int guard = 0;
            while (game.PlayerBody.Position.X < 970f && guard < 1400 && !game.Player.IsDead)
            {
                game.Update(RopeConfig.FixedDeltaTime);
                guard++;
            }

            game.SetMoveInput(0f, 0f);
            game.SetRunHeld(false);
            Assert.False(game.Player.IsDead);
            Assert.Equal(0, game.Deaths);
            Assert.True(game.PlayerBody.Position.X > 950f,
                "Player should cross bridge; x=" + game.PlayerBody.Position.X + " y=" + game.PlayerBody.Position.Y +
                " guard=" + guard);
            Assert.True(game.PlayerBody.Position.Y < 310f);
            Assert.True(bridge.MaxDeflection > 8f);
            Assert.True(bridge.MaxDeflection < 200f);
            for (int i = 0; i < bridge.Planks.Count; i++)
            {
                Assert.True(Vec.IsFinite(bridge.Planks[i].Position));
            }
        }

        /// <summary>
        /// Tests that level five pulley should release counterweight lock and lift platform
        /// </summary>
        [Fact]
        public void LevelFive_Pulley_ShouldReleaseCounterweightLockAndLiftPlatform()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(4);
            StepGame(game, 0.5f);
            LevelRuntime level = game.CurrentLevel;
            PhysicsBody lift = level.GetTrackedBody("lift");
            PhysicsBody counter = level.GetTrackedBody("counterweight");
            Assert.NotNull(lift);
            Assert.NotNull(counter);
            Pulley pulley = level.Pulleys[0];
            Assert.True(pulley.IsActive);
            InteractiveRopeLink link = level.InteractiveLinks[0];
            Assert.True(link.RopeId > 0);
            Rope lockRope = game.Ropes.GetRope(link.RopeId);
            Assert.NotNull(lockRope);
            Assert.False(game.PuzzleSolved);
            float liftStartY = lift.Position.Y;
            float counterStartY = counter.Position.Y;

            TeleportPlayer(game, link.AnchorA.Position.X, 158f);
            StepGame(game, 0.2f);
            game.UpdateInteractionPrompt();
            Assert.Same(link.AnchorA, game.NearbyAnchor);
            Assert.Contains("RELEASE", game.InteractionPrompt);
            game.DrainSoundCues();
            Assert.True(game.TryInteract());
            Assert.Equal(0, link.RopeId);
            Assert.Null(game.Ropes.GetRope(lockRope.Id));
            Assert.False(link.AnchorA.IsActive);
            Assert.Contains("rope_snap", game.DrainSoundCues());
            Assert.True(game.NoticeText.Contains("RELEASED"));

            int guard = 0;
            while (!game.PuzzleSolved && guard < 720)
            {
                game.Update(RopeConfig.FixedDeltaTime);
                guard++;
            }

            Assert.True(game.PuzzleSolved, "Pulley puzzle should solve; liftY=" + lift.Position.Y + " guard=" + guard);
            Assert.True(lift.Position.Y < liftStartY - 30f, "Lift should rise; y=" + lift.Position.Y);
            Assert.True(counter.Position.Y > counterStartY + 8f, "Counterweight should fall; y=" + counter.Position.Y);
            Assert.True(lift.Position.Y < 220f);
            Assert.True(Math.Abs(pulley.PathError) < 4f, "Pulley path length should be conserved; err=" + pulley.PathError);
            Assert.True(Vec.IsFinite(lift.Position) && Vec.IsFinite(counter.Position));
        }

        /// <summary>
        /// Tests that level six counterweight should raise gate to solve puzzle
        /// </summary>
        [Fact]
        public void LevelSix_Counterweight_ShouldRaiseGateToSolvePuzzle()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(5);
            StepGame(game, 0.5f);
            LevelRuntime level = game.CurrentLevel;
            PhysicsBody gate = level.GetTrackedBody("gate");
            PhysicsBody counter = level.GetTrackedBody("counterweight");
            Assert.NotNull(gate);
            Assert.NotNull(counter);
            Pulley pulley = level.Pulleys[0];
            Assert.True(pulley.IsActive);
            InteractiveRopeLink link = level.InteractiveLinks[0];
            Assert.True(link.RopeId > 0);
            float gateStartY = gate.Position.Y;
            float counterStartY = counter.Position.Y;
            Assert.False(game.PuzzleSolved);

            TeleportPlayer(game, link.AnchorA.Position.X, 139f);
            StepGame(game, 0.2f);
            game.UpdateInteractionPrompt();
            Assert.Same(link.AnchorA, game.NearbyAnchor);
            Assert.True(game.TryInteract());
            Assert.Equal(0, link.RopeId);

            int guard = 0;
            while (!game.PuzzleSolved && guard < 900)
            {
                game.Update(RopeConfig.FixedDeltaTime);
                guard++;
            }

            Assert.True(game.PuzzleSolved, "Gate puzzle should solve; gateY=" + gate.Position.Y + " guard=" + guard);
            Assert.True(gate.Position.Y < gateStartY - 20f, "Gate should rise; y=" + gate.Position.Y);
            Assert.True(counter.Position.Y > counterStartY + 8f, "Counterweight should fall; y=" + counter.Position.Y);
            Assert.True(gate.Position.Y < 180f);
            Assert.True(Math.Abs(pulley.PathError) < 4f);
            Assert.InRange(gate.Angle, -0.05f, 0.05f);
            Assert.True(Vec.IsFinite(gate.Position) && Vec.IsFinite(counter.Position));
        }

        /// <summary>
        /// Tests that level seven broken rope should create and remove dynamic route rope
        /// </summary>
        [Fact]
        public void LevelSeven_BrokenRope_ShouldCreateAndRemoveDynamicRouteRope()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(6);
            StepGame(game, 0.5f);
            LevelRuntime level = game.CurrentLevel;
            InteractiveRopeLink link = level.InteractiveLinks[0];
            Assert.Equal(0, link.RopeId);
            Assert.False(game.PuzzleSolved);
            Assert.False(link.AnchorA.IsActive);
            int ropesBefore = game.Ropes.Ropes.Count;

            TeleportPlayer(game, link.AnchorA.Position.X, 249f);
            StepGame(game, 0.2f);
            game.UpdateInteractionPrompt();
            Assert.Same(link.AnchorA, game.NearbyAnchor);
            Assert.Contains("CREATE", game.InteractionPrompt);
            game.DrainSoundCues();
            Assert.True(game.TryInteract());
            Assert.True(link.RopeId > 0);
            Assert.Equal(ropesBefore + 1, game.Ropes.Ropes.Count);
            Rope created = game.Ropes.GetRope(link.RopeId);
            Assert.NotNull(created);
            Assert.Equal(RopeState.Active, created.State);
            Assert.Equal(500f, created.TotalLength, 1);
            Assert.Equal(26, created.SegmentCount);
            Assert.True(link.AnchorA.IsActive);
            Assert.True(link.AnchorB.IsActive);
            Assert.True(game.NoticeText.Contains("NEW ROPE"));
            Assert.Contains("rope_grab", game.DrainSoundCues());
            StepGame(game, 0.05f);
            Assert.True(game.PuzzleSolved);
            StepGame(game, 0.45f);
            Assert.True(Vec.IsFinite(created.Particles[created.Particles.Count / 2].Position));
            Assert.True(created.CurrentLength >= 490f && created.CurrentLength <= 520f);

            // Interacting at the same anchor removes the created rope again.
            TeleportPlayer(game, link.AnchorA.Position.X, 249f);
            StepGame(game, 0.15f);
            game.UpdateInteractionPrompt();
            Assert.Same(link.AnchorA, game.NearbyAnchor);
            Assert.True(game.TryInteract());
            Assert.Equal(0, link.RopeId);
            Assert.Null(game.Ropes.GetRope(created.Id));
            Assert.False(link.AnchorA.IsActive);
            Assert.False(link.AnchorB.IsActive);
            Assert.True(game.NoticeText.Contains("RELEASED"));
            Assert.Contains("rope_snap", game.DrainSoundCues());
        }

        /// <summary>
        /// Tests that level eight final swing should combine pendulum moving platform and ropes
        /// </summary>
        [Fact]
        public void LevelEight_FinalSwing_ShouldCombinePendulumMovingPlatformAndRopes()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(7);
            StepGame(game, 0.4f);
            LevelRuntime level = game.CurrentLevel;
            Assert.Single(level.Pendulums);
            BreakableBarrier barrier = level.Breakables[0];
            PhysicsBody moving = level.GetTrackedBody("movingPlatform");
            Assert.NotNull(moving);
            Assert.Equal(BodyState.Frozen, moving.State);
            Rope movingRope = game.Ropes.Ropes.First(r => r.Name == "MOVING ROPE");
            AnchorPoint movingAnchor = level.Anchors.First(a => a.Label == "MOVING ROPE ANCHOR");
            Assert.Same(moving, movingAnchor.Body);
            float startPlatformX = moving.Position.X;
            int guard = 0;
            float maxPlatformDelta = 0f;
            while ((!barrier.Broken || guard < 180) && guard < 900)
            {
                game.Update(RopeConfig.FixedDeltaTime);
                maxPlatformDelta = Math.Max(maxPlatformDelta, Math.Abs(moving.Position.X - startPlatformX));
                guard++;
            }

            Assert.True(barrier.Broken, "Final pendulum should break barrier; guard=" + guard);
            Assert.True(game.PuzzleSolved);
            Assert.True(maxPlatformDelta > 12f, "Kinematic platform should move; delta=" + maxPlatformDelta);
            Assert.True(Math.Abs(moving.Position.X - 900f) <= moving.KinematicAmplitude + 1f);
            Assert.True(Vec.Distance(movingRope.Particles[0].Position, movingAnchor.Position) < 8f,
                "Moving-anchor rope should follow platform anchor");
            Assert.True(Vec.Distance(movingRope.Particles[1].Position, movingAnchor.Position) < 45f);
            Assert.Contains(game.Ropes.Ropes, r => r.Name == "CANYON SWING");
            Assert.Contains(game.Ropes.Ropes, r => r.Name == "EXIT CLIMB ROPE");
            for (int i = 0; i < movingRope.Particles.Count; i++)
            {
                Assert.True(Vec.IsFinite(movingRope.Particles[i].Position));
            }
        }

        /// <summary>
        /// Tests that levels should reset cleanly restart and run stably
        /// </summary>
        [Fact]
        public void Levels_ShouldResetCleanlyRestartAndRunStably()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                game.StartLevel(i);
                Assert.Equal(RopeScreen.Playing, game.Screen);
                Assert.Equal(i, game.CurrentLevelIndex);
                Assert.Equal(i, game.CurrentLevel.Index);
                Assert.Equal(1, game.Attempts);
                Assert.True(Vec.IsFinite(game.PlayerBody.Position));
                StepGame(game, 0.35f);
                Assert.True(game.World.Time > 0f);
                Assert.InRange(game.Camera.Position.X, 0f, game.CurrentLevel.Width + 1f);
                for (int p = 0; p < game.World.Particles.Count; p++)
                {
                    Assert.True(Vec.IsFinite(game.World.Particles[p].Position));
                }

                for (int b = 0; b < game.World.Bodies.Count; b++)
                {
                    Assert.True(Vec.IsFinite(game.World.Bodies[b].Position));
                    Assert.True(float.IsFinite(game.World.Bodies[b].Angle));
                }

                game.RestartLevel();
                Assert.Equal(2, game.Attempts);
                Assert.Equal(i, game.CurrentLevelIndex);
                Assert.Equal(0f, game.LevelTime, 3);
            }

            // Pause/return to menu clears while next level reload starts from clean world.
            game.ReturnToMenu();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            Assert.Equal(0, game.World.Particles.Count);
            Assert.Equal(0, game.World.Bodies.Count);
            game.StartLevel(3);
            Assert.True(game.CurrentLevel.Bridges.Count == 1);
            Assert.True(game.World.Bodies.All(b => b.Kind == BodyKind.BridgePlank || b.Tag == "player" ||
                                                   b.Tag == "barrel"));
        }

        /// <summary>
        /// Tests that progress should track best times unlock and persist versioned save
        /// </summary>
        [Fact]
        public void Progress_ShouldTrackBestTimesUnlockAndPersistVersionedSave()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.ResetProgress();
            Assert.False(game.HasSave);
            Assert.Equal(0, game.Progress.CompletedCount);
            Assert.Equal(1, game.Progress.UnlockedCount);
            Assert.True(game.Progress.IsUnlocked(0));
            Assert.False(game.Progress.IsUnlocked(1));
            Assert.False(game.Progress.IsUnlocked(-1));
            Assert.False(game.Progress.IsUnlocked(8));
            Assert.Equal(0f, game.Progress.GetBestTime(-1));
            Assert.Equal(0, game.Progress.GetBestAttempts(9));
            Assert.False(game.Progress.CompleteLevel(-1, 1f, 1));
            Assert.False(game.Progress.CompleteLevel(8, 1f, 1));

            Assert.True(game.Progress.CompleteLevel(0, 12.5f, 3));
            Assert.True(game.Progress.IsCompleted(0));
            Assert.True(game.Progress.IsUnlocked(1));
            Assert.Equal(12.5f, game.Progress.GetBestTime(0), 2);
            Assert.Equal(3, game.Progress.GetBestAttempts(0));
            Assert.False(game.Progress.CompleteLevel(0, 15f, 1));
            Assert.Equal(12.5f, game.Progress.GetBestTime(0), 2);
            Assert.True(game.Progress.CompleteLevel(0, 10.25f, 2));
            Assert.Equal(10.25f, game.Progress.GetBestTime(0), 2);
            Assert.Equal(2, game.Progress.GetBestAttempts(0));
            Assert.False(game.Progress.CompleteLevel(0, 10.25f, 1));
            Assert.Equal(1, game.Progress.GetBestAttempts(0));
            Assert.True(game.Progress.CompleteLevel(1, float.NaN, 0));
            Assert.Equal(0f, game.Progress.GetBestTime(1), 3);
            Assert.Equal(1, game.Progress.GetBestAttempts(1));
            Assert.True(game.SaveProgress());
            Assert.True(game.HasSave);
            string text = File.ReadAllText(save.FilePath);
            Assert.StartsWith("ALIS_ROPEBOUND_PROGRESS_V1", text);
            Assert.Contains("completed=", text);
            Assert.Contains("best_times=", text);
            Assert.Contains("best_attempts=", text);

            RopeGame loaded = new RopeGame { SaveFilePath = save.FilePath };
            Assert.True(loaded.LoadProgress());
            Assert.Equal(2, loaded.Progress.CompletedCount);
            Assert.Equal(3, loaded.Progress.UnlockedCount);
            Assert.Equal(10.25f, loaded.Progress.GetBestTime(0), 2);
            Assert.Equal(1, loaded.Progress.GetBestAttempts(0));
            Assert.True(loaded.Progress.IsUnlocked(1));
            Assert.True(loaded.Progress.IsCompleted(1));
            Assert.True(loaded.Progress.IsUnlocked(2));

            // Loading another save replaces previous progress rather than merging.
            RopeProgress onlyFirst = new RopeProgress();
            onlyFirst.CompleteLevel(0, 33f, 4);
            RopeSaveManager writer = new RopeSaveManager(save.FilePath);
            Assert.True(writer.Save(onlyFirst));
            Assert.True(loaded.LoadProgress());
            Assert.Equal(1, loaded.Progress.CompletedCount);
            Assert.NotEqual(10.25f, loaded.Progress.GetBestTime(0));
            Assert.Equal(33f, loaded.Progress.GetBestTime(0), 2);
            Assert.False(loaded.Progress.IsUnlocked(2));

            // Corrupt / missing saves fail safely.
            File.WriteAllText(save.FilePath, "not a save");
            RopeGame fresh = new RopeGame { SaveFilePath = save.FilePath };
            Assert.False(fresh.LoadProgress());
            Assert.Equal(0, fresh.Progress.CompletedCount);
            Assert.Null(RopeSaveManager.Deserialize(""));
            Assert.Null(RopeSaveManager.Deserialize("WRONG_HEADER\ncompleted=1"));
            Assert.Null(RopeSaveManager.Deserialize("ALIS_ROPEBOUND_PROGRESS_V1\nother=1\n"));
            RopeProgress parsed = RopeSaveManager.Deserialize(
                "ALIS_ROPEBOUND_PROGRESS_V1\ncompleted=1,0,0,0,0,0,0,0\nbest_times=5.5,x,0,0,0,0,0,0\nbest_attempts=2,0,0,0,0,0,0,0\n");
            Assert.NotNull(parsed);
            Assert.True(parsed.IsCompleted(0));
            Assert.Equal(5.5f, parsed.GetBestTime(0), 2);
            Assert.Equal(2, parsed.GetBestAttempts(0));

            fresh.ResetProgress();
            Assert.False(fresh.HasSave);
            Assert.Equal(0, fresh.Progress.CompletedCount);
        }

        /// <summary>
        /// Tests that level select should gate locked cards and start unlocked levels
        /// </summary>
        [Fact]
        public void LevelSelect_ShouldGateLockedCardsAndStartUnlockedLevels()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.OpenLevelSelect();
            Assert.Equal(RopeScreen.LevelSelect, game.Screen);
            Assert.Equal(0, game.LevelSelectIndex);
            game.SelectLevelCard(3);
            Assert.Equal(3, game.LevelSelectIndex);
            game.DrainSoundCues();
            Assert.False(game.ConfirmLevelSelect());
            Assert.Equal(RopeScreen.LevelSelect, game.Screen);
            Assert.True(game.NoticeText.Contains("LOCKED"));
            Assert.Contains("ui_deny", game.DrainSoundCues());
            game.MoveLevelSelect(1);
            Assert.Equal(4, game.LevelSelectIndex);
            game.MoveLevelSelect(-4);
            Assert.Equal(0, game.LevelSelectIndex);
            game.MoveLevelSelect(-1);
            Assert.Equal(7, game.LevelSelectIndex);
            game.SelectLevelCard(0);
            Assert.True(game.ConfirmLevelSelect());
            Assert.Equal(RopeScreen.Playing, game.Screen);
            Assert.Equal(0, game.CurrentLevelIndex);
            game.CompleteLevel();
            Assert.Equal(RopeScreen.Victory, game.Screen);
            Assert.Equal(1, game.Progress.CompletedCount);

            // Victory screen level-select option and escape back navigation.
            game.VictoryMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(RopeScreen.LevelSelect, game.Screen);
            Assert.Equal(1, game.LevelSelectIndex);
            game.CloseLevelSelect();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            game.OpenLevelSelect();
            game.MenuBack();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);

            // A fresh session loads save and continues from the next playable level.
            RopeGame loaded = new RopeGame { SaveFilePath = save.FilePath };
            Assert.True(loaded.LoadProgress());
            Assert.Equal(1, loaded.GetNextPlayableLevel());
            loaded.OpenLevelSelect();
            Assert.Equal(1, loaded.LevelSelectIndex);
            Assert.True(loaded.ConfirmLevelSelect());
            Assert.Equal(RopeScreen.Playing, loaded.Screen);
            Assert.Equal(1, loaded.CurrentLevelIndex);

            // Final level victory NEXT LEVEL falls back to level select.
            RopeGame final = new RopeGame { SaveFilePath = save.FilePath + ".final" };
            final.StartLevel(7);
            final.CompleteLevel();
            Assert.Equal(RopeScreen.Victory, final.Screen);
            Assert.False(final.HasNextLevel);
            final.VictoryMenu.Select(0);
            final.MenuActivate();
            Assert.Equal(RopeScreen.LevelSelect, final.Screen);
        }

        /// <summary>
        /// Tests that performance should step all levels within 60 fps budget
        /// </summary>
        [Fact]
        public void Performance_ShouldStepAllLevelsWithin60FpsBudget()
        {
            double totalMs = 0;
            int totalSteps = 0;
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                PhysicsWorld world = new PhysicsWorld();
                RopeManager ropes = new RopeManager(world, world.Constraints);
                LevelLoader.Load(LevelCatalog.Get(i), world, ropes);
                Stopwatch sw = Stopwatch.StartNew();
                for (int s = 0; s < 180; s++)
                {
                    world.Step(RopeConfig.FixedDeltaTime);
                }

                sw.Stop();
                totalMs += sw.Elapsed.TotalMilliseconds;
                totalSteps += 180;
                Assert.True(world.LastStepMilliseconds < 16.6,
                    "Level " + i + " step exceeded 60 FPS budget: " + world.LastStepMilliseconds);
                for (int p = 0; p < world.Particles.Count; p++)
                {
                    Assert.True(Vec.IsFinite(world.Particles[p].Position));
                }
            }

            double avgMs = totalMs / Math.Max(1, totalSteps);
            Assert.True(avgMs < 8.0, "Average fixed step too slow for 60 FPS reference: " + avgMs + " ms");
        }
    }
}
