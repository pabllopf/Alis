// --------------------------------------------------------------------------
//  File:TowerAudio.cs
//  Alis: Tower Defense - Last Bastion - music and SFX facade on ALIS AudioEngine mixer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Owns the ALIS <see cref="AudioEngine" />, clip <see cref="AudioLibrary" /> and
    ///     <see cref="AudioMixer" />. Independent master/music/SFX buses are driven by
    ///     <see cref="TowerSettings" />, looping music follows the active screen and one-shot SFX
    ///     clips are throttled by the library cooldown/concurrency rules.
    /// </summary>
    public sealed class TowerAudio : IDisposable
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
        /// <param name="enabled">False keeps playback silent for headless tests.</param>
        public TowerAudio(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = TowerAudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 24);
        }

        /// <summary>Gets the clip library.</summary>
        public AudioLibrary Library { get; }

        /// <summary>Gets the mixer.</summary>
        public AudioMixer Mixer { get; }

        /// <summary>Gets the underlying engine.</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Gets the currently requested music id.</summary>
        public string CurrentMusic => _musicId;

        /// <summary>Applies master, music and SFX volumes from settings.</summary>
        /// <param name="settings">Audio settings.</param>
        public void ApplySettings(TowerSettings settings)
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

            if (string.Equals(_musicId, clipId, StringComparison.OrdinalIgnoreCase) &&
                _engine.IsHandleActive(_musicHandle))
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
        /// <param name="deltaTime">Real frame seconds.</param>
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

    /// <summary>Clip catalog for Last Bastion music and sound effects.</summary>
    public static class TowerAudioCatalog
    {
        /// <summary>Builds the complete clip library.</summary>
        /// <returns>Fresh audio library.</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            Music(library, "music_menu", "Audio/music_menu.wav", 0.62f);
            Music(library, "music_battle", "Audio/music_battle.wav", 0.58f);

            Sfx(library, "sfx_ui_click", "Audio/ui_click.wav", 0.72f, 0.04f, 2, 20);
            Sfx(library, "sfx_ui_hover", "Audio/ui_hover.wav", 0.38f, 0.03f, 2, 10);
            Sfx(library, "sfx_ui_deny", "Audio/ui_deny.wav", 0.65f, 0.12f, 1, 18);
            Sfx(library, "sfx_build", "Audio/build.wav", 0.82f, 0.06f, 2, 24);
            Sfx(library, "sfx_upgrade", "Audio/upgrade.wav", 0.88f, 0.08f, 2, 26);
            Sfx(library, "sfx_sell", "Audio/sell.wav", 0.78f, 0.06f, 2, 20);
            Sfx(library, "sfx_arrow", "Audio/arrow.wav", 0.58f, 0.03f, 4, 14);
            Sfx(library, "sfx_cannon", "Audio/cannon.wav", 0.84f, 0.12f, 2, 28);
            Sfx(library, "sfx_magic", "Audio/magic.wav", 0.62f, 0.04f, 3, 16);
            Sfx(library, "sfx_ice", "Audio/ice.wav", 0.58f, 0.04f, 3, 16);
            Sfx(library, "sfx_lightning", "Audio/lightning.wav", 0.76f, 0.08f, 2, 24);
            Sfx(library, "sfx_hit", "Audio/hit.wav", 0.62f, 0.025f, 5, 16);
            Sfx(library, "sfx_explosion", "Audio/explosion.wav", 0.88f, 0.1f, 2, 30);
            Sfx(library, "sfx_enemy_death", "Audio/enemy_death.wav", 0.62f, 0.035f, 4, 15);
            Sfx(library, "sfx_wave_start", "Audio/wave_start.wav", 0.86f, 0.4f, 1, 35);
            Sfx(library, "sfx_wave_clear", "Audio/wave_clear.wav", 0.82f, 0.3f, 1, 32);
            Sfx(library, "sfx_base_hit", "Audio/base_hit.wav", 0.9f, 0.12f, 2, 36);
            Sfx(library, "sfx_base_critical", "Audio/base_critical.wav", 0.86f, 0.7f, 1, 34);
            Sfx(library, "sfx_victory", "Audio/victory.wav", 0.92f, 0.8f, 1, 50);
            Sfx(library, "sfx_defeat", "Audio/defeat.wav", 0.92f, 0.8f, 1, 50);
            Sfx(library, "sfx_boss_roar", "Audio/boss_roar.wav", 0.92f, 0.5f, 1, 42);
            Sfx(library, "sfx_curse", "Audio/curse.wav", 0.78f, 0.35f, 1, 30);
            Sfx(library, "sfx_stun", "Audio/stun.wav", 0.68f, 0.15f, 2, 24);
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
