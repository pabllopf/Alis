using System;
using System.IO;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers preference file failure handling of <see cref="GraphicsBackendSelector" />.
    /// </summary>
    public class GraphicsBackendSelectorFailureCoverageTests
    {
        /// <summary>
        ///     Verifies an unreadable preference file is treated as no saved preference.
        /// </summary>
        [Fact]
        public void ShouldReturnEmptyWhenPreferenceFileIsUnreadable()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string previousTemp = Environment.GetEnvironmentVariable("TMPDIR");
            string previousEnvironment = Environment.GetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable);
            string directory = Directory.CreateTempSubdirectory("alis-graphics-").FullName;
            string path = Path.Combine(directory, "alis_graphics_backend.txt");
            try
            {
                File.WriteAllText(path, "saved-backend");
                File.SetUnixFileMode(path, UnixFileMode.None);
                Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllText(path));
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, null);
                Environment.SetEnvironmentVariable("TMPDIR", directory);

                Assert.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId());
            }
            finally
            {
                Environment.SetEnvironmentVariable("TMPDIR", previousTemp);
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, previousEnvironment);
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        ///     Verifies an unwritable preference file failure is ignored and leaves the file unchanged.
        /// </summary>
        [Fact]
        public void ShouldIgnorePreferenceFileWriteFailure()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string previousTemp = Environment.GetEnvironmentVariable("TMPDIR");
            string directory = Directory.CreateTempSubdirectory("alis-graphics-").FullName;
            string path = Path.Combine(directory, "alis_graphics_backend.txt");
            try
            {
                File.WriteAllText(path, "saved-backend");
                File.SetUnixFileMode(path, UnixFileMode.None);
                Environment.SetEnvironmentVariable("TMPDIR", directory);

                Assert.Null(Record.Exception(() => GraphicsBackendSelector.SetPreferredBackendId("new-backend")));

                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                Assert.Equal("saved-backend", File.ReadAllText(path));
            }
            finally
            {
                Environment.SetEnvironmentVariable("TMPDIR", previousTemp);
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                Directory.Delete(directory, true);
            }
        }
    }
}
