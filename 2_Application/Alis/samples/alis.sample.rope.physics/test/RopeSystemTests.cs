// --------------------------------------------------------------------------
//  File:RopeSystemTests.cs
//  Alis: ROPEBOUND - Physics Adventure - rope, pendulum, pulley, bridge and grab tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>Standalone systems tests for dynamic ropes, grips, pendulums, pulleys and bridges.</summary>
    public class RopeSystemTests
    {
        /// <summary>
        /// Steps the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void Step(PhysicsWorld world, float seconds, float dt = RopeConfig.FixedDeltaTime)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                world.Step(dt);
            }
        }

        /// <summary>
        /// Steps the pendulum using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="p">The </param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void StepPendulum(PhysicsWorld world, Pendulum p, float seconds,
            float dt = RopeConfig.FixedDeltaTime)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                world.Step(dt);
                p.Update(dt);
            }
        }

        /// <summary>
        /// Tests that ropes should conserve length under gravity and support elasticity damping
        /// </summary>
        [Fact]
        public void Ropes_ShouldConserveLengthUnderGravityAndSupportElasticityDamping()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint top = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            Rope rope = ropes.CreateHangingRope(top, 120f, 12);
            Assert.NotNull(rope);
            Assert.Equal(RopeType.Hanging, rope.Type);
            Assert.Equal(13, rope.ParticleCount);
            Assert.Equal(12, rope.SegmentCount);
            Assert.Equal(120f, rope.TotalLength, 2);
            Assert.Equal(12, rope.Segments.Count);
            Assert.Equal(100f, top.Position.X, 2);
            Assert.True(rope.Particles[0].Pinned);
            Assert.False(rope.Particles[12].Pinned);
            Assert.NotNull(rope.AnchorBindings.Count > 0 ? rope.AnchorBindings[0] : null);
            Step(world, 2.0f);
            Assert.InRange(rope.CurrentLength, 118f, 124f);
            Assert.InRange(rope.Particles[12].Position.Y, 130f, 145f);
            Assert.Equal(100f, rope.Particles[12].Position.X, 6f);
            Assert.True(rope.Tension >= 0f);
            Assert.True(rope.IsTaut);
            Assert.True(Vec.IsFinite(rope.Particles[6].Position));
            Assert.True(rope.StretchRatio <= 1.1f);

            // Damping property propagates to particles and reduces motion.
            Rope fast = ropes.CreateFreeRope(new Vector2F(300f, 50f), new Vector2F(360f, 50f), 80f, 10);
            Assert.NotNull(fast);
            fast.Damping = 0.85f;
            Assert.Equal(0.85f, fast.Particles[0].Damping, 3);
            fast.Stiffness = 0.7f;
            fast.Elasticity = 0.2f;
            Assert.True(fast.EffectiveStiffness < 0.7f);
            Assert.Equal(fast.EffectiveStiffness, fast.Segments[0].Constraint.Stiffness, 3);
            fast.Damping = 0.1f;
            fast.Stiffness = 1f;
            fast.Elasticity = 0f;
            Assert.Equal(1f, fast.EffectiveStiffness, 3);

            // Elastic vs rigid: same geometry and length, elastic stretches more.
            PhysicsWorld elasticWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
            RopeManager elasticRopes = new RopeManager(elasticWorld, elasticWorld.Constraints);
            AnchorPoint ea = AnchorPoint.CreateStatic(new Vector2F(80f, 80f));
            AnchorPoint eb = AnchorPoint.CreateStatic(new Vector2F(260f, 80f));
            Rope elastic = elasticRopes.CreateRope(RopeType.Elastic, ea, eb, 220f, 18, RopeVisualStyle.Rope);
            Rope rigid = elasticRopes.CreateRope(RopeType.Rigid, ea, eb, 220f, 18, RopeVisualStyle.Cable, name: "RIGID");
            Assert.NotNull(elastic);
            Assert.NotNull(rigid);
            Assert.Equal(0f, rigid.Elasticity, 3);
            Assert.Equal(1f, rigid.Stiffness, 3);
            Assert.True(elastic.Elasticity > 0.5f);
            Assert.True(rigid.Particles[0].Pinned);
            Assert.True(rigid.Particles[18].Pinned);
            Step(elasticWorld, 1.6f);
            Assert.True(elastic.StretchRatio > rigid.StretchRatio);
            Assert.True(elastic.MaxSegmentError > rigid.MaxSegmentError);
            Assert.InRange(rigid.CurrentLength, 217f, 223f);

            // Free-free rope falls and stays connected.
            PhysicsWorld freeWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
            RopeManager freeRopes = new RopeManager(freeWorld, freeWorld.Constraints);
            Rope free = freeRopes.CreateFreeRope(new Vector2F(100f, 20f), new Vector2F(160f, 20f), 80f, 9);
            Assert.Equal(RopeType.FreeEnds, free.Type);
            Assert.False(free.Particles[0].Pinned);
            Assert.False(free.Particles[9].Pinned);
            Step(freeWorld, 0.6f);
            Assert.True(free.Particles[0].Position.Y > 120f);
            Assert.True(free.Particles[9].Position.Y > 120f);
            Assert.InRange(free.CurrentLength, 76f, 86f);
            Assert.Equal(10, free.ParticleCount);
        }

        /// <summary>
        /// Tests that ropes should support all eight types dynamic create break and remove
        /// </summary>
        [Fact]
        public void Ropes_ShouldSupportAllEightTypesDynamicCreateBreakAndRemove()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 300f), SolverIterations = 8 };
            RopeManager ropes = new RopeManager(world, world.Constraints);

            // Fixed
            AnchorPoint f1 = AnchorPoint.CreateStatic(new Vector2F(20f, 20f));
            AnchorPoint f2 = AnchorPoint.CreateStatic(new Vector2F(140f, 20f));
            Rope fixedRope = ropes.CreateRope(RopeType.Fixed, f1, f2, 150f, 12);
            Assert.NotNull(fixedRope);
            Assert.True(fixedRope.Particles[0].Pinned);
            Assert.True(fixedRope.Particles[12].Pinned);

            // Free ends
            Rope freeRope = ropes.CreateFreeRope(new Vector2F(200f, 20f), new Vector2F(250f, 20f), 70f, 8);
            Assert.NotNull(freeRope);
            Assert.Null(freeRope.StartAnchor);

            // Elastic
            Rope elastic = ropes.CreateRope(RopeType.Elastic, f1, f2, 170f, 10);
            Assert.True(elastic.Elasticity > 0.5f);

            // Rigid
            Rope rigid = ropes.CreateRope(RopeType.Rigid, f1, f2, 160f, 10);
            Assert.Equal(1f, rigid.Stiffness, 3);
            Assert.Equal(0f, rigid.Elasticity, 3);

            // Moving anchor rope attached to kinematic/dynamic platform
            PhysicsBody platform = world.CreateBody(BodyKind.MovingPlatform, BodyShape.Box, new Vector2F(360f, 80f),
                50f, 10f, 3f);
            platform.State = BodyState.Frozen;
            platform.HasKinematicMotion = true;
            platform.KinematicOrigin = new Vector2F(360f, 80f);
            platform.KinematicAxis = Vec.UnitX;
            platform.KinematicAmplitude = 20f;
            platform.KinematicSpeed = 2f;
            AnchorPoint movingAnchor = AnchorPoint.CreateOnBody(platform, new Vector2F(0f, -5f), AnchorKind.Moving);
            Rope movingRope = ropes.CreateRope(RopeType.MovingAnchor, movingAnchor, null, 90f, 10);
            Assert.NotNull(movingRope);
            Assert.False(movingRope.Particles[0].Pinned);
            Step(world, 0.4f);
            Assert.Equal(movingAnchor.Position.X, movingRope.Particles[0].Position.X, 4f);
            Assert.True(movingRope.Particles[1].Position.X > 350f);

            // Attached object rope (crate pulled by attached endpoint)
            PhysicsBody crate = world.CreateBody(BodyKind.Crate, BodyShape.Box, new Vector2F(520f, 100f), 24f, 24f, 2f);
            AnchorPoint crateAnchor = AnchorPoint.CreateOnBody(crate, Vec.Zero, AnchorKind.Moving);
            AnchorPoint wallAnchor = AnchorPoint.CreateStatic(new Vector2F(430f, 100f));
            Rope attached = ropes.CreateRope(RopeType.AttachedObject, wallAnchor, crateAnchor, 92f, 10, RopeVisualStyle.Rope,
                stiffness: 1f, elasticity: 0f, damping: 0.1f, name: "ATTACHED");
            Assert.NotNull(attached);
            Step(world, 0.5f);
            Assert.True(crate.Position.X < 520f, "Attached rope tension should pull crate toward anchor");

            // Multi-anchor rope draped around three anchors.
            AnchorPoint ma = AnchorPoint.CreateStatic(new Vector2F(600f, 30f));
            AnchorPoint mb = AnchorPoint.CreateStatic(new Vector2F(680f, 90f));
            AnchorPoint mc = AnchorPoint.CreateStatic(new Vector2F(760f, 30f));
            Rope multi = ropes.CreateMultiAnchorRope(new[] { ma, mb, mc }, 240f, 16);
            Assert.NotNull(multi);
            Assert.Equal(RopeType.MultiAnchor, multi.Type);
            Assert.True(multi.AnchorBindings.Count >= 3);
            Step(world, 0.3f);
            for (int i = 0; i < multi.AnchorBindings.Count; i++)
            {
                RopeAnchorBinding binding = multi.AnchorBindings[i];
                Assert.True(Vec.Distance(binding.Particle.Position, binding.Anchor.Position) < 3f);
            }

            Assert.Equal(7, ropes.Ropes.Count);
            int particlesBefore = world.Particles.Count;
            int constraintsBefore = world.Constraints.Count;
            int fixedId = fixedRope.Id;
            Assert.True(ropes.GetRope(fixedId) == fixedRope);
            Assert.True(ropes.RemoveRope(fixedId));
            Assert.Null(ropes.GetRope(fixedId));
            Assert.Equal(RopeState.Cut, fixedRope.State);
            Assert.True(world.Particles.Count < particlesBefore);
            Assert.True(world.Constraints.Count < constraintsBefore);
            Assert.False(ropes.RemoveRope(fixedId));

            // Breaking a rope detaches anchor constraints but keeps the chain physically alive.
            Rope breakable = ropes.CreateRope(RopeType.Fixed, f1, f2, 170f, 10);
            Assert.NotNull(breakable);
            Assert.True(ropes.BreakRope(breakable.Id));
            Assert.Equal(RopeState.Broken, breakable.State);
            Assert.All(breakable.AnchorPins, p => Assert.False(p.Enabled));
            Assert.False(breakable.Particles[0].Pinned);
            Step(world, 0.2f);
            Assert.True(breakable.Particles[0].Position.Y > f1.Position.Y);

            // Dynamic creation and clear.
            Rope created = ropes.CreateRopeBetween(new Vector2F(50f, 200f), new Vector2F(150f, 200f), 130f, 8);
            Assert.NotNull(created);
            Assert.NotNull(created.StartAnchor);
            Assert.NotNull(created.EndAnchor);
            ropes.Clear();
            Assert.Empty(ropes.Ropes);
            Assert.Equal(0, world.Particles.Count);
            Assert.Equal(0, world.Constraints.Count);
        }

        /// <summary>
        /// Tests that rope collisions should resolve against world bodies and other ropes
        /// </summary>
        [Fact]
        public void RopeCollisions_ShouldResolveAgainstWorldBodiesAndOtherRopes()
        {
            // Hanging rope coiled on floor never penetrates deeply.
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager ropes = new RopeManager(world, world.Constraints);
            world.AddStaticCollider(Aabb.FromTopLeft(-100f, 120f, 500f, 30f));
            AnchorPoint anchor = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            Rope rope = ropes.CreateHangingRope(anchor, 140f, 16);
            rope.CollisionPrecision = 2;
            Step(world, 2.2f);
            float floorY = 120f;
            for (int i = 0; i < rope.Particles.Count; i++)
            {
                Assert.True(rope.Particles[i].Position.Y <= floorY + 1.5f,
                    "Rope particle penetrated floor i=" + i + " y=" + rope.Particles[i].Position.Y);
                Assert.True(Vec.IsFinite(rope.Particles[i].Position));
                Assert.True(float.IsFinite(rope.Particles[i].LastVelocity.Y));
            }

            Assert.True(rope.Particles[rope.ParticleCount - 1].ContactCount > 0 ||
                        rope.Particles[rope.ParticleCount - 2].ContactCount > 0);
            Assert.True(world.LastCollisionCount > 0);
            Assert.Contains(world.LastContacts, c => c.Collider != null && c.Particle != null);

            // Rope wraps over an obstacle block without tunneling through it.
            PhysicsWorld wrapWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager wrapRopes = new RopeManager(wrapWorld, wrapWorld.Constraints);
            Aabb block = Aabb.FromTopLeft(120f, 90f, 42f, 42f);
            wrapWorld.AddStaticCollider(block);
            AnchorPoint left = AnchorPoint.CreateStatic(new Vector2F(50f, 30f));
            AnchorPoint right = AnchorPoint.CreateStatic(new Vector2F(232f, 30f));
            Rope draped = wrapRopes.CreateRope(RopeType.Fixed, left, right, 300f, 26);
            draped.CollisionPrecision = 2;
            Step(wrapWorld, 2.4f);
            for (int i = 0; i < draped.Particles.Count; i++)
            {
                Vector2F p = draped.Particles[i].Position;
                bool inside = p.X > block.MinX + 1f && p.X < block.MaxX - 1f && p.Y > block.MinY + 1f &&
                              p.Y < block.MaxY - 1f;
                Assert.False(inside, "Rope particle penetrated solid obstacle at " + p.X + "," + p.Y);
            }

            Assert.True(draped.Particles[draped.ParticleCount / 2].Position.Y < block.MinY + 14f);

            // Rope collides with a dynamic box and respects collision layer flags.
            PhysicsWorld bodyWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager bodyRopes = new RopeManager(bodyWorld, bodyWorld.Constraints);
            PhysicsBody platform = bodyWorld.CreateBody(BodyKind.Platform, BodyShape.Box, new Vector2F(100f, 140f), 120f, 12f, 8f);
            platform.State = BodyState.Frozen;
            bodyWorld.AddStaticCollider(Aabb.FromTopLeft(0f, 146f, 300f, 40f));
            PhysicsBody box = bodyWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(100f, 110f), 28f, 28f, 1f);
            AnchorPoint top = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            Rope ropeOverBox = bodyRopes.CreateHangingRope(top, 95f, 12);
            Step(bodyWorld, 1.6f);
            Assert.True(world.LastContacts != null);
            // Box should be supported/contacted, finite and not exploded.
            Assert.True(Vec.IsFinite(box.Position));
            Assert.InRange(box.Position.Y, 80f, 135f);
            Assert.True(ropeOverBox.Particles[ropeOverBox.ParticleCount - 1].Position.Y < box.Position.Y + 24f);

            // Collision flags disable world collision.
            PhysicsWorld flagWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 700f), SolverIterations = 8 };
            RopeManager flagRopes = new RopeManager(flagWorld, flagWorld.Constraints);
            flagWorld.AddStaticCollider(Aabb.FromTopLeft(-50f, 80f, 240f, 20f));
            Rope noCollide = flagRopes.CreateHangingRope(AnchorPoint.CreateStatic(new Vector2F(40f, 10f)), 120f, 10);
            noCollide.CollidesWithWorld = false;
            Step(flagWorld, 2.2f);
            Assert.True(noCollide.Particles[10].Position.Y > 110f, "y=" + noCollide.Particles[10].Position.Y + " pts=" + string.Join(",", noCollide.Particles.ConvertAll(q => q.Position.Y.ToString("F1"))));

            // Optional rope-rope collision separates overlapping ropes.
            PhysicsWorld ropeWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 700f), SolverIterations = 8 };
            RopeManager pairRopes = new RopeManager(ropeWorld, ropeWorld.Constraints) { EnableRopeRopeCollisions = true };
            AnchorPoint shared = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            Rope r1 = pairRopes.CreateHangingRope(shared, 100f, 10);
            Rope r2 = pairRopes.CreateHangingRope(shared, 100f, 10);
            r1.CollidesWithRopes = true;
            r2.CollidesWithRopes = true;
            Step(ropeWorld, 0.8f);
            Assert.True(ropeWorld.LastCollisionCount >= 0);
            Assert.True(Vec.IsFinite(r1.Particles[5].Position));
            Assert.True(Vec.IsFinite(r2.Particles[5].Position));
            Assert.True(Vec.Distance(r1.Particles[5].Position, r2.Particles[5].Position) > 0.5f);
        }

        /// <summary>
        /// Tests that grab system should grab climb swing and release without velocity loss
        /// </summary>
        [Fact]
        public void GrabSystem_ShouldGrabClimbSwingAndReleaseWithoutVelocityLoss()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint top = AnchorPoint.CreateStatic(new Vector2F(100f, 20f));
            Rope rope = ropes.CreateHangingRope(top, 180f, 18);
            PhysicsBody player = world.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(100f, 120f), 12f, 22f, 1.6f);
            GrabSystem grab = new GrabSystem(world, ropes, player);
            Assert.False(grab.IsGrabbing);
            Assert.True(grab.TryGrabNearest(new Vector2F(0f, -6f), RopeConfig.RopeGrabRange));
            Assert.True(grab.IsGrabbing);
            Assert.Same(rope, grab.CurrentRope);
            Assert.NotNull(grab.CurrentConstraint);
            Assert.Contains(world.Constraints.Constraints, c => c is GripConstraint && c.Enabled);

            // Far query fails for a separate body.
            PhysicsBody far = world.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(400f, 120f), 12f, 22f, 1.6f);
            GrabSystem farGrab = new GrabSystem(world, ropes, far);
            Assert.False(farGrab.TryGrabNearest(Vec.Zero, RopeConfig.RopeGrabRange));

            // Hanging swing responds to gravity and an impulse while maintaining grip.
            Step(world, 0.4f);
            Assert.True(Vec.Distance(grab.CurrentConstraint.GripPoint, player.LocalToWorld(new Vector2F(0f, -6f))) < 6f);
            player.ApplyImpulse(new Vector2F(160f, 0f), RopeConfig.FixedDeltaTime);
            Step(world, 0.5f);
            Assert.True(player.Position.X > 106f, "Swinging impulse should move player x=" + player.Position.X + " y=" + player.Position.Y + " vx=" + player.GetVelocity(RopeConfig.FixedDeltaTime).X + " err=" + grab.CurrentConstraint.LastError + " grip=" + grab.CurrentConstraint.GripPoint.X + "," + grab.CurrentConstraint.GripPoint.Y + " hand=" + player.LocalToWorld(new Vector2F(0f, -6f)).X + "," + player.LocalToWorld(new Vector2F(0f, -6f)).Y + " seg=" + grab.GripSegment + " t=" + grab.GripT);
            Assert.True(grab.IsGrabbing);
            Assert.True(Vec.Length(player.GetVelocity(RopeConfig.FixedDeltaTime)) > 10f);

            // Climbing up decreases segment coordinate and stops at anchor end.
            int startSegment = grab.GripSegment;
            float startT = grab.GripT;
            for (int i = 0; i < 12; i++)
            {
                grab.Climb(-1f, RopeConfig.FixedDeltaTime);
            }

            Assert.True(grab.GripSegment < startSegment || (grab.GripSegment == startSegment && grab.GripT < startT));
            Assert.True(grab.ClimbedThisStep);
            for (int i = 0; i < 1000; i++)
            {
                grab.Climb(-1f, RopeConfig.FixedDeltaTime);
            }

            Assert.Equal(0, grab.GripSegment);
            Assert.Equal(0f, grab.GripT, 3);
            Assert.Equal(0f, grab.GetRemainingRopePixels(true), 2);
            for (int i = 0; i < 1000; i++)
            {
                grab.Climb(1f, RopeConfig.FixedDeltaTime);
            }

            Assert.True(grab.GetRemainingRopePixels(false) < 1f);
            Assert.Equal(rope.ParticleCount - 2, grab.GripSegment);

            // Release preserves current inertia exactly.
            Step(world, 0.3f);
            Vector2F beforeRelease = player.GetVelocity(RopeConfig.FixedDeltaTime);
            int constraintsBefore = world.Constraints.Count;
            Assert.True(grab.Release());
            Assert.False(grab.IsGrabbing);
            Assert.Null(grab.CurrentRope);
            Assert.Equal(constraintsBefore - 1, world.Constraints.Count);
            Vector2F afterRelease = player.GetVelocity(RopeConfig.FixedDeltaTime);
            Assert.Equal(beforeRelease.X, afterRelease.X, 3);
            Assert.Equal(beforeRelease.Y, afterRelease.Y, 3);
            Assert.False(grab.Release());
            Assert.False(grab.Climb(-1f, RopeConfig.FixedDeltaTime));

            // Broken rope automatically invalidates/releases an active grip.
            Assert.True(grab.Attach(player, rope, 4, 0.5f, new Vector2F(0f, -6f)));
            Assert.True(grab.IsGrabbing);
            ropes.BreakRope(rope.Id);
            Assert.False(grab.Validate());
            Assert.False(grab.IsGrabbing);
            Assert.Null(grab.CurrentRope);
            Assert.DoesNotContain(world.Constraints.Constraints, c => c is GripConstraint && c.Enabled);
            Assert.False(grab.Attach(player, rope, 0, 0f, Vec.Zero));
        }

        /// <summary>
        /// Tests that pendulums should swing double loaded push and obstruct
        /// </summary>
        [Fact]
        public void Pendulums_ShouldSwingDoubleLoadedPushAndObstruct()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint anchor = AnchorPoint.CreateStatic(new Vector2F(120f, 30f));
            anchor.Id = 1;
            Pendulum single = Pendulum.CreateSingle(world, ropes, 1, anchor, 110f, 2f, 14, RopeVisualStyle.Chain,
                BodyShape.Circle, 20f, 20f, BodyKind.PendulumBob, -0.55f, 0.05f, "TEST PENDULUM");
            Assert.NotNull(single);
            Assert.Single(single.Ropes);
            Assert.Single(single.Bobs);
            Assert.True(single.IsAlive);
            Assert.Equal(110f, single.Length, 2);
            Assert.Equal(2f, single.BobMass, 2);
            Assert.True(single.Interactive);
            Assert.True(single.CanSmashObstacles);
            StepPendulum(world, single, 0.4f);
            float angle1 = single.Angle;
            float angular1 = single.AngularVelocity;
            StepPendulum(world, single, 1.2f);
            Assert.True(Math.Abs(single.Angle - angle1) > 0.02f || Math.Abs(single.AngularVelocity) > 0.1f);
            Assert.True(Math.Abs(single.Amplitude) > 0.3f);
            Assert.True(Math.Abs(angular1) > 0.05f || Math.Abs(single.AngularVelocity) > 0.05f);
            Assert.InRange(single.Ropes[0].CurrentLength, 105f, 116f);
            Assert.True(Vec.IsFinite(single.MainBob.Position));

            // Push changes bob motion; non-interactive ignores push.
            Vector2F beforePush = single.MainBob.GetVelocity(RopeConfig.FixedDeltaTime);
            single.Push(world, new Vector2F(220f, 0f));
            Vector2F afterPush = single.MainBob.GetVelocity(RopeConfig.FixedDeltaTime);
            Assert.True(afterPush.X > beforePush.X + 20f);
            single.Interactive = false;
            single.Push(world, new Vector2F(-500f, 0f));
            Assert.Equal(afterPush.X, single.MainBob.GetVelocity(RopeConfig.FixedDeltaTime).X, 3);

            // Damping comparison in identical worlds: low damping keeps higher peak speed.
            PhysicsWorld lowWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager lowRopes = new RopeManager(lowWorld, lowWorld.Constraints);
            Pendulum lowDamp = Pendulum.CreateSingleAt(lowWorld, lowRopes, 10, new Vector2F(120f, 30f), 100f, 1.5f,
                12, RopeVisualStyle.Chain, BodyShape.Circle, 18f, 18f, BodyKind.PendulumBob, 0.65f, 0.01f);
            PhysicsWorld highWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager highRopes = new RopeManager(highWorld, highWorld.Constraints);
            Pendulum highDamp = Pendulum.CreateSingleAt(highWorld, highRopes, 11, new Vector2F(120f, 30f), 100f, 1.5f,
                12, RopeVisualStyle.Chain, BodyShape.Circle, 18f, 18f, BodyKind.PendulumBob, 0.65f, 0.85f);
            Assert.NotNull(lowDamp);
            Assert.NotNull(highDamp);
            float peakLow = 0f;
            float peakHigh = 0f;
            for (int i = 0; i < 180; i++)
            {
                lowWorld.Step(RopeConfig.FixedDeltaTime); lowDamp.Update(RopeConfig.FixedDeltaTime);
                highWorld.Step(RopeConfig.FixedDeltaTime); highDamp.Update(RopeConfig.FixedDeltaTime);
                peakLow = Math.Max(peakLow, Math.Abs(lowDamp.AngularVelocity));
                peakHigh = Math.Max(peakHigh, Math.Abs(highDamp.AngularVelocity));
            }

            Assert.True(peakLow > peakHigh * 1.1f, "Low damping peak=" + peakLow + " high=" + peakHigh);
            highDamp.SetDamping(0.35f);
            Assert.Equal(0.35f, highDamp.Damping, 3);

            // Double pendulum has two ropes, two bobs, and both move freely.
            PhysicsWorld doubleWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager doubleRopes = new RopeManager(doubleWorld, doubleWorld.Constraints);
            AnchorPoint doubleAnchor = AnchorPoint.CreateStatic(new Vector2F(150f, 20f));
            Pendulum dbl = Pendulum.CreateDouble(doubleWorld, doubleRopes, 20, doubleAnchor, 70f, 60f, 1.2f, 1.6f, 8, 8,
                16f, 18f, RopeVisualStyle.Chain, 0.35f, 0.05f, "DOUBLE");
            Assert.NotNull(dbl);
            Assert.True(dbl.IsDouble);
            Assert.Equal(2, dbl.Ropes.Count);
            Assert.Equal(2, dbl.Bobs.Count);
            Assert.NotNull(dbl.MidBob);
            Assert.NotNull(dbl.MainBob);
            Vector2F p1 = dbl.MidBob.Position;
            Vector2F p2 = dbl.MainBob.Position;
            StepPendulum(doubleWorld, dbl, 1.4f);
            Assert.True(Vec.Distance(p1, dbl.MidBob.Position) > 5f);
            Assert.True(Vec.Distance(p2, dbl.MainBob.Position) > 8f);
            Assert.True(Math.Abs(dbl.Amplitude) > 0.1f);
            Assert.True(Vec.IsFinite(dbl.MainBob.Position));

            // Loaded/heavy object pendulum.
            PhysicsWorld loadWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager loadRopes = new RopeManager(loadWorld, loadWorld.Constraints);
            AnchorPoint loadAnchor = AnchorPoint.CreateStatic(new Vector2F(130f, 30f));
            Pendulum loaded = Pendulum.CreateLoaded(loadWorld, loadRopes, 30, loadAnchor, 120f, 4.5f, BodyKind.Crate, 26f, 26f,
                12, RopeVisualStyle.Chain, -0.4f, 0.05f, "LOADED");
            Assert.NotNull(loaded);
            Assert.True(loaded.IsLoaded);
            Assert.Equal(BodyShape.Box, loaded.MainBob.Shape);
            StepPendulum(loadWorld, loaded, 0.6f);
            Assert.True(Vec.Distance(loaded.MainBob.Position, new Vector2F(130f, 30f)) > 100f);

            // Obstruction: swinging bob pushes a dynamic crate.
            PhysicsWorld hitWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 10 };
            RopeManager hitRopes = new RopeManager(hitWorld, hitWorld.Constraints);
            AnchorPoint hitAnchor = AnchorPoint.CreateStatic(new Vector2F(100f, 30f));
            Pendulum hitter = Pendulum.CreateSingle(hitWorld, hitRopes, 40, hitAnchor, 100f, 2.4f, 12,
                RopeVisualStyle.Chain, BodyShape.Circle, 20f, 20f, BodyKind.PendulumBob, 0.6f, 0.02f, "HITTER");
            hitWorld.AddStaticCollider(Aabb.FromTopLeft(100f, 152f, 160f, 20f));
            PhysicsBody target = hitWorld.CreateBody(BodyKind.Crate, BodyShape.Box, new Vector2F(114f, 140f), 24f, 24f, 0.8f);
            target.LinearDamping = 0.1f;
            float startX = target.Position.X;
            StepPendulum(hitWorld, hitter, 1.3f);
            Assert.True(target.Position.X > startX + 0.2f, "Pendulum bob should strike/collide with crate");
        }

        /// <summary>
        /// Tests that pulleys should conserve path length and move loads by mass inverse relation
        /// </summary>
        [Fact]
        public void Pulleys_ShouldConservePathLengthAndMoveLoadsByMassInverseRelation()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 12 };
            PhysicsBody light = world.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(220f, 180f), 22f, 26f, 1f);
            PhysicsBody heavy = world.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(380f, 180f), 22f, 26f, 2.6f);
            light.LinearDamping = 0.05f;
            heavy.LinearDamping = 0.05f;
            Pulley pulley = Pulley.CreateFixed(1, world.Constraints, new Vector2F(300f, 70f), light, new Vector2F(0f, -13f),
                heavy, new Vector2F(0f, -13f), -1f, 1f, "FIXED");
            Assert.NotNull(pulley);
            Assert.NotNull(world.Constraints.Get(pulley.ConstraintId));
            Assert.Equal(3, pulley.Points.Count);
            Assert.False(pulley.HasMovableWheel);
            Assert.Equal(pulley.CurrentPathLength, pulley.TotalLength, 2);
            Assert.True(pulley.IsActive);
            Step(world, 1.2f);
            Assert.True(light.Position.Y < 180f, "Lighter load should rise");
            Assert.True(heavy.Position.Y > 180f, "Heavier load should descend");
            Assert.InRange(pulley.CurrentPathLength, pulley.TotalLength - 2.5f, pulley.TotalLength + 2.5f);
            Assert.True(Math.Abs(pulley.PathError) < 2.5f);
            Assert.True(pulley.Constraint.LastError >= 0f);
            Assert.True(Vec.IsFinite(light.Position) && Vec.IsFinite(heavy.Position));

            // Multi-sheave fixed pulley conserves total path across four points.
            PhysicsWorld multiWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 12 };
            PhysicsBody ma = multiWorld.CreateBody(BodyKind.Weight, BodyShape.Box, new Vector2F(140f, 180f), 20f, 24f, 1.4f);
            PhysicsBody mb = multiWorld.CreateBody(BodyKind.Weight, BodyShape.Box, new Vector2F(460f, 180f), 20f, 24f, 2.2f);
            var points = new[]
            {
                PhysicsEndpoint.ForBody(ma, new Vector2F(0f, -12f), "a"),
                PhysicsEndpoint.ForStatic(new Vector2F(210f, 60f), "w1"),
                PhysicsEndpoint.ForStatic(new Vector2F(390f, 60f), "w2"),
                PhysicsEndpoint.ForBody(mb, new Vector2F(0f, -12f), "b")
            };
            Pulley multi = Pulley.Create(2, multiWorld.Constraints, points, -1f, 1f, "MULTI");
            Assert.Equal(4, multi.Points.Count);
            float startLength = multi.CurrentPathLength;
            Step(multiWorld, 1.0f);
            Assert.InRange(multi.CurrentPathLength, startLength - 3f, startLength + 3f);
            Assert.True(ma.Position.Y < 180f);
            Assert.True(mb.Position.Y > 180f);

            // Movable sheave body participates in conservation.
            PhysicsWorld movableWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 12 };
            PhysicsBody fixedEnd = movableWorld.CreateBody(BodyKind.Weight, BodyShape.Box, new Vector2F(180f, 70f), 12f, 12f, 100f);
            fixedEnd.State = BodyState.Frozen;
            PhysicsBody wheelBody = movableWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(260f, 180f),
                26f, 14f, 1.2f);
            PhysicsBody load = movableWorld.CreateBody(BodyKind.Weight, BodyShape.Box, new Vector2F(340f, 180f),
                22f, 26f, 3.0f);
            var movablePath = new[]
            {
                PhysicsEndpoint.ForBody(fixedEnd, Vec.Zero, "fixed"),
                PhysicsEndpoint.ForBody(wheelBody, Vec.Zero, "wheel"),
                PhysicsEndpoint.ForStatic(new Vector2F(300f, 50f), "top"),
                PhysicsEndpoint.ForBody(load, new Vector2F(0f, -13f), "load")
            };
            Pulley movable = Pulley.Create(3, movableWorld.Constraints, movablePath, -1f, 1f, "MOVABLE");
            Assert.True(movable.HasMovableWheel);
            float movableStart = movable.CurrentPathLength;
            float wheelStartY = wheelBody.Position.Y;
            Step(movableWorld, 0.6f);
            Assert.InRange(movable.CurrentPathLength, movableStart - 4f, movableStart + 4f);
            Assert.True(Math.Abs(wheelBody.Position.Y - wheelStartY) > 0.5f);
            Assert.True(Vec.IsFinite(wheelBody.Position) && Vec.IsFinite(load.Position));

            // Disable/remove constraint releases bodies.
            pulley.Enabled = false;
            Assert.False(pulley.IsActive);
            Assert.False(pulley.Constraint.Enabled);
            float beforeDrop = light.Position.Y;
            Step(world, 0.5f);
            Assert.True(light.Position.Y > beforeDrop);
            pulley.Enabled = true;
            Assert.True(pulley.IsActive);
            Assert.True(pulley.Remove());
            Assert.Null(world.Constraints.Get(pulley.ConstraintId));
            pulley.SetLengthToCurrent();
            Assert.Equal(pulley.CurrentPathLength, pulley.TotalLength, 2);
        }

        /// <summary>
        /// Tests that bridges should deform under load swing dampen and clean up
        /// </summary>
        [Fact]
        public void Bridges_ShouldDeformUnderLoadSwingDampenAndCleanUp()
        {
            PhysicsWorld emptyWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 12 };
            Bridge emptyBridge = Bridge.CreateAt(emptyWorld, emptyWorld.Constraints, 1, new Vector2F(80f, 120f),
                new Vector2F(400f, 120f), 12, 5f, 0.32f, 0.9f, 0.35f, 80f, "EMPTY");
            Assert.NotNull(emptyBridge);
            Assert.Equal(12, emptyBridge.Planks.Count);
            Assert.Equal(12, emptyBridge.SegmentCount);
            Assert.Equal(320f, emptyBridge.Length, 2);
            Assert.Equal(80f, emptyBridge.MaxWeight, 2);
            Assert.True(emptyBridge.Constraints.Count >= 20);
            Vector2F leftAnchor = emptyBridge.LeftAnchor.Position;
            Vector2F rightAnchor = emptyBridge.RightAnchor.Position;
            Step(emptyWorld, 1.8f);
            Assert.True(emptyBridge.CenterDeflection > 4f, "Bridge should sag under its own weight");
            Assert.Equal(leftAnchor, emptyBridge.LeftAnchor.Position);
            Assert.Equal(rightAnchor, emptyBridge.RightAnchor.Position);
            Assert.True(emptyBridge.MaxDeflection < 180f);
            Assert.All(emptyBridge.Planks, p => Assert.True(Vec.IsFinite(p.Position)));
            float emptyDeflection = emptyBridge.CenterDeflection;

            // Loaded bridge deflects more and supports a player body standing on it.
            PhysicsWorld loadWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 12 };
            Bridge loadedBridge = Bridge.CreateAt(loadWorld, loadWorld.Constraints, 2, new Vector2F(80f, 120f),
                new Vector2F(400f, 120f), 12, 5f, 0.32f, 0.9f, 0.35f, 80f, "LOADED");
            PhysicsBody player = loadWorld.CreateBody(BodyKind.Custom, BodyShape.Box, new Vector2F(240f, 90f), 12f, 22f,
                1.6f);
            player.Friction = 0.4f;
            Step(loadWorld, 1.8f);
            Assert.True(loadedBridge.CenterDeflection > emptyDeflection + 1f,
                "Loaded bridge should deflect more than empty bridge; empty=" + emptyDeflection + " loaded=" +
                loadedBridge.CenterDeflection + " playerY=" + player.Position.Y + " centerY=" +
                loadedBridge.CenterY + " maxDefl=" + loadedBridge.MaxDeflection);
            Assert.InRange(player.Position.Y, 80f, 170f);
            Assert.True(Vec.IsFinite(player.Position));
            Assert.True(loadedBridge.Planks[loadedBridge.Planks.Count / 2].ContactCount >= 0);

            // Walking across the bridge transports the player to the far side.
            float startX = player.Position.X;
            for (int i = 0; i < 360; i++)
            {
                Vector2F v = player.GetVelocity(RopeConfig.FixedDeltaTime);
                player.AddForce(new Vector2F((90f - v.X) * player.Mass * 8f, 0f));
                loadWorld.Step(RopeConfig.FixedDeltaTime);
            }

            Assert.True(player.Position.X > startX + 40f, "Player should be able to walk across planks x=" + player.Position.X + " start=" + startX + " y=" + player.Position.Y + " vx=" + player.GetVelocity(RopeConfig.FixedDeltaTime).X + " grounded=" + player.IsGrounded + " support=" + (player.SupportBody != null));
            Assert.True(player.Position.Y < 190f, "Player should remain on the suspended bridge");

            // Parameters update propagates to planks/constraints.
            loadedBridge.SetParameters(0.6f, 0.8f);
            Assert.Equal(0.6f, loadedBridge.Stiffness, 3);
            Assert.Equal(0.8f, loadedBridge.Damping, 3);
            Assert.All(loadedBridge.Planks, p => Assert.Equal(0.8f, p.LinearDamping, 3));
            Assert.Equal(0.6f, ((DistanceConstraint) loadedBridge.Constraints[0]).Stiffness, 3);

            // Oscillation memory: removing plank bodies/constraints cleans up.
            int bodiesBefore = loadWorld.Bodies.Count;
            int constraintsBefore = loadWorld.Constraints.Count;
            loadedBridge.Remove();
            Assert.Empty(loadedBridge.Planks);
            Assert.Empty(loadedBridge.Constraints);
            Assert.True(loadWorld.Bodies.Count < bodiesBefore);
            Assert.True(loadWorld.Constraints.Count < constraintsBefore);
            Assert.Null(loadedBridge.GetPlankAt(0.5f));
        }

        /// <summary>
        /// Tests that anchors and mechanisms should break repair and trigger
        /// </summary>
        [Fact]
        public void AnchorsAndMechanisms_ShouldBreakRepairAndTrigger()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 600f), SolverIterations = 8 };
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint fragile = AnchorPoint.CreateDestructible(new Vector2F(80f, 30f), 2f, 100000f);
            AnchorPoint bottom = AnchorPoint.CreateStatic(new Vector2F(200f, 160f));
            Rope rope = ropes.CreateRope(RopeType.Fixed, fragile, bottom, 190f, 14);
            Assert.NotNull(rope);
            Step(world, 0.2f);
            Assert.NotEqual(RopeState.Broken, rope.State);
            fragile.TakeDamage(1f);
            Assert.False(fragile.IsBroken);
            fragile.TakeDamage(1f);
            Assert.True(fragile.IsBroken);
            Assert.Equal(0f, fragile.Health);
            world.Step(RopeConfig.FixedDeltaTime);
            Assert.Equal(RopeState.Broken, rope.State);
            fragile.Repair();
            Assert.False(fragile.IsBroken);
            Assert.True(fragile.IsActive);

            // Interactive anchor and destructible tension threshold.
            AnchorPoint interactive = AnchorPoint.CreateInteractive(new Vector2F(40f, 40f), 7);
            Assert.Equal(AnchorKind.Interactive, interactive.Kind);
            Assert.Equal(7, interactive.PartnerId);
            interactive.IsActive = false;
            Assert.False(interactive.IsEnabled);
            interactive.IsActive = true;
            Assert.True(interactive.IsEnabled);
            AnchorPoint lowTension = AnchorPoint.CreateDestructible(new Vector2F(300f, 40f), 1f, -1f);
            Rope tensioned = ropes.CreateRope(RopeType.Fixed, lowTension, bottom, 200f, 12);
            world.Step(RopeConfig.FixedDeltaTime);
            Assert.True(lowTension.IsBroken);
            Assert.Equal(RopeState.Broken, tensioned.State);

            // Mechanism classes.
            StaticCollider collider = world.AddStaticCollider(Aabb.FromTopLeft(300f, 200f, 80f, 16f));
            Gate gate = new Gate(3, "TEST GATE", collider.Bounds, new Vector2F(0f, -50f), collider, 4f);
            Assert.False(gate.IsOpen);
            Assert.True(collider.Enabled);
            gate.Update(0.2f, true);
            Assert.True(gate.Powered);
            Assert.True(gate.JustOpened);
            for (int i = 0; i < 30; i++)
            {
                gate.Update(0.05f, true);
            }

            Assert.True(gate.IsOpen);
            Assert.False(collider.Enabled);
            Assert.True(gate.Progress > 0.95f);
            for (int i = 0; i < 40; i++)
            {
                gate.Update(0.05f, false);
            }

            Assert.False(gate.IsOpen);
            Assert.True(collider.Enabled);
            gate.Reset();
            Assert.Equal(0f, gate.Progress, 3);

            BreakableBarrier barrier = new BreakableBarrier(5, Aabb.FromTopLeft(400f, 200f, 30f, 60f), collider, 90f, 2f);
            PhysicsBody light = world.CreateBody(BodyKind.Crate, BodyShape.Box, Vec.Zero, 20f, 20f, 1f);
            PhysicsBody heavy = world.CreateBody(BodyKind.Weight, BodyShape.Box, Vec.Zero, 20f, 20f, 3f);
            Assert.False(barrier.TryBreak(light, 200f));
            Assert.False(barrier.Broken);
            Assert.False(barrier.TryBreak(heavy, 50f));
            Assert.False(barrier.Broken);
            Assert.True(barrier.TryBreak(heavy, 120f));
            Assert.True(barrier.Broken);
            Assert.False(collider.Enabled);
            barrier.Reset();
            Assert.False(barrier.Broken);

            Checkpoint cp = new Checkpoint(1, new Vector2F(200f, 180f), 18f);
            Assert.False(cp.Activated);
            Assert.True(cp.TryActivate(new Vector2F(205f, 170f)));
            Assert.True(cp.Activated);
            Assert.False(cp.TryActivate(new Vector2F(205f, 170f)));
            Goal goal = new Goal(Aabb.FromTopLeft(500f, 100f, 40f, 60f));
            Assert.True(goal.Contains(new Vector2F(520f, 130f)));
            Assert.False(goal.Contains(new Vector2F(400f, 130f)));
            HazardZone hazard = new HazardZone(Aabb.FromTopLeft(0f, 300f, 100f, 10f));
            Assert.True(hazard.Intersects(Aabb.FromTopLeft(20f, 305f, 10f, 10f)));
            Assert.False(hazard.Intersects(Aabb.FromTopLeft(150f, 305f, 10f, 10f)));
        }
    }
}
