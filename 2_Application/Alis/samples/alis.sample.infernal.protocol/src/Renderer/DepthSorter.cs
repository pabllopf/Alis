// --------------------------------------------------------------------------
//  File: DepthSorter.cs
//  Alis: INFERNAL PROTOCOL - far-to-near billboard depth ordering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class BillboardItem
    {
        public float Depth;
        public int SortKey;
        public string Resource = string.Empty;
        public float SourceX;
        public float SourceY;
        public float SourceWidth;
        public float SourceHeight;
        public float ScreenX;
        public float Top;
        public float Width;
        public float Height;
        public Color Tint = new Color(255, 255, 255, 255);
        public float Alpha = 1f;
    }

    public static class DepthSorter
    {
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
