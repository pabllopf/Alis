// --------------------------------------------------------------------------
//  File:GameplayTests.cs
//  Alis: ROPEBOUND - Physics Adventure - player controller, grab, game flow tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>Integrated gameplay tests for player states, interactions, death/respawn and menus.</summary>
    public class GameplayTests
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
                FilePath = System.IO.Path.Combine(Directory, "progress.txt");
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
                    // Best effort temp cleanup.
                }
            }
        }

        /// <summary>
        /// Steps the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void Step(PhysicsWorld world, float seconds, float dt = RopeConfig.FixedDeltaTime)
        {
            int steps = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++)
            {
                world.Step(dt);
            }
        }

        /// <summary>
        /// Steps the player using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="player">The player</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="run">The run</param>
        /// <param name="dt">The dt</param>
        /// <param name="perStep">The per step</param>
        private static void StepPlayer(PhysicsWorld world, PlayerController player, float seconds, float moveX = 0f,
            float moveY = 0f, bool run = false, float dt = RopeConfig.FixedDeltaTime,
            Action<PlayerController> perStep = null)
        {
            int steps = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++)
            {
                perStep?.Invoke(player);
                player.BeforePhysics(world, moveX, moveY, run, dt);
                world.Step(dt);
                player.AfterPhysics(world, dt);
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
        /// Tests that player controller should cover locomotion jump land push and states
        /// </summary>
        [Fact]
        public void PlayerController_ShouldCoverLocomotionJumpLandPushAndStates()
        {
            PhysicsWorld world = new PhysicsWorld { SolverIterations = 8 };
            world.AddStaticCollider(Aabb.FromTopLeft(-300f, 200f, 600f, 40f));
            PhysicsBody body = world.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(0f, 160f), 12f, 22f,
                1.6f);
            body.Friction = 0.02f;
            body.Restitution = 0f;
            body.LinearDamping = 0.05f;
            body.Tag = "player";
            RopeManager ropes = new RopeManager(world, world.Constraints);
            GrabSystem grab = new GrabSystem(world, ropes, body);
            PlayerController player = new PlayerController(body, grab);
            Assert.Equal(PlayerState.Idle, player.State);
            Assert.Equal(3, player.MaxHealth);
            Assert.Equal(1, player.Facing);

            // Fall and landing detection.
            StepPlayer(world, player, 0.6f);
            Assert.True(body.IsGrounded);
            Assert.True(body.Position.Y <= 190f && body.Position.Y >= 188.5f);
            Assert.Contains(RopeEvent.Land, player.DrainEvents());
            Assert.Equal(PlayerState.Idle, player.State);

            // Walk right then run right.
            float startX = body.Position.X;
            StepPlayer(world, player, 0.5f, 1f);
            Assert.True(body.Position.X > startX + 20f);
            Assert.Equal(1, player.Facing);
            Assert.Equal(PlayerState.Walk, player.State);
            Assert.True(Math.Abs(body.GetVelocity(RopeConfig.FixedDeltaTime).X) > 20f);
            StepPlayer(world, player, 0.7f, 1f, 0f, true);
            Assert.Equal(PlayerState.Run, player.State);
            Assert.True(Math.Abs(body.GetVelocity(RopeConfig.FixedDeltaTime).X) > RopeConfig.WalkSpeed);
            Assert.Contains(RopeEvent.Step, player.DrainEvents());

            // Walk left flips facing and moves left.
            float beforeLeft = body.Position.X;
            StepPlayer(world, player, 0.35f, -1f);
            Assert.Equal(-1, player.Facing);
            Assert.True(body.Position.X < beforeLeft - 5f);

            // Jump through Jump/Fall/Land states with buffered request.
            player.RequestJump();
            Assert.True(player.JumpBufferTimer > 0f);
            player.BeforePhysics(world, 0f, 0f, false, RopeConfig.FixedDeltaTime);
            world.Step(RopeConfig.FixedDeltaTime);
            player.AfterPhysics(world, RopeConfig.FixedDeltaTime);
            Assert.Equal(PlayerState.Jump, player.State);
            Assert.True(body.GetVelocity(RopeConfig.FixedDeltaTime).Y < -200f);
            Assert.Contains(RopeEvent.Jump, player.DrainEvents());
            StepPlayer(world, player, 0.45f);
            Assert.Equal(PlayerState.Fall, player.State);
            StepPlayer(world, player, 0.8f);
            Assert.True(body.IsGrounded);
            Assert.Contains(RopeEvent.Land, player.DrainEvents());
            Assert.True(player.State == PlayerState.Idle || player.State == PlayerState.Land);

            // Push notification shows Push animation briefly while grounded.
            StepPlayer(world, player, 0.4f);
            player.NotifyPush();
            Assert.Contains(RopeEvent.Push, player.DrainEvents());
            StepPlayer(world, player, 0.06f);
            Assert.Equal(PlayerState.Push, player.State);
            StepPlayer(world, player, 0.4f);
            Assert.Equal(PlayerState.Idle, player.State);

            // Hurt with invulnerability, knockback, death and respawn.
            bool firstHit = player.TakeHit(world, 1, new Vector2F(body.Position.X - 10f, body.Position.Y));
            Assert.True(firstHit);
            Assert.Equal(2, player.Health);
            Assert.True(player.InvulnerableTimer > 0f);
            Assert.True(player.HurtTimer > 0f);
            Assert.Contains(RopeEvent.Hurt, player.DrainEvents());
            Assert.False(player.TakeHit(world, 1, body.Position));
            Assert.Equal(2, player.Health);
            StepPlayer(world, player, 0.04f);
            Assert.Equal(PlayerState.Hurt, player.State);
            StepPlayer(world, player, 0.4f);
            Assert.Equal(PlayerState.Idle, player.State);
            StepPlayer(world, player, 0.75f);
            Assert.Equal(0f, player.InvulnerableTimer);
            Assert.True(player.TakeHit(world, 1, body.Position + new Vector2F(10f, 0f)));
            Assert.Equal(1, player.Health);
            StepPlayer(world, player, 1.05f);
            Assert.True(player.TakeHit(world, 1, body.Position + new Vector2F(10f, 0f)));
            Assert.Equal(0, player.Health);
            Assert.True(player.IsDead);
            List<RopeEvent> deathEvents = player.DrainEvents();
            Assert.Contains(RopeEvent.Death, deathEvents);
            StepPlayer(world, player, 0.05f);
            Assert.Equal(PlayerState.Dead, player.State);
            Assert.False(player.Kill(world));
            player.RespawnAt(world, new Vector2F(40f, 180f));
            Assert.False(player.IsDead);
            Assert.Equal(3, player.Health);
            Assert.Equal(PlayerState.Idle, player.State);
            Assert.Equal(40f, body.Position.X, 2);
            Assert.Equal(180f, body.Position.Y, 2);
            Assert.True(player.InvulnerableTimer > 0.9f);
        }

        /// <summary>
        /// Tests that player controller should grab swing climb release and jump off rope
        /// </summary>
        [Fact]
        public void PlayerController_ShouldGrabSwingClimbReleaseAndJumpOffRope()
        {
            PhysicsWorld world = new PhysicsWorld { SolverIterations = 10 };
            world.AddStaticCollider(Aabb.FromTopLeft(-100f, 300f, 500f, 40f));
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint anchor = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            ropes.CreateHangingRope(anchor, 270f, 27);
            PhysicsBody body = world.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(100f, 183f), 12f, 22f,
                1.6f);
            body.Friction = 0.02f;
            GrabSystem grab = new GrabSystem(world, ropes, body);
            PlayerController player = new PlayerController(body, grab);
            Assert.True(grab.TryGrabNearest(new Vector2F(0f, -6f), 40f));
            StepPlayer(world, player, 0.4f);
            Assert.True(grab.IsGrabbing);
            Assert.True(player.State == PlayerState.Grab || player.State == PlayerState.Swing);

            // Airborne hijacked state with grab active is either Grab/Swing.
            body.Position = new Vector2F(100f, 120f);
            body.Stop();
            StepPlayer(world, player, 0.1f);
            Assert.True(player.State == PlayerState.Grab || player.State == PlayerState.Swing);

            // Swing pump with A/D and climb up with W.
            float beforeX = body.Position.X;
            StepPlayer(world, player, 0.5f, 1f);
            Assert.True(body.Position.X > beforeX + 6f, "Swing input should displace player");
            Assert.Equal(PlayerState.Swing, player.State);
            float beforeRemaining = grab.GetRemainingRopePixels(true);
            StepPlayer(world, player, 0.4f, 0f, -1f);
            Assert.True(grab.GetRemainingRopePixels(true) < beforeRemaining);
            Assert.Equal(PlayerState.Climb, player.State);
            player.DrainEvents();

            // Release returns control and preserves release state while airborne.
            grab.Release();
            player.BeginReleaseState();
            StepPlayer(world, player, 0.04f);
            Assert.Equal(PlayerState.Release, player.State);
            Assert.False(grab.IsGrabbing);

            // Regrab and jump off with Space.
            body.Position = new Vector2F(100f, 110f);
            body.Stop();
            Assert.True(grab.TryGrabNearest(new Vector2F(0f, -6f), 50f));
            StepPlayer(world, player, 0.1f);
            Assert.True(grab.IsGrabbing);
            player.DrainEvents();
            player.RequestJump();
            StepPlayer(world, player, 0.02f);
            Assert.False(grab.IsGrabbing);
            Assert.True(body.GetVelocity(RopeConfig.FixedDeltaTime).Y < -100f);
            Assert.Contains(RopeEvent.RopeRelease, player.DrainEvents());
            Assert.Equal(PlayerState.Release, player.State);

            // Fresh grounded setup: gripping a nearly vertical rope while walking becomes Pull.
            PhysicsWorld pullWorld = new PhysicsWorld { SolverIterations = 10 };
            pullWorld.AddStaticCollider(Aabb.FromTopLeft(-100f, 300f, 500f, 40f));
            RopeManager pullRopes = new RopeManager(pullWorld, pullWorld.Constraints);
            AnchorPoint pullAnchor = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            pullRopes.CreateHangingRope(pullAnchor, 263f, 26);
            PhysicsBody pullBody = pullWorld.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(100f, 289f),
                12f, 22f, 1.6f);
            pullBody.Friction = 0.02f;
            GrabSystem pullGrab = new GrabSystem(pullWorld, pullRopes, pullBody);
            PlayerController pullPlayer = new PlayerController(pullBody, pullGrab);
            Assert.True(pullGrab.TryGrabNearest(new Vector2F(0f, -6f), 50f));
            StepPlayer(pullWorld, pullPlayer, 0.25f, -1f);
            Assert.True(pullBody.IsGrounded);
            Assert.True(pullGrab.IsGrabbing);
            Assert.Equal(PlayerState.Pull, pullPlayer.State);
        }

        /// <summary>
        /// Tests that game should begin at main menu and navigate menus options and exit
        /// </summary>
        [Fact]
        public void Game_ShouldBeginAtMainMenuAndNavigateMenusOptionsAndExit()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            Assert.False(game.IsLabMode);
            Assert.True(game.IsSimulationPaused);
            Assert.Equal(5, game.MainMenu.Count);
            Assert.Equal("PLAY", game.MainMenu.SelectedItem);
            Assert.Empty(game.DrainSoundCues());

            // Menu navigation and sounds.
            game.NavigateMenu(1);
            Assert.Equal("LEVEL SELECT", game.MainMenu.SelectedItem);
            Assert.NotEmpty(game.DrainSoundCues());
            game.NavigateMenu(-1);
            Assert.Equal("PLAY", game.MainMenu.SelectedItem);

            // Options opened from menu, adjusted and closed.
            game.MainMenu.Select(3);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Options, game.Screen);
            Assert.Equal(5, game.OptionsRowCount);
            float master = game.Settings.MasterVolume;
            game.AdjustOption(0, 0.1f);
            Assert.True(game.Settings.MasterVolume > master);
            game.SelectOptionsRow(3);
            bool shake = game.Settings.ScreenShake;
            game.AdjustOption(3, 1f);
            Assert.NotEqual(shake, game.Settings.ScreenShake);
            game.MoveOptionsRow(-1);
            Assert.Equal(2, game.OptionsRowIndex);
            game.SelectOptionsRow(4);
            game.MenuActivate();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            game.OpenOptions(RopeScreen.MainMenu);
            game.MenuBack();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);

            // Physics Lab menu item.
            game.MainMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
            Assert.True(game.IsLabMode);
            game.ReturnToMenu();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            Assert.False(game.IsLabMode);

            // Exit item.
            game.MainMenu.Select(4);
            game.MenuActivate();
            Assert.True(game.ExitRequested);

            RopeGame second = new RopeGame();
            second.NavigateMenu(-1);
            Assert.Equal("EXIT", second.MainMenu.SelectedItem);
            second.MenuBack();
            Assert.True(second.ExitRequested);
        }

        /// <summary>
        /// Tests that game level one should move jump push grab swing climb release and respawn
        /// </summary>
        [Fact]
        public void Game_LevelOne_ShouldMoveJumpPushGrabSwingClimbReleaseAndRespawn()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(0);
            Assert.Equal(RopeScreen.Playing, game.Screen);
            Assert.Equal(0, game.CurrentLevelIndex);
            Assert.Equal("THE FIRST ROPE", game.CurrentLevel.Name);
            Assert.True(game.BannerText.Contains("THE FIRST ROPE"));
            Assert.True(game.NoticeText.Contains("rope") || game.NoticeText.Contains("ROPE"));
            Assert.Equal(1, game.Attempts);
            game.DrainSoundCues();
            StepGame(game, 0.5f);
            Assert.True(game.PlayerBody.IsGrounded);
            Assert.True(game.World.Time > 0.4f);
            Assert.True(Vec.IsFinite(game.PlayerBody.Position));

            // Walk and run movement.
            float startX = game.PlayerBody.Position.X;
            game.SetMoveInput(1f, 0f);
            StepGame(game, 0.5f);
            Assert.True(game.PlayerBody.Position.X > startX + 20f);
            Assert.True(game.Player.State == PlayerState.Walk || game.Player.State == PlayerState.Run);
            game.SetRunHeld(true);
            StepGame(game, 0.5f);
            Assert.Equal(PlayerState.Run, game.Player.State);
            game.SetRunHeld(false);
            game.SetMoveInput(0f, 0f);
            StepGame(game, 0.2f);

            // Jump.
            game.RequestJump();
            StepGame(game, 0.08f);
            Assert.True(game.PlayerBody.GetVelocity(RopeConfig.FixedDeltaTime).Y < -60f ||
                        game.Player.State == PlayerState.Jump);
            Assert.Contains("jump", game.DrainSoundCues());
            StepGame(game, 0.9f);

            // Push crate.
            PhysicsBody crate = game.World.Bodies.First(b => b.Tag == "crate");
            TeleportPlayer(game, crate.Position.X - 23f, crate.Position.Y);
            StepGame(game, 0.15f);
            game.UpdateInteractionPrompt();
            Assert.True(game.HasPushCandidate);
            Assert.NotNull(game.PushCandidate);
            float crateX = crate.Position.X;
            game.DrainSoundCues();
            Assert.True(game.TryInteract());
            Assert.Equal(1, game.Pushes);
            StepGame(game, 1f / 60f);
            Assert.Equal(PlayerState.Push, game.Player.State);
            StepGame(game, 0.36f);
            Assert.True(crate.Position.X > crateX + 2f);
            Assert.Contains("push", game.DrainSoundCues());

            // Grab hanging rope.
            Rope rope = game.Ropes.Ropes.First(r => r.Name == "FIRST ROPE");
            StepGame(game, 0.3f);
            Vector2F gripMid = rope.GetSegment(8).Midpoint;
            TeleportPlayer(game, gripMid.X, gripMid.Y + 6f);
            StepGame(game, 0.15f);
            game.UpdateInteractionPrompt();
            Assert.True(game.HasGripCandidate);
            Assert.True(game.InteractionPrompt.Contains("GRAB"));
            game.DrainSoundCues();
            Assert.True(game.TryInteract());
            Assert.True(game.Grab.IsGrabbing);
            Assert.Equal(1, game.RopeGrabs);
            Assert.Contains("rope_grab", game.DrainSoundCues());
            Assert.True(game.InteractionPrompt.Contains("RELEASE"));

            // Swing and climb.
            float swingX = game.PlayerBody.Position.X;
            game.SetMoveInput(1f, 0f);
            StepGame(game, 0.5f);
            Assert.True(game.PlayerBody.Position.X > swingX + 5f ||
                        Vec.Length(game.PlayerBody.GetVelocity(RopeConfig.FixedDeltaTime)) > 20f);
            Assert.Equal(PlayerState.Swing, game.Player.State);
            int beforeSegment = game.Grab.GripSegment;
            float beforeT = game.Grab.GripT;
            game.SetMoveInput(0f, -1f);
            StepGame(game, 0.35f);
            Assert.Equal(PlayerState.Climb, game.Player.State);
            Assert.True(game.Grab.GripSegment < beforeSegment ||
                        (game.Grab.GripSegment == beforeSegment && game.Grab.GripT < beforeT));
            Assert.Contains("climb", game.DrainSoundCues());

            // Release with E.
            game.SetMoveInput(0f, 0f);
            Vector2F releaseVelocity = game.PlayerBody.GetVelocity(RopeConfig.FixedDeltaTime);
            Assert.True(game.TryInteract());
            Assert.False(game.Grab.IsGrabbing);
            Vector2F afterRelease = game.PlayerBody.GetVelocity(RopeConfig.FixedDeltaTime);
            Assert.Equal(releaseVelocity.X, afterRelease.X, 2);
            Assert.Equal(releaseVelocity.Y, afterRelease.Y, 2);
            StepGame(game, RopeConfig.FixedDeltaTime);
            Assert.Equal(PlayerState.Release, game.Player.State);
            Assert.Contains("rope_release", game.DrainSoundCues());

            // Regrab and jump off with Space.
            Vector2F point = rope.GetSegment(8).Midpoint;
            TeleportPlayer(game, point.X, point.Y + 6f);
            StepGame(game, 0.12f);
            Assert.True(game.TryInteract());
            Assert.True(game.Grab.IsGrabbing);
            game.RequestJump();
            StepGame(game, 0.05f);
            Assert.False(game.Grab.IsGrabbing);
            Assert.True(game.PlayerBody.GetVelocity(RopeConfig.FixedDeltaTime).Y < 0f);
            Assert.Contains("jump", game.DrainSoundCues());

            // Activate second checkpoint and verify checkpoint notice/sound.
            TeleportPlayer(game, 650f, 258f);
            StepGame(game, 0.1f);
            Assert.True(game.CurrentLevel.Checkpoints.Count >= 2);
            Assert.True(game.CurrentLevel.Checkpoints[1].Activated);
            Assert.Equal(650f, game.CurrentLevel.RespawnPosition.X, 1);
            Assert.Contains("checkpoint", game.DrainSoundCues());
            Assert.True(game.NoticeText.Contains("CHECKPOINT"));

            // Lethal fall -> death, attempts increment, respawn at checkpoint.
            int attemptsBefore = game.Attempts;
            TeleportPlayer(game, 520f, game.CurrentLevel.DeathY + 30f);
            StepGame(game, 0.05f);
            Assert.True(game.Player.IsDead);
            Assert.True(game.Deaths >= 1);
            Assert.False(game.PlayerBody.Collidable);
            Assert.Contains("death", game.DrainSoundCues());
            StepGame(game, RopeConfig.RespawnDelay + 0.15f);
            Assert.False(game.Player.IsDead);
            Assert.Equal(3, game.Player.Health);
            Assert.Equal(attemptsBefore + 1, game.Attempts);
            Assert.InRange(game.PlayerBody.Position.X, 649f, 651f);
            Assert.InRange(game.PlayerBody.Position.Y, 258f, 262f);
            Assert.True(game.PlayerBody.Collidable);
            Assert.Contains("checkpoint", game.DrainSoundCues());
        }

        /// <summary>
        /// Tests that game should pause resume restart and reach goal
        /// </summary>
        [Fact]
        public void Game_ShouldPauseResumeRestartAndReachGoal()
        {
            using TestSave save = new TestSave();
            RopeGame game = new RopeGame { SaveFilePath = save.FilePath };
            game.StartLevel(0);
            StepGame(game, 0.2f);
            float timeBefore = game.LevelTime;
            game.Pause();
            Assert.Equal(RopeScreen.Paused, game.Screen);
            Assert.True(game.IsSimulationPaused);
            StepGame(game, 0.5f);
            Assert.Equal(timeBefore, game.LevelTime, 3);
            Assert.Equal(RopeScreen.Paused, game.Screen);

            // Pause menu options round-trip.
            game.PauseMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Options, game.Screen);
            game.MenuBack();
            Assert.Equal(RopeScreen.Paused, game.Screen);
            game.MenuBack();
            Assert.Equal(RopeScreen.Playing, game.Screen);

            // Restart increments attempt count and clears rope grabs/pushes.
            game.RestartLevel();
            Assert.Equal(2, game.Attempts);
            Assert.Equal(0, game.RopeGrabs);
            Assert.Equal(0, game.Pushes);
            Assert.Equal(0, game.Deaths);
            Assert.Equal(0f, game.LevelTime, 3);

            // Pause -> Restart menu item and Main Menu item.
            game.Pause();
            game.PauseMenu.Select(1);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Playing, game.Screen);
            Assert.Equal(3, game.Attempts);

            // Reaching the goal completes level, opens victory and saves.
            Aabb goal = game.CurrentLevel.Goal.Bounds;
            TeleportPlayer(game, (goal.MinX + goal.MaxX) * 0.5f, (goal.MinY + goal.MaxY) * 0.5f);
            StepGame(game, 0.05f);
            Assert.Equal(RopeScreen.Victory, game.Screen);
            Assert.True(game.CurrentLevel.Completed);
            Assert.True(game.VictoryNewBest);
            Assert.True(game.Progress.IsCompleted(0));
            Assert.True(game.Progress.IsUnlocked(1));
            Assert.True(File.Exists(save.FilePath));
            Assert.Contains("victory", game.DrainSoundCues());
            Assert.True(game.IsSimulationPaused);

            // Victory menu replay starts fresh attempt one.
            game.VictoryMenu.Select(1);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Playing, game.Screen);
            Assert.Equal(0, game.CurrentLevelIndex);
            Assert.Equal(1, game.Attempts);

            // Complete again and choose NEXT LEVEL.
            goal = game.CurrentLevel.Goal.Bounds;
            TeleportPlayer(game, (goal.MinX + goal.MaxX) * 0.5f, (goal.MinY + goal.MaxY) * 0.5f);
            StepGame(game, 0.05f);
            Assert.Equal(RopeScreen.Victory, game.Screen);
            game.VictoryMenu.Select(0);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Playing, game.Screen);
            Assert.Equal(1, game.CurrentLevelIndex);
            Assert.True(game.Progress.IsCompleted(0));

            // Pause -> MAIN MENU clears session.
            game.Pause();
            game.PauseMenu.Select(3);
            game.MenuActivate();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            Assert.Null(game.CurrentLevel);
            Assert.Null(game.Player);
            Assert.Equal(0, game.World.Bodies.Count);
            Assert.Equal(0, game.World.Particles.Count);
        }
    }
}
