// --------------------------------------------------------------------------
//  File: CityEffects.cs
//  Alis: METROPOLIS - CITY ARCHITECT - ALIS ParticleSystem effects facade
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Reusable particle families for smoke, fire, construction dust, rain and celebrations.</summary>
    public sealed class CityEffects
    {
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _smoke = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _fire = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _dust = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _rain = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _confetti = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _sparkle = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _debris = new ParticleEmitter();

        /// <summary>
        /// Initializes a new instance of the <see cref="CityEffects"/> class
        /// </summary>
        /// <param name="capacity">The capacity</param>
        public CityEffects(int capacity = CityConfig.ParticleCapacity)
        {
            Particles = new ParticleSystem(capacity, 0x4D455452u);
        }

        /// <summary>
        /// Gets the value of the particles
        /// </summary>
        public ParticleSystem Particles { get; }
        /// <summary>
        /// Gets the value of the particle count
        /// </summary>
        public int ParticleCount => Particles.Count;

        /// <summary>
        /// Clears this instance
        /// </summary>
        public void Clear() => Particles.Clear();
        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                Particles.Update(deltaTime);
            }
        }

        /// <summary>Emits industrial chimney smoke.</summary>
        public void IndustrialSmoke(float x, float y, float intensity = 1f)
        {
            _smoke.Count = Math.Max(1, (int)(2 + intensity * 2f));
            _smoke.Position = new Vector2F(x, y);
            _smoke.SpawnRadius = 3f;
            _smoke.SpreadDegrees = 40f;
            _smoke.DirectionDegrees = -90f;
            _smoke.SpeedMin = 8f;
            _smoke.SpeedMax = 24f * Math.Max(0.5f, intensity);
            _smoke.Acceleration = new Vector2F(4f, -10f);
            _smoke.Drag = 0.6f;
            _smoke.SizeStartMin = 2f;
            _smoke.SizeStartMax = 4.5f;
            _smoke.SizeEndMin = 6f;
            _smoke.SizeEndMax = 11f;
            _smoke.LifeMin = 0.8f;
            _smoke.LifeMax = 1.8f;
            _smoke.StartColor = new Color(132, 132, 138, 165);
            _smoke.EndColor = new Color(90, 94, 104, 0);
            _smoke.Shape = ParticleShape.Soft;
            Particles.Emit(_smoke);
        }

        /// <summary>Emits smoke and embers for a burning building.</summary>
        public void FireSmoke(float x, float y, float intensity = 1f)
        {
            IndustrialSmoke(x, y, intensity * 1.1f);
            _fire.Count = Math.Max(1, (int)(3 * intensity));
            _fire.Position = new Vector2F(x, y);
            _fire.SpawnRadius = 5f;
            _fire.SpreadDegrees = 140f;
            _fire.DirectionDegrees = -90f;
            _fire.SpeedMin = 10f;
            _fire.SpeedMax = 34f;
            _fire.Acceleration = new Vector2F(0f, -32f);
            _fire.Drag = 0.8f;
            _fire.SizeStartMin = 1.5f;
            _fire.SizeStartMax = 3.5f;
            _fire.SizeEndMin = 0.5f;
            _fire.SizeEndMax = 1.2f;
            _fire.LifeMin = 0.3f;
            _fire.LifeMax = 0.8f;
            _fire.StartColor = new Color(255, 186, 72, 255);
            _fire.EndColor = new Color(238, 70, 46, 0);
            _fire.Shape = ParticleShape.Spark;
            Particles.Emit(_fire);
        }

        /// <summary>Emits dust for construction and upgrade work.</summary>
        public void ConstructionDust(float x, float y, float intensity = 1f)
        {
            _dust.Count = Math.Max(2, (int)(4 * intensity));
            _dust.Position = new Vector2F(x, y);
            _dust.SpawnRadius = 10f;
            _dust.SpreadDegrees = 180f;
            _dust.DirectionDegrees = 0f;
            _dust.SpeedMin = 8f;
            _dust.SpeedMax = 34f;
            _dust.Acceleration = new Vector2F(0f, 22f);
            _dust.Drag = 2.2f;
            _dust.SizeStartMin = 1.5f;
            _dust.SizeStartMax = 3.5f;
            _dust.SizeEndMin = 0.8f;
            _dust.SizeEndMax = 1.8f;
            _dust.LifeMin = 0.25f;
            _dust.LifeMax = 0.65f;
            _dust.StartColor = new Color(214, 198, 162, 190);
            _dust.EndColor = new Color(180, 166, 136, 0);
            _dust.Shape = ParticleShape.Soft;
            Particles.Emit(_dust);
        }

        /// <summary>Emits a rain splash or falling drop effect.</summary>
        public void RainSplash(float x, float y, float intensity = 1f)
        {
            _rain.Count = Math.Max(1, (int)(1 + intensity * 2f));
            _rain.Position = new Vector2F(x, y);
            _rain.SpawnRadius = 8f;
            _rain.SpreadDegrees = 50f;
            _rain.DirectionDegrees = -90f;
            _rain.SpeedMin = 16f;
            _rain.SpeedMax = 40f;
            _rain.Acceleration = new Vector2F(0f, 190f);
            _rain.Drag = 0f;
            _rain.SizeStartMin = 0.8f;
            _rain.SizeStartMax = 1.8f;
            _rain.SizeEndMin = 0.4f;
            _rain.SizeEndMax = 0.8f;
            _rain.LifeMin = 0.15f;
            _rain.LifeMax = 0.35f;
            _rain.StartColor = new Color(164, 204, 240, 190);
            _rain.EndColor = new Color(110, 150, 196, 0);
            _rain.Shape = ParticleShape.Spark;
            Particles.Emit(_rain);
        }

        /// <summary>Emits construction sparks and a soft pulse for building, road, zone and upgrade feedback.</summary>
        public void BuildSparkle(float x, float y, Color color)
        {
            _sparkle.Count = 12;
            _sparkle.Position = new Vector2F(x, y);
            _sparkle.SpawnRadius = 8f;
            _sparkle.DirectionDegrees = -90f;
            _sparkle.SpreadDegrees = 150f;
            _sparkle.SpeedMin = 18f;
            _sparkle.SpeedMax = 68f;
            _sparkle.Acceleration = new Vector2F(0f, 70f);
            _sparkle.Drag = 1.8f;
            _sparkle.SizeStartMin = 1.6f;
            _sparkle.SizeStartMax = 3.4f;
            _sparkle.SizeEndMin = 0.6f;
            _sparkle.SizeEndMax = 1.4f;
            _sparkle.LifeMin = 0.3f;
            _sparkle.LifeMax = 0.7f;
            _sparkle.StartColor = new Color((int) color.R, (int) color.G, (int) color.B, 235);
            _sparkle.EndColor = new Color(255, 244, 190, 0);
            _sparkle.Shape = ParticleShape.Spark;
            Particles.Emit(_sparkle);
            ConstructionDust(x, y, 0.8f);
        }

        /// <summary>Emits demolition chunks and dust when a building or road is removed.</summary>
        public void DemolitionDebris(float x, float y, float intensity = 1f)
        {
            _debris.Count = Math.Max(6, (int) (14 * intensity));
            _debris.Position = new Vector2F(x, y);
            _debris.SpawnRadius = 12f;
            _debris.SpreadDegrees = 360f;
            _debris.DirectionDegrees = 0f;
            _debris.SpeedMin = 24f;
            _debris.SpeedMax = 86f * Math.Max(0.7f, intensity);
            _debris.Acceleration = new Vector2F(0f, 130f);
            _debris.Drag = 1.1f;
            _debris.SizeStartMin = 2f;
            _debris.SizeStartMax = 5f;
            _debris.SizeEndMin = 1f;
            _debris.SizeEndMax = 2.4f;
            _debris.LifeMin = 0.35f;
            _debris.LifeMax = 0.8f;
            _debris.RotationMin = 0f;
            _debris.RotationMax = 360f;
            _debris.AngularVelocityMin = -260f;
            _debris.AngularVelocityMax = 260f;
            _debris.StartColor = new Color(184, 164, 132, 235);
            _debris.EndColor = new Color(94, 82, 68, 0);
            _debris.Shape = ParticleShape.Debris;
            Particles.Emit(_debris);
            ConstructionDust(x, y, 1.6f * Math.Max(0.6f, intensity));
        }

        /// <summary>Emits celebration confetti for festivals and goals.</summary>
        public void Celebration(Vector2F position)
        {
            _confetti.Count = 20;
            _confetti.Position = position;
            _confetti.SpawnRadius = 14f;
            _confetti.SpreadDegrees = 360f;
            _confetti.SpeedMin = 28f;
            _confetti.SpeedMax = 96f;
            _confetti.Acceleration = new Vector2F(0f, 60f);
            _confetti.Drag = 1.4f;
            _confetti.SizeStartMin = 2f;
            _confetti.SizeStartMax = 4f;
            _confetti.SizeEndMin = 1f;
            _confetti.SizeEndMax = 2f;
            _confetti.LifeMin = 0.5f;
            _confetti.LifeMax = 1.2f;
            _confetti.RotationMin = 0f;
            _confetti.RotationMax = 360f;
            _confetti.AngularVelocityMin = -240f;
            _confetti.AngularVelocityMax = 240f;
            _confetti.StartColor = new Color(255, 220, 112, 255);
            _confetti.EndColor = new Color(238, 116, 120, 0);
            _confetti.Shape = ParticleShape.Debris;
            Particles.Emit(_confetti);
            _confetti.Count = 10;
            _confetti.SpeedMin = 44f;
            _confetti.SpeedMax = 126f;
            _confetti.StartColor = new Color(132, 220, 255, 255);
            _confetti.EndColor = new Color(168, 140, 255, 0);
            Particles.Emit(_confetti);
            _sparkle.Count = 8;
            _sparkle.Position = position;
            _sparkle.SpawnRadius = 10f;
            _sparkle.SpreadDegrees = 360f;
            _sparkle.SpeedMin = 10f;
            _sparkle.SpeedMax = 40f;
            _sparkle.Acceleration = new Vector2F(0f, -12f);
            _sparkle.Drag = 1.4f;
            _sparkle.SizeStartMin = 1.2f;
            _sparkle.SizeStartMax = 2.6f;
            _sparkle.SizeEndMin = 0.4f;
            _sparkle.SizeEndMax = 1f;
            _sparkle.LifeMin = 0.5f;
            _sparkle.LifeMax = 1.2f;
            _sparkle.StartColor = new Color(255, 246, 190, 255);
            _sparkle.EndColor = new Color(255, 236, 164, 0);
            _sparkle.Shape = ParticleShape.Spark;
            Particles.Emit(_sparkle);
        }

        /// <summary>Emits one ambient floating dust/firefly mote.</summary>
        public void AmbientMote(float x, float y, Color color)
        {
            _smoke.Count = 1;
            _smoke.Position = new Vector2F(x, y);
            _smoke.SpawnRadius = 4f;
            _smoke.SpreadDegrees = 360f;
            _smoke.SpeedMin = 1f;
            _smoke.SpeedMax = 6f;
            _smoke.Acceleration = new Vector2F(0f, -4f);
            _smoke.Drag = 0.7f;
            _smoke.SizeStartMin = 1f;
            _smoke.SizeStartMax = 2f;
            _smoke.SizeEndMin = 0.5f;
            _smoke.SizeEndMax = 1f;
            _smoke.LifeMin = 1f;
            _smoke.LifeMax = 2.4f;
            _smoke.StartColor = color;
            _smoke.EndColor = new Color((int)color.R, (int)color.G, (int)color.B, 0);
            _smoke.Shape = ParticleShape.Soft;
            Particles.Emit(_smoke);
        }
    }
}
