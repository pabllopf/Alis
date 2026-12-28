// --------------------------------------------------------------------------
//  File:LevelLoader.cs
//  Alis: ROPEBOUND - Physics Adventure - level builder helpers and loader
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Builder helper passed to level definitions to populate a physics world and runtime.</summary>
    public sealed class LevelBuildContext
    {
        /// <summary>Initializes a build context.</summary>
        public LevelBuildContext(PhysicsWorld world, ConstraintSolver solver, RopeManager ropes, LevelRuntime runtime)
        {
            World = world;
            Solver = solver;
            Ropes = ropes;
            Runtime = runtime;
        }

        /// <summary>Gets physics world.</summary>
        public PhysicsWorld World { get; }

        /// <summary>Gets constraint solver.</summary>
        public ConstraintSolver Solver { get; }

        /// <summary>Gets rope manager.</summary>
        public RopeManager Ropes { get; }

        /// <summary>Gets runtime being populated.</summary>
        public LevelRuntime Runtime { get; }

        /// <summary>Gets next anchor id.</summary>
        public int NextAnchorId { get; private set; } = 1;

        /// <summary>Gets next pendulum id.</summary>
        public int NextPendulumId { get; private set; } = 1;

        /// <summary>Gets next pulley id.</summary>
        public int NextPulleyId { get; private set; } = 1;

        /// <summary>Gets next bridge id.</summary>
        public int NextBridgeId { get; private set; } = 1;

        /// <summary>Gets next checkpoint id.</summary>
        public int NextCheckpointId { get; private set; } = 1;

        /// <summary>Registers an anchor for rendering/debug and assigns id/label.</summary>
        public AnchorPoint RegisterAnchor(AnchorPoint anchor, string label = null)
        {
            if (anchor == null)
            {
                return null;
            }

            if (anchor.Id <= 0)
            {
                anchor.Id = NextAnchorId++;
            }

            if (!string.IsNullOrEmpty(label))
            {
                anchor.Label = label;
            }

            if (!Runtime.Anchors.Contains(anchor))
            {
                Runtime.Anchors.Add(anchor);
            }

            return anchor;
        }

        /// <summary>Creates and registers a static anchor.</summary>
        public AnchorPoint StaticAnchor(float x, float y, string label = null,
            AnchorKind kind = AnchorKind.Static)
        {
            return RegisterAnchor(AnchorPoint.CreateStatic(new Vector2F(x, y), kind), label);
        }

        /// <summary>Creates and registers a destructible anchor.</summary>
        public AnchorPoint DestructibleAnchor(float x, float y, float health = 1f, float tensionLimit = 999999f,
            string label = "WEAK ANCHOR")
        {
            return RegisterAnchor(AnchorPoint.CreateDestructible(new Vector2F(x, y), health, tensionLimit), label);
        }

        /// <summary>Creates and registers an interactively linked anchor pair.</summary>
        public AnchorPoint InteractiveAnchor(float x, float y, string label = "ROPE ANCHOR")
        {
            return RegisterAnchor(AnchorPoint.CreateInteractive(new Vector2F(x, y), 0, 11f), label);
        }

        /// <summary>Adds a static platform collider.</summary>
        public StaticCollider Platform(float x, float y, float width, float height,
            PlatformStyle style = PlatformStyle.Stone)
        {
            return World.AddStaticCollider(Aabb.FromTopLeft(x, y, width, height), style: style);
        }

        /// <summary>Creates/configures a dynamic body.</summary>
        public PhysicsBody Body(BodyKind kind, BodyShape shape, float x, float y, float width, float height,
            float mass, string name = null, string tag = null, float friction = 0.65f, float restitution = 0.08f,
            float damping = 0.12f)
        {
            PhysicsBody body = World.CreateBody(kind, shape, new Vector2F(x, y), width, height, mass);
            if (body == null)
            {
                return null;
            }

            body.Name = name ?? string.Empty;
            body.Tag = tag ?? string.Empty;
            body.Friction = friction;
            body.Restitution = restitution;
            body.LinearDamping = damping;
            body.AngularDamping = Math.Max(0.15f, damping * 2f);
            return body;
        }

        /// <summary>Creates a fixed or hanging rope.</summary>
        public Rope AddRope(RopeType type, AnchorPoint startAnchor, AnchorPoint endAnchor, float length,
            int segments, RopeVisualStyle style = RopeVisualStyle.Rope, string name = "")
        {
            RegisterAnchor(startAnchor);
            RegisterAnchor(endAnchor);
            return Ropes.CreateRope(type, startAnchor, endAnchor, length, segments, style, name: name);
        }

        /// <summary>Creates a hanging rope at a new anchor.</summary>
        public Rope HangingRope(float x, float y, float length, int segments,
            RopeVisualStyle style = RopeVisualStyle.Rope, string label = "HANGING ROPE")
        {
            AnchorPoint anchor = StaticAnchor(x, y, label + " MOUNT");
            return Ropes.CreateHangingRope(anchor, length, segments, style, name: label);
        }

        /// <summary>Adds a preconfigured pendulum and registers its anchor.</summary>
        public Pendulum AddPendulum(Pendulum pendulum)
        {
            if (pendulum != null)
            {
                RegisterAnchor(pendulum.Anchor);
                Runtime.Pendulums.Add(pendulum);
            }

            return pendulum;
        }

        /// <summary>Creates a single pendulum with a static mount and registers it.</summary>
        public Pendulum SinglePendulum(AnchorPoint anchor, float length, float bobMass, int segments,
            RopeVisualStyle style = RopeVisualStyle.Chain, BodyShape shape = BodyShape.Circle, float width = 20f,
            float height = 20f, BodyKind bobKind = BodyKind.PendulumBob, float initialAngle = 0f,
            float damping = 0.12f, string name = "PENDULUM")
        {
            RegisterAnchor(anchor);
            int id = NextPendulumId++;
            Pendulum pendulum = Pendulum.CreateSingle(World, Ropes, id, anchor, length, bobMass, segments, style,
                shape, width, height, bobKind, initialAngle, damping, name);
            return AddPendulum(pendulum);
        }

        /// <summary>Creates a single pendulum with a new static mount at coordinates.</summary>
        public Pendulum SinglePendulumAt(float x, float y, float length, float bobMass, int segments,
            RopeVisualStyle style = RopeVisualStyle.Chain, BodyShape shape = BodyShape.Circle, float width = 20f,
            float height = 20f, BodyKind bobKind = BodyKind.PendulumBob, float initialAngle = 0f,
            float damping = 0.12f, string name = "PENDULUM")
        {
            AnchorPoint anchor = StaticAnchor(x, y, name + " MOUNT");
            return SinglePendulum(anchor, length, bobMass, segments, style, shape, width, height, bobKind,
                initialAngle, damping, name);
        }

        /// <summary>Creates a double pendulum and registers it.</summary>
        public Pendulum DoublePendulum(AnchorPoint anchor, float length1, float length2, float mass1, float mass2,
            int segments1 = 8, int segments2 = 8, float size1 = 16f, float size2 = 18f,
            RopeVisualStyle style = RopeVisualStyle.Chain, float initialAngle = 0f, float damping = 0.12f,
            string name = "DOUBLE PENDULUM")
        {
            RegisterAnchor(anchor);
            int id = NextPendulumId++;
            Pendulum pendulum = Pendulum.CreateDouble(World, Ropes, id, anchor, length1, length2, mass1, mass2,
                segments1, segments2, size1, size2, style, initialAngle, damping, name);
            return AddPendulum(pendulum);
        }

        /// <summary>Creates a fixed single-sheave pulley between two bodies.</summary>
        public Pulley AddFixedPulley(Vector2F wheelPosition, PhysicsBody bodyA, Vector2F localAnchorA,
            PhysicsBody bodyB, Vector2F localAnchorB, string name = "PULLEY")
        {
            int id = NextPulleyId++;
            Pulley pulley = Pulley.CreateFixed(id, Solver, wheelPosition, bodyA, localAnchorA, bodyB, localAnchorB,
                -1f, 1f, name);
            Runtime.Pulleys.Add(pulley);
            return pulley;
        }

        /// <summary>Adds a pulley with an arbitrary endpoint path.</summary>
        public Pulley AddPulley(IReadOnlyList<PhysicsEndpoint> points, float totalLength = -1f,
            string name = "PULLEY")
        {
            int id = NextPulleyId++;
            Pulley pulley = Pulley.Create(id, Solver, points, totalLength, 1f, name);
            Runtime.Pulleys.Add(pulley);
            return pulley;
        }

        /// <summary>Creates a suspended bridge between world points.</summary>
        public Bridge AddBridge(float leftX, float leftY, float rightX, float rightY, int segments,
            float stiffness = 0.9f, float damping = 0.35f, float maxWeight = 120f, string name = "BRIDGE")
        {
            int id = NextBridgeId++;
            Bridge bridge = Bridge.CreateAt(World, Solver, id, new Vector2F(leftX, leftY), new Vector2F(rightX, rightY),
                segments, 5f, 0.32f, stiffness, damping, maxWeight, name);
            if (bridge != null)
            {
                RegisterAnchor(bridge.LeftAnchor, name + " LEFT");
                RegisterAnchor(bridge.RightAnchor, name + " RIGHT");
                Runtime.Bridges.Add(bridge);
            }

            return bridge;
        }

        /// <summary>Adds a pressure plate.</summary>
        public PressurePlate Plate(int id, float x, float y, float width, float height, float requiredMass,
            int targetGateId)
        {
            PressurePlate plate = new PressurePlate(id, Aabb.FromTopLeft(x, y, width, height), requiredMass,
                targetGateId);
            Runtime.Plates.Add(plate);
            return plate;
        }

        /// <summary>Adds a triggered sliding gate with its own static collider.</summary>
        public Gate AddGate(int id, string name, float x, float y, float width, float height, float openDx,
            float openDy, float speed = 3.2f)
        {
            Aabb bounds = Aabb.FromTopLeft(x, y, width, height);
            StaticCollider collider = World.AddStaticCollider(bounds, "gate:" + id, PlatformStyle.Metal);
            Gate gate = new Gate(id, name, bounds, new Vector2F(openDx, openDy), collider, speed);
            Runtime.Gates.Add(gate);
            return gate;
        }

        /// <summary>Adds a breakable barrier with a static collider.</summary>
        public BreakableBarrier AddBreakable(int id, float x, float y, float width, float height, float minMass = 2f,
            float requiredSpeed = 90f)
        {
            Aabb bounds = Aabb.FromTopLeft(x, y, width, height);
            StaticCollider collider = World.AddStaticCollider(bounds, "breakable:" + id, PlatformStyle.Stone);
            collider.IsBreakable = true;
            BreakableBarrier barrier = new BreakableBarrier(id, bounds, collider, requiredSpeed, minMass);
            Runtime.Breakables.Add(barrier);
            return barrier;
        }

        /// <summary>Adds a checkpoint.</summary>
        public Checkpoint AddCheckpoint(float x, float y, float radius = 18f)
        {
            Checkpoint checkpoint = new Checkpoint(NextCheckpointId++, new Vector2F(x, y), radius);
            Runtime.Checkpoints.Add(checkpoint);
            return checkpoint;
        }

        /// <summary>Adds a lethal hazard zone.</summary>
        public HazardZone AddHazard(float x, float y, float width, float height, string name = "SPIKES")
        {
            HazardZone hazard = new HazardZone(Aabb.FromTopLeft(x, y, width, height), name);
            Runtime.Hazards.Add(hazard);
            return hazard;
        }

        /// <summary>Sets the level goal/exit region.</summary>
        public Goal SetGoal(float x, float y, float width, float height)
        {
            Runtime.Goal = new Goal(Aabb.FromTopLeft(x, y, width, height));
            return Runtime.Goal;
        }

        /// <summary>Registers an interactive anchor pair.</summary>
        public InteractiveRopeLink AddInteractiveLink(AnchorPoint anchorA, AnchorPoint anchorB, float length,
            int segments, RopeType type = RopeType.Fixed, RopeVisualStyle style = RopeVisualStyle.Rope,
            string name = "NEW ROPE")
        {
            RegisterAnchor(anchorA);
            RegisterAnchor(anchorB);
            if (anchorA.PartnerId <= 0)
            {
                anchorA.PartnerId = anchorB.Id;
            }

            if (anchorB.PartnerId <= 0)
            {
                anchorB.PartnerId = anchorA.Id;
            }

            InteractiveRopeLink link = new InteractiveRopeLink
            {
                AnchorA = anchorA,
                AnchorB = anchorB,
                Length = length,
                Segments = segments,
                Type = type,
                Style = style,
                Name = name
            };
            Runtime.InteractiveLinks.Add(link);
            return link;
        }
    }

    /// <summary>Loads a level definition into a clean physics world and returns runtime references.</summary>
    public static class LevelLoader
    {
        /// <summary>Builds a level.</summary>
        public static LevelRuntime Load(LevelDefinition definition, PhysicsWorld world, RopeManager ropes,
            out LevelBuildContext context)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            LevelRuntime runtime = new LevelRuntime
            {
                Definition = definition,
                Index = definition.Index,
                Name = definition.Name,
                Subtitle = definition.Subtitle,
                Hint = definition.Hint,
                Theme = definition.Theme,
                Width = definition.Width,
                Height = definition.Height,
                Spawn = definition.Spawn,
                RespawnPosition = definition.Spawn,
                DeathY = definition.DeathY
            };
            context = new LevelBuildContext(world, world.Constraints, ropes, runtime);
            definition.Build?.Invoke(context);
            if (runtime.Goal == null)
            {
                runtime.Goal = new Goal(Aabb.FromTopLeft(definition.Width - 90f, definition.Height - 130f, 46f, 60f));
            }

            return runtime;
        }

        /// <summary>Builds a level without returning builder context.</summary>
        public static LevelRuntime Load(LevelDefinition definition, PhysicsWorld world, RopeManager ropes)
        {
            return Load(definition, world, ropes, out _);
        }
    }
}
