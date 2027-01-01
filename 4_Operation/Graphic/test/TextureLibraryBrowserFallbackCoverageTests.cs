// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TextureLibraryBrowserFallbackCoverageTests.cs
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
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers browser callback normalization and invalid-byte fallback in <see cref="TextureLibrary" />.
    /// </summary>
    public class TextureLibraryBrowserFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies a backslash texture path is normalized before the browser reader and invalid bytes fall back safely.
        /// </summary>
        [Fact]
        public void GetOrLoad_WithBackslashPathAndInvalidBrowserBytes_NormalizesAndReturnsZero()
        {
            Func<string, string, byte[]> previousReader = TextureLibrary.BrowserFileReader;
            TextureLibrary.ResetForContextRestore();
            string observedPath = null;
            string observedRoot = "unset";
            try
            {
                TextureLibrary.BrowserFileReader = (path, root) =>
                {
                    observedPath = path;
                    observedRoot = root;
                    return path == "nested/bad.bmp" ? new byte[] { 1, 2, 3, 4 } : null;
                };

                IntPtr texture = TextureLibrary.GetOrLoad("nested\\bad.bmp", null);

                Assert.Equal(IntPtr.Zero, texture);
                Assert.Equal("nested/bad.bmp", observedPath);
                Assert.Null(observedRoot);
            }
            finally
            {
                TextureLibrary.BrowserFileReader = previousReader;
                TextureLibrary.ResetForContextRestore();
            }
        }
    }
}
