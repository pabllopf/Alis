//  --------------------------------------------------------------------------
//  File:ProfileStore.cs
//  Alis Sample RTS - persistent player options and campaign progress (JSON)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Loads and saves <see cref="PlayerProfile" /> as JSON in the user data directory.</summary>
    public static class ProfileStore
    {
        /// <summary>Returns the default profile file path (or the ALIS_RTS_PROFILE override).</summary>
        /// <returns>Absolute profile path.</returns>
        public static string DefaultPath()
        {
            string overridePath = Environment.GetEnvironmentVariable("ALIS_RTS_PROFILE");
            if (!string.IsNullOrEmpty(overridePath))
            {
                return overridePath;
            }

            if (OperatingSystem.IsBrowser())
            {
                return "/alis/AncientWarsSparta/profile.json";
            }

            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                root = Path.GetTempPath();
            }

            return Path.Combine(root, "AlisSample", "AncientWarsSparta", "profile.json");
        }

        /// <summary>Loads the profile from disk, returning defaults when missing or corrupted.</summary>
        /// <param name="path">Optional explicit path.</param>
        /// <returns>A normalized profile.</returns>
        public static PlayerProfile Load(string path = null)
        {
            string file = string.IsNullOrEmpty(path) ? DefaultPath() : path;
            PlayerProfile profile = null;
            try
            {
                if (PersistentStorage.FileExists(file))
                {
                    profile = ProfileFromJson(PersistentStorage.ReadAllText(file));
                }
            }
            catch (Exception)
            {
                profile = null;
            }

            profile ??= new PlayerProfile();
            Normalize(profile);
            return profile;
        }

        /// <summary>Saves the profile as JSON, creating parent directories when needed.</summary>
        /// <param name="profile">Profile to persist.</param>
        /// <param name="path">Optional explicit path.</param>
        public static void Save(PlayerProfile profile, string path = null)
        {
            if (profile == null)
            {
                return;
            }

            Normalize(profile);
            string file = string.IsNullOrEmpty(path) ? DefaultPath() : path;
            WriteProfileFile(file, profile);
            if (string.IsNullOrEmpty(path))
            {
                // Keep a per-identity archive beside the active profile so several local players coexist.
                WriteProfileFile(ArchivePath(profile.ProfileName, path), profile);
            }
        }

        /// <summary>Lists the local profiles known to the active profile directory (active identity first).</summary>
        /// <param name="path">Optional explicit active profile path.</param>
        /// <returns>Distinct display names; never empty.</returns>
        public static List<string> ListProfiles(string path = null)
        {
            List<string> names = new List<string>();
            PlayerProfile active = Load(path);
            AddUniqueName(names, active.ProfileName);
            string folder = ProfilesFolder(path);
            try
            {
                if (PersistentStorage.DirectoryExists(folder))
                {
                    foreach (string file in PersistentStorage.GetFiles(folder, "profile_*.json"))
                    {
                        AddUniqueName(names, ReadProfileFile(file).ProfileName);
                    }
                }
            }
            catch (Exception)
            {
                // An unreadable archive directory falls back to the active identity.
            }

            return names;
        }

        /// <summary>Creates a new local profile (or selects an existing one with the same name).</summary>
        /// <param name="name">Requested display name; trimmed to 20 characters.</param>
        /// <param name="path">Optional explicit active profile path.</param>
        /// <returns>The newly created or selected profile.</returns>
        public static PlayerProfile CreateProfile(string name, string path = null)
        {
            string clean = CleanProfileName(name);
            PlayerProfile active = Load(path);
            if (string.Equals(active.ProfileName, clean, StringComparison.OrdinalIgnoreCase))
            {
                return active;
            }

            List<string> existing = ListProfiles(path);
            for (int i = 0; i < existing.Count; i++)
            {
                if (string.Equals(existing[i], clean, StringComparison.OrdinalIgnoreCase))
                {
                    return SelectProfile(existing[i], path);
                }
            }

            WriteProfileFile(ArchivePath(active.ProfileName, path), active);
            PlayerProfile created = new PlayerProfile
            {
                ProfileName = clean,
                Language = active.Language,
                Difficulty = active.Difficulty
            };
            Normalize(created);
            WriteProfileFile(ResolveProfileFile(path), created);
            WriteProfileFile(ArchivePath(created.ProfileName, path), created);
            return created;
        }

        /// <summary>Switches the active local profile to an archived identity.</summary>
        /// <param name="name">Profile display name.</param>
        /// <param name="path">Optional explicit active profile path.</param>
        /// <returns>The loaded profile, or null when it does not exist.</returns>
        public static PlayerProfile SelectProfile(string name, string path = null)
        {
            PlayerProfile active = Load(path);
            if (!string.IsNullOrEmpty(name) && string.Equals(active.ProfileName, name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return active;
            }

            string archive = FindArchive(name, path);
            if (string.IsNullOrEmpty(archive))
            {
                return null;
            }

            PlayerProfile target = ReadProfileFile(archive);
            WriteProfileFile(ArchivePath(active.ProfileName, path), active);
            WriteProfileFile(ResolveProfileFile(path), target);
            return target;
        }

        /// <summary>Deletes a local profile when more than one identity exists.</summary>
        /// <param name="name">Profile display name.</param>
        /// <param name="path">Optional explicit active profile path.</param>
        /// <returns>True when the profile was removed.</returns>
        public static bool DeleteProfile(string name, string path = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            List<string> names = ListProfiles(path);
            if (names.Count <= 1)
            {
                return false;
            }

            string archive = FindArchive(name, path);
            if (string.IsNullOrEmpty(archive))
            {
                return false;
            }

            PlayerProfile active = Load(path);
            bool wasActive = string.Equals(active.ProfileName, name.Trim(), StringComparison.OrdinalIgnoreCase);
            try
            {
                PersistentStorage.DeleteFile(archive);
            }
            catch (Exception)
            {
                return false;
            }

            if (wasActive)
            {
                for (int i = 0; i < names.Count; i++)
                {
                    if (string.Equals(names[i], active.ProfileName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string fallback = FindArchive(names[i], path);
                    if (!string.IsNullOrEmpty(fallback))
                    {
                        WriteProfileFile(ResolveProfileFile(path), ReadProfileFile(fallback));
                        break;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Resolves the profile file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string ResolveProfileFile(string path) => string.IsNullOrEmpty(path) ? DefaultPath() : path;

        /// <summary>
        /// Profileses the folder using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string ProfilesFolder(string path)
        {
            string file = ResolveProfileFile(path);
            string directory = Path.GetDirectoryName(file);
            if (string.IsNullOrEmpty(directory))
            {
                directory = Path.Combine(Path.GetTempPath(), "AlisSample");
            }

            return Path.Combine(directory, "profiles");
        }

        /// <summary>
        /// Archives the path using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string ArchivePath(string name, string path)
        {
            return Path.Combine(ProfilesFolder(path), "profile_" + ProfileSlug(name) + ".json");
        }

        /// <summary>
        /// Finds the archive using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string FindArchive(string name, string path)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            string direct = ArchivePath(name, path);
            if (PersistentStorage.FileExists(direct))
            {
                PlayerProfile candidate = ReadProfileFile(direct);
                if (string.Equals(candidate.ProfileName, name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return direct;
                }
            }

            string folder = ProfilesFolder(path);
            try
            {
                if (PersistentStorage.DirectoryExists(folder))
                {
                    foreach (string file in PersistentStorage.GetFiles(folder, "profile_*.json"))
                    {
                        PlayerProfile candidate = ReadProfileFile(file);
                        if (string.Equals(candidate.ProfileName, name.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            return file;
                        }
                    }
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }

            return string.Empty;
        }

        /// <summary>
        /// Profiles the slug using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        private static string ProfileSlug(string name)
        {
            string clean = CleanProfileName(name).ToLowerInvariant();
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < clean.Length; i++)
            {
                char c = clean[i];
                builder.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            return builder.Length == 0 ? "player" : builder.ToString();
        }

        /// <summary>
        /// Cleans the profile name using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        private static string CleanProfileName(string name)
        {
            string clean = string.IsNullOrWhiteSpace(name) ? "Player" : name.Trim();
            return clean.Length > 20 ? clean.Substring(0, 20) : clean;
        }

        /// <summary>
        /// Adds the unique name using the specified names
        /// </summary>
        /// <param name="names">The names</param>
        /// <param name="name">The name</param>
        private static void AddUniqueName(List<string> names, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            for (int i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            names.Add(name);
        }

        /// <summary>
        /// Reads the profile file using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        /// <returns>The profile</returns>
        private static PlayerProfile ReadProfileFile(string file)
        {
            try
            {
                if (PersistentStorage.FileExists(file))
                {
                    PlayerProfile parsed = ProfileFromJson(PersistentStorage.ReadAllText(file)) ?? new PlayerProfile();
                    Normalize(parsed);
                    return parsed;
                }
            }
            catch (Exception)
            {
            }

            PlayerProfile profile = new PlayerProfile();
            Normalize(profile);
            return profile;
        }

        /// <summary>
        /// Writes the profile file using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="profile">The profile</param>
        private static void WriteProfileFile(string file, PlayerProfile profile)
        {
            try
            {
                string directory = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(directory))
                {
                    PersistentStorage.CreateDirectory(directory);
                }

                PersistentStorage.WriteAllText(file, ProfileToJson(profile));
            }
            catch (Exception)
            {
                // A read-only or unavailable user directory must never crash gameplay.
            }
        }

        /// <summary>
        /// Profiles the from json using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The profile</returns>
        private static PlayerProfile ProfileFromJson(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new PlayerProfile();
            }

            JsonElement root = document.RootElement;
            PlayerProfile profile = new PlayerProfile();
            profile.ProfileName = JsonRead.StringValue(root, "ProfileName", profile.ProfileName);
            profile.Language = JsonRead.StringValue(root, "Language", profile.Language);
            profile.Difficulty = JsonRead.StringValue(root, "Difficulty", profile.Difficulty);
            profile.AlwaysShowHealthBars = JsonRead.BoolValue(root, "AlwaysShowHealthBars", profile.AlwaysShowHealthBars);
            profile.Brightness = JsonRead.FloatValue(root, "Brightness", profile.Brightness);
            profile.CameraPanSpeed = JsonRead.FloatValue(root, "CameraPanSpeed", profile.CameraPanSpeed);
            profile.CameraKeySpeed = JsonRead.FloatValue(root, "CameraKeySpeed", profile.CameraKeySpeed);
            profile.MouseSensitivity = JsonRead.FloatValue(root, "MouseSensitivity", profile.MouseSensitivity);
            profile.NetworkAdapter = JsonRead.StringValue(root, "NetworkAdapter", profile.NetworkAdapter);
            profile.NetworkPort = JsonRead.IntValue(root, "NetworkPort", profile.NetworkPort);
            profile.Quality = JsonRead.StringValue(root, "Quality", profile.Quality);
            profile.Resolution = JsonRead.StringValue(root, "Resolution", profile.Resolution);
            profile.Windowed = JsonRead.BoolValue(root, "Windowed", profile.Windowed);
            profile.FpsLimit = JsonRead.IntValue(root, "FpsLimit", profile.FpsLimit);
            profile.Contrast = JsonRead.FloatValue(root, "Contrast", profile.Contrast);
            profile.ShadowsQuality = JsonRead.StringValue(root, "ShadowsQuality", profile.ShadowsQuality);
            profile.WaterReflections = JsonRead.BoolValue(root, "WaterReflections", profile.WaterReflections);
            profile.WaterRefraction = JsonRead.BoolValue(root, "WaterRefraction", profile.WaterRefraction);
            profile.DynamicLights = JsonRead.BoolValue(root, "DynamicLights", profile.DynamicLights);
            profile.Footprints = JsonRead.BoolValue(root, "Footprints", profile.Footprints);
            profile.ParticlesEnabled = JsonRead.BoolValue(root, "ParticlesEnabled", profile.ParticlesEnabled);
            profile.ParticleDensity = JsonRead.FloatValue(root, "ParticleDensity", profile.ParticleDensity);
            profile.ParticleSize = JsonRead.FloatValue(root, "ParticleSize", profile.ParticleSize);
            profile.ParticleLifetime = JsonRead.FloatValue(root, "ParticleLifetime", profile.ParticleLifetime);
            profile.ParticleSpeed = JsonRead.FloatValue(root, "ParticleSpeed", profile.ParticleSpeed);
            profile.ParticleOpacity = JsonRead.FloatValue(root, "ParticleOpacity", profile.ParticleOpacity);
            profile.ParticleBudget = JsonRead.IntValue(root, "ParticleBudget", profile.ParticleBudget);
            profile.ParticleWind = JsonRead.FloatValue(root, "ParticleWind", profile.ParticleWind);
            profile.ShadowOpacity = JsonRead.FloatValue(root, "ShadowOpacity", profile.ShadowOpacity);
            profile.ShadowSoftness = JsonRead.FloatValue(root, "ShadowSoftness", profile.ShadowSoftness);
            profile.ShadowSize = JsonRead.FloatValue(root, "ShadowSize", profile.ShadowSize);
            profile.ShadowOffsetX = JsonRead.FloatValue(root, "ShadowOffsetX", profile.ShadowOffsetX);
            profile.ShadowOffsetY = JsonRead.FloatValue(root, "ShadowOffsetY", profile.ShadowOffsetY);
            profile.LightIntensity = JsonRead.FloatValue(root, "LightIntensity", profile.LightIntensity);
            profile.LightRadius = JsonRead.FloatValue(root, "LightRadius", profile.LightRadius);
            profile.LightFlicker = JsonRead.FloatValue(root, "LightFlicker", profile.LightFlicker);
            profile.NightDarkness = JsonRead.FloatValue(root, "NightDarkness", profile.NightDarkness);
            profile.TerrainTextureQuality = JsonRead.StringValue(root, "TerrainTextureQuality", profile.TerrainTextureQuality);
            profile.ObjectTextureQuality = JsonRead.StringValue(root, "ObjectTextureQuality", profile.ObjectTextureQuality);
            profile.ActorTextureQuality = JsonRead.StringValue(root, "ActorTextureQuality", profile.ActorTextureQuality);
            profile.SelectedMission = JsonRead.StringValue(root, "SelectedMission", profile.SelectedMission);
            profile.CompletedMissions = JsonRead.StringList(root, "CompletedMissions");
            profile.MissionBestStars = new Dictionary<string, int>();
            if (JsonRead.TryGet(root, "MissionBestStars", out JsonElement bestStars) && bestStars.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty pair in bestStars.EnumerateObject())
                {
                    if (pair.Value.ValueKind == JsonValueKind.Number && pair.Value.TryGetInt32(out int stars))
                    {
                        profile.MissionBestStars[pair.Name] = stars;
                    }
                }
            }

            profile.MasterVolume = JsonRead.FloatValue(root, "MasterVolume", profile.MasterVolume);
            profile.MusicVolume = JsonRead.FloatValue(root, "MusicVolume", profile.MusicVolume);
            profile.AmbienceVolume = JsonRead.FloatValue(root, "AmbienceVolume", profile.AmbienceVolume);
            profile.SfxVolume = JsonRead.FloatValue(root, "SfxVolume", profile.SfxVolume);
            profile.VoicesVolume = JsonRead.FloatValue(root, "VoicesVolume", profile.VoicesVolume);
            profile.Muted = JsonRead.BoolValue(root, "Muted", profile.Muted);
            profile.MusicMuted = JsonRead.BoolValue(root, "MusicMuted", profile.MusicMuted);
            profile.AmbienceMuted = JsonRead.BoolValue(root, "AmbienceMuted", profile.AmbienceMuted);
            profile.SfxMuted = JsonRead.BoolValue(root, "SfxMuted", profile.SfxMuted);
            profile.VoicesMuted = JsonRead.BoolValue(root, "VoicesMuted", profile.VoicesMuted);
            profile.UiScale = JsonRead.FloatValue(root, "UiScale", profile.UiScale);
            profile.ShowTutorialHints = JsonRead.BoolValue(root, "ShowTutorialHints", profile.ShowTutorialHints);
            profile.ShowObjectivesHud = JsonRead.BoolValue(root, "ShowObjectivesHud", profile.ShowObjectivesHud);
            profile.AutoSaveOnVictory = JsonRead.BoolValue(root, "AutoSaveOnVictory", profile.AutoSaveOnVictory);
            profile.PauseOnFocusLost = JsonRead.BoolValue(root, "PauseOnFocusLost", profile.PauseOnFocusLost);
            profile.KeyBindings = KeyBindingCatalog.DefaultBindings();
            if (JsonRead.TryGet(root, "KeyBindings", out JsonElement bindings) && bindings.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty pair in bindings.EnumerateObject())
                {
                    if (pair.Value.ValueKind == JsonValueKind.String)
                    {
                        profile.KeyBindings[pair.Name] = pair.Value.GetString();
                    }
                }
            }

            return profile;
        }

        /// <summary>
        /// Profiles the to json using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <returns>The string</returns>
        private static string ProfileToJson(PlayerProfile profile)
        {
            using MemoryStream stream = new MemoryStream();
            using (JsonWriter writer = new JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteString("ProfileName", string.IsNullOrWhiteSpace(profile.ProfileName) ? "Player" : profile.ProfileName);
                writer.WriteString("Language", profile.Language ?? "en");
                writer.WriteString("Difficulty", profile.Difficulty ?? "normal");
                writer.WriteBoolean("AlwaysShowHealthBars", profile.AlwaysShowHealthBars);
                writer.WriteNumber("Brightness", profile.Brightness);
                writer.WriteNumber("CameraPanSpeed", profile.CameraPanSpeed);
                writer.WriteNumber("CameraKeySpeed", profile.CameraKeySpeed);
                writer.WriteNumber("MouseSensitivity", profile.MouseSensitivity);
                writer.WriteString("NetworkAdapter", profile.NetworkAdapter ?? "Auto");
                writer.WriteNumber("NetworkPort", profile.NetworkPort);
                writer.WriteString("Quality", profile.Quality ?? "high");
                writer.WriteString("Resolution", profile.Resolution ?? "1280x720");
                writer.WriteBoolean("Windowed", profile.Windowed);
                writer.WriteNumber("FpsLimit", profile.FpsLimit);
                writer.WriteNumber("Contrast", profile.Contrast);
                writer.WriteString("ShadowsQuality", profile.ShadowsQuality ?? "high");
                writer.WriteBoolean("WaterReflections", profile.WaterReflections);
                writer.WriteBoolean("WaterRefraction", profile.WaterRefraction);
                writer.WriteBoolean("DynamicLights", profile.DynamicLights);
                writer.WriteBoolean("Footprints", profile.Footprints);
                writer.WriteBoolean("ParticlesEnabled", profile.ParticlesEnabled);
                writer.WriteNumber("ParticleDensity", profile.ParticleDensity);
                writer.WriteNumber("ParticleSize", profile.ParticleSize);
                writer.WriteNumber("ParticleLifetime", profile.ParticleLifetime);
                writer.WriteNumber("ParticleSpeed", profile.ParticleSpeed);
                writer.WriteNumber("ParticleOpacity", profile.ParticleOpacity);
                writer.WriteNumber("ParticleBudget", profile.ParticleBudget);
                writer.WriteNumber("ParticleWind", profile.ParticleWind);
                writer.WriteNumber("ShadowOpacity", profile.ShadowOpacity);
                writer.WriteNumber("ShadowSoftness", profile.ShadowSoftness);
                writer.WriteNumber("ShadowSize", profile.ShadowSize);
                writer.WriteNumber("ShadowOffsetX", profile.ShadowOffsetX);
                writer.WriteNumber("ShadowOffsetY", profile.ShadowOffsetY);
                writer.WriteNumber("LightIntensity", profile.LightIntensity);
                writer.WriteNumber("LightRadius", profile.LightRadius);
                writer.WriteNumber("LightFlicker", profile.LightFlicker);
                writer.WriteNumber("NightDarkness", profile.NightDarkness);
                writer.WriteString("TerrainTextureQuality", profile.TerrainTextureQuality ?? "high");
                writer.WriteString("ObjectTextureQuality", profile.ObjectTextureQuality ?? "high");
                writer.WriteString("ActorTextureQuality", profile.ActorTextureQuality ?? "high");
                writer.WriteString("SelectedMission", profile.SelectedMission ?? MissionCatalog.DefaultId);
                writer.WriteStartArray("CompletedMissions");
                if (profile.CompletedMissions != null)
                {
                    foreach (string missionId in profile.CompletedMissions)
                    {
                        writer.WriteStringValue(missionId ?? string.Empty);
                    }
                }

                writer.WriteEndArray();
                writer.WriteStartObject("MissionBestStars");
                if (profile.MissionBestStars != null)
                {
                    List<string> starKeys = new List<string>(profile.MissionBestStars.Keys);
                    starKeys.Sort(StringComparer.Ordinal);
                    foreach (string missionId in starKeys)
                    {
                        writer.WriteNumber(missionId, profile.MissionBestStars[missionId]);
                    }
                }

                writer.WriteEndObject();
                writer.WriteNumber("MasterVolume", profile.MasterVolume);
                writer.WriteNumber("MusicVolume", profile.MusicVolume);
                writer.WriteNumber("AmbienceVolume", profile.AmbienceVolume);
                writer.WriteNumber("SfxVolume", profile.SfxVolume);
                writer.WriteNumber("VoicesVolume", profile.VoicesVolume);
                writer.WriteBoolean("Muted", profile.Muted);
                writer.WriteBoolean("MusicMuted", profile.MusicMuted);
                writer.WriteBoolean("AmbienceMuted", profile.AmbienceMuted);
                writer.WriteBoolean("SfxMuted", profile.SfxMuted);
                writer.WriteBoolean("VoicesMuted", profile.VoicesMuted);
                writer.WriteNumber("UiScale", profile.UiScale);
                writer.WriteBoolean("ShowTutorialHints", profile.ShowTutorialHints);
                writer.WriteBoolean("ShowObjectivesHud", profile.ShowObjectivesHud);
                writer.WriteBoolean("AutoSaveOnVictory", profile.AutoSaveOnVictory);
                writer.WriteBoolean("PauseOnFocusLost", profile.PauseOnFocusLost);
                writer.WriteStartObject("KeyBindings");
                if (profile.KeyBindings != null)
                {
                    foreach (string action in KeyBindingCatalog.Actions)
                    {
                        if (profile.KeyBindings.TryGetValue(action, out string key))
                        {
                            writer.WriteString(action, key ?? string.Empty);
                        }
                    }
                }
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>
        /// Ises the supported resolution using the specified resolution
        /// </summary>
        /// <param name="resolution">The resolution</param>
        /// <returns>The bool</returns>
        private static bool IsSupportedResolution(string resolution)
        {
            return resolution == "1024x768" || resolution == "1280x720" || resolution == "1366x768" ||
                   resolution == "1600x900" || resolution == "1920x1080" || resolution == "2560x1440";
        }

        /// <summary>
        /// Normalizes the profile
        /// </summary>
        /// <param name="profile">The profile</param>
        private static void Normalize(PlayerProfile profile)
        {
            if (string.IsNullOrWhiteSpace(profile.ProfileName))
            {
                profile.ProfileName = "Player";
            }

            profile.ProfileName = profile.ProfileName.Trim();
            if (profile.ProfileName.Length > 20)
            {
                profile.ProfileName = profile.ProfileName.Substring(0, 20);
            }

            if (profile.Language != "es" && profile.Language != "fr")
            {
                profile.Language = "en";
            }

            if (profile.Difficulty != "easy" && profile.Difficulty != "hard")
            {
                profile.Difficulty = "normal";
            }

            if (MissionCatalog.Find(profile.SelectedMission) == null)
            {
                profile.SelectedMission = MissionCatalog.DefaultId;
            }

            profile.CompletedMissions ??= new List<string>();
            profile.CompletedMissions.RemoveAll(id => MissionCatalog.Find(id) == null);
            profile.MissionBestStars ??= new Dictionary<string, int>();
            List<string> invalidStars = new List<string>();
            foreach (KeyValuePair<string, int> pair in profile.MissionBestStars)
            {
                if (MissionCatalog.Find(pair.Key) == null || pair.Value <= 0)
                {
                    invalidStars.Add(pair.Key);
                }
            }

            for (int i = 0; i < invalidStars.Count; i++)
            {
                profile.MissionBestStars.Remove(invalidStars[i]);
            }

            foreach (string missionId in profile.CompletedMissions)
            {
                int stars = profile.MissionBestStars.TryGetValue(missionId, out int stored) ? Math.Clamp(stored, 1, 3) : 1;
                profile.MissionBestStars[missionId] = stars;
            }

            foreach (string missionId in new List<string>(profile.MissionBestStars.Keys))
            {
                profile.MissionBestStars[missionId] = Math.Clamp(profile.MissionBestStars[missionId], 1, 3);
                if (!profile.CompletedMissions.Contains(missionId))
                {
                    profile.CompletedMissions.Add(missionId);
                }
            }

            profile.MasterVolume = Math.Clamp(profile.MasterVolume, 0f, 1f);
            profile.MusicVolume = Math.Clamp(profile.MusicVolume, 0f, 1f);
            profile.AmbienceVolume = Math.Clamp(profile.AmbienceVolume, 0f, 1f);
            profile.SfxVolume = Math.Clamp(profile.SfxVolume, 0f, 1f);
            profile.VoicesVolume = Math.Clamp(profile.VoicesVolume, 0f, 1f);
            profile.Brightness = Math.Clamp(profile.Brightness, 0.6f, 1.4f);
            profile.CameraPanSpeed = Math.Clamp(profile.CameraPanSpeed, 0.5f, 2f);
            profile.CameraKeySpeed = Math.Clamp(profile.CameraKeySpeed, 0.5f, 2f);
            profile.MouseSensitivity = Math.Clamp(profile.MouseSensitivity, 0.5f, 2f);
            profile.Contrast = Math.Clamp(profile.Contrast, 0.7f, 1.3f);
            if (profile.Quality != "low" && profile.Quality != "medium" && profile.Quality != "high" && profile.Quality != "custom")
            {
                profile.Quality = "high";
            }

            if (!IsSupportedResolution(profile.Resolution))
            {
                profile.Resolution = "1280x720";
            }

            profile.FpsLimit = GraphicsOptions.NormalizeFpsLimit(profile.FpsLimit);

            if (profile.ShadowsQuality != "low" && profile.ShadowsQuality != "medium" && profile.ShadowsQuality != "high")
            {
                profile.ShadowsQuality = "high";
            }

            GraphicsOptions.NormalizeEffects(profile);

            if (profile.TerrainTextureQuality != "low" && profile.TerrainTextureQuality != "medium" && profile.TerrainTextureQuality != "high")
            {
                profile.TerrainTextureQuality = "high";
            }

            if (profile.ObjectTextureQuality != "low" && profile.ObjectTextureQuality != "medium" && profile.ObjectTextureQuality != "high")
            {
                profile.ObjectTextureQuality = "high";
            }

            if (profile.ActorTextureQuality != "low" && profile.ActorTextureQuality != "medium" && profile.ActorTextureQuality != "high")
            {
                profile.ActorTextureQuality = "high";
            }

            if (profile.NetworkAdapter != "Auto" && profile.NetworkAdapter != "Ethernet" && profile.NetworkAdapter != "Wi-Fi")
            {
                profile.NetworkAdapter = "Auto";
            }

            if (profile.NetworkPort != 47624 && profile.NetworkPort != 2302 && profile.NetworkPort != 7777)
            {
                profile.NetworkPort = 47624;
            }

            profile.UiScale = Math.Clamp(profile.UiScale, 0.8f, 1.3f);
            if (profile.KeyBindings == null)
            {
                profile.KeyBindings = KeyBindingCatalog.DefaultBindings();
            }

            KeyBindingCatalog.Normalize(profile.KeyBindings);
        }
    }
}
