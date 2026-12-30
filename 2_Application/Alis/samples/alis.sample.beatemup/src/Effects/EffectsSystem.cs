// --------------------------------------------------------------------------
//  File:EffectsSystem.cs
//  Alis: NEON RAMPAGE - particle effects and floating combat text using ALIS ParticleSystem
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>Short-lived floating text in world coordinates.</summary>
    public sealed class FloatingTextEntry
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y (depth line).</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets height above the feet.</summary>
        public float Z { get; set; }

        /// <summary>Gets or sets text content.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets text color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets remaining lifetime.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets total lifetime.</summary>
        public float MaxLife { get; set; }

        /// <summary>Gets or sets text scale.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>Gets whether the text is still visible.</summary>
        public bool IsActive => Life > 0f;
    }

    /// <summary>
    ///     Reusable combat effects built on ALIS' deterministic <see cref="ParticleSystem" />
    ///     with emitters for impacts, dust, dash trails, debris, shockwaves and ambient steam.
    /// </summary>
    public sealed class EffectsSystem
    {
        /// <summary>
        /// The floating text entry
        /// </summary>
        private readonly List<FloatingTextEntry> _texts = new List<FloatingTextEntry>();

        /// <summary>Initializes the effects system with a bounded particle capacity.</summary>
        /// <param name="capacity">Maximum live particles.</param>
        public EffectsSystem(int capacity = BeatConfig.MaxParticles)
        {
            Particles = new ParticleSystem(capacity, 0xBEEFCAFEu);
            FloatingTexts = _texts;
        }

        /// <summary>Gets the underlying ALIS particle system.</summary>
        public ParticleSystem Particles { get; }

        /// <summary>Gets floating texts.</summary>
        public IReadOnlyList<FloatingTextEntry> FloatingTexts { get; }

        /// <summary>Gets live particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Clears particles and floating texts.</summary>
        public void Clear()
        {
            Particles.Clear();
            _texts.Clear();
        }

        /// <summary>Advances particles and floating texts.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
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

        /// <summary>Emits an impact burst of sparks and optional ring shockwave.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="z">World Z height.</param>
        /// <param name="facing">Direction of the hit (+1/-1).</param>
        /// <param name="power">Power scale (1 light, 2 heavy, 3 special).</param>
        /// <param name="accent">Accent color.</param>
        public void EmitHitSpark(float x, float y, float z, int facing, float power, Color accent)
        {
            int count = 7 + (int) (power * 5f);
            ParticleEmitter spark = new ParticleEmitter
            {
                Count = count,
                Position = new Vector2F(x, y - z - 70f),
                SpawnRadius = 7f,
                DirectionDegrees = facing >= 0 ? 20f : 160f,
                SpreadDegrees = 95f,
                SpeedMin = 120f * power,
                SpeedMax = 380f * power,
                Acceleration = new Vector2F(0f, 620f),
                Drag = 2.4f,
                SizeStartMin = 4f,
                SizeStartMax = 8f * power,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                Stretch = 2.2f,
                LifeMin = 0.14f,
                LifeMax = 0.32f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -400f,
                AngularVelocityMax = 400f,
                StartColor = new Color(255, 248, 220, 255),
                EndColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(spark);

            ParticleEmitter flash = new ParticleEmitter
            {
                Count = 2 + (int) power,
                Position = new Vector2F(x + facing * 24f, y - z - 76f),
                SpawnRadius = 5f,
                SpreadDegrees = 360f,
                SpeedMin = 15f * power,
                SpeedMax = 80f * power,
                Drag = 3f,
                SizeStartMin = 8f * power,
                SizeStartMax = 16f * power,
                SizeEndMin = 2f,
                SizeEndMax = 4f,
                LifeMin = 0.08f,
                LifeMax = 0.16f,
                StartColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 230),
                EndColor = new Color(255, 255, 255, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(flash);

            if (power >= 1.9f)
            {
                ParticleEmitter ring = new ParticleEmitter
                {
                    Count = 1,
                    Position = new Vector2F(x + facing * 18f, y - z - 78f),
                    SpawnRadius = 0f,
                    SpeedMin = 0f,
                    SpeedMax = 0f,
                    SizeStartMin = 18f,
                    SizeStartMax = 18f,
                    SizeEndMin = 86f * power,
                    SizeEndMax = 86f * power,
                    LifeMin = 0.22f,
                    LifeMax = 0.22f,
                    StartColor = new Color(255, 246, 200, 220),
                    EndColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 0),
                    Shape = ParticleShape.Ring
                };
                Particles.Emit(ring);
            }
        }

        /// <summary>Emits a footstep or landing dust puff.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="amount">Dust multiplier.</param>
        public void EmitDust(float x, float y, float amount = 1f)
        {
            ParticleEmitter dust = new ParticleEmitter
            {
                Count = Math.Max(2, (int) (5f * amount)),
                Position = new Vector2F(x, y - 4f),
                SpawnRadius = 10f,
                DirectionDegrees = -90f,
                SpreadDegrees = 130f,
                SpeedMin = 18f * amount,
                SpeedMax = 80f * amount,
                Acceleration = new Vector2F(0f, 120f),
                Drag = 2.8f,
                SizeStartMin = 5f,
                SizeStartMax = 12f * amount,
                SizeEndMin = 2f,
                SizeEndMax = 4f,
                LifeMin = 0.25f,
                LifeMax = 0.5f,
                StartColor = new Color(210, 214, 224, 160),
                EndColor = new Color(150, 160, 176, 0),
                Shape = ParticleShape.Smoke
            };
            Particles.Emit(dust);
        }

        /// <summary>Emits trailing particles behind a dash.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="facing">Facing direction.</param>
        /// <param name="tint">Trail color.</param>
        public void EmitDashTrail(float x, float y, int facing, Color tint)
        {
            ParticleEmitter trail = new ParticleEmitter
            {
                Count = 4,
                Position = new Vector2F(x - facing * 12f, y - 62f),
                SpawnRadius = 16f,
                DirectionDegrees = facing >= 0 ? 180f : 0f,
                SpreadDegrees = 50f,
                SpeedMin = 120f,
                SpeedMax = 300f,
                Drag = 3f,
                SizeStartMin = 5f,
                SizeStartMax = 11f,
                SizeEndMin = 1f,
                SizeEndMax = 3f,
                Stretch = 2.2f,
                LifeMin = 0.12f,
                LifeMax = 0.24f,
                StartColor = new Color((int) tint.R, (int) tint.G, (int) tint.B, 200),
                EndColor = new Color((int) tint.R, (int) tint.G, (int) tint.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(trail);
        }

        /// <summary>Emits broken prop debris with gravity and rotation.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Main debris color.</param>
        /// <param name="amount">Debris multiplier.</param>
        public void EmitDebris(float x, float y, Color color, float amount = 1f)
        {
            ParticleEmitter debris = new ParticleEmitter
            {
                Count = Math.Max(6, (int) (15f * amount)),
                Position = new Vector2F(x, y - 24f),
                SpawnRadius = 16f,
                SpreadDegrees = 360f,
                SpeedMin = 110f,
                SpeedMax = 360f,
                Acceleration = new Vector2F(0f, 920f),
                Drag = 1.3f,
                SizeStartMin = 4f,
                SizeStartMax = 11f,
                SizeEndMin = 3f,
                SizeEndMax = 7f,
                Stretch = 1.2f,
                LifeMin = 0.42f,
                LifeMax = 0.85f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -320f,
                AngularVelocityMax = 320f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 255),
                EndColor = new Color(40, 34, 30, 0),
                Shape = ParticleShape.Debris
            };
            Particles.Emit(debris);
            EmitDust(x, y, 1.4f);
        }

        /// <summary>Emits a large expanding shockwave ring plus sparks.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="radius">Final radius.</param>
        /// <param name="color">Accent color.</param>
        public void EmitShockwave(float x, float y, float radius, Color color)
        {
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 3,
                Position = new Vector2F(x, y - 20f),
                SpawnRadius = 12f,
                SpeedMin = 0f,
                SpeedMax = 10f,
                SizeStartMin = 24f,
                SizeStartMax = 36f,
                SizeEndMin = radius * 1.6f,
                SizeEndMax = radius * 2f,
                LifeMin = 0.32f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 232, 180, 220),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            EmitDust(x, y, 2.2f);
        }

        /// <summary>Emits subtle ambient steam or neon motes at a scene emitter.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Tint color.</param>
        /// <param name="angle">Direction in degrees.</param>
        public void EmitAmbient(float x, float y, Color color, float angle = -90f)
        {
            ParticleEmitter ambient = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 6f,
                DirectionDegrees = angle,
                SpreadDegrees = 24f,
                SpeedMin = 12f,
                SpeedMax = 34f,
                Drag = 0.4f,
                SizeStartMin = 8f,
                SizeStartMax = 18f,
                SizeEndMin = 18f,
                SizeEndMax = 38f,
                LifeMin = 1.2f,
                LifeMax = 2.2f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 90),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Smoke
            };
            Particles.Emit(ambient);
        }

        /// <summary>Adds a floating text popup.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="z">Height above feet.</param>
        /// <param name="text">Text content.</param>
        /// <param name="color">Text color.</param>
        /// <param name="scale">Text scale.</param>
        /// <param name="life">Lifetime in seconds.</param>
        public void AddFloatingText(float x, float y, float z, string text, Color color, float scale = 1f, float life = 0.65f)
        {
            _texts.Add(new FloatingTextEntry
            {
                X = x,
                Y = y,
                Z = z,
                Text = text ?? string.Empty,
                Color = color,
                Life = life,
                MaxLife = life,
                Scale = scale
            });
        }
    }
}
