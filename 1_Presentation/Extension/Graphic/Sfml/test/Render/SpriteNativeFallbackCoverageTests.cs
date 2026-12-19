// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpriteNativeFallbackCoverageTests.cs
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
    ///     Verifies every managed entry point of <see cref="Sprite" /> when the native graphics
    ///     library cannot be resolved, exercising each wrapper safely without allocating native
    ///     sprite handles whose creation ABI differs in the installed CSFML runtime.
    /// </summary>
    public class SpriteNativeFallbackCoverageTests
    {
        /// <summary>
        ///     The name of the native graphics library used by Sprite.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Tests that the Sprite constructors surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => new Sprite());
                Assert.Throws<DllNotFoundException>(() => new Sprite((Texture) null));
                Assert.Throws<DllNotFoundException>(() => new Sprite((Texture) null, default));

                Sprite source = NativeUnavailableScope.CreateWithoutConstructor<Sprite>();
                Assert.Throws<DllNotFoundException>(() => new Sprite(source));
            }
        }

        /// <summary>
        ///     Tests that the Sprite property and bounds wrappers surface the missing native
        ///     graphics library.
        /// </summary>
        [Fact]
        public void PropertiesAndBounds_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            Sprite sprite = NativeUnavailableScope.CreateWithoutConstructor<Sprite>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Null(sprite.Texture);
                Assert.Throws<DllNotFoundException>(() => sprite.Texture = null);
                Assert.Throws<DllNotFoundException>(() => _ = sprite.Color);
                Assert.Throws<DllNotFoundException>(() => sprite.Color = new Color(1, 2, 3, 4));
                Assert.Throws<DllNotFoundException>(() => _ = sprite.TextureRect);
                Assert.Throws<DllNotFoundException>(() => sprite.TextureRect = new IntRect(0, 0, 1, 1));
                Assert.Throws<DllNotFoundException>(() => _ = sprite.GetLocalBounds());
                Assert.Throws<DllNotFoundException>(() => _ = sprite.GetGlobalBounds());
                Assert.Throws<DllNotFoundException>(() => _ = sprite.ToString());
                Assert.Throws<DllNotFoundException>(() => sprite.Destroy(false));
            }
        }

        /// <summary>
        ///     Tests that drawing a Sprite enters the managed draw pipeline and surfaces the
        ///     missing native graphics library when the transform operation needs native support.
        /// </summary>
        [Fact]
        public void Draw_WhenNativeGraphicsUnavailable_ExecutesManagedPipeline()
        {
            Sprite sprite = NativeUnavailableScope.CreateWithoutConstructor<Sprite>();
            RenderTexture target = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => sprite.Draw(target, new RenderStates()));
            }
        }
    }
}
