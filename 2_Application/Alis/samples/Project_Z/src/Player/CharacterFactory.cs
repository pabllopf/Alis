// --------------------------------------------------------------------------
//  File:CharacterFactory.cs
//  Alis: PROJECT Z - profession, trait, equipment and starting-kit initialization for player and survivors
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The character factory class
    /// </summary>
    public static class CharacterFactory
    {
        /// <summary>
        /// Creates the name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="profession">The profession</param>
        /// <param name="traits">The traits</param>
        /// <param name="fullPlayerKit">The full player kit</param>
        /// <returns>The </returns>
        public static CharacterState Create(string name, ProfessionType profession, List<TraitType> traits, bool fullPlayerKit = true)
        {
            CharacterState c = new CharacterState
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Survivor" : name.Trim(),
                Profession = profession,
                Traits = traits != null ? new List<TraitType>(traits) : new List<TraitType>(),
                X = 0f, Y = 0f, FacingX = 0f, FacingY = 1f
            };
            c.EnsureBody();
            SurvivalSystem.Initialize(c);
            ProfessionDefinition pdef = ProfessionDatabase.Get(profession);
            if (pdef != null)
            {
                foreach (KeyValuePair<SkillType, int> kv in pdef.SkillBonuses) SkillSystem.SetLevel(c, kv.Key, kv.Value);
            }
            // Default everyday clothes and a small bag.
            EquipNew(c, "tshirt");
            EquipNew(c, "jeans");
            EquipNew(c, "sneakers");
            if (pdef != null && pdef.Type == ProfessionType.WarehouseWorker) EquipNew(c, "large_backpack");
            else EquipNew(c, "backpack");
            EquipNew(c, "flashlight");
            if (fullPlayerKit)
            {
                InventorySystem.AddItems(c.Inventory, "water_bottle", 1);
                InventorySystem.AddItems(c.Inventory, "empty_bottle", 1);
                InventorySystem.AddItems(c.Inventory, "canned_beans", 1);
                InventorySystem.AddItems(c.Inventory, "bandage", 1);
                InventorySystem.AddItems(c.Inventory, "battery_radio", 1);
                InventorySystem.AddItems(c.Inventory, "walkie_talkie", 1);
            }
            else
            {
                InventorySystem.AddItems(c.Inventory, "empty_bottle", 1);
                InventorySystem.AddItems(c.Inventory, "canned_beans", 1);
                InventorySystem.AddItems(c.Inventory, "bandage", 1);
            }
            if (pdef != null)
            {
                foreach (KeyValuePair<string, int> kv in pdef.StartingItems)
                {
                    if (kv.Key == "large_backpack") continue; // already equipped above for Warehouse Worker
                    ItemDefinition def = ItemDatabase.Get(kv.Key);
                    if (def == null) continue;
                    EquipmentSlot? slot = InventorySystem.SlotFor(def);
                    if (slot.HasValue && slot.Value != EquipmentSlot.Light)
                    {
                        ItemStack old = c.Equipment.Get(slot.Value);
                        if (old != null) c.Inventory.Items.Add(old);
                        c.Equipment.Set(slot.Value, InventorySystem.MakeStack(kv.Key, 1));
                    }
                    else InventorySystem.AddItems(c.Inventory, kv.Key, kv.Value);
                }
            }
            c.Survival.Stamina = SurvivalSystem.MaxStamina(c);
            return c;
        }

        /// <summary>
        /// Equips the new using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="itemId">The item id</param>
        private static void EquipNew(CharacterState c, string itemId)
        {
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null) return;
            EquipmentSlot? slot = InventorySystem.SlotFor(def);
            if (!slot.HasValue) { InventorySystem.AddItems(c.Inventory, itemId, 1); return; }
            ItemStack stack = InventorySystem.MakeStack(itemId, 1);
            c.Equipment.Set(slot.Value, stack);
        }
    }
}
