// --------------------------------------------------------------------------
//  File:SaveSystem.cs
//  Alis: SPHERICAL - versioned plain-text persistence for campaign progress, settings and custom levels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The spherical save system class
    /// </summary>
    public static class SphericalSaveSystem
    {
        /// <summary>
        /// The options
        /// </summary>
        public static readonly JsonSerializerOptions JsonOptions = SphericalJsonContext.Default.Options;

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "Alis", "Spherical");
        }

        /// <summary>
        /// Progresses the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string ProgressPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "progress.pzspherical");
        }

        /// <summary>
        /// Settingses the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string SettingsPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "settings.json");
        }

        /// <summary>
        /// Saves the progress using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="state">The state</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveProgress(string directory, ProgressState state, out string error)
        {
            error = string.Empty;
            try
            {
                if (state == null) state = new ProgressState();
                state.EnsureDefaults();
                string dir = string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
                Directory.CreateDirectory(dir);
                string json = JsonSerializer.Serialize(state, SphericalJsonContext.Default.ProgressState);
                string path = ProgressPath(dir);
                string tmp = path + ".tmp";
                StringBuilder sb = new StringBuilder(json.Length + 80);
                sb.AppendLine(SphericalConstants.SaveHeader).AppendLine(json).AppendLine(SphericalConstants.SaveEnd);
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the progress using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The progress state</returns>
        public static ProgressState LoadProgress(string directory, out string error)
        {
            error = string.Empty;
            string path = ProgressPath(directory);
            if (!File.Exists(path)) { ProgressState fresh = new ProgressState(); fresh.EnsureDefaults(); return fresh; }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 3 || lines[0].Trim().Trim('\uFEFF') != SphericalConstants.SaveHeader || lines[lines.Length - 1].Trim() != SphericalConstants.SaveEnd)
                {
                    error = "Save file is corrupted or truncated.";
                    ProgressState fallback = new ProgressState(); fallback.EnsureDefaults(); return fallback;
                }
                string json = lines[1].Trim();
                if (json.Length == 0) { error = "Save payload is empty."; ProgressState fallback = new ProgressState(); fallback.EnsureDefaults(); return fallback; }
                ProgressState state = JsonSerializer.Deserialize(json, SphericalJsonContext.Default.ProgressState);
                if (state == null) state = new ProgressState();
                state.EnsureDefaults();
                if (state.Version != SphericalConstants.SaveVersion) { error = "Unsupported save version " + state.Version + "."; }
                return state;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                ProgressState fallback = new ProgressState(); fallback.EnsureDefaults(); return fallback;
            }
        }

        /// <summary>
        /// Saves the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="settings">The settings</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveSettings(string directory, SphericalSettings settings, out string error)
        {
            error = string.Empty;
            try
            {
                if (settings == null) settings = new SphericalSettings();
                settings.Sanitize();
                string dir = string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
                Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath(dir), JsonSerializer.Serialize(settings, SphericalJsonContext.Default.SphericalSettings), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = "Settings save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The spherical settings</returns>
        public static SphericalSettings LoadSettings(string directory, out string error)
        {
            error = string.Empty;
            string path = SettingsPath(directory);
            if (!File.Exists(path)) return new SphericalSettings();
            try
            {
                SphericalSettings s = JsonSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8), SphericalJsonContext.Default.SphericalSettings);
                if (s == null) s = new SphericalSettings();
                s.Sanitize();
                return s;
            }
            catch (Exception ex) { error = "Settings load failed: " + ex.Message; return new SphericalSettings(); }
        }

        /// <summary>
        /// Deletes the progress using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool DeleteProgress(string directory, out string error)
        {
            error = string.Empty;
            try
            {
                string path = ProgressPath(directory);
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }
    }

    /// <summary>
    /// The spherical configuration class
    /// </summary>
    public sealed class SphericalConfiguration
    {
        /// <summary>
        /// The directory
        /// </summary>
        public readonly string Directory;
        /// <summary>
        /// The progress
        /// </summary>
        public ProgressState Progress;
        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public SphericalSettings Settings => Progress.Settings;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastError = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="SphericalConfiguration"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public SphericalConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? SphericalSaveSystem.GetDefaultDirectory() : directory;
            Progress = SphericalSaveSystem.LoadProgress(Directory, out string error);
            if (!string.IsNullOrEmpty(error)) LastError = error;
            SphericalSettings disk = SphericalSaveSystem.LoadSettings(Directory, out string serr);
            if (string.IsNullOrEmpty(serr)) Progress.Settings = disk;
            Progress.Settings.Sanitize();
        }

        /// <summary>
        /// Saves the progress
        /// </summary>
        /// <returns>The ok</returns>
        public bool SaveProgress()
        {
            bool ok = SphericalSaveSystem.SaveProgress(Directory, Progress, out string error);
            LastError = error;
            return ok;
        }

        /// <summary>
        /// Saves the settings
        /// </summary>
        /// <returns>The bool</returns>
        public bool SaveSettings()
        {
            bool a = SphericalSaveSystem.SaveSettings(Directory, Progress.Settings, out string error1);
            bool b = SphericalSaveSystem.SaveProgress(Directory, Progress, out string error2);
            LastError = !string.IsNullOrEmpty(error1) ? error1 : error2;
            return a && b;
        }

        /// <summary>
        /// Reloads this instance
        /// </summary>
        public void Reload()
        {
            Progress = SphericalSaveSystem.LoadProgress(Directory, out string error);
            LastError = error;
        }
    }
}
