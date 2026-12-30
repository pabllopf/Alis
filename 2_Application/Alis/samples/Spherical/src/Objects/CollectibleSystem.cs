// --------------------------------------------------------------------------
//  File:CollectibleSystem.cs
//  Alis: SPHERICAL - collectibles, secrets, checkpoints, breakable/meltable blocks, energy barriers and goal conditions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The collectible system class
    /// </summary>
    public static class CollectibleSystem
    {
        /// <summary>
        /// Prepares the energy barriers using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        public static void PrepareEnergyBarriers(LevelRuntime rt)
        {
            if (rt?.Player?.Body == null) return;
            PhysicsBody p = rt.Player.Body;
            bool canPhase = rt.Player.Type == SphereType.Energy && rt.Player.EnergyCharge > 0.5f;
            rt.Player.EnergyPhasing = false;
            for (int i = 0; i < rt.EnergyBarriers.Count; i++)
            {
                PhysicsBody barrier = rt.EnergyBarriers[i];
                if (!barrier.Enabled) continue;
                bool near = rt.Physics.OverlapCircle(p.X, p.Y, p.Radius + 14f, barrier) || (Math.Abs(p.X - barrier.X) < barrier.HalfWidth + p.Radius + 26f && Math.Abs(p.Y - barrier.Y) < barrier.HalfHeight + p.Radius + 26f);
                if (canPhase && near)
                {
                    barrier.IgnoreBody = p;
                    rt.Player.EnergyPhasing = true;
                }
                else barrier.IgnoreBody = null;
            }
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <returns>The bool</returns>
        public static bool Update(float dt, LevelRuntime rt)
        {
            if (rt?.Player?.Body == null) return false;
            PhysicsBody p = rt.Player.Body;
            if (rt.MessageTimer > 0f) rt.MessageTimer = Math.Max(0f, rt.MessageTimer - dt);
            UpdateBreakables(rt, p);
            // Pickups.
            for (int i = 0; i < rt.Pickups.Count; i++)
            {
                RuntimePickup rp = rt.Pickups[i];
                if (rp.Collected) continue;
                float dx = p.X - rp.Def.X, dy = p.Y - rp.Def.Y;
                if (dx * dx + dy * dy > (rp.Def.Radius + p.Radius + 4f) * (rp.Def.Radius + p.Radius + 4f)) continue;
                rp.Collected = true;
                if (rp.Def.Kind == PickupKind.EnergyOrb) rt.OrbsCollected++;
                else if (rp.Def.Kind == PickupKind.HiddenKey) rt.KeysCollected++;
                else rt.GoldenCollected++;
                rt.Emit(SphericalEventType.Pickup, rp.Def.X, rp.Def.Y, (float)rp.Def.Kind, rp.Def.Kind.ToString());
            }
            // Checkpoints.
            for (int i = 0; i < rt.Checkpoints.Count; i++)
            {
                RuntimeCheckpoint cp = rt.Checkpoints[i];
                if (cp.Reached) continue;
                float dx = p.X - cp.Def.X, dy = p.Y - cp.Def.Y;
                if (dx * dx + dy * dy <= 42f * 42f)
                {
                    cp.Reached = true;
                    rt.RespawnX = cp.Def.X; rt.RespawnY = cp.Def.Y;
                    rt.SetMessage("Checkpoint reached", 1.8f);
                    rt.Emit(SphericalEventType.Pickup, cp.Def.X, cp.Def.Y, 100f, "Checkpoint");
                }
            }
            // Secret chambers.
            for (int i = 0; i < rt.Secrets.Count; i++)
            {
                RuntimeSecret sec = rt.Secrets[i];
                if (sec.Found) continue;
                if (p.X >= sec.Def.X && p.X <= sec.Def.X + sec.Def.Width && p.Y >= sec.Def.Y && p.Y <= sec.Def.Y + sec.Def.Height)
                {
                    sec.Found = true; rt.SecretsFound++;
                    rt.SetMessage("Secret discovered: " + sec.Def.Name, 2.4f);
                    rt.Emit(SphericalEventType.Pickup, p.X, p.Y, 200f, sec.Def.Name);
                }
            }
            // Goal.
            float gx = p.X - rt.Data.GoalX, gy = p.Y - rt.Data.GoalY;
            bool atGoal = gx * gx + gy * gy <= (rt.Data.GoalRadius + p.Radius * 0.35f) * (rt.Data.GoalRadius + p.Radius * 0.35f);
            if (atGoal && rt.KeysCollected >= rt.Data.GoalRequiredKeys)
            {
                rt.Completed = true;
                return true;
            }
            if (atGoal && rt.KeysCollected < rt.Data.GoalRequiredKeys)
            {
                if (!rt.ReachedGoalBlockedByKeys)
                {
                    rt.ReachedGoalBlockedByKeys = true;
                    int need = rt.Data.GoalRequiredKeys - rt.KeysCollected;
                    rt.SetMessage("Exit locked: find " + need + " hidden key" + (need == 1 ? string.Empty : "s") + ".", 2.6f);
                }
            }
            else rt.ReachedGoalBlockedByKeys = false;
            return false;
        }

        /// <summary>
        /// Updates the breakables using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="p">The </param>
        private static void UpdateBreakables(LevelRuntime rt, PhysicsBody p)
        {
            // Static platform blocks that can break or melt.
            for (int i = 0; i < rt.Platforms.Count; i++)
            {
                RuntimePlatform rp = rt.Platforms[i];
                if (rp.Broken || rp.Melted || rp.Body == null || !rp.Body.Enabled) continue;
                PlatformDef d = rp.Def;
                if (!d.Breakable && !d.Meltable) continue;
                if (d.Meltable && rt.Player.Type == SphereType.Fire && rt.Physics.OverlapCircle(p.X, p.Y, p.Radius + 4f, rp.Body))
                {
                    BreakPlatform(rt, rp, true);
                    continue;
                }
                if (!d.Breakable) continue;
                float threshold = (d.Material == MaterialType.Crystal && rt.Player.Type == SphereType.Heavy) ? 110f : 310f;
                for (int k = 0; k < rt.Physics.Impacts.Count; k++)
                {
                    ImpactEvent imp = rt.Physics.Impacts[k];
                    if (imp.BodyA != rp.Body && imp.BodyB != rp.Body) continue;
                    PhysicsBody other = imp.BodyA == rp.Body ? imp.BodyB : imp.BodyA;
                    float limit = threshold;
                    if (rt.Player.Type == SphereType.Heavy && other == p && d.Material == MaterialType.Crystal) limit = 110f;
                    if (imp.Speed >= limit) { BreakPlatform(rt, rp, false); break; }
                }
            }
            // Mechanism breakable blocks.
            for (int i = 0; i < rt.Mechanisms.Count; i++)
            {
                RuntimeMechanism rm = rt.Mechanisms[i];
                if (rm.Def.Kind != MechanismKind.BreakablePlatform || rm.Broken || rm.Body == null) continue;
                bool meltable = rm.Def.Material == MaterialType.Ice;
                if (meltable && rt.Player.Type == SphereType.Fire && rt.Physics.OverlapCircle(p.X, p.Y, p.Radius + 4f, rm.Body))
                {
                    BreakMechanism(rt, rm); continue;
                }
                for (int k = 0; k < rt.Physics.Impacts.Count; k++)
                {
                    ImpactEvent imp = rt.Physics.Impacts[k];
                    if (imp.BodyA != rm.Body && imp.BodyB != rm.Body) continue;
                    PhysicsBody other = imp.BodyA == rm.Body ? imp.BodyB : imp.BodyA;
                    float limit = (rm.Def.Material == MaterialType.Crystal && rt.Player.Type == SphereType.Heavy) ? 110f : 310f;
                    if (imp.Speed >= limit) { BreakMechanism(rt, rm); break; }
                }
            }
            // Melt frozen dynamic blocks on contact with the fire ball.
            if (rt.Player.Type == SphereType.Fire)
            {
                for (int i = 0; i < rt.Objects.Count; i++)
                {
                    RuntimeObject ro = rt.Objects[i];
                    if (ro.Destroyed || ro.Body == null || !ro.Body.Enabled) continue;
                    if (ro.Def.Kind != DynamicObjectKind.FrozenBlock) continue;
                    float dx = ro.Body.X - p.X, dy = ro.Body.Y - p.Y;
                    float reach = p.Radius + Math.Max(ro.Body.HalfWidth, ro.Body.HalfHeight) + 6f;
                    if (dx * dx + dy * dy <= reach * reach)
                    {
                        ro.Destroyed = true; ro.Body.Collides = false; ro.Body.Enabled = false;
                        rt.Emit(SphericalEventType.Break, ro.Body.X, ro.Body.Y, 1f, "Frozen block melted");
                    }
                }
            }
        }

        /// <summary>
        /// Breaks the platform using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="rp">The rp</param>
        /// <param name="melted">The melted</param>
        private static void BreakPlatform(LevelRuntime rt, RuntimePlatform rp, bool melted)
        {
            rp.Broken = true; rp.Melted = melted;
            rp.Body.Collides = false; rp.Body.Enabled = false;
            rt.Emit(SphericalEventType.Break, rp.Def.X, rp.Def.Y, melted ? 2f : 1f, melted ? "Melted" : "Shattered");
            if (!string.IsNullOrEmpty(rp.Def.Channel)) rt.ExternalSignals[rp.Def.Channel] = true;
        }

        /// <summary>
        /// Breaks the mechanism using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        private static void BreakMechanism(LevelRuntime rt, RuntimeMechanism rm)
        {
            rm.Broken = true; rm.Pulse = 1f;
            if (rm.Body != null) { rm.Body.Collides = false; rm.Body.Enabled = false; }
            rt.Emit(SphericalEventType.Break, rm.Def.X, rm.Def.Y, 1f, "Block destroyed");
            if (!string.IsNullOrEmpty(rm.Def.Channel)) rt.ExternalSignals[rm.Def.Channel] = true;
        }
    }
}
