// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SdlImageFallbackCoverageTests.cs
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
using Alis.Extension.Graphic.Sdl2.Sdl2Image;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test
{
    /// <summary>
    ///     Exercises every <see cref="SdlImage" /> wrapper without requiring the native SDL_image
    ///     library to be present. When the library is missing, the wrapper must propagate the
    ///     platform loader exception; when available, the invocation is validated.
    /// </summary>
    public class SdlImageFallbackCoverageTests
    {
        /// <summary>
        ///     Tests the managed version, error accessors and linked version wrappers.
        /// </summary>
        [Fact]
        public void VersionAndErrorWrappers_Execute()
        {
            Version compiled = SdlImage.Version();
            Assert.Equal(new Version(2, 0, 6), compiled);

            ExecuteOrMissingNative(() =>
            {
                string error = SdlImage.GetError();
                Assert.NotNull(error);
            });

            ExecuteOrMissingNative(() =>
            {
                SdlImage.SetError("mixed coverage error");
                Assert.Contains("mixed coverage error", SdlImage.GetError());
            });

            Exception linkedError = Record.Exception(() => SdlImage.LinkedVersion());
            if (linkedError != null)
            {
                Assert.True(linkedError is DllNotFoundException ||
                            linkedError is EntryPointNotFoundException ||
                            linkedError is ArgumentException ||
                            linkedError is MarshalDirectiveException,
                    "Unexpected LinkedVersion exception: " + linkedError);
            }
        }

        /// <summary>
        ///     Tests every loading and animation wrapper of SdlImage.
        /// </summary>
        [Fact]
        public void LoadAndAnimationWrappers_Execute()
        {
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadImg("missing-fallback.png")));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadTypedRw(IntPtr.Zero, 0, "PNG")));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadTexture(IntPtr.Zero, "missing-fallback.png")));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadTextureTypedRw(IntPtr.Zero, IntPtr.Zero, 0, "PNG")));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadAnimation("missing-fallback.gif")));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadAnimationRw(IntPtr.Zero, 0)));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadAnimationTypedRw(IntPtr.Zero, 0, "GIF")));
            ExecuteOrMissingNative(() => SdlImage.FreeAnimation(IntPtr.Zero));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadGifAnimationRw(IntPtr.Zero)));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.LoadRw(IntPtr.Zero, 0)));
            ExecuteOrMissingNative(() => Assert.Equal(IntPtr.Zero, SdlImage.ReadXpmFromArray(new string[0])));
        }

        /// <summary>
        ///     Tests every save and initialization wrapper of SdlImage.
        /// </summary>
        [Fact]
        public void SaveAndInitWrappers_Execute()
        {
            ExecuteOrMissingNative(() =>
            {
                int result = SdlImage.Init(ImgInitFlags.ImgInitPng);
                Assert.NotEqual(0, result & (int) ImgInitFlags.ImgInitPng);
            });
            ExecuteOrMissingNative(() => SdlImage.Quit());
            ExecuteOrMissingNative(() => Assert.NotEqual(0, SdlImage.SavePng(IntPtr.Zero, string.Empty)));
            ExecuteOrMissingNative(() => Assert.NotEqual(0, SdlImage.SaveJpg(IntPtr.Zero, string.Empty, 80)));
            ExecuteOrMissingNative(() => Assert.NotEqual(0, SdlImage.SaveJpgRw(IntPtr.Zero, IntPtr.Zero, 0, 80)));
            ExecuteOrMissingNative(() => Assert.NotEqual(0, SdlImage.SavePngRw(IntPtr.Zero, IntPtr.Zero, 0)));
        }

        /// <summary>
        ///     Executes the action and ignores only the platform loader exceptions raised when
        ///     the SDL_image library is not deployed on the test host.
        /// </summary>
        /// <param name="action">The native wrapper invocation.</param>
        private static void ExecuteOrMissingNative(Action action)
        {
            try
            {
                action();
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}
