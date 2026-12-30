// --------------------------------------------------------------------------
//  File:RuinsEffects.cs
//  Alis: Ruins of Tartarus - particle bursts and floating combat text on ALIS ParticleSystem
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>Floating combat text in world coordinates.</summary>
    public sealed class RuinsFloatingText
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets text content.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets remaining lifetime.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets total lifetime.</summary>
        public float MaxLife { get; set; }

        /// <summary>Gets or sets text scale.</summary>
        public float Scale { get; set; } = 1f;
    }

    /// <summary>
    ///     Reusable gameplay effects facade built on ALIS' deterministic <see cref="ParticleSystem" />.
    ///     Emitters cover sword hits, dust, dash trails, magic bursts, enemy deaths, boss shockwaves,
    ///     portal swirls and ambient motes.
    /// </summary>
    public sealed class RuinsEffects
    {
        /// <summary>
        /// The ruins floating text
        /// </summary>
        private readonly List<RuinsFloatingText> _texts = new List<RuinsFloatingText>();

        /// <summary>Initializes the effects layer.</summary>
        public RuinsEffects()
        {
            Particles = new ParticleSystem(1100, 0x51A7F00Du);
        }

        /// <summary>Gets the underlying particle system.</summary>
        public ParticleSystem Particles { get; }

        /// <summary>Gets floating texts.</summary>
        public IReadOnlyList<RuinsFloatingText> FloatingTexts => _texts;

        /// <summary>Gets live particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Clears particles and texts.</summary>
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

        /// <summary>Emits a sword/hit spark burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="angleDegrees">Direction of the hit.</param>
        /// <param name="power">Power multiplier.</param>
        /// <param name="accent">Accent color.</param>
        public void HitSpark(float x, float y, float angleDegrees, float power, Color accent)
        {
            ParticleEmitter spark = new ParticleEmitter
            {
                Count = 6 + (int) (power * 5f),
                Position = new Vector2F(x, y),
                SpawnRadius = 7f,
                DirectionDegrees = angleDegrees,
                SpreadDegrees = 95f,
                SpeedMin = 100f * power,
                SpeedMax = 340f * power,
                Acceleration = new Vector2F(0f, 480f),
                Drag = 2.6f,
                SizeStartMin = 3f,
                SizeStartMax = 7f * power,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                Stretch = 2.2f,
                LifeMin = 0.14f,
                LifeMax = 0.3f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -360f,
                AngularVelocityMax = 360f,
                StartColor = new Color(255, 248, 220, 255),
                EndColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(spark);
            ParticleEmitter flash = new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(x, y),
                SpawnRadius = 3f,
                SpreadDegrees = 360f,
                SpeedMin = 10f,
                SpeedMax = 70f * power,
                Drag = 3f,
                SizeStartMin = 6f * power,
                SizeStartMax = 13f * power,
                SizeEndMin = 1f,
                SizeEndMax = 3f,
                LifeMin = 0.08f,
                LifeMax = 0.16f,
                StartColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 220),
                EndColor = new Color(255, 255, 255, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(flash);
            if (power >= 1.6f)
            {
                ParticleEmitter ring = new ParticleEmitter
                {
                    Count = 1,
                    Position = new Vector2F(x, y),
                    SpawnRadius = 0f,
                    SpeedMin = 0f,
                    SpeedMax = 0f,
                    SizeStartMin = 14f,
                    SizeStartMax = 14f,
                    SizeEndMin = 62f * power,
                    SizeEndMax = 62f * power,
                    LifeMin = 0.24f,
                    LifeMax = 0.24f,
                    StartColor = new Color(255, 246, 210, 220),
                    EndColor = new Color((int) accent.R, (int) accent.G, (int) accent.B, 0),
                    Shape = ParticleShape.Ring
                };
                Particles.Emit(ring);
            }
        }

        /// <summary>Emits a horizontal slash arc made of sparks.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="angleDegrees">Center angle.</param>
        /// <param name="spread">Arc spread.</param>
        /// <param name="color">Slash color.</param>
        public void SlashArc(float x, float y, float angleDegrees, float spread, Color color)
        {
            int count = 10;
            for (int i = 0; i < count; i++)
            {
                float a = (angleDegrees - spread * 0.5f + spread * i / (count - 1f)) * 0.01745329f;
                ParticleEmitter spark = new ParticleEmitter
                {
                    Count = 1,
                    Position = new Vector2F(x + (float) Math.Cos(a) * 42f, y + (float) Math.Sin(a) * 42f),
                    SpawnRadius = 4f,
                    DirectionDegrees = angleDegrees + 90f,
                    SpreadDegrees = 140f,
                    SpeedMin = 30f,
                    SpeedMax = 110f,
                    Drag = 3f,
                    SizeStartMin = 5f,
                    SizeStartMax = 9f,
                    SizeEndMin = 1f,
                    SizeEndMax = 2f,
                    Stretch = 2.6f,
                    LifeMin = 0.12f,
                    LifeMax = 0.24f,
                    StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 235),
                    EndColor = new Color(255, 255, 255, 0),
                    Shape = ParticleShape.Spark
                };
                Particles.Emit(spark);
            }

            ParticleEmitter core = new ParticleEmitter
            {
                Count = 3,
                Position = new Vector2F(x, y),
                SpawnRadius = 8f,
                SpreadDegrees = 360f,
                SpeedMin = 20f,
                SpeedMax = 70f,
                Drag = 3f,
                SizeStartMin = 6f,
                SizeStartMax = 12f,
                SizeEndMin = 1f,
                SizeEndMax = 3f,
                LifeMin = 0.1f,
                LifeMax = 0.18f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 210),
                EndColor = new Color(255, 255, 255, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(core);
        }

        /// <summary>Emits dust puffs.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="amount">Multiplier.</param>
        public void Dust(float x, float y, float amount = 1f)
        {
            ParticleEmitter dust = new ParticleEmitter
            {
                Count = Math.Max(2, (int) (5f * amount)),
                Position = new Vector2F(x, y + 6f),
                SpawnRadius = 10f,
                SpreadDegrees = 360f,
                SpeedMin = 14f * amount,
                SpeedMax = 60f * amount,
                Drag = 3f,
                SizeStartMin = 4f,
                SizeStartMax = 10f * amount,
                SizeEndMin = 1f,
                SizeEndMax = 3f,
                LifeMin = 0.24f,
                LifeMax = 0.48f,
                StartColor = new Color(202, 206, 214, 150),
                EndColor = new Color(130, 140, 154, 0),
                Shape = ParticleShape.Smoke
            };
            Particles.Emit(dust);
        }

        /// <summary>Emits a dash trail behind the player.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="dx">Direction X.</param>
        /// <param name="dy">Direction Y.</param>
        /// <param name="color">Trail color.</param>
        public void DashTrail(float x, float y, float dx, float dy, Color color)
        {
            float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI) + 180f;
            ParticleEmitter trail = new ParticleEmitter
            {
                Count = 4,
                Position = new Vector2F(x, y),
                SpawnRadius = 8f,
                DirectionDegrees = angle,
                SpreadDegrees = 55f,
                SpeedMin = 80f,
                SpeedMax = 240f,
                Drag = 3.2f,
                SizeStartMin = 4f,
                SizeStartMax = 10f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                Stretch = 2.4f,
                LifeMin = 0.14f,
                LifeMax = 0.26f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 200),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(trail);
        }

        /// <summary>Emits an enemy death burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Main color.</param>
        /// <param name="power">Burst power.</param>
        public void DeathBurst(float x, float y, Color color, float power = 1f)
        {
            ParticleEmitter debris = new ParticleEmitter
            {
                Count = Math.Max(5, (int) (12f * power)),
                Position = new Vector2F(x, y),
                SpawnRadius = 10f,
                SpreadDegrees = 360f,
                SpeedMin = 60f,
                SpeedMax = 280f * power,
                Acceleration = new Vector2F(0f, 360f),
                Drag = 2f,
                SizeStartMin = 3f,
                SizeStartMax = 9f * power,
                SizeEndMin = 1f,
                SizeEndMax = 4f,
                Stretch = 1.2f,
                LifeMin = 0.35f,
                LifeMax = 0.7f,
                RotationMin = 0f,
                RotationMax = 360f,
                AngularVelocityMin = -300f,
                AngularVelocityMax = 300f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 245),
                EndColor = new Color(30, 24, 30, 0),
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
                SizeStartMin = 12f,
                SizeStartMax = 12f,
                SizeEndMin = 72f * power,
                SizeEndMax = 72f * power,
                LifeMin = 0.3f,
                LifeMax = 0.3f,
                StartColor = new Color(255, 240, 210, 220),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            ParticleEmitter sparks = new ParticleEmitter
            {
                Count = Math.Max(4, (int) (8f * power)),
                Position = new Vector2F(x, y),
                SpawnRadius = 8f,
                SpreadDegrees = 360f,
                SpeedMin = 40f * power,
                SpeedMax = 180f * power,
                Acceleration = new Vector2F(0f, 260f),
                Drag = 2f,
                SizeStartMin = 2f,
                SizeStartMax = 5f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                LifeMin = 0.2f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 240, 200, 230),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparks);
        }

        /// <summary>Emits a radial shockwave ring plus dust.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="radius">Final radius.</param>
        /// <param name="color">Accent color.</param>
        public void Shockwave(float x, float y, float radius, Color color)
        {
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 3,
                Position = new Vector2F(x, y),
                SpawnRadius = 8f,
                SpeedMin = 0f,
                SpeedMax = 8f,
                SizeStartMin = 22f,
                SizeStartMax = 32f,
                SizeEndMin = radius * 1.7f,
                SizeEndMax = radius * 2f,
                LifeMin = 0.35f,
                LifeMax = 0.48f,
                StartColor = new Color(255, 232, 190, 230),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
            ParticleEmitter sparks = new ParticleEmitter
            {
                Count = 12,
                Position = new Vector2F(x, y),
                SpawnRadius = 10f,
                SpreadDegrees = 360f,
                SpeedMin = 70f,
                SpeedMax = 260f,
                Acceleration = new Vector2F(0f, 220f),
                Drag = 2.2f,
                SizeStartMin = 3f,
                SizeStartMax = 7f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                Stretch = 2f,
                LifeMin = 0.2f,
                LifeMax = 0.45f,
                StartColor = new Color(255, 240, 204, 235),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Spark
            };
            Particles.Emit(sparks);
            Dust(x, y + 10f, 2.5f);
        }

        /// <summary>Emits a swirling portal sparkle.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Portal color.</param>
        /// <param name="power">Intensity.</param>
        public void PortalSparkle(float x, float y, Color color, float power = 1f)
        {
            ParticleEmitter spark = new ParticleEmitter
            {
                Count = Math.Max(2, (int) (6f * power)),
                Position = new Vector2F(x, y),
                SpawnRadius = 16f,
                SpreadDegrees = 360f,
                SpeedMin = 20f,
                SpeedMax = 80f,
                Drag = 1.8f,
                SizeStartMin = 3f,
                SizeStartMax = 8f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                LifeMin = 0.3f,
                LifeMax = 0.7f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 220),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(spark);
            ParticleEmitter ring = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 0f,
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 12f,
                SizeStartMax = 12f,
                SizeEndMin = 50f * power,
                SizeEndMax = 50f * power,
                LifeMin = 0.32f,
                LifeMax = 0.32f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 190),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Ring
            };
            Particles.Emit(ring);
        }

        /// <summary>Emits ambient motes drifting through the dungeon.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Mote color.</param>
        public void AmbientMote(float x, float y, Color color)
        {
            ParticleEmitter mote = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(x, y),
                SpawnRadius = 12f,
                DirectionDegrees = -90f,
                SpreadDegrees = 50f,
                SpeedMin = 8f,
                SpeedMax = 26f,
                Drag = 0.4f,
                SizeStartMin = 3f,
                SizeStartMax = 6f,
                SizeEndMin = 1f,
                SizeEndMax = 2f,
                LifeMin = 1.2f,
                LifeMax = 2.4f,
                StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 110),
                EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0),
                Shape = ParticleShape.Soft
            };
            Particles.Emit(mote);
        }

        /// <summary>Adds a floating combat text popup.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="text">Text.</param>
        /// <param name="color">Color.</param>
        /// <param name="scale">Scale.</param>
        /// <param name="life">Lifetime.</param>
        public void FloatingText(float x, float y, string text, Color color, float scale = 1f, float life = 0.65f)
        {
            _texts.Add(new RuinsFloatingText
            {
                X = x,
                Y = y,
                Text = text ?? string.Empty,
                Color = color,
                Scale = scale,
                Life = life,
                MaxLife = life
            });
        }
    }
}
