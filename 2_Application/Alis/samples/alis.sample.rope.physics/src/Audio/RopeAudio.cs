// --------------------------------------------------------------------------
//  File:RopeAudio.cs
//  Alis: ROPEBOUND - Physics Adventure - ALIS AudioEngine facade and clip catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Owns ALIS AudioEngine/AudioLibrary/AudioMixer for RopeBound music and SFX.</summary>
    public sealed class RopeAudio : IDisposable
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

        /// <summary>Initializes audio facade.</summary>
        public RopeAudio(Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = RopeAudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 24);
        }

        /// <summary>Gets clip library.</summary>
        public AudioLibrary Library { get; }

        /// <summary>Gets mixer.</summary>
        public AudioMixer Mixer { get; }

        /// <summary>Gets engine.</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Gets current music id.</summary>
        public string CurrentMusic => _musicId;

        /// <summary>Applies volume settings to mixer buses.</summary>
        public void ApplySettings(RopeSettings settings)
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
        public void SetMusic(string clipId)
        {
            if (_disposed || string.IsNullOrEmpty(clipId))
            {
                return;
            }

            if (!_enabled)
            {
                _musicId = clipId;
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

            _musicHandle = _engine.StartLoop(clipId, 0.85f);
            _musicId = clipId;
        }

        /// <summary>Plays one-shot SFX.</summary>
        public void PlaySfx(string clipId, float gain = 1f)
        {
            if (!_enabled || _disposed || string.IsNullOrEmpty(clipId))
            {
                return;
            }

            _engine.Play(clipId, gain);
        }

        /// <summary>Updates engine voices.</summary>
        public void Update(float deltaTime)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _engine.Update(deltaTime);
        }

        /// <summary>Disposes audio facade.</summary>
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

            _musicHandle = 0;
            _musicId = string.Empty;
            _engine.StopAll();
            _disposed = true;
        }
    }

    /// <summary>CLIP catalog for RopeBound music and effects.</summary>
    public static class RopeAudioCatalog
    {
        /// <summary>Builds audio library.</summary>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();
            Music(library, "music_menu", "Audio/music_menu.wav", 0.55f);
            Music(library, "music_adventure", "Audio/music_adventure.wav", 0.55f);
            Music(library, "music_lab", "Audio/music_lab.wav", 0.5f);
            Sfx(library, "rope_grab", "Audio/rope_grab.wav", 0.72f, 0.08f, 2, 18);
            Sfx(library, "rope_release", "Audio/rope_release.wav", 0.68f, 0.08f, 2, 16);
            Sfx(library, "rope_creak", "Audio/rope_creak.wav", 0.58f, 0.2f, 2, 12);
            Sfx(library, "climb", "Audio/climb.wav", 0.56f, 0.12f, 2, 12);
            Sfx(library, "jump", "Audio/jump.wav", 0.68f, 0.06f, 2, 20);
            Sfx(library, "land", "Audio/land.wav", 0.68f, 0.08f, 2, 20);
            Sfx(library, "step", "Audio/step.wav", 0.38f, 0.07f, 2, 10);
            Sfx(library, "push", "Audio/push.wav", 0.66f, 0.1f, 2, 16);
            Sfx(library, "impact", "Audio/impact.wav", 0.74f, 0.06f, 3, 22);
            Sfx(library, "break", "Audio/break.wav", 0.82f, 0.08f, 2, 26);
            Sfx(library, "mechanism", "Audio/mechanism.wav", 0.74f, 0.12f, 2, 18);
            Sfx(library, "pulley", "Audio/pulley.wav", 0.68f, 0.2f, 2, 14);
            Sfx(library, "checkpoint", "Audio/checkpoint.wav", 0.72f, 0.06f, 1, 18);
            Sfx(library, "victory", "Audio/victory.wav", 0.86f, 0.4f, 1, 32);
            Sfx(library, "hurt", "Audio/hurt.wav", 0.78f, 0.12f, 2, 22);
            Sfx(library, "death", "Audio/death.wav", 0.86f, 0.5f, 1, 32);
            Sfx(library, "rope_snap", "Audio/rope_snap.wav", 0.8f, 0.1f, 2, 24);
            Sfx(library, "ui_click", "Audio/ui_click.wav", 0.62f, 0.05f, 2, 14);
            Sfx(library, "ui_deny", "Audio/ui_deny.wav", 0.62f, 0.12f, 1, 14);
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
