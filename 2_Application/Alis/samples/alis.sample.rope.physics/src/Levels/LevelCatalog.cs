// --------------------------------------------------------------------------
//  File:LevelCatalog.cs
//  Alis: ROPEBOUND - Physics Adventure - eight campaign puzzle levels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Builds the eight campaign level definitions in progressive difficulty order.</summary>
    public static class LevelCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly LevelDefinition[] Definitions = Build();

        /// <summary>Gets number of campaign levels.</summary>
        public static int Count => Definitions.Length;

        /// <summary>Gets all definitions.</summary>
        public static IReadOnlyList<LevelDefinition> All => Definitions;

        /// <summary>Gets a level definition by index.</summary>
        public static LevelDefinition Get(int index)
        {
            return index >= 0 && index < Definitions.Length ? Definitions[index] : null;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The level definition array</returns>
        private static LevelDefinition[] Build()
        {
            return new[]
            {
                BuildFirstRope(),
                BuildHeavyBox(),
                BuildPendulum(),
                BuildBridge(),
                BuildPulley(),
                BuildCounterweight(),
                BuildBrokenRope(),
                BuildFinalSwing()
            };
        }

        /// <summary>
        /// Builds the first rope
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildFirstRope()
        {
            return new LevelDefinition
            {
                Index = 0,
                Name = "THE FIRST ROPE",
                Subtitle = "FOREST CROSSING",
                Hint = "Jump and grab the hanging rope [E]. Swing with A/D, release with E or Space to cross.",
                Theme = LevelTheme.Forest,
                Puzzle = PuzzleKind.FirstRope,
                Width = 1040f,
                Height = 380f,
                Spawn = new Vector2F(90f, 258f),
                DeathY = 430f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 272f, 360f, 108f, PlatformStyle.Wood);
                    ctx.Platform(560f, 272f, 480f, 108f, PlatformStyle.Wood);
                    ctx.AddHazard(360f, 354f, 200f, 14f);
                    ctx.AddCheckpoint(90f, 258f);
                    ctx.AddCheckpoint(650f, 258f);
                    // Main hanging swing rope.
                    AnchorPoint mainAnchor = ctx.StaticAnchor(460f, 50f, "FIRST ROPE MOUNT");
                    ctx.Ropes.CreateHangingRope(mainAnchor, 185f, 14, RopeVisualStyle.Rope, name: "FIRST ROPE");
                    // Fixed slack rope on the far side as a visual/extra physics rope.
                    AnchorPoint fixedA = ctx.StaticAnchor(760f, 34f, "FIXED A");
                    AnchorPoint fixedB = ctx.StaticAnchor(900f, 64f, "FIXED B");
                    ctx.AddRope(RopeType.Fixed, fixedA, fixedB, 180f, 12, RopeVisualStyle.Rope, "SLACK ROPE");
                    // Light crate obstacle on the right platform.
                    ctx.Body(BodyKind.Crate, BodyShape.Box, 830f, 259f, 24f, 24f, 1.4f, "FOREST CRATE",
                        "crate", 0.65f, 0.08f, 0.15f);
                    ctx.SetGoal(930f, 212f, 42f, 60f);
                },
                PuzzleCheck = runtime => runtime.Completed
            };
        }

        /// <summary>
        /// Builds the heavy box
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildHeavyBox()
        {
            return new LevelDefinition
            {
                Index = 1,
                Name = "THE HEAVY BOX",
                Subtitle = "RUINED COURT",
                Hint = "Grab the loose rope end [E], walk left to drag the crate onto the pressure plate.",
                Theme = LevelTheme.Ruins,
                Puzzle = PuzzleKind.HeavyBox,
                Width = 1040f,
                Height = 380f,
                Spawn = new Vector2F(90f, 258f),
                DeathY = 430f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 280f, 1040f, 100f, PlatformStyle.Temple);
                    ctx.AddCheckpoint(90f, 258f);
                    ctx.AddCheckpoint(840f, 258f);
                    ctx.AddGate(1, "RUIN GATE", 700f, 200f, 30f, 80f, 0f, -92f, 3.2f);
                    ctx.Plate(1, 220f, 274f, 64f, 6f, 2.0f, 1);
                    PhysicsBody crate = ctx.Body(BodyKind.Crate, BodyShape.Box, 420f, 266f, 28f, 28f, 2.4f,
                        "HEAVY CRATE", "crate", 0.72f, 0.04f, 0.2f);
                    crate.Pushable = true;
                    ctx.Runtime.TrackBody("crate", crate);
                    AnchorPoint crateTie = ctx.RegisterAnchor(
                        AnchorPoint.CreateOnBody(crate, Vec.Zero, AnchorKind.Moving, 6f), "CRATE TIE");
                    ctx.Ropes.CreateRopeFromPosition(new Vector2F(270f, 269f), crateTie, 152f, 12,
                        RopeType.AttachedObject, RopeVisualStyle.Rope, mass: 0.35f, stiffness: 1f, elasticity: 0f,
                        damping: 0.4f, name: "DRAG ROPE");
                    ctx.Body(BodyKind.Barrel, BodyShape.Circle, 820f, 265f, 26f, 26f, 1.8f, "RUIN BARREL",
                        "barrel", 0.6f, 0.15f, 0.15f);
                    ctx.SetGoal(940f, 210f, 44f, 70f);
                },
                PuzzleCheck = runtime => runtime.Plates.Count > 0 && runtime.Plates[0].Activated
            };
        }

        /// <summary>
        /// Builds the pendulum
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildPendulum()
        {
            return new LevelDefinition
            {
                Index = 2,
                Name = "THE PENDULUM",
                Subtitle = "CRYSTAL CAVE",
                Hint = "The heavy pendulum can shatter the cracked barrier. Push it [E] or let it swing.",
                Theme = LevelTheme.Cave,
                Puzzle = PuzzleKind.Pendulum,
                Width = 1120f,
                Height = 380f,
                Spawn = new Vector2F(80f, 258f),
                DeathY = 440f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 280f, 1120f, 100f, PlatformStyle.Cave);
                    ctx.AddCheckpoint(80f, 258f);
                    ctx.AddCheckpoint(620f, 258f);
                    ctx.AddBreakable(1, 480f, 190f, 28f, 90f, 2.0f, 85f);
                    AnchorPoint pendulumAnchor = ctx.StaticAnchor(430f, 36f, "PENDULUM MOUNT");
                    ctx.SinglePendulum(pendulumAnchor, 190f, 3.0f, 14, RopeVisualStyle.Chain,
                        BodyShape.Circle, 26f, 26f, BodyKind.PendulumBob, -0.65f, 0.06f, "CRACKER PENDULUM");
                    ctx.HangingRope(780f, 30f, 150f, 12, RopeVisualStyle.Rope, "CAVE ROPE");
                    ctx.Body(BodyKind.Rock, BodyShape.Circle, 700f, 268f, 24f, 24f, 1.6f, "CAVE BOULDER",
                        "rock", 0.6f, 0.2f, 0.2f);
                    ctx.SetGoal(980f, 210f, 44f, 70f);
                },
                PuzzleCheck = runtime => runtime.Breakables.Count > 0 && runtime.Breakables[0].Broken
            };
        }

        /// <summary>
        /// Builds the bridge
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildBridge()
        {
            return new LevelDefinition
            {
                Index = 3,
                Name = "THE BRIDGE",
                Subtitle = "WINDY CLIFFS",
                Hint = "Cross the suspended plank bridge. It bends and swings under your weight.",
                Theme = LevelTheme.Cliff,
                Puzzle = PuzzleKind.Bridge,
                Width = 1120f,
                Height = 380f,
                Spawn = new Vector2F(80f, 248f),
                DeathY = 440f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 260f, 250f, 120f, PlatformStyle.Cliff);
                    ctx.Platform(870f, 260f, 250f, 120f, PlatformStyle.Cliff);
                    ctx.AddHazard(250f, 350f, 620f, 18f);
                    ctx.AddCheckpoint(80f, 248f);
                    ctx.AddCheckpoint(980f, 248f);
                    ctx.AddBridge(250f, 260f, 870f, 260f, 18, 0.88f, 0.38f, 80f, "SUSPENDED BRIDGE");
                    ctx.HangingRope(150f, 34f, 125f, 10, RopeVisualStyle.Rope, "CLIFF ROPE");
                    ctx.Body(BodyKind.Barrel, BodyShape.Circle, 190f, 247f, 26f, 26f, 1.8f, "WIND BARREL",
                        "barrel", 0.55f, 0.15f, 0.15f);
                    ctx.SetGoal(1020f, 198f, 42f, 62f);
                },
                PuzzleCheck = runtime => runtime.Bridges.Count > 0 && runtime.Bridges[0].MaxDeflection > 8f
            };
        }

        /// <summary>
        /// Builds the pulley
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildPulley()
        {
            return new LevelDefinition
            {
                Index = 4,
                Name = "THE PULLEY",
                Subtitle = "SUN TEMPLE LIFT",
                Hint = "Release the counterweight lock [E]. The heavier weight falls and the pulley lifts the platform.",
                Theme = LevelTheme.Temple,
                Puzzle = PuzzleKind.Pulley,
                Width = 1120f,
                Height = 420f,
                Spawn = new Vector2F(80f, 158f),
                DeathY = 450f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 170f, 320f, 230f, PlatformStyle.Temple);
                    ctx.Platform(580f, 160f, 540f, 240f, PlatformStyle.Temple);
                    ctx.Platform(330f, 350f, 60f, 30f, PlatformStyle.Temple);
                    ctx.AddCheckpoint(80f, 158f);
                    ctx.AddCheckpoint(700f, 148f);
                    ctx.HangingRope(170f, 24f, 110f, 10, RopeVisualStyle.Rope, "TEMPLE ROPE");
                    PhysicsBody lift = ctx.Body(BodyKind.Platform, BodyShape.Box, 460f, 340f, 140f, 12f, 2.2f,
                        "LIFT PLATFORM", "lift", 0.9f, 0f, 0.25f);
                    lift.Pushable = false;
                    ctx.Runtime.TrackBody("lift", lift);
                    PhysicsBody counter = ctx.Body(BodyKind.Counterweight, BodyShape.Box, 360f, 160f, 32f, 28f, 5.5f,
                        "COUNTERWEIGHT", "counterweight", 0.65f, 0.05f, 0.15f);
                    ctx.Runtime.TrackBody("counterweight", counter);
                    List<PhysicsEndpoint> path = new List<PhysicsEndpoint>
                    {
                        PhysicsEndpoint.ForBody(lift, new Vector2F(0f, -6f), "lift"),
                        PhysicsEndpoint.ForStatic(new Vector2F(460f, 50f), "wheel1"),
                        PhysicsEndpoint.ForStatic(new Vector2F(360f, 50f), "wheel2"),
                        PhysicsEndpoint.ForBody(counter, new Vector2F(0f, -14f), "counterweight")
                    };
                    ctx.AddPulley(path, -1f, "TEMPLE LIFT PULLEY");
                    AnchorPoint lockAnchor = ctx.InteractiveAnchor(290f, 142f, "COUNTERWEIGHT LOCK");
                    AnchorPoint lockBody = ctx.RegisterAnchor(
                        AnchorPoint.CreateOnBody(counter, new Vector2F(0f, -14f), AnchorKind.Moving, 6f),
                        "COUNTERWEIGHT TIE");
                    InteractiveRopeLink link = ctx.AddInteractiveLink(lockAnchor, lockBody, 71f, 6,
                        RopeType.AttachedObject, RopeVisualStyle.Rope, "LOCK ROPE");
                    Rope lockRope = ctx.Ropes.CreateRope(RopeType.AttachedObject, lockAnchor, lockBody, 71f, 6,
                        RopeVisualStyle.Rope, mass: 0.2f, stiffness: 1f, elasticity: 0f, damping: 0.3f,
                        name: "LOCK ROPE");
                    if (lockRope != null)
                    {
                        link.RopeId = lockRope.Id;
                        lockAnchor.LinkedRopeId = lockRope.Id;
                        lockBody.LinkedRopeId = lockRope.Id;
                        lockAnchor.IsActive = true;
                    }

                    ctx.SetGoal(980f, 90f, 44f, 70f);
                },
                PuzzleCheck = runtime =>
                {
                    PhysicsBody lift = runtime.GetTrackedBody("lift");
                    return lift != null && lift.Position.Y < 220f;
                }
            };
        }

        /// <summary>
        /// Builds the counterweight
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildCounterweight()
        {
            return new LevelDefinition
            {
                Index = 5,
                Name = "THE COUNTERWEIGHT",
                Subtitle = "ABANDONED MACHINE HALL",
                Hint = "Climb the steps and release the counterweight lock [E]. The falling weight raises the gate.",
                Theme = LevelTheme.Machine,
                Puzzle = PuzzleKind.Counterweight,
                Width = 1120f,
                Height = 420f,
                Spawn = new Vector2F(80f, 268f),
                DeathY = 440f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 280f, 1120f, 140f, PlatformStyle.Metal);
                    ctx.Platform(300f, 240f, 100f, 18f, PlatformStyle.Metal);
                    ctx.Platform(400f, 195f, 100f, 18f, PlatformStyle.Metal);
                    ctx.Platform(520f, 150f, 120f, 18f, PlatformStyle.Metal);
                    ctx.Platform(730f, 100f, 8f, 180f, PlatformStyle.Metal);
                    ctx.Platform(782f, 100f, 8f, 180f, PlatformStyle.Metal);
                    ctx.AddCheckpoint(80f, 268f);
                    ctx.AddCheckpoint(860f, 268f);
                    ctx.HangingRope(190f, 26f, 140f, 12, RopeVisualStyle.Rope, "FACTORY ROPE");
                    PhysicsBody gate = ctx.Body(BodyKind.Gate, BodyShape.Box, 760f, 235f, 40f, 90f, 4.5f,
                        "SLIDING GATE", "gate", 0.45f, 0f, 0.2f);
                    gate.Pushable = false;
                    ctx.Runtime.TrackBody("gate", gate);
                    ctx.Solver.Add(new AngularConstraint(gate, null, 0f, 0f, 0f, 1f)
                    {
                        Label = "gate rail"
                    });
                    PhysicsBody counter = ctx.Body(BodyKind.Counterweight, BodyShape.Box, 660f, 150f, 32f, 28f, 5.5f,
                        "GATE COUNTERWEIGHT", "counterweight", 0.65f, 0.05f, 0.15f);
                    ctx.Runtime.TrackBody("counterweight", counter);
                    List<PhysicsEndpoint> path = new List<PhysicsEndpoint>
                    {
                        PhysicsEndpoint.ForBody(gate, new Vector2F(0f, -45f), "gate"),
                        PhysicsEndpoint.ForStatic(new Vector2F(760f, 40f), "wheel1"),
                        PhysicsEndpoint.ForStatic(new Vector2F(660f, 40f), "wheel2"),
                        PhysicsEndpoint.ForBody(counter, new Vector2F(0f, -14f), "counterweight")
                    };
                    ctx.AddPulley(path, -1f, "GATE COUNTERWEIGHT PULLEY");
                    AnchorPoint lockAnchor = ctx.InteractiveAnchor(600f, 128f, "GATE WEIGHT LOCK");
                    AnchorPoint lockBody = ctx.RegisterAnchor(
                        AnchorPoint.CreateOnBody(counter, new Vector2F(0f, -14f), AnchorKind.Moving, 6f),
                        "WEIGHT TIE");
                    InteractiveRopeLink link = ctx.AddInteractiveLink(lockAnchor, lockBody, 61f, 6,
                        RopeType.AttachedObject, RopeVisualStyle.Chain, "LOCK CHAIN");
                    Rope lockRope = ctx.Ropes.CreateRope(RopeType.AttachedObject, lockAnchor, lockBody, 61f, 6,
                        RopeVisualStyle.Chain, mass: 0.2f, stiffness: 1f, elasticity: 0f, damping: 0.3f,
                        name: "LOCK CHAIN");
                    if (lockRope != null)
                    {
                        link.RopeId = lockRope.Id;
                        lockAnchor.LinkedRopeId = lockRope.Id;
                        lockBody.LinkedRopeId = lockRope.Id;
                        lockAnchor.IsActive = true;
                    }

                    ctx.SetGoal(1000f, 210f, 44f, 70f);
                },
                PuzzleCheck = runtime =>
                {
                    PhysicsBody gate = runtime.GetTrackedBody("gate");
                    return gate != null && gate.Position.Y < 180f;
                }
            };
        }

        /// <summary>
        /// Builds the broken rope
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildBrokenRope()
        {
            return new LevelDefinition
            {
                Index = 6,
                Name = "THE BROKEN ROPE",
                Subtitle = "ABANDONED FACTORY",
                Hint = "The old crossing is gone. Use the interactive anchor [E] to create a new rope route, then climb across.",
                Theme = LevelTheme.Factory,
                Puzzle = PuzzleKind.BrokenRope,
                Width = 1120f,
                Height = 400f,
                Spawn = new Vector2F(90f, 248f),
                DeathY = 430f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 260f, 300f, 140f, PlatformStyle.Metal);
                    ctx.Platform(760f, 260f, 360f, 140f, PlatformStyle.Metal);
                    ctx.AddHazard(300f, 360f, 460f, 20f);
                    ctx.AddCheckpoint(80f, 248f);
                    ctx.AddCheckpoint(850f, 248f);
                    ctx.HangingRope(280f, 36f, 60f, 6, RopeVisualStyle.Rope, "BROKEN ROPE STUB");
                    AnchorPoint source = ctx.InteractiveAnchor(250f, 224f, "ROPE ANCHOR");
                    AnchorPoint target = ctx.InteractiveAnchor(740f, 150f, "FAR ANCHOR");
                    ctx.AddInteractiveLink(source, target, 500f, 26, RopeType.Fixed, RopeVisualStyle.Rope,
                        "ALTERNATE ROPE");
                    ctx.Body(BodyKind.Crate, BodyShape.Box, 880f, 247f, 26f, 26f, 1.5f, "FACTORY CRATE",
                        "crate", 0.65f, 0.08f, 0.15f);
                    ctx.SetGoal(1000f, 190f, 44f, 70f);
                },
                PuzzleCheck = runtime => runtime.InteractiveLinks.Exists(l => l.RopeId > 0)
            };
        }

        /// <summary>
        /// Builds the final swing
        /// </summary>
        /// <returns>The level definition</returns>
        private static LevelDefinition BuildFinalSwing()
        {
            return new LevelDefinition
            {
                Index = 7,
                Name = "THE FINAL SWING",
                Subtitle = "TWILIGHT CANYON",
                Hint = "Combine swinging ropes, the pendulum, a moving platform and the final climb to reach the exit.",
                Theme = LevelTheme.Final,
                Puzzle = PuzzleKind.FinalSwing,
                Width = 1460f,
                Height = 420f,
                Spawn = new Vector2F(80f, 288f),
                DeathY = 450f,
                Build = ctx =>
                {
                    ctx.Platform(0f, 300f, 300f, 120f, PlatformStyle.Stone);
                    ctx.Platform(480f, 300f, 280f, 120f, PlatformStyle.Stone);
                    ctx.Platform(1040f, 300f, 160f, 120f, PlatformStyle.Stone);
                    ctx.Platform(1260f, 180f, 200f, 240f, PlatformStyle.Stone);
                    ctx.AddHazard(300f, 390f, 180f, 16f);
                    ctx.AddHazard(760f, 390f, 280f, 16f);
                    ctx.AddCheckpoint(80f, 288f);
                    ctx.AddCheckpoint(560f, 288f);
                    ctx.AddCheckpoint(1080f, 288f);
                    // Section 1: first swing rope.
                    AnchorPoint swingAnchor = ctx.StaticAnchor(390f, 70f, "CANYON ROPE MOUNT");
                    ctx.Ropes.CreateHangingRope(swingAnchor, 185f, 14, RopeVisualStyle.Rope, name: "CANYON SWING");
                    // Section 2: pendulum and breakable barrier.
                    ctx.AddBreakable(1, 700f, 210f, 28f, 90f, 2.0f, 85f);
                    AnchorPoint pendAnchor = ctx.StaticAnchor(650f, 50f, "FINAL PENDULUM MOUNT");
                    ctx.SinglePendulum(pendAnchor, 200f, 3.0f, 14, RopeVisualStyle.Chain,
                        BodyShape.Circle, 26f, 26f, BodyKind.PendulumBob, -0.65f, 0.06f, "FINAL PENDULUM");
                    // Section 3: kinematic moving platform with a moving-anchor rope.
                    PhysicsBody moving = ctx.Body(BodyKind.MovingPlatform, BodyShape.Box, 900f, 286f, 76f, 12f, 8f,
                        "MOVING PLATFORM", "movingPlatform", 0.9f, 0f, 0.1f);
                    moving.State = BodyState.Frozen;
                    moving.HasKinematicMotion = true;
                    moving.KinematicOrigin = new Vector2F(900f, 286f);
                    moving.KinematicAxis = new Vector2F(1f, 0f);
                    moving.KinematicAmplitude = 60f;
                    moving.KinematicSpeed = 1.4f;
                    moving.KinematicPhase = 0f;
                    moving.Pushable = false;
                    ctx.Runtime.TrackBody("movingPlatform", moving);
                    AnchorPoint movingAnchor = ctx.RegisterAnchor(
                        AnchorPoint.CreateOnBody(moving, new Vector2F(0f, -6f), AnchorKind.Moving, 7f),
                        "MOVING ROPE ANCHOR");
                    ctx.Ropes.CreateRope(RopeType.MovingAnchor, movingAnchor, null, 70f, 10, RopeVisualStyle.Rope,
                        name: "MOVING ROPE");
                    // Section 4: final climb rope to the high exit.
                    AnchorPoint finalAnchor = ctx.StaticAnchor(1230f, 100f, "EXIT ROPE MOUNT");
                    ctx.Ropes.CreateHangingRope(finalAnchor, 150f, 12, RopeVisualStyle.Rope, name: "EXIT CLIMB ROPE");
                    ctx.SetGoal(1360f, 110f, 44f, 70f);
                },
                PuzzleCheck = runtime => runtime.Breakables.Count > 0 && runtime.Breakables[0].Broken
            };
        }
    }
}
