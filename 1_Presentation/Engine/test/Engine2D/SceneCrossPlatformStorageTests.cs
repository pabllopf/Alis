using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Cross-platform tests overriding browser detection/storage to cover desktop and browser branches.</summary>
    public class SceneCrossPlatformStorageTests
    {
        /// <summary>
        /// Tests that engine 2 d platform default detection and overrides work
        /// </summary>
        [Fact]
        public void Engine2DPlatform_DefaultDetectionAndOverridesWork()
        {
            try
            {
                Engine2DPlatform.ResetOverrides();
                bool expected = OperatingSystem.IsBrowser();
                Assert.Equal(expected, Engine2DPlatform.IsBrowser());
                Engine2DPlatform.SetBrowserOverride(() => true);
                Assert.True(Engine2DPlatform.IsBrowser());
                Engine2DPlatform.SetBrowserOverride(() => false);
                Assert.False(Engine2DPlatform.IsBrowser());
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
            }
        }

        /// <summary>
        /// Tests that scene storage browser branches save load list and delete
        /// </summary>
        [Fact]
        public void SceneStorage_BrowserBranchesSaveLoadListAndDelete()
        {
            Dictionary<string, string> storage = new Dictionary<string, string>(StringComparer.Ordinal);
            bool available = true;
            try
            {
                Engine2DPlatform.SetBrowserOverride(
                    () => true,
                    key => storage.TryGetValue(key, out string value) ? value : null,
                    (key, value) =>
                    {
                        if (!available)
                        {
                            return false;
                        }

                        storage[key] = value;
                        return true;
                    },
                    key => storage.Remove(key),
                    prefix =>
                    {
                        List<string> keys = new List<string>();
                        foreach (string key in storage.Keys)
                        {
                            if (key.StartsWith(prefix, StringComparison.Ordinal))
                            {
                                keys.Add(key);
                            }
                        }

                        return keys.ToArray();
                    });

                Assert.True(SceneStorage.Save(null, "Level 1", "{\"a\":1}", out string location));
                Assert.Contains("browser storage: alis:scene.Level 1", location);
                Assert.True(SceneStorage.TryLoad(null, "Level 1", out string json, out location));
                Assert.Equal("{\"a\":1}", json);
                Assert.Equal("browser storage: alis:scene.Level 1", location);
                List<string> scenes = SceneStorage.ListScenes(null);
                Assert.Contains("Level 1", scenes);
                storage["other.key"] = "ignored";
                storage["scene."] = "empty-name";
                scenes = SceneStorage.ListScenes(null);
                Assert.DoesNotContain("", scenes);
                Assert.True(SceneStorage.Delete(null, "Level 1"));
                Assert.False(SceneStorage.Delete(null, "Level 1"));
                Assert.False(SceneStorage.TryLoad(null, "Level 1", out _, out location));
                Assert.Contains("not found", location);

                available = false;
                Assert.False(SceneStorage.Save(null, "Unavailable", "{}", out location));
                Assert.Contains("unavailable", location);
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
            }
        }

        /// <summary>
        /// Tests that save system browser backend and default backend use platform bridge
        /// </summary>
        [Fact]
        public void SaveSystem_BrowserBackendAndDefaultBackendUsePlatformBridge()
        {
            Dictionary<string, string> storage = new Dictionary<string, string>(StringComparer.Ordinal);
            bool available = true;
            try
            {
                Engine2DPlatform.SetBrowserOverride(
                    () => true,
                    key => storage.TryGetValue(key, out string value) ? value : null,
                    (key, value) =>
                    {
                        if (!available)
                        {
                            return false;
                        }

                        storage[key] = value;
                        return true;
                    },
                    key => storage.Remove(key),
                    prefix =>
                    {
                        List<string> keys = new List<string>();
                        foreach (string key in storage.Keys)
                        {
                            if (key.StartsWith(prefix, StringComparison.Ordinal))
                            {
                                keys.Add(key);
                            }
                        }

                        return keys.ToArray();
                    });

                BrowserSaveStorageBackend browser = new BrowserSaveStorageBackend();
                Assert.False(browser.TryRead("missing", out _, out string error));
                Assert.Contains("not found", error);
                Assert.True(browser.TryWrite("key", "value", out error));
                Assert.True(browser.TryRead("key", out string value, out error));
                Assert.Equal("value", value);
                Assert.True(browser.TryDelete("key", out error));
                Assert.False(browser.TryRead("key", out _, out error));

                available = false;
                Assert.False(browser.TryWrite("quota", "value", out error));
                Assert.Contains("quota", error);
                available = true;

                Assert.IsType<BrowserSaveStorageBackend>(SceneSaveStore.CreateDefaultBackend());
                SceneSaveStore store = new SceneSaveStore();
                SceneSaveDocument document = new SceneSaveDocument { Slot = "slot", SceneJson = "{\"Name\":\"S\"}" };
                Assert.True(store.Save("slot", document, out SceneSaveStoreResult result), result.Message);
                Assert.True(store.TryLoad("slot", out SceneSaveDocument loaded, out result), result.Message);
                Assert.Equal("slot", loaded.Slot);
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
            }
        }
    }
}
