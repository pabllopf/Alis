using System;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms.Web;

namespace Alis.App.Engine.Localization
{
    /// <summary>
    ///     Registers the embedded Engine translation catalogs and platform persistence hooks.
    /// </summary>
    public static class EngineLocalization
    {
        /// <summary>Supported language descriptors: code, native name, English name.</summary>
        private static readonly string[,] SupportedLanguages =
        {
            {"en", "English", "English"},
            {"es", "Español", "Spanish"},
            {"fr", "Français", "French"},
            {"de", "Deutsch", "German"},
            {"pt", "Português", "Portuguese"},
            {"it", "Italiano", "Italian"}
        };

        /// <summary>
        /// The preference key
        /// </summary>
        private const string PreferenceKey = "engine.language";
        /// <summary>
        /// The preference file
        /// </summary>
        private const string PreferenceFile = "alis_engine_language.txt";

        /// <summary>Gets whether localization has been initialized.</summary>
        public static bool IsInitialized { get; private set; }

        /// <summary>Gets the active language code.</summary>
        public static string CurrentLanguage => Loc.CurrentLanguage;

        /// <summary>Registers all catalogs and resolves the startup language once.</summary>
        public static void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            IsInitialized = true;
            Loc.Reset();
            Loc.PreferenceLoader = LoadPreference;
            Loc.PreferenceSaver = SavePreference;

            for (int i = 0; i < SupportedLanguages.GetLength(0); i++)
            {
                string code = SupportedLanguages[i, 0];
                string nativeName = SupportedLanguages[i, 1];
                string englishName = SupportedLanguages[i, 2];
                string json = ReadEmbeddedCatalog(code);
                Loc.RegisterLanguage(code, nativeName, englishName, string.IsNullOrEmpty(json) ? "{}" : json);
                string external = ReadExternalCatalog(code);
                if (!string.IsNullOrEmpty(external))
                {
                    try
                    {
                        Loc.RegisterEntries(code, external);
                    }
                    catch
                    {
                        // Ignore malformed external translations; embedded catalogs stay active.
                    }
                }
            }

            Loc.Initialize("en");
        }

        /// <summary>Reloads embedded/external catalogs and re-resolves the active language.</summary>
        public static void Reload()
        {
            IsInitialized = false;
            Initialize();
        }

        /// <summary>Changes the active language and persists the selection.</summary>
        public static bool SetLanguage(string code) => Loc.SetLanguage(code);

        /// <summary>Re-reads external override catalogs from disk (desktop hosts only).</summary>
        public static void ReloadExternalCatalogs()
        {
            if (OperatingSystem.IsBrowser())
            {
                return;
            }

            for (int i = 0; i < SupportedLanguages.GetLength(0); i++)
            {
                string code = SupportedLanguages[i, 0];
                string external = ReadExternalCatalog(code);
                if (!string.IsNullOrEmpty(external))
                {
                    try
                    {
                        Loc.RegisterEntries(code, external);
                    }
                    catch
                    {
                        // Ignore malformed override files.
                    }
                }
            }
        }

        /// <summary>Returns the embedded catalog JSON for the given language code, or null.</summary>
        internal static string ReadEmbeddedCatalog(string code)
        {
#pragma warning disable ALIS001 // Embedded manifest resources are preserved by NativeAOT and trimming; no runtime type discovery.
            Assembly assembly = typeof(EngineLocalization).Assembly;
            string resourceName = "Alis.App.Engine.Localization.Locales." + code + ".json";
            using Stream stream = assembly.GetManifestResourceStream(resourceName);
#pragma warning restore ALIS001
            if (stream == null)
            {
                return null;
            }

            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        /// <summary>
        /// Reads the external catalog using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <returns>The string</returns>
        private static string ReadExternalCatalog(string code)
        {
            if (OperatingSystem.IsBrowser())
            {
                return null;
            }

            try
            {
                string[] candidates =
                {
                    Path.Combine(AppContext.BaseDirectory, "Localization", "Locales", code + ".json"),
                    Path.Combine(Directory.GetCurrentDirectory(), "Localization", "Locales", code + ".json")
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (File.Exists(candidates[i]))
                    {
                        return File.ReadAllText(candidates[i], Encoding.UTF8);
                    }
                }
            }
            catch
            {
                // External overrides are optional.
            }

            return null;
        }

        /// <summary>
        /// Loads the preference
        /// </summary>
        /// <returns>The string</returns>
        private static string LoadPreference()
        {
            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    return EmscriptenWeb.StorageGet(PreferenceKey) ?? string.Empty;
                }

                string path = Path.Combine(Path.GetTempPath(), PreferenceFile);
                return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Saves the preference using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        private static void SavePreference(string code)
        {
            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    EmscriptenWeb.StorageSet(PreferenceKey, code);
                }
                else
                {
                    Alis.App.Engine.Core.AtomicFile.WriteAllText(Path.Combine(Path.GetTempPath(), PreferenceFile), code,
                        Encoding.UTF8);
                }
            }
            catch
            {
                // Persistence is best-effort.
            }
        }
    }
}
