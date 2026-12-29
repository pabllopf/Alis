// --------------------------------------------------------------------------
//  File:PhysicsWorld.cs
//  Alis: SPHERICAL - deterministic fixed-step 2D physics: bodies, OBB/circle collisions, friction, restitution, gravity zones, contacts and constraints
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public sealed class PhysicsBody
    {
        public int Id;
        public BodyShape Shape = BodyShape.Circle;
        public MaterialType Material = MaterialType.Stone;
        public bool IsStatic;
        public bool IsKinematic;
        public bool IsDynamic;
        public bool IsPlayer;
        public bool Enabled = true;
        public string Tag = string.Empty;
        public object UserData;
        public float X, Y;
        public float PrevX, PrevY;
        public float VX, VY;
        public float AX, AY;
        public float Radius = 16f;
        public float HalfWidth = 16f;
        public float HalfHeight = 16f;
        public float Mass = 1f;
        public float InvMass = 1f;
        public float Rotation;
        public float Friction = 0.6f;
        public float FrictionScale = 1f;
        public float Restitution = 0.15f;
        public float RollingScale = 1f;
        public float LinearDamping = 0.01f;
        public float GravityScale = 1f;
        public bool AffectedByGravity = true;
        public bool Magnetic;
        public bool Collides = true;
        public bool CanBeBroken;
        public float BreakHealth = 1f;
        public bool Grounded;
        public PhysicsBody IgnoreBody;
        public float GroundNX, GroundNY = -1f;
        public PhysicsBody SupportBody;
        public MaterialType GroundMaterial = MaterialType.Stone;
        public float KinematicDeltaX, KinematicDeltaY;
        public float KinematicVX, KinematicVY;
        public float CollisionRadius;
        public float Area;

        public float MinX => Shape == BodyShape.Circle ? X - Radius : X - HalfWidth;
        public float MaxX => Shape == BodyShape.Circle ? X + Radius : X + HalfWidth;
        public float MinY => Shape == BodyShape.Circle ? Y - Radius : Y - HalfHeight;
        public float MaxY => Shape == BodyShape.Circle ? Y + Radius : Y + HalfHeight;

        public void SetMass(float mass)
        {
            Mass = Math.Max(0.05f, mass);
            InvMass = IsDynamic ? 1f / Mass : 0f;
        }

        public void SetKinematicDelta(WorldVec delta)
        {
            KinematicDeltaX = delta.X; KinematicDeltaY = delta.Y;
        }
    }

    public struct WorldVec
    {
        public float X, Y;
        public WorldVec(float x, float y) { X = x; Y = y; }
        public static readonly WorldVec Zero = new WorldVec(0f, 0f);
    }

    public sealed class GravityZone
    {
        public int Id;
        public float X, Y, Width, Height;
        public GravityZoneMode Mode = GravityZoneMode.Normal;
        public float CustomX, CustomY;
        public float Strength = 1f;
        public int Priority;
        public string Tag = string.Empty;

        public bool Contains(float px, float py)
        {
            return px >= X && px <= X + Width && py >= Y && py <= Y + Height;
        }
    }

    public sealed class RopeLink
    {
        public PhysicsBody BodyA;
        public PhysicsBody BodyB;
        public float AnchorAX, AnchorAY;
        public float AnchorBX, AnchorBY;
        public bool HasAnchorA, HasAnchorB;
        public float MaxLength = 180f;
        public float Stiffness = 0.65f;
        public float Damping = 0.16f;
        public float Thickness = 3f;
        public int ColorRgb = 0xC8B48C;
    }

    public sealed class ImpactEvent
    {
        public PhysicsBody BodyA;
        public PhysicsBody BodyB;
        public float X, Y;
        public float NormalX, NormalY;
        public float Speed;
        public float Impulse;
        public MaterialType MaterialA;
        public MaterialType MaterialB;
        public bool IsBounce;
        public bool IsLanding;
    }

    public sealed class PhysicsWorld
    {
        private const float Slop = 0.02f;
        private const float CorrectionPercent = 0.86f;
        private const int SolverIterations = 3;
        private const float BounceThreshold = 58f;
        private const float MaxSpeed = 1650f;

        private struct Manifold
        {
            public PhysicsBody A, B;
            public float NX, NY, Penetration;
        }

        private readonly List<PhysicsBody> _bodies = new List<PhysicsBody>();
        private readonly List<Manifold> _manifolds = new List<Manifold>();
        private readonly List<GravityZone> _zones = new List<GravityZone>();
        private readonly List<RopeLink> _ropes = new List<RopeLink>();
        private readonly List<ImpactEvent> _impacts = new List<ImpactEvent>();
        private int _nextId = 1;
        private int _nextZoneId = 1;
        private bool _breakRequested;

        public float GravityX, GravityY = SphericalConstants.DefaultGravity;
        public int SubSteps = 2;
        public IReadOnlyList<PhysicsBody> Bodies => _bodies;
        public IReadOnlyList<GravityZone> Zones => _zones;
        public IReadOnlyList<RopeLink> Ropes => _ropes;
        public IReadOnlyList<ImpactEvent> Impacts => _impacts;
        public int LastContactCount { get; private set; }
        public int StepCount { get; private set; }
        public bool BreakRequested => _breakRequested;
        public PhysicsBody PlayerBody { get; private set; }

        public PhysicsBody AddCircle(float x, float y, float radius, MaterialType material, bool isDynamic = false, bool player = false)
        {
            PhysicsBody b = new PhysicsBody
            {
                Id = _nextId++, Shape = BodyShape.Circle, Material = material, X = x, Y = y, PrevX = x, PrevY = y,
                Radius = radius, IsStatic = !isDynamic && !player, IsDynamic = isDynamic || player, IsPlayer = player,
                CollisionRadius = radius, Area = (float)Math.PI * radius * radius
            };
            MaterialDef m = MaterialCatalog.Get(material);
            b.Friction = m.Friction; b.Restitution = m.Restitution; b.Magnetic = m.Magnetic;
            b.SetMass(b.IsDynamic ? Math.Max(0.05f, m.Density * (radius * radius) / 324f) : 0f);
            if (player) PlayerBody = b;
            _bodies.Add(b);
            return b;
        }

        public PhysicsBody AddBox(float x, float y, float halfWidth, float halfHeight, MaterialType material, bool isDynamic = false, float rotation = 0f, float? mass = null)
        {
            PhysicsBody b = new PhysicsBody
            {
                Id = _nextId++, Shape = BodyShape.Box, Material = material, X = x, Y = y, PrevX = x, PrevY = y,
                HalfWidth = halfWidth, HalfHeight = halfHeight, Rotation = rotation, IsStatic = !isDynamic, IsDynamic = isDynamic,
                CollisionRadius = Math.Min(halfWidth, halfHeight), Area = halfWidth * halfHeight * 4f
            };
            MaterialDef m = MaterialCatalog.Get(material);
            b.Friction = m.Friction; b.Restitution = m.Restitution; b.Magnetic = m.Magnetic; b.CanBeBroken = m.Breakable;
            float m0 = mass ?? Math.Max(0.15f, (halfWidth * halfHeight * 4f / 1024f) * m.Density * 1.2f);
            b.SetMass(b.IsDynamic ? m0 : 0f);
            _bodies.Add(b);
            return b;
        }

        public void RemoveBody(PhysicsBody body)
        {
            if (body == null) return;
            _bodies.Remove(body);
            _ropes.RemoveAll(r => r.BodyA == body || r.BodyB == body);
            if (PlayerBody == body) PlayerBody = null;
        }

        public void Clear()
        {
            _bodies.Clear(); _zones.Clear(); _ropes.Clear(); _impacts.Clear(); _manifolds.Clear();
            _nextId = 1; _nextZoneId = 1; StepCount = 0; LastContactCount = 0; PlayerBody = null; _breakRequested = false;
            GravityX = 0f; GravityY = SphericalConstants.DefaultGravity; SubSteps = 2;
        }

        public GravityZone AddGravityZone(float x, float y, float width, float height, GravityZoneMode mode, float customX = 0f, float customY = 0f, float strength = 1f, int priority = 0)
        {
            GravityZone z = new GravityZone { Id = _nextZoneId++, X = x, Y = y, Width = width, Height = height, Mode = mode, CustomX = customX, CustomY = customY, Strength = strength, Priority = priority };
            _zones.Add(z);
            return z;
        }

        public RopeLink AddRope(PhysicsBody a, PhysicsBody b, float maxLength, bool hasAnchorA = false, float ax = 0f, float ay = 0f, bool hasAnchorB = false, float bx = 0f, float by = 0f)
        {
            RopeLink rope = new RopeLink { BodyA = a, BodyB = b, MaxLength = maxLength, HasAnchorA = hasAnchorA, HasAnchorB = hasAnchorB, AnchorAX = ax, AnchorAY = ay, AnchorBX = bx, AnchorBY = by };
            _ropes.Add(rope);
            return rope;
        }

        public WorldVec GravityFor(PhysicsBody body, float x, float y)
        {
            GravityZone best = null;
            for (int i = 0; i < _zones.Count; i++)
            {
                GravityZone z = _zones[i];
                if (!z.Contains(x, y)) continue;
                if (best == null || z.Priority >= best.Priority) best = z;
            }
            float gx, gy;
            if (best == null) { gx = GravityX; gy = GravityY; }
            else
            {
                switch (best.Mode)
                {
                    case GravityZoneMode.Low: gx = GravityX * 0.35f * best.Strength; gy = GravityY * 0.35f * best.Strength; break;
                    case GravityZoneMode.High: gx = GravityX * 1.85f * best.Strength; gy = GravityY * 1.85f * best.Strength; break;
                    case GravityZoneMode.Zero: gx = 0f; gy = 0f; break;
                    case GravityZoneMode.Inverted: gx = -GravityX * best.Strength; gy = -GravityY * best.Strength; break;
                    case GravityZoneMode.Right: gx = Math.Abs(GravityY) * best.Strength; gy = 0f; break;
                    case GravityZoneMode.Left: gx = -Math.Abs(GravityY) * best.Strength; gy = 0f; break;
                    case GravityZoneMode.Custom: gx = best.CustomX * best.Strength; gy = best.CustomY * best.Strength; break;
                    default: gx = GravityX * best.Strength; gy = GravityY * best.Strength; break;
                }
            }
            if (!body.AffectedByGravity) return WorldVec.Zero;
            float gs = body.GravityScale;
            return new WorldVec(gx * gs, gy * gs);
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            _impacts.Clear();
            int sub = Math.Max(1, SubSteps);
            float h = dt / sub;
            for (int s = 0; s < sub; s++) SubStep(h, s == 0);
            for (int i = 0; i < _bodies.Count; i++)
            {
                PhysicsBody b = _bodies[i];
                if (b.IsDynamic) { b.AX = 0f; b.AY = 0f; }
            }
            StepCount++;
        }

        private void SubStep(float dt, bool firstSubStep)
        {
            int n = _bodies.Count;
            // Carry bodies resting on kinematic platforms.
            for (int i = 0; i < n; i++)
            {
                PhysicsBody b = _bodies[i];
                if (!b.IsDynamic || b.SupportBody == null || !b.SupportBody.IsKinematic) continue;
                b.X += b.SupportBody.KinematicDeltaX / Math.Max(1, SubSteps);
                b.Y += b.SupportBody.KinematicDeltaY / Math.Max(1, SubSteps);
            }
            // Integrate velocities and positions.
            for (int i = 0; i < n; i++)
            {
                PhysicsBody b = _bodies[i];
                b.PrevX = b.X; b.PrevY = b.Y;
                b.Grounded = false; b.SupportBody = null;
                if (!b.IsDynamic || !b.Enabled) continue;
                WorldVec g = GravityFor(b, b.X, b.Y);
                float ax = g.X + b.AX;
                float ay = g.Y + b.AY;
                b.VX += ax * dt; b.VY += ay * dt;
                float damping = Math.Max(0f, 1f - b.LinearDamping * dt);
                b.VX *= damping; b.VY *= damping;
                float sp = (float)Math.Sqrt(b.VX * b.VX + b.VY * b.VY);
                if (sp > MaxSpeed) { float k = MaxSpeed / sp; b.VX *= k; b.VY *= k; }
                b.X += b.VX * dt; b.Y += b.VY * dt;
            }
            // Iterative collision solve.
            for (int iter = 0; iter < SolverIterations; iter++)
            {
                BuildManifolds();
                for (int m = 0; m < _manifolds.Count; m++) ResolveManifold(_manifolds[m], iter);
            }
            ApplyRopes(dt);
            // Rolling resistance and grounded damping for circles.
            for (int i = 0; i < n; i++)
            {
                PhysicsBody b = _bodies[i];
                if (!b.IsDynamic || !b.Enabled || !b.Grounded) continue;
                WorldVec g = GravityFor(b, b.X, b.Y);
                float gm = (float)Math.Sqrt(g.X * g.X + g.Y * g.Y);
                if (gm < 1f) continue;
                float gx = g.X / gm, gy = g.Y / gm;
                float tangentX = -gy, tangentY = gx;
                float vt = b.VX * tangentX + b.VY * tangentY;
                MaterialDef mat = MaterialCatalog.Get(b.GroundMaterial);
                float rolling = mat.RollingResistance * b.RollingScale * (b.IsPlayer ? 1f : 1.2f);
                float decel = rolling * 2400f * dt;
                if (Math.Abs(vt) <= decel) { b.VX -= tangentX * vt; b.VY -= tangentY * vt; }
                else { b.VX -= tangentX * Math.Sign(vt) * decel; b.VY -= tangentY * Math.Sign(vt) * decel; }
                // Adhesive surfaces strongly resist sliding/rolling while still allowing powered drive.
                if (mat.Adhesive)
                {
                    float adhere = 160f * dt;
                    float sp = (float)Math.Sqrt(b.VX * b.VX + b.VY * b.VY);
                    if (sp > 0.01f) { float k = Math.Max(0f, (sp - adhere) / sp); b.VX *= k; b.VY *= k; }
                }
            }
            LastContactCount = _manifolds.Count;
        }

        private void BuildManifolds()
        {
            _manifolds.Clear();
            int n = _bodies.Count;
            for (int i = 0; i < n; i++)
            {
                PhysicsBody a = _bodies[i];
                if (!a.Enabled || !a.Collides) continue;
                for (int j = i + 1; j < n; j++)
                {
                    PhysicsBody b = _bodies[j];
                    if (!b.Enabled || !b.Collides) continue;
                    if (a.IgnoreBody == b || b.IgnoreBody == a) continue;
                    if (!a.IsDynamic && !b.IsDynamic) continue;
                    if (a.IsStatic && b.IsStatic) continue;
                    float reach = (a.Shape == BodyShape.Circle ? a.Radius : Math.Max(a.HalfWidth, a.HalfHeight)) + (b.Shape == BodyShape.Circle ? b.Radius : Math.Max(b.HalfWidth, b.HalfHeight));
                    float dx = b.X - a.X, dy = b.Y - a.Y;
                    if (dx * dx + dy * dy > (reach + 24f) * (reach + 24f)) continue;
                    if (a.Shape == BodyShape.Circle && b.Shape == BodyShape.Circle)
                    {
                        if (CircleCircle(a, b, out Manifold m)) _manifolds.Add(m);
                    }
                    else if (a.Shape == BodyShape.Circle && b.Shape == BodyShape.Box)
                    {
                        if (CircleBox(a, b, out Manifold m)) _manifolds.Add(m);
                    }
                    else if (a.Shape == BodyShape.Box && b.Shape == BodyShape.Circle)
                    {
                        if (CircleBox(b, a, out Manifold m)) { m.A = a; m.B = b; m.NX = -m.NX; m.NY = -m.NY; _manifolds.Add(m); }
                    }
                    else
                    {
                        if (BoxBox(a, b, out Manifold m)) _manifolds.Add(m);
                    }
                }
            }
        }

        private static bool CircleCircle(PhysicsBody a, PhysicsBody b, out Manifold m)
        {
            m = default;
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float rsum = a.Radius + b.Radius;
            float d2 = dx * dx + dy * dy;
            if (d2 >= rsum * rsum) return false;
            float dist = (float)Math.Sqrt(d2);
            float nx = 0f, ny = -1f;
            if (dist > 0.0001f) { nx = dx / dist; ny = dy / dist; }
            m = new Manifold { A = a, B = b, NX = nx, NY = ny, Penetration = rsum - dist };
            return true;
        }

        private static bool CircleBox(PhysicsBody circle, PhysicsBody box, out Manifold m)
        {
            m = default;
            float cos = (float)Math.Cos(box.Rotation), sin = (float)Math.Sin(box.Rotation);
            float dx = circle.X - box.X, dy = circle.Y - box.Y;
            float lx = dx * cos + dy * sin;
            float ly = -dx * sin + dy * cos;
            float cx = Math.Max(-box.HalfWidth, Math.Min(box.HalfWidth, lx));
            float cy = Math.Max(-box.HalfHeight, Math.Min(box.HalfHeight, ly));
            float dlx = lx - cx, dly = ly - cy;
            float dist2 = dlx * dlx + dly * dly;
            float nx, ny, pen;
            if (dist2 > 0.000001f)
            {
                if (dist2 >= circle.Radius * circle.Radius) return false;
                float dist = (float)Math.Sqrt(dist2);
                float lnx = dlx / dist, lny = dly / dist;
                nx = lnx * cos - lny * sin;
                ny = lnx * sin + lny * cos;
                pen = circle.Radius - dist;
            }
            else
            {
                // Circle centre is inside the box: push out through the nearest face.
                float ox = box.HalfWidth - Math.Abs(lx);
                float oy = box.HalfHeight - Math.Abs(ly);
                if (ox < oy)
                {
                    float sign = lx >= 0f ? 1f : -1f;
                    nx = sign * cos; ny = sign * sin; pen = ox + circle.Radius;
                }
                else
                {
                    float sign = ly >= 0f ? 1f : -1f;
                    nx = -sign * sin; ny = sign * cos; pen = oy + circle.Radius;
                }
            }
            // CircleBox returns normal from box to circle; convert to A=circle, B=box => normal circle->box = -n
            m = new Manifold { A = circle, B = box, NX = -nx, NY = -ny, Penetration = pen };
            return true;
        }

        private static bool BoxBox(PhysicsBody a, PhysicsBody b, out Manifold m)
        {
            m = default;
            float ac = (float)Math.Cos(a.Rotation), asn = (float)Math.Sin(a.Rotation);
            float bc = (float)Math.Cos(b.Rotation), bsn = (float)Math.Sin(b.Rotation);
            float[] axes = { ac, asn, -asn, ac, bc, bsn, -bsn, bc };
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float minOverlap = float.MaxValue, bestNx = 0f, bestNy = -1f;
            for (int k = 0; k < 4; k++)
            {
                float axX = axes[k * 2], axY = axes[k * 2 + 1];
                float ra = a.HalfWidth * Math.Abs(axX * ac + axY * asn) + a.HalfHeight * Math.Abs(axX * -asn + axY * ac);
                float rb = b.HalfWidth * Math.Abs(axX * bc + axY * bsn) + b.HalfHeight * Math.Abs(axX * -bsn + axY * bc);
                float dist = dx * axX + dy * axY;
                float overlap = ra + rb - Math.Abs(dist);
                if (overlap <= 0f) return false;
                if (overlap < minOverlap)
                {
                    minOverlap = overlap;
                    float sign = dist >= 0f ? 1f : -1f;
                    bestNx = axX * sign; bestNy = axY * sign;
                }
            }
            m = new Manifold { A = a, B = b, NX = bestNx, NY = bestNy, Penetration = minOverlap };
            return true;
        }

        private void ResolveManifold(Manifold m, int iteration)
        {
            PhysicsBody a = m.A, b = m.B;
            float invA = a.IsDynamic ? a.InvMass : 0f;
            float invB = b.IsDynamic ? b.InvMass : 0f;
            float invSum = invA + invB;
            if (invSum <= 0.000001f) return;
            float nx = m.NX, ny = m.NY;
            float rvx = b.VX - a.VX, rvy = b.VY - a.VY;
            float vn = rvx * nx + rvy * ny;
            float speedBefore = (float)Math.Sqrt(rvx * rvx + rvy * rvy);
            float e = Math.Max(a.Restitution, b.Restitution);
            if (e < 0.02f || Math.Abs(vn) < BounceThreshold) e = 0f;
            float impulseMag = 0f;
            if (vn < 0f)
            {
                impulseMag = -(1f + e) * vn / invSum;
                float ix = nx * impulseMag, iy = ny * impulseMag;
                a.VX -= ix * invA; a.VY -= iy * invA;
                b.VX += ix * invB; b.VY += iy * invB;
                // Coulomb friction.
                rvx = b.VX - a.VX; rvy = b.VY - a.VY;
                float vn2 = rvx * nx + rvy * ny;
                float tx = rvx - vn2 * nx, ty = rvy - vn2 * ny;
                float tl = (float)Math.Sqrt(tx * tx + ty * ty);
                if (tl > 0.0001f)
                {
                    tx /= tl; ty /= tl;
                    float mu = CombinedFriction(a, b);
                    // Circles roll rather than slide: use a reduced sliding friction and rely on rolling resistance for deceleration.
                    if (a.Shape == BodyShape.Circle) mu *= 0.15f;
                    if (b.Shape == BodyShape.Circle) mu *= 0.15f;
                    float jt = -(rvx * tx + rvy * ty) / invSum;
                    float maxF = mu * impulseMag;
                    if (jt > maxF) jt = maxF; else if (jt < -maxF) jt = -maxF;
                    float fx = tx * jt, fy = ty * jt;
                    a.VX -= fx * invA; a.VY -= fy * invA;
                    b.VX += fx * invB; b.VY += fy * invB;
                }
            }
            // Positional correction.
            float corr = Math.Max(m.Penetration - Slop, 0f) * CorrectionPercent / invSum;
            if (corr > 0f)
            {
                a.X -= nx * corr * invA; a.Y -= ny * corr * invA;
                b.X += nx * corr * invB; b.Y += ny * corr * invB;
            }
            // Ground / support detection. Normal points from A to B, so for B the supporting normal is +n; for A it is -n.
            float gravX = 0f, gravY = 1f;
            if (b.IsDynamic)
            {
                WorldVec gb = GravityFor(b, b.X, b.Y);
                float gl = (float)Math.Sqrt(gb.X * gb.X + gb.Y * gb.Y);
                if (gl > 1f) { gravX = gb.X / gl; gravY = gb.Y / gl; } else { gravX = 0f; gravY = 1f; }
                if (nx * -gravX + ny * -gravY > 0.52f) MarkGrounded(b, a, nx, ny);
            }
            if (a.IsDynamic)
            {
                WorldVec ga = GravityFor(a, a.X, a.Y);
                float gl = (float)Math.Sqrt(ga.X * ga.X + ga.Y * ga.Y);
                if (gl > 1f) { gravX = ga.X / gl; gravY = ga.Y / gl; } else { gravX = 0f; gravY = 1f; }
                if (-nx * -gravX + -ny * -gravY > 0.52f) MarkGrounded(a, b, -nx, -ny);
            }
            if (iteration == 0 && impulseMag > 0.01f)
            {
                _impacts.Add(new ImpactEvent
                {
                    BodyA = a, BodyB = b, X = (a.X * invA + b.X * invB) / invSum, Y = (a.Y * invA + b.Y * invB) / invSum,
                    NormalX = nx, NormalY = ny, Speed = speedBefore, Impulse = impulseMag,
                    MaterialA = a.Material, MaterialB = b.Material, IsBounce = e > 0.35f && Math.Abs(vn) > BounceThreshold
                });
            }
            if (b.IsDynamic && m.Penetration > 0.2f && MaterialCatalog.Get(b.Material).Breakable && b.CanBeBroken && Math.Abs(vn) > 420f) _breakRequested = true;
            if (a.IsDynamic && m.Penetration > 0.2f && MaterialCatalog.Get(a.Material).Breakable && a.CanBeBroken && Math.Abs(vn) > 420f) _breakRequested = true;
        }

        private static void MarkGrounded(PhysicsBody body, PhysicsBody support, float nx, float ny)
        {
            if (body.Grounded) return;
            body.Grounded = true;
            body.GroundNX = nx; body.GroundNY = ny;
            body.GroundMaterial = support.Material;
            if (support.IsKinematic) body.SupportBody = support;
        }

        private static float CombinedFriction(PhysicsBody a, PhysicsBody b)
        {
            float fa = a.IsPlayer ? MaterialCatalog.Get(b.Material).Friction * a.FrictionScale : a.Friction;
            float fb = b.IsPlayer ? MaterialCatalog.Get(a.Material).Friction * b.FrictionScale : b.Friction;
            return (float)Math.Sqrt(Math.Max(0.001f, fa) * Math.Max(0.001f, fb));
        }

        public void ClearBreakFlag() => _breakRequested = false;

        private void ApplyRopes(float dt)
        {
            for (int i = 0; i < _ropes.Count; i++)
            {
                RopeLink r = _ropes[i];
                if (r.BodyA == null && r.BodyB == null) continue;
                float ax = r.BodyA != null ? r.BodyA.X : r.AnchorAX;
                float ay = r.BodyA != null ? r.BodyA.Y : r.AnchorAY;
                float bx = r.BodyB != null ? r.BodyB.X : r.AnchorBX;
                float by = r.BodyB != null ? r.BodyB.Y : r.AnchorBY;
                float dx = bx - ax, dy = by - ay;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist <= r.MaxLength || dist < 0.001f) continue;
                float nx = dx / dist, ny = dy / dist;
                float invA = r.BodyA != null && r.BodyA.IsDynamic ? r.BodyA.InvMass : 0f;
                float invB = r.BodyB != null && r.BodyB.IsDynamic ? r.BodyB.InvMass : 0f;
                float invSum = invA + invB;
                if (invSum <= 0f) continue;
                float excess = dist - r.MaxLength;
                float corr = excess * r.Stiffness / invSum;
                if (r.BodyA != null && invA > 0f) { r.BodyA.X += nx * corr * invA; r.BodyA.Y += ny * corr * invA; }
                if (r.BodyB != null && invB > 0f) { r.BodyB.X -= nx * corr * invB; r.BodyB.Y -= ny * corr * invB; }
                float rvx = (r.BodyB != null && r.BodyB.IsDynamic ? r.BodyB.VX : 0f) - (r.BodyA != null && r.BodyA.IsDynamic ? r.BodyA.VX : 0f);
                float rvy = (r.BodyB != null && r.BodyB.IsDynamic ? r.BodyB.VY : 0f) - (r.BodyA != null && r.BodyA.IsDynamic ? r.BodyA.VY : 0f);
                float vn = rvx * nx + rvy * ny;
                if (vn > 0f)
                {
                    float j = vn * (1f - r.Damping) / invSum;
                    if (r.BodyA != null && invA > 0f) { r.BodyA.VX += nx * j * invA; r.BodyA.VY += ny * j * invA; }
                    if (r.BodyB != null && invB > 0f) { r.BodyB.VX -= nx * j * invB; r.BodyB.VY -= ny * j * invB; }
                }
            }
        }

        public bool OverlapCircle(float x, float y, float radius, PhysicsBody body)
        {
            if (body == null || !body.Enabled) return false;
            if (body.Shape == BodyShape.Circle) { float dx = body.X - x, dy = body.Y - y; return dx * dx + dy * dy <= (radius + body.Radius) * (radius + body.Radius); }
            float cos = (float)Math.Cos(body.Rotation), sin = (float)Math.Sin(body.Rotation);
            float lx = (x - body.X) * cos + (y - body.Y) * sin, ly = -(x - body.X) * sin + (y - body.Y) * cos;
            float cx = Math.Max(-body.HalfWidth, Math.Min(body.HalfWidth, lx)), cy = Math.Max(-body.HalfHeight, Math.Min(body.HalfHeight, ly));
            float dx2 = lx - cx, dy2 = ly - cy;
            return dx2 * dx2 + dy2 * dy2 <= radius * radius;
        }
    }
}
