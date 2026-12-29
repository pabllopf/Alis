// --------------------------------------------------------------------------
//  File:RecipeDatabase.cs
//  Alis: PROJECT Z - crafting and disassembly recipe catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    public sealed class RecipeOutput
    {
        public string ItemId = string.Empty;
        public int Quantity = 1;
    }

    public sealed class RecipeDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public bool IsDisassembly;
        public Dictionary<string, int> Ingredients = new Dictionary<string, int>(StringComparer.Ordinal);
        public string[] Tools = Array.Empty<string>();
        public SkillType Skill = SkillType.Carpentry;
        public int MinSkill;
        public float TimeSeconds = 8f;
        public float FailureChance;
        public List<RecipeOutput> Outputs = new List<RecipeOutput>();
    }

    public static class RecipeDatabase
    {
        private static readonly List<RecipeDefinition> Recipes = Build();
        public static IReadOnlyList<RecipeDefinition> All => Recipes;

        public static RecipeDefinition Get(string id)
        {
            for (int i = 0; i < Recipes.Count; i++) if (Recipes[i].Id == id) return Recipes[i];
            return null;
        }

        private static RecipeDefinition R(string id, string name, string desc, bool disassembly, SkillType skill, int minSkill, float time, float fail, string[] tools, Dictionary<string, int> ingredients, params RecipeOutput[] outputs)
        {
            RecipeDefinition r = new RecipeDefinition
            {
                Id = id, Name = name, Description = desc, IsDisassembly = disassembly, Skill = skill, MinSkill = minSkill,
                TimeSeconds = time, FailureChance = fail, Tools = tools ?? Array.Empty<string>(), Ingredients = ingredients
            };
            r.Outputs.AddRange(outputs);
            return r;
        }

        private static RecipeOutput O(string id, int qty = 1) => new RecipeOutput { ItemId = id, Quantity = qty };

        private static List<RecipeDefinition> Build()
        {
            List<RecipeDefinition> list = new List<RecipeDefinition>();
            list.Add(R("craft_rag_bandage", "Improvised Bandage", "Boil and tear clean cloth into a usable dressing.", false, SkillType.FirstAid, 0, 4f, 0f, Array.Empty<string>(),
                new Dictionary<string, int> { ["cloth"] = 2 }, O("rag_bandage")));
            list.Add(R("craft_torch", "Makeshift Torch", "A burning brand for light and defence.", false, SkillType.Carpentry, 0, 6f, 0.04f, Array.Empty<string>(),
                new Dictionary<string, int> { ["planks"] = 1, ["cloth"] = 1, ["cooking_oil"] = 1 }, O("torch")));
            list.Add(R("craft_spear", "Improvised Spear", "Lash a knife to a long wooden shaft.", false, SkillType.Carpentry, 1, 12f, 0.05f, new[] { "saw" },
                new Dictionary<string, int> { ["planks"] = 2, ["kitchen_knife"] = 1, ["duct_tape"] = 1 }, O("spear")));
            list.Add(R("craft_nail_bat", "Nail Bat", "Turn a harmless bat into a vicious blunt weapon.", false, SkillType.Carpentry, 1, 15f, 0.05f, new[] { "hammer" },
                new Dictionary<string, int> { ["baseball_bat"] = 1, ["nails"] = 8, ["duct_tape"] = 1 }, O("nail_bat")));
            list.Add(R("craft_backpack", "Improvised Backpack", "Stitch leather and cloth into a serviceable pack.", false, SkillType.Carpentry, 1, 20f, 0.04f, new[] { "sewing_kit" },
                new Dictionary<string, int> { ["leather"] = 2, ["cloth"] = 3, ["thread"] = 1 }, O("backpack")));
            list.Add(R("craft_large_backpack", "Hiking Pack", "Reinforce a backpack with leather and heavy stitching.", false, SkillType.Carpentry, 2, 30f, 0.05f, new[] { "sewing_kit" },
                new Dictionary<string, int> { ["backpack"] = 1, ["leather"] = 3, ["cloth"] = 4, ["thread"] = 2 }, O("large_backpack")));
            list.Add(R("craft_suture_kit", "Suture Kit", "Thread and a salvaged needle for deep wounds.", false, SkillType.FirstAid, 1, 12f, 0f, new[] { "sewing_kit" },
                new Dictionary<string, int> { ["thread"] = 2, ["metal_parts"] = 1 }, O("suture_kit")));
            list.Add(R("craft_trap", "Spike Trap", "A nail-studded board that can be placed as a trap.", false, SkillType.Carpentry, 1, 20f, 0.05f, new[] { "hammer" },
                new Dictionary<string, int> { ["planks"] = 3, ["nails"] = 10, ["metal_parts"] = 1 }, O("spike_trap")));
            list.Add(R("craft_engine_part", "Fabricate Engine Part", "Rebuild a carburettor or pump from scrap and gaskets.", false, SkillType.Mechanics, 2, 25f, 0.08f, new[] { "wrench" },
                new Dictionary<string, int> { ["metal_parts"] = 3, ["duct_tape"] = 1 }, O("engine_part")));
            list.Add(R("craft_car_battery", "Recondition Car Battery", "Clean and rewire a salvaged battery.", false, SkillType.Electrical, 2, 25f, 0.08f, new[] { "screwdriver" },
                new Dictionary<string, int> { ["metal_parts"] = 2, ["electronics"] = 1, ["wire"] = 1 }, O("car_battery")));
            list.Add(R("craft_radio", "Assemble Radio", "Build a working emergency receiver from salvaged parts.", false, SkillType.Electrical, 2, 24f, 0.08f, new[] { "screwdriver" },
                new Dictionary<string, int> { ["electronics"] = 2, ["wire"] = 2, ["battery"] = 1 }, O("battery_radio")));

            // Disassembly recipes preserve materials from electronics and clothing.
            list.Add(R("dismantle_radio", "Dismantle Radio", "Recover electronics, wire and a battery from a radio.", true, SkillType.Electrical, 1, 12f, 0f, new[] { "screwdriver" },
                new Dictionary<string, int> { ["battery_radio"] = 1 }, O("electronics", 2), O("wire", 1), O("battery", 1)));
            list.Add(R("dismantle_walkie", "Dismantle Walkie-Talkie", "Recover compact electronics and a battery.", true, SkillType.Electrical, 1, 10f, 0f, new[] { "screwdriver" },
                new Dictionary<string, int> { ["walkie_talkie"] = 1 }, O("electronics", 1), O("wire", 1), O("battery", 1)));
            list.Add(R("dismantle_flashlight", "Dismantle Flashlight", "Salvage a cell, wire and switch.", true, SkillType.Electrical, 0, 8f, 0f, new[] { "screwdriver" },
                new Dictionary<string, int> { ["flashlight"] = 1 }, O("battery", 1), O("wire", 1), O("electronics", 1)));
            list.Add(R("dismantle_electronics", "Strip Electronic Parts", "Break down spare boards into wire and metal.", true, SkillType.Electrical, 0, 6f, 0f, Array.Empty<string>(),
                new Dictionary<string, int> { ["electronics"] = 1 }, O("wire", 2), O("metal_parts", 1)));
            list.Add(R("salvage_tshirt", "Salvage T-Shirt", "Cut a cotton shirt into usable cloth.", true, SkillType.Carpentry, 0, 5f, 0f, Array.Empty<string>(),
                new Dictionary<string, int> { ["tshirt"] = 1 }, O("cloth", 2)));
            list.Add(R("salvage_jeans", "Salvage Jeans", "Cut denim into heavy cloth strips.", true, SkillType.Carpentry, 0, 5f, 0f, Array.Empty<string>(),
                new Dictionary<string, int> { ["jeans"] = 1 }, O("cloth", 2), O("leather", 1)));
            list.Add(R("salvage_jacket", "Salvage Jacket", "Cut a work jacket into cloth and leather.", true, SkillType.Carpentry, 0, 6f, 0f, Array.Empty<string>(),
                new Dictionary<string, int> { ["jacket"] = 1 }, O("cloth", 3), O("leather", 1)));
            return list;
        }
    }
}
