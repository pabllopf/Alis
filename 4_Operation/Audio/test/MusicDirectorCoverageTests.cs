using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers validation, retry/backoff, overlap lifecycle, stopped-loop reactivation and
    ///     idempotent disposal of <see cref="MusicDirector" />.
    /// </summary>
    public class MusicDirectorCoverageTests
    {
        private sealed class FakePlayer : IPlayer
        {
            public bool Playing { get; private set; }
            public bool Paused { get; private set; }
            public int StopCalls { get; private set; }
            public event EventHandler PlaybackFinished
            {
                add { }
                remove { }
            }

            public Task Play(string fileName)
            {
                Playing = true;
                return Task.CompletedTask;
            }

            public Task PlayLoop(string fileName, bool loop)
            {
                Playing = true;
                return Task.CompletedTask;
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
                StopCalls++;
                Playing = false;
                Paused = false;
                return Task.CompletedTask;
            }

            public Task SetVolume(byte percent)
            {
                return Task.CompletedTask;
            }
        }

        private sealed class FakeBackend
        {
            public readonly List<FakePlayer> Players = new List<FakePlayer>();

            public IPlayer Create()
            {
                FakePlayer player = new FakePlayer();
                Players.Add(player);
                return player;
            }
        }

        private static AudioLibrary CreateLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("menu", "Audio/menu.wav", AudioBus.Music, true, 0.8f);
            library.Register("battle", "Audio/battle.wav", AudioBus.Music, true, 0.8f);
            return library;
        }

        /// <summary>
        ///     Verifies constructor argument validation and overlap clamping.
        /// </summary>
        [Fact]
        public void Constructor_ValidatesEngineAndClampsOverlap()
        {
            Assert.Throws<ArgumentNullException>(() => new MusicDirector(null));

            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            using MusicDirector negative = new MusicDirector(engine, -1f);
            using MusicDirector nan = new MusicDirector(engine, float.NaN);
            negative.Map("menu", "menu");
            nan.Map("menu", "menu");
            nan.Map("battle", "battle");

            Assert.True(negative.SetState("menu"));
            Assert.True(nan.SetState("menu"));
            Assert.True(nan.SetState("battle"));
            Assert.Equal(0f, negative.OutgoingRemaining, 4);
            Assert.Equal(0f, nan.OutgoingRemaining, 4);
            Assert.Equal("battle", nan.CurrentState);
        }

        /// <summary>
        ///     Verifies map validation and ignored set-state inputs.
        /// </summary>
        [Fact]
        public void MapAndSetState_ValidateEmptyInputsAndIgnoreUnknownOrDuplicateStates()
        {
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            using MusicDirector director = new MusicDirector(engine, 1f);

            Assert.Throws<ArgumentException>(() => director.Map(null, "menu"));
            Assert.Throws<ArgumentException>(() => director.Map(" ", "menu"));
            Assert.Throws<ArgumentException>(() => director.Map("menu", null));
            Assert.Throws<ArgumentException>(() => director.Map("menu", "  "));
            Assert.False(director.SetState(null));
            Assert.False(director.SetState(" "));
            Assert.False(director.SetState("unknown"));
            Assert.Equal(string.Empty, director.CurrentState);
            Assert.Equal(0, director.CurrentHandle);
            Assert.False(director.IsPlaying);

            director.Map("menu", "menu");
            Assert.True(director.SetState("menu"));
            Assert.False(director.SetState("menu"));
            Assert.True(director.IsPlaying);
        }

        /// <summary>
        ///     Verifies a previously stopped current loop can be restarted with the same state name.
        /// </summary>
        [Fact]
        public void SetState_WhenSameStateLoopStopped_RestartsLoop()
        {
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            using MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("menu", "menu");

            Assert.True(director.SetState("menu"));
            long firstHandle = director.CurrentHandle;
            Assert.True(engine.StopHandle(firstHandle));
            Assert.False(director.IsPlaying);

            Assert.True(director.SetState("menu"));
            Assert.NotEqual(firstHandle, director.CurrentHandle);
            Assert.True(director.IsPlaying);
        }

        /// <summary>
        ///     Verifies start-loop failures activate the retry delay and successful retry clears it.
        /// </summary>
        [Fact]
        public void SetState_WhenLoopStartFails_EnforcesRetryDelayUntilUpdateClearsIt()
        {
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            using MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("broken", "missing-clip");
            director.Map("menu", "menu");

            Assert.False(director.SetState("broken"));
            Assert.Equal(string.Empty, director.CurrentState);
            Assert.False(director.SetState("menu"));

            director.Update(float.NaN);
            Assert.False(director.SetState("menu"));
            director.Update(1.0f);
            Assert.False(director.SetState("menu"));
            director.Update(1.0f);
            director.Update(-2.0f);
            Assert.True(director.SetState("menu"));
            Assert.Equal("menu", director.CurrentState);
        }

        /// <summary>
        ///     Verifies transitions skip overlap when the previous handle is inactive and clamps update deltas.
        /// </summary>
        [Fact]
        public void SetStateAndUpdate_HandleInactiveOutgoingLoopAndClampDelta()
        {
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            using MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("menu", "menu");
            director.Map("battle", "battle");

            Assert.True(director.SetState("menu"));
            Assert.True(engine.StopHandle(director.CurrentHandle));
            Assert.True(director.SetState("battle"));
            Assert.Equal("battle", director.CurrentState);
            Assert.Equal(0f, director.OutgoingRemaining, 4);
            Assert.Equal(1, engine.ActiveVoices);

            director.Update(float.NaN);
            director.Update(-1f);
            director.Update(0f);
            director.Stop();
            Assert.Equal(string.Empty, director.CurrentState);
            Assert.Equal(0, director.CurrentHandle);
            Assert.Equal(0, engine.ActiveVoices);
        }

        /// <summary>
        ///     Verifies stop before playback and repeated disposal are safe and disposed director ignores states.
        /// </summary>
        [Fact]
        public void StopAndDispose_AreIdempotentAndDisposedDirectorIgnoresSetState()
        {
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(CreateLibrary(), new AudioMixer(), backend.Create);
            MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("menu", "menu");

            Assert.Null(Record.Exception(() => director.Stop()));
            Assert.False(director.IsPlaying);
            Assert.True(director.SetState("menu"));
            director.Dispose();
            Assert.False(director.IsPlaying);
            Assert.Null(Record.Exception(() => director.Dispose()));
            Assert.False(director.SetState("menu"));
            Assert.Equal(string.Empty, director.CurrentState);
        }
    }
}
