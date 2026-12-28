//  --------------------------------------------------------------------------
//  File:AnimalSpecies.cs
//  Alis Sample RTS - ecosystem-driven huntable animal species catalogue
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Definition of one huntable animal species.</summary>
    public sealed class AnimalSpeciesDef
    {
        /// <summary>Stable species id (also used for `p_animal_&lt;id&gt;.bmp` assets).</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Ecosystems where this species naturally appears.</summary>
        public string[] Ecosystems { get; set; } = Array.Empty<string>();
        /// <summary>Idle/wander movement speed in tiles per second.</summary>
        public float WalkSpeed { get; set; } = 0.9f;
        /// <summary>Flee speed when a worker or soldier approaches, in tiles per second.</summary>
        public float FleeSpeed { get; set; } = 1.5f;
        /// <summary>Rendering scale applied to the 64x48 sprite cell.</summary>
        public float Scale { get; set; } = 1f;
        /// <summary>Soft shadow width in tiles.</summary>
        public float ShadowWidth { get; set; } = 0.82f;
        /// <summary>Soft shadow height in tiles.</summary>
        public float ShadowHeight { get; set; } = 0.26f;
        /// <summary>Minimum idle/graze time between wanders.</summary>
        public float IdleMin { get; set; } = 2.4f;
        /// <summary>Maximum idle/graze time between wanders.</summary>
        public float IdleMax { get; set; } = 5.8f;
        /// <summary>Static sprite resource name.</summary>
        public string Sprite => "p_animal_" + Id + ".bmp";
        /// <summary>Four-frame walking/graze animation sheet.</summary>
        public string Sheet => "p_animal_" + Id + "_sheet.bmp";
    }

    /// <summary>
    ///     Selects the huntable species for each map ecosystem and resolves their movement,
    ///     scale and animation assets. Kept free of rendering dependencies for deterministic tests.
    /// </summary>
    public static class AnimalSpecies
    {
        /// <summary>
        /// The idle max
        /// </summary>
        private static readonly AnimalSpeciesDef[] Definitions =
        {
            new AnimalSpeciesDef { Id = "deer", Ecosystems = new[] { "highlands", "forest", "plains", "coast" }, WalkSpeed = 1.08f, FleeSpeed = 1.65f, Scale = 1.0f, ShadowWidth = 0.86f, ShadowHeight = 0.27f, IdleMin = 1.3f, IdleMax = 3.6f },
            new AnimalSpeciesDef { Id = "ibex", Ecosystems = new[] { "highlands", "islands" }, WalkSpeed = 0.96f, FleeSpeed = 1.48f, Scale = 0.98f, ShadowWidth = 0.78f, ShadowHeight = 0.25f, IdleMin = 1.4f, IdleMax = 3.8f },
            new AnimalSpeciesDef { Id = "boar", Ecosystems = new[] { "forest", "plains", "coast", "islands" }, WalkSpeed = 0.90f, FleeSpeed = 1.42f, Scale = 0.94f, ShadowWidth = 0.76f, ShadowHeight = 0.24f, IdleMin = 1.2f, IdleMax = 3.4f },
            new AnimalSpeciesDef { Id = "gazelle", Ecosystems = new[] { "desert", "nile", "wetlands" }, WalkSpeed = 1.18f, FleeSpeed = 1.85f, Scale = 0.95f, ShadowWidth = 0.8f, ShadowHeight = 0.24f, IdleMin = 1.1f, IdleMax = 3.2f },
            new AnimalSpeciesDef { Id = "oryx", Ecosystems = new[] { "desert", "nile", "wetlands" }, WalkSpeed = 1.04f, FleeSpeed = 1.60f, Scale = 1.0f, ShadowWidth = 0.85f, ShadowHeight = 0.26f, IdleMin = 1.4f, IdleMax = 3.8f },
            new AnimalSpeciesDef { Id = "ostrich", Ecosystems = new[] { "desert", "nile", "wetlands" }, WalkSpeed = 1.12f, FleeSpeed = 1.78f, Scale = 1.0f, ShadowWidth = 0.74f, ShadowHeight = 0.25f, IdleMin = 1.2f, IdleMax = 3.4f },
        };

        /// <summary>
        /// The build lookup
        /// </summary>
        private static readonly Dictionary<string, AnimalSpeciesDef> ById = BuildLookup();
        /// <summary>
        /// The build ecosystems
        /// </summary>
        private static readonly Dictionary<string, string[]> EcosystemSpecies = BuildEcosystems();

        /// <summary>All species in deterministic catalogue order.</summary>
        public static IReadOnlyList<AnimalSpeciesDef> All => Definitions;

        /// <summary>
        /// Builds the lookup
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<string, AnimalSpeciesDef> BuildLookup()
        {
            Dictionary<string, AnimalSpeciesDef> map = new Dictionary<string, AnimalSpeciesDef>(StringComparer.OrdinalIgnoreCase);
            foreach (AnimalSpeciesDef def in Definitions)
            {
                map[def.Id] = def;
            }

            return map;
        }

        /// <summary>
        /// Builds the ecosystems
        /// </summary>
        /// <returns>The result</returns>
        private static Dictionary<string, string[]> BuildEcosystems()
        {
            Dictionary<string, List<string>> lists = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (AnimalSpeciesDef def in Definitions)
            {
                foreach (string ecosystem in def.Ecosystems)
                {
                    if (!lists.TryGetValue(ecosystem, out List<string> species))
                    {
                        species = new List<string>();
                        lists[ecosystem] = species;
                    }

                    species.Add(def.Id);
                }
            }

            Dictionary<string, string[]> result = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, List<string>> pair in lists)
            {
                result[pair.Key] = pair.Value.ToArray();
            }

            return result;
        }

        /// <summary>Resolves a species by id, or null when unknown.</summary>
        /// <param name="id">Species id.</param>
        /// <returns>Species definition or null.</returns>
        public static AnimalSpeciesDef TryGet(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return ById.TryGetValue(id, out AnimalSpeciesDef def) ? def : null;
        }

        /// <summary>Resolves a species by id with a safe deer fallback.</summary>
        /// <param name="id">Species id.</param>
        /// <returns>Species definition.</returns>
        public static AnimalSpeciesDef Resolve(string id)
        {
            return TryGet(id) ?? Definitions[0];
        }

        /// <summary>True when the species belongs to the supplied ecosystem.</summary>
        /// <param name="speciesId">Species id.</param>
        /// <param name="ecosystem">Ecosystem id such as desert, nile, forest or highlands.</param>
        /// <returns>True when the species is native to the ecosystem.</returns>
        public static bool IsNative(string speciesId, string ecosystem)
        {
            AnimalSpeciesDef def = TryGet(speciesId);
            if (def == null || string.IsNullOrEmpty(ecosystem))
            {
                return false;
            }

            for (int i = 0; i < def.Ecosystems.Length; i++)
            {
                if (string.Equals(def.Ecosystems[i], ecosystem, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Species ids available in one ecosystem, in deterministic order.</summary>
        /// <param name="ecosystem">Ecosystem id.</param>
        /// <returns>Native species ids (deer/boar fallback for unknown ecosystems).</returns>
        public static string[] ForEcosystem(string ecosystem)
        {
            if (!string.IsNullOrEmpty(ecosystem) && EcosystemSpecies.TryGetValue(ecosystem, out string[] species) && species.Length > 0)
            {
                return species;
            }

            return new[] { "deer", "boar" };
        }

        /// <summary>Chooses a native species for a hunt node using a deterministic slot index.</summary>
        /// <param name="ecosystem">Ecosystem id.</param>
        /// <param name="slot">Zero-based hunt node order within the mission.</param>
        /// <returns>Species id.</returns>
        public static string PickForEcosystem(string ecosystem, int slot)
        {
            string[] species = ForEcosystem(ecosystem);
            int index = slot % species.Length;
            if (index < 0)
            {
                index += species.Length;
            }

            return species[index];
        }

        /// <summary>
        ///     Classifies a mission map into an ecosystem from its map id, weather and terrain mix.
        /// </summary>
        /// <param name="mission">Mission definition.</param>
        /// <returns>Ecosystem id: highlands, forest, plains, desert, nile, wetlands, coast or islands.</returns>
        public static string EcosystemFor(MissionDef mission)
        {
            if (mission == null)
            {
                return "plains";
            }

            string mapId = mission.Map?.MapId ?? string.Empty;
            switch (mapId)
            {
                case "mountain_pass":
                case "special_hot_gates":
                    return "highlands";
                case "persia_desert":
                case "egypt_desert":
                case "custom_oasis":
                case "custom_thirst":
                case "custom_ancient_sign":
                case "custom_eternal_enmity":
                case "special_royal_road":
                    return "desert";
                case "nile_valley":
                case "special_nile_delta":
                case "custom_over_the_river":
                    return "nile";
                case "custom_lake_of_war":
                    return "wetlands";
                case "sparta_coast":
                case "persia_coast":
                case "egypt_coast":
                case "custom_waterway":
                    return "coast";
                case "sparta_islands":
                case "egypt_islands":
                case "custom_archipelago":
                    return "islands";
                case "sparta_plain":
                case "persia_plain":
                case "persian_heartlands":
                case "custom_six_roads":
                    return "plains";
            }

            if (string.Equals(mission.Weather, "dust", StringComparison.OrdinalIgnoreCase))
            {
                return "desert";
            }

            float water = 0f, rock = 0f, forest = 0f, sand = 0f, total = 0f;
            if (mission.Map?.Tiles != null)
            {
                foreach (string row in mission.Map.Tiles)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    foreach (char tile in row)
                    {
                        total += 1f;
                        if (tile == '~') water += 1f;
                        else if (tile == '#') rock += 1f;
                        else if (tile == 'f') forest += 1f;
                        else if (tile == ',') sand += 1f;
                    }
                }
            }

            if (total <= 0f)
            {
                return "plains";
            }

            if (water / total > 0.22f)
            {
                return "coast";
            }

            if (sand / total > 0.58f)
            {
                return "desert";
            }

            if (forest / total > 0.05f)
            {
                return "forest";
            }

            if (rock / total > 0.07f)
            {
                return "highlands";
            }

            return "plains";
        }

        /// <summary>Returns the species id assigned to a hunt node, assigning it on demand if needed.</summary>
        /// <param name="node">Hunt node.</param>
        /// <returns>Species id (empty for non-hunt nodes).</returns>
        public static string SpeciesOf(ResourceNode node)
        {
            if (node == null || !node.IsHunt)
            {
                return string.Empty;
            }

            return TryGet(node.Species)?.Id ?? "deer";
        }
    }
}
