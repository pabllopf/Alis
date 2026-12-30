// --------------------------------------------------------------------------
//  File:BeatAudio.cs
//  Alis: NEON RAMPAGE - music and SFX facade over the ALIS AudioEngine mixer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Owns the ALIS <see cref="AudioEngine" />, <see cref="AudioLibrary" /> and
    ///     <see cref="AudioMixer" />. Music loops are driven by the active screen/zone and
    ///     one-shot SFX cues are played with per-clip cooldowns and concurrency limits.
    /// </summary>
    public sealed class BeatAudio : IDisposable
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
        /// The empty
        /// </summary>
        private string _musicId = string.Empty;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the audio facade.</summary>
        /// <param name="playerFactory">Optional player factory for tests.</param>
        /// <param name="enabled">False keeps the facade silent.</param>
        public BeatAudio(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = BeatAudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 24);
        }

        /// <summary>Gets the clip library.</summary>
        public AudioLibrary Library { get; }

        /// <summary>Gets the mixer.</summary>
        public AudioMixer Mixer { get; }

        /// <summary>Gets the underlying engine.</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Gets the currently requested music clip id.</summary>
        public string CurrentMusic => _musicId;

        /// <summary>Applies master, music and SFX volumes from settings.</summary>
        /// <param name="settings">Settings to apply.</param>
        public void ApplySettings(BeatSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            Mixer.Configure(settings.MasterVolume, settings.MusicVolume, 1f, settings.SfxVolume, 1f,
                false, false, false, false, false);
            if (!_disposed)
            {
                _engine.RefreshLoopVolumes();
            }
        }

        /// <summary>Starts or switches the looping music track.</summary>
        /// <param name="clipId">Music clip id.</param>
        public void SetMusic(string clipId)
        {
            if (!_enabled || _disposed || string.IsNullOrEmpty(clipId))
            {
                return;
            }

            if (string.Equals(_musicId, clipId, StringComparison.OrdinalIgnoreCase) && _engine.IsHandleActive(_musicHandle))
            {
                return;
            }

            StopMusic();
            _musicHandle = _engine.StartLoop(clipId, 0.9f);
            _musicId = clipId;
        }

        /// <summary>Stops the active music loop.</summary>
        public void StopMusic()
        {
            if (_musicHandle > 0)
            {
                if (_engine.IsHandleActive(_musicHandle))
                {
                    _engine.StopHandle(_musicHandle);
                }

                _musicHandle = 0;
            }

            _musicId = string.Empty;
        }

        /// <summary>Plays a one-shot SFX clip.</summary>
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

        /// <summary>Advances audio engine time and finished voices.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _engine.Update(deltaTime);
        }

        /// <summary>Stops all voices and disposes the engine.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            StopMusic();
            _engine.StopAll();
            _disposed = true;
        }
    }

    /// <summary>Static clip registration table for Neon Rampage.</summary>
    public static class BeatAudioCatalog
    {
        /// <summary>Builds a library with every music loop and sound effect.</summary>
        /// <returns>Fresh audio library.</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            Music(library, "music_menu", "music_menu.wav", 0.6f);
            Music(library, "music_downtown", "music_downtown.wav", 0.62f);
            Music(library, "music_subway", "music_subway.wav", 0.62f);
            Music(library, "music_industrial", "music_industrial.wav", 0.62f);
            Music(library, "music_hq", "music_hq.wav", 0.62f);
            Music(library, "music_rooftop", "music_rooftop.wav", 0.66f);

            Sfx(library, "sfx_hit_light", "sfx_hit_light.wav", 0.85f, 0.02f, 4, 20);
            Sfx(library, "sfx_hit_heavy", "sfx_hit_heavy.wav", 0.92f, 0.04f, 3, 30);
            Sfx(library, "sfx_hit_enemy", "sfx_hit_enemy.wav", 0.68f, 0.03f, 3, 15);
            Sfx(library, "sfx_hit_prop", "sfx_hit_prop.wav", 0.78f, 0.03f, 3, 15);
            Sfx(library, "sfx_player_hurt", "sfx_player_hurt.wav", 0.82f, 0.08f, 2, 28);
            Sfx(library, "sfx_fall", "sfx_fall.wav", 0.65f, 0.06f, 2, 12);
            Sfx(library, "sfx_getup", "sfx_getup.wav", 0.55f, 0.08f, 2, 10);
            Sfx(library, "sfx_dash", "sfx_dash.wav", 0.62f, 0.04f, 3, 14);
            Sfx(library, "sfx_jump", "sfx_jump.wav", 0.62f, 0.04f, 2, 10);
            Sfx(library, "sfx_death", "sfx_death.wav", 0.75f, 0.08f, 2, 18);
            Sfx(library, "sfx_pickup", "sfx_pickup.wav", 0.72f, 0.05f, 2, 16);
            Sfx(library, "sfx_prop_break", "sfx_prop_break.wav", 0.86f, 0.05f, 3, 22);
            Sfx(library, "sfx_combat_start", "sfx_combat_start.wav", 0.8f, 0.3f, 1, 30);
            Sfx(library, "sfx_boss_defeat", "sfx_boss_defeat.wav", 0.95f, 0.8f, 1, 50);
            Sfx(library, "sfx_boss_roar", "sfx_boss_roar.wav", 0.9f, 0.6f, 1, 45);
            Sfx(library, "sfx_ui_confirm", "sfx_ui_confirm.wav", 0.65f, 0.05f, 2, 25);
            Sfx(library, "sfx_ui_move", "sfx_ui_move.wav", 0.42f, 0.03f, 2, 10);
            Sfx(library, "sfx_block", "sfx_block.wav", 0.72f, 0.04f, 3, 18);
            Sfx(library, "sfx_grab", "sfx_grab.wav", 0.78f, 0.06f, 2, 20);
            Sfx(library, "sfx_throw", "sfx_throw.wav", 0.75f, 0.04f, 2, 16);
            return library;
        }

        /// <summary>
        /// Musics the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="file">The file</param>
        /// <param name="volume">The volume</param>
        private static void Music(AudioLibrary library, string id, string file, float volume)
        {
            library.Register(id, file, AudioBus.Music, true, volume, 0f, 1, 90);
        }

        /// <summary>
        /// Sfxes the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="file">The file</param>
        /// <param name="volume">The volume</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="maxInstances">The max instances</param>
        /// <param name="priority">The priority</param>
        private static void Sfx(AudioLibrary library, string id, string file, float volume, float cooldown,
            int maxInstances, int priority)
        {
            library.Register(id, file, AudioBus.Effects, false, volume, cooldown, maxInstances, priority);
        }
    }
}
