// --------------------------------------------------------------------------
//  File:PhysicsDebug.cs
//  Alis: ROPEBOUND - Physics Adventure - physics debug visualization
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Tracks debug visualization layers and draws physics diagnostics.</summary>
    public sealed class PhysicsDebug
    {
        /// <summary>All configurable physics debug layers.</summary>
        public static readonly DebugFlag[] AllFlags =
        {
            DebugFlag.Particles,
            DebugFlag.Segments,
            DebugFlag.Constraints,
            DebugFlag.Anchors,
            DebugFlag.Hitboxes,
            DebugFlag.Normals,
            DebugFlag.Velocities,
            DebugFlag.Forces,
            DebugFlag.Mass,
            DebugFlag.Tension,
            DebugFlag.Distances,
            DebugFlag.SolverInfo
        };

        /// <summary>
        /// The length
        /// </summary>
        private readonly bool[] _enabledFlags = new bool[AllFlags.Length];

        /// <summary>Initializes debug layers enabled with the master overlay disabled.</summary>
        public PhysicsDebug()
        {
            ResetAllOn();
        }

        /// <summary>Gets or sets whether the debug overlay is visible.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets whether a debug visualization layer is enabled.</summary>
        public bool IsEnabled(DebugFlag flag)
        {
            int index = IndexOf(flag);
            return index >= 0 && _enabledFlags[index];
        }

        /// <summary>Sets a debug visualization layer state.</summary>
        public void Set(DebugFlag flag, bool enabled)
        {
            int index = IndexOf(flag);
            if (index >= 0)
            {
                _enabledFlags[index] = enabled;
            }
        }

        /// <summary>Toggles a debug visualization layer.</summary>
        public void Toggle(DebugFlag flag)
        {
            int index = IndexOf(flag);
            if (index >= 0)
            {
                _enabledFlags[index] = !_enabledFlags[index];
            }
        }

        /// <summary>Disables every debug visualization layer.</summary>
        public void ResetAllOff()
        {
            Array.Clear(_enabledFlags, 0, _enabledFlags.Length);
        }

        /// <summary>Enables every debug visualization layer.</summary>
        public void ResetAllOn()
        {
            for (int i = 0; i < _enabledFlags.Length; i++)
            {
                _enabledFlags[i] = true;
            }
        }

        /// <summary>Draws all enabled physics debug layers.</summary>
        public void Draw(UiBatch ui, PhysicsWorld world, RopeManager ropes, ConstraintSolver solver, Camera2D camera,
            float alpha, Vector2F screenOffset, IReadOnlyList<AnchorPoint> anchors, PhysicsBody playerBody,
            GrabSystem grab)
        {
            if (ui == null || !Enabled || world == null || camera == null)
            {
                return;
            }

            if (IsEnabled(DebugFlag.Particles))
            {
                DrawParticles(ui, world, camera, alpha, screenOffset);
            }

            if (IsEnabled(DebugFlag.Segments))
            {
                DrawSegments(ui, ropes, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Constraints))
            {
                ConstraintDebug.Draw(ui, solver, ropes, p => Project(camera, p, screenOffset), alpha, true, false,
                    false);
                if (solver == null || solver.Constraints.Count == 0)
                {
                    DrawFallbackLine(ui, new Color(255, 196, 92, 220));
                }
            }

            if (IsEnabled(DebugFlag.Anchors))
            {
                DrawAnchors(ui, anchors, playerBody, grab, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Hitboxes))
            {
                DrawHitboxes(ui, world, playerBody, camera, alpha, screenOffset);
            }

            if (IsEnabled(DebugFlag.Normals))
            {
                DrawNormals(ui, world, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Velocities))
            {
                DrawVelocities(ui, world, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Forces))
            {
                DrawForces(ui, world, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Mass))
            {
                DrawMass(ui, world, camera, alpha, screenOffset);
            }

            if (IsEnabled(DebugFlag.Tension))
            {
                DrawTension(ui, ropes, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.Distances))
            {
                DrawDistances(ui, ropes, camera, screenOffset);
            }

            if (IsEnabled(DebugFlag.SolverInfo))
            {
                DrawSolverInfo(ui, world, ropes, solver);
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="camera">The camera</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="offset">The offset</param>
        private static void DrawParticles(UiBatch ui, PhysicsWorld world, Camera2D camera, float alpha,
            Vector2F offset)
        {
            bool drew = false;
            float a = Vec.Clamp(alpha, 0f, 1f);
            for (int i = 0; i < world.Particles.Count; i++)
            {
                PhysicsParticle particle = world.Particles[i];
                Vector2F worldPos = Vec.Lerp(particle.RenderPreviousPosition, particle.Position, a);
                Vector2F screen = Project(camera, worldPos, offset);
                if (!Vec.IsFinite(screen))
                {
                    continue;
                }

                Color color = particle.Pinned
                    ? new Color(255, 122, 122, 235)
                    : particle.IsRopeParticle
                        ? new Color(120, 232, 255, 220)
                        : new Color(255, 224, 118, 220);
                float size = Math.Max(2f, particle.CollisionRadius * 0.5f);
                ui.Rect(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, color);
                drew = true;
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(120, 232, 255, 220));
            }
        }

        /// <summary>
        /// Draws the segments using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ropes">The ropes</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawSegments(UiBatch ui, RopeManager ropes, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            if (ropes != null)
            {
                for (int r = 0; r < ropes.Ropes.Count; r++)
                {
                    Rope rope = ropes.Ropes[r];
                    if (rope.Segments.Count > 0)
                    {
                        for (int i = 0; i < rope.Segments.Count; i++)
                        {
                            RopeSegment segment = rope.Segments[i];
                            if (TryProjectPair(ui, camera, offset, segment.A.Position, segment.B.Position, 1.4f,
                                    new Color(96, 220, 170, 230)))
                            {
                                drew = true;
                            }
                        }
                    }
                    else
                    {
                        for (int i = 0; i + 1 < rope.Particles.Count; i++)
                        {
                            if (TryProjectPair(ui, camera, offset, rope.Particles[i].Position,
                                    rope.Particles[i + 1].Position, 1.4f, new Color(96, 220, 170, 230)))
                            {
                                drew = true;
                            }
                        }
                    }
                }
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(96, 220, 170, 230));
            }
        }

        /// <summary>
        /// Draws the anchors using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="anchors">The anchors</param>
        /// <param name="playerBody">The player body</param>
        /// <param name="grab">The grab</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawAnchors(UiBatch ui, IReadOnlyList<AnchorPoint> anchors, PhysicsBody playerBody,
            GrabSystem grab, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            if (anchors != null)
            {
                for (int i = 0; i < anchors.Count; i++)
                {
                    AnchorPoint anchor = anchors[i];
                    if (anchor == null)
                    {
                        continue;
                    }

                    Vector2F screen = Project(camera, anchor.GetWorldPosition(), offset);
                    if (!Vec.IsFinite(screen))
                    {
                        continue;
                    }

                    Color color = anchor.IsEnabled
                        ? new Color(255, 166, 88, 235)
                        : new Color(150, 150, 160, 190);
                    float size = Math.Max(6f, anchor.Radius * camera.Zoom * 0.5f);
                    ui.Outline(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, 1.4f, color);
                    ui.Rect(screen.X - 1.5f, screen.Y - 1.5f, 3f, 3f, color);
                    drew = true;
                }
            }

            if (playerBody != null)
            {
                Vector2F playerScreen = Project(camera, playerBody.Position, offset);
                if (Vec.IsFinite(playerScreen))
                {
                    ui.Outline(playerScreen.X - 5f, playerScreen.Y - 5f, 10f, 10f, 1.2f,
                        new Color(120, 255, 168, 230));
                    drew = true;
                }
            }

            if (grab != null && grab.IsGrabbing && grab.Body != null && grab.CurrentRope != null)
            {
                Rope rope = grab.CurrentRope;
                int segmentIndex = Vec.ClampInt(grab.GripSegment, 0, Math.Max(0, rope.Particles.Count - 2));
                if (rope.Particles.Count >= 2)
                {
                    Vector2F grip = Vec.Lerp(rope.Particles[segmentIndex].Position,
                        rope.Particles[segmentIndex + 1].Position, Vec.Clamp(grab.GripT, 0f, 1f));
                    if (TryProjectPair(ui, camera, offset, grab.Body.Position, grip, 1.5f,
                            new Color(255, 230, 120, 235)))
                    {
                        drew = true;
                    }
                }
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(255, 166, 88, 235));
            }
        }

        /// <summary>
        /// Draws the hitboxes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="playerBody">The player body</param>
        /// <param name="camera">The camera</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="offset">The offset</param>
        private static void DrawHitboxes(UiBatch ui, PhysicsWorld world, PhysicsBody playerBody, Camera2D camera,
            float alpha, Vector2F offset)
        {
            bool drew = false;
            float zoom = Math.Max(0.25f, camera.Zoom);
            float a = Vec.Clamp(alpha, 0f, 1f);
            for (int i = 0; i < world.Bodies.Count; i++)
            {
                PhysicsBody body = world.Bodies[i];
                if (body == null || body.IsBroken)
                {
                    continue;
                }

                Vector2F worldPos = Vec.Lerp(body.RenderPreviousPosition, body.Position, a);
                Vector2F screen = Project(camera, worldPos, offset);
                if (!Vec.IsFinite(screen))
                {
                    continue;
                }

                float halfWidth = Math.Max(1f, body.Shape == BodyShape.Circle ? body.Radius : body.HalfWidth) * zoom;
                float halfHeight = Math.Max(1f, body.Shape == BodyShape.Circle ? body.Radius : body.HalfHeight) * zoom;
                Color color = body == playerBody
                    ? new Color(122, 255, 172, 235)
                    : new Color(255, 214, 106, 220);
                ui.Outline(screen.X - halfWidth, screen.Y - halfHeight, halfWidth * 2f, halfHeight * 2f, 1.4f,
                    color);
                drew = true;
            }

            for (int i = 0; i < world.Colliders.Count; i++)
            {
                StaticCollider collider = world.Colliders[i];
                if (collider == null || !collider.Enabled)
                {
                    continue;
                }

                Aabb bounds = collider.Bounds;
                Vector2F min = Project(camera, new Vector2F(bounds.MinX, bounds.MinY), offset);
                Vector2F max = Project(camera, new Vector2F(bounds.MaxX, bounds.MaxY), offset);
                if (!Vec.IsFinite(min) || !Vec.IsFinite(max))
                {
                    continue;
                }

                float x = Math.Min(min.X, max.X);
                float y = Math.Min(min.Y, max.Y);
                float width = Math.Max(1f, Math.Abs(max.X - min.X));
                float height = Math.Max(1f, Math.Abs(max.Y - min.Y));
                ui.Outline(x, y, width, height, 1f, new Color(148, 190, 255, 190));
                drew = true;
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(255, 214, 106, 220));
            }
        }

        /// <summary>
        /// Draws the normals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawNormals(UiBatch ui, PhysicsWorld world, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            IReadOnlyList<PhysicsContact> contacts = world.LastContacts;
            if (contacts != null)
            {
                for (int i = 0; i < contacts.Count; i++)
                {
                    PhysicsContact contact = contacts[i];
                    if (contact == null)
                    {
                        continue;
                    }

                    Vector2F point = Project(camera, contact.Point, offset);
                    if (!Vec.IsFinite(point) || !Vec.IsFinite(contact.Normal))
                    {
                        continue;
                    }

                    Vector2F end = Vec.Add(point, Vec.Mul(contact.Normal, 12f));
                    ui.Line(point.X, point.Y, end.X, end.Y, 1.5f, new Color(255, 100, 100, 235));
                    ui.Rect(point.X - 1.5f, point.Y - 1.5f, 3f, 3f, new Color(255, 100, 100, 235));
                    drew = true;
                }
            }

            for (int i = 0; !drew && i < world.Colliders.Count; i++)
            {
                StaticCollider collider = world.Colliders[i];
                if (collider == null || !collider.Enabled)
                {
                    continue;
                }

                Aabb bounds = collider.Bounds;
                Vector2F top = Project(camera, new Vector2F((bounds.MinX + bounds.MaxX) * 0.5f, bounds.MinY),
                    offset);
                if (!Vec.IsFinite(top))
                {
                    continue;
                }

                ui.Line(top.X, top.Y, top.X, top.Y - 10f, 1.5f, new Color(255, 100, 100, 235));
                drew = true;
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(255, 100, 100, 235));
            }
        }

        /// <summary>
        /// Draws the velocities using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawVelocities(UiBatch ui, PhysicsWorld world, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            float dt = Math.Max(1e-4f, world.CurrentStepDt);
            for (int i = 0; i < world.Bodies.Count; i++)
            {
                PhysicsBody body = world.Bodies[i];
                if (body == null || body.IsBroken)
                {
                    continue;
                }

                Vector2F position = body.Position;
                Vector2F velocity = Vec.Safe(body.GetVelocity(dt), Vec.Zero);
                if (!TryDrawVector(ui, camera, offset, position, velocity, 0.12f, new Color(120, 220, 255, 230)))
                {
                    continue;
                }

                drew = true;
            }

            for (int i = 0; i < world.Particles.Count; i++)
            {
                PhysicsParticle particle = world.Particles[i];
                if (particle == null)
                {
                    continue;
                }

                Vector2F velocity = Vec.Safe(particle.GetVelocity(dt), Vec.Zero);
                if (Vec.LengthSquared(velocity) < 0.01f)
                {
                    continue;
                }

                if (TryDrawVector(ui, camera, offset, particle.Position, velocity, 0.12f,
                        new Color(140, 240, 255, 190)))
                {
                    drew = true;
                }
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(120, 220, 255, 230));
            }
        }

        /// <summary>
        /// Draws the forces using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawForces(UiBatch ui, PhysicsWorld world, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            Vector2F gravity = Vec.Safe(world.Gravity, Vec.Zero);
            for (int i = 0; i < world.Bodies.Count; i++)
            {
                PhysicsBody body = world.Bodies[i];
                if (body == null || body.IsBroken)
                {
                    continue;
                }

                Vector2F force = Vec.Add(Vec.Safe(body.Force, Vec.Zero), Vec.Mul(gravity, Math.Max(0.1f, body.Mass)));
                if (TryDrawVector(ui, camera, offset, body.Position, force, 0.012f, new Color(255, 162, 92, 230)))
                {
                    drew = true;
                }
            }

            for (int i = 0; i < world.Particles.Count; i += 2)
            {
                PhysicsParticle particle = world.Particles[i];
                if (particle == null || particle.Pinned)
                {
                    continue;
                }

                Vector2F force = Vec.Add(Vec.Safe(particle.Force, Vec.Zero),
                    Vec.Mul(gravity, Math.Max(0.1f, particle.Mass)));
                if (TryDrawVector(ui, camera, offset, particle.Position, force, 0.012f,
                        new Color(255, 186, 128, 180)))
                {
                    drew = true;
                }
            }

            if (!drew)
            {
                DrawFallbackLine(ui, new Color(255, 162, 92, 230));
            }
        }

        /// <summary>
        /// Draws the mass using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="camera">The camera</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="offset">The offset</param>
        private static void DrawMass(UiBatch ui, PhysicsWorld world, Camera2D camera, float alpha, Vector2F offset)
        {
            bool drew = false;
            float a = Vec.Clamp(alpha, 0f, 1f);
            for (int i = 0; i < world.Bodies.Count; i++)
            {
                PhysicsBody body = world.Bodies[i];
                if (body == null || body.IsBroken)
                {
                    continue;
                }

                Vector2F worldPos = Vec.Lerp(body.RenderPreviousPosition, body.Position, a);
                Vector2F screen = Project(camera, worldPos, offset);
                if (!Vec.IsFinite(screen))
                {
                    continue;
                }

                string label = string.Format(CultureInfo.InvariantCulture, "{0:0.0}kg", body.Mass);
                ui.Text(label, screen.X + 5f, screen.Y - 8f, new Color(255, 236, 148, 230), 0.55f);
                drew = true;
            }

            for (int i = 0; !drew && i < world.Particles.Count; i++)
            {
                PhysicsParticle particle = world.Particles[i];
                if (particle == null)
                {
                    continue;
                }

                Vector2F screen = Project(camera, particle.Position, offset);
                if (!Vec.IsFinite(screen))
                {
                    continue;
                }

                ui.Text(string.Format(CultureInfo.InvariantCulture, "{0:0.0}", particle.Mass), screen.X + 2f,
                    screen.Y - 7f, new Color(255, 236, 148, 210), 0.5f);
                drew = true;
            }
        }

        /// <summary>
        /// Draws the tension using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ropes">The ropes</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawTension(UiBatch ui, RopeManager ropes, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            if (ropes != null)
            {
                for (int r = 0; r < ropes.Ropes.Count; r++)
                {
                    Rope rope = ropes.Ropes[r];
                    for (int i = 0; i < rope.Segments.Count; i++)
                    {
                        RopeSegment segment = rope.Segments[i];
                        float error = Math.Abs(segment.Error);
                        float tension = Vec.Clamp(rope.Tension / 45f + error / Math.Max(1f, segment.RestLength), 0f,
                            1f);
                        Color color = new Color((int) (90f + 165f * tension), (int) (230f - 120f * tension),
                            (int) (160f - 100f * tension), 230);
                        if (TryProjectPair(ui, camera, offset, segment.A.Position, segment.B.Position,
                                1.5f + tension * 1.8f, color))
                        {
                            drew = true;
                        }
                    }
                }
            }

            if (!drew)
            {
                DrawFallbackText(ui, "TENSION", new Color(255, 152, 110, 230));
            }
        }

        /// <summary>
        /// Draws the distances using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ropes">The ropes</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        private static void DrawDistances(UiBatch ui, RopeManager ropes, Camera2D camera, Vector2F offset)
        {
            bool drew = false;
            if (ropes != null)
            {
                for (int r = 0; r < ropes.Ropes.Count; r++)
                {
                    Rope rope = ropes.Ropes[r];
                    for (int i = 0; i < rope.Segments.Count; i++)
                    {
                        RopeSegment segment = rope.Segments[i];
                        Vector2F a = Project(camera, segment.A.Position, offset);
                        Vector2F b = Project(camera, segment.B.Position, offset);
                        if (!Vec.IsFinite(a) || !Vec.IsFinite(b))
                        {
                            continue;
                        }

                        ui.Line(a.X, a.Y, b.X, b.Y, 1.2f, new Color(164, 228, 150, 220));
                        Vector2F mid = Vec.Lerp(a, b, 0.5f);
                        string label = string.Format(CultureInfo.InvariantCulture, "{0:0}/{1:0}",
                            segment.CurrentLength, segment.RestLength);
                        ui.Text(label, mid.X + 2f, mid.Y - 8f, new Color(214, 246, 196, 225), 0.48f);
                        drew = true;
                    }
                }
            }

            if (!drew)
            {
                DrawFallbackText(ui, "DISTANCE", new Color(164, 228, 150, 220));
            }
        }

        /// <summary>
        /// Draws the solver info using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="ropes">The ropes</param>
        /// <param name="solver">The solver</param>
        private static void DrawSolverInfo(UiBatch ui, PhysicsWorld world, RopeManager ropes, ConstraintSolver solver)
        {
            int constraints = solver != null ? solver.EnabledCount : 0;
            int totalConstraints = solver != null ? solver.Count : 0;
            int ropeCount = ropes != null ? ropes.Ropes.Count : 0;
            string lines = string.Format(CultureInfo.InvariantCulture,
                "SOLVER {0:0.00} MS\nBODIES {1}  PARTICLES {2}\nCONSTRAINTS {3}/{4}  ROPES {5}\nITERATIONS {6}  STEPS {7}",
                world.LastStepMilliseconds, world.Bodies.Count, world.Particles.Count, constraints,
                totalConstraints, ropeCount, world.SolverIterations, world.LastContacts.Count);
            ui.Text(lines, 12f, 66f, new Color(188, 236, 255, 235), 0.58f);
        }

        /// <summary>
        /// Tries the draw vector using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        /// <param name="origin">The origin</param>
        /// <param name="vector">The vector</param>
        /// <param name="scale">The scale</param>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        private static bool TryDrawVector(UiBatch ui, Camera2D camera, Vector2F offset, Vector2F origin,
            Vector2F vector, float scale, Color color)
        {
            Vector2F a = Project(camera, origin, offset);
            if (!Vec.IsFinite(a) || !Vec.IsFinite(vector))
            {
                return false;
            }

            Vector2F delta = Vec.Mul(vector, scale);
            if (Vec.Length(delta) < 1f)
            {
                delta = new Vector2F(1f, 0f);
            }

            ui.Line(a.X, a.Y, a.X + delta.X, a.Y + delta.Y, 1.4f, color);
            return true;
        }

        /// <summary>
        /// Tries the project pair using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="camera">The camera</param>
        /// <param name="offset">The offset</param>
        /// <param name="worldA">The world</param>
        /// <param name="worldB">The world</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        private static bool TryProjectPair(UiBatch ui, Camera2D camera, Vector2F offset, Vector2F worldA,
            Vector2F worldB, float thickness, Color color)
        {
            Vector2F a = Project(camera, worldA, offset);
            Vector2F b = Project(camera, worldB, offset);
            if (!Vec.IsFinite(a) || !Vec.IsFinite(b))
            {
                return false;
            }

            ui.Line(a.X, a.Y, b.X, b.Y, thickness, color);
            return true;
        }

        /// <summary>
        /// Projects the camera
        /// </summary>
        /// <param name="camera">The camera</param>
        /// <param name="world">The world</param>
        /// <param name="offset">The offset</param>
        /// <returns>The vector</returns>
        private static Vector2F Project(Camera2D camera, Vector2F world, Vector2F offset)
        {
            if (!Vec.IsFinite(world))
            {
                return new Vector2F(float.NaN, float.NaN);
            }

            return Vec.Add(camera.WorldToScreen(world), Vec.Safe(offset, Vec.Zero));
        }

        /// <summary>
        /// Draws the fallback line using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="color">The color</param>
        private static void DrawFallbackLine(UiBatch ui, Color color)
        {
            ui.Line(8f, 58f, 34f, 58f, 2f, color);
        }

        /// <summary>
        /// Draws the fallback text using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        private static void DrawFallbackText(UiBatch ui, string text, Color color)
        {
            ui.Text(text, 10f, 58f, color, 0.55f);
        }

        /// <summary>
        /// Indexes the of using the specified flag
        /// </summary>
        /// <param name="flag">The flag</param>
        /// <returns>The int</returns>
        private static int IndexOf(DebugFlag flag)
        {
            for (int i = 0; i < AllFlags.Length; i++)
            {
                if (AllFlags[i] == flag)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
