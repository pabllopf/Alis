// --------------------------------------------------------------------------
//  File:Pendulum.cs
//  Alis: ROPEBOUND - Physics Adventure - single/double/loaded pendulums
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Physical pendulum built from one or two dynamic rope(s) and a bob body (or two bobs for
    ///     a double pendulum). No animations are faked: the bob is a real rigid body linked to
    ///     the rope chain and reacts to gravity, collisions, impulses and damping.
    /// </summary>
    public sealed class Pendulum
    {
        /// <summary>Initializes pendulum state.</summary>
        internal Pendulum(int id, string name, AnchorPoint anchor)
        {
            Id = id;
            Name = name ?? "PENDULUM";
            Anchor = anchor;
            Ropes = new List<Rope>();
            Bobs = new List<PhysicsBody>();
        }

        /// <summary>Gets stable pendulum id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; }

        /// <summary>Gets anchor point.</summary>
        public AnchorPoint Anchor { get; internal set; }

        /// <summary>Gets rope chain(s).</summary>
        public List<Rope> Ropes { get; }

        /// <summary>Gets bob bodies (last bob is the primary/end bob).</summary>
        public List<PhysicsBody> Bobs { get; }

        /// <summary>Gets primary bob body (end of the chain).</summary>
        public PhysicsBody MainBob => Bobs.Count > 0 ? Bobs[Bobs.Count - 1] : null;

        /// <summary>Gets middle bob for a double pendulum, or null.</summary>
        public PhysicsBody MidBob => Bobs.Count > 1 ? Bobs[0] : null;

        /// <summary>Gets whether this is a double pendulum.</summary>
        public bool IsDouble => Ropes.Count >= 2 && Bobs.Count >= 2;

        /// <summary>Gets nominal primary rope length.</summary>
        public float Length { get; internal set; }

        /// <summary>Gets nominal secondary rope length for double pendulums.</summary>
        public float SecondaryLength { get; internal set; }

        /// <summary>Gets bob mass.</summary>
        public float BobMass { get; internal set; }

        /// <summary>Gets or sets whether player can push/interact with the bob.</summary>
        public bool Interactive { get; set; } = true;

        /// <summary>Gets or sets whether bob can smash breakable obstacles.</summary>
        public bool CanSmashObstacles { get; set; } = true;

        /// <summary>Gets whether this is a loaded/heavy object pendulum.</summary>
        public bool IsLoaded { get; internal set; }

        /// <summary>Gets primary angle from vertical in radians.</summary>
        public float Angle { get; private set; }

        /// <summary>Gets angular velocity in radians/second.</summary>
        public float AngularVelocity { get; private set; }

        /// <summary>Gets peak absolute amplitude observed (radians).</summary>
        public float Amplitude { get; private set; }

        /// <summary>Gets or sets damping coefficient used for rope/bob motion.</summary>
        public float Damping { get; private set; } = 0.12f;

        /// <summary>
        /// The previous angle
        /// </summary>
        private float _previousAngle;

        /// <summary>Creates a single pendulum hanging from an anchor.</summary>
        public static Pendulum CreateSingle(PhysicsWorld world, RopeManager ropes, int id, AnchorPoint anchor,
            float length, float bobMass, int segments = 10, RopeVisualStyle style = RopeVisualStyle.Chain,
            BodyShape bobShape = BodyShape.Circle, float width = 20f, float height = 20f,
            BodyKind bobKind = BodyKind.PendulumBob, float initialAngle = 0f, float damping = 0.12f,
            string name = "PENDULUM")
        {
            if (world == null || ropes == null || anchor == null)
            {
                return null;
            }

            length = Vec.Clamp(length, 18f, 500f);
            width = Math.Max(8f, width);
            height = Math.Max(8f, height);
            float topOffset = bobShape == BodyShape.Circle ? width * 0.5f : height * 0.5f;
            Vector2F anchorPos = anchor.GetWorldPosition();
            Vector2F localDown = Vec.Rotate(new Vector2F(0f, length + topOffset), initialAngle);
            Vector2F bobPos = Vec.Add(anchorPos, localDown);
            PhysicsBody bob = world.CreateBody(bobKind, bobShape, bobPos, width, height, bobMass);
            if (bob == null)
            {
                return null;
            }

            bob.Name = name + " bob";
            bob.Tag = "pendulum";
            bob.Friction = 0.45f;
            bob.Restitution = 0.18f;
            bob.LinearDamping = damping;
            bob.AngularDamping = damping;
            bob.Pushable = true;
            bob.Anchorable = true;

            AnchorPoint bobAnchor = AnchorPoint.CreateOnBody(bob, new Vector2F(0f, -topOffset), AnchorKind.Moving, 6f);
            bobAnchor.Label = name + " bob socket";
            Rope rope = ropes.CreateRope(RopeType.AttachedObject, anchor, bobAnchor, length, segments, style,
                mass: Math.Max(0.25f, bobMass * 0.3f), stiffness: 1f, elasticity: 0f, damping: Math.Max(0.05f, damping),
                name: name + " rope");
            if (rope == null)
            {
                world.RemoveBody(bob);
                return null;
            }

            Pendulum p = new Pendulum(id, name, anchor)
            {
                Length = length,
                BobMass = bobMass,
                Damping = damping,
                Interactive = true,
                CanSmashObstacles = true
            };
            p.Ropes.Add(rope);
            p.Bobs.Add(bob);
            p.IsLoaded = bobKind == BodyKind.Crate || bobKind == BodyKind.Weight || bobKind == BodyKind.Counterweight;
            p.UpdateAngleFromBodies(0f, true);
            return p;
        }

        /// <summary>Creates a single pendulum from a world anchor position.</summary>
        public static Pendulum CreateSingleAt(PhysicsWorld world, RopeManager ropes, int id, Vector2F anchorPosition,
            float length, float bobMass, int segments = 10, RopeVisualStyle style = RopeVisualStyle.Chain,
            BodyShape bobShape = BodyShape.Circle, float width = 20f, float height = 20f,
            BodyKind bobKind = BodyKind.PendulumBob, float initialAngle = 0f, float damping = 0.12f,
            string name = "PENDULUM")
        {
            AnchorPoint anchor = AnchorPoint.CreateStatic(anchorPosition);
            anchor.Id = id;
            anchor.Label = name + " mount";
            return CreateSingle(world, ropes, id, anchor, length, bobMass, segments, style, bobShape, width, height,
                bobKind, initialAngle, damping, name);
        }

        /// <summary>Creates a loaded/heavy-object pendulum (crate or counterweight bob).</summary>
        public static Pendulum CreateLoaded(PhysicsWorld world, RopeManager ropes, int id, AnchorPoint anchor,
            float length, float bobMass, BodyKind bobKind = BodyKind.Weight, float width = 24f, float height = 24f,
            int segments = 10, RopeVisualStyle style = RopeVisualStyle.Chain, float initialAngle = 0f,
            float damping = 0.12f, string name = "LOADED PENDULUM")
        {
            return CreateSingle(world, ropes, id, anchor, length, bobMass, segments, style, BodyShape.Box, width, height,
                bobKind, initialAngle, damping, name);
        }

        /// <summary>Creates a double pendulum with two serial ropes and two bobs.</summary>
        public static Pendulum CreateDouble(PhysicsWorld world, RopeManager ropes, int id, AnchorPoint anchor,
            float length1, float length2, float mass1, float mass2, int segments1 = 8, int segments2 = 8,
            float size1 = 16f, float size2 = 18f, RopeVisualStyle style = RopeVisualStyle.Chain,
            float initialAngle = 0f, float damping = 0.12f, string name = "DOUBLE PENDULUM")
        {
            if (world == null || ropes == null || anchor == null)
            {
                return null;
            }

            length1 = Vec.Clamp(length1, 16f, 300f);
            length2 = Vec.Clamp(length2, 16f, 300f);
            size1 = Math.Max(8f, size1);
            size2 = Math.Max(8f, size2);
            Vector2F anchorPos = anchor.GetWorldPosition();
            Vector2F p1 = Vec.Add(anchorPos, Vec.Rotate(new Vector2F(0f, length1 + size1 * 0.5f), initialAngle));
            PhysicsBody bob1 = world.CreateBody(BodyKind.PendulumBob, BodyShape.Circle, p1, size1, size1, mass1);
            PhysicsBody bob2 = world.CreateBody(BodyKind.PendulumBob, BodyShape.Circle,
                Vec.Add(p1, new Vector2F(0f, length2 + size2 * 0.5f)), size2, size2, mass2);
            if (bob1 == null || bob2 == null)
            {
                if (bob1 != null)
                {
                    world.RemoveBody(bob1);
                }

                if (bob2 != null)
                {
                    world.RemoveBody(bob2);
                }

                return null;
            }

            bob1.Name = name + " bob1";
            bob1.Tag = "pendulum";
            bob1.LinearDamping = damping;
            bob1.AngularDamping = damping;
            bob1.Restitution = 0.15f;
            bob2.Name = name + " bob2";
            bob2.Tag = "pendulum";
            bob2.LinearDamping = damping;
            bob2.AngularDamping = damping;
            bob2.Restitution = 0.15f;

            AnchorPoint midAnchorTop = AnchorPoint.CreateOnBody(bob1, new Vector2F(0f, -size1 * 0.5f), AnchorKind.Moving, 6f);
            AnchorPoint midAnchorBottom = AnchorPoint.CreateOnBody(bob1, new Vector2F(0f, size1 * 0.5f), AnchorKind.Moving, 6f);
            AnchorPoint endAnchor = AnchorPoint.CreateOnBody(bob2, new Vector2F(0f, -size2 * 0.5f), AnchorKind.Moving, 6f);
            Rope rope1 = ropes.CreateRope(RopeType.MovingAnchor, anchor, midAnchorTop, length1, segments1, style,
                mass: Math.Max(0.2f, mass1 * 0.3f), stiffness: 1f, elasticity: 0f, damping: Math.Max(0.05f, damping),
                name: name + " rope1");
            Rope rope2 = ropes.CreateRope(RopeType.AttachedObject, midAnchorBottom, endAnchor, length2, segments2, style,
                mass: Math.Max(0.2f, mass2 * 0.3f), stiffness: 1f, elasticity: 0f, damping: Math.Max(0.05f, damping),
                name: name + " rope2");
            if (rope1 == null || rope2 == null)
            {
                if (rope1 != null)
                {
                    ropes.RemoveRope(rope1.Id);
                }

                if (rope2 != null)
                {
                    ropes.RemoveRope(rope2.Id);
                }

                world.RemoveBody(bob1);
                world.RemoveBody(bob2);
                return null;
            }

            Pendulum p = new Pendulum(id, name, anchor)
            {
                Length = length1,
                SecondaryLength = length2,
                BobMass = mass2,
                Damping = damping,
                Interactive = true,
                CanSmashObstacles = true
            };
            p.Ropes.Add(rope1);
            p.Ropes.Add(rope2);
            p.Bobs.Add(bob1);
            p.Bobs.Add(bob2);
            p.UpdateAngleFromBodies(0f, true);
            return p;
        }

        /// <summary>Applies an impulse to the main bob (interactive pendulum push).</summary>
        public void Push(PhysicsWorld world, Vector2F impulse)
        {
            if (!Interactive || MainBob == null || world == null)
            {
                return;
            }

            world.ApplyImpulse(MainBob, impulse);
        }

        /// <summary>Sets damping on ropes and bobs.</summary>
        public void SetDamping(float damping)
        {
            Damping = Vec.Clamp(damping, 0f, 1f);
            for (int i = 0; i < Ropes.Count; i++)
            {
                Ropes[i].Damping = Math.Max(0.03f, Damping);
            }

            for (int i = 0; i < Bobs.Count; i++)
            {
                Bobs[i].LinearDamping = Damping;
                Bobs[i].AngularDamping = Damping;
            }
        }

        /// <summary>Updates angle, angular velocity and peak amplitude diagnostics.</summary>
        public void Update(float dt)
        {
            UpdateAngleFromBodies(dt, false);
        }

        /// <summary>Removes pendulums ropes and bodies from simulation.</summary>
        public void Remove(PhysicsWorld world, RopeManager ropes)
        {
            for (int i = 0; i < Ropes.Count; i++)
            {
                ropes?.RemoveRope(Ropes[i].Id);
            }

            for (int i = 0; i < Bobs.Count; i++)
            {
                world?.RemoveBody(Bobs[i]);
            }

            Ropes.Clear();
            Bobs.Clear();
        }

        /// <summary>Gets whether the pendulum end bob is a valid physical pendulum bob.</summary>
        public bool IsAlive
        {
            get
            {
                if (MainBob == null || MainBob.IsBroken || (Anchor != null && Anchor.IsBroken))
                {
                    return false;
                }

                for (int i = 0; i < Ropes.Count; i++)
                {
                    if (Ropes[i] != null && Ropes[i].State == RopeState.Active && Ropes[i].Particles.Count >= 2)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Updates the angle from bodies using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="reset">The reset</param>
        private void UpdateAngleFromBodies(float dt, bool reset)
        {
            if (Bobs.Count == 0)
            {
                return;
            }

            PhysicsBody tracking = IsDouble ? Bobs[0] : Bobs[Bobs.Count - 1];
            Vector2F anchorPos = Ropes.Count > 0 && Ropes[0].Particles.Count > 0
                ? Ropes[0].Particles[0].Position
                : Anchor.GetWorldPosition();
            Vector2F delta = Vec.Sub(tracking.Position, anchorPos);
            float angle = (float) Math.Atan2(delta.X, delta.Y);

            if (reset || dt <= 1e-6f)
            {
                _previousAngle = angle;
                AngularVelocity = 0f;
                Angle = angle;
                Amplitude = Math.Abs(angle);
                return;
            }

            float deltaAngle = angle - _previousAngle;
            if (deltaAngle > Math.PI)
            {
                deltaAngle -= (float) (Math.PI * 2.0);
            }
            else if (deltaAngle < -Math.PI)
            {
                deltaAngle += (float) (Math.PI * 2.0);
            }

            AngularVelocity = deltaAngle / dt;
            _previousAngle = angle;
            Angle = angle;
            if (Math.Abs(angle) > Amplitude)
            {
                Amplitude = Math.Abs(angle);
            }
        }
    }
}
