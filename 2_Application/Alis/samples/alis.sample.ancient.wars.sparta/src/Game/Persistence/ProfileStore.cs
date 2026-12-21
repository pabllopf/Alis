//  --------------------------------------------------------------------------
//  File:ProfileStore.cs
//  Alis Sample RTS - persistent player options and campaign progress (JSON)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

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
                if (File.Exists(file))
                {
                    profile = ProfileFromJson(File.ReadAllText(file));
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
            try
            {
                string directory = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(file, ProfileToJson(profile));
            }
            catch (Exception)
            {
                // A read-only or unavailable user directory must never crash gameplay.
            }
        }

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
            profile.Quality = JsonRead.StringValue(root, "Quality", profile.Quality);
            profile.SelectedMission = JsonRead.StringValue(root, "SelectedMission", profile.SelectedMission);
            profile.CompletedMissions = JsonRead.StringList(root, "CompletedMissions");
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

        private static string ProfileToJson(PlayerProfile profile)
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteString("ProfileName", string.IsNullOrWhiteSpace(profile.ProfileName) ? "Player" : profile.ProfileName);
                writer.WriteString("Language", profile.Language ?? "en");
                writer.WriteString("Difficulty", profile.Difficulty ?? "normal");
                writer.WriteBoolean("AlwaysShowHealthBars", profile.AlwaysShowHealthBars);
                writer.WriteNumber("Brightness", profile.Brightness);
                writer.WriteNumber("CameraPanSpeed", profile.CameraPanSpeed);
                writer.WriteString("Quality", profile.Quality ?? "high");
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
            profile.MasterVolume = Math.Clamp(profile.MasterVolume, 0f, 1f);
            profile.MusicVolume = Math.Clamp(profile.MusicVolume, 0f, 1f);
            profile.AmbienceVolume = Math.Clamp(profile.AmbienceVolume, 0f, 1f);
            profile.SfxVolume = Math.Clamp(profile.SfxVolume, 0f, 1f);
            profile.VoicesVolume = Math.Clamp(profile.VoicesVolume, 0f, 1f);
            profile.Brightness = Math.Clamp(profile.Brightness, 0.6f, 1.4f);
            profile.CameraPanSpeed = Math.Clamp(profile.CameraPanSpeed, 0.5f, 2f);
            if (profile.Quality != "low" && profile.Quality != "medium" && profile.Quality != "high")
            {
                profile.Quality = "high";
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
