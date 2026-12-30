// --------------------------------------------------------------------------
//  File:ProfessionDatabase.cs
//  Alis: PROJECT Z - professions, traits, starting kits and skill bonuses
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The profession definition class
    /// </summary>
    public sealed class ProfessionDefinition
    {
        /// <summary>
        /// The type
        /// </summary>
        public ProfessionType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The skill type
        /// </summary>
        public Dictionary<SkillType, int> SkillBonuses = new Dictionary<SkillType, int>();
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, int> StartingItems = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The starts with large backpack
        /// </summary>
        public bool StartsWithLargeBackpack;
    }

    /// <summary>
    /// The trait definition class
    /// </summary>
    public sealed class TraitDefinition
    {
        /// <summary>
        /// The type
        /// </summary>
        public TraitType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The positive
        /// </summary>
        public bool Positive;
        /// <summary>
        /// The negative
        /// </summary>
        public bool Negative;
    }

    /// <summary>
    /// The profession database class
    /// </summary>
    public static class ProfessionDatabase
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<ProfessionType, ProfessionDefinition> Map = Build();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<ProfessionType, ProfessionDefinition> All => Map;
        /// <summary>
        /// The warehouse worker
        /// </summary>
        public static readonly ProfessionType[] SelectableProfessions =
        {
            ProfessionType.Unemployed, ProfessionType.Firefighter, ProfessionType.PoliceOfficer, ProfessionType.Doctor,
            ProfessionType.Mechanic, ProfessionType.Carpenter, ProfessionType.Cook, ProfessionType.Electrician,
            ProfessionType.Farmer, ProfessionType.SecurityGuard, ProfessionType.Teacher, ProfessionType.WarehouseWorker
        };

        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The profession definition</returns>
        public static ProfessionDefinition Get(ProfessionType type)
        {
            return Map.TryGetValue(type, out ProfessionDefinition def) ? def : Map[ProfessionType.Unemployed];
        }

        /// <summary>
        /// Adds the map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        private static void Add(Dictionary<ProfessionType, ProfessionDefinition> map, ProfessionDefinition def) { map[def.Type] = def; }

        /// <summary>
        /// Skillses the pairs
        /// </summary>
        /// <param name="pairs">The pairs</param>
        /// <returns>The </returns>
        private static Dictionary<SkillType, int> Skills(params object[] pairs)
        {
            Dictionary<SkillType, int> d = new Dictionary<SkillType, int>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(SkillType)pairs[i]] = Convert.ToInt32(pairs[i + 1]);
            return d;
        }

        /// <summary>
        /// Itemses the pairs
        /// </summary>
        /// <param name="pairs">The pairs</param>
        /// <returns>The </returns>
        private static Dictionary<string, int> Items(params object[] pairs)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = Convert.ToInt32(pairs[i + 1]);
            return d;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<ProfessionType, ProfessionDefinition> Build()
        {
            Dictionary<ProfessionType, ProfessionDefinition> m = new Dictionary<ProfessionType, ProfessionDefinition>();
            Add(m, new ProfessionDefinition { Type = ProfessionType.Unemployed, Name = "Unemployed", Description = "No special training. A blank slate that learns everything the hard way.", SkillBonuses = Skills(), StartingItems = Items("canned_beans", 1) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Firefighter, Name = "Firefighter", Description = "Strong, fit and used to carrying heavy equipment through smoke.", SkillBonuses = Skills(SkillType.Strength, 2, SkillType.Endurance, 1, SkillType.Melee, 1), StartingItems = Items("axe", 1, "raincoat", 1, "bandage", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.PoliceOfficer, Name = "Police Officer", Description = "Firearms training, a service pistol and a ballistic vest.", SkillBonuses = Skills(SkillType.Firearms, 2, SkillType.Melee, 1, SkillType.Endurance, 1), StartingItems = Items("pistol", 1, "ammo_9mm", 24, "vest", 1, "handcuffs", 1) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Doctor, Name = "Doctor", Description = "Trauma care, pharmacology and steady hands under pressure.", SkillBonuses = Skills(SkillType.FirstAid, 3, SkillType.Cooking, 1), StartingItems = Items("first_aid_kit", 1, "antibiotics", 2, "suture_kit", 1, "bandage", 3) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Mechanic, Name = "Mechanic", Description = "Engines, tools and the stubborn refusal to let a machine die.", SkillBonuses = Skills(SkillType.Mechanics, 3, SkillType.Electrical, 1, SkillType.Strength, 1), StartingItems = Items("wrench", 1, "screwdriver", 1, "engine_part", 1, "duct_tape", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Carpenter, Name = "Carpenter", Description = "Builds sturdy barricades and understands timber.", SkillBonuses = Skills(SkillType.Carpentry, 3, SkillType.Strength, 1), StartingItems = Items("hammer", 1, "saw", 1, "planks", 8, "nails", 20) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Cook, Name = "Cook", Description = "Gets safe meals out of poor ingredients and keeps morale up.", SkillBonuses = Skills(SkillType.Cooking, 3, SkillType.Foraging, 1), StartingItems = Items("cooking_pot", 1, "kitchen_knife", 1, "canned_soup", 2, "matches", 1, "cooking_oil", 1) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Electrician, Name = "Electrician", Description = "Wiring, generators and keeping the lights alive.", SkillBonuses = Skills(SkillType.Electrical, 3, SkillType.Mechanics, 1), StartingItems = Items("screwdriver", 1, "wire", 4, "electronics", 2, "battery", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Farmer, Name = "Farmer", Description = "Patience with soil, animals and long-term food security.", SkillBonuses = Skills(SkillType.Farming, 3, SkillType.Foraging, 1, SkillType.Strength, 1), StartingItems = Items("seeds", 3, "shovel", 1, "fertilizer", 1, "rope", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.SecurityGuard, Name = "Security Guard", Description = "Night shifts teach you to watch doors and carry a club.", SkillBonuses = Skills(SkillType.Melee, 1, SkillType.Firearms, 1, SkillType.Endurance, 1), StartingItems = Items("metal_pipe", 1, "bandage", 1, "battery", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.Teacher, Name = "Teacher", Description = "Broad general knowledge, books and a calm reading habit.", SkillBonuses = Skills(SkillType.FirstAid, 1, SkillType.Cooking, 1, SkillType.Foraging, 1), StartingItems = Items("book_medicine", 1, "book_cooking", 1, "book_novel", 1, "apple", 2) });
            Add(m, new ProfessionDefinition { Type = ProfessionType.WarehouseWorker, Name = "Warehouse Worker", Description = "Used to heavy lifting and carrying awkward loads.", SkillBonuses = Skills(SkillType.Strength, 2, SkillType.Endurance, 1), StartingItems = Items("large_backpack", 1, "duct_tape", 2, "planks", 4), StartsWithLargeBackpack = true });
            return m;
        }
    }

    /// <summary>
    /// The trait database class
    /// </summary>
    public static class TraitDatabase
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<TraitType, TraitDefinition> Map = Build();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<TraitType, TraitDefinition> All => Map;
        /// <summary>
        /// The weak
        /// </summary>
        public static readonly TraitType[] AllTraits =
        {
            TraitType.Strong, TraitType.Agile, TraitType.Resilient, TraitType.Organized, TraitType.GoodMemory,
            TraitType.Insomniac, TraitType.Smoker, TraitType.Clumsy, TraitType.Anxious, TraitType.Weak
        };

        /// <summary>
        /// Gets the trait
        /// </summary>
        /// <param name="trait">The trait</param>
        /// <returns>The trait definition</returns>
        public static TraitDefinition Get(TraitType trait) => Map[trait];

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A dictionary of trait type and trait definition</returns>
        private static Dictionary<TraitType, TraitDefinition> Build()
        {
            return new Dictionary<TraitType, TraitDefinition>
            {
                [TraitType.Strong] = new TraitDefinition { Type = TraitType.Strong, Name = "Strong", Positive = true, Description = "+20% carry capacity, stronger melee and furniture pushing." },
                [TraitType.Agile] = new TraitDefinition { Type = TraitType.Agile, Name = "Agile", Positive = true, Description = "+8% movement speed, quieter steps and easier vaulting." },
                [TraitType.Resilient] = new TraitDefinition { Type = TraitType.Resilient, Name = "Resilient", Positive = true, Description = "+15% stamina, slower infection and faster recovery." },
                [TraitType.Organized] = new TraitDefinition { Type = TraitType.Organized, Name = "Organized", Positive = true, Description = "+2 kg base carrying capacity and faster container searches." },
                [TraitType.GoodMemory] = new TraitDefinition { Type = TraitType.GoodMemory, Name = "Good Memory", Positive = true, Description = "+15% skill experience and slower stress build-up." },
                [TraitType.Insomniac] = new TraitDefinition { Type = TraitType.Insomniac, Name = "Insomniac", Negative = true, Description = "Sleepiness builds 35% faster and sleep restores less rest." },
                [TraitType.Smoker] = new TraitDefinition { Type = TraitType.Smoker, Name = "Smoker", Negative = true, Description = "Stress rises faster without cigarettes and stamina recovers slower." },
                [TraitType.Clumsy] = new TraitDefinition { Type = TraitType.Clumsy, Name = "Clumsy", Negative = true, Description = "-10% melee hit chance, louder actions and higher injury risk." },
                [TraitType.Anxious] = new TraitDefinition { Type = TraitType.Anxious, Name = "Anxious", Negative = true, Description = "Fear and stress build faster and reduce accuracy under threat." },
                [TraitType.Weak] = new TraitDefinition { Type = TraitType.Weak, Name = "Weak", Negative = true, Description = "-20% carry capacity and -15% melee damage." }
            };
        }
    }
}
