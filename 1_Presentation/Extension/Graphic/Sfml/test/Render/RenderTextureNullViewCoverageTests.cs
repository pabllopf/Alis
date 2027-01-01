// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderTextureNullViewCoverageTests.cs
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
using Alis.Extension.Graphic.Sfml.Render;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers null-view argument handling on <see cref="RenderTexture" />.
    /// </summary>
    public class RenderTextureNullViewCoverageTests
    {
        /// <summary>
        ///     The native graphics library name.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Verifies SetView rejects a null view before native dispatch.
        /// </summary>
        [Fact]
        public void SetView_WhenViewIsNull_ThrowsNullReferenceException()
        {
            RenderTexture texture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<NullReferenceException>(() => texture.SetView(null));
            }
        }

        /// <summary>
        ///     Verifies GetViewport rejects a null view before native dispatch.
        /// </summary>
        [Fact]
        public void GetViewport_WhenViewIsNull_ThrowsNullReferenceException()
        {
            RenderTexture texture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<NullReferenceException>(() => texture.GetViewport(null));
            }
        }
    }
}
