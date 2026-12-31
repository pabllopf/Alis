using System;
using Alis.Extension.Graphic.Sfml.Audios;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Covers the managed sound buffer recorder sample accumulator contract without
    ///     invoking native audio callbacks.
    /// </summary>
    public class SoundBufferRecorderCoverageTests
    {
        /// <summary>
        ///     Verifies the managed sample lifecycle methods execute against an uninitialized
        ///     recorder and surface missing accumulator state rather than invoking native code.
        /// </summary>
        [Fact]
        public void ManagedSampleLifecycle_WithoutInitializedState_ThrowsNullReference()
        {
            SoundBufferRecorder recorder = NativeUnavailableScope.CreateWithoutConstructor<SoundBufferRecorder>();

            Assert.Null(recorder.SoundBuffer);
            Assert.Throws<NullReferenceException>(() => recorder.OnStart());
            Assert.Throws<NullReferenceException>(() => recorder.OnProcessSamples(new short[] { 1, 2 }));
            Assert.Throws<NullReferenceException>(() => recorder.OnStop());
        }
    }
}
