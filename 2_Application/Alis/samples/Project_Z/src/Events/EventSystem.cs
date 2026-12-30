// --------------------------------------------------------------------------
//  File:EventSystem.cs
//  Alis: PROJECT Z - dynamic world events: alarms, fires, hordes, survivor groups, vehicles, power cuts, storms, radio signals, planes, contamination and hostile camps
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The event system class
    /// </summary>
    public static class EventSystem
    {
        /// <summary>
        /// The hostile camp
        /// </summary>
        public static readonly EventKind[] AllKinds =
        {
            EventKind.BuildingAlarm, EventKind.Fire, EventKind.WanderingHorde, EventKind.SurvivorGroup, EventKind.AbandonedVehicle,
            EventKind.PowerCut, EventKind.HeavyRain, EventKind.RadioSignal, EventKind.PlaneFlyover, EventKind.ContaminatedZone, EventKind.HostileCamp
        };

        /// <summary>
        /// Initializes the world
        /// </summary>
        /// <param name="world">The world</param>
        public static void Initialize(WorldState world)
        {
            if (world == null) return;
            world.Events.Clear();
            world.EventSerial = 1;
            world.NextRandomEventHours = (float)world.Time.TotalHours + 3.5f + world.Rng.NextFloat() * 3.5f;
        }

        /// <summary>
        /// Adds the event using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="kind">The kind</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radiusTiles">The radius tiles</param>
        /// <param name="durationHours">The duration hours</param>
        /// <returns>The ev</returns>
        public static WorldEvent AddEvent(WorldState world, EventKind kind, string name, string description, float x, float y, float radiusTiles, float durationHours)
        {
            float now = (float)world.Time.TotalHours;
            WorldEvent ev = new WorldEvent
            {
                Id = world.EventSerial++, Kind = kind, Name = name, Description = description, X = x, Y = y,
                RadiusTiles = radiusTiles, StartHours = now, EndHours = now + Math.Max(0.05f, durationHours), Active = true, PulseTimer = 0.2f
            };
            world.Events.Add(ev);
            return ev;
        }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="gameHours">The game hours</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        /// <param name="events">The events</param>
        public static void Update(WorldState world, float gameHours, float deltaSeconds, List<GameEvent> events = null)
        {
            if (world == null || deltaSeconds <= 0f) return;
            float dt = Math.Min(deltaSeconds, 0.2f);
            double now = world.Time.TotalHours;
            if (world.Rules.EventsEnabled)
            {
                if (world.NextRandomEventHours <= 0f) world.NextRandomEventHours = (float)now + 3.5f + world.Rng.NextFloat() * 3.5f;
                if (now >= world.NextRandomEventHours)
                {
                    TriggerRandom(world, events);
                    world.NextRandomEventHours = (float)now + 7f + world.Rng.NextFloat() * 7f;
                }
            }
            for (int i = 0; i < world.Events.Count; i++)
            {
                WorldEvent ev = world.Events[i];
                if (!ev.Active) continue;
                bool expired = now >= ev.EndHours;
                switch (ev.Kind)
                {
                    case EventKind.BuildingAlarm:
                        ev.PulseTimer -= dt;
                        if (!expired && ev.PulseTimer <= 0f)
                        {
                            ev.PulseTimer = 2.4f;
                            ZombieSystem.EmitNoise(world, ev.X, ev.Y, 28f, 0.95f, NoiseType.Alarm, 0.55f);
                        }
                        if (expired) StopAlarm(world, ev);
                        break;
                    case EventKind.Fire:
                        ev.PulseTimer -= dt;
                        if (!expired && ev.PulseTimer <= 0f)
                        {
                            ev.PulseTimer = 2.8f;
                            ZombieSystem.EmitNoise(world, ev.X, ev.Y, 7f, 0.55f, NoiseType.Fire, 0.35f);
                        }
                        if (!expired) DamageActorsInZone(world, ev, dt, true);
                        if (expired) { ev.Active = false; ev.Resolved = true; }
                        break;
                    case EventKind.ContaminatedZone:
                        if (!expired) DamageActorsInZone(world, ev, dt, false);
                        if (expired) { ev.Active = false; ev.Resolved = true; }
                        break;
                    case EventKind.PowerCut:
                    case EventKind.HeavyRain:
                    case EventKind.RadioSignal:
                    case EventKind.PlaneFlyover:
                    case EventKind.SurvivorGroup:
                    case EventKind.HostileCamp:
                    case EventKind.WanderingHorde:
                    case EventKind.AbandonedVehicle:
                        if (expired) { ev.Active = false; ev.Resolved = true; }
                        break;
                }
            }
        }

        /// <summary>
        /// Stops the alarm using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="ev">The ev</param>
        private static void StopAlarm(WorldState world, WorldEvent ev)
        {
            ev.Active = false; ev.Resolved = true;
            Building building = world.GetBuilding(ev.BuildingId);
            if (building != null)
            {
                building.AlarmActive = false;
                if (building.AlarmEventId == ev.Id) building.AlarmEventId = -1;
            }
        }

        /// <summary>
        /// Disarms the alarm at using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="building">The building</param>
        /// <param name="c">The </param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool DisarmAlarmAt(WorldState world, Building building, CharacterState c, List<GameEvent> events = null)
        {
            if (world == null || building == null || c == null || !building.AlarmActive) return false;
            WorldEvent ev = world.GetEvent(building.AlarmEventId);
            if (ev != null) StopAlarm(world, ev);
            else building.AlarmActive = false;
            SkillSystem.GainXp(c, SkillType.Electrical, 18f);
            events?.Add(new GameEvent { Type = GameEventType.Info, Message = "Alarm silenced in " + building.Name, X = c.X, Y = c.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Damages the actors in zone using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="ev">The ev</param>
        /// <param name="dt">The dt</param>
        /// <param name="fire">The fire</param>
        private static void DamageActorsInZone(WorldState world, WorldEvent ev, float dt, bool fire)
        {
            float ts = ProjectZConstants.TileSize;
            float radiusPx = ev.RadiusTiles * ts;
            ev.Value -= dt;
            bool applyWound = ev.Value <= 0f;
            if (applyWound) ev.Value = fire ? 1.3f : 2.5f;
            CharacterState p = world.Player;
            if (p != null && !p.IsDead)
            {
                float dx = p.X - ev.X, dy = p.Y - ev.Y;
                if (dx * dx + dy * dy <= radiusPx * radiusPx)
                {
                    if (fire)
                    {
                        SurvivalSystem.AddFear(p, 14f * dt);
                        SurvivalSystem.AddStress(p, 8f * dt);
                        HealthSystem.DamageSystemic(p, 1.8f * dt, DeathCause.Fire);
                        if (applyWound)
                        {
                            HealthSystem.AddInjury(p, world.Rng.Chance(0.5f) ? BodyPart.Torso : BodyPart.LeftArm, InjuryType.Burn, 0.35f + world.Rng.NextFloat() * 0.3f, false);
                            HealthSystem.CheckDeath(p, world);
                        }
                    }
                    else
                    {
                        SurvivalSystem.AddStress(p, 5f * dt);
                        HealthSystem.DamageSystemic(p, 0.55f * dt, DeathCause.Other);
                        if (applyWound) { FoodSystem.ApplyFoodPoisoning(p, 3f); HealthSystem.CheckDeath(p, world); }
                    }
                }
            }
            for (int i = 0; i < world.Survivors.Count; i++)
            {
                CharacterState c = world.Survivors[i].Character;
                if (c == null || c.IsDead) continue;
                float dx = c.X - ev.X, dy = c.Y - ev.Y;
                if (dx * dx + dy * dy > radiusPx * radiusPx) continue;
                if (fire)
                {
                    HealthSystem.DamageSystemic(c, 1.4f * dt, DeathCause.Fire);
                    if (applyWound) HealthSystem.AddInjury(c, BodyPart.Torso, InjuryType.Burn, 0.3f, false);
                }
                else if (applyWound) FoodSystem.ApplyFoodPoisoning(c, 3f);
            }
        }

        /// <summary>
        /// Triggers the building alarm using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="building">The building</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerBuildingAlarm(WorldState world, Building building, List<GameEvent> events = null)
        {
            if (world == null || building == null) return null;
            if (building.AlarmActive)
            {
                WorldEvent existing = world.GetEvent(building.AlarmEventId);
                if (existing != null) return existing;
            }
            float ts = ProjectZConstants.TileSize;
            float cx = (building.X + building.W * 0.5f) * ts, cy = (building.Y + building.H * 0.5f) * ts;
            WorldEvent ev = AddEvent(world, EventKind.BuildingAlarm, "Building Alarm", "A security alarm is wailing inside " + building.Name + ". The noise carries for blocks.", cx, cy, 28f, 2.5f);
            ev.BuildingId = building.Id;
            building.AlarmActive = true; building.AlarmEventId = ev.Id;
            ZombieSystem.EmitNoise(world, cx, cy, 28f, 0.95f, NoiseType.Alarm, 0.55f);
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A building alarm begins screaming nearby!", X = cx, Y = cy, Radius = 28f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the fire using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radiusTiles">The radius tiles</param>
        /// <param name="durationHours">The duration hours</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerFire(WorldState world, float x, float y, float radiusTiles, float durationHours, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            float cx = x > world.Width ? x : (x + 0.5f) * ts, cy = y > world.Height ? y : (y + 0.5f) * ts;
            WorldEvent ev = AddEvent(world, EventKind.Fire, "Building Fire", "Flames are spreading. Heat and smoke make the area lethal.", cx, cy, Math.Max(1.5f, radiusTiles), durationHours);
            ev.Value = 0.7f;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Fire has broken out!", X = cx, Y = cy, Radius = ev.RadiusTiles, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the contaminated zone using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radiusTiles">The radius tiles</param>
        /// <param name="durationHours">The duration hours</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerContaminatedZone(WorldState world, float x, float y, float radiusTiles, float durationHours, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            float cx = x > world.Width ? x : (x + 0.5f) * ts, cy = y > world.Height ? y : (y + 0.5f) * ts;
            WorldEvent ev = AddEvent(world, EventKind.ContaminatedZone, "Chemical Haze", "A toxic haze hangs in the air. Breathing it causes sickness and burns the lungs.", cx, cy, Math.Max(2f, radiusTiles), durationHours);
            ev.Value = 2f;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A toxic haze is spreading!", X = cx, Y = cy, Radius = ev.RadiusTiles, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the wandering horde using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerWanderingHorde(WorldState world, float x, float y, int count, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            int centerTx = (int)Math.Floor(x / ts), centerTy = (int)Math.Floor(y / ts);
            WorldEvent ev = AddEvent(world, EventKind.WanderingHorde, "Wandering Horde", "A migrating pack of infected is moving through the area, drawn by noise and movement.", x, y, 6f, 4f);
            float targetX = world.Player != null && !world.Player.IsDead ? world.Player.X : x + ts * 6f;
            float targetY = world.Player != null && !world.Player.IsDead ? world.Player.Y : y;
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                int ox = world.Rng.NextInt(-4, 5), oy = world.Rng.NextInt(-4, 5);
                TilePoint spot = GridNavigation.FindNearestWalkable(world, centerTx + ox, centerTy + oy, 5);
                float sx = (spot.X + 0.5f) * ts + world.Rng.Range(-6f, 6f), sy = (spot.Y + 0.5f) * ts + world.Rng.Range(-6f, 6f);
                ZombieType type = PickHordeType(world);
                Zombie z = ZombieSystem.CreateZombie(world, type, sx, sy);
                z.State = ZombieState.Investigate; z.LastKnownX = targetX; z.LastKnownY = targetY; z.HasTarget = false; z.PathRefreshTimer = 0f;
                world.Zombies.Add(z);
                spawned++;
            }
            ev.HordeRemaining = spawned; ev.SpawnedEntities = spawned;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A horde of " + spawned + " infected is moving through the streets!", X = x, Y = y, Radius = 8f, Success = true });
            return ev;
        }

        /// <summary>
        /// Picks the horde type using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The zombie type</returns>
        private static ZombieType PickHordeType(WorldState world)
        {
            double r = world.Rng.NextDouble();
            if (r < 0.56) return ZombieType.Standard;
            if (r < 0.74) return ZombieType.Runner;
            if (r < 0.83) return ZombieType.Deteriorated;
            if (r < 0.90) return ZombieType.RecentlyInfected;
            if (r < 0.96) return ZombieType.Crawler;
            return ZombieType.Brute;
        }

        /// <summary>
        /// Triggers the survivor group using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerSurvivorGroup(WorldState world, float x, float y, int count, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            WorldEvent ev = AddEvent(world, EventKind.SurvivorGroup, "Survivor Group", "A small group of survivors has taken shelter in the area.", x, y, 5f, 6f);
            int spawned = 0;
            for (int i = 0; i < count && world.Survivors.Count < 28; i++)
            {
                int tx = (int)Math.Floor(x / ts) + world.Rng.NextInt(-2, 3), ty = (int)Math.Floor(y / ts) + world.Rng.NextInt(-2, 3);
                TilePoint spot = GridNavigation.FindNearestWalkable(world, tx, ty, 5);
                ProfessionType prof = ProfessionDatabase.SelectableProfessions[world.Rng.NextInt(1, ProfessionDatabase.SelectableProfessions.Length)];
                SurvivorPersonality personality = (SurvivorPersonality)world.Rng.NextInt(0, 8);
                SurvivorSystem.CreateSurvivor(world, SurvivorSystem.RandomName(world), 19 + world.Rng.NextInt(0, 38), prof, personality, spot.X, spot.Y, 0, false);
                spawned++;
            }
            ev.SpawnedEntities = spawned;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = spawned > 0 ? "Survivors have been sighted nearby (" + spawned + ")." : "Signs of survivors, but nobody is left.", X = x, Y = y, Radius = 5f, Success = spawned > 0 });
            return ev;
        }

        /// <summary>
        /// Triggers the hostile camp using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerHostileCamp(WorldState world, float x, float y, int count, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            WorldEvent ev = AddEvent(world, EventKind.HostileCamp, "Hostile Camp", "Armed survivors have claimed this spot and will drive strangers away.", x, y, 7f, 16f);
            int spawned = 0;
            for (int i = 0; i < count && world.Survivors.Count < 32; i++)
            {
                int tx = (int)Math.Floor(x / ts) + world.Rng.NextInt(-2, 3), ty = (int)Math.Floor(y / ts) + world.Rng.NextInt(-2, 3);
                TilePoint spot = GridNavigation.FindNearestWalkable(world, tx, ty, 5);
                ProfessionType prof = world.Rng.Chance(0.5f) ? ProfessionType.SecurityGuard : ProfessionType.Unemployed;
                Survivor sv = SurvivorSystem.CreateSurvivor(world, SurvivorSystem.RandomName(world), 20 + world.Rng.NextInt(0, 35), prof, SurvivorPersonality.Greedy, spot.X, spot.Y, -ev.Id, true);
                sv.Character.Equipment.Weapon = InventorySystem.MakeStack(world.Rng.Chance(0.5f) ? "crowbar" : "baseball_bat", 1, 0.8f);
                sv.Character.Survival.Fear = 0f;
                spawned++;
            }
            ev.SpawnedEntities = spawned;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A hostile camp blocks the area.", X = x, Y = y, Radius = 7f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the abandoned vehicle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerAbandonedVehicle(WorldState world, float x, float y, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            int tx = (int)Math.Floor(x / ts), ty = (int)Math.Floor(y / ts);
            VehicleType[] types = { VehicleType.Car, VehicleType.Van, VehicleType.Pickup, VehicleType.Ambulance, VehicleType.PoliceCar, VehicleType.Truck };
            VehicleType type = types[world.Rng.NextInt(0, types.Length)];
            Vehicle v = VehicleSystem.SpawnVehicle(world, type, tx + 0.5f, ty + 0.5f, world.Rng.NextFloat() * 6.28f, false);
            v.Fuel *= 0.45f; v.EngineHealth = Math.Max(20f, v.EngineHealth * 0.75f);
            if (world.Rng.Chance(0.45f)) v.Cargo.Add(InventorySystem.MakeStack("duct_tape", 1));
            if (world.Rng.Chance(0.3f)) v.Cargo.Add(InventorySystem.MakeStack("bandage", 1));
            WorldEvent ev = AddEvent(world, EventKind.AbandonedVehicle, "Abandoned Vehicle", "An abandoned " + v.Name + " sits in the street with fuel and perhaps supplies.", v.X, v.Y, 3f, 0.5f);
            ev.VehicleId = v.Id;
            ev.Active = false; ev.Resolved = true;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "An abandoned " + v.Name + " was found nearby.", X = v.X, Y = v.Y, Radius = 3f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the power cut using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="hours">The hours</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerPowerCut(WorldState world, float hours, List<GameEvent> events = null)
        {
            if (world == null) return null;
            UtilitiesSystem.TriggerBlackout(world, hours);
            WorldEvent ev = AddEvent(world, EventKind.PowerCut, "Power Cut", "The neighbourhood grid has failed. Fridges will warm and lights will die.", world.Player.X, world.Player.Y, 40f, hours);
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "The power just went out.", X = world.Player.X, Y = world.Player.Y, Radius = 40f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the heavy rain using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="hours">The hours</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerHeavyRain(WorldState world, float hours, List<GameEvent> events = null)
        {
            if (world == null) return null;
            if (world.Rules.WeatherEnabled)
            {
                world.Weather.Current = WeatherKind.Storm; world.Weather.Intensity = 0.9f; world.Weather.HoursUntilChange = hours;
                world.Weather.Precipitation = WeatherSystem.ComputePrecipitation(world.Weather);
                world.Weather.Cloudiness = 1f;
                world.Weather.FogDensity = WeatherSystem.ComputeFog(world.Weather);
                world.Weather.Wetness = world.Weather.Precipitation;
                world.Weather.WindKph = WeatherSystem.ComputeWind(world, world.Weather.Current, world.Weather.Intensity);
                world.Weather.TemperatureC = WeatherSystem.ComputeTemperature(world);
            }
            WorldEvent ev = AddEvent(world, EventKind.HeavyRain, "Heavy Storm", "A violent storm lashes the city. Visibility and hearing drop; rain collectors fill quickly.", world.Player.X, world.Player.Y, 80f, hours);
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A heavy storm is rolling in.", X = world.Player.X, Y = world.Player.Y, Radius = 80f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the radio signal using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="revealBuilding">The reveal building</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerRadioSignal(WorldState world, Building revealBuilding, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float now = (float)world.Time.TotalHours;
            string title = "Numbers Station";
            string text = "A looping voice reads coordinates through heavy static. It repeats one location before dissolving into noise.";
            int revealId = -1;
            if (revealBuilding != null)
            {
                revealBuilding.Discovered = true; revealId = revealBuilding.Id;
                text += "  [Signal marks: " + revealBuilding.Name + " at grid " + (revealBuilding.X + revealBuilding.W / 2) + "," + (revealBuilding.Y + revealBuilding.H / 2) + "]";
            }
            world.Radio.Messages.Add(new RadioMessage
            {
                Id = "signal_" + world.EventSerial + "_" + (int)now, Frequency = "87.9", Title = title, Text = text, Kind = RadioMessageKind.Emergency,
                ReceivedAtHours = now, ExpiresAtHours = now + 6f, Temporary = true, RevealsBuildingId = revealId, Read = false
            });
            WorldEvent ev = AddEvent(world, EventKind.RadioSignal, "Numbers Station", "A temporary shortwave signal is broadcasting coordinates.", world.Player.X, world.Player.Y, 20f, 2f);
            events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "A strange numbers station breaks through the static.", X = world.Player.X, Y = world.Player.Y, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the plane flyover using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="dropX">The drop</param>
        /// <param name="dropY">The drop</param>
        /// <param name="events">The events</param>
        /// <returns>The ev</returns>
        public static WorldEvent TriggerPlaneFlyover(WorldState world, float dropX, float dropY, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            float cx = world.Width * ts * 0.5f, cy = world.Height * ts * 0.5f;
            ZombieSystem.EmitNoise(world, cx, cy, 95f, 1f, NoiseType.Plane, 0.9f);
            ZombieSystem.EmitNoise(world, world.Player.X, world.Player.Y, 90f, 0.9f, NoiseType.Plane, 0.8f);
            int tx = (int)Math.Floor(dropX / ts), ty = (int)Math.Floor(dropY / ts);
            TilePoint spot = GridNavigation.FindNearestWalkable(world, tx, ty, 6);
            float px = (spot.X + 0.5f) * ts, py = (spot.Y + 0.5f) * ts;
            string[] supplies = { "mre", "water_bottle", "water_bottle", "bandage", "bandage", "antibiotics", "first_aid_kit", "ammo_9mm", "canned_beans", "tarp" };
            int count = 0;
            for (int i = 0; i < supplies.Length; i++)
            {
                string id = supplies[i];
                int qty = id == "ammo_9mm" ? 18 + world.Rng.NextInt(0, 13) : 1;
                ItemStack stack = InventorySystem.MakeStack(id, qty);
                if (stack != null) { world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = px + world.Rng.Range(-22f, 22f), Y = py + world.Rng.Range(-22f, 22f), Stack = stack }); count++; }
            }
            WorldEvent ev = AddEvent(world, EventKind.PlaneFlyover, "Plane Flyover", "A cargo plane roars overhead. Something was pushed out over the area; the noise will draw the dead for blocks.", px, py, 4f, 0.6f);
            ev.SpawnedEntities = count;
            events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "A plane roars overhead - a supply drop landed nearby!", X = px, Y = py, Radius = 12f, Success = true });
            return ev;
        }

        /// <summary>
        /// Triggers the random using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="events">The events</param>
        /// <returns>The world event</returns>
        public static WorldEvent TriggerRandom(WorldState world, List<GameEvent> events = null)
        {
            if (world == null) return null;
            float ts = ProjectZConstants.TileSize;
            float px = world.Player.X, py = world.Player.Y;
            List<EventKind> pool = new List<EventKind>
            {
                EventKind.BuildingAlarm, EventKind.Fire, EventKind.AbandonedVehicle, EventKind.PowerCut, EventKind.RadioSignal,
                EventKind.PlaneFlyover, EventKind.ContaminatedZone, EventKind.HeavyRain, EventKind.SurvivorGroup
            };
            if (world.Rules.HordesEnabled) pool.Add(EventKind.WanderingHorde);
            if (world.Time.TotalHours > 24 && world.Survivors.Count < 24) pool.Add(EventKind.HostileCamp);
            EventKind kind = pool[world.Rng.NextInt(0, pool.Count)];
            switch (kind)
            {
                case EventKind.BuildingAlarm:
                {
                    Building b = FindNearbyBuilding(world, 8f, 36f, true);
                    if (b != null && b.HasAlarm) return TriggerBuildingAlarm(world, b, events);
                    return TriggerPowerCut(world, 2.5f + world.Rng.NextFloat() * 2f, events);
                }
                case EventKind.Fire:
                {
                    TilePoint spot = FindSpotNear(world, px, py, 7f, 18f);
                    return TriggerFire(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, 2.2f, 1.4f, events);
                }
                case EventKind.WanderingHorde:
                {
                    TilePoint spot = FindSpotNear(world, px, py, 16f, 28f);
                    return TriggerWanderingHorde(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, 5 + world.Rng.NextInt(0, 5), events);
                }
                case EventKind.SurvivorGroup:
                {
                    TilePoint spot = FindSpotNear(world, px, py, 9f, 18f);
                    return TriggerSurvivorGroup(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, 1 + world.Rng.NextInt(0, 2), events);
                }
                case EventKind.AbandonedVehicle:
                {
                    TilePoint spot = FindNearbyRoad(world, px, py, 6, 18);
                    return TriggerAbandonedVehicle(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, events);
                }
                case EventKind.PowerCut:
                    return TriggerPowerCut(world, 2f + world.Rng.NextFloat() * 3f, events);
                case EventKind.HeavyRain:
                    return TriggerHeavyRain(world, 2.5f + world.Rng.NextFloat() * 2.5f, events);
                case EventKind.RadioSignal:
                {
                    Building target = FindUndiscoveredRevealTarget(world);
                    return TriggerRadioSignal(world, target, events);
                }
                case EventKind.PlaneFlyover:
                {
                    TilePoint spot = FindNearbyRoad(world, px, py, 7, 17);
                    return TriggerPlaneFlyover(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, events);
                }
                case EventKind.ContaminatedZone:
                {
                    TilePoint spot = FindSpotNear(world, px, py, 8f, 20f);
                    return TriggerContaminatedZone(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, 2.6f, 2.2f, events);
                }
                case EventKind.HostileCamp:
                {
                    TilePoint spot = FindSpotNear(world, px, py, 17f, 28f);
                    return TriggerHostileCamp(world, (spot.X + 0.5f) * ts, (spot.Y + 0.5f) * ts, 2, events);
                }
            }
            return null;
        }

        /// <summary>
        /// Finds the nearby building using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="minTiles">The min tiles</param>
        /// <param name="maxTiles">The max tiles</param>
        /// <param name="requireAlarm">The require alarm</param>
        /// <returns>The best</returns>
        private static Building FindNearbyBuilding(WorldState world, float minTiles, float maxTiles, bool requireAlarm)
        {
            float ts = ProjectZConstants.TileSize;
            Building best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                Building b = world.Buildings[i];
                if (requireAlarm && !b.HasAlarm) continue;
                if (b.AlarmActive) continue;
                float cx = (b.X + b.W * 0.5f) * ts, cy = (b.Y + b.H * 0.5f) * ts;
                float d = GridNavigation.DistanceTiles(world.Player.X, world.Player.Y, cx, cy) / ts;
                if (d < minTiles || d > maxTiles) continue;
                float score = Math.Abs(d - (minTiles + maxTiles) * 0.5f) + world.Rng.NextFloat() * 5f;
                if (score < bestScore) { bestScore = score; best = b; }
            }
            return best;
        }

        /// <summary>
        /// Finds the undiscovered reveal target using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The best</returns>
        private static Building FindUndiscoveredRevealTarget(WorldState world)
        {
            Building best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                Building b = world.Buildings[i];
                if (b.Discovered) continue;
                if (b.Type != BuildingType.Military && b.Type != BuildingType.Hospital && b.Type != BuildingType.Supermarket && b.Type != BuildingType.School && b.Type != BuildingType.PoliceStation && b.Type != BuildingType.Warehouse && b.Type != BuildingType.GasStation) continue;
                float dx = b.X - world.Player.TileX, dy = b.Y - world.Player.TileY;
                float d = dx * dx + dy * dy;
                if (d < bestDist) { bestDist = d; best = b; }
            }
            return best;
        }

        /// <summary>
        /// Finds the spot near using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="minTiles">The min tiles</param>
        /// <param name="maxTiles">The max tiles</param>
        /// <returns>The tile point</returns>
        private static TilePoint FindSpotNear(WorldState world, float px, float py, float minTiles, float maxTiles)
        {
            float ts = ProjectZConstants.TileSize;
            int ptx = (int)Math.Floor(px / ts), pty = (int)Math.Floor(py / ts);
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float angle = world.Rng.NextFloat() * (float)(Math.PI * 2.0);
                float dist = world.Rng.Range(minTiles, maxTiles);
                int tx = (int)Math.Round(ptx + Math.Cos(angle) * dist), ty = (int)Math.Round(pty + Math.Sin(angle) * dist);
                if (!GridNavigation.IsPassableForZombie(world, tx, ty, false)) continue;
                return new TilePoint(tx, ty);
            }
            return new TilePoint(Math.Max(1, Math.Min(world.Width - 2, ptx)), Math.Max(1, Math.Min(world.Height - 2, pty)));
        }

        /// <summary>
        /// Finds the nearby road using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="minTiles">The min tiles</param>
        /// <param name="maxTiles">The max tiles</param>
        /// <returns>The best</returns>
        private static TilePoint FindNearbyRoad(WorldState world, float px, float py, int minTiles, int maxTiles)
        {
            float ts = ProjectZConstants.TileSize;
            int ptx = (int)Math.Floor(px / ts), pty = (int)Math.Floor(py / ts);
            TilePoint best = FindSpotNear(world, px, py, minTiles, maxTiles); float bestD = float.MaxValue;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float angle = world.Rng.NextFloat() * (float)(Math.PI * 2.0);
                float dist = world.Rng.Range(minTiles, maxTiles);
                int tx = (int)Math.Round(ptx + Math.Cos(angle) * dist), ty = (int)Math.Round(pty + Math.Sin(angle) * dist);
                Tile tile = world.TileAt(tx, ty);
                if (tile == null || tile.Kind != TileKind.Road) continue;
                if (GridNavigation.IsVehicleBlockingTile(world, tx, ty)) continue;
                float d = Math.Abs(dist - (minTiles + maxTiles) * 0.5f);
                if (d < bestD) { bestD = d; best = new TilePoint(tx, ty); }
            }
            return best;
        }

        /// <summary>
        /// Actives the event count using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The count</returns>
        public static int ActiveEventCount(WorldState world)
        {
            int count = 0;
            for (int i = 0; i < world.Events.Count; i++) if (world.Events[i].Active) count++;
            return count;
        }
    }
}
