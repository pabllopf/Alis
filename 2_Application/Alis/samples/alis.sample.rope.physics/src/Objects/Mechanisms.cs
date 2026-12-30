// --------------------------------------------------------------------------
//  File:Mechanisms.cs
//  Alis: ROPEBOUND - Physics Adventure - plates, gates, breakables, checkpoints and goal
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Pressure plate that activates when resting physical mass reaches a threshold.</summary>
    public sealed class PressurePlate
    {
        /// <summary>Initializes a plate.</summary>
        public PressurePlate(int id, Aabb bounds, float requiredMass, int targetGateId = 0)
        {
            Id = id;
            Bounds = bounds;
            RequiredMass = requiredMass;
            TargetGateId = targetGateId;
        }

        /// <summary>Gets id.</summary>
        public int Id { get; }

        /// <summary>Gets plate bounds.</summary>
        public Aabb Bounds { get; }

        /// <summary>Gets required mass to activate.</summary>
        public float RequiredMass { get; }

        /// <summary>Gets target gate id.</summary>
        public int TargetGateId { get; }

        /// <summary>Gets whether plate is activated.</summary>
        public bool Activated { get; private set; }

        /// <summary>Gets current supported mass.</summary>
        public float CurrentLoad { get; private set; }

        /// <summary>Gets whether state changed since last update.</summary>
        public bool JustChanged { get; private set; }

        /// <summary>Computes load from overlapping bodies and updates activated state.</summary>
        public void Refresh(IReadOnlyList<PhysicsBody> bodies, PhysicsBody player, float playerMass)
        {
            bool was = Activated;
            float load = 0f;
            if (player != null && !player.IsBroken && player.Collidable && OverlapsPlate(player.Bounds))
            {
                load += playerMass;
            }

            for (int i = 0; i < bodies.Count; i++)
            {
                PhysicsBody body = bodies[i];
                if (body == player || body.IsBroken || !body.Collidable || body.State == BodyState.Frozen)
                {
                    continue;
                }

                if (OverlapsPlate(body.Bounds))
                {
                    load += body.Mass;
                }
            }

            CurrentLoad = load;
            Activated = load >= RequiredMass - 0.001f;
            JustChanged = Activated != was;
        }

        /// <summary>Resets plate state.</summary>
        public void Reset()
        {
            Activated = false;
            CurrentLoad = 0f;
            JustChanged = false;
        }

        /// <summary>
        /// Overlapses the plate using the specified bounds
        /// </summary>
        /// <param name="bounds">The bounds</param>
        /// <returns>The bool</returns>
        private bool OverlapsPlate(Aabb bounds)
        {
            // Body must overlap the plate volume and be roughly above/resting on it.
            if (!bounds.Intersects(Bounds.Expand(1.5f)))
            {
                return false;
            }

            float bodyBottom = bounds.MaxY;
            return bodyBottom <= Bounds.MaxY + 2f && bodyBottom >= Bounds.MinY - 3f;
        }
    }

    /// <summary>Triggered sliding gate/door backed by a moving static collider.</summary>
    public sealed class Gate
    {
        /// <summary>
        /// The was powered
        /// </summary>
        private bool _wasPowered;

        /// <summary>Initializes a gate around a world collider.</summary>
        public Gate(int id, string name, Aabb closedBounds, Vector2F openOffset, StaticCollider collider,
            float speed = 3.2f)
        {
            Id = id;
            Name = name ?? "GATE";
            ClosedBounds = closedBounds;
            OpenOffset = openOffset;
            Collider = collider;
            Speed = speed;
        }

        /// <summary>Gets id.</summary>
        public int Id { get; }

        /// <summary>Gets display name.</summary>
        public string Name { get; }

        /// <summary>Gets closed bounds.</summary>
        public Aabb ClosedBounds { get; }

        /// <summary>Gets open displacement.</summary>
        public Vector2F OpenOffset { get; }

        /// <summary>Gets backing static collider.</summary>
        public StaticCollider Collider { get; }

        /// <summary>Gets animation/kinematic opening speed.</summary>
        public float Speed { get; }

        /// <summary>Gets current open progress [0, 1].</summary>
        public float Progress { get; private set; }

        /// <summary>Gets whether gate is powered open.</summary>
        public bool Powered { get; private set; }

        /// <summary>Gets whether gate is open enough to pass.</summary>
        public bool IsOpen => Progress > 0.8f;

        /// <summary>Gets whether state changed to open.</summary>
        public bool JustOpened { get; private set; }

        /// <summary>Gets current collision bounds.</summary>
        public Aabb CurrentBounds => Collider.Bounds;

        /// <summary>Sets whether the gate is powered open.</summary>
        public void SetPowered(bool powered)
        {
            Powered = powered;
        }

        /// <summary>Updates gate motion toward its powered state.</summary>
        public void Update(float dt)
        {
            JustOpened = Powered && !_wasPowered;
            _wasPowered = Powered;
            float target = Powered ? 1f : 0f;
            float step = Speed * dt;
            if (Progress < target)
            {
                Progress = System.Math.Min(1f, Progress + step);
            }
            else if (Progress > target)
            {
                Progress = System.Math.Max(0f, Progress - step);
            }

            float eased = Progress * Progress * (3f - 2f * Progress);
            float dx = OpenOffset.X * eased;
            float dy = OpenOffset.Y * eased;
            Collider.Bounds = ClosedBounds.Offset(dx, dy);
            Collider.Enabled = Progress < 0.82f;
        }

        /// <summary>Sets powered state then updates in one call.</summary>
        public void Update(float dt, bool powered)
        {
            SetPowered(powered);
            Update(dt);
        }

        /// <summary>Resets gate to closed state.</summary>
        public void Reset()
        {
            Progress = 0f;
            Powered = false;
            _wasPowered = false;
            JustOpened = false;
            Collider.Bounds = ClosedBounds;
            Collider.Enabled = true;
        }
    }

    /// <summary>Cracked static barrier that shatters when struck by a sufficiently fast/heavy body.</summary>
    public sealed class BreakableBarrier
    {
        /// <summary>Initializes a breakable barrier.</summary>
        public BreakableBarrier(int id, Aabb bounds, StaticCollider collider, float impactSpeed = 120f,
            float minMass = 0.5f)
        {
            Id = id;
            Bounds = bounds;
            Collider = collider;
            RequiredImpactSpeed = impactSpeed;
            MinMass = minMass;
        }

        /// <summary>Gets id.</summary>
        public int Id { get; }

        /// <summary>Gets bounds.</summary>
        public Aabb Bounds { get; }

        /// <summary>Gets backing collider.</summary>
        public StaticCollider Collider { get; }

        /// <summary>Gets required impact speed.</summary>
        public float RequiredImpactSpeed { get; }

        /// <summary>Gets minimum body mass needed to break it.</summary>
        public float MinMass { get; }

        /// <summary>Gets whether broken.</summary>
        public bool Broken { get; private set; }

        /// <summary>Attempts to break via impact.</summary>
        public bool TryBreak(PhysicsBody body, float impactSpeed)
        {
            if (Broken || body == null || body.IsBroken)
            {
                return false;
            }

            if (body.Mass < MinMass || impactSpeed < RequiredImpactSpeed)
            {
                return false;
            }

            Broken = true;
            Collider.Enabled = false;
            return true;
        }

        /// <summary>Resets barrier.</summary>
        public void Reset()
        {
            Broken = false;
            Collider.Enabled = true;
        }
    }

    /// <summary>Level checkpoint / respawn point.</summary>
    public sealed class Checkpoint
    {
        /// <summary>Initializes a checkpoint.</summary>
        public Checkpoint(int id, Vector2F respawnPosition, float radius = 18f)
        {
            Id = id;
            RespawnPosition = respawnPosition;
            Radius = radius;
        }

        /// <summary>Gets id.</summary>
        public int Id { get; }

        /// <summary>Gets respawn position.</summary>
        public Vector2F RespawnPosition { get; set; }

        /// <summary>Gets activation radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets whether activated.</summary>
        public bool Activated { get; private set; }

        /// <summary>Checks whether point activates checkpoint.</summary>
        public bool TryActivate(Vector2F point)
        {
            if (Activated)
            {
                return false;
            }

            float dx = point.X - RespawnPosition.X;
            float dy = point.Y - (RespawnPosition.Y - 10f);
            if (dx * dx + dy * dy <= Radius * Radius)
            {
                Activated = true;
                return true;
            }

            return false;
        }

        /// <summary>Resets checkpoint state.</summary>
        public void Reset()
        {
            Activated = false;
        }
    }

    /// <summary>Level exit / goal region.</summary>
    public sealed class Goal
    {
        /// <summary>Initializes a goal.</summary>
        public Goal(Aabb bounds, int exitLevelIndex = -1)
        {
            Bounds = bounds;
            ExitLevelIndex = exitLevelIndex;
        }

        /// <summary>Gets goal bounds.</summary>
        public Aabb Bounds { get; }

        /// <summary>Gets optional next-level index.</summary>
        public int ExitLevelIndex { get; }

        /// <summary>Gets whether point is inside goal.</summary>
        public bool Contains(Vector2F point)
        {
            return Bounds.Contains(point);
        }
    }

    /// <summary>Lethal hazard zone (spikes, abyss edges, etc.).</summary>
    public sealed class HazardZone
    {
        /// <summary>Initializes a hazard.</summary>
        public HazardZone(Aabb bounds, string name = "SPIKES")
        {
            Bounds = bounds;
            Name = name;
        }

        /// <summary>Gets bounds.</summary>
        public Aabb Bounds { get; }

        /// <summary>Gets display name.</summary>
        public string Name { get; }

        /// <summary>Gets whether a player AABB intersects this hazard.</summary>
        public bool Intersects(Aabb playerBounds)
        {
            return Bounds.Intersects(playerBounds);
        }
    }
}
