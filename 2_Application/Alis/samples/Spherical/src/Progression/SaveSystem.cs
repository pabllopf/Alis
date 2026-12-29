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
    public static class SphericalSaveSystem
    {
        public static readonly JsonSerializerOptions JsonOptions = SphericalJsonContext.Default.Options;

        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "Alis", "Spherical");
        }

        public static string ProgressPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "progress.pzspherical");
        }

        public static string SettingsPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "settings.json");
        }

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

    public sealed class SphericalConfiguration
    {
        public readonly string Directory;
        public ProgressState Progress;
        public SphericalSettings Settings => Progress.Settings;
        public string LastError = string.Empty;

        public SphericalConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? SphericalSaveSystem.GetDefaultDirectory() : directory;
            Progress = SphericalSaveSystem.LoadProgress(Directory, out string error);
            if (!string.IsNullOrEmpty(error)) LastError = error;
            SphericalSettings disk = SphericalSaveSystem.LoadSettings(Directory, out string serr);
            if (string.IsNullOrEmpty(serr)) Progress.Settings = disk;
            Progress.Settings.Sanitize();
        }

        public bool SaveProgress()
        {
            bool ok = SphericalSaveSystem.SaveProgress(Directory, Progress, out string error);
            LastError = error;
            return ok;
        }

        public bool SaveSettings()
        {
            bool a = SphericalSaveSystem.SaveSettings(Directory, Progress.Settings, out string error1);
            bool b = SphericalSaveSystem.SaveProgress(Directory, Progress, out string error2);
            LastError = !string.IsNullOrEmpty(error1) ? error1 : error2;
            return a && b;
        }

        public void Reload()
        {
            Progress = SphericalSaveSystem.LoadProgress(Directory, out string error);
            LastError = error;
        }
    }
}
