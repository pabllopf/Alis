//  --------------------------------------------------------------------------
//  File:ParticleSystemBranchCoverageTests.cs
//  Alis.Core.Graphic.Test - branch coverage for particle parameters and limits
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>
    ///     The particle system branch coverage tests class
    /// </summary>
    public class ParticleSystemBranchCoverageTests
    {
        /// <summary>
        ///     Tests that non-finite and negative scale values fall back to one
        /// </summary>
        [Fact]
        public void ScaleProperties_WithInvalidValues_FallBackToOne()
        {
            ParticleSystem system = new ParticleSystem(4)
            {
                Density = float.NaN,
                SizeScale = float.PositiveInfinity,
                LifeScale = float.NegativeInfinity,
                SpeedScale = float.NaN,
                OpacityScale = float.PositiveInfinity
            };

            Assert.Equal(1f, system.Density);
            Assert.Equal(1f, system.SizeScale);
            Assert.Equal(1f, system.LifeScale);
            Assert.Equal(1f, system.SpeedScale);
            Assert.Equal(1f, system.OpacityScale);
        }

        /// <summary>
        ///     Tests that negative active limit is ignored and zero limit drops requested particles
        /// </summary>
        [Fact]
        public void ActiveLimit_BoundaryValues_ControlEmission()
        {
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 2,
                SpeedMin = 1f,
                SpeedMax = 1f,
                LifeMin = 1f,
                LifeMax = 1f
            };
            ParticleSystem negative = new ParticleSystem(4) { ActiveLimit = -1 };
            Assert.True(negative.Emit(emitter));
            Assert.Equal(2, negative.Count);

            ParticleSystem zero = new ParticleSystem(4) { ActiveLimit = 0 };
            Assert.False(zero.Emit(emitter));
            Assert.Equal(2, zero.DroppedCount);
            Assert.Equal(0, zero.Count);
        }

        /// <summary>
        ///     Tests that reversed size bounds are swapped while emitting
        /// </summary>
        [Fact]
        public void Emit_WithReversedSizeRange_SwapsBounds()
        {
            ParticleSystem system = new ParticleSystem(4, 11u);
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 1,
                SpeedMin = 1f,
                SpeedMax = 1f,
                LifeMin = 1f,
                LifeMax = 1f,
                SizeStartMin = 3f,
                SizeStartMax = 1f,
                SizeEndMin = 3f,
                SizeEndMax = 1f
            };

            Assert.True(system.Emit(emitter));

            Particle particle = system.Particles[0];
            Assert.InRange(particle.SizeStart, 1f, 3f);
            Assert.InRange(particle.SizeEnd, 1f, 3f);
        }

        /// <summary>
        ///     Tests that a particle with zero max life reports normalized age one
        /// </summary>
        [Fact]
        public void Particle_WithZeroMaxLife_ReportsNormalizedAgeOne()
        {
            Particle particle = new Particle
            {
                Life = 1f,
                MaxLife = 0f,
                SizeStart = 1f,
                SizeEnd = 2f,
                StartColor = new Color(10, 20, 30, 40),
                EndColor = new Color(50, 60, 70, 80)
            };

            Assert.Equal(1f, particle.NormalizedAge);
            Assert.Equal(2f, particle.CurrentSize);
            Assert.Equal(new Color(50, 60, 70, 80), particle.CurrentColor);
        }
    }
}
