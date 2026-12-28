// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LoggingComponentCatalogGeneratorTest.cs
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
using Alis.Core.Aspect.Logging.Generator;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test.Generator
{
    /// <summary>
    ///     Verifies the logging catalog generated at compile time.
    /// </summary>
    public class LoggingComponentCatalogGeneratorTest
    {
        /// <summary>
        ///     Tests that the generated catalog exposes log level metadata.
        /// </summary>
        [Fact]
        public void LoggingComponentCatalog_ShouldExposeLogLevels()
        {
            Assert.Contains("Trace", LoggingComponentCatalog.LogLevelNames);
            Assert.Contains("Critical", LoggingComponentCatalog.LogLevelNames);
            int infoIndex = Array.IndexOf(LoggingComponentCatalog.LogLevelNames, "Info");
            Assert.True(infoIndex >= 0);
            Assert.Equal(2, LoggingComponentCatalog.LogLevelValues[infoIndex]);
        }

        /// <summary>
        ///     Tests that the generated catalog discovers logging components.
        /// </summary>
        [Fact]
        public void LoggingComponentCatalog_ShouldDiscoverComponents()
        {
            Assert.NotEmpty(LoggingComponentCatalog.LoggerTypeNames);
            Assert.NotEmpty(LoggingComponentCatalog.FormatterTypeNames);
            Assert.NotEmpty(LoggingComponentCatalog.FilterTypeNames);
            Assert.NotEmpty(LoggingComponentCatalog.OutputTypeNames);
        }
    }
}
