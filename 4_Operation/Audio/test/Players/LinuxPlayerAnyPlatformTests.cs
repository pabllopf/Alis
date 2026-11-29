using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    /// The linux player any platform tests class
    /// </summary>
    public class LinuxPlayerAnyPlatformTests
    {
        /// <summary>
        /// Tests that get bash command with wav returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithWav_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.wav"));
        }

        /// <summary>
        /// Tests that get bash command with upper case wav returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithUpperCaseWav_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.WAV"));
        }

        /// <summary>
        /// Tests that get bash command with mixed case wav returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithMixedCaseWav_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.WaV"));
        }

        /// <summary>
        /// Tests that get bash command with mp 3 returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithMp3_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.mp3"));
        }

        /// <summary>
        /// Tests that get bash command with ogg returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithOgg_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.ogg"));
        }

        /// <summary>
        /// Tests that get bash command with flac returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithFlac_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.flac"));
        }

        /// <summary>
        /// Tests that get bash command with no extension returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithNoExtension_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("testfile"));
        }

        /// <summary>
        /// Tests that get bash command with empty string returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithEmptyString_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand(string.Empty));
        }

        /// <summary>
        /// Tests that get bash command with dot wav in middle returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithDotWavInMiddle_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.wav.mp3"));
        }

        /// <summary>
        /// Tests that get bash command with spaces in path returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithSpacesInPath_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("/path/to/my file.wav"));
        }

        /// <summary>
        /// Tests that get bash command with long path returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithLongPath_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("/very/long/path/to/file.wav"));
        }

        /// <summary>
        /// Tests that get bash command with relative path returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithRelativePath_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("./relative/path/file.wav"));
        }

        /// <summary>
        /// Tests that get bash command with special characters returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithSpecialCharacters_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test@#$.wav"));
        }

        /// <summary>
        /// Tests that get bash command with multiple dots returns ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_WithMultipleDots_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("file.name.with.dots.wav"));
        }

        /// <summary>
        /// Tests that get bash command with null still returns the playback tool
        /// </summary>
        [Fact]
        public void GetBashCommand_WithNull_ReturnsFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand(null));
        }

        /// <summary>
        /// Tests that get bash command case insensitive check all return ffplay
        /// </summary>
        [Fact]
        public void GetBashCommand_CaseInsensitiveCheck_AllReturnFfplay()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.wav"));
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.WAV"));
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.WaV"));
            Assert.Equal("ffplay -nodisp -autoexit", player.GetBashCommand("test.wAv"));
        }

        /// <summary>
        /// Tests that constructor should initialize properly
        /// </summary>
        [Fact]
        public void Constructor_ShouldInitializeProperly()
        {
            LinuxPlayer player = new LinuxPlayer();
            Assert.NotNull(player);
            Assert.False(player.Playing);
            Assert.False(player.Paused);
        }
    }
}
