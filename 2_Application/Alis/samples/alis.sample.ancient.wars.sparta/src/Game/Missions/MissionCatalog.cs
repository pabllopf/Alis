//  --------------------------------------------------------------------------
//  File:MissionCatalog.cs
//  Alis Sample RTS - available missions and playable factions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Entry of the playable mission catalog.</summary>
    public sealed class MissionInfo
    {
        /// <summary>Stable mission id used by loading and environment variables.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Localized mission title.</summary>
        public LocalizedText Name { get; set; } = new LocalizedText();

        /// <summary>Localized one-line description shown in the mission menu.</summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
    }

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
                Name = new LocalizedText("The Pass of Thermopylae", "La Garganta de las Termópilas"),
                Description = new LocalizedText("Lead the Lacedaemonians against the Persian invasion at the pass.", "Dirige a los Lacedemonios contra la invasión persa en el desfiladero.")
            },
            new MissionInfo
            {
                Id = "persia",
                Name = new LocalizedText("Revenge of the Great King", "La venganza del Gran Rey"),
                Description = new LocalizedText("Command the Persians, defend the Tachara and destroy the Lacedaemonian Acropolis.", "Comanda a los Persas, defiende el Tachara y destruye la Acrópolis lacedemonia.")
            },
            new MissionInfo
            {
                Id = "egipto",
                Name = new LocalizedText("The Sands of the Nile", "Las arenas del Nilo"),
                Description = new LocalizedText("Lead the Egyptians, protect the palace of the Pharaoh and destroy the Persian Tachara.", "Dirige a los Egipcios, protege el palacio del Faraón y destruye el Tachara persa.")
            }
        };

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
