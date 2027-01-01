using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Covers MCI command escaping for file names containing quotes in <see cref="WindowsPlayer" />.
    /// </summary>
    public class WindowsPlayerCommandEscapingCoverageTests
    {
        /// <summary>
        ///     Verifies embedded quotes in the audio path are escaped in the MCI open command.
        /// </summary>
        [Fact]
        public void BuildOpenCommand_WithQuotesInFileName_EscapesEmbeddedQuotes()
        {
            string command = WindowsPlayer.BuildOpenCommand("Audio/my\"theme\".wav");

            Assert.Equal("open \"Audio/my\\\"theme\\\".wav\" type waveaudio alias AlisAudioPlayer", command);
        }
    }
}
