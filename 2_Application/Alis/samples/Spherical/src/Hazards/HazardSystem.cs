// --------------------------------------------------------------------------
//  File:HazardSystem.cs
//  Alis: SPHERICAL - spikes, lasers, crushers, saws, electric zones, fire, water, crush zones, falling blocks
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The hazard system class
    /// </summary>
    public static class HazardSystem
    {
        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <returns>The runtime hazard</returns>
        public static RuntimeHazard Update(float dt, LevelRuntime rt)
        {
            if (rt == null || rt.Player?.Body == null) return null;
            rt.HitHazard = null;
            PhysicsBody p = rt.Player.Body;
            float elapsed = rt.Elapsed;
            for (int i = 0; i < rt.Hazards.Count; i++)
            {
                RuntimeHazard rh = rt.Hazards[i];
                HazardDef d = rh.Def;
                float period = Math.Max(0.1f, d.Period);
                float phase = period > 0f ? ((elapsed / period + d.Phase) % 1f + 1f) % 1f : 0f;
                bool visual = true, hit = false;
                switch (d.Kind)
                {
                    case HazardKind.Spikes:
                        rh.X = d.X; rh.Y = d.Y;
                        hit = CircleRect(p.X, p.Y, p.Radius * 0.78f, d.X, d.Y, d.Width, d.Height);
                        break;
                    case HazardKind.Laser:
                    case HazardKind.ElectricZone:
                    case HazardKind.CrushZone:
                    case HazardKind.UnstableGravity:
                        visual = phase < Math.Max(0.05f, d.ActiveRatio);
                        rh.X = d.X; rh.Y = d.Y;
                        if (visual) hit = CircleRect(p.X, p.Y, p.Radius * 0.82f, d.X, d.Y, d.Width, d.Height);
                        break;
                    case HazardKind.Fire:
                        rh.X = d.X; rh.Y = d.Y;
                        if (rt.Player.Type != SphereType.Fire) hit = CircleRect(p.X, p.Y, p.Radius * 0.75f, d.X, d.Y + 8f, d.Width, d.Height);
                        break;
                    case HazardKind.DeepWater:
                        rh.X = d.X; rh.Y = d.Y;
                        hit = CircleRect(p.X, p.Y, p.Radius * 0.82f, d.X, d.Y, d.Width, d.Height);
                        break;
                    case HazardKind.Saw:
                    {
                        float moveScale = 0.5f - 0.5f * (float)Math.Cos(phase * Math.PI * 2f);
                        rh.X = d.X + d.MoveX * moveScale; rh.Y = d.Y + d.MoveY * moveScale;
                        rh.Angle += d.Speed * dt;
                        float dx = p.X - rh.X, dy = p.Y - rh.Y;
                        hit = dx * dx + dy * dy <= (d.Radius + p.Radius * 0.72f) * (d.Radius + p.Radius * 0.72f);
                        break;
                    }
                    case HazardKind.Crusher:
                    {
                        float moveScale = 0.5f - 0.5f * (float)Math.Cos(phase * Math.PI * 2f);
                        rh.X = d.X + d.MoveX * moveScale; rh.Y = d.Y + d.MoveY * moveScale;
                        if (rh.Body != null)
                        {
                            float prevX = rh.Body.X, prevY = rh.Body.Y;
                            rh.Body.X = rh.X; rh.Body.Y = rh.Y;
                            rh.Body.KinematicDeltaX = rh.X - prevX; rh.Body.KinematicDeltaY = rh.Y - prevY;
                            if (dt > 0f) { rh.Body.KinematicVX = (rh.X - prevX) / dt; rh.Body.KinematicVY = (rh.Y - prevY) / dt; }
                        }
                        hit = rt.Physics.OverlapCircle(p.X, p.Y, p.Radius * 0.95f, rh.Body) || rt.Physics.OverlapCircle(rt.PreStepX, rt.PreStepY, p.Radius * 0.95f, rh.Body);
                        break;
                    }
                    case HazardKind.FallingBlock:
                    {
                        float pFrac;
                        if (phase < 0.18f) pFrac = 0f;
                        else if (phase < 0.55f) pFrac = (phase - 0.18f) / 0.37f;
                        else if (phase < 0.78f) pFrac = 1f;
                        else pFrac = 1f - (phase - 0.78f) / 0.22f;
                        rh.X = d.X; rh.Y = d.Y + d.MoveY * pFrac;
                        if (rh.Body != null)
                        {
                            float prevX = rh.Body.X, prevY = rh.Body.Y;
                            rh.Body.X = rh.X; rh.Body.Y = rh.Y;
                            rh.Body.KinematicDeltaX = rh.X - prevX; rh.Body.KinematicDeltaY = rh.Y - prevY;
                            if (dt > 0f) { rh.Body.KinematicVX = (rh.X - prevX) / dt; rh.Body.KinematicVY = (rh.Y - prevY) / dt; }
                        }
                        hit = pFrac > 0.10f && (rt.Physics.OverlapCircle(p.X, p.Y, p.Radius * 0.78f, rh.Body) || rt.Physics.OverlapCircle(rt.PreStepX, rt.PreStepY, p.Radius * 0.78f, rh.Body));
                        break;
                    }
                    default:
                        rh.X = d.X; rh.Y = d.Y;
                        break;
                }
                rh.Active = visual;
                if (visual && hit)
                {
                    if (!rh.Triggered) { rh.Triggered = true; rt.Emit(SphericalEventType.Hazard, rh.X, rh.Y, (float)d.Kind, d.Kind.ToString()); }
                    return rh;
                }
            }
            return null;
        }

        /// <summary>
        /// Circles the rect using the specified cx
        /// </summary>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        public static bool CircleRect(float cx, float cy, float radius, float rx, float ry, float w, float h)
        {
            float minX = rx - w * 0.5f, maxX = rx + w * 0.5f, minY = ry - h * 0.5f, maxY = ry + h * 0.5f;
            float nx = Math.Max(minX, Math.Min(maxX, cx));
            float ny = Math.Max(minY, Math.Min(maxY, cy));
            float dx = cx - nx, dy = cy - ny;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
