// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SfmlTextFontBindingCoverageTests.cs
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

using System.IO;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the non-null font binding branch of <see cref="SfmlText" />.
    /// </summary>
    public class SfmlTextFontBindingCoverageTests
    {
        /// <summary>
        ///     The font asset directory.
        /// </summary>
        private static readonly string AssetsDir;

        /// <summary>
        ///     Initializes static state for the test class.
        /// </summary>
        static SfmlTextFontBindingCoverageTests()
        {
            string assemblyDir = Path.GetDirectoryName(typeof(SfmlTextFontBindingCoverageTests).Assembly.Location);
            AssetsDir = Path.GetFullPath(Path.Combine(assemblyDir, "..", "..", "..", "..", "Assets"));
        }

        /// <summary>
        ///     Gets the font sample path.
        /// </summary>
        private static string FontSamplePath => Path.Combine(AssetsDir, "FontSample.otf");

        /// <summary>
        ///     Tests that assigning a real font binds it and includes its description in ToString.
        /// </summary>
        [RequireCSfmlSystemFact]
        public void Font_SetToNativeFont_StoresFontAndFormatsToString()
        {
            using Font font = new Font(FontSamplePath);
            using SfmlText text = new SfmlText("hello", null);

            text.Font = font;

            Assert.Same(font, text.Font);
            Assert.Contains("Font(Font)", text.ToString());
        }
    }
}
