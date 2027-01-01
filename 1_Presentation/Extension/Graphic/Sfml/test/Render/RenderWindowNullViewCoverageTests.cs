// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderWindowNullViewCoverageTests.cs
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
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the null-view argument branches of <see cref="RenderWindow" /> coordinate mapping and view setters.
    /// </summary>
    public class RenderWindowNullViewCoverageTests
    {
        /// <summary>
        ///     The native graphics library name.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Verifies MapPixelToCoords accepts a null view and reaches native dispatch with a zero view pointer.
        /// </summary>
        [Fact]
        public void MapPixelToCoords_WhenViewIsNull_ThrowsDllNotFoundException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(
                    () => window.MapPixelToCoords(new Vector2F(1, 2), null));
            }
        }

        /// <summary>
        ///     Verifies MapCoordsToPixel accepts a null view and reaches native dispatch with a zero view pointer.
        /// </summary>
        [Fact]
        public void MapCoordsToPixel_WhenViewIsNull_ThrowsDllNotFoundException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(
                    () => window.MapCoordsToPixel(new Vector2F(1, 2), null));
            }
        }

        /// <summary>
        ///     Verifies SetView rejects a null view before attempting native dispatch.
        /// </summary>
        [Fact]
        public void SetView_WhenViewIsNull_ThrowsNullReferenceException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<NullReferenceException>(() => window.SetView(null));
            }
        }
    }
}
