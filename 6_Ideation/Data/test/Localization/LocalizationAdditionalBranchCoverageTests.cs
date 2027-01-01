// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LocalizationAdditionalBranchCoverageTests.cs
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
using System.Globalization;
using Alis.Core.Aspect.Data.Localization;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Localization
{
    /// <summary>
    ///     Covers additional registration, culture fallback and empty-template formatting branches of <see cref="Loc" />.
    /// </summary>
    [Collection("LocalizationState")]
    public class LocalizationAdditionalBranchCoverageTests
    {
        /// <summary>
        ///     Runs an action against a reset localization state and restores process state afterwards.
        /// </summary>
        /// <param name="action">The test action.</param>
        private static void RunFresh(Action action)
        {
            string previousLanguage = Environment.GetEnvironmentVariable("ALIS_LANGUAGE");
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            Loc.Reset();
            Environment.SetEnvironmentVariable("ALIS_LANGUAGE", null);
            try
            {
                action();
            }
            finally
            {
                Loc.Reset();
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", previousLanguage);
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        /// <summary>
        ///     Verifies a null language code is ignored during registration.
        /// </summary>
        [Fact]
        public void RegisterLanguage_WithNullCode_IsIgnored()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage(null, "Unknown", "Unknown", "{}");

                Assert.Empty(Loc.Languages);
            });
        }

        /// <summary>
        ///     Verifies an unrecognized culture code still activates and falls back to invariant formatting.
        /// </summary>
        [Fact]
        public void SetLanguage_WithUnknownCultureCode_ActivatesAndUsesInvariantFormatting()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("qq", "Unknown", "Unknown", "{\"Greeting\":\"Value {0}\"}");

                Assert.True(Loc.SetLanguage("qq"));
                Assert.Equal("qq", Loc.CurrentLanguage);
                Assert.Equal("Value 12", Loc.F("Greeting", 12));
            });
        }

        /// <summary>
        ///     Verifies an empty translation falls back to the source template before composite formatting.
        /// </summary>
        [Fact]
        public void Format_WhenTranslationIsEmpty_ReturnsSourceTemplate()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("en", "English", "English", "{\"Empty\":\"\"}");
                Assert.True(Loc.SetLanguage("en"));

                Assert.Equal("Empty", Loc.F("Empty", 1));
            });
        }
    }
}
