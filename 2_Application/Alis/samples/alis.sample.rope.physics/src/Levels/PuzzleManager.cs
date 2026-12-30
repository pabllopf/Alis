// --------------------------------------------------------------------------
//  File:PuzzleManager.cs
//  Alis: ROPEBOUND - Physics Adventure - physical puzzle and mechanism logic
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Updates pressure plates, gates, breakable barriers, interactive rope links and puzzle
    ///     completion predicates. All state changes originate from real physics contacts/loads.
    /// </summary>
    public sealed class PuzzleManager
    {
        /// <summary>
        /// The rope event
        /// </summary>
        private readonly List<RopeEvent> _events = new List<RopeEvent>();
        /// <summary>
        /// The vector
        /// </summary>
        private readonly List<Vector2F> _brokenPoints = new List<Vector2F>();

        /// <summary>Gets pending puzzle events.</summary>
        public IReadOnlyList<RopeEvent> Events => _events;

        /// <summary>Gets debris positions for barriers broken in latest step.</summary>
        public IReadOnlyList<Vector2F> BrokenPoints => _brokenPoints;

        /// <summary>Clears pending events.</summary>
        public void ClearEvents()
        {
            _events.Clear();
            _brokenPoints.Clear();
        }

        /// <summary>Updates all puzzle mechanics for a fixed step.</summary>
        public void Update(LevelRuntime runtime, PhysicsWorld world, RopeManager ropes, PhysicsBody player, float dt)
        {
            if (runtime == null || world == null || ropes == null)
            {
                return;
            }

            _brokenPoints.Clear();
            HashSet<int> poweredGates = new HashSet<int>();
            for (int i = 0; i < runtime.Plates.Count; i++)
            {
                PressurePlate plate = runtime.Plates[i];
                plate.Refresh(world.Bodies, player, player != null ? player.Mass : 0f);
                if (plate.JustChanged)
                {
                    _events.Add(RopeEvent.Mechanism);
                }

                if (plate.Activated)
                {
                    poweredGates.Add(plate.TargetGateId);
                }
            }

            for (int i = 0; i < runtime.Gates.Count; i++)
            {
                Gate gate = runtime.Gates[i];
                bool hasPlateTarget = false;
                for (int p = 0; p < runtime.Plates.Count; p++)
                {
                    if (runtime.Plates[p].TargetGateId == gate.Id)
                    {
                        hasPlateTarget = true;
                        break;
                    }
                }

                if (hasPlateTarget)
                {
                    gate.SetPowered(poweredGates.Contains(gate.Id));
                }

                gate.Update(dt);
                if (gate.JustOpened)
                {
                    _events.Add(RopeEvent.Mechanism);
                }
            }

            for (int c = 0; c < world.LastContacts.Count; c++)
            {
                PhysicsContact contact = world.LastContacts[c];
                if (contact.Collider == null || !contact.Collider.IsBreakable)
                {
                    continue;
                }

                BreakableBarrier barrier = FindBarrier(runtime, contact.Collider);
                if (barrier == null || barrier.Broken)
                {
                    continue;
                }

                PhysicsBody striker = contact.Body ?? contact.OtherBody;
                if (striker == null || striker == player || striker.IsBroken)
                {
                    continue;
                }

                if (barrier.TryBreak(striker, contact.ImpactSpeed))
                {
                    _events.Add(RopeEvent.Break);
                    _brokenPoints.Add(barrier.Bounds.Center);
                }
            }

            for (int i = 0; i < runtime.InteractiveLinks.Count; i++)
            {
                InteractiveRopeLink link = runtime.InteractiveLinks[i];
                bool active = false;
                if (link.RopeId > 0)
                {
                    Rope rope = ropes.GetRope(link.RopeId);
                    if (rope != null && rope.State == RopeState.Active)
                    {
                        active = true;
                    }
                    else
                    {
                        link.RopeId = 0;
                        if (link.AnchorA != null)
                        {
                            link.AnchorA.LinkedRopeId = 0;
                        }

                        if (link.AnchorB != null)
                        {
                            link.AnchorB.LinkedRopeId = 0;
                        }
                    }
                }

                if (link.AnchorA != null)
                {
                    link.AnchorA.IsActive = active;
                }

                if (link.AnchorB != null)
                {
                    link.AnchorB.IsActive = active;
                }
            }

            if (!runtime.PuzzleSolved && runtime.Definition != null && runtime.Definition.PuzzleCheck != null)
            {
                if (runtime.Definition.PuzzleCheck(runtime))
                {
                    runtime.PuzzleSolved = true;
                    _events.Add(RopeEvent.Mechanism);
                }
            }
        }

        /// <summary>
        ///     Toggles an interactive anchor link: removes an active route rope or creates a new
        ///     dynamic rope between the linked anchors.
        /// </summary>
        public bool TryActivateInteractiveAnchor(LevelRuntime runtime, RopeManager ropes, AnchorPoint anchor,
            out Rope created, out bool removed)
        {
            created = null;
            removed = false;
            if (runtime == null || ropes == null || anchor == null)
            {
                return false;
            }

            InteractiveRopeLink link = null;
            for (int i = 0; i < runtime.InteractiveLinks.Count; i++)
            {
                InteractiveRopeLink candidate = runtime.InteractiveLinks[i];
                if (candidate.AnchorA == anchor || candidate.AnchorB == anchor)
                {
                    link = candidate;
                    break;
                }
            }

            if (link == null || link.AnchorA == null || link.AnchorB == null)
            {
                return false;
            }

            if (link.RopeId > 0)
            {
                Rope existing = ropes.GetRope(link.RopeId);
                if (existing != null && existing.State == RopeState.Active)
                {
                    ropes.RemoveRope(link.RopeId);
                    removed = true;
                    link.RopeId = 0;
                    link.AnchorA.LinkedRopeId = 0;
                    link.AnchorB.LinkedRopeId = 0;
                    link.AnchorA.IsActive = false;
                    link.AnchorB.IsActive = false;
                    _events.Add(RopeEvent.RopeRelease);
                    return true;
                }

                link.RopeId = 0;
                link.AnchorA.LinkedRopeId = 0;
                link.AnchorB.LinkedRopeId = 0;
            }

            Rope rope = ropes.CreateRope(link.Type, link.AnchorA, link.AnchorB, link.Length, link.Segments, link.Style,
                mass: -1f, stiffness: -1f, elasticity: -1f, damping: -1f, thickness: -1f, name: link.Name);
            if (rope == null)
            {
                return false;
            }

            created = rope;
            link.RopeId = rope.Id;
            link.AnchorA.LinkedRopeId = rope.Id;
            link.AnchorB.LinkedRopeId = rope.Id;
            link.AnchorA.IsActive = true;
            link.AnchorB.IsActive = true;
            _events.Add(RopeEvent.RopeGrab);
            return true;
        }

        /// <summary>Gets interactive link for an anchor, or null.</summary>
        public static InteractiveRopeLink FindLink(LevelRuntime runtime, AnchorPoint anchor)
        {
            if (runtime == null || anchor == null)
            {
                return null;
            }

            for (int i = 0; i < runtime.InteractiveLinks.Count; i++)
            {
                InteractiveRopeLink link = runtime.InteractiveLinks[i];
                if (link.AnchorA == anchor || link.AnchorB == anchor)
                {
                    return link;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the barrier using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="collider">The collider</param>
        /// <returns>The breakable barrier</returns>
        private static BreakableBarrier FindBarrier(LevelRuntime runtime, StaticCollider collider)
        {
            for (int i = 0; i < runtime.Breakables.Count; i++)
            {
                if (runtime.Breakables[i].Collider == collider)
                {
                    return runtime.Breakables[i];
                }
            }

            return null;
        }
    }
}
