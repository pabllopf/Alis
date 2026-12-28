using System;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>Tests for the complete reusable audio settings model and runtime configuration.</summary>
    public class AudioSettingsTests
    {
        /// <summary>
        /// Tests that settings normalize clamp apply capture and validate
        /// </summary>
        [Fact]
        public void Settings_NormalizeClampApplyCaptureAndValidate()
        {
            AudioSettings settings = new AudioSettings
            {
                MasterVolume = float.NaN,
                MusicVolume = 2f,
                AmbienceVolume = -1f,
                EffectsVolume = 0.35f,
                VoicesVolume = 0.45f,
                MasterMuted = true,
                AmbienceMuted = true,
                VoicesMuted = true,
                MaxVoicesCount = -10,
                SpatialAudioEnabled = false
            };
            Assert.True(settings.Normalize());
            Assert.Equal(1f, settings.MasterVolume);
            Assert.Equal(1f, settings.MusicVolume);
            Assert.Equal(0f, settings.AmbienceVolume);
            Assert.Equal(0.35f, settings.EffectsVolume);
            Assert.Equal(0.45f, settings.VoicesVolume);
            Assert.Equal(AudioSettings.MinVoices, settings.MaxVoicesCount);
            Assert.False(settings.SpatialAudioEnabled);
            Assert.False(settings.Normalize());
            settings.MaxVoicesCount = 9999;
            Assert.True(settings.Normalize());
            Assert.Equal(AudioSettings.MaxVoices, settings.MaxVoicesCount);

            AudioMixer mixer = new AudioMixer();
            settings.MasterMuted = false;
            settings.MusicVolume = 0.6f;
            settings.ApplyTo(mixer);
            Assert.Equal(1f, mixer.GetVolume(AudioBus.Master), 3);
            Assert.Equal(0.6f, mixer.GetVolume(AudioBus.Music), 3);
            Assert.Equal(0f, mixer.GetVolume(AudioBus.Ambience), 3);
            Assert.Equal(0.35f, mixer.GetVolume(AudioBus.Effects), 3);
            Assert.Equal(0.45f, mixer.GetVolume(AudioBus.Voices), 3);
            Assert.True(mixer.IsMuted(AudioBus.Ambience));
            Assert.True(mixer.IsMuted(AudioBus.Voices));
            Assert.False(mixer.IsMuted(AudioBus.Master));
            Assert.Equal(0.35f, mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Voices), 3);

            AudioSettings captured = new AudioSettings { MaxVoicesCount = 12, SpatialAudioEnabled = false };
            captured.CaptureFrom(mixer);
            Assert.Equal(0.6f, captured.MusicVolume, 3);
            Assert.Equal(0.35f, captured.EffectsVolume, 3);
            Assert.True(captured.AmbienceMuted);
            Assert.False(captured.MasterMuted);
            Assert.Equal(12, captured.MaxVoicesCount);
            Assert.False(captured.SpatialAudioEnabled);
            Assert.Throws<ArgumentNullException>(() => settings.ApplyTo(null));
            Assert.Throws<ArgumentNullException>(() => settings.CaptureFrom(null));

            AudioSettings clone = settings.Clone();
            clone.MusicVolume = 0.1f;
            Assert.Equal(0.6f, settings.MusicVolume, 3);
        }

        /// <summary>
        /// Tests that configuration applies normalized snapshots and notifies
        /// </summary>
        [Fact]
        public void Configuration_AppliesNormalizedSnapshotsAndNotifies()
        {
            AudioConfiguration.Reset();
            int changes = 0;
            Action<AudioSettings> handler = _ => changes++;
            AudioConfiguration.Changed += handler;
            try
            {
                AudioSettings settings = new AudioSettings
                {
                    MasterVolume = 0.5f,
                    MusicVolume = 4f,
                    MaxVoicesCount = 512,
                    SpatialAudioEnabled = false
                };
                AudioConfiguration.Apply(settings);
                settings.MasterVolume = 0f;
                AudioSettings current = AudioConfiguration.Current;
                Assert.Equal(0.5f, current.MasterVolume, 3);
                Assert.Equal(1f, current.MusicVolume, 3);
                Assert.Equal(AudioSettings.MaxVoices, current.MaxVoicesCount);
                Assert.False(current.SpatialAudioEnabled);
                current.MasterVolume = 0.1f;
                Assert.Equal(0.5f, AudioConfiguration.Current.MasterVolume, 3);
                Assert.True(changes >= 1);

                AudioConfiguration.Apply(null);
                Assert.Equal(1f, AudioConfiguration.Current.MasterVolume, 3);
                Assert.True(AudioConfiguration.Current.SpatialAudioEnabled);
            }
            finally
            {
                AudioConfiguration.Changed -= handler;
                AudioConfiguration.Reset();
            }
        }
    }
}
