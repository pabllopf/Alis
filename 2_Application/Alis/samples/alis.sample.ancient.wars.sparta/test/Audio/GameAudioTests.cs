//  --------------------------------------------------------------------------
//  File:GameAudioTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Alis.Sample.Ancient.Wars.Sparta.Game.Audio;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Audio
{
    /// <summary>Tests the sample audio catalogue and game audio facade.</summary>
    public class GameAudioTests
    {
        /// <summary>The catalogue registers every generated clip with the expected bus and loop rules.</summary>
        [Fact]
        public void CatalogShouldRegisterEveryOriginalClip()
        {
            AudioLibrary library = AudioCatalog.BuildLibrary();
            Assert.Equal(289, library.Count);
            int music = 0;
            int ambience = 0;
            int effects = 0;
            int voices = 0;
            HashSet<string> resources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AudioClip clip in library.Clips)
            {
                Assert.EndsWith(".wav", clip.Resource);
                Assert.True(resources.Add(clip.Resource), "Duplicate resource " + clip.Resource);
                Assert.True(clip.BaseVolume > 0f && clip.BaseVolume <= 1f);
                Assert.True(clip.MaxInstances >= 1);
                switch (clip.Bus)
                {
                    case AudioBus.Music:
                        music++;
                        Assert.True(clip.Loop);
                        Assert.True(clip.Priority >= 90);
                        break;
                    case AudioBus.Ambience:
                        ambience++;
                        Assert.True(clip.Loop);
                        break;
                    case AudioBus.Effects:
                        effects++;
                        Assert.False(clip.Loop);
                        break;
                    case AudioBus.Voices:
                        voices++;
                        Assert.False(clip.Loop);
                        break;
                }
            }

            Assert.Equal(10, music);
            Assert.Equal(3, ambience);
            Assert.Equal(70, effects);
            Assert.Equal(206, voices);
            Assert.True(library.TryGet("music.menu", out _));
            Assert.True(library.TryGet("amb.coast", out _));
            Assert.True(library.TryGet("sword.clash1", out _));
            Assert.True(library.TryGet("voice.hero.spartan", out _));
            Assert.True(library.TryGet("voice.unit.hoplite", out AudioClip hopliteSelectionVoice));
            Assert.Equal("Audio/Voice/Units/voice_unit_hoplite.wav", hopliteSelectionVoice.Resource);
            Assert.Equal("voice.unit.kara", AudioCatalog.UnitVoiceId("kara"));
            Assert.Equal("Audio/Voice/Units/voice_unit_kara.wav", AudioCatalog.UnitVoiceResource("kara"));
            Assert.Equal(string.Empty, AudioCatalog.UnitVoiceId(null));
            Assert.Equal(67, AudioCatalog.UnitVoiceIds.Length);
            Assert.True(library.TryGet("cinematic.thermopylae_1.es", out AudioClip spanishNarration));
            Assert.Equal("Audio/Voice/Cinematics/cine_thermopylae_1_es.wav", spanishNarration.Resource);
            Assert.Equal("loading.persia", AudioCatalog.LoadingMusicState("persia"));
            Assert.Equal("loading.persia", AudioCatalog.LoadingMusicState("persia_desert"));
            Assert.Equal("loading.egypt", AudioCatalog.LoadingMusicState("egypt_islands"));
            Assert.Equal("loading.persia", AudioCatalog.LoadingMusicStateForCampaign(1));
            Assert.Equal("loading.egypt", AudioCatalog.LoadingMusicStateForCampaign(2));
            Assert.Equal("loading.egypt", AudioCatalog.LoadingMusicState("egypt"));
            Assert.Equal("amb.desert", AudioCatalog.AmbienceForMission("persia"));
            Assert.Equal("amb.nile", AudioCatalog.AmbienceForMission("egypt"));
            Assert.Equal("persian", AudioCatalog.VoiceSuffix(1));
            Assert.Equal("egyptian", AudioCatalog.VoiceSuffix(2));
            Assert.Equal("spartan", AudioCatalog.VoiceSuffix(3));
        }

        /// <summary>GameAudio applies profile settings, switches adaptive music and routes voices.</summary>
        [Fact]
        public void GameAudioShouldApplyProfileAndDriveMusicAmbienceAndVoices()
        {
            FakeBackend backend = new FakeBackend();
            PlayerProfile profile = new PlayerProfile
            {
                MasterVolume = 0.5f,
                MusicVolume = 0.6f,
                AmbienceVolume = 0.7f,
                SfxVolume = 0.4f,
                VoicesVolume = 0.8f,
                SfxMuted = false
            };
            using GameAudio audio = new GameAudio(profile, backend.Create);
            Assert.True(audio.Enabled);
            Assert.Equal(0.3f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.35f, audio.Mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0.4f, audio.Mixer.GetEffectiveVolume(AudioBus.Voices), 3);

            audio.SetMusic(AudioCatalog.StateMenu);
            Assert.Equal(AudioCatalog.StateMenu, audio.CurrentMusicState);
            Assert.True(audio.Music.IsPlaying);
            Assert.Equal(1, audio.Engine.ActiveVoices);
            Assert.True(backend.Players[0].LastWasLoop);
            Assert.Equal("Audio/Music/music_menu.wav", backend.Players[0].LastPlay);

            audio.SetMusic(AudioCatalog.StateCalm);
            Assert.Equal(AudioCatalog.StateCalm, audio.CurrentMusicState);
            Assert.Equal(2, audio.Engine.ActiveVoices);
            audio.Update(0.4f);
            Assert.Equal(2, audio.Engine.ActiveVoices);
            audio.Update(0.5f);
            audio.Update(0.05f);
            Assert.Equal(1, audio.Engine.ActiveVoices);
            Assert.True(backend.Players[0].StopCalls > 0);

            audio.SetAmbience("amb.coast");
            Assert.Equal("amb.coast", audio.CurrentAmbience);
            Assert.Equal(2, audio.Engine.ActiveVoices);
            Assert.Equal("Audio/Ambience/amb_coast.wav", backend.Players[2].LastPlay);

            profile.Muted = true;
            audio.ApplyProfile(profile);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            // RefreshLoopVolumes applies the new mixer to looping voices.
            Assert.Equal((byte) 0, backend.Players[1].Volumes[backend.Players[1].Volumes.Count - 1]);

            profile.Muted = false;
            profile.SfxMuted = true;
            audio.ApplyProfile(profile);
            int playersBefore = backend.Players.Count;
            audio.PlayUi("ui.click");
            Assert.Equal(playersBefore, backend.Players.Count);
            profile.SfxMuted = false;
            audio.ApplyProfile(profile);
            audio.PlayUi("ui.click");
            Assert.Equal(playersBefore + 1, backend.Players.Count);

            audio.PlayAck(0, false, false, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/voice_spartan_ack1.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.PlayAck(1, true, false, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/voice_hero_persian.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.PlaySelectVoice(2, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/voice_egyptian_select.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.PlayAttackVoice(2, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/voice_egyptian_attack.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.PlayNarration("cinematic.thermopylae_1.fr", 0.9f);
            Assert.Equal("Audio/Voice/Cinematics/cine_thermopylae_1_fr.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            Assert.True(audio.IsNarrationPlaying);
            audio.PlayNarration("cinematic.thermopylae_2.es", 0.9f);
            Assert.Equal("Audio/Voice/Cinematics/cine_thermopylae_2_es.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.StopNarration();
            Assert.False(audio.IsNarrationPlaying);

            audio.StopAmbience();
            Assert.Equal(string.Empty, audio.CurrentAmbience);
            audio.SetAmbience("amb.nile");
            audio.SetAmbience("amb.nile");
            Assert.Equal("amb.nile", audio.CurrentAmbience);
            audio.Dispose();
            Assert.Equal(0, audio.Engine.ActiveVoices);
        }

        /// <summary>Every unit owns a distinct short selection voice, throttled by a global gap.</summary>
        [Fact]
        public void UnitSelectionVoicesShouldBeCustomShortAndThrottled()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            Assert.Equal(database.Units.Count, AudioCatalog.UnitVoiceIds.Length);
            Assert.Equal(database.Units.Count, AudioCatalog.UnitVoiceIds.Distinct().Count());
            Assert.True(AudioCatalog.UnitVoiceIds.ToHashSet().SetEquals(database.Units.Select(unit => unit.Id)));
            foreach (string unitId in AudioCatalog.UnitVoiceIds)
            {
                using Stream stream = AssetRegistry.GetResourceMemoryStreamByName(AudioCatalog.UnitVoiceResource(unitId));
                Assert.NotNull(stream);
                Assert.True(stream.Length > 1000, unitId + " selection voice should not be empty.");
                stream.Position = 0;
                byte[] header = new byte[44];
                int read = stream.Read(header, 0, header.Length);
                Assert.Equal(44, read);
                int sampleRate = BitConverter.ToInt32(header, 24);
                int dataBytes = BitConverter.ToInt32(header, 40);
                float duration = dataBytes / (float) (sampleRate * 2);
                Assert.InRange(duration, 0.08f, 0.5f);
            }

            FakeBackend backend = new FakeBackend();
            using GameAudio audio = new GameAudio(new PlayerProfile(), backend.Create);
            audio.PlayUnitSelectVoice("hoplite", 0, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/Units/voice_unit_hoplite.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            int playersBefore = backend.Players.Count;
            audio.PlayUnitSelectVoice("psiloi", 0, 10f, 10f, 10f, 10f);
            Assert.Equal(playersBefore, backend.Players.Count);
            audio.Update(GameAudio.UnitSelectVoiceGap + 0.05f);
            audio.PlayUnitSelectVoice("psiloi", 0, 10f, 10f, 10f, 10f);
            Assert.Equal("Audio/Voice/Units/voice_unit_psiloi.wav", backend.Players[backend.Players.Count - 1].LastPlay);
            audio.PlayNarration("cinematic.thermopylae_1.en", 0.9f);
            int beforeNarration = backend.Players.Count;
            audio.Update(GameAudio.UnitSelectVoiceGap + 0.05f);
            audio.PlayUnitSelectVoice("leonidas", 0, 10f, 10f, 10f, 10f);
            Assert.Equal(beforeNarration, backend.Players.Count);
        }

        /// <summary>A disabled facade creates no players and ignores requests.</summary>
        [Fact]
        public void DisabledGameAudioShouldStaySilent()
        {
            FakeBackend backend = new FakeBackend();
            using GameAudio audio = new GameAudio(new PlayerProfile(), backend.Create, false);
            Assert.False(audio.Enabled);
            audio.SetMusic(AudioCatalog.StateMenu);
            audio.SetAmbience("amb.coast");
            audio.PlayUi("ui.click");
            audio.PlayAt("ui.click", 0f, 0f, 0f, 0f, 10f);
            audio.Update(0.016f);
            Assert.Empty(backend.Players);
            Assert.Equal(string.Empty, audio.CurrentMusicState);
            Assert.Equal(string.Empty, audio.CurrentAmbience);
            audio.PlayAck(0, false, false, 0f, 0f, 0f, 0f);
            audio.PlayNarration("cinematic.thermopylae_1.en");
            audio.StopNarration();
            Assert.False(audio.IsNarrationPlaying);
            audio.Dispose();
        }

        /// <summary>In-memory backend recording players for tests.</summary>
        private sealed class FakeBackend
        {
            /// <summary>
            /// The fake player
            /// </summary>
            public readonly List<FakePlayer> Players = new List<FakePlayer>();

            /// <summary>
            /// Creates this instance
            /// </summary>
            /// <returns>The player</returns>
            public IPlayer Create()
            {
                FakePlayer player = new FakePlayer();
                Players.Add(player);
                return player;
            }
        }

        /// <summary>Minimal IPlayer implementation for tests.</summary>
        private sealed class FakePlayer : IPlayer
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string LastPlay = string.Empty;
            /// <summary>
            /// The last was loop
            /// </summary>
            public bool LastWasLoop;
            /// <summary>
            /// The list
            /// </summary>
            public readonly List<byte> Volumes = new List<byte>();
            /// <summary>
            /// The stop calls
            /// </summary>
            public int StopCalls;
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; private set; }
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            public event EventHandler PlaybackFinished;

            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName)
            {
                LastPlay = fileName;
                LastWasLoop = false;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop)
            {
                LastPlay = fileName;
                LastWasLoop = loop;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause()
            {
                Paused = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume()
            {
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop()
            {
                StopCalls++;
                Playing = false;
                Paused = false;
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
                return Task.CompletedTask;
            }

            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent)
            {
                Volumes.Add(percent);
                return Task.CompletedTask;
            }
        }
    }
}
