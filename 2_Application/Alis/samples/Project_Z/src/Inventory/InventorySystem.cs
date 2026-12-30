// --------------------------------------------------------------------------
//  File:InventorySystem.cs
//  Alis: PROJECT Z - inventory, weight capacity, containers, transferring and equipping
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The inventory system class
    /// </summary>
    public static class InventorySystem
    {
        /// <summary>
        /// The max overburden multiplier
        /// </summary>
        public const float MaxOverburdenMultiplier = 1.6f;

        /// <summary>
        /// Stacks the weight using the specified stack
        /// </summary>
        /// <param name="stack">The stack</param>
        /// <returns>The float</returns>
        public static float StackWeight(ItemStack stack)
        {
            if (stack == null) return 0f;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            return def == null ? 0f : def.Weight * Math.Max(0, stack.Quantity);
        }

        /// <summary>
        /// Inventories the weight using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <returns>The total</returns>
        public static float InventoryWeight(Inventory inv)
        {
            if (inv == null) return 0f;
            float total = 0f;
            for (int i = 0; i < inv.Items.Count; i++) total += StackWeight(inv.Items[i]);
            return total;
        }

        /// <summary>
        /// Equipments the weight using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The total</returns>
        public static float EquipmentWeight(CharacterState c)
        {
            if (c == null || c.Equipment == null) return 0f;
            float total = 0f;
            foreach (ItemStack stack in c.Equipment.All()) total += StackWeight(stack);
            return total;
        }

        /// <summary>
        /// Totals the weight using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float TotalWeight(CharacterState c) => InventoryWeight(c?.Inventory) + EquipmentWeight(c);

        /// <summary>
        /// Capacities the kg using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float CapacityKg(CharacterState c)
        {
            if (c == null) return 7f;
            float baseCapacity = 7f;
            if (c.Skills != null)
            {
                baseCapacity += c.Skills.Level(SkillType.Strength) * 0.45f;
                baseCapacity += c.Skills.Level(SkillType.Endurance) * 0.2f;
            }
            if (c.HasTrait(TraitType.Organized)) baseCapacity += 2f;
            ItemStack bag = c.Equipment?.Bag;
            if (bag != null)
            {
                ItemDefinition def = ItemDatabase.Get(bag.ItemId);
                if (def != null) baseCapacity += def.BagCapacityKg;
            }
            if (c.HasTrait(TraitType.Strong)) baseCapacity *= 1.20f;
            if (c.HasTrait(TraitType.Weak)) baseCapacity *= 0.80f;
            return Math.Max(3f, baseCapacity);
        }

        /// <summary>
        /// Overburdens the ratio using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float OverburdenRatio(CharacterState c)
        {
            float capacity = Math.Max(0.1f, CapacityKg(c));
            return TotalWeight(c) / capacity;
        }

        /// <summary>
        /// Ises the overburdened using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool IsOverburdened(CharacterState c) => OverburdenRatio(c) > 1.0f;

        /// <summary>
        /// Carries the penalty using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float CarryPenalty(CharacterState c)
        {
            float ratio = OverburdenRatio(c);
            if (ratio <= 1f) return 0f;
            return Math.Min(0.75f, (ratio - 1f) * 0.55f);
        }

        /// <summary>
        /// Maxes the carry kg using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float MaxCarryKg(CharacterState c) => CapacityKg(c) * MaxOverburdenMultiplier;

        /// <summary>
        /// Cans the carry using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="additionalWeight">The additional weight</param>
        /// <returns>The bool</returns>
        public static bool CanCarry(CharacterState c, float additionalWeight)
        {
            if (c == null) return false;
            return TotalWeight(c) + Math.Max(0f, additionalWeight) <= MaxCarryKg(c) + 0.0001f;
        }

        /// <summary>
        /// Counts the item using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The int</returns>
        public static int CountItem(Inventory inv, string itemId)
        {
            if (inv == null) return 0;
            return CountItem(inv.Items, itemId);
        }

        /// <summary>
        /// Counts the item using the specified items
        /// </summary>
        /// <param name="items">The items</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The count</returns>
        public static int CountItem(List<ItemStack> items, string itemId)
        {
            if (items == null || string.IsNullOrEmpty(itemId)) return 0;
            int count = 0;
            for (int i = 0; i < items.Count; i++) if (items[i].ItemId == itemId) count += items[i].Quantity;
            return count;
        }

        /// <summary>
        /// Counts the item using the specified container
        /// </summary>
        /// <param name="container">The container</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The int</returns>
        public static int CountItem(WorldContainer container, string itemId) => container == null ? 0 : CountItem(container.Items, itemId);

        /// <summary>
        /// Counts the item using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="itemId">The item id</param>
        /// <returns>The int</returns>
        public static int CountItem(CharacterState c, string itemId) => CountItem(c?.Inventory, itemId);

        /// <summary>
        /// Hases the item using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The bool</returns>
        public static bool HasItem(CharacterState c, string itemId, int quantity = 1) => CountItem(c, itemId) >= quantity;

        /// <summary>
        /// Finds the stacks using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The result</returns>
        public static List<ItemStack> FindStacks(Inventory inv, string itemId)
        {
            List<ItemStack> result = new List<ItemStack>();
            if (inv == null) return result;
            for (int i = 0; i < inv.Items.Count; i++) if (inv.Items[i].ItemId == itemId) result.Add(inv.Items[i]);
            return result;
        }

        /// <summary>
        /// Makes the stack using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="condition">The condition</param>
        /// <param name="freshness">The freshness</param>
        /// <returns>The stack</returns>
        public static ItemStack MakeStack(string itemId, int quantity = 1, float condition = 1f, float freshness = 1f)
        {
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null) return null;
            ItemStack stack = new ItemStack(itemId, quantity, condition)
            {
                Freshness = Math.Max(0f, Math.Min(1f, freshness))
            };
            if (def.IsPerishable)
            {
                stack.SpoilHoursRemaining = def.SpoilHours * stack.Freshness;
            }
            else stack.SpoilHoursRemaining = -1f;
            return stack;
        }

        /// <summary>Adds items to an inventory without weight checks (containers, rewards, direct initialization).</summary>
        public static int AddItems(Inventory inv, string itemId, int quantity, float condition = 1f, float freshness = 1f)
        {
            if (inv == null) return 0;
            return AddItems(inv.Items, itemId, quantity, condition, freshness);
        }

        /// <summary>
        /// Adds the items using the specified items
        /// </summary>
        /// <param name="items">The items</param>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="condition">The condition</param>
        /// <param name="freshness">The freshness</param>
        /// <returns>The int</returns>
        public static int AddItems(List<ItemStack> items, string itemId, int quantity, float condition = 1f, float freshness = 1f)
        {
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (items == null || def == null || quantity <= 0) return 0;
            int remaining = quantity;
            if (def.MaxStack > 1)
            {
                for (int i = 0; i < items.Count && remaining > 0; i++)
                {
                    ItemStack stack = items[i];
                    if (stack.ItemId != itemId || stack.Quantity >= def.MaxStack) continue;
                    int move = Math.Min(remaining, def.MaxStack - stack.Quantity);
                    stack.Quantity += move;
                    remaining -= move;
                }
            }
            while (remaining > 0)
            {
                int take = Math.Min(remaining, Math.Max(1, def.MaxStack));
                ItemStack stack = MakeStack(itemId, take, condition, freshness);
                if (stack == null) break;
                items.Add(stack);
                remaining -= take;
            }
            return quantity - remaining;
        }

        /// <summary>Adds items to a character inventory only when the total stack fits under the hard carry cap (160% of capacity).</summary>
        public static int AddToCharacter(CharacterState c, string itemId, int quantity, float condition = 1f, float freshness = 1f)
        {
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (c == null || def == null || quantity <= 0) return 0;
            float weight = def.Weight * quantity;
            if (!CanCarry(c, weight))
            {
                // Fit as many whole items as possible instead of refusing everything.
                float room = Math.Max(0f, MaxCarryKg(c) - TotalWeight(c));
                quantity = Math.Min(quantity, def.Weight <= 0.0001f ? quantity : (int)Math.Floor(room / def.Weight));
                if (quantity <= 0) return 0;
            }
            return AddItems(c.Inventory, itemId, quantity, condition, freshness);
        }

        /// <summary>
        /// Removes the item using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The removed</returns>
        public static int RemoveItem(Inventory inv, string itemId, int quantity)
        {
            if (inv == null || string.IsNullOrEmpty(itemId) || quantity <= 0) return 0;
            int removed = 0;
            for (int i = inv.Items.Count - 1; i >= 0 && removed < quantity; i--)
            {
                ItemStack stack = inv.Items[i];
                if (stack.ItemId != itemId) continue;
                int take = Math.Min(quantity - removed, stack.Quantity);
                stack.Quantity -= take;
                removed += take;
                if (stack.Quantity <= 0) inv.Items.RemoveAt(i);
            }
            return removed;
        }

        /// <summary>
        /// Consumes the item using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The bool</returns>
        public static bool ConsumeItem(CharacterState c, string itemId, int quantity = 1)
        {
            if (c == null || !HasItem(c, itemId, quantity)) return false;
            return RemoveItem(c.Inventory, itemId, quantity) == quantity;
        }

        /// <summary>
        /// Takes the one stack using the specified inv
        /// </summary>
        /// <param name="inv">The inv</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The item stack</returns>
        public static ItemStack TakeOneStack(Inventory inv, string itemId)
        {
            if (inv == null) return null;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                if (inv.Items[i].ItemId != itemId) continue;
                ItemStack stack = inv.Items[i];
                inv.Items.RemoveAt(i);
                return stack;
            }
            return null;
        }

        /// <summary>Moves up to quantity between stack lists with an optional destination weight limit. Preserves stack metadata.</summary>
        public static int TransferToList(List<ItemStack> source, List<ItemStack> destination, ItemStack sourceStack, int quantity, float destinationCapacityKg = -1f)
        {
            if (source == null || destination == null || sourceStack == null || quantity <= 0) return 0;
            quantity = Math.Min(quantity, sourceStack.Quantity);
            ItemDefinition def = ItemDatabase.Get(sourceStack.ItemId);
            if (def == null) return 0;
            if (destinationCapacityKg >= 0f)
            {
                float current = 0f;
                for (int i = 0; i < destination.Count; i++) current += StackWeight(destination[i]);
                float room = destinationCapacityKg - current;
                if (def.Weight > 0.0001f) quantity = Math.Min(quantity, (int)Math.Floor(Math.Max(0f, room) / def.Weight));
                if (quantity <= 0) return 0;
            }
            int moved = AddStackCopy(destination, sourceStack, quantity);
            if (moved > 0)
            {
                sourceStack.Quantity -= moved;
                if (sourceStack.Quantity <= 0) source.Remove(sourceStack);
            }
            return moved;
        }

        /// <summary>
        /// Transfers the to inventory using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="destinationCapacityKg">The destination capacity kg</param>
        /// <returns>The int</returns>
        public static int TransferToInventory(Inventory source, Inventory destination, ItemStack sourceStack, int quantity, float destinationCapacityKg = -1f)
        {
            if (source == null || destination == null) return 0;
            return TransferToList(source.Items, destination.Items, sourceStack, quantity, destinationCapacityKg);
        }

        /// <summary>
        /// Transfers the to inventory using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="destinationCapacityKg">The destination capacity kg</param>
        /// <returns>The int</returns>
        public static int TransferToInventory(Inventory source, List<ItemStack> destination, ItemStack sourceStack, int quantity, float destinationCapacityKg = -1f)
        {
            if (source == null) return 0;
            return TransferToList(source.Items, destination, sourceStack, quantity, destinationCapacityKg);
        }

        /// <summary>
        /// Transfers the to inventory using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="destinationCapacityKg">The destination capacity kg</param>
        /// <returns>The int</returns>
        public static int TransferToInventory(List<ItemStack> source, Inventory destination, ItemStack sourceStack, int quantity, float destinationCapacityKg = -1f)
        {
            if (destination == null) return 0;
            return TransferToList(source, destination.Items, sourceStack, quantity, destinationCapacityKg);
        }

        /// <summary>
        /// Transfers the to inventory using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="destinationCapacityKg">The destination capacity kg</param>
        /// <returns>The int</returns>
        public static int TransferToInventory(List<ItemStack> source, List<ItemStack> destination, ItemStack sourceStack, int quantity, float destinationCapacityKg = -1f)
        {
            return TransferToList(source, destination, sourceStack, quantity, destinationCapacityKg);
        }

        /// <summary>
        /// Adds the stack copy using the specified destination
        /// </summary>
        /// <param name="destination">The destination</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        private static int AddStackCopy(List<ItemStack> destination, ItemStack sourceStack, int quantity)
        {
            ItemDefinition def = ItemDatabase.Get(sourceStack.ItemId);
            if (def == null) return 0;
            int remaining = quantity;
            if (def.MaxStack > 1)
            {
                for (int i = 0; i < destination.Count && remaining > 0; i++)
                {
                    ItemStack stack = destination[i];
                    if (stack.ItemId != sourceStack.ItemId || stack.Quantity >= def.MaxStack) continue;
                    int move = Math.Min(remaining, def.MaxStack - stack.Quantity);
                    stack.Quantity += move;
                    remaining -= move;
                }
            }
            while (remaining > 0)
            {
                int take = Math.Min(remaining, Math.Max(1, def.MaxStack));
                ItemStack copy = sourceStack.Clone();
                copy.Quantity = take;
                destination.Add(copy);
                remaining -= take;
            }
            return quantity - remaining;
        }

        /// <summary>
        /// Transfers the to character using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="source">The source</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferToCharacter(CharacterState character, Inventory source, ItemStack sourceStack, int quantity)
        {
            if (character == null || source == null) return 0;
            return TransferToCharacter(character, source.Items, sourceStack, quantity);
        }

        /// <summary>
        /// Transfers the to character using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="source">The source</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferToCharacter(CharacterState character, WorldContainer source, ItemStack sourceStack, int quantity)
        {
            return source == null ? 0 : TransferToCharacter(character, source.Items, sourceStack, quantity);
        }

        /// <summary>
        /// Transfers the to character using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="source">The source</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferToCharacter(CharacterState character, List<ItemStack> source, ItemStack sourceStack, int quantity)
        {
            if (character == null || source == null || sourceStack == null) return 0;
            ItemDefinition def = ItemDatabase.Get(sourceStack.ItemId);
            if (def == null) return 0;
            float room = Math.Max(0f, MaxCarryKg(character) - TotalWeight(character));
            quantity = Math.Min(quantity, sourceStack.Quantity);
            if (def.Weight > 0.0001f) quantity = Math.Min(quantity, (int)Math.Floor(room / def.Weight));
            if (quantity <= 0) return 0;
            return TransferToList(source, character.Inventory.Items, sourceStack, quantity);
        }

        /// <summary>
        /// Transfers the from character using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="container">The container</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferFromCharacter(CharacterState character, WorldContainer container, ItemStack sourceStack, int quantity)
        {
            if (character == null || container == null || sourceStack == null) return 0;
            return TransferToList(character.Inventory.Items, container.Items, sourceStack, quantity, container.CapacityKg);
        }

        /// <summary>
        /// Transfers the character to vehicle using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferCharacterToVehicle(CharacterState character, Vehicle vehicle, ItemStack sourceStack, int quantity)
        {
            if (character == null || vehicle == null || sourceStack == null) return 0;
            return TransferToList(character.Inventory.Items, vehicle.Cargo, sourceStack, quantity, vehicle.CargoCapacityKg);
        }

        /// <summary>
        /// Transfers the vehicle to character using the specified character
        /// </summary>
        /// <param name="character">The character</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="sourceStack">The source stack</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The int</returns>
        public static int TransferVehicleToCharacter(CharacterState character, Vehicle vehicle, ItemStack sourceStack, int quantity)
        {
            if (character == null || vehicle == null || sourceStack == null) return 0;
            return TransferToCharacter(character, vehicle.Cargo, sourceStack, quantity);
        }

        /// <summary>
        /// Hases the tool tag using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="tag">The tag</param>
        /// <returns>The bool</returns>
        public static bool HasToolTag(CharacterState c, string tag)
        {
            if (c == null) return false;
            if (c.Equipment != null)
            {
                foreach (ItemStack eq in c.Equipment.All())
                {
                    ItemDefinition d = eq == null ? null : ItemDatabase.Get(eq.ItemId);
                    if (d != null && d.HasToolTag(tag)) return true;
                }
            }
            if (c.Inventory != null)
            {
                for (int i = 0; i < c.Inventory.Items.Count; i++)
                {
                    ItemDefinition d = ItemDatabase.Get(c.Inventory.Items[i].ItemId);
                    if (d != null && d.HasToolTag(tag)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Hases the tool using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="tag">The tag</param>
        /// <returns>The bool</returns>
        public static bool HasTool(CharacterState c, string tag) => HasToolTag(c, tag);

        /// <summary>
        /// Slots the for using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <returns>The equipment slot</returns>
        public static EquipmentSlot? SlotFor(ItemDefinition def)
        {
            if (def == null) return null;
            if (def.IsMeleeWeapon || def.IsFirearm) return EquipmentSlot.Weapon;
            if (def.HasToolTag("equip_bag")) return EquipmentSlot.Bag;
            if (def.HasToolTag("equip_body")) return EquipmentSlot.Body;
            if (def.HasToolTag("equip_feet")) return EquipmentSlot.Feet;
            if (def.HasToolTag("equip_head")) return EquipmentSlot.Head;
            if (def.HasToolTag("flashlight") && def.LightRadius > 0f) return EquipmentSlot.Light;
            return null;
        }

        /// <summary>Equips a stack from the inventory. The previously equipped item in that slot returns to the bag.</summary>
        public static bool Equip(CharacterState c, ItemStack stack)
        {
            if (c == null || stack == null || c.Inventory == null || !c.Inventory.Items.Contains(stack)) return false;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            EquipmentSlot? slotOrNull = SlotFor(def);
            if (!slotOrNull.HasValue) return false;
            EquipmentSlot slot = slotOrNull.Value;
            ItemStack previous = c.Equipment.Get(slot);
            c.Inventory.Items.Remove(stack);
            c.Equipment.Set(slot, stack);
            if (previous != null) c.Inventory.Items.Add(previous);
            // Swapping a bag can lower or raise capacity; the final state must remain inside the hard overburden limit.
            if (TotalWeight(c) > MaxCarryKg(c) + 0.001f)
            {
                c.Equipment.Set(slot, previous);
                if (previous != null) c.Inventory.Items.Remove(previous);
                c.Inventory.Items.Add(stack);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Unequips the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public static bool Unequip(CharacterState c, EquipmentSlot slot)
        {
            if (c == null) return false;
            ItemStack stack = c.Equipment.Get(slot);
            if (stack == null) return false;
            c.Equipment.Set(slot, null);
            c.Inventory.Items.Add(stack);
            if (TotalWeight(c) > MaxCarryKg(c))
            {
                c.Inventory.Items.Remove(stack);
                c.Equipment.Set(slot, stack);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Gets the equipped weapon using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The item stack</returns>
        public static ItemStack GetEquippedWeapon(CharacterState c) => c?.Equipment?.Weapon;

        /// <summary>
        /// Gets the equipped light using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The item stack</returns>
        public static ItemStack GetEquippedLight(CharacterState c)
        {
            if (c == null) return null;
            if (c.Equipment.Light != null) return c.Equipment.Light;
            for (int i = 0; i < c.Inventory.Items.Count; i++)
                if (c.Inventory.Items[i].ItemId == "flashlight" || c.Inventory.Items[i].ItemId == "torch") return c.Inventory.Items[i];
            return null;
        }

        /// <summary>
        /// Drops the from inventory using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        public static void DropFromInventory(WorldState world, CharacterState c, string itemId, int quantity)
        {
            if (world == null || c == null || quantity <= 0) return;
            while (quantity > 0)
            {
                List<ItemStack> stacks = FindStacks(c.Inventory, itemId);
                if (stacks.Count == 0) break;
                ItemStack stack = stacks[0];
                int take = Math.Min(quantity, stack.Quantity);
                ItemStack dropped = stack.Clone();
                dropped.Quantity = take;
                stack.Quantity -= take;
                if (stack.Quantity <= 0) c.Inventory.Items.Remove(stack);
                world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X, Y = c.Y, Stack = dropped });
                quantity -= take;
            }
        }

        /// <summary>
        /// Finds the nearest ground item using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="maxDistanceTiles">The max distance tiles</param>
        /// <returns>The found</returns>
        public static GroundItem FindNearestGroundItem(WorldState world, CharacterState c, float maxDistanceTiles)
        {
            if (world == null || c == null) return null;
            float best = maxDistanceTiles * ProjectZConstants.TileSize;
            GroundItem found = null;
            for (int i = 0; i < world.GroundItems.Count; i++)
            {
                GroundItem g = world.GroundItems[i];
                float d = (float)Math.Sqrt((g.X - c.X) * (g.X - c.X) + (g.Y - c.Y) * (g.Y - c.Y));
                if (d <= best) { best = d; found = g; }
            }
            return found;
        }

        /// <summary>
        /// Picks the up ground item using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="ground">The ground</param>
        /// <returns>The bool</returns>
        public static bool PickUpGroundItem(WorldState world, CharacterState c, GroundItem ground)
        {
            if (world == null || c == null || ground == null || ground.Stack == null) return false;
            int added = AddToCharacter(c, ground.Stack.ItemId, ground.Stack.Quantity, ground.Stack.Condition, ground.Stack.Freshness);
            if (added <= 0) return false;
            ground.Stack.Quantity -= added;
            if (ground.Stack.Quantity <= 0) world.GroundItems.Remove(ground);
            world.TotalItemsLooted += added;
            return added > 0;
        }
    }
}
