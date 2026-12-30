// --------------------------------------------------------------------------
//  File:LocalizationAndAssetTests.cs
//  Alis: MECHANIC EMPIRE - EN/ES/FR tables and embedded asset pack validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Extension.Language.Translator;
using Xunit;

namespace Alis.Sample.MechanicEmpire.Tests
{
    /// <summary>
    /// The localization and asset tests class
    /// </summary>
    public sealed class LocalizationAndAssetTests
    {
        /// <summary>
        /// Tests that all languages should share keys and translate game data
        /// </summary>
        [Fact]
        public void AllLanguages_ShouldShareKeysAndTranslateGameData()
        {
            SampleLocalization.Initialize(typeof(MechanicDirector).Assembly);
            IReadOnlyDictionary<string, string> en = SampleLocalization.Table("en");
            IReadOnlyDictionary<string, string> es = SampleLocalization.Table("es");
            IReadOnlyDictionary<string, string> fr = SampleLocalization.Table("fr");
            Assert.True(en.Count > 700);
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), es.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), fr.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Contains(en.Keys, k => es[k] != en[k]);
            Assert.Contains(en.Keys, k => fr[k] != en[k]);

            foreach (ComponentTemplate template in ComponentDatabase.All.Values)
            {
                Assert.True(en.ContainsKey(template.Name), template.Name);
                Assert.True(en.ContainsKey(template.Description), template.Description);
            }
            foreach (ToolDefinition tool in ToolDatabase.All.Values)
            {
                Assert.True(en.ContainsKey(tool.Name), tool.Name);
                Assert.True(en.ContainsKey(tool.Description), tool.Description);
            }
            foreach (RepairOptionDefinition repair in ToolDatabase.RepairOptions.Values)
            {
                Assert.True(en.ContainsKey(repair.Name), repair.Name);
            }
            foreach (WorkshopUpgradeDefinition upgrade in BusinessDatabase.AllUpgrades)
            {
                Assert.True(en.ContainsKey(upgrade.Name), upgrade.Name);
                Assert.True(en.ContainsKey(upgrade.Description), upgrade.Description);
                Assert.True(en.ContainsKey(upgrade.ZoneName), upgrade.ZoneName);
            }
            foreach (VehicleModificationDefinition mod in BusinessDatabase.AllMods)
            {
                Assert.True(en.ContainsKey(mod.Name), mod.Name);
                Assert.True(en.ContainsKey(mod.Description), mod.Description);
                Assert.True(en.ContainsKey(mod.Category), mod.Category);
            }
            foreach (VehicleModelDefinition model in VehicleDatabase.All)
            {
                Assert.True(en.ContainsKey(model.Brand + " " + model.Model), model.Model);
            }
            string[] coreLabels =
            {
                "WORK ORDERS", "DIAGNOSTICS", "ENGINE BAY", "INSPECT", "SEND QUOTE", "VEHICLE VIEW",
                "INVENTORY", "ECONOMY", "EMPLOYEES", "UPGRADES", "CUSTOMIZATION", "TEST TRACK",
                "ACCEPT VEHICLE", "DELIVER & COLLECT PAYMENT", "START TEST DRIVE", "FINISH TEST",
                "PAINT COLOR", "APPLY PAINT", "APPLY VINYL", "BUY CLASSIC", "RESTORE DONE", "SELL CAR"
            };
            foreach (string label in coreLabels)
            {
                Assert.True(en.ContainsKey(label), label);
                Assert.NotEmpty(es[label]);
                Assert.NotEmpty(fr[label]);
            }
            foreach (WorkOrderState state in Enum.GetValues(typeof(WorkOrderState)))
            {
                Assert.True(en.ContainsKey(state.ToString()), state.ToString());
            }
            foreach (EmployeeRole role in Enum.GetValues(typeof(EmployeeRole)))
            {
                Assert.True(en.ContainsKey(role.ToString()), role.ToString());
            }
            foreach (Subsystem subsystem in Enum.GetValues(typeof(Subsystem)))
            {
                Assert.True(en.ContainsKey(subsystem.ToString()), subsystem.ToString());
            }
        }

        /// <summary>
        /// Tests that translate for language and toggle should work through alis translator
        /// </summary>
        [Fact]
        public void TranslateForLanguageAndToggle_ShouldWorkThroughAlisTranslator()
        {
            SampleLocalization.Initialize(typeof(MechanicDirector).Assembly);
            string active = SampleLocalization.CurrentLanguage;
            Assert.Equal("WORK ORDERS", SampleLocalization.TranslateForLanguage("en", "WORK ORDERS"));
            Assert.NotEqual("WORK ORDERS", SampleLocalization.TranslateForLanguage("es", "WORK ORDERS"));
            Assert.NotEqual("WORK ORDERS", SampleLocalization.TranslateForLanguage("fr", "WORK ORDERS"));
            Assert.Equal(active, SampleLocalization.CurrentLanguage);

            string localized = SampleLocalization.TranslateForLanguage("es", "Purchased battery x1");
            Assert.StartsWith("Comprado ", localized);
            SampleLocalization.SetLanguage("en");
            Assert.Equal("es", SampleLocalization.Toggle());
            Assert.Equal("fr", SampleLocalization.Toggle());
            Assert.Equal("en", SampleLocalization.Toggle());
            Assert.Equal("WORK ORDERS", SampleLocalization.Translate("WORK ORDERS"));
        }

        /// <summary>
        /// Tests that embedded asset pack should contain all referenced art and audio
        /// </summary>
        [Fact]
        public void EmbeddedAssetPack_ShouldContainAllReferencedArtAndAudio()
        {
            using Stream stream = typeof(MechanicGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = archive.Entries
                .Where(e => !string.IsNullOrEmpty(e.Name))
                .ToDictionary(e => e.FullName.Replace('\\', '/'), e => e, StringComparer.OrdinalIgnoreCase);
            Assert.True(entries.Count >= 170);
            foreach (VehicleModelDefinition model in VehicleDatabase.All)
            {
                foreach (string view in new[] { "side", "front", "rear", "top" })
                {
                    string key = "Vehicles/" + model.Id + "_" + view + ".bmp";
                    Assert.True(entries.ContainsKey(key), key);
                    AssertBmp(entries[key]);
                }
            }
            AssertBmp(entries["app.bmp"]);
            AssertBmp(entries["Workshop/workshop_bg.bmp"]);
            AssertBmp(entries["Vehicles/engine_bay.bmp"]);
            AssertBmp(entries["Vehicles/underside.bmp"]);
            AssertBmp(entries["Vehicles/interior.bmp"]);
            AssertBmp(entries["Vehicles/test_track.bmp"]);
            foreach (ComponentTemplate template in ComponentDatabase.All.Values)
            {
                string key = "Components/" + template.Id + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertBmp(entries[key]);
            }
            foreach (ToolDefinition tool in ToolDatabase.All.Values)
            {
                string key = "Tools/" + tool.Id + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertBmp(entries[key]);
            }
            foreach (string expected in new[]
                     {
                         "Audio/ambience_workshop.wav", "Audio/engine_loop.wav", "Audio/sfx_click.wav",
                         "Audio/sfx_confirm.wav", "Audio/sfx_error.wav", "Audio/sfx_ratchet.wav",
                         "Audio/sfx_impact.wav", "Audio/sfx_scan.wav", "Audio/sfx_repair.wav",
                         "Audio/sfx_cash.wav", "Audio/sfx_car_start.wav", "Audio/sfx_lift.wav",
                         "Audio/sfx_drain.wav", "Audio/sfx_spray.wav"
                     })
            {
                Assert.True(entries.ContainsKey(expected), expected);
                AssertWav(entries[expected]);
            }
        }

        /// <summary>
        /// Asserts the bmp using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private static void AssertBmp(ZipArchiveEntry entry)
        {
            using Stream s = entry.Open();
            byte[] header = new byte[2];
            Assert.Equal(2, s.Read(header, 0, 2));
            Assert.Equal((byte)'B', header[0]);
            Assert.Equal((byte)'M', header[1]);
            Assert.True(entry.Length > 500);
        }

        /// <summary>
        /// Asserts the wav using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private static void AssertWav(ZipArchiveEntry entry)
        {
            using Stream s = entry.Open();
            byte[] header = new byte[4];
            Assert.Equal(4, s.Read(header, 0, 4));
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(header));
            Assert.True(entry.Length > 100);
        }
    }
}
