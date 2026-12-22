using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Per-player resources, unlocks and economic modifiers.</summary>
    public sealed class PlayerState
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Faction = string.Empty;
        /// <summary>
        /// The is human
        /// </summary>
        public bool IsHuman;
        /// <summary>Alliance team number; 0 means no allies, matching positive teams are allied.</summary>
        public int Team;

        /// <summary>
        /// The gold
        /// </summary>
        public float Gold;
        /// <summary>
        /// The wood
        /// </summary>
        public float Wood;
        /// <summary>
        /// The food
        /// </summary>
        public float Food;

        /// <summary>Salvaged loot pieces per equipment id, consumed when designing or equipping units.</summary>
        public readonly Dictionary<string, int> LootStock = new Dictionary<string, int>();

        /// <summary>Ids of this player's heroes that have died and can be revived.</summary>
        public readonly HashSet<string> FallenHeroes = new HashSet<string>();

        /// <summary>Returns how many salvaged copies of an equipment piece are in stock.</summary>
        /// <param name="equipmentId">Equipment id.</param>
        /// <returns>Number of copies available.</returns>
        public int LootStockOf(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                return 0;
            }

            return LootStock.TryGetValue(equipmentId, out int count) ? count : 0;
        }

        /// <summary>Cumulative resources gathered, harvested or produced (used by objectives).</summary>
        public float TotalGoldCollected;
        /// <summary>
        /// The total wood collected
        /// </summary>
        public float TotalWoodCollected;
        /// <summary>
        /// The total food collected
        /// </summary>
        public float TotalFoodCollected;

        /// <summary>
        /// The starvation timer
        /// </summary>
        public float StarvationTimer;
        /// <summary>
        /// The starving
        /// </summary>
        public bool Starving;
        /// <summary>
        /// The hunger alerted
        /// </summary>
        public bool HungerAlerted;
        /// <summary>
        /// The defeated
        /// </summary>
        public bool Defeated;
        /// <summary>
        /// The last storage warning time
        /// </summary>
        public float LastStorageWarningTime = -100f;

        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> Techs = new HashSet<string>();
        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> AvailableEquipment = new HashSet<string>();
        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> CraftedEquipment = new HashSet<string>();

        /// <summary>Campaign-reward units (special and unique) unlocked for this player this match.</summary>
        public readonly HashSet<string> UnlockedUnits = new HashSet<string>();

        // Passive technology modifiers
        /// <summary>
        /// The armor bonus
        /// </summary>
        public float ArmorBonus;
        /// <summary>
        /// The gather multiplier
        /// </summary>
        public float GatherMultiplier = 1f;
        /// <summary>
        /// The damage multiplier
        /// </summary>
        public float DamageMultiplier = 1f;
        /// <summary>Extra damage multiplier applied to ranged weapons.</summary>
        public float RangedDamageMultiplier = 1f;
        /// <summary>Extra damage multiplier applied to siege machines.</summary>
        public float SiegeDamageMultiplier = 1f;
        /// <summary>Fractional movement speed bonus granted by technologies.</summary>
        public float SpeedBonus;
        /// <summary>Fractional sight radius bonus granted by technologies.</summary>
        public float SightBonus;
        /// <summary>Extra fraction applied to support ability values.</summary>
        public float AbilityBonus;
        /// <summary>Fractional construction and repair speed bonus.</summary>
        public float BuildSpeedBonus;
        /// <summary>Fraction of upkeep removed by technologies.</summary>
        public float UpkeepReduction;

        /// <summary>When true, idle workers automatically recover nearby corpses.</summary>
        public bool AutoSalvage;

        /// <summary>When true, idle workers automatically repair nearby damaged buildings.</summary>
        public bool AutoRepair;

        /// <summary>Available equipment for the given slot, in a stable display order.</summary>
        /// <param name="slot">primary, secondary or shield.</param>
        /// <param name="database">Game database used to order and describe items.</param>
        /// <returns>List of equipment ids available for the slot.</returns>
        public List<string> AvailableForSlot(string slot, GameDatabase database)
        {
            List<string> result = new List<string>();
            foreach (EquipmentDef item in database.Equipment)
            {
                if (item.Hidden || (!AvailableEquipment.Contains(item.Id) && LootStockOf(item.Id) <= 0))
                {
                    continue;
                }

                if (slot == "shield" && item.Kind == "shield")
                {
                    result.Add(item.Id);
                }
                else if (slot != "shield" && item.Kind == "weapon")
                {
                    if (slot == "primary" || item.Id != "fists")
                    {
                        result.Add(item.Id);
                    }
                }
            }

            return result;
        }
    }
}