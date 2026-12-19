// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RectMath.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;

namespace Alis.Extension.Graphic.Sfml.Render
{
    /// <summary>
    ///     Shared rectangle geometry helpers.
    /// </summary>
    internal static class RectMath
    {
        /// <summary>
        ///     Computes the intersection of two rectangles.
        /// </summary>
        public static bool TryIntersect(float left1, float top1, float width1, float height1,
            float left2, float top2, float width2, float height2,
            out float left, out float top, out float width, out float height)
        {
            float r1MinX = Math.Min(left1, left1 + width1);
            float r1MaxX = Math.Max(left1, left1 + width1);
            float r1MinY = Math.Min(top1, top1 + height1);
            float r1MaxY = Math.Max(top1, top1 + height1);

            float r2MinX = Math.Min(left2, left2 + width2);
            float r2MaxX = Math.Max(left2, left2 + width2);
            float r2MinY = Math.Min(top2, top2 + height2);
            float r2MaxY = Math.Max(top2, top2 + height2);

            float interLeft = Math.Max(r1MinX, r2MinX);
            float interTop = Math.Max(r1MinY, r2MinY);
            float interRight = Math.Min(r1MaxX, r2MaxX);
            float interBottom = Math.Min(r1MaxY, r2MaxY);

            if (interLeft < interRight && interTop < interBottom)
            {
                left = interLeft;
                top = interTop;
                width = interRight - interLeft;
                height = interBottom - interTop;
                return true;
            }

            left = 0;
            top = 0;
            width = 0;
            height = 0;
            return false;
        }
    }
}
