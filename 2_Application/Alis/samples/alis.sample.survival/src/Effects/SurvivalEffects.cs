// --------------------------------------------------------------------------
//  File:SurvivalEffects.cs
//  Alis: WILDERNESS - The Last Survivor - particle effects and floating text
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.Survival
{
    /// <summary>Floating text entry in world coordinates.</summary>
    public sealed class SurvivalFloatingText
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

        /// <summary>Gets or sets scale.</summary>
        public float Scale { get; set; } = 0.55f;
    }

    /// <summary>Reusable effects facade over ALIS ParticleSystem for survival actions and environment.</summary>
    public sealed class SurvivalEffects
    {
        /// <summary>
        /// The survival floating text
        /// </summary>
        private readonly List<SurvivalFloatingText> _texts = new List<SurvivalFloatingText>();
        /// <summary>
        /// The chips
        /// </summary>
        private ParticleEmitter _chips;
        /// <summary>
        /// The dust
        /// </summary>
        private ParticleEmitter _dust;
        /// <summary>
        /// The smoke
        /// </summary>
        private ParticleEmitter _smoke;
        /// <summary>
        /// The mote
        /// </summary>
        private ParticleEmitter _mote;
        /// <summary>
        /// The ring
        /// </summary>
        private ParticleEmitter _ring;

        /// <summary>Initializes the particle system.</summary>
        /// <param name="capacity">Maximum particles.</param>
        public SurvivalEffects(int capacity = SurvivalConfig.ParticleCapacity)
        {
            Particles = new ParticleSystem(capacity, 0x51A7BEEFu);
            _chips = new ParticleEmitter();
            _dust = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, -9f) };
            _smoke = new ParticleEmitter { SpreadDegrees = 360f, Acceleration = new Vector2F(0f, -18f) };
            _mote = new ParticleEmitter { SpreadDegrees = 360f };
            _ring = new ParticleEmitter { SpreadDegrees = 360f, SpeedMin = 0f, SpeedMax = 0f };
        }

        /// <summary>Gets the underlying ALIS particle system.</summary>
        public ParticleSystem Particles { get; }

        /// <summary>Gets active floating texts.</summary>
        public IReadOnlyList<SurvivalFloatingText> FloatingTexts => _texts;

        /// <summary>Gets live particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Clears particles and texts.</summary>
        public void Clear()
        {
            Particles.Clear();
            _texts.Clear();
        }

        /// <summary>Advances effects by simulation delta time.</summary>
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

        /// <summary>Emits wood chips and leaf confetti when chopping trees.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void WoodChips(float x, float y)
        {
            _chips.Count = 6;
            _chips.Position = new Vector2F(x, y - 6f);
            _chips.SpawnRadius = 4f;
            _chips.SpreadDegrees = 360f;
            _chips.SpeedMin = 25f;
            _chips.SpeedMax = 95f;
            _chips.Acceleration = new Vector2F(0f, 190f);
            _chips.Drag = 2f;
            _chips.SizeStartMin = 2f;
            _chips.SizeStartMax = 4f;
            _chips.SizeEndMin = 1f;
            _chips.SizeEndMax = 1.5f;
            _chips.LifeMin = 0.22f;
            _chips.LifeMax = 0.48f;
            _chips.RotationMin = 0f;
            _chips.RotationMax = 360f;
            _chips.AngularVelocityMin = -300f;
            _chips.AngularVelocityMax = 300f;
            _chips.StartColor = new Color(184, 132, 74, 255);
            _chips.EndColor = new Color(96, 62, 36, 0);
            _chips.Shape = ParticleShape.Debris;
            Particles.Emit(_chips);
            EmitLeaf(x, y - 10f, 2);
        }

        /// <summary>Emits rock/metal debris when mining.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="ore">Whether the target is ore (adds sparks).</param>
        public void RockDebris(float x, float y, bool ore)
        {
            _chips.Count = 6;
            _chips.Position = new Vector2F(x, y);
            _chips.SpawnRadius = 4f;
            _chips.SpreadDegrees = 360f;
            _chips.SpeedMin = 25f;
            _chips.SpeedMax = 90f;
            _chips.Acceleration = new Vector2F(0f, 180f);
            _chips.Drag = 2.2f;
            _chips.SizeStartMin = 2f;
            _chips.SizeStartMax = 4.5f;
            _chips.SizeEndMin = 1f;
            _chips.SizeEndMax = 1.5f;
            _chips.LifeMin = 0.2f;
            _chips.LifeMax = 0.45f;
            _chips.StartColor = ore ? new Color(174, 190, 206, 255) : new Color(150, 148, 146, 255);
            _chips.EndColor = new Color(72, 70, 74, 0);
            _chips.Shape = ParticleShape.Debris;
            Particles.Emit(_chips);
            if (ore)
            {
                Sparks(x + 3f, y - 2f, new Color(255, 228, 144, 255), 4);
            }
        }

        /// <summary>Emits small dust puffs for footsteps and building.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="tint">Dust tint.</param>
        /// <param name="amount">Puff count.</param>
        public void GroundDust(float x, float y, Color tint, int amount = 3)
        {
            _dust.Count = Math.Max(1, amount);
            _dust.Position = new Vector2F(x, y + 4f);
            _dust.SpawnRadius = 3f;
            _dust.SpeedMin = 5f;
            _dust.SpeedMax = 24f;
            _dust.Drag = 2.4f;
            _dust.SizeStartMin = 2.4f;
            _dust.SizeStartMax = 5f;
            _dust.SizeEndMin = 1f;
            _dust.SizeEndMax = 2f;
            _dust.LifeMin = 0.24f;
            _dust.LifeMax = 0.5f;
            _dust.StartColor = new Color((int) tint.R, (int) tint.G, (int) tint.B, 170);
            _dust.EndColor = new Color((int) tint.R, (int) tint.G, (int) tint.B, 0);
            _dust.Shape = ParticleShape.Smoke;
            Particles.Emit(_dust);
        }

        /// <summary>Emits water splash droplets.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void WaterSplash(float x, float y)
        {
            _mote.Count = 5;
            _mote.Position = new Vector2F(x, y);
            _mote.SpawnRadius = 3f;
            _mote.SpeedMin = 12f;
            _mote.SpeedMax = 45f;
            _mote.Acceleration = new Vector2F(0f, 110f);
            _mote.Drag = 1.8f;
            _mote.SizeStartMin = 1.5f;
            _mote.SizeStartMax = 3f;
            _mote.SizeEndMin = 0.8f;
            _mote.SizeEndMax = 1.2f;
            _mote.LifeMin = 0.2f;
            _mote.LifeMax = 0.42f;
            _mote.StartColor = new Color(190, 236, 250, 230);
            _mote.EndColor = new Color(120, 190, 230, 0);
            _mote.Shape = ParticleShape.Soft;
            Particles.Emit(_mote);
        }

        /// <summary>Emits a hit spark burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Accent.</param>
        /// <param name="count">Count.</param>
        public void Sparks(float x, float y, Color color, int count = 6)
        {
            _mote.Count = Math.Max(1, count);
            _mote.Position = new Vector2F(x, y);
            _mote.SpawnRadius = 2.5f;
            _mote.SpeedMin = 35f;
            _mote.SpeedMax = 130f;
            _mote.Acceleration = new Vector2F(0f, 160f);
            _mote.Drag = 2f;
            _mote.SizeStartMin = 1.4f;
            _mote.SizeStartMax = 3f;
            _mote.SizeEndMin = 0.7f;
            _mote.SizeEndMax = 1.1f;
            _mote.Stretch = 2.2f;
            _mote.LifeMin = 0.12f;
            _mote.LifeMax = 0.28f;
            _mote.StartColor = new Color(255, 246, 208, 255);
            _mote.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _mote.Shape = ParticleShape.Spark;
            Particles.Emit(_mote);
        }

        /// <summary>Emits a thin expanding ring pulse.</summary>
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

        /// <summary>Emits a pickup sparkle burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void PickupSparkle(float x, float y)
        {
            Sparks(x, y, new Color(255, 230, 140, 255), 6);
            RingPulse(x, y, new Color(255, 236, 160, 230), 8f, 38f, 0.26f);
        }

        /// <summary>Emits fire smoke and an ember for campfires or torches.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="emberColor">Ember color.</param>
        public void FireMote(float x, float y, Color emberColor)
        {
            _smoke.Count = 1;
            _smoke.Position = new Vector2F(x + (float) Math.Sin(x * 0.3f + y * 0.1f) * 1.5f, y - 8f);
            _smoke.SpawnRadius = 1.5f;
            _smoke.SpeedMin = 4f;
            _smoke.SpeedMax = 13f;
            _smoke.Drag = 0.8f;
            _smoke.SizeStartMin = 2.4f;
            _smoke.SizeStartMax = 4.5f;
            _smoke.SizeEndMin = 2f;
            _smoke.SizeEndMax = 4f;
            _smoke.LifeMin = 0.5f;
            _smoke.LifeMax = 1.1f;
            _smoke.StartColor = new Color(110, 104, 108, 150);
            _smoke.EndColor = new Color(70, 68, 78, 0);
            _smoke.Shape = ParticleShape.Smoke;
            Particles.Emit(_smoke);
            _mote.Count = 1;
            _mote.Position = new Vector2F(x, y - 4f);
            _mote.SpawnRadius = 2f;
            _mote.SpeedMin = 4f;
            _mote.SpeedMax = 16f;
            _mote.Acceleration = new Vector2F(0f, -24f);
            _mote.Drag = 0.6f;
            _mote.SizeStartMin = 1.4f;
            _mote.SizeStartMax = 2.6f;
            _mote.SizeEndMin = 0.6f;
            _mote.SizeEndMax = 1f;
            _mote.LifeMin = 0.35f;
            _mote.LifeMax = 0.85f;
            _mote.StartColor = emberColor;
            _mote.EndColor = new Color((int) emberColor.R, (int) emberColor.G, (int) emberColor.B, 0);
            _mote.Shape = ParticleShape.Soft;
            Particles.Emit(_mote);
        }

        /// <summary>Emits a soft magic/ambient glow mote.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Mote color.</param>
        public void AmbientMote(float x, float y, Color color)
        {
            _mote.Count = 1;
            _mote.Position = new Vector2F(x, y);
            _mote.SpawnRadius = 3f;
            _mote.SpeedMin = 3f;
            _mote.SpeedMax = 12f;
            _mote.Acceleration = new Vector2F(0f, -9f);
            _mote.Drag = 0.7f;
            _mote.SizeStartMin = 1.5f;
            _mote.SizeStartMax = 3f;
            _mote.SizeEndMin = 0.6f;
            _mote.SizeEndMax = 1f;
            _mote.LifeMin = 0.6f;
            _mote.LifeMax = 1.4f;
            _mote.StartColor = color;
            _mote.EndColor = new Color((int) color.R, (int) color.G, (int) color.B, 0);
            _mote.Shape = ParticleShape.Soft;
            Particles.Emit(_mote);
        }

        /// <summary>Emits a creature death burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="color">Creature color.</param>
        public void DeathBurst(float x, float y, Color color)
        {
            _chips.Count = 10;
            _chips.Position = new Vector2F(x, y);
            _chips.SpawnRadius = 5f;
            _chips.SpeedMin = 30f;
            _chips.SpeedMax = 110f;
            _chips.Acceleration = new Vector2F(0f, 180f);
            _chips.Drag = 2f;
            _chips.SizeStartMin = 2f;
            _chips.SizeStartMax = 5f;
            _chips.SizeEndMin = 1f;
            _chips.SizeEndMax = 2f;
            _chips.LifeMin = 0.24f;
            _chips.LifeMax = 0.5f;
            _chips.StartColor = color;
            _chips.EndColor = new Color(60, 40, 56, 0);
            _chips.Shape = ParticleShape.Debris;
            Particles.Emit(_chips);
            Sparks(x, y, new Color(255, 214, 170, 255), 7);
            RingPulse(x, y, new Color(255, 214, 170, 230), 12f, 52f, 0.3f);
        }

        /// <summary>Emits a building dust burst.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void BuildDust(float x, float y)
        {
            GroundDust(x, y, new Color(206, 184, 142, 200), 8);
            Sparks(x, y - 4f, new Color(255, 226, 150, 255), 6);
            RingPulse(x, y - 4f, new Color(255, 226, 150, 210), 10f, 42f, 0.25f);
        }

        /// <summary>Emits a fire extinguish smoke puff.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public void SmokePuff(float x, float y, int count = 5)
        {
            _smoke.Count = count;
            _smoke.Position = new Vector2F(x, y - 4f);
            _smoke.SpawnRadius = 3f;
            _smoke.SpeedMin = 8f;
            _smoke.SpeedMax = 28f;
            _smoke.Acceleration = new Vector2F(0f, -16f);
            _smoke.Drag = 1.2f;
            _smoke.SizeStartMin = 4f;
            _smoke.SizeStartMax = 8f;
            _smoke.SizeEndMin = 2f;
            _smoke.SizeEndMax = 4f;
            _smoke.LifeMin = 0.5f;
            _smoke.LifeMax = 1.0f;
            _smoke.StartColor = new Color(112, 108, 112, 150);
            _smoke.EndColor = new Color(70, 66, 74, 0);
            _smoke.Shape = ParticleShape.Smoke;
            Particles.Emit(_smoke);
        }

        /// <summary>Adds floating text with a capped list.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="text">Text.</param>
        /// <param name="color">Color.</param>
        /// <param name="scale">Scale.</param>
        /// <param name="life">Lifetime.</param>
        public void FloatingText(float x, float y, string text, Color color, float scale = 0.65f, float life = 0.8f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (_texts.Count >= SurvivalConfig.MaxFloatingTexts)
            {
                _texts.RemoveAt(0);
            }

            _texts.Add(new SurvivalFloatingText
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
        /// Emits the leaf using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        private void EmitLeaf(float x, float y, int count)
        {
            _mote.Count = count;
            _mote.Position = new Vector2F(x, y);
            _mote.SpawnRadius = 4f;
            _mote.SpeedMin = 10f;
            _mote.SpeedMax = 35f;
            _mote.Acceleration = new Vector2F(0f, 28f);
            _mote.Drag = 1.4f;
            _mote.SizeStartMin = 2f;
            _mote.SizeStartMax = 4f;
            _mote.SizeEndMin = 1f;
            _mote.SizeEndMax = 1.5f;
            _mote.LifeMin = 0.45f;
            _mote.LifeMax = 0.9f;
            _mote.StartColor = new Color(112, 184, 86, 230);
            _mote.EndColor = new Color(64, 118, 60, 0);
            _mote.Shape = ParticleShape.Debris;
            Particles.Emit(_mote);
        }
    }
}
