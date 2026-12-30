// --------------------------------------------------------------------------
//  File:ZombieSystem.cs
//  Alis: PROJECT Z - individual zombie state machines, senses, memory, noise reactions, hordes and melee attacks
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The zombie stats class
    /// </summary>
    public sealed class ZombieStats
    {
        /// <summary>
        /// The type
        /// </summary>
        public ZombieType Type;
        /// <summary>
        /// The max health
        /// </summary>
        public float MaxHealth;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage;
        /// <summary>
        /// The attack interval
        /// </summary>
        public float AttackInterval;
        /// <summary>
        /// The vision range tiles
        /// </summary>
        public float VisionRangeTiles;
        /// <summary>
        /// The vision fov degrees
        /// </summary>
        public float VisionFovDegrees;
        /// <summary>
        /// The hearing range tiles
        /// </summary>
        public float HearingRangeTiles;
        /// <summary>
        /// The aggression
        /// </summary>
        public float Aggression;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius;
        /// <summary>
        /// The memory duration
        /// </summary>
        public float MemoryDuration;
        /// <summary>
        /// The stagger multiplier
        /// </summary>
        public float StaggerMultiplier;
        /// <summary>
        /// The leg hp
        /// </summary>
        public float HeadHp, ArmHp, LegHp;
        /// <summary>
        /// The starts crawling
        /// </summary>
        public bool StartsCrawling;
        /// <summary>
        /// The attack injury multiplier
        /// </summary>
        public float AttackInjuryMultiplier;
    }

    /// <summary>
    /// The zombie catalog class
    /// </summary>
    public static class ZombieCatalog
    {
        /// <summary>
        /// The deteriorated
        /// </summary>
        public static readonly ZombieType[] AllTypes =
        {
            ZombieType.Standard, ZombieType.Runner, ZombieType.Brute, ZombieType.Crawler, ZombieType.RecentlyInfected, ZombieType.Deteriorated
        };

        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The zombie stats</returns>
        public static ZombieStats Get(ZombieType type)
        {
            switch (type)
            {
                case ZombieType.Runner:
                    return new ZombieStats { Type = type, MaxHealth = 45f, Speed = 2.25f, Damage = 10f, AttackInterval = 0.85f, VisionRangeTiles = 10.5f, VisionFovDegrees = 120f, HearingRangeTiles = 14f, Aggression = 0.85f, Radius = 0.34f, MemoryDuration = 16f, StaggerMultiplier = 1.15f, HeadHp = 24f, ArmHp = 30f, LegHp = 28f, AttackInjuryMultiplier = 1f };
                case ZombieType.Brute:
                    return new ZombieStats { Type = type, MaxHealth = 160f, Speed = 0.62f, Damage = 25f, AttackInterval = 1.8f, VisionRangeTiles = 7.5f, VisionFovDegrees = 100f, HearingRangeTiles = 11f, Aggression = 0.72f, Radius = 0.48f, MemoryDuration = 28f, StaggerMultiplier = 0.45f, HeadHp = 55f, ArmHp = 85f, LegHp = 85f, AttackInjuryMultiplier = 1.5f };
                case ZombieType.Crawler:
                    return new ZombieStats { Type = type, MaxHealth = 32f, Speed = 0.55f, Damage = 7f, AttackInterval = 1.35f, VisionRangeTiles = 6f, VisionFovDegrees = 95f, HearingRangeTiles = 13f, Aggression = 0.4f, Radius = 0.32f, MemoryDuration = 15f, StaggerMultiplier = 1.3f, HeadHp = 20f, ArmHp = 26f, LegHp = 1f, StartsCrawling = true, AttackInjuryMultiplier = 0.65f };
                case ZombieType.RecentlyInfected:
                    return new ZombieStats { Type = type, MaxHealth = 55f, Speed = 1.38f, Damage = 10f, AttackInterval = 1.15f, VisionRangeTiles = 9.5f, VisionFovDegrees = 130f, HearingRangeTiles = 14f, Aggression = 0.6f, Radius = 0.35f, MemoryDuration = 23f, StaggerMultiplier = 1f, HeadHp = 28f, ArmHp = 36f, LegHp = 38f, AttackInjuryMultiplier = 1f };
                case ZombieType.Deteriorated:
                    return new ZombieStats { Type = type, MaxHealth = 36f, Speed = 0.86f, Damage = 8f, AttackInterval = 1.5f, VisionRangeTiles = 6.5f, VisionFovDegrees = 95f, HearingRangeTiles = 8.5f, Aggression = 0.35f, Radius = 0.34f, MemoryDuration = 12f, StaggerMultiplier = 1.35f, HeadHp = 18f, ArmHp = 22f, LegHp = 26f, AttackInjuryMultiplier = 0.8f };
                default:
                    return new ZombieStats { Type = ZombieType.Standard, MaxHealth = 60f, Speed = 1.12f, Damage = 11f, AttackInterval = 1.2f, VisionRangeTiles = 8.5f, VisionFovDegrees = 110f, HearingRangeTiles = 12f, Aggression = 0.5f, Radius = 0.36f, MemoryDuration = 18f, StaggerMultiplier = 1f, HeadHp = 30f, ArmHp = 40f, LegHp = 40f, AttackInjuryMultiplier = 1f };
            }
        }
    }

    /// <summary>
    /// The zombie system class
    /// </summary>
    public static class ZombieSystem
    {
        /// <summary>
        /// The right foot
        /// </summary>
        private static readonly BodyPart[] BodyParts =
        {
            BodyPart.Head, BodyPart.Neck, BodyPart.Torso, BodyPart.LeftArm, BodyPart.RightArm, BodyPart.LeftHand,
            BodyPart.RightHand, BodyPart.LeftLeg, BodyPart.RightLeg, BodyPart.LeftFoot, BodyPart.RightFoot
        };

        /// <summary>
        /// Creates the zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="type">The type</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="homeBuildingId">The home building id</param>
        /// <returns>The </returns>
        public static Zombie CreateZombie(WorldState world, ZombieType type, float worldX, float worldY, int homeBuildingId = -1)
        {
            ZombieStats stats = ZombieCatalog.Get(type);
            float variance = 0.9f + world.Rng.NextFloat() * 0.2f;
            Zombie z = new Zombie
            {
                Id = world.NextId(), Type = type, State = type == ZombieType.Crawler ? ZombieState.Idle : ZombieState.Idle,
                X = worldX, Y = worldY, HomeX = worldX, HomeY = worldY, HomeBuildingId = homeBuildingId,
                MaxHealth = stats.MaxHealth, Health = stats.MaxHealth, Speed = stats.Speed * variance, Damage = stats.Damage,
                AttackCooldown = world.Rng.NextFloat() * 0.6f, VisionRangeTiles = stats.VisionRangeTiles,
                VisionFovDegrees = stats.VisionFovDegrees, HearingRangeTiles = stats.HearingRangeTiles,
                Aggression = stats.Aggression, Radius = stats.Radius, MemoryDuration = stats.MemoryDuration,
                HeadHp = stats.HeadHp, ArmsHp = stats.ArmHp, LegsHp = stats.LegHp,
                LegsCrippled = stats.StartsCrawling, IsCrawling = stats.StartsCrawling,
                IdleTimer = 0.5f + world.Rng.NextFloat() * 3.0f, StateTimer = 0f, GroanTimer = 2f + world.Rng.NextFloat() * 8f,
                PerceptionTimer = world.Rng.NextFloat() * 0.2f, PathRefreshTimer = world.Rng.NextFloat() * 0.3f,
                FacingX = world.Rng.Chance(0.5f) ? 1f : -1f, FacingY = 0f
            };
            return z;
        }

        /// <summary>
        /// Distances the tiles using the specified x 0
        /// </summary>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <returns>The float</returns>
        private static float DistanceTiles(float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Spawns the zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="type">The type</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="homeBuildingId">The home building id</param>
        /// <param name="events">The events</param>
        public static void SpawnZombie(WorldState world, ZombieType type, float worldX, float worldY, int homeBuildingId = -1, List<GameEvent> events = null)
        {
            Zombie z = CreateZombie(world, type, worldX, worldY, homeBuildingId);
            world.Zombies.Add(z);
            if (events != null) events.Add(new GameEvent { Type = GameEventType.Warning, Message = EnumNames.ZombieTypeName(type) + " zombie appeared", X = worldX, Y = worldY, Radius = 6f });
        }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="gameHours">The game hours</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        /// <param name="events">The events</param>
        /// <param name="playerDead">The player dead</param>
        public static void Update(WorldState world, float gameHours, float deltaSeconds, List<GameEvent> events = null, bool playerDead = false)
        {
            if (world == null || world.Player == null || deltaSeconds <= 0f) return;
            float dt = Math.Min(deltaSeconds, 0.25f);
            UpdateNoises(world, dt);
            for (int n = 0; n < world.Noises.Count; n++)
            {
                NoiseStimulus noise = world.Noises[n];
                if (noise.Alerted) continue;
                UpdateNoisesReaction(world, noise, events);
                noise.Alerted = true;
            }
            CharacterState player = world.Player;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead) continue;
                UpdateTimers(z, dt);
                if (z.State == ZombieState.Stagger || z.State == ZombieState.Fallen)
                {
                    UpdateDownState(world, z, dt);
                    continue;
                }
                z.PerceptionTimer -= dt;
                if (z.PerceptionTimer <= 0f)
                {
                    z.PerceptionTimer = 0.16f + (z.Id % 5) * 0.015f;
                    if (!playerDead) Perceive(world, z, player, events);
                    for (int s = 0; s < world.Survivors.Count; s++)
                    {
                        Survivor sv = world.Survivors[s];
                        if (sv.Character == null || sv.Character.IsDead) continue;
                        PerceiveSurvivor(world, z, sv, events);
                    }
                }
                UpdateStateMachine(world, z, player, dt, events);
                if (!z.IsDead && z.State != ZombieState.Fallen && z.NoiseCooldown <= 0f)
                {
                    if (ConstructionSystem.TryTriggerTrap(world, z, events)) z.NoiseCooldown = 0.85f;
                }
            }
            if (events != null) TrimNoises(world);
        }

        /// <summary>
        /// Updates the timers using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <param name="dt">The dt</param>
        private static void UpdateTimers(Zombie z, float dt)
        {
            if (z.AttackCooldown > 0f) z.AttackCooldown = Math.Max(0f, z.AttackCooldown - dt);
            if (z.GroanTimer > 0f) z.GroanTimer -= dt;
            if (z.NoiseCooldown > 0f) z.NoiseCooldown = Math.Max(0f, z.NoiseCooldown - dt);
            if (z.AnimTime < 1000f) z.AnimTime += dt;
            if (z.AttackAnim > 0f) z.AttackAnim = Math.Max(0f, z.AttackAnim - dt);
            z.StateTimer += dt;
            z.PathRefreshTimer -= dt;
            if (z.HasTarget && z.State != ZombieState.Alert)
            {
                z.MemoryTimer -= dt;
                if (z.MemoryTimer <= 0f && z.State != ZombieState.Chase && z.State != ZombieState.Attack) { z.HasTarget = false; z.TargetSurvivorId = -1; }
                else if (z.MemoryTimer <= 0f && (z.State == ZombieState.Chase || z.State == ZombieState.Attack))
                {
                    // Lost the trail: investigate the last known position, then search and forget.
                    z.HasTarget = false; z.TargetSurvivorId = -1;
                    z.State = ZombieState.Investigate; z.StateTimer = 0f; z.PathRefreshTimer = 0f;
                }
            }
            if (z.GroanTimer <= 0f)
            {
                z.GroanTimer = 5f + (z.Id % 11) * 0.55f + (z.State == ZombieState.Chase ? 0f : 2f);
                if (z.State == ZombieState.Chase || z.State == ZombieState.Attack) z.GroanTimer = Math.Max(1f, z.GroanTimer * 0.55f);
            }
        }

        /// <summary>
        /// Emits the noise using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radiusTiles">The radius tiles</param>
        /// <param name="intensity">The intensity</param>
        /// <param name="type">The type</param>
        /// <param name="duration">The duration</param>
        public static void EmitNoise(WorldState world, float x, float y, float radiusTiles, float intensity, NoiseType type, float duration = 0.25f)
        {
            if (world == null || radiusTiles <= 0f) return;
            world.Noises.Add(new NoiseStimulus { X = x, Y = y, Radius = radiusTiles, Intensity = Math.Max(0.05f, intensity), Type = type, Duration = Math.Max(0.05f, duration), Age = 0f });
            if (world.Noises.Count > 48) world.Noises.RemoveAt(0);
        }

        /// <summary>
        /// Updates the noises using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="dt">The dt</param>
        private static void UpdateNoises(WorldState world, float dt)
        {
            for (int i = world.Noises.Count - 1; i >= 0; i--)
            {
                NoiseStimulus noise = world.Noises[i];
                noise.Age += dt;
                if (noise.Age > noise.Duration) world.Noises.RemoveAt(i);
            }
        }

        /// <summary>
        /// Trims the noises using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        private static void TrimNoises(WorldState world)
        {
            while (world.Noises.Count > 48) world.Noises.RemoveAt(0);
        }

        /// <summary>
        /// Updates the noises reaction using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="noise">The noise</param>
        /// <param name="events">The events</param>
        private static void UpdateNoisesReaction(WorldState world, NoiseStimulus noise, List<GameEvent> events)
        {
            float hearingWeather = WeatherSystem.GetHearingMultiplier(world);
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead || z.State == ZombieState.Stagger || z.State == ZombieState.Fallen) continue;
                if (z.State == ZombieState.Chase || z.State == ZombieState.Attack) continue;
                if (z.State == ZombieState.Feed && noise.Intensity < 0.8f) continue;
                float dx = z.X - noise.X, dy = z.Y - noise.Y;
                float distTiles = (float)Math.Sqrt(dx * dx + dy * dy) / ts;
                float radius = noise.Radius * noise.Intensity * hearingWeather * HearingFactor(z);
                bool los = GridNavigation.HasLineOfSight(world, z.X, z.Y, noise.X, noise.Y);
                if (!los) radius *= 0.58f;
                if (noise.Type == NoiseType.ZombieGroan || noise.Type == NoiseType.Footstep) radius *= 0.7f;
                if (z.Aggression < 0.28f && noise.Intensity < 0.3f) radius *= 0.65f;
                if (distTiles > radius) continue;
                z.LastKnownX = noise.X; z.LastKnownY = noise.Y; z.HasTarget = false; z.TargetSurvivorId = -1;
                z.PathRefreshTimer = 0f;
                if (distTiles <= 1.4f && noise.Intensity < 0.5f) continue;
                z.State = ZombieState.Alert; z.StateTimer = 0f; z.IdleTimer = 0f;
                z.MemoryTimer = Math.Max(z.MemoryTimer, z.MemoryDuration * (0.55f + 0.35f * noise.Intensity));
                FaceToward(z, noise.X, noise.Y);
            }
        }

        /// <summary>
        /// Hearings the factor using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <returns>The float</returns>
        private static float HearingFactor(Zombie z)
        {
            return Math.Max(0.45f, Math.Min(1.45f, z.HearingRangeTiles / 12f));
        }

        /// <summary>
        /// Faces the toward using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        private static void FaceToward(Zombie z, float px, float py)
        {
            float dx = px - z.X, dy = py - z.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 0.001f) { z.FacingX = dx / len; z.FacingY = dy / len; }
        }

        /// <summary>
        /// Updates the state machine using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <param name="dt">The dt</param>
        /// <param name="events">The events</param>
        private static void UpdateStateMachine(WorldState world, Zombie z, CharacterState player, float dt, List<GameEvent> events)
        {
            switch (z.State)
            {
                case ZombieState.Idle:
                    FaceToward(z, z.X + z.FacingX, z.Y + z.FacingY);
                    if (z.IdleTimer <= 0f)
                    {
                        ChooseWanderTarget(world, z, out float wx, out float wy);
                        z.LastKnownX = wx; z.LastKnownY = wy; z.State = ZombieState.Wander; z.StateTimer = 0f; z.PathRefreshTimer = 0f;
                    }
                    else z.IdleTimer -= dt;
                    break;
                case ZombieState.Wander:
                    if (MoveToward(world, z, z.LastKnownX, z.LastKnownY, dt))
                    {
                        z.State = ZombieState.Idle; z.StateTimer = 0f; z.IdleTimer = 1.5f + world.Rng.NextFloat() * 5f;
                    }
                    else if (z.StateTimer > 24f) { z.State = ZombieState.Idle; z.StateTimer = 0f; z.IdleTimer = 1f; }
                    if (!z.HasTarget) TryEnterFeed(world, z);
                    break;
                case ZombieState.Patrol:
                    if (MoveToward(world, z, z.LastKnownX, z.LastKnownY, dt))
                    {
                        if (z.HomeBuildingId >= 0 && world.Rng.Chance(0.55f)) z.State = ZombieState.Idle;
                        else { z.State = ZombieState.Idle; }
                        z.StateTimer = 0f; z.IdleTimer = 1f + world.Rng.NextFloat() * 3f;
                    }
                    else if (z.StateTimer > 30f) { z.State = ZombieState.Idle; z.StateTimer = 0f; z.IdleTimer = 1f; }
                    break;
                case ZombieState.Alert:
                    if (z.HasTarget) FaceTarget(world, z, player);
                    else FaceToward(z, z.LastKnownX, z.LastKnownY);
                    if (z.StateTimer >= (z.HasTarget ? 0.22f : 0.34f))
                    {
                        z.State = z.HasTarget ? ZombieState.Chase : ZombieState.Investigate;
                        z.StateTimer = 0f; z.PathRefreshTimer = 0f;
                    }
                    break;
                case ZombieState.Investigate:
                    if (z.HasTarget) { z.State = ZombieState.Alert; z.StateTimer = 0f; break; }
                    if (MoveToward(world, z, z.LastKnownX, z.LastKnownY, dt) || DistanceTiles(z.X, z.Y, z.LastKnownX, z.LastKnownY) <= ProjectZConstants.TileSize * 0.9f || z.StateTimer > 22f)
                    {
                        z.State = ZombieState.Search; z.StateTimer = 0f; z.SearchAngle = world.Rng.NextFloat() * (float)(Math.PI * 2.0);
                    }
                    break;
                case ZombieState.Search:
                    z.SearchAngle += dt * 0.85f;
                    z.FacingX = (float)Math.Cos(z.SearchAngle); z.FacingY = (float)Math.Sin(z.SearchAngle);
                    if (z.HasTarget) { z.State = ZombieState.Alert; z.StateTimer = 0f; break; }
                    if (z.StateTimer > 4.5f + (z.Id % 4))
                    {
                        z.State = ZombieState.Wander; z.StateTimer = 0f; z.PathRefreshTimer = 0f;
                        ChooseWanderTarget(world, z, out float px, out float py);
                        z.LastKnownX = px; z.LastKnownY = py;
                    }
                    break;
                case ZombieState.Chase:
                    if (!z.HasTarget || !TargetStillValid(world, z, player))
                    {
                        z.HasTarget = false; z.TargetSurvivorId = -1;
                        z.State = ZombieState.Search; z.StateTimer = 0f; break;
                    }
                    float tx = TargetX(world, z, player), ty = TargetY(world, z, player);
                    FaceToward(z, tx, ty);
                    if (CanReachMelee(world, z, tx, ty))
                    {
                        z.State = ZombieState.Attack; z.StateTimer = 0f;
                        break;
                    }
                    MoveToward(world, z, z.LastKnownX, z.LastKnownY, dt);
                    break;
                case ZombieState.Attack:
                    if (!z.HasTarget || !TargetStillValid(world, z, player))
                    {
                        z.HasTarget = false; z.TargetSurvivorId = -1;
                        z.State = ZombieState.Search; z.StateTimer = 0f; break;
                    }
                    float ax = TargetX(world, z, player), ay = TargetY(world, z, player);
                    FaceToward(z, ax, ay);
                    if (!CanReachMelee(world, z, ax, ay))
                    {
                        z.State = ZombieState.Chase; z.StateTimer = 0f; break;
                    }
                    if (z.AttackCooldown <= 0f)
                    {
                        z.AttackCooldown = ZombieCatalog.Get(z.Type).AttackInterval * (0.9f + (z.Id % 5) * 0.03f);
                        z.AttackAnim = 0.28f;
                        ExecuteZombieAttack(world, z, player, events);
                    }
                    break;
                case ZombieState.Feed:
                    if (z.StateTimer > 9f + (z.Id % 5))
                    {
                        z.State = ZombieState.Idle; z.StateTimer = 0f; z.IdleTimer = 1f + world.Rng.NextFloat() * 3f;
                    }
                    break;
            }
        }

        /// <summary>
        /// Updates the down state using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="dt">The dt</param>
        private static void UpdateDownState(WorldState world, Zombie z, float dt)
        {
            if (z.State == ZombieState.Stagger)
            {
                z.StaggerTimer -= dt;
                if (z.StaggerTimer <= 0f) { z.State = z.HasTarget ? ZombieState.Chase : (z.LastKnownX != 0f || z.LastKnownY != 0f ? ZombieState.Investigate : ZombieState.Idle); z.StateTimer = 0f; z.PathRefreshTimer = 0f; }
                return;
            }
            z.KnockedTimer -= dt;
            if (z.KnockedTimer <= 0f && !z.IsCrawling)
            {
                if (z.LegsCrippled) { z.IsCrawling = true; z.Speed = Math.Max(0.45f, ZombieCatalog.Get(z.Type).Speed * 0.5f); z.Radius = 0.32f; }
                z.State = z.HasTarget ? ZombieState.Chase : (z.LastKnownX != 0f || z.LastKnownY != 0f ? ZombieState.Investigate : ZombieState.Idle);
                z.StateTimer = 0f; z.PathRefreshTimer = 0f;
            }
            else if (z.KnockedTimer <= 0f && z.IsCrawling)
            {
                z.State = z.HasTarget ? ZombieState.Chase : (z.LastKnownX != 0f || z.LastKnownY != 0f ? ZombieState.Investigate : ZombieState.Idle);
                z.StateTimer = 0f; z.PathRefreshTimer = 0f;
            }
        }

        /// <summary>
        /// Triggers the stagger using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <param name="seconds">The seconds</param>
        public static void TriggerStagger(Zombie z, float seconds)
        {
            if (z == null || z.IsDead || z.State == ZombieState.Fallen) return;
            float mul = ZombieCatalog.Get(z.Type).StaggerMultiplier;
            z.State = ZombieState.Stagger; z.StaggerTimer = Math.Max(0.1f, seconds * mul); z.StateTimer = 0f;
            z.AttackCooldown = Math.Max(z.AttackCooldown, z.StaggerTimer);
        }

        /// <summary>
        /// Knocks the down using the specified z
        /// </summary>
        /// <param name="z">The </param>
        /// <param name="seconds">The seconds</param>
        public static void KnockDown(Zombie z, float seconds)
        {
            if (z == null || z.IsDead) return;
            z.State = ZombieState.Fallen; z.KnockedTimer = Math.Max(0.3f, seconds); z.StateTimer = 0f;
            z.AttackCooldown = Math.Max(z.AttackCooldown, z.KnockedTimer);
        }

        /// <summary>
        /// Targets the still valid using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <returns>The bool</returns>
        private static bool TargetStillValid(WorldState world, Zombie z, CharacterState player)
        {
            if (z.TargetSurvivorId < 0) return false;
            if (z.TargetSurvivorId == 0) return player != null && !player.IsDead;
            Survivor s = world.GetSurvivor(z.TargetSurvivorId);
            return s != null && s.Character != null && !s.Character.IsDead;
        }

        /// <summary>
        /// Targets the x using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <returns>The float</returns>
        private static float TargetX(WorldState world, Zombie z, CharacterState player)
        {
            if (z.TargetSurvivorId == 0) return player != null ? player.X : z.LastKnownX;
            Survivor s = world.GetSurvivor(z.TargetSurvivorId);
            return s != null ? s.Character.X : z.LastKnownX;
        }

        /// <summary>
        /// Targets the y using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <returns>The float</returns>
        private static float TargetY(WorldState world, Zombie z, CharacterState player)
        {
            if (z.TargetSurvivorId == 0) return player != null ? player.Y : z.LastKnownY;
            Survivor s = world.GetSurvivor(z.TargetSurvivorId);
            return s != null ? s.Character.Y : z.LastKnownY;
        }

        /// <summary>
        /// Faces the target using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        private static void FaceTarget(WorldState world, Zombie z, CharacterState player)
        {
            FaceToward(z, TargetX(world, z, player), TargetY(world, z, player));
        }

        /// <summary>
        /// Sets the target using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="survivorId">The survivor id</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        private static void SetTarget(WorldState world, Zombie z, int survivorId, float tx, float ty)
        {
            bool wasChasing = z.HasTarget && z.TargetSurvivorId == survivorId;
            z.HasTarget = true; z.TargetSurvivorId = survivorId;
            z.LastKnownX = tx; z.LastKnownY = ty; z.MemoryTimer = z.MemoryDuration;
            z.IdleTimer = 0f;
            if (!wasChasing)
            {
                z.State = ZombieState.Alert; z.StateTimer = 0f;
                // Sightings ripple to nearby zombies, forming a loose horde rather than a rigid single mass.
                ShareAlert(world, z, survivorId, tx, ty);
            }
            else if (z.State == ZombieState.Alert && z.StateTimer > 0.3f) z.State = ZombieState.Chase;
        }

        /// <summary>
        /// Shares the alert using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="source">The source</param>
        /// <param name="survivorId">The survivor id</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        private static void ShareAlert(WorldState world, Zombie source, int survivorId, float tx, float ty)
        {
            float maxDist = 6.5f * ProjectZConstants.TileSize;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie other = world.Zombies[i];
                if (other == source || other.IsDead || other.HasTarget) continue;
                if (other.State == ZombieState.Fallen || other.State == ZombieState.Stagger || other.State == ZombieState.Feed) continue;
                float dx = other.X - source.X, dy = other.Y - source.Y;
                if (dx * dx + dy * dy > maxDist * maxDist) continue;
                float distToTarget = DistanceTiles(other.X, other.Y, tx, ty);
                if (distToTarget > other.VisionRangeTiles * 1.9f && distToTarget > 9f * ProjectZConstants.TileSize) continue;
                other.HasTarget = true; other.TargetSurvivorId = survivorId;
                other.LastKnownX = tx; other.LastKnownY = ty; other.MemoryTimer = other.MemoryDuration * 0.8f;
                if (other.State != ZombieState.Chase && other.State != ZombieState.Attack) { other.State = ZombieState.Alert; other.StateTimer = 0f; other.PathRefreshTimer = 0f; }
            }
        }

        /// <summary>
        /// Hases the vision using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="target">The target</param>
        /// <param name="baseRange">The base range</param>
        /// <returns>The bool</returns>
        private static bool HasVision(WorldState world, Zombie z, CharacterState target, float baseRange = -1f)
        {
            float ts = ProjectZConstants.TileSize;
            float dx = target.X - z.X, dy = target.Y - z.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy) / ts;
            if (dist < 0.001f) return true;
            float light = TimeSystem.GetAmbientLight(world);
            float range = (baseRange > 0f ? baseRange : z.VisionRangeTiles) * WeatherSystem.GetVisibilityMultiplier(world) * (0.58f + 0.42f * light);
            range *= SurvivalSystem.GetStealthVisibilityMultiplier(target);
            if (target.FlashlightOn) range *= 1.25f;
            if (dist > range) return false;
            // Very close targets are noticed regardless of the cone.
            if (dist > 1.7f)
            {
                float inv = 1f / (dist * ts);
                float dot = (dx * inv) * z.FacingX + (dy * inv) * z.FacingY;
                float halfAngleRad = (float)(z.VisionFovDegrees * 0.5 * Math.PI / 180.0);
                if (dot < Math.Cos(halfAngleRad)) return false;
            }
            return GridNavigation.HasLineOfSight(world, z.X, z.Y, target.X, target.Y);
        }

        /// <summary>
        /// Cans the see using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="target">The target</param>
        /// <param name="baseRange">The base range</param>
        /// <returns>The bool</returns>
        public static bool CanSee(WorldState world, Zombie z, CharacterState target, float baseRange = -1f)
        {
            if (world == null || z == null || target == null || target.IsDead || z.IsDead) return false;
            return HasVision(world, z, target, baseRange);
        }

        /// <summary>
        /// Perceives the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <param name="events">The events</param>
        private static void Perceive(WorldState world, Zombie z, CharacterState player, List<GameEvent> events)
        {
            if (z.IsDead || !HasVision(world, z, player)) return;
            bool already = z.HasTarget && z.TargetSurvivorId == 0;
            if (z.State == ZombieState.Feed && DistanceTiles(z.X, z.Y, player.X, player.Y) > 3f * ProjectZConstants.TileSize) return;
            SetTarget(world, z, 0, player.X, player.Y);
            if (!already && events != null && z.State == ZombieState.Alert)
            {
                events.Add(new GameEvent { Type = GameEventType.Warning, Message = EnumNames.ZombieTypeName(z.Type) + " zombie spotted you", X = z.X, Y = z.Y, Radius = 5f });
            }
        }

        /// <summary>
        /// Perceives the survivor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="survivor">The survivor</param>
        /// <param name="events">The events</param>
        private static void PerceiveSurvivor(WorldState world, Zombie z, Survivor survivor, List<GameEvent> events)
        {
            if (z.IsDead || z.TargetSurvivorId == 0) return;
            CharacterState target = survivor.Character;
            if (!HasVision(world, z, target)) return;
            if (z.State == ZombieState.Feed && DistanceTiles(z.X, z.Y, target.X, target.Y) > 3f * ProjectZConstants.TileSize) return;
            SetTarget(world, z, survivor.Id, target.X, target.Y);
        }

        /// <summary>
        /// Chooses the wander target using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        private static void ChooseWanderTarget(WorldState world, Zombie z, out float wx, out float wy)
        {
            float ts = ProjectZConstants.TileSize;
            int homeTileX = (int)(z.HomeX / ts), homeTileY = (int)(z.HomeY / ts);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float angle = world.Rng.NextFloat() * (float)(Math.PI * 2.0);
                float radius = world.Rng.Range(1.5f, Math.Max(2f, z.PatrolRadiusTiles));
                int tx = (int)Math.Round(homeTileX + Math.Cos(angle) * radius);
                int ty = (int)Math.Round(homeTileY + Math.Sin(angle) * radius);
                if (!GridNavigation.IsPassableForZombie(world, tx, ty, false)) continue;
                wx = (tx + 0.5f) * ts; wy = (ty + 0.5f) * ts;
                return;
            }
            // Stay put if the surroundings are sealed: patrol near the current tile.
            wx = z.X; wy = z.Y;
        }

        /// <summary>
        /// Cans the reach melee using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The bool</returns>
        private static bool CanReachMelee(WorldState world, Zombie z, float tx, float ty)
        {
            float dist = DistanceTiles(z.X, z.Y, tx, ty);
            float ts = ProjectZConstants.TileSize;
            return dist <= ts * (0.55f + z.Radius + 0.45f);
        }

        /// <summary>
        /// Moves the toward using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="goalX">The goal</param>
        /// <param name="goalY">The goal</param>
        /// <param name="dt">The dt</param>
        /// <returns>The bool</returns>
        private static bool MoveToward(WorldState world, Zombie z, float goalX, float goalY, float dt)
        {
            float ts = ProjectZConstants.TileSize;
            float distGoal = DistanceTiles(z.X, z.Y, goalX, goalY);
            if (distGoal <= ts * 0.30f) { z.Path.Clear(); z.PathIndex = 0; return true; }
            int ztx = (int)Math.Floor(z.X / ts), zty = (int)Math.Floor(z.Y / ts);
            int gtx = (int)Math.Floor(goalX / ts), gty = (int)Math.Floor(goalY / ts);
            bool goalMoved = !z.PathGoalValid || DistanceTiles(z.PathGoalX, z.PathGoalY, goalX, goalY) > ts * 0.8f;
            if (z.PathRefreshTimer <= 0f || goalMoved || z.PathIndex >= z.Path.Count)
            {
                z.Path = GridNavigation.FindPath(world, ztx, zty, gtx, gty, true);
                z.PathIndex = 0; z.PathGoalX = goalX; z.PathGoalY = goalY; z.PathGoalValid = true;
                z.PathRefreshTimer = 0.35f + (z.Id % 7) * 0.05f;
            }
            float waypointX = goalX, waypointY = goalY;
            if (z.PathIndex < z.Path.Count)
            {
                TilePoint next = z.Path[z.PathIndex];
                Tile nextTile = world.TileAt(next.X, next.Y);
                if (nextTile != null && IsBreakableObstacle(nextTile))
                {
                    FaceToward(z, (next.X + 0.5f) * ts, (next.Y + 0.5f) * ts);
                    if (z.AttackCooldown <= 0f)
                    {
                        z.AttackCooldown = 0.85f + (z.Id % 4) * 0.06f;
                        z.AttackAnim = 0.25f;
                        CombatSystem.DamageTile(world, next.X, next.Y, z.Damage * 0.62f, z, null);
                        z.PathRefreshTimer = 0f;
                    }
                    return false;
                }
                waypointX = (next.X + 0.5f) * ts; waypointY = (next.Y + 0.5f) * ts;
                if (DistanceTiles(z.X, z.Y, waypointX, waypointY) <= 0.22f * ts) { z.PathIndex++; z.PathRefreshTimer = Math.Min(z.PathRefreshTimer, 0.15f); }
            }
            float dx = waypointX - z.X, dy = waypointY - z.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return false;
            FaceToward(z, waypointX, waypointY);
            float speed = z.Speed * (z.IsCrawling ? 0.9f : 1f) * (z.State == ZombieState.Investigate ? 0.92f : 1f) * WeatherSystem.GetMovementMultiplier(world);
            float step = speed * ts * dt;
            float vx = dx / len * step, vy = dy / len * step;

            // Local separation keeps a horde from collapsing into one rigid mass.
            float sepX = 0f, sepY = 0f;
            float minSep = 0.82f * ts;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie other = world.Zombies[i];
                if (other == z || other.IsDead) continue;
                float ox = z.X - other.X, oy = z.Y - other.Y;
                float d2 = ox * ox + oy * oy;
                if (d2 > 0.0001f && d2 < minSep * minSep)
                {
                    float d = (float)Math.Sqrt(d2);
                    float push = (minSep - d) / minSep * 0.55f;
                    sepX += ox / d * push; sepY += oy / d * push;
                }
            }
            vx += sepX * step; vy += sepY * step;
            if (!TryMoveCircle(world, z, vx, vy))
            {
                bool moved = TryMoveCircle(world, z, vx, 0f);
                if (!moved) moved = TryMoveCircle(world, z, 0f, vy);
                if (!moved) z.PathRefreshTimer = 0f;
            }
            return false;
        }

        /// <summary>
        /// Ises the breakable obstacle using the specified tile
        /// </summary>
        /// <param name="tile">The tile</param>
        /// <returns>The bool</returns>
        public static bool IsBreakableObstacle(Tile tile)
        {
            if (tile == null) return false;
            if (tile.HasBarricade) return true;
            if (tile.Kind == TileKind.Door && !tile.Open) return true;
            if (tile.Kind == TileKind.Window && !tile.Broken) return true;
            if (tile.Kind == TileKind.Fence) return true;
            if (tile.Kind == TileKind.Wall && tile.PlayerBuilt && tile.MaxStructureHp > 0f) return true;
            return false;
        }

        /// <summary>
        /// Tries the move circle using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <returns>The bool</returns>
        private static bool TryMoveCircle(WorldState world, Zombie z, float moveX, float moveY)
        {
            float nx = z.X + moveX, ny = z.Y + moveY;
            if (!CircleFitsForZombie(world, nx, ny, z.Radius)) return false;
            z.X = nx; z.Y = ny;
            return true;
        }

        /// <summary>
        /// Circles the fits for zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="radiusTiles">The radius tiles</param>
        /// <returns>The bool</returns>
        private static bool CircleFitsForZombie(WorldState world, float px, float py, float radiusTiles)
        {
            float ts = ProjectZConstants.TileSize;
            int tx = (int)Math.Floor(px / ts), ty = (int)Math.Floor(py / ts);
            Tile center = world.TileAt(tx, ty);
            if (center == null || center.HasBarricade) return false;
            switch (center.Kind)
            {
                case TileKind.Wall:
                case TileKind.Tree:
                case TileKind.Water:
                    return false;
                case TileKind.Window:
                    if (!center.Broken) return false;
                    break;
                case TileKind.Door:
                    if (!center.Open) return false;
                    break;
                case TileKind.Furniture:
                    if (center.Prop != PropKind.Trap) return false;
                    break;
            }
            // Vehicles and tree-like corners: sample cardinal edge points as well.
            float r = radiusTiles * ts * 0.85f;
            float[] offX = { r, -r, 0f, 0f };
            float[] offY = { 0f, 0f, r, -r };
            for (int i = 0; i < 4; i++)
            {
                Tile t = world.TileAtPixel(px + offX[i], py + offY[i]);
                if (t == null || t.HasBarricade) return false;
                switch (t.Kind)
                {
                    case TileKind.Wall: case TileKind.Tree: case TileKind.Water: return false;
                    case TileKind.Window: if (!t.Broken) return false; break;
                    case TileKind.Door: if (!t.Open) return false; break;
                    case TileKind.Furniture: if (t.Prop != PropKind.Trap) return false; break;
                }
                if (GridNavigation.IsVehicleBlockingTile(world, (int)Math.Floor((px + offX[i]) / ts), (int)Math.Floor((py + offY[i]) / ts))) return false;
            }
            return true;
        }

        /// <summary>
        /// Tries the enter feed using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        private static void TryEnterFeed(WorldState world, Zombie z)
        {
            if (world.Corpses == null || world.Corpses.Count == 0) return;
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < world.Corpses.Count; i++)
            {
                Corpse corpse = world.Corpses[i];
                if (corpse.Fed) continue;
                float dist = DistanceTiles(z.X, z.Y, corpse.X, corpse.Y);
                if (dist > ts * 1.25f) continue;
                z.State = ZombieState.Feed; z.StateTimer = 0f; z.HasTarget = false; z.TargetSurvivorId = -1;
                corpse.Fed = true;
                break;
            }
        }

        /// <summary>
        /// Executes the zombie attack using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        /// <param name="events">The events</param>
        private static void ExecuteZombieAttack(WorldState world, Zombie z, CharacterState player, List<GameEvent> events)
        {
            CharacterState target;
            if (z.TargetSurvivorId == 0) target = player;
            else
            {
                Survivor sv = world.GetSurvivor(z.TargetSurvivorId);
                target = sv?.Character;
            }
            if (target == null || target.IsDead) return;
            float ts = ProjectZConstants.TileSize;
            if (target.IsInVehicle)
            {
                Vehicle vehicle = world.GetVehicle(target.VehicleId);
                if (vehicle != null && DistanceTiles(z.X, z.Y, vehicle.X, vehicle.Y) <= ts * 2.2f)
                {
                    vehicle.BodyHealth = Math.Max(0f, vehicle.BodyHealth - z.Damage * 0.18f * world.Rules.ZombieDamageScale);
                }
                return;
            }
            if (!CanReachMelee(world, z, target.X, target.Y)) return;
            ZombieStats stats = ZombieCatalog.Get(z.Type);
            float hitChance = 0.88f + (z.Aggression - 0.5f) * 0.12f;
            if (target.IsSneaking) hitChance -= 0.10f;
            if (target.HasTrait(TraitType.Agile)) hitChance -= 0.05f;
            if (!world.Rng.Chance(hitChance))
            {
                SurvivalSystem.AddFear(target, 7f);
                if (events != null && target == player) events.Add(new GameEvent { Type = GameEventType.Combat, Message = EnumNames.ZombieTypeName(z.Type) + " zombie missed you", X = target.X, Y = target.Y });
                return;
            }
            BodyPart part = RollBodyPart(world);
            InjuryType injuryType = RollInjuryType(world);
            float armor = GetArmor(target, part);
            float severity = Math.Min(0.95f, (0.35f + world.Rng.NextFloat() * 0.4f) * stats.AttackInjuryMultiplier * world.Rules.ZombieDamageScale);
            if (injuryType == InjuryType.Bite && armor > 0.15f && world.Rng.Chance(Math.Min(0.65f, armor * 1.3f))) injuryType = InjuryType.Bruise;
            if (injuryType == InjuryType.Bruise && armor > 0.1f) severity *= 0.75f;
            Injury injury = HealthSystem.AddInjury(target, part, injuryType, severity, true);
            bool infected = false;
            if (injuryType == InjuryType.Bite || injuryType == InjuryType.Scratch || injuryType == InjuryType.DeepWound || injuryType == InjuryType.Cut)
                infected = HealthSystem.RollZombieInfection(world, target, injuryType);
            SurvivalSystem.AddFear(target, 14f + stats.AttackInjuryMultiplier * 6f);
            SurvivalSystem.AddStress(target, 5f);
            float staminaLoss = 6f + severity * 10f;
            SurvivalSystem.DrainStamina(target, staminaLoss);
            if (events != null)
            {
                events.Add(new GameEvent
                {
                    Type = GameEventType.Injury, Message = EnumNames.ZombieTypeName(z.Type) + " zombie: " + EnumNames.InjuryName(injuryType) + " on " + EnumNames.BodyPartName(part),
                    X = target.X, Y = target.Y, Value = (int)(severity * 100f), Success = true
                });
                if (infected) events.Add(new GameEvent { Type = GameEventType.Infection, Message = "You feel a burning sting - the wound may be infected.", X = target.X, Y = target.Y, Success = true });
            }
            // The struggle makes noise that can draw more of the dead.
            EmitNoise(world, target.X, target.Y, 5.5f, 0.5f, NoiseType.Melee, 0.25f);
            target.AttackCooldown = Math.Max(target.AttackCooldown, 0.1f);
        }

        /// <summary>
        /// Gets the armor using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="part">The part</param>
        /// <returns>The float</returns>
        private static float GetArmor(CharacterState c, BodyPart part)
        {
            ItemStack item = null;
            if (part == BodyPart.Head) item = c.Equipment.Head;
            else if (part == BodyPart.LeftFoot || part == BodyPart.RightFoot) item = c.Equipment.Feet;
            else if (part == BodyPart.Torso) item = c.Equipment.Body;
            if (item == null) return 0f;
            ItemDefinition def = ItemDatabase.Get(item.ItemId);
            return def?.Armor ?? 0f;
        }

        /// <summary>
        /// Rolls the body part using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The body part</returns>
        private static BodyPart RollBodyPart(WorldState world)
        {
            double r = world.Rng.NextDouble();
            if (r < 0.08) return BodyPart.Head;
            if (r < 0.11) return BodyPart.Neck;
            if (r < 0.49) return BodyPart.Torso;
            if (r < 0.575) return BodyPart.LeftArm;
            if (r < 0.66) return BodyPart.RightArm;
            if (r < 0.69) return BodyPart.LeftHand;
            if (r < 0.72) return BodyPart.RightHand;
            if (r < 0.815) return BodyPart.LeftLeg;
            if (r < 0.91) return BodyPart.RightLeg;
            if (r < 0.955) return BodyPart.LeftFoot;
            return BodyPart.RightFoot;
        }

        /// <summary>
        /// Rolls the injury type using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The injury type</returns>
        private static InjuryType RollInjuryType(WorldState world)
        {
            double r = world.Rng.NextDouble();
            if (r < 0.32) return InjuryType.Bite;
            if (r < 0.70) return InjuryType.Scratch;
            if (r < 0.86) return InjuryType.Bruise;
            if (r < 0.94) return InjuryType.DeepWound;
            return InjuryType.Cut;
        }

        /// <summary>Large sound sources wake nearby zombies even before the regular AI step; used by events and tests.</summary>
        public static int AlertZombiesToNoise(WorldState world, NoiseStimulus noise, List<GameEvent> events = null)
        {
            if (world == null || noise == null) return 0;
            UpdateNoisesReaction(world, noise, events);
            noise.Alerted = true;
            return 1;
        }

        /// <summary>
        /// Counts the zombies in state using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="state">The state</param>
        /// <returns>The count</returns>
        public static int CountZombiesInState(WorldState world, ZombieState state)
        {
            int count = 0;
            for (int i = 0; i < world.Zombies.Count; i++) if (!world.Zombies[i].IsDead && world.Zombies[i].State == state) count++;
            return count;
        }
    }
}
