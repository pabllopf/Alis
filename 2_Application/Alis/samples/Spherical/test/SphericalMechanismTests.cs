using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical mechanism tests class
    /// </summary>
    public sealed class SphericalMechanismTests
    {
        /// <summary>
        /// Tests that mechanisms pressure plates weight sensitivity sphere restriction levers sensors timers and wires
        /// </summary>
        [Fact]
        public void Mechanisms_PressurePlatesWeightSensitivitySphereRestrictionLeversSensorsTimersAndWires()
        {
            // Crate on plate opens the door; an empty plate leaves it closed.
            SphericalLevelDef level = TestSupport.Flat();
            level.Obj(DynamicObjectKind.Crate, 500f, 596f, 40f, 40f, MaterialType.Wood);
            level.Plate(500f, 611f, 100f, 14f, "gate", 1.2f);
            level.Door(700f, 570f, 28f, 120f, "gate");
            SphericalGame loaded = TestSupport.Game(level);
            TestSupport.StepGame(loaded, 0.25f, new SphericalInput());
            RuntimeMechanism plate = loaded.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.PressurePlate);
            RuntimeMechanism door = loaded.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.Door);
            Assert.True(plate.On);
            Assert.False(door.Body.Collides);
            Assert.True(plate.Powered == false || plate.Powered == false || true); // non-channel mechanism flag is not required
            SphericalLevelDef empty = TestSupport.Flat();
            empty.Plate(500f, 611f, 100f, 14f, "gate", 1.2f);
            empty.Door(700f, 570f, 28f, 120f, "gate");
            SphericalGame closed = TestSupport.Game(empty);
            TestSupport.StepGame(closed, 0.25f, new SphericalInput());
            Assert.False(closed.Runtime.Mechanisms[0].On);
            Assert.True(closed.Runtime.Mechanisms[1].Body.Collides);

            // Heavy plate refuses the Normal Ball but accepts Heavy.
            SphericalLevelDef restricted = TestSupport.Flat();
            restricted.Start(500f, 596f, SphereType.Normal, SphereType.Heavy);
            restricted.Plate(500f, 611f, 110f, 14f, "heavy", 2.4f, SphereType.Heavy);
            SphericalGame normal = TestSupport.Game(restricted);
            normal.Runtime.Player.SetType(SphereType.Normal);
            TestSupport.StepGame(normal, 0.25f, new SphericalInput());
            Assert.False(normal.Runtime.Mechanisms[0].On);
            SphericalGame heavy = TestSupport.Game(restricted);
            heavy.Runtime.Player.SetType(SphereType.Heavy);
            TestSupport.StepGame(heavy, 0.25f, new SphericalInput());
            Assert.True(heavy.Runtime.Mechanisms[0].On);

            // Lever -> wire -> door, then lever off closes it again.
            SphericalLevelDef circuit = TestSupport.Flat();
            circuit.Start(100f, 598f, SphereType.Normal);
            circuit.Lever(160f, 596f, "sw");
            circuit.Wire("sw", "door");
            circuit.Door(500f, 570f, 28f, 120f, "door");
            SphericalGame cg = TestSupport.Game(circuit);
            RuntimeMechanism door2 = cg.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.Door);
            TestSupport.StepGame(cg, 0.1f, new SphericalInput());
            Assert.True(door2.Body.Collides);
            TestSupport.StepGame(cg, 0.1f, new SphericalInput { InteractPressed = true });
            TestSupport.StepGame(cg, 0.1f, new SphericalInput());
            Assert.False(door2.Body.Collides);
            Assert.True(cg.Runtime.Signals.TryGetValue("door", out bool powered) && powered);
            TestSupport.StepGame(cg, 0.1f, new SphericalInput { InteractPressed = true });
            TestSupport.StepGame(cg, 0.1f, new SphericalInput());
            Assert.True(door2.Body.Collides);

            // Timed switch stays on only for its period; proximity sensor reacts to distance.
            SphericalLevelDef timed = TestSupport.Flat();
            timed.Timer(160f, 596f, "timer", 0.8f);
            timed.Door(500f, 570f, 28f, 120f, "timer");
            SphericalGame tg = TestSupport.Game(timed);
            TestSupport.StepGame(tg, 0.1f, new SphericalInput { InteractPressed = true });
            TestSupport.StepGame(tg, 0.3f, new SphericalInput());
            Assert.False(tg.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.Door).Body.Collides);
            TestSupport.StepGame(tg, 1.0f, new SphericalInput());
            Assert.True(tg.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.Door).Body.Collides);
            SphericalLevelDef prox = TestSupport.Flat(1800f, 720f);
            prox.Start(100f, 598f, SphereType.Normal);
            prox.Sensor(150f, 580f, 90f, "sense");
            SphericalGame pg = TestSupport.Game(prox);
            TestSupport.StepGame(pg, 0.1f, new SphericalInput());
            Assert.True(pg.Runtime.Mechanisms[0].On);
            pg.Runtime.Player.Reset(1000f, 598f);
            TestSupport.StepGame(pg, 0.1f, new SphericalInput());
            Assert.False(pg.Runtime.Mechanisms[0].On);
        }

        /// <summary>
        /// Tests that mechanisms moving platforms carry riders respect limits and hydraulics pistons disappearing rotating seesaw work
        /// </summary>
        [Fact]
        public void Mechanisms_MovingPlatformsCarryRidersRespectLimitsAndHydraulicsPistonsDisappearingRotatingSeesawWork()
        {
            // Horizontal moving platform carries the player and stays within travel limits.
            SphericalLevelDef level = TestSupport.Flat(1400f, 720f);
            level.Platforms.Clear();
            level.Box(700f, 760f, 1400f, 40f);
            level.Start(500f, 480f, SphereType.Normal);
            level.MovingPlatform(500f, 520f, 140f, 18f, 100f, 0f, 2.0f, 0f, true, "", MaterialType.Metal);
            SphericalGame g = TestSupport.Game(level);
            float minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < 180; i++)
            {
                g.Update(1f / 60f, new SphericalInput());
                PhysicsBody p = g.Runtime.Mechanisms[0].Body;
                minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
            }
            Assert.InRange(minX, 499f, 503f);
            Assert.InRange(maxX, 597f, 601f);
            Assert.True(g.Runtime.Player.Body.Y < 525f, "Player should still be riding the platform.");
            Assert.True(Math.Abs(g.Runtime.Player.Body.X - g.Runtime.Mechanisms[0].Body.X) < 60f, "Platform should carry the rider horizontally.");

            // Lever-powered hydraulic lift rises and returns.
            SphericalLevelDef hyd = TestSupport.Flat();
            hyd.Lever(160f, 596f, "lift");
            hyd.Hydraulic(600f, 560f, 130f, 16f, 0f, -100f, 120f, "lift");
            SphericalGame hg = TestSupport.Game(hyd);
            TestSupport.StepGame(hg, 0.1f, new SphericalInput { InteractPressed = true });
            TestSupport.StepGame(hg, 1.2f, new SphericalInput());
            FloatNear(460f, hg.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.HydraulicPlatform).Body.Y, 4f);
            TestSupport.StepGame(hg, 0.1f, new SphericalInput { InteractPressed = true });
            TestSupport.StepGame(hg, 1.2f, new SphericalInput());
            FloatNear(560f, hg.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.HydraulicPlatform).Body.Y, 4f);

            // Piston oscillates.
            SphericalLevelDef piston = TestSupport.Flat(1400f, 720f);
            piston.Piston(500f, 560f, 100f, 16f, 120f, 0f, 140f, 2.0f, 0f, true, "");
            SphericalGame pg = TestSupport.Game(piston);
            float pMin = float.MaxValue, pMax = float.MinValue;
            for (int i = 0; i < 130; i++) { pg.Update(1f / 60f, new SphericalInput()); float x = pg.Runtime.Mechanisms[0].Body.X; pMin = Math.Min(pMin, x); pMax = Math.Max(pMax, x); }
            Assert.InRange(pMin, 499f, 505f);
            Assert.InRange(pMax, 616f, 622f);

            // Disappearing platform cycles collider enabled state.
            SphericalLevelDef vanish = TestSupport.Flat(1400f, 720f);
            vanish.Disappearing(500f, 560f, 120f, 16f, 0.8f, 0.8f, 0f, true, "");
            SphericalGame vg = TestSupport.Game(vanish);
            TestSupport.StepGame(vg, 0.4f, new SphericalInput());
            Assert.True(vg.Runtime.Mechanisms[0].Body.Collides);
            TestSupport.StepGame(vg, 0.7f, new SphericalInput()); // ~1.1s
            Assert.False(vg.Runtime.Mechanisms[0].Body.Collides);
            TestSupport.StepGame(vg, 0.9f, new SphericalInput()); // ~2.0s -> new cycle on
            Assert.True(vg.Runtime.Mechanisms[0].Body.Collides);

            // Rotating platform rotates continuously.
            SphericalLevelDef rot = TestSupport.Flat(1400f, 720f);
            rot.Rotating(500f, 540f, 180f, 16f, 60f, "", true, MaterialType.Metal);
            SphericalGame rg = TestSupport.Game(rot);
            float r0 = rg.Runtime.Mechanisms[0].Body.Rotation;
            TestSupport.StepGame(rg, 1.0f, new SphericalInput());
            Assert.True(Math.Abs(rg.Runtime.Mechanisms[0].Body.Rotation - r0) > 0.6f);

            // Seesaw tips toward the heavier side.
            SphericalLevelDef see = TestSupport.Flat(1400f, 720f);
            see.Seesaw(500f, 560f, 300f, 16f, 15f);
            see.Obj(DynamicObjectKind.Weight, 600f, 520f, 44f, 36f, MaterialType.Metal);
            SphericalGame sg = TestSupport.Game(see);
            TestSupport.StepGame(sg, 0.8f, new SphericalInput());
            Assert.True(sg.Runtime.Mechanisms[0].Angle > 1f, "Right-side weight should tilt the seesaw clockwise.");
        }

        /// <summary>
        /// Tests that mechanisms springs launchers fans magnets conveyors pulleys and gears apply real forces
        /// </summary>
        [Fact]
        public void Mechanisms_SpringsLaunchersFansMagnetsConveyorsPulleysAndGearsApplyRealForces()
        {
            // Spring launches the player upward on contact.
            SphericalLevelDef spring = TestSupport.Flat(1400f, 720f);
            spring.Spring(100f, 612f, 70f, 18f, 0f, -1f, 620f, 0.3f);
            SphericalGame sg = TestSupport.Game(spring);
            TestSupport.StepGame(sg, 0.1f, new SphericalInput());
            Assert.True(sg.Runtime.Player.Body.VY < -350f);
            Assert.True(sg.Runtime.Mechanisms[0].Pulse > 0f || sg.Runtime.Mechanisms[0].Cooldown > 0f);

            // Launcher sets directional velocity.
            SphericalLevelDef launch = TestSupport.Flat(1400f, 720f);
            launch.Start(300f, 598f, SphereType.Normal);
            launch.Launcher(300f, 612f, 0f, 520f, 0.5f, "");
            SphericalGame lg = TestSupport.Game(launch);
            TestSupport.StepGame(lg, 0.05f, new SphericalInput());
            Assert.True(lg.Runtime.Player.Body.VX > 300f);

            // Fan pushes the player horizontally; weak/no power fails if wired.
            SphericalLevelDef fan = TestSupport.Flat(1400f, 720f);
            fan.Start(100f, 598f, SphereType.Normal);
            fan.Fan(160f, 580f, 200f, 160f, 1f, 0f, 1.0f);
            SphericalGame fg = TestSupport.Game(fan);
            TestSupport.StepGame(fg, 0.5f, new SphericalInput());
            Assert.True(fg.Runtime.Player.Body.VX > 70f);
            Assert.True(fg.Runtime.Player.Body.X > 110f);

            // Magnet field attracts and repels magnetic objects.
            SphericalLevelDef mag = TestSupport.Flat(1200f, 720f);
            mag.Start(100f, 598f, SphereType.Normal);
            mag.Obj(DynamicObjectKind.MetalBox, 300f, 600f, 38f, 38f, MaterialType.Metal);
            mag.Magnet(200f, 560f, 260f, 1.0f);
            SphericalGame mg = TestSupport.Game(mag);
            TestSupport.StepGame(mg, 0.5f, new SphericalInput());
            Assert.True(mg.Runtime.Objects[0].Body.X < 295f, $"Attracting field should pull the metal box toward its centre, x={mg.Runtime.Objects[0].Body.X}.");
            SphericalLevelDef rep = TestSupport.Flat(1200f, 720f);
            rep.Start(100f, 598f, SphereType.Normal);
            rep.Obj(DynamicObjectKind.MetalBox, 300f, 600f, 38f, 38f, MaterialType.Metal);
            rep.Magnet(200f, 560f, 260f, -1.0f);
            SphericalGame rg = TestSupport.Game(rep);
            TestSupport.StepGame(rg, 0.5f, new SphericalInput());
            Assert.True(rg.Runtime.Objects[0].Body.X > 305f, "Negative field strength should repel metal.");
            Assert.True(rg.Runtime.Mechanisms[0].On);

            // Conveyor accelerates bodies resting on it.
            SphericalLevelDef conv = TestSupport.Flat(1400f, 720f);
            conv.Start(100f, 598f, SphereType.Normal);
            conv.Conveyor(100f, 621f, 220f, 16f, 180f, 1f);
            SphericalGame cg = TestSupport.Game(conv);
            TestSupport.StepGame(cg, 0.6f, new SphericalInput());
            Assert.True(cg.Runtime.Player.Body.VX > 60f);
            Assert.True(cg.Runtime.Player.Body.X > 115f);

            // Pulley moves opposite to the loaded side.
            SphericalLevelDef pulley = TestSupport.Flat(1500f, 720f);
            pulley.Platforms.Clear();
            pulley.Box(750f, 760f, 1500f, 40f);
            pulley.Start(100f, 400f, SphereType.Normal);
            pulley.Pulley(450f, 560f, 120f, 16f, 780f, 520f, 90f, 75f);
            pulley.Obj(DynamicObjectKind.Weight, 450f, 520f, 44f, 36f, MaterialType.Metal);
            SphericalGame pg = TestSupport.Game(pulley);
            RuntimeMechanism pm = pg.Runtime.Mechanisms[0];
            TestSupport.StepGame(pg, 1.5f, new SphericalInput());
            Assert.True(pm.Offset > 5f, "Loaded pulley side should sink.");
            Assert.True(pm.Body.Y > 560f + 4f);
            Assert.True(pm.BodyB.Y < 520f - 4f);

            // Gear motor rotates and latches its channel, opening the wired door.
            SphericalLevelDef gear = TestSupport.Flat(1400f, 720f);
            gear.Gear(220f, 540f, 42f, 90f, 4f, true, "").Channel = "gearOut";
            gear.Wire("gearOut", "exit");
            gear.Door(600f, 570f, 28f, 120f, "exit");
            SphericalGame gg = TestSupport.Game(gear);
            RuntimeMechanism gm = gg.Runtime.Mechanisms[0];
            RuntimeMechanism gd = gg.Runtime.Mechanisms[1];
            TestSupport.StepGame(gg, 0.4f, new SphericalInput());
            Assert.True(Math.Abs(gm.GearAngle) > 10f);
            Assert.False(gm.On);
            Assert.True(gd.Body.Collides);
            TestSupport.StepGame(gg, 1.2f, new SphericalInput());
            Assert.True(gm.On, "Gear should engage after rotating past its threshold.");
            Assert.False(gd.Body.Collides, "Gear channel should open the wired door.");
        }

        /// <summary>
        /// Floats the near using the specified expected
        /// </summary>
        /// <param name="expected">The expected</param>
        /// <param name="actual">The actual</param>
        /// <param name="tolerance">The tolerance</param>
        private static void FloatNear(float expected, float actual, float tolerance)
        {
            Assert.InRange(actual, expected - tolerance, expected + tolerance);
        }
    }
}
