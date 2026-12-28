using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Validates the H0 tracker and audit documentation. The generated compatibility
    ///     report under /compatibility is intentionally ignored and not part of the repository.
    /// </summary>
    public class CompatibilityManifestTests
    {
        /// <summary>
        /// Finds the root
        /// </summary>
        /// <returns>The directory</returns>
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            return directory;
        }

        /// <summary>
        /// Tests that h 0 documentation and tracker exist and cover architecture decisions
        /// </summary>
        [Fact]
        public void H0DocumentationAndTracker_ExistAndCoverArchitectureDecisions()
        {
            string root = FindRoot();
            Assert.False(string.IsNullOrEmpty(root));
            string audit = File.ReadAllText(Path.Combine(root, "docs", "implementation", "alis2d-audit.md"));
            string adr = File.ReadAllText(Path.Combine(root, "docs", "implementation", "alis2d-adr.md"));
            Assert.Contains("H0", audit);
            Assert.Contains("TileSets/TileMaps", audit);
            Assert.Contains("CMP-01", audit);
            Assert.Contains("ADR-01", adr);
            Assert.Contains("ADR-06", adr);
            Assert.Contains("Y down", adr);

            using JsonDocument tracker = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "docs", "implementation", "alis2d-tracker.json")));
            Assert.Equal(1, tracker.RootElement.GetProperty("schemaVersion").GetInt32());
            Assert.True(tracker.RootElement.GetProperty("items").GetArrayLength() >= 6);
        }
    }
}
