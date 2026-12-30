// --------------------------------------------------------------------------
//  File:EffectsSystem.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - particle, text and trail effect helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The effects system class
    /// </summary>
    public static class EffectsSystem
    {
        /// <summary>
        /// Spawns the block burst using the specified particles
        /// </summary>
        /// <param name="particles">The particles</param>
        /// <param name="block">The block</param>
        /// <param name="color">The color</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="rng">The rng</param>
        /// <param name="count">The count</param>
        public static void SpawnBlockBurst(List<Particle> particles, Block block, ColorRgba color, bool enabled, Random rng, int count = 18)
        {
            if (!enabled) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float speed = 70f + (float)rng.NextDouble() * 230f;
                particles.Add(new Particle
                {
                    X = block.CenterX + ((float)rng.NextDouble() - 0.5f) * block.Width,
                    Y = block.CenterY + ((float)rng.NextDouble() - 0.5f) * block.Height,
                    VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed - 40f,
                    Life = 0.35f + (float)rng.NextDouble() * 0.45f, MaxLife = 0.8f,
                    Size = 3f + (float)rng.NextDouble() * 5f, Color = color,
                    Kind = i % 3 == 0 ? ParticleKind.Glow : ParticleKind.Shard,
                    Rotation = (float)rng.NextDouble() * 6.28f, RotationSpeed = ((float)rng.NextDouble() - 0.5f) * 10f,
                    Gravity = 180f, Drag = 0.7f
                });
            }
        }

        /// <summary>
        /// Spawns the spark burst using the specified particles
        /// </summary>
        /// <param name="particles">The particles</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="rng">The rng</param>
        /// <param name="count">The count</param>
        public static void SpawnSparkBurst(List<Particle> particles, float x, float y, ColorRgba color, bool enabled, Random rng, int count = 8)
        {
            if (!enabled) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float speed = 40f + (float)rng.NextDouble() * 140f;
                particles.Add(new Particle
                {
                    X = x, Y = y, VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed,
                    Life = 0.18f + (float)rng.NextDouble() * 0.22f, MaxLife = 0.4f,
                    Size = 2f + (float)rng.NextDouble() * 2f, Color = color, Kind = ParticleKind.Spark,
                    Gravity = 60f, Drag = 0.5f
                });
            }
        }

        /// <summary>
        /// Spawns the explosion using the specified particles
        /// </summary>
        /// <param name="particles">The particles</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="enabled">The enabled</param>
        /// <param name="rng">The rng</param>
        public static void SpawnExplosion(List<Particle> particles, float x, float y, bool enabled, Random rng)
        {
            if (!enabled) return;
            for (int i = 0; i < 32; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float speed = 120f + (float)rng.NextDouble() * 320f;
                particles.Add(new Particle
                {
                    X = x, Y = y, VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed,
                    Life = 0.35f + (float)rng.NextDouble() * 0.5f, MaxLife = 0.85f,
                    Size = 4f + (float)rng.NextDouble() * 7f,
                    Color = i % 2 == 0 ? new ColorRgba(255, 176, 64) : new ColorRgba(255, 92, 54),
                    Kind = i % 4 == 0 ? ParticleKind.Ring : ParticleKind.Glow,
                    Gravity = 40f, Drag = 0.55f, RotationSpeed = ((float)rng.NextDouble() - 0.5f) * 6f
                });
            }
        }

        /// <summary>
        /// Adds the trail using the specified ball
        /// </summary>
        /// <param name="ball">The ball</param>
        /// <param name="showTrails">The show trails</param>
        public static void AddTrail(Ball ball, bool showTrails)
        {
            if (!showTrails) { ball.Trail.Clear(); return; }
            ball.Trail.Add(new TrailPoint { X = ball.X, Y = ball.Y, Life = 0.22f, Size = ball.Radius * 0.9f });
            while (ball.Trail.Count > 14) ball.Trail.RemoveAt(0);
        }

        /// <summary>
        /// Updates the particles
        /// </summary>
        /// <param name="particles">The particles</param>
        /// <param name="texts">The texts</param>
        /// <param name="balls">The balls</param>
        /// <param name="dt">The dt</param>
        public static void Update(List<Particle> particles, List<FloatingText> texts, List<Ball> balls, float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { particles.RemoveAt(i); continue; }
                p.VY += p.Gravity * dt;
                float drag = Math.Max(0f, 1f - p.Drag * dt);
                p.VX *= drag; p.VY *= drag;
                p.X += p.VX * dt; p.Y += p.VY * dt;
                p.Rotation += p.RotationSpeed * dt;
            }
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                FloatingText t = texts[i];
                t.Life -= dt;
                if (t.Life <= 0f) { texts.RemoveAt(i); continue; }
                t.Y += t.VY * dt;
                t.VY *= Math.Max(0f, 1f - 1.2f * dt);
            }
            foreach (Ball ball in balls)
            {
                for (int i = ball.Trail.Count - 1; i >= 0; i--)
                {
                    TrailPoint tp = ball.Trail[i];
                    tp.Life -= dt;
                    if (tp.Life <= 0f) ball.Trail.RemoveAt(i); else ball.Trail[i] = tp;
                }
            }
        }
    }
}
