// --------------------------------------------------------------------------
//  File:WorldEffectsTests.cs
//  Alis.Core.Graphic.Test - tests for particles, shadows and the world effects batch
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>Tests the deterministic particle system, effect batches and world effect geometry.</summary>
    public class WorldEffectsTests
    {
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector2F CameraPosition = new Vector2F(10f, 20f);
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector2F CameraResolution = new Vector2F(640f, 360f);

        /// <summary>Particles integrate velocity, acceleration, drag, rotation, size and color.</summary>
        [Fact]
        public void ParticleSystem_ShouldIntegrateMotionSizeAndColor()
        {
            ParticleSystem system = new ParticleSystem(8, 1234u);
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(10f, 20f),
                DirectionDegrees = 0f,
                SpreadDegrees = 0f,
                SpeedMin = 2f,
                SpeedMax = 2f,
                Acceleration = new Vector2F(0f, 4f),
                Drag = 0f,
                SizeStartMin = 1f,
                SizeStartMax = 1f,
                SizeEndMin = 2f,
                SizeEndMax = 2f,
                LifeMin = 2f,
                LifeMax = 2f,
                RotationMin = 45f,
                RotationMax = 45f,
                AngularVelocityMin = 90f,
                AngularVelocityMax = 90f,
                StartColor = new Color(100, 150, 200, 255),
                EndColor = new Color(200, 50, 100, 0)
            };

            Assert.True(system.Emit(emitter));
            Assert.Equal(1, system.Count);
            system.Update(1f);

            Particle particle = system.Particles[0];
            Assert.Equal(12f, particle.Position.X, 3);
            Assert.Equal(24f, particle.Position.Y, 3);
            Assert.Equal(2f, particle.Velocity.X, 3);
            Assert.Equal(4f, particle.Velocity.Y, 3);
            Assert.Equal(135f, particle.Rotation, 3);
            Assert.Equal(1.5f, particle.CurrentSize, 3);
            Assert.Equal((byte) 150, particle.CurrentColor.R);
            Assert.Equal((byte) 100, particle.CurrentColor.G);
            Assert.Equal((byte) 150, particle.CurrentColor.B);
            Assert.Equal(0.5f, particle.NormalizedAge, 3);
        }

        /// <summary>Exponential drag reduces velocity and the particle expires after its lifetime.</summary>
        [Fact]
        public void ParticleSystem_ShouldApplyDragAndRemoveExpiredParticles()
        {
            ParticleSystem system = new ParticleSystem(8, 7u);
            system.Emit(new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(4f, 5f),
                SpreadDegrees = 360f,
                SpeedMin = 4f,
                SpeedMax = 4f,
                Drag = 2f,
                LifeMin = 0.5f,
                LifeMax = 0.5f,
                StartColor = new Color(255, 255, 255, 255),
                EndColor = new Color(255, 255, 255, 0)
            });

            system.Update(0.25f);
            Assert.Equal(2, system.Count);
            Assert.Equal(4f * MathF.Exp(-0.5f), MathF.Sqrt(system.Particles[0].Velocity.X * system.Particles[0].Velocity.X +
                                                            system.Particles[0].Velocity.Y * system.Particles[0].Velocity.Y), 2);
            system.Update(0.3f);
            Assert.Equal(0, system.Count);
        }

        /// <summary>Same seed and emitter produce identical particles; zero spread points along the direction.</summary>
        [Fact]
        public void ParticleSystem_ShouldBeDeterministicAndRespectDirection()
        {
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 4,
                Position = new Vector2F(2f, 3f),
                DirectionDegrees = 90f,
                SpreadDegrees = 0f,
                SpeedMin = 3f,
                SpeedMax = 3f,
                SpawnRadius = 2f,
                SizeStartMin = 0.2f,
                SizeStartMax = 0.2f,
                SizeEndMin = 0.1f,
                SizeEndMax = 0.1f,
                LifeMin = 1f,
                LifeMax = 1f
            };
            ParticleSystem first = new ParticleSystem(16, 99u);
            ParticleSystem second = new ParticleSystem(16, 99u);
            ParticleSystem other = new ParticleSystem(16, 100u);

            first.Emit(emitter);
            second.Emit(emitter);
            other.Emit(emitter);

            for (int i = 0; i < first.Count; i++)
            {
                Assert.Equal(first.Particles[i].Position.X, second.Particles[i].Position.X, 5);
                Assert.Equal(first.Particles[i].Position.Y, second.Particles[i].Position.Y, 5);
                Assert.Equal(first.Particles[i].Velocity.X, second.Particles[i].Velocity.X, 5);
                Assert.Equal(first.Particles[i].Velocity.Y, second.Particles[i].Velocity.Y, 5);
                Assert.Equal(first.Particles[i].Seed, second.Particles[i].Seed, 5);
                Assert.Equal(0f, first.Particles[i].Velocity.X, 4);
                Assert.Equal(3f, first.Particles[i].Velocity.Y, 4);
            }

            Assert.NotEqual(first.Particles[0].Position.X, other.Particles[0].Position.X);
            Assert.NotEqual(first.Particles[0].Seed, other.Particles[0].Seed);
        }

        /// <summary>Capacity drops excess particles and Clear resets particles and the RNG stream.</summary>
        [Fact]
        public void ParticleSystem_ShouldEnforceCapacityAndResetWhenCleared()
        {
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(1f, 1f),
                SpeedMin = 1f,
                SpeedMax = 1f,
                LifeMin = 0.1f,
                LifeMax = 0.1f
            };
            ParticleSystem system = new ParticleSystem(3, 42u);

            Assert.True(system.Emit(emitter));
            system.Emit(emitter);
            Assert.Equal(3, system.Count);
            Assert.Equal(1, system.DroppedCount);
            Assert.Equal(3, system.EmittedCount);
            float firstX = system.Particles[0].Position.X;
            float firstSeed = system.Particles[0].Seed;

            system.Clear();
            Assert.Equal(0, system.Count);
            Assert.Equal(0, system.EmittedCount);
            Assert.Equal(0, system.DroppedCount);
            system.Emit(emitter);
            Assert.Equal(firstX, system.Particles[0].Position.X, 5);
            Assert.Equal(firstSeed, system.Particles[0].Seed, 5);
            Assert.False(system.Emit(new ParticleEmitter { Count = 0 }));
            Assert.Throws<ArgumentNullException>(() => system.Emit(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ParticleSystem(0));
            Assert.Equal(1, new ParticleSystem(1, 0u).Capacity);
            Assert.NotEqual(0u, new ParticleSystem(1, 0u).Seed);
        }

        /// <summary>The batch filters invalid commands and snapshots live particle state.</summary>
        [Fact]
        public void WorldEffectsBatch_ShouldQueueShadowsAndParticles()
        {
            WorldEffectsBatch batch = new WorldEffectsBatch();
            batch.Shadow(new Vector2F(3f, 4f), 2f, 1f, 15f, 0.5f, 0.8f, new Color(10, 20, 30, 255), 7);
            batch.Shadow(new Vector2F(0f, 0f), 0f, 1f);
            batch.Shadow(new Vector2F(0f, 0f), 1f, 0f);
            batch.Shadow(new Vector2F(0f, 0f), 1f, 1f, 0f, 0f);
            batch.Shadow(new Vector2F(0f, 0f), 1f, 1f, 0f, 0.5f, 0.8f, new Color(0, 0, 0, 0));

            Assert.Single(batch.Shadows);
            ShadowEffect shadow = batch.Shadows[0];
            Assert.Equal(3f, shadow.Position.X);
            Assert.Equal(7, shadow.Depth);
            Assert.Equal(0.5f, shadow.Opacity);

            ParticleSystem system = new ParticleSystem(8, 5u);
            system.Emit(new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(6f, 7f),
                SpeedMin = 0f,
                SpeedMax = 0f,
                SizeStartMin = 1f,
                SizeStartMax = 1f,
                SizeEndMin = 0.5f,
                SizeEndMax = 0.5f,
                LifeMin = 2f,
                LifeMax = 2f,
                StartColor = new Color(200, 100, 50, 255),
                EndColor = new Color(100, 50, 25, 0),
                Shape = ParticleShape.Spark,
                Stretch = 2f
            });
            system.Update(1f);
            Assert.Equal(1, batch.AddParticles(system));
            ParticleEffect effect = batch.Particles[0];
            Assert.Equal(6f, effect.Position.X);
            Assert.Equal(0.75f, effect.Size, 3);
            Assert.Equal(2f, effect.Stretch, 3);
            Assert.Equal(ParticleShape.Spark, effect.Shape);
            Assert.Equal((byte) 150, effect.Color.R);
            Assert.Equal((byte) 128, effect.Color.A);

            ParticleEffect transparent = new ParticleEffect { Position = new Vector2F(1f, 1f), Size = 1f, Stretch = 1f, Color = new Color(255, 255, 255, 0) };
            batch.Particle(in transparent);
            Assert.Single(batch.Particles);
            Assert.Equal(2, batch.Count);
            Assert.Equal(0, batch.AddParticles(null));
            batch.Clear();
            Assert.Equal(0, batch.Count);
            Assert.Empty(batch.Shadows);
            Assert.Empty(batch.Particles);
        }

        /// <summary>Shadow geometry maps world units to NDC with rotation and opacity.</summary>
        [Fact]
        public void WorldEffectsRenderer_ShouldBuildShadowQuadVertices()
        {
            ShadowEffect shadow = new ShadowEffect
            {
                Position = CameraPosition,
                Width = 2f,
                Height = 1f,
                Rotation = 0f,
                Color = new Color(20, 40, 60, 255),
                Opacity = 0.5f,
                Softness = 0.75f,
                Depth = 4
            };

            float[] data = WorldEffectsRenderer.BuildShadowVertexData(new[] { shadow }, CameraPosition, CameraResolution, 32f);

            Assert.Equal(6 * WorldEffectsRenderer.ShadowFloatsPerVertex, data.Length);
            // NDC scale: 2 * 32 / 640 = 0.1 per world X unit and 2 * 32 / 360 per world Y unit.
            Assert.Equal(-0.1f, data[0], 4);
            Assert.Equal(-32f / 360f, data[1], 4);
            Assert.Equal(-1f, data[2], 4);
            Assert.Equal(-1f, data[3], 4);
            Assert.Equal(20f / 255f, data[4], 4);
            Assert.Equal(0.5f, data[7], 4);
            Assert.Equal(0.75f, data[8], 4);
            Assert.Equal(0.1f, data[WorldEffectsRenderer.ShadowFloatsPerVertex], 4);

            shadow.Rotation = 90f;
            float[] rotated = WorldEffectsRenderer.BuildShadowVertexData(new[] { shadow }, CameraPosition, CameraResolution, 32f);
            // The 2-unit width now lies on the Y axis: half extent 1 * (2*32/360).
            Assert.Equal(-64f / 360f, rotated[1], 4);
            Assert.Equal(0.05f, rotated[0], 3);
        }

        /// <summary>Particle geometry encodes size, stretch, rotation, color, shape and deterministic seed.</summary>
        [Fact]
        public void WorldEffectsRenderer_ShouldBuildParticleQuadVertices()
        {
            ParticleEffect particle = new ParticleEffect
            {
                Position = new Vector2F(10.5f, 20f),
                Size = 1f,
                Stretch = 2f,
                Rotation = 0f,
                Color = new Color(255, 128, 64, 128),
                Shape = ParticleShape.Debris,
                Seed = 0.25f,
                Depth = 2
            };

            float[] data = WorldEffectsRenderer.BuildParticleVertexData(new[] { particle }, CameraPosition, CameraResolution, 32f);

            Assert.Equal(6 * WorldEffectsRenderer.ParticleFloatsPerVertex, data.Length);
            Assert.Equal(-0.05f, data[0], 4);          // center x 0.05 minus half width 0.10
            Assert.Equal(-32f / 360f, data[1], 4);     // center y 0 minus half height (0.5 * 2*32/360)
            Assert.Equal(1f, data[4], 4);
            Assert.Equal(128f / 255f, data[5], 4);
            Assert.Equal(64f / 255f, data[6], 4);
            Assert.Equal(128f / 255f, data[7], 4);
            Assert.Equal((float) ParticleShape.Debris, data[8], 4);
            Assert.Equal(0.25f, data[9], 4);
            int secondVertex = WorldEffectsRenderer.ParticleFloatsPerVertex;
            Assert.Equal(0.15f, data[secondVertex], 4);
            Assert.Equal(1f, data[secondVertex + 2], 4);

            particle.Rotation = 90f;
            float[] rotated = WorldEffectsRenderer.BuildParticleVertexData(new[] { particle }, CameraPosition, CameraResolution, 32f);
            Assert.Equal(0.1f, rotated[0], 4);
            Assert.Equal(-64f / 360f, rotated[1], 4);
        }

        /// <summary>Invalid camera inputs and empty batches produce no vertex data.</summary>
        [Fact]
        public void WorldEffectsRenderer_ShouldRejectInvalidInputs()
        {
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(null, CameraPosition, CameraResolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(Array.Empty<ShadowEffect>(), CameraPosition, CameraResolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(null, CameraPosition, CameraResolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(Array.Empty<ParticleEffect>(), CameraPosition, CameraResolution, 32f));

            ShadowEffect shadow = new ShadowEffect { Position = CameraPosition, Width = 1f, Height = 1f, Color = Color.Black, Opacity = 1f };
            ParticleEffect particle = new ParticleEffect { Position = CameraPosition, Size = 1f, Stretch = 1f, Color = Color.White };
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { shadow }, CameraPosition, new Vector2F(0f, 360f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new[] { particle }, CameraPosition, CameraResolution, 0f));
            WorldEffectsRenderer.RenderShadows(null, CameraPosition, CameraResolution, 32f);
            WorldEffectsRenderer.RenderParticles(new WorldEffectsBatch(), CameraPosition, CameraResolution, 32f);
        }

        /// <summary>Global contrast defaults to neutral and accepts the values pushed by game options.</summary>
        [Fact]
        public void WorldEffectsRenderer_ShouldExposeAdjustableGlobalContrast()
        {
            float previous = WorldEffectsRenderer.GlobalContrast;
            try
            {
                Assert.Equal(1f, previous);
                WorldEffectsRenderer.GlobalContrast = 1.35f;
                Assert.Equal(1.35f, WorldEffectsRenderer.GlobalContrast, 3);
            }
            finally
            {
                WorldEffectsRenderer.GlobalContrast = previous;
            }
        }

        /// <summary>Particle density, size/lifetime/speed scales, opacity and active budget are configurable live.</summary>
        [Fact]
        public void ParticleSystem_ShouldApplyCustomStyleAndActiveBudget()
        {
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 4,
                Position = new Vector2F(2f, 3f),
                DirectionDegrees = 0f,
                SpreadDegrees = 0f,
                SpeedMin = 2f,
                SpeedMax = 2f,
                SizeStartMin = 1f,
                SizeStartMax = 1f,
                SizeEndMin = 1f,
                SizeEndMax = 1f,
                LifeMin = 2f,
                LifeMax = 2f,
                StartColor = new Color(100, 150, 200, 100),
                EndColor = new Color(100, 150, 200, 50)
            };

            ParticleSystem styled = new ParticleSystem(16, 42u)
            {
                Density = 0.5f,
                SizeScale = 2f,
                LifeScale = 0.5f,
                SpeedScale = 3f,
                OpacityScale = 0.5f
            };
            styled.Emit(emitter);
            Assert.InRange(styled.Count, 1, 3);
            Particle particle = styled.Particles[0];
            Assert.Equal(2f, particle.SizeStart, 3);
            Assert.Equal(1f, particle.MaxLife, 3);
            Assert.Equal(6f, particle.Velocity.X, 3);
            Assert.Equal(50, particle.StartColor.A);
            Assert.Equal(25, particle.EndColor.A);

            ParticleSystem budgeted = new ParticleSystem(16, 42u) { ActiveLimit = 3 };
            budgeted.Emit(emitter);
            Assert.Equal(3, budgeted.Count);
            Assert.Equal(1, budgeted.DroppedCount);

            ParticleSystem disabled = new ParticleSystem(16, 42u) { Density = 0f };
            Assert.False(disabled.Emit(emitter));
            Assert.Equal(0, disabled.Count);
            Assert.Equal(1f, new ParticleSystem(4).Density);
            Assert.Equal(1f, new ParticleSystem(4) { Density = -1f }.Density);
        }
    }
}
