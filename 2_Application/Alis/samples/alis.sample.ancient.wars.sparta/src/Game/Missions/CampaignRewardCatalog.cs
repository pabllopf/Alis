//  --------------------------------------------------------------------------
//  File:CampaignRewardCatalog.cs
//  Alis Sample RTS - campaign completion maps and units, plus three-star unique units
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Rewards unlocked by finishing one campaign.</summary>
    public sealed class CampaignRewardInfo
    {
        /// <summary>Zero-based campaign index.</summary>
        public int CampaignIndex { get; set; }
        /// <summary>Template id and front-end map id of the special map.</summary>
        public string SpecialMapId { get; set; } = string.Empty;
        /// <summary>Unit id of the special unit unlocked by completing the campaign.</summary>
        public string SpecialUnitId { get; set; } = string.Empty;
        /// <summary>Unit id of the unique unit unlocked by earning 3 stars in every mission.</summary>
        public string UniqueUnitId { get; set; } = string.Empty;
        /// <summary>Localized name of the reward package.</summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
    }

    /// <summary>Static catalogue of progression rewards for the three playable campaigns.</summary>
    public static class CampaignRewardCatalog
    {
        /// <summary>One reward package per campaign in campaign index order.</summary>
        public static readonly CampaignRewardInfo[] Campaigns =
        {
            new CampaignRewardInfo
            {
                CampaignIndex = 0,
                SpecialMapId = "special_hot_gates",
                SpecialUnitId = "spartan_royal_guard",
                UniqueUnitId = "spartan_myrmidon",
                Name = LocalizedText.FromKey("campaign.lacedaemonian.name")
            },
            new CampaignRewardInfo
            {
                CampaignIndex = 1,
                SpecialMapId = "special_royal_road",
                SpecialUnitId = "persian_royal_cavalry",
                UniqueUnitId = "persian_savaran",
                Name = LocalizedText.FromKey("campaign.persian.name")
            },
            new CampaignRewardInfo
            {
                CampaignIndex = 2,
                SpecialMapId = "special_nile_delta",
                SpecialUnitId = "egyptian_nile_guard",
                UniqueUnitId = "egyptian_royal_medjay",
                Name = LocalizedText.FromKey("campaign.egyptian.name")
            }
        };

        /// <summary>Returns the reward package for a campaign index, or null when out of range.</summary>
        /// <param name="campaignIndex">Zero-based campaign index.</param>
        /// <returns>Reward info or null.</returns>
        public static CampaignRewardInfo ForCampaign(int campaignIndex)
        {
            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].CampaignIndex == campaignIndex)
                {
                    return Campaigns[i];
                }
            }

            return null;
        }

        /// <summary>True when the unit id belongs to a gated campaign or unique reward.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>True when the unit needs profile progression to be trained.</returns>
        public static bool IsGatedUnit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return false;
            }

            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].SpecialUnitId == unitId || Campaigns[i].UniqueUnitId == unitId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the unit id is a unique three-star reward.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>True for the one unique unit of each faction.</returns>
        public static bool IsUniqueUnit(string unitId)
        {
            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].UniqueUnitId == unitId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the campaign reward that contains a gated unit, or null.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>Owning reward package or null.</returns>
        public static CampaignRewardInfo ForUnit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return null;
            }

            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].SpecialUnitId == unitId || Campaigns[i].UniqueUnitId == unitId)
                {
                    return Campaigns[i];
                }
            }

            return null;
        }

        /// <summary>Returns the reward package that unlocks a special map template id, or null.</summary>
        /// <param name="missionId">Special map template id.</param>
        /// <returns>Owning reward package or null.</returns>
        public static CampaignRewardInfo ForSpecialMap(string missionId)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                return null;
            }

            for (int i = 0; i < Campaigns.Length; i++)
            {
                if (Campaigns[i].SpecialMapId == missionId)
                {
                    return Campaigns[i];
                }
            }

            return null;
        }

        /// <summary>Collects every gated unit id (special and unique) from the catalogue.</summary>
        /// <returns>Distinct gated unit ids.</returns>
        public static List<string> AllGatedUnitIds()
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < Campaigns.Length; i++)
            {
                ids.Add(Campaigns[i].SpecialUnitId);
                ids.Add(Campaigns[i].UniqueUnitId);
            }

            return ids;
        }
    }
}
