using System;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms.Web;

namespace Alis.App.Hub.Localization
{
    /// <summary>
    ///     Registers the embedded Hub translation catalogs and platform persistence hooks.
    /// </summary>
    public static class HubLocalization
    {
        private static readonly string[,] SupportedLanguages =
        {
            {"en", "English", "English"},
            {"es", "Español", "Spanish"},
            {"fr", "Français", "French"},
            {"de", "Deutsch", "German"},
            {"pt", "Português", "Portuguese"},
            {"it", "Italiano", "Italian"}
        };

        private const string PreferenceKey = "hub.language";
        private const string PreferenceFile = "alis_hub_language.txt";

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

        /// <summary>Returns the embedded catalog JSON for the given language code, or null.</summary>
        internal static string ReadEmbeddedCatalog(string code)
        {
            Assembly assembly = typeof(HubLocalization).Assembly;
            string resourceName = "Alis.App.Hub.Localization.Locales." + code + ".json";
            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                return null;
            }

            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private static string ReadExternalCatalog(string code)
        {
            if (OperatingSystem.IsBrowser())
            {
                return null;
            }

            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Localization", "Locales", code + ".json");
                return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            }
            catch
            {
                return null;
            }
        }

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
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), PreferenceFile), code, Encoding.UTF8);
                }
            }
            catch
            {
                // Persistence is best-effort.
            }
        }
    }
}
