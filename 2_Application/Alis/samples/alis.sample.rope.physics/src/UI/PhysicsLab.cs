// --------------------------------------------------------------------------
//  File:PhysicsLab.cs
//  Alis: ROPEBOUND - Physics Adventure - PHYSICS LAB sandbox tools and parameters
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Free-form physics sandbox logic. Creates/deletes ropes, pendulums, boxes, weights,
    ///     anchors and pulley systems, exposes real-time gravity/mass/stiffness/elasticity/
    ///     damping/length/segment/iteration controls and supports pause + single stepping.
    /// </summary>
    public sealed class PhysicsLab
    {
        /// <summary>
        /// The anchor point
        /// </summary>
        private readonly List<AnchorPoint> _anchors = new List<AnchorPoint>();
        /// <summary>
        /// The pendulum
        /// </summary>
        private readonly List<Pendulum> _pendulums = new List<Pendulum>();
        /// <summary>
        /// The pulley
        /// </summary>
        private readonly List<Pulley> _pulleys = new List<Pulley>();
        /// <summary>
        /// The physics body
        /// </summary>
        private readonly List<PhysicsBody> _labBodies = new List<PhysicsBody>();
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;
        /// <summary>
        /// The has pending rope start
        /// </summary>
        private bool _hasPendingRopeStart;
        /// <summary>
        /// The pending rope start
        /// </summary>
        private Vector2F _pendingRopeStart;

        /// <summary>Initializes the lab.</summary>
        public PhysicsLab(PhysicsWorld world, RopeManager ropes, ConstraintSolver solver)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            Ropes = ropes ?? throw new ArgumentNullException(nameof(ropes));
            Solver = solver ?? throw new ArgumentNullException(nameof(solver));
        }

        /// <summary>Gets physics world.</summary>
        public PhysicsWorld World { get; }

        /// <summary>Gets rope manager.</summary>
        public RopeManager Ropes { get; }

        /// <summary>Gets constraint solver.</summary>
        public ConstraintSolver Solver { get; }

        /// <summary>Gets created anchors.</summary>
        public IReadOnlyList<AnchorPoint> Anchors => _anchors;

        /// <summary>Gets created pendulums.</summary>
        public IReadOnlyList<Pendulum> Pendulums => _pendulums;

        /// <summary>Gets created pulleys.</summary>
        public IReadOnlyList<Pulley> Pulleys => _pulleys;

        /// <summary>Gets lab-created bodies.</summary>
        public IReadOnlyList<PhysicsBody> LabBodies => _labBodies;

        /// <summary>Gets or sets selected tool.</summary>
        public LabTool SelectedTool { get; private set; } = LabTool.Rope;

        /// <summary>Gets or sets whether lab simulation is paused.</summary>
        public bool Paused { get; set; }

        /// <summary>Gets whether a rope start click is pending.</summary>
        public bool HasPendingRopeStart => _hasPendingRopeStart;

        /// <summary>Gets pending rope start position.</summary>
        public Vector2F PendingRopeStart => _pendingRopeStart;

        /// <summary>Gets or sets gravity parameter.</summary>
        public float Gravity { get; set; } = RopeConfig.DefaultGravity;

        /// <summary>Gets or sets creation mass parameter.</summary>
        public float Mass { get; set; } = RopeConfig.LabDefaultMass;

        /// <summary>Gets or sets rope stiffness parameter.</summary>
        public float Stiffness { get; set; } = 1f;

        /// <summary>Gets or sets rope elasticity parameter.</summary>
        public float Elasticity { get; set; } = 0f;

        /// <summary>Gets or sets rope/body damping parameter.</summary>
        public float Damping { get; set; } = 0.25f;

        /// <summary>Gets or sets rope length parameter.</summary>
        public float Length { get; set; } = RopeConfig.LabDefaultRopeLength;

        /// <summary>Gets or sets rope segment parameter.</summary>
        public int Segments { get; set; } = RopeConfig.LabDefaultRopeSegments;

        /// <summary>Gets or sets solver iterations parameter.</summary>
        public int Iterations { get; set; } = RopeConfig.DefaultSolverIterations;

        /// <summary>Gets parameter row count.</summary>
        public int ParameterCount => 8;

        /// <summary>Clears tracked lab references without touching the physics world.</summary>
        public void ClearTracking()
        {
            _anchors.Clear();
            _pendulums.Clear();
            _pulleys.Clear();
            _labBodies.Clear();
            _nextId = 1;
            _hasPendingRopeStart = false;
        }

        /// <summary>Resets lab scene and recreates floor/walls.</summary>
        public void Reset()
        {
            _anchors.Clear();
            _pendulums.Clear();
            _pulleys.Clear();
            _labBodies.Clear();
            _nextId = 1;
            _hasPendingRopeStart = false;
            Paused = false;
            SelectedTool = LabTool.Rope;
            World.Clear();
            World.Gravity = new Vector2F(0f, Vec.Clamp(Gravity, RopeConfig.MinGravity, RopeConfig.MaxGravity));
            World.SolverIterations = Vec.ClampInt(Iterations, RopeConfig.MinSolverIterations,
                RopeConfig.MaxSolverIterations);
            // Floor and side walls of the sandbox.
            World.AddStaticCollider(Aabb.FromTopLeft(0f, RopeConfig.LabFloorY, RopeConfig.LabWidth,
                RopeConfig.LabHeight - RopeConfig.LabFloorY), style: PlatformStyle.Stone);
            World.AddStaticCollider(Aabb.FromTopLeft(0f, 30f, 8f, RopeConfig.LabFloorY - 30f), style: PlatformStyle.Metal);
            World.AddStaticCollider(Aabb.FromTopLeft(RopeConfig.LabWidth - 8f, 30f, 8f,
                RopeConfig.LabFloorY - 30f), style: PlatformStyle.Metal);
        }

        /// <summary>Selects a tool and clears pending rope start.</summary>
        public void SelectTool(LabTool tool)
        {
            SelectedTool = tool;
            _hasPendingRopeStart = false;
        }

        /// <summary>Handles a click in world coordinates.</summary>
        /// <param name="worldPos">Clicked world position.</param>
        /// <param name="rightClick">True for right click (quick delete).</param>
        public bool Click(Vector2F worldPos, bool rightClick = false)
        {
            Vector2F p = new Vector2F(Vec.Clamp(worldPos.X, 14f, RopeConfig.LabWidth - 14f),
                Vec.Clamp(worldPos.Y, 38f, RopeConfig.LabFloorY - 14f));
            if (rightClick || SelectedTool == LabTool.Delete)
            {
                return DeleteAt(p);
            }

            switch (SelectedTool)
            {
                case LabTool.Rope:
                    if (!_hasPendingRopeStart)
                    {
                        _pendingRopeStart = p;
                        _hasPendingRopeStart = true;
                        return false;
                    }

                    float distance = Vec.Distance(_pendingRopeStart, p);
                    float ropeLength = Vec.Clamp(Math.Max(distance, Length), RopeConfig.MinRopeLength,
                        RopeConfig.MaxRopeLength);
                    RopeType type = Elasticity > 0.35f && Stiffness < 0.85f ? RopeType.Elastic : RopeType.Fixed;
                    AnchorPoint startAnchor = AnchorPoint.CreateStatic(_pendingRopeStart, AnchorKind.Static, 10f);
                    startAnchor.Id = _nextId++;
                    startAnchor.Label = "LAB ANCHOR";
                    AnchorPoint endAnchor = AnchorPoint.CreateStatic(p, AnchorKind.Static, 10f);
                    endAnchor.Id = _nextId++;
                    endAnchor.Label = "LAB ANCHOR";
                    _anchors.Add(startAnchor);
                    _anchors.Add(endAnchor);
                    Rope rope = Ropes.CreateRope(type, startAnchor, endAnchor, ropeLength,
                        Vec.ClampInt(Segments, RopeConfig.MinRopeSegments, RopeConfig.MaxRopeSegments),
                        RopeVisualStyle.Rope, Mass, Stiffness, Elasticity, Damping);
                    if (rope == null)
                    {
                        _anchors.Remove(startAnchor);
                        _anchors.Remove(endAnchor);
                    }

                    _hasPendingRopeStart = false;
                    return rope != null;
                case LabTool.Pendulum:
                    CreatePendulumAt(p);
                    return true;
                case LabTool.Box:
                    CreateBoxAt(p);
                    return true;
                case LabTool.Weight:
                    CreateWeightAt(p);
                    return true;
                case LabTool.Anchor:
                    CreateAnchorAt(p);
                    return true;
                case LabTool.Pulley:
                    CreatePulleyAt(p);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Creates a hanging pendulum with current parameters.</summary>
        public Pendulum CreatePendulumAt(Vector2F position)
        {
            float bobMass = Math.Max(0.4f, Mass * 2.0f);
            Pendulum pendulum = Pendulum.CreateSingleAt(World, Ropes, _nextId++, position,
                Vec.Clamp(Length, 30f, 240f), bobMass, Vec.ClampInt(Segments, 4, RopeConfig.MaxRopeSegments),
                RopeVisualStyle.Chain, BodyShape.Circle, 18f, 18f, BodyKind.PendulumBob, 0.5f, Damping);
            if (pendulum == null)
            {
                return null;
            }

            _pendulums.Add(pendulum);
            if (pendulum.Anchor != null)
            {
                pendulum.Anchor.Id = _nextId++;
                _anchors.Add(pendulum.Anchor);
            }

            return pendulum;
        }

        /// <summary>Creates a lab box with current mass/damping.</summary>
        public PhysicsBody CreateBoxAt(Vector2F position)
        {
            float y = Math.Min(position.Y, RopeConfig.LabFloorY - 17f);
            PhysicsBody body = World.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(position.X, y), 32f,
                32f, Mass);
            if (body == null)
            {
                return null;
            }

            body.Name = "LAB BOX";
            body.Tag = "lab";
            body.Friction = 0.65f;
            body.Restitution = 0.12f;
            body.LinearDamping = Damping;
            body.AngularDamping = Math.Max(0.2f, Damping * 2f);
            _labBodies.Add(body);
            return body;
        }

        /// <summary>Creates a lab weight with current mass/damping.</summary>
        public PhysicsBody CreateWeightAt(Vector2F position)
        {
            float y = Math.Min(position.Y, RopeConfig.LabFloorY - 14f);
            PhysicsBody body = World.CreateBody(BodyKind.LabWeight, BodyShape.Box, new Vector2F(position.X, y), 26f,
                26f, Mass * 2.5f);
            if (body == null)
            {
                return null;
            }

            body.Name = "LAB WEIGHT";
            body.Tag = "lab";
            body.Friction = 0.62f;
            body.Restitution = 0.05f;
            body.LinearDamping = Damping;
            body.AngularDamping = Math.Max(0.2f, Damping * 2f);
            _labBodies.Add(body);
            return body;
        }

        /// <summary>Creates a static anchor at a position.</summary>
        public AnchorPoint CreateAnchorAt(Vector2F position)
        {
            AnchorPoint anchor = AnchorPoint.CreateStatic(position, AnchorKind.Static, 10f);
            anchor.Id = _nextId++;
            anchor.Label = "LAB ANCHOR";
            _anchors.Add(anchor);
            return anchor;
        }

        /// <summary>Creates a fixed pulley with two hanging lab loads.</summary>
        public Pulley CreatePulleyAt(Vector2F position)
        {
            Vector2F wheel = new Vector2F(Vec.Clamp(position.X, 110f, RopeConfig.LabWidth - 110f),
                Vec.Clamp(position.Y, 60f, 150f));
            float leftX = wheel.X - 44f;
            float rightX = wheel.X + 44f;
            float loadY = Math.Min(RopeConfig.LabFloorY - 36f, wheel.Y + 118f);
            PhysicsBody loadA = World.CreateBody(BodyKind.LabBox, BodyShape.Box, new Vector2F(leftX, loadY), 46f, 14f,
                Math.Max(0.2f, Mass * 0.8f));
            PhysicsBody loadB = World.CreateBody(BodyKind.LabWeight, BodyShape.Box, new Vector2F(rightX, loadY), 24f,
                24f, Math.Max(0.2f, Mass * 1.5f));
            if (loadA == null || loadB == null)
            {
                if (loadA != null) World.RemoveBody(loadA);
                if (loadB != null) World.RemoveBody(loadB);
                return null;
            }

            loadA.Name = "PULLEY PLATFORM";
            loadA.Tag = "lab";
            loadA.Friction = 0.7f;
            loadA.LinearDamping = Damping;
            loadA.Pushable = false;
            loadB.Name = "PULLEY WEIGHT";
            loadB.Tag = "lab";
            loadB.Friction = 0.6f;
            loadB.LinearDamping = Damping;
            _labBodies.Add(loadA);
            _labBodies.Add(loadB);
            List<PhysicsEndpoint> path = new List<PhysicsEndpoint>
            {
                PhysicsEndpoint.ForBody(loadA, new Vector2F(0f, -7f), "labPulleyA"),
                PhysicsEndpoint.ForStatic(wheel, "labPulleyWheel"),
                PhysicsEndpoint.ForBody(loadB, new Vector2F(0f, -12f), "labPulleyB")
            };
            Pulley pulley = Pulley.Create(_nextId++, Solver, path, -1f, Stiffness, "LAB PULLEY");
            if (pulley == null)
            {
                World.RemoveBody(loadA);
                World.RemoveBody(loadB);
                _labBodies.Remove(loadA);
                _labBodies.Remove(loadB);
                return null;
            }

            _pulleys.Add(pulley);
            return pulley;
        }

        /// <summary>Deletes nearest rope/anchor/body/pulley around a world point.</summary>
        public bool DeleteAt(Vector2F point)
        {
            float best = 22f;
            int kind = 0; // 1 rope, 2 anchor, 3 body, 4 pulley
            Rope bestRope = null;
            AnchorPoint bestAnchor = null;
            PhysicsBody bestBody = null;
            Pulley bestPulley = null;

            // Prefer selectable scene objects (anchors, bodies, pulley wheels) over ropes so clicking
            // an anchor/body removes that object and its attached ropes rather than just a rope.
            for (int i = 0; i < _anchors.Count; i++)
            {
                float d = Vec.Distance(point, _anchors[i].Position);
                if (d < best)
                {
                    best = d;
                    kind = 2;
                    bestAnchor = _anchors[i];
                }
            }

            for (int i = 0; i < World.Bodies.Count; i++)
            {
                PhysicsBody body = World.Bodies[i];
                if (body.IsBroken)
                {
                    continue;
                }

                float d = Vec.Distance(point, body.Position) - Math.Min(body.HalfWidth, body.HalfHeight) * 0.4f;
                if (body.ContainsPoint(point))
                {
                    d = 0f;
                }

                if (d < best)
                {
                    best = d;
                    kind = 3;
                    bestBody = body;
                }
            }

            for (int i = 0; i < _pulleys.Count; i++)
            {
                Pulley pulley = _pulleys[i];
                for (int p = 1; p < pulley.Points.Count - 1; p++)
                {
                    float d = Vec.Distance(point, pulley.Points[p].Position);
                    if (d < best)
                    {
                        best = d;
                        kind = 4;
                        bestPulley = pulley;
                    }
                }
            }

            if (kind == 0 && Ropes.TryFindBestGrip(point, 20f, out RopeGrip grip) && grip.Distance < best)
            {
                best = grip.Distance;
                kind = 1;
                bestRope = grip.Rope;
            }

            switch (kind)
            {
                case 1:
                    return Ropes.RemoveRope(bestRope.Id);
                case 2:
                    for (int i = _pendulums.Count - 1; i >= 0; i--)
                    {
                        if (_pendulums[i].Anchor == bestAnchor)
                        {
                            _pendulums[i].Remove(World, Ropes);
                            _pendulums.RemoveAt(i);
                        }
                    }

                    for (int r = Ropes.Ropes.Count - 1; r >= 0; r--)
                    {
                        Rope rope = Ropes.Ropes[r];
                        if (rope.AnchorBindings.Exists(b => b.Anchor == bestAnchor))
                        {
                            Ropes.RemoveRope(rope.Id);
                        }
                    }

                    for (int i = 0; i < _pulleys.Count; i++)
                    {
                        Pulley pulley = _pulleys[i];
                        bool uses = false;
                        for (int p = 0; p < pulley.Points.Count; p++)
                        {
                            PhysicsEndpoint ep = pulley.Points[p];
                            if (ep.Body == null && Vec.Distance(ep.Position, bestAnchor.Position) < 0.5f)
                            {
                                uses = true;
                                break;
                            }
                        }

                        if (uses)
                        {
                            pulley.Remove();
                            _pulleys.RemoveAt(i);
                            i--;
                        }
                    }

                    _anchors.Remove(bestAnchor);
                    return true;
                case 3:
                    DeleteBody(bestBody);
                    return true;
                case 4:
                    bestPulley.Remove();
                    _pulleys.Remove(bestPulley);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Advances lab diagnostics/angles after one fixed physics step.</summary>
        public void PostStep(float dt)
        {
            for (int i = 0; i < _pendulums.Count; i++)
            {
                _pendulums[i].Update(dt);
            }

            for (int i = _pendulums.Count - 1; i >= 0; i--)
            {
                if (!_pendulums[i].IsAlive)
                {
                    _pendulums[i].Remove(World, Ropes);
                    _pendulums.RemoveAt(i);
                }
            }

            for (int i = _labBodies.Count - 1; i >= 0; i--)
            {
                if (_labBodies[i].IsBroken)
                {
                    _labBodies.RemoveAt(i);
                }
            }
        }

        /// <summary>Adjusts lab parameter row by direction (-1 or +1).</summary>
        public void AdjustParameter(int row, float direction)
        {
            if (Math.Abs(direction) < 1e-5f)
            {
                return;
            }

            float sign = direction > 0f ? 1f : -1f;
            switch (row)
            {
                case 0:
                    Gravity = Vec.Clamp(Gravity + sign * 40f, RopeConfig.MinGravity, RopeConfig.MaxGravity);
                    World.Gravity = new Vector2F(0f, Gravity);
                    break;
                case 1:
                    Mass = Vec.Clamp(Mass + sign * 0.2f, RopeConfig.MinMass, RopeConfig.MaxMass);
                    break;
                case 2:
                    Stiffness = Vec.Clamp(Stiffness + sign * 0.05f, 0f, 1f);
                    for (int i = 0; i < Ropes.Ropes.Count; i++)
                    {
                        Ropes.Ropes[i].Stiffness = Stiffness;
                    }

                    break;
                case 3:
                    Elasticity = Vec.Clamp(Elasticity + sign * 0.05f, 0f, 0.95f);
                    for (int i = 0; i < Ropes.Ropes.Count; i++)
                    {
                        Ropes.Ropes[i].Elasticity = Elasticity;
                    }

                    break;
                case 4:
                    Damping = Vec.Clamp(Damping + sign * 0.05f, 0f, 1f);
                    for (int i = 0; i < Ropes.Ropes.Count; i++)
                    {
                        Ropes.Ropes[i].Damping = Damping;
                    }

                    break;
                case 5:
                    Length = Vec.Clamp(Length + sign * 10f, RopeConfig.MinRopeLength, RopeConfig.MaxRopeLength);
                    break;
                case 6:
                    Segments = Vec.ClampInt(Segments + (int) sign, RopeConfig.MinRopeSegments, RopeConfig.MaxRopeSegments);
                    break;
                case 7:
                    Iterations = Vec.ClampInt(Iterations + (int) sign, RopeConfig.MinSolverIterations,
                        RopeConfig.MaxSolverIterations);
                    World.SolverIterations = Iterations;
                    break;
            }
        }

        /// <summary>Gets display label for a parameter row.</summary>
        public string GetParameterLabel(int row)
        {
            switch (row)
            {
                case 0: return "GRAVITY";
                case 1: return "MASS";
                case 2: return "STIFFNESS";
                case 3: return "ELASTICITY";
                case 4: return "DAMPING";
                case 5: return "LENGTH";
                case 6: return "SEGMENTS";
                default: return "ITERATIONS";
            }
        }

        /// <summary>Gets formatted value for a parameter row.</summary>
        public string GetParameterValue(int row)
        {
            switch (row)
            {
                case 0: return ((int) Math.Round(Gravity)).ToString();
                case 1: return Mass.ToString("0.0");
                case 2: return Stiffness.ToString("0.00");
                case 3: return Elasticity.ToString("0.00");
                case 4: return Damping.ToString("0.00");
                case 5: return ((int) Math.Round(Length)).ToString();
                case 6: return Segments.ToString();
                default: return Iterations.ToString();
            }
        }

        /// <summary>Gets a normalized 0..1 slider value for a parameter row.</summary>
        public float GetParameterNormalized(int row)
        {
            switch (row)
            {
                case 0:
                    return Clamp01((Gravity - RopeConfig.MinGravity) / (RopeConfig.MaxGravity - RopeConfig.MinGravity));
                case 1:
                    return Clamp01((Mass - RopeConfig.MinMass) / (RopeConfig.MaxMass - RopeConfig.MinMass));
                case 2:
                    return Clamp01(Stiffness / RopeConfig.MaxParameter);
                case 3:
                    return Clamp01(Elasticity / 0.95f);
                case 4:
                    return Clamp01(Damping / RopeConfig.MaxParameter);
                case 5:
                    return Clamp01((Length - RopeConfig.MinRopeLength) / (RopeConfig.MaxRopeLength - RopeConfig.MinRopeLength));
                case 6:
                    return Clamp01((Segments - RopeConfig.MinRopeSegments) /
                                   (float) (RopeConfig.MaxRopeSegments - RopeConfig.MinRopeSegments));
                default:
                    return Clamp01((Iterations - RopeConfig.MinSolverIterations) /
                                   (float) (RopeConfig.MaxSolverIterations - RopeConfig.MinSolverIterations));
            }
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 0f;
            }

            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        /// <summary>Gets display label for a tool.</summary>
        public static string GetToolLabel(LabTool tool)
        {
            switch (tool)
            {
                case LabTool.Rope: return "ROPE";
                case LabTool.Pendulum: return "PENDULUM";
                case LabTool.Box: return "BOX";
                case LabTool.Weight: return "WEIGHT";
                case LabTool.Anchor: return "ANCHOR";
                case LabTool.Pulley: return "PULLEY";
                default: return "DELETE";
            }
        }

        /// <summary>
        /// Deletes the body using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        private void DeleteBody(PhysicsBody body)
        {
            // Remove whole pendulum if body belongs to one.
            for (int i = _pendulums.Count - 1; i >= 0; i--)
            {
                Pendulum pendulum = _pendulums[i];
                if (pendulum.Bobs.Contains(body))
                {
                    pendulum.Remove(World, Ropes);
                    _pendulums.RemoveAt(i);
                    if (pendulum.Anchor != null)
                    {
                        _anchors.Remove(pendulum.Anchor);
                    }

                    return;
                }
            }

            // Remove pulleys referencing this body.
            for (int i = _pulleys.Count - 1; i >= 0; i--)
            {
                Pulley pulley = _pulleys[i];
                bool uses = false;
                for (int p = 0; p < pulley.Points.Count; p++)
                {
                    if (pulley.Points[p].Body == body)
                    {
                        uses = true;
                        break;
                    }
                }

                if (uses)
                {
                    pulley.Remove();
                    _pulleys.RemoveAt(i);
                }
            }

            _labBodies.Remove(body);
            World.RemoveBody(body);
            Solver.RemoveInvalid();
            // Remove ropes that became broken due to body deletion.
            for (int i = Ropes.Ropes.Count - 1; i >= 0; i--)
            {
                if (Ropes.Ropes[i].State == RopeState.Broken)
                {
                    Ropes.RemoveRope(Ropes.Ropes[i].Id);
                }
            }
        }
    }
}
