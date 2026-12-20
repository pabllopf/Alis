// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioEngineTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>Tests the reusable mixer, clip library, audio engine and music director.</summary>
    public class AudioEngineTests
    {
        /// <summary>Mixer clamps values and applies master/bus mute to effective gains.</summary>
        [Fact]
        public void MixerShouldClampVolumesAndApplyMuting()
        {
            AudioMixer mixer = new AudioMixer();
            int changes = 0;
            mixer.Changed += (sender, bus) => changes++;

            mixer.SetVolume(AudioBus.Music, 2.5f);
            mixer.SetVolume(AudioBus.Effects, -3f);
            mixer.SetVolume(AudioBus.Master, 0.5f);
            Assert.Equal(1f, mixer.GetVolume(AudioBus.Music));
            Assert.Equal(0f, mixer.GetVolume(AudioBus.Effects));
            Assert.Equal(0.5f, mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0.5f, mixer.GetEffectiveVolume(AudioBus.Master), 3);

            mixer.SetMuted(AudioBus.Music, true);
            Assert.True(mixer.IsMuted(AudioBus.Music));
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.4f, mixer.GetEffectiveVolume(AudioBus.Voices), 3);

            mixer.SetMuted(AudioBus.Master, true);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.True(changes >= 5);

            int before = changes;
            mixer.SetVolume(AudioBus.Music, 1f);
            mixer.SetMuted(AudioBus.Master, true);
            Assert.Equal(before, changes);

            mixer.Configure(1f, 0.6f, 0.7f, 0.8f, 0.9f, false, false, true, false, true);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Voices), 3);
            Assert.Equal(0.6f, mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.8f, mixer.GetEffectiveVolume(AudioBus.Effects), 3);

            mixer.Reset();
            Assert.Equal(0.8f, mixer.GetVolume(AudioBus.Music), 3);
            Assert.False(mixer.IsMuted(AudioBus.Ambience));
            Assert.Throws<ArgumentOutOfRangeException>(() => mixer.SetVolume((AudioBus) 99, 1f));
        }

        /// <summary>Library validates duplicates and resolves ids case-insensitively.</summary>
        [Fact]
        public void LibraryShouldRegisterLookupAndRejectDuplicates()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register(new AudioClip("ui.click", "Audio/Sfx/click.wav", AudioBus.Effects, false, 0.9f, 0.05f, 2, 10));
            Assert.Equal(1, library.Count);
            Assert.True(library.TryGet("UI.CLICK", out AudioClip clip));
            Assert.Equal("Audio/Sfx/click.wav", clip.Resource);
            Assert.Equal(0.9f, clip.BaseVolume, 3);
            Assert.Throws<InvalidOperationException>(() => library.Register("ui.click", "Audio/Sfx/other.wav"));
            Assert.False(library.TryGet("missing", out _));
            Assert.False(library.TryGet("", out _));
            Assert.True(library.Remove("ui.click"));
            Assert.False(library.Remove("ui.click"));
            Assert.Throws<ArgumentNullException>(() => library.Register((AudioClip) null));
            Assert.Throws<ArgumentException>(() => new AudioClip("", "a.wav"));
            Assert.Throws<ArgumentException>(() => new AudioClip("id", ""));
            AudioClip clamped = new AudioClip("id", "a.wav", AudioBus.Music, true, 5f, -2f, 0, 5);
            Assert.Equal(1f, clamped.BaseVolume);
            Assert.Equal(0f, clamped.CooldownSeconds);
            Assert.Equal(1, clamped.MaxInstances);
        }

        /// <summary>One-shot playback applies mixer gain, respects cooldown and concurrency limits.</summary>
        [Fact]
        public void EngineShouldPlayOneShotsWithCooldownAndInstanceLimit()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("hit", "Audio/Sfx/hit.wav", AudioBus.Effects, false, 0.5f, 0.2f, 2, 10);
            AudioMixer mixer = new AudioMixer();
            mixer.Configure(0.5f, 0.8f, 0.8f, 0.8f, 0.8f, false, false, false, false, false);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, mixer, backend.Create);

            long first = engine.Play("hit");
            Assert.True(first > 0);
            Assert.Equal(1, backend.Players.Count);
            Assert.Equal("Audio/Sfx/hit.wav", backend.Players[0].LastPlay);
            Assert.Equal((byte) 20, backend.Players[0].Volumes[backend.Players[0].Volumes.Count - 1]);
            Assert.True(engine.IsPlaying("hit"));
            Assert.Equal(1, engine.ActiveVoices);

            Assert.Equal(0, engine.Play("hit"));
            engine.Update(0.1f);
            Assert.Equal(0, engine.Play("hit"));
            engine.Update(0.11f);
            long second = engine.Play("hit");
            Assert.True(second > 0);
            Assert.Equal(2, engine.ActiveVoices);
            Assert.Equal(0, engine.Play("hit"));
            Assert.Equal(0, engine.Play("missing"));
        }

        /// <summary>Finished voices are released on update and their players stopped.</summary>
        [Fact]
        public void EngineShouldReleaseFinishedVoices()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("ping", "Audio/Sfx/ping.wav");
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create);
            engine.Play("ping");
            Assert.Equal(1, engine.ActiveVoices);
            backend.Players[0].Finish();
            engine.Update(0.016f);
            Assert.Equal(0, engine.ActiveVoices);
            Assert.False(engine.IsPlaying("ping"));
            Assert.True(backend.Players[0].StopCalls > 0);
        }

        /// <summary>Muted buses skip one-shot playback but still allow silent loops to be tracked.</summary>
        [Fact]
        public void EngineShouldRespectBusMute()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("click", "Audio/Sfx/click.wav", AudioBus.Effects);
            library.Register("theme", "Audio/Music/theme.wav", AudioBus.Music, true);
            AudioMixer mixer = new AudioMixer();
            mixer.SetMuted(AudioBus.Effects, true);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, mixer, backend.Create);
            Assert.Equal(0, engine.Play("click"));
            Assert.Equal(0, backend.Players.Count);

            long loop = engine.StartLoop("theme");
            Assert.True(loop > 0);
            Assert.True(backend.Players[0].LastWasLoop);
            Assert.Equal((byte) 80, backend.Players[0].Volumes[backend.Players[0].Volumes.Count - 1]);

            mixer.SetMuted(AudioBus.Music, true);
            mixer.SetMuted(AudioBus.Music, false);
            mixer.SetVolume(AudioBus.Music, 0.25f);
            engine.RefreshLoopVolumes();
            Assert.Equal((byte) 25, backend.Players[0].Volumes[backend.Players[0].Volumes.Count - 1]);
            Assert.True(engine.StopHandle(loop));
            Assert.False(engine.StopHandle(loop));
            Assert.Equal(0, engine.ActiveVoices);
            Assert.True(backend.Players[0].StopCalls > 0);
        }

        /// <summary>Loops can be stopped by clip, by bus or all at once.</summary>
        [Fact]
        public void EngineShouldStopByClipBusAndAll()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("a", "Audio/a.wav", AudioBus.Music, true);
            library.Register("b", "Audio/b.wav", AudioBus.Ambience, true);
            library.Register("c", "Audio/c.wav", AudioBus.Effects);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create);
            engine.StartLoop("a");
            engine.StartLoop("b");
            engine.Play("c");
            Assert.Equal(3, engine.ActiveVoices);
            Assert.Equal(1, engine.Stop("a"));
            Assert.Equal(1, engine.StopBus(AudioBus.Effects));
            Assert.Equal(1, engine.ActiveVoices);
            engine.StopAll();
            Assert.Equal(0, engine.ActiveVoices);
            Assert.Equal(3, backend.Players.Count);
            Assert.All(backend.Players, p => Assert.True(p.StopCalls > 0));
        }

        /// <summary>Positional attenuation is smooth, reaches zero at range and starts only when audible.</summary>
        [Fact]
        public void EngineShouldAttenuatePositionalOneShots()
        {
            Assert.Equal(1f, AudioEngine.Attenuation(0f, 10f), 3);
            Assert.Equal(0.5f, AudioEngine.Attenuation(5f, 10f), 3);
            Assert.Equal(0f, AudioEngine.Attenuation(10f, 10f), 3);
            Assert.Equal(0f, AudioEngine.Attenuation(2f, 0f), 3);

            AudioLibrary library = new AudioLibrary();
            library.Register("clash", "Audio/Sfx/clash.wav", AudioBus.Effects, false, 1f, 0f, 4, 10);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create);
            Assert.Equal(0, engine.PlayAt("clash", 30f, 0f, 0f, 0f, 12f));
            Assert.Equal(0, engine.PlayAt("clash", 0f, 10f, 0f, 0f, 10f));
            // distance = 10, radius = 20 -> attenuation 0.5, gain 0.5, effects bus 0.8 -> 20% volume.
            long mid = engine.PlayAt("clash", 6f, 8f, 0f, 0f, 20f, 0.5f);
            Assert.True(mid > 0);
            Assert.Equal((byte) 20, backend.Players[0].Volumes[backend.Players[0].Volumes.Count - 1]);
            long close = engine.PlayAt("clash", 0f, 0f, 0f, 0f, 10f, 1f);
            Assert.True(close > 0);
            Assert.Equal((byte) 80, backend.Players[1].Volumes[backend.Players[1].Volumes.Count - 1]);
        }

        /// <summary>When the pool is saturated, higher priority clips steal lower priority one-shots.</summary>
        [Fact]
        public void EngineShouldStealLowPriorityVoicesWhenPoolIsFull()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("low", "Audio/low.wav", AudioBus.Effects, false, 1f, 0f, 4, 1);
            library.Register("high", "Audio/high.wav", AudioBus.Effects, false, 1f, 0f, 4, 50);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create, 1);
            Assert.True(engine.Play("low") > 0);
            Assert.Equal(0, engine.Play("low"));
            Assert.Equal(0, engine.Play("low"));
            long high = engine.Play("high");
            Assert.True(high > 0);
            Assert.Equal(1, engine.ActiveVoices);
            Assert.False(engine.IsPlaying("low"));
            Assert.True(engine.IsPlaying("high"));
            Assert.True(backend.Players[0].StopCalls > 0);
        }

        /// <summary>Player factory failures are tolerated and reported as a skipped voice.</summary>
        [Fact]
        public void EngineShouldHandlePlayerFactoryFailuresAndDisposal()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("x", "Audio/x.wav");
            AudioEngine engine = new AudioEngine(library, new AudioMixer(), () => throw new InvalidOperationException("boom"));
            Assert.Equal(0, engine.Play("x"));
            engine.Dispose();
            Assert.Equal(0, engine.Play("x"));
        }

        /// <summary>Music director switches states with overlap and stops the outgoing loop afterwards.</summary>
        [Fact]
        public void MusicDirectorShouldSwitchStatesWithOverlap()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("menu", "Audio/menu.wav", AudioBus.Music, true, 0.8f);
            library.Register("battle", "Audio/battle.wav", AudioBus.Music, true, 0.8f);
            FakeBackend backend = new FakeBackend();
            using AudioEngine engine = new AudioEngine(library, new AudioMixer(), backend.Create);
            using MusicDirector director = new MusicDirector(engine, 1f);
            director.Map("menu", "menu");
            director.Map("battle", "battle");

            Assert.False(director.SetState("unknown"));
            Assert.True(director.SetState("menu"));
            Assert.Equal("menu", director.CurrentState);
            Assert.True(director.IsPlaying);
            Assert.Equal(1, engine.ActiveVoices);
            Assert.False(director.SetState("menu"));

            Assert.True(director.SetState("battle"));
            Assert.Equal("battle", director.CurrentState);
            Assert.Equal(2, engine.ActiveVoices);
            Assert.Equal(1f, director.OutgoingRemaining, 3);
            Assert.Equal("Audio/battle.wav", backend.Players[1].LastPlay);

            director.Update(0.4f);
            Assert.Equal(2, engine.ActiveVoices);
            director.Update(0.7f);
            director.Update(0f);
            Assert.Equal(1, engine.ActiveVoices);
            Assert.True(backend.Players[0].StopCalls > 0);
            Assert.True(engine.IsPlaying("battle"));
            Assert.True(director.IsPlaying);

            director.Stop();
            Assert.Equal(string.Empty, director.CurrentState);
            Assert.Equal(0, engine.ActiveVoices);
        }

        /// <summary>Fake platform backend recording calls from the engine.</summary>
        private sealed class FakeBackend
        {
            /// <summary>Players created so far.</summary>
            public readonly List<FakePlayer> Players = new List<FakePlayer>();

            /// <summary>Creates a fake player.</summary>
            public IPlayer Create()
            {
                FakePlayer player = new FakePlayer();
                Players.Add(player);
                return player;
            }
        }

        /// <summary>In-memory IPlayer implementation for deterministic tests.</summary>
        private sealed class FakePlayer : IPlayer
        {
            /// <summary>Recorded resource passed to Play or PlayLoop.</summary>
            public string LastPlay = string.Empty;

            /// <summary>True when the last call was PlayLoop.</summary>
            public bool LastWasLoop;

            /// <summary>Recorded volume calls.</summary>
            public readonly List<byte> Volumes = new List<byte>();

            /// <summary>Number of Stop calls.</summary>
            public int StopCalls;

            /// <summary>Playback state.</summary>
            public bool Playing { get; private set; }

            /// <summary>Pause state.</summary>
            public bool Paused { get; private set; }

            /// <summary>Playback finished event.</summary>
            public event EventHandler PlaybackFinished;

            /// <summary>Starts one-shot playback.</summary>
            public Task Play(string fileName)
            {
                LastPlay = fileName;
                LastWasLoop = false;
                Playing = true;
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>Starts looped playback.</summary>
            public Task PlayLoop(string fileName, bool loop)
            {
                LastPlay = fileName;
                LastWasLoop = loop;
                Playing = true;
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>Marks playback paused.</summary>
            public Task Pause()
            {
                Paused = true;
                return Task.CompletedTask;
            }

            /// <summary>Marks playback resumed.</summary>
            public Task Resume()
            {
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>Stops playback.</summary>
            public Task Stop()
            {
                StopCalls++;
                Playing = false;
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>Records a volume change.</summary>
            public Task SetVolume(byte percent)
            {
                Volumes.Add(percent);
                return Task.CompletedTask;
            }

            /// <summary>Simulates natural playback completion.</summary>
            public void Finish()
            {
                Playing = false;
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
