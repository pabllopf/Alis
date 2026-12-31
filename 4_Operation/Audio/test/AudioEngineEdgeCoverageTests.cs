using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers edge branches of <see cref="AudioEngine" /> including argument guards,
    ///     voice-less clips, pooling fallback, refresh skips and player failure tolerance.
    /// </summary>
    public class AudioEngineEdgeCoverageTests
    {
        private sealed class TestPlayer : IPlayer
        {
            public bool FaultStart { get; set; }
            public bool FaultVolume { get; set; }
            public bool FaultStopTask { get; set; }
            public bool ThrowStop { get; set; }
            public bool LastWasLoop { get; private set; }
            public int StopCalls { get; private set; }
            public int VolumeCalls { get; private set; }
            public byte LastVolume { get; private set; }
            public bool Playing { get; private set; }
            public bool Paused { get; private set; }
            public event EventHandler PlaybackFinished;

            public Task Play(string fileName)
            {
                LastWasLoop = false;
                Playing = !FaultStart;
                return FaultStart ? Task.FromException(new InvalidOperationException("start")) : Task.CompletedTask;
            }

            public Task PlayLoop(string fileName, bool loop)
            {
                LastWasLoop = true;
                Playing = !FaultStart;
                return FaultStart ? Task.FromException(new InvalidOperationException("loop")) : Task.CompletedTask;
            }

            public Task Pause()
            {
                Paused = true;
                return Task.CompletedTask;
            }

            public Task Resume()
            {
                Paused = false;
                return Task.CompletedTask;
            }

            public Task Stop()
            {
                if (ThrowStop)
                {
                    throw new InvalidOperationException("stop");
                }

                StopCalls++;
                Playing = false;
                Paused = false;
                if (FaultStopTask)
                {
                    return Task.FromException(new InvalidOperationException("stop"));
                }

                return Task.CompletedTask;
            }

            public Task SetVolume(byte percent)
            {
                VolumeCalls++;
                LastVolume = percent;
                return FaultVolume ? Task.FromException(new InvalidOperationException("volume")) : Task.CompletedTask;
            }

            public void Finish()
            {
                Playing = false;
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            }
        }

        private sealed class TestBackend
        {
            public readonly List<TestPlayer> Players = new List<TestPlayer>();
            public Func<TestPlayer> Configure { get; set; }

            public IPlayer Create()
            {
                TestPlayer player = Configure != null ? Configure() : new TestPlayer();
                Players.Add(player);
                return player;
            }
        }

        private static AudioLibrary CreateLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register(new AudioClip("one", "Audio/one.wav", AudioBus.Effects, false, 1f, 0f, 10, 1));
            library.Register(new AudioClip("loop", "Audio/loop.wav", AudioBus.Music, true, 1f, 0f, 10, 10));
            library.Register(new AudioClip("done", "Audio/done.wav", AudioBus.Music, true, 1f, 0f, 10, 10));
            library.Register(new AudioClip("reuse", "Audio/reuse.wav", AudioBus.Effects, false, 1f, 0f, 1, 5));
            return library;
        }

        /// <summary>
        ///     Verifies constructor validation, disabled-engine guards and safe empty operations.
        /// </summary>
        [Fact]
        public void GuardsAndEmptyOperations_HandleInvalidInputsAndDisposal()
        {
            Assert.Throws<ArgumentNullException>(() => new AudioEngine(null, new AudioMixer()));
            Assert.Throws<ArgumentNullException>(() => new AudioEngine(new AudioLibrary(), null));

            AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), () => new TestPlayer(), 0);
            Assert.Equal(1, engine.MaxVoices);
            Assert.NotNull(engine.Library);
            Assert.NotNull(engine.Mixer);
            Assert.False(engine.StopHandle(0));
            Assert.False(engine.StopHandle(-5));
            Assert.Equal(0, engine.Stop(null));
            Assert.Equal(0, engine.Stop("  "));
            Assert.False(engine.IsHandleActive(0));
            Assert.False(engine.IsPlaying(null));
            Assert.False(engine.IsPlaying("   "));

            engine.Update(float.NaN);
            engine.Update(-2f);
            Assert.Equal(0f, engine.Clock, 4);
            engine.Update(0.25f);
            Assert.Equal(0.25f, engine.Clock, 4);

            engine.Dispose();
            engine.Dispose();
            Assert.Equal(0, engine.Play("one"));
            Assert.Equal(0, engine.StartLoop("loop"));
        }

        /// <summary>
        ///     Verifies gain clamping, positional attenuation edge cases, refresh skips and
        ///     handle tracking across finished voices.
        /// </summary>
        [Fact]
        public void PlaybackVolumesRefreshAndHandleTracking_CoverEdgeBranches()
        {
            AudioLibrary library = CreateLibrary();
            AudioMixer mixer = new AudioMixer();
            mixer.SetVolume(AudioBus.Music, 1f);
            mixer.SetVolume(AudioBus.Effects, 1f);
            TestBackend backend = new TestBackend();
            using AudioEngine engine = new AudioEngine(library, mixer, backend.Create);

            Assert.Equal(0, engine.Play("one", float.NaN));
            Assert.Equal(0, engine.Play("one", -2f));
            long clamped = engine.Play("one", 2f);
            Assert.True(clamped > 0);
            TestPlayer onePlayer = backend.Players[0];
            Assert.False(onePlayer.LastWasLoop);

            long loop = engine.StartLoop("loop");
            Assert.True(loop > 0);
            TestPlayer loopPlayer = backend.Players[1];
            engine.RefreshLoopVolumes();
            Assert.Equal(1, onePlayer.VolumeCalls);
            Assert.Equal((byte) 100, onePlayer.LastVolume);
            Assert.Equal(1, loopPlayer.VolumeCalls);

            mixer.SetMuted(AudioBus.Music, true);
            engine.RefreshLoopVolumes();
            mixer.SetMuted(AudioBus.Music, false);
            engine.RefreshLoopVolumes();
            engine.RefreshLoopVolumes();
            Assert.Equal((byte) 100, loopPlayer.LastVolume);
            Assert.Equal(3, loopPlayer.VolumeCalls);

            long finishedLoop = engine.StartLoop("done");
            Assert.True(finishedLoop > 0);
            backend.Players[2].Finish();
            engine.RefreshLoopVolumes();
            Assert.False(engine.IsHandleActive(finishedLoop));

            Assert.True(engine.IsHandleActive(loop));
            Assert.True(engine.IsHandleActive(clamped));
            Assert.False(engine.IsHandleActive(9999));
            onePlayer.Finish();
            Assert.False(engine.IsHandleActive(clamped));
            Assert.True(engine.StopHandle(clamped));
            Assert.Equal(0, engine.Stop("missing"));
            Assert.Equal(0, engine.StopBus(AudioBus.Voices));

            Assert.Equal(0, engine.PlayAt("one", 0f, 0f, 0f, 0f, 10f, -1f));
            long positional = engine.PlayAt("one", 0f, 0f, 0f, 0f, 10f, 2f);
            Assert.True(positional > 0);
            engine.StopAll();
            Assert.Equal(0, engine.ActiveVoices);
        }

        /// <summary>
        ///     Verifies pool saturation failure when no lower-priority candidate exists and
        ///     successful stealing while loop and finished voices are skipped.
        /// </summary>
        [Fact]
        public void VoiceStealing_CoversSkipBranchesAndNoCandidateFailure()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register(new AudioClip("loop", "Audio/loop.wav", AudioBus.Music, true, 1f, 0f, 5, 10));
            library.Register(new AudioClip("finished", "Audio/finished.wav", AudioBus.Effects, false, 1f, 0f, 5, 1));
            library.Register(new AudioClip("equal", "Audio/equal.wav", AudioBus.Effects, false, 1f, 0f, 5, 50));
            library.Register(new AudioClip("incoming", "Audio/incoming.wav", AudioBus.Effects, false, 1f, 0f, 5, 50));
            library.Register(new AudioClip("higher", "Audio/higher.wav", AudioBus.Effects, false, 1f, 0f, 5, 60));
            TestBackend backend = new TestBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create, 3);

            Assert.True(engine.StartLoop("loop") > 0);
            Assert.True(engine.Play("finished") > 0);
            backend.Players[1].Finish();
            Assert.True(engine.Play("equal") > 0);
            Assert.Equal(0, engine.Play("incoming"));
            Assert.True(engine.Play("higher") > 0);
            Assert.False(engine.IsPlaying("equal"));
            Assert.True(engine.IsPlaying("higher"));
            Assert.True(engine.IsPlaying("loop"));
        }

        /// <summary>
        ///     Verifies finished voice counting, null player factories, and faulted player tasks.
        /// </summary>
        [Fact]
        public void FinishedVoiceCountingAndPlayerFailures_AreTolerated()
        {
            AudioLibrary library = CreateLibrary();
            TestBackend backend = new TestBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create);

            long first = engine.Play("reuse");
            Assert.True(first > 0);
            backend.Players[0].Finish();
            long second = engine.Play("reuse");
            Assert.True(second > 0);
            Assert.Equal(2, engine.ActiveVoices);

            using AudioEngine nullFactory = new AudioEngine(library, new AudioMixer(), () => null);
            Assert.Equal(0, nullFactory.Play("one"));

            TestBackend faultBackend = new TestBackend
            {
                Configure = () => new TestPlayer { FaultStart = true, FaultVolume = true, FaultStopTask = true }
            };
            using AudioEngine faultEngine = new AudioEngine(library, new AudioMixer(), faultBackend.Create);
            long faulted = faultEngine.Play("one");
            Assert.True(faulted > 0);
            Assert.False(faultEngine.IsHandleActive(faulted));
            faultEngine.StopAll();

            TestBackend throwingStopBackend = new TestBackend
            {
                Configure = () => new TestPlayer { ThrowStop = true }
            };
            using AudioEngine throwingEngine = new AudioEngine(library, new AudioMixer(), throwingStopBackend.Create);
            Assert.True(throwingEngine.Play("one") > 0);
            Assert.Null(Record.Exception(() => throwingEngine.StopAll()));
        }
    }
}
