using System;
using System.Collections.Generic;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates audio clip catalogs, mixer buses, settings, voice engine and music director.
    /// </summary>
    internal static class AudioValidator
    {
        /// <summary>Creates the Audio validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "audio",
                "Alis.Core.Audio",
                "Audio clips, mixer buses, settings, voice engine, spatial attenuation and MusicDirector",
                new ValidationCheck(
                    "audio.library-mixer-settings",
                    "AudioLibrary registration, mixer buses/events, AudioSettings and AudioConfiguration work.",
                    ValidateLibraryMixerSettings),
                new ValidationCheck(
                    "audio.engine-voices",
                    "AudioEngine plays, loops, attenuates, limits voices, steals voices and refreshes loop volumes.",
                    ValidateEngineVoices),
                new ValidationCheck(
                    "audio.music-player",
                    "MusicDirector crossfades states and the Player/ISound wrapper exposes the platform contract.",
                    ValidateMusicAndPlayer));
        }

        /// <summary>
        /// Validates the library mixer settings
        /// </summary>
        private static void ValidateLibraryMixerSettings()
        {
            AudioLibrary library = new AudioLibrary();
            AssertEx.Equal(0, library.Count, "New library must be empty.");
            library.Register("hit", "audio/hit.wav", AudioBus.Effects, false, 0.8f, 0.25f, 2, 1);
            AssertEx.Equal(1, library.Count, "Register must add a clip.");
            AssertEx.True(library.TryGet("HIT", out AudioClip clip), "Library lookup must be case-insensitive.");
            AssertEx.Equal("audio/hit.wav", clip.Resource, "Clip resource mismatch.");
            AssertEx.Equal(AudioBus.Effects, clip.Bus, "Clip bus mismatch.");
            AssertEx.False(clip.Loop, "Clip loop flag mismatch.");
            AssertEx.Near(0.8f, clip.BaseVolume, 0.001f, "Clip base volume mismatch.");
            AssertEx.Near(0.25f, clip.CooldownSeconds, 0.001f, "Clip cooldown mismatch.");
            AssertEx.Equal(2, clip.MaxInstances, "Clip max instances mismatch.");
            AssertEx.Equal(1, clip.Priority, "Clip priority mismatch.");
            AssertEx.True(library.TryGet("missing", out AudioClip missing) == false && missing == null,
                "Missing clip lookup must return false/null.");
            AssertEx.Throws<InvalidOperationException>(() => library.Register("hit", "audio/duplicate.wav"),
                "Duplicate clip registration must throw.");
            AssertEx.Throws<ArgumentNullException>(() => library.Register((AudioClip) null),
                "Null clip registration must throw.");
            AssertEx.Throws<ArgumentException>(() => new AudioClip("", "x.wav"),
                "Empty clip id must throw.");
            AssertEx.Throws<ArgumentException>(() => new AudioClip("id", " "),
                "Empty clip resource must throw.");
            AudioClip clamped = new AudioClip("clamped", "a.wav", AudioBus.Music, true, 5f, -2f, 0, 9);
            AssertEx.Near(1f, clamped.BaseVolume, 0.001f, "Clip base volume must clamp to 1.");
            AssertEx.Near(0f, clamped.CooldownSeconds, 0.001f, "Negative clip cooldown must clamp to 0.");
            AssertEx.Equal(1, clamped.MaxInstances, "Clip max instances must clamp to at least 1.");
            AssertEx.True(library.Remove("hit"), "Remove must drop existing clips.");
            AssertEx.False(library.Remove("hit"), "Removing a missing clip must return false.");
            AssertEx.False(library.Remove(null), "Removing a null clip id must return false.");

            AudioMixer mixer = new AudioMixer();
            List<AudioBus> changed = new List<AudioBus>();
            mixer.Changed += (_, bus) => changed.Add(bus);
            AssertEx.Near(1f, mixer.GetVolume(AudioBus.Master), 0.001f, "Master default volume mismatch.");
            AssertEx.Near(0.8f, mixer.GetVolume(AudioBus.Music), 0.001f, "Music default volume mismatch.");
            AssertEx.False(mixer.IsMuted(AudioBus.Effects), "Buses must start unmuted.");
            mixer.SetVolume(AudioBus.Music, 0.5f);
            AssertEx.Near(0.5f, mixer.GetVolume(AudioBus.Music), 0.001f, "SetVolume mismatch.");
            AssertEx.Equal(1, changed.Count, "Mixer volume change must raise Changed.");
            mixer.SetVolume(AudioBus.Music, 0.5f);
            AssertEx.Equal(1, changed.Count, "No-op volume change must not raise Changed.");
            mixer.SetVolume(AudioBus.Effects, 2f);
            AssertEx.Near(1f, mixer.GetVolume(AudioBus.Effects), 0.001f, "Mixer volume must clamp to 1.");
            mixer.SetVolume(AudioBus.Ambience, float.NaN);
            AssertEx.Near(0f, mixer.GetVolume(AudioBus.Ambience), 0.001f, "NaN mixer volume must become 0.");
            mixer.SetMuted(AudioBus.Effects, true);
            AssertEx.True(mixer.IsMuted(AudioBus.Effects), "Mute flag must be set.");
            AssertEx.Near(0f, mixer.GetEffectiveVolume(AudioBus.Effects), 0.001f, "Muted bus effective volume must be 0.");
            AssertEx.Near(0.5f, mixer.GetEffectiveVolume(AudioBus.Music), 0.001f, "Music effective volume mismatch.");
            mixer.SetMuted(AudioBus.Master, true);
            AssertEx.Near(0f, mixer.GetEffectiveVolume(AudioBus.Music), 0.001f, "Master mute must silence every bus.");
            mixer.Reset();
            AssertEx.False(mixer.IsMuted(AudioBus.Master), "Reset must clear mutes.");
            AssertEx.Near(1f, mixer.GetVolume(AudioBus.Master), 0.001f, "Reset master volume mismatch.");
            AssertEx.Near(0.8f, mixer.GetVolume(AudioBus.Music), 0.001f, "Reset music volume mismatch.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => mixer.GetVolume((AudioBus) 99),
                "Invalid bus index must throw.");
            mixer.Configure(0.5f, 0.4f, 0.3f, 0.2f, 0.1f, false, false, true, false, false);
            AssertEx.Near(0.1f, mixer.GetEffectiveVolume(AudioBus.Effects), 0.001f, "Configure effective volume mismatch.");
            AssertEx.Near(0f, mixer.GetEffectiveVolume(AudioBus.Ambience), 0.001f, "Configure muted bus mismatch.");

            AudioSettings settings = new AudioSettings();
            AssertEx.False(settings.Normalize(), "Default AudioSettings must already be normalized.");
            settings.MasterVolume = 5f;
            settings.MusicVolume = -1f;
            settings.EffectsVolume = float.NaN;
            settings.MaxVoicesCount = 9999;
            AssertEx.True(settings.Normalize(), "Invalid AudioSettings must report normalization changes.");
            AssertEx.Near(1f, settings.MasterVolume, 0.001f, "Master volume normalization mismatch.");
            AssertEx.Near(0f, settings.MusicVolume, 0.001f, "Music volume normalization mismatch.");
            AssertEx.Near(0.8f, settings.EffectsVolume, 0.001f, "NaN volume normalization mismatch.");
            AssertEx.Equal(AudioSettings.MaxVoices, settings.MaxVoicesCount, "Max voices normalization mismatch.");
            settings.ApplyTo(mixer);
            AssertEx.Near(1f, mixer.GetVolume(AudioBus.Master), 0.001f, "ApplyTo must copy settings to mixer.");
            AudioSettings captured = new AudioSettings();
            captured.CaptureFrom(mixer);
            AssertEx.Near(settings.MusicVolume, captured.MusicVolume, 0.001f, "CaptureFrom must read mixer values.");
            AudioSettings clone = settings.Clone();
            clone.MasterVolume = 0.25f;
            AssertEx.Near(1f, settings.MasterVolume, 0.001f, "AudioSettings.Clone must be independent.");
            AssertEx.Throws<ArgumentNullException>(() => settings.ApplyTo(null), "ApplyTo null mixer must throw.");
            AssertEx.Throws<ArgumentNullException>(() => settings.CaptureFrom(null), "CaptureFrom null mixer must throw.");

            bool configurationChanged = false;
            AudioConfiguration.Changed += _ => configurationChanged = true;
            AudioConfiguration.Reset();
            AudioSettings current = AudioConfiguration.Current;
            current.MasterVolume = 0.2f;
            AudioConfiguration.Apply(current);
            AssertEx.True(configurationChanged, "AudioConfiguration.Apply must raise Changed.");
            AssertEx.Near(0.2f, AudioConfiguration.Current.MasterVolume, 0.001f, "AudioConfiguration.Current mismatch.");
            AudioConfiguration.Reset();
            AssertEx.Near(1f, AudioConfiguration.Current.MasterVolume, 0.001f, "AudioConfiguration.Reset mismatch.");
        }

        /// <summary>
        /// Validates the engine voices
        /// </summary>
        private static void ValidateEngineVoices()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("hit", "audio/hit.wav", AudioBus.Effects, false, 0.8f, 0.5f, 2, 0);
            library.Register("boom", "audio/boom.wav", AudioBus.Effects, false, 1f, 0f, 1, 10);
            library.Register("music", "audio/music.wav", AudioBus.Music, true, 1f, 0f, 1, 0);
            library.Register("low", "audio/low.wav", AudioBus.Effects, false, 1f, 0f, 5, 0);
            library.Register("high", "audio/high.wav", AudioBus.Effects, false, 1f, 0f, 1, 10);

            AudioMixer mixer = new AudioMixer();
            List<FakeAudioPlayer> players = new List<FakeAudioPlayer>();
            AudioEngine engine = new AudioEngine(library, mixer, () =>
            {
                FakeAudioPlayer player = new FakeAudioPlayer();
                players.Add(player);
                return player;
            }, 2);

            long hitHandle = engine.Play("hit");
            AssertEx.True(hitHandle > 0, "Play must return a voice handle.");
            AssertEx.Equal(1, engine.ActiveVoices, "Play must register an active voice.");
            AssertEx.True(engine.IsHandleActive(hitHandle), "Started handle must be active.");
            AssertEx.True(engine.IsPlaying("hit"), "Clip must be reported as playing.");
            AssertEx.Equal(1, players.Count, "Play must create one player.");
            AssertEx.Equal("audio/hit.wav", players[0].PlayedFiles[0], "Resource path mismatch.");
            AssertEx.Equal(1, players[0].Volumes.Count, "Engine must apply computed volume.");
            AssertEx.Equal((byte) 64, players[0].Volumes[0], "Computed volume percent mismatch.");
            AssertEx.Equal(0L, engine.Play("hit"), "Cooldown must suppress immediate retrigger.");
            engine.Update(0.6f);
            long secondHit = engine.Play("hit");
            AssertEx.True(secondHit > 0, "Play after cooldown must start a voice.");
            AssertEx.Equal(0L, engine.Play("hit"), "MaxInstances must limit simultaneous voices.");
            AssertEx.Equal(0L, engine.Play("missing"), "Unknown clip must return zero.");
            AssertEx.Equal(2, engine.Stop("hit"), "Stop must stop every active voice of the clip.");
            AssertEx.Equal(0, engine.Stop("hit"), "Stop must return zero for inactive clips.");
            engine.Update(0.01f);
            AssertEx.Equal(0, engine.ActiveVoices, "All hit voices must be stopped.");
            AssertEx.False(engine.IsHandleActive(hitHandle), "Stopped handle must be inactive.");
            AssertEx.False(engine.IsHandleActive(secondHit), "Stopped handle must be inactive.");
            AssertEx.False(engine.StopHandle(secondHit), "Stopping a removed handle must return false.");

            AssertEx.Near(1f, AudioEngine.Attenuation(0f, 10f), 0.001f, "Attenuation at listener must be 1.");
            AssertEx.Near(0f, AudioEngine.Attenuation(10f, 10f), 0.001f, "Attenuation at max distance must be 0.");
            AssertEx.Near(0f, AudioEngine.Attenuation(1f, 0f), 0.001f, "Attenuation with zero radius must be 0.");
            AssertEx.InRange(AudioEngine.Attenuation(5f, 10f), 0.45f, 0.55f, "Attenuation midpoint mismatch.");
            long nearHandle = engine.PlayAt("boom", 0f, 0f, 1f, 0f, 10f);
            AssertEx.True(nearHandle > 0, "PlayAt inside radius must start.");
            AssertEx.Equal(0L, engine.PlayAt("boom", 100f, 0f, 0f, 0f, 10f), "PlayAt outside radius must not start.");
            engine.StopAll();
            AssertEx.Equal(0, engine.ActiveVoices, "StopAll must clear voices.");

            long quietLoop = engine.StartLoop("music", 1f);
            AssertEx.True(quietLoop > 0, "StartLoop must return a handle.");
            FakeAudioPlayer loopPlayer = players[players.Count - 1];
            AssertEx.True(loopPlayer.LoopRequested, "Loop clip must call PlayLoop with loop=true.");
            AssertEx.Equal(1, loopPlayer.LoopedFiles.Count, "Loop clip must use PlayLoop.");
            AssertEx.Equal((byte) 80, loopPlayer.Volumes[0], "Music bus default 0.8 must produce 80 percent.");
            mixer.SetVolume(AudioBus.Music, 0.25f);
            engine.RefreshLoopVolumes();
            AssertEx.Equal((byte) 25, loopPlayer.Volumes[loopPlayer.Volumes.Count - 1], "RefreshLoopVolumes must update loop gain.");
            AssertEx.Equal(1, engine.StopBus(AudioBus.Music), "StopBus must stop matching bus voices.");
            engine.StopBus(AudioBus.Music);

            long lowA = engine.Play("low", 1f);
            long lowB = engine.Play("low", 1f);
            AssertEx.True(lowA > 0 && lowB > 0, "Two low priority voices must start.");
            AssertEx.Equal(2, engine.ActiveVoices, "Two low priority voices must fill the pool.");
            long high = engine.Play("high");
            AssertEx.True(high > 0, "Higher priority voice must steal a lower priority voice.");
            AssertEx.Equal(2, engine.ActiveVoices, "Voice pool must stay within max voices after stealing.");
            AssertEx.True(engine.IsHandleActive(high), "New high priority handle must be active.");
            AssertEx.False(engine.IsHandleActive(lowA) && engine.IsHandleActive(lowB), "One low priority voice must be stolen.");
            engine.StopAll();
            engine.Dispose();
            AssertEx.Equal(0L, engine.Play("hit"), "Disposed engine must reject playback.");
        }

        /// <summary>
        /// Validates the music and player
        /// </summary>
        private static void ValidateMusicAndPlayer()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("menu", "audio/menu.wav", AudioBus.Music, true);
            library.Register("battle", "audio/battle.wav", AudioBus.Music, true);
            AudioMixer mixer = new AudioMixer();
            List<FakeAudioPlayer> players = new List<FakeAudioPlayer>();
            AudioEngine engine = new AudioEngine(library, mixer, () =>
            {
                FakeAudioPlayer player = new FakeAudioPlayer();
                players.Add(player);
                return player;
            });

            MusicDirector director = new MusicDirector(engine, 0.5f);
            AssertEx.Equal(string.Empty, director.CurrentState, "New director must have no state.");
            AssertEx.False(director.SetState("menu"), "Unmapped state must be ignored.");
            director.Map("menu", "menu");
            director.Map("battle", "battle");
            AssertEx.True(director.SetState("menu"), "Mapped state must start its loop.");
            AssertEx.Equal("menu", director.CurrentState, "Director state mismatch.");
            AssertEx.True(director.IsPlaying, "Director loop must be active.");
            AssertEx.False(director.SetState("menu"), "Repeated active state must be ignored.");
            long menuHandle = director.CurrentHandle;
            AssertEx.True(director.SetState("battle"), "Switching state must start a new loop.");
            AssertEx.Equal("battle", director.CurrentState, "Director state mismatch after switch.");
            AssertEx.Near(0.5f, director.OutgoingRemaining, 0.001f, "Crossfade overlap must be tracked.");
            AssertEx.True(engine.IsHandleActive(menuHandle), "Outgoing loop must stay active during overlap.");
            director.Update(0.25f);
            AssertEx.True(engine.IsHandleActive(menuHandle), "Outgoing loop must remain active midway through overlap.");
            director.Update(0.3f);
            AssertEx.False(engine.IsHandleActive(menuHandle), "Outgoing loop must stop after overlap.");
            AssertEx.Near(0f, director.OutgoingRemaining, 0.001f, "Outgoing overlap must clear.");
            director.Stop();
            AssertEx.Equal(string.Empty, director.CurrentState, "Stop must clear the director state.");
            AssertEx.False(director.IsPlaying, "Stop must stop playback.");
            director.Dispose();

            IPlayer platformPlayer = new Player();
            AssertEx.NotNull(platformPlayer, "Player wrapper must construct on supported platforms.");
            AssertEx.False(platformPlayer.Playing, "Fresh Player must not be playing.");
            AssertEx.False(platformPlayer.Paused, "Fresh Player must not be paused.");
            AssertEx.True(typeof(IPlayer).IsInterface, "IPlayer must remain an interface contract.");
        }
    }
}
