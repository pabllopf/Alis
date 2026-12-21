//  --------------------------------------------------------------------------
//  File:FrontEndCatalog.cs
//  Alis: Guerras del Egeo — screens, campaigns and custom maps for the front-end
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

    /// <summary>Static catalog of front-end campaigns and custom maps (names from the documentary edition).</summary>
    public static class FrontEndCatalog
    {
        /// <summary>Playable campaigns in display order.</summary>
        public static readonly CampaignInfo[] Campaigns =
        {
            new CampaignInfo
            {
                MissionId = "termopilas",
                MissionIds = new[] { "termopilas", "esparta_costa", "esparta_llanura", "esparta_islas" },
                Name = new LocalizedText("Lacedaemonian Campaign", "Campaña lacedemonia"),
                Subtitle = new LocalizedText("The pass of Thermopylae", "La garganta de las Termópilas"),
                Art = "ui_loading_termopilas.bmp",
                Intro = new LocalizedText(
                    "The Great King's envoys demand earth and water, but the pass remains sealed by bronze and discipline. The Lacedaemonians hold the narrow road while their allies gather. Farm the valley, raise storehouses, drill hoplites and set the phalanx before the Persian host pours through the mountains. The Acropolis must stand, and the Tachara beyond the pass must fall.",
                    "Los enviados del Gran Rey exigen tierra y agua, pero el desfiladero sigue cerrado por el bronce y la disciplina. Los lacedemonios sostienen el camino estrecho mientras sus aliados se reúnen. Cultiva el valle, levanta almacenes, instruye hoplitas y forma la falange antes de que la hueste persa irrumpa entre las montañas. La Acrópolis debe resistir y el Tachara al otro lado del paso debe caer.")
            },
            new CampaignInfo
            {
                MissionId = "persia",
                MissionIds = new[] { "persia", "persia_desierto", "persia_costa", "persia_llanura" },
                Name = new LocalizedText("Persian Campaign", "Campaña persa"),
                Subtitle = new LocalizedText("Revenge of the Great King", "La venganza del Gran Rey"),
                Art = "ui_loading_persia.bmp",
                Intro = new LocalizedText(
                    "From the terraces of the Tachara the Great King surveys a horizon of sand and banners. The defeat at the pass must be answered. Slaves draw water and timber, archers string their bows and Immortals take their places in the line. Guard the palace, gather the tribes and break the Lacedaemonian Acropolis so that the road west lies open.",
                    "Desde las terrazas del Tachara el Gran Rey contempla un horizonte de arena y estandartes. La derrota del paso exige respuesta. Los esclavos acarrean agua y madera, los arqueros tensan sus arcos y los Inmortales ocupan su lugar en la línea. Protege el palacio, reúne a las tribus y rompe la Acrópolis lacedemonia para abrir el camino hacia el oeste.")
            },
            new CampaignInfo
            {
                MissionId = "egipto",
                MissionIds = new[] { "egipto", "egipto_desierto", "egipto_costa", "egipto_islas" },
                Name = new LocalizedText("Egyptian Campaign", "Campaña egipcia"),
                Subtitle = new LocalizedText("The sands of the Nile", "Las arenas del Nilo"),
                Art = "ui_loading_egipto.bmp",
                Intro = new LocalizedText(
                    "Hard times have fallen on the children of the Nile since Persian banners reached the river. Governors rule the towns and old temples wait in silence. Yet the sands remember their kings. Draw Nubian workers to the oasis, fill the granaries, teach the priests their rites and train the guards of the Pharaoh. Defend the palace and cast the Tachara from the eastern bank.",
                    "Tiempos duros han caído sobre los hijos del Nilo desde que los estandartes persas alcanzaron el río. Gobernadores administran las ciudades y los viejos templos aguardan en silencio. Pero las arenas recuerdan a sus reyes. Lleva trabajadores nubios al oasis, llena los graneros, enseña a los sacerdotes sus ritos y adiestra a la guardia del Faraón. Defiende el palacio y expulsa el Tachara de la orilla oriental.")
            }
        };

        /// <summary>Nine custom maps documented by the reference edition, in display order.</summary>
        public static readonly CustomMapInfo[] Maps =
        {
            Map("The Waterway", "La vía fluvial", 8, "esparta_islas", "ui_loading_termopilas.bmp", 0,
                "River crossings and narrow banks split the battlefield into three fronts. Control the fords and keep your supply line dry.",
                "Los cruces del río y las orillas estrechas dividen el campo en tres frentes. Controla los vados y mantén seca tu línea de suministro."),
            Map("Thirst", "Sed", 8, "egipto_desierto", "ui_loading_egipto.bmp", 2,
                "Scattered wells dot a scorched plain. Whoever holds the water decides how long the enemy army can march.",
                "Pozos dispersos salpican una llanura abrasada. Quien controla el agua decide cuánto puede marchar el ejército enemigo."),
            Map("Six Roads", "Seis caminos", 6, "persia_llanura", "ui_loading_persia.bmp", 1,
                "Six ancient roads meet at a ruined caravanserai. Fast columns can strike any flank, but reinforcements are slow to arrive.",
                "Seis caminos antiguos se cruzan en un caravasar en ruinas. Las columnas rápidas pueden golpear cualquier flanco, pero los refuerzos tardan en llegar."),
            Map("The Oasis", "El oasis", 4, "egipto_desierto", "ui_loading_egipto.bmp", 2,
                "Palms and a single spring sustain a small kingdom. Expand carefully before the desert closes around your walls.",
                "Palmeras y un solo manantial sostienen un pequeño reino. Expándete con cuidado antes de que el desierto cierre el cerco sobre tus muros."),
            Map("The Archipelago", "El archipiélago", 4, "esparta_islas", "ui_loading_termopilas.bmp", 0,
                "Islands linked by shallow straits demand amphibious timing. Hold the beaches and never let your camp be cut off from the sea.",
                "Islas unidas por estrechos poco profundos exigen una sincronización anfibia. Defiende las playas y no dejes que corten tu campamento del mar."),
            Map("The Ancient Sign", "El signo antiguo", 4, "termopilas", "ui_loading_persia.bmp", 2,
                "A weathered monument overlooks broken hills. Old paths cross at its base, offering ambush positions to a patient commander.",
                "Un monumento erosionado domina colinas quebradas. Viejos senderos se cruzan a sus pies y ofrecen posiciones de emboscada al comandante paciente."),
            Map("Over the River", "Al otro lado del río", 2, "egipto_costa", "ui_loading_persia.bmp", 1,
                "It is just the river that separates you from the riches of the local lands. Hurry up and find the tents.",
                "Solo el río te separa de las riquezas de estas tierras. Date prisa y encuentra las tiendas."),
            Map("The Lake of War", "El lago de la guerra", 2, "esparta_costa", "ui_loading_termopilas.bmp", 0,
                "A broad lake pins both armies against a narrow shore. Every push along the bank is decisive.",
                "Un amplio lago arrincona a ambos ejércitos contra una orilla estrecha. Cada empuje a lo largo de la ribera es decisivo."),
            Map("The Eternal Enmity", "Rivalidad eterna", 2, "persia_desierto", "ui_loading_egipto.bmp", 2,
                "Two ancient rivals share one valley with no room for compromise. Build fast, strike early and leave no flank unguarded.",
                "Dos rivales antiguos comparten un valle sin espacio para el acuerdo. Construye rápido, golpea temprano y no dejes un flanco desprotegido.")
        };

        /// <summary>Difficulty identifiers in display order.</summary>
        public static readonly string[] Difficulties = { "easy", "normal", "hard" };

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
        /// <returns>Faction id (lacedemonios, persas or egipcios).</returns>
        public static string FactionIdForCampaign(int campaignIndex)
        {
            switch (((campaignIndex % 3) + 3) % 3)
            {
                case 1: return "persas";
                case 2: return "egipcios";
                default: return "lacedemonios";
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

        private static CustomMapInfo Map(string en, string es, int players, string missionId, string art, int suggestedFaction, string descEn, string descEs)
        {
            return new CustomMapInfo
            {
                Name = new LocalizedText(en, es),
                Description = new LocalizedText(descEn, descEs),
                Players = players,
                MissionId = missionId,
                Art = art,
                SuggestedFaction = suggestedFaction
            };
        }
    }
}
