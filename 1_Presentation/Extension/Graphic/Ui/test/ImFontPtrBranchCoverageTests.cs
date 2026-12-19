// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImFontPtrBranchCoverageTests.cs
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
using System.Runtime.InteropServices;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers branch behavior of <see cref="ImFontPtr" /> that depends on the native glyph lookup result.
    /// </summary>
    public class ImFontPtrBranchCoverageTests
    {
        /// <summary>
        ///     Verifies that FindGlyph returns the default glyph when the native lookup yields a null pointer.
        /// </summary>
        [Fact]
        public void FindGlyph_WhenNativeLookupReturnsNull_ReturnsDefaultGlyph()
        {
            // Arrange
            ImFontPtr ptr = new ImFontPtr(default(ImFont));

            try
            {
                // Act
                ImFontGlyph glyph = ptr.FindGlyph('A');

                // Assert
                Assert.Equal(default, glyph);
                Assert.Equal(0u, glyph.Codepoint);
                Assert.Equal(0u, glyph.Visible);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr.NativePtr);
            }
        }
    }
}
