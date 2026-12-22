//  --------------------------------------------------------------------------
//  File:FrontEndCatalog.cs
//  Alis Sample RTS - screens, campaigns and custom maps for the front-end
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>Top-level screen currently shown by the game.</summary>
    public enum GameScreen
    {
        /// <summary>Title screen with the active profile and main options.</summary>
        MainMenu,
        /// <summary>Faction selector shown before the campaign mission screen.</summary>
        FactionSelect,
        /// <summary>Campaign mission selector.</summary>
        CampaignSelect,
        /// <summary>Narrative loading screen before a mission.</summary>
        Loading,
        /// <summary>Custom battle configuration.</summary>
        CustomGame,
        /// <summary>Video/audio/game/controls settings.</summary>
        Options,
        /// <summary>Saved game browser.</summary>
        LoadGame,
        /// <summary>Save-slot browser with a name field.</summary>
        SaveGame,
        /// <summary>Credits screen.</summary>
        Credits,
        /// <summary>LAN/online placeholder screen.</summary>
        Multiplayer,
        /// <summary>In-game encyclopedia of units, buildings, technologies, factions, missions and guide.</summary>
        Wiki,
        /// <summary>Live battlefield with HUD.</summary>
        InGame
    }

    /// <summary>Campaign selector entry for one playable faction.</summary>
    public sealed class CampaignInfo
    {
        /// <summary>Mission id played when the campaign is confirmed.</summary>
        public string MissionId { get; set; } = string.Empty;
        /// <summary>Localized campaign heading.</summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>Localized campaign subtitle.</summary>
        public LocalizedText Subtitle { get; set; } = new LocalizedText();
        /// <summary>Background illustration resource used on loading and preview panels.</summary>
        public string Art { get; set; } = string.Empty;
        /// <summary>Long narrative intro shown in the mission selector and loading screen.</summary>
        public LocalizedText Intro { get; set; } = new LocalizedText();
        /// <summary>Campaign chain mission ids in unlock order (the first one is MissionId).</summary>
        public string[] MissionIds { get; set; } = new string[0];
    }

    /// <summary>Custom map row in the battle setup screen.</summary>
    public sealed class CustomMapInfo
    {
        /// <summary>Localized map name.</summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>Localized short description.</summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>Maximum players documented for the map.</summary>
        public int Players { get; set; }
        /// <summary>Mission template used when the battle starts.</summary>
        public string MissionId { get; set; } = string.Empty;
        /// <summary>Preview/loading illustration resource.</summary>
        public string Art { get; set; } = string.Empty;
        /// <summary>Campaign index suggested by default when this map is selected.</summary>
        public int SuggestedFaction { get; set; }
    }

    /// <summary>Static catalog of front-end campaigns and custom maps backed by translation keys.</summary>
    public static class FrontEndCatalog
    {
        /// <summary>Playable campaigns in display order.</summary>
        public static readonly CampaignInfo[] Campaigns =
        {
            new CampaignInfo
            {
                MissionId = "thermopylae",
                MissionIds = new[] { "thermopylae", "sparta_coast", "sparta_plain", "sparta_islands" },
                Name = LocalizedText.FromKey("campaign.lacedaemonian.name"),
                Subtitle = LocalizedText.FromKey("campaign.lacedaemonian.subtitle"),
                Art = "ui_loading_thermopylae.bmp",
                Intro = LocalizedText.FromKey("campaign.lacedaemonian.intro")
            },
            new CampaignInfo
            {
                MissionId = "persia",
                MissionIds = new[] { "persia", "persia_desert", "persia_coast", "persia_plain" },
                Name = LocalizedText.FromKey("campaign.persian.name"),
                Subtitle = LocalizedText.FromKey("campaign.persian.subtitle"),
                Art = "ui_loading_persia.bmp",
                Intro = LocalizedText.FromKey("campaign.persian.intro")
            },
            new CampaignInfo
            {
                MissionId = "egypt",
                MissionIds = new[] { "egypt", "egypt_desert", "egypt_coast", "egypt_islands" },
                Name = LocalizedText.FromKey("campaign.egyptian.name"),
                Subtitle = LocalizedText.FromKey("campaign.egyptian.subtitle"),
                Art = "ui_loading_egypt.bmp",
                Intro = LocalizedText.FromKey("campaign.egyptian.intro")
            }
        };

        /// <summary>Nine custom maps documented by the reference edition, in display order.</summary>
        public static readonly CustomMapInfo[] Maps =
        {
            Map("waterway", 8, "sparta_islands", "ui_loading_thermopylae.bmp", 0),
            Map("thirst", 8, "egypt_desert", "ui_loading_egypt.bmp", 2),
            Map("six_roads", 6, "persia_plain", "ui_loading_persia.bmp", 1),
            Map("oasis", 4, "egypt_desert", "ui_loading_egypt.bmp", 2),
            Map("archipelago", 4, "sparta_islands", "ui_loading_thermopylae.bmp", 0),
            Map("ancient_sign", 4, "thermopylae", "ui_loading_persia.bmp", 2),
            Map("over_the_river", 2, "egypt_coast", "ui_loading_persia.bmp", 1),
            Map("lake_of_war", 2, "sparta_coast", "ui_loading_thermopylae.bmp", 0),
            Map("eternal_enmity", 2, "persia_desert", "ui_loading_egypt.bmp", 2)
        };

        /// <summary>Difficulty identifiers in display order.</summary>
        public static readonly string[] Difficulties = { "easy", "normal", "hard" };

        /// <summary>Faction selector visual order matching the original screen: Sparta, Egypt, Persia.</summary>
        public static readonly int[] FactionSelectOrder = { 0, 2, 1 };

        /// <summary>Localized faction display key for a campaign/faction index.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>Localization key naming the playable faction.</returns>
        public static string FactionSelectNameKey(int campaignIndex)
        {
            switch (((campaignIndex % 3) + 3) % 3)
            {
                case 1: return "faction.select.persian";
                case 2: return "faction.select.egyptian";
                default: return "faction.select.lacedaemonian";
            }
        }

        /// <summary>Original banner asset for a campaign/faction index.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>UI sprite resource name.</returns>
        public static string FactionBannerArt(int campaignIndex)
        {
            switch (((campaignIndex % 3) + 3) % 3)
            {
                case 1: return "ui_faction_persian.bmp";
                case 2: return "ui_faction_egyptian.bmp";
                default: return "ui_faction_lacedaemonian.bmp";
            }
        }

        /// <summary>Returns the campaign index that owns a mission id.</summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <returns>Zero-based campaign index, defaulting to zero.</returns>
        public static int CampaignIndexForMission(string missionId)
        {
            MissionInfo info = MissionCatalog.Find(missionId);
            if (info != null && info.Campaign >= 0 && info.Campaign < Campaigns.Length)
            {
                return info.Campaign;
            }

            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].MissionId == missionId || (Campaigns[i].MissionIds != null && System.Array.IndexOf(Campaigns[i].MissionIds, missionId) >= 0))
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Returns the faction id for a campaign index.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>Faction id (lacedaemonians, persians or egyptians).</returns>
        public static string FactionIdForCampaign(int campaignIndex)
        {
            switch (((campaignIndex % 3) + 3) % 3)
            {
                case 1: return "persians";
                case 2: return "egyptians";
                default: return "lacedaemonians";
            }
        }

        /// <summary>Returns the campaign chain missions in unlock order.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>Mission info list.</returns>
        public static List<MissionInfo> MissionsForCampaign(int campaignIndex)
        {
            return MissionCatalog.MissionsForCampaign(campaignIndex);
        }

        /// <summary>Number of distinct map layouts used by the custom map catalogue.</summary>
        /// <returns>Distinct template mission id count.</returns>
        public static int DistinctCustomMapCount()
        {
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < Maps.Length; i++)
            {
                ids.Add(Maps[i].MissionId);
            }

            return ids.Count;
        }

        /// <summary>Cycles a difficulty string forward/backward.</summary>
        /// <param name="current">Current difficulty id.</param>
        /// <param name="direction">+1 next or -1 previous.</param>
        /// <returns>The new difficulty id.</returns>
        public static string CycleDifficulty(string current, int direction)
        {
            int index = 1;
            for (int i = 0; i < Difficulties.Length; i++)
            {
                if (Difficulties[i] == current)
                {
                    index = i;
                    break;
                }
            }

            index = (index + direction + Difficulties.Length) % Difficulties.Length;
            return Difficulties[index];
        }

        /// <summary>Localized label key for a difficulty id.</summary>
        /// <param name="difficulty">Difficulty id.</param>
        /// <returns>Localization key.</returns>
        public static string DifficultyKey(string difficulty)
        {
            switch (difficulty)
            {
                case "easy": return "difficulty.easy";
                case "hard": return "difficulty.hard";
                default: return "difficulty.normal";
            }
        }

        private static CustomMapInfo Map(string key, int players, string missionId, string art, int suggestedFaction)
        {
            return new CustomMapInfo
            {
                Name = LocalizedText.FromKey("map." + key + ".name"),
                Description = LocalizedText.FromKey("map." + key + ".description"),
                Players = players,
                MissionId = missionId,
                Art = art,
                SuggestedFaction = suggestedFaction
            };
        }
    }
}
