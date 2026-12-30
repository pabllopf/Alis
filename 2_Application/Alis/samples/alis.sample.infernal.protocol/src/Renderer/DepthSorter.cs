// --------------------------------------------------------------------------
//  File: DepthSorter.cs
//  Alis: INFERNAL PROTOCOL - far-to-near billboard depth ordering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The billboard item class
    /// </summary>
    public sealed class BillboardItem
    {
        /// <summary>
        /// The depth
        /// </summary>
        public float Depth;
        /// <summary>
        /// The sort key
        /// </summary>
        public int SortKey;
        /// <summary>
        /// The empty
        /// </summary>
        public string Resource = string.Empty;
        /// <summary>
        /// The source
        /// </summary>
        public float SourceX;
        /// <summary>
        /// The source
        /// </summary>
        public float SourceY;
        /// <summary>
        /// The source width
        /// </summary>
        public float SourceWidth;
        /// <summary>
        /// The source height
        /// </summary>
        public float SourceHeight;
        /// <summary>
        /// The screen
        /// </summary>
        public float ScreenX;
        /// <summary>
        /// The top
        /// </summary>
        public float Top;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The color
        /// </summary>
        public Color Tint = new Color(255, 255, 255, 255);
        /// <summary>
        /// The alpha
        /// </summary>
        public float Alpha = 1f;
    }

    /// <summary>
    /// The depth sorter class
    /// </summary>
    public static class DepthSorter
    {
        /// <summary>
        /// Sorts the far to near using the specified items
        /// </summary>
        /// <param name="items">The items</param>
        public static void SortFarToNear(List<BillboardItem> items)
        {
            if (items == null) return;
            items.Sort((a, b) =>
            {
                int cmp = b.Depth.CompareTo(a.Depth);
                if (cmp != 0) return cmp;
                return a.SortKey.CompareTo(b.SortKey);
            });
        }

        /// <summary>
        /// Sorts the near to far using the specified items
        /// </summary>
        /// <param name="items">The items</param>
        public static void SortNearToFar(List<BillboardItem> items)
        {
            if (items == null) return;
            items.Sort((a, b) =>
            {
                int cmp = a.Depth.CompareTo(b.Depth);
                if (cmp != 0) return cmp;
                return a.SortKey.CompareTo(b.SortKey);
            });
        }
    }
}
