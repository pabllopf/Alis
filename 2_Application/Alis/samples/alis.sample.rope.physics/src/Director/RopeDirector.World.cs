// --------------------------------------------------------------------------
//  File:RopeDirector.World.cs
//  Alis: ROPEBOUND - Physics Adventure - world, character, rope and effects rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    /// The rope director class
    /// </summary>
    public sealed partial class RopeDirector
    {
        /// <summary>
        /// Projects the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The vector</returns>
        private Vector2F Project(Vector2F world)
        {
            Vector2F screen = _game.Camera.WorldToScreen(world);
            return new Vector2F(screen.X + _game.ShakeX, screen.Y + _game.ShakeY);
        }

        /// <summary>
        /// Gets the value of the zoom
        /// </summary>
        private float Zoom => _game.Camera.Zoom;

        /// <summary>
        /// Draws the world screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldScreen(UiBatch ui)
        {
            if (_game.IsLabMode)
            {
                DrawLabWorld(ui);
            }
            else
            {
                DrawLevelWorld(ui);
            }
        }

        /// <summary>
        /// Draws the level world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelWorld(UiBatch ui)
        {
            LevelRuntime level = _game.CurrentLevel;
            if (level == null)
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(10, 16, 24, 255));
                return;
            }

            float alpha = _game.InterpolationAlpha;
            Vector2F offset = new Vector2F(_game.ShakeX, _game.ShakeY);
            DrawBackdrop(ui, level.Theme, level.Width);
            DrawStatics(ui, false);
            DrawHazards(ui, level.Hazards);
            DrawPlates(ui, level.Plates);
            DrawGates(ui, level.Gates);
            DrawBreakables(ui, level.Breakables);
            DrawCheckpoints(ui, level.Checkpoints);
            DrawGoal(ui, level.Goal);
            DrawPulleys(ui, level.Pulleys, alpha);
            DrawBridges(ui, level.Bridges, alpha);
            int highlightRope = _game.Grab != null && _game.Grab.IsGrabbing && _game.Grab.CurrentRope != null
                ? _game.Grab.CurrentRope.Id
                : 0;
            RopeRenderer.DrawRopes(ui, _game.Ropes, _game.Camera, alpha, offset, _time, highlightRope);
            DrawBodies(ui, alpha);
            DrawAnchors(ui, level.Anchors, alpha);
            DrawPlayer(ui, alpha);
            DrawParticles(ui, alpha);
            DrawFloatingTexts(ui, alpha);
            DrawInteractionMarkers(ui, alpha);
            DrawAmbient(ui, level.Theme, level.Width, level.Height);
            if (_game.DebugEnabled)
            {
                _game.Debug.Draw(ui, _game.World, _game.Ropes, _game.Solver, _game.Camera, alpha, offset,
                    level.Anchors, _game.PlayerBody, _game.Grab);
            }
        }

        /// <summary>
        /// Draws the lab world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLabWorld(UiBatch ui)
        {
            PhysicsLab lab = _game.Lab;
            float alpha = _game.InterpolationAlpha;
            Vector2F offset = new Vector2F(_game.ShakeX, _game.ShakeY);
            DrawBackdrop(ui, LevelTheme.Machine, RopeConfig.LabWidth);
            DrawStatics(ui, true);
            DrawPulleys(ui, lab.Pulleys, alpha);
            RopeRenderer.DrawRopes(ui, _game.Ropes, _game.Camera, alpha, offset, _time, 0);
            DrawBodies(ui, alpha);
            DrawAnchors(ui, lab.Anchors, alpha);
            DrawPendingRopePreview(ui);
            DrawParticles(ui, alpha);
            DrawFloatingTexts(ui, alpha);
            DrawAmbient(ui, LevelTheme.Machine, RopeConfig.LabWidth, RopeConfig.LabHeight);
            if (_game.DebugEnabled)
            {
                _game.Debug.Draw(ui, _game.World, _game.Ropes, _game.Solver, _game.Camera, alpha, offset, lab.Anchors,
                    null, null);
            }
        }

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        /// <param name="worldWidth">The world width</param>
        private void DrawBackdrop(UiBatch ui, LevelTheme theme, float worldWidth)
        {
            string resource = "Backdrops/" + theme.ToString().ToLowerInvariant() + ".bmp";
            Image background = GetImage(resource);
            float parallax = Vec.Clamp((_game.Camera.Position.X / Math.Max(1f, worldWidth) - 0.5f) * -22f, -11f, 11f);
            if (background != null)
            {
                ui.BackgroundImage(background, -10f + parallax, -4f, RopeConfig.DesignWidth + 20f,
                    RopeConfig.DesignHeight + 8f);
            }
            else
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(18, 28, 40, 255));
            }

            // Theme-dependent atmosphere wash and subtle vignette bands.
            Color wash;
            switch (theme)
            {
                case LevelTheme.Forest: wash = new Color(24, 70, 42, 26); break;
                case LevelTheme.Cave: wash = new Color(18, 28, 54, 42); break;
                case LevelTheme.Ruins: wash = new Color(92, 74, 46, 24); break;
                case LevelTheme.Factory: wash = new Color(52, 58, 68, 26); break;
                case LevelTheme.Cliff: wash = new Color(82, 110, 150, 22); break;
                case LevelTheme.Temple: wash = new Color(118, 94, 44, 22); break;
                case LevelTheme.Machine: wash = new Color(38, 48, 62, 28); break;
                default: wash = new Color(70, 44, 80, 28); break;
            }

            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, wash);
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, 26f, new Color(8, 12, 20, 62));
            ui.Rect(0f, RopeConfig.DesignHeight - 26f, RopeConfig.DesignWidth, 26f, new Color(8, 12, 20, 72));
        }

        /// <summary>
        /// Draws the statics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lab">The lab</param>
        private void DrawStatics(UiBatch ui, bool lab)
        {
            IReadOnlyList<StaticCollider> colliders = _game.World.Colliders;
            for (int i = 0; i < colliders.Count; i++)
            {
                StaticCollider collider = colliders[i];
                if (!collider.Enabled || collider.OwnerId.StartsWith("gate:", StringComparison.Ordinal) ||
                    collider.OwnerId.StartsWith("breakable:", StringComparison.Ordinal))
                {
                    continue;
                }

                string resource = "Environment/tile_" + collider.Style.ToString().ToLowerInvariant() + ".bmp";
                DrawTiledBlock(ui, resource, collider.Bounds, new Color(255, 255, 255, 255));
                // Top edge highlight and base shadow for readable platform silhouettes.
                Vector2F tl = Project(new Vector2F(collider.Bounds.MinX, collider.Bounds.MinY));
                float w = collider.Bounds.Width * Zoom;
                float h = collider.Bounds.Height * Zoom;
                ui.Line(tl.X, tl.Y, tl.X + w, tl.Y, 1.2f, new Color(255, 246, 214, 110));
                ui.Line(tl.X, tl.Y + h, tl.X + w, tl.Y + h, 1.8f, new Color(8, 10, 14, 160));
            }

            _ = lab;
        }

        /// <summary>
        /// Draws the tiled block using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="bounds">The bounds</param>
        /// <param name="tint">The tint</param>
        private void DrawTiledBlock(UiBatch ui, string resource, Aabb bounds, Color tint)
        {
            Image tile = GetImage(resource);
            if (tile == null)
            {
                Vector2F tl = Project(new Vector2F(bounds.MinX, bounds.MinY));
                ui.Rect(tl.X, tl.Y, bounds.Width * Zoom, bounds.Height * Zoom, new Color(90, 86, 82, 255));
                return;
            }

            const float step = 16f;
            for (float wy = bounds.MinY; wy < bounds.MaxY - 0.01f; wy += step)
            {
                float sh = Math.Min(step, bounds.MaxY - wy);
                for (float wx = bounds.MinX; wx < bounds.MaxX - 0.01f; wx += step)
                {
                    float sw = Math.Min(step, bounds.MaxX - wx);
                    Vector2F origin = Project(new Vector2F(wx, wy));
                    if (origin.X > RopeConfig.DesignWidth + 20f || origin.Y > RopeConfig.DesignHeight + 20f ||
                        origin.X + sw * Zoom < -20f || origin.Y + sh * Zoom < -20f)
                    {
                        continue;
                    }

                    ui.ImageRegion(tile, origin.X, origin.Y, sw * Zoom + 0.6f, sh * Zoom + 0.6f, 0f, 0f, sw, sh, tint);
                }
            }
        }

        /// <summary>
        /// Draws the hazards using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="hazards">The hazards</param>
        private void DrawHazards(UiBatch ui, IReadOnlyList<HazardZone> hazards)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                HazardZone hz = hazards[i];
                Aabb b = hz.Bounds;
                Image spike = GetImage("Environment/hazard.bmp");
                if (spike == null)
                {
                    Vector2F tl = Project(new Vector2F(b.MinX, b.MinY));
                    ui.Rect(tl.X, tl.Y, b.Width * Zoom, b.Height * Zoom, new Color(230, 90, 90, 220));
                    continue;
                }

                const float step = 16f;
                for (float x = b.MinX; x < b.MaxX - 0.01f; x += step)
                {
                    float sw = Math.Min(step, b.MaxX - x);
                    Vector2F origin = Project(new Vector2F(x, b.MinY));
                    if (origin.X > RopeConfig.DesignWidth + 20f || origin.X + sw * Zoom < -20f)
                    {
                        continue;
                    }

                    ui.ImageRegion(spike, origin.X, origin.Y, sw * Zoom + 0.5f, b.Height * Zoom, 0f, 0f, sw,
                        spike.Height, new Color(255, 255, 255, 255));
                }
            }
        }

        /// <summary>
        /// Draws the plates using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="plates">The plates</param>
        private void DrawPlates(UiBatch ui, IReadOnlyList<PressurePlate> plates)
        {
            for (int i = 0; i < plates.Count; i++)
            {
                PressurePlate plate = plates[i];
                Aabb b = plate.Bounds;
                string resource = plate.Activated ? "Environment/plate_on.bmp" : "Environment/plate_off.bmp";
                Image img = GetImage(resource);
                Vector2F tl = Project(new Vector2F(b.MinX, b.MinY));
                if (img != null)
                {
                    ui.ImageRegion(img, tl.X, tl.Y, b.Width * Zoom, b.Height * Zoom, 0f, 0f, img.Width, img.Height);
                }
                else
                {
                    ui.Rect(tl.X, tl.Y, b.Width * Zoom, b.Height * Zoom,
                        plate.Activated ? new Color(130, 240, 160, 255) : new Color(150, 146, 136, 255));
                }

                if (plate.Activated)
                {
                    ui.Outline(tl.X - 1f, tl.Y - 1f, b.Width * Zoom + 2f, b.Height * Zoom + 2f, 1f,
                        new Color(180, 255, 190, 190));
                }
            }
        }

        /// <summary>
        /// Draws the gates using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="gates">The gates</param>
        private void DrawGates(UiBatch ui, IReadOnlyList<Gate> gates)
        {
            for (int i = 0; i < gates.Count; i++)
            {
                Gate gate = gates[i];
                Aabb b = gate.Collider.Bounds;
                DrawTiledBlock(ui, "Environment/gate.bmp", b, gate.Progress > 0.1f ? new Color(220, 234, 246, 255) :
                    new Color(255, 255, 255, 255));
                Vector2F tl = Project(new Vector2F(b.MinX, b.MinY));
                if (gate.Progress > 0.02f && gate.Progress < 0.98f)
                {
                    ui.Outline(tl.X - 1f, tl.Y - 1f, b.Width * Zoom + 2f, b.Height * Zoom + 2f, 1.2f,
                        new Color(180, 230, 255, 160));
                }
            }
        }

        /// <summary>
        /// Draws the breakables using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="barriers">The barriers</param>
        private void DrawBreakables(UiBatch ui, IReadOnlyList<BreakableBarrier> barriers)
        {
            for (int i = 0; i < barriers.Count; i++)
            {
                BreakableBarrier barrier = barriers[i];
                if (barrier.Broken)
                {
                    continue;
                }

                DrawTiledBlock(ui, "Environment/breakable.bmp", barrier.Bounds, new Color(255, 255, 255, 255));
                Vector2F tl = Project(new Vector2F(barrier.Bounds.MinX, barrier.Bounds.MinY));
                Vector2F br = Project(new Vector2F(barrier.Bounds.MaxX, barrier.Bounds.MaxY));
                ui.Line((tl.X + br.X) * 0.5f, tl.Y + 4f, (tl.X + br.X) * 0.5f + 3f, (tl.Y + br.Y) * 0.5f, 1f,
                    new Color(40, 30, 30, 190));
                ui.Line((tl.X + br.X) * 0.5f + 3f, (tl.Y + br.Y) * 0.5f, (tl.X + br.X) * 0.5f - 4f, br.Y - 6f, 1f,
                    new Color(40, 30, 30, 190));
            }
        }

        /// <summary>
        /// Draws the checkpoints using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="checkpoints">The checkpoints</param>
        private void DrawCheckpoints(UiBatch ui, IReadOnlyList<Checkpoint> checkpoints)
        {
            for (int i = 0; i < checkpoints.Count; i++)
            {
                Checkpoint cp = checkpoints[i];
                string res = cp.Activated ? "Environment/checkpoint_on.bmp" : "Environment/checkpoint_off.bmp";
                Image img = GetImage(res);
                Vector2F pos = Project(new Vector2F(cp.RespawnPosition.X, cp.RespawnPosition.Y - 10f));
                float w = 24f * Zoom;
                float h = 36f * Zoom;
                if (img != null)
                {
                    ui.ImageRegion(img, pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, 0f, 0f, img.Width, img.Height);
                }
                else
                {
                    ui.Rect(pos.X - 3f, pos.Y - 12f, 6f, 24f,
                        cp.Activated ? new Color(140, 240, 170, 255) : new Color(130, 138, 154, 255));
                }

                if (cp.Activated)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 4f + i);
                    ui.Outline(pos.X - 13f * Zoom, pos.Y - 19f * Zoom, 26f * Zoom, 38f * Zoom, 1f,
                        new Color(160, 244, 190, (int) (60 + 90 * pulse)));
                }
            }
        }

        /// <summary>
        /// Draws the goal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="goal">The goal</param>
        private void DrawGoal(UiBatch ui, Goal goal)
        {
            if (goal == null)
            {
                return;
            }

            Aabb b = goal.Bounds;
            Image img = GetImage("Environment/goal_exit.bmp");
            Vector2F tl = Project(new Vector2F(b.MinX, b.MinY));
            float w = b.Width * Zoom;
            float h = b.Height * Zoom;
            if (img != null)
            {
                ui.ImageRegion(img, tl.X, tl.Y, w, h, 0f, 0f, img.Width, img.Height);
            }
            else
            {
                ui.Rect(tl.X, tl.Y, w, h, new Color(120, 232, 190, 230));
                ui.Outline(tl.X, tl.Y, w, h, 2f, new Color(240, 255, 220, 255));
            }

            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 3f);
            ui.Outline(tl.X - 4f - pulse * 2f, tl.Y - 4f - pulse * 2f, w + 8f + pulse * 4f, h + 8f + pulse * 4f,
                1.2f, new Color(160, 255, 212, (int) (80 + 100 * pulse)));
            for (int m = 0; m < 4; m++)
            {
                float a = _time * 1.8f + m * 1.57f;
                float mx = tl.X + w * 0.5f + (float) Math.Cos(a) * (w * 0.55f);
                float my = tl.Y + h * 0.5f + (float) Math.Sin(a * 1.3f) * (h * 0.45f);
                ui.Rect(mx - 1f, my - 1f, 2f, 2f, new Color(255, 244, 180, 200));
            }
        }

        /// <summary>
        /// Gets the pulley point using the specified endpoint
        /// </summary>
        /// <param name="endpoint">The endpoint</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The vector</returns>
        private Vector2F GetPulleyPoint(PhysicsEndpoint endpoint, float alpha)
        {
            if (endpoint.Body != null)
            {
                Vector2F pos = endpoint.Body.GetRenderPosition(alpha);
                float angle = endpoint.Body.GetRenderAngle(alpha);
                return Vec.Add(pos, Vec.Rotate(endpoint.LocalOffset, angle));
            }

            return endpoint.Position;
        }

        /// <summary>
        /// Draws the pulleys using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="pulleys">The pulleys</param>
        /// <param name="alpha">The alpha</param>
        private void DrawPulleys(UiBatch ui, IReadOnlyList<Pulley> pulleys, float alpha)
        {
            for (int i = 0; i < pulleys.Count; i++)
            {
                Pulley pulley = pulleys[i];
                if (!pulley.IsActive)
                {
                    continue;
                }

                int count = pulley.Points.Count;
                for (int p = 0; p + 1 < count; p++)
                {
                    Vector2F a = Project(GetPulleyPoint(pulley.Points[p], alpha));
                    Vector2F b = Project(GetPulleyPoint(pulley.Points[p + 1], alpha));
                    ui.Line(a.X + 1f, a.Y + 1.6f, b.X + 1f, b.Y + 1.6f, 2.8f * Zoom, new Color(12, 14, 20, 90));
                    ui.Line(a.X, a.Y, b.X, b.Y, 2.4f * Zoom, new Color(170, 130, 86, 248));
                    ui.Line(a.X - 0.5f, a.Y - 0.5f, b.X - 0.5f, b.Y - 0.5f, 0.9f * Zoom,
                        new Color(234, 202, 150, 180));
                }

                for (int p = 1; p < count - 1; p++)
                {
                    Vector2F wheelWorld = GetPulleyPoint(pulley.Points[p], alpha);
                    Vector2F screen = Project(wheelWorld);
                    float radius = (pulley.WheelRadii.Count > p && pulley.WheelRadii[p] > 0f
                        ? pulley.WheelRadii[p]
                        : 9f) * Zoom;
                    ui.Rect(screen.X - radius - 2f, screen.Y - radius * 0.7f + radius, radius * 2f + 4f, 3f,
                        new Color(0, 0, 0, 70));
                    Image wheel = GetImage("Objects/pulley_wheel.bmp");
                    if (wheel != null)
                    {
                        float size = radius * 2.25f;
                        float rot = _time * 160f * (pulley.PathError > 0.01f ? 1f : 0.15f);
                        ui.ImageRegion(wheel, screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, 0f, 0f,
                            wheel.Width, wheel.Height, new Color(255, 255, 255, 255), rot);
                    }
                    else
                    {
                        ui.Outline(screen.X - radius, screen.Y - radius, radius * 2f, radius * 2f, 1.4f,
                            new Color(190, 204, 220, 255));
                    }

                    ui.Rect(screen.X - 1.5f, screen.Y - 1.5f, 3f, 3f, new Color(44, 46, 54, 255));
                }
            }
        }

        /// <summary>
        /// Draws the bridges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="bridges">The bridges</param>
        /// <param name="alpha">The alpha</param>
        private void DrawBridges(UiBatch ui, IReadOnlyList<Bridge> bridges, float alpha)
        {
            for (int b = 0; b < bridges.Count; b++)
            {
                Bridge bridge = bridges[b];
                if (bridge.Planks.Count == 0)
                {
                    continue;
                }

                // Support rope geometry from anchor through plank centers to anchor.
                Vector2F prev = Project(bridge.LeftAnchor.Position);
                for (int i = 0; i < bridge.Planks.Count; i++)
                {
                    Vector2F center = Project(bridge.Planks[i].GetRenderPosition(alpha));
                    ui.Line(prev.X, prev.Y + 3f * Zoom, center.X, center.Y + 2f * Zoom, 1.6f * Zoom,
                        new Color(112, 82, 54, 220));
                    prev = center;
                }

                Vector2F end = Project(bridge.RightAnchor.Position);
                ui.Line(prev.X, prev.Y + 2f * Zoom, end.X, end.Y + 3f * Zoom, 1.6f * Zoom, new Color(112, 82, 54, 220));

                Image plankImg = GetImage("Objects/plank.bmp");
                for (int i = 0; i < bridge.Planks.Count; i++)
                {
                    PhysicsBody plank = bridge.Planks[i];
                    Vector2F pos = Project(plank.GetRenderPosition(alpha));
                    float w = (plank.HalfWidth * 2f + 0.6f) * Zoom;
                    float h = Math.Max(4f, plank.HalfHeight * 2f) * Zoom;
                    float rot = plank.GetRenderAngle(alpha) * 180f / (float) Math.PI;
                    if (plankImg != null)
                    {
                        ui.ImageRegion(plankImg, pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, 0f, 0f, plankImg.Width,
                            plankImg.Height, new Color(255, 255, 255, 255), rot);
                    }
                    else
                    {
                        ui.Rect(pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, new Color(152, 110, 66, 255));
                    }

                    ui.Rect(pos.X - 1.5f, pos.Y - 2.5f, 3f, 3f, new Color(76, 54, 38, 210));
                }
            }
        }

        /// <summary>
        /// Draws the anchors using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="anchors">The anchors</param>
        /// <param name="alpha">The alpha</param>
        private void DrawAnchors(UiBatch ui, IReadOnlyList<AnchorPoint> anchors, float alpha)
        {
            if (anchors == null)
            {
                return;
            }

            Image hook = GetImage("Rope/anchor_static.bmp");
            Image interactive = GetImage("Rope/anchor_interactive.bmp");
            Image broken = GetImage("Rope/anchor_broken.bmp");
            for (int i = 0; i < anchors.Count; i++)
            {
                AnchorPoint anchor = anchors[i];
                if (anchor == null)
                {
                    continue;
                }

                Vector2F screen = Project(anchor.Body != null
                    ? Vec.Add(anchor.Body.GetRenderPosition(alpha),
                        Vec.Rotate(anchor.LocalOffset, anchor.Body.GetRenderAngle(alpha)))
                    : anchor.Position);
                if (anchor.IsBroken)
                {
                    if (broken != null)
                    {
                        ui.ImageRegion(broken, screen.X - 7f, screen.Y - 7f, 14f, 14f, 0f, 0f, broken.Width,
                            broken.Height);
                    }
                    else
                    {
                        ui.Outline(screen.X - 5f, screen.Y - 5f, 10f, 10f, 1f, new Color(255, 100, 100, 230));
                    }

                    continue;
                }

                if (anchor.Kind == AnchorKind.Interactive)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5f + anchor.Id);
                    bool active = anchor.LinkedRopeId > 0;
                    Color glow = active ? new Color(255, 216, 132, 210) : new Color(184, 140, 255, 220);
                    if (interactive != null)
                    {
                        ui.ImageRegion(interactive, screen.X - 8f, screen.Y - 8f, 16f, 16f, 0f, 0f,
                            interactive.Width, interactive.Height, new Color(255, 255, 255, 255));
                    }
                    else
                    {
                        ui.Outline(screen.X - 6f, screen.Y - 6f, 12f, 12f, 1.5f, glow);
                    }

                    ui.Outline(screen.X - 10f - pulse * 2f, screen.Y - 10f - pulse * 2f, 20f + pulse * 4f,
                        20f + pulse * 4f, 1f, new Color((int) glow.R, (int) glow.G, (int) glow.B, (int) (80 + 90 * pulse)));
                    if (_game.NearbyAnchor == anchor)
                    {
                        ui.Outline(screen.X - 12f, screen.Y - 12f, 24f, 24f, 1.5f, new Color(255, 248, 204, 240));
                    }

                    continue;
                }

                if (anchor.Kind == AnchorKind.Destructible)
                {
                    if (hook != null)
                    {
                        ui.ImageRegion(hook, screen.X - 7f, screen.Y - 7f, 14f, 14f, 0f, 0f, hook.Width, hook.Height,
                            new Color(255, 178, 128, 255));
                    }
                    else
                    {
                        ui.Outline(screen.X - 5f, screen.Y - 5f, 10f, 10f, 1.2f, new Color(255, 160, 100, 255));
                    }

                    continue;
                }

                if (anchor.Kind == AnchorKind.Moving && anchor.Body != null &&
                    !string.IsNullOrEmpty(anchor.Label) && anchor.Label.Contains("TIE"))
                {
                    // Body socket anchor: draw a small metal eyelet.
                    ui.Outline(screen.X - 3f, screen.Y - 3f, 6f, 6f, 1f, new Color(190, 204, 220, 200));
                    continue;
                }

                if (hook != null)
                {
                    ui.ImageRegion(hook, screen.X - 7f, screen.Y - 7f, 14f, 14f, 0f, 0f, hook.Width, hook.Height);
                }
                else
                {
                    ui.Outline(screen.X - 4f, screen.Y - 4f, 8f, 8f, 1.2f, new Color(200, 214, 230, 230));
                }
            }
        }

        /// <summary>
        /// Draws the bodies using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawBodies(UiBatch ui, float alpha)
        {
            IReadOnlyList<PhysicsBody> bodies = _game.World.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                PhysicsBody body = bodies[i];
                if (body.IsBroken || body.Tag == "player" || body.Kind == BodyKind.BridgePlank)
                {
                    continue;
                }

                DrawBody(ui, body, alpha);
            }
        }

        /// <summary>
        /// Draws the body using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="body">The body</param>
        /// <param name="alpha">The alpha</param>
        private void DrawBody(UiBatch ui, PhysicsBody body, float alpha)
        {
            Vector2F pos = Project(body.GetRenderPosition(alpha));
            if (pos.X < -80f || pos.X > RopeConfig.DesignWidth + 80f || pos.Y < -90f ||
                pos.Y > RopeConfig.DesignHeight + 90f)
            {
                return;
            }

            float width = body.Shape == BodyShape.Circle ? body.Radius * 2f : body.HalfWidth * 2f;
            float height = body.Shape == BodyShape.Circle ? body.Radius * 2f : body.HalfHeight * 2f;
            float w = width * Zoom;
            float h = height * Zoom;
            float rotation = body.GetRenderAngle(alpha) * 180f / (float) Math.PI;
            string resource;
            switch (body.Kind)
            {
                case BodyKind.Crate:
                case BodyKind.LabBox:
                    resource = "Objects/crate.bmp";
                    break;
                case BodyKind.Barrel:
                    resource = "Objects/barrel.bmp";
                    break;
                case BodyKind.Rock:
                    resource = "Objects/rock.bmp";
                    break;
                case BodyKind.Weight:
                case BodyKind.Counterweight:
                case BodyKind.LabWeight:
                    resource = "Objects/weight.bmp";
                    break;
                case BodyKind.PendulumBob:
                    resource = "Objects/pendulum_bob.bmp";
                    break;
                case BodyKind.MovingPlatform:
                case BodyKind.Platform:
                    resource = "Objects/platform.bmp";
                    break;
                case BodyKind.Gate:
                    resource = "Objects/gate_body.bmp";
                    break;
                case BodyKind.Block:
                    resource = "Objects/block.bmp";
                    break;
                default:
                    resource = "Objects/block.bmp";
                    break;
            }

            float baseY = pos.Y + (body.Shape == BodyShape.Circle ? body.Radius : body.HalfHeight) * Zoom * 0.82f;
            float shadowW = w * 0.78f;
            ui.Rect(pos.X - shadowW * 0.5f, baseY - 2f, shadowW, 4f * Zoom, new Color(4, 6, 10, 78));
            Image img = GetImage(resource);
            if (w > 0.5f && h > 0.5f)
            {
                if (img != null)
                {
                    ui.ImageRegion(img, pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, 0f, 0f, img.Width, img.Height,
                        new Color(255, 255, 255, 255), rotation);
                }
                else
                {
                    ui.Outline(pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, 1.5f, new Color(230, 210, 176, 230));
                    ui.Rect(pos.X - w * 0.35f, pos.Y - h * 0.35f, w * 0.7f, h * 0.7f, new Color(140, 116, 86, 200));
                }
            }

            if (body.Kind == BodyKind.PendulumBob)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5f + body.Id);
                ui.Outline(pos.X - w * 0.58f, pos.Y - h * 0.58f, w * 1.16f + pulse * 2f, h * 1.16f + pulse * 2f,
                    1f, new Color(220, 232, 248, (int) (50 + 60 * pulse)));
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawPlayer(UiBatch ui, float alpha)
        {
            PlayerController player = _game.Player;
            PhysicsBody body = _game.PlayerBody;
            if (player == null || body == null)
            {
                return;
            }

            Vector2F renderPos = body.GetRenderPosition(alpha);
            Vector2F screen = Project(renderPos);
            float w = 30f * Zoom;
            float h = 38f * Zoom;
            ui.Rect(screen.X - 8f * Zoom, screen.Y + 9f * Zoom, 16f * Zoom, 5f * Zoom, new Color(4, 6, 10, 82));

            string key;
            float fps;
            switch (player.State)
            {
                case PlayerState.Walk: key = "walk"; fps = 9f; break;
                case PlayerState.Run: key = "run"; fps = 13f; break;
                case PlayerState.Jump: key = "jump"; fps = 6f; break;
                case PlayerState.Fall: key = "fall"; fps = 6f; break;
                case PlayerState.Grab: key = "grab"; fps = 6f; break;
                case PlayerState.Swing: key = "swing"; fps = 10f; break;
                case PlayerState.Climb: key = "climb"; fps = 10f; break;
                case PlayerState.Release: key = "release"; fps = 10f; break;
                case PlayerState.Land: key = "land"; fps = 8f; break;
                case PlayerState.Push: key = "push"; fps = 9f; break;
                case PlayerState.Pull: key = "pull"; fps = 8f; break;
                case PlayerState.Hurt: key = "hurt"; fps = 10f; break;
                case PlayerState.Dead: key = "dead"; fps = 5f; break;
                default: key = "idle"; fps = 3f; break;
            }

            Image sheet = GetImage("Characters/rope_" + key + ".bmp");
            int col = key == "jump" || key == "fall" || key == "dead" ? 0 : (int) (player.AnimationTime * fps) & 3;
            int row = player.Facing < 0 ? 1 : 0;
            int tintAlpha = 255;
            if (player.InvulnerableTimer > 0f && player.HurtTimer <= 0f && ((int) (_time * 20f) & 1) == 0)
            {
                tintAlpha = 145;
            }

            Color tint = player.State == PlayerState.Hurt
                ? new Color(255, 166, 156, tintAlpha)
                : new Color(255, 255, 255, tintAlpha);
            float rotation = body.GetRenderAngle(alpha) * 180f / (float) Math.PI;
            float drawY = screen.Y + 11f * Zoom - h * (30f / 32f);
            if (sheet != null)
            {
                ui.ImageRegion(sheet, screen.X - w * 0.5f, drawY, w, h, col * 24, row * 32, 24, 32, tint, rotation);
            }
            else
            {
                ui.Rect(screen.X - 5f * Zoom, screen.Y - 9f * Zoom, 10f * Zoom, 20f * Zoom,
                    new Color(92, 146, 116, tintAlpha));
                ui.Rect(screen.X - 5f * Zoom, screen.Y - 17f * Zoom, 10f * Zoom, 8f * Zoom,
                    new Color(232, 188, 144, tintAlpha));
            }

            if (player.State == PlayerState.Hurt || player.State == PlayerState.Dead)
            {
                return;
            }

            // Small scarf/hook trail line while swinging adds speed readability.
            if (player.State == PlayerState.Swing || player.State == PlayerState.Grab)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                ui.Outline(screen.X - 10f * Zoom, screen.Y - 14f * Zoom, 20f * Zoom, 28f * Zoom, 1f,
                    new Color(255, 232, 170, (int) (40 + 70 * pulse)));
            }
        }

        /// <summary>
        /// Draws the floating texts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawFloatingTexts(UiBatch ui, float alpha)
        {
            IReadOnlyList<RopeFloatingText> texts = _game.Effects.FloatingTexts;
            for (int i = 0; i < texts.Count; i++)
            {
                RopeFloatingText t = texts[i];
                float progress = t.MaxLife > 0f ? 1f - t.Life / t.MaxLife : 1f;
                int a = (int) (255f * Vec.Clamp(1f - progress * progress, 0.1f, 1f));
                Vector2F p = Project(new Vector2F(t.X, t.Y - progress * 16f));
                Color c = new Color(t.Color.R, t.Color.G, t.Color.B, a);
                ui.Text(t.Text, p.X, p.Y, c, t.Scale, UiTextAlign.Center);
            }

            _ = alpha;
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawParticles(UiBatch ui, float alpha)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                Color color = p.CurrentColor;
                if (color.A < 4)
                {
                    continue;
                }

                Vector2F screen = Project(p.Position);
                if (screen.X < -30f || screen.X > RopeConfig.DesignWidth + 30f || screen.Y < -30f ||
                    screen.Y > RopeConfig.DesignHeight + 30f)
                {
                    continue;
                }

                float size = Math.Max(1f, p.CurrentSize * Zoom);
                switch (p.Shape)
                {
                    case ParticleShape.Ring:
                        ui.Outline(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, 1.2f, color);
                        break;
                    case ParticleShape.Spark:
                    {
                        Vector2F v = p.Velocity;
                        float speed = Vec.Length(v);
                        if (speed > 1f)
                        {
                            ui.Line(screen.X, screen.Y, screen.X - v.X / speed * size * 2.2f,
                                screen.Y - v.Y / speed * size * 2.2f, Math.Max(1f, size * 0.42f), color);
                        }
                        else
                        {
                            ui.Rect(screen.X - size * 0.4f, screen.Y - size * 0.4f, size * 0.8f, size * 0.8f, color);
                        }

                        break;
                    }
                    case ParticleShape.Debris:
                    {
                        float rad = p.Rotation * 0.01745329f;
                        float dx = (float) Math.Cos(rad) * size * 0.7f;
                        float dy = (float) Math.Sin(rad) * size * 0.7f;
                        ui.Line(screen.X - dx, screen.Y - dy, screen.X + dx, screen.Y + dy,
                            Math.Max(1.2f, size * 0.45f), color);
                        break;
                    }
                    case ParticleShape.Smoke:
                        ui.Rect(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, color);
                        ui.Rect(screen.X - size * 0.3f, screen.Y - size * 0.4f, size * 0.5f, size * 0.4f,
                            new Color(255, 255, 255, (int) (color.A * 0.12f)));
                        break;
                    default:
                        ui.Rect(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, color);
                        break;
                }
            }

            _ = alpha;
        }

        /// <summary>
        /// Draws the interaction markers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawInteractionMarkers(UiBatch ui, float alpha)
        {
            if (_game.Screen != RopeScreen.Playing || _game.Player == null || _game.Player.IsDead)
            {
                return;
            }

            if (_game.HasGripCandidate && !_game.Grab.IsGrabbing)
            {
                Vector2F p = Project(_game.GripCandidatePoint);
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 7f);
                Image marker = GetImage("Rope/grip_marker.bmp");
                float size = 18f + pulse * 4f;
                if (marker != null)
                {
                    ui.ImageRegion(marker, p.X - size * 0.5f, p.Y - size * 0.5f, size, size, 0f, 0f, marker.Width,
                        marker.Height, new Color(255, 255, 255, (int) (170 + 70 * pulse)));
                }
                else
                {
                    ui.Outline(p.X - 7f, p.Y - 7f, 14f, 14f, 1.4f, new Color(255, 232, 150, 235));
                }

                ui.Panel(p.X - 8f, p.Y - 26f, 16f, 14f, new Color(10, 12, 20, 220),
                    new Color(255, 224, 144, 220), 1f);
                ui.Text("E", p.X, p.Y - 23.5f, new Color(255, 244, 198, 255), 0.65f, UiTextAlign.Center);
            }

            if (_game.NearbyAnchor != null)
            {
                Vector2F p = Project(_game.NearbyAnchor.Position);
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                ui.Outline(p.X - 14f - pulse * 2f, p.Y - 14f - pulse * 2f, 28f + pulse * 4f, 28f + pulse * 4f,
                    1.3f, new Color(208, 166, 255, (int) (140 + 90 * pulse)));
                ui.Panel(p.X - 8f, p.Y - 32f, 16f, 14f, new Color(10, 12, 20, 220),
                    new Color(208, 166, 255, 220), 1f);
                ui.Text("E", p.X, p.Y - 29.5f, new Color(244, 232, 255, 255), 0.65f, UiTextAlign.Center);
            }

            if (_game.HasPushCandidate && _game.PushCandidate != null && !_game.Grab.IsGrabbing)
            {
                PhysicsBody body = _game.PushCandidate;
                Vector2F pos = Project(body.GetRenderPosition(alpha));
                float w = (body.Shape == BodyShape.Circle ? body.Radius * 2f : body.HalfWidth * 2f) * Zoom + 5f;
                float h = (body.Shape == BodyShape.Circle ? body.Radius * 2f : body.HalfHeight * 2f) * Zoom + 5f;
                ui.Outline(pos.X - w * 0.5f, pos.Y - h * 0.5f, w, h, 1.2f, new Color(255, 210, 134, 190));
            }
        }

        /// <summary>
        /// Draws the pending rope preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPendingRopePreview(UiBatch ui)
        {
            PhysicsLab lab = _game.Lab;
            if (!lab.HasPendingRopeStart)
            {
                return;
            }

            Vector2F start = Project(lab.PendingRopeStart);
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 8f);
            ui.Outline(start.X - 6f, start.Y - 6f, 12f, 12f, 1.5f, new Color(255, 236, 150, 235));
            if (_mouseValid)
            {
                Vector2F mouseWorld = _game.Camera.ScreenToWorld(new Vector2F(_mouseX, _mouseY));
                Vector2F end = Project(mouseWorld);
                ui.Line(start.X, start.Y, end.X, end.Y, 1.6f,
                    new Color(255, 226, 150, (int) (120 + 80 * pulse)));
                ui.Outline(end.X - 5f, end.Y - 5f, 10f, 10f, 1.2f, new Color(255, 226, 150, 220));
            }
        }

        /// <summary>
        /// Draws the ambient using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        /// <param name="worldWidth">The world width</param>
        /// <param name="worldHeight">The world height</param>
        private void DrawAmbient(UiBatch ui, LevelTheme theme, float worldWidth, float worldHeight)
        {
            Color moteColor;
            switch (theme)
            {
                case LevelTheme.Forest: moteColor = new Color(224, 248, 164, 170); break;
                case LevelTheme.Cave: moteColor = new Color(150, 194, 255, 150); break;
                case LevelTheme.Ruins: moteColor = new Color(244, 220, 154, 150); break;
                case LevelTheme.Factory: moteColor = new Color(184, 192, 204, 135); break;
                case LevelTheme.Cliff: moteColor = new Color(224, 238, 252, 150); break;
                case LevelTheme.Temple: moteColor = new Color(255, 232, 164, 160); break;
                case LevelTheme.Machine: moteColor = new Color(160, 220, 250, 140); break;
                default: moteColor = new Color(232, 182, 255, 160); break;
            }

            for (int i = 0; i < 18; i++)
            {
                float seed = i * 37.13f;
                float fx = (seed * 13f + _time * (6f + (i % 4) * 2.5f)) % Math.Max(1f, worldWidth);
                float fy = 40f + ((seed * 7f + (float) Math.Sin(_time * (0.5f + (i % 3) * 0.17f) + i) * 22f) %
                                  Math.Max(1f, worldHeight - 80f) + worldHeight) % Math.Max(1f, worldHeight - 80f);
                Vector2F screen = Project(new Vector2F(fx, fy));
                if (screen.X < -4f || screen.X > RopeConfig.DesignWidth + 4f || screen.Y < -4f ||
                    screen.Y > RopeConfig.DesignHeight + 4f)
                {
                    continue;
                }

                int a = (int) (moteColor.A * (0.45f + 0.45f * (float) Math.Sin(_time * 1.8f + i * 1.3f)));
                ui.Rect(screen.X, screen.Y, 2f, 2f, new Color(moteColor.R, moteColor.G, moteColor.B, Math.Max(0, a)));
            }
        }
    }
}
