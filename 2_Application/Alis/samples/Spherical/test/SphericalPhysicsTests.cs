using System;
using System.Collections.Generic;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical physics tests class
    /// </summary>
    public sealed class SphericalPhysicsTests
    {
        /// <summary>
        /// Tests that physics gravity is configurable across normal low high zero inverted horizontal and custom zones
        /// </summary>
        [Fact]
        public void Physics_GravityIsConfigurableAcrossNormalLowHighZeroInvertedHorizontalAndCustomZones()
        {
            PhysicsWorld w = new PhysicsWorld();
            PhysicsBody body = w.AddCircle(100f, 100f, 12f, MaterialType.Stone, true);
            body.LinearDamping = 0f;
            body.VX = 0f; body.VY = 0f;
            TestSupport.StepWorld(w, 0.1f);
            Assert.True(body.VY > 100f);
            Assert.True(body.Y > 100f);
            float normalVy = body.VY;

            // Low, high, zero, inverted, right, left and custom zones.
            float[] expectedMultipliers = { 0.35f, 1.85f, 0f, -1f, 0f, 0f, 0f };
            GravityZoneMode[] modes = { GravityZoneMode.Low, GravityZoneMode.High, GravityZoneMode.Zero, GravityZoneMode.Inverted, GravityZoneMode.Right, GravityZoneMode.Left, GravityZoneMode.Custom };
            for (int i = 0; i < modes.Length; i++)
            {
                PhysicsWorld wz = new PhysicsWorld();
                GravityZone zone = wz.AddGravityZone(0f, 0f, 400f, 400f, modes[i], 0f, 0f, 1f, 5);
                if (modes[i] == GravityZoneMode.Custom) { zone.CustomX = 0f; zone.CustomY = 300f; }
                PhysicsBody b = wz.AddCircle(200f, 200f, 10f, MaterialType.Stone, true);
                b.LinearDamping = 0f;
                TestSupport.StepWorld(wz, 0.1f);
                if (modes[i] == GravityZoneMode.Zero) { Assert.Equal(0f, b.VY, 3); Assert.Equal(0f, b.VX, 3); }
                else if (modes[i] == GravityZoneMode.Right) { Assert.True(b.VX > 100f); Assert.Equal(0f, b.VY, 2); Assert.True(b.X > 200f); }
                else if (modes[i] == GravityZoneMode.Left) { Assert.True(b.VX < -100f); Assert.Equal(0f, b.VY, 2); Assert.True(b.X < 200f); }
                else if (modes[i] == GravityZoneMode.Custom) { Assert.True(b.VY > 25f); Assert.True(b.VY < normalVy * 0.5f); }
                else
                {
                    float ratio = b.VY / normalVy;
                    Assert.InRange(ratio, expectedMultipliers[i] - 0.05f, expectedMultipliers[i] + 0.05f);
                    if (modes[i] == GravityZoneMode.Inverted) Assert.True(b.Y < 200f);
                }
            }
            // Zone priority wins and gravity disabled bodies ignore zones.
            PhysicsWorld wp = new PhysicsWorld();
            wp.AddGravityZone(0f, 0f, 400f, 400f, GravityZoneMode.Low, 0f, 0f, 1f, 1);
            wp.AddGravityZone(100f, 100f, 200f, 200f, GravityZoneMode.High, 0f, 0f, 1f, 5);
            Assert.True(Math.Abs(wp.GravityFor(new PhysicsBody(), 200f, 200f).Y) > Math.Abs(wp.GravityFor(new PhysicsBody(), 50f, 50f).Y));
            PhysicsBody noGravity = wp.AddCircle(200f, 200f, 10f, MaterialType.Stone, true); noGravity.AffectedByGravity = false;
            TestSupport.StepWorld(wp, 0.1f);
            Assert.Equal(0f, noGravity.VY, 3);
        }

        /// <summary>
        /// Tests that physics friction and material properties change sliding and bouncing
        /// </summary>
        [Fact]
        public void Physics_FrictionAndMaterialPropertiesChangeSlidingAndBouncing()
        {
            MaterialDef stone = MaterialCatalog.Get(MaterialType.Stone);
            MaterialDef ice = MaterialCatalog.Get(MaterialType.Ice);
            MaterialDef rubber = MaterialCatalog.Get(MaterialType.Rubber);
            MaterialDef adhesive = MaterialCatalog.Get(MaterialType.Adhesive);
            MaterialDef sand = MaterialCatalog.Get(MaterialType.Sand);
            MaterialDef gel = MaterialCatalog.Get(MaterialType.Gel);
            Assert.True(ice.Friction < stone.Friction);
            Assert.True(adhesive.Friction > stone.Friction);
            Assert.True(rubber.Restitution > stone.Restitution);
            Assert.True(sand.RollingResistance > stone.RollingResistance);
            Assert.True(gel.Restitution > stone.Restitution && gel.Restitution < rubber.Restitution);
            Assert.True(MaterialCatalog.Get(MaterialType.Crystal).Breakable);
            Assert.True(MaterialCatalog.Get(MaterialType.Magnetic).Magnetic);

            float SlideOn(MaterialType ground)
            {
                PhysicsWorld w = new PhysicsWorld();
                w.AddBox(400f, 200f, 400f, 10f, ground, false);
                PhysicsBody b = w.AddCircle(100f, 178f, 18f, MaterialType.Stone, true);
                b.FrictionScale = 1f; b.RollingScale = 1f; b.VX = 300f; b.VY = 0f;
                TestSupport.StepWorld(w, 1.2f);
                return b.X;
            }
            float stoneX = SlideOn(MaterialType.Stone);
            float iceX = SlideOn(MaterialType.Ice);
            float adhesiveX = SlideOn(MaterialType.Adhesive);
            float sandX = SlideOn(MaterialType.Sand);
            Assert.True(iceX > stoneX + 20f, $"Ice should slide further than stone ({iceX} vs {stoneX}).");
            Assert.True(adhesiveX < stoneX - 20f, $"Adhesive should stop earlier than stone ({adhesiveX} vs {stoneX}).");
            Assert.True(sandX < stoneX);

            float BouncePeak(MaterialType ground, float restitutionScale)
            {
                PhysicsWorld w = new PhysicsWorld();
                w.AddBox(400f, 300f, 400f, 10f, ground, false);
                PhysicsBody b = w.AddCircle(200f, 200f, 18f, MaterialType.Stone, true);
                b.Restitution = restitutionScale; b.LinearDamping = 0f; b.GravityScale = 1f;
                float afterBounceMin = float.MaxValue; bool bounced = false;
                for (int i = 0; i < 400; i++)
                {
                    w.Step(SphericalConstants.FixedStep);
                    if (!bounced && b.VY < -20f) { bounced = true; afterBounceMin = b.Y; }
                    if (bounced) afterBounceMin = Math.Min(afterBounceMin, b.Y);
                }
                return 200f - (afterBounceMin == float.MaxValue ? 200f : afterBounceMin);
            }
            float bounceRubber = BouncePeak(MaterialType.Rubber, 0.92f);
            float bounceStone = BouncePeak(MaterialType.Stone, 0.05f);
            Assert.True(bounceRubber > bounceStone + 10f, "High restitution must produce a visibly higher rebound.");
        }

        /// <summary>
        /// Tests that physics high speed ball does not tunnel through walls and collides with rotated ramps
        /// </summary>
        [Fact]
        public void Physics_HighSpeedBallDoesNotTunnelThroughWallsAndCollidesWithRotatedRamps()
        {
            PhysicsWorld w = new PhysicsWorld();
            w.GravityY = 0f;
            PhysicsBody wall = w.AddBox(400f, 200f, 8f, 160f, MaterialType.Stone, false);
            PhysicsBody ball = w.AddCircle(100f, 200f, 18f, MaterialType.Metal, true);
            ball.LinearDamping = 0f; ball.VX = 1500f;
            int maxContacts = 0;
            for (int i = 0; i < 72; i++) { w.Step(SphericalConstants.FixedStep); maxContacts = Math.Max(maxContacts, w.LastContactCount); }
            Assert.True(ball.X < wall.X - wall.HalfWidth - ball.Radius + 1.5f, $"Ball tunnelled the wall: x={ball.X}");
            Assert.True(maxContacts > 0, "Ball should have collided with the wall during the simulation.");

            // A ball dropped onto a rotated ramp is deflected along the slope and rolls to the left/right.
            PhysicsWorld rr = new PhysicsWorld();
            rr.AddBox(400f, 400f, 220f, 12f, MaterialType.Wood, false, 0.32f);
            PhysicsBody rolling = rr.AddCircle(380f, 300f, 18f, MaterialType.Stone, true);
            TestSupport.StepWorld(rr, 0.6f);
            Assert.True(rolling.Grounded);
            Assert.True(Math.Abs(rolling.X - 380f) > 15f, "A ball resting on a slope should roll down it.");
            float lx = rolling.X - 400f, ly = rolling.Y - 400f;
            float localY = -lx * (float)Math.Sin(0.32f) + ly * (float)Math.Cos(0.32f);
            Assert.True(localY < -20f, "The ball should rest on the upper face of the ramp, localY=" + localY);
        }

        /// <summary>
        /// Tests that physics pushing objects respects mass and boxes can stack and be thrown
        /// </summary>
        [Fact]
        public void Physics_PushingObjectsRespectsMassAndBoxesCanStackAndBeThrown()
        {
            float PushResult(float boxMass)
            {
                PhysicsWorld w = new PhysicsWorld { GravityY = 0f };
                PhysicsBody pusher = w.AddCircle(100f, 200f, 18f, MaterialType.Metal, true);
                pusher.Mass = 1f; pusher.SetMass(1f); pusher.VX = 320f; pusher.LinearDamping = 0f;
                PhysicsBody box = w.AddBox(180f, 200f, 20f, 20f, MaterialType.Wood, true);
                box.Mass = boxMass; box.SetMass(boxMass); box.LinearDamping = 0f; box.Friction = 0.2f;
                TestSupport.StepWorld(w, 0.45f);
                return box.VX;
            }
            float lightSpeed = PushResult(1.2f);
            float heavySpeed = PushResult(6.0f);
            Assert.True(lightSpeed > 20f);
            Assert.True(lightSpeed > heavySpeed * 1.8f, $"Heavy objects must resist pushing ({lightSpeed} vs {heavySpeed}).");

            // Stacked boxes settle without sinking through each other.
            PhysicsWorld stack = new PhysicsWorld();
            stack.AddBox(300f, 400f, 300f, 20f, MaterialType.Metal, false);
            PhysicsBody bottom = stack.AddBox(300f, 330f, 24f, 24f, MaterialType.Wood, true);
            PhysicsBody top = stack.AddBox(300f, 250f, 24f, 24f, MaterialType.Wood, true);
            TestSupport.StepWorld(stack, 1.5f);
            Assert.True(bottom.Y > top.Y);
            Assert.True(bottom.Y - top.Y >= 43f, "Boxes should stack without overlapping deeply.");
            Assert.True(bottom.Y < 380f && top.Y > 220f);
        }

        /// <summary>
        /// Tests that physics ropes limit distance and simulation is deterministic across frame rates
        /// </summary>
        [Fact]
        public void Physics_RopesLimitDistanceAndSimulationIsDeterministicAcrossFrameRates()
        {
            PhysicsWorld rw = new PhysicsWorld { GravityY = 0f };
            PhysicsBody a = rw.AddCircle(100f, 100f, 12f, MaterialType.Metal, true); a.VX = 40f;
            PhysicsBody b = rw.AddCircle(260f, 100f, 12f, MaterialType.Wood, true); b.VX = 300f;
            RopeLink rope = rw.AddRope(a, b, 120f);
            TestSupport.StepWorld(rw, 1f);
            float dist = TestSupport.Dist(a.X, a.Y, b.X, b.Y);
            Assert.True(dist <= 120f + 4f, "Rope should cap maximum separation, was " + dist);
            Assert.True(rope.Stiffness > 0f);

            SphericalLevelDef level = TestSupport.Flat(1500, 720);
            level.Objects.Add(new DynamicObjectDef { Id = 1, Kind = DynamicObjectKind.Crate, X = 380f, Y = 590f, Width = 38f, Height = 38f, Material = MaterialType.Wood });
            level.Mechanisms.Add(new MechanismDef { Id = 1, Kind = MechanismKind.MovingPlatform, X = 620f, Y = 520f, Width = 140f, Height = 18f, MoveX = 0, MoveY = 80f, Period = 4f, Auto = true, Material = MaterialType.Metal });
            float Sim(float fps)
            {
                SphericalGame g = TestSupport.Game(level);
                SphericalInput input = new SphericalInput { MoveX = 1f, JumpPressed = true, JumpHeld = true };
                TestSupport.StepGame(g, 1.5f, input, fps);
                return g.Runtime.Player.Body.X;
            }
            float x30 = Sim(30f);
            float x60 = Sim(60f);
            float x120 = Sim(120f);
            Assert.InRange(Math.Abs(x30 - x60), 0f, 3.5f);
            Assert.InRange(Math.Abs(x60 - x120), 0f, 2.5f);
            Assert.True(x30 > 200f && x30 < 580f, $"x30={x30} x60={x60} x120={x120}");
            // Exact fixed-step determinism for identical inputs.
            float deterministic(float fps)
            {
                SphericalGame g = TestSupport.Game(level);
                SphericalInput input = new SphericalInput { MoveX = 1f };
                TestSupport.StepGame(g, 1.0f, input, fps);
                return g.Runtime.Player.Body.X;
            }
            Assert.Equal(deterministic(60f), deterministic(60f), 4);
        }
    }
}
