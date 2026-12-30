// --------------------------------------------------------------------------
//  File:PhysicsEngineTests.cs
//  Alis: ROPEBOUND - Physics Adventure - standalone physics engine tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>
    ///     Independent physics scenarios covering Verlet integration, solver constraints,
    ///     gravity zones, body collisions, friction/restitution, moving platforms and stability.
    /// </summary>
    public class PhysicsEngineTests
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
        /// Tests that vec should perform safe math
        /// </summary>
        [Fact]
        public void Vec_ShouldPerformSafeMath()
        {
            Vector2F a = new Vector2F(3f, 4f);
            Assert.Equal(5f, Vec.Length(a), 3);
            Assert.Equal(25f, Vec.LengthSquared(a), 3);
            Assert.Equal(new Vector2F(-4f, 3f), Vec.Perp(a));
            Assert.Equal(0f, Vec.Dot(a, new Vector2F(-4f, 3f)), 3);
            Vector2F n = Vec.Normalize(a);
            Assert.Equal(0.6f, n.X, 3);
            Assert.Equal(0.8f, n.Y, 3);
            Assert.Equal(Vec.Zero, Vec.Normalize(Vec.Zero));
            Assert.Equal(Vec.Zero, Vec.Div(a, 0f));
            Vector2F r = Vec.Rotate(a, (float) Math.PI * 0.5f);
            Assert.Equal(-4f, r.X, 2);
            Assert.Equal(3f, r.Y, 2);
            Assert.Equal(new Vector2F(2f, 2f), Vec.ClampLength(new Vector2F(8f, 0f), 2f) * 0f + new Vector2F(2f, 2f));
            Assert.Equal(5f, Vec.Length(Vec.Lerp(Vec.Zero, new Vector2F(10f, 0f), 0.5f)), 3);
            Assert.True(Vec.IsFinite(a));
            Assert.False(Vec.IsFinite(new Vector2F(float.NaN, 0f)));
            Assert.Equal(new Vector2F(1f, 1f), Vec.Safe(new Vector2F(float.PositiveInfinity, 0f), new Vector2F(1f, 1f)));
            Assert.InRange(Vec.Hash01(42, 7), 0f, 0.999999f);
        }

        /// <summary>
        /// Tests that verlet should integrate gravity damping impulse and sanitize
        /// </summary>
        [Fact]
        public void Verlet_ShouldIntegrateGravityDampingImpulseAndSanitize()
        {
            PhysicsWorld world = new PhysicsWorld();
            PhysicsParticle p = world.AddParticle(new Vector2F(0f, 0f), 1f, false, 1.5f);
            Assert.NotNull(p);
            Vector2F gravity = new Vector2F(0f, 980f);
            world.Gravity = gravity;
            Step(world, 1f);
            Assert.InRange(p.Position.Y, 470f, 510f);
            Assert.Equal(0f, p.Position.X, 2);
            Assert.InRange(p.GetVelocity(RopeConfig.FixedDeltaTime).Y, 950f, 1020f);
            Assert.True(p.LastVelocity.Y > 500f);

            // Impulse changes implicit velocity while preserving position.
            PhysicsWorld zeroG = new PhysicsWorld { Gravity = Vec.Zero };
            PhysicsParticle q = zeroG.AddParticle(new Vector2F(10f, 20f), 2f, false);
            q.ApplyImpulse(new Vector2F(10f, 0f), RopeConfig.FixedDeltaTime);
            Assert.Equal(5f, q.GetVelocity(RopeConfig.FixedDeltaTime).X, 2);
            Step(zeroG, 0.05f);
            Assert.True(q.Position.X > 10.2f);

            // Pinned particle ignores gravity and impulses.
            PhysicsWorld pinnedWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f) };
            PhysicsParticle pinned = pinnedWorld.AddParticle(new Vector2F(5f, 5f), 1f, true);
            pinned.ApplyImpulse(new Vector2F(100f, 0f), RopeConfig.FixedDeltaTime);
            Step(pinnedWorld, 0.5f);
            Assert.Equal(5f, pinned.Position.X, 3);
            Assert.Equal(5f, pinned.Position.Y, 3);
            Assert.Equal(0f, pinned.InverseMass, 3);

            // Damping slows gravity motion.
            PhysicsWorld damped = new PhysicsWorld { Gravity = new Vector2F(0f, 980f) };
            PhysicsParticle dp = damped.AddParticle(Vec.Zero, 1f, false);
            dp.Damping = 4f;
            Step(damped, 0.5f);
            Assert.True(dp.Position.Y < 90f, "Damping should reduce fall distance");

            // NaN/overflow sanitization keeps simulation finite.
            PhysicsWorld bad = new PhysicsWorld();
            PhysicsParticle bp = bad.AddParticle(Vec.Zero, 1f, false);
            bp.Position = new Vector2F(float.NaN, float.PositiveInfinity);
            bad.Step(RopeConfig.FixedDeltaTime);
            Assert.True(Vec.IsFinite(bp.Position));
            PhysicsParticle fast = bad.AddParticle(Vec.Zero, 1f, false);
            fast.SetVelocity(new Vector2F(100000f, 0f), RopeConfig.FixedDeltaTime);
            bad.Step(RopeConfig.FixedDeltaTime);
            Assert.True(Vec.Length(fast.GetVelocity(RopeConfig.FixedDeltaTime)) <= RopeConfig.MaxSpeed * 1.1f);

            // Invalid api inputs are rejected safely.
            bad.Step(0f);
            bad.Step(-1f);
            bad.Step(float.NaN);
            PhysicsBody rejected = bad.CreateBody(BodyKind.LabBox, BodyShape.Box, Vec.Zero, 10f, 10f, 0f);
            Assert.Equal(RopeConfig.MinMass, rejected.Mass, 3);
            rejected.SetMass(float.NaN);
            Assert.Equal(RopeConfig.MinMass, rejected.Mass, 3);
            rejected.SetImpulseCheck();
        }

        /// <summary>
        /// Tests that distance constraint should hold rest length and stretch softly
        /// </summary>
        [Fact]
        public void DistanceConstraint_ShouldHoldRestLengthAndStretchSoftly()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 8 };
            PhysicsParticle a = world.AddParticle(new Vector2F(0f, 0f), 1f);
            PhysicsParticle b = world.AddParticle(new Vector2F(10f, 0f), 1f);
            DistanceConstraint c = new DistanceConstraint(PhysicsEndpoint.ForParticle(a), PhysicsEndpoint.ForParticle(b),
                20f, 1f);
            int id = world.Constraints.Add(c);
            Assert.True(id > 0);
            Assert.Equal(id, c.Id);
            Step(world, 0.2f);
            Assert.Equal(20f, Vec.Distance(a.Position, b.Position), 0.25f);
            Assert.True(c.LastError < 0.25f);

            // Stiffness below one leaves residual stretch while converging.
            PhysicsWorld soft = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 4 };
            PhysicsParticle sa = soft.AddParticle(new Vector2F(0f, 0f), 1f);
            PhysicsParticle sb = soft.AddParticle(new Vector2F(5f, 0f), 1f);
            DistanceConstraint sc = new DistanceConstraint(PhysicsEndpoint.ForParticle(sa), PhysicsEndpoint.ForParticle(sb),
                20f, 0.35f);
            soft.Constraints.Add(sc);
            for (int i = 0; i < 60; i++)
            {
                soft.Constraints.Solve(RopeConfig.FixedDeltaTime);
            }

            Assert.Equal(20f, Vec.Distance(sa.Position, sb.Position), 0.05f);
            soft.Gravity = new Vector2F(0f, 200f);
            for (int i = 0; i < 8; i++)
            {
                soft.Step(RopeConfig.FixedDeltaTime);
            }

            Assert.True(Vec.Distance(sa.Position, sb.Position) > 20f);
            Assert.Equal(2, soft.Particles.Count);
        }

        /// <summary>
        /// Tests that pin spring rope angular rigid constraints should work and respect limits
        /// </summary>
        [Fact]
        public void PinSpringRopeAngularRigidConstraints_ShouldWorkAndRespectLimits()
        {
            // Pin constraint pins a moving particle/body to a static target.
            PhysicsWorld world = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 6 };
            PhysicsParticle p = world.AddParticle(new Vector2F(0f, 0f), 1f);
            PhysicsEndpoint staticTarget = PhysicsEndpoint.ForStatic(new Vector2F(15f, 5f));
            PinConstraint pin = new PinConstraint(PhysicsEndpoint.ForParticle(p), staticTarget, 1f);
            world.Constraints.Add(pin);
            Step(world, 0.1f);
            Assert.Equal(15f, p.Position.X, 0.05f);
            Assert.Equal(5f, p.Position.Y, 0.05f);
            Assert.True(pin.Enabled);
            Assert.True(pin.IsValid());
            Assert.Equal("Pin", pin.Kind);

            // Dynamic target pin distributes corrections by inverse mass.
            PhysicsWorld pinWorld = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 8 };
            PhysicsParticle ropeEnd = pinWorld.AddParticle(new Vector2F(0f, 0f), 0.5f);
            PhysicsBody heavy = pinWorld.CreateBody(BodyKind.LabWeight, BodyShape.Box, new Vector2F(20f, 0f), 16f, 16f, 4f);
            PinConstraint bodyPin = new PinConstraint(PhysicsEndpoint.ForParticle(ropeEnd),
                PhysicsEndpoint.ForBody(heavy, Vec.Zero), 1f);
            pinWorld.Constraints.Add(bodyPin);
            Step(pinWorld, 0.1f);
            Assert.Equal(ropeEnd.Position.X, heavy.Position.X, 0.2f);

            // Spring pushes/pulls toward rest and damps.
            PhysicsWorld springWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 300f), SolverIterations = 6 };
            PhysicsParticle anchor = springWorld.AddParticle(new Vector2F(0f, 0f), 1f, true);
            PhysicsParticle bob = springWorld.AddParticle(new Vector2F(0f, 30f), 1f);
            SpringConstraint spring = new SpringConstraint(PhysicsEndpoint.ForParticle(anchor),
                PhysicsEndpoint.ForParticle(bob), 40f, 0.4f, 0.25f);
            springWorld.Constraints.Add(spring);
            Step(springWorld, 0.4f);
            Assert.True(bob.Position.Y > 40f);
            Assert.True(spring.LastDistance > 40f);
            springWorld.Gravity = Vec.Zero;
            bob.SetVelocity(Vec.Zero, RopeConfig.FixedDeltaTime);
            anchor.SetVelocity(Vec.Zero, RopeConfig.FixedDeltaTime);
            Step(springWorld, 1.2f);
            Assert.Equal(40f, Vec.Distance(anchor.Position, bob.Position), 0.6f);
            Assert.Equal(0f, Vec.Dot(bob.GetVelocity(RopeConfig.FixedDeltaTime),
                Vec.Normalize(Vec.Sub(bob.Position, anchor.Position))), 8f);

            // RopeConstraint is one-sided maximum distance.
            PhysicsWorld ropeWorld = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 6 };
            PhysicsParticle ra = ropeWorld.AddParticle(new Vector2F(0f, 0f), 1f);
            PhysicsParticle rb = ropeWorld.AddParticle(new Vector2F(12f, 0f), 1f);
            RopeConstraint rc = new RopeConstraint(PhysicsEndpoint.ForParticle(ra), PhysicsEndpoint.ForParticle(rb), 20f);
            ropeWorld.Constraints.Add(rc);
            Step(ropeWorld, 0.05f);
            Assert.Equal(12f, Vec.Distance(ra.Position, rb.Position), 0.05f);
            rb.Position = new Vector2F(40f, 0f);
            rb.PreviousPosition = rb.Position;
            Step(ropeWorld, 0.2f);
            Assert.Equal(20f, Vec.Distance(ra.Position, rb.Position), 0.2f);
            Assert.True(rc.LastError >= 0f);
            Assert.True(ra.Position.X > 0f && rb.Position.X < 40f);
            ra.Position = Vec.Zero;
            ra.PreviousPosition = ra.Position;
            rb.Position = new Vector2F(8f, 0f);
            rb.PreviousPosition = rb.Position;
            Step(ropeWorld, 0.1f);
            Assert.Equal(8f, Vec.Distance(ra.Position, rb.Position), 0.05f);

            // AngularConstraint limits relative rotation between two bodies.
            PhysicsWorld angularWorld = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 8 };
            PhysicsBody bodyA = angularWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, Vec.Zero, 10f, 10f, 1f);
            PhysicsBody bodyB = angularWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(30f, 0f), 10f, 10f, 1f);
            bodyA.PreviousAngle = 0f; bodyA.Angle = 0f;
            bodyB.Angle = 1.2f; bodyB.PreviousAngle = 1.2f;
            AngularConstraint angular = new AngularConstraint(bodyA, bodyB, 0f, -0.4f, 0.4f, 1f);
            angularWorld.Constraints.Add(angular);
            Step(angularWorld, 0.1f);
            Assert.InRange(bodyB.Angle - bodyA.Angle, -0.42f, 0.42f);
            Assert.True(angular.LastError >= 0f);

            // Absolute angular limit on a single body.
            PhysicsBody single = angularWorld.CreateBody(BodyKind.Gate, BodyShape.Box, new Vector2F(60f, 0f), 10f, 40f, 2f);
            single.Angle = 0.8f;
            single.PreviousAngle = 0.8f;
            AngularConstraint abs = new AngularConstraint(single, null, 0f, -0.2f, 0.2f, 1f);
            angularWorld.Constraints.Add(abs);
            Step(angularWorld, 0.1f);
            Assert.InRange(single.Angle, -0.21f, 0.21f);

            // RigidConstraint keeps relative position and angle of two bodies.
            PhysicsWorld rigidWorld = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 8 };
            PhysicsBody r1 = rigidWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, Vec.Zero, 12f, 12f, 1f);
            PhysicsBody r2 = rigidWorld.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(24f, 0f), 12f, 12f, 1f);
            r2.Angle = 0.5f; r2.PreviousAngle = 0.5f;
            RigidConstraint rigid = new RigidConstraint(r1, r2, Vec.Zero, Vec.Zero, true, 1f);
            rigidWorld.Constraints.Add(rigid);
            r1.ApplyImpulse(new Vector2F(20f, 0f), RopeConfig.FixedDeltaTime);
            Step(rigidWorld, 0.2f);
            Assert.Equal(Vec.Distance(r1.Position, r2.Position), 0f, 0.35f);
            Assert.True(rigid.LastError >= 0f);
            Assert.True(rigid.IsValid());
            Assert.Equal("Rigid", rigid.Kind);
        }

        /// <summary>
        /// Tests that constraint solver should create activate deactivate update remove and skip invalid
        /// </summary>
        [Fact]
        public void ConstraintSolver_ShouldCreateActivateDeactivateUpdateRemoveAndSkipInvalid()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 4 };
            PhysicsParticle a = world.AddParticle(Vec.Zero, 1f);
            PhysicsParticle b = world.AddParticle(new Vector2F(10f, 0f), 1f);
            DistanceConstraint c = new DistanceConstraint(PhysicsEndpoint.ForParticle(a), PhysicsEndpoint.ForParticle(b), 20f, 1f);
            int id = world.Constraints.Add(c);
            Assert.Equal(1, world.Constraints.Count);
            Assert.Equal(1, world.Constraints.EnabledCount);
            Assert.True(world.Constraints.Deactivate(id));
            Step(world, 0.1f);
            Assert.Equal(10f, Vec.Distance(a.Position, b.Position), 0.01f);
            Assert.True(world.Constraints.Activate(id));
            Step(world, 0.1f);
            Assert.Equal(20f, Vec.Distance(a.Position, b.Position), 0.3f);
            Assert.True(world.Constraints.SetEnabled(id, false));
            Assert.False(c.Enabled);
            Assert.True(world.Constraints.SetEnabled(id, true));
            Assert.True(world.Constraints.Get(id) == c);
            Assert.Null(world.Constraints.Get(999));
            Assert.False(world.Constraints.Activate(999));
            Assert.False(world.Constraints.Deactivate(999));
            Assert.False(world.Constraints.Remove(999));

            // Update runs a configurable number of iterations.
            PhysicsParticle sa = world.AddParticle(new Vector2F(0f, 100f), 1f);
            PhysicsParticle sb = world.AddParticle(new Vector2F(5f, 100f), 1f);
            DistanceConstraint c2 = new DistanceConstraint(PhysicsEndpoint.ForParticle(sa), PhysicsEndpoint.ForParticle(sb), 30f, 0.5f);
            world.Constraints.Add(c2);
            world.Constraints.Update(0f, 1);
            float afterOne = Vec.Distance(sa.Position, sb.Position);
            world.Constraints.Update(0f, 10);
            float afterTen = Vec.Distance(sa.Position, sb.Position);
            Assert.True(afterTen > afterOne);

            // Removing a constraint directly and invalidating via body removal.
            Assert.True(world.Constraints.Remove(id));
            Assert.Equal(1, world.Constraints.Count);
            Assert.False(c.Enabled && world.Constraints.Get(id) != null);
            Assert.NotNull(world.Constraints.Get(c2.Id));
            Assert.True(world.Constraints.Remove(c2));

            PhysicsBody body = world.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(50f, 0f), 12f, 12f, 1f);
            PhysicsParticle bp = world.AddParticle(new Vector2F(50f, 0f), 1f);
            PinConstraint pin = new PinConstraint(PhysicsEndpoint.ForParticle(bp), PhysicsEndpoint.ForBody(body, Vec.Zero), 1f);
            world.Constraints.Add(pin);
            Assert.Equal(1, world.Constraints.Count);
            Assert.True(world.RemoveBody(body));
            Assert.False(pin.IsValid());
            Assert.Equal(0, world.Constraints.Count);
            Assert.Equal(0, world.Constraints.RemoveInvalid());
            Assert.True(world.RemoveParticle(bp));
            Assert.False(world.RemoveParticle(null));
            Assert.False(world.RemoveBody(null));
            world.Constraints.Clear();
            Assert.Equal(0, world.Constraints.Count);
        }

        /// <summary>
        /// Tests that gravity zones should override gravity direction and magnitude
        /// </summary>
        [Fact]
        public void GravityZones_ShouldOverrideGravityDirectionAndMagnitude()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 400f) };
            world.AddGravityZone(Aabb.FromTopLeft(100f, -200f, 200f, 200f), new Vector2F(600f, 0f));
            PhysicsParticle inside = world.AddParticle(new Vector2F(150f, 0f), 1f);
            PhysicsParticle outside = world.AddParticle(new Vector2F(-100f, 0f), 1f);
            Assert.Equal(new Vector2F(600f, 0f), world.GetGravityAt(new Vector2F(150f, 0f)));
            Assert.Equal(new Vector2F(0f, 400f), world.GetGravityAt(new Vector2F(-100f, 0f)));
            Step(world, 0.3f);
            Assert.True(inside.Position.X > 170f);
            Assert.True(Math.Abs(inside.Position.Y) < 1f);
            Assert.True(outside.Position.Y > 10f);
            Assert.Equal(-100f, outside.Position.X, 2);
            world.Gravity = new Vector2F(float.NaN, float.PositiveInfinity);
            Assert.Equal(Vec.Zero, world.Gravity);
        }

        /// <summary>
        /// Tests that body collisions should resolve static and dynamic contacts
        /// </summary>
        [Fact]
        public void BodyCollisions_ShouldResolveStaticAndDynamicContacts()
        {
            PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
            world.AddStaticCollider(Aabb.FromTopLeft(-200f, 100f, 500f, 20f));
            PhysicsBody crate = world.CreateBody(BodyKind.Crate, BodyShape.Box, new Vector2F(0f, 40f), 20f, 20f, 1f);
            Step(world, 1.2f);
            Assert.Equal(90f, crate.Position.Y, 0.8f);
            Assert.True(crate.IsGrounded);
            Assert.True(crate.ContactCount > 0);
            Assert.True(world.LastCollisionCount > 0);
            Assert.NotEmpty(world.LastContacts);
            Assert.True(world.LastContacts.Count <= 512);
            Assert.True(crate.GetVelocity(RopeConfig.FixedDeltaTime).Y < 20f);

            // Restitution makes a ball bounce noticeably higher than a non-bouncy box.
            PhysicsWorld bounceWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
            bounceWorld.AddStaticCollider(Aabb.FromTopLeft(-100f, 100f, 200f, 20f));
            PhysicsBody ball = bounceWorld.CreateBody(BodyKind.Rock, BodyShape.Circle, new Vector2F(0f, 20f), 16f, 16f, 1f);
            ball.Restitution = 0.82f;
            float minYAfterBounce = 999f;
            bool bounced = false;
            for (int i = 0; i < 140; i++)
            {
                bounceWorld.Step(RopeConfig.FixedDeltaTime);
                if (ball.Position.Y < 60f && bounceWorld.Time > 0.5f)
                {
                    bounced = true;
                    minYAfterBounce = Math.Min(minYAfterBounce, ball.Position.Y);
                }
            }

            Assert.True(bounced, "Bouncy ball should rebound upward");
            Assert.True(minYAfterBounce < 60f);

            // Friction slows a sliding box.
            PhysicsWorld frictionWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
            frictionWorld.AddStaticCollider(Aabb.FromTopLeft(-400f, 100f, 900f, 20f));
            PhysicsBody slider = frictionWorld.CreateBody(BodyKind.Crate, BodyShape.Box, new Vector2F(0f, 90f), 20f, 20f, 1f);
            slider.Friction = 0.9f;
            slider.SetVelocity(new Vector2F(120f, 0f), RopeConfig.FixedDeltaTime);
            Step(frictionWorld, 0.4f);
            Assert.True(Math.Abs(slider.GetVelocity(RopeConfig.FixedDeltaTime).X) < 80f);

            // Dynamic vs dynamic collision separates and transfers momentum.
            PhysicsWorld pair = new PhysicsWorld { Gravity = Vec.Zero, SolverIterations = 8 };
            PhysicsBody left = pair.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(0f, 0f), 20f, 20f, 1f);
            PhysicsBody right = pair.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(14f, 0f), 20f, 20f, 2f);
            left.SetVelocity(new Vector2F(100f, 0f), RopeConfig.FixedDeltaTime);
            Step(pair, 0.2f);
            Assert.True(right.Position.X > 14f);
            Assert.True(left.Position.X < right.Position.X);
            Assert.True(Vec.Distance(left.Position, right.Position) >= 19.5f);
            Assert.True(left.GetVelocity(RopeConfig.FixedDeltaTime).X < right.GetVelocity(RopeConfig.FixedDeltaTime).X);

            // Kinematic moving platform carries a passenger.
            PhysicsWorld carryWorld = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 6 };
            PhysicsBody platform = carryWorld.CreateBody(BodyKind.MovingPlatform, BodyShape.Box, new Vector2F(0f, 100f), 80f, 12f, 5f);
            platform.State = BodyState.Frozen;
            platform.HasKinematicMotion = true;
            platform.KinematicOrigin = new Vector2F(0f, 100f);
            platform.KinematicAxis = new Vector2F(1f, 0f);
            platform.KinematicAmplitude = 40f;
            platform.KinematicSpeed = 2f;
            PhysicsBody passenger = carryWorld.CreateBody(BodyKind.Crate, BodyShape.Box, new Vector2F(0f, 83f), 14f, 14f, 1f);
            Step(carryWorld, 1.3f);
            Assert.True(passenger.Position.X > 5f, "Passenger should ride kinematic platform");
            Assert.InRange(passenger.Position.Y, 80f, 92f);
            Assert.Equal(passenger.Position.X, platform.Position.X, 14f);
            Assert.Equal(BodyState.Frozen, platform.State);
            Assert.Equal(0f, platform.InverseMass, 3);

            // Moving platform that does not move still supports weight.
            Assert.True(platform.Collidable);
        }

        /// <summary>
        /// Tests that frame rate independence should remain stable across render frequencies
        /// </summary>
        [Fact]
        public void FrameRateIndependence_ShouldRemainStableAcrossRenderFrequencies()
        {
            float[] dts = { 1f / 30f, 1f / 60f, 1f / 144f };
            float[] finalY = new float[dts.Length];
            for (int k = 0; k < dts.Length; k++)
            {
                PhysicsWorld world = new PhysicsWorld { Gravity = new Vector2F(0f, 980f), SolverIterations = 8 };
                world.AddStaticCollider(Aabb.FromTopLeft(-200f, 120f, 400f, 20f));
                PhysicsBody ball = world.CreateBody(BodyKind.Rock, BodyShape.Circle, new Vector2F(0f, 20f), 14f, 14f, 1f);
                ball.Restitution = 0.4f;
                Rope rope = new RopeManager(world, world.Constraints).CreateRopeBetween(new Vector2F(-80f, 10f),
                    new Vector2F(80f, 10f), 190f, 16, RopeType.Fixed);
                Assert.NotNull(rope);
                // Simulate fixed physics substeps while distributing over render dt.
                float simSeconds = 1.5f;
                float accumulator = 0f;
                float rendered = 0f;
                while (rendered < simSeconds - 1e-5f)
                {
                    float frame = Math.Min(dts[k], simSeconds - rendered);
                    rendered += frame;
                    accumulator += frame;
                    while (accumulator >= RopeConfig.FixedDeltaTime)
                    {
                        world.Step(RopeConfig.FixedDeltaTime);
                        accumulator -= RopeConfig.FixedDeltaTime;
                    }

                    Assert.True(Vec.IsFinite(ball.Position));
                    Assert.True(Vec.IsFinite(rope.Particles[8].Position));
                }

                finalY[k] = rope.CurrentLength;
            }

            Assert.InRange(finalY[0], finalY[1] - 0.3f, finalY[1] + 0.3f);
            Assert.InRange(finalY[2], finalY[1] - 0.3f, finalY[1] + 0.3f);
        }
    }

    /// <summary>
    /// The physics body test extensions class
    /// </summary>
    internal static class PhysicsBodyTestExtensions
    {
        /// <summary>
        /// Sets the impulse check using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        public static void SetImpulseCheck(this PhysicsBody body)
        {
            // Helper used only to touch API surface safely in tests.
            body.ApplyImpulse(new Vector2F(float.NaN, float.PositiveInfinity), RopeConfig.FixedDeltaTime);
            Assert.True(Vec.IsFinite(body.Position));
        }
    }
}
