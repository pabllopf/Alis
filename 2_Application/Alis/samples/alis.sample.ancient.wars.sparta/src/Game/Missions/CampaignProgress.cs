//  --------------------------------------------------------------------------
//  File:CampaignProgress.cs
//  Alis Sample RTS - star persistence, campaign completion and content unlocks
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Outcome of recording a mission victory in the player profile.</summary>
    public sealed class CampaignUnlockResult
    {
        /// <summary>Mission that was completed.</summary>
        public string MissionId { get; set; } = string.Empty;
        /// <summary>Stars earned in this run.</summary>
        public int Stars { get; set; }
        /// <summary>Best stars stored for the mission after this run.</summary>
        public int BestStars { get; set; }
        /// <summary>Previous best stars for the mission.</summary>
        public int PreviousBestStars { get; set; }
        /// <summary>True when the mission belongs to a campaign chain.</summary>
        public bool IsCampaignMission { get; set; }
        /// <summary>True when this run finished the campaign for the first time.</summary>
        public bool CampaignJustCompleted { get; set; }
        /// <summary>True when this run completed every campaign mission with 3 stars for the first time.</summary>
        public bool AllMissionsPerfectJustCompleted { get; set; }
        /// <summary>Special map ids unlocked for the first time by this run.</summary>
        public List<string> UnlockedSpecialMapIds { get; } = new List<string>();
        /// <summary>Special unit ids unlocked for the first time by this run.</summary>
        public List<string> UnlockedSpecialUnitIds { get; } = new List<string>();
        /// <summary>Unique three-star unit ids unlocked for the first time by this run.</summary>
        public List<string> UnlockedUniqueUnitIds { get; } = new List<string>();
        /// <summary>Next campaign mission unlocked by this run, or null.</summary>
        public string NextMissionId { get; set; }
    }

    /// <summary>Pure progression rules shared by profile persistence, gameplay and UI.</summary>
    public static class CampaignProgress
    {
        /// <summary>Returns the best stars recorded for a mission, or zero.</summary>
        /// <param name="profile">Player profile.</param>
        /// <param name="missionId">Mission id.</param>
        /// <returns>Best stars in [0, 3].</returns>
        public static int BestStars(PlayerProfile profile, string missionId)
        {
            if (profile?.MissionBestStars == null || string.IsNullOrEmpty(missionId))
            {
                return 0;
            }

            return profile.MissionBestStars.TryGetValue(missionId, out int stars) ? Math.Clamp(stars, 0, MissionStars.Max) : 0;
        }

        /// <summary>True when a campaign mission has at least one star and unlocks the next one.</summary>
        /// <param name="profile">Player profile.</param>
        /// <param name="missionId">Mission id.</param>
        /// <returns>True when the mission was completed with one or more stars.</returns>
        public static bool HasAtLeastOneStar(PlayerProfile profile, string missionId)
        {
            return BestStars(profile, missionId) >= 1;
        }

        /// <summary>True when every mission of a campaign has at least one star.</summary>
        /// <param name="profile">Player profile.</param>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>True when the campaign is finished.</returns>
        public static bool IsCampaignCompleted(PlayerProfile profile, int campaignIndex)
        {
            List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(campaignIndex);
            if (chain.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < chain.Count; i++)
            {
                if (BestStars(profile, chain[i].Id) < 1)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>True when every campaign mission has a three-star rating.</summary>
        /// <param name="profile">Player profile.</param>
        /// <returns>True when all missions are perfect.</returns>
        public static bool AreAllMissionsPerfect(PlayerProfile profile)
        {
            if (MissionCatalog.Missions.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                if (BestStars(profile, MissionCatalog.Missions[i].Id) < MissionStars.Max)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns the stars earned across all campaign missions.</summary>
        /// <param name="profile">Player profile.</param>
        /// <returns>Sum of best stars.</returns>
        public static int TotalStars(PlayerProfile profile)
        {
            int total = 0;
            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                total += BestStars(profile, MissionCatalog.Missions[i].Id);
            }

            return total;
        }

        /// <summary>Returns the special map unlocked by a campaign, or null when none exists.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>Special map template id.</returns>
        public static string SpecialMapForCampaign(int campaignIndex)
        {
            return CampaignRewardCatalog.ForCampaign(campaignIndex)?.SpecialMapId;
        }

        /// <summary>True when the special map of a campaign is unlocked.</summary>
        /// <param name="profile">Player profile.</param>
        /// <param name="specialMapId">Special map template id.</param>
        /// <returns>True when the owning campaign is complete.</returns>
        public static bool IsSpecialMapUnlocked(PlayerProfile profile, string specialMapId)
        {
            CampaignRewardInfo reward = CampaignRewardCatalog.ForSpecialMap(specialMapId);
            return reward != null && IsCampaignCompleted(profile, reward.CampaignIndex);
        }

        /// <summary>Returns every gated unit id currently unlocked by the profile.</summary>
        /// <param name="profile">Player profile.</param>
        /// <returns>Special units of completed campaigns and unique units when all missions are perfect.</returns>
        public static List<string> UnlockedUnitIds(PlayerProfile profile)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
            {
                CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                if (IsCampaignCompleted(profile, reward.CampaignIndex))
                {
                    ids.Add(reward.SpecialUnitId);
                }
            }

            if (AreAllMissionsPerfect(profile))
            {
                for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
                {
                    ids.Add(CampaignRewardCatalog.Campaigns[i].UniqueUnitId);
                }
            }

            return ids;
        }

        /// <summary>True when a gated special or unique unit is unlocked for the profile.</summary>
        /// <param name="profile">Player profile.</param>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>True for ordinary units or unlocked reward units.</returns>
        public static bool IsUnitUnlocked(PlayerProfile profile, string unitId)
        {
            CampaignRewardInfo reward = CampaignRewardCatalog.ForUnit(unitId);
            if (reward == null || string.IsNullOrEmpty(unitId))
            {
                return true;
            }

            if (reward.SpecialUnitId == unitId)
            {
                return IsCampaignCompleted(profile, reward.CampaignIndex);
            }

            return AreAllMissionsPerfect(profile);
        }

        /// <summary>
        ///     Stores a victory rating in the profile (keeping the best rating) and reports which
        ///     special maps, special units, unique units and next missions became unlocked.
        /// </summary>
        /// <param name="profile">Profile to update.</param>
        /// <param name="missionId">Completed mission id, or "skirmish" to ignore.</param>
        /// <param name="stars">Stars earned in this run.</param>
        /// <returns>Unlock report for the results overlay and notifications.</returns>
        public static CampaignUnlockResult RecordVictory(PlayerProfile profile, string missionId, int stars)
        {
            CampaignUnlockResult result = new CampaignUnlockResult
            {
                MissionId = missionId ?? string.Empty,
                Stars = Math.Clamp(stars, 0, MissionStars.Max),
                BestStars = Math.Clamp(stars, 0, MissionStars.Max)
            };
            if (profile == null || string.IsNullOrEmpty(missionId) || MissionCatalog.Find(missionId) == null)
            {
                return result;
            }

            result.IsCampaignMission = true;
            profile.CompletedMissions ??= new List<string>();
            profile.MissionBestStars ??= new Dictionary<string, int>();
            result.PreviousBestStars = BestStars(profile, missionId);

            List<string> oldMaps = UnlockedSpecialMapIds(profile);
            List<string> oldSpecialUnits = UnlockedSpecialUnitIds(profile);
            bool oldAllPerfect = AreAllMissionsPerfect(profile);
            int campaignIndex = MissionCatalog.Find(missionId).Campaign;

            if (result.Stars >= 1)
            {
                if (!profile.CompletedMissions.Contains(missionId))
                {
                    profile.CompletedMissions.Add(missionId);
                }

                if (!profile.MissionBestStars.TryGetValue(missionId, out int existing) || result.Stars > existing)
                {
                    profile.MissionBestStars[missionId] = result.Stars;
                }
            }

            result.BestStars = BestStars(profile, missionId);
            result.CampaignJustCompleted = !IsCampaignCompletedBefore(oldMaps, campaignIndex) && IsCampaignCompleted(profile, campaignIndex);
            result.AllMissionsPerfectJustCompleted = !oldAllPerfect && AreAllMissionsPerfect(profile);

            foreach (string mapId in UnlockedSpecialMapIds(profile))
            {
                if (!oldMaps.Contains(mapId))
                {
                    result.UnlockedSpecialMapIds.Add(mapId);
                }
            }

            foreach (string unitId in UnlockedSpecialUnitIds(profile))
            {
                if (!oldSpecialUnits.Contains(unitId))
                {
                    result.UnlockedSpecialUnitIds.Add(unitId);
                }
            }

            if (result.AllMissionsPerfectJustCompleted)
            {
                for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
                {
                    result.UnlockedUniqueUnitIds.Add(CampaignRewardCatalog.Campaigns[i].UniqueUnitId);
                }
            }

            MissionInfo next = MissionCatalog.NextMission(missionId);
            if (next != null && result.PreviousBestStars < 1 && result.BestStars >= 1)
            {
                result.NextMissionId = next.Id;
            }

            return result;
        }

        /// <summary>
        /// Ises the campaign completed before using the specified old maps
        /// </summary>
        /// <param name="oldMaps">The old maps</param>
        /// <param name="campaignIndex">The campaign index</param>
        /// <returns>The bool</returns>
        private static bool IsCampaignCompletedBefore(List<string> oldMaps, int campaignIndex)
        {
            string mapId = SpecialMapForCampaign(campaignIndex);
            return !string.IsNullOrEmpty(mapId) && oldMaps.Contains(mapId);
        }

        /// <summary>
        /// Unlockeds the special map ids using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <returns>The ids</returns>
        private static List<string> UnlockedSpecialMapIds(PlayerProfile profile)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
            {
                CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                if (IsCampaignCompleted(profile, reward.CampaignIndex))
                {
                    ids.Add(reward.SpecialMapId);
                }
            }

            return ids;
        }

        /// <summary>
        /// Unlockeds the special unit ids using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <returns>The ids</returns>
        private static List<string> UnlockedSpecialUnitIds(PlayerProfile profile)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
            {
                CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                if (IsCampaignCompleted(profile, reward.CampaignIndex))
                {
                    ids.Add(reward.SpecialUnitId);
                }
            }

            return ids;
        }
    }
}
