// --------------------------------------------------------------------------
//  File:CollisionSystem.cs
//  Alis: ROPEBOUND - Physics Adventure - broadphase and PBD collision resolution
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Handles collisions between dynamic bodies, rope particles, static colliders and
    ///     optionally other ropes. Uses a uniform-grid static broadphase, circle/AABB primitives
    ///     and position-based penetration correction with impulse-like velocity response.
    /// </summary>
    public sealed class CollisionSystem
    {
        /// <summary>
        /// The grid cell
        /// </summary>
        private const float GridCell = 48f;
        /// <summary>
        /// The world
        /// </summary>
        private readonly PhysicsWorld _world;
        /// <summary>
        /// The static collider
        /// </summary>
        private readonly Dictionary<long, List<StaticCollider>> _staticGrid =
            new Dictionary<long, List<StaticCollider>>();
        /// <summary>
        /// The static collider
        /// </summary>
        private readonly List<StaticCollider> _queryScratch = new List<StaticCollider>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _querySeen = new HashSet<int>();
        /// <summary>
        /// The physics contact
        /// </summary>
        private readonly List<PhysicsContact> _contacts = new List<PhysicsContact>();
        /// <summary>
        /// The last collision count
        /// </summary>
        private int _lastCollisionCount;
        /// <summary>
        /// The fixed delta time
        /// </summary>
        private float _stepDt = RopeConfig.FixedDeltaTime;

        /// <summary>Initializes collision system for a physics world.</summary>
        public CollisionSystem(PhysicsWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        /// <summary>Gets contact records collected during the latest step.</summary>
        public IReadOnlyList<PhysicsContact> Contacts => _contacts;

        /// <summary>Gets count of detailed collision resolutions performed in the latest step.</summary>
        public int LastCollisionCount => _lastCollisionCount;

        /// <summary>Resets per-step contact flags and rebuilds the static broadphase grid.</summary>
        public void BeginStep(float dt)
        {
            _stepDt = dt;
            _contacts.Clear();
            _lastCollisionCount = 0;
            _staticGrid.Clear();
            for (int i = 0; i < _world.Bodies.Count; i++)
            {
                PhysicsBody body = _world.Bodies[i];
                body.ContactCount = 0;
                body.IsGrounded = false;
                body.SupportBody = null;
            }

            for (int i = 0; i < _world.Particles.Count; i++)
            {
                _world.Particles[i].ContactCount = 0;
            }

            for (int i = 0; i < _world.Colliders.Count; i++)
            {
                StaticCollider collider = _world.Colliders[i];
                if (!collider.Enabled)
                {
                    continue;
                }

                Aabb b = collider.Bounds;
                int minX = (int) Math.Floor(b.MinX / GridCell);
                int maxX = (int) Math.Floor(b.MaxX / GridCell);
                int minY = (int) Math.Floor(b.MinY / GridCell);
                int maxY = (int) Math.Floor(b.MaxY / GridCell);
                if ((long) (maxX - minX + 1) * (maxY - minY + 1) > 4096)
                {
                    // Very large boundary collider: store under a special cell as a catch-all.
                    AddToCell(Key(int.MinValue, int.MinValue), collider);
                    continue;
                }

                for (int cy = minY; cy <= maxY; cy++)
                {
                    for (int cx = minX; cx <= maxX; cx++)
                    {
                        AddToCell(Key(cx, cy), collider);
                    }
                }
            }
        }

        /// <summary>Resolves all collisions for one solver iteration.</summary>
        public void Solve(float dt)
        {
            _stepDt = dt;
            ResolveBodiesVsStatics(dt);
            ResolveBodiesVsBodies(dt);
            ResolveParticlesVsStatics(dt);
            ResolveParticlesVsBodies(dt);
            RopeManager ropes = _world.Ropes;
            if (ropes != null && ropes.EnableRopeRopeCollisions)
            {
                ResolveParticlesVsParticles(dt);
            }
        }

        /// <summary>Returns static colliders overlapping an expanded bounds area.</summary>
        public List<StaticCollider> QueryStatics(Aabb area)
        {
            _queryScratch.Clear();
            _querySeen.Clear();
            if (!float.IsFinite(area.MinX) || !float.IsFinite(area.MaxX) || !float.IsFinite(area.MinY) ||
                !float.IsFinite(area.MaxY))
            {
                return _queryScratch;
            }

            float safeMinX = Math.Max(-24000f, Math.Min(24000f, area.MinX));
            float safeMaxX = Math.Max(-24000f, Math.Min(24000f, area.MaxX));
            float safeMinY = Math.Max(-24000f, Math.Min(24000f, area.MinY));
            float safeMaxY = Math.Max(-24000f, Math.Min(24000f, area.MaxY));
            int minX = (int) Math.Floor((safeMinX - 0.01f) / GridCell);
            int maxX = (int) Math.Floor((safeMaxX + 0.01f) / GridCell);
            int minY = (int) Math.Floor((safeMinY - 0.01f) / GridCell);
            int maxY = (int) Math.Floor((safeMaxY + 0.01f) / GridCell);
            if ((long) (maxX - minX + 1) * (maxY - minY + 1) > 4096)
            {
                for (int i = 0; i < _world.Colliders.Count; i++)
                {
                    StaticCollider col = _world.Colliders[i];
                    if (col.Enabled && col.Bounds.Intersects(area))
                    {
                        _queryScratch.Add(col);
                    }
                }

                return _queryScratch;
            }

            long catchAll = Key(int.MinValue, int.MinValue);
            if (_staticGrid.TryGetValue(catchAll, out List<StaticCollider> big))
            {
                for (int i = 0; i < big.Count; i++)
                {
                    if (big[i].Enabled && big[i].Bounds.Intersects(area) && _querySeen.Add(big[i].Id))
                    {
                        _queryScratch.Add(big[i]);
                    }
                }
            }

            for (int cy = minY; cy <= maxY; cy++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    if (!_staticGrid.TryGetValue(Key(cx, cy), out List<StaticCollider> cell))
                    {
                        continue;
                    }

                    for (int i = 0; i < cell.Count; i++)
                    {
                        StaticCollider col = cell[i];
                        if (col.Enabled && col.Bounds.Intersects(area) && _querySeen.Add(col.Id))
                        {
                            _queryScratch.Add(col);
                        }
                    }
                }
            }

            return _queryScratch;
        }

        /// <summary>
        /// Resolves the bodies vs statics using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ResolveBodiesVsStatics(float dt)
        {
            IReadOnlyList<PhysicsBody> bodies = _world.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                PhysicsBody body = bodies[i];
                if (!body.Collidable || body.IsBroken || body.State == BodyState.Frozen)
                {
                    continue;
                }

                Aabb bounds = body.Bounds;
                List<StaticCollider> nearby = QueryStatics(bounds.Expand(1f));
                // QueryStatics returns a shared scratch list; copy loop-safe since no nested query occurs here.
                for (int c = 0; c < nearby.Count; c++)
                {
                    StaticCollider collider = nearby[c];
                    if (!collider.Enabled)
                    {
                        continue;
                    }

                    if (!TryBodyVsAabb(body, collider.Bounds, out Vector2F normal, out float penetration,
                            out Vector2F point))
                    {
                        continue;
                    }

                    ResolveBodyStaticContact(body, collider, normal, penetration, point, dt);
                }
            }
        }

        /// <summary>
        /// Resolves the body static contact using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="collider">The collider</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <param name="dt">The dt</param>
        private void ResolveBodyStaticContact(PhysicsBody body, StaticCollider collider, Vector2F normal,
            float penetration, Vector2F point, float dt)
        {
            if (penetration <= 0f)
            {
                return;
            }

            Vector2F preVelocity = body.GetVelocity(dt);
            body.ApplyPositionDelta(Vec.Mul(normal, penetration));
            float vn = Vec.Dot(preVelocity, normal);
            if (vn < 0f)
            {
                float restitution = Vec.Clamp(body.Restitution, 0f, 1f);
                float newVn = -vn * restitution;
                Vector2F normalPart = Vec.Mul(normal, newVn);
                Vector2F tangentPart = Vec.Sub(preVelocity, Vec.Mul(normal, vn));
                float frictionFactor = Vec.Clamp(1f - body.Friction * 0.22f, 0f, 1f);
                tangentPart = Vec.Mul(tangentPart, frictionFactor);
                Vector2F newVelocity = Vec.Add(normalPart, tangentPart);
                body.SetVelocity(Vec.ClampLength(newVelocity, RopeConfig.MaxSpeed), dt);
            }

            ApplyBodyContactFlags(body, normal, null);
            _lastCollisionCount++;
            RecordContact(new PhysicsContact
            {
                Body = body,
                Collider = collider,
                Normal = normal,
                Penetration = penetration,
                Point = point,
                ImpactSpeed = Math.Max(0f, Vec.Dot(Vec.Mul(preVelocity, -1f), normal))
            });
        }

        /// <summary>
        /// Resolves the bodies vs bodies using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ResolveBodiesVsBodies(float dt)
        {
            IReadOnlyList<PhysicsBody> bodies = _world.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                PhysicsBody a = bodies[i];
                if (!a.Collidable || a.IsBroken)
                {
                    continue;
                }

                for (int j = i + 1; j < bodies.Count; j++)
                {
                    PhysicsBody b = bodies[j];
                    if (!b.Collidable || b.IsBroken)
                    {
                        continue;
                    }

                    if (a.State == BodyState.Frozen && b.State == BodyState.Frozen)
                    {
                        continue;
                    }

                    float invSum = a.InverseMass + b.InverseMass;
                    if (invSum <= 1e-9f)
                    {
                        continue;
                    }

                    if (!AabbOverlap(a.Bounds, b.Bounds))
                    {
                        continue;
                    }

                    bool aPlank = a.Kind == BodyKind.BridgePlank;
                    bool bPlank = b.Kind == BodyKind.BridgePlank;
                    Vector2F normalAB;
                    float penetration;
                    Vector2F point;
                    if (aPlank && !bPlank)
                    {
                        if (!TryBridgePlankContact(a, b, out normalAB, out penetration, out point))
                        {
                            continue;
                        }
                    }
                    else if (bPlank && !aPlank)
                    {
                        if (!TryBridgePlankContact(b, a, out normalAB, out penetration, out point))
                        {
                            continue;
                        }

                        normalAB = Vec.Mul(normalAB, -1f);
                    }
                    else if (!TryBodyVsBody(a, b, out normalAB, out penetration, out point))
                    {
                        continue;
                    }

                    Vector2F preA = a.GetVelocity(dt);
                    Vector2F preB = b.GetVelocity(dt);
                    // Normal points from A to B.
                    a.ApplyPositionDelta(Vec.Mul(normalAB, -penetration * (a.InverseMass / invSum)));
                    b.ApplyPositionDelta(Vec.Mul(normalAB, penetration * (b.InverseMass / invSum)));

                    Vector2F relativeVelocity = Vec.Sub(preB, preA);
                    float vn = Vec.Dot(relativeVelocity, normalAB);
                    Vector2F newVA = preA;
                    Vector2F newVB = preB;
                    if (vn < 0f)
                    {
                        float restitution = Math.Max(a.Restitution, b.Restitution);
                        float jn = -(1f + restitution) * vn / invSum;
                        Vector2F impulse = Vec.Mul(normalAB, jn);
                        newVA = Vec.Sub(preA, Vec.Mul(impulse, a.InverseMass));
                        newVB = Vec.Add(preB, Vec.Mul(impulse, b.InverseMass));

                        Vector2F tangent = Vec.Sub(newVB, newVA);
                        tangent = Vec.Sub(tangent, Vec.Mul(normalAB, Vec.Dot(tangent, normalAB)));
                        float tLen = Vec.Length(tangent);
                        if (tLen > 1e-5f)
                        {
                            Vector2F tDir = Vec.Div(tangent, tLen);
                            float jt = -Vec.Dot(Vec.Sub(preB, preA), tDir) / invSum;
                            float maxFriction = Math.Abs(jn) * (float) Math.Sqrt(Math.Max(0f, a.Friction * b.Friction));
                            jt = Vec.Clamp(jt, -maxFriction, maxFriction);
                            Vector2F frictionImpulse = Vec.Mul(tDir, jt);
                            newVA = Vec.Sub(newVA, Vec.Mul(frictionImpulse, a.InverseMass));
                            newVB = Vec.Add(newVB, Vec.Mul(frictionImpulse, b.InverseMass));
                        }

                        a.SetVelocity(Vec.ClampLength(newVA, RopeConfig.MaxSpeed), dt);
                        b.SetVelocity(Vec.ClampLength(newVB, RopeConfig.MaxSpeed), dt);
                    }

                    ApplyBodyContactFlags(a, Vec.Mul(normalAB, -1f), b);
                    ApplyBodyContactFlags(b, normalAB, a);
                    _lastCollisionCount++;
                    RecordContact(new PhysicsContact
                    {
                        Body = a,
                        OtherBody = b,
                        Normal = normalAB,
                        Penetration = penetration,
                        Point = point,
                        ImpactSpeed = Math.Max(0f, -vn)
                    });
                }
            }
        }

        /// <summary>
        /// Resolves the particles vs statics using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ResolveParticlesVsStatics(float dt)
        {
            RopeManager ropes = _world.Ropes;
            IReadOnlyList<PhysicsParticle> particles = _world.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                PhysicsParticle particle = particles[i];
                if (!particle.CollidesWithWorld || particle.Pinned)
                {
                    continue;
                }

                if (particle is RopeParticle rp && ropes != null)
                {
                    Rope owner = ropes.GetRope(rp.RopeId);
                    if (owner != null && !owner.CollidesWithWorld)
                    {
                        continue;
                    }
                }

                float radius = Math.Max(0.5f, particle.CollisionRadius);
                Aabb area = new Aabb(particle.Position.X - radius, particle.Position.Y - radius,
                    particle.Position.X + radius, particle.Position.Y + radius);
                List<StaticCollider> nearby = QueryStatics(area);
                for (int c = 0; c < nearby.Count; c++)
                {
                    StaticCollider collider = nearby[c];
                    if (!collider.Enabled)
                    {
                        continue;
                    }

                    Vector2F hint = GetRopeEscapeHint(particle);
                    if (!CircleVsStaticBox(particle.Position, particle.PreviousPosition, radius, collider.Bounds,
                            hint, out Vector2F normal, out float penetration, out Vector2F point))
                    {
                        continue;
                    }

                    Vector2F preVelocity = particle.GetVelocity(dt);
                    particle.ApplyPositionDelta(Vec.Mul(normal, penetration));
                    float vn = Vec.Dot(preVelocity, normal);
                    if (vn < 0f)
                    {
                        Vector2F tangent = Vec.Sub(preVelocity, Vec.Mul(normal, vn));
                        tangent = Vec.Mul(tangent, 0.97f);
                        particle.SetVelocity(Vec.ClampLength(tangent, RopeConfig.MaxSpeed), dt);
                    }

                    particle.LastCollisionNormal = normal;
                    particle.ContactCount++;
                    _lastCollisionCount++;
                    RecordContact(new PhysicsContact
                    {
                        Particle = particle,
                        Collider = collider,
                        Normal = normal,
                        Penetration = penetration,
                        Point = point,
                        ImpactSpeed = Math.Max(0f, -vn)
                    });
                }
            }

            if (ropes == null)
            {
                return;
            }

            List<Rope> ropeList = ropes.Ropes;
            for (int r = 0; r < ropeList.Count; r++)
            {
                Rope rope = ropeList[r];
                if (!rope.CollidesWithWorld || rope.Particles.Count < 2)
                {
                    continue;
                }

                int precision = Vec.ClampInt(rope.CollisionPrecision, 0, 4);
                if (precision <= 0)
                {
                    continue;
                }

                for (int s = 0; s + 1 < rope.Particles.Count; s++)
                {
                    PhysicsParticle pa = rope.Particles[s];
                    PhysicsParticle pb = rope.Particles[s + 1];
                    for (int sample = 1; sample <= precision; sample++)
                    {
                        float t = sample / (float) (precision + 1);
                        Vector2F samplePos = Vec.Lerp(pa.Position, pb.Position, t);
                        float radius = Math.Max(0.5f, (pa.CollisionRadius + pb.CollisionRadius) * 0.5f);
                        Aabb area = new Aabb(samplePos.X - radius, samplePos.Y - radius, samplePos.X + radius,
                            samplePos.Y + radius);
                        List<StaticCollider> nearby = QueryStatics(area);
                        for (int c = 0; c < nearby.Count; c++)
                        {
                            StaticCollider collider = nearby[c];
                            if (!collider.Enabled)
                            {
                                continue;
                            }

                            Vector2F samplePrev = Vec.Lerp(pa.PreviousPosition, pb.PreviousPosition, t);
                            Vector2F sampleHint = Vec.Lerp(GetRopeEscapeHint(pa), GetRopeEscapeHint(pb), t);
                            if (!CircleVsStaticBox(samplePos, samplePrev, radius, collider.Bounds, sampleHint,
                                    out Vector2F normal, out float penetration, out Vector2F point))
                            {
                                continue;
                            }

                            float invA = pa.InverseMass;
                            float invB = pb.InverseMass;
                            float wA = (1f - t) * invA;
                            float wB = t * invB;
                            float denom = wA * wA + wB * wB;
                            if (denom <= 1e-9f)
                            {
                                continue;
                            }

                            Vector2F correction = Vec.Mul(normal, penetration / denom);
                            pa.ApplyPositionDelta(Vec.Mul(correction, wA));
                            pb.ApplyPositionDelta(Vec.Mul(correction, wB));
                            pa.LastCollisionNormal = normal;
                            pb.LastCollisionNormal = normal;
                            pa.ContactCount++;
                            pb.ContactCount++;
                            _lastCollisionCount++;
                            RecordContact(new PhysicsContact
                            {
                                Particle = pa,
                                Collider = collider,
                                Normal = normal,
                                Penetration = penetration,
                                Point = point,
                                ImpactSpeed = 0f
                            });
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Resolves the particles vs bodies using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ResolveParticlesVsBodies(float dt)
        {
            RopeManager ropes = _world.Ropes;
            if (ropes == null)
            {
                return;
            }

            IReadOnlyList<PhysicsBody> bodies = _world.Bodies;
            List<Rope> ropeList = ropes.Ropes;
            for (int r = 0; r < ropeList.Count; r++)
            {
                Rope rope = ropeList[r];
                if (!rope.CollidesWithBodies || rope.State != RopeState.Active)
                {
                    continue;
                }

                for (int p = 0; p < rope.Particles.Count; p++)
                {
                    PhysicsParticle particle = rope.Particles[p];
                    if (!particle.CollidesWithBodies || particle.Pinned)
                    {
                        continue;
                    }

                    float radius = Math.Max(0.5f, particle.CollisionRadius);
                    for (int b = 0; b < bodies.Count; b++)
                    {
                        PhysicsBody body = bodies[b];
                        if (!body.Collidable || body.IsBroken || body.IgnoreRopeCollisions ||
                            IsRopeAttachedToBody(rope, body))
                        {
                            continue;
                        }

                        if (!ParticleVsBody(particle.Position, radius, body, out Vector2F normalBodyToParticle,
                                out float penetration, out Vector2F point))
                        {
                            continue;
                        }

                        float invP = particle.InverseMass;
                        float invB = body.InverseMass;
                        float invSum = invP + invB;
                        if (invSum <= 1e-9f)
                        {
                            continue;
                        }

                        particle.ApplyPositionDelta(Vec.Mul(normalBodyToParticle, penetration * invP / invSum));
                        body.ApplyPositionDelta(Vec.Mul(normalBodyToParticle, -penetration * invB / invSum));
                        particle.LastCollisionNormal = normalBodyToParticle;
                        particle.ContactCount++;
                        _lastCollisionCount++;
                        RecordContact(new PhysicsContact
                        {
                            Particle = particle,
                            Body = body,
                            Normal = normalBodyToParticle,
                            Penetration = penetration,
                            Point = point,
                            ImpactSpeed = 0f
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Ises the rope attached to body using the specified rope
        /// </summary>
        /// <param name="rope">The rope</param>
        /// <param name="body">The body</param>
        /// <returns>The bool</returns>
        private static bool IsRopeAttachedToBody(Rope rope, PhysicsBody body)
        {
            if (rope == null || body == null)
            {
                return false;
            }

            for (int i = 0; i < rope.AnchorBindings.Count; i++)
            {
                AnchorPoint anchor = rope.AnchorBindings[i].Anchor;
                if (anchor != null && anchor.Body == body)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Resolves the particles vs particles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ResolveParticlesVsParticles(float dt)
        {
            RopeManager ropes = _world.Ropes;
            if (ropes == null)
            {
                return;
            }

            List<Rope> list = ropes.Ropes;
            for (int ra = 0; ra < list.Count; ra++)
            {
                Rope a = list[ra];
                if (!a.CollidesWithRopes || a.State != RopeState.Active)
                {
                    continue;
                }

                for (int rb = ra + 1; rb < list.Count; rb++)
                {
                    Rope b = list[rb];
                    if (!b.CollidesWithRopes || b.State != RopeState.Active)
                    {
                        continue;
                    }

                    for (int i = 0; i < a.Particles.Count; i++)
                    {
                        PhysicsParticle pa = a.Particles[i];
                        float raRadius = Math.Max(0.5f, pa.CollisionRadius);
                        for (int j = 0; j < b.Particles.Count; j++)
                        {
                            PhysicsParticle pb = b.Particles[j];
                            float rbRadius = Math.Max(0.5f, pb.CollisionRadius);
                            Vector2F delta = Vec.Sub(pb.Position, pa.Position);
                            float minDist = raRadius + rbRadius;
                            float distSq = Vec.LengthSquared(delta);
                            if (distSq >= minDist * minDist)
                            {
                                continue;
                            }

                            float dist = (float) Math.Sqrt(distSq);
                            Vector2F normal;
                            if (distSq < 1e-10f)
                            {
                                normal = ((pa.Id + pb.Id) & 1) == 0 ? Vec.UnitX : Vec.Mul(Vec.UnitX, -1f);
                                dist = 0f;
                            }
                            else
                            {
                                normal = Vec.Div(delta, dist);
                            }

                            float penetration = minDist - dist;
                            float invA = pa.InverseMass;
                            float invB = pb.InverseMass;
                            float invSum = invA + invB;
                            if (invSum <= 1e-9f)
                            {
                                continue;
                            }

                            pa.ApplyPositionDelta(Vec.Mul(normal, -penetration * invA / invSum));
                            pb.ApplyPositionDelta(Vec.Mul(normal, penetration * invB / invSum));
                            pa.LastCollisionNormal = Vec.Mul(normal, -1f);
                            pb.LastCollisionNormal = normal;
                            pa.ContactCount++;
                            pb.ContactCount++;
                            _lastCollisionCount++;
                            RecordContact(new PhysicsContact
                            {
                                Particle = pa,
                                Normal = normal,
                                Penetration = penetration,
                                Point = Vec.Lerp(pa.Position, pb.Position, 0.5f)
                            });
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Tries the body vs aabb using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="bounds">The bounds</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool TryBodyVsAabb(PhysicsBody body, Aabb bounds, out Vector2F normal, out float penetration,
            out Vector2F point)
        {
            if (body.Shape == BodyShape.Circle)
            {
                return CircleVsAabb(body.Position, body.Radius, bounds, out normal, out penetration, out point);
            }

            Aabb a = body.Bounds;
            float overlapX = Math.Min(a.MaxX, bounds.MaxX) - Math.Max(a.MinX, bounds.MinX);
            float overlapY = Math.Min(a.MaxY, bounds.MaxY) - Math.Max(a.MinY, bounds.MinY);
            if (overlapX <= 0f || overlapY <= 0f)
            {
                normal = Vec.Zero;
                penetration = 0f;
                point = Vec.Zero;
                return false;
            }

            Vector2F ca = a.Center;
            Vector2F cb = bounds.Center;
            if (overlapX < overlapY)
            {
                normal = new Vector2F(ca.X < cb.X ? -1f : 1f, 0f);
                penetration = overlapX;
                point = new Vector2F(ca.X < cb.X ? a.MinX : a.MaxX, (Math.Max(a.MinY, bounds.MinY) + Math.Min(a.MaxY, bounds.MaxY)) * 0.5f);
            }
            else
            {
                normal = new Vector2F(0f, ca.Y < cb.Y ? -1f : 1f);
                penetration = overlapY;
                point = new Vector2F((Math.Max(a.MinX, bounds.MinX) + Math.Min(a.MaxX, bounds.MaxX)) * 0.5f, ca.Y < cb.Y ? a.MinY : a.MaxY);
            }

            return true;
        }

        /// <summary>
        /// Tries the body vs body using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="normalAB">The normal ab</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool TryBodyVsBody(PhysicsBody a, PhysicsBody b, out Vector2F normalAB, out float penetration,
            out Vector2F point)
        {
            if (a.Shape == BodyShape.Circle && b.Shape == BodyShape.Circle)
            {
                Vector2F delta = Vec.Sub(b.Position, a.Position);
                float distSq = Vec.LengthSquared(delta);
                float r = a.Radius + b.Radius;
                if (distSq >= r * r)
                {
                    normalAB = Vec.Zero;
                    penetration = 0f;
                    point = Vec.Zero;
                    return false;
                }

                float dist = (float) Math.Sqrt(Math.Max(0f, distSq));
                normalAB = dist > 1e-5f ? Vec.Div(delta, dist) : Vec.UnitX;
                penetration = r - dist;
                point = Vec.Add(a.Position, Vec.Mul(normalAB, a.Radius - penetration * 0.5f));
                return true;
            }

            if (a.Shape == BodyShape.Circle && b.Shape == BodyShape.Box)
            {
                if (!CircleVsAabb(a.Position, a.Radius, b.Bounds, out Vector2F bodyToCircle, out penetration, out point))
                {
                    normalAB = Vec.Zero;
                    penetration = 0f;
                    return false;
                }

                normalAB = Vec.Mul(bodyToCircle, -1f);
                return true;
            }

            if (a.Shape == BodyShape.Box && b.Shape == BodyShape.Circle)
            {
                if (!CircleVsAabb(b.Position, b.Radius, a.Bounds, out normalAB, out penetration, out point))
                {
                    normalAB = Vec.Zero;
                    penetration = 0f;
                    return false;
                }

                return true;
            }

            Aabb ba = a.Bounds;
            Aabb bb = b.Bounds;
            float overlapX = Math.Min(ba.MaxX, bb.MaxX) - Math.Max(ba.MinX, bb.MinX);
            float overlapY = Math.Min(ba.MaxY, bb.MaxY) - Math.Max(ba.MinY, bb.MinY);
            if (overlapX <= 0f || overlapY <= 0f)
            {
                normalAB = Vec.Zero;
                penetration = 0f;
                point = Vec.Zero;
                return false;
            }

            Vector2F ca = ba.Center;
            Vector2F cb = bb.Center;
            float dx = cb.X - ca.X;
            float dy = cb.Y - ca.Y;
            if (overlapX < overlapY)
            {
                normalAB = new Vector2F(dx >= 0f ? 1f : -1f, 0f);
                penetration = overlapX;
                point = new Vector2F((Math.Max(ba.MinX, bb.MinX) + Math.Min(ba.MaxX, bb.MaxX)) * 0.5f,
                    (ca.Y + cb.Y) * 0.5f);
            }
            else
            {
                normalAB = new Vector2F(0f, dy >= 0f ? 1f : -1f);
                penetration = overlapY;
                point = new Vector2F((ca.X + cb.X) * 0.5f,
                    (Math.Max(ba.MinY, bb.MinY) + Math.Min(ba.MaxY, bb.MaxY)) * 0.5f);
            }

            return true;
        }

        /// <summary>
        /// Tries the bridge plank contact using the specified plank
        /// </summary>
        /// <param name="plank">The plank</param>
        /// <param name="other">The other</param>
        /// <param name="plankToOther">The plank to other</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool TryBridgePlankContact(PhysicsBody plank, PhysicsBody other, out Vector2F plankToOther,
            out float penetration, out Vector2F point)
        {
            plankToOther = Vec.Zero;
            penetration = 0f;
            point = Vec.Zero;
            if (other.Kind == BodyKind.BridgePlank)
            {
                return false;
            }

            Aabb pb = plank.Bounds;
            Aabb ob = other.Bounds;
            float overlapX = Math.Min(pb.MaxX, ob.MaxX) - Math.Max(pb.MinX, ob.MinX);
            if (overlapX <= 0f)
            {
                return false;
            }

            // Bridge planks are one-sided platforms: bodies standing on/above the plank top are
            // supported and can slide across neighbouring planks without being blocked by their edges.
            if (other.Position.Y > plank.Position.Y + 0.5f)
            {
                return false;
            }

            float plankTop = pb.MinY;
            float penetrationY = ob.MaxY - plankTop;
            if (penetrationY <= 0f)
            {
                return false;
            }

            plankToOther = new Vector2F(0f, -1f);
            penetration = penetrationY;
            float centerX = (Math.Max(pb.MinX, ob.MinX) + Math.Min(pb.MaxX, ob.MaxX)) * 0.5f;
            point = new Vector2F(centerX, plankTop);
            return true;
        }

        /// <summary>
        /// Particles the vs body using the specified center
        /// </summary>
        /// <param name="center">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="body">The body</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool ParticleVsBody(Vector2F center, float radius, PhysicsBody body, out Vector2F normal,
            out float penetration, out Vector2F point)
        {
            if (body.Shape == BodyShape.Circle)
            {
                Vector2F delta = Vec.Sub(center, body.Position);
                float distSq = Vec.LengthSquared(delta);
                float minDist = radius + body.Radius;
                if (distSq >= minDist * minDist)
                {
                    normal = Vec.Zero;
                    penetration = 0f;
                    point = Vec.Zero;
                    return false;
                }

                float dist = (float) Math.Sqrt(Math.Max(0f, distSq));
                normal = dist > 1e-5f ? Vec.Div(delta, dist) : Vec.UnitY * -1f;
                penetration = minDist - dist;
                point = Vec.Add(body.Position, Vec.Mul(normal, body.Radius));
                return true;
            }

            return CircleVsAabb(center, radius, body.Bounds, out normal, out penetration, out point);
        }

        /// <summary>
        /// Gets the rope escape hint using the specified particle
        /// </summary>
        /// <param name="particle">The particle</param>
        /// <returns>The vector</returns>
        private Vector2F GetRopeEscapeHint(PhysicsParticle particle)
        {
            if (particle is RopeParticle rp && rp.RopeIndex > 0 && rp.RopeId > 0)
            {
                RopeManager ropes = _world.Ropes;
                if (ropes != null)
                {
                    Rope rope = ropes.GetRope(rp.RopeId);
                    if (rope != null && rp.RopeIndex < rope.Particles.Count)
                    {
                        Vector2F toward = Vec.Sub(rope.Particles[rp.RopeIndex - 1].Position, particle.Position);
                        if (Vec.LengthSquared(toward) > 1e-8f)
                        {
                            return Vec.Normalize(toward);
                        }
                    }
                }
            }

            return Vec.Zero;
        }

        /// <summary>
        /// Circles the vs static box using the specified center
        /// </summary>
        /// <param name="center">The center</param>
        /// <param name="previous">The previous</param>
        /// <param name="radius">The radius</param>
        /// <param name="box">The box</param>
        /// <param name="hint">The hint</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool CircleVsStaticBox(Vector2F center, Vector2F previous, float radius, Aabb box,
            Vector2F hint, out Vector2F normal, out float penetration, out Vector2F point)
        {
            bool overlaps = CircleVsAabb(center, radius, box, out normal, out penetration, out point);
            bool centerInside = center.X >= box.MinX && center.X <= box.MaxX && center.Y >= box.MinY &&
                                center.Y <= box.MaxY;
            if (overlaps && !centerInside)
            {
                TryDirectedEscape(center, previous, radius, box, hint, true, out normal, out penetration, out point);
                return true;
            }

            if (Vec.IsFinite(previous) && TryDirectedEscape(center, previous, radius, box, hint, true,
                    out normal, out penetration, out point))
            {
                return true;
            }

            if (overlaps)
            {
                return true;
            }

            normal = Vec.Zero;
            penetration = 0f;
            point = Vec.Zero;
            return false;
        }

        /// <summary>
        /// Tries the directed escape using the specified center
        /// </summary>
        /// <param name="center">The center</param>
        /// <param name="previous">The previous</param>
        /// <param name="radius">The radius</param>
        /// <param name="box">The box</param>
        /// <param name="hint">The hint</param>
        /// <param name="horizontalReach">The horizontal reach</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool TryDirectedEscape(Vector2F center, Vector2F previous, float radius, Aabb box,
            Vector2F hint, bool horizontalReach, out Vector2F normal, out float penetration, out Vector2F point)
        {
            normal = Vec.Zero;
            penetration = 0f;
            point = Vec.Zero;
            if (!Vec.IsFinite(previous))
            {
                return false;
            }

            bool withinX = center.X >= box.MinX - radius && center.X <= box.MaxX + radius;
            bool withinY = center.Y >= box.MinY - radius && center.Y <= box.MaxY + radius;
            float offsetX = Vec.Clamp(center.X, box.MinX, box.MaxX);
            float offsetY = Vec.Clamp(center.Y, box.MinY, box.MaxY);

            // Determine side from previous position relative to box faces, so a particle resting/pushed
            // from above can never be ejected through the opposite side of a solid platform.
            if (withinX && previous.Y <= box.MinY + 0.5f && center.Y >= box.MinY - radius)
            {
                normal = new Vector2F(0f, -1f);
                penetration = center.Y - (box.MinY - radius);
                point = new Vector2F(offsetX, box.MinY);
                return penetration > 0f;
            }

            if (withinX && previous.Y >= box.MaxY - 0.5f && center.Y <= box.MaxY + radius)
            {
                normal = new Vector2F(0f, 1f);
                penetration = (box.MaxY + radius) - center.Y;
                point = new Vector2F(offsetX, box.MaxY);
                return penetration > 0f;
            }

            if (withinY && previous.X <= box.MinX + 0.5f && center.X >= box.MinX - radius)
            {
                normal = new Vector2F(-1f, 0f);
                penetration = center.X - (box.MinX - radius);
                point = new Vector2F(box.MinX, offsetY);
                return penetration > 0f;
            }

            if (withinY && previous.X >= box.MaxX - 0.5f && center.X <= box.MaxX + radius)
            {
                normal = new Vector2F(1f, 0f);
                penetration = (box.MaxX + radius) - center.X;
                point = new Vector2F(box.MaxX, offsetY);
                return penetration > 0f;
            }

            if (horizontalReach && center.X >= box.MinX && center.X <= box.MaxX && center.Y >= box.MinY &&
                center.Y <= box.MaxY)
            {
                if (Vec.LengthSquared(hint) > 1e-6f)
                {
                    Vector2F h = Vec.Normalize(hint);
                    float bestDot = -2f;
                    normal = new Vector2F(0f, -1f);
                    penetration = center.Y - (box.MinY - radius);
                    point = new Vector2F(center.X, box.MinY);
                    bestDot = Vec.Dot(normal, h);
                    float d = Vec.Dot(new Vector2F(0f, 1f), h);
                    if (d > bestDot)
                    {
                        bestDot = d;
                        normal = new Vector2F(0f, 1f);
                        penetration = (box.MaxY + radius) - center.Y;
                        point = new Vector2F(center.X, box.MaxY);
                    }

                    d = Vec.Dot(new Vector2F(-1f, 0f), h);
                    if (d > bestDot)
                    {
                        bestDot = d;
                        normal = new Vector2F(-1f, 0f);
                        penetration = center.X - (box.MinX - radius);
                        point = new Vector2F(box.MinX, center.Y);
                    }

                    d = Vec.Dot(new Vector2F(1f, 0f), h);
                    if (d > bestDot)
                    {
                        normal = new Vector2F(1f, 0f);
                        penetration = (box.MaxX + radius) - center.X;
                        point = new Vector2F(box.MaxX, center.Y);
                    }

                    return penetration > 0f;
                }

                // Previously inside: fall back to nearest face.
                float left = center.X - box.MinX;
                float right = box.MaxX - center.X;
                float top = center.Y - box.MinY;
                float bottom = box.MaxY - center.Y;
                float min = left;
                normal = new Vector2F(-1f, 0f);
                if (right < min) { min = right; normal = new Vector2F(1f, 0f); }
                if (top < min) { min = top; normal = new Vector2F(0f, -1f); }
                if (bottom < min) { min = bottom; normal = new Vector2F(0f, 1f); }
                penetration = min + radius;
                point = new Vector2F(offsetX, offsetY);
                return penetration > 0f;
            }

            return false;
        }

        /// <summary>
        /// Circles the vs aabb using the specified center
        /// </summary>
        /// <param name="center">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="box">The box</param>
        /// <param name="normal">The normal</param>
        /// <param name="penetration">The penetration</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool CircleVsAabb(Vector2F center, float radius, Aabb box, out Vector2F normal,
            out float penetration, out Vector2F point)
        {
            Vector2F closest = box.ClampPoint(center);
            float dx = center.X - closest.X;
            float dy = center.Y - closest.Y;
            float distSq = dx * dx + dy * dy;
            if (distSq > 1e-10f)
            {
                if (distSq >= radius * radius)
                {
                    normal = Vec.Zero;
                    penetration = 0f;
                    point = Vec.Zero;
                    return false;
                }

                float dist = (float) Math.Sqrt(distSq);
                normal = new Vector2F(dx / dist, dy / dist);
                penetration = radius - dist;
                point = closest;
                return true;
            }

            // Center is inside the box: push out through nearest face.
            float left = center.X - box.MinX;
            float right = box.MaxX - center.X;
            float top = center.Y - box.MinY;
            float bottom = box.MaxY - center.Y;
            float min = left;
            normal = new Vector2F(-1f, 0f);
            if (right < min)
            {
                min = right;
                normal = new Vector2F(1f, 0f);
            }

            if (top < min)
            {
                min = top;
                normal = new Vector2F(0f, -1f);
            }

            if (bottom < min)
            {
                min = bottom;
                normal = new Vector2F(0f, 1f);
            }

            penetration = radius + Math.Max(0f, min);
            point = new Vector2F(center.X - normal.X * min, center.Y - normal.Y * min);
            return true;
        }

        /// <summary>
        /// Aabbs the overlap using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private static bool AabbOverlap(Aabb a, Aabb b)
        {
            return a.MinX < b.MaxX && a.MaxX > b.MinX && a.MinY < b.MaxY && a.MaxY > b.MinY;
        }

        /// <summary>
        /// Applies the body contact flags using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="normal">The normal</param>
        /// <param name="other">The other</param>
        private static void ApplyBodyContactFlags(PhysicsBody body, Vector2F normal, PhysicsBody other)
        {
            body.ContactCount++;
            body.LastContactNormal = normal;
            if (normal.Y < -0.5f)
            {
                body.IsGrounded = true;
                body.SupportBody = other;
            }
        }

        /// <summary>
        /// Records the contact using the specified contact
        /// </summary>
        /// <param name="contact">The contact</param>
        private void RecordContact(PhysicsContact contact)
        {
            if (_contacts.Count >= 512)
            {
                return;
            }

            _contacts.Add(contact);
        }

        /// <summary>
        /// Adds the to cell using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="collider">The collider</param>
        private void AddToCell(long key, StaticCollider collider)
        {
            if (!_staticGrid.TryGetValue(key, out List<StaticCollider> list))
            {
                list = new List<StaticCollider>();
                _staticGrid[key] = list;
            }

            list.Add(collider);
        }

        /// <summary>
        /// Keys the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The long</returns>
        private static long Key(int x, int y)
        {
            return ((long) x << 32) ^ (uint) y;
        }
    }
}
