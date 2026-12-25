using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Valida el manifiesto de compatibilidad H0, el tracker y la documentación de auditoría.
    /// </summary>
    public class CompatibilityManifestTests
    {
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            return directory;
        }

        [Fact]
        public void CompatibilityManifest_ContainsAllRequiredTargetsAndHonestStatuses()
        {
            string root = FindRoot();
            Assert.False(string.IsNullOrEmpty(root));
            string path = Path.Combine(root, "compatibility", "results.json");
            Assert.True(File.Exists(path));
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement rootElement = document.RootElement;
            Assert.Equal(1, rootElement.GetProperty("schemaVersion").GetInt32());

            HashSet<string> expectedTfms = new HashSet<string>
            {
                "netcoreapp2.0", "netcoreapp2.1", "netcoreapp2.2", "netcoreapp3.0", "netcoreapp3.1",
                "net5.0", "net6.0", "net7.0", "net8.0", "net9.0", "net10.0",
                "netstandard2.0", "netstandard2.1", "net471", "net472", "net48", "net481"
            };
            HashSet<string> expectedRids = new HashSet<string>
            {
                "win-x64", "win-x86", "win-arm64", "linux-x64", "linux-musl-x64", "linux-arm",
                "linux-arm64", "linux-musl-arm", "linux-musl-arm64", "osx-x64", "osx-arm64", "browser-wasm"
            };
            HashSet<string> allowedStatuses = new HashSet<string>
            {
                "UNASSESSED", "COMPILED", "LOADED", "RAN_HEADLESS", "RAN_SOFTWARE",
                "RAN_ACCELERATED", "CERTIFIED", "BLOCKED", "NOT_APPLICABLE", "PLANNED"
            };

            HashSet<string> actualTfms = new HashSet<string>();
            HashSet<string> actualRids = new HashSet<string>();
            bool plannedAndroid = false;
            bool plannedIos = false;
            foreach (JsonElement item in rootElement.GetProperty("cases").EnumerateArray())
            {
                string status = item.GetProperty("status").GetString();
                Assert.Contains(status, allowedStatuses);
                Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("reason").GetString()));
                string kind = item.GetProperty("kind").GetString();
                if (kind == "tfm")
                {
                    actualTfms.Add(item.GetProperty("tfm").GetString());
                }
                else if (kind == "rid")
                {
                    actualRids.Add(item.GetProperty("rid").GetString());
                }
                else if (kind == "platform")
                {
                    string platform = item.GetProperty("profile").GetString();
                    if (status != "PLANNED")
                    {
                        continue;
                    }

                    if (item.TryGetProperty("reason", out JsonElement reason) &&
                        reason.GetString().Contains("android", StringComparison.OrdinalIgnoreCase))
                    {
                        plannedAndroid = true;
                    }

                    if (item.TryGetProperty("reason", out JsonElement reasonIos) &&
                        reasonIos.GetString().Contains("ios", StringComparison.OrdinalIgnoreCase))
                    {
                        plannedIos = true;
                    }
                }
            }

            Assert.Equal(expectedTfms, actualTfms);
            Assert.Equal(expectedRids, actualRids);
            Assert.True(plannedAndroid);
            Assert.True(plannedIos);
            Assert.Equal("PLANNED", rootElement.GetProperty("plannedPlatforms").GetProperty("Android").GetString());
            Assert.Equal("PLANNED", rootElement.GetProperty("plannedPlatforms").GetProperty("iOS").GetString());
        }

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
            Assert.Contains("Y hacia abajo", adr);

            using JsonDocument tracker = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "docs", "implementation", "alis2d-tracker.json")));
            Assert.Equal(1, tracker.RootElement.GetProperty("schemaVersion").GetInt32());
            Assert.True(tracker.RootElement.GetProperty("items").GetArrayLength() >= 6);
        }
    }
}
