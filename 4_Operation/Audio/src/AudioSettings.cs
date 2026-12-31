using System;

namespace Alis.Core.Audio
{
    /// <summary>
    ///     Complete mixer and playback configuration for the reusable audio module.
    ///     Values are normalized to safe ranges and can be applied to any <see cref="AudioMixer" />.
    /// </summary>
    public sealed class AudioSettings
    {
        /// <summary>Minimum supported simultaneous voice count.</summary>
        public const int MinVoices = 1;

        /// <summary>Maximum supported simultaneous voice count.</summary>
        public const int MaxVoices = 256;

        /// <summary>Gets or sets the master bus volume (0..1).</summary>
        public float MasterVolume { get; set; } = 1f;

        /// <summary>Gets or sets the music bus volume (0..1).</summary>
        public float MusicVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets the ambience bus volume (0..1).</summary>
        public float AmbienceVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets the sound-effects bus volume (0..1).</summary>
        public float EffectsVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets the voices bus volume (0..1).</summary>
        public float VoicesVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets whether the master bus is muted.</summary>
        public bool MasterMuted { get; set; }

        /// <summary>Gets or sets whether the music bus is muted.</summary>
        public bool MusicMuted { get; set; }

        /// <summary>Gets or sets whether the ambience bus is muted.</summary>
        public bool AmbienceMuted { get; set; }

        /// <summary>Gets or sets whether the effects bus is muted.</summary>
        public bool EffectsMuted { get; set; }

        /// <summary>Gets or sets whether the voices bus is muted.</summary>
        public bool VoicesMuted { get; set; }

        /// <summary>Gets or sets the maximum simultaneous voices for newly created audio engines.</summary>
        public int MaxVoicesCount { get; set; } = 24;

        /// <summary>Gets or sets whether spatial attenuation is applied by scene audio systems.</summary>
        public bool SpatialAudioEnabled { get; set; } = true;

        /// <summary>Creates a deep copy.</summary>
        public AudioSettings Clone() => new AudioSettings
        {
            MasterVolume = MasterVolume,
            MusicVolume = MusicVolume,
            AmbienceVolume = AmbienceVolume,
            EffectsVolume = EffectsVolume,
            VoicesVolume = VoicesVolume,
            MasterMuted = MasterMuted,
            MusicMuted = MusicMuted,
            AmbienceMuted = AmbienceMuted,
            EffectsMuted = EffectsMuted,
            VoicesMuted = VoicesMuted,
            MaxVoicesCount = MaxVoicesCount,
            SpatialAudioEnabled = SpatialAudioEnabled
        };

        /// <summary>Normalizes invalid or out-of-range values, returning true when changed.</summary>
        public bool Normalize()
        {
            bool changed = false;

            float master = Clamp01(MasterVolume, 1f);
            if (master != MasterVolume || float.IsNaN(MasterVolume))
            {
                MasterVolume = master;
                changed = true;
            }

            float music = Clamp01(MusicVolume, 0.8f);
            if (music != MusicVolume || float.IsNaN(MusicVolume))
            {
                MusicVolume = music;
                changed = true;
            }

            float ambience = Clamp01(AmbienceVolume, 0.8f);
            if (ambience != AmbienceVolume || float.IsNaN(AmbienceVolume))
            {
                AmbienceVolume = ambience;
                changed = true;
            }

            float effects = Clamp01(EffectsVolume, 0.8f);
            if (effects != EffectsVolume || float.IsNaN(EffectsVolume))
            {
                EffectsVolume = effects;
                changed = true;
            }

            float voices = Clamp01(VoicesVolume, 0.8f);
            if (voices != VoicesVolume || float.IsNaN(VoicesVolume))
            {
                VoicesVolume = voices;
                changed = true;
            }

            int maxVoices = MaxVoicesCount;
            if (maxVoices < MinVoices)
            {
                maxVoices = MinVoices;
            }
            else if (maxVoices > MaxVoices)
            {
                maxVoices = MaxVoices;
            }
            if (maxVoices != MaxVoicesCount)
            {
                MaxVoicesCount = maxVoices;
                changed = true;
            }

            return changed;
        }

        /// <summary>Applies every volume, mute and mix setting to the supplied mixer.</summary>
        public void ApplyTo(AudioMixer mixer)
        {
            if (mixer == null)
            {
                throw new ArgumentNullException(nameof(mixer));
            }

            AudioSettings safe = NormalizeCopy(this);
            mixer.Configure(
                safe.MasterVolume,
                safe.MusicVolume,
                safe.AmbienceVolume,
                safe.EffectsVolume,
                safe.VoicesVolume,
                safe.MasterMuted,
                safe.MusicMuted,
                safe.AmbienceMuted,
                safe.EffectsMuted,
                safe.VoicesMuted);
        }

        /// <summary>Copies the current volume and mute state from a mixer into this settings object.</summary>
        public void CaptureFrom(AudioMixer mixer)
        {
            if (mixer == null)
            {
                throw new ArgumentNullException(nameof(mixer));
            }

            MasterVolume = mixer.GetVolume(AudioBus.Master);
            MusicVolume = mixer.GetVolume(AudioBus.Music);
            AmbienceVolume = mixer.GetVolume(AudioBus.Ambience);
            EffectsVolume = mixer.GetVolume(AudioBus.Effects);
            VoicesVolume = mixer.GetVolume(AudioBus.Voices);
            MasterMuted = mixer.IsMuted(AudioBus.Master);
            MusicMuted = mixer.IsMuted(AudioBus.Music);
            AmbienceMuted = mixer.IsMuted(AudioBus.Ambience);
            EffectsMuted = mixer.IsMuted(AudioBus.Effects);
            VoicesMuted = mixer.IsMuted(AudioBus.Voices);
        }

        /// <summary>
        /// Normalizes the copy using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <returns>The copy</returns>
        private static AudioSettings NormalizeCopy(AudioSettings source)
        {
            AudioSettings copy = source.Clone();
            copy.Normalize();
            return copy;
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }

            if (value < 0f)
            {
                return 0f;
            }

            if (value > 1f)
            {
                return 1f;
            }

            return value;
        }
    }

    /// <summary>Process-wide active audio settings shared by newly created scene audio systems.</summary>
    public static class AudioConfiguration
    {
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The audio settings
        /// </summary>
        private static AudioSettings _current = new AudioSettings();

        /// <summary>Raised after the active settings change.</summary>
        public static event Action<AudioSettings> Changed;

        /// <summary>Gets a normalized snapshot of the active audio settings.</summary>
        public static AudioSettings Current
        {
            get
            {
                lock (Gate)
                {
                    return _current.Clone();
                }
            }
        }

        /// <summary>Applies normalized audio settings and broadcasts the change.</summary>
        public static void Apply(AudioSettings settings)
        {
            AudioSettings next = (settings ?? new AudioSettings()).Clone();
            next.Normalize();
            lock (Gate)
            {
                _current = next;
            }

            Changed?.Invoke(next.Clone());
        }

        /// <summary>Restores default audio settings.</summary>
        public static void Reset() => Apply(new AudioSettings());
    }
}
