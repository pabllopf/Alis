// --------------------------------------------------------------------------
//  File:ItemDatabase.cs
//  Alis: PROJECT Z - data-driven item catalog (food, medicine, weapons, tools, materials, clothing, books)
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The item definition class
    /// </summary>
    public sealed class ItemDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The material
        /// </summary>
        public ItemCategory Category = ItemCategory.Material;
        /// <summary>
        /// The weight
        /// </summary>
        public float Weight = 0.2f;
        /// <summary>
        /// The volume
        /// </summary>
        public float Volume = 0.2f;
        /// <summary>
        /// The value
        /// </summary>
        public float Value = 5f;
        /// <summary>
        /// The max stack
        /// </summary>
        public int MaxStack = 1;

        // Food and drink
        /// <summary>
        /// The calories
        /// </summary>
        public float Calories;
        /// <summary>
        /// The hydration
        /// </summary>
        public float Hydration;
        /// <summary>
        /// The nutrition
        /// </summary>
        public float Nutrition;
        /// <summary>
        /// The spoil hours
        /// </summary>
        public float SpoilHours;
        /// <summary>
        /// The is drink
        /// </summary>
        public bool IsDrink;
        /// <summary>
        /// The is raw
        /// </summary>
        public bool IsRaw;
        /// <summary>
        /// The risky water
        /// </summary>
        public bool RiskyWater;
        /// <summary>
        /// The causes food poisoning
        /// </summary>
        public bool CausesFoodPoisoning;

        // Medical
        /// <summary>
        /// The none
        /// </summary>
        public MedicalEffect Medical = MedicalEffect.None;
        /// <summary>
        /// The medical power
        /// </summary>
        public float MedicalPower;

        // Melee weapon
        /// <summary>
        /// The melee damage
        /// </summary>
        public float MeleeDamage;
        /// <summary>
        /// The melee range
        /// </summary>
        public float MeleeRange;
        /// <summary>
        /// The melee speed
        /// </summary>
        public float MeleeSpeed = 1f;
        /// <summary>
        /// The melee stamina cost
        /// </summary>
        public float MeleeStaminaCost;
        /// <summary>
        /// The melee hit chance
        /// </summary>
        public float MeleeHitChance;
        /// <summary>
        /// The knockdown
        /// </summary>
        public float Knockdown;
        /// <summary>
        /// The noise radius
        /// </summary>
        public float NoiseRadius;
        /// <summary>
        /// The durability
        /// </summary>
        public float Durability = 100f;

        // Firearm
        /// <summary>
        /// The firearm damage
        /// </summary>
        public float FirearmDamage;
        /// <summary>
        /// The firearm range
        /// </summary>
        public float FirearmRange;
        /// <summary>
        /// The firearm spread
        /// </summary>
        public float FirearmSpread;
        /// <summary>
        /// The firearm reload time
        /// </summary>
        public float FirearmReloadTime;
        /// <summary>
        /// The firearm noise
        /// </summary>
        public float FirearmNoise;
        /// <summary>
        /// The headshot multiplier
        /// </summary>
        public float HeadshotMultiplier = 2f;
        /// <summary>
        /// The magazine size
        /// </summary>
        public int MagazineSize;
        /// <summary>
        /// The pellets
        /// </summary>
        public int Pellets = 1;
        /// <summary>
        /// The empty
        /// </summary>
        public string AmmoId = string.Empty;

        // Equipment
        /// <summary>
        /// The bag capacity kg
        /// </summary>
        public float BagCapacityKg;
        /// <summary>
        /// The insulation
        /// </summary>
        public float Insulation;
        /// <summary>
        /// The waterproof
        /// </summary>
        public float Waterproof;
        /// <summary>
        /// The armor
        /// </summary>
        public float Armor;
        /// <summary>
        /// The light radius
        /// </summary>
        public float LightRadius;

        // Tools and misc
        /// <summary>
        /// The empty
        /// </summary>
        public string[] ToolTags = Array.Empty<string>();
        /// <summary>
        /// The fuel units
        /// </summary>
        public float FuelUnits;
        /// <summary>
        /// The book skill
        /// </summary>
        public SkillType? BookSkill;
        /// <summary>
        /// The book xp
        /// </summary>
        public float BookXp;
        /// <summary>
        /// The book stress relief
        /// </summary>
        public float BookStressRelief;

        /// <summary>
        /// Gets the value of the is food
        /// </summary>
        public bool IsFood => Category == ItemCategory.Food || Category == ItemCategory.Drink;
        /// <summary>
        /// Gets the value of the is melee weapon
        /// </summary>
        public bool IsMeleeWeapon => MeleeDamage > 0f;
        /// <summary>
        /// Gets the value of the is firearm
        /// </summary>
        public bool IsFirearm => FirearmDamage > 0f;
        /// <summary>
        /// Gets the value of the is perishable
        /// </summary>
        public bool IsPerishable => SpoilHours > 0f;
        /// <summary>
        /// Hases the tool tag using the specified tag
        /// </summary>
        /// <param name="tag">The tag</param>
        /// <returns>The bool</returns>
        public bool HasToolTag(string tag)
        {
            if (ToolTags == null || string.IsNullOrEmpty(tag)) return false;
            for (int i = 0; i < ToolTags.Length; i++) if (ToolTags[i] == tag) return true;
            return false;
        }
    }

    /// <summary>
    /// The item database class
    /// </summary>
    public static class ItemDatabase
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<string, ItemDefinition> Map = Build();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<string, ItemDefinition> All => Map;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The item definition</returns>
        public static ItemDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Map.TryGetValue(id, out ItemDefinition def) ? def : null;
        }

        /// <summary>
        /// Existses the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool Exists(string id) => Get(id) != null;

        /// <summary>
        /// Adds the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="item">The item</param>
        private static void Add(Dictionary<string, ItemDefinition> d, ItemDefinition item) { d[item.Id] = item; }
        /// <summary>
        /// Bases the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="category">The category</param>
        /// <param name="weight">The weight</param>
        /// <param name="value">The value</param>
        /// <param name="maxStack">The max stack</param>
        /// <returns>The item definition</returns>
        private static ItemDefinition Base(string id, string name, string description, ItemCategory category, float weight, float value = 5f, int maxStack = 1)
        {
            return new ItemDefinition { Id = id, Name = name, Description = description, Category = category, Weight = weight, Volume = weight, Value = value, MaxStack = maxStack };
        }

        /// <summary>
        /// Foods the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="calories">The calories</param>
        /// <param name="hydration">The hydration</param>
        /// <param name="nutrition">The nutrition</param>
        /// <param name="spoilHours">The spoil hours</param>
        /// <param name="isDrink">The is drink</param>
        /// <param name="raw">The raw</param>
        /// <param name="risky">The risky</param>
        /// <param name="poison">The poison</param>
        /// <param name="maxStack">The max stack</param>
        /// <param name="value">The value</param>
        /// <returns>The item</returns>
        private static ItemDefinition Food(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float calories, float hydration, float nutrition, float spoilHours, bool isDrink = false, bool raw = false, bool risky = false, bool poison = false, int maxStack = 1, float value = 5f)
        {
            ItemDefinition item = Base(id, name, desc, isDrink ? ItemCategory.Drink : ItemCategory.Food, weight, value, maxStack);
            item.Calories = calories; item.Hydration = hydration; item.Nutrition = nutrition; item.SpoilHours = spoilHours;
            item.IsDrink = isDrink; item.IsRaw = raw; item.RiskyWater = risky; item.CausesFoodPoisoning = poison;
            Add(d, item); return item;
        }

        /// <summary>
        /// Melees the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="damage">The damage</param>
        /// <param name="range">The range</param>
        /// <param name="speed">The speed</param>
        /// <param name="stamina">The stamina</param>
        /// <param name="hit">The hit</param>
        /// <param name="knock">The knock</param>
        /// <param name="noise">The noise</param>
        /// <param name="durability">The durability</param>
        /// <param name="value">The value</param>
        /// <param name="tags">The tags</param>
        /// <returns>The item</returns>
        private static ItemDefinition Melee(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float damage, float range, float speed, float stamina, float hit, float knock, float noise, float durability, float value, params string[] tags)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Weapon, weight, value);
            item.MeleeDamage = damage; item.MeleeRange = range; item.MeleeSpeed = speed; item.MeleeStaminaCost = stamina;
            item.MeleeHitChance = hit; item.Knockdown = knock; item.NoiseRadius = noise; item.Durability = durability;
            item.ToolTags = tags ?? Array.Empty<string>();
            Add(d, item); return item;
        }

        /// <summary>
        /// Tools the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="value">The value</param>
        /// <param name="durability">The durability</param>
        /// <param name="tags">The tags</param>
        /// <returns>The item</returns>
        private static ItemDefinition Tool(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float value, float durability, params string[] tags)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Tool, weight, value);
            item.Durability = durability; item.ToolTags = tags ?? Array.Empty<string>();
            Add(d, item); return item;
        }

        /// <summary>
        /// Firearms the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="damage">The damage</param>
        /// <param name="range">The range</param>
        /// <param name="spread">The spread</param>
        /// <param name="reload">The reload</param>
        /// <param name="noise">The noise</param>
        /// <param name="mag">The mag</param>
        /// <param name="ammo">The ammo</param>
        /// <param name="durability">The durability</param>
        /// <param name="value">The value</param>
        /// <param name="pellets">The pellets</param>
        /// <param name="headshot">The headshot</param>
        /// <returns>The item</returns>
        private static ItemDefinition Firearm(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float damage, float range, float spread, float reload, float noise, int mag, string ammo, float durability, float value, int pellets = 1, float headshot = 2f)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Weapon, weight, value);
            item.FirearmDamage = damage; item.FirearmRange = range; item.FirearmSpread = spread; item.FirearmReloadTime = reload;
            item.FirearmNoise = noise; item.MagazineSize = mag; item.AmmoId = ammo; item.Durability = durability; item.Pellets = pellets;
            item.HeadshotMultiplier = headshot;
            Add(d, item); return item;
        }

        /// <summary>
        /// Materials the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="value">The value</param>
        /// <param name="maxStack">The max stack</param>
        /// <param name="fuel">The fuel</param>
        /// <param name="spoil">The spoil</param>
        /// <param name="calories">The calories</param>
        /// <param name="hydration">The hydration</param>
        /// <returns>The item</returns>
        private static ItemDefinition Material(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float value = 2f, int maxStack = 20, float fuel = 0f, float spoil = 0f, float calories = 0f, float hydration = 0f)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Material, weight, value, maxStack);
            item.FuelUnits = fuel; item.SpoilHours = spoil; item.Calories = calories; item.Hydration = hydration;
            Add(d, item); return item;
        }

        /// <summary>
        /// Medicals the item using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="weight">The weight</param>
        /// <param name="value">The value</param>
        /// <param name="effect">The effect</param>
        /// <param name="power">The power</param>
        /// <param name="maxStack">The max stack</param>
        private static void MedicalItem(Dictionary<string, ItemDefinition> d, string id, string name, string desc, float weight, float value, MedicalEffect effect, float power, int maxStack = 3)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Medical, weight, value, maxStack);
            item.Medical = effect; item.MedicalPower = power;
            Add(d, item);
        }

        /// <summary>
        /// Clothings the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="slot">The slot</param>
        /// <param name="weight">The weight</param>
        /// <param name="value">The value</param>
        /// <param name="insulation">The insulation</param>
        /// <param name="waterproof">The waterproof</param>
        /// <param name="armor">The armor</param>
        /// <param name="bagCapacity">The bag capacity</param>
        /// <returns>The item</returns>
        private static ItemDefinition Clothing(Dictionary<string, ItemDefinition> d, string id, string name, string desc, EquipmentSlot slot, float weight, float value, float insulation, float waterproof, float armor, float bagCapacity = 0f)
        {
            ItemDefinition item = Base(id, name, desc, ItemCategory.Clothing, weight, value);
            item.Insulation = insulation; item.Waterproof = waterproof; item.Armor = armor; item.BagCapacityKg = bagCapacity;
            item.ToolTags = new[] { "equip_" + slot.ToString().ToLowerInvariant() };
            Add(d, item); return item;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<string, ItemDefinition> Build()
        {
            Dictionary<string, ItemDefinition> d = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);

            // ---------------- Food and drink ----------------
            Food(d, "canned_beans", "Canned Beans", "A dented tin of beans. Long lasting and filling.", 0.4f, 280f, 20f, 0.8f, 0f, false, false, false, false, 3, 8f);
            Food(d, "canned_soup", "Canned Soup", "Condensed soup. Better hot, safe cold.", 0.4f, 220f, 70f, 0.6f, 0f, false, false, false, false, 3, 7f);
            Food(d, "canned_fish", "Canned Fish", "Oily fish in brine.", 0.3f, 180f, 30f, 0.7f, 0f, false, false, false, false, 3, 9f);
            Food(d, "mre", "MRE", "Military ration pack: complete, dense and nearly immortal.", 0.6f, 900f, 90f, 1f, 0f, false, false, false, false, 2, 30f);
            Food(d, "bread", "Bread Loaf", "Soft white bread. It will not stay fresh for long.", 0.5f, 250f, 30f, 0.5f, 48f, false, false, false, false, 1, 4f);
            Food(d, "chips", "Bag of Chips", "Salty and loud to open.", 0.15f, 300f, 10f, 0.2f, 240f, false, false, false, false, 2, 3f);
            Food(d, "chocolate", "Chocolate Bar", "Sugar and comfort in a wrapper.", 0.12f, 450f, 5f, 0.2f, 0f, false, false, false, false, 3, 3f);
            Food(d, "cereal", "Cereal Box", "Dry cereal; edible without milk.", 0.4f, 350f, 10f, 0.5f, 168f, false, false, false, false, 1, 4f);
            Food(d, "apple", "Apple", "Fresh fruit. Good hydration and vitamins.", 0.2f, 90f, 70f, 0.5f, 96f, false, false, false, false, 2, 1f);
            Food(d, "berries", "Wild Berries", "Foraged berries. Small but useful.", 0.1f, 55f, 30f, 0.4f, 36f, false, false, false, false, 5, 1f);
            Food(d, "raw_meat", "Raw Meat", "Uncooked meat. Cooking destroys most of the risk.", 0.6f, 260f, 20f, 0.9f, 24f, false, true, false, true, 1, 4f);
            Food(d, "cooked_meat", "Cooked Meat", "Properly cooked meat. Safe and nourishing.", 0.5f, 380f, 20f, 1f, 72f, false, false, false, false, 1, 10f);
            Food(d, "fish_raw", "Raw Fish", "Fresh catch. Needs cooking.", 0.5f, 160f, 30f, 0.8f, 12f, false, true, false, true, 1, 4f);
            Food(d, "fish_cooked", "Cooked Fish", "Cooked fish; rich protein.", 0.45f, 280f, 30f, 1f, 36f, false, false, false, false, 1, 10f);
            Food(d, "soup_hot", "Hot Soup", "A hot meal made from canned soup and clean water.", 0.5f, 320f, 200f, 0.9f, 48f, false, false, false, false, 1, 12f);
            Food(d, "water_bottle", "Bottled Water", "Sealed clean water.", 0.5f, 0f, 80f, 0f, 0f, true, false, false, false, 1, 4f);
            Food(d, "clean_water", "Clean Water", "Boiled or purified water in a bottle.", 0.5f, 0f, 75f, 0f, 0f, true, false, false, false, 1, 4f);
            Food(d, "dirty_water", "Dirty Water", "Untreated water. Drinking it may cause severe sickness.", 0.5f, 0f, 60f, 0f, 0f, true, false, true, true, 1, 1f);
            Food(d, "soda", "Soda Can", "Sweet, fizzy and caffeinated.", 0.35f, 140f, 55f, 0.1f, 0f, true, false, false, false, 2, 3f);
            Food(d, "milk", "Milk Carton", "Perishable milk. Drink before it turns.", 0.5f, 150f, 60f, 0.7f, 36f, true, false, false, false, 1, 2f);
            Material(d, "empty_bottle", "Empty Bottle", "A clean plastic bottle for carrying water.", 0.1f, 1f, 5);
            Material(d, "cooking_oil", "Cooking Oil", "Useful for cooking and improvised fire.", 0.5f, 4f, 2);

            // ---------------- Medical ----------------
            MedicalItem(d, "bandage", "Bandage", "Stops light bleeding and protects a wound.", 0.05f, 6f, MedicalEffect.Bandage, 0.55f, 5);
            MedicalItem(d, "gauze", "Gauze", "Clean dressing for larger wounds.", 0.05f, 4f, MedicalEffect.Bandage, 0.40f, 5);
            MedicalItem(d, "rag_bandage", "Improvised Bandage", "Boiled cloth strips. Better than nothing.", 0.05f, 1f, MedicalEffect.Bandage, 0.35f, 5);
            MedicalItem(d, "disinfectant", "Disinfectant", "Kills bacteria in a wound.", 0.25f, 8f, MedicalEffect.Disinfect, 0.8f, 2);
            MedicalItem(d, "painkillers", "Painkillers", "Reduces pain for several hours.", 0.05f, 7f, MedicalEffect.Painkiller, 6f, 4);
            MedicalItem(d, "antibiotics", "Antibiotics", "Treats wound infections. Does not cure the zombie virus.", 0.05f, 22f, MedicalEffect.Antibiotic, 1f, 3);
            MedicalItem(d, "splint", "Splint", "Stabilises a fracture or sprain.", 0.25f, 9f, MedicalEffect.Splint, 0.9f, 2);
            MedicalItem(d, "suture_kit", "Suture Kit", "Needle and thread for deep wounds.", 0.1f, 18f, MedicalEffect.Suture, 0.8f, 2);
            MedicalItem(d, "first_aid_kit", "First Aid Kit", "A compact kit for serious trauma.", 0.7f, 35f, MedicalEffect.Heal, 0.8f, 1);
            MedicalItem(d, "vitamins", "Vitamins", "Supports recovery and general health.", 0.05f, 6f, MedicalEffect.Vitamins, 0.3f, 4);
            MedicalItem(d, "herbs", "Medicinal Herbs", "Foraged herbs. Mild disinfectant and calmer.", 0.05f, 2f, MedicalEffect.Disinfect, 0.35f, 5);
            MedicalItem(d, "purification_tablets", "Purification Tablets", "A few tablets purify one bottle of dirty water.", 0.03f, 8f, MedicalEffect.Purify, 1f, 4);

            // ---------------- Melee weapons ----------------
            Melee(d, "kitchen_knife", "Kitchen Knife", "Sharp, quick and fragile in a real fight.", 0.25f, 15f, 1.2f, 2.1f, 4f, 0.90f, 0.08f, 2f, 45f, 5f, "knife");
            Melee(d, "baseball_bat", "Baseball Bat", "Reliable blunt force with good reach.", 1.0f, 30f, 1.6f, 1.1f, 10f, 0.83f, 0.42f, 4f, 140f, 10f, "blunt");
            Melee(d, "hammer", "Claw Hammer", "A tool first, a weapon second.", 0.8f, 28f, 1.35f, 0.95f, 12f, 0.80f, 0.38f, 4f, 150f, 9f, "hammer", "blunt");
            Melee(d, "axe", "Fire Axe", "Heavy and decisive; exhausting to swing.", 2.3f, 55f, 1.45f, 0.72f, 18f, 0.74f, 0.68f, 5f, 180f, 16f, "axe", "blunt");
            Melee(d, "screwdriver", "Screwdriver", "A precise tool and desperate weapon.", 0.2f, 12f, 1.1f, 2.0f, 4f, 0.86f, 0.06f, 2f, 80f, 4f, "screwdriver");
            Melee(d, "metal_pipe", "Metal Pipe", "Rusty, heavy and easy to find.", 1.6f, 26f, 1.55f, 1.05f, 9f, 0.81f, 0.35f, 5f, 160f, 5f, "blunt");
            Melee(d, "crowbar", "Crowbar", "Prying tool that doubles as a solid club.", 1.2f, 34f, 1.5f, 0.95f, 11f, 0.81f, 0.45f, 4f, 220f, 8f, "crowbar", "blunt");
            Melee(d, "machete", "Machete", "Brutal cutting power for the prepared.", 0.9f, 42f, 1.35f, 1.35f, 9f, 0.85f, 0.20f, 3f, 150f, 22f, "knife");
            Melee(d, "spear", "Improvised Spear", "Keeps teeth at a distance.", 1.4f, 38f, 2.1f, 1.0f, 10f, 0.80f, 0.30f, 3f, 70f, 10f, "spear");
            Melee(d, "nail_bat", "Nail Bat", "Baseball bat wrapped with nails and wire.", 1.25f, 40f, 1.6f, 1.05f, 11f, 0.80f, 0.52f, 5f, 130f, 16f, "blunt");
            Melee(d, "torch", "Makeshift Torch", "A burning brand; light and fear in the dark.", 0.6f, 8f, 1.2f, 1.2f, 4f, 0.78f, 0.10f, 2f, 60f, 5f, "fire_source");
            ItemDefinition torch = ItemDatabase.GetInternal(d, "torch");
            if (torch != null) torch.LightRadius = 5.5f; // replaced below

            // ---------------- Firearms and ammunition ----------------
            Firearm(d, "pistol", "9mm Pistol", "Compact semi-automatic sidearm.", 0.9f, 34f, 9f, 3.2f, 1.6f, 26f, 12, "ammo_9mm", 140f, 45f);
            Firearm(d, "revolver", "Revolver", "Six heavy rounds with a sharp report.", 1.0f, 46f, 10f, 2.4f, 2.4f, 30f, 6, "ammo_357", 180f, 42f);
            Firearm(d, "shotgun", "Pump Shotgun", "Devastating up close, loud everywhere.", 3.2f, 17f, 5.5f, 11f, 2.8f, 34f, 5, "ammo_shells", 170f, 65f, 7, 1.5f);
            Firearm(d, "rifle", "Hunting Rifle", "Long range, slow follow-up.", 3.6f, 68f, 15f, 1.4f, 2.6f, 36f, 5, "ammo_762", 190f, 80f, 1, 2.4f);
            Firearm(d, "carbine", "5.56 Carbine", "Balanced semi-automatic rifle.", 3.0f, 42f, 12f, 2.2f, 2.2f, 30f, 15, "ammo_556", 180f, 95f, 1, 2.2f);
            Firearm(d, "smg", "9mm Submachine Gun", "High rate of fire; terrible noise discipline.", 2.8f, 24f, 8f, 6.5f, 2.0f, 28f, 30, "ammo_9mm", 160f, 85f, 1, 1.8f);

            ItemDefinition a9 = Base("ammo_9mm", "9mm Rounds", "Pistol and SMG ammunition.", ItemCategory.Ammo, 0.012f, 1f, 30); Add(d, a9);
            ItemDefinition a357 = Base("ammo_357", ".357 Rounds", "Revolver ammunition.", ItemCategory.Ammo, 0.02f, 2f, 24); Add(d, a357);
            ItemDefinition ash = Base("ammo_shells", "Shotgun Shells", "Buckshot shells.", ItemCategory.Ammo, 0.04f, 3f, 20); Add(d, ash);
            ItemDefinition a762 = Base("ammo_762", "7.62 Rounds", "Rifle ammunition.", ItemCategory.Ammo, 0.025f, 3f, 20); Add(d, a762);
            ItemDefinition a556 = Base("ammo_556", "5.56 Rounds", "Carbine ammunition.", ItemCategory.Ammo, 0.02f, 3f, 30); Add(d, a556);

            // ---------------- Tools ----------------
            Tool(d, "saw", "Hand Saw", "Cuts planks and salvage.", 0.7f, 8f, 140f, "saw");
            Tool(d, "wrench", "Wrench", "Turns bolts and repairs machinery.", 0.8f, 8f, 180f, "wrench");
            Tool(d, "cooking_pot", "Cooking Pot", "Boils water and cooks meals.", 0.9f, 7f, 120f, "cooking_pot");
            Tool(d, "flashlight", "Flashlight", "Cuts through the night and reveals secrets.", 0.3f, 8f, 100f, "flashlight");
            ItemDefinition flash = GetInternal(d, "flashlight"); if (flash != null) { flash.LightRadius = 8.5f; flash.Category = ItemCategory.Electronic; }
            Tool(d, "lighter", "Lighter", "Lights fires and torches.", 0.05f, 2f, 100f, "fire_source");
            Tool(d, "fishing_rod", "Fishing Rod", "For slow, quiet calories at the water's edge.", 0.8f, 9f, 90f, "fishing_rod");
            Tool(d, "shovel", "Shovel", "Digs, farms and buries the dead.", 1.8f, 7f, 160f, "shovel");
            Tool(d, "sewing_kit", "Sewing Kit", "Needle, thread and scissors for repairs.", 0.2f, 6f, 100f, "sewing_kit");

            // ---------------- Materials and fuel ----------------
            Material(d, "planks", "Wooden Planks", "Sawn timber for barricades and furniture.", 0.8f, 2f, 20);
            Material(d, "nails", "Nails", "Fasteners for barricades and traps.", 0.02f, 1f, 50);
            Material(d, "metal_parts", "Metal Parts", "Scrap brackets, plates and gears.", 0.4f, 4f, 20);
            Material(d, "duct_tape", "Duct Tape", "Holds improvised gear together.", 0.1f, 4f, 10);
            Material(d, "rope", "Rope", "Strong cordage for traps and tools.", 0.3f, 3f, 10);
            Material(d, "cloth", "Cloth", "Clean fabric strips for bandages and repairs.", 0.08f, 1f, 20);
            Material(d, "leather", "Leather Scraps", "Tough hide for protective gear.", 0.15f, 3f, 10);
            Material(d, "scrap_metal", "Scrap Metal", "Dented panels and broken frames.", 0.6f, 1f, 20);
            Material(d, "electronics", "Electronic Parts", "Circuit boards, capacitors and fuses.", 0.15f, 6f, 10);
            Material(d, "wire", "Copper Wire", "Salvaged electrical wire.", 0.08f, 2f, 20);
            ItemDefinition battery = Base("battery", "Battery", "A small general-purpose cell.", ItemCategory.Electronic, 0.05f, 3f, 8); Add(d, battery);
            Material(d, "fuel_can", "Fuel Can", "A red can holding fuel for vehicles or generators.", 2.0f, 15f, 2, 8f);
            Material(d, "engine_part", "Engine Part", "Carburettor, belt or pump salvaged from a wreck.", 1.2f, 18f, 3);
            Material(d, "tire", "Tyre", "A spare tyre in usable condition.", 9f, 14f, 2);
            Material(d, "car_battery", "Car Battery", "Heavy 12V battery for starting engines.", 8f, 20f, 2);
            Material(d, "matches", "Matches", "A box of windproof matches.", 0.03f, 2f, 5);
            Material(d, "tarp", "Tarpaulin", "Waterproof sheet for rain collection and roofs.", 0.8f, 5f, 5);
            Material(d, "seeds", "Seeds Packet", "Vegetable seeds; plant them in tilled soil.", 0.05f, 2f, 10);
            Material(d, "thread", "Thread Spool", "Strong thread for crafting and suturing.", 0.03f, 2f, 10);
            Material(d, "soap", "Bar of Soap", "Washing improves hygiene and morale.", 0.1f, 2f, 5);
            Material(d, "fertilizer", "Fertiliser", "Boosts crop growth when tilled into soil.", 0.5f, 3f, 5);
            ItemDefinition trap = Base("spike_trap", "Spike Trap", "A nail-studded board ready to be placed as a trap.", ItemCategory.Material, 3.0f, 12f, 1); Add(d, trap);

            // ---------------- Clothing and equipment ----------------
            Clothing(d, "tshirt", "T-Shirt", "Light cotton shirt.", EquipmentSlot.Body, 0.2f, 2f, 0.15f, 0.05f, 0f);
            Clothing(d, "jacket", "Work Jacket", "Warm, sturdy and reasonably waterproof.", EquipmentSlot.Body, 0.8f, 8f, 0.65f, 0.45f, 0.08f);
            Clothing(d, "raincoat", "Raincoat", "Keeps most rain off the body.", EquipmentSlot.Body, 0.6f, 10f, 0.35f, 0.90f, 0.03f);
            Clothing(d, "jeans", "Jeans", "Tough everyday trousers.", EquipmentSlot.Body, 0.6f, 5f, 0.35f, 0.15f, 0.05f);
            Clothing(d, "boots", "Work Boots", "Protect feet and ankles.", EquipmentSlot.Feet, 0.9f, 8f, 0.4f, 0.55f, 0.15f);
            Clothing(d, "sneakers", "Sneakers", "Light shoes; quiet and quick.", EquipmentSlot.Feet, 0.5f, 4f, 0.2f, 0.15f, 0.03f);
            Clothing(d, "backpack", "Backpack", "Adds 9 kg of carrying capacity.", EquipmentSlot.Bag, 0.7f, 10f, 0.05f, 0.1f, 0f, 9f);
            Clothing(d, "large_backpack", "Hiking Pack", "Large pack adding 16 kg of capacity.", EquipmentSlot.Bag, 1.2f, 22f, 0.1f, 0.2f, 0f, 16f);
            Clothing(d, "vest", "Padded Vest", "Light protection for the torso.", EquipmentSlot.Body, 1.0f, 14f, 0.3f, 0.1f, 0.25f);
            Clothing(d, "tactical_vest", "Tactical Vest", "Serious torso protection with pouches.", EquipmentSlot.Body, 2.0f, 40f, 0.25f, 0.2f, 0.5f);
            Clothing(d, "helmet", "Helmet", "Protects the head from impacts.", EquipmentSlot.Head, 0.6f, 18f, 0.15f, 0.3f, 0.3f);

            // ---------------- Books, electronics and special items ----------------
            ItemDefinition novel = Base("book_novel", "Dog-eared Novel", "A distraction from the end of the world.", ItemCategory.Book, 0.4f, 2f); novel.BookStressRelief = 22f; Add(d, novel);
            ItemDefinition medBook = Base("book_medicine", "First Aid Handbook", "Practical trauma care. Reading builds First Aid.", ItemCategory.Book, 0.5f, 14f); medBook.BookSkill = SkillType.FirstAid; medBook.BookXp = 120f; Add(d, medBook);
            ItemDefinition repairBook = Base("book_repair", "Vehicle Repair Manual", "Diagrams for engines and electrics.", ItemCategory.Book, 0.6f, 16f); repairBook.BookSkill = SkillType.Mechanics; repairBook.BookXp = 110f; Add(d, repairBook);
            ItemDefinition cookBook = Base("book_cooking", "Home Cooking Almanac", "Recipes, preservation and boiling times.", ItemCategory.Book, 0.5f, 10f); cookBook.BookSkill = SkillType.Cooking; cookBook.BookXp = 100f; Add(d, cookBook);
            ItemDefinition radio = Base("battery_radio", "Battery Radio", "Picks up emergency broadcasts and weather forecasts.", ItemCategory.Electronic, 0.8f, 22f); Add(d, radio);
            ItemDefinition walkie = Base("walkie_talkie", "Walkie-Talkie", "Short-range voice contact with other survivors.", ItemCategory.Electronic, 0.3f, 20f); Add(d, walkie);
            ItemDefinition mapItem = Base("city_map", "City Map", "A folded map marking major districts.", ItemCategory.Special, 0.1f, 6f); Add(d, mapItem);
            ItemDefinition handcuffs = Base("handcuffs", "Handcuffs", "Police steel, useful as improvised restraint or scrap.", ItemCategory.Special, 0.3f, 4f); Add(d, handcuffs);
            ItemDefinition fuelPump = Base("fuel_pump_part", "Fuel Pump", "A salvageable pump for vehicles or generators.", ItemCategory.Mechanical, 1.0f, 14f, 3); Add(d, fuelPump);

            return d;
        }

        /// <summary>
        /// Gets the internal using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="id">The id</param>
        /// <returns>The item definition</returns>
        private static ItemDefinition GetInternal(Dictionary<string, ItemDefinition> d, string id)
        {
            return d.TryGetValue(id, out ItemDefinition value) ? value : null;
        }
    }
}
