// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ContextContractCoverageTests.cs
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
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Verifies the singleton and public surface contracts of <see cref="Context" />.
    /// </summary>
    public class ContextContractCoverageTests
    {
        /// <summary>
        ///     Verifies repeated global context access returns the same instance.
        /// </summary>
        [Fact]
        public void Global_WhenAccessedRepeatedly_ReturnsSameInstance()
        {
            Context first = Context.Global;
            Context second = Context.Global;

            Assert.NotNull(first);
            Assert.Same(first, second);
            GC.SuppressFinalize(first);
        }

        /// <summary>
        ///     Verifies a fresh context exposes settings, description and deactivation without throwing.
        /// </summary>
        [Fact]
        public void NewContext_ExposesDescriptionSettingsAndDeactivation()
        {
            Context context = new Context();
            try
            {
                Assert.Equal("[Context]", context.ToString());
                Assert.NotNull(context.Settings);
                Assert.Null(Record.Exception(() => context.SetActive(false)));
            }
            finally
            {
                GC.SuppressFinalize(context);
            }
        }
    }
}
