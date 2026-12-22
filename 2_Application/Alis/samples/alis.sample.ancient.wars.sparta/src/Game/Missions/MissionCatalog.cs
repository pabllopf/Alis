//  --------------------------------------------------------------------------
//  File:MissionCatalog.cs
//  Alis Sample RTS - available missions and playable factions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Static list of missions embedded in the sample (one playable faction each).</summary>
    public static class MissionCatalog
    {
        /// <summary>Id of the default Thermopylae mission.</summary>
        public const string DefaultId = "thermopylae";

        /// <summary>All selectable missions in display order.</summary>
        public static readonly IReadOnlyList<MissionInfo> Missions = new[]
        {
            new MissionInfo
            {
                Id = DefaultId,
                Campaign = 0,
                Order = 0,
                File = "mission_thermopylae.json",
                Name = LocalizedText.FromKey("mission.thermopylae.name"),
                Description = LocalizedText.FromKey("mission.thermopylae.description")
            },
            new MissionInfo
            {
                Id = "persia",
                Campaign = 1,
                Order = 0,
                File = "mission_persia.json",
                Name = LocalizedText.FromKey("mission.persia.name"),
                Description = LocalizedText.FromKey("mission.persia.description")
            },
            new MissionInfo
            {
                Id = "egypt",
                Campaign = 2,
                Order = 0,
                File = "mission_egypt.json",
                Name = LocalizedText.FromKey("mission.egypt.name"),
                Description = LocalizedText.FromKey("mission.egypt.description")
            },
            new MissionInfo
            {
                Id = "sparta_coast", Campaign = 0, Order = 1, File = "mission_sparta_coast.json",
                Name = LocalizedText.FromKey("mission.sparta_coast.name"),
                Description = LocalizedText.FromKey("mission.sparta_coast.description")
            },
            new MissionInfo
            {
                Id = "sparta_plain", Campaign = 0, Order = 2, File = "mission_sparta_plain.json",
                Name = LocalizedText.FromKey("mission.sparta_plain.name"),
                Description = LocalizedText.FromKey("mission.sparta_plain.description")
            },
            new MissionInfo
            {
                Id = "sparta_islands", Campaign = 0, Order = 3, File = "mission_sparta_islands.json",
                Name = LocalizedText.FromKey("mission.sparta_islands.name"),
                Description = LocalizedText.FromKey("mission.sparta_islands.description")
            },
            new MissionInfo
            {
                Id = "persia_desert", Campaign = 1, Order = 1, File = "mission_persia_desert.json",
                Name = LocalizedText.FromKey("mission.persia_desert.name"),
                Description = LocalizedText.FromKey("mission.persia_desert.description")
            },
            new MissionInfo
            {
                Id = "persia_coast", Campaign = 1, Order = 2, File = "mission_persia_coast.json",
                Name = LocalizedText.FromKey("mission.persia_coast.name"),
                Description = LocalizedText.FromKey("mission.persia_coast.description")
            },
            new MissionInfo
            {
                Id = "persia_plain", Campaign = 1, Order = 3, File = "mission_persia_plain.json",
                Name = LocalizedText.FromKey("mission.persia_plain.name"),
                Description = LocalizedText.FromKey("mission.persia_plain.description")
            },
            new MissionInfo
            {
                Id = "egypt_desert", Campaign = 2, Order = 1, File = "mission_egypt_desert.json",
                Name = LocalizedText.FromKey("mission.egypt_desert.name"),
                Description = LocalizedText.FromKey("mission.egypt_desert.description")
            },
            new MissionInfo
            {
                Id = "egypt_coast", Campaign = 2, Order = 2, File = "mission_egypt_coast.json",
                Name = LocalizedText.FromKey("mission.egypt_coast.name"),
                Description = LocalizedText.FromKey("mission.egypt_coast.description")
            },
            new MissionInfo
            {
                Id = "egypt_islands", Campaign = 2, Order = 3, File = "mission_egypt_islands.json",
                Name = LocalizedText.FromKey("mission.egypt_islands.name"),
                Description = LocalizedText.FromKey("mission.egypt_islands.description")
            }
        };

        /// <summary>Additional map templates used by unlockable special skirmish maps.</summary>
        public static readonly IReadOnlyList<MissionInfo> SpecialTemplates = new[]
        {
            new MissionInfo
            {
                Id = "special_hot_gates",
                Campaign = -1,
                Order = 0,
                File = "mission_special_hot_gates.json",
                Name = LocalizedText.FromKey("map.special_hot_gates.name"),
                Description = LocalizedText.FromKey("map.special_hot_gates.description")
            },
            new MissionInfo
            {
                Id = "special_royal_road",
                Campaign = -1,
                Order = 1,
                File = "mission_special_royal_road.json",
                Name = LocalizedText.FromKey("map.special_royal_road.name"),
                Description = LocalizedText.FromKey("map.special_royal_road.description")
            },
            new MissionInfo
            {
                Id = "special_nile_delta",
                Campaign = -1,
                Order = 2,
                File = "mission_special_nile_delta.json",
                Name = LocalizedText.FromKey("map.special_nile_delta.name"),
                Description = LocalizedText.FromKey("map.special_nile_delta.description")
            }
        };

        /// <summary>Returns missions of a campaign ordered by their chain position.</summary>
        /// <param name="campaign">Zero-based campaign index.</param>
        /// <returns>Mission entries in unlock order.</returns>
        public static List<MissionInfo> MissionsForCampaign(int campaign)
        {
            List<MissionInfo> result = new List<MissionInfo>();
            for (int i = 0; i < Missions.Count; i++)
            {
                if (Missions[i].Campaign == campaign)
                {
                    result.Add(Missions[i]);
                }
            }

            result.Sort((a, b) => a.Order.CompareTo(b.Order));
            return result;
        }

        /// <summary>Returns the mission immediately before this one in its campaign, or null.</summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>Previous mission info or null for the first episode.</returns>
        public static MissionInfo PreviousMission(string missionId)
        {
            MissionInfo info = Find(missionId);
            if (info == null)
            {
                return null;
            }

            foreach (MissionInfo other in MissionsForCampaign(info.Campaign))
            {
                if (other.Order == info.Order - 1)
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>Returns the mission immediately after this one in its campaign, or null.</summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>Next mission info or null.</returns>
        public static MissionInfo NextMission(string missionId)
        {
            MissionInfo info = Find(missionId);
            if (info == null)
            {
                return null;
            }

            foreach (MissionInfo other in MissionsForCampaign(info.Campaign))
            {
                if (other.Order == info.Order + 1)
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>True when the mission is the first of its campaign or the previous episode earned at least one star.</summary>
        /// <param name="profile">Player profile with star ratings.</param>
        /// <param name="missionId">Mission id to check.</param>
        /// <returns>True when the mission can be selected.</returns>
        public static bool IsUnlocked(Game.Persistence.PlayerProfile profile, string missionId)
        {
            MissionInfo info = Find(missionId);
            if (info == null)
            {
                return false;
            }

            if (info.Order <= 0 || CampaignProgress.HasAtLeastOneStar(profile, missionId))
            {
                return true;
            }

            MissionInfo previous = PreviousMission(missionId);
            return previous == null || CampaignProgress.HasAtLeastOneStar(profile, previous.Id);
        }

        /// <summary>True when the mission is the first of its campaign or the previous episode is completed.</summary>
        /// <param name="completedMissions">Completed mission ids from the profile.</param>
        /// <param name="missionId">Mission id to check.</param>
        /// <returns>True when the mission can be selected.</returns>
        public static bool IsUnlocked(IReadOnlyCollection<string> completedMissions, string missionId)
        {
            MissionInfo info = Find(missionId);
            if (info == null)
            {
                return false;
            }

            if (info.Order <= 0 || (completedMissions != null && completedMissions.Contains(missionId)))
            {
                return true;
            }

            MissionInfo previous = PreviousMission(missionId);
            return previous == null || (completedMissions != null && completedMissions.Contains(previous.Id));
        }

        /// <summary>True when a mission can be selected using star-based profile progression.</summary>
        /// <param name="unlockAll">True to ignore progression locks (debug builds).</param>
        /// <param name="profile">Player profile with star ratings.</param>
        /// <param name="missionId">Mission id to check.</param>
        /// <returns>True when the mission exists and may be selected.</returns>
        public static bool IsSelectable(bool unlockAll, Game.Persistence.PlayerProfile profile, string missionId)
        {
            return Find(missionId) != null && (unlockAll || IsUnlocked(profile, missionId));
        }

        /// <summary>True when a mission can be selected, optionally ignoring normal campaign locks.</summary>
        /// <param name="unlockAll">True to ignore progression locks (debug builds).</param>
        /// <param name="completedMissions">Completed mission ids from the profile.</param>
        /// <param name="missionId">Mission id to check.</param>
        /// <returns>True when the mission exists and may be selected.</returns>
        public static bool IsSelectable(bool unlockAll, IReadOnlyCollection<string> completedMissions, string missionId)
        {
            return Find(missionId) != null && (unlockAll || IsUnlocked(completedMissions, missionId));
        }

        /// <summary>Finds a mission entry by id, or null when unknown.</summary>
        /// <param name="id">Mission id.</param>
        /// <returns>The catalog entry or null.</returns>
        public static MissionInfo Find(string id)
        {
            for (int i = 0; i < Missions.Count; i++)
            {
                if (Missions[i].Id == id)
                {
                    return Missions[i];
                }
            }

            return null;
        }

        /// <summary>Finds a special map template by id, or null when unknown.</summary>
        /// <param name="id">Template id.</param>
        /// <returns>The template entry or null.</returns>
        public static MissionInfo FindSpecialTemplate(string id)
        {
            for (int i = 0; i < SpecialTemplates.Count; i++)
            {
                if (SpecialTemplates[i].Id == id)
                {
                    return SpecialTemplates[i];
                }
            }

            return null;
        }

        /// <summary>True when a mission or special map template exists for skirmish generation.</summary>
        /// <param name="id">Mission or template id.</param>
        /// <returns>True when the template file can be resolved.</returns>
        public static bool HasTemplate(string id)
        {
            return Find(id) != null || FindSpecialTemplate(id) != null;
        }
    }
}
