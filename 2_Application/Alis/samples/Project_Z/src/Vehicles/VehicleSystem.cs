// --------------------------------------------------------------------------
//  File:VehicleSystem.cs
//  Alis: PROJECT Z - vehicles: types, parts, entering, starting, driving, collisions, fuel, repairs, cargo and noise
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The vehicle definition class
    /// </summary>
    public sealed class VehicleDefinition
    {
        /// <summary>
        /// The type
        /// </summary>
        public VehicleType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The steering rate
        /// </summary>
        public float MaxSpeed, Acceleration, Braking, ReverseSpeed, SteeringRate;
        /// <summary>
        /// The noise radius tiles
        /// </summary>
        public float LengthTiles, WidthTiles, MaxFuel, FuelBurnPerSecond, CargoCapacityKg, NoiseRadiusTiles;
    }

    /// <summary>
    /// The vehicle catalog class
    /// </summary>
    public static class VehicleCatalog
    {
        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The vehicle definition</returns>
        public static VehicleDefinition Get(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.Van: return new VehicleDefinition { Type = type, Name = "Cargo Van", MaxSpeed = 8.2f, Acceleration = 3.8f, Braking = 7.0f, ReverseSpeed = 2.8f, SteeringRate = 1.55f, LengthTiles = 4.2f, WidthTiles = 1.95f, MaxFuel = 60f, FuelBurnPerSecond = 0.045f, CargoCapacityKg = 90f, NoiseRadiusTiles = 22f };
                case VehicleType.Pickup: return new VehicleDefinition { Type = type, Name = "Pickup Truck", MaxSpeed = 8.8f, Acceleration = 4.2f, Braking = 7.5f, ReverseSpeed = 3.0f, SteeringRate = 1.7f, LengthTiles = 4.0f, WidthTiles = 1.9f, MaxFuel = 55f, FuelBurnPerSecond = 0.042f, CargoCapacityKg = 70f, NoiseRadiusTiles = 22f };
                case VehicleType.Ambulance: return new VehicleDefinition { Type = type, Name = "Ambulance", MaxSpeed = 8.8f, Acceleration = 4.0f, Braking = 7.5f, ReverseSpeed = 3.0f, SteeringRate = 1.5f, LengthTiles = 4.4f, WidthTiles = 2.0f, MaxFuel = 65f, FuelBurnPerSecond = 0.050f, CargoCapacityKg = 85f, NoiseRadiusTiles = 24f };
                case VehicleType.PoliceCar: return new VehicleDefinition { Type = type, Name = "Police Cruiser", MaxSpeed = 10.5f, Acceleration = 5.2f, Braking = 9.0f, ReverseSpeed = 3.4f, SteeringRate = 2.05f, LengthTiles = 3.6f, WidthTiles = 1.8f, MaxFuel = 50f, FuelBurnPerSecond = 0.045f, CargoCapacityKg = 35f, NoiseRadiusTiles = 25f };
                case VehicleType.Truck: return new VehicleDefinition { Type = type, Name = "Cargo Truck", MaxSpeed = 7.0f, Acceleration = 3.0f, Braking = 6.5f, ReverseSpeed = 2.2f, SteeringRate = 1.15f, LengthTiles = 5.6f, WidthTiles = 2.25f, MaxFuel = 90f, FuelBurnPerSecond = 0.070f, CargoCapacityKg = 160f, NoiseRadiusTiles = 27f };
                default: return new VehicleDefinition { Type = VehicleType.Car, Name = "Sedan", MaxSpeed = 9.2f, Acceleration = 4.5f, Braking = 8.0f, ReverseSpeed = 3.0f, SteeringRate = 1.9f, LengthTiles = 3.4f, WidthTiles = 1.7f, MaxFuel = 45f, FuelBurnPerSecond = 0.035f, CargoCapacityKg = 45f, NoiseRadiusTiles = 20f };
            }
        }
    }

    /// <summary>
    /// The vehicle system class
    /// </summary>
    public static class VehicleSystem
    {
        /// <summary>
        /// Spawns the vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="type">The type</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="heading">The heading</param>
        /// <param name="hasKeys">The has keys</param>
        /// <returns>The </returns>
        public static Vehicle SpawnVehicle(WorldState world, VehicleType type, float tileX, float tileY, float heading = 0f, bool? hasKeys = null)
        {
            VehicleDefinition def = VehicleCatalog.Get(type);
            float condition = 0.55f + world.Rng.NextFloat() * 0.42f;
            Vehicle v = new Vehicle
            {
                Id = world.NextId(), Type = type, Name = def.Name, X = tileX * ProjectZConstants.TileSize, Y = tileY * ProjectZConstants.TileSize,
                Heading = heading, MaxSpeed = def.MaxSpeed, Acceleration = def.Acceleration, Braking = def.Braking, ReverseSpeed = def.ReverseSpeed,
                SteeringRate = def.SteeringRate, LengthTiles = def.LengthTiles, WidthTiles = def.WidthTiles, MaxFuel = def.MaxFuel,
                Fuel = def.MaxFuel * (0.18f + world.Rng.NextFloat() * 0.62f), FuelBurnPerSecond = def.FuelBurnPerSecond,
                CargoCapacityKg = def.CargoCapacityKg, NoiseRadiusTiles = def.NoiseRadiusTiles,
                EngineHealth = 45f + condition * 55f, BatteryHealth = 40f + world.Rng.NextFloat() * 55f, BodyHealth = 55f + condition * 45f,
                WindowHealth = 50f + condition * 50f, DoorHealth = 60f + condition * 40f, HasKeys = hasKeys ?? world.Rng.Chance(0.58f)
            };
            float[] tires = { 45f + world.Rng.NextFloat() * 50f, 45f + world.Rng.NextFloat() * 50f, 45f + world.Rng.NextFloat() * 50f, 45f + world.Rng.NextFloat() * 50f };
            v.TireHealth = tires;
            world.Vehicles.Add(v);
            return v;
        }

        /// <summary>
        /// Ises the usable using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The bool</returns>
        public static bool IsUsable(Vehicle v)
        {
            return v != null && v.EngineHealth > 5f && v.BatteryHealth > 5f && v.Fuel > 0.05f && v.AverageTireHealth() > 8f;
        }

        /// <summary>
        /// Starts the failure reason using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        public static string StartFailureReason(Vehicle v)
        {
            if (v == null) return "No vehicle.";
            if (v.EngineHealth <= 5f) return "Engine is wrecked.";
            if (v.BatteryHealth <= 5f) return "Battery is dead.";
            if (v.Fuel <= 0.05f) return "Out of fuel.";
            if (v.AverageTireHealth() <= 8f) return "Tyres are shredded.";
            return string.Empty;
        }

        /// <summary>
        /// Finds the nearest vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="maxTiles">The max tiles</param>
        /// <returns>The found</returns>
        public static Vehicle FindNearestVehicle(WorldState world, CharacterState c, float maxTiles = 2.4f)
        {
            if (world == null || c == null) return null;
            float best = maxTiles * ProjectZConstants.TileSize, bestDist = best;
            Vehicle found = null;
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle v = world.Vehicles[i];
                // Distance to the vehicle rectangle approximated by half its width plus an interaction margin.
                float dx = v.X - c.X, dy = v.Y - c.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy) - Math.Max(v.LengthTiles, v.WidthTiles) * 0.25f * ts;
                if (d <= bestDist) { bestDist = d; found = v; }
            }
            return found;
        }

        /// <summary>
        /// Enters the vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool EnterVehicle(WorldState world, CharacterState c, Vehicle vehicle, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null || c.IsDead || c.IsInVehicle) return false;
            float ts = ProjectZConstants.TileSize;
            float dist = GridNavigation.DistanceTiles(c.X, c.Y, vehicle.X, vehicle.Y);
            if (dist > (Math.Max(vehicle.LengthTiles, vehicle.WidthTiles) * 0.55f + 1.8f) * ts) return false;
            c.IsInVehicle = true; c.VehicleId = vehicle.Id; c.X = vehicle.X; c.Y = vehicle.Y;
            c.IsRunning = false; c.IsSprinting = false; c.IsSneaking = false;
            vehicle.Occupied = true; vehicle.DriverSurvivorId = -1;
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Entered " + vehicle.Name, X = vehicle.X, Y = vehicle.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Exits the vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ExitVehicle(WorldState world, CharacterState c, List<GameEvent> events = null)
        {
            if (world == null || c == null || !c.IsInVehicle) return false;
            Vehicle v = world.GetVehicle(c.VehicleId);
            if (v == null) { c.IsInVehicle = false; c.VehicleId = -1; return false; }
            if (Math.Abs(v.Speed) > 2.0f)
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Stop the vehicle before getting out.", X = c.X, Y = c.Y });
                return false;
            }
            v.Speed = 0f; v.EngineOn = false; v.Occupied = false; v.DriverSurvivorId = -1;
            float ts = ProjectZConstants.TileSize;
            int vx = (int)Math.Floor(v.X / ts), vy = (int)Math.Floor(v.Y / ts);
            TilePoint spot = FindExitTile(world, vx, vy);
            c.X = (spot.X + 0.5f) * ts; c.Y = (spot.Y + 0.5f) * ts;
            c.IsInVehicle = false; c.VehicleId = -1; c.FacingX = 0f; c.FacingY = 1f;
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Left " + v.Name, X = c.X, Y = c.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Finds the exit tile using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <returns>The tile point</returns>
        private static TilePoint FindExitTile(WorldState world, int vx, int vy)
        {
            float ts = ProjectZConstants.TileSize;
            float cx = (vx + 0.5f) * ts, cy = (vy + 0.5f) * ts;
            if (GridNavigation.CanOccupyForCharacter(world, cx, cy, 0.3f)) return new TilePoint(vx, vy);
            for (int r = 1; r <= 4; r++)
            {
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (Math.Abs(ox) != r && Math.Abs(oy) != r) continue;
                        int x = vx + ox, y = vy + oy;
                        if (GridNavigation.CanOccupyForCharacter(world, (x + 0.5f) * ts, (y + 0.5f) * ts, 0.3f)) return new TilePoint(x, y);
                    }
            }
            return new TilePoint(vx, vy);
        }

        /// <summary>
        /// Toggles the engine using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ToggleEngine(WorldState world, CharacterState c, Vehicle vehicle, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null || !c.IsInVehicle || c.VehicleId != vehicle.Id) return false;
            if (vehicle.EngineOn)
            {
                vehicle.EngineOn = false;
                events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = vehicle.Name + " engine off", X = vehicle.X, Y = vehicle.Y, Success = true });
                return true;
            }
            string fail = StartFailureReason(vehicle);
            if (fail.Length > 0)
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = fail, X = vehicle.X, Y = vehicle.Y, Success = false });
                return false;
            }
            if (!vehicle.HasKeys)
            {
                int mechanics = c.Skills.Level(SkillType.Mechanics);
                int electrical = c.Skills.Level(SkillType.Electrical);
                if (mechanics < 1 && electrical < 1)
                {
                    events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "No keys. A mechanic or electrician could hotwire it.", X = vehicle.X, Y = vehicle.Y, Success = false });
                    return false;
                }
                float chance = 0.35f + mechanics * 0.07f + electrical * 0.04f + (InventorySystem.HasToolTag(c, "screwdriver") ? 0.1f : 0f);
                if (!world.Rng.Chance(Math.Min(0.95f, chance)))
                {
                    vehicle.BatteryHealth = Math.Max(0f, vehicle.BatteryHealth - 1.5f);
                    events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Hotwire attempt failed.", X = vehicle.X, Y = vehicle.Y, Success = false });
                    SkillSystem.GainXp(c, SkillType.Mechanics, 6f);
                    return false;
                }
                vehicle.HasKeys = true;
                vehicle.BatteryHealth = Math.Max(0f, vehicle.BatteryHealth - 2f);
                SkillSystem.GainXp(c, SkillType.Mechanics, 24f);
                events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Hotwired the " + vehicle.Name + "!", X = vehicle.X, Y = vehicle.Y, Success = true });
            }
            if (vehicle.BatteryHealth <= 5f) { events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Battery too weak to crank the engine.", X = vehicle.X, Y = vehicle.Y }); return false; }
            vehicle.EngineOn = true;
            vehicle.BatteryHealth = Math.Max(0f, vehicle.BatteryHealth - 0.8f);
            vehicle.NoiseTimer = 0f;
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = vehicle.Name + " engine started", X = vehicle.X, Y = vehicle.Y, Success = true });
            ZombieSystem.EmitNoise(world, vehicle.X, vehicle.Y, vehicle.NoiseRadiusTiles * 0.45f, 0.8f, NoiseType.Vehicle, 0.4f);
            return true;
        }

        /// <summary>Advances every engine, vehicle physics, tyre/fuel wear, collisions, zombie impacts and noise. Throttle and steer are -1..1 for the occupied player vehicle.</summary>
        public static void Update(WorldState world, float deltaSeconds, float throttle, float steer, List<GameEvent> events = null)
        {
            if (world == null || deltaSeconds <= 0f) return;
            float dt = Math.Min(deltaSeconds, 0.1f);
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle v = world.Vehicles[i];
                if (!v.Occupied || !v.EngineOn)
                {
                    if (v.EngineOn && !v.Occupied) v.EngineOn = false;
                    if (Math.Abs(v.Speed) > 0.001f)
                    {
                        v.Speed = SurvivalSystem.MoveTowards(v.Speed, 0f, 6f * dt);
                    }
                    continue;
                }
                UpdateDrivenVehicle(world, v, dt, throttle, steer, events);
            }
        }

        /// <summary>
        /// Updates the driven vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="v">The </param>
        /// <param name="dt">The dt</param>
        /// <param name="throttle">The throttle</param>
        /// <param name="steer">The steer</param>
        /// <param name="events">The events</param>
        private static void UpdateDrivenVehicle(WorldState world, Vehicle v, float dt, float throttle, float steer, List<GameEvent> events)
        {
            float ts = ProjectZConstants.TileSize;
            CharacterState driver = v.Id == world.Player.VehicleId && world.Player.IsInVehicle ? world.Player : null;
            if (v.Fuel <= 0.001f || v.BatteryHealth <= 0f || v.EngineHealth <= 2f)
            {
                v.EngineOn = false; v.Speed = SurvivalSystem.MoveTowards(v.Speed, 0f, 4f * dt);
                if (driver != null) events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = v.Fuel <= 0.001f ? "Out of fuel - engine stalled." : "Engine died.", X = v.X, Y = v.Y, Success = false });
                return;
            }
            float traction = WeatherSystem.GetVehicleTractionMultiplier(world);
            float tireFactor = Math.Max(0.25f, Math.Min(1.05f, v.AverageTireHealth() / 65f));
            float engineFactor = Math.Max(0.3f, Math.Min(1f, v.EngineHealth / 100f));
            float terrainFactor = TerrainSpeedFactor(world, v.X, v.Y);
            float maxForward = v.MaxSpeed * 0.72f * engineFactor * terrainFactor;
            float maxReverse = v.ReverseSpeed * engineFactor * terrainFactor;
            throttle = Math.Max(-1f, Math.Min(1f, throttle));
            steer = Math.Max(-1f, Math.Min(1f, steer));
            if (throttle > 0.01f)
            {
                if (v.Speed < 0f) v.Speed = Math.Min(0f, v.Speed + v.Braking * dt);
                else v.Speed = Math.Min(maxForward, v.Speed + v.Acceleration * traction * engineFactor * dt * throttle);
            }
            else if (throttle < -0.01f)
            {
                if (v.Speed > 0.15f) v.Speed = Math.Max(0f, v.Speed - v.Braking * traction * dt);
                else v.Speed = Math.Max(-maxReverse, v.Speed + v.Acceleration * 0.7f * traction * dt * throttle);
            }
            else
            {
                float drag = (1.4f + Math.Abs(v.Speed) * 0.38f) * dt;
                v.Speed = SurvivalSystem.MoveTowards(v.Speed, 0f, drag);
            }
            if (Math.Abs(v.Speed) > 0.02f)
            {
                float speedFactor = Math.Max(-1f, Math.Min(1f, v.Speed / Math.Max(1.0f, v.MaxSpeed * 0.55f)));
                float dir = v.Speed >= 0f ? 1f : -1f;
                v.Heading += steer * v.SteeringRate * traction * tireFactor * dt * Math.Abs(speedFactor) * dir;
            }
            float movePx = v.Speed * ts * dt;
            float nx = v.X + (float)Math.Cos(v.Heading) * movePx;
            float ny = v.Y + (float)Math.Sin(v.Heading) * movePx;
            Tile blockedTile = null;
            int blockedTx = 0, blockedTy = 0;
            float impactSpeed = Math.Abs(v.Speed);
            if (VehicleHitsWorld(world, v, nx, ny, out blockedTx, out blockedTy, out blockedTile))
            {
                if (impactSpeed > 1.2f)
                {
                    float impact = impactSpeed * impactSpeed * 1.45f + 2f;
                    v.BodyHealth = Math.Max(0f, v.BodyHealth - impact * 0.5f);
                    v.EngineHealth = Math.Max(0f, v.EngineHealth - impact * 0.18f);
                    if (blockedTile != null && impactSpeed > 2.0f) CombatSystem.DamageTile(world, blockedTx, blockedTy, impact * 3.2f, null, events);
                    if (driver != null && impact > 6f && !driver.IsDead)
                    {
                        float severity = Math.Min(0.7f, impact / 28f);
                        HealthSystem.AddInjury(driver, BodyPart.Torso, InjuryType.Bruise, severity, false);
                        SurvivalSystem.AddFear(driver, 8f);
                        events?.Add(new GameEvent { Type = GameEventType.Injury, Message = "Crash! You were thrown against the belt.", X = v.X, Y = v.Y, Success = true });
                    }
                    ZombieSystem.EmitNoise(world, v.X, v.Y, 16f, 0.9f, NoiseType.Explosion, 0.35f);
                    events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Crashed into an obstacle!", X = v.X, Y = v.Y, Success = false });
                }
                v.Speed = -v.Speed * 0.22f;
            }
            else
            {
                v.X = nx; v.Y = ny;
                // Running over or clipping zombies damages them and slows the vehicle.
                float halfWidthPx = v.WidthTiles * 0.5f * ts + 0.25f * ts;
                float halfLengthPx = v.LengthTiles * 0.5f * ts;
                float cos = (float)Math.Cos(v.Heading), sin = (float)Math.Sin(v.Heading);
                for (int zi = 0; zi < world.Zombies.Count; zi++)
                {
                    Zombie z = world.Zombies[zi];
                    if (z.IsDead) continue;
                    float dx = z.X - v.X, dy = z.Y - v.Y;
                    float localX = dx * cos + dy * sin;
                    float localY = -dx * sin + dy * cos;
                    if (Math.Abs(localX) > halfLengthPx + z.Radius * ts || Math.Abs(localY) > halfWidthPx + z.Radius * ts) continue;
                    if (Math.Abs(v.Speed) < 0.7f) continue;
                    float dmg = Math.Abs(v.Speed) * 8.5f + 6f;
                    HitZone zone = world.Rng.Chance(0.3f) ? HitZone.Leg : HitZone.Torso;
                    CombatSystem.ApplyZombieDamage(world, z, dmg, zone, null, null, false, 0.85f, events);
                    if (!z.IsDead) ZombieSystem.KnockDown(z, 1.2f);
                    v.Speed *= 0.93f;
                    v.BodyHealth = Math.Max(0f, v.BodyHealth - 0.35f);
                    Tile ground = world.TileAtPixel(z.X, z.Y);
                    if (ground != null) ground.Blood = 1f;
                    TileImpactWear(v, 0.12f);
                    if (events != null) events.Add(new GameEvent { Type = GameEventType.Combat, Message = "Vehicle struck a zombie!", X = z.X, Y = z.Y, Success = true });
                }
            }
            float burn = v.FuelBurnPerSecond * (0.35f + Math.Abs(throttle) * 0.85f) * (0.6f + Math.Abs(v.Speed) / Math.Max(1f, v.MaxSpeed) * 0.7f);
            v.Fuel = Math.Max(0f, v.Fuel - burn * dt);
            v.BatteryHealth = Math.Max(0f, v.BatteryHealth - (0.01f + (driver != null && driver.FlashlightOn ? 0.01f : 0f)) * dt);
            for (int t = 0; t < v.TireHealth.Length; t++) v.TireHealth[t] = Math.Max(0f, v.TireHealth[t] - Math.Abs(v.Speed) * 0.025f * dt);
            v.NoiseTimer -= dt;
            if (v.NoiseTimer <= 0f)
            {
                v.NoiseTimer = 0.85f;
                float intensity = 0.35f + 0.65f * Math.Min(1f, Math.Abs(v.Speed) / Math.Max(1f, v.MaxSpeed));
                ZombieSystem.EmitNoise(world, v.X, v.Y, v.NoiseRadiusTiles * intensity, intensity, NoiseType.Vehicle, 0.35f);
            }
        }

        /// <summary>
        /// Terrains the speed factor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <returns>The float</returns>
        private static float TerrainSpeedFactor(WorldState world, float px, float py)
        {
            Tile tile = world.TileAtPixel(px, py);
            if (tile == null) return 0.7f;
            switch (tile.Kind)
            {
                case TileKind.Road: return 1f;
                case TileKind.Sidewalk: return 0.92f;
                case TileKind.Floor: return 0.58f;
                case TileKind.Concrete: return 0.94f;
                case TileKind.Grass: return 0.78f;
                case TileKind.Dirt: return 0.76f;
                case TileKind.Farmland: return 0.62f;
                case TileKind.Rubble: return 0.68f;
                default: return 0.6f;
            }
        }

        /// <summary>
        /// Tiles the impact wear using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="amount">The amount</param>
        /// <returns>The sum</returns>
        private static float TileImpactWear(Vehicle v, float amount)
        {
            if (v.TireHealth == null) return 0f;
            float sum = 0f;
            for (int i = 0; i < v.TireHealth.Length; i++) { v.TireHealth[i] = Math.Max(0f, v.TireHealth[i] - amount); sum += v.TireHealth[i]; }
            return sum;
        }

        /// <summary>
        /// Vehicles the hits world using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="v">The </param>
        /// <param name="nx">The nx</param>
        /// <param name="ny">The ny</param>
        /// <param name="hitTx">The hit tx</param>
        /// <param name="hitTy">The hit ty</param>
        /// <param name="hitTile">The hit tile</param>
        /// <returns>The bool</returns>
        private static bool VehicleHitsWorld(WorldState world, Vehicle v, float nx, float ny, out int hitTx, out int hitTy, out Tile hitTile)
        {
            hitTx = 0; hitTy = 0; hitTile = null;
            float ts = ProjectZConstants.TileSize;
            float halfL = v.LengthTiles * 0.5f * ts, halfW = v.WidthTiles * 0.5f * ts;
            float cos = (float)Math.Cos(v.Heading), sin = (float)Math.Sin(v.Heading);
            float[] localX = { halfL * 0.92f, -halfL * 0.92f, 0f, 0f, halfL * 0.6f, -halfL * 0.6f };
            float[] localY = { 0f, 0f, halfW * 0.9f, -halfW * 0.9f, halfW * 0.75f, -halfW * 0.75f };
            for (int i = 0; i < localX.Length; i++)
            {
                float px = nx + localX[i] * cos - localY[i] * sin;
                float py = ny + localX[i] * sin + localY[i] * cos;
                int tx = (int)Math.Floor(px / ts), ty = (int)Math.Floor(py / ts);
                Tile tile = world.TileAt(tx, ty);
                if (tile == null) { hitTx = tx; hitTy = ty; hitTile = null; return true; }
                if (tile.IsSolidForPlayer() || tile.Kind == TileKind.Window)
                {
                    // Player-built breakables and barricades can be rammed, but the vehicle still stops against them this frame.
                    hitTx = tx; hitTy = ty; hitTile = tile;
                    return true;
                }
            }
            // Other parked vehicles block movement.
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle other = world.Vehicles[i];
                if (other == v) continue;
                float dx = nx - other.X, dy = ny - other.Y;
                float minDist = (Math.Max(v.WidthTiles, v.LengthTiles) + Math.Max(other.WidthTiles, other.LengthTiles)) * 0.31f * ts;
                if (dx * dx + dy * dy < minDist * minDist) { hitTx = (int)(other.X / ts); hitTy = (int)(other.Y / ts); hitTile = null; return true; }
            }
            return false;
        }

        /// <summary>
        /// Refuels the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool Refuel(WorldState world, CharacterState c, Vehicle vehicle, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null || c.IsDead) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, vehicle.X, vehicle.Y) > ts * 3.2f) return false;
            if (!InventorySystem.HasItem(c, "fuel_can", 1)) { events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Need a fuel can.", X = c.X, Y = c.Y }); return false; }
            if (vehicle.Fuel >= vehicle.MaxFuel - 0.25f) { events?.Add(new GameEvent { Type = GameEventType.Info, Message = "Tank is already full.", X = vehicle.X, Y = vehicle.Y }); return false; }
            InventorySystem.ConsumeItem(c, "fuel_can", 1);
            float amount = Math.Min(8f, vehicle.MaxFuel - vehicle.Fuel);
            vehicle.Fuel += amount;
            SkillSystem.GainXp(c, SkillType.Mechanics, 6f);
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Refuelled " + vehicle.Name + " (+" + amount.ToString("0.0") + " L)", X = vehicle.X, Y = vehicle.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Refuels the generator using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="generator">The generator</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool RefuelGenerator(WorldState world, CharacterState c, GeneratorState generator, List<GameEvent> events = null)
        {
            if (world == null || c == null || generator == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, (generator.TileX + 0.5f) * ts, (generator.TileY + 0.5f) * ts) > ts * 2.4f) return false;
            if (!InventorySystem.HasItem(c, "fuel_can", 1)) return false;
            if (generator.FuelLiters >= generator.MaxFuelLiters - 0.2f) return false;
            InventorySystem.ConsumeItem(c, "fuel_can", 1);
            generator.FuelLiters = Math.Min(generator.MaxFuelLiters, generator.FuelLiters + 8f);
            SkillSystem.GainXp(c, SkillType.Electrical, 6f);
            events?.Add(new GameEvent { Type = GameEventType.Info, Message = "Generator refuelled (" + generator.FuelLiters.ToString("0.0") + " L)", X = (generator.TileX + 0.5f) * ts, Y = (generator.TileY + 0.5f) * ts, Success = true });
            return true;
        }

        /// <summary>
        /// Repairs the part using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="part">The part</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool RepairPart(WorldState world, CharacterState c, Vehicle vehicle, string part, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, vehicle.X, vehicle.Y) > ts * 3.4f) return false;
            part = (part ?? string.Empty).ToLowerInvariant();
            int mechanics = c.Skills.Level(SkillType.Mechanics);
            string itemA, itemB = string.Empty, tool = string.Empty;
            float restore;
            switch (part)
            {
                case "engine": itemA = "engine_part"; itemB = "duct_tape"; tool = "wrench"; restore = 26f + mechanics * 6f; break;
                case "body": itemA = "metal_parts"; itemB = "duct_tape"; tool = "hammer"; restore = 22f + mechanics * 5f; break;
                case "window": itemA = "metal_parts"; itemB = "duct_tape"; tool = "screwdriver"; restore = 22f + mechanics * 4f; break;
                case "door": itemA = "metal_parts"; itemB = "duct_tape"; tool = "screwdriver"; restore = 22f + mechanics * 4f; break;
                default: return false;
            }
            if (part == "window" && vehicle.WindowHealth >= 99.5f) return false;
            if (part == "door" && vehicle.DoorHealth >= 99.5f) return false;
            if (part == "engine" && vehicle.EngineHealth >= 99.5f) return false;
            if (part == "body" && vehicle.BodyHealth >= 99.5f) return false;
            if (InventorySystem.CountItem(c.Inventory, itemA) < 1 || InventorySystem.CountItem(c.Inventory, itemB) < 1 || !InventorySystem.HasToolTag(c, tool)) return false;
            InventorySystem.RemoveItem(c.Inventory, itemA, 1);
            InventorySystem.RemoveItem(c.Inventory, itemB, 1);
            float failChance = Math.Max(0.02f, 0.12f - mechanics * 0.015f);
            if (c.HasTrait(TraitType.Clumsy)) failChance += 0.04f;
            SurvivalSystem.RecordExertion(c, 8f, 4f);
            if (world.Rng.Chance(failChance))
            {
                SkillSystem.GainXp(c, SkillType.Mechanics, 8f);
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Repair failed - parts wasted.", X = vehicle.X, Y = vehicle.Y, Success = false });
                return false;
            }
            float restoreAmount = part == "engine" ? restore * 0.7f : restore;
            if (part == "engine") vehicle.EngineHealth = Math.Min(100f, vehicle.EngineHealth + restoreAmount);
            else if (part == "body") vehicle.BodyHealth = Math.Min(100f, vehicle.BodyHealth + restoreAmount);
            else if (part == "window") vehicle.WindowHealth = Math.Min(100f, vehicle.WindowHealth + restoreAmount);
            else vehicle.DoorHealth = Math.Min(100f, vehicle.DoorHealth + restoreAmount);
            SkillSystem.GainXp(c, SkillType.Mechanics, 30f);
            world.TotalCrafted++;
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Repaired vehicle " + part, X = vehicle.X, Y = vehicle.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Replaces the tire using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="tireIndex">The tire index</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ReplaceTire(WorldState world, CharacterState c, Vehicle vehicle, int tireIndex, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null || vehicle.TireHealth == null || tireIndex < 0 || tireIndex >= vehicle.TireHealth.Length) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, vehicle.X, vehicle.Y) > ts * 3.4f) return false;
            if (!InventorySystem.HasItem(c, "tire", 1) || !InventorySystem.HasToolTag(c, "wrench")) return false;
            if (vehicle.TireHealth[tireIndex] >= 94f) return false;
            InventorySystem.ConsumeItem(c, "tire", 1);
            vehicle.TireHealth[tireIndex] = 88f + Math.Min(10f, c.Skills.Level(SkillType.Mechanics) * 1.2f);
            SurvivalSystem.RecordExertion(c, 9f, 4f);
            SkillSystem.GainXp(c, SkillType.Mechanics, 24f);
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Changed tyre " + (tireIndex + 1), X = vehicle.X, Y = vehicle.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Replaces the battery using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ReplaceBattery(WorldState world, CharacterState c, Vehicle vehicle, List<GameEvent> events = null)
        {
            if (world == null || c == null || vehicle == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, vehicle.X, vehicle.Y) > ts * 3.4f) return false;
            if (!InventorySystem.HasItem(c, "car_battery", 1) || !InventorySystem.HasToolTag(c, "screwdriver")) return false;
            if (vehicle.BatteryHealth >= 94f) return false;
            InventorySystem.ConsumeItem(c, "car_battery", 1);
            vehicle.BatteryHealth = 92f + Math.Min(8f, c.Skills.Level(SkillType.Mechanics) * 1.5f);
            SurvivalSystem.RecordExertion(c, 8f, 4f);
            SkillSystem.GainXp(c, SkillType.Mechanics, 24f);
            events?.Add(new GameEvent { Type = GameEventType.Vehicle, Message = "Replaced car battery", X = vehicle.X, Y = vehicle.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Statuses the line using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        public static string StatusLine(Vehicle v)
        {
            if (v == null) return string.Empty;
            return v.Name + "  |  Fuel " + v.Fuel.ToString("0.0") + "/" + v.MaxFuel.ToString("0") + " L  |  Engine " + v.EngineHealth.ToString("0") + "%  |  Battery " + v.BatteryHealth.ToString("0") + "%  |  Body " + v.BodyHealth.ToString("0") + "%  |  Tyres " + v.AverageTireHealth().ToString("0") + "%";
        }
    }
}
