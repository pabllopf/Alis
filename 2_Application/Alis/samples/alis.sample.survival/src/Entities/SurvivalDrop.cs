// --------------------------------------------------------------------------
//  File:SurvivalDrop.cs
//  Alis: WILDERNESS - The Last Survivor - dropped item pickup entity
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Survival
{
    /// <summary>Item stack dropped in the world, waiting to be picked up.</summary>
    public sealed class SurvivalDrop
    {
        /// <summary>Gets or sets unique id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets item id.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets stack count.</summary>
        public int Count { get; set; } = 1;

        /// <summary>Gets or sets tool durability.</summary>
        public float Durability { get; set; }

        /// <summary>Gets or sets container charges.</summary>
        public int Charges { get; set; }

        /// <summary>Gets or sets container contamination.</summary>
        public bool Contaminated { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets elapsed age seconds.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets lifetime seconds.</summary>
        public float Lifetime { get; set; } = 180f;

        /// <summary>Gets whether the drop is still active.</summary>
        public bool IsActive => Age < Lifetime;

        /// <summary>Gets the item definition.</summary>
        public ItemDef Def => ItemDatabase.Get(ItemId);
    }
}
