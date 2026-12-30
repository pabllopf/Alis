// --------------------------------------------------------------------------
//  File: AudioManager.cs
//  Alis: INFERNAL PROTOCOL - AudioEngine facade, dynamic music and clip catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The audio manager class
    /// </summary>
    /// <seealso cref="IDisposable"/>
    public sealed class AudioManager : IDisposable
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
        /// Initializes a new instance of the <see cref="AudioManager"/> class
        /// </summary>
        /// <param name="playerFactory">The player factory</param>
        /// <param name="enabled">The enabled</param>
        public AudioManager(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = AudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 28);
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
        /// Gets or sets the value of the played sfx count
        /// </summary>
        public int PlayedSfxCount { get; private set; }

        /// <summary>
        /// Applies the settings using the specified settings
        /// </summary>
        /// <param name="settings">The settings</param>
        public void ApplySettings(GameSettings settings)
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
            PlayedSfxCount++;
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Update(float dt)
        {
            if (!_enabled || _disposed) return;
            _engine.Update(dt);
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

            if (string.Equals(currentId, clipId, StringComparison.OrdinalIgnoreCase) && _engine.IsHandleActive(handle)) return;
            if (handle > 0 && _engine.IsHandleActive(handle)) _engine.StopHandle(handle);
            handle = _engine.StartLoop(clipId, 0.85f);
            currentId = clipId;
        }
    }

    /// <summary>
    /// The audio catalog class
    /// </summary>
    public static class AudioCatalog
    {
        /// <summary>
        /// The music ids
        /// </summary>
        public static readonly string[] MusicIds = { "music_menu", "music_explore", "music_combat", "music_boss" };
        /// <summary>
        /// The effect ids
        /// </summary>
        public static readonly string[] EffectIds =
        {
            "shotgun", "rifle", "plasma", "rocket", "super_shotgun", "ballista", "chaingun", "cannon", "chainsaw",
            "flamethrower", "explosion", "impact", "enemy_hurt", "enemy_death", "growl", "glory_kill", "pickup",
            "hurt", "empty", "ui_click", "door", "dash", "jump", "boss_roar", "level_complete", "game_over"
        };

        /// <summary>
        /// Builds the library
        /// </summary>
        /// <returns>The lib</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary lib = new AudioLibrary();
            lib.Register("music_menu", "Audio/music_menu.wav", AudioBus.Music, true, 0.55f, 0f, 1, 95);
            lib.Register("music_explore", "Audio/music_explore.wav", AudioBus.Music, true, 0.50f, 0f, 1, 90);
            lib.Register("music_combat", "Audio/music_combat.wav", AudioBus.Music, true, 0.62f, 0f, 1, 98);
            lib.Register("music_boss", "Audio/music_boss.wav", AudioBus.Music, true, 0.68f, 0f, 1, 100);
            lib.Register("ambience", "Audio/ambience.wav", AudioBus.Ambience, true, 0.55f, 0f, 1, 70);
            Effect(lib, "shotgun", "Audio/shotgun.wav", 0.85f, 0.04f, 3, 30);
            Effect(lib, "rifle", "Audio/rifle.wav", 0.65f, 0.025f, 4, 22);
            Effect(lib, "plasma", "Audio/plasma.wav", 0.62f, 0.025f, 4, 24);
            Effect(lib, "rocket", "Audio/rocket.wav", 0.85f, 0.08f, 2, 34);
            Effect(lib, "super_shotgun", "Audio/super_shotgun.wav", 0.95f, 0.08f, 2, 36);
            Effect(lib, "ballista", "Audio/ballista.wav", 0.9f, 0.08f, 2, 34);
            Effect(lib, "chaingun", "Audio/chaingun.wav", 0.55f, 0.025f, 4, 20);
            Effect(lib, "cannon", "Audio/cannon.wav", 1.0f, 0.2f, 1, 40);
            Effect(lib, "chainsaw", "Audio/chainsaw.wav", 0.75f, 0.08f, 2, 28);
            Effect(lib, "flamethrower", "Audio/flamethrower.wav", 0.55f, 0.08f, 2, 20);
            Effect(lib, "explosion", "Audio/explosion.wav", 0.9f, 0.1f, 3, 36);
            Effect(lib, "impact", "Audio/impact.wav", 0.45f, 0.03f, 4, 12);
            Effect(lib, "enemy_hurt", "Audio/enemy_hurt.wav", 0.6f, 0.06f, 3, 18);
            Effect(lib, "enemy_death", "Audio/enemy_death.wav", 0.7f, 0.08f, 3, 20);
            Effect(lib, "growl", "Audio/growl.wav", 0.65f, 0.3f, 2, 22);
            Effect(lib, "glory_kill", "Audio/glory_kill.wav", 0.95f, 0.2f, 2, 40);
            Effect(lib, "pickup", "Audio/pickup.wav", 0.6f, 0.06f, 2, 18);
            Effect(lib, "hurt", "Audio/hurt.wav", 0.7f, 0.12f, 2, 26);
            Effect(lib, "empty", "Audio/empty.wav", 0.5f, 0.08f, 1, 12);
            Effect(lib, "ui_click", "Audio/ui_click.wav", 0.55f, 0.04f, 2, 14);
            Effect(lib, "door", "Audio/door.wav", 0.65f, 0.2f, 2, 20);
            Effect(lib, "dash", "Audio/dash.wav", 0.55f, 0.08f, 2, 16);
            Effect(lib, "jump", "Audio/jump.wav", 0.45f, 0.05f, 2, 10);
            Effect(lib, "boss_roar", "Audio/boss_roar.wav", 0.95f, 0.5f, 1, 42);
            Effect(lib, "level_complete", "Audio/level_complete.wav", 0.8f, 0.4f, 1, 30);
            Effect(lib, "game_over", "Audio/game_over.wav", 0.8f, 0.4f, 1, 30);
            return lib;
        }

        /// <summary>
        /// Effects the lib
        /// </summary>
        /// <param name="lib">The lib</param>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="volume">The volume</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="max">The max</param>
        /// <param name="priority">The priority</param>
        private static void Effect(AudioLibrary lib, string id, string resource, float volume, float cooldown, int max, int priority)
        {
            lib.Register(id, resource, AudioBus.Effects, false, volume, cooldown, max, priority);
        }
    }
}
