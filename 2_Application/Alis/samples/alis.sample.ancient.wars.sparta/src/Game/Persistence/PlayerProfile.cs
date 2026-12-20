using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Serializable player profile: options and campaign progress.</summary>
    public sealed class PlayerProfile
    {
        /// <summary>Display name of the active local profile.</summary>
        public string ProfileName { get; set; } = "Player";

        /// <summary>Language code ("en" or "es").</summary>
        public string Language { get; set; } = "en";

        /// <summary>Default AI difficulty ("easy", "normal" or "hard").</summary>
        public string Difficulty { get; set; } = "normal";

        /// <summary>True to always show health bars for visible entities.</summary>
        public bool AlwaysShowHealthBars { get; set; }

        /// <summary>Screen brightness multiplier in [0.6, 1.4].</summary>
        public float Brightness { get; set; } = 1f;

        /// <summary>Camera pan speed multiplier in [0.5, 2].</summary>
        public float CameraPanSpeed { get; set; } = 1f;

        /// <summary>Graphics quality label ("low", "medium" or "high").</summary>
        public string Quality { get; set; } = "high";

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
}