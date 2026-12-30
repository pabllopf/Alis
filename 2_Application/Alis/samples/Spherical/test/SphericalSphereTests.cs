using System;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical sphere tests class
    /// </summary>
    public sealed class SphericalSphereTests
    {
        /// <summary>
        /// Tests that spheres all seven types have distinct physical properties and abilities
        /// </summary>
        [Fact]
        public void Spheres_AllSevenTypesHaveDistinctPhysicalPropertiesAndAbilities()
        {
            Assert.Equal(7, SphereCatalog.AllTypes.Length);
            SphereDef normal = SphereCatalog.Get(SphereType.Normal);
            SphereDef heavy = SphereCatalog.Get(SphereType.Heavy);
            SphereDef bouncy = SphereCatalog.Get(SphereType.Bouncy);
            SphereDef ice = SphereCatalog.Get(SphereType.Ice);
            SphereDef magnetic = SphereCatalog.Get(SphereType.Magnetic);
            SphereDef fire = SphereCatalog.Get(SphereType.Fire);
            SphereDef energy = SphereCatalog.Get(SphereType.Energy);
            Assert.True(heavy.Mass > normal.Mass * 3f);
            Assert.True(heavy.Acceleration < normal.Acceleration * 0.75f);
            Assert.True(heavy.HeavyPlate);
            Assert.True(bouncy.Restitution > normal.Restitution + 0.4f);
            Assert.True(ice.FrictionScale < normal.FrictionScale * 0.3f);
            Assert.True(magnetic.MagneticAbility);
            Assert.True(fire.MeltsIce);
            Assert.True(energy.ConductsEnergy);
            Assert.NotEqual(normal.Sprite, heavy.Sprite);
            Assert.False(string.IsNullOrEmpty(normal.Description));
            foreach (SphereType type in SphereCatalog.AllTypes)
            {
                SphereDef d = SphereCatalog.Get(type);
                Assert.True(d.Radius >= 16f && d.Radius <= 24f);
                Assert.True(d.Mass > 0.5f);
                Assert.True(d.Acceleration > 400f);
                Assert.True(d.JumpImpulse > 250f);
            }
        }

        /// <summary>
        /// Tests that sphere control acceleration jump inertia and rotation are physically linked
        /// </summary>
        [Fact]
        public void Sphere_ControlAccelerationJumpInertiaAndRotationArePhysicallyLinked()
        {
            // Normal ball accelerates, rotates and stops when no force is applied.
            SphericalGame g = TestSupport.Game(TestSupport.Flat());
            CharacterStateMarker(g);
            float startX = g.Runtime.Player.Body.X;
            float startAngle = g.Runtime.Player.RollAngle;
            TestSupport.StepGame(g, 0.8f, new SphericalInput { MoveX = 1f });
            Assert.True(g.Runtime.Player.Body.X > startX + 60f);
            Assert.True(g.Runtime.Player.RollAngle != startAngle);
            Assert.True(g.Runtime.Player.Body.VX > 50f);
            float movingAngle = g.Runtime.Player.RollAngle;
            TestSupport.StepGame(g, 2.5f, new SphericalInput());
            Assert.True(g.Runtime.Player.Body.VX < 30f);
            Assert.True(Math.Abs(g.Runtime.Player.RollVisualSpeed) < 0.6f);
            float stoppedAngle = g.Runtime.Player.RollAngle;
            TestSupport.StepGame(g, 0.5f, new SphericalInput());
            Assert.InRange(Math.Abs(g.Runtime.Player.RollAngle - stoppedAngle), 0f, 0.2f);

            // Heavy accelerates less than Normal; Ice slides farther than Normal once released.
            SphericalLevelDef flat = TestSupport.Flat(1280, 720);
            SphericalGame normalGame = TestSupport.Game(flat);
            SphericalGame heavyGame = TestSupport.Game(flat);
            heavyGame.Runtime.Player.SetType(SphereType.Heavy);
            heavyGame.StartLevel(LevelWithStartSphere(SphereType.Heavy));
            TestSupport.StepGame(normalGame, 0.6f, new SphericalInput { MoveX = 1f });
            TestSupport.StepGame(heavyGame, 0.6f, new SphericalInput { MoveX = 1f });
            Assert.True(normalGame.Runtime.Player.Body.X > heavyGame.Runtime.Player.Body.X + 15f);

            SphericalLevelDef iceFloor = TestSupport.Flat();
            iceFloor.Platforms.Clear();
            iceFloor.Box(640f, 675f, 1280f, 90f, MaterialType.Ice);
            SphericalGame normalIce = TestSupport.Game(iceFloor);
            SphericalGame iceIce = TestSupport.Game(LevelWithStartSphere(SphereType.Ice, MaterialType.Ice));
            normalIce.Runtime.Player.Body.VX = 260f;
            iceIce.Runtime.Player.Body.VX = 260f;
            TestSupport.StepGame(normalIce, 1.5f, new SphericalInput());
            TestSupport.StepGame(iceIce, 1.5f, new SphericalInput());
            Assert.True(iceIce.Runtime.Player.Body.X > normalIce.Runtime.Player.Body.X + 25f, $"Ice Ball should glide farther (ice {iceIce.Runtime.Player.Body.X}, normal {normalIce.Runtime.Player.Body.X}).");

            // Jump leaves the ground and variable hold reaches higher than a short tap.
            SphericalGame tap = TestSupport.Game(TestSupport.Flat());
            SphericalGame hold = TestSupport.Game(TestSupport.Flat());
            TestSupport.StepGame(tap, 0.1f, new SphericalInput { JumpPressed = true, JumpHeld = false });
            float tapMax = 720f;
            for (int i = 0; i < 50; i++) { TestSupport.StepGame(tap, 1f / 60f, new SphericalInput()); tapMax = Math.Min(tapMax, tap.Runtime.Player.Body.Y); }
            TestSupport.StepGame(hold, 0.1f, new SphericalInput { JumpPressed = true, JumpHeld = true });
            float holdMax = 720f;
            for (int i = 0; i < 50; i++) { TestSupport.StepGame(hold, 1f / 60f, new SphericalInput { JumpHeld = true }); holdMax = Math.Min(holdMax, hold.Runtime.Player.Body.Y); }
            Assert.True(tapMax < 590f, $"tapMax={tapMax}, jumps={tap.Runtime.Player.Jumps}, y={tap.Runtime.Player.Body.Y}, vy={tap.Runtime.Player.Body.VY}, ground={tap.Runtime.Player.Body.Grounded}");
            Assert.True(holdMax < tapMax - 4f, "Holding jump should reach higher.");
            Assert.True(tap.Runtime.Player.Jumps >= 1);
        }

        /// <summary>
        /// Characters the state marker using the specified g
        /// </summary>
        /// <param name="g">The </param>
        private static void CharacterStateMarker(SphericalGame g) { }

        /// <summary>
        /// Levels the with start sphere using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="ground">The ground</param>
        /// <returns>The </returns>
        private static SphericalLevelDef LevelWithStartSphere(SphereType type, MaterialType ground = MaterialType.Stone)
        {
            SphericalLevelDef l = TestSupport.Flat();
            l.Platforms.Clear();
            l.Box(640f, 675f, 1280f, 90f, ground);
            l.StartSphere = type; l.AllowedSpheres.Clear(); l.AllowedSpheres.Add(type);
            l.Start(100f, 598f, type);
            return l;
        }

        /// <summary>
        /// Tests that spheres bouncy reaches higher rebound and heavy pushes further than normal
        /// </summary>
        [Fact]
        public void Spheres_BouncyReachesHigherReboundAndHeavyPushesFurtherThanNormal()
        {
            SphericalLevelDef dropBase = TestSupport.Flat();
            dropBase.Platforms.Clear();
            dropBase.Box(640f, 675f, 1280f, 90f, MaterialType.Stone);
            dropBase.Start(400f, 400f, SphereType.Normal);
            SphericalGame normal = TestSupport.Game(dropBase);
            SphericalLevelDef bouncyLevel = LevelWithStartSphere(SphereType.Bouncy);
            bouncyLevel.Start(400f, 400f, SphereType.Bouncy);
            SphericalGame bouncy = TestSupport.Game(bouncyLevel);
            bool normalBounced = false, bouncyBounced = false;
            float normalPeak = float.MaxValue, bouncyPeak = float.MaxValue;
            for (int i = 0; i < 360; i++)
            {
                normal.Update(1f / 60f, new SphericalInput());
                bouncy.Update(1f / 60f, new SphericalInput());
                float ny = normal.Runtime.Player.Body.Y, by = bouncy.Runtime.Player.Body.Y;
                if (!normalBounced && normal.Runtime.Player.Body.VY < -20f) normalBounced = true;
                if (normalBounced) normalPeak = Math.Min(normalPeak, ny);
                if (!bouncyBounced && bouncy.Runtime.Player.Body.VY < -20f) bouncyBounced = true;
                if (bouncyBounced) bouncyPeak = Math.Min(bouncyPeak, by);
            }
            Assert.True(bouncyBounced && normalBounced);
            float normalRebound = 612f - normalPeak, bouncyRebound = 613f - bouncyPeak;
            Assert.True(bouncyRebound > normalRebound + 15f, $"Bouncy Ball should rebound noticeably higher (bouncy {bouncyRebound}, normal {normalRebound}).");

            // Pushing a crate: Heavy applies more displacement than Normal against friction.
            SphericalLevelDef push = TestSupport.Flat(1600f, 720f);
            push.Objects.Add(new DynamicObjectDef { Id = 1, Kind = DynamicObjectKind.Crate, X = 300f, Y = 600f, Width = 38f, Height = 38f, Material = MaterialType.Wood });
            SphericalGame n = TestSupport.Game(push);
            // Use standard start for Heavy at x=100 in a 1600 level.
            SphericalLevelDef heavyPush = TestSupport.Flat(1600f, 720f);
            heavyPush.Start(100f, 598f, SphereType.Heavy);
            heavyPush.Objects.Add(new DynamicObjectDef { Id = 1, Kind = DynamicObjectKind.Crate, X = 300f, Y = 600f, Width = 38f, Height = 38f, Material = MaterialType.Wood });
            SphericalGame h = TestSupport.Game(heavyPush);
            TestSupport.StepGame(n, 1.5f, new SphericalInput { MoveX = 1f });
            TestSupport.StepGame(h, 1.5f, new SphericalInput { MoveX = 1f });
            Assert.True(n.Runtime.Objects[0].Body.X > 300f);
            Assert.True(h.Runtime.Objects[0].Body.X > 300f);
            // Normal is faster over the same distance, but neither should get stuck or pass through the crate.
            Assert.True(h.Runtime.Objects[0].Body.X >= n.Runtime.Objects[0].Body.X, $"Heavy ball should push the crate at least as effectively (heavy crate {h.Runtime.Objects[0].Body.X}, normal crate {n.Runtime.Objects[0].Body.X}).");
            Assert.True(n.Runtime.Objects[0].Body.X < n.Runtime.Player.Body.X + 80f);
        }

        /// <summary>
        /// Tests that spheres magnetic attracts repels metal fire melts ice and energy phases barrier
        /// </summary>
        [Fact]
        public void Spheres_MagneticAttractsRepelsMetalFireMeltsIceAndEnergyPhasesBarrier()
        {
            // Magnetic attracts a metal box, then repels after toggling polarity.
            SphericalLevelDef magLevel = TestSupport.Flat(900f, 720f);
            magLevel.Start(100f, 598f, SphereType.Magnetic);
            magLevel.Objects.Add(new DynamicObjectDef { Id = 1, Kind = DynamicObjectKind.MetalBox, X = 260f, Y = 600f, Width = 38f, Height = 38f, Material = MaterialType.Metal, Magnetic = true });
            SphericalGame mag = TestSupport.Game(magLevel);
            TestSupport.StepGame(mag, 0.6f, new SphericalInput());
            float afterAttract = mag.Runtime.Objects[0].Body.X;
            Assert.True(afterAttract < 250f, $"Metal box should be pulled toward the Magnetic Ball, x={afterAttract}.");
            SphericalGame repel = TestSupport.Game(magLevel);
            TestSupport.StepGame(repel, 0.25f, new SphericalInput { InteractPressed = true });
            float afterRepel = repel.Runtime.Objects[0].Body.X;
            Assert.True(afterRepel > 262f, "Repel polarity should push the metal box away.");
            Assert.True(repel.Runtime.Player.MagnetPolarity < 0f);
            // Non-magnetic balls do not attract metal.
            SphericalLevelDef normalLevel = TestSupport.Flat(900f, 720f);
            normalLevel.Start(100f, 598f, SphereType.Normal);
            normalLevel.Objects.Add(new DynamicObjectDef { Id = 1, Kind = DynamicObjectKind.MetalBox, X = 260f, Y = 600f, Width = 38f, Height = 38f, Material = MaterialType.Metal, Magnetic = true });
            SphericalGame normal = TestSupport.Game(normalLevel);
            TestSupport.StepGame(normal, 0.6f, new SphericalInput());
            Assert.InRange(normal.Runtime.Objects[0].Body.X, 258f, 262f);

            // Fire Ball melts a meltable ice block and ignores fire.
            SphericalLevelDef fireLevel = TestSupport.Flat(900f, 720f);
            fireLevel.Start(80f, 598f, SphereType.Fire);
            fireLevel.IceBlock(250f, 590f, 42f, 80f, true, "opened", true);
            fireLevel.Goal(700f, 598f);
            SphericalGame fire = TestSupport.Game(fireLevel);
            TestSupport.StepGame(fire, 1.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(fire.Runtime.Platforms[1].Melted);
            Assert.True(fire.Runtime.ExternalSignals.ContainsKey("opened"));
            // Normal ball is blocked by the same ice block.
            SphericalLevelDef blockLevel = TestSupport.Flat(900f, 720f);
            blockLevel.Start(80f, 598f, SphereType.Normal);
            blockLevel.IceBlock(250f, 590f, 42f, 80f, true, "", false);
            SphericalGame blocked = TestSupport.Game(blockLevel);
            TestSupport.StepGame(blocked, 1.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(blocked.Runtime.Player.Body.X < 217f);

            // Energy Ball phases through a barrier and spends charge; Normal is blocked.
            SphericalLevelDef energyLevel = TestSupport.Flat(1100f, 720f);
            energyLevel.EnergyBarrier(330f, 570f, 28f, 120f);
            energyLevel.Start(100f, 598f, SphereType.Energy);
            SphericalGame energy = TestSupport.Game(energyLevel);
            TestSupport.StepGame(energy, 1.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(energy.Runtime.Player.Body.X > 380f, $"Energy Ball should phase through the barrier, x={energy.Runtime.Player.Body.X}, charge={energy.Runtime.Player.EnergyCharge}, phasing={energy.Runtime.Player.EnergyPhasing}, barriers={energy.Runtime.EnergyBarriers.Count}.");
            Assert.True(energy.Runtime.Player.EnergyCharge < 99f);
            SphericalLevelDef normalBarrier = TestSupport.Flat(1100f, 720f);
            normalBarrier.EnergyBarrier(330f, 570f, 28f, 120f);
            normalBarrier.Start(100f, 598f, SphereType.Normal);
            SphericalGame blockedByBarrier = TestSupport.Game(normalBarrier);
            TestSupport.StepGame(blockedByBarrier, 1.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(blockedByBarrier.Runtime.Player.Body.X < 300f);
        }

        /// <summary>
        /// Tests that spheres fire ball is immune to fire hazards while other balls are hurt and respawn
        /// </summary>
        [Fact]
        public void Spheres_FireBallIsImmuneToFireHazardsWhileOtherBallsAreHurtAndRespawn()
        {
            SphericalLevelDef level = TestSupport.Flat(1280f, 720f);
            level.Start(300f, 598f, SphereType.Fire, SphereType.Normal);
            level.Fire(300f, 600f, 80f, 40f);
            SphericalGame fire = TestSupport.Game(level);
            TestSupport.StepGame(fire, 0.5f, new SphericalInput());
            Assert.Equal(0, fire.Failures);
            Assert.Equal(PlayState.Playing, fire.State);
            SphericalGame normal = TestSupport.Game(level);
            normal.Runtime.Player.SetType(SphereType.Normal);
            TestSupport.StepGame(normal, 0.3f, new SphericalInput());
            Assert.True(normal.Failures >= 1);
            Assert.True(TestSupport.Dist(normal.Runtime.Player.Body.X, normal.Runtime.Player.Body.Y, level.StartX, level.StartY) < 45f);
        }
    }
}
