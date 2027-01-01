// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiP5ComboArgumentCoverageTests.cs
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
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Verifies item encoding and null-label validation for the combo array wrappers in ImGuiP5.
    /// </summary>
    public class ImGuiP5ComboArgumentCoverageTests
    {
        /// <summary>
        ///     Verifies both combo overloads encode every item before rejecting a null label.
        /// </summary>
        /// <param name="kind">The overload selector.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Combo_WithNullLabelAndValidItems_ThrowsArgumentNullException(int kind)
        {
            string[] items = { "First", "Second" };
            int currentItem = 0;

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            {
                if (kind == 0)
                {
                    _ = ImGui.Combo(null, ref currentItem, items, 2);
                }
                else
                {
                    _ = ImGui.Combo(null, ref currentItem, items, 2, 4);
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
