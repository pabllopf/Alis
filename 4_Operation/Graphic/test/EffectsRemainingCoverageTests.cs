using System;
using System.Reflection;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers camera finiteness checks and live-particle compaction of the effects helpers.
    /// </summary>
    public class EffectsRemainingCoverageTests
    {
        /// <summary>
        ///     Verifies the finite predicate rejects NaN and infinity while accepting finite values.
        /// </summary>
        [Fact]
        public void WorldEffectsRenderer_IsFinite_RejectsNaNInfinityAndAcceptsFinite()
        {
            MethodInfo isFinite = typeof(WorldEffectsRenderer).GetMethod("IsFinite",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(isFinite);

            Assert.False((bool) isFinite.Invoke(null, new object[] { float.NaN }));
            Assert.False((bool) isFinite.Invoke(null, new object[] { float.PositiveInfinity }));
            Assert.False((bool) isFinite.Invoke(null, new object[] { float.NegativeInfinity }));
            Assert.True((bool) isFinite.Invoke(null, new object[] { 1f }));
        }

        /// <summary>
        ///     Verifies updating a system where an earlier particle expires compacts the surviving
        ///     particle into the freed slot.
        /// </summary>
        [Fact]
        public void ParticleSystem_Update_CompactsSurvivingParticleAfterEarlierExpiry()
        {
            ParticleSystem system = new ParticleSystem(4, 7u);
            ParticleEmitter shortEmitter = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(1f, 2f),
                SpeedMin = 0f,
                SpeedMax = 0f,
                SpreadDegrees = 0f,
                LifeMin = 0.1f,
                LifeMax = 0.1f
            };
            ParticleEmitter longEmitter = new ParticleEmitter
            {
                Count = 1,
                Position = new Vector2F(5f, 6f),
                SpeedMin = 0f,
                SpeedMax = 0f,
                SpreadDegrees = 0f,
                LifeMin = 2f,
                LifeMax = 2f
            };
            Assert.True(system.Emit(shortEmitter));
            Assert.True(system.Emit(longEmitter));

            system.Update(1f);

            Assert.Equal(1, system.Count);
            Particle survivor = system.Particles[0];
            Assert.Equal(5f, survivor.Position.X, 4);
            Assert.Equal(6f, survivor.Position.Y, 4);
            Assert.Equal(1f, survivor.Life, 4);
        }
    }
}
