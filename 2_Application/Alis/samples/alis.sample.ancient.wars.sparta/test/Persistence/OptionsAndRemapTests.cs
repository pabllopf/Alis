//  --------------------------------------------------------------------------
//  File:OptionsAndRemapTests.cs
//  Tests for remappable keys, UI scale and accessibility options persistence (F5-02/F5-07)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Covers key remapping and persistent accessibility/video options.</summary>
    public class OptionsAndRemapTests
    {
        /// <summary>Default bindings are unique and every action resolves to its default key.</summary>
        [Fact]
        public void ShouldProvideUniqueDefaultKeyBindings()
        {
            Dictionary<string, string> bindings = KeyBindingCatalog.DefaultBindings();
            HashSet<string> seen = new HashSet<string>();
            foreach (string action in KeyBindingCatalog.Actions)
            {
                Assert.True(bindings.ContainsKey(action), action);
                Assert.True(seen.Add(bindings[action]), $"Duplicate default for {action}");
                Assert.NotEqual(ConsoleKey.None, KeyBindingCatalog.Resolve(bindings, action));
            }

            Assert.Equal(ConsoleKey.Spacebar, KeyBindingCatalog.Resolve(bindings, "pause"));
            Assert.Equal(ConsoleKey.P, KeyBindingCatalog.Resolve(bindings, "patrol"));
            Assert.Equal(ConsoleKey.S, KeyBindingCatalog.Resolve(bindings, "stop"));
        }

        /// <summary>Cycling a key picks a key not used by another action and normalization repairs duplicates.</summary>
        [Fact]
        public void ShouldCycleToFreeKeyAndNormalizeDuplicates()
        {
            Dictionary<string, string> bindings = KeyBindingCatalog.DefaultBindings();
            ConsoleKey next = KeyBindingCatalog.NextAvailable(bindings, "patrol");
            Assert.NotEqual(ConsoleKey.P, next);
            foreach (string other in KeyBindingCatalog.Actions)
            {
                if (other != "patrol")
                {
                    Assert.NotEqual(next, KeyBindingCatalog.Resolve(bindings, other));
                }
            }

            bindings["stop"] = bindings["pause"];
            bindings["bogus"] = "Z";
            KeyBindingCatalog.Normalize(bindings);
            Assert.NotEqual(bindings["stop"], bindings["pause"]);
            Assert.False(bindings.ContainsKey("bogus"));
            Assert.Equal(KeyBindingCatalog.Actions.Length, bindings.Count);
        }

        /// <summary>Profile options roundtrip to disk, clamp UI scale and preserve custom bindings.</summary>
        [Fact]
        public void ShouldPersistRemapUiScaleAndAccessibilityOptions()
        {
            string path = Path.Combine(Path.GetTempPath(), "alis_profile_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PlayerProfile profile = new PlayerProfile
                {
                    Language = "es",
                    UiScale = 1.25f,
                    ShowTutorialHints = false,
                    ShowObjectivesHud = false,
                    AutoSaveOnVictory = true,
                    PauseOnFocusLost = false,
                    KeyBindings = KeyBindingCatalog.DefaultBindings()
                };
                profile.KeyBindings["pause"] = ConsoleKey.B.ToString();
                ProfileStore.Save(profile, path);

                PlayerProfile loaded = ProfileStore.Load(path);
                Assert.Equal("es", loaded.Language);
                Assert.Equal(1.25f, loaded.UiScale, 3);
                Assert.False(loaded.ShowTutorialHints);
                Assert.False(loaded.ShowObjectivesHud);
                Assert.True(loaded.AutoSaveOnVictory);
                Assert.False(loaded.PauseOnFocusLost);
                Assert.Equal(ConsoleKey.B, KeyBindingCatalog.Resolve(loaded.KeyBindings, "pause"));
                Assert.Equal(ConsoleKey.P, KeyBindingCatalog.Resolve(loaded.KeyBindings, "patrol"));

                loaded.UiScale = 9f;
                ProfileStore.Save(loaded, path);
                Assert.Equal(1.3f, ProfileStore.Load(path).UiScale, 3);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
