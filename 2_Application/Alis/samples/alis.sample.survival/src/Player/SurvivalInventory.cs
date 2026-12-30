// --------------------------------------------------------------------------
//  File:SurvivalInventory.cs
//  Alis: WILDERNESS - The Last Survivor - inventory slots, stacking, tools and spoilage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>One inventory/hotbar/chest slot.</summary>
    public sealed class InventorySlot
    {
        /// <summary>Gets or sets item id, or empty when unused.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets stack count.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets remaining tool/armor durability.</summary>
        public float Durability { get; set; }

        /// <summary>Gets or sets stored water charges for water containers.</summary>
        public int Charges { get; set; }

        /// <summary>Gets or sets food age in seconds.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets whether container water is contaminated.</summary>
        public bool Contaminated { get; set; }

        /// <summary>Gets whether the slot is empty.</summary>
        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Count <= 0;

        /// <summary>Gets the item definition, or null.</summary>
        public ItemDef Def => ItemDatabase.Get(ItemId);

        /// <summary>Clears the slot.</summary>
        public void Clear()
        {
            ItemId = string.Empty;
            Count = 0;
            Durability = 0f;
            Charges = 0;
            Age = 0f;
            Contaminated = false;
        }

        /// <summary>Copies slot values into this slot.</summary>
        /// <param name="other">Source slot.</param>
        public void CopyFrom(InventorySlot other)
        {
            if (other == null)
            {
                Clear();
                return;
            }

            ItemId = other.ItemId;
            Count = other.Count;
            Durability = other.Durability;
            Charges = other.Charges;
            Age = other.Age;
            Contaminated = other.Contaminated;
        }

        /// <summary>Creates a detached copy of the slot.</summary>
        /// <returns>Slot copy.</returns>
        public InventorySlot Clone()
        {
            return new InventorySlot
            {
                ItemId = ItemId,
                Count = Count,
                Durability = Durability,
                Charges = Charges,
                Age = Age,
                Contaminated = Contaminated
            };
        }
    }

    /// <summary>Fixed-capacity inventory with stacking, transfer, tool wear, spoilage and save helpers.</summary>
    public sealed class SurvivalInventory
    {
        /// <summary>
        /// The slots
        /// </summary>
        private readonly List<InventorySlot> _slots;

        /// <summary>Initializes an empty inventory.</summary>
        /// <param name="capacity">Number of slots.</param>
        public SurvivalInventory(int capacity = SurvivalConfig.InventorySlots)
        {
            Capacity = Math.Max(1, capacity);
            _slots = new List<InventorySlot>(Capacity);
            for (int i = 0; i < Capacity; i++)
            {
                _slots.Add(new InventorySlot());
            }
        }

        /// <summary>Gets slot capacity.</summary>
        public int Capacity { get; }

        /// <summary>Gets all slots.</summary>
        public IReadOnlyList<InventorySlot> Slots => _slots;

        /// <summary>Gets a slot by index, or null when out of range.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>Slot or null.</returns>
        public InventorySlot GetSlot(int index)
        {
            return index >= 0 && index < _slots.Count ? _slots[index] : null;
        }

        /// <summary>Returns the number of occupied slots.</summary>
        /// <returns>Used slot count.</returns>
        public int UsedSlots
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (!_slots[i].IsEmpty)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Clears every slot.</summary>
        public void Clear()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Clear();
            }
        }

        /// <summary>Counts total quantity of an item.</summary>
        /// <param name="itemId">Item id.</param>
        /// <returns>Total count.</returns>
        public int Count(string itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && string.Equals(_slots[i].ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    total += _slots[i].Count;
                }
            }

            return total;
        }

        /// <summary>Returns index of first slot containing an item, or -1.</summary>
        /// <param name="itemId">Item id.</param>
        /// <returns>Slot index or -1.</returns>
        public int FindSlot(string itemId)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsEmpty && string.Equals(_slots[i].ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Finds the first slot containing a tool of the requested kind.</summary>
        /// <param name="kind">Tool kind.</param>
        /// <returns>Slot index or -1.</returns>
        public int FindToolSlot(ToolKind kind)
        {
            int best = -1;
            int bestTier = -1;
            for (int i = 0; i < _slots.Count; i++)
            {
                InventorySlot slot = _slots[i];
                if (slot.IsEmpty)
                {
                    continue;
                }

                ItemDef def = slot.Def;
                if (def == null || def.ToolKind != kind)
                {
                    continue;
                }

                if (def.MaxDurability > 0f && slot.Durability <= 0f)
                {
                    continue;
                }

                if (kind == ToolKind.WaterContainer && slot.Charges <= 0 && !HasAnyEmptyWaterContainer(slot))
                {
                    // Empty containers still match for refilling; prefer a filled one for drinking elsewhere.
                }

                if (def.ToolTier > bestTier)
                {
                    bestTier = def.ToolTier;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Finds the best tool slot matching a harvesting requirement.</summary>
        /// <param name="requirement">Requirement.</param>
        /// <returns>Slot index or -1.</returns>
        public int FindBestHarvestTool(ToolRequirement requirement)
        {
            switch (requirement)
            {
                case ToolRequirement.Axe:
                    return FindToolSlot(ToolKind.Axe);
                case ToolRequirement.Pickaxe:
                    return FindToolSlot(ToolKind.Pickaxe);
                default:
                    return -1;
            }
        }

        /// <summary>Returns whether an item matching a requirement is present.</summary>
        /// <param name="itemId">Item id.</param>
        /// <returns>True when at least one is carried.</returns>
        public bool HasItem(string itemId)
        {
            return Count(itemId) > 0;
        }

        /// <summary>Checks whether the entire amount can be added.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Quantity.</param>
        /// <returns>True when there is enough space.</returns>
        public bool CanAdd(string itemId, int count)
        {
            ItemDef def = ItemDatabase.Get(itemId);
            if (def == null || count <= 0)
            {
                return false;
            }

            if (def.MaxStack <= 1)
            {
                int empty = 0;
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].IsEmpty)
                    {
                        empty++;
                    }
                }

                return empty >= count;
            }

            int freeExisting = 0;
            int emptySlots = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                InventorySlot slot = _slots[i];
                if (slot.IsEmpty)
                {
                    emptySlots++;
                }
                else if (string.Equals(slot.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    freeExisting += Math.Max(0, def.MaxStack - slot.Count);
                }
            }

            return freeExisting + emptySlots * def.MaxStack >= count;
        }

        /// <summary>Tries to add items, failing cleanly when there is no space.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Quantity.</param>
        /// <param name="durability">Durability override (negative = max).</param>
        /// <param name="charges">Water charges for containers.</param>
        /// <param name="contaminated">Whether container water is contaminated.</param>
        /// <returns>True when all items were added.</returns>
        public bool TryAdd(string itemId, int count, float durability = -1f, int charges = 0,
            bool contaminated = false)
        {
            ItemDef def = ItemDatabase.Get(itemId);
            if (def == null || count <= 0 || !CanAdd(itemId, count))
            {
                return false;
            }

            int remaining = count;
            if (def.MaxStack > 1)
            {
                for (int i = 0; i < _slots.Count && remaining > 0; i++)
                {
                    InventorySlot slot = _slots[i];
                    if (slot.IsEmpty || !string.Equals(slot.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    int add = Math.Min(def.MaxStack - slot.Count, remaining);
                    if (add > 0)
                    {
                        slot.Count += add;
                        remaining -= add;
                    }
                }

                for (int i = 0; i < _slots.Count && remaining > 0; i++)
                {
                    InventorySlot slot = _slots[i];
                    if (!slot.IsEmpty)
                    {
                        continue;
                    }

                    int add = Math.Min(def.MaxStack, remaining);
                    InitSlot(slot, def, add, durability, charges, contaminated);
                    remaining -= add;
                }
            }
            else
            {
                for (int i = 0; i < _slots.Count && remaining > 0; i++)
                {
                    InventorySlot slot = _slots[i];
                    if (!slot.IsEmpty)
                    {
                        continue;
                    }

                    InitSlot(slot, def, 1, durability, charges, contaminated);
                    remaining--;
                }
            }

            return remaining == 0;
        }

        /// <summary>Removes a quantity of an item from the inventory.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Quantity.</param>
        /// <returns>True when all requested items were removed.</returns>
        public bool TryRemove(string itemId, int count)
        {
            if (count <= 0)
            {
                return true;
            }

            if (Count(itemId) < count)
            {
                return false;
            }

            int remaining = count;
            for (int i = 0; i < _slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = _slots[i];
                if (slot.IsEmpty || !string.Equals(slot.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int take = Math.Min(slot.Count, remaining);
                slot.Count -= take;
                remaining -= take;
                if (slot.Count <= 0)
                {
                    slot.Clear();
                }
            }

            return true;
        }

        /// <summary>Removes a specific item instance from a slot.</summary>
        /// <param name="index">Slot index.</param>
        /// <param name="count">Quantity.</param>
        /// <returns>True if removed.</returns>
        public bool RemoveFromSlot(int index, int count = 1)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty || count <= 0 || slot.Count < count)
            {
                return false;
            }

            slot.Count -= count;
            if (slot.Count <= 0)
            {
                slot.Clear();
            }

            return true;
        }

        /// <summary>Wears durability on a tool slot; clears the item when it breaks.</summary>
        /// <param name="index">Slot index.</param>
        /// <param name="amount">Durability loss.</param>
        /// <returns>True when the tool broke.</returns>
        public bool WearDurability(int index, float amount = 1f)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty || amount <= 0f)
            {
                return false;
            }

            ItemDef def = slot.Def;
            if (def == null || def.MaxDurability <= 0f)
            {
                return false;
            }

            slot.Durability -= amount;
            if (slot.Durability <= 0f)
            {
                slot.Clear();
                return true;
            }

            return false;
        }

        /// <summary>Moves, merges or swaps items between two slots.</summary>
        /// <param name="fromIndex">Source slot.</param>
        /// <param name="toIndex">Destination slot.</param>
        /// <returns>True when the operation changed slots.</returns>
        public bool MoveOrSwap(int fromIndex, int toIndex)
        {
            if (fromIndex == toIndex)
            {
                return false;
            }

            InventorySlot from = GetSlot(fromIndex);
            InventorySlot to = GetSlot(toIndex);
            if (from == null || to == null || from.IsEmpty)
            {
                return false;
            }

            if (!to.IsEmpty && string.Equals(from.ItemId, to.ItemId, StringComparison.OrdinalIgnoreCase))
            {
                ItemDef def = from.Def;
                if (def != null && def.MaxStack > 1 && to.Count < def.MaxStack && from.Durability == 0f &&
                    to.Durability == 0f)
                {
                    int add = Math.Min(def.MaxStack - to.Count, from.Count);
                    to.Count += add;
                    from.Count -= add;
                    if (from.Count <= 0)
                    {
                        from.Clear();
                    }

                    return true;
                }
            }

            InventorySlot temp = to.Clone();
            to.CopyFrom(from);
            from.CopyFrom(temp);
            return true;
        }

        /// <summary>Splits half of a stack into the first empty slot.</summary>
        /// <param name="index">Source slot.</param>
        /// <returns>True when split happened.</returns>
        public bool SplitStack(int index)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty || slot.Count < 2)
            {
                return false;
            }

            int empty = -1;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    empty = i;
                    break;
                }
            }

            if (empty < 0)
            {
                return false;
            }

            int half = slot.Count / 2;
            InventorySlot target = _slots[empty];
            target.ItemId = slot.ItemId;
            target.Count = half;
            target.Durability = 0f;
            target.Charges = 0;
            target.Age = slot.Age;
            target.Contaminated = false;
            slot.Count -= half;
            return true;
        }

        /// <summary>Removes and returns a slot's contents for dropping.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>Detached stack, or null when empty.</returns>
        public InventorySlot TakeSlot(int index)
        {
            InventorySlot slot = GetSlot(index);
            if (slot == null || slot.IsEmpty)
            {
                return null;
            }

            InventorySlot copy = slot.Clone();
            slot.Clear();
            return copy;
        }

        /// <summary>Updates food spoilage timers and converts spoiled items.</summary>
        /// <param name="deltaTime">Simulation seconds.</param>
        /// <param name="spoilageMultiplier">Multiplier for spoil durations (1 = normal).</param>
        public void UpdateSpoilage(float deltaTime, float spoilageMultiplier = 1f)
        {
            if (deltaTime <= 0f || spoilageMultiplier <= 0f)
            {
                return;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                InventorySlot slot = _slots[i];
                if (slot.IsEmpty)
                {
                    continue;
                }

                ItemDef def = slot.Def;
                if (def == null || def.SpoilageSeconds <= 0f || string.IsNullOrEmpty(def.SpoilIntoItemId))
                {
                    continue;
                }

                slot.Age += deltaTime;
                if (slot.Age >= def.SpoilageSeconds * spoilageMultiplier)
                {
                    slot.ItemId = def.SpoilIntoItemId;
                    slot.Age = 0f;
                    slot.Durability = 0f;
                    slot.Charges = 0;
                    slot.Contaminated = false;
                }
            }
        }

        /// <summary>Replaces the contents of a slot for save loading.</summary>
        /// <param name="index">Slot index.</param>
        /// <param name="slot">Source slot.</param>
        public void LoadSlot(int index, InventorySlot slot)
        {
            InventorySlot target = GetSlot(index);
            if (target == null)
            {
                return;
            }

            target.CopyFrom(slot);
            if (!target.IsEmpty)
            {
                ItemDef def = target.Def;
                if (def != null)
                {
                    if (target.Count > def.MaxStack)
                    {
                        target.Count = def.MaxStack;
                    }

                    if (def.MaxDurability <= 0f)
                    {
                        target.Durability = 0f;
                    }
                    else if (target.Durability <= 0f)
                    {
                        target.Durability = def.MaxDurability;
                    }
                }
            }
        }

        /// <summary>
        /// Hases the any empty water container using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private static bool HasAnyEmptyWaterContainer(InventorySlot slot)
        {
            return slot != null && !slot.IsEmpty;
        }

        /// <summary>
        /// Inits the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="def">The def</param>
        /// <param name="count">The count</param>
        /// <param name="durability">The durability</param>
        /// <param name="charges">The charges</param>
        /// <param name="contaminated">The contaminated</param>
        private static void InitSlot(InventorySlot slot, ItemDef def, int count, float durability, int charges,
            bool contaminated)
        {
            slot.ItemId = def.Id;
            slot.Count = count;
            slot.Durability = def.MaxDurability <= 0f ? 0f : durability < 0f ? def.MaxDurability :
                Math.Min(def.MaxDurability, Math.Max(0f, durability));
            slot.Charges = def.WaterCapacity <= 0 ? 0 : Math.Max(0, Math.Min(def.WaterCapacity, charges));
            slot.Contaminated = def.WaterCapacity > 0 && contaminated;
            slot.Age = 0f;
        }
    }
}
