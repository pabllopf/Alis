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
        private readonly ParticleEmitter _smoke = new ParticleEmitter();
        private readonly ParticleEmitter _fire = new ParticleEmitter();
        private readonly ParticleEmitter _dust = new ParticleEmitter();
        private readonly ParticleEmitter _rain = new ParticleEmitter();
        private readonly ParticleEmitter _confetti = new ParticleEmitter();

        public CityEffects(int capacity = CityConfig.ParticleCapacity)
        {
            Particles = new ParticleSystem(capacity, 0x4D455452u);
        }

        public ParticleSystem Particles { get; }
        public int ParticleCount => Particles.Count;

        public void Clear() => Particles.Clear();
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
