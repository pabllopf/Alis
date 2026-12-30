// --------------------------------------------------------------------------
//  File:RogueEquipment.cs
//  Alis: Rogue sample - equipment slots, rarity and item catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Sample.Rogue
{
    /// <summary>Equipment slots available to the hero.</summary>
    public enum EquipmentSlot
    {
        /// <summary>Main hand weapon.</summary>
        Weapon,

        /// <summary>Body armor.</summary>
        Armor,

        /// <summary>Trinket or ring.</summary>
        Trinket
    }

    /// <summary>Equipment rarity tiers.</summary>
    public enum EquipmentRarity
    {
        /// <summary>Common item.</summary>
        Common,

        /// <summary>Rare item.</summary>
        Rare,

        /// <summary>Epic item.</summary>
        Epic,

        /// <summary>Legendary item.</summary>
        Legendary
    }

    /// <summary>
    ///     One generated equipment item with localized name and stat bonuses.
    /// </summary>
    public sealed class RogueItem
    {
        /// <summary>Gets or sets the stable base item identifier.</summary>
        public string BaseId { get; set; } = string.Empty;

        /// <summary>Gets or sets the localization key for the base item name.</summary>
        public string NameKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the item slot.</summary>
        public EquipmentSlot Slot { get; set; }

        /// <summary>Gets or sets the item rarity.</summary>
        public EquipmentRarity Rarity { get; set; }

        /// <summary>Gets or sets the flat attack bonus.</summary>
        public int Attack { get; set; }

        /// <summary>Gets or sets the flat defense bonus.</summary>
        public int Defense { get; set; }

        /// <summary>Gets or sets the flat max health bonus.</summary>
        public int Health { get; set; }

        /// <summary>Gets or sets the flat max energy bonus.</summary>
        public int Energy { get; set; }

        /// <summary>Gets or sets the critical chance bonus in percentage points.</summary>
        public int Crit { get; set; }

        /// <summary>Gets or sets the movement speed bonus in percent.</summary>
        public int SpeedPercent { get; set; }

        /// <summary>Gets or sets the lifesteal bonus in percent.</summary>
        public int Lifesteal { get; set; }

        /// <summary>Gets the localized rarity label key.</summary>
        public string RarityKey => RogueItemCatalog.RarityKey(Rarity);

        /// <summary>Gets the localized slot key.</summary>
        public string SlotKey => RogueItemCatalog.SlotKey(Slot);

        /// <summary>Gets the localized display name with rarity, e.g. “Iron Sword (Rare)”.</summary>
        public string DisplayName => RogueLoc.T("item.display_format", RogueLoc.T(NameKey), RogueLoc.T(RarityKey));

        /// <summary>Gets the localized short stat summary.</summary>
        public string StatsText
        {
            get
            {
                List<string> parts = new List<string>();
                if (Attack != 0)
                {
                    parts.Add(RogueLoc.T("stat.attack_short") + " +" + Attack.ToString(CultureInfo.InvariantCulture));
                }

                if (Defense != 0)
                {
                    parts.Add(RogueLoc.T("stat.defense_short") + " +" + Defense.ToString(CultureInfo.InvariantCulture));
                }

                if (Health != 0)
                {
                    parts.Add(RogueLoc.T("stat.health_short") + " +" + Health.ToString(CultureInfo.InvariantCulture));
                }

                if (Energy != 0)
                {
                    parts.Add(RogueLoc.T("stat.energy_short") + " +" + Energy.ToString(CultureInfo.InvariantCulture));
                }

                if (Crit != 0)
                {
                    parts.Add(RogueLoc.T("stat.crit_short") + " +" + Crit.ToString(CultureInfo.InvariantCulture) + "%");
                }

                if (SpeedPercent != 0)
                {
                    parts.Add(RogueLoc.T("stat.speed_short") + " +" + SpeedPercent.ToString(CultureInfo.InvariantCulture) + "%");
                }

                if (Lifesteal != 0)
                {
                    parts.Add(RogueLoc.T("stat.lifesteal_short") + " +" + Lifesteal.ToString(CultureInfo.InvariantCulture) + "%");
                }

                return string.Join("  ", parts);
            }
        }

        /// <summary>Gets the gold value of the item when sold or salvaged.</summary>
        public int Value
        {
            get
            {
                int baseValue = 12 + Attack * 8 + Defense * 8 + Health * 4 + Energy / 4 + Crit * 2 + SpeedPercent * 2 + Lifesteal * 3;
                switch (Rarity)
                {
                    case EquipmentRarity.Rare:
                        return baseValue * 2;
                    case EquipmentRarity.Epic:
                        return baseValue * 3;
                    case EquipmentRarity.Legendary:
                        return baseValue * 5;
                    default:
                        return baseValue;
                }
            }
        }
    }

    /// <summary>Catalog entry defining one base item before rarity scaling.</summary>
    public sealed class RogueItemBase
    {
        /// <summary>Gets or sets the stable identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the name localization key.</summary>
        public string NameKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the equipment slot.</summary>
        public EquipmentSlot Slot { get; set; }

        /// <summary>Gets or sets the minimum floor where the base item can drop.</summary>
        public int MinFloor { get; set; } = 1;

        /// <summary>Gets or sets the base attack.</summary>
        public int Attack { get; set; }

        /// <summary>Gets or sets the base defense.</summary>
        public int Defense { get; set; }

        /// <summary>Gets or sets the base health bonus.</summary>
        public int Health { get; set; }

        /// <summary>Gets or sets the base energy bonus.</summary>
        public int Energy { get; set; }

        /// <summary>Gets or sets the base critical chance.</summary>
        public int Crit { get; set; }

        /// <summary>Gets or sets the base movement speed percent.</summary>
        public int SpeedPercent { get; set; }

        /// <summary>Gets or sets the base lifesteal percent.</summary>
        public int Lifesteal { get; set; }
    }

    /// <summary>
    ///     Deterministic catalog of base equipment and rarity-scaled item generation.
    /// </summary>
    public static class RogueItemCatalog
    {
        /// <summary>Base item definitions available to the loot generator.</summary>
        public static readonly IReadOnlyList<RogueItemBase> Bases = new[]
        {
            new RogueItemBase { Id = "rusty_dagger", NameKey = "item.rusty_dagger.name", Slot = EquipmentSlot.Weapon, MinFloor = 1, Attack = 1, Crit = 5 },
            new RogueItemBase { Id = "iron_sword", NameKey = "item.iron_sword.name", Slot = EquipmentSlot.Weapon, MinFloor = 1, Attack = 2 },
            new RogueItemBase { Id = "runed_blade", NameKey = "item.runed_blade.name", Slot = EquipmentSlot.Weapon, MinFloor = 2, Attack = 3, Crit = 3 },
            new RogueItemBase { Id = "soul_reaver", NameKey = "item.soul_reaver.name", Slot = EquipmentSlot.Weapon, MinFloor = 3, Attack = 4, Lifesteal = 5 },
            new RogueItemBase { Id = "leather_vest", NameKey = "item.leather_vest.name", Slot = EquipmentSlot.Armor, MinFloor = 1, Defense = 1, Health = 1 },
            new RogueItemBase { Id = "chain_mail", NameKey = "item.chain_mail.name", Slot = EquipmentSlot.Armor, MinFloor = 2, Defense = 2, Health = 2 },
            new RogueItemBase { Id = "warden_plate", NameKey = "item.warden_plate.name", Slot = EquipmentSlot.Armor, MinFloor = 3, Defense = 3, Health = 4 },
            new RogueItemBase { Id = "traveler_charm", NameKey = "item.traveler_charm.name", Slot = EquipmentSlot.Trinket, MinFloor = 1, SpeedPercent = 8 },
            new RogueItemBase { Id = "ruby_ring", NameKey = "item.ruby_ring.name", Slot = EquipmentSlot.Trinket, MinFloor = 1, Health = 2, Attack = 1 },
            new RogueItemBase { Id = "arcane_focus", NameKey = "item.arcane_focus.name", Slot = EquipmentSlot.Trinket, MinFloor = 2, Energy = 20, Crit = 5 },
            new RogueItemBase { Id = "bloodstone", NameKey = "item.bloodstone.name", Slot = EquipmentSlot.Trinket, MinFloor = 2, Lifesteal = 6, Health = 1 },
            new RogueItemBase { Id = "ember_sigil", NameKey = "item.ember_sigil.name", Slot = EquipmentSlot.Trinket, MinFloor = 3, Attack = 2, Crit = 8 }
        };

        /// <summary>Gets the rarity localization key.</summary>
        /// <param name="rarity">Rarity tier.</param>
        /// <returns>Localization key.</returns>
        public static string RarityKey(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Rare:
                    return "rarity.rare";
                case EquipmentRarity.Epic:
                    return "rarity.epic";
                case EquipmentRarity.Legendary:
                    return "rarity.legendary";
                default:
                    return "rarity.common";
            }
        }

        /// <summary>Gets the slot localization key.</summary>
        /// <param name="slot">Equipment slot.</param>
        /// <returns>Localization key.</returns>
        public static string SlotKey(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Armor:
                    return "hud.slot.armor";
                case EquipmentSlot.Trinket:
                    return "hud.slot.trinket";
                default:
                    return "hud.slot.weapon";
            }
        }

        /// <summary>Creates a deterministic item scaled by floor and rarity.</summary>
        /// <param name="floor">Current dungeon floor.</param>
        /// <param name="random">Random generator for drop rolls.</param>
        /// <returns>Generated item.</returns>
        public static RogueItem Create(int floor, ref RogueRandom random)
        {
            int safeFloor = Math.Max(1, floor);
            EquipmentRarity rarity = RollRarity(safeFloor, ref random);
            List<RogueItemBase> pool = new List<RogueItemBase>();
            for (int i = 0; i < Bases.Count; i++)
            {
                if (Bases[i].MinFloor <= safeFloor)
                {
                    pool.Add(Bases[i]);
                }
            }

            if (pool.Count == 0)
            {
                pool.Add(Bases[0]);
            }

            RogueItemBase selected = pool[random.Range(0, pool.Count)];
            return FromBase(selected, rarity);
        }

        /// <summary>Creates an item from a specific base and rarity (used by tests and rewards).</summary>
        /// <param name="base">Base item definition.</param>
        /// <param name="rarity">Rarity tier.</param>
        /// <returns>Generated item.</returns>
        public static RogueItem FromBase(RogueItemBase @base, EquipmentRarity rarity)
        {
            double multiplier = RarityMultiplier(rarity);
            return new RogueItem
            {
                BaseId = @base.Id,
                NameKey = @base.NameKey,
                Slot = @base.Slot,
                Rarity = rarity,
                Attack = Scale(@base.Attack, multiplier),
                Defense = Scale(@base.Defense, multiplier),
                Health = Scale(@base.Health, multiplier),
                Energy = Scale(@base.Energy, multiplier),
                Crit = Scale(@base.Crit, multiplier),
                SpeedPercent = Scale(@base.SpeedPercent, multiplier),
                Lifesteal = Scale(@base.Lifesteal, multiplier)
            };
        }

        /// <summary>Gets the stat multiplier for a rarity tier.</summary>
        /// <param name="rarity">Rarity tier.</param>
        /// <returns>Multiplier.</returns>
        public static double RarityMultiplier(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Rare:
                    return 1.5d;
                case EquipmentRarity.Epic:
                    return 2d;
                case EquipmentRarity.Legendary:
                    return 3d;
                default:
                    return 1d;
            }
        }

        /// <summary>
        /// Rolls the rarity using the specified floor
        /// </summary>
        /// <param name="floor">The floor</param>
        /// <param name="random">The random</param>
        /// <returns>The equipment rarity</returns>
        private static EquipmentRarity RollRarity(int floor, ref RogueRandom random)
        {
            int roll = random.Range(0, 100);
            int legendaryThreshold = floor >= 4 ? 5 : floor >= 3 ? 2 : 1;
            int epicThreshold = legendaryThreshold + (floor >= 3 ? 12 : floor >= 2 ? 8 : 4);
            int rareThreshold = epicThreshold + (floor >= 2 ? 30 : 24);
            if (roll < legendaryThreshold)
            {
                return EquipmentRarity.Legendary;
            }

            if (roll < epicThreshold)
            {
                return EquipmentRarity.Epic;
            }

            if (roll < rareThreshold)
            {
                return EquipmentRarity.Rare;
            }

            return EquipmentRarity.Common;
        }

        /// <summary>
        /// Scales the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="multiplier">The multiplier</param>
        /// <returns>The int</returns>
        private static int Scale(int value, double multiplier)
        {
            if (value <= 0)
            {
                return 0;
            }

            return (int) Math.Ceiling(value * multiplier);
        }
    }
}
