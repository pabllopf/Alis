using System.Collections.Generic;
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
}