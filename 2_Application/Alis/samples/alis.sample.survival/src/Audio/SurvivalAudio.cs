// --------------------------------------------------------------------------
//  File:SurvivalAudio.cs
//  Alis: WILDERNESS - The Last Survivor - ALIS AudioEngine facade and clip catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.Survival
{
    /// <summary>Owns ALIS AudioEngine/AudioLibrary/AudioMixer for day/night music, rain ambience and SFX.</summary>
    public sealed class SurvivalAudio : IDisposable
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

        /// <summary>Initializes the audio facade.</summary>
        /// <param name="playerFactory">Optional test player factory.</param>
        /// <param name="enabled">False keeps playback silent.</param>
        public SurvivalAudio(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = SurvivalAudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 24);
        }

        /// <summary>Gets clip library.</summary>
        public AudioLibrary Library { get; }

        /// <summary>Gets mixer.</summary>
        public AudioMixer Mixer { get; }

        /// <summary>Gets engine.</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Gets current music clip id.</summary>
        public string CurrentMusic => _musicId;

        /// <summary>Gets current ambience clip id.</summary>
        public string CurrentAmbience => _ambienceId;

        /// <summary>Applies volume settings to mixer buses.</summary>
        /// <param name="settings">Settings.</param>
        public void ApplySettings(SurvivalSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            Mixer.Configure(settings.MasterVolume, settings.MusicVolume, settings.SfxVolume * 0.6f,
                settings.SfxVolume, 1f, false, false, false, false, false);
            if (!_disposed)
            {
                _engine.RefreshLoopVolumes();
            }
        }

        /// <summary>Starts/switches looping music.</summary>
        /// <param name="clipId">Clip id.</param>
        public void SetMusic(string clipId)
        {
            if (!_enabled || _disposed || string.IsNullOrEmpty(clipId))
            {
                return;
            }

            if (string.Equals(_musicId, clipId, StringComparison.OrdinalIgnoreCase) &&
                _engine.IsHandleActive(_musicHandle))
            {
                return;
            }

            if (_musicHandle > 0 && _engine.IsHandleActive(_musicHandle))
            {
                _engine.StopHandle(_musicHandle);
            }

            _musicHandle = _engine.StartLoop(clipId, 0.9f);
            _musicId = clipId;
        }

        /// <summary>Starts or stops looping rain ambience.</summary>
        /// <param name="clipId">Clip id, or empty to stop.</param>
        public void SetAmbience(string clipId)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            if (string.IsNullOrEmpty(clipId))
            {
                if (_ambienceHandle > 0 && _engine.IsHandleActive(_ambienceHandle))
                {
                    _engine.StopHandle(_ambienceHandle);
                }

                _ambienceHandle = 0;
                _ambienceId = string.Empty;
                return;
            }

            if (string.Equals(_ambienceId, clipId, StringComparison.OrdinalIgnoreCase) &&
                _engine.IsHandleActive(_ambienceHandle))
            {
                return;
            }

            if (_ambienceHandle > 0 && _engine.IsHandleActive(_ambienceHandle))
            {
                _engine.StopHandle(_ambienceHandle);
            }

            _ambienceHandle = _engine.StartLoop(clipId, 0.8f);
            _ambienceId = clipId;
        }

        /// <summary>Plays a one-shot SFX.</summary>
        /// <param name="clipId">Clip id.</param>
        /// <param name="gain">Gain multiplier.</param>
        public void PlaySfx(string clipId, float gain = 1f)
        {
            if (!_enabled || _disposed || string.IsNullOrEmpty(clipId))
            {
                return;
            }

            _engine.Play(clipId, gain);
        }

        /// <summary>Updates engine voices.</summary>
        /// <param name="deltaTime">Real frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _engine.Update(deltaTime);
        }

        /// <summary>Disposes the audio facade.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            if (_musicHandle > 0 && _engine.IsHandleActive(_musicHandle))
            {
                _engine.StopHandle(_musicHandle);
            }

            if (_ambienceHandle > 0 && _engine.IsHandleActive(_ambienceHandle))
            {
                _engine.StopHandle(_ambienceHandle);
            }

            _musicHandle = 0;
            _ambienceHandle = 0;
            _musicId = string.Empty;
            _ambienceId = string.Empty;
            _engine.StopAll();
            _disposed = true;
        }
    }

    /// <summary>Clip library for Wilderness music, ambience and SFX.</summary>
    public static class SurvivalAudioCatalog
    {
        /// <summary>Builds the clip library.</summary>
        /// <returns>Library.</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            Music(library, "music_day", "Audio/music_day.wav", 0.58f);
            Music(library, "music_night", "Audio/music_night.wav", 0.6f);
            Ambience(library, "amb_rain", "Audio/rain_loop.wav", 0.55f);

            Sfx(library, "step_grass", "Audio/step_grass.wav", 0.42f, 0.06f, 2, 10);
            Sfx(library, "step_sand", "Audio/step_sand.wav", 0.42f, 0.06f, 2, 10);
            Sfx(library, "step_stone", "Audio/step_stone.wav", 0.44f, 0.06f, 2, 10);
            Sfx(library, "chop", "Audio/chop.wav", 0.75f, 0.08f, 2, 20);
            Sfx(library, "mine", "Audio/mine.wav", 0.78f, 0.08f, 2, 20);
            Sfx(library, "pickup", "Audio/pickup.wav", 0.68f, 0.04f, 3, 16);
            Sfx(library, "build", "Audio/build.wav", 0.82f, 0.08f, 2, 24);
            Sfx(library, "chest_open", "Audio/chest_open.wav", 0.72f, 0.12f, 1, 18);
            Sfx(library, "craft", "Audio/craft.wav", 0.75f, 0.08f, 2, 22);
            Sfx(library, "eat", "Audio/eat.wav", 0.66f, 0.12f, 2, 16);
            Sfx(library, "drink", "Audio/drink.wav", 0.66f, 0.12f, 2, 16);
            Sfx(library, "attack", "Audio/attack.wav", 0.68f, 0.06f, 3, 18);
            Sfx(library, "hit", "Audio/hit.wav", 0.76f, 0.04f, 4, 22);
            Sfx(library, "creature", "Audio/creature.wav", 0.7f, 0.18f, 2, 18);
            Sfx(library, "creature_die", "Audio/creature_die.wav", 0.74f, 0.06f, 3, 20);
            Sfx(library, "player_hurt", "Audio/player_hurt.wav", 0.82f, 0.12f, 2, 28);
            Sfx(library, "water_splash", "Audio/water_splash.wav", 0.62f, 0.1f, 2, 14);
            Sfx(library, "thunder", "Audio/thunder.wav", 0.92f, 0.9f, 1, 40);
            Sfx(library, "fire", "Audio/fire.wav", 0.52f, 0.5f, 1, 12);
            Sfx(library, "death", "Audio/death.wav", 0.9f, 0.8f, 1, 50);
            Sfx(library, "door", "Audio/door.wav", 0.68f, 0.1f, 2, 18);
            Sfx(library, "sleep", "Audio/sleep.wav", 0.62f, 0.5f, 1, 16);
            Sfx(library, "ui_click", "Audio/ui_click.wav", 0.68f, 0.04f, 2, 18);
            Sfx(library, "ui_deny", "Audio/ui_deny.wav", 0.64f, 0.12f, 1, 16);
            return library;
        }

        /// <summary>
        /// Musics the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="volume">The volume</param>
        private static void Music(AudioLibrary library, string id, string resource, float volume)
        {
            library.Register(id, resource, AudioBus.Music, true, volume, 0f, 1, 90);
        }

        /// <summary>
        /// Ambiences the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="volume">The volume</param>
        private static void Ambience(AudioLibrary library, string id, string resource, float volume)
        {
            library.Register(id, resource, AudioBus.Ambience, true, volume, 0f, 1, 40);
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
