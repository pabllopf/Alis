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
        ///     Guards the one-time execution of the missing-native scenarios.
        /// </summary>
        private static readonly object ExecutionGate = new object();

        /// <summary>
        ///     Indicates whether the missing-native scenarios have already executed.
        /// </summary>
        private static bool myExecuted;

        /// <summary>Exception raised by the default constructor.</summary>
        private static Exception myDefaultConstructorException;

        /// <summary>Exception raised by the texture constructor.</summary>
        private static Exception myTextureConstructorException;

        /// <summary>Exception raised by the texture and rectangle constructor.</summary>
        private static Exception myTextureRectConstructorException;

        /// <summary>Exception raised by the copy constructor.</summary>
        private static Exception myCopyConstructorException;

        /// <summary>Texture returned by the getter before any assignment.</summary>
        private static Texture myInitialTexture;

        /// <summary>Exception raised by assigning a null texture.</summary>
        private static Exception myNullTextureSetException;

        /// <summary>Exception raised by assigning a non-null texture.</summary>
        private static Exception myNonNullTextureSetException;

        /// <summary>Exception raised by reading the color.</summary>
        private static Exception myColorGetException;

        /// <summary>Exception raised by writing the color.</summary>
        private static Exception myColorSetException;

        /// <summary>Exception raised by reading the texture rectangle.</summary>
        private static Exception myTextureRectGetException;

        /// <summary>Exception raised by writing the texture rectangle.</summary>
        private static Exception myTextureRectSetException;

        /// <summary>Exception raised by reading the local bounds.</summary>
        private static Exception myLocalBoundsException;

        /// <summary>Exception raised by reading the global bounds.</summary>
        private static Exception myGlobalBoundsException;

        /// <summary>Exception raised by formatting the sprite.</summary>
        private static Exception myToStringException;

        /// <summary>Exception raised by destroying the sprite.</summary>
        private static Exception myDestroyException;

        /// <summary>Exception raised by drawing to a render texture.</summary>
        private static Exception myRenderTextureDrawException;

        /// <summary>Exception raised by drawing to a render window.</summary>
        private static Exception myRenderWindowDrawException;

        /// <summary>
        ///     Executes the missing-native scenarios once so that every test can assert its
        ///     recorded outcome regardless of test ordering, before any real native call is bound
        ///     for the same wrapper entry points.
        /// </summary>
        internal static void EnsureExecuted()
        {
            lock (ExecutionGate)
            {
                if (myExecuted)
                {
                    return;
                }

                RunScenarios();
                myExecuted = true;
            }
        }

        /// <summary>
        ///     Runs all missing-native scenarios while the graphics library is blocked.
        /// </summary>
        private static void RunScenarios()
        {
            // Draw combines transforms through a separate P/Invoke before dispatching to the
            // render target; bind it normally so the blocked library exercises the draw switch.
            Transform transform = Transform.Identity;
            transform.Combine(Transform.Identity);

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                myDefaultConstructorException = Record.Exception(() => new Sprite());
                myTextureConstructorException = Record.Exception(() => new Sprite((Texture) null));
                myTextureRectConstructorException = Record.Exception(() => new Sprite((Texture) null, default));

                Sprite copySource = NativeUnavailableScope.CreateWithoutConstructor<Sprite>();
                myCopyConstructorException = Record.Exception(() => new Sprite(copySource));

                Sprite sprite = NativeUnavailableScope.CreateWithoutConstructor<Sprite>();
                myInitialTexture = sprite.Texture;
                myNullTextureSetException = Record.Exception(() => sprite.Texture = null);
                Texture texture = NativeUnavailableScope.CreateWithoutConstructor<Texture>();
                myNonNullTextureSetException = Record.Exception(() => sprite.Texture = texture);
                myColorGetException = Record.Exception(() => _ = sprite.Color);
                myColorSetException = Record.Exception(() => sprite.Color = new Color(1, 2, 3, 4));
                myTextureRectGetException = Record.Exception(() => _ = sprite.TextureRect);
                myTextureRectSetException = Record.Exception(() => sprite.TextureRect = new IntRect(0, 0, 1, 1));
                myLocalBoundsException = Record.Exception(() => _ = sprite.GetLocalBounds());
                myGlobalBoundsException = Record.Exception(() => _ = sprite.GetGlobalBounds());
                myToStringException = Record.Exception(() => _ = sprite.ToString());
                myDestroyException = Record.Exception(() => sprite.Destroy(false));

                RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();
                myRenderTextureDrawException = Record.Exception(() => sprite.Draw(renderTexture, new RenderStates()));

                RenderWindow renderWindow = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
                myRenderWindowDrawException = Record.Exception(() => sprite.Draw(renderWindow, new RenderStates()));
            }
        }

        /// <summary>
        ///     Tests that the Sprite constructors surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            EnsureExecuted();

            Assert.IsType<DllNotFoundException>(myDefaultConstructorException);
            Assert.IsType<DllNotFoundException>(myTextureConstructorException);
            Assert.IsType<DllNotFoundException>(myTextureRectConstructorException);
            Assert.IsType<DllNotFoundException>(myCopyConstructorException);
        }

        /// <summary>
        ///     Tests that the Sprite property and bounds wrappers surface the missing native
        ///     graphics library.
        /// </summary>
        [Fact]
        public void PropertiesAndBounds_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            EnsureExecuted();

            Assert.Null(myInitialTexture);
            Assert.IsType<DllNotFoundException>(myNullTextureSetException);
            Assert.IsType<DllNotFoundException>(myNonNullTextureSetException);
            Assert.IsType<DllNotFoundException>(myColorGetException);
            Assert.IsType<DllNotFoundException>(myColorSetException);
            Assert.IsType<DllNotFoundException>(myTextureRectGetException);
            Assert.IsType<DllNotFoundException>(myTextureRectSetException);
            Assert.IsType<DllNotFoundException>(myLocalBoundsException);
            Assert.IsType<DllNotFoundException>(myGlobalBoundsException);
            Assert.IsType<DllNotFoundException>(myToStringException);
            Assert.IsType<DllNotFoundException>(myDestroyException);
        }

        /// <summary>
        ///     Tests that drawing a Sprite enters the managed draw pipeline and surfaces the
        ///     missing native graphics library when the transform operation needs native support.
        /// </summary>
        [Fact]
        public void Draw_WhenNativeGraphicsUnavailable_ExecutesManagedPipeline()
        {
            EnsureExecuted();

            Assert.IsType<DllNotFoundException>(myRenderTextureDrawException);
        }

        /// <summary>
        ///     Tests that drawing a Sprite to a render window dispatches through the window
        ///     branch and surfaces the missing native graphics library.
        /// </summary>
        [Fact]
        public void Draw_WhenTargetIsRenderWindowAndNativeGraphicsUnavailable_ThrowsDllNotFoundException()
        {
            EnsureExecuted();

            Assert.IsType<DllNotFoundException>(myRenderWindowDrawException);
        }

        /// <summary>
        ///     Tests that assigning a non-null texture evaluates the native pointer branch before
        ///     surfacing the missing native graphics library.
        /// </summary>
        [Fact]
        public void TextureSet_WhenTextureIsNonNullAndNativeGraphicsUnavailable_ThrowsDllNotFoundException()
        {
            EnsureExecuted();

            Assert.IsType<DllNotFoundException>(myNonNullTextureSetException);
        }
    }
}
