using System.Collections.Generic;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers the clip enumeration and blank-id removal branches of <see cref="AudioLibrary" />.
    /// </summary>
    public class AudioLibraryCoverageTests
    {
        /// <summary>
        ///     Verifies the Clips property exposes every registered clip and Count matches.
        /// </summary>
        [Fact]
        public void Clips_AfterRegistration_ExposesAllRegisteredClips()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("music.theme", "Audio/theme.wav", AudioBus.Music, true);
            library.Register("effects.click", "Audio/click.wav");

            List<AudioClip> clips = new List<AudioClip>(library.Clips);

            Assert.Equal(2, library.Count);
            Assert.Equal(2, clips.Count);
            Assert.Contains(clips, clip => clip.Id == "music.theme" && clip.Bus == AudioBus.Music);
            Assert.Contains(clips, clip => clip.Id == "effects.click" && clip.Bus == AudioBus.Effects);
        }

        /// <summary>
        ///     Verifies removing a null, empty or whitespace id returns false without changes.
        /// </summary>
        [Fact]
        public void Remove_WithBlankId_ReturnsFalseAndKeepsRegisteredClips()
        {
            AudioLibrary library = new AudioLibrary();
            library.Register("present", "Audio/present.wav");

            Assert.False(library.Remove(null));
            Assert.False(library.Remove(string.Empty));
            Assert.False(library.Remove("   "));
            Assert.Equal(1, library.Count);
            Assert.True(library.TryGet("present", out AudioClip clip));
            Assert.NotNull(clip);
        }
    }
}
