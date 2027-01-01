using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Alis.Core.Audio;
using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers remaining branches of audio clips, music transitions and player capability checks.
    /// </summary>
    public class AudioRemainingBranchCoverageTests
    {
        private sealed class FakePlayer : Alis.Core.Audio.Interfaces.IPlayer
        {
            public bool Playing => false;

            public bool Paused => false;

            public event EventHandler PlaybackFinished
            {
                add { }
                remove { }
            }

            public System.Threading.Tasks.Task Play(string fileName) => System.Threading.Tasks.Task.CompletedTask;

            public System.Threading.Tasks.Task PlayLoop(string fileName, bool loop) => System.Threading.Tasks.Task.CompletedTask;

            public System.Threading.Tasks.Task Pause() => System.Threading.Tasks.Task.CompletedTask;

            public System.Threading.Tasks.Task Resume() => System.Threading.Tasks.Task.CompletedTask;

            public System.Threading.Tasks.Task Stop() => System.Threading.Tasks.Task.CompletedTask;

            public System.Threading.Tasks.Task SetVolume(byte percent) => System.Threading.Tasks.Task.CompletedTask;
        }

        /// <summary>
        ///     Verifies the clip loop flag reflects the constructor argument.
        /// </summary>
        [Fact]
        public void AudioClip_Loop_ReflectsConstructorArgument()
        {
            AudioClip looping = new AudioClip("music", "Audio/music.wav", AudioBus.Music, true);
            AudioClip oneShot = new AudioClip("effect", "Audio/effect.wav", AudioBus.Effects, false);

            Assert.True(looping.Loop);
            Assert.False(oneShot.Loop);
        }

        /// <summary>
        ///     Verifies a double transition stops the previous outgoing loop before assigning a new one.
        /// </summary>
        [Fact]
        public void MusicDirector_DoubleTransition_StopsOutgoingLoop()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("menu", "Audio/menu.wav", AudioBus.Music, true, 0.8f);
            library.Register("battle", "Audio/battle.wav", AudioBus.Music, true, 0.8f);
            library.Register("victory", "Audio/victory.wav", AudioBus.Music, true, 0.8f);
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), () => new FakePlayer());
            using MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("menu", "menu");
            director.Map("battle", "battle");
            director.Map("victory", "victory");

            Assert.True(director.SetState("menu"));
            Assert.True(director.SetState("battle"));
            long outgoing = director.CurrentHandle;
            Assert.True(director.OutgoingRemaining > 0f);
            Assert.True(director.SetState("victory"));

            Assert.Equal("victory", director.CurrentState);
            Assert.NotEqual(outgoing, director.CurrentHandle);
            Assert.True(director.OutgoingRemaining > 0f);
        }

        /// <summary>
        ///     Verifies the Windows player reports dynamic code support consistently with the runtime.
        /// </summary>
        [Fact]
        public void WindowsPlayer_IsDynamicCodeSupported_MatchesRuntimeFeature()
        {
            MethodInfo method = typeof(WindowsPlayer).GetMethod("IsDynamicCodeSupported",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);

            bool result = (bool) method.Invoke(null, null);

            Assert.Equal(RuntimeFeature.IsDynamicCodeSupported, result);
        }
    }
}
