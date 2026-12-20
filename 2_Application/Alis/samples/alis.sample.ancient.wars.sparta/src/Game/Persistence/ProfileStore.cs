//  --------------------------------------------------------------------------
//  File:ProfileStore.cs
//  Alis Sample RTS - persistent player options and campaign progress (JSON)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Serializable player profile: options and campaign progress.</summary>
    public sealed class PlayerProfile
    {
        /// <summary>Language code ("en" or "es").</summary>
        public string Language { get; set; } = "en";

        /// <summary>Last selected mission id.</summary>
        public string SelectedMission { get; set; } = MissionCatalog.DefaultId;

        /// <summary>Mission ids completed with victory at least once.</summary>
        public List<string> CompletedMissions { get; set; } = new List<string>();

        /// <summary>Music volume in [0, 1].</summary>
        public float MusicVolume { get; set; } = 0.8f;

        /// <summary>Sound effects volume in [0, 1].</summary>
        public float SfxVolume { get; set; } = 0.8f;

        /// <summary>True when all audio output is muted.</summary>
        public bool Muted { get; set; }
    }

    /// <summary>Loads and saves <see cref="PlayerProfile" /> as JSON in the user data directory.</summary>
    public static class ProfileStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        static ProfileStore()
        {
            AppContext.SetSwitch("System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault", true);
        }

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
                    profile = JsonSerializer.Deserialize<PlayerProfile>(File.ReadAllText(file), JsonOptions);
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

                File.WriteAllText(file, JsonSerializer.Serialize(profile, JsonOptions));
            }
            catch (Exception)
            {
                // A read-only or unavailable user directory must never crash gameplay.
            }
        }

        private static void Normalize(PlayerProfile profile)
        {
            if (profile.Language != "es")
            {
                profile.Language = "en";
            }

            if (MissionCatalog.Find(profile.SelectedMission) == null)
            {
                profile.SelectedMission = MissionCatalog.DefaultId;
            }

            profile.CompletedMissions ??= new List<string>();
            profile.CompletedMissions.RemoveAll(id => MissionCatalog.Find(id) == null);
            profile.MusicVolume = Math.Clamp(profile.MusicVolume, 0f, 1f);
            profile.SfxVolume = Math.Clamp(profile.SfxVolume, 0f, 1f);
        }
    }
}
