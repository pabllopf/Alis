// --------------------------------------------------------------------------
//  File:LabTests.cs
//  Alis: ROPEBOUND - Physics Adventure - PHYSICS LAB sandbox tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>Physics Lab tool creation, live parameters, pause/step, deletion and stability tests.</summary>
    public class LabTests
    {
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
        /// Tests that lab should start pause step reset and pause to menu
        /// </summary>
        [Fact]
        public void Lab_ShouldStartPauseStepResetAndPauseToMenu()
        {
            RopeGame game = new RopeGame();
            game.StartLab();
            Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
            Assert.True(game.IsLabMode);
            Assert.Equal("RESUME", game.PauseMenu.SelectedItem);
            Assert.False(game.Lab.Paused);
            Assert.Equal(3, game.World.Colliders.Count);
            Assert.Equal(RopeConfig.DefaultGravity, game.World.Gravity.Y, 2);
            Assert.Equal(RopeConfig.DefaultSolverIterations, game.World.SolverIterations);
            Assert.Equal(320f, game.Camera.Position.X, 1);
            Assert.Equal(180f, game.Camera.Position.Y, 1);
            Assert.Equal(RopeConfig.LabWidth, game.Camera.Bounds.MaxX, 1);
            Assert.Equal(RopeConfig.LabHeight, game.Camera.Bounds.MaxY, 1);
            Assert.Equal("PHYSICS LAB", game.BannerText);
            Assert.True(game.NoticeText.Contains("1-7"));
            Assert.Contains("ui_click", game.DrainSoundCues());
            Assert.Equal(LabTool.Rope, game.Lab.SelectedTool);
            Assert.Equal(8, game.Lab.ParameterCount);

            // Unpaused simulation advances continuously.
            StepGame(game, 0.5f);
            Assert.True(game.World.Time > 0.45f);
            float pausedTime = game.World.Time;

            // Pause freezes the simulation; single-step advances exactly one fixed step.
            game.ToggleLabPause();
            Assert.True(game.Lab.Paused);
            Assert.True(game.NoticeText.Contains("PAUSED"));
            StepGame(game, 0.5f);
            Assert.Equal(pausedTime, game.World.Time, 4);
            Assert.True(game.LabSingleStep());
            Assert.Equal(pausedTime + RopeConfig.FixedDeltaTime, game.World.Time, 3);
            Assert.Equal(1f, game.InterpolationAlpha, 3);
            Assert.True(game.LabSingleStep());
            Assert.Equal(pausedTime + RopeConfig.FixedDeltaTime * 2f, game.World.Time, 3);
            game.ToggleLabPause();
            Assert.False(game.Lab.Paused);
            Assert.True(game.NoticeText.Contains("RUNNING"));

            // Create a box, pause and confirm reset clears it and restores a clean sandbox.
            game.SelectLabTool(LabTool.Box);
            Assert.True(game.LabClick(200f, 200f));
            Assert.Single(game.Lab.LabBodies);
            game.RestartLab();
            Assert.Empty(game.Lab.LabBodies);
            Assert.Empty(game.Ropes.Ropes);
            Assert.Equal(0f, game.World.Time, 4);
            Assert.Equal(3, game.World.Colliders.Count);
            Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
            Assert.False(game.Lab.Paused);
            Assert.Equal("PHYSICS LAB RESET", game.BannerText);

            // Pause overlay -> options -> back, and Escape/back returns to resume.
            game.Pause();
            Assert.Equal(RopeScreen.Paused, game.Screen);
            Assert.True(game.IsLabMode);
            Assert.Equal(RopeScreen.PhysicsLab, game.PausedFromScreen);
            Assert.True(game.IsSimulationPaused);
            game.PauseMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(RopeScreen.Options, game.Screen);
            game.MenuBack();
            Assert.Equal(RopeScreen.Paused, game.Screen);
            game.MenuBack();
            Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
            game.MenuBack();
            Assert.Equal(RopeScreen.Paused, game.Screen);
            game.PauseMenu.Select(1);
            game.MenuActivate();
            Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
            game.PauseMenu.Select(3);
            // Return to menu via paused menu requires pausing again.
            game.Pause();
            game.PauseMenu.Select(3);
            game.MenuActivate();
            Assert.Equal(RopeScreen.MainMenu, game.Screen);
            Assert.False(game.IsLabMode);
            Assert.Equal(0, game.World.Bodies.Count);
            Assert.False(game.LabClick(100f, 100f));
            Assert.False(game.LabSingleStep());
            game.SelectLabTool(LabTool.Box);
            Assert.Equal(LabTool.Rope, game.Lab.SelectedTool);
            game.AdjustLabParameter(0, 1f);
            Assert.Equal(RopeConfig.DefaultGravity, game.Lab.Gravity, 2);
        }

        /// <summary>
        /// Tests that lab should create ropes pendulums boxes weights anchors and pulleys
        /// </summary>
        [Fact]
        public void Lab_ShouldCreateRopesPendulumsBoxesWeightsAnchorsAndPulleys()
        {
            RopeGame game = new RopeGame();
            game.StartLab();
            PhysicsLab lab = game.Lab;

            // Rope tool: first click creates pending start, second click creates real rope.
            game.DrainSoundCues();
            Assert.False(game.LabClick(120f, 120f));
            Assert.True(lab.HasPendingRopeStart);
            Assert.Equal(120f, lab.PendingRopeStart.X, 1);
            Assert.Equal(120f, lab.PendingRopeStart.Y, 1);
            Assert.Contains("ui_click", game.DrainSoundCues());
            Assert.True(game.LabClick(220f, 120f));
            Assert.False(lab.HasPendingRopeStart);
            Assert.Single(game.Ropes.Ropes);
            Rope rope = game.Ropes.Ropes[0];
            Assert.Equal(RopeType.Fixed, rope.Type);
            Assert.Equal(130f, rope.TotalLength, 2);
            Assert.Equal(RopeConfig.LabDefaultRopeSegments, rope.SegmentCount);
            Assert.Equal(lab.Mass, rope.Mass, 2);
            Assert.Equal(1f, rope.Stiffness, 2);
            Assert.Equal(0f, rope.Elasticity, 2);
            Assert.Equal(lab.Damping, rope.Damping, 2);
            Assert.NotNull(rope.StartAnchor);
            Assert.NotNull(rope.EndAnchor);
            Assert.Equal(2, lab.Anchors.Count);

            // Elastic type selection from current parameters.
            lab.Stiffness = 0.6f;
            lab.Elasticity = 0.6f;
            Assert.False(game.LabClick(140f, 200f));
            Assert.True(game.LabClick(220f, 200f));
            Assert.Equal(2, game.Ropes.Ropes.Count);
            Assert.Equal(RopeType.Elastic, game.Ropes.Ropes[1].Type);
            Assert.Equal(0.6f, game.Ropes.Ropes[1].Stiffness, 2);
            Assert.Equal(0.6f, game.Ropes.Ropes[1].Elasticity, 2);

            // Pendulum tool.
            game.SelectLabTool(LabTool.Pendulum);
            Assert.Equal(LabTool.Pendulum, lab.SelectedTool);
            int ropesBefore = game.Ropes.Ropes.Count;
            Assert.True(game.LabClick(300f, 70f));
            Assert.Single(lab.Pendulums);
            Pendulum pendulum = lab.Pendulums[0];
            Assert.True(pendulum.IsAlive);
            Assert.Single(pendulum.Bobs);
            Assert.Single(pendulum.Ropes);
            Assert.Equal(ropesBefore + 1, game.Ropes.Ropes.Count);
            Assert.Equal(lab.Length, pendulum.Length, 2);
            Assert.Equal(Math.Max(0.4f, lab.Mass * 2f), pendulum.BobMass, 2);
            Assert.Equal(BodyKind.PendulumBob, pendulum.MainBob.Kind);
            Assert.Equal(BodyShape.Circle, pendulum.MainBob.Shape);

            // Box and weight tools clamp to floor and use mass/damping params.
            lab.Mass = 2.0f;
            lab.Damping = 0.4f;
            game.SelectLabTool(LabTool.Box);
            Assert.True(game.LabClick(160f, 250f));
            PhysicsBody box = lab.LabBodies.First(b => b.Kind == BodyKind.LabBox);
            Assert.Equal(2.0f, box.Mass, 2);
            Assert.Equal(0.4f, box.LinearDamping, 2);
            Assert.Equal(32f, box.HalfWidth * 2f, 2);
            Assert.Equal("lab", box.Tag);
            game.SelectLabTool(LabTool.Weight);
            Assert.True(game.LabClick(250f, 800f));
            PhysicsBody weight = lab.LabBodies.First(b => b.Kind == BodyKind.LabWeight);
            Assert.Equal(5.0f, weight.Mass, 2);
            Assert.True(weight.Position.Y <= RopeConfig.LabFloorY - 14f + 0.01f);
            Assert.Equal(26f, weight.HalfWidth * 2f, 2);
            Assert.Equal(0.4f, weight.LinearDamping, 2);

            // Anchor tool.
            game.SelectLabTool(LabTool.Anchor);
            int anchorsBefore = lab.Anchors.Count;
            Assert.True(game.LabClick(400f, 80f));
            Assert.Equal(anchorsBefore + 1, lab.Anchors.Count);
            AnchorPoint anchor = lab.Anchors.Last();
            Assert.Equal(AnchorKind.Static, anchor.Kind);
            Assert.Equal(400f, anchor.Position.X, 2);
            Assert.Equal(80f, anchor.Position.Y, 2);

            // Pulley tool creates constraint and two loads.
            game.SelectLabTool(LabTool.Pulley);
            int bodiesBefore = lab.World.Bodies.Count;
            Assert.True(game.LabClick(420f, 100f));
            Assert.Single(lab.Pulleys);
            Pulley pulley = lab.Pulleys[0];
            Assert.True(pulley.IsActive);
            Assert.Equal(3, pulley.Points.Count);
            Assert.Equal(bodiesBefore + 2, lab.World.Bodies.Count);
            PhysicsBody loadA = pulley.Points[0].Body;
            PhysicsBody loadB = pulley.Points[2].Body;
            Assert.NotNull(loadA);
            Assert.NotNull(loadB);
            float yA = loadA.Position.Y;
            float yB = loadB.Position.Y;
            float startLength = pulley.CurrentPathLength;
            StepGame(game, 1.4f);
            Assert.True(loadB.Position.Y > yB + 5f, "Heavier pulley weight should fall");
            Assert.True(loadA.Position.Y < yA - 5f, "Lighter pulley platform should rise");
            Assert.InRange(pulley.CurrentPathLength, startLength - 3f, startLength + 3f);
            Assert.True(Vec.IsFinite(loadA.Position) && Vec.IsFinite(loadB.Position));
            Assert.True(pendulum.Amplitude > 0.01f);

            // All bodies and ropes remain finite after simulation.
            for (int i = 0; i < lab.World.Bodies.Count; i++)
            {
                Assert.True(Vec.IsFinite(lab.World.Bodies[i].Position));
                Assert.True(float.IsFinite(lab.World.Bodies[i].Angle));
                Assert.True(lab.World.Bodies[i].Position.X > -50f && lab.World.Bodies[i].Position.X < 700f);
                Assert.True(lab.World.Bodies[i].Position.Y > -100f && lab.World.Bodies[i].Position.Y < 380f);
            }

            for (int i = 0; i < lab.World.Particles.Count; i++)
            {
                Assert.True(Vec.IsFinite(lab.World.Particles[i].Position));
            }

            Assert.True(float.IsFinite(pendulum.Angle));
        }

        /// <summary>
        /// Tests that lab should adjust all parameters clamp and apply live
        /// </summary>
        [Fact]
        public void Lab_ShouldAdjustAllParametersClampAndApplyLive()
        {
            RopeGame game = new RopeGame();
            game.StartLab();
            PhysicsLab lab = game.Lab;
            game.SelectLabTool(LabTool.Rope);
            game.LabClick(100f, 100f);
            game.LabClick(200f, 100f);
            Rope rope = game.Ropes.Ropes[0];
            Assert.Equal(8, lab.ParameterCount);
            string[] labels = { "GRAVITY", "MASS", "STIFFNESS", "ELASTICITY", "DAMPING", "LENGTH", "SEGMENTS", "ITERATIONS" };
            for (int row = 0; row < 8; row++)
            {
                Assert.Equal(labels[row], lab.GetParameterLabel(row));
                Assert.False(string.IsNullOrEmpty(lab.GetParameterValue(row)));
            }

            // Gravity row applies live to world and clamps to [0, 2200].
            game.DrainSoundCues();
            game.AdjustLabParameter(0, 1f);
            Assert.Equal(RopeConfig.DefaultGravity + 40f, lab.Gravity, 2);
            Assert.Equal(lab.Gravity, game.World.Gravity.Y, 2);
            Assert.Contains("ui_click", game.DrainSoundCues());
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(0, 1f);
            Assert.Equal(RopeConfig.MaxGravity, lab.Gravity, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(0, -1f);
            Assert.Equal(RopeConfig.MinGravity, lab.Gravity, 2);
            Assert.Equal(0f, game.World.Gravity.Y, 3);
            game.AdjustLabParameter(0, 1f);
            game.AdjustLabParameter(0, 1f);
            Assert.Equal(80f, lab.Gravity, 2);

            // Mass row clamps and affects new bodies.
            for (int i = 0; i < 400; i++) game.AdjustLabParameter(1, 1f);
            Assert.Equal(RopeConfig.MaxMass, lab.Mass, 2);
            for (int i = 0; i < 400; i++) game.AdjustLabParameter(1, -1f);
            Assert.Equal(RopeConfig.MinMass, lab.Mass, 2);

            // Stiffness/elasticity/damping apply to existing ropes.
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(2, 1f);
            Assert.Equal(1f, lab.Stiffness, 2);
            Assert.Equal(1f, rope.Stiffness, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(2, -1f);
            Assert.Equal(0f, lab.Stiffness, 2);
            Assert.Equal(0f, rope.Stiffness, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(3, 1f);
            Assert.Equal(0.95f, lab.Elasticity, 2);
            Assert.Equal(0.95f, rope.Elasticity, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(3, -1f);
            Assert.Equal(0f, lab.Elasticity, 2);
            Assert.Equal(0f, rope.Elasticity, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(4, 1f);
            Assert.Equal(1f, lab.Damping, 2);
            Assert.Equal(1f, rope.Damping, 2);
            Assert.Equal(1f, rope.Particles[0].Damping, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(4, -1f);
            Assert.Equal(0f, lab.Damping, 2);
            Assert.Equal(0f, rope.Damping, 2);
            Assert.Equal(0f, rope.Particles[0].Damping, 2);

            // Length, segments and solver iteration rows.
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(5, 1f);
            Assert.Equal(RopeConfig.MaxRopeLength, lab.Length, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(5, -1f);
            Assert.Equal(RopeConfig.MinRopeLength, lab.Length, 2);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(6, 1f);
            Assert.Equal(RopeConfig.MaxRopeSegments, lab.Segments);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(6, -1f);
            Assert.Equal(RopeConfig.MinRopeSegments, lab.Segments);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(7, 1f);
            Assert.Equal(RopeConfig.MaxSolverIterations, lab.Iterations);
            Assert.Equal(RopeConfig.MaxSolverIterations, game.World.SolverIterations);
            for (int i = 0; i < 100; i++) game.AdjustLabParameter(7, -1f);
            Assert.Equal(RopeConfig.MinSolverIterations, lab.Iterations);
            Assert.Equal(RopeConfig.MinSolverIterations, game.World.SolverIterations);

            // New rope uses adjusted length and segments, and invalid rows/inputs are ignored.
            lab.Length = 100f;
            lab.Segments = 4;
            Assert.False(game.LabClick(300f, 100f));
            Assert.True(game.LabClick(350f, 100f));
            Rope shortRope = game.Ropes.Ropes.Last();
            Assert.Equal(100f, shortRope.TotalLength, 2);
            Assert.Equal(4, shortRope.SegmentCount);
            game.AdjustLabParameter(-1, 1f);
            game.AdjustLabParameter(8, 1f);
            lab.AdjustParameter(77, 1f);
            Assert.Equal(100f, lab.Length, 2);
            int count = game.World.Bodies.Count;
            game.SelectLabTool(LabTool.Box);
            Assert.True(game.LabClick(200f, 250f));
            Assert.True(game.World.Bodies.Count >= count + 1);
            // Direct out-of-lab API calls are safely ignored.
            game.ReturnToMenu();
            game.AdjustLabParameter(0, 1f);
            game.ToggleLabPause();
            Assert.False(game.LabSingleStep());
            game.SelectLabTool(LabTool.Pulley);
            Assert.Equal(LabTool.Box, lab.SelectedTool);
        }

        /// <summary>
        /// Tests that lab should delete rope anchor body pendulum and pulley objects
        /// </summary>
        [Fact]
        public void Lab_ShouldDeleteRopeAnchorBodyPendulumAndPulleyObjects()
        {
            RopeGame game = new RopeGame();
            game.StartLab();
            PhysicsLab lab = game.Lab;

            // Rope deletion by clicking a rope segment.
            game.SelectLabTool(LabTool.Rope);
            Assert.False(game.LabClick(100f, 120f));
            Assert.True(game.LabClick(220f, 120f));
            Rope rope = game.Ropes.Ropes[0];
            Vector2F ropeMid = rope.GetSegment(rope.SegmentCount / 2).Midpoint;
            int ropeParticles = game.World.Particles.Count;
            game.SelectLabTool(LabTool.Delete);
            Assert.True(game.LabClick(ropeMid.X, ropeMid.Y));
            Assert.Empty(game.Ropes.Ropes);
            Assert.True(game.World.Particles.Count < ropeParticles);
            Assert.False(game.LabClick(500f, 250f));

            // Pendulum deletion by clicking its anchor deletes pendulum, bob and rope.
            game.SelectLabTool(LabTool.Pendulum);
            Assert.True(game.LabClick(300f, 80f));
            Assert.Single(lab.Pendulums);
            Pendulum pendulum = lab.Pendulums[0];
            AnchorPoint pendAnchor = pendulum.Anchor;
            PhysicsBody bob = pendulum.MainBob;
            game.SelectLabTool(LabTool.Delete);
            Assert.True(game.LabClick(pendAnchor.Position.X, pendAnchor.Position.Y));
            Assert.Empty(lab.Pendulums);
            Assert.DoesNotContain(pendAnchor, lab.Anchors);
            Assert.DoesNotContain(bob, lab.World.Bodies);
            Assert.DoesNotContain(game.Ropes.Ropes, r => r.AnchorBindings.Exists(b => b.Anchor == pendAnchor));

            // Box deletion via right click without changing selected tool.
            game.SelectLabTool(LabTool.Box);
            Assert.True(game.LabClick(200f, 240f));
            PhysicsBody box = lab.LabBodies.First(b => b.Kind == BodyKind.LabBox);
            Assert.Equal(LabTool.Box, lab.SelectedTool);
            Assert.True(game.LabClick(box.Position.X, box.Position.Y, rightClick: true));
            Assert.Equal(LabTool.Box, lab.SelectedTool);
            Assert.DoesNotContain(box, lab.World.Bodies);
            Assert.DoesNotContain(box, lab.LabBodies);

            // Weight delete with Delete tool.
            game.SelectLabTool(LabTool.Weight);
            Assert.True(game.LabClick(260f, 240f));
            PhysicsBody weight = lab.LabBodies.First(b => b.Kind == BodyKind.LabWeight);
            game.SelectLabTool(LabTool.Delete);
            Assert.True(game.LabClick(weight.Position.X, weight.Position.Y));
            Assert.DoesNotContain(weight, lab.World.Bodies);

            // Static anchor delete.
            game.SelectLabTool(LabTool.Anchor);
            Assert.True(game.LabClick(420f, 90f));
            AnchorPoint anchor = lab.Anchors.Last();
            game.SelectLabTool(LabTool.Delete);
            Assert.True(game.LabClick(anchor.Position.X, anchor.Position.Y));
            Assert.DoesNotContain(anchor, lab.Anchors);

            // Pulley delete by clicking its wheel removes constraint.
            game.SelectLabTool(LabTool.Pulley);
            Assert.True(game.LabClick(420f, 110f));
            Assert.Single(lab.Pulleys);
            Pulley pulley = lab.Pulleys[0];
            int constraintId = pulley.ConstraintId;
            game.SelectLabTool(LabTool.Delete);
            Assert.True(game.LabClick(420f, 110f));
            Assert.Empty(lab.Pulleys);
            Assert.Null(game.Solver.Get(constraintId));
            Assert.False(pulley.IsActive);
            Assert.False(game.LabClick(10f, 10f));
        }

        /// <summary>
        /// Tests that lab should clean tracking remove dead pendulums and remain stable under load
        /// </summary>
        [Fact]
        public void Lab_ShouldCleanTrackingRemoveDeadPendulumsAndRemainStableUnderLoad()
        {
            RopeGame game = new RopeGame();
            game.StartLab();
            PhysicsLab lab = game.Lab;
            // Populate a busy sandbox.
            for (int i = 0; i < 4; i++)
            {
                game.SelectLabTool(LabTool.Rope);
                game.LabClick(70f + i * 30f, 70f + i * 12f);
                game.LabClick(160f + i * 30f, 90f + i * 12f);
            }

            for (int i = 0; i < 2; i++)
            {
                game.SelectLabTool(LabTool.Pendulum);
                game.LabClick(240f + i * 90f, 70f);
            }

            game.SelectLabTool(LabTool.Box);
            for (int i = 0; i < 4; i++) game.LabClick(120f + i * 55f, 250f);
            game.SelectLabTool(LabTool.Weight);
            game.LabClick(450f, 250f);
            game.SelectLabTool(LabTool.Pulley);
            game.LabClick(320f, 110f);
            Assert.Equal(4, game.Ropes.Ropes.Count(r => r.Type == RopeType.Fixed));
            Assert.Equal(6, game.Ropes.Ropes.Count);
            Assert.True(lab.Pendulums.Count >= 2);
            Assert.Equal(1, lab.Pulleys.Count);

            StepGame(game, 3.0f);
            Assert.True(game.World.Time > 2.5f);
            for (int i = 0; i < game.World.Particles.Count; i++)
            {
                PhysicsParticle p = game.World.Particles[i];
                Assert.True(Vec.IsFinite(p.Position));
                Assert.True(p.Position.X > -100f && p.Position.X < 800f);
                Assert.True(p.Position.Y > -200f && p.Position.Y < 500f);
            }

            for (int i = 0; i < game.World.Bodies.Count; i++)
            {
                PhysicsBody b = game.World.Bodies[i];
                Assert.True(Vec.IsFinite(b.Position));
                Assert.True(b.Position.X > -100f && b.Position.X < 800f);
                Assert.True(b.Position.Y > -200f && b.Position.Y < 500f);
            }

            // Dead pendulum cleanup after its rope is removed.
            Pendulum dead = lab.Pendulums[0];
            Rope deadRope = dead.Ropes[0];
            PhysicsBody deadBob = dead.MainBob;
            game.Ropes.RemoveRope(deadRope.Id);
            game.Update(RopeConfig.FixedDeltaTime);
            Assert.DoesNotContain(dead, lab.Pendulums);
            Assert.DoesNotContain(deadBob, game.World.Bodies);

            // Broken lab bodies are pruned by PostStep.
            PhysicsBody broken = lab.LabBodies.First(b => b.Kind == BodyKind.LabBox);
            broken.MarkBroken();
            game.Update(RopeConfig.FixedDeltaTime);
            Assert.DoesNotContain(broken, lab.LabBodies);

            // ClearTracking leaves world intact but forgets lab objects and pending clicks.
            int worldBodies = game.World.Bodies.Count;
            game.SelectLabTool(LabTool.Rope);
            game.LabClick(80f, 80f);
            Assert.True(lab.HasPendingRopeStart);
            lab.ClearTracking();
            Assert.Empty(lab.Anchors);
            Assert.Empty(lab.Pendulums);
            Assert.Empty(lab.Pulleys);
            Assert.Empty(lab.LabBodies);
            Assert.False(lab.HasPendingRopeStart);
            Assert.Equal(worldBodies, game.World.Bodies.Count);
        }
    }
}
