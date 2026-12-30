// --------------------------------------------------------------------------
//  File: CityAudio.cs
//  Alis: METROPOLIS - CITY ARCHITECT - ALIS AudioEngine facade and clip catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Owns ALIS AudioEngine/AudioLibrary/AudioMixer for Metropolis music, ambience and SFX.</summary>
    public sealed class CityAudio : IDisposable
    {
        /// <summary>
        /// The engine
        /// </summary>
        private readonly AudioEngine _engine;
        /// <summary>
        /// The enabled
        /// </summary>
        private readonly bool _enabled;
        /// <summary>
        /// The music handle
        /// </summary>
        private long _musicHandle;
        /// <summary>
        /// The ambience handle
        /// </summary>
        private long _ambienceHandle;
        /// <summary>
        /// The empty
        /// </summary>
        private string _musicId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _ambienceId = string.Empty;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="CityAudio"/> class
        /// </summary>
        /// <param name="playerFactory">The player factory</param>
        /// <param name="enabled">The enabled</param>
        public CityAudio(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = CityAudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 24);
        }

        /// <summary>
        /// Gets the value of the library
        /// </summary>
        public AudioLibrary Library { get; }
        /// <summary>
        /// Gets the value of the mixer
        /// </summary>
        public AudioMixer Mixer { get; }
        /// <summary>
        /// Gets the value of the engine
        /// </summary>
        public AudioEngine Engine => _engine;
        /// <summary>
        /// Gets the value of the current music
        /// </summary>
        public string CurrentMusic => _musicId;
        /// <summary>
        /// Gets the value of the current ambience
        /// </summary>
        public string CurrentAmbience => _ambienceId;

        /// <summary>
        /// Applies the settings using the specified settings
        /// </summary>
        /// <param name="settings">The settings</param>
        public void ApplySettings(CitySettings settings)
        {
            if (settings == null) return;
            Mixer.Configure(settings.MasterVolume, settings.MusicVolume, settings.SfxVolume * 0.5f,
                settings.SfxVolume, 1f, false, false, false, false, false);
            if (!_disposed) _engine.RefreshLoopVolumes();
        }

        /// <summary>
        /// Sets the music using the specified clip id
        /// </summary>
        /// <param name="clipId">The clip id</param>
        public void SetMusic(string clipId)
        {
            HandleLoop(ref _musicHandle, ref _musicId, clipId);
        }

        /// <summary>
        /// Sets the ambience using the specified clip id
        /// </summary>
        /// <param name="clipId">The clip id</param>
        public void SetAmbience(string clipId)
        {
            HandleLoop(ref _ambienceHandle, ref _ambienceId, clipId);
        }

        /// <summary>
        /// Plays the sfx using the specified clip id
        /// </summary>
        /// <param name="clipId">The clip id</param>
        /// <param name="gain">The gain</param>
        public void PlaySfx(string clipId, float gain = 1f)
        {
            if (!_enabled || _disposed || string.IsNullOrEmpty(clipId)) return;
            _engine.Play(clipId, gain);
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (!_enabled || _disposed) return;
            _engine.Update(deltaTime);
        }

        /// <summary>
        /// Disposes this instance
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            if (_musicHandle > 0 && _engine.IsHandleActive(_musicHandle)) _engine.StopHandle(_musicHandle);
            if (_ambienceHandle > 0 && _engine.IsHandleActive(_ambienceHandle)) _engine.StopHandle(_ambienceHandle);
            _musicHandle = 0;
            _ambienceHandle = 0;
            _musicId = string.Empty;
            _ambienceId = string.Empty;
            _engine.StopAll();
            _disposed = true;
        }

        /// <summary>
        /// Handles the loop using the specified handle
        /// </summary>
        /// <param name="handle">The handle</param>
        /// <param name="currentId">The current id</param>
        /// <param name="clipId">The clip id</param>
        private void HandleLoop(ref long handle, ref string currentId, string clipId)
        {
            if (_disposed || string.IsNullOrEmpty(clipId)) return;
            if (!_enabled)
            {
                currentId = clipId;
                return;
            }

            if (string.Equals(currentId, clipId, StringComparison.OrdinalIgnoreCase) &&
                _engine.IsHandleActive(handle))
            {
                return;
            }

            if (handle > 0 && _engine.IsHandleActive(handle)) _engine.StopHandle(handle);
            handle = _engine.StartLoop(clipId, 0.85f);
            currentId = clipId;
        }
    }

    /// <summary>Clip catalog for city music, ambience and effects.</summary>
    public static class CityAudioCatalog
    {
        /// <summary>
        /// Builds the library
        /// </summary>
        /// <returns>The library</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("music_menu", "Audio/music_menu.wav", AudioBus.Music, true, 0.55f, 0f, 1, 95);
            library.Register("music_city", "Audio/music_city.wav", AudioBus.Music, true, 0.55f, 0f, 1, 92);
            library.Register("music_night", "Audio/music_night.wav", AudioBus.Music, true, 0.5f, 0f, 1, 90);
            library.Register("ambience_city", "Audio/ambience_city.wav", AudioBus.Ambience, true, 0.6f, 0f, 1, 70);
            Sfx(library, "build", "Audio/build.wav", 0.75f, 0.08f, 3, 22);
            Sfx(library, "demolish", "Audio/demolish.wav", 0.78f, 0.08f, 3, 22);
            Sfx(library, "select", "Audio/select.wav", 0.5f, 0.05f, 2, 12);
            Sfx(library, "ui_click", "Audio/ui_click.wav", 0.6f, 0.04f, 2, 14);
            Sfx(library, "ui_deny", "Audio/ui_deny.wav", 0.6f, 0.12f, 1, 14);
            Sfx(library, "road", "Audio/road.wav", 0.6f, 0.05f, 2, 18);
            Sfx(library, "zone", "Audio/zone.wav", 0.5f, 0.06f, 2, 12);
            Sfx(library, "upgrade", "Audio/upgrade.wav", 0.75f, 0.1f, 2, 24);
            Sfx(library, "alarm", "Audio/alarm.wav", 0.85f, 0.25f, 2, 32);
            Sfx(library, "fire_start", "Audio/fire_start.wav", 0.8f, 0.2f, 2, 28);
            Sfx(library, "fire_out", "Audio/fire_out.wav", 0.7f, 0.2f, 2, 22);
            Sfx(library, "event_positive", "Audio/event_positive.wav", 0.8f, 0.3f, 1, 28);
            Sfx(library, "event_negative", "Audio/event_negative.wav", 0.8f, 0.3f, 1, 28);
            Sfx(library, "goal", "Audio/goal.wav", 0.85f, 0.3f, 1, 30);
            Sfx(library, "vehicle", "Audio/vehicle.wav", 0.35f, 0.3f, 3, 8);
            return library;
        }

        /// <summary>
        /// Sfxes the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="volume">The volume</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="maxInstances">The max instances</param>
        /// <param name="priority">The priority</param>
        private static void Sfx(AudioLibrary library, string id, string resource, float volume, float cooldown,
            int maxInstances, int priority)
        {
            library.Register(id, resource, AudioBus.Effects, false, volume, cooldown, maxInstances, priority);
        }
    }
}
