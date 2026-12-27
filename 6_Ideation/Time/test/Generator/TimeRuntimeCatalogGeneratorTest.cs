// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TimeRuntimeCatalogGeneratorTest.cs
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
using Alis.Core.Aspect.Time.Generator;
using Xunit;

namespace Alis.Core.Aspect.Time.Test
{
    /// <summary>
    ///     Verifies the time catalog and clock extensions generated at compile time.
    /// </summary>
    public class TimeRuntimeCatalogGeneratorTest
    {
        /// <summary>
        ///     Tests that the generated constants match the time span definitions.
        /// </summary>
        [Fact]
        public void TimeRuntimeCatalog_ShouldExposeTimeConstants()
        {
            Assert.Equal(TimeSpan.TicksPerMillisecond, TimeRuntimeCatalog.TicksPerMillisecond);
            Assert.Equal(TimeSpan.TicksPerSecond, TimeRuntimeCatalog.TicksPerSecond);
            Assert.Equal(TimeSpan.TicksPerMinute, TimeRuntimeCatalog.TicksPerMinute);
            Assert.Equal(TimeSpan.TicksPerHour, TimeRuntimeCatalog.TicksPerHour);
            Assert.Equal(TimeSpan.TicksPerDay, TimeRuntimeCatalog.TicksPerDay);
        }

        /// <summary>
        ///     Tests that the generated conversion helpers convert values correctly.
        /// </summary>
        [Fact]
        public void TimeRuntimeCatalog_ShouldConvertTimeUnits()
        {
            Assert.Equal(1.0, TimeRuntimeCatalog.Convert(1000.0, TimeUnit.Milliseconds, TimeUnit.Seconds), 6);
            Assert.Equal(TimeSpan.FromSeconds(2), TimeRuntimeCatalog.ToTimeSpan(2000.0, TimeUnit.Milliseconds));
        }

        /// <summary>
        ///     Tests that the generated clock extension reports elapsed time in the requested unit.
        /// </summary>
        [Fact]
        public void ClockExtensions_ShouldReportElapsedMilliseconds()
        {
            Clock clock = Clock.Create();
            clock.Stop();

            double elapsed = clock.ElapsedIn(TimeUnit.Milliseconds);

            Assert.True(elapsed >= 0.0);
            Assert.Throws<ArgumentNullException>(() => ((Clock)null).ElapsedIn(TimeUnit.Seconds));
        }
    }
}
