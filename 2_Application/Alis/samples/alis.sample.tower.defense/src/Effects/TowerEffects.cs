// --------------------------------------------------------------------------
//  File:TowerEffects.cs
//  Alis: Tower Defense - Last Bastion - particles and floating text on ALIS ParticleSystem
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Short-lived floating combat text in world coordinates.</summary>
    public sealed class TowerFloatingText
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets text content.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets text color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets remaining lifetime seconds.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets total lifetime seconds.</summary>
        public float MaxLife { get; set; }

        /// <summary>Gets or sets text scale.</summary>
        public float Scale { get; set; } = 0.7f;
    }

    /// <summary>
    ///     Reusable visual effects facade built on ALIS' deterministic <see cref="ParticleSystem" />.
    ///     Covers explosions, arrow/magic/ice impacts, chain lightning sparks, enemy deaths, tower
    ///     build/upgrade/sell dust, fortress hits, curses and ambient water/torch/firefly motes.
    /// </summary>
    public sealed class TowerEffects
    {
        /// <summary>
        /// The tower floating text
        /// </summary>
        private readonly List<TowerFloatingText> _texts = new List<TowerFloatingText>();
        /// <summary>
        /// The spark emitter
        /// </summary>
        private ParticleEmitter _sparkEmitter;
        /// <summary>
        /// The dust emitter
        /// </summary>
        private ParticleEmitter _dustEmitter;
        /// <summary>
        /// The smoke emitter
        /// </summary>
        private ParticleEmitter _smokeEmitter;
        /// <summary>
        /// The mote emitter
        /// </summary>
        private ParticleEmitter _moteEmitter;

        /// <summary>Initializes the particle system with bounded capacity.</summary>
        public TowerEffects(int capacity = TowerConfig.ParticleCapacity)
        {
            Particles = new ParticleSystem(capacity, 0x7A57B057u);
            CreateReusableEmitters();
        }

        /// <summary>Gets the underlying ALIS particle system.</summary>
        public ParticleSystem Particles { get; }

        /// <summary>Gets active floating texts.</summary>
        public IReadOnlyList<TowerFloatingText> FloatingTexts => _texts;

        /// <summary>Gets live particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Clears particles and floating texts.</summary>
        public void Clear()
        {
            Particles.Clear();
            _texts.Clear();
        }

        /// <summary>Advances particles and floating texts by the gameplay-scaled delta time.</summary>
        /// <param name="deltaTime">Scaled seconds.</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Particles.Update(deltaTime);
            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                _texts[i].Life -= deltaTime;
                if (_texts[i].Life <= 0f)
                {
                    _texts.RemoveAt(i);
                }
            }
        }

        /// <summary>Emits a compact impact spark burst (arrows, physical hits).</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="angleDegrees">Impact direction.</param>
        /// <param name="color">Accent color.</param>
        /// <param name="power">Power scale.</param>
        public void ImpactSpark(float x, float y, float angleDegrees, Color color, float power = 1f)
        {
            _sparkEmitter.Count = Math.Max(3, (int) (4f * power));
            _sparkEmitter.Position = new Vector2F(x, y);
            _sparkEmitter.SpawnRadius = 2.5f;
            _sparkEmitter.DirectionDegrees = angleDegrees;
            _sparkEmitter.SpreadDegrees = 120f;
            _sparkEmitter.SpeedMin = 35f * power;
            _sparkEmitter.SpeedMax = 120f * power;
            _sparkEmitter.Acceleration = new Vector2F(0f, 240f);
            _sparkEmitter.Drag = 2.4f;
            _sparkEmitter.SizeStartMin = 1.5f;
            _sparkEmitter.SizeStartMax = 3.2f * power;
            _sparkEmitter.SizeEndMin = 0.8f;
            _sparkEmitter.SizeEndMax = 1.2f;
            _sparkEmitter.Stretch = 2.1f;
            _sparkEmitter.LifeMin = 0.12f;
            _sparkEmitter.LifeMax = 0.26f;
            _sparkEmitter.StartColor = new Color(255, 248, 220, 255);
            _sparkEmitter.EndColor = WithAlpha(color, 0);
            _sparkEmitter.Shape = ParticleShape.Spark;
            Particles.Emit(_sparkEmitter);
            if (power >= 1.1f)
            {
                ParticleEmitter ring = new ParticleEmitter
                {
                    Count = 1,
                    Position = new Vector2F(x, y),
                    SpawnRadius = 0f,
                    SpeedMin = 0f,
                    SpeedMax = 0f,
                    SizeStartMin = 7f,
                    SizeStartMax = 7f,
                    SizeEndMin = 26f + 14f * power,
                    SizeEndMax = 26f + 14f * power,
                    LifeMin = 0.22f,
                    LifeMax = 0.22f,
                    StartColor = new Color(255, 244, 210, 220),
                    EndColor = WithAlpha(color, 0),
                    Shape = ParticleShape.Ring
                };
                Particles.Emit(ring);
            }
        }

        /// <summary>Emits a muzzle flash at a tower's firing point.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="angleDegrees">Shot angle.</param>
        /// <param name="color">Tower accent.</param>
        public void MuzzleFlash(float x, float y, float angleDegrees, Color color)
        {
            ParticleEmitter flash = new ParticleEmitter
            {
                Count = 4,
                Position = new Vector2F(x, y),
                SpawnRadius = 2f,
                DirectionDegrees = angleDegrees,
                SpreadDegrees = 70f,
                SpeedMin = 18f,
                SpeedMax = 58f,
                Drag = 3f,
                SizeStartMin = 2.6f,
                SizeStartMax = 5.4f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.5f,
                LifeMin = 0.08f,
                LifeMax = 0.17f,
                StartColor = new Color(255, 244, 200, 255),
                EndColor = WithAlpha(color, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(flash);
        }

        /// <summary>Emits an explosion with fire, smoke and expanding ring.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="radius">Splash radius for ring scale.</param>
        public void Explosion(float x, float y, float radius)
        {
            ParticleEmitter fire = new ParticleEmitter
            {
                Count = 16,
                Position = new Vector2F(x, y),
                SpawnRadius = Math.Max(4f, radius * 0.22f),
                SpreadDegrees = 360f,
                SpeedMin = 35f,
                SpeedMax = 150f,
                Acceleration = new Vector2F(0f, -40f),
                Drag = 2.8f,
                SizeStartMin = 4f,
                SizeStartMax = 10f,
                SizeEndMin = 1f,
                SizeEndMax = 3f,
                LifeMin = 0.2f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 228, 130, 255),
                EndColor = new Color(238, 82, 42, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(fire);
            ParticleEmitter smoke = new ParticleEmitter
            {
                Count = 9,
                Position = new Vector2F(x, y - 2f),
                SpawnRadius = radius * 0.3f,
                SpreadDegrees = 360f,
                SpeedMin = 8f,
                SpeedMax = 40f,
                Acceleration = new Vector2F(0f, -18f),
                Drag = 1.4f,
                SizeStartMin = 5f,
                SizeStartMax = 11f,
                SizeEndMin = 3f,
                SizeEndMax = 7f,
                LifeMin = 0.35f,
                LifeMax = 0.75f,
                StartColor = new Color(94, 84, 84, 170),
                EndColor = new Color(52, 48, 56, 0),
                Shape = ParticleShape.Smoke
            };
            Particles.Emit(smoke);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = Math.Max(8f, radius * 0.5f),
                SizeStartMax = Math.Max(8f, radius * 0.5f),
                SizeEndMin = radius * 2.3f,
                SizeEndMax = radius * 2.3f,
                LifeMin = 0.24f,
                LifeMax = 0.24f,
                StartColor = new Color(255, 232, 170, 220),
                EndColor = new Color(242, 120, 64, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits a purple/blue arcane burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void MagicBurst(float x, float y)
        {
            ParticleEmitter burst = new ParticleEmitter
            {
                Count = 8,
                Position = new Vector2F(x, y),
                SpawnRadius = 3f,
                SpreadDegrees = 360f,
                SpeedMin = 24f,
                SpeedMax = 92f,
                Drag = 2.8f,
                SizeStartMin = 2.4f,
                SizeStartMax = 5.2f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.6f,
                LifeMin = 0.18f,
                LifeMax = 0.4f,
                StartColor = new Color(214, 178, 255, 255),
                EndColor = new Color(110, 116, 246, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(burst);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 4f,
                SizeStartMax = 4f,
                SizeEndMin = 22f,
                SizeEndMax = 22f,
                LifeMin = 0.2f,
                LifeMax = 0.2f,
                StartColor = new Color(190, 210, 255, 200),
                EndColor = new Color(160, 120, 255, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits cyan frost shards and a cold ring.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void IceBurst(float x, float y)
        {
            ParticleEmitter shards = new ParticleEmitter
            {
                Count = 7,
                Position = new Vector2F(x, y),
                SpawnRadius = 3f,
                SpreadDegrees = 360f,
                SpeedMin = 20f,
                SpeedMax = 75f,
                Drag = 3f,
                SizeStartMin = 2f,
                SizeStartMax = 4.4f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.4f,
                Stretch = 1.8f,
                LifeMin = 0.18f,
                LifeMax = 0.36f,
                StartColor = new Color(232, 250, 255, 255),
                EndColor = new Color(120, 206, 246, 0),
                Shape = ParticleShape.Debris
            };
            Particles.Emit(shards);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 3f,
                SizeStartMax = 3f,
                SizeEndMin = 17f,
                SizeEndMax = 17f,
                LifeMin = 0.2f,
                LifeMax = 0.2f,
                StartColor = new Color(204, 244, 255, 200),
                EndColor = new Color(110, 190, 244, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits chaotic electric sparks.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="count">Base count.</param>
        public void ElectricSparks(float x, float y, int count = 8)
        {
            ParticleEmitter sparks = new ParticleEmitter
            {
                Count = Math.Max(2, count),
                Position = new Vector2F(x, y),
                SpawnRadius = 4f,
                SpreadDegrees = 360f,
                SpeedMin = 55f,
                SpeedMax = 170f,
                Drag = 3.2f,
                SizeStartMin = 1.8f,
                SizeStartMax = 3.8f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.2f,
                Stretch = 2.8f,
                LifeMin = 0.1f,
                LifeMax = 0.24f,
                StartColor = new Color(255, 252, 206, 255),
                EndColor = new Color(246, 198, 76, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparks);
        }

        /// <summary>Emits an enemy death burst with a ring and debris.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Enemy accent.</param>
        /// <param name="scale">Size multiplier.</param>
        public void EnemyDeath(float x, float y, Color color, float scale = 1f)
        {
            ParticleEmitter debris = new ParticleEmitter
            {
                Count = Math.Max(4, (int) (9f * scale)),
                Position = new Vector2F(x, y),
                SpawnRadius = 4f * scale,
                SpreadDegrees = 360f,
                SpeedMin = 28f,
                SpeedMax = 120f * scale,
                Acceleration = new Vector2F(0f, 180f),
                Drag = 2.2f,
                SizeStartMin = 2f,
                SizeStartMax = 5f * scale,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.8f,
                LifeMin = 0.28f,
                LifeMax = 0.55f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -300f,
                AngularVelocityMax = 300f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 245),
                EndColor = new Color(30, 24, 36, 0),
                Shape = ParticleShape.Debris
            };
            Particles.Emit(debris);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 6f * scale,
                SizeStartMax = 6f * scale,
                SizeEndMin = 30f * scale,
                SizeEndMax = 30f * scale,
                LifeMin = 0.26f,
                LifeMax = 0.26f,
                StartColor = new Color(255, 236, 200, 200),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits construction dust when a tower is placed.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void BuildDust(float x, float y)
        {
            EmitDust(x, y + 3f, 8, 1.2f, new Color(214, 190, 146, 210));
            ParticleEmitter sparkle = new ParticleEmitter
            {
                Count = 5,
                Position = new Vector2F(x, y - 5f),
                SpawnRadius = 5f,
                SpreadDegrees = 360f,
                SpeedMin = 20f,
                SpeedMax = 60f,
                Drag = 2f,
                SizeStartMin = 2f,
                SizeStartMax = 4f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.2f,
                LifeMin = 0.22f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 236, 160, 230),
                EndColor = new Color(255, 210, 90, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparkle);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 6f,
                SizeStartMax = 6f,
                SizeEndMin = 30f,
                SizeEndMax = 30f,
                LifeMin = 0.26f,
                LifeMax = 0.26f,
                StartColor = new Color(255, 240, 170, 220),
                EndColor = new Color(255, 196, 72, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits golden upgrade rings and spiral sparks.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="level">New level.</param>
        public void UpgradePulse(float x, float y, int level)
        {
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(x, y),
                SpawnRadius = 2f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 10f,
                SizeStartMax = 14f,
                SizeEndMin = 34f + level * 4f,
                SizeEndMax = 40f + level * 4f,
                LifeMin = 0.34f,
                LifeMax = 0.42f,
                StartColor = new Color(255, 244, 180, 240),
                EndColor = new Color(246, 188, 62, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            ParticleEmitter sparks = new ParticleEmitter
            {
                Count = 10,
                Position = new Vector2F(x, y),
                SpawnRadius = 6f,
                SpreadDegrees = 360f,
                SpeedMin = 20f,
                SpeedMax = 78f,
                Acceleration = new Vector2F(0f, -34f),
                Drag = 1.8f,
                SizeStartMin = 2.2f,
                SizeStartMax = 4.6f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.2f,
                LifeMin = 0.28f,
                LifeMax = 0.6f,
                StartColor = new Color(255, 250, 200, 255),
                EndColor = new Color(255, 196, 72, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparks);
        }

        /// <summary>Emits dust and debris when a tower is sold.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void SellDust(float x, float y)
        {
            EmitDust(x, y + 3f, 10, 1.3f, new Color(202, 188, 168, 210));
            ParticleEmitter coins = new ParticleEmitter
            {
                Count = 6,
                Position = new Vector2F(x, y - 4f),
                SpawnRadius = 4f,
                SpreadDegrees = 360f,
                SpeedMin = 35f,
                SpeedMax = 85f,
                Acceleration = new Vector2F(0f, 140f),
                Drag = 1.5f,
                SizeStartMin = 2.4f,
                SizeStartMax = 4f,
                SizeEndMin = 0.8f,
                SizeEndMax = 1.2f,
                LifeMin = 0.24f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 232, 130, 255),
                EndColor = new Color(204, 140, 44, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(coins);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 6f,
                SizeStartMax = 6f,
                SizeEndMin = 26f,
                SizeEndMax = 26f,
                LifeMin = 0.22f,
                LifeMax = 0.22f,
                StartColor = new Color(255, 232, 150, 210),
                EndColor = new Color(204, 140, 44, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits red sparks and smoke when the fortress is hit.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="heavy">Whether the hit is heavy (boss/dark curse).</param>
        public void BaseHit(float x, float y, bool heavy)
        {
            ParticleEmitter sparks = new ParticleEmitter
            {
                Count = heavy ? 16 : 9,
                Position = new Vector2F(x, y),
                SpawnRadius = 16f,
                SpreadDegrees = 360f,
                SpeedMin = 30f,
                SpeedMax = heavy ? 150f : 95f,
                Acceleration = new Vector2F(0f, 180f),
                Drag = 2f,
                SizeStartMin = 2.5f,
                SizeStartMax = heavy ? 6f : 4f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                LifeMin = 0.22f,
                LifeMax = 0.5f,
                StartColor = new Color(255, 190, 150, 255),
                EndColor = new Color(214, 52, 62, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparks);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = heavy ? 14f : 8f,
                SizeStartMax = heavy ? 14f : 8f,
                SizeEndMin = heavy ? 84f : 44f,
                SizeEndMax = heavy ? 84f : 44f,
                LifeMin = heavy ? 0.34f : 0.24f,
                LifeMax = heavy ? 0.34f : 0.24f,
                StartColor = new Color(255, 190, 150, 225),
                EndColor = new Color(214, 52, 62, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            EmitSmoke(x - 6f, y - 8f, heavy ? 4 : 2, new Color(76, 68, 72, 180));
        }

        /// <summary>Emits dark violet magic around the fortress when cursed.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void CurseBurst(float x, float y)
        {
            ParticleEmitter curse = new ParticleEmitter
            {
                Count = 16,
                Position = new Vector2F(x, y),
                SpawnRadius = 26f,
                SpreadDegrees = 360f,
                SpeedMin = 12f,
                SpeedMax = 55f,
                Acceleration = new Vector2F(0f, -22f),
                Drag = 1.2f,
                SizeStartMin = 3f,
                SizeStartMax = 7f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                LifeMin = 0.45f,
                LifeMax = 0.95f,
                StartColor = new Color(206, 126, 255, 230),
                EndColor = new Color(84, 34, 128, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(curse);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 14f,
                SizeStartMax = 14f,
                SizeEndMin = 72f,
                SizeEndMax = 72f,
                LifeMin = 0.34f,
                LifeMax = 0.34f,
                StartColor = new Color(206, 126, 255, 210),
                EndColor = new Color(84, 34, 128, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits a boss roar shockwave and dust.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="radius">Shockwave radius.</param>
        public void StunShock(float x, float y, float radius)
        {
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(x, y),
                SpawnRadius = 4f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 16f,
                SizeStartMax = 22f,
                SizeEndMin = radius * 2.2f,
                SizeEndMax = radius * 2.4f,
                LifeMin = 0.32f,
                LifeMax = 0.42f,
                StartColor = new Color(255, 180, 150, 230),
                EndColor = new Color(214, 70, 90, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            EmitDust(x, y + 4f, 12, 2f, new Color(176, 158, 144, 200));
        }

        /// <summary>Emits a projectile trail puff.</summary>
        /// <param name="kind">Projectile kind.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void ProjectileTrail(ProjectileKind kind, float x, float y)
        {
            Color color;
            switch (kind)
            {
                case ProjectileKind.Arrow:
                    color = new Color(246, 226, 180, 190);
                    break;
                case ProjectileKind.Cannonball:
                    color = new Color(126, 122, 132, 170);
                    break;
                case ProjectileKind.IceShard:
                    color = new Color(158, 228, 250, 190);
                    break;
                default:
                    color = new Color(176, 156, 255, 190);
                    break;
            }

            _moteEmitter.Count = 1;
            _moteEmitter.Position = new Vector2F(x, y);
            _moteEmitter.SpawnRadius = 1.5f;
            _moteEmitter.Acceleration = new Vector2F(0f, 0f);
            _moteEmitter.SpeedMin = 2f;
            _moteEmitter.SpeedMax = 14f;
            _moteEmitter.Drag = 2.2f;
            _moteEmitter.SizeStartMin = kind == ProjectileKind.Cannonball ? 2.6f : 1.8f;
            _moteEmitter.SizeStartMax = kind == ProjectileKind.Cannonball ? 4.4f : 3.2f;
            _moteEmitter.SizeEndMin = 0.6f;
            _moteEmitter.SizeEndMax = 1f;
            _moteEmitter.LifeMin = 0.14f;
            _moteEmitter.LifeMax = 0.28f;
            _moteEmitter.StartColor = color;
            _moteEmitter.EndColor = WithAlpha(color, 0);
            _moteEmitter.Shape = kind == ProjectileKind.Cannonball ? ParticleShape.Smoke : ParticleShape.Soft;
            ParticleEmitter flash = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 2f,
                SizeStartMax = 2f,
                SizeEndMin = 10f,
                SizeEndMax = 10f,
                LifeMin = 0.14f,
                LifeMax = 0.14f,
                StartColor = new Color(255, 250, 214, 235),
                EndColor = new Color(246, 198, 76, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(flash);
        }

        /// <summary>Emits an ambient water sparkle.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void WaterSparkle(float x, float y)
        {
            _moteEmitter.Count = 1;
            _moteEmitter.Position = new Vector2F(x, y);
            _moteEmitter.SpawnRadius = 2f;
            _moteEmitter.SpeedMin = 2f;
            _moteEmitter.SpeedMax = 10f;
            _moteEmitter.Acceleration = new Vector2F(0f, -12f);
            _moteEmitter.Drag = 1.2f;
            _moteEmitter.SizeStartMin = 1.4f;
            _moteEmitter.SizeStartMax = 2.8f;
            _moteEmitter.SizeEndMin = 0.6f;
            _moteEmitter.SizeEndMax = 1f;
            _moteEmitter.LifeMin = 0.5f;
            _moteEmitter.LifeMax = 1.1f;
            _moteEmitter.StartColor = new Color(196, 242, 255, 190);
            _moteEmitter.EndColor = new Color(120, 200, 240, 0);
            _moteEmitter.Shape = ParticleShape.Soft;
            Particles.Emit(_moteEmitter);
        }

        /// <summary>Emits a torch ember or ambient firefly mote.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Mote color.</param>
        /// <param name="rise">Upward acceleration for embers.</param>
        public void AmbientMote(float x, float y, Color color, float rise = -18f)
        {
            _moteEmitter.Count = 1;
            _moteEmitter.Position = new Vector2F(x, y);
            _moteEmitter.SpawnRadius = 3f;
            _moteEmitter.SpeedMin = 4f;
            _moteEmitter.SpeedMax = 16f;
            _moteEmitter.Acceleration = new Vector2F(0f, rise);
            _moteEmitter.Drag = 0.8f;
            _moteEmitter.SizeStartMin = 1.6f;
            _moteEmitter.SizeStartMax = 3.2f;
            _moteEmitter.SizeEndMin = 0.6f;
            _moteEmitter.SizeEndMax = 1f;
            _moteEmitter.LifeMin = 0.55f;
            _moteEmitter.LifeMax = 1.3f;
            _moteEmitter.StartColor = color;
            _moteEmitter.EndColor = WithAlpha(color, 0);
            _moteEmitter.Shape = ParticleShape.Soft;
            Particles.Emit(_moteEmitter);
        }

        /// <summary>Adds floating combat text, enforcing a reasonable live limit.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="text">Text.</param>
        /// <param name="color">Color.</param>
        /// <param name="scale">Text scale.</param>
        /// <param name="life">Lifetime seconds.</param>
        public void FloatingText(float x, float y, string text, Color color, float scale = 0.7f, float life = 0.8f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (_texts.Count >= TowerConfig.MaxFloatingTexts)
            {
                _texts.RemoveAt(0);
            }

            _texts.Add(new TowerFloatingText
            {
                X = x,
                Y = y,
                Text = text,
                Color = color,
                Scale = scale,
                Life = life,
                MaxLife = life
            });
        }

        /// <summary>
        /// Emits the dust using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="scale">The scale</param>
        /// <param name="color">The color</param>
        private void EmitDust(float x, float y, int count, float scale, Color color)
        {
            _dustEmitter.Count = count;
            _dustEmitter.Position = new Vector2F(x, y);
            _dustEmitter.SpawnRadius = 5f * scale;
            _dustEmitter.SpeedMin = 8f * scale;
            _dustEmitter.SpeedMax = 46f * scale;
            _dustEmitter.Drag = 2.4f;
            _dustEmitter.SizeStartMin = 3f * scale;
            _dustEmitter.SizeStartMax = 6f * scale;
            _dustEmitter.SizeEndMin = 1f;
            _dustEmitter.SizeEndMax = 2.2f;
            _dustEmitter.LifeMin = 0.24f;
            _dustEmitter.LifeMax = 0.52f;
            _dustEmitter.StartColor = color;
            _dustEmitter.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _dustEmitter.Shape = ParticleShape.Smoke;
            Particles.Emit(_dustEmitter);
        }

        /// <summary>
        /// Emits the smoke using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        private void EmitSmoke(float x, float y, int count, Color color)
        {
            _smokeEmitter.Count = count;
            _smokeEmitter.Position = new Vector2F(x, y);
            _smokeEmitter.SpawnRadius = 4f;
            _smokeEmitter.SpeedMin = 4f;
            _smokeEmitter.SpeedMax = 22f;
            _smokeEmitter.Drag = 1f;
            _smokeEmitter.SizeStartMin = 4f;
            _smokeEmitter.SizeStartMax = 8f;
            _smokeEmitter.SizeEndMin = 2f;
            _smokeEmitter.SizeEndMax = 5f;
            _smokeEmitter.LifeMin = 0.5f;
            _smokeEmitter.LifeMax = 1.1f;
            _smokeEmitter.StartColor = color;
            _smokeEmitter.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _smokeEmitter.Shape = ParticleShape.Smoke;
            Particles.Emit(_smokeEmitter);
        }

        /// <summary>
        /// Creates the reusable emitters
        /// </summary>
        private void CreateReusableEmitters()
        {
            _sparkEmitter = new ParticleEmitter();
            _dustEmitter = new ParticleEmitter();
            _smokeEmitter = new ParticleEmitter();
            _moteEmitter = new ParticleEmitter();
            _dustEmitter.SpreadDegrees = 360f;
            _dustEmitter.Acceleration = new Vector2F(0f, -14f);
            _smokeEmitter.SpreadDegrees = 360f;
            _smokeEmitter.Acceleration = new Vector2F(0f, -16f);
            _moteEmitter.SpreadDegrees = 360f;
        }

        /// <summary>
        /// Adds the alpha using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color color, int alpha)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, Math.Max(0, Math.Min(255, alpha)));
        }
    }
}
