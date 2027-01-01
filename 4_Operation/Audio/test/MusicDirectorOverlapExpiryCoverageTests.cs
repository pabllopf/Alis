using System;
using System.Threading.Tasks;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers positive overlap lifecycle and outgoing loop expiry in <see cref="MusicDirector" />.
    /// </summary>
    public class MusicDirectorOverlapExpiryCoverageTests
    {
        private sealed class StubPlayer : IPlayer
        {
            public bool Playing { get; private set; }

            public bool Paused { get; private set; }

            public event EventHandler PlaybackFinished
            {
                add { }
                remove { }
            }

            public Task Play(string fileName) => Task.CompletedTask;

            public Task PlayLoop(string fileName, bool loop) => Task.CompletedTask;

            public Task Pause() => Task.CompletedTask;

            public Task Resume() => Task.CompletedTask;

            public Task Stop() => Task.CompletedTask;

            public Task SetVolume(byte percent) => Task.CompletedTask;
        }

        /// <summary>
        ///     Verifies an active outgoing loop overlaps the new loop and is stopped once the overlap elapses.
        /// </summary>
        [Fact]
        public void SetStateAndUpdate_PositiveOverlap_StopsOutgoingLoopAfterOverlapElapses()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("menu", "Audio/menu.wav", AudioBus.Music, true, 0.8f);
            library.Register("battle", "Audio/battle.wav", AudioBus.Music, true, 0.8f);
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), () => new StubPlayer());
            using MusicDirector director = new MusicDirector(engine, 0.5f);
            director.Map("menu", "menu");
            director.Map("battle", "battle");

            Assert.True(director.SetState("menu"));
            long outgoingHandle = director.CurrentHandle;
            Assert.True(director.SetState("battle"));
            long currentHandle = director.CurrentHandle;

            Assert.NotEqual(outgoingHandle, currentHandle);
            Assert.Equal(0.5f, director.OutgoingRemaining, 4);
            Assert.True(engine.IsHandleActive(outgoingHandle));
            Assert.Equal(2, engine.ActiveVoices);

            director.Update(0.2f);

            Assert.Equal(0.3f, director.OutgoingRemaining, 4);
            Assert.True(engine.IsHandleActive(outgoingHandle));

            director.Update(0.3f);

            Assert.Equal(0f, director.OutgoingRemaining, 4);
            Assert.False(engine.IsHandleActive(outgoingHandle));
            Assert.True(engine.IsHandleActive(currentHandle));
            Assert.Equal(1, engine.ActiveVoices);
        }
    }
}
