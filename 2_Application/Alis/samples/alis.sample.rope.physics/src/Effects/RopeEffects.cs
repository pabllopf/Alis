// --------------------------------------------------------------------------
//  File:RopeEffects.cs
//  Alis: ROPEBOUND - Physics Adventure - particle effects and floating text
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Floating world-space text entry.</summary>
    public sealed class RopeFloatingText
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets remaining life.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets max life.</summary>
        public float MaxLife { get; set; }

        /// <summary>Gets or sets text scale.</summary>
        public float Scale { get; set; } = 0.5f;
    }

    /// <summary>Particle/floating-text facade over ALIS ParticleSystem for RopeBound.</summary>
    public sealed class RopeEffects
    {
        /// <summary>
        /// The rope floating text
        /// </summary>
        private readonly List<RopeFloatingText> _texts = new List<RopeFloatingText>();
        /// <summary>
        /// The dust
        /// </summary>
        private readonly ParticleEmitter _dust;
        /// <summary>
        /// The debris
        /// </summary>
        private readonly ParticleEmitter _debris;
        /// <summary>
        /// The sparks
        /// </summary>
        private readonly ParticleEmitter _sparks;
        /// <summary>
        /// The motes
        /// </summary>
        private readonly ParticleEmitter _motes;
        /// <summary>
        /// The confetti
        /// </summary>
        private readonly ParticleEmitter _confetti;
        /// <summary>
        /// The ring
        /// </summary>
        private readonly ParticleEmitter _ring;

        /// <summary>Initializes effects system.</summary>
        public RopeEffects(int capacity = RopeConfig.ParticleCapacity)
        {
            Particles = new ParticleSystem(capacity, 0x524F5045u);
            _dust = new ParticleEmitter { SpreadDegrees = 180f, Acceleration = new Vector2F(0f, 60f) };
            _debris = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, 420f) };
            _sparks = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, 160f) };
            _motes = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, -12f) };
            _confetti = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, 120f) };
            _ring = new ParticleEmitter { SpreadDegrees = 360f, SpeedMin = 0f, SpeedMax = 0f };
        }

        /// <summary>Gets underlying ALIS particle system.</summary>
        public ParticleSystem Particles { get; }

        /// <summary>Gets floating texts.</summary>
        public IReadOnlyList<RopeFloatingText> FloatingTexts => _texts;

        /// <summary>Gets live particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Clears particles and texts.</summary>
        public void Clear()
        {
            Particles.Clear();
            _texts.Clear();
        }

        /// <summary>Updates effects by delta time.</summary>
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

        /// <summary>Emits landing dust cloud.</summary>
        public void LandingDust(float x, float y, float intensity = 1f)
        {
            _dust.Count = Math.Max(2, (int) (5 * intensity));
            _dust.Position = new Vector2F(x, y);
            _dust.SpawnRadius = 4f;
            _dust.SpreadDegrees = 180f;
            _dust.SpeedMin = 12f;
            _dust.SpeedMax = 48f * Math.Max(0.7f, intensity);
            _dust.Acceleration = new Vector2F(0f, -16f);
            _dust.Drag = 2f;
            _dust.SizeStartMin = 2f;
            _dust.SizeStartMax = 4.5f;
            _dust.SizeEndMin = 0.8f;
            _dust.SizeEndMax = 2f;
            _dust.LifeMin = 0.2f;
            _dust.LifeMax = 0.5f;
            _dust.StartColor = new Color(210, 198, 170, 190);
            _dust.EndColor = new Color(170, 162, 148, 0);
            _dust.Shape = ParticleShape.Soft;
            Particles.Emit(_dust);
        }

        /// <summary>Emits broken object debris (wood/metal/dust).</summary>
        public void BreakDebris(float x, float y, bool metal)
        {
            _debris.Count = 18;
            _debris.Position = new Vector2F(x, y);
            _debris.SpawnRadius = 6f;
            _debris.SpreadDegrees = 360f;
            _debris.SpeedMin = 40f;
            _debris.SpeedMax = 180f;
            _debris.Acceleration = new Vector2F(0f, 460f);
            _debris.Drag = 1.2f;
            _debris.SizeStartMin = 2f;
            _debris.SizeStartMax = 5f;
            _debris.SizeEndMin = 1f;
            _debris.SizeEndMax = 2f;
            _debris.LifeMin = 0.3f;
            _debris.LifeMax = 0.8f;
            _debris.RotationMin = 0f;
            _debris.RotationMax = 360f;
            _debris.AngularVelocityMin = -320f;
            _debris.AngularVelocityMax = 320f;
            _debris.StartColor = metal ? new Color(150, 164, 186, 255) : new Color(176, 132, 82, 255);
            _debris.EndColor = metal ? new Color(84, 92, 112, 0) : new Color(98, 66, 42, 0);
            _debris.Shape = ParticleShape.Debris;
            Particles.Emit(_debris);
            SparkBurst(x, y, metal ? new Color(190, 224, 255, 255) : new Color(255, 224, 156, 255), 10);
            RingPulse(x, y, metal ? new Color(190, 224, 255, 255) : new Color(255, 224, 156, 255), 10f, 44f, 0.28f);
        }

        /// <summary>Emits a thin expanding ring pulse for impacts, snaps and goals.</summary>
        public void RingPulse(float x, float y, Color color, float startSize, float endSize, float life)
        {
            _ring.Count = 1;
            _ring.Position = new Vector2F(x, y);
            _ring.SpawnRadius = 0f;
            _ring.SizeStartMin = startSize;
            _ring.SizeStartMax = startSize;
            _ring.SizeEndMin = endSize;
            _ring.SizeEndMax = endSize;
            _ring.LifeMin = life;
            _ring.LifeMax = life;
            _ring.StartColor = color;
            _ring.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _ring.Shape = ParticleShape.Ring;
            Particles.Emit(_ring);
        }

        /// <summary>Emits mechanical spark burst.</summary>
        public void SparkBurst(float x, float y, Color color, int count = 8)
        {
            _sparks.Count = Math.Max(1, count);
            _sparks.Position = new Vector2F(x, y);
            _sparks.SpawnRadius = 3f;
            _sparks.SpreadDegrees = 360f;
            _sparks.SpeedMin = 40f;
            _sparks.SpeedMax = 150f;
            _sparks.Acceleration = new Vector2F(0f, 240f);
            _sparks.Drag = 1.5f;
            _sparks.SizeStartMin = 1.5f;
            _sparks.SizeStartMax = 3f;
            _sparks.SizeEndMin = 0.5f;
            _sparks.SizeEndMax = 1.2f;
            _sparks.LifeMin = 0.18f;
            _sparks.LifeMax = 0.42f;
            _sparks.StartColor = color;
            _sparks.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _sparks.Shape = ParticleShape.Spark;
            Particles.Emit(_sparks);
        }

        /// <summary>Emits pulsing rope tension motes along a point.</summary>
        public void RopeTensionMote(float x, float y, Color color)
        {
            _motes.Count = 1;
            _motes.Position = new Vector2F(x, y);
            _motes.SpawnRadius = 3f;
            _motes.SpreadDegrees = 360f;
            _motes.SpeedMin = 4f;
            _motes.SpeedMax = 18f;
            _motes.Acceleration = new Vector2F(0f, -14f);
            _motes.Drag = 0.8f;
            _motes.SizeStartMin = 1.2f;
            _motes.SizeStartMax = 2.6f;
            _motes.SizeEndMin = 0.5f;
            _motes.SizeEndMax = 1f;
            _motes.LifeMin = 0.3f;
            _motes.LifeMax = 0.8f;
            _motes.StartColor = color;
            _motes.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _motes.Shape = ParticleShape.Soft;
            Particles.Emit(_motes);
        }

        /// <summary>Emits rope snap/broken fibers.</summary>
        public void RopeSnap(float x, float y)
        {
            _debris.Count = 10;
            _debris.Position = new Vector2F(x, y);
            _debris.SpawnRadius = 3f;
            _debris.SpreadDegrees = 360f;
            _debris.SpeedMin = 30f;
            _debris.SpeedMax = 120f;
            _debris.Acceleration = new Vector2F(0f, 340f);
            _debris.Drag = 1.5f;
            _debris.SizeStartMin = 1.5f;
            _debris.SizeStartMax = 3f;
            _debris.SizeEndMin = 0.5f;
            _debris.SizeEndMax = 1.5f;
            _debris.LifeMin = 0.25f;
            _debris.LifeMax = 0.6f;
            _debris.StartColor = new Color(204, 174, 118, 255);
            _debris.EndColor = new Color(110, 88, 62, 0);
            _debris.Shape = ParticleShape.Debris;
            Particles.Emit(_debris);
            SparkBurst(x, y, new Color(244, 226, 172, 255), 5);
            RingPulse(x, y, new Color(244, 226, 172, 255), 8f, 38f, 0.24f);
        }

        /// <summary>Emits impact dust/sparks.</summary>
        public void ImpactBurst(float x, float y, Color color)
        {
            LandingDust(x, y, 1.2f);
            SparkBurst(x, y, color, 8);
            RingPulse(x, y, color, 12f, 52f, 0.3f);
        }

        /// <summary>Emits victory confetti burst.</summary>
        public void GoalBurst(float x, float y)
        {
            _confetti.Count = 26;
            _confetti.Position = new Vector2F(x, y);
            _confetti.SpawnRadius = 8f;
            _confetti.SpreadDegrees = 360f;
            _confetti.SpeedMin = 50f;
            _confetti.SpeedMax = 190f;
            _confetti.Acceleration = new Vector2F(0f, 160f);
            _confetti.Drag = 1.4f;
            _confetti.SizeStartMin = 2.5f;
            _confetti.SizeStartMax = 4.5f;
            _confetti.SizeEndMin = 1f;
            _confetti.SizeEndMax = 2f;
            _confetti.LifeMin = 0.5f;
            _confetti.LifeMax = 1.2f;
            _confetti.RotationMin = 0f;
            _confetti.RotationMax = 360f;
            _confetti.AngularVelocityMin = -260f;
            _confetti.AngularVelocityMax = 260f;
            _confetti.StartColor = new Color(255, 224, 122, 255);
            _confetti.EndColor = new Color(246, 136, 104, 0);
            _confetti.Shape = ParticleShape.Debris;
            Particles.Emit(_confetti);
            _confetti.Count = 14;
            _confetti.SpeedMin = 70f;
            _confetti.SpeedMax = 230f;
            _confetti.StartColor = new Color(144, 224, 255, 255);
            _confetti.EndColor = new Color(170, 142, 255, 0);
            Particles.Emit(_confetti);
            RingPulse(x, y, new Color(255, 230, 140, 255), 24f, 150f, 0.55f);
            SparkBurst(x, y, new Color(255, 238, 170, 255), 12);
        }

        /// <summary>Emits ambient floating dust motes.</summary>
        public void AmbientMote(float x, float y, Color color)
        {
            _motes.Count = 1;
            _motes.Position = new Vector2F(x, y);
            _motes.SpawnRadius = 5f;
            _motes.SpreadDegrees = 360f;
            _motes.SpeedMin = 2f;
            _motes.SpeedMax = 9f;
            _motes.Acceleration = new Vector2F(0f, -6f);
            _motes.Drag = 0.7f;
            _motes.SizeStartMin = 1f;
            _motes.SizeStartMax = 2.2f;
            _motes.SizeEndMin = 0.4f;
            _motes.SizeEndMax = 0.9f;
            _motes.LifeMin = 0.8f;
            _motes.LifeMax = 1.8f;
            _motes.StartColor = color;
            _motes.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _motes.Shape = ParticleShape.Soft;
            Particles.Emit(_motes);
        }

        /// <summary>Adds floating world-space text with limit.</summary>
        public void FloatingText(float x, float y, string text, Color color, float scale = 0.5f, float life = 0.8f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (_texts.Count >= RopeConfig.MaxFloatingTexts)
            {
                _texts.RemoveAt(0);
            }

            _texts.Add(new RopeFloatingText
            {
                X = x,
                Y = y,
                Text = text,
                Color = color,
                Life = Math.Max(0.05f, life),
                MaxLife = Math.Max(0.05f, life),
                Scale = scale
            });
        }
    }
}
