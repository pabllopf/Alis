//  --------------------------------------------------------------------------
//  File:ParticleEffects.cs
//  Alis Sample RTS - game-specific particle bursts built on the shared particle system
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Defines the visual vocabulary of the sample (dust, smoke, sparks, chips, leaves, blood,
    ///     water splashes and magic motes) on top of the reusable graphics particle system. All
    ///     methods receive simulation coordinates and convert them to engine Y-up coordinates.
    /// </summary>
    public sealed class ParticleEffects
    {
        /// <summary>Default maximum profile-configurable particle budget.</summary>
        public const int DefaultParticleBudget = 1800;

        /// <summary>
        /// The system
        /// </summary>
        private readonly ParticleSystem _system;

        /// <summary>
        /// The foot dust
        /// </summary>
        private readonly ParticleEmitter _footDust;
        /// <summary>
        /// The ship wake
        /// </summary>
        private readonly ParticleEmitter _shipWake;
        /// <summary>
        /// The dust
        /// </summary>
        private readonly ParticleEmitter _dust;
        /// <summary>
        /// The smoke
        /// </summary>
        private readonly ParticleEmitter _smoke;
        /// <summary>
        /// The ember
        /// </summary>
        private readonly ParticleEmitter _ember;
        /// <summary>
        /// The spark
        /// </summary>
        private readonly ParticleEmitter _spark;
        /// <summary>
        /// The debris
        /// </summary>
        private readonly ParticleEmitter _debris;
        /// <summary>
        /// The wood chip
        /// </summary>
        private readonly ParticleEmitter _woodChip;
        /// <summary>
        /// The gold spark
        /// </summary>
        private readonly ParticleEmitter _goldSpark;
        /// <summary>
        /// The leaf
        /// </summary>
        private readonly ParticleEmitter _leaf;
        /// <summary>
        /// The blood
        /// </summary>
        private readonly ParticleEmitter _blood;
        /// <summary>
        /// The heal
        /// </summary>
        private readonly ParticleEmitter _heal;
        /// <summary>
        /// The poison
        /// </summary>
        private readonly ParticleEmitter _poison;
        /// <summary>
        /// The stun
        /// </summary>
        private readonly ParticleEmitter _stun;
        /// <summary>
        /// The buff
        /// </summary>
        private readonly ParticleEmitter _buff;
        /// <summary>
        /// The water splash
        /// </summary>
        private readonly ParticleEmitter _waterSplash;
        /// <summary>
        /// The trail
        /// </summary>
        private readonly ParticleEmitter _trail;

        /// <summary>
        /// The map height
        /// </summary>
        private float _mapHeight;
        /// <summary>
        /// The wind
        /// </summary>
        private float _windX;
        /// <summary>
        /// The wind
        /// </summary>
        private float _windY;

        /// <summary>Creates the particle effects helper.</summary>
        /// <param name="capacity">Maximum live particles (profile budgets are capped by this capacity).</param>
        /// <param name="seed">Deterministic particle RNG seed.</param>
        public ParticleEffects(int capacity = 5000, uint seed = 0x51A7C0DEu)
        {
            _system = new ParticleSystem(capacity, seed);
            _system.ActiveLimit = Math.Min(DefaultParticleBudget, capacity);

            _footDust = new ParticleEmitter
            {
                Shape = ParticleShape.Soft,
                SpreadDegrees = 360f,
                SpeedMin = 0.04f,
                SpeedMax = 0.22f,
                Acceleration = new Vector2F(0f, 0.12f),
                Drag = 2.8f,
                SizeStartMin = 0.05f,
                SizeStartMax = 0.1f,
                SizeEndMin = 0.24f,
                SizeEndMax = 0.38f,
                LifeMin = 0.32f,
                LifeMax = 0.58f,
                StartColor = new Color(194, 174, 144, 100),
                EndColor = new Color(174, 158, 136, 0)
            };
            _shipWake = new ParticleEmitter
            {
                Shape = ParticleShape.Smoke,
                SpreadDegrees = 360f,
                SpeedMin = 0.08f,
                SpeedMax = 0.3f,
                Drag = 2.2f,
                SizeStartMin = 0.08f,
                SizeStartMax = 0.14f,
                SizeEndMin = 0.34f,
                SizeEndMax = 0.52f,
                LifeMin = 0.55f,
                LifeMax = 0.95f,
                StartColor = new Color(206, 233, 241, 135),
                EndColor = new Color(160, 206, 222, 0)
            };
            _dust = new ParticleEmitter
            {
                Shape = ParticleShape.Smoke,
                SpreadDegrees = 360f,
                SpeedMin = 0.12f,
                SpeedMax = 0.62f,
                Acceleration = new Vector2F(0f, 0.16f),
                Drag = 2.1f,
                SizeStartMin = 0.09f,
                SizeStartMax = 0.18f,
                SizeEndMin = 0.4f,
                SizeEndMax = 0.7f,
                LifeMin = 0.45f,
                LifeMax = 0.9f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -18f,
                AngularVelocityMax = 18f,
                StartColor = new Color(182, 162, 132, 145),
                EndColor = new Color(162, 148, 126, 0)
            };
            _smoke = new ParticleEmitter
            {
                Shape = ParticleShape.Smoke,
                DirectionDegrees = 90f,
                SpreadDegrees = 55f,
                SpawnRadius = 0.08f,
                SpeedMin = 0.22f,
                SpeedMax = 0.62f,
                Acceleration = new Vector2F(0f, 0.38f),
                Drag = 0.9f,
                SizeStartMin = 0.16f,
                SizeStartMax = 0.28f,
                SizeEndMin = 0.58f,
                SizeEndMax = 0.98f,
                LifeMin = 1.0f,
                LifeMax = 1.9f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -24f,
                AngularVelocityMax = 24f,
                StartColor = new Color(82, 78, 74, 135),
                EndColor = new Color(126, 122, 118, 0)
            };
            _ember = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 75f,
                SpawnRadius = 0.06f,
                SpeedMin = 0.45f,
                SpeedMax = 1.1f,
                Acceleration = new Vector2F(0f, 0.35f),
                Drag = 0.8f,
                SizeStartMin = 0.055f,
                SizeStartMax = 0.095f,
                SizeEndMin = 0.015f,
                SizeEndMax = 0.02f,
                Stretch = 2.1f,
                LifeMin = 0.45f,
                LifeMax = 0.9f,
                StartColor = new Color(255, 220, 140, 255),
                EndColor = new Color(228, 78, 28, 0)
            };
            _spark = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 140f,
                SpeedMin = 0.75f,
                SpeedMax = 2.1f,
                Acceleration = new Vector2F(0f, -4.2f),
                Drag = 0.45f,
                SizeStartMin = 0.055f,
                SizeStartMax = 0.105f,
                SizeEndMin = 0.015f,
                SizeEndMax = 0.022f,
                Stretch = 2.15f,
                LifeMin = 0.24f,
                LifeMax = 0.5f,
                StartColor = new Color(255, 236, 178, 255),
                EndColor = new Color(230, 112, 38, 0)
            };
            _debris = new ParticleEmitter
            {
                Shape = ParticleShape.Debris,
                DirectionDegrees = 90f,
                SpreadDegrees = 105f,
                SpeedMin = 0.65f,
                SpeedMax = 2.1f,
                Acceleration = new Vector2F(0f, -5.4f),
                Drag = 0.35f,
                SizeStartMin = 0.07f,
                SizeStartMax = 0.14f,
                SizeEndMin = 0.04f,
                SizeEndMax = 0.07f,
                Stretch = 1.3f,
                LifeMin = 0.55f,
                LifeMax = 1.05f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -420f,
                AngularVelocityMax = 420f,
                StartColor = new Color(136, 128, 116, 255),
                EndColor = new Color(104, 98, 88, 215)
            };
            _woodChip = new ParticleEmitter
            {
                Shape = ParticleShape.Debris,
                DirectionDegrees = 90f,
                SpreadDegrees = 120f,
                SpeedMin = 0.7f,
                SpeedMax = 1.85f,
                Acceleration = new Vector2F(0f, -4.7f),
                Drag = 0.5f,
                SizeStartMin = 0.065f,
                SizeStartMax = 0.12f,
                SizeEndMin = 0.045f,
                SizeEndMax = 0.075f,
                Stretch = 1.25f,
                LifeMin = 0.42f,
                LifeMax = 0.8f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -380f,
                AngularVelocityMax = 380f,
                StartColor = new Color(180, 138, 86, 255),
                EndColor = new Color(128, 94, 58, 210)
            };
            _goldSpark = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 150f,
                SpawnRadius = 0.06f,
                SpeedMin = 0.55f,
                SpeedMax = 1.6f,
                Acceleration = new Vector2F(0f, -3.8f),
                Drag = 0.5f,
                SizeStartMin = 0.055f,
                SizeStartMax = 0.1f,
                SizeEndMin = 0.015f,
                SizeEndMax = 0.022f,
                Stretch = 2.2f,
                LifeMin = 0.3f,
                LifeMax = 0.62f,
                StartColor = new Color(255, 232, 138, 255),
                EndColor = new Color(232, 164, 44, 0)
            };
            _leaf = new ParticleEmitter
            {
                Shape = ParticleShape.Debris,
                DirectionDegrees = 90f,
                SpreadDegrees = 170f,
                SpeedMin = 0.1f,
                SpeedMax = 0.56f,
                Acceleration = new Vector2F(0f, -0.75f),
                Drag = 1.35f,
                SizeStartMin = 0.075f,
                SizeStartMax = 0.125f,
                SizeEndMin = 0.055f,
                SizeEndMax = 0.09f,
                Stretch = 0.85f,
                LifeMin = 1.0f,
                LifeMax = 1.9f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -170f,
                AngularVelocityMax = 170f,
                StartColor = new Color(92, 138, 70, 240),
                EndColor = new Color(132, 118, 64, 0)
            };
            _blood = new ParticleEmitter
            {
                Shape = ParticleShape.Soft,
                DirectionDegrees = 90f,
                SpreadDegrees = 150f,
                SpeedMin = 0.25f,
                SpeedMax = 1.05f,
                Acceleration = new Vector2F(0f, -4.6f),
                Drag = 1.1f,
                SizeStartMin = 0.05f,
                SizeStartMax = 0.1f,
                SizeEndMin = 0.16f,
                SizeEndMax = 0.24f,
                LifeMin = 0.28f,
                LifeMax = 0.55f,
                StartColor = new Color(134, 35, 28, 195),
                EndColor = new Color(82, 22, 18, 0)
            };
            _heal = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 80f,
                SpawnRadius = 0.18f,
                SpeedMin = 0.12f,
                SpeedMax = 0.55f,
                Acceleration = new Vector2F(0f, 0.45f),
                Drag = 1.4f,
                SizeStartMin = 0.065f,
                SizeStartMax = 0.12f,
                SizeEndMin = 0.02f,
                SizeEndMax = 0.03f,
                Stretch = 1.7f,
                LifeMin = 0.6f,
                LifeMax = 1.1f,
                StartColor = new Color(152, 238, 156, 235),
                EndColor = new Color(214, 255, 198, 0)
            };
            _poison = new ParticleEmitter
            {
                Shape = ParticleShape.Smoke,
                DirectionDegrees = 90f,
                SpreadDegrees = 120f,
                SpawnRadius = 0.14f,
                SpeedMin = 0.1f,
                SpeedMax = 0.4f,
                Acceleration = new Vector2F(0f, 0.22f),
                Drag = 1.4f,
                SizeStartMin = 0.08f,
                SizeStartMax = 0.14f,
                SizeEndMin = 0.3f,
                SizeEndMax = 0.46f,
                LifeMin = 0.55f,
                LifeMax = 1.0f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -30f,
                AngularVelocityMax = 30f,
                StartColor = new Color(112, 180, 72, 170),
                EndColor = new Color(68, 116, 48, 0)
            };
            _stun = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 360f,
                SpawnRadius = 0.18f,
                SpeedMin = 0.12f,
                SpeedMax = 0.42f,
                Acceleration = new Vector2F(0f, 0.2f),
                Drag = 1.6f,
                SizeStartMin = 0.055f,
                SizeStartMax = 0.095f,
                SizeEndMin = 0.015f,
                SizeEndMax = 0.02f,
                Stretch = 1.5f,
                LifeMin = 0.35f,
                LifeMax = 0.65f,
                StartColor = new Color(228, 234, 242, 235),
                EndColor = new Color(168, 194, 224, 0)
            };
            _buff = new ParticleEmitter
            {
                Shape = ParticleShape.Spark,
                DirectionDegrees = 90f,
                SpreadDegrees = 360f,
                SpawnRadius = 0.24f,
                SpeedMin = 0.18f,
                SpeedMax = 0.62f,
                Acceleration = new Vector2F(0f, 0.5f),
                Drag = 1.3f,
                SizeStartMin = 0.06f,
                SizeStartMax = 0.11f,
                SizeEndMin = 0.018f,
                SizeEndMax = 0.026f,
                Stretch = 1.8f,
                LifeMin = 0.55f,
                LifeMax = 1.0f,
                StartColor = new Color(255, 224, 134, 235),
                EndColor = new Color(255, 176, 74, 0)
            };
            _waterSplash = new ParticleEmitter
            {
                Shape = ParticleShape.Soft,
                DirectionDegrees = 90f,
                SpreadDegrees = 110f,
                SpeedMin = 0.5f,
                SpeedMax = 1.45f,
                Acceleration = new Vector2F(0f, -4.4f),
                Drag = 0.4f,
                SizeStartMin = 0.06f,
                SizeStartMax = 0.12f,
                SizeEndMin = 0.22f,
                SizeEndMax = 0.34f,
                LifeMin = 0.35f,
                LifeMax = 0.65f,
                StartColor = new Color(204, 234, 246, 190),
                EndColor = new Color(150, 202, 226, 0)
            };
            _trail = new ParticleEmitter
            {
                Shape = ParticleShape.Soft,
                SpreadDegrees = 360f,
                SpeedMin = 0.02f,
                SpeedMax = 0.12f,
                Drag = 2.0f,
                SizeStartMin = 0.04f,
                SizeStartMax = 0.08f,
                SizeEndMin = 0.16f,
                SizeEndMax = 0.24f,
                LifeMin = 0.16f,
                LifeMax = 0.3f,
                StartColor = new Color(238, 228, 202, 130),
                EndColor = new Color(216, 206, 184, 0)
            };
        }

        /// <summary>Total particles ever emitted since the last bind/clear.</summary>
        public int EmittedCount => _system.EmittedCount;

        /// <summary>Number of currently live particles.</summary>
        public int ActiveCount => _system.Count;

        /// <summary>World map height used to convert simulation Y-down to engine Y-up.</summary>
        public float MapHeight => _mapHeight;

        /// <summary>Underlying particle simulation (diagnostics and tests).</summary>
        public ParticleSystem System => _system;

        /// <summary>
        ///     Applies the live particle style: emission density, size/lifetime/speed scales, opacity
        ///     and active budget. Values are clamped and affect future emissions without clearing
        ///     particles already alive.
        /// </summary>
        /// <param name="density">Emission multiplier in [0, 4] (1 = authored counts).</param>
        /// <param name="size">Diameter multiplier in [0.1, 4] (1 = authored sizes).</param>
        /// <param name="lifetime">Lifetime multiplier in [0.1, 4] (1 = authored lifetimes).</param>
        /// <param name="speed">Initial speed multiplier in [0.1, 4] (1 = authored speeds).</param>
        /// <param name="opacity">Alpha multiplier in [0.05, 2] (1 = authored alpha).</param>
        /// <param name="budget">Active particle budget in [1, capacity].</param>
        public void SetStyle(float density, float size, float lifetime, float speed, float opacity, int budget)
        {
            _system.Density = Math.Clamp(density, 0f, 4f);
            _system.SizeScale = Math.Clamp(size, 0.1f, 4f);
            _system.LifeScale = Math.Clamp(lifetime, 0.1f, 4f);
            _system.SpeedScale = Math.Clamp(speed, 0.1f, 4f);
            _system.OpacityScale = Math.Clamp(opacity, 0.05f, 2f);
            _system.ActiveLimit = Math.Clamp(budget, 1, _system.Capacity);
        }

        /// <summary>Sets the map height and clears live particles for a new battle.</summary>
        /// <param name="mapHeight">Map height in tiles.</param>
        public void Bind(float mapHeight)
        {
            _mapHeight = mapHeight;
            _system.Clear();
        }

        /// <summary>Sets the simulation wind converted to engine coordinates.</summary>
        /// <param name="windX">Simulation wind X.</param>
        /// <param name="windY">Simulation wind Y (downwards positive).</param>
        public void SetWind(float windX, float windY)
        {
            _windX = windX;
            _windY = -windY;
            _smoke.Acceleration = new Vector2F(_windX * 0.22f, 0.38f + _windY * 0.05f);
            _ember.Acceleration = new Vector2F(_windX * 0.34f, 0.35f + _windY * 0.12f);
            _leaf.Acceleration = new Vector2F(_windX * 0.4f, -0.75f + _windY * 0.08f);
        }

        /// <summary>Clears live particles.</summary>
        public void Clear() => _system.Clear();

        /// <summary>Advances particle simulation.</summary>
        /// <param name="dt">Real frame delta in seconds.</param>
        public void Update(float dt) => _system.Update(dt);

        /// <summary>Queues snapshots of every live particle into the world effects batch.</summary>
        /// <param name="batch">Effects batch.</param>
        /// <returns>Number of particles queued.</returns>
        public int Queue(WorldEffectsBatch batch) => batch == null ? 0 : batch.AddParticles(_system);

        /// <summary>Footstep or wake particles while a unit moves.</summary>
        /// <param name="sim">Simulation position.</param>
        /// <param name="naval">True for ships on water.</param>
        /// <param name="heavy">True for heavy units or heroes.</param>
        public void EmitFootstep(Vector2 sim, bool naval, bool heavy = false)
        {
            if (naval)
            {
                _shipWake.Position = ToEngine(sim, -0.05f);
                _shipWake.Count = heavy ? 2 : 1;
                _system.Emit(_shipWake);
                return;
            }

            _footDust.Position = ToEngine(sim, 0.08f);
            _footDust.Count = heavy ? 2 : 1;
            _system.Emit(_footDust);
        }

        /// <summary>Small dust puff when a unit or structure appears.</summary>
        /// <param name="sim">Simulation position.</param>
        /// <param name="count">Particle count.</param>
        public void EmitDust(Vector2 sim, int count = 4)
        {
            _dust.Position = ToEngine(sim, 0.08f);
            _dust.Count = Math.Max(1, count);
            _system.Emit(_dust);
        }

        /// <summary>Wood chips, falling leaves or golden sparks while workers gather.</summary>
        /// <param name="sim">Tool impact position.</param>
        /// <param name="gold">True when mining gold.</param>
        /// <param name="tree">True when chopping a tree (adds leaves).</param>
        public void EmitGather(Vector2 sim, bool gold, bool tree)
        {
            if (gold)
            {
                _goldSpark.Position = ToEngine(sim, 0.2f);
                _goldSpark.Count = 6;
                _system.Emit(_goldSpark);
                EmitDust(sim, 1);
                return;
            }

            _woodChip.Position = ToEngine(sim, 0.18f);
            _woodChip.Count = 4;
            _system.Emit(_woodChip);
            if (tree)
            {
                _leaf.Position = ToEngine(sim, 0.42f);
                _leaf.Count = 2;
                _system.Emit(_leaf);
            }
        }

        /// <summary>Dust and chips for hammering, hoeing or construction work.</summary>
        /// <param name="sim">Work position.</param>
        /// <param name="count">Dust count.</param>
        public void EmitWorkDust(Vector2 sim, int count = 2)
        {
            EmitDust(sim, count);
        }

        /// <summary>Weapon or siege impact on a unit or building.</summary>
        /// <param name="sim">Impact position.</param>
        /// <param name="damageType">Damage type (slash, pierce, blunt, fire).</param>
        /// <param name="targetBuilding">True when the target is a building.</param>
        /// <param name="heavy">True for rams, siege engines and large beasts.</param>
        public void EmitMeleeImpact(Vector2 sim, string damageType, bool targetBuilding, bool heavy = false)
        {
            Vector2F engine = ToEngine(sim, 0.22f);
            if (targetBuilding)
            {
                _debris.Position = engine;
                _debris.Count = heavy ? 9 : 4;
                _debris.StartColor = new Color(150, 138, 118, 255);
                _debris.EndColor = new Color(112, 104, 92, 215);
                _system.Emit(_debris);
                _dust.Position = engine;
                _dust.Count = heavy ? 7 : 3;
                _system.Emit(_dust);
                if (damageType != "blunt")
                {
                    _spark.Position = engine;
                    _spark.Count = heavy ? 6 : 3;
                    _system.Emit(_spark);
                }

                EmitRing(sim, new Color(206, 188, 156, 190), new Color(176, 160, 136, 0),
                    heavy ? 0.35f : 0.22f, heavy ? 1.45f : 0.85f, heavy ? 0.42f : 0.28f);
                return;
            }

            _spark.Position = engine;
            _spark.Count = damageType == "slash" ? 7 : (heavy ? 8 : 4);
            _system.Emit(_spark);
            if (damageType == "blunt")
            {
                _debris.Position = engine;
                _debris.Count = 2;
                _debris.StartColor = new Color(118, 112, 102, 255);
                _debris.EndColor = new Color(90, 86, 78, 200);
                _system.Emit(_debris);
                _blood.Position = engine;
                _blood.Count = 5;
                _system.Emit(_blood);
            }
            else
            {
                _blood.Position = engine;
                _blood.Count = damageType == "slash" ? 4 : 3;
                _system.Emit(_blood);
            }

            EmitRing(sim, new Color(255, 238, 206, 200), new Color(230, 140, 104, 0),
                heavy ? 0.3f : 0.18f, heavy ? 1.25f : 0.72f, heavy ? 0.36f : 0.22f);
        }

        /// <summary>Arrow trail or impact sparks and dust.</summary>
        /// <param name="sim">Projectile position.</param>
        /// <param name="impact">True for impact (includes puffs), false for in-flight trail.</param>
        public void EmitArrow(Vector2 sim, bool impact)
        {
            if (!impact)
            {
                _trail.Position = ToEngine(sim, 0.35f);
                _trail.Count = 1;
                _system.Emit(_trail);
                return;
            }

            Vector2F engine = ToEngine(sim, 0.2f);
            _spark.Position = engine;
            _spark.Count = 3;
            _system.Emit(_spark);
            _blood.Position = engine;
            _blood.Count = 2;
            _system.Emit(_blood);
            _dust.Position = engine;
            _dust.Count = 2;
            _system.Emit(_dust);
            EmitRing(sim, new Color(255, 238, 206, 170), new Color(220, 190, 152, 0), 0.14f, 0.55f, 0.2f);
        }

        /// <summary>Fire torch trail with embers and a thin smoke wisp while in flight.</summary>
        /// <param name="sim">Projectile position.</param>
        public void EmitTorchTrail(Vector2 sim)
        {
            _ember.Position = ToEngine(sim, 0.34f);
            _ember.Count = 2;
            _system.Emit(_ember);
            _smoke.Position = ToEngine(sim, 0.38f);
            _smoke.Count = 1;
            _system.Emit(_smoke);
        }

        /// <summary>Fire torch impact with embers, sparks, smoke and a small flame burst.</summary>
        /// <param name="sim">Impact position.</param>
        public void EmitTorchImpact(Vector2 sim)
        {
            Vector2F engine = ToEngine(sim, 0.24f);
            _ember.Position = engine;
            _ember.Count = 8;
            _system.Emit(_ember);
            _spark.Position = engine;
            _spark.Count = 4;
            _system.Emit(_spark);
            _smoke.Position = ToEngine(sim, 0.32f);
            _smoke.Count = 2;
            _system.Emit(_smoke);
            EmitRing(sim, new Color(255, 190, 96, 200), new Color(228, 78, 28, 0), 0.25f, 1.25f, 0.35f);
        }

        /// <summary>Fire, stone or orb area impact on the ground.</summary>
        /// <param name="sim">Impact centre.</param>
        /// <param name="radius">Effect radius in tiles.</param>
        /// <param name="fire">True for fire/orb, false for stone and dust.</param>
        public void EmitAreaImpact(Vector2 sim, float radius, bool fire)
        {
            float size = MathF.Max(0.7f, radius);
            Vector2F engine = ToEngine(sim, 0.12f);
            _dust.Position = engine;
            _dust.Count = fire ? 6 : 12;
            _system.Emit(_dust);
            _debris.Position = engine;
            _debris.Count = fire ? 4 : 8;
            _debris.StartColor = new Color(136, 128, 116, 255);
            _debris.EndColor = new Color(104, 98, 88, 215);
            _system.Emit(_debris);
            _spark.Position = engine;
            _spark.Count = fire ? 10 : 5;
            _system.Emit(_spark);
            if (fire)
            {
                _smoke.Position = ToEngine(sim, 0.32f);
                _smoke.Count = 4;
                _system.Emit(_smoke);
                _ember.Position = ToEngine(sim, 0.18f);
                _ember.Count = 7;
                _system.Emit(_ember);
            }

            EmitRing(sim, new Color(255, 186, 96, 210), fire ? new Color(230, 92, 32, 0) : new Color(196, 180, 152, 0),
                size * 0.45f, size * 2.3f, 0.42f);
        }

        /// <summary>Dust and debris from a collapsed building.</summary>
        /// <param name="sim">Building centre.</param>
        /// <param name="width">Footprint width in tiles.</param>
        /// <param name="height">Footprint height in tiles.</param>
        public void EmitBuildingCollapse(Vector2 sim, int width, int height)
        {
            int footprint = Math.Max(width, height);
            _dust.Position = ToEngine(sim, 0.18f);
            _dust.Count = 12 + footprint * 3;
            _system.Emit(_dust);
            _smoke.Position = ToEngine(sim, 0.35f);
            _smoke.Count = 5 + footprint;
            _system.Emit(_smoke);
            _debris.Position = ToEngine(sim, 0.3f);
            _debris.Count = 8 + footprint * 2;
            _debris.StartColor = new Color(148, 132, 110, 255);
            _debris.EndColor = new Color(108, 100, 88, 215);
            _system.Emit(_debris);
            _spark.Position = ToEngine(sim, 0.25f);
            _spark.Count = 4 + footprint;
            _system.Emit(_spark);
            EmitRing(sim, new Color(206, 184, 148, 170), new Color(186, 172, 146, 0),
                0.55f + footprint * 0.25f, 1.8f + footprint * 0.65f, 0.55f);
        }

        /// <summary>Rising smoke and occasional embers from a damaged building.</summary>
        /// <param name="sim">Emission point near the roof.</param>
        /// <param name="fire">True when burning heavily (adds embers).</param>
        public void EmitBuildingDamage(Vector2 sim, bool fire)
        {
            _smoke.Position = ToEngine(sim, 0.12f);
            _smoke.Count = 1;
            _system.Emit(_smoke);
            if (!fire)
            {
                return;
            }

            _ember.Position = ToEngine(sim, 0.02f);
            _ember.Count = 1;
            _system.Emit(_ember);
            _dust.Position = ToEngine(sim, 0.12f);
            _dust.Count = 1;
            _system.Emit(_dust);
        }

        /// <summary>Particles for a unit death (dust, blood, water splashes or hero burst).</summary>
        /// <param name="sim">Death position.</param>
        /// <param name="naval">True when the unit died at sea.</param>
        /// <param name="hero">True for a hero death.</param>
        /// <param name="heavy">True for large beasts or siege engines.</param>
        public void EmitUnitDeath(Vector2 sim, bool naval, bool hero, bool heavy)
        {
            if (naval)
            {
                _waterSplash.Position = ToEngine(sim, 0.18f);
                _waterSplash.Count = heavy ? 12 : 7;
                _system.Emit(_waterSplash);
                EmitRing(sim, new Color(206, 236, 246, 190), new Color(160, 212, 232, 0),
                    0.35f, heavy ? 2.4f : 1.6f, 0.6f);
                return;
            }

            _blood.Position = ToEngine(sim, 0.2f);
            _blood.Count = heavy ? 8 : 4;
            _system.Emit(_blood);
            _dust.Position = ToEngine(sim, 0.16f);
            _dust.Count = heavy ? 6 : 3;
            _system.Emit(_dust);
            EmitRing(sim, new Color(216, 190, 160, 170), new Color(176, 150, 130, 0),
                heavy ? 0.3f : 0.18f, heavy ? 1.3f : 0.75f, heavy ? 0.42f : 0.28f);
            if (!hero)
            {
                return;
            }

            _buff.Position = ToEngine(sim, 0.28f);
            _buff.Count = 8;
            _system.Emit(_buff);
            EmitRing(sim, new Color(255, 218, 132, 210), new Color(232, 154, 48, 0), 0.4f, 2.2f, 0.7f);
        }

        /// <summary>Status application burst matching the visual palette of each effect.</summary>
        /// <param name="sim">Unit position.</param>
        /// <param name="kind">Applied status.</param>
        public void EmitStatus(Vector2 sim, StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Poison:
                    _poison.Position = ToEngine(sim, 0.22f);
                    _poison.Count = 5;
                    _system.Emit(_poison);
                    EmitRing(sim, new Color(154, 214, 112, 190), new Color(88, 150, 72, 0), 0.18f, 0.9f, 0.3f);
                    break;
                case StatusKind.Burn:
                    _ember.Position = ToEngine(sim, 0.24f);
                    _ember.Count = 6;
                    _system.Emit(_ember);
                    _smoke.Position = ToEngine(sim, 0.3f);
                    _smoke.Count = 2;
                    _system.Emit(_smoke);
                    EmitRing(sim, new Color(255, 184, 96, 190), new Color(224, 80, 30, 0), 0.2f, 1.0f, 0.32f);
                    break;
                case StatusKind.Blindness:
                    _stun.Position = ToEngine(sim, 0.46f);
                    _stun.Count = 6;
                    _system.Emit(_stun);
                    break;
                case StatusKind.ArmorBreak:
                    _debris.Position = ToEngine(sim, 0.28f);
                    _debris.Count = 5;
                    _debris.StartColor = new Color(168, 172, 178, 255);
                    _debris.EndColor = new Color(112, 116, 124, 180);
                    _system.Emit(_debris);
                    _spark.Position = ToEngine(sim, 0.28f);
                    _spark.Count = 4;
                    _system.Emit(_spark);
                    break;
                case StatusKind.Regen:
                    _heal.Position = ToEngine(sim, 0.2f);
                    _heal.Count = 5;
                    _system.Emit(_heal);
                    break;
                case StatusKind.DamageBuff:
                    _buff.Position = ToEngine(sim, 0.24f);
                    _buff.Count = 5;
                    _system.Emit(_buff);
                    break;
                case StatusKind.Slow:
                    _stun.Position = ToEngine(sim, 0.16f);
                    _stun.Count = 3;
                    _system.Emit(_stun);
                    break;
            }
        }

        /// <summary>Cast ring and themed motes for hero and support abilities.</summary>
        /// <param name="sim">Caster position.</param>
        /// <param name="effect">Ability effect id (heal, areaDamage, blindBurn, armorPoison, healSummon).</param>
        public void EmitAbility(Vector2 sim, string effect)
        {
            bool fire = effect == "areaDamage" || effect == "blindBurn";
            bool heal = effect == "heal" || effect == "healSummon";
            if (heal)
            {
                _heal.Position = ToEngine(sim, 0.2f);
                _heal.Count = 8;
                _system.Emit(_heal);
                EmitRing(sim, new Color(170, 246, 172, 210), new Color(224, 255, 208, 0), 0.35f, 1.9f, 0.7f);
                return;
            }

            if (effect == "armorPoison")
            {
                _poison.Position = ToEngine(sim, 0.22f);
                _poison.Count = 7;
                _system.Emit(_poison);
                _debris.Position = ToEngine(sim, 0.24f);
                _debris.Count = 4;
                _debris.StartColor = new Color(168, 172, 178, 255);
                _debris.EndColor = new Color(112, 116, 124, 180);
                _system.Emit(_debris);
                EmitRing(sim, new Color(160, 196, 124, 200), new Color(100, 146, 86, 0), 0.35f, 1.8f, 0.65f);
                return;
            }

            if (fire)
            {
                EmitAreaImpact(sim, 1.15f, true);
                return;
            }

            _buff.Position = ToEngine(sim, 0.25f);
            _buff.Count = 7;
            _system.Emit(_buff);
            EmitRing(sim, new Color(255, 222, 142, 210), new Color(240, 168, 62, 0), 0.35f, 1.9f, 0.65f);
        }

        /// <summary>Emits a single expanding procedural ring in simulation coordinates.</summary>
        /// <param name="sim">Ring centre.</param>
        /// <param name="start">Start color.</param>
        /// <param name="end">End color.</param>
        /// <param name="sizeStart">Starting diameter in tiles.</param>
        /// <param name="sizeEnd">Ending diameter in tiles.</param>
        /// <param name="life">Lifetime in seconds.</param>
        private void EmitRing(Vector2 sim, Color start, Color end, float sizeStart, float sizeEnd, float life)
        {
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = ToEngine(sim, 0.08f),
                Shape = ParticleShape.Ring,
                SpreadDegrees = 360f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = sizeStart,
                SizeStartMax = sizeStart,
                SizeEndMin = sizeEnd,
                SizeEndMax = sizeEnd,
                LifeMin = life,
                LifeMax = life,
                StartColor = start,
                EndColor = end
            };
            _system.Emit(ring);
        }

        /// <summary>
        /// Returns the engine using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="heightOffset">The height offset</param>
        /// <returns>The vector</returns>
        private Vector2F ToEngine(Vector2 sim, float heightOffset)
        {
            return new Vector2F(sim.X, _mapHeight - sim.Y + heightOffset);
        }
    }
}
