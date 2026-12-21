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
        public const string DefaultId = "termopilas";

        /// <summary>All selectable missions in display order.</summary>
        public static readonly IReadOnlyList<MissionInfo> Missions = new[]
        {
            new MissionInfo
            {
                Id = DefaultId,
                Campaign = 0,
                Order = 0,
                File = "mission_termopilas.json",
                Name = new LocalizedText("The Pass of Thermopylae", "La Garganta de las Termópilas"),
                Description = new LocalizedText("Lead the Lacedaemonians against the Persian invasion at the pass.", "Dirige a los Lacedemonios contra la invasión persa en el desfiladero.")
            },
            new MissionInfo
            {
                Id = "persia",
                Campaign = 1,
                Order = 0,
                File = "mission_persas.json",
                Name = new LocalizedText("Revenge of the Great King", "La venganza del Gran Rey"),
                Description = new LocalizedText("Command the Persians, defend the Tachara and destroy the Lacedaemonian Acropolis.", "Comanda a los Persas, defiende el Tachara y destruye la Acrópolis lacedemonia.")
            },
            new MissionInfo
            {
                Id = "egipto",
                Campaign = 2,
                Order = 0,
                File = "mission_egipcios.json",
                Name = new LocalizedText("The Sands of the Nile", "Las arenas del Nilo"),
                Description = new LocalizedText("Lead the Egyptians, protect the palace of the Pharaoh and destroy the Persian Tachara.", "Dirige a los Egipcios, protege el palacio del Faraón y destruye el Tachara persa.")
            },
            new MissionInfo
            {
                Id = "esparta_costa", Campaign = 0, Order = 1, File = "mission_esparta_costa.json",
                Name = new LocalizedText("The Iron Coast", "La costa de hierro"),
                Description = new LocalizedText("Hold the beachhead against a Persian landing and break their camp.", "Defiende la cabeza de playa frente al desembarco persa y rompe su campamento.")
            },
            new MissionInfo
            {
                Id = "esparta_llanura", Campaign = 0, Order = 2, File = "mission_esparta_llanura.json",
                Name = new LocalizedText("The Broken Phalanx", "La falange rota"),
                Description = new LocalizedText("Rebuild the line on the open plain and break the Persian centre.", "Recompón la línea en la llanura y rompe el centro persa.")
            },
            new MissionInfo
            {
                Id = "esparta_islas", Campaign = 0, Order = 3, File = "mission_esparta_islas.json",
                Name = new LocalizedText("The Sea Road", "El camino del mar"),
                Description = new LocalizedText("Take the island crossing and wipe out the Persian anchorage.", "Toma el cruce de las islas y arrasa el fondeadero persa.")
            },
            new MissionInfo
            {
                Id = "persia_desierto", Campaign = 1, Order = 1, File = "mission_persia_desierto.json",
                Name = new LocalizedText("The Southern Satrapy", "La satrapía del sur"),
                Description = new LocalizedText("Cross the dunes and bring the rebel oasis to terms.", "Cruza las dunas y somete el oasis rebelde.")
            },
            new MissionInfo
            {
                Id = "persia_costa", Campaign = 1, Order = 2, File = "mission_persia_costa.json",
                Name = new LocalizedText("The Royal Fleet", "La flota real"),
                Description = new LocalizedText("Secure a royal harbour and destroy the enemy camp above the bay.", "Asegura un puerto real y destruye el campamento enemigo sobre la bahía.")
            },
            new MissionInfo
            {
                Id = "persia_llanura", Campaign = 1, Order = 3, File = "mission_persia_llanura.json",
                Name = new LocalizedText("The March of the Immortals", "La marcha de los Inmortales"),
                Description = new LocalizedText("Advance across the plain and crush the Greek camp before dusk.", "Avanza por la llanura y aplasta el campamento griego antes del anochecer.")
            },
            new MissionInfo
            {
                Id = "egipto_desierto", Campaign = 2, Order = 1, File = "mission_egipto_desierto.json",
                Name = new LocalizedText("The Oasis of Princes", "El oasis de los príncipes"),
                Description = new LocalizedText("Guard the last well before the desert sea and expel the Persian raiders.", "Protege el último pozo antes del mar de arena y expulsa a los saqueadores persas.")
            },
            new MissionInfo
            {
                Id = "egipto_costa", Campaign = 2, Order = 2, File = "mission_egipto_costa.json",
                Name = new LocalizedText("The Mouths of the Nile", "Las bocas del Nilo"),
                Description = new LocalizedText("Fortify the delta, man the walls and repel the Persian landing.", "Fortifica el delta, tripula las murallas y rechaza el desembarco persa.")
            },
            new MissionInfo
            {
                Id = "egipto_islas", Campaign = 2, Order = 3, File = "mission_egipto_islas.json",
                Name = new LocalizedText("The Great Green Sea", "El Gran Mar Verde"),
                Description = new LocalizedText("Hold the island causeway and destroy the invaders' citadel.", "Defiende el paso de las islas y destruye la ciudadela invasora.")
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
    }
}
