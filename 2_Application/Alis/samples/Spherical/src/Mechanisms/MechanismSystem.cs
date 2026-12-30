// --------------------------------------------------------------------------
//  File:MechanismSystem.cs
//  Alis: SPHERICAL - plates, levers, sensors, doors, platforms, springs, pistons, fans, magnets, conveyors, pulleys, gears, hydraulics and circuits
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The mechanism system class
    /// </summary>
    public static class MechanismSystem
    {
        /// <summary>
        /// Handles the interact using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        public static void HandleInteract(LevelRuntime rt)
        {
            if (rt?.Player?.Body == null) return;
            float px = rt.Player.Body.X, py = rt.Player.Body.Y;
            RuntimeMechanism best = null; float bestD = float.MaxValue;
            for (int i = 0; i < rt.Mechanisms.Count; i++)
            {
                RuntimeMechanism rm = rt.Mechanisms[i];
                if (rm.Def.Kind != MechanismKind.Lever && rm.Def.Kind != MechanismKind.TimerSwitch) continue;
                if (!string.IsNullOrEmpty(rm.Def.RequiresChannel) && !rm.Powered) continue;
                float dx = rm.X - px, dy = rm.Y - py;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float range = Math.Max(40f, rm.Def.Range);
                if (d <= range && d < bestD) { bestD = d; best = rm; }
            }
            if (best == null) return;
            if (best.Def.Kind == MechanismKind.TimerSwitch)
            {
                best.Timer = Math.Max(0.2f, best.Def.Period);
                best.On = true;
                best.Pulse = 1f;
            }
            else
            {
                best.On = !best.On;
                best.Pulse = 1f;
            }
            rt.MechanismActivations++;
            rt.Emit(SphericalEventType.Switch, best.X, best.Y, best.On ? 1f : 0f, best.Def.Label);
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        public static void Update(float dt, LevelRuntime rt)
        {
            if (rt == null) return;
            rt.Signals.Clear();
            // 1. Gather local output channels.
            for (int i = 0; i < rt.Mechanisms.Count; i++)
            {
                RuntimeMechanism rm = rt.Mechanisms[i];
                MechanismDef d = rm.Def;
                if (rm.Pulse > 0f) rm.Pulse = Math.Max(0f, rm.Pulse - dt * 3.2f);
                if (rm.OutputTimer > 0f) { rm.OutputTimer -= dt; if (rm.OutputTimer <= 0f) rm.OutputPulse = false; }
                switch (d.Kind)
                {
                    case MechanismKind.PressurePlate:
                    {
                        float weight = WeightOnRect(rt, d.X, d.Y, d.Width, d.Height, d.RequiredSphere, true, out bool sphereOk);
                        bool on = weight >= d.MinWeight && (string.IsNullOrEmpty(d.RequiredSphere) || sphereOk || weight > d.MinWeight * 1.8f);
                        if (on != rm.On) { rm.Pulse = 1f; rt.Emit(SphericalEventType.Switch, d.X, d.Y, on ? 1f : 0f, d.Label); rt.MechanismActivations++; }
                        rm.On = on;
                        break;
                    }
                    case MechanismKind.ProximitySensor:
                    {
                        bool on = false;
                        for (int b = 0; b < rt.Physics.Bodies.Count; b++)
                        {
                            PhysicsBody body = rt.Physics.Bodies[b];
                            if (!body.IsDynamic) continue;
                            if (body.IsPlayer && !SphereMatches(d.RequiredSphere, rt.Player.Type)) continue;
                            float dx = body.X - d.X, dy = body.Y - d.Y;
                            if (dx * dx + dy * dy <= d.Range * d.Range) { on = true; break; }
                        }
                        if (on != rm.On) { rm.Pulse = 1f; rt.Emit(SphericalEventType.Switch, d.X, d.Y, on ? 1f : 0f, d.Label); }
                        rm.On = on;
                        break;
                    }
                    case MechanismKind.TimerSwitch:
                        if (rm.Timer > 0f) { rm.Timer = Math.Max(0f, rm.Timer - dt); if (rm.Timer <= 0f) rm.On = false; }
                        else rm.On = false;
                        break;
                    case MechanismKind.Lever:
                    case MechanismKind.Spring:
                    case MechanismKind.Launcher:
                    case MechanismKind.Gear:
                        // State driven by interaction/dynamics below.
                        break;
                }
                if (!string.IsNullOrEmpty(d.Channel) && rm.On) rt.Signals[d.Channel] = true;
            }
            // Latched external signals from broken blocks.
            foreach (KeyValuePair<string, bool> kv in rt.ExternalSignals) if (kv.Value) rt.Signals[kv.Key] = true;
            // 2. Propagate electrical/logic wires.
            for (int iter = 0; iter < 8; iter++)
            {
                bool changed = false;
                for (int i = 0; i < rt.Data.Wires.Count; i++)
                {
                    WireDef wire = rt.Data.Wires[i];
                    if (rt.Signals.TryGetValue(wire.FromChannel, out bool on) && on && !(rt.Signals.TryGetValue(wire.ToChannel, out bool to) && to))
                    {
                        rt.Signals[wire.ToChannel] = true; changed = true;
                    }
                }
                if (!changed) break;
            }
            // 3. Update actuators.
            for (int i = 0; i < rt.Mechanisms.Count; i++)
            {
                RuntimeMechanism rm = rt.Mechanisms[i];
                MechanismDef d = rm.Def;
                bool powered = string.IsNullOrEmpty(d.RequiresChannel) || (rt.Signals.TryGetValue(d.RequiresChannel, out bool pw) && pw);
                rm.Powered = powered;
                switch (d.Kind)
                {
                    case MechanismKind.Door: UpdateDoor(dt, rt, rm, powered); break;
                    case MechanismKind.MovingPlatform:
                    case MechanismKind.HydraulicPlatform:
                    case MechanismKind.RetractablePlatform:
                    case MechanismKind.Piston:
                        UpdateLinearPlatform(dt, rt, rm, powered); break;
                    case MechanismKind.RotatingPlatform: UpdateRotating(dt, rm, powered); break;
                    case MechanismKind.Seesaw: UpdateSeesaw(dt, rt, rm); break;
                    case MechanismKind.DisappearingPlatform: UpdateDisappearing(dt, rt, rm, powered); break;
                    case MechanismKind.BreakablePlatform: UpdateBreakable(rm); break;
                    case MechanismKind.Spring:
                    case MechanismKind.Launcher:
                        UpdateSpring(dt, rt, rm, powered); break;
                    case MechanismKind.Fan: UpdateFan(rt, rm, powered); break;
                    case MechanismKind.Magnet: UpdateMagnet(rt, rm, powered); break;
                    case MechanismKind.Conveyor: UpdateConveyor(rt, rm); break;
                    case MechanismKind.Pulley: UpdatePulley(dt, rt, rm); break;
                    case MechanismKind.Gear: UpdateGear(dt, rt, rm, powered); break;
                    case MechanismKind.RopeAnchor: break;
                }
            }
        }

        /// <summary>
        /// Updates the door using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateDoor(float dt, LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null) return;
            bool sphereOk = SphereMatches(d.RequiredSphere, rt.Player.Type);
            bool hasChannel = !string.IsNullOrEmpty(d.RequiresChannel);
            bool active;
            if (d.Auto && !hasChannel) active = sphereOk && PlayerDistance(rt, d.X, d.Y) <= Math.Max(40f, d.Range);
            else if (d.Auto && hasChannel) active = sphereOk && powered && PlayerDistance(rt, d.X, d.Y) <= Math.Max(40f, d.Range);
            else active = sphereOk && powered;
            if (active != rm.On)
            {
                rm.Pulse = 1f;
                rt.Emit(SphericalEventType.Door, d.X, d.Y, active ? 1f : 0f, d.Label);
            }
            rm.On = active;
            rm.OpenAmount = SphericalMath.MoveTowards(rm.OpenAmount, active ? 1f : 0f, dt * 4.5f);
            rm.Body.Collides = !active;
            rm.X = rm.Body.X; rm.Y = rm.Body.Y;
        }

        /// <summary>
        /// Updates the linear platform using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateLinearPlatform(float dt, LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null) return;
            float len = (float)Math.Sqrt(d.MoveX * d.MoveX + d.MoveY * d.MoveY);
            if (len < 0.001f) return;
            float prevX = rm.Body.X, prevY = rm.Body.Y;
            if (d.Kind == MechanismKind.HydraulicPlatform)
            {
                float target = powered ? 1f : 0f;
                rm.Progress = SphericalMath.MoveTowards(rm.Progress, target, dt * Math.Max(10f, d.Speed) / len);
            }
            else if (d.Auto)
            {
                float period = Math.Max(0.15f, d.Period);
                float u = (rt.Elapsed / period + d.Phase) % 1f;
                if (u < 0f) u += 1f;
                float p = 0.5f - 0.5f * (float)Math.Cos(u * Math.PI * 2f);
                if (d.Kind == MechanismKind.Piston) p = SphericalMath.SmoothStep(p);
                rm.Progress = p;
            }
            else
            {
                float target = powered ? 1f : 0f;
                rm.Progress = SphericalMath.MoveTowards(rm.Progress, target, dt * Math.Max(10f, d.Speed) / len);
            }
            float nx = rm.BaseX + d.MoveX * rm.Progress;
            float ny = rm.BaseY + d.MoveY * rm.Progress;
            rm.Body.X = nx; rm.Body.Y = ny;
            rm.Body.KinematicDeltaX = nx - prevX; rm.Body.KinematicDeltaY = ny - prevY;
            if (dt > 0f) { rm.Body.KinematicVX = (nx - prevX) / dt; rm.Body.KinematicVY = (ny - prevY) / dt; }
            rm.X = nx; rm.Y = ny;
            if (rm.Progress > 0.01f && rm.Progress < 0.99f) rm.On = true; else if (d.Kind == MechanismKind.RetractablePlatform) rm.On = rm.Progress > 0.5f;
        }

        /// <summary>
        /// Updates the rotating using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateRotating(float dt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null) return;
            if (d.Auto || powered)
            {
                rm.Angle += d.Speed * dt;
                if (rm.Angle > 360f) rm.Angle -= 360f; else if (rm.Angle < -360f) rm.Angle += 360f;
                rm.Body.Rotation = rm.Angle * (float)Math.PI / 180f;
            }
            rm.X = rm.Body.X; rm.Y = rm.Body.Y;
        }

        /// <summary>
        /// Updates the seesaw using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        private static void UpdateSeesaw(float dt, LevelRuntime rt, RuntimeMechanism rm)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null) return;
            float left = 0f, right = 0f;
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic) continue;
                float dx = b.X - rm.Body.X, dy = b.Y - rm.Body.Y;
                if (Math.Abs(dx) > d.Width * 0.5f + 12f || Math.Abs(dy) > d.Height * 0.5f + 70f) continue;
                if (dx < 0f) left += b.Mass; else right += b.Mass;
            }
            float maxAngle = Math.Max(4f, d.Strength);
            float target = SphericalMath.Clamp((right - left) * 14f, -maxAngle, maxAngle);
            rm.Angle = SphericalMath.MoveTowards(rm.Angle, target, dt * 75f);
            rm.Body.Rotation = rm.Angle * (float)Math.PI / 180f;
            rm.X = rm.Body.X; rm.Y = rm.Body.Y;
        }

        /// <summary>
        /// Updates the disappearing using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateDisappearing(float dt, LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null) return;
            float period = Math.Max(0.25f, d.Period);
            float onTime = Math.Max(0.08f, d.ParamA > 0f ? d.ParamA : 1.4f);
            float u = ((rt.Elapsed / period + d.Phase) % 1f + 1f) % 1f;
            bool cycles = string.IsNullOrEmpty(d.RequiresChannel) || powered;
            bool visible = !cycles || u < onTime / period;
            if (visible != rm.Visible)
            {
                rm.Visible = visible; rm.Pulse = 1f;
                rt.Emit(SphericalEventType.Platform, d.X, d.Y, visible ? 1f : 0f, d.Label);
            }
            rm.On = visible;
            rm.Body.Collides = visible;
        }

        /// <summary>
        /// Updates the breakable using the specified rm
        /// </summary>
        /// <param name="rm">The rm</param>
        private static void UpdateBreakable(RuntimeMechanism rm)
        {
            if (rm.Body == null) return;
            rm.Visible = !rm.Broken;
            rm.Body.Collides = !rm.Broken;
            rm.On = rm.Broken;
        }

        /// <summary>
        /// Updates the spring using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateSpring(float dt, LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (!string.IsNullOrEmpty(d.RequiresChannel) && !powered) return;
            if (rm.Cooldown > 0f) { rm.Cooldown = Math.Max(0f, rm.Cooldown - dt); return; }
            float dx = d.MoveX, dy = d.MoveY;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) { dx = 0f; dy = -1f; len = 1f; }
            dx /= len; dy /= len;
            PhysicsBody hit = null; float best = float.MaxValue;
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || !b.Enabled) continue;
                if (!AabbOverlapBodyRect(b, d.X, d.Y, d.Width, d.Height, 3f)) continue;
                float dist = Math.Abs(b.X - d.X) + Math.Abs(b.Y - d.Y);
                if (dist < best) { best = dist; hit = b; }
            }
            if (hit == null) return;
            if (d.Kind == MechanismKind.Launcher)
            {
                hit.VX = dx * d.Speed; hit.VY = dy * d.Speed;
            }
            else
            {
                float along = hit.VX * dx + hit.VY * dy;
                if (along < d.Speed) { hit.VX += dx * (d.Speed - along); hit.VY += dy * (d.Speed - along); }
            }
            rm.Cooldown = Math.Max(0.12f, d.Period);
            rm.Pulse = 1f; rm.On = true;
            rt.Emit(SphericalEventType.Spring, d.X, d.Y, d.Speed, d.Label);
        }

        /// <summary>
        /// Updates the fan using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateFan(LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (!string.IsNullOrEmpty(d.RequiresChannel) && !powered) { rm.On = false; return; }
            rm.On = true;
            float minX = d.X - d.Width * 0.5f, maxX = d.X + d.Width * 0.5f, minY = d.Y - d.Height * 0.5f, maxY = d.Y + d.Height * 0.5f;
            float force = d.Speed;
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || !b.Enabled) continue;
                if (b.X < minX || b.X > maxX || b.Y < minY || b.Y > maxY) continue;
                float scale = b.IsPlayer ? 1f : 0.85f;
                b.AX += d.MoveX * force * scale;
                b.AY += d.MoveY * force * scale;
            }
        }

        /// <summary>
        /// Updates the magnet using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateMagnet(LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            if (!string.IsNullOrEmpty(d.RequiresChannel) && !powered) { rm.On = false; return; }
            rm.On = true;
            float range = Math.Max(20f, d.Range);
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || !b.Enabled) continue;
                if (b.IsPlayer)
                {
                    if (!rt.Player.Def.MagneticAbility) continue;
                }
                else if (!b.Magnetic && b.Material != MaterialType.Metal && b.Material != MaterialType.Magnetic) continue;
                float dx = d.X - b.X, dy = d.Y - b.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > range || dist < 0.01f) continue;
                float factor = 1f - dist / range;
                float force = d.Strength * 3000f * factor;
                float scale = b.IsPlayer ? 1f : Math.Max(0.55f, 1.4f * b.InvMass);
                b.AX += dx / dist * force * scale;
                b.AY += dy / dist * force * scale;
            }
        }

        /// <summary>
        /// Updates the conveyor using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        private static void UpdateConveyor(LevelRuntime rt, RuntimeMechanism rm)
        {
            MechanismDef d = rm.Def;
            rm.On = true;
            float dir = d.MoveX >= 0f ? 1f : -1f;
            float target = d.Speed * dir;
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || !b.Enabled) continue;
                float dx = Math.Abs(b.X - d.X), dy = Math.Abs(b.Y - d.Y);
                if (dx > d.Width * 0.5f + (b.Shape == BodyShape.Circle ? b.Radius * 0.4f : 0f)) continue;
                if (dy > d.Height * 0.5f + (b.Shape == BodyShape.Circle ? b.Radius + 6f : b.HalfHeight + 6f)) continue;
                float a = SphericalMath.Clamp((target - b.VX) * 9f, -1800f, 1800f);
                b.AX += a;
            }
        }

        /// <summary>
        /// Updates the pulley using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        private static void UpdatePulley(float dt, LevelRuntime rt, RuntimeMechanism rm)
        {
            MechanismDef d = rm.Def;
            if (rm.Body == null || rm.BodyB == null) return;
            float loadA = WeightOnPlatform(rt, rm.Body, d.Width, d.Height);
            float loadB = WeightOnPlatform(rt, rm.BodyB, d.Width, d.Height);
            float maxTravel = Math.Max(20f, d.ParamA);
            if (loadA > loadB + 0.12f) rm.Offset = Math.Min(maxTravel, rm.Offset + d.Speed * dt);
            else if (loadB > loadA + 0.12f) rm.Offset = Math.Max(-maxTravel, rm.Offset - d.Speed * dt);
            float ax = rm.BaseX, ay = rm.BaseY + rm.Offset;
            float bx = rm.BaseX2, by = rm.BaseY2 - rm.Offset;
            float pax = rm.Body.X, pay = rm.Body.Y, pbx = rm.BodyB.X, pby = rm.BodyB.Y;
            rm.Body.X = ax; rm.Body.Y = ay; rm.BodyB.X = bx; rm.BodyB.Y = by;
            rm.Body.KinematicDeltaX = ax - pax; rm.Body.KinematicDeltaY = ay - pay;
            rm.BodyB.KinematicDeltaX = bx - pbx; rm.BodyB.KinematicDeltaY = by - pby;
            if (dt > 0f)
            {
                rm.Body.KinematicVX = (ax - pax) / dt; rm.Body.KinematicVY = (ay - pay) / dt;
                rm.BodyB.KinematicVX = (bx - pbx) / dt; rm.BodyB.KinematicVY = (by - pby) / dt;
            }
            rm.X = ax; rm.Y = ay; rm.On = Math.Abs(rm.Offset) > 1f;
        }

        /// <summary>
        /// Updates the gear using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="rt">The rt</param>
        /// <param name="rm">The rm</param>
        /// <param name="powered">The powered</param>
        private static void UpdateGear(float dt, LevelRuntime rt, RuntimeMechanism rm, bool powered)
        {
            MechanismDef d = rm.Def;
            float radius = Math.Max(8f, d.Width * 0.5f);
            bool hasChannel = !string.IsNullOrEmpty(d.RequiresChannel);
            bool motor = (d.Auto && !hasChannel) || (hasChannel && powered) || (d.Auto && powered);
            if (hasChannel && !powered) motor = false;
            float target = 0f;
            if (motor) target = d.Speed;
            else
            {
                // Rolling contact can drive the gear mechanically.
                for (int i = 0; i < rt.Physics.Bodies.Count; i++)
                {
                    PhysicsBody b = rt.Physics.Bodies[i];
                    if (!b.IsDynamic || !b.Enabled) continue;
                    float dx = b.X - d.X, dy = b.Y - d.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist <= radius + (b.Shape == BodyShape.Circle ? b.Radius : Math.Max(b.HalfWidth, b.HalfHeight)) + 8f)
                    {
                        target = b.VX / radius * (180f / (float)Math.PI) * 0.75f;
                        break;
                    }
                }
            }
            rm.AngularSpeed = SphericalMath.MoveTowards(rm.AngularSpeed, target, dt * 420f);
            rm.GearAngle += rm.AngularSpeed * dt;
            rm.Angle = rm.GearAngle % 360f;
            float threshold = d.ParamA > 0f ? d.ParamA : 90f;
            if (!rm.On && Math.Abs(rm.GearAngle) >= threshold)
            {
                rm.On = true; rm.Pulse = 1f;
                rt.Emit(SphericalEventType.Mechanism, d.X, d.Y, 1f, "Gear engaged");
                rt.MechanismActivations++;
            }
        }

        /// <summary>
        /// Spheres the matches using the specified required
        /// </summary>
        /// <param name="required">The required</param>
        /// <param name="current">The current</param>
        /// <returns>The bool</returns>
        public static bool SphereMatches(string required, SphereType current)
        {
            if (string.IsNullOrEmpty(required)) return true;
            return Enum.TryParse(required, out SphereType req) && req == current;
        }

        /// <summary>
        /// Players the distance using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The float</returns>
        private static float PlayerDistance(LevelRuntime rt, float x, float y)
        {
            float dx = rt.Player.Body.X - x, dy = rt.Player.Body.Y - y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Aabbs the overlap body rect using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="expand">The expand</param>
        /// <returns>The bool</returns>
        public static bool AabbOverlapBodyRect(PhysicsBody b, float cx, float cy, float w, float h, float expand)
        {
            float minX = cx - w * 0.5f - expand, maxX = cx + w * 0.5f + expand;
            float minY = cy - h * 0.5f - expand, maxY = cy + h * 0.5f + expand;
            return !(b.MaxX < minX || b.MinX > maxX || b.MaxY < minY || b.MinY > maxY);
        }

        /// <summary>
        /// Weights the on rect using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="requiredSphere">The required sphere</param>
        /// <param name="plateRules">The plate rules</param>
        /// <param name="requiredSpherePresent">The required sphere present</param>
        /// <returns>The total</returns>
        public static float WeightOnRect(LevelRuntime rt, float cx, float cy, float w, float h, string requiredSphere, bool plateRules, out bool requiredSpherePresent)
        {
            requiredSpherePresent = string.IsNullOrEmpty(requiredSphere);
            float total = 0f;
            float minX = cx - w * 0.5f - 4f, maxX = cx + w * 0.5f + 4f;
            float minY = cy - h * 0.5f - (plateRules ? 14f : 4f), maxY = cy + h * 0.5f + (plateRules ? 14f : 4f);
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || !b.Enabled) continue;
                if (b.MaxX < minX || b.MinX > maxX || b.MaxY < minY || b.MinY > maxY) continue;
                if (b.IsPlayer)
                {
                    bool match = SphereMatches(requiredSphere, rt.Player.Type);
                    if (requiredSpherePresent != match) requiredSpherePresent = match;
                    if (!match && plateRules) continue;
                }
                total += b.Mass;
            }
            return total;
        }

        /// <summary>
        /// Weights the on platform using the specified rt
        /// </summary>
        /// <param name="rt">The rt</param>
        /// <param name="platform">The platform</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The total</returns>
        public static float WeightOnPlatform(LevelRuntime rt, PhysicsBody platform, float width, float height)
        {
            if (platform == null) return 0f;
            float total = 0f;
            float minX = platform.X - width * 0.5f, maxX = platform.X + width * 0.5f;
            float top = platform.Y - height * 0.5f;
            for (int i = 0; i < rt.Physics.Bodies.Count; i++)
            {
                PhysicsBody b = rt.Physics.Bodies[i];
                if (!b.IsDynamic || b == platform || !b.Enabled) continue;
                if (b.MaxX < minX || b.MinX > maxX) continue;
                float gap = top - b.MaxY;
                if (gap >= -10f && gap <= 14f) total += b.Mass;
            }
            return total;
        }
    }
}
