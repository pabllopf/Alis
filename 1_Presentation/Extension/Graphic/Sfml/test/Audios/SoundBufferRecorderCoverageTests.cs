using System;
using System.IO;
using System.Reflection;
using Alis.Extension.Graphic.Sfml.Audios;
using Alis.Extension.Graphic.Sfml.Test.Attributes;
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

        /// <summary>
        ///     Verifies ToString includes the nested sound buffer description after a buffer has
        ///     been assigned through the private recording field.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void ToString_WithAssignedSoundBuffer_DescribesNestedBuffer()
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(SoundBufferRecorderCoverageTests).Assembly.Location);
            string audioPath = Path.GetFullPath(Path.Combine(assemblyDirectory, "..", "..", "..", "..", "Assets", "AudioSample.wav"));
            using SoundBuffer buffer = new SoundBuffer(audioPath);
            using SoundBufferRecorder recorder = new SoundBufferRecorder();
            FieldInfo field = typeof(SoundBufferRecorder).GetField("mySoundBuffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(recorder, buffer);

            string description = recorder.ToString();

            Assert.Contains("[SoundBufferRecorder]", description);
            Assert.Contains("[SoundBuffer]", description);
            Assert.Contains("SampleRate(", description);
        }
    }
}
