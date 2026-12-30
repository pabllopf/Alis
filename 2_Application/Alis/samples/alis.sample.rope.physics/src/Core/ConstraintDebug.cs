// --------------------------------------------------------------------------
//  File:ConstraintDebug.cs
//  Alis: ROPEBOUND - Physics Adventure - constraint debug rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Draws constraint links, endpoint markers, solver errors and labels for debugging.</summary>
    public static class ConstraintDebug
    {
        /// <summary>Renders solver constraints and rope anchor bindings.</summary>
        public static void Draw(UiBatch ui, ConstraintSolver solver, RopeManager ropes,
            Func<Vector2F, Vector2F> transform, float alpha, bool drawConstraints, bool drawErrors, bool drawLabels)
        {
            if (ui == null || transform == null)
            {
                return;
            }

            if (drawConstraints && solver != null)
            {
                for (int i = 0; i < solver.Constraints.Count; i++)
                {
                    IPhysicsConstraint constraint = solver.Constraints[i];
                    if (constraint == null || !constraint.IsValid())
                    {
                        continue;
                    }

                    Vector2F a = ConstraintPoint(transform, constraint.DebugPointA);
                    Vector2F b = ConstraintPoint(transform, constraint.DebugPointB);
                    if (!Vec.IsFinite(a) || !Vec.IsFinite(b))
                    {
                        continue;
                    }

                    Color color = constraint.Enabled
                        ? new Color(255, 196, 92, 220)
                        : new Color(140, 152, 168, 170);
                    ui.Line(a.X, a.Y, b.X, b.Y, 1.4f, color);
                    ui.Rect(a.X - 1.5f, a.Y - 1.5f, 3f, 3f, color);
                    ui.Rect(b.X - 1.5f, b.Y - 1.5f, 3f, 3f, color);

                    if (drawErrors && constraint.LastError > 0.05f)
                    {
                        float error = Vec.Clamp(Math.Abs(constraint.LastError) * 8f, 2f, 28f);
                        Vector2F mid = Vec.Lerp(a, b, 0.5f);
                        Color errorColor = constraint.LastError > 2f
                            ? new Color(255, 96, 96, 230)
                            : new Color(255, 224, 120, 220);
                        ui.Rect(mid.X - error * 0.5f, mid.Y - 1.5f, error, 3f, errorColor);
                    }

                    if (drawLabels)
                    {
                        Vector2F mid = Vec.Lerp(a, b, 0.5f);
                        string label = string.Format(CultureInfo.InvariantCulture, "{0} #{1}",
                            string.IsNullOrEmpty(constraint.Kind) ? "C" : constraint.Kind, constraint.Id);
                        if (drawErrors && constraint.LastError > 0.05f)
                        {
                            label += string.Format(CultureInfo.InvariantCulture, " e={0:0.00}", constraint.LastError);
                        }

                        ui.Text(label, mid.X + 3f, mid.Y - 10f, new Color(232, 238, 220, 225), 0.55f);
                    }
                }
            }

            if (drawConstraints && ropes != null)
            {
                for (int r = 0; r < ropes.Ropes.Count; r++)
                {
                    Rope rope = ropes.Ropes[r];
                    for (int i = 0; i < rope.AnchorBindings.Count; i++)
                    {
                        RopeAnchorBinding binding = rope.AnchorBindings[i];
                        if (binding == null || binding.Anchor == null || binding.Particle == null)
                        {
                            continue;
                        }

                        Vector2F a = ConstraintPoint(transform, binding.Anchor.GetWorldPosition());
                        Vector2F b = ConstraintPoint(transform, binding.Particle.Position);
                        if (!Vec.IsFinite(a) || !Vec.IsFinite(b))
                        {
                            continue;
                        }

                        ui.Line(a.X, a.Y, b.X, b.Y, 1.2f, new Color(120, 220, 255, 210));
                        if (drawLabels)
                        {
                            ui.Text("PIN", b.X + 2f, b.Y - 9f, new Color(182, 236, 255, 220), 0.5f);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Constraints the point using the specified transform
        /// </summary>
        /// <param name="transform">The transform</param>
        /// <param name="point">The point</param>
        /// <returns>The vector</returns>
        private static Vector2F ConstraintPoint(Func<Vector2F, Vector2F> transform, Vector2F point)
        {
            if (!Vec.IsFinite(point))
            {
                return new Vector2F(float.NaN, float.NaN);
            }

            Vector2F result = transform(point);
            return Vec.IsFinite(result) ? result : new Vector2F(float.NaN, float.NaN);
        }
    }
}
