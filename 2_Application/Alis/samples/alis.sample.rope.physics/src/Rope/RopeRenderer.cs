// --------------------------------------------------------------------------
//  File:RopeRenderer.cs
//  Alis: ROPEBOUND - Physics Adventure - geometry-driven rope/chain/cable renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Draws ropes directly from the interpolated positions of their simulated particles:
    ///     shadow, thick core, highlight, knots/chain links and tension tinting. The visual is
    ///     always generated from the physics geometry so it never desyncs from simulation.
    /// </summary>
    public static class RopeRenderer
    {
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly List<Vector2F> ScreenPoints = new List<Vector2F>(64);

        /// <summary>Draws all ropes in the manager.</summary>
        public static void DrawRopes(UiBatch ui, RopeManager ropes, Camera2D camera, float alpha, Vector2F screenOffset,
            float time, int highlightedRopeId = 0)
        {
            if (ui == null || ropes == null || camera == null)
            {
                return;
            }

            for (int i = 0; i < ropes.Ropes.Count; i++)
            {
                DrawRope(ui, ropes.Ropes[i], camera, alpha, screenOffset, time, ropes.Ropes[i].Id == highlightedRopeId);
            }
        }

        /// <summary>Draws a single rope from simulated particle geometry.</summary>
        public static void DrawRope(UiBatch ui, Rope rope, Camera2D camera, float alpha, Vector2F screenOffset,
            float time, bool highlighted = false)
        {
            if (ui == null || rope == null || camera == null || rope.Particles.Count < 2)
            {
                return;
            }

            float a = Vec.Clamp(alpha, 0f, 1f);
            ScreenPoints.Clear();
            for (int i = 0; i < rope.Particles.Count; i++)
            {
                PhysicsParticle p = rope.Particles[i];
                Vector2F world = Vec.Lerp(p.RenderPreviousPosition, p.Position, a);
                ScreenPoints.Add(Vec.Add(camera.WorldToScreen(world), screenOffset));
            }

            bool broken = rope.State != RopeState.Active;
            float tension = Vec.Clamp(rope.Tension / 45f, 0f, 1f);
            Color main;
            Color highlight;
            if (broken)
            {
                main = new Color(154, 92, 92, 230);
                highlight = new Color(210, 146, 138, 150);
            }
            else if (rope.VisualStyle == RopeVisualStyle.Chain)
            {
                main = Mix(new Color(126, 138, 158, 245), new Color(220, 156, 104, 245), tension * 0.55f);
                highlight = new Color(220, 232, 246, 185);
            }
            else if (rope.VisualStyle == RopeVisualStyle.Cable)
            {
                main = Mix(new Color(72, 88, 112, 245), new Color(228, 144, 94, 245), tension * 0.55f);
                highlight = new Color(150, 186, 220, 170);
            }
            else
            {
                main = Mix(new Color(164, 122, 78, 250), new Color(240, 154, 88, 250), tension * 0.55f);
                highlight = new Color(230, 196, 142, 190);
            }

            if (highlighted)
            {
                main = Mix(main, new Color(255, 244, 178, 255), 0.35f);
            }

            float thickness = Math.Max(1.8f, rope.Thickness * 0.78f);
            float zoom = Math.Max(0.5f, camera.Zoom);
            // Soft drop shadow.
            for (int i = 0; i + 1 < ScreenPoints.Count; i++)
            {
                Vector2F p0 = ScreenPoints[i];
                Vector2F p1 = ScreenPoints[i + 1];
                ui.Line(p0.X + 1.4f, p0.Y + 1.8f, p1.X + 1.4f, p1.Y + 1.8f, thickness * zoom + 0.8f,
                    new Color(14, 18, 24, 74));
            }

            for (int i = 0; i + 1 < ScreenPoints.Count; i++)
            {
                Vector2F p0 = ScreenPoints[i];
                Vector2F p1 = ScreenPoints[i + 1];
                if (rope.VisualStyle == RopeVisualStyle.Chain && !broken)
                {
                    // Alternating link bars give a visible chain cadence along the geometry.
                    bool alt = (i & 1) == 0;
                    float w = Math.Max(1.6f, thickness * zoom * (alt ? 0.82f : 1.05f));
                    ui.Line(p0.X, p0.Y, p1.X, p1.Y, w, main);
                    if (alt)
                    {
                        Vector2F mid = Vec.Lerp(p0, p1, 0.5f);
                        ui.Rect(mid.X - 1.4f, mid.Y - 1.2f, 2.8f, 2.4f, highlight);
                    }
                }
                else
                {
                    ui.Line(p0.X, p0.Y, p1.X, p1.Y, thickness * zoom, main);
                    Vector2F n = Vec.Perp(Vec.Normalize(Vec.Sub(p1, p0)));
                    float off = Math.Max(0.5f, thickness * 0.28f * zoom);
                    ui.Line(p0.X - n.X * off, p0.Y - n.Y * off, p1.X - n.X * off, p1.Y - n.Y * off,
                        Math.Max(0.8f, thickness * 0.22f * zoom), highlight);
                }
            }

            // Knots / end hooks at particle joints add organic rope texture.
            for (int i = 0; i < ScreenPoints.Count; i++)
            {
                Vector2F p = ScreenPoints[i];
                bool endpoint = i == 0 || i == ScreenPoints.Count - 1;
                if (broken)
                {
                    if (endpoint)
                    {
                        ui.Rect(p.X - 2.5f, p.Y - 2.5f, 5f, 5f, new Color(176, 84, 84, 220));
                    }

                    continue;
                }

                if (rope.VisualStyle == RopeVisualStyle.Chain)
                {
                    if ((i & 1) == 0 || endpoint)
                    {
                        float s = endpoint ? 4.4f : 3f;
                        ui.Outline(p.X - s * 0.5f, p.Y - s * 0.5f, s, s, 1f, highlight);
                    }
                }
                else if ((i & 1) == 0 || endpoint)
                {
                    float s = endpoint ? 4f : 2.6f;
                    ui.Rect(p.X - s * 0.5f, p.Y - s * 0.5f, s, s, endpoint ? highlight : main);
                    if (endpoint)
                    {
                        ui.Rect(p.X - 1f, p.Y - 1f, 2f, 2f, new Color(60, 44, 34, 230));
                    }
                }
            }

            // Taut ropes emit subtle shimmering tension notches along the center.
            if (!broken && rope.IsTaut && tension > 0.3f)
            {
                int marks = Math.Min(4, ScreenPoints.Count / 4);
                for (int m = 1; m <= marks; m++)
                {
                    int idx = Vec.ClampInt(m * ScreenPoints.Count / (marks + 1), 0, ScreenPoints.Count - 1);
                    Vector2F p = ScreenPoints[idx];
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(time * 9f + rope.Id + m);
                    ui.Rect(p.X - 1.5f, p.Y - 1.5f, 3f, 3f,
                        new Color(255, 236, 160, (int) (90 + 100 * pulse)));
                }
            }
        }

        /// <summary>
        /// Mixes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The color</returns>
        private static Color Mix(Color a, Color b, float t)
        {
            t = Vec.Clamp(t, 0f, 1f);
            return new Color(
                (int) (a.R + (b.R - a.R) * t),
                (int) (a.G + (b.G - a.G) * t),
                (int) (a.B + (b.B - a.B) * t),
                (int) (a.A + (b.A - a.A) * t));
        }
    }
}
