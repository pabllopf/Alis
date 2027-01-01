using System;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>
    ///     Covers argument validation for <see cref="ParticleSystem" /> emission.
    /// </summary>
    public class ParticleSystemNullEmitterCoverageTests
    {
        /// <summary>
        ///     Verifies emitting with a null emitter throws without mutating emission counters.
        /// </summary>
        [Fact]
        public void Emit_WithNullEmitter_ThrowsArgumentNullException()
        {
            ParticleSystem system = new ParticleSystem(4, 17u);

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => system.Emit(null));

            Assert.Equal("emitter", exception.ParamName);
            Assert.Equal(0, system.Count);
            Assert.Equal(0, system.EmittedCount);
            Assert.Equal(0, system.DroppedCount);
        }
    }
}
